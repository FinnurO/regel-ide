"""Kortene til juristrunden om hjemmelen i forurensningsforskriften for seks mastertjenester (docs/41 §10, docs/42 §10, CLAUDE.md §23).

  python -I data/fasit/tjenester/forurensning-masterhjemmel/lag_utvalg.py            runde 1: forslag.json → utvalg.json, nokkel.json
  python -I data/fasit/tjenester/forurensning-masterhjemmel/lag_utvalg.py --runde 2  runde 2: forslag-runde2.json → runde2/

Prosjekteierens avgjørelse 2027-01-02: seks mastere viste bare til kapitler i forurensningsforskriften (FOR-2004-06-01-931). Forskriften ble
importert i #626. Modellereren foreslår paragrafene i forslag.json. To uavhengige juristagenter avgjør hver master, og et forslag er riktig bare
når begge sier «riktig». Seks mastere er hele populasjonen, så alle vurderes. Frøet er skrevet her før kortene ble laget, og brukes bare til å
blande kortene. Kortene får nøytrale id-er. De har masteren slik fasitfila beskriver den, hjemmelteksten i dag og de foreslåtte paragrafene med
hele teksten fra korpuset, men ikke begrunnelsen i forslag.json. Nøkkelen (nokkel.json) kobler kortet til masteren.

Runde 2 (samme dag): runde 1 ga 1 av 6 riktige. Der begge juristene i runde 1 ga samme liste, er den brukt i forslag-runde2.json; to nye
juristagenter som ikke ser runde 1, vurderer alle seks på nytt med et nytt frø. Runde 2 er målingen av det som står i fasitfilene.

Lovteksten leses med bare SELECT i en skrivebeskyttet transaksjon (REGELIDE_DB, standard regelide). Bare standardbiblioteket.
"""
import argparse
import json
import os
import random
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TJ = MAPPE.parent
FRO = "20270102:forurensning-masterhjemmel"
FASIT = {"kommune": TJ / "kommune-mastere.json", "statsforvalter": TJ / "statsforvalter-mastere.json"}
GRUPPE = {"kommune": "kommunene", "statsforvalter": "statsforvalterne"}


def sql(sporring):
    """Én JSON-verdi fra basen, i en skrivebeskyttet transaksjon."""
    innpakket = f"set default_transaction_read_only=on; begin read only; {sporring}; commit;"
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", os.environ.get("REGELIDE_DB", "regelide"),
                         "-At", "-v", "ON_ERROR_STOP=1"], input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    linjer = [l for l in ut.stdout.decode("utf-8").splitlines() if l.startswith(("{", "["))]
    return json.loads(linjer[0]) if linjer else None


def paragrafer(eider):
    """Overskrift og tekst for hver eId: alle ledd og punkter under paragrafen, også punktene i lister under et ledd, i rekkefølge."""
    liste = ",".join("'" + e.replace("'", "''") + "'" for e in sorted(eider))
    return sql(f"""with recursive p as (select "Id", eid, overskrift from rettskilde_noder where eid in ({liste}) and entitetsstatus = 'gjeldende'),
t(rot, id, sortering) as (
  select p."Id", p."Id", 0 from p
  union all
  select t.rot, b."Id", b.sorteringsrekkefolge from t join rettskilde_noder b on b.parent_node_id = t.id and b.entitetsstatus = 'gjeldende')
select coalesce(json_object_agg(p.eid, json_build_object('overskrift', p.overskrift, 'tekst', (
  select string_agg(coalesce(n.nummer || ' ', '') || n.tekst, E'\\n' order by n.sorteringsrekkefolge)
  from t join rettskilde_noder n on n."Id" = t.id where t.rot = p."Id" and n.node_type in ('ledd', 'punkt') and coalesce(n.tekst, '') <> ''))), '{{}}')
from p""") or {}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--runde", type=int, default=1)
    a = ap.parse_args()
    fro = FRO if a.runde == 1 else f"{FRO}:runde{a.runde}"
    ut_mappe = MAPPE if a.runde == 1 else MAPPE / f"runde{a.runde}"
    ut_mappe.mkdir(exist_ok=True)
    forslag = json.loads((MAPPE / ("forslag.json" if a.runde == 1 else f"forslag-runde{a.runde}.json")).read_text(encoding="utf-8"))
    eli = forslag["eli"]
    mastere = {}
    for gruppe, fil in FASIT.items():
        for m in json.loads(fil.read_text(encoding="utf-8"))["mastere"]:
            mastere[m["id"]] = m
    tittel = sql(f"select json_build_object('t', tittel) from rettskilder where eli = '{eli}' and importrolle = 'primaer' and entitetsstatus = 'gjeldende'")["t"]
    alle = {f"{eli}/§{p}" for f in forslag["mastere"] for p in f["paragrafer"]}
    tekst = paragrafer(alle)
    mangler = sorted(alle - set(tekst))
    assert not mangler, f"finnes ikke som gjeldende node: {mangler}"
    valgt = sorted(forslag["mastere"], key=lambda f: f["id"])
    random.Random(f"{fro}:bland").shuffle(valgt)
    kort, nokkel = [], []
    for i, f in enumerate(valgt, 1):
        m = mastere[f["id"]]
        kid = f"fh{i:02d}"
        kort.append({
            "id": kid,
            "gruppe": GRUPPE[f["gruppe"]],
            "tjeneste": m["tittel"],
            "pliktart": m["pliktart"],
            "formal": m["formal"],
            "resultat": m["resultat"],
            "malgruppe": m["malgruppe"],
            "hjemmel_i_dag": m["hjemmel_tekst"],
            "forskriften": tittel,
            "foreslatte_paragrafer": [{"bestemmelse": f"§ {p}", "eid": f"{eli}/§{p}", "overskrift": tekst[f"{eli}/§{p}"]["overskrift"],
                                       "tekst": tekst[f"{eli}/§{p}"]["tekst"]} for p in f["paragrafer"]],
        })
        nokkel.append({"id": kid, "master": f["id"], "gruppe": f["gruppe"], "paragrafer": f["paragrafer"]})
    (ut_mappe / "utvalg.json").write_text(json.dumps({"fro": fro, "populasjon": {"mastere": len(forslag["mastere"]), "vurdert": len(kort)}, "kort": kort},
                                                  ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (ut_mappe / "nokkel.json").write_text(json.dumps({"fro": fro, "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(kort), "kort:", ", ".join(f"{n['id']}={n['master']}" for n in nokkel))


if __name__ == "__main__":
    main()

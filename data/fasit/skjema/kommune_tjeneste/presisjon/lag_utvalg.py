"""Lager presisjonsutvalget for kommunenes skjema (kilde 5, docs/40 §6, CLAUDE.md §23).

  python data/fasit/skjema/kommune_tjeneste/presisjon/lag_utvalg.py

Utfallet per skjema regnes ut fra regellaget (../regler.json) og forarbeidet (eiere.json) på samme måte som SkjemaRegel.Treffer: den første
regelen som treffer handlingen, klyngen eller navnet, gjelder. Etter kjøringen kontrolleres det mot rapporten (mal.py --rapport).

Utvalget er stratifisert på skjemanivå og trukket med fast frø:
- hjemmel_sikker (80): tilfeldig blant skjemaene med sikker aktør og sikker hjemmel, altså proporsjonalt med klyngestørrelsen;
- etat (15): skjema der en regel per handling gir en annen ansvarlig enn kommunen (lenker til statlige tjenester);
- hjemmel_usikker (25): skjema med sikker aktør og usikker hjemmel (usikre klynger og restklynger).

utvalg.json går til juristagentene, uten stratum, regel og begrunnelser; nokkel.json har stratumet og sikkerheten per lag. Lovteksten hentes
med bare SELECT. Bare standardbiblioteket.
"""
import json
import os
import random
import re
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KT = MAPPE.parent
FORARBEID = KT.parent / "forarbeid" / "kommune_tjeneste"
FRO = 20261224
STRATA = [("hjemmel_sikker", 80), ("etat", 15), ("hjemmel_usikker", 25)]


def q(sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", "regelide", "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def utfall(regler, s):
    for r in regler:
        if r.get("handlinger") and s["handling_id"] not in r["handlinger"]:
            continue
        if r.get("klynger") and s["klynge_id"] not in r["klynger"]:
            continue
        if r.get("navn") and not re.search(r["navn"], s["navn"], re.IGNORECASE):
            continue
        if not (r.get("handlinger") or r.get("klynger") or r.get("navn")):
            continue
        return r
    return None


def main():
    regelfil = json.loads((KT / "regler.json").read_text(encoding="utf-8"))
    regler = regelfil["regler"]
    alias = {f: a["orgnr"] for a in regelfil["aktoralias"] for f in a["former"]}
    eiere = json.loads((FORARBEID / "eiere.json").read_text(encoding="utf-8"))
    aktorer = eiere["aktorer"]
    orgnavn = {r["organisasjonsnummer"]: r["navn"] for r in q(
        f"select organisasjonsnummer, navn from virksomheter where organisasjonsnummer in ({','.join(lit(x) for x in set(alias.values()))})")}

    grupper = {n: [] for n, _ in STRATA}
    for s in eiere["skjema"]:
        r = utfall(regler, s)
        aktor_sikker = "aktor_sikkerhet" not in r
        hjemmel_sikker = "hjemmel_sikkerhet" not in r
        if r.get("handlinger") and r["ansvarlig"] != "utgiver" and aktor_sikker:
            grupper["etat"].append((s, r))
        elif aktor_sikker and hjemmel_sikker:
            grupper["hjemmel_sikker"].append((s, r))
        elif aktor_sikker:
            grupper["hjemmel_usikker"].append((s, r))
    rng = random.Random(FRO)
    valgt = []
    for navn, n in STRATA:
        g = sorted(grupper[navn], key=lambda x: x[0]["handling_id"])
        valgt += [(navn, s, r) for s, r in rng.sample(g, min(n, len(g)))]
    rng.shuffle(valgt)

    eider = sorted({h["eid"] for _, _, r in valgt for h in r["hjemler"]})
    tekst = {x["eid"]: x for x in q(f"""select n.eid, r.tittel as rettskilde, coalesce(nullif(n.tekst, ''), (
        select string_agg(coalesce(b.nummer || ' ', '') || b.tekst, E'\\n' order by b.sorteringsrekkefolge)
        from rettskilde_noder b where b.parent_node_id = n."Id" and b.node_type in ('ledd', 'punkt'))) as tekst
        from rettskilde_noder n join rettskilder r on r."Id" = n.rettskilde_id where n.entitetsstatus = 'gjeldende'
        and n.eid in ({','.join(lit(e) for e in eider)})""")} if eider else {}

    kort, nokkel = [], []
    for i, (navn, s, r) in enumerate(valgt, 1):
        kid = f"kt{i:03d}"
        kommune = aktorer[s["aktor_id"]]["navn"]
        ansvarlig = kommune if r["ansvarlig"] == "utgiver" else orgnavn.get(alias.get(r["ansvarlig"]), r["ansvarlig"])
        kort.append({
            "id": kid, "skjema": s["navn"], "url": s["url"], "utgiver": kommune,
            "lenker_til": s.get("ekstern_lenke_til"),
            "foreslatt": {"art": r["art"], "ansvarlig": ansvarlig, "uten_lovhjemmel": r["uten_lovhjemmel"],
                          "hjemler": [{"rettskilde": tekst.get(h["eid"], {}).get("rettskilde"), "eid": h["eid"],
                                       "tekst": (tekst.get(h["eid"], {}).get("tekst") or "")[:2400]} for h in r["hjemler"]]},
        })
        nokkel.append({"id": kid, "handling_id": s["handling_id"], "ekstern_kilde_id": s["ekstern_kilde_id"], "klynge": s["klynge_id"],
                       "regel": r["id"], "stratum": navn, "aktor": r.get("aktor_sikkerhet", "sikker"), "hjemmel": r.get("hjemmel_sikkerhet", "sikker")})
    (MAPPE / "utvalg.json").write_text(json.dumps({"kilde": "kommune_tjeneste", "kort": kort}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (MAPPE / "nokkel.json").write_text(json.dumps({"kilde": "kommune_tjeneste", "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(kort), {n: len(g) for n, g in grupper.items()}, {n: sum(1 for x in nokkel if x["stratum"] == n) for n, _ in STRATA})


if __name__ == "__main__":
    main()

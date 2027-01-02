"""Lager arbeidskortene for første utkast til hendelsene per mastertjeneste (docs/44).

  python -I data/fasit/tjenester/hendelser/lag_kort.py [--db regelide] [--batch 30]

Leser de tre fasitfilene og, med bare SELECT i en skrivebeskyttet transaksjon, lovteksten til masternes hjemler, klageregler i de samme lovene
(strukturkanter med typekoden «klage») og skjemaene som er koblet til masterens instanser. Skriver `forarbeid/kort-NN.json`. Bare
standardbiblioteket.
"""
import argparse
import json
import os
import subprocess
from collections import Counter, defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TJENESTER = MAPPE.parent
FILER = {"kommune": "kommune-mastere.json", "fylkeskommune": "fylkeskommune-mastere.json", "statsforvalter": "statsforvalter-mastere.json"}


def q(db, sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def eli(kilde):
    """lov-2005-06-17-64 → https://lovdata.no/eli/lov/2005/06/17/64/nor"""
    art, rest = kilde.split("-", 1)
    return f"https://lovdata.no/eli/{art}/" + rest.replace("-", "/") + "/nor"


def kilde_for(fil, m):
    return f"fasit:tjenester/{m['gjenbruk']}" if m.get("gjenbruk") else f"fasit:tjenester/{fil}:{m['id']}"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default="regelide")
    ap.add_argument("--batch", type=int, default=30)
    a = ap.parse_args()

    tjenester = []  # (gruppe, fil, art, rad)
    klager_for = defaultdict(list)
    for gruppe, fil in FILER.items():
        d = json.loads((TJENESTER / fil).read_text(encoding="utf-8"))
        for m in d["mastere"]:
            tjenester.append((gruppe, fil, "master", m))
        for t in d["tilleggstyper"]:
            tjenester.append((gruppe, fil, "tilleggstype", t))
        for k in d.get("klager", []):
            for del_ in k["deler"]:
                for f in del_["forsteinstans"]:
                    klager_for[(f["fasit"], f["id"])].append({
                        "klage_id": k["id"], "tittel": k["tittel"], "hjemmel_tekst": k["hjemmel_tekst"],
                        "kant_hjemmel": (del_.get("kant") or {}).get("hjemmel"), "klageinstans": "statsforvalteren",
                        "ekstern": k.get("ekstern"), "unntak": k.get("unntak")})

    # Lovteksten til hjemlene (ledd eller paragraf) fra korpuset.
    eider = set()
    for _, _, art, m in tjenester:
        for h in m.get("hjemler", []):
            eider.add(eli(h["kilde"]) + "/" + h["eid"])
    tekst = {}
    liste = sorted(eider)
    for i in range(0, len(liste), 300):
        del_ = liste[i:i + 300]
        # Noden, barna og barnebarna (paragraf → ledd → punkt), via parent_node_id, som er indeksert.
        sql = ("select n.eid, n.overskrift, concat_ws(' ', n.tekst, (select string_agg(concat_ws(' ', c.tekst, (select string_agg(g.tekst, ' ' "
               "order by g.sorteringsrekkefolge) from rettskilde_noder g where g.parent_node_id = c.\"Id\" and g.entitetsstatus='gjeldende')), ' ' "
               "order by c.sorteringsrekkefolge) from rettskilde_noder c where c.parent_node_id = n.\"Id\" and c.entitetsstatus='gjeldende')) tekst "
               f"from rettskilde_noder n where n.entitetsstatus='gjeldende' and n.eid in ({','.join(lit(e) for e in del_)})")
        for r in q(a.db, sql):
            tekst[r["eid"]] = ((r["overskrift"] + ": ") if r["overskrift"] else "") + (r["tekst"] or "")[:900]

    # Klageregler i de samme lovene (hint, ikke fasit).
    lover = sorted({eli(h["kilde"]) for _, _, _, m in tjenester for h in m.get("hjemler", [])})
    klageregler = defaultdict(list)
    sql = ("select distinct k.hjemmel_eid, left(n.tekst, 220) tekst from strukturkanter k left join rettskilde_noder n on n.eid = k.hjemmel_eid "
           "and n.entitetsstatus='gjeldende' where k.entitetsstatus='gjeldende' and k.typekode='klage' and k.hjemmel_eid is not null "
           f"and ({' or '.join('k.hjemmel_eid like ' + lit(l + '/%') for l in lover)})")
    for r in q(a.db, sql):
        lov = r["hjemmel_eid"].split("/nor/")[0] + "/nor"
        klageregler[lov].append({"eid": r["hjemmel_eid"], "tekst": r["tekst"]})

    # Skjemaene som er koblet til masterens instanser (handling_tjenester), med dagens handlingstype.
    skjema = defaultdict(Counter)
    typer = defaultdict(Counter)
    sql = ("select m.oppdagelses_kilde kilde, h.navn, h.handlingstype from tjenester m join tjenester i on i.master_tjeneste_id = m.\"Id\" "
           "and i.entitetsstatus='gjeldende' join handling_tjenester ht on ht.tjeneste_id = i.\"Id\" join handlinger h on h.\"Id\" = ht.handling_id "
           "and h.entitetsstatus='gjeldende' where m.tjenestenivaa='master' and m.oppdagelses_kilde like 'fasit:tjenester/%'")
    for r in q(a.db, sql):
        skjema[r["kilde"]][r["navn"].strip()] += 1
        typer[r["kilde"]][r["handlingstype"]] += 1

    kort = []
    for gruppe, fil, art, m in tjenester:
        kilde = kilde_for(fil, m)
        hj = []
        for h in m.get("hjemler", []):
            e = eli(h["kilde"]) + "/" + h["eid"]
            hj.append({"kilde": h["kilde"], "eid": h["eid"], "tekst": tekst.get(e, "(ikke funnet i korpuset)")})
        lovene = sorted({eli(h["kilde"]) for h in m.get("hjemler", [])})
        s = skjema.get(kilde, Counter())
        kort.append({
            "id": m["id"], "gruppe": gruppe, "fasitfil": fil, "art": art, "tittel": m["tittel"],
            "pliktart": m.get("pliktart") or ("tillegg" if art == "tilleggstype" else None),
            "type": m.get("type"), "rolle": m.get("rolle"), "teller": m.get("teller"),
            "formal": m.get("formal"), "resultat": m.get("resultat"), "malgruppe": m.get("malgruppe"),
            "hjemmel_tekst": m.get("hjemmel_tekst"), "hjemler": hj, "hjemler_uloste": m.get("hjemler_uloste", []),
            "sentralisert": bool(m.get("sentralisert")),
            "klage_til_statsforvalteren": klager_for.get((fil, m["id"]), []),
            "klageregler_i_samme_lov": [x for l in lovene for x in klageregler.get(l, [])][:10],
            "skjema_koblet": {"antall": sum(s.values()), "titler": [{"tittel": t, "antall": n} for t, n in s.most_common(25)]},
            "navn_tilleggstype": m.get("navn") if art == "tilleggstype" else None,
        })

    ut = MAPPE / "forarbeid"
    ut.mkdir(exist_ok=True)
    for f in ut.glob("kort-*.json"):
        f.unlink()
    for i in range(0, len(kort), a.batch):
        nr = i // a.batch + 1
        (ut / f"kort-{nr:02d}.json").write_text(json.dumps({"batch": nr, "kort": kort[i:i + a.batch]}, ensure_ascii=False, indent=1) + "\n",
                                                 encoding="utf-8")
    print(len(kort), "kort i", (len(kort) + a.batch - 1) // a.batch, "filer;", sum(1 for k in kort if k["skjema_koblet"]["antall"]), "med skjema")
    print("handlingstyper på koblede skjema:", sum((typer[k] for k in typer), Counter()))


if __name__ == "__main__":
    main()

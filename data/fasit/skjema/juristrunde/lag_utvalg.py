"""Lager juristutvalget for skjemakoblingen (docs/40 §6, CLAUDE.md §23).

  python data/fasit/skjema/juristrunde/lag_utvalg.py <rapport.json> [<rapport.json> ...]

Rapporten er svaret fra POST /api/skjema/aktor-hjemmel (med resultatene). Utvalget er stratifisert per kilde: hjemmelen sikker (45),
aktøren sikker og hjemmelen usikker (25), aktøren usikker (15), trukket med fast frø. Lovteksten til de foreslåtte bestemmelsene hentes
fra den delte basen med bare SELECT, i en read only-transaksjon. Fila til juristen (utvalg-<kilde>.json) har verken modellererens
begrunnelser eller stratumet; nøkkelen (nokkel-<kilde>.json) har stratumet og sikkerheten per lag. Bare standardbiblioteket.
"""
import json
import os
import random
import subprocess
import sys
from pathlib import Path

MAPPE = Path(__file__).parent
FRO = 20261223
STRATA = [("hjemmel_sikker", 45), ("aktor_sikker_hjemmel_usikker", 25), ("aktor_usikker", 15)]


def stratum(r):
    if r["HjemmelSikkerhet"] == "sikker":
        return "hjemmel_sikker"
    if r["AktorSikkerhet"] == "sikker":
        return "aktor_sikker_hjemmel_usikker"
    return "aktor_usikker"


def lovtekst(eider):
    """Teksten til hver eId: leddet selv, eller leddene under en paragraf. Bare SELECT."""
    if not eider:
        return {}
    liste = ",".join("'" + e.replace("'", "''") + "'" for e in sorted(eider))
    sql = f"""begin read only;
select coalesce(json_object_agg(n.eid, coalesce(nullif(n.tekst, ''), (
  select string_agg(coalesce(b.nummer || ' ', '') || b.tekst, E'\\n' order by b.sorteringsrekkefolge)
  from rettskilde_noder b where b.parent_node_id = n."Id" and b.node_type in ('ledd', 'punkt')))), '{{}}')
from rettskilde_noder n where n.eid in ({liste});
commit;"""
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", os.environ.get("REGELIDE_DB", "regelide"), "-At"],
                        input=sql.encode("utf-8"), capture_output=True, check=True).stdout.decode("utf-8")
    linjer = [l for l in ut.splitlines() if l.startswith("{")]
    return json.loads(linjer[0]) if linjer else {}


def aktornavn(r):
    if not r["Aktorer"]:
        return r["AnsvarligForslag"]
    navn = sorted({a["Navn"] for a in r["Aktorer"]})
    return navn[0] if len(navn) == 1 else f"{navn[0]} (og {len(navn) - 1} andre med samme skjema)"


def main(rapporter):
    for sti in rapporter:
        d = json.loads(Path(sti).read_text(encoding="utf-8"))
        kilde = d["Kilde"]
        rng = random.Random(f"{FRO}:{kilde}")
        grupper = {}
        for r in d["Resultater"]:
            grupper.setdefault(stratum(r), []).append(r)
        valgt = []
        for navn, n in STRATA:
            g = sorted(grupper.get(navn, []), key=lambda r: r["EksternKildeId"])
            valgt += [(navn, r) for r in rng.sample(g, min(n, len(g)))]
        rng.shuffle(valgt)
        tekst = lovtekst({h["Eid"] for _, r in valgt for h in r["Hjemler"]})
        kort, nokkel = [], []
        for i, (navn, r) in enumerate(valgt, 1):
            kid = f"{kilde[:2]}{i:03d}"
            kort.append({
                "id": kid,
                "skjema": r["Navn"],
                "beskrivelse": r["Beskrivelse"],
                "tema": r["Tema"],
                "url": r["Url"],
                "utgiver": sorted({a["Navn"] for a in r["Aktorer"]})[:3] if r["Lag1Kilde"] == "kilde:tilbys_av" else None,
                "foreslatt": {
                    "art": r["Art"],
                    "ansvarlig": aktornavn(r),
                    "uten_lovhjemmel": r["UtenLovhjemmel"],
                    "hjemler": [{"rettskilde": h["Rettskilde"], "eli": h["Eli"], "eid": h["KortEid"], "etikett": h["Etikett"],
                                 "tekst": tekst.get(h["Eid"])} for h in r["Hjemler"]],
                },
            })
            nokkel.append({"id": kid, "ekstern_kilde_id": r["EksternKildeId"], "stratum": navn, "aktor": r["AktorSikkerhet"],
                           "hjemmel": r["HjemmelSikkerhet"], "aktor_grunn": r["AktorGrunn"], "hjemmel_grunn": r["HjemmelGrunn"]})
        (MAPPE / kilde).mkdir(exist_ok=True)
        (MAPPE / kilde / "utvalg.json").write_text(json.dumps({"kilde": kilde, "kort": kort}, ensure_ascii=False, indent=1), encoding="utf-8")
        (MAPPE / kilde / "nokkel.json").write_text(json.dumps({"kilde": kilde, "nokkel": nokkel}, ensure_ascii=False, indent=1), encoding="utf-8")
        print(kilde, len(kort), {n: sum(1 for x in nokkel if x["stratum"] == n) for n, _ in STRATA})


if __name__ == "__main__":
    main(sys.argv[1:])

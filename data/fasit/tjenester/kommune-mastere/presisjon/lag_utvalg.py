"""Trekker de to utvalgene for den uavhengige målingen (docs/41 §6), med faste frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg.py

A. 60 av de lovpålagte masterne i kommune-mastere.json (frø 20261225): hjemmel, nivå for lokal variasjon og formål/resultat. Juristrunden
   2026-12-24 brukte frø 20261224 på kandidatlista før rettelsene; dette er et nytt utvalg trukket etter at lista er rettet.
B. 60 av skjemaene som tildelingen gir en master eller en tilleggstype (frø 20261226): er tildelingen riktig?

Utvalgene skrives til utvalg-mastere.json og utvalg-skjema.json. Ingen database; bare fasitfila og forarbeidet for skjemaene.
"""
import json
import random
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
sys.path.insert(0, str(MAPPE.parent))
from tildeling import bygg_indeks, tildel  # noqa: E402

ROT = MAPPE.parents[4]
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
EIERE = ROT / "data" / "fasit" / "skjema" / "forarbeid" / "kommune_tjeneste" / "eiere.json"
FRO_A, FRO_B, N = 20261225, 20261226, 60


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    lovp = sorted((m for m in fasit["mastere"] if m["lovpalagt"]), key=lambda m: m["id"])
    a = random.Random(FRO_A).sample(lovp, N)
    utvalg_a = [{
        "id": m["id"], "tittel": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"], "rolle": m["rolle"], "formal": m["formal"],
        "resultat": m["resultat"], "malgruppe": m["malgruppe"], "hjemmel": m["hjemmel_tekst"],
        "hjemler_i_korpuset": [f"{fasit['kilder'][h['kilde']]}/{h['eid']}" for h in m["hjemler"]],
        "lokal_variasjon_niva": m["lokal_variasjon"]["niva"], "hjemmel_lokal_forskrift": m["lokal_variasjon"]["hjemmel_lokal_forskrift"],
        "lokalt_skjonn": m["lokal_variasjon"]["lokalt_skjonn"], "styres_av_lokal_plan": m["lokal_variasjon"]["styres_av_lokal_plan"],
        "lokal_pris": (m["lokal_pris"] or {}).get("hjemmel"), "betinget": m["betinget"],
    } for m in a]
    (MAPPE / "utvalg-mastere.json").write_text(json.dumps({"fro": FRO_A, "n": N, "populasjon": len(lovp), "utvalg": utvalg_a},
                                                          ensure_ascii=False, indent=1) + "\n", encoding="utf-8")

    indeks = bygg_indeks(fasit)
    eiere = json.loads(EIERE.read_text(encoding="utf-8"))
    navn = {m["id"]: m for m in fasit["mastere"]} | {t["id"]: t for t in fasit["tilleggstyper"]}
    tildelt = []
    for s in eiere["skjema"]:
        mal, regel, _ = tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])
        if mal:
            tildelt.append((s, mal, regel))
    tildelt.sort(key=lambda x: x[0]["handling_id"])
    b = random.Random(FRO_B).sample(tildelt, N)
    utvalg_b = [{
        "id": s["handling_id"], "skjemanavn": s["navn"], "url": s.get("url"), "kommune": eiere["aktorer"].get(s["aktor_id"], {}).get("navn"),
        "klynge": s["klynge_id"], "regel": regel,
        "tildelt": [{"id": x, "tittel": navn[x]["tittel"], "lovpalagt": navn[x].get("lovpalagt", False),
                     "formal": navn[x].get("formal"), "hjemmel": navn[x].get("hjemmel_tekst")} for x in mal],
    } for s, mal, regel in b]
    (MAPPE / "utvalg-skjema.json").write_text(json.dumps({"fro": FRO_B, "n": N, "populasjon": len(tildelt), "utvalg": utvalg_b},
                                                         ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"A: {N} av {len(lovp)} lovpålagte mastere. B: {N} av {len(tildelt)} tildelte skjema.")


if __name__ == "__main__":
    main()

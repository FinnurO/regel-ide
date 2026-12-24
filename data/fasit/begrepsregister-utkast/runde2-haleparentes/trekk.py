"""Fast utvalg av 60 rettede M1-termer (hale-parentesen tatt ut). Frø 2412 + 1 = 2413.
  python -I brr-trekk.py <kandidater.json> <utvalg.json>
"""
import json, random, sys
FRO = 2413
d = json.load(open(sys.argv[1], encoding="utf-8"))
rng = random.Random(FRO)
utvalg = rng.sample(sorted(d, key=lambda r: r["id"]), min(60, len(d)))
rader = []
for i, r in enumerate(utvalg, 1):
    rader.append({"nr": f"P-{i:02d}", "begrep_id": r["id"], "term": r["term"], "term_for": r["term_for"], "fjernet": r["fjernet"],
                  "lagret_definisjon": r["definisjon"], "hjemmel_lovreferanse_eid": r["lovreferanse_eid"], "eier": r["eier"],
                  "rettskilde": r["rettskilde"], "eli": r["eli"], "ansvarlig_departement": r["ansvarlig_departement"],
                  "nodetekst": r["node_tekst"], "overordnet_ledd": {"overskrift": r["forelder_overskrift"], "tekst": r["forelder_tekst"]},
                  "paragraf": {"overskrift": r["besteforelder_overskrift"], "tekst": r["besteforelder_tekst"]},
                  "forekomster": r["forekomster"], "tagger": r["tagger"]})
json.dump({"fro": FRO, "trukket": "2026-12-24", "populasjon": len(d), "rader": rader}, open(sys.argv[2], "w", encoding="utf-8"),
          ensure_ascii=False, indent=1)
print(len(rader), "av", len(d))

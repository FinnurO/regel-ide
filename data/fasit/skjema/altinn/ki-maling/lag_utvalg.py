"""Uavhengig måling av hjemmelen fra KI i kilde 4 (docs/40 §10, CLAUDE.md §23).

  python -I data/fasit/skjema/altinn/ki-maling/lag_utvalg.py

Populasjonen per kilde er skjemaene der KI ga minst én hjemmel (ingen regel, Hjemler ikke tom) i rapporten fra kjøringen med KI-stegene
(data/fasit/skjema/rapport/<kilde>.json). Utvalget er 50 per kilde, enkelt tilfeldig med fast frø, uten strata og uten å se på kontrollen.
Kortet har skjemaet, aktøren, arten og den foreslåtte hjemmelen med lovteksten, men ikke modellens begrunnelse, konfidens eller kontrollsvar.
Nøkkelen (nokkel.json) har det juristene ikke ser. Lovteksten hentes med bare SELECT (juristrunde/lag_utvalg.py). Bare standardbiblioteket.
"""
import json
import random
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
SKJEMA = MAPPE.parent.parent
sys.path.insert(0, str(SKJEMA / "juristrunde"))
import lag_utvalg as felles  # noqa: E402

KILDER = {"altinn_ressurs": "kr", "altinn_skjemaoversikt": "ko"}
FRO = "20261224:altinn:ki-hjemmel"
N = 50


def main():
    kort, nokkel, pop = [], [], {}
    for kilde, prefiks in KILDER.items():
        d = json.loads((SKJEMA / "rapport" / f"{kilde}.json").read_text(encoding="utf-8"))
        kand = sorted((r for r in d["Resultater"] if not r["Regel"] and r["Hjemler"]), key=lambda r: r["EksternKildeId"])
        pop[kilde] = len(kand)
        valgt = random.Random(f"{FRO}:{kilde}").sample(kand, min(N, len(kand)))
        tekst = felles.lovtekst({h["Eid"] for r in valgt for h in r["Hjemler"]})
        for i, r in enumerate(valgt, 1):
            kid = f"{prefiks}{i:03d}"
            kort.append({
                "id": kid, "kilde": kilde, "skjema": r["Navn"].strip(), "beskrivelse": r["Beskrivelse"], "url": r["Url"],
                "aktor": felles.aktornavn(r), "art": r["Art"],
                "foreslatt_hjemmel": [{"rettskilde": h["Rettskilde"], "bestemmelse": h["Etikett"], "eid": h["Eid"],
                                       "tekst": tekst.get(h["Eid"])} for h in r["Hjemler"]],
            })
            nokkel.append({"id": kid, "kilde": kilde, "ekstern_kilde_id": r["EksternKildeId"], "ekstern_id": r["EksternId"],
                           "kontroll": r["Kontroll"], "konfidens": r["Konfidens"], "aktor": r["AktorSikkerhet"],
                           "hjemler": [h["Eid"] for h in r["Hjemler"]]})
    (MAPPE / "utvalg.json").write_text(json.dumps({"fro": FRO, "populasjon": pop, "kort": kort}, ensure_ascii=False, indent=1) + "\n",
                                       encoding="utf-8")
    (MAPPE / "nokkel.json").write_text(json.dumps({"fro": FRO, "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(pop, len(kort), "kort")


if __name__ == "__main__":
    main()

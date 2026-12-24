"""Trekker utvalget for den nye, uavhengige målingen av hjemmelen etter hjemmelsrunden (docs/41 §7), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_hjemmel.py

[Ny, hjemmelsrunden 2026-12-27] 60 av alle 177 masterne (lovpålagte og kompetanser) i kommune-mastere.json, frø 20261227. Juristagentene får
bare navn, formål, resultat og hjemmelteksten, og korpuset. De har ikke sett rettingsrunden, rettelser.json eller tidligere målinger.
Skriver utvalg-hjemmel.json. Ingen database.
"""
import json
import random
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
FRO, N = 20261227, 60


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    pop = sorted(fasit["mastere"], key=lambda m: m["id"])
    utvalg = random.Random(FRO).sample(pop, N)
    ut = [{"id": m["id"], "navn": m["tittel"], "formal": m["formal"], "resultat": m["resultat"], "hjemmel": m["hjemmel_tekst"]} for m in utvalg]
    (MAPPE / "utvalg-hjemmel.json").write_text(json.dumps({"fro": FRO, "n": N, "populasjon": len(pop),
        "populasjon_beskrivelse": "Alle masterne i kommune-mastere.json (lovpålagte og kompetanser), etter hjemmelsrunden 2026-12-27.",
        "utvalg": ut}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{N} av {len(pop)} mastere.")


if __name__ == "__main__":
    main()

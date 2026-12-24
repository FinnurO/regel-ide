"""Trekker utvalget for den uavhengige målingen av variasjonsnivået og formål/resultat etter nivårunden (docs/41 §7), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_niva.py

[Ny, nivårunden 2026-12-24] 60 av alle 177 masterne (lovpålagte og kompetanser) i kommune-mastere.json, frø 20261229, trukket etter at
nivårunden er rettet inn. Juristagentene får bare navn, hjemmel, nivået med hjemmelen for lokal forskrift, formål og resultat, og korpuset.
De har ikke sett nivårunden, rettelser.json eller tidligere målinger. Skriver utvalg-niva.json. Ingen database.
"""
import json
import random
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
FRO, N = 20261229, 60


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    pop = sorted(fasit["mastere"], key=lambda m: m["id"])
    utvalg = random.Random(FRO).sample(pop, N)
    ut = [{"id": m["id"], "navn": m["tittel"], "hjemmel": m["hjemmel_tekst"], "niva": m["lokal_variasjon"]["niva"],
           "hjemmel_lokal_forskrift": m["lokal_variasjon"]["hjemmel_lokal_forskrift"], "formal": m["formal"], "resultat": m["resultat"]}
          for m in utvalg]
    (MAPPE / "utvalg-niva.json").write_text(json.dumps({"fro": FRO, "n": N, "populasjon": len(pop),
        "populasjon_beskrivelse": "Alle masterne i kommune-mastere.json (lovpålagte og kompetanser), etter nivårunden 2026-12-24.",
        "utvalg": ut}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{N} av {len(pop)} mastere.")


if __name__ == "__main__":
    main()

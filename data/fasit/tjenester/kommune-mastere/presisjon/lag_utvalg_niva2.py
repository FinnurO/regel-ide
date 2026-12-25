"""Trekker utvalget for den uavhengige målingen av variasjonsnivået etter nivårunde 2 (docs/41 §7), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_niva2.py

[Ny, nivårunde 2 2026-12-25] 60 av alle 177 masterne (lovpålagte og kompetanser) i kommune-mastere.json, nytt frø 20261241 (valgt før
trekningen og ikke brukt før i repoet), trukket etter at rettingsrunden i nivårunde 2 er ført inn. Juristagentene får navn, område, pliktart,
hjemmel, formål og resultat (som kontekst), nivået med hjemmelen for lokal forskrift, lokalt skjønn, betinget, styres av lokal plan og
lokal pris, definisjonene og korpuset. De har ikke sett nivårundene, rettelser.json, merknadene eller tidligere målinger. Skriver
utvalg-niva2.json. Ingen database.
"""
import json
import random
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
FRO, N = 20261241, 60


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    pop = sorted(fasit["mastere"], key=lambda m: m["id"])
    utvalg = random.Random(FRO).sample(pop, N)
    ut = [{"id": m["id"], "navn": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"], "hjemmel": m["hjemmel_tekst"],
           "formal": m["formal"], "resultat": m["resultat"], "niva": m["lokal_variasjon"]["niva"],
           "hjemmel_lokal_forskrift": m["lokal_variasjon"]["hjemmel_lokal_forskrift"], "lokalt_skjonn": m["lokal_variasjon"]["lokalt_skjonn"],
           "styres_av_lokal_plan": m["lokal_variasjon"]["styres_av_lokal_plan"], "betinget": m["betinget"],
           "lokal_pris": m["lokal_pris"] and {"hjemmel": m["lokal_pris"]["hjemmel"], "form": m["lokal_pris"]["form"]}}
          for m in utvalg]
    (MAPPE / "utvalg-niva2.json").write_text(json.dumps({"fro": FRO, "n": N, "populasjon": len(pop),
        "populasjon_beskrivelse": "Alle masterne i kommune-mastere.json (lovpålagte og kompetanser), etter rettingsrunden i nivårunde 2 2026-12-25.",
        "utvalg": ut}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{N} av {len(pop)} mastere.")


if __name__ == "__main__":
    main()

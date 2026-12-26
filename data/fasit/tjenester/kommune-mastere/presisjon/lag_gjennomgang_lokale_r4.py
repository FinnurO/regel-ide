"""Trekker gjennomgangsutvalget for runde 4 av koblingen av lokale regler (docs/41 §6.5), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_gjennomgang_lokale_r4.py <sti til lfx-lokale-regler.json>

[Ny, runde 4 2026-12-26] Gjennomgangen skal finne feilmønstrene i helheten, ikke måle den. Populasjonen er alle postene som er koblet til minst
én master etter runde 3 (avvik/lokale-regler-oversikt.json før rettingene i runde 4). 150 poster, frø 20261260, delt i tre bunker à 50 for tre
gjennomgangsagenter. Utvalget og svarene brukes til å rette reglene og er derfor ikke en måling; målingen gjøres etterpå på nye utvalg med egne
frø (lag_utvalg_lokale_r4.py). Skriver gjennomgang-lokale-r4.json. Ingen database.
"""
import json
import random
import sys
from pathlib import Path

from lag_utvalg_lokale_r2 import AVVIK, FASIT, MAPPE, OVERSIKT, kort

N = 150
FRO = 20261260


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    bib = {p["id"]: p for p in json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["poster"]}
    oversikt = json.loads(OVERSIKT.read_text(encoding="utf-8"))
    typer = {a["id"]: a["type"] for a in json.loads(AVVIK.read_text(encoding="utf-8"))["avvik"]}
    per_id = {m["id"]: m for m in json.loads(FASIT.read_text(encoding="utf-8"))["mastere"]}
    pop = sorted((p for p in oversikt["poster"] if p["mastere"]), key=lambda p: p["id"])
    utv = random.Random(FRO).sample(pop, N)
    ut = {"runde": 4, "formal": "gjennomgang for å finne feilmønstre, ikke måling", "fro": FRO, "n": N, "populasjon": len(pop),
          "bunker": {str(b + 1): [kort(p, bib, per_id, typer) for p in utv[b * 50:(b + 1) * 50]] for b in range(3)}}
    (MAPPE / "gjennomgang-lokale-r4.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(N, "av", len(pop))


if __name__ == "__main__":
    main()

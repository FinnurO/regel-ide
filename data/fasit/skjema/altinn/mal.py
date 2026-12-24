"""Presisjonen i kildelaget for kilde 4 (docs/40 §10): juristrunde/mal.py på mappa altinn/juristrunde/.

  python data/fasit/skjema/altinn/mal.py

Skriver altinn/juristrunde/maling.json. Kort i nokkel.json under «utelatt_fra_maling» (testapper som testregelen utelater fra hele
populasjonen) er ikke med.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "juristrunde"))
import mal  # noqa: E402

mal.MAPPE = Path(__file__).resolve().parent / "juristrunde"

if __name__ == "__main__":
    mal.main("--detalj" in sys.argv)

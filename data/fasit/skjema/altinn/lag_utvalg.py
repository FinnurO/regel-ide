"""Juristutvalget for kildelaget i kilde 4 (ressursregisteret, docs/40 §10).

  python data/fasit/skjema/altinn/lag_utvalg.py data/fasit/skjema/rapport/altinn_ressurs.json data/fasit/skjema/rapport/altinn_skjemaoversikt.json

Samme kort og nøkkel som juristrunde/lag_utvalg.py, men andre strata og egen mappe (altinn/juristrunde/). Kildelaget gjør aktøren
sikker for alle skjema med eier i katalogen, og hjemmelen sikker der kilden selv viser til en paragraf eller et ledd. Utvalget per kilde
er derfor 25 med hjemmelen sikker og 25 med bare aktøren sikker, med samme faste frø som før. Aktøren måles på alle 50, hjemmelen på de 25.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "juristrunde"))
import lag_utvalg  # noqa: E402

lag_utvalg.MAPPE = Path(__file__).resolve().parent / "juristrunde"
lag_utvalg.STRATA = [("hjemmel_sikker", 25), ("aktor_sikker_hjemmel_usikker", 25)]

if __name__ == "__main__":
    lag_utvalg.main(sys.argv[1:])

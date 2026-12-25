"""Trekker utvalget til den uavhengige målingen av skjemakoblingen etter skjemarunden (docs/41 §7).

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_skjema2.py

Enkelt tilfeldig utvalg (frø 20261230, n = 120) blant alle skjema som er tildelt en master eller en tilleggstype etter skjemarundens regler.
Utvalget trekkes før svarene, og alle 120 måles; ingen delmengde velges etterpå. Skriver utvalg-skjema2.json.
"""
import json
import random
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
sys.path.insert(0, str(MAPPE.parent / "skjemarunde"))
from felles import last, maalkontekst, tildelinger  # noqa: E402

FRO, N = 20261230, 120


def main():
    fasit, eiere = last()
    T = sorted(((s, mal) for s, mal, _, _ in tildelinger(fasit, eiere) if mal), key=lambda x: x[0]["handling_id"])
    ctx = maalkontekst(fasit)
    valgt = random.Random(FRO).sample(T, N)
    aktorer = eiere["aktorer"]
    rader = [{
        "id": s["handling_id"], "skjemanavn": " ".join(s["navn"].split()), "url": s.get("url"), "kommune": aktorer.get(s["aktor_id"], {}).get("navn"),
        "tildelt": [dict(id=m, **{k: ctx[m].get(k) for k in ("tittel", "omrade", "pliktart", "formal", "resultat", "hjemmel")}) for m in mal],
    } for s, mal in sorted(valgt, key=lambda x: x[0]["handling_id"])]
    (MAPPE / "utvalg-skjema2.json").write_text(json.dumps({"fro": FRO, "n": N, "populasjon": len(T), "utvalg": rader}, ensure_ascii=False,
                                                          indent=1) + "\n", encoding="utf-8")
    print("utvalg", N, "populasjon", len(T), "flere mål", sum(len(r["tildelt"]) > 1 for r in rader),
          "tillegg", sum(r["tildelt"][0]["id"].startswith("tl-") for r in rader))


if __name__ == "__main__":
    main()

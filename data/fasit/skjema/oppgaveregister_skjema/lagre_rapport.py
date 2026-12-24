"""Lagrer svaret fra POST /api/skjema/aktor-hjemmel som rapport i data/fasit/skjema/rapport/<kilde>.json (docs/40 §3).

  python -I data/fasit/skjema/oppgaveregister_skjema/lagre_rapport.py <svar.json>

API-et svarer med camelCase; rapportene i repoet har egenskapsnavnene fra C#-postene (PascalCase), som eksporten og juristskriptene leser.
Nøklene i ordbøkene (PerArt, PerGrunn osv.) er data og endres ikke. Bare standardbiblioteket.
"""
import json
import sys
from pathlib import Path

ORDBOKER = {"perArt", "aktorPerSikkerhet", "hjemmelPerSikkerhet", "perGrunn", "ukjenteAktorer", "ukjenteLover"}


def pascal(x, ordbok=False):
    if isinstance(x, list):
        return [pascal(v) for v in x]
    if isinstance(x, dict):
        if ordbok:
            return dict(x)
        return {k[:1].upper() + k[1:]: pascal(v, k in ORDBOKER) for k, v in x.items()}
    return x


def main(sti):
    d = pascal(json.loads(Path(sti).read_text(encoding="utf-8")))
    ut = Path(__file__).resolve().parents[1] / "rapport" / f"{d['Kilde']}.json"
    ut.write_text(json.dumps(d, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(ut, d["Skjema"], "skjema,", d["Koblede"], "koblet")


if __name__ == "__main__":
    main(sys.argv[1])

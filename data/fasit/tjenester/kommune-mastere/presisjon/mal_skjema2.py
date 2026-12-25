"""Regner ut den uavhengige målingen av skjemakoblingen etter skjemarunden (docs/41 §7) fra svarene til to nye juristagenter.

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_skjema2.py

Utvalget er utvalg-skjema2.json (frø 20261230, n = 120, enkelt tilfeldig blant alle tildelte skjema). Agentene C1 og C2 hadde ikke sett
skjemarunden, rettelsene eller tidligere målinger. Et skjema er riktig bare når begge sier «riktig»; «usikker» og «feil» teller som feil.
Wilson 95 %. Skriver maling-skjema2.json, som lag_kommune_mastere.py leser.
"""
import json
from pathlib import Path

from mal import maal

MAPPE = Path(__file__).resolve().parent


def les(navn):
    return {v["id"]: v for v in json.loads((MAPPE / navn).read_text(encoding="utf-8"))["vurderinger"]}


def main():
    us = json.loads((MAPPE / "utvalg-skjema2.json").read_text(encoding="utf-8"))
    c1, c2 = les("svar-skjema2-c1.json"), les("svar-skjema2-c2.json")
    ider = [s["id"] for s in us["utvalg"]]
    assert set(ider) == set(c1) == set(c2), "svarene dekker ikke utvalget"
    begge = [i for i in ider if c1[i]["svar"] == "riktig" and c2[i]["svar"] == "riktig"]
    navn = {s["id"]: s["skjemanavn"] for s in us["utvalg"]}
    ut = {
        "beskrivelse": "Uavhengig måling av skjemakoblingen etter skjemarunden. Enkelt tilfeldig utvalg blant alle tildelte skjema; to nye "
                       "juristagenter (C1, C2) som ikke hadde sett skjemarunden, rettelsene eller tidligere målinger. Riktig = begge sier riktig; "
                       "usikker teller som feil.",
        "fro": us["fro"], "populasjon": us["populasjon"],
        "begge": maal(len(begge), len(ider)),
        "c1": maal(sum(c1[i]["svar"] == "riktig" for i in ider), len(ider)),
        "c2": maal(sum(c2[i]["svar"] == "riktig" for i in ider), len(ider)),
        "ikke_riktig": [{"id": i, "skjemanavn": navn[i], "c1": c1[i]["svar"], "c2": c2[i]["svar"],
                         "begrunnelse": c1[i]["begrunnelse"] if c1[i]["svar"] != "riktig" else c2[i]["begrunnelse"]}
                        for i in ider if i not in begge],
    }
    (MAPPE / "maling-skjema2.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("skjema", ut["begge"], "C1", ut["c1"]["presisjon"], "C2", ut["c2"]["presisjon"])
    for x in ut["ikke_riktig"]:
        print(" ", x["c1"], x["c2"], x["skjemanavn"])


if __name__ == "__main__":
    main()

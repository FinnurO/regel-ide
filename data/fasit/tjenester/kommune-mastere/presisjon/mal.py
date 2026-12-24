"""Regner ut presisjonen i den uavhengige målingen (docs/41 §6) fra svarene til de fire juristagentene.

  python data/fasit/tjenester/kommune-mastere/presisjon/mal.py

Et element er riktig bare når begge agentene sier «riktig»; «usikker» og «feil» teller som feil. Wilson 95 %. Terskelen er presisjon ≥ 0,9 og
nedre grense ≥ 0,8 (CLAUDE.md §15). Skriver maling.json, som lag_kommune_mastere.py leser for å merke dimensjonene sikre eller usikre.
"""
import json
import math
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TERSKEL, NEDRE = 0.9, 0.8


def wilson(k, n, z=1.96):
    if n == 0:
        return [0.0, 0.0]
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return [round(m - h, 3), round(m + h, 3)]


def maal(riktige, n):
    w = wilson(riktige, n)
    p = round(riktige / n, 3)
    return {"riktige": riktige, "n": n, "presisjon": p, "wilson95": w, "over_terskel": p >= TERSKEL and w[0] >= NEDRE}


def les(navn):
    return {v["id"]: v for v in json.loads((MAPPE / navn).read_text(encoding="utf-8"))["vurderinger"]}


def main():
    ut = {"beskrivelse": "Uavhengig måling 2026-12-24 etter juristrundens rettelser. To juristagenter per utvalg, uten tilgang til juristrundens "
                         "filer. Riktig = begge sier riktig; usikker teller som feil.", "terskel": TERSKEL, "nedre_grense": NEDRE}
    um = json.loads((MAPPE / "utvalg-mastere.json").read_text(encoding="utf-8"))
    a1, a2 = les("svar-mastere-a1.json"), les("svar-mastere-a2.json")
    ider = [m["id"] for m in um["utvalg"]]
    assert set(ider) == set(a1) == set(a2), "svarene dekker ikke utvalget"
    mastere = {"fro": um["fro"], "populasjon": um["populasjon"], "dimensjoner": {}, "begge_riktig": {}}
    for dim in ("b_hjemmel", "c_niva", "d_formal_resultat"):
        begge = [i for i in ider if a1[i][dim]["svar"] == "riktig" and a2[i][dim]["svar"] == "riktig"]
        mastere["dimensjoner"][dim] = {
            "begge": maal(len(begge), len(ider)),
            "a1": maal(sum(a1[i][dim]["svar"] == "riktig" for i in ider), len(ider)),
            "a2": maal(sum(a2[i][dim]["svar"] == "riktig" for i in ider), len(ider)),
            "enige_feil": sorted(i for i in ider if a1[i][dim]["svar"] != "riktig" and a2[i][dim]["svar"] != "riktig"),
            "uenige": sorted(i for i in ider if (a1[i][dim]["svar"] == "riktig") != (a2[i][dim]["svar"] == "riktig")),
        }
        mastere["begge_riktig"][dim] = sorted(begge)
    ut["mastere"] = mastere

    us = json.loads((MAPPE / "utvalg-skjema.json").read_text(encoding="utf-8"))
    b1, b2 = les("svar-skjema-b1.json"), les("svar-skjema-b2.json")
    sider = [s["id"] for s in us["utvalg"]]
    assert set(sider) == set(b1) == set(b2), "svarene dekker ikke utvalget"
    begge = [i for i in sider if b1[i]["svar"] == "riktig" and b2[i]["svar"] == "riktig"]
    ut["skjema"] = {
        "fro": us["fro"], "populasjon": us["populasjon"],
        "begge": maal(len(begge), len(sider)),
        "b1": maal(sum(b1[i]["svar"] == "riktig" for i in sider), len(sider)),
        "b2": maal(sum(b2[i]["svar"] == "riktig" for i in sider), len(sider)),
        "enige_feil": sorted(i for i in sider if b1[i]["svar"] != "riktig" and b2[i]["svar"] != "riktig"),
        "uenige": sorted(i for i in sider if (b1[i]["svar"] == "riktig") != (b2[i]["svar"] == "riktig")),
    }
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for dim, d in mastere["dimensjoner"].items():
        print(dim, d["begge"], "A1", d["a1"]["presisjon"], "A2", d["a2"]["presisjon"], "enige feil", d["enige_feil"], "uenige", len(d["uenige"]))
    print("skjema", ut["skjema"]["begge"], "B1", ut["skjema"]["b1"]["presisjon"], "B2", ut["skjema"]["b2"]["presisjon"])


if __name__ == "__main__":
    main()

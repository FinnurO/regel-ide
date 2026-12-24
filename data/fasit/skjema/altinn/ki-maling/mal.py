"""Måler hjemmelen fra KI i kilde 4 ut fra de to uavhengige juristene (docs/40 §10).

  python -I data/fasit/skjema/altinn/ki-maling/mal.py

Leser utvalg.json, nokkel.json og runde1-<jurist>-<del>.json. Et kort er riktig bare når begge juristene sier «riktig»; «delvis»,
«feil» og «uavklart» teller som feil. Tallene per jurist står også, og samsvaret mellom dem. Delmengdene (kontrollen sa ja eller delvis) er
bare beskrivende: de er valgt etter at resultatene var kjent og kan ikke gjøre hjemmelen sikker uten en ny, uavhengig måling.
Wilson 95 % som i juristrunde/mal.py. Skriver maling.json. Bare standardbiblioteket.
"""
import json
import math
from pathlib import Path

MAPPE = Path(__file__).resolve().parent


def wilson(k, n, z=1.96):
    if n == 0:
        return [0.0, 0.0]
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return [round(max(0, m - h), 2), round(min(1, m + h), 2)]


def tall(liste):
    k, n = sum(liste), len(liste)
    return {"riktige": k, "n": n, "presisjon": round(k / n, 3) if n else None, "wilson95": wilson(k, n)}


def main():
    nokkel = {x["id"]: x for x in json.loads((MAPPE / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    vurd = {"a": {}, "b": {}}
    for f in sorted(MAPPE.glob("runde1-*.json")):
        d = json.loads(f.read_text(encoding="utf-8"))
        for v in d["vurderinger"]:
            vurd[d["jurist"]][v["id"]] = v
    ut = {"regel": "riktig bare når begge juristene sier «riktig»; delvis, feil og uavklart teller som feil", "kilder": {}}
    for kilde in ("altinn_ressurs", "altinn_skjemaoversikt"):
        ids = sorted(i for i, x in nokkel.items() if x["kilde"] == kilde)
        mangler = [i for i in ids if i not in vurd["a"] or i not in vurd["b"]]
        assert not mangler, mangler
        ra = {i: vurd["a"][i]["hjemmel"] == "riktig" for i in ids}
        rb = {i: vurd["b"][i]["hjemmel"] == "riktig" for i in ids}
        begge = {i: ra[i] and rb[i] for i in ids}
        k = {"vurdert": len(ids), "hjemmel": tall(list(begge.values())), "jurist_a": tall(list(ra.values())),
             "jurist_b": tall(list(rb.values())), "minst_en_jurist": tall([ra[i] or rb[i] for i in ids]),
             "samsvar_riktig_ikke_riktig": round(sum(ra[i] == rb[i] for i in ids) / len(ids), 3),
             "fordeling": {j: {s: sum(1 for i in ids if vurd[j][i]["hjemmel"] == s) for s in ("riktig", "delvis", "feil", "uavklart")}
                           for j in ("a", "b")},
             "beskrivende_per_kontroll": {s: tall([begge[i] for i in ids if nokkel[i]["kontroll"] == s])
                                          for s in sorted({nokkel[i]["kontroll"] for i in ids})}}
        ut["kilder"][kilde] = k
    alle = [i for i in nokkel]
    ut["samlet"] = tall([vurd["a"][i]["hjemmel"] == "riktig" and vurd["b"][i]["hjemmel"] == "riktig" for i in alle])
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(ut, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()

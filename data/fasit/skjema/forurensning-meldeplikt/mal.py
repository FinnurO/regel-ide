"""Måler mønsteret forurensningsforskriften-meldeplikt ut fra de to uavhengige juristene (docs/40 §15). Kopi av kildehjemmel/mal.py, med
«usikker» som egen verdi (teller som feil).

  python -I data/fasit/skjema/forurensning-meldeplikt/mal.py

Leser utvalg.json, nokkel.json og runde1-<jurist>-<del>.json. Et kort er riktig bare når begge juristene sier «riktig»; «delvis», «feil»,
«uavklart» og «usikker» teller som feil. Et mønster er over terskelen når presisjonen er minst 0,9 og nedre Wilson-grense (95 %) minst 0,8. Tallene per
kilde er bare beskrivende: mønsteret måles og godkjennes samlet, og en delmengde valgt etter resultatet kan ikke gjøres sikker uten en ny,
uavhengig måling. Wilson 95 % som i juristrunde/mal.py. Skriver maling.json. Bare standardbiblioteket.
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
    return [round(max(0, m - h), 2), round(min(1, m + h), 2)]


def tall(liste):
    k, n = sum(liste), len(liste)
    return {"riktige": k, "n": n, "presisjon": round(k / n, 3) if n else None, "wilson95": wilson(k, n)}


def main():
    nokkel = {x["id"]: x for x in json.loads((MAPPE / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    pop = json.loads((MAPPE / "utvalg.json").read_text(encoding="utf-8"))["populasjon"]
    vurd = {"a": {}, "b": {}}
    for f in sorted(MAPPE.glob("runde1-*.json")):
        d = json.loads(f.read_text(encoding="utf-8"))
        for v in d["vurderinger"]:
            vurd[d["jurist"]][v["id"]] = v
    mangler = [i for i in nokkel if i not in vurd["a"] or i not in vurd["b"]]
    assert not mangler, mangler
    ut = {"regel": "riktig bare når begge juristene sier «riktig»; delvis, feil, uavklart og usikker teller som feil",
          "terskel": f"presisjon ≥ {TERSKEL} og nedre Wilson 95 % ≥ {NEDRE}", "monstre": {}}
    for m in sorted({x["monster"] for x in nokkel.values()}):
        ids = sorted(i for i, x in nokkel.items() if x["monster"] == m)
        ra = {i: vurd["a"][i]["hjemmel"] == "riktig" for i in ids}
        rb = {i: vurd["b"][i]["hjemmel"] == "riktig" for i in ids}
        begge = {i: ra[i] and rb[i] for i in ids}
        h = tall(list(begge.values()))
        ut["monstre"][m] = {
            "populasjon": pop[m], "vurdert": len(ids), "hjemmel": h,
            "over_terskelen": h["presisjon"] >= TERSKEL and h["wilson95"][0] >= NEDRE,
            "jurist_a": tall(list(ra.values())), "jurist_b": tall(list(rb.values())),
            "samsvar_riktig_ikke_riktig": round(sum(ra[i] == rb[i] for i in ids) / len(ids), 3),
            "fordeling": {j: {s: sum(1 for i in ids if vurd[j][i]["hjemmel"] == s) for s in ("riktig", "delvis", "feil", "uavklart", "usikker")}
                          for j in ("a", "b")},
            "beskrivende_per_kilde": {k: tall([begge[i] for i in ids if nokkel[i]["kilde"] == k])
                                      for k in sorted({nokkel[i]["kilde"] for i in ids})},
            "ikke_riktige": [{"id": i, "a": vurd["a"][i]["hjemmel"], "b": vurd["b"][i]["hjemmel"],
                              "riktig_hjemmel": vurd["a"][i].get("riktig_hjemmel") or vurd["b"][i].get("riktig_hjemmel")}
                             for i in ids if not begge[i]],
        }
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for m, v in ut["monstre"].items():
        print(m, v["hjemmel"], v["over_terskelen"], v["beskrivende_per_kilde"])


if __name__ == "__main__":
    main()

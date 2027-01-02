"""Måler handlingstypen ut fra de to uavhengige juristene (docs/40 §16).

  python -I data/fasit/skjema/handlingstype/mal.py

Leser nokkel.json, utvalg.json og runde1-<jurist>-<del>.json. Et kort er riktig bare når begge juristene sier «riktig»; «feil» og «usikker»
teller som feil. Handlingstypen og utfort_av måles hver for seg, per målegruppe og spor. Et spor er over terskelen når presisjonen er minst 0,9
og nedre Wilson-grense (95 %, eksakt) minst 0,8 (prosjekteierens avgjørelse 2027-01-02: terskelen gjelder sporet, ikke handlingen). Skriver
maling.json, som SkjemaHandlingstypeTjeneste leser. Bare standardbiblioteket.
"""
import json
import math
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TERSKEL, NEDRE = 0.9, 0.8


def wilson(k, n, z=1.96):
    if n == 0:
        return (0.0, 0.0)
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return (max(0.0, m - h), min(1.0, m + h))


def tall(liste):
    k, n = sum(liste), len(liste)
    if n == 0:
        return None
    lo, hi = wilson(k, n)
    p = k / n
    return {"riktige": k, "n": n, "presisjon": round(p, 3), "wilson95": [round(lo, 2), round(hi, 2)], "nedre_eksakt": round(lo, 6),
            "over_terskelen": p >= TERSKEL and lo >= NEDRE}


def main():
    nk = json.loads((MAPPE / "nokkel.json").read_text(encoding="utf-8"))
    nokkel = {x["id"]: x for x in nk["nokkel"]}
    pop = json.loads((MAPPE / "utvalg.json").read_text(encoding="utf-8"))["populasjon"]
    vurd = {"a": {}, "b": {}}
    for f in sorted(MAPPE.glob("runde1-*.json")):
        d = json.loads(f.read_text(encoding="utf-8"))
        for v in d["vurderinger"]:
            vurd[d["jurist"]][v["id"]] = v
    mangler = [i for i in nokkel if i not in vurd["a"] or i not in vurd["b"]]
    assert not mangler, f"{len(mangler)} kort mangler svar: {mangler[:10]}"
    ut = {"regel": "riktig bare når begge juristene sier «riktig»; feil og usikker teller som feil",
          "terskel": f"presisjon ≥ {TERSKEL} og nedre Wilson 95 % ≥ {NEDRE} (eksakt), per målegruppe og spor",
          "fro": nk["fro"], "versjon": nk["versjon"], "promptversjon": nk["promptversjon"], "spor": {}, "uenige": [], "ikke_riktige": []}
    for g, s in sorted({(x["gruppe"], x["spor"]) for x in nokkel.values()}):
        ids = sorted(i for i, x in nokkel.items() if x["gruppe"] == g and x["spor"] == s)
        ht_ = {i: vurd["a"][i]["handlingstype"] == "riktig" and vurd["b"][i]["handlingstype"] == "riktig" for i in ids}
        ua_ids = [i for i in ids if nokkel[i]["utfort_av"] is not None]
        ua = {i: vurd["a"][i].get("utfort_av") == "riktig" and vurd["b"][i].get("utfort_av") == "riktig" for i in ua_ids}
        versjoner = {nokkel[i]["malt_versjon"] for i in ids}
        assert len(versjoner) == 1, (g, s, versjoner)
        ut["spor"].setdefault(g, {})[s] = {
            "populasjon": pop[g][s], "vurdert": len(ids), "malt_versjon": versjoner.pop(),
            "handlingstype": tall(list(ht_.values())), "utfort_av": tall(list(ua.values())),
            "jurist_a": tall([vurd["a"][i]["handlingstype"] == "riktig" for i in ids]),
            "jurist_b": tall([vurd["b"][i]["handlingstype"] == "riktig" for i in ids]),
        }
        for i in ids:
            a, b = vurd["a"][i], vurd["b"][i]
            if not ht_[i]:
                ut["ikke_riktige"].append({"id": i, "gruppe": g, "spor": s, "forslag": nokkel[i]["handlingstype"] or nokkel[i]["utfall"],
                                           "a": a["handlingstype"], "b": b["handlingstype"],
                                           "a_riktig": a.get("riktig_handlingstype"), "b_riktig": b.get("riktig_handlingstype"),
                                           "a_grunnlag": a.get("grunnlag"), "b_grunnlag": b.get("grunnlag")})
            if a["handlingstype"] != b["handlingstype"]:
                ut["uenige"].append(i)
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for g, ss in ut["spor"].items():
        for s, v in ss.items():
            h, u = v["handlingstype"], v["utfort_av"]
            print(f"{g:30} {s:20} type {h['riktige']}/{h['n']} {h['presisjon']} {h['wilson95']} {'SIKKER' if h['over_terskelen'] else '-'}"
                  + (f"   utfort_av {u['riktige']}/{u['n']} {'SIKKER' if u['over_terskelen'] else '-'}" if u else ""))


if __name__ == "__main__":
    main()

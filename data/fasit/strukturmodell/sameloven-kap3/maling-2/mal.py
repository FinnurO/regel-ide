"""Regner ut den nye målingen av kantfila for sameloven kap. 3 (docs/37 §17.5) fra svarene til de to juristagentene.

  python data/fasit/strukturmodell/sameloven-kap3/maling-2/mal.py [--utvalg utvalg.json] [--a1 svar-a1.json] [--a2 svar-a2.json] [--ut maling.json]

[Ny, 2026-12-24] Utvalget er 60 av kantene i den delte basen (lag_utvalg.py, fast frø). To nye juristagenter (a1, a2) som ikke har sett
juristrunde 1 og 2, kantfila eller modellererens begrunnelser, vurderer hvert kort i fem dimensjoner (aktør, rolle, område, kompetanse, hjemmel).
Et kort er riktig bare når begge sier riktig; «usikker» og «feil» teller som feil. Wilson 95 %. Terskelen er presisjon ≥ 0,9 og nedre grense
≥ 0,8, som for kommunemasterne (docs/41 §6). Kommunekontrollen (kommunebinding.json) rapporteres for seg og er ikke med i nevneren.
"""
import argparse
import json
import math
from collections import Counter
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TERSKEL, NEDRE = 0.9, 0.8


def wilson(k, n, z=1.96):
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
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--utvalg", default="utvalg.json")
    ap.add_argument("--a1", default="svar-a1.json")
    ap.add_argument("--a2", default="svar-a2.json")
    ap.add_argument("--ut", default="maling.json")
    a = ap.parse_args()
    u = les(a.utvalg)
    s1, s2 = les(a.a1), les(a.a2)
    v1 = {v["id"]: v for v in s1["vurderinger"]}
    v2 = {v["id"]: v for v in s2["vurderinger"]}
    ider = [k["id"] for k in u["kort"]]
    assert set(ider) == set(v1) == set(v2), "svarene dekker ikke utvalget"
    begge = [i for i in ider if v1[i]["svar"] == "riktig" and v2[i]["svar"] == "riktig"]
    ikke = {i: {"a1": v1[i]["svar"], "a2": v2[i]["svar"], "a1_monster": v1[i].get("feilmonster"), "a2_monster": v2[i].get("feilmonster"),
                "a1_begrunnelse": v1[i]["begrunnelse"], "a2_begrunnelse": v2[i]["begrunnelse"]} for i in ider if i not in begge}
    dim = Counter(f"{d}:{a}" for i in ikke for a, v in (("a1", v1[i]), ("a2", v2[i])) for d, s in (v.get("dimensjoner") or {}).items() if s != "ok")
    kb = {a: [x for x in s.get("kommunebinding", []) if x["svar"] != "riktig"] for a, s in (("a1", s1), ("a2", s2))}
    ut = {
        "beskrivelse": "Ny måling 2026-12-24 av kantene fra sameloven-kap3 slik de står i den delte basen, etter rettingene fra juristrunde 1. "
                       "To nye juristagenter som ikke har sett juristrundene, kantfila eller modellererens begrunnelser; bare korpuset, ikke "
                       "lovdata.no. Riktig = begge sier riktig i alle fem dimensjoner; usikker teller som feil.",
        "dato": "2026-12-24", "fro": u["fro"], "populasjon": u["populasjon"], "terskel": TERSKEL, "nedre_grense": NEDRE,
        "begge": maal(len(begge), len(ider)),
        "a1": maal(sum(v1[i]["svar"] == "riktig" for i in ider), len(ider)),
        "a2": maal(sum(v2[i]["svar"] == "riktig" for i in ider), len(ider)),
        "begge_riktig": begge,
        "ikke_riktig": ikke,
        "dimensjoner_ikke_ok": dict(sorted(dim.items())),
        "kommunebinding": {"kanter": len(s1.get("kommunebinding", [])), "ikke_riktig": kb,
                           "mangler_eller_overskudd": {"a1": s1.get("kommunebinding_mangler_eller_overskudd", []),
                                                       "a2": s2.get("kommunebinding_mangler_eller_overskudd", [])}},
        "utenfor_malingen": "Fasitkantene u280, u281 og u282 (§ 2-11) har en annen oppdagelseskilde og er ikke i populasjonen. De venter på et "
                            "menneske: u280 og u281 avvises, u282 revideres eller avvises (feil departement; den riktige kanten er s02).",
    }
    (MAPPE / a.ut).write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("begge", ut["begge"], "a1", ut["a1"]["presisjon"], "a2", ut["a2"]["presisjon"], "ikke riktig", sorted(ikke), "kommuner", kb)


if __name__ == "__main__":
    main()

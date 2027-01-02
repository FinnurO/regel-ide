"""Måler hjemmelen i forurensningsforskriften for de seks mastertjenestene ut fra de to uavhengige juristene i hver runde (CLAUDE.md §23).

  python -I data/fasit/tjenester/forurensning-masterhjemmel/mal.py

Runde 1: utvalg.json, nokkel.json, runde1-a.json og runde1-b.json. Runde 2: runde2/utvalg.json, runde2/nokkel.json, runde2/svar-c.json og
runde2/svar-d.json. Et kort er riktig bare når begge juristene sier «riktig»; «delvis», «feil» og «usikker» teller som uenig. Seks mastere er
hele populasjonen. En master får den nye hjemmelen bare når begge juristene i runde 2 sa riktig; ellers beholder den kapittelhenvisningen, og
saken står som uklarhet. Regelen er over terskelen når presisjonen er minst 0,9 og nedre Wilson-grense (95 %) minst 0,8. Terskelen gjelder
regelen, ikke den enkelte masteren, også når hele populasjonen er vurdert (prosjekteierens avgjørelse 2027-01-02): under terskelen står
hjemmelen som usikker. Skriver maling.json, som lag_kommune_mastere.py og lag_fsm_mastere.py leser. Bare standardbiblioteket.
"""
import json
import math
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TERSKEL, NEDRE = 0.9, 0.8
DATO = "2027-01-02"
RUNDER = {
    "1": {"mappe": MAPPE, "forslag": "forslag.json", "svar": {"a": "runde1-a.json", "b": "runde1-b.json"}},
    "2": {"mappe": MAPPE / "runde2", "forslag": "forslag-runde2.json", "svar": {"c": "svar-c.json", "d": "svar-d.json"}},
}


def wilson(k, n, z=1.96):
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return [round(max(0, m - h), 2), round(min(1, m + h), 2)]


def tall(liste):
    k, n = sum(liste), len(liste)
    return {"riktige": k, "n": n, "presisjon": round(k / n, 3), "wilson95": wilson(k, n)}


def runde(navn, r):
    nokkel = {x["id"]: x for x in json.loads((r["mappe"] / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    fro = json.loads((r["mappe"] / "utvalg.json").read_text(encoding="utf-8"))["fro"]
    svar = {}
    for jurist, fil in r["svar"].items():
        svar[jurist] = {v["id"]: v for v in json.loads((r["mappe"] / fil).read_text(encoding="utf-8"))["vurderinger"]}
        mangler = set(nokkel) - set(svar[jurist])
        assert not mangler, f"runde {navn}, jurist {jurist}: mangler {sorted(mangler)}"
    j1, j2 = r["svar"]
    per_master = {}
    for kid, n in sorted(nokkel.items(), key=lambda x: x[1]["master"]):
        v1, v2 = svar[j1][kid], svar[j2][kid]
        per_master[n["master"]] = {
            "kort": kid, "gruppe": n["gruppe"], "paragrafer": n["paragrafer"],
            "svar": {j1: v1["hjemmel"], j2: v2["hjemmel"]},
            "begge_riktig": v1["hjemmel"] == "riktig" and v2["hjemmel"] == "riktig",
            "riktig_hjemmel": {j1: v1.get("riktig_hjemmel"), j2: v2.get("riktig_hjemmel")},
            "grunnlag": {j1: v1["grunnlag"], j2: v2["grunnlag"]},
        }
    h = tall([p["begge_riktig"] for p in per_master.values()])
    return {
        "fro": fro, "forslag": r["forslag"], "jurister": list(r["svar"]), "hjemmel": h,
        "over_terskelen": h["presisjon"] >= TERSKEL and h["wilson95"][0] >= NEDRE,
        "per_jurist": {j: tall([svar[j][k]["hjemmel"] == "riktig" for k in nokkel]) for j in r["svar"]},
        "per_master": per_master,
    }


def main():
    ut = {"beskrivelse": "Hjemmelen i forurensningsforskriften (FOR-2004-06-01-931) for de seks mastertjenestene som bare viste til kapitler "
                         "(prosjekteierens avgjørelse 2027-01-02). Hele populasjonen er vurdert i begge rundene. Runde 2 er målingen av det som "
                         "står i fasitfilene; runde 1 var målingen av det første forslaget.",
          "dato": DATO, "regel": "riktig bare når begge juristene sier «riktig»; delvis, feil og usikker teller som uenig",
          "terskel": f"presisjon ≥ {TERSKEL} og nedre Wilson 95 % ≥ {NEDRE}", "runder": {n: runde(n, r) for n, r in RUNDER.items()}}
    siste = ut["runder"][max(ut["runder"])]
    ut["vedtatt"] = sorted(m for m, p in siste["per_master"].items() if p["begge_riktig"])
    ut["uklarheter"] = sorted(m for m, p in siste["per_master"].items() if not p["begge_riktig"])
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for n, r in ut["runder"].items():
        print(f"runde {n}: {r['hjemmel']} over terskelen: {r['over_terskelen']}")
    print("vedtatt:", ut["vedtatt"], "uklarheter:", ut["uklarheter"])


if __name__ == "__main__":
    main()

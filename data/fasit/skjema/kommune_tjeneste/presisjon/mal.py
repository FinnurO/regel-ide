"""Måler presisjonen i skjemakoblingen for kommunenes skjema (kilde 5) ut fra presisjonsutvalget (docs/40 §6).

  python data/fasit/skjema/kommune_tjeneste/presisjon/mal.py [--rapport <rapport.json>]

Leser nokkel.json og runde1-*.json. Presisjon per lag: andelen «riktig» blant kortene som er sikre i laget; «delvis» og «uavklart» teller
som ikke riktig. Skriver maling.json med k, n, Wilson 95 % og presisjonen per stratum. Med --rapport kontrolleres det at sikkerheten i
nøkkelen (regnet ut fra regellaget) er den samme som i rapporten fra kjøringen.
"""
import argparse
import json
import math
from datetime import date
from pathlib import Path

MAPPE = Path(__file__).resolve().parent


def pascal(x):
    """API-et svarer med camelCase; de lagrede rapportene har PascalCase. Begge godtas."""
    if isinstance(x, dict):
        return {(k[:1].upper() + k[1:]): (v if k[:1].islower() and k in ("perArt", "perGrunn", "aktorPerSikkerhet", "hjemmelPerSikkerhet", "ukjenteAktorer", "ukjenteLover") else pascal(v)) for k, v in x.items()}
    if isinstance(x, list):
        return [pascal(v) for v in x]
    return x


def wilson(k, n, z=1.96):
    if n == 0:
        return [0.0, 0.0]
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return [round(max(0, m - h), 2), round(min(1, m + h), 2)]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--rapport")
    a = ap.parse_args()
    nokkel = {x["id"]: x for x in json.loads((MAPPE / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    vurd = {}
    for f in sorted(MAPPE.glob("runde1-*.json")):
        for v in json.loads(f.read_text(encoding="utf-8"))["vurderinger"]:
            vurd[v["id"]] = v
    if a.rapport:
        res = {}
        for r in pascal(json.loads(Path(a.rapport).read_text(encoding="utf-8")))["Resultater"]:
            for x in r["Aktorer"]:
                res[x["HandlingId"]] = r
        avvik = [i for i, n in nokkel.items() if n["handling_id"] in res and (
            res[n["handling_id"]]["AktorSikkerhet"] != n["aktor"] or res[n["handling_id"]]["HjemmelSikkerhet"] != n["hjemmel"])]
        mangler = [i for i, n in nokkel.items() if n["handling_id"] not in res]
        print("kontroll mot rapporten: avvik", avvik, "mangler", mangler)
    ut = {"kilde": "kommune_tjeneste", "dato": date.today().isoformat(), "vurdert": len(vurd)}
    for lag in ("aktor", "hjemmel"):
        sikre = [(nokkel[i], v) for i, v in vurd.items() if nokkel[i][lag] == "sikker"]
        k = sum(1 for _, v in sikre if v[lag] == "riktig")
        per = {}
        for n, v in sikre:
            s = per.setdefault(n["stratum"], [0, 0])
            s[0] += v[lag] == "riktig"
            s[1] += 1
        ut[lag] = {"riktige": k, "n": len(sikre), "presisjon": round(k / len(sikre), 3), "wilson95": wilson(k, len(sikre)),
                   "per_stratum": {s: {"riktige": x[0], "n": x[1]} for s, x in per.items()},
                   "feil": [{"id": n["id"], "regel": n["regel"], "vurdering": v[lag], "grunnlag": v.get("grunnlag")}
                            for n, v in sikre if v[lag] != "riktig"]}
        print(lag, k, "/", len(sikre), round(k / len(sikre), 3), wilson(k, len(sikre)), {s: x for s, x in per.items()})
    # Etter innsnevringen (innsnevring.json): samme utvalg uten klyngene som ble gjort usikre. Målt på det samme utvalget som avdekket
    # feilen, så tallet er optimistisk; målingen over er den som gjelder.
    inn = json.loads((MAPPE / "innsnevring.json").read_text(encoding="utf-8"))["klynger"]
    sikre = [(nokkel[i], v) for i, v in vurd.items() if nokkel[i]["hjemmel"] == "sikker" and nokkel[i]["klynge"] not in inn]
    k = sum(1 for _, v in sikre if v["hjemmel"] == "riktig")
    ut["hjemmel_etter_innsnevring"] = {"riktige": k, "n": len(sikre), "presisjon": round(k / len(sikre), 3), "wilson95": wilson(k, len(sikre)),
                                       "merk": "Samme utvalg som avdekket feilen; optimistisk."}
    print("hjemmel etter innsnevring", k, "/", len(sikre), wilson(k, len(sikre)))
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

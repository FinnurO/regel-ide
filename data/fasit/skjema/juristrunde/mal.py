"""Måler presisjonen i skjemakoblingen ut fra juristrunden (docs/40 §6).

  python data/fasit/skjema/juristrunde/mal.py [--detalj]

Leser <kilde>/nokkel.json, <kilde>/runde*.json (siste runde per kort gjelder) og rapporten data/fasit/skjema/rapport/<kilde>.json.
Presisjon per kilde og lag: andelen «riktig» blant kortene som er sikre i laget. «delvis» teller som ikke riktig. Skriver maling.json
med k, n og Wilson 95 %. Med --detalj: presisjonen per signal (konfidens, kontroll, kontrollens aktørsvar, art) for å sette terskelen.
"""
import json
import math
import sys
from pathlib import Path

MAPPE = Path(__file__).parent
RAPPORT = MAPPE.parent / "rapport"


def wilson(k, n, z=1.96):
    if n == 0:
        return [0.0, 0.0]
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return [round(max(0, m - h), 2), round(min(1, m + h), 2)]


def les(kilde):
    nokkel = {x["id"]: x for x in json.loads((MAPPE / kilde / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    vurd = {}
    for f in sorted((MAPPE / kilde).glob("runde*.json")):
        for v in json.loads(f.read_text(encoding="utf-8"))["vurderinger"]:
            vurd[v["id"]] = v
    rapport = {r["EksternKildeId"]: r for r in json.loads((RAPPORT / f"{kilde}.json").read_text(encoding="utf-8"))["Resultater"]}
    return [(nokkel[i], v, rapport.get(nokkel[i]["ekstern_kilde_id"])) for i, v in vurd.items() if i in nokkel]


def main(detalj):
    ut = {}
    for kilde in sorted(p.name for p in MAPPE.iterdir() if (p / "nokkel.json").exists()):
        rader = les(kilde)
        if not rader:
            continue
        res = {"vurdert": len(rader)}
        for lag in ("aktor", "hjemmel"):
            sikre = [(n, v, r) for n, v, r in rader if n[lag] == "sikker"]
            k = sum(1 for _, v, _ in sikre if v[lag] == "riktig")
            usikre = [(n, v, r) for n, v, r in rader if n[lag] == "usikker"]
            res[lag] = {"riktige": k, "n": len(sikre), "presisjon": round(k / len(sikre), 3) if sikre else None, "wilson95": wilson(k, len(sikre)),
                        "usikre_riktige": sum(1 for _, v, _ in usikre if v[lag] == "riktig"), "usikre_n": len(usikre)}
            if detalj:
                print(f"\n{kilde} {lag}: {k}/{len(sikre)}  (usikre: {res[lag]['usikre_riktige']}/{len(usikre)})")
                for felt in ("Konfidens", "Kontroll", "KontrollAktor", "Art", "UtenLovhjemmel"):
                    grupper = {}
                    for n, v, r in rader:
                        if r is None:
                            continue
                        g = grupper.setdefault(str(r[felt]), [0, 0, 0, 0])
                        g[0] += v[lag] == "riktig"; g[1] += 1
                        if n[lag] == "sikker":
                            g[2] += v[lag] == "riktig"; g[3] += 1
                    print(f"  {felt}: " + ", ".join(f"{x}={a}/{b} (sikre {c}/{d})" for x, (a, b, c, d) in sorted(grupper.items())))
        ut[kilde] = res
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1), encoding="utf-8")
    print(json.dumps(ut, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main("--detalj" in sys.argv)

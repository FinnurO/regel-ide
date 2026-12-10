"""Regner resultatet av juristrunden på monster:fdb-statlige (to runder) og skriver resultat.json.
Kjør: python resultat.py

Runde 1: runde1/utfordringer.json. Runde 2: runde2/replikk.json (H02 er målt på nytt etter rettingen av kortet). Presisjon = riktig/(riktig+feil),
usikre utenfor nevneren. Wilson 95 % med samme regning som data/fasit/presisjon.py.
"""
import json, math
from decimal import ROUND_HALF_UP, Decimal
from pathlib import Path

HER = Path(__file__).parent
Z = 1.96


def rund(x, d): return float(Decimal(repr(x)).quantize(Decimal(1).scaleb(-d), rounding=ROUND_HALF_UP))


def tall(k, n, usikre=0):
    if n == 0: return {"riktig": 0, "n": 0, "usikre": usikre}
    p = k / n
    nevner = 1 + Z * Z / n
    midt = (p + Z * Z / (2 * n)) / nevner
    halv = Z * math.sqrt(p * (1 - p) / n + Z * Z / (4 * n * n)) / nevner
    return {"riktig": k, "n": n, "usikre": usikre, "presisjon": rund(p, 3), "wilson95": [rund(max(0, midt - halv), 2), rund(min(1, midt + halv), 2)]}


def tell(klasser):
    k = sum(1 for x in klasser if x == "riktig")
    f = sum(1 for x in klasser if x == "feil")
    return tall(k, k + f, sum(1 for x in klasser if x == "usikker"))


r1 = {u["id"]: u for u in json.loads((HER / "runde1/utfordringer.json").read_text(encoding="utf-8"))}
r2 = {u["id"]: u for u in json.loads((HER / "runde2/replikk.json").read_text(encoding="utf-8"))}
kort = {k["id"]: k for k in json.loads((HER / "inndata.json").read_text(encoding="utf-8"))["kort"]}

H = sorted(i for i in r1 if i[0] == "H")
S = sorted(i for i in r1 if i[0] == "S")
C = sorted(i for i in r1 if i[0] == "C")

funn = []
for i in H:
    mf = (r2.get(i) or {}).get("maling_funn") or r1[i]["maling_funn"]
    grupper = {g["g"]: g for g in kort[i]["funn_grupper"]}
    assert sorted(m["g"] for m in mf) == sorted(grupper), i
    for m in mf:
        g = grupper[m["g"]]
        funn.append({"kort": i, "g": m["g"], "oppgitt_type": g["type"], "rettskilde": g["rettskilde"], "rettskilde_eli": g.get("rettskilde_eli"),
                     "maling": m["maling"], "riktig_type": m["riktig_type"], "merknad": m["merknad"]})

ledd = [r1[i]["maling_aktor"] for i in H + S] + [r1[i]["maling_departement"] for i in H + S]
res = {
    "sak": "#557 (docs/37 §11), juristrunde på monster:fdb-statlige",
    "dato": "2026-12-10",
    "database": "regelide (delt, bare lesing)",
    "malt_av": "ki-jurist",
    "merknad": "To runder. Presisjon = riktig/(riktig+feil), usikre utenfor nevneren, Wilson 95 %. H02 er målt på nytt i runde 2 fordi kortet slo "
               "sammen to instrukser med samme tittel (rettet i inndata.py). Juristens klasser er ikke endret av modellereren.",
    "resultat": {
        "ledd_aktor_og_R_H_og_S": tell(ledd),
        "H_aktor": tell([r1[i]["maling_aktor"] for i in H]),
        "H_departement": tell([r1[i]["maling_departement"] for i in H]),
        "S_aktor": tell([r1[i]["maling_aktor"] for i in S]),
        "S_departement": tell([r1[i]["maling_departement"] for i in S]),
        "H_funngrupper": tell([f["maling"] for f in funn]),
        "H_funngrupper_typen_alene": tell(["riktig" if f["riktig_type"] == f["oppgitt_type"] else "feil" for f in funn]),
        "C_riktig_holdt_tilbake": tell([r1[i]["maling_c"] for i in C]),
    },
    "per_type": {},
    "c_forslag": {i: r1[i]["forslag"] for i in C},
    "funngrupper": funn,
}
for t in ("H1 instruks", "H2 oppretting", "H3 navnevedtak"):
    res["per_type"][t] = tell([f["maling"] for f in funn if f["oppgitt_type"] == t])
(HER / "resultat.json").write_text(json.dumps(res, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
for k, v in res["resultat"].items(): print(k, v)
for k, v in res["per_type"].items(): print(k, v)

"""Måler presisjonen for Oppgaveregisteret ut fra juristrunden (docs/40 §8.1).

  python -I data/fasit/skjema/oppgaveregister_skjema/juristrunde/mal.py

Leser nokkel.json og utvalg.json (utvalg 1), nokkel2.json og utvalg2.json (utvalg 2, signalet «ki_i_register»), nokkel3.json og
utvalg3.json (utvalg 3, uavhengig måling av delmengden), ki-steg.json og runde*.json (runde 1 i åtte deler, så runde 2; den siste
vurderingen per kort gjelder). Skriver maling.json.
Aktøren og hjemmelen måles hver for seg, per stratum og samlet for det som er sikkert i laget. «delvis» teller som feil (den første
bestemmelsen skal selv gi grunnlaget, lesingen juristagenten valgte i runde 2). Tolletatens kort (stratum «tolletaten») er ikke trukket og
måles ikke. Wilson 95 % som i data/fasit/skjema/juristrunde/mal.py. Bare standardbiblioteket.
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
    kort = {x["id"]: x for x in json.loads((MAPPE / "utvalg.json").read_text(encoding="utf-8"))["kort"]}
    for n in ("2", "3"):
        if (MAPPE / f"utvalg{n}.json").exists():
            nokkel.update({x["id"]: x for x in json.loads((MAPPE / f"nokkel{n}.json").read_text(encoding="utf-8"))["nokkel"]})
            kort.update({x["id"]: x for x in json.loads((MAPPE / f"utvalg{n}.json").read_text(encoding="utf-8"))["kort"]})
    ki = json.loads((MAPPE.parent / "ki-steg.json").read_text(encoding="utf-8"))["ki"]
    vurd = {}
    for f in sorted(MAPPE.glob("runde*.json")):
        for v in json.loads(f.read_text(encoding="utf-8"))["vurderinger"]:
            vurd[v["id"]] = {**vurd.get(v["id"], {}), **{k: x for k, x in v.items() if x is not None}}
    malt = {i: v for i, v in vurd.items() if nokkel[i]["stratum"] != "tolletaten"}
    ut = {"vurdert": len(malt), "per_stratum": {}}
    for s in ("register", "ki_aktor_sikker", "aktor_usikker", "ki_i_register", "ki_forskrift_uavhengig"):
        ids = [i for i in malt if nokkel[i]["stratum"] == s]
        ut["per_stratum"][s] = {"n": len(ids), "aktor": tall([malt[i]["aktor"] == "riktig" for i in ids]),
                                "hjemmel": tall([malt[i]["hjemmel"] == "riktig" for i in ids])}
    # Det som publiseres som sikker hjemmel fra registeret: KI-valget når kontrollen sa ja, valget er blant registerets egne bestemmelser og
    # den første er en forskriftsbestemmelse. Målt direkte i utvalg 2, og i utvalg 1 ved juristens vurdering per bestemmelse (per_hjemmel)
    # av de samme bestemmelsene i registerlista (et uavhengig utvalg, trukket før signalet ble valgt).
    u2 = [malt[i]["hjemmel"] == "riktig" for i in malt if nokkel[i]["stratum"] == "ki_i_register"
          and "/forskrift/" in kort[i]["foreslatt"]["hjemler"][0]["eli"]]
    u1 = []
    for i in malt:
        if nokkel[i]["stratum"] != "register":
            continue
        e = ki.get(nokkel[i]["ekstern_id"])
        if not e or e["kontroll"] != "ja" or not e["hjemler"] or "/forskrift/" not in e["hjemler"][0]["eli"]:
            continue
        ph = {h["eid_full"]: p for h, p in zip(kort[i]["foreslatt"]["hjemler"], malt[i].get("per_hjemmel", []))}
        vs = [ph.get(h["eid"]) or next((p for x, p in ph.items() if h["eid"].startswith(x + "/")), None) for h in e["hjemler"]]
        if None in vs:
            continue
        u1.append(vs[0] == "grunnlag" and "feil" not in vs)
    ut["hjemmel_ki_forskrift_i_register"] = {**tall(u2 + u1), "utvalg2": tall(u2), "utvalg1_per_hjemmel": tall(u1)}
    # Utvalg 3: uavhengig måling av delmengden (45 av de 60 som ble publisert med en registerki-regel, ny jurist). Det er tallet som avgjør.
    ut["hjemmel_ki_forskrift_uavhengig"] = ut["per_stratum"]["ki_forskrift_uavhengig"]["hjemmel"]
    ut["hjemmel_ki_i_register_alle"] = ut["per_stratum"]["ki_i_register"]["hjemmel"]
    ut["aktor_sikre"] = tall([v["aktor"] == "riktig" for i, v in malt.items() if nokkel[i]["aktor"] == "sikker"])
    ut["aktor_usikre"] = tall([v["aktor"] == "riktig" for i, v in malt.items() if nokkel[i]["aktor"] == "usikker"])
    ut["hjemmel_register"] = ut["per_stratum"]["register"]["hjemmel"]
    # Lempeligere lesinger, for å se om noen delmengde av registerreglene når målet (ingen gjør det).
    reg = [i for i in malt if nokkel[i]["stratum"] == "register"]
    ph = {i: list(zip(kort[i]["foreslatt"]["hjemler"], malt[i].get("per_hjemmel", []))) for i in reg}
    ut["hjemmel_register_varianter"] = {
        "grunnlaget_finnes_og_ingen_feil": tall([any(p == "grunnlag" for _, p in ph[i]) and all(p != "feil" for _, p in ph[i]) for i in reg]),
        "forskrift_forst": tall([bool(ph[i]) and sorted(ph[i], key=lambda x: 0 if "/forskrift/" in x[0]["eli"] else 1)[0][1] == "grunnlag"
                                 and all(p != "feil" for _, p in ph[i]) for i in reg]),
        "en_bestemmelse": tall([malt[i]["hjemmel"] == "riktig" for i in reg if len(ph[i]) == 1]),
    }
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(ut, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()

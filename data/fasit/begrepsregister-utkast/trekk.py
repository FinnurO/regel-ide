"""Stratifisert utvalg av begrepene fra definisjonsbestemmelsene (M1/M11), fordelt på departement. Frø 2412.

  python -I trekk.py <kandidater.json> <utvalg.json>

kandidater.json er en SELECT mot den delte basen (begreper med oppdagelses_kilde forekomst:%, forekomsten, noden og rettskilden; bare lesing).
M1: 45, minst 2 per departement, resten etter andel. M11: 25, minst 1 per departement.
"""
import json, random, sys, collections
FRO = 2412
d = json.load(open(sys.argv[1], encoding="utf-8"))
rng = random.Random(FRO)

def fordel(rader, n, minimum):
    grupper = collections.defaultdict(list)
    for r in rader: grupper[r["eier"]].append(r)
    navn = sorted(grupper)
    kvote = {g: min(minimum, len(grupper[g])) for g in navn}
    rest = n - sum(kvote.values())
    tot = sum(len(grupper[g]) - kvote[g] for g in navn)
    andeler = {g: rest * (len(grupper[g]) - kvote[g]) / tot for g in navn}
    for g in navn: kvote[g] += int(andeler[g])
    # største rest får de siste plassene
    for g in sorted(navn, key=lambda g: -(andeler[g] - int(andeler[g])))[: n - sum(kvote.values())]:
        kvote[g] += 1
    ut = []
    for g in navn:
        ut += rng.sample(sorted(grupper[g], key=lambda r: r["id"]), kvote[g])
    return ut

m1 = [r for r in d if r["oppdagelses_kilde"] == "forekomst:M1"]
m11 = [r for r in d if r["oppdagelses_kilde"] == "forekomst:M11"]
utvalg = [("M1", r) for r in fordel(m1, 45, 2)] + [("M11", r) for r in fordel(m11, 25, 1)]
rader = []
for i, (m, r) in enumerate(utvalg, 1):
    rader.append({
        "nr": f"{m}-{i:02d}",
        "begrep_id": r["id"], "monster": m, "term": r["term"], "lagret_definisjon": r["definisjon"],
        "hjemmel_lovreferanse_eid": r["lovreferanse_eid"], "eier": r["eier"],
        "rettskilde": r["rettskilde"], "eli": r["eli"], "doctype": r["doctype"],
        "ansvarlig_departement": r["ansvarlig_departement"], "vedtatt_av": r["vedtatt_av"],
        "forekomst_node_eid": r["node_eid"], "term_i_teksten": r["begrep_original"],
        "nodetekst": r["node_tekst"],
        "overordnet_ledd": {"overskrift": r["forelder_overskrift"], "tekst": r["forelder_tekst"]},
        "paragraf": {"overskrift": r["besteforelder_overskrift"], "tekst": (r["besteforelder_tekst"] or "")[:1500]},
        "antall_forekomster": r["antall_forekomster"],
    })
json.dump({"fro": FRO, "trukket": "2026-12-24", "populasjon": {"M1": len(m1), "M11": len(m11)},
           "fordeling": {f"{k[0]} {k[1]}": v for k, v in sorted(collections.Counter((x["monster"], x["eier"]) for x in rader).items())},
           "rader": rader}, open(sys.argv[2], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(rader))

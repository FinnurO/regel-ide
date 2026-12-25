"""Trekker rettingsrundens stratifiserte utvalg av tildelte skjema (docs/41 §7, skjemarunden), og navnelistene til gjennomgangen.

  python data/fasit/tjenester/kommune-mastere/skjemarunde/lag_utvalg_runde1.py

Utvalget (frø 20261229) er ikke en måling. Det er stratifisert per klynge, slik at alle klynger med tildelte skjema er med:
- delte klynger (fordelt per skjemanavn) er overrepresentert: minst 8 per klynge og minst ett skjema per regel som har truffet;
- tilskuddsklyngene (tilleggstyper per navn): minst ett per type;
- øvrige klynger: 2 % av skjemaene, minst 1 og høyst 8.
Skriver utvalg-runde1-g1..g5.json (per juristgruppe, se felles.py) og navneliste-g1..g5.txt: alle distinkte skjemanavn per klynge med antall
og tildeling, til gjennomgangen av hele mønstre.
"""
import collections
import json
import random

from felles import MAPPE, gruppe, last, maalkontekst, tildelinger

FRO = 20261229


def main():
    fasit, eiere = last()
    T = [(s, mal, regel) for s, mal, regel, _ in tildelinger(fasit, eiere) if mal]
    T.sort(key=lambda x: x[0]["handling_id"])
    delte = set(fasit["skjemaregler"]["delte_klynger"])
    tillegg = set(fasit["skjemaregler"]["tillegg_klynger"])
    rng = random.Random(FRO)
    perk = collections.defaultdict(list)
    for x in T:
        perk[x[0]["klynge_id"]].append(x)
    valgt = []
    for k in sorted(perk):
        rader = perk[k]
        if k in delte or k in tillegg:
            # Minst ett per regel (eller per tilleggstype), så fyll opp til minst 8 eller 4 %.
            perregel = collections.defaultdict(list)
            for x in rader:
                perregel[x[2] if k in delte else ",".join(x[1])].append(x)
            v = [rng.choice(perregel[r]) for r in sorted(perregel)]
            rest = [x for x in rader if x not in v]
            mal_n = max(8, round(len(rader) * 0.04))
            if len(v) < mal_n and rest:
                v += rng.sample(rest, min(len(rest), mal_n - len(v)))
        else:
            n = min(len(rader), max(1, min(8, round(len(rader) * 0.02))))
            v = rng.sample(rader, n)
        valgt += v
    aktorer = eiere["aktorer"]
    ctx = maalkontekst(fasit)
    grupper = collections.defaultdict(list)
    for s, mal, regel in sorted(valgt, key=lambda x: (x[0]["klynge_id"], x[0]["handling_id"])):
        grupper[gruppe(mal[0])].append({
            "id": s["handling_id"], "skjemanavn": s["navn"], "url": s.get("url"), "kommune": aktorer.get(s["aktor_id"], {}).get("navn"),
            "klynge": s["klynge_id"], "regel": regel, "tildelt": [dict(id=m, **{k: ctx[m][k] for k in ("tittel", "pliktart")}) for m in mal],
        })
    for g, rader in sorted(grupper.items()):
        (MAPPE / f"utvalg-runde1-{g}.json").write_text(json.dumps({"fro": FRO, "gruppe": g, "n": len(rader), "utvalg": rader},
                                                                 ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    # Navnelistene: alle distinkte navn per klynge, med antall og tildelingen.
    navn = collections.defaultdict(lambda: collections.defaultdict(collections.Counter))
    for s, mal, regel in T:
        navn[gruppe(mal[0])][s["klynge_id"]][(" ".join(s["navn"].split()), ",".join(mal))] += 1
    for g, kl in sorted(navn.items()):
        linjer = [f"# Navneliste {g}: alle distinkte skjemanavn per klynge (antall, navn). Tildelingen står i overskriften; "
                  "et navn med en annen tildeling enn klyngens vanligste har den i hakeparentes."]
        for k, v in sorted(kl.items()):
            perm = collections.Counter()
            for (n, m), c in v.items():
                perm[m] += c
            vanligst = perm.most_common(1)[0][0]
            linjer.append(f"\n## {k} (tildelt: {vanligst}; {sum(perm.values())} skjema)")
            for (n, m), c in sorted(v.items(), key=lambda x: (-x[1], x[0])):
                linjer.append(f"{c}\t{n}" + (f"\t[{m}]" if m != vanligst else ""))
        (MAPPE / f"navneliste-{g}.txt").write_text("\n".join(linjer) + "\n", encoding="utf-8")
    (MAPPE / "maalkontekst.json").write_text(json.dumps(ctx, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("utvalg", len(valgt), {g: len(r) for g, r in sorted(grupper.items())}, "populasjon", len(T),
          "delte", sum(1 for x in valgt if x[0]["klynge_id"] in delte))


if __name__ == "__main__":
    main()

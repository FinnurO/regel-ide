"""Trekker utvalget for den nye målingen av kantfila for sameloven kap. 3 etter rettingene (docs/37 §17.5), med fast frø.

  python data/fasit/strukturmodell/sameloven-kap3/maling-2/lag_utvalg.py [--fro N] [--n N] [--eksport fil] [--ut fil]

[Ny, 2026-12-24] Populasjonen er kantene med oppdagelseskilden `fasit:sameloven-kap3:` slik de står i den delte basen (`regelide`), lest med
SELECT (eksport.sql) til delt-base-2026-12-24.json. Fasitkantene u280, u281 og u282 (§ 2-11) har en annen oppdagelseskilde og er ikke med; de
venter på et menneske (avvis u280 og u281, revider eller avvis u282).

Kortene har feltene slik de står i basen, men ikke modellererens begrunnelse og kommentar (som runde 1). Sitatet er kantfilas (importen
krever at det står ordrett i hjemmelnoden).
Definisjonene av de nye klassene og beslutningene i kantfila følger med, slik at juristen har samme kontekst som modellereren (CLAUDE.md §23).
Skriver utvalg.json. Ingen database.
"""
import argparse
import json
import random
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KANTFIL = MAPPE.parent / "kanter.json"
FELT = ["kategori", "typekode", "fra", "fra_art", "til", "til_art", "objekt", "objekt_eli", "modalitet", "polaritet", "avgrensning_tekst",
        "normform", "undertype", "delegeringsadgang", "delegering_slutning", "gyldig_fra", "gyldig_til", "kunnskapsstatus", "tolkningsargumenter",
        "hjemmel_rettskilde", "hjemmel_eid", "hjemmel_nodetekst"]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--fro", type=int, default=20261224)
    ap.add_argument("--n", type=int, default=60)
    ap.add_argument("--eksport", default="delt-base-2026-12-24.json")
    ap.add_argument("--ut", default="utvalg.json")
    a = ap.parse_args()
    kanter = json.loads((MAPPE / a.eksport).read_text(encoding="utf-8"))
    fil = json.loads(KANTFIL.read_text(encoding="utf-8"))
    sitat = {k["id"]: k.get("sitat") for k in fil["kanter"]}
    klasser = {v["ny_klasse"]["term"]: v["ny_klasse"]["definisjon"] for v in fil["noder"].values() if "ny_klasse" in v}
    pop = sorted(kanter, key=lambda k: k["kid"])
    utvalg = sorted(random.Random(a.fro).sample(pop, a.n), key=lambda k: k["kid"])
    kort = []
    for k in utvalg:
        c = {"id": k["kid"], **{f: k[f] for f in FELT}, "sitat": sitat.get(k["kid"])}
        c["klassedefinisjoner"] = {t: klasser[t] for t in (k["fra"], k["til"]) if t in klasser}
        kort.append(c)
    ut = {"fro": a.fro, "n": a.n, "populasjon": len(pop), "eksport": a.eksport,
          "populasjon_beskrivelse": "Alle gjeldende kanter med oppdagelseskilden fasit:sameloven-kap3: i den delte basen (status maskinelt_foreslatt).",
          "beslutninger": fil["beslutninger"], "kort": kort}
    (MAPPE / a.ut).write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{a.n} av {len(pop)} kanter: {', '.join(c['id'] for c in kort)}")


if __name__ == "__main__":
    main()

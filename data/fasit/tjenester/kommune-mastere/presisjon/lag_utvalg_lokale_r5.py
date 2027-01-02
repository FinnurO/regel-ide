"""Trekker utvalgene for målingen av runde 5 av koblingen av lokale regler til kommunemasterne (docs/41 §6.6), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_lokale_r5.py <sti til lfx-lokale-regler.json>

[Ny, runde 5 2027-01-02] Frøene, delmengdene og populasjonen er skrevet her og lagt inn i repoet FØR trekningen. Ingen delmengde velges etter
resultatet. Populasjonen er postene i avvik/lokale-regler-oversikt.json etter rettingene og den forsiktige koblingen i runde 5:
- alle: alle postene som er koblet til minst én master (helheten), frø 20270121;
- sikre: postene som er kandidat for «sikker» (sikker_kandidat = true: i kriteriet som ble målt sikkert i runde 2, lokal forskrift med
  Lovdata-id fra kommunens egen lenke), frø 20270122. Ingen post står som sikker før denne målingen (runde 4 holdt ikke); holder delmengden
  terskelen her, merkes de sikre, ellers ingen.
Postene som er lest for å lage reglene, er tatt ut av begge populasjonene før trekningen: de 150 i gjennomgangen av runde 4 og de 240 i
målingene av runde 3 og 4 (de i runde 4 ble lest for å lage rettingene i runde 5). 60 poster i hver delmengde, trukket uavhengig.

Kortene har samme format som i runde 4. To nye juristagenter per delmengde, som ikke så rettingene eller tidligere målinger, vurderer hvert kort
(a) reell, vedtatt og gjeldende lokal regel for kommunen, (b) koblingen til alle masterne og avvikstypen. Riktig = begge sier riktig om (a) og
(b); usikker teller som feil. Terskel: presisjon minst 0,9 og nedre Wilson 95 % minst 0,8, regnet eksakt (mal_lokale_r5.py).
Skriver utvalg-lokale-r5.json. Ingen database.
"""
import json
import random
import sys
from pathlib import Path

from lag_utvalg_lokale_r2 import AVVIK, FASIT, IKS, MAPPE, OVERSIKT, kort

N = 60
FRO = {"alle": 20270121, "sikre": 20270122}
BESKRIVELSE = {
    "alle": "Alle postene som er koblet til minst én master etter rettingene og den forsiktige koblingen i runde 5 (helheten), uten postene "
            "som er lest for å lage reglene",
    "sikre": "Postene som er kandidat for «sikker» (sikker_kandidat = true) etter runde 5, uten postene som er lest for å lage reglene",
}


def i_delmengde(k, p):
    if not p["mastere"]:
        return False
    return p.get("sikker_kandidat") if k == "sikre" else True


def lest_for_reglene():
    ider = set()
    g = json.loads((MAPPE / "gjennomgang-lokale-r4.json").read_text(encoding="utf-8"))
    ider |= {c["id"] for b in g["bunker"].values() for c in b}
    r3 = json.loads((MAPPE / "utvalg-lokale-r3.json").read_text(encoding="utf-8"))
    ider |= {c["id"] for k in r3["kriterier"].values() for c in k["utvalg"]}
    r4 = json.loads((MAPPE / "utvalg-lokale-r4.json").read_text(encoding="utf-8"))
    ider |= {c["id"] for k in r4["kriterier"].values() for c in k["utvalg"]}
    return ider


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    bib = {p["id"]: p for p in json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))["poster"]}
    iks_fil = Path(sys.argv[1]).with_name("lfx-iks.json")
    if iks_fil.exists():
        for s in json.loads(iks_fil.read_text(encoding="utf-8"))["selskaper"]:
            IKS[s["organisasjonsnummer"]] = sorted(e["kommune"] for e in s.get("eierkommuner", []))
    oversikt = json.loads(OVERSIKT.read_text(encoding="utf-8"))
    typer = {a["id"]: a["type"] for a in json.loads(AVVIK.read_text(encoding="utf-8"))["avvik"]}
    per_id = {m["id"]: m for m in json.loads(FASIT.read_text(encoding="utf-8"))["mastere"]}
    ut_av = lest_for_reglene()
    ut = {"runde": 5, "tatt_ut_lest_for_reglene": len(ut_av), "kriterier": {}}
    for k, fro in FRO.items():
        hele = [p for p in oversikt["poster"] if i_delmengde(k, p)]
        pop = sorted((p for p in hele if p["id"] not in ut_av), key=lambda p: p["id"])
        utv = random.Random(fro).sample(pop, N)
        kortene = []
        for p in utv:
            c = kort(p, bib, per_id, typer)
            for m in c["koblet_til"]:
                m["resultat"] = per_id[m["master"]].get("resultat")
            kortene.append(c)
        ut["kriterier"][k] = {"fro": fro, "n": N, "populasjon": len(pop), "populasjon_med_lest": len(hele),
                              "avvik_i_populasjonen": sum(len(p["mastere"]) for p in pop), "beskrivelse": BESKRIVELSE[k], "utvalg": kortene}
        print(k, N, "av", len(pop), f"(av {len(hele)} før de leste postene er tatt ut)")
    (MAPPE / "utvalg-lokale-r5.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

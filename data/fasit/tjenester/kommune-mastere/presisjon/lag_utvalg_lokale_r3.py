"""Trekker utvalgene for målingen av runde 3 av koblingen av lokale regler til kommunemasterne (docs/41 §6.4), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_lokale_r3.py <sti til lfx-lokale-regler.json>

[Ny, runde 3 2026-12-25] Frøene og de to delmengdene er skrevet her og lagt inn i repoet FØR trekningen. Ingen delmengde velges etter
resultatet. Populasjonen er postene i avvik/lokale-regler-oversikt.json etter rettingen av koblingsreglene i runde 3 (lag_avvik.py):
- sikre: postene med sikker = true (det nettsiden viser som målt sikkert), frø 20261251;
- alle: alle postene som er koblet til minst én master (helheten), frø 20261252.
60 poster i hver, trukket uavhengig av hverandre (en post kan være med i begge). Kortene har samme format som i runde 2 (kort() i
lag_utvalg_lokale_r2.py): tittel, kildetype, kilde-URL, lagret tekst, hjemmel og masterne med avvikstype. Regelen som ga koblingen, står ikke
på kortet, og juristene ser ikke rettingene.

To juristagenter vurderer hver post uavhengig, mot den lagrede teksten eller kommunens egen side, aldri lovdata.no: (a) reell lokal regel for
kommunen, (b) koblingen til alle masterne og avvikstypen, (c) hjemmelen der den er oppgitt. Riktig = begge sier riktig om (a) og (b); usikker
teller som feil. Terskel: presisjon minst 0,9 og nedre Wilson 95 % minst 0,8 (mal_lokale_r3.py).
Skriver utvalg-lokale-r3.json. Ingen database.
"""
import json
import random
import sys
from pathlib import Path

from lag_utvalg_lokale_r2 import AVVIK, FASIT, IKS, MAPPE, OVERSIKT, kort

N = 60
FRO = {"sikre": 20261251, "alle": 20261252}
BESKRIVELSE = {
    "sikre": "Postene som er målt sikre (sikker = true) etter rettingen av koblingsreglene i runde 3",
    "alle": "Alle postene som er koblet til minst én master etter rettingen av koblingsreglene i runde 3 (helheten)",
}


def i_delmengde(k, p):
    if not p["mastere"]:
        return False
    return p["sikker"] if k == "sikre" else True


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
    ut = {"runde": 3, "kriterier": {}}
    for k, fro in FRO.items():
        pop = sorted((p for p in oversikt["poster"] if i_delmengde(k, p)), key=lambda p: p["id"])
        utv = random.Random(fro).sample(pop, N)
        ut["kriterier"][k] = {"fro": fro, "n": N, "populasjon": len(pop), "avvik_i_populasjonen": sum(len(p["mastere"]) for p in pop),
                              "beskrivelse": BESKRIVELSE[k], "utvalg": [kort(p, bib, per_id, typer) for p in utv]}
        print(k, N, "av", len(pop))
    (MAPPE / "utvalg-lokale-r3.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

"""Trekker utvalgene for målingen av runde 2 av biblioteket over lokale regler (docs/41 §6), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_lokale_r2.py <sti til lfx-lokale-regler.json> [--uavhengig <kriterium>]

[Ny, runde 2 2026-12-25] Populasjonen er postene i avvik/lokale-regler-oversikt.json som er koblet til minst én master, delt etter
kriteriene i lag_avvik.py (KRITERIER): lovdata_id, hjemmel_lest og iks. 60 poster per kriterium, trukket med hvert sitt frø. Biblioteket
gis for kilde-URL-en der posten ble funnet og navnet på den lagrede teksten (tekstene ligger ikke i repoet og publiseres ikke).

To juristagenter vurderer hver post uavhengig, mot den lagrede teksten eller kommunens (selskapets) egen side, aldri lovdata.no:
  (a) er det en reell, vedtatt lokal regel som gjelder den kommunen;
  (b) er koblingen til masteren (alle masterne posten er koblet til, og avvikstypen) riktig;
  (c) stemmer hjemmelen, der den er oppgitt.
--uavhengig trekker et nytt utvalg (eget frø) for en delmengde valgt etter at resultatet er sett; det skal måles på nytt (docs/41 §7).
Utvalget i utvalg-lokale-r2.json er trukket før rettingen av koblingsreglene; kjør ikke hovedmodusen på nytt (populasjonen er endret).
Skriver utvalg-lokale-r2.json (eller utvalg-lokale-r2-<navn>.json). Ingen database.
"""
import json
import random
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
OVERSIKT = MAPPE.parent / "avvik" / "lokale-regler-oversikt.json"
AVVIK = MAPPE.parent / "avvik" / "lokale-regler.json"
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
N = 60
FRO = {"lovdata_id": 20261230, "hjemmel_lest": 20261231, "iks": 20261232}
# Nye utvalg etter at resultatet er sett, med eget frø: navn -> (frø, kriteriet det gjelder, beskrivelse).
# [Ny, 2026-12-25] lovdata_id holdt ikke (a og b 50/60): koblingen hadde feil i avvikstypen og løypeforskrifter til dispensasjon for
# motorferdsel. Reglene er rettet etter målingen (lag_avvik.py), så kriteriet måles på nytt på et nytt utvalg uten de 60 første.
UAVHENGIG = {"lovdata_id_uavhengig": (20261233, "lovdata_id", "Forskrift med lokal Lovdata-id fra kommunens egen lenke, etter rettingen av "
                                                              "koblingsreglene; nytt utvalg uten postene i det første")}


IKS = {}  # organisasjonsnummer -> eierkommunene (lfx-iks.json ved siden av biblioteket), så juristen kan se hvem selskapet eies av


def kort(p, bib, per_id, typer):
    b = bib[p["id"]]
    return {
        "id": p["id"], "kommune": p["kommune"], "kommunenummer": p["kommunenummer"], "tittel": p["tittel"], "kildetype": p["kildetype"],
        "dato": p["dato"], "kilde_url": p["kilde_url"], "funnet_paa": b.get("funnet_paa"), "alternative_urler": b.get("alternative_urler", [])[:4],
        "lagret_tekst": Path(b["tekst_fil"]).name if b.get("tekst_fil") else None,
        "lokal_id_fra_lenke": p["lovdata_id"], "hjemmel_i_biblioteket": p["hjemmel"], "hjemmel_status": p["hjemmel_status"],
        "iks": p["iks"] and {**p["iks"], "eierkommuner": IKS.get(p["iks"]["organisasjonsnummer"])},
        "koblet_til": [{
            "master": m, "tittel": per_id[m]["tittel"], "formal": per_id[m]["formal"], "avvikstype": typer.get(f"{p['nokkel']}:{m}"),
            "hjemmel_lokal_forskrift": per_id[m]["lokal_variasjon"]["hjemmel_lokal_forskrift"],
            "lokal_pris_hjemmel": (per_id[m]["lokal_pris"] or {}).get("hjemmel"),
        } for m in p["mastere"]],
    }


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
    if "--uavhengig" in sys.argv:
        navn = sys.argv[sys.argv.index("--uavhengig") + 1]
        fro, gjelder, beskrivelse = UAVHENGIG[navn]
        brukt = {c["id"] for c in json.loads((MAPPE / "utvalg-lokale-r2.json").read_text(encoding="utf-8"))["kriterier"][gjelder]["utvalg"]}
        pop = sorted((p for p in oversikt["poster"] if p["mastere"] and gjelder in p["kriterier"] and p["id"] not in brukt), key=lambda p: p["id"])
        utv = random.Random(fro).sample(pop, min(N, len(pop)))
        ut = {"kriterier": {navn: {"fro": fro, "n": len(utv), "populasjon": len(pop), "gjelder": gjelder, "beskrivelse": beskrivelse,
                                  "utvalg": [kort(p, bib, per_id, typer) for p in utv]}}}
        (MAPPE / f"utvalg-lokale-r2-{navn}.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print(navn, len(utv), "av", len(pop))
        return
    ut = {"kriterier": {}}
    for k, fro in FRO.items():
        pop = sorted((p for p in oversikt["poster"] if p["mastere"] and k in p["kriterier"]), key=lambda p: p["id"])
        utv = random.Random(fro).sample(pop, N)
        ut["kriterier"][k] = {"fro": fro, "n": N, "populasjon": len(pop), "beskrivelse": oversikt["kriterier"][k],
                              "utvalg": [kort(p, bib, per_id, typer) for p in utv]}
        print(k, N, "av", len(pop))
    (MAPPE / "utvalg-lokale-r2.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

"""Trekker utvalget for målingen av de lokale forskriftene med lokal Lovdata-id (docs/41 §6), med fast frø.

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_lokale.py

[Ny, mastere-hjemmel-runden 2026-12-27] Populasjonen er postene i avvik/lokale-regler-oversikt.json som har en lokal Lovdata-id lest fra
kommunens egen lenke (lenken er ikke fulgt) og som er koblet til minst én master. Utvalget er 60 poster (frø 20261228). En juristagent
vurderer hver post mot kommunens egen side eller PDF (kilde-URL-en), uten å bruke lovdata.no:
  (a) er det en reell, lokal forskrift fra den kommunen;
  (b) er koblingen til masteren (alle masterne posten er koblet til) riktig;
  (c) stemmer hjemmelen, der den er oppgitt.
Skriver utvalg-lokale.json. Ingen database.
"""
import json
import random
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
OVERSIKT = MAPPE.parent / "avvik" / "lokale-regler-oversikt.json"
AVVIK = MAPPE.parent / "avvik" / "lokale-regler.json"
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
FRO, N = 20261228, 60


def main():
    oversikt = json.loads(OVERSIKT.read_text(encoding="utf-8"))
    avvik = json.loads(AVVIK.read_text(encoding="utf-8"))["avvik"]
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    per_id = {m["id"]: m for m in fasit["mastere"]}
    typer = {a["id"]: a["type"] for a in avvik}
    pop = sorted((p for p in oversikt["poster"] if p.get("lovdata_id") and p["mastere"]), key=lambda p: p["id"])
    utvalg = random.Random(FRO).sample(pop, N)
    ut = [{
        "id": p["id"], "kommune": p["kommune"], "kommunenummer": p["kommunenummer"], "tittel": p["tittel"], "dato": p["dato"],
        "kilde_url": p["kilde_url"], "lokal_id_fra_kommunens_lenke": p["lovdata_id"], "hjemmel_i_biblioteket": p["hjemmel"],
        "hjemmel_utledet_fra_tittel": "[utledet" in (p["hjemmel"] or ""),
        "koblet_til": [{
            "master": m, "tittel": per_id[m]["tittel"], "formal": per_id[m]["formal"], "avvikstype": typer.get(f"{p['id']}:{m}"),
            "hjemmel_lokal_forskrift": per_id[m]["lokal_variasjon"]["hjemmel_lokal_forskrift"],
            "lokal_pris_hjemmel": (per_id[m]["lokal_pris"] or {}).get("hjemmel"),
        } for m in p["mastere"]],
        "koblingsregel": p["regel"],
    } for p in utvalg]
    (MAPPE / "utvalg-lokale.json").write_text(json.dumps({"fro": FRO, "n": N, "populasjon": len(pop),
        "populasjon_beskrivelse": "Poster med lokal Lovdata-id fra kommunens egen lenke, koblet til minst én master (lokale-regler-oversikt.json).",
        "utvalg": ut}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{N} av {len(pop)} poster.")


if __name__ == "__main__":
    main()

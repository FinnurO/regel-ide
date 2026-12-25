"""Lager kontrollutvalget for kommunemasterne som står som usikre fordi de er rettet etter en måling (docs/41 §7, måling 5 2026-12-25).

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_kontroll5.py

[Ny, måling 5 2026-12-25] Ikke tilfeldig: alle kommunemasterne der en dimensjon er rettet etter målingen og ikke målt på nytt, lest fra
kommune-mastere.json før målingen. etter_niva2 (nivået: skolehelsetjenesten), hjemmelen rettet etter målingen mot åpne kilder i #613
(tilskudd til etablering og tilpasning, vernskog) og etter_nivamaling for formål og resultat (klage på helseskadelige miljøforhold,
konsesjon, skogfond, vernskog). Dette er status per master, ikke presisjon for regelen. Juristagentene får navn, område, pliktart,
hjemmel, formål, resultat, målgruppe og nivået med grunnlag, definisjonene, korpuset og åpne kilder. De har ikke sett rettelser.json,
rettingsrundene, merknadene eller tidligere målinger, og de får ikke vite hvilken dimensjon som er rettet: de vurderer alle tre. Skriver utvalg-kontroll5.json. Ingen database.
"""
import json
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
KONTROLL = {"ho-skolehelse": ["niva"], "bolig-tilskudd": ["hjemmel"], "lb-vernskog": ["hjemmel", "formal_resultat"],
            "mhv-klage": ["formal_resultat"], "lb-konsesjon": ["formal_resultat"], "lb-skogfond": ["formal_resultat"]}


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    ut = []
    for m in sorted(fasit["mastere"], key=lambda m: m["id"]):
        if m["id"] not in KONTROLL:
            continue
        lv = m["lokal_variasjon"]
        ut.append({"id": m["id"], "gruppe": "kommune", "navn": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"],
                   "hjemmel": m["hjemmel_tekst"], "formal": m["formal"], "resultat": m["resultat"], "malgruppe": m["malgruppe"],
                   "niva": lv["niva"], "hjemmel_lokal_forskrift": lv["hjemmel_lokal_forskrift"], "lokalt_skjonn": lv["lokalt_skjonn"],
                   "styres_av_lokal_plan": lv["styres_av_lokal_plan"], "betinget": m["betinget"],
                   "lokal_pris": m["lokal_pris"] and {"hjemmel": m["lokal_pris"]["hjemmel"], "form": m["lokal_pris"]["form"]}})
    assert len(ut) == len(KONTROLL), "en master i kontrollutvalget finnes ikke"
    (MAPPE / "utvalg-kontroll5.json").write_text(json.dumps({"fro": None, "n": len(ut), "populasjon": len(ut),
        "populasjon_beskrivelse": "Kontrollmåling, ikke tilfeldig: kommunemasterne som er rettet etter en måling og ikke målt på nytt.",
        "utvalg": ut}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{len(ut)} mastere.")


if __name__ == "__main__":
    main()

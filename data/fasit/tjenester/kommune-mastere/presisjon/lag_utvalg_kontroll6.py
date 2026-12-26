"""Lager kontrollutvalget for kontrollmåling 6 av kommunemasterne (docs/41 §7, 2026-12-26).

  python data/fasit/tjenester/kommune-mastere/presisjon/lag_utvalg_kontroll6.py

[Ny, kontrollmåling 6 2026-12-26] Ikke tilfeldig: kommunemasterne som er rettet etter kontrollmåling 5 (etter_kontroll5 i rettelser.json:
formål og resultat for skolehelsetjenesten, tilskudd til etablering og tilpasning, klage på helseskadelige miljøforhold og vernskog, nivået for
tilskuddet og hjemmelen for konsesjon), vernskog (hjemmelen er fortsatt usikker), og masterne fra jordlova-runden: driveplikt, deling og
omdisponering (tildelingen etter forskrift 2003 nr. 1479 § 1 er lagt i hjemmelen) og landbruksveg og skogfond (myndighetskilden). Kortene har
også myndighetskilden og hjemlene i korpuset. Agentene vurderer alle tre dimensjonene og vet ikke hvilken som er rettet. Dette er status per
master, ikke presisjon for regelen. Skriver utvalg-kontroll6.json. Ingen database.
"""
import json
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parents[1] / "kommune-mastere.json"
KONTROLL = {"ho-skolehelse": ["formal_resultat"], "bolig-tilskudd": ["niva", "formal_resultat"], "mhv-klage": ["formal_resultat"],
            "lb-vernskog": ["hjemmel", "formal_resultat"], "lb-konsesjon": ["hjemmel"], "lb-driveplikt": ["hjemmel"], "lb-deling": ["hjemmel"],
            "lb-omdisponering": ["hjemmel"], "lb-landbruksveg": ["hjemmel"], "lb-skogfond": ["hjemmel"]}


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    ut = []
    for m in sorted(fasit["mastere"], key=lambda m: m["id"]):
        if m["id"] not in KONTROLL:
            continue
        lv = m["lokal_variasjon"]
        ut.append({"id": m["id"], "gruppe": "kommune", "navn": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"],
                   "hjemmel": m["hjemmel_tekst"], "myndighetskilde": m["myndighetskilde"],
                   "hjemler_i_korpuset": [f"{h['kilde']} {h['eid']}" for h in m["hjemler"]], "formal": m["formal"], "resultat": m["resultat"], "malgruppe": m["malgruppe"],
                   "niva": lv["niva"], "hjemmel_lokal_forskrift": lv["hjemmel_lokal_forskrift"], "lokalt_skjonn": lv["lokalt_skjonn"],
                   "styres_av_lokal_plan": lv["styres_av_lokal_plan"], "betinget": m["betinget"],
                   "lokal_pris": m["lokal_pris"] and {"hjemmel": m["lokal_pris"]["hjemmel"], "form": m["lokal_pris"]["form"]}})
    assert len(ut) == len(KONTROLL), "en master i kontrollutvalget finnes ikke"
    (MAPPE / "utvalg-kontroll6.json").write_text(json.dumps({"fro": None, "n": len(ut), "populasjon": len(ut),
        "populasjon_beskrivelse": "Kontrollmåling 6, ikke tilfeldig: kommunemasterne som er rettet etter kontrollmåling 5 eller i jordlova-runden.",
        "utvalg": ut}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{len(ut)} mastere.")


if __name__ == "__main__":
    main()

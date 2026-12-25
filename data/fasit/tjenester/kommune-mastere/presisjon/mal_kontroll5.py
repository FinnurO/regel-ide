"""Regner ut kontrollmåling 5 for kommunemasterne som var rettet etter en måling (docs/41 §7), fra svarene til juristagentene J1 og J2.

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_kontroll5.py

[Ny, måling 5 2026-12-25] Ikke tilfeldig, så ingen presisjon for regelen: bare status per master og dimensjon. En dimensjon er «begge_riktig»
når begge agentene sa «riktig»; usikker teller som feil. Dimensjonene som gjaldt (de som var rettet etter målingen), står i
lag_utvalg_kontroll5.KONTROLL. Agentene vurderte alle tre dimensjonene og visste ikke hvilken som var rettet. Skriver maling-kontroll5.json.
"""
import json
from pathlib import Path

from lag_utvalg_kontroll5 import KONTROLL

MAPPE = Path(__file__).resolve().parent
DIM = ("hjemmel", "niva", "formal_resultat")


def main():
    u = json.loads((MAPPE / "utvalg-kontroll5.json").read_text(encoding="utf-8"))
    svar = {a: {v["id"]: v for v in json.loads((MAPPE / f"svar-kontroll5-{a}.json").read_text(encoding="utf-8"))["vurderinger"]} for a in ("j1", "j2")}
    ider = [m["id"] for m in u["utvalg"]]
    assert all(set(ider) == set(s) for s in svar.values()), "svarene dekker ikke utvalget"
    per = {}
    for mid in ider:
        per[mid] = {"gjaldt": KONTROLL[mid]}
        for d in DIM:
            j1, j2 = svar["j1"][mid][d]["svar"], svar["j2"][mid][d]["svar"]
            per[mid][d] = {"j1": j1, "j2": j2, "begge_riktig": j1 == "riktig" and j2 == "riktig"}
    gjaldt = [(m, d) for m in ider for d in KONTROLL[m]]
    ut = {"runde": "kontroll5", "dato": "2026-12-25", "regel": "Riktig = begge agentene sier riktig; usikker teller som feil.",
          "beskrivelse": "Kontrollmåling, ikke tilfeldig: kommunemasterne som var rettet etter en måling. Endrer ikke regelpresisjonen.",
          "gjaldt": {"n": len(gjaldt), "begge_riktig": sum(per[m][d]["begge_riktig"] for m, d in gjaldt)},
          "alle_dimensjoner": {d: sum(per[m][d]["begge_riktig"] for m in ider) for d in DIM} | {"n_per_dimensjon": len(ider)},
          "per_master": per}
    (MAPPE / "maling-kontroll5.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for m in ider:
        print(m, {d: (per[m][d]["j1"], per[m][d]["j2"]) for d in DIM}, "gjaldt", KONTROLL[m])
    print("gjaldt:", ut["gjaldt"])


if __name__ == "__main__":
    main()

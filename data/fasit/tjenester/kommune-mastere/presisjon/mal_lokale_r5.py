"""Regner ut målingen av runde 5 av koblingen av lokale regler til kommunemasterne (docs/41 §6.6).

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_lokale_r5.py

[Ny, runde 5 2027-01-02] utvalg-lokale-r5.json (to delmengder skrevet før trekningen: alle, frø 20270121, og sikre, frø 20270122; 60 hver) og
svarene fra to nye juristagenter per kort (svar-lokale-r5-<delmengde>-j1.json og -j2.json). Juristene så ikke rettingene, kildekontrollen eller
tidligere målinger og vurderte mot kommunens egen side eller den lagrede teksten, aldri lovdata.no. Et kort er riktig bare når begge sier riktig
om (a) reell, vedtatt og gjeldende lokal regel og (b) koblingen (master og avvikstype); usikker teller som feil. Terskelen (presisjon minst 0,9
og nedre Wilson 95 % minst 0,8) regnes eksakt, uten avrunding. Begge delmengdene regnes ut og publiseres, uansett resultat.
Skriver maling-lokale-r5.json.
"""
import json
import math
from pathlib import Path

from mal import NEDRE, TERSKEL
from mal_lokale_r2 import regn

MAPPE = Path(__file__).resolve().parent


def wilson_eksakt(k, n, z=1.96):
    p = k / n
    d = 1 + z * z / n
    m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return m - h, m + h


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def main():
    u = les("utvalg-lokale-r5.json")["kriterier"]
    ut = {"beskrivelse": "Måling av runde 5 av koblingen av lokale regler til kommunemasterne (koblingen 2027-01-02, referansedatoen 2026-12-26), etter rettingene, typespørsmålet og den forsiktige koblingen. "
                         "To delmengder skrevet inn i repoet før trekningen (alle og sikre), 60 kort hver, uten postene som er lest for å lage "
                         "reglene. To nye juristagenter per kort som ikke så rettingene eller tidligere målinger, mot kommunens egen side eller "
                         "den lagrede teksten, aldri lovdata.no. Riktig = begge sier riktig om reell, vedtatt og gjeldende lokal regel og "
                         "koblingen (master og avvikstype); usikker teller som feil. Terskelen regnes eksakt.",
          "dato": "2027-01-02", "terskel": {"presisjon": TERSKEL, "nedre_wilson95": NEDRE},
          "metode": "to juristagenter (KI), Agent-verktøyet; usikker = feil", "kriterier": {}}
    for k, uk in u.items():
        j1 = {v["id"]: v for v in les(f"svar-lokale-r5-{k}-j1.json")["vurderinger"]}
        j2 = {v["id"]: v for v in les(f"svar-lokale-r5-{k}-j2.json")["vurderinger"]}
        r = regn(k, uk, j1, j2)
        r["avvik_i_populasjonen"] = uk.get("avvik_i_populasjonen")
        r["populasjon_med_lest"] = uk.get("populasjon_med_lest")
        lo, hi = wilson_eksakt(r["a_og_b"]["riktige"], r["a_og_b"]["n"])
        r["a_og_b"]["wilson95_eksakt"] = [lo, hi]
        r["a_og_b"]["over_terskel"] = r["a_og_b"]["riktige"] / r["a_og_b"]["n"] >= TERSKEL and lo >= NEDRE
        r["sikker"] = r["a_og_b"]["over_terskel"]
        ut["kriterier"][k] = r
    (MAPPE / "maling-lokale-r5.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for k, r in ut["kriterier"].items():
        print(k, "a", r["a_reell"]["riktige"], "b", r["b_kobling"]["riktige"], "a+b", r["a_og_b"], "per jurist", r["per_jurist"])


if __name__ == "__main__":
    main()

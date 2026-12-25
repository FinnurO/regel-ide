"""Regner ut målingen av runde 3 av koblingen av lokale regler til kommunemasterne (docs/41 §6.4).

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_lokale_r3.py

[Ny, runde 3 2026-12-25] utvalg-lokale-r3.json (to delmengder skrevet før trekningen: sikre, frø 20261251, og alle, frø 20261252; 60 hver) og
svarene fra to uavhengige juristagenter per kort (svar-lokale-r3-<delmengde>-j1.json og -j2.json). Juristene så ikke rettingene av reglene og
vurderte mot kommunens egen side eller den lagrede teksten, aldri lovdata.no. Et kort er riktig bare når begge sier riktig om (a) reell lokal
regel og (b) koblingen (master og avvikstype); usikker teller som feil. Wilson 95 %, terskel 0,9 og nedre grense 0,8 (mal.py).
Begge delmengdene regnes ut og publiseres, uansett resultat. lag_avvik.py lar «sikker» stå bare når delmengden sikre holder terskelen.
Skriver maling-lokale-r3.json.
"""
import json
from pathlib import Path

from mal import NEDRE, TERSKEL
from mal_lokale_r2 import regn

MAPPE = Path(__file__).resolve().parent


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def main():
    u = les("utvalg-lokale-r3.json")["kriterier"]
    ut = {"beskrivelse": "Måling av runde 3 av koblingen av lokale regler til kommunemasterne 2026-12-25, etter rettingen av koblingsreglene "
                         "som mønstre. To delmengder skrevet inn i repoet før trekningen (sikre og alle), 60 kort hver, to uavhengige "
                         "juristagenter per kort som ikke så rettingene, mot kommunens egen side eller den lagrede teksten, aldri lovdata.no. "
                         "Riktig = begge sier riktig om reell lokal regel og koblingen (master og avvikstype); usikker teller som feil.",
          "dato": "2026-12-26", "terskel": {"presisjon": TERSKEL, "nedre_wilson95": NEDRE},
          "metode": "to juristagenter (KI), Agent-verktøyet; usikker = feil", "kriterier": {}}
    for k, uk in u.items():
        j1 = {v["id"]: v for v in les(f"svar-lokale-r3-{k}-j1.json")["vurderinger"]}
        j2 = {v["id"]: v for v in les(f"svar-lokale-r3-{k}-j2.json")["vurderinger"]}
        r = regn(k, uk, j1, j2)
        r["avvik_i_populasjonen"] = uk.get("avvik_i_populasjonen")
        ut["kriterier"][k] = r
    (MAPPE / "maling-lokale-r3.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for k, r in ut["kriterier"].items():
        print(k, "a", r["a_reell"]["riktige"], "b", r["b_kobling"]["riktige"], "a+b", r["a_og_b"], "per jurist", r["per_jurist"])


if __name__ == "__main__":
    main()

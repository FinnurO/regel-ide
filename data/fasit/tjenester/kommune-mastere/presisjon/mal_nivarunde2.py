"""Regner ut målingene etter nivårunde 2 (2026-12-25, docs/41 §7).

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_nivarunde2.py

1. Variasjonsnivået: utvalg-niva2.json (60 av 177 mastere, frø 20261241) og svarene fra to nye juristagenter (svar-niva2-d1.json,
   svar-niva2-d2.json). De så ikke rettingsrunden, rettelser.json, merknadene eller tidligere målinger; de fikk utvalget, definisjonene
   (definisjoner-niva.md), korpuset og åpne kilder (ikke lovdata.no). Riktig = begge sier riktig; usikker teller som feil. Wilson 95 %.
   Terskelen er presisjon ≥ 0,9 og nedre grense ≥ 0,8. Skriver maling-niva2.json.
2. De fire hjemlene som ikke kan kontrolleres i korpuset (hjemmel_usikker): to juristagenter mot åpne kilder (svar-hjemmel4-h1.json,
   svar-hjemmel4-h2.json). Riktig = begge sier riktig. Fire elementer gir ingen presisjon for lista; statusen gjelder per master.
   Skriver maling-hjemmel4.json.
"""
import json
from pathlib import Path

from mal import maal

MAPPE = Path(__file__).resolve().parent


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def niva():
    u = les("utvalg-niva2.json")
    d1 = {v["id"]: v for v in les("svar-niva2-d1.json")["vurderinger"]}
    d2 = {v["id"]: v for v in les("svar-niva2-d2.json")["vurderinger"]}
    ider = [m["id"] for m in u["utvalg"]]
    assert set(ider) == set(d1) == set(d2), "svarene dekker ikke utvalget"
    begge = sorted(i for i in ider if d1[i]["niva"]["svar"] == "riktig" and d2[i]["niva"]["svar"] == "riktig")
    x = {"begge": maal(len(begge), len(ider)),
         "d1": maal(sum(d1[i]["niva"]["svar"] == "riktig" for i in ider), len(ider)),
         "d2": maal(sum(d2[i]["niva"]["svar"] == "riktig" for i in ider), len(ider)),
         "begge_riktig": begge,
         "ikke_riktig": {i: {"d1": d1[i]["niva"]["svar"], "d2": d2[i]["niva"]["svar"],
                             "d1_riktig_niva": d1[i]["niva"].get("riktig_niva"), "d2_riktig_niva": d2[i]["niva"].get("riktig_niva"),
                             "d1_begrunnelse": d1[i]["niva"]["begrunnelse"], "d2_begrunnelse": d2[i]["niva"]["begrunnelse"]}
                         for i in ider if i not in begge}}
    ut = {"beskrivelse": "Ny, uavhengig måling av variasjonsnivået etter nivårunde 2 (2026-12-25). To nye juristagenter som ikke så "
                         "rettingsrunden, rettelser.json, merknadene eller tidligere målinger; de fikk utvalget (nivå, hjemmel for lokal forskrift, "
                         "lokalt skjønn, betinget, lokal pris), definisjonene, korpuset og åpne kilder (ikke lovdata.no). Riktig = begge sier "
                         "riktig; usikker teller som feil.",
          "dato": "2026-12-25", "fro": u["fro"], "populasjon": u["populasjon"], "n": len(ider), "dimensjoner": {"niva": x}}
    print("niva", x["begge"], "D1", x["d1"]["presisjon"], "D2", x["d2"]["presisjon"], "ikke riktig", sorted(x["ikke_riktig"]))
    (MAPPE / "maling-niva2.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


def hjemmel4():
    h1 = {v["id"]: v for v in les("svar-hjemmel4-h1.json")["vurderinger"]}
    h2 = {v["id"]: v for v in les("svar-hjemmel4-h2.json")["vurderinger"]}
    assert set(h1) == set(h2)
    per = {i: {"h1": h1[i]["svar"], "h2": h2[i]["svar"], "begge_riktig": h1[i]["svar"] == h2[i]["svar"] == "riktig",
               "h1_foreslatt": h1[i].get("foreslatt_hjemmel"), "h2_foreslatt": h2[i].get("foreslatt_hjemmel"),
               "h1_begrunnelse": h1[i]["begrunnelse"], "h2_begrunnelse": h2[i]["begrunnelse"],
               "kilder": [k["url"] for k in h1[i]["kilder"] + h2[i]["kilder"]]} for i in sorted(h1)}
    ut = {"beskrivelse": "De fire hjemlene som ikke kan kontrolleres i korpuset, målt mot åpne kilder (ikke lovdata.no) av to juristagenter "
                         "2026-12-25. Riktig = begge sier riktig. Status per master; fire elementer gir ingen presisjon for lista.",
          "dato": "2026-12-25", "per_master": per}
    for i, v in per.items():
        print(i, v["h1"], v["h2"])
    (MAPPE / "maling-hjemmel4.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    niva()
    hjemmel4()

"""Regner ut målingen av variasjonsnivået og formål/resultat etter nivårunden 2026-12-24 (docs/41 §7).

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_nivarunden.py

utvalg-niva.json (60 av 177 mastere, frø 20261229) og svarene fra to nye juristagenter (svar-niva-c1.json, svar-niva-c2.json). De så ikke
nivårunden, rettelser.json eller tidligere målinger; de fikk bare navn, hjemmel, nivået med hjemmelen for lokal forskrift, formål og
resultat, definisjonene (definisjoner-niva.md) og korpuset. Riktig = begge sier riktig; usikker teller som feil. Wilson 95 %. Terskelen er
presisjon ≥ 0,9 og nedre grense ≥ 0,8. Skriver maling-niva.json.
"""
import json
from pathlib import Path

from mal import maal

MAPPE = Path(__file__).resolve().parent
DIM = ("niva", "formal_resultat")


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def main():
    u = les("utvalg-niva.json")
    c1 = {v["id"]: v for v in les("svar-niva-c1.json")["vurderinger"]}
    c2 = {v["id"]: v for v in les("svar-niva-c2.json")["vurderinger"]}
    ider = [m["id"] for m in u["utvalg"]]
    assert set(ider) == set(c1) == set(c2), "svarene dekker ikke utvalget"
    ut = {"beskrivelse": "Ny, uavhengig måling av variasjonsnivået og formål/resultat etter nivårunden 2026-12-24. To nye juristagenter som ikke "
                         "så nivårunden, rettelser.json eller tidligere målinger; de fikk bare navn, hjemmel, nivået med hjemmelen for lokal "
                         "forskrift, formål og resultat, definisjonene og korpuset. Riktig = begge sier riktig; usikker teller som feil.",
          "dato": "2026-12-25", "fro": u["fro"], "populasjon": u["populasjon"], "n": len(ider), "dimensjoner": {}}
    for d in DIM:
        begge = sorted(i for i in ider if c1[i][d]["svar"] == "riktig" and c2[i][d]["svar"] == "riktig")
        ut["dimensjoner"][d] = {
            "begge": maal(len(begge), len(ider)),
            "c1": maal(sum(c1[i][d]["svar"] == "riktig" for i in ider), len(ider)),
            "c2": maal(sum(c2[i][d]["svar"] == "riktig" for i in ider), len(ider)),
            "begge_riktig": begge,
            "ikke_riktig": {i: {"c1": c1[i][d]["svar"], "c2": c2[i][d]["svar"], "c1_begrunnelse": c1[i][d]["begrunnelse"],
                                "c2_begrunnelse": c2[i][d]["begrunnelse"]} for i in ider if i not in begge},
        }
        x = ut["dimensjoner"][d]
        print(d, x["begge"], "C1", x["c1"]["presisjon"], "C2", x["c2"]["presisjon"], "ikke riktig", sorted(x["ikke_riktig"]))
    (MAPPE / "maling-niva.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

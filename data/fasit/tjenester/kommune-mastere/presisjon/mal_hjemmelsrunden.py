"""Regner ut de to målingene etter hjemmelsrunden 2026-12-27 (docs/41 §7).

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_hjemmelsrunden.py

1. Hjemmelen: utvalg-hjemmel.json (60 av 177 mastere, frø 20261227) og svarene fra to nye juristagenter (svar-hjemmel-a1.json,
   svar-hjemmel-a2.json). De så ikke rettingsrunden, rettelser.json eller tidligere målinger; de fikk bare navn, formål, resultat og hjemmel,
   og korpuset. Riktig = begge sier riktig; usikker teller som feil.
2. De lokale forskriftene med lokal Lovdata-id: utvalg-lokale.json (60 av 239 poster, frø 20261228) og svarene fra to juristagenter med
   30 poster hver (svar-lokale-1.json, svar-lokale-2.json). Hver post er vurdert én gang, mot kommunens egen side eller PDF, uten lovdata.no.
   (a) reell lokal forskrift fra kommunen, (b) koblingen til masteren, (c) hjemmelen der den er oppgitt. (a) og (b) avgjør om delmengden
   kan kalles sikker; (c) rapporteres.

Wilson 95 %. Terskelen er presisjon ≥ 0,9 og nedre grense ≥ 0,8. Skriver maling-hjemmel.json og maling-lokale.json.
"""
import json
from pathlib import Path

from mal import maal

MAPPE = Path(__file__).resolve().parent


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def hjemmel():
    u = les("utvalg-hjemmel.json")
    a1 = {v["id"]: v for v in les("svar-hjemmel-a1.json")["vurderinger"]}
    a2 = {v["id"]: v for v in les("svar-hjemmel-a2.json")["vurderinger"]}
    ider = [m["id"] for m in u["utvalg"]]
    assert set(ider) == set(a1) == set(a2), "svarene dekker ikke utvalget"
    begge = sorted(i for i in ider if a1[i]["svar"] == "riktig" and a2[i]["svar"] == "riktig")
    ut = {
        "beskrivelse": "Ny, uavhengig måling av hjemmelen etter hjemmelsrunden 2026-12-27. To nye juristagenter som ikke så rettingsrunden, "
                       "rettelser.json eller tidligere målinger; de fikk bare navn, formål, resultat og hjemmel, og korpuset. Riktig = begge sier "
                       "riktig; usikker teller som feil.",
        "dato": "2026-12-27", "fro": u["fro"], "populasjon": u["populasjon"],
        "begge": maal(len(begge), len(ider)),
        "a1": maal(sum(a1[i]["svar"] == "riktig" for i in ider), len(ider)),
        "a2": maal(sum(a2[i]["svar"] == "riktig" for i in ider), len(ider)),
        "begge_riktig": begge,
        "ikke_riktig": {i: {"a1": a1[i]["svar"], "a2": a2[i]["svar"], "a1_begrunnelse": a1[i]["begrunnelse"],
                            "a2_begrunnelse": a2[i]["begrunnelse"]} for i in ider if i not in begge},
    }
    (MAPPE / "maling-hjemmel.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("hjemmel", ut["begge"], "A1", ut["a1"]["presisjon"], "A2", ut["a2"]["presisjon"], "ikke riktig", sorted(ut["ikke_riktig"]))


def lokale():
    u = les("utvalg-lokale.json")
    svar = {v["id"]: v for f in ("svar-lokale-1.json", "svar-lokale-2.json") for v in les(f)["vurderinger"]}
    ider = [p["id"] for p in u["utvalg"]]
    assert set(ider) == set(svar), "svarene dekker ikke utvalget"
    utledet = {p["id"]: p["hjemmel_utledet_fra_tittel"] for p in u["utvalg"]}
    med_hjemmel = [p["id"] for p in u["utvalg"] if p["hjemmel_i_biblioteket"]]

    def ok(i, k):
        return svar[i][k]["dom"] == "riktig"
    ab = [i for i in ider if ok(i, "a_reell") and ok(i, "b_kobling")]
    ut = {
        "beskrivelse": "Måling 2026-12-27 av de lokale forskriftene med lokal Lovdata-id lest fra kommunens egen lenke og koblet til en master. "
                       "Én juristagent per post (to agenter, 30 poster hver), mot kommunens egen side eller PDF, uten lovdata.no.",
        "dato": "2026-12-27", "fro": u["fro"], "populasjon": u["populasjon"], "n": len(ider),
        "a_reell": maal(sum(ok(i, "a_reell") for i in ider), len(ider)),
        "b_kobling": maal(sum(ok(i, "b_kobling") for i in ider), len(ider)),
        "a_og_b": maal(len(ab), len(ider)),
        "c_hjemmel": {
            "oppgitt_i_biblioteket": len(med_hjemmel),
            "utledet_fra_tittel": sum(1 for i in med_hjemmel if utledet[i]),
            "maling": maal(sum(ok(i, "c_hjemmel") for i in med_hjemmel), len(med_hjemmel)) if med_hjemmel else None,
            "fordeling": {d: sum(1 for i in med_hjemmel if svar[i]["c_hjemmel"]["dom"] == d) for d in ("riktig", "feil", "usikker", "ikke_oppgitt")},
        },
        "feil": {i: {k: svar[i][k] for k in ("a_reell", "b_kobling")} for i in ider if i not in ab},
    }
    ut["sikker"] = ut["a_reell"]["over_terskel"] and ut["b_kobling"]["over_terskel"]
    (MAPPE / "maling-lokale.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("lokale a", ut["a_reell"], "b", ut["b_kobling"], "a+b", ut["a_og_b"], "c", ut["c_hjemmel"], "sikker", ut["sikker"])


if __name__ == "__main__":
    hjemmel()
    lokale()

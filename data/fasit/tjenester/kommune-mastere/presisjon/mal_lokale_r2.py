"""Regner ut målingen av runde 2 av biblioteket over lokale regler (docs/41 §6).

  python data/fasit/tjenester/kommune-mastere/presisjon/mal_lokale_r2.py

[Ny, runde 2 2026-12-25] utvalg-lokale-r2.json (60 per kriterium, eget frø) og svarene fra to uavhengige juristagenter per kort
(svar-lokale-r2-<kriterium>-j1.json og -j2.json). De vurderte mot den lagrede teksten eller kommunens (selskapets) egen side, aldri lovdata.no.
Et kort er riktig bare når begge sier riktig; usikker teller som feil. Wilson 95 %, terskel 0,9 og nedre grense 0,8.
- a_og_b (reell lokal regel og koblingen til masteren) avgjør om kriteriet er sikkert (lag_avvik.py leser `sikker`).
- c_hjemmel er målt på kortene med hjemmel i biblioteket og avgjør om en hjemmel lest fra dokumentet kan kalles sikker.
Utvalg for delmengder valgt etter resultatet (utvalg-lokale-r2-<navn>_uavhengig.json) regnes ut på samme måte når de finnes.
Skriver maling-lokale-r2.json.
"""
import json
from pathlib import Path

from mal import NEDRE, TERSKEL, maal

MAPPE = Path(__file__).resolve().parent


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def regn(k, u, j1, j2):
    ider = [c["id"] for c in u["utvalg"]]
    assert set(ider) == set(j1) == set(j2), f"{k}: svarene dekker ikke utvalget"

    def ok(i, felt):
        return j1[i][felt]["dom"] == "riktig" and j2[i][felt]["dom"] == "riktig"
    ab = [i for i in ider if ok(i, "a_reell") and ok(i, "b_kobling")]
    med_h = [c["id"] for c in u["utvalg"] if c["hjemmel_i_biblioteket"]]
    lest = [c["id"] for c in u["utvalg"] if c["hjemmel_i_biblioteket"] and c["hjemmel_status"] == "lest"]
    r = {
        "fro": u["fro"], "populasjon": u["populasjon"], "n": len(ider), "beskrivelse": u["beskrivelse"],
        "a_reell": maal(sum(ok(i, "a_reell") for i in ider), len(ider)),
        "b_kobling": maal(sum(ok(i, "b_kobling") for i in ider), len(ider)),
        "a_og_b": maal(len(ab), len(ider)),
        "per_jurist": {j: {"a_og_b": sum(1 for i in ider if s[i]["a_reell"]["dom"] == "riktig" and s[i]["b_kobling"]["dom"] == "riktig")}
                       for j, s in (("j1", j1), ("j2", j2))},
        "c_hjemmel": maal(sum(ok(i, "c_hjemmel") for i in med_h), len(med_h)) if med_h else None,
        "c_hjemmel_lest": maal(sum(ok(i, "c_hjemmel") for i in lest), len(lest)) if lest else None,
        "ikke_riktig": {i: {f: [j1[i][f]["dom"], j2[i][f]["dom"]] for f in ("a_reell", "b_kobling")} | {
            "begrunnelse_j1": " / ".join(j1[i][f]["begrunnelse"] for f in ("a_reell", "b_kobling") if j1[i][f]["dom"] != "riktig"),
            "begrunnelse_j2": " / ".join(j2[i][f]["begrunnelse"] for f in ("a_reell", "b_kobling") if j2[i][f]["dom"] != "riktig")}
            for i in ider if i not in ab},
    }
    r["sikker"] = r["a_og_b"]["over_terskel"]
    return r


def main():
    u = les("utvalg-lokale-r2.json")["kriterier"]
    ut = {"beskrivelse": "Måling av runde 2 av biblioteket over lokale regler 2026-12-25. Tre kriterier, 60 kort hver med eget frø, to uavhengige "
                         "juristagenter per kort mot den lagrede teksten eller kommunens (selskapets) egen side, aldri lovdata.no. Riktig = begge "
                         "sier riktig; usikker teller som feil. Et kriterium er sikkert når reell lokal regel og koblingen (a_og_b) holder terskelen.",
          "dato": "2026-12-25", "terskel": {"presisjon": TERSKEL, "nedre_wilson95": NEDRE},
          "metode": "to juristagenter (KI), Agent-verktøyet; usikker = feil", "kriterier": {}}
    for k, uk in u.items():
        j1 = {v["id"]: v for v in les(f"svar-lokale-r2-{k}-j1.json")["vurderinger"]}
        j2 = {v["id"]: v for v in les(f"svar-lokale-r2-{k}-j2.json")["vurderinger"]}
        ut["kriterier"][k] = regn(k, uk, j1, j2)
    for f in sorted(MAPPE.glob("utvalg-lokale-r2-*_uavhengig.json")):
        for k, uk in json.loads(f.read_text(encoding="utf-8"))["kriterier"].items():
            j1 = {v["id"]: v for v in les(f"svar-lokale-r2-{k}-j1.json")["vurderinger"]}
            j2 = {v["id"]: v for v in les(f"svar-lokale-r2-{k}-j2.json")["vurderinger"]}
            ut["kriterier"][k] = {**regn(k, uk, j1, j2), "uavhengig": True, "gjelder": uk["gjelder"]}
    (MAPPE / "maling-lokale-r2.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for k, r in ut["kriterier"].items():
        print(k, "a", r["a_reell"]["riktige"], "b", r["b_kobling"]["riktige"], "a+b", r["a_og_b"], "c", r["c_hjemmel"], "c_lest", r["c_hjemmel_lest"])


if __name__ == "__main__":
    main()

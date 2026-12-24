"""Regellaget for kilde 4 (ressursregisteret, docs/40 §10) fra juristrunden i altinn/juristrunde/.

  python data/fasit/skjema/altinn/lag_regler.py

Som juristrunde/lag_regler.py (samme oppslag av juristens hjemler i korpuset), med disse forskjellene:
- aktøren er alltid utgiveren: eieren er alt rettet i importplanen (RETTELSER i import/altinn/lag_importplan.py);
- runde 2 går foran runde 1 for kortene den gjelder, og begrunnelsen sier hvilken runde;
- testkort (nokkel.json, utelatt_fra_maling) og hjemler juristagenten selv kalte antakelser (runde 2, punkt 3) blir ikke regler;
- regel-id-en er jurist-<kilde>-<kort>, fordi begge kildene har kort-id-er som begynner på «al».
Skriver regler.json i denne mappa (kildens konfigurasjon beholdes) og juristrunde/uloste-regler.json. Bare SELECT mot den delte basen.
"""
import json
import re
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
JURIST = MAPPE / "juristrunde"
sys.path.insert(0, str(MAPPE.parent / "juristrunde"))
import lag_regler  # noqa: E402  (leser lovregisteret fra basen med bare SELECT)

IKKE_REGEL = {("altinn_ressurs", "al022"), ("altinn_ressurs", "al031"), ("altinn_ressurs", "al036"), ("altinn_ressurs", "al045"),
              ("altinn_skjemaoversikt", "al028"), ("altinn_skjemaoversikt", "al040"), ("altinn_skjemaoversikt", "al050")}


def main():
    regler, uloste = [], []
    for kildemappe in sorted(p for p in JURIST.iterdir() if (p / "nokkel.json").exists()):
        kilde = kildemappe.name
        kort = {k["id"]: k for k in json.loads((kildemappe / "utvalg.json").read_text(encoding="utf-8"))["kort"]}
        utelatt = {x["id"] for x in json.loads((kildemappe / "nokkel.json").read_text(encoding="utf-8")).get("utelatt_fra_maling", [])}
        vurd = {}
        for f in sorted(kildemappe.glob("runde*.json")):
            d = json.loads(f.read_text(encoding="utf-8"))
            for v in d["vurderinger"]:
                vurd[v["id"]] = {**v, "_runde": d.get("runde", 1)}
        sett = set()
        for kid, v in sorted(vurd.items()):
            k = kort[kid]
            f = k["foreslatt"]
            if k["skjema"] in sett or kid in utelatt or (kilde, kid) in IKKE_REGEL:
                continue
            if v["hjemmel"] == "riktig":
                hj = [{"eli": h["eli"], "eid": h["eid"]} for h in f["hjemler"]]
            elif v.get("riktig_hjemmel") and re.match(r"\s*ingen\b", v["riktig_hjemmel"], re.IGNORECASE):
                hj = []
            elif v.get("riktig_hjemmel"):
                h, grunn = lag_regler.hjemmel(v["riktig_hjemmel"])
                if h is None:
                    uloste.append({"kilde": kilde, "id": kid, "skjema": k["skjema"], "riktig_hjemmel": v["riktig_hjemmel"], "grunn": grunn})
                    continue
                hj = [h]
            else:
                uloste.append({"kilde": kilde, "id": kid, "skjema": k["skjema"], "grunn": f"hjemmel «{v['hjemmel']}» uten riktig hjemmel"})
                continue
            sett.add(k["skjema"])
            art = "annet"  # arten er ikke vurdert i kildelaget (KI har ikke kjørt); ingen gjetning (CLAUDE.md §8)
            regler.append({"id": f"jurist-{kilde}-{kid}", "kilder": [kilde], "navn": "^" + re.escape(k["skjema"]) + "$", "utelat": None,
                           "art": art, "ansvarlig": "utgiver", "hjemler": hj,
                           "begrunnelse": f"Juristagenten, runde {v['_runde']} ({kid}): {v['grunnlag']}"})
    fil = MAPPE / "regler.json"
    d = json.loads(fil.read_text(encoding="utf-8"))
    d["regler"] = regler
    fil.write_text(json.dumps(d, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    (JURIST / "uloste-regler.json").write_text(json.dumps(uloste, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(regler), "regler,", len(uloste), "uløste")


if __name__ == "__main__":
    main()

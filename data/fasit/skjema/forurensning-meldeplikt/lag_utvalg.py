"""Utvalget til målingen av mønsteret forurensningsforskriften-meldeplikt (docs/40 §15, CLAUDE.md §23).

  REGELIDE_DB=regelide_test python -I data/fasit/skjema/forurensning-meldeplikt/lag_utvalg.py

Leser kandidater.json (lag_regler.py). Skjema som er vurdert i juristrunden for statsforvalterne (juristrunde/statsforvalter_tjeneste/nokkel.json),
er tatt ut, fordi mønsteret er laget ut fra den. Skjema som har samme navn som et slikt skjema, er også tatt ut (regelen fra juristrunden gjelder
alle skjema med samme navn). Resten måles alle (færre enn 90, som i kildehjemmel-runden). Frøet er skrevet her før trekningen og brukes bare til
å blande kortene. Kortene får nøytrale id-er. Kortet har skjemaet, aktøren og den foreslåtte bestemmelsen med hele paragrafen fra korpuset, men
ikke mønsteret, kapittelnummeret fra mønsteret eller kildetypen. Nøkkelen (nokkel.json) har det juristene ikke ser. Bare SELECT.
Bare standardbiblioteket.
"""
import json
import random
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
SKJEMA = MAPPE.parent
sys.path.insert(0, str(MAPPE))
import lag_regler as lr  # noqa: E402
sys.path.insert(0, str(SKJEMA / "juristrunde"))
import lag_utvalg as felles  # noqa: E402  (juristrunde/lag_utvalg.py: lovtekst med bare SELECT, REGELIDE_DB)
FRO = "20270101:forurensningsforskriften-meldeplikt"
ALLE_UNDER = 90
TIDLIGERE = SKJEMA / "juristrunde" / "statsforvalter_tjeneste"


def vurdert_for():
    ider = {x["ekstern_kilde_id"] for x in json.loads((TIDLIGERE / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    navn = {k["skjema"].strip() for k in json.loads((TIDLIGERE / "utvalg.json").read_text(encoding="utf-8"))["kort"]}
    return ider, navn


def main():
    kand = json.loads((MAPPE / "kandidater.json").read_text(encoding="utf-8"))["kandidater"]
    ider, navn = vurdert_for()
    igjen = sorted((x for x in kand if x["ekstern_kilde_id"] not in ider and x["navn"] not in navn), key=lambda x: x["ekstern_kilde_id"])
    assert len(igjen) < ALLE_UNDER, "flere enn 90: legg inn et tilfeldig utvalg med frøet før trekningen"
    pop = {"kandidater": len(kand), "etter_tidligere_vurderte": len(igjen)}
    valgt = list(igjen)
    random.Random(f"{FRO}:bland").shuffle(valgt)
    tekst = felles.lovtekst({x["hjemmel"] for x in valgt})
    overskrift = {r.split("\t")[0]: r.split("\t")[1] for r in lr.sql(
        "select eid || E'\\t' || coalesce(overskrift, '') from rettskilde_noder where eid in ("
        + ",".join(f"'{e}'" for e in sorted({x['hjemmel'] for x in valgt})) + ") and entitetsstatus = 'gjeldende';")}
    tittel = lr.sql(f"select tittel from rettskilder where eli = '{lr.ELI}' and importrolle = 'primaer' and entitetsstatus = 'gjeldende';")[0]
    kort, nokkel = [], []
    for i, x in enumerate(valgt, 1):
        kid = f"fm{i:03d}"
        kort.append({"id": kid, "skjema": x["navn"], "beskrivelse": x.get("beskrivelse"), "url": x.get("url"), "aktor": ", ".join(x["aktor"]),
                     "foreslatt_hjemmel": [{"rettskilde": tittel, "bestemmelse": "§ " + x["hjemmel"].split("/§")[1], "eid": x["hjemmel"],
                                            "paragrafens_overskrift": overskrift.get(x["hjemmel"]), "paragrafens_tekst": tekst.get(x["hjemmel"])}]})
        nokkel.append({"id": kid, "monster": x["monster"], "kilde": x["kilde"], "ekstern_kilde_id": x["ekstern_kilde_id"],
                       "ekstern_id": x["ekstern_id"], "kapittel": x["kapittel"], "hjemmel": x["hjemmel"]})
    (MAPPE / "utvalg.json").write_text(json.dumps({"fro": FRO, "populasjon": {lr.MONSTER: pop}, "kort": kort}, ensure_ascii=False, indent=1)
                                       + "\n", encoding="utf-8")
    (MAPPE / "nokkel.json").write_text(json.dumps({"fro": FRO, "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(pop, len(kort), "kort")


if __name__ == "__main__":
    main()

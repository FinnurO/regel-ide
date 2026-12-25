"""Utvalget til målingen av mønstrene i kildehjemmel-runden (docs/40 §13, CLAUDE.md §23).

  python -I data/fasit/skjema/kildehjemmel/lag_utvalg.py

Leser kandidater.json (lag_regler.py). For de to mønstrene som er laget ut fra juristrundene i Oppgaveregisteret, er skjema som en jurist har vurdert i en tidligere runde
(nøklene i oppgaveregister_skjema/juristrunde, altinn/juristrunde og altinn/ki-maling) tatt ut. Per mønster: 60 skjema enkelt tilfeldig med
fast frø, eller alle når det er færre enn 90 igjen. Kortene blandes på tvers av mønstrene med samme frø og får nøytrale id-er, så juristene ikke ser
mønsteret. Kortet har skjemaet, aktøren og den foreslåtte bestemmelsen med hele paragrafen fra korpuset, men ikke mønsteret, kildetypen eller
kildens egne henvisninger. Nøkkelen (nokkel.json) har det juristene ikke ser. Bare SELECT. Bare standardbiblioteket.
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
import lag_utvalg as felles  # noqa: E402  (juristrunde/lag_utvalg.py: lovtekst med bare SELECT)
FRO = "20261225:kildehjemmel"
N, ALLE_UNDER = 60, 90
# Mønstrene som er laget ut fra juristrundene i Oppgaveregisteret; for dem tas de tidligere vurderte skjemaene ut. Helsepersonellmønsteret
# er laget ut fra kildeteksten alene, og måles på hele populasjonen.
LAGET_AV_TIDLIGERE = {"ssb-statistikkloven-10", "kilde-pliktparagraf"}
TIDLIGERE = ["oppgaveregister_skjema/juristrunde/nokkel.json", "oppgaveregister_skjema/juristrunde/nokkel2.json",
             "oppgaveregister_skjema/juristrunde/nokkel3.json", "altinn/ki-maling/nokkel.json",
             "altinn/juristrunde/altinn_ressurs/nokkel.json", "altinn/juristrunde/altinn_skjemaoversikt/nokkel.json"]
ORDTALL = ["første", "andre", "tredje", "fjerde", "femte", "sjette", "sjuende", "åttende", "niende", "tiende"]


def vurdert_for():
    ut = set()
    for f in TIDLIGERE:
        d = json.loads((SKJEMA / f).read_text(encoding="utf-8"))
        ut |= {x["ekstern_kilde_id"] for x in d.get("nokkel", d)}
    return ut


def etikett(eid):
    del_ = eid.split("/nor/", 1)[1]
    par, _, ledd = del_.partition("/ledd-")
    t = "§ " + par.lstrip("§")
    return t + (f" {ORDTALL[int(ledd) - 1]} ledd" if ledd.isdigit() and int(ledd) <= 10 else (f" ledd {ledd}" if ledd else ""))


def main():
    kand = json.loads((MAPPE / "kandidater.json").read_text(encoding="utf-8"))["kandidater"]
    ute = vurdert_for()
    valgt, pop = [], {}
    for m in lr.MONSTRE:
        k = sorted((x for x in kand if x["monster"] == m and (m not in LAGET_AV_TIDLIGERE or x["ekstern_kilde_id"] not in ute)),
                   key=lambda x: x["ekstern_kilde_id"])
        pop[m] = {"kandidater": sum(1 for x in kand if x["monster"] == m), "etter_tidligere_vurderte": len(k)}
        valgt += k if len(k) < ALLE_UNDER else random.Random(f"{FRO}:{m}").sample(k, N)
    random.Random(f"{FRO}:bland").shuffle(valgt)
    paragrafer = {x["hjemmel"].split("/ledd-")[0] for x in valgt}
    tekst = felles.lovtekst(paragrafer)
    eli = sorted({p.split("/§")[0] for p in paragrafer})
    titler = json.loads(lr.sql("select coalesce(json_object_agg(eli, tittel), '{}') from rettskilder where eli in ("
                               + ",".join(f"'{e}'" for e in eli) + ") and importrolle = 'primaer';")[0])
    kort, nokkel = [], []
    for i, x in enumerate(valgt, 1):
        kid = f"kh{i:03d}"
        p = x["hjemmel"].split("/ledd-")[0]
        kort.append({"id": kid, "skjema": x["navn"], "beskrivelse": x.get("beskrivelse"), "url": x.get("url"), "aktor": ", ".join(x["aktor"]),
                     "foreslatt_hjemmel": [{"rettskilde": titler.get(p.split("/§")[0]), "bestemmelse": etikett(x["hjemmel"]), "eid": x["hjemmel"],
                                            "paragrafens_overskrift": x["overskrift"], "paragrafens_tekst": tekst.get(p)}]})
        nokkel.append({"id": kid, "monster": x["monster"], "kilde": x["kilde"], "ekstern_kilde_id": x["ekstern_kilde_id"],
                       "ekstern_id": x["ekstern_id"], "hjemmel": x["hjemmel"]})
    (MAPPE / "utvalg.json").write_text(json.dumps({"fro": FRO, "populasjon": pop, "kort": kort}, ensure_ascii=False, indent=1) + "\n",
                                       encoding="utf-8")
    (MAPPE / "nokkel.json").write_text(json.dumps({"fro": FRO, "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(pop, len(kort), "kort")


if __name__ == "__main__":
    main()

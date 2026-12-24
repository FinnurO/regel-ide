"""Duplikatene mellom Oppgaveregisteret og de andre kildene (docs/40 §8.1). Skriver duplikater.json i samme mappe.

  python -I data/fasit/skjema/oppgaveregister_skjema/lag_duplikater.py

Leser forarbeid/oppgaveregister_skjema/overlapp.json. Et par teller som samme skjema når sikkerheten er høy eller middels (lik regel som
importplanen for Altinn-kildene). Kilden som kommer først i rekkefølgen (Skjemakoblinger.Rekkefolge), eier skjemaet og publiserer det:
- par med en tidligere kilde (statsforvalter_tjeneste): skjemaet her publiseres ikke («fjernes»), koblingen står i den andre kilden;
- par med en senere kilde (altinn_ressurs, altinn_skjemaoversikt): skjemaet publiseres her («beholdes»), og den andre kilden skal ikke
  publisere det på nytt. Parene er de kilde 4 valgte i importplanen (én partner per Altinn-post, uklarhet k4-08).
Eksporten (nettside/tools/eksporter-skjemakobling.py) leser fila og tar ikke med skjemaene under «fjernes». Bare standardbiblioteket.
"""
import json
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KILDE = "oppgaveregister_skjema"
REKKEFOLGE = ["statsforvalter_tjeneste", "fylkeskommune_dialogtjeneste", "oppgaveregister_skjema", "altinn_ressurs", "altinn_skjemaoversikt",
              "kommune_tjeneste"]


def main():
    forarbeid = MAPPE.parent / "forarbeid" / KILDE
    par = json.loads((forarbeid / "overlapp.json").read_text(encoding="utf-8"))["par"]
    eiere = {s["ekstern_id"]: s for s in json.loads((forarbeid / "eiere.json").read_text(encoding="utf-8"))["skjema"]}
    fjernes, beholdes = defaultdict(list), defaultdict(list)
    # Parene med Altinn-kildene tas fra importplanen for kilde 4 (import/altinn/importplan.json, «sammenslatt»), som velger den beste
    # partneren per Altinn-post og også har parene som bare er funnet fra Altinn-siden. Uten planen brukes overlapp.json som for de andre.
    plan = MAPPE.parent / "import" / "altinn" / "importplan.json"
    altinn = set()
    if plan.exists():
        for s in json.loads(plan.read_text(encoding="utf-8"))["sammenslatt"]:
            altinn.add(s["kildetype"])
            for t in s["til"]:
                if t["kildetype"] == KILDE:
                    beholdes[t["ekstern_id"]].append({"kilde": s["kildetype"], "ekstern_id": s["ekstern_id"], "tittel": s["navn"],
                                                      "metoder": t["metoder"], "sikkerhet": t["sikkerhet"], "samme_aktor": t["samme_aktor"]})
    for p in par:
        if p["sikkerhet"] not in ("hoy", "middels") or p["annen_kildetype"] in altinn:
            continue
        annen = {"kilde": p["annen_kildetype"], "ekstern_id": p["annen_ekstern_id"], "tittel": p["annen_tittel"], "metoder": p["metoder"],
                 "sikkerhet": p["sikkerhet"], "samme_aktor": p["samme_aktor"]}
        (fjernes if REKKEFOLGE.index(p["annen_kildetype"]) < REKKEFOLGE.index(KILDE) else beholdes)[p["ekstern_id"]].append(annen)

    def liste(d):
        return [{"ekstern_id": e, "ekstern_kilde_id": eiere[e]["ekstern_kilde_id"], "navn": eiere[e]["navn"], "andre": d[e]}
                for e in sorted(d, key=lambda x: eiere[x]["navn"])]
    ut = {
        "kildetype": KILDE,
        "beskrivelse": "Skjema i Oppgaveregisteret som også finnes i en annen kilde (overlapp.json, sikkerhet høy eller middels). Kilden som "
                       "kommer først i rekkefølgen, publiserer skjemaet. «fjernes»: finnes i en tidligere kilde og publiseres ikke her. "
                       "«beholdes»: publiseres her, og de senere kildene skal ikke publisere det på nytt.",
        "skript": "data/fasit/skjema/oppgaveregister_skjema/lag_duplikater.py",
        "sammendrag": {"fjernes": len(fjernes), "beholdes": len(beholdes),
                       "beholdes_par_per_kilde": {k: sum(1 for v in beholdes.values() for a in v if a["kilde"] == k)
                                                  for k in sorted({a["kilde"] for v in beholdes.values() for a in v})}},
        "fjernes": liste(fjernes),
        "beholdes": liste(beholdes),
    }
    (MAPPE / "duplikater.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(ut["sammendrag"])


if __name__ == "__main__":
    main()

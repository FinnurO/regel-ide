"""Utvalget til målingen av handlingstypen (docs/40 §16, data/fasit/PRESISJON.md, CLAUDE.md §23).

  python -I data/fasit/skjema/handlingstype/lag_utvalg.py

Leser rapport/<kilde>.json (tørrkjøringen, kjor.py) og frøet i fro.json, som er skrevet i repoet før trekningen. Per målegruppe og spor: alle
når det unike innholdet er 60 eller færre, ellers 60 enkelt tilfeldig. Kortene blandes og får nøytrale id-er, så juristene ikke ser sporet.
Kortet har skjemaet og forslaget, men ikke sporet, regelen, konfidensen eller begrunnelsen. Nøkkelen (nokkel.json) har det juristene ikke ser,
og versjonen av sporet som ble målt (hashen av mønsteret, eller promptversjonen for KI). Skriver utvalg.json, nokkel.json og delene.json.
Bare standardbiblioteket.
"""
import json
import random
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
sys.path.insert(0, str(MAPPE))
import handlingstype as ht  # noqa: E402

N = 60
DEL = 150
KILDER = ["statsforvalter_tjeneste", "fylkeskommune_dialogtjeneste", "altinn_ressurs", "altinn_skjemaoversikt", "kommune_tjeneste"]


def main():
    fro = json.loads((MAPPE / "fro.json").read_text(encoding="utf-8"))["fro"]
    m = ht.monstre()
    beskr = m["kilder"]
    pop = {}
    for k in KILDER:
        r = json.loads((MAPPE / "rapport" / f"{k}.json").read_text(encoding="utf-8"))
        assert r["versjon"] == m["versjon"] and r["promptversjon"] == m["promptversjon"], (k, r["versjon"], m["versjon"])
        for s in r["skjema"]:
            if s.get("utfall") is None:
                continue
            g = r["malegruppe"]
            pop.setdefault((g, s["spor"]), {}).setdefault(s["nokkel"], dict(s, kilde=k))
    valgt, populasjon = [], {}
    for (g, spor) in sorted(pop):
        enheter = sorted(pop[(g, spor)].values(), key=lambda s: s["nokkel"])
        populasjon.setdefault(g, {})[spor] = len(enheter)
        valgt += enheter if len(enheter) <= N else random.Random(f"{fro}:{g}:{spor}").sample(enheter, N)
    random.Random(f"{fro}:bland").shuffle(valgt)
    kort, nokkel = [], []
    for i, s in enumerate(valgt, 1):
        kid = f"ht{i:04d}"
        g = m["malegrupper"][s["kilde"]]
        forslag = {"handling": False} if s["utfall"] == "ikke_handling" else {"handling": True, "handlingstype": s.get("handlingstype"), "utfort_av": s.get("utfort_av")}
        kort.append({"id": kid, "navn": s["navn"], "beskrivelse": s.get("beskrivelse"), "tema": s.get("tema"), "url": s.get("url"), "kilde": beskr[s["kilde"]],
                     "forslag": forslag})
        nokkel.append({"id": kid, "gruppe": g, "spor": s["spor"], "kilde": s["kilde"], "nokkel": s["nokkel"], "ekstern_kilde_id": s["ekstern_kilde_id"],
                       "utfall": s["utfall"], "handlingstype": s.get("handlingstype"), "utfort_av": s.get("utfort_av"),
                       "malt_versjon": m["promptversjon"] if s["spor"] == "ki" else ht.sporhash(m, s["spor"])})
    deler = {f"{j + 1:02d}": [k["id"] for k in kort[j * DEL:(j + 1) * DEL]] for j in range((len(kort) + DEL - 1) // DEL)}
    skriv = lambda navn, d: (MAPPE / navn).write_text(json.dumps(d, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    skriv("utvalg.json", {"fro": fro, "populasjon": populasjon, "kort": kort})
    skriv("nokkel.json", {"fro": fro, "versjon": m["versjon"], "promptversjon": m["promptversjon"], "nokkel": nokkel})
    skriv("delene.json", deler)
    print(json.dumps(populasjon, ensure_ascii=False), len(kort), "kort,", len(deler), "deler")


if __name__ == "__main__":
    main()

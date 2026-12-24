"""Juristutvalget for Oppgaveregisteret (docs/40 §8.1, CLAUDE.md §23).

  python -I data/fasit/skjema/oppgaveregister_skjema/juristrunde/lag_utvalg.py

Leser rapporten data/fasit/skjema/rapport/oppgaveregister_skjema.json (kjøringen med registerreglene, uten juristreglene) og trekker et
stratifisert utvalg med fast frø:
- «register» (60): hjemmelen kommer fra registerregelen (lovhjemlene etaten har registrert), aktøren er eieren;
- «ki_aktor_sikker» (25): aktøren er sikker etter terskelen, hjemmelen er KI-ens forslag (usikker);
- «aktor_usikker» (15): aktøren er usikker.
I tillegg alle Tolletatens skjema som ikke er trukket (stratum «tolletaten», id tl…): de måles ikke, men juristen velger etaten eller
hovedkontoret etter loven og gir hjemmelen.

Skriver utvalg.json (til juristen, uten modellererens begrunnelser og uten stratum) og nokkel.json (stratum, sikkerhet per lag, ekstern_id og
aktøren som regel-form). Lovteksten hentes fra den delte basen med bare SELECT (funksjonen lovtekst i data/fasit/skjema/juristrunde/lag_utvalg.py).
"""
import importlib.util
import json
import random
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
SKJEMA = MAPPE.parents[1]
KILDE = "oppgaveregister_skjema"
FRO = "20261224:oppgaveregister_skjema"
STRATA = [("register", 60), ("ki_aktor_sikker", 25), ("aktor_usikker", 15)]
TOLLETATEN = {"974761343", "880455702"}

spec = importlib.util.spec_from_file_location("lag_utvalg_felles", SKJEMA / "juristrunde" / "lag_utvalg.py")
felles = importlib.util.module_from_spec(spec)
spec.loader.exec_module(felles)


def stratum(r):
    if (r["Regel"] or "").startswith("register-"):
        return "register"
    if r["AktorSikkerhet"] == "sikker":
        return "ki_aktor_sikker"
    return "aktor_usikker"


def main():
    rapport = json.loads((SKJEMA / "rapport" / f"{KILDE}.json").read_text(encoding="utf-8"))
    eiere = {s["ekstern_id"]: s for s in json.loads((SKJEMA / "forarbeid" / KILDE / "eiere.json").read_text(encoding="utf-8"))["skjema"]}
    refs = defaultdict(list)
    for x in json.loads((SKJEMA / "forarbeid" / KILDE / "lovreferanser.json").read_text(encoding="utf-8"))["referanser"]:
        if x["tekst"] not in refs[x["ekstern_id"]]:
            refs[x["ekstern_id"]].append(x["tekst"])
    rng = random.Random(FRO)
    grupper = defaultdict(list)
    for r in rapport["Resultater"]:
        grupper[stratum(r)].append(r)
    valgt = []
    for navn, n in STRATA:
        g = sorted(grupper[navn], key=lambda r: r["EksternKildeId"])
        valgt += [(navn, r) for r in rng.sample(g, min(n, len(g)))]
    rng.shuffle(valgt)
    trukket = {r["EksternKildeId"] for _, r in valgt}
    toll = sorted((r for r in rapport["Resultater"] if eiere[r["EksternId"]]["eier"]["organisasjonsnummer"] in TOLLETATEN
                   and r["EksternKildeId"] not in trukket), key=lambda r: r["Navn"])
    tekst = felles.lovtekst({h["Eid"] for _, r in valgt for h in r["Hjemler"]} | {h["Eid"] for r in toll for h in r["Hjemler"]})
    kort, nokkel = [], []
    for i, (navn, r) in enumerate([*valgt, *[("tolletaten", r) for r in toll]], 1):
        kid = f"tl{i:03d}" if navn == "tolletaten" else f"op{i:03d}"
        eier = eiere[r["EksternId"]]["eier"]
        aktorer = sorted({a["Navn"] for a in r["Aktorer"]})
        kort.append({
            "id": kid,
            "skjema": r["Navn"],
            "beskrivelse": r["Beskrivelse"],
            "tema": r["Tema"],
            "url": r["Url"],
            "eier": f"{eier['navn']} ({eier['organisasjonsnummer']})",
            "registerets_lovhjemler": refs[r["EksternId"]],
            "foreslatt": {
                "art": r["Art"],
                "ansvarlig": (aktorer[0] if aktorer else r["AnsvarligForslag"]) +
                             (f" ({r['Aktorer'][0]['Orgnr']})" if r["Aktorer"] and r["Aktorer"][0].get("Orgnr") else ""),
                "uten_lovhjemmel": r["UtenLovhjemmel"],
                "hjemler": [{"rettskilde": h["Rettskilde"], "eli": h["Eli"], "eid": h["KortEid"], "eid_full": h["Eid"], "etikett": h["Etikett"],
                             "tekst": tekst.get(h["Eid"])} for h in r["Hjemler"]],
            },
        })
        nokkel.append({"id": kid, "ekstern_kilde_id": r["EksternKildeId"], "ekstern_id": r["EksternId"], "stratum": navn,
                       "aktor": r["AktorSikkerhet"], "hjemmel": r["HjemmelSikkerhet"], "aktor_grunn": r["AktorGrunn"],
                       "hjemmel_grunn": r["HjemmelGrunn"], "regel": r["Regel"],
                       "ansvarlig_regel": "utgiver" if r["Lag1Kilde"] == "kilde:tilbys_av" else
                       (f"orgnr:{r['Aktorer'][0]['Orgnr']}" if r["Aktorer"] and r["Aktorer"][0].get("Orgnr") else r["AnsvarligForslag"])})
    (MAPPE / "utvalg.json").write_text(json.dumps({"kilde": KILDE, "kort": kort}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (MAPPE / "nokkel.json").write_text(json.dumps({"kilde": KILDE, "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(kort), {n: sum(1 for x in nokkel if x["stratum"] == n) for n in [s for s, _ in STRATA] + ["tolletaten"]})


if __name__ == "__main__":
    main()

"""Eksporterer skjemakoblingen til nettsiden (nettside/skjema/, docs/40 §8).

  python nettside/tools/eksporter-skjemakobling.py

Leser rapportene fra POST /api/skjema/aktor-hjemmel (data/fasit/skjema/rapport/<kilde>.json, med resultatene), uklarhetene
(data/fasit/skjema/uklarheter.json) og målingene (data/fasit/presisjon.json, id skjemakobling-<kilde med bindestrek>-aktor/-hjemmel). Skriver
nettside/data/skjema/register.json (kildene, tallene, presisjonen og uklarhetene) og nettside/data/skjema/<kilde>.json (ett element per
skjema: de koblede og de usikre). Kildene med mange skjema (kommune_tjeneste) skal deles per aktør når de kommer; formatet er det samme.
Ingen personnavn: skriptet stopper hvis eksporten inneholder navnene på listen i nettside/tools/eksporter-data.ps1. Bare standardbiblioteket.
"""
import json
import re
from datetime import date
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
FASIT = ROT / "data" / "fasit" / "skjema"
RAPPORT = FASIT / "rapport"
UT = ROT / "nettside" / "data" / "skjema"
LISENS = "NLOD 2.0 (https://data.norge.no/nlod/no/2.0)"
SPERRET = re.compile(r"johann|olafsson|finnur", re.IGNORECASE)
KILDENAVN = {
    "statsforvalter_tjeneste": "Statsforvalteren: «Skjema og tjenester»",
    "fylkeskommune_dialogtjeneste": "Fylkeskommunenes dialogportaler",
    "oppgaveregister_skjema": "Oppgaveregisteret",
    "altinn_ressurs": "Ressursregisteret i Altinn",
    "altinn_skjemaoversikt": "Skjemaoversikten i Altinn",
    "kommune_tjeneste": "Kommunenes skjemakataloger",
}
REKKEFOLGE = list(KILDENAVN)


def maling(presisjon, rid):
    r = next((r for r in presisjon["regler"] if r["id"] == rid), None)
    if not r or not r.get("maling"):
        return None
    m = r["maling"]
    return {"riktige": m["riktige"], "n": m["n"], "presisjon": m["presisjon"], "wilson95": m["wilson95"], "dato": m["dato"]}


def element(r):
    aktorer = [{"id": a["Id"], "navn": a["Navn"], "orgnr": a.get("Orgnr"), "klasse": a["Utfall"] == "klasse"}
               for a in r["Aktorer"]]
    unike = list({a["id"]: a for a in aktorer}.values())
    return {
        "id": r["EksternKildeId"],
        "navn": r["Navn"],
        "url": r["Url"],
        "tema": r["Tema"],
        "art": r["Art"],
        "status": "koblet" if r["Koblet"] else "aktor" if r["AktorSikkerhet"] == "sikker" else "usikker",
        "aktorer": unike,
        "aktor_sikker": r["AktorSikkerhet"] == "sikker",
        "aktor_grunn": r["AktorGrunn"],
        "ansvarlig_forslag": None if r["AnsvarligForslag"] in (None, "utgiver") else r["AnsvarligForslag"],
        "hjemler": [{"eid": h["Eid"], "etikett": h["Etikett"], "rettskilde": h["Rettskilde"],
                     "kortnavn": (h.get("Kortnavn") or "").split(" – ")[0] or None} for h in r["Hjemler"]],
        "uten_lovhjemmel": r["UtenLovhjemmel"],
        "hjemmel_sikker": r["HjemmelSikkerhet"] == "sikker",
        "hjemmel_grunn": r["HjemmelGrunn"],
        "ikke_funnet": r["UloesteLover"],
        "begrunnelse": r["Begrunnelse"],
        "regel": r["Regel"],
        "kilde": r["Oppdagelseskilde"],
    }


def main():
    presisjon = json.loads((ROT / "data" / "fasit" / "presisjon.json").read_text(encoding="utf-8"))
    uklarheter = json.loads((ROT / "data" / "fasit" / "skjema" / "uklarheter.json").read_text(encoding="utf-8"))
    UT.mkdir(parents=True, exist_ok=True)
    kilder = []
    for kilde in REKKEFOLGE:
        sti = RAPPORT / f"{kilde}.json"
        if not sti.exists():
            continue
        d = json.loads(sti.read_text(encoding="utf-8"))
        # [Ny, kilde 3] Duplikatene som en tidligere kilde publiserer (data/fasit/skjema/<kilde>/duplikater.json, «fjernes»), tas ikke med.
        dup = FASIT / kilde / "duplikater.json"
        fjernes = {x["ekstern_id"] for x in json.loads(dup.read_text(encoding="utf-8"))["fjernes"]} if dup.exists() else set()
        elementer = [element(r) for r in d["Resultater"] if r["EksternId"] not in fjernes]
        fil = {
            "_kilde": f"POST /api/skjema/aktor-hjemmel?kilde={kilde} (data/fasit/skjema/rapport/{kilde}.json)",
            "_lisens": LISENS,
            "_merk": "Maskinelle forslag (KI-sporet): ansvarlig aktør og hjemmel for hvert høstet skjema. status «koblet» = begge lag over "
                     "terskelen for sikker (docs/40 §5); «aktor» = aktøren er sikker, hjemmelen er et usikkert forslag; «usikker» = aktøren er "
                     "usikker. Grunnen står per lag. Ingenting er godkjent av et menneske.",
            "kilde": kilde,
            "skjema": elementer,
        }
        tekst = json.dumps(fil, ensure_ascii=False, separators=(",", ":"))
        if SPERRET.search(tekst):
            raise SystemExit(f"Personnavn i eksporten for {kilde}; stopper.")
        # [Ny, kilde 3] En kilde med egen mappe i data/fasit/skjema/ får også egen mappe på nettsiden (UT/<kilde>/skjema.json).
        fil_ut = f"{kilde}/skjema.json" if (FASIT / kilde).is_dir() else f"{kilde}.json"
        (UT / fil_ut).parent.mkdir(parents=True, exist_ok=True)
        (UT / fil_ut).write_text(tekst, encoding="utf-8")
        kilder.append({
            "kilde": kilde,
            "navn": KILDENAVN[kilde],
            "fil": f"skjema/{fil_ut}",
            "skjema": len(elementer),
            "duplikater_fjernet": len(fjernes),
            "koblet": sum(1 for e in elementer if e["status"] == "koblet"),
            "aktor": sum(1 for e in elementer if e["status"] == "aktor"),
            "usikker": sum(1 for e in elementer if e["status"] == "usikker"),
            "aktor_sikker": sum(1 for e in elementer if e["aktor_sikker"]),
            "hjemmel_sikker": sum(1 for e in elementer if e["hjemmel_sikker"]),
            "presisjon": {"aktor": maling(presisjon, f"skjemakobling-{kilde.replace('_', '-')}-aktor"),
                          "hjemmel": maling(presisjon, f"skjemakobling-{kilde.replace('_', '-')}-hjemmel")},
        })
    # Kildene som deles per aktør (kommune_tjeneste) har sin egen eksport, som skriver oppføringen i UT/<kilde>/kilde.json.
    for kilde in REKKEFOLGE:
        egen = UT / kilde / "kilde.json"
        if egen.exists() and not any(k["kilde"] == kilde for k in kilder):
            k = json.loads(egen.read_text(encoding="utf-8"))
            k["presisjon"] = {"aktor": maling(presisjon, f"skjemakobling-{kilde.replace('_', '-')}-aktor"),
                              "hjemmel": maling(presisjon, f"skjemakobling-{kilde.replace('_', '-')}-hjemmel")}
            kilder.append(k)
    register = {
        "_kilde": "nettside/tools/eksporter-skjemakobling.py fra data/fasit/skjema/ (rapportene, uklarhetene) og data/fasit/presisjon.json",
        "_lisens": LISENS,
        "eksportert": date.today().isoformat(),
        "terskel": json.loads((ROT / "data" / "fasit" / "skjema" / "skjemakobling.json").read_text(encoding="utf-8"))["terskel"]["beskrivelse"],
        "kilder": kilder,
        # [Ny, kilde 3] Uklarhetene per kilde (data/fasit/skjema/<kilde>/uklarheter.json) flettes inn etter de felles.
        "uklarheter": uklarheter["uklarheter"] + [u for k in REKKEFOLGE if (FASIT / k / "uklarheter.json").exists()
                                                  for u in json.loads((FASIT / k / "uklarheter.json").read_text(encoding="utf-8"))["uklarheter"]],
    }
    tekst = json.dumps(register, ensure_ascii=False, indent=1)
    if SPERRET.search(tekst):
        raise SystemExit("Personnavn i registeret; stopper.")
    (UT / "register.json").write_text(tekst, encoding="utf-8")
    for k in kilder:
        print(k["kilde"], k["skjema"], "koblet", k["koblet"], "aktør sikker, hjemmel usikker", k["aktor"], "usikker", k["usikker"])


if __name__ == "__main__":
    main()

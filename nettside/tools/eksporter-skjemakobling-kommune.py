"""Eksporterer skjemakoblingen for kommunenes skjema (kilde 5, kommune_tjeneste) til nettsiden, delt per kommune (docs/40 §8).

  python nettside/tools/eksporter-skjemakobling-kommune.py [--rapport <sti til rapporten fra POST /api/skjema/aktor-hjemmel>]

Med --rapport kondenseres den fulle rapporten (15 000 resultater med begrunnelser, for stor for repoet) til
data/fasit/skjema/kommune_tjeneste/resultat.json: én rad per skjema med handlingen, regelen, statusen og aktøren der den ikke er kommunen
(navnet, adressen, kommunen og klyngen står i forarbeidet, eiere.json). Tallene fra rapporten legges i samme fil. Uten --rapport brukes resultat.json som det er.

Skriver så nettside/data/skjema/kommune_tjeneste/:
- indeks.json: kommunene (orgnr, navn, antall per status, fil), klyngene (navn, antall kommuner og skjema, art, hjemmel, sikkerhet, grunn,
  kommunene) og reglene (art, aktør, hjemmel, grunn) som radene peker på;
- <orgnr>.json per kommune: skjemaene (navn, url, klynge, regel, status, aktør der den ikke er kommunen);
- kilde.json: oppføringen i register.json (leses av eksporter-skjemakobling.py).

Hjemmelen vises fra regelen (regler.json), med etiketten og rettskilden fra rapporten. Ingen personnavn (samme sperre som
eksporter-skjemakobling.py). Bare standardbiblioteket.
"""
import argparse
import collections
import json
import re
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
FASIT = ROT / "data" / "fasit" / "skjema"
MAPPE = FASIT / "kommune_tjeneste"
FORARBEID = FASIT / "forarbeid" / "kommune_tjeneste"
UT = ROT / "nettside" / "data" / "skjema" / "kommune_tjeneste"
KILDE = "kommune_tjeneste"
LISENS = "NLOD 2.0 (https://data.norge.no/nlod/no/2.0)"
SPERRET = re.compile(r"johann|olafsson|finnur", re.IGNORECASE)


def pascal(x):
    """API-et svarer med camelCase; de lagrede rapportene har PascalCase. Begge godtas."""
    if isinstance(x, dict):
        return {(k[:1].upper() + k[1:]): (v if k[:1].islower() and k in ("perArt", "perGrunn", "aktorPerSikkerhet", "hjemmelPerSikkerhet", "ukjenteAktorer", "ukjenteLover") else pascal(v)) for k, v in x.items()}
    if isinstance(x, list):
        return [pascal(v) for v in x]
    return x


def status(r):
    if r["AktorSikkerhet"] != "sikker":
        return "usikker"
    return "koblet" if r["HjemmelSikkerhet"] == "sikker" else "aktor"


def kondenser(rapport_sti):
    d = pascal(json.loads(Path(rapport_sti).read_text(encoding="utf-8")))
    eiere = json.loads((FORARBEID / "eiere.json").read_text(encoding="utf-8"))
    per_handling = {s["handling_id"]: s for s in eiere["skjema"]}
    per_url = {}
    for s in eiere["skjema"]:
        per_url.setdefault(s["url"], s)
    rader, hjemler, mangler = [], {}, 0
    for r in d["Resultater"]:
        hids = list(dict.fromkeys(a["HandlingId"] for a in r["Aktorer"]))
        s = next((per_handling[h] for h in hids if h in per_handling), None) or per_url.get(r["Url"])
        if s is None:
            mangler += 1
            continue
        for h in r["Hjemler"]:
            hjemler[h["Eid"]] = {"etikett": h["Etikett"], "rettskilde": h["Rettskilde"], "kortnavn": (h.get("Kortnavn") or "").split(" – ")[0] or None}
        rad = {"id": r["EksternKildeId"], "handling": s["handling_id"], "regel": (r["Regel"] or "").removeprefix("regel:"), "status": status(r)}
        andre = [{"id": a["Id"], "navn": a["Navn"], "orgnr": a.get("Orgnr"), "klasse": a["Utfall"] == "klasse"}
                 for a in r["Aktorer"] if a["Id"] != s["aktor_id"]]
        if andre:
            rad["aktor"] = list({a["id"]: a for a in andre}.values())
        if not r["Aktorer"]:
            rad["aktor_uloest"] = r.get("UloestAktor")
        rader.append(rad)
    ut = {
        "_kilde": f"POST /api/skjema/aktor-hjemmel?kilde={KILDE}, kondensert av nettside/tools/eksporter-skjemakobling-kommune.py",
        "kjoring": {k: d[k] for k in ("Skjema", "Handlinger", "Koblede", "Usikre", "PerArt", "AktorPerSikkerhet", "HjemmelPerSikkerhet",
                                      "KiKallGjort", "KiKostnadEur", "Nye", "Oppdatert", "Uendret", "Foreldet", "Hull")},
        "uten_kommune": mangler,
        "hjemler": hjemler,
        "skjema": sorted(rader, key=lambda x: x["handling"]),
    }
    (MAPPE / "resultat.json").write_text(json.dumps(ut, ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")
    print(f"resultat.json: {len(rader)} skjema ({mangler} uten kommune)")


def hjemmel_visning(regel, hjemler):
    return [{"eid": h["eid"], **hjemler.get(h["eid"], {"etikett": h["eid"].rsplit("/nor/", 1)[-1], "rettskilde": h["eli"], "kortnavn": None})}
            for h in regel["hjemler"]]


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--rapport")
    a = ap.parse_args()
    if a.rapport:
        kondenser(a.rapport)
    res = json.loads((MAPPE / "resultat.json").read_text(encoding="utf-8"))
    regelfil = json.loads((MAPPE / "regler.json").read_text(encoding="utf-8"))
    eiere = json.loads((FORARBEID / "eiere.json").read_text(encoding="utf-8"))
    klyngenavn = {k["klynge_id"]: k for k in json.loads((FORARBEID / "klynger.json").read_text(encoding="utf-8"))["klynger"]}
    aktorer = eiere["aktorer"]
    per_handling = {s["handling_id"]: s for s in eiere["skjema"]}

    regler = {}
    for r in regelfil["regler"]:
        regler[r["id"]] = {
            "art": r["art"], "ansvarlig": None if r["ansvarlig"] == "utgiver" else r["ansvarlig"],
            "aktor_sikker": r.get("aktor_sikkerhet", "sikker") == "sikker", "aktor_grunn": r.get("aktor_grunn"),
            "hjemler": hjemmel_visning(r, res["hjemler"]), "uten_lovhjemmel": r["uten_lovhjemmel"],
            "hjemmel_sikker": r.get("hjemmel_sikkerhet", "sikker") == "sikker", "hjemmel_grunn": r.get("hjemmel_grunn"),
            "begrunnelse": r["begrunnelse"],
        }

    per_kommune = collections.defaultdict(list)
    per_klynge = collections.defaultdict(lambda: collections.Counter())
    for s in res["skjema"]:
        e = per_handling[s["handling"]]
        s = {**s, "kommune": e["aktor_id"], "klynge": e["klynge_id"]}
        rad = {"id": s["id"], "navn": e["navn"], "url": e["url"], "klynge": e["klynge_id"], "regel": s["regel"], "status": s["status"]}
        if s.get("aktor"):
            rad["aktor"] = s["aktor"]
        per_kommune[s["kommune"]].append(rad)
        per_klynge[s["klynge"]][s["kommune"]] += 1

    UT.mkdir(parents=True, exist_ok=True)
    for f in UT.glob("*.json"):
        f.unlink()
    kommuner = []
    for kid, rader in per_kommune.items():
        k = aktorer[kid]
        fil = f"{k['organisasjonsnummer']}.json"
        tekst = json.dumps({"_lisens": LISENS, "kommune": {"id": kid, "navn": k["navn"], "orgnr": k["organisasjonsnummer"]}, "skjema": rader},
                           ensure_ascii=False, separators=(",", ":"))
        if SPERRET.search(tekst):
            raise SystemExit(f"Personnavn i eksporten for {k['navn']}; stopper.")
        (UT / fil).write_text(tekst, encoding="utf-8")
        c = collections.Counter(r["status"] for r in rader)
        kommuner.append({"id": kid, "navn": k["navn"], "orgnr": k["organisasjonsnummer"], "kommunenummer": k.get("kommunenummer"),
                         "fil": f"skjema/kommune_tjeneste/{fil}", "skjema": len(rader),
                         "koblet": c["koblet"], "aktor": c["aktor"], "usikker": c["usikker"]})
    kommuner.sort(key=lambda x: x["navn"])

    klynger = []
    for kl, teller in per_klynge.items():
        rid = f"kommune-{kl}"
        r = regler.get(rid) or regler["kommune-restklynger"]
        info = klyngenavn.get(kl, {})
        klynger.append({"id": kl, "navn": info.get("navn") or kl, "regel": rid if rid in regler else "kommune-restklynger",
                        "kommuner": len(teller), "skjema": sum(teller.values()), "kommuneliste": sorted(teller)})
    klynger.sort(key=lambda x: (-x["kommuner"], -x["skjema"], x["navn"]))

    c = collections.Counter(s["status"] for s in res["skjema"])
    sikre_klynger = [k for k in klynger if k["regel"] != "kommune-restklynger" and regler[k["regel"]]["hjemmel_sikker"] and regler[k["regel"]]["aktor_sikker"]]
    indeks = {
        "_kilde": "nettside/tools/eksporter-skjemakobling-kommune.py fra data/fasit/skjema/kommune_tjeneste/ (resultat.json, regler.json) og forarbeidet",
        "_lisens": LISENS,
        "_merk": "Kommunenes skjema koblet til ansvarlig aktør og hjemmel. Hjemmelen er avgjort per klynge (samme skjematype hos mange kommuner) "
                 "av juristagenten (KI), i to runder; restklyngene hos én kommune er ikke vurdert. Ingenting er godkjent av et menneske.",
        "tall": {"skjema": len(res["skjema"]), "koblet": c["koblet"], "aktor": c["aktor"], "usikker": c["usikker"], "kommuner": len(kommuner),
                 "klynger": len(klynger), "klynger_sikre": len(sikre_klynger), "skjema_i_sikre_klynger": sum(k["skjema"] for k in sikre_klynger)},
        "kommuner": kommuner,
        "klynger": klynger,
        "regler": regler,
    }
    tekst = json.dumps(indeks, ensure_ascii=False, separators=(",", ":"))
    if SPERRET.search(tekst):
        raise SystemExit("Personnavn i indeksen; stopper.")
    (UT / "indeks.json").write_text(tekst, encoding="utf-8")
    kilde = {"kilde": KILDE, "navn": "Kommunenes skjemakataloger", "fil": None, "indeks": "skjema/kommune_tjeneste/indeks.json",
             "skjema": len(res["skjema"]), "koblet": c["koblet"], "aktor": c["aktor"], "usikker": c["usikker"],
             "aktor_sikker": c["koblet"] + c["aktor"], "hjemmel_sikker": None}
    (UT / "kilde.json").write_text(json.dumps(kilde, ensure_ascii=False, indent=1), encoding="utf-8")
    print(f"{len(kommuner)} kommuner, {len(klynger)} klynger ({len(sikre_klynger)} sikre), {dict(c)}")


if __name__ == "__main__":
    main()

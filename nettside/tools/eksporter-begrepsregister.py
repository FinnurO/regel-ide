#!/usr/bin/env python3
"""
Eksporterer begrepsregisteret til nettsiden (nettside/data/begreper/), oppdraget 2026-12-24.

Leser bare fra API-et, med to kall:
  GET /api/begreper/register            hele registeret: begrepet, statusen slik den vises, eier, rettskilde, antall tagger og målt presisjon
  GET /api/begreper/register/tagget-i   per begrep rettskildene og leddene der det er tagget (delte tagger: fasit, mønster, KI, forekomst)

Begge er rene leseendepunkter. Scriptet skriver aldri til basen.

Filene:
  data/begreper/oversikt.json        alle begrepene som skal på nettsiden, kort (term, kategori, status, eier, hjemmel, antall tagger, regel),
                                     eierne med antall, presisjonen per regel, og forslagene under terskelen med antall og grunn
  data/begreper/eier/<eier>.json     én fil per eier (departementet, «ingen» for klasser, roller og områder): definisjonen og hvor begrepet
                                     er tagget (rettskilde, antall tagger, antall ledd og de første 25 leddene). Rettskildene står én gang
                                     per fil, i «rettskilder», og taggetI viser til dem med id.

Terskelen (oppdraget 2026-12-24, samme mål som skjemasiden, docs/09 §66): en regel med målt presisjon under 0,9, eller med nedre grense i
Wilson 95 % under 0,8, kommer ikke på nettsiden som begreper. Begrepene telles i «underTerskel» med regelen og grunnen. En regel uten måling
vises med «ikke målt» (docs/09 §62).

Kjøring (fra repo-roten, mot appen på master etter fletting):
  python -I nettside/tools/eksporter-begrepsregister.py --api http://localhost:5187 --bruker-id <id>

Personvern: opprettet_av og sist_endret_av er ikke med (personnavn i dev-miljøet). Eieren er en virksomhet, og den er med.
"""
import argparse
import datetime
import json
import os
import sys
import urllib.request

TERSKEL_PRESISJON = 0.9
TERSKEL_NEDRE = 0.8
# Leddene per rettskilde i detaljfilene. Siden viser like mange; resten telles («og N ledd til»). Områdene «Norge» og fylkene er tagget i
# tusenvis av ledd, og uten grensen blir fila for områdene flere MB.
MAKS_LEDD = 25

ROT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
DATA = os.path.join(ROT, "data")


def hent(api, sti, bruker_id):
    req = urllib.request.Request(api.rstrip("/") + sti, headers={"Accept": "application/json"})
    if bruker_id:
        req.add_header("X-Bruker-Id", bruker_id)
    with urllib.request.urlopen(req, timeout=600) as svar:
        return json.load(svar)


def skriv(relsti, data):
    sti = os.path.join(DATA, relsti)
    os.makedirs(os.path.dirname(sti), exist_ok=True)
    with open(sti, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, ensure_ascii=False, separators=(",", ":"))
        f.write("\n")
    return os.path.getsize(sti)


def relativ(eid, eli):
    """Leddets eId uten rettskildens ELI foran, så filene blir mindre. Siden setter dem sammen igjen."""
    if eid and eli and eid.startswith(eli + "/"):
        return eid[len(eli) + 1:]
    return eid


def under_terskel(maling):
    if not maling:
        return None
    grunner = []
    if maling["presisjon"] < TERSKEL_PRESISJON:
        grunner.append(f"presisjonen er {maling['presisjon']:.2f}, under {TERSKEL_PRESISJON}".replace(".", ","))
    if maling["wilsonLav"] is not None and maling["wilsonLav"] < TERSKEL_NEDRE:
        grunner.append(f"nedre grense er {maling['wilsonLav']:.2f}, under {TERSKEL_NEDRE}".replace(".", ","))
    return "; ".join(grunner) or None


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--api", required=True, help="for eksempel http://localhost:5187")
    ap.add_argument("--bruker-id", default=None, help="X-Bruker-Id (endepunktene krever den ikke, men den sendes hvis den er gitt)")
    ap.add_argument("--kilde", default="den delte basen", help="hvilken base API-et leser (står i _kilde)")
    a = ap.parse_args()

    rader = hent(a.api, "/api/begreper/register", a.bruker_id)
    tagget = {t["begrepId"]: t["rettskilder"] for t in hent(a.api, "/api/begreper/register/tagget-i", a.bruker_id)}
    naa = datetime.datetime.now(datetime.timezone.utc).replace(microsecond=0).isoformat().replace("+00:00", "Z")

    # Presisjonen per regel, og hvilke regler som er under terskelen.
    regler, ute = {}, {}
    for r in rader:
        regel = (r["merke"] or {}).get("regel")
        if regel and regel["id"] not in regler:
            m = regel.get("maling")
            regler[regel["id"]] = {"navn": regel["navn"], "maling": m and {k: m.get(k) for k in
                                   ("riktige", "n", "presisjon", "wilsonLav", "wilsonHoy", "dato", "kilde", "maltAv", "utvalg")}, "merknad": regel.get("merknad")}
            grunn = under_terskel(m)
            if grunn:
                ute[regel["id"]] = grunn

    med, under = [], {}
    for r in rader:
        regel = ((r["merke"] or {}).get("regel") or {}).get("id")
        if regel in ute:
            u = under.setdefault(regel, {"regel": regel, "navn": regler[regel]["navn"], "grunn": ute[regel], "antall": 0, "perEier": {}})
            u["antall"] += 1
            navn = (r["eier"] or {}).get("navn") or "Uten eier"
            u["perEier"][navn] = u["perEier"].get(navn, 0) + 1
        else:
            med.append(r)

    # Eksempelsidene: lovteksten med taggene for noen rettskilder (rettskilder/eksempel/#<nøkkel>), og klassesidene (klasser/?id=).
    eksempler, klassesider = {}, []
    try:
        with open(os.path.join(DATA, "rettskilder", "tagg-eksempler.json"), encoding="utf-8") as f:
            for e in json.load(f)["eksempler"]:
                if e.get("rettskilde", {}).get("eli"):
                    eksempler[e["rettskilde"]["eli"]] = e["nokkel"]
        with open(os.path.join(DATA, "klasser", "register.json"), encoding="utf-8") as f:
            klassesider = sorted(k["id"] for k in json.load(f)["klasser"])
    except FileNotFoundError:
        pass

    eiere, lovkilder, kort = {}, {}, []
    for r in med:
        b, eier, lk = r["begrep"], r["eier"], r["lovkilde"]
        nokkel = eier["id"] if eier else "ingen"
        e = eiere.setdefault(nokkel, {"id": nokkel, "navn": eier["navn"] if eier else "Uten eier (klasser, roller og områder)",
                                      "organisasjonsnummer": eier.get("organisasjonsnummer") if eier else None,
                                      "antall": 0, "perStatus": {}, "begreper": []})
        e["antall"] += 1
        for t in tagget.get(b["id"], []):
            rk = t["rettskilde"]
            e.setdefault("rettskilder", {})[rk["id"]] = {"tittel": rk["tittel"], "kortnavn": rk.get("kortnavn"), "eli": rk.get("eli")}
        e["perStatus"][r["visningsstatus"]] = e["perStatus"].get(r["visningsstatus"], 0) + 1
        if lk:
            lovkilder[lk["id"]] = {"tittel": lk["tittel"], "kortnavn": lk.get("kortnavn"), "eli": lk.get("eli")}
        regel = ((r["merke"] or {}).get("regel") or {}).get("id")
        rad = {"id": b["id"], "term": b["term"], "kategori": b.get("begrepskategori"), "status": r["visningsstatus"],
               "kilde": b.get("oppdagelsesKilde"), "eier": nokkel, "lovkilde": lk["id"] if lk else None,
               "hjemmel": relativ(b.get("lovreferanseEid"), lk and lk.get("eli")), "tagger": r["antallTagger"],
               "rettskilder": r["antallRettskilder"], "regel": regel}
        kort.append({k: v for k, v in rad.items() if v is not None})
        e["begreper"].append({
            "id": b["id"], "term": b["term"], "definisjon": b.get("definisjon"), "kategori": b.get("begrepskategori"),
            "begrepstype": b.get("begrepstype"), "omradetype": b.get("omradetype"), "status": r["visningsstatus"],
            "statusIRegisteret": b.get("status"), "godkjenning": b.get("godkjenning"), "kunnskapsstatus": b.get("kunnskapsstatus"),
            "oppdagelsesKilde": b.get("oppdagelsesKilde"), "hjemmel": b.get("lovreferanseEid"), "lovkilde": lk,
            "antallTagger": r["antallTagger"], "regel": regel,
            "taggetI": [{"rettskilde": t["rettskilde"]["id"], "antall": t["antall"], "antallLedd": len(t["noder"]),
                         "noder": [[relativ(n["eid"], t["rettskilde"].get("eli")), n["antall"]] for n in t["noder"][:MAKS_LEDD]]}
                        for t in tagget.get(b["id"], [])],
        })

    kilde = (f"GET /api/begreper/register og /api/begreper/register/tagget-i mot {a.kilde} — eksportert {naa} med "
             "nettside/tools/eksporter-begrepsregister.py (bare lesing)")
    per_status = {}
    for r in med:
        per_status[r["visningsstatus"]] = per_status.get(r["visningsstatus"], 0) + 1

    eierliste = sorted(eiere.values(), key=lambda e: (e["id"] == "ingen", e["navn"].lower()))
    oversikt = {
        "_kilde": kilde,
        "_merk": "Aktørenes navneformer (begrepskategori «virksomhet») er ikke med: de hører til aktørsidene. Avviste begreper er ikke med. "
                 "«maskinelt_foreslatt» er laget av en maskin og ikke vurdert av et menneske; presisjonen er målt av en KI-jurist på et utvalg.",
        "generert": naa,
        "antall": len(med),
        "antallTotaltIRegisteret": len(med),
        "antallTagger": sum(r["antallTagger"] for r in med),
        "perStatus": per_status,
        "terskel": {"presisjon": TERSKEL_PRESISJON, "nedreGrense": TERSKEL_NEDRE},
        "underTerskel": list(under.values()),
        "presisjon": regler,
        "eiere": [{k: v for k, v in e.items() if k not in ("begreper", "rettskilder")} for e in eierliste],
        "lovkilder": lovkilder,
        "eksempelsider": eksempler,
        "klassesider": klassesider,
        "begreper": sorted(kort, key=lambda r: (r["term"].lower(), r["id"])),
    }

    storrelser = {"begreper/oversikt.json": skriv(os.path.join("begreper", "oversikt.json"), oversikt)}
    gamle = set(os.listdir(os.path.join(DATA, "begreper", "eier"))) if os.path.isdir(os.path.join(DATA, "begreper", "eier")) else set()
    for e in eierliste:
        fil = f"{e['id']}.json"
        gamle.discard(fil)
        storrelser[f"begreper/eier/{fil}"] = skriv(os.path.join("begreper", "eier", fil), {
            "_kilde": kilde, "generert": naa, "eier": {k: e[k] for k in ("id", "navn", "organisasjonsnummer")},
            "antall": e["antall"], "rettskilder": e.get("rettskilder", {}),
            "begreper": sorted(e["begreper"], key=lambda b: (b["term"].lower(), b["id"]))})
    for fil in gamle:  # en eier som ikke har begreper lenger
        os.remove(os.path.join(DATA, "begreper", "eier", fil))

    print(f"{len(med)} begreper på nettsiden ({per_status}), {sum(u['antall'] for u in under.values())} under terskelen, "
          f"{len(eierliste)} eiere, {oversikt['antallTagger']} tagger.")
    for u in under.values():
        print(f"  under terskelen: {u['regel']}: {u['antall']} ({u['grunn']})")
    print(f"Største fil: {max(storrelser.items(), key=lambda x: x[1])}; til sammen {sum(storrelser.values()) / 1e6:.1f} MB.")


if __name__ == "__main__":
    sys.exit(main())

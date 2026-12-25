"""Eksporterer de felles mastertjenestene for fylkeskommunene og statsforvalterne (docs/42) til nettsiden.

  python nettside/tools/eksporter-gruppetjenester.py

[Ny, byggesaken 2026-12-25, docs/42] Samme mønster som eksporter-kommunetjenester.py (docs/41). Leser bare filer i repoet, ingen database
og ingen API:
- data/fasit/tjenester/<nivå>-mastere.json (masterne, kompetansene, tilleggstypene, klagene, de sentraliserte oppgavene, uklarhetene,
  målingen og tellerne);
- data/fasit/tjenester/fsm-mastere/skjema-<nivå>.json (skjemaene i kilden med eier og klynge), tildelt med samme regler som importen
  (data/fasit/tjenester/kommune-mastere/tildeling.py);
- data/fasit/skjema/rapport/<kilde>.json (bare navn og organisasjonsnummer for eierne).
[ENDRET, prosjekteierens avgjørelse 2026-12-25] Enhetene er gruppens medlemmer fra fasitfila (`gruppe_medlemmer`: forvaltningsnivået og de ekstra
medlemmene, Oslo kommune blant fylkeskommunene), også de uten skjema, og de andre eierne i kilden.

Skriver nettside/data/gruppetjenester/<nivå>/ for nivå = fylkeskommune og statsforvalter:
- oversikt.json: masterne og kompetansene (formål, resultat, hjemmel, variasjonsnivå, måling, dekning, sentralisert til), tilleggstypene,
  klagene (statsforvalteren som klageinstans, avgjørelse 1), kandidatene som er tatt ut, uklarhetene, tellerne, de ytre listene og enhetene;
- enheter/<orgnr>.json: enhetens skjema per master, tilleggstype og klage, og skjemaene som er publisert av et embete en sentralisert oppgave
  ikke er lagt til (avgjørelse 6: de gir ingen instans).

Ingen personnavn (samme sperre som de andre eksportene). Bare standardbiblioteket.
"""
import collections
import json
import re
import sys
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
TJ = ROT / "data" / "fasit" / "tjenester"
UT = ROT / "nettside" / "data" / "gruppetjenester"
LISENS = "NLOD 2.0 (https://data.norge.no/nlod/no/2.0)"
SPERRET = re.compile(r"johann|olafsson|finnur", re.IGNORECASE)

sys.dont_write_bytecode = True
sys.path.insert(0, str(TJ / "kommune-mastere"))
from tildeling import bygg_indeks, tildel  # noqa: E402

MALING = json.loads((TJ / "fsm-mastere" / "maling.json").read_text(encoding="utf-8"))
GRUPPER = {
    "fylkeskommune": {"tittel": "Fylkeskommunene", "rapport": "fylkeskommune_dialogtjeneste", "gruppetegn": "FYLKESKOMMUNE"},
    "statsforvalter": {"tittel": "Statsforvalterne", "rapport": "statsforvalter_tjeneste", "gruppetegn": "STATSFORVALT"},
}

# De ytre listene, fra forarbeidet (fsm-mastere/forarbeid/ytre-raa.md og fsm-notat.md). «forhold» fylles ut med tall fra fasiten der det
# står {…}.
YTRE = {
    "fylkeskommune": [
        {"kilde": "Fylkeskommunenes egne nettsider («Våre tjenester»)", "tall": "9–15 temakategorier per fylkeskommune",
         "teller": "Temaer og informasjonssider. Ingen fylkeskommune har en A–Å-liste over tjenester; tilskuddsoversikten er den mest tellbare "
                   "lista (Vestland: 62 tilskudd).",
         "forhold": "Tilskuddene er gruppert i {tillegg} typer tilleggstjenester. Tannhelse og kollektivtransport ligger ofte hos egne selskaper "
                    "og på egne domener, så skjemakilden dekker dem dårlig."},
        {"kilde": "KOSTRA-funksjoner for fylkeskommunene (KDD, kapittel 8, endret 18.11.2026)", "tall": "ca. 45 tjenestefunksjoner (400–790)",
         "teller": "Regnskapsfunksjoner, felles og obligatoriske for alle fylkeskommunene",
         "forhold": "{kostra} av masterne har en KOSTRA-funksjon. Bare et grovt økonomisk fasett, men egnet som dekningskontroll per område."},
        {"kilde": "Felles tjenestekatalog for fylkeskommunene", "tall": "finnes ikke",
         "teller": "Felles løsninger finnes (Vigo for inntak og fagopplæring, FINT, Novari), men ingen felles liste over tjenester",
         "forhold": "Masterne her er et første forslag til en slik liste."},
    ],
    "statsforvalter": [
        {"kilde": "statsforvalteren.no, «Skjema og tjenester» per embete", "tall": "79–100 per embete, ca. 76 felles",
         "teller": "Kort med lenke: Altinn-skjema, portaler, pdf og Word, også rapportering og interne skjema",
         "forhold": "De fleste lenkene er felles for alle embetene. Variasjonen er mest at noen embeter har lagt inn egne skjema for forurensning "
                    "og vassdrag. Skjemaene er tildelt {master} mastere og kompetanser og {klager} klager."},
        {"kilde": "Hovedinstruks for statsforvalteren 2024, kapittel 5 (faste oppgaver)", "tall": "234 nummererte oppgaver",
         "teller": "Alle faste oppgaver: iverksetting, samordning, rettssikkerhet, informasjon og veiledning, også oppgaver uten vedtak mot "
                   "innbyggere",
         "forhold": "Finere og bredere enn tjenester. Hovedinstruksen er kilden til hvilke oppgaver som er lagt til ett embete for hele landet "
                    "({sentraliserte} sentraliserte mastere her). Den er ikke i korpuset, så den kilden er markert «utenfor korpus»."},
        {"kilde": "Stortinget, Dokument 15 (2025–2026) nr. 856, vedlegg", "tall": "286 oppgaver (2021) til 190 (2025)",
         "teller": "Antall oppgaver i hovedinstruksen", "forhold": "Ikke hentet direkte, bare via et søkeresultat. Viser at lista endrer seg."},
    ],
}

KLAGE_GRUNN = re.compile(r"^Klage: handling under førsteinstansens master \(([^)]+)\)")
SMAAORD = {"I": "i", "Og": "og", "Fylkeskommune": "fylkeskommune"}



def kildenavn(kilde):
    """forskrift-2019-08-30-1096 -> «forskrift 2019 nr. 1096», rundskriv-T-3-12 -> «rundskriv T-3/12»."""
    if m := re.match(r"^(lov|forskrift)-(\d{4})-\d{2}-\d{2}-(\d+)$", kilde):
        return f"{m[1]} {m[2]} nr. {m[3]}"
    if m := re.match(r"^rundskriv-([A-ZÆØÅ])-(\d+)-(\d+)$", kilde):
        return f"rundskriv {m[1]}-{m[2]}/{m[3]}"
    return kilde


def nodenavn(eid):
    """kap-IX/ledd-1 -> «kap. IX ledd 1», ledd-1/punkt-2 -> «ledd 1 punkt 2», kap2/pkt2.2 -> «pkt. 2.2», kap4 -> «pkt. 4»."""
    deler = eid.split("/")
    if m := re.match(r"^kap(\d+)$", deler[0]):  # statlige dokumenter (HandbokTekstParser): punktnummeret står i den siste delen
        siste = deler[-1]
        return "pkt. " + (siste[3:] if siste.startswith("pkt") else m[1])
    ord_ = {"kap": "kap.", "ledd": "ledd", "punkt": "punkt"}
    return " ".join(f"{ord_.get(d.split('-', 1)[0], d.split('-', 1)[0])} {d.split('-', 1)[1]}" if "-" in d else d for d in deler)

def pent_navn(navn):
    return " ".join(SMAAORD.get(o, o) for o in navn.title().split())


def sjekk(tekst):
    if SPERRET.search(tekst):
        raise SystemExit("Personnavn i eksporten. Stopper.")


def eksporter(niva):
    g = GRUPPER[niva]
    fasit = json.loads((TJ / f"{niva}-mastere.json").read_text(encoding="utf-8"))
    skjema = json.loads((TJ / "fsm-mastere" / f"skjema-{niva}.json").read_text(encoding="utf-8"))["skjema"]
    rapport = json.loads((ROT / "data" / "fasit" / "skjema" / "rapport" / f"{g['rapport']}.json").read_text(encoding="utf-8"))
    aktorer = {}
    for r in rapport["Resultater"]:
        for a in r.get("Aktorer") or []:
            if a.get("Id"):
                aktorer[a["Id"]] = {"navn": pent_navn(a["Navn"]), "orgnr": a.get("Orgnr"), "i_gruppen": g["gruppetegn"] in (a["Navn"] or "").upper()}
    # [Ny, prosjekteierens avgjørelse 2026-12-25] Gruppens medlemmer fra fasitfila (forvaltningsnivået og de ekstra medlemmene, avgjørelse 8):
    # Oslo kommune er med blant fylkeskommunene. En eier i kilden er i gruppen når organisasjonsnummeret er et medlem.
    medlemmer = {m["organisasjonsnummer"]: m for m in fasit.get("gruppe_medlemmer", {}).get("medlemmer", [])}
    ekstra = {e["organisasjonsnummer"]: e for e in fasit.get("gruppe_medlemmer", {}).get("ekstra", [])}
    if medlemmer:
        for a in aktorer.values():
            a["i_gruppen"] = a["orgnr"] in medlemmer
    indeks = bygg_indeks(fasit)
    mastere = {m["id"]: m for m in fasit["mastere"]}
    tillegg = {t["id"]: t for t in fasit["tilleggstyper"]}
    klager = {k["id"]: k for k in fasit.get("klager", [])}
    embeter_for = {mid: {e["orgnr"] for e in m["sentralisert"]["embeter"]} for mid, m in mastere.items() if m.get("sentralisert")}

    per_enhet = collections.defaultdict(lambda: collections.defaultdict(list))
    utenfor_oppgaven = collections.defaultdict(lambda: collections.defaultdict(list))
    enheter_per_mal = collections.defaultdict(set)
    ikke_tildelt = 0
    for s in skjema:
        a = aktorer.get(s["aktor_id"])
        if not a or not a["orgnr"]:
            continue
        mal, _, grunn = tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])
        if not mal:
            # En klage er en handling under førsteinstansens master (avgjørelse 1); tildelingen gir ingen master, men grunnen sier hvilken klage.
            k = KLAGE_GRUNN.search(grunn or "")
            if k and k.group(1) in klager:
                mal = [k.group(1)]
            else:
                ikke_tildelt += 1
        for m in mal:
            rad = {"navn": s["navn"], "url": s["url"]}
            if m in embeter_for and a["orgnr"] not in embeter_for[m]:
                utenfor_oppgaven[a["orgnr"]][m].append(rad)  # Avgjørelse 6: publisert, men oppgaven er lagt til et annet embete.
                continue
            per_enhet[a["orgnr"]][m].append(rad)
            enheter_per_mal[m].add(a["orgnr"])

    def lenker(hjemler):
        ut = []
        for h in hjemler:
            eli = fasit["kilder"].get(h["kilde"])
            if not eli:
                continue
            if h["eid"].startswith("§"):
                par = h["eid"].split("/")[0]
                ut.append({"etikett": par.replace("§", "§ "), "eli": eli + "/" + par})
            else:
                # [Ny, korpushull-runden 2026-12-25, docs/42 §9] Node uten paragraf (delegeringsvedtak med kapittel og ledd) eller i et
                # dokument utenfor Lovdata (rundskriv T-3/12): lenke til hele dokumentet, etikett med kilden og nodens plass.
                ut.append({"etikett": kildenavn(h["kilde"]) + " " + nodenavn(h["eid"]), "eli": eli})
        return ut

    def dekning(mid):
        return {"enheter_med_skjema": len(enheter_per_mal[mid]), "skjema": sum(len(per_enhet[o][mid]) for o in enheter_per_mal[mid])}

    def master(m):
        lv = m["lokal_variasjon"]
        return {
            "id": m["id"], "tittel": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"], "lovpalagt": m["lovpalagt"],
            "malgruppe_teller": m.get("teller"), "myndighetskilde": m["myndighetskilde"], "formal": m["formal"], "resultat": m["resultat"],
            "malgruppe": m["malgruppe"], "hjemmel": m["hjemmel_tekst"], "hjemler": lenker(m["hjemler"]), "hjemmel_usikker": m.get("hjemmel_usikker"),
            "niva": lv["niva"], "hjemmel_lokal_forskrift": lv["hjemmel_lokal_forskrift"], "lokalt_skjonn": lv["lokalt_skjonn"],
            "styres_av_lokal_plan": lv["styres_av_lokal_plan"], "lokal_pris": m["lokal_pris"], "betinget": m["betinget"], "vakter": m["vakter"],
            "sentralisert": m.get("sentralisert"), "maling": m["maling"], "ytre_lister": m["ytre_lister"], "merknader": m["merknader"],
            "uklarhet": m.get("uklarhet_rettingsrunden"), **dekning(m["id"]),
        }

    def klage(k):
        deler = []
        for d in k.get("deler", []):
            deler.append({"til": (d.get("kant") or {}).get("til"), "hjemmel": (d.get("kant") or {}).get("hjemmel"), "grunn": d.get("grunn"),
                          "forsteinstans": [{"fasit": f["fasit"], "id": f["id"], "tittel": f.get("tittel")} for f in d.get("forsteinstans", [])]})
        return {"id": k["id"], "tittel": k["tittel"], "formal": k.get("formal"), "resultat": k.get("resultat"), "hjemmel": k.get("hjemmel_tekst"),
                "hjemmel_usikker": k.get("hjemmel_usikker"), "ekstern": k.get("ekstern"), "unntak": k.get("unntak"), "deler": deler, **dekning(k["id"])}

    ut = UT / niva
    (ut / "enheter").mkdir(parents=True, exist_ok=True)
    for f in (ut / "enheter").glob("*.json"):
        f.unlink()
    enheter = {}
    for a in aktorer.values():
        if a["orgnr"]:
            enheter.setdefault(a["orgnr"], dict(a))
    for m in mastere.values():  # Embeter en sentralisert oppgave er lagt til, også uten skjema i kilden.
        for e in (m.get("sentralisert") or {}).get("embeter", []):
            enheter.setdefault(e["orgnr"], {"navn": e["navn"], "orgnr": e["orgnr"], "i_gruppen": True})
    for orgnr, m in medlemmer.items():  # [Ny, 2026-12-25] Alle medlemmene, også de uten skjema i kilden (Akershus, Rogaland, Vestland og Oslo).
        enheter.setdefault(orgnr, {"navn": pent_navn(m["navn"]), "orgnr": orgnr, "i_gruppen": True})
    for orgnr, e in ekstra.items():
        if orgnr in enheter:
            enheter[orgnr]["navn"] = e["navn"]
            enheter[orgnr]["ekstra_medlem"] = {"grunn": e["grunn"], "hjemmel": e.get("hjemmel_tekst"), "eli": e.get("hjemmel")}
    liste = []
    for orgnr, e in sorted(enheter.items(), key=lambda x: x[1]["navn"]):
        sk, utenfor = per_enhet.get(orgnr, {}), utenfor_oppgaven.get(orgnr, {})
        sentral = sorted(mid for mid, emb in embeter_for.items() if orgnr in emb)
        har = bool(sk or utenfor or sentral)
        if har:
            data = {"orgnr": orgnr, "navn": e["navn"], "i_gruppen": e["i_gruppen"], **({"ekstra_medlem": e["ekstra_medlem"]} if e.get("ekstra_medlem") else {}),
                    "skjema": dict(sorted(sk.items())),
                    "sentraliserte_oppgaver": sentral, "publisert_uten_oppgaven": dict(sorted(utenfor.items()))}
            tekst = json.dumps(data, ensure_ascii=False, separators=(",", ":"))
            sjekk(tekst)
            (ut / "enheter" / f"{orgnr}.json").write_text(tekst + "\n", encoding="utf-8")
        liste.append({"orgnr": orgnr, "navn": e["navn"], "i_gruppen": e["i_gruppen"], **({"ekstra_medlem": e["ekstra_medlem"]} if e.get("ekstra_medlem") else {}),
                      "mastere_med_skjema": len(sk),
                      "skjema": sum(len(v) for v in sk.values()), "sentraliserte_oppgaver": len(sentral),
                      "publisert_uten_oppgaven": sum(len(v) for v in utenfor.values()), "fil": f"enheter/{orgnr}.json" if har else None})

    t = fasit["teller"]
    fyll = {"tillegg": len(tillegg), "kostra": sum(1 for m in fasit["mastere"] if any(y.startswith("KOSTRA") for y in m["ytre_lister"])),
            "master": sum(1 for m in mastere if enheter_per_mal[m]), "klager": sum(1 for k in klager if enheter_per_mal[k]),
            "sentraliserte": t.get("sentraliserte", 0)}
    oversikt = {
        "lisens": LISENS, "generert_fra": f"data/fasit/tjenester/{niva}-mastere.json", "gruppe": niva, "tittel": g["tittel"],
        "beskrivelse": fasit["beskrivelse"], "kornethetsregel": fasit["kornethetsregel"], "maling": fasit["maling"]["mal"],
        "presisjonsregel": fasit.get("presisjon"),
        "skjemakobling_per_gruppe": MALING.get("skjemakobling_per_gruppe", {}).get(niva),
        "medlemsregel": fasit.get("gruppe_medlemmer", {}).get("regel"),
        "teller": {**t, "skjema_ikke_tildelt_i_eksporten": ikke_tildelt, "medlemmer": sum(1 for x in liste if x["i_gruppen"]),
                                                             "skjema_publisert_uten_oppgaven": sum(len(v) for e in utenfor_oppgaven.values() for v in e.values())},
        "mastere": [master(m) for m in fasit["mastere"]],
        "tilleggstyper": [{"id": x["id"], "tittel": x["tittel"], "merke": x.get("merke", "ikke lovpålagt"), "merknader": x.get("merknader", []), **dekning(x["id"])}
                          for x in fasit["tilleggstyper"]],
        "klager": [klage(k) for k in fasit.get("klager", [])],
        "ikke_mastere": [{"id": x.get("id"), "tittel": x.get("tittel"), "kategori": x.get("pliktart"), "under": x.get("under"), "grunn": x.get("grunn")}
                         for x in fasit["ikke_mastere"]],
        # [Ny, oppfølgingen av #607 2026-12-25] Mastere flyttet til en annen aktør.
        "flyttede": [{"id": x["id"], "tittel": x["tittel"], "til": x["til"]["navn"], "fasit": x["til"]["fasit"], "grunn": x["grunn"], "skjema": x["skjema"]}
                     for x in fasit.get("flyttede", [])],
        "uklarheter": fasit["uklarheter"],
        "ytre_lister": [{**y, "forhold": y["forhold"].format(**fyll)} for y in YTRE[niva]],
        "enheter": liste,
    }
    tekst = json.dumps(oversikt, ensure_ascii=False, separators=(",", ":"))
    sjekk(tekst)
    (ut / "oversikt.json").write_text(tekst + "\n", encoding="utf-8")
    print(f"{niva}: {len(oversikt['mastere'])} mastere, {len(oversikt['tilleggstyper'])} tilleggstyper, {len(oversikt['klager'])} klager, "
          f"{len(liste)} enheter, {sum(1 for x in liste if x['fil'])} enhetsfiler")


def main():
    for niva in GRUPPER:
        eksporter(niva)


if __name__ == "__main__":
    main()

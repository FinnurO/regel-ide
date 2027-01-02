"""Eksporterer kommunenes tjenester (felles mastere for gruppen «kommunene», docs/41) til nettsiden.

  python nettside/tools/eksporter-kommunetjenester.py

Leser bare filer i repoet, ingen database og ingen API:
- data/fasit/tjenester/kommune-mastere.json (masterne, tilleggstypene, uklarhetene, målingen og tallene);
- data/fasit/skjema/forarbeid/kommune_tjeneste/eiere.json (kommunenes skjema), tildelt med samme regler som importen
  (data/fasit/tjenester/kommune-mastere/tildeling.py);
- data/fasit/tjenester/kommune-mastere/avvik/lokale-regler-oversikt.json (lokale regler fra kommunenes og de interkommunale selskapenes egne
  nettsider, bare metadata: tittel, dato, kildetype, hjemmel med status, tjenesteområde, kilde-URL, IKS og om regelen er målt sikker;
  tekstene publiseres aldri). [ENDRET, runde 2 2026-12-25] Runde 2 med IKS og målingen i presisjon/maling-lokale-r2.json.
  [ENDRET, prosjekteierens avgjørelse 2026-12-25] Postene fra interkommunale selskaper er ikke lokale regler på kommunesiden; selskapene står som
  kilde (`iks_kilder`: navn, organisasjonsnummer, lenke og antall dokumenter), uten kobling til en tjeneste.

Skriver nettside/data/kommunetjenester/:
- oversikt.json: masterne og tilleggstypene med formål, resultat, hjemmel, variasjonsnivå, måling og dekning; uklarhetene; tellerne og
  sammenligningen med de ytre listene («ca. 200»); kommunene (antall skjema, mastere og mulige lokale regler, fil);
- kommuner/<kommunenummer>.json: kommunens skjema per master og tilleggstype og de mulige lokale reglene.

Ingen personnavn (samme sperre som de andre eksportene). Bare standardbiblioteket.
"""
import collections
import json
import re
import sys
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
MAPPE = ROT / "data" / "fasit" / "tjenester" / "kommune-mastere"
FASIT = MAPPE.parent / "kommune-mastere.json"
EIERE = ROT / "data" / "fasit" / "skjema" / "forarbeid" / "kommune_tjeneste" / "eiere.json"
LOKALE = MAPPE / "avvik" / "lokale-regler-oversikt.json"
UT = ROT / "nettside" / "data" / "kommunetjenester"
LISENS = "NLOD 2.0 (https://data.norge.no/nlod/no/2.0)"
SPERRET = re.compile(r"johann|olafsson|finnur", re.IGNORECASE)

sys.dont_write_bytecode = True
sys.path.insert(0, str(MAPPE))
from tildeling import bygg_indeks, tildel  # noqa: E402

# De ytre listene, fra forarbeidet (kommune-mastere/forarbeid/ytre-lister.md). Hva hver liste teller, og hvorfor tallet ikke er vårt.
YTRE = [
    {"kilde": "KF Tjenestebeskrivelser (tidligere Nasjonal tjenestekatalog), Stords uttrekk", "tall": "197 (over 220 i katalogen)",
     "teller": "Innbyggerrettede beskrivelser, også statlige ordninger, frivillige tilbud og rene informasjonssider",
     "forhold": "157 av 197 navn er koblet til en kandidat. Uten de statlige, frivillige og rene informasjonssidene er det ca. 155 kommunale, "
                "lovregulerte beskrivelser. Dette er nok kilden til «ca. 200»."},
    {"kilde": "NOU 2023: 9 Generalistkommunesystemet, vedlegg 3", "tall": "minst 450 i lov og 550 i forskrift",
     "teller": "Plikter i lov og forskrift, også interne plikter uten innbyggertjeneste", "forhold": "Finere enn tjenester. Alle 15 områdene har minst én master."},
    {"kilde": "Suomi.fi PTV (Finland), grunnbeskrivelser", "tall": "284 kommunale eller regionale",
     "teller": "Nasjonale tjenestebeskrivelser med lovkobling, som kommunene knytter lokale beskrivelser til",
     "forhold": "Samme modell som «master med lokale avvik». Helse og sosial ligger hos velferdsområdene, så innholdet avviker."},
    {"kilde": "IPLOS/KPR-tjenestetyper (SSB)", "tall": "27 koder", "teller": "Vedtakstyper i helse og omsorg",
     "forhold": "12 helse- og omsorgsmastere har en kode. Noen koder er slått sammen per vedtakstype."},
    {"kilde": "KOSTRA-funksjoner (SSB)", "tall": "65", "teller": "Regnskapsfunksjoner", "forhold": "Bare et grovt økonomisk fasett."},
    {"kilde": "Felles datakatalog (CPSV-AP-NO)", "tall": "135 kommunale av 1 613", "teller": "Publiserte tjenester, nesten alle fra to kommuner",
     "forhold": "Viser hullet: det finnes ingen felles, publisert liste."},
]

# Uklarheter fra biblioteket over lokale regler (koordinatorens bindende rammer 2026-12-24, punkt 5). [ENDRET, runde 2 2026-12-25]
LOKALE_UKLARHETER = [
    {"tema": "Lokale regler: kommuner uten treff", "tekst": "355 av 357 kommuner har regler fra egne nettsider. Bærum har bare regler fra "
     "interkommunale selskaper, fordi nettstedet stopper automatiske besøk (botvern), og det er ikke forsøkt omgått. Guovdageaidnu har også bare "
     "regler fra selskaper. Mangler en lokal regel her, betyr det ikke at kommunen ikke har den.", "kilde": "biblioteket over lokale regler"},
    # [ENDRET, prosjekteierens avgjørelse 2026-12-25] IKS-postene vises bare som kilde.
    {"tema": "Lokale regler: interkommunale selskaper", "tekst": "Biblioteket har dokumenter fra 63 interkommunale selskaper (renovasjon, brann, havn, "
     "vann og avløp). Målingen viste at mange er nyheter, informasjonssider eller kommersielle prislister (0,38 riktige), så de er ikke koblet til en "
     "tjeneste. Selskapet står som kilde hos eierkommunene, med navn, organisasjonsnummer, lenke og antall dokumenter. Selskaper organisert som "
     "aksjeselskap er ikke med, fordi eierne ikke står åpent i Enhetsregisteret.", "kilde": "biblioteket over lokale regler"},
    {"tema": "Lokale regler: hjemmel", "tekst": "Hjemmelen er lest fra dokumentet for 977 regler. Den holdt ikke terskelen (0,85), og en hjemmel lest "
     "fra et definisjonsavsnitt, en tabellinje eller en intern henvisning er utelatt. Hjemmel utledet fra tittelen er ikke sikker.", "kilde": "biblioteket over lokale regler"},
    {"tema": "Lokale regler: gyldighet", "tekst": "Skriptet ser ikke om en regel er opphevet eller endret. Kommunene viser ofte også eldre regulativ. "
     "Utkast med plassholdere og versjoner som bare gjaldt til et tidligere år, er tatt ut. Datoen er vedtaks- eller id-dato, ikke ikrafttredelse.",
     "kilde": "biblioteket over lokale regler"},
]


def maling_kort(m):
    """Målingen av de lokale reglene uten begrunnelsene (bare tallene per kriterium)."""
    if not m:
        return None
    felt = ("fro", "populasjon", "n", "beskrivelse", "a_reell", "b_kobling", "a_og_b", "c_hjemmel", "c_hjemmel_lest", "sikker", "uavhengig", "gjelder")
    return {"dato": m.get("dato"), "terskel": m.get("terskel"), "metode": m.get("metode"),
            "kriterier": {k: {f: v.get(f) for f in felt if f in v} for k, v in (m.get("kriterier") or {}).items()}}


def sjekk(tekst):
    if SPERRET.search(tekst):
        raise SystemExit("Personnavn i eksporten. Stopper.")


def main():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    eiere = json.loads(EIERE.read_text(encoding="utf-8"))
    lokale = json.loads(LOKALE.read_text(encoding="utf-8")) if LOKALE.exists() else {"poster": [], "teller": {}, "per_master": {}}
    indeks = bygg_indeks(fasit)

    # Kommunene: SSB-navnene fra biblioteket og navnene og orgnr fra forarbeidet, med kommunenummeret som nøkkel.
    kommuner = {}
    for a in eiere["aktorer"].values():
        if a.get("forvaltningsniva") == "kommune" and a.get("kommunenummer"):
            kommuner[a["kommunenummer"]] = {"kommunenummer": a["kommunenummer"], "navn": a["navn"].title().replace(" Kommune", " kommune"),
                                            "orgnr": a.get("organisasjonsnummer")}
    for p in lokale["poster"]:
        kommuner.setdefault(p["kommunenummer"], {"kommunenummer": p["kommunenummer"], "navn": p["kommune"], "orgnr": None})
    aktor_knr = {aid: a.get("kommunenummer") for aid, a in eiere["aktorer"].items()}

    per_kommune = collections.defaultdict(lambda: collections.defaultdict(list))
    kommuner_per_mal = collections.defaultdict(set)
    for s in eiere["skjema"]:
        knr = aktor_knr.get(s["aktor_id"])
        if not knr:
            continue
        mal, _, _ = tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])
        for m in mal:
            per_kommune[knr][m].append({"navn": s["navn"], "url": s["url"]})
            kommuner_per_mal[m].add(knr)

    regler_per_kommune = collections.defaultdict(list)
    kommuner_med_regel = collections.defaultdict(set)
    # [Ny, prosjekteierens avgjørelse 2026-12-25] De interkommunale selskapene som kilde per eierkommune: navn, organisasjonsnummer, lenke og antall
    # dokumenter, uten kobling til en tjeneste. Postene deres er ikke lokale regler på kommunesiden.
    iks_per_kommune = collections.defaultdict(list)
    for k in lokale.get("iks_kilder", []):
        for knr, n in k["eierkommuner"].items():
            iks_per_kommune[knr].append({"navn": k["navn"], "organisasjonsnummer": k["organisasjonsnummer"], "lenke": k["lenke"], "omrade": k.get("omrade"),
                                         "dokumenter": n, "dokumenter_i_alt": k["dokumenter"]})
    for p in lokale["poster"]:
        if p.get("kilde_eier") == "iks":
            continue
        # [Ny, lokale regler runde 3 2026-12-25] En tittel med navn på en privatperson publiseres ikke (publiseres = false i oversikten).
        if p.get("publiseres") is False:
            continue
        # Bare metadata. En hjemmel lest fra feil del av dokumentet (lest_usikker) publiseres ikke.
        regler_per_kommune[p["kommunenummer"]].append({
            **{k: p.get(k) for k in ("tittel", "kildetype", "tjenesteomrade", "dato", "kilde_url", "mastere", "typer")},
            "hjemmel": p.get("hjemmel") if p.get("hjemmel_status") != "lest_usikker" else None,
            "hjemmel_status": p.get("hjemmel_status") if p.get("hjemmel_status") != "lest_usikker" else None,
            "sikker": bool(p.get("sikker"))})
        for m in p["mastere"]:
            kommuner_med_regel[m].add(p["kommunenummer"])

    def lenker(hjemler):
        """Hjemlene som ELI med paragraf (siden lager lenken til paragrafen med S.lovdataLenke). Uten kjent kilde: ingen lenke."""
        ut = []
        for h in hjemler:
            eli = fasit["kilder"].get(h["kilde"])
            if eli:
                par = h["eid"].split("/")[0]
                ut.append({"etikett": par.replace("§", "§ "), "eli": eli + "/" + par})
        return ut

    def master(m):
        lv = m["lokal_variasjon"]
        return {
            "id": m["id"], "tittel": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"], "lovpalagt": m["lovpalagt"],
            "myndighetskilde": m["myndighetskilde"], "formal": m["formal"], "resultat": m["resultat"], "malgruppe": m["malgruppe"],
            "hjemmel": m["hjemmel_tekst"], "hjemler": lenker(m["hjemler"]), "niva": lv["niva"], "hjemmel_lokal_forskrift": lv["hjemmel_lokal_forskrift"],
            "lokalt_skjonn": lv["lokalt_skjonn"], "styres_av_lokal_plan": lv["styres_av_lokal_plan"], "lokal_pris": m["lokal_pris"],
            "betinget": m["betinget"], "vakter": m["vakter"], "maling": m["maling"], "ytre_lister": m["ytre_lister"], "merknader": m["merknader"],
            "rettet": m["rettet_i_juristrunden"] or m["rettet_etter_maling"] or m.get("rettet_i_hjemmelsrunden", False)
            or m.get("rettet_i_nivarunden", False) or m.get("rettet_i_nivarunde2", False),  # [ENDRET, nivårunde 2 2026-12-25]
            "hjemmel_usikker": m.get("hjemmel_usikker"),
            "kommuner_med_skjema": len(kommuner_per_mal[m["id"]]), "skjema": sum(len(per_kommune[k][m["id"]]) for k in kommuner_per_mal[m["id"]]),
            "kommuner_med_lokal_regel": len(kommuner_med_regel[m["id"]]),
        }

    def tillegg(t):
        return {"id": t["id"], "tittel": t["tittel"], "merke": t.get("merke", "ikke lovpålagt"), "merknader": t.get("merknader", []),
                "kommuner_med_skjema": len(kommuner_per_mal[t["id"]]), "skjema": sum(len(per_kommune[k][t["id"]]) for k in kommuner_per_mal[t["id"]])}

    UT.mkdir(parents=True, exist_ok=True)
    (UT / "kommuner").mkdir(exist_ok=True)
    for f in (UT / "kommuner").glob("*.json"):
        f.unlink()
    liste = []
    for knr in sorted(kommuner):
        k = kommuner[knr]
        skjema = per_kommune.get(knr, {})
        regler = regler_per_kommune.get(knr, [])
        iks = iks_per_kommune.get(knr, [])
        if skjema or regler or iks:
            data = {"kommunenummer": knr, "navn": k["navn"], "orgnr": k["orgnr"], "skjema": {m: v for m, v in sorted(skjema.items())}, "lokale_regler": regler,
                    "iks_kilder": iks}
            tekst = json.dumps(data, ensure_ascii=False, separators=(",", ":"))
            sjekk(tekst)
            (UT / "kommuner" / f"{knr}.json").write_text(tekst + "\n", encoding="utf-8")
        liste.append({**k, "mastere_med_skjema": len(skjema), "skjema": sum(len(v) for v in skjema.values()), "lokale_regler": len(regler),
                      "lokale_regler_koblet": sum(1 for r in regler if r["mastere"]), "lokale_regler_sikre": sum(1 for r in regler if r["sikker"]),
                      "iks_kilder": len(iks), "fil": f"kommuner/{knr}.json" if (skjema or regler or iks) else None})

    t = fasit["teller"]
    oversikt = {
        "lisens": LISENS, "generert_fra": "data/fasit/tjenester/kommune-mastere.json", "beskrivelse": fasit["beskrivelse"],
        "kornethetsregel": fasit["kornethetsregel"], "maling": fasit["maling"], "teller": t,
        "mastere": [master(m) for m in fasit["mastere"]],
        "tilleggstyper": [tillegg(x) for x in fasit["tilleggstyper"]],
        "ikke_mastere": [{"id": x.get("id"), "tittel": x.get("tittel"), "kategori": x.get("pliktart"), "under": x.get("under"), "grunn": x.get("grunn")}
                         for x in fasit["ikke_mastere"]],
        "uklarheter": fasit["uklarheter"] + LOKALE_UKLARHETER,
        "ytre_lister": YTRE,
        "lokale_regler": {"teller": lokale.get("teller", {}), "per_master": lokale.get("per_master", {}), "kontroll": lokale.get("kontroll"),
                          "maling": maling_kort(lokale.get("maling")), "kriterier": lokale.get("kriterier"), "runde": lokale.get("runde"),
                          # [Ny, lokale regler runde 3 2026-12-25] Målingen etter rettingen av koblingsreglene: de sikre og helheten.
                          "maling_r3": maling_kort(lokale.get("maling_r3")),
                          # [Ny, lokale regler runde 4 2027-01-01] Målingen etter kildekontrollen: verken de sikre eller helheten holder terskelen.
                          "maling_r4": maling_kort(lokale.get("maling_r4")),
                          # [Ny, lokale regler runde 5 2027-01-02] Målingen etter forsiktig kobling: de sikre holder, helheten ikke.
                          "maling_r5": maling_kort(lokale.get("maling_r5")),
                          "mulige_nivafeil": lokale.get("mulige_nivafeil", {}),
                          "poster": sum(1 for p in lokale["poster"] if p.get("kilde_eier") != "iks" and p.get("publiseres") is not False),
                          "iks_kilder": len(lokale.get("iks_kilder", [])), "iks_dokumenter": sum(k["dokumenter"] for k in lokale.get("iks_kilder", []))},
        "kommuner": liste,
    }
    tekst = json.dumps(oversikt, ensure_ascii=False, separators=(",", ":"))
    sjekk(tekst)
    (UT / "oversikt.json").write_text(tekst + "\n", encoding="utf-8")
    print(f"{len(oversikt['mastere'])} mastere, {len(oversikt['tilleggstyper'])} tilleggstyper, {len(liste)} kommuner, "
          f"{sum(1 for x in liste if x['fil'])} kommunefiler, {oversikt['lokale_regler']['poster']} lokale regler, "
          f"{oversikt['lokale_regler']['iks_kilder']} interkommunale selskaper som kilde ({oversikt['lokale_regler']['iks_dokumenter']} dokumenter)")


if __name__ == "__main__":
    main()

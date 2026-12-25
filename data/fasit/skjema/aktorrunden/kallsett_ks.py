"""KS – Kommunesektorens organisasjon som aktør (docs/40 §12, oppdraget 2026-12-25): kallsettet i fast rekkefølge.

Prosjekteierens avgjørelse 2026-12-25: KS blir aktør i katalogen og legges inn der en lov eller forskrift i korpuset nevner KS. Mønsteret er
aktørrunden (`kallsett.py`, docs/40 §11).

Uten --skriv er alt en tørrkjøring som bare viser kallene. Alt er idempotent, så settet kan kjøres på nytt:
- fra-brreg gir 409 når orgnr finnes; da slås aktøren opp på orgnr (id-en er ulik i hver base).
- POST /api/navnekandidater/manuell er GET-or-create på (rettskilde, node, offset), og kobl-til-virksomhet gjenbruker navneformen (samme term,
  uten skille på store og små bokstaver) og taggen. Grunnlaget skrives bare på en ny navneform; senere forekomster tagges bare.
- Aktørtype-utsagnet er get-or-update på (aktør, aktørtype) (AktoridentitetTjeneste.RegistrerAktortypeAsync).

**Kortformen «KS» er tvetydig.** I korpuset står den også for kommandittselskap (foretaksnavneloven § 2-2, Stortingets verv-reglement § 9) og for
KS-ordningen, statens kvalitetssikringsordning (byggeinstruksen og endringene i den). Taggingen av alle lag søker ikke former under tre tegn
(`Navneformsok.MinLengde`, `TaggingRegler.Monster`), så «KS» tagges bare der dette settet tagger den: én og én forekomst, lest av et menneske.
Målingen står i docs/40 §12.

KS er en forening (Enhetsregisteret: organisasjonsform FLI, sektor 2500 private organisasjoner), en interesse- og arbeidsgiverorganisasjon og ingen
myndighet. Aktørtypen er `rettssubjekt`, forvaltningsnivået står tomt, og settet lager ingen organisatoriske kanter mot staten.

Enhetsregisteret og SNL brukes bare til organisasjonsforholdene (orgnr, organisasjonsform, tidligere navn) og er aldri hjemmel (CLAUDE.md §24).
Hjemmelen for hver navneform og hver tagg er leddet i korpuset der formen står.

Bruk: python -I kallsett_ks.py --base http://localhost:5395 --bruker <bruker-id> [--skriv]
"""
import argparse
import json
import sys
import urllib.error
import urllib.request

ORGNR = "971032146"

# Rettskildene (samme id i den delte basen og i kopier av den).
YRKESSYKDOM = "aaaa2720-aab7-4524-bc11-c676199741a4"  # forskrift 2026-06-23-1356 (rådgivende yrkessykdomsutvalg)
HV_INSTRUKS = "ed0c4a03-6c87-471f-badc-a04a08069051"  # forskrift 2021-09-10-2796 (instruks for råd, utvalg og nemnder i Heimevernet)
HFL = "6c93ce7e-fe46-4809-8470-c9b5c260b0ad"  # helseforetaksloven
MATFORV = "3a996faa-acff-4207-8368-62f3181f8205"  # lov 2003-09-12-94 (formuesposisjoner i matforvaltningen)
LAKSEFISK_DELEG = "0674d1f1-7dec-4758-aace-a92473854f32"  # forskrift 1996-01-19-1480 (delegering etter lakse- og innlandsfiskloven)
PASIENTSKADE = "1757d624-4a51-49a8-a906-25a28e09c5fc"  # forskrift 1988-01-01-4458 (midlertidig pasientskadeerstatning)
NAV_TVIST = "5bc0c794-2b27-4730-bb29-aad941e86d0a"  # forskrift 2007-03-12-294 (tvister mellom NAV og kommunene)
STADNAMN = "4ba75286-2402-4788-9332-5510991c8065"  # forskrift 2017-05-23-638 (stadnamn)
EHELSE = "17e51524-0727-4bfb-8ec2-3c8df83e1f7e"  # forskrift 2015-07-01-853 (standarder og nasjonale e-helseløsninger)
KOMPETANSE = "0d8b9c2a-9716-437e-9a68-d60f126fe376"  # forskrift 2026-01-12-23 (kollektiv kompetanseutvikling)
FASTLEGE = "6be87c9d-5437-4f97-bbf0-41e3f30621e7"  # fastlegeforskriften 2025-12-02-2405
FASTLEGE_RETT = "e8d2eede-5ea2-4c38-b001-90214fb6a630"  # forskrift 2012-08-29-843 (pasient- og brukerrettigheter i fastlegeordningen)
VEILEDET = "11eb3a7c-3ef7-49a9-b9fc-cca1823762e1"  # forskrift 2005-12-19-1653 (veiledet tjeneste for allmennleger)

FL_MERK = "kap-merknader-til-forskrift-om-fastlegeordning-i-kommunene-mv"

SNL = ("Store norske leksikon, «KS – Kommunesektorens organisasjon», faktaboksen (organisasjonsnummer 971032146; «tidligere Kommunenes "
       "sentralforbund og Norske kommuners sentralforbund»), https://snl.no/KS_-_Kommunesektorens_organisasjon, lest 2026-12-25.")
NAVN_2004 = ("Navnet «KS – Kommunesektorens interesse- og arbeidsgiverorganisasjon» er brukt om KS som part i Riksmeklerens møtebok i sak 2006-031 "
             "(KS og LO Kommune, https://www.riksmekleren.no/assets/Arkiv/06-031-05-24-ks-lo-kommune-motebok.pdf) og i KS' egne publikasjoner, "
             "lest 2026-12-25. Navnet kom med navneendringen i 2004 (fra Kommunenes Sentralforbund).")

# (form, navneformgrunn, kunnskapsstatus, rettskilde, node, start, slutt, begrunnelse). Den første raden for en form skriver grunnlaget på
# navneformen; de neste tagger bare forekomsten (navneformen gjenbrukes). Rekkefølgen er derfor bindende.
FOREKOMSTER = [
    # Gjeldende navn.
    ("Kommunesektorens organisasjon", "gjeldende", "tekstfunn", YRKESSYKDOM,
     "https://lovdata.no/eli/forskrift/2026/06/23/1356/nor/§1/ledd-2/punkt-4", 96, 125,
     "Forskriften § 1 andre ledd nr. 4: «Fire medlemmer etter innstilling fra … Kommunesektorens organisasjon KS». Enhetsregisteret har "
     "organisasjonen som «KS-KOMMUNESEKTORENS ORGANISASJON» (971032146); registeret identifiserer, forskriften er hjemmelen."),
    ("Kommunesektorens organisasjon", "gjeldende", "tekstfunn", HV_INSTRUKS, "kap-2/punkt-1/punkt-2", 0, 29,
     "Instruksen kap. 2 pkt. 1: KS gis mulighet til å være representert med ett medlem i Landsrådet for Heimevernet."),
    # Kortformen: innført i parentes i instruksen.
    ("KS", "kortform", "tekstfunn", HV_INSTRUKS, "kap-2/punkt-1/punkt-2", 31, 33,
     "Instruksen innfører kortformen i parentes: «Kommunesektorens organisasjon (KS)». Kortformen er tvetydig i korpuset (kommandittselskap, "
     "KS-ordningen) og tagges derfor bare forekomst for forekomst av dette kallsettet."),
    ("KS", "kortform", "tekstfunn", YRKESSYKDOM, "https://lovdata.no/eli/forskrift/2026/06/23/1356/nor/§1/ledd-2/punkt-4", 126, 128,
     "«Kommunesektorens organisasjon KS»: kortformen står i apposisjon til navnet."),
    ("KS", "kortform", "tekstfunn", STADNAMN, "https://lovdata.no/eli/forskrift/2017/05/23/638/nor/§12/ledd-2", 114, 116,
     "«KS (kommunesektorens organisasjon)»: KS foreslår to faste medlemmer i Klagenemnda for stadnamnsaker."),
    ("kommunesektorens organisasjon", "gjeldende", "tekstfunn", STADNAMN, "https://lovdata.no/eli/forskrift/2017/05/23/638/nor/§12/ledd-2",
     118, 147, "Forklaringen i parentes etter «KS». Samme navneform som «Kommunesektorens organisasjon» (gjenbrukes)."),
    ("KS", "kortform", "tekstfunn", EHELSE, "https://lovdata.no/eli/forskrift/2015/07/01/853/nor/§18/ledd-3", 86, 88,
     "Medlemmene i utvalget skal inkludere medlemmer som er foreslått av KS."),
    ("KS", "kortform", "tekstfunn", NAV_TVIST, "https://lovdata.no/eli/forskrift/2007/03/12/294/nor/§5/ledd-2", 57, 59,
     "KS og Arbeids- og velferdsdirektoratet oppnevner ett medlem hver til tvisteløsningsnemnda."),
    ("KS", "kortform", "tekstfunn", NAV_TVIST, "https://lovdata.no/eli/forskrift/2007/03/12/294/nor/§4/ledd-2", 228, 230,
     "Kopi av saksdokumentene sendes til KS til orientering."),
    ("KS", "kortform", "tekstfunn", FASTLEGE, "https://lovdata.no/eli/forskrift/2025/12/02/2405/nor/§40/ledd-1", 55, 57,
     "Den norske legeforening skal ha avtale med KS og Oslo kommune om korrigerende tiltak og sanksjoner."),
    ("KS", "kortform", "tekstfunn", FASTLEGE,
     f"{FL_MERK}/rom-til-40-korrigerende-tiltak-ved-manglende-oppfyllelse-av-forskrift-og-individuell-avtale/ledd-2", 16, 18,
     "Merknaden til § 40: Legeforeningen, KS og Oslo kommune må ha avtale."),
    ("KS", "kortform", "tekstfunn", FASTLEGE, f"{FL_MERK}/rom-til-8-fastlegeavtale/ledd-8", 841, 843,
     "Merknaden til § 8: rammeavtalen mellom KS og Legeforeningen."),
    ("KS", "kortform", "tekstfunn", FASTLEGE,
     f"{FL_MERK}/rom-til-16-krav-om-a-sorge-for-tilgjengelighet-og-oyeblikkelig-hjelp/ledd-7", 487, 489,
     "Merknaden til § 16: rammeavtale mellom KS og Legeforeningen."),
    ("KS", "kortform", "tekstfunn", FASTLEGE, f"{FL_MERK}/rom-til-18-elektronisk-pasientjournal-m-m/ledd-1", 186, 188,
     "Merknaden til § 18: statsavtalen mellom staten, KS og de regionale helseforetakene og Legeforeningen."),
    ("KS", "kortform", "tekstfunn", FASTLEGE_RETT,
     "kap-merknader-til-forskrift-om-pasient-og-brukerrettigheter-i-fastlegeordningen/rom-til-4-tilgang-til-lukkede-lister/ledd-1", 111, 113,
     "Merknaden til § 4: statsavtalen mellom staten, KS og de regionale helseforetakene og Legeforeningen."),
    ("KS", "kortform", "tekstfunn", VEILEDET, "kap-merknader-til-de-enkelte-bestemmelsene/ledd-69", 370, 372,
     "Merknadene: timesatsen avtales i forhandlinger mellom Legeforeningen og KS."),
    ("KS", "kortform", "tekstfunn", KOMPETANSE, "https://lovdata.no/eli/forskrift/2026/01/12/23/nor/§8/ledd-2", 119, 121,
     "KS nevnes blant andre aktører som kan inviteres til å delta."),
    # Utgåtte navn. Identiteten (samme organisasjon) er dokumentert utenfor korpuset; leddet er hjemmelen for formen.
    ("Kommunenes Sentralforbund", "utgatt", "normalisering", HFL, "https://lovdata.no/eli/lov/2001/06/15/93/nor/§52/punkt-9", 579, 604,
     "Helseforetaksloven § 52 nr. 9: Kommunenes Sentralforbund oppnevner tre medlemmer til nemnda. Det tidligere navnet på KS (1988–2004). "
     + SNL),
    ("Kommunenes Sentralforbund", "utgatt", "normalisering", MATFORV, "https://lovdata.no/eli/lov/2003/09/12/94/nor/§6/ledd-3", 106, 131,
     "Loven § 6 tredje ledd: Kommunenes Sentralforbund oppnevner to medlemmer til nemnda."),
    ("Kommunenes Sentralforbund", "utgatt", "normalisering", LAKSEFISK_DELEG, "https://lovdata.no/eli/forskrift/1996/01/19/1480/nor/ledd-2",
     440, 465, "Delegeringsbrevet: departementet vil i samråd med Kommunenes Sentralforbund komme tilbake til rapporteringsrutinene."),
    ("Kommunesektorens interesse- og arbeidsgiverorganisasjon", "utgatt", "normalisering", PASIENTSKADE,
     "https://lovdata.no/eli/forskrift/1988/01/01/4458/nor/§6/ledd-4", 80, 135,
     "Reglene § 6 fjerde ledd: forslag innhentes fra Kommunesektorens interesse- og arbeidsgiverorganisasjon på vegne av fylkeskommunene. "
     + NAVN_2004),
]

AKTORTYPE = {
    "aktortype": "rettssubjekt", "ordningstype": None,
    "grunnlag": {
        "grunnlag": "kilde", "hjemmelRettskildeId": None, "hjemmelEid": None,
        "kildeTekst": "Enhetsregisteret: KS-KOMMUNESEKTORENS ORGANISASJON (971032146), organisasjonsform FLI (forening/lag/innretning), "
                      "institusjonell sektor 2500 (private produsentorienterte organisasjoner uten profittformål), lest 2026-12-25.",
        "kildeType": "register", "kildeDokumentasjon": "primaer",
        "kildeLenker": [f"https://data.brreg.no/enhetsregisteret/api/enheter/{ORGNR}"],
        "kunnskapsstatus": "eksternt_dokumentert", "godkjenning": "faglig_vurdert",
        "begrunnelse": "KS er en forening og dermed et eget rettssubjekt. Det er en interesse- og arbeidsgiverorganisasjon for kommunesektoren, "
                       "ikke en myndighet: forvaltningsnivået står tomt, og ingen organisatorisk kant går mot staten. Modellen har ingen egen "
                       "aktørtype for organisasjoner, og rettssubjekt er den minste riktige.",
        "tolkningsargumenter": None,
    },
}


class Api:
    def __init__(self, base, bruker, skriv):
        self.base, self.bruker, self.skriv = base.rstrip("/"), bruker, skriv

    def kall(self, metode, sti, kropp=None, les=False):
        if not self.skriv and not les:
            print(f"[tørrkjøring] {metode} {sti}\n  {json.dumps(kropp, ensure_ascii=False)[:300]}")
            return None, None
        data = None if kropp is None else json.dumps(kropp, ensure_ascii=False).encode("utf-8")
        req = urllib.request.Request(self.base + sti, data=data, method=metode,
                                     headers={"Content-Type": "application/json; charset=utf-8", "X-Bruker-Id": self.bruker})
        try:
            with urllib.request.urlopen(req, timeout=600) as r:
                return r.status, json.loads(r.read() or b"null")
        except urllib.error.HTTPError as e:
            return e.code, json.loads(e.read() or b"null")


def main():
    a = argparse.ArgumentParser()
    a.add_argument("--base", required=True)
    a.add_argument("--bruker", required=True)
    a.add_argument("--skriv", action="store_true")
    arg = a.parse_args()
    api = Api(arg.base, arg.bruker, arg.skriv)

    # 1. Aktøren fra Enhetsregisteret (navnet rått, forvaltningsnivå tomt; SNL kan legge til en gjeldende navneform).
    s, svar = api.kall("POST", "/api/virksomheter/fra-brreg", {"organisasjonsnummer": ORGNR})
    print(f"fra-brreg {ORGNR} -> {s} {(svar or {}).get('id') if isinstance(svar, dict) else ''}")
    _, alle = api.kall("GET", "/api/virksomheter", les=True)
    vid = next((v["id"] for v in alle or [] if v.get("organisasjonsnummer") == ORGNR), None)
    if vid is None and arg.skriv:
        sys.exit(f"Fant ikke aktøren med orgnr {ORGNR}; stopper.")

    # 2. Aktørtypen som utsagn med kilde (Enhetsregisteret), ikke hjemmel. Finnes utsagnet alt, sendes det ikke på nytt: et nytt kall med samme
    # grunnlag skriver det samme og legger en ny proveniensrad («endret»), og kontrollkjøringen skal skrive 0.
    _, utsagn = api.kall("GET", f"/api/virksomheter/{vid}/aktortype-utsagn", les=True) if vid else (None, None)
    if any(u.get("aktortype") == "rettssubjekt" for u in utsagn or []):
        print("aktørtype rettssubjekt: finnes alt, ingenting å gjøre")
    else:
        s, r = api.kall("POST", f"/api/virksomheter/{vid}/aktortype-utsagn", AKTORTYPE)
        print(f"aktørtype rettssubjekt: {s} {json.dumps(r, ensure_ascii=False)[:200] if s and s >= 300 else ''}")

    # 3. SNL-formen «KS». fra-brreg slår opp registernavnet i SNL og lager navneformen «KS» (SNLs oppslagsord) med grunn gjeldende, uten
    # grunnlag og uten godkjenning. Korpuset innfører «KS» som kortform i parentes, og en navneform uten godkjenning kan ikke få grunnlaget
    # skrevet på seg etterpå (AktoridentitetTjeneste.SkrivGrunnlagPaaNavneformAsync). Raden slettes derfor så lenge den er akkurat slik
    # fra-brreg laget den (ingen grunnlag, ingen godkjenning, ingen tagger), og lages på nytt som kortform med hjemmel i steg 4.
    # Ved en ny kjøring har «KS» grunnlag, og ingenting slettes.
    if vid is not None:
        _, former = api.kall("GET", f"/api/virksomheter/{vid}/begrep", les=True)
        for b in former or []:
            if (b.get("term") == "KS" and b.get("navneformgrunn") == "gjeldende" and b.get("lovreferanseEid") is None
                    and b.get("godkjenning") is None):
                s, r = api.kall("DELETE", f"/api/virksomhetsbegrep/{b['id']}")
                print(f"SNL-formen «KS» ({b['id']}) slettet: {s} {json.dumps(r, ensure_ascii=False)}")
    else:
        print("[tørrkjøring] DELETE /api/virksomhetsbegrep/<id> for SNL-formen «KS» hvis den er uten grunnlag og godkjenning")

    # 4. Navneformene og taggene, forekomst for forekomst. Grunnlaget sendes bare med den første forekomsten av hver form: et senere kall
    # med grunnlag ville skrevet over hjemmelen på navneformen (den står som faglig_vurdert og er derfor fortsatt åpen for endring).
    # En navneform som alt har hjemmelen fra den definerende forekomsten, får ikke grunnlaget på nytt (samme grunn som for aktørtypen).
    _, former = api.kall("GET", f"/api/virksomheter/{vid}/begrep", les=True) if vid else (None, None)
    sett = {b["term"].lower() for b in former or [] if b.get("lovreferanseEid") is not None}
    tagget, uten = 0, []
    for form, grunn, kunnskap, rid, eid, start, slutt, begrunnelse in FOREKOMSTER:
        s, k = api.kall("POST", "/api/navnekandidater/manuell",
                        {"rettskildeId": rid, "nodeEid": eid, "startOffset": start, "endOffset": slutt, "foreslattTekst": form})
        if s is not None and s >= 300:
            print(f"{form} @ {eid[-50:]}: kandidat {s} {json.dumps(k, ensure_ascii=False)[:300]}")
            continue
        kid = (k or {}).get("id", "<kandidat>")
        kropp = {"virksomhetId": vid, "navneformgrunn": grunn}
        if form.lower() not in sett:
            sett.add(form.lower())
            kropp["grunnlag"] = {"grunnlag": "hjemmel", "hjemmelRettskildeId": rid, "hjemmelEid": eid, "kunnskapsstatus": kunnskap,
                                 "godkjenning": "faglig_vurdert", "begrunnelse": begrunnelse}
        s2, r2 = api.kall("POST", f"/api/navnekandidater/{kid}/kobl-til-virksomhet", kropp)
        tid = (r2 or {}).get("taggId") if isinstance(r2, dict) else None
        if s2 == 200:
            tagget += tid is not None
            if tid is None:
                uten.append(f"{form} @ {eid}")
        print(f"{form} @ {eid[-50:]}: kandidat {s} {kid}, kobling {s2} tagg {tid} "
              f"{json.dumps(r2, ensure_ascii=False)[:200] if s2 and s2 >= 300 else ''}")
    if arg.skriv:
        print(f"Forekomster: {len(FOREKOMSTER)}, med tagg: {tagget}, uten tagg: {len(uten)} {uten}")


if __name__ == "__main__":
    main()

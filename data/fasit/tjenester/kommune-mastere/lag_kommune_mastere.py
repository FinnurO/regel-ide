"""Lager fasitfila data/fasit/tjenester/kommune-mastere.json fra forarbeidet og rettelsene.

  python data/fasit/tjenester/kommune-mastere/lag_kommune_mastere.py [--db regelide_test]

Kilder (alle i repoet):
- forarbeid/kandidater.json: 197 kandidater (forarbeidet 2026-12-24, notat.md), med formål, resultat, hjemmeltekst, art og lokal variasjon;
- forarbeid/tilleggstjenester.json: tilleggstypene;
- forarbeid/lover.json: lovnavn → ELI (slaa_opp_lover.py);
- forarbeid/noder.json: hvilke eId-er som finnes som node i korpuset (skrives på nytt med --db, ellers lest som den er);
- data/fasit/skjema/forarbeid/kommune_tjeneste/eiere.json og data/fasit/skjema/kommune_tjeneste/regler.json: skjemaene, klyngene og reglene
  per handling;
- rettelser.json: juristrundens rettelser, per master-id (felt som overstyres) og per delt klynge. Fila er tom til juristen har svart.

Fila som lages, er fasiten. Den rettes ved å endre forarbeidet eller rettelsene og kjøre skriptet på nytt; importen
(POST /api/kommunetjenester/mastere) er idempotent. Ingen KI. Hjemmelteksten tolkes mekanisk (hjemmeltekst.py); en del som ikke kan tolkes,
eller en eId som ikke finnes som node, står som uløst og blir et synlig hull i importen (CLAUDE.md §8).
"""
import argparse
import collections
import json
import os
import re
import subprocess
from pathlib import Path

from hjemmeltekst import tolk
from tildeling import bygg_indeks, tildel
from skjemarunde import regler as skjemarunden  # [Ny, skjemarunden] rettingene av tildelingsreglene (docs/41 §4)

MAPPE = Path(__file__).resolve().parent
ROT = MAPPE.parents[3]
FORARBEID = MAPPE / "forarbeid"
SKJEMA = ROT / "data" / "fasit" / "skjema"
UT = MAPPE.parent / "kommune-mastere.json"
FASITFIL = "kommune-mastere.json"

# De eksisterende masterne (docs/17 §12) som kandidatene gjenbruker, per tittel i kandidatlista → fil:id. Masteren oppdateres, ikke dupliseres.
GJENBRUK = {
    "Barnehageplass": "barnehageloven.json:t01",
    "Søskenmoderasjon": "barnehageloven.json:t02",
    "Redusert foreldrebetaling ved lav inntekt": "barnehageloven.json:t03",
    "Gratis kjernetid": "barnehageloven.json:t04",
    "Spesialpedagogisk hjelp": "barnehageloven.json:t05",
    "Individuelt tilrettelagt barnehagetilbud": "barnehageloven.json:t06",
    "Tegnspråkopplæring": "barnehageloven.json:t07",
    "Etableringsgodkjenning av privat barnehage": "barnehageloven.json:t08",
    "Godkjenning av barnehagedriften": "barnehageloven.json:t09",
    "Tilskudd til private barnehager": "barnehageloven.json:t10",
    "Dispensasjon fra utdannings- og norskkravet": "barnehageloven.json:t11",
    "Dispensasjon fra pedagognormen": "barnehageloven.json:t12",
    "Dispensasjon fra grunnbemanningen": "barnehageloven.json:t13",
    "Kommunens tilsyn med barnehager": "barnehageloven.json:t14",
    "Avlastning": "sykt-barn.json:avlastning",
    "Omsorgsstønad": "sykt-barn.json:omsorgsstonad",
    "Brukerstyrt personlig assistanse (BPA)": "sykt-barn.json:bpa",
    "Barnekoordinator": "sykt-barn.json:barnekoordinator",
    "Individuell plan": "sykt-barn.json:individuell-plan",
}

ROLLE_TIL_TYPE = {"tjenesteyting": "ytelse", "myndighetsutovelse": "myndighetsutovelse", "melding": "myndighetsutovelse",
                  "tilsyn": "myndighetsutovelse"}

NIVAETIKETT = {
    "nasjonalt_lik": "lik i hele landet",
    "lokalt_skjonn": "lokalt skjønn",
    "lokal_forskrift_mulig": "kan ha lokal forskrift",
    "lokal_forskrift_pakrevd": "skal ha lokal forskrift",
}

# ---------------------------------------------------------------- Delte klynger: fordeling per skjemanavn --------------------------------
# «forste»: den første regelen som treffer, gjelder (en regel med tom liste betyr ikke tildelt, med grunnen). «alle»: alle regler som treffer,
# gir hver sin master (et samleskjema for flere tjenester kobles som handling til hver av dem). «utelat» sjekkes først.
DELTE = {
    "k:barnehage-redusert-betaling": {
        "modus": "forste",
        "utelat": r"refusjon|oppgjørsskjema|private barnehager",
        "utelat_grunn": "Oppgjør og refusjon til private barnehager, ikke søknad fra foreldrene.",
        "regler": [
            {"navn": r"kulturskol|kulturskule|friplass", "mastere": ["skole-kulturskole"]},
            {"navn": r"\bsfo\b|skolefritid", "mastere": ["skole-sfo-betaling"]},
            {"navn": r"(?=.*kjernetid)(?=.*(redus|reduksjon|betaling))", "mastere": ["bhg-redusert-betaling", "bhg-gratis-kjernetid"]},
            {"navn": r"kjernetid", "mastere": ["bhg-gratis-kjernetid"]},
            {"navn": r"redus|reduksjon", "mastere": ["bhg-redusert-betaling"]},
        ],
    },
    "k:barnehage-godkjenning": {
        "modus": "forste",
        "utelat": None,
        "regler": [
            {"navn": r"skole|skule|sfo|skolefritid|helsegodkjenning|trinn", "mastere": ["mhv-skole-bhg"]},
            {"navn": r"familiebarnehage|driftsgodkjenning|barnehagedrift", "mastere": ["bhg-driftsgodkjenning"]},
            {"navn": r"etablering|utvidelse|tilleggslokale", "mastere": ["bhg-etablering"]},
            {"navn": r"godkjenning", "mastere": ["bhg-etablering", "bhg-driftsgodkjenning"]},
        ],
    },
    "k:barnehage-dispensasjon": {
        "modus": "forste",
        "utelat": None,
        "regler": [
            {"navn": r"(?=.*utdanning)(?=.*(minimumsnorm|norm))", "mastere": ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]},
            {"navn": r"norm (for|om|frå|fra) pedagogisk|pedagognorm|forskrift om pedagogisk bemanning|midlertidig dispensasjon fra norm for ped",
             "mastere": ["bhg-disp-pedagognorm"]},
            {"navn": r"grunnbemanning|norm (for|om) bemanning|bemanningsnorm", "mastere": ["bhg-disp-grunnbemanning"]},
            {"navn": r"utdanning|norsk|krav til personale", "mastere": ["bhg-disp-utdanning"]},
            {"navn": r"dispensasjon", "mastere": ["bhg-disp-utdanning", "bhg-disp-pedagognorm", "bhg-disp-grunnbemanning"]},
        ],
    },
    "k:skole-spesialundervisning-ppt": {
        "modus": "forste",
        "utelat": None,
        "regler": [
            {"navn": r"voksen|vaksen", "mastere": ["skole-voksne"]},
            {"navn": r"ppt|pp-tjenest|pp-tenest|pedagogisk.psykologisk|pedagogisk rapport", "mastere": ["skole-ppt"]},
            {"navn": r"spesialundervisning|individuel+t? tilrettelagt|\bito\b|særskilt tilrettelagt", "mastere": ["skole-ito"]},
        ],
    },
    "k:hjemmetjenester": {
        "modus": "forste",
        "utelat": r"idrett",
        "utelat_grunn": "Ikke en helse- og omsorgstjeneste.",
        "regler": [
            {"navn": r"hjelpemid", "mastere": ["ho-hjelpemidler"]},
            {"navn": r"rehabilitering|ergoterapi|fysioterapi", "mastere": ["ho-rehab"]},
            {"navn": r"matombring|praktisk bistand", "mastere": ["ho-praktisk-bistand"]},
            {"navn": r"omsorgs|hjemmetjenest|heimeteneste", "mastere": ["ho-hjemmesykepleie", "ho-praktisk-bistand"]},
        ],
    },
    "k:helse-omsorgstjenester": {
        "modus": "forste",
        "utelat": r"bekymring|tilbakemelding|etikk|adgangskort|vikar|bustad|fullmakt",
        "utelat_grunn": "Melding, tilbakemelding eller administrativt skjema, ikke en søknad om tjenesten.",
        "regler": [
            {"navn": r"psykisk|rus", "mastere": ["ho-psykisk-rus"]},
            {"navn": r"helse|omsorg|pleie", "mastere": ["ho-hjemmesykepleie", "ho-praktisk-bistand"]},
        ],
    },
    "k:sykehjem": {
        "modus": "forste",
        "utelat": r"høring|innspill|student|gåve|ikke i drift",
        "utelat_grunn": "Høring, innspill eller annet enn en søknad om plass.",
        "regler": [
            {"navn": r"langtid|heldøgn|institusjonsplass|bustad", "mastere": ["ho-langtid"]},
        ],
    },
    "k:fysio-ergo-logoped": {
        "modus": "forste",
        "utelat": r"frisk|logoped|ernæring",
        "utelat_grunn": "Frisklivssentral, logoped eller ernæringsfysiolog har ingen egen master i lista.",
        "regler": [
            {"navn": r"(?=.*fysio)(?=.*ergo)", "mastere": ["ho-fysio", "ho-ergo"]},
            {"navn": r"fysio", "mastere": ["ho-fysio"]},
            {"navn": r"ergo", "mastere": ["ho-ergo"]},
        ],
    },
    "k:individuell-plan-koordinator": {
        "modus": "alle",
        "utelat": r"kreftkoordinator|rapporteringsskjema|tilleggsfunksjon",
        "utelat_grunn": "Kreftkoordinator, rapportering eller ansattes funksjon, ikke søknad om tjenesten.",
        "regler": [
            {"navn": r"barnekoordinator|barnekordinator", "mastere": ["ho-barnekoordinator"]},
            {"navn": r"(?<!barne)koordinator", "mastere": ["ho-koordinator"]},
            {"navn": r"individuel+e? plan|\(ip\)", "mastere": ["ho-ip"]},
        ],
    },
    "k:helsestasjon": {
        "modus": "forste",
        "utelat": r"legar|permisjon|pleiepenger|fri i forbindelse|yrkesvaksin|samarbeidsavtale|rekvisisjon|fastlege|tilsette|amming",
        "utelat_grunn": "Skjema for ansatte, samarbeidspartnere eller andre ordninger, ikke for innbyggeren.",
        "regler": [
            {"navn": r"vaksin|covid|korona", "mastere": ["ho-vaksine"]},
            {"navn": r"jordmor|svangerskap", "mastere": ["ho-svangerskap"]},
            {"navn": r"helsestasjon|helseopplys|cos-p", "mastere": ["ho-helsestasjon"]},
        ],
    },
    "k:legevakt-lege": {
        "modus": "forste",
        "utelat": r"timeliste|kompensasjon|etableringstilskudd|sykeforsikring|vernerunde|beredskapsgodtgjørelse|helseattest|hc-kort|legeerklæring",
        "utelat_grunn": "Skjema for fastleger og legekontor, eller legeerklæring til en annen sak.",
        "regler": [
            {"navn": r"fastlege", "mastere": ["ho-fastlege"]},
            {"navn": r"legevakt", "mastere": ["ho-legevakt"]},
        ],
    },
    "k:serverings-og-skjenkebevilling": {
        "modus": "alle",
        "utelat": None,
        "regler": [
            {"navn": r"servering", "mastere": ["serv-bevilling"]},
            {"navn": r"skjenk", "mastere": ["alk-skjenk"]},
            {"navn": r"salg|sals", "mastere": ["alk-salg"]},
        ],
    },
    "k:skjenkebevilling-enkelt-anledning-ambulerende": {
        "modus": "alle",
        "utelat": None,
        "regler": [
            {"navn": r"enkelt|einskild|bestemt anledning|enkelth|periode|lukket selskap|åpent arrangement", "mastere": ["alk-enkelt"]},
            {"navn": r"ambuler", "mastere": ["alk-ambulerende"]},
        ],
    },
    "k:kunnskapsprove-etablererprove": {
        "modus": "alle",
        "utelat": None,
        "regler": [
            {"navn": r"kunnskapspr", "mastere": ["alk-kunnskapsprove"]},
            {"navn": r"etabler[ae]r", "mastere": ["serv-etablererprove"]},
        ],
    },
    "k:landbruk-tilskudd": {
        "modus": "forste",
        "utelat": r"arbeidsmiljø|medarbeid|elevers|barns",
        "utelat_grunn": "Ikke et landbruksskjema.",
        "regler": [
            {"navn": r"smil|spesielle miljøtiltak", "mastere": ["lb-smil"]},
            {"navn": r"drenering", "mastere": ["lb-drenering"]},
            {"navn": r"sykdom|sjukdom|sykdomsavløsning", "mastere": ["lb-avlosning"]},
            {"navn": r"produksjonstilsk|produksjonstilskot", "mastere": ["lb-produksjonstilskudd"]},
            {"navn": r"skog|nmsk", "mastere": ["lb-nmsk"]},
            {"navn": r"regionalt miljø|\brmp\b|tidligpensjon|produksjonssvikt", "mastere": [],
             "grunn": "Statlig ordning (statsforvalteren eller Landbruksdirektoratet), ikke en kommunal master i lista."},
            {"navn": r".", "mastere": [], "grunn": "Kommunalt landbruksfond eller annet lokalt tilskudd; ikke en lovpålagt master."},
        ],
    },
    "k:gravplass": {
        "modus": "forste",
        "utelat": r"stellavtale|søk på gravplass|gravminne|kremasjon",
        "utelat_grunn": "Stell, søk eller gravminne, ikke gravlegging eller feste.",
        "regler": [
            {"navn": r"feste|sletting", "mastere": ["gravfeste"]},
            {"navn": r"grav", "mastere": ["gravlegging"]},
        ],
    },
}

# ---------------------------------------------------------------- Tilleggstyper --------------------------------------------------------
# Navnebaserte typer innenfor tilskuddsklyngene (samme rekkefølge og mønstre som forarbeidet, bygg_mst.py), og hele klynger som er egne typer.
TILLEGG_KLYNGER = ["k:kultur-tilskudd", "k:tilskudd-annet", "k:naeringsfond"]
TILLEGG_UTELAT = {
    "navn": r"bustønad|bostøtte|husbanken|tilpassing, utgreiing|skogfond|beiteområd|skog",
    "grunn": "Statlig ordning formidlet av kommunen, feilplassert i en tilskuddsklynge; ikke en tilleggstjeneste og ikke tildelt en master.",
}
TILLEGG_NAVN = [
    ("tl-legat", "Legat", r"legat|minnefond|fond kraftkontrakten|musikkfond"),
    ("tl-rekruttering", "Rekrutterings- og bosettingsstipend", r"student|innflytter|lærling|sykepleier|bachelor|helse og sosialfag|kompetansetillegg"),
    ("tl-barn-unge", "Forebyggende og inkluderende tiltak for barn og unge",
     r"inkludering|sosiale entrepren|funksjonsnedsett|barne- og ungdom|barn og unge|rusforebygg|alkoholavgift|sommerjobb|ung jobb|ung i "),
    ("tl-miljo-fiske", "Miljø-, fiske- og kalkingstilskudd", r"kalking|fisk og vilt|fiskefond|miljøtiltak i skog"),
    ("tl-portaler", "Generelle tilskuddsordninger og prosjektmidler",
     r"tilskuddsordning|tilskuddsportal|kommunalt tilskudd|tilskudd og erstatning|prosjekt|rapport|formannskapet|utviklingsfond|støtteregister"),
    ("tl-beredskap", "Beredskaps- og hjertestartertilskudd", r"hjertestarter|nødstraum|aggregat"),
    ("tl-kulturstipend", "Kulturstipend",
     r"kulturstipend|kunstnarstipend|kunstnerstipend|stipend til unge talent|utviklingsstipend|ungdomsstipend til kultur|artist in residence|kultur- og idrettsstipend"),
    ("tl-idrettsstipend", "Idrettsstipend", r"idrettsstipend|idrettstipend|rekrutteringsstipend"),
    ("tl-utdanningsstipend", "Utdanningsstipend", r"utdanningsstipend|støtte til utdanning|utdanningstilskot|undervisningsformål|stipendordning"),
    ("tl-fritidskasse", "Fritidskasse og kontingentstøtte",
     r"fritidskort|fritidskass|kontingentkass|kontantkass|fritidsstøtte|fritidsstipend|fritidsfond|aktive? (opplevelse|på dagtid)"),
    ("tl-arrangement", "Arrangementstilskudd og underskuddsgaranti", r"arrangement|underskuddsgaranti|17\. mai|jubileet|event"),
    ("tl-integrering", "Integreringstilskudd til frivillige", r"integrering|innvandrarorganisasjon"),
    ("tl-ungdomsmidler", "Ungdomsmidler", r"ungdomsmid|ungdomstiltak|ungdomsråd|ungdomsarrangement|ungdommen"),
    ("tl-seniormidler", "Seniormidler", r"senior"),
    ("tl-folkehelsemidler", "Folkehelsemidler", r"folkehelse"),
    ("tl-helse-velferd", "Helse- og velferdstilskudd til frivillige", r"helse- og (sosial|velferd)|humanitær|bistandsbehov|stort hjelpebehov"),
    ("tl-naermiljo", "Nærmiljø- og grendetilskudd", r"nærmiljø|grende|lokalsamfunn|bydelshus|velforening"),
    ("tl-idrett", "Idrettstilskudd og anleggsstøtte", r"idrett|skiløyp|anlegg|spillemid"),
    ("tl-kulturmidler", "Kulturmidler og driftstilskudd til lag og foreninger",
     r"kultur|drifts?tilsk|driftstilskot|lag og (forening|organisasjon)|frivillig|aktivitetsmid|aktivitetstilsk|stimuleringstilsk|starttilsk|oppstart av nytt lag|spaserstokken"),
    ("tl-naeringsfond", "Næringsfond og næringstilskudd", r"næring|bedrift|etablerer|gründer|lån og tilskudd"),
    ("tl-private-veier", "Tilskudd til private veier og brøyting", r"private ve|privat veg|brøyting|vegbygging"),
    ("tl-kulturpris", "Kulturpris og andre priser", r"pris|årets|kandidat"),
    ("tl-digitalisering", "Digitaliserings- og kompetansemidler", r"digitalisering|kompetanse"),
]
TILLEGG_REST = ("tl-andre-tilskudd", "Andre lokale tilskudd")
# Hele klynger som er en tilleggstype (ikke lovpålagt). Grunnen står i merknaden.
TILLEGG_HELE = [
    ("tl-kulturpris", ["k:kulturpris-forslag"], None),
    ("tl-spillemidler", ["k:spillemidler"], ("Spillemidler til idrettsanlegg og nærmiljøanlegg",
        "Statlig ordning (Kultur- og likestillingsdepartementet); kommunen prioriterer søknadene, men tilskuddet er ikke en kommunal plikt.")),
    ("tl-ledsagerbevis", ["k:ledsagerbevis"], ("Ledsagerbevis", "Frivillig nasjonal ordning anbefalt av Helsedirektoratet; ingen lovplikt.")),
    ("tl-leie-lokaler", ["k:leie-lokaler-anlegg", "t:treningstide"], ("Leie av kommunale lokaler og anlegg", "Privatrettslig utleie.")),
    ("tl-pamelding", ["k:pamelding-arrangement"], ("Påmelding til kurs og arrangementer", "Frivillige tilbud.")),
    ("tl-felling-traer", ["k:felling-traer-kommunal-grunn"], ("Felling av trær på kommunal grunn", "Kommunen som grunneier, ikke myndighet.")),
    ("tl-torg", ["k:torg-salgsplass"], ("Salgsplass og torgplass", "Kommunen som grunneier; eventuelt politivedtekt.")),
    ("tl-frivillighet", ["k:frivillighet-registrering"], ("Frivilligsentral og frivillighetsregister", "Frivillig tilbud.")),
    ("tl-tt-kort", ["k:tt-kort"], ("TT-kort (tilrettelagt transport)", "Fylkeskommunal ordning; kommunen behandler ofte søknaden.")),
    ("tl-utleie-bosetting", ["k:bosetting-flyktninger"], ("Utleie av private boliger til bosetting",
        "Avtalebasert; bosettingen skjer etter avtale med IMDi.")),
    ("tl-familiens-hus", ["k:familie-henvendelse"], ("Familiens hus og lavterskeltilbud til familier",
        "Lavterskeltilbud; delvis dekket av helsestasjon og barnevern.")),
    ("tl-fiske", ["k:fiske"], ("Fiskekort", "Kommunen som grunneier.")),
    ("tl-tomt", ["t:tildeling-tomt"], ("Tildeling av kommunal tomt", "Kommunen som grunneier.")),
]
# Klynger som ikke er tjenester i det hele tatt (telles og vises, men får ingen type).
IKKE_TJENESTE = {
    "k:kontaktskjema": "Generell henvendelse.", "k:skole-generell": "Administrative skoleskjema (samtykker, elevinformasjon).",
    "k:feilmelding-tips": "Melding om feil og tips (drift og vedlikehold).", "k:testskjema": "Testskjema.",
    "k:samleside-skjema": "Samleside for skjema (informasjon).", "k:skatteattest": "Statlig etter 2020 (Skatteetaten).",
    "k:alkohol-bevilling-generell": "Uspesifisert bevilling; dekkes av bevillingsmasterne, men navnet sier ikke hvilken.",
    "k:tobakk-registrering": "Registrering hos Helsedirektoratet; kommunen fører tilsyn.",
    "t:solarie": "Meldeplikt til DSA, ikke kommunen.", "t:solarievirksomhete": "Meldeplikt til DSA, ikke kommunen.",
    "t:skjote": "Privatrettslig dokument.", "t:skoyte": "Privatrettslig dokument.", "t:jordleieavtale": "Privatrettslig avtale.",
    "t:avtale-jord-leie": "Privatrettslig avtale.", "t:betalingsavtale": "Administrativt.", "t:samtykkeerklaering": "Vedlegg.",
    "t:edialog": "Kanal, ikke tjeneste.", "t:bestille-endre-tilgange": "Internt.", "t:tilgjengelegheitserklaering": "Informasjon.",
    "t:autorisasjon-helsepersonell-lisens-privat-virksomhet": "Rekruttering og beredskap.", "t:helsepersonell": "Rekruttering og beredskap.",
}


def kildenokkel(eli):
    m = re.search(r"/eli/(lov|forskrift)/(\d{4})/(\d{2})/(\d{2})/([^/]+)/nor", eli)
    return f"{m.group(1)}-{m.group(2)}-{m.group(3)}-{m.group(4)}-{m.group(5)}" if m else eli


def q(db, sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def tolk_hjemler(tekst, lover, noder, kilder):
    """Gir (hjemler, uloste). hjemler = [{kilde, eid}] som finnes som node; uloste = tekst med grunn."""
    deler, uloste = tolk(tekst)
    hjemler, ul = [], [f"«{u}»: kan ikke tolkes til en paragraf" for u in uloste]
    for navn, eid in deler:
        lov = lover.get(navn)
        if lov is None:
            ul.append(f"{navn} {eid}: loven er ikke funnet i korpuset")
            continue
        full = f"{lov['eli']}/{eid}"
        if noder is not None and full not in noder:
            ul.append(f"{navn} {eid}: finnes ikke som node i korpuset")
            continue
        nokkel = kildenokkel(lov["eli"])
        kilder[nokkel] = lov["eli"]
        h = {"kilde": nokkel, "eid": eid}
        if h not in hjemler:
            hjemler.append(h)
    return hjemler, ul


DIMENSJONER = {"hjemmel": "b_hjemmel", "niva": "c_niva", "formal_resultat": "d_formal_resultat"}


def malestatus(mid, maling, maling_hjemmel=None, hjemmel_usikker=None, maling_niva=None, etter_nivamaling=(), maling_niva2=None,
               etter_niva2=False):
    """Status per dimensjon fra den uavhengige målingen (presisjon/maling.json): «sikker» bare når lista som helhet holder terskelen
    (0,9 og nedre grense 0,8); ellers «usikker». kontrollert = masteren var i utvalget og begge juristagentene sa riktig.

    [ENDRET, hjemmelsrunden 2026-12-24] Hjemmelen har en ny måling etter rettingen (presisjon/maling-hjemmel.json, 60 av alle 177 mastere,
    frø 20261227). Den erstatter den gamle for hjemmelen. En master med hjemmel_usikker i rettelser.json (hjemmelen kan ikke kontrolleres i
    korpuset) får «usikker» selv om lista holder terskelen."""
    if not maling:
        return None
    m = maling["mastere"]
    ut = {navn: {"status": "sikker" if m["dimensjoner"][d]["begge"]["over_terskel"] else "usikker",
                 "kontrollert": mid in m["begge_riktig"][d],
                 "i_utvalget": mid in set(m["begge_riktig"][d]) | set(m["dimensjoner"][d]["enige_feil"]) | set(m["dimensjoner"][d]["uenige"])}
          for navn, d in DIMENSJONER.items()}
    if maling_hjemmel:
        ut["hjemmel"] = {"status": "sikker" if maling_hjemmel["begge"]["over_terskel"] and not hjemmel_usikker else "usikker",
                         "kontrollert": mid in maling_hjemmel["begge_riktig"],
                         "i_utvalget": mid in set(maling_hjemmel["begge_riktig"]) | set(maling_hjemmel["ikke_riktig"]),
                         "maling": "hjemmelsrunden 2026-12-24"}
        if hjemmel_usikker:
            ut["hjemmel"]["grunn"] = hjemmel_usikker
    # [Ny, nivårunden 2026-12-24] Variasjonsnivået og formål/resultat har en ny måling etter nivårunden (presisjon/maling-niva.json, 60 av
    # alle 177 mastere, frø 20261229). Den erstatter den gamle for de to dimensjonene. En dimensjon som er rettet etter målingen
    # (etter_nivamaling i rettelser.json) er ikke målt på nytt og får «usikker» selv om lista holder terskelen.
    if maling_niva:
        for navn in ("niva", "formal_resultat"):
            d = maling_niva["dimensjoner"][navn]
            etter = navn in etter_nivamaling
            ut[navn] = {"status": "sikker" if d["begge"]["over_terskel"] and not etter else "usikker", "kontrollert": mid in d["begge_riktig"],
                        "i_utvalget": mid in set(d["begge_riktig"]) | set(d["ikke_riktig"]), "maling": f"nivårunden {maling_niva['dato']}"}
            if etter:
                ut[navn]["grunn"] = "Rettet etter målingen; ikke målt på nytt."
    # [Ny, nivårunde 2 2026-12-25] Variasjonsnivået har en ny måling etter nivårunde 2 (presisjon/maling-niva2.json, 60 av alle 177 mastere,
    # nytt frø). Den erstatter målingen fra nivårunden for nivået, også for mastere som var rettet etter den (etter_nivamaling), fordi de er
    # vurdert på nytt i rettingsrunden og er med i populasjonen. En master som er rettet etter den nye målingen (etter_niva2), er ikke målt.
    if maling_niva2:
        d = maling_niva2["dimensjoner"]["niva"]
        ut["niva"] = {"status": "sikker" if d["begge"]["over_terskel"] and not etter_niva2 else "usikker", "kontrollert": mid in d["begge_riktig"],
                      "i_utvalget": mid in set(d["begge_riktig"]) | set(d["ikke_riktig"]), "maling": f"nivårunde 2 {maling_niva2['dato']}"}
        if etter_niva2:
            ut["niva"]["grunn"] = "Rettet etter målingen i nivårunde 2; ikke målt på nytt."
        elif mid in d["ikke_riktig"]:
            # En master i utvalget som ikke fikk riktig av begge måleagentene, står som usikker selv om lista holder terskelen.
            ut["niva"]["status"] = "usikker"
            ut["niva"]["grunn"] = "I utvalget i nivårunde 2 og ikke riktig etter begge måleagentene; se uklarhetslista."
    return ut


DIM_NAVN = {"hjemmel": "hjemmelen", "niva": "variasjonsnivået", "formal_resultat": "formål og resultat"}


def kontroll5(mid, ut, maling_k5, etter_k5):
    """[Ny, måling 5 2026-12-25] Kontrollmåling 5 (presisjon/maling-kontroll5.json) av masterne som var rettet etter en måling. Ikke tilfeldig, så
    den endrer ikke regelpresisjonen, bare statusen per master: en dimensjon som var rettet (gjaldt) og som begge juristagentene sa var riktig,
    blir «sikker» når regelen holder terskelen. En dimensjon som er rettet etter kontrollmålingen (etter_kontroll5 i rettelser.json), er
    «usikker» til den er målt på nytt, også når den var sikker før."""
    if not ut or not maling_k5 or mid not in maling_k5["per_master"]:
        return ut
    pm = maling_k5["per_master"][mid]
    for d in ("hjemmel", "niva", "formal_resultat"):
        if d not in ut:
            continue
        if d in etter_k5:
            ut[d] = {**ut[d], "status": "usikker", "grunn": "Rettet etter kontrollmåling 5 (2026-12-25); ikke målt på nytt.", "kontroll5": pm[d]}
        elif d in pm["gjaldt"]:
            ok = pm[d]["begge_riktig"]
            ut[d] = {**ut[d], "kontroll5": pm[d]}
            if ok:
                ut[d]["status"] = "sikker"
                ut[d]["grunn"] = "Rettet etter en tidligere måling; i kontrollmåling 5 (2026-12-25) sa begge juristagentene riktig."
            else:
                ut[d]["status"] = "usikker"
                ut[d]["grunn"] = "Rettet etter en tidligere måling; i kontrollmåling 5 (2026-12-25) sa ikke begge juristagentene riktig."
    return ut


def kontroll6(mid, ut, maling_k6, etter_k6, hjemmel_usikker=None):
    """[Ny, kontrollmåling 6 2026-12-26, docs/41 §7] Kontrollmåling 6 (presisjon/maling-kontroll6.json) av masterne som var rettet etter
    kontrollmåling 5 eller i jordlova-runden. Ikke tilfeldig, så den endrer ikke regelpresisjonen, bare statusen per master. Alle tre
    dimensjonene ble målt: en dimensjon er «sikker» bare når begge juristagentene sa riktig og den ikke er rettet etter målingen
    (etter_kontroll6 i rettelser.json). Ellers er den «usikker». En hjemmel som ikke kan kontrolleres i korpuset (hjemmel_usikker), er
    aldri sikker."""
    if not ut or not maling_k6 or mid not in maling_k6["per_master"]:
        return ut
    pm = maling_k6["per_master"][mid]
    dato = maling_k6["dato"]
    for d in ("hjemmel", "niva", "formal_resultat"):
        if d not in ut:
            continue
        ut[d] = {**ut[d], "kontroll6": pm[d]}
        if d in etter_k6:
            ut[d].update(status="usikker", grunn=f"Rettet etter kontrollmåling 6 ({dato}); ikke målt på nytt.")
        elif d == "hjemmel" and hjemmel_usikker:
            ut[d].update(status="usikker", grunn=hjemmel_usikker)
        elif pm[d]["begge_riktig"]:
            ut[d].update(status="sikker", grunn=f"I kontrollmåling 6 ({dato}) sa begge juristagentene riktig.")
        else:
            ut[d].update(status="usikker", grunn=f"I kontrollmåling 6 ({dato}) sa ikke begge juristagentene riktig.")
    return ut


def forurensningsrunden(mid, ut, maling_fmh, rettet):
    """[Ny, forurensningsrunden 2027-01-02, docs/41 §10] Seks mastere viste bare til kapitler i forurensningsforskriften. Alle seks ble vurdert
    av to uavhengige juristagenter i to runder (forurensning-masterhjemmel/maling.json). En master får paragrafene bare når begge juristene i
    siste runde sa riktig (rettet_i_forurensningsrunden i rettelser.json). [ENDRET, prosjekteierens avgjørelse 2027-01-02] Terskelen gjelder
    regelen, ikke den enkelte masteren, også når hele populasjonen er vurdert. Regelen er under terskelen, så hjemmelen til de rettede masterne
    er «usikker» (ikke målt sikker), med begge juristdommene. Den kan bli sikker når samme regel holder terskelen på en større populasjon.
    Masterne som ikke er rettet, har uendret status."""
    if not ut or not maling_fmh:
        return ut
    siste = maling_fmh["runder"][max(maling_fmh["runder"])]
    pm = siste["per_master"].get(mid)
    if pm is None:
        return ut
    assert rettet == pm["begge_riktig"], f"{mid}: rettet_i_forurensningsrunden i rettelser.json stemmer ikke med målingen"
    if pm["begge_riktig"]:
        ut["hjemmel"] = {**ut["hjemmel"], "status": "sikker" if siste["over_terskelen"] else "usikker", "kontrollert": True, "i_utvalget": True,
                         "maling": f"forurensningsrunden {maling_fmh['dato']}", "grunn": grunn_forurensningsrunden(siste, pm),
                         "forurensningsrunden": {"svar": pm["svar"], "begge_riktig": pm["begge_riktig"], "regel": siste["hjemmel"],
                                                 "over_terskelen": siste["over_terskelen"]}}
    return ut


def grunn_forurensningsrunden(siste, pm):
    h = siste["hjemmel"]
    tall = [f"{x:.2f}".replace(".", ",") for x in (h["presisjon"], *h["wilson95"])]
    dommer = " og ".join(f"jurist {j}: {v}" for j, v in pm["svar"].items())
    if siste["over_terskelen"]:
        return f"Regelen master-hjemmel-forurensningsforskriften holder terskelen ({h['riktige']}/{h['n']} = {tall[0]}). Juristdommene: {dommer}."
    return (f"Regelen master-hjemmel-forurensningsforskriften er under terskelen ({h['riktige']}/{h['n']} = {tall[0]}, Wilson 95 % "
            f"{tall[1]}–{tall[2]}), så hjemmelen er ikke målt sikker. Juristdommene: {dommer}.")


def forurensningsrunden_merknad(mid, maling_fmh):
    if not maling_fmh:
        return None
    n = max(maling_fmh["runder"])
    siste = maling_fmh["runder"][n]
    pm = siste["per_master"].get(mid)
    if pm is None:
        return None
    if pm["begge_riktig"]:
        return (f"Forurensningsrunden ({maling_fmh['dato']}): kapittelhenvisningen til forurensningsforskriften er erstattet med "
                f"{', '.join('§ ' + x for x in pm['paragrafer'])}. {grunn_forurensningsrunden(siste, pm)}")
    return (f"Forurensningsrunden ({maling_fmh['dato']}): paragrafene {', '.join('§ ' + x for x in pm['paragrafer'])} ble ikke avgjort "
            f"(svarene i runde {n}: {', '.join(pm['svar'].values())}). Kapittelhenvisningen står, og saken er på uklarhetslista.")


def myndighetskilde(tekst, lover):
    """lov_direkte, forskrift_tillagt eller delegert_statlig (juristrunden 2026-12-24). Delegert: jordlova, konsesjonsloven og skogbrukslova, der
    loven sier «departementet» og myndigheten er lagt til kommunen ved forskrift 8. desember 2003 nr. 1479. Forskrift: alle delene av hjemmelen
    er forskrifter. Ellers lov_direkte. Regelen kan overstyres per master i rettelser.json."""
    if re.search(r"jordlova|konsesjonsloven|skogbrukslova", tekst):
        return "delegert_statlig"
    deler = [d.strip() for d in tekst.split(";") if d.strip()]

    def er_forskrift(d):
        navn = re.split(r"\s*(?:§|kap\.|\()", d)[0].strip()
        if navn in lover:
            return "/forskrift/" in lover[navn]["eli"]
        return bool(re.match(r"(forskrift|regionale forskrifter)", navn)) or navn.endswith(("forskriften", "forskrifta"))
    return "forskrift_tillagt" if deler and all(er_forskrift(d) for d in deler) else "lov_direkte"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", help="kopi av basen for kontroll av nodene (bare SELECT); uten den leses forarbeid/noder.json")
    a = ap.parse_args()

    kand = json.loads((FORARBEID / "kandidater.json").read_text(encoding="utf-8"))
    lover = json.loads((FORARBEID / "lover.json").read_text(encoding="utf-8"))["lover"]
    rettelser_sti = MAPPE / "rettelser.json"
    rettelser = json.loads(rettelser_sti.read_text(encoding="utf-8")) if rettelser_sti.exists() else {}

    # Nodene: alle eId-er hjemmeltekstene kan peke på.
    kandidat_eider = set()
    tekster = [t for k in kand["kandidater"] + rettelser.get("nye_mastere", []) for t in (k["hjemmel"], k["lokal_variasjon"]["hjemmel_lokal_forskrift"])]
    for r in rettelser.get("mastere", {}).values():
        tekster += [r.get("hjemmel"), r.get("lokal_variasjon", {}).get("hjemmel_lokal_forskrift"), (r.get("lokal_pris") or {}).get("hjemmel")]
    for t in tekster:
        if t:
            for navn, eid in tolk(t)[0]:
                if navn in lover:
                    kandidat_eider.add(f"{lover[navn]['eli']}/{eid}")
    nodefil = FORARBEID / "noder.json"
    if a.db:
        rader = q(a.db, "select eid from rettskilde_noder where entitetsstatus='gjeldende' and eid in (" + ",".join(lit(e) for e in sorted(kandidat_eider)) + ")")
        noder = {r["eid"] for r in rader}
        nodefil.write_text(json.dumps({"beskrivelse": "eId-ene hjemmeltekstene peker på, og om de finnes som gjeldende node i korpuset (lag_kommune_mastere.py --db).",
                                       "db": a.db, "finnes": sorted(noder), "mangler": sorted(kandidat_eider - noder)},
                                      ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    else:
        noder = set(json.loads(nodefil.read_text(encoding="utf-8"))["finnes"]) if nodefil.exists() else None

    malingsfil = MAPPE / "presisjon" / "maling.json"
    maling = json.loads(malingsfil.read_text(encoding="utf-8")) if malingsfil.exists() else None
    skjema2fil = MAPPE / "presisjon" / "maling-skjema2.json"
    maling_skjema2 = json.loads(skjema2fil.read_text(encoding="utf-8")) if skjema2fil.exists() else None
    hjemmelfil = MAPPE / "presisjon" / "maling-hjemmel.json"
    maling_hjemmel = json.loads(hjemmelfil.read_text(encoding="utf-8")) if hjemmelfil.exists() else None
    nivafil = MAPPE / "presisjon" / "maling-niva.json"
    maling_niva = json.loads(nivafil.read_text(encoding="utf-8")) if nivafil.exists() else None
    # [Ny, nivårunde 2 2026-12-25] Ny måling av variasjonsnivået etter rettingsrunden i nivårunde 2.
    niva2fil = MAPPE / "presisjon" / "maling-niva2.json"
    maling_niva2 = json.loads(niva2fil.read_text(encoding="utf-8")) if niva2fil.exists() else None
    # [Ny, måling 5 2026-12-25] Kontrollmåling av masterne som var rettet etter en måling (status per master, ikke regelpresisjon).
    k5fil = MAPPE / "presisjon" / "maling-kontroll5.json"
    maling_k5 = json.loads(k5fil.read_text(encoding="utf-8")) if k5fil.exists() else None
    # [Ny, kontrollmåling 6 2026-12-26] Kontrollmåling 6 av masterne rettet etter kontrollmåling 5 og i jordlova-runden (status per master).
    k6fil = MAPPE / "presisjon" / "maling-kontroll6.json"
    maling_k6 = json.loads(k6fil.read_text(encoding="utf-8")) if k6fil.exists() else None
    # [Ny, forurensningsrunden 2027-01-02] Hjemmelen i forurensningsforskriften for masterne som bare viste til kapitler (docs/41 §10).
    fmhfil = MAPPE.parent / "forurensning-masterhjemmel" / "maling.json"
    maling_fmh = json.loads(fmhfil.read_text(encoding="utf-8")) if fmhfil.exists() else None
    kilder = {}
    mastere, ikke_mastere = [], []
    rm = rettelser.get("mastere", {})
    kandidater = kand["kandidater"] + rettelser.get("nye_mastere", [])
    nye_ider = {k["id"] for k in rettelser.get("nye_mastere", [])}
    # Kandidater som tas ut som master (handling, dublett, uklarhet, statlig): klyngene flyttes til masteren de hører under, eller blir
    # stående uten master med grunnen.
    fjernet = {mid: r["fjern"] for mid, r in rm.items() if r.get("fjern")}
    flytt_klynger = collections.defaultdict(list)
    fjernede_klynger = {}
    for k in kand["kandidater"]:
        mid = k["id"].removeprefix("mst:kommune:")
        f = fjernet.get(mid)
        if not f:
            continue
        for x in k["skjemaklynger"]:
            if f["under"]:
                flytt_klynger[f["under"]].append(x["klynge"])
            else:
                fjernede_klynger[x["klynge"]] = f["grunn"]
        ikke_mastere.append({"id": mid, "tittel": k["navn"], "pliktart": f["som"], "omrade": k["omrade"], "hjemmel_tekst": k["hjemmel"],
                             "under": f["under"], "grunn": f["grunn"]})
    # Klyngene til interne plikter og aktørplikter (ikke mastere) står også uten master, med grunnen.
    for k in kand["kandidater"]:
        if k["art"] in ("intern", "aktorplikt"):
            for x in k["skjemaklynger"]:
                fjernede_klynger.setdefault(x["klynge"], "Intern plikt uten innbyggertjeneste." if k["art"] == "intern"
                                            else "Plikt alle offentlige organer har (klage, innsyn, personvern); ikke en egen kommunemaster.")
    for k in kandidater:
        mid = k["id"].removeprefix("mst:kommune:")
        if mid in fjernet:
            continue
        r = rm.get(mid, {})
        # [ENDRET, forurensningsrunden 2027-01-02] «merknad» kan overstyres (null fjerner forarbeidets merknad når den ikke lenger stemmer).
        k = {**k, **{f: v for f, v in r.items() if f in ("navn", "formal", "resultat", "hjemmel", "art", "rolle", "malgruppe", "omrade", "merknad")}}
        lv = {**k["lokal_variasjon"], **r.get("lokal_variasjon", {})}
        hjemler, uloste = tolk_hjemler(k["hjemmel"], lover, noder, kilder)
        lf_hjemler, lf_uloste = tolk_hjemler(lv.get("hjemmel_lokal_forskrift"), lover, noder, kilder)
        pris = r.get("lokal_pris")
        if pris:
            pris = {**pris, "hjemler": tolk_hjemler(pris["hjemmel"], lover, noder, kilder)[0]}
        merknader = [x for x in [k.get("merknad")] if x] + r.get("merknader", [])
        # [Ny, hjemmelsrunden 2026-12-24] Statusen for hjemmelen følger masteren inn i basen som merknad (basen har ikke status per master).
        if maling_hjemmel:
            mh = maling_hjemmel["begge"]
            if r.get("hjemmel_usikker"):
                merknader.append(f"Hjemmelen er usikker: {r['hjemmel_usikker']}")
            elif (mh["over_terskel"] and "hjemmel" not in r.get("etter_kontroll5", ()) and "hjemmel" not in r.get("etter_kontroll6", ())
                  and not r.get("rettet_i_forurensningsrunden")):
                tall = [f"{x:.2f}".replace(".", ",") for x in (mh["presisjon"], *mh["wilson95"])]
                merknader.append(f"Hjemmelen er målt sikker for lista {maling_hjemmel['dato']} (kommunemaster-hjemmel: {mh['riktige']}/{mh['n']} = "
                                 f"{tall[0]}, Wilson 95 % {tall[1]}–{tall[2]}; to juristagenter, KI).")
        # [Ny, nivårunden 2026-12-24] Samme for variasjonsnivået og formål/resultat, når den nye målingen holder terskelen.
        if maling_niva:
            for navn, tekst, regel in (("niva", "Variasjonsnivået er målt sikkert", "kommunemaster-niva"),
                                       ("formal_resultat", "Formål og resultat er målt sikre", "kommunemaster-formal-resultat")):
                if navn == "niva" and maling_niva2:
                    continue  # [Ny, nivårunde 2] nivået følger den nye målingen under
                mn = maling_niva["dimensjoner"][navn]["begge"]
                if (mn["over_terskel"] and navn not in r.get("etter_nivamaling", ()) and navn not in r.get("etter_kontroll5", ())
                        and navn not in r.get("etter_kontroll6", ())):
                    tall = [f"{x:.2f}".replace(".", ",") for x in (mn["presisjon"], *mn["wilson95"])]
                    merknader.append(f"{tekst} for lista {maling_niva['dato']} ({regel}: {mn['riktige']}/{mn['n']} = {tall[0]}, "
                                     f"Wilson 95 % {tall[1]}–{tall[2]}; to juristagenter, KI).")
        if maling_niva2:
            mn = maling_niva2["dimensjoner"]["niva"]["begge"]
            if (mn["over_terskel"] and not r.get("etter_niva2") and mid not in maling_niva2["dimensjoner"]["niva"]["ikke_riktig"]
                    and "niva" not in r.get("etter_kontroll5", ()) and "niva" not in r.get("etter_kontroll6", ())):
                tall = [f"{x:.2f}".replace(".", ",") for x in (mn["presisjon"], *mn["wilson95"])]
                merknader.append(f"Variasjonsnivået er målt sikkert for lista {maling_niva2['dato']} (kommunemaster-niva, nivårunde 2: {mn['riktige']}/"
                                 f"{mn['n']} = {tall[0]}, Wilson 95 % {tall[1]}–{tall[2]}; to juristagenter, KI).")
        # [Ny, måling 5 2026-12-25] Utfallet av kontrollmåling 5 følger masteren inn i basen som merknad.
        if maling_k5 and mid in maling_k5["per_master"]:
            pm = maling_k5["per_master"][mid]
            for d in pm["gjaldt"]:
                if d not in r.get("etter_kontroll5", ()) and pm[d]["begge_riktig"]:
                    merknader.append(f"Kontrollmåling 5 ({maling_k5['dato']}): {DIM_NAVN[d]} var rettet etter en tidligere måling, og begge "
                                     "juristagentene sa riktig (to juristagenter, KI).")
        # [Ny, kontrollmåling 6 2026-12-26] Utfallet av kontrollmåling 6 følger masteren inn i basen som merknad.
        if maling_k6 and mid in maling_k6["per_master"]:
            pm6 = maling_k6["per_master"][mid]
            riktige = [DIM_NAVN[d] for d in ("hjemmel", "niva", "formal_resultat") if pm6[d]["begge_riktig"] and d not in r.get("etter_kontroll6", ())]
            if riktige:
                merknader.append(f"Kontrollmåling 6 ({maling_k6['dato']}): begge juristagentene sa riktig om {', '.join(riktige)} (to juristagenter, KI).")
        merknad_fmh = forurensningsrunden_merknad(mid, maling_fmh)
        if merknad_fmh:
            merknader.append(merknad_fmh)
        for under in ikke_mastere:
            if under.get("under") == mid:
                merknader.append(f"Handling under denne masteren: {under['tittel']} ({under['grunn']})")
        betinget = r.get("betinget") or k.get("betinget")
        if k["art"] in ("intern", "aktorplikt"):
            ikke_mastere.append({"id": mid, "tittel": k["navn"], "pliktart": k["art"], "omrade": k["omrade"], "hjemmel_tekst": k["hjemmel"],
                                 "under": None, "grunn": "Intern plikt uten innbyggertjeneste." if k["art"] == "intern"
                                 else "Plikt alle offentlige organer har; ikke en egen kommunemaster."})
            continue
        mastere.append({
            "id": mid,
            "tittel": k["navn"],
            "gjenbruk": GJENBRUK.get(k.get("eksisterende_master") or ""),
            "kilde_i_forarbeidet": "juristrunden" if k["id"] in nye_ider else "kandidatlista",
            "omrade": k["omrade"],
            "pliktart": k["art"],
            "lovpalagt": k["art"] == "plikt",
            "myndighetskilde": r.get("myndighetskilde") or myndighetskilde(k["hjemmel"], lover),
            "rolle": k["rolle"],
            "type": ROLLE_TIL_TYPE.get(k["rolle"]),
            "formal": k["formal"],
            "resultat": k["resultat"],
            "malgruppe": (k["malgruppe"] if isinstance(k.get("malgruppe"), list) else [k["malgruppe"]]) if k.get("malgruppe") else [],
            "hjemmel_tekst": k["hjemmel"],
            "hjemler": hjemler,
            "hjemler_uloste": uloste,
            "lokal_variasjon": {
                "niva": lv["niva"],
                "etikett": NIVAETIKETT[lv["niva"]],
                "hjemmel_lokal_forskrift": lv.get("hjemmel_lokal_forskrift"),
                "hjemler_lokal_forskrift": lf_hjemler,
                "hjemler_lokal_forskrift_uloste": lf_uloste,
                "lokalt_skjonn": lv.get("lokalt_skjonn"),
                "styres_av_lokal_plan": bool(r.get("styres_av_lokal_plan")),
            },
            "lokal_pris": pris,
            "betinget": betinget,
            "vakter": r.get("vakter", []),
            # [ENDRET, nivårunden 2026-12-24] En post som kom til i nivårunden (ny_i_nivarunden) er ikke rettet i juristrunden.
            "rettet_i_juristrunden": mid in rm and not rm[mid].get("fjern") and not rm[mid].get("ny_i_nivarunden"),
            "rettet_etter_maling": bool(r.get("rettet_etter_maling") or k.get("rettet_etter_maling")),
            # [Ny, hjemmelsrunden 2026-12-24] Hjemmelen, hjemmelen for lokal forskrift eller lokal pris er rettet i hjemmelsrunden
            # (hjemmelsrunde/beslutninger.json). Den nye målingen (presisjon/maling-hjemmel.json) er gjort etter rettingen.
            "rettet_i_hjemmelsrunden": bool(r.get("rettet_i_hjemmelsrunden")),
            # [Ny, nivårunden 2026-12-24] Nivået, hjemmelen for lokal forskrift, lokalt skjønn, formål, resultat eller målgruppe er rettet i
            # nivårunden (nivarunde/beslutninger.json). Den nye målingen (presisjon/maling-niva.json) er gjort etter rettingen.
            "rettet_i_nivarunden": bool(r.get("rettet_i_nivarunden")),
            # [Ny, nivårunde 2 2026-12-25] Rettet i rettingsrunden i nivårunde 2 (nivarunde2/beslutninger.json), før den nye målingen.
            "rettet_i_nivarunde2": bool(r.get("rettet_i_nivarunde2")),
            "maling": forurensningsrunden(mid, kontroll6(mid, kontroll5(mid, malestatus(mid, maling, maling_hjemmel, r.get("hjemmel_usikker"), maling_niva,
                                                                            r.get("etter_nivamaling", ()), maling_niva2, bool(r.get("etter_niva2"))),
                                                                  maling_k5, r.get("etter_kontroll5", ())),
                                                  maling_k6, r.get("etter_kontroll6", ()), r.get("hjemmel_usikker")),
                                         maling_fmh, bool(r.get("rettet_i_forurensningsrunden"))),
            # [Ny, forurensningsrunden 2027-01-02] Kapittelhenvisningen til forurensningsforskriften er erstattet med paragrafer.
            "rettet_i_forurensningsrunden": bool(r.get("rettet_i_forurensningsrunden")),
            "hjemmel_usikker": r.get("hjemmel_usikker"),
            # [Ny, nivårunde 2 2026-12-25] Hjemmel utenfor korpuset som to juristagenter har kontrollert mot åpne kilder (presisjon/maling-hjemmel4.json).
            "hjemmel_kontrollert_apne_kilder": r.get("hjemmel_kontrollert_apne_kilder"),
            "klynger": [x["klynge"] for x in k.get("skjemaklynger", [])] + flytt_klynger.get(mid, []),
            "ytre_lister": k.get("ytre_lister", []),
            "ytre_navn": k.get("ytre_navn", {}),
            "merknader": merknader,
        })
    master_ider = {m["id"] for m in mastere}

    # Delte klynger: en master som er tatt ut, peker til masteren den hører under; uten en slik blir regelen «ikke tildelt» med grunnen.
    def remap(d):
        regler = []
        for rg in d["regler"]:
            nye, grunn = [], rg.get("grunn")
            for m in rg["mastere"]:
                f = fjernet.get(m)
                mal = f["under"] if f else m
                if mal and mal not in nye:
                    nye.append(mal)
                if f and not f["under"]:
                    grunn = f["grunn"]
            ny = {**rg, "mastere": nye}
            if not nye:
                ny["grunn"] = grunn
            regler.append(ny)
        return {**d, "regler": regler}
    # [Ny, skjemarunden] Rettingene i skjemarunde/regler.py overstyrer DELTE og rettelser.json for samme klynge. «@» er klyngens egen master
    # (eller tilleggstype) før skjemarunden. Målet kan også være en tilleggstype (tl-).
    klynge_mal = collections.defaultdict(list)
    for m in mastere:
        for k in m["klynger"]:
            klynge_mal[k].append(m["id"])
    for tid, klynger, _ in TILLEGG_HELE:
        for k in klynger:
            klynge_mal[k].append(tid)

    def los(k, d):
        regler = []
        for rg in d["regler"]:
            if "@" in rg["mastere"]:
                assert klynge_mal.get(k), f"{k}: «@» uten egen master"
            regler.append({**rg, "mastere": [x for m in rg["mastere"] for x in (klynge_mal[k] if m == "@" else [m])]})
        return {**d, "regler": regler}
    sr_delte = {k: los(k, d) for k, d in skjemarunden.DELTE.items()}
    delte = {k: remap(d) for k, d in {**DELTE, **rettelser.get("delte_klynger", {}), **sr_delte}.items()}
    tillegg_ider = {t[0] for t in TILLEGG_NAVN} | {TILLEGG_REST[0]} | {h[0] for h in TILLEGG_HELE}
    for k, d in delte.items():
        for rg in d["regler"]:
            for m in rg["mastere"]:
                assert m in master_ider or m in tillegg_ider, f"{k}: ukjent master {m}"
    for navn, liste in (("tillegg_regler", skjemarunden.TILLEGG_REGLER), ("uplassert_regler", skjemarunden.UPLASSERT_REGLER)):
        for rg in liste:
            for m in rg["mastere"]:
                assert m in master_ider or m in tillegg_ider, f"{navn}: ukjent master {m}"
    # En klynge som er delt, står ikke også som klynge på en master.
    for m in mastere:
        m["klynger"] = [k for k in dict.fromkeys(m["klynger"]) if k not in delte]

    # Tilleggstypene.
    tillegg = []
    for tid, tittel, rx in TILLEGG_NAVN:
        hele = next((h for h in TILLEGG_HELE if h[0] == tid), None)
        tillegg.append({"id": tid, "tittel": tittel, "lovpalagt": False, "merke": "ikke lovpålagt", "navn": rx,
                        "hele_klynger": hele[1] if hele else [], "merknader": []})
    tillegg.append({"id": TILLEGG_REST[0], "tittel": TILLEGG_REST[1], "lovpalagt": False, "merke": "ikke lovpålagt", "navn": None,
                    "hele_klynger": [], "merknader": ["Restgruppe: tilskudd i tilskuddsklyngene som ingen av de andre typene passer."]})
    for tid, klynger, meta in TILLEGG_HELE:
        if meta is None:
            continue
        tillegg.append({"id": tid, "tittel": meta[0], "lovpalagt": False, "merke": "ikke lovpålagt", "navn": None, "hele_klynger": klynger,
                        "merknader": [meta[1]]})

    # Handlinger der juristagenten har gitt en annen ansvarlig enn kommunen (regler per handling i regellaget, docs/40 §9).
    regler = json.loads((SKJEMA / "kommune_tjeneste" / "regler.json").read_text(encoding="utf-8"))["regler"]
    utelat_h = {}
    for rg in regler:
        if rg.get("handlinger") and rg.get("ansvarlig") not in (None, "utgiver", "kommunen"):
            for h in rg["handlinger"]:
                utelat_h[h] = f"Juristagenten: ansvarlig er {rg['ansvarlig']}, ikke kommunen (regel {rg['id']})."

    fasit = {
        "beskrivelse": "Lovpålagte kommunale mastertjenester og kommunenes tilleggstyper (docs/41). Masteren gjelder hele gruppen «kommunene» "
                       "(gjelder_forvaltningsniva = kommune). En kommune får egen instans bare der den har skjema, lokal forskrift eller et "
                       "registrert avvik. Lovpålagte tjenester har i prinsippet likt formål og resultat; det er vilkårene som varierer lokalt.",
        "generert_av": "data/fasit/tjenester/kommune-mastere/lag_kommune_mastere.py (ikke rediger fila for hånd: rett forarbeidet eller rettelser.json og kjør skriptet)",
        "annotert_av": "KI-agent (Claude) 2026-12-24, fra forarbeidet (forarbeid/notat.md). Hjemlene er lest i korpuset. Importeres som "
                       "«maskinelt_foreslatt», aldri som godkjent; juristrundens rettelser legges i rettelser.json.",
        "kornethetsregel": kand["kornethetsregel"],
        "format": {
            "mastere": "Én rad per master. gjenbruk = <fil>:<id> for en master som finnes fra før (den oppdateres med feltene her, ikke "
                       "hjemlene, som eies av den fila). pliktart: plikt (lovpålagt) eller kompetanse (kommunen velger om den har ordningen). "
                       "lokal_variasjon.niva: nasjonalt_lik, lokalt_skjonn, lokal_forskrift_mulig, lokal_forskrift_pakrevd. hjemler: {kilde, eid} "
                       "som finnes som node; hjemler_uloste: tekst som ikke kunne tolkes eller ikke finnes, vises som hull.",
            "tilleggstyper": "Kommunenes egne tilbud, gruppert på tvers av kommunene og merket «ikke lovpålagt». navn = mønster på skjemanavnet "
                             "innenfor tilskuddsklyngene; hele_klynger = klynger der alle skjema er typen.",
            "skjemaregler": "Hvordan et skjema tildeles en master eller en type (tildeling.py og Kommunemastere.cs, samme regel). Mønstrene er "
                            "regulære uttrykk uten skille mellom store og små bokstaver.",
            "presisjon": "Id-en i data/fasit/presisjon.json. Importen kobler skjemaene direkte bare når målingen er minst 0,9 med nedre "
                         "Wilson-grense minst 0,8; ellers blir koblingene forslag i handling_masterforslag.",
        },
        "presisjon": "kommunemaster-skjemakobling",
        "maling": None if not maling else {
            "beskrivelse": maling["beskrivelse"],
            "mastere": {navn: {**maling["mastere"]["dimensjoner"][d]["begge"], "a1": maling["mastere"]["dimensjoner"][d]["a1"]["presisjon"],
                               "a2": maling["mastere"]["dimensjoner"][d]["a2"]["presisjon"]} for navn, d in DIMENSJONER.items()},
            # [Ny, skjemarunden] Den uavhengige målingen etter skjemarunden (maling-skjema2.json) erstatter den første; den står som «skjema_for».
            "skjema": ({**maling_skjema2["begge"], "c1": maling_skjema2["c1"]["presisjon"], "c2": maling_skjema2["c2"]["presisjon"]} if maling_skjema2
                       else {**maling["skjema"]["begge"], "b1": maling["skjema"]["b1"]["presisjon"], "b2": maling["skjema"]["b2"]["presisjon"]}),
            "skjema_for": ({**maling["skjema"]["begge"], "b1": maling["skjema"]["b1"]["presisjon"], "b2": maling["skjema"]["b2"]["presisjon"]}
                           if maling_skjema2 else None),
            "fro_mastere": maling["mastere"]["fro"], "fro_skjema": maling_skjema2["fro"] if maling_skjema2 else maling["skjema"]["fro"],
        },
        "kilder": dict(sorted(kilder.items())),
        "mastere": mastere,
        "tilleggstyper": tillegg,
        "skjemaregler": {
            "delte_klynger": delte,
            "tillegg_klynger": TILLEGG_KLYNGER + sorted({k for t in tillegg for k in []}),
            "tillegg_til_master": rettelser.get("tillegg_til_master", []),
            "tillegg_utelat": TILLEGG_UTELAT,
            "fjernede_klynger": dict(sorted(fjernede_klynger.items())),
            "tillegg_rest": TILLEGG_REST[0],
            "ikke_tjeneste_klynger": IKKE_TJENESTE,
            "utelat_handlinger": dict(sorted(utelat_h.items())),
            "navn_utelat": skjemarunden.NAVN_UTELAT,
            "tillegg_regler": skjemarunden.TILLEGG_REGLER,
            "uplassert_regler": skjemarunden.UPLASSERT_REGLER,
        },
        "ikke_mastere": ikke_mastere,
        "uklarheter": rettelser.get("uklarheter", []) + skjemarunden.UKLARHETER,
    }

    # [Ny, hjemmelsrunden 2026-12-24] Den nye målingen av hjemmelen erstatter den gamle i maling.mastere.hjemmel; den gamle står som tidligere.
    if fasit["maling"] and maling_hjemmel:
        gammel = fasit["maling"]["mastere"]["hjemmel"]
        fasit["maling"]["mastere"]["hjemmel"] = {**maling_hjemmel["begge"], "a1": maling_hjemmel["a1"]["presisjon"],
                                                 "a2": maling_hjemmel["a2"]["presisjon"], "fro": maling_hjemmel["fro"],
                                                 "populasjon": maling_hjemmel["populasjon"], "dato": maling_hjemmel["dato"],
                                                 "beskrivelse": maling_hjemmel["beskrivelse"], "tidligere": {**gammel, "fro": maling["mastere"]["fro"],
                                                 "dato": "2026-12-24", "merknad": "Før hjemmelsrunden (60 av 166 lovpålagte)."}}
    # [Ny, nivårunden 2026-12-24] Den nye målingen av nivået og formål/resultat erstatter den gamle; den gamle står som tidligere.
    if fasit["maling"] and maling_niva:
        for navn in ("niva", "formal_resultat"):
            d = maling_niva["dimensjoner"][navn]
            gammel = fasit["maling"]["mastere"][navn]
            fasit["maling"]["mastere"][navn] = {**d["begge"], "c1": d["c1"]["presisjon"], "c2": d["c2"]["presisjon"], "fro": maling_niva["fro"],
                                                "populasjon": maling_niva["populasjon"], "dato": maling_niva["dato"],
                                                "beskrivelse": maling_niva["beskrivelse"], "tidligere": {**gammel, "fro": maling["mastere"]["fro"],
                                                "dato": "2026-12-24", "merknad": "Før nivårunden (60 av 166 lovpålagte)."}}
    # [Ny, nivårunde 2 2026-12-25] Den nye målingen av nivået erstatter målingen fra nivårunden; den står som tidligere.
    if fasit["maling"] and maling_niva2:
        d = maling_niva2["dimensjoner"]["niva"]
        gammel = fasit["maling"]["mastere"]["niva"]
        fasit["maling"]["mastere"]["niva"] = {**d["begge"], "d1": d["d1"]["presisjon"], "d2": d["d2"]["presisjon"], "fro": maling_niva2["fro"],
                                              "populasjon": maling_niva2["populasjon"], "dato": maling_niva2["dato"],
                                              "beskrivelse": maling_niva2["beskrivelse"],
                                              "tidligere": {k: v for k, v in gammel.items() if k != "tidligere"} | {"merknad": "Etter nivårunden, før nivårunde 2."}}
    # Tilskuddsklyngene fra forarbeidet: også t:-klynger med juristens art «tilskudd» som ingen master bruker.
    arter = collections.defaultdict(set)
    for rg in regler:
        if "-lenke-" in rg["id"]:
            continue
        for k in rg.get("klynger") or []:
            arter[k].add(rg.get("art"))
    brukt = ({k for m in mastere for k in m["klynger"]} | {k for t in tillegg for k in t["hele_klynger"]} | set(IKKE_TJENESTE)
             | set(fjernede_klynger) | set(delte))
    eiere = json.loads((SKJEMA / "forarbeid" / "kommune_tjeneste" / "eiere.json").read_text(encoding="utf-8"))
    t_klynger = sorted({s["klynge_id"] for s in eiere["skjema"] if s["klynge_id"].startswith("t:") and s["klynge_id"] not in brukt
                        and arter.get(s["klynge_id"]) == {"tilskudd"}})
    fasit["skjemaregler"]["tillegg_klynger"] = TILLEGG_KLYNGER + t_klynger

    # Tellingen: tildelingen av alle skjemaene.
    indeks = bygg_indeks(fasit)
    per_mal = collections.defaultdict(lambda: {"skjema": 0, "kommuner": set()})
    ikke = collections.Counter()
    ukjente = collections.Counter()
    for s in eiere["skjema"]:
        mal, regel, grunn = tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])
        for m in mal:
            per_mal[m]["skjema"] += 1
            per_mal[m]["kommuner"].add(s["aktor_id"])
        if not mal:
            ikke["ikke_tjeneste" if s["klynge_id"] in IKKE_TJENESTE else "handling_intern_eller_tatt_ut" if (regel or "").startswith("fjernet:")
                 else ("utelatt" if regel else "ikke_tildelt")] += 1
            ukjente[s["klynge_id"]] += 0 if regel else 1
    for m in mastere + tillegg:
        m["skjema"] = per_mal[m["id"]]["skjema"]
        m["kommuner_med_skjema"] = len(per_mal[m["id"]]["kommuner"])
    lovp = [m for m in mastere if m["lovpalagt"]]
    fasit["teller"] = {
        "kandidater": len(kand["kandidater"]),
        "lovpalagte_mastere": len(lovp),
        "kompetanse_mastere": sum(1 for m in mastere if m["pliktart"] == "kompetanse"),
        "ikke_mastere": dict(collections.Counter(m["pliktart"] for m in ikke_mastere)),
        "nye_fra_juristrunden": sum(1 for m in mastere if m["kilde_i_forarbeidet"] == "juristrunden"),
        "rettet_i_juristrunden": sum(1 for m in mastere if m["rettet_i_juristrunden"]),
        "rettet_etter_maling": sum(1 for m in mastere if m["rettet_etter_maling"]),
        "rettet_i_hjemmelsrunden": sum(1 for m in mastere if m["rettet_i_hjemmelsrunden"]),
        "hjemmel_sikker": sum(1 for m in mastere if (m["maling"] or {}).get("hjemmel", {}).get("status") == "sikker"),
        "rettet_i_nivarunden": sum(1 for m in mastere if m["rettet_i_nivarunden"]),
        "rettet_i_nivarunde2": sum(1 for m in mastere if m["rettet_i_nivarunde2"]),
        "niva_sikker": sum(1 for m in mastere if (m["maling"] or {}).get("niva", {}).get("status") == "sikker"),
        "formal_resultat_sikker": sum(1 for m in mastere if (m["maling"] or {}).get("formal_resultat", {}).get("status") == "sikker"),
        "lovpalagte_per_myndighetskilde": dict(collections.Counter(m["myndighetskilde"] for m in lovp)),
        "lovpalagte_med_lokal_pris": sum(1 for m in lovp if m["lokal_pris"]),
        "lovpalagte_styres_av_lokal_plan": sum(1 for m in lovp if m["lokal_variasjon"]["styres_av_lokal_plan"]),
        "lovpalagte_per_niva": dict(collections.Counter(m["lokal_variasjon"]["niva"] for m in lovp)),
        "gjenbrukte_mastere": sum(1 for m in mastere if m["gjenbruk"]),
        "tilleggstyper": len(tillegg),
        "skjema_totalt": len(eiere["skjema"]),
        "skjema_til_lovpalagt_eller_kompetanse": sum(1 for s in eiere["skjema"] if any(x in master_ider for x in tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])[0])),
        "skjema_til_tillegg": sum(1 for s in eiere["skjema"] if any(x.startswith("tl-") for x in tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])[0])),
        "skjema_ikke_tildelt": dict(ikke),
        "lovpalagte_med_skjema": sum(1 for m in lovp if m["kommuner_med_skjema"] > 0),
        "hjemler_med_node": sum(len(m["hjemler"]) for m in mastere),
        "hjemler_uloste": sum(len(m["hjemler_uloste"]) for m in mastere),
    }
    # Eksempler for testen som sjekker at C#-tildelingen (Kommunemastere.cs) gir samme svar som tildeling.py
    # delte klyngene og tilskuddsklyngene (hvert 50. skjema, og hvert 4. i de delte klyngene og tilskuddsklyngene).
    spesielle = set(fasit["skjemaregler"]["delte_klynger"]) | set(fasit["skjemaregler"]["tillegg_klynger"])
    eksempler = []
    for i, s in enumerate(sorted(eiere["skjema"], key=lambda x: x["handling_id"])):
        mal, regel, _ = tildel(indeks, s["handling_id"], s["navn"], s["klynge_id"])
        # [Ny, skjemarunden] også hvert annet skjema som treffer de nye regeltypene.
        nye = (regel or "").startswith(("navn-utelat:", "tillegg-regel:", "uplassert:"))
        if i % 50 == 0 or (s["klynge_id"] in spesielle and i % 4 == 0) or (nye and i % 2 == 0):
            eksempler.append({"handling_id": s["handling_id"], "navn": s["navn"], "klynge": s["klynge_id"], "mal": mal, "regel": regel})
    (MAPPE / "tildeling-eksempler.json").write_text(json.dumps({"beskrivelse": "Laget av lag_kommune_mastere.py. Testen "
        "KommunemasterTests.Tildelingen_er_lik_i_csharp_og_python sjekker at Kommunemastere.cs gir samme mål og regel.", "eksempler": eksempler},
        ensure_ascii=False, separators=(",", ":")).replace("},{", "},\n{") + "\n", encoding="utf-8")
    fasit["teller"]["storste_ikke_plasserte_klynger"] = dict(ukjente.most_common(15))
    UT.write_text(json.dumps(fasit, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(fasit["teller"], ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()

"""Kobler biblioteket over lokale regler fra kommunenes egne nettsider til kommunemasterne og skriver avviksfila (docs/41 §6).

  python lag_avvik.py <sti til lfx-lokale-regler.json>   (runde 1: lf-lokale-forskrifter.json)

Biblioteket er laget av en skrapeagent fra kommunenes egne sider, uten lovdata.no (forarbeid 2026-12-24). Bare metadata brukes og skrives:
tittel, dato, kildetype, hjemmel, tjenesteområde og kilde-URL. Tekstene publiseres ikke.

Skriver:
- avvik/lokale-regler.json: avvikene i formatet POST /api/kommunetjenester/avvik leser (KommuneAvvikFil), ett per post og master;
- avvik/lokale-regler-oversikt.json: alle postene (også de uten master) med koblingen og grunnen, for nettsiden.

Koblingen er bare regler, ingen KI (prosjekteierens bindende rammer 2026-12-24):
1. Hjemmelen i posten mot masterens hjemmel for lokal forskrift (gebyrregulativ: mot hjemmelen for lokal pris). Treffer hjemmelen flere
   mastere, avgjør tittelregelen; ellers kobles posten ikke. Hjemler merket «[utledet]» er utledet fra tittelen og er svakere, og regelen
   sier det.
2. Ellers tjenesteområdet og tittelen (TITTELREGLER under).
3. Gebyrregulativ går bare til mastere med fasetten lokal_pris, aldri til variasjonsnivået. Andre poster går ikke til en master som er
   «nasjonalt lik»; de telles som mulig nivåfeil i uklarhetene.
Alle avvik er «maskinelt foreslått» og vises som «mulig lokal regel». Skriptet ser ikke om regelen er opphevet («gyldighet ikke kontrollert»).

[Ny, runde 2 2026-12-25] Runde 2 av biblioteket (lfx-lokale-regler.json, 6 219 poster) har også poster fra 63 interkommunale selskaper (IKS),
koblet til eierkommunene. Formatet er det samme, med `kilde_eier`, `iks`, `iks_kobling` og `hjemmel_status` (lest/utledet) i tillegg:
- **Nøklene beholdes.** Avvik-id-en er <post-id i runde 1>:<master> når samme dokument finnes i runde 2 (samme id, eller samme kommune, URL
  og Lovdata-id, også blant de sammenslåtte URL-ene). Nøklene fra runde 1 står i avvik/runde1-nokler.json. Importkilden er fortsatt
  KILDE under, så importen gir oppdatert/uendret for dem, og et avvik fra runde 1 som ikke lenger er i fila, blir historisk.
- **IKS:** avviket ligger på eierkommunen, og merknaden og oversikten sier at kilden er selskapet (navn og organisasjonsnummer).
- **Hjemmel lest fra dokumentet** vurderes på nytt (`vurder_hjemmel`): en hjemmel fra et definisjonsavsnitt («som med hjemmel i pbl § 27-1
  har krevd tilknyttet»), en intern henvisning («forskrifta § 6-2»), en tabellinje eller klageavsnitt er «lest, usikker» og teller ikke
  som lest.
- **Sikker** settes per kriterium fra målingene i presisjon/maling-lokale-r2.json (KRITERIER under): to juristagenter, riktig = begge sier
  riktig om (a) reell lokal regel og (b) koblingen, terskel 0,9 og nedre Wilson 95 % 0,8.

[ENDRET, prosjekteierens avgjørelse 2026-12-25] **IKS-postene vises bare som kilde.** Postene fra interkommunale selskaper målte 0,38 (23 av
60, (a) og (b)) og kobles ikke lenger til en master: de gir ingen avvik, og importen gjør de 616 avvikene fra runde 2 historiske. Oversikten har
postene med `mastere = []` og grunnen, og `iks_kilder` med selskapets navn, organisasjonsnummer, lenke (domenet), antall dokumenter og
eierkommunene. Nettsiden viser selskapene som kilde på kommunesiden, uten kobling til en tjeneste.

[Ny, runde 3 2026-12-25] Feilkoblingene juristene fant i nivårunde 2, og mønstrene fra en gjennomlesning av de koblede postene og et tilfeldig
utvalg av de ukoblede, er rettet som mønstre i reglene, ikke post for post (docs/41 §6.4). Hver regel har kilden ved seg (korpuset eller
kommunens egen side). Kort fortalt:
- nye tittelregler: vinterfrist for oppmålingsforretning (fire matrikkelmastere), olje- og fettholdig avløpsvann, skolereglar, åpning av jakt og
  minsteareal (vald og fellingstillatelse), skjenketid også for en enkelt anledning, SFO-priser, gebyr for handel med fyrverkeri, boligsone;
- ordgrenser og nynorsk: «elg», «hjort», «bygge», «vass», «barnehag», «skulefritidsordning», «kloakk»;
- sider som ikke er regler (IKKE_REGEL_R3): informasjon om gebyr og faktura, saksdokumenter, «priser» som utmerkelse, støtte til gebyr og
  sider om miljø, kosthold, IKT, utleie og utvalg;
- hjemmelen alene kobler bare med paragraf og lest fra dokumentet; peker tittelen et annet sted, avgjør tittelen;
- avvikstypen står per master i oversikten (`typer`), så en gebyrforskrift vises som lokal pris og ikke som lokal forskrift; nedsatt
  konsesjonsgrense er statlig forskrift (type «annet»);
- titler med navn på en privatperson kobles ikke og har `publiseres = false`.
Målingen av runde 3 (presisjon/maling-lokale-r3.json) er gjort av to juristagenter som ikke så rettingene.
"""
import collections
import datetime
import json
import re
import sys
import urllib.parse as up
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parent / "kommune-mastere.json"
UT = MAPPE / "avvik"
# Idempotensnøkkelen i basen er avvik:<KILDE>:<avvik-id>. Den endres ikke i runde 2: med en ny kilde ville avvikene fra runde 1 ligge igjen
# som gjeldende ved siden av de nye (importen gjør bare avvik fra samme kilde historiske).
KILDE = "lokale-regler-2026-12-24"
RUNDE1 = UT / "runde1-nokler.json"
MALING_R2 = MAPPE / "presisjon" / "maling-lokale-r2.json"
# [Ny, runde 3 2026-12-25] Målingen etter rettingen av koblingsreglene: delmengden «sikre» må holde terskelen for at «sikker» skal stå.
MALING_R3 = MAPPE / "presisjon" / "maling-lokale-r3.json"
# [Ny, runde 4 2027-01-01] Målingen etter rettingene og kildekontrollen i runde 4 (nye frø, nye juristagenter). Den gjelder foran runde 3:
# holder ikke delmengden «sikre» terskelen her, står ingen post som sikker.
MALING_R4 = MAPPE / "presisjon" / "maling-lokale-r4.json"
# [Ny, runde 5 2027-01-02] Målingen etter rettingene og den forsiktige koblingen i runde 5. Den siste målingen avgjør: holder de sikre
# terskelen der, står postene i det sikre kriteriet som sikre igjen; ellers står ingen som sikker.
MALING_R5 = MAPPE / "presisjon" / "maling-lokale-r5.json"

TYPE = {"forskrift": "lokal_forskrift", "gebyrregulativ": "egenbetaling", "vedtekt": "egne_vilkar", "retningslinje": "egne_vilkar",
        "tjenestebeskrivelse med hjemmel": "egne_vilkar"}

# Lovene slik kommunene skriver dem (kortnavn eller «lov <dato> nr. <n>»), til kilden i fasitfila.
LOVER = [
    (r"opplærings?lova|opplæringslov|lov (av )?9\. juni 2023 nr\.? ?30", "lov-2023-06-09-30"),
    (r"barnehagelov|lov (av )?17\. juni 2005 nr\.? ?64", "lov-2005-06-17-64"),
    (r"forurensningslov|forureiningslov|lov (av )?13\. mars 1981 nr\.? ?6\b", "lov-1981-03-13-6"),
    (r"vass- og avløpsanleggslov|vann- og avløpsanleggslov|kommunale vass- og avløpsanlegg|kommunale vann- og avløpsanlegg", "lov-2025-06-06-26"),
    (r"forurensningsforskrift|forureiningsforskrift", "forskrift-2024-12-20-3400"),
    (r"brann- og eksplosjonsvernlov|vern mot brann, eksplosjon", "lov-2002-06-14-20"),
    (r"plan- og bygningslov|plan- og bygningslova|planlegging og byggesaksbehandling", "lov-2008-06-27-71"),
    (r"matrikkellov|matrikkellova|eigedomsregistrering|eiendomsregistrering", "lov-2005-06-17-101"),
    (r"eierseksjonslov|eigarseksjonslov", "lov-2017-06-16-65"),
    (r"havne- og farvannslov|hamne- og farvasslov", "lov-2019-06-21-70"),
    (r"motorferdsellov|motorferdsel i utmark", "lov-1977-06-10-82"),
    (r"alkohollov", "lov-1989-06-02-27"),
    (r"serveringslov", "lov-1997-06-13-55"),
    (r"eigedomsskattelov|eiendomsskattelov", "lov-1975-06-06-29"),
    (r"(?<!industri)konsesjonslov", "lov-2003-11-28-98"),
    (r"helse- og omsorgstjenestelov|kommunale helse- og omsorgstjenester", "lov-2011-06-24-30"),
    (r"vegtrafikklov", "lov-1965-06-18-4"),
    (r"viltlov|jakt, fangst og felling", "lov-2025-06-20-102"),
]
PARAGRAF = re.compile(r"§+\s*(\d+(?:-\d+)?\s?[a-z]?)\b", re.IGNORECASE)

# Tittelregler: (kildetyper, regex på tittelen, mastere). Første treff vinner. Bare klare ord; et vagt ord gir ingen kobling.
ALLE = set(TYPE)
IKKE_GEBYR = ALLE - {"gebyrregulativ"}
GEBYR = {"gebyrregulativ"}
# [Ny, runde 3 2026-12-25] Mønstre fra juristene i nivårunde 2 og en gjennomlesning av 1 500 av de 2 063 koblede postene og et tilfeldig utvalg av
# de ukoblede (docs/41 §6.4). Kildene for hver regel står ved regelen; korpuset er lest med SELECT i den delte basen, aldri lovdata.no.
# Unntak fra tidsfristen for oppmålingsforretning om vinteren: matrikkelforskriften § 18 tredje ledd tredje punktum («Kommunestyret selv kan i
# forskrift vedta at fristen ikke løper i en bestemt tid om vinteren»). Det er en lokal forskrift for alle fire masterne med den hjemmelen, ikke
# et gebyr (Hamarøy, Nannestad og Vestre Slidre var typet som egenbetaling på deling; Gran og Vardø var ikke koblet).
VINTERFRIST = re.compile(r"tidsfrist|unntak fr[aå] (?:tids)?frist|vinter\w*.*(?:oppmåling|matrikkel)|(?:oppmåling|matrikkel)\w*.*vinter", re.IGNORECASE)
MATRIKKEL_FRIST = ["matr-deling", "matr-arealoverforing", "matr-grensejustering", "matr-klarlegging"]
# Skolereglar: opplæringslova § 10-7 første og andre ledd (forskrift om skolereglar, tiltak ved brot), hjemmelen for lokal forskrift på
# skole-bortvising. Over 30 skolereglar var ukoblet (hjemmelen utan paragraf traff alle masterane etter opplæringslova) eller gjekk til SFO
# (Frogn). Gjeld ikkje vaksenopplæringa, den vidaregåande skolen (fylkeskommunen) eller SFO.
SKOLEREGLER = re.compile(r"^(?!.*vaksen|.*voksen|.*videregående|.*vidaregåande)(?!(?!.*skolene|.*skulane).*(?:\bsfo\b|skolefritid|skulefritid)).*(?:skolereg|skulereg|ordensreg|ordensreglar|skoledemokrati|skuledemokrati)", re.IGNORECASE)
# Hjortevilt: forskrift om forvaltning av hjortevilt § 5 (forskrift om åpning av jakt) og § 6 (minsteareal i forskrift), hjemmelen for lokal
# forskrift på både vald og fellingstillatelse. «elg» og «hjort» med ordgrense: Helgeland og Helgeroa er ikke hjortevilt (Larvik
# parkering, forliksråd og PPT på Helgeland gikk til fellingstillatelse).
HJORTEVILT = re.compile(r"(?:åpning|opning|adgang|tilgang)\w* (?:av |til |for )?(?:\w+ )?(?:jakt|hjortejakt)|minsteareal|hjorteviltforskrift|"
                        r"jakt (?:etter|på) (?:elg|hjort|rådyr)|\belgjakt|\bhjortejakt", re.IGNORECASE)
BARE_BEVER_GAAS = re.compile(r"^(?!.*\b(?:elg|hjort|rådyr|hjortevilt)).*(?:bever|grågås|gås\b)", re.IGNORECASE)
# Olje- og fettholdig avløpsvann og påslipp: forskrift om kommunens myndighet etter forurensningsloven § 7 bokstav e (forurensningsforskriften
# § 15-6) og bokstav f (§ 15A-4 om påslipp). 0 poster før; Ringsaker og Orkland gikk til utslippstillatelse, 14 kommuner var ukoblet.
OLJEHOLDIG = re.compile(r"oljeholdig|oljehaldig|fettholdig|feitthaldig|feittholdig|olje- og|olje-/|fettutskil|feittutskil|oljeutskil|påslipp|påslepp",
                        re.IGNORECASE)
# Skjenketider: alkoholloven § 4-4 andre ledd gir kommunen forskrift om skjenketid for alle skjenkebevillinger, også for en enkelt anledning
# (masteren alk-enkelt har samme hjemmel). Bare forskrifter; retningslinjene gjelder ofte bare de alminnelige bevillingene.
# [ENDRET, etter målingen av runde 4 2027-01-01; teller ikke i målingen] Også «salg av alkoholholdig drikke …, samt åpnings- og skjenketider»
# (Modum i utvalget «alle»: alk-salg manglet).
SALG_OG_SKJENK = (r"salgs-,? (?:og )?skjenke|sals-,? (?:og )?skjenke|salg og skjenk|sal og skjenk|salgs- og skjenkjetid|alkoholpolitisk|"
                  r"\bsa(?:lg|l) av alkohol\w*.*skjenk")
# [Ny, etter målingen av runde 4 2027-01-01; teller ikke i målingen] En alkoholforskrift som også fastsetter åpningstider for serveringssteder
# (serveringsloven § 15), gjelder også serveringsbevillingen (Moss og Stad i utvalget «sikre»).
SERVERING_I_ALKOHOLFORSKRIFT = re.compile(r"(?:åpnings|opnings)\w*.*servering|servering\w*.*(?:åpnings|opnings)tid|"
                                          r"skjenke-, servering", re.IGNORECASE)
FORSKRIFT = {"forskrift"}
RENOVASJON_OG_SLAM = (r"(?:\bslam|septik).*(?:renovasjon|avfall)|(?:renovasjon|avfall|\bavfalls-).*(?:\bslam|septik)")
TITTELREGLER = [
    (IKKE_GEBYR, VINTERFRIST.pattern, MATRIKKEL_FRIST),
    (ALLE, r"\bbål|brenning|brenne", ["brann-bal"]),
    # [ENDRET, runde 3] Bare avfyring; handel med fyrverkeri har egen master og gebyrregel under.
    (IKKE_GEBYR, r"fyrverkeri", ["brann-fyrverkeri-avfyring"]),
    (IKKE_GEBYR, SKOLEREGLER.pattern, ["skole-bortvising"]),
    (IKKE_GEBYR, r"skolekrets|skulekrins|skolekrins|skoletilhørighet|skuletilhøyrsle|opptaksområde|skolegrense", ["skole-plass"]),
    (IKKE_GEBYR, r"skolefritidsordning|skulefritidsordning|\bsfo\b|\baks\b|aktivitetsskolen", ["skole-sfo"]),
    (IKKE_GEBYR, r"kulturskole|kulturskule", ["skole-kulturskole"]),
    (IKKE_GEBYR, r"permisjon.*(skole|skule|elev|opplæring)|(elev|skole|skule).*permisjon", ["skole-permisjon"]),
    (IKKE_GEBYR, r"skoleskyss|skuleskyss|farlig skoleveg|farleg skuleveg", ["skole-skyss"]),
    # [Ny, målingen av runde 2 2026-12-25] Satser for tilskudd til private barnehager er finansieringen, ikke barnehageplassen (Hol).
    # [ENDRET, runde 3] Retningslinjer for likebehandling av kommunale og private barnehager er finansieringen (forskrift om tilskudd til
    # private barnehager § 1 første ledd), ikke opptak. Vedtekter for private barnehager er opptak og går fortsatt til barnehageplass.
    (IKKE_GEBYR, r"(tilskudd|tilskot).*barnehag|barnehag.*(tilskudd|tilskot)|likebehandling.*barnehag", ["bhg-tilskudd-private"]),
    # [ENDRET, runde 3] «barnehag» fanger også nynorsk «barnehagar» (Herøy i Møre og Romsdal var ukoblet).
    (IKKE_GEBYR, r"barnehag", ["bhg-plass"]),
    # [ENDRET, runde 3] Langtidsopphold og tildeling av sykehjemsplass (helse- og omsorgstjenesteloven § 3-2 a andre ledd), ikke enhver side
    # om et sykehjem (kontaktutvalget, «Karlsøy sykehjem»).
    (IKKE_GEBYR, r"langtidsopphold|langtidsplass|(?:tildeling|kriterier|rett til|venteliste).*(?:sykehjem|sjukeheim)|(?:sykehjem|sjukeheim)s?plass",
     ["ho-langtid"]),
    # [ENDRET, målingen av runde 2 2026-12-25] En forskrift om salgstider gjelder salg, ikke skjenking (Lillestrøm); bare en felles
    # forskrift eller plan for salg og skjenking går til begge. [ENDRET, runde 3] En forskrift om skjenketid gjelder også skjenking for en
    # enkelt anledning (alkoholloven § 4-4 andre ledd).
    (FORSKRIFT, SALG_OG_SKJENK, ["alk-salg", "alk-skjenk", "alk-enkelt"]),
    (IKKE_GEBYR, SALG_OG_SKJENK, ["alk-salg", "alk-skjenk"]),
    (IKKE_GEBYR, r"salgstid|salstid", ["alk-salg"]),
    (FORSKRIFT, r"skjenk", ["alk-skjenk", "alk-enkelt"]),
    (IKKE_GEBYR, r"skjenk", ["alk-skjenk"]),
    (IKKE_GEBYR, r"åpningstid.*servering|opningstid.*servering|serveringsstad|serveringssted", ["serv-bevilling"]),
    # [ENDRET, målingen av runde 2 2026-12-25] Masteren er dispensasjonen. En løypeforskrift (motorferdselloven § 4 a) eller en forskrift om
    # motorferdsel på vassdrag regulerer ikke dispensasjonen (Skjervøy, Alta, Røyrvik); snøskuterløyper står på uklarhetslista som egen master.
    (IKKE_GEBYR, r"dispensasjon.*(motorferdsel|snøskuter|snøscooter)|(motorferdsel|snøskuter|snøscooter).*dispensasjon|"
                 r"retningslinjer.*motorferdsel|motorferdsel.*retningslinjer", ["motorferdsel"]),
    # [ENDRET, runde 3] Boligsone er beboerparkering (Larvik: «boligesone parkering i Stavern og Helgeroa» gikk til fellingstillatelse).
    (IKKE_GEBYR, r"beboerparkering|bebuarparkering|boligs?one ?parkering|boligesone", ["park-beboer"]),
    (IKKE_GEBYR, r"adressering|adresse|vegnavn|vegnamn|gatenavn", ["matr-adresse"]),
    (IKKE_GEBYR, r"konsesjonsfrihet|konsesjonsgrense|nedsatt konsesjon|boplikt|buplikt", ["lb-konsesjon"]),
    (IKKE_GEBYR, r"viltfond", ["vilt-fond"]),
    # [ENDRET, runde 3] Forskrift om åpning av jakt og minsteareal går til både vald og fellingstillatelse (hjorteviltforskriften §§ 5 og 6);
    # andre regler om hjortevilt (retningslinjer, bestandsmål) bare til fellingstillatelsen. Ordgrense på elg og hjort; bever er ikke hjortevilt.
    (FORSKRIFT, HJORTEVILT.pattern, ["vilt-vald", "vilt-fellingstillatelse"]),
    (IKKE_GEBYR, r"hjortevilt|\belg\b|\belgjakt|\bhjort|\brådyr|minsteareal|fellingskvote", ["vilt-fellingstillatelse"]),
    (IKKE_GEBYR, r"spesielle miljøtiltak|\bsmil\b", ["lb-smil"]),
    (IKKE_GEBYR, r"nærings- og miljøtiltak i skog|\bnmsk\b", ["lb-nmsk"]),
    # [ENDRET, runde 3] Bare vedtekter, takseringsregler og nemnder (eigedomsskattelova § 10), ikke enhver side om eiendomsskatt.
    (IKKE_GEBYR, r"(?:ettergiv|ettergjev).*(?:eiendomsskatt|eigedomsskatt)|(?:eiendomsskatt|eigedomsskatt).*(?:ettergiv|ettergjev)", ["eskatt-ettergivelse"]),
    (IKKE_GEBYR, r"(?:eiendomsskatt|eigedomsskatt)\w*.*(?:vedtekt|takst|takser|nemnd|nemd|forskrift|retningslin|reglement|rammer)|"
                 r"(?:vedtekt|takst|takser|nemnd|nemd|forskrift|retningslin|reglement|rammer)\w*.*(?:eiendomsskatt|eigedomsskatt)|"
                 r"eiendomsskatte?(?:vedtekt|takst)|eigedomsskatte?(?:vedtekt|takst)", ["eskatt-klage"]),
    # [ENDRET, etter den uavhengige målingen 2026-12-25] Tømming av avløpsanlegg og tette tanker er slamtømming (Rakkestad og Voss gikk til
    # vann og avløp). Rettet etter målingen og ikke målt på nytt.
    # [Ny, runde 4 2026-12-26] En felles forskrift for renovasjon og slam gjelder begge ordningene (forurensningsloven § 30 og § 26 fjerde ledd);
    # «Forskrift for renovasjon og slamtømming» (Storfjord) og «… for slam og renovasjon av husholdningsavfall» (Hadsel) gikk bare til slam.
    (IKKE_GEBYR, RENOVASJON_OG_SLAM, ["renovasjon", "avl-slam"]),
    (IKKE_GEBYR, r"slam|septik|tømming av (?:private? )?avløpsanlegg|tømming (?:og|av|for)[^.]{0,40}avløpsanlegg|tette tank", ["avl-slam"]),
    # [Ny, runde 3] Står foran utslipp: påslipp av olje- og fettholdig avløpsvann er en egen master.
    (IKKE_GEBYR, OLJEHOLDIG.pattern, ["avl-oljeholdig"]),
    (IKKE_GEBYR, r"utslipp|utslepp|separat|mindre avløp|private avløp|spredt avløp|spreidd avløp", ["avl-utslipp"]),
    (IKKE_GEBYR, r"oljetank|nedgravde (olje|tank)", ["oljetank"]),
    (IKKE_GEBYR, r"renovasjon|avfall|husholdningsavfall|hushaldsavfall", ["renovasjon"]),
    (IKKE_GEBYR, r"vann og avløp|vatn og avløp|vass- og avløp|vann- og avløp|abonnementsvilkår|sanitærreglement|\bva-", ["va-tilknytning"]),
    (IKKE_GEBYR, r"feiing|\bfeie|tilsyn med fyring", ["brann-feiing"]),
    # [ENDRET, runde 3] Bare forskrifter om ferdsel og bruk av sjøområdet (havne- og farvannsloven § 8 første ledd og § 9 første ledd). Leie av
    # båtplass, reglement for drift av havna og vedtekter for et havnevesen er ikke regler for tillatelse til tiltak i sjø.
    (IKKE_GEBYR, r"(?:fartsgrense|ferdsel)\w*.*\b(?:sjø|sjøområde|farvann|farvatn|hamn|havn|fjord)|oppankring|ankring|snøtømming", ["havn-tiltak"]),
    # Gebyrregulativ: bare til mastere med lokal_pris. En samletittel kan gi flere.
    # [ENDRET, runde 3] «\bbygge» med ordgrense: «brannforebyggende» er ikke byggesak (Bergen, Hol).
    # [Ny, etter målingen av runde 4 2027-01-01; teller ikke i målingen] «Gebyr etter plan- og bygningsloven» og «plan, byggesak og …» gjelder
    # både byggesak og private planforslag (Meråker, Orkland, Jevnaker, Tvedestrand, Nordre Follo i målingen).
    (GEBYR, r"^(?!.*(?:byggesaksdel|planbehandling)).*(?:plan- og bygningslov|plan,? byggesak|plan, bygg|plan- og bygg|plan og bygg)",
     ["pbl-tillatelse", "pbl-privat-plan"]),
    (GEBYR, r"byggesak|plan- og bygg|plan, bygg|\bbygge", ["pbl-tillatelse"]),
    # [ENDRET, runde 4 2026-12-26] Et gebyrregulativ etter matrikkellova gjelder alle de fire matrikkelmasterne med lokal pris etter
    # matrikkellova § 32 (deling, arealoverføring, grensejustering, klarlegging), ikke bare deling (Volda i gjennomgangen).
    (GEBYR, r"oppmåling|matrikkel|delesak|kart- og oppmåling|geodata", MATRIKKEL_FRIST),
    (GEBYR, r"seksjonering|eierseksjon|eigarseksjon", ["seksjonering"]),
    (GEBYR, r"reguleringsplan|private plan|planforslag|plansak", ["pbl-privat-plan"]),
    # [Ny, målingen 2026-12-24] Gebyr for saksbehandling, kontroll og tilsyn med private (mindre) avløpsanlegg er prisen for utslippstillatelsen,
    # ikke for tilknytning til kommunalt vann og avløp (Gol og Stange i utvalget). Står foran slam og vann.
    # [ENDRET, runde 3] Også «utslepp», «spredt/spreidd avløp» og utslipp av sanitært avløpsvann (Fyresdal, Våler, Vardø, Askøy gikk til vann).
    (GEBYR, r"(saksbehandling|kontroll|tilsyn).*avløpsanlegg|utslipp|utslepp|utsleppsløyve|private? avløp|mindre avløp|separate? avløp|"
            r"spredt avløp|spreidd avløp", ["avl-utslipp"]),
    # [Ny, runde 5 2027-01-02] Et samleregulativ for vann, avløp og slam gjelder både tilknytning og abonnement og slamtømming (Fauske i målingen
    # av runde 4: bare slam var koblet).
    (GEBYR, r"(?:vann|vatn)\w*[-,\s]*(?:og\s+)?avløp\w*[-,\s]*(?:og\s+)?slam|slam\w*[-,\s]*(?:og\s+)?(?:vann|vatn)\w*[-,\s]*(?:og\s+)?avløp",
     ["va-tilknytning", "avl-slam"]),
    (GEBYR, RENOVASJON_OG_SLAM, ["renovasjon", "avl-slam"]),
    (GEBYR, r"slam|septik|tømming av (?:private? )?avløpsanlegg|tømming (?:og|av|for)[^.]{0,40}avløpsanlegg|tette tank", ["avl-slam"]),
    (GEBYR, r"renovasjon|avfall", ["renovasjon"]),
    (GEBYR, r"feiing|\bfeie|tilsyn med fyring", ["brann-feiing"]),
    # [Ny, runde 3] Foreldrebetaling i SFO: opplæringslova § 4-5 første ledd siste punktum og sjette ledd (lokal pris på skole-sfo).
    (GEBYR, r"skolefritid|skulefritid|\bsfo\b|\baks\b", ["skole-sfo"]),
    # [Ny, runde 3] Gebyr for søknad om handel med fyrverkeri (lokal pris på brann-fyrverkeri-handel; Porsgrunn, Orkland, Østre Toten).
    (GEBYR, r"(?:handel|salg|utsalg|oppbevaring)\w*.*fyrverkeri|fyrverkeri.*(?:handel|salg\b|utsalg)", ["brann-fyrverkeri-handel"]),
    # [ENDRET, runde 3] «\bvass» med ordgrense: «farvassavgift» er ikke vann (Hareid). Kloakk er avløp (Gol).
    (GEBYR, r"\bvann|\bvatn|avløp|\bva\b|\bvass|\bkloakk", ["va-tilknytning"]),
    # [ENDRET, runde 2 2026-12-25] Bare gebyr for saksbehandling av tiltak i sjø. Kaiavgift, anløpsavgift og havnas prislister er vederlag for
    # bruk av havna (ofte kommersielle priser fra et havne-IKS, kontrollen av runde 2), ikke prisen for tillatelsen.
    (GEBYR, r"(saksbehandling|sakshandsaming|søknad|tiltak).*(sjø|havn|hamn|farvann|farvatn)|havne- og farvannslov|hamne- og farvasslov", ["havn-tiltak"]),
]
# [Ny, runde 2 2026-12-25] Prislister for næringskunder er ikke kommunens renovasjon av husholdningsavfall (kontrollen av runde 2).
IKKE_REGEL = re.compile(r"næringsavfall|næringskund|næringsliv|bedriftskund|for bedrifter|containerleie|kanselleringsgebyr", re.IGNORECASE)
# [Ny, runde 3 2026-12-25] Sider som ikke er en regel: informasjon om faktura og gebyr, spørsmål og svar, budsjett og selvkost, forklaringer og
# eksempler (samlegebyr-sidene ga tre avvik hver); saksdokumenter og prosess (forslag, høring, revisjon, anmodning, svar, vedtak om oppheving);
# priser i betydningen pris og statistikk (byggeskikkpris, kulturpris, boligpriser); støtte til gebyr og nyheter om gebyr. Rekkefølgen er uten
# betydning; første treff gir grunnen.
IKKE_REGEL_R3 = [
    ("informasjonsside om gebyr eller faktura, ikke selve regelen", re.compile(
        r"faktura|fakturer|forfall|ofte stilte|spørsmål og svar|spørsmål fra|vanlege spørsmål|vanlige spørsmål|utfyllende svar|"
        r"kva er inkludert|hva er inkludert|hva betaler|kva betalar|forklaring|derfor øker|slik endr|eksempel på|eksempler på|^(?:veiledning|rettleiing)|og rettleiing|"
        r"budsjettnotat|budsjettforslag|selvkostmodell|sjølvkost va|selvkost va|beregningsgrunnlag|berekningsgrunnlag|grunnlag kommunale|politisk vedtak|gå til oversikt|om fritak fra|"
        r"^(?!forskrift)\w*\s*kommentar(?:er|ar)? (?:til|og)|økonomi og kommunale|eiendomsskatt og kommunale|gebyrutvikling|gebyrutiklinga|viktig om nye|"
        r"oversikt over endringer|gebyrgrunnlag|^beregning av|^økonomi,|eiendomsutvikler|entreprenør", re.IGNORECASE)),
    ("saksdokument eller prosess (forslag, høring, revisjon, anmodning, svar), ikke en vedtatt regel", re.compile(
        r"(?<!plan)(?<!plan-)forslag(?:et)?\b|endringsforslag|høring|høyring|revidering|revisjon av|vedlikehold av|innledning til sak|tilråding|"
        r"anmodning|direktoratets svar|\bsvar på|oppheving|opphevelse|ønske om|utarbeidelse av|utarbeiding av|følgeskriv|\bnotat\b|saksframlegg|saksfremlegg|"
        r"dokument nr\.", re.IGNORECASE)),
    ("pris i betydningen utmerkelse eller statistikk, ikke en betalingssats", re.compile(
        r"byggeskikkpris|kulturpris|innsatspris|lovpris|boligpris|tomtepris|bolystpris|\bprisvinn", re.IGNORECASE)),
    ("støtte til gebyr eller nyhet om gebyr, ikke gebyrsatsen", re.compile(
        r"(?:tilskudd|tilskot|støtte|refusjon)\w*.*gebyr|gebyr\w*.*(?:tilskudd|tilskot|støtte|refusjon)|lavere satser|pengene kommer", re.IGNORECASE)),
    ("ingen kommunal tjenesteregel (miljø, kosthold, IKT, utleie, utvalg)", re.compile(
        r"psykososial|mobbing|krenk|mat og måltid|fysisk aktivitet|trafikksikker|digitale verktøy|\bikt\b|romjul|påskeuke|samarbeidsutval|"
        r"foreldreutval|kontaktutval|\butleie|leiepris|helse og miljø|lov om barnehager med|planer, regler og forskrifter|planerforskrift|"
        r"barnehagelov, forskrift", re.IGNORECASE)),
]
# [Ny, runde 3 2026-12-25] Tittel med navn på en privatperson («Spørsmål fra <navn> (parti)», «<navn> (27)»). Kobles ikke og publiseres ikke
# på nettsiden (ingen personnavn på nettsiden).
PERSONNAVN = re.compile(r"(?i:spørsmål fra) [A-ZÆØÅ][a-zæøå]+ [A-ZÆØÅ]|\b[A-ZÆØÅ][a-zæøå]+ \(\d{2}\)")
# [Ny, målingen av runde 2 2026-12-25] Regler uten master: hovedmål og skolerute er ikke skoleplass (Melhus).
UTEN_MASTER = re.compile(r"hovedmål|hovudmål|målform|skolerute|skulerute", re.IGNORECASE)
# Utkast med plassholdere («Fastsatt av kommunestyret d. mmmm 202X», «xx.xx.2026», «Vedtatt XX.12.2019») og en versjon som «gjelder til» en
# passert dato (Båtsfjord, Hol, Aurskog-Høland og Sandnes i målingen). Sjekkes i tittelen og i starten av den lagrede teksten.
PLASSHOLDER = re.compile(r"\b20\d[xX]\b|\b[xX]{2}\.[xX]{2}\.|\b[xX]{2}\.\d{1,2}\.\d{4}|\bd\. ?mmmm\b|\bnr\.? ?[xX]{3}\b|sak [xX]{2}/\d\d", re.IGNORECASE)
GJELDER_TIL = re.compile(r"gjelder til\s*(?:\d{1,2}\.\d{1,2}\.)?(\d{4})", re.IGNORECASE)
# Samletitler for kommunale avgifter gir flere mastere (vann, avløp, renovasjon, feiing).
SAMLEGEBYR = re.compile(r"kommunale avgifter|kommunale gebyr", re.IGNORECASE)
ANNET_OMRADE = re.compile(r"kultursk|barnehage|\bsfo\b|skole|skule|bygg|plan|oppmåling|matrikkel|helse|omsorg", re.IGNORECASE)


# En forskrift eller retningslinje om gebyr eller betaling er et prisregulativ og går til fasetten lokal_pris.
GEBYRORD = re.compile(r"gebyr|avgift|betalingssats|prisliste|priser\b|egenbetaling|eigenbetaling|"
                      # [Ny, runde 3 2026-12-25] Betalingsvedtekter og -reglement er foreldrebetaling, ikke opptak (Eidsvoll, Moss, Luster).
                      r"betalingsvedtekt|betalingsreglement|betalingsregulativ|betaling i (?:kommunale )?barnehag|foreldrebetaling", re.IGNORECASE)


# [Ny, runde 4 2026-12-26] Hovedleddet i tittelen er ordningen (tømming, slam, renovasjon, avfall), og gebyret kommer etter: «Forskrift om tømming
# av avløpsanlegg inkl. tette tanker og bestemmelser om betaling av gebyr», «Forskrift for tømming av slamavskillarar … og vilkår om betaling av
# gebyr». Ikke «Forskrift om gebyr for tømming …» (der er gebyret hovedleddet).
TJENESTE_FOR_GEBYR = re.compile(r"^(?:lokal\s+)?(?:forskrift|forskrifter)\s+(?:om|for)\s+(?!gebyr|avgift|betaling)[^,]{0,60}?"
                                r"(?:tømming|tøming|slam|septik|renovasjon|avfall|hushaldsavfall|husholdningsavfall|innsamling|"
                                # [ENDRET, etter målingen av runde 4 2027-01-01; teller ikke i målingen] Også feiing og tilsyn med
                                # fyringsanlegg med et gebyrkapittel (Bergen i utvalget «alle»), samme avgjørelse som for renovasjon.
                                r"feiing|tilsyn med fyring)"
                                r".*\b(?:og|samt|inkl\.?|med)\b.*(?:gebyr|betaling)", re.IGNORECASE)
PRISHJEMLER = set()  # (kilde, paragraf) for lokal pris på en master; fylles i main()
LFHJEMLER = set()  # (kilde, paragraf) for lokal forskrift på en master; fylles i main()


def lov_og_paragrafer(tekst):
    lover = {k for mønster, k in LOVER if re.search(mønster, tekst or "", re.IGNORECASE)}
    return lover, paragrafer(tekst)


def er_gebyr(post):
    """Et gebyrregulativ, en tittel om gebyr eller betaling, eller en hjemmel som er hjemmelen for lokal pris (pbl. § 33-1 o.l.)."""
    # [Ny, runde 3 2026-12-25] En forskrift om vinterfrist for oppmålingsforretning eller om åpning av jakt er ikke et gebyr, selv om den
    # nevner fellingsavgiften eller har en utledet hjemmel som også er hjemmel for pris (Hamarøy, Bjørnafjorden, Tysnes, Samnanger).
    if post["kildetype"] != "gebyrregulativ" and (VINTERFRIST.search(post["tittel"]) or HJORTEVILT.search(post["tittel"])):
        return False
    # En forskrift om vedtekter og betalingssatser for SFO er forskriften opplæringslova § 4-5 sjette ledd krever (med foreldrebetaling som ett
    # av punktene), ikke et gebyrregulativ (Fitjar).
    if post["kildetype"] in ("forskrift", "vedtekt") and re.search(r"vedtekt", post["tittel"], re.IGNORECASE) and \
            re.search(r"skolefritid|skulefritid|\bsfo\b", post["tittel"], re.IGNORECASE):
        return False
    # [Ny, runde 4 2026-12-26] En forskrift om tømming av slam eller om renovasjon med et gebyrkapittel er en lokal forskrift for ordningen
    # (forurensningsloven § 26 fjerde ledd og § 30 andre og tredje ledd), også når tittelen sier «… og betaling av gebyr»; gebyrkapitlet gjentar
    # § 34 fjerde og femte ledd, og satsene står i et eget regulativ. Bare en ren gebyrforskrift etter § 34 er lokal pris. Avgjort av to
    # juristagenter som var enige (presisjon/typesporsmal-r4.json): når bare tittelen finnes, avgjør hovedleddet.
    if post["kildetype"] == "forskrift" and TJENESTE_FOR_GEBYR.search(post["tittel"]):
        return False
    if post["kildetype"] == "gebyrregulativ" or GEBYRORD.search(post["tittel"]):
        return True
    lover, par = lov_og_paragrafer(post.get("hjemmel"))
    # [ENDRET, målingen av runde 2 2026-12-25] En forskrift som også har hjemmelen for lokal forskrift (renovasjonsforskrift etter
    # forurensningsloven § 30 og § 34), er en lokal forskrift med et gebyrkapittel, ikke et gebyrregulativ (Lyngdal og ni IKS-forskrifter).
    if any((l, p) in LFHJEMLER for l in lover for p in par):
        return False
    return any((l, p) in PRISHJEMLER for l in lover for p in par)


def paragrafer(tekst):
    return {re.sub(r"\s+", "", p).lower() for p in PARAGRAF.findall(tekst or "")}


def eid_paragraf(eid):
    return eid.split("/")[0].lstrip("§").lower()


def hjemmeltreff(post, mastere):
    """Masterne der postens hjemmel treffer masterens hjemmel for lokal forskrift (eller lokal pris for gebyrregulativ)."""
    tekst = post.get("hjemmel") or ""
    if not tekst:
        return [], None
    lover, par = lov_og_paragrafer(tekst)
    if not lover:
        return [], None
    gebyr = er_gebyr(post)
    treff = []
    for m in mastere:
        hj = (m["lokal_pris"] or {}).get("hjemler", []) if gebyr else m["lokal_variasjon"]["hjemler_lokal_forskrift"]
        for h in hj:
            if h["kilde"] in lover and (not par or eid_paragraf(h["eid"]) in par):
                treff.append(m["id"])
                break
    regel = "hjemmel-utledet" if "[utledet" in tekst else "hjemmel"
    return treff, regel


PBL_MATR = {"pbl-tillatelse", "seksjonering", "pbl-privat-plan"} | set(MATRIKKEL_FRIST)


def tittelregel(post):
    t = post["tittel"]
    gebyr = er_gebyr(post)
    if gebyr and SAMLEGEBYR.search(t) and not ANNET_OMRADE.search(t):
        return ["va-tilknytning", "renovasjon", "brann-feiing"], "tittel:samlegebyr"
    samlet = []
    for typer, mønster, mal in TITTELREGLER:
        # [Ny, runde 3 2026-12-25] Regler merket FORSKRIFT gjelder bare kildetypen forskrift.
        if (typer is GEBYR) == gebyr and (typer is not FORSKRIFT or post["kildetype"] == "forskrift") and re.search(mønster, t, re.IGNORECASE):
            if not gebyr:
                if (post["kildetype"] == "forskrift" and any(m.startswith("alk-") for m in mal)
                        and SERVERING_I_ALKOHOLFORSKRIFT.search(t)):
                    mal = mal + ["serv-bevilling"]
                return mal, "tittel:" + "+".join(mal)
            # [Ny, runde 4 2026-12-26] Et samleregulativ for gebyr etter plan- og bygningsloven, matrikkellova og eierseksjonsloven gjelder alle
            # de tjenestene tittelen nevner («Forskrift om gebyr for reguleringsplanbehandling, byggesaksbehandling …», Kviteseid), ikke bare
            # den første regelen som treffer. For de andre (avløp, slam, vann) vinner fortsatt første regel, fordi rekkefølgen skiller dem.
            if samlet and not (set(mal) | set(samlet)) <= PBL_MATR:
                break
            samlet += [m for m in mal if m not in samlet]
            if not set(mal) <= PBL_MATR:
                break
    if samlet:
        return samlet, "tittel:" + "+".join(samlet)
    return [], None


def koble(post, mastere, per_id):
    t0 = post["tittel"]
    if PERSONNAVN.search(t0):
        return [], "tittelen har navn på en privatperson; ikke en regel og publiseres ikke"
    if IKKE_REGEL.search(t0):
        return [], "prisliste for næringskunder eller kommersiell pris, ikke en lokal regel for tjenesten"
    # [Ny, runde 3 2026-12-25] Skolereglar går foran unntakene (Hole: «skoleregler, skoledemokratiet og målform»; Ås: «ordensregler og IKT-regler»).
    if not SKOLEREGLER.search(t0):
        for grunn, mønster in IKKE_REGEL_R3:
            if mønster.search(t0):
                return [], grunn
        if UTEN_MASTER.search(t0):
            return [], "regel uten master (hovedmål eller skolerute)"
        if BARE_BEVER_GAAS.search(t0):
            return [], "regel uten master (bever eller gås er ikke hjortevilt)"
    h, hregel = hjemmeltreff(post, mastere)
    t, tregel = tittelregel(post)
    if h and not t and post["kildetype"] == "retningslinje" and not er_gebyr(post):
        return [], f"hjemmel alene for en retningslinje ({', '.join(h)}), ingen tittelregel"
    # [Ny, runde 3 2026-12-25] Hjemmelen alene kobler bare når den er lest fra dokumentet og har paragraf. En hjemmel utledet fra tittelen eller
    # uten paragraf («havne- og farvannsloven [utledet, paragraf usikker]», «lov om vern mot brann ...») traff havneregulativ, «Gebyrforskriften»,
    # «Lokal forskrift» og to avsnitt i en refusjonsveileder (Drammen) uten at tittelen sa hvilken tjeneste regelen gjelder.
    if h and not t and (hregel == "hjemmel-utledet" or not paragrafer(post.get("hjemmel"))):
        return [], f"{hregel} uten paragraf eller utledet ({', '.join(h)}), ingen tittelregel"
    # [ENDRET, runde 3 2026-12-25] Peker tittelen på en annen master enn hjemmelen, avgjør tittelen alltid (Kvænangen: SFO-forskriften med
    # «§ 10-7» gikk til bortvising; Frogn: skolereglane med «§ 4-5» gikk til SFO).
    if h and t and not set(h) & set(t):
        h = []
    # [Ny, hjemmelsrunden 2026-12-24] Et hjemmeltreff på loven alene (posten nevner ingen paragraf) som tittelregelen ikke støtter, viker
    # for tittelregelen. Før rettingen av hjemlene for lokal forskrift traff postene om bålbrenning riktig master via et galt ledd
    # (brann- og eksplosjonsvernloven § 7); nå avgjør tittelen. Et treff med paragraf beholdes (også et utledet), ellers ga regelen nye
    # feil (tømming av avløp til vann og avløp, «brannforebyggende» til byggesak).
    # [Ny, målingen av runde 2 2026-12-25] For gebyr er hjemmelen ofte felles (pbl. § 33-1 dekker byggesak, plan og deling); peker tittelen på en
    # annen master, avgjør tittelen.
    if h and t and er_gebyr(post) and not set(h) & set(t):
        h = []
    svak = not paragrafer(post.get("hjemmel"))
    if h and t and svak and not set(h) & set(t):
        h = []
    # [Ny, etter målingen av runde 4 2027-01-01; teller ikke i målingen] En gebyrforskrift etter plan- og bygningsloven, eierseksjonsloven og
    # matrikkellova gjelder alle tjenestene tittelen nevner, også de hjemmelen ikke treffer (Meråker, Orkland, Jevnaker: bare matrikkelmasterne
    # sto igjen etter snittet med hjemmeltreffet). Tittelen avgjør; masterne bare hjemmelen treffer, legges ikke til.
    # [ENDRET, runde 5 2027-01-02] Det samme for et samleregulativ der tittelen nevner flere tjenester enn hjemmelen treffer (Fauske: «Vann-,
    # avløp- og slamgebyr» med hjemmelen for slam).
    if h and t and er_gebyr(post) and (set(t) <= PBL_MATR or (len(t) > 1 and tregel != "tittel:samlegebyr")) \
            and set(h) & set(t):
        h = list(t)
        hregel = hregel + "+samleregulativ"
        t = h
    if len(h) == 1:
        mal, regel = h, hregel + (f"+{tregel}" if tregel and h[0] in t else "")
    elif len(h) > 1:
        snitt = [m for m in h if m in t]
        if not snitt:
            return [], f"{hregel}: flere mulige mastere ({', '.join(h)}) og ingen tittelregel avgjør"
        mal, regel = snitt, f"{hregel}+{tregel}"
    elif t:
        mal, regel = t, tregel
    else:
        return [], "ingen regel traff (tjenesteområde «" + post["tjenesteomrade"] + "»)"
    gebyr = er_gebyr(post)
    ok, grunner = [], []
    for m in mal:
        rad = per_id.get(m)
        if rad is None:
            grunner.append(f"masteren {m} finnes ikke")
        elif gebyr and not rad["lokal_pris"]:
            grunner.append(f"{m} har ikke fasetten lokal pris")
        elif not gebyr and rad["lokal_variasjon"]["niva"] == "nasjonalt_lik":
            grunner.append(f"{m} er nasjonalt lik (mulig nivåfeil)")
        else:
            ok.append(m)
    return ok, regel if ok else "; ".join(grunner)


# [Ny, runde 3 2026-12-25] Avvikstypen for en master der kildetypen gir feil type. Nedsatt konsesjonsgrense fastsettes av departementet
# (Landbruksdirektoratet) i forskrift etter konsesjonsloven § 7 for kommunen; det er ikke en kommunal forskrift (masteren er lokalt skjønn).
TYPE_PER_MASTER = {"lb-konsesjon": "annet"}
PRIVAT_SFO = re.compile(r"privat|friskole|friskule|steiner|montessori|kristne?\s+skole|(?-i:\b(?:AS|SA|BA)\b)", re.IGNORECASE)


def avvikstype(tp, kildetype, master):
    if er_gebyr(tp):
        return "egenbetaling"
    # [Ny, runde 4 2026-12-26] Skolereglar er forskrift etter opplæringslova § 10-7 første ledd; en side med reglane (Hjartdal, Notodden) er
    # lokal forskrift selv om skrapeagenten kalte den tjenestebeskrivelse.
    if master == "skole-bortvising" and kildetype == "tjenestebeskrivelse med hjemmel":
        return "lokal_forskrift"
    # [ENDRET, runde 5 2027-01-02] Typespørsmålet i runde 5 (presisjon/typesporsmal-r5.json, to juristagenter, enige): eiendomsskattevedtekter
    # (nemnder og saksgang etter eigedomsskattelova § 8 A-3 og § 20) er ikke forskrift etter forvaltningsloven § 2 første ledd bokstav c, og
    # står som egne vilkår (kildetypen vedtekt gir det). Runde 4 satte lokal_forskrift; den ene måleagenten i runde 4 var uenig.
    # Kommunens vedtekter for SFO er forskriften opplæringslova § 4-5 sjette ledd krever («Kommunen gir forskrift om skolefritidsordninga»),
    # og før 1. august 2024 reelt forskrift etter 1998-loven § 13-7 (Prop. 57 L (2022–2023) kap. 38). En privat SFO gir egne vilkår.
    if master == "skole-sfo" and kildetype == "vedtekt" and not PRIVAT_SFO.search(tp.get("tittel") or ""):
        return "lokal_forskrift"
    return TYPE_PER_MASTER.get(master, TYPE[kildetype])


def kort_hjemmel(h):
    if not h:
        return None
    h = re.sub(r"\s+", " ", h).strip()
    return h if len(h) <= 240 else h[:237] + "…"


# [Ny, runde 2 2026-12-25] Hjemmel lest fra dokumentet som ikke er hjemmelen for regelen. Kontrollen av runde 2 (lfx-kontroll-vurdering.json)
# fant 8 + 4 feil i den leste hjemmelen: definisjonsavsnitt, interne henvisninger, linjer i gebyrtabeller og klagebehandling.
DEFINISJON = re.compile(r"§\s*27-[12]\b.*(plan- og bygning|pbl)|(plan- og bygning\w*|pbl\.?)\s*§+\s*27-[12]\b|"
                        r"\bhar krevd\b|\bkrevd tilknytt|\ber tilknytt|\bmenes\b|\bforstås\b|\bi denne forskrift(?:a|en)? (?:menes|tyder)", re.IGNORECASE)
INTERN = re.compile(r"^(?:hjemmel i\s+)?(?:§+\s*[\d\- ]+[a-z]?\s*(?:[^,;]{0,40}?)\bi\s+(?:den(?:ne)?\s+)?(?:lokale\s+)?forskrift(?:a|en)\b|"
                    r"(?:denne\s+)?(?:forskrift(?:a|en|ens)|vedtekten(?:e|s)?|regulativet)\s*§)", re.IGNORECASE)
HALE = re.compile(r":\s*\S|\bkr\.?\s*\d|\d+\s*,-|\bå\s+(?:legge|gi|kreve|ta)\b|\bsom avgjøres\b|\bklage|\bankenemnd|\bvelger\b|"
                  r"\bkan\b[^.]{0,40}\b(?:stanse|forby|pålegge)\b|\bfor følgande\b|\bfor følgende\b", re.IGNORECASE)
SAMSVAR_UTLEDET = re.compile(r"\[utledet", re.IGNORECASE)


def vurder_hjemmel(p):
    """(hjemmel, status, grunn). Status: 'lest' (lest fra dokumentet og uten tegn på feil kontekst), 'lest_usikker' (lest, men fra et
    definisjonsavsnitt, en intern henvisning, en tabellinje eller klageavsnitt), 'utledet' (utledet fra tittelen) eller None."""
    h = kort_hjemmel(p.get("hjemmel"))
    if not h:
        return None, None, None
    if p.get("hjemmel_status") == "utledet" or SAMSVAR_UTLEDET.search(h):
        return h, "utledet", "utledet fra tittelen, ikke lest i dokumentet"
    if p.get("hjemmel_status") != "lest":
        return h, "utledet", "ukjent hvor hjemmelen er lest"
    if DEFINISJON.search(h):
        return h, "lest_usikker", "lest fra et definisjonsavsnitt (krav om tilknytning etter pbl. § 27-1/27-2 o.l.), ikke hjemmelen for regelen"
    if INTERN.search(h):
        return h, "lest_usikker", "intern henvisning i forskriften, ikke lovhjemmelen"
    if HALE.search(h):
        return h, "lest_usikker", "lest fra en tabellinje, et klageavsnitt eller en enkeltbestemmelse, ikke hjemmelen for hele regelen"
    return h, "lest", None


def norm_url(u):
    """Samme normalisering som skrapeagenten (lfx-skraper.py): uten www., avsluttende skråstrek og sporingsparametere, små bokstaver."""
    p = up.urlsplit(u or "")
    q = "&".join(x for x in p.query.split("&") if x and not re.match(r"(?:utm_|ref=|sv\.|_=|lang=)", x))
    return (re.sub(r"^www\.", "", (p.hostname or "").lower()) + p.path.rstrip("/") + ("?" + q if q else "")).lower()


def nokler_fra_runde1(poster):
    """{post-id i runde 2: post-id i runde 1} for dokumentene som også fantes i runde 1. Tre pass, så et eksakt treff vinner: samme id;
    samme kommune, URL og Lovdata-id; samme kommune og URL blant de sammenslåtte URL-ene. Hver id fra runde 1 brukes én gang."""
    if not RUNDE1.exists():
        return {}, {}
    r1 = json.loads(RUNDE1.read_text(encoding="utf-8"))["poster"]
    per_id = {g["id"]: g for g in r1}
    per_url = collections.defaultdict(list)
    for g in r1:
        per_url[(g["kommunenummer"], norm_url(g["kilde_url"]), g.get("lovdata_id"))].append(g["id"])
        per_url[(g["kommunenummer"], norm_url(g["kilde_url"]), "*")].append(g["id"])
    brukt, kart = set(), {}
    for p in poster:
        if p["id"] in per_id:
            kart[p["id"]] = p["id"]
            brukt.add(p["id"])
    for pass_ in (1, 2):
        for p in poster:
            if p["id"] in kart:
                continue
            urler = [p["url"]] if pass_ == 1 else [p["url"]] + p.get("alternative_urler", [])
            for u in urler:
                kand = per_url.get((p["kommunenummer"], norm_url(u), p.get("lovdata_id_fra_lenke") if pass_ == 1 else "*"), [])
                fri = [g for g in kand if g not in brukt]
                if fri:
                    # Et dokument med avvik i runde 1 foran et uten, så nøkkelen som finnes i basen, gjenbrukes.
                    fri.sort(key=lambda g: (not per_id[g]["avvik"], g))
                    kart[p["id"]] = fri[0]
                    brukt.add(fri[0])
                    break
    return kart, per_id


# [Ny, runde 2 2026-12-25] Kriteriene for «sikker». En post er sikker når den er koblet til en master og hører til populasjonen for et kriterium
# som holder terskelen i presisjon/maling-lokale-r2.json (to juristagenter, begge riktig om reell lokal regel og koblingen).
KRITERIER = {
    "lovdata_id": "Forskrift med lokal Lovdata-id fra kommunens egen lenke (kilden er kommunens eget nettsted)",
    "hjemmel_lest": "Hjemmel lest fra dokumentet på kommunens eller selskapets eget nettsted (ikke utledet, ikke usikker), uten lokal Lovdata-id",
    "iks": "Regel fra et interkommunalt selskaps eget nettsted, koblet til eierkommunen",
}


# [Ny, prosjekteierens avgjørelse 2026-12-25] Grunnen i oversikten for en post fra et interkommunalt selskap.
IKS_BARE_KILDE = ("interkommunalt selskap: vises bare som kilde, ikke koblet til en tjeneste (prosjekteierens avgjørelse 2026-12-25; "
                  "målt 0,38 for reell regel og kobling)")


def iks_kilder(oversikt):
    """[Ny, prosjekteierens avgjørelse 2026-12-25] Selskapene som kilde: navn, organisasjonsnummer, lenke til selskapets nettsted (domenet i
    biblioteket), antall dokumenter (ulike kilde-URL-er) og eierkommunene med antall dokumenter per kommune. Ingen kobling til en tjeneste."""
    per = {}
    for o in oversikt:
        i = o.get("iks")
        if not i:
            continue
        s = per.setdefault(i["organisasjonsnummer"], {"navn": i["navn"], "organisasjonsnummer": i["organisasjonsnummer"],
                                                      "lenke": f"https://{i['domene']}" if i.get("domene") else None,
                                                      "omrade": i.get("omrade"), "_url": set(), "_kommuner": collections.defaultdict(set)})
        s["_url"].add(o["kilde_url"])
        s["_kommuner"][o["kommunenummer"]].add(o["kilde_url"])
    ut = []
    for s in sorted(per.values(), key=lambda x: x["navn"]):
        url, kom = s.pop("_url"), s.pop("_kommuner")
        ut.append({**s, "dokumenter": len(url), "poster": sum(len(v) for v in kom.values()),
                   "eierkommuner": {k: len(v) for k, v in sorted(kom.items())}})
    return ut


def i_kriterium(k, p, hstatus):
    if k == "lovdata_id":
        return p.get("kilde_eier", "kommunen") == "kommunen" and bool(p.get("lovdata_id_fra_lenke"))
    if k == "hjemmel_lest":
        return hstatus == "lest" and not p.get("lovdata_id_fra_lenke") and p.get("kilde_eier", "kommunen") != "iks"
    if k == "iks":
        return p.get("kilde_eier") == "iks"
    raise KeyError(k)


def utkast_eller_utlopt(p, bibliotekmappe):
    """Grunnen når posten er et utkast (plassholdere i tittelen eller i starten av den lagrede teksten) eller en versjon som «gjelder til» et
    år før i år; ellers None. Teksten leses bare for å se etter plassholderne og publiseres ikke."""
    m = GJELDER_TIL.search(p["tittel"])
    # [ENDRET, runde 4 2027-01-01] Året er kontrolldatoen for innholdsprøven (DETTE_AARET), ikke dagens dato, så skriptet gir samme fil når det
    # kjøres på nytt etter nyttår.
    if m and int(m.group(1)) < DETTE_AARET:
        return f"versjonen gjaldt til {m.group(1)} (tittelen), ikke gjeldende"
    if PLASSHOLDER.search(p["tittel"]):
        return "utkast: plassholder i tittelen"
    if p.get("tekst_fil"):
        f = bibliotekmappe / p["tekst_fil"]
        if f.exists() and PLASSHOLDER.search(f.read_text(encoding="utf-8", errors="replace")[:4000]):
            return "utkast: plassholder for dato eller nummer i dokumentet"
    return None


# [Ny, runde 4 2026-12-26] Kildekontrollen. Gjennomgangen av 150 tilfeldige koblede poster (presisjon/gjennomgang-lokale-r4.json) og målingen av
# runde 3 viste at de fleste feilene i helheten sitter i kilden, ikke i koblingsreglene: sider uten selve regelen (lenke-, tomme og
# informasjonssider), utkast og høringssider, utløpte versjoner, private barnehager, statlige forskrifter og endringsforskrifter. Kilde-URL-ene
# (og siden lenken ble funnet på) er hentet på nytt fra kommunenes egne nettsteder 2026-12-26, med robots.txt, aldri lovdata.no, og bare
# metadata er lagret (avvik/innholdsprove-r4.json: status, antall ord, paragrafer og kronebeløp, flagg). Teksten lagres ikke i repoet.
# En post som ikke består kontrollen, kobles ikke; den står i oversikten med grunnen. Ingenting slettes.
PROVE = UT / "innholdsprove-r4.json"
HOERING_URL = re.compile(r"h(?:o|ø)e?ring|h(?:o|ø)e?yring|ettersyn|forslag-til|framlegg-til|saksdokument|saksframlegg", re.IGNORECASE)


def siste_ledd(url):
    return up.unquote([d for d in up.urlsplit(url or "").path.split("/") if d][-1]) if [d for d in up.urlsplit(url or "").path.split("/") if d] else ""
ARKIV_URL = re.compile(r"koronaarkiv|nyhetsarkiv|/arkiv/|gamleutgatte|utgatte-", re.IGNORECASE)
ENDRINGSFORSKRIFT = re.compile(r"forskrift om endring(?:ar|er)? i|endring(?:ar|er)? i (?:lokal )?forskrift|endringsforskrift|forskrift om endring av", re.IGNORECASE)
PRIVAT_TITTEL = re.compile(r"privat|familiebarnehage|naturbarnehage|gårdsbarnehage|friluftsbarnehage|(?-i:\b(?:SA|AS|BA)\b)|frikult", re.IGNORECASE)
LENKESETNING = re.compile(r"^(?:lenke til|lenkje til|for (?:meir|mer) informasjon|se |sjå |jfr\.?|jf\.|les (?:meir|mer)|her finn|her finner|finn du)", re.IGNORECASE)
AAR_I = re.compile(r"(?<!\d)(20[0-3]\d)(?!\d)")
DETTE_AARET = 2026  # året kontrollen er gjort (innholdsprøven 2026-12-26); en versjon for et tidligere år er utløpt når en for 2026 finnes eller kan ventes
SKOLE_MASTERE = re.compile(r"^skole-")


def kildekontroll(p, mal, prove, bibliotek_post, gebyr):
    """Grunnen til at posten ikke kobles etter kildekontrollen, eller None. `prove` er metadata per URL fra innholdsprove-r4.json."""
    url = p["url"]
    f = prove.get(url)
    if f is None:
        return None  # ikke hentet (lenke til lovdata.no, som aldri hentes): kontrollen kan ikke si noe
    fp = prove.get(bibliotek_post.get("funnet_paa") or "") or {}
    t = p["tittel"]
    if f.get("status") != 200:
        return f"kilden svarte ikke da den ble kontrollert 2026-12-26 ({f.get('status')})"
    if ARKIV_URL.search(url) or ARKIV_URL.search(bibliotek_post.get("funnet_paa") or ""):
        return "kilden ligger i et arkiv (koronaarkiv, nyhetsarkiv, utgåtte utvalg), ikke gjeldende regel"
    if f.get("art") in ("pdf", "docx") and (f.get("ord") or 0) < 50:
        return "kilden kan ikke leses (PDF uten tekstlag, tom fil eller bare et følgebrev)"
    if f.get("art", "").startswith("annet") or f.get("art") == "feil_lesing":
        return "kilden kan ikke leses (filformatet)"
    if f.get("plassholder"):
        return "utkast: plassholder for dato eller vedtak i dokumentet"
    # Bare siste ledd i stien teller: «/politikk-og-horinger/…» og «/planar-og-hoyringar/» er seksjonsnavn i menyen (Flekkefjord, Fyresdal, Hol).
    if HOERING_URL.search(siste_ledd(bibliotek_post.get("funnet_paa"))) or fp.get("sidetittel_hoering") or HOERING_URL.search(siste_ledd(url)) \
            or f.get("sidetittel_hoering") or re.search(r"tidligere-saker", url):
        return "funnet på en høringsside eller i en sak: utkast eller tidligere versjon, ikke den vedtatte regelen"
    if f.get("statlig") or re.search(r"rammeplan", t, re.IGNORECASE):
        return "fastsatt av staten (fylkesmannen, statsforvalteren, et direktorat eller en nasjonal rammeplan), ikke av kommunen"
    # Privat: tittelen sier det, URL-en sier privat og ikke kommunal, eller teksten har eierformen (SA, AS, andelslag, årsmøte) minst to ganger
    # og tittelen gjelder ikke kommunens eller alle barnehagene (Vennesla «private og kommunale», Rana «barnehagene i Rana»).
    if "bhg-plass" in mal and p["kildetype"] == "vedtekt" and (PRIVAT_TITTEL.search(t) or (re.search(r"privat", url, re.IGNORECASE) and not re.search(r"kommunal", url, re.IGNORECASE))
                               or ((f.get("privat") or 0) >= 2 and not re.search(r"kommunal|barnehagene|barnehagane|alle barnehag", t, re.IGNORECASE))):
        return "vedtekter for en privat barnehage, ikke en kommunal regel"
    if re.match(r"\s*§", t):
        return "et avsnitt av et regulativ, ikke hele regelen"
    if any(m.startswith("eskatt") for m in mal) and p["kildetype"] == "retningslinje" and re.search(r"takser|takst", t, re.IGNORECASE):
        return "retningslinjer for taksering: intern rettleiing for nemnda, ingen master (ikke klage eller fritak)"
    if ENDRINGSFORSKRIFT.search(t):
        return "endringsforskrift, ikke hele regelen"
    if LENKESETNING.search(t):
        return "tittelen er en lenketekst i en setning på en tjenesteside, ikke en bestemt regel"
    # Bare vedtekter, reglement og retningslinjer (ikke en forskrift) uten et årstall etter 2024 i teksten: en ny forskrift kan nevne den gamle
    # loven i overgangsregler (Vegårshei, Vefsn, Frosta).
    if any(SKOLE_MASTERE.match(m) for m in mal) and f.get("gammel_oppl") and p["kildetype"] != "forskrift" and (f.get("aar_maks") or 0) <= 2024:
        return "hjemlet i opplæringslova 1998 (opphevet 1. august 2024); ny lov krever forskrift (§ 4-5, § 10-7)"
    aar_tittel = [int(a) for a in AAR_I.findall(t + " " + up.unquote(url.rsplit("/", 1)[-1]))]
    # Bare gebyrregulativ: årstallet i en gebyrforskrift er vedtaksåret, ikke satsåret (Voss 2009, Sarpsborg 2018, «FOR-2025-…»).
    if gebyr and p["kildetype"] == "gebyrregulativ" and aar_tittel and max(aar_tittel) < DETTE_AARET:
        return f"utløpt versjon: gebyrsatser for {max(aar_tittel)}"
    if any(m in ("alk-salg", "alk-skjenk") for m in mal) and p["kildetype"] == "retningslinje" and f.get("aar_maks") and f["aar_maks"] <= 2024:
        return "utløpt versjon: retningslinjer for en bevillingsperiode som er over (siste år i teksten " + str(f["aar_maks"]) + ")"
    # En side med lenke til én bestemt lokal forskrift (Lovdata-id fra kommunens egen lenke) peker entydig på regelen; den er ikke en lenkeside
    # i denne betydningen (delmengden er målt sikker i runde 2 og 3).
    if f.get("art") == "html" and not f.get("lovdata_ider") and not p.get("lovdata_id_fra_lenke"):
        # En vedtekt eller et reglement uten paragraftegn (nummererte punkter) teller når siden har minst 500 ord (Stjørdal).
        har_regel = (f.get("paragrafer") or 0) >= 3 or (gebyr and (f.get("kr") or 0) >= 2) or (not gebyr and (f.get("ord") or 0) >= 500)
        if not har_regel:
            return "kilden har ikke selve regelen (lenke-, tom eller informasjonsside uten paragrafer eller satser)"
    return None


# [Ny, runde 5 2027-01-02] Forsiktig kobling. Når tittelen og innholdsprøven ikke avgjør koblingen, og juristagentene i målingen av runde 4 var
# uenige eller usikre om slike poster, kobles posten ikke. Den står i oversikten med grunnen og er ikke slettet.
VA_FORSKRIFT_UTEN_PRESISERING = re.compile(r"forskrift\w*\s+(?:for|om)\s+(?:kommunal[et]?\s+)?(?:vann|vatn)\w*\s*(?:-|og)\s*(?:og\s+)?avløp", re.IGNORECASE)
PRESISERT_VA = re.compile(r"gebyr|avgift|abonnement|tilknyt|sanitær|leverings|betaling|vilkår|reglement|utslipp|slam|påslipp", re.IGNORECASE)
OVERSETTELSE = re.compile(r"\bpå\s+(?:polsk|engelsk|arabisk|somali|somalisk|tigrinja|ukrainsk|litauisk|russisk|tysk|dari|persisk)\b|"
                          r"\bin english\b|\benglish version\b|\boversett", re.IGNORECASE)
DATO_I_FILNAVN = re.compile(r"(?<!\d)[0-3]\d[01]\d(20[0-3]\d)(?!\d)")


def forsiktig(p, mal, tp, prove, gebyr):
    """Grunnen til at posten ikke kobles etter regelen om forsiktig kobling (runde 5), eller None."""
    t = tp["tittel"]
    f = prove.get(p["url"]) or {}
    # Rene gebyrforskrifter for vann og avløp og feiing: «Forskrift for vann og avløp» (Sokndal, Nærøysund) og «Feieforskrift» (Ullensaker)
    # var rene gebyrforskrifter etter begge måleagentene, men tittelen sier det ikke. Andre med samme tittel regulerer tjenesten.
    if p["kildetype"] == "forskrift" and "va-tilknytning" in mal and VA_FORSKRIFT_UTEN_PRESISERING.search(t) and not PRESISERT_VA.search(t):
        return "forsiktig kobling: «forskrift for vann og avløp» kan være en ren gebyrforskrift eller regulere tjenesten; tittelen avgjør ikke"
    if p["kildetype"] == "forskrift" and "brann-feiing" in mal and re.match(r"\s*(?:lokal\s+)?feieforskrift", t, re.IGNORECASE) \
            and not re.search(r"gebyr|tilsyn|og\s", t, re.IGNORECASE):
        return "forsiktig kobling: «feieforskrift» kan være en ren gebyrforskrift eller regulere feiingen; tittelen avgjør ikke"
    # Typespørsmålet i runde 5: juristagentene var uenige om en eiendomsskatteregel med «forskrift» i tittelen (ofte det årlige skattevedtaket).
    if any(m.startswith("eskatt") for m in mal) and re.search(r"forskrift", t, re.IGNORECASE):
        return "forsiktig kobling: eiendomsskatt med «forskrift» i tittelen kan være det årlige skattevedtaket (eigedomsskattelova § 10); juristagentene uenige"
    # Samleregulativ som også gjelder en tjeneste uten master med lokal pris (kulturskole, foreldrebetaling i barnehage): koblingen blir
    # ufullstendig (Volda). Uklarheten står i fasitfila.
    if gebyr and re.search(r"kulturskol|kulturskul|barnehag", t, re.IGNORECASE) and any(m != "bhg-tilskudd-private" for m in mal):
        return "forsiktig kobling: samleregulativ som også gjelder kulturskole eller barnehage, som ikke har en master med lokal pris"
    if OVERSETTELSE.search(t):
        return "forsiktig kobling: en oversettelse, ikke den vedtatte teksten (Trondheim, barnehagevedtekter på polsk)"
    aar = [int(a) for a in AAR_I.findall(t)]
    if aar and min(aar) > DETTE_AARET:
        return f"forsiktig kobling: gjelder fra {min(aar)}, ikke i kraft på kontrolldatoen 2026-12-26"
    # En alkoholpolitisk plan med vedtaksdato i forrige kommunestyreperiode (Tydal 22.03.2021): bevillingene fra den perioden falt bort
    # 30. september 2024 (alkoholloven § 1-6), og agentene var usikre på om planen gjelder.
    if any(m.startswith("alk-") for m in mal) and p["kildetype"] != "forskrift":
        fil = up.unquote(p["url"].rsplit("/", 1)[-1])
        aar = [int(a) for a in DATO_I_FILNAVN.findall(fil)] + [int(a) for a in AAR_I.findall(t)]
        if aar and max(aar) <= 2023:
            return f"forsiktig kobling: alkoholpolitisk plan eller retningslinjer fra {max(aar)}, forrige bevillingsperiode"
    # Et gebyrregulativ uten kronebeløp i kilden (Orkland: PDF uten satser) eller en gebyrside med nesten ingen tekst (Alstahaug: fem ord).
    if gebyr and p["kildetype"] == "gebyrregulativ" and f.get("art") in ("html", "pdf", "docx") and not p.get("lovdata_id_fra_lenke"):
        # Under 300 ord: et langt regulativ kan ha satsene i tabeller uten «kr» (Kviteseid 2026).
        if (f.get("kr") or 0) == 0 and (f.get("ord") or 0) < 300:
            return "forsiktig kobling: gebyrregulativ uten satser i kilden"
        if f.get("art") == "html" and (f.get("ord") or 0) < 30:
            return "forsiktig kobling: gebyrside med nesten ingen tekst"
    return None


def komma(x):
    return f"{x:.2f}".replace(".", ",")


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    bibliotek = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    mastere = fasit["mastere"]
    per_id = {m["id"]: m for m in mastere}
    for m in mastere:
        for h in (m["lokal_pris"] or {}).get("hjemler", []):
            PRISHJEMLER.add((h["kilde"], eid_paragraf(h["eid"])))
        for h in m["lokal_variasjon"]["hjemler_lokal_forskrift"]:
            LFHJEMLER.add((h["kilde"], eid_paragraf(h["eid"])))
    avvik, oversikt = [], []
    teller = collections.Counter()
    nivafeil = collections.Counter()
    # [Ny, målingen 2026-12-24] Skrapefeil funnet i målingen av de lokale forskriftene. www.valer.kommune.no er Våler i Østfold (3114); de samme
    # postene ble også lagt på Våler i Innlandet (3419), og de dublettene tas ut. [ENDRET, runde 2 2026-12-25] Runde 2 la igjen postene fra
    # www.valer.kommune.no på 3419 (skrapeagentens domeneliste har det motsatte); de tas ut på domenet.
    vaaler_ostfold = {q["url"] for q in bibliotek["poster"] if q["kommunenummer"] == "3114"}
    poster = [q for q in bibliotek["poster"] if not (q["kommunenummer"] == "3419" and (q["url"] in vaaler_ostfold
                                                                                        or q.get("kilde_domene") == "www.valer.kommune.no"))]
    teller["skrapefeil_vaaler_dublett"] = len(bibliotek["poster"]) - len(poster)
    ikke_koble = {"76473e3975a5": "tittel og Lovdata-id hører til to ulike dokumenter på kommunens side (målingen 2026-12-24)"}
    maling = json.loads(MALING_R2.read_text(encoding="utf-8")) if MALING_R2.exists() else None
    # Et kriterium er sikkert når målingen av det holder terskelen. Er reglene endret etter en måling, gjelder bare en ny måling på et
    # uavhengig utvalg (`gjelder` peker på kriteriet den måler); første måling står da som historikk.
    sikre_kriterier = {}
    for k, v in ((maling or {}).get("kriterier") or {}).items():
        if v.get("sikker") and (v.get("uavhengig") or not any(w.get("gjelder") == k for w in maling["kriterier"].values())):
            sikre_kriterier[v.get("gjelder", k)] = k
    maling_r3 = json.loads(MALING_R3.read_text(encoding="utf-8")) if MALING_R3.exists() else None
    maling_r4 = json.loads(MALING_R4.read_text(encoding="utf-8")) if MALING_R4.exists() else None
    maling_r5 = json.loads(MALING_R5.read_text(encoding="utf-8")) if MALING_R5.exists() else None
    siste = maling_r5 or maling_r4 or maling_r3
    kart, r1 = nokler_fra_runde1(poster)
    prove = json.loads(PROVE.read_text(encoding="utf-8"))["urler"] if PROVE.exists() else {}
    kontroll = collections.Counter()
    for p in poster:
        hjemmel, hstatus, hgrunn = vurder_hjemmel(p)
        teller[f"hjemmel_{hstatus or 'ingen'}"] += 1
        # En lest hjemmel som er usikker, brukes ikke i koblingen (tittelregelen avgjør).
        kp = p if hstatus != "lest_usikker" else {**p, "hjemmel": None}
        # [Ny, runde 4 2026-12-26] Filnavn som tittel («kommunal_forskrift_om_ordensreglement_for_sfo»): understrek er ordgrense.
        kp = {**kp, "tittel": kp["tittel"].replace("_", " ")}
        mal, regel = koble(kp, mastere, per_id)
        tp = kp
        # Runde 2 erstatter en setningsaktig lenketekst med en generisk tittel («Lokal forskrift <id> (lenketekst mangler)», «Gebyr Eining
        # Sats»). Gir den ingen regel, prøves lenketeksten fra runde 1 for samme dokument («Se forskrift om gebyrer etter plan- og
        # bygningsloven»). Den beskriver dokumentet, men titlen som vises, er fortsatt runde 2 sin.
        g1 = r1.get(kart.get(p["id"]))
        if not mal and regel.startswith("ingen regel traff") and g1 and g1.get("tittel") and g1["tittel"] != p["tittel"]:
            m1, r1regel = koble({**kp, "tittel": g1["tittel"]}, mastere, per_id)
            if m1:
                # Typen (gebyr eller ikke) følger også lenketeksten som ga koblingen (Asker: «Priser og beregninger for vann og avløp»).
                mal, regel, tp = m1, r1regel + " (lenketeksten fra runde 1)", {**kp, "tittel": g1["tittel"]}
        if p["id"] in ikke_koble:
            mal, regel = [], ikke_koble[p["id"]]
        # [Ny, målingen av runde 2 2026-12-25] Utkast med plassholdere og en versjon som bare gjaldt til en passert dato kobles ikke.
        utkast = utkast_eller_utlopt(p, Path(sys.argv[1]).parent)
        if utkast and mal:
            mal, regel = [], utkast
            teller["utkast_eller_utlopt"] += 1
        # [Ny, runde 4 2026-12-26] Kildekontrollen (kildekontroll over). Grunnen står i oversikten; posten slettes ikke.
        if mal and p.get("kilde_eier") != "iks":
            k = kildekontroll(p, mal, prove, p, er_gebyr(tp))
            if k:
                kontroll[re.sub(r"\s*\(.*|:.*", "", k)] += 1
                mal, regel = [], "kildekontroll: " + k
            # En samletittel for kommunale avgifter gir bare de masterne kilden nevner (Rakkestad: bare vann og avløp).
            elif regel and regel.startswith("tittel:samlegebyr") and prove.get(p["url"], {}).get("nevner") is not None:
                nevner = prove[p["url"]]["nevner"]
                smal = [m for m in mal if {"va-tilknytning": "va", "renovasjon": "renovasjon", "brann-feiing": "feiing"}.get(m) in nevner]
                if smal and smal != mal:
                    mal, regel = smal, regel + " (avgrenset til det kilden nevner)"
        # [Ny, runde 5 2027-01-02] Forsiktig kobling (forsiktig over).
        if mal and p.get("kilde_eier") != "iks":
            fk = forsiktig(p, mal, tp, prove, er_gebyr(tp))
            if fk:
                teller["forsiktig: " + re.sub(r"\s*\(.*", "", fk.split(": ", 1)[1])[:80]] += 1
                mal, regel = [], fk
        # [Ny, prosjekteierens avgjørelse 2026-12-25] En post fra et interkommunalt selskap kobles ikke til en master (målt 0,38). Regelen som
        # ville gitt koblingen, står i grunnen for sporbarhet; posten vises bare som kilde (iks_kilder).
        if p.get("kilde_eier") == "iks" and mal:
            teller["iks_ville_vaert_koblet"] += 1
            mal, regel = [], IKS_BARE_KILDE + f" (regelen ville gitt {', '.join(mal)})"
        elif p.get("kilde_eier") == "iks":
            regel = IKS_BARE_KILDE + (f" ({regel})" if regel else "")
        teller["koblet" if mal else "ikke_koblet"] += 1
        nokkel = kart.get(p["id"], p["id"])
        teller["nokkel_fra_runde1" if p["id"] in kart else "nokkel_ny"] += 1
        iks = p.get("iks") if p.get("kilde_eier") == "iks" else None
        kriterier = [k for k in KRITERIER if i_kriterium(k, p, hstatus)] if mal else []
        sikker_etter = [k for k in kriterier if k in sikre_kriterier]
        # [ENDRET, runde 5 2027-01-02] Kandidat for «sikker»: posten er i et kriterium som er målt sikkert før (runde 2). Delmengden «sikre» i
        # målingene av runde 3, 4 og 5 er disse postene. Den siste målingen avgjør om de står som sikre (runde 3: ja, 56/60; runde 4: nei,
        # 46/60; runde 5: maling_r5).
        kandidat = bool(sikker_etter)
        teller["sikker_kandidat"] += 1 if kandidat else 0
        if siste and not siste["kriterier"]["sikre"]["sikker"]:
            sikker_etter = []
        sikker = bool(sikker_etter)
        teller["sikker"] += 1 if sikker else 0
        if iks:
            teller["iks_poster"] += 1
            teller["iks_koblet"] += 1 if mal else 0
        if "nasjonalt lik" in (regel or ""):
            for m in re.findall(r"([a-z0-9-]+) er nasjonalt lik", regel):
                nivafeil[m] += 1
        dato = p.get("dato") if p.get("dato") and re.fullmatch(r"\d{4}-\d{2}-\d{2}", p["dato"]) else None
        # [Ny, runde 3 2026-12-25] Avvikstypen per master, så nettsiden kan skille en gebyrforskrift (lokal pris) fra en lokal forskrift.
        typer = {m: avvikstype(tp, p["kildetype"], m) for m in mal}
        if sikker:
            teller["sikker_pris" if all(v == "egenbetaling" for v in typer.values()) else "sikker_regel"] += 1
            teller["sikker_lokal_forskrift"] += 1 if "lokal_forskrift" in typer.values() else 0
        publiseres = not PERSONNAVN.search(p["tittel"])
        teller["ikke_publisert_personnavn"] += 0 if publiseres else 1
        oversikt.append({
            "id": p["id"], "nokkel": nokkel, "kommunenummer": p["kommunenummer"], "kommune": p["kommune"], "tittel": p["tittel"],
            "kildetype": p["kildetype"], "tjenesteomrade": p["tjenesteomrade"], "hjemmel": hjemmel, "hjemmel_status": hstatus,
            "hjemmel_grunn": hgrunn, "dato": dato, "kilde_url": p["url"], "kilde_eier": p.get("kilde_eier", "kommunen"),
            "iks": {"navn": iks["navn"], "organisasjonsnummer": iks["organisasjonsnummer"], "kobling": p.get("iks_kobling"), "domene": iks.get("domene"),
                    "omrade": iks.get("omrade")} if iks else None,
            "lovdata_id": p.get("lovdata_id_fra_lenke"), "mastere": mal, "typer": typer, "publiseres": publiseres, "regel": regel,
            "kriterier": kriterier, "sikker": sikker, "sikker_kandidat": kandidat,
            "sikker_etter": sikker_etter, "endring": p.get("endring"),
        })
        for m in mal:
            teller["avvik"] += 1
            teller["avvik_sikre" if sikker else "avvik_mulige"] += 1
            teller["avvik_iks"] += 1 if iks else 0
            deler = []
            if sikker:
                k = sikker_etter[0]
                mk = maling["kriterier"][sikre_kriterier[k]]
                deler.append(f"{p['kildetype'].capitalize()} ({p['tjenesteomrade']}). Målt sikker etter kriteriet «{KRITERIER[k]}»: reell lokal "
                             f"regel og kobling {komma(mk['a_og_b']['presisjon'])} ({komma(mk['a_og_b']['wilson95'][0])}–"
                             f"{komma(mk['a_og_b']['wilson95'][1])}), n={mk['n']}, frø {mk['fro']}, to juristagenter, {maling['dato']}.")
            else:
                deler.append(f"Mulig lokal regel ({p['kildetype']}, {p['tjenesteomrade']}).")
            if sikker and siste:
                r3 = siste["kriterier"]["sikre"]
                deler.append(f"Målt på nytt etter rettingen av koblingsreglene ({siste.get('dato')}): {komma(r3['a_og_b']['presisjon'])} "
                             f"({komma(r3['a_og_b']['wilson95'][0])}–{komma(r3['a_og_b']['wilson95'][1])}), n={r3['n']}, frø {r3['fro']}.")
            if typer[m] == "egenbetaling":
                deler.append("Gjelder prisen (lokal pris), ikke variasjonsnivået: en gebyrforskrift eller et gebyrregulativ er ikke en lokal "
                             "forskrift for tjenesten.")
            if iks:
                deler.append(f"Kilden er {iks['navn']} (interkommunalt selskap, org.nr. {iks['organisasjonsnummer']}), koblet til eierkommunen "
                             f"({p.get('iks_kobling') or 'alle eierkommuner'}).")
            if hstatus == "lest":
                hm = (maling or {}).get("kriterier", {}).get("hjemmel_lest", {}).get("c_hjemmel") or {}
                deler.append("Hjemmelen er lest fra dokumentet" + (" og målt sikker." if hm.get("over_terskel") else ", ikke målt sikker."))
            elif hstatus == "lest_usikker":
                deler.append(f"En hjemmel er lest fra dokumentet, men er utelatt: {hgrunn}.")
            elif hstatus == "utledet":
                deler.append("Hjemmelen er utledet fra tittelen og er ikke sikker.")
            deler.append(f"Gyldighet ikke kontrollert. Koblet med regelen {regel}.")
            avvik.append({
                "id": f"{nokkel}:{m}", "kommunenummer": p["kommunenummer"], "organisasjonsnummer": None, "master": m,
                "type": avvikstype(tp, p["kildetype"], m), "tittel": p["tittel"][:300], "kilde_url": p["url"], "dato": dato,
                "hjemmel": hjemmel if hstatus != "lest_usikker" else None, "utfort_av": None, "merknad": " ".join(deler),
            })
    # Avvikene fra runde 1 som ikke lenger er i fila, blir historiske ved importen. Tellingen her er for rapporten.
    nye_ider = {a["id"] for a in avvik}
    gamle_ider = {f"{g['id']}:{m}" for g in r1.values() for m in g["avvik"]}
    teller["runde1_avvik"] = len(gamle_ider)
    teller["runde1_avvik_beholdt"] = len(gamle_ider & nye_ider)
    teller["runde1_avvik_historiske"] = len(gamle_ider - nye_ider)
    teller["avvik_nye_nokler"] = len(nye_ider - gamle_ider)
    teller["kommuner_med_avvik"] = len({a["kommunenummer"] for a in avvik})
    for k, v in kontroll.items():
        teller["kildekontroll: " + k] = v
    teller["kommuner_med_sikre_avvik"] = len({o["kommunenummer"] for o in oversikt if o["sikker"]})
    teller["iks_selskaper"] = len({o["iks"]["organisasjonsnummer"] for o in oversikt if o["iks"]})
    teller["iks_selskaper_koblet"] = len({o["iks"]["organisasjonsnummer"] for o in oversikt if o["iks"] and o["mastere"]})
    kilder = iks_kilder(oversikt)
    teller["iks_dokumenter"] = sum(k["dokumenter"] for k in kilder)
    teller["kommuner_med_iks_kilde"] = len({kn for k in kilder for kn in k["eierkommuner"]})
    assert len(nye_ider) == len(avvik), "dublett i avvik-id-ene"
    UT.mkdir(exist_ok=True)
    (UT / "lokale-regler.json").write_text(json.dumps({"kilde": KILDE, "avvik": avvik}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    per_master = collections.Counter(a["master"] for a in avvik)
    (UT / "lokale-regler-oversikt.json").write_text(json.dumps({
        "beskrivelse": "Biblioteket over lokale regler fra kommunenes og de interkommunale selskapenes egne nettsider (uten lovdata.no), runde 2 "
                       "(2026-12-25), bare metadata, koblet til kommunemasterne med regler i lag_avvik.py. Alt er maskinelt foreslått og «mulig "
                       "lokal regel», unntatt postene i et kriterium som er målt sikkert (sikker = true, sikker_etter sier hvilket; "
                       "presisjon/maling-lokale-r2.json). Gyldigheten er ikke kontrollert. Tekstene publiseres ikke. Postene fra interkommunale "
                       "selskaper kobles ikke til en master (prosjekteierens avgjørelse 2026-12-25); selskapene står som kilde i iks_kilder. "
                       "Koblingsreglene er rettet i runde 3 (2026-12-25) og målt på nytt (maling_r3, presisjon/maling-lokale-r3.json): de sikre "
                       "holder terskelen, helheten gjør det ikke. Runde 4 (2026-12-26, målt 2027-01-01; maling_r4, presisjon/maling-lokale-r4.json) "
                       "la til en kildekontroll mot en innholdsprøve av kommunenes sider (avvik/innholdsprove-r4.json) og rettet koblingsmønstre; "
                       "verken helheten eller de sikre holdt terskelen i den målingen. Runde 5 (2027-01-02; maling_r5, presisjon/maling-lokale-r5.json) "
                       "rettet koblingsmønstrene, avgjorde typen for SFO- og eiendomsskattevedtekter (to juristagenter, enige) og innførte "
                       "forsiktig kobling: de sikre holder terskelen igjen (57/60), så postene i det sikre kriteriet står som sikre; helheten "
                       "holder ikke (43/60) og står som mulige. typer gir avvikstypen per master (egenbetaling = lokal pris).",
        "maling": maling and {k: maling[k] for k in ("dato", "terskel", "metode", "kriterier")},
        "maling_r3": maling_r3 and {k: maling_r3[k] for k in ("beskrivelse", "dato", "terskel", "metode", "kriterier")},
        "maling_r4": maling_r4 and {k: maling_r4[k] for k in ("beskrivelse", "dato", "terskel", "metode", "kriterier")},
        "maling_r5": maling_r5 and {k: maling_r5[k] for k in ("beskrivelse", "dato", "terskel", "metode", "kriterier")},
        "maling_runde1": {"kilde": "presisjon/maling-lokale.json", "merknad": "Målingen fra hjemmelsrunden 2026-12-24 (én juristagent per post, "
                          "populasjonen i runde 1). Erstattet av maling-lokale-r2.json for runde 2."},
        "kriterier": KRITERIER,
        "kilde": KILDE, "runde": 5, "generert": bibliotek.get("generert"), "antall_poster": len(oversikt),
        "teller": dict(teller), "per_master": dict(per_master.most_common()),
        "mulige_nivafeil": dict(nivafeil.most_common()),
        "iks_kilder": kilder,
        "ikke_koblet_per_grunn": dict(collections.Counter(re.sub(r"\(.*", "", o["regel"]).strip() for o in oversikt if not o["mastere"]).most_common(15)),
        "kontroll": {"utvalg": 60, "fro": 20261225, "reell_lokal_regel": [48, 60], "riktig_kommune": [60, 60], "tjenesteomrade": [46, 60],
                     "hjemmel_lest": [32, 40], "hjemmel_lest_fro": 20261226,
                     "merknad": "Skrapeagentens egen kontroll av runde 2 (lfx-kontroll-vurdering.json), én agent; filteret ble etterpå strammet mot "
                                "det samme utvalget. Ikke en uavhengig måling."},
        "poster": oversikt,
    }, ensure_ascii=False, separators=(",", ":")).replace("},{", "},\n{") + "\n", encoding="utf-8")
    print(json.dumps({"teller": dict(teller), "per_master": dict(per_master.most_common(25)), "nivafeil": dict(nivafeil.most_common())},
                     ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()

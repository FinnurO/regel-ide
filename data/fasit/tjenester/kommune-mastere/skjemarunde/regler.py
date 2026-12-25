"""Skjemarundens rettinger av tildelingsreglene (docs/41 §4). Leses av lag_kommune_mastere.py.

Rettingene er mønstre, ikke enkeltkort: juristrunde 1 (runde1-g1..g5.json) fant feil per klynge og per navnemønster, og reglene her retter
hele mønsteret. Fire slags regler:

- DELTE: delte klynger (samme format som DELTE i lag_kommune_mastere.py). Overstyrer DELTE og rettelser.json for samme klynge. En klynge
  som før hørte til én master, blir delt: omdirigeringer og utelatelser først, så «hvitelisten» for masteren, og til slutt en restregel.
  «@» i mastere betyr klyngens egen master (eller tilleggstype) slik den står i fasiten før skjemarunden.
- NAVN_UTELAT: navnemønstre som aldri er en handling i en tjeneste til innbyggeren (personalskjema, rekruttering av oppdragstakere),
  uansett klynge. Sjekkes før alt annet.
- TILLEGG_REGLER: navneregler i tilskuddsklyngene som sjekkes før tilleggstypenes navneregler (første treff gjelder; tom liste = ikke tildelt).
- UPLASSERT_REGLER: navneregler for skjema i klynger som ingen master eller type har (første treff gjelder).

En regel med tom liste betyr «ikke tildelt», med grunnen. Ingen regel her endrer en master; det gjør nivårunden (rettelser.json).
Mønstrene må gi samme svar i Python (re) og .NET (Regex), begge uten skille mellom store og små bokstaver.
"""


def r(navn, mastere, grunn=None):
    d = {"navn": navn, "mastere": list(mastere)}
    if grunn:
        d["grunn"] = grunn
    return d


def delt(*regler, utelat=None, utelat_grunn=None, modus="forste"):
    d = {"modus": modus, "utelat": utelat, "regler": list(regler)}
    if utelat_grunn:
        d["utelat_grunn"] = utelat_grunn
    return d


def kombo(typer, standard):
    """Regler for navn som nevner én eller flere bevillingstyper: alle typene navnet nevner (de største kombinasjonene først), og
    standard når navnet ikke nevner noen. typer er en liste av (master, mønster)."""
    from itertools import combinations
    regler = []
    for n in range(len(typer), 0, -1):
        for valg in combinations(typer, n):
            regler.append(r("".join(f"(?=.*({rx}))" for _, rx in valg), [m for m, _ in valg]))
    if standard is not None:
        regler.append(r(r".", list(standard)))
    return regler


SALG, SKJENK, SERV = ("alk-salg", r"\bsal\b|salg|\bsals|alkoholsal|butikk"), ("alk-skjenk", r"skjenk|skjænk"), ("serv-bevilling", r"servering")


# Grunner som går igjen.
G_ANSATT = "Skjema for ansatte, ledere eller oppdragstakere (personal og intern drift), ikke en handling i en tjeneste til innbyggeren."
G_HORING = "Høring eller innspill til en plan eller forskrift, ikke en sak i tjenesten."
G_SAMTYKKE = "Samtykke, informasjon eller driftsskjema i hverdagen, ikke en søknad eller melding i tjenesten."
G_REKRUTT = "Rekruttering av oppdragstakere (støttekontakt, avlaster, tilsynsfører og lignende), ikke en søknad om tjenesten."
G_MENY = "Menyside, samleside eller informasjon, ikke et skjema i tjenesten."
G_VAGEBYR = "Vann- og avløpsgebyr (avlesning, fritak, reduksjon, klage) har ingen master i lista (uklarhet)."
G_FORSOPLING = "Melding om forsøpling og forurensning (forurensningsloven §§ 28 og 37) har ingen master i lista (uklarhet)."
G_INGEN = "Ingen master i lista passer sikkert; står på uklarhetslista (docs/41 §9)."
G_KLAGE = "Plikt alle offentlige organer har (klage, innsyn, personvern); ikke en egen kommunemaster."

NAVN_UTELAT = [
    {"navn": r"timelist|timeregistrering|reiseregning|sykefrav|sjukefråv|\bAFP\b|vikarliste|internpost|onboarding|ringevikar|ekstravakt"
             r"|helgevakt|nyansatte|nytilsette|taushetserkl|teieplikt",
     "grunn": G_ANSATT},
    {"navn": r"bli (støtte|fritids|besøks)?(kontakt|avlaster|avløysar|tilsynsfør|tilsynsperson|oppdragstak|besøksvenn|fosterforeld"
             r"|beredskapsheim|beredskapshjem)|vil du bli|melder meg som|(å bli|arbeid som|oppdrag som|jobb som|interesse for oppdrag) "
             r"(støttekontakt|fritidskontakt|avlaster|avløysar|tilsynsfør|tilsynsperson|oppdragstak)|oppdragstak(ar|er)",
     "grunn": G_REKRUTT},
]

DELTE = {
    # [Ny, avgjørelsesrunden 2026-12-26, #600] Klage er en handling under masteren for vedtaket (docs/41 §4, kornethet). Klynga med generelle
    # klageskjema var tatt ut i sin helhet; en klage som navngir vedtaket, hører til masteren. Resten er fortsatt tatt ut med samme grunn.
    "k:klage-enkeltvedtak": delt(
        r(r"barnehageplass|tildelt plass|tildeling av plass", ["bhg-plass"]),
        r(r"kvalifiseringsprogram", ["sos-kvp"]),
        r(r".", [], G_KLAGE),
    ),
    # [Ny, avgjørelsesrunden 2026-12-26, #600] Overstyrer DELTE i lag_kommune_mastere.py: et samleskjema for å søke, endre eller si opp plass og
    # søke redusert betaling gjelder både plassen og betalingen (de to første reglene er nye; resten er som før).
    "k:barnehage-redusert-betaling": delt(
        r(r"kulturskol|kulturskule|friplass", ["skole-kulturskole"]),
        r(r"\bsfo\b|skolefritid", ["skole-sfo-betaling"]),
        r(r"(?=.*(s(ø|o)kj?e,? (om )?plass|s(ø|o)kj?e, endre|si opp|seie opp))(?=.*kjernetid)",
          ["bhg-plass", "bhg-redusert-betaling", "bhg-gratis-kjernetid"]),
        r(r"s(ø|o)kj?e,? (om )?plass|s(ø|o)kj?e, endre|si opp|seie opp", ["bhg-plass", "bhg-redusert-betaling"]),
        r(r"(?=.*kjernetid)(?=.*(redus|reduksjon|betaling))", ["bhg-redusert-betaling", "bhg-gratis-kjernetid"]),
        r(r"kjernetid", ["bhg-gratis-kjernetid"]),
        r(r"redus|reduksjon", ["bhg-redusert-betaling"]),
        utelat=r"refusjon|oppgjørsskjema|private barnehager",
        utelat_grunn="Oppgjør og refusjon til private barnehager, ikke søknad fra foreldrene.",
    ),
    # [Ny, avgjørelsesrunden 2026-12-26, #600] Klynga er ikke en tjeneste (feil og tips), men tilbakemelding på kommunens tilsynsrapport for en
    # barnehage er en handling i tilsynet (barnehageloven § 53). Resten står utildelt som før («ikke en tjeneste»).
    "k:feilmelding-tips": delt(
        r(r"(?=.*tilsyn)(?=.*barnehag)(?!.*(miljø|helsevern|statsforvalt))", ["bhg-tilsyn"]),
        r(r".", [], "Melding om feil og tips (drift og vedlikehold)."),
    ),
    # ------------------------------------------------------------------------------------------------ g1: barnehage og skole
    "k:barnehage-dispensasjon": delt(
        r(r"grunnbemanning", ["bhg-disp-grunnbemanning"]),
        r(r"(?=.*utdanning)(?=.*norm)", ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]),
        r(r"norm om bemanning", [], "«Norm om bemanning» kan være grunnbemanningen (§ 26) eller pedagognormen; navnet avgjør ikke (uklarhet)."),
        r(r"krav til (norm for )?personale", ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]),
        r(r"norm (for|om|frå|fra) pedagogisk|pedagognorm|forskrift om pedagogisk bemanning", ["bhg-disp-pedagognorm"]),
        r(r"(for|frå|fra) pedagogisk bemanning", ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]),
        r(r"utdanning|norsk", ["bhg-disp-utdanning"]),
        r(r".", ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]),
    ),
    "k:barnehage-plass": delt(
        r(r"høring|høyring|innspill", [], G_HORING),
        r(r"\bppt\b|pp-tjenest|pp-tenest|pedagogisk-psykologisk", ["skole-ppt"]),
        r(r"egenvurdering|egenkontroll|regeletterlevelse|opplysninger om organisasjonen|barnehagemyndig|barnehagemynde", ["bhg-tilsyn"]),
        r(r"godkjenning av ordinær|godkjenning etter annet lovverk", ["bhg-etablering", "bhg-driftsgodkjenning"]),
        r(r"eierskifte|endring av drift", ["bhg-driftsgodkjenning"]),
        r(r"dispensasjon frå krav om utdanning|dispensasjon fra krav om utdanning", ["bhg-disp-utdanning"]),
        r(r"dispensasjon", ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]),
        r(r"lavere pris|reduksjon av betaling", ["bhg-redusert-betaling"]),
        r(r"pensjonsutgifter|oppgjørsskjema", [], "Oppgjør og refusjon mellom kommunen og private barnehager, ikke en søknad om plass."),
        r(r"§ ?37|nedsatt funksjonsevne", ["bhg-tilrettelegging"]),
        r(r"kommunal bolig", ["bolig-bistand"]),
        r(r"filmopptak|lydopptak|jodtablett|henting|tillatelses|bokkass|bestill|\bIST\b|samtykke|kontaktinformasjon|kontaktopplysning"
          r"|barnehagemappe|barnemappe|samtaleskjema|oppstartsamtale|oppstartssamtale|samarbeid med foreldre|regningsmottaker"
          r"|registrering av barn og foreldre|hva koster", [], G_SAMTYKKE),
        r(r"skade|ulykke|varsling|trygt og godt|aktivitetsplikt", [], "Barnehagens interne avviks-, HMS- eller varslingsskjema."),
        r(r"kompetanse|barnehagelærerutdanning|stillingsprosent|årsplan|møteprotokoll|drøftingsmøte|ressursteam|barnehageteam"
          r"|oppvekstteam|veiledningsteam", [], G_ANSATT),
        r(r"ressurser|styrka tiltak", [], G_INGEN),
        r(r"plass|opptak|oppsig|oppseiing|si opp|permisjon|overflytt|søknad|søk|helseerkl|helsetilstand|barnets helse|helseskjema"
          r"|sommarbarnehage|sommerbarnehage|sommerstengt|portal|tilmelding|^barnehage$", ["bhg-plass"]),
        r(r".", [], G_INGEN),
    ),
    "k:barnehage-spesialpedagogisk": delt(
        r(r"eldrerådet|rådet for menneske", [], "Sak til eller valg av medlemmer i et kommunalt medvirkningsråd."),
        r(r"s(ø|o)kj?e eller endre plass", ["bhg-plass"]),
        r(r"skolebytte|plass ved spesialpedagogisk enhet|forsterka spesialpedagogisk avdeling|tilpassa opplæring", [], G_INGEN),
        r(r"skyss", ["bhg-skyss"]),
        r(r"te(ik|g)nspråk", ["bhg-spesped", "bhg-tegnsprak"]),
        r(r"(?=.*spesialpedagogisk)(?=.*spesialundervisning)", ["bhg-spesped", "skole-ito"]),
        r(r"i skolen|grunnskulen|grunnskolen|spesialundervisning", ["skole-ito"]),
        r(r"(?=.*31)(?=.*37)", ["bhg-spesped", "bhg-tilrettelegging"]),
        r(r"spesialpedagogikk", ["bhg-spesped"]),
        r(r"tilrettel|§ ?37|funksjonsevne", ["bhg-tilrettelegging"]),
        r(r".", ["bhg-spesped"]),
    ),
    "k:barnehage-tilskudd-private": delt(
        r(r"private barnehager - søknad om tilskudd|driftstilsk|tilskudd til private", ["bhg-tilskudd-private"]),
        r(r"toppet bemanning", ["tl-andre-tilskudd"]),
        r(r".", [], "Statlig øremerket tilskudd eller kompetansetilskudd som kommunen fordeler, ikke det lovpålagte driftstilskuddet."),
    ),
    "k:kulturskole": delt(
        r(r"stipend", ["tl-kulturstipend"]),
        r(r"bildebruk|helseopplysninger|brukerundersøkelse", [], G_SAMTYKKE),
        r(r"skulefri", ["skole-permisjon"]),
        r(r".", ["@"]),
    ),
    "k:sfo-plass": delt(
        r(r"medisin", [], G_SAMTYKKE),
        r(r"godkjenning av barnehagar", ["mhv-skole-bhg"]),
        r(r"betalingsreduksjon|rabatt", ["skole-sfo-betaling"]),
        # [Ny, avgjørelsesrunden 2026-12-26, #600] Felles foresattportal for barnehage og SFO: søknad om plass i begge.
        r(r"(?=.*(foresattportal|foreldreportal))(?=.*barnehage)(?=.*(s(ø|o)k|plass))", ["bhg-plass", "@"]),
        r(r"lokal forskrift|høyring|kvalitetsplan|tidsskjema|hva koster|registrering av personell|videreutdanning|henting"
          r"|overføringsskjema|styrket bemanning|slik søker", [], G_SAMTYKKE),
        r(r".", ["@"]),
    ),
    "k:sfo-redusert-betaling": delt(
        r(r"næringsfond", ["tl-naeringsfond"]),
        r(r"søskenmoderasjon", [], "Søskenmoderasjon er ikke inntektsgradert betaling; ingen egen master i lista."),
        r(r"(?=.*kjernetid)(?=.*barnehage)", ["skole-sfo-betaling", "bhg-redusert-betaling", "bhg-gratis-kjernetid"]),
        r(r"barnehage", ["skole-sfo-betaling", "bhg-redusert-betaling"]),
        r(r".", ["@"]),
    ),
    "k:skole-fravaer-vitnemal": delt(
        r(r"sykt barn|ulønnet permisjon", [], G_ANSATT),
        r(r"fraværsteam|hindre skulefråvær|felles forståing", [], "Oppfølging av skolefravær, ikke føring av fravær på vitnemålet."),
        r(r"utskriving", [], "Utskriving av en elev; ingen master i lista."),
        r(r"utover 14 dagar", ["skole-permisjon"]),
        r(r"deltakar opplæring og integrering", ["int-intro"]),
        r(r".", ["@"]),
    ),
    "k:skole-fritak-livssyn": delt(r(r"kultur, idrett og fritid", [], G_MENY), r(r".", ["@"])),
    "k:skole-fritak-vurdering": delt(
        r(r"fritak for vurdering/aktivitetar, tilrettelegging eksamen", ["skole-fritak-vurdering", "skole-fritak-livssyn", "skole-eksamen-tilrettelegging"]),
        r(r"nasjonale prøver|kartleggingsprøve", [], "Fritak fra nasjonale prøver og kartleggingsprøver har ingen master i lista (uklarhet)."),
        r(r".", ["@"]),
    ),
    # Runde 1 (jurist g1): godkjenning av et tilleggslokale er godkjenning av driften i lokalet, ikke etablering.
    "k:barnehage-godkjenning": delt(
        r(r"skole|skule|sfo|skolefritid|helsegodkjenning|trinn", ["mhv-skole-bhg"]),
        r(r"familiebarnehage|driftsgodkjenning|barnehagedrift|tilleggslokale", ["bhg-driftsgodkjenning"]),
        r(r"etablering|utvidelse", ["bhg-etablering"]),
        r(r"godkjenning", ["bhg-etablering", "bhg-driftsgodkjenning"]),
    ),
    "k:skole-bytte": delt(r(r"\bato\b", ["skole-ito", "skole-plass"]), r(r".", ["@"])),
    "k:skole-innmelding": delt(
        r(r"skulehus|utdanningspraksis|utdanningsprakis", [], "Ikke innskriving av elever."),
        r(r"hjemmet|heimen", ["skole-heimeopplaering"]),
        r(r".", ["@"]),
    ),
    "k:skole-permisjon": delt(
        r(r"ansatte|lokal forskrift", [], G_ANSATT),
        r(r"introduksjonsprogram|integreringsprogram|norskopplæring|opplæring i norsk", ["int-intro", "int-norsk"]),
        r(r"voksenopplæring|deltakar|inkluderingsenheten", [],
          "Permisjon fra voksenopplæringen: uklart om grunnskole for voksne eller opplæring etter integreringsloven."),
        r(r".", ["@"]),
    ),
    "k:skole-skolemiljo": delt(
        r(r"statsforvalteren", [], "Melding til Statsforvalteren (statlig håndheving), ikke kommunens aktivitetsplikt."),
        r(r"registrering av systemsak|varsling til skoleeier", [], G_ANSATT),
        r(r".", ["@"]),
    ),
    "k:barnehage-miljo": delt(
        r(r"varsling til barnehageeigar|registrering av systemsak", [], G_ANSATT),
        r(r".", ["@"]),
    ),
    "k:skole-spesialundervisning-ppt": delt(
        r(r"\bppt\b|pp-tjenest|pp-tenest|pedagogisk.psykologisk|pedagogisk rapport|EK0101", ["skole-ppt"]),
        r(r"voksen|vaksen", ["skole-voksne"]),
        r(r"skole med særskilt tilrettelagt", ["skole-ito", "skole-plass"]),
        r(r"spesialundervisning|individuel+t? tilrettelagt|\bito\b|særskilt tilrettelagt", ["skole-ito"]),
        utelat=r"innsyn i egen dokumentasjon|sikker digital post|spør oss",
        utelat_grunn="Innsyn, sikker post eller kontaktskjema, ikke en sak om sakkyndig vurdering.",
    ),
    "k:skoleskyss": delt(
        r(r"ledsager|reisefølge", ["skole-reisefolge"]),
        r(r"flyktning|fullmakt skyssgodtgjøring", [], "Gjelder ikke skoleskyss."),
        r(r".", ["@"]),
    ),
    "k:skolestart-utsatt-tidlig": delt(
        r(r"informasjonsskjema om barnet|skolestartundersøkelse", [], "Overføring av informasjon før skolestart, ikke utsatt eller tidlig skolestart."),
        r(r".", ["@"]),
    ),
    "k:voksen-grunnskole": delt(
        r(r"\bppt\b", ["skole-ppt", "skole-voksne"]),
        r(r"fritak.*(norsk|samfunnskunnskap)", ["int-fritak"]),
        r(r"egenmelding|eigenmelding|timebekreftelse|deltagerbekreftelse|henvendelse|opplasting av dokumentasjon|fritak", [],
          "Driftsskjema i voksenopplæringen eller fritak der ordningen ikke går fram av navnet."),
        r(r"(?=.*norsk)(?=.*(grunnskole|grunnskule|forberedende|\bfov\b))", ["int-norsk", "skole-voksne"]),
        r(r"norsk|samfunnskunnskap|lingu", ["int-norsk"]),
        r(r".", ["@"]),
    ),

    # ------------------------------------------------------------------------------------------------ g2: helse, sosial, bolig, barnevern
    "k:avlastning": delt(
        r(r"private avlastere", [], G_REKRUTT),
        r(r"bolig og avlastning", ["ho-avlastning", "ho-omsorgsbolig"]),
        r(r"avlast\w*/støttekontakt", ["ho-avlastning", "ho-stottekontakt"]),
        r(r".", ["@"]),
    ),
    "k:barnevern-bekymring": delt(
        r(r"tilsynsførerrapport|rapport fra tilsyn i fosterhjem|tilsynsrapport", ["bv-fosterhjem"]),
        r(r"hjelpetiltak", ["bv-hjelpetiltak"]),
        r(r"tilsynsperson|tilsyn under samvær|støtteperson|miljøarbeider|brobygger|rapport|oppdrag|botiltak|personalia|regningsskjema",
          [], G_ANSATT),
        r(r"voksne|samfunnssikkerhet|voldsrisiko|kommuneoverlegen|innen helse|grunnforhold|naturfare|rusmisbruk|tryggest|internt skjema"
          r"|til kommunen$", [], "Bekymringsmelding som ikke gjelder barn (voksne, helse, rus, naturfare eller samfunnssikkerhet)."),
        r(r"innsyn|klage|edialog", [], "Innsyn, klage eller kanal i en barnevernssak; navnet sier ikke hvilken tjeneste."),
        r(r"bekymring|melding|meldeskjema", ["@"]),
        r(r".", [], G_INGEN),
    ),
    "k:fosterhjem": delt(
        r(r"fosterhjemsveileder|tilsyn under samvær", [], G_ANSATT),
        r(r".", ["@"]),
    ),
    "k:fysio-ergo-logoped": delt(
        r(r"turnusfysioterapeut", [], G_ANSATT),
        r(r"(?=.*fysio)(?=.*ergo)", ["ho-fysio", "ho-ergo"]),
        r(r"fysio", ["ho-fysio"]),
        r(r"ergo", ["ho-ergo"]),
        utelat=r"frisk|logoped|ernæring",
        utelat_grunn="Frisklivssentral, logoped eller ernæringsfysiolog har ingen egen master i lista.",
    ),
    "k:helse-omsorgstjenester": delt(
        r(r"tilskudd til frivillige|tilskot til frivillig", ["tl-helse-velferd"]),
        r(r"avlastningshjem", ["ho-avlastning"]),
        r(r"koordinerte tjenester", ["ho-ip", "ho-koordinator"]),
        r(r"psykisk|rus", ["ho-psykisk-rus"]),
        r(r"helse|omsorg|pleie", ["ho-hjemmesykepleie", "ho-praktisk-bistand"]),
        utelat=r"bekymring|tilbakemelding|etikk|adgangskort|vikar|bustad|fullmakt|utdanning|avviksmelding|forbedringsmelding"
               r"|felles henvendelse|kontaktskjema|omsorgsplan|tildelingskriterier|veileder for tildeling|hvordan søke|slik søker",
        utelat_grunn="Melding, kontaktskjema, plan, veileder eller administrativt skjema, ikke en søknad om tjenesten.",
    ),
    "k:helsestasjon": delt(
        r(r"vaksin|covid|korona", ["ho-vaksine"]),
        r(r"jordmor|svangerskap", ["ho-svangerskap"]),
        r(r"helsestasjon|helseopplys|cos-p", ["ho-helsestasjon"]),
        utelat=r"legar|permisjon|pleiepenger|fri i forbindelse|yrkesvaksin|samarbeidsavtale|rekvisisjon|fastlege|tilsette|amming"
               r"|reisevaksin",
        utelat_grunn="Skjema for ansatte, samarbeidspartnere eller andre ordninger (også reisevaksine), ikke for innbyggeren.",
    ),
    "k:hjemmetjenester": delt(
        r(r"matombring", [], "Matombringing er som regel et betalt tilbud som bestilles, ikke et vedtak om praktisk bistand (uklarhet)."),
        r(r"reparasjon|feil eller mangler|overføring digital hjelpemiddel|fullmakt", [],
          "Hjelpemidler fra NAV Hjelpemiddelsentral (statlig ordning), ikke kommunens tjeneste."),
        r(r"fysisk tilrettelegging og tekniske", ["skole-fysisk-tilrettelegging"]),
        r(r"hjelpemid", ["ho-hjelpemidler"]),
        r(r"rehabilitering|ergoterapi|fysioterapi", ["ho-rehab"]),
        r(r"praktisk bistand", ["ho-praktisk-bistand"]),
        r(r"omsorgs|hjemmetjenest|heimeteneste", ["ho-hjemmesykepleie", "ho-praktisk-bistand"]),
        utelat=r"idrett",
        utelat_grunn="Ikke en helse- og omsorgstjeneste.",
    ),
    "k:kommunal-bolig": delt(
        r(r"tomt", ["tl-tomt"]),
        r(r"til utleie|for utleige|til utleige|leie ut|utleie av bolig til|utleige av bustad til|tilby|mulige utleie|potensielle"
          r"|tilgjengelig bolig|registrering av utleiebolig|bolig til leie|tilvis\w*avtale|utleigebustadar med", ["tl-utleie-bosetting"]),
        r(r"utleiebolig - registrering|ledig bolig|husleiestøtte", [], G_INGEN),
        r(r"kjøp av (kommunal )?bolig|kjøp av bolig|eie/leie|subsidiert|bolig for unge", [],
          "Salg av kommunale boliger eller boligordninger for unge: boligpolitisk tilbud, ikke bistand til vanskeligstilte."),
        r(r"samfunnshus", ["tl-leie-lokaler"]),
        r(r"refusjon for drift|montenegro|matrikkel|omdisponering fra fritidsbolig|strynesoga", [], "Ikke kommunal bolig."),
        r(r".", ["@"]),
    ),
    "k:norsk-samfunnskunnskap": delt(
        r(r"^norsk$|scale", [], "Språkvelger eller kartleggingsskjema i helsetjenesten, ikke norskopplæring."),
        r(r"bank ?id", ["bolig-bistand"]),
        r(r"studiespesialiserende|arbeidsinnvandr|statsborge", [],
          "Utenfor retten og plikten etter integreringsloven (betalt kurs, arbeidsinnvandrere eller statsborgerprøven)."),
        r(r"introduksjonsprogram", ["int-intro", "int-norsk"]),
        r(r".", ["@"]),
    ),
    "k:okonomisk-sosialhjelp": delt(
        r(r"råd og veiledning|rådgjeving|rådgivning", ["sos-radgivning"]),
        r(r"\bkvp\b", ["sos-kvp"]),
        r(r"skjemaside|kontakt- og kravskjema fra utleiere", [], G_MENY),
        r(r".", ["@"]),
    ),
    "k:omsorgsbolig": delt(
        r(r"innspill", [], G_HORING),
        r(r"anna kommunal bustad|kommunal bolig/omsorgsbolig", ["ho-omsorgsbolig", "bolig-bistand"]),
        r(r".", ["@"]),
    ),
    "k:omsorgsstonad": delt(
        r(r"avlastning, personleg assistanse", ["ho-avlastning", "ho-praktisk-bistand", "ho-omsorgsstonad"]),
        r(r".", ["@"]),
    ),
    "k:psykisk-helse-rus": delt(
        r(r"koronavirus|etikkråd|allmøte|høringsinnspill|temaplan|personalteam|legemiddelkurs", [],
          "Frivillige, arrangementer, etikkråd, høring eller personalskjema; ikke psykisk helse- og rustjenester."),
        r(r"boligsosial bistand", ["bolig-bistand"]),
        r(r"temakveld", ["tl-pamelding"]),
        r(r".", ["@"]),
    ),
    "k:startlan": delt(
        r(r"tilskudd|tilskot", ["bolig-startlan", "bolig-tilskudd"]),
        r(r".", ["@"]),
    ),
    "k:stottekontakt": delt(
        r(r"søknad som|stilling|engasjement|egenpresentasjon|interesseskjema|intervjuskjema|oppdragsavtale|personalskjema|stadfesting"
          r"|regning|rapport|miljøarbeider|tilsynsfører|avlastningshjem", [], G_REKRUTT),
        r(r"søknad om|søk om|behov for|tjeneste|helse og omsorg", ["@"]),
        r(r".", [], G_INGEN),
    ),
    "k:tilskudd-bolig": delt(
        r(r"kommunalt tilsette", ["tl-rekruttering"]),
        r(r"bygging|byggjing|helårs|heilårs|stimulering", ["tl-rekruttering"]),
        r(r"enøk|kommunalt tilsk|oppgradering av utleige|renovering", ["tl-andre-tilskudd"]),
        r(r".", ["@"]),
    ),
    "k:trygghetsalarm": delt(
        r(r".", [], "Trygghetsalarm har ingen master i lista: velferdsteknologi som mange kommuner leier ut, andre gir med vedtak "
                    "(uklarhet). Alarmoverføring til 110-sentralen er ikke trygghetsalarm."),
    ),

    # ------------------------------------------------------------------------------------------------ g3: plan, bygg, matrikkel, VA, miljø, brann
    "k:ansvarsrett": delt(
        r(r"ansvar for barn", [], "Erklæring om foreldreansvar i barnehage eller skole, ikke ansvarsrett i byggesak."),
        r(r"fakturering", [], G_VAGEBYR),
        r(r".", ["@"]),
    ),
    "k:bruksendring": delt(
        r(r"hybel", [], "Formidling eller utleie av hybler, ikke bruksendring etter pbl. § 20-1."),
        r(r"overnatting", ["brann-arrangement"]),
        r(r".", ["@"]),
    ),
    "k:byggesoknad": delt(
        r(r"sjø|havn|hamne|farvann|farvass", ["havn-tiltak"]),
        r(r"innsyn|førespurnad|forespørsel til|dette trenger ikke|^bolig, bygg og eiendom|språkutvikling|hol eik|oppstartsmøte", [],
          "Innsyn, generell henvendelse, informasjonsside eller annen ordning; ikke søknad om tillatelse."),
        r(r"saksbehandler", ["pbl-forhandskonferanse"]),
        r(r"fradeling / arealoverføring", ["matr-deling", "matr-arealoverforing"]),
        r(r"avløpsrenseanlegg", ["avl-utslipp", "pbl-tillatelse"]),
        r(r".", ["@"]),
    ),
    "k:dispensasjon-pbl": delt(
        r(r"renovasjon", ["renovasjon"]),
        r(r"norskferdighe", ["bhg-disp-utdanning"]),
        r(r"krav til personale", ["bhg-disp-utdanning", "bhg-disp-pedagognorm"]),
        r(r"pedagognorm", ["bhg-disp-pedagognorm"]),
        r(r"oljetank", ["oljetank"]),
        r(r"avk[øo]y?r", ["veg-avkjorsel", "veg-byggegrense"]),
        r(r"byggjegrens|byggegrens", [], "Dispensasjon fra byggegrensen: navnet sier ikke om grensen er i plan eller mot veg."),
        r(r"deling", ["matr-deling", "pbl-dispensasjon"]),
        r(r"utmark", ["motorferdsel"]),
        r(r"va-norm", ["va-tilknytning"]),
        r(r"regionale miljøkrav|fartsbegrensning|klausulering", [], "Annen hjemmel uten master i lista; ikke dispensasjon etter pbl."),
        r(r".", ["@"]),
    ),
    "k:ferdigattest-brukstillatelse": delt(r(r"avløp|utslepp", ["avl-utslipp"]), r(r".", ["@"])),
    "k:forhandskonferanse": delt(r(r"^planforhåndskonferanse", ["pbl-privat-plan"]), r(r".", ["@"])),
    "k:igangsettingstillatelse": delt(
        r(r"ledninger", ["va-tilknytning"]),
        r(r"gravearbeid", ["veg-graving"]),
        r(r".", ["@"]),
    ),
    "k:nabovarsel": delt(
        r(r"naboliste", ["matr-eiendomsinfo"]),
        r(r"tromsøbolig", [], "Varsel fra kommunens boligforetak om eget tiltak, ikke et skjema for innbyggeren."),
        r(r".", ["@"]),
    ),
    "k:plassering-ferdigstilt-tiltak": delt(
        r(r".", [], "Melding om tiltak unntatt søknadsplikt (pbl. § 20-5, byggesaksforskriften § 4-1) har ingen master i lista; "
                    "pbl-uten-ansvarsrett (§ 20-4) er feil for hele klyngen (uklarhet)."),
    ),
    "k:reguleringsplan-oppstart": delt(
        r(r"individuell plan|ansvarsgruppe", ["ho-ip", "ho-koordinator"]),
        r(r"^byggesak, arealplan og eiendom", [], G_MENY),
        r(r".", ["@"]),
    ),
    "k:tiltak-uten-ansvarsrett": delt(
        r(r"dispensasjon", ["@", "pbl-dispensasjon"]),
        r(r"arealoverføring", ["matr-arealoverforing"]),
        r(r"deling|matrikulering", ["matr-deling"]),
        r(r".", ["@"]),
    ),
    "k:renovasjon": delt(
        r(r"avfallsplan|sluttrapport", ["pbl-tillatelse"]),
        r(r"asbest", ["avfall-farlig"]),
        r(r"næringsavfall|næringskunder|kvote", [], "Næringsavfall er ikke kommunens lovpålagte husholdningsrenovasjon."),
        r(r"tilskudd|refusjon ved kjøp|støtteordning", ["tl-andre-tilskudd"]),
        r(r".", ["@"]),
    ),
    "k:matrikkel-arealoverforing": delt(r(r"synfaring|omdisponering", ["lb-omdisponering", "lb-deling"]), r(r".", ["@"])),
    "k:matrikkel-deling": delt(r(r"barnehage|\bsfo\b|elev", [], "Treff på ordet «deling»; ikke en matrikkelsak."), r(r".", ["@"])),
    "k:matrikkel-retting": delt(r(r"oppretting", ["matr-deling"]), r(r".", ["@"])),
    "k:kartbestilling": delt(r(r"va kartdata", [], "Ledningskart, ikke eiendomsinformasjon fra matrikkelen."), r(r".", ["@"])),
    "k:byggegrense-veg-dispensasjon": delt(
        r(r"fylkesveg", [], "Fylkeskommunen er vegmyndighet for fylkesveg."),
        r(r"avkjørsel|avkøyr", ["veg-avkjorsel", "@"]),
        r(r".", ["@"]),
    ),
    "k:graving-kommunal-veg": delt(
        r(r"sanitær", ["@", "va-tilknytning"]),
        r(r"oljetank", ["oljetank"]),
        r(r"vernede fartøy|privat eiendom", [], "Riksantikvarens tilskudd eller ledningspåvisning; ikke gravetillatelse."),
        r(r".", ["@"]),
    ),
    "k:beboerparkering": delt(
        r(r"p-app", [], "Klage på app, avtale eller faktura, ikke på parkeringsgebyr."),
        r(r"klage", ["park-gebyrklage"]),
        r(r"forfl?y?t?ningshemmede|forlytningshemmede|legeerklæring", ["park-forflytningshemmede"]),
        r(r"sykkelparkering", ["tl-andre-tilskudd"]),
        r(r"beboer", ["@"]),
        r(r".", [], "Leie av parkeringsplass eller periodekort (privatrettslig), ikke beboerparkering."),
    ),
    "k:parkering-forflytningshemmede": delt(
        r(r"tt-kort|transport(tj|t)eneste", ["tl-tt-kort"]),
        r(r"ordinært parkeringskort", [], "Ordinært parkeringskort, ikke tillatelse for forflytningshemmede."),
        r(r".", ["@"]),
    ),
    "k:tiltak-i-sjo": delt(
        r(r"havne og farvannsloven|flytende badstue", ["@"]),
        r(r"leie|kaier|arrangement", ["tl-leie-lokaler"]),
        r(r".", [], "Statlig lenke, kartlegging, spørsmål eller havnevesenets kontrollskjema; ikke søknad om tiltak i sjø."),
    ),
    "k:va-tilknytning": delt(
        r(r"mobil|telefon|bredbånd|kantin|matabonnement|sim kort|mport|eksternt personell|miljørapportering", [], G_ANSATT),
        r(r"(?=.*renovasjon)(?=.*(vann|avløp))", [], G_VAGEBYR),
        r(r"renovasjon", ["renovasjon"]),
        r(r"brøyte", ["tl-private-veier"]),
        r(r"sscec|skip", [], "Skipssanitærsertifikat, ikke vann og avløp."),
        r(r"feil|driftsmelding|va-kart|ledningskart|va-data|kommunedelplan|prisoversikt|abonnementsvilkår|regneark|sjekkliste"
          r"|spørreskjema|spørreundersøkelse", [], "Feilmelding, kart, plan, prisliste, vilkår eller kartlegging; ikke en handling i tilknytningen."),
        r(r"(?=.*tilsk(udd|ot))(?=.*avløpsanlegg)", ["tl-miljo-fiske"]),
        r(r"tilsk(udd|ot)", ["tl-andre-tilskudd"]),
        r(r"mindre avløpsanlegg|private? avløpsanlegg|utbetra avløpsanlegg|registrering av avløpsanlegg|kartlegging av avløpsanlegg|spredt",
          ["avl-utslipp"]),
        r(r"vass og avløpsanleggslova", ["va-privat-anlegg"]),
        r(r"olje- og fettutskil", ["avl-oljeholdig"]),
        r(r"avløpsgebyr|faktura|gebyrer", [], G_VAGEBYR),
        r(r".", ["@"]),
    ),
    "k:vannmaler": delt(
        r(r"avles|målarstand|målerstand|stipulert|fjernavleste", [], G_VAGEBYR),
        r(r"servicerapport", [], G_ANSATT),
        r(r".", ["@"]),
    ),
    "k:feiing-fyringsanlegg": delt(
        r(r"skorstein.*(oppføring|rehabiliter|montering|tiltak|reparasjon|løyve)|rehabilitering.*skorstein|oppføring.*skorstein", ["pbl-tillatelse"]),
        r(r"arrangement|campingplass", ["brann-arrangement"]),
        r(r"teieplikt|internt bruk|fakturering av oppdrag", [], G_ANSATT),
        r(r"panteordning|vedovn", ["tl-andre-tilskudd"]),
        r(r"vatn|vass|avløp|avlaup", [], G_VAGEBYR),
        r(r".", ["@"]),
    ),
    "k:slamtomming": delt(
        r(r"avløpsslam|kloakkslam|slam i jordbruket|bruk og lagring|lagring og bruk|bruk av slam|spredning av", [],
          "Melding om bruk av avløpsslam (gjødselvareforskriften) er ikke slamtømming; ingen master i lista (uklarhet)."),
        r(r"driftsmelding", [], G_MENY),
        r(r"vann|vass|kloakk", [], G_VAGEBYR),
        r(r"renovasjon", ["@", "renovasjon"]),
        r(r".", ["@"]),
    ),
    "k:utslippstillatelse-avlop": delt(r(r"oljeh[ae]ldig|påslepp", ["avl-oljeholdig"]), r(r".", ["@"])),
    "k:utslipp-oljeholdig": delt(r(r"tilkobling", ["va-tilknytning", "@"]), r(r".", ["@"])),
    "k:badeanlegg": delt(
        r(r"(?=.*ergoterapi)(?=.*fysioterapi)", ["ho-ergo", "ho-fysio"]),
        r(r"terapi|gruppetilbud", [], G_INGEN),
        r(r"leie|bruk av basseng", ["tl-leie-lokaler"]),
        r(r".", ["@"]),
    ),
    "k:frisor-tatovering": delt(
        r(r"^(?!.*(frisør|tatover|hudpleie|hulltak|holtak|piercing)).*solari", [], "Melding om solarium går til DSA, ikke kommunen."),
        r(r".", ["@"]),
    ),
    "k:meldepliktig-virksomhet-mhv": delt(
        r(r"skul|skol|barnehag", ["mhv-skole-bhg"]),
        r(r"støy", ["mhv-stoy"]),
        r(r"henvendelse", [], G_MENY),
        r(r".", ["@"]),
    ),
    "k:skole-barnehage-godkjenning-miljo": delt(
        r(r"egenmelding|egenrapportering|spørreskjema|tilsyn", [],
          "Tilsyn med helse og miljø i barnehager og skoler har ingen master i lista; godkjenning er en annen rolle (uklarhet)."),
        r(r"negativ helseinnvirkning", ["mhv-klage"]),
        r(r".", ["@"]),
    ),
    "k:stoy-anlegg": delt(r(r"^klage på støy", ["mhv-klage"]), r(r".", ["@"])),
    "k:skadedyr": delt(r(r"forsøpling", [], G_FORSOPLING), r(r".", ["@"])),
    "k:klage-forhold": delt(r(r"forureining og forsøpling", [], G_FORSOPLING), r(r".", ["@"])),
    "k:bal-brenning": delt(r(r"fyrverkeri", ["brann-fyrverkeri-avfyring"]), r(r".", ["@"])),
    "k:fyrverkeri-avfyring": delt(r(r"\bsal\b|salg|selge", ["brann-fyrverkeri-handel"]), r(r".", ["@"])),
    "k:horingssvar": delt(
        r(r"forhåndsuttal|førehandsuttal", [], "Forhåndsuttalelse før byggesøknad, ikke høring."),
        r(r"økonomi|budsjett|robek|organisering|sentralbord|digitalisering|17\.mai|v[oa]ld i nære|forskrift|arbeidsgiver|stedsnavn"
          r"|navnesak|websak|kompetanseløftet|miljøfyrtårn|stikk ut|helse- og omsorg|fylkestilhørighet|interpellasjon|alkohol|leikeplass"
          r"|trafikk|oppvekstplan|kjønns|klima- og miljø|boligpolitisk|kulturplan|kulturmiljøplan|transportplan|besøkssystem|naturmangf"
          r"|sektorplan|strategiplan", [], "Høring eller innspill om budsjett, organisering, forskrift, stedsnavn, temaplan eller intern sak; "
                                          "ikke medvirkning i planlegging etter plan- og bygningsloven."),
        r(r"areal|regulering|områdeplan|detaljplan|planprogram|kommuneplan|kommunedelplan|samfunnsdel|\bkpa\b|planforslag|ettersyn"
          r"|planområde|til planer|kommunal plan|innspel og merknad|^plan -|- plan$|plan, bygg", ["@"]),
        r(r".", [], "Generelt høringsskjema: navnet viser ikke at høringen gjelder en plan etter plan- og bygningsloven."),
    ),

    # ------------------------------------------------------------------------------------------------ g4: bevilling, landbruk, vilt, skatt, valg
    "k:alkohol-omsetningsoppgave": delt(
        r(r"(?=.*ambuler)(?=.*(enkelth|enkeltanl|ankeltanl))", ["alk-enkelt", "alk-ambulerende"]),
        r(r"ambuler", ["alk-ambulerende"]),
        r(r"enkelth|enkeltanl|ankeltanl|einskild", ["alk-enkelt"]),
        r(r"og -servering", ["alk-salg", "alk-skjenk"]),
        *kombo([SALG, SKJENK], ["alk-salg", "alk-skjenk"]),
    ),
    "k:bevilling-endring": delt(
        r(r"(?=.*(enkelt anledning|fotball|\bvm\b))(?=.*servering)", ["alk-enkelt", "serv-bevilling"]),
        r(r"enkelt anledning|fotball|\bvm\b", ["alk-enkelt"]),
        *kombo([SALG, SKJENK, SERV], ["alk-salg", "alk-skjenk", "serv-bevilling"]),
    ),
    "k:bevilling-styrer-stedfortreder": delt(
        r(r"råd og utval|råd og utvalg|folkevald", [], "Folkevalgtes samtykke til å la seg velge til styrer, råd og utvalg; ikke en tjeneste."),
        r(r"^(?=.*(daglig leder|dagleg leiar|servering))(?!.*(skjenk|\bsal\b|salg|\bsals))", ["alk-salg", "alk-skjenk", "serv-bevilling"]),
        *kombo([SALG, SKJENK, ("serv-bevilling", r"servering|daglig leder|dagleg leiar")], ["alk-salg", "alk-skjenk"]),
    ),
    "t:bevilling": delt(r(r".", ["alk-salg", "alk-skjenk", "serv-bevilling"])),
    "t:bevillinge-eksisterende-endrede-godkjenning-vilkar": delt(r(r".", ["alk-salg", "alk-skjenk", "serv-bevilling"])),
    "k:salgsbevilling": delt(
        r(r"enkelt anledning", ["alk-enkelt"]),
        r(r"skjenk|omsetjingsoppgåve", ["alk-salg", "alk-skjenk"]),
        r(r".", ["@"]),
    ),
    "k:skjenkebevilling": delt(
        r(r"^næring og landbruk", [], G_MENY),
        r(r"\bvm\b", ["alk-enkelt"]),
        r(r"einskild- og utvida", ["alk-enkelt", "alk-skjenk"]),
        r(r"arrangement|lukka|lukket", ["alk-enkelt", "alk-ambulerende"]),
        r(r"einskild", ["alk-enkelt"]),
        r(r"\bsal\b|salg|\bsals", ["alk-salg", "alk-skjenk"]),
        r(r".", ["@"]),
    ),
    "k:serverings-og-skjenkebevilling": delt(
        r(r"^🏡", [], G_MENY),
        r(r"kunnskapstest", ["alk-kunnskapsprove", "serv-etablererprove"]),
        r(r"for virksomhet som har serveringsbevilling", ["alk-skjenk"]),
        *kombo([SALG, SKJENK, SERV], None),
    ),
    "k:skjenkebevilling-ambulerende": delt(
        r(r"avlastning|miljøtjeneste", ["ho-avlastning"]),
        r(r"einskild|enkeltløyve|enkeltanledning|åpne arrang", ["alk-enkelt", "alk-ambulerende"]),
        r(r".", ["@"]),
    ),
    "k:skjenkebevilling-enkelt-anledning": delt(r(r"leige av rom", ["tl-leie-lokaler"]), r(r".", ["@"])),
    "k:skjenkebevilling-enkelt-anledning-ambulerende": delt(
        r(r"utvida skjenkeløyve|for ein periode", ["alk-enkelt", "alk-ambulerende", "alk-skjenk"]),
        r(r"ope arrangement", ["alk-enkelt", "alk-ambulerende"]),
        r(r"enkelt|einskild|bestemt anledning|enkelth|periode|lukket selskap|åpent arrangement", ["alk-enkelt"]),
        r(r"ambuler", ["alk-ambulerende"]),
        modus="alle",
    ),
    "k:skjenkebevilling-utvidelse": delt(
        r(r"uteservering", ["tl-torg"]),
        r(r"\bvm\b", ["alk-enkelt"]),
        r(r"(?=.*(\bsal\b|salg|\bsals))(?=.*servering)", ["alk-salg", "alk-skjenk", "serv-bevilling"]),
        r(r"\bsal\b|salg|\bsals", ["alk-salg", "alk-skjenk"]),
        r(r".", ["@"]),
    ),
    "k:kunnskapsprove-etablererprove": delt(
        r(r"alkoholloven og/eller serveringsloven", ["alk-kunnskapsprove", "serv-etablererprove"]),
        r(r"kunnskapspr", ["alk-kunnskapsprove"]),
        r(r"etabler[ae]r", ["serv-etablererprove"]),
        modus="alle",
    ),
    "k:driveplikt-fritak": delt(r(r"bo- og driveplikt", ["lb-driveplikt", "lb-konsesjon"]), r(r".", ["@"])),
    "k:eiendomsskatt-fritak": delt(r(r"§ ?28|paragraf 28", ["eskatt-ettergivelse"]), r(r".", ["@"])),
    "k:eiendomsskatt-ettergivelse": delt(r(r"klage, fritak", ["eskatt-klage", "eskatt-fritak", "eskatt-ettergivelse"]), r(r".", ["@"])),
    "k:eiendomsskatt-klage": delt(
        r(r"^inntaksteam|tiltaksteam|tilskudd for betaling|søk i eiendomsskattelistene", [], "Ikke klage på eiendomsskatt."),
        r(r"utsettelse eller reduksjon", ["eskatt-ettergivelse"]),
        r(r"opplysning(ar|er) til taksering|taksering av næring", [], "Opplysninger til allmenn taksering; ingen master for taksering."),
        r(r".", ["@"]),
    ),
    "k:husdyrgjodsel": delt(
        r(r"plantevern|kunstgjødsel", [], "Plantevernmidler eller kunstgjødsel er ikke gjødselforskriften; ingen master i lista."),
        r(r"legionella", ["mhv-kjoletarn"]),
        r(r".", ["@"]),
    ),
    "k:landbruk-tilskudd": delt(
        r(r"gammelofvatn|kraftverk|opphjelp av fisk", ["tl-miljo-fiske"]),
        r(r"skogkultur", ["lb-skogfond", "lb-nmsk"]),
        r(r"synfaring|sjekkliste", [], G_ANSATT),
        r(r"smil|spesielle miljøtiltak", ["lb-smil"]),
        r(r"drenering", ["lb-drenering"]),
        r(r"sykdom|sjukdom|sykdomsavløsning", ["lb-avlosning"]),
        r(r"produksjonstilsk|produksjonstilskot", ["lb-produksjonstilskudd"]),
        r(r"skog|nmsk", ["lb-nmsk"]),
        r(r"regionalt miljø|\brmp\b", ["lb-rmp"]),
        r(r"tidligpensjon|produksjonssvikt", [], "Statlig ordning (statsforvalteren eller Landbruksdirektoratet), ikke en kommunal master i lista."),
        r(r".", [], "Kommunalt landbruksfond eller annet lokalt tilskudd; ikke en lovpålagt master."),
        utelat=r"arbeidsmiljø|medarbeid|elevers|barns",
        utelat_grunn="Ikke et landbruksskjema.",
    ),
    "k:nydyrking": delt(
        r(r"synfaring", [], G_ANSATT),
        r(r"tilskudd|tilskot|landbruksfond", ["tl-naeringsfond"]),
        r(r".", ["@"]),
    ),
    "k:landbruksveg": delt(
        r(r"vurderingsskjema|handsaming", [], G_ANSATT),
        r(r"vedlikehold", ["lb-skogfond"]),
        r(r"tilskudd til vegbygging", ["lb-landbruksveg", "lb-nmsk"]),
        r(r".", ["@"]),
    ),
    "k:motorferdsel": delt(
        r(r"^(?!.*utanfor nasjonalpark).*(nasjonalpark|verneområd|verneforskrift|\bsvr\b)", [],
          "Motorferdsel i verneområder avgjøres av verneområdestyret etter verneforskriften, ikke av kommunen."),
        r(r"^næring og landbruk|^🍀|bålregler", [], G_MENY),
        r(r".", ["@"]),
    ),
    "k:omdisponering-jord": delt(r(r"deling", ["lb-omdisponering", "lb-deling"]), r(r".", ["@"])),
    "k:sporsmal-politikere": delt(
        r(r"spørretim|spørjetim|spørrehalvtim|spørsmål til (kommunestyret|formannskapet|de folkevalgte)|forslagskass", [],
          "Innbyggerspørsmål til spørretimen eller forslagskasse: ikke innbyggerforslag etter kommuneloven § 12-1 (krever underskrifter "
          "og gir plikt til behandling); ingen master i lista."),
        r(r".", [], "Skjema for folkevalgte, verv i ungdomsråd eller eldreråd, eller generell henvendelse; ingen tjeneste til innbyggeren."),
    ),
    "k:valg-manntall": delt(
        r(r"ungdomsråd|valgfag|tilvalgsfag|brukervalg|stille til valg", [], "Treff på ordet «valg»; ikke stemmegivning eller manntall."),
        r(r".", ["@"]),
    ),
    "k:vernskog-hogst": delt(
        r(r"alle skjema|diverse skjema|skjemaer om skogbruk|^næring, etablering|søk om tilskudd landbruk og skogbruk|skogbruksplanlegging"
          r"|resultatkartlegging|endring av treslag", [], "Lenkesamling, statlig ordning eller kommunens kontrollarbeid; ikke melding om hogst i vernskog."),
        r(r"kommunalt tilskot", [], "Kommunalt tilskudd til manuell hogst; ingen master i lista."),
        r(r"(?=.*refusjonskrav skogfond)(?=.*tilskudd)", ["lb-skogfond", "lb-nmsk"]),
        r(r"tilskudd|tilskot|skogsdrift", ["lb-nmsk"]),
        r(r"(?=.*hogst)(?=.*meld)", ["@"]),
        r(r".", [], G_INGEN),
    ),
    "k:vilt-felling": delt(
        r(r"skadet vilt|påskutt|skadeskutt|ettersøk", ["vilt-ettersok"]),
        r(r"jaktrapport|kvotefri|skudd mot|sett hjort|felte og sette", ["vilt-fellingstillatelse"]),
        r(r"elgjakt|rådyrjakt|grunneiertillatelse", [], "Kommunen som grunneier som tillater jakt (privatrettslig), ikke skadefelling."),
        r(r"erstatning|mannskap|viltnemnd|grevlingfeller", [], "Statlig rovvilterstatning, verv eller utlån av feller; ikke skadefelling."),
        r(r".", ["@"]),
    ),
    "t:nodforing-radyr": delt(r(r".", [], "Nødforing av rådyr krever tillatelse fra Mattilsynet (statlig ordning), ikke skadefelling.")),

    # ------------------------------------------------------------------------------------------------ g5: hele tilleggsklynger
    "k:leie-lokaler-anlegg": delt(
        r(r"ipad|nettbrett|pc til folkevalgt|pleiepeng|pleiepengar|pleie-/opplæring|drøftings|lokale forhandling|bedriftshytt"
          r"|bedriftsleilegheit|leiebil|elektriske anlegg|sprinkel|kartlegging av lokale kunstnere", [], G_ANSATT),
        r(r"^(utleigereglar|ordensreglar|rutine)", [], G_MENY),
        r(r"sykepleiefond", ["tl-legat"]),
        r(r"tøybleier", ["tl-miljo-fiske"]),
        r(r"bleieavtale", [], G_INGEN),
        r(r"leie.?(før|til).?eie|leige før eige", [], "Leie-til-eie er et boligsosialt tilbud, ikke leie av lokaler; om det er bolig-bistand "
          "eller startlån, er uavklart (uklarhetslista, docs/41 §9)."),
        r(r"anleggsprosjekt|nye idretts|førehandsgodkjenning|anleggstiltak|investeringer i (idretts|kultur)anlegg|langsiktige behov"
          r"|sjekkliste av idrettsanlegg|rapportskjema for nærmiljøtiltak", ["tl-spillemidler"]),
        r(r"strømutgifter|lånegaranti", ["tl-idrett"]),
        r(r"anleggsstøy", ["mhv-stoy"]),
        r(r"bobleanlegg", ["mhv-badeanlegg"]),
        r(r"mindre avlaupsanlegg", ["avl-utslipp"]),
        r(r"ledningsanlegg", ["veg-graving"]),
        r(r"wedding", ["vigsel"]),
        r(r"renseanlegg|miljøanlegg|lydanlegg|godkjenning av lokale$|ledige lokaler|sjekkliste etter leige|sjekkliste idrettsanlegg", [],
          "Ikke leie av kommunale lokaler (avfallsanlegg, støymelding etter lokal forskrift, næringslokaler eller kontrollskjema); ingen sikker master."),
        r(r".", ["@"]),
    ),
    "k:felling-traer-kommunal-grunn": delt(
        r(r"vernskog", ["lb-vernskog"]),
        r(r"tildeling av kommunal bolig", ["bolig-bistand"]),
        r(r"kommunal bolig|lokale forhandling", [], "Ikke trefelling: vedlikehold i kommunal bolig eller lønnsforhandlinger."),
        r(r"opptak ved anna", ["skole-plass"]),
        r(r"kulturpris", ["tl-kulturpris"]),
        r(r"idrettsanlegg", ["tl-leie-lokaler"]),
        r(r".", ["@"]),
    ),
    "k:bosetting-flyktninger": delt(
        r(r"praksisplass|arbeidspraksis|jobb til", ["int-intro"]),
        r(r"tilskudd|rapport", ["tl-integrering"]),
        r(r"frivillig", ["tl-frivillighet"]),
        r(r"sosiale ytelser", ["sos-okonomisk"]),
        r(r"fritidsbustad|billån|flyktninghelsetjenesten|selvbosetting|sjølbusetting", [],
          "Ikke utleie av bolig til bosetting (plansak, lån, henvisning eller selvbosetting); ingen sikker master."),
        r(r"bolig|bustad|husvære|husrom", ["@"]),
        r(r".", [], G_INGEN),
    ),
    "k:frivillighet-registrering": delt(
        r(r"ufrivillig deltid|lange vakter|kartlegging av ansatte|løn- og personal", [], G_ANSATT),
        r(r"integreringsarbeid", ["tl-integrering"]),
        r(r"strakstiltak|kultur og frivilligformål", ["tl-kulturmidler"]),
        r(r"^lag og|kommunedelplan|frivillighet og innbyggersamarbeid|fritidsulykkeforsikring", [], G_MENY),
        r(r".", ["@"]),
    ),
    "k:torg-salgsplass": delt(
        r(r"kommunetorget|servicetorget|drøftingsmøte", [], "Kontaktskjema til servicekontoret eller internt referat; ikke torgplass."),
        r(r"legging av ledning", ["veg-graving"]),
        r(r".", ["@"]),
    ),
    "k:familie-henvendelse": delt(
        r(r"oppdragstakere|brukerundersøkelse|innsynsbegjæring", [], "Timeliste, brukerundersøkelse eller innsynsbegjæring; ikke en handling i tilbudet."),
        r(r".", ["@"]),
    ),
    "k:fiske": delt(r(r"fond|tilskot", ["tl-miljo-fiske"]), r(r".", ["@"])),
    "k:kulturpris-forslag": delt(
        r(r"kommunedelsutval", [], "Forslag til medlem i et politisk utvalg, ikke en pris."),
        r(r"utviklingsstipend", ["tl-kulturstipend"]),
        r(r".", ["@"]),
    ),
    "k:pamelding-arrangement": delt(
        r(r"skjenk", ["alk-enkelt"]),
        r(r"pårør(ende|ande)-?(skole|skule|kurs)", ["ho-parorende-veiledning"]),
        r(r"inn på tunet for personer med demens", ["ho-dagaktivitet-demens"]),
        r(r"^brann - melding om arrangement", ["brann-arrangement"]),
        r(r"arbeidsforhold|permisjon til kurs|valgmedarbeider|legemiddelkurs|spesialister i allmennmedisin|oppvekstkonferanse|fagdag om", [], G_ANSATT),
        r(r"valgfag|fremmedspråk/fordypning", [], "Fagvalg er en del av grunnskoleopplæringen, ikke et frivillig kurs; ingen master passer."),
        r(r"politiet\.no|radioaktivitet|statped", [], "Statlig ordning, ikke kommunens tilbud."),
        r(r"tilrettelagt aktivitet|arbeid/aktivitet \(åoa\)|transport til arbeid, aktivitet", [],
          "Dag- og arbeidstilbud i helse og omsorg (vedtak), ikke påmelding; ingen master dekker dagtilbud generelt (uklarhetslista)."),
        r(r"kommunedelplan for idrett|handlingsprogram for idrett", ["pbl-medvirkning"]),
        r(r"spaserstokk", ["tl-seniormidler"]),
        r(r"aktivitetskort for minstepensjonister", ["tl-seniormidler"]),
        r(r"aktivitetskort|aktivitetskasse", ["tl-fritidskasse"]),
        r(r"arrangementsgaranti|arrangementspott|utbetalingsanmodning ved tildelt|innrapportering av prosjekt og arrangement"
          r"|kultur- og idrettsarrangement - søknad", ["tl-arrangement"]),
        r(r"arrangement på (kommunal grunn|offentlig sted)|kommunalt areal|kommunal grunn til arrangement|løyve til arrangement"
          r"|arrangementstillatelse|tillatelse til arrangement|^søknad om arrangement|avvikling av arrangement|søknad om gjennomføring"
          r"|arrangement - utendørs|ansvar for offentlig arrangement|sommararrangement på|lån av 1900-huset", ["tl-leie-lokaler"]),
        r(r"kalender|omtale på kommunens|^meld inn arrangement|innmeldingsskjema for arrangement|registrering av arrangement"
          r"|arrangementer - søknadsskjema", [], "Innmelding av arrangement til kommunens kalender; publisering, ikke et tilbud."),
        r(r"melding om arrangement|arrangement - melding|arrangementsmelding|meldeskjema for", [],
          "Generelt meldeskjema for arrangement (brann, areal, eventuelt skjenking og mat); flere mulige mål."),
        r(r"billettsalg|samarbeidsavtale|møteplasser og aktiviteter for næringslivet|badeplasser og aktiviteter", [], G_MENY),
        r(r".", ["@"]),
    ),
}

# Tilskuddsklyngene (k:kultur-tilskudd, k:tilskudd-annet, k:naeringsfond): disse reglene går foran navnereglene for tilleggstypene.
# Første treff vinner. Rapporter om bruk av et tilskudd følger tilskuddets tema; rapporter uten tema blir ikke tildelt.
TILLEGG_REGLER = [
    # Ikke tilbud til innbyggere: personal, rekruttering, statlige og fylkeskommunale ordninger, oversiktssider, høringer.
    r(r"- intern|^internskjema|tilsette|utdanningspermisjon|skjermbrille|databrille|leiargrupp|fond for rekruttering, utvikling og omstilling"
      r"|oppdrag som støtte|frå støtte/treningskontakt|fastlegar|hms-midler|kompetanseheving helse", [], G_ANSATT),
    r(r"verna kulturminne i vestland|freda samiske kulturminner|fylkeskommun|mrfylke|støtteregister|kommunalt rusarbeid"
      r"|svikt i honningproduksjon|radioaktivitet|politiet\.no|nasjonal tilskuddsordning|utredning og prosjektering|utgreiing og prosjektering", [],
      "Fylkeskommunal, samisk eller statlig ordning (Landbruksdirektoratet, Helsedirektoratet, Husbanken, Brønnøysund) eller en ordning der "
      "kommunen selv er søker; ikke kommunens eget tilbud."),
    r(r"^høyring|høringsinnspill", [], "Høringsinnspill til forskrift, ikke en søknad om tilskudd."),
    r(r"^(utleigereglar|ordensreglar|retningslinjer|kommunedelplan)|tilskuddsportalen|^tilskuddsordninger$|søkbare tilskuddsordninger"
      r"|^kommunalt tilskudd$|^tilskudd og (priser|støtte|erstatninger)$|^tilskudd, priser, legater|kultur søknader, tilskudd, midler"
      r"|^lag og organisasjoner$|^lag og foreninger$|^kommunale priser og stipend$|^priser og stipender$", [], G_MENY),
    r(r"gravstøtte|midlar frå fau|ettersending av dokumentasjon|lavinntekt|private barnehagar", [], G_INGEN),
    r(r"studier innen helse|helse- og sosialfag", ["tl-rekruttering"]),
    r(r"sosiale entrepren", [], "Tilskudd til sosiale entreprenører: om det er et tiltak for barn og unge, er uklart (runde 1, g5)."),
    # Statlige landbrukstilskudd med egen master.
    r(r"drenn?eringstilskudd", ["lb-drenering"]),
    r(r"taubane|tilskudd til ve[ig]bygging|tettere planting", ["lb-nmsk"]),
    # Temaer som ellers havner på feil type.
    r(r"innvandr|flerkulturell|integrering|imdi", ["tl-integrering"]),
    r(r"spaserstokk|\beldre\b", ["tl-seniormidler"]),
    r(r"privat ve[gi]\b|private ve(ger|gar|ier)|vedlikehold av vei|brøytefond", ["tl-private-veier"]),
    r(r"^(?!.*kultur).*(etableringstilsk|etableringstilskot|etablering av (foretak|arbeidsplasser)|tilskudd til etablering i|kraftfond|flåtefond"
      r"|næringsutvikling|næringsliv|næringsfond)", ["tl-naeringsfond"]),
    r(r"enøk|varmepumpe|el-?sykkel|elbil|piggdekk|plastpresse|fremmed(e plante)?arter|piggtråd|naturforbedrende|grønt fond", ["tl-miljo-fiske"]),
    r(r"le(i)?keplass", ["tl-naermiljo"]),
    r(r"løype|turstier", ["tl-idrett"]),
    r(r"familie- og ungdomsstøtte", ["tl-familiens-hus"]),
    r(r"langtidsleie|leie av utstyr", ["tl-leie-lokaler"]),
    # Stipend.
    r(r"kultur- og idrettsstipend|idrett- og kulturstipend|idretts- og kulturstipend", ["tl-kulturstipend"]),
    r(r"^(?=.*stipend)(?=.*idrett)(?!.*etablerar)", ["tl-idrettsstipend"]),
    r(r"stipend til utdanning|stipend videregående", ["tl-utdanningsstipend"]),
    r(r"(?=.*stipend)(?=.*(utøver|kunstner|kunstnar|arbeidsstipend|diversestipend|musikk|utviklingsstipend))", ["tl-kulturstipend"]),
    # Fritidskasse, ungdom, barn og unge, helse og velferd.
    r(r"fritidsstipend|kontingent- og utstyrskasse|familiekort|faste fritidsaktivitet|støtte til fritidsaktiviteter|støtte til fritid$"
      r"|fritidskasse", ["tl-fritidskasse"]),
    r(r"barne ?- ?og ungdomsaktivitet", ["tl-barn-unge"]),
    r(r"ungdomsråd|ungdomsaktivitet|ungdom 13|av og for unge|kursmidlar ungdom", ["tl-ungdomsmidler"]),
    r(r"barn og ungdom|barn og unge|barne- og ungdom|barn/ungdom|ferieaktivitet|transportmidlar for ungdom - ltu$|allemed|sommerjobb"
      r"|sosiale entrepren", ["tl-barn-unge"]),
    r(r"^(?=.*funksjonsnedsett)(?!.*(barn|unge|ungdom|6-19))", ["tl-helse-velferd"]),
    r(r"^(?!.*(stipend|legat)).*(helse- og (sosial|velferd)s?formål|helse og velferd|velferdsmidler|stort hjelpebehov)", ["tl-helse-velferd"]),
    # Arrangement og kultur.
    r(r"festival|idrettsar(rangement)?|underskotsgaranti|underskuddsgaranti|arrangementsstøtte|^(?!.*prosjekt).*arrangement", ["tl-arrangement"]),
    r(r"^(?=.*(kultur.{0,15}idrett|idrett.{0,15}kultur))(?!.*(stipend|anlegg|kulturmidler - idrett|til idrettsformål|kulturmidlar 2026 - idrett|kulturbygg))",
      ["tl-kulturmidler"]),
    r(r"^(?!.*idrett).*(kulturarrangement|kulturprosjekt|kultur.{0,25}prosjekt|prosjekt.{0,25}kultur|kulturtilsk|kulturmid|kulturformål|kulturminne"
      r"|kulturmiljø|frivillighetsfond|frivillighetsmidler|tilskudd til frivillig arbeid|frivillige lag, organisasjoner og stiftel"
      r"|tilskuddsmidler tildelt fra .*kulturf)", ["tl-kulturmidler"]),
    r(r"nærmiljø|bydel", ["tl-naermiljo"]),
    # Rapport uten tema.
    r(r"rapport", [], "Rapport om bruk av et tilskudd der navnet ikke sier hvilket; typen kan ikke avgjøres."),
]

# Skjema i klynger uten master eller type (og som ikke er «ikke tjeneste»-klynger): bare navn som sikkert hører til én master.
UPLASSERT_REGLER = [
    r(r"innbygg(ar|er|jar)initiativ", ["innbyggerforslag"]),
    r(r"påsl(e|i)pp av (olje|feitt|fett)|(olje|feitt|fett)(haldig|holdig) avløpsv|fettutskil", ["avl-oljeholdig"]),
    r(r"påkobling til kommunalt vannverk", ["va-tilknytning"]),
    r(r"ppt.{0,3}(voksne|vaksne)|tilvising til ppt|henvisning til ppt", ["skole-ppt"]),
    r(r"økonomisk rådgiv|gjeldsrådgiv", ["sos-radgivning"]),
    r(r"kvalifiseringsprogram", ["sos-kvp"]),
    r(r"filmframvisning|kinokonsesjon|konsesjon for visning av film", ["film-konsesjon"]),
    r(r"felling av skadegås", ["vilt-skadefelling"]),
    r(r"^søknadskjema - viltfond|viltstellmidler|viltnemdsmidler", ["vilt-fond"]),
    r(r"skogfond", ["lb-skogfond"]),
    r(r"^landbruk - produksjonstilskot", ["lb-produksjonstilskudd"]),
    r(r"endring av vald", ["vilt-vald"]),
    r(r"for en enkelt anledning|skjenking under fotball-vm", ["alk-enkelt"]),
    r(r"endringar for sals-/skjenkeløve", ["alk-salg", "alk-skjenk"]),
    r(r"^skjenkebevilgning \(pdf\)|skjenkeavgift", ["alk-skjenk"]),
    r(r"^søknad om serveringstillatelse", ["serv-bevilling"]),
    r(r"reservasjon av tid for (hjemmestemming|tidligstemming)", ["valg"]),
    r(r"krav om endring av (matrikkelen|bygningstype)", ["matr-retting"]),
    r(r"samanføying av tinglyste matrikkeleiningar", ["matr-sammenslaing"]),
    r(r"^(?!.*registrer).*((bolig|bustad|bustads)tomt|tomt i (kommunale )?bustadfelt)", ["tl-tomt"]),
    r(r"bistand til vanskeligstilte på boligmarkedet|^boligbistand - søke|^søknad om kommunalbolig|^søknad om sosialbustad|henvisning til boliggruppa"
      r"|^kommunale boligtilbod", ["bolig-bistand"]),
    r(r"ledsagerbe(v|b)is", ["tl-ledsagerbevis"]),
    r(r"løyve - hamnelova", ["havn-tiltak"]),
    r(r"tilsyn i barnehage \(kf-250\)", ["bhg-tilsyn"]),
    # [Ny, avgjørelsesrunden 2026-12-26, #600] Kommunens tilsyn med barnehagene (barnehageloven § 53), ikke miljørettet helsevern.
    r(r"(?=.*tilsyn)(?=.*barnehag)(?!.*(miljø|helsevern|statsforvalt))", ["bhg-tilsyn"]),
    r(r"samarbeidsavtale for § ?37", ["bhg-tilrettelegging"]),
    r(r"feie- og tilsynstjenesten - melding|søknad om feiefritak", ["brann-feiing"]),
    r(r"grunnskule for vaksne", ["skole-voksne"]),
    r(r"privat grunnskuleopplæring i heimen", ["skole-heimeopplaering"]),
    r(r"bytte av nærskole|tilbakeføring til nærskole", ["skole-plass"]),
    r(r"^samisk opplæring", ["skole-samisk"]),
    r(r"fratrekk på vitnemålet", ["skole-fravaer"]),
    r(r"^pårørendeskolen$", ["ho-parorende-veiledning"]),
]

# Uklarhetslista fra skjemarunden (docs/41 §9). Skjemaene det gjelder, står utildelt med grunnen i reglene over, med to unntak fra målingen
# som er merket «kjent feil».
U = lambda tema, tekst: {"tema": tema, "tekst": tekst, "kilde": "skjemarunden"}
A = lambda tema, tekst: {"tema": tema, "tekst": tekst, "kilde": "avgjørelsesrunden 2026-12-26"}
UKLARHETER = [
    U("Vann- og avløpsgebyr", "Avlesning og registrering av vannmåler, fritak fra vann- og avløpsavgift og gebyrklager hører til gebyret, ikke til "
      "tilknytningen. Ingen master dekker VA-gebyr. Kjent feil fra målingen: «Registrering av vannmåler» står fortsatt på va-tilknytning og "
      "rettes i neste runde med ny måling."),
    U("TT-ordningen", "TT-kort er en fylkeskommunal ordning. Kjent feil fra målingen: et TT-skjema på fylkeskommunens domene står på tl-tt-kort; "
      "typen bør begrenses til skjema der kommunen selv behandler søknaden. Rettes i neste runde med ny måling."),
    U("Arbeidsvarsling", "Plan for varsling og sikring av vegarbeid er koblet til gravetillatelsen (veg-graving). Én av to måleagenter mente "
      "godkjenning av arbeidsvarsling er en egen myndighetsrolle."),
    U("Tilbud uten master", "Matombringing, trygghetsalarm, dag- og arbeidstilbud i helse og omsorg, salg av kommunale boliger og leie-til-eie, "
      "spørretime og forslagskasse, og melding om forsøpling og forurensning har ingen master eller type. Skjemaene står utildelt."),
    U("Melding om tiltak unntatt søknadsplikt", "Melding om plassering av et tiltak etter ferdigstillelse (pbl. § 20-5, byggesaksforskriften "
      "§ 4-1) har ingen master. Skjemaene står utildelt."),
    U("Tilsyn og prøver", "Kommunens tilsyn med barnehager og skoler (miljørettet helsevern) og fritak fra nasjonale prøver og kartleggingsprøver "
      "har ingen master. Skjemaene står utildelt, unntatt tilsyn i barnehage (KF-250, og fra avgjørelsesrunden 2026-12-26 navn med tilsyn og "
      "barnehage uten miljørettet helsevern eller statsforvalteren), som er koblet til bhg-tilsyn (bhl. § 53)."),
    U("Norm om bemanning", "«Norm om bemanning» i barnehagen kan være grunnbemanningen eller pedagognormen; navnet avgjør ikke. Står utildelt."),
    U("Motorferdsel i verneområder", "Søknader etter verneforskriften behandles av verneområdestyret, ikke av kommunen. Står utildelt."),
    U("Samleskjema", "Generelle høringsskjema (ikke bare planer), samleskjema i voksenopplæringen (norsk og samfunnskunnskap eller grunnskole "
      "for voksne) og generelle meldeskjema for arrangement (brann, areal, skjenking) har flere mulige mål og står utildelt."),
    U("Vertskommune", "Fem tildelte skjema gjelder flere kommuner, men ligger hos vertskommunen (motorferdsel i Ringebu og Sør-Fron, "
      "eiendomsskatt i Lillesand og Birkenes, interkommunalt planprogram i Tønsberg og Færder m.fl.). Instansen eies av kommunen som har "
      "skjemaet; den andre kommunen får ingen instans fra skjemaet. Ingen avvik har utfører (utfort_av) ennå, så vertskommunen som utfører "
      "er ikke registrert."),
    U("Tilleggstypene", "Foreldreveiledningskurs står både på tl-familiens-hus og tl-pamelding. Stipend til helsefagstudenter med bindingstid "
      "står på tl-rekruttering, men er rekruttering av framtidige ansatte. Tilskudd til sosiale entreprenører står utildelt (barn og unge?)."),
    # [Ny, avgjørelsesrunden 2026-12-26, #600] Det som ble avgjort og det som står åpent etter de 37 skjemaforslagene i konflikt (modelleren og
    # to uavhengige juristagenter; avgjørelsene og svarene står i data/fasit/skjema/avgjorelser/2026-12-26.json).
    A("Skjemaforslag i konflikt (#600)", "[AVGJORT] De 37 forslagene fra barnehagereglene som pekte mot en annen master: klage på tildelt plass, "
      "samleskjema for plass og betaling, foresattportaler med søknad om plass, tilsyn med barnehager og samarbeidsavtale om § 37-vedtak er nå "
      "koblet direkte av kommunereglene (14). Skyss (bhl. § 36 tredje ledd, bhg-skyss), samlesider for plass, testskjema, refusjon til private "
      "barnehager, tilskudd ved etablering, grunnbemanning (t13, ikke t12), tilsyn med fosterhjem og en prisside gir ikke lenger forslaget, "
      "som er trukket (20). Tre forslag står og venter på et menneske. Begge juristagentene var enige, unntatt i søskenmoderasjon og tilskudd "
      "ved etablering (under)."),
    A("Klage på barnehageplass", "[AVGJORT] Klagen er en handling under bhg-plass. Klageinstansen er kommunens eget klageorgan "
      "(opptaksforskriften § 8; forvaltningsloven kap. IV–VI gjelder ikke, bhl. § 17 andre ledd), ikke statsforvalteren, så det er ingen "
      "klagekant til statsforvalteren for opptak."),
    A("Søskenmoderasjon i barnehage og SFO", "[ÅPEN] «Søknad om søskenmoderasjon for familiar med barn i barnehage og SFO» (Austevoll) har "
      "forslaget t02 Søskenmoderasjon, som venter på et menneske. Modelleren og den ene juristagenten: t02 er riktig for barnehagedelen "
      "(forskrift om foreldrebetaling § 3a); SFO-delen er lokal. Den andre juristagenten: § 3a gjelder bare søsken i barnehager i samme "
      "kommune og gis uten søknad (§ 3d nevner søknad bare for § 3b og § 3c), så skjemaet gjelder trolig en lokal ordning og bør stå "
      "utildelt; og det er uklart om søskenmoderasjon er en egen vedtakstype eller del av fastsettingen av foreldrebetalingen (§ 5). "
      "Kommunemasterlista har ingen master for søskenmoderasjon."),
    A("Tilskudd ved etablering og utvidelse av private barnehager", "[ÅPEN] «Tilskot ved etablering og ved utviding av private barnehagar» "
      "(Volda) er ikke etableringsgodkjenning (t08), og forslaget er trukket; skjemaet står utildelt. Begge juristagentene avviste "
      "begrunnelsen «frivillig kommunalt tilskudd». Den ene: trolig t08/bhg-etablering, fordi § 14 første ledd også gjelder endringer i "
      "godkjenningen og § 19 første ledd gir tilskuddsrett; kontroller innholdet og om skjemaet er utdatert. Den andre: navnet svarer til "
      "kapitaltilskuddet for ny barnehage eller stor økning i areal (forskrift om tilskudd til private barnehager § 6 andre ledd, jf. bhl. § 19), "
      "som mangler master."),
    A("Refusjon til private barnehager", "[ÅPEN] «Refusjon - Redusert foreldrebetaling og gratis kjernetid» er barnehageeierens krav på å "
      "få moderasjonene dekket av kommunen (forskrift om foreldrebetaling § 3f første ledd), ikke foreldrenes søknad (§ 3d). Forslagene t03 og "
      "t04 er trukket. Det finnes ingen master for kompensasjonen til barnehageeier."),
]

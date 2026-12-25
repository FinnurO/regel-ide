# Rettinger etter juristangrepet 2026-12-25 (fsm-jurist.md). Brukes av bygg.py etter at kand_*.py er lastet.
# Hver retting har funn-id (FK-nn / SF-nn / MANGEL) slik at sporet fra funn til endring er synlig i JSON (felt 'jurist').
OPL='lov/2023/06/09/30'; OPF='forskrift/2024/06/03/900'; EL='lov/1991/07/04/47'; GPL='lov/1996/06/07/32'

def ny(**d):
    d.setdefault('sentralisert', None); d.setdefault('malgruppe', 'innbygger'); d.setdefault('lf', None); d.setdefault('pris', None)
    d.setdefault('kostra', None); d.setdefault('merknad', None); d.setdefault('rx', r'(?!)'); return d

RETT = {'fk': {}, 'sf': {}}
NYE = {'fk': [], 'sf': []}
# Skjema som skal til en bestemt kandidat FØR vanlig matching: (id eller 'intern' / 'tillegg:<id>' / 'feil_gruppe', regex)
FORST = {'fk': [], 'sf': []}

def r(g, id, funn, **f):
    RETT[g].setdefault(id, {'jurist': []}); RETT[g][id]['jurist'].append(funn); RETT[g][id].update(f)

# ---------------- Fylkeskommune ----------------
r('fk','fk:vgo-vurdering','FK-01', hjemmel_tillegg=' (unnateke forskr. § 9-22 tredje ledd: fritak frå karakter i framandspråk blir avgjort av statsforvaltaren)')
NYE['fk'].append(ny(id='fk:godkjenning-bestatt', navn='Godkjenning av tidlegare bestått opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='myndighetsutovelse',
    formal='Unngå at elevar, vaksne og privatistar må ta fag dei alt har bestått.', resultat='Vedtak om godkjenning av fag som bestått.',
    hjemmel='opplæringsforskrifta § 5-11 (elevar og privatistar), § 14-6 (vaksne)', kontroll=[(OPF,'5-11'),(OPF,'14-6')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['FK-02','MANGEL-FK4']))
FORST['fk'] += [('fk:godkjenning-bestatt', r'godkjenning av tidligere bestått|utvekslingsår'),
                ('fk:laerekontrakt', r'avbrudd, endring eller forlenging av l|avbrudd i læretiden|oppstart etter avbrudd'),
                ('fk:vgo-vurdering', r'udokumentert fravær|forhåndsgodkjenning av fraværsårsak|fritak fra faget yrkesfaglig fordypning|^godkjenning av yrkesfaglig fordypning \(yff\) \|'),
                ('fk:privatist', r'yff\) for privatister|privatisteksamen i norsk'),
                ('fk:ot', r'elev som avbryter'),
                ('fk:vaksne-vgo', r'mer opplæring for voksne|mer opplæring - karriere|realkompetansevurdering|rkv'),
                ('feil_gruppe', r'annen skole enn nærskole|opplæring i yrkessjåfør|søknad yrkessjåfør|easa part-66'),
                ('fk:vgo-overgang', r'kombinasjonsklasse|meir grunnskoleopplæring'),
                ('fk:fagprove', r'klage på ikke bestått fag-'),
                ('intern', r'id-kort til prøvenemnd|reise for prøvenemnd|reise for prøvenemder|reise for prøvenemnder|egenerklæring for prøvenemndsmedlem|bysykkel|chatbot|hittegods'),
                ('fk:fagskole', r'driftstilskudd til høyere|driftsmidler til fagskole|tilskudd til fagskoleutd|tilbydere av høyere yrkesfaglig'),
                ('tillegg:fk-t:fagskole-eigar', r'fagskole|kontinueringseksamen'),
                ('fk:aktorplikter', r'innsyn i tannlegejournal'),
                ('fk:innlandsfisk-uttak', r'søknad om fisketillatelse')]
r('fk','fk:skoleskyss','FK-04', hjemmel_tillegg='; § 9-2 (reisefølgje og tilsyn), § 21-1 tredje ledd (skyss for vaksne); statsforvaltaren kan gi pålegg ved usemje (§ 28-7 fjerde ledd)')
r('fk','fk:vgo-bortvising-skolebyte','FK-05', hjemmel_tillegg='; § 20-4 jf. § 20-3 (bortvising av vaksne deltakarar)', kontroll_tillegg=[(OPL,'20-4')],
  merknad_tillegg=' Nivået lokal_forskrift_pakrevd gjeld berre bortvising (§ 13-1 krev heimel i skolereglane, § 20-4 i ordensreglane); pålagt skolebyte (§ 13-2) er nasjonalt likt.')
r('fk','fk:dokumentasjon','FK-06', hjemmel='opplæringsforskrifta § 9-54 (dokumentasjon); oppll. § 5-4', kontroll=[(OPF,'9-54'),(OPL,'5-4')])
r('fk','fk:fagprove','FK-07', merknad_tillegg=' Fylkestinget er klageinstans for formelle feil (forskr. § 10-9 femte ledd) og for praksisbrev- og kompetanseprøve (§ 10-10): handlingar under masteren.')
r('fk','fk:realkompetanse','FK-08', hjemmel='opplæringslova § 18-8 andre ledd (vaksne utan rett, etter tilråding frå kommune eller NAV) og § 18-3 andre ledd', kontroll=[(OPL,'18-8'),(OPL,'18-3')],
  merknad_tillegg=' RKV ved inntak er handling under fk:vaksne-vgo (forskr. § 13-5 tredje ledd).')
r('fk','fk:karriere','MANGEL-FK2', hjemmel_tillegg='; integreringsloven § 4 tredje ledd og § 11 (karriererettleiing for deltakarar i introduksjonsprogram)', kontroll_tillegg=[('lov/2020/11/06/127','11')])
r('fk','fk:kml-dispensasjon','FK-10', navn='Dispensasjon for inngrep i vedtaksfreda kulturminne', art='kompetanse', hjemmel='kulturminneloven § 15a (departementet; delegert til fylkeskommunen ved forskrift 30.04.1990 nr. 351, som er tom i korpuset)',
  kontroll=[('lov/1978/06/09/50','15a')], mk='delegert_statlig', usikker=True)
NYE['fk'].append(ny(id='fk:kml-automatisk-freda', navn='Avgjerd om inngrep i automatisk freda kulturminne', omrade='Kulturminne', art='plikt', rolle='myndighetsutovelse',
    formal='Avvege inngrep mot vernet av automatisk freda kulturminne.', resultat='Løyve med vilkår eller avslag (klage til departementet).',
    hjemmel='kulturminneloven § 8 («vedkommende myndighet avgjør») jf. § 28', kontroll=[('lov/1978/06/09/50','8')], niva='nasjonalt_lik', mk='delegert_statlig', usikker=True,
    merknad='Myndigheitsplasseringa (forskrift om ansvarsfordeling etter § 28) er ikkje i korpuset.', jurist=['FK-10']))
r('fk','fk:kystsel','FK-11', art='kompetanse', hjemmel='forskrift om regulering av sel på norskekysten § 6 (løyve til seljakt), § 8 (søknad til fylkeskommunen), § 9 (melding om felling), § 10 (stans), § 13 (rapportering)',
  kontroll=[('forskrift/2009/12/22/1745','6'),('forskrift/2009/12/22/1745','8'),('forskrift/2009/12/22/1745','10')], mk='forskrift_tillagt', usikker=False,
  merknad='Gjeld berre kystfylka. Fylkeskommunen kan setje maksimalkvotar (§ 6 sjette ledd).')
r('fk','fk:akvakultur','FK-12', hjemmel='laksetildelingsforskriften § 3-1 og § 7-1; forskrift om tildeling av tillatelse til akvakultur av andre arter § 9 (søknaden «sendes til og behandles av fylkeskommunen»)',
  kontroll=[('forskrift/2022/11/07/1929','3-1'),('forskrift/2022/11/07/1929','7-1'),('forskrift/2004/12/22/1799','9')], mk='forskrift_tillagt', usikker=False)
NYE['fk'].append(ny(id='fk:akvakultur-lokalitet', navn='Klarering av lokalitet for akvakultur', omrade='Havbruk', art='plikt', rolle='myndighetsutovelse', malgruppe='virksomhet',
    formal='Avgjere kvar akvakulturverksemd kan drivast.', resultat='Vedtak om klarering, endring eller utviding av lokalitet.',
    hjemmel='laksetildelingsforskriften kap. 8, særleg § 8-2 og § 8-10', kontroll=[('forskrift/2022/11/07/1929','8-2'),('forskrift/2022/11/07/1929','8-10')], niva='nasjonalt_lik', mk='forskrift_tillagt', jurist=['FK-12','MANGEL-FK5']))
for i in ('fk:tilretteleggingsmidler-landbruk','fk:kml-tilskudd-freda','fk:friluftsliv'):
    r('fk', i, 'FK-13/FK-14', mk='forskrift_tillagt')
r('fk','fk:tilretteleggingsmidler-landbruk','FK-13', hjemmel_tillegg='; § 9 (vedtak av fylkeskommunen), § 10 (klage til Landbruksdirektoratet)', merknad='Forskrifta nemner ikkje statsforvaltaren.')
r('fk','fk:friluftsliv','FK-14', resultat_tillegg=' I tillegg avgjer fylkeskommunen mellombels omdisponering og mindre grenseendringar for statleg sikra friluftsområde (§ 3 andre ledd).')
r('fk','fk:kollektiv','FK-15', art='kompetanse', resultat='Rutetilbod som fylkeskommunen vel å opprette eller halde oppe, med takstar fastsette av fylkeskommunen; refusjon og klage som handlingar.',
  merknad_tillegg=' Yrkestransportlova § 22 gir finansieringsansvar med fritt skjønn, ikkje ei teneste med rett for innbyggjaren. Tilleggsavgift (§ 33) er eit krav frå selskapet etter transportvedtekter godkjende av departementet, ikkje eit FK-vedtak.')
for i in ('fk:veg-avkjorsel','fk:veg-byggegrense','fk:veg-leidning','fk:veg-reklame','fk:veg-bruk','fk:veg-skilt'):
    r('fk', i, 'FK-16', niva='lokal_forskrift_mulig', lf='Fylkeskommunen kan i forskrift leggje vegstyremakta til Statens vegvesen eller kommunen; fylkeskommunen blir då klageinstans (veglova § 9 andre ledd, § 11 femte ledd).')
r('fk','fk:veg-reklame','FK-16', art='kompetanse')
r('fk','fk:veg-skilt','FK-16', usikker=True, merknad_tillegg=' Skiltforskrifta er ikkje i korpuset.')
r('fk','fk:veg-bruk','FK-16', hjemmel_tillegg='; teknisk plangodkjenning: § 40 tredje ledd', kontroll_tillegg=[('lov/1963/06/21/23','40')])
r('fk','fk:tannhelse-prioritert','FK-17', niva='lokal_forskrift_mulig', lf='Fylkeskommunen kan fastsetje forskrift om vederlag (tannhelsetjenesteloven § 2-2) og vedta fleire prioriterte grupper (§ 1-3 bokstav g).',
  merknad_tillegg=' Klageinstans i siste ledd er statsforvaltaren (§ 2-3), sjå sf:klage-tannhelse.')
r('fk','fk:fisk-utsetting','FK-18', art='kompetanse')
NYE['fk'].append(ny(id='fk:innlandsfisk-uttak', navn='Løyve til uttak av innlandsfisk til vitskaplege formål og lokale fiskereglar', omrade='Natur', art='kompetanse', rolle='myndighetsutovelse',
    formal='Regulere fiske etter innlandsfisk.', resultat='Løyve; lokal forskrift om fiske og fangstrapportering (§ 4).', hjemmel='innlandsfiskeforskriften § 4, § 5', kontroll=[('forskrift/2009/06/26/851','5'),('forskrift/2009/06/26/851','4')],
    niva='lokal_forskrift_mulig', lf='Fylkeskommunen kan gi lokal forskrift om fiske og fangstrapportering (innlandsfiskeforskriften § 4).', mk='forskrift_tillagt', jurist=['FK-18','MANGEL-FK6']))
r('fk','fk:kml-undersoking','FK-19', usikker=True, merknad_tillegg=' Kven som er myndigheit følgjer av forskrift etter kml. § 28, som ikkje er i korpuset.')
r('fk','fk:fagskole','FK-20', navn='Tilskot til fagskolar', rolle='tilskudd', malgruppe='virksomhet', formal='Finansiere fagskoleutdanning.', resultat='Tilskotsvedtak til fagskolar.',
  hjemmel='fagskoleloven § 29', kontroll=[('lov/2018/06/08/28','29')], merknad='Plikta til å sørgje for fagskoletilbod (§ 3) er intern (fk:fagskole-tilbod). Studentvedtak ved fylkeskommunalt eigde fagskolar er tilleggstype for eigarrolla.')
NYE['fk'].append(ny(id='fk:fagskole-tilbod', navn='Sørgje for fagskoletilbod', omrade='Fagskole', art='intern', rolle='styring', formal='Dimensjonere fagskoletilbodet.', resultat='-',
    hjemmel='fagskoleloven § 3', kontroll=[('lov/2018/06/08/28','3')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['FK-20']))
NYE['fk'].append(ny(id='fk:vgo-samisk', navn='Opplæring i samisk i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
    formal='Oppfylle samiske elevar sin rett til opplæring i samisk.', resultat='Opplæring i samisk (nordsamisk, sørsamisk eller lulesamisk).', hjemmel='opplæringslova § 6-2', kontroll=[(OPL,'6-2')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['MANGEL-FK1']))
NYE['fk'].append(ny(id='fk:vgo-teiknsprak-punktskrift', navn='Opplæring i og på teiknspråk og i punktskrift i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
    formal='Oppfylle retten til opplæring for elevar med høyrsels- eller synshemming.', resultat='Opplæring med teiknspråktolk, ved teiknspråkskole eller i punktskrift.', hjemmel='opplæringslova § 6-3, § 6-4; opplæringsforskrifta § 4-11',
    kontroll=[(OPL,'6-3'),(OPL,'6-4')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['MANGEL-FK1']))

# ---------------- Statsforvalter ----------------
r('sf','sf:teieplikt','SF-01', hjemmel='straffeprosessloven § 118 og tvisteloven § 22-3, jf. delegering 05.10.2012 nr. 955 (barnevern), 19.06.2024 nr. 1377 (integrering og introduksjon), 05.07.2022 nr. 1304 kap. II og 31.05.2012 nr. 474 (kommunalt tilsette i NAV)',
  kontroll=[('lov/1981/05/22/25','118')], mk='delegert_statlig', usikker=False,
  merknad='Delegeringa 26.11.2024 nr. 2873 som stod her først gjeld Digitaliseringsdirektoratet, ikkje statsforvaltaren. Dei nye delegeringane har ingen paragrafstruktur i korpuset; titlane er prova.')
r('sf','sf:klage-miljo','SF-02', hjemmel='naturmangfoldloven § 18; motorferdselloven (2026) § 48; viltressursloven § 7 andre ledd; forureining: berre klage etter § 47 og eventuelt forurensningsforskriften kap. 41 (ikkje i korpuset)',
  kontroll=[('lov/2009/06/19/100','18'),('lov/2026/06/19/53','48'),('lov/2025/06/20/102','7')], usikker=True,
  merknad='Forurensningsloven § 85 legg kommunale vedtak til kommunal klagenemnd (fvl. § 28 andre ledd), og vannressursloven § 64 ber ikkje ei SF-klage; begge er tekne ut. Motorferdsellova 2026: sjå ikraftsetjingsvakta i kommunelista.')
r('sf','sf:kantvegetasjon','SF-03', hjemmel='vannressursloven § 11 tredje ledd («vassdragsmyndigheten»); oppfølging, retting og sanksjonar etter delegering 05.12.2025 nr. 2429 (§ 35 nr. 9, §§ 53, 55, 59, 60, 60a, 60b)',
  kontroll=[('lov/2000/11/24/82','11')], usikker=True, resultat='Fritak; oppfølging, pålegg om retting og sanksjonar som handlingar.',
  merknad='Delegeringa 2025/2429 dekkjer oppfølging og sanksjonar, ikkje fritaket etter § 11 tredje ledd. At statsforvaltaren er vassdragsmyndigheit for fritaket, er ikkje kontrollert (kgl.res. ikkje i korpuset).')
r('sf','sf:laksefiske','SF-04', navn='Løyve til anna fiske etter anadrom laksefisk og til uttak av rømd oppdrettsfisk; lokale fiskereglar', art='kompetanse',
  hjemmel='forskrift om fiske etter anadrome laksefisk i sjøen § 6; forskrift om fiske etter anadrome laksefisk i vassdrag § 5 og § 7', kontroll=[('forskrift/2021/03/15/797','6'),('forskrift/2021/03/15/798','5'),('forskrift/2021/03/15/798','7')],
  niva='lokal_forskrift_mulig', lf='Statsforvaltaren fastset anadrom strekning, reglar for innlandsfisk på anadrom strekning og fredingssoner (vassdragsforskrifta § 7).', mk='forskrift_tillagt', usikker=False, rx=r'fisketillatelse',
  merknad='Registrering av kilenot og lakseverp går no til Miljødirektoratet (forskrift 18.05.2026 nr. 859 § 3); skjema for registrering og fangst er flytte til sf:laksefiske-registrering (statleg).')
NYE['sf'].append(ny(id='sf:laksefiske-registrering', navn='Registrering av reiskap og fangstoppgåve for anadrom laksefisk (statleg, Miljødirektoratet)', omrade='Miljø / fiske', art='statlig', rolle='melding',
    formal='Registrere og følgje opp fiske.', resultat='Registrering og fangstrapport.', hjemmel='lakse- og innlandsfiskloven § 43, § 44; forskrift 18.05.2026 nr. 859 § 3', kontroll=[('lov/1992/05/15/47','43'),('forskrift/2026/05/18/859','3')],
    niva='nasjonalt_lik', mk='lov_direkte', rx=r'elvefiske|sjølaksefiske|elvefangst', jurist=['SF-04']))
r('sf','sf:forerkort-helse','SF-05', hjemmel='førerkortforskriften vedlegg 1 § 7 («Søknad om dispensasjon avgjøres av statsforvalteren på søkerens bosted»); klage til Helseklage', mk='forskrift_tillagt', usikker=False,
  merknad='Kontrollert ved grep i vedlegg 1 (forskrift/2004/01/19/298); paragrafkontrollen i bygg.py les berre hovudforskrifta.')
r('sf','sf:klage-phvl','SF-06', hjemmel='psykisk helsevernloven § 3-1 (vedtak om legeundersøking) og § 4-4 a tredje ledd', kontroll=[('lov/1999/07/02/62','3-1'),('lov/1999/07/02/62','4-4 a')], usikker=False,
  merknad='Klager etter §§ 4-3, 4-7 a, 4-8, 4-10 og 4A-6 a går til kontrollkommisjonen, ikkje statsforvaltaren.')
r('sf','sf:rmp-forskrift','SF-07', kontroll=[('lov/1995/05/12/23','18')], usikker=False)
r('sf','sf:ekteskap-samtykke','SF-08', id_ny='sf:ekteskap-verjemal', navn='Løyve til ekteskap for person under verjemål', art='kompetanse', hjemmel='ekteskapsloven § 2', kontroll=[(EL,'2')], rx=r'(?!)',
  merknad='Skjemaet om fritak frå skiftedokumentasjon har ingen SF-heimel i § 8 og er flytt til ikkje plassert.')
FORST['sf'].append(('ikke_plassert', r'fritak for å dokumentere skifte'))
for nid, nn, p, sen in (('sf:ekteskap-slekt','Samtykke til ekteskap mellom nære slektningar','3',None),
                        ('sf:ekteskap-tidlegare','Løyve til ekteskap når tidlegare ekteskap ikkje er oppløyst i Noreg','4','Utpeikte embete (departementet fastset, § 4)'),
                        ('sf:ekteskap-forlovarar','Samtykke til ekteskap utan forlovarar','7',None)):
    NYE['sf'].append(ny(id=nid, navn=nn, omrade='Familie', art='kompetanse', rolle='myndighetsutovelse', formal='Opne for ekteskap der lova krev særskilt løyve.', resultat='Løyve/samtykke eller avslag.',
        hjemmel=f'ekteskapsloven § {p}', kontroll=[(EL,p)], niva='nasjonalt_lik', mk='lov_direkte', sentralisert=sen, jurist=['SF-08']))
NYE['sf'].append(ny(id='sf:klage-provingsattest', navn='Klage over nekta prøvingsattest', omrade='Familie', art='plikt', rolle='klageinstans', formal='Overprøve nekta prøving av ekteskapsvilkåra.', resultat='Klagevedtak.',
    hjemmel='ekteskapsloven § 10 andre ledd', kontroll=[(EL,'10')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['SF-08']))
r('sf','sf:anerkjenne-ekteskap','SF-09', art='kompetanse', hjemmel_tillegg='; § 18 c', kontroll_tillegg=[(EL,'18 c')])
for i in ('sf:askespredning','sf:privat-gravsted','sf:utl-skilsmisse','sf:skadefelling'):
    r('sf', i, 'SF-10', art='kompetanse')
r('sf','sf:gravplass-styring','SF-11', hjemmel='gravplassloven § 4 (løyve til anlegg og utviding av gravplass), § 21 (vedtekter), § 25 (digital gravferdsmelding)', kontroll=[(GPL,'4'),(GPL,'21'),(GPL,'25')],
  merknad='Retta mot gravplassmyndigheita; teljast for seg. Sentraliseringa til Vestfold og Telemark kan ikkje kontrollerast i korpuset.')
NYE['sf'].append(ny(id='sf:klage-gravplass', navn='Klage over vedtak frå gravplassmyndigheita (feste, gravminne m.m.)', omrade='Gravferd', art='plikt', rolle='klageinstans', formal='Overprøve gravplassmyndigheita sine enkeltvedtak.', resultat='Klagevedtak.',
    hjemmel='gravplassloven § 24 første ledd', kontroll=[(GPL,'24')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['SF-11','MANGEL-SF13']))
r('sf','sf:partistotte','SF-12', hjemmel_tillegg='; § 12 fjerde ledd (fylkesorganisasjonar og ungdomsorganisasjonar)', kontroll_tillegg=[('lov/2005/06/17/102','12')])
r('sf','sf:skogfond','SF-13', navn='Rentemidlar frå skogfondet', merknad='Innbetaling (forskrift § 8) er administrasjon; godkjenning av bruk og utbetaling er kommunen sitt vedtak (§ 11, § 12). Rentemidlane er handsama her som SF-tilskot; heimelen er ikkje endeleg vurdert.', usikker=True)
NYE['sf'].append(ny(id='sf:skogfond-fritak', navn='Fritak frå skogfondsplikt', omrade='Landbruk', art='plikt', rolle='myndighetsutovelse', malgruppe='virksomhet', formal='Unnta skogeigar frå plikta til avsetjing.', resultat='Vedtak om fritak.',
    hjemmel='skogbrukslova § 14', kontroll=[('lov/2005/05/27/31','14')], niva='nasjonalt_lik', mk='lov_direkte', jurist=['SF-13']))
r('sf','sf:klage-landbruk','SF-13', hjemmel_tillegg='; skogbrukslova § 21', kontroll_tillegg=[('lov/2005/05/27/31','21')])
r('sf','sf:avfallsanlegg','SF-14', usikker=True, merknad='Avfallsforskrifta seier «forurensningsmyndigheten»; at det er statsforvaltaren, følgjer av forurensningsforskriften kap. 41, som ikkje er i korpuset.')
r('sf','sf:verneomrade','SF-15', niva='omradeforskrift_kongen', lf='Verneforskrift fastsett av Kongen for kvart område (naturmangfoldloven § 62), ikkje av statsforvaltaren.', rx=r'verneområde')
FORST['sf'].append(('feil_gruppe', r'snøskuterløyper'))
r('sf','sf:lovlighetskontroll','SF-16', rolle='styring', malgruppe='folkevalde', merknad='Kan berre krevjast av tre eller fleire medlemmer av kommunestyret; ikkje innbyggjarteneste.')
r('sf','sf:klage-opplaering','SF-17', resultat_tillegg=' Unnateke: inntak av gjesteelevar og vedtak om utdanningsprogram, programområde og skole, som går til fylkeskommunal klagenemnd (§ 29-1 andre ledd, fvl. § 28).', rx=r'(?!)')
FORST['sf'].append(('intern', r'opplæring til barn og unge som søker opphold'))
r('sf','sf:tvang-hol9','SF-18', hjemmel_tillegg='; § 9-11 første ledd (klage på avgjerd etter § 9-5 tredje ledd bokstav a)', kontroll_tillegg=[('lov/2011/06/24/30','9-11')])
r('sf','sf:klage-plan-bygg','SF-19', resultat_tillegg=' Unnateke: klager på områderegulering og dispensasjon for konsesjonspliktig vindkraft, der departementet er klageinstans.')
r('sf','sf:trossamfunn','SF-20', merknad_tillegg=' Forskrifta § 3 seier «statsforvalteren med forvaltningsansvaret for fylket»; fordelinga mellom Agder og ØBOA står ikkje i forskrifta (frå hovudinstruksen).')
for d in (
  dict(id='sf:foreldreavtale-tvangskraft', navn='Tvangskraft for foreldreavtale om foreldreansvar, bustad og samvær', omrade='Familie', art='kompetanse', rolle='myndighetsutovelse',
       formal='Gi foreldreavtalen same tvangskraft som ei avgjerd.', resultat='Vedtak om tvangskraft.', hjemmel='barnelova (1981) § 55; ny barnelova (2025) § 14-1', kontroll=[('lov/1981/04/08/7','55'),('lov/2025/06/20/40','14-1')], mk='lov_direkte'),
  dict(id='sf:klage-opplysningsrett', navn='Klage over avslag på opplysningar om barnet', omrade='Familie', art='plikt', rolle='klageinstans', formal='Sikre opplysningsretten til forelder utan foreldreansvar.', resultat='Klagevedtak.',
       hjemmel='barnelova (1981) § 47 andre ledd; ny barnelova (2025) § 6-12', kontroll=[('lov/1981/04/08/7','47'),('lov/2025/06/20/40','6-12')], mk='lov_direkte'),
  dict(id='sf:klage-tannhelse', navn='Klage over vedtak i den offentlege tannhelsetenesta', omrade='Helse', art='plikt', rolle='klageinstans', formal='Overprøve avgjerder om rett til tannhelsehjelp.', resultat='Klagevedtak.',
       hjemmel='tannhelsetjenesteloven § 2-3', kontroll=[('lov/1983/06/03/54','2-3')], mk='lov_direkte'),
  dict(id='sf:klage-avkjorsel-riksveg', navn='Klage i avkøyrslesaker for riksveg', omrade='Samferdsel', art='plikt', rolle='klageinstans', formal='Overprøve vedtak om avkøyrsle frå riksveg.', resultat='Klagevedtak.',
       hjemmel='veglova § 11 tredje ledd', kontroll=[('lov/1963/06/21/23','11')], mk='lov_direkte'),
  dict(id='sf:klage-integrering', navn='Klage over vedtak etter integreringslova', omrade='Integrering', art='plikt', rolle='klageinstans', formal='Overprøve kommunen sine vedtak om introduksjonsprogram og opplæring.', resultat='Klagevedtak.',
       hjemmel='integreringsloven § 47', kontroll=[('lov/2020/11/06/127','47')], mk='lov_direkte'),
  dict(id='sf:fritak-framandsprak', navn='Fritak frå vurdering med karakter i framandspråk', omrade='Opplæring', art='plikt', rolle='myndighetsutovelse', formal='Fritak for elevar som oppfyller vilkåra.', resultat='Vedtak om fritak.',
       hjemmel='opplæringsforskrifta § 9-22 tredje ledd', kontroll=[(OPF,'9-22')], mk='forskrift_tillagt', rx=r'fritak fr(a|å) vurdering med karakter'),
  dict(id='sf:eksamen-utland', navn='Skriftleg eksamen i utlandet for elevar og privatistar', omrade='Opplæring', art='kompetanse', rolle='myndighetsutovelse', formal='Opne for eksamen utanfor Noreg.', resultat='Løyve.',
       hjemmel='opplæringsforskrifta § 9-35', kontroll=[(OPF,'9-35')], mk='forskrift_tillagt', sentralisert='Statsforvaltaren i Agder (§ 9-35)'),
  dict(id='sf:ugyldig-ekteskap-godkjenning', navn='Godkjenning av ugyldig ekteskap som gyldig', omrade='Familie', art='kompetanse', rolle='myndighetsutovelse', formal='Reparere ekteskap inngått i strid med vilkåra.', resultat='Vedtak.',
       hjemmel='ekteskapsloven § 16 andre ledd', kontroll=[(EL,'16')], mk='lov_direkte', sentralisert='Utpeikte embete (departementet fastset, § 16)'),
  dict(id='sf:utsetting-fisk', navn='Løyve til utsetjing av anadrom laksefisk og andre ferskvassorganismar', omrade='Miljø / fiske', art='kompetanse', rolle='myndighetsutovelse', formal='Hindre spreiing av sjukdom og genetisk påverknad.', resultat='Løyve.',
       hjemmel='forskrift om utsetting av fisk § 2 tredje ledd', kontroll=[('forskrift/1993/11/11/1020','2')], mk='forskrift_tillagt'),
  dict(id='sf:innlandsfisk-loyve', navn='Løyve til fiske etter gjørs, asp, flire og edelkreps og uttak til vitskaplege formål', omrade='Miljø / fiske', art='kompetanse', rolle='myndighetsutovelse', formal='Regulere fiske etter sårbare artar.', resultat='Løyve.',
       hjemmel='innlandsfiskeforskriften § 3 andre ledd, § 5', kontroll=[('forskrift/2009/06/26/851','3'),('forskrift/2009/06/26/851','5')], mk='forskrift_tillagt'),
  dict(id='sf:klage-friluftsliv', navn='Klage over kommunale vedtak etter friluftslova', omrade='Miljø', art='plikt', rolle='klageinstans', formal='Overprøve vedtak om ferdsel, stengsel og opphald.', resultat='Klagevedtak.',
       hjemmel='friluftsloven § 24 andre ledd', kontroll=[('lov/1957/06/28/16','24')], mk='lov_direkte'),
):
    d.setdefault('niva','nasjonalt_lik'); d['jurist'] = ['MANGEL-SF']; NYE['sf'].append(ny(**d))

def anvend(gruppe, K):
    ids = {c['id']: c for c in K}
    for id, f in RETT[gruppe].items():
        c = ids.get(id)
        if c is None: raise KeyError(id)
        f = dict(f)
        c.setdefault('jurist', []); c['jurist'] += f.pop('jurist')
        if 'hjemmel_tillegg' in f: c['hjemmel'] += f.pop('hjemmel_tillegg')
        if 'kontroll_tillegg' in f: c['kontroll'] = list(c['kontroll']) + f.pop('kontroll_tillegg')
        if 'merknad_tillegg' in f: c['merknad'] = (c.get('merknad') or '') + f.pop('merknad_tillegg')
        if 'resultat_tillegg' in f: c['resultat'] += f.pop('resultat_tillegg')
        if 'id_ny' in f: c['id_opphavleg'] = c['id']; c['id'] = f.pop('id_ny')
        for a, b in (('niva','niva'),('lf','lf'),('mk','mk')):
            if a in f: c[b] = f.pop(a)
        c.update(f)
    K.extend(NYE[gruppe])
    return FORST[gruppe]

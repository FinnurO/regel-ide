# Kandidater: fylkeskommunale mastertjenester (forarbeid 2026-12-24/25). Bare data.
# felt: id, navn, omrade, art (plikt|kompetanse|tillegg|intern|aktorplikt|statlig|handling), rolle, formal, resultat,
#       hjemmel (tekst), kontroll [(eli, paragraf)], niva, lf (hjemmel lokal forskrift), pris, mk (myndighetskilde),
#       rx (regex mot skjemanavn), kostra, merknad
OPL = 'lov/2023/06/09/30'; OPF = 'forskrift/2024/06/03/900'
TANN = 'lov/1983/06/03/54'; YTL = 'lov/2002/06/21/45'; VEG = 'lov/1963/06/21/23'
K = []
def k(**d): K.append(d)

# --- Videregaende opplaering ---
k(id='fk:vgo-inntak', navn='Vidaregåande opplæring: rett og inntak', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Oppfylle retten til vidaregåande opplæring for ungdom som bur i fylket.',
  resultat='Vedtak om inntak til utdanningsprogram, programområde og skole (inkl. individuell behandling, fortrinnsrett, gjesteelev, restplass, omval og meir opplæring).',
  hjemmel='oppll. § 5-1, § 5-5, § 28-2 første ledd; opplæringsforskrifta §§ 4-1 til 4-28',
  kontroll=[(OPL,'5-1'),(OPL,'5-5'),(OPL,'28-2'),(OPF,'4-14'),(OPF,'4-20')],
  niva='lokal_forskrift_pakrevd', lf='opplæringsforskrifta § 4-5 (lokal forskrift om inntak, «skal»); oppll. § 14-1 andre ledd (skolerute) og § 10-7 (skolereglar)', pris=None, mk='lov_direkte',
  rx=r'inntak|skoleplass|restplass|gjesteelev|idrettskvote|vedlegg(sskjema)? til (vigo|søknad)|vigo-?søknad|vedleggsskjema|individuell (behandling|søknadsbehandling)|fortrinn|reservert skoleplass|utvekslings|tilleggspoeng|bytte av fag|overgangsskjema|endring av søknad i vigo|søknad på skoleplass|toppidrett|tilleggsopplysninger|mer opplæring|meir opplæring|svar på tilbud om videre|annen skole enn nærskole|tilgang til vigo|påmelding til mer|avbrudd(sskjema)?|avbryte|slutte i fag|unntak fr(a|å) .*fellesfag|forhåndsgodkjenning av utvekslings|godkjenning av utvekslings|godkjenning av tidligere bestått|fordypning i musikk|vedleggsskjema bedriftsmodellen|søknad om fag - nettskolen|nettskole|nettundervisning|kombinasjonsklasse|status som prioritert|valg av et annet fremmedspråk|godkjenning av yrkesfaglig fordypning|fritak fra faget yrkesfaglig fordypning|yrkessjåfør|fullføringsplan|oppfølgingsavtale|forhåndsgodkjenning av fraværsårsak|udokumentert fravær|permisjonssøknad for deltakere ved nettskolen|elevavtale|elev-pc|utlånsavtale pc|leie av rom ved elevbolig',
  kostra='511-590', merknad='Omval (§ 5-5), meir opplæring (forskrifta § 4-3/§ 5-2) og godkjenning av utvekslingsår (§ 5-11) er handlingar under masteren. Lokal forskrift om inntak er påkravd.')
k(id='fk:vgo-skolerute-reglar', navn='Skolerute og skolereglar i vidaregåande skole (lokale forskrifter)', omrade='Vidaregåande opplæring', art='intern', rolle='styring',
  formal='Normgiving: fylkeskommunen fastset skolerute og skolereglar som forskrift.', resultat='Lokale forskrifter.',
  hjemmel='oppll. § 10-7, § 14-1 andre ledd', kontroll=[(OPL,'10-7'),(OPL,'14-1')], niva='lokal_forskrift_pakrevd', lf='oppll. § 10-7, § 14-1', pris=None, mk='lov_direkte',
  rx=r'høring - ordensregler|lokal forskrift om skole- og feriedager|høyring.*skriftspråk', kostra=None, merknad='Ikkje teneste; forskriftene blir koplade som avvik på fk:vgo-inntak.')
k(id='fk:vgo-bortvising-skolebyte', navn='Bortvising og pålagt skolebyte i vidaregåande skole', omrade='Vidaregåande opplæring', art='kompetanse', rolle='myndighetsutovelse',
  formal='Verne tryggleik og læring for medelevar ved alvorlege brot.', resultat='Enkeltvedtak om bortvising for resten av skoleåret eller om skolebyte.',
  hjemmel='oppll. § 13-1 (bortvising, med heimel i skolereglane), § 13-2 (pålagt skolebyte)', kontroll=[(OPL,'13-1'),(OPL,'13-2')], niva='lokal_forskrift_pakrevd', lf='oppll. § 13-1 første ledd jf. § 10-7', pris=None, mk='lov_direkte',
  rx=r'(?!)', kostra='515', merknad='Inngripande vedtak, ikkje søkt teneste; tas med fordi det er ein eigen vedtakstype med eigen heimel.')
k(id='fk:vgo-sprak', navn='Særskild språkopplæring i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Gi elevar med anna morsmål enn norsk og samisk nok norskferdigheiter til å følgje opplæringa.', resultat='Vedtak om særskild språkopplæring (forsterka norsk, morsmål, tospråkleg fagopplæring).',
  hjemmel='oppll. § 6-5', kontroll=[(OPL,'6-5')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'særskilt språk|særskild språk|vedtak om særskilt språkopplæring', kostra='532', merknad=None)
k(id='fk:vgo-innforing', navn='Innføringsopplæring for nykomne i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='kompetanse', rolle='tjenesteyting',
  formal='Gi nykomne elevar eit særskilt organisert tilbod i ein overgangsperiode.', resultat='Vedtak om innføringsopplæring (med samtykke).',
  hjemmel='oppll. § 6-6', kontroll=[(OPL,'6-6')], niva='lokalt_skjonn', lf=None, pris=None, mk='lov_direkte',
  rx=r'innføringsopplæring|minoritetsspråklig (som )?søk|meir grunnskoleopplæring for minoritet|norsk for (språklige )?minoritet', kostra='532', merknad='Fylkeskommunen «kan».')
k(id='fk:vgo-ito', navn='Individuelt tilrettelagd opplæring i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Gi elevar som ikkje har tilfredsstillande utbytte, eit forsvarleg opplæringstilbod.', resultat='Vedtak om individuelt tilrettelagd opplæring etter sakkunnig vurdering.',
  hjemmel='oppll. § 11-6, § 11-7', kontroll=[(OPL,'11-6'),(OPL,'11-7')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'individuelt tilrettelagt|mindre fullstendig opplæringsløp|lærekandidat - vedlegg|vedtak om individuelt|avgangselever med sterk|privatskoler: melding om elev|elever i privatskole', kostra='562', merknad='Kommunemaster og FK-master skil seg berre i ansvarleg nivå.')
k(id='fk:vgo-ppt', navn='Pedagogisk-psykologisk teneste for vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Sakkunnig vurdering og støtte for elevar, lærlingar og vaksne med særskilde behov.', resultat='Sakkunnig vurdering og rettleiing.',
  hjemmel='oppll. § 11-13', kontroll=[(OPL,'11-13')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'pedagogisk[- ]psykologisk|\bppt\b|pp-tjenesten|sakkyndig vurdering', kostra='564', merknad='Sakkunnig vurdering er ikkje enkeltvedtak (same grensetilfelle som PPT i kommunelista).')
k(id='fk:vgo-tilrettelegging', navn='Fysisk tilrettelegging, hjelpemiddel og personleg assistanse i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Gi elevar med funksjonsnedsetjing like moglegheiter i opplæringa.', resultat='Vedtak om personleg assistanse, fysisk tilrettelegging og tekniske hjelpemiddel.',
  hjemmel='oppll. § 11-4, § 11-5', kontroll=[(OPL,'11-4'),(OPL,'11-5')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'behov for tilrettelegging|samtykkeerklæring - tilrettelegging|tilrettelegging og opplæring ved', kostra='562', merknad=None)
k(id='fk:vgo-skolemiljo', navn='Trygt og godt skolemiljø i vidaregåande skole (aktivitetsplikt)', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Sikre at kvar elev har eit trygt og godt psykososialt og fysisk skolemiljø.', resultat='Tiltak etter aktivitetsplikta, dokumentert i aktivitetsplan; saksbehandling om fysisk miljø.',
  hjemmel='oppll. § 12-2, § 12-4, § 12-7', kontroll=[(OPL,'12-2'),(OPL,'12-4'),(OPL,'12-7')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'skolemiljø|skulemiljø|utrygt skolemiljø', kostra='515', merknad='Aktivitetsplikta gir ikkje enkeltvedtak etter ny lov; handhevinga ligg hos statsforvaltaren (sf:skolemiljo-handheving).')
k(id='fk:skoleskyss', navn='Skoleskyss for elevar i grunnskolen og vidaregåande opplæring', omrade='Samferdsel / opplæring', art='plikt', rolle='tjenesteyting',
  formal='Sikre gratis og forsvarleg skyss til og frå skolen for elevar med lang eller farleg skoleveg.', resultat='Vedtak om skyss, tilrettelagd skyss eller skyssgodtgjersle.',
  hjemmel='oppll. § 4-1, § 9-1, § 28-7 første ledd; opplæringsforskrifta § 8-1', kontroll=[(OPL,'4-1'),(OPL,'9-1'),(OPL,'28-7'),(OPF,'8-1')], niva='lokalt_skjonn', lf=None, pris=None, mk='lov_direkte',
  rx=r'skoleskyss|skyssgodtgjør|kontantskyss', kostra='730', merknad='Kommunen har ansvaret ved særleg farleg eller vanskeleg skoleveg (§ 28-7); lokale skyssreglement er retningsliner, ikkje forskrift.')
k(id='fk:vgo-bustad', navn='Hjelp til bustad (internat, elevheim, hybel) for elevar i vidaregåande opplæring', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Hjelpe elevar som må bu borte for å gå på skole.', resultat='Tildeling av internat-/elevheimplass eller hjelp til å skaffe bustad.',
  hjemmel='oppll. § 9-3, § 28-7 femte ledd', kontroll=[(OPL,'9-3'),(OPL,'28-7')], niva='lokalt_skjonn', lf=None, pris='fylkeskommunen fastset husleige (ikkje lovregulert)', mk='lov_direkte',
  rx=r'internat|elevheim|elevbolig|elevhybl|hybel|leiekontrakt elev', kostra='590', merknad=None)
k(id='fk:ot', navn='Oppfølgingstenesta', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Følgje opp ungdom som ikkje er i opplæring eller arbeid.', resultat='Kontakt, rettleiing og tilbod om opplæring, arbeid eller anna sysselsetjing.',
  hjemmel='oppll. § 9-4; opplæringsforskrifta § 8-3', kontroll=[(OPL,'9-4'),(OPF,'8-3')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'oppfølgingstjenesten|\(ot\)|elev som avbryter', kostra='563', merknad=None)
k(id='fk:vgo-overgang', navn='Opplæringstilbod i overgangen frå grunnskolen (førebuande tilbod)', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Gi dei som manglar faglege eller språklege føresetnader eit tilbod før vidaregåande trinn 1.', resultat='Plass i førebuande tilbod / kombinasjonsklasse.',
  hjemmel='oppll. § 9-6; § 9-7 (meir grunnskoleopplæring, «kan»)', kontroll=[(OPL,'9-6'),(OPL,'9-7')], niva='lokalt_skjonn', lf=None, pris=None, mk='lov_direkte',
  rx=r'(?!)', kostra='590', merknad='§ 9-7 er kompetanse og kunne vore eigen master; slått saman fordi formål og resultat er det same.')
k(id='fk:vgo-vurdering', navn='Fritak, tilrettelegging og vurdering i vidaregåande opplæring (eksamen og standpunkt)', omrade='Vidaregåande opplæring', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre rettferdig vurdering og høve til fritak der forskrifta gir rett.', resultat='Vedtak om fritak frå vurdering/eksamen, særskild tilrettelegging av eksamen, ny/utsett eksamen; klagebehandling før oversending.',
  hjemmel='opplæringsforskrifta §§ 9-18 til 9-24, § 9-34, § 9-36, § 9-37; klagereglar §§ 10-4 til 10-8', kontroll=[(OPF,'9-22'),(OPF,'9-23'),(OPF,'9-34'),(OPF,'10-4')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'klage på (standpunkt|sluttvurdering|formelle feil under eleveksamen|munnleg|muntlig|vurdering)|klageskjema for muntlig|klage - vurdering|redegjørelse - klage|fritak fra vurdering|fritak fra eksamen|tilrettelegging (på|av) eksam|tilrettelegging av eksam|eksamen i kroppsøving|ny eksamen|dokumentasjon for gyldig fravær|rett til gratis eksamen|tilbakebetaling av eksamensavgift|studiedag før eksamen', kostra='511-559', merknad='Statsforvaltaren er klageinstans for standpunkt og munnleg eksamen (forskrifta §§ 10-4–10-8); sjå sf:klage-vurdering.')
k(id='fk:dokumentasjon', navn='Vitnemål, kompetansebevis og fag-/sveinebrev', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Dokumentere oppnådd kompetanse.', resultat='Vitnemål, kompetansebevis, fag-/sveinebrev, praksisbrev og duplikat.',
  hjemmel='oppll. § 5-4, § 25-2; opplæringsforskrifta §§ 9-46 til 9-54', kontroll=[(OPL,'5-4'),(OPL,'25-2'),(OPF,'9-54')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'vitnemål|kompetansebevis|fagdokumentasjon|duplikat|fag-?/svennebrev|fag- og svennebrev|bestilling av dokumentasjon', kostra='511-581', merknad=None)
k(id='fk:privatist', navn='Eksamen som privatist', omrade='Vidaregåande opplæring', art='plikt', rolle='tjenesteyting',
  formal='Gi høve til å ta eksamen utan å delta i opplæringa.', resultat='Godkjend oppmelding, gjennomført eksamen, tilrettelegging og fritak for privatistar.',
  hjemmel='oppll. § 23-1; opplæringsforskrifta § 9-27 femte ledd, § 9-39', kontroll=[(OPL,'23-1'),(OPF,'9-27')], niva='nasjonalt_lik', lf=None, pris='eksamensavgift fastsett nasjonalt', mk='lov_direkte',
  rx=r'privatist', kostra='590', merknad='At fylkeskommunen «skal» arrangere privatisteksamen, følgjer av forskrifta, ikkje direkte av § 23-1.')
k(id='fk:praksiskandidat', navn='Praksiskandidat: godkjenning av praksis og oppmelding til fag-/sveineprøve', omrade='Fag- og yrkesopplæring', art='plikt', rolle='myndighetsutovelse',
  formal='Formalisere yrkeskompetanse opparbeidd gjennom praksis.', resultat='Vedtak om godkjend praksis og oppmelding til prøve.',
  hjemmel='oppll. § 23-2; opplæringsforskrifta § 9-56 tredje ledd', kontroll=[(OPL,'23-2'),(OPF,'9-56')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'praksiskandidat|praksiskalkulator|realkompe|rkv og mfy', kostra='570', merknad=None)
k(id='fk:fagprove', navn='Fag-, sveine-, praksisbrev- og kompetanseprøve', omrade='Fag- og yrkesopplæring', art='plikt', rolle='tjenesteyting',
  formal='Prøve kandidaten sin kompetanse i lærefaget.', resultat='Gjennomført og vurdert prøve, tilrettelegging, ny/utsett prøve.',
  hjemmel='opplæringsforskrifta §§ 9-55 til 9-69 (prøvenemnd § 9-59); klage § 10-9 (klagenemnd, oppll. § 8-3) og § 10-10', kontroll=[(OPF,'9-55'),(OPF,'9-59'),(OPF,'9-62'),(OPF,'10-9'),(OPL,'8-3')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'fagprøve|fag-?/ ?svenne|svenneprøve|sveineprøve|kompetanseprøve|prøvenemn|prøvenemd|tilleggsprotokoll|kontinueringseksamen|easa part-66|oppmelding til fag',
  kostra='570', merknad='Oppnemning av prøvenemnder er intern; klage på ikkje bestått går til klagenemnd oppnemnd av departementet.')
k(id='fk:laerekontrakt', navn='Kontrakt om opplæring i bedrift (lærekontrakt, opplæringskontrakt, fagbrev på jobb)', omrade='Fag- og yrkesopplæring', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre at læretida i bedrift har ein godkjend og lovleg kontrakt.', resultat='Godkjend kontrakt, godkjende endringar, heving eller oppseiing, godskriving.',
  hjemmel='oppll. § 7-2, § 7-3; opplæringsforskrifta § 6-1, § 6-3, §§ 6-5 til 6-12', kontroll=[(OPL,'7-2'),(OPL,'7-3'),(OPF,'6-5')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'lærekontrakt|opplæringskontrakt|kontrakt (for|om) fagbrev|fagbrev på jobb|kontrakt til modulstrukturert|avbrudd i læretid|læretiden|læreforhold|heving av|innmelding til kontrakt|melding om modulstrukturert|avtale om opplæring i bedrift|avtale om opplæringstilbud|læretid i europa|erasmus|melde interesse for å ta imot lærling|melding om endring av stillingsprosent|oppstart etter avbrudd|søknad om å slutte',
  kostra='570', merknad='Heving (§ 7-3) har eigen heimel, men kan ikkje oppstå utan kontrakt; handling under masteren.')
k(id='fk:laerebedrift', navn='Godkjenning av lærebedrift og samarbeidsorgan (opplæringskontor)', omrade='Fag- og yrkesopplæring', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre at bedrifter som tek inn lærlingar, oppfyller krava.', resultat='Vedtak om godkjenning, nytt lærefag, tap av godkjenning; oppfølging.',
  hjemmel='oppll. § 7-5, § 7-9, § 7-12; opplæringsforskrifta §§ 6-13, 6-17 til 6-19', kontroll=[(OPL,'7-5'),(OPL,'7-9'),(OPL,'7-12'),(OPF,'6-18')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'lærebedrift|samarbeidsorgan|nytt lærefag|faglig leder|fagleg leiar|faglig leder|veiledning i bedrift|vigo bedrift|bekymringsmelding for lærling|avklaringsskjema bedrift|oppfølgingsskjema bedrift|registrering av samarbeidsorgan|læreplassgarantist',
  kostra='570', merknad=None)
k(id='fk:formidling', navn='Formidling til læreplass og anna tilbod på vidaregåande trinn 3', omrade='Fag- og yrkesopplæring', art='plikt', rolle='tjenesteyting',
  formal='Sikre læreplass eller anna fullverdig tilbod til søkjarar som oppfyller vilkåra.', resultat='Formidling til læreplass eller tilbod om Vg3 i skole.',
  hjemmel='oppll. § 5-6, § 7-7; opplæringsforskrifta § 6-2, §§ 7-1 til 7-6', kontroll=[(OPL,'5-6'),(OPL,'7-7'),(OPF,'7-2')], niva='lokal_forskrift_pakrevd', lf='opplæringsforskrifta § 7-2 (lokal forskrift om formidling, «skal»)', pris=None, mk='lov_direkte',
  rx=r'avklaringsskjema|søknad om læreplass|forhåndsavtale om læreplass|manuell søknad|læreplass', kostra='570', merknad=None)
k(id='fk:laerlingtilskudd', navn='Tilskot til lærebedrifter', omrade='Fag- og yrkesopplæring', art='plikt', rolle='tilskudd',
  formal='Finansiere opplæringa i godkjende lærebedrifter.', resultat='Basistilskot og særskilde tilskot (t.d. for kandidatar med særskilde behov).',
  hjemmel='oppll. § 7-8; opplæringsforskrifta § 6-15', kontroll=[(OPL,'7-8'),(OPF,'6-15')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'ekstratilskudd|ekstra veiledningstilskudd|veiledningstilskudd|tilskudd til opplæring av lærling|lærebedriftens rapport|2\. gangs fag|stimuleringsmidler (for opplæring i bedrift|- fagopplæring)|tilskot for kompetanseutvikling i lærebedrift',
  kostra='570', merknad='Lokale tilleggsordningar (t.d. stimuleringsmidlar) er tilleggstypar.')
k(id='fk:vaksne-vgo', navn='Vidaregåande opplæring for vaksne', omrade='Opplæring for vaksne', art='plikt', rolle='tjenesteyting',
  formal='Oppfylle retten til vidaregåande opplæring for vaksne.', resultat='Vedtak om inntak og opplæringstilbod (modulstrukturert), permisjon.',
  hjemmel='oppll. § 18-3, § 18-6, § 18-11; opplæringsforskrifta §§ 13-1 til 13-6', kontroll=[(OPL,'18-3'),(OPL,'18-11'),(OPF,'13-3')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'voksne|vaksne|modulstrukturert|moduler i |midtveisvurdering|voksenopplæring|permisjon videregående|karriere (troms|innlandet)|mer opplæring - karriere', kostra='581', merknad=None)
k(id='fk:vaksne-utan-rett', navn='Vidaregåande opplæring for vaksne utan rett', omrade='Opplæring for vaksne', art='kompetanse', rolle='tjenesteyting',
  formal='Gi opplæring til vaksne som har brukt opp retten.', resultat='Tilbod om opplæring.', hjemmel='oppll. § 18-5', kontroll=[(OPL,'18-5')], niva='lokalt_skjonn', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)', kostra='581', merknad='«kan»')
k(id='fk:realkompetanse', navn='Realkompetansevurdering', omrade='Opplæring for vaksne', art='plikt', rolle='myndighetsutovelse',
  formal='Kartleggje og dokumentere kompetanse vaksne har skaffa seg.', resultat='Kompetansebevis/vedtak om realkompetanse.',
  hjemmel='oppll. § 18-8; opplæringsforskrifta § 13-5, § 15-5', kontroll=[(OPL,'18-8'),(OPF,'13-5')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'realkompetansevurdering|\(rkv\)', kostra='581', merknad=None)
k(id='fk:karriere', navn='Karriererettleiing', omrade='Opplæring / karriere', art='plikt', rolle='tjenesteyting',
  formal='Gratis karriererettleiing for alle som bur i fylket.', resultat='Rettleiingssamtale.', hjemmel='oppll. § 28-9', kontroll=[(OPL,'28-9')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'karriere', kostra='590', merknad=None)
k(id='fk:opplaering-institusjon', navn='Opplæring for dei som bur i barnevernsinstitusjon, er innlagde i helseinstitusjon eller sit i fengsel', omrade='Opplæring', art='plikt', rolle='tjenesteyting',
  formal='Oppfylle opplæringsretten for barn, unge og vaksne i institusjon.', resultat='Opplæringstilbod.',
  hjemmel='oppll. § 28-3, § 28-4, § 28-5', kontroll=[(OPL,'28-3'),(OPL,'28-4'),(OPL,'28-5')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'barnevern(s)?institusjon|inn- og utmelding institusjoner|smi-skolen', kostra='590', merknad='Tre heimlar med same formål og resultat; slått saman.')
k(id='fk:integrering-norsk', navn='Opplæring i norsk og samfunnskunnskap for deltakarar i vidaregåande opplæring', omrade='Integrering', art='plikt', rolle='tjenesteyting',
  formal='Sikre norsk- og samfunnskunnskapsopplæring for innvandrarar som tek vidaregåande opplæring.', resultat='Opplæringstilbod.',
  hjemmel='integreringsloven § 30 andre ledd', kontroll=[('lov/2020/11/06/127','30')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'(?!)', kostra='590', merknad='Regionalt integreringsarbeid (§ 4) er intern.')
k(id='fk:fagskole', navn='Fagskoleutdanning (fylkeskommunalt ansvar og tilskot)', omrade='Høgare yrkesfagleg utdanning', art='plikt', rolle='tjenesteyting',
  formal='Sørgje for akkreditert fagskoleutdanning etter behovet.', resultat='Studietilbod; offentleg tilskot til fagskolar.',
  hjemmel='fagskoleloven § 3, § 29', kontroll=[('lov/2018/06/08/28','3'),('lov/2018/06/08/28','29')], niva='lokalt_skjonn', lf=None, pris='egenbetaling berre når tilskotet føreset det (§ 29)', mk='lov_direkte',
  rx=r'fagskole|høyere yrkesfaglig|høgare yrkesfagleg|yrkesfagskole|tilbydere av høyere yrkesfag|industrifagskolen', kostra='553-554',
  merknad='Studentvedtak (opptak, godskriving, tilrettelegging, permisjon) blir gjorde av fagskolen som institusjon, ikkje fylkeskommunen; dei er handlingar hos fagskolen.')
# --- Tannhelse ---
k(id='fk:tannhelse-prioritert', navn='Offentleg tannhelseteneste for prioriterte grupper', omrade='Tannhelse', art='plikt', rolle='tjenesteyting',
  formal='Regelmessig og oppsøkjande tannhelsetilbod til prioriterte grupper.', resultat='Undersøking og behandling (gratis eller med vederlag etter forskrift).',
  hjemmel='tannhelsetjenesteloven § 1-3 første ledd, § 2-1; klage § 2-3', kontroll=[(TANN,'1-3'),(TANN,'2-1'),(TANN,'2-3')], niva='lokalt_skjonn', lf=None,
  pris='tannhelsetjenesteloven § 2-2 og vederlagsforskrifta § 4 (fylkeskommunen fastset vederlaget for grupper etter § 1-3 bokstav g)', mk='lov_direkte',
  rx=r'tannhelse|tannbehandling|tannlegejournal|tannh|universitetstannklinikken - egen|bupa', kostra='660/665', merknad='Fylkeskommunen kan vedta fleire prioriterte grupper (§ 1-3 bokstav g). Klage på tannhelsetenesta (§ 2-3) er handling.')
k(id='fk:tannhelse-vaksne', navn='Tannhelsetenester til vaksne betalande pasientar', omrade='Tannhelse', art='kompetanse', rolle='tjenesteyting',
  formal='Tilby tannbehandling til vaksne utanfor prioriterte grupper.', resultat='Behandling mot betaling.',
  hjemmel='tannhelsetjenesteloven § 1-3 andre ledd', kontroll=[(TANN,'1-3')], niva='lokalt_skjonn', lf=None, pris='fylkeskommunens bestemmingar (§ 1-3 andre ledd)', mk='lov_direkte', rx=r'(?!)', kostra='665', merknad='«kan»')
# --- Samferdsel ---
k(id='fk:kollektiv', navn='Lokal kollektivtransport (rutetransport med buss, båt, ferje og bane)', omrade='Samferdsel', art='plikt', rolle='tjenesteyting',
  formal='Sørgje for lokal rutetransport innan fylket.', resultat='Rutetilbod, billett og refusjon; klage på tilleggsavgift.',
  hjemmel='yrkestransportlova § 22 (godtgjersle til lokal rutetransport); tilleggsavgift § 33', kontroll=[(YTL,'22'),(YTL,'33')], niva='lokalt_skjonn', lf=None,
  pris='takstar fastsette av fylkeskommunen/administrasjonsselskapet (ikkje lovregulert)', mk='lov_direkte',
  rx=r'kollektiv|brakar|billett|reisepenger og periodekort|krav om refusjon|skjema for refusjon|leskur|holdeplass|avvik fra operatører|bypakke|hurtigbåt', kostra='730-735',
  merknad='Lova seier «ansvar for å yte godtgjersle»; omfanget er lokalt skjønn. Ofte levert av eige administrasjonsselskap (Skyss, Kolumbus, AtB, Ruter, Brakar).')
k(id='fk:tt', navn='Tilrettelagd transport (TT-ordninga)', omrade='Samferdsel', art='tillegg', rolle='tjenesteyting',
  formal='Transporttilbod for personar som ikkje kan bruke ordinær kollektivtransport.', resultat='TT-kort med reisekvote.',
  hjemmel='Ingen lovheimel (statlege retningsliner og fylkeskommunale reglar)', kontroll=[], niva='lokalt_skjonn', lf=None, pris='eigenandel fastsett lokalt', mk='lov_direkte',
  rx=r'tt-kort|\btt\b', kostra='733', merknad='Alle fylkeskommunane har ordninga, men ho er ikkje lovpålagd. Teljast som tilleggstype.')
k(id='fk:drosjeloyve', navn='Drosjeløyve', omrade='Samferdsel / løyve', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre at persontransport utanfor rute med små motorvogner blir driven av løyvehavarar som fyller krava.', resultat='Vedtak om løyve, tilbakekall og dispensasjon frå løyveplikta.',
  hjemmel='yrkestransportlova § 9, § 12 andre ledd; einerett § 9 b', kontroll=[(YTL,'9'),(YTL,'12'),(YTL,'9 b')], niva='lokal_forskrift_mulig', lf='yrkestransportlova § 9 b første ledd (forskrift om einerett)', pris=None, mk='lov_direkte',
  rx=r'drosjeløyve|krav om drosjeløyve|driftsvilkår for drosje', kostra='730', merknad=None)
k(id='fk:drosjesentral', navn='Løyve for drosjesentral', omrade='Samferdsel / løyve', art='plikt', rolle='myndighetsutovelse',
  formal='Kontroll med drosjesentralar.', resultat='Løyve; pålegg om retting etter internkontrollreglane.', hjemmel='yrkestransportlova § 9 c, § 9 f, § 12 andre ledd',
  kontroll=[(YTL,'9 c'),(YTL,'9 f')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'sentralløyve|drosjesentral', kostra='730', merknad=None)
k(id='fk:ruteloyve', navn='Løyve til rutetransport innan fylket', omrade='Samferdsel / løyve', art='plikt', rolle='myndighetsutovelse',
  formal='Regulere persontransport i rute.', resultat='Behovsprøvd løyve.', hjemmel='yrkestransportlova § 13 andre ledd', kontroll=[(YTL,'13')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)', kostra='730', merknad='Ingen skjema i kjelda; ofte tildelt gjennom anbod.')
# --- Fylkesveg ---
k(id='fk:veg-avkjorsel', navn='Løyve til avkjørsle frå fylkesveg', omrade='Fylkesveg', art='plikt', rolle='myndighetsutovelse', formal='Trafikktryggleik og vegfunksjon.', resultat='Løyve til ny eller utvida bruk av avkjørsle.',
  hjemmel='veglova § 40, § 9 andre ledd (vegstyremakt)', kontroll=[(VEG,'40'),(VEG,'9')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'avkjørs', kostra='722', merknad='Ingen skjema i kjelda (søknaden går ofte via Statens vegvesen sitt skjema).')
k(id='fk:veg-byggegrense', navn='Løyve til tiltak innanfor byggegrensa langs fylkesveg', omrade='Fylkesveg', art='plikt', rolle='myndighetsutovelse', formal='Verne vegen og trafikktryggleiken.', resultat='Dispensasjon/løyve.',
  hjemmel='veglova § 29, § 30', kontroll=[(VEG,'29'),(VEG,'30')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'byggegrense', kostra='722', merknad='Fylkeskommunen kan fastsetje anna byggegrense for strekningar (§ 29), men som vedtak, ikkje forskrift.')
k(id='fk:veg-leidning', navn='Løyve til leidningar og graving i eller langs fylkesveg', omrade='Fylkesveg', art='plikt', rolle='myndighetsutovelse', formal='Verne vegen ved leidningsarbeid.', resultat='Løyve med vilkår (gravemelding).',
  hjemmel='veglova § 32', kontroll=[(VEG,'32')], niva='nasjonalt_lik', lf=None, pris='gebyr etter forskrift (§ 32 andre ledd)', mk='lov_direkte', rx=r'grav(ing|e|etillatelse|emelding)|ledningsanlegg|kryssing|nærføring', kostra='722', merknad=None)
k(id='fk:veg-reklame', navn='Løyve til reklameskilt langs fylkesveg', omrade='Fylkesveg', art='plikt', rolle='myndighetsutovelse', formal='Hindre trafikkfarleg reklame.', resultat='Løyve eller pålegg om fjerning.',
  hjemmel='veglova § 33', kontroll=[(VEG,'33')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'reklame', kostra='722', merknad=None)
k(id='fk:veg-bruk', navn='Løyve til bruk av vegareal (arrangement, lagring, inngrep)', omrade='Fylkesveg', art='plikt', rolle='myndighetsutovelse', formal='Kontroll med inngrep og bruk av vegens eigedomsområde.', resultat='Løyve.',
  hjemmel='veglova § 57 andre ledd', kontroll=[(VEG,'57')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'arrangement|vei- og sideareal|lagring av tømmer|bruk av veg|teknisk plangodkjenning|byggeplan', kostra='722', merknad='Teknisk plangodkjenning er lagd hit med usikker heimel.')
k(id='fk:veg-skilt', navn='Serviceskilt og vegvising til verksemder ved fylkesveg', omrade='Fylkesveg', art='plikt', rolle='myndighetsutovelse', formal='Einskapleg og trafikksikker skilting.', resultat='Vedtak om skilt.',
  hjemmel='vegtrafikkloven § 5 andre ledd; skiltforskrifta (skiltmyndigheit)', kontroll=[('lov/1965/06/18/4','5')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'serviceskilt|virksomhetsvisning|service og virksomhet|skilt til verksemd', kostra='722', merknad='Skiltforskrifta som legg mynde til fylkeskommunen, er ikkje kontrollert i korpuset.')
k(id='fk:trafikksikkerhet', navn='Fylkeskommunens trafikktryggleiksansvar', omrade='Samferdsel', art='intern', rolle='styring', formal='Tilrå og samordne trafikktryggleikstiltak.', resultat='Planar og fordeling av midlar.',
  hjemmel='vegtrafikkloven § 40 a', kontroll=[('lov/1965/06/18/4','40 a')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)', kostra='722', merknad='Tilskota til trafikktryggleik er tilleggstypar.')
# --- Kulturminne ---
k(id='fk:kml-undersoking', navn='Kulturminnefagleg vurdering og undersøking ved planar og tiltak', omrade='Kulturminne', art='plikt', rolle='myndighetsutovelse',
  formal='Avklare om tiltak råkar automatisk freda kulturminne.', resultat='Fråsegn, registrering/arkeologisk undersøking, varsel om kostnad.',
  hjemmel='kulturminneloven § 9 (undersøkingsplikt), § 10 (kostnader); forskrift om fagleg ansvarsfordeling', kontroll=[('lov/1978/06/09/50','9'),('lov/1978/06/09/50','10')], niva='nasjonalt_lik', lf=None, pris='kostnadar etter § 10', mk='forskrift_tillagt',
  rx=r'dokumentasjon av verneverdige|metallsøk', kostra='750', merknad='At fylkeskommunen er mynde, følgjer av forskrift om fagleg ansvarsfordeling, som ikkje er i korpuset (berre endringsforskrifter).')
k(id='fk:kml-dispensasjon', navn='Dispensasjon for inngrep i freda kulturminne (vedtaksfreda bygningar og automatisk freda kulturminne i fylkeskommunens ansvar)', omrade='Kulturminne', art='plikt', rolle='myndighetsutovelse',
  formal='Avvege vern mot inngrep.', resultat='Dispensasjon med vilkår eller avslag.',
  hjemmel='kulturminneloven § 8 første ledd, § 15 a; forskrift om fagleg ansvarsfordeling', kontroll=[('lov/1978/06/09/50','8'),('lov/1978/06/09/50','15 a')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'(?!)', kostra='750', merknad='Fordelinga mellom Riksantikvaren og fylkeskommunen kan ikkje kontrollerast i korpuset (hjemmel_usikker).')
k(id='fk:kml-tilskudd-freda', navn='Tilskot til freda kulturminne i privat eige', omrade='Kulturminne', art='plikt', rolle='tilskudd',
  formal='Halde ved like freda kulturminne i privat eige.', resultat='Tilskot.', hjemmel='forskrift om tilskudd til fredete kulturminner i privat eie § 5, § 15', kontroll=[('forskrift/2021/08/13/2508','5'),('forskrift/2021/08/13/2508','15')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig',
  rx=r'(?!)', kostra='750', merknad='Statlege midlar; Riksantikvaren er klageinstans.')
k(id='fk:utl-fagopplaering', navn='Godkjenning av utanlandsk fag- og yrkesopplæring (statleg)', omrade='Fag- og yrkesopplæring', art='statlig', rolle='myndighetsutovelse', formal='Godkjenne utanlandsk opplæring.', resultat='Vedtak frå departementet/direktoratet.',
  hjemmel='oppll. § 23-3, § 23-4', kontroll=[(OPL,'23-3')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'kkg|utdanning tatt i utlandet', kostra=None, merknad='Statleg; skjemaet er ein handling med anna ansvarleg.')
k(id='fk:kml-fredingsforslag', navn='Forslag om freding (fylkeskommunen førebur)', omrade='Kulturminne', art='statlig', rolle='myndighetsutovelse', formal='Freding av kulturminne.', resultat='Fredingsvedtak av Riksantikvaren.',
  hjemmel='kulturminneloven § 15, § 22', kontroll=[('lov/1978/06/09/50','15'),('lov/1978/06/09/50','22')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'fredning av kulturminne', kostra='750', merknad='Vedtaket er statleg; skjemaet er ein handling med Riksantikvaren som ansvarleg.')
# --- Natur, vassdrag, vilt, havbruk ---
k(id='fk:vassdrag-tiltak', navn='Løyve til fysiske tiltak i vassdrag med innlandsfisk', omrade='Natur og vassdrag', art='plikt', rolle='myndighetsutovelse',
  formal='Verne produksjonsvilkåra for fisk og andre ferskvassorganismar.', resultat='Løyve med vilkår.',
  hjemmel='forskrift om fysiske tiltak i vassdrag § 1 (fylkeskommunen for strekningar utan anadrom fisk), lakse- og innlandsfiskloven § 7', kontroll=[('forskrift/2004/11/15/1468','1'),('lov/1992/05/15/47','7')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'fysiske tiltak i vassdrag|krypsiv', kostra='716', merknad='Statsforvaltaren har strekningar med anadrom laksefisk og kreps (sf:vassdrag-tiltak).')
k(id='fk:fisk-utsetting', navn='Løyve til utsetjing av innlandsfisk', omrade='Natur og vassdrag', art='plikt', rolle='myndighetsutovelse', formal='Hindre spreiing av sjukdom og uønskte artar.', resultat='Løyve.',
  hjemmel='forskrift om utsetting av fisk og andre ferskvannsorganismer § 2', kontroll=[('forskrift/1993/11/11/1020','2')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'utsetting av innlandsfisk|fisketillatelse', kostra='716', merknad='«Søknad om fisketillatelse» er lagd hit med usikker heimel (truleg fiske for kultivering etter lakse- og innlandsfiskloven § 13).')
k(id='fk:kystsel', navn='Jakt på kystsel: lisens og fellingsløyve', omrade='Natur / hausting', art='plikt', rolle='myndighetsutovelse', formal='Regulere hausting av kystsel innan kvote.', resultat='Fellingsløyve og rapportering.',
  hjemmel='forskrift om kvoter i jakt på kystsel (2025-12-09 nr. 2503); heimel for fylkeskommunens rolle ikkje funnen i korpuset', kontroll=[('forskrift/2025/12/09/2503','1')], niva='lokalt_skjonn', lf=None, pris=None, mk='delegert_statlig',
  rx=r'kystsel|felt sel|seljakt', kostra='716', merknad='hjemmel_usikker: kvoteforskrifta nemner ikkje fylkeskommunen.')
k(id='fk:akvakultur', navn='Akvakulturløyve (sakshandsaming og tildeling)', omrade='Havbruk', art='plikt', rolle='myndighetsutovelse', formal='Tildele løyve til akvakultur.', resultat='Løyve, registrering i akvakulturregisteret.',
  hjemmel='akvakulturloven § 6 («departementet»), § 18; delegering/tildelingsforskrifter til fylkeskommunen', kontroll=[('lov/2005/06/17/79','6'),('lov/2005/06/17/79','18')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig',
  rx=r'havbruk', kostra='701', merknad='hjemmel_usikker: forskrifta som legg tildelinga til fylkeskommunen, er ikkje kontrollert.')
k(id='fk:friluftsliv', navn='Fordeling av statlege friluftslivsmidlar og fråsegn om statleg sikring', omrade='Friluftsliv', art='plikt', rolle='tilskudd', formal='Stimulere friluftsliv og sikre areal.', resultat='Tilskot; fråsegn til Miljødirektoratet.',
  hjemmel='forskrift om fylkeskommunenes oppgaver innenfor friluftslivsområdet § 1, § 3', kontroll=[('forskrift/2019/09/30/1310','1'),('forskrift/2019/09/30/1310','3')], niva='lokalt_skjonn', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'friluftsliv', kostra='716', merknad='Grensa mot tilleggstypane er uklar: fylkeskommunane har også eigne friluftsmidlar.')
k(id='fk:tilretteleggingsmidler-landbruk', navn='Regionale tilretteleggingsmidlar i landbruket', omrade='Næring / landbruk', art='plikt', rolle='tilskudd', formal='Utviklingstiltak i landbruket.', resultat='Tilskot.',
  hjemmel='forskrift om regionale tilretteleggingsmidler i landbruket', kontroll=[('forskrift/2019/12/20/2082','5')], niva='lokalt_skjonn', lf=None, pris=None, mk='delegert_statlig', rx=r'landbruksløftet|tilretteleggingsmidler i landbruket', kostra='701', merknad='Sjå SF-lista: statsforvaltaren forvaltar òg midlar etter same forskrift; fordelinga må kontrollerast.')
# --- Interne og andre ---
k(id='fk:regional-plan', navn='Regional planlegging og fråsegner til kommunale planar', omrade='Plan', art='intern', rolle='styring', formal='Regional planstrategi og planar; regionalt planforum.', resultat='Planar og fråsegner.',
  hjemmel='pbl. § 7-1, § 8-1, § 5-3', kontroll=[('lov/2008/06/27/71','8-1'),('lov/2008/06/27/71','5-3')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'planforum|regional plan|planprogram|høring|høyring|innspel|økonomiplan|fylkesstrategi|energiomstilling|tilbudsstruktur|eigengodkjent', kostra='713', merknad=None)
k(id='fk:aktorplikter', navn='Aktørplikter (innsyn, personvern, varsling, klage etter fvl.)', omrade='Felles', art='aktorplikt', rolle='styring', formal='Plikter alle offentlege organ har.', resultat='-',
  hjemmel='offentleglova § 3; fvl. § 18, § 28; personopplysningslova; aml. § 2 A', kontroll=[], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'henvendelse til|innsyn|gdpr|personopplysning|kritikkverdig|klage på vedtak tt|klage på gebyr|samtykke til at foresatte kan klage|fullmakt', kostra=None, merknad='Ikkje mastertenester.')

FORST=['fk:karriere','fk:utl-fagopplaering']

# -*- coding: utf-8 -*-
# Kandidatdata for lovpålagte kommunale mastertjenester. Felt, i rekkefølge:
# id, navn, omrade, art, rolle, formal, resultat, hjemmel, malgruppe,
# lf (hjemmel for lokal forskrift, '' = ingen), lfkrav ('pakrevd'/'kan'/''), skjonn (lokalt skjønn i vilkår/pris),
# niv (nasjonalt_lik / lokalt_skjonn / lokal_forskrift_mulig / lokal_forskrift_pakrevd),
# master (tittel på eksisterende master eller ''), kl (skjemaklynger), kf (navn i KF/NTK-lista, Stord), ptv (engelsk PTV-navn), merknad
# art: plikt | kompetanse | intern | aktorplikt
# rolle: tjenesteyting | myndighetsutovelse | melding | tilsyn | normgivning | styring

PBL = 'pbl'
D = []
def K(*a):
    D.append(a)

# ---------------- Barnehage ----------------
K('bhg-plass','Barnehageplass','Barnehage','plikt','tjenesteyting',
  'Sikre at barn under skolealder får et barnehagetilbud i kommunen de bor i.','Plass i barnehage fra august (eller innen fødselsmåneden), endring og oppsigelse.',
  'bhl § 10 andre ledd, § 16, § 17; forskrift om saksbehandling ved barnehageopptak','Foreldre til barn 1–5 år',
  'bhl § 20a (åpningstider), § 26 andre ledd (høyere bemanning)','kan','Søknadsfrist (§ 16 fjerde ledd) og opptakskriterier i vedtektene (§ 8)',
  'lokal_forskrift_mulig','Barnehageplass',['k:barnehage-plass','t:endring-overflytting-plass'],['Barnehageplass'],['Early childhood education and care in a municipal day-care centre'],'')
K('bhg-redusert-betaling','Redusert foreldrebetaling ved lav inntekt','Barnehage','plikt','tjenesteyting',
  'Gjøre barnehage økonomisk tilgjengelig for familier med lav inntekt.','Lavere foreldrebetaling (maks 6 % av inntekten).',
  'bhl § 20; forskrift om foreldrebetaling i barnehager § 3b','Foreldre med lav inntekt',
  'bhl § 20 første ledd andre punktum (lavere betaling enn maks)','kan','Kommunen kan gi lavere pris enn nasjonal maksimalpris',
  'lokal_forskrift_mulig','Redusert foreldrebetaling ved lav inntekt',['k:barnehage-redusert-betaling'],[],[],'Samme klynge dekker også gratis kjernetid.')
K('bhg-gratis-kjernetid','Gratis kjernetid i barnehage','Barnehage','plikt','tjenesteyting',
  'Øke barnehagedeltakelsen blant barn i familier med lav inntekt.','20 timer gratis per uke for 2–5-åringer.',
  'forskrift om foreldrebetaling i barnehager § 3d','Foreldre med lav inntekt',
  '','','','nasjonalt_lik','Gratis kjernetid',['k:barnehage-redusert-betaling'],[],[],'')
K('bhg-soskenmoderasjon','Søskenmoderasjon i barnehage','Barnehage','plikt','tjenesteyting',
  'Redusere kostnaden for familier med flere barn i barnehage.','Moderasjon på foreldrebetalingen.',
  'forskrift om foreldrebetaling i barnehager § 3','Foreldre med flere barn i barnehage',
  'bhl § 20 første ledd andre punktum','kan','','lokal_forskrift_mulig','Søskenmoderasjon',[],[],[],'Ofte automatisk; ingen egen skjemaklynge.')
K('bhg-spesped','Spesialpedagogisk hjelp','Barnehage','plikt','tjenesteyting',
  'Gi barn under skolealder med særlige behov hjelp til utvikling og læring.','Enkeltvedtak om spesialpedagogisk hjelp.',
  'bhl § 31, § 34 (sakkyndig vurdering)','Barn under skolealder med særlige behov',
  '','','','nasjonalt_lik','Spesialpedagogisk hjelp',['k:barnehage-spesialpedagogisk', 't:barnehage-pedagogisk-rapport'],['Spesialpedagogisk hjelp til barn', 'Alternativ kommunikasjon (ASK) for barnehagebarn'],['Early childhood education and care for children with special needs'],'')
K('bhg-tilrettelegging','Individuelt tilrettelagt barnehagetilbud','Barnehage','plikt','tjenesteyting',
  'Sikre at barn med nedsatt funksjonsevne kan nyttiggjøre seg barnehagetilbudet.','Tilrettelegging av barnehagetilbudet.',
  'bhl § 37','Barn med nedsatt funksjonsevne',
  '','','','nasjonalt_lik','Individuelt tilrettelagt barnehagetilbud',['t:barn-funksjonsevne-nedsatt-tilrettelegging'],['Individuell tilrettelegging av barnehagetilbodet for barn med nedsett funksjonsevne', 'Barnehagetilbod for barn med nedsett funksjonsevne'],[],'')
K('bhg-tegnsprak','Tegnspråkopplæring i barnehage','Barnehage','plikt','tjenesteyting',
  'Gi døve og hørselshemmede barn tegnspråkopplæring.','Enkeltvedtak om tegnspråkopplæring.',
  'bhl § 39','Barn under skolealder med tegnspråk som førstespråk eller behov',
  '','','','nasjonalt_lik','Tegnspråkopplæring',[],['Teiknspråkopplæring i barnehagen'],[],'')
K('bhg-skyss','Skyss til spesialpedagogisk hjelp','Barnehage','plikt','tjenesteyting',
  'Sikre at barn kommer seg til spesialpedagogisk hjelp.','Gratis skyss.',
  'bhl § 36','Barn med rett til spesialpedagogisk hjelp',
  '','','','nasjonalt_lik','',['k:barnehage-skyss'],[],[],'')
K('bhg-miljo','Trygt og godt barnehagemiljø (aktivitetsplikt)','Barnehage','plikt','tjenesteyting',
  'Sikre at barn som opplever krenkelser får hjelp.','Tiltak etter melding om barnehagemiljø.',
  'bhl §§ 41–43','Barn i barnehage og foreldre',
  '','','','nasjonalt_lik','',['k:barnehage-miljo'],['Barnehage – eit trygt og godt barnehagemiljø'],[],'Plikten ligger på barnehageeier, også private.')
K('bhg-etablering','Etableringsgodkjenning av privat barnehage','Barnehage','plikt','myndighetsutovelse',
  'Avgjøre om en ny privat barnehage får rett til tilskudd.','Vedtak om etableringsgodkjenning.',
  'bhl § 14','Private barnehageeiere',
  '','','Kommunen kan avslå ut fra lokale forhold (§ 14 andre ledd)','lokalt_skjonn','Etableringsgodkjenning av privat barnehage',['k:barnehage-godkjenning'],['Barnehage - etablering og drift'],['Care at a private day-care centre'],'')
K('bhg-driftsgodkjenning','Godkjenning av barnehagedriften','Barnehage','plikt','myndighetsutovelse',
  'Sikre at barnehager drives forsvarlig.','Driftsgodkjenning.',
  'bhl § 14 a; forskrift om familiebarnehager','Barnehageeiere',
  '','','','nasjonalt_lik','Godkjenning av barnehagedriften',['k:barnehage-godkjenning'],['Familiebarnehage - etablering og drift'],[],'')
K('bhg-tilskudd-private','Tilskudd til private barnehager','Barnehage','plikt','tjenesteyting',
  'Likebehandle private og kommunale barnehager.','Driftstilskudd til private barnehager.',
  'bhl § 19; forskrift om tildeling av tilskudd til private barnehager','Private barnehager',
  '','','Satsene beregnes fra kommunens egne utgifter','lokalt_skjonn','Tilskudd til private barnehager',['k:barnehage-tilskudd-private'],[],[],'')
K('bhg-tilsyn','Kommunens tilsyn med barnehager','Barnehage','plikt','tilsyn',
  'Kontrollere at barnehagene følger loven.','Tilsynsrapport og eventuelle pålegg.',
  'bhl § 10 første ledd, § 53','Barnehageeiere',
  '','','','nasjonalt_lik','Kommunens tilsyn med barnehager',['t:barnehage-arsrapport'],[],[],'Tilsyn er ikke en innbyggertjeneste; står som master fra barnehagedemoen.')
K('bhg-disp-utdanning','Dispensasjon fra utdannings- og norskkravet','Barnehage','plikt','myndighetsutovelse',
  'Åpne for midlertidige unntak fra kompetansekravene.','Vedtak om dispensasjon.',
  'forskrift om pedagogisk bemanning og dispensasjon i barnehager § 2, § 3','Barnehageeiere',
  '','','','nasjonalt_lik','Dispensasjon fra utdannings- og norskkravet',['k:barnehage-dispensasjon'],[],[],'Klyngen dekker alle tre dispensasjonene.')
K('bhg-disp-pedagognorm','Dispensasjon fra pedagognormen','Barnehage','plikt','myndighetsutovelse',
  'Åpne for midlertidige unntak fra pedagognormen.','Vedtak om dispensasjon.',
  'forskrift om pedagogisk bemanning og dispensasjon i barnehager','Barnehageeiere',
  '','','','nasjonalt_lik','Dispensasjon fra pedagognormen',['k:barnehage-dispensasjon'],[],[],'')
K('bhg-disp-grunnbemanning','Dispensasjon fra grunnbemanningen','Barnehage','plikt','myndighetsutovelse',
  'Åpne for midlertidige unntak fra bemanningsnormen.','Vedtak om dispensasjon.',
  'bhl § 26; forskrift om pedagogisk bemanning og dispensasjon i barnehager','Barnehageeiere',
  'bhl § 26 andre ledd (krav om høyere bemanning)','kan','','lokal_forskrift_mulig','Dispensasjon fra grunnbemanningen',['k:barnehage-dispensasjon'],[],[],'')

# ---------------- Grunnskole og opplæring ----------------
K('skole-plass','Skoleplass i grunnskolen (innskriving og skolebytte)','Grunnskole','plikt','tjenesteyting',
  'Oppfylle retten og plikten til grunnskoleopplæring på nærskolen.','Vedtak om skoleplass.',
  'opplæringslova § 2-1, § 2-6','Barn 6–16 år og foreldre',
  'opplæringslova § 2-6 første ledd (forskrift om skolekrinsar)','kan','Skolekretsgrenser',
  'lokal_forskrift_mulig','',['k:skole-innmelding', 'k:skole-bytte'],['Rett og plikt til grunnskule', 'Skulestart', 'Opplæring for bebuarar i asylmottak'],['Basic education'],'')
K('skole-skolestart','Utsatt eller tidlig skolestart','Grunnskole','plikt','myndighetsutovelse',
  'Tilpasse skolestarten til barnets utvikling.','Vedtak om utsatt eller tidlig skolestart.',
  'opplæringslova § 2-4','Foreldre til barn ved skolestart',
  '','','','nasjonalt_lik','',['k:skolestart-utsatt-tidlig'],[],[],'')
K('skole-permisjon','Permisjon fra opplæringen','Grunnskole','plikt','myndighetsutovelse',
  'Gi elever fri når opplæringen samlet sett er forsvarlig.','Vedtak om permisjon.',
  'opplæringslova § 2-2 fjerde ledd','Elever og foreldre',
  'opplæringslova § 2-2 fjerde ledd («Kommunen gir forskrift om permisjon»)','pakrevd','Vilkår og lengde fastsettes i lokal forskrift',
  'lokal_forskrift_pakrevd','',['k:skole-permisjon'],['Permisjon frå grunnskuleopplæring'],[],'')
K('skole-ito','Individuelt tilrettelagt opplæring (spesialundervisning)','Grunnskole','plikt','tjenesteyting',
  'Gi elever som ikke får tilfredsstillende utbytte, tilrettelagt opplæring.','Enkeltvedtak om individuelt tilrettelagt opplæring.',
  'opplæringslova § 11-6, § 11-7','Elever med særlige behov',
  '','','','nasjonalt_lik','',['k:skole-spesialundervisning-ppt'],['Hjelpemiddel og assistanse i skulen', 'Opplæring for elevar med høyrselshemming', 'Opplæring til elevar med synsnedsetjingar', 'Opplæring for elevar som bruker alternativ kommunikasjon (ASK)', 'Syns- og audiopedagogisk teneste', 'Logopedteneste for barn og unge'],['Support for learning in comprehensive school'],'')
K('skole-ppt','Pedagogisk-psykologisk tjeneste (sakkyndig vurdering)','Grunnskole','plikt','tjenesteyting',
  'Utrede barn og elever og hjelpe skoler og barnehager.','Sakkyndig vurdering og råd.',
  'opplæringslova § 11-12, § 11-13; bhl § 33','Barn, elever og foreldre',
  '','','','nasjonalt_lik','',['k:skole-spesialundervisning-ppt'],['PP-tenesta'],[],'Grensetilfelle: sakkyndig vurdering er ikke enkeltvedtak, men et eget tilbud.')
K('skole-sprak','Særskilt språkopplæring','Grunnskole','plikt','tjenesteyting',
  'Gi elever med annet morsmål norsk god nok til vanlig opplæring.','Vedtak om særskilt språkopplæring.',
  'opplæringslova § 3-6','Elever med annet morsmål enn norsk og samisk',
  '','','','nasjonalt_lik','',['k:skole-sarskilt-sprakopplaring'],['Språkopplæring for elevar med eit anna morsmål enn norsk'],['Instruction of Finnish or Swedish as a second language'],'')
K('skole-samisk','Opplæring i og på samisk','Grunnskole','plikt','tjenesteyting',
  'Ivareta samiske elevers rett til samisk opplæring.','Opplæring i samisk.',
  'opplæringslova § 3-2','Samiske elever',
  '','','','nasjonalt_lik','',['t:opplaering-samisk'],['Opplæring i og på samisk'],['Teaching of the Sámi language'],'')
K('skole-kvensk','Opplæring i kvensk/norskfinsk','Grunnskole','plikt','tjenesteyting',
  'Ivareta retten til kvensk opplæring i Troms og Finnmark.','Opplæring i kvensk.',
  'opplæringslova § 3-3','Elever med kvensk-finsk bakgrunn i Troms og Finnmark',
  '','','','nasjonalt_lik','',[],['Opplæring i kvensk/norskfinsk'],[],'Gjelder bare kommuner i Troms og Finnmark: ikke «alle kommuner».')
K('skole-tegnsprak','Opplæring i og på tegnspråk (grunnskole)','Grunnskole','plikt','tjenesteyting',
  'Gi elever med tegnspråk som førstespråk opplæring på tegnspråk.','Vedtak om tegnspråkopplæring.',
  'opplæringslova § 3-4','Døve og hørselshemmede elever',
  '','','','nasjonalt_lik','',[],[],[],'')
K('skole-skyss','Skoleskyss (farlig eller vanskelig skolevei)','Grunnskole','plikt','tjenesteyting',
  'Sikre trygg skolevei.','Vedtak om skyss eller reisegodtgjøring.',
  'opplæringslova § 28-7 første ledd (delt ansvar med fylkeskommunen)','Grunnskoleelever',
  '','','Vurdering av farlig skolevei','lokalt_skjonn','',['k:skoleskyss'],['Skuleskyss'],['School transport'],'Kommunen og fylkeskommunen deler ansvaret.')
K('skole-sfo','Skolefritidsordning (SFO)','Grunnskole','plikt','tjenesteyting',
  'Gi omsorg og tilsyn før og etter skoletid.','Plass i SFO.',
  'opplæringslova § 4-5','Elever 1.–4. trinn og elever med særlige behov 1.–7. trinn',
  'opplæringslova § 4-5 sjette ledd («Kommunen gir forskrift om skolefritidsordninga»)','pakrevd','Pris, opptak og åpningstid i lokal forskrift',
  'lokal_forskrift_pakrevd','',['k:sfo-plass'],[],['Morning and afternoon activities in basic education'],'Mangler i KF-lista hos Stord.')
K('skole-sfo-betaling','Redusert foreldrebetaling og gratis SFO','Grunnskole','plikt','tjenesteyting',
  'Gjøre SFO tilgjengelig uavhengig av inntekt.','Redusert pris eller gratis timer.',
  'opplæringsforskrifta § 2-4; opplæringslova § 4-5','Foreldre med lav inntekt; elever på 1.–2. trinn',
  'opplæringslova § 4-5 sjette ledd','pakrevd','',
  'lokal_forskrift_pakrevd','',['k:sfo-redusert-betaling'],[],[],'')
K('skole-leksehjelp','Gratis leksehjelp','Grunnskole','plikt','tjenesteyting',
  'Gi elever hjelp med skolearbeid.','Tilbud om leksehjelp.',
  'opplæringslova § 4-4','Grunnskoleelever',
  '','','Omfang og organisering','lokalt_skjonn','',['k:leksehjelp'],['Lekser og leksehjelp'],[],'')
K('skole-kulturskole','Kulturskole','Grunnskole','plikt','tjenesteyting',
  'Gi barn og unge opplæring i kunst- og kulturfag.','Plass i kulturskolen.',
  'opplæringslova § 26-1','Barn og unge',
  '','','Tilbud, opptak og pris fastsettes lokalt','lokalt_skjonn','',['k:kulturskole'],[],['Basic education in the arts'],'')
K('skole-voksne','Grunnskole og forberedende opplæring for voksne','Grunnskole','plikt','tjenesteyting',
  'Gi voksne uten fullført grunnskole forberedende opplæring.','Vedtak om opplæring.',
  'opplæringslova § 18-2, § 19-5','Voksne uten grunnskole',
  'opplæringslova § 20-3 (lokale ordensregler)','kan','','lokal_forskrift_mulig','',['k:voksen-grunnskole'],['Førebuande opplæring for vaksne'],[],'')
K('skole-skolemiljo','Trygt og godt skolemiljø (aktivitetsplikt)','Grunnskole','plikt','tjenesteyting',
  'Sikre at elever som ikke har det trygt, får hjelp.','Tiltak etter melding om skolemiljø.',
  'opplæringslova § 12-4','Elever og foreldre',
  '','','','nasjonalt_lik','',['k:skole-skolemiljo'],['Skulemiljø - det psykososiale miljøet','Skulemiljø - det fysiske miljøet'],[],'')
K('skole-fritak-livssyn','Fritak fra aktiviteter i opplæringen','Grunnskole','plikt','melding',
  'Ivareta foreldres rett til fritak av livssynsgrunner.','Fritak etter skriftlig melding.',
  'opplæringslova § 14-6','Foreldre og elever',
  '','','','nasjonalt_lik','',['k:skole-fritak-livssyn','t:fritak-opplaering'],['Fritak frå enkelte aktivitetar på grunn av livssyn'],[],'')
K('skole-fritak-vurdering','Fritak fra vurdering med karakter','Grunnskole','plikt','myndighetsutovelse',
  'Unnta elever med særlige behov fra karaktervurdering.','Vedtak om fritak.',
  'opplæringsforskrifta § 9-19, § 9-21','Elever med individuelt tilrettelagt opplæring',
  '','','','nasjonalt_lik','',['k:skole-fritak-vurdering'],['Vurderingar og karakterar i grunnskulen'],[],'')
K('skole-karakterklage','Klage på standpunktkarakter','Grunnskole','plikt','myndighetsutovelse',
  'Sikre riktig karaktersetting.','Ny vurdering av karakteren.',
  'opplæringsforskrifta § 10-4, § 10-7','Elever i ungdomsskolen',
  '','','','nasjonalt_lik','',['k:skole-karakterklage'],[],[],'')
K('skole-eksamen-tilrettelegging','Særskilt tilrettelegging av eksamen','Grunnskole','plikt','myndighetsutovelse',
  'Gi elever med særlige behov likeverdig eksamen.','Vedtak om tilrettelegging.',
  'opplæringsforskrifta § 9-34','Elever',
  '','','','nasjonalt_lik','',['k:skole-eksamen-tilrettelegging','t:eksamen-tid-utvida'],[],[],'')
K('skole-fravaer','Fravær som ikke føres på vitnemålet','Grunnskole','plikt','myndighetsutovelse',
  'Unnta dokumentert fravær fra vitnemålet.','Vedtak om at fravær ikke føres.',
  'opplæringsforskrifta § 9-44 tredje ledd','Elever i ungdomsskolen',
  '','','','nasjonalt_lik','',['k:skole-fravaer-vitnemal'],[],[],'')
K('skole-heimeopplaering','Privat grunnskoleopplæring i hjemmet','Grunnskole','plikt','melding',
  'Føre kontroll med hjemmeundervisning.','Mottak av melding og tilsyn.',
  'opplæringslova (heimeopplæring, usikker paragraf)','Foreldre',
  '','','','nasjonalt_lik','',[],['Privat grunnskuleopplæring i heimen'],[],'')
K('skole-forsikring','Ulykkesforsikring for elever','Grunnskole','plikt','tjenesteyting',
  'Sikre elever ved ulykker.','Forsikringsdekning.',
  'opplæringslova § 28-8','Elever',
  '','','','nasjonalt_lik','',[],['Ulykkesforsikring for elevar i grunnskulen'],[],'Automatisk ytelse; ingen søknad.')

# ---------------- Helse og omsorg ----------------
K('ho-hjemmesykepleie','Helsetjenester i hjemmet (hjemmesykepleie)','Helse og omsorg','plikt','tjenesteyting',
  'Gi nødvendig helsehjelp i hjemmet.','Vedtak om hjemmesykepleie.',
  'hol § 3-2 første ledd nr. 6 bokstav a; pbrl § 2-1a','Personer som oppholder seg i kommunen',
  '','','Tildelingskriterier og omfang','lokalt_skjonn','',['k:hjemmetjenester','k:helse-omsorgstjenester'],['Heimesjukepleie'],['Home nursing'],'Klyngen «Søknad om helse- og omsorgstjenester» (198 kommuner) er en samlesøknad for flere mastere.')
K('ho-praktisk-bistand','Praktisk bistand og opplæring (hjemmehjelp)','Helse og omsorg','plikt','tjenesteyting',
  'Gi hjelp til daglige gjøremål.','Vedtak om praktisk bistand.',
  'hol § 3-2 første ledd nr. 6 bokstav b; forskrift om egenandel § 8–§ 10','Personer med behov for bistand',
  '','','Egenandel innenfor selvkost og inntektsgrense (egenandelsforskriften § 8)','lokalt_skjonn','',['k:hjemmetjenester','k:helse-omsorgstjenester','t:egenbetaling-inntektsforhold-oppgave-over','t:eigenbetaling-inntekstforhold-oppgave-over','t:eigenbetaling-inntektsforhold-oppgave-over'],['Heimehjelp'],['Home services'],'Matombringing er en lokal variant.')
K('ho-bpa','Brukerstyrt personlig assistanse (BPA)','Helse og omsorg','plikt','tjenesteyting',
  'Gi brukeren styring over egen praktisk bistand.','Vedtak om BPA.',
  'hol § 3-8; pbrl § 2-1d','Personer under 67 år med stort behov for bistand',
  '','','','nasjonalt_lik','Brukerstyrt personlig assistanse (BPA)',['k:bpa'],['Brukarstyrt personleg assistanse'],['Personal assistance'],'')
K('ho-stottekontakt','Støttekontakt','Helse og omsorg','plikt','tjenesteyting',
  'Gi personer en meningsfull fritid.','Vedtak om støttekontakt.',
  'hol § 3-2 første ledd nr. 6 bokstav b','Personer med behov for bistand i fritiden',
  '','','','lokalt_skjonn','',['k:stottekontakt'],['Støttekontakt'],['Support person and support family activities'],'')
K('ho-avlastning','Avlastning','Helse og omsorg','plikt','tjenesteyting',
  'Gi pårørende med særlig tyngende omsorgsarbeid fri.','Vedtak om avlastning.',
  'hol § 3-6 første ledd nr. 2; pbrl § 2-8','Pårørende med tyngende omsorgsarbeid',
  '','','','lokalt_skjonn','Avlastning',['k:avlastning'],['Avlasting','Sjukeheim - avlastingsopphald','Besøksheim / Å vere besøksheim'],['Support for informal care'],'')
K('ho-omsorgsstonad','Omsorgsstønad','Helse og omsorg','plikt','tjenesteyting',
  'Gi godtgjøring for særlig tyngende omsorgsarbeid.','Vedtak om omsorgsstønad.',
  'hol § 3-6 første ledd nr. 3; pbrl § 2-8','Pårørende med tyngende omsorgsarbeid',
  '','','Satser fastsettes lokalt','lokalt_skjonn','Omsorgsstønad',['k:omsorgsstonad'],['Omsorgsstønad'],['Support for informal care'],'')
K('ho-parorende-veiledning','Opplæring og veiledning til pårørende','Helse og omsorg','plikt','tjenesteyting',
  'Støtte pårørende med tyngende omsorgsarbeid.','Opplæring og veiledning.',
  'hol § 3-6 første ledd nr. 1','Pårørende',
  '','','','lokalt_skjonn','',[],['Støtte til pårørande'],[],'')
K('ho-langtid','Langtidsopphold i sykehjem eller heldøgns omsorgsbolig','Helse og omsorg','plikt','tjenesteyting',
  'Gi plass når dette er det eneste forsvarlige tilbudet.','Vedtak om langtidsopphold.',
  'hol § 3-2a; pbrl § 2-1e; forskrift om egenandel § 3','Personer med behov for heldøgns tjenester',
  'hol § 3-2a andre ledd («Kommunen skal gi forskrift med kriterier»)','pakrevd','Tildelingskriterier og venteliste i lokal forskrift',
  'lokal_forskrift_pakrevd','',['k:sykehjem'],['Sjukeheim - langtidsopphald', 'Eldreomsorg - verdigheitsgarantien', 'Pleie i livets sluttfase'],['Sheltered housing with 24-hour assistance'],'')
K('ho-korttid','Korttidsopphold i institusjon','Helse og omsorg','plikt','tjenesteyting',
  'Gi tidsbegrenset opphold for utredning, behandling eller rehabilitering.','Vedtak om korttidsopphold.',
  'hol § 3-2 første ledd nr. 6 bokstav c; forskrift om egenandel § 1','Personer med behov for tidsbegrenset opphold',
  '','','','lokalt_skjonn','',['k:sykehjem'],['Sjukeheim - korttidsopphald'],[],'')
K('ho-ohd','Øyeblikkelig hjelp døgnopphold (ØHD)','Helse og omsorg','plikt','tjenesteyting',
  'Gi akutt døgnopphold i kommunen i stedet for sykehus.','Døgnopphold.',
  'hol § 3-5 tredje ledd; forskrift om øyeblikkelig hjelp døgntilbud','Pasienter med akutt behov',
  '','','','nasjonalt_lik','',[],['Akutt helsehjelp døgnopphald'],[],'Tilgang via lege, ingen søknad.')
K('ho-dagaktivitet-demens','Dagaktivitetstilbud for hjemmeboende med demens','Helse og omsorg','plikt','tjenesteyting',
  'Gi aktivitet og avlastning for hjemmeboende med demens.','Plass i dagaktivitetstilbud.',
  'hol § 3-2 første ledd nr. 7','Hjemmeboende personer med demens',
  '','','','lokalt_skjonn','',[],[],['Social welfare day activities'],'')
K('ho-trygghetsalarm','Trygghetsalarm og velferdsteknologi','Helse og omsorg','plikt','tjenesteyting',
  'Gi trygghet og selvstendighet i hjemmet.','Vedtak om trygghetsalarm eller annen teknologi.',
  'hol § 3-2 første ledd nr. 6 bokstav b (som del av nødvendige tjenester)','Hjemmeboende med behov',
  '','','Egenbetaling og kriterier lokalt','lokalt_skjonn','',['k:trygghetsalarm'],['Velferdsteknologi'],[],'Uklart: ingen egen lovplikt; omfattet av «nødvendige tjenester».')
K('ho-hjelpemidler','Korttidsutlån av tekniske hjelpemidler','Helse og omsorg','plikt','tjenesteyting',
  'Gi hjelpemidler ved midlertidig behov.','Utlån av hjelpemiddel.',
  'hol § 3-1, § 3-2 første ledd nr. 5 (usikker)','Personer med midlertidig funksjonsnedsettelse',
  '','','','lokalt_skjonn','',[],['Tekniske hjelpemiddel - utlån'],['Assistive device services'],'Varige hjelpemidler er NAV (folketrygdloven § 10-6).')
K('ho-rehab','Habilitering og rehabilitering','Helse og omsorg','plikt','tjenesteyting',
  'Gi hjelp til å gjenvinne eller utvikle funksjonsevne.','Rehabiliteringstilbud (også i hjemmet).',
  'hol § 3-2 første ledd nr. 5; forskrift om habilitering, rehabilitering og koordinator','Personer med nedsatt funksjonsevne',
  '','','','lokalt_skjonn','',[],[],['Medical rehabilitation services'],'')
K('ho-fysio','Fysioterapi','Helse og omsorg','plikt','tjenesteyting',
  'Gi fysioterapi til dem som trenger det.','Behandling hos kommunal eller avtalefysioterapeut.',
  'hol § 3-2 andre ledd; § 3-2 første ledd nr. 4–5','Innbyggere med behov',
  '','','','nasjonalt_lik','',['k:fysio-ergo-logoped'],[],['Physiotherapy services'],'Ofte ikke vedtak; henvisning/venteliste.')
K('ho-ergo','Ergoterapi','Helse og omsorg','plikt','tjenesteyting',
  'Gi hjelp til å mestre hverdagen ved nedsatt funksjon.','Vurdering, tilrettelegging og hjelpemidler.',
  'hol § 3-2 andre ledd','Innbyggere med behov',
  '','','','nasjonalt_lik','',['k:fysio-ergo-logoped'],[],['Occupational therapy services'],'')
K('ho-psykisk-rus','Psykiske helse- og rustjenester','Helse og omsorg','plikt','tjenesteyting',
  'Gi hjelp ved psykiske plager og rusproblemer.','Samtaler, oppfølging og vedtak om tjenester.',
  'hol § 3-1, § 3-2; § 3-2 andre ledd (psykolog)','Barn, unge og voksne med psykiske plager eller rusproblemer',
  '','','','lokalt_skjonn','',['k:psykisk-helse-rus'],['Psykiske helsetenester','Hjelp til rusmiddelavhengige'],['Mental health services','Substance abuse rehabilitation'],'')
K('ho-ip','Individuell plan','Helse og omsorg','plikt','tjenesteyting',
  'Samordne langvarige og koordinerte tjenester.','Individuell plan.',
  'hol § 7-1; pbrl § 2-5; sotjl § 28; forskrift om individuell plan','Personer med behov for langvarige, koordinerte tjenester',
  '','','','nasjonalt_lik','Individuell plan',['k:individuell-plan-koordinator','t:eining-koordinerande'],['Individuell plan - eit individuelt tilpassa tenestetilbod'],[],'')
K('ho-koordinator','Koordinator','Helse og omsorg','plikt','tjenesteyting',
  'Gi én fast kontaktperson ved behov for langvarige tjenester.','Oppnevnt koordinator.',
  'hol § 7-2','Personer med behov for langvarige, koordinerte tjenester',
  '','','','nasjonalt_lik','',['k:individuell-plan-koordinator'],[],[],'')
K('ho-barnekoordinator','Barnekoordinator','Helse og omsorg','plikt','tjenesteyting',
  'Gi familier med barn med alvorlig sykdom eller funksjonsnedsettelse én koordinator.','Oppnevnt barnekoordinator.',
  'hol § 7-2 a','Familier med barn med alvorlig sykdom eller funksjonsnedsettelse',
  '','','','nasjonalt_lik','Barnekoordinator',['k:individuell-plan-koordinator'],['Barnekoordinator'],[],'')
K('ho-helsestasjon','Helsestasjonstjeneste 0–5 år','Helse og omsorg','plikt','tjenesteyting',
  'Fremme helse og forebygge sykdom hos små barn.','Konsultasjoner, vaksiner og oppfølging.',
  'hol § 3-2 første ledd nr. 1 bokstav b; forskrift om helsestasjons- og skolehelsetjenesten','Barn 0–5 år og foreldre',
  '','','','nasjonalt_lik','',['k:helsestasjon'],[],['Child welfare clinic services'],'')
K('ho-skolehelse','Skolehelsetjeneste og helsestasjon for ungdom','Helse og omsorg','plikt','tjenesteyting',
  'Fremme helse hos skoleelever og ungdom.','Lavterskeltilbud i skolen og for ungdom.',
  'hol § 3-2 første ledd nr. 1 bokstav a; forskrift om helsestasjons- og skolehelsetjenesten','Elever og ungdom til 20 år',
  '','','','nasjonalt_lik','',['k:helsestasjon'],['Skulehelseteneste'],['School health care services'],'')
K('ho-svangerskap','Svangerskaps- og barselomsorg (jordmor)','Helse og omsorg','plikt','tjenesteyting',
  'Følge opp gravide og nybakte foreldre.','Svangerskapskontroller og barseloppfølging.',
  'hol § 3-2 første ledd nr. 2','Gravide og foreldre',
  '','','','nasjonalt_lik','',['k:helsestasjon'],['Svangerskapsomsorg','Barselgrupper'],['Maternity clinic services'],'')
K('ho-fastlege','Fastlegeordning','Helse og omsorg','plikt','tjenesteyting',
  'Sikre at alle innbyggere har en fast allmennlege.','Fastlege på liste.',
  'hol § 3-2 første ledd nr. 4; fastlegeforskriften','Alle innbyggere',
  '','','','nasjonalt_lik','',['k:legevakt-lege'],[],['Appointment with a doctor or a nurse'],'Bytte av fastlege skjer i statlig løsning (Helsenorge).')
K('ho-legevakt','Legevakt','Helse og omsorg','plikt','tjenesteyting',
  'Gi akutt medisinsk hjelp hele døgnet.','Legevakthjelp.',
  'hol § 3-2 første ledd nr. 3, § 3-5; akuttmedisinforskriften','Alle som oppholder seg i kommunen',
  '','','','nasjonalt_lik','',['k:legevakt-lege'],['Legevakt'],['Emergency physician services'],'')
K('ho-vaksine','Vaksinasjon i nasjonalt program','Helse og omsorg','plikt','tjenesteyting',
  'Beskytte befolkningen mot smittsomme sykdommer.','Vaksine.',
  'smittevernloven § 3-8; forskrift om nasjonalt vaksinasjonsprogram','Barn, unge og risikogrupper',
  '','','','nasjonalt_lik','',[],['Vaksine'],['Vaccination services'],'')
K('ho-tuberkulose','Tuberkuloseundersøkelse','Helse og omsorg','plikt','tjenesteyting',
  'Forebygge spredning av tuberkulose.','Undersøkelse og oppfølging.',
  'tuberkuloseforskriften','Personer med plikt til undersøkelse (f.eks. innvandrere)',
  '','','','nasjonalt_lik','',[],['Tuberkuloseundersøking'],[],'')
K('ho-innsatte','Helse- og omsorgstjenester til innsatte','Helse og omsorg','plikt','tjenesteyting',
  'Gi innsatte i fengsel likeverdige tjenester.','Helsetjenester i fengselet.',
  'hol § 3-9','Innsatte',
  '','','','nasjonalt_lik','',[],['Helse- og omsorgstenestetilbod til innsette i fengsel', 'Sosialtenester for innsette i fengsel'],[],'Gjelder bare vertskommuner for fengsel: ikke «alle kommuner».')
K('ho-omsorgsbolig','Omsorgsbolig','Helse og omsorg','kompetanse','tjenesteyting',
  'Gi tilrettelagt bolig til personer med omsorgsbehov.','Leiekontrakt for omsorgsbolig.',
  'boligsosialloven § 6, § 7; hol § 3-2a (heldøgns)','Personer med omsorgsbehov',
  '','','Kriterier og husleie lokalt','lokalt_skjonn','',['k:omsorgsbolig'],['Omsorgsbustad'],[],'Ingen plikt til å ha omsorgsboliger; tildeling er bistand etter boligsosialloven.')

# ---------------- Sosiale tjenester (NAV-kontoret) ----------------
K('sos-okonomisk','Økonomisk stønad (sosialhjelp)','Sosiale tjenester','plikt','tjenesteyting',
  'Sikre livsopphold for dem som ikke kan forsørge seg selv.','Vedtak om økonomisk stønad.',
  'sotjl § 18','Personer uten midler til livsopphold',
  '','','Kommunale satser (veiledende statlige retningslinjer)','lokalt_skjonn','',['k:okonomisk-sosialhjelp'],['Økonomisk sosialhjelp'],['Supplementary or preventive social assistance'],'')
K('sos-sarlige','Stønad i særlige tilfeller','Sosiale tjenester','kompetanse','tjenesteyting',
  'Hjelpe personer gjennom en vanskelig livssituasjon.','Vedtak om økonomisk hjelp.',
  'sotjl § 19','Personer i vanskelig livssituasjon',
  '','','Fullt skjønn','lokalt_skjonn','',[],[],[],'')
K('sos-midlertidig-bolig','Midlertidig botilbud','Sosiale tjenester','plikt','tjenesteyting',
  'Sikre tak over hodet for dem som ikke klarer det selv.','Vedtak om midlertidig botilbud.',
  'sotjl § 27','Bostedsløse',
  '','','','lokalt_skjonn','',[],['Mellombels butilbod'],[],'')
K('sos-kvp','Kvalifiseringsprogram','Sosiale tjenester','plikt','tjenesteyting',
  'Hjelpe personer med svak tilknytning til arbeidslivet i arbeid.','Vedtak om program og kvalifiseringsstønad.',
  'sotjl § 29; forskrift om kvalifiseringsprogram','Personer 18–67 år med vesentlig nedsatt arbeidsevne',
  '','','','nasjonalt_lik','',['t:kvalifiseringsprogram','t:egenmelding-fravaer-kvalifiseringsprogram'],['Kvalifiseringsprogram'],[],'')
K('sos-radgivning','Opplysning, råd og veiledning (økonomisk rådgivning)','Sosiale tjenester','plikt','tjenesteyting',
  'Forebygge og løse sosiale og økonomiske problemer.','Råd og veiledning, også gjeldsrådgivning.',
  'sotjl § 17','Alle med behov',
  '','','','nasjonalt_lik','',[],['Økonomisk rådgjeving'],[],'')
K('sos-ip','Individuell plan etter sosialtjenesteloven','Sosiale tjenester','plikt','tjenesteyting',
  'Samordne langvarige tjenester for NAV-brukere.','Individuell plan.',
  'sotjl § 28','Personer med behov for langvarige tjenester',
  '','','','nasjonalt_lik','',[],[],[],'Kan slås sammen med «Individuell plan» (helse og omsorg) som én tverrsektoriell master.')
K('bolig-bistand','Bistand til vanskeligstilte på boligmarkedet (kommunal utleiebolig)','Bolig','plikt','tjenesteyting',
  'Hjelpe vanskeligstilte å skaffe og beholde en egnet bolig.','Vedtak om bistand, f.eks. kommunal bolig.',
  'boligsosialloven § 6, § 7','Vanskeligstilte på boligmarkedet',
  '','','Tildelingskriterier og husleie lokalt','lokalt_skjonn','',['k:kommunal-bolig'],['Hjelp til å skaffe bustad','Bustadrådgjevingsteneste'],['Municipal rental housing'],'')
K('bolig-startlan','Startlån','Bolig','kompetanse','tjenesteyting',
  'Hjelpe personer med langvarige finansieringsproblemer inn i egen bolig.','Lån til kjøp eller refinansiering.',
  'forskrift om lån fra Husbanken §§ 5-1–5-4','Personer med langvarige boligfinansieringsproblemer',
  '','','Lokale retningslinjer; kommunen velger om den vil ha ordningen','lokalt_skjonn','',['k:startlan','t:husbanken-lan'],['Startlån bustad'],[],'Statlig ordning som kommunen forvalter frivillig.')
K('bolig-tilskudd','Tilskudd til etablering og tilpasning av bolig','Bolig','kompetanse','tjenesteyting',
  'Hjelpe vanskeligstilte å etablere seg eller tilpasse boligen.','Tilskudd.',
  'forskrift om tilskudd til etablering og tilpasning i distriktskommuner; Husbankens tilskuddsregler','Vanskeligstilte og personer med funksjonsnedsettelse',
  '','','Kommunale rammer og prioriteringer','lokalt_skjonn','',['k:tilskudd-bolig'],['Tilskot til etablering i eigen bustad','Tilskot til tilpassing av bustad','Tilskot til utgreiing og prosjektering'],['Support for accessible housing'],'')
K('bolig-bostotte','Bostøtte (mottak og veiledning)','Bolig','plikt','tjenesteyting',
  'Hjelpe husstander med lav inntekt og høye boutgifter.','Bostøtte (vedtak fattes av Husbanken).',
  'bustøttelova § 3, § 8','Husstander med lav inntekt',
  '','','','nasjonalt_lik','',['k:bostotte'],['Bustønad'],[],'Vedtaket er statlig; kommunen bistår søkeren.')
K('krisesenter','Krisesentertilbud','Sosiale tjenester','plikt','tjenesteyting',
  'Gi beskyttelse og hjelp til personer utsatt for vold i nære relasjoner.','Rådgivning, botilbud og oppfølging.',
  'krisesenterlova § 2, § 3','Personer utsatt for vold i nære relasjoner',
  '','','','nasjonalt_lik','',[],['Krisesenter'],['Shelter activities'],'Ofte interkommunalt.')

# ---------------- Barnevern ----------------
K('bv-undersokelse','Bekymringsmelding og undersøkelse','Barnevern','plikt','myndighetsutovelse',
  'Avklare om et barn trenger tiltak fra barnevernet.','Undersøkelse og konklusjon.',
  'bvl § 2-1, § 2-2; § 13-2 (opplysningsplikt)','Barn og familier; alle som melder bekymring',
  '','','','nasjonalt_lik','',['k:barnevern-bekymring'],['Bekymringsmelding til barnevernet','Barnevernet si undersøking i heimen'],['Non-institutional child welfare'],'')
K('bv-hjelpetiltak','Hjelpetiltak fra barnevernet','Barnevern','plikt','tjenesteyting',
  'Bidra til positiv endring for barnet og familien.','Vedtak om hjelpetiltak.',
  'bvl § 3-1','Barn og familier',
  '','','','nasjonalt_lik','',[],['Barnevernet - Hjelpetiltak'],['Non-institutional child welfare'],'')
K('bv-fosterhjem','Fosterhjem: godkjenning, tilsyn og oppfølging','Barnevern','plikt','myndighetsutovelse',
  'Sikre barn som bor i fosterhjem.','Godkjent fosterhjem, oppfølging og tilsynsfører.',
  'bvl § 9-10; fosterhjemsforskriften § 19','Fosterforeldre og barn i fosterhjem',
  '','','','nasjonalt_lik','',['k:fosterhjem'],['Omsorgsovertaking av eit barn','Samvære med barn under offentleg omsorg'],['Child welfare substitute care'],'')
K('bv-ettervern','Ettervern','Barnevern','plikt','tjenesteyting',
  'Hjelpe unge voksne som har hatt barnevernstiltak.','Vedtak om tiltak etter fylte 18 år.',
  'bvl kap. 8 (usikker paragraf)','Ungdom 18–25 år',
  '','','','nasjonalt_lik','',[],[],['Child welfare after-care'],'')

# ---------------- Integrering ----------------
K('int-intro','Introduksjonsprogram','Integrering','plikt','tjenesteyting',
  'Gi nyankomne flyktninger grunnleggende kvalifisering for arbeid og utdanning.','Vedtak om program og stønad.',
  'integreringsloven § 8, § 12','Flyktninger 18–55 år bosatt etter avtale',
  '','','','nasjonalt_lik','',['k:introduksjonsprogram'],['Introduksjonsprogram for innvandrarar'],['Multilingual civic orientation'],'')
K('int-norsk','Opplæring i norsk og samfunnskunnskap','Integrering','plikt','tjenesteyting',
  'Gi innvandrere norskferdigheter og samfunnskunnskap.','Vedtak om opplæring.',
  'integreringsloven § 26, § 30','Innvandrere 18–67 år med rett eller plikt',
  '','','','nasjonalt_lik','',['k:norsk-samfunnskunnskap'],['Opplæring i norsk og samfunnskunnskap for utlendingar'],[],'')
K('int-fritak','Fritak fra opplæring i norsk og samfunnskunnskap','Integrering','plikt','myndighetsutovelse',
  'Unnta personer som har tilstrekkelige ferdigheter eller særlige grunner.','Vedtak om fritak.',
  'integreringsloven § 29','Innvandrere med plikt til opplæring',
  '','','','nasjonalt_lik','',['k:norsk-samfunnskunnskap-fritak'],[],[],'')

# ---------------- Alkohol, servering og næring ----------------
K('alk-salg','Salgsbevilling for alkohol','Næring og bevilling','plikt','myndighetsutovelse',
  'Regulere salg av alkohol i butikk.','Salgsbevilling (vanligvis for fire år).',
  'alkoholloven § 1-7, § 3-1; § 3-1b (gårdssalg)','Næringsdrivende',
  'alkoholloven § 3-7 andre ledd (salgstider, ofte i lokal forskrift)','kan','Antall bevillinger, alkoholpolitisk handlingsplan (§ 1-7d)',
  'lokal_forskrift_mulig','',['k:salgsbevilling','k:salgsbevilling-gardssalg','t:alkohol-her-salsoyve-sokje-trykk'],['Salsløyve for alkohol'],[],'Kommunen behandler søknaden, men kan begrense antallet (kompetanse i vurderingen).')
K('alk-skjenk','Skjenkebevilling (alminnelig)','Næring og bevilling','plikt','myndighetsutovelse',
  'Regulere skjenking av alkohol.','Skjenkebevilling.',
  'alkoholloven § 1-7, § 4-2','Serveringssteder',
  'alkoholloven § 4-4 andre ledd (skjenketider, ofte i lokal forskrift)','kan','Antall, skjenketider og vilkår',
  'lokal_forskrift_mulig','',['k:skjenkebevilling','k:serverings-og-skjenkebevilling','t:bevilling'],['Skjenkjeløyve'],[],'')
K('alk-enkelt','Skjenkebevilling for en enkelt anledning','Næring og bevilling','plikt','myndighetsutovelse',
  'Tillate skjenking ved ett arrangement.','Bevilling for én anledning.',
  'alkoholloven § 1-6 andre ledd','Arrangører',
  'alkoholloven § 4-4 andre ledd','kan','',
  'lokal_forskrift_mulig','',['k:skjenkebevilling-enkelt-anledning','k:skjenkebevilling-enkelt-anledning-ambulerende'],['Skjenkjeløyve - ambulerande / for eit enkelt høve'],[],'')
K('alk-ambulerende','Ambulerende skjenkebevilling (sluttet selskap)','Næring og bevilling','plikt','myndighetsutovelse',
  'Tillate skjenking i sluttet selskap på ulike steder.','Ambulerende bevilling.',
  'alkoholloven § 4-5','Skjenkesteder og cateringvirksomheter',
  'alkoholloven § 4-4 andre ledd','kan','',
  'lokal_forskrift_mulig','',['k:skjenkebevilling-ambulerende','k:skjenkebevilling-enkelt-anledning-ambulerende'],['Skjenkjeløyve - ambulerande / for eit enkelt høve'],[],'')
K('alk-utvidelse','Utvidet skjenketid eller skjenkeareal','Næring og bevilling','plikt','myndighetsutovelse',
  'Tillate skjenking utover fastsatt tid eller areal.','Vedtak om utvidelse.',
  'alkoholloven § 4-2 fjerde ledd, § 4-4 tredje ledd','Bevillingshavere',
  'alkoholloven § 4-4 andre ledd','kan','',
  'lokal_forskrift_mulig','',['k:skjenkebevilling-utvidelse'],[],[],'Kan være handling under «Skjenkebevilling».')
K('alk-gebyr','Bevillingsgebyr og omsetningsoppgave','Næring og bevilling','plikt','melding',
  'Kreve inn bevillingsgebyr etter omsatt mengde.','Gebyrvedtak.',
  'alkoholloven § 7-1; alkoholforskriften § 6-3','Bevillingshavere',
  '','','','nasjonalt_lik','',['k:alkohol-omsetningsoppgave'],[],[],'Plikt for næringen; kommunen må kreve gebyret.')
K('alk-endring','Melding om endring i bevilling (styrer, stedfortreder, eierskap)','Næring og bevilling','plikt','melding',
  'Holde bevillingen oppdatert.','Godkjenning av ny styrer eller stedfortreder.',
  'alkoholloven § 1-7c, § 1-10; serveringsloven § 14','Bevillingshavere',
  '','','','nasjonalt_lik','',['k:bevilling-endring','k:bevilling-styrer-stedfortreder','t:bevillinge-eksisterende-endrede-godkjenning-vilkar'],[],[],'Kan være handling under bevillingsmasterne.')
K('alk-kunnskapsprove','Kunnskapsprøven etter alkoholloven','Næring og bevilling','plikt','tjenesteyting',
  'Dokumentere at styrer og stedfortreder kjenner regelverket.','Bestått prøve.',
  'alkoholloven § 1-7c; alkoholforskriften § 5-2','Styrere og stedfortredere',
  '','','','nasjonalt_lik','',['k:kunnskapsprove-etablererprove'],['Kunnskapsprøva - alkohollova'],[],'')
K('serv-etablererprove','Etablererprøven for serveringsvirksomhet','Næring og bevilling','plikt','tjenesteyting',
  'Dokumentere at daglig leder kjenner regelverket.','Bestått prøve.',
  'serveringsloven § 5; forskrift om etablererprøve § 3','Daglige ledere av serveringssteder',
  '','','','nasjonalt_lik','',['k:kunnskapsprove-etablererprove'],['Etablerarprøven for serveringsverksemd'],[],'')
K('serv-bevilling','Serveringsbevilling','Næring og bevilling','plikt','myndighetsutovelse',
  'Sikre at serveringssteder drives av skikkede personer.','Serveringsbevilling.',
  'serveringsloven § 3, § 8','Serveringssteder',
  'serveringsloven § 15 (åpningstider)','kan','',
  'lokal_forskrift_mulig','',['k:serveringsbevilling','k:serverings-og-skjenkebevilling'],[],[],'Mangler i KF-lista hos Stord.')
K('film-konsesjon','Konsesjon for filmfremvisning','Næring og bevilling','plikt','myndighetsutovelse',
  'Regulere offentlig filmfremvisning.','Konsesjon.',
  'film- og videogramlova § 2','Kinoer og arrangører',
  '','','','nasjonalt_lik','',['t:filmfremvisning-konsesjon'],['Film og video - konsesjon for framvising'],[],'')

# ---------------- Plan, bygg og geodata ----------------
K('pbl-tillatelse','Tillatelse til tiltak (byggesøknad)','Plan og bygg','plikt','myndighetsutovelse',
  'Sikre at byggetiltak følger plan og regelverk.','Ett-trinns- eller rammetillatelse.',
  'pbl § 20-2, § 20-3, § 21-2, § 21-7; byggesaksforskriften','Tiltakshavere',
  'pbl § 33-1 (gebyrforskrift)','kan','Kommuneplan og reguleringsplaner styrer utfallet',
  'lokal_forskrift_mulig','',['k:byggesoknad', 'k:bruksendring', 'k:riving', 'k:ansvarsrett', 'k:gjennomforingsplan', 't:komplettering-mangelfull', 't:kontrollerklaering-sluttrapport', 'k:nabovarsel', 't:naboerklaering', 't:nabosamtykke', 't:avstandserklaering', 't:avstandserklaering-nabosamtykke'],['Driftsbygning i landbruket', 'Nabovarsel - byggjesak', 'Sjølvbyggjar', 'Reklameskilt langs veg', 'Byggavfall - kjeldesortering'],['Building permit','Permit to demolish a building'],'Nabovarsel, ansvarsrett og gjennomføringsplan er handlinger under denne masteren.')
K('pbl-uten-ansvarsrett','Tillatelse til tiltak uten ansvarsrett','Plan og bygg','plikt','myndighetsutovelse',
  'Forenkle mindre tiltak som tiltakshaver kan stå for selv.','Tillatelse.',
  'pbl § 20-4','Private tiltakshavere',
  'pbl § 33-1','kan','Planbestemmelser',
  'lokal_forskrift_mulig','',['k:tiltak-uten-ansvarsrett','k:plassering-ferdigstilt-tiltak'],['Mindre byggjetiltak på utbygd eigedom'],[],'')
K('pbl-igangsetting','Igangsettingstillatelse','Plan og bygg','plikt','myndighetsutovelse',
  'Tillate oppstart etter rammetillatelse.','Igangsettingstillatelse.',
  'pbl § 21-2 femte ledd','Tiltakshavere',
  'pbl § 33-1','kan','','lokal_forskrift_mulig','',['k:igangsettingstillatelse','t:ferdigstillelse-oppstart-tiltak'],[],[],'Kan være handling under «Tillatelse til tiltak».')
K('pbl-ferdigattest','Ferdigattest og midlertidig brukstillatelse','Plan og bygg','plikt','myndighetsutovelse',
  'Bekrefte at tiltaket er utført i samsvar med tillatelsen.','Ferdigattest eller midlertidig brukstillatelse.',
  'pbl § 21-10','Tiltakshavere',
  'pbl § 33-1','kan','','lokal_forskrift_mulig','',['k:ferdigattest-brukstillatelse'],[],[],'')
K('pbl-dispensasjon','Dispensasjon etter plan- og bygningsloven','Plan og bygg','plikt','myndighetsutovelse',
  'Åpne for unntak fra plan eller lov når vilkårene er oppfylt.','Vedtak om dispensasjon.',
  'pbl § 19-1, § 19-2','Tiltakshavere',
  'pbl § 33-1','kan','Skjønn innenfor § 19-2',
  'lokal_forskrift_mulig','',['k:dispensasjon-pbl'],[],['Derogation permit'],'')
K('pbl-forhandskonferanse','Forhåndskonferanse i byggesak','Plan og bygg','plikt','tjenesteyting',
  'Avklare rammer før søknad sendes.','Møte og referat.',
  'pbl § 21-1; byggesaksforskriften § 6-1','Tiltakshavere',
  'pbl § 33-1','kan','','lokal_forskrift_mulig','',['k:forhandskonferanse'],['Førehandskonferanse'],[],'')
K('pbl-ulovlighet','Oppfølging av ulovlige byggetiltak','Plan og bygg','plikt','tilsyn',
  'Sikre at ulovlige forhold rettes.','Pålegg, tvangsmulkt eller annen reaksjon.',
  'pbl § 32-1','Alle som melder; eiere',
  '','','','nasjonalt_lik','',['k:ulovlig-tiltak-tips'],[],[],'')
K('pbl-privat-plan','Privat forslag til reguleringsplan (planinitiativ og oppstartsmøte)','Plan og bygg','plikt','myndighetsutovelse',
  'Behandle private planforslag.','Oppstartsmøte, referat og vedtak om planen.',
  'pbl § 12-8, § 12-11; forskrift om behandling av private forslag til detaljregulering','Forslagsstillere',
  'pbl § 33-1','kan','Kommunen kan stoppe planinitiativ (§ 12-8)',
  'lokal_forskrift_mulig','',['k:reguleringsplan-oppstart','t:oppstartsmote'],['Reguleringsplan - rett til å fremje forslag'],['Influencing local detailed planning'],'')
K('pbl-medvirkning','Medvirkning og innspill i planprosesser','Plan og bygg','plikt','tjenesteyting',
  'Sikre at innbyggere kan påvirke planene.','Høring og offentlig ettersyn.',
  'pbl § 5-1, § 5-2','Alle innbyggere og berørte',
  '','','','nasjonalt_lik','',['k:horingssvar','t:din-mening-plansake-si'],['Kommunal planlegging - medverknad'],['Influencing the local master planning process'],'Klyngen «Høringssvar» (150 kommuner) gjelder også andre høringer enn plan.')
K('seksjonering','Seksjonering og reseksjonering','Plan og bygg','plikt','myndighetsutovelse',
  'Dele en eiendom i eierseksjoner.','Seksjoneringsvedtak og tinglysing.',
  'eierseksjonsloven § 11, § 20','Eiere',
  '','','Seksjoneringsgebyr fastsatt av kommunen (§ 15), ikke forskrift',
  'lokalt_skjonn','',['k:seksjonering'],['Eigarseksjonering/reseksjonering'],[],'')
K('matr-oppmaling','Oppmålingsforretning','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Fastsette eiendomsgrenser og føre dem i matrikkelen.','Oppmålingsforretning og matrikkelføring.',
  'matrikkellova § 33, § 35','Grunneiere',
  '','','Gebyrregulativ fastsatt av kommunestyret (matrikkellova § 32), ikke forskrift',
  'lokalt_skjonn','',['k:oppmalingsforretning'],['Oppmålingsforretning'],['Determinig property boundaries'],'')
K('matr-deling','Deling eller oppretting av grunneiendom','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Opprette nye eiendommer.','Tillatelse og matrikkelføring.',
  'matrikkellova § 9; pbl § 20-1 første ledd bokstav m','Grunneiere',
  'pbl § 33-1 (gebyr for delingstillatelsen)','kan','Planbestemmelser; matrikkelgebyr etter regulativ (§ 32)',
  'lokal_forskrift_mulig','',['k:matrikkel-deling','t:matrikkelskjema'],[],['Parcelling within local detailed plan areas'],'')
K('matr-arealoverforing','Arealoverføring','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Overføre areal mellom eiendommer.','Matrikkelført arealoverføring.',
  'matrikkellova § 15','Grunneiere',
  '','','Gebyrregulativ (matrikkellova § 32)','lokalt_skjonn','',['k:matrikkel-arealoverforing'],['Arealoverføring'],[],'')
K('matr-grensejustering','Grensejustering','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Justere grenser mellom eiendommer.','Matrikkelført grensejustering.',
  'matrikkellova § 16','Grunneiere',
  '','','Gebyrregulativ (matrikkellova § 32)','lokalt_skjonn','',['k:matrikkel-grensejustering'],['Grensejustering'],[],'')
K('matr-sammenslaing','Sammenslåing av matrikkelenheter','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Slå sammen eiendommer.','Matrikkelført sammenslåing.',
  'matrikkellova § 18; matrikkelforskriften § 43','Grunneiere',
  '','','Gebyrregulativ (matrikkellova § 32)','lokalt_skjonn','',['k:matrikkel-sammenslaing'],['Samanslåing av matrikkeleiningar (eigedommar)'],[],'')
K('matr-klarlegging','Klarlegging av eksisterende grense','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Klarlegge grenser som er usikre.','Matrikkelført grense.',
  'matrikkellova § 17','Grunneiere',
  '','','Gebyrregulativ (matrikkellova § 32)','lokalt_skjonn','',['k:matrikkel-klarlegging-grense'],[],[],'')
K('matr-retting','Retting av matrikkelen','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Rette feil i matrikkelen.','Rettet matrikkel.',
  'matrikkellova § 26','Eiere og andre berørte',
  '','','','nasjonalt_lik','',['k:matrikkel-retting','k:boligspesifikasjon-matrikkel'],['Matrikkel - retting'],[],'')
K('matr-adresse','Tildeling av offisiell adresse','Matrikkel og geodata','plikt','myndighetsutovelse',
  'Gi alle bygninger og eiendommer en entydig adresse.','Adressevedtak.',
  'matrikkellova § 21','Eiere',
  'matrikkellova § 21 andre ledd (utfyllende lokale forskrifter)','kan','',
  'lokal_forskrift_mulig','',[],['Adressetildeling'],[],'')
K('matr-eiendomsinfo','Innsyn i matrikkel og eiendomsinformasjon','Matrikkel og geodata','plikt','tjenesteyting',
  'Gi tilgang til opplysninger om eiendommer.','Eiendomsinformasjon, meglerpakke og kart.',
  'matrikkellova § 30; kart- og planforskriften','Eiere, meglere og andre',
  '','','Gebyrregulativ (§ 32); pris for meglerpakke',
  'lokalt_skjonn','',['k:eiendomsinformasjon','k:kartbestilling'],[],[],'Uklart: meglerpakke og situasjonskart er delvis kommersielle produkter.')

# ---------------- Vei, trafikk, havn ----------------
K('veg-avkjorsel','Avkjørsel fra kommunal veg','Samferdsel','plikt','myndighetsutovelse',
  'Sikre trafikksikre avkjørsler.','Avkjørselstillatelse.',
  'veglova § 40','Eiere',
  '','','','nasjonalt_lik','',['k:avkjorsel'],['Avkøyrsel - privat avkøyrsel frå offentleg veg'],[],'')
K('veg-graving','Gravetillatelse i kommunal veg og grunn','Samferdsel','plikt','myndighetsutovelse',
  'Ivareta veg og ledninger ved graving.','Gravetillatelse.',
  'veglova § 32, § 57','Entreprenører og ledningseiere',
  '','','Lokale gravereglementer (ikke forskrift)','lokalt_skjonn','',['k:graving-kommunal-veg'],[],['Permits for using streets and green areas'],'')
K('veg-byggegrense','Dispensasjon fra byggegrense mot kommunal veg','Samferdsel','plikt','myndighetsutovelse',
  'Åpne for bygging nær veg når trafikksikkerheten tillater det.','Dispensasjon.',
  'veglova § 30','Eiere',
  '','','','nasjonalt_lik','',['k:byggegrense-veg-dispensasjon'],['Byggje- og aktivitetsforbod langs offentleg veg - dispensasjon'],[],'')
K('park-forflytningshemmede','Parkeringstillatelse for forflytningshemmede','Samferdsel','plikt','myndighetsutovelse',
  'Gi personer med nedsatt gangfunksjon tilgang til parkering.','Parkeringskort.',
  'forskrift om parkering for forflytningshemmede § 3, § 5','Personer med nedsatt gangfunksjon',
  '','','','nasjonalt_lik','',['k:parkering-forflytningshemmede'],['Parkeringsløyve for rørslehemma'],[],'')
K('park-beboer','Beboerparkering','Samferdsel','kompetanse','myndighetsutovelse',
  'Reservere parkering for beboere.','Parkeringstillatelse.',
  'vegtrafikkloven § 8 andre ledd; parkeringsforskriften § 29','Beboere i ordningens område',
  'vegtrafikkloven § 8 (kommunal ordning etter forskrift)','kan','Sone, pris og kriterier',
  'lokal_forskrift_mulig','',['k:beboerparkering'],[],[],'Bare kommuner som har innført ordningen.')
K('park-gebyrklage','Klage på parkeringsgebyr','Samferdsel','kompetanse','myndighetsutovelse',
  'Overprøve parkeringsgebyr fra kommunal parkeringsmyndighet.','Vedtak i klagesaken.',
  'parkeringsforskriften § 44; forskrift om offentlig parkeringsgebyr § 7','Bilførere',
  '','','','nasjonalt_lik','',['k:parkeringsgebyr-klage'],[],['Parking enforcement'],'Bare kommuner med kommunal parkeringshåndhevelse.')
K('havn-tiltak','Tillatelse til tiltak i sjø','Samferdsel','plikt','myndighetsutovelse',
  'Sikre ferdsel og forsvarlig bruk av farvannet.','Tillatelse.',
  'havne- og farvannsloven § 14','Tiltakshavere',
  'havne- og farvannsloven § 33 (gebyr), § 8–9 (ferdsel)','kan','',
  'lokal_forskrift_mulig','',['k:tiltak-i-sjo'],[],['Permit in accordance with the Act on Waterborne Traffic'],'Bare kystkommuner har sjøareal.')

# ---------------- Vann, avløp, renovasjon, miljø ----------------
K('va-tilknytning','Tilknytning til kommunalt vann og avløp','Vann og avløp','plikt','tjenesteyting',
  'Sikre trygt drikkevann og forsvarlig avløp.','Tilknytning og abonnement.',
  'vass- og avløpsanleggslova § 7, § 8','Eiere',
  'vass- og avløpsanleggslova § 4 (gebyr), § 7 tredje ledd, § 8 tredje ledd, § 9','kan','Abonnementsvilkår og gebyr',
  'lokal_forskrift_mulig','',['k:va-tilknytning', 't:kontrollskjema-tilbakestroymingsvern-vk4', 't:tilbakestroymingsvern', 't:vannabonnente', 't:vannavstengning'],['Vassforsyning - drikkevatn', 'Avløp - offentlege avløpsanlegg', 'Vatn og avløp - abonnementsvilkår'],['Connecting to the water and sewer network'],'')
K('va-vannmaler','Vannmåler','Vann og avløp','plikt','tjenesteyting',
  'Måle forbruk som grunnlag for gebyr.','Montert vannmåler og avlesing.',
  'vass- og avløpsanleggslova § 4','Eiere',
  'vass- og avløpsanleggslova § 4 første ledd','kan','',
  'lokal_forskrift_mulig','',['k:vannmaler'],[],[],'Kan være handling under «Tilknytning».')
K('avl-utslipp','Utslippstillatelse for mindre avløpsanlegg','Vann og avløp','plikt','myndighetsutovelse',
  'Hindre forurensning fra avløp i spredt bebyggelse.','Utslippstillatelse.',
  'forurensningsloven § 11; forurensningsforskriften kap. 12; forskrift om kommunens myndighet etter forurensningsloven','Eiere i spredt bebyggelse',
  'forskrift om kommunens myndighet etter forurensningsloven § 6–§ 7 (gebyr og lokal forskrift)','kan','',
  'lokal_forskrift_mulig','',['k:utslippstillatelse-avlop'],['Utsleppsløyve'],['Deviating from the treatment requirements for household wastewater'],'Forurensningsforskriften ligger i korpuset bare som metadata.')
K('avl-oljeholdig','Utslipp av oljeholdig avløpsvann og påslipp','Vann og avløp','plikt','myndighetsutovelse',
  'Hindre forurensning fra verksteder, vaskehaller m.m.','Tillatelse.',
  'forurensningsforskriften kap. 15 og § 15A-4; forskrift om kommunens myndighet § 1','Virksomheter',
  'forskrift om kommunens myndighet § 7','kan','','lokal_forskrift_mulig','',['k:utslipp-oljeholdig','t:eksisterande-fettutskiljara-nye'],[],[],'')
K('avl-slam','Tømming av slamavskillere (slamtømming)','Vann og avløp','plikt','tjenesteyting',
  'Sikre jevnlig tømming av private avløpsanlegg.','Tømming og gebyr.',
  'forurensningsloven § 26, § 34','Eiere med slamavskiller',
  'forurensningsloven § 26 fjerde ledd jf. § 30 andre og tredje ledd','kan','Tømmefrekvens og gebyr',
  'lokal_forskrift_mulig','',['k:slamtomming'],[],[],'')
K('renovasjon','Innsamling av husholdningsavfall (renovasjon)','Vann og avløp','plikt','tjenesteyting',
  'Sikre hygienisk innsamling av husholdningsavfall.','Avfallsabonnement og tømming.',
  'forurensningsloven § 30, § 34','Husholdninger',
  'forurensningsloven § 30 andre og tredje ledd','kan','Sortering, beholdere og gebyr',
  'lokal_forskrift_mulig','',['k:renovasjon'],['Renovasjon','Heimekompostering av matavfall'],['Waste transport'],'Ofte interkommunalt selskap.')
K('avfall-farlig','Mottak av farlig avfall fra husholdninger','Vann og avløp','plikt','tjenesteyting',
  'Sikre forsvarlig håndtering av farlig avfall.','Mottak.',
  'forurensningsloven § 29; avfallsforskriften kap. 11','Husholdninger',
  '','','','nasjonalt_lik','',[],['Farleg avfall'],['Collection and reception of waste'],'')
K('gebyrer','Kommunale gebyrer for vann, avløp, renovasjon og feiing (fritak, endring, klage)','Vann og avløp','plikt','myndighetsutovelse',
  'Kreve inn selvkostgebyrer.','Gebyrvedtak og behandling av fritak og klage.',
  'vass- og avløpsanleggslova § 4; forurensningsloven § 34; brann- og eksplosjonsvernloven § 28','Eiere',
  'vass- og avløpsanleggslova § 4; forurensningsloven § 30; brann- og eksplosjonsvernloven § 28 andre ledd','kan','Satser og fritaksregler',
  'lokal_forskrift_mulig','',['k:kommunale-avgifter'],['Betaling av kommunale avgifter'],['Invoicing of household water and wastewater'],'Grensetilfelle: gebyr er vilkår i andre mastere, men klyngen er stor (101 kommuner).')
K('oljetank','Nedgravde oljetanker: registrering og sanering','Miljø','kompetanse','myndighetsutovelse',
  'Hindre forurensning fra gamle oljetanker.','Registrering eller godkjent sanering.',
  'forurensningsforskriften kap. 1; forskrift om kommunens myndighet § 4, § 7','Eiere',
  'forskrift om kommunens myndighet § 4 første ledd bokstav a og § 7','kan','',
  'lokal_forskrift_mulig','',['k:oljetank'],[],[],'Bare kommuner med lokal forskrift har registreringsplikt.')
K('forurenset-grunn','Tiltaksplan for forurenset grunn','Miljø','plikt','myndighetsutovelse',
  'Hindre spredning av forurensning ved graving.','Godkjent tiltaksplan.',
  'forurensningsforskriften kap. 2','Tiltakshavere',
  '','','','nasjonalt_lik','',['k:forurenset-grunn'],['Forureina grunn - bygging og graving'],[],'')
K('gjodsel','Husdyrgjødsel: spredeareal og unntak','Landbruk','plikt','myndighetsutovelse',
  'Hindre forurensning fra gjødsel.','Vedtak om unntak.',
  'forskrift om lagring og bruk av gjødsel § 17','Gårdbrukere',
  '','','','nasjonalt_lik','',['k:husdyrgjodsel'],['Bruk av gjødsel i jordbruket'],['Notification of a manure heap'],'')

# ---------------- Miljørettet helsevern og smittevern ----------------
K('mhv-skole-bhg','Godkjenning av skoler og barnehager (helse og miljø)','Miljørettet helsevern','plikt','myndighetsutovelse',
  'Sikre helsemessig forsvarlige skoler og barnehager.','Godkjenning.',
  'forskrift om helse og miljø i barnehager, skoler og SFO § 15','Skoleeiere og barnehageeiere',
  '','','','nasjonalt_lik','',['k:skole-barnehage-godkjenning-miljo'],['Helse og miljø i barnehagen, skulen og SFO'],[],'')
K('mhv-frisor','Melding om frisør-, hudpleie- og tatoveringsvirksomhet','Miljørettet helsevern','plikt','melding',
  'Forebygge smitte ved hudbehandling.','Mottatt melding eller godkjenning.',
  'forskrift om hygienekrav for frisørvirksomhet m.v. § 5','Virksomheter',
  '','','','nasjonalt_lik','',['k:frisor-tatovering'],['Frisør-, hudpleie-, tatoverings- og hòltakingsverksemd - godkjenning/melding'],[],'')
K('mhv-badeanlegg','Melding om badeanlegg, basseng og badstu','Miljørettet helsevern','plikt','melding',
  'Sikre hygieniske badeanlegg.','Mottatt melding og tilsyn.',
  'forskrift for badeanlegg, bassengbad og badstu § 6','Eiere av badeanlegg',
  'forskrift for badeanlegg § 20 andre ledd (usikker)','kan','',
  'lokal_forskrift_mulig','',['k:badeanlegg'],['Badeanlegg, bassengbad og badstu o.a. - meldeplikt'],[],'')
K('mhv-meldeplikt','Melding om virksomhet som kan påvirke helsen','Miljørettet helsevern','plikt','melding',
  'Forebygge helseskader fra virksomheter.','Mottatt melding og eventuell godkjenning.',
  'forskrift om miljørettet helsevern § 14; folkehelseloven § 10','Virksomheter (asylmottak, camping, forsamlingslokaler m.m.)',
  '','','','nasjonalt_lik','',['k:meldepliktig-virksomhet-mhv'],['Meldeplikt for verksemder som kan påverke helsa'],['Notification in accordance with the Public Health Act'],'')
K('mhv-kjoletarn','Melding om kjøletårn og luftskrubbere','Miljørettet helsevern','plikt','melding',
  'Forebygge legionellasmitte.','Registrering og tilsyn.',
  'forskrift om miljørettet helsevern § 11c','Eiere av kjøletårn',
  '','','','nasjonalt_lik','',['k:kjoletarn'],['Legionellasmitte - førebyggjande tiltak'],[],'')
K('mhv-stoy','Overskridelse av støygrenser ved anleggsvirksomhet','Miljørettet helsevern','plikt','myndighetsutovelse',
  'Begrense støyplager.','Vedtak om tillatelse.',
  'forskrift om miljørettet helsevern § 9','Entreprenører',
  '','','','nasjonalt_lik','',['k:stoy-anlegg'],[],['Notification of noise and vibration'],'')
K('mhv-klage','Klage på helseskadelige miljøforhold','Miljørettet helsevern','plikt','tilsyn',
  'Følge opp forhold som kan skade helsen.','Undersøkelse og eventuelt retting.',
  'folkehelseloven § 14; forurensningsloven § 37 (usikker)','Alle innbyggere',
  '','','','nasjonalt_lik','',['k:klage-forhold','k:skadedyr'],['Miljøplager eller -risiko (melding om)'],['Notification of suspected health hazard'],'')

# ---------------- Brann ----------------
K('brann-feiing','Feiing og tilsyn med fyringsanlegg','Brann og redning','plikt','tjenesteyting',
  'Forebygge brann i fyringsanlegg.','Feiing, tilsyn og registrering av ildsted.',
  'forskrift om brannforebygging § 17, § 6; brann- og eksplosjonsvernloven § 28','Eiere av byggverk med fyringsanlegg',
  'brann- og eksplosjonsvernloven § 28 andre ledd (gebyr)','kan','Gebyr og hyppighet',
  'lokal_forskrift_mulig','',['k:feiing-fyringsanlegg'],['Feiing og tilsyn med fyringsanlegg'],['Fire inspections'],'')
K('brann-bal','Bålbrenning og brenning utendørs','Brann og redning','kompetanse','melding',
  'Forebygge brann i naturen.','Melding eller tillatelse.',
  'forskrift om brannforebygging § 3 tredje ledd','Innbyggere',
  'brann- og eksplosjonsvernloven § 7 tredje ledd (meldeplikt)','kan','Lokale forbud og meldeplikt',
  'lokal_forskrift_mulig','',['k:bal-brenning'],['Opptenning av eld utandørs'],['Notification of using fire and prescribed burning'],'')
K('brann-fyrverkeri-handel','Tillatelse til handel med og oppbevaring av fyrverkeri','Brann og redning','plikt','myndighetsutovelse',
  'Sikre trygg handel med fyrverkeri.','Tillatelse.',
  'forskrift om fyrverkeri og pyrotekniske varer § 9-2','Forhandlere',
  'brann- og eksplosjonsvernloven § 43 første ledd bokstav e (lokale forskrifter om bruk)','kan','',
  'lokal_forskrift_mulig','',['k:fyrverkeri-handel'],['Fyrverkeri - handel og oppbevaring'],['Notification of the storage of fireworks in connection with a sale'],'')
K('brann-fyrverkeri-avfyring','Melding om avfyring av fyrverkeri','Brann og redning','plikt','melding',
  'Forebygge brann og skade.','Mottatt melding.',
  'forskrift om fyrverkeri § 2-10','Arrangører',
  'brann- og eksplosjonsvernloven § 43 første ledd bokstav e','kan','',
  'lokal_forskrift_mulig','',['k:fyrverkeri-avfyring'],[],['Notification about fireworks'],'')
K('brann-arrangement','Melding om store arrangement og overnatting i lokaler','Brann og redning','plikt','melding',
  'Sikre brannsikkerhet ved arrangement og overnatting.','Mottatt melding og eventuelle krav.',
  'brann- og eksplosjonsvernloven § 7','Arrangører',
  'brann- og eksplosjonsvernloven § 7 tredje ledd','kan','',
  'lokal_forskrift_mulig','',['k:overnatting-brann','k:store-arrangement-brann'],[],['An emergency plan for a public event','A notification about organising temporary accommodation'],'')

# ---------------- Landbruk, skog og vilt ----------------
K('lb-driveplikt','Fritak fra driveplikt','Landbruk','plikt','myndighetsutovelse',
  'Sikre at jordbruksareal holdes i drift.','Vedtak om fritak.',
  'jordlova § 8a','Eiere av jordbruksareal',
  '','','','nasjonalt_lik','',['k:driveplikt-fritak'],['Driveplikt på landbrukseigedom - søknad om fritak'],[],'')
K('lb-deling','Deling av landbrukseiendom','Landbruk','plikt','myndighetsutovelse',
  'Hindre oppstykking av landbruksressurser.','Samtykke til deling.',
  'jordlova § 12','Eiere av landbrukseiendom',
  '','','','nasjonalt_lik','',['k:deling-landbruk'],['Landbrukseigedom - deling'],[],'')
K('lb-omdisponering','Omdisponering av dyrka jord','Landbruk','plikt','myndighetsutovelse',
  'Verne dyrka jord.','Samtykke til omdisponering.',
  'jordlova § 9','Eiere',
  '','','','nasjonalt_lik','',['k:omdisponering-jord'],[],[],'')
K('lb-konsesjon','Konsesjon og boplikt','Landbruk','plikt','myndighetsutovelse',
  'Regulere erverv av fast eiendom.','Konsesjon eller fritak fra boplikt.',
  'konsesjonsloven § 2, § 12; forskrift om konsesjonsfrihet','Erververe av eiendom',
  'konsesjonsloven § 7 (nedsatt konsesjonsgrense: statlig forskrift etter anmodning fra kommunen)','kan','Nedsatt konsesjonsgrense gjelder i enkelte kommuner',
  'lokal_forskrift_mulig','',['k:boplikt-konsesjon'],[],[],'Forskriften etter § 7 er statlig, men gjelder én kommune.')
K('lb-nydyrking','Godkjenning av nydyrking','Landbruk','plikt','myndighetsutovelse',
  'Sikre at nydyrking skjer forsvarlig.','Godkjenning.',
  'forskrift om nydyrking § 4','Gårdbrukere',
  '','','','nasjonalt_lik','',['k:nydyrking'],['Nydyrking av areal til jordbruksformål'],[],'')
K('lb-landbruksveg','Bygging av landbruksveg','Landbruk','plikt','myndighetsutovelse',
  'Sikre at landbruksveier planlegges forsvarlig.','Tillatelse.',
  'forskrift om planlegging og godkjenning av landbruksveier § 2-1; skogbrukslova § 7','Gårdbrukere og skogeiere',
  '','','','nasjonalt_lik','',['k:landbruksveg'],['Landbruksveg - bygging'],[],'')
K('lb-vernskog','Melding om hogst i vernskog','Landbruk','plikt','melding',
  'Verne skog som beskytter annen skog eller bebyggelse.','Godkjent hogst.',
  'skogbrukslova § 11; forskrift om miljøtiltak i skogbruket','Skogeiere',
  '','','','nasjonalt_lik','',['k:vernskog-hogst'],[],[],'Juristen satte art «tilskudd»; trolig feil.')
K('lb-smil','Tilskudd til spesielle miljøtiltak i jordbruket (SMIL)','Landbruk','plikt','tjenesteyting',
  'Fremme natur- og kulturminneverdier og redusere forurensning i jordbruket.','Tilskudd.',
  'forskrift om spesielle miljøtiltak i jordbruket § 8','Gårdbrukere',
  '','','Kommunal tiltaksstrategi styrer prioriteringene','lokalt_skjonn','',['k:landbruk-tilskudd'],['Spesielle miljøtiltak i jordbruket (SMIL)'],[],'Statlige midler; kommunen er vedtaksmyndighet.')
K('lb-drenering','Tilskudd til drenering','Landbruk','plikt','tjenesteyting',
  'Øke avlingene og redusere avrenning.','Tilskudd.',
  'forskrift om tilskudd til drenering av jordbruksjord § 12','Gårdbrukere',
  '','','','nasjonalt_lik','',['k:landbruk-tilskudd'],['Tilskot til drenering - søknad'],[],'')
K('lb-nmsk','Tilskudd til nærings- og miljøtiltak i skogbruket (NMSK)','Landbruk','plikt','tjenesteyting',
  'Fremme skogbruk og miljøverdier.','Tilskudd.',
  'forskrift om tilskudd til nærings- og miljøtiltak i skogbruket','Skogeiere',
  '','','Kommunal tiltaksstrategi','lokalt_skjonn','',['k:landbruk-tilskudd'],['Nærings- og miljøtiltak i skogbruket - tilskott','Skogplanting - tilskott','Gjødsling av skog - tilskott'],[],'')
K('lb-skogfond','Skogfond','Landbruk','plikt','tjenesteyting',
  'Sikre midler til foryngelse og stell av skog.','Utbetaling fra skogfond.',
  'forskrift om skogfond o.a.','Skogeiere',
  '','','','nasjonalt_lik','',[],['Skogfond'],[],'')
K('lb-produksjonstilskudd','Produksjonstilskudd og avløsertilskudd','Landbruk','plikt','tjenesteyting',
  'Opprettholde aktivt jordbruk.','Tilskudd.',
  'forskrift om produksjonstilskudd og avløsertilskudd i jordbruket','Gårdbrukere',
  '','','','nasjonalt_lik','',[],['Produksjonstilskot i jordbruket'],[],'Søknaden går i statlig løsning; kommunen behandler.')
K('lb-avlosning','Tilskudd til avløsning ved sykdom og fødsel','Landbruk','plikt','tjenesteyting',
  'Sikre drift når gårdbrukeren er syk.','Tilskudd.',
  'forskrift om tilskot til avløysing ved sjukdom og fødsel','Gårdbrukere',
  '','','','nasjonalt_lik','',[],['Avløysarordningane i jordbruket'],['Farmers’ holiday and stand-in services'],'')
K('vilt-fellingstillatelse','Fellingstillatelse for hjortevilt','Vilt','plikt','myndighetsutovelse',
  'Forvalte bestandene av elg, hjort og rådyr.','Fellingstillatelse og kvote.',
  'viltressursloven § 42; forskrift om forvaltning av hjortevilt','Vald og jaktrettshavere',
  'viltressursloven § 42 første ledd (forskrift som åpner for jakt), § 9 fjerde ledd (fellingsavgift)','kan','Minsteareal og bestandsmål',
  'lokal_forskrift_mulig','',[],['Jakt og fangst'],[],'')
K('vilt-vald','Godkjenning av vald','Vilt','plikt','myndighetsutovelse',
  'Organisere hjorteviltjakten.','Godkjent vald.',
  'forskrift om forvaltning av hjortevilt § 10, § 11','Grunneiere',
  'viltressursloven § 42 første ledd','kan','',
  'lokal_forskrift_mulig','',['t:godkjenning-natur-vald','t:godkjenning-vald'],['Vald - godkjenning'],[],'')
K('vilt-skadefelling','Skadefelling av vilt','Vilt','plikt','myndighetsutovelse',
  'Avverge skade fra vilt.','Tillatelse til skadefelling.',
  'viltforskriften § 3-5 (usikker etter viltressursloven 2025)','Grunneiere',
  '','','','nasjonalt_lik','',['k:vilt-felling','t:nodforing-radyr'],[],[],'Viltloven er erstattet av viltressursloven (2025); hjemmelen må sjekkes.')
K('motorferdsel','Dispensasjon for motorferdsel i utmark','Natur og friluftsliv','plikt','myndighetsutovelse',
  'Begrense motorferdsel i utmark.','Dispensasjon.',
  'motorferdselloven 2026 (usikker paragraf); forskrift for bruk av motorkjøretøyer i utmark § 5, § 6','Innbyggere og næringsdrivende',
  'motorferdselloven 2026 § 8, § 26–27 (løyper), § 43 (gebyr og løypeavgift)','kan','Snøscooterløyper, gebyr og lokale begrensninger',
  'lokal_forskrift_mulig','',['k:motorferdsel'],['Motorferdsel i utmark og vassdrag'],['Permit in accordance with the Act on Cross-country Traffic'],'Korpuset har både 1977-loven og den nye loven fra 2026; ikrafttredelse må sjekkes.')

# ---------------- Kultur, kirke, gravferd ----------------
K('bibliotek','Folkebibliotek','Kultur','plikt','tjenesteyting',
  'Gi alle gratis tilgang til kunnskap og kultur.','Lån av bøker og medier, møteplass.',
  'folkebibliotekloven § 1, § 4','Alle innbyggere',
  '','','Reglement fastsettes av kommunen (§ 4 tredje ledd)','lokalt_skjonn','',['k:bibliotek','t:bokkasse'],[],['Library services'],'Mangler i KF-lista hos Stord.')
K('gravlegging','Gravlegging og fri grav','Gravferd','plikt','tjenesteyting',
  'Sikre alle avdøde en verdig grav.','Grav uten avgift i bostedskommunen.',
  'gravplassloven § 6, § 7','Etterlatte',
  'gravplassloven § 21 (vedtekter godkjent av statsforvalteren)','kan','Vedtekter og avgifter for ikke-bosatte',
  'lokal_forskrift_mulig','',['k:gravplass'],['Gravplass'],[],'Gravplassmyndighet er kirkelig fellesråd, med mindre kommunen har tatt over (gravplassloven § 23).')
K('gravfeste','Feste av grav og gravminne','Gravferd','plikt','tjenesteyting',
  'Gi etterlatte rett til å disponere graven.','Festebrev og tillatelse til gravminne.',
  'gravplassloven § 14, § 21; gravplassforskriften','Etterlatte',
  'gravplassloven § 21','kan','Festeavgift og vedtekter',
  'lokal_forskrift_mulig','',['k:gravplass','t:gravstell'],[],[],'Samme forbehold om gravplassmyndighet.')
K('gravferd-kommune','Gravferd når ingen andre sørger for den','Gravferd','plikt','tjenesteyting',
  'Sikre gravferd for alle.','Gravferd besørget av kommunen.',
  'gravplassloven § 9 femte ledd','Avdøde uten etterlatte som besørger',
  '','','','nasjonalt_lik','',[],['Gravferd'],[],'')
K('vigsel','Borgerlig vigsel','Sivile rettigheter','plikt','tjenesteyting',
  'Gi alle et tilgjengelig vigselstilbud.','Vigsel.',
  'ekteskapsloven § 12 første ledd bokstav b; forskrift om kommunale vigsler § 1–§ 3','Brudepar',
  '','','Tider, steder og betaling for ikke-bosatte (forskriften § 2–§ 4: «egne bestemmelser»)','lokalt_skjonn','',['k:vigsel','k:vigsel-provingsattest'],['Borgarleg vigsel'],[],'Prøvingsattest utstedes av Skatteetaten (handling).')

# ---------------- Demokrati og valg ----------------
K('valg','Stemmegivning ved valg (forhåndsstemmer, manntall)','Demokrati','plikt','tjenesteyting',
  'Sikre at alle stemmeberettigede kan stemme.','Stemmegivning og retting av manntall.',
  'valgloven § 2-6, § 2-8 og kap. om stemmegivning','Velgere',
  '','','','nasjonalt_lik','',['k:valg-manntall'],['Val til kommunestyret og fylkestinget'],[],'')
K('innbyggerforslag','Innbyggerforslag','Demokrati','plikt','tjenesteyting',
  'La innbyggerne sette saker på dagsordenen.','Behandling i kommunestyret.',
  'kommuneloven § 12-1','Innbyggere',
  '','','','nasjonalt_lik','',['k:sporsmal-politikere'],['Innbyggjarforslag'],['Initiatives to municipal authorities'],'Klyngen blander spørretime (frivillig) og innbyggerforslag.')

# ---------------- Eiendomsskatt (kompetanse) ----------------
K('eskatt-klage','Klage på eiendomsskatt og omtaksering','Eiendomsskatt','kompetanse','myndighetsutovelse',
  'Sikre riktig takst og utskriving.','Ny behandling av takst eller skatt.',
  'eigedomsskattelova § 19, § 20','Eiere i kommuner med eiendomsskatt',
  'eigedomsskattelova § 10 (skattevedtekter; usikkert om dette er forskrift)','kan','Sats, bunnfradrag og fritak vedtas lokalt',
  'lokal_forskrift_mulig','',['k:eiendomsskatt-klage'],['Eigedomsskatt - klage (overtakst) ved pålagd eigedomsskatt','Eigedomsskatt - krav om omtaksering av eigedom'],[],'Bare kommuner som har innført eiendomsskatt.')
K('eskatt-ettergivelse','Nedsettelse eller ettergivelse av eiendomsskatt','Eiendomsskatt','kompetanse','myndighetsutovelse',
  'Unngå særlig urimelig skatt.','Vedtak om nedsettelse eller ettergivelse.',
  'eigedomsskattelova § 28','Eiere',
  '','','','lokalt_skjonn','',['k:eiendomsskatt-ettergivelse'],['Eigedomsskatt - nedsetjing og ettergjeving','Eigedomsskatt - betalingsutsetjing av skuldig eigedomsskatt'],[],'')
K('eskatt-fritak','Fritak for eiendomsskatt','Eiendomsskatt','kompetanse','myndighetsutovelse',
  'Frita eiendommer kommunestyret har valgt å frita.','Vedtak om fritak.',
  'eigedomsskattelova § 7','Eiere (stiftelser, nye boliger, historiske bygg m.m.)',
  'eigedomsskattelova § 10','kan','Hvilke fritak som gjelder, vedtas lokalt',
  'lokal_forskrift_mulig','',['k:eiendomsskatt-fritak'],[],[],'')

# ---------------- Felles forvaltningsrett (aktørplikter) ----------------
K('fv-klage','Klage på enkeltvedtak','Felles forvaltningsrett','aktorplikt','myndighetsutovelse',
  'Sikre at vedtak kan overprøves.','Ny behandling, eventuelt oversendelse til klageinstans.',
  'forvaltningsloven § 28, § 32','Parter',
  '','','','nasjonalt_lik','',['k:klage-enkeltvedtak','k:helse-omsorg-klage'],['Klage på helse- og omsorgstenester'],[],'Ikke egen master: handling under hver tjeneste.')
K('fv-innsyn','Innsyn i saksdokumenter','Felles forvaltningsrett','aktorplikt','tjenesteyting',
  'Sikre åpenhet i forvaltningen.','Innsyn eller avslag.',
  'offentleglova § 3, § 29','Alle',
  '','','','nasjonalt_lik','',['k:innsyn-offentleglova'],[],[],'Gjelder alle offentlige organer, ikke særskilt kommunene.')
K('fv-personvern','Rettigheter etter personvernregelverket','Felles forvaltningsrett','aktorplikt','tjenesteyting',
  'Ivareta den registrertes rettigheter.','Innsyn, retting eller sletting.',
  'personopplysningsloven § 1 (GDPR art. 15–21)','Alle registrerte',
  '','','','nasjonalt_lik','',['k:personopplysninger-rettigheter'],['Personvern – dine rettar', 'Personvernombod'],[],'Gjelder alle behandlingsansvarlige.')

# ---------------- Interne plikter (ikke tjenester) ----------------
for (iid, navn, hj, kl) in [
    ('int-planstrategi','Kommunal planstrategi','pbl § 10-1',[]),
    ('int-kommuneplan','Kommuneplan (samfunnsdel og arealdel)','pbl § 11-1',[]),
    ('int-okonomiplan','Økonomiplan og årsbudsjett','kommuneloven § 14-2, § 14-4',[]),
    ('int-internkontroll','Internkontroll','kommuneloven § 25-1',[]),
    ('int-kontrollutvalg','Kontrollutvalg og revisjon','kommuneloven § 23-1, § 24-1',[]),
    ('int-ros','Helhetlig ROS-analyse og beredskapsplan','sivilbeskyttelsesloven § 14, § 15; forskrift om kommunal beredskapsplikt',[]),
    ('int-folkehelseoversikt','Oversikt over folkehelsen','folkehelseloven § 5',[]),
    ('int-alkoholplan','Alkoholpolitisk handlingsplan','alkoholloven § 1-7d',[]),
    ('int-smittevernplan','Smittevernplan og helseberedskapsplan','smittevernloven § 7-1; helseberedskapsloven § 2-2',[]),
    ('int-brannvesen','Brann- og redningsvesen (organisering, brannobjekter)','brann- og eksplosjonsvernloven § 9, § 13',['t:brannobjekte-grunnlagsdata-saerskilte']),
    ('int-akutt-forurensning','Beredskap mot akutt forurensning','forurensningsloven § 43; forskrift om kommunal beredskap mot akutt forurensning',[]),
    ('int-meddommere','Valg av meddommere, lagrettemedlemmer og forliksråd','domstolloven § 66',['k:meddommer']),
    ('int-folkevalgte','Folkevalgtes rettigheter (fritak, godtgjøring, forfall)','kommuneloven § 7-9, § 8-1, § 8-3',['k:fritak-politiske-verv','k:folkevalgte-opplysninger','t:forfall-moter-politiske','t:forfall-mote-politisk','t:motegodtgjering-politisk','t:arbeidsfortjeneste-tapt']),
    ('int-medvirkningsorgan','Eldreråd, ungdomsråd og råd for personer med funksjonsnedsettelse','kommuneloven § 5-12',[]),
    ('int-skolerute','Skolerute, skoleregler og hovedmål (lokale forskrifter)','opplæringslova § 10-7, § 14-1, § 15-2',[]),
    ('int-politivedtekt','Politivedtekt','politiloven § 14',[]),
    ('int-hund','Lokale forskrifter om hundehold (båndtvang m.m.)','hundeloven § 6, § 11, § 12',['k:hund']),
    ('int-kirke','Finansiering av Den norske kirke og andre trossamfunn','trossamfunnsloven (kommunal finansiering, usikker paragraf)',[]),
    ('int-varsling','Varsling av kritikkverdige forhold (arbeidsgiver)','arbeidsmiljøloven kap. 2 A',['k:varsling-kritikkverdige']),
    ('int-arbeidsgiver','Interne skjema og arbeidsgiverskjema','arbeidsmiljøloven m.fl.',['k:arbeidsgiver-internt','k:bli-stottekontakt-avlaster']),
]:
    K(iid, navn, 'Intern', 'intern', 'styring', '', '', hj, 'Kommunen selv', '', '', '', 'nasjonalt_lik', '', kl, [], [], 'Intern plikt: ikke en tjeneste til innbyggere eller virksomheter.')

K('brann-bekymring','Melding om brannfarlige forhold','Brann og redning','plikt','tilsyn',
  'Følge opp forhold som kan gi fare for brann.','Undersøkelse, tilsyn og eventuelt pålegg.',
  'brann- og eksplosjonsvernloven § 13, § 32','Alle innbyggere',
  'brann- og eksplosjonsvernloven § 13 fjerde ledd (tilsyn med andre byggverk)','kan','',
  'lokal_forskrift_mulig','',['k:brannfarlige-forhold-bekymring'],['Brannvern og tilsyn'],['Notifying the rescue authority about a risk of a fire or accident'],'')
# KF-navn på interne plikter (for dekningsmåling; teller ikke som tjenester)
INTERN_KF = {'int-skolerute': ['Skulereglar og reglar for bortvising','Skulerute','Opplæring i bokmål og nynorsk'],
             'int-kirke': ['Tilskot til Den norske kyrkje'], 'int-meddommere': ['Forliksråd']}

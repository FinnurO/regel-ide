# Kandidater: statsforvalterens mastertjenester (forarbeid 2026-12-24/25). Bare data. Felt som kand_fk.py,
# pluss sentralisert (embete som har oppgaven for hele eller deler av landet) og malgruppe.
EL='lov/1991/07/04/47'; VGML='lov/2010/03/26/9'; PBRL='lov/1999/07/02/63'; FORURL='lov/1981/03/13/6'
K=[]
def k(**d):
    d.setdefault('sentralisert', None); d.setdefault('malgruppe', 'innbygger'); K.append(d)

# --- Familie, navn, gravferd, tro ---
k(id='sf:separasjon', navn='Separasjon', omrade='Familie', art='plikt', rolle='myndighetsutovelse',
  formal='Gi ektefeller som ikkje vil halde fram samlivet, rett til separasjon.', resultat='Separasjonsbevilling.',
  hjemmel='ekteskapsloven § 20, § 26 (mekling), § 27 første ledd', kontroll=[(EL,'20'),(EL,'27')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'separasjon|separation|skilsmisse', merknad='Skjemaet er felles for separasjon og skilsmisse (delt klynge).')
k(id='sf:skilsmisse', navn='Skilsmisse', omrade='Familie', art='plikt', rolle='myndighetsutovelse',
  formal='Oppløyse ekteskapet etter separasjon eller samlivsbrot.', resultat='Skilsmissebevilling.',
  hjemmel='ekteskapsloven § 21, § 22, § 27', kontroll=[(EL,'21'),(EL,'22'),(EL,'27')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'(?!)', merknad='Eigen master: kan oppstå utan separasjon (§ 22). Same skjema som separasjon (delt klynge, talt under sf:separasjon).')
k(id='sf:utl-skilsmisse', navn='Godkjenning av utanlandsk skilsmisse eller separasjon', omrade='Familie', art='plikt', rolle='myndighetsutovelse',
  formal='Avgjere om ei utanlandsk skilsmisse eller separasjon gjeld i Noreg.', resultat='Vedtak om anerkjenning.',
  hjemmel='lov om anerkjennelse av utenlandske skilsmisser og separasjoner § 4', kontroll=[('lov/1978/06/02/38','4')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'foreign divorce|utenlandsk skilsmisse')
k(id='sf:anerkjenne-ekteskap', navn='Anerkjenning av ekteskap inngått i utlandet', omrade='Familie', art='plikt', rolle='myndighetsutovelse',
  formal='Avgjere om ekteskap inngått i utlandet av partar med tilknyting til Noreg skal anerkjennast.', resultat='Vedtak om anerkjenning.',
  hjemmel='ekteskapsloven § 18 b; forskrift 20.12.2024 nr. 3300 § 2', kontroll=[(EL,'18 b'),('forskrift/2024/12/20/3300','2')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'anerkjennelse av ekteskap', sentralisert='Statsforvaltaren i Østfold, Buskerud, Oslo og Akershus (departementet peikar ut embete, § 18 b)',
  merknad='Rapporten frå skjemakoplinga peikar på § 18 a; korpuset viser at heimelen for statsforvaltaren er § 18 b.')
k(id='sf:ekteskap-samtykke', navn='Løyve og samtykke til å inngå ekteskap (verjemål, nære slektningar, tidlegare ekteskap, forlovarar)', omrade='Familie', art='plikt', rolle='myndighetsutovelse',
  formal='Opne for ekteskap der lova krev særskilt løyve.', resultat='Løyve/samtykke eller avslag.',
  hjemmel='ekteskapsloven § 2, § 3, § 4, § 7', kontroll=[(EL,'2'),(EL,'3'),(EL,'4'),(EL,'7')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'fritak for å dokumentere skifte', merknad='Fire små vedtakstypar slått saman (same formål). Skjemaet om fritak frå skiftedokumentasjon er lagt hit, men § 8 nemner ikkje statsforvaltaren (hjemmel_usikker for det skjemaet). Klage på nekta prøvingsattest (§ 10) er òg statsforvaltaren si.')
k(id='sf:klage-navnesak', navn='Klage i navnesaker', omrade='Familie', art='plikt', rolle='klageinstans',
  formal='Overprøve vedtak om å godta eller nekte ei navnemelding.', resultat='Klagevedtak.',
  hjemmel='navneloven § 11 første ledd', kontroll=[('lov/2002/06/07/19','11')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)',
  merknad='Ingen skjema i kjelda; Skatteetaten er førsteinstans. Hovudinstruksen (2024) merkjer oppgåva for alle embete.')
k(id='sf:fritt-rettsrad', navn='Fritt rettsråd', omrade='Rettshjelp', art='plikt', rolle='myndighetsutovelse',
  formal='Gi økonomisk hjelp til advokatbistand utanfor rettssak.', resultat='Bevilling til fritt rettsråd.',
  hjemmel='rettshjelpsloven § 11, § 13; rettshjelpsforskriften § 13', kontroll=[('lov/1980/06/13/35','11'),('lov/1980/06/13/35','13'),('forskrift/2025/09/26/1961','13')], niva='nasjonalt_lik', lf=None, pris='eigendel etter forskrift (nasjonal)', mk='forskrift_tillagt',
  rx=r'rettshjelp|legal aid', merknad='Skjemaet er felles for fritt rettsråd og fri sakførsel (delt klynge).')
k(id='sf:fri-sakforsel', navn='Fri sakførsel (når statsforvaltaren avgjer)', omrade='Rettshjelp', art='plikt', rolle='myndighetsutovelse',
  formal='Gi økonomisk hjelp til advokat i rettssak.', resultat='Bevilling til fri sakførsel.',
  hjemmel='rettshjelpsloven § 16, § 19; rettshjelpsforskriften § 17', kontroll=[('lov/1980/06/13/35','16'),('lov/1980/06/13/35','19'),('forskrift/2025/09/26/1961','17')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'(?!)')
k(id='sf:askespredning', navn='Løyve til spreiing av oske', omrade='Gravferd', art='plikt', rolle='myndighetsutovelse',
  formal='Gi høve til å spreie oska etter avdøde sitt ønske.', resultat='Løyve med vilkår.', hjemmel='gravplassloven § 20 andre ledd', kontroll=[('lov/1996/06/07/32','20')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'askespred|oskespreiing')
k(id='sf:privat-gravsted', navn='Løyve til privat gravstad for urne', omrade='Gravferd', art='plikt', rolle='myndighetsutovelse',
  formal='Gi høve til gravlegging utanfor gravplass når særlege grunnar ligg føre.', resultat='Løyve med vilkår.', hjemmel='gravplassloven § 20 første ledd', kontroll=[('lov/1996/06/07/32','20')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)',
  sentralisert='Statsforvaltaren i Vestfold og Telemark (hovudinstruksen 2024)')
k(id='sf:gravplass-styring', navn='Godkjenning av gravplassvedtekter og klage etter gravplasslova', omrade='Gravferd', art='plikt', rolle='styring', malgruppe='gravplassmyndighet',
  formal='Statleg kontroll med gravplassforvaltninga.', resultat='Godkjende vedtekter, vedtak i klagesaker, digital gravferdsmelding.',
  hjemmel='gravplassloven § 21, § 23 andre ledd', kontroll=[('lov/1996/06/07/32','21'),('lov/1996/06/07/32','23')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'gravferdsmelding', sentralisert='Statsforvaltaren i Vestfold og Telemark', merknad='Retta mot gravplassmyndigheita, ikkje mot innbyggjarar; teljast for seg.')
k(id='sf:trossamfunn', navn='Registrering av og tilskot til tros- og livssynssamfunn', omrade='Tro og livssyn', art='plikt', rolle='myndighetsutovelse', malgruppe='organisasjon',
  formal='Registrere samfunn og utbetale statstilskot per medlem.', resultat='Vedtak om registrering og tilskot.',
  hjemmel='trossamfunnsloven § 4; trossamfunnsforskriften §§ 3–11', kontroll=[('lov/2020/04/24/31','4'),('forskrift/2020/12/18/2825','3'),('forskrift/2020/12/18/2825','7')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'trus- og livssyn|tros- og livs', sentralisert='Statsforvaltaren i Agder og i Østfold, Buskerud, Oslo og Akershus (deler landet)',
  merknad='Registrering og tilskot har eigne heimlar og kunne vore to masterar; slått saman fordi same søknadsløysing og same samfunn.')
k(id='sf:partistotte', navn='Statleg tilskot til partia sine kommune- og fylkesorganisasjonar', omrade='Demokrati', art='plikt', rolle='tilskudd', malgruppe='organisasjon',
  formal='Partistøtte til lokale partiledd.', resultat='Stemmestøtte og grunnstøtte.', hjemmel='partiloven § 13', kontroll=[('lov/2005/06/17/102','13')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'politiske partier', sentralisert='Statsforvaltaren i Vestland (partiportalen)')
k(id='sf:teieplikt', navn='Fritak frå teieplikt for vitneprov', omrade='Rettsvesen', art='plikt', rolle='myndighetsutovelse',
  formal='Opne for at tenestemenn kan vitne om forhold underlagt teieplikt.', resultat='Samtykke til fritak.',
  hjemmel='straffeprosessloven § 118 jf. delegering 26.11.2024 nr. 2873', kontroll=[('lov/1981/05/22/25','118')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'teieplikt|taushetsplikt')
k(id='sf:forliksrad', navn='Forliksråd: forsikring, stadfortredar og medlemmer', omrade='Rettsvesen', art='intern', rolle='styring', malgruppe='kommune',
  formal='Administrative oppgåver for forliksråda.', resultat='-', hjemmel='domstolloven § 57, § 60', kontroll=[('lov/1915/08/13/5','57'),('lov/1915/08/13/5','60')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'forliksråd',
  merknad='Ikkje innbyggjarteneste.')
# --- Vergemål og representantar ---
k(id='sf:vergemal-voksen', navn='Verjemål for vaksne (oppretting, endring og oppfølging)', omrade='Verjemål', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre at vaksne som ikkje kan ta vare på interessene sine, får verje.', resultat='Vedtak om verjemål og oppnemning av verje; forvaltning av midlar, samtykke til disposisjonar, godtgjering og kontroll som handlingar.',
  hjemmel='vergemålsloven § 20, § 56, § 59; § 25 (oppnemning), § 30 (godtgjering), §§ 38–40 (samtykke), § 48 (forvaltning), § 6 (tilsyn med verjer)', kontroll=[(VGML,'20'),(VGML,'56'),(VGML,'25'),(VGML,'48')], niva='nasjonalt_lik', lf=None, pris='godtgjering og vederlag etter vergemålsforskriften (nasjonal)', mk='lov_direkte',
  rx=r'verje|verge|vergemål|verjemål|økonomisk status for person med', merknad='Oppnemning, godtgjering, samtykke og forvaltning har eigne heimlar, men kan ikkje oppstå utan verjemål; handlingar.')
k(id='sf:vergemal-mindrearig', navn='Verjemål for mindreårige (ny eller mellombels verje, forvaltning av midlar)', omrade='Verjemål', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre at mindreårige utan fungerande verje får verje, og at midlane deira blir forvalta.', resultat='Oppnemning av verje; avgjerd ved usemje mellom verjer; forvaltning.',
  hjemmel='vergemålsloven § 16, § 18, § 48', kontroll=[(VGML,'16'),(VGML,'18')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'mindreårig person')
k(id='sf:fremtidsfullmakt', navn='Stadfesting av framtidsfullmakt', omrade='Verjemål', art='plikt', rolle='myndighetsutovelse',
  formal='Stadfeste at ei framtidsfullmakt har tredd i kraft.', resultat='Stadfesting og attest.', hjemmel='vergemålsloven § 84', kontroll=[(VGML,'84')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'fullmaktsgiver')
k(id='sf:representant-ema', navn='Representant for einslege mindreårige asylsøkjarar', omrade='Verjemål / utlending', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre at einslege mindreårige asylsøkjarar har ein representant.', resultat='Oppnemning av representant; godtgjering.',
  hjemmel='utlendingsloven § 98 b, § 98 f, § 98 g', kontroll=[('lov/2008/05/15/35','98 b'),('lov/2008/05/15/35','98 g')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'representant|enslige mindreårige', merknad='Opplæring av representantar er sentralisert til Statsforvaltaren i Østfold, Buskerud, Oslo og Akershus.')
# --- Helse, omsorg, sosial, barnevern ---
k(id='sf:klage-pasient-bruker', navn='Klage over brot på pasient- og brukarrettar', omrade='Helse og omsorg', art='plikt', rolle='klageinstans',
  formal='Overprøve vedtak og avgjerder om rett til helse- og omsorgstenester (også pasientreiser).', resultat='Klagevedtak.',
  hjemmel='pasient- og brukerrettighetsloven § 7-2', kontroll=[(PBRL,'7-2')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'klagesaker etter lov om pasient|pasientreise|klage på helsehjelp(?!.*tilsyn)')
k(id='sf:tilsynssak-helse', navn='Tilsynssak etter anmodning om vurdering av pliktbrot i helse- og omsorgstenesta', omrade='Helse og omsorg', art='plikt', rolle='tilsyn',
  formal='Vurdere om helsepersonell eller verksemd har brote plikter.', resultat='Tilsynsvurdering.', hjemmel='pasient- og brukerrettighetsloven § 7-4; helsetilsynsloven § 4', kontroll=[(PBRL,'7-4'),('lov/2017/12/15/107','4')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'klage på helsehjelp|forbetringsrapport', merknad='Skjemaet «Klage på helsehjelp» kan gjelde både § 7-2 og § 7-4 (delt klynge); fordelt hit.')
k(id='sf:tvang-4a', navn='Klage og overprøving: helsehjelp til pasient som motset seg', omrade='Helse og omsorg', art='plikt', rolle='klageinstans',
  formal='Rettstryggleik ved tvungen helsehjelp.', resultat='Klagevedtak eller overprøving.', hjemmel='pasient- og brukerrettighetsloven § 4A-7, § 4A-8', kontroll=[(PBRL,'4A-7'),(PBRL,'4A-8')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'pasienten motset|motsetter seg')
k(id='sf:tvang-hol9', navn='Overprøving av tvang og makt overfor personar med psykisk utviklingshemming', omrade='Helse og omsorg', art='plikt', rolle='myndighetsutovelse', malgruppe='innbygger/kommune',
  formal='Rettstryggleik ved bruk av tvang.', resultat='Godkjenning/overprøving av vedtak; dispensasjon frå utdanningskravet.', hjemmel='helse- og omsorgstjenesteloven § 9-8, § 9-9', kontroll=[('lov/2011/06/24/30','9-8'),('lov/2011/06/24/30','9-9')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'tvang|psykisk utviklingshemming', merknad='Dispensasjon frå utdanningskravet (§ 9-9) er handling under masteren.')
k(id='sf:klage-phvl', navn='Klage over vedtak etter psykisk helsevernloven (statsforvaltaren som klageinstans)', omrade='Helse og omsorg', art='plikt', rolle='klageinstans',
  formal='Rettstryggleik i tvungent psykisk helsevern.', resultat='Klagevedtak.', hjemmel='psykisk helsevernloven § 1-7, § 3-1 (klage til statsforvaltaren); § 4-4 a', kontroll=[('lov/1999/07/02/62','1-7'),('lov/1999/07/02/62','3-1')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'psykisk helsevern', merknad='Klageinstansen for vedtak etter § 4-4 a er ikkje kontrollert paragrafnøyaktig (hjemmel_usikker).')
k(id='sf:klage-sosial', navn='Klage over vedtak etter sosialtenestelova', omrade='Sosiale tenester', art='plikt', rolle='klageinstans',
  formal='Overprøve NAV-kontoret sine vedtak om sosiale tenester.', resultat='Klagevedtak.', hjemmel='sosialtjenesteloven § 47, § 48', kontroll=[('lov/2009/12/18/131','48')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'klagesaker etter sosialtjenesteloven|sosialtenesteklage')
k(id='sf:klage-barnevern', navn='Klage over vedtak frå barnevernstenesta (også barn sin klage)', omrade='Barnevern', art='plikt', rolle='klageinstans',
  formal='Overprøve barnevernstenesta sine vedtak.', resultat='Klagevedtak.', hjemmel='barnevernsloven § 12-9', kontroll=[('lov/2021/06/18/97','12-9')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'klage på barnevernet')
k(id='sf:helsekrav-petroleum', navn='Overprøving og dispensasjon frå helsekrav i petroleumsverksemda', omrade='Helse', art='plikt', rolle='myndighetsutovelse',
  formal='Avgjere om arbeidstakarar offshore oppfyller helsekrava.', resultat='Vedtak om helseerklæring/dispensasjon.', hjemmel='forskrift om helsekrav for personer i arbeid på innretninger i petroleumsvirksomheten § 17', kontroll=[('forskrift/2010/12/20/1780','17')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'petroleumslege|dykkerlege', sentralisert='Statsforvaltaren i Rogaland')
k(id='sf:forerkort-helse', navn='Dispensasjon frå helsekrav for førarkort', omrade='Helse / samferdsel', art='plikt', rolle='myndighetsutovelse',
  formal='Gi førarett når helsekrava ikkje er heilt oppfylte, men det er trafikksikkert.', resultat='Dispensasjon.', hjemmel='førerkortforskriften vedlegg 1 (helsekrav), dispensasjonsreglane', kontroll=[], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'(?!)',
  merknad='hjemmel_usikker: førerkortforskrifta kunne ikkje hentast frå korpuset i denne runden. Står i hovudinstruksen.')
# --- Opplæring og barnehage ---
k(id='sf:skolemiljo-handheving', navn='Handheving av retten til trygt og godt skolemiljø (mobbeombodet hos statsforvaltaren)', omrade='Opplæring', art='plikt', rolle='myndighetsutovelse',
  formal='Sikre eleven eit trygt skolemiljø når skolen ikkje har gjort nok.', resultat='Enkeltvedtak om tiltak, med frist og oppfølging.', hjemmel='opplæringslova § 12-6', kontroll=[('lov/2023/06/09/30','12-6')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'mobbing|skulemiljø|skolemiljø')
k(id='sf:klage-vurdering', navn='Klage på standpunktkarakter og munnleg eksamen (statsforvaltaren som klageinstans)', omrade='Opplæring', art='plikt', rolle='klageinstans',
  formal='Overprøve karakterfastsetjing.', resultat='Klagevedtak; klagenemnd for skriftleg eksamen.', hjemmel='opplæringsforskrifta §§ 10-4 til 10-8, § 16-4, § 16-5', kontroll=[('forskrift/2024/06/03/900','10-4'),('forskrift/2024/06/03/900','10-7'),('forskrift/2024/06/03/900','10-8')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'standpunktkarakter|lokal gitt eksamen|fritak fr(a|å) vurdering med karakter i fremmed')
k(id='sf:klage-opplaering', navn='Klage over enkeltvedtak etter opplæringslova', omrade='Opplæring', art='plikt', rolle='klageinstans',
  formal='Overprøve kommunen og fylkeskommunen sine enkeltvedtak om opplæring og skyss.', resultat='Klagevedtak.', hjemmel='opplæringslova § 29-1 (departementet er klageinstans; delegert til statsforvaltaren)', kontroll=[('lov/2023/06/09/30','29-1')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig',
  rx=r'opplæring til barn og unge som søker opphold', merknad='Delegeringsvedtaket er ikkje kontrollert i korpuset.')
k(id='sf:klage-barnehage', navn='Klage over vedtak etter barnehagelova (statsforvaltaren som klageinstans)', omrade='Barnehage', art='plikt', rolle='klageinstans', malgruppe='innbygger/barnehageeigar',
  formal='Overprøve kommunen sine vedtak om tilskot, godkjenning og spesialpedagogisk hjelp m.m.', resultat='Klagevedtak.', hjemmel='barnehageloven § 12', kontroll=[('lov/2005/06/17/64','12')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)')
k(id='sf:tilsyn-kommune', navn='Tilsyn med kommunar og fylkeskommunar (opplæring, barnehage, helse, sosial, barnevern, forureining m.m.)', omrade='Tilsyn', art='plikt', rolle='tilsyn', malgruppe='kommune',
  formal='Kontrollere at kommunane oppfyller lovpålagde plikter.', resultat='Tilsynsrapport, pålegg om retting.',
  hjemmel='kommuneloven kap. 30; opplæringslova § 29-2; barnehageloven § 55; sosialtjenesteloven § 9; barnevernsloven § 17-3 første ledd; forurensningsloven § 48 a; helsetilsynsloven § 4',
  kontroll=[('lov/2023/06/09/30','29-2'),('lov/2005/06/17/64','55'),('lov/2009/12/18/131','9'),('lov/2021/06/18/97','17-3'),(FORURL,'48 a')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'kvalifiseringsprogram, aktivitetsplikt', merknad='Ikkje innbyggjarteneste; éin samlemaster for tilsyn. Kan delast per lov om byggjesaka ønskjer det.')
k(id='sf:tilsyn-institusjon', navn='Tilsyn med barnevernsinstitusjonar og omsorgssenter', omrade='Barnevern', art='plikt', rolle='tilsyn', malgruppe='institusjon',
  formal='Rettstryggleik for barn i institusjon.', resultat='Tilsyn, melding om politikontakt.', hjemmel='barnevernsloven § 17-3 andre ledd; utlendingsloven § 95 tredje ledd', kontroll=[('lov/2021/06/18/97','17-3'),('lov/2008/05/15/35','95')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'barn i institusjon')
# --- Kommunal styring og plan ---
k(id='sf:lovlighetskontroll', navn='Lovlegkontroll av kommunale vedtak', omrade='Kommunal styring', art='plikt', rolle='myndighetsutovelse', malgruppe='folkevalde',
  formal='Kontrollere at vedtak i kommunestyre og fylkesting er lovlege.', resultat='Vedtak om at vedtaket er lovleg eller ugyldig.', hjemmel='kommuneloven § 27-1 (departementet; delegert)', kontroll=[('lov/2018/06/22/83','27-1')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'(?!)')
k(id='sf:kommunal-garanti', navn='Godkjenning av kommunale garantiar', omrade='Kommunal styring', art='plikt', rolle='styring', malgruppe='kommune',
  formal='Kontroll med at kommunen ikkje garanterer ulovleg.', resultat='Godkjenning.', hjemmel='kommuneloven § 14-19 (departementet; delegert)', kontroll=[('lov/2018/06/22/83','14-19')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'kommunal garanti')
k(id='sf:grensejustering', navn='Grensejustering mellom kommunar', omrade='Kommunal styring', art='plikt', rolle='myndighetsutovelse', malgruppe='innbygger/kommune',
  formal='Justere kommunegrenser etter søknad.', resultat='Vedtak om grensejustering.', hjemmel='inndelingslova § 6 jf. delegering 10.03.2017 nr. 313', kontroll=[('lov/2001/06/15/70','6')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'(?!)')
k(id='sf:klage-plan-bygg', navn='Klage over kommunale vedtak etter plan- og bygningslova og matrikkellova', omrade='Plan og bygg', art='plikt', rolle='klageinstans',
  formal='Overprøve byggjesaker, dispensasjonar, reguleringsvedtak og matrikkelføring.', resultat='Klagevedtak.', hjemmel='pbl. § 1-9 jf. fvl. § 28 andre ledd og tildeling av mynde (forskrift 01.06.2026 nr. 976); matrikkellova § 46 andre ledd', kontroll=[('lov/2008/06/27/71','1-9'),('lov/2005/06/17/101','46')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'(?!)',
  merknad='Ingen skjema i kjelda (klaga går via kommunen).')
k(id='sf:klage-landbruk', navn='Klage over kommunale vedtak i landbrukssaker (jordlova, konsesjonslova, tilskot)', omrade='Landbruk', art='plikt', rolle='klageinstans',
  formal='Overprøve kommunen sine landbruksvedtak.', resultat='Klagevedtak.', hjemmel='jordlova § 4; konsesjonsloven § 2 (siste ledd)', kontroll=[('lov/1995/05/12/23','4'),('lov/2003/11/28/98','2')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)')
k(id='sf:klage-miljo', navn='Klage over kommunale vedtak etter miljølovene (forureining, motorferdsel, vassdrag, vilt)', omrade='Miljø', art='plikt', rolle='klageinstans',
  formal='Overprøve kommunen sine miljøvedtak.', resultat='Klagevedtak.', hjemmel='forurensningsloven § 85; motorferdselloven (2026) § 48; vannressursloven § 64; viltressursloven § 7 andre ledd',
  kontroll=[(FORURL,'85'),('lov/2026/06/19/53','48'),('lov/2000/11/24/82','64'),('lov/2025/06/20/102','7')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)',
  merknad='Motorferdsellova 2026: sjå ikraftsetjingsvakta i kommunelista.')
k(id='sf:klage-alkohol', navn='Klage over kommunale vedtak etter alkohollova', omrade='Næring', art='plikt', rolle='klageinstans', malgruppe='virksomhet',
  formal='Lovlegkontroll av bevillingsvedtak.', resultat='Klagevedtak (avgrensa prøving).', hjemmel='alkoholloven § 1-16', kontroll=[('lov/1989/06/02/27','1-16')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'(?!)')
k(id='sf:plan-samordning', navn='Motsegn, mekling og samordning i plansaker', omrade='Plan', art='intern', rolle='styring', malgruppe='kommune', formal='Samordne statlege interesser i planar.', resultat='Motsegn, mekling.',
  hjemmel='pbl. § 3-2, § 5-6', kontroll=[('lov/2008/06/27/71','5-6')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'arealforvaltning|risiko og sårbarheit|eigengodkjent arealplan')
# --- Miljø ---
k(id='sf:forurensning-tillatelse', navn='Løyve til forureinande verksemd (industri, mudring, dumping og utfylling, slam, deponi for reine massar)', omrade='Miljø', art='plikt', rolle='myndighetsutovelse', malgruppe='virksomhet',
  formal='Regulere utslepp frå verksemder.', resultat='Utsleppsløyve med vilkår; eigenrapportering og melding om avløpsutslepp som handlingar.',
  hjemmel='forurensningsloven § 11, § 16; forurensningsforskriften kap. 22 (mudring/dumping) og kap. 14 (avløp)', kontroll=[(FORURL,'11'),(FORURL,'16')], niva='nasjonalt_lik', lf=None, pris='gebyr etter forurensningsforskriften kap. 39 (nasjonalt)', mk='forskrift_tillagt',
  rx=r'utslepp|utslipp|utsleppsløyve|landbasert industri|mudring|dumping|utfylling|slambehandling|deponi (snø|rene)|rene masser|jord og steinmasser|asfalt|betong|årleg rapportering for industri|årlig rapportering|forurensningsloven - informasjon|mdu|skjema fra statsforvalteren i agder',
  merknad='At statsforvaltaren er forureiningsmynde, følgjer av forurensningsforskriften kap. 41, som ikkje er importert (hjemmel_usikker for mynde).')
k(id='sf:avfallsanlegg', navn='Løyve til avfallsanlegg og mottak (inkl. kasserte køyretøy)', omrade='Miljø', art='plikt', rolle='myndighetsutovelse', malgruppe='virksomhet',
  formal='Kontroll med anlegg for behandling av avfall.', resultat='Løyve; årsrapportering som handling.', hjemmel='forurensningsloven § 29; avfallsforskriften § 4-7, § 9-13', kontroll=[(FORURL,'29')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'avfall|kasserte|deponi|omlastings|sorteringsanlegg')
k(id='sf:melding-bransje', navn='Melding om verksemd etter forurensningsforskriften kap. 24–33 (asfalt, fiskeforedling, forbrenning, overflatebehandling, pukk, betong)', omrade='Miljø', art='plikt', rolle='melding', malgruppe='virksomhet',
  formal='Registrere og følgje opp verksemder med standardkrav.', resultat='Registrert melding; eventuelt krav om løyve.', hjemmel='forurensningsforskriften kap. 24, 26, 27, 28, 29, 30, 33', kontroll=[], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'meldeskjema|melding etter (forurensningsforskriften )?kap|melding, forurensningsforskriften|fiskeforedling', merknad='hjemmel_usikker: forurensningsforskriften er berre ein referanse i korpuset. Møre og Romsdal har 40 slike skjema; dei andre embeta har dei truleg på fagsider.')
k(id='sf:tilsyn-forurensning', navn='Tips, klage og tilsyn med forureining', omrade='Miljø', art='plikt', rolle='tilsyn', formal='Følgje opp ulovleg forureining.', resultat='Tilsyn, pålegg.', hjemmel='forurensningsloven § 48', kontroll=[(FORURL,'48')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'tips, bekymringsmelding|forureining – tips|forurensning – tips|sjekkliste avfall')
k(id='sf:vassdrag-tiltak', navn='Løyve til fysiske tiltak i vassdrag med anadrom laksefisk eller kreps', omrade='Miljø', art='plikt', rolle='myndighetsutovelse', formal='Verne fiskebestandar.', resultat='Løyve med vilkår.',
  hjemmel='forskrift om fysiske tiltak i vassdrag § 1 tredje ledd', kontroll=[('forskrift/2004/11/15/1468','1')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'fysiske tiltak i vassdrag|^vassdrag')
k(id='sf:kantvegetasjon', navn='Fritak frå kravet om kantvegetasjon langs vassdrag', omrade='Miljø', art='plikt', rolle='myndighetsutovelse', formal='Avvege kantvegetasjon mot andre omsyn.', resultat='Fritak (dispensasjon).',
  hjemmel='vannressursloven § 11 tredje ledd («vassdragsmyndigheten») jf. delegering 05.12.2025 nr. 2429', kontroll=[('lov/2000/11/24/82','11')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'kantvegetasjon|vegetasjonsbelte')
k(id='sf:verneomrade', navn='Dispensasjon frå verneforskrift (inkl. motorferdsel i verneområde)', omrade='Miljø', art='plikt', rolle='myndighetsutovelse', formal='Avvege tiltak mot verneformålet.', resultat='Dispensasjon med vilkår.',
  hjemmel='naturmangfoldloven § 48; verneforskrifta for området', kontroll=[('lov/2009/06/19/100','48')], niva='lokal_forskrift_pakrevd', lf='verneforskrift fastsett av Kongen for kvart område (ikkje av statsforvaltaren)', pris=None, mk='forskrift_tillagt',
  rx=r'verneområde|snøskuterløyper', merknad='Statsforvaltaren er forvaltningsmynde berre der verneforskrifta eller delegering seier det; elles nasjonalpark-/verneområdestyre.')
k(id='sf:utenlandske-treslag', navn='Løyve til utsetjing av utanlandske treslag', omrade='Miljø / skog', art='plikt', rolle='myndighetsutovelse', formal='Hindre spreiing av framande treslag.', resultat='Løyve.',
  hjemmel='forskrift om utsetting av utenlandske treslag til skogbruksformål § 4 jf. delegering 26.06.2012 nr. 1493', kontroll=[('forskrift/2012/05/25/460','4')], niva='nasjonalt_lik', lf=None, pris=None, mk='delegert_statlig', rx=r'utanlandske treslag|utenlandske treslag|fremmende treslag|fremmede treslag')
k(id='sf:laksefiske', navn='Fiske etter anadrom laksefisk: registrering av reiskap og fangstoppgåve', omrade='Miljø / fiske', art='plikt', rolle='melding', formal='Regulere og registrere fiske etter laks, sjøaure og sjørøye.', resultat='Registrering og fangstrapport.',
  hjemmel='lakse- og innlandsfiskloven § 43, § 44; forskrift om fiske etter anadrome laksefisk i sjøen og i vassdrag', kontroll=[('lov/1992/05/15/47','43'),('lov/1992/05/15/47','44')], niva='lokal_forskrift_mulig', lf='lokale fiskereglar fastsette av Miljødirektoratet (ikkje statsforvaltaren)', pris=None, mk='forskrift_tillagt',
  rx=r'elvefiske|sjølaksefiske|elvefangst|fisketillatelse', merknad='hjemmel_usikker for statsforvaltaren si rolle: lova seier «departementet».')
k(id='sf:rovvilt-erstatning', navn='Erstatning for husdyr og tamrein drepne av freda rovvilt', omrade='Miljø / landbruk', art='plikt', rolle='myndighetsutovelse', formal='Kompensere tap.', resultat='Erstatning.',
  hjemmel='forskrift om erstatning når husdyr blir drept eller skadet av rovvilt § 15; forskrift om erstatning for tamrein § 13', kontroll=[('forskrift/2014/05/30/677','15'),('forskrift/2001/05/04/468','13')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'erstatning for sau|drepne av freda')
k(id='sf:rovvilt-ftt', navn='Tilskot til førebyggjande og konfliktdempande tiltak mot rovviltskadar', omrade='Miljø / landbruk', art='plikt', rolle='tilskudd', formal='Redusere tap og konfliktar.', resultat='Tilskot.',
  hjemmel='forskrift om tilskudd til forebyggende tiltak mot rovviltskader og konfliktdempende tiltak § 10, § 13', kontroll=[('forskrift/2024/12/12/3074','10'),('forskrift/2024/12/12/3074','13')], niva='lokalt_skjonn', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'rovvilt', merknad='Regionale prioriteringar etter forvaltningsplanen til rovviltnemnda.')
k(id='sf:skadefelling', navn='Skadefelling av rovvilt (iverksetjing)', omrade='Miljø', art='plikt', rolle='myndighetsutovelse', formal='Avgrense skade frå rovvilt.', resultat='Vedtak om skadefelling.',
  hjemmel='forskrift om forvaltning av rovvilt § 9', kontroll=[('forskrift/2005/03/18/242','9')], niva='lokalt_skjonn', lf=None, pris=None, mk='forskrift_tillagt', rx=r'(?!)')
k(id='sf:tilskudd-natur', navn='Tilskot til tiltak for å ta vare på natur og til vassmiljøtiltak (kalking)', omrade='Miljø', art='plikt', rolle='tilskudd', formal='Statleg tilskot til naturtiltak.', resultat='Tilskot.',
  hjemmel='forskrift om tilskudd til tiltak for å ivareta natur § 8; forskrift om tilskudd til vannmiljøtiltak § 7', kontroll=[('forskrift/2024/10/04/2408','8')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt',
  rx=r'ta vare på naturen|tiltak for å ivareta|vassmiljø|vannmiljø|naturforvaltningstiltak|besøkssentre', merknad='Forskrifta om vassmiljøtiltak er ikkje kontrollert i korpuset.')
# --- Landbruk og reindrift ---
k(id='sf:produksjonssvikt', navn='Tilskot ved produksjonssvikt i plante- og honningproduksjon', omrade='Landbruk', art='plikt', rolle='tilskudd', malgruppe='virksomhet', formal='Kompensere avlingssvikt.', resultat='Tilskot.',
  hjemmel='forskrift om tilskudd ved produksjonssvikt i plante- og honningproduksjon § 11', kontroll=[('forskrift/2012/01/17/56','11')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'produksjonssvikt')
k(id='sf:skogfond', navn='Skogfond: forvaltning og rentemidlar', omrade='Landbruk', art='plikt', rolle='tilskudd', malgruppe='virksomhet', formal='Forvalte skogfondet og fordele rentemidlar.', resultat='Innkrevjing, utbetaling, tilskot av rentemidlar.',
  hjemmel='forskrift om skogfond o.a. § 8, § 14', kontroll=[('forskrift/2006/07/03/881','8'),('forskrift/2006/07/03/881','14')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'skogfond')
k(id='sf:siidaandel', navn='Siidaandel: etablering, overføring og avvikling', omrade='Reindrift', art='plikt', rolle='myndighetsutovelse', malgruppe='virksomhet', formal='Regulere reindrifta sine einingar.', resultat='Godkjenning, dispensasjon.',
  hjemmel='reindriftsloven § 11, § 15, § 16', kontroll=[('lov/2007/06/15/40','11'),('lov/2007/06/15/40','15')], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte', rx=r'siidaandel', sentralisert='Embeta i reinbeiteområda (Troms og Finnmark, Nordland, Trøndelag)')
k(id='sf:reindriftsmelding', navn='Melding om reindrift', omrade='Reindrift', art='plikt', rolle='melding', malgruppe='virksomhet', formal='Årleg oversikt over reintal og drift.', resultat='Registrert melding.',
  hjemmel='forskrift om melding om reindrift § 4, § 5', kontroll=[('forskrift/2023/12/19/2180','4')], niva='nasjonalt_lik', lf=None, pris=None, mk='forskrift_tillagt', rx=r'reindrift', sentralisert='Embeta i reinbeiteområda')
k(id='sf:rmp-forskrift', navn='Regional forskrift om regionale miljøtilskot i jordbruket', omrade='Landbruk', art='intern', rolle='styring', formal='Fastsetje regionale tiltak og satsar.', resultat='Regional forskrift (kvart embete).',
  hjemmel='jordlova § 18 jf. delegering til statsforvaltaren (forskrift 23.11.2018 nr. 1751)', kontroll=[], niva='lokal_forskrift_pakrevd', lf='regional forskrift per embete', pris=None, mk='delegert_statlig', rx=r'regionalt miljøtilskot',
  merknad='Søknadene blir avgjorde av kommunen (kommunemaster); statsforvaltaren gir forskrifta og er klageinstans. Hovudkjelde til regional variasjon.')
# --- Interne og aktørplikter ---
k(id='sf:aktorplikter', navn='Aktørplikter og generelle skjema (fullmakt, melding, varsling, klage etter fvl.)', omrade='Felles', art='aktorplikt', rolle='styring', formal='-', resultat='-', hjemmel='forvaltningsloven § 12, § 28; aml. § 2 A', kontroll=[], niva='nasjonalt_lik', lf=None, pris=None, mk='lov_direkte',
  rx=r'fullmakt|melding frå|kritikkverdig|klage på forvaltningsvedtak|rettshjelpskalkulator', merknad='Ikkje mastertenester.')

# Rekkefølge for skjematildeling (spesifikke før generelle); utdata følger K.
FORST=['sf:avfallsanlegg','sf:utl-skilsmisse','sf:representant-ema','sf:fremtidsfullmakt','sf:vergemal-mindrearig','sf:melding-bransje','sf:rovvilt-erstatning']

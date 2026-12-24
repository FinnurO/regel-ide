# Lovpålagte kommunale mastertjenester: kornethet, teller, uklarheter og akseptansekriterier

Forarbeid 2026-12-24. Arbeidet var bare lesing: det er ikke skrevet noe til basen, og det er ikke gjort KI-kall. Lov- og forskriftstekst er lest i korpuset i den delte basen, ikke på lovdata.no.

Filer i samme mappe:
- mst-kandidater.json: 197 kandidater;
- mst-tilleggstjenester.json;
- mst-ytre-lister.md, med rådata i mst-ytre-lister-raa.md;
- skript og mellomfiler i mst-scripts/.

## 1. Prosjekteierens valg (lagt til grunn)

1. **Mastertjenesten gjelder hele gruppen «kommunene».** En kommune får egen instans bare der den har skjema, lokal forskrift eller et registrert avvik.
2. **Tilleggstjenestene grupperes på tvers av kommunene** som felles typer merket «ikke lovpålagt», for eksempel «kulturstipend, 41 kommuner». Se mst-tilleggstjenester.json.
3. **Lokale forskrifter kartlegges av en annen agent** (lf-*.json). Hver kandidat har feltet `lokal_variasjon.hjemmel_lokal_forskrift`, slik at en funnet lokal forskrift kan kobles til riktig master etter hjemmelen den er gitt med. Eksempel: en forskrift gitt med hjemmel i opplæringslova § 4-5 kobles til SFO-masteren.

## 2. Kornethetsregel (forslag)

**Én master per vedtakstype eller lovfestet tilbud mot en innbygger eller virksomhet, med egen hjemmel.**

- Endring, oppsigelse, klage, vedlegg, nabovarsel, ansvarsrett og meldinger i samme sak er handlinger under masteren, ikke egne mastere.
- Betalingsmoderasjoner med egen hjemmel og eget vedtak er egne mastere. Det gjelder redusert foreldrebetaling og gratis kjernetid, og er samme kornethet som barnehagedemoen.
- Klage etter forvaltningsloven, innsyn og personvern er aktørplikter alle offentlige organer har. De blir ikke kommunemastere.
- Interne plikter er merket «intern» og telles ikke som tjenester. Eksempler er planstrategi, økonomiplan, ROS og lokale forskrifter som normgivning.

**Fasetter på hver master**
- art: plikt / kompetanse / intern / aktørplikt.
- rolle: tjenesteyting / myndighetsutøvelse / melding / tilsyn / styring.
- lokal_variasjon.niva:
  - nasjonalt_lik;
  - lokalt_skjønn (uten forskrift);
  - lokal_forskrift_mulig;
  - lokal_forskrift_påkrevd.

## 3. Teller

| | Antall |
|---|---|
| Kandidater i alt | 197 |
| Lovpålagte tjenester (art plikt) | **163** |
| Kompetanse (kommunen velger om den vil ha ordningen) | 11 |
| Aktørplikter (ikke egne kommunemastere) | 3 |
| Interne plikter (ikke tjenester) | 20 |
| Pliktene som allerede er mastere (barnehagedemoen og sykt barn) | 19 av de 21 kommunemasterne. De to andre er tekniske samletjenester for Altinn |
| Plikter og kompetanser med skjema i minst én kommune | 146 |
| Plikter uten skjema (bare via lov og ytre lister) | 27 |

**Lokal variasjon for de 163 pliktene**

| Nivå | Antall | Betydning for sammenslåing |
|---|---|---|
| nasjonalt_lik | 86 | Trygt å slå sammen. Ingen hjemmel for lokal forskrift, og vilkårene er nasjonale |
| lokalt_skjønn | 32 | Trygt å slå sammen. Lokale retningslinjer, pris eller tildelingskriterier vises som avvik på instansen, men ingen forskriftshjemmel |
| lokal_forskrift_mulig | 41 | Slås sammen, men lokale forskrifter fra lf-*.json kobles på som avvik per kommune |
| lokal_forskrift_påkrevd | 4 | Hver kommune skal ha egen forskrift: permisjon fra opplæringen, SFO, redusert betaling i SFO og langtidsopphold i sykehjem |

**118 av de 163 pliktene er derfor «sikre»: loven gir ingen hjemmel for lokal forskrift.**

Det er sikkert i lovens forstand. En kommune kan likevel ha en lokal forskrift med en annen eller generell hjemmel, for eksempel politivedtekt. Kontrollen mot lf-*.json gjenstår.

**Hvorfor ikke «ca. 200»**
- Tallet 200 kommer fra KF Tjenestebeskrivelser (197–220). Av Stords 197 KF-navn er bare ca. 155 kommunale og lovregulerte tjenester. Resten er statlige ordninger, frivillige tilbud eller informasjonssider.
- Med samme kornethet som KF lander vi på 163. Det er nær KF-kjernen.

**Følsomhet**
- Hvis handlingslignende mastere slås inn i hovedmasteren, blir tallet ca. 150. Eksempler er igangsettingstillatelse, ferdigattest, skjenkeutvidelse, endring av bevilling, vannmåler, koordinator og individuell plan etter sosialtjenesteloven.
- Hvis helse og omsorg deles etter IPLOS-kodene, blir tallet ca. 175.
- Hvis kompetanse og aktørplikter tas med, blir tallet ca. 175. Med informasjonssider kommer vi til 200.

**Plikter per område**
- Helse og omsorg: 28
- Grunnskole: 23
- Barnehage: 16
- Landbruk: 14
- Næring og bevilling: 11
- Plan og bygg: 10
- Matrikkel: 9
- Vann, avløp og renovasjon: 8
- Miljørettet helsevern: 7
- Sosiale tjenester: 6
- Samferdsel og brann: 5 hver
- Øvrige områder: 1–4

## 4. Tilleggstjenester (ikke lovpålagt)

Tilskudd og stipend fra klyngene for kulturmidler, andre tilskudd, næringsfond, kulturpris og spillemidler er gruppert i 27 typer:
- 25 er tilleggstyper merket «ikke lovpålagt»;
- 2 er feilplassert og skal flyttes til en master: statlige ordninger som kommunen formidler, og viltfond, som har hjemmel i viltressursloven § 9.

| Type | Kommuner |
|---|---|
| Kulturmidler og driftstilskudd til lag og foreninger | 188 |
| Kulturpris | 92 |
| Arrangementstilskudd | 55 |
| Fritidskasse | 54 |
| Idrettstilskudd | 50 |
| Næringsfond | 46 |
| Kulturstipend | 41 |
| Legat | 25 |
| Idrettsstipend | 16 |
| Utdanningsstipend | 12 |

Andre tilbud som ikke er lovpålagt:

| Tilbud | Kommuner | Merknad |
|---|---|---|
| Ledsagerbevis | 193 | Frivillig nasjonal ordning |
| Leie av lokaler | 126 | |
| Felling av trær på kommunal grunn | 99 | |
| TT-kort | 40 | Fylkeskommunal ordning |

Restgruppen «andre lokale tilskudd» (95 kommuner) er en lang hale med unike navn.

## 5. Uklarheter

1. **Strukturkantene dekker nesten bare barnehagen.** Klassen «kommune» er ansvarlig i 214 strukturkanter, og nesten alle gjelder barnehagelovgivningen. Kandidatene er derfor bygd fra fire kilder:
   - teksttaggene der «kommunen», «kommune» eller «kommunene» er tagget: 6 089 noder i 886 rettskilder, med skal/kan-telling per kilde;
   - de 300 største skjemaklyngene med juristens hjemler;
   - de ytre listene;
   - kontroll av paragrafene i korpuset.

   Ni hjemler er merket «usikker» og må avklares. Eksempler er ettervern i barnevernsloven, heimeopplæring, skadefelling etter den nye viltressursloven og paragrafene i den nye motorferdselloven.
2. **Gravplass.** Gravplassmyndighet er normalt kirkelig fellesråd (gravplassloven § 23), ikke kommunen. To av gravferdsmasterne passer derfor ikke på nivået «kommune» uten et unntak.
3. **Ikke alle kommuner.** Noen tjenester gjelder bare deler av gruppen:
   - kvensk (Troms og Finnmark);
   - helsetjenester til innsatte (vertskommuner for fengsel);
   - tiltak i sjø (kystkommuner);
   - beboerparkering og parkeringsgebyr (kommuner med ordningen);
   - eiendomsskatt;
   - oljetank (kommuner med lokal forskrift).

   docs/17 §11 sier at geografisk virkeområde ikke modelleres nå. Forslag: et flagg eller en merknad, ingen ny struktur.
4. **Gebyrregulativ er ikke forskrift.** Plan- og bygningsloven § 33-1 krever forskrift for gebyrene. Matrikkellova § 32 («regulativ») og eierseksjonsloven § 15 gjør det ikke. Matrikkel og seksjonering står derfor som «lokalt skjønn».

   Salgs- og skjenketider for alkohol (alkoholloven § 3-7 og § 4-4) vedtas av kommunestyret. De gis ofte som lokal forskrift, men loven krever det ikke.
5. **Statlige ordninger som kommunen forvalter**: startlån, bostøtte, SMIL, produksjonstilskudd og NMSK. De står som kommunemastere der kommunen fatter vedtaket. Bostøtte avgjøres av Husbanken og bør kanskje være en statlig master der kommunen bare bistår.
6. **Samlesøknader og delte klynger.** «Søknad om helse- og omsorgstjenester» (198 kommuner) er én søknad til flere mastere. Totalt deles 16 klynger mellom flere kandidater, og skjemaene må fordeles per skjemanavn eller kobles som handling til flere mastere.
7. **Interkommunale ordninger.** Barnevern, PPT, legevakt, krisesenter, brann og renovasjon drives ofte av en vertskommune eller et IKS. Instansen eies av kommunen, mens utføreren er en annen (kommuneloven § 20-2). Juristrunden for skjemaene har allerede slike tilfeller.
8. **Nye lover i korpuset:**
   - motorferdselloven 2026 og 1977-loven finnes begge;
   - viltressursloven 2025 har erstattet viltloven;
   - vass- og avløpsanleggslova 2025 er med.

   Klyngehjemlene peker delvis på de gamle forskriftene. Forurensningsforskriften har ingen noder i korpuset, så avløpshjemlene kan ikke kontrolleres på paragrafnivå.
9. **Grensetilfeller for kornethet:**
   - PPT (sakkyndig vurdering, ikke vedtak);
   - kommunale gebyrer (et vilkår i andre mastere, men en stor klynge);
   - tilsyn med barnehager (står som master, men er ikke en innbyggertjeneste);
   - ledsagerbevis (193 kommuner, men frivillig).

## 6. Forslag til akseptansekriterier

1. Hver ny master har:
   - `tjenestenivaa = master` og `gjelder_forvaltningsniva = kommune`;
   - hjemmel bundet til en node i korpuset, eller merket som utenfor korpus;
   - art, rolle og `lokal_variasjon.niva`;
   - status `faglig_vurdert`. Ingenting godkjennes automatisk.
2. De 19 eksisterende kommunemasterne gjenbrukes. Ingen nye mastere har samme hjemmel og navn som en som finnes.
3. **Instanser:** Ingen kommuneinstans opprettes uten skjema, lokal forskrift fra lf-*.json eller registrert avvik. For de fire mastere der lokal forskrift er påkrevd, vises en kommune uten funnet forskrift som hull. Den skjules aldri.
4. **Skjemaene i de 300 største klyngene** er enten:
   - koblet til en master via `handling_masterforslag`;
   - koblet til en tilleggstype merket «ikke lovpålagt»;
   - merket som ikke-tjeneste.

   Ingen skjema er ukoblet. Delte klynger fordeles per skjema.
5. **Telleren** viser plikt, kompetanse, intern og aktørplikt hver for seg, og forklarer avviket fra «ca. 200».
6. **Dekning:** Minst 95 % av KF-navnene som er kommunale og lovregulerte, har en master. Avvikene listes.
7. **Hjemler:** De ni usikre hjemlene og gravplassmyndigheten er avklart av juristagenten før noe blir synlig som godkjent.
8. **Visning:** Nettsiden eller appen viser masteren med «gjelder alle kommuner», eller merknaden om delvis gjelder, og en avviksliste per kommune. Avvikslisten viser lokal forskrift, lokale vilkår eller pris, og at kommunen ikke har funnet skjema.

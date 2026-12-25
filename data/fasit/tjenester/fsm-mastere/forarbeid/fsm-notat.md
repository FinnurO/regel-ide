# Forarbeid: mastertjenester for fylkeskommunene og statsforvalterne

Dato: 2026-12-25. Dette er forarbeid: ingen kodeendringer, ingen PR og ingen skriving til databasen. Korpuset er bare lest med SELECT, og lovdata.no og KI-kall er ikke brukt.

## Filer

Datafilene:
- fsm-fylkeskommune-kandidater.json
- fsm-statsforvalter-kandidater.json
- fsm-jurist.md (juristens angrep og rettingene)

Verktøyene ligger i fsm-arbeid/:
- kand_fk.py og kand_sf.py: kandidatene
- rett.py: rettingene etter juristen, med funn-id-er
- bygg.py: tildeler skjema, kontrollerer hjemler og skriver JSON
- sjekk.py, lp.py, finn.py: lokale lesere av korpuset
- ytre-raa.md: råfunn fra eksterne lister

Bygg på nytt med `python bygg.py fk sf`.

Hver kandidat har disse feltene:
- formål og resultat;
- hjemmel, med kontroll mot paragraftekst (eli, paragraf, status, utdrag) og flagget `hjemmel_usikker`;
- pliktart (plikt, kompetanse, intern, statlig, tillegg, aktorplikt) og rolle;
- `lokal_variasjon` (nivå, hjemmel for regional forskrift, `lokal_pris`) og `myndighetskilde`;
- `sentralisert` (bare SF);
- skjemaklynger med antall skjema og enheter;
- antall enheter (ulike utgivere).

## Tellere

Tallene er etter juristrettingen; se fsm-jurist.md for endringene. Tallene før rettingen står i parentes.

| | Fylkeskommune | Statsforvalter |
|---|---|---|
| Skjema i kilden | 655 | 231 |
| Enheter i kilden | 11 av 15 FK (mangler Akershus, Rogaland, Vestland, Oslo) | 9 av 10 embeter (mangler Rogaland) + direktorater |
| Kandidater i alt | 63 (56) | 79 (61) |
| Lovpålagte mastertjenester (plikt) | **45** (45) | **54** (53) |
| Kompetansetjenester («kan», søknadsbasert) | 10 (4) | 15 (0) |
| Interne / statlige / aktørplikt / tillegg | 4 / 2 / 1 / 1 (TT) | 3 / 1 / 1 / 0 |
| Hjemmel usikker (plikt + kompetanse) | 4 (3) | 6 (6) |
| Sentralisert til ett eller noen embeter | 0 | 11 (8) |
| Plikter og kompetanser uten skjema i kilden | 14 | 32 |
| Skjema til master | 332 | 185 |
| Skjema til intern, aktørplikt eller ikke-tjeneste | 163 | 28 |
| Skjema til tilleggstyper (ikke lovpålagt) | 154 | 16 |
| Skjema hos feil gruppe | 4 | 1 |
| Skjema ikke plassert | 2 | 1 |

Variasjonsnivå for plikt og kompetanse:
- FK: 32 nasjonalt_lik, 11 lokalt_skjonn, 9 lokal_forskrift_mulig og 3 lokal_forskrift_pakrevd.
- SF: 70 nasjonalt_lik, 2 lokalt_skjonn, 1 lokal_forskrift_mulig og 1 omradeforskrift_kongen (verneområde; ny verdi foreslått av juristen).

Myndighetskilde:
- FK: 40 lov_direkte, 13 forskrift_tillagt og 2 delegert_statlig.
- SF: 43 lov_direkte, 23 forskrift_tillagt og 8 delegert_statlig.

De lovpålagte tjenestene fordelt på rolle:
- FK: 21 tjenesteyting, 19 myndighetsutøvelse og 5 tilskudd.
- SF: 25 myndighetsutøvelse, 20 klageinstans, 5 tilskudd, 2 melding og 2 tilsyn med innbyggerkontakt.

Tilsyn med kommuner, lovlighetskontroll og garanti telles ikke som innbyggertjenester.

Kollektivtransport teller ikke lenger som lovpålagt FK-tjeneste. Juristen viste at yrkestransportlova § 22 bare gir finansieringsansvar med fritt skjønn, og den er derfor kompetanse.

## Kornethet

Kornethetsregelen er den samme som for kommunene. En kandidat blir master når den har egen hjemmel for avgjørelsen, eget formål og resultat, og kan oppstå selvstendig.

Disse er gjort til handlinger under masteren, ikke egne mastere:
- klage, endring, avmelding og vedlegg;
- for vergemål: godtgjøring, samtykke til disposisjoner, forvaltning av midler og årlig vergerapport;
- for fag- og sveineprøve: prøvenemnd, reise og ID-kort;
- for lærebedrift: rapportering;
- for forurensningstillatelse: årlig egenrapportering.

Disse er bevisst slått sammen:
- Registrering av og tilskudd til tros- og livssynssamfunn er én master, selv om hjemlene er ulike.
- Tilsyn med kommunene er én samlemaster med sju lovhjemler.

Disse er bevisst holdt adskilt:
- Etter juristrunden er de fire samtykkene i ekteskapsloven (§§ 2, 3, 4 og 7) delt i fire kompetansemastere fordi formålene er ulike. Separasjon og skilsmisse er to mastere fordi skilsmisse kan oppstå uten separasjon (§ 22). Skjemaet er likevel felles, og hele skjemaklyngen er talt under separasjon.
- Fritt rettsråd og fri sakførsel er to mastere med samme skjema.
- Vergemål for voksne, vergemål for mindreårige, fremtidsfullmakt og representant for enslige mindreårige asylsøkere er fire mastere.

Klage er en egen avveining. Statsforvalteren som klageinstans er gjort til egne mastere per lovområde (pasient- og brukerrettigheter, sosial, barnevern, opplæring, vurdering, barnehage, plan og bygg, landbruk, miljø, alkohol). Grunnen er at statsforvalteren treffer et eget vedtak med eget resultat. Fra innbyggerens side er klagen likevel en handling under kommunens master. Se spørsmål 1 under uklarheter.

## Variasjon

### Fylkeskommunene: stor variasjon

Påkrevd lokal forskrift:
- inntak (opplæringsforskrifta § 4-5);
- formidling til læreplass (forskr. § 7-2);
- skolerute (oppll. § 14-1) og skolereglar (§ 10-7). Disse to er interne.

Mulig lokal forskrift:
- einerett for drosje (yrkestransportlova § 9 b).

Lokal pris:
- tannhelse for voksne og gruppe g (vederlagsforskriften § 4);
- kollektivtakster og TT-satser.

Lokalt skjønn:
- skyss, buss for elever, TT, tilskuddsordninger og vgo for voksne uten rett.

Ingen FK har en A–Å-tjenesteliste, og det finnes ingen felles tjenestekatalog. Tannhelse og kollektiv ligger ofte i egne selskaper og på egne domener. Kilden dekker derfor dårlig kollektiv (4 FK), tannhelse (4 FK) og TT (3 FK).

### Statsforvalterne: oppdragets antagelse holder for rettssikkerhetsoppgavene, ikke for hele porteføljen

Variasjonen er liten der det gjelder:
- 70 av 74 plikter og kompetanser er nasjonalt_lik.
- 9 skjema finnes hos alle 9 embeter i kilden: separasjon og skilsmisse, fri rettshjelp, partistøtte, klage på pasientrettigheter, klage på barnevern, skolemiljø, klage på standpunkt, verneområde og laksefiske. Det tyder på at statsforvalteren.no publiserer et felles skjemasett. Ifølge ytre-raa.md er ca. 76 av 79–100 lenker felles.

Variasjonen finnes på fire måter:
1. **Sentralisering.** 11 mastere er lagt til ett eller noen få embeter (også eksamen i utlandet, ugyldig ekteskap og forbudt ekteskap etter tidligere ekteskap):

   | Oppgave | Embete |
   |---|---|
   | Anerkjennelse av ekteskap og ugyldighet | Østfold, Buskerud, Oslo og Akershus (ØBOA) |
   | Trossamfunn | Agder og ØBOA |
   | Partistøtte | Vestland |
   | Gravplass | Vestfold og Telemark |
   | Petroleumshelse | Rogaland |
   | Reindrift | Reinbeiteembetene |

   Ifølge ytre-raa.md er også samisk fjernundervisning, kvensk og eksamen i utlandet sentralisert.

   Skjemaet publiseres likevel av alle embeter. Petroleumslege og partistøtte har for eksempel 9 enheter. Et skjema hos et embete beviser derfor ikke at embetet utfører oppgaven. Vi foreslår fasetten `sentralisert_til`.
2. **Regional forskrift.** Regionale miljøtilskudd i jordbruket (RMP) er påkrevd per embete, men vedtakene treffes av kommunen. Verneforskrifter gis av Kongen per område og ikke av statsforvalteren (nml. § 62). Nivået er derfor `omradeforskrift_kongen`. Statsforvalteren fastsetter lokale fiskeregler, anadrom strekning og fredningssoner (forskrift 2021/798 § 7).
3. **Regionalt skjønn.** Forebyggende tiltak mot rovvilt følger forvaltningsplanen til den regionale rovviltnemnda, og skadefelling er skjønn.
4. **Publisering.** Møre og Romsdal har 94 skjema mot 24–48 hos de fleste. Det skyldes meldeskjema for forurensning (40 skjema), og oppgaven er den samme som ellers.

Konklusjon: modeller SF-tjenestene som én master per tjeneste og legg variasjonen på `sentralisert_til`. Lokale instanser trengs bare for RMP, og eventuelt for verneområder som fasett.

## Uklarheter

Spørsmål til Johann, formulert som konkrete valg:

1. **Klagesaker.** Skal statsforvalteren som klageinstans være egne mastere (20 etter juristrunden)? Alternativet er handlinger under kommunens eller fylkeskommunens master, med statsforvalteren som aktør. Forslag: handling under kommunemasteren, slik at teller og innbyggerbilde blir rene. SF-telleren faller da fra 54 til 34.
2. **Tjenester mot kommunesektoren.** Gjelder tilsyn, lovlighetskontroll, garanti, gravplassvedtekter og -anlegg, forliksråd og grensejustering. Skal de være egne mastere med målgruppe kommune og telles i en egen teller? Forslag: ja, i en egen teller.
3. **TT.** TT er ikke lovfestet, men alle fylkeskommunene tilbyr det. Skal det være en tilleggstype (som nå) eller en master merket ikke_lovpålagt?
4. **Kulturminnemyndigheten til FK.** Den kan ikke kontrolleres fordi forskrift om faglig ansvarsfordeling etter kulturminneloven bare finnes som endringsforskrifter i korpuset. Skal vi godta «delegert_statlig» uten paragrafkontroll, eller vente til korpuset er utvidet?
5. **Huller i korpuset.** Disse mangler: forurensningsforskriften (kap. 41 om statsforvalteren som forurensningsmyndighet, og meldeplikten i kap. 24–33), skiltforskriften, ansvarsfordelingsforskriften etter kulturminneloven, innholdet i delegeringen 1990/351 og delegeringen etter kommuneloven § 27-1. 10 kandidater er usikre av denne grunnen.
6. **Huller i kilden.** Skjemaene mangler for SF Rogaland og for FK Akershus, Rogaland, Vestland og Oslo. Antall enheter er derfor et nedre tall og kan ikke brukes som dekningsgrad.
7. **Fagskole.** Etter juristrunden er masteren tilskudd (§ 29), og 31 studentskjema er lagt under tilleggstypen for eierrollen. Skal skjema fra institusjoner som FK eier (fagskoler og vgs), registreres på institusjonen i stedet?
8. **«Kan» eller plikt for løyver.** Juristen ønsker én regel. Regelen nå er at «kan gi løyve» er kompetanse og at avgjørelse etter søknad er plikt. Skal kompetansetjenester (10 FK og 15 SF) telles sammen med pliktene i den offentlige telleren?
9. **Skjema hos feil gruppe.** «Utgreiings- og tilretteleggingstiltak» er publisert hos SF, men ordningen forvaltes av FK. «Regionalt miljøtilskot» er publisert hos SF, men vedtakene treffes av kommunen. Forslag: knytt skjemaet til den aktøren som treffer vedtaket.

## Forslag til akseptansekriterier for byggesaken

1. Hver lovpålagte master har minst én hjemmel som er kontrollert paragrafnøyaktig i korpuset, eller den er merket `hjemmel_usikker` med en grunn. Målet er under 10 % usikre.
2. Hver master har `gjelder_forvaltningsniva`, nivå for `lokal_variasjon` og `myndighetskilde`. SF-mastere har `sentralisert_til` der hovedinstruksen sier det.
3. Ingen klage-, endrings- eller vedleggsskjema er egen master. Hvordan klage modelleres følger svaret på spørsmål 1.
4. Minst 95 % av skjemaene i kilden er tildelt en master, en tilleggstype eller ikke-tjeneste. Status nå: FK 99,7 % og SF 99,6 %. Skjema hos feil gruppe telles som plassert.
5. Instanser lages bare der hjemmelen åpner for lokal forskrift, lokal pris eller lokalt skjønn. For SF gjelder det bare RMP.
6. Precision for skjema→master og master→hjemmel måles uavhengig på et utvalg på minst 50 per gruppe, slik det ble gjort for kommunene. Målingen gjøres i byggesaken og ikke her. Grensene settes før målingen.
7. Tilleggstypene er merket «ikke lovpålagt» og telles ikke med i mastertelleren.

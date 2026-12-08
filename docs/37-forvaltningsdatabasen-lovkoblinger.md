# 37. Forvaltningsdatabasen og DigRett: lovkoblingene sammenlignet

*Status: analyse, 2026-12-08. Skrevet av DigRett, ikke av Sikt. Bare lesing: åpne oppslag i Forvaltningsdatabasen og SELECT mot den delte
basen `regelide`. Ingenting er importert eller skrevet. Lettlest versjon på nettsiden: `nettside/forvaltningsdatabasen/`.*

*Oppdrag fra prosjekteieren 2026-12-08: kontroller premissene mot Sikts sider, sammenlign lovkoblingene per enhet med det DigRett har for
samme aktør, og skriv en artikkel om hvor vi sammenfaller, hvor ikke, og hvorfor DigRett utvider. Bakgrunn: CLAUDE.md §24, docs/33 §5.23,
PR #543–#545.*

## 1. Premissene kontrollert mot Sikts sider (lest 2026-12-08)

Kilder: [API-dokumentasjonen](https://forvaltningsdatabasen.sikt.no/dokumentasjon/api), [forsiden](https://forvaltningsdatabasen.sikt.no/),
[«Tilgang til data»](https://forvaltningsdatabasen.sikt.no/dokumentasjon/data), [«Om Forvaltningsdatabasen»](https://forvaltningsdatabasen.sikt.no/dokumentasjon/om)
og OpenAPI-beskrivelsen (`https://forvaltningsdatabasen-api.sikt.no/api-docs/ekstern`). Sikts tjenesteside på sikt.no svarte 403 og er ikke lest.

| Premiss fra prosjekteieren | Hva kildene sier | Dom |
|---|---|---|
| Bulkuttrekk og token trengs ikke | API-dokumentasjonen: bulkuttrekkene (`/api/v1/enheter/eval/enheterkomplett`, `endringsrader`, `enheteraar`) krever et Bearer-token fra AWS Cognito, og «Oppslag på enkeltenheter er åpne og krever ikke token». De øvrige endepunktene er også åpne. | Stemmer. Vi trenger ikke bulk: aktørene våre slås opp én og én |
| Lovkoblingene per enhet er åpne | «Mer per enhet» i dokumentasjonen nevner lover blant det som kan hentes per enhet. Endepunktet er `GET /api/v1/enheter/{idnum}/lovdata` («Lover registrert på en enhet»), uten sikkerhetskrav i OpenAPI. Prøvd uten token: 200 | Stemmer |
| Koblingen viser bare enhet → lov, ikke hvor i teksten | Svaret er en liste med tre felt: `nummer` (lovens dato og nummer, f.eks. 20010615059), `navn` (lovtittelen) og `url` (Lovdata, nyere eller eldre lenkeform). Nettsiden sier bare at den «viser lover som er relatert til denne enheten» | Stemmer. Ingen paragraf, ingen dato for koblingen, ingen type kobling, og ingen forklaring på hva «relatert» betyr |
| Ikke kommunal sektor, ikke forskrifter, ikke andre rettskilder | «Om»: alle enheter i departementene og alle statlige virksomheter direkte tilknyttet departementene fra 1947, ca. 5 000 enheter. Lovlisten har bare lover. Kommuner finnes bare som kode for lokalisering | Stemmer. Et par lister har endringslover og opphevede lover (§3) |
| Nettbruk krever bare at man nevner bruken | Forsiden: «All bruk av data må siteres», med en fast siteringsform. Ingen lisens er oppgitt (verken NLOD eller CC). «Tilgang til data» gjelder bestilte uttrekk og sier at det for enkelte data kan være betingelser for utlevering | Nesten. Kravet er sitering i Sikts faste form, ikke bare en omtale. Utover det står det ingen vilkår |

**Det som ikke står der** (søkt i sidene og OpenAPI-beskrivelsen 2026-12-08):
- ingen lisens og ingen vilkår for lagring, gjenbruk eller publisering utover siteringen;
- ingen grense for hvor ofte de åpne endepunktene kan kalles;
- ingen definisjon av når en lov «registreres» på en enhet, hvem som gjør det, eller når lista sist ble oppdatert;
- ingen kobling fra lov til paragraf, og ingen forskrifter.

**Rettet i repoet** (denne PR-en): CLAUDE.md §24 (åpne oppslag, sitering, lovkoblingene), docs/33 §5.23 (forslag C venter ikke på token
eller Sikt), og kommentaren og forbeholdet i `ForvaltningsdatabaseKlient` («Lisensen er ikke avklart med Sikt» er byttet ut med kravet om
sitering).

**Henvendelsen til Sikt** (utkastet lå i en arbeidsmappe, ikke i repoet) er kortet ned til ett spørsmål: om siteringen er det eneste vilkåret
også når vi lagrer et utvalg opplysninger og viser dem igjen. Spørsmålene om token, bulk og bruk av de åpne endepunktene er strøket. For
oppslagene og artikkelen er henvendelsen unødvendig. Den trengs bare før en eventuell import (§6). Avvikene vi fant (Forbrukerrådet og
Vegtilsynet, fra verifiseringen 2026-12-07) kan sendes til orientering.

## 2. Metode

**Kobling av aktører til enheter.** Alle aktører i `virksomheter` utenom kommuner og fylkeskommuner, og utenom avviste, ble prøvd: 237 aktører.
Regelen følger CLAUDE.md §24: en aktør kobles bare når koblingen er entydig.
- **Orgnr:** Sikts oppslag på orgnr (`/api/v1/enheter/enhetsregisteret/organisasjon/{orgnr}`) gir en enhet. Enheten må ha orgnr i sin egen liste,
  og ingen annen enhet med samme navn kan ha samme orgnr.
- **Eksakt navn:** uten orgnr-treff kobles aktøren når nøyaktig én enhet har navnet eller kortnavnet (uten skille på store og små bokstaver),
  og enheten ikke har et annet orgnr enn vårt.
- Flere enheter med samme orgnr eller navn gir ingen kobling.

**Høflig bruk.** Bare åpne endepunkter, filcache (svarene fra verifiseringen 2026-12-07 ble gjenbrukt), minst 500 ms mellom kallene og en
generisk klientidentitet. To kjøringer 2026-12-08 ga 683 nye kall. Ingenting fra Sikt er lagret i basen. Oppslaget fra #545 ble ikke brukt,
fordi det ikke har lovlisten. Skriptet kaller Sikts API direkte, med de samme reglene.

**DigRetts koblinger aktør → lov** (bare SELECT mot delt `regelide` 2026-12-08). En aktør er koblet til en lov når minst én av disse finnes:
- **kant:** en strukturkant (K/P/R/A/M/I/T/F/O/G, gjeldende, ikke avvist) der aktøren er avsender eller motpart, med hjemmel i loven eller i en
  forskrift med hjemmel i loven;
- **ressort:** en F forvaltning-kant fra et departement med loven som objekt (`objekt_eli`), fra ressortvedtakene (docs/33 §5.9);
- **klasse:** en kant på en klasse aktøren tilhører (kommune, fylkeskommune eller statsforvalter etter forvaltningsnivået, eller en M-kant),
  med hjemmel som over;
- **tagg** eller **navneform-binding** for aktøren i loven eller i en forskrift med hjemmel i den.

Lovene identifiseres med dato og nummer (`lov/ÅÅÅÅ-MM-DD-N`), både fra Sikts `nummer` og fra vår ELI. Om en lov i en lovliste er gjeldende, er
avgjort med Lovdatas katalog over gjeldende lover (`lovdata_katalog_oppforinger`, 758 lover). Alle 758 ligger i korpuset.

Skriptene og rådataene ligger i arbeidsmappen, ikke i repoet. Juristrunden står i `docs/juristrunde-37-forvaltningsdatabasen.json`.

## 3. Tallene (2026-12-08)

**Aktørene.**

| | Antall |
|---|---:|
| Statlige aktører prøvd | 237 |
| Koblet entydig | 145 (123 på orgnr, 22 på eksakt navn) |
| Finnes ikke i Forvaltningsdatabasen (verken orgnr eller navn) | 79 |
| Tvetydig, ingen kobling | 13 (7 flere enheter med samme orgnr, 2 med samme navn, 4 eksakt navn med annet orgnr) |
| Kommuner og fylkeskommuner, ikke prøvd (databasen har dem ikke) | 371 |

Av de 145 har 92 en lovliste i Forvaltningsdatabasen, 62 har koblinger hos oss, og 21 har begge. Lovlisten er tom for alle de 34 departementene
vi koblet. Blant de tvetydige er Lotteri- og stiftelsestilsynet (to enheter med samme navn og orgnr: 26611, aktiv, og 34599, nedlagt 2012) og
Statped (hovedkontoret og etaten har samme orgnr).

**Lovkoblingene** (par aktør–lov for de 145 aktørene).

| | Par | Merknad |
|---|---:|---|
| I Forvaltningsdatabasen | 1 172 | |
| Hos oss | 756 | |
| **I begge** | **13** | 9 med kobling direkte i loven, 4 bare via en forskrift etter loven. 8 aktører |
| **Bare i Forvaltningsdatabasen** | **1 159** | |
| – loven er ikke gjeldende | 363 | 117 lover, 67 aktører. For eksempel viltloven 1981, kommuneloven 1992 og opplæringslova 1998 |
| – endringslov | 30 | Lover som bare endrer andre lover |
| – gjeldende lov i korpuset, ingen kobling hos oss | 766 | 237 lover, 85 aktører. **Kandidater til hull** (§6) |
| – av dem: navnet står i loven | 509 | 351 av dem er statsforvaltere, der loven sier «statsforvalteren» |
| **Bare hos oss** | **743** | |
| – ressort (departementet forvalter loven) | 645 | Forvaltningsdatabasen har ingen lover på departementene |
| – strukturkant | 78 | |
| – via klasse | 19 | For eksempel barnehageloven og folkehelseloven for statsforvalterne |
| – navneform-binding | 1 | |

**Kildetyper Forvaltningsdatabasen ikke har** (hele basen, gjeldende og ikke avvist):
- **Forskrifter:** 1 920 av 3 177 strukturkanter (60 %) og 1 239 av 1 816 tagger på aktører (68 %) har hjemmel i en forskrift. De 241 gjeldende
  lovene i lovlistene har 3 439 forskrifter i korpuset.
- **Kommunal sektor:** 371 kommuner og fylkeskommuner. 167 kanter (utenom inndeling og ansvarsområde) gjelder dem eller klassene deres, 150 av
  dem klassen kommune.
- **Delegeringsreglement:** 3 kanter har hjemmel i Stavanger kommunes delegeringsreglement.
- **Andre kilder utenfor korpus:** 778 kanter har kilde i et register (730), en kongelig resolusjon (21), vedtekter (20), nettsider (6) eller
  forarbeider (1), med merking av om kilden er primær eller sekundær.

**Detaljnivå.** Forvaltningsdatabasen kobler enhet til lov, og ikke noe mer. Av våre 3 177 kanter har
- 2 366 en paragraf og 1 683 et ledd (eId);
- 502 en kompetansetype (K: klage, vedtak, normgivning, tilsyn, sanksjon og andre);
- 2 312 en kunnskapsstatus (tekstfunn 813, eksternt dokumentert 735, normalisering 585, uavklart 78, fortolkning 56, avledet 45);
- 1 621 en vurdering av et menneske (godkjent eller faglig vurdert), mens 1 556 er forslag.

**Det tallene sier.** Overlappet er lite, men ikke fordi kildene er uenige. De dekker ulike ting:
- Forvaltningsdatabasen er bred og grov: mange lover per etat, uten paragraf, og med opphevede lover og endringslover (393 av 1 172 par).
- DigRett er smal og dyp: strukturkantene har i dag hjemmel i 97 rettskilder, men ned på ledd, med type og status.
- Der begge har noe, er de enige om loven. Vi fant ingen kobling hos oss som lovlisten motsier.

## 4. Fem eksempler

1. **Barnehageloven og Utdanningsdirektoratet.** Forvaltningsdatabasen (enhet 56100) har to lover på direktoratet: opplæringslova fra 1998, som
   er opphevet, og privatskolelova. Barnehageloven står ikke der. Hos oss har Utdanningsdirektoratet K tilsyn etter barnehageloven § 56 første
   ledd (tilsyn med private barnehager, tekstfunn, faglig vurdert) og en K klage etter forvaltningsloven § 28 for direktoratets vedtak etter
   § 56 (fortolkning). Aktøren selv er et maskinelt forslag fra KI-aktørsveipet (docs/33 §5.23).
2. **Stavanger kommune.** Finnes ikke i Forvaltningsdatabasen, som ikke har kommuner. Hos oss har Stavanger kommune to kanter med hjemmel i
   delegeringsreglementet: G har organ (den særskilte klagenemnda, § 2-1 bokstav c nr. 9) og K klage (§ 4-9 bokstav a). Som medlem av klassen
   kommune får den kantene etter barnehageloven, blant annet kompetansen til å treffe vedtak og oppgaven å sørge for barnehageplasser. Det er
   kjeden i demoen (`nettside/kjeden/`).
3. **Helsedirektoratet.** Her overlapper vi. Begge har folketrygdloven, spesialisthelsetjenesteloven og helse- og omsorgstjenesteloven.
   Forvaltningsdatabasen sier bare at lovene er registrert på enheten. Hos oss har koblingene paragraf og kanttype, og under de tre lovene ligger
   155, 54 og 40 forskrifter i korpuset. 23 lover står bare i lovlisten: blant dem smittevernloven og helsepersonelloven, som er gjeldende og
   ikke koblet hos oss, og transplantasjonsloven fra 1973 og helseregisterloven fra 2001, som ikke er gjeldende.
4. **Lotteri- og stiftelsestilsynet** (prosjekteierens eksempel, enhet 26611). Lovlisten har 11 lover. Fem er ikke gjeldende (totalisatorloven,
   arvelova 1972, pengespilloven 1992, lotteriloven 1995 og innsamlingsregisterloven), to er endringslover, og fire er gjeldende hovedlover.
   Pengespilloven fra 2022 står ikke der. Databasen har to enheter med samme navn og orgnr, så etter §24 kobler vi ikke aktøren.
5. **Kunnskapsdepartementet og statsforvalterne.** Lovlisten er tom for departementet. Hos oss har det 20 gjeldende ressortkanter
   (F forvaltning, blant dem barnehageloven). Hver statsforvalter har 58 eller 59 lover i Forvaltningsdatabasen, men ikke barnehageloven. Hos oss
   har klassen statsforvalter kompetanse etter barnehageloven (klage, tilsyn og vedtak).

## 5. Hvorfor DigRett utvider

| Det DigRett har | Hvorfor |
|---|---|
| Forskrifter | 60 % av kantene og 68 % av taggene har hjemmel i en forskrift. Mye myndighet er delegert eller presisert der |
| Kommunal sektor | Kommunene yter de fleste tjenestene til innbyggerne. Uten dem stopper kjeden fra lov til tjeneste før den kommer fram |
| Andre rettskilder | Delegeringsreglementer, instrukser og vedtekter avgjør hvem som faktisk har myndigheten |
| Plassen i teksten | Paragraf og ledd gjør koblingen kontrollerbar, og den kan finnes igjen når loven endres |
| Kompetansetype | «Registrert på enheten» skiller ikke klageinstans fra tilsynsorgan eller fra den som bare skal informeres |
| Hjemmel per kobling | Hver kant har sin egen hjemmel. Forvaltningsdatabasen er aldri hjemmel |
| KI-sporet med målt presisjon | Forslag fra maskinen er merket, og presisjonen er målt for hver regel |
| Tid og identitet | Opphevede lover og nedlagte aktører er skilt fra gjeldende |

## 6. Lovlisten som KI-forslag: juristrunden

**Forslaget.** For de 766 parene der loven er gjeldende og ligger i korpuset, men vi ikke har noen kobling: «Aktøren har en rettslig rolle etter
denne loven, direkte i loven eller i en forskrift med hjemmel i den, som DigRett skal modellere.» Forslaget gir aldri en kant med
Forvaltningsdatabasen som hjemmel. Kanten må ha hjemmel i teksten.

**Utvalget.** 24 kort, trukket tilfeldig og stratifisert: 12 der navnet står i loven (A) og 12 der det ikke gjør det (B), med to statsforvaltere
i hver gruppe (ulike lover). Utvalget ble trukket før de to tvetydige aktørene i §3 ble tatt ut, og ingen av dem er med. Juristagenten (en KI,
ikke en menneskelig jurist) fikk kortene uten modellererens begrunnelser (`.claude/agents/jurist-utfordrer.md`, CLAUDE.md §23).

**Presisjon** (holder / (holder + holder ikke), Wilson 95 %):

| Gruppe | Holder | Presisjon |
|---|---|---|
| A: navnet står i loven | 12 av 12 | 1,00 (0,76–1,00) |
| B: navnet står ikke i loven | 4 av 12 | 0,33 (0,14–0,61) |
| Alle | 16 av 24 | 0,67 (0,47–0,82) |

I gruppe B var bevisene på kortet (treff i forskrifter etter loven) riktige og nok bare i 1 av 12. De tre andre som holdt, fant juristen selv,
under andre navn eller generiske betegnelser. Kortene og svarene ligger i `docs/juristrunde-37-forvaltningsdatabasen.json`.

**Det juristen fant:**
- **I gruppe A tilfører lovlisten lite.** Et vanlig navnesøk i korpuset finner de samme rollene, og bare 1 av de 23 lovene på kortene har noen
  strukturkant hos oss. Hullet er at lovene ikke er konvertert, ikke at akkurat disse parene mangler.
- **Bevisene i gruppe B var ofte feil:** forskrifter med flere hjemmelslover (treffet gjaldt en annen lov), endringsforskrifter, delegeringer
  som er opphevet, men står som gjeldende i korpuset, og treff der aktøren bare mottar en privat parts plikt.
- **Navneformene var for smale:** nynorsk, tidligere navn («Oljedirektoratet», «fylkesmannen») og generiske betegnelser
  («tilsynsmyndigheten», «skattemyndighetene», «Føretaksregisteret») avgjorde.
- **En enhet er ikke et organ:** Kriminalomsorgsetaten er ikke direktoratet, og Skatteetaten er ikke Skattedirektoratet.
- **Statsforvaltere:** kompetansen hører hjemme på klassen. Klassen har 36 kanter, men ingen av de ti embetene har en M-kant til den. Denne
  analysen har lagt dem i klassen ut fra forvaltningsnivået.
- **Mange roller er perifere,** som å informere eller bli konsultert. Forslaget bør si kanttype og om aktøren er avsender eller motpart.

**Svar fra modellereren:** alle punktene er akseptert. **Ingen uenighet står igjen**, så det ble ingen runde 2.

**Forslag til prosjekteieren (ikke bygget):**
1. Bruk lovlisten som et **prioriteringssignal** i køen for konvertering, ikke som et forslag i seg selv: «etaten X har lov Y i
   Forvaltningsdatabasen, og vi har ingen kanter i loven». 237 gjeldende lover har slike par.
2. Lag KI-forslag bare når korpuset har en tekst der aktøren, eller en betegnelse som er løst til aktøren, har en rolle. Filtre:
   - hjemmelsstatus og oppheving, også for delegeringer;
   - ingen rene endringsvedtak, merknader eller veiledning;
   - en forskrift med flere hjemmelslover teller bare for den delen som bygger på loven;
   - ingen treff der aktøren bare mottar en privat parts plikt;
   - bredere navneformer: nynorsk, tidligere navn og standardreglene for generiske omtaler;
   - statsforvaltere til klassen;
   - avklart identitet mellom enhet og organ.
3. Merk forslaget med en egen `oppdagelses_kilde` for lovlisten og med Sikts sitering som ekstern dokumentasjon, aldri som hjemmel.
4. Lovlistene lagres ikke. Skal de lagres, bør det ene spørsmålet til Sikt sendes først (§1).

## 7. Hvordan DigRett bruker Forvaltningsdatabasen

Etter CLAUDE.md §24 (prosjekteierens avgjørelse 2026-12-07, utdypet 2026-12-08):
- **Verifisering:** ved opprettelse, nedlegging, sammenslåing, deling, navnebytte og flytting sjekkes navnet der.
- **Ekstern dokumentasjon:** et funn kan få kunnskapsstatus `eksternt_dokumentert` med kilde utenfor korpus.
- **Å finne vedtaket:** dato og endringstype brukes til å finne vedtaket i korpuset.
- **Aldri hjemmel:** databasen har ikke de rettslige kildene, bare data om dem. Vedtaket avgjør identiteten.
- **Sitering:** alle svar har Sikts faste sitering.
- **Forslag:** lovlisten som prioriteringssignal og som grunnlag for filtrerte KI-forslag (§6). Ikke bygget.

## 8. Det som ikke er sjekket

- Hvordan Sikt velger lovene på en enhet, og når listene sist ble oppdatert. Sidene sier det ikke.
- Lovlistene for de 79 aktørene som ikke finnes, og for de 13 tvetydige.
- Om lister for nedlagte enheter (for eksempel 34599) har andre lover enn den aktive enheten.
- De 766 kandidatene. Bare 24 er vurdert, av en juristagent og ikke av en menneskelig jurist.
- Juristen fant at to delegeringer etter oreigningslova (kgl.res. 2003 nr. 348 og 794) står som gjeldende i korpuset, men er opphevet fra
  1. juni 2026. Det er en egen feil i hjemmelsstatusen og er ikke undersøkt videre her.

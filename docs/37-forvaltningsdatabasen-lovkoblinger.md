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
  analysen har lagt dem i klassen ut fra forvaltningsnivået. [Bygget, §9 punkt 2]
- **Mange roller er perifere,** som å informere eller bli konsultert. Forslaget bør si kanttype og om aktøren er avsender eller motpart.

**Svar fra modellereren:** alle punktene er akseptert. **Ingen uenighet står igjen**, så det ble ingen runde 2.

**Forslag til prosjekteieren** (punkt 1 er bygget etter prosjekteierens avgjørelse 2026-12-08, se §9; resten er ikke bygget):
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
- **Prioritering:** lovlisten rangerer lovene KI-sveipene bør analysere først (§9 punkt 1, vedlegget). Den lager ingen forslag.
- **Forslag:** lovlisten som grunnlag for filtrerte KI-forslag (§6 punkt 2). Ikke bygget.

## 8. Det som ikke er sjekket

- Hvordan Sikt velger lovene på en enhet, og når listene sist ble oppdatert. Sidene sier det ikke.
- Lovlistene for de 79 aktørene som ikke finnes, og for de 13 tvetydige.
- Om lister for nedlagte enheter (for eksempel 34599) har andre lover enn den aktive enheten.
- De 766 kandidatene. Bare 24 er vurdert, av en juristagent og ikke av en menneskelig jurist.
- ~~Juristen fant at to delegeringer etter oreigningslova (kgl.res. 2003 nr. 348 og 794) står som gjeldende i korpuset, men er opphevet fra
  1. juni 2026. Det er en egen feil i hjemmelsstatusen og er ikke undersøkt videre her.~~ [Undersøkt og rettet, §9 punkt 3]

## 9. Prosjekteierens avgjørelse 2026-12-08: tre oppfølgere

Bygget i PR-en «Forvaltningsdatabasen: prioritering, statsforvalterne i klassen og oreigningslova». Kaldsjekket i kopien `regelide_fdbopp`
(pg_dump av delt `regelide` 2026-12-08, API på 5387). Ingenting er skrevet til den delte basen.

**1. Lovlisten som prioritering, ikke som forslag.** `GET /api/ki-sporet/prioritering[?topp=N]` (`KiPrioriteringTjeneste`) rangerer gjeldende
lover i korpuset der en koblet statlig aktør står i lovlisten i Forvaltningsdatabasen, navnet står i loven, og DigRett ikke har noen kobling
(de fem kanalene i §2). Rangert etter antall slike aktører, så antall ledd navnene står i.
- **Lager ingenting:** ingen forslag, kanter eller tagger. Ingenting fra Sikt lagres; svarene caches i prosessen i 24 timer. Første kall gjør
  om lag 1 000 åpne oppslag med minst 300 ms mellomrom og tar ca. 5 minutter. Svaret har Sikts faste sitering.
- **Bare der navnet står i loven** (gruppe A i §6, 12 av 12). Navneformene er aktørens egne (også utgåtte), registernavnet og, for et medlem av
  en klasse, de generiske navneformene som begynner med klassens term («statsforvalteren»). Søket er en delstreng i gjeldende ledd som ikke er
  opphevet eller merknad. Nynorske former som ikke er registrert («statsforvaltaren»), finnes ikke, og en delstreng kan treffe et vanlig ord
  («arbeidsretten» i rettshjelploven). Lista er et signal for rekkefølgen, ikke et funn.
- **Tallene i kopien** stemmer med §3: 237 aktører prøvd, 145 koblet, 1 172 par i lovlistene, 766 gjeldende uten kobling. Av dem har **425 par**
  navnet i loven (§3 sa 509; forskjellen er de nynorske statsforvalterformene som analysen søkte i tillegg). De gir **129 lover**.
- ~~**Statsforvalterne dominerer:** 271 av de 425 parene er statsforvaltere, og 11 lover har bare dem. De ti embetene teller som ti aktører, selv
  om kompetansen hører hjemme på klassen (§6). Om de skal telle som én, er et spørsmål til prosjekteieren.~~
- **[Endret, prosjekteierens avgjørelse 2026-12-08] Statsforvalterembetene teller som én aktør,** klassen «statsforvalter». Parene for embetene i
  klassen (forvaltningsnivået «statsforvalter» eller en M-kant til klassen) slås sammen per lov (`KiPrioriteringTjeneste.SlaSammenKlasse`).
  Klassens ledd er leddene der minst ett embete er nevnt, ikke summen, og embetene står i `medlemmer`. `parMedNavnetILoven` teller fortsatt
  hvert embete (425); `parEtterKlasse` teller klassen som én (182). Kaldsjekket i kopien `regelide_test` 2026-12-10 (API på 5387): 129 lover
  som før, 28 av dem med klassen, 11 med bare klassen. Klassen har 10 embeter i 27 lover og 1 i markaloven (Statsforvalteren i Østfold, Buskerud,
  Oslo og Akershus). Topp 10 er nå lover med flere ulike statlige aktører: smittevernloven, konkursloven og serveringsloven øverst, og
  folketrygdloven, tobakksskadeloven, helseforskningsloven, aksjeloven, folkehelseloven, forurensningsloven og pasient- og
  brukerrettighetsloven etter. Ekteskapsloven, helse- og omsorgstjenesteloven og gravplassloven, som var i toppen fordi ti embeter telte, har
  falt ned. Se vedlegget.

**2. Statsforvalterne i klassen.** `POST /api/ki-sporet/statsforvalter-klasse[?skriv=true]` (`StatsforvalterKlasseTjeneste`) skriver M `medlem_av`
fra hvert embete med forvaltningsnivået «statsforvalter» til klassen koden peker på (`kodeliste_koder.klasse_begrep_id`). Klassen har ingen
medlemsregel, så kanten manglet ikke bare i en visning: `KompetanseViaKlasseTjeneste` leser bare registrerte M-kanter, og ingen embete fikk
klassens kompetanse. Se docs/33 §5.23.3. I kopien: tørrkjøring 10 nye, skriving 10, ny kjøring 0 (10 «finnes»). Statsforvalteren i Vestfold
og Telemark får 28 kompetanser via klassen (15 fortolkning, 13 uavklart), før 0.

**3. Oreigningslova.** Kgl.res. 21. mars 2003 nr. 348 og 27. juni 2003 nr. 794 står som gjeldende i korpuset, men oreigningsforskrifta
(FOR-2026-05-22-870) § 10 andre ledd opphever dem fra 1. juni 2026: «Frå same tid blir desse forskriftene og delegeringane oppheva:» med
vedtakene i punkt 19 og 20. Begge står i forskriftens «Endrer»-felt. Opphevingen er altså dokumentert i korpuset, i en forskrift kunngjort i
Lovtidend; Lovdatas data for de to LTI-vedtakene sa fortsatt «Gjeldende» da de ble hentet 2026-10-23. **Hvorfor R8 ikke så det:**
- R8 kjøres bare på kilder med et funn i maskinregelen for utgåtte aktører, og de to vedtakene har ingen;
- formelen i noden over var passiv nynorsk («blir … oppheva:»). Ingen regel leste den, så heller ikke R8, R3, R9 eller hjemmelsstatusen.

Rettet i docs/33 §5.15 (formelen) og med `POST /api/kildefeil/opphevet-av-annen-kilde?dokumentId=…[&skriv=true]` (R8 for oppgitte kilder,
`OpphevetKildeTjeneste`). I kopien gikk begge til kildefeilkøen med beviset; en ny kjøring ga 0 nye. Samme paragraf opphever også
**LTI/forskrift/2001-04-06-389** (punkt 18) og **LTI/forskrift/2012-06-15-524** (punkt 21), som også står som gjeldende. Tørrkjøringen gir
bevis for dem, men de er ikke skrevet, fordi avgjørelsen gjaldt de to.

## 10. Prosjekteierens avgjørelse 2026-12-08: KI-sveip på de prioriterte lovene

**Avgjørelsen.** KI-sveipene kjøres på lovene som lovlisten (§6, forslag 1) peker ut som viktigst: gruppen «navnet står i loven, men DigRett har
ingen kobling», der juristen målte 12 av 12. Alt skrives som `maskinelt_foreslatt` og vises i KI-sporet med målt presisjon. Ingen skal godkjenne
for hånd. Lovlisten er bare prioriteringen, aldri hjemmel.

### 10.1 Utvalget

Rangert som `KiPrioriteringTjeneste` (grenen fdb-oppfolging): flest koblede aktører med navnet i loven og uten kobling hos oss, så flest ledd
med navnet. [Merk 2026-12-10] Rangene her er fra rangeringen der hvert statsforvalterembete telte som en aktør. I lista der klassen teller
som én (§9 punkt 1, vedlegget 2026-12-10), er smittevernloven 1, konkursloven 2, serveringsloven 3, ekteskapsloven 15 og barnelova 68. Barnehageloven og de fem fasitlovene er tatt ut (godt dekket). Lista og aktørene står i
`data/fasit/strukturmodell/ki-sveip-prioriterte/utvalg.json`, med Sikts sitering.

| Valgt | Rang | Aktører i lovlisten | Med navnet i loven | Ledd med navnet | Kanter før |
|---|---:|---:|---:|---:|---:|
| Smittevernloven | 1 | 16 | 14 | 127 | 0 |
| Serveringsloven | 2 | 14 | 13 | 16 | 0 |
| Konkursloven | 4 | 14 | 12 | 16 | 0 |
| Ekteskapsloven | 5 | 12 | 11 | 251 | 1 |
| Barnelova | 6 | 13 | 11 | 99 | 0 |

Rang 3 er domstolloven (fasitlov). Ti av aktørene i hver lov er statsforvaltere.

### 10.2 Hva som kjøres

`POST /api/ki-sporet/prioriterte-lover` (`KiSveipPrioriterteTjeneste`). Tørrkjøring er standard: alt kjøres i én transaksjon som rulles tilbake.
`?skriv=true` skriver. Idempotent. For loven og hver gjeldende forskrift med loven som **eneste** hjemmelslov:
- strukturforslag fra mønsterlaget og KI-laget med lasteren fra pilotene (docs/33 §5.3), med aktørklassifiseringen, de generiske navneformene
  med standardregler og bindinger, ordsperrene og taggingen lasteren gjør (§5.7, §5.10, §5.19, #385 AC3);
- hjemmelsstatus (#472) og funnreglene «hjemmel opphevet» og «utgått aktør», avgrenset til de samme kildene; tjenestene er kalt uendret;
- KI-aktørsveipet (docs/33 §5.23) avgrenset til kildene, **alltid som tørrkjøring**.

**Tilpasninger** (der et sveip manglet noe):
- **Forskrifter med flere hjemmelslover er ikke med** (§6: de teller bare for den delen som bygger på loven, og den delen kan ikke avgjøres uten
  å gjette). 47 er utelatt, blant dem petroleumsforskriftene under smittevernloven. `?flereHjemmelslover=true` tar dem med.
- **KI-utdataene er lagret** (`ki-sveip-prioriterte/ki-utdata/`, 51 kilder). KI er ikke deterministisk, så kjøringen leser det som ble målt.
  Et lagret utsagn lastes bare når eId-en finnes og sitatet står ordrett i den gjeldende noden. `?kiKall=true` kaller KI for kilder uten fil.
- **Egen oppdagelseskilde for KI:** `ki:<modell>:prioriterte-lover`, så KI-sporet viser målingen av akkurat disse forslagene (lengste prefiks).
- **Avgrenset KI-aktørsveip skriver aldri, og kjører ikke rettingene og tilbaketrekkingen.** Et avgrenset sveip ser ikke alle kildene reglene
  bygger på: avgrenset til barnelova ga det C1 for «Skattedirektoratet», mens hele korpuset gir E8 (docs/33 §5.23). Tilbaketrekkingen ville
  dessuten trukket B2-aktører fra andre lover. Nye aktører kommer bare fra sveipet over hele korpuset.

### 10.3 Kjøringen i testkopien (`regelide_test`, 2026-12-10)

Kaldkjørt først 2026-12-08 i kopien `regelide_kisveip2`, der KI-utdataene ble laget. Den kopien forsvant da disken ble full (CLAUDE.md §25).
Kjørt på nytt 2026-12-10 i `regelide_test` (pg_dump av delt `regelide` etter #549/#550, API på 5387):
- KI-aktørsveipet over hele korpuset, tørt: tom `skrivinger`.
- `prioriterte-lover` tørt: **de samme tallene som 2026-12-08**, lov for lov og lag for lag.
- `?skriv=true`: de samme tallene som tørrkjøringen. Én gang til: 0 nye kanter, 0 nye tagger, 0 nye funn.

Rapportene står i `ki-sveip-prioriterte/kaldkjoring.json` og målingen i `maling-etter.txt` (`maling.sql`, bare lesing).


| Lov | Kilder (utelatt) | Nye aktører | K | P | R | F | T | Sum (mønster/KI) | Nye tagger | Hull: utsagn ikke lastet | Koblet i lovlisten før → etter |
|---|---|---:|---:|---:|---:|---:|---:|---|---:|---|---|
| Smittevernloven | 17 (28) | 0 | 91 | 4 | 3 | 8 | 0 | 106 (44/62) | 67 | 99 (95 aktøren ikke i katalogen) | 0/16 → 14/16 (0,88) |
| Serveringsloven | 2 (0) | 0 | 21 | 1 | 0 | 0 | 0 | 22 (8/14) | 0 | 11 (10) | 0/14 → 10/14 (0,71) |
| Konkursloven | 4 (4) | 0 | 22 | 2 | 0 | 0 | 0 | 24 (19/5) | 17 | 240 (219) | 0/14 → 3/14 (0,21) |
| Ekteskapsloven | 12 (10) | 0 | 17 | 1 | 2 | 2 | 1 | 23 (4/19) | 10 | 110 (77, og 21 «departementet» uten binding) | 0/12 → 10/12 (0,83) |
| Barnelova | 16 (5) | 0 | 34 | 2 | 2 | 3 | 0 | 41 (18/23) | 16 | 211 (185) | 0/13 → 1/13 (0,08) |
| **Sum** | 51 (47) | **0** | 185 | 10 | 7 | 13 | 1 | **216 (93/123)** | **110** | 671 | **0/69 → 38/69 (0,55)** |


- **Nye aktører: 0.** KI-aktørsveipet over hele korpuset er alt kjørt i delt base (docs/33 §5.23). Avgrenset til lovene gir det b = 0 i alle fem.
- **Koblingene som kom (38 av 69):**
  - Smittevernloven: Folkehelseinstituttet, Helsedirektoratet, Mattilsynet og Statens helsetilsyn (kant og tagg).
  - Konkursloven: Finanstilsynet, Norges Bank og Registerenheten i Brønnøysund (bare tagg).
  - Barnelova: Arbeids- og velferdsetaten (kant og tagg).
  - De ti statsforvalterne i smittevernloven, serveringsloven og ekteskapsloven, via klassen (10.6).

  Ingen av dem er kvalitetssikret.
- **Hullene** er mest aktører KI finner, men katalogen ikke har:
  - «retten», «tingretten», «bostyreren», «bidragsfogden» og «folkeregistermyndigheten»;
  - eldre navn: «Justisdepartementet», «fylkesmannens» og «Nærings- og handelsdepartementet».

  I ekteskapsloven gir standardregelen ikke svar for «departementet», så 21 utsagn står uten binding. Lasteren la 208 navnekandidater i køen.
- **Generiske navneformer og ordsperrer:** statsråd-, regjeringen- og staten-sveipene er alt kjørt i delt base; tørrkjøringen over korpuset
  ga bare `finnes`. Ordsperren stoppet 0 forekomster i lovene.
- **Hjemmelsstatus og funn:** 83 hjemmelsrader (80 aktiv, 2 opphevet i ekteskapsloven, 1 ukjent), 0 nye funn (de 2 utgått aktør-funnene fantes).

### 10.4 Måling (juristrunde 1, 2026-12-10)

Juristagenten (en KI, CLAUDE.md §23) vurderte 70 kort, 14 per lov, stratifisert på kategori og lag (`utvalg_jurist.py`). Resultatet står i
`ki-sveip-prioriterte/runde1/` (`utfordringer.json`, `sammendrag.md`). Utvalget er ikke vektet mot populasjonen.

| Lag | Riktig | Feil | Usikker | Presisjon (Wilson 95 %) |
|---|---:|---:|---:|---|
| KI (`ki:<modell>:prioriterte-lover`) | 20 | 14 | 0 | **0,59** (0,42–0,74) |
| Mønster | 35 | 1 | 0 | 0,97 (mest normgivningshjemler) |
| Sum | 55 | 15 | 0 | 0,79 |

**Registeret:** KI-målingen står i `data/fasit/presisjon.json` som `ki-sveip-prioriterte-lover`. Mønstertallet står bare her, fordi mønstrene
har sine målinger per mønster.

**Feilene i KI-laget** gjelder type eller kategori, ikke aktøren:
- K vedtak der det er innhenting, normgivning eller beslutning: 6 av 10 K vedtak er feil.
- Partsadgang lest som ankeinstans (ekteskapsloven § 30 a, barnelova § 29 b). Se #355.
- Gjennomført delegering lest som K delegering.
- Ett feil pliktsubjekt: mottakeren av rapporten.

**Uenigheten** (juristen sier feil, forslaget står som maskinelt forslag) står med begge argumentene i `runde1/utfordringer.json` (`argument` og
`motargument`). De fire med høy alvorsgrad er p10, p52, p54 og p67.

### 10.5 Kjøreplan mot delt base

#549/#550 er flettet og kjørt. Rekkefølgen er prøvd i `regelide_test` 2026-12-10:
1. `POST /api/ki-sporet/aktorsveip` (tørr). Forventet: tom `skrivinger`. Skriv ikke hvis den ikke er tom.
2. `POST /api/ki-sporet/prioriterte-lover` (tørr). Sammenlign med `kaldkjoring.json` (`torr`). Avvik betyr at basen eller teksten er endret.
3. `POST /api/ki-sporet/prioriterte-lover?skriv=true`, og så én gang til: den andre skal gi 0 nye.
4. `maling.sql` mot delt base. Forventet 38 av 69.

### 10.6 Hvorfor statsforvalterne ikke fikk kobling 2026-12-08

**Det var målingen, ikke sveipet.** Kantene til klassen ble skrevet begge gangene (tallene er de samme lag for lag). I `regelide_test` er det 23 kanter på klassen statsforvalter i lovene og forskriftene,
med «statsforvalteren» løst med standardregelen (docs/33 §5.10). `maling.sql` regner et embete som koblet via klassen når det er medlem av
klassen. To feil gjorde at medlemskapet ikke ble funnet 2026-12-08:
1. **Feil kode i `maling.sql`.** Spørringen så etter kodelisten `forvaltningsniva`, men den heter `KL-FORVALTNINGSNIVA`, så veien via
   forvaltningsnivået ga aldri treff. Rettet.
2. **Medlemskapet manglet i basen.** Klassen har ingen medlemsregel, og M-kantene fra embetene til klassen kom først med #547 (§9 punkt 2).
   Kopien fra 2026-12-08 hadde dem ikke.

Etter rettingen gir den gamle tellingen og den nye det samme (38 av 69).

**Det som gjenstår:**
- **Barnelova og konkursloven får fortsatt ingen statsforvalter.** Barnelova bruker den nynorske formen «statsforvaltaren», som ikke er en
  registrert generisk navneform. KI-utsagnene ble derfor «aktøren ikke i katalogen». Konkursloven har bare ett utsagn med statsforvalteren
  (§ 85 nr. 8, statsforvalteren som mottaker av en plikt), og det ble ikke lastet.
- **«fylkesmannens» og «statsforvalterens»** (genitiv) i ekteskapsloven og forskriftene er heller ikke løst.

**Åpent:** om «retten»/«tingretten» og «departementet» i ekteskapsloven skal løses med standardregler eller bindinger. Navneformene er avgjort
i 10.7.

### 10.7 Prosjekteierens avgjørelse 2026-12-10

**1. Partsadgang: juristen har rett** (p52 ekteskapsloven § 30 a og p67 barnelova § 29 b, i tråd med #355). En rett til å anke for å ivareta
offentlige interesser er en partsadgang, og den gjør ikke aktøren til ankeinstans. Ankeadgangen hører til regellaget.
- **De to kantene i delt base** avvises med `POST /api/strukturkanter/{id}/avvis`. Hovedøkta kjører det.
  - p52: `39f7788c-6b21-4b7e-9ba6-227abcbace41`
  - p67: `39e35080-07a0-41d3-959e-8e538f58c021`

  En avvist kant foreslås ikke på nytt (#374).
- **Lasteren** laster ikke lenger et KI-forslag om K overprøving når sitatet gir aktøren en partsadgang. Årsaken er
  `ki_partsadgang_er_ikke_ankeinstans`, og regelen er `Partsadgang.Gjelder` i PR-en «KI-laget gjør ikke partsadgang om til ankeinstans».
  - Den treffer bare sterke tegn: «erklære anke», «rett til … å anke», «begjære/krevje gjenåpning» og «(i)vareta offentlige interesser».
  - «Partene kan anke til lagmannsretten» treffes ikke, fordi lagmannsretten der kan være riktig lest som ankeinstans.
  - Mønsterlaget berøres ikke.

**2. Navneformene for statsforvalteren.**
- «statsforvaltaren», «statsforvalterens» og «statsforvaltarens» er generiske navneformer med standardregelen «Klassen statsforvalter».
- «fylkesmannens» peker til **den historiske klassen fylkesmann**.
  - Klassen fantes ikke i basen. Den skrives som forslag, gyldig til og med 31. desember 2020.
  - Hjemmelen er kgl.res. 18. desember 2020 nr. 2867 punkt 1 (navnebyttet, også den nynorske formen) og punkt 4 (fra 1. januar 2021).
  - Svaret får en merknad om navnebyttet.
- Sperren for et navngitt embete gjelder nå også «Statsforvaltaren i …» og, for «fylkesmannens», «Fylkesmannen i …».
- Endepunktet er `POST /api/navneformer/generiske/statsforvalter-former[?skriv=true]`. Tørrkjøring er standard, og alt nytt er
  `manuelt_foreslatt`, som «fylkeskommunen» (#470).
- **Ikke med:** «fylkesmannen» (187 noder i 88 kilder, docs/33 §5.10) var ikke med i avgjørelsen og har fortsatt ingen regel.

## 11. Aktive statlige virksomheter: komplett aktørbilde (prosjekteierens avgjørelse 2026-12-08)

*Status: flettet (#557). Kaldkjørt 2026-12-10 gjennom endepunktet i testkopien `regelide_test` (pg_dump av delt `regelide`, API på 5387,
CLAUDE.md §25), og kopien er slettet. Kjørt mot den delte basen 2026-12-10 (§11.6). Juristrunden er gjort 2026-12-10 (§11.8).*

**Avgjørelsen.** Prosjekteieren besluttet 2026-12-08 å bruke Forvaltningsdatabasen til å gjøre aktørbildet komplett for aktive statlige
virksomheter: forvaltningsorganer, direktorater, tilsyn og etater under departementene. Interne avdelinger og seksjoner i departementene og
historiske enheter er ikke med i denne runden. Alt skrives som maskinelle forslag i KI-sporet (docs/33 §5.23). Databasen er aldri hjemmel
(CLAUDE.md §24).

### 11.1 Steg 1: lista kan hentes med åpne oppslag

Ja. Siden «Lag tabell» (`https://forvaltningsdatabasen.sikt.no/tabell`, prosjekteierens tips) sier selv at samme uttak finnes i API-et på
`/api/v1/tabell`, og endepunktet har ingen sikkerhetskrav i OpenAPI-beskrivelsen. Ett kall uten token gir alle enheter som er aktive på en dato:

`GET /api/v1/tabell?y=2026&m=12&d=8&t=<tilknytningsform>…&g=0&g=10&g=11&g=20b&g=20c&g=21&v=1&v=2&v=3&v=4&v=41&v=7&v=8`

Variablene er langt og kort navn (1, 2), tilknytningsform (3), grunnenhet (4), orgnr (41) og overordnet departement (7, 8). Svaret 2026-12-08
hadde 1 370 rader. Kodelistene står i `/api/v1/enheter/koder`. Det åpne endepunktet `/api/v1/enheter/eval/enheter-per-grunnenhet` ga det samme
utvalget (1 382 rader, også Stortingets organer), og orgnr var like for alle 328 nasjonale enheter, etater og hovedkontor i begge. Tabellen har
ikke nærmeste overordnede enhet. Den hentes med `/api/v1/enheter/{id}` for etater og hovedkontor (92 kall), med cache og minst 300 ms mellom
kallene. Bulkuttrekkene som krever token, trengs ikke, og det er ikke skrevet noen henvendelse om token.

### 11.2 Steg 2: utvalget

Reglene (`FdbStatligeRegler.Velg`, tallene fra uttaket 2026-12-08):

| Regel | Hva | Antall |
|---|---|---:|
| U1 | Med: nasjonal organisasjon (grunnenhet 0) som er forvaltningsorgan (tilknytningsform 20, 21, 31, 32, 33) | 107 |
| U2 | Med: etat (grunnenhet 10), forvaltningsorgan, med departementet som nærmeste overordnede | 43 |
| U3 | Hovedkontoret (grunnenhet 11) slås sammen med etaten sin: én virksomhet med begge enhetene og alle orgnr | 42 |
| X1 | Utelatt: gruppe (20) eller enhet i etat eller gruppe (21): regionledd, avdelinger og grupper | 1 042 |
| X2 | Utelatt: etat under en annen enhet enn departementet | 7 |
| X3 | Utelatt: hovedkontor for en enhet som ikke er med | 0 |
| P1 | Til prosjekteieren: selskap (41–46) og kirkelig rettssubjekt (47) | 66 |
| P2 | Til prosjekteieren: statstilknyttet stiftelse (50, 51) | 61 |
| P3 | Til prosjekteieren: finansieringsinstitusjon (35) | 2 |

Utvalget er altså **150 virksomheter**. Departementene og Stortingets organer (Riksrevisjonen, Sivilombudet, NIM, EOS-utvalget) er ikke i
uttaket. Departementsinterne avdelinger og seksjoner hentes ikke i det hele tatt.

**Eksempler.**
- *Med:* Statistisk sentralbyrå, Konkurransetilsynet og Norges handelshøyskole (U1); Skatteetaten med Skattedirektoratet, Statens vegvesen med
  Vegdirektoratet og Utdanningsdirektoratet med hovedkontoret (U2 og U3).
- *Utelatt:* Skattekontor, Tollvesenet fagdivisjoner og NAV Agder (X1); Hæren, Sjøforsvaret, Luftforsvaret, Heimevernet og Cyberforsvaret,
  som ligger under Forsvarets militære organisasjon (X2).
- *Utelatt, men egne virksomheter:* statsforvalterne, lagmannsrettene, Høgskulen på Vestlandet og Forsvarets høgskole er enheter i en
  gruppe (grunnenhet 21) og faller under X1. Tingrettene står ikke enkeltvis i uttaket, bare som gruppen «Tingretter». Regelen er prosjekteierens («grunnenhet nasjonal/etat/hovedkontor»). Det er et modellvalg om
  de skal med (§11.6).

**Etat og hovedkontor.** En etat og hovedkontoret er to enheter med hvert sitt orgnr (Skatteetaten 974761076 og Skattedirektoratet 996250318),
men én virksomhet. Avstemmingen bruker begge enhetenes navn og orgnr, og koblingen får begge id-ene. Om aktøren hos oss er etaten eller
direktoratet, avgjøres ikke her (juristens merknad i §6: Skatteetaten er ikke Skattedirektoratet).

### 11.3 Steg 3: avstemmingen mot katalogen

Hver virksomhet i utvalget får ett av tre utfall (`FdbStatligeRegler.Avstem`, regeltekstene står i svaret fra endepunktet):

- **a, finnes:** nøyaktig én aktør hos oss har et av virksomhetens orgnr (A1), eller nøyaktig én aktør uten orgnr har navnet eller kortnavnet som
  registernavn eller gjeldende navneform (A2). Da kobles aktøren til enheten.
- **b, mangler:** ingen treff hos oss, og nøyaktig ett av orgnrene er en aktiv hovedenhet i Enhetsregisteret (B1). Da opprettes aktøren.
- **c, tvetydig:** samme orgnr hos en annen enhet i uttaket (C1), flere aktører med orgnr (C2), samme navn hos oss med et annet orgnr (C3), navnet
  treffer flere (C4), nedlagt hos oss (C5), samme aktør truffet av flere enheter (C6), ingen aktiv hovedenhet i Enhetsregisteret (C7), flere aktive
  hovedenheter (C8) eller Enhetsregisteret svarer ikke (C9). Da skrives ingenting. Lista går til prosjekteieren.

Kommuner, fylkeskommuner, avviste aktører og aktører som er erstattet av en annen, er ikke med i katalogen det avstemmes mot.

**Kaldkjøringen 2026-12-10** (uttaket hadde 1 370 rader, 150 virksomheter i utvalget): **77 a** (76 på orgnr, 1 på navn: Nasjonalbiblioteket),
**63 b** og **10 c**:

| Enhet i Forvaltningsdatabasen | Regel | Hvorfor tvetydig |
|---|---|---|
| Forbrukerrådet | C3 | FORBRUKERRÅDET hos oss har orgnr 871033382, databasen 974705834 |
| Integrerings- og mangfoldsdirektoratet | C3 | samme navn hos oss, orgnr 987879696 mot 987880562 |
| Maritim pensjonskasse | C3 | samme navn hos oss, orgnr 940415683 mot 974707055 |
| Vegtilsynet | C3 | samme navn hos oss, orgnr 917928010 mot 997871588 |
| Domstolsetaten | C3 | hovedkontorets navn (DOMSTOLADMINISTRASJONEN), annet orgnr enn etaten og hovedkontoret |
| Politi- og lensmannsetaten | C3 | hovedkontorets navn (POLITIDIREKTORATET), annet orgnr enn etaten og hovedkontoret |
| Den høyere påtalemyndighet | C8 | to aktive hovedenheter: DEN HØYERE PÅTALEMYNDIGHET og RIKSADVOKATEN |
| Husleietvistutvalget | C7 | orgnr 982965691 er slettet i Enhetsregisteret (2026-01-19) |
| Samisk videregående skole og reindriftsskole, Kautokeino | C7 | orgnr er ikke en hovedenhet |
| Samisk videregående skole, Karasjok | C7 | orgnr er ikke en hovedenhet |

To av c-ene gjelder etat mot hovedkontor (§11.2). Om aktøren vår er direktoratet eller hele etaten, er et juridisk spørsmål. De fire andre
C3-ene kan være feil orgnr hos oss (en underenhet eller et gammelt nummer) og bør sjekkes mot Enhetsregisteret. b-lista har blant annet
universitetene og høyskolene, Statsbygg, Forsvarsbygg, Meteorologisk institutt, Regjeringsadvokaten, Riksantikvaren, Statens pensjonskasse og
Sysselmesteren på Svalbard. Ingen av de 63 finnes hos oss med et lignende navn (kontrollert med delstreng av navnet).

**Hjemmelsfunn for b-ene:** 9 av 63 har et typet funn i korpuset, og 54 har bare treff der navnet er nevnt, eller ingen treff. De ni: Direktoratet for
romvirksomhet (H3, endring av navn på Norsk Romsenter), Direktoratet for utviklingssamarbeid, Norsk senter for utvekslingssamarbeid, Politiets
sikkerhetstjeneste og Regjeringsadvokaten (H1, instruksen), Hovedredningssentralen og Norsk kulturminnefond, Sekretariatet (H2), Statens
pensjonskasse (H1 og H2) og Sysselmesteren på Svalbard (H1, H2 og H3).

**Det som ble skrevet i kopien** (alt `maskinelt_foreslatt`, `monster:fdb-statlige`):

| Hva | Antall |
|---|---:|
| Nye aktører | 63 |
| Navneformer (52 tekstfunn, 11 eksternt dokumentert) | 63 |
| R `administrativt_underordnet` til departementet (alle 63 fant departementet) | 63 |
| Koblinger i `virksomhet_eksterne_referanser` (103 orgnr, 2 navn, 74 ny; etat og hovedkontor hver for seg) | 179 |
| Eksisterende aktører endret | 0 (77 får bare en kobling) |

Kunnskapsdepartementet fikk flest (22), så Justis- og beredskapsdepartementet (7) og Kultur- og likestillingsdepartementet (6). Andre kjøring
skrev **0**: de 63 nye ble a (A1 på orgnr), og de 10 c-ene står uendret.

### 11.4 Steg 4: hva som skrives

Alt er `maskinelt_foreslatt` med `oppdagelses_kilde = monster:fdb-statlige`, og hvert ledd har Sikts sitering.

- **a:** koblingen fra aktøren til enheten i den nye tabellen `virksomhet_eksterne_referanser` (kilde `forvaltningsdatabasen`, enhetens id,
  navn, lenke, koblingsregel `orgnr` eller `navn`, sitering). Har etaten et hovedkontor, kobles begge enhetene. Koblingen er ekstern
  dokumentasjon. Den endrer ikke aktøren.
- **b:** aktøren med registernavnet fra Enhetsregisteret rått (#158), organisasjonsform og sektorkode, ikke noe forvaltningsnivå (docs/20 §7.2).
  En gjeldende navneform med Forvaltningsdatabasens navn: som tekstfunn når navnet står ordrett i korpuset (lov foran forskrift), ellers eksternt
  dokumentert. R `administrativt_underordnet` til departementet, eksternt dokumentert, men bare når departementet er nøyaktig én aktiv aktør
  hos oss. Til slutt koblingen (koblingsregel `ny`).
- **Hjemmelen for at aktøren finnes** skrives ikke. For hver b søkes navnet i gjeldende tekst i korpuset, og treffene får en type etter ordlyden
  (`FdbStatligeRegler.Hjemmelstype`): H1 instruks (tittelen har «instruks» og navnet), H2 oppretting («oppretter/opprettes …» eller «NAVN er et
  … organ/direktorat/tilsyn …»), H3 navnevedtak («endres … til «NAVN»», «skal hete», «nytt navn»), ellers «nevnt». Typen er et funn som en
  jurist skal vurdere. Den er ingen fastslått hjemmel. Svaret viser opptil tolv funn med utdrag per aktør, og «hjemmel ikke funnet i korpuset»
  når det ikke er noen.
- **c:** ingenting.

Kjøringen er idempotent. En enhet som er koblet, kobles ikke på nytt. En b fra forrige kjøring blir en a på orgnr. En enhet som alt er koblet til
en annen aktør, rapporteres under «ikke gjort».

### 11.5 Den andre veien

Statlige aktører hos oss som ingen virksomhet i utvalget treffer, listes med kategori: nedlagt hos oss, tvetydig (c), departement (de er ikke i
uttaket), aktiv i Forvaltningsdatabasen, men utenfor utvalget (med regelen som utelot enheten, for eksempel X1 for en statsforvalter), eller ikke i
uttaket i det hele tatt (nedlagt, organ uten egen enhet eller med et annet navn). Kaldkjøringen fant 159 før skrivingen: 76 ikke i uttaket,
30 utenfor utvalget, 30 nedlagt hos oss, 17 departementer og 6 tvetydige. Lista er grunnlaget for å rydde
katalogen. Ingenting skrives for den.

### 11.6 Prosjekteierens avgjørelse 2026-12-10

1. **Selskaper, stiftelser og finansieringsinstitusjoner** (P1–P3, 129 enheter, blant dem Statkraft, Equinor og Norges Bank): **bare de en lov
   nevner** blir med. De legges ikke inn i bulk. En enhet blir aktør når korpuset nevner den med navn. Det skjer via aktørsveipet, og
   Forvaltningsdatabasen brukes da til å verifisere.
2. **Enheter i gruppe** (grunnenhet 21), som statsforvalterne, lagmannsrettene, Høgskulen på Vestlandet og Forsvarets høgskole: **klasse med
   medlemmer**, slik statsforvalterne er modellert (docs/20). Bygget, §11.10.
3. **Etat og hovedkontor** (Skatteetaten og Skattedirektoratet, Domstolsetaten og Domstoladministrasjonen, politiet og Politidirektoratet):
   **begge blir aktører, med en kobling** der direktoratet leder etaten. Hvilken av dem en lov kobles til, avgjøres av vedtaket (§6). Bygget, §11.11.
4. **De ti c-ene** (§11.3) er ikke avgjort. De går til juristrunden. [Juristrunden 2026-12-10 har forslag for hver, §11.8. Rettingene er bygget etter organiseringen i
   Forvaltningsdatabasen, §11.9 og §11.11.]

Kjørt mot den delte basen 2026-12-10: 63 nye aktører, 63 navneformer, 63 R-kanter (`administrativt_underordnet`) og 179 koblinger i
`virksomhet_eksterne_referanser`, alle som `maskinelt_foreslatt`. Ingen eksisterende aktør er endret. En ny kjøring skrev 0.

### 11.7 Det som gjenstår

- ~~**Klasser for enheter i gruppe** og **koblingen mellom etat og direktorat** (§11.6 punkt 2 og 3).~~ Bygget 2026-12-10, §11.10 og
  §11.11. Kjøringen mot den delte basen står i §11.12.
- ~~**Juristrunden** på b-ene med hjemmelsfunn og på c-ene.~~ Gjort 2026-12-10, §11.8. Rettingene er bygget (§11.11) og kjøres etter §11.12.
- **Visning i appen** av koblingene i `virksomhet_eksterne_referanser`. Den er ikke bygget.

**Kode.** `src/RegelIde.Data/ForvaltningsdatabaseStatlige.cs` (reglene og tjenesten), `ForvaltningsdatabaseKlient.TabellAsync` og
`GrunndataAsync`, tabellen `virksomhet_eksterne_referanser` (migrasjonen `VirksomhetEksterneReferanser`), endepunktet i `Program.cs`. Testene:
`FdbStatligeReglerTests` (reglene, uten base) og `ForvaltningsdatabaseStatligeTjenesteTests` (tørrkjøring, skriving og ny kjøring mot embedded
Postgres med falskt Sikt og falskt Enhetsregister).

### 11.8 Juristrunden (2026-12-10)

Juristagenten (ki-jurist, CLAUDE.md §23) vurderte i to runder det som ble skrevet til den delte basen: alle 9 nye aktører med typet hjemmelsfunn
(H), de 10 c-ene (C) og 15 av de 54 nye aktørene uten typet funn (S, tilfeldig trukket). Basen ble bare lest. Kortene, svarene og tallene ligger i
`data/fasit/strukturmodell/fdb-statlige-jurist/` (`sammendrag.md` har alt i klart språk, med ID-ene for rettingene).

| Del | Riktig / n | Presisjon (Wilson 95 %) |
|---|---|---|
| Aktøren og R-kanten til departementet (H og S, to ledd per aktør) | 48/48 | 1,00 (0,93–1,00) |
| Hjemmelsfunnene (funngruppe er et gjeldende grunnlag av oppgitt type) | 9/19, 3 usikre | 0,47 (0,27–0,68) |
| c-ene som var riktig holdt tilbake | 6/10 | 0,60 (0,31–0,83) |

Presisjonsregisteret har tallet for aktøren og R-kanten under `fdb-statlige` (nøklene `monster:fdb-statlige` på `virksomheter` og
`strukturkanter`). Navneformene er ikke med i tallet: to av 24 var feil (Norsk kulturminnefond fikk sekretariatets navn, og UiT fikk bindestrek
for tankestrek), og to har hjemmel i en opphevet instruks.

**Det juristen fant:**
- **Ingen av de 24 nye aktørene i utvalget er feil identifisert eller lagt under feil departement.**
- **Hjemmelsfunnene er svake.** Fire er opphevede instrukser som korpuset har som Gjeldende (Norad 2004 og 2013, Instruks for
  redningstjenesten 2013, Norec 2018). Seks har feil type: samarbeids- og oppgaveinstrukser tatt som instruks for aktøren, og «opprette» om en
  konto eller verneområder. Typene mangler «lov om NAVN», «vedtekter for NAVN» og «organiseres … under navnet».
- **C01–C04 kunne vært koblet.** Orgnr i Forvaltningsdatabasen er en underenhet, og hovedenheten er orgnr til aktøren hos oss. Orgnr hos oss er
  riktig alle fire steder, og det samme gjelder Domstoladministrasjonen og Politidirektoratet. Regelforslag A3: koble når underenhetens
  hovedenhet er orgnr til nøyaktig én aktør med samme navn (ikke bygget).
- **Fire aktører mangler i katalogen:** Riksadvokaten (88 ledd), Husleietvistutvalget (husleieloven § 12-5, nå uten eget orgnr) og de to samiske
  videregående skolene (opplæringsforskrifta § 4-15). Politiet (etaten) mangler også.
- **R-kanten kan ofte få hjemmel i korpuset** i stedet for eksternt dokumentert, for minst åtte aktører.

**Forslag for de ti c-ene:** koble til eksisterende aktør (Forbrukerrådet, IMDi, Maritim pensjonskasse, Vegtilsynet); etat og direktorat med
kobling (Politiet og Politidirektoratet; Den høyere påtalemyndighet og Riksadvokaten); domstolene som aktør uten R til departementet og med en
kobling «administreres av» Domstoladministrasjonen; og nye aktører uten orgnr for Husleietvistutvalget og de to samiske skolene.

**Til prosjekteieren.** Juristen og modellereren er enige om alt. Ett punkt er et unntak fra ordlyden i §11.6 punkt 3: for domstolene skal
koblingen si at Domstoladministrasjonen *administrerer* domstolene (domstolloven § 33), ikke at den *leder* dem, og domstolene får ingen R til
departementet. Det trengs en ny R-type (for eksempel `administreres_av`), som ikke er bygget. [Prosjekteieren besluttet 2026-12-10 at organiseringen i
Forvaltningsdatabasen avgjør. Domstolene får derfor `ledes_av` som de andre etatene, §11.9.]

### 11.9 Organiseringen i Forvaltningsdatabasen (prosjekteierens avgjørelse 2026-12-10)

**Føringen.** Prosjekteieren svarte 2026-12-10 på spørsmålene om Domstolsetaten og de samiske skolene: «se organisering i
forvaltningsdatabasen, da ser du sammenhengene. du må sjekke at vi har samsvar med den.» Det er nå prinsippet. De organisatoriske relasjonene
følger organiseringen i Forvaltningsdatabasen, ikke vår eller juristens vurdering. Det gjelder overordnet og underordnet enhet, tilknytningsform og
grupper. Loven avgjør bare kompetansen. Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24), så alt herfra er eksternt dokumentert
(register, sekundær) og `maskinelt_foreslatt`, med Sikts sitering: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen.
Hentet 10. desember 2026, fra https://forvaltningsdatabasen.sikt.no/.

**Fra organiseringen til kanter.** Hver enhet mappes ut fra sin nærmeste overordnede (`parentId` i `/api/v1/enheter/{id}`):

| I Forvaltningsdatabasen | Hos oss |
|---|---|
| Etat (10) eller nasjonal enhet (0) under departementet | R `administrativt_underordnet` departementet |
| Nasjonal enhet (0) under en annen enhet | R `administrativt_underordnet` aktøren den enheten er koblet til (Husleietvistutvalget under Husbanken) |
| Hovedkontor (11) i en etat | G `del_av` etaten (docs/33 §4.3: `enhet_i`) og R `ledes_av` fra etaten (§11.6 punkt 3) |
| Enhet (21) i en gruppe (20) | M `medlem_av` klassen (§11.10) og R `administrativt_underordnet` gruppens overordnede |
| Enhet (21) i en etat | G `del_av` etaten, når enheten alt er en aktør hos oss (D1) |

Den overordnede er departementet (på navn) eller aktøren den overordnede enheten er koblet til i `virksomhet_eksterne_referanser`
(`FdbSkriving.OverordnetAktorAsync`). Finnes den ikke som én aktør, skrives ingenting, og det står i svaret. Har aktøren alt en
`administrativt_underordnet`-kant til en annen aktør, skrives ingen ny: eksisterende kanter flyttes ikke.

**Det organiseringen viste for punktene i §11.6:**

- **Domstolsetaten og Domstoladministrasjonen.** Domstolsetaten er en etat (tilknytningsform 33) under Justis- og beredskapsdepartementet.
  Domstoladministrasjonen er hovedkontoret i etaten, og gruppen Lagmannsrettene står under Domstoladministrasjonen. Det er samme form som for
  politiet (Politidirektoratet er hovedkontoret i Politi- og lensmannsetaten, og gruppene for distriktene og særorganene står under direktoratet).
  Domstolene får derfor `ledes_av` som de andre etatene, og ingen ny R-type. Juristens forslag i §11.8 («administreres av», ingen R til
  departementet) er ikke fulgt. Det står som et spørsmål i §11.12.
- **De statlige høgskolene.** Gruppen «Statlige høgskoler» (55001) står under Kunnskapsdepartementet og har tilknytningsform 31. Klassen følger
  gruppen: de fire medlemmene, med R `administrativt_underordnet` Kunnskapsdepartementet.
- **Forsvarets høgskole** er en enhet (21) i etaten Forsvarets militære organisasjon (56989), ikke i en gruppe. Den får derfor ingen klasse, men
  G `del_av` FORSVARET, som enheten 56989 er koblet til.
- **De 26 parene som sto som én aktør** (E5 i første runde). Forvaltningsdatabasen har etaten og hovedkontoret som to enheter med hvert sitt
  orgnr, men i Enhetsregisteret er hovedkontoret en underenhet av etaten, og hos oss var de én aktør. Parene deles nå når navnene skiller dem
  (E7 og E8, `ForvaltningsdatabaseEtatHovedkontorTjeneste.Deling`). Navnene avgjør hvilken side som blir ny aktør, for lovene og navneformene
  knytter seg til aktøren vi har. Har aktøren etatens navn, blir hovedkontoret ny aktør. Har den hovedkontorets navn, blir etaten ny aktør.
  Parene deles ikke når Forvaltningsdatabasen gir begge samme navn (Miljødirektoratet, Statsbygg, Utlendingsdirektoratet og andre), når
  hovedkontoret heter «… hovedkontor(et)» eller «… sentralt», eller når aktørens navn er ingen av dem (KONFLIKTRÅDET mot «Konfliktrådene»).
- **Termen på klassene** er gruppens navn i Forvaltningsdatabasen.

### 11.10 Enheter i gruppe som klasse (prosjekteierens avgjørelse 2026-12-10)

`POST /api/ki-sporet/fdb-grupper`. Tørrkjøring er standard, og `?skriv=true` skriver. Oppdagelseskilden er `monster:fdb-grupper`.

**Gruppene.** En gruppe har grunnenhet 20b (nasjonal gruppe under departement) eller 20c (regional gruppe). Medlemmene er enhetene med
grunnenhet 21 som har gruppen som nærmeste overordnede. Gruppen er med (G1) når den er et forvaltningsorgan og har medlemmer. Den er utelatt
når den ikke har medlemmer i uttaket (GX1, for eksempel Tingretter og Jordskifterettene) eller er selskap, stiftelse eller kirkelig (GP).

**Medlemmene** avstemmes som i §11.3. A3 og C6 er utvidet (§11.11).

**Klassen.**

| Regel | Når | Hva skjer |
|---|---|---|
| K1 | minst to medlemmer er a eller b | klassen lages, b-ene blir aktører, og alle får M `medlem_av` og R `administrativt_underordnet` gruppens overordnede |
| K2 | færre enn to | ingenting |
| K3 | alle aktørene er alt medlem av én klasse | ingenting (statsforvalterne) |
| K4 | termen er tatt av et annet fast begrep | ingenting |
| K5 | klassen finnes fra før (lenken til gruppen) | bare det som mangler |
| K6 | noen av aktørene er alt i en klasse | ingenting, går til prosjekteieren |

Klassen er et fast begrep med kategorien `klasse`. Termen er gruppens navn. Den har ingen hjemmel og er eksternt dokumentert, med gruppens
lenke som kilde utenfor korpus. Hjemmelen legges til ved gjennomgangen.

**Enheter i etat** (D1, D3 og D4). En enhet (21) som har en etat eller et annet ledd enn en gruppe som nærmeste overordnede, og som alt er en
aktør hos oss, får koblingen og G `del_av` den overordnede (D1). Her opprettes ingen nye aktører, fordi de fleste slike enheter er kontorer og
avdelinger. D3: den overordnede er ikke en aktør. D4: enheten og den overordnede er samme aktør.

### 11.11 Etat og hovedkontor, og rettingene fra juristrunden (prosjekteierens avgjørelse 2026-12-10)

**Etat og hovedkontor.** `POST /api/ki-sporet/fdb-etat-hovedkontor`, med oppdagelseskilden `monster:fdb-etat-hovedkontor`. Kanten er R
`ledes_av` fra etaten til hovedkontoret (startsettet, docs/33 §4.3), og hovedkontoret får G `del_av` etaten. Grunnen til at det ikke er en annen
type: `del_av` sier ikke at noen leder, `administrativt_underordnet` brukes mot den overordnede, og `instruksjon` er en kompetanse (K) som krever
hjemmel. En ny etat får R `administrativt_underordnet` departementet.

| Regel | Når | Hva skjer |
|---|---|---|
| E1 | to ulike aktører (a eller b) | b-ene opprettes, begge kobles, og `ledes_av` og `del_av` skrives |
| E2 | etat og hovedkontor har samme orgnr | ingenting |
| E3 | flere hovedkontor | ingenting |
| E4 | en side er c | ingenting, går til prosjekteieren (ingen par etter §11.14) |
| E5 | samme aktør, og navnene skiller dem ikke | [Endret 2026-12-11, §11.14] én aktør, koblet til begge enhetene |
| E6 | `ledes_av` er avvist før | ingenting |
| E7 | samme aktør, aktøren har etatens navn, og hovedkontoret har et eget | hovedkontoret blir ny aktør uten orgnr, så som E1 |
| E8 | samme aktør, aktøren har hovedkontorets navn, og etaten har et eget | etaten blir ny aktør uten orgnr, så som E1 |
| E9 | [Ny 2026-12-11, §11.14] to hovedenheter med samme navn i Enhetsregisteret | siden uten aktør blir ny aktør med sitt orgnr, så som E1 |

Koblingen som `monster:fdb-statlige` ga den andre siden av paret, flyttes til den nye aktøren. Lovkoblingene flyttes ikke, for hvilken aktør en
lov gjelder, avgjøres av vedtaket (§6). Ved neste kjøring er siden som ble delt ut, koblet av denne tjenesten (A0), og paret er E1.

**Avstemmingsreglene** (`FdbIdentitet`) gjelder nå også for de statlige virksomhetene uten hovedkontor (`monster:fdb-statlige`):

- **A3:** orgnr er en underenhet i Enhetsregisteret, og hovedenheten er orgnr til nøyaktig én aktør hos oss. I tillegg må underenhetens navn
  begynne med aktørens registernavn. A3 går foran C3 og C4. Navneregelen hindrer at et namsfogdkontor (underenhet av et politidistrikt) blir
  politidistriktet. Koblingsregelen er `orgnr`.
- **B2:** ingen aktiv hovedenhet eller underenhet i Enhetsregisteret. Aktøren opprettes uten orgnr, med navnet fra Forvaltningsdatabasen.
- **B3:** orgnr er en underenhet av en hovedenhet som verken er en aktør hos oss eller en enhet i Forvaltningsdatabasen. Aktøren opprettes uten
  orgnr.
- **C6** gjelder også når to enheter ville fått samme nye hovedenhet.

For etat og hovedkontor gjelder ikke A3, for der ville etaten blitt direktoratet. Der er det `ForvaltningsdatabaseEtatHovedkontorTjeneste` som
avgjør.

**Rettingene fra juristrunden (§11.8).** Prosjekteieren sa «flett, og bygg rettingene». De er bygget slik:

| Retting | Hvordan | Det organiseringen viste |
|---|---|---|
| De fire navneformene (Norsk kulturminnefond, UiT med tankestrek, Hovedredningssentralen og Norec med gjeldende instruks) | `POST /api/ki-sporet/fdb-juristrettinger`, en fast liste. Termen må stå ordrett i noden, og navneformen blir tekstfunn | – |
| Forbrukerrådet, IMDi, Maritim pensjonskasse, Vegtilsynet (C01–C04) | A3 i `fdb-statlige` | orgnr er underenheter av aktørene hos oss |
| Domstolsetaten, politiet, Den høyere påtalemyndighet og Riksadvokaten (C05–C07) | `fdb-etat-hovedkontor`, E1 | etat og hovedkontor, se §11.9 |
| Husleietvistutvalget (C08) | B2 i `fdb-statlige`, R `administrativt_underordnet` HUSBANKEN | nasjonal enhet under etaten Husbanken, orgnr slettet 2026-01-19 |
| De samiske videregående skolene (C09, C10) | B3 i `fdb-statlige`, R `administrativt_underordnet` Kunnskapsdepartementet | to nasjonale enheter direkte under departementet. Den felles hovedenheten 971578807 (DE SAMISKE VIDEREGÅENDE SKOLER, KARASJOK OG KAUTOKEINO, organisasjonsledd under Kunnskapsdepartementet) er ingen enhet i Forvaltningsdatabasen, så den blir ingen fellesaktør |

R-kantene som kan få hjemmel i korpuset, og kildefeilene i §11.8 er ikke en del av dette.

**Kaldkjøringen i `regelide_test` 2026-12-10.** Rekkefølgen var juristrettingene, `fdb-statlige`, `fdb-etat-hovedkontor` og `fdb-grupper`.
Hver ble kjørt tørt, med `?skriv=true` og en gang til.

| Endepunkt | Tørt | Skrevet | Tredje kjøring |
|---|---|---|---|
| `fdb-juristrettinger` | 4 endringer | 4 navneformer rettet | 0 |
| `fdb-statlige` | 144 a (4 A3), 3 b (B2 og B3), 3 c | 4 koblinger (A3), 3 nye aktører uten orgnr med navneform, R og kobling | 0 skrivinger, 149 a |
| `fdb-etat-hovedkontor` | 42 par: E1 4, E2 6, E4 4, E5 20, E7 4, E8 4 | 13 nye aktører (9 uten orgnr), 12 `ledes_av`, 12 G `del_av`, 7 R `administrativt_underordnet`, 6 koblinger og 9 flyttede koblinger | 0, med E1 12 |
| `fdb-grupper` | K1 4, K2 64, K3 1, D1 2 | 4 klasser, 19 nye aktører, 27 M `medlem_av`, 27 R `administrativt_underordnet`, 29 koblinger og 1 G `del_av` | 0, med K5 4 |

Parene som ble delt:

| Etat | Hovedkontor | Ny aktør |
|---|---|---|
| Arbeids- og velferdsetaten | Arbeids- og velferdsdirektoratet | direktoratet |
| Arbeidstilsynet | Direktoratet for arbeidstilsynet | direktoratet |
| Barneverns- og helsenemnda | Sentralenheten for barneverns- og helsenemnda | sentralenheten |
| Statens vegvesen | Vegdirektoratet | direktoratet |
| Barne-, ungdoms- og familieetaten | Barne-, ungdoms- og familiedirektoratet | etaten |
| Kriminalomsorgsetaten | Kriminalomsorgsdirektoratet | etaten |
| Norges vassdrags- og energiverk | Norges vassdrags- og energidirektorat | etaten |
| Sjøfartsdirektoratet med Skipskontrollen | Sjøfartsdirektoratet | etaten |

De andre E1-parene er Skatteetaten og Skattedirektoratet, Domstolsetaten og Domstoladministrasjonen, Politi- og lensmannsetaten og
Politidirektoratet, og Den høyere påtalemyndighet og Riksadvokaten. Gruppenes medlemmer fikk R til Domstoladministrasjonen (lagmannsrettene),
Politidirektoratet (distriktene og særorganene) og Kunnskapsdepartementet (høgskolene). E4 er Hovedredningssentralen, Kystverket, Norsk institutt
for bioøkonomi og Tolletaten. Der har etat og hovedkontor samme navn, og den ene siden treffer en aktør med et annet orgnr.

### 11.12 Rekkefølgen mot den delte basen og spørsmålene

Kjøres etter flettingen, i denne rekkefølgen, først tørt og så med `?skriv=true`:

1. `fdb-juristrettinger`
2. `fdb-statlige`
3. `fdb-etat-hovedkontor`
4. `fdb-grupper`
5. `POST /api/navneformer/generiske/politidistrikt-former` (§11.13 punkt 3)

Gruppene går etter steg 3, fordi R-kanten til gruppens overordnede krever at Domstoladministrasjonen og Politidirektoratet er koblet (det gjør
steg 3). Steg 5 går sist, fordi det krever klassen fra gruppen «Politi- og lensmannsdistrikter». Så kjøres alle fem en gang til som kontroll.
Da skal de skrive 0.

**Der loven og Forvaltningsdatabasen spriker.** Prosjekteieren avgjorde de tre punktene 2026-12-11 (§11.13):

- **Domstolene.** *Forvaltningsdatabasen:* Domstolsetaten er en etat under Justis- og beredskapsdepartementet, Domstoladministrasjonen er
  hovedkontoret i den, og lagmannsrettene står under Domstoladministrasjonen. Det gir `administrativt_underordnet` departementet, `ledes_av`
  Domstoladministrasjonen, og lagmannsrettene `administrativt_underordnet` Domstoladministrasjonen. *Loven (juristen, §11.8 og
  [juristrunde-37-fdb-grupper-etat.json](juristrunde-37-fdb-grupper-etat.json)):* domstolene er uavhengige (Grl. §§ 91 og 95). Domstoladministrasjonen
  har «den sentrale administrasjonen» (domstolloven § 33), ikke ledelsen, og domstolene står ikke under departementet. Kantene sier noe loven ikke
  sier.
- **Statlige høgskoler.** *Forvaltningsdatabasen:* gruppen har fire medlemmer. *Loven:* universitets- og høyskoleloven bruker «statlige universiteter og
  høyskoler», og Kongen avgjør institusjonskategorien (§ 3-1). En klasse leses distributivt (#418), så bare de fire får det loven sier om
  høyskolene. NHH, Politihøgskolen og Forsvarets høgskole gjør det ikke.
- **Termen «Politi- og lensmannsdistrikter».** *Forvaltningsdatabasen:* gruppen heter så. *Loven:* politiloven § 16 sier «politidistrikt».
  Standardreglene for generiske omtaler (docs/33 §5.10) treffer klassetermen, så lovens ord treffer ikke klassen.

### 11.13 Prosjekteierens avgjørelse 2026-12-11: domstolene, høgskolene og politidistriktene

Prosjekteieren sa ja til å flette og kjøre (#560), med tre avgjørelser om punktene i §11.12. Organiseringen i Forvaltningsdatabasen står.
Myndighet kommer bare fra loven.

1. **Domstolene følger Forvaltningsdatabasen**: R `administrativt_underordnet` Justis- og beredskapsdepartementet, `ledes_av`
   Domstoladministrasjonen og G `del_av` Domstolsetaten, og lagmannsrettene R `administrativt_underordnet` Domstoladministrasjonen og M
   `medlem_av` klassen «Lagmannsrettene». Kantene til og i Domstolsetaten og lagmannsrettene får en merknad i kantens felt `kommentar`
   (`FdbSkriving.Domstolsmerknad`). Merknaden sier at kanten ikke gir departementet eller Domstoladministrasjonen instruksjonsmyndighet over
   domstolene, og viser til Grunnloven § 91 («Statens myndigheter skal sikre en uavhengig administrasjon av domstolene»), § 95 andre ledd og
   domstolloven § 33. Ingen ny kanttype. Det gjelder enhetene i Domstolsetaten (13657) og hovedkontoret Domstoladministrasjonen (13658), og
   gruppene og enhetene under dem (`FdbSkriving.DomstolsmerknadFor`).
2. **Statlige høgskoler**: klassen beholdes som gruppen i Forvaltningsdatabasen. Lovens ord «høyskole», «høyskolene» og «statlige høyskoler» skal
   ikke treffe den. Sjekket 2026-12-11: ingen standardregel har ordene, og den delte basen har ingen navneform med dem. Klassetermen har
   «høgskoler», så lovens «høyskoler» er heller ikke en form som begynner med klassens term (lovlisteprioriteringen,
   `KiPrioriteringTjeneste`). Testen `FdbAvgjorelse20261211Tests` sperrer det: en ny standardregel med «skol» eller «skul» bryter den.
3. **Politiet**: klassen «Politi- og lensmannsdistrikter» får lovens ord som generiske navneformer med standardregelen «Klassen politidistrikt», slik
   statsforvalteren fikk sine (§10.6). Formene er politidistrikt, politidistriktet, politidistrikter, politidistriktene og politidistrikta, og
   genitivene politidistrikts, politidistriktets, politidistrikters, politidistriktenes og politidistriktas. Hjemmelen for ordet er politiloven § 16
   første ledd («Riket inndeles i politidistrikter …»). Klassen finnes på lenken til gruppen 13621, ikke på termen. Navngir kilden et distrikt
   («Oslo politidistrikt», «Sør-Øst politidistrikts»), gir regelen ikke svar, og ordet bindes manuelt. Ord som «Hvert» og «Det» foran
   «politidistrikt» er ikke navn (en lukket liste). Formene skrives av `POST /api/navneformer/generiske/politidistrikt-former`, som forslag
   (`manuelt_foreslatt`), og bare når klassen og § 16 første ledd finnes.

### 11.14 Prosjekteierens avgjørelse 2026-12-11: de fire E4-parene

De fire parene som sto som E4 (§11.11), er avgjort. De er gjort til regler, ikke unntak:

| Regel | Når | Hva skjer | Par |
|---|---|---|---|
| E9 | to hovedenheter med samme navn i Enhetsregisteret: den ene siden er aktøren vår, og den andre har sitt eget aktive orgnr med samme registernavn, som ingen aktør har | siden uten aktør blir ny aktør med sitt orgnr, og paret skrives som E1 (`ledes_av`, G `del_av` og R til departementet for en ny etat). Aktøren som står, får typen fra Forvaltningsdatabasen i navnet | Tolletaten: etaten 55150 (880455702) blir ny aktør «Tolletaten», og aktøren vår (974761343, hovedkontoret 1408) får navneformen «Tolletaten (hovedkontor)» |
| E5 | hovedkontoret er bare en underenhet av etatens aktør i Enhetsregisteret (alle aktive orgnr), eller den ene siden er ingen enhet der (uten orgnr eller bare slettede) og navnet er den andre sidens aktør | én aktør, koblet til begge enhetene i `virksomhet_eksterne_referanser`. Ingen `ledes_av` | Kystverket (974713616 KYSTVERKET ÅLESUND under 874783242; 970237372 slettet 2014), NIBIO (973596438 NIBIO ÅS under 988983837), Hovedredningssentralen (etaten 58068 uten orgnr, hovedkontoret 971390425) |
| D5 | en enhet (21) i en etat eller et hovedkontor som ikke er aktør hos oss, som Enhetsregisteret knytter til den overordnedes aktør (alle orgnr er underenheter av den), og som en gjeldende lov eller forskrift har navnet på | egen aktør, koblet til enheten, med G `del_av` den overordnede. Med orgnr når Enhetsregisteret har én hovedenhet for den, ellers uten. R bare når Forvaltningsdatabasen viser et departement som overordnet (aldri for en enhet i etat) | Brann- og redningsskolen (under DSB), Kriminalomsorgens høgskole og utdanningssenter KRUS (under Kriminalomsorgsdirektoratet), Det nasjonale statsadvokatembetet (under Riksadvokaten). Alle tre bare som underenheter, så uten orgnr |
| D2 | som D5, men korpuset navngir den ikke, og prosjekteieren har bedt om den (`ForvaltningsdatabaseGrupperTjeneste.OrganisatoriskeEnheter`) | organisatorisk enhet (`aktortype organisatorisk_enhet`) uten orgnr, koblet til enheten, med G `del_av` den overordnede og ingen R | Hovedredningssentralen Nord-Norge (13674, 974042754) og Sør-Norge (13675, 974796112; 971513756 slettet 2020) |
| D6 | som D5, men korpuset navngir den ikke, og prosjekteieren har ikke bedt om den | ingen oppføring. Den overordnede aktøren kobles til enheten i `virksomhet_eksterne_referanser`, så organiseringen i Forvaltningsdatabasen står som lenke på den | avdelingene i Bufdir, divisjonene i Forsvarsmateriell, regionene i Forsvarsbygg og de andre (§ nedenfor) |

**Navnene for Tolletaten.** Forvaltningsdatabasen kaller begge «Tolletaten», og Enhetsregisteret kaller begge TOLLETATEN. Typen er grunnenheten i
Forvaltningsdatabasen (10 etat, 11 hovedkontor). Den nye aktøren for etaten får navnet uten type. Aktøren som står, er hovedkontoret, og navneformen
dens blir «Tolletaten (hovedkontor)». Navneformen beholder id-en, så taggene og koblingene som peker på den, står. Ingen lovkobling flyttes (§6).
Registernavnet (TOLLETATEN) er urørt på begge.

**Hele orgnr-listen.** Avstemmingen bruker nå alle orgnr enheten har i Forvaltningsdatabasen (`/api/v1/enheter/{id}`), ikke bare det første i uttaket.
Hovedkontoret til Kystverket har to: 974713616 og 970237372.

**De to sentralene i korpuset.** Ingen gjeldende lov eller forskrift navngir dem. Akuttmedisinforskriften (§§ 4, 14 og 15), forskriften om
meldeplikt ved sjøulykker (§ 4) og vedtaket om departementsstrukturen 2019 har flertallsformen «hovedredningssentralene». Organisasjonsplanen for
redningstjenesten (kgl.res.) har «Hovedredningssentralen, avdeling Nord-Norge» og «avdeling Sør-Norge». De blir derfor organisatoriske enheter
(D2), ikke aktører med R.

**Enheter under et hovedkontor (prosjekteierens avgjørelse 2026-12-11, andre runde).** Den første versjonen av D2 gjorde alle slike enheter til
organisatoriske enheter, og i `regelide_test` traff den 35: avdelingene i Bufdir, divisjonene i Forsvarsmateriell, regionene i Forsvarsbygg,
kontorene til Statsforvalterens fellestjenester, Teknologirådets sekretariat og andre. Prosjekteieren strammet den inn: en enhet under et
hovedkontor blir oppføring bare når korpuset nevner den ved navn (D5, en regel) eller når prosjekteieren har bedt om den (D2, i dag bare de to
redningssentralene). De andre blir ikke oppføringer (D6), men organiseringen holdes som kobling på den overordnede aktøren, så vi fortsatt
samsvarer med Forvaltningsdatabasen. Testen `E4_parene_deles_eller_blir_en_aktor_etter_registeret` viser at en avdeling (som en avdeling i
Bufdir) ikke blir oppføring, men er koblet til den overordnede.

**Kontrollkjøringen i `regelide_test` 2026-12-11** (alle fem stegene i §11.12, tørt, skrevet og en gang til). Endringen fra kaldkjøringen i §11.11:

| Endepunkt | Skrevet | Endring | Andre kjøring |
|---|---|---|---|
| `fdb-juristrettinger` | 4 navneformer | uendret | 0 |
| `fdb-statlige` | 4 koblinger (A3), 3 nye aktører uten orgnr med navneform, R og kobling | uendret | 0 |
| `fdb-etat-hovedkontor` | E1 4, E2 6, E4 0, E5 23, E7 4, E8 4, E9 1. 14 nye aktører, 13 `ledes_av`, 13 G `del_av`, 8 R, 6 koblinger og 10 flyttede, 1 navneform med typen | E4 4 → 0, E5 20 → 23, E9 +1 (Tolletaten) | 0, med E1 13 |
| `fdb-grupper` | 4 klasser, 19 nye aktører, 27 M, 27 R; enheter i etat: D1 4, D2 2 (organisatoriske enheter), D5 3 (nye aktører uten orgnr), D6 34 (koblinger til den overordnede). 70 koblinger og 8 G `del_av` | D1 2 → 4, D2 2, D5 3, D6 34 (kontrollkjøringen etter innstrammingen; den første versjonen av D2 ga 35 organisatoriske enheter) | 0 |
| `politidistrikt-former` | 10 navneformer | ny (§11.13) | 0 |

Merknaden om domstolene (§11.13 punkt 1) står på 15 kanter.

## 12. KI-sveipet for aktører uten hjemmel (oppdraget 2026-12-16)

**Oppdraget.** Prosjekteieren spurte om aktørene nå kan kobles til rettskildene, slik at man ser hva hver aktør er ansvarlig for. Sveipet
kjøres på aktørene som ikke har egen hjemmelskant, over alle gjeldende lover og forskrifter. Alt skrives som `maskinelt_foreslatt` og vises i
KI-sporet med målt presisjon. Forvaltningsdatabasen avgjør organiseringen (§11.9), men er aldri hjemmel.

### 12.1 Målgruppen

`POST /api/ki-sporet/aktorer-uten-hjemmel` (`KiSveipPrioriterteTjeneste.KjorAktorerAsync`, regler i `AktorMalgruppeRegler`). Reglene
prøves i rekkefølge, og første treff avgjør:

| Regel | Utelatt fordi | Antall 2026-12-16 |
|---|---|---:|
| X1 | nedlagt, erstattet eller gyldig til er passert | 31 |
| X2 | organisatorisk enhet: underenheter som bare Forvaltningsdatabasen navngir, får ikke egne kanter (D2, §11.14) | 2 |
| X3 | kommune eller fylkeskommune (kommunale aktører dekkes av klassene og standardreglene) | 371 |
| X4 | har allerede egen hjemmelskant | 94 |
| X5 | medlem (M eller I) av en klasse som har hjemmelskanter, for eksempel helseforetakene | 36 |
| **M1** | **med** | **208** |

Med er blant annet politidistriktene, de statlige høgskolene og Politiets særorgan, fordi klassene deres ikke har hjemmelskanter. Testkommunen
(seed) er med og får naturlig nok ingen treff.

### 12.2 Hva som kjøres

Gjenbruker sveipet fra §10 (samme laster, samme KI-konverterer, samme tørrkjøring i én transaksjon som rulles tilbake):
1. **Korpus:** primære, gjeldende lover og forskrifter (ikke rene endringsvedtak), gjeldende noder som ikke er opphevet eller merknad:
   6 276 kilder og 406 679 ledd.
2. **Navneformsøk først** (`Navneformsok`): ett regulært uttrykk over alle navneformene til aktørene i målgruppen, lengste først, store og små
   bokstaver som skrevet, hele ord, valgfri genitiv-s. Store bokstaver gjelder fordi registernavnet i versaler ellers treffer vanlige ord
   («POLITIET»). 19 959 ledd i 2 666 kilder har treff.
3. **Mønsterlaget** på leddene med treff. Bare utsagn der fra eller til er en aktør i målgruppen, nevnt i det leddet, lastes.
4. **KI-laget på resten:** for de (ledd, aktør)-parene mønsterlaget ikke dekket. Samme avgrensning. Egen oppdagelseskilde
   `ki:<modell>:aktorer-uten-hjemmel`. KI-utdataene er lagret (`ki-sveip-aktorer/ki-utdata/`, 2 503 kilder), og kjøringen leser dem;
   `?kiKall=true` kaller KI for kilder uten fil.
5. Lasteren legger ikke navnekandidater i aktørkøen fra dette sveipet (`navnekandidater: false`): KI-navnene som ikke finnes i katalogen
   (2 506) hører hjemme i KI-aktørsveipet over hele korpuset, ikke her.

**Anslaget før full kjøring:** 2 809 kall, cirka 14,2 M tokens inn og 1,5 M ut, cirka 4,6 € (under grensen på 5 000 kall).
**Faktisk:** 2 827 kall (25 prøvekall, 2 796 i full kjøring, 6 omkjøringer av kilder som feilet), cirka 15,9 M tokens inn og 3,7 M ut,
cirka 5,9 € til listepris (HostYourAI, DeepSeek-V4-Flash). KI svarte lenger enn anslått.

### 12.3 Kjøringen i testkopien (`regelide_test`, 2026-12-16)

pg_dump av delt `regelide` (30 GB ledig på C: før kopien), API på 5387. Kjørt på nytt 2026-12-17 i en ny kopi etter avgjørelsen i §12.5: alle
tallene er de samme, bortsett fra at én mønsterkant (a13) er K i stedet for P. Rapportene står i `ki-sveip-aktorer/kaldkjoring.json`.

| Kjøring | Målgruppe | Nye kanter mønster | Nye kanter KI | Nye tagger | Aktører med kobling |
|---|---:|---:|---:|---:|---|
| Tørr | 208 | 1 755 | 5 651 | 2 396 + 8 846 | 153 av 208 |
| `?skriv=true` | 208 | 1 755 | 5 651 | 2 396 + 8 846 | 153 av 208 |
| `?skriv=true` igjen | 55 | 0 | 0 | 0 | (de 153 er nå X4) |

- **Mønster per kategori:** K 1 605, R 104, F 33, P 13 (kjørt på nytt 2026-12-17 med mønsteret fra §12.5; 2026-12-16 var det K 1 604 og P 14). Flest fra `vedtak-forvaltningsverb`, `vedtak-treffe`, `vedtak-godkjennes-av` og
  `forskrift-naermere-regler`.
- **KI per kategori:** K 4 866, F 427, P 236, R 119, G 2, A 1.
- **Ikke lastet:** 239 mønsterutsagn og 3 123 KI-utsagn, mest fordi den andre aktøren ikke er i katalogen (2 506 i KI-laget), fra-aktøren
  ikke står i teksten (225), typen mangler typekode (194) eller valideringen avviste raden (171).
- **Også skrevet:** 10 navneformforslag og 191 aktørtype-forslag, alle `maskinelt_foreslatt`.
- Alt skrevet har status `maskinelt_foreslatt`. Den andre skrivingen ga 0, så sveipet er idempotent.

### 12.4 Måling (juristrunde 1 og 2, 2026-12-16)

70 kort (30 mønster, 40 KI), trukket per lag. Resultatet står i `ki-sveip-aktorer/runde1/` (`sammendrag.md`, `utfordringer.json`,
`replikk.json`).

| Lag | Riktig | Feil | Usikker | Presisjon (Wilson 95 %) |
|---|---:|---:|---:|---|
| Mønster | 24 | 5 | 1 | **0,80** (0,63–0,90) |
| KI | 25 | 15 | 0 | **0,62** (0,47–0,76) |
| Aktørkoblingen (begge lag) | 70 | 0 | 0 | **1,00** (0,95–1,00) |

**Registeret:** `ki-sveip-aktorer-uten-hjemmel` (KI, nøkkel på oppdagelseskilden) og `ki-sveip-aktorer-uten-hjemmel-monsterlag` (uten nøkkel,
fordi mønstrene har sine målinger per mønster) i `data/fasit/presisjon.json`.

**Feilene** gjelder type, kategori eller motpart, aldri aktøren: gjennomført delegering lest som K delegering, normgivning lest som vedtak,
pålegg som vedtak, partsadgang som vedtak (a53, som p52 og p67 i §10.7) og én instruksjonslinje som ikke står i teksten (a39).

### 12.5 Uenigheten

1. **Kant uten motpart: feil eller ufullstendig?** (a5 statsborgerloven § 27, a23 revisorloven § 15-1, a27 forskrift om kommunal beredskap
   mot akutt forurensning.) Modellereren: aktør, kategori og hjemmel er riktige, og sveipet skal vise ansvaret. Juristen: et tomt motpartfelt
   betyr «ikke angitt i teksten», og her angir teksten motparten. Regnes de som riktige, blir mønsterlaget 27 av 30 (0,90).
2. **Adgang til å inngå avtale** (a13, NTNU). Juristen anbefaler K beslutning, modellereren lastet P avtale. Modellspørsmål.

**Prosjekteierens avgjørelse 2026-12-17:**
- **Sveipet kjøres mot delt base** (flettes og kjøres etter §12.7).
- **Punkt 1: juristen har rett.** En kant uten motpart der teksten angir motparten, teller som feil. Mønsterlaget står på 24 av 30 (0,80).
  Lasteren henter ikke motparten nå. Det er ikke en enkel retting: a5 krever å følge en intern henvisning («vedtak som nevnt i første og
  annet ledd»), a23 en genitiv etter leddnummeret «(3)», og a27 en genitiv inne i objektet («kommunens beredskap»). En motpart som ikke
  finnes i katalogen, gjør dessuten at hele utsagnet ikke lastes, så en slik retting kan koste kanter.
- **Punkt 2: juristen har rett.** «kan inngå avtale» er K beslutning. Mønsteret `plikt-inngaa-avtale` tar nå bare «skal», «bør» og
  «plikter å», og det nye mønsteret `beslutning-kan-inngaa-avtale` gir K beslutningskompetanse for «kan» (kompetanseleksikonet,
  `Monsterkatalog`, test i `KompetanseleksikonTests`). I dette sveipet gjelder det bare a13. Endringen gjelder alle senere mønsterkjøringer;
  eksisterende P avtale-kanter med «kan» i delt base er ikke endret.

### 12.6 Aktørene som fortsatt ikke har kobling (55)

- **21: navnet står ikke i noe gjeldende ledd.** Fire av dem mangler navneform og har bare registernavnet i versaler, som ikke treffer
  løpende tekst: Norsk pasientskadeerstatning, Sametinget, Statens lånekasse for utdanning og Frivillighetsregisternemnda. De tre første er
  nevnt i mange lover. En navneform for hver gir treff ved neste kjøring. De andre 17 er ikke nevnt med navn (for eksempel 22. juli-senteret,
  Sikt, Kulturtanken, Statsforvalterens fellestjenester), eller bare med en annen form (Norges Høyesterett er «Høyesterett» i lovene).
- **26: nevnt, men ingen rolle.** Navnet står i teksten, men verken mønsterlaget eller KI-laget fant en kant der aktøren er fra eller til.
  De fleste er politidistriktene (nevnt i inndelingsforskrifter), høgskoler og museer.
- **8: utsagn, men ingen lastet.** Den andre aktøren er ikke i katalogen (Abortklagenemnda, Godkjenningsnemnda, Meteorologisk institutt),
  valideringen avviste raden (Tolletaten, Oslo og Trøndelag politidistrikt, De nasjonale forskningsetiske komiteene), eller typen mangler
  typekode (Norsk kulturminnefond).

Per aktør står årsaken i `kaldkjoring.json` (`torr.aktorer[].utenKoblingFordi`).

### 12.7 Kjøreplan mot delt base

Etter fletting og omstart av API-et på master. KI-laget leser de lagrede filene, så `kiKall` trengs ikke. Alle kall med `X-Bruker-Id`:
1. `POST /api/ki-sporet/aktorer-uten-hjemmel` (tørr). Forventet: målgruppe 208, 1 755 mønster (K 1 605, P 13) og 5 651 KI nye, 153 av 208
   med kobling.
   Sammenlign med `kaldkjoring.json` (`torr`, kjørt 2026-12-17). Avvik betyr at basen eller teksten er endret; skriv ikke før det er forklart.
2. `POST /api/ki-sporet/aktorer-uten-hjemmel?skriv=true`.
3. `POST /api/ki-sporet/aktorer-uten-hjemmel?skriv=true` én gang til. Forventet: målgruppe 55, 0 nye.
4. Hvis prosjekteieren følger juristen på de høye feilene: avvis de to KI-kantene med `POST /api/strukturkanter/{id}/avvis`. Kant-id-ene i
   kopien gjelder ikke i delt base; finn dem på hjemmelen:
   - a39: hjemmel `https://lovdata.no/eli/lov/1980/06/13/35/nor/§8/ledd-2`, K `instruksjon` fra Justis- og beredskapsdepartementet til
     Innkrevingsmyndigheten;
   - a53: hjemmel `https://lovdata.no/eli/lov/1981/04/08/7/nor/§6/ledd-1`, K `vedtak` fra Arbeids- og velferdsdirektoratet, uten motpart.

   Begge har oppdagelseskilden `ki:deepseek-ai/DeepSeek-V4-Flash:aktorer-uten-hjemmel` og er de eneste KI-kantene fra sveipet på sitt ledd
   (kontrollert i tørrkjøringen 2026-12-17).

## 13. Kommuner og fylkeskommuner nevnt med navn, og aktørlista på nettsiden (oppdraget 2026-12-17)

**Oppdraget.** Prosjekteieren ba om en komplett aktørliste med alle lovkoblinger på nettsiden, med vekt på hvordan det ser ut for en
kommune. Kommunene som er nevnt med navn i lov eller forskrift, skal med, og alle som er medlem av en klasse, skal få vist rettskildene de
får gjennom klassen. Sveipet i §12 holdt kommunene utenfor (X3) fordi klassen «kommune» dekker det loven sier om «kommunen». Det dekker ikke
det som står om akkurat Oslo kommune eller Troms fylkeskommune.

### 13.1 Målgruppen og navnesøket

`POST /api/ki-sporet/kommuner-med-navn` er samme sveip som §12 (`KjorAktorerAsync`, malgruppe `kommuner`), med egen målgruppe og eget
navnesøk:

| Regel | Utelatt fordi | Antall 2026-12-17 |
|---|---|---:|
| X1 | nedlagt, erstattet eller gyldig til er passert | 31 |
| X2 | organisatorisk enhet | 2 |
| X6 | ikke kommune eller fylkeskommune (de er §12) | 338 |
| **K1** | **med** | **371** |

Aktører med egne kanter eller klassemedlemskap er med, i motsetning til §12 (X4 og X5): de arvede kantene sier ikke noe om det som står om
kommunen med navn. Søket bruker **bare egennavnet** (`KommunaleNavneformer.ErEgennavn`): en navneform som begynner med stor bokstav og ender
på et av kommuneordene (kommune, fylkeskommune, herad, og de samiske og kvenske formene suohkan, gielda, tjïelte, komuuni, fylkkasuohkan,
fylhkentjïelte). «Oslo», registernavnet «OSLO KOMMUNE» og det generiske «kommunen» treffer ikke. Genitiv («Bergen kommunes») treffer, som i
§12. Uten dette ville stedsnavnet alene («i Oslo») gitt kanter for kommunen.

Oppdagelseskilden er `ki:<modell>:kommuner-med-navn`, og KI-utdataene står i `data/fasit/strukturmodell/ki-sveip-kommuner/ki-utdata/`.

### 13.2 Kjøringen i testkopien (`regelide_test`, 2026-12-17)

582 ledd i 111 kilder har treff, og 349 av de 371 er nevnt i minst ett ledd. **Anslag:** 123 KI-kall, cirka 0,19 €. **Faktisk:** 123 kall,
685 023 tokens inn og 137 076 ut, cirka 0,25 € til listepris, ingen feil.

| Kjøring | Målgruppe | Nye mønster | Nye KI |
|---|---:|---:|---:|
| Tørr | 371 | 4 (K 3, F 1) | 23 (K 20, P 2, F 1) |
| `?skriv=true` | 371 | 4 | 23 |
| `?skriv=true` igjen | 371 | 0 | 0 |

Ni kommunale aktører fikk egne kanter: Oslo kommune (2 mønster, 3 KI), Troms fylkeskommune (2 og 3), Nordland fylkeskommune (5 KI),
Trøndelag, Rogaland, Finnmark, Vestland og Møre og Romsdal fylkeskommune og Kristiansand kommune. **Ikke lastet** i KI-laget: 12 fordi den
andre aktøren ikke er i katalogen, 8 fordi fra-aktøren ikke står i teksten, 2 avvist av valideringen, 2 medlemskap (sendes ikke), 1 uten
typekode. Rapportene står i `ki-sveip-kommuner/kaldkjoring.json`.

Mange kommuner som er nevnt, får ingen kant, og det er riktig: de står som stedsangivelse (inndelinger, grenser, lister over kommuner i et
område), ikke som den som har kompetansen eller plikten. Kommunene som er nevnt, men nedlagt ved sammenslåing (for eksempel Tysfjord,
Skedsmo, Ski og fylkeskommunene Viken, Hordaland og Sogn og Fjordane), er X1 og får ingen kant.

### 13.3 Navneformene som manglet

Alle 371 har en egennavnform, men åtte kommuner er nevnt i korpuset med et samisk, kvensk eller sørsamisk parallellnavn som ikke var
registrert. De er lagt inn som navneform (`POST /api/virksomhetsbegrep`, `navneformgrunn: parallellnavn`, ikke godkjent):

| Navneform | Kommune |
|---|---|
| Raisi kommune | Nordreisa kommune |
| Omasvuono kommune | Storfjord kommune |
| Kaivuno kommune | Kåfjord kommune |
| Porsanki kommune | Porsanger kommune |
| Guovdageaidnu kommune | Kautokeino kommune |
| Nåavmesjenjaelmie kommune | Namsos kommune |
| Fuossko kommune | Fauske kommune |
| Tråante kommune | Trondheim kommune |

«Voss kommune» og «Ullensvang herad» er ikke lagt inn: kommunene ble slått sammen i 2020, og det er ikke sikkert at teksten mener den nye
kommunen.

### 13.4 Måling (juristrunde 1, 2026-12-17)

Alle 27 kantene er målt (hele populasjonen). Resultatet står i `ki-sveip-kommuner/runde1/`.

| Lag | Riktig | Feil | Presisjon (Wilson 95 %) |
|---|---:|---:|---|
| Mønster | 2 | 2 | **0,50** (0,15–0,85) |
| KI | 20 | 3 | **0,87** (0,68–0,95) |
| Aktørkoblingen (begge lag) | 27 | 0 | **1,00** (0,88–1,00) |

16 av de 23 KI-kortene kommer fra fire ledd i to nesten like akvakulturforskrifter. Uten dem er KI-laget 4 av 7, så den reelle
usikkerheten er større enn intervallet. Ingen av kantene bygger på en ren stedsangivelse. Registeret: `ki-sveip-kommuner-med-navn` og
`ki-sveip-kommuner-med-navn-monsterlag` i `data/fasit/presisjon.json`.

**Uenighet:** ingen. Modellereren aksepterte alle 21 innvendingene. De to høye feilene avvises (§13.6): a11 (Kristiansand kommune *gis*
samtykke, retningen er snudd) og a13 (Oslo kommune *overtar* statens rettigheter ved omklassifisering, det er ikke K beslutning). Ett
modellspørsmål står åpent fra a13: om rettsovergang ved lov skal være R etterfølger.

### 13.5 Aktørlista på nettsiden

`GET /api/aktorer/lovkoblinger` (`AktorLovkoblingTjeneste`) gir alle aktører som ikke er avvist, med:
- **egne koblinger:** gjeldende kanter med hjemmel i lov eller forskrift der aktøren er fra eller til;
- **koblinger via klassen:** veiene til klassene og rollene aktøren er medlem av eller innehar (`KompetanseViaKlasseTjeneste.KlasseveierAsync`,
  samme vei og samme premisser som «Kompetanse via klasse»), og kantene på klassen eller rollen med hjemmel. Medlemskap (M) og rolleinnehav
  (I) arves ikke, og vises som grunnlaget for veien, ikke som arvede koblinger;
- **merket** per kobling (godkjenning, kilde, regel), og presisjonsregisteret for reglene som er brukt.

Avviste kanter er ikke med (filteret i modellen). Kanter med bare kilde utenfor korpus, som Forvaltningsdatabasen, er ikke koblinger; de kan
stå som premiss for et medlemskap. `nettside/tools/eksporter-data.ps1 -BareAktorliste` (steg 9) skriver én fil per aktør og én per klasse
under `nettside/data/aktorer/`, og siden `nettside/aktorer/` viser lista og én aktør om gangen.

**Tall i eksporten 2026-12-17 (testkopien, etter avvisningen av a11 og a13):** 742 aktører, 686 med minst én kobling, 10 389 egne koblinger,
6 klasser og roller med arvede koblinger (kommune 357 medlemmer og 213 koblinger, statsforvalter 10 og 96, fylkeskommune 14 og 16,
helseforetak 32 og 2, regionalt helseforetak 4 og 2, rollen kommunens klageorgan 1 og 2). Alle 371 kommunale aktører har koblinger via
klassen; 30 har egne. Oslo kommune: 4 egne (K 3, F 1, alle maskinelle forslag) og 213 via klassen «kommune», 42 rettskilder. Eksporten er
11,8 MB i 749 filer; den største aktørfilen er cirka 650 kB.

Klasser og roller med hjemmelskanter som ingen aktør når (departementet som rolle, statsråd, reguleringsmyndighet), vises ikke: de mangler
medlemmer eller innehavere i modellen.

### 13.6 Kjøreplan mot delt base

Etter fletting og omstart av API-et på master. KI-laget leser de lagrede filene, så `kiKall` trengs ikke. Alle kall med `X-Bruker-Id`:
1. Legg inn de åtte navneformene i §13.3: `POST /api/virksomhetsbegrep` med `{ "virksomhetId", "term", "skosUrl": null,
   "navneformgrunn": "parallellnavn" }`. Id-ene står i PR-en og er de samme i delt base.
2. `POST /api/ki-sporet/kommuner-med-navn` (tørr). Forventet: målgruppe 371, 4 mønster og 23 KI nye. Sammenlign med `kaldkjoring.json`
   (`torr_med_ki`). Avvik betyr at basen er endret; skriv ikke før det er forklart.
3. `POST /api/ki-sporet/kommuner-med-navn?skriv=true`, så det samme én gang til. Forventet andre gang: 0 nye.
4. Avvis a11 og a13 med `POST /api/strukturkanter/{id}/avvis` og en begrunnelse. Finn id-ene på hjemmelen og oppdagelseskilden
   `ki:deepseek-ai/DeepSeek-V4-Flash:kommuner-med-navn`:
   - a11: hjemmel `https://lovdata.no/eli/forskrift/2016/05/20/508/nor/ledd-2`, K `samtykke` fra Kristiansand kommune;
   - a13: hjemmel `https://lovdata.no/eli/lov/2009/06/19/109/nor/§2/ledd-1`, K `beslutning` fra Oslo kommune til staten.
5. `pwsh nettside/tools/eksporter-data.ps1 -BaseUrl http://localhost:5187 -BrukerId <id> -BareAktorliste`, og sjekk inn
   `nettside/data/aktorer/`.

## 14. «departementet», «retten» og «tingretten» (prosjekteierens avgjørelse 2026-12-18)

Prosjekteierens avgjørelse: «departementet» i en rettskilde skal knyttes til det departementet som menes. «retten» skal knyttes til gruppen av
domstoler, og «tingretten» er en gruppe av tingretter, på samme måte som «kommunen» og «statsforvalteren». Det som ikke kan avgjøres entydig, blir
funn. Ingenting gjettes.

### 14.1 Domstolene som klasser (`POST /api/klasser/domstoler`)

- **Tingretter.** Klassen følger gruppen «Tingretter» (13611) i Forvaltningsdatabasen, under Domstoladministrasjonen. Termen er gruppens navn
  (§11.9). Tingrettene står ikke enkeltvis i databasen. Medlemmene er derfor tingrettene som forskrift 22. januar 2021 nr. 163 om inndelingen av
  rettskretser og lagdømmer navngir i §§ 2–9 (28 i testkopien 2026-12-18). Hvert medlem får M `medlem_av` med hjemmel i leddet (tekstfunn), og
  R `administrativt_underordnet` Domstoladministrasjonen etter organiseringen i Forvaltningsdatabasen, med merknaden om domstolenes uavhengighet
  (§11.13 punkt 1).
- **Lagmannsrettene.** Klassen finnes fra #560. Her kontrolleres bare at de seks lagmannsrettene i forskriften §§ 11–16 er medlemmer.
- **Alminnelige domstoler.** Klassen har hjemmel i domstolloven § 1 første ledd. Medlemmene er Høyesterett (nr. 1), klassen Lagmannsrettene (nr. 2)
  og klassen Tingretter (nr. 3), som klasse i klasse. Særdomstolene i § 2 er ikke med.
- **Navneformene** «tingrett», «tingretten», «tingrettene» med bøyningsformene, «lagmannsrett…» og «retten», «rettens» blir generiske navneformer
  (`manuelt_foreslatt`) med standardregler (`klasse_tingrett`, `klasse_lagmannsrett`, `klasse_alminnelig_domstol`).
  - «retten» betyr klassen Tingretter når loven selv legger behandlingen til tingretten («Det hører under tingretten å avgjøre:», konkursloven
    § 145 første ledd), med den bestemmelsen som premiss. En forskrift arver premisset fra hjemmelsloven (forskrift om bostyrerens
    sikkerhetsstillelse), når alle lovene den har hjemmel i, har det (prosjekteierens avgjørelse 2026-12-19). Ellers betyr det klassen
    alminnelige domstoler.
  - **Instansmerket** (prosjekteierens avgjørelse 2026-12-19): det Høyesterett og lagmannsrettene arver gjennom klassen alminnelige domstoler,
    merkes `generisk_klasse_instans_ikke_bestemt` («arvet fra generisk klasse, instans ikke bestemt»). Feltet heter `Instansmerke` og står på
    `KompetanseViaKlasseTreff` og `Klassevei` (KompetanseViaKlasseTjeneste). Det er satt når veien går til klassen alminnelige domstoler uten å
    gå gjennom klassen Tingretter, ellers null. Det regnes ut ved oppslag og lagres ikke.
  - Sperrer: kilden definerer ordet, kilden navngir en tingrett eller lagmannsrett, eller (for «retten») kilden nevner en særdomstol (lukket
    liste: Arbeidsretten, Trygderetten, jordskifterett, Riksretten, Utmarksdomstolen, konsulrett, krigsrett, overordentlig domstol, voldgiftsrett).
    Forliksrådet og skjønnsretten sperrer ikke.
  - Regelen brukes bare på aktøromtaler fra mønster- og KI-laget. «retten til» (en rettighet) tagges ikke.

### 14.2 «departementet» (`POST /api/navneformer/generiske/departementet-bindinger`)

- For hver gjeldende lov og forskrift der ordet står, gir standardregelen «Ansvarlig departement» (#394) departementet: et vurdert ressortvedtak,
  ellers Lovdatas felt (sekundær kilde), og et utgått navn følges gjennom navnehistorikken.
- Bindingen er `maskinelt_foreslatt`. Med et ressortforslag som stemmer med Lovdata og har hjemmel i korpus, er hjemmelen ressortvedtaket
  (`fortolkning`, `kontekst_system`). Ellers er kilden Lovdata (`register`, `sekundaer`, `eksternt_dokumentert`). Oppslaget bruker bare vurderte
  bindinger, så standardregelen svarer som før til et menneske har vurdert dem (#394: svarene lagres ikke, bindingene er forslag).
- Funn i stedet for binding (`departementet-binding:<ELI>`): `ikke_departement` (Stortingets skattevedtak, Statsministerens kontor),
  `annet_departement_navngitt` (et annet departement er navngitt i et ledd med ordet, typisk delegerings- og ikrafttredelsesforskrifter; et
  gammelt navn på det samme departementet teller ikke), `departementet_saken_horer_under` («vedkommende departement»),
  `del_av_loven` (en del av loven er lagt til et annet departement), `kilden_definerer`, `nedlagt_departement`, `flere_departementer`,
  `kildene_spriker`, `navnet_finnes_ikke` og `ingen_kilde`.
- Et nedlagt departement følges ikke videre langs etterfølgerkantene: kjeden deler seg, og hvem som fikk ansvaret for akkurat denne loven,
  avgjøres av ressortvedtaket.
- Lovspesifikke roller «departementet» (helse- og omsorgstjenesteloven, 29 kanter fra fasit) får I `innehar` fra departementet, så kantene arves.
- «departementet» tagges (generisk navneform) i leddene der det bundne departementet har en kant med hjemmel. En annen tagg på samme sted (rollen i
  helse- og omsorgstjenesteloven) står.
- «Kongen» og «statsråden» bindes ikke: Kongen er en egen aktør, og statsråden er en annen aktør enn departementet.

### 14.3 Måling (testkopien 2026-12-19)

- 1 544 kilder har ordet. 1 317 bindinger og 226 funn: 55 departementet saken hører under («vedkommende departement», «sitt overordnede
  departement»), 52 ikke departement, 45 annet departement navngitt, 36 del av loven, 15 definerer, 11 nedlagt, 7 flere departementer,
  2 spriker, 2 navnet finnes ikke og 1 ingen kilde. Én binding fantes fra før. En ny kjøring gir 0.
- Per departement: Finansdepartementet 197, Justis- og beredskapsdepartementet 139, Helse- og omsorgsdepartementet 136, Nærings- og
  fiskeridepartementet 134, Kunnskapsdepartementet 123, Arbeids- og inkluderingsdepartementet 108, Kultur- og likestillingsdepartementet 74,
  Barne- og familiedepartementet 63, Klima- og miljødepartementet 62, Kommunal- og distriktsdepartementet 59, Landbruks- og matdepartementet 58,
  Energidepartementet 56, Samferdselsdepartementet 55, Digitaliserings- og forvaltningsdepartementet 20, Forsvarsdepartementet 20 og
  Utenriksdepartementet 13. Grunnlag: Lovdata 1 118, ressortvedtak 168, utgått navn i Lovdata 31.
- Presisjon (jurist, nytt tilfeldig utvalg n = 50 etter vernet mot et annet navngitt departement): 45/50 = 90,0 % (Wilson 95 %: 78,6–95,7 %).
  Fire av de fem feilene gjelder «det departementet saken hører under» (sikkerhetsloven, innførsle- og utførslereguleringslova, KOR-forskriften,
  bevilgningsreglementet). Vernet `departementet_saken_horer_under` kom etter målingen. Det tar fire kilder ut av utvalget, én feil og tre
  riktige (42/46 = 91,3 %, bare veiledende).
- Første utvalg (før begge vernene): også 45/50. Tre av feilene var delegeringsforskrifter som navngir et annet departement, og de er nå funn.
- KI-sveipet for prioriterte lover (lagrede utdata) laster 107 nye kanter: 64 i konkursloven, 15 i ekteskapsloven og 3 i forskrift om
  bostyrerens sikkerhetsstillelse til klassen Tingretter, 12 til klassen alminnelige domstoler, resten til andre aktører.
- Presisjon for domstolskantene (jurist, 40 tilfeldig trukne KI-utsagn med «retten» eller «tingretten» som aktør i konkursloven,
  ekteskapsloven og bostyrerforskriften): 36/40 = 90,0 % (Wilson 95 %: 76,9–96,0 %). Feilene: to passive setninger der KI satte inn retten
  for bostyreren, én nekting lest som kompetanse, og ett «retten» som KI gjorde til «tingretten» i ekteskapsloven. Juristen merker også at
  noen ledd selv peker ut tingretten («Skjer oppgjøret ved tingretten»); der er instansmerket strengere enn nødvendig.
- Begge målingene står i data/fasit/presisjon.json (`generisk-departementet-binding`, `generisk-domstolsregel`).
- Ikke gjort (oppfølging): bindinger per paragraf der delegeringsvedtak definerer ordet eller en del av loven er lagt til et annet departement;
  fullstendig navnehistorikk (Kommunal- og regionaldepartementet); Stortingets skattevedtak; «retten» per ledd der leddet selv peker ut
  tingretten.

## 15. Aktørlista, fire krav: tilhørighet, eierskap, arv og «departementet» (oppdraget 2026-12-18)

Prosjekteieren var ikke fornøyd med aktørlista i §13.5. Fire krav: (1) kommunene som er nevnt med navn i sameloven og forskriften om
forvaltningsområdet, skal vises med det de får gjennom gruppene; (2) aktøren skal vise rettskildene den eier; (3) en nedlagt aktørs ansvar skal
føres til aktøren som har det nå, og det som ikke kan føres videre, skal i funnlista; (4) «departementet» i en rettskilde skal vises hos
departementet som menes, og «retten»/«tingretten» som en gruppe, som «kommune».

### 15.1 Hvorfor kommunene i sameloven manglet

Kantene fantes. Forskrift 2005-06-17-657 § 1 første ledd har godkjente medlemskap (M) for de 14 kommunene i språkutviklings-,
språkvitaliserings- og språkstimuleringskommunene, og de tre gruppene er medlem av «forvaltningsområdet for samiske språk». Tre ting skjulte dem:
- **Siden:** en gruppe uten egne kanter sto bare som en liten meta-linje («Også medlem av …»), ikke som en blokk med vei og rettskilder.
- **Modellen:** pliktene i sameloven kapittel 3 (§ 3-1 til § 3-15) står på «forvaltningsområdet» og kommunekategoriene i lovteksten, men ingen kant
  har dem som part. Gruppene har null hjemmelskanter. Aktørlista viser nå hvor gruppen er nevnt med ordet (`Gruppeomtaler`, søk, ikke vurdert),
  merket «Ikke modellert ennå».
- **Navnesveipet** (`/api/ki-sporet/kommuner-med-navn`, §13.1) krever egennavnet «X kommune». § 1 første ledd lister bare navnene
  («Karasjok, Kautokeino, Nesseby og Tana er språkutviklingskommuner»), så sveipet traff ikke. Medlemskap sendes heller ikke til KI-laget.
  Regelen er ikke endret her (det ville kreve en ny måling); medlemskapene finnes, og aktørlista følger dem.

`GET /api/virksomheter/{id}/omrade-tilhorighet` returnerte tidlig uten klasser når aktøren ikke hadde eget territorium. Derfor ble Troms
fylkeskommunes medlemskap (§ 1 annet ledd) aldri vist. Nå følges aktørens egne M-kanter alltid. Finnmark, Nordland og Trøndelag fylkeskommune
er tagget i § 1 annet ledd, men har ikke medlemskapet; det legges inn som manuelle forslag (§15.6).

### 15.2 Tilhørighet

`KompetanseViaKlasseTjeneste.KlasseveierAsync(..., geografi: true)` følger i tillegg til medlemskap (M) og rolleinnehav (I) aktørens
ansvarsområde (A `har_ansvarsomrade`) og områdesammensetningen oppover (O `bestar_av`, fra delen til helheten). Hvert ledd er et premiss og vises.
`Klassevei.Arver` skiller noder aktøren arver kantene fra (klasse, rolle, eller gruppe nådd gjennom medlemskap) fra områder den bare hører til
(kommuneterritoriet, fylket): et område gir ikke kompetanse til aktørene i det. For et område viser lista aktørene med ansvarsområde, sete eller
sogn der (tingretten, statsforvalteren).

### 15.3 Eierskap

`AktorEierskap` gir rettskildene aktøren eier, med fire grunnlag hver for seg: `lokal` (rettskilden er registrert med aktøren som eier),
`ansvarlig_departement` og `fastsatt_av` (Lovdatas felt, metadata, ikke hjemmel) og `forvaltning` (F forvaltning med objekt-ELI,
ressortfordelingen). Navnet kobles som i `VirksomhetOppslagTjeneste`: eksakt navn mot en aktør som lever; for «Fastsatt av» også vurderte
navneformer. Treffer navnet ingen som lever, men nøyaktig én nedlagt aktør, eier den nedlagte rettskilden, og kjeden i §15.4 fører den videre.
Skriver Lovdata selv det nye navnet i parentes («Landbruksdepartementet (nå Landbruks- og matdepartementet)»), brukes navnet i parentesen med
samme regel; det er Lovdatas opplysning, ikke en gjetning (42 færre ukoblede navn i kopien).
Flertydige navn kobles ikke (`ukobledeEiere` i registeret). Eierskap vises som egen seksjon og blandes ikke med kompetansekantene.

### 15.4 Arv fra nedlagte aktører

`Etterfolgerkjeder`: en aktør er nedlagt når livsstatus er nedlagt, «erstattet av» er satt eller gyldigheten er ute. Etterfølgerne er R
`etterfolger`-kantene (fra = den som tar over) og «erstattet av». Forvaltningsdatabasen brukes ikke til å koble (CLAUDE.md §24).
- Én etterfølger som lever: alt følger (`eneste_etterfolger`). Er etterfølgeren selv nedlagt, følges kjeden videre.
- Flere etterfølgere: hver kobling og hvert eierskap går til den ene kandidaten som forvalter rettskilden i dag (Lovdatas felt eller F
  forvaltning, samme verk etter ELI). Ingen eller flere treff: ikke ført videre.
- Ingen etterfølger, eller en etterfølger som er nedlagt uten videre kobling: ikke ført videre.

Bare kompetanse, plikter og oppgaver (K, P, F) og eierskap arves; relasjonene (etterfølgerkanten selv, «underlagt») gjelder den nedlagte
identiteten. Det som ikke føres videre, blir ett funn per nedlagt aktør (`POST /api/aktorer/etterfolgerkjeder`, tørrkjøring som standard,
`skriv=true` lagrer; `uklarhet_hull`/`hull`, `monster:aktorliste-etterfolger`, ekstern nøkkel `aktorliste-etterfolger:<id>`). Funnet har
kandidatene og etterfølgerkantene som koblinger, og Forvaltningsdatabasens «nedlagt til» som ekstern merknad med Sikts sitering.

### 15.5 «departementet», «retten» og «tingretten»

`BundneKanter` leser bindingene; de lages andre steder. For hver kant med et begrep som part (rollen «departementet») prøves de generiske
navneformene med samme term eller bestemt form, og `GeneriskNavneformTjeneste.LosOppAsync` for leddet kanten har hjemmel i. Bare svar som peker
på en aktør (`bundet` eller standardregelen), vises hos aktøren, med pillen «som «departementet»». «Retten» og «tingretten» er klasser (§14).
Kantene på klassene vises hos hver tingrett, lagmannsrett og Høyesterett på samme måte som for «kommune»; en standardregel som peker på en
klasse, er arv gjennom klassen og vises der, ikke som bundet kant.

Prosjekteierens avgjørelse: når Høyesterett og lagmannsrettene arver kanter fra klassen «alminnelige domstoler», står merket fra §14
(`Klassevei.Instansmerke`, `generisk_klasse_instans_ikke_bestemt`) på klasseveien i aktørfila (`klasser[].instansmerke`). Siden viser det som
«arvet fra generisk klasse, instans ikke bestemt» over blokken og på hver rad.

### 15.6 Skrivekall mot delt base

`nettside/tools/aktorliste-skrivekall.ps1` gjør kallene i rekkefølge; uten `-Skriv` er alt tørt. Etter fletting og omstart av API-et:
1. Tre M `medlem_av` fra Finnmark, Nordland og Trøndelag fylkeskommune til forvaltningsområdet, hjemmel forskrift 2005-06-17-657 § 1 annet
   ledd, status `manuelt_foreslatt` (`POST /api/strukturkanter`).
2. Tre funn (`POST /api/funn`): sameloven § 2-12 femte ledd (Sametinget er klageinstans, men kanten mangler fordi motparten ikke har en node og
   leddet gir et alternativ), taggeierskapet i forskriften § 1 (elleve tagger eies av Testkommunen, ikke departementet; eieren kan ikke
   endres i appen) og sameloven § 3-2 første ledd («Kommunene» og «fylkeskommunene» er ikke tagget).
3. `POST /api/aktorer/etterfolgerkjeder?skriv=true`.
4. `eksporter-data.ps1 -BareAktorliste`.

Kallene er idempotente: andre kjøring lager ingen nye kanter (eksisterende medlemskap hoppes over) og ingen nye funn (ekstern nøkkel).

### 15.7 Måling (testkopien 2026-12-19, etter #573)

Kjørt mot `regelide_test`, tatt fra den delte basen etter at domstolsklassene og departementsbindingene i §14 var lagt inn.
- **Kautokeino kommune:** 1 egen kobling (medlem av språkutviklingskommunene), 214 via klassen «kommune», 4 grupper (kommune,
  språkutviklingskommuner, forvaltningsområdet for samiske språk, lokal barnehagemyndighet) og 4 områder (Kautokeino, Finnmark, Helseregion
  Nord, Norge). 41 rettskilder. Gruppene har null kanter; forvaltningsområdet er nevnt med ordet i 12 bestemmelser, språkutviklingskommunene i 9.
- **Oslo kommune:** 4 egne, 214 via klassen, 42 rettskilder, 4 områder (Oslo kommune, Oslo fylke, Helseregion Sør-Øst, Norge).
- **Forvaltningsområdet for samiske språk:** 18 medlemmer etter skrivekallene (14 kommuner og 4 fylkeskommuner; før: 14 og Troms).
- **Kommunal- og distriktsdepartementet:** 77 egne, eier 192 rettskilder (178 som ansvarlig departement, 78 fastsatt av, 44 forvaltning; én
  rettskilde kan ha flere grunnlag), 1 forgjenger (Kommunal- og arbeidsdepartementet).
- **Bergen kommune:** eier 25 lokale forskrifter. Stavanger eier 1.
- **Eierskap i alt:** 7 512 rader for 101 aktører; 214 navn i Lovdatas felt kan ikke kobles (flertydige eller ukjente, `ukobledeEiere`).
- **Nedlagte:** 31 nedlagte aktører, 20 med ansvar. 9 er ført helt videre, 6 delvis, og 11 har noe som ikke kan føres videre (11 funn).
  230 eierskapsrader er arvet, fordelt på 10 aktører som lever. Ingen nedlagt aktør har K- eller P-kanter, så ingen koblinger er arvet ennå.
- **Bundne kanter:** 33 (29 hos Helse- og omsorgsdepartementet). Bindingene i §14 er navneformbindinger; bare kanter med rollen «departementet»
  som part vises som bundet. [ENDRET 2026-12-23] Nå 472: også kantene der lasteren alt har gjort ordet om til departementet (§16).
- **Instansmerket:** 7 aktører (Høyesterett og seks lagmannsretter) har «arvet fra generisk klasse, instans ikke bestemt»; Høyesterett arver 14
  kanter fra «alminnelige domstoler».
- **Filstørrelse:** 17,8 MB i alt (før: 11,8 MB). `register.json` er 565 kB (før: 437 kB); største aktørfil 644 kB. Siden henter aktørfila først
  når aktøren åpnes.

## 16. «departementet» på kantene (byggesaken 2026-12-23)

**Oppdraget.** #573 bandt «departementet» i 1 317 rettskilder til departementet som menes (`navneform_bindinger`), men aktørlista viste bare 33
kanter som «som «departementet»», 29 av dem hos Helse- og omsorgsdepartementet (§15.7). Prosjekteieren har bestemt at «departementet» alltid skal
bindes til departementet som menes, og at aktørsiden skal vise det.

### 16.1 Hvordan kantene lagrer «departementet» (delt base 2026-12-23, bare SELECT)

| Variant | Kanter | Hva aktørlista viste før |
|---|---:|---|
| Departementet selv som part: lasteren (`Aktorklassifiserer.ForekomstAsync`) løste ordet med standardregelen da kanten ble laget, og leddet sier «departementet» uten å nevne departementet med navn | 474 (ikke avviste) | blant de egne koblingene, «aktøren er nevnt med navn» |
| – der bindingen for rettskilden peker på samme departement | 311 | |
| – der «departementet» er et funn i rettskilden | 132 (103 fra fasit, mest energiloven) | |
| – rettskilden har verken binding eller funn | 31 | |
| Rollen «departementet» i helse- og omsorgstjenesteloven (fasit) | 30 (+2 avviste) | som bundet hos Helse- og omsorgsdepartementet (29 med hjemmel som gjelder) |
| Klassen «departement» (M `medlem_av`) | 7 | 4 av dem feilaktig hos Statsministerens kontor (standardregelen i en kilde der ordet er et funn) |
| Den generiske navneformen som part | 0 | (kan ikke være part; navneformen er ikke en node) |

**Ikke lastet**, talt i de lagrede KI-svarene og fasitene (utsagn med «departementet» som fra eller til; lastet = det finnes en kant med
departementet eller rollen på samme ledd):

| Kilde | Utsagn | Lastet | Ikke lastet, binding i rettskilden | Ikke lastet, funn | Ikke lastet, verken eller |
|---|---:|---:|---:|---:|---:|
| Sveipet for aktører uten hjemmel (§12) | 504 | 197 | 213 | 84 | 10 |
| Sveipet for prioriterte lover | 76 | 63 | 5 | 8 | 0 |
| Sveipet for kommuner med navn (§13) | 7 | 1 | 6 | 0 | 0 |
| Fasitene (fem lover) | 226 | 172 | 28 | 24 | 0 |

Av de 213 i sveipet for aktører uten hjemmel er 162 «departementet» med kompetanse uten motpart. De ble ikke lastet fordi sveipet bare laster
utsagn der en aktør i målgruppen er part (§12.2), ikke fordi bindingen manglet: standardregelen gir allerede samme departement som bindingen.
Hvorfor fasitradene ikke er lastet, er ikke kontrollert her. Å laste de 252 i rettskilder med binding er et nytt sveip med «departementet» som
målgruppe og må måles for seg; det er ikke gjort her. Utsagnene i rettskilder der ordet er et funn, blir stående som funn.

### 16.2 Løsningen: oppløst ved lesing, ingenting skrives

`BundneKanter.DirekteAsync` finner kantene der et departement er part, leddet sier «departementet» (også genitiv), og leddet ikke nevner
departementet med navn (registernavnet eller en navneform som ikke er generisk; «Finansdepartements» teller). Svaret per kant:
- bindingen for hele rettskilden (verket etter ELI, ikke avvist) peker på samme departement: kilde `binding` med bindingens status;
- «departementet» er et funn i rettskilden (#573, `departementet-binding:<ELI>`): kilde `funn` med funnets tittel. Kanten er ikke bundet, og det
  gjettes ikke (punkt 3 i oppdraget); den vises med en advarsel;
- bindingen peker på et annet departement, eller det finnes verken binding eller funn: kanten står blant de egne som før.

`AktorLovkoblingTjeneste` viser disse kantene blant de bundne («som «departementet»» med rettskilden) og ikke lenger blant de egne, så «egne
koblinger» betyr det overskriften sier: aktøren er nevnt med navn. `Lovkobling.Som` har feltene `direkte` og `funn`.

To rettinger i `BundneKanter.ByggAsync` (kanter med et begrep som part): medlemskap og rolleinnehav tas ikke med (de er veien til klassen), og
standardregelens svar for «departementet» brukes ikke i en rettskilde der ordet er et funn. Det fjerner de fire medlemskapene i klassen
«departement» som sto hos Statsministerens kontor.

### 16.3 Antall per departement (delt base 2026-12-23, lest med skrivebeskyttet tilkobling)

| Departement | Egne før | Bundne før | Egne etter | Bundne etter (binding/funn/regel) |
|---|---:|---:|---:|---|
| Arbeids- og inkluderingsdepartementet | 181 | 0 | 160 | 21 (18/3/0) |
| Barne- og familiedepartementet | 105 | 0 | 75 | 30 (30/0/0) |
| Digitaliserings- og forvaltningsdepartementet | 14 | 0 | 13 | 1 (1/0/0) |
| Energidepartementet | 142 | 0 | 37 | 105 (6/99/0) |
| Finansdepartementet | 222 | 0 | 138 | 84 (72/12/0) |
| Helse- og omsorgsdepartementet | 150 | 29 | 62 | 117 (86/2/29) |
| Justis- og beredskapsdepartementet | 91 | 0 | 65 | 26 (15/11/0) |
| Klima- og miljødepartementet | 107 | 0 | 99 | 8 (7/1/0) |
| Kommunal- og distriktsdepartementet | 77 | 0 | 64 | 13 (13/0/0) |
| Kultur- og likestillingsdepartementet | 83 | 0 | 77 | 6 (5/1/0) |
| Kunnskapsdepartementet | 66 | 0 | 30 | 36 (36/0/0) |
| Landbruks- og matdepartementet | 40 | 0 | 38 | 2 (0/2/0) |
| Nærings- og fiskeridepartementet | 188 | 0 | 176 | 12 (12/0/0) |
| Samferdselsdepartementet | 107 | 0 | 97 | 10 (9/1/0) |
| Utenriksdepartementet | 16 | 0 | 15 | 1 (1/0/0) |
| Statsministerens kontor | 6 | 4 | 6 | 0 |
| **Sum** | | **33** | | **472 (311/132/29)** |

Forsvarsdepartementet har ingen kanter fra «departementet». Egne koblinger i hele lista: 10 434 før, 9 991 etter (443 flyttet til de bundne).

### 16.4 Måling (juristrunde 1 og 2, 2026-12-23)

50 av de 311 kantene med kilde `binding`, tilfeldig trukket (`random.seed(20261223)`), i `data/fasit/strukturmodell/departementet-kanter/runde1/`.
Spørsmålet er aktørkoblingen: om «departementet» i leddet er løst til riktig departement. Rollen kanten gir departementet, er målt per lag før
(§12.4).

| Riktig | Feil | Usikker | Presisjon (Wilson 95 %) |
|---:|---:|---:|---|
| 47 | 2 | 1 | **0,94** (0,84–0,98) |

- **Feil:** d30 og d45, forskrift 2004-12-10-1607 om delegering etter sameloven § 2-11. Lovdatas felt viser til det gamle Arbeids- og
  inkluderingsdepartementet (2006–2009), og leddet navngir Kommunal- og regionaldepartementet (nå Kommunal- og distriktsdepartementet). Vernet
  «annet departement navngitt» slo ikke til fordi navnet ikke finnes i katalogen (kjent mangel, §14.3). Begge kantene er fra fasiten for sameloven.
- **Usikker:** d28, konkursloven § 144 fjerde ledd. Leddet gir to fullmakter, og gebyrforskriften for Brønnøysundregistrene er fastsatt av
  Nærings- og fiskeridepartementet med hjemmel i § 144.
- Alle de 30 kortene der bindingen bygger på et ressortvedtak, er riktige; avvikene bygger på Lovdatas felt.
- **Rollefeil** (ikke en del av presisjonen): d23, d37 og d43 gir departementet en rolle teksten ikke gir det (KI-laget).
- **Uenighet:** ingen. Juristen godtok etter replikken at d37 telles som riktig aktørkobling (rollefeilen står som merknad), for samme
  måte å telle på som d23 og d43.

Registeret: `generisk-departementet-kanter` i `data/fasit/presisjon.json`.

### 16.5 Kallrekkefølge mot delt base

Endringen er bare lesing, så ingen skrivekall trengs for at aktørsiden skal vise kantene. Etter fletting og omstart av API-et på master:
1. `pwsh nettside/tools/eksporter-data.ps1 -BaseUrl http://localhost:5187 -BrukerId <id> -BareAktorliste`, og sjekk inn `nettside/data/aktorer/`.

Forslag som krever prosjekteierens ja (skriver til delt base):
2. Avvis bindingen for forskrift 2004-12-10-1607 (d30, d45): `POST /api/navneform-bindinger/635ddc18-a915-4ca6-94c7-f12142cc8463/avvis` med
   `{ "begrunnelse": "Leddet navngir Kommunal- og regionaldepartementet; Lovdatas felt viser til det gamle Arbeids- og inkluderingsdepartementet (docs/37 §16.4)." }`.
   Uten et funn står de fire kantene i forskriften da blant de egne hos Arbeids- og inkluderingsdepartementet; et funn med nøkkelen
   `departementet-binding:forskrift/2004/12/10/1607/nor` (`POST /api/funn`, grunn `annet_departement_navngitt`) gjør at de vises med advarsel.
   Fasitkantene u281 og u282 i sameloven har selv feil departement og bør rettes i fasiten.
3. Eksporter på nytt (punkt 1).

## 17. Sameloven kapittel 3: pliktene på gruppene (oppdraget 2026-12-23)

§15.1 fant at gruppene i forvaltningsområdet for samiske språk har null hjemmelskanter, fordi pliktene i sameloven kapittel 3 ikke var
modellert. Prosjekteieren ville at Kautokeino, Karasjok og de andre skal vise pliktene sine. Kantene står nå i en kantfil,
`data/fasit/strukturmodell/sameloven-kap3/kanter.json` (README-en der har formatet, innholdet og juristrundene).

### 17.1 Modellen

- **Parten er gruppen loven peker på.** Der gruppen ikke fantes som node, er det laget en klasse med definisjonen fra loven (ti i alt): «offentlig
  organ i forvaltningsområdet for samiske språk» (§ 3-1 nr. 2), «fylkeskommune i forvaltningsområdet for samiske språk», statlige og lokale
  statlige organer, tannklinikker, domstoler, politi og påtalemyndighet, kriminalomsorgens anstalter, institusjoner og menigheter i
  kategoriene. Kommunekategoriene og de fire fylkeskommunene er medlemmer av klassen «offentlig organ» (M), så pliktene i § 3-2, § 3-7 og
  forskrift til samelovens språkregler § 1 når dem gjennom klassen.
- **Rettigheter for den enkelte** («har rett til svar på samisk») er ført som F hos organet retten retter seg mot, med kunnskapsstatus
  `fortolkning` og uten modalitet. Plikten står i forskrift til samelovens språkregler § 1 annet ledd og forutsettes i § 3-11. Den private
  begunstigede hører til regellaget (begrepsmanualen §F).
- **Forskriften fra 2003 viser til § 3-3 slik den lød da.** Henvisningene er lest etter innholdet de hadde (juristrunde 1, k69 og k77): Sametinget,
  Samisk høgskole og de statlige samiske skolene har svar muntlig og skriftlig, UiT bare skriftlig.
- **Sameloven § 2-11 (utenfor kapittel 3):** i den delte basen står fasitkantene u281 og u282 med Arbeids- og inkluderingsdepartementet som
  innehaver. Fasitfila er riktig («departementet» er Kommunal- og regionaldepartementet etter delegeringsvedtaket 2004-12-10-1607), men u279
  (Kongen → det departementet) finnes ikke i basen. Kantfila har kantene slik de gjelder i dag: s01 (R har_delegert_til fra Kongen) og s02 (K
  normgivning), begge hos Kommunal- og distriktsdepartementet, med kjeden departementene imellom i avgrensningen. u282 bør revideres eller
  avvises når s02 er skrevet; u280 og u281 bør avvises fordi annet ledd bare gjengir forarbeidene. Funnet kom fra arbeidet med
  «departementet»-kantene (#580); juristen kontrollerte s01 og s02 (`juristrunde/tillegg-s01-s02/`, to lave innvendinger, rettet).
- **Forvaltningsansvaret** for kapittel 3: Arbeids- og inkluderingsdepartementet (2006–2009) til 31.12.2009 (delegeringsvedtaket 2009-06-26-869
  punkt 1), Fornyings-, administrasjons- og kirkedepartementet fra 1.1.2010 (ressortvedtaket 2009-12-18-1582 vedlegg 3). Kjeden videre er ikke
  modellert.

### 17.2 Import

`POST /api/fasit/kantfil/import?fil=sameloven-kap3` er tørrkjøring; `&skriv=true` skriver (`KantfilImportTjeneste`, src/RegelIde.Data/Kantfil.cs).
Kantene får status `maskinelt_foreslatt` og oppdagelseskilden `fasit:sameloven-kap3:<id>`, som presisjonsregisteret slår opp på
(`strukturfasit-sameloven-kap3`). Finnes ikke en node, en hjemmel eller et sitat nøyaktig, skrives ingenting. En kant fra en tidligere kjøring
skrives ikke på nytt, og en endret rad gir en melding i stedet for en ny kant.

### 17.3 Uklarheter

Ting som ikke er avgjort, og som ikke er modellert eller er modellert med forbehold:
- **Tilsynet (fasiten u270)** etter forskrift til samelovens språkregler § 1 første ledd peker på dagens Arbeids- og inkluderingsdepartementet.
  Ordlyden er fra departementet med det navnet 2006–2009, og ansvaret gikk til Fornyings-, administrasjons- og kirkedepartementet i 2010.
  Forvaltningsdatabasen fører det gamle departementet «nedlagt til» dagens AID, så en etterfølgerkjede derfra gir feil subjekt.
- **Delegeringsvedtaket 2009-06-26-869 punkt 2 første punktum** viser til Kongens myndighet etter §§ 3-2, 3-3, 3-7, 3-10 og 3-12 i den gamle
  nummereringen og delegerer den til det nedlagte departementet. Ikke modellert. Annet punktum (§ 3-8 til Kunnskapsdepartementet) er modellert.
- **Henvisningene i forskriften fra 2003** til § 3-3 første og andre ledd: hvilket ledd i dagens § 3-3 de svarer til, er uavklart.
- **Reindriftsforvaltningen og Direktoratet for naturforvaltning** (forskriften § 3) er nedlagt (Forvaltningsdatabasen) og ikke aktører.
- **Den norske kirke** har også en plikt etter kirkeordningen § 42a tredje ledd («Kirkelige organer»), men finnes ikke som aktør. Kantene står
  på menighetene (sameloven § 3-6).
- **Rettens leder og kommunestyret** finnes ikke som noder. Kompetansen står på domstolsklassen og kommunekategorien med organet i
  avgrensningen; kantene bør flyttes når rollene finnes.
- **§ 3-11 første ledd** («nærmest overordnet») og **annet ledd** (klagerett for organisasjoner) har ingen node.
- **Helseforetaksloven § 35 tredje ledd** viser til «§ 3-1 bokstav b», som ikke finnes i dagens § 3-1.
- **Overgangsregler:** korpuset har ingen overgangsregler for kapittel 3 og ingen § 2 i forskriften om forvaltningsområdet.
- **§ 1-5** (likeverdige språk) har ingen aktør.

Kilde for Forvaltningsdatabasen: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 23. desember 2026, fra
https://forvaltningsdatabasen.sikt.no/

### 17.4 Måling

Kjørt mot `regelide_test` (kopi av den delte basen 2026-12-23, etter #574), API på 5395, aktørsiden fra en eksport av kopien på 5381.
- **Import:** tørrkjøring 10 klasser og 101 kanter, ingenting skrevet; skriving 10 og 101 (alle `maskinelt_foreslatt`, med proveniens); andre
  kjøring 0 nye (10 klasser og 101 kanter finnes). Kjørt på nytt i en ny kopi etter at s01 og s02 kom til; tallene for aktørene under er fra første
  kopi (s01 og s02 gjelder departementet, ikke gruppene).
- **Kautokeino og Karasjok kommune:** før 214 koblinger via «kommune» og 0 via gruppene, 3 rettskilder. Etter: 14 via
  språkutviklingskommunene, 7 via «offentlig organ i forvaltningsområdet for samiske språk», 2 via forvaltningsområdet og 216 via «kommune»
  (k51 og k55); 4 rettskilder. «Ikke modellert ennå» er borte for gruppene; den står bare igjen på rollen «lokal barnehagemyndighet».
- **Troms fylkeskommune:** før 0 via forvaltningsområdet og 16 via «fylkeskommune». Etter: 4 via «fylkeskommune i forvaltningsområdet», 7 via
  «offentlig organ», 2 via forvaltningsområdet og 18 via «fylkeskommune».
- **Saltdal kommune** (språkstimuleringskommune): 4 via kategorien, 7 via «offentlig organ», 2 via forvaltningsområdet.
- **Grupper med «Ikke modellert ennå» i hele eksporten:** fra 8 til 4. Språkutviklings-, språkvitaliserings- og språkstimuleringskommunene og
  forvaltningsområdet er ute; Lagmannsrettene, lokal barnehagemyndighet og reguleringsmyndighet (to) står igjen.
- Merket på kantene var «KI-forslag, 0,61 (0,51–0,70), n=94, målt av KI-jurist 2026-12-23». [ENDRET 2026-12-24] Etter den nye målingen (§17.5)
  er det «0,98 (0,91–1,00), n=60».

Testkopien er slettet.

### 17.5 Ny måling etter rettingene (2026-12-24)

Runde 1 (0,61) målte forslaget før rettingene. Den rettede fila er målt på nytt slik kantene står i den delte basen, i
`data/fasit/strukturmodell/sameloven-kap3/maling-2/` (README-en i mappa over har lista over filene).

- **Utvalg:** 60 av de 101 kantene med oppdagelseskilden `fasit:sameloven-kap3:`, trukket med frø 20261224 (`lag_utvalg.py`) fra en eksport av
  den delte basen med SELECT (`eksport.sql`). Kortene har feltene slik de står i basen, uten modellererens begrunnelse og kommentar.
- **Vurdering:** to nye juristagenter (KI) som ikke hadde sett juristrundene, kantfila eller begrunnelsene. De brukte bare korpuset
  (`korpusutdrag.json` og SELECT), ikke lovdata.no. Hvert kort ble vurdert i fem dimensjoner: aktør, rolle, område, kompetanse og hjemmel.
  Et kort er riktig bare når begge sier riktig i alle fem; usikker teller som feil.
- **Resultat:** 59 av 60, presisjon 0,98 (Wilson 95 %: 0,91–1,00). Agentene hver for seg: a1 59/60, a2 60/60. Over terskelen (0,9 og nedre
  grense 0,8). `mal.py` regner tallene og skriver `maling.json`.
- **Feilen:** k29b (retten godkjenner tolk, sameloven § 3-4 første ledd nr. 3) har kunnskapsstatus `normalisering`. Teksten forutsetter
  kompetansen og gir den ikke, så den skulle vært `fortolkning` (a1). Mønsteret er bare dette ene kortet. Det er ikke rettet i basen: importen
  skriver ikke en endret rad på nytt (§17.2), så rettingen krever en revisjon av kanten.
- **Grensetilfeller begge godtok:** henvisningene i forskrift til samelovens språkregler § 3 til «§ 3-3 første/andre ledd» er lest etter
  ordlyden da forskriften ble gitt (k69, k71, k75, k77; §17.3), og k56 binder tildelingen av midler til alle fylkeskommuner, slik § 3-12 lyder.
- **Enkeltkommunene** (prosjekteierens vekt), for seg og utenfor nevneren: begge agentene kontrollerte alle 22 M-kantene fra enkeltkommuner og
  fylkeskommuner til gruppene (`kommunebinding.json`) mot forskrift om forvaltningsområdet for samiske språk § 1. Alle er riktige: de fire
  språkutviklingskommunene (Karasjok, Kautokeino, Nesseby, Tana), de ni språkvitaliseringskommunene (Porsanger, Kåfjord, Lavangen, Tjeldsund,
  Hattfjelldal, Hamarøy, Røyrvik, Røros, Snåsa), Saltdal som språkstimuleringskommune og de fire fylkeskommunene. Kommunenumrene følger
  inndelingen fra 2024, og ingen kommune har dublett. Ingen mangler, og ingen er med som ikke skal være det. De navngitte aktørene i utvalget
  (de samiske skolene, Sametinget, UiT, Finnmarkskommisjonen, Husleietvistutvalget, Kongen i statsråd, fylkeskommunene) er bundet riktig.
- **Status:** kantene står fortsatt som `maskinelt_foreslatt`. Tilliten er den målte presisjonen per regel (docs/33 §4.6), som nå er
  0,98 i presisjonsregisteret (`strukturfasit-sameloven-kap3`). Bare et menneske flytter kantene til «Kvalitetssikret». Ingenting er skrevet
  til basen.
- **Utenfor målingen:** fasitkantene u280, u281 og u282 (§ 2-11) har en annen oppdagelseskilde og er ikke med. De venter på et menneske:
  u280 og u281 avvises, og u282 revideres eller avvises (feil departement; den riktige kanten er s02, §17.1).
- **Hull** (a1, teller ikke): Reindriftsforvaltningen og Direktoratet for naturforvaltning i forskriften § 3 er nedlagt og har ingen kanter
  (§17.3). Om etterfølgerne arver plikten, er ikke avklart.
- **Kallrekkefølge mot den delte basen:** bare lesing. (1) `eksport.sql` (kantene), (2) `kommunebinding.sql` (M-kantene til gruppene),
  (3) korpusutdraget (nodene i de tolv rettskildene), (4) oppslag i `virksomheter` på kommunenavnene. Agentene leste korpuset med SELECT.
  Ingen testkopi, ingen import og ingen API-kjøring trengtes, fordi målingen holdt terskelen.
- **Nettsiden:** målingen i `nettside/data/aktorer/register.json` (`regler.strukturfasit-sameloven-kap3`) er byttet for hånd med tallene fra
  registeret. Resten av eksporten er uendret (eksportert 2026-12-23), siden kantene og koblingene ikke er endret.

## Vedlegg: prioriteringslista 2026-12-10

Toppen av `GET /api/ki-sporet/prioritering` i kopien `regelide_test` 2026-12-10, 30 av 129 lover, med statsforvalterembetene som én aktør
(§9 punkt 1, prosjekteierens avgjørelse 2026-12-08). «Ledd» er antall ledd navnene står i, summert over aktørene. For klassen er det leddene der
minst ett embete er nevnt, ikke summen over embetene. Lista 2026-12-08, der hvert embete telte, står i git-historikken til denne fila. Kilde for
lovlistene: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 10. desember 2026, fra
https://forvaltningsdatabasen.sikt.no/. Lovlistene er aldri hjemmel.

| Rang | Lov | Aktører | Ledd | Aktørene (ledd med navnet) |
|---:|---|---:|---:|---|
| 1 | Smittevernloven – smvl (LOV-1994-08-05-55) | 5 | 37 | Helsedirektoratet (16); klassen statsforvalter (10 embeter) (10); Folkehelseinstituttet (5); STATENS HELSETILSYN (4); Mattilsynet (2) |
| 2 | Konkursloven – kkl (LOV-1984-06-08-58) | 4 | 15 | Registerenheten i Brønnøysund (8); Finanstilsynet (4); NORGES BANK (2); klassen statsforvalter (10 embeter) (1) |
| 3 | Serveringsloven (LOV-1997-06-13-55) | 4 | 7 | Arbeidstilsynet (2); DISKRIMINERINGSNEMNDA (2); Mattilsynet (2); klassen statsforvalter (10 embeter) (1) |
| 4 | Folketrygdloven – ftrl (LOV-1997-02-28-19) | 3 | 108 | Arbeids- og velferdsetaten (103); TRYGDERETTEN (4); Garantikassen for fiskere (1) |
| 5 | Tobakksskadeloven – tobskl (LOV-1973-03-09-14) | 3 | 32 | Helsedirektoratet (29); Arbeidstilsynet (2); Havindustritilsynet (1) |
| 6 | Helseforskningsloven – hforsknl (LOV-2008-06-20-44) | 3 | 13 | STATENS HELSETILSYN (7); Datatilsynet (5); NORSK PASIENTSKADEERSTATNING (1) |
| 7 | Aksjeloven – asl (LOV-1997-06-13-44) | 3 | 12 | Registerenheten i Brønnøysund (9); Finanstilsynet (2); NORGES BANK (1) |
| 8 | Folkehelseloven – fhl (LOV-2011-06-24-29) | 3 | 12 | Folkehelseinstituttet (6); Helsedirektoratet (5); STATENS HELSETILSYN (1) |
| 9 | Forurensningsloven – forurl (LOV-1981-03-13-6) | 3 | 8 | klassen statsforvalter (10 embeter) (4); Miljødirektoratet (3); Registerenheten i Brønnøysund (1) |
| 10 | Pasient- og brukerrettighetsloven – pbrl (LOV-1999-07-02-63) | 3 | 5 | STATENS HELSETILSYN (3); NASJONALT KLAGEORGAN FOR HELSETJENESTEN (1); NORSK PASIENTSKADEERSTATNING (1) |
| 11 | Stiftelsesloven – stiftl (LOV-2001-06-15-59) | 3 | 4 | Registerenheten i Brønnøysund (2); klassen statsforvalter (10 embeter) (1); NORGES BANK (1) |
| 12 | Patentloven – patl (LOV-1967-12-15-9) | 2 | 117 | PATENTSTYRET (109); Konkurransetilsynet (8) |
| 13 | Trygderettsloven – trrl (LOV-1966-12-16-9) | 2 | 52 | TRYGDERETTEN (51); Arbeids- og velferdsetaten (1) |
| 14 | Betalingssystemloven (LOV-1999-12-17-95) | 2 | 26 | NORGES BANK (18); Finanstilsynet (8) |
| 15 | Ekteskapsloven – el (LOV-1991-07-04-47) | 2 | 26 | klassen statsforvalter (10 embeter) (25); Registerenheten i Brønnøysund (1) |
| 16 | Helsepersonelloven – hpl (LOV-1999-07-02-64) | 2 | 25 | STATENS HELSETILSYN (21); Helsedirektoratet (4) |
| 17 | Pasientskadeloven – passkl (LOV-2001-06-15-53) | 2 | 22 | NORSK PASIENTSKADEERSTATNING (19); NASJONALT KLAGEORGAN FOR HELSETJENESTEN (3) |
| 18 | Alkoholloven – alkhl (LOV-1989-06-02-27) | 2 | 16 | Helsedirektoratet (13); klassen statsforvalter (10 embeter) (3) |
| 19 | Statsborgerloven (LOV-2005-06-10-51) | 2 | 15 | UTLENDINGSNEMNDA (8); Utlendingsdirektoratet (7) |
| 20 | Markaloven (LOV-2009-06-05-35) | 2 | 10 | klassen statsforvalter (1 embete) (8); Miljødirektoratet (2) |
| 21 | Barnetrygdloven – btrl (LOV-2002-03-08-4) | 2 | 9 | Arbeids- og velferdsetaten (8); TRYGDERETTEN (1) |
| 22 | Inkassoloven – inkl (LOV-1988-05-13-26) | 2 | 9 | Finanstilsynet (8); FORBRUKERRÅDET (1) |
| 23 | Legemiddelloven (LOV-1992-12-04-132) | 2 | 9 | Direktoratet for medisinske produkter (6); STATENS HELSETILSYN (3) |
| 24 | Tannhelsetjenesteloven – tannhl (LOV-1983-06-03-54) | 2 | 8 | STATENS HELSETILSYN (5); klassen statsforvalter (10 embeter) (3) |
| 25 | Friluftsloven – fril (LOV-1957-06-28-16) | 2 | 7 | klassen statsforvalter (10 embeter) (6); Miljødirektoratet (1) |
| 26 | Allmennaksjeloven – asal (LOV-1997-06-13-45) | 2 | 6 | Finanstilsynet (5); NORGES BANK (1) |
| 27 | Domstolloven – dl (LOV-1915-08-13-5) | 2 | 6 | klassen statsforvalter (10 embeter) (4); Advokattilsynet (2) |
| 28 | Valutaregisterloven – valregl (LOV-2004-05-28-29) | 2 | 6 | Finanstilsynet (4); NORGES BANK (2) |
| 29 | Allmenngjøringsloven (LOV-1993-06-04-58) | 2 | 5 | Arbeidstilsynet (4); Havindustritilsynet (1) |
| 30 | Lakse- og innlandsfiskloven – laksfl (LOV-1992-05-15-47) | 2 | 4 | klassen statsforvalter (10 embeter) (2); Miljødirektoratet (2) |

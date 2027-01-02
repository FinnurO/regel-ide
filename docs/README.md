# docs — hva er hva

35 dokumenter, ~13 000 linjer. Uten et statusvokabular er det ikke mulig å se hvilke som **binder**
arbeidet og hvilke som er **øyeblikksbilder** — og da leses de feil i begge retninger: et referat
behandles som en spesifikasjon, eller en bindende konvensjon overses.

Opprettet 2026-09-10 fordi ingen slik oversikt fantes.

## Statusene

| Status | Betyr | Skal den oppdateres? |
|---|---|---|
| **BINDENDE** | Gjeldende regler for arbeidet. Brytes de, er koden gal. | JA — holdes alltid sann |
| **REFERANSE** | Beskriver hvordan systemet ER. | JA — etter hver runde som endrer bildet |
| **SPESIFIKASJON** | Styrer en runde som ikke er ferdig bygget. | JA — til runden er levert, så → LEVERT |
| **LEVERT** | Designgrunnlaget noe faktisk ble bygget etter. | NEI — men avvik mot koden skal merkes |
| **REFERAT** | Øyeblikksbilde: mottatt innspill, bestilling, vurdering, transkripsjon. | NEI — aldri. Det ville forfalske et referat |
| **HISTORIKK** | Endringslogg for et tidligere utkast. | NEI |

**Den viktigste regelen:** et REFERAT skal *ikke* oppdateres når virkeligheten endrer seg. Det er en
nedtegnelse av hva noen mente på en dato. Er det utdatert, får det en peker til hva som ble gjort —
ikke ny tekst.

## Bindende

| Dok | Hva | Sist verifisert |
|---|---|---|
| [09-design-konvensjoner](09-design-konvensjoner.md) | UI-konvensjoner. Les FØR ny UI, oppdater ETTER designbeslutninger. §31 strukturkanter (#311). §35 tekst etter en punktliste (#361). §38 aktørsveip og generisk omtale (#378). §42 generisk omtale: kjeden og veiviseren på én skjerm (#394). §48 kompetanse via klasse eller rolle (#418). §49 funn til vurdering (#429). §50–51 aktørkøen og radiogrupper (#440). §52 den samlede aktørsiden (#441). §53 grunnlag for klassen og medlemmer per regel (#442). §54 forhåndsklassifiseringen i aktørkøen (#440), med én knapp per relasjon (#469). §55 områdetypen «Rike» (#463). §56 hjemmelsstatus på rettskildesiden (#472). §57 tagg per forekomst i kjeden for generisk omtale (#486). | 2026-11-20 |
| [32-formal-roller-og-sporsmal](32-formal-roller-og-sporsmal.md) | Formålet, rollene, og §3 spørsmålene S1–S9 modellen skal kunne besvare (S8–S9 lagt til 2026-10-07, #317). | 2026-10-07 |
| [../CLAUDE.md](../CLAUDE.md) | Arbeidsregler (§0 formålet, §13 slett grenen ved merge, §14 regex treffer prosaen). | 2026-09-10 |

## Referanse — beskriver systemet som det er

| Dok | Hva | Sist verifisert |
|---|---|---|
| [25-funksjonsoversikt](25-funksjonsoversikt.md) | Hva som faktisk finnes i appen i dag. Nærmeste ting til en sannhet om omfang. | 2026-10-15 |
| [03-domenemodell](03-domenemodell.md) | Entitetene og feltene. §1.15a virksomhetskatalog og strukturkanter (#311). | 2026-10-07 |
| [01-referansemodell](01-referansemodell.md) | Ontologien Vilkår/Regel/Unntak (låst 2026-07-23, nå implementert). | 2026-09-10 |
| [02-produktkrav](02-produktkrav.md) | Kravspesifikasjonen. | 2026-08-02 |
| [04-api-kontrakter](04-api-kontrakter.md) | API-formen. §14 strukturkanter (#311). | 2026-10-15 |
| [05-arkitektur-og-nfk](05-arkitektur-og-nfk.md) | Arkitektur og ikke-funksjonelle krav. | 2026-07-24 |
| [06-veikart](06-veikart.md) | Byggestegene 1–6 og retningsbeslutningene. | 2026-08-11 |
| [21-feltmapping-eksterne-kilder](21-feltmapping-eksterne-kilder.md) | Mapping fra eksterne kilder til våre felt. Ny kilde ⇒ ny seksjon her. | 2026-08-28 |
| [10-rules-as-code-landskap](10-rules-as-code-landskap.md) | Landskapet rundt. | 2026-07-30 |
| [07-forklaringsmodell-api-avvik](07-forklaringsmodell-api-avvik.md) | Avvik mot søsterrepoet. | 2026-07-23 |
| [autentisering](autentisering.md) | Altinn-innlogging. | 2026-07-31 |
| [deploy-altinn-app-cluster](deploy-altinn-app-cluster.md) | Deploy. | 2026-07-31 |

## Spesifikasjon — styrer en runde som ikke er ferdig

| Dok | Hva | Sist verifisert |
|---|---|---|
| [13-backlog](13-backlog.md) | **Trenger splitting** — §0–§0i er gjennomførte runder, §2/§4 peker framover og konkurrerer med 56 åpne GitHub-issues. To backlogger er verre enn én. | 2026-08-30 |
| [24-begrepsoppdagelse-plan](24-begrepsoppdagelse-plan.md) | M1–M17 mønsterkatalogen for begrepsoppdagelse. M1/M11 er bygget; resten er katalog. | 2026-08-30 |
| [29-gruppe-relasjon-spesifikasjon](29-gruppe-relasjon-spesifikasjon.md) | Gruppebegrep + virksomhetsrelasjoner. Del C (relasjonstyper) er bygget og data-styrt. Kategorien `gruppe` er siden splittet i nodetyper (#310), og tildeling/medlemskap/relasjon er strukturkanter (#311) — pekere øverst i dokumentet. | 2026-10-07 |
| [31-navneform-berikelse-snl-ssr](31-navneform-berikelse-snl-ssr-spesifikasjon.md) | SNL/SSR-oppslag og konfidens. §9 er konfidens-beslutningen. | 2026-09-09 |
| [23-tjeneste-modell-eksport-og-skjema](23-tjeneste-modell-eksport-og-skjema.md) | Eksportformatet. §6 har de to harde importproblemene. | 2026-08-28 |
| [14-byggesteg5-teknisk-design](14-byggesteg5-teknisk-design.md) | KI-agentene. Runde 1 bygget, resten er mal. Runde 5 (regelverksreferanseforslag + KI-oppdagelse) også bygget. Kostnaden for KI-kall (usage.cost, konfigurert pris) 2026-12-24. | 2026-12-24 |
| [15-handbok-dokumentgraf-notat](15-handbok-dokumentgraf-notat.md) | Håndbok-laget. Lag 1 (rå kilde) er bygget og brukes nå også for Lovdata. | 2026-08-13 |
| [20-virksomhetskatalog-og-rollemodell](20-virksomhetskatalog-og-rollemodell.md) | Katalogen og rollene. §4/§7.2 låser at forvaltningsnivå aldri settes fra Brreg. §2.7/§2.8 (2026-10-01) dekker Status-feltet og veiviserens 6 mekanismer. §2.4/§7.2 (2026-10-07): nodetype-akse (klasse/rolle/område) og aktørtype på virksomhet (issue #310). | 2026-10-07 |
| [33-strukturmodell-aktor-omrade-kompetanse](33-strukturmodell-aktor-omrade-kompetanse.md) | **Ny 2026-10-07.** Revidert strukturmodell (aktør/område/kompetanse/klasse/rolle), korpusmåling av hvilke relasjoner lovteksten faktisk uttrykker, fasit for fem rettskilder (`data/fasit/strukturmodell/`), designtest, og automatisk konvertering med fasit-formatet som kontrakt. Styrer strukturmodell-epicen. Lettlest innføring for lesere uten forkunnskap: [nettsiden](https://finnuro.github.io/regel-ide/strukturmodell/) (`nettside/strukturmodell/`, #325). §4.3 oppdatert med kompetansemodellen (#341) og restene (#352: oppnevningsfamilien, undertype, settes_med). §4.4 snudd og ny §4.5: plikt overfor motpart (kategori P, modalitet) og nodetypen ordning (#353). §4.3: avslutning speiler innsetting, forelegging etter rettsvirkning, ankeinstans avledet (#355). §5.7 aktørsveip og generiske navneformer med binding per rettskilde (#378). §5.9 organiseringskildene: disposisjonstyper og departementenes livsløp (#395). §5.10 standardregler for generiske omtaler og navnevedtaket som hjemmel (#394). §5.9.1 hullene i livsløpet: vedtakene 1990–1998, vedleggene og omfang på etterfølgere (#397). §5.9.2 Johanns avgjørelser: datoskille, «med virkning fra», opphør og etterfølger fra teksten, P4-merket. §5.9.3 S1–S3: bekreftelser, etterfølger fra overføringer, «hovedetterfølger ukjent». §4.3 klasse som innehaver av kompetanse (K) og rolle (I), og kompetanse via klasse eller rolle (#418). §5.3 lasterens idempotensnøkkel har setningen og parer en-til-en (#420). §5.14 merknader og veiledning i forskriftsteksten er aldri hjemmel: merking ved import, regel og unntak, avvisning av eksisterende forslag (#419). §5.15 funn til vurdering: register, statusflyt, publiseringstilgang, premissport og nettside (#429); maskinregelen, og i PR 4 hvitelisten for delvise opphevinger, avgiverformelen, kjedeviften, gjenåpning og avvisning av kildefeil. §5.16 aktørkøen: ruting, gruppering og hjemmelforslag (#440 PR 1), og skrivingen med den presiserte hjemmelregelen, `hjemmel_art` og manuell gruppering (#440 PR 2). §5.17 den samlede aktørsiden: hjemmelregelen for aktøren, «Godkjenn hjemmelen» og rettskildelista (#441). §5.18 klassene fylkeskommune og departement etter modell B, regelen «minst hjemmel eller medlemsregel», og arkiveringen av «kommunene» (#442). §5.7 den generiske «fylkeskommunen» med standardregel, sperrer, Oslo-merknad og bindingsforslag (#470). §5.16.3 forhåndsklassifiseringens relasjoner som strukturkanter: mappingtabellen, kravene og det som ikke skrives (#469). §5.19 Norge (rike), staten med ordsperre og departementene som organer for staten (#463). §5.19.1 «regjeringen»: statsrådet som organ, tagg per forekomst med samme status som en binding, ordlydsreglene og juristmålingen (#486). §5.20 hjemmelsstatus: statusen per hjemmel, maskinregelen, den samlede statusen etter svakeste premiss og tørrkjøringen mot fase 1 (#472 PR 1). | 2026-11-20 |
| [34-arkitekturvurdering-norsk-profil](34-arkitekturvurdering-norsk-profil.md) | **Ny 2026-10-15.** Vurdering av hva Regel-IDE trenger for å være utprøvingsarena for forslaget til norsk profil (profil A–C): kunnskapsstatus og godkjenning, analysen som eget utsagn med historikk, versjonert hjemmel, oppgave/funksjon (kategori F), plikt ≠ kravsrett, eksport til RDF/PROV-O/SHACL. Ikke besluttet. Profildokumentene ligger i [profil/](profil/README.md). [ENDRET] Punkt 1–3 under bygging i #367 (docs/33 §4.6). [ENDRET, #368] Punkt 4 (kategori F) bygget, docs/33 §4.7 og profil/02-begrepsmanual. | 2026-10-15 |
| [35-varig-elementidentitet-og-punkter](35-varig-elementidentitet-og-punkter.md) | **Ny 2026-11-25.** Undersøkelse for #495 og #498: vi har ingen varig elementidentitet (eId er en intern adresse i én lagret versjon), Lovdata har heller ingen, og underledd og punktbokstaver mangler i parseren. Rettingen av profil/04 §2 og docs/08 §1.2.1 (prosjekteierens avgjørelse 2026-11-25). Byggesakene #508 (parser og ny konvertering) og #509 (varig intern ID). | 2026-11-25 |
| [36-nasjonal-arkitektur-utvidelser](36-nasjonal-arkitektur-utvidelser.md) | **Ny 2026-12-07.** Regelverk og myndighet i nasjonal arkitektur: hypotesen «juss mangler helt» testet mot Digdirs nasjonale arkitektur, NA-kunnskap, EIF/EIRA, ELI, CPSV-AP-NO, LOMO, Norden og KI-forordningen (delvis feil: juss finnes som tema, prinsipp og vekt, men ingen relasjonsmodell for hjemmel, myndighet og klage). Mappingtabell og åtte forslag (F1–F8) i NAs eget format. Juristrunde uten gjenværende uenighet ([juristrunde-36-arkitektur.json](juristrunde-36-arkitektur.json)). Forslag fra DigRett, ikke sendt. Lettlest på [nettsiden](https://finnuro.github.io/regel-ide/arkitektur/) (`nettside/arkitektur/`). | 2026-12-07 |
| [37-forvaltningsdatabasen-lovkoblinger](37-forvaltningsdatabasen-lovkoblinger.md) | **Ny 2026-12-08.** §10: prosjekteierens avgjørelse 2026-12-08, KI-sveip på de fem prioriterte lovene (endepunkt, kaldkjøring, kjøreplan); §10.7: avgjørelsen 2026-12-10 (partsadgang, navneformene for statsforvalteren). §11: aktive statlige virksomheter fra Forvaltningsdatabasen (#557, 63 nye aktører i den delte basen); §11.8: juristrunden 2026-12-10 (aktør og departement 48/48, hjemmelsfunn 0,47, forslag for de ti c-ene; [fdb-statlige-jurist](../data/fasit/strukturmodell/fdb-statlige-jurist/sammendrag.md)). §11.9–11.12: prosjekteierens avgjørelse 2026-12-10, organiseringen i Forvaltningsdatabasen avgjør de organisatoriske relasjonene (enheter i gruppe som klasse, etat og hovedkontor med `ledes_av`, A3/B2/B3, rettingene fra juristrunden, kjørerekkefølgen og spørsmålene der loven og databasen spriker). §11.13–11.14: prosjekteierens avgjørelser 2026-12-11 (merknad på kantene for domstolene, ingen treff for «høyskole», «politidistrikt» med bøyningsformene for politiklassen; de fire E4-parene som reglene E9, E5 og D2). Forvaltningsdatabasen (Sikt) og DigRett: premissene kontrollert mot Sikts sider (åpne oppslag uten token, ingen lisens oppgitt, krav om sitering), lovlisten per enhet sammenlignet med DigRetts koblinger for 145 statlige aktører (13 par i begge, 1 159 bare i databasen, 743 bare hos oss), fem eksempler, og lovlisten som KI-forslag med juristrunde (presisjon 1,00 der navnet står i loven, 0,33 ellers; [juristrunde-37-forvaltningsdatabasen.json](juristrunde-37-forvaltningsdatabasen.json)). Forslag, ikke bygget. §12: KI-sveipet for aktører uten hjemmel (2026-12-16): målgruppen (208 med, 534 utelatt etter X1–X5), navneformsøk, mønster og så KI, kaldkjøring i testkopien (1 755 + 5 651 nye kanter, 153 av 208 aktører koblet), juristmåling (mønster 0,80, KI 0,62, aktørkoblingen 70/70), uenigheten, de 55 uten kobling og kjøreplanen mot delt base. Lettlest på [nettsiden](https://finnuro.github.io/regel-ide/forvaltningsdatabasen/) (`nettside/forvaltningsdatabasen/`). §17 (2026-12-23): sameloven kapittel 3 modellert som kantfil ([sameloven-kap3](../data/fasit/strukturmodell/sameloven-kap3/README.md)), 101 kanter og ti klasser, så Kautokeino, Karasjok og de andre viser pliktene gjennom gruppene; presisjon 0,61 i juristrunde 1; §17.5 (2026-12-24): ny måling etter rettingene, 0,98 (0,91–1,00), 59/60, over terskelen, og alle 22 kommunebindingene riktige. | 2026-12-16 |
| [38-pilot-sykt-barn-apen-tjenestekatalog](38-pilot-sykt-barn-apen-tjenestekatalog.md) | **Ny 2026-12-11, prosjekteierens avgjørelse 2026-12-11.** Pilot: 12 rettigheter for familier med alvorlig sykt barn som mastere med hjemmel ned på ledd, ansvarlig, klageinstans og vilkår (`data/fasit/tjenester/sykt-barn.json`), to juristrunder (0,70 før og 0,93 etter rettingene, ingen uenighet), skjemakobling for de kommunale, og den åpne katalogen som statiske filer på GitHub Pages: CPSV-AP-NO 1.2 i JSON-LD, DCAT-katalog, utvidelsen `ri:`, URL-mønster og skjema for arbeidsflate. §9: dekningstabell mot Løvemammaenes 82 temaer. §11: klassene «regionalt helseforetak» og «helseforetak» (prosjekteierens avgjørelse 2026-12-11). Nav-ytelsene er instanser eid av Nav; skjemakoblingen målt 33/33. Erstatter for piloten de ubygde høstbare endepunktene i docs/04 §13 og docs/05 §1.2. | 2026-12-11 |
| [41-kommunale-mastertjenester](41-kommunale-mastertjenester.md) | **Ny 2026-12-24.** Felles mastere for gruppen «kommunene»: 166 lovpålagte, 11 kompetanser og 36 tilleggstyper med formål, resultat, hjemmel, variasjonsnivå og lokal pris; avvik på kommunens instans (`tjeneste_avvik`), lokale regler fra kommunenes egne nettsider, endepunktene med kallrekkefølgen, presisjonen og uklarhetene. Nettsiden `kommunetjenester/`. | 2026-12-24 |
| [43-stabile-uri-mastertjenester](43-stabile-uri-mastertjenester.md) | **Ny 2027-01-02.** Stabile URI-er for de 337 mastertjenestene og tilleggstypene til kommunene, fylkeskommunene og statsforvalterne (`…/id/tjeneste/<nøkkel>`), med side og CPSV-AP-NO i JSON-LD. §3 er bindende: en URI gjenbrukes aldri, og en flyttet eller avviklet tjeneste beholder sin med status. §7: appen viser URI-en (tjenestesiden og listene), lest fra registeret innebygd i API-et. | 2027-01-02 |
| [42-fylkeskommune-og-statsforvaltermastere](42-fylkeskommune-og-statsforvaltermastere.md) | **Ny 2026-12-25.** Felles mastere for gruppene «fylkeskommunene» (34 lovpålagte, 21 kompetanser, 11 tilleggstyper) og «statsforvalterne» (30 lovpålagte, 25 kompetanser, 2 tilleggstyper), med de sju bindende avgjørelsene: klage som handling med klageinstans-premiss, tjenester mot kommunene for seg, sentraliserte oppgaver, `Masteroppsett`, kallrekkefølgen, tre målinger og uklarhetene. Nettsiden `gruppetjenester/`. | 2026-12-25 |
| [profil/07-pilot-barnehageloven](profil/07-pilot-barnehageloven.md) | **Ny 2026-10-28, REFERAT.** Piloten på barnehageloven (#375): 20 kilder konvertert, 71 forslag lastet, juristrunde uten gjenværende uenighet, sammenligning med BU per kritisk feilklasse. Presisjon og gjenfinning etter Johanns gjennomgang (`data/fasit/strukturmodell/pilot-375-maling.sql`). §8 (tillegg): ny lasting etter #418, 139 nye forslag og juristrunde. §9 (tillegg): tredje lasting etter #420 og #419, 60 nye forslag og juristrunde. Lettlest på [nettsiden](https://finnuro.github.io/regel-ide/pilot-barnehageloven/) (`nettside/pilot-barnehageloven/`, 2026-10-31), uten sammenligningen. | 2026-10-30 |
| [profil/04-mappingnotat](profil/04-mappingnotat.md) | Mappingnotatet: regel-ide mot ELI/AKN, LKIF Core, UFO-L og LegalRuleML (2026-10-09). **[ENDRET, #473, 2026-11-12]** §7 er en bred gjennomgang av standardlandskapet: LOMO (Europakommisjonen, 1.1.0), SEMIC-vokabularene (CPOV, CPSV-AP, Core Location, CCCEV), ELI-ontologien og ELI-DL, FLINT/eFLINT, ODRL, forskning og norske og nordiske initiativer, med koblingstabeller, juristrunde og utvidet verifiseringslogg. Lettlest på [nettsiden](https://finnuro.github.io/regel-ide/profil/#standardene). | 2026-11-12 |
| [profil/08-standardlandskap-sjekkliste](profil/08-standardlandskap-sjekkliste.md) | **Ny 2026-11-12 (#473).** Sjekklisten over kilder og steder som gås gjennom for hver nye profilversjon, med dato for siste sjekk. Ingen automatikk (Johann 2026-11-06). | 2026-11-12 |

## Levert — designgrunnlag for noe som er bygget

| Dok | Hva |
|---|---|
| [08-byggesteg1-teknisk-design](08-byggesteg1-teknisk-design.md) | Rettskildebiblioteket. Bygget og i drift — 5899 rettskilder. §1.2: avslutningsnode for tekst etter en punktliste (#361, 2026-10-09). §3.1.2: Norsk Lovtidend avd. I som kilde og kildeform konsolidert/kunngjort (#395, 2026-10-23). |
| [12-fasit-handbok-leveranse](12-fasit-handbok-leveranse.md) | Fasiten for håndbok-leveransen. |
| [11-brukerflyt-ny-tjeneste](11-brukerflyt-ny-tjeneste.md) | Brukerflyten for ny tjeneste. |

## Referat — øyeblikksbilder. Oppdateres ALDRI

| Dok | Hva | Dato |
|---|---|---|
| [30-saksbehandlertilpasning-bestilling](30-saksbehandlertilpasning-bestilling.md) | Johanns bestilling, verbatim. Destillatet er `09` §14. | 2026-09-02 |
| [28-navnekandidat-presisjon-innspill](28-navnekandidat-presisjon-innspill.md) | Johanns observasjoner etter et korpussveip. Én beslutning er markert i teksten. | 2026-09-02 |
| [27-innsikt-sporsmal-vurdering](27-innsikt-sporsmal-vurdering.md) | Vurdering av 13 innsiktsspørsmål mot kodebasen. | 2026-08-30 |
| [22-tjeneste-side-redesign-brief](22-tjeneste-side-redesign-brief.md) | Underlag til et designverktøy. | 2026-08-27 |
| [18-vurdering-rettighet-samhandling-modell](18-vurdering-rettighet-samhandling-modell.md) | Vurdering av rettighet-modellen mot kode. | 2026-08-14 |
| [17-forvaltningsstruktur-master-tjeneste](17-forvaltningsstruktur-master-tjeneste.md) | Forvaltningsstruktur/mastertjeneste. | 2026-08-14 |
| [16-vurdering-rettskilde-til-tjenestebeskrivelse](16-vurdering-rettskilde-til-tjenestebeskrivelse.md) | Vurdering av en mottatt arbeidsprosess mot kode. | 2026-08-13 |

## Historikk

`00-endringslogg-v0.1.md`, `-v0.2.md`, `-v0.3.md` — hva som endret seg mellom utkastene av
referansemodellen.

`arkiv/` — erstattede dokumenter, med `-SUPERSEDED` i filnavnet.

## Andre steder det står noe

- **GitHub-issues** er den ekte backloggen (56 åpne). `13-backlog` §2/§4 overlapper og skal splittes.
- `kildegrunnlag/` — proveniens for eksterne kilder.
- `../data/kilder/*/README.md` — proveniens for hver rå datakilde. Disse er nedtegnelser, ikke
  dokumentasjon: de sier hvor en fil kom fra og når.
- `tjeneste-modell.schema.json` — maskinlesbart skjema for eksportformatet.
- `../nettside/arbeid/` — arbeidssiden på nettstedet (2026-12-25): de flettede endringene i data og metode med målt presisjon,
  beslutningene og hvem som tok dem, de åpne spørsmålene og det som pågår. Loggen bygges av `nettside/tools/eksporter-arbeidslogg.py`
  fra GitHub; beslutningene, spørsmålene og det som pågår, holdes for hånd i `nettside/data/arbeid/`. Rutinen står i datakontrakten
  (`nettside/data/README.md`) og visningen i [09-design-konvensjoner](09-design-konvensjoner.md) §70.

## Hva som gjenstår i oppryddingen

Se GitHub-issuet «Docs-runde 2». Kort: splitt `13-backlog`, oppdater `src/README.md` (208 linjer,
sist rørt 2026-07-30) og root-README, og arkiver de referatene som er helt overtatt av senere
beslutninger.

**[Delvis løst 2026-10-07, #311]** `03-domenemodell` §1.15a og `04-api-kontrakter` §14 dekker nå
virksomhetskatalogens entiteter og strukturkant-endepunktene; navnekandidat-endepunktene er fortsatt bare
i `25-funksjonsoversikt`.

**Funnet 2026-10-01, ved en docs-catchup-runde (5 PR-er merget uten docs-oppdatering):**
`03-domenemodell` og `04-api-kontrakter` dekker IKKE virksomhetskatalog-domenet i det hele tatt — ingen
`Virksomhet`/`Myndighetstildeling`/`VirksomhetRelasjon`/`GruppeMedlemskap`/`Navnekandidat`-entitet eller
noe `/api/virksomheter`-/`/api/navnekandidater`-endepunkt er nevnt i noen av de to, selv om dette er
det klart mest aktivt bygde domenet siden `docs/20` ble opprettet 2026-08-22 (begge filers "sist
verifisert"-datoer er FØR det, 2026-08-02/2026-07-24). `docs/20` dekker datamodellen for domenet i
praksis, men API-flaten er kun spredt dokumentert i `25-funksjonsoversikt` sine "Hvor:"-linjer, ikke
samlet. Ikke rettet i denne runden (langt større jobb enn å dokumentere 5 PR-er) — notert her slik at
det ikke glemmes.

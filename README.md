# Regel-IDE

**Forvaltningsverktøy for å bygge digitale tjenester fra rettskilde til vedtak — for én virksomhet, med sporbarhet innebygd.**

> **Status:** v0.3 — ontologien for Vilkår/Regel/Unntak er låst (2026-07-23), og siden har appen fått
> et fullt saksbehandler-grensesnitt (`src/RegelIde.Web`), en virksomhetskatalog med roller og
> relasjoner — alle strukturutsagn (relasjoner, medlemskap, rolleinnehav, kompetanse, områder,
> organtilhørighet, klassenivå) i én typestyrt kanttabell med hjemmel eller kilde utenfor korpus,
> avgrensning og polaritet (issue #311); begrepene med gruppefunksjon er typet som klasse/rolle/område,
> virksomheter har en aktørtype, og organer som Stortinget og Kongen i statsråd er virksomheter (#310/#311), en aktørkø (`/aktorko`, #440) som viser hvert ukjent navn i lovteksten én gang, med forekomstene per rettskilde og et hjemmelforslag, og der én godkjenning oppretter aktøren (eller klassen, rollen eller området), navneformen med hjemmel eller «hjemmel mangler» og tagger for alle forekomstene i én transaksjon, og der relasjonene i forhåndsklassifiseringen (rolle innehas av, organ i, underklasse av …) skrives som strukturkanter med én knapp per relasjon, alltid som forslag (#469), en navnekandidat-veiviser som fanger opp alle disse ved sveip AV manuell
> tagging, og en familie KI-forslagstjenester (begrep/tjeneste/handling, alltid med et menneske i
> godkjenn/avvis-loopen — se `docs/14-byggesteg5-teknisk-design.md`). Se
> [`docs/00-endringslogg-v0.1.md`](docs/00-endringslogg-v0.1.md),
> [`docs/00-endringslogg-v0.2.md`](docs/00-endringslogg-v0.2.md) og
> [`docs/00-endringslogg-v0.3.md`](docs/00-endringslogg-v0.3.md) for hva som er endret og hvorfor.
> **[`docs/25-funksjonsoversikt.md`](docs/25-funksjonsoversikt.md) er nærmeste ting til en sannhet
> om hva som faktisk finnes i appen akkurat nå** — denne READMEen gir bare et førsteinntrykk.

Regel-IDE er referanseimplementasjonen av **Kildelaget** og **Regellaget** i [`digital-rettsstat`](https://github.com/FinnurO/digital-rettsstat) — verktøyet en virksomhet (f.eks. en kommune eller et direktorat) bruker til å gå fra rettskildetekst til en kjørbar, forklarbar og sporbar tjeneste. Bygget bevisst for **tverrfaglige team** (tjenestedesignere, jurister, fagansvarlige/saksbehandlere, utviklere) i samme verktøy, ikke for én rolle — jf. `digital-rettsstat` prinsipp 7. Testcase gjennom hele spesifikasjonen er **alminnelig skjenkebevilling** (alkoholloven) — samme regelverk som Helsedirektoratets "Alkoholfloken"-arbeid, omtalt i `digital-rettsstat/docs/04-norske-case.md`.

## To metaforer (begge gjelder samtidig)

- **Kompileringsplattform for digital forvaltning** — arkitekturen: rettskilder → begreper → vilkår/regler → data → kjørbar kode → saksbehandling → forklaring → vedtak.
- **IDE for juridiske regler** — brukeropplevelsen: navigator, editor, referanser, validering, AI-assistent, eksport, historikk, publisering.

Digital-rettsstats `06-regellaget.md` skiller mellom **Lag 1-editoren** (tekst — rettskildebiblioteket, kap. 4.3 under) og **Lag 2-editoren** (regel — vilkårs-/regeltreet, kap. 4.4). Regel-IDE er begge i samme skall, fordi begge skal brukes av de samme tverrfaglige teamene (prinsipp 7).

## Strukturmodellen for forvaltningen

Hvem som finnes i forvaltningen, hvordan de henger sammen og hvem som har hvilken myndighet, hentet ut
av lovteksten med hjemmel på hver kobling: seks typer (rettssubjekt, organ, organisatorisk enhet, rolle,
klasse, område) og åtte koblinger, testet mot en fasit på 1 825 utsagn fra fem lover. Fasiten er også lastet inn i
appen (#387): det som kan knyttes til aktører i katalogen, står som «fra fasiten, faglig vurdert, ikke uavhengig kontrollert»
(`POST /api/fasit/strukturmodell/import`, docs/33 §5.12). Områderegisteret (#312) gir
fylker og kommuner fra Kartverket, domstolstrukturen fra inndelingsforskriften, statsforvalterne og helseregionene,
og svarer på «gitt kommune X: hvilket fylke, hvilken tingrett, statsforvalter og RHF?». Svaret står også på kommunens egen side, med
kjeden og det svakeste premisset (#390, docs/33 §5.13). Lettlest innføring
for lesere uten forkunnskap: [finnuro.github.io/regel-ide/strukturmodell/](https://finnuro.github.io/regel-ide/strukturmodell/).
Hvert utsagn har (#367) en **kunnskapsstatus** (tekstfunn, normalisering, fortolkning, avledet …) atskilt fra **godkjenningen**,
historikk (en revisjon gir en ny rad), og hjemmelen peker på den versjonerte noden, så resynken kan flagge «hjemmel endret».
Konverteringen av en rettskilde lastes (#313) inn som forslag i en forslagskø: et menneske godkjenner eller avviser, og en avvisning
blir stående som historikk i stedet for å slettes. Før forslagene kjøres et aktørsveip (#378) som viser hvilke aktører som er kjent,
og generiske omtaler («styret», «departementet») er navneformer for hele korpuset der betydningen bindes per rettskilde.
Uten binding gir en standardregel svaret (#394): «departementet» er lovens ansvarlige departement etter ressortfordelingen (Lovdatas felt
som sekundær kilde), «statsforvalteren» og «kommunen» er klassene — med kilden og premissene synlige i lovteksten.
En klasse kan ha kompetanse og roller, lest distributivt (#418): «Kommunen kan gi lokal forskrift» gjelder hver kommune, og aktørsiden
viser kompetansen kommunen har via klassen og rollen («lokal barnehagemyndighet»), aldri sterkere enn premissene.
Klassene kommune, fylkeskommune og departement (#442) har hver en medlemsregel, og medlemskapet regnes ut: de 357 kommunene og de 14
fylkeskommunene via territoriekanten til sitt område (fylkeskommunen med hjemmel i kommuneloven § 3-1, ikke statsforvalteren og ikke Oslo), og de
16 departementene via organiseringsvedtakene. En klasse skal ha minst hjemmel eller medlemsregel, og kan ha begge.

## Åpen tjenestekatalog (pilot: alvorlig sykt barn)

Tolv rettigheter for familier med alvorlig sykt eller funksjonshemmet barn (pleiepenger, opplæringspenger, omsorgsdager, hjelpestønad,
grunnstønad, hjelpemidler, pasientreiser, avlastning, omsorgsstønad, BPA, barnekoordinator og individuell plan) er mastertjenester med hjemmel
ned på ledd, ansvarlig, klageinstans og vilkår (`data/fasit/tjenester/sykt-barn.json`, to juristrunder, presisjon 0,93). Eksporten
(`POST /api/katalog/apen/eksport`) skriver dem som CPSV-AP-NO 1.2 i JSON-LD med en DCAT-katalog til `nettside/katalog/tjenester/`, som
publiseres på [finnuro.github.io/regel-ide/katalog/tjenester/](https://finnuro.github.io/regel-ide/katalog/tjenester/). Det CPSV-AP-NO ikke
dekker, står i utvidelsen `ri:`. Se [`docs/38`](docs/38-pilot-sykt-barn-apen-tjenestekatalog.md) (prosjekteierens avgjørelse 2026-12-11).

**Stabile URI-er for mastertjenestene** (docs/43, 2027-01-02). De 337 felles tjenestene og tilleggstypene til kommunene, fylkeskommunene og
statsforvalterne har hver sin URI, `https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>` (for eksempel `…/id/tjeneste/bhg-plass` og
`…/id/tjeneste/fk-vgo-inntak`), med en side og CPSV-AP-NO i JSON-LD (`<nøkkel>.jsonld`). Nøkkelen følger ikke navnet og har ingen aktør i seg.
En URI gjenbrukes aldri, og en flyttet eller avviklet tjeneste beholder sin med status. Registeret er
[`data/mastertjenester/uri.json`](https://finnuro.github.io/regel-ide/data/mastertjenester/uri.json), og skriptet er
`nettside/tools/eksporter-tjeneste-uri.py`. Appen viser URI-en på tjenestesiden og i listene, som lenke med kopier-knapp; en instans hos en
kommune viser masterens URI som «Felles tjeneste» (docs/43 §7).
Norge er et område av typen rike (Grl. § 1, #463), og fylkene og Svalbard er deler av det. Staten er en egen aktør (rettssubjekt), og
departementene er organer for den (avledet av medlemskapet i klassen departement). Navneformen «staten» har en ordsperre: «den anmodede
staten», «staten der …», «EØS-staten» og konvensjonstekst betyr ikke den norske staten og tagges ikke.
Statsrådet er et eget organ ved siden av Kongen i statsråd (opprettet ved Grl. § 12 første ledd, #486), med rollen statsråd som medlemmer.
«regjeringen» er ikke navneform for noen av dem:
hver forekomst tagges for seg etter ordlydsregler (fremmed stat, generisk konvensjonsstat, ikke aktør, rollen statsråd, funksjonen,
«Regjeringens res.»), og resten er slutninger et menneske avgjør. En tagg per forekomst har samme status som en binding og går foran
bindingen for noden; er bare noen av forekomstene i noden tagget, er svaret «flertydig».
En aktørs identitet (#385) er lovens navn — den gjeldende navneformen — og aktørtypen, begge modellutsagn med grunnlag og godkjenning;
organisasjonsnummer og registernavn fra Enhetsregisteret er attributter. Navneformer foreslås fra lovteksten, og et navnetreff gir
navneformen en kilde og en tagg på nøyaktig spenn.
Aktørsiden er samlet (#441): kortet «Hjemmel for aktøren» står øverst og svarer på hvorfor aktøren finnes — R oppretter først, så en
navneform med `hjemmel_art`, så den gjeldende navneformen i et organiseringsvedtak — med sitat, kunnskapsstatus og «Godkjenn hjemmelen»
(navneformen og R oppretter i én transaksjon). Mangler hjemmelen, står hullet med «mest omtalt i» (bare utsagn og taggede forekomster) og
det som finnes (klasse og register). Under står de andre rettskildene som relasjoner, én rad per rettskilde med kompetanse, plikt, oppgave,
annet og ventende forslag, og for en kommune utsagnene via klasse for seg (`GET /api/virksomheter/{id}/hjemmel` og `/rettskilder`).
Organiseringskildene (#395): rettskildene er klassifisert etter disposisjonstype (oppretting, navneendring, nedleggelse, omorganisering,
overføring/ressortfordeling, delegering, instruks, ikrafttredelse, regulering) og kildeform (konsolidert eller kunngjort), og kunngjorte
organiseringsvedtak fra Norsk Lovtidend avd. I (2001–) er importert gjennom samme parser. Av dem bygges departementenes livsløp —
opprettelse, navnebytter med utgåtte navneformer, og ressortfordelingen (hvilket departement som forvalter hvilken lov) — som forslag. Vedtakene
fra 1990–1998 leses fra de konsoliderte tekstene, og etterfølgerne viser omfanget (antall lovdeler) (#397). Kunngjorte vedtak fra før 2001
finnes ikke i Lovdatas åpne data.
Spesifikasjonen og målingene: [`docs/33-strukturmodell-aktor-omrade-kompetanse.md`](docs/33-strukturmodell-aktor-omrade-kompetanse.md)
(arbeidsplanen er epic #318).

**Funn til vurdering** (#429): et register i appen (`/funn`) over steder der rettskildene ikke stemmer med seg selv eller med
virkeligheten — mulig motstrid, uklarheter og hull, og utgåtte aktører. Et funn går fra oppdaget via juristvurdert (juristen prøver først
å forklare det bort, og hver prøvd bortforklaring står på funnet) til godkjent for publisering eller forklart bort. Bare de
publiseringsansvarlige (`RegelIde:Funn:Publiseringsansvarlige`, tom som standard) kan godkjenne, og nettsiden
([finnuro.github.io/regel-ide/funn/](https://finnuro.github.io/regel-ide/funn/)) viser bare det frosne innholdet som ble godkjent
(docs/33 §5.15, docs/09 §49). Maskinregelen for utgåtte aktører (`POST /api/funn/maskinregel/utgatt-aktor`, tørrkjøring som standard)
foreslår ett funn per rettskilde og aktør der en gjeldende kilde fortsatt bruker et navn på en nedlagt aktør eller et utgått navn.

## Dokumenter

**35+ dokumenter i `docs/` — [`docs/README.md`](docs/README.md) er den levende, oppdaterte indeksen**
(hva som er BINDENDE/REFERANSE/SPESIFIKASJON/LEVERT/REFERAT, og når hvert dokument sist ble
verifisert mot koden). Tabellen under er kun et førsteinntrykk til de mest sentrale dokumentene —
ved motstrid, stol på `docs/README.md` og selve koden, ikke denne listen.

| Dokument | Innhold |
|---|---|
| [`docs/01-referansemodell.md`](docs/01-referansemodell.md) | Begrepsapparatet (regelkilde → regel → vilkår → fakta → beslutning), inkl. den låste Vilkår/Regel/Unntak-ontologien (§5), skjønn/avklaringsbehov (§6.1) og Vedtak/skjønn-presiseringene. **Les denne først.** |
| [`docs/02-produktkrav.md`](docs/02-produktkrav.md) | Funksjonelle krav: skjermer, akseptkriterier, roller. PRD-nivå. |
| [`docs/03-domenemodell.md`](docs/03-domenemodell.md) | Entiteter og relasjoner, RBAC-matrise, livssykluser, publiseringsmodell, hendelsesmodell. |
| [`docs/04-api-kontrakter.md`](docs/04-api-kontrakter.md) | Systemgrensesnitt: hvilke operasjoner finnes (ikke full OpenAPI ennå). |
| [`docs/05-arkitektur-og-nfk.md`](docs/05-arkitektur-og-nfk.md) | Teknologivalg, eksportformater, ikke-funksjonelle krav, tekniske risikoområder. |
| [`docs/06-veikart.md`](docs/06-veikart.md) | Faseplan — rekkefølgen vi faktisk bygger i, og hvorfor. |
| [`docs/09-design-konvensjoner.md`](docs/09-design-konvensjoner.md) | **BINDENDE.** Designsystemet i praksis: temaoppsett, tokens, Card-alltid-rendret-mønsteret (§14), navigasjonsmønster. Les FØR ny UI. |
| [`docs/14-byggesteg5-teknisk-design.md`](docs/14-byggesteg5-teknisk-design.md) | KI-agentene: forslagsmønsteret (kø → godkjenn/avvis → proveniens med `AiForslagVersjon`/`GodkjentAv`) som `Begrepsforslag`/`Tjenesteforslag`/`Handlingsforslag` og navnekandidat-oppdagelsen alle følger. |
| [`docs/20-virksomhetskatalog-og-rollemodell.md`](docs/20-virksomhetskatalog-og-rollemodell.md) | Virksomhetskatalogen. Tildelinger, relasjoner og gruppemedlemskap er siden #311 strukturkanter — se `docs/33` §4.3. |
| [`docs/25-funksjonsoversikt.md`](docs/25-funksjonsoversikt.md) | **Nærmeste ting til en sannhet om hva som faktisk finnes i appen i dag.** |
| [`docs/32-formal-roller-og-sporsmal.md`](docs/32-formal-roller-og-sporsmal.md) | **BINDENDE.** Formålet, rollene, og §3-spørsmålene (S1–S9) modellen skal kunne besvare — hvorfor dette bygges. |
| [`docs/design-canvas/`](docs/design-canvas/) | 16-artboard visuell designreferanse (Claude Design-canvas), publisert som Artifact — brukt som fasit ved nye skjermer. |
| [`prototyper/`](prototyper/) | Interaktive HTML-mockuper fra Claude Design — frontend-siden, holdt bevisst atskilt fra det tekniske designet i `docs/`. |
| [`historikk/`](historikk/) | Det opprinnelige kravspesifikasjons-kildedokumentet (v1.0), beholdt for sporbarhet — ikke gjeldende krav. |
| [`nettside/`](nettside/) | Den offentlige forklaringssiden ([finnuro.github.io/regel-ide](https://finnuro.github.io/regel-ide/)), statisk generert fra ekte data (se `nettside/tools/eksporter-data.ps1`). Egen sak/label `nettside-tilbakemelding` for tilbakemeldinger på den. |

## Eksterne lister: feil i regelverket

Lista «Feil i lovverket» fra forvaltningstvilling.no (Apache-2.0, laget med KI, «ikke validert») er importert som innspill med måling
(prosjekteierens avgjørelse 2027-01-01): koblet til korpuset med ELI og paragraf, og målt per feiltype av to juristagenter. Henvisning, navn og
ordlyd holder terskelen og publiseres som «målt sikre mulige feil»; tall, instruks og logikk står som usikre innspill. Se
[`data/fasit/eksterne/forvaltningstvilling/`](data/fasit/eksterne/forvaltningstvilling/README.md) og
[finnuro.github.io/regel-ide/feil-i-regelverket/](https://finnuro.github.io/regel-ide/feil-i-regelverket/).

## Kjøre lokalt

Forutsetter .NET 10 SDK, Node.js, og Docker eller Podman.

1. **Start database** (fra repo-roten, matcher connection string i `src/RegelIde.Api/appsettings.json`):
   ```
   docker compose up -d
   ```
   (eller `podman compose up -d` / `podman-compose up -d`).

2. **Kjør migrasjoner** (kun første gang, og etter at noen har lagt til en ny migrasjon):
   ```
   dotnet ef database update --project src/RegelIde.Data --startup-project src/RegelIde.Data
   ```
   Krever `dotnet-ef`-verktøyet (`dotnet tool install --global dotnet-ef` hvis det ikke finnes fra før). API-et migrerer IKKE databasen selv ved oppstart.

3. **Start API-et** (fra repo-roten):
   ```
   dotnet run --project src/RegelIde.Api
   ```
   Lytter på `http://localhost:5187`.

4. **Start frontend** (i et eget terminalvindu):
   ```
   cd src/RegelIde.Web
   npm install   # kun første gang
   npm run dev
   ```
   Lytter på `http://localhost:5173`.

5. **(Valgfritt) Ekte KI-modell** — uten dette kjører KI-forslagsfunksjonene på en deterministisk stub. Sett `RegelIde:KiAgent:Leverandor`/`BaseUrl`/`Modell`/`ApiKey` via `dotnet user-secrets` fra `src/RegelIde.Api` (aldri i en committed fil) — se [`docs/14-byggesteg5-teknisk-design.md`](docs/14-byggesteg5-teknisk-design.md).

## Forhold til søsterrepoer

- **[`digital-rettsstat`](https://github.com/FinnurO/digital-rettsstat)** — rammeverket og charteret dette verktøyet realiserer (Lag 1–2 + tverrgående sporbarhet).
- **[`forklaringsmodell-api`](https://github.com/FinnurO/forklaringsmodell-api)** — kjøretidsmodellen for Sak/Faktum/Vurdering/Vedtak. Regel-IDE er *forfatterverktøyet*; `forklaringsmodell-api` er (deler av) *kjøretiden* som konsumerer det Regel-IDE produserer (eksporterte regel-/vilkårsdefinisjoner, kodelister, begreper).
- **[`forer-legeerklaering`](https://github.com/FinnurO/forer-legeerklaering)** — en konkret PoC på et annet fagområde; brukes som sanity check på at begrepsapparatet ikke er skjenkebevilling-spesifikt.

## Kilder lagt til grunn

- Dag Wiese Schartum, *Lovgivning i et digitalt samfunn* (CompLex 1/2025, Senter for rettsinformatikk/UiO) — særlig kap. 7 (automatiseringsvennlige begreper/opplysninger/behandlingsregler/strukturer) og kap. 5 (lovgivningsprinsipper: forklarbarhet, forståelighet, innbygging av rettsprinsipper og -regler).
- `digital-rettsstat` — rammeverk, veikart og kunnskapsgrunnlag (Rules as Code / Better Rules).
- Ekstern kravspesifikasjonsvurdering (v1, se [`docs/00-endringslogg-v0.1.md`](docs/00-endringslogg-v0.1.md)) — pekte på manglende RBAC-matrise, publiseringsmodell, API-kontrakter, livssyklusdiagrammer og eksplisitt DAG-krav. Alle er adressert i denne restruktureringen.

## Lisens

Koden er lisensiert under [MIT](LICENSE). Data, dokumentasjon og nettsideinnhold er lisensiert under [Norsk lisens for offentlige data (NLOD) 2.0](LICENSE-NLOD.md). Innhold fra andre, som lovtekst fra Lovdata og dokumenter fra kommuner og etater, beholder sine egne vilkår. Se [LISENS.md](LISENS.md).

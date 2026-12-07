# ARBEIDSSTATUS

Arbeid som er I GANG (CLAUDE.md §12). Slettes når alt er landet.

## Strukturmodell-epicen #318 (startet 2026-10-07)

Retning fra Johann 2026-10-07: bevis at aktør-, område- og kompetansemodellen bærer et utvalg rettskilder
før mer arbeid på tjenester, handlinger og regler. Designgrunnlag: `docs/33`.

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #306 fasit + docs/33 | — | **Landet** (#319) | Sitater maskinelt sjekket mot base; `designtest.py` gjengir docs/33 §6 |
| #317 S8–S9 i docs/32 | — | **Landet** (#320) | Kun docs |
| #307 mønsterkonvertering | — | **Landet** (#321) | Strukturfasit 19/19; 93,8 % presisjon / 45,3 % gjenfinning |
| #308 KI-konvertering | — | **Landet** (#322) | Data.Tests 909/909; KI 34,4 % / 19,2 %, union 57,2 % / 52,1 % (én live-kjøring) |
| #309 fasitgjennomgang | — | Venter på Johann: arket er https://claude.ai/artifact/KCkiu3gWhyoCSCi2hXRVqG (80 utsagn + 54 negative + 30 aktører, seed 309). Vurderinger leses med ArtifactData, samling `vurderinger` | Lagring testet med én skrevet/lest/slettet rad |
| #310 nodetype-akse | — | **Landet** (#323). Migrasjonen kjørt mot lokal `regelide` | Data 904/904, Api 340/340, tsc + vitest 77/77, kaldt i nettleseren |
| #311 kanttabell | — | **Landet** (#329). Migrasjonen `20261007202146_InnforStrukturkanttabell` er kjørt mot lokal `regelide` (29 → 29 kanter, gamle tabeller droppet) | Data 918/918, Api 333/333, tsc + vitest 77/77, kaldt i nettleseren (VirksomhetDetalj, BegrepDetalj, veiviser steg 4) |
| #330 kodeharmonisering | — | **Landet** (#333) | Se #330 |
| #312 områderegister | — | **Landet** (#342). Domstolkantene er forslag og venter på samlet godkjenning | Se #312 |
| #345 lagmannsrett + sogner-kjeden | — | **Landet** (#346). Seeden er kjørt mot lokal `regelide`: 6 lagmannsrett → lagdømme og 28 tingrett `sogner_til` lagsogn som forslag, 357 utflatede lagsogn → kommune slettet gjennom tjenesten. 467 forslag venter på samlet godkjenning. Herøy 1515 og Våler 3114 har kommunenummer og territoriekant | Data 952, Api 337, tsc + vitest 77. Oppslaget for alle 357 kommuner er likt grunnlinjen før endringen (0 avvik). Kaldt i nettleseren: Karasjok og lagsogn Finnmark |
| #341 kompetanse med motpart | — | **Landet** (#351). Migrasjonen `KompetanseMedMotpart` er kjørt mot lokal `regelide`: 1261 → 1261 kanter, 3 R `klageinstans_for` → K `klage`, 19 M/I fikk hjemmelsstedet som `hjemmel_eid`. Fasiten konvertert med `konvertering-341-kompetanse.py` | Data 974/974, Api 338/338, tsc + vitest 77/77. Kaldt i nettleseren: Energiklagenemnda og RME |
| #352 rester etter #341 (oppnevningsfamilien, anke, forelegging, godkjenning, `settes_med`) | — | **Landet** (#354). Migrasjonen `OppnevningsfamilienOgRester` er kjørt mot lokal `regelide` (Down prøvd og snudd nøyaktig, så kjørt på nytt): 1261 → 1261 kanter (ingen lokale kanter med de flyttede kodene), konfigurasjonen 49 → 46 typer (−R velger, −R ankeinstans_for, −K utpeking, −K ansettelse, +G settes_med), familie personell 4 → 0. Fasit og KI-utdata konvertert med `konvertering-352-oppnevning.py` (1797 → 1797, 1043 → 1043). Hovedøktens tolkninger Johann må bekrefte: avsetting i familien oppnevning, undertype `anke`, at u16/u18 ikke er konvertert | Data 989/989, Api 339/339, tsc -b + vitest 77/77. Kaldt i nettleseren: Energiklagenemnda → «Legg til relasjon eller kompetanse» (familien Oppnevning, forelegging = kontroll, ingen velger/ankeinstans/utpeking/ansettelse; undertype-feltet for oppnevning og overprøving, ikke for klage) |
| #353 plikt overfor motpart (P) og nodetypen ordning | — | **Landet** (#358). Migrasjonen `PliktOgOrdning` er kjørt mot lokal `regelide` (Down prøvd og snudd nøyaktig, så kjørt på nytt): 1261 → 1261 kanter, konfigurasjonen 46 → 54 typer (P ×6, R forvaltes_av, G tilhorer), 0 kanter flyttet. Fasit og KI-utdata konvertert med `konvertering-353-plikt.py` (1797 → 1798, 77 til plikt etter juristgjennomgangen; 1043 → 1043, 43 til plikt). Folketrygden → ordning, forvaltes_av Helsedirektoratet slått opp i folketrygdloven § 21-11 a første ledd (kap. 5). Ingen data (Folketrygden, plikter) er lagt inn i den lokale basen. Hovedøktens tolkninger Johann må bekrefte: se PR-en | Data 1018/1018, Api 340/340, tsc -b (fersk .tsbuildinfo) + vitest 97/97. Mønster P 58,1/23,4 %, alle 92,7/48,2 %. IKKE åpnet kaldt i nettleseren (preview_start starter hovedrepoet, og basen var stoppet) |
| #355 avslutning speiler innsetting (avsetting/oppsigelse/avskjed, utnevning, konstitusjon, tilbakekall), forelegging etter rettsvirkning, ankeinstans avledet, ankeadgang i regellaget | — | **Landet** (#360). Migrasjonen `AvslutningSpeilerInnsetting` er kjørt mot lokal `regelide` (Down prøvd og snudd nøyaktig, så kjørt på nytt): 1261 → 1261 kanter, konfigurasjonen 54 → 53 (−K forelegging), 0 K forelegging-kanter, 1 proveniensrad. Fasit og KI-utdata konvertert med `konvertering-355-avslutning.py` (1798 → 1809, inkludert juristrundens 16 aksepterte rettinger; 1043 → 1043). Leksikon 2026-10-09.3. Ingen data (anke-kanter, klasse «tingrett») er lagt inn i den lokale basen | Se PR-en: Data- og Api-suitene, tsc -b + vitest, kald API-sjekk. Mønster 92,7/47,9 %, KI 36,5/21,1 %, union 58,2/55,4 % (samme prediksjoner, fasiten +11 rader) |
| #356 konverteringsrester etter #341/#352 (oppretting, «kan ikke delegeres», beslutning, delegeringsunntak som avgrensning, juristkortene fra #356 og #309) | `fasit-rester` | **PR #364 åpen, venter på Johann (§19). Ikke merget.** `konvertering-356-fasitrester.py` (regler R0–R8, kortene R9, juristrunden R10) kjørt på fasit (1 809 → 1 802) og KI-utdata (1 043 → 1 042), idempotent (andre kjøring: 0 endringer). Ingen migrasjon: lokal `regelide` har ingen kanter rettingene gjelder. Juristrunden: 74 kort, 23 innvendinger, 21 akseptert, 2 delvis — godtatt i runde 2. Åpent for hovedøkta: familie for eierstyring (hfl § 16, u51/u56); domstolloven:u263 venter på Johann | Data- og Api-suitene, Strukturfasit-målingene regenerert (mønster 92,5/47,9 %, KI 36,8/21,3 %, union 58,2/55,6 %). Ingen UI berørt |
| #361 tekst etter en liste → avslutningsnode | `korpus-avslutningsnode` | **PR åpen, venter på Johann (§19). Ikke merget.** AK 1–6, 8, 9 bygget. **AK7 (fasit/KI-utdata) gjenstår** og bygges etter #356 — `data/fasit/strukturmodell/**` og FORMAT.md er IKKE rørt. Lokal `regelide`: energiloven og forvaltningsloven er re-importert fra lagret rå-HTML via vanlig importvei (v2 → v3, 2 + 2 nye avslutningsnoder, taggene flyttet uten gjennomgangsflagg). v3 har AKN fra et tidligere utkast (intro-form), så neste resynk gir v4 med identiske noder | Kildekonvertering 153/153, tsc -b + vitest (se PR-en). Korpus (5 877 bulkfiler): 2 139 avslutningsnoder i 580 dokumenter, 0 nye parserfeil. Lokal base mot ny parser: domstolloven 3, energiloven 2, helse- og omsorgstjenesteloven 1, forvaltningsloven 2 endrede ledd + like mange nye avslutningsnoder, sameloven og spesialisthelsetjenesteloven 0 |
| #367 utsagnsstatus + #335 delegeringsadgang (én migrasjon) | `utsagnsstatus` | **PR åpen, venter på Johann (§19). Ikke merget.** Migrasjonen `UtsagnsstatusOgDelegeringsadgang` er kjørt mot lokal `regelide` (Down prøvd og snudd nøyaktig — sjekksummer for kanter, tagger, begreper, proveniens og typekonfigurasjon identiske — så kjørt på nytt): 1261 → 1261 kanter, 467 foreslatt_av_ai → maskinelt_foreslatt, 794 validert → godkjent, hjemmel_node_id på 494/494 kanter med eId (767 uten eId = kilde utenfor korpus), 0 kanter med delegerbar, navneform «Kongen» med 7 tagger (5 står på «Kongen i statsråd»), fvl-kategori 6 typer med gjelder_fra 1970-01-01. Fasit og KI-utdata konvertert med `konvertering-367-utsagnsstatus.py` (idempotent) | Se PR-en |
| #368 oppgave/funksjon (kategori F) | `oppgave-funksjon` | **PR åpen, venter på Johann (§19). Ikke merget.** Kategori F med ni typer, migrasjonen `OppgaveFunksjon` (kjørt mot lokal `regelide`: 1 303 → 1 304 kanter), juristrunden på 193 kandidater (`juristrunde-368-oppgave.json`), `konvertering-368-oppgave.py` (fasit 1 802 → 1 825, KI 1 042 → 1 051), leksikon 2026-10-16.2, UI-seksjoner. Johann 2026-10-16: `oppgave-sorge-for` fjernet; innsats-type og tjenestesektor som bærer avgjøres i #375. Venter på #379 (CI), så rebase | Se PR-en |
| #384 pilotklar: klassen «kommune» + bindinger som følger verket | `pilotklar` | **PR åpen, venter på Johann (§19). Ikke merget.** Migrasjonen `KlasseKommuneOgUtledetMedlemskap` er kjørt mot lokal `regelide` (begreper 1160 → 1161); seeden la inn 1 forslag «kommunene» (reindriftsloven) → «kommune» (kanter 1304 → 1305), proveniens +2. 357/357 kommuner utledet, 0 bindinger å flytte | Filtrerte Data- og Api-tester, tsc -b + vitest 110/110, kald API-sjekk på 5387 og kort nettleserkontroll av begrepssiden |
| #387 oppfølging (lav sikkerhet → manuelt forslag, fasiten som bekreftelse) | `fasit-oppfolging` | **PR åpen, venter på Johann (§19). Ikke merget.** #413 er flettet. Kjørt mot lokal `regelide` 2026-10-27: de 2 radene med lav sikkerhet revidert til `manuelt_foreslatt`/`uavklart` (3 rader foreldet, ingenting slettet), 401 bekreftelser i `strukturkant_bekreftelser`. Ny kjøring: 351 uendret, 0 nye bekreftelser | FasitimportTests 8/8, kald API-sjekk på 5387 |
| #385 aktøridentitet (lovens navn primært, registeret attributt; veiviseren med grunnlag og status) | `aktoridentitet` | **PR #392 åpen, venter på Johann (§19). Ikke merget.** Migrasjonen `Aktoridentitet` er IKKE kjørt mot delt `regelide` — bare mot en kopi (`regelide_385`, slettet etter kaldsjekken). Forslagene (31 gjeldende navneformer) og etterfyllingen (53 kilder, 103 tagger) er derfor ikke i delt base; de kjøres fra aktørlisten etter fletting | Filtrerte Data-tester (201) + full Data-suite lokalt, Api 341, tsc -b + vitest 114, kald API-sjekk på 5387 og nettleser på 5373 (veiviseren: Tilsynsutvalget og «styret»; aktørsiden for Domstoladministrasjonen) |
| #386 organer som rolle-/klassebegrep → aktører; ny aktør med bare navn får gjeldende navneform | `organer-som-aktorer` | **PR åpen, venter på Johann (§19). Ikke merget.** Ingen migrasjon. Juristrunden (2 runder, 5 kort, ingen uenighet). Skrevet i delt `regelide` 2026-10-27: Tilsynsutvalget for dommere som aktør (+1 virksomhet, +2 navneformer og 1 aktørtype som `manuelt_foreslatt`, rollen `7c51e6dc` erstattet, 1 tagg flyttet og utvidet, 21 nye tagger), 1 I innehar RME → reguleringsmyndighet (energiloven, forslag), 2 K-forslag fra rollen «departementet» avvist, hjemmel på 3 begreper (`opprydding-386-hjemler.sql`). Oppfølgingssakene (K4-omgjøringen, svakeste-premiss-bruddene) er IKKE opprettet: `gh issue create` ble avslått av auto-modus; tekstene står i PR-en | Data-filtrert 124 + 3 nye, Api 341/341, tsc -b, kald API-sjekk på 5387 og nettleser på 5373 (aktørsiden for Tilsynsutvalget) |
| #316 erstattede versjoner | — | Johann valgte **(a)** noder → `erstattet` + importfiks, og data-opprydding i samme sak. Kjøres etter #310/#311 | Kartlegging i kommentar på #316 |

**Johanns bindende beslutninger 2026-10-07:** #310 reklassifiseringslista godkjent som foreslått; #311 = A;
#309 = Johann gjennomgår selv (innføring lagt i arket); #317 = S8–S9; #316 = (a) + opprydding; #307 treffregel = tekstform ∪ varianter,
case-insensitivt; organer ligger som Virksomhet (Stortinget fra Brreg 971524960, «Kongen i statsråd» uten orgnr, hjemmel Grunnloven);
#311 kilde utenfor korpus har type (kgl_res|instruks|tildelingsbrev|vedtekter|styrevedtak|forarbeider|nettside_annet) og
dokumentasjon (primaer|sekundaer), begge påkrevd uten hjemmel og NULL med.

**Rekkefølge for migrasjoner (ikke stable, §15):** #310 → #311 → #330 → #312 → #316 (Johann 2026-10-08: #330 før #312).

## Klassene fylkeskommune og departement #442 (sak 1 av 3, startet 2026-11-05)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #442 klassene fylkeskommune og departement, «minst hjemmel eller medlemsregel», arkivering av «kommunene» | `klasser-fylkeskommune-departement` | **PR åpen, venter på Johann (§19). Ikke flettet.** Migrasjonen `KlasserFylkeskommuneOgDepartement` (bare CHECK) og skrivingen (`POST /api/klasser/fylkeskommune-departement?skriv=true`) er IKKE kjørt mot delt `regelide`; hovedøkta kjører dem etter fletting. Tørrkjøringstallene mot delt base (bare SELECT): 2 klasser, 14 territoriekanter, 7 medlemskanter, 1 arkivering | `KlasseoppsettTjenesteTests` og de berørte Data-testene lokalt, Api-suiten lokalt (DI), tsc -b. Kopien `regelide_klasser`: skrevet to ganger (idempotent), 14 og 16 medlemmer, kaldsjekk i nettleseren (5387 + 5473), kopien slettet |

## Norge, staten og departementene #463 (sak 2 av 3, startet 2026-11-17)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #463 Norge (rike), staten med ordsperre, departementene organer for staten (G har_organ), juristrunden om «regjeringen» | `norge-staten` | **PR åpen, venter på Johann (§19). Ikke flettet.** Migrasjonen `NorgeRike` (bare CHECK) og skrivingen (`POST /api/norge-staten?skriv=true`) er IKKE kjørt mot delt `regelide`; hovedøkta kjører dem etter fletting (etter #442-skrivingen, som alt er kjørt). Tørrkjøringstallene mot delt base (bare SELECT): 1 område, 16 O-kanter, staten med navneform og aktørtype, 16 G-kanter | `NorgeStatenTjenesteTests`, `OrdsperreTests` og de berørte Data-testene lokalt, Api-suiten lokalt (DI), tsc -b. Kopien `regelide_norge`: skrevet to ganger (idempotent), ordsperren målt (579 av 2 511 sperret etter Johanns avgjørelse om «hvis» 2026-11-18); ny kaldsjekk i `regelide_norge2` 2026-11-20, slettet, kaldsjekk i nettleseren (5487 + 5473), kopien slettet |

## «regjeringen»: statsrådet og tagg per forekomst #486 (startet 2026-11-20)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #486 statsrådet som organ, tagg per forekomst med samme status som en binding (juristens vilkår 1–3), ordlydsreglene, resten som slutning | `regjeringen` | **PR åpen, venter på Johann (§19). Ikke flettet.** Migrasjonen `ForekomstbindingOgLesning` (to kolonner og CHECK-er på `navneform_bindinger`) og skrivingen (`POST /api/regjeringen?skriv=true`) er IKKE kjørt mot delt `regelide`; hovedøkta kjører dem etter fletting. Delt base bare lest (samme 239 noder som kopien). Fordelingen: 98 regeltagger, 170 slutninger av 268; 14 uten tagg (ingen eier) | `RegjeringenOrdlydsreglerTests`, `RegjeringenTjenesteTests` og de berørte Data-testene (134) lokalt, Api-suiten lokalt (355, DI), tsc -b. Kopien `regelide_regjeringen`: skrevet to ganger (idempotent), andre navneformer målt før og etter (uendret, aktørkøen 189 → 188), juristmåling 2 runder (20 kort, ingen uenighet igjen), kaldsjekk i nettleseren (5687 + 5373), kopien slettet. Johanns avgjørelser 2026-11-20 bygget (hjemmel § 12 som oppretting, rollebegrepet «statsråd» med G har_medlemmer, 14 utagget som hull), juristrunde j1–j4 (j3 akseptert), ny kaldsjekk i ny kopi, slettet |

## «statsråd»: ordsperre og tagg per forekomst, Refs #486 (startet 2026-11-25)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| PR 1: ordsperren for «statsråd» og «statsrådet» (fire brukssteder, målingen), docs/33 §5.19.2 | `statsrad-ordsperre` | **Flettet** (#510, 01ed8a0, prosjekteieren 2026-11-26). Ingen migrasjon, ingen skriving | `OrdsperreTests`, `AktorkoreglerTests`, `BegrepsforekomstTjenesteTests`, `StatsradOrdsperreLasterTests` lokalt. Kopien `regelide_statsrad` (API 5587): «statsråd» 265 av 364 sperret, «statsrådet» 14 av 47; «staten», aktørkøen og «regjeringen» identiske før og etter |
| PR 2: tagg per forekomst for «statsråd» etter ordlydsregler (§5.19.3) | `statsrad-tagger` | **PR #511 godkjent av prosjekteieren 2026-11-26, master flettet inn; venter på fletting.** Migrasjonen `StatsradLesninger` (bare CHECK) og skrivingen (`POST /api/statsrad?skriv=true`) er IKKE kjørt mot delt `regelide`; hovedøkta kjører dem etter fletting | `StatsradOrdlydsreglerTests`, `StatsradTjenesteTests`, `RegjeringenTjenesteTests` lokalt, tsc -b. Kopien `regelide_statsrad` (ren pg_dump, API 5587): 278 forekomstbindinger, ny kjøring bare `finnes`, «staten», «regjeringen» og aktørkøen identiske før og etter; juristmåling 2 runder (20 kort, ingen uenighet). UI-merkene kaldsjekket via API, ikke i nettleseren (CORS tillater bare 5173/5373) |

## Standardregel for «fylkeskommunen» #470 (startet 2026-11-17)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #470 generisk navneform «fylkeskommunen» med standardregelen «Klassen fylkeskommune», sperrer, Oslo-merknad, bindingsforslag per paragraf (docs/33 §5.7) | `standardregel-fylkeskommunen` | **PR åpen, venter på Johann (§19). Ikke flettet.** Ingen migrasjon. Skrivingen (`POST /api/navneformer/generiske/fylkeskommunen?skriv=true`) er IKKE kjørt mot delt `regelide`; hovedøkta kjører den etter fletting. Delt base bare lest (`maling-470-fylkeskommunen.sql`): 189 kilder, 175 klassen, 14 hull | `GeneriskFylkeskommunenTests` + `GeneriskStandardregelTests` lokalt (port 15471). Kopien `regelide_fkregel`: dekning via API = SQL, tørrkjøring skrev ingenting, skrevet to ganger (idempotent), aktørkøen målt før/etter, nettleser på 5587/5373 (aktørkøen), kopien slettet |

## Hjemmelsstatus #472 (PR 1 av 3, startet 2026-11-18)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #472 PR 1: tabellen `hjemmelsstatus`, maskinregelen (E-trinn, EN med Lovtidend, V1–V4, roller, tidsfrist, avgrensning, rekursjon) og visningen på rettskildesiden (docs/33 §5.20, docs/09 §56) | `hjemmelsstatus` | **PR åpen, venter på Johann (§19). Ikke flettet.** Migrasjonen `Hjemmelsstatus` (ny tabell) og skrivingen (`POST /api/hjemmelsstatus/maskinregel?skriv=true`) er IKKE kjørt mot delt `regelide`; hovedøkta kjører dem etter fletting. Funnene (PR 2) og rettingene i #429-koden (PR 3) gjenstår. Ingenting publiseres før #446 og juristens presisjonsmåling | `HjemmelsstatusTests` (AK 1–7 + EN med Lovtidend) og R8/R9-testene (Pr3/Pr4) lokalt, `HjemmelsstatusEndepunktTests`, tsc -b, vitest. Tørrkjørt mot delt base med `default_transaction_read_only=on` (tallene i docs/33 §5.20). Kaldsjekk i kopien `regelide_hjemmel` (skrevet to ganger, 0 endret; FOR-1993-12-17-1314 og FOR-1994-06-03-375 åpnet kaldt; kopien slettet) |

## Aktørkøen #440 (startet 2026-10-31)

| PR | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| PR 1, bare lesing (ruting, gruppering, hjemmelforslag, `GET /api/aktorko*`, siden, menyen, samme ruting i sveipene) | — | **Landet** (#444). Ingen migrasjon, ingenting skrevet til delt `regelide` (pg_stat før/etter API-oppstart og målinger: uendret) | Data-filtrert 175 (inkl. AK1–AK4), tsc -b --force, vitest, kald API-sjekk og nettleser på 5387/5373 |
| Unntak i aktørsveipet for generisk ord uten binding (Johann 2026-10-31, valg 2) + juristrunden på hjemmelregelen (`data/fasit/strukturmodell/juristrunde-440/`) | `aktorsveip-generisk-lenke` | **PR åpen, venter på Johann (§19). Ikke merget.** Ingen migrasjon, ingenting skrevet til delt `regelide` (juristrunden: bare GET og SELECT) | Data-filtrert (AktorkoreglerTests, GeneriskNavneformTjenesteTests, StrukturforslagTjenesteTests, FasitimportTests), tsc -b --force, vitest |
| PR 2, skriving (godkjenning i én transaksjon) | — | Juristrunden ligger i PR-en over; regelen presiseres etter Johanns svar på uenigheten | — |
| Forhåndsklassifiseringen i køen med «Godta forslaget», og `/godkjenn` utvidet med filas hjemmel og navn (Johann 2026-11-05) (docs/33 §5.16.2, docs/09 §54) | `aktorko-forhandsvisning` | **PR #466 åpen, venter på Johann (§19). Ikke merget.** Master (#467) flettet inn. Ingen migrasjon, ingenting skrevet til delt `regelide` | Data-filtrert (AktorkoForhand*, AktorkoSkrivTjeneste, Aktorkoregler), tsc -b, vitest, kaldsjekk i kopien `regelide_forhand2` (slettet): «bostedskommune» med hjemmel, Udir, «den kommunen»; 28 av 62 én knapp + godkjenningsnivå |

## KI-sporet og «Kvalitetssikret» (startet 2026-12-07, demo 16.12)

Prosjekteierens avgjørelser 2026-12-07: én modell, to linser (filter på godkjenning, ingen kopi); tillit = målt presisjon per regel
(`data/fasit/presisjon.json`); KI-sporet er standard i appen og på nettsiden. PR-ene er stablet: flett #536 → #537 → #538.

| PR | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| #536 API `?spor=`, merker, `GET /api/presisjon`, presisjonsregisteret (76 regler, 51 målt) | `ki-sporet` | **Åpen, ikke flettet.** Ingen migrasjon, ingenting skrevet til delt `regelide` | `presisjon.py` grønn; Data-filtrert 22 (PresisjonsregisterTests, MastertjenesteKjedeTests, KommunaltReglementImportTests); Api SporEndepunktTests + Helsesjekk 7; CI grønn. Kaldsjekk via API mot kopien `regelide_kisporet` (5487) |
| #537 bryter, banner og merker i /kjeden, setning på «Til vurdering», docs/09 §62 | `ki-sporet-side` | **Åpen, ikke flettet.** Aktørsiden har ikke linsen | tsc -b, vitest 215; kaldt i nettleseren (web 5473 med proxy til 5487) fra forsiden |
| #538 nettsiden «Kjeden» med begge sporene, eksporten tar begge (erstatter #532) | `ki-sporet-nettside` | **Åpen, ikke flettet.** Fila er eksportert fra kopien; eksporter på nytt fra 5187 etter godkjenningene | Statisk forhåndsvisning (8423) fra forsiden, konsollen ren |

**Johanns svar 2026-12-07 (bygget):** (1) `faglig_vurdert` fra fasitimporter er KI-sporet; (2) bare rollen «kommunens klageorgan» som
maskinelt forslag (`POST /api/ki-sporet/kommunens-klageorgan`), «Kvalitetssikret» skjuler kanter til noder som bare er foreslått, Udir venter
i aktørkøen; (3) merkene sier «målt av KI-jurist» / «målt mot KI-fasit» (`malt_av` i registeret).

**Mot delt base etter fletting av #536–#538 (alle POST med X-Bruker-Id, tørrkjøring først):** 1) start 5187 på nytt (ingen migrasjon);
2) `POST /api/ki-sporet/kommunens-klageorgan`, så `?skriv=true`; 3) `POST /api/fasit/tjenester/import?fil=barnehageloven.json`, så
`&torrkjoring=false`; 4) `POST /api/fasit/kommunal/import?fil=stavanger-klagenemnd.json`, så `&torrkjoring=false` (u1 bystyret blir hull);
5) kontroller `/kjeden` for Stavanger; 6) `./nettside/tools/eksporter-data.ps1 -BaseUrl http://localhost:5187 -BareKjeden` og commit fila.
Kaldsjekket i kopien `regelide_kisporet` (beholdt): klagenemnda klageinstans for 4 tjenester i KI-sporet; «Kvalitetssikret» 0 tjenester,
15 utelatt, 3 kanter.

## «Til vurdering» som startside #517 (startet 2026-11-27)

Johanns avgjørelser 2026-11-27: startside «/», fast og begrunnet rekkefølge, departementene som «Start her», teller på menylenken for det som er klart, eldre køer lukket. AK er de ni spørsmålene i #517.

| PR | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| PR 1: `GET /api/til-vurdering` (`TilVurderingTjeneste`), bare tellinger | `vurderingsguide` | **PR åpen, venter på Johann (§19).** Ingen migrasjon, ingenting skrevet til delt `regelide` | `TilVurderingTjenesteTests` (8) og `TilVurderingEndepunktTests` + Helsesjekk + Aktørkø lokalt. Kaldt mot kopien `regelide_tilvurdering` (API 5587): 0,4 s varm, 1,5 s første kall; tallene som i kartleggingen (25 aktører/582 funn, 52 etterfølgere/312 funn, aktørkø 188/57 klare) |
| PR 2: siden og menylenken, `tilVurdering.ts` med vitest, docs/09 §59 | `vurderingsguide-side` | **PR #520 åpen, venter på Johann (§19).** | tsc -b, vitest. Kaldt i nettleseren (web 5373 mot API 5587): telleren, «Start her» med 7 departementer og 431 funn, Navneformer-fanen hos JD har «Godkjenn» |
| PR 3: filtrerte lenker inn i køene | `vurderingsguide-lenker` | **PR åpen, venter på Johann (§19).** | tsc -b, vitest 186. Kaldt fra «/»: aktørkø godkjenn 62 og andre 121, forslagskø etterfølger 53 av 1 902 (uten «Godkjenn alle») og pilot 215 (16 hjemler), funn kunngjort 46 og hjemmel opphevet 404, aktørsiden åpner Navneformer |

## KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07)

| Sak | Gren | Status | Verifisert hvordan |
|---|---|---|---|
| Aktørkatalogens hull: `virksomheter.godkjenning`/`oppdagelses_kilde`, sveipet a–e (`POST /api/ki-sporet/aktorsveip`), Udir, KI-sporet for aktører (docs/33 §5.23, docs/20 §2.10, docs/09 §62) | `ki-aktorsveip` | **PR åpen, venter på prosjekteieren (§19). Ikke flettet.** Migrasjonen `VirksomhetGodkjenning` og skrivingen er IKKE kjørt mot delt `regelide`; rekkefølgen står i PR-en | `KiAktorsveipReglerTests` (16) og `KiAktorsveipTjenesteTests` (1) lokalt, `PresisjonsregisterTests`, tsc -b, vitest (spor). Kopien `regelide_aktorsveip`: tørrkjøring, skriving, ny kjøring 0 skrivinger, tjenesteimporten 16, kjeden i begge spor, nettleser på 5373 mot 5387 (aktørlista begge spor, aktørsiden for Udir). Juristrunde 1 (76 kort) |

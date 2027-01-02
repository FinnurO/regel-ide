# Datakontrakt — nettside/data

Alle filene her er statiske øyeblikksbilder eksportert fra en kjørende lokal instans av
`RegelIde.Api`, med [`nettside/tools/eksporter-data.ps1`](../tools/eksporter-data.ps1). Nettsiden
laster dem med `fetch()` — det finnes ingen kjøretidsavhengighet til API-et for selve visningen.

Hver fil har et `_kilde`-felt øverst som sier nøyaktig hvilket API-kall som fylte den og når den
sist ble eksportert. Ingen fil inneholder navngitte enkeltpersoners kontaktinformasjon — kun
virksomhets-, gruppe-, rettskilde- og begrepsdata (se «Personvern» nederst).

## To nivåer — ikke bland dem

### 1. Katalogfiler — ALT, ingen filtrering

| Fil | Kilde | Innhold |
|---|---|---|
| `rettskilder/katalog.json` | `GET /api/rettskilder` | Alle rettskilder: id, tittel, kildetype, ansvarlig(e) departement(er), eier-virksomhet. **Ingen fulltekst.** |
| `virksomheter/katalog.json` | `GET /api/virksomheter` | Alle virksomheter: id, navn, orgnr, forvaltningsnivå, sektorkode. [ENDRET, 2026-12-16] Også aktører som bare er maskinelt foreslått (`godkjenning`, `oppdagelsesKilde`), med `merke.regel.maling` fra presisjonsregisteret (null = ikke målt), og `livsstatus`/`erstattetAvId`. Feltet `aktiv` styrer bare velgerne i appen. Eksporteres alene med `-BareVirksomheter`. |

Disse to brukes av `rettskilder/index.html` og `virksomheter/index.html` til søk/filter/telling over
*hele* katalogen — de skal aldri kuttes ned til et utvalg.

**Aktørlista med lovkoblinger** (`aktorer/`, oppdraget 2026-12-17, docs/37 §13.5) er også komplett: én fil per aktør, ingen utvalg.
Den deles opp fordi alt i én fil ville vært cirka 12 MB.

| Fil | Kilde | Innhold |
|---|---|---|
| `aktorer/register.json` | `GET /api/aktorer/lovkoblinger` (steg 9, eller `-BareAktorliste`) | Lista: én rad per aktør som ikke er avvist (navn, orgnr, forvaltningsnivå, merke, antall egne koblinger per kategori, antall via klasse, klassene, antall rettskilder, og tallene i «Kvalitetssikret»), klassene med antall medlemmer og koblinger, og presisjonsregisteret (`regler`) for reglene koblingene er laget med. [2026-12-18, docs/37 §14] Også `eierskap`, `arvet` og `bundne` per rad, `kjeder` (etterfølgerkjeden for hver nedlagt aktør: status, kjeden, kandidatene og hvor mye som er ført videre) og `ukobledeEiere` (navn i Lovdatas «Ansvarlig departement» og «Fastsatt av» som ikke treffer én aktør). |
| `aktorer/<id>.json` | samme kall | Én aktør: `egne` (gjeldende kanter med hjemmel i lov eller forskrift der aktøren er fra eller til), `klasser` (veien til hver klasse eller rolle aktøren er medlem av eller innehar, med premissene og kunnskapsstatus), `premisser` (kantene veien bygger på, også de med kilde utenfor korpus) og `rettskilder` (tittel, kildetype og ELI for kildene som brukes). [2026-12-18] `klasser` har også grupper og områder (`arver` er false for et område aktøren hører til gjennom ansvarsområdet; `fil` sier om noden har en fil), og fila har `eierskap` (rettskilde og grunnlag: `lokal`, `ansvarlig_departement`, `fastsatt_av`, `forvaltning`, eventuelt `arvetFra`), `arvet` (koblinger fra nedlagte aktører med `arvetFra` og `fordeling`), `forgjengere`, `bundne` (kanter med `som`: termen og om den er bundet ved binding eller standardregel) og, for en nedlagt aktør, `kjede`. [2026-12-19] En klassevei har `instansmerke` (`generisk_klasse_instans_ikke_bestemt`) når Høyesterett eller en lagmannsrett arver kantene fra klassen «alminnelige domstoler» (docs/37 §14). |
| `aktorer/klasser/<id>.json` | samme kall | Én klasse eller rolle: koblingene medlemmene arver (alle kategorier unntatt medlemskap og rolleinnehav), og hvor mange aktører den gjelder. Lastes én gang og deles av alle medlemmene, så kommunenes 213 koblinger ikke står 357 ganger. [2026-12-18] Også for grupper uten koblinger (`definisjon` og `omtaler`: bestemmelsene som nevner gruppen med ordet, søk og ikke vurdert) og for områder (`omradekanter`: aktørene med ansvarsområde, sete eller sogn der). |

Hver kobling har eId (Lovdata-lenken), kategori, typekode, utsagnet, fra og til, sitatet fra leddet når det finnes, kunnskapsstatus og
`merke` (godkjenning, kilde, maskinelt, `regelId` inn i `regler`). Avviste kanter er ikke med. Forvaltningsdatabasen er aldri en kobling;
den kan stå som premiss for et medlemskap (kilde utenfor korpus). Lisens: NLOD, som resten.

**Lovtekst med tagger** (`rettskilder/tagg-eksempler.json`, oppdraget 2026-12-18) er et lite, kuratert utvalg, ikke en katalogfil.

| Fil | Kilde | Innhold |
|---|---|---|
| `rettskilder/tagg-eksempler.json` | SELECT mot den delte basen med [`nettside/tools/eksporter-taggeksempel.py`](../tools/eksporter-taggeksempel.py) (bare lesing, i en skrivebeskyttet transaksjon) | To rettskilder valgt med ELI (forskriften om forvaltningsområdet for samiske språk og sameloven): nodene med lovteksten, alle gjeldende tagger (spenn, sitat, navneform eller begrep, aktøren, eier-virksomheten og datoen), koblingene med hjemmel i rettskilden (kategori, type, fra, til, status og oppdagelseskilde), hvilke koblinger i samme ledd hver tagg støtter, og tallene for hvor godt taggingen dekker korpuset (`dekning`). Fargene kommer fra `taggkind_konfigurasjon`. Hvem som opprettet en tagg eller en kant, er ikke med. Lovteksten er fra Lovdata; lisens NLOD 2.0. Brukes av `rettskilder/eksempel/`. |
| `klasser/<id>.json`, `klasser/register.json` | Samme verktøy, med `--api` og `--bruker-id` (docs/39 §6): SELECT mot `begreper` og `strukturkanter`, og GET `/api/gruppebegrep/{id}/utledet-medlemskap` | Én fil per klasse, rolle, gruppe og område som er tagget i eksemplene: medlemmene (utledet medlemskap for «kommune», ellers M-, I-, O- og A-kantene med status og hjemmel). Tre rettskilder fra 2026-12-19: også barnehageloven. Eksporten 2026-12-19 er tatt fra testkopien etter taggingen av alle lag (#572), ikke fra den delte basen. Brukes av `klasser/`. |

Scriptet leser basen direkte fordi `GET /api/rettskilder/{id}/tagger` bare gir taggene til den innloggede brukerens virksomhet, og fordi ingen endepunkt gir taggen sammen med koblingene i leddet. Taggen lagrer ikke selv hvor den kom fra; siden viser derfor kilden til koblingene den støtter (manuell, fasit, mønster eller KI). Aktørlenkene og lenkene til gruppesiden settes bare når aktøren står i `aktorer/register.json` eller gruppen har en fil i `grupper/`.

`grupper/register.json` er et tredje, lite støtteregister (alle gruppebegrep — `GET
/api/gruppebegrep`, ~11 rader) som `grupper/index.html` og `koblinger/index.html` bruker til å slå
opp navn/hjemmel for en gruppe-id uten et eget API-kall per gruppe. Det er ikke en av de to
formelt påkrevde katalogfilene, men eksportert i sin helhet fordi det er lite.

`koblinger/karasjok-eksempel.json` (se tabellen under) brukes nå av to sider: `koblinger/index.html`
(den tekniske sporbarhetskjeden i full detalj) og `kjeden/index.html` (samme eksempel, fortalt som
én sammenhengende fortelling fra lovtekst til vedtak, for en leser uten forkunnskap). `kjeden/`
kombinerer denne filen med `virksomheter/455d90bf-….json` — ingen nye felter eller filer er lagt
til for den siden.

### Funn til vurdering — bare det som er godkjent (#429)

| Fil | Kilde | Innhold |
|---|---|---|
| `funn/register.json` | `GET /api/funn/publiserbare` (steg 7 i scriptet) | Funn som er **godkjent for publisering**, med det frosne innholdet fra godkjenningen. Ingen andre statuser. |

Serveren filtrerer, og scriptet stopper uten å skrive fila hvis et øyeblikksbilde ikke stemmer med hashen sin. Den siste sperren er
PR-en: siden endres først når fila flettes til master. `FunnRegisterJsonTests` (RegelIde.Data.Tests) sjekker at fila bare inneholder
funnene som er godkjent i `src/RegelIde.Data/Seed/funn-429.json`, med nøyaktig den godkjente teksten. Godkjenner prosjekteieren et nytt funn i
appen, må fila eksporteres på nytt og testen utvides i samme PR. Brukes av `funn/index.html`.

### 2. Detaljfiler — kun et STARTUTVALG

Detaljfiler eksisterer bare for de konkrete eksemplene showcasen bruker. Filnavnet er alltid
entitetens id. Begrepsregisteret er komplett og står for seg selv under tabellen.

| Fil | Kilde | Hva |
|---|---|---|
| `virksomheter/455d90bf-3b8e-4d75-a735-b6b2768d17fa.json` | `GET /api/virksomheter/{id}/where-used` + `/myndighetstildelinger` + `/begrep` | Karasjok kommune (orgnr 963376030) — navneformer, hvor de er tagget, og gruppetildelingen. |
| `grupper/7057ff4b-bc2e-4d23-af7b-c681a082ea32.json` | `GET /api/gruppebegrep/{id}/medlemsgrupper` + `/overordnede-grupper` + `/tildelinger` | «forvaltningsområdet for samiske språk» — den overordnede gruppen (sameloven § 3-1). |
| `grupper/52dcc48d-d228-42d6-8bb1-d9397e29b734.json` | samme tre kall | «språkutviklingskommuner» (medlemsgruppe, forskriften § 1). |
| `grupper/ea37d4ce-b7a2-439b-91b0-b79920759ddf.json` | samme tre kall | «språkvitaliseringskommuner». |
| `grupper/86eefdfb-3c5f-46e4-80ec-95ea5dc51dd8.json` | samme tre kall | «språkstimuleringskommuner». |
| `rettskilder/<id>.json` | `GET /api/rettskilder/{id}/statistikk` | [Ny, issue #286] «Denne loven forvaltes av X virksomheter, har Y begrep, har Z tjenester» for én rettskilde (i dag: alkoholloven). Kun DATA-en — selve visningssiden er en egen sak, se issue #286. |
| `kjeden/barnehageloven-stavanger.json` | `GET /api/kjeden/{lov}?virksomhet={kommune}&spor=ki` og `&spor=kvalitetssikret` + `/api/rettskilder/{id}/noder/oppslag` per hjemmel (steg 8, eller `-BareKjeden`) | [Ny, barnehagedemoen PR 5] Kjeden for barnehageloven og Stavanger kommune: tjenestene, hjemlene med lovtekst, premissene, statusene og hullene. Loven og kommunen er valgt med ELI og organisasjonsnummer. `opprettetAv`/`sistEndretAv` fjernes (personvern). [ENDRET, KI-sporet PR 3] `spor.ki` (KI-sporet, standard på nettsiden: også maskinelle forslag, med `merker` per ledd og målt presisjon fra `data/fasit/presisjon.json`) og `spor.kvalitetssikret` (bare godkjent eller faglig vurdert). Erstatter feltet `kjede`. |

Til forskjell fra de tre andre detaljlistene identifiseres rettskilder i
`$RettskilderEliForDetalj` (i scriptet) ved sin **ELI** (en stabil, offentlig URI), ikke en
hardkodet database-Guid — samme dokument har samme ELI i ALLE miljøer, så listen trenger aldri
oppdateres når scriptet kjøres mot en annen lokal instans. Scriptet slår selv opp gjeldende Guid
mot den allerede hentede `rettskilder/katalog.json`-listen før det kaller statistikk-endepunktet.

**Begrepsregisteret** (`begreper/`, oppdraget 2026-12-24) er komplett: alle begrepene unntatt aktørenes navneformer (de hører til
aktørsidene) og de avviste. Også de 4 423 utkastene som taggingen har laget av definisjonsbestemmelsene (`forekomst:M1` og `forekomst:M11`,
docs/39 §4), med visningsstatus `maskinelt_foreslatt`. Eksporteres med `python -I nettside/tools/eksporter-begrepsregister.py --api <url>`
(steg 5 i `eksporter-data.ps1` kaller det), som leser `GET /api/begreper/register` og `/register/tagget-i`.

| Fil | Hva |
|---|---|
| `begreper/oversikt.json` | Alle begrepene på nettsiden, kort: term, kategori, visningsstatus, oppdagelseskilde, eier, rettskilden begrepet er definert i (`lovkilde`, med tittel og ELI i `lovkilder`), hjemmelen (eId-en uten rettskildens ELI foran), antall delte tagger og rettskilder, og regelen i presisjonsregisteret. Dessuten eierne med antall per status, presisjonen per regel (fra `data/fasit/presisjon.json`), terskelen og `underTerskel` (regler under 0,9 eller med nedre grense under 0,8: antall og grunn, ikke med som begreper), og oppslagene `eksempelsider` (ELI → nøkkel i `rettskilder/eksempel/`) og `klassesider` (id-er med en fil i `klasser/`). |
| `begreper/eier/<eier>.json` | Én fil per eier (virksomhetens id, eller `ingen` for klasser, roller og områder): definisjonen, statusen i registeret, godkjenning, kunnskapsstatus, oppdagelseskilde, hjemmel, og `taggetI`: rettskildene der begrepet er tagget, med antall tagger, antall ledd og de første 25 leddene. Rettskildene står én gang per fil, i `rettskilder`. |

Bare tagger med en delt kilde (fasit, mønster, KI eller forekomst) telles, som i rettskildevisningen (docs/39 §2). Hvem som opprettet eller
endret et begrep, er ikke med. Detaljfilene per begrep-id (`begreper/<id>.json`, fire alkohollovbegreper med tekstsøk) er erstattet av
eierfilene. Brukes av `begreper/` og av tellingen på forsiden og Om-siden.

**Skjema, aktør og hjemmel** (`skjema/`, oppdraget 2026-12-23, docs/40) er komplett per kilde: alle høstede skjema i kilden, også de usikre.
Lisens NLOD 2.0. Eksporteres med `python nettside/tools/eksporter-skjemakobling.py`, som leser rapportene fra
`POST /api/skjema/aktor-hjemmel` (lagret i `data/fasit/skjema/rapport/`), uklarhetene og presisjonsregisteret, ikke API-et direkte.

| Fil | Kilde | Innhold |
|---|---|---|
| `skjema/register.json` | `eksporter-skjemakobling.py` | Kildene med tallene (`koblet`, `aktor` = aktøren sikker og hjemmelen usikker, `usikker` = aktøren usikker), presisjonen per lag fra `data/fasit/presisjon.json` (`skjemakobling-<kilde>-aktor/-hjemmel`), terskelen i klartekst og uklarhetene (`data/fasit/skjema/uklarheter.json`). |
| `skjema/<kilde>.json` | samme | Ett element per skjema: navn, lenke, tema, art, `status`, aktørene (virksomhets-id, navn, orgnr; id-en lenker til `aktorer/`), hjemlene (full eId, etikett, rettskilde), grunnen til usikkerhet per lag, KI-ens begrunnelse og regelen. Kommunene (kilde 5) skal deles per aktør. |

**Kommunenes tjenester** (`kommunetjenester/`, oppdraget 2026-12-24, docs/41) er komplett: alle masterne, tilleggstypene og kommunene.
Lisens NLOD 2.0. Eksporteres med `python nettside/tools/eksporter-kommunetjenester.py`, som bare leser filer i repoet: fasitfila
`data/fasit/tjenester/kommune-mastere.json`, kommunenes skjema i forarbeidet (tildelt med samme regler som importen, `tildeling.py`) og
`data/fasit/tjenester/kommune-mastere/avvik/lokale-regler-oversikt.json`. Ingen database, ingen API.

| Fil | Kilde | Innhold |
|---|---|---|
| `kommunetjenester/oversikt.json` | `eksporter-kommunetjenester.py` | Masterne (formål, resultat, målgruppe, hjemmel med ELI per paragraf, myndighetskilde, variasjonsnivå med hjemmel for lokal forskrift og lokalt skjønn, lokal pris, vakter, måling per dimensjon, ytre lister, dekning), tilleggstypene med antall kommuner, kandidatene som er tatt ut, uklarhetene, tellerne, de ytre listene («ca. 200») og kommunene (kommunenummer, navn, orgnr, antall skjema og mulige lokale regler, fil). |
| `kommunetjenester/kommuner/<kommunenummer>.json` | samme | Kommunens skjema per master og tilleggstype (navn og lenke), og de mulige lokale reglene fra kommunens egne nettsider: bare tittel, kildetype, tjenesteområde, hjemmel, dato, kilde-URL og masterne de er koblet til. Teksten i reglene publiseres ikke, og gyldigheten er ikke kontrollert. [2026-12-25] `iks_kilder`: de interkommunale selskapene kommunen eier, som kilde (navn, organisasjonsnummer, lenke, område, antall dokumenter for kommunen og i alt), uten kobling til en tjeneste. |

**Fylkeskommunenes og statsforvalternes tjenester** (`gruppetjenester/`, byggesaken 2026-12-25, docs/42) er komplett for begge gruppene.
Lisens NLOD 2.0. Eksporteres med `python nettside/tools/eksporter-gruppetjenester.py`, som bare leser filer i repoet: fasitfilene
`data/fasit/tjenester/fylkeskommune-mastere.json` og `statsforvalter-mastere.json`, skjemaene i `fsm-mastere/skjema-<nivå>.json` (tildelt med
samme regler som importen, `tildeling.py`), målingen i `fsm-mastere/maling.json` og eiernes navn og orgnr fra `data/fasit/skjema/rapport/`.
Ingen database, ingen API. `<nivå>` er `fylkeskommune` eller `statsforvalter`. Formatet er stabilt for andre prosjekter.

| Fil | Kilde | Innhold |
|---|---|---|
| `gruppetjenester/<nivå>/oversikt.json` | `eksporter-gruppetjenester.py` | `gruppe`, `maling` (hjemmel, nivå, formål og resultat, skjemakobling, med runde og `over_terskel`), `skjemakobling_per_gruppe`, `presisjonsregel`, `teller`, `mastere` (som `kommunetjenester/` pluss `malgruppe_teller` = `innbyggere_virksomheter` eller `kommuner`, `sentralisert` med embetene og kilden, `hjemmel_usikker`, `uklarhet` og dekningen `enheter_med_skjema`/`skjema`), `tilleggstyper`, `klager` (statsforvalteren som klageinstans: hjemmel, førsteinstansens mastere og antall skjema), `ikke_mastere`, `uklarheter`, `ytre_lister` og `enheter` (orgnr, navn, `i_gruppen`, antall skjema, sentraliserte oppgaver, fil). [2026-12-25] `medlemsregel`, `teller.medlemmer` (fylkeskommunene 15 med Oslo kommune), alle medlemmene i `enheter`, også uten skjema (`fil` er da null), og `ekstra_medlem` (grunn, hjemmel og ELI) for et medlem utover forvaltningsnivået. |
| `gruppetjenester/<nivå>/enheter/<orgnr>.json` | samme | Enhetens skjema per master, tilleggstype og klage (navn og lenke), `sentraliserte_oppgaver` (master-id-ene som er lagt til embetet) og `publisert_uten_oppgaven` (skjema hos et embete en sentralisert oppgave ikke er lagt til; de gir ingen instans, avgjørelse 6). |

**Stabile URI-er for mastertjenestene** (`mastertjenester/`, oppdraget 2027-01-02, docs/43) er komplett: alle masterne og tilleggstypene til
kommunene, fylkeskommunene og statsforvalterne, og de flyttede masterne. Lisens NLOD 2.0. Eksporteres med
`python nettside/tools/eksporter-tjeneste-uri.py` etter de to eksportene over, som den leser. Ingen database, ingen API. [LÅST, docs/43 §3]
Fila er bare til å legge til: en post slettes aldri, og en URI gjenbrukes aldri.

| Fil | Kilde | Innhold |
|---|---|---|
| `mastertjenester/uri.json` | `eksporter-tjeneste-uri.py` | Registeret: `monster` (`https://finnuro.github.io/regel-ide/id/tjeneste/{nokkel}`), `nokkelregel`, `regel`, `statuser`, `neste_lopenummer`, `teller` (per gruppe og status), `grupper` (URI per gruppe) og `tjenester` (`lopenummer`, `uri`, `nokkel`, `fasit_id`, `gruppe`, `art`, `pliktart`, `tittel`, `status` = `gjeldende`, `flyttet` eller `avviklet`, `opprettet`, `status_endret`, `merknad`, `flyttet_til`, `erstattet_av`, `tidligere_titler`, `side`, `gjenbruk`, `jsonld`). |
| `../id/tjeneste/<nøkkel>.html` og `.jsonld` | samme | Sida og CPSV-AP-NO-noden for hver URI. `../id/tjeneste/index.html` er lista, og `../id/gruppe/<gruppe>.html` og `.jsonld` er gruppene. |

**Arbeidet** (`arbeid/`, arbeidssiden 2026-12-25, docs/09 §70) viser hva som er gjort, beslutningene, de åpne spørsmålene og det som pågår.
Ingen database, ingen API og ingen KI. Lisens NLOD 2.0. Formatet er stabilt for andre prosjekter. Bare `logg.json` er generert; de fire andre
filene skrives for hånd og kontrolleres av skriptet (feltene, og ingen personnavn, e-postadresser eller UUID-er).

| Fil | Kilde | Innhold |
|---|---|---|
| `arbeid/logg.json` | `python -I nettside/tools/eksporter-arbeidslogg.py` (`gh pr list --state merged`, eller `--pr-fil` uten nett) | De flettede PR-ene fra og med #583 (`fra_pr`): `logg` (endrer data eller metode: `nr`, `dato` i norsk tid, `flettet` i UTC, `tittel`, `url`, `kategori`, `omrade`, `sammendrag`, `presisjon` og `ikke_malt`), `andre` (verktøy, tester, ny eksport, med `grunn`) og `ikke_beskrevet` (flettet, men uten merknad ennå). En måling har `hva`, `riktige`, `n`, `presisjon` og `wilson95` regnet fra k av n, `over_terskel` (presisjon ≥ 0,9 og nedre grense ≥ 0,8), og `regel`, `dato` og `malt_av` fra presisjonsregisteret når `regel` er satt. Også `terskel` og `teller`. Ingen PR-tekst og ingen forfatter. |
| `arbeid/pr-merknader.json` | håndskrevet | Én merknad per PR: `med`, `kategori`, `omrade`, `sammendrag` (én setning), `presisjon` (`hva`, `riktige`, `n`, eventuelt `regel` i `data/fasit/presisjon.json`), `ikke_malt` eller `grunn`. Skriptet stopper hvis k av n for en regel ikke finnes i registeret. |
| `arbeid/beslutninger.json` | håndskrevet | `beslutninger`: `id`, `dato`, `tema`, `tatt_av` («prosjekteieren» eller «modelleringen (KI-agent og juristagent)»), `beslutning`, `begrunnelse`, `kilder` (`tekst` og `sti` i repoet) og `pr`. `hvem` forklarer de to beslutningstakerne. |
| `arbeid/sporsmal.json` | håndskrevet | De åpne spørsmålene til prosjekteieren: `id`, `tema`, `tittel`, `bakgrunn`, `sporsmal` og `pr`. Et besvart spørsmål flyttes til beslutningene. |
| `arbeid/pagar.json` | håndskrevet | `arbeid` som er satt i gang og ikke flettet: `id`, `tema`, `tittel`, `beskrivelse`, `startet` og `relatert` (side på nettstedet). `merknad` sier at statusen oppdateres når arbeidet er flettet. |

Rutinen når en PR er flettet: legg merknaden i `pr-merknader.json`, flytt arbeidet fra `pagar.json`, flytt et besvart spørsmål til
`beslutninger.json`, og kjør skriptet. Skriptet skriver ut PR-ene som ikke er beskrevet ennå.

## Slik legger du til en ny detaljfil

1. Finn id-en til entiteten du vil legge til (fra den relevante katalogfilen, eller
   `GET /api/virksomheter`/`/api/gruppebegrep`/`/api/begreper` direkte mot en kjørende instans).
   For en rettskilde-statistikkfil trenger du i stedet ELI-en (`GET /api/rettskilder` og les
   `eli`-feltet) — ikke id-en, se punktet over.
2. Åpne `nettside/tools/eksporter-data.ps1` og legg id-en (eller ELI-en, for rettskilder) til i
   riktig liste øverst i scriptet (`$VirksomhetIderForDetalj`, `$GruppeIderForDetalj`,
   `$BegrepIderForDetalj` eller `$RettskilderEliForDetalj`).
3. Kjør scriptet på nytt mot en kjørende lokal `RegelIde.Api`:
   ```powershell
   ./nettside/tools/eksporter-data.ps1 -BaseUrl https://localhost:7010
   ```
   Scriptet overskriver eksisterende filer (trygt å kjøre om igjen) og skriver den nye
   `<id>.json`-filen i riktig undermappe.
4. Lenk til den nye filen der det er naturlig i HTML/JS (f.eks. legg til i en liste over
   "flere eksempler" — katalogsidene trenger ingen kodeendring, de leser alltid hele katalogen).

## Personvern

Disse filene inneholder **kun** virksomhets-, gruppe-, rettskilde- og begrepsdata — ingen navngitte
enkeltpersoners kontaktinformasjon. Konkret sjekket før eksport:

- `virksomheter/*.json` inneholder organisasjonsnavn, orgnr, forvaltningsnivå og sektorkode — ingen
  saksbehandlernavn, e-post eller telefonnummer.
- `grupper/*.json` inneholder gruppebegrep-termer, hjemmelsparagrafer og virksomhets-id-er — ingen
  personnavn (feltene `opprettetAv`/`sistEndretAv`/`behandletAv` som finnes i de underliggende
  API-svarene, og som i dette dev-miljøet er testbruker-navn som «Kari Jurist», er **ikke** tatt med
  i noen av eksportfilene).
- `begreper/**/*.json` inneholder term, definisjon, hjemmel og eier (en virksomhet) — ingen personnavn (`opprettetAv`/`sistEndretAv` er ikke med).
- `rettskilder/katalog.json` inneholder kun metadata (tittel, kildetype, departement, eier) — ingen
  fulltekst og ingen personnavn.
- `funn/register.json` (issue #429) inneholder tittel, påstand, vurdering, bestemmelser (ELI/eId), aktørnavn slik vurderingen skriver
  dem, prøvde bortforklaringer, kilder og godkjent-dato. Hvem som juristvurderte og godkjente, er bevisst ikke med; bare et merke om at
  vurderingen er gjort av KI-agenten.
- `aktorer/*.json` (2026-12-17) inneholder organisasjonsnavn, orgnr, utsagn, sitat fra lov og forskrift og merket. Hvem som opprettet eller
  godkjente en kant, er ikke med. Kommentarer på kantene kan nevne prosjekteieren med fornavn («Bekreftet som regel av …»); scriptet
  bytter navnet med rollen, og personnavnsperren sletter hele `aktorer/` hvis et navn står igjen.
- `skjema/*.json` (2026-12-23) inneholder skjemanavn og lenker fra offentlige nettsteder, organisasjonsnavn, orgnr, hjemler og KI-ens
  begrunnelse. Hvem som kjørte koblingen, er ikke med. Eksportscriptet stopper hvis prosjekteierens navn står i en fil.
- `rettskilder/<id>.json` (issue #286) inneholder KUN tre heltall (antall virksomheter/begrep/
  tjenester) pluss id/tittel/eli — ingen navn, ingen liste over hvilke konkrete virksomheter/
  tjenester det gjelder.

- **Personnavn byttes med rollen** (2026-11-24): begrunnelser i basen kan skrive prosjekteierens fornavn («‹navn›s avgjørelse …»). Eksportscriptet bytter det til
  «Prosjekteierens avgjørelse …» i alle filer unntatt `funn/register.json` (frosset, godkjent tekst), og stopper hvis prosjekteierens navn
  likevel står igjen i en fil under `nettside/data/`.
- **Forslag** (godkjenning `maskinelt_foreslatt` eller `manuelt_foreslatt`) er med i `grupper/register.json` og vises med merket «forslag» på
  gruppesiden, aldri som publisert.

Et automatisk søk etter kjente testbruker-navn i alle filene under `nettside/data/` ga null treff
ved siste eksport (se sluttrapporten fra byggerunden som opprettet dette).

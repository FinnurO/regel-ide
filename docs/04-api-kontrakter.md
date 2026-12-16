# API-kontrakter

*Ikke en full OpenAPI-spesifikasjon ennå — det kommer når fase 1-entitetene (se `06-veikart.md`) er stabile nok til å låse skjema. Dette er operasjonslisten kravspesifikasjonen manglet, skrevet i samme stil som `forklaringsmodell-api/docs/api-spesifikasjon-forklaringsmodell.md` §5 for gjenkjennelighet på tvers av repoene.*

## 1. Rettskilder

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/rettskilder` | List / opprett rettskilde (import fra Lovdata-søk eller filopplasting, AK-3.3.5) |
| GET | `/api/rettskilder/{id}` | Les rettskilde inkl. AKN-tre |
| PUT | `/api/rettskilder/{id}/metadata` | Oppdater metadata (tittel, ELI, kildetype, ikrafttredelse …) — avvises (409) hvis kilden er `publisert`/`gjeldende` og har referanser fra publiserte vilkår; oppretter ny versjon i så fall |
| GET | `/api/rettskilder/{id}/tagger` | List **egne** tagger for denne rettskilden (2026-07-24, tillegg til kontrakten — ikke det samme som Koblinger-fanen, se under) |
| POST | `/api/rettskilder/{id}/tagger` | Opprett tekst-tag (AK-3.3.1–3.3.2) |
| DELETE | `/api/rettskilder/{id}/tagger/{tagId}` | Fjern egendefinert tag (AK-3.3.4) — kun tagger uten publiserte referanser kan fjernes |
| GET | `/api/rettskilder/{id}/koblinger` | Begrep/vilkår denne bestemmelsen er koblet til — forutsetter at Begrep/Vilkår faktisk finnes (byggesteg 2/4). Inntil da returnerer `GET .../tagger` de rå taggene (alltid `ref: null` i byggesteg 1), som er det Tekst-fanen trenger for å tegne fargekodet merking |
| GET | `/api/rettskilder/{id}/historikk` | Proveniens |

## 2. Begreper

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/begreper` | List / opprett begrep |
| GET/PUT | `/api/begreper/{id}` | Les / oppdater — `PUT` på publisert begrep oppretter ny versjon, ikke in-place-endring |
| POST | `/api/begreper/{id}/publiser` | Sett status `publisert` — inkluderer begrepet i `/api/katalog/begreper.ttl` (§13) ved neste kall, trigger `ConceptChanged`. **Kaller ikke data.norge.no** — se `05-arkitektur-og-nfk.md` §1.2 for hvorfor. `skosUrl` fylles ut asynkront etter data.norge.nos neste høsting, ikke i denne transaksjonen. |
| GET | `/api/begreper/{id}/brukt-i` | Vilkår som refererer begrepet |
| GET | `/api/eksternt-oppslag/data-norge?q={søk}&type=begrep\|tjeneste\|kodeliste` | Søk i data.norge.nos egne API-er — brukes for eksterne referanser (kap. 3.2/3.4/3.7 i produktkrav), separat fra publisering |

## 3. Kodelister

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/kodelister` | List / opprett kodeliste |
| GET/PUT | `/api/kodelister/{id}` | Les / oppdater — juridiske kodelister krever jurist-rolle (RBAC, `03-domenemodell.md` §2) |
| POST | `/api/kodelister/{id}/koder` | Legg til kode |
| PUT | `/api/kodelister/{id}/koder/{kode}` | Oppdater kode (setter `gyldig_til`/`erstattes_av` — koder er append-only på samme måte som andre publiserte entiteter) |

## 4. Tjenester

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/tjenester` | List / opprett tjeneste (CPSV-AP-NO) |
| GET/PUT | `/api/tjenester/{id}` | Les / oppdater grunndata |
| POST | `/api/tjenester/{id}/hendelser` | Legg til hendelse (§1.5) |
| POST | `/api/tjenester/{id}/avhengigheter` | Legg til tjenesteavhengighet (intern eller data.norge.no-referanse) |
| POST | `/api/tjenester/{id}/publiser` | Publiser tjeneste — atomisk over alle `validert`-vilkår, se publiseringsmodell `03-domenemodell.md` §4. Inkluderer tjenesten i `/api/katalog/tjenester.ttl` (§13); kaller ikke data.norge.no direkte (samme mønster som begreper, se `05-arkitektur-og-nfk.md` §1.2) |

## 5. Datasett

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/datasett` | List / opprett datapunkt |
| GET/PUT | `/api/datasett/{id}` | Les / oppdater |
| GET | `/api/datasett/informasjonsmodell` | Generert JSON Schema (AK-3.6.1) |
| POST | `/api/datasett/informasjonsmodell/publiser` | Publiser informasjonsmodell |

## 6. Presedens

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/presedens` | List / opprett presedens |
| GET/PUT | `/api/presedens/{id}` | Les / oppdater |
| GET | `/api/presedens?vilkarId={id}` | Presedens relevant for et gitt vilkår |

## 7. Vilkår / regeltre

*Tre distinkte ressurser, jf. den låste ontologien i `01-referansemodell.md` §5. Regel-IDEs komposisjonsnode kalles bevisst **regelnode**, ikke "regel" — `forklaringsmodell-api` har allerede en `Regel`-ressurs som betyr noe annet (det eksporterte, operasjonaliserte artefaktet), se `01-referansemodell.md` §5.6 og `07-forklaringsmodell-api-avvik.md`.*

### 7.1 Vilkår (bladnode)

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/vilkar` | List / opprett vilkår |
| GET/PUT | `/api/vilkar/{id}` | Les / oppdater — `PUT` på `publisert`-node avvises (409); bruk `/ny-versjon` |
| POST | `/api/vilkar/{id}/ny-versjon` | Opprett ny versjon av en publisert node |
| POST | `/api/vilkar/{id}/valider` | Sett status `validert` (kun jurist) |
| POST | `/api/vilkar/{id}/publiser` | Publiser (kun jurist) — kjører testcaser først (§4 i domenemodell) |
| POST | `/api/vilkar/{id}/tilbaketrekk` | Sett status `tilbaketrukket` |
| GET | `/api/vilkar/{id}/historikk` | Proveniens |
| GET | `/api/vilkar/{id}/diff?mot={versjon}` | Sammenlign to versjoner (kap. 3.16 i produktkrav — skjermen er spesifisert, ikke algoritmen) |

`POST`/`PUT` avvises (422) med feilkode `VILKAR_HAR_IKKE_BARN` dersom body inneholder et `barn`-felt — INV-1 (`01-referansemodell.md` §5.4) håndheves her, ikke bare i UI.

### 7.2 Regelnoder (komposisjonsnode)

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/regelnoder` | List / opprett regelnode |
| GET/PUT | `/api/regelnoder/{id}` | Les / oppdater — samme 409/`ny-versjon`-mønster som vilkår |
| POST | `/api/regelnoder/{id}/ny-versjon` | Opprett ny versjon |
| POST | `/api/regelnoder/{id}/barn` | Koble til barn (Vilkår- eller Regelnode-id) — validerer DAG på tvers av `barn`- og `unntak`-kanter samlet (avviser sykel, 422, jf. AK-3.4.6) |
| PUT | `/api/regelnoder/{id}/operator` | Endre `barn_operator` (OG/ELLER/IKKE) |
| POST | `/api/regelnoder/{id}/valider` | Sett status `validert` (kun jurist) |
| POST | `/api/regelnoder/{id}/publiser` | Publiser (kun jurist) — krever alle `barn[]` publisert/ikke-påkrevd (§4 i domenemodell) |
| POST | `/api/regelnoder/{id}/tilbaketrekk` | Sett status `tilbaketrukket` |
| GET | `/api/regelnoder/{id}/historikk` | Proveniens |
| GET | `/api/regelnoder/{id}/diff?mot={versjon}` | Sammenlign to versjoner |

### 7.3 Unntak

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/unntak` | List / opprett — body krever `gjelderRegelId` og `betingelse` (422 uten begge, INV-3/INV-4) |
| GET/PUT | `/api/unntak/{id}` | Les / oppdater |
| POST | `/api/unntak/{id}/valider` | Sett status `validert` (kun jurist) |
| POST | `/api/unntak/{id}/publiser` | Publiser — avvises (409) hvis `gjelderRegelId` ikke er `publisert` (§4 i domenemodell) |
| GET | `/api/unntak/{id}/historikk` | Proveniens |

## 8. AI-forslag

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET | `/api/ai-forslag` | List forslag i kø, med konfidens |
| GET | `/api/ai-forslag/{id}` | Les forslagsdetaljer (begrunnelse, kildesitering, presedensgrunnlag) |
| POST | `/api/ai-forslag/{id}/avvis` | Avvis |
| POST | `/api/ai-forslag/{id}/godkjenn` | Godkjenn — oppretter/oppdaterer vilkår med status `validert`, logger `ai_forslag_versjon` + `godkjent_av` (AK-3.10.2) |

Ingen `PUT`/publiseringsendepunkt for AI-forslag — AI kan aldri publisere (RBAC).

## 9. Testcaser

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET/POST | `/api/testcaser` | List / opprett |
| POST | `/api/testcaser/{id}/kjor` | Kjør mot gjeldende (eller angitt versjon av) vilkårstre |
| GET | `/api/testcaser?nodeType=vilkar\|regelnode\|unntak&nodeId={id}` | Testcaser tilknyttet en node — brukes av publiseringssjekken |

## 10. Kunnskapsgraf og påvirkningsanalyse

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET | `/api/graf/node/{type}/{id}` | Node med naboer, filtrerbart per relasjonstype |
| POST | `/api/graf/pavirkningsanalyse` | Body: `{nodeType, nodeId}` → alle nedstrøms berørte noder gruppert per type (AK-3.13.1), + hvilke testcaser bør kjøres |

## 11. Eksport

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET | `/api/regelnoder/{id}/eksport?format=eflint\|dmn\|openfisca\|ruleml` | Generert kode i lesevisning — kun regelnoder har `utdata`/Output-fane, se `02-produktkrav.md` kap. 3.4 |

## 12. Domenehendelser

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET | `/api/hendelser?type=&fra=&til=` | Hendelseslogg (§5 i domenemodell) — grunnlag for dashbord-aktivitetsgraf |

## 13. Høstbare katalog-endepunkter (data.norge.no)

*Disse er det data.norge.nos harvester faktisk kaller — se `05-arkitektur-og-nfk.md` §1.2. Offentlig tilgjengelige uten autentisering (et harvester-krav), kun `publisert`-entiteter inkludert.*

| Metode | Sti | Beskrivelse |
|---|---|---|
| GET | `/api/katalog/begreper.ttl` (og `.jsonld`) | Alle publiserte begreper som SKOS-AP-NO-Begrep-RDF |
| GET | `/api/katalog/tjenester.ttl` (og `.jsonld`) | Alle publiserte tjenester som CPSV-AP-NO-RDF |

Organisasjonen (Testkommunen) registrerer disse URL-ene **én gang** i data.norge.nos registreringsløsning (Altinn-autorisert) — ikke noe regel-IDE gjør per publisering.

**[ENDRET, prosjekteierens avgjørelse 2026-12-11]** De to endepunktene over er **ikke bygget**. For tjenestene er det i stedet bygget en eksport til
statiske filer på GitHub Pages (docs/38 §5): `POST /api/katalog/apen/eksport?fil=<fasitfil>&versjon=&dato=&skriv=true` skriver CPSV-AP-NO 1.2 i
JSON-LD (én fil per tjeneste, `catalog.jsonld` og den samlede `catalog-full.jsonld`) og HTML-sidene for livshendelsene og klassene
(`livshendelser/<id>.html`, `aktorer/<type>/<navn>.html`, #566) til `nettside/katalog/tjenester/`, publisert på
`https://finnuro.github.io/regel-ide/katalog/tjenester/` når PR-en er flettet. Uten `skriv=true` returneres filene og navnene på sidene. Krever
innlogget bruker (`X-Bruker-Id`). Begrepene er ikke med.

## 14. Strukturkanter (issue #311, 2026-10-07)

Én endepunktfamilie for alle strukturutsagn (`docs/33` §4.3). Erstatter `/api/myndighetstildelinger`,
`/api/gruppemedlemskap` og `/api/virksomhet-relasjoner` (skriveveiene er fjernet).

| Metode og sti | Hva |
|---|---|
| `GET /api/strukturkanter?virksomhetId=…\|begrepId=…[&kategori=R..T][&gjeldende=true][&status=…][&familie=…]` | Kantene for én node, begge retninger, med visningstekst fra nodens side (`retning` = `fra`/`til`). [Ny, #341] `familie` = struktur\|oppnevning ([ENDRET, #352] het personell)\|styring\|normgivning\|kontroll\|klage_overproving\|vedtak\|sanksjon gir bare kompetansekantene i den familien (400 ved ukjent). Svaret har `normform`, `grunnlag`, `delegerbar`, `selvregulering`, `familie`, `fvlKategori` og [Ny, #352] `undertype`, [Ny, #353] `modalitet` (P). `kategori=P` gir pliktene. [Ny, #355] `&undertype=` gir bare kantene med den undertypen («hvem kan sette inn en fast dommer?» = `begrepId=<dommere>&kategori=K&undertype=utnevning`); 400 ved ukjent undertype. |
| `GET /api/strukturkanter?status=foreslatt_av_ai[&kategori=…]` | Forslagskøen. |
| `GET /api/strukturkanter/uten-korpusforankring[?kildetype=…\|alle]` | Kanter uten hjemmel i korpus, per kildetype (standard `nettside_annet`) — arbeidslista. |
| `GET /api/strukturkanter/{id}` | Én kant. |
| `POST /api/strukturkanter` | Opprett. Polaritet MÅ oppgis; hjemmel ELLER kilde utenfor korpus (tekst + type + dokumentasjon). 201 ny, 200 identisk utsagn fantes (idempotent), 400 ved ugyldig kategori/typekode/nodetype/sykel/kilde. [Ny, #341] `normform` (bare K normgivning), `grunnlag` og `delegerbar` (bare K), NULL = ikke angitt; M/I med hjemmel krever `hjemmelEid` (hvor det står); til = fra bare for K normgivning (selvregulering). [Ny, #352] `undertype` bare på K oppnevning (valg\|ansettelse\|utpeking\|oppnevning, [#355] utnevning\|konstitusjon), [#355] avsetting (avsetting\|oppsigelse\|avskjed), overproving (anke) og [#355] vedtak (tilbakekall); 400 ellers. [FJERNET, #355] K `forelegging` finnes ikke lenger (400). [Ny, #353] Kategori `P` (plikt overfor motpart: samarbeid\|avtale\|betaling\|bistand\|informasjon\|konsultasjon) med `modalitet` (skal\|kan\|bor, bare P, NULL = ikke angitt); P kan stå uten til-node (da kreves objekt, spenn eller hjemmel-eId) og fra en klasse til seg selv (samarbeid innad i klassen). En virksomhet med aktørtype `ordning` kan bare være fra-node i P, R `forvaltes_av` og G `tilhorer`, og til-node i P; `forvaltes_av`/`tilhorer` krever en ordning som fra-node (400 ellers). |
| `PUT /api/strukturkanter/{id}/avgrensning` | [Ny, #330] Erstatter avgrensningen (paragrafspenn + tekst) på en eksisterende kant; type, ender og hjemmel endres ikke. Hver eId må finnes i korpus, en endring som ville gitt en dublett avvises (400). Gammel og ny verdi i Proveniens. [ENDRET, #341] M/I krever ikke lenger spenn — kravet gjelder hjemmel-eId. |
| `POST /api/strukturkanter/{id}/godkjenn` | Forslag → validert. |
| `POST /api/strukturkanter/{id}/avvis` | [ENDRET, #313/#374] Avviser et forslag: `status = avvist` med `sistEndretAv`/`sistEndretTidspunkt` og valgfri `{ begrunnelse }` (`avvisningBegrunnelse`). Raden slettes ikke; svaret er den avviste kanten (200). 400 på en godkjent kant, 404 når den ikke er et ventende forslag. |
| `POST /api/strukturkanter/avvis-alle?hjemmelRettskildeId=…[&oppdagelseskildePrefiks=…]` | [Ny, #313] Avviser alle ventende maskinelle forslag hjemlet i én rettskilde, med valgfri felles `{ begrunnelse }`. Speilet av `godkjenn-alle`. |
| `GET /api/strukturkanter/{id}/forhandsvisning` | [Ny, #313] `{ fraSide, tilSide, rettskildeside }`: kanten slik den vises fra fra-noden, fra til-noden (null uten egen til-node) og på rettskildesiden. |
| `GET /api/strukturkanter?status=avvist[&hjemmelRettskildeId=…]` | [Ny, #313/#374] De avviste («vis avviste»). Avviste er ellers skjult overalt (global spørrefilter); node- og rettskildeoppslagene viser dem med `&visAvviste=true`. `status=forslag` tar også `hjemmelRettskildeId`. |
| `POST /api/rettskilder/{id}/strukturforslag?lag=monster\|ki` | [Ny, #313] Kjører strukturkonverteringen på rettskildens gjeldende noder og laster utsagnene som forslag (`maskinelt_foreslatt`, `monster:<id>` \| `ki:<modell>`) gjennom `StrukturkantTjeneste.OpprettAsync`. Svar: `perKategori` (utsagn, nye, fantesSomForslag, fantesGodkjent, tidligereAvvist, dubletter, ikkeLastet), `ikkeLastetPerArsak`, `uloesteAktorer` (med navnekandidat-id) og `rader` (utfall per utsagn). Idempotent. |
| `DELETE /api/strukturkanter/{id}` | Sletter en kant uansett status (logges i Proveniens). |
| `GET /api/rettskilder/{id}/strukturkanter` | Kantene hjemlet i en rettskilde (var `/virksomhetsrelasjoner`). |
| `GET /api/konfigurasjon/relasjonstyper[?kategori=…]` | Typekodene (nå med `kategori`). [Ny, #341] K-typene har `familie` og `fvlKategori`. [Ny, #352] `saksavhengig` = typen gjelder den enkelte saken (G `settes_med`). [Ny, #353] Kategori P (seks plikttyper), R `forvaltes_av`, G `tilhorer`. |
| `PUT /api/virksomheter/{id}/aktortype` | [Ny, #310] Aktørtypen (rettssubjekt\|organ\|organisatorisk_enhet\|[#353] ordning, eller null). [Ny, #353] `ordningstype` (trygdeordning\|fond\|tilskuddsordning) bare sammen med `ordning`; 400 ellers. `VirksomhetDto` har `ordningstype`. |
| `GET /api/virksomheter/{id}/ankeinstans` | [Ny, #355, S6] «Hvem er ankeinstans for X tingrett?», avledet: de positive K overprøving/anke-kantene der domstolen er til-siden (`grunnlag` = direkte \| medlem_av \| klasse_uten_registrert_medlemskap med `grunnlagHull`) og instansen per kant (`instans.status`), avgrenset til instanser hvis ansvarsområde dekker domstolens områder (`omrader`: ansvarsområde, lagsogn og lagdømmet over). `status` = entydig \| ikke_entydig \| mangler regnes bare av de sikre kantene; ved flere velges ingen. 404 ukjent virksomhet. |
| `GET /api/omrader/kommuner/{nr}/plikter[?type=…]` | [Ny, #353, S6] «Hvem har kommune X (samarbeids)plikt med?»: pliktene som gjelder kommunen i begge retninger ([#353-retting] `retning` = kommunen_skal \| overfor_kommunen) — `grunnlag` = direkte \| medlem_av \| klasse_uten_registrert_medlemskap (med `grunnlagHull`) — og per plikt `motpart` med `status` = konkret \| entydig \| ikke_entydig \| mangler \| ikke_angitt, kandidatene og `hull` i klartekst (helseregionene: ekstern kilde, #340). 404 ukjent kommune, 400 ukjent type. |
| `GET /api/ki-oppdagelse/ko` | Forslagskøen i KI-sidens form (`type` = kategori). |

**Lesefasader for nettside-eksporten** (samme JSON-form som før #311, bygget fra kantene):
`GET /api/virksomheter/{id}/myndighetstildelinger`, `GET /api/gruppebegrep/{id}/tildelinger`,
`/medlemsgrupper`, `/overordnede-grupper`. Ny kode skal lese `/api/strukturkanter`. [ENDRET, #341] Fasadenes
`paragrafspenn` er hjemmelsstedet (`hjemmelEid`) når kanten har det — det nettsiden leser som hjemmel.

Veiviserens `POST /api/navnekandidater/{id}/kobl-til-*` beholder rutene; svarene bærer nå kanten
(`StrukturkantRadDto`). `kobl-til-relasjon` med `HjemletHer=false` krever kommentar + kildetype + dokumentasjon.
[ENDRET, #341] `kobl-til-relasjon` tar en R- eller K-typekode (kategorien slås opp); `kobl-til-myndighetstildeling` tar
`hjemmelEid` (hvor; null = kandidatens node) og `paragrafspenn` = avgrensningen (valgfri).

## Generelle regler (gjelder alle ressurser over)

- Ingen `DELETE` på entiteter med `entitetsstatus != utkast` eller som er referert av en `ForklaringsloggOppforing` i `forklaringsmodell-api` (samme append-only-prinsipp som der).
- `PUT` på en `publisert`-entitet skal avvises med 409 og et forslag om å bruke `ny-versjon`-endepunktet i stedet.
- Alle skrive-endepunkt skal validere RBAC-rollen i forespørselens kontekst (`03-domenemodell.md` §2) og returnere 403 ved rollebrudd — ikke bare skjule handlingen i UI.

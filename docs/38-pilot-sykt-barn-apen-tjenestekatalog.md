# 38. Pilot: rettigheter ved alvorlig sykt barn, og den åpne tjenestekatalogen

*Status: SPESIFIKASJON og leveranse for piloten, 2026-12-11. Prosjekteierens avgjørelse 2026-12-11 (formål, utvalg og akseptansekriterier).
Fasiten, importen, eksporten og juristrundene er bygget og målt. Kjøringen i testkopien er beskrevet i §4. Ingenting er skrevet til den delte
basen, og ingenting er publisert til data.norge.no. [ENDRET 2026-12-16, #566] Rettingene for konsumentene (samlet fil, prosentkodede IRI-er,
kort `dct:identifier`, sider for livshendelsen og klassene) står i §5.1.*

## 0. Formål og hvilke spørsmål piloten flytter

**Formål** (prosjekteierens avgjørelse 2026-12-11): én kilde for rettigheter for familier med alvorlig sykt eller funksjonshemmet barn, med
hjemmel ned på paragraf og ledd, som interesseorganisasjoner, prosjekteierens andre repo arbeidsflate («Min oversikt») og Felles datakatalog kan
hente, i stedet for at hver lager sin egen oversikt.

**Spørsmålene** (docs/32 §3), for rollen **den som bruker dataene utenfor appen** (en familie gjennom en tjeneste som leser katalogen):
- **S4** Hvilke tjenester gir loven? Tolv rettigheter, hver med hjemmelen den bygger på.
- **S2/S9** Hvem har ansvaret, og hvem har hvilken kompetanse etter hvilket ledd? Ansvarlig og klageinstans som strukturkanter med hjemmel.
- **S3** Hvem blir berørt? Vilkårene, hvert med sin hjemmel.

**Ikke med** (avgjørelsen): vurdering for enkeltpersoner, publisering til data.norge.no i produksjon og kontakt med eksterne.

## 1. Utvalget: 12 rettigheter

| Id | Rettighet | Hjemmel (hovedledd) | Ansvarlig | Klageinstans | Vilkår |
|---|---|---|---|---|---:|
| `pleiepenger` | Pleiepenger ved sykt barn | ftrl. § 9-10 første–tredje ledd, § 9-11 første og andre ledd, § 9-15 første ledd, § 9-16 første ledd | Arbeids- og velferdsetaten (K vedtak, ftrl. § 21-11 første ledd) | Nav internt (K klage, ftrl. § 21-12 første ledd); Trygderetten (K overprøving/anke, samme ledd) | 8 |
| `opplaeringspenger` | Opplæringspenger | ftrl. § 9-14 første og andre ledd, § 9-15 første ledd, § 9-16 femte ledd | Arbeids- og velferdsetaten | Nav internt; Trygderetten | 8 |
| `omsorgsdager` | Utvidet rett til omsorgsdager | ftrl. § 9-5 første ledd bokstav a og d, tredje ledd, § 9-6 første–fjerde ledd | Arbeids- og velferdsetaten (K vedtak, ftrl. § 9-6 fjerde ledd) | Nav internt; Trygderetten | 7 |
| `hjelpestonad` | Hjelpestønad | ftrl. § 6-2 første ledd, § 6-4 første, tredje og fjerde ledd, § 6-5 første–tredje ledd, § 6-8 første og sjette ledd | Arbeids- og velferdsetaten | Nav internt; Trygderetten | 8 |
| `grunnstonad` | Grunnstønad | ftrl. § 6-2 første ledd, § 6-3 første ledd (bokstav a–c, f–h) og tredje ledd, § 6-8 første og fjerde ledd | Arbeids- og velferdsetaten | Nav internt; Trygderetten | 5 |
| `hjelpemidler` | Hjelpemidler fra Nav | ftrl. § 10-6 første og andre ledd, § 10-7 første ledd bokstav a; hjelpemiddelforskriften § 2 andre, tredje og åttende ledd | Arbeids- og velferdsetaten | Nav internt; Trygderetten | 6 |
| `pasientreiser` | Dekning av utgifter til pasientreiser | pbrl. § 2-6 første og andre ledd; pasientreiseforskriften § 1a, § 17 første ledd, § 24 tredje ledd bokstav a og b, § 25 tredje ledd; sphl. § 2-1 a første ledd nr. 6 | Klassen regionalt helseforetak (F sørge for, sphl. § 2-1 a første ledd nr. 6; P betaling, forskriften § 25 tredje ledd) og klassen helseforetak (K vedtak, forskriften § 9 første ledd bokstav b) | Statsforvalteren (K klage, pbrl. § 7-2 første ledd), motpart klassen helseforetak | 5 |
| `avlastning` | Avlastning | hol. § 3-6 første ledd nr. 2; pbrl. § 2-8, § 2-7 andre ledd | Kommunen (F sørge for, hol. § 3-6 første ledd; K vedtak, pbrl. § 2-8) | Statsforvalteren (pbrl. § 7-2 første ledd) | 2 |
| `omsorgsstonad` | Omsorgsstønad | hol. § 3-6 første ledd nr. 3; pbrl. § 2-8, § 2-7 andre ledd; ftrl. § 6-4 sjette ledd | Kommunen | Statsforvalteren | 3 |
| `bpa` | Brukerstyrt personlig assistanse | pbrl. § 2-1 d første–fjerde ledd, § 2-1 andre ledd, § 2-7 andre ledd; hol. § 3-8, § 3-2 første ledd nr. 6 b, § 3-6 første ledd nr. 2 | Kommunen (F sørge for, hol. § 3-8; K vedtak, pbrl. § 2-7 andre ledd) | Statsforvalteren | 5 |
| `barnekoordinator` | Barnekoordinator | pbrl. § 2-5 c; hol. § 7-2 a første–tredje ledd | Kommunen (F sørge for, hol. § 7-2 a første ledd) | Statsforvalteren | 4 |
| `individuell-plan` | Individuell plan | pbrl. § 2-5; hol. § 7-1 første og andre ledd; sphl. § 2-5 første og andre ledd; IP-forskriften § 4, § 8 | Kommunen (F sørge for, hol. § 7-1 første og andre ledd) | Statsforvalteren | 2 |

Alle 122 node-referanser i fasiten er kontrollert mot korpuset (`rettskilde_noder`, gjeldende) 2026-12-11: alle finnes. Klageadgangen for Nav-ytelsene
er klage til et organ i etaten og deretter anke til Trygderetten (ftrl. § 21-12 første ledd tredje punktum). For de kommunale rettighetene og
pasientreiser er klageinstansen statsforvalteren etter pbrl. § 7-2 første ledd (kapittel 2 med unntak av § 2-4 a).

**Master eller instans** (prosjekteierens avgjørelse 2026-12-11). De seks Nav-ytelsene er **instanser eid av Arbeids- og velferdsetaten**
(`eier: 889640782`), slik t15 i barnehagefasiten er laget: én navngitt aktør yter dem. Avlastning, omsorgsstønad, BPA, barnekoordinator og
individuell plan er **mastere** for nivået kommune. **Pasientreiser forblir master** med nivået «stat» (statens overordnede ansvar,
spesialisthelsetjenesteloven § 2-1): den ytes av to typer aktører i flere eksemplarer (de fire regionale helseforetakene sørger for og betaler, og
helseforetaket treffer vedtaket), ikke av én navngitt aktør. KL-FORVALTNINGSNIVA har ingen kode for helseforetak; nivået er det nærmeste som
ikke er gjettet, og premissene sier hvem som yter den. Id-ene og URL-ene i katalogen er de samme; bare `ri:tjenestenivaa` er endret for Nav-ytelsene.

## 2. Livshendelsen

Digdirs vokabular for livshendelsestyper (`https://data.norge.no/vocabulary/life-event-type`, lest 2026-12-11, 15 begreper, sist endret
2023-03-09) har **ikke** noe begrep for et alvorlig sykt barn. Nærmest er `#becoming-a-caretaker` («å bli en omsorgsperson», omsorg for en annen
enn et nytt barn, for eksempel en funksjonshemmet) og `#facing-an-emergency-or-health-problem`. Livshendelsen «Alvorlig sykt barn» er derfor
definert i katalogen (`…/katalog/tjenester/livshendelser/alvorlig-sykt-barn`, som har en egen side fra #566, §5.1) med ordlyden fra pbrl. § 2-5 c og hol. § 7-2 a, og typet med begge
Digdir-begrepene (`dct:type`). CPSV-AP-NO bruker selv «Alvorlig sykt barn» som eksempel i innledningen, men det er ikke et begrep i vokabularet.

## 3. Fasiten og importen

**Filer:** `data/fasit/tjenester/sykt-barn.json` (fasiten), `data/fasit/tjenester/sykt-barn-skjemaregler.json` (skjemakoblingen) og
`data/fasit/tjenester/juristrunde/sykt-barn/` (juristrundene).

**Formatet** er det fra `barnehageloven.json`, utvidet med valgfrie felt (bygget i denne PR-en, `Tjenestefasit.cs`):
- `vilkar`: vilkår med hjemmel, skrevet til tabellen `vilkar` på masteren. `vilkar.virksomhet_id` er nå nullbar (NULL = samlenivå, samme
  betydning som på tjenester, docs/17 §5.3), og `vilkar.oppdagelses_kilde` er ny (migrasjonen `VilkarSamleniva`). Et vilkår på samlenivå er
  skrivebeskyttet i vilkårsregisteret, som masteren (docs/17 §12).
- `handlinger`: søke og klage, med kanal eller lenke og hjemmel (regelverksreferanser på handlingen).
- `livshendelser`, `resultat` (Output), `kontaktpunkt`, `sektor`, og `undertype` på en ny kant (for eksempel anke).
- `katalog`: tittel, beskrivelse og livshendelsene, som bare eksporten leser.

Importen er idempotent på oppdagelseskilden: en ny kjøring oppdaterer, oppretter ingen nye kanter, og et vilkår eller en handling som er tatt ut av
fila, blir historisk, aldri slettet. Alt skrives som **faglig vurdert**, aldri godkjent. Aktører og klasser opprettes ikke av importen (docs/17 §12).

**Kommunale skjema** (akseptansekriterium 2). Reglene i `sykt-barn-skjemaregler.json` foreslår koblinger fra kommunenes skjema (handlinger under
samletjenestene «Kommunale skjema — X») til de kommunale masterne, med samme mekanisme som barnehagedemoen (`SkjemakoblingTjeneste`,
`HandlingMasterforslag`). Godkjenning knytter skjemaet til kommunens instans av masteren (`master_tjeneste_id`, docs/17 §5.3). Simulert mot alle
15 256 kommunale skjema i den delte basen (bare lesing, 2026-12-11):

| Master | Skjema som får forslag |
|---|---:|
| Avlastning | 17 |
| Omsorgsstønad | 21 |
| BPA | 6 |
| Barnekoordinator | 20 |
| Individuell plan | 40 |

To skjema dekker to tjenester i samme gruppe («Søknad om avlastning, personleg assistanse og omsorgsstønad», «Bu og miljø — Avlastning/BPA»).
Ingen er tvetydige. Skjema for den som vil bli avlaster eller støttekontakt, timelister, rapporter, evalueringer og jobbsøknader utelates. De rundt
150 generelle skjemaene («Søknad om helse- og omsorgstjenester») nevner ingen av tjenestene og kobles ikke. Tallene i testkopien står i §4.

## 4. Kjøringen i testkopien

**Andre kjøring 2026-12-16** (etter #560 og avgjørelsene 2026-12-11; `regelide_test` laget med pg_dump av den delte basen, API fra grenen på 5387,
kopien slettet etterpå). Den delte basen er bare lest.

| Steg | Første kjøring | Andre kjøring |
|---|---|---|
| `POST /api/klasser/helseforetak?skriv=true` | 2 klasser, 30 nye aktører, 36 M `medlem_av`, 8 koblinger, 8 R | 0 |
| `POST /api/fasit/tjenester/import?fil=sykt-barn.json&torrkjoring=false` | 12 tjenester (6 instanser eid av Nav, 6 mastere), 16 nye kanter, 35 premisser, 63 vilkår, 24 handlinger | 0 nye kanter, 12 oppdatert |
| `POST /api/fasit/tjenester/skjemakobling?fil=sykt-barn-skjemaregler.json&torrkjoring=false` | 98 forslag (avlastning 15, omsorgsstønad 21, BPA 5, barnekoordinator 19, individuell plan 38), 0 tvetydige, 1 ukoblet | 0 nye, 98 fantes |
| `POST /api/katalog/apen/eksport?…&versjon=1.1.0&dato=2026-12-16&skriv=true` | 12 tjenestefiler og `catalog.jsonld`, 3 649 tripler | |
| [#566] `POST /api/katalog/apen/eksport?versjon=1.2.0&dato=2026-12-16&skriv=true` | | Tredje kjøring, se §5.1: de samme 12 tjenestene, pluss `catalog-full.jsonld` og 5 sider |
| [#563] `POST /api/katalog/apen/eksport?versjon=1.2.1&dato=2026-12-23&skriv=true` | | Fjerde kjøring (ny kopi 2026-12-23, etter navneformen for Trygderetten): 12 tjenester. Endret er bare `ri:klageinstans` «TRYGDERETTEN» → «Trygderetten» (12 forekomster i 6 filer), versjon og dato. Sidene er uendret |

Pasientreiser har nå 4 premisser (klassene). Skjemaforslagene er målt av juristagenten: 33/33 = 1,00 (0,90–1,00), 3 usikre utenfor nevneren
(`juristrunde/sykt-barn/skjemakobling-*`). De tre tvilsomme og de to usikre mønstrene («henvisning», «Bu og miljø …») er holdt tilbake. Forslagene
står som maskinelle forslag (Venter), ikke godkjent.

**Rekkefølgen mot den delte basen** (gjøres av hovedøkta etter fletting, ikke av piloten):
1. Migrasjonen `VilkarSamleniva` kjøres når API-et startes fra master.
2. `POST /api/klasser/helseforetak` (tørrkjøring), så `?skriv=true` (§11).
3. `POST /api/fasit/tjenester/import?fil=sykt-barn.json` (tørrkjøring), så `&torrkjoring=false`, så én gang til: skal gi 0 nye kanter.
4. `POST /api/fasit/tjenester/skjemakobling?fil=sykt-barn-skjemaregler.json&torrkjoring=false`. Forslagene står som maskinelle forslag med målt presisjon; ingen godkjenning.
5. Eksporten kan kjøres på nytt mot den delte basen; den gir de samme filene så lenge fasiten og aktørene er de samme.

**Publisering til Pages:** filene i `nettside/katalog/tjenester/` er en del av PR-en og publiseres av `deploy-nettside.yml` når PR-en flettes
til master. Ingen egen handling trengs. Senere endringer: rett fasiten, kjør steg 3 og eksporten med ny `versjon` og `dato`, og commit filene.

## 5. Den åpne katalogen

**Prosjekteierens avgjørelse 2026-12-11:** åpen katalog som statiske filer på GitHub Pages. Dette erstatter for piloten de høstbare endepunktene
i docs/04 §13 og docs/05 §1.2, som ikke er bygget.

**Hvor:** `nettside/katalog/tjenester/` i repoet. Nettsiden publiseres av `.github/workflows/deploy-nettside.yml` til grenen `gh-pages` ved hver
push til master som endrer `nettside/**`. Filene blir altså offentlige når PR-en flettes, ikke før.

**URL-mønster** (for arbeidsflate og andre):
- katalogen: `https://finnuro.github.io/regel-ide/katalog/tjenester/catalog.jsonld`
- én tjeneste: `https://finnuro.github.io/regel-ide/katalog/tjenester/<id>.jsonld`, der `<id>` er id-en i tabellen i §1 (stabil, og fra 1.2.0
  også `dct:identifier`)
- alt i én fil: `https://finnuro.github.io/regel-ide/katalog/tjenester/catalog-full.jsonld` (#566)
- livshendelsen og klassene: `…/livshendelser/alvorlig-sykt-barn`, `…/aktorer/klasse/<navn>` (HTML med JSON-LD, #566)
- skjemaet: `https://finnuro.github.io/regel-ide/katalog/tjenester/tjeneste.schema.json`
- utvidelsen: `https://finnuro.github.io/regel-ide/ns/rettighet#`

**Profilen er CPSV-AP-NO 1.2.0** (Gjeldende, 2026-05-05). Bestillingen nevnte `cpsvno:hasOutputType`. Den finnes bare i utkastet til 2.0, og
Digdirs SHACL for 1.2 krever `cpsvno:hasPossibleOutput`. Filene har begge: `hasPossibleOutput` med `dct:type` fra `service-output-type`, og
`hasOutputType` for 2.0.

| Det bestillingen ba om | Hvordan det står i filene |
|---|---|
| `@context`, `cpsv:PublicService` | Ja, med prefikser |
| `cv:hasCompetentAuthority` (orgnr- eller Enhetsregister-URI) | `cv:PublicOrganisation` med IRI i Digdirs organisasjonskatalog (`https://organization-catalog.fellesdatakatalog.digdir.no/organizations/<orgnr>`), som CPSV-AP-NO 1.2 anbefaler; for en klasse (kommune) en IRI i katalogen og `ri:aktortype` |
| `cv:hasLegalResource` / `cpsv:follows` (ELI eller Lovdata ned på paragraf) | `cv:hasLegalResource` til `eli:LegalResource` med IRI `<ELI>/§<nr>`, `rdfs:seeAlso` til Lovdata og leddene i `ri:eId`. `cpsv:follows` (via `cpsv:Rule`) er ikke brukt: regelen ville bare gjentatt hjemmelen |
| `cv:holdsRequirement` | `cv:Requirement` per vilkår, med hjemmel i `ri:hjemmel` |
| `cv:isGroupedBy` og `cv:LifeEvent` | Livshendelsen i §2 |
| `cv:contactPoint` | `cv:ContactPoint` med `cv:contactPage`, eller tekst når kontaktpunktet er lokalt (kommunen) |
| `cpsvno:hasOutputType` | Se over |
| Versjon og dato | `owl:versionInfo`, `dct:modified` (og `dct:issued` på katalogen) |
| Lisens NLOD 2.0 | `http://publications.europa.eu/resource/authority/licence/NLOD_2_0` (EUs liste, som SHACL-en krever; `data.norge.no/nlod`-URI-en bryter mønsteret) |

**Validering mot Digdirs SHACL** (`CPSV-AP-NO_shacl_shapes_v1.ttl`, versjon 1.2.000, hentet 2026-12-11; skriptet
`data/fasit/tjenester/valider-katalog.py`, pyshacl 0.40 med RDFS-inferens og underklassene `cpsv:PublicService ⊂ cpsvno:Service` og
`cv:LifeEvent ⊂ cv:Event`):
- **0 brudd** for alle 12 tjenester og katalogen (2026-12-16, versjon 1.1.0; versjon 1.2.0 i §5.1). Før klassene for helseforetak fantes, hadde pasientreiser 2 brudd
  (kompetent organ og eier manglet).
- **7 advarsler:** 5 kontaktpunkter uten lenke, e-post eller telefon (de kommunale; kontaktpunktet er kommunen der familien bor, og ingen
  adresse gjettes), og 2 om at livshendelsens `dct:type` ikke er fra `event-type` (SHACL-en sjekker `cv:Event` med det vokabularet, men
  CPSV-AP-NO sier at en livshendelse skal ha type fra `life-event-type`, som den har).
- Første validering ga 39 brudd. Rettet i eksporten: `dct:isPartOf` peker i CPSV-AP-NO på en tjeneste og er tatt ut; `cv:ownedBy` er påkrevd for
  `cpsvno:Service` og settes til den ansvarlige aktøren; utgiveren fikk `dct:identifier` og `dct:title`.

### 5.1 Rettinger for konsumentene (#566, 2026-12-16)

Funnet da arbeidsflate ble første konsument (FinnurO/arbeidsflate#1). Versjon 1.2.0. De andre funnene i saken (skjemalenker for de kommunale
rettighetene, Lovdata-lenker ned på ledd, satser, sammenhenger mellom tjenester) er ikke med.

| Funn | Retting |
|---|---|
| `catalog.jsonld` lister tjenestene bare som lenker; en konsument må gjøre 13 forespørsler | `catalog-full.jsonld`: den samme katalogen (samme `@id` og felt) der `dcatno:containsService` har hele tjenestenodene i stedet for lenker. Samme form som `catalog.jsonld`, så samme kode leser den. |
| Adresser med «§» er ikke gyldige URI-er | Alle IRI-er prosentkodes ved eksport (`ApenTjenestekatalogJsonLd.SomUri`, RFC 3986, UTF-8, store heksadesimaler): `…/nor/§9-10` → `…/nor/%C2%A79-10`, også Lovdata-lenkene. En adresse som alt er kodet, kodes ikke på nytt. `ri:eId` er tekst og beholder «§». Lovdata svarer på den kodede formen (ELI 200, paragraflenken 303 til paragrafen, kontrollert 2026-12-16). |
| Tjenestene mangler en kort, stabil id | `dct:identifier` er id-en i §1 (`pleiepenger`), lik filnavnet. Var URL-en. CPSV-AP-NO tillater én `dct:identifier`, som literal eller IRI; `@id` er fortsatt URL-en. Eksporten avviser en id som ikke er en slug. |
| Livshendelsen og klassene svarer 404 | Eksporten skriver en HTML-side per livshendelse og per klasse eller rolle uten orgnr (`livshendelser/alvorlig-sykt-barn.html`, `aktorer/klasse/{kommune,statsforvalter,regionalt-helseforetak,helseforetak}.html`). Pages svarer på adressen uten `.html` med fila, slik `nettside/ns/rettighet.html` svarer på navnerommet. IRI-ene er derfor uendret. Hver side har noden som JSON-LD i `<script type="application/ld+json">` og en tabell over hvor den står i katalogen. |

**Bakoverkompatibilitet.** Tjenestefilene og `catalog.jsonld` ligger på de samme adressene, og tjeneste-URI-ene (`<id>.jsonld`) er uendret,
fordi id-ene er ASCII. Det som er endret i filene, er bare de prosentkodede ELI- og Lovdata-IRI-ene, `dct:identifier` på tjenesten og
`owl:versionInfo` (målt: med «%C2%A7» tilbakeført til «§» og de to feltene tilbakeført er alle 13 filene tegn for tegn like 1.1.0). arbeidsflate
(`packages/oversikt-api/src/tjenestekatalog.ts`) prosentkoder alt selv med `somUri` (`encodeURI(decodeURI(x))`), som gir det samme, og slår opp
`cv:hasLegalResource` på IRI-en fra den samme fila, så oppslaget treffer fortsatt. Den leser ikke `dct:identifier` (id-en utledes av URL-en).
Målt 2026-12-16: arbeidsflates adapter (`fraKatalog`/`hentKatalogbilde` fra `origin/main`) gir de samme 12 tjenestene, felt for felt (bortsett fra
versjonen), fra 1.1.0 og 1.2.0, og det samme fra `catalog-full.jsonld` lest direkte (`dcatno:containsService` som tjenestene).

**Kjøringen:** `regelide_test` laget med pg_dump av den delte basen (som hadde de 12 tjenestene fra før), API fra grenen på 5387, eksporten med
`versjon=1.2.0&dato=2026-12-16&skriv=true`, kopien slettet etterpå. Den delte basen er bare lest.

**Validering mot Digdirs SHACL** (samme former og skript som over; skriptet leser nå også JSON-LD-en i sidene, og tar én fil som argument):
- `catalog-full.jsonld` alene: 3 649 tripler, de samme som de 13 filene til sammen. **0 brudd**, de samme 7 advarslene.
- Hele mappa (de 13 filene, den samlede fila og sidene): 6 010 tripler, **0 brudd**, 12 advarsler. De blanke nodene (hjemler, premisser,
  kontaktpunkter) kommer to ganger når både tjenestefilene og den samlede fila leses, og de 5 advarslene om kontaktpunkt dobles derfor. En høster
  bør lese den ene eller den andre (README).

**Kode:** `src/RegelIde.Data/ApenTjenestekatalog.cs` (`ApenTjenestekatalogTjeneste` leser basen, `ApenTjenestekatalogJsonLd` bygger filene som
en ren funksjon) og endepunktet `POST /api/katalog/apen/eksport` i `Program.cs`. Testene: `ApenTjenestekatalogJsonLdTests` og
`TjenestefasitImportTests`.

## 6. Utvidelsen `ri:`

CPSV-AP-NO dekker ikke vilkår med hjemmel, klageinstans eller ansvarlig med hjemmel (docs/36 F6). Det står i navnerommet
`https://finnuro.github.io/regel-ide/ns/rettighet#`, dokumentert på `nettside/ns/rettighet.html`: `ri:hjemmel` (ELI, eId, henvisning),
`ri:ansvarlig`/`ri:klageinstans`/`ri:deltaker` (premisser med kategori, type, undertype, aktør, motpart, hjemmel, status og kunnskapsstatus),
`ri:vilkarstype`, `ri:vurderingstype`, `ri:handling`, `ri:godkjenning`, `ri:kjentHull` og `ri:presisjon`.

## 7. Juristrundene og presisjonen

To runder med juristagenten (en KI, CLAUDE.md §23) på hjemmel, ansvarlig, klageinstans og vilkår. Kortene, dommene, svarene og replikkene ligger i
`data/fasit/tjenester/juristrunde/sykt-barn/`. Holder = riktig, innvending = feil, kontroller utenfor nevneren. Wilson 95 %.

| Del | Runde 1 (forslaget) | Runde 2 (etter rettingene) |
|---|---|---|
| Hjemmel (per tjeneste) | 2/12 = 0,17 (0,05–0,45) | 11/12 = 0,92 (0,65–0,99) |
| Ansvarlig | 14/15 = 0,93 (0,70–0,99) | 17/18 = 0,94 (0,74–0,99) |
| Klageinstans | 11/18 = 0,61 (0,39–0,80) | 18/18 = 1,00 (0,82–1,00) |
| Vilkår | 42/53 = 0,79 (0,67–0,88) | 57/63 = 0,90 (0,81–0,96) |
| **Alle** | **69/98 = 0,70 (0,61–0,79)** | **103/111 = 0,93 (0,86–0,96)** |

Runde 2 er målt på det rettede forslaget, med samme rettigheter som runde 1, og er derfor optimistisk (som andre slike målinger i registeret).
Presisjonsregisteret har tallet under `tjenestefasit-sykt-barn` (nøklene `fasit:tjenester/sykt-barn.json` på tjenester, strukturkanter og
vilkår). De åtte lave innvendingene i runde 2 er rettet etterpå og ikke målt på nytt.

**Det juristen fant i runde 1** (alt rettet): klagekanten i Nav gikk fra etaten til seg selv, og ville blitt avvist av databasen
(`ck_strukturkanter_ikke_selv`); pasientreiser manglet vedtaksorganet og sørge-for-ansvaret; kravfristen i ftrl. § 22-13 manglet for Nav-ytelsene;
bortfall ved institusjonsopphold (§ 6-8) manglet for hjelpestønad; «hjelpestønad først» er utmåling, ikke vilkår; flere hjemler pekte på
innledningsledd i stedet for bokstavpunktene; legeerklæringen var blandet inn i materielle vilkår.

**Uenighet:** ingen. Modellereren svarte «delvis» på ett kort (P betaling på pasientreiser beholdes ved siden av vedtaket) og «avvis» på ett
(barnekoordinator er F sørge for, ikke K oppnevning, fordi hvem i kommunen som får oppgaven, er intern arbeidsfordeling). Juristen godtok begge.

**Rettighetene regnes som publisert** etter juristrunden, som maskinelt forslag med målt presisjon (avgjørelsen). Prosjekteieren godkjenner ikke
hver enkelt. I basen står de som `faglig_vurdert`.

**Funn utenfor omfanget:** teksten til pbrl. § 2-1 a ligger i korpuset under eId `§2-1`, og det finnes ingen node `§2-1a` (juristen, runde 2).
BPA-hjemmelen `§2-1/ledd-2` gir riktig tekst nå, men brytes hvis korpuset rettes. Bør til kildefeilkøen.

## 8. Prosjekteierens avgjørelser 2026-12-11 og det som står igjen

1. **Nav-ytelsene er instanser** eid av Nav (§1). Pasientreiser er master (begrunnelsen i §1).
2. **Klassene «regionalt helseforetak» og «helseforetak»** er laget før fletting (§11). Pasientreiser har nå ansvarlig og klageinstans.
3. **Skjemakoblingen er målt** av juristagenten (§4): 33/33, de usikre og de tre tvilsomme holdt tilbake. Forslagene står som maskinelle
   forslag (status Venter i `handling_masterforslag`, vist i KI-sporet med målt presisjon), ikke godkjent.
4. **Utgiveren** av katalogen står uten organisasjonsnummer til registrering på data.norge.no blir aktuelt (ikke med i piloten).
5. **Nav klageinstans og Arbeids- og velferdsdirektoratet** håndteres av #560 (etat og hovedkontor etter Forvaltningsdatabasen). Klagekanten står
   som den er.

## 9. Dekningstabell mot Løvemammaenes rettighetsside

Løvemammaenes side `https://lovemammaene.no/rettigheter/` hadde 82 temaer 2026-12-11. Tabellen har bare titlene og vår klassifisering, ingen
tekst fra dem. **(a)** rettighet vi kan levere som master med hjemmel; **(b)** klagevei eller organ; **(c)** organisasjonens eget stoff (råd,
erfaring, oversikter). «Levert» betyr med i denne piloten. Hjemmelshenvisningen i (a) er vår foreløpige lesning og ikke kontrollert av juristen.

**Hovedtall:** (a) 40, av dem 14 dekket av piloten (de 12 rettighetene, pluss «Avlastning i ferier» og delvis «Rettigheter når barn dør»); (b) 18;
(c) 24.

| Tema (tittel hos Løvemammaene) | Klasse | Hos oss |
|---|---|---|
| Akuttplan | c | |
| Ansvarsgruppemøte | c | |
| Apotektjenester | c | |
| ASK / symbolspråk | a | Kan leveres (hjelpemidler, opplæringslova) |
| Avlastning | a | Levert (`avlastning`) |
| Avlastning i ferier | a | Levert som del av `avlastning` |
| Bandagist / helsebutikk | c | |
| Barnekoordinator | a | Levert (`barnekoordinator`) |
| Barnepalliative team | b | |
| Barnets beste | c | |
| Behandlingshjelpemidler | a | Kan leveres (ftrl. kap. 5) |
| Behandlingsreiser | a | Kan leveres (spesialisthelsetjenesten) |
| Bolig / Husbanken | a | Kan leveres (bostøtte, startlån) |
| BPA | a | Levert (`bpa`) |
| Brillestøtte | a | Kan leveres (ftrl. § 10-7 a) |
| BUP / BUPA | b | |
| CL-team på sykehus | b | |
| CRPD i norsk lov– om rettigheter og saksbehandling | c | |
| Energiøkonomisering | c | Uklart om det er en rettighet; ikke vurdert |
| Familievernkontoret | b | |
| Ferie med ekstra hjelpebehov | c | |
| Fosterforeldre til barn med funksjonsvariasjon eller sykdom | c | |
| Fysio- og ergoterapi | a | Kan leveres (hol. § 3-2) |
| Grunnstønad | a | Levert (`grunnstonad`) |
| Habilitering og rehabilitering | a | Kan leveres (hol. § 3-2 nr. 5, forskrift om habilitering) |
| Helfo | b | |
| Helsetilsynet | b | |
| Hjelpemidler og tilrettelegging fra NAV | a | Levert (`hjelpemidler`) |
| Hjelpestønad | a | Levert (`hjelpestonad`) |
| Individuell plan (IP) | a | Levert (`individuell-plan`) |
| Inntak av jodtabletter via PEG/knapp | c | |
| IOP og IUP | a | Kan leveres (opplæringslova) |
| Klage på bruk av tvang mot barn og unge med utviklingshemming | b | |
| Klage på BUP (barne- og ungdomspsykiatrien) | b | |
| Klage på vedtak fra kommunen | b | Klageinstansen står i hver kommunal master (pbrl. § 7-2) |
| Klage på vedtak fra NAV | b | Klageinstansen står i hver Nav-master (ftrl. § 21-12) |
| Kommunale tjenester | c | |
| Kompetansesentre | b | |
| Konflikter mellom hjem og barnehage/skole | c | |
| Koordinator | a | Kan leveres (hol. § 7-2, pbrl. § 2-5 b) |
| Ledsagerbevis | a | Kan leveres hvis hjemmel finnes; ikke kontrollert |
| Likestilling og diskriminering | b | |
| Logoped og audiopedagog | a | Kan leveres (opplæringslova, hol.) |
| NAV-bil og spesialtilpasninger | a | Kan leveres (ftrl. § 10-7 første ledd bokstav h) |
| Omsorgsdager fra NAV (sykt barn-dager) | a | Levert (`omsorgsdager`) |
| Omsorgsstønad fra kommunen | a | Levert (`omsorgsstonad`) |
| Opplæringspenger | a | Levert (`opplaeringspenger`) |
| Ortopediteknikk | a | Kan leveres (ftrl. § 10-7 første ledd bokstav i) |
| Overganger fra barn til voksen – en veileder | c | |
| Overgangsstønad | a | Kan leveres (ftrl. kap. 15) |
| Parforhold | c | |
| Parkeringstillatelse (HC-bevis) | a | Kan leveres (forskrift om parkering for forflytningshemmede) |
| Pasient- og brukerombudet | b | |
| Pasientreiser | a | Levert (`pasientreiser`) |
| Pensjon | a | Kan leveres (ftrl., omsorgsopptjening) |
| Pleiepenger | a | Levert (`pleiepenger`) |
| PPT | b | |
| Råd for personer med funksjonsvariasjon | b | |
| Rettigheter når barn dør | a | Delvis levert (pleiepenger § 9-10 fjerde ledd, forhøyet hjelpestønad § 6-5 fjerde ledd) |
| Sivilombudet | b | |
| Sjelden diagnose – hva nå? | c | |
| Skatt ved erstatning | c | |
| Skattemelding | c | |
| Skolemiljø – kapittel 12 | a | Kan leveres (opplæringslova kap. 12) |
| Smertebehandling av barn | c | |
| Søsken som pårørende | c | |
| Spesialisthelsetjenesten | a | Kan leveres (pbrl. § 2-2) |
| Statped | b | |
| Statsforvalteren | b | Klageinstans i de kommunale masterne og pasientreiser |
| Støttekontakt/ fritidskontakt | a | Kan leveres (hol. § 3-2 første ledd nr. 6 b) |
| Tannhelse og tannbehandling | a | Kan leveres (tannhelsetjenesteloven, ftrl. kap. 5) |
| Tegnspråk | a | Kan leveres (barnehageloven § 38 finnes alt som master t07; opplæringslova) |
| Tilbud til barn og unge, og deres pårørende | c | |
| Tilbud til fagfolk | c | |
| Tilpasset opplæring og individuell tilrettelegging i skolen | a | Kan leveres (opplæringslova) |
| Tilrettelagt fritid | c | |
| Tilrettelagt skoleskyss | a | Kan leveres (opplæringslova) |
| Tolk | a | Kan leveres (ftrl. § 10-7 første ledd bokstav f) |
| TT-kort (tilrettelagt transport) | a | Kan leveres hvis hjemmel finnes; fylkeskommunal ordning, ikke kontrollert |
| Tvang mot barn – bedre løsninger | c | |
| Universell utforming | c | |
| Utsatt skolestart | a | Kan leveres (opplæringslova) |

## 10. Det som ikke er sjekket

- Om Lovdata løser ELI med paragraf (`…/nor/§9-10`) til paragrafen og ikke bare til dokumentet. Adressen svarer 200; `rdfs:seeAlso` peker derfor
  også på Lovdatas paragraflenke, som er kontrollert (303 til paragrafen).
- Hjemlene i dekningstabellens kolonne «Hos oss» for temaene som ikke er levert.
- [ENDRET 2026-12-23, #563] Trygderetten (974761084) manglet en godkjent navneform, så filene viste registernavnet «TRYGDERETTEN». Fra
  versjon 1.2.1 har den navneformen «Trygderetten» med hjemmel i trygderettsloven § 1 første ledd (normalisering: leddet har ubestemt form,
  «en uavhengig og upartisk Trygderett»). Kallene mot den delte basen står i #563-PR-en. Aktørsiden viser fortsatt «hjemmel for aktøren
  mangler»: § 1 er en formålsbestemmelse, ikke et opprettingsvedtak, og `hjemmel_art` er ikke satt (docs/33 §5.9, #441).
- Om lenkene til nav.no og helsenorge.no er stabile. De svarte 200 2026-12-11 (ingen tekst er hentet).

## 11. Klassene «regionalt helseforetak» og «helseforetak» (prosjekteierens avgjørelse 2026-12-11)

**Hvorfor:** pasientreiser trenger dem for ansvarlig og klageinstans (§1). Prosjekteieren ba om dem før fletting, med medlemmene fra
Enhetsregisteret og organiseringen fra Forvaltningsdatabasen (docs/37 §11.9: de organisatoriske relasjonene følger Forvaltningsdatabasen; loven
avgjør bare kompetansen).

**Endepunkt:** `POST /api/klasser/helseforetak` (tørrkjøring), `?skriv=true` skriver. `HelseforetakKlasserTjeneste`
(`src/RegelIde.Data/HelseforetakKlasser.cs`), oppdagelseskilden `monster:helseforetak-klasser`, alt `maskinelt_foreslatt`. Idempotent. Egen
tjeneste fordi #560 (ikke flettet) eier `ForvaltningsdatabaseGrupper.cs` og `ForvaltningsdatabaseEtatHovedkontor.cs`.

| Det som skrives | Grunnlag |
|---|---|
| Klassen «regionalt helseforetak» | Hjemmel helseforetaksloven § 2 andre ledd («Regionalt helseforetak er virksomhet som eies av staten alene …»), tekstfunn |
| Klassen «helseforetak» | Hjemmel § 2 tredje ledd («Helseforetak er virksomhet som eies av ett eller flere regionale helseforetak …»), tekstfunn |
| Aktører for medlemmene som mangler | Enhetsregisteret, registernavnet rått (#158) |
| M `medlem_av` fra hvert medlem til klassen | Enhetsregisteret: aktive hovedenheter med organisasjonsform SÆR og navn som slutter på « RHF» (4) eller « HF» (32), hentet 2026-12-11 (`Seed/helseforetak-klasser.json`). Eksternt dokumentert (register, sekundær): vedtakene etter § 8 og § 9 er ikke i korpuset |
| Kobling til enheten og R `administrativt_underordnet` Helse- og omsorgsdepartementet | Bare for de 8 som står i Forvaltningsdatabasen (tilknytningsform 46 Helseforetak, nærmeste overordnede departementet): de fire RHF-ene og Sykehusbygg, Helsetjenestens driftsorganisasjon for nødnett, Sykehusinnkjøp og Pasientreiser HF. Eksternt dokumentert med Sikts sitering |

**Det Forvaltningsdatabasen ikke har:** de 28 andre HF-ene (sykehusene og sykehusapotekene) står ikke der. De får klassen, men ingen R: eieren etter
§ 2 tredje ledd er et regionalt helseforetak, og hvilket står ikke i registrene vi leser. Det gjettes ikke. Forvaltningsdatabasen har ingen gruppe
for RHF-ene eller HF-ene, så klassene bygger på loven, ikke på en gruppe (forskjellen fra #560). Pasientreiser HF har ikke orgnr i
Forvaltningsdatabasen og er koblet på navn.

**Kjørt i testkopien:** se §4.

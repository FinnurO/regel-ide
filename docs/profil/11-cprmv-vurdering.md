# CPRMV vurdert mot profilforslaget og strukturmodellen

[Ny, 2026-12-02] Prosjekteieren ba 2. desember 2026 om en vurdering av CPRMV (Core Public Rule Management Vocabulary). Notatet sier hva CPRMV er, hvordan det forholder seg til de andre standardene og til vår modell, og hvordan tjenesteleddet (rettskilde → organisasjon → tjeneste) i en demo av barnehageloven kan illustreres med CPRMV og CPSV-AP-NO (§7). Demoen bygges ikke her.

**Besluttet 2. desember 2026: følge med.** [ENDRET, prosjekteierens avgjørelse 2026-12-02, etter funnene i dette notatet. Prosjekteieren hadde først bestemt at CPRMV skulle inn som standard i profilforslaget.] CPRMV føres som RUML (09) og HTML4EU (10): det står i sjekklisten (08) med utløserne i §8, og mappingnotatet (04) får ingen koblingsrader for CPRMV. Koblingene i §4 er forslag hvis CPRMV tas opp igjen. Demoen bruker CPRMV bare som illustrasjon. Juristrunden rettet to feil i 04 som gjelder uansett (§9).

Status: besluttet (følge med). Normativt: nei (informativt, som 04).

**Kortversjon.** CPRMV er et RDF-vokabular for å beskrive regler som offentlige organer lager og publiserer: lover, analyser, beslutningsmodeller, testsett og forklaringer. Det kommer fra det nederlandske innenriksdepartementet (MinBZK), er redigert i ICTU og er et første offentlige arbeidsutkast (versjon 0.4.3, 6. november 2026). Kjerneideen er at et regelsett er resultatet av en offentlig tjeneste, laget med en kjent metode, og at regelsett bygger på hverandre i lag fra naturlig språk til kjørbar kode. CPRMV utvider CPSV-AP. Det har ingen kompetanse, plikter, klasser, roller, områder, kunnskapsstatus eller hjemmel per kobling. Det gir oss en konvolutt for rettskilder og analyser (`RuleSet` og `Rule`), en kjede for hva som bygger på hva (`isBasedOn`), lagdeling (Echelon) og en verdiliste over metoder. Hjemmel per kobling kan bevares ved å pakke hvert utsagn vårt som en regel i en analyse som bygger på lovens bestemmelse (§7.3). Juristrunden (§9) viste at registerbegrepene `AcknowledgedOrganisation` og `AcknowledgedService` er offisiell anerkjennelse i et register, ikke rettslig ansvar. De kan ikke brukes av oss som data. Ansvaret for en tjeneste uttrykkes med `cv:hasCompetentAuthority` i CPSV-AP-NO. Prosjekteieren valgte **følge med** (§8): CPRMV er et første utkast med uklar status og selvmotsigende lisens, og CPSV-AP-NO har fjernet `cv:Output`, som et CPRMV-regelsett bygger på.

---

## 1. Kildene og merkingen

Merkingen er den samme som i 04: **(v)** er slått opp i primærkilden, **(ikke verifisert)** betyr at kilden ikke kunne nås eller ikke sier noe, og **[slutning]** er vår egen slutning. Alt er hentet 2026-12-02. Filene ble lastet ned til en egen mappe og lest som data. Ingenting fra repoet til CPRMV er kjørt.

Kortnøkler:
- **[RS]** Spesifikasjonen (ReSpec) 0.4.3: https://cprmv.open-rules.eu/respec (samme innhold som https://standaarden.open-regels.nl/standards/cprmv/0.4.3, sammenlignet byte for byte).
- **[TTL]** Vokabularet: `rdf/0.4.3/cprmv.ttl`. **[SHACL]** `rdf/0.4.3/cprmv.shacl.ttl`. **[EKS]** `rdf/0.4.3/test.ttl` og `testbwb.ttl`. Alle fra https://git.open-regels.nl/standards/cprmv (gren `main`, lest gjennom GitLab-API-et).
- **[REPO]** Samme repo: `README.md`, `ROADMAP.md`, `CHANGELOG.md`, `LICENSE`, `html/js/config.js` (ReSpec-oppsettet) og `rdf/0.4.3/methods/`.
- **[API]** https://cprmv.open-regels.nl/health (svarte versjon 0.4.3, utgave v2026.11.2).
- **[SEMIC139]** SEMIC-saken «Addition of Procedure»: https://github.com/SEMICeu/CPSV-AP/issues/139, kommentar 2026-06-01 fra en av forfatterne av CPRMV.
- **[ALGOS82]** https://github.com/datagouv/algos.data.gouv.fr/issues/82 (2026-11-13).
- **[RONL]** https://regels.overheid.nl og https://regels.overheid.nl/standaarden.
- **[GT4A]** https://digicampus.gitlab.io/gt4a/sga2-wp8/ (GovTech4All, pilot 8).
- **[CPSV-AP-NO]** https://data.norge.no/specification/cpsv-ap-no (1.2.0) og rolletypene https://data.norge.no/vocabulary/role-type.
- **[CPOV]** https://semiceu.github.io/CPOV/releases/2.1.2/
- **[BHL]** Barnehageloven, LOV-2005-06-17-64: https://lovdata.no/dokument/NL/lov/2005-06-17-64 (konsolidert, sist endret med virkning fra 2026-08-01).
- **[FIM]** Tyske FIM-leistungen, bare søketreff (fimportal.de), ikke primærkilde.

---

## 2. Hva CPRMV er

### 2.1 Det som er dokumentert

| Tema | Hva kilden sier | |
|---|---|---|
| Navn og formål | Core Public Rule Management Vocabulary. Et vokabular for kunnskap om regler, både i naturlig språk (lovartikler) og som formelle forretningsregler, og om hvordan regler henger sammen med hverandre og med CPSV. Grunntanken er at alle regler er resultatet av en tjeneste som et offentlig organ leverer | (v) [TTL; RS §1.1] |
| Versjon og dato | 0.4.3, publisert 6. november 2026. Forrige versjon 0.4.2 kom 2. oktober 2026. Vokabularfila har `dct:created` 2026-04-20. Repoet ga ut v2026.11.2 den 28. november 2026, men vokabularet er fortsatt 0.4.3 | (v) [RS; REPO; API] |
| Status | «First public working draft». Merket som standard fra MinBZK (det nederlandske innenriksdepartementet), men med teksten at det ikke er godkjent av «TO». Spesifikasjonen sier at den kan endres, fjernes eller erstattes | (v) [RS] |
| Hvem står bak | To redaktører i ICTU (et nederlandsk statlig IT-kontor), fire forfattere (tre i ICTU, én i et konsulentselskap). Spesifikasjonen bruker ReSpec-malen og logoen til Logius, men oppgir ikke Logius som eier [slutning: malen, ikke eierskapet] | (v) [RS; REPO config.js] |
| Sammenheng | Utvikles i det nederlandske prosjektet regels.overheid.nl og i GovTech4All pilot 8 med greske, franske og spanske partnere (GRNET, ICTU, DINUM, LANTIK). Piloten varer til sommeren 2027 | (v) [RS §2; GT4A] |
| Selvbeskrivelse | En av forfatterne kalte vokabularet uoffisielt og åpent for debatt i SEMIC-saken CPSV-AP #139 (1. juni 2026) | (v) [SEMIC139] |
| Lisens | Selvmotsigende: spesifikasjonsteksten er CC0, vokabularfila oppgir CC BY 4.0, og koden (API-et) er EUPL-1.2 | (v) [RS; TTL; REPO] |
| Namespace | `https://standaarden.open-regels.nl/standards/cprmv/0.4.3#`. Versjonsnummeret står i adressen, så hver versjon gir nye IRI-er | (v) [TTL] |
| Neste versjon | 0.4.4 er varslet til 21. desember 2026. Echelon og RuleMethod skal da bli «soft typed» med en egenskap i stedet for klasser. Veikartet sier selv at det kan endres uten varsel | (v) [REPO ROADMAP] |
| Verktøy | CPRMV API (FastAPI) henter regelsett fra offisielle publiseringer (BWB, CVDR, EU Cellar, Operaton) og returnerer dem som CPRMV. Det har også et MCP-endepunkt for KI-verktøy | (v) [REPO README; API] |
| Repo | https://git.open-regels.nl/standards/cprmv, speilet til https://github.com/open-regels/cprmv (opprettet 2026-11-24). Lenken «Latest editor's draft» (https://standards.github.io/cprmv/) svarte 404 | (v) |

### 2.2 Begrepene

| Term | Hva det er | |
|---|---|---|
| `RuleSet` | En samling regler som er avtalt («agreed upon») som resultatet av en overveielse i en offentlig tjeneste. Underklasse av `frbr:Endeavor` (verk, uttrykk, manifestasjon eller eksemplar), `cv:Output` og `prov:Bundle`. Påkrevd: `id`, `validFrom` (nøyaktig én), `hasMethod` (minst én), `isOutputOf` (minst én `cpsv:PublicService`) og minst én regel i `hasPart` | (v) [TTL; SHACL] |
| `Rule` | En del av et regelsett, i hvilken som helst form. Underklasse av `prov:Entity`. `id` (påkrevd), `definition` og `postDefinition` (tekst eller RDF, høyst én av hver), `sourcequote`, `comment`, `isBasedOn`, `hasPart` (ordnet liste) | (v) [TTL; SHACL] |
| `isBasedOn` | Et regelsett eller en regel er avledet av et annet, ved analyse eller formalisering. Underegenskap av `prov:wasDerivedFrom` og `frbr:relatedEndeavour`. Fra 0.4.1 ikke lenger underegenskap av `eli:based_on` | (v) [TTL; REPO CHANGELOG] |
| `isOutputOf` | Regelsettet er laget i en offentlig tjeneste. Påkrevd | (v) [TTL; SHACL] |
| `Analysis`, `DecisionModel` | Regelsett laget med en analysemetode eller en formaliseringsmetode. `hasAnalysis` fra beslutningsmodell til analyse | (v) [TTL] |
| `Parameter` | En regel med en enkel verdi (tall, dato) som endres oftere enn resten | (v) [TTL] |
| `Explanation` | En regel som forklarer én regel eller ett regelsett (`explains`, nøyaktig én i SHACL) | (v) [TTL; SHACL] |
| `TestSet`, `TestCase`, `Decision`, `Case` | Testsett og testtilfeller, enkeltavgjørelser og saker med avgjørelser, alle som regler eller regelsett | (v) [TTL] |
| `Instrument`: `Standard`, `Tool`, `Method` | Det som brukes til å lage regler | (v) [TTL] |
| `RuleMethod` og underklassene | Analysis-, Formalisation-, Serialisation-, Codification-, Execution-, Explanation-, Test-, Publication- og ReferenceMethod | (v) [TTL] |
| `OrganisationRegister`, `OrganisationCatalog`, `AcknowledgedOrganisation` | Publiseringsmetode, regelsett og regel for et register over organisasjoner som lager regelsett. Regelen «anerkjenner» (`acknowledges`) en `cv:PublicOrganisation` | (v) [TTL; SHACL] |
| `ServiceRegister`, `ServiceCatalog`, `AcknowledgedService` | Det samme for tjenester. Definisjonen av ServiceRegister sier at alle tjenester lager regelsett | (v) [TTL] |
| `Echelon` og underklassene | Lagene Natural, Semantic, Ontologic, Logic, Operable og Support (§2.3) | (v) [TTL] |

### 2.3 Echelon og metodene

Echelon er lag i arbeidet fra lovtekst til kjørbare regler, hentet fra designforskning (Mesarovic mfl.) og tjenestestyringsmodellen USM (v) [RS §1.3; TTL]:

| Lag | Hva reglene er |
|---|---|
| Natural | Naturlig språk eller figurer som er avtalt |
| Semantic | Begreper («hva er») og normer («hva skal være») fra teksten |
| Ontologic | Relasjoner mellom begreper og normer i en informasjonsmodell |
| Logic | Logiske modeller som kan kjøres, for eksempel beslutnings- og prosessmodeller, ennå ikke knyttet til én organisasjon |
| Operable | Reglene som faktisk følges i en bestemt tjeneste i en bestemt organisasjon |
| Support | Regler for støtteprosessene (test, evaluering) |

Laget står ikke på regelsettet, men på metoden (`refinesFrom` og `refinesTowards`). SHACL sier hvilke lag hver metodetype kan gå fra og til. En publiseringsmetode må for eksempel gå mot Operable (v) [SHACL].

**Metodene** er en styrt verdiliste med rundt 35 metoder per 2026-12-02 (v) [RS kap. 4–6]. Analysemetoder: bwb og cvdr (nederlandsk statlig og lokal regelverkspublisering, bygget på Akoma Ntoso), fmx4 (Formex 4), flint, jas (juridisk analyseskjema) og iou-norms. Formaliseringsmetoder: dmn13, sttr, catala, openfisca, regelrecht, alef-regelspraak og regalgo. Kjøring: operaton. Referanse: juriconnect og eli (elinl, eksperimentell, og elifmx4). Registre: roo (det nederlandske registeret over offentlige organisasjoner) og dso-service-register. Ingen av dem gjelder norsk rett, Lovdata eller norsk ELI.

### 2.4 Hvem bruker det

- **CPRMV API** på cprmv.open-regels.nl (alias cprmv.open-rules.eu) kjører 0.4.3 (v) [API].
- **regels.overheid.nl** kalles «portalen» for standarden [RS §2]. Siden for standarder der nevner bare DMN, NORA og standaarden.overheid.nl, ikke CPRMV (v, 2026-12-02) [RONL].
- **To repoer under en redaktørs GitHub-konto** (en forretnings-API og en Turtle-editor) bruker vokabularet, ifølge sakene deres (v, bare sakstitler lest).
- **Frankrike:** en sak i registeret over offentlige algoritmer (algos.data.gouv.fr) foreslår å tilpasse feltene til CPOV, CPSV-AP og CPRMV (v) [ALGOS82]. Om det er gjort, er ikke verifisert.
- **SEMIC:** CPRMV er nevnt i en kommentar i CPSV-AP #139, ikke i noen SEMIC-utgivelse eller på Interoperable Europe (søk 2026-12-02) (v) [SEMIC139].
- **Forum Standaardisatie** (den nederlandske listen over åpne standarder): ikke funnet på oversiktssiden (bare den ene siden lest).
- Søkemotorer finner nesten ingenting om CPRMV (2026-12-02). Standarden er lite kjent utenfor miljøet som lager den.

### 2.5 Uoverensstemmelser i kildene

1. **Lisens:** CC0 i spesifikasjonen, CC BY 4.0 i vokabularfila, EUPL-1.2 for koden (v).
2. **Etiketter:** `Method` har etiketten «Tool», og `Explanation` har etiketten «TestCase» (v) [TTL]. Spesifikasjonen sier at RuleMethod er underklasse av Tool, vokabularfila sier Method (v) [RS §3.10; TTL].
3. **Datatyper:** `validFrom`, `validUntil` og `publishedOn` er erklært som objektegenskaper, men SHACL krever `xsd:date` (v).
4. **Kardinalitet:** spesifikasjonen sier at `acknowledges` er 0..1, SHACL krever minst én. `Explanation` kan forklare «one or multiple» regler i definisjonen, men nøyaktig én i SHACL (v).
5. **Eksemplene:** i `test.ttl` er `isOutputOf` for organisasjonskatalogen en `cv:PublicOrganisation`, mens SHACL krever `cpsv:PublicService`. BWB-eksempelet bruker `cprmv:providedBy`, som ikke er definert (v) [EKS].
6. **Echelon:** definisjonen sier at et regelsett kategoriseres i et lag, men det finnes ingen egenskap fra regelsett til lag (v).

---

## 3. Forholdet til andre standarder

| Standard | Forholdet | |
|---|---|---|
| **CPSV-AP 3.2.0** | CPRMV er en utvidelse. `RuleSet` er en `cv:Output`, og `isOutputOf` peker på `cpsv:PublicService`. CPSV-AP har `cpsv:Rule` («a document that sets out the specific rules»), men CPRMV kobler ikke `cpsv:Rule` til `RuleSet` med noe aksiom. I SEMIC139 foreslår en forfatter at `cpsv:Rule` kan ses som en forklaring av et regelsett | (v) [TTL; RS §1.1; SEMIC139] |
| **CPSV-AP-NO 1.2.0** | Bygger på CPSV-AP 3.2, men har **fjernet** `cv:Output` og `cpsv:produces`, fordi den norske profilen bare beskriver tjenester, ikke konkrete resultater. Et CPRMV-regelsett er et konkret resultat og faller derfor utenfor CPSV-AP-NO. `cv:hasCompetentAuthority` (1..n, `cv:PublicOrganisation`), `cv:hasLegalResource`, `cpsv:follows`, `dct:spatial` (EUs stedslister eller GeoNames) og `cv:hasParticipation` med fem rolletyper finnes | (v) [CPSV-AP-NO] |
| **CPOV 2.1.2** | `acknowledges` peker på `cv:PublicOrganisation`. CPRMV har ingen egne begreper for organisasjoner | (v) [TTL] |
| **ELI** | Prefikset `eli:` er erklært, men ikke brukt i vokabularet. ELI er en referansemetode (elinl, eksperimentell, for nederlandske regler, og elifmx4 for EU Cellar). Siden 0.4.1 er `RuleSet` ikke `eli:LegalResource` og `isBasedOn` ikke `eli:based_on`, fordi formaliseringer ikke er rettsressurser | (v) [TTL; RS kap. 5; REPO CHANGELOG] |
| **Akoma Ntoso** | Bare indirekte: metodene bwb, cvdr og fmx4 er beskrevet som bygget på Akoma Ntoso. Ingen AKN-klasser | (v) [RS kap. 5] |
| **LegalRuleML** | Ikke nevnt. Ville passet som en formaliseringsmetode [slutning] | (v, søkt i alle kildene) |
| **DMN 1.3** | Metoden dmn13 er en formaliseringsmetode. Operaton er en kjøremetode for DMN og BPMN. Veikartet vil lese DMN `knowledgeSource` som `isBasedOn` | (v) [RS kap. 5; REPO ROADMAP] |
| **LOMO** | Ikke nevnt. En LOMO-graf over en lov ville i CPRMV vært en `Analysis` som bygger på lovens regelsett [slutning]. LOMO har plikter og roller, CPRMV har det ikke. De utfyller hverandre | (v, søkt) |
| **FLINT, juridisk analyseskjema (JAS), RegelSpraak, Catala, OpenFisca** | Står i metodelisten (§2.3) | (v) [RS] |
| **CCCEV** | Ikke nevnt. Vilkår og krav for en tjeneste står i CCCEV, ikke i CPRMV | (v, søkt) |
| **PROV-O og FRBR** | `Rule` er `prov:Entity`, `RuleSet` er `prov:Bundle` og `frbr:Endeavor` | (v) [TTL] |

**Bredt søk etter tilsvarende initiativer (2026-12-02):**
- **SEMIC og Publikasjonskontoret:** ingen tilsvarende vokabular for regelforvaltning. SEMIC drøfter et prosedyrebegrep for Single Digital Gateway i CPSV-AP #139. ELI-DL beskriver prosessen som lager lover (04 §7.3) og ligner tanken om at regelsett er resultatet av en tjeneste [slutning].
- **Interoperable Europe:** GovTech4All pilot 8 («Citizen Centric Rules as Code») er rammen CPRMV utvikles i (v) [GT4A].
- **Nederland:** regels.overheid.nl (regelbeheer), Wetsanalyse med juridisk analyseskjema (JAS) og FLINT. Alle står som metoder i CPRMV.
- **Frankrike:** registeret over offentlige algoritmer vurderer CPRMV (§2.4).
- **Tyskland:** FIM (Föderales Informationsmanagement) beskriver hver offentlig tjeneste (Leistung) med sin rettslige handlingsgrunnlag (Handlungsgrundlage) og en type som sier hvem som regulerer og hvem som utfører (bund, land eller kommune). Det ligner tjenesteleddet i §7 mer enn CPRMV gjør [slutning]. Bare søketreff lest (ikke verifisert i primærkilden).
- **Norden:** Suomi.fi-tjenestekatalogen har en lenke til lovgivning per tjeneste og områder med kommunekode (04 §7.5). Ingen nordisk standard for regelforvaltning funnet.
- **Norge:** Felles datakatalog med CPSV-AP-NO. Ingen norsk standard beskriver regelsett som resultat av tjenester.

---

## 4. Mappingtabell

Koblingstypene er grunnlagsdokumentets §5.7: **nært beslektet**, **snevrere** (vårt begrep er snevrere), **bredere** (vårt begrep er bredere), **ingen match**. Radene er rettet etter juristrunden (§9). Kolonnen «Runde» viser hva som ble endret.

**Status for tabellen:** mapping vurdert, ikke del av profilen. Prosjekteieren valgte 2. desember 2026 å følge med, så radene føres ikke inn i 04. De er forslag til rader i 04 §7 hvis CPRMV tas opp igjen.

### 4.1 Kildelaget (04 §1c)

| Nr. | Vårt begrep | CPRMV 0.4.3 | Kobling | Merknad | Runde |
|---|---|---|---|---|---|
| K1 | Rettskilde i én versjon (rettskilder-rad, `erstatter`-kjeden) | `RuleSet` med versjonsbærende `id` (som BWB-eksempelet `BWBR0015703_2025-07-01_0`), `validFrom`, `validUntil`, `publishedOn`, `hasMethod`, `isOutputOf` | snevrere | Vårt begrep er snevrere på to akser: bare rettskilder, og bare versjonsnivå | holder |
| K2 | Rettskildenode (kapittel, paragraf, ledd, punkt) med eId og tekst | `Rule` med `id`, `definition` og `hasPart` (ordnet liste) | nært beslektet | `id` er definert som universell, men brukes som lokal adresse i et versjonert regelsett. Vår eId er en adresse i én lagret versjon (#495). Ved eksport settes `id` sammen av regelsettets id og eId | holder |
| K3 | Avslutning, tekst etter en punktliste (#361) | `postDefinition` | nært beslektet | `postDefinition` er en egenskap på foreldreregelen, ikke en egen regel. En kant med hjemmel i avslutningen eksporteres med `isBasedOn` til foreldreregelen og avslutningsteksten som `sourcequote`. Presisjonen i hjemmelen går tapt | presisert |
| K4 | Kildetype (Lov, Forskrift, Rundskriv …) | `hasMethod` | ingen match | Metoden sier hvor og hvordan regelsettet er publisert, ikke hva slags rettskilde det er | holder |
| K5 | Merknader og veiledning i forskriftsteksten, aldri hjemmel (#419) | `Explanation` (`explains`) | nært beslektet | Explanation er en underklasse av Rule, og CPRMV forbyr ikke `isBasedOn` til den. At merknaden aldri er hjemmel, må vi bevare selv (eksportregel: aldri `isBasedOn` til en Explanation). En merknad til flere paragrafer må deles (SHACL: nøyaktig én) | presisert |
| K7 | Sitat og tekst-tag | `sourcequote` | nært beslektet | Ingen posisjon, ingen prefiks eller suffiks (bare streng), og ingen kobling mellom et sitat og et bestemt `isBasedOn`-mål når regelen har flere hjemler | presisert |
| K9 | Kilde utenfor korpus (art, primær eller sekundær dokumentasjon) | Et eget `RuleSet` | ingen match (henvisningen); nært beslektet bare når kilden er hentet med tekst og gyldighetsdato | Et regelsett krever `validFrom` og minst én regel. For kilder vi ikke har teksten til, kan feltene ikke fylles uten å finne på data. Forarbeider er ikke regelsett før eventuelt 0.4.5. Skillet primær/sekundær finnes ikke | rettet (var «nært beslektet») |
| K10 | Dokumentrelasjonen forskrift → hjemmelsbestemmelse, ikke bygget | – (nærmest `isBasedOn` mellom regelsett, som betyr avledning) | ingen match | En forskrift er ny norm gitt med delegert kompetanse, ikke en avledning av loven. `isBasedOn` på regelsettnivå kan heller ikke peke på bestemmelsen. Motparten er `eli:based_on` (04 §7.3) | rettet (var «snevrere») |

### 4.2 Strukturlaget (docs/33 §4.1–4.7, 04 §1a)

| Nr. | Vårt begrep | CPRMV 0.4.3 | Kobling | Merknad | Runde |
|---|---|---|---|---|---|
| K6 | Hjemmel-eId per kant | `isBasedOn` fra en `Rule` (utsagnet, pakket som regel) til bestemmelsens `Rule` | snevrere | `isBasedOn` betyr avledning, ikke rettslig hjemmel. Analysen må selv ha `isBasedOn` til lovens regelsett, og [slutning fra definisjonen] ved ulik metode skal lovens regler ha en matchende regel i analysen. Direkte hjemmel eller forutsatt kilde, og hjemmelsstatusen (#472), må ligge i egne egenskaper | presisert |
| K8 | Avgrensning | – | ingen match | | holder |
| K11 | Aktør (rettssubjekt, organ) og hjemmelen for aktøren (#441) | – (`AcknowledgedOrganisation` er registeranerkjennelse; motparten er `cv:PublicOrganisation` i CPOV, 04 §7.2) | ingen match | Anerkjennelsen er en offisiell registeroppføring av en organisasjon som lager regelsett. Den er ikke den rettslige etableringen av aktøren. Folkevalgte organer er ikke utenfor CPOV (bare beskrivelsen av folkevalgte representanter er det) | rettet (var «nært beslektet») |
| K12 | Klasse og M `medlem_av` | – | ingen match | CPOV har `org:classification` (04 §7.2) | holder |
| K13 | Rolle og I `innehar` | – | ingen match | | holder |
| K14 | K kompetanse (alle familier) | – | ingen match | `isOutputOf` sier hvilken tjeneste som laget et regelsett, ikke hvem som har kompetansen | holder |
| K15 | P plikt overfor motpart | – | ingen match | | holder |
| K16 | F `sorge_for` med en tjeneste som objekt | – (motparten er `cv:hasCompetentAuthority` i CPSV-AP) | ingen match | Mot CPSV-AP(-NO) er koblingen nært beslektet (04 §7.2). `AcknowledgedService` er en offisiell registeranerkjennelse og hører ikke med | rettet (var «nært beslektet») |
| K17 | Område, A og O | – | ingen match | CPSV-AP-NO har `dct:spatial` på tjenesten, uten hjemmel | holder |
| K18 | Kunnskapsstatus | – | ingen match | Echelon og metodetype sier hvilken form regelen har, ikke hvor sikker lesningen er | holder |
| K19 | Godkjenning (`maskinelt_foreslatt` … `godkjent`, `avvist`) | – | ingen match | Et regelsett er per definisjon «agreed upon» i en offentlig tjeneste. Registeranerkjennelse er ikke faglig godkjenning | holder |
| K20 | Oppdagelseskilde per utsagn (`manuell`, `monster:<id>`, `ki:<modell>`) | – (`hasMethod` er DigRetts analysemetode som helhet) | ingen match | Oppdagelseskilden er et verktøy eller en agent per utsagn. Den eksporteres som `prov:wasGeneratedBy` og `prov:wasAssociatedWith` på regelen, ikke som egne regelsett | rettet (var «nært beslektet») |
| K21 | `gyldig_fra`/`gyldig_til` på kanten | `validFrom`/`validUntil` (bare på regelsettet) | ingen match | | holder |
| K22 | Strukturmodellens utsagn for en rettskilde, samlet | `Analysis` med `isBasedOn` til lovens regelsett | nært beslektet | | holder |
| K23 | Lagene: rettskildetekst → begreper → strukturmodell → regellag | Echelon Natural → Semantic → Ontologic → Logic | nært beslektet | [slutning] Strukturmodellen svarer best til Ontologic, regellaget til Logic. Laget står på metoden. Kjøring i DigRett er ikke Operable, som gjelder regler en organisasjon faktisk følger | presisert |

### 4.3 Regellaget (04 §1b)

| Nr. | Vårt begrep | CPRMV 0.4.3 | Kobling | Merknad | Runde |
|---|---|---|---|---|---|
| K24 | Regellaget (vilkår, regelnoder, unntak, rettsfølge) | `DecisionModel` (formaliseringsmetode, f.eks. dmn13), `hasAnalysis` | nært beslektet | | holder |
| K25 | Satser, beløp og frister (ingen egen node) | `Parameter` | ingen match | Mangler hos oss | holder |
| K26 | Fasiten (data/fasit/strukturmodell) | `TestSet`, `TestCase` | ingen match | CPRMV-testsett tester kjørbare regler. Fasiten tester en analyse av lovtekst | holder |
| K27 | Vedtak i en sak og K vedtak | `Decision`, `Case` | ingen match | Vi lagrer ikke konkrete vedtak. K vedtak er kompetansen | holder |

**Tverrgående funn (fra juristrunden):** CPRMV blander ikke register og rett, men det er lett for oss å gjøre det. Registerbegrepene (anerkjent organisasjon og tjeneste) skal holdes helt atskilt fra de rettslige begrepene våre (aktør, hjemmel for aktøren, ansvar for en tjeneste).

---

## 5. Hva CPRMV gir som vi mangler

| CPRMV har | Hva det gir oss |
|---|---|
| **Registrering av regelsett:** `RuleSet` med versjonsbærende id, gyldighet, publiseringsdato, metode og tjenesten det kom fra | En standard konvolutt for en rettskilde i én versjon, og for våre egne analyser, med metadata om hvordan de er laget |
| **Kjeden `isBasedOn`** mellom regelsett og mellom regler | En måte å si at en analyse, en beslutningsmodell eller et utsagn bygger på en bestemt bestemmelse, på tvers av formater |
| **Echelon** | Et felles språk for lagene våre: tekst, begreper, strukturmodell, regellag. Viser hvor DigRett står (Natural til Ontologic) og hva som ligger utenfor (Operable) |
| **Metoder** med verdiliste | En plass for å si hvilket verktøy og hvilken metode som laget et regelsett. Vi må lage egne metoder for Lovdata, norsk ELI og DigRetts analyse. De blir ikke «anerkjent» i CPRMVs liste |
| **Registermønsteret** (`AcknowledgedOrganisation`, `AcknowledgedService`) | Et mønster for et offisielt register over organisasjoner og tjenester som lager regler. Vi kan ikke bruke det som data, fordi vi ikke er et register (§7.6). Det er nyttig som beskrivelse av noe Norge mangler |
| `Parameter`, `Explanation`, `TestSet`, `DecisionModel` | Begreper for satser, forklaringer, testsett og formaliseringer, som vi ikke har i strukturlaget |

## 6. Hva vi har som CPRMV mangler

| Vi har | Kommentar |
|---|---|
| **Kompetanse** som kant mellom aktører, med motpart, familie, polaritet og delegeringsadgang | Ingenting i CPRMV. Heller ikke i CPOV eller CPSV-AP (04 §7.6) |
| **Plikter** (P) og **oppgaver** (F) med modalitet | Ingenting i CPRMV |
| **Klasser, roller og områder** med hjemmel | Ingenting i CPRMV |
| **Kunnskapsstatus** (åtte verdier) og skillet mellom tekstfunn og slutning | Ingenting. Echelon er form, ikke sikkerhet |
| **Godkjenning per utsagn** (forslag, faglig vurdert, godkjent, avvist) | Ingenting. CPRMV antar at et regelsett er avtalt |
| **Hjemmel per kobling** med avgrensning, og skillet mellom direkte hjemmel og forutsatt kilde | `isBasedOn` sier avledning, ikke hjemmel. Hjemmel per kobling kan bare bæres hvis hvert utsagn pakkes som en regel (§7.3) |
| **Gyldighet per kant** | Bare per regelsett |

---

## 7. Forslag: tjenesteleddet i barnehageloven

Rettet etter juristrunden (§9). Forslaget er til demoen som planlegges separat. Det er ikke bygget. [ENDRET, prosjekteierens avgjørelse 2026-12-02] Demoen bruker CPRMV **bare som illustrasjon** av kjeden fra barnehageloven via kommunen til tjenesten. CPRMV er ikke en standard i profilen (§8).

**Organet bak DigRetts analyser.** Prosjekteieren avgjorde 2. desember 2026 at `cprmv:isOutputOf` for DigRetts analyser er en analysetjeneste med **Digdir** som kompetent organ, merket som **utprøving**: analysene er ikke offisielle tolkninger. Merkingen står både i `cprmv:comment` på analysen og i tjenestebeskrivelsen (§7.3).

### 7.1 Prinsippet

Tre lag holdes atskilt:
1. **Rettskilden** er et CPRMV-regelsett, og hver bestemmelse er en regel.
2. **Tjenesten** beskrives med CPSV-AP-NO: hvem som er ansvarlig (`cv:hasCompetentAuthority`), hvor (`dct:spatial`) og hvilket regelverk (`cv:hasLegalResource`, `cpsv:follows`).
3. **Hjemmelen for hver kobling** ligger i DigRetts analyse, et CPRMV-regelsett der hvert utsagn er en regel som bygger på bestemmelsen.

CPSV-AP-NO-triplene alene har ikke hjemmel. Den som bare leser tjenestebeskrivelsen, ser lenken til hele loven, ikke bestemmelsen. Hjemmelen finnes bare i analysen.

### 7.2 Klasser og egenskaper

| Ledd | Klasse | Egenskaper | Eksempel (barnehageloven) |
|---|---|---|---|
| Rettskilde | `cprmv:RuleSet` | `cprmv:id` = Lovdata-ELI + versjonsdato; `cprmv:validFrom` = 2026-08-01; `cprmv:hasMethod` = egen Lovdata-metode (bare `AnalysisMethod`, `refinesTowards` Natural); `prov:wasDerivedFrom` = Lovdatas konsoliderte tekst, med `cprmv:comment` om at konsolideringen er Lovdatas og ikke autentisk lovtekst; `cprmv:isOutputOf` = en `cpsv:PublicService` «lovgivning» med Stortinget (orgnr 971524960) som kompetent organ, merket som vår beskrivelse; `cprmv:hasPart` = paragrafene | LOV-2005-06-17-64, konsolidert 2026-08-01 |
| Bestemmelse | `cprmv:Rule` | `cprmv:id` = regelsettets id + eId; `cprmv:definition` = teksten; `cprmv:hasPart` = ledd og punkter | § 10 annet ledd |
| Organisasjon | `cv:PublicOrganisation` | `dct:identifier` = orgnr; `dct:type` = `adms:LocalAuthority`; `rov:orgType` = KOMM (som i FDKs organisasjonskatalog); `org:classification` = organisasjonstypen fra kodelisten (docs/17), som `skos:Concept` i DigRetts kodeliste (CPOV, merket som utvidelse av CPSV-AP-NO) | Oslo kommune, organisasjonstype `kommune` |
| Master-tjeneste (samlenivå) | `skos:Concept` i DigRetts eget vokabular (merket som DigRetts), ikke `cpsv:PublicService` | `regelide:gjelderOrganisasjonstype` = koden i kodelisten; regelverksreferansene (§ 10 annet ledd) som regler i analysen (§7.3). Den har ingen eier og kan derfor ikke være en CPSV-AP-NO-tjeneste, som krever minst ett kompetent organ | «Plass i barnehage», gjelder `kommune` |
| Tjeneste (instans) | `cpsv:PublicService` | `cv:hasCompetentAuthority` = kommunen; `dct:spatial` = kommunens territorium (GeoNames); `cv:hasLegalResource` = Lovdata-ELI for loven; `cpsv:follows` = en `cpsv:Rule` med `cpsv:implements` loven; `cv:isClassifiedBy` = master-tjenesten; `cv:thematicArea` fra LOS | «Plass i barnehage – Oslo kommune» |
| Hjemmel per kobling | `cprmv:Rule` i en `cprmv:Analysis` | se §7.3 | F `sorge_for` fra klassen kommune, § 10 annet ledd |
| Klageinstans | `cv:Participation` | `cv:role` = egen rolle «klageinstans» (finnes ikke blant de fem rolletypene i CPSV-AP-NO); `cv:hasParticipant` = det statsforvalterembetet som har kommunen i sitt område | Spesialpedagogisk hjelp (§ 12, §§ 35–38) |

### 7.3 Hvordan hjemmel per kobling bevares

Hver kobling eksporteres i tillegg som en `cprmv:Rule` i DigRetts `cprmv:Analysis` («DigRett strukturmodell, barnehageloven»):

| Hva | Egenskap | Verdi |
|---|---|---|
| Analysen | `cprmv:id`, `cprmv:validFrom` | Analysens id og dato (ikke lovens) |
| | `cprmv:isOutputOf` | En analysetjeneste (`cpsv:PublicService`) med Digdir som kompetent organ, merket som utprøving (prosjekteierens avgjørelse 2026-12-02). Ingen annen myndighet settes inn |
| | `cprmv:isBasedOn` | Lovens regelsett |
| | `cprmv:hasMethod` | DigRetts analysemetode (`AnalysisMethod`, `refinesFrom` Natural, `refinesTowards` Ontologic) |
| | `cprmv:comment` | At analysen er utprøving, og at innholdet er DigRetts lesning og ikke en offisiell eller vedtatt tolkning |
| Hver regel | `cprmv:definition` | Utsagnet som sitert (reifisert) RDF, ikke som påstått tripel. Ellers står for eksempel `cv:hasCompetentAuthority` som faktum uten regelens status |
| | `cprmv:isBasedOn` | Regelen for bestemmelsen (leddet), for eksempel § 10 annet ledd |
| | `cprmv:sourcequote` | Sitatet (punktumet) |
| | `regelide:hjemmelsfunksjon` | Direkte hjemmel eller forutsatt kilde (for eksempel § 16 via «jf. § 16») |
| | `regelide:kunnskapsstatus`, `regelide:godkjenning`, `regelide:avgrensning`, `regelide:hjemmelsstatus` | Fra docs/33 §4.3 og §4.6 og #472 |
| | `prov:wasGeneratedBy`, `prov:wasAssociatedWith` | Oppdagelseskilden (mønster, KI-modell, menneske) |

**Kravet om matchende regler.** [slutning] Når analysen og loven har ulik metode, skal hver regel i loven ha en matchende regel i analysen. En analyse som bare dekker noen paragrafer, løses med et eget utvalgsregelsett eller dokumenteres som avvik.

**Forslag og godkjente utsagn.** Ingen utsagn eksporteres uten forbehold. Godkjente utsagn ligger i analysen med kunnskapsstatus og godkjenning (= faglig godkjent i DigRett). Foreslåtte utsagn ligger i en egen analyse som er merket som forslag. Demoen skal si hvor mange som er godkjent. Piloten (07 §9) skrev bare forslag til basen; antallet godkjente er ikke kontrollert mot databasen.

### 7.4 En tjeneste som gjelder alle kommuner

[ENDRET, prosjekteierens valg 2026-12-02, etter juristrunden] Prosjekteieren valgte 2. desember 2026 at demoen skal uttrykke «gjelder alle kommuner» med **kodelisten over organisasjonstyper og master-tjenesten i docs/17, alternativ C** (eierløs master-rad med `GjelderOrganisasjonstype`, og instanser per virksomhet med `MasterTjenesteId`), ikke med klassen kommune i strukturmodellen. Forslaget som juristen vurderte (T4), brukte klassen. Avsnittet under er skrevet om etter valget. Kjernen fra juristrunden står: én tjeneste per kommune, ikke felles ansvar. Den nye formen har **ikke** vært gjennom en juristrunde.

Plikten i § 10 annet ledd første punktum er distributiv: hver kommune skal tilby plass til barn som er bosatt i kommunen. Ansvaret er ikke felles.

- **Master-tjenesten** «Plass i barnehage» lagres én gang, uten eier, med `GjelderOrganisasjonstype` = `kommune` fra kodelisten (docs/17 §5.3 og §11). Den bærer det som er felles og står i loven: regelverksreferansene, med § 10 annet ledd som hjemmel for ansvaret. Avgrensningen er «barn med rett til plass etter § 16 første og annet ledd (etter søknad, fra august eller fødselsmåneden)». § 16 er forutsatt kilde for avgrensningen, ikke hjemmel for ansvaret. § 17 (samordnet opptak) er tilknyttet regelverk. I analysen (§7.3) er dette en regel med `isBasedOn` til § 10 annet ledd, kunnskapsstatus normalisering.
- **Instansene** er én `cpsv:PublicService` per virksomhet med organisasjonstypen `kommune`, med `cv:hasCompetentAuthority` = kommunen og `cv:isClassifiedBy` = master-tjenesten. Tallet hentes fra registeret på eksporttidspunktet (357 kommuner i områderegisteret), det skrives ikke fast. Instanser som ikke finnes som rader, avledes ved eksport og lagres ikke (docs/33 §4.6, avledede svar). Kunnskapsstatus er avledet og aldri sterkere enn svakeste premiss.
- **Hjemmelskjeden for hver instans** har to premisser: (1) master-tjenestens hjemmel (§ 10 annet ledd, «Kommunen …») og (2) at virksomheten har organisasjonstypen `kommune`. Det andre premisset er en registeropplysning (Brregs organisasjonsform, satt ved seeding), ikke lovtekst. Loven definerer, registeret beskriver (CLAUDE.md §0). Derfor bør koden `kommune` i kodelisten ha én dokumentert kobling til klassen kommune i strukturmodellen, med klassens hjemmel (kommuneloven § 2-1, standardregelen i docs/33 §5.10). Da går kjeden fra lovteksten til den enkelte kommunen uten et udokumentert ledd. [forslag, ikke besluttet]
- **De avledede instansene ligger i en egen avledet analyse** som bygger på analysen med master-tjenestens hjemmel og på regelsettet med registeropplysningene. Hver regel har `isBasedOn` til de to premissene.
- **Ikke én tjeneste med alle kommunene som kompetente organer.** Den leses som felles ansvar og mister koblingen mellom kommune og område.
- **Organisasjonstypen i koden i dag:** verdien `kommune` står i `Virksomhet.Forvaltningsniva` (docs/20 §2.1, satt fra Brregs `orgForm` ved seeding). Kodelisten og master-tjenesten fra docs/17 er besluttet, men ikke bygget (søkt i `src/` 2026-12-02).
- **De må ikke se ut som kommunenes egne beskrivelser:** DigRetts navnerom, DigRett som utgiver, og merket «avledet fra lovtekst, ikke kommunens tjenestebeskrivelse».
- **`dct:spatial` er en tilnærming.** Kriteriet er bosted, ikke opphold, og et barn kan få plass i en annen kommune (§ 17). Avgrensningen «bosatt i kommunen» står i regelen.
- **Påkrevde felt som ikke kan utledes** (for eksempel kontaktpunkt i CPSV-AP-NO) hentes fra en oppgitt kilde eller rapporteres som mangel. De diktes ikke opp.
- **Longyearbyen** er ikke en kommune. Loven gjelder på Svalbard etter forskrift (§ 52). Det vises som et hull, ikke som at ingen har ansvaret.

### 7.5 To ansvarlige og en klageinstans: spesialpedagogisk hjelp

- **Kommunen** for barn bosatt i kommunen, unntatt barn som omfattes av § 31 femte ledd (§ 31 fjerde ledd).
- **Fylkeskommunen** for barn i barnevernsinstitusjon og barn som er pasient i helseinstitusjon eid av regionalt helseforetak eller i privat helseinstitusjon med avtale med regionalt helseforetak (§ 31 femte ledd).
- To tjenestefamilier, hver med egen hjemmel og avgrensning i analysen. Med docs/17 blir det to master-tjenester, én med organisasjonstypen `kommune` og én med `fylkeskommune`. Forskriften gitt med hjemmel i § 31 sjette ledd er forutsatt kilde for hva «bosatt» betyr og for fylkeskommunens ansvar. Vedtaket treffes av kommunen eller fylkeskommunen (§ 35 første ledd). Ikke én tjeneste med begge som kompetent organ: CPSV-AP-NO kan ikke uttrykke avgrensningen på `cv:hasCompetentAuthority`.
- **Skyss** (§ 36 tredje ledd) ligger alltid hos kommunen og beskrives eventuelt som egen tjeneste.
- **Klageinstansen:** statsforvalteren er klageinstans for vedtak etter §§ 35–38 fattet av kommunen eller fylkeskommunen (§ 12). Det er K klage, ikke `cv:hasCompetentAuthority`. Den eksporteres som `cv:Participation` med en egen rolle «klageinstans» (vår utvidelse; rolletypene er tjenestetilbyder, tjenesteprodusent, tjenestemottaker, dataleverandør og datakonsument). Aktøren er det embetet som har kommunen i sitt område, avledet med status etter svakeste premiss (docs/33 §4.2).
- Klageinstansen hører **ikke** til «plass i barnehage»: opptak er ikke nevnt i § 12, og forvaltningsloven kapittel IV–VI gjelder ikke for opptak (§ 17 annet ledd).

### 7.6 Det demoen ikke skal gjøre

- **Ikke eksportere `cprmv:ServiceCatalog` eller `cprmv:AcknowledgedService` som data.** En anerkjent tjeneste betyr offisiell anerkjennelse i et register, uansett hva en etikett sier. DigRett er ikke et register. Mønsteret kan vises som figur eller dokumentasjon. Nærmeste norske motpart er Felles datakatalog, der virksomhetene selv publiserer tjenestebeskrivelser. Det er ikke kjent at noe norsk register gir offisiell anerkjennelse i CPRMVs forstand.
- **Ikke merke noe som Operable.** Demoen kjører ikke regler som en organisasjon faktisk følger.
- **Ikke bruke `isBasedOn` som hjemmel for forskrifter** (K10). Bruk `eli:based_on`.

---

## 8. Beslutning: følge med

[ENDRET, prosjekteierens avgjørelse 2026-12-02] Prosjekteieren bestemte først at CPRMV skulle inn som standard. Etter funnene i dette notatet ble avgjørelsen endret samme dag til **følge med**, som for RUML (09) og HTML4EU (10). CPRMV står i sjekklisten (08), og mappingnotatet (04) har ingen koblingsrader for CPRMV.

**Hvorfor ikke ta det inn i profilen nå:**
1. Versjon 0.4.3 er et første offentlige arbeidsutkast. Det er ikke godkjent («not a recommendation approved by TO»), og en av forfatterne har kalt det uoffisielt (§2.1).
2. Lisensen er selvmotsigende: CC0 i spesifikasjonen, CC BY 4.0 i vokabularfila og EUPL-1.2 for koden (§2.5).
3. CPSV-AP-NO har fjernet `cv:Output`. Et CPRMV-regelsett er definert som en `cv:Output`, så det faller utenfor den norske profilen (§3).
4. 0.4.4 (varslet til 21. desember 2026) gjør Echelon og RuleMethod om fra klasser til typer. Versjonsnummeret står i namespace-adressen, så hver versjon gir nye IRI-er.
5. CPRMV har ingen av de rettslige begrepene i strukturlaget (§6), og registerbegrepene kan ikke brukes av oss som data (§7.6).

**Hvorfor ikke se bort fra det:** CPRMV er det eneste forslaget vi har funnet som beskriver regelsett som resultatet av offentlige tjenester, med en kjede fra lovtekst til kjørbare regler. Det bygger på CPSV-AP, er tatt opp i SEMIC-arbeidet (CPSV-AP #139) og utvikles i et EU-finansiert pilotprosjekt. Det er nyttig som illustrasjon av tjenesteleddet i demoen (§7).

**Utløsere for å ta det opp igjen** (kan kontrolleres, står i 08):
1. CPRMV kommer i versjon 1.0, eller får status som anbefaling eller godkjent standard hos MinBZK.
2. CPRMV får anerkjent status hos Forum Standaardisatie (listen over åpne standarder i Nederland).
3. Lisensen avklares, slik at spesifikasjon og vokabularfil har samme lisens.
4. SEMIC tar CPRMV, eller begrepene for regelsett, inn i CPSV-AP eller en annen SEMIC-utgivelse.
5. CPSV-AP-NO får tilbake `cv:Output`, eller Digdir tar inn begreper for regelsett.
6. Prosjekteieren bestemmer å bygge eksport av analysene til CPRMV (eksportsaken #476).

**Hva følge med koster:** én rad i 08. Ingen kode. **Hva å ta det inn ville kostet:** koblingsradene i §4 inn i 04, en ny juristrunde mot den versjonen som da gjelder, egne metoder for Lovdata, norsk ELI og DigRetts analyse, og egne egenskaper for kunnskapsstatus, godkjenning og hjemmelsfunksjon (§7.3).

---

## 9. Juristrunden

Én runde, etter instruksen i `.claude/agents/jurist-utfordrer.md`, kjørt som egen agent 2026-12-02. Juristen fikk kortene uten begrunnelsene og leste ikke dette notatet. Kort, utfordringer og svar ligger i [juristrunde-cprmv.json](juristrunde-cprmv.json).

- **Runde 1:** 38 kort (27 koblinger, 9 forslag til tjenesteleddet, 2 påstander). 19 holder og 19 innvendinger (9 middels, 10 lav). Ingen høy, ingen kontroller, ingen prinsipielle.
- **Svar:** modellereren aksepterte 17 og svarte delvis på 2 (K16 og T8). Tabellene og forslaget over er rettet etter det aksepterte.

Det runden endret:
- **Register er ikke rett (K11, K16, T8):** anerkjent organisasjon og anerkjent tjeneste er registerbegreper. Koblingene er «ingen match», og registermønsteret eksporteres ikke som data.
- **Folkevalgte organer (K11, T1):** CPOV holder bare beskrivelsen av folkevalgte representanter utenfor, ikke organene. Stortinget er kompetent organ for lovgivningstjenesten. Samme feil i 04 §7.2 og på nettsiden er rettet.
- **Status (T3, T4, T9):** ingen utsagn eksporteres uten forbehold, de avledede tjenestene merkes som DigRetts, og hvem som står bak analysen må avklares. Avklart av prosjekteieren 2. desember 2026: Digdir, merket som utprøving (§7).
- **Hjemmel (K6, K7, K10, T2, T3):** hjemmelen finnes bare i analysen. Direkte hjemmel og forutsatt kilde skilles i egne egenskaper. «Gitt i medhold av» er ikke avledning.
- **Valideringsfeil (T1, T3, T5, K9):** publiseringsmetoder må gå mot Operable, analysen trenger `isOutputOf` og `validFrom`, `dct:type` er `adms:LocalAuthority`, og kilder vi ikke har teksten til, blir ikke regelsett.
- **Lovtolkingen (T2, T4, T6, T7):** § 16 er forutsatt kilde, kommunefamilien i § 31 trenger negativ avgrensning, klageinstansen hører ikke til opptak, og Longyearbyen er et hull.

**Endret etter runden (ikke vurdert av juristen):** prosjekteieren endret beslutningen fra «standard» til «følge med» (§8), og bestemte at Digdir er organet bak DigRetts analyser, merket som utprøving. B2 (informativ mapping bundet til 0.4.3) gjaldt den første beslutningen. Prosjekteieren valgte også 2. desember 2026 kodelisten over organisasjonstyper og master-tjenesten i docs/17 (alternativ C) for «gjelder alle kommuner», i stedet for klassen kommune som T4 og T5 brukte. §7.2 og §7.4 er skrevet om. Den nye formen bør gjennom en kort juristrunde før demoen publiseres, særlig premisset om at organisasjonstypen i registeret svarer til kommunen i lovens forstand.

**Uenighet som står igjen** (bare én runde, juristen har ikke replisert):

1. **Hvilke tjenester registerbegrepene gjelder (K16 og T8, liten).** Juristen mener at `AcknowledgedService` bare gjelder tjenester som lager regelsett (lovgivning, forskriftsarbeid), ikke plass i barnehage. Modellereren mener at CPRMV selv sier at alle tjenester lager regelsett (definisjonen av `ServiceRegister`: «There is none that does not»), og at enkeltavgjørelser er regler (`Decision`). Utfallet er det samme: koblingen er «ingen match», og mønsteret eksporteres ikke.

Det runden ikke kontrollerte: databasen (om F-kanten i § 10 annet ledd finnes, og antallet godkjente kanter i pilotkildene), om Lovdatas ELI (beta) har versjons- og paragrafform, og om antallet kommuner er endret.

---

## 10. Det som ikke er sjekket

- PDF-utgaven av spesifikasjonen og klassediagrammene (bilder).
- Metodefilene (`methods/*/method.ttl`) for hver metode. Bare listen og beskrivelsene i spesifikasjonen er lest.
- At eksemplene validerer mot SHACL. Ingen SHACL-validator er kjørt.
- Hva «TO» i statusteksten står for.
- Om GovTech4All-partnerne (GRNET, DINUM, LANTIK) bruker CPRMV. Bare referansen i spesifikasjonen og pilotsiden er lest.
- Om registeret over offentlige algoritmer i Frankrike har tatt CPRMV i bruk.
- FIM i primærkilden (bare søketreff).
- Forum Standaardisatie side for side.
- Databasen: om kantene i §7 finnes, og hvilken status de har.
- Om Lovdatas ELI har versjons- og paragrafform som kan brukes i `cprmv:id`.

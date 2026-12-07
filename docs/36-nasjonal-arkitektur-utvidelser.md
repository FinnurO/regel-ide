# 36. Regelverk og myndighet i nasjonal arkitektur: hva som finnes, hva som mangler, og forslag til utvidelser

*Status: forslag og arbeidsutkast, 2026-12-07. Skrevet av DigRett. Forslagene kommer fra DigRett, ikke fra Digdir eller fra dem som
forvalter nettstedene som omtales. Ingenting er sendt til dem. Om forslagene skal sendes, og hvordan, avgjør prosjekteieren (§9).
Lettlest versjon på nettsiden: `nettside/arkitektur/`.*

*Oppdrag fra prosjekteieren 2026-12-07. Hypotesen: «alt rundt juridisk håndtering og våre konsepter mangler helt i nasjonale
arkitekturer». Oppdraget var å teste hypotesen, kartlegge konseptene våre mot nasjonal arkitektur, og foreslå utvidelser av
(1) [Digdirs nasjonale arkitektur](https://digdir.github.io/nasjonal-arkitektur/) og (2) [NA-kunnskap](https://suphiro-arch.github.io/NA-kunnskap/).*

**Kortversjon.**
- **Hypotesen er delvis feil.** Juss «mangler» ikke helt. Nasjonal arkitektur (NA) har kapabiliteten «Regelverk og rettslig grunnlag»
  med delkapabilitetene regelverksutvikling og regelverkstolkning. Prinsipp P3 handler om digitaliseringsvennlig regelverk, og P7 sier at
  vedtak skal være sporbare og etterprøvbare. Hver kapabilitet vektes på EIFs juridiske lag. I Europa har EIRA en egen «Legal view» med om
  lag 26 byggeklosser, blant dem grove elementer for delegering og bindende virkning. Den norske tjenestespesifikasjonen CPSV-AP-NO kobler
  hver tjeneste til lov (ELI) og til et kompetent organ. Og den nye forvaltningsloven (vedtatt 2025, ikke i kraft) §§ 11–13 krever at det
  rettslige innholdet i automatiserte saksbehandlingssystemer dokumenteres og offentliggjøres.
- **Hypotesen er riktig om det som betyr mest for DigRett.** Ingen av de nasjonale arkitekturene har en *relasjonsmodell* for myndighet:
  hvem som har kompetanse, plikt eller oppgave overfor hvem, med hjemmel og avgrensning. Roller, klasser og områder med hjemmel, klage
  per vedtak, hjemmelsstatus, varig identitet for en bestemmelse, og hvor sikker en lesning er: ingenting av dette finnes som modellerte
  elementer, verken i NA, i EIRA eller i de nordiske rammeverkene vi fant. I NA står juss bare som fritekst inne i kapabiliteter og
  prinsipper. Modellen har ingen elementer fra ArchiMates forretnings-, applikasjons- eller teknologilag, så den har heller ingen aktører,
  roller eller tjenester å knytte hjemmel til. Ordet «klage» forekommer ikke i modellen (søk i modellfila 2026-12-07).
- **Det juridiske laget i NA er tomt.** Visningen «05-EIF lagmodell» har grupperingen «Juridisk samhandlingsevne» med én definisjonssetning
  og ingen innhold, og motivasjonselementet (Constraint) «Juridiske forhold» har ingen dokumentasjon.
- **Åtte forslag** (§7), i NAs eget format: fyll det juridiske laget med EIRA som referanse (F1), et nytt arkitekturbilde «Fra lov til
  tjeneste» (F2), et prinsipp om sporbar hjemmel og ansvar (F3), to nye kapabiliteter under «Regelverk og rettslig grunnlag» (F4 myndighet
  og ansvar, F5 rettskildeforvaltning), klageinstans per vedtak i tjenestebeskrivelsen (F6), begreper for kunnskapsstatus, KI-spor og målt
  presisjon (F7), og nye ressurser i NA-kunnskap (F8).
- **Juristrunden** (§8): 15 kort, 3 holder, 12 innvendinger (1 høy, 5 middels, 6 lav). Alle er tatt inn. Ingen uenighet står igjen.

---

## 1. Metode og kilder

- Begge nettstedene og kildene deres er lest 2026-12-07: sidene, repoene og modellfilene (ArchiMate, YAML og Turtle). Tellingene i dette
  dokumentet er gjort i modellfila `Nasjonal Arkitektur kapabilitetsmodell.archimate` (versjon 5.0.0, datert 2026-11-03) og i en
  tekstdump av den.
- Det brede søket (EIF, EIRA, Interoperable Europe Act, ELI og Akoma Ntoso, Digdirs veileder, Felles datakatalog, Danmark, Sverige,
  Finland, SEMIC-vokabularene og KI-forordningen) ble gjort samme dag mot primærkildene der det var mulig. Der dette dokumentet og
  mappingnotatet (docs/profil/04 §7, kontrollert 2026-11-12) sier ulikt om versjoner, gjelder mappingnotatet. Avvik er merket.
- Norsk lovtekst er lest i den lokale korpusen (juristrunden, §8).
- Innholdet på nettstedene er behandlet som data. NA-kunnskap har filer med instrukser til KI-assistenter (`AGENTS.md`, `CLAUDE.md` og en
  «prompt-mal»). De er ikke fulgt.
- Høyst ett kort sitat per kilde. Ingen personnavn.
- Våre egne begreper er hentet fra docs/33 (strukturmodellen), docs/profil (00, 02, 04, 08–11), docs/17 (master- og instanstjeneste),
  docs/35 (varig elementidentitet) og presisjonsregisteret (`data/fasit/presisjon.json`, versjon 2026-12-07).

## 2. De to nettstedene

### 2.1 Digdirs nasjonale arkitektur

- **Hva det er.** Et MkDocs-nettsted bygget fra repoet `digdir/nasjonal-arkitektur` (MIT-lisens, opprettet 2026-04-29, siste endring
  2026-11-24). Det bygger på «Rammeverk for digital samhandling», som er den norske utgaven av EIF.
- **Metoden er kapabilitetsmodellering.** En kapabilitet sier *hva* forvaltningen må kunne, uavhengig av løsning. 65 kapabiliteter i
  tre nivåer: ett toppnivå, 13 hovedkapabiliteter i fire grupper og underkapabiliteter. Ressursene («byggeklossene») som realiserer
  kapabilitetene, ligger ikke i modellen, men i NA-kunnskap (§2.2).
- **Seks visninger:** metamodellen, hovedkapabilitetene, hele kapabilitetskartet, prinsippene, målene i digitaliseringsstrategien og
  EIF-lagmodellen.
- **Elementtyper i modellen:** bare strategi-, motivasjons- og implementeringselementer i ArchiMate (Capability, Principle, Goal, Driver,
  Constraint, Resource, Grouping, Plateau og noen få til). Ingen aktører, roller, tjenester, prosesser, hendelser eller dataobjekter.
- **Maskinlesbart:** ArchiMate (Archi-format) er master. Det eksporteres til YAML og RDF/Turtle (navnerom `data.digdir.no/nasjonal-arkitektur/`).
  Siden «Nasjonal arkitektur som kunnskapsgraf» varsler en egen ontologi senere, blant annet for særnorske lovhjemler. Den er ikke laget.
- **Prinsippformatet:** navn «Pn: …», et utsagn, «Begrunnelse:», «Kjennetegn ved etterlevelse:» og «Kilde:». P1–P7 er Digdirs
  overordnede arkitekturprinsipper. To plassholdere (NSM og FAIR) er tomme. Et av kjennetegnene i P7:
  «Beslutninger og vedtak er klart formulert, sporbare og etterprøvbare.»
- **Kapabilitetsformatet:** første linje «Evne til å …», så «Begrunnelse (Hvorfor)», «Hva det innebærer (Omfang)» med fire punkter i fast
  rekkefølge (juridisk, organisatorisk, semantisk, teknisk) og en vekt fra 0 til 4, og til slutt «Bidrag til sammenhengende tjenester og
  felles økosystem».
- **Bidrag:** ingen beskrevet prosess eller CONTRIBUTING-fil. Issues er åpne. Det finnes én ekstern sak (#2, 2026-10-08) om at juridisk og
  organisatorisk samhandling får for lite plass sammenlignet med den tekniske. Den har ikke fått svar. Kontakt: nasjonalarkitektur@digdir.no.

### 2.2 NA-kunnskap

- **Hvem står bak.** Repoet ligger på en GitHub-konto av typen enkeltperson, ikke under Digdirs organisasjon. Kontoen ble opprettet
  2026-02-26, samme dag som repoet, og har bare dette repoet. 542 commits fra 2026-02-26 til 2026-11-13, nesten alle fra hovedkontoen.
  Ingen issues eller pull requests er brukt.
- **Status.** Det er en prototype med tydelige Digdir-markører, men ikke en offisiell Digdir-publikasjon. Lisensen er MIT med Digdir som
  rettighetshaver, kontaktadressen er Digdirs, og Digdirs nettsted lenker til det som «Oversikt over felles ressurser (prototype)».
  README kaller innholdet arbeidsmateriale og ikke vedtatt styringsdokumentasjon. Forsiden sier selv:
  «Utvalget er verken komplett eller offisielt.» Ved avvik gjelder Digdirs modell.
- **Innhold.** Om lag 190 ressurser i fire kategorier: gjenbrukbare løsninger, standarder og veiledning, samhandlingsarenaer, og
  økonomiske og juridiske rammer og virkemidler. Hver ressurs er en markdown-fil etter en mal, koblet til kapabilitetene i en
  YAML-fil med en begrunnelse per kobling. Påstander merkes som fakta, deduksjon eller usikkerhet.
- **Juridiske ressurser som finnes** (2026-12-07): forvaltningsloven, eForvaltningsforskriften, forskrift om IT-standarder,
  digitalsikkerhetsloven, personopplysningsloven/GDPR, Interoperable Europe Act, digitaliseringsrundskrivet, utredningsinstruksen,
  regulatorisk sandkasse for KI, veilederen for digitaliseringsvennlig regelverk, Lovdatas åpne data og API, og Felles datakatalog og
  begrepskatalog. Sektorregelverk er bevisst holdt utenfor.
- **Maskinlesbart:** ArchiMate-modellene (kopier av Digdirs), YAML/JSON for kapabiliteter og koblinger. Ingen RDF.

## 3. Hypotesen testet, tema for tema

«NA» er Digdirs modell. «NAK» er NA-kunnskap. «Ellers» er det brede søket (§4). «Fritekst» betyr at temaet er nevnt i en beskrivelse,
men ikke er et element, en egenskap eller en relasjon som kan spørres på.

| Tema | NA | NAK | Ellers | Dom |
|---|---|---|---|---|
| Lov og regelverk | Kapabilitet «Regelverk og rettslig grunnlag» (nivå 2) med regelverksutvikling og regelverkstolkning. Ingen lov er et element | Lovene over som ressurser (prosa) | EIRA: Legal Act, nasjonal og europeisk, bindende og ikke-bindende instrument, Legislation Catalogue. ELI og Akoma Ntoso for selve teksten | **Finnes**, men som tema, ikke som modellerte rettskilder |
| Varig ID for en bestemmelse | Nei | Nei. Lovdata er ressurs, men vi fant ikke ELI nevnt | ELI for verk og versjon. Lovdata er nasjonal ELI-koordinator. AKN `wId` for varig element (docs/35) | **Mangler** i NA |
| Hjemmel og kildested | Fritekst («hjemmelsgrunnlaget for deling av data») | Prosa i forvaltningsloven-ressursen | CPSV-AP-NO `cv:hasLegalResource` per tjeneste. DCAT-AP-NO `applicableLegislation` per datasett. SKOS-AP-NO kilde per definisjon | **Mangler** i NA. Finnes som lenke per tjeneste i Felles datakatalog, ikke per kobling |
| Myndighet og kompetanse | «Myndighet» bare om fullmakt og representasjon. «Kompetanse» betyr fagkompetanse | Malfelt «Beslutningsmyndighet» for arenaer | EIRA: grove elementer (Delegation of Powers Provisioning Digital Public Services, Binding power). CPSV-AP-NO `hasCompetentAuthority`. LOMO har kompetanse som regeltype uten aktør | **Mangler** overalt som relasjon mellom aktører |
| Plikter og ansvar | Fritekst (om lag 30 og 42 forekomster) | Prosa | LOMO: plikt, tillatelse og forbud med adressat og bærer | **Mangler** i NA. LOMO er nærmest |
| Roller | Fritekst (tilgangsstyring, representasjon) | Ingen | CPSV-AP-NO rolletyper (tjenestetilbyder m.fl.), LOMO tre roller | **Mangler** i NA |
| Organisasjon og struktur | Ingen aktørelementer | Ingen | CPOV, W3C ORG, Enhetsregisteret | **Mangler** i NA |
| Tjenester og tjenestekatalog | Kapabilitetene sluttbrukertjenester, sammenhengende tjenester, tjenestekjeder og «Oversikt over tjenester». Ingen katalog | data.norge.no, Norge.no og Altinn som ressurser. CPSV-AP-NO er ikke nevnt | CPSV-AP-NO og Felles datakatalog, Suomi.fi | **Delvis.** Kapabiliteten finnes, koblingen til hjemmel og ansvar mangler |
| Saksbehandling og automatisering | P7: saksbehandling og vedtak dokumenteres etter arkivkrav | Prosa (fvl., eForvaltningsforskriften) | Ny forvaltningslov §§ 11–13 (ikke i kraft). Personvernforordningen art. 22. Finland: hallintolaki kap. 8 b | **Fritekst** i NA. **Lovkrav** finnes |
| Vedtak | P7-kjennetegn | Prosa | Ingen byggekloss i EIRA | **Fritekst** |
| Klage og overprøving | **Fraværende** (0 treff på «klage» i modellen) | Prosa i fvl.-ressursen | Fvl. §§ 27–28 og 35 (i loven, ikke i arkitekturene) | **Mangler** i arkitekturene |
| Sporbarhet | Kapabilitet «Sporbarhet og innsyn», men om logging og tillitstjenester | Samme | EIRA v7 «Audit Trail & Evidence» i teknisk lag. Ny fvl. § 13. KI-forordningen art. 12 og 86 | **Finnes** for logging, **mangler** for sporbarhet fra lov til avgjørelse |
| KI | Mål i strategien, kapabilitetene «Datadrevet» og «Dataanalyse» (forklarbarhet), arkitekturassistent som PoC | KI-Norge og sandkassen som ressurser | KI-forordningen (ikke i EØS-avtalen per 2026-12-07) | **Mangler** for KI som leser regelverk eller foreslår myndighet |
| Digitaliseringsvennlig regelverk | P3 med kjennetegn | Ressurs 115 | Digdirs veileder (2021). Danmarks sju prinsipper (2018). EIF anbefaling 27 | **Finnes** |
| EIF juridisk lag | Gruppering «Juridisk samhandlingsevne», tom. Juridisk vekt på hver kapabilitet | EIF-lagene som vekt | EIF kap. 3.3 | **Finnes som ramme, tomt innhold** |
| EIRA Legal view | Ikke nevnt | Ikke nevnt | EIRA v7 | **Mangler** i NA |
| Regelrett | Ikke nevnt | Ikke nevnt | Kartverkets verktøy for oppfølging av sikkerhetskrav, ikke regelmodellering | **Ikke relevant**. Navnet villeder |

**Svar på hypotesen:** Påstanden «mangler helt» holder ikke. Juss er med som tema, som prinsipp og som vekt i hver kapabilitet, og loven
selv stiller krav til dokumentasjon av automatiserte systemer. Det som mangler, er *modellen*: elementer og relasjoner som gjør hjemmel,
myndighet, plikt, klage og hvor sikker en lesning er, til noe man kan slå opp og følge. DigRetts begreper (kompetanse, plikt, oppgave,
rolle, klasse, område, hjemmelsstatus, kunnskapsstatus) har ingen plass i NA i dag. EIRA har grove elementer for myndighet, men ingen
relasjon mellom aktører med hjemmel, motpart og avgrensning. I de nordiske rammeverkene fant vi prinsipper og prosesser, men ingen slik
modell.

## 4. Det brede søket

Kort, med det som er relevant for forslagene. Lest 2026-12-07 med mindre annet står.

- **EIF (2017).** Det juridiske laget (kap. 3.3) skal hindre at lovgivning blokkerer samhandling. Anbefaling 27: lovgivning skal gjennom
  «interoperability checks» og en digital sjekk. Laget har én anbefaling og ingen begreper for hjemmel, kompetanse, vedtak eller klage.
- **EIRA v7.0.0 (2025).** Legal view har om lag 26 byggeklosser: blant annet Public Policy, Legal Act (nasjonal og europeisk), Binding og
  Non-binding Instrument, Legal Clauses, Legal Act Representation (Akoma Ntoso), Legislation Catalogue, Legal Interoperability Agreement,
  Delegation of Powers Provisioning Digital Public Services, Binding power og Digital-ready Policymaking. «Business Rule» er merket utgått.
  Ingen byggekloss for vedtak, klage eller saksbehandling, og ingen relasjon for kompetanse mellom aktører. EIRA er publisert som ArchiMate,
  slik at NA kan gjenbruke elementene direkte. Datoen for v7 er ikke sikkert bekreftet.
- **Interoperable Europe Act (forordning (EU) 2024/903).** Krever interoperabilitetsvurdering før nye bindende krav til grensekryssende
  digitale tjenester. Per EØS-notatet (sist oppdatert 2025-12-18) er den til vurdering i Norge, og Digdir er foreslått som nasjonal
  myndighet. Den handler om grensekryssende samhandling, ikke om rettssikkerhet.
- **ELI og Akoma Ntoso.** ELI gir adresser og metadata for verk og versjoner. Lovdata har vært nasjonal koordinator siden 2015, og
  Lovdata-ELI brukes i CPSV-AP-NO og SKOS-AP-NO. Begge beskriver dokumentet, ikke hva det betyr. Ingen av dem gir i dag en varig ID for
  et ledd hos Lovdata (docs/35).
- **Digdirs veileder for digitaliseringsvennlig regelverk** (2021): anbefalinger og sjekkliste, blant annet om å unngå skjønn der det
  er mulig og om hjemmel for automatisering. Ingen datamodell.
- **Ny forvaltningslov** (LOV-2025-06-20-81, vedtatt, ikke i kraft; § 99: fra den tiden Kongen bestemmer). § 11 tredje ledd krever
  særlig hjemmel for avgjørelser etter personvernforordningen art. 22. § 12 andre ledd gir rett til forklaring og manuell kontroll.
  § 13 første ledd krever at forvaltningsorganet dokumenterer det rettslige innholdet i automatiserte saksbehandlingssystemer, og at
  dokumentasjonen offentliggjøres. Det er den nærmeste dekningen av sporbarhet fra regel til avgjørelse vi fant, men som lov, ikke som
  arkitektur.
- **Felles datakatalog.** CPSV-AP-NO 1.2.0 (2026-05-05) har påkrevd kompetent organ, `cv:hasLegalResource` mot Lovdata-ELI og
  rolletyper. SKOS-AP-NO-Begrep 2.0.15 har kilde og forholdet til kilden (sitat, basert på, egendefinert). DCAT-AP-NO har gjeldende
  lovgivning per datasett. Ingen har hjemmel per kobling eller kompetanse (docs/profil/04 §7.5).
- **Regelrett** er Kartverkets åpne verktøy for å følge opp sikkerhetskrav i skjemaer og tabeller. Det er ikke regelmodellering.
- **Danmark.** «Digitaliseringsklar lovgivning» med sju prinsipper har vært obligatorisk for nye lovforslag siden 2018-07-01. Den
  fellesoffentlige arkitekturen (hvidbog 2017) har prinsipp 3 om at arkitektur og regulering skal støtte hverandre. Ingen modell for
  myndighet eller vedtak.
- **Sverige.** «Svenskt ramverk för digital samverkan» (eSam og DIGG) har et juridisk perspektiv og anbefaler tilgang til regelverk via
  API. eSam-promemorian om digitaliserbar lovgivning (2023) anbefaler en mellomrepresentasjon mellom lovtekst og kode. Ingen offisiell
  modell er funnet.
- **Finland.** Finlex har åpne data i Akoma Ntoso og ELI. Forvaltningsloven (hallintolaki) kap. 8 b, i kraft 2023 (datoen er ikke kontrollert
  i Finlex), tillater automatisert avgjørelse når saken ikke krever konkret skjønn, eller når skjønnsmomentene er vurdert på forhånd av en
  tjenesteperson, og etter regler myndigheten har utarbeidet på grunnlag av loven. En anmodning om retting (oikaisuvaatimus, en
  omgjøringsbegjæring til samme myndighet) kan som hovedregel ikke avgjøres automatisk, men særlover har unntak.
- **SEMIC og EU-vokabularene.** CPSV-AP 3.2.0 (Rule, Competent Authority, Legal Resource). CPOV 2.1.2 (organisasjoner og
  endringshendelser med rettsgrunnlag, ingen roller eller kompetanse). LOMO 1.1.0 (plikter, tillatelser og forbud med roller, CC BY 4.0,
  ikke en formell SEMIC-standard; docs/profil/04 §7.1. Det brede søket fant en eldre utviklingsversjon og en annen lisens;
  mappingnotatets kontroll 2026-11-12 gjelder). CPRMV 0.4.3 er et nederlandsk arbeidsutkast, ikke en SEMIC-standard. Prosjekteieren
  besluttet 2026-12-02 å følge med (docs/profil/11).
- **KI-forordningen (forordning (EU) 2024/1689).** Rent regelbaserte systemer, som bare utfører regler fastsatt av mennesker, faller i
  hovedsak utenfor KI-definisjonen (betraktning 12). Klassisk regelautomatisering får dermed ikke forordningens krav om logging (art. 12)
  og forklaring (art. 86). Krav til automatiserte avgjørelser følger likevel av personvernforordningen art. 22 og art. 13–15, og, når den
  trer i kraft, av ny forvaltningslov §§ 11–13. KI-systemer som myndigheter bruker for å vurdere om personer har rett til *vesentlige*
  offentlige stønadsytelser og tjenester, er høyrisiko (vedlegg III pkt. 5(a), med unntakene i art. 6(3)). Forordningen er ikke tatt inn i
  EØS-avtalen per 2026-12-07 (bør kontrolleres igjen etter EØS-komiteens møte 2026-12-10). Fristene for høyrisikokravene er ifølge en
  sekundærkilde flyttet til 2027 (ikke kontrollert i primærkilden).

## 5. Hvorfor dette betyr noe

En arkitekt som skal lage en sammenhengende tjeneste, må vite hvem som har kompetansen, med hvilken hjemmel, og hvem som er klageinstans
for vedtakene. I dag finnes svaret i lovteksten, i delegeringsreglementer og i hodene til saksbehandlere, ikke i noen felles modell. Loven
krever at hvert vedtak viser reglene det bygger på og klageinstansen (fvl. §§ 25 og 27), og den nye forvaltningsloven krever at det
rettslige innholdet i automatiserte systemer dokumenteres. Det oppfylles vedtak for vedtak og system for system. NA tar utgangspunkt i at
«rettslig grunnlag» er en kapabilitet, men sier ikke hvordan grunnlaget skal kunne slås opp på tvers. Barnehagedemoen (§7) viser at det
kan gjøres for én lov og én kommune, og hvor hullene er når det ikke kan.

## 6. Mappingtabell: våre begreper mot NA

«Hører hjemme i» er vårt forslag til plass i NA. «NA i dag» er det som finnes 2026-12-07. Forslagsnumrene viser til §7. Ordet «hjemmel»
brukes om rettsgrunnlaget for kompetanse og plikt. Om kilden for andre utsagn (medlemskap, områdesammensetning, organtilhørighet) brukes
«kildested».

| Vårt begrep (kilde) | Hører hjemme i NA | NA i dag | Hull | Forslag |
|---|---|---|---|---|
| Rettskilde i versjon, med ELI (docs/08, profil/04 §2) | Kapabilitet «Regelverk og rettslig grunnlag». EIRA Legal Act og Legislation Catalogue | Tema i fritekst. Lovdata er ressurs i NAK, uten ELI | Ingen element for lov, ingen kobling til ELI | F1, F5, F8 |
| Bestemmelse med eId og varig elementidentitet (docs/35) | Ny kapabilitet «Rettskildeforvaltning» | Ingenting | Ingen varig ID for et ledd. Vår egen eId er heller ikke varig (docs/35); den varige ID-en er en egen sak (#495) | F5 |
| Kildested per utsagn: rettskilde og eId, eller kilde utenfor korpus med art. For kompetanse og plikt er det hjemmelen (docs/33 §4.3) | Prinsipp og kjennetegn. Egenskap på relasjonene i arkitekturbildet | «Rettslige grunnlag» i fritekst | Kildested og hjemmel kan ikke festes til noe, fordi NA ikke har aktører, roller eller tjenester som elementer | F2, F3 |
| Hjemmelsstatus og funnet «Hjemmel opphevet, videreføring ikke funnet» (docs/33 §5.20–5.21) | «Regelverksutvikling» og ny «Rettskildeforvaltning» | Ingenting | Ingen oversikt over forskrifter som står på opphevet hjemmel | F5 |
| Vedtaksform: rene endrings-, ikrafttredelses- og opphevingsvedtak (docs/33 §5.22) | «Rettskildeforvaltning» | Ingenting | Ingen skille mellom vedtak med eget innhold og vedtak som bare endrer | F5 |
| Aktør: rettssubjekt, organ, organisatorisk enhet, og ordning som ikke-aktør (docs/33 §4.1) | Arkitekturbildet, med ArchiMate BusinessActor og CPOV | Ingen aktørelementer | Hele forretningslaget mangler | F2 |
| Rolle, klasse og område med kildested (kantene I, M, O, A, T) | Arkitekturbildet og «Oversikt over myndighet og ansvar». ArchiMate BusinessRole | Roller bare i fritekst om tilgang | Ingen måte å si «kommunen» om alle kommuner, eller hvilken statsforvalter som dekker en kommune | F2, F4 |
| Kompetanse (K) med motpart, sakstype, avgrensning og delegeringsadgang (docs/33 §4.3, §4.6) | Ny kapabilitet «Oversikt over myndighet og ansvar» | «Myndighet» bare om fullmakt. «Kompetanse» betyr fagkompetanse | Ingen modell for forvaltningsrettslig kompetanse. CPSV-AP-NO har bare kompetent organ per tjeneste | F4 |
| Plikt overfor motpart (P) og oppgave (F), med modalitet (docs/33 §4.5, §4.7; profil/02 §F) | «Oversikt over myndighet og ansvar». LOMO som eksportformat for P og for F med modalitet «skal». F uten modalitet eksporteres som InstitutionalRule, aldri som plikt (profil/04 §7.1) | Plikt og ansvar i fritekst | Ingen skille mellom plikt, oppgave og kompetanse | F4, F8 |
| Struktur uten myndighet (R) og organtilhørighet (G) | Arkitekturbildet. CPOV | Ingenting | Ingen organisasjonsstruktur med kildested | F2 |
| Klageinstans (K `klage`) | «Oversikt over tjenester», knyttet til hvert enkeltvedtak tjenesten kan gi, og arkitekturbildet | Fraværende | Ingen klageinstans per vedtakstype | F6 |
| Omgjøring og annen overprøving (K `omgjoring`, `overproving`) | «Oversikt over myndighet og ansvar» | Fraværende | Ingen oversikt over hvem som kan omgjøre eller overprøve | F4 |
| Mastertjeneste og instanstjeneste, `tjeneste_premisser` (docs/17 §5.3, §12) | «Oversikt over tjenester». CPSV-AP-NO | Kapabiliteten finnes, ingen katalog. CPSV-AP-NO er ikke nevnt | Ingen kobling fra tjeneste til ansvarlig og klageinstans via hjemlet kompetanse | F6, F8 |
| Kunnskapsstatus (åtte verdier) og godkjenning (fem verdier) (docs/33 §4.6) | Nytt begrep. Kjennetegn i P7 | Ingenting. SKOS-AP-NO har tre verdier, bare for definisjoner | Ingen måte å skille tekst fra tolkning, eller forslag fra godkjent | F7 |
| Svakeste premiss (docs/33 §4.6) | Begrep og kjennetegn | Ingenting | Et avledet svar kan se sikrere ut enn grunnlaget | F7 |
| KI-spor og kvalitetssikret spor (docs/33 §4.6) | Begrep. Kjennetegn i P7. Kapabilitet «Dataanalyse» | Forklarbarhet i «Dataanalyse». Arkitekturassistenten | Ingenting om KI som leser regelverk eller foreslår myndighet | F7 |
| Presisjonsregisteret: målt presisjon per regel, med intervall og hvem som målte (`data/fasit/presisjon.json`) | Begrep og kjennetegn. Ressurs | Ingenting | Ingen krav om å måle og vise hvor ofte en maskinell regel tar feil | F7 |
| Revisjon, foreldet og proveniens per utsagn (docs/33 §4.6) | «Sporbarhet og innsyn» utvidet | Logging for tillitstjenester | Sporbarheten gjelder transaksjoner, ikke grunnlaget for en avgjørelse | F3, F7 |
| Profil adskilt fra implementasjon, informative mappinger (profil/README) | Ressurskategori «Standarder og veiledning» | Ingenting | — | F8 (når profilen er moden, ikke nå) |

## 7. Forslagene

Forslagene er skrevet i formatene NA og NA-kunnskap selv bruker (§2). Alle eksemplene er fra barnehagedemoen (nettsiden «Kjeden»,
eksportert 2026-12-07 fra en lokal instans, `nettside/data/kjeden/barnehageloven-stavanger.json`). Tallene og statusene er de som gjaldt
ved eksporten.

**Eksemplet som går igjen.** Tjenesten «Redusert foreldrebetaling ved lav inntekt» i Stavanger kommune.
- **Kildene:** barnehageloven § 20 første ledd er departementets hjemmel for å gi forskrift. Kommunens plikt følger av forskrift om
  foreldrebetaling i barnehager § 3b første ledd («skal gi reduksjon»), kompetansen til å treffe vedtak etter søknad av § 3d første ledd,
  og hjemmelen for å treffe vedtaket automatisert av § 3e femte ledd.
- **Ansvarlig:** Stavanger kommune, funnet via forvaltningsnivået og klassen kommune. Kunnskapsstatus `uavklart`, fordi ett premiss ikke
  er avgjort. Forslag.
- **Klageinstans:** Stavanger kommunes særskilte klagenemnd. Dette er en *fortolkning*, og demoen merker den slik. Forskriften § 5 første
  ledd sier at fastsetting av foreldrebetaling kan påklages til statsforvalteren (jf. barnehageloven § 12 første ledd). Leser man bare
  teksten, havner man der. Klagenemnda er klageinstans for vedtak om moderasjon bare hvis § 5 leses som fastsetting av prisen, slik
  Utdanningsdirektoratet har tolket den (2015 og 2017; ikke kontrollert om tolkningen gjelder etter dagens ordlyd i § 12). Da gjelder
  forvaltningsloven § 28 andre ledd, og bystyret har lagt klagene til nemnda i delegeringsreglementet. Har bystyret selv truffet vedtaket,
  er statsforvalteren klageinstans (fvl. § 28 andre ledd tredje punktum). Forslag.
- **Målt presisjon:** tekstmønsteret «er klageinstans» har 2 riktige av 3 (Wilson 95 %: 0,21–0,94), målt mot den KI-annoterte fasiten,
  ikke av en jurist. Rollen «kommunens klageorgan» er et maskinelt forslag.
- **Kvalitetssikret spor:** alle 15 tjenestene etter barnehageloven står som utelatt, fordi ingen av dem er godkjent av et menneske.

### F1. Fyll det juridiske laget, med EIRA som referanse

**Type:** endring i visningen «05-EIF lagmodell» og i motivasjonselementet «Juridiske forhold».

**Innhold.** Grupperingen «Juridisk samhandlingsevne» får de byggeklossene fra EIRAs Legal view som Norge faktisk har, som elementer med
lenke til EIRA-ID: rettsakt (nasjonal, og EØS-rettsakt sammen med den norske gjennomføringsakten), rettsaktrepresentasjon (Lovdata, ELI),
lovsamling (Lovdata), juridisk samhandlingsavtale (databehandleravtaler, avtaler om deling), delegering av myndighet, og
digitaliseringsvennlig regelutvikling (P3, veilederen). Constraint «Juridiske forhold» får en definisjon: rettslige rammer som begrenser
eller bestemmer en løsning, med kilde.

**Begrunnelse.** NA bygger på EIF, og EIRA er EUs referansearkitektur for det samme rammeverket, publisert som ArchiMate. Å gjenbruke
den er billigere enn å finne opp egne elementer, og det gjør NA sammenlignbar med andre land. I dag er laget en tom boks.

**Eksempel.** Barnehageloven er en nasjonal rettsakt med ELI `https://lovdata.no/eli/lov/2005/06/17/64/nor`. Forskrift om foreldrebetaling
er gitt med hjemmel i den. Stavanger kommunes delegeringsreglement er et bindende vedtak av bystyret (kommuneloven § 5-14). Det fordeler
vedtaksmyndigheten og peker ut klagenemnda som klageinstans etter forvaltningsloven § 28 andre ledd, og har dermed virkning for partene.
I EIRA passer det best som Binding Instrument koblet til Delegation of Powers. Det EIRA ikke fanger, er forskjellen mellom lov, forskrift og
kommunale reglementer, og at kommunale reglementer ikke ligger hos Lovdata.

**Bygger på:** EIF kap. 3.3, EIRA v7 Legal view, ELI.

**Ikke avklart.** Hvordan forskjellen mellom lov, forskrift og kommunale reglementer skal vises, siden EIRA ikke har den. Om NA vil ta inn
elementer fra andre lag enn de tre det bruker i dag.

### F2. Nytt arkitekturbilde: «06-Fra lov til tjeneste»

**Type:** ny ArchiMate-visning med forklaring i dokumentasjonsfeltet. Figuren på nettsiden (`nettside/arkitektur/`) er en skisse av den.

**Innhold.** Sju lag, fra lov til spor:
1. **Rettskilde:** lov, forskrift, delegeringsreglement og andre kommunale reglementer, med versjon og ELI der den finnes.
2. **Bestemmelse:** paragraf, ledd og punkt, med varig ID.
3. **Hjemmel og myndighet:** hvem som har kompetanse, plikt eller oppgave etter bestemmelsen, overfor hvem, med avgrensning.
4. **Aktør, rolle, klasse og område:** «kommunen», Stavanger kommune, klagenemnda, statsforvalteren og området den dekker.
5. **Tjeneste:** en felles tjeneste for alle kommuner, og hver kommunes egen.
6. **Vedtak og klage:** hvilke enkeltvedtak tjenesten gir, og klageinstansen for hvert.
7. **Spor:** grunnlaget for hvert ledd, hvor sikkert det er, og om det er godkjent.

Lag 1, 5 og delvis 6 og 7 har en motpart i NA i dag (kapabiliteter og P7). Lag 2, 3 og 4 mangler.

**Begrunnelse.** Uten et bilde av sammenhengen blir «rettslig grunnlag» et ord i hver kapabilitet, ikke noe man kan bygge på. Et bilde
med lag gjør det mulig å si hvilke kapabiliteter og ressurser som dekker hvert lag, og hvor hullene er. Det gir også NA de første
elementene fra forretningslaget (aktør, rolle, tjeneste), som modellen ellers mangler helt.

**Eksempel.** Barnehageloven § 20 første ledd og forskrift om foreldrebetaling § 3b første ledd, § 3d første ledd og § 3e femte ledd
(lag 1–2) → kommunen skal gi reduksjon og treffer vedtak etter søknad (lag 3) → klassen kommune og Stavanger kommune (lag 4) →
«Redusert foreldrebetaling ved lav inntekt» (lag 5) → vedtak om redusert foreldrebetaling, med klagenemnda som klageinstans etter en
fortolkning (lag 6, se eksemplet over) → hvert ledd med kunnskapsstatus, godkjenning og målt presisjon (lag 7).

**Bygger på:** EIRA Legal view og Organisational view, CPSV-AP-NO, CPOV, ELI, docs/33.

**Ikke avklart.** Hvilke ArchiMate-elementer lag 3 skal bruke: ArchiMate har ingen type for kompetanse. Alternativene er en relasjon med
egenskaper (hjemmel, avgrensning), et eget spesialisert element, eller en lenke til en ekstern modell. Om NA skal gå ned på dette nivået
i det hele tatt, eller bare vise lagene og vise til kataloger.

### F3. Prinsipp: «Hjemmel og ansvar skal være sporbare fra lov til tjeneste»

**Type:** nytt prinsipp P8, eller nye kjennetegn i P3 og P7 (se «ikke avklart»).

**P8: Gjør hjemmel og ansvar sporbare fra lov til tjeneste**

Den som yter en offentlig tjeneste eller treffer et vedtak, skal kunne vise hvilken bestemmelse kompetansen bygger på, hvem som har den,
og hvem som er klageinstans.

Begrunnelse: Forvaltningen må ha kompetanse til å treffe bindende vedtak, og inngrep overfor private krever hjemmel i lov
(legalitetsprinsippet, Grunnloven § 113). Begrunnelsen for et enkeltvedtak skal vise til reglene vedtaket bygger på, med mindre parten
kjenner dem (fvl. §§ 24 og 25), og underretningen skal opplyse om klageadgang, klagefrist og klageinstans (fvl. § 27 tredje ledd). Den
nye forvaltningsloven (ikke i kraft) § 13 krever at det rettslige innholdet i automatiserte saksbehandlingssystemer dokumenteres og
offentliggjøres. P8 gjør disse kravene, som i dag oppfylles vedtak for vedtak, til noe som kan slås opp på tvers av tjenester.

Kjennetegn ved etterlevelse:
- Hver tjeneste peker på bestemmelsene den bygger på, med ELI og adresse til paragraf og ledd.
- Ansvarlig organ og klageinstans er oppgitt, med hjemmel eller kildested for hver.
- Når en hjemmel endres eller oppheves, kan man finne tjenestene og forskriftene som bygger på den.
- Det går fram om en kobling står direkte i teksten, er tolket eller er avledet av andre koblinger, og om et menneske har godkjent den.
- Maskinelt laget kobling vises som det, med regelen som laget den og hvor ofte regelen har tatt feil når det er målt.

Kilde: forslag fra DigRett 2026-12-07. Ikke et Digdir-prinsipp.

**Eksempel.** Tjenesten «Redusert foreldrebetaling ved lav inntekt» oppfyller de tre første kjennetegnene i demoen. De to siste viser
at ansvaret er `uavklart` og klageinstansen `fortolkning`, begge forslag. Etter at klageinstansens vedtak er truffet, kan det normalt ikke
påklages igjen (fvl. § 28 tredje ledd). Overprøving skjer da ved domstolene eller sivilombudet, og det er ikke en ny klageinstans.

**Bygger på:** legalitetsprinsippet og kravet om kompetanse, fvl. §§ 2, 24, 25, 27 tredje ledd og 28, ny forvaltningslov § 13, P3 og P7,
EIF anbefaling 27, CPSV-AP-NO.

**Ikke avklart.** P1–P7 er Digdirs overordnede arkitekturprinsipper og hentes fra digdir.no. Et P8 krever derfor endring der, ikke bare i
NA. Det enkleste er å legge kjennetegnene til P3 (regelverket) og P7 (tillit). Det er også uavklart hvor langt kravet skal gå for skjønn,
for ytelser og tilbud som ikke krever lovhjemmel (kommuneloven § 2-1 tredje ledd), og for kommunale reglementer som ikke ligger hos
Lovdata.

### F4. Ny kapabilitet: «Oversikt over myndighet og ansvar»

**Type:** kapabilitet nivå 3 under «Regelverk og rettslig grunnlag».

Evne til å vite hvem som har myndighet, plikter og oppgaver etter regelverket, overfor hvem, innenfor hvilket område, og med hvilken
hjemmel.

*Begrunnelse (Hvorfor).* Sammenhengende tjenester krysser virksomheter. Da må det være mulig å finne ansvarlig organ, klageinstans og
tilsynsmyndighet uten å lese hele lovverket. I dag ligger kunnskapen i lovtekst, delegeringsvedtak og reglementer som ingen leser samlet.

*Hva det innebærer (Omfang).*
- **Juridisk (Svært høy vekt, 4):** Skille kompetanse (rettslig evne til å skape rettsvirkninger ved disposisjoner: vedtak, forskrift,
  instruks, oppnevning, overprøving), plikt og oppgave. Hver kobling har hjemmel og avgrensning. Delegering, klage, omgjøring og annen
  overprøving er egne typer.
- **Organisatorisk (Høy vekt, 3):** Aktører, roller, klasser («kommunene») og områder («fylkene statsforvalteren dekker»), med kildested for
  tilhørigheten.
- **Semantisk (Høy vekt, 3):** Felles begreper for kompetanse, plikt, oppgave, rolle og klasse, med definisjon, eksempel og grense.
- **Teknisk (Middels vekt, 2):** Maskinlesbar oversikt som kan slås opp (gitt kommune og sakstype: hvem avgjør, og hvem er klageinstans?).

*Bidrag til sammenhengende tjenester og felles økosystem.* En tjeneste kan hente ansvarlig og klageinstans fra oversikten i stedet for å
skrive det inn selv. Når en kommune slås sammen eller en myndighet flyttes, kan alle tjenester som berøres, finnes.

**Eksempel.** For Stavanger kommune viser demoen kommunen som ansvarlig for 14 av de 15 tjenestene, via forvaltningsnivået og klassen
kommune. For ti av tjenestene, blant dem dispensasjon fra pedagognormen, sier barnehageloven § 12 første ledd (eller en forskrift etter
loven) at statsforvalteren er klageinstans for kommunens vedtak. Hvilken statsforvalter, er funnet via klassen statsforvalter og området:
Statsforvaltaren i Rogaland. Det er oppslaget som er `uavklart`, ikke klageregelen. For tilsynet gjelder klagen vedtak etter § 53
(pålegg og stenging), ikke tilsynet selv.

**Bygger på:** docs/33 (strukturmodellen), forslaget til norsk profil (docs/profil), LOMO, CPOV, CPSV-AP-NO `hasCompetentAuthority`.

**Ikke avklart.** Hvem som skal forvalte oversikten nasjonalt. Om profilen DigRett foreslår, skal være grunnlaget. Den er et forslag, ikke
en standard, og ingen menneskelig jurist har verifisert fasiten (docs/33 §7 punkt 6).

### F5. Ny kapabilitet: «Rettskildeforvaltning»

**Type:** kapabilitet nivå 3 under «Regelverk og rettslig grunnlag».

Evne til å identifisere hver bestemmelse varig på tvers av versjoner, og vite hvilke forskrifter som bygger på hvilken hjemmel, og om
hjemmelen fortsatt gjelder.

*Begrunnelse (Hvorfor).* Koblinger fra tjenester, data og begreper til lov peker i dag på adresser som flytter seg når et punkt settes
inn. Lovdata viser forskrifter som gjeldende selv om hjemmelen er opphevet. Utgangspunktet er at en forskrift faller bort når loven den er
gitt i medhold av, oppheves, med mindre noe annet er bestemt, for eksempel i en overgangsregel eller ved ny hjemmel. Visningen «gjeldende»
avgjør derfor ikke spørsmålet. Uten varig ID og hjemmelsstatus går koblinger stille i stykker.

*Hva det innebærer (Omfang).*
- **Juridisk (Høy vekt, 3):** Hjemmelsstatus per forskrift og hjemmel, med bevis (opphevingssetningen, videreføringen) og et skille mellom
  vedtak med eget innhold og vedtak som bare endrer, setter i kraft eller opphever andre.
- **Organisatorisk (Middels vekt, 2):** Avtale med Lovdata og departementene om hvem som gir og forvalter varige ID-er.
- **Semantisk (Middels vekt, 2):** ELI for verk og versjon, en varig ID for elementet (som AKN `wId`), og trykt nummer.
- **Teknisk (Høy vekt, 3):** Åpne data og API med ELI, endringshistorikk og varsling når en bestemmelse endres.

*Bidrag til sammenhengende tjenester og felles økosystem.* Tjenester, datasett og begreper kan peke på samme bestemmelse og få varsel
når den endres eller oppheves.

**Eksempel.** Barnehagetjenestene peker på ledd i barnehageloven med ELI og eId, for eksempel `…/64/nor/§16/ledd-3`. DigRetts eId er
ikke varig: settes et ledd inn, får leddene etter ny adresse (docs/35, målt i korpuset). Hjemmelsstatus finnes i DigRett for alle
forskrifter (docs/33 §5.20). Funnet «Hjemmel opphevet» har målt presisjon 0,75 (Wilson 95 %: 0,53–0,89, n = 20, juristagent 2026-11-24).

**Bygger på:** ELI, Akoma Ntoso (eId og wId), HTML4EU (følges med på), EIRA Legislation Catalogue, Lovdatas åpne data.

**Ikke avklart.** Om Lovdata kan eller vil gi varige ID-er per element. Hvem som avgjør at en forskrift ikke lenger har gyldig hjemmel:
funnet er en lesning av premissene, aldri en statusendring, og må vurderes av en jurist.

### F6. Klageinstans for hvert vedtak i tjenestebeskrivelsen

**Type:** endring i kapabiliteten «Oversikt over tjenester» (nivå 3), og et nytt kjennetegn i P7.

**Endring i Omfang, juridisk punkt:** Hver tjeneste skal vise hjemmel og ansvarlig organ, og for hvert enkeltvedtak tjenesten kan gi:
klageadgang og klageinstans, med hjemmel eller kildested (for kommunale klageorganer er det kommunestyrets bestemmelse etter
forvaltningsloven § 28 andre ledd). En tjeneste som loven gir alle kommuner, beskrives én gang som en felles tjeneste og kobles til hver
kommunes egen tjeneste, ikke som én tjeneste med alle kommunene som ansvarlige.

**Nytt kjennetegn i P7:** «Klageadgang og klageinstans for hvert vedtak tjenesten gir, går fram av tjenestebeskrivelsen.»

**Begrunnelse.** Klage er fraværende i NA. CPSV-AP-NO har ansvarlig organ og rettsgrunnlag, men ingen klageinstans, og hjemmelen er en
lenke til loven, ikke til kompetansen. Kjennetegnet bygger på opplysningsplikten i forvaltningsloven § 27 tredje ledd og veiledningsplikten
i § 11. Det er ikke et nytt rettskrav, men gjør opplysningene tilgjengelige før vedtaket og på tvers av tjenester. Klageadgangen hører til
vedtaket, ikke til tjenesten: én tjeneste kan gi flere vedtak med ulike klageinstanser, og en tjeneste uten enkeltvedtak har ingen
klageadgang etter forvaltningsloven kap. VI.

**Eksempel.** For vedtak om redusert foreldrebetaling er Stavanger kommunes særskilte klagenemnd klageinstans etter en fortolkning (se
eksemplet over). For opptak i barnehage gjelder egne regler: forvaltningsloven kap. IV–VI gjelder ikke (barnehageloven § 17 andre ledd), og
klagen går til kommunens klageorgan etter opptaksforskriften § 8. Tjenesten «Barnehageplass» har derfor en annen klageordning enn
moderasjonsvedtakene.

**Bygger på:** CPSV-AP-NO (tjeneste, kompetent organ, rettsgrunnlag), Felles datakatalog, docs/17 (master- og instanstjeneste),
forvaltningsloven §§ 11, 27 og 28.

**Ikke avklart.** Om klageinstans skal inn i CPSV-AP-NO (forvaltes av Digdir i Felles datakatalog), eller bare i NA. Hvordan
kommunale reglementer som ikke ligger hos Lovdata, skal pekes på.

### F7. Begreper: kunnskapsstatus, godkjenning, KI-spor og målt presisjon

**Type:** fem nye begreper i metamodellen (visningen «001-Metamodell»), og et kjennetegn i P7.

| Begrep | Definisjon (forslag) |
|---|---|
| Kunnskapsstatus | Hva et utsagn om regelverket bygger på: står i teksten, er normalisert, er tolket (med argumenter), er avledet av andre utsagn, er dokumentert utenfor lovteksten, er uavklart, omstridt eller foreldet. |
| Godkjenning | Hvem som har stått inne for utsagnet: maskinelt foreslått, foreslått av et menneske, faglig vurdert, godkjent eller avvist. Godkjent betyr at en identifisert fagperson står inne for lesningen. Det gjør den ikke rettslig bindende. |
| Svakeste premiss | Et avledet utsagn er aldri sikrere enn det svakeste utsagnet det bygger på. |
| KI-spor | Visningen som tar med maskinelle forslag, merket med regelen bak og målt presisjon. Det kvalitetssikrede sporet viser bare det et menneske har godkjent, og viser hull der noe mangler. |
| Målt presisjon | Andelen riktige av det en maskinell regel har foreslått, i et utvalg, med usikkerhetsintervall, dato og hvem som målte. En regel uten måling vises som «ikke målt», aldri med et anslag. |

**Nytt kjennetegn i P7:** «Det går fram om grunnlaget for en avgjørelse er maskinelt laget, hvor sikkert det er, og om et menneske har
godkjent det.»

**Begrunnelse.** Lovgivningen krever allerede sporbarhet for automatiserte avgjørelser: personvernforordningen art. 22 og art. 13–15,
forvaltningsloven §§ 24–25, særhjemler som forskrift om foreldrebetaling § 3e femte ledd, og, når den trer i kraft, ny forvaltningslov
§§ 11–13 med plikt til å dokumentere og offentliggjøre det rettslige innholdet i automatiserte systemer. KI-forordningen gjelder i hovedsak
ikke rent regelbaserte systemer. Ingen av reglene gir et felles språk for hvor sikker en lesning av regelverket er, eller om den er
maskinelt foreslått. Det er det arkitekturen kan gi. KI og regelmotorer vil lese regelverk og foreslå koblinger, og uten et slikt språk ser
et forslag like sikkert ut som en godkjent lesning.

**Eksempel.** I barnehagedemoen er klageinstansen for redusert foreldrebetaling `fortolkning` og et forslag. I KI-sporet vises den med
regelen og presisjonen 2 av 3. I det kvalitetssikrede sporet er den et hull, og alle 15 tjenester er utelatt fordi ingen er godkjent.
Presisjonsregisteret har 76 regler per 2026-12-07, og 25 av dem er ikke målt. Alle målingene er gjort av KI (juristagenten eller treff mot
en KI-annotert fasit), ingen av en menneskelig jurist.

**Bygger på:** docs/33 §4.6, metodenotatet (docs/profil/03), SKOS-AP-NO-Begrep (forholdet til kilden), PROV-O, ny forvaltningslov § 13,
personvernforordningen art. 22, Finlands hallintolaki kap. 8 b.

**Ikke avklart.** Om verdiene er de riktige for andre enn DigRett. Rangeringen mellom dem gjelder bare i en avledning (docs/33 §4.6). Hvem
som kan godkjenne i en nasjonal sammenheng. Om målt presisjon skal kreves for regelbaserte systemer, eller bare anbefales.

### F8. Nye ressurser i NA-kunnskap

**Type:** nye ressursbeskrivelser etter malen for standarder og veiledning, med koblinger til kapabilitetene og begrunnelse per kobling,
og en oppdatering av én juridisk ressurs.

| Ressurs | Kategori | Koblet til | Hvorfor |
|---|---|---|---|
| ELI (European Legislation Identifier), med Lovdata som nasjonal koordinator | Standarder og veiledning | Regelverk og rettslig grunnlag; Oversikt over tjenester | Lovdata er ressurs, men adressestandarden er ikke nevnt |
| CPSV-AP-NO | Standarder og veiledning | Oversikt over tjenester; Sammenhengende tjenester | Ikke nevnt. Den er Digdirs egen spesifikasjon og kobler tjeneste til lov og ansvarlig |
| SKOS-AP-NO-Begrep | Standarder og veiledning | Oversikt over begreper | Begrepskatalogen er ressurs, spesifikasjonen med kilde og forhold til kilde er ikke |
| EIRA (Legal view) | Standarder og veiledning | Regelverk og rettslig grunnlag; Arkitekturstyring | NA bygger på EIF, men EIRA er ikke nevnt |
| LOMO (Legal Obligation Metadata Ontology) | Standarder og veiledning | Regelverkstolkning | EUs ontologi for plikter, tillatelser og forbud knyttet til ELI. Ressursbeskrivelsen må si at den ikke er en formell SEMIC-standard, og at artikkelen ennå ikke er publisert (docs/profil/04 §7.1) |
| Ny forvaltningslov §§ 11–13 (oppdatering av forvaltningsloven-ressursen) | Økonomiske og juridiske rammer og virkemidler | Regelverk og rettslig grunnlag; Sporbarhet og innsyn | Ressursen omtaler gjeldende lov. Reglene om automatiserte avgjørelser og dokumentasjon av det rettslige innholdet står i den nye |

CPRMV, RUML og HTML4EU tas ikke med. Prosjekteieren har besluttet å følge med på dem, ikke å anbefale dem (docs/profil/09–11). DigRetts
forslag til norsk profil tas ikke med før den har styringsmodell og høring (docs/profil/README). Digdirs veileder for
digitaliseringsvennlig regelverk er allerede en ressurs.

**Ikke avklart.** NA-kunnskap har aldri tatt imot bidrag via issues eller pull requests. Om ressursene skal skrives av DigRett eller
foreslås for forvalteren.

### Det vi ikke foreslår

- At NA skal modellere hver lov eller hver kompetanse. Det hører hjemme i kataloger og verktøy, ikke i en kapabilitetsmodell.
- At DigRetts strukturmodell blir nasjonal standard. Den er et forslag til profil, og fasiten er ikke verifisert av mennesker.
- At NA skal ta stilling til hva som er gjeldende rett i konkrete spørsmål.

## 8. Juristrunden

Juristagenten (`.claude/agents/jurist-utfordrer.md`, CLAUDE.md §23) fikk 15 kort 2026-12-07: tre påstander om hypotesen (H1–H3), fire
mappingrader (M1–M4) og de åtte forslagene (F1–F8). Alt ligger i [juristrunde-36-arkitektur.json](juristrunde-36-arkitektur.json).

- **Runde 1:** 3 holder (M1, F5, F8). 12 innvendinger: 1 høy (F7), 5 middels (H2, F1, F2, F3, F6) og 6 lav (H1, H3, M2, M3, M4, F4).
  Ingen kontroller og ingen prinsipielle.
- **Svar:** modellereren aksepterte alle 12. I F7 er «navngitt fagperson» skrevet som «identifisert fagperson», fordi dokumentene ikke
  bruker personnavn. Meningen er den samme.
- **Runde 2:** ikke nødvendig, fordi ingen innvending ble avvist eller besvart delvis. **Ingen uenighet står igjen.**

Det runden endret:
- **Lovens egne regler om automatisering var oversett (høy).** Første utkast sa at kravet om sporbarhet «må komme fra arkitekturen» fordi
  regelbaserte systemer faller utenfor KI-forordningen. Det stemmer ikke: personvernforordningen art. 22, forvaltningsloven §§ 24–25,
  særhjemler og ny forvaltningslov §§ 11–13 stiller krav. Begrunnelsen er nå at loven krever sporbarhet per vedtak og per system, men ikke gir
  et felles språk for hvor sikker en lesning er (F7, §3, §4).
- **En fortolkning sto som en direkte vei.** Klagenemnda som klageinstans for redusert foreldrebetaling bygger på en snever lesning av
  forskriften § 5. Eksemplet sier det nå, og sier at klagenemnda er klageinstans fordi bystyret har bestemt det, ikke ved delegering (§7).
- **Klage hører til vedtaket, ikke til tjenesten** (M3, F2 lag 6, F6). Omgjøring og annen overprøving er ikke klage og er flyttet til F4.
- **Begrunnelsen for P8 sa for mye.** Legalitetsprinsippet gjelder inngrep, ikke ytelser. Fvl. § 27 tredje ledd og ny forvaltningslov § 13
  er lagt til (F3).
- **Delegeringsreglementet er bindende** (kommuneloven § 5-14), og en EØS-rettsakt binder i Norge gjennom gjennomføringsakten (F1).
- **Ord:** «hjemmel» brukes nå om kompetanse og plikt, «kildested» om andre utsagn (M4). Kompetanse er definert som rettslig evne til å
  skape rettsvirkninger, ikke bare bindende avgjørelser (F4). Oppgave uten modalitet eksporteres ikke som LOMO-plikt (M2). Vedlegg III i
  KI-forordningen gjelder *vesentlige* stønadsytelser (§4).

Det runden ikke kontrollerte: Finlands hallintolaki og ikrafttredelsen ble lest i sekundærkilder fordi Finlex ikke svarte.
Utdanningsdirektoratets tolkning av foreldrebetalingsforskriften § 5 er funnet via kantbegrunnelsen og et nettsøk, ikke lest i fulltekst.

## 9. Valg for prosjekteieren

1. Om forslagene skal sendes til Digdir, og i så fall hvordan: som issue i `digdir/nasjonal-arkitektur` (der sak #2 allerede tar opp det
   juridiske laget), som e-post til nasjonalarkitektur@digdir.no, eller ikke nå. Ingenting er sendt.
   **Besluttet 2026-12-07:** prosjekteieren sender selv. DigRett sender ingenting, og artikkelen publiseres på DigRetts nettside.
2. Om F3 skal foreslås som P8 eller som kjennetegn i P3 og P7.
3. Om F8 skal tilbys som ferdige ressursbeskrivelser, eller bare som en liste.

## 10. Det som ikke er sjekket

- Datoen for EIRA v7, og om alle elementene i Legal view er uendret fra v6.1.
- Forordningsnummeret og datoene for utsettelsen av KI-forordningens høyrisikokrav (fra en sekundærkilde), og EØS-status etter
  EØS-komiteens møte 2026-12-10.
- Undersidene i Digdirs veileder for digitaliseringsvennlig regelverk. Anbefalingene er hentet fra oversiktssiden og presentasjoner.
- Om Lovdata bruker Akoma Ntoso, ELI-status i Sverige, og om det finnes en finsk veileder for digitaliseringsklar lovgivning.
- Finlands hallintolaki kap. 8 b i Finlex, og om Utdanningsdirektoratets tolkning av foreldrebetalingsforskriften § 5 fortsatt gjelder.
- Om NA-kunnskap og Digdirs modell vil bli slått sammen eller endret. Begge ble endret i november 2026.
- Om tallene i barnehagedemoen gjelder i den delte basen. De er fra en lokal eksport 2026-12-07.
- Den interaktive arkitekturassistenten på NA-nettstedet er ikke prøvd.

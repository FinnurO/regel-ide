# Åpen tjenestekatalog: rettigheter for familier med alvorlig sykt barn

Statiske filer, publisert på GitHub Pages fra `nettside/katalog/tjenester/` i repoet FinnurO/regel-ide. Generert av Regel-IDE
(`POST /api/katalog/apen/eksport`) fra tjenestefasiten `data/fasit/tjenester/sykt-barn.json` etter at den er lastet i basen. Ikke rediger
filene for hånd: rett fasiten, last den og eksporter på nytt. Bakgrunn og beslutninger: `docs/38-pilot-sykt-barn-apen-tjenestekatalog.md`
(prosjekteierens avgjørelse 2026-12-11).

## Hva filene er

| Fil | Innhold |
|---|---|
| `catalog.jsonld` | Katalogen (`dcat:Catalog`, CPSV-AP-NO 1.2): tittel, utgiver, lisens, versjon og dato, `dcatno:containsService` med alle tjenestene og `dcatno:containsEvent` med livshendelsen. |
| `<id>.jsonld` | Én tjeneste (`cpsv:PublicService`) med hjemmel, ansvarlig, klageinstans, vilkår, søknadskanal og livshendelse. |
| `tjeneste.schema.json` | JSON Schema for tjenestefilene slik de er skrevet (kompakt JSON-LD med prefikser). For den som vil lese dem som vanlig JSON. |

**URL-mønster.** `https://finnuro.github.io/regel-ide/katalog/tjenester/catalog.jsonld` og
`https://finnuro.github.io/regel-ide/katalog/tjenester/<id>.jsonld`. Tjenestens `@id` og `dct:identifier` er den samme URL-en. Id-ene er
stabile: `pleiepenger`, `opplaeringspenger`, `omsorgsdager`, `hjelpestonad`, `grunnstonad`, `hjelpemidler`, `pasientreiser`, `avlastning`,
`omsorgsstonad`, `bpa`, `barnekoordinator`, `individuell-plan`.

**Versjon og dato.** Hver fil har `owl:versionInfo` (semantisk versjon) og `dct:modified`. Katalogen har i tillegg `dct:issued`.

**Lisens.** NLOD 2.0 (`http://publications.europa.eu/resource/authority/licence/NLOD_2_0`). Lovteksten bak hjemlene er fra Lovdata (NLOD 2.0).
Ingen tekst er hentet fra Nav, helsenorge.no eller interesseorganisasjoner; lenkene i søknadskanalene er bare lenker.

## Slik leser du en tjeneste

Filene er JSON-LD med prefikser i `@context`. Les dem som vanlig JSON med nøklene som står, eller som RDF.

- **Tittel og beskrivelse:** `dct:title["@value"]`, `dct:description["@value"]` (bokmål).
- **Hvem gir den:** `cv:hasCompetentAuthority[]`. En virksomhet med orgnr har `@id`
  `https://organization-catalog.fellesdatakatalog.digdir.no/organizations/<orgnr>` og `ri:organisasjonsnummer`. En klasse (for eksempel
  «kommune», hver kommune for sine innbyggere) har `ri:aktortype: "klasse"`. Detaljene med hjemmel står i `ri:ansvarlig[]`.
- **Hjemmel:** `ri:hjemmel[]` med `ri:eli`, `ri:eId` (ledd og punkt, for eksempel `§9-10/ledd-1`) og `ri:henvisning` (lesbar). Paragrafene
  står også som `cv:hasLegalResource[]` med ELI-en ned på paragraf (`…/eli/lov/1997/02/28/19/nor/§9-10`) og lenke til Lovdata i `rdfs:seeAlso`.
- **Klageinstans:** `ri:klageinstans[]`, hver med `ri:aktor`, `ri:motpart` (den hvis vedtak det klages på, når den er kjent), `ri:type`
  (`klage`, eller `overproving` med `ri:undertype: "anke"`) og `ri:hjemmel`.
- **Vilkår:** `cv:holdsRequirement[]` (`cv:Requirement`) med `dct:title`, `dct:description`, `ri:vilkarstype` (formell/materiell),
  `ri:vurderingstype` (regelbasert/skjonnsbasert/hybrid) og `ri:hjemmel[]`.
- **Slik søker du:** `cv:hasChannel[]` (`vcard:hasURL`) og `ri:handling[]` (søke og klage, med kanal og hjemmel). Kommunale tjenester har
  ingen felles lenke; kommunens egne skjema er koblet til tjenesten i Regel-IDE.
- **Livshendelse:** `cv:isGroupedBy[]` (`cv:LifeEvent`, «Alvorlig sykt barn»), typet med Digdirs livshendelsestyper.
- **Resultat:** `cpsvno:hasPossibleOutput[]` (CPSV-AP-NO 1.2) og `cpsvno:hasOutputType` (utkastet til 2.0), med Digdirs
  `service-output-type`.
- **Hvor sikkert er det:** `ri:godkjenning` (`faglig_vurdert`: maskinelt forslag kontrollert av en KI-jurist, ikke av et menneske) og
  `ri:kjentHull[]` (det modellen vet at den mangler). Målt presisjon står i `catalog.jsonld` under `ri:presisjon` og i docs/38.

**Utvidelsen `ri:`** (`https://finnuro.github.io/regel-ide/ns/rettighet#`) dekker det CPSV-AP-NO ikke har: vilkår med hjemmel,
klageinstans, ansvarlig med hjemmel, handlinger, kjente hull og godkjenning. Den er dokumentert på
https://finnuro.github.io/regel-ide/ns/rettighet.

## Validering

Filene er validert mot Digdirs SHACL for CPSV-AP-NO 1.2 (`CPSV-AP-NO_shacl_shapes_v1.ttl`, versjon 1.2.000). Resultatet står i docs/38.

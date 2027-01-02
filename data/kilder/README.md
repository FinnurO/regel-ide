# Rådata — kilder til byggesteg 1 (Rettskildebibliotek)

Dette er **ikke** produksjonsdata og **ikke** AKN — det er rådata hentet fra Lovdata, lagt inn som konkret utgangspunkt for byggesteg 1 (`../../docs/06-veikart.md`). AKN-konverteringen er selve byggesteg-1-arbeidet og er ikke gjort her.

## Proveniens

| Felt | Verdi |
|---|---|
| Kilde | Lovdatas offisielle, gratis bulk-datasett: `https://api.lovdata.no/v1/publicData/get/gjeldende-lover.tar.bz2` og `.../gjeldende-sentrale-forskrifter.tar.bz2` |
| Lisens | NLOD 2.0 (Norsk lisens for offentlige data) — kildeangivelse: **Lovdata** |
| Hentet | 2026-07-23 (alkoholloven/-forskriften); 2026-07-24 (forvaltningsloven); 2026-07-31 (serveringsloven); 2026-08-22 (advokatloven) |
| Filer | `nl/nl-19890602-027.xml` → `alkoholloven-LOV-1989-06-02-27.html`; `sf/sf-20050608-0538.xml` → `alkoholforskriften-FOR-2005-06-08-538.html`; `nl/nl-19670210-000.xml` → `forvaltningsloven-LOV-1967-02-10.html` (løpenummer "000" — loven har ikke noe reelt løpenummer, samme mønster som andre eldre lover); `nl/nl-19970613-055.xml` → `serveringsloven-LOV-1997-06-13-55.html`; `nl/nl-20220512-028.xml` → `advokatloven-LOV-2022-05-12-28.html` |
| Original koding | **UTF-8** — **rettet 2026-07-29.** Tidligere antatt cp1252 (og kodet slik i `LovdataBulkHenter.cs`); denne antakelsen var FEIL, bekreftet ved en ekte live-henting via `/api/rettskilder/lovdata` som produserte klassisk "UTF-8 lest som cp1252"-mojibake ("Â§", "formÃ¥l"). Alkoholloven/-forskriften ble ved innhentingen 2026-07-23 feilkodet (mojibake) og ble den gang rettet manuelt til korrekt UTF-8 på disk — men dette var etter alt å dømme SAMME kodefeil som ble bekreftet og faktisk rettet 2026-07-29, ikke en ekstern engangsfeil slik det ble antatt her tidligere. Forvaltningsloven, hentet 2026-07-24, var allerede korrekt UTF-8 da den ble lagt inn her — hvorvidt den ble hentet via samme (da fortsatt buggy) kode er ikke kjent i ettertid, kun at filen på disk var korrekt. |

`alkoholloven-LOV-1989-06-02-27.html` = "Lov om omsetning av alkoholholdig drikk m.v. (alkoholloven)", alle 11 kapitler. `alkoholforskriften-FOR-2005-06-08-538.html` = "Forskrift om omsetning av alkoholholdig drikk mv. (alkoholforskriften)". Se `06-veikart.md` byggesteg 1 for hvorfor **hele** loven/forskriften er hentet, ikke bare kapittel 4. `forvaltningsloven-LOV-1967-02-10.html` = "Lov om behandlingsmåten i forvaltningssaker (forvaltningsloven)", hele loven — nevnt i `06-veikart.md` §3.1.1 som kandidat "infrastrukturlov" å forhåndsimportere uansett testcase. `serveringsloven-LOV-1997-06-13-55.html` = "Lov om serveringsvirksomhet (serveringsloven)", hele loven (ikke kapittelinndelt — paragrafene ligger direkte under dokumentroten, `§1`–`§29`) — hentet for fasit-runde 4 (`docs/12-fasit-handbok-leveranse.md`), som trenger §3 (Bevilling), §5 (Etablererprøve) og §6 (Krav til vandel). Opprinnelig importert live via `POST /api/rettskilder/lovdata` denne runden; lagt inn som fixture her 2026-07-31 slik at reproduksjonstesten (`RundskrivReproduksjonTests.cs`) og standard oppstartsseeding får den uten en levende nettverkstilkobling til Lovdata.

Den andre forskriften fra samme dato i bulk-arkivet (`sf-20050608-0539.xml`, "Forskrift om engrossalg og tilvirkning av alkoholholdig drikk mv.") er **ikke** tatt med — den gjelder engrossalg/tilvirkning, ikke skjenkebevilling, og er utenfor testcaset.

`advokatloven-LOV-2022-05-12-28.html` = "Lov om advokater og andre som yter rettslig bistand (advokatloven)", hele loven — hentet for kandidatsøk-og-godkjenning-runden (`docs/20-virksomhetskatalog-og-rollemodell.md` §2.6.1). Testcase for virksomhetskandidat-sveipet: § 4 første ledd har ordrett "Advokattilsynet utsteder advokatbevilling", og loven inneholder også den historiske navneformen "Tilsynsrådet for advokatvirksomhet" (forgjengeren til Advokattilsynet) — dekker begge navneformer i én ekte kilde.

## Gjeldende sentrale forskrifter, hentet 2027-01-01 (`raw-lovdata/sentrale-forskrifter-2027-01-01/`)

[Ny, 2027-01-01] Prosjekteieren ga tillatelse til å laste ned det åpne datasettet `gjeldende-sentrale-forskrifter.tar.bz2` (NLOD 2.0,
kildeangivelse **Lovdata**). Tillatelsen gjelder ikke nettstedet lovdata.no, ikke lokale forskrifter og ikke annen bruk av api.lovdata.no.
Arkivet ble hentet én gang, 2027-01-01 20:51 UTC, og er ikke lagt i repoet (sha256 `ae9c377b…9e7a`, 21 447 870 byte). Forurensningsforskriften
(hele fila), to andre hele forskrifter og fem utdrag ligger i undermappa som testfiksturer ([ENDRET, 2027-01-02]). Proveniensen, sha256 per fil og hvordan utdraget er
laget, står i [`raw-lovdata/sentrale-forskrifter-2027-01-01/README.md`](raw-lovdata/sentrale-forskrifter-2027-01-01/README.md).

## Norsk Lovtidend avd. I (issue #395)

| Felt | Verdi |
|---|---|
| Kilde | `https://api.lovdata.no/v1/publicData/get/lovtidend-avd1-2001-2025.tar.bz2` (69 MB, 38 182 dokumenter) og `.../lovtidend-avd1-2026.tar.bz2` — verifisert mot `https://api.lovdata.no/v1/publicData/list` 2026-10-23 |
| Lisens | NLOD 2.0 — kildeangivelse: **Lovdata** |
| Hentet | 2026-10-23 |
| Filer | `lti/2004/sf-20041001-1304.xml` → `raw-lovtidend/omorganisering-FOR-2004-10-01-1304.html` («Omorganisering av departementsstrukturen fra 1. oktober 2004», Statsministerens kontor, kgl.res.) |
| Koding | UTF-8 (samme som gjeldende-uttrekket) |

Samme HTML-format som gjeldende-uttrekket (`documentHeader`, `legalP`, `listArticle`), men `dokid` har prefikset `LTI/` (kunngjort tekst), ikke `NL/`/`SF/`/`DEL/`/`INS/`/`STV/` (konsolidert). Arkivet har bare `nl-` (3 012) og `sf-` (35 170) filer, i mappene `lti/ÅÅÅÅ/`. Fixturen er testgrunnlaget for `LovtidendImportTjeneste` og `DepartementLivslopTjeneste`: vedtaket oppretter tre departementer, nedlegger tre, endrer navn på to (Landbruksdepartementet → Landbruks- og matdepartementet, Fiskeridepartementet → Fiskeri- og kystdepartementet) og har tre vedlegg med lovene hvert nytt departement får forvaltningsansvaret for.

**Før 2001 (kartlagt 2026-10-26, issue #397):** `publicData/list` har bare seks datasett (gjeldende lover, gjeldende sentrale forskrifter,
Lovtidend avd. I og II fra 2001). Kunngjorte vedtak fra før 2001 finnes ikke i åpne data. Organiseringsvedtakene fra 1989–1998 finnes
bare som konsoliderte `DEL/`-tekster i «gjeldende sentrale forskrifter», med utelatte deler («– – –»). Se docs/33 §5.9.1.

## Lokale forskrifter er ikke i bulk-datasettet

Undersøkt 2026-07-24 (se `../../src/README.md`): Lovdatas gratis bulk-datasett dekker kun **sentrale** (statlige) rettskilder. Lokale forskrifter (kunngjort i Norsk Lovtidend **Del II**, bekreftet av Johann) er ikke tilgjengelig der, og heller ikke i samme "XML-kompatible HTML"-format på selve nettsiden (`lovdata.no/dokument/LF/...` bruker en helt annen, inkompatibel HTML-struktur — `morTag_p`/`paragrafHeader` i stedet for `legalArticle`/`documentHeader`). Konsekvens: lokale forskrifter må kommunen selv levere til regel-IDE (fil/opplasting), og systemet trenger en egen parser for det formatet kommunen faktisk leverer — det er ikke bare en ny kilde-URL å peke det eksisterende Lovdata-importet mot.

**Idé til fremtidig scope (ikke besluttet, ikke bygget):** siden Lovdata selv ikke tilbyr noe API for lokale forskrifter, kan regel-IDE bli det de facto API-et for dette — kommunen leverer filen én gang, regel-IDE konverterer og gjør den tilgjengelig via `RegelIde.Api` (se `../../src/README.md`) på samme måte som sentrale rettskilder. Krever en egen parser for kommunens leveranseformat (ikke Lovdatas), og er ikke spec'et videre ennå.

## Format og hva det betyr for AKN-konverteringen

Filene er Lovdatas "XML-kompatible HTML" (bekreftet struktur, ikke antatt):

```html
<section class="section" data-name="kap1" id="kapittel-1" data-lovdata-URL="NL/lov/1989-06-02-27/KAPITTEL_1">
  <h2>Kapittel 1. Alminnelige bestemmelser.</h2>
  <article class="legalArticle" data-lovdata-URL="NL/lov/1989-06-02-27/§1-1" data-name="§1-1" id="kapittel-1-paragraf-1">
    <h3 class="legalArticleHeader"><span class="legalArticleValue">§ 1-1</span>. <span class="legalArticleTitle">Lovens formål.</span></h3>
    <article class="legalP" id="kapittel-1-paragraf-1-ledd-1">Reguleringen av innførsel og omsetning …</article>
  </article>
  ...
```

Strukturell mapping til AKN (for byggesteg 1s implementasjon):

| Lovdata-HTML | AKN |
|---|---|
| `<section class="section" data-name="kapN">` | `<chapter>` |
| `<article class="legalArticle" data-lovdata-URL="…/§X-Y">` | `<article>`, `eId` avledet direkte fra `data-lovdata-URL` |
| `<article class="legalP">` | `<paragraph>` (ledd) |
| `<li><article class="listArticle">` | bokstav-/nummerpunkt |
| `<a href="lov/…/§X">` inni løpetekst | intern kryssreferanse — bevar som lenke i AKN, ikke bare fjern taggen |
| `changesToParent` | endringshistorikk — mates inn i proveniensen (`03-domenemodell.md` §1.14), ikke i selve AKN-teksten |

`data-lovdata-URL` er praktisk talt en ferdig hierarkisk identifikator — regel-IDEs `eId` (`03-domenemodell.md` §1.1) kan avledes direkte derfra (f.eks. `NL/lov/1989-06-02-27/§4-3` → `par_4-3`), ikke konstrueres på nytt.

## Relevante paragrafer for testcaset (skjenkebevilling)

Identifisert ved gjennomgang av innholdsfortegnelsen — se `01-referansemodell.md` §5.5 for hvordan disse brukes i det låste vilkårstre-eksemplet:

- **§ 1-1** Lovens formål — tjenestebeskrivelsens grunnlag (`02-produktkrav.md` kap. 3.2)
- **§ 1-3, § 1-4** Definisjoner — begrepsgrunnlag (kap. 3.8)
- **§ 1-5** Aldersgrenser — aldersvilkåret
- **§ 1-7, § 1-7a** Bevilling for salg og skjenking; kommunens skjønnsutøvelse — grensen regel/skjønn
- **§ 1-7b** Krav til vandel — skjønnsgrunnlaget i vandelsvilkåret (`01-referansemodell.md` §6.1)
- **§ 1-7c** Styrer og stedfortreder
- **Kapittel 4** (§ 4-1 til § 4-7) Kommunale skjenkebevillinger — § 4-3 (vilkår), § 4-4 (tidsinnskrenkninger/skjenketid)

Resten av loven/forskriften er med for navigasjon og kryssreferanser, ikke fordi alt skal modelleres som vilkår i byggesteg 4.

## `referanser/` — ekte kommunal praksis, ikke Testkommunens egne rettskilder

Se [`referanser/README.md`](referanser/README.md). Inneholder Helsedirektoratets veileder i salgs- og skjenkekontroll (IS-2038) og ekte, vedtatte alkoholpolitiske retningslinjer fra Vennesla og Tønsberg kommuner — brukt som empirisk sammenligningsgrunnlag for byggesteg 2/4/6/7 (`06-veikart.md`, "Funn fra reelle virksomhetsdokumenter"), ikke som noe som importeres som Testkommunens egne rettskilder.

## Statlige dokumenter utenfor Lovdata (`raw-statlig/`, korpushull-runden 2026-12-25)

Delegeringer og instrukser som ikke er kunngjort i Norsk Lovtidend, hentet fra åpne kilder (regjeringen.no) og aldri fra lovdata.no:
KLDs rundskriv T-3/12 om statsforvalterens myndighet etter forurensningsloven (delegeringen etter § 81). Tekstfil, sidecar med identifikator,
kildeangivelse og hentedato, og import med `POST /api/kilder/statlig-dokument/import`. Proveniens, lisens og hva som ikke er hentet (og
hvorfor) står i `raw-statlig/README.md`.

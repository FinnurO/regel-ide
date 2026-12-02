# Teknisk design — Byggesteg 1 (Rettskildebibliotek)

> **Status: LEVERT og i drift.** [Oppdatert 2026-09-10] Dokumentet er beholdt som designgrunnlaget
> byggesteg 1 faktisk ble bygget etter, ikke som en plan. Setningen «ingen kode er skrevet mot det
> ennå» sto her fra juli 2026 og var da riktig; den er nå gal og erstattet av denne statuslinjen.
>
> Det som er bygget: `src/RegelIde.Kildekonvertering/` (10 filer — Lovdata-HTML-parser,
> AKN-XML-skriver, href-tolker), `RettskildeImportTjeneste` i `RegelIde.Data`, og
> rettskilde-skjermene i `RegelIde.Web`. Korpuset i dev-basen er 5899 rettskilder med noder,
> kryssreferanser og hjemmelrelasjoner. Avvik mellom dette designet og koden skal derfor leses som
> «koden har rett» — se `docs/25-funksjonsoversikt.md` for hva som faktisk finnes i dag.

*Dekker AKN-skjema, databasetabeller og konverteringspipeline. Frontend-komponentstruktur er utelatt — overlatt til samme verktøy som produserte den opprinnelige interaktive prototypen (`Regel-IDE.dc.html`). Dette dokumentet var underlag til ekstern kvalitetssikring. En interaktiv mockup som implementerer dette designet visuelt finnes i [`../prototyper/Byggesteg1-Rettskilder.dc.html`](../prototyper/Byggesteg1-Rettskilder.dc.html) — verdt å sammenligne mot hvis noe under endres videre.*

*Begrunnelsene bak designvalgene er samlet i **Vedlegg A**, ikke gjentatt i hoveddokumentet — hver seksjon under peker dit med én kort referanse. Tre runder ekstern kvalitetssikring er gjennomført og innarbeidet (2026-07); status og de to gjenstående spørsmålene står i §6.*

Basert på ekte kildedata: `data/kilder/raw-lovdata/alkoholloven-LOV-1989-06-02-27.html` og `.../alkoholforskriften-FOR-2005-06-08-538.html` (proveniens og strukturell råmapping: `data/kilder/README.md`).

## 1. AKN-skjema

### 1.1 Toppnivå og FRBR-metadata

Akoma Ntoso (OASIS LegalDocML) krever en FRBR-basert metadatablokk (Work/Expression/Manifestation) i tillegg til selve teksten.

**Regler:**
- `FRBRWork/FRBRauthor` er kildetype-avhengig: `Lov → Stortinget`, `Forskrift → utstedende myndighet` (Lovdatas `ministry`-felt), `Rundskriv/Virksomhetsdokument → utstedende etat`. Ansvarlig fagdepartement lagres uansett, som en egen referanse og i `<proprietary>` (`ansvarligDepartement`) — se Vedlegg A.1.
- `FRBRExpression/FRBRdate[@name='konsolidering']` = Lovdatas *"Ikrafttredelse av siste endring"* (header-feltet `lastChangeInForce`). `FRBRManifestation/FRBRdate[@name='regel-ide-import']` = når regel-IDE hentet/konverterte dokumentet. To distinkte datoer — se Vedlegg A.2.
- **Migrasjonsstrategi ved endring i URI-format:** `eId`-verdier er immutable. Endrer Lovdata sitt URI-format, eller ELI-spesifikasjonen selv, håndteres det som en ny rettskilde-versjon (§2.1) — aldri en omskriving av eksisterende `eId`-er. Nye språkvarianter (f.eks. nynorsk) modelleres som en ny `FRBRExpression` under samme `FRBRWork`; AKNs FRBR-modell støtter dette direkte.

```xml
<akomaNtoso xmlns="http://docs.oasis-open.org/legaldocml/ns/akn/3.0">
  <act name="lov">
    <meta>
      <identification source="#regel-ide">
        <FRBRWork>
          <FRBRthis value="/akn/no/act/1989-06-02/27"/>
          <FRBRuri value="/akn/no/act/1989-06-02/27"/>
          <FRBRdate date="1989-06-02" name="vedtakelse"/>
          <FRBRauthor href="#stortinget"/>
          <FRBRcountry value="no"/>
        </FRBRWork>
        <FRBRExpression>
          <FRBRthis value="/akn/no/act/1989-06-02/27/nor@2026-07-20"/>
          <FRBRuri value="/akn/no/act/1989-06-02/27/nor@2026-07-20"/>
          <FRBRdate date="2026-07-20" name="konsolidering"/>
          <FRBRauthor href="#lovdata"/>
          <FRBRlanguage language="nor"/>
        </FRBRExpression>
        <FRBRManifestation>
          <FRBRthis value="/akn/no/act/1989-06-02/27/nor@2026-07-20.xml"/>
          <FRBRuri value="/akn/no/act/1989-06-02/27/nor@2026-07-20.xml"/>
          <FRBRdate date="2026-07-23" name="regel-ide-import"/>
          <FRBRauthor href="#regel-ide"/>
        </FRBRManifestation>
      </identification>
      <references source="#regel-ide">
        <TLCOrganization eId="stortinget" href="/ontology/organization/no/stortinget" showAs="Stortinget"/>
        <TLCOrganization eId="helse-og-omsorgsdepartementet" href="/ontology/organization/no/hod" showAs="Helse- og omsorgsdepartementet"/>
        <TLCOrganization eId="lovdata" href="/ontology/organization/no/lovdata" showAs="Lovdata"/>
      </references>
      <proprietary source="#regel-ide">
        <regelIde:eli>https://lovdata.no/eli/lov/1989/06/02/27/nor</regelIde:eli>
        <regelIde:kildetype>Lov</regelIde:kildetype>
        <regelIde:status>Gjeldende</regelIde:status>
        <regelIde:ansvarligDepartement>Helse- og omsorgsdepartementet</regelIde:ansvarligDepartement>
      </proprietary>
    </meta>
    <preface>
      <p>Lov om omsetning av alkoholholdig drikk m.v. (alkoholloven)</p>
    </preface>
    <body>
      <!-- se §1.2 -->
    </body>
  </act>
</akomaNtoso>
```

`<proprietary>` bærer regel-IDEs egne felt (`03-domenemodell.md` §1.1: `doctype`, `kildetype`, `status` …) — AKNs offisielle utvidelsesmekanisme.

### 1.2 eId-konvensjon: ELI som kanonisk rot, låst nå

**Arkitekturbeslutning (ikke lenger avventet):** vi venter ikke på at Lovdata skal publisere offisiell seksjonsnivå-ELI. Regel-IDE definerer sin egen, deterministiske utvidelse av det verifiserte lovnivå-URI-et, og låser den som kanonisk identitet nå — se Vedlegg A.3 for begrunnelse.

**Regel:** dersom en offisiell seksjons-ELI finnes og er verifisert, brukes den. Inntil videre finnes ingen slik for alkoholloven, så Regel-IDEs egen utvidelse brukes.

**Verifisert direkte:** `https://lovdata.no/eli/lov/1989/06/02/27` løser til alkoholloven, realisert som `/eli/lov/1989/06/02/27/nor` — ekstern, stabil identifikator på lovnivå.

**Regel-IDEs deterministiske utvidelse under lovnivå (låst):**

| Nivå | `eId` |
|---|---|
| Rettskilde (lovnivå) | `https://lovdata.no/eli/lov/1989/06/02/27/nor` (verifisert ELI-URI) |
| Kapittel | `kap-1` |
| Paragraf | `{lov-eli}/§1-1` |
| Ledd | `{paragraf-eId}/ledd-1` |
| Punkt | `{ledd-eId}/punkt-1` |
| Avslutning (tekst etter en punktliste) | `{ledd-eId}/avslutning`, `/avslutning-2` … — se under |
| Underledd (nestet ledd i et nummerert ledd) | `{ledd-eId}/underledd-2`, `/underledd-3` … — se under (#508) |

**Avslutning** [Ny, 2026-10-09, issue #361, beslutning Johann]: tekst som står ETTER en punktliste i et ledd
eller punkt (`<p class="leddfortsettelse">`, løs tekst, eller et nestet ledd etter lista) er en egen node
med `node_type='avslutning'`, AKN `<wrapUp>`. Forelderen er leddet eller punktet lista står i, eller
paragrafen når lista står direkte under paragrafen (`{paragraf-eId}/avslutning`). Den første heter
`avslutning`, de neste `avslutning-2`, `avslutning-3` … (ett ledd med flere lister, tekst etter hver), i
dokumentrekkefølge. Noden sorteres etter punktene den avslutter. Leddets egen `tekst` er da bare
innledningen; lovteksten er ordrett og har ingen plassholder der lista sto. Før #361 ble avslutningen limt
inn i leddteksten («… samt i Første punktum gjelder likevel …», energiloven § 10-2 annet ledd).
Tabeller gir ikke avslutningsnode: de flates ut på stedet de står, så teksten etter dem står allerede i
riktig rekkefølge.

**Underledd** [Ny, 2026-11-27, issue #508, prosjekteierens avgjørelse 2026-11-25 og 2026-11-27]: et nestet `<article class="legalP">`
direkte i et nummerert ledd (`numberedLegalP`) er en egen node med `node_type='underledd'`, eId `{ledd-eId}/underledd-N` med N fra 2.
Første underledd er leddets egen tekst, så ingen eksisterende eId endres. Gjelder både uten liste foran (GDPR art. 8 nr. 1 annet ledd,
13-årsgrensen) og etter en liste (art. 6 nr. 1, der #361 ga en avslutning; avslutningen gjelder fortsatt `p.leddfortsettelse` og løs tekst).
Står det bare trykt nummer og en overskrift foran det første nestede leddet («(4) (Tilleggsfritid …)», ferieloven § 5), er det første
nestede leddet leddets første ledd, og overskriften lagres i leddets `overskrift`, ikke i teksten. Overskrift er kort tekst (høyst 12 ord)
uten avsluttende punktum, kolon, semikolon eller komma, og ikke i hakeparentes, med eller uten kursiv (juristrunden J2). Lister i et
underledd blir `{underledd}/punkt-N`; før #508 forsvant de. AKN: `<subparagraph>` uten `<num>` etter leddets punkter og avslutning.

**Trykt nummer** [Ny, 2026-11-27, issue #508]: `nummer` er den trykte etiketten uten tegnsetting (`<li data-name="f.">` → `f`,
`data-numerator` → `6`), og den nye kolonnen `nummer_kilde` sier hvor den kommer fra: `bokstav`, `tall`, `romertall`, `trykt` (trykt, men
listas type og etiketten stemmer ikke) eller `strek`/`lopenummer` (ikke trykt; `nummer` er løpenummeret). eId-en bygges fortsatt av
løpenummeret. Oppslag fra et sitat eller fra Lovdatas presisering går via forelder, nodetype og `nummer`. AKN `<num>` for ledd og punkt er
fortsatt løpenummeret (prosjekteierens avgjørelse 2026-11-27, alternativ B), slik at en kilde der bare `nummer` endres, ikke får ny
versjon. Den trykte formen lages ved eksport, av `nummer`.

**AKN for avslutningen** (#361): `<wrapUp eId="{…}/avslutning">` i den samme `<list>` som punktene. AKN har to
listekonstruksjoner, verifisert mot `akomantoso30.xsd`: `<list>` (hierarki: `intro?`, `<point>`…, `wrapUp?`) og
`<blockList>` (blokkelement: `listIntroduction?`, `item+`, `listWrapUp?`). `AknXmlSkriver` har alltid skrevet
punktlister som `<list>`/`<point>`, så avslutningen bruker `<wrapUp>`, ikke `listWrapUp`. Lista står fortsatt som
søsken ETTER `<paragraph>` (slik alle ledd med punkter skrives i dag), og innledningen står i leddets
`<content><p>`, ikke i `<intro>`. Å flytte lista inn i `<paragraph>` (og innledningen til `<intro>`) er en egen
sak, ikke en del av #361. Bare ledd/punkter som HAR en avslutning, får ny AKN-form, slik at resten av korpuset
ikke får ny versjon ved resynk.

**Migreringsvei dersom Lovdata senere publiserer offisiell seksjons-ELI:** `rettskilde_noder.offisiell_eli` (§2) fylles ut da, som et rent tillegg — `eid` endres ikke. Dette er den samme append-only-migreringsstrategien som §1.1 beskriver for URI-formatendringer generelt: en ekstern endring legger til informasjon, den omskriver ikke identitet som allerede er i bruk.

### 1.2.1 Canonical Identity vs. Source Identity — generelt prinsipp

Skillet mellom `eid` (kanonisk, ELI-forankret, endres aldri) og Lovdatas HTML-`id` (kildesystemets egen, kan endre seg) generaliseres til et navngitt, gjennomgående prinsipp for **alle** entiteter regel-IDE henter fra en ekstern kilde, ikke bare rettskilde-noder:

- **`canonical_id`** (i skjemaet: `eid`) — regel-IDEs egen, permanente identitet. Endres aldri etter opprettelse.

  [ENDRET, #495, 2026-11-25] Dette holder bare i den svake formen: en lagret eId skrives ikke om. Som påstand om varig identitet over versjoner er det feil. eId bygges i hver lagrede versjon av §-nummeret og løpenummeret til ledd og punkt, og den endres når en bestemmelse omnummereres eller parseren endres (docs/35 §2.1). Den er en intern adresse i én lagret versjon. En varig elementidentitet på tvers av versjoner finnes ikke ennå (#495, #509).
- **`source_id`** (i skjemaet: `kilde_id` + `kildesystem`) — identiteten i det systemet dataen kom fra (Lovdata i dag; Domstol.no for presedens, regjeringen.no for enkelte dokumenttyper senere). Kan endre seg uten at det påvirker `canonical_id`.

Dette er allerede anvendt for rettskilde-noder (§2); prinsippet gjelder tilsvarende når presedens (Domstol.no) eller andre eksterne kilder legges til senere byggesteg — `kilde_id`-kolonnen utvides da med et `kildesystem`-felt (se §2) i stedet for at hver entitetstype finner opp sitt eget mønster.

### 1.3 Fullt eksempel, bygget fra ekte tekst (§ 1-1 og § 1-3)

```xml
<chapter eId="kap-1">
  <num>Kapittel 1.</num>
  <heading>Alminnelige bestemmelser.</heading>

  <article eId="https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-1" kildeId="kapittel-1-paragraf-1">
    <num>§ 1-1</num>
    <heading>Lovens formål.</heading>
    <paragraph eId="https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-1/ledd-1" kildeId="kapittel-1-paragraf-1-ledd-1">
      <content>
        <p>Reguleringen av innførsel og omsetning av alkoholholdig drikk etter denne lov har som mål å
        begrense i størst mulig utstrekning de samfunnsmessige og individuelle skader som alkoholbruk
        kan innebære. Som et ledd i dette sikter loven på å begrense forbruket av alkoholholdige
        drikkevarer.</p>
      </content>
    </paragraph>
  </article>

  <article eId="https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-3" kildeId="kapittel-1-paragraf-3">
    <num>§ 1-3</num>
    <heading>Definisjoner</heading>
    <paragraph eId="https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-3/ledd-1" kildeId="kapittel-1-paragraf-3-ledd-1">
      <content>
        <p>I denne lov brukes alkoholholdig drikk som fellesbetegnelse på drikker som inneholder mer
        enn 2,5 volumprosent alkohol, likevel slik at aldersgrensebestemmelsen i
        <ref href="#https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-5">§ 1-5</ref> også får anvendelse på drikk mellom 0,7 og 2,5
        volumprosent alkohol.</p>
      </content>
    </paragraph>
    <paragraph eId="https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-3/ledd-2" kildeId="kapittel-1-paragraf-3-ledd-2">
      <content><p>I denne loven betyr:</p></content>
      <list>
        <point eId="https://lovdata.no/eli/lov/1989/06/02/27/nor/§1-3/ledd-2/punkt-1" kildeId="kapittel-1-paragraf-3-ledd-2-punkt-1">
          <content><p>alkoholfri drikk: drikk som inneholder under 0,7 volumprosent alkohol</p></content>
        </point>
        <!-- flere punkt … -->
      </list>
    </paragraph>
  </article>
</chapter>
```

`kildeId` er en regel-IDE-lokal attributt (samme mønster som `<proprietary>` i §1.1), ikke en del av AKN-standarden. `<ref href="#…/§1-5">` bevarer den interne kryssreferansen fra Lovdatas `<a href="lov/1989-06-02-27/§1-5">` — begrunnelsen for hvorfor hele loven importeres (ikke bare "relevante" kapitler) står i `06-veikart.md` byggesteg 1.

## 2. Databasetabeller

*Kolonnetyper er PostgreSQL-stil (`uuid`, `text`, `timestamptz`, `jsonb`) som arbeidsantagelse — databasevalget er ikke låst (`05-arkitektur-og-nfk.md` §1). Feltnavn er norske, i tråd med resten av modellen og `forklaringsmodell-api`s konvensjon.*

```sql
-- Rettskilden selv: metadata + kanonisk AKN-XML som autoritativ kilde
CREATE TABLE rettskilder (
  id                uuid PRIMARY KEY,
  doctype           text NOT NULL,        -- 'act' | 'doc' | 'judgment' | 'internal'
  kildetype         text NOT NULL,        -- 'Lov' | 'Forskrift' | 'Rundskriv' | 'Presedens' | 'Virksomhetsdokument'
  importrolle       text NOT NULL DEFAULT 'primaer',  -- 'primaer' | 'referanse' — §3.1 steg 6
  tittel            text NOT NULL,
  kortnavn          text,
  eli               text,                 -- f.eks. 'https://lovdata.no/eli/lov/1989/06/02/27/nor'
  akn_xml           text,                 -- NULL for referanse-stubber; NOT NULL for primaer-kilder og forfremmede stubber
  ikrafttredelse    date,
  konsolidert_dato  date,
  utgiver           text,                 -- f.eks. 'Lovdata' — NLOD 2.0-attribusjon, 05-arkitektur-og-nfk §1.1
  status            text NOT NULL,        -- 'Gjeldende' | 'Opphevet' | 'Utkast'
  versjon           int NOT NULL DEFAULT 1,
  entitetsstatus    text NOT NULL DEFAULT 'gjeldende',  -- felles basemetadata, 03-domenemodell §0
  erstatter_id      uuid REFERENCES rettskilder(id),
  gyldig_fra        date,
  gyldig_til        date,
  opprettet_av      text NOT NULL,
  opprettet_tidspunkt timestamptz NOT NULL DEFAULT now(),
  sist_endret_av    text,
  sist_endret_tidspunkt timestamptz,
  CHECK (importrolle IN ('primaer', 'referanse')),
  CHECK (importrolle = 'referanse' OR akn_xml IS NOT NULL)
);
-- Kun én 'gjeldende' rad per ELI av gangen (nye versjoner er nye rader, entitetsstatus skifter på den forrige)
CREATE UNIQUE INDEX ux_rettskilder_eli_gjeldende ON rettskilder(eli) WHERE entitetsstatus = 'gjeldende';

-- Materialisert projeksjon av AKN-treet for navigasjon/søk/tagging-join. Aldri autoritativ i seg selv —
-- regenereres synkront (samme transaksjon) fra rettskilder.akn_xml ved hver import/endring, aldri redigert direkte.
CREATE TABLE rettskilde_noder (
  id                uuid PRIMARY KEY,
  rettskilde_id     uuid NOT NULL REFERENCES rettskilder(id) ON DELETE CASCADE,
  eid               text NOT NULL,        -- canonical_id: kanonisk, ELI-forankret identitet, §1.2 — endres aldri
  kildesystem       text NOT NULL DEFAULT 'lovdata',  -- source_id-systemet, §1.2.1 — 'lovdata' i dag, 'domstol.no' m.fl. senere
  kilde_id          text NOT NULL,        -- source_id: opprinnelig id i kildesystemet — sporbarhet, ikke kanonisk (§1.2.1)
  offisiell_eli     text,                 -- nullable — fylles ut hvis/når Lovdata publiserer offisiell seksjons-ELI (§1.2), endrer ikke eid
  parent_node_id    uuid REFERENCES rettskilde_noder(id),
  node_type         text NOT NULL,        -- 'kapittel' | 'underinndeling' | 'paragraf' | 'ledd' | 'punkt'
  nummer            text,                 -- f.eks. '§ 1-1', 'Kapittel 1.'
  overskrift        text,
  tekst             text,                 -- kun for ledd/punkt-noder (bladtekst)
  tekst_hash        text,                 -- se §3.4 for presis definisjon
  opphevet          boolean NOT NULL DEFAULT false,  -- 2026-07-24: flyttet gjennom fra Lovdatas data-repealeddate (§3.2) -- fantes fra før i konverteringspipelinen/AKN-XML-en, men ble aldri lagret på noden selv før nå
  opphevet_dato     date,                 -- nullable -- kun satt når opphevet = true
  versjon           int NOT NULL DEFAULT 1,             -- 2026-07-25: node-nivå versjonering, kun i bruk for håndbok/rundskriv-noder (03-domenemodell.md §1.1.1) -- Lov/Forskrift-noder regenereres fortsatt synkront ved reimport og trenger ikke egen historikk
  entitetsstatus    text NOT NULL DEFAULT 'gjeldende',  -- samme mønster som rettskilder.entitetsstatus, replikert til nodenivå for håndbokens per-seksjon-versjonshistorikk
  erstatter_node_id uuid REFERENCES rettskilde_noder(id),  -- peker til FORRIGE versjon av denne noden (samme retning som rettskilder.erstatter_id)
  sorteringsrekkefolge int NOT NULL
);
-- 2026-07-25: endret fra en enkel UNIQUE(rettskilde_id, eid)-constraint til en partial index, filtrert
-- til 'gjeldende' -- samme mønster som ux_rettskilder_eli_gjeldende over. Nødvendig for node-versjonering
-- (håndbok-seksjoner): en redigert seksjon oppretter en NY rad med samme eid; den gamle raden får
-- entitetsstatus='erstattet' i stedet for å bli overskrevet, og må derfor kunne sameksistere med den nye
-- uten å kollidere på (rettskilde_id, eid). En vanlig UNIQUE-constraint ville gjort dette umulig.
CREATE UNIQUE INDEX ux_rettskilde_noder_eid_gjeldende ON rettskilde_noder(rettskilde_id, eid) WHERE entitetsstatus = 'gjeldende';
CREATE INDEX ix_rettskilde_noder_parent ON rettskilde_noder(parent_node_id);
CREATE INDEX ix_rettskilde_noder_tekst_fts ON rettskilde_noder USING gin(to_tsvector('norwegian', tekst));
CREATE INDEX ix_rettskilde_noder_eid_hash ON rettskilde_noder(eid, tekst_hash);  -- versjonssammenligning, §2.1

-- 1:1-utvidelse av rettskilde_noder for håndbok-kommentarseksjoner (03-domenemodell.md §1.1.1,
-- "Presisert 2026-07-26") -- dokumenttype/bindende er en egenskap PER KOMMENTAR-NODE, ikke per
-- håndbok, og kan derfor ikke ligge som alltid-NULL-kolonner på den delte rettskilde_noder-tabellen.
-- Implementert 2026-07-26 (HandbokForfatterTjeneste.cs).
CREATE TABLE handbok_kommentar_metadata (
  node_id           uuid PRIMARY KEY REFERENCES rettskilde_noder(id) ON DELETE CASCADE,
  dokumenttype      text NOT NULL,        -- 'kommentar' | 'retningslinje' | 'instruks' | 'handbok'
  bindende          boolean NOT NULL,     -- utledet av dokumenttype (kommentar=false, de tre andre=true) -- aldri satt fritt av klienten
  feste_niva        text NOT NULL,        -- 'kapittel' | 'bestemmelse' | 'ledd' | 'bokstav'
  status            text NOT NULL,        -- 'under_arbeid' | 'til_godkjenning' | 'publisert' | 'ma_revideres'
  revisjonsgrunn    text,                 -- nullable -- utfylt når status='ma_revideres'
  publisert         date,
  sist_faglig_endret date,
  underoverskrifter jsonb NOT NULL DEFAULT '[]',  -- {nummer, tittel, anker}[] -- tom i v1 (ikke i forfatter-UI-et ennå)
  marginord         text[] NOT NULL DEFAULT '{}',
  praksis           jsonb NOT NULL DEFAULT '[]'   -- alltid tom -- forutsetter Presedensregisteret, byggesteg 3, ikke bygget ennå
);

-- Interne kryssreferanser innenfor/på tvers av rettskilder (fra <ref href="#...">)
CREATE TABLE rettskilde_referanser (
  id                uuid PRIMARY KEY,
  fra_node_id       uuid NOT NULL REFERENCES rettskilde_noder(id) ON DELETE CASCADE,
  til_rettskilde_id uuid NOT NULL REFERENCES rettskilder(id),
  til_eid           text NOT NULL,        -- målnodens eid, kan være i en annen rettskilde
  UNIQUE (fra_node_id, til_rettskilde_id, til_eid)  -- forhindrer duplikatimport av samme referanse
);

-- Tekst-tag: kobler en tekstflate til begrep/vilkår/regel (03-domenemodell §1.2)
CREATE TABLE tekst_tagger (
  id                uuid PRIMARY KEY,
  rettskilde_id     uuid NOT NULL REFERENCES rettskilder(id) ON DELETE CASCADE,
  node_eid          text NOT NULL,        -- hvilken ledd/punkt-node taggen ligger i
  start_offset      int NOT NULL,
  end_offset        int NOT NULL,
  quote_prefix      text NOT NULL,        -- quoteSelector: kontekst før (W3C Web Annotation-mønster)
  quote_exact       text NOT NULL,        -- selve det taggede sitatet
  quote_suffix      text NOT NULL,        -- kontekst etter
  node_tekst_hash   text NOT NULL,        -- rettskilde_noder.tekst_hash på taggetidspunktet, §2.1
  kind              text NOT NULL,        -- 'begrep' | 'vilkar' | 'regel'
  ref_id            uuid,                 -- peker til begrep/vilkår/regelnode/unntak — nullable inntil byggesteg 2/4
  entitetsstatus    text NOT NULL DEFAULT 'gjeldende',
  opprettet_av      text NOT NULL,
  opprettet_tidspunkt timestamptz NOT NULL DEFAULT now(),
  UNIQUE (rettskilde_id, node_eid, start_offset, end_offset, kind, ref_id)
);
CREATE INDEX ix_tekst_tagger_node ON tekst_tagger(rettskilde_id, node_eid);

-- Proveniens (append-only, 03-domenemodell §1.14) — delt av alle entitetstyper, ikke bare rettskilder
CREATE TABLE proveniens (
  id                uuid PRIMARY KEY,
  entitet_type      text NOT NULL,        -- 'rettskilde' | 'begrep' | 'vilkar' | 'regelnode' | 'unntak' | …
  entitet_id        uuid NOT NULL,
  endret_av         text NOT NULL,
  dato              timestamptz NOT NULL DEFAULT now(),
  handling          text NOT NULL,        -- 'opprettet' | 'endret' | 'foreslatt_av_ai' | 'validert' | 'publisert' | 'arkivert'
  kilde_referanser  jsonb,
  ai_forslag_versjon text,
  godkjent_av       text
);
CREATE INDEX ix_proveniens_entitet ON proveniens(entitet_type, entitet_id);
```

`rettskilder.akn_xml` og `rettskilde_noder` er bevisst redundante, og regenereres synkront i samme transaksjon (Vedlegg A.5).

### 2.1 Versjonering: dokumentnivå, ikke nodenivå

Versjonering skjer på hele `rettskilder`-dokumentet, ikke per node — bekreftet empirisk (Vedlegg A.6): en ny konsolidert versjon er en helt ny `rettskilder`-rad (`erstatter_id`-kjeden, `03-domenemodell.md` §0) med et helt nytt sett `rettskilde_noder`-rader, aldri en inkrementell oppdatering.

**Mekanisme for at tagger overlever en ny versjon:** hver node har en `tekst_hash` (§3.4); hver tag lagrer `node_tekst_hash` fra da den ble opprettet.

- Ved import av en ny rettskilde-versjon: for hver ny node, slå opp forrige versjons node med samme `eid`. Uendret `tekst_hash` → paragrafen er ordrett uendret → tagger forblir gyldige, koblet til den nye `rettskilde_id`.
- Endret `tekst_hash` (eller noden borte) → taggen flagges for manuell gjennomgang.

Dette krever ingen egen nodeversjonstabell.

**Presisert 2026-07-25 — gjelder kun Lovdata-importert innhold (Lov/Forskrift).** For håndbok/rundskriv (`03-domenemodell.md` §1.1.1) stemmer ikke lenger "ingen egen nodeversjonstabell": Helsedirektoratets *"Se tidligere versjoner"* er per kommentar-seksjon, ikke bare per håndbok som helhet, og en jurist som redigerer én seksjon skal ikke tvinge en ny versjon av hele håndboken. Løsningen er likevel ikke en egen tabell, men de samme feltene (`versjon`/`entitetsstatus`/`erstatter_node_id`) replikert fra `rettskilder` ned til `rettskilde_noder` (§2 over) — brukt kun av håndbok-noder, ikke av Lov/Forskrift-noder (som fortsatt regenereres synkront ved reimport, uendret av dette).

### 2.2 Forfatterflyt for håndbok/rundskriv (skisse, ikke implementert)

I motsetning til Lov/Forskrift (parset fra Lovdata-HTML via `LovdataKonverterer` + persistert av `RettskildeImportTjeneste`, som er formet helt rundt et ferdig `KonverteringResultat`) har en håndbok ingen importpipeline — den forfattes direkte i verktøyet. Foreslått ny tjeneste, arbeidstittel `HandbokForfatterTjeneste`:

- `OpprettHandbokAsync(tittel, virksomhetId, erBindende, opprettetAv)` — oppretter selve `rettskilder`-raden (`kildetype='Rundskriv'`, `doctype='doc'`, `status='Utkast'` inntil publisert).
- `OpprettKapittelNodeAsync(rettskildeId, parentNodeId?, nummer, overskrift, opprettetAv)` — kapittel/underinndeling, samme `RettskildeNodeEntitet` som i dag.
- `OpprettKommentarNodeAsync(rettskildeId, parentNodeId, nummer, overskrift, tekst, opprettetAv)` — en kommentar-seksjon (paragraf/ledd/punkt-nivå). Ved redigering av en EKSISTERENDE seksjon: oppretter en ny node-rad (`versjon++`, `erstatter_node_id` peker til forrige), setter forrige rads `entitetsstatus='erstattet'` — aldri en in-place-oppdatering (§2.1).
- `KobleLovreferanseAsync(nodeId, tilRettskildeId, tilEid)` / `FjernLovreferanseAsync(...)` — oppretter/fjerner en `RettskildeReferanseEntitet`-rad, samme mekanisme som interne/eksterne Lovdata-kryssreferanser bruker i dag.

`NyProveniensrad`-mønsteret i `RettskildeImportTjeneste.cs` (privat hjelpemetode i dag) bør trekkes ut til en delt intern hjelper når to tjenester begynner å bruke det, i stedet for å dupliseres inn i `HandbokForfatterTjeneste`.

## 3. Konverteringspipeline (Lovdata-HTML → AKN)

Transformasjonen fra Lovdata-kildet innhold til AKN skal være **referansielt transparent**: samme kilde-HTML skal alltid gi bit-identisk AKN-innhold (samme `<body>`, `FRBRWork`, `FRBRExpression`) — med ett unntak, `FRBRManifestation/FRBRdate[@name='regel-ide-import']` (§1.1), som legitimt varierer med *når* importen kjørte, ikke med innholdet som importeres. Referansiell transparens i den innholdsbærende delen er det som gjør parseren testbar, diff-bar, signerbar og cache-bar (Vedlegg A.8). AI-assistert konvertering er forbeholdt opplastede, ustrukturerte dokumenter (rundskriv, virksomhetsdokument, AK-3.3.6/3.3.7) — der finnes ingen strukturell ekvivalent til Lovdatas `data-lovdata-URL` å bygge på, og ingen autoritativ rettskilde skal noensinne produseres av en LLM.

### 3.1 Steg (Lovdata-kildet import)

1. **Hent** — `GET api.lovdata.no/…` (når API-nøkkel er registrert) eller les fra allerede hentet fil (`data/kilder/raw-lovdata/`, midlertidig for byggesteg 1).
2. **Dekod** `cp1252` → UTF-8 (`data/kilder/README.md`).
3. **Parse HTML til DOM** med et HTML-parserbibliotek — dokumentet er nøstet og inneholder uregelmessig innhold (fotnoter, `changesToParent`).
4. **Ekstraher dokumentmetadata** fra `<header class="documentHeader">` → `rettskilder`-rad + FRBR-blokk (§1.1).
5. **Vandre `<main class="documentBody">`** — for hver node: bygg `eid` fra ELI-roten + §-nummer/ledd-/punkt-indeks (§1.2), sett `kilde_id` fra elementets Lovdata-`id`, beregn `tekst_hash` (§3.4) for ledd/punkt-noder:
   - `<section class="section">` → `node_type='kapittel'`.
   - `<article class="legalArticle">` → `node_type='paragraf'`, `nummer` fra `legalArticleValue`, `overskrift` fra `legalArticleTitle`.
   - Nøstet `<article class="legalP">` → `node_type='ledd'`, `tekst` = tekstinnhold med `<a href="lov/…">` bevart som markører for steg 6.
   - `<li><article class="listArticle">` → `node_type='punkt'`.
   - Tekst etter en `<ul>`/`<ol>` i et ledd/punkt → `node_type='avslutning'` (§1.2, issue #361).
   - `<article class="changesToParent">` → skriv en `proveniens`-rad (`handling='endret'`), ikke en tekstnode.
6. **Kryssreferanser** — for hver `<a href="lov/…">`/`<a href="forskrift/…">` i selve løpeteksten (ikke header-metadata som «Endrer»/EØS-henvisninger, jf. Vedlegg A.7):
   - Samme rettskilde → intern referanse, `til_eid` i samme dokument.
   - Annen rettskilde, allerede i biblioteket → `rettskilde_referanser`-rad.
   - Annen rettskilde, ikke i biblioteket → opprett en referanse-stub (`importrolle='referanse'`, `akn_xml=null`, kun metadata) → `rettskilde_referanser`-rad. Stubben følges ikke videre (ett hopp, ikke transitivt). En stub kan forfremmes til `importrolle='primaer'` som egen handling, som trigger full henting (steg 1–5).
7. **Generer kanonisk AKN-XML** og skriv `rettskilder.akn_xml`.
8. **Skriv `rettskilde_noder`** i samme transaksjon som steg 7.
9. **Status:** `utkast`.
10. **Menneskelig verifisering** (jurist/fagansvarlig, `03-domenemodell.md` §3.2): sammenlign generert AKN mot kildeteksten side-ved-side (AK-3.3.6) for å fange parserfeil. Godkjent → `gjeldende`.

### 3.1.1 Forhåndsimporterte infrastrukturlover

Ett-hopps referanse-stub (steg 6) er hovedregelen, men noen lover brukes på tvers av så godt som alle andre — **forvaltningsloven, offentleglova, personopplysningsloven og kommuneloven** er kandidater — og forhåndsimporteres derfor fullt ut som `importrolle='primaer'` uansett hvilket testcase byggesteg 1 starter med, i stedet for å vente på at et testcase tilfeldigvis refererer dem inn som stub. Begrunnelsen er ikke teknisk (stub-mekanismen håndterer dem fint) — den er at brukerne kommer til å slå opp i disse lovene svært ofte, og det er bedre å ha dem fullt tilgjengelige fra start. Nøyaktig hvilke lover som kvalifiserer som "infrastrukturlov" og deres eksakte ELI-referanser bekreftes før implementasjon, ikke antatt fra denne listen alene.

### 3.1.2 Norsk Lovtidend avd. I som kilde (issue #395, 2026-10-23)

**Kilde.** `api.lovdata.no/v1/publicData/get/lovtidend-avd1-2001-2025.tar.bz2` (69 MB, 38 182 dokumenter) og `…/lovtidend-avd1-2026.tar.bz2`
(1 131 dokumenter), verifisert mot `publicData/list` 2026-10-23. NLOD 2.0. Avd. II (lokale forskrifter) er ikke med. Delegeringsbasen
(DEL) finnes ikke som eget åpent datasett; den gjeldende delen ligger i «gjeldende sentrale forskrifter» (1 424 dokumenter med `dokid`
`DEL/…` i korpuset, blant dem FOR-2004-10-01-1304).

**Samme vei som gjeldende-uttrekket.** `LovdataBulkHenter.HentLovtidendDokumenterAsync` leser arkivene med samme kode (typen avledes nå av
filnavnprefikset `nl`/`sf`), `LovdataKonverterer` parser dem (samme noder, eId og AKN), og `RettskildeImportTjeneste` lagrer dem. Hodet tas
vare på som før: `basedOn` → `rettskilde_hjemler`, `changesToDocuments` → `rettskilde_endringer`, departement, datoer og
`miscInformation`. Én parserendring: i Lovtidend er `basedOn`/`changesToDocuments` ren tekst i lista (`<li>lov/1814-05-17/§12</li>`), ikke
lenker; teksten har href-formen og tolkes av samme `LovdataHrefTolker`.

**Kildeform.** `rettskilder.kildeform` = `konsolidert` | `kunngjort` | NULL, avledet av `dokid`-prefikset (`LTI/` → kunngjort;
`NL/`, `SF/`, `DEL/`, `INS/`, `STV/` → konsolidert). Migrasjonen `Organiseringskilder` fyller den der `dokid` finnes; resten fylles ved neste
resynk.

**Markør for rene endringsvedtak [Johanns avgjørelse 6, 2026-10-23].** Valgt som egen kolonne på rettskilden
(`rent_endringsvedtak boolean`, `rent_endringsvedtak_grunnlag text`), ikke som disposisjonstype eller kildeform: kildeform sier hvilken
tekst vi har (konsolidert/kunngjort), disposisjonstypene er Johanns lukkede liste, og «rent endringsvedtak» er en egenskap ved dokumentet
som sveipene skal lese uten å tolke tittelen på nytt. Regelen (`DisposisjonstypeTjeneste`): `changesToDocuments` har minst ett mål, tittelen
har endringsform, og ingen organiseringstype. NULL = ikke markert.

**[ENDRET, #446, prosjekteierens avgjørelse 2026-11-25] Vedtaksform og ikraftstatus.** Kolonnene `rettskilder.vedtaksform` (seks klasser),
`vedtaksform_grunnlag`, `vedtaksform_kunnskapsstatus`, `vedtaksform_regelversjon`, `ikraft_status` og `ikraft_status_grunnlag`, og
`rettskilde_noder.endringsrolle` (migrasjonen `VedtaksformOgIkraftstatus`). Regelen leser Lovdatas rå HTML ledd for ledd (`Vedtaksform`,
`VedtaksformTjeneste`, `POST /api/rettskilder/vedtaksform/klassifiser`). `rent_endringsvedtak` beholder navnet, men betyr «uttømt virkning» og
avledes av vedtaksformen og ikraftstatusen (#446 PR 2, `VedtaksformTjeneste`). Se docs/33 §5.22.

**Utvalg [LÅST, #395].** `POST /api/lovdata/lovtidend-import[?skriv=true]` (`LovtidendImportTjeneste`) importerer bare dokumenter der
tittelen gir en organiseringstype (`Disposisjonstyper.Organiseringstyper`) og ELI-en (dokumenttype + dato + nummer) ikke finnes som
primærkilde. En referanse-stub forfremmes. Ikrafttredelser holdes utenfor.

**Målt 2026-10-23 (lokal base):** 39 313 dokumenter i arkivene; 1 689 organiseringsvedtak etter de endelige tittelreglene; 1 681 av dem finnes
i korpuset etter importen; 809 importert (663 nye, 146 forfremmede stubber); 8 feilet i parseren (Lovtidend-spesifikke `gazettenote`,
`leddfortsettelse` direkte i et kapittel, et `Endrer`-mål med paragraf) og står i rapporten. 66 av de importerte gir ikke lenger en
organiseringstype etter juristrundens strammere regler (stort sett følgeendringer «som følge av omorganiseringen»); de ble stående.


### 3.1.3 Avsnitt med liste i et vedlegg, og ny konvertering av én kilde (issue #397, 2026-10-26)

**Parserendring.** Et `defaultP`-avsnitt direkte under et kapittel er fortsatt en merknad (GDPR-fortalen), **unntatt** når det står i et
vedlegg (seksjonen eller en seksjon over har `data-name="vedlegg…"` eller en overskrift som begynner med «Vedlegg») og har en ikke-tom
liste. Da blir avsnittet et ledd (innledningen, syntetisk kilde-id `<kapittel-id>-avsnitt-N`) med punktene under, som i paragraf-tilfellet
(FOR-2001-03-09-439 § 4). Lovlistene i omorganiseringsvedtakene 2002, 2014, 2018, 2019, 2020 og 2024 sto slik og ble borte.
Målt 2026-10-26 i korpuset: 91 dokumenter (712 avsnitt) får nye noder. Uten vedleggsgrensen ville det vært 325 dokumenter (1 429 avsnitt);
resten er ikke vurdert og er ikke med. De 91 får ny versjon ved neste resynk (AKN endres), som ved #361. Bare nye eId-er: i de fem vedtakene
som er konvertert på nytt, forsvant og endret ingen eksisterende eId.

**Ny konvertering av én kilde.** `POST /api/rettskilder/{id}/konverter-paa-nytt[?skriv=true]` (`RettskildeKonverterPaaNyttTjeneste`)
konverterer den LAGREDE kilde-HTML-en med dagens parser. Tørrkjøring viser eId-er som kommer til, forsvinner eller får ny tekst; med
`skriv=true` importeres den som ved en resynk (ny versjon når AKN endres, ellers `Uendret`), og den nye versjonen klassifiseres med
disposisjonstyper med en gang. [Kjent hull, gjelder også resynken] En ny versjon fra resynken klassifiseres ikke automatisk, og livsløpet
finner vedtakene gjennom disposisjonstypene.

### 3.1.4 Samlekjøringen (issue #508 PR 3, prosjekteierens avgjørelse 2026-11-27)

`POST /api/rettskilder/samlekonvertering[?skriv=true][&antall=N]` (`SamlekonverteringTjeneste`) konverterer den lagrede kilde-HTML-en til
alle gjeldende Lovdata-kilder, lover før forskrifter, og importerer dem som «konverter på nytt» gjør. Tørrkjøring er standard.
- **Ny versjon** når AKN endres (#361, #397, underledd). Koblingene håndteres som ved en resynk (§2.1, docs/35 §2.2): tagger flyttes etter
  sitatet, strukturkanter, bindinger og funn flagges når deltreet er endret. Faglig vurderte kanter som ikke flagges, blir stående på den
  gamle versjonen og listes; maskinell flytting hører til #509.
- **Innfylling (alternativ B):** uten ny versjon fylles `nummer` og `nummer_kilde` inn på lagrede noder der eId og tekst-hash er uendret,
  fra versjonens egen lagrede HTML, med gammel og ny verdi i `konverteringslogg` og en proveniensrad per kilde. Alle andre Lovdata-ledd og
  -punkt får `nummer_kilde = lopenummer`.
- **Dokumentpekere:** hjemler og løpetekstreferanser til en erstattet versjon pekes om til gjeldende versjon av samme verk bare når eId-en
  finnes i begge og deltreet (eId, overskrift, hash) er likt; ellers listes de. Hjemler med presisering løses på nytt via `nummer`
  (`PresiseringOppslag`). Alt logges i `konverteringslogg`.
- **Rapporten** gir tall per utfall, feilede kilder, pekere, presiseringer, gjennomgangslisten (overskriftsunntaket og punktlister i
  løpende tekst) og koblingsrapporten per tabell.
- **Idempotent:** en kilde som alt er konvertert, gir «Uendret», og innfyllingen finner ingenting. Hver kilde har egne transaksjoner, så en
  avbrutt kjøring kan startes på nytt. Tilbakerulling: pg_dump før kjøringen; endringene på stedet kan også rulles tilbake fra loggen.
- **Etterkjøringer**, først tørt og så med skriving: hjemmelsstatus, funnreglene (utgått aktør, hjemmel opphevet), statsråd, regjeringen,
  norge-staten, vedtaksform, hjemmelvalideringen (kildefeil), og `konvertering-508-eid.py` for fasit og KI-utdata.
- **Mot den delte basen** bare etter pg_dump og prosjekteierens godkjenning, og ikke før demoen av barnehageloven (føring 2026-12-02).

### 3.2 Kjente vanskelige tilfeller

Funnet i den ekte teksten, ikke antatt:

- **`(Opphevet)`-paragrafer** (f.eks. § 1-12, § 1-13, § 3-5, § 3-6, § 5-1, § 8-7, § 8-10 i alkoholloven) har ingen `legalP`-innhold. **Regel, uten unntak: en opphevet paragraf skal alltid produsere en node — aldri hoppes over.** En opphevet bestemmelse er fortsatt del av rettshistorien, og referanser til den (interne eller fra andre dokumenter) skal forbli løsbare. Parseren skal representere den som et gyldig, tomt `<article>`, markert opphevet med AKNs temporal-attributter (`end` uten `start`, Vedlegg A.9). Er den nøyaktige attributtkombinasjonen usikker i en gitt sak, skal parseren likevel produsere `<article>`-noden med opphevelsen markert i `<proprietary>` (regel-IDEs egen `opphevet`-flagg) som reserveløsning — riktig AKN-idiomatikk (§6 punkt 4) påvirker hvor godt dokumentet samspiller med andre AKN-verktøy, ikke om referanser forblir stabile.
- **Fotnoter** (`footnote`/`footnotereference`/`footnotes`-klasser) modelleres som egen AKN `<authorialNote>`, atskilt fra hovedteksten.
- **Romertall-underinndelinger** (f.eks. kapittel 3s "I.", "II.", "III." mellom paragrafer, uten egne `<section>`) modelleres som egen strukturenhet: **`<hcontainer>` (låst)**, ikke `<subchapter>` — romertallsgrupperinger i norske lover er ofte redaksjonelle, ikke nødvendigvis et selvstendig juridisk hierarkinivå, og et generisk containerelement påstår ikke mer semantikk enn det som faktisk er verifisert (Vedlegg A.10). Migrering til `<subchapter>` er mulig senere dersom AKN-miljøet viser seg å forvente det; motsatt vei er vanskeligere.

### 3.3 Feilhåndtering

- Hele importen (steg 1–9) kjøres i én transaksjon. Enhver feil — ugyldig HTML, manglende påkrevd metadata (ELI, tittel, kildetype), parserunntak — ruller hele transaksjonen tilbake. Ingen delvis importert rettskilde skal kunne stå igjen i `utkast`-tilstand.
- Feil logges med nok kontekst (hvilket element, tegnposisjon i kildefilen) til manuell diagnose.
- Import gjenforsøkes manuelt, ikke automatisk.
- Manglende påkrevde felt gir en feilet import — ingen gjettede fallback-verdier.

### 3.4 tekst_hash — presis definisjon

`tekst_hash = SHA-256(normalisert(tekst))`, der normalisering er, i rekkefølge:

1. HTML-tagger fjernes, med unntak av interne `<a href="lov/…">`-referanser, som erstattes med sin synlige tekst (selve §-henvisningen, f.eks. "§ 1-5") — en endring i referansens *mål* skal ikke endre hash for teksten den står i.
2. Unicode NFC-normalisering.
3. Alt whitespace (mellomrom, linjeskift, tab) kollapses til ett enkelt mellomrom, trimmet i start og slutt.

Dette holder hashen stabil på tvers av kosmetiske formateringsvarianter fra Lovdata så lenge ordlyden er uendret, og forhindrer falske "endret"-flagg på tagger (§2.1).

## 4. Ikke-funksjonelle krav for byggesteg 1

Konkrete mål for pilotskala (Testkommunen, ett testcase) — foreslått, ikke bekreftet av produkteier, basert på de faktiske dokumentstørrelsene hentet (alkoholloven 165 KB / alkoholforskriften 117 KB HTML, ikke gjettet).

| Krav | Mål |
|---|---|
| Antall rettskilder i biblioteket | Noen hundre, inkl. referanse-stubber — realistisk 10–20 primærkilder + 50–100 stubber for testcaset |
| Størrelse per dokument (AKN-XML) | Opp til noen MB uten spesialtilpasning |
| Importtid, enkeltdokument | Innen 10 sekunder for et dokument på denne størrelsen |
| Responstid, tre-navigasjon/nodeoppslag | Innen 1 sekund |
| Samtidige brukere | Ikke dimensjonert for skala i byggesteg 1 — tverrfaglig team, noen få samtidige brukere, jf. optimistic concurrency i `05-arkitektur-og-nfk.md` §2 |
| Minnebruk | Ingen streaming-arkitektur nødvendig gitt dokumentstørrelsene over |

## 5. Hva som er ute av scope for dette designet

- Faktisk parser-/serialiseringskode.
- API-nøkkel-registrering hos Lovdata for de strukturerte endepunktene (`05-arkitektur-og-nfk.md` §1.1) — bulk-filene dekker byggesteg 1s behov i mellomtiden.
- Frontend — se innledningen.

## 6. Til ekstern kvalitetssikring — status etter tre runder

Alle arkitekturvalg som kan besluttes uavhengig av eksterne standarder er nå låst. To punkter gjenstår genuint åpne, fordi de omhandler fakta om eksterne standarder/systemer utenfor regel-IDEs kontroll:

1. **Offisiell seksjons-ELI, hvis/når den finnes.** Regel-IDEs egen eId-konvensjon (§1.2) er låst og fungerer uavhengig av dette — punktet er kun relevant for en fremtidig `offisiell_eli`-mapping (§2), ikke blokkerende. Bekreft, når det er praktisk mulig: publiserer Lovdata seksjonsnivå-ELI konsekvent, og i så fall nøyaktig format for sammensatte paragrafnumre (`§1-7b`)?
2. **Nøyaktig AKN-attributtkombinasjon for opphevede bestemmelser.** Regelen "aldri hopp over en opphevet paragraf" (§3.2) og reserveløsningen (regel-IDE-egen `<proprietary>`-markering) er låst og fungerer uavhengig av dette — punktet påvirker kun hvor AKN-idiomatisk representasjonen er, ikke om systemet fungerer. Bekreft riktig `start`/`end`/`status`-konvensjon når AKN-kompetent hold er tilgjengelig.

**Avklart i denne runden (tidligere åpne punkter, nå arkitekturbeslutninger):**
- Romertall-underinndelinger: `<hcontainer>`, ikke `<subchapter>` (§3.2).
- Ekstern kryssreferanse: ett hopp, aldri transitivt (§3.1 steg 6) — **pluss** et definert unntak: sentrale infrastrukturlover forhåndsimporteres fullt som `primaer` uansett testcase (§3.1.1).
- Deterministisk/AI-skillelinjen: skjerpet til et eksplisitt krav om referansiell transparens (§3).
- Canonical Identity vs. Source Identity er gjort til et navngitt, generelt prinsipp (§1.2.1), ikke bare et engangsvalg for rettskilde-noder.

**Tidligere avklart, uendret:** redundans XML + node-tabell (synkron regenerering), dokumentnivå-versjonering + `tekst_hash`.

---

## Vedlegg A: Designbegrunnelser

*Samlet her for å holde hoveddokumentet konsist og skannbart — hver seksjon over peker til det aktuelle punktet i stedet for å gjenta resonnementet.*

**A.1 — FRBRauthor kildetype-avhengig.** Stortinget vedtar en lov; departementet er ansvarlig for oppfølging/forslag, ikke lovgivning. En forskrift derimot gis ofte av departementet (eller Kongen i statsråd) under delegert hjemmel, så der er departementet riktig `FRBRauthor`. Én universell regel ville vært feil for den ene eller den andre kildetypen.

**A.2 — Konsolideringsdato ≠ importdato.** Uten eksplisitt skille kunne de to lett bli forvekslet eller satt til samme verdi ved en feiltakelse, og dermed skjule *når loven faktisk sist ble endret* bak *når vi tilfeldigvis hentet den*.

**A.3 — ELI fremfor Lovdatas HTML-id.** Lovdatas HTML-`id` er en implementasjonsdetalj ved rendring av nettsiden deres; endrer Lovdata malen sin, endrer den seg, med brutte referanser som konsekvens. Å finne opp et eget regel-IDE-identifikatorrom løser ikke problemet, bare flytter det. ELI er allerede en ekstern, EU-forankret standard som `digital-rettsstat` selv peker på som ryggraden for Kildelaget, og som Lovdata publiserer parallelt med HTML-siden sin — å forankre i den kobler oss fra Lovdatas renderingsdetaljer uten å oppfinne noe nytt.

**A.4 — `kilde_id` beholdes separat.** Lovdatas HTML-id er fortsatt nyttig for sporbarhet tilbake til nøyaktig hvilket element i kildefilen en node ble parset fra — det forkastes ikke, det degraderes fra kanonisk identitet til proveniensfelt.

**A.5 — Synkron regenerering av `rettskilde_noder`.** Node-tabellen er en projeksjon for ytelse (unngå XML-parsing på hvert navigasjons-/søkekall). Lat/asynkron regenerering ble vurdert og forkastet: konsistens er viktigere enn noen få millisekunder spart ved import, og et konsistensvindu her har ingen motsvarende gevinst.

**A.6 — Versjonering på dokumentnivå.** Lovdata-headeren har ett `lastChangeInForce`-felt for *hele* loven, ikke separate endringstidspunkt per paragraf — en norsk lov republiseres som ett helt, konsolidert dokument ved endring, ikke inkrementelt. `digital-rettsstat/docs/07-standarder-og-sporbarhetskjeden.md` beskriver samme "point-in-time"-modell fra Storbritannia. En egen nodenivå-versjonshistorikk ville løst et problem som ikke finnes i kildedataen.

**A.7 — Ett-hopps referanse-stub, ikke transitiv import.** Å følge referanser-av-referanser uten grense ville betydd at én lovimport i verste fall drar med seg store deler av lovverket (alkoholloven → forvaltningsloven → dens referanser → …). Header-metadata («Endrer», EØS-henvisninger) er lovhistorikk, ikke normativt innhold loven faktisk bruker, og trigger derfor ikke import.

**A.8 — Lovdata-konvertering er deterministisk, ikke LLM-basert.** Strukturen (`section`/`legalArticle`/`legalP`/`data-lovdata-URL`) er allerede fullt maskinlesbar. En LLM ville tilført ikke-determinisme til noe en ren HTML-parser løser presist. LLM-bruk er forbeholdt opplastede, ustrukturerte dokumenter, der det faktisk finnes en tolkningsoppgave.

**A.9 — AKNs `start`/`end`-mekanisme for opphevelser.** En regel-IDE-oppfunnet `status="opphevet"`-attributt ville dupliserte noe AKN-standarden allerede løser (temporal-gruppens `start`/`end`-attributter), og gjort dokumentene mindre gjenkjennelige for andre AKN-baserte verktøy.

**A.10 — Romertall-underinndelinger som egen strukturenhet.** En gruppe paragrafer under et romertall (kapittel 3s "I."/"II."/"III.") er reell dokumentstruktur, ikke pynt — å gjemme dem i et overskriftsfelt på artikkelnivå ville tapt informasjon om hvilke paragrafer som faktisk hører sammen.

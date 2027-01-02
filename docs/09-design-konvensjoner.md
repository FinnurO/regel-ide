# Designkonvensjoner (Designsystemet i praksis)

> **[LÅST — 2026-08-22]** Detaljert spesifikasjon fra Johann, verifisert mot faktisk installerte
> pakkeversjoner (`package.json`: `@digdir/designsystemet-css`/`-react` `^1.18.0`,
> `-theme` `^1.11.0` — stemmer eksakt). Dette er nå den AUTORITATIVE kilden for eksakte
> farge-/mål-/typografiverdier — §§1-8 under er fortsatt gyldige for MØNSTRE (hvilken komponent, hvor
> tokens brukes), men eksakte hex/px-verdier her vinner ved motstrid.

## 0. Eksakt spesifikasjon (målt mot en kjørende instans, tema "Digdir")

**Typografi**: Inter (UI/løpetekst); IBM Plex Mono kun for kode/eId/organisasjonsnummer-aktig tekst.
Brødtekst/paragraf 18px/400/line-height 27px. Sideheading (H1, "lg") 36px/500/line-height 46.8px.
Underheadinger typisk 21–24px/500 (RETTET 2026-08-22, frontend-design-audit: stod tidligere "600" —
`--ds-heading-{xs,sm}-font-weight` er 500 i installert `digdir.css`, IKKE 600, for ALLE headingstørrelser
2xs→2xl; 600 finnes kun som `--ds-font-weight-semibold` for enkeltkomponenter som `Label`/`Table`-header,
ikke for `Heading`). Småtekst/meta (tags, hjelpetekst) 14px.

**Farger (lys tema)**: nøytral tekst `#1F2C3D` (standard)/`#545E6B` (dempet); nøytral
bakgrunn/overflate `#FFFFFF`, hover `#D8DADD`, tint `#E7E9EA`; nøytral kant `#B8BCC1` (subtil)/
`#717A84` (standard); aksent base `#0062BA`, tekst `#002C54`, tint-bakgrunn `#DDEAF6`, subtil kant
`#99C0E3`; info tekst `#042D4D`, tint `#DCEBF6`, sterk kant `#0860A3`; success tekst `#023409`;
warning tekst `#3C2807`, base `#EA9B1B`; danger tekst `#590D0D`, kant `#CE4D4D`.

**Mellomrom og form**: hjørner 2px (liten)/4px (standard — knapper/inputs/kort)/8px (stor)/
full-pill (tags). Standard inputs/knapper: høyde 48px, padding ~8–12px vertikalt/12–16px
horisontalt. Tabellrader: padding 8px/12px, bunnkant 1–2px aksent-subtil. Fast venstremeny: 260px
bred, 16px innvendig padding, hvit bakgrunn, høyre kantlinje 1px `#B8BCC1`. Toppfelt: padding
12px/24px, bunnkant 1px `#B8BCC1`, kun identitetsbrikke høyre-justert. Hovedinnhold: padding 24px,
maks-bredde 1100px (IKKE fullbredde-design).

**Komponent-vokabular** — kun disse (ekte, tilgjengelige komponenter): `Button`, `Field`,
`Fieldset`, `Heading`, `Label`, `Link`, `Paragraph`, `Select`, `Combobox`, `Table`, `Tag`,
`Textarea`, `Textfield`, `Tabs`, `ToggleGroup`, `Checkbox`, `Radio`, `Switch`, `Dropdown`, `Card`,
`Badge`, `Chip`, `Breadcrumbs`, `Dialog`, `Popover`, `Tooltip`, `Details`, `Divider`,
`ErrorSummary`, `ValidationMessage`, `Search`, `Pagination`, `Skeleton`, `Spinner`, `Avatar`,
`List`, `Alert`, `EXPERIMENTAL_Suggestion` (importert som `Suggestion`, se §10). De første 12
(Button→Checkbox) er alt som faktisk er brukt i dag, PLUSS `Combobox` og `Pagination` (tatt i bruk
2026-08-22, branch `paginering` — se §9) og `Suggestion` (tatt i bruk 2026-08-27 — se §10) — resten
finnes i biblioteket men er ALDRI brukt ennå; bruk dem der de løser et reelt problem (se kjente
UX-mangler under), ikke utenfor denne listen.

**Kjente UX-mangler å adressere** (ikke bare pynte på): ingen brødsmulesti — hver side finner på sin
egen «← Tilbake»-lenke eller har ingen; ingen delt visning av valideringsfeil per felt, kun én
global feilbanner nederst i formen; «Laster …» som ren tekst overalt, ingen skeleton/spinner;
sidemenyen ER nå gruppert (løst siden dette punktet først ble skrevet, se §3).

**Kildegrunnlag ved motstrid**: designsystemet.no / Storybook (storybook.designsystemet.no, ekte
rendret DOM, mest pålitelig for eksakt utseende) / github.com/digdir/designsystemet — MERK: velg
temaet "Digdir" spesifikt der, andre offentlige temaer har egen palett. Disse kildene vinner over
denne filen ved en reell versjonsforskjell — de målte verdiene over er fra 1.18.0/1.11.0, ikke
nødvendigvis en nyere versjon.

Kap. 6 i [`02-produktkrav.md`](02-produktkrav.md) sier at Designsystemet er bindende og at vi ikke skal
gjette tokennavn. Dette dokumentet er den konkrete oppskriften vi faktisk fulgte da vi bygde GUI-et for
byggesteg 1 (`src/RegelIde.Web`) — slik at neste skjerm bygges likt uten at vi må diskutere det på nytt.

## 1. Oppsett (må gjøres én gang, i appens rot)

`src/RegelIde.Web/index.html` og `src/main.tsx`:

```html
<!-- index.html -->
<link rel="preconnect" href="https://rsms.me/" />
<link rel="stylesheet" href="https://rsms.me/inter/inter.css" />
<body data-color-scheme="light" data-size="md">
```

```ts
// main.tsx
import '@digdir/designsystemet-css';
import '@digdir/designsystemet-theme/digdir.css';
```

- **`data-color-scheme` og `data-size` må stå på et forfedre-element** (vi bruker `<body>`) — uten dem
  faller alt tilbake til nettleserens standardstyling, selv om CSS-en laster helt fint. Dette er den
  vanligste feilen å gjøre først.
- **Inter-fonten følger ikke med** i `designsystemet-css`/`-theme` (bevisst valg fra Digdir — se pakkenes
  `package.json`, ingen `@font-face` noe sted). Uten en egen fontkilde faller `font-family: Inter` tilbake
  til systemfont, som ser feil ut selv når alt annet er riktig satt opp. Vi bruker rsms.me (Inters
  offisielle CDN) i dev; for prod bør dette selvhostes (`.woff2` + egen `@font-face`) for å unngå en
  ekstern avhengighet.
- Sett aldri `font-family` manuelt på `body` eller komponenter — la det arve `--ds-font-family` fra temaet.

## 2. Bakgrunn — to-flate-mønsteret

Sidepanel og hovedinnhold ligger begge på `--ds-color-neutral-background-default` (hvit). De skilles med
en **1px `--ds-color-neutral-border-subtle`-strek**, ikke med farge — se `.sidebar` i
`src/RegelIde.Web/src/index.css`. (Alternativ hvis man vil ha mer visuell struktur: gi hovedinnholdet
`--ds-color-neutral-background-tinted` og la kort/paneler stå hvite oppå — ikke gjort her ennå.)

## 3. Navigasjonsmønster (venstre sidemeny)

Nav-elementer er lenker, ikke knapper:

| Tilstand | Bakgrunn | Tekst | Venstre kant | Font-vekt |
|---|---|---|---|---|
| Hvile | transparent | `--ds-color-neutral-text-default` | 3px transparent | 400 |
| Hover | `--ds-color-neutral-surface-hover` | (uendret) | — | — |
| Aktiv (gjeldende side) | `--ds-color-accent-surface-tinted` | `--ds-color-accent-text-default` | 3px `--ds-color-accent-base-default` | 600 |

Poenget med aktiv-markeringen er at brukeren alltid skal se hvor de er — ikke bare on hover. Kanten er
transparent (ikke fraværende) i hviletilstand nettopp for å unngå at layouten hopper 3px når en side blir
aktiv. Radius `--ds-border-radius-sm`, padding `--ds-size-2`/`--ds-size-3`, gap mellom elementer
`--ds-size-1`. Fokus-ringen fra Designsystemet skal aldri overstyres. Se `.sidebar nav a` i `index.css`.

## 4. Tokens — faktiske navn (ikke gjett)

Verifiser alltid mot den installerte pakken (`node_modules/@digdir/designsystemet-theme/brand/digdir.css`)
før du bruker et nytt token — vi fant selv et eksempel på hvor galt det går: en tidlig versjon av
`index.css` brukte `--ds-spacing-1` … `--ds-spacing-6` gjennomgående, med harde px-fallbacks
(`var(--ds-spacing-4, 1rem)`). Det tokenet **finnes ikke** — riktig familie er `--ds-size-*`. Fallbacken
gjorde at ingenting så synlig "feil" ut, så feilen ble ikke oppdaget før noen faktisk sjekket. Riktige
familier vi bruker:

- `--ds-color-neutral-{background,surface,border,text}-{default,subtle,hover,tinted,...}`
- `--ds-color-accent-{base,surface,text,border}-{default,hover,tinted,...}`
- `--ds-color-{info,success,warning,danger}-{surface,text}-{default,...}` (statusmerker/feilmeldinger)
- `--ds-size-0` … `--ds-size-9` (spacing/padding/gap — **ikke** `--ds-spacing-*`)
- `--ds-font-size-1` … `--ds-font-size-10`
- `--ds-border-radius-{sm,md,lg,xl,full}`

## 5. Bruk komponenter fra `@digdir/designsystemet-react` — aldri rå HTML for disse

Digdir kan ikke style rå `<table>`, `<input>` eller `<a>` — kun sine egne komponenters klasser
(`ds-input`, `ds-link`, osv.). Der byggesteg 1 opprinnelig brukte rå HTML, erstattet vi med:

| Rå HTML | Digdir-komponent | Fil (eksempel) |
|---|---|---|
| `<table>` | `Table` / `Table.Head` / `Table.Body` / `Table.Row` / `Table.Cell` / `Table.HeaderCell` | `pages/RettskilderListe.tsx`, `pages/RettskildeDetalj.tsx` |
| `<input type="checkbox">` | `Checkbox` (krever `label`-prop) | `pages/RettskilderListe.tsx`, `pages/Importer.tsx` |
| `<input type="file">` | `Textfield` med `type="file"` (samme komponent som andre tekstfelt) | `pages/Importer.tsx` |
| `<select>` | `Field` + `Label` + `Select` / `Select.Option` | `App.tsx` (`BrukerVelger`) |
| react-router `<Link>` alene | Digdirs `Link asChild` rundt react-router sin `Link` — beholder rutingen, gir riktig lenkefarge/hover/fokus-ring | `pages/RettskilderListe.tsx`, `pages/RettskildeDetalj.tsx` |

Mangler Designsystemet en komponent for noe (jf. produktkrav kap. 6), flagg det — ikke design en egen
erstatning.

## 6. Detaljside-typografi (2026-08-20/22, "Startside Alternativ 1c" + virksomhetskatalog-runden)

Presisering utover §4s tokenfamilier — hva som FAKTISK brukes på nyere detaljsider
(`TjenesteDetalj.tsx`, `VirksomhetDetalj.tsx`), ikke bare hvilke tokens som finnes:

- **Seksjonsoverskrift** i en detaljside: `<Heading level={2} data-size="sm">`.
- **Underoverskrift INNI en seksjon** (en rik seksjon med flere del-temaer, f.eks. Tjenestes "Innhold"):
  `<Heading level={3} data-size="xs">` — ikke bare én flat liste av `level=2`-seksjoner. Bruk dette når
  en seksjon har mer enn ett tydelig avgrenset del-tema.
- **Støttetekst/metatekst** (forklarende ingress under en seksjonsoverskrift, hjelpetekst): `fontSize:
  'var(--ds-font-size-1)'` KOMBINERT med `color: 'var(--ds-color-neutral-text-subtle)'` — begge, ikke
  bare fargen alene. Feil begått én gang (virksomhetskatalog-rundens første utkast av
  `VirksomhetDetalj.tsx`): kun subtil FARGE uten den mindre STØRRELSEN, som ser feil ut side ved side
  med `TjenesteDetalj.tsx`.
- **Tabell i en Card**: `<Card style={{ padding: 0, overflow: 'hidden' }}><Table>…` når tabellen ER hele
  kortets innhold (radene fyller kortet); `<Card style={{ padding: '1rem' }}><Table>…` når det er en
  enklere nøkkel/verdi-tabell (Grunndata-mønsteret).
- **Overskrift + status-tagger på linje 2** (rett under H1): `<Paragraph style={{ display: 'flex', gap:
  '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>` med `<Tag data-size="sm">`-elementer inni —
  ikke egne `<div>`, gjenbruk `Paragraph` som wrapper selv når det ikke er løpetekst.

**Sjekk denne §6 (og resten av dokumentet) FØR du bygger en ny detaljside** — ikke bare den nyeste
siden i git-loggen, siden nye presiseringer skal landes her, ikke bare i koden.

## 7. Gjentatte avvik funnet ved full frontend-revisjon (2026-08-22, `frontend-design-audit`)

Denne runden gikk gjennom ALLE `.tsx`-filer i `src/RegelIde.Web/src` mot §0-§6. Utover det som allerede
var rettet (se git-historikk på branchen), dukket disse mønstrene opp mer enn ett sted — nevnt her så de
ikke gjentas:

- **Metatekst med `opacity: 0.7` i stedet for subtil FARGE** (samme feil som §6 allerede nevner for
  `VirksomhetDetalj.tsx`s første utkast) dukket opp fire steder til, i `BegrepsforslagKo.tsx` og
  `TjenesteforslagKo.tsx` (token-tellingen etter et KI-kall, og stub-KI-merknaden). Rettet til
  `fontSize: 'var(--ds-font-size-1)'` + `color: 'var(--ds-color-neutral-text-subtle)'`. Skann alltid etter
  `opacity:` når du skriver metatekst — det er ALDRI riktig mønster for det.
- **`<input type="file">` rått i stedet for `Textfield type="file"`**: fantes i `TjenesteforslagKo.tsx`
  (ved siden av `Importer.tsx`, som allerede gjorde det riktig — se §5-tabellen). Samme fiks: `<Textfield
  type="file" label="…" accept="…" onChange={…} ref={…} />` — `ref` er typet
  `HTMLInputElement | HTMLTextAreaElement` og fungerer med eksisterende `useRef<HTMLInputElement>`-kode
  som nuller ut valgt fil etter opplasting.
- **`<a href>` rått i stedet for `Link`**: fantes i `KodelisteDetalj.tsx` (ekstern kilde-lenke). Digdir kan
  ikke style en rå `<a>` (jf. §5) — bruk `<Link href={url} target="_blank" rel="noopener noreferrer">`
  som resten av kodebasen allerede gjør for eksterne lenker (`RettskildeDetalj.tsx`,
  `RettskilderListe.tsx`, `TjenesteDetalj.tsx`, `TjenesteforslagKo.tsx`, `RaaTekstMedLenker.tsx`).
- **Rå `<button>` uten noen styling** (så ut som nettleserens standard-3D-knapp): én forekomst i
  `RettskildeDetalj.tsx` (vis/skjul AKN-XML). Rettet til `<Button data-size="sm" variant="tertiary">`.
  MERK: dette gjelder KUN knapper uten egen styling — `.tabell-sorter-knapp`-mønsteret (rå `<button
  className="tabell-sorter-knapp">` inni en `Table.HeaderCell` for sorterbare kolonner, brukt konsekvent
  i alle liste-sider) og en bar `×`-fjern-knapp inni en `Tag` (`KommentarRedigering.tsx`) er BEVISST rå
  HTML — `Button` har fast padding/høyde/kant som ikke passer disse to stedene, og begge er allerede
  eksplisitt unstylet/gjennomsiktig via CSS/inline style. Ikke "fiks" disse to til `Button`.
- **Ad-hoc CSS-klasser `.badge-delt`/`.badge-virksomhet`** i `index.css` var udokumenterte, ubrukte (ingen
  `.tsx` refererte dem) og dupliserte nøyaktig hva `Tag`/`Badge` løser — fjernet, samme resonnement som
  `.feilmelding`/`.infomelding`-fjerningen. Sjekk `index.css` for lignende død kode før du legger til en ny
  ad-hoc-klasse — søk først etter om `Tag`/`Badge`/`Chip`/`Alert` allerede dekker behovet.
- **§0-rettelse**: "Underheadinger typisk 21–24px/600" var feil — verifisert mot installert
  `digdir.css`/`heading.css`, `--ds-heading-{xs,sm,...}-font-weight` er **500** for ALLE headingstørrelser
  (2xs→2xl), ikke 600. 600 finnes kun som `--ds-font-weight-semibold`, brukt av enkeltkomponenter som
  `Label`/`Table`-header — ikke av `Heading`. Øvrige §0-verdier (alle hex-farger, border-radius 2/4/8px,
  input/knapp-høyde 48px, tabellrad-padding 8px/12px, font-size-skalaen, line-height-multiplikatorene)
  ble kryssjekket linje for linje mot samme fil og stemmer eksakt.

## 8. Ikke gjort ennå

- Selvhosting av Inter (kjører fortsatt mot rsms.me i dev).
- Responsiv kollaps av sidemenyen under 880px (krav i produktkrav kap. 7 — ikke implementert).
- `--ds-color-neutral-background-tinted`-varianten av hovedinnhold (kun den enkleste to-flate-varianten
  er valgt så langt).

## 9. Paginering av lange lister + søkbar virksomhetsvelger (2026-08-22, branch `paginering`)

Bakgrunn: fem liste-sider hentet ALT → filtrerte/sorterte klient-side → rendret HELE resultatet i én
`Table` — reelt observert ytelsesproblem (ikke bare teoretisk), bekreftet ved at
`VirksomhetKandidaterListe.tsx`s `<Select>` med ~451 virksomheter som `<option>` fikk et
render-timeout under live-verifisering.

**To ulike problemer, to ulike løsninger — ikke bland dem:**

- **Mange TABELLRADER** → paginering (`src/RegelIde.Web/src/tabell/usePaginering.ts` +
  `Pagineringskontroll.tsx`).
- **Mange `<option>` i én dropdown** (virksomhetsvelgere) → `Combobox` (søkbar), IKKE paginering —
  en dropdown sin options-liste pagineres ikke, den gjøres søkbar. Se
  `src/RegelIde.Web/src/virksomhet/VirksomhetVelger.tsx`.

### 9.1 `usePaginering<T>(rader: T[])` — delt hook

```ts
const viste = useMemo(() => /* filtrer + sorter */, [data, filterTekst, sortKolonne, sortStigende]);
const paginering = usePaginering(viste ?? []);
// paginering.visteRader  ← bruk DENNE i Table.Body.map(...), ikke `viste` direkte
// <Pagineringskontroll {...paginering} />  ← rendres rett under tabellen
```

Returnerer `{ side, settSide, sidestorrelse, settSidestorrelse, totaltAntallSider,
totaltAntallRader, visteRader }`. Sentrale designvalg:

- Paginerer et allerede FILTRERT OG SORTERT array — filter/sortering virker fortsatt på hele
  datasettet, paginering er kun en render-optimalisering av visningen, ikke en serverside-
  begrensning.
- **Nullstiller automatisk til side 1** når `rader` får en ny referanse (nytt filter, ny sortering,
  nye data hentet) via en `useEffect([rader])` — bevisst, se kommentar i kildekoden. Siden kallerens
  `useMemo` for `viste` uansett kun lager en ny array-referanse når filter/sortering/data faktisk
  endrer seg, trigger dette IKKE ved urelaterte re-renders (f.eks. at selve siden endres).
- Faste sidestørrelser `20 | 50 | 100 | 'alle'` (`SIDESTORRELSER`-konstanten) — bevisst ikke fritekst
  (Johanns eksplisitte ønske).
- `settSidestorrelse` nullstiller også til side 1 (en ny sidestørrelse endrer sidetallingen).

`Pagineringskontroll` (samme mappe) rendrer sidestørrelse-`Select` + "Viser X–Y av Z"-tekst +
Designsystemets `Pagination` (skjules helt ved 0 rader; selve `Pagination`-elementet skjules når
sidestørrelse er «Alle» eller alt får plass på én side). Bygget på `usePagination`-hjelpehooken fra
`@digdir/designsystemet-react` selv (`Pagination.List`/`Pagination.Item`/`Pagination.Button`,
`data-current`/`data-total` som STRENGER — verifisert mot installert `1.18.0` sine `.d.ts`-filer,
ikke gjettet).

**Fem sider har fått paginering**: `RettskilderListe.tsx` (BEGGE tabellene — hovedlisten og
"ikke-importert"-underlisten, samme mønster to ganger i én fil), `TjenesterListe.tsx`,
`HandlingerListe.tsx`, `VirksomheterListe.tsx`, `VirksomhetKandidaterListe.tsx`.

**Massehandling + paginering** (`VirksomhetKandidaterListe.tsx` spesifikt): "Velg alle viste"-
checkboxen i tabellhodet betyr etter denne endringen alle rader på GJELDENDE SIDE
(`paginering.visteRader`), ikke hele det filtrerte treffsettet — brukerens eksisterende utvalg på
tvers av sider bevares når man blar (kun checkbox-tilstanden i toppen reflekterer siden man står på).

### 9.2 `VirksomhetVelger` — søkbar erstatning for `<Select>` med alle virksomheter

`src/RegelIde.Web/src/virksomhet/VirksomhetVelger.tsx`, bygget på `Combobox` (§0-vokabularet).
Props: `virksomheter`, `value` (valgt id, `''` for tomt valg), `onChange`, `label`, `tomValgTekst`
(teksten på det tomme valget, f.eks. «Alle virksomheter» / «Velg virksomhet …» /
«(nasjonal standardverdi)» — varierer fra side til side, se bruken), `hideLabel?`, `style?`.

To ting man MÅ gjøre riktig med `Combobox` her, begge verifisert mot installert `1.18.0` sine
`.d.ts`-filer (ikke gjettet):

- **Egen `filter`-prop er obligatorisk**: standardfilteret i `Combobox` matcher
  `option.value.toLowerCase().startsWith(inputValue)` — her er `value` virksomhetens GUID, ikke
  navnet. Uten en egen `filter={(inputValue, option) => option.label.toLowerCase().includes(...)}`
  må brukeren skrive inn en GUID for å finne noe.
- `Combobox` har `label` innebygd (encapsulerer selv i et `<label>`-element) — IKKE wrap den i
  `Field`+`Label` slik `Select` krever (§5-tabellen); det mønsteret gjelder kun `Select`.

Erstattet tre forekomster av «render alle virksomheter som `<Select.Option>`»:
`VirksomhetKandidaterListe.tsx` (både "Virksomhet å sveipe for" og "Virksomhet"-filteret) og
`TjenesteVeiledning.tsx`. Andre steder i kodebasen som viser/velger ÉN virksomhet ut fra en
allerede liten, kontekstavgrenset liste (f.eks. brukerens egen virksomhet) er IKKE endret — dette
gjelder kun steder som rendret HELE virksomhetslisten (~451 rader) som options.

## 10. `RettskildeFlervalg` — flervalg av rettskilder uten å mounte hele lista (2026-08-27)

Johann pekte på at «Identifiser tjenester» og «Identifiser begrep» rendret én `Checkbox` per
rettskilde for å velge hvilke som skulle inn i et KI-forslagskall — med 5893 reelle rettskilder i
dag (`curl localhost:5187/api/rettskilder`) en uholdbart lang liste, og pekte på Designsystemets
`Suggestion`-komponent (dokumentert på designsystemet.no som «Flervalg»-varianten av den) som
erstatning.

**Eksport-navnet er `EXPERIMENTAL_Suggestion`**, ikke `Suggestion` — verifisert mot installert
`1.18.0` sine `.d.ts`/kildefiler i `node_modules/@digdir/designsystemet-react` (komponenten er
fortsatt experimental i denne versjonen). Importeres omdøpt: `import { EXPERIMENTAL_Suggestion as
Suggestion, ... }`.

**Samme DOM-monteringsfelle som `Combobox` (§9) — unngått med egen filtrering, ikke library'ets
`filter`-prop:** `Suggestion` mounter ALLE `<Suggestion.Option>`-barn i DOM-en uansett — dens
innebygde filtrering virker ved å SKJULE allerede mount'ede options (`option.disabled`), ikke ved å
utelate dem fra treet. §9 dokumenterer et reelt render-timeout med bare ~451 `<option>` (native
`Select`) — med 5893 rettskilder (13× så mange) er samme felle nesten garantert. Løsningen i
`src/RegelIde.Web/src/rettskilde/RettskildeFlervalg.tsx`: `filter={false}` på `Suggestion`, og en
egen `sok`-React-state (fra `Suggestion.Input`s `onInput`, IKKE dens `value`/`onChange` — komponenten
advarer selv i konsollen mot begge, siden `Suggestion` skal styre input-verdien via `selected`)
filtrerer `rettskilder`-arrayet FØR rendering, og kun de første 50 treffene mountes som
`<Suggestion.Option>`. Ved tomt søk mountes null options (viser en «Skriv for å søke …»-tekst via
`Suggestion.Empty`) — ingen 5893-elements DOM-tre eksisterer noe sted i denne komponentens levetid.

**Props**: `rettskilder` (`RettskildeSammendrag[]`), `valgte` (`Set<string>`), `onChange`
(`(valgte: Set<string>) => void`, kan sendes direkte som en `useState`-setter), `label?`
(default `"Rettskilder"`). Brukt i `TjenesteforslagKo.tsx` og `BegrepsforslagKo.tsx` — begge hadde
identisk `Checkbox`-liste + `valgteRettskilder: Set<string>`-tilstand, kun `onChange`-kallet endret
(direkte `setValgteRettskilder` i stedet for en `vekslRettskilde(id, checked)`-hjelpefunksjon per
rad, som nå er fjernet fra begge filene).

Live-verifisert (ikke bare kompilert): søk på "alkohol" mounter nøyaktig de matchende
`<u-option>`-elementene (ikke alle 5893), valg gir en fjernbar `Chip` og aktiverer
"Kjør KI-forslag", og å fjerne chippen nullstiller utvalget og deaktiverer knappen igjen.

### 10.1 `useRettskildeSok` + `RettskildeVelger` — samme teknikk, ENKELTvalg (2026-08-27)

Johann ba om samme behandling "andre steder med lange lister". Et sveip over hele frontend
(`grep Checkbox\|Select\.Option`) fant to reelle familier av samme problem utover §10s to KI-
forslag-sider — begge over ALLE 5893 rettskilder, ikke et filtrert delsett:

- **`HandbokOpprett.tsx`** — identisk `Checkbox`-per-rettskilde-liste ("Rettskilder håndboken
  omhandler") → byttet direkte til `RettskildeFlervalg` (ingen ny kode, samme komponent).
- **Enkeltvalg av ÉN rettskilde** i tre skjemaer — `KommentarRedigering.tsx` (koble lovreferanse
  til en håndbok-kommentar), `RettskildeDetalj.tsx` (både "Legg til rettskilde"/håndbok-omfang OG
  den generelle "Koble referanse"-sekjonen) — alle tre var et rått `<Select>` med
  `alleRettskilder.map(...)` som `<Select.Option>`. `RettskildeFlervalg` passer ikke (den er
  flervalg/`Set`), så ny søsterkomponent `RettskildeVelger` (samme mappe): `multiple={false}`,
  streng `value`/`onChange(id: string)` i stedet for `Set`.

**Delt filtreringslogikk** flyttet ut i `useRettskildeSok(rettskilder)` (samme mappe) — brukes av
BEGGE komponentene, som nå kun står for selve `Suggestion`-oppsettet (multiple vs. enkelt).
Returnerer `{ sok, setSok, treff, alleTreffAntall }`; samme 50-treffs grense og samme
"skriv-for-å-søke"-tomtekst som §10 (ingen ny avveining, bare unngått duplisering).

`RettskildeVelger` sine props: `rettskilder`, `value` (valgt id, `''` for tomt), `onChange`
(`(id: string) => void`), `label?` (default `"Rettskilde"`). Kallerne kan sende et allerede
FILTRERT `rettskilder`-array (f.eks. `RettskildeDetalj.tsx`s "Legg til rettskilde" ekskluderer
rettskilder som allerede er i håndbokens omfang, og seg selv) — komponenten selv vet ikke noe om
denne filtreringen, den får bare den ferdige kandidatlisten.

Live-verifisert end-to-end, ikke bare kompilert: opprettet en ny håndbok via `RettskildeFlervalg`
(chip-valg → `Opprett` → naviger til den nye håndbokens `RettskildeDetalj`-side), deretter i
"Legg til rettskilde" søkte på "alkohol", bekreftet at den allerede lenkede rettskilden var
UTELATT fra treffene (filtreringen i kalleren virker), valgte en ny, klikket "Legg til", og

## 11. Tjenestedetalj-redesignrunden (2026-08-27) — `Details`, full-bredde-unntak, per-bruker visningsinnstillinger

Full omskriving av `TjenesteDetalj.tsx` (fra ett 1253-linjers endimensjonalt skjema til en
fanebasert side, se docs/22-tjeneste-side-redesign-brief.md for hva den løste) — tre nye,
gjenbrukbare mønstre verdt å dokumentere for senere sider:

**`Details`/`Details.Summary`/`Details.Content`** — FØRSTE bruk i appen (§0-vokabularet listet den
som "aldri brukt ennå" til nå). Brukt som accordion-primitiv i Innhold-fanen i stedet for
håndrullede divs. Kontrollert `open`+`onToggle` (verifisert mot installert `1.18.0` sine
`.d.ts`-filer — `onToggle` er en native `toggle`-hendelse, `(e.target as
HTMLDetailsElement).open` gir den NYE tilstanden, siden hendelsen fyres ETTER at den allerede har
endret seg). Egne opp/ned/fjern-knapper i `Summary` MÅ `e.stopPropagation()` — hele `Summary`
toggler ellers accordion-en når man klikker en knapp inni den.

**`.tjenestedetalj-fullbredde`-klassen** (`index.css`) — unntak fra den globale `.innhold > *
{ max-width: 1100px }`-regelen (§0). `TjenesteDetalj.tsx` er den FØRSTE og til nå ENESTE siden som
trenger full bredde, for å få hovedinnhold + et høyre kontekstpanel side ved side (samme
"navigator/editor/referanser"-IDE-behov som README sine to metaforer beskriver). Legg til flere
spesifikke unntak etter SAMME mønster (én klasse per side som faktisk trenger det) hvis flere
sider får et tilsvarende to-kolonne-behov — gjør ALDRI 1100px-regelen generelt løsere for å løse
ett enkelt sides behov.

**Per-bruker visningsinnstillinger** (`BrukerVisningsinnstillingEntitet`/
`GET+PUT /api/brukere/meg/tjeneste-visning`, frontend-hooken
`src/RegelIde.Web/src/tjeneste/useVisningsinnstillinger.ts`) — første gang appen lagrer en
UI-STRUKTUR-preferanse (fanerekkefølge/-synlighet, accordion-rekkefølge/åpen-tilstand) server-side
PER BRUKER i stedet for enten localStorage (tapes på annen enhet/nettleser) eller per tjeneste
(ville tvunget alle som ser samme tjeneste til samme layout). Bevisst grense: INNHOLD som er
tjeneste-spesifikt (egendefinerte innholdselementers egen rekkefølge/åpen-tilstand) styres LOKALT
i selve fane-komponenten, ALDRI i denne delte per-bruker-tilstanden — en custom-nøkkel fra
tjeneste A gir ikke mening på tjeneste B. Gjenbrukbart mønster hvis en annen side senere trenger
samme "husk brukerens fanerekkefølge"-behov — samme `Bruker`-FK, samme
`GjeldendeBrukerTjeneste.FinnAsync`-oppslag som resten av skrivende endepunkter allerede bruker.
bekreftet at den dukket opp i "Denne håndboken omhandler"-tabellen og at velgeren nullstilte seg.

## 12. `@xyflow/react` (React Flow) — appens første nye frontend-npm-avhengighet (2026-08-28)

Bakgrunn: `docs/13-backlog.md` hadde et åpent, aldri besvart spørsmål — "bør vi velge et ekte
grafbibliotek (React Flow/dagre) i stedet for `VilkarstreGraf.tsx` sin egenhendige SVG-løsning?" —
eksplisitt utsatt til «et fremtidig dra-og-slipp-krav vekker temaet». `Tjenestereise.tsx`
(tjenestereise-graf-runden) er nettopp det kravet: dra-bare noder, konfigurerbar dybde/filter/
felt-visning — noe utover det `VilkarstreGraf.tsx`s rene, tre-formede lag-layout kunne dekke uten
betydelig egenbygd maskineri (drag-håndtering, zoom/pan, minimap).

**Verifisert FØR bruk, ikke antatt**: `@xyflow/react` sine `peerDependencies` godtar `react`/
`react-dom` `>=17` — testet direkte mot appens faktiske `react@19.2.7`/`vite@8.1.5`/`typescript
~6.0.2`-oppsett (`npm install`, `tsc -b --noEmit`, `npm run build`, samt en reell render i
nettleseren) FØR resten av grafsiden ble bygget — ingen npm-avhengighet legges inn "og vi får se".

**Konvensjon for videre bruk**: importer kun det som faktisk trengs (`ReactFlow`, `Background`,
`Controls`, `MiniMap`, typene `Node`/`Edge`) — ikke layoutbiblioteker (dagre/elkjs) med mindre et
konkret, udekket layout-behov faktisk dukker opp (samme "ingen ny avhengighet uten et konkret behov"-
holdning som fikk denne saken utsatt i utgangspunktet). CSS-importen (`@xyflow/react/dist/style.css`)
er nødvendig — biblioteket styler IKKE via `--ds-*`-tokens, men egne noder/kanter i `Tjenestereise.tsx`
bruker `--ds-*`-tokens for farge/border/radius der det er mulig (se `beregnPosisjoner`/`nodeLabel`).

## 13. `Switch` — første bruk (2026-08-30, rettskilde-irrelevant-markering)

`Switch` sto i §0-vokabularet som "finnes i biblioteket men aldri brukt ennå" — første reelle bruk er
`RettskildeDetalj.tsx`s «Marker som irrelevant for regel-ide»-toggel. Valgt over `Checkbox` fordi dette
er en RENDYRKET av/på-INNSTILLING for én rettskilde (ikke et flervalgsfilter i en liste, som resten av
appens `Checkbox`-bruk faktisk er — f.eks. `kunMine`/`visIkkeImportert`/`visIrrelevante` i
`RettskilderListe.tsx`). Samme props-mønster som `Checkbox` (`label`, `checked`, `onChange`), ingen
`Field`/`Label`-wrapping nødvendig (encapsulerer selv, som `Combobox` gjør — se §9.2).

Listesidens tilsvarende «vis også irrelevante»-toggel (`RettskilderListe.tsx`) bruker fortsatt
`Checkbox`, BEVISST — det er et vanlig synlighetsfilter i en tabell, samme familie som de to andre
checkboxene rett ved siden av, ikke en enkeltrettskildes av/på-innstilling.

## 14. Saksbehandlerverktøy, ikke informasjonsside (2026-09-02, `docs/30-saksbehandlertilpasning-bestilling.md`)

> **SJEKK DENNE §14 FØR DU BYGGER ELLER ENDRER NOEN ENTITETSSIDE/LISTESIDE** — samme regel som §6, nå
> utvidet til hele appens mønster, ikke bare typografidetaljer på én sidetype.

**Prinsippet**: Regel-IDE ER et saksbehandler-/ekspertverktøy (5893 rettskilder, ~3990
navnekandidater, dype vilkårstrær) — IKKE en informasjonsnettside, selv om Designsystemet (kap. 6,
produktkrav) opprinnelig ble tatt i bruk med informasjonsside-mønstre (én ting av gangen, generøs
luft, lange skjema nedover siden). Full diagnose, spesifikasjon og migreringsplan ligger i
`docs/30-saksbehandlertilpasning-bestilling.md` — les DEN i sin helhet før du bygger noe av dette;
denne §14 er kun den destillerte, bindende oppsummeringen.

**Vi endrer MØNSTRE og TETTHET, ALDRI farger/fontfamilie/`--ds-*`-tokens** — §0-§13 over gjelder
fortsatt uendret for selve verdiene. Det som endres er hvordan komponentene SETTES SAMMEN:

| Dimensjon | Informasjonsside (unngå) | Saksbehandlerverktøy (mål) |
|---|---|---|
| Tetthet | Generøs luft, 18px brødtekst | `data-size="sm"` konsekvent i arbeidsflater (skjema/tabell/liste), IKKE ad-hoc `fontSize`-unntak per element |
| Navigasjon | Én side av gangen, bar "← Tilbake" | Brødsmulesti + kontekstpanel + globalt søk, alltid vite hvor man er |
| Relasjoner | Spredt i 3-6 separate `<section>`-er nedover siden | Samlet i ÉTT `KontekstPanel`-mønster (delt, entitetsuavhengig komponent) |
| Redigering | Skjema → lagre → se resultat et annet sted | Inline der mulig, tydelig ulagret-indikator (`LagreStatusIndikator`) |
| Status/flyt | Bar `<Select>`-dropdown | Egen `StatusStepper`-komponent (Tag/Badge-rekke, gjeldende steg fremhevet), `Dialog`-bekreftelse på kritiske overganger |
| Tomme tilstander | `<Card>` kun rendret når data finnes → usynlig/flatt når tomt | `<Card>` ALLTID rendret, tom-tilstand er en `<Paragraph>` INNI kortet |
| Lister | Bla side for side | Søk/filter/gruppering/massehandling som standard (samme investering som `NavnekandidaterListe.tsx` allerede har) |

**Delt "Entitetsside"-mønster** (bygg ÉN gang, gjenbruk — ikke kopier per side): brødsmulesti +
tittel/statuslinje + faner-eller-accordion for >4 seksjoner + generalisert `KontekstPanel` (tar en
liste `{ heading, items }[]`, ikke hardkodet per entitetstype). `TjenesteDetalj.tsx`/
`KontekstPanel.tsx` (§11) er allerede riktig retning og selve malen — resten av entitetssidene
(`VirksomhetDetalj`, `BegrepDetalj`, `HandlingDetalj`, `RettskildeDetalj`, `VilkarstreDetalj`) skal
migreres TIL dette mønsteret, ikke ha sitt eget.

**Kompakt tabelltetthet** (`data-density="compact"`, kun padding-CSS, ingen nye farger) er standard
for store datasett — `RettskilderListe`, `NavnekandidaterListe`, `VirksomhetKandidaterListe`.

**Bygger du en HELT NY entitets- eller listeside**: følg dette mønsteret fra dag én — ikke bygg det
gamle endimensjonale skjema-mønsteret og planlegg å migrere senere. Bygger du VIDERE på en side som
ennå ikke er migrert (`docs/30` §4 har rekkefølgen): enten migrer siden til dette mønsteret som del
av arbeidet ditt, eller flagg eksplisitt til Johann at du bevisst IKKE gjorde det og hvorfor — la det
aldri stille forbli det gamle mønsteret uten et valg.

---

## 15. Veiviser-mønsteret (2026-09-07, `NavnekandidatVeiviser.tsx`) + `NavneformgrunnTag`/`NavneformgrunnVelger`

Appens FØRSTE fler-stegs veiviser for å behandle ÉN rad ende til ende (til forskjell fra
`ImportWizard`, som er en engangs-importflyt). Bygget etter §14 fra dag én. Bindende for neste
veiviser:

- **Egen, dypt lenkbar rute** (`/navnekandidater/:id/behandle`) med et eget GET-endepunkt for ÉN rad
  — ikke en modal over lista, og ikke "hent hele køen og finn iden klientside".
- **Steg-indikator som `Tag`-rekke** øverst: gjeldende steg `data-color="accent"`, ferdige steg
  `neutral` fylt, kommende steg `neutral` + `variant="outline"`. Samme visuelle idiom som
  `StatusStepper` (§14-tabellen), men en egen komponent — `StatusStepper` er bundet til den 6-trinns
  ENTITETS-statusmodellen og skal ikke gjenbrukes for veiviser-steg.
- **Progressiv avdekking, ikke utbytting**: hvert steg er et `Card` som blir stående synlig når man
  går videre (`{steg >= n && …}`), med feltene satt `readOnly`/`disabled` når steget ikke er aktivt.
  Saksbehandleren skal kunne lese hele beslutningskjeden sin på én skjerm, ikke huske steg 1.
- **Avsluttende bekreftelse er en «dette skjedde»-oppsummering**, ikke bare en suksess-`Alert`:
  hva som ble opprettet/endret, direktelenker til resultatet, og en `warning`-`Alert` når en
  dokumentert degradering slo inn. Påstander i denne oppsummeringen må FØLGE utfallet, ikke være
  hardkodet — f.eks. hvilket tagg-lag taggen faktisk havnet i («Virksomhet» for virksomhet-veien,
  «Begrep» for gruppe-veien). Å sende saksbehandleren til feil lag er en påstand som ikke stemmer.
- **«Ikke kjent»/«ingen treff» skal ALDRI vises mens data fortsatt lastes** — da er svaret ikke
  ukjent, bare ikke kommet ennå. Bruk `Spinner` på `null`-tilstanden og reserver den negative
  påstanden for faktisk tomt svar (samme «ikke funnet ≠ oppfunnet»-holdning som datalaget).

**`NavneformgrunnTag` / `NavneformgrunnVelger`** (`src/virksomhet/Navneformgrunn.tsx`) er ÉN delt
kilde for både visning og valg av `BegrepDto.navneformgrunn`, brukt av `VirksomhetDetalj`,
`VirksomheterListe`, `BegrepDetalj` og veiviseren — legg aldri en fjerde, lokal variant ved siden av.
Fargevalget er et KRAV, ikke pynt: `success` kun for `gjeldende`, `warning` for `utgatt`, `danger`
for `feilskriving`, `info` for `kortform` — en utgått eller feilskrevet navneform skal aldri kunne
forveksles med det offisielle navnet. En uspesifisert (NULL) grunn gir som standard INGEN merkelapp
(tom celle) i tabeller, siden de aller fleste eksisterende radene mangler grunn og en
«Uspesifisert»-merkelapp på hver av dem ville vært ren støy; `visUspesifisert` slås på der fraværet
er selve poenget. En verdi komponenten ikke kjenner vises RÅ i stedet for å skjules.

**[Ny, issue #310, 2026-10-07] `BegrepskategoriTag` / `NodetypeVelger` / `AktortypeTag` /
`AktortypeVelger`** (`src/begrep/Nodetype.tsx`) — samme «én delt kilde»-regel for nodetypen på et
begrep med gruppefunksjon og aktørtypen på en virksomhet, brukt av `BegrepDetalj`, `VirksomhetDetalj`,
`NavnekandidaterListe`, `BehandleGruppeDialog` og veiviseren. Fargerollene er LÅST:

| Verdi | Farge | Hvorfor |
|---|---|---|
| `klasse` | `brand2` | Typen er en KATEGORI, ikke en status — derfor ingen statusfarger (`success`/`warning`/`danger` betyr riktig/forsiktig/feil i appen). |
| `rolle` | `brand3` | Som over. |
| `omrade` | `info` | Som over. |
| ~~`organ`~~ | — | [FJERNET, issue #311] Organer er virksomheter (aktørtype `organ`); kategorien finnes ikke lenger. |
| `gruppe` (type ikke avgjort) | `neutral` | Nettopp UAVKLART — skal ikke se ut som en av typene. |
| Aktørtype (alle tre) | `neutral` | Ingen av rettssubjekt/organ/enhet er «bedre» enn de andre; NULL vises som `neutral` `outline` «Aktørtype uavklart» bare der fraværet er poenget (`visUavklart`, detaljsiden). |

Erstatter de tidligere faste `success`-taggene «Gruppebegrep»/«Administrativ inndeling» på
`BegrepDetalj` og `KATEGORI_FARGE` (`gruppe: 'info'`, `administrativ_inndeling: 'success'`) i
`NavnekandidaterListe`. Nodetypen forhåndsvelges ALDRI i `NodetypeVelger` med mindre kandidaten alt
har en — typen gjettes ikke.

---

## 16. Navigerbare tagger i løpetekst + medlemslister på et gruppebegrep (2026-09-08, issue #164)

**En koblet tagg i løpeteksten SKAL være en lenke.** `TagTekst` rendret tidligere hver markering som
en bar `<mark>` med et `title`-tooltip som viste taggens rå GUID; den eneste veien fra en markering
til entiteten den peker på gikk via tagg-listen UNDER teksten. Det er markeringen i teksten man peker
på når man leser en lovtekst, ikke en liste lenger ned. Er `resolveRef` i stand til å gi en lenke for
taggens `ref`, er markeringen derfor selv navigerbar (`TaggetSegment`).

Tre bindende detaljer, alle tre av samme grunn — markeringen skal bli klikkbar UTEN å bli noe annet:

- **`draggable={false}` på lenken.** En `<a>` inne i tekstflaten gjør at klikk-og-dra starter en
  lenke-dragging i stedet for en tekst-SELEKSJON, og seleksjon er nøyaktig hvordan en ny tagg
  opprettes (`selectionOffsets`). Uten dette ville navigerbare tagger ha ødelagt taggingen over og
  rundt allerede taggede ord. Dette er ikke pynt, og skal ikke fjernes.
- **`color: inherit` på lenken, uendret markeringsfarge.** Taggfargen bærer allerede en egen
  betydning (hvilket tagg-lag), og skal ikke overstyres av lenkefargen. At markeringen er klikkbar
  formidles av `cursor: pointer` og `title`, ikke ved å bryte fargekoden.
- **Ingen ny `kind` for grupper.** Et gruppebegrep i løpetekst er en `begrep`-tagg hvis `refId` peker
  på et begrep med kategori `'gruppe'`. Drill-through skiller seg derfor på REFERANSEMÅLET, ikke på
  taggens `kind` — legg aldri til en `gruppe`-kind for å slippe det oppslaget.

**Tre lister på et gruppebegrep, ikke én** (`GruppeMedlemmer`, vist av `BegrepDetalj` for kategori
`'gruppe'`): «Medlemsgrupper» (gruppe-av-gruppe, ett nivå ned), «Virksomheter i gruppen»
(myndighetstildelingene) og «Medlem av» (retningen oppover). De er tre ULIKE påstander, og en
sammenslått «medlemmer»-liste ville skjult nettopp det som er poenget — at en kommune kan få plikter
INDIREKTE, gjennom en gruppe som selv er medlem av en gruppe. «Medlem av» er ikke valgfri pynt: uten
den er drill-throughen en enveiskjørt gate.

**Hjemmel per RAD, aldri per liste.** Hvert medlemskap har sin egen hjemmel med sitt eget
paragrafspenn — det er hele grunnen til at medlemskapet er en egen entitet. Lenken går til nøyaktig
paragrafen (`rettskildeLenkeForId`), ikke bare til rettskilden. En felles «hjemlet i …»-setning over
tabellen er feil så snart to medlemmer kommer fra to ulike forskrifter.

**Bevisst IKKE gjort, eksplisitt flagget etter §14 sin migreringsplikt:** `BegrepDetalj` er fortsatt
ikke migrert til det delte `KontekstPanel`-mønsteret. Å migrere hele siden er et større, selvstendig
grep enn å lukke gruppe-drill-throughen, og de to hører ikke i samme endring. De nye seksjonene
følger derfor sidens eksisterende seksjonsmønster — men de følger §14 og §15 på alt annet: `Card`
ALLTID rendret med tom-tilstand som `Paragraph` inni, `null` = laster ⇒ `Spinner`,
`data-density="compact"` på tabellene, og `Link asChild` rundt react-router sin `Link`.

---

## 17. Aktivt tagg-lag følger DATAENE + appens første frontend-tester (2026-09-08, `tagg-synlig-og-navneformkjede`)

**En visning som viser ETT lag av flere må velge lag etter hva noden faktisk inneholder.**
`TagTekst`/`RettskildeDetalj` forhåndsvalgte det første konfigurerte laget («Begrep») uten å se på
nodens tagger. Forskrift 2005-06-17-657 § 1 ledd-1 har kun `virksomhet`-tagger, så siden åpnet med
14 taggrader listet under teksten og teksten HELT umarkert — for en leser ser det ut som taggingen
ikke virker. Bindende regel, og den gjelder alle framtidige lag-/fane-/filtervelgere:

- **Defaulten deriveres av innholdet** (`velgAktivtLag` i `src/tagging/lagvalg.ts`): første lag i
  konfigurasjonsrekkefølgen som HAR minst én tagg, ellers `kinds[0]`. Rekkefølgen i konfigurasjonen
  brukes bare til å bryte likhet, aldri som svar i seg selv.
- **Brukerens eget valg vinner alltid** over defaulten, også når det valgte laget er tomt — da er
  tom markering det riktige svaret, for brukeren spurte om det laget. «Ikke valgt ennå» må derfor
  være en EGEN tilstand (`null`/tom streng), ikke representert ved en forhåndsvalgt verdi. Et
  kontrollerende forelder-komponent starter på `''` og setter først en verdi når brukeren velger.
- **Defaulten hører i komponenten som ser dataene**, ikke i forelderen. `activeKind` er
  sidenivå-tilstand mens taggene varierer per node; en `useEffect` i forelderen som «fyller inn» en
  default kan ikke følge noden som vises. Det var nettopp en slik effekt som var feilen.

**En liste og en markering skal aldri kunne motsi hverandre.** Tagg-listen under teksten viser ALLE
lag, teksten markerer ett. Løsningen er ikke å filtrere listen — da skjules at noden har arbeid i
andre lag, og det er en dårligere feil. Listen står komplett, og raden ER veien til markeringen: et
klikk på lag-merkelappen eller sitatet aktiverer radens eget lag og ruller markeringen inn i
synsfeltet (`data-tagg-id` på `<mark>` er ankeret). Rader utenfor aktivt lag er dempet
(`opacity: 0.6`) og forklarer seg selv i `title` — uoverensstemmelsen vises og forklares framfor å
skjules.

**Hovedledd vs. hover: det leddet brukeren leser kjeden gjennom skal være det domenet mener, ikke
det registeret heter.** En virksomhet-taggs kjede viser
`«Karasjok» → [Kortform] → «Karasjok kommune»`, der siste ledd er den `gjeldende` NAVNEFORMEN —
ikke virksomhetens tospråklige registernavn («Karasjoga gielda / Karasjok kommune»), som sto der før
og var Johanns innvending. Registernavnet er fortsatt sant og nyttig og er derfor flyttet til
`title` (`titleTillegg`), ikke fjernet: en opplysning som ikke skal være hovedledd, skal degraderes
til hover framfor å forsvinne. Finnes ingen `gjeldende` navneform, faller hovedleddet tilbake til
registernavnet — det som FAKTISK finnes, aldri et navn utledet av kortformen.

**Kjeden løses i visningen, ikke i datamodellen** (`src/virksomhet/navneformKjede.ts`): begge
navneformene peker på samme virksomhet, og mellomleddet finnes ved å slå opp den `gjeldende`
navneformen for den virksomheten. Det er et bevisst, dokumentert valg — en navneform→navneform-FK
ville kostet en migrasjon, et felt å holde konsistent og en ny syklusrisiko (A → B → A) uten å gi
noen opplysning modellen ikke alt har. Revurderes den dagen én virksomhet trenger FLERE gjeldende
navneformer (f.eks. én per målform).

**Appens første frontend-tester.** Det fantes ingen JS/TS-test-runner i repoet før dette; gaten var
`tsc -b --noEmit` + `npm run build` + en faktisk rendring. `vitest` er lagt til som ENESTE nye
devDependency (`npm test` → `vitest run`), og bevisst UTEN `@testing-library`/jsdom: det som testes
er rene funksjoner (`lagvalg.ts`, `navneformKjede.ts`), ikke rendret DOM. Regelen som følger av det
er verdt å ta med videre — **er en regel viktig nok å teste, skal den bo i en ren modul uten
React-avhengigheter**, slik at testen ikke krever et rendringsoppsett. `tsc -b --noEmit` dekker
`*.test.ts` også, siden de ligger under `src`.

## 18. Hjemmel i en tabellrad: paragrafen, ikke eId-en (2026-09-09, nemnd/sekretariat-runden)

**En hjemmel vises som BESTEMMELSEN den er, med lenke til noden.** «§ 36 sjette ledd» — ikke en rå
`https://lovdata.no/eli/lov/2004/03/05/12/nor/§36/ledd-6`, som var det relasjonstabellen på
`VirksomhetDetalj` viste før. Rettskildens navn tas med når raden IKKE alt står under den
rettskilden (relasjonene på én virksomhet peker på ulike lover), og utelates når man alt er på lovens
egen side.

**Paragrafnummeret hentes ALLTID via `src/rettskilde/paragrafEtikett.ts`, aldri fra nodens eget
`nummer`.** Hjemler peker på LEDD, og et ledds `nummer` er leddnummeret: en tagg i konkurranseloven
§ 35 første ledd ble vist som «§ 1», og en hjemmel i § 36 sjette ledd som «§ 6». Feil paragraf er
verre enn en rå eId — den ser riktig ut. Hjelperen klatrer opp til paragrafnoden via `parentNodeId`,
og håndterer at Lovdata-importen legger «§» inn i paragrafnodens nummer men ikke i leddets (rå
strengbygging ga «§ § 36»). Den returnerer `undefined` når nodene ikke er hentet — kalleren viser rå
eId, ingen gjettet etikett. Ti tester i `paragrafEtikett.test.ts` låser dette, inkludert
sirkulær-forelder og manglende paragrafnode.

**«Ingen hjemmel» er en egen, synlig tilstand**, ikke en tom celle: `Tag` med `warning` pluss
kommentaren som sier hvor opplysningen kommer fra i stedet. Et forhold som bare er bekreftet mot et
organisasjonskart skal ikke kunne forveksles med et som står i en bestemmelse — det er samme skille
som `NavneformgrunnTag` håndhever for navneformer (§15).

**Relasjoner leses fra BEGGE sider.** «Organrelasjoner hjemlet her» ligger øverst i
`RettskildeDetalj`s Relasjoner-fane, før dokument-til-dokument-gruppene, fordi det er svaret på
«hvem forvalter loven, og i hvilken egenskap» (docs/32 §3 S1/S2). En hjemmel som bare er synlig fra
virksomhetssiden er ikke etterprøvbar fra bestemmelsen den står i. Fra lovens ståsted brukes ALLTID
Fra-malen («X har sekretariat hos Y») — det finnes ingen «motpart» å velge retning ut fra der.

**Motpartens navn lenkes der det alt står i visningsteksten**
(`src/virksomhet/RelasjonstekstMedLenke.tsx` — [ERSTATTET, #311] av `KanttekstMedLenker` i
`src/strukturkant/StrukturkantTabell.tsx`, som lenker begge nodene). Malen fra `RelasjonsTypeKonfigurasjon` inneholder
navnet, så en påhengt «({navn})»-lenke ga «er sekretariat for Konkurranseklagenemnda
(Konkurranseklagenemnda)».

## 19. De to kandidatkøene skal forklares der de brukes (2026-09-09, nemnd/sekretariat-runden)

Navnekandidater og virksomhetskandidater går i MOTSATT retning, og det var ikke synlig noe sted i
UI-et: begge heter «kandidater», begge har Venter/Godkjent/Avvist, begge utløses av en knapp som
heter «Kjør sveip». Johann 2026-09-09: «her flyter det litt sammen».

- **Navnekandidater** — fra TEKST til nytt navn. Leser ÉN rettskilde, foreslår navn vi ikke kjenner.
  Utfall: virksomhet/gruppebegrep + navneform + ÉN tagg (forekomsten kandidaten ble funnet i).
- **Virksomhetskandidater** — fra KJENT navn til alle tekstene. Tar navneformene til én virksomhet og
  leter gjennom hele korpuset. Utfall: én tagg per godkjent forekomst, massegodkjenning tagger alle.

Forklaringen bor i ÉN delt komponent (`src/kandidater/KandidatflytForklaring.tsx`), brukt av begge
listesidene — ikke tre lokale avsnitt som kommer i utakt. Den aktive køen utheves med `fontWeight`,
ikke med farge: begge er like gyldige, dette er «du er her», ikke en tilstand.

**Veiviseren skal tilby NESTE handling, ikke bare vise at den er ferdig.** Etter at en navnekandidat
er behandlet er ÉN forekomst tagget; oppsummeringen tilbyr derfor «Kjør virksomhetssveip» for den
virksomheten, med treff/nye-tall rett i skjermbildet og en lenke inn i den andre køen. En
saksbehandler skal ikke måtte vite at det finnes en annen kø for resten av jobben.

**Et steg uten en beslutning er ikke et steg.** Veiviserens gamle steg 0 («Kontekst») viste bare
setningen fra rettskilden og krevde et «Neste»-klikk. Kortet vises fortsatt, alltid, øverst — men
steg-rekken starter nå på den første faktiske beslutningen («Er teksten riktig?»). Fem steg ble
fire. Gjelder for neste veiviser også: tell beslutninger, ikke skjermbilder.

## 20. Én oppdagelse, ett lag (2026-09-09)

De to køene skal produsere det SAMME når de sier det samme. Godkjenning av en virksomhetskandidat
lagde taggen med `kind = 'begrep'`, mens navnekandidat-veiviseren lagde den med
`kind = 'virksomhet'` — samme påstand om samme organ i to ulike lag, i samme paragraf, avhengig av
hvilken vei den kom fra. Begge lager nå `'virksomhet'`, og en migrasjon flyttet de eksisterende
radene (`OmklassifiserNavneformTaggerTilVirksomhetslaget`). Gruppebegrep-tagger forblir `'begrep'` —
de ER begreper.

**`TekstTagg.VirksomhetId` er EIERSKAP, aldri «hvem taggen handler om».** Godkjenningen satte den til
det TAGGEDE organet, og siden `GET /api/rettskilder/{id}/tagger` bare viser innlogget virksomhets egne
tagger, ble hver godkjente kandidat en tagg ingen kunne se — organene i katalogen har ingen brukere.
Retningslinje: enhver ny skrivevei til `TekstTagg` må ta eieren fra den innloggede brukeren, ikke fra
dataene den behandler.

## 21. Konfidens, ikke avvisning (2026-09-09)

**Systemet klassifiserer; mennesket avgjør.** En navnekandidat SNL/SSR ikke bekrefter får LAV
KONFIDENS og blir stående som «Venter» — den avvises ikke. Se `docs/31` §9 for hvorfor: de organene
som er «skjult og kun synlig på nettsider» er nettopp dem SNL ikke skriver om, så SNL-dekning kan
ikke brukes som en avgjørelse.

`KonfidensTag` (`src/kandidater/KonfidensTag.tsx`) er ÉN delt kilde for visningen, brukt av
listesiden og veiviseren. Fargevalget er et krav, samme prinsipp som `NavneformgrunnTag` (§15):
`success` for høy, `neutral` for lav. Lav er BEVISST ikke `warning`/`danger` — det er ingen feil og
ingen advarsel, bare fravær av bekreftelse, og en rød lapp ville gjenskapt avvisningen vi fjernet.
Ingen lapp for `null` (ikke klassifisert).

**Grunnen skrives ut, ikke bare konfidensen.** I tabellen som `title` under merkelappen, i veiviseren
som hel setning i kontekstkortet. «Lav» uten hvorfor er ikke handlingsrettet — se
`konfidensGrunnTekst` for de fire kodene, inkludert `null`-tilfellet («grunn ikke registrert»), som er
en ekte, dokumentert tilstand for rader migrert fra den gamle auto-avvisningen.

**Et filter, ikke bare en kolonne.** «Lav konfidens» er der de reelle, men lite omtalte organene
ligger; den listen er en arbeidsliste i seg selv.

**Når data flytter seg, må lagvalget følge.** `finnStandardLag` valgte det FØRSTE laget med minst én
tagg. Da gruppebegrepene ble tagget i forskrift 2005-06-17-657 § 1 fikk noden 7 `begrep`-tagger ved
siden av 14 `virksomhet`-tagger, og defaulten skjulte de 14 kommunenavnene bak en fane. Regelen er nå
«laget med FLEST tagger», med `kinds`-rekkefølgen som likhetsbryter. Prinsippet: en default som
bestemmer hva brukeren SER ved kald åpning skal vise mest mulig av det som faktisk er markert.

## 22. Appens ytre side (html/body) skal ALDRI scrolle — kun de to indre panelene (2026-09-11, issue #269)

Johann observerte doble scrollbarer på `/navnekandidater` i Chrome ved 100 % zoom — to
scrollbar-spor tett ved siden av hverandre, ikke sidemenyens og hovedinnholdets naturlige to (som
sitter langt fra hverandre, én ved x≈260px, én ved høyre kant).

**Første forklaring var FEIL — selvkorrigert samme runde (§16).** Første antagelse var en
100vh-vs-viewport avrundingskvirk (skjermens fysiske piksler som ikke deler seg jevnt på CSS-piksler
ved visse zoom-nivåer). `html, body { overflow: hidden }` ble lagt til på det grunnlaget — men Johann
oppdaget rett etter at bunnen av siden (pagineringskontrollen på `/begrepskandidater`, «Vis pr.
side»/sidetall) nå var permanent AVKUTTET og umulig å scrolle til, ikke bare kosmetisk dobbel-
scrollbar. Det var beviset på at forklaringen var feil: en brøkdels-piksel-avrunding kan ikke
forklare et konsekvent, MÅLBART tap på 48px av innhold.

**Den faktiske årsaken**: `.innhold` (`index.css`) har `height: 100%` OG `padding: var(--ds-size-6)`
(24px), men INGEN `box-sizing: border-box`. Nettleserens default `content-box` betyr at padding
legges UTENPÅ den angitte høyden — elementets faktiske rendrede høyde ble dermed alltid 100% + 2×24px
= 48px HØYERE enn `.layout` (målt: `.innhold.clientHeight` 768px mot `.layout.offsetHeight` 720px,
helt uavhengig av zoom). Dette hadde INGENTING med 100vh-avrunding å gjøre — det var en ren
boksmodell-feil, til stede på ALLE zoom-nivåer hele tiden. Før denne runden ble de 48 pikslene
absorbert (stygt, men funksjonelt) av at `body` fikk lov til å overflow scroll dem inn i syne — det
VAR "den doble scrollbaren" Johann så, ikke en synsvilling. Da `overflow: hidden` ble lagt til på
`html`/`body` uten å først fjerne selve overflow-ÅRSAKEN, forsvant scrollbaren, men de 48 pikslene
forble fysisk utenfor viewporten og ble nå util­gjengelige i stedet for bare stygt synlige — en reell
regresjon, ikke en forbedring, inntil dette ble oppdaget og rettet i samme runde.

**Retting**: `.innhold` fikk `box-sizing: border-box`, slik at `height: 100%` inkluderer paddingen i
stedet for å legge den utenpå. Bekreftet: `.innhold.clientHeight` er nå identisk med
`.layout.offsetHeight` (720 = 720), scroll til bunn av `/begrepskandidater` viser hele
pagineringskontrollen.

**Kartlagt (samme runde)**: dette er IKKE en side-spesifikk feil som må rettes 74 steder — `.layout`/
`.sidebar`/`.innhold` er ÉN delt struktur i `App.tsx`, brukt av HVER ENESTE rute i appen, så
boksmodell-feilen rammet alle sider likt, og fiksen retter alle likt. Sjekket for øvrig at appens
andre `overflow: auto`-bruk (kodevisning i `RettskildeDetalj.tsx`, kontekstpanel i
`TjenesteDetalj.tsx`/`KontekstPanel.tsx`, korte lister i `AvhengigheterFane.tsx`/`HandlingerFane.tsx`
m.fl.) er bevisst avgrensede indre scroll-bokser (`maxHeight` satt), ikke berørt av denne
boksmodell-sårbarheten. `.sidebar__nav` bruker `flex: 1`, ikke `height: 100%` + padding på samme
element — samme feilmønster gjelder den IKKE på samme måte, ikke sjekket videre utover det.

**Regel, to deler**:
1. Ethvert element som kombinerer en `height`/`width` basert på foreldrens størrelse (`100%`, eller en
   `flex`-fordelt størrelse) MED egen `padding`, MÅ ha `box-sizing: border-box` — ellers overflower
   det foreldren sin med nøyaktig paddingens størrelse, uansett zoom, alltid, ikke bare i grensetilfeller.
2. `html, body { overflow: hidden }` STÅR VED LAG som en permanent, defensiv sperre mot at den ytre
   siden noensinne kan scrolle — men den er en sperre, ikke en fiks. Legges en slik sperre til for å
   dekke over et symptom (en scrollbar), sjekk ALLTID om det faktisk fjerner ekte, tilgjengelig
   innhold FØR den landes — se selvkorrigeringen over for hvorfor det ikke er en retorisk øvelse.

## 23. Design-canvasen (2026-09-11) — hva den er, og hvor den bor

En hel-applikasjons design-gjennomgang (`design`-skillet i Claude Code) resulterte i 16 artboards
som dekker fundament, komponenter, alle 14 listesider + 8 detaljsider, og hvert avvikende mønster
(veivisere, rettskildelesing/tagging, KI-forslagskø, graf/tre-visualisering, dokumentvisning,
skjema, tjenestereise/søk, håndbokforfatting). Kilden ligger i `docs/design-canvas/` (16
`.dc.html`-filer + `canvas.json`) — sjekket inn som et varig øyeblikksbilde, ikke generert på nytt
ved behov, fordi verktøyets egen midlertidige arbeidsmappe og den publiserte lenken begge er
skjøre (økt-lokale, kan ryddes/miste eierskap). En interaktiv, redigerbar visning av samme innhold
er publisert som et Artifact; lenken står i `docs/design-canvas/README.md`.

**Canvasen er referanse, ikke kravspesifikasjon.** Den er skrevet for å vise HVORDAN noe skal se
ut og hvorfor, med ekte målte tall og faktiske kodesitater — men den binder ingenting alene. Det
canvasen fant og Johann besluttet, er destillert til §24–28 under; det er DE seksjonene som er
bindende, på samme måte som resten av dette dokumentet. Der canvasen viser et forslag som ikke er
besluttet ennå (VirksomhetDetalj-omstruktureringen, §28), sier §28 det eksplisitt.

## 24. Metatekst — en delt komponent for 12px hjelpetekst (issue #266, 2026-09-11, bygget samme dag)

**231 steder i koden bruker `--ds-font-size-1` (12px) direkte i en inline-stil**, fordi
`Paragraph`-komponentens egen `data-size`-skala aldri når ned dit (`xs` = 14px, `sm` = 16px, `md`
= 18px — ingen av dem er "metatekst"). Resultatet er 231 uavhengige steder som må endres samstemt
den dagen 12px-verdien endres, og ingen enkelt kilde å lese kontrakten fra.

**Regel**: enhver 12px-hjelpetekst (feltbeskrivelser, tabell-metadata, tidsstempler, `title`-aktig
sekundærtekst) skal gå gjennom én delt `Metatekst`-komponent, ikke en ny inline `fontSize`/
`--ds-font-size-1`-referanse. Komponenten er ren presentasjon (ingen egen logikk) — poenget er
étt sted å style om fra, ikke ny funksjonalitet.

**Bygget** (`entitet/Metatekst.tsx`): polymorf via en `as`-prop (default `Paragraph`, ellers
`as="span"`/`as="div"`/`as={Link}` osv.) — de 231 stedene var IKKE alle `Paragraph` i utgangspunktet
(mange var `span`, `div`, `li`, `nav`, `td`, `pre`, `ul`, `Link`, `Table.Cell`, `Textarea`, `button`,
`select` — en semantisk endring til `<p>` ville vært feil i f.eks. en `<nav>`-brødsmulesti eller en
tabellcelle). `style` spres ETTER komponentens egen default, slik at en eksplisitt `color` i kallerens
`style` fortsatt vinner — dette var selve mekanismen som rettet de resterende 52 % (120 av 231
opprinnelige forekomster) som manglet fargeparingen §6 krever: de fikk den nå gratis, uten at noen
måtte gå gjennom og legge den til manuelt.

**223 av 231 reelle bruksted migrert** mekanisk (et TypeScript-AST-basert skript i
`RegelIde.Web/scratch-transform.mjs`, kjørt og deretter slettet — se PR-historikken — fant hvert
JSX-element med `fontSize: 'var(--ds-font-size-1)'` i en INLINE `style={{...}}`, fjernet den
egenskapen, og omdøpte taggen). Verifisert med `tsc -b --noEmit` (0 feil) — en feil sammenkobling av
åpne-/lukketagger ville ha vist seg som en kompileringsfeil, ikke bare visuelt.

**8 steder IKKE mekanisk migrert** — samme farge/størrelse, men verdien kommer fra en TS-funksjon
som returnerer et style-objekt, ikke en bokstavelig inline `style={{...}}`:
- `entitet/KontekstPanel.tsx` sin `RAD_STIL`-konstant (én delt modulvariabel, brukt av
  KontekstPanel-radenes klikkbare knapp) — bevisst UTEN fargeparing: dette er en klikkbar
  lenke-rad, ikke dempet hjelpetekst, og skal ikke lyses ned med `neutral-text-subtle`.
- `tre/RettskildeTre.tsx` sine `rowType`/`markStyle`-funksjoner (7 forekomster) — se §30.

Begge er allerede DRY (én funksjon/konstant, ikke kopiert), bare via en annen mekanisme enn en
React-komponent — ikke tvunget om til `Metatekst` uten grunn.

**De to rå, ikke-token-baserte verdiene** (issue-kriterium 6): `Importer.tsx:133` (`0.75rem`,
samme pikseltall som `--ds-font-size-1`) migrert til `Metatekst` som resten. `index.css:129`
(`.sidebar__badge`, 10px) beholdt rå — det finnes ingen token under `--ds-font-size-1` (12px,
skalaens bunn), og det er en énslig, unik forekomst (et lite "kommer"-merke), ikke et gjentatt
mønster. Kommentert i selve CSS-en.

**Én reell, ubegrunnet inkonsekvens funnet og rettet** (issue-kriterium 5, kategori c):
`TjenesteDetalj.tsx` sin sidetittel var en rå `<h1 className="h1" style={{ fontSize:
'var(--ds-font-size-7)' }}>` — `className="h1"` pekte på en CSS-klasse som ikke finnes noe sted i
kodebasen (død), og `-7` (30px) var mindre enn de andre 7 detaljsidenes tittel (`Heading level={1}
data-size="lg"`, 36px) uten noen dokumentert grunn. Rettet til samme `Heading`-mønster som
BegrepDetalj/VirksomhetDetalj/HandlingDetalj/KodelisteDetalj allerede bruker.

## 25. Statusfarge-konsolidering — fire ulike domener, ikke én generisk funksjon (issue #267, 2026-09-11, bygget samme dag)

Seks lokale status→farge(+tekst)-konstanter ble funnet — men, rettet ved selve bygningen (under er
det som faktisk stemte, ikke det opprinnelige canvas-anslaget): **kun fire av dem er reell
duplisering**. `STATUS_FARGE` fantes i SEKS filer, ikke fire — men to av dem
(`AdministrasjonLovdataResynk.tsx`: `Pågår/Fullført/Feilet`, `KildefeilListe.tsx`:
`Ny/Kjent/Rettet-hos-oss/Venter-på-Lovdata`) har samme variabelNAVN men et helt annet nøkkelrom og
domene (synkroniseringsjobb-status, feilkø-status) — samme navn valgt uavhengig tre steder, ikke
duplisert kode. Konsolidert kun de fire med IDENTISK `Venter/Godkjent/Avvist`-skjema:

| Konstant | Reelt duplikat i | Ikke duplikat (samme navn, annet domene) |
|---|---|---|
| `STATUS_FARGE` (Venter/Godkjent/Avvist) | `VirksomhetKandidaterListe`, `Begrepskandidater`, `NavnekandidaterListe`, `BegrepDefinisjonRelasjonKo` (×4) | `AdministrasjonLovdataResynk`, `KildefeilListe` |
| `DOKUMENTTYPE_FARGE`/`VEILEDNINGSDOKUMENTTYPE_FARGE` (hjemmel/praktisk-råd/sjekkliste/kommentar) | `TjenesteVeiledning`, `Egenskapspanel` (×2) | `KommentarRedigering`s `DOKUMENTTYPER` (kommentar/retningslinje/instruks/håndbok — håndbok-SEKSJONENS type, et annet domene) |
| `STATUS_VISNING` (6-status entitetsstatus) | `TjenesterListe`, `HandlingerListe` (×2) | — |
| `KommentarStatus` (under_arbeid/til_godkjenning/publisert/må_revideres) | `RettskildeTre` (×1, ingen duplikat å konsolidere) | — |

**Johanns beslutning (2026-09-11, via spørsmålsverktøyet)**: konsolider PER REELT DOMENE, ikke til
én generisk «status → farge»-funksjon for alt. Bygget:

1. **Kandidatstatus** (`STATUS_FARGE` ×4) → `kandidater/KandidatStatusTag.tsx`.
2. **Dokumenttype** (×2) → `handbok/DokumenttypeTag.tsx`.
3. **Entitetsstatus** (`STATUS_VISNING` ×2) → flyttet inn i `entitet/StatusStepper.tsx` (samme fil
   som allerede eier `STATUS_VERDIER`) og eksportert derfra, ikke en ny, egen fil — se rettelsen
   rett under for hvorfor "gjenbruk StatusStepper sin fargekilde" var upresist formulert.
4. **`KommentarStatus`** (RettskildeTre) → EGEN, ikke slått sammen med de tre andre — reelt ulikt
   domene, ingen kodeendring.

**Rettelse ved bygging**: opprinnelig sto det her "gjenbruk `StatusStepper` sin egen fargekilde" —
upresist. `StatusStepper`s Tag-RAD farger etter POSISJON relativt til gjeldende steg (`accent`+fylt
for nåværende, `neutral`+fylt for passerte, `neutral`+outline for fremtidige; `Dialog`-bekreftelse
KUN på publisert → tilbaketrukket/arkivert) — det er en annen, posisjonsbasert fargelogikk enn det
`TjenesterListe`/`HandlingerListe` trenger (én enkelt Tag med FAST farge per statusverdi, uavhengig
av hva som er "gjeldende"). Det som faktisk lot seg dele var LABEL+FARGE-PARET for de seks
verdiene — flyttet til samme modul som `STATUS_VERDIER` (`entitet/StatusStepper.tsx`, eksportert som
`STATUS_VISNING`), ikke stepper-radens interne posisjonslogikk.

## 26. Mål tabelltetthet, ikke anta den (issue #267, 2026-09-11)

Reelt målt radantall (live API, 2026-09-11): Begreper=1, Brukere=7, Datasett=4, **Handlinger=1020**,
Kodelister=7, Tjenester=1, Vilkårstre=1 (samme datakilde som Tjenester), **Virksomheter=501**.

**Regel**: `data-density="compact"` på `Table` skal begrunnes med et reelt målt radantall for den
konkrete listen, ikke antas fordi «det er en liste». Med tallene over kvalifiserer per nå kun
Handlinger og Virksomheter — de seks andre listesidene har for få rader til at tetthet er et reelt
problem, og skal IKKE tvinges inn i samme mønster kun for konsistensens skyld (jf. §16, «mål det,
ikke anta det»).

## 27. `data-size="sm"` på ALLE knapper — appens faktiske, unntaksfrie konvensjon (issue #267, 2026-09-11, bygget samme dag)

**Rettet ved bygging**: det opprinnelige anslaget («57 av 241 mangler») var telt med en linjebasert
`grep`, som teller `<Button` og `data-size` per linje hver for seg — en `<Button` skrevet over flere
linjer (attributtene på egne linjer, et vanlig mønster i denne kodebasen) blir dermed en falsk
positiv når `data-size` står på en ANNEN linje enn `<Button` selv. Et skript som følger hele
åpne-tag-spennet (til den balanserte `>`, ikke bare linjen) ga et annet, korrekt tall: **kun 36 av
243** manglet reelt `data-size`. Rettet i denne runden (§27-implementeringen).

**Det finnes ingen `Button`-forekomst i hele appen med en annen `data-size`-verdi enn `sm`** — alle
243 (etter rettingen) er `sm`, null er `md`/`lg`/`xs`. Det er ikke «bruk `sm` i tette kontekster,
standard ellers» slik denne seksjonen opprinnelig antok (før noen faktisk telte) — appens etablerte,
eksepsjonsfrie konvensjon er ganske enkelt **`sm` alltid**, på enhver knapp, uansett kontekst. De 36
manglende var rene forglemmelser, ikke bevisste standardstørrelse-valg — bekreftet ved at samme
skjema-mønster (f.eks. et inline `type="submit"`-skjema i en detaljside) allerede hadde `sm` andre
steder i SAMME fil (`HandlingDetalj.tsx`, `VilkarstreDetalj.tsx`, `RettskildeDetalj.tsx` m.fl.).

## 28. Liste- og detaljsidemal — generisk mønster for alle 14 + 8 sider (issue #266/#267, 2026-09-11)

**Alle 8 nykartlagte detaljsider** (og reelt alle 14 listesider) bruker samme to strukturer, målt
ved full gjennomgang av hver enkelt fil — ikke antatt fra noen få eksempler:

- **Listemal**: søkefelt + evt. gruppering/filter øverst, `Table` (tetthet per §26), og — punktet
  som IKKE var konsistent ved gjennomgangen — en `Card`-basert tom-tilstand som skal vises alltid
  når listen er tom, ikke bare betinget rendret rundt en betingelse som glemmer selve Card-en (reell
  bug funnet og rettet i `VirksomhetKandidaterListe`/`NavnekandidaterListe`, issue #265).
- **Detaljmal**: brødsmulesti → faner (`Tab`) → `KontekstPanel`-grupper i sidepanelet. Antall
  KontekstPanel-grupper er IKKE nødvendigvis likt mellom entiteter — RettskildeDetalj har 5,
  TjenesteDetalj har 3 — det er riktig, ikke en inkonsekvens, når entitetene faktisk har ulikt
  antall relasjonstyper (§29 utdyper for RettskildeDetalj spesifikt).
- **Rettet (issue #272, 2026-09-11)**: `KodelisteDetalj.tsx` sin "Koder"-seksjon rendrer nå et
  `<Card>` uansett — den fulgte ikke Card-alltid-mønster over, samme bug som #265 rettet i
  `VirksomhetKandidaterListe`/`NavnekandidaterListe`. `DatasettDetalj.tsx` hadde IKKE denne bugen
  ved nærmere sjekk — den viser alltid sin standardverdi-rad med «—»-fallback, en annen, allerede
  korrekt løsning for en fast rad som alltid finnes (ikke en liste som kan være tom).

## 29. VirksomheterListe/VirksomhetDetalj — omstrukturert (issue #268, bygget 2026-09-11)

**Bygget, etter Johanns eksplisitte "gjør deg ferdig".** `VirksomheterListe` hadde tre fullt synlige
opprett-skjema (søk i Brreg / opprett med navn / koble eksisterende navn) alltid synlig over selve
katalogen — katalogen (hovedsaken) ble først synlig etter scroll. Alle tre skjemaene har individuelt
god begrunnelse — problemet var at de var flate, ikke at de fantes. Samlet nå bak én «+ Legg til
virksomhet»-knapp i sidens topplinje, som åpner en `Dialog` med de tre skjemaene som `Tabs`
(«Søk i Brreg» / «Kun navn» / «Koble til eksisterende») — ingen funksjon fjernet, kun progressiv
avdekking. Dialogen åpnes automatisk når siden nås med `?forslagNavn=` (fra en navnekandidat-rad),
slik at deep-linken fortsatt fungerer uten en ekstra klikk.

`VirksomhetDetalj` sine 8 flate seksjoner er samlet i 6 faner, gruppert etter hva seksjonen FAKTISK
svarer på (docs/32 §3 S1–S9), ikke bare for å redusere antallet:
- **Grunndata** — uendret (registrert navn/orgnr/forvaltningsnivå/overordnet enhet).
- **Navneformer** — uendret («Navneformer i rettskildetekst»).
- **Myndighet & relasjoner** — slår sammen tre tidligere seksjoner som alle svarer «hva styrer denne
  virksomheten»: Relasjoner til andre virksomheter, Myndighetstildelinger, Ansvarlig for. Hver
  beholder sin egen `<Heading level={3}>` inni fanen, siden de fortsatt er tre distinkte spørsmål.
- **Rettskilder** — «Fastsatt av denne virksomheten», bevisst IKKE slått sammen med Myndighet &
  relasjoner: «hvem styrer virksomheten» og «hvilke rettskilder den selv har fastsatt» er to ulike
  spørsmål (samme presisering som lå i canvaset).
- **Kandidater** — «Ventende kandidater», uendret.
- **Farlig sone** — uendret.

Verifisert: `tsc -b --noEmit` 0 feil, og kald visuell sjekk i nettleser av alle faner på begge
sidene — matcher docs/design-canvas/VirksomheterListe.dc.html og VirksomhetDetalj.dc.html sin
struktur (topplinje med tittel+knapp, søk/filter under, katalog synlig med én gang; brødsmulesti →
tittel+tagger → fanebar → faneinnhold).

## 30. Andre fontstørrelser enn 12px — reelle, dokumenterte mønstre, ikke tilfeldighet (issue #266, kriterium 4, 2026-09-11)

De 13 forekomstene av `--ds-font-size-2` til `-7` (utenom Metatekst/Heading) ble gjennomgått hver
for seg (§16 — ikke anta at «annerledes enn -1» betyr «galt»). Alle er reelle, gjentatte mønstre,
ikke tilfeldige enkeltvalg:

- **KPI-tall i et statistikk-kort** (`--ds-font-size-5` + `fontWeight: 600`): `TjenesterListe.tsx`
  sin `KpiKort` og `tjeneste/OversiktFane.tsx` sin `StatKort` — to lokale, ETT-fils-avgrensede
  hjelpefunksjoner med identisk tall-typografi, men ulik ramme (`StatKort` er klikkbar, `KpiKort`
  ikke; paddingen er ørlite ulik). Ikke slått sammen til én delt komponent — de er allerede DRY
  hver for seg (én funksjon, ikke kopiert kode inni selve funksjonen), og de to bruksstedene er
  reelt distinkte nok (klikkbar vs. ikke) at en tvungen felles komponent ville trengt en
  `onClick?`-forgrening uten særlig gevinst. Selve TALL-TYPOGRAFIEN (`-5` + `600`) er likevel
  konvensjonen for et KPI-tall i denne appen — bruk den, ikke en ny verdi, om et tredje sted trenger
  det samme.
- **Kommentar-/veiledningstekst rendret fra rå HTML** (`--ds-font-size-2`,
  `dangerouslySetInnerHTML`): `TjenesteVeiledning.tsx` (×2) og `vilkarstre/Egenskapspanel.tsx` (×1)
  — ekte, lesbart INNHOLD (forfattet i håndboken), ikke en hjelpetekst — riktig at det er ett hakk
  større enn metatekst (14px mot 12px). Konsekvent alle tre steder.
- **`tagging/TagTekst.tsx` sine to størrelser, nå forklart** (issue-teksten selv flagget disse som
  udokumenterte): `-4` (18px) er selve LESETEKSTEN — rettskildeteksten man tagger i, bevisst større
  for lesbarhet i en flate man bruker lenge. `-2` (14px) er tagge-VERKTØYETS EGNE hint-tekster
  («Marker tekst for å tagge den», valgt-utdrag-forhåndsvisning) — mindre, fordi det er UI-krom
  rundt leseteksten, ikke selve innholdet. To reelt ulike roller, ikke en tilfeldig forskjell —
  ingen endring gjort.
- **Rik-tekst-editorens skriveflate** (`--ds-font-size-3`, 16px): `handbok/MinimalEditor.tsx` sin
  `contentEditable`-overflate — samme størrelse som `Paragraph`s `sm`, et bevisst valg for en
  komfortabel skriveopplevelse (samme størrelsesfamilie som det ferdig-rendrede resultatet vises i,
  jf. punktet over).
- **Tolket struktur-forhåndsvisning** (`--ds-font-size-2`): `Importer.tsx` sin liste over tolkede
  noder (`{n.nummer} — {n.overskrift}`) — reelt innhold i en forhåndsvisning, ikke en hjelpetekst,
  derfor ingen fargedemping og ikke `Metatekst`.
- **Graf-node-etiketter** (`0.75rem`/`0.85rem`, betinget på nodetype): `graf/TjenesteGrafCanvas.tsx`
  — egen visuell kontekst (SVG-aktig node-canvas), samme prinsipp som RettskildeTre under.
- **RettskildeTre sitt 5-nivå typografiske system** (`rowType`/`markStyle`, `tre/RettskildeTre.tsx`):
  kapittel/underinndeling/paragraf/ledd/punkt har hver sin bevisste kombinasjon av størrelse
  (`-1`/`-2`), vekt og farge — allerede innholdsverifisert og dokumentert i
  `docs/design-canvas/RettskildeLesing.dc.html`. Beregnet i to rene funksjoner (ikke JSX-inline),
  derfor ikke mekanisk migrert til `Metatekst` (§24) — samme "allerede DRY via en annen mekanisme"-
  begrunnelse som `KontekstPanel`s `RAD_STIL`.

## 31. Strukturkanter i UI — én tabell, én kildevelger (issue #311, 2026-10-07)

**Én delt visning:** `src/strukturkant/StrukturkantTabell.tsx` viser strukturkanter overalt (VirksomhetDetalj,
GruppeMedlemmer på BegrepDetalj, og kategorietikettene i RettskildeDetalj/KI-køen). Kolonnene er faste:
**Utsagn** (visningsteksten med nodenavnene lenket der de står, §18) — **Avgrensning** (paragrafspenn via
`paragrafEtikett`, avgrensningstekst, egen gyldighet) — **Hjemmel / kilde**. Legg aldri en fjerde, lokal
kanttabell ved siden av; trengs en ny kolonne, legg den her.

**Fargeroller (låst, samme prinsipp som §15):**

| Hva | Farge | Hvorfor |
|---|---|---|
| Kategori (R/K/M/O/A/G/I/T) | `neutral` | En klassifisering, ikke en status. |
| Negativ polaritet | `warning` | «Kan IKKE instruere» skal ikke kunne leses som at relasjonen gjelder. |
| Forslag (`foreslatt_av_ai`) | `info`, med oppdagelseskilden i teksten | Ubekreftet påstand — skal ikke se validert ut. |
| «Ingen hjemmel» | `warning` (som §18) + kildetype-tag `neutral`, «(sekundær)» når dokumentasjonen er sekundær | Et forhold dokumentert på en nettside eller i en artikkel skal ikke kunne forveksles med en bestemmelse. |

**`KildeUtenforKorpusVelger`** (`src/strukturkant/KildeUtenforKorpus.tsx`) er den ene velgeren for kildetype og
dokumentasjon (primær/sekundær), brukt av relasjonsskjemaet og veiviserens steg 4. Ingen verdi forhåndsvelges
(CLAUDE.md §8). Med hjemmel skal kildefeltene stå tomme — skjemaene sperrer innsending når begge er fylt.

**Polaritet velges, aldri forhåndsvalgt** i relasjonsskjemaet (samme «ingen standardverdi»-regel som
KI-konverteringen, docs/33 §5.2). Tildelingsskjemaet («Legg til medlemskap/rolle») sender alltid `positiv`,
fordi det registrerer at virksomheten ER medlem/innehaver.

## 32. Områdefanen og ansvarsområder (issue #312, 2026-10-08)

- **Et registrert område (områdetype satt) åpner på fanen «Område»** i `BegrepDetalj` (`begrep/Omraderegister.tsx`):
  for en kommune først «Tilhørighet» (beregnet svar, egen kompakt tabell — ikke kanter), deretter «Hvem har ansvar
  her», «Består av», «Inngår i» med `StrukturkantTabell` (§31). Områdetype + kode vises som `neutral` tag på
  statuslinjen (`OmradetypeTag`) — en klassifisering, ikke en status.
- **Tilhørighetens statuser:** entydig = ingen tag; «Ikke entydig» = `warning` (flere kandidater, ingen valgt);
  «Mangler» = `neutral`. Samme regel som #314 skal bruke — velg aldri en kandidat i UI-et.
- **VirksomhetDetalj:** A-kantene fra virksomheten har egen seksjon «Ansvarsområder» i «Myndighet & relasjoner»
  (en tingrett har 10–40 kommuner som ellers druknet kompetanseradene).
- **[ENDRET, Johanns beslutning 2026-10-08] «Ingen hjemmel» vises bare når kanten heller ikke har en kildetype.** Har den
  en kilde utenfor korpus, vises kildetypen («Register», «Vedtekter», «Kgl.res. (sekundær)») i samme `warning`-tag i
  stedet — gjelder `StrukturkantTabell` og `GruppeMedlemmer`. Erstatter §31-raden «Ingen hjemmel + kildetype-tag».
- **Samlet godkjenning:** når området har forslag, vises «Godkjenn alle N forslag hjemlet i X» øverst på områdefanen —
  to klikk (knapp → «Bekreft»), fordi handlingen gjelder alle forslag med samme hjemmel, også i andre områder.
  Tilhørigheten merker en kandidat «Forslag» (`info`) når svaret hviler på en ikke-godkjent kant.
- **[ENDRET, issue #390] Seksjonene under tilhørigheten er erstattet av «Relasjoner» gruppert etter betydning (§47).**
- **[Ny, issue #345] «Sogner hit»:** `A sogner_til` (tingrett → lagsogn) vises ikke under «Hvem har ansvar her», men i
  en egen seksjon «Sogner hit». Seksjonen rendres bare når den har innhold, og det har den i praksis bare for lagsogn.
  En kommunes lagsogn og lagdømme står ikke som kant på kommunen. De avledes i tilhørigheten gjennom tingretten.

## 33. Kompetanse med motpart (issue #341, 2026-10-08)

- **Kompetansen har egen seksjon** øverst i «Myndighet & relasjoner» på VirksomhetDetalj: `strukturkant/KompetanseTabell.tsx`,
  gruppert på kompetansefamilie (overskrift `Heading level={4} data-size="2xs"` per familie, fast rekkefølge fra
  `FAMILIE_REKKEFOLGE`, «Beslutning / uten familie» sist) og med et `Select`-filter «Kompetansefamilie» når det finnes
  mer enn én familie. Hver gruppe er en vanlig `StrukturkantTabell` (§31) — ingen egen kanttabell.
- **Motparten står i utsagnsteksten**, ikke i en egen kolonne: «har klagekompetanse overfor X», fra motpartens side
  «Y har klagekompetanse overfor denne». Normformen står i teksten i parentes («(forskrift)»), selvregulering som
  «overfor seg selv (selvregulering)» — og noden lenkes da ikke til seg selv.
- **Fargeroller (låst, samme prinsipp som §31):** «Kan delegeres» / «Kan ikke delegeres», grunnlaget
  («Privatrettslig (eierskap)» / «Offentligrettslig») og familien er klassifiseringer → `neutral`. NULL vises ikke —
  «ikke angitt» er ikke en påstand.
- **Skjemaene:** «Legg til relasjon eller kompetanse» og veiviserens relasjonssteg lister R- og K-typer i én `Select`
  («Relasjon — …» / «Kompetanse (familie) — … overfor motparten»). Normform, grunnlag og «Kan delegeres?» starter på
  «Ikke angitt» (CLAUDE.md §8). Tildelingsskjemaene skiller **hjemmelsstedet** («Tildelt i paragraf», påkrevd) fra
  **avgrensningen** («Gjelder for …», valgfri).
- [Ny, #352] **Undertypen står i teksten**, som normformen: «har oppnevningskompetanse (valg) overfor …». Skjemaet tilbyr
  «Undertype» (Valg/Ansettelse/Utpeking/Oppnevning med verbet i parentes, Anke for overprøving) bare når typen har
  undertyper, med «Ikke angitt» som utgangspunkt. Familien heter «Oppnevning» (var «Personell»). En saksavhengig type (G
  «settes i den enkelte sak med») har antallet fra objektet i parentes i teksten — ingen egen tagg.
- [Ny, #355] **Avslutning speiler innsetting i skjemaet:** oppnevning tilbyr i tillegg «Utnevning («utnevner», embete)» og
  «Konstitusjon («konstituerer», midlertidig)»; avsetting tilbyr «Avsetting / Oppsigelse / Avskjed»; vedtak tilbyr «Tilbakekall». Samme
  regel: «Ikke angitt» som utgangspunkt, undertypen i parentes i utsagnsteksten. Forelegging finnes ikke lenger som K-type i lista.
  Ankeinstans-oppslaget (#355) har ingen egen visning ennå — det er et API-svar (`GET /api/virksomheter/{id}/ankeinstans`).

## 35. Utsagnsstatus: kunnskapsstatus og godkjenning som egne merker (issue #367, 2026-10-15)

- **To akser, to merker** (`strukturkant/Utsagnsstatus.tsx`, brukt i `StrukturkantTabell` §31): **kunnskapsstatus** (hvordan utsagnet er
  kommet fram) og **godkjenning** (hvem som har godkjent det). De slås aldri sammen til én tag.
- **Fargeroller (låst):** kunnskapsstatus er en klassifisering av metoden → `neutral` (Tekstfunn, Normalisering, Fortolkning, Avledet,
  Eksternt dokumentert, Foreldet); Uavklart og Omstridt → `warning`. NULL vises som «Ikke vurdert» (`neutral`) — docs/34 §3: eksisterende
  rader har ingen gjettet status. Godkjenning: forslag (maskinelt, manuelt, faglig vurdert) → `info` (som «Forslag» før), avvist →
  `danger`, godkjent → ingen tag (normaltilstanden, som «validert» før).
- **Delegering (#335):** tekstfunn og slutning skal aldri se like ut: «Kan delegeres (teksten)» / «Kan ikke delegeres (teksten)» /
  «Delegering ikke regulert» mot «Kan trolig delegeres (slutning)» / «Kan trolig ikke delegeres (slutning)». Alle `neutral`; ordet står i
  teksten, forklaringen i `title`. Erstatter §33-taggene «Kan delegeres»/«Kan ikke delegeres».
- **«Hjemmel endret – vurder på nytt»** (`warning`) når resynken har flagget kanten.
- **Skjemaet** «Legg til relasjon, kompetanse eller plikt»: «Delegering etter teksten» (Ikke vurdert / Uttrykkelig tillatt / Uttrykkelig
  forbudt / Ikke regulert) og, bare ved «Ikke regulert», «Slutning etter alminnelige regler» (Ingen slutning / Trolig / Trolig ikke).
  Ingenting forhåndsvalgt (CLAUDE.md §8).

## 34. Plikt overfor motpart og ordning (issue #353, 2026-10-09)

- **Pliktene har egen seksjon** «Plikter overfor motpart» i «Myndighet & relasjoner» på VirksomhetDetalj, rett etter
  kompetansen (motstykket til den): en vanlig `StrukturkantTabell` (§31), ingen egen kanttabell. P-kantene står ikke i
  «Organtilhørighet og andre strukturutsagn».
- **Modaliteten står i utsagnsteksten** i parentes, som normformen og undertypen (§33): «har samarbeidsplikt (skal) overfor X»,
  «(bør)». [ENDRET, #353-retting] Også fra motpartens side: «Y har avtaleplikt (skal) overfor denne — samarbeidsavtale»
  (modalitet og objekt beholdes; til-malen alene mistet dem). Ingen egen tag. NULL (teksten har ikke et modalverb) vises ikke — «ikke angitt» er ikke en påstand.
- **Kategoritaggen** «Plikt» er `neutral` (§31). **Aktørtypen «Ordning»** og **ordningstypen** (Trygdeordning/Fond/
  Tilskuddsordning, `OrdningstypeTag`) er klassifiseringer → `neutral`.
- **Skjemaet** heter «Legg til relasjon, kompetanse eller plikt». P-typene står i samme `Select` som «Plikt — «har
  samarbeidsplikt overfor motparten»». Velges en P-type: «Modalitet» (Ikke angitt / Skal / Kan / Bør, aldri forhåndsvalgt) og
  «Hva plikten gjelder» (objektet). Motparten er valgfri for P («Ingen motpart i teksten»), men da må objektet eller
  hjemmel-eId-en si hva plikten gjelder (samme krav som serveren). Typene filtreres på virksomhetens aktørtype
  (`strukturkant/plikt.ts`, `typerForAktortype`): en ordning får bare P og R «forvaltes av»; «forvaltes av» tilbys aldri en
  aktør (den krever en ordning). En ordning tilbys som motpart bare i P. **Veiviseren tilbyr ikke P** — `kobl-til-relasjon`
  slår bare opp R/K og har ingen modalitet (egen sak hvis det trengs).
- **Aktørtypevelgeren** har «Ordning»; når den er valgt, vises «Ordningstype» med «Ikke angitt» som utgangspunkt.
- **S6 på områdefanen for en kommune** (`begrep/Omraderegister.tsx`): seksjonen «Plikter overfor motpart» etter tilhørigheten —
  en kompakt tabell (beregnet svar, ikke kanter, som tilhørigheten §32): [ENDRET, #353-retting] «Retning» (Kommunen skal /
  Overfor kommunen — begge retninger vises), utsagnet, «Gjelder kommunen fordi» (direkte / via
  medlemskap i «X» / «X» — klasse uten registrert medlemskap, med hullet som `Metatekst`) og motparten. Motpartsstatus har
  tilhørighetens farger: løst (konkret/entydig) = ingen tag, «Ikke entydig» = `warning`, «Mangler» og «Ikke angitt» =
  `neutral`; hullet står som `Metatekst` under. Ingen kandidat velges. Uten plikter: metatekst «Ingen registrerte plikter
  gjelder kommunen.» — fraværet er svaret.

## 35. Tekst etter en punktliste — avslutningsnoden (issue #361, 2026-10-09)

- **Rekkefølgen er lovens:** innledning (leddets egen tekst, taggbar som før) → punktlista → teksten etter lista →
  (neste liste → tekst etter den …). `RettskildeDetalj` rendrer barna til den valgte noden med `Underinnhold`
  (`rettskilde/punktliste.ts`, `underordnetInnhold`), ikke punktene alene.
- **Avslutningen står uten innrykk og uten merke**, som vanlig tekst i leddet: den er fortsettelsen av leddet, ikke et
  nytt punkt. Den er en knapp med prikket understrek som velger avslutningsnoden — samme mønster som punktene (§ punktliste,
  #213), fordi en tagg må lagres mot noden teksten står i. Avslutningsnoder er taggbare når de er valgt.
- **I treet** (`RettskildeTre`) står avslutningen etter punktene, på punktenes innrykk, med tom markør og tekstutdrag.
- **Etikett** (`paragrafEtikett`): forelderens etikett + «, tekst etter punktene» («§ 10-2 andre ledd, tekst etter
  punktene»), med «(2)» for `avslutning-2`. Aldri bare «§ 10-2» — det ville sett ut som hele paragrafen.
- **Merknaden «leddets tekst over fortsetter etter punktlista»** (#213) vises bare når noden IKKE har en avslutningsnode,
  dvs. for rettskilder importert før #361 og ikke resynket.

## 36. Forslagskøen for strukturkanter (issue #313 / #374, 2026-10-15)

- **Én kø, ingen ny side** (#264): `strukturkant/Strukturforslagsko.tsx` står på KI-oppdagelsessiden (`/ki-oppdagelse`, menypunktet heter
  nå «Forslagskø: struktur og KI-oppdagelse») og erstatter den gamle lista over ventende KI-forslag. Den bruker kandidatbiblioteket
  (`useKandidatvalg`, `Massehandlingsrad`) og `StrukturkantTabell` (§31) med en `handlinger`-kolonne — ingen egen kanttabell.
- **Gruppert per hjemmel** i lukkede `Details` (flest forslag først). Per gruppe: «Godkjenn alle N» / «Avvis alle N» med to klikk
  (knapp → «Bekreft», som §32), og avkrysning + «Godkjenn/Avvis valgte».
- **Avvis sletter ikke** (#374): én valgfri begrunnelse over køen gjelder både enkeltavvisning og massehandling. «Vis avviste» (`Switch`)
  viser de avviste med «Avvist av X (menneske) dato: begrunnelse» i handlingskolonnen. Avviste vises ikke på aktør- og rettskildesidene
  (API-et har `visAvviste=true` for det). Merket `Avvist` er `danger` (§35).
- **Forhåndsvisning** per forslag: tre ettrads-`StrukturkantTabell` — fra-nodens side, til-nodens side og rettskildesiden — beregnet av
  samme `ByggVisningerAsync` som sidene. Aldri en egen tekstmal.
- **Tillit** (docs/33 §5.5): KI-forslag får `neutral` «Lav tillit (KI)» / «Middels tillit (KI)» (tilsyn); KI-forskriftskompetanse og
  mønsterforslag får ingen lapp. En klassifisering, ikke en advarsel (§21).
- **Lasterapporten** viser tall per kategori (nye, fantes som forslag, fantes godkjent, tidligere avvist, dubletter, ikke lastet), årsakene
  til det som ikke ble lastet, aktørene som ble navnekandidater (lenke til veiviseren) og en `info`-melding om de tidligere avviste.

## 38. Aktørsveip og generisk omtale (issue #378, 2026-10-16)

- **Ingen ny side** (#264). Aktørsveipet er knappen «1. Aktørsveip» ved siden av «2. Last forslag» i forslagskøen (§36). Rapporten viser
  antall per status i en tabell og aktørene i en lukket `Details` med status (`Tag` `neutral` — en klassifisering, §31), treff, binding
  eller kandidater og lenke til veiviseren. «Legg N i navnekandidatkøen» er et eget, eksplisitt klikk: sveipet i seg selv skriver ingenting.
- [ERSTATTET av §42, issue #394] **Veiviseren** får et femte valg i steg 2, «Generisk omtale — «styret», «retten», «departementet»» (`kandidater/GeneriskOmtale.tsx`).
  Øverst vises hvor termen alt brukes og hva den betyr per rettskilde (AC7), med Godkjenn/Avvis på foreslåtte bindinger i kandidatens
  rettskilde. Så «Bare marker som generisk» eller «Marker og bind for denne rettskilden»: referent (virksomhet, eller klasse/rolle), spenn
  (kapittel/paragraf, tomt = hele rettskilden), egen gyldighet («Gjelder fra/til», valgfri — vises som «gjelder fra …» i oversikten), hvor betydningen kommer fra (bestemmelse eller kilde utenfor korpus, `KildeUtenforKorpusVelger`)
  og kunnskapsstatus (`KUNNSKAPSSTATUS_VISNING`, med begrunnelse og tolkningsargumenter ved fortolkning). **Ingenting forhåndsvelges**
  (CLAUDE.md §8). En binding registrert i veiviseren er en menneskelig avgjørelse og lagres som godkjent. [ENDRET, #394/PR #398, Johann
  2026-10-26] Gjelder fortsatt for statusen: én-skjermen (§42) forhåndsutfyller grunnlaget, men godkjenningen velges alltid aktivt.
- **`NavneformgrunnTag`** viser `generisk` som «Generisk omtale» i `brand1` — en klassifisering, ikke en status, og alle de andre rollene er
  tatt (§15). Den finnes bare i visningen, ikke i `NavneformgrunnVelger`: en navneform for én virksomhet kan aldri være generisk.
- **Taggen i løpeteksten** følger bindingen: «styret» → [Generisk omtale] → referenten for den rettskilden og paragrafen. Uten godkjent
  binding står den ukoblet — ingen gjettet lenke. `resolveRef` i `TagTekst` har fått et valgfritt tredje argument, taggens id.
- **Node-etiketter i velgere:** paragrafens `nummer` er alt «§ 10» (ikke prefiks på nytt); ledd vises med paragrafen foran («§ 10 ledd 1»).

## 37. Oppgave/funksjon (issue #368, 2026-10-15)

- **Oppgavene har egen seksjon** «Oppgaver og funksjoner» i «Myndighet & relasjoner» på VirksomhetDetalj, rett etter «Plikter overfor
  motpart»: en vanlig `StrukturkantTabell` (§31). F-kantene står aldri i kompetanse- eller pliktseksjonen og ikke i «Organtilhørighet og
  andre strukturutsagn». Grunnen er regelen i begrepsmanualen (docs/profil/02 §F): en oppgave gir aldri kompetanse eller plikt overfor
  noen i seg selv, og en leser som ser «samordning» i kompetansetabellen, leser det som myndighet.
- **Rettskildesiden** har gruppen «Oppgaver hjemlet her» i relasjonspanelet, rett under «Strukturutsagn hjemlet her» (som ikke lenger
  tar med F). Samme radform (`Oppgave: …`).
- **Utsagnsteksten** har modaliteten i parentes og oppgaven (objektet), og det oppgaven gjelder etter tankestrek: «har samordningsoppgave
  (skal) beredskapsarbeid», «har sekretariatsfunksjon (skal) saksforberedelse — gjelder Stiftelsesklagenemnda». Ingen «overfor»: F har ingen
  motpart. Fra den andre siden beholdes modalitet og objekt («KNS har sekretariatsfunksjon (skal) saksforberedelse — gjelder denne»).
- **Kategoritaggen** «Oppgave» er `neutral` (§31), som de andre kategoriene.
- **Skjemaet** heter «Legg til relasjon, kompetanse, plikt eller oppgave». F-typene står i samme `Select` som «Oppgave — «har
  samordningsoppgave …»». Velges en F-type: «Modalitet» (aldri forhåndsvalgt, som P) og «Oppgaven» (påkrevd — knappen er av til den er
  fylt ut, samme krav som CHECK `ck_strukturkanter_oppgave_objekt`). «Oppgaven gjelder» (virksomhet) er valgfri. En ordning tilbys ikke
  F (`typerForAktortype`).

## 39. Utledet medlemskap på begrepssiden (issue #384, 2026-10-16)

- **Komponenten:** `begrep/UtledetMedlemskap.tsx`. `BegrepDetalj` viser den i fanen Relasjoner, over `GruppeMedlemmer`, når begrepet har
  `medlemskapsregel`.
- **Seksjonen** heter «Medlemmer (utledet av områderegisteret)». Den følger §16: `Card` er alltid rendret, `null` betyr at den laster og
  gir `Spinner`, og tabellen er kompakt og paginert (§9).
- **To kunnskapsstatuser, to merker (§35):** «Klassen:» viser tekstfunn, med lenke til hjemmelen. «Medlemskapet:» viser avledet. De to
  slås ikke sammen.
- **Hullene** er kommunene som ikke ble medlem. De står i en `warning`-`Alert` med en lukket `Details`, og aldri i tabellen.
- **Tom-teksten i «Virksomheter i gruppen»** sier at medlemskapet er utledet når klassen har en regel. «Ingen virksomheter er tildelt»
  ville vært en påstand om verden (CLAUDE.md §9).
- **`spenn_endret`** fra taggoppslaget vises som en ukoblet tagg, slik `ubundet` gjør (§38). Den får ingen gjettet lenke.

## 40. Aktøridentitet og veiviserens to nye steg (issue #385, 2026-10-16/23)

- **Lovens navn er overskriften, registeret er attributter.** VirksomhetDetalj sin fane Grunndata har tre kort i fast rekkefølge:
  «Identitet» (`virksomhet/Aktoridentitet.tsx`: gjeldende navneform med kunnskapsstatus og kilde, forslag til navneform og aktørtype
  med Godkjenn/Avvis), «Klassifisering» (forvaltningsnivå, aktørtype) og «Registerdata» (registernavn, orgnr, organisasjonsform,
  sektorkode, overordnet enhet, sist synkronisert). Registernavnet vises alltid under Registerdata, aldri som overskrift når det finnes
  en godkjent gjeldende navneform.
- **«Navneform mangler»** (`neutral` `outline`, som «Aktørtype uavklart») står ved overskriften og i aktørlisten når aktøren ikke har en
  godkjent gjeldende navneform. Overskriften er da registernavnet — det som finnes — og merket sier det. Et forslag er aldri navnet:
  «Navneforslag venter» er `info`.
- **Navneformer-fanen:** kolonnen «Status» viser kunnskapsstatus og godkjenning (§35-merkene; eldre rader uten godkjenning har ingen
  merke), «Kilde» viser hjemmelen der navnet står (rettskilde + «§ 2 ledd 1 punkt 1»), kilde utenfor korpus med alle lenkene, SNL, eller
  «Hjemmel mangler» (`warning`). Forslag har Godkjenn/Avvis; avviste vises med «Vis avviste forslag».
- **Veiviseren** (`pages/NavnekandidatVeiviser.tsx`) sier «aktør», ikke «virksomhet». Stegene er nøkler (`stegFor`), ikke faste numre:
  aktørsporet har sju steg (tekst, slag, aktør, utover navneform, «Hva bygger dette på?», «Hvor sikkert er det?», bekreft), generisk
  omtale seks («Hva betyr den her?» i stedet for aktør/tillegg; «Bare marker som generisk» fullfører i steg 3), klasse/rolle/område og
  «Ikke en aktør» to. Aktørtypen velges i steg 2 som radioknapper med «Vet ikke — la typen stå uavklart» som eget, eksplisitt valg.
  «Ikke en aktør» krever begrunnelse.
- **De to nye stegene er delte komponenter** (`kandidater/Utsagnssteg.tsx`, regler i `kandidater/utsagnsgrunnlag.ts` med tester):
  hjemmel i korpus (bestemmelsen der navnet står er merket «(her står navnet)», men forhåndsvelges ikke), kilde utenfor korpus (beskrivelse,
  `KildeUtenforKorpusVelger`, én eller flere lenker med «+ Legg til lenke») eller «Hjemmel mangler» (`warning`-`Alert`: lagres som
  uavklart med det som mangler). «Hvor sikkert er det?»: kunnskapsstatus (Select, «Ikke vurdert» først), godkjenning som radio
  (Faglig vurdert / Godkjent, ingen forhåndsvalgt) og begrunnelse (`Textarea`). Feilmeldingen står som `Metatekst` under steget, og
  «Neste» er av til steget er fullstendig.
- **Aktørlisten** har en lukket `Details` «Aktøridentitet: navneform og kilde fra lovteksten» (`virksomhet/AktoridentitetVerktoy.tsx`):
  tørrkjøring først, «Lagre …» som eget klikk, og en tabell med utfallet per aktør (samme mønster som aktørsveipet, §38).

## 41. Kildeform og disposisjonstype på rettskildelista (issue #395, 2026-10-23)

- **Én delt kilde:** `rettskilde/Disposisjonstype.tsx` (`DISPOSISJONSTYPER`, `DisposisjonstypeTagger`, `KildeformTag`). Ikke lag en lokal
  variant.
- **Fargeroller (låst):** disposisjonstypene er `neutral` — de sier hva slags vedtak kilden er, ikke om noe er riktig eller galt.
  Kildeformen vises bare når den er `kunngjort`, som `info` («Kunngjort»): konsolidert er normaltilfellet og får ingen merkelapp.
  Uklassifisert gir ingen merkelapp (tom celle), som en uspesifisert navneformgrunn (§15).
- **Filter:** to `Select` ved fritekstfilteret (Kildeform: Alle / Konsolidert / Kunngjort / Ukjent; Disposisjonstype: Alle / de ni / Uklassifisert),
  på fanene «Aktive rettskilder» og «Utenfor korpuset». «Ukjent» og «Uklassifisert» betyr at feltet mangler — ikke en gjettet verdi.
- **[Ny, #395 M5] `NedlagtTag`** (`virksomhet/NedlagtTag.tsx`): «Nedlagt (til ÅÅÅÅ-MM-DD)» som `warning` på aktørsiden og i aktørlisten for
  en aktør med `livsstatus = 'nedlagt'`, med perioden i `title`. [ENDRET 2026-12-03, se §61: «Nedlagt fra <dato>».] Samme rolle som en utgått navneform (§15): en nedlagt aktør skal aldri kunne
  leses som en som finnes i dag. Ikke forveksle med «sovende» (`aktiv = false` alene), som ikke sier at noe er nedlagt (CLAUDE.md §9).

## 43. Omfang på en etterfølger (issue #397, 2026-10-26)

- **Ikke hoved/del, men omfang** (Johann 2026-10-24 på #134): en avledet R etterfolger viser «Omfang: N lovdeler» som `neutral`-merke ved
  utsagnsteksten i `StrukturkantTabell`. Tallet kommer fra API-et (`omfang`), talt fra premissene; det lagres ikke og er ikke et felt.
  Kommentaren begynner med det samme tallet.

## 44. Ikke kontrollert mot kunngjort tekst, og utgått navn valgt etter dato (Johanns avgjørelser på #397, 2026-10-26)

- **«Ikke kontrollert mot kunngjort tekst»** som `warning`-merke i statuskolonnen på aktørens navneformer, når hjemmelen er en konsolidert
  `DEL/`-tekst fra før 2001 (Lovdata kan ha oppdatert departementsnavn i ettertid). Hindrer ikke godkjenning; forklaringen står i `title`.
- **«Sekundær kilde, utgått navn, valgt etter dato»** (`warning`) i stedet for «Sekundær kilde, utgått navn» når navnet er brukt av flere
  identiteter og svaret er valgt etter dato (`GeneriskKilde.tsx`).

## 45. Hovedetterfølger ukjent og erstattet aktør (Johanns avgjørelser 2026-10-27, #397)

- **«Hovedetterfølger ukjent»** (`HovedetterfolgerUkjentTag`, `warning`) ved «Nedlagt» på aktørsiden og i aktørlisten: et synlig hull, ikke
  en påstand om hvem som overtok. Regnes ut av API-et (`hovedetterfolgerUkjent`).
- **«Erstattet (duplikat)»** (`ErstattetTag`, `neutral`) på aktørsiden for en aktør med `erstattetAvId`. Aktørlisten skjuler slike.

## 42. Generisk omtale: kjeden i lovteksten og veiviseren på én skjerm (issue #394, 2026-10-24)

- **Kjeden vises alltid, aldri en rå id.** En tagg mot en generisk navneform viser «departementet» → [Generisk omtale] [kilde] → referenten,
  både i løpeteksten (`title`) og i taggraden under. Uten svar: «generisk omtale, ikke avklart», som tekst uten lenke. `resolveRef` i
  `TagTekst` kan derfor gi `href: null`: kjeden står, men har ikke noe lenkemål.
- **Én delt kilde for kilden til svaret:** `kandidater/GeneriskKilde.tsx` (`GeneriskKildeTagger`, `generiskKildeTekst`). Fargerollene er
  LÅST: «Binding» og «Standardregel» er `neutral` (hvor svaret kommer fra, en klassifisering); bindingens godkjenning følger §35 (faglig
  vurdert → `info`, godkjent → ingen merke); «Sekundær kilde» er `warning` (svaret bygger på Lovdatas felt, ikke en vurdert
  ressortfordeling — en slutning er ikke sterkere enn det svakeste premisset); «Ikke avklart» er `neutral` `outline` (som «Navneform
  mangler», §40). Ordene er profilsidens: standardregel, binding, avledet slutning, premiss, sekundær kilde. [Ny, PR #398-oppfølging]
  Når Lovdatas felt bruker et utgått departementsnavn og navnehistorikken fører det til aktøren, er merket «Sekundær kilde, utgått navn»
  (samme `warning`).
- **Veiviseren: generisk omtale er ÉN skjerm** (`kandidater/GeneriskEnSkjerm.tsx`), steg 3 «Hva betyr den her?», og erstatter de fire
  stegene fra §38/§40 (betydning, grunnlag, sikkerhet, bekreft). Et ord med standardregel, eller som alt er registrert som generisk, åpner
  rett her med en `info`-melding og «Behandle som noe annet». Skjermen har, i rekkefølge:
  1. Forklaring i klart språk med eksempel.
  2. «Hva betyr «‹ord›» her?» som radioknapper: standardregelen med svaret og kildemerkene (forhåndsvalgt når den løser — da lagres ingen
     binding), forslagene fra konteksten med grunnen som beskrivelse og et `neutral`-merke for hvor de kommer fra («Nevnt i samme
     rettskilde», «Ny aktør», «Navneform», «Bundet før», «Lovens departement»), og «Ingen av dem — bare marker som generisk».
     Standardregelen som ikke gir svar, står som `warning`-`Alert` med grunnen.
  3. Søk på tvers av aktører, klasser og roller med treff mens man skriver (fra to tegn, åtte treff, de som begynner med søket først).
  4. «Hvor gjelder det?»: hele rettskilden (med antall forekomster), bare paragrafen ordet står i, eller et annet spenn.
  5. «Detaljer: grunnlaget» i en lukket `Details` med sammendraget i tittelen. **Ferdig utfylt** (Johanns AK 4, avvik fra §38
     «ingenting forhåndsvelges»): hjemmel = bestemmelsen der ordet står, kunnskapsstatus «Fortolkning» med «Sammenhengen i loven» og en
     begrunnelse som sier hvor referenten er funnet. Avviket er bevisst: verdiene sier hvordan svaret ble funnet (ikke en påstand om at det
     er riktig), og de vises i tittelen.
  5b. [ENDRET, Johanns beslutning på PR #398, 2026-10-26] «Hvor sikkert er det?» (Faglig vurdert / Godkjent) står **synlig, utenfor
     «Detaljer»**, og **ingenting er forhåndsvalgt**: statusen er en menneskelig vurdering og velges aktivt. «Lagre bindingen» er av, med
     `Metatekst` «Velg hvor sikkert det er», til den er valgt. Før: «Faglig vurdert» forhåndsvalgt inne i «Detaljer».
  6. «Slik blir det»: leddet med ordet markert, kjeden med de samme merkene som rettskildesiden, kunnskapsstatus, og hvor bindingen gjelder.
  7. «Lagre bindingen» / «Marker som generisk». Kvitteringen er veiviserens «Dette skjedde» (§15) med lenke til rettskilden og referenten.
- **Ny aktør fra en navnekandidat:** et forslag med merket «Ny aktør» (en navnekandidat i samme rettskilde som inneholder ordet,
  «Styret for domstoladministrasjonen» for «styret») oppretter aktøren med bare navnet ved lagring. [ENDRET, #386] Navnet blir samtidig
  gjeldende navneform, hjemlet der kandidaten står, med bindingens godkjenning (docs/33 §5.11). Kvitteringen sier det, og at kandidaten
  står igjen i køen for type og andre navneformer.
- **[Ny, #386] Ny aktør med bare navn i navnekandidatveiviseren:** opprettes aktøren med «kun navn» i steg 3, blir navnet gjeldende
  navneform med grunnlaget og statusen fra «Hva bygger dette på?» og «Hvor sikkert er det?». Kvitteringen («Dette skjedde», §15) har en
  linje for det, og en linje til når hjemmelen ikke viser navnet («hjemmel mangler», velges på aktørsiden). Før: «Navneform mangler».

## 46. Fra fasiten, faglig vurdert (issue #387, 2026-10-27)

- **Merket** (`GodkjenningTag` i `strukturkant/Utsagnsstatus.tsx`): en kant med godkjenning `faglig_vurdert` og oppdagelseskilde
  `fasit:<fil>:<id>` viser «Fra fasiten, faglig vurdert, ikke uavhengig kontrollert» i stedet for «Faglig vurdert». Samme `info` som andre
  ventende (§35, fargen er låst per betydning); teksten skiller dem. `title` har fil og id og sier at fasiten er kontrollert i #309 og
  juristrundene, men ikke av to uavhengige menneskelige jurister (docs/profil/03 §10).
- Hele teksten står synlig, ikke bare i `title`: AK 4 krever at en leser ser at vurderingen ikke er uavhengig kontrollert.

## 47. Område og tilhørighet på aktørsiden, og relasjonene på områdesiden (issue #390, 2026-10-27)

- **Fanen «Område og tilhørighet»** (`virksomhet/OmradeOgTilhorighet.tsx`) vises på VirksomhetDetalj for et rettssubjekt. Den har først en
  linje med territoriet (lenke, `OmradetypeTag`, kunnskapsstatus). Deretter kommer en kompakt tabell med to kolonner, «Hører til» og «Svar,
  status og kjede», og til slutt «Medlem av klasser».
- **Hvert svar** har lenke til noden og `KunnskapsstatusTag` (§35). Statusen er aldri sterkere enn det svakeste premisset: et svar som
  hviler på en kant som ikke er vurdert, er «Uavklart» (`warning`), ikke «Avledet». Under svaret står «Svakeste premiss: «‹kant›»
  (‹status›)» som `Metatekst`. «Forslag» (`info`) vises når et premiss ikke er godkjent.
- **Kjeden** står i en lukket `Details` («Kjeden (N premisser)»), med premissene i rekkefølge i `StrukturkantTabell` (§31). Ingen egen
  kanttabell.
- **Rubrikkstatus** følger tilhørigheten (§32): «Ikke entydig» `warning`, «Mangler» `neutral` med hullet som `Metatekst`. Rettssted kan
  ha flere svar (`flere`). Det får ingen tag.
- **Relasjonene på områdesiden** (`begrep/Omraderegister.tsx`, `OmradeRelasjoner`) erstatter «Hvem har ansvar her», «Sogner hit», «Består
  av», «Inngår i» og «Andre strukturutsagn». Gruppene er sortert etter betydning: Er territoriet til, Ligger i ‹type›, Domstol (tingrett),
  Rettssted for, Tingretter som sogner hit, Statsforvalter, Lagmannsrett, Regionalt helseforetak, Består av ‹typer›, Andre.
- **Hver gruppe** har overskrift (`Heading level={4} data-size="2xs"`) og den tekniske kategorien som `Metatekst`. Under står én
  `StrukturkantTabell` med den andre noden i første kolonne (`utsagn`-propen, kolonnenavn fra gruppen) og kilden i egen kolonne. Mønsteret
  er det samme som kompetansefamiliene (§33).
- **Grupperingen bruker aldri navnet på aktøren.** Den bruker områdetypen (`StrukturnodeDto.omradetype`), kanttypen og oppdagelseskilden
  (`monster:inndeling-*` for tingretten).

## 48. Kompetanse via klasse eller rolle på aktørsiden (issue #418, 2026-10-29)

- **Komponenten:** `virksomhet/KompetanseViaKlasse.tsx`. Den står i seksjonen Kompetanse på VirksomhetDetalj (fanen «Myndighet &
  relasjoner»), under den direkte kompetansen (§33), med overskrift `Heading level={4} data-size="2xs"` «Via klasse eller rolle (avledet)».
- **Tabellen** har tre kolonner: «Utsagn» (K-kantens tekst med lenker, `KanttekstMedLenker`), «Via» (klassene og rollene i veien, med pil
  mellom og nodetypen i parentes som `Metatekst`) og «Status og kjede».
- **Status og kjede** følger §47: `KunnskapsstatusTag` som aldri er sterkere enn det svakeste premisset, «Forslag» (`info`) når et premiss
  ikke er godkjent, «Svakeste premiss:» som `Metatekst`, og kjeden i en lukket `Details` med den delte `StrukturkantTabell` (§31).
- **Motsatt retning** («Andres kompetanse overfor klassen eller rollen») vises bare når det finnes treff, i en egen tabell med samme
  kolonner.
- **Hull** (klasser med kompetanse uten avgjort medlemskap) står som `Metatekst` under tabellene, aldri som rader.
- **Kategoriforklaringen** for K og I i `StrukturkantTabell` sier at en klasse som innehaver leses distributivt.

## 49. Funn til vurdering (issue #429, 2026-10-30)

- **Ordbruk (låst, #429 AK5):** «funn til vurdering», aldri «feil» eller «avvik». Et funn er en observasjon fra modellen med kilder.
- **Én delt kilde** for tekstene og merkene: `funn/FunnVisning.tsx` (`FunnStatusTag`, `FunnKategoriTag`, `KiVurdertTag`, `FunnMerker`,
  `FunnTekst`, `OffentligFunn`). De rene funksjonene (punktlister i teksten, Lovdata-lenken) står i `funn/funnTekst.ts`, med vitest.
- **Fargerollene (låst per betydning, §15/§25/§35):**
  - kategori og undertype er en klassifisering → `neutral`;
  - oppdaget og juristvurdert er ventende → `info`;
  - godkjent for publisering → `success`, som «Godkjent» i `KandidatStatusTag`;
  - forklart bort → `neutral`: det er en avklaring, ikke en feil, og `danger` er forbeholdt avvist;
  - «Kilde endret – vurder på nytt» og premissporten («Etterfølger ikke vurdert», «Premiss ikke vurdert») → `warning`.
- **KI-juristvurdering** vises med hele teksten synlig, «Juristvurdert av KI-agent, ikke kontrollert av menneskelig jurist» (`neutral`),
  som fasitmerket i §46. Det samme står på nettsiden.
- **Sidene:** `/funn` (listemalen i §28: søk, kategori- og statusfilter, kortet vises alltid), `/funn/ny` (registrering, ingenting
  forhåndsvalgt) og `/funn/:id` (detaljmalen i §6/§14: brødsmulesti, H1, merkene på linje 2, seksjoner som `Card`). Menypunktet står ved
  Kildefeil under Administrasjon.
- **Tetthet:** vanlig, ikke `compact` — fem funn i PR 1 (§26). Når maskinregelen for utgåtte aktører (#429 PR 2) gir rundt 770 funn, skal
  tettheten og grupperingen per aktør i `Details` (som forslagskøen i §36) vurderes på nytt. [#429 PR 2, 2026-10-31] Ikke endret ennå:
  tørrkjøringen gir 699 funn, men de lastes først når Johann kjører `?skriv=true`. Lista henter premissmanglene i to oppslag for hele
  lista, så den tåler mengden; valget av tetthet og gruppering ligger hos Johann. Bestemmelseskolonnen viser de tre første og «og N til»
  (et maskinfunn kan peke på 69 bestemmelser); hele lista står på detaljsiden.
- **Godkjenning for publisering og tilbaketrekking** bekreftes i en `Dialog` som viser nøyaktig teksten som publiseres (§14, kritiske
  overganger). Knappen vises bare for publiseringsansvarlige; andre ser `Metatekst` om hvem som kan godkjenne, og om lista er tom.
- **Forhåndsvisningen** («Slik blir det på nettsiden») bygges av det samme objektet eksporten skriver, aldri av en egen mal.
  `nettside/funn/index.html` følger samme rekkefølge og ord. [ENDRET, kaldsjekken 2026-10-30] Metalinjen sier «Ikke godkjent for
  publisering» før godkjenning og «Godkjennes for publisering <dato>» i dialogen — et funn som ikke er godkjent, skal aldri se godkjent
  ut. Stopper premissporten på etterfølgerkanten, står «Etterfølger: ikke vurdert» i forhåndsvisningen, ikke navnet.
- [Ny, #429 PR 2] **Maskinfunn på detaljsiden:** bestemmelsene viser det ordrette sitatet (`quoteExact`) som `Metatekst` i anførselstegn,
  og målvedtaket til et endringsvedtak står i samme tabell med rollen «Målvedtak». Funn om en utgått aktør uten etterfølgerkant får et
  eget felt i juristvurderingen, «Etterfølger: hvem har oppgaven i bestemmelsen nå, eller er det ukjent?». Det lagres som vurderingspunktet
  «Etterfølger» og står i etterfølgerlinjen i forhåndsvisningen og på nettsiden (`etterfolgerlinje` i `funn/funnTekst.ts`), ikke også i
  lista over vurderingspunkter. Uten det stopper premissporten med «Etterfølger ikke vurdert» (`warning`).
- [Ny, #429 PR 3, 2026-11-02] **Maskinregel og hjemmel:**
  - Et funn som en maskinregel har forklart bort (`vurdertAvType = 'maskinregel'`), får merket «Forklart bort av maskinregel, ikke av
    jurist» (`neutral`). Hele teksten står synlig, som KI-merket, så det ikke leses som en juristvurdering (CLAUDE.md §9).
  - Statusforklaringen for «Forklart bort» sier ikke lenger «Juristen har …». Premissporten vises ikke på et funn som er forklart bort,
    fordi det ikke skal publiseres (kaldsjekken 2026-11-04).
  - Premissmangelen R9 får merket «Hjemmelsloven kan være opphevet» (`warning`, premissporten), også på funn som bare er oppdaget.
  - Juristvurderingen får feltet «Hjemmel: har vedtaket fortsatt virkning når hjemmelsloven er opphevet?». Det lagres som
    vurderingspunktet «Hjemmel» (`HJEMMEL_OVERSKRIFT`, `delPremissmangler` i `funn/funnTekst.ts`).
- [Ny, #429 PR 4, Johanns avgjørelser 2026-11-04] **Avgiverformel, gjenåpning og avvist kildefeil:**
  - Undertypen `avgiverformel` vises i kategorimerket som «Utgått aktør: bare i avgiverformelen» (`neutral`, en klassifisering, som de
    andre undertypene). Funnene står sist i lista; rekkefølgen kommer fra API-et, ikke fra en sortering i klienten. Undertypen kan ikke
    velges ved registrering (`UNDERTYPER`), fordi den er maskinregelens klassifisering.
  - Et gjenåpnet funn viser «Gjenåpnet: ‹begrunnelse›» i vurderingskortet og «Gjenåpnet av X ‹tid›; maskinregelen forklarer det ikke bort
    igjen» i `Metatekst`. Merket «Forklart bort av maskinregel» forsvinner, fordi `vurdertAvType` nulles. Det er ingen knapp for å gjenåpne;
    kallet gjøres i API-et (`POST /api/funn/{id}/gjenapne`).
  - Kildefeillista har statusen «Avvist» (`danger`, som avvist ellers i appen). Under merket står `Metatekst` med hvem som avviste, når og
    begrunnelsen (CLAUDE.md §9: maskin eller menneske). Det er ingen knapp; kallet er `POST /api/kildefeil/{id}/avvis`.
- **Rettskildesiden:** gruppen «Funn til vurdering (N)» i kontekstpanelet. Aktørsiden er ikke endret i PR 1, fordi en annen sak skal
  omarbeide den.

## 50. Aktørkøen (issue #440 PR 1, 2026-10-31)

- **Ett godkjenningssted for nye aktører** (Johann 2026-10-30): `pages/AktorKo.tsx` på `/aktorko`. Menyen: gruppen «Virksomhetskatalog»
  heter «Aktører» (som veiviseren, §40) og har «Aktører» og «Aktørkø». «Navnekandidater» og «Virksomhetskandidater» er tatt ut av
  «Forslag og kandidater». `/navnekandidater` omdirigeres til køen (`?rettskildeId` følger med; andre filtre går til den flate lista),
  og den flate lista står som historikk på `/navnekandidater/historikk` med en `info`-`Alert` øverst. `/virksomhet-kandidater` står som
  rute.
- **Telleren i menyen** er `Badge` (`variant="tinted"`, `neutral`): første bruk av komponenten (§0). Den viser antall navn i køen og
  vises ikke mens tallet lastes eller når kallet feiler. En gjettet 0 vises aldri.
- **Oppsettet** følger skissen (visning c): brødsmulesti, H1, `Metatekst`-ingress, så kortet «N ventende navnekandidater, fordelt» med én
  kompakt tabell (rute, de hyppigste ordene, forekomster, rettskilder, hvor ruten havner) og en lukket `Details` med de hyppigste ordene.
  Ingen egne tallruter: tabellen bærer tallene (ingen ad hoc-CSS, §7). Grupperingsregelen står i en lukket `Details`.
- **Køen** er én lukket `Details` per navn i et `Card` (samme mønster som forslagskøen, §36), paginert (§9). Detaljen hentes først når
  raden åpnes. Filtrene er `Chip.Radio` (første bruk): Alle / Flere forekomster / Har hjemmelforslag, og `Chip.Removable` for
  rettskildefilteret. Søket går i navn og varianter.
- **Fargerollene (låst per betydning, §15/§25/§35):** «Samme ord» og «Bøyning (−et)» er `neutral` (en klassifisering av regelen);
  «Forslag: genitivforledd» og hjemmelforslaget er `info` (ubekreftet forslag, ingen har vurdert det); «Hjemmel for aktøren mangler» er
  `warning` (et synlig hull, som på aktørsiden); «Veiledning, kan ikke være hjemmel» er `neutral`. Kunnskapsstatusen på forslaget bruker
  `KunnskapsstatusTag` (§35).
- [ERSTATTET i PR 2, se under] **Ingen knapper som skriver i PR 1.** Godkjenningen (aktør, navneform, hjemmel og tagger i én transaksjon,
  ingenting forhåndsvalgt) kom i PR 2.
- **[Ny, #440 PR 2, 2026-11-05] Godkjenningen** står under hjemmelkortet i hver detalj (`kandidater/AktorkoHandlinger.tsx`, regler i
  `kandidater/aktorkoGodkjenning.ts` med vitest). Fire radiogrupper uten forhåndsvalg: «Hva er ‹navn›?» (Aktør / Klasse / Rolle / Område, med
  en beskrivelse hver), «Navnet, slik det står i teksten» (skrivemåtene), «Hjemmel for at ‹den› finnes» (forslagene og «Hjemmel mangler»), og
  «Hvor sikkert er det?» (Faglig vurdert / Godkjent). For klasse, rolle eller område uten hjemmel kommer «Hvor gjelder ‹den›?» (rettskildene
  der navnet står, eller hele korpuset). Knappen «Godkjenn «‹navn›»» er av med `Metatekst` som sier hva som mangler.
- **Radioknapper i `Fieldset`, aldri i `Field`.** I en `Field` peker alle etikettene på den første knappen: i kaldsjekken 2026-11-05 valgte et
  klikk på «Klasse» «Aktør». `Fieldset` + `Fieldset.Legend`, som `GeneriskEnSkjerm`. [ENDRET 2026-11-05] Veiviseren og de andre stedene
  med samme mønster er rettet; regelen gjelder hele frontenden, se §51.
- **Kvitteringen** er veiviserens «Dette skjedde» (§15): `success`-`Alert`, varslene som `warning`-`Alert`, linjene som `Metatekst`, og «Se
  aktøren ↗» / «Se begrepet ↗». Raden blir stående med `Tag` `success` «Behandlet: godkjent» (eller «ikke en aktør», «koblet») til køen leses
  på nytt; en godkjenning flytter ikke lista under brukeren.
- **Andre handlinger** i en lukket `Details` under skjemaet: «Ikke en aktør» (begrunnelse påkrevd), «Koble til en aktør som finnes»
  (`VirksomhetVelger`, skrivemåte, navneformgrunn uten forhåndsvalg; `warning`-`Alert` ved utgått navn, kortform og nedlagt aktør), og «Tagg
  alle som generisk omtale» per ord (Tørrkjør → tallene som `Metatekst` → «Lagre: tagg N som generisk omtale» som eget klikk). Samme
  tørrkjøring står i fordelingens tabell over de hyppigste ordene, for ord på rutene generisk ord og aktørkøen.
- **Skill ut / Ta med** er `tertiary`-knapper ved varianten og ved genitivforslaget. En variant tatt med av et menneske har `neutral`
  «Tatt med (menneske)», og et navn med manuell gruppering har `neutral` «Gruppert av menneske» i raden og «Tilbakestill grupperingen».
- **Hjemmelkortet (Johanns avgjørelser 2026-11-01):** under `warning`-`Alert` «Hjemmel for aktøren mangler» står `Metatekst` «ikke funnet av
  regelen; andre lover og vedtekter er ikke søkt». Under et forslag står «Hjemmelen står i § X; forekomstene i § Y.» som `Metatekst` (nøytral
  opplysning, ikke varsel). Et treff forleddssperren stoppet, står som `Metatekst` «Ikke forslag (bhl § 5 første ledd): forleddssperre:
  «felles samarbeidsutvalg» er et annet navn enn «samarbeidsutvalg»».
- **Én delt kilde for rutenavnene:** `kandidater/aktorkorute.ts` (`AKTORKORUTE_TEKST`, `utenforAktorkoenTekst`, med vitest). Sveipene
  (historikklista, rettskildesiden, aktørsveipet i forslagskøen, KI-oppdagelsen) viser med den hvor mange treff som var kjente ord og ikke
  ble lagt i køen. Aktørsveipet viser «Ikke i køen: ‹rute›» under statusen.
- **[Ny, Johanns avgjørelse 2026-10-31, valg 2 i PR #444] Unntak i aktørsveipet: generisk ord uten binding.** «kommunen» med status
  «Generisk uten binding» og ruten «Generisk ord» blir fortsatt navnekandidat, så «Behandle»-lenken til én-skjermen for generisk omtale
  (§42) står i raden slik den gjorde før #444. Navnekandidaten havner ikke i aktørkøen (køens ruting sender den til «Generisk ord»).
  Raden får ikke «Ikke i køen», og `Metatekst` ved «Legg N i navnekandidatkøen» sier hvor mange som er generiske ord. Alle andre kjente
  ord, også bøyningsformer av et generisk ord, holdes utenfor. Regelen er delt: `blirNavnekandidatIAktorsveipet` i
  `kandidater/aktorkorute.ts` speiler `AktorsveipRad.BlirNavnekandidat` i tjenesten. Gjelder bare aktørsveipet, ikke lasteren.

## 51. Radiogrupper i `Fieldset`, aldri i `Field` (#440, Johanns avgjørelse 2026-11-05)

- **Regelen:** en gruppe `Radio` (eller `Checkbox`) står i `Fieldset`, med `Fieldset.Legend` når gruppen har en synlig etikett. `Field` er for
  ett felt med én etikett (`Select`, `Textfield`, `Combobox`).
- **Hvorfor:** `Radio` og `Checkbox` er selv en `Field` (`<ds-field>` med input og etikett). Står flere av dem i en ytre `Field`, kobler den
  ytre alle etikettene til den første knappen, og et klikk på en etikett velger den første. Funnet i aktørkøen (§50, «Klasse» valgte
  «Aktør»).
- **Gruppe uten synlig etikett:** `Fieldset` med `aria-label` lik spørsmålet i overskriften over («Hva slags ting er dette?»), ikke en ny
  `Legend`. Da er skjermbildet uendret, og gruppen har et navn for skjermleser.
- **Rettet 2026-11-05:** 17 grupper i 6 filer (16 radiogrupper og én gruppe avkrysningsbokser): `NavnekandidatVeiviser.tsx` (7),
  `Utsagnssteg.tsx` (3: grunnlaget, tolkningsargumentene og godkjenningen i `SikkerhetSteg`), `BehandleGruppeDialog.tsx` (3),
  `GeneriskOmtale.tsx` (2), `NodetypeVelger` i `begrep/Nodetype.tsx` (1) og `LeggTilVirksomhetRelasjonForm.tsx` (1).
- **Kaldsjekket i veiviseren** (5373 mot API på 5387, ingenting lagret): et klikk på etiketten velger knappen den står ved, i «Hva slags
  ting er dette?», «Hva slags aktør?», «Hvilken aktør?», grunnlaget og godkjenningen. De andre filene er ikke klikket i nettleseren; de har
  samme endring og er dekket av testen under.
- **Vakt:** `design/feltgrupper.test.ts` leser alle `.tsx`-filene (`import.meta.glob` med `?raw`) og feiler med fil og linje for hver
  `Radio` eller `Checkbox` i en `Field`. Regelen står i den rene modulen `design/feltgrupper.ts` (§17). Testen fant de 17 før rettingen.

## 52. Den samlede aktørsiden (issue #441, Johanns avgjørelser 2026-10-30 og 2026-11-01)

- **Fanene:** Oversikt (standard) | Grunndata | Navneformer | Område og tilhørighet (rettssubjekt) | Etter kategori | Kandidater | Farlig sone.
  «Etter kategori» er den gamle «Myndighet & relasjoner» med tabellene per kategori, og beholdes. Fanen «Rettskilder» (fastsatt av) og
  seksjonen «Ansvarlig for» er tatt ut: begge er merker og filtre i rettskildelista. Hver fane henter sitt eget når den åpnes; oversikten gjør
  to kall (`/hjemmel` og `/rettskilder`) i stedet for sju.
- **Oversikten** har tre kort i fast rekkefølge: «Hjemmel for aktøren» (`virksomhet/AktorHjemmelKort.tsx`), «Identitet» (§40) og «Andre
  rettskilder aktøren står i» (`virksomhet/AktorRettskilder.tsx`).
- **Hjemmelkortet er uthevet** med `Card data-color="accent" variant="tinted"` (første bruk av `variant="tinted"`). Det er det eneste uthevede
  kortet på siden. Innhold: et `neutral`-merke for hvor regelen fant hjemmelen («Opprettelsesvedtak», «Navneform med hjemmel for aktøren»,
  «Navneformens hjemmel er et organiseringsvedtak»), lenke til bestemmelsen, disposisjonstypene (`DisposisjonstypeTagger`, §41), sitatet i
  kursiv, og en tabell med navneformen og R oppretter, hver med `KunnskapsstatusTag` og `GodkjenningTag` (§35). `hjemmel_art` vises som
  `neutral`-merke («Oppretting» / «Navnevedtak»).
- **«Godkjenn hjemmelen»** er én knapp (`POST /api/virksomheter/{id}/hjemmel/godkjenn`) med `Metatekst` som sier hva som godkjennes. Når
  regelen ikke avgjør `hjemmel_art` (kilden er både oppretting og navneendring, eller bare omorganisering), står en radiogruppe i `Fieldset`
  (§51) uten forhåndsvalg, og knappen er av til den er valgt. «Alle N utsagn om aktøren i vedtaket» står i en lukket `Details` med
  `StrukturkantTabell` (§31) og «Godkjenn alle N» med to klikk (§32). Vedtaket står ikke på nytt i rettskildelista.
- **Hullet:** `warning`-`Alert` «Hjemmel for aktøren mangler» (låst tekst, #441) med samme `Metatekst` som i aktørkøen (§50). «Mest omtalt i
  (ikke hjemmel)» viser rettskilden, bestemmelsen, antall utsagn og taggede forekomster og sitatet. Står flere likt øverst, vises alle. «Det som
  finnes» er en tabell med klasse (lenke, klassens hjemmel og to `KunnskapsstatusTag`, klassen og medlemskapet, som §39) og register («Registerdata»
  `neutral`, eller kantens kunnskapsstatus).
- **Rettskildelista:** filtre som `Chip.Radio` (som §50) med antall: Alle, Med utsagn, Venter, (Direkte, Via klasse når aktøren har treff via
  klasse), Ansvarlig departement, Fastsatt av, Navnet tagget; tomme filtre vises ikke. Tabellen er kompakt med fast layout og paginert (§9).
  Kolonnene er Rettskilde, Forhold (merkene), Komp., Plikt, Oppgave, Annet og Venter. Radtittelen er en `tertiary`-knapp med ▸/▾ og
  `aria-expanded`; den utfoldede raden er en egen tabellrad over alle kolonnene.
- **Fargeroller (låst per betydning, §15/§31):** «Ansvarlig dep. (Lovdata, sekundær)», «Fastsatt av», «Navnet tagget N» og «Via klasse» er
  `neutral` (klassifiseringer). Kilde utenfor korpus er `warning` med kildetypen, som i `StrukturkantTabell`. Lovdatas «Ansvarlig departement» er
  et merke for en sekundær kilde og aldri et utsagn: det teller ikke i noen kolonne.
- **Utfoldet rad:** direkte utsagn i `StrukturkantTabell` med Godkjenn/Avvis per ventende utsagn og «Godkjenn alle N» (to klikk; bare aktørens egne
  utsagn i rettskilden, `POST …/rettskilder/{rettskildeId}/godkjenn-alle`), «Åpne rettskilden», og `Metatekst` om navnetreff og navneformforslag som
  venter (behandles på sine faner). Uten utsagn sier `Metatekst` hvor forholdet kommer fra. Via klasse: `Treffliste` fra §48 (status, svakeste
  premiss, kjeden) og lenke til klassen der forslagene godkjennes.
- **Gruppene for en kommune** står som en overskriftsrad «Direkte» / «Via klasse (avledet)» i tabellen. Hullene fra oppslaget via klasse vises bare
  når aktøren har treff via klasse. Under tabellen står kontrollsummen som `Metatekst`: «N utsagn der aktøren er part: X i radene og Y i vedtaket
  med hjemmelen» (AK 3, regelen i `virksomhet/rettskildeliste.ts` med vitest).
- **Kaldsjekket 2026-11-05** i kopien `regelide_aktorside` (web 5373 mot API 5387): KD, Karasjok kommune og Fiskeri- og kystdepartementet, og
  «Godkjenn hjemmelen» for KD.

## 53. Grunnlag for klassen og medlemmer per regel (issue #442, Johanns avgjørelse 2026-11-05)

- **«Grunnlag for klassen»** (`begrep/KlasseGrunnlag.tsx`) står i fanen Grunndata på en klasse, etter «Lenket til». Regelen er låst: en klasse
  skal ha minst hjemmel eller medlemsregel, og kan ha begge. En kompakt tabell med to rader, Hjemmel (lenke, `KunnskapsstatusTag`,
  `GodkjenningTag`) og Medlemsregel (teksten og kilden, med lenker til bestemmelsene). Begrunnelsen (forankringen) står som `Metatekst` under.
- **Hullet** er en `warning`-`Alert` «Klassen mangler hjemmel og medlemsregel», og vises bare når begge mangler. «Ingen» i Hjemmel-raden er
  `Metatekst` med «(klassen har medlemsregel)», ikke et varsel.
- **Hjemmelkortet på aktørsiden** (§52, «Det som finnes»): en klasse med hjemmel viser «Klassen: <lenke>», en klasse med medlemsregel
  «Medlemsregel: <kilde>» (teksten i `title`), og en klasse uten noen av dem en `warning`-`Tag` med samme tekst som hullet. «hjemmel ikke
  registrert» er tatt ut. Medlemskapets merke er medlemmets eget svar etter svakeste premiss (`fortolkning` for UD).
- **`UtledetMedlemskap`** (§39) har overskrift og forklaring per regel (`REGELTEKST`): «utledet av områderegisteret» (kommune), «utledet av
  territoriekantene» (fylkeskommune), «utledet av organiseringsvedtakene» (departement). Område-kolonnene (Fylkesnr./Kommunenr. og område) vises
  bare når regelen går gjennom områder. Premiss-kolonnen sier premissarten (Territoriekant, Opprettelsesvedtak, Medlemskant) med «Forslag» når
  premisset ikke er godkjent, og en ny kolonne «Medlemskapet» har `KunnskapsstatusTag`. Det loven selv unntar (Oslo), står som `Metatekst`
  «Unntatt i loven», ikke i hull-varselet.
- **«Virksomheter i gruppen»** (`GruppeMedlemmer`) viser «Forslag» også for `manuelt_foreslatt` (før bare maskinelle forslag, så de manuelle
  kgl.res.-kantene for UD, SD og FD så godkjente ut).
- **Kaldsjekket 2026-11-05** i kopien `regelide_klasser` (API 5387; web på 5473 med proxy, fordi 5373 var i bruk av en annen agent): klassene
  fylkeskommune og departement (Grunndata og Relasjoner), Agder fylkeskommune og Utenriksdepartementet. Skjermbildene står i PR-en.

## 54. Forhåndsklassifiseringen i aktørkøen (#440, Johanns avgjørelse 2026-11-05)

- **Kilden** er `data/fasit/strukturmodell/aktorko-forhand/klassifisering.json` (PR #462), innebygd i API-et og knyttet til navnet med
  nøkkelen (docs/33 §5.16.2). Visningen står i `kandidater/AktorkoForhandKort.tsx`, reglene i `kandidater/aktorkoForhand.ts` med vitest.
- **Merket** er låst tekst: «Forhåndsklassifisert (KI-agent og juristrunde), ikke kontrollert av menneske». Samme stil som fasitmerket i §46:
  `info` (et ubekreftet forslag), hele teksten synlig, og `title` med fil, nummer og hvem som har vurdert.
- **Raden** i køen får `info` «Forhåndsklassifisert: ‹type›», `neutral` «Sikkerhet høy/middels/lav» (agentens egen sikkerhet, ikke en
  bekreftelse, derfor ikke `success` som `KonfidensTag`), `warning` «Venter på #463» og `warning` «Klassifisering kan være utdatert»
  (som «Kilde endret – vurder på nytt» i §49).
- **Detaljen** har kortet øverst: overskrift med type, undertype og ny node, merkene, en nøkkel/verdi-tabell (relasjoner, hjemmel eller
  medlemsregel, begrunnelse, juristens vurdering) og «Må gjøres i eget steg» som `Metatekst`-liste.
  - Relasjoner: ~~lenke til aktøren (`/virksomheter/:id`) eller begrepet (`/begreper/:id`) når id-en finnes i basen; ny node som «navn» med
    `neutral` «Ny node». Hver relasjon har `neutral` «Eget steg» (grunnen i `title`) eller «Skrives av koblingen».~~ [ENDRET, #469] Én linje og
    én knapp per relasjon, se under.
  - Hjemmel: lenke til rettskilden, bestemmelsen, `KunnskapsstatusTag`, `neutral` «Regelens forslag» / «Kan lagres» / «Står ikke i korpus», og sitatet
    som `Metatekst` med aksentkant (som hjemmelforslaget i §50). Har fila ikke sitatet, står bestemmelsens tekst i basen med «(teksten i
    basen; klassifiseringen har ikke sitatet)». Uten hjemmel: «Mangler» eller «Ikke relevant», med merknaden.
- **«Godta forslaget»** (`secondary`) skriver aldri. Den fyller ut skjemaet handlingen hører til, åpner det og ruller dit, og en `info`-`Alert`
  «Fylt ut fra forhåndsklassifiseringen … Ingenting er lagret ennå» står ved skjemaet med det som ikke kunne fylles ut. Mennesket trykker på
  skjemaets egen knapp. Godkjenning: type, navn, hjemmel og begrunnelsen. [ENDRET, Johanns avgjørelser 2026-11-05] Godkjenningsnivået
  («Hvor sikkert er det?») fylles aldri ut. Navnet kan være forslagets grunnform: den står som eget valg «‹navn›» (forhåndsklassifiseringen) med
  beskrivelse, og overskriften er da «Navnet». Hjemmelen kan være forhåndsklassifiseringens (eget valg med kunnskapsstatusen). Er den
  fortolkning, står «Tolkningsargumenter» som `Checkbox` med `readOnly` i `Fieldset` (§51): filas argumenter er krysset av, med
  `Fieldset.Description` «Fra forhåndsklassifiseringen (KI-agent og juristrunde). De følger hjemmelen og kan ikke endres her.» og
  tolkningsbegrunnelsen som `Metatekst` under. [ENDRET, 2026-11-06] De var før et fritt valg uten forhåndsvalg; nå er de data i fila, og API-et
  godtar ingen andre (docs/33 §5.16.2). Har fila ingen argumenter for en fortolkning, er knappen av med «Velg en annen hjemmel». Koble: aktør,
  skrivemåte og grunn (bare når relasjonen sier den). Ikke en aktør: begrunnelsen. Generisk omtale: tørrkjøringen; «Lagre» er eget klikk. Ta med: bekreftes i
  kortet med teksten om hva som skjer. Navn som venter på modellvalg har ingen knapp, bare `Metatekst` «Venter på #463».
- **Filtrene** under de andre: `Select` «Forslag: type» og «Forslag: sikkerhet» med antall, og `Chip.Checkbox` «Bare aktører med høy
  sikkerhet N» (første bruk), som setter de to til aktør og høy. Ingressen sier hvor mange navn som er forhåndsklassifisert og hvor mange som
  kan være utdatert.
- **[Ny, #469, Johanns klarsignal 2026-11-17] Relasjonene som strukturkanter** (`kandidater/ForhandRelasjoner.tsx`, regler i
  `kandidater/forhandRelasjonsregler.ts` med vitest; modellen i docs/33 §5.16.3). Raden «Relasjoner» i kortet har en `Metatekst` med tallene («2 kan
  skrives, 1 kan ikke skrives») og én linje per relasjon: relasjonen i klart språk, motparten (lenke når den finnes, ellers «navn» med grunnen
  som `Metatekst`), kategori og type som `neutral`-merke («I innehar»), og så ett av disse:
  - **«Skriv relasjonen …»** (`secondary`). Første klikk viser hva som skrives i en kompakt nøkkel/verdi-tabell med aksentkant (som sitatet i
    hjemmelkortet): utsagnet, fra, til, kategori, type, hjemmel (lenke, bestemmelse, sitatet og «Navnets hjemmel i forhåndsklassifiseringen; fila
    har ikke egen hjemmel per relasjon»), kunnskapsstatus (`KunnskapsstatusTag`, med tolkningsargumentene), merknaden i fila, og status `info`
    «Forslag (manuelt foreslått), ikke godkjent». Så «Bekreft: skriv som forslag» (primær) og «Avbryt». To klikk, som §32. Ingen felt kan endres.
  - **Knappen er av** med `Metatekst` under: «Opprett navnet først.» (låst tekst, #469), «Opprett «barnehage» først.», eller forutsetningen
    («Sett aktørtypen «ordning» på «Folketrygden» først»).
  - **Kanten finnes:** `info` «Finnes som forslag» / «Finnes, faglig vurdert», `success` «Finnes, godkjent», med utsagnet som `Metatekst`. Avvist:
    `danger` «Avvist» med «Avvist av X: begrunnelse. Den skrives ikke på nytt.» Fargene følger §35.
  - **Ingen knapp:** `Metatekst` «Kan ikke skrives: ‹grunn›» (ingen kategori, tvetydig, slutning, tekst som mål …). Koblingens relasjon har
    `neutral` «Skrives av koblingen» som før.
- **Etter godkjenningen** står relasjonene under kvitteringen i et eget `Card` («Relasjoner fra forhåndsklassifiseringen»), lest på nytt, så
  knappene virker uten at køen leses på nytt. Navn som er godkjent tidligere, står i en lukket `Details` under køen, «Relasjoner for navn som er
  opprettet (N)», som hentes først når den åpnes. «Må gjøres i eget steg» lister ikke lenger relasjonene.
- **Kaldsjekket 2026-11-17** i kopien `regelide_relasjoner` (web 5373 mot API 5387, Browser-panelet, kopien slettet etterpå): «bostedskommune»
  viste «Innehas av kommune» med knappen av og «Opprett navnet først.»; etter godkjenningen (via «Godta forslaget», faglig vurdert) sto knappen under
  kvitteringen, bekreftelsen viste I innehar, kommune → bostedskommune, forskriften § 1 første ledd nr. 1, tekstfunn og «Forslag (manuelt
  foreslått)», og «Bekreft» skrev kanten (`manuelt_foreslatt`, `manuell`). Raden ble «Finnes som forslag», en ny POST ga 409, og navnet sto i
  «Relasjoner for navn som er opprettet» etter ny lesing. Før noe ble skrevet: 57 av 189 relasjoner «Opprett navnet først», 7 «Skrives av
  koblingen», 125 «Kan ikke skrives».
- **[ENDRET, Johanns avgjørelse 2026-11-17] Hjemmel per relasjon og T bare ved «skal».** Bekreftelsen viser under hjemmelen om den er «Relasjonens
  egen hjemmel, satt i juristrunden» eller «Navnets hjemmel, bekreftet for relasjonen i juristrunden» (`hjemmelkilde` i
  `forhandRelasjonsregler.ts`), og en rad «Avgrensning» når fila har en. Teksten «Viser merknaden til en annen bestemmelse enn hjemmelen, avbryt …»
  er tatt ut: hjemmelen er nå relasjonens. En T-relasjon uten «skal» har ingen knapp og `Metatekst` «Kan ikke skrives: kan, ikke skal: hjemmelen
  sier «…»» eller «… ordlyden avgjør ikke om hvert medlem skal ha den: «…»».
- **Kaldsjekket 2026-11-18** i kopien `regelide_relasjoner2` (web 5373 mot API 5387, kopien slettet etterpå): før noe ble skrevet, 53 av 189
  «Opprett navnet først», 7 «Skrives av koblingen», 129 «Kan ikke skrives». «avdelingsledere» viste «Kan ikke skrives: kan, ikke skal: hjemmelen sier
  «kan det utnevnes en dommer som leder for hver avdeling»». «barnehageeier» ble godkjent via «Godta forslaget»; under kvitteringen sto «Rolle for
  barnehage» med «ordlyden avgjør ikke», og «Innehas av kommune» med bekreftelsen bhl. § 11 første ledd, «Relasjonens egen hjemmel», tekstfunn.
  «Bekreft» skrev kanten (`I innehar`, `manuelt_foreslatt`, hjemmel-eId § 11 første ledd), og raden ble «Finnes som forslag».
- **Kaldsjekket 2026-11-05** i kopien `regelide_forhand` (web 5373 mot API 5487; 5387 var opptatt av en annen agent): Utdanningsdirektoratet
  (aktør) og «bostedskommune» (rolle) godkjent, «den kommunen» tagget som generisk omtale, alle via «Godta forslaget» og skjemaets knapp.
  KD (koble) og fylkeskommunen (venter) kontrollert uten lagring. Funnet: merknaden «Fylt ut» sto øverst i «Andre handlinger», langt fra
  tørrkjøringen; den står nå ved avsnittet den gjelder.
- **Kaldsjekket på nytt 2026-11-06** etter Johanns avgjørelser og flettingen av #467, i kopien `regelide_forhand2` (web 5373 mot API 5487; i en
  headless Edge via CDP fordi Browser-panelet ikke tegnet): «bostedskommune» godkjent med forskriftens § 2 første ledd (fortolkning, ordlyd),
  Utdanningsdirektoratet med «hjemmel mangler», «den kommunen» lagret som generisk omtale. «foreldrerådet» fylt ut med grunnformen
  «foreldreråd» og regelens forslag (ikke lagret). «fylkeskommunens» viser «Klassifisering kan være utdatert».
- **Kaldsjekket 2026-11-06 med tolkningsargumentene** (PR #471) i kopien `regelide_tolk` (web 5373 mot API 5487, headless Edge, kopien slettet
  etterpå): «bostedskommune» godkjent med legaldefinisjonen § 1 første ledd nr. 1 (tekstfunn, ingen argumenter vist), «kommunale barnehager»
  godkjent som «kommunal barnehage» med bhl. § 7 første ledd (fortolkning; ordlyd og kontekst og system låst og lagret, tolkningsbegrunnelsen i
  begrepets begrunnelse). Knappen var av til godkjenningsnivået var valgt.

## 55. Områdetypen «Rike» (issue #463, 2026-11-17)

- `OMRADETYPE_VISNING` (`begrep/Omraderegister.tsx`) har `rike: 'Rike'`, med flertall «riker» og entall «rike» i relasjonsoverskriftene. Ingen ny
  komponent: Norge vises som et område på begrepssiden, med «Består av andre områder» (Svalbard) og «Består av fylker» (docs/09 §47).
- Staten vises på aktørsiden som andre aktører (§52). Ordsperren har ingen egen visning; målingen er `GET /api/ordsperre/maling?term=staten`.
- **Kaldsjekket 2026-11-17** i kopien `regelide_norge` (API 5487; web 5473 med vite-proxy, fordi CORS bare tillater 5173/5373): Norge (fanene
  Område og Grunndata), staten (Oversikt og Etter kategori) og Finansdepartementet (M-kanten og G del_av side om side). Kopien er slettet.
- **Kaldsjekket på nytt 2026-11-20** i `regelide_norge2` etter Johanns avgjørelser (G `har_organ`): staten viser «har organet …», et
  departement «er organ for staten» ved siden av M-kanten. Kopien er slettet.

## 56. Hjemmelsstatus på rettskildesiden (issue #472 PR 1, Johanns avgjørelser 2026-11-18)

- **Hvor:** seksjonen «Hjemmelsstatus» øverst i fanen Relasjoner på `RettskildeDetalj`, over kontekstpanelet, bare når rettskilden har hjemler.
  Komponenten er `rettskilde/Hjemmelsstatus.tsx`; tekstene står i den rene modulen `rettskilde/hjemmelsstatusTekst.ts` (vitest, §17).
- **Ingen merkelapp på linje 2 under tittelen** og ingen `danger`. Lovdata viser forskriften som gjeldende; en opphevet hjemmel er en lesning
  av premissene, ikke en statusendring (CLAUDE.md §9). `Metatekst` under overskriften sier det, med regelversjon og dato.
- **Samlet:** `Tag` `neutral` med teksten («Hjemmel opphevet, videreføring ikke funnet (mulig bortfalt)», Johanns ord 2026-11-18 (2); aldri
  «sovende»; [ENDRET, #472 PR 2] «(mulig bortfalt)» står bare når funnet har «Ny hjemmel» vurdert, se §58), `KunnskapsstatusTag` (§35, uavklart er `warning`), og «Gjenstandsløs» som eget `neutral`-merke (avgjørelse (5)). Under står
  forklaringen og «Svakeste premiss: …» som `Metatekst`, som i §47. Den samlede statusen regnes ut av API-et og lagres ikke.
- **Tabellen** (`Card` med padding 0, §6) har tre kolonner: «Hjemmel» (lenke til hjemmelsdokumentet, bestemmelsen etter `Bestemmelsesetikett`;
  «Bare referanse i korpuset» og «Teller ikke i den samlede statusen» som `Metatekst`), «Rolle» (`neutral`; «Ikke vurdert» `neutral` `outline`
  som «Ikke avklart» i §42; regelen i `title`) og «Status og bevis» (status `neutral` og `KunnskapsstatusTag`, så opphevingen, videreføringen
  og erstatningen som `Metatekst` med lenke til bestemmelsen og sitatet ordrett).
- **Fargerollene (låst per betydning, §15/§25/§35):** status og rolle er klassifiseringer → `neutral`. «Ikraftsetting ikke kontrollert» er en
  premissmangel → `warning`, som premissporten i §49.
- **Sitat fra Lovtidend:** når opphevingen er lest i den kunngjorte teksten (EN_LTI), lenker bestemmelsen til rettskilden, ikke til noden, fordi
  noden ikke finnes i korpuset. Bevistrinnet står i klartekst etter sitatet.
- **Ikke beregnet:** før maskinregelen er kjørt med skriving, står «Ikke beregnet» som `Metatekst`, ikke en tom tabell.

## 57. Tagg per forekomst i kjeden for generisk omtale (issue #486, 2026-11-20)

- **Hvor:** kjeden for en tagg mot en generisk navneform i løpeteksten og taggraden på `RettskildeDetalj` (§42). Ingen ny side og ingen ny
  komponent utenfor `kandidater/GeneriskKilde.tsx`, som har fått `ForekomstforslagTagger`, `forekomstforslagTekst` og `FOREKOMSTLESNING_TEKST`.
- **Forslag per forekomst som ikke er vurdert** (en ordlydsregel eller en slutning for «regjeringen»): hovedleddet er referenten (lenket til
  aktøren, «statsrådet»), «ingen aktør» (fremmed stat, generisk konvensjonsstat, ikke aktør, funksjonen) eller «ikke avklart» (slutning), de to
  siste uten lenke. Mellomleddet er «Generisk omtale» (`NavneformgrunnTag`), `Forekomst: <lesning>` (`neutral`, regelen i `title`) og `Forslag`
  (`info`, som forslag i §35). Hvor forslaget kommer fra (`monster:regjeringen-…`), kunnskapsstatusen og begrunnelsen står i `title` på
  «Forslag», ikke som egne merker: taggraden i `TagTekst` er én linje som klippes med ellipse, og med `GodkjenningTag` og `KunnskapsstatusTag`
  i tillegg forsvant hovedleddet (sett i kaldsjekken 2026-11-20). Forslaget brukes ikke i svaret; det står der så et menneske ser hva regelen sa.
- **En slutning sier «slutning» i klartekst** («Forekomst: slutning»), så den aldri ser ut som en regel (samme prinsipp som §35 for delegering).
- **Vurdert tagg per forekomst** som sier at ordet ikke er en aktør (status `ikke_aktor`): hovedleddet er «ikke aktør her: <lesning>» uten lenke, med
  «Binding» og godkjenningen som i §42. En vurdert forekomst med referent (rollen statsråd, «Regjeringens res.») vises som en vanlig binding.
- **Kjeden brytes over flere linjer når den har mellomledd** (`TagTekst`, raden i tagglisten): før ble raden klippet med ellipse, og hovedleddet
  («→ statsrådet») forsvant i et panel på ca. 700 px (kaldsjekken 2026-11-20). Rader uten mellomledd er uendret (én linje, ellipse).
- **Fargerollene er de låste fra §15/§35/§42.** Ingen nye farger.
- **Kaldsjekket 2026-11-20** i kopien `regelide_regjeringen` (API 5687, web 5373): statsrådet fra aktørlisten (forslag til navneform og
  aktørtype, «er organ for staten»), Grl. § 72 tredje ledd nr. 1 («Forekomst: rollen statsråd» → statsrådet) og Grl. § 82 første ledd
  («Forekomst: slutning» → ikke avklart). Kopien er slettet.
- **Kaldsjekket på nytt 2026-11-20** etter Johanns avgjørelser på PR #489, i en ny kopi (samme porter): hjemmelkortet for statsrådet viser Grl. § 12
  første ledd (fortolkning, oppretting), «Organtilhørighet» har «har medlemmer fra statsråd» (lenke til rollebegrepet), og Grl. § 72 tredje ledd
  nr. 1 viser «Forekomst: rollen statsråd» → statsråd (rollebegrepet). Ingen ny komponent. Kopien er slettet.
- **[Ny, Refs #486 PR 2, 2026-11-26] To nye lesninger for tagg per forekomst av «statsråd»** (docs/33 §5.19.3): «Forekomst: beslutningsformen
  Kongen i statsråd («i statsråd»)» og «Forekomst: organet statsrådet» (`FOREKOMSTLESNING_TEKST` i `GeneriskKilde.tsx`, samme ord som
  `Forekomstlesninger.Tekst`). Samme kjede, merker og farger som over; ingen ny komponent. Kaldsjekket gjennom API-et
  (`/api/rettskilder/{id}/generiske-tagger` gir lesningen, lesningsteksten og referenten), ikke i nettleseren: API-ets CORS tillater bare web
  på 5173 og 5373, og økta hadde web på 5573.

## 58. Funnet «Hjemmel opphevet» og premissporten «Ny hjemmel» (issue #472 PR 2, Johanns avgjørelser 2026-11-18 og 2026-11-20)

- **Ingen ny side.** Funnene står i registeret (`/funn`, §49) med kategorien «Hjemmel opphevet». Kategorimerket er «Hjemmel opphevet: videreføring
  ikke funnet», «… blandede hjemler», «… de andre hjemlene ikke vurdert» og «… videreføringen er utløpt» (`neutral`, en klassifisering).
  Gjenstandsløs står alene som «Gjenstandsløs», fordi det er gjenstanden og ikke hjemmelen som er opphevet (`kategoriMerketekst` i
  `funn/funnTekst.ts`, vitest). Kategorien kan ikke velges ved registrering (`REGISTRERBARE_KATEGORIER`): bare maskinregelen lager slike funn.
- **«Mulig bortfalt»** er en lesning av premissene, ikke en status: `Tag` `neutral`, som den samlede statusen på rettskildesiden (§56). Merket står
  bare når API-et sier `muligBortfalt = true`, det vil si når undertypen er hjemmel opphevet eller videreføringen utløpt OG vurderingspunktet «Ny
  hjemmel» finnes. Ordet står aldri i tittelen eller påstanden, så det ikke kan slippe gjennom porten via teksten.
- **Premissporten** viser manglene som `warning`, også på et funn som bare er oppdaget (som «Hjemmelsloven kan være opphevet» i §49):
  «Ny hjemmel ikke vurdert» og «Uttømt virkning ikke klassifisert (#446)». «Hjemmel ikke vurdert» faller inn under «Premiss ikke vurdert» etter
  juristvurderingen, som før (`delPremissmangler`).
- **Juristvurderingen** får to felt: «Hjemmel: har vedtaket fortsatt virkning …?» (alltid for denne kategorien, lagres som «Hjemmel») og «Ny hjemmel:
  kan forskriften stå på en ny hjemmel som gir samme kompetanse?», med avkrysningen «Ny hjemmel: ikke vurdert» rett under feltet (ikke i `Field`, §51). Avkrysset lagres punktet som type
  `ikke_avgjort` med teksten «Ikke vurdert.», og tekstfeltet er låst. Gjenstandsløs får ikke feltet «Ny hjemmel».
- **«Ikke avgjort»** viser nå overskriften foran teksten («Ny hjemmel: Ikke vurdert.»), i appen, i forhåndsvisningen og på nettsiden
  (`nettside/funn/index.html`). Uten den sa punktet ingenting.
- **Bestemmelsene** står i samme tabell som før, med rollene «Gjelder» (forskriften), «Opphever hjemmelen» og «Overgangsregel». En kobling til hele
  forskriften har ingen eId, og lenken heter da «Åpne rettskilden», ikke «bestemmelsen ikke funnet».
- **Rettskildesiden** (§56): den samlede statusen «Hjemmel opphevet, videreføring ikke funnet» får «(mulig bortfalt)» bare når funnet har «Ny
  hjemmel» vurdert (`samletTekst` i `rettskilde/hjemmelsstatusTekst.ts`, vitest). Ellers sier forklaringen i `Metatekst` hvorfor det ikke står.
  Lenken «Funn til vurdering» står ved den samlede statusen når forskriften har et slikt funn.
- **Fargerollene er de låste fra §15/§35/§49.** Ingen nye farger.
- **Kaldsjekket 2026-11-24** i kopien `regelide_472pr2` (API 5387, web 5373, bryteren for #446 på): lista viste 318 funn med kategorimerkene over og
  «Ny hjemmel ikke vurdert» på 315. På FOR-2016-12-02-1426 ga avkrysningen merket «Mulig bortfalt» etter lagring, og «Ny hjemmel: Ikke vurdert.»
  under «Ikke avgjort». Rettskildesiden til FOR-1994-06-03-375 viste «Hjemmel opphevet, videreføring ikke funnet» uten «(mulig bortfalt)» og
  lenken til funnet. Kopien er slettet.
- [Ny, #472 PR 4, prosjekteierens avgjørelse 2026-11-24 etter måling 1] **Kunngjort versjon.** Har korpuset bare den kunngjorte versjonen (LTI),
  står premissmangelen «Kunngjort versjon, gjeldende status ikke kontrollert». I lista og i hodet på funnet vises den som merket «Kunngjort
  versjon, status ikke kontrollert» (`warning`, også når funnet bare er oppdaget, som #446; `delPremissmangler` i `funn/funnTekst.ts`, vitest).
  Juristvurderingen får feltet «Gjeldende status: hva viser Lovdata for vedtaket?», som lagres som vurderingspunktet «Gjeldende status». Feltet
  står bare når mangelen står, eller når punktet alt finnes. Når punktet er lagret, forsvinner mangelen. Ingen nye farger.
- **Kaldsjekket 2026-11-24** i kopien `regelide_472pr4` (API 5387, web 5373): fra forsiden til «Funn til vurdering», søk «Siviltjenesten». Lista
  viste FOR-2005-12-16-1816 med merket. Funnet viste påstanden «Korpuset har … bare slik det ble kunngjort i Norsk Lovtidend», mangelen og feltet.
  Etter lagring med «Gjeldende status» var merket borte. Kopien er slettet.

## 59. Startsiden «Til vurdering» (issue #517, Johanns avgjørelser 2026-11-27)

- **Hvor:** `pages/TilVurdering.tsx` på «/» (før sendte «/» til Tjenester). Menylenken «Til vurdering» står først i sidemenyen, over gruppene,
  med `Badge` (`variant="tinted"`, `neutral`, som aktørkøen i §50) for elementene i de klare køene. Telleren vises ikke mens tallet lastes
  eller når kallet feiler: en gjettet 0 vises aldri.
- **En guide, ikke en kø.** Siden lenker inn i køene som finnes, og har ingen knapper som skriver. Tallene kommer fra ett kall,
  `GET /api/til-vurdering` (`TilVurderingTjeneste`), som regner med samme regel som køen (premissporten, aktørkøens ruting,
  forslagskøens ventende). Feiler kallet, står en `warning`-`Alert` «Tallene er ikke tilgjengelige», ingen tall.
- **Rekkefølgen og tekstene** står i den rene modulen `tilvurdering/tilVurdering.ts` (vitest, §17). [LÅST, #517] Rekkefølgen er fast og
  begrunnet: departementenes navneformer, aktørkøens klare navn, etterfølgerforslag, resten av aktørkøen, piloten, «gjeldende status».
  «Start her» er den første av dem som har noe som venter; i dag departementene, med de sju aktørene som holder igjen flest funn.
- **Oppsettet:** H1 og `Metatekst`-ingress med tidspunktet tallene er hentet. Så «Start her» som `Card data-color="accent" variant="tinted"`,
  det eneste uthevede kortet på siden (samme regel som hjemmelkortet, §52), med `Tag` `info` «Start her», tiden, en kompakt tabell og én
  primærknapp. Deretter to kort med `Card` padding 0 og kompakt tabell (§6): «Klar til vurdering» (nummerert, med tid) og «Venter på noe annet
  enn deg». Til slutt de eldre køene og det som ligger utenfor appen i lukkede `Details`.
- **Per kø:** lenken (intern med `Link asChild`, saken på GitHub med ↗ når køen mangler en skjerm), hvor i appen som `Metatekst`, «Hva én
  vurdering krever» i en lukket `Details`, antallet, tid per element og i alt, hva den låser opp med tall, og hva som blokkerer.
- **Fargerollene (låst per betydning, §15/§25/§35):** det som blokkerer en kø (mangler skjerm, måling eller arbeidsflyt) er `warning`, et
  synlig hull. En rekkefølge («Etter punkt 2 og 4») er `neutral`. «Start her» er `info`. Navneformgrunnen bruker `NavneformgrunnTag` (§15).
  Ingen nye farger.
- **Tid er et anslag** og står som det, i ingressen, i kolonneoverskriften og ved «Start her» (AK 5). Minuttene per element står i modulen;
  totalen regnes av antallet.
- **Det appen ikke vet, vises uten tall** (fasitgjennomgangen #309, åpne pull requests): en lenke og en merknad, ikke en gjettet verdi.
- [Ny, #517 PR 3] **Lenkene har filteret køen viser tallet med** (AK 6), og filteret vises i køen som en `Chip.Removable`, som
  rettskildefilteret i aktørkøen (§50):
  - aktørkøen `?handling=godkjenn|andre` («Forslag: godkjenn» / «Forslag: omtale, ikke en aktør, koble eller ta med»;
    `passerHandlingsfilter` i `kandidater/aktorkoForhand.ts`). Navn som venter på modellvalg er med i ingen av dem;
  - forslagskøen `?type=etterfolger` og `?hjemmel=id,id` (`filtrerForslag` i `strukturkant/forslagsko.ts`), med `Metatekst` «Viser N av M
    forslag». Med typefilter står ikke «Godkjenn alle N» / «Avvis alle N» per hjemmel: de virker i API-et på alle forslagene med hjemmelen,
    og tallet på knappen ville ikke vært det knappen gjør. «Godkjenn valgte» står;
  - funnene `?kategori=…&status=…&mangel=kunngjort` (`passerMangelfilter` i `funn/funnTekst.ts`);
  - aktørsiden `?fane=navneformer`.
  En ukjent verdi i lenken gir ingen filter (ingen gjettet verdi).
- [Ny, barnehagedemoen PR 7, Johanns avgjørelse 2026-12-03] **Sjekklistekortet «Barnehagedemoen»** (`tilvurdering/BarnehagedemoKort.tsx`) står
  øverst, rett etter ingressen. Det er et vanlig `Card` (padding 0, kompakt tabell, §6), ikke uthevet: «Start her» er fortsatt det eneste uthevede
  kortet. Kolonnene er nummer, steg (lenke inn i køen eller kjeden), «Gjenstår» og «Hva du gjør» (`Metatekst`, med detaljene som liste). De fem
  stegene står i fast rekkefølge (aktørene, tjenesteimporten, utsagnene, tjenestene, skjemaforslaget). Tallene kommer fra
  `GET /api/til-vurdering/barnehagedemoen` (`BarnehagedemoTjeneste`). Et steg med 0 igjen får `Tag` `neutral` «Ferdig». Steg 2 har ingen lenke,
  fordi importen kjøres utenfor appen. Kortet skjules når alle stegene er ferdige. Feiler kallet, står en `warning`-`Alert` og ingen tall.
  Lenken i steg 3 bruker forslagskøens utsagnsfilter `?kant=id,id`, så køen viser like mange utsagn som kortet teller (Chip «Bare N utsagn»).
  Med det filteret står ikke «Godkjenn alle» og «Avvis alle» per hjemmel, av samme grunn som med typefilteret.

## 60. Kjeden for en lov (barnehagedemoen PR 4, Johanns avgjørelser 2026-12-02)

- **Sidene:** `/kjeden` lister lovene som har tjenester (`GET /api/kjeden`). `/kjeden/:rettskildeId` (`pages/Kjeden.tsx`) viser kjeden for én
  lov, og `?virksomhet=` velger virksomheten. Valget står i URL-en, så en lenke viser samme svar. Menyen har «Kjeden» øverst under
  «Tjenestemodellering».
- **Oppsett etter detaljmalen (§28):** brødsmulesti, `Heading level={1}`, merkene på linje 2 (§6) i en `Paragraph`
  (antall forskrifter og tjenester `neutral`, forslag `info`, hull `warning`), `Metatekst` som ingress, `VirksomhetVelger` (§9.2, «Vis for»,
  tomt valg = samlenivå) og `Tabs` med «Tjenester» og «Hull».
- **Tabellen** har en grupperingsrad per tjenesteområde (Til barn og foreldre, Til barnehageeiere, Tilsyn). Kolonnene er Tjeneste,
  Hjemmel, Ytes av, Klageinstans og Status.
  - **Hjemmel** er paragrafen, ikke eId-en (§18), og kommer fra `kjede/eidEtikett.ts`. Den leser §- og ledd-segmentene hver for seg, så
    leddnummeret kan aldri bli paragrafnummer. Lovens egne hjemler står først, og forskriftenes har kildenavnet foran.
  - **Ytes av / Klageinstans** viser én linje per aktør, med alle hjemlene for rollen under som `Metatekst`. Uten virksomhet vises
    premissets aktør (klassen); med virksomhet vises aktøren klassen er løst til (kommunen, eller statsforvalteren via områdeoppslaget,
    §47). Navnet er visningsnavnet (navneformen), aldri registernavnet i versaler. Det som ikke kan løses, er et `warning`-merke «Hull»
    med forklaringen i `title` og `Metatekst`.
  - **Status:** `KunnskapsstatusTag` etter svakeste premiss (§35/§47), «Forslag» (`info`) når tjenesten eller et premiss ikke er godkjent,
    og «N hull» (`warning`).
- **Kjeden per tjeneste** står i en lukket `Details` under tittelen: beskrivelsen, en `Metatekst` om CPSV-AP-NO-koblingen,
  `GodkjenningTag` («Fra fasiten, faglig vurdert …», §46), premissene i den delte `StrukturkantTabell` (§31), lokale skjema (lenke ut,
  «Forslag» `info` med grunnlaget) og hullene.
- **Godkjenning på siden:** «Godkjenn tjenesten» (`secondary`) og «Avvis» (`tertiary`), begge `data-size="sm"` (§27), står i Details så lenge
  tjenesten ikke er godkjent eller avvist. Det er det eneste et menneske skriver på en master (docs/17 §12). Premissene godkjennes hver for seg
  i forslagskøen (§36). Et skjemaforslag har «Godkjenn» og «Avvis» (`tertiary`) ved siden av «Forslag»; godkjenning knytter skjemaet til
  kommunens instans av masteren.
- **Kaldsjekket 2026-12-03** i kopien `regelide_demo` (API 5387, web 5373): fra forsiden via menyen, barnehageloven, «Vis for» Stavanger
  kommune. 15 tjenester; Statsforvaltaren i Rogaland som klageinstans der § 12 gjelder; hull for kommunens klageorgan.

## 61. Visning av nedlagte aktører (Johanns avgjørelse 2026-12-03)

En nedlagt aktør skal aldri kunne leses som en som finnes i dag. Før sto det «Sosialdepartementet – Gjeldende navn» på «Til vurdering»:
dataene var riktige (navneformen `gjeldende` er navnet aktøren hadde mens den fantes, docs/33 §5.9), men etiketten sa noe annet. Rettelsen
er i visningen, ikke i data. Regelen og tekstene står i den rene modulen `virksomhet/nedlagtAktor.ts` (vitest), og ingen side lager sin
egen variant.

- **Nedlagt** = `livsstatus = 'nedlagt'`, eller `aktiv = false` med `gyldigTil` (`erNedlagt`). `aktiv = false` alene er «sovende» og
  merkes ikke (CLAUDE.md §9).
- **«Nedlagt fra <dato>»** (`NedlagtTag`, `warning`) ved navnet på startsiden («Start her» og lista i rad 1), i toppen av aktørsiden og i
  aktørlisten. Datoen er nedleggelsen, dagen etter `gyldigTil` (siste dag), som «Nedlagt fra 01.10.2004». «fra» fordi datoen er første
  dag aktøren ikke fantes, ikke siste dag (Johanns avgjørelse 2026-12-03). Mangler datoen, står bare «Nedlagt». Perioden og siste dag står
  i `title`.
- **«Offisielt navn (fra–til)»** i stedet for «Gjeldende navn» for navneformen `gjeldende` på en nedlagt aktør, og «Offisielt navn (til
  …)» når fra-datoen mangler. Perioden er aktørens `gyldigFra`/`gyldigTil`. Fargen er fortsatt `success` (§15). Alle steder går gjennom
  `navneformgrunnEtikett`, via `NavneformgrunnTag`/`NavneformgrunnVelger` med `aktor`: «Til vurdering», aktørsiden (Identitet, hjemmelkortet,
  fanen Navneformer og «Legg til»), begrepssiden, taggene i lovteksten og grunnvelgeren i aktørkøen. Uten kjent aktør er etiketten den vanlige.
- **Etterfølgerlinjen** under merkene i toppen av aktørsiden (`virksomhet/Etterfolgerlinje.tsx`, regelen i `etterfolgerVisning`):
  «Erstattet av <aktør>» når `erstattetAvId` finnes; ellers «Etterfølger: <aktør>» for en godkjent R etterfolger og «Etterfølger foreslått:
  <aktør> (forslag)» for en som venter, med lenke til aktøren og til forslagskøen (`?type=etterfolger`); ellers `Metatekst` «Etterfølger
  ikke registrert». Kanten går fra etterfølgeren til den nedlagte (docs/33 §5.9). Mens kantene lastes, eller når kallet feiler, står ingen
  påstand om etterfølgeren.
- **«Start her»** sier «7 av N departementer» og har lenken «Se alle N», som åpner lista over alle aktørene i rad 1 og ruller dit.

## 62. KI-sporet og «Kvalitetssikret» (prosjekteierens avgjørelser 2026-12-07)

Én modell, to linser. Godkjenningen er filteret (docs/33 §4.6), og ingenting kopieres. Reglene og tekstene står i den rene modulen
`spor/spor.ts` (vitest), komponentene i `spor/SporVisning.tsx`. Ingen side lager sin egen variant.

- **Sporet står i URL-en.** `?spor=kvalitetssikret` er «Kvalitetssikret». Uten parameter, eller med en ukjent verdi, er det KI-sporet. Det er
  den avgjorte standarden, ikke en gjetning. `useSpor()` leser og bytter sporet og beholder resten av spørringen (`medSpor`).
- **Banneret med bryteren** (`SporBanner`) står rett under H1 og er klistret øverst i innholdspanelet (`position: sticky`), så det er synlig
  hele tiden mens siden rulles (AK 4). KI-sporet er `Alert` `warning` med «KI-sporet: maskinelt laget, ikke kvalitetssikret».
  «Kvalitetssikret» er `info`, fordi det er en avgrensning og ikke en advarsel. Bryteren er en `ToggleGroup` med to valg, ikke en `Switch`.
  Grunnen er at begge tilstandene har et navn. [ENDRET, Johanns svar 2026-12-07 (3)] Banneret i KI-sporet sier også at målingene er gjort av
  KI, ikke av jurister.
- **Merket per ledd** (`LeddMerkeTag`, regelen i `leddMerkeVisning`) erstatter godkjenningsmerket der kjeden har merker. Det samme gjelder
  `StrukturkantTabell` med `merker`-propen.
  - Et maskinelt ledd som ikke er godkjent: «KI-forslag, 0,91 (0,80–0,97), n=46, målt av KI-jurist 2026-12-03» `info`, eller «KI-forslag,
    ikke målt» `warning`. En manglende måling er et synlig hull (§59). [ENDRET, Johanns svar 2026-12-07 (3)] Hvem som har målt, står i
    merket etter `malt_av` i registeret: «målt av KI-jurist» (juristagenten på et utvalg) eller «målt mot KI-fasit» (treff mot den
    KI-annoterte strukturfasiten). Er feltet ukjent, står bare «målt».
  - Faglig vurdert fra fasiten har den låste teksten fra §46 og «, ikke målt» etter. [ENDRET, Johanns svar 2026-12-07 (1)] Det hører til
    KI-sporet, og i «Kvalitetssikret» er det et hull med grunnen «Fra en KI-laget fasit».
  - I «Kvalitetssikret» kommer grunnen til et hull fra API-et (`utelatt[].grunn`): forslag, KI-laget fasit, eller en node som bare er foreslått.
  - Godkjent er «Godkjent» `neutral`. Et menneske har kontrollert leddet, så regelens presisjon legger ikke til noe.
  - `title` har regelnavnet, k av n, utvalget, kilden og merknaden. Tallet kommer bare fra presisjonsregisteret, aldri fra et anslag.
- **I «Kvalitetssikret»** er et premiss utenfor sporet et hull i cellen («Hull» `warning` med «Bare maskinelt foreslått, ikke
  kvalitetssikret. Se KI-sporet.»). En tjeneste utenfor sporet er ingen rad. Den står i fanen «Hull». Innholdet i et ledd utenfor sporet vises
  ikke.
- **Hvor:** `/kjeden/:id`. «Til vurdering» har en setning i kortet «Barnehagedemoen» om at det som venter, står i KI-sporet, og at det flytter seg
  ved godkjenning. Aktørsiden har ikke linsen ennå. Den viser fortsatt godkjenningsmerket per kant (§35).
- **[Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Aktører som bare er maskinelt foreslått** (`virksomheter.godkjenning`, docs/33
  §5.23):
  - **Aktørlista** (`/virksomheter`) har banneret med bryteren (`SporBanner`, `useSpor`), rett under kortets overskrift. I «Kvalitetssikret» er
    aktørene skjult (`aktorISporet`), og metateksten sier hvor mange og «Se KI-sporet». I KI-sporet sier den hvor mange som bare er maskinelt
    foreslått.
  - **Merket** er `LeddMerkeTag` med aktørens `merke` fra API-et: «KI-forslag, 0,xx (…), n=…, målt av KI-jurist …», eller «KI-forslag, ikke målt».
    Det står etter navnet i lista og blant merkene under H1 på aktørsiden. Det vises bare for en aktør som ikke er kvalitetssikret
    (`visAktorMerke`). 570 «Godkjent»-merker ville vært støy, ikke opplysning.
  - **Aktørsiden** har fortsatt ikke linsen. En foreslått aktør kan åpnes fra KI-sporet og fra lenker, og merket sier hva den er.
  - **I kjeden** er en kant til eller fra en aktør som bare er foreslått, et hull i «Kvalitetssikret» med grunnen «Går til «X», som bare er
    foreslått». En tjeneste som eies av en slik aktør, står i fanen «Hull» (`Spor.ErNodeKvalitetssikret` gjelder også aktører).
- **Kaldsjekket 2026-12-07** i kopien `regelide_kisporet` (API 5487, web 5473 med proxy). Siden ble åpnet fra forsiden via menyen «Kjeden», så
  barnehageloven og «Vis for» Stavanger kommune. Sjekken viste:
  - KI-sporet er standard, med banner og presisjon på leddene.
  - Bryteren gir `?spor=kvalitetssikret`, og hullene står i cellene.
  - Banneret står klistret ved rulling.

## 63. Aktørlista med lovkoblinger på nettsiden (oppdraget 2026-12-17)

`nettside/aktorer/` er lista over alle aktørene og koblingene deres (docs/37 §13.5). Siden følger §62 og kjeden:
- **Sporet:** KI-sporet er standard, med samme banner og bryter som kjeden (`?spor=kvalitetssikret`). I «Kvalitetssikret» vises bare kanter
  som er godkjent eller faglig vurdert, og arv bare gjennom en klasse der medlemskapet ikke er et forslag. Tallene i lista følger sporet.
- **Merket** per kobling er det samme som i kjeden og på virksomhetssiden: godkjenning, regel og målt presisjon (Wilson 95 %, hvem som
  målte og når), eller «ikke målt». Aktørmerket vises bare for en aktør som ikke er kvalitetssikret.
- **Egne og arvede koblinger står hver for seg.** Først «Egne koblinger» (aktøren er nevnt med navn), så én blokk per klasse eller rolle,
  «Via klassen «kommune»», med veien (Oslo kommune → kommune), kunnskapsstatus for svaret og grunnlaget for medlemskapet. Hver arvet rad har
  pillen «via klassen …», så den kan ikke forveksles med en egen kobling når man ser én rad.
- **Gruppert per rettskilde** med Lovdata-lenke på tittelen og på paragrafen (paragraf og ledd i klartekst, som i kjeden). Kolonnene er
  bestemmelse, kategori og type, utsagnet (med «Aktøren har» eller «Overfor aktøren», avgrensning og sitat), motpart og status. En motpart
  teksten ikke angir eller lasteren ikke fant, står som «ikke angitt», ikke tom.
- **Eksemplene** velges med organisasjonsnummer (Oslo kommune er standard; Kautokeino kommune og Kommunal- og distriktsdepartementet er med
  fra 2026-12-18), ikke database-id, så de virker etter en ny eksport fra en annen base.
- **[ENDRET, oppdraget 2026-12-18, docs/37 §14] Fem deler, i fast rekkefølge:** «Eierskap» (rettskildene aktøren forvalter, med grunnlaget
  som pille: Lokal rettskilde, Ansvarlig departement, Fastsatt av, Forvaltningsansvar; over 25 rader står resten bak «Vis alle»), «Egne
  koblinger», «Som generell betegnelse» (pillen «som «departementet»»), «Arvet fra nedlagte aktører» (pillen «arvet fra X (nedlagt dato)» på
  hver rad), «Tilhørighet» (én blokk per klasse, rolle eller gruppe) og «Områder» (ansvarsområdet og områdene det hører til, med aktørene som
  har ansvar der). Eierskap blandes aldri med kompetansekantene.
- **Veien vises ledd for ledd**, med grunnlaget for hvert ledd (Kautokeino kommune → kommune → språkutviklingskommuner → forvaltningsområdet).
  En gruppe uten kanter vises likevel, med pillen «Ikke modellert ennå» og omtalene i lovteksten (søk på ordet, merket som ikke vurdert), ikke
  som en meta-linje.
- **En nedlagt aktør** viser hvor ansvaret har gått og hvor mye som er et funn. Aktørsiden tar både `#<id>` og `?id=<id>`.

## 64. Lovtekst med tagger på nettsiden (oppdraget 2026-12-18)

`nettside/rettskilder/eksempel/` viser lovteksten i to rettskilder med taggene uthevet (data: `rettskilder/tagg-eksempler.json`, se datakontrakten).
- **Fargene er appens.** Aktør er `brand1` og begrep `accent`, lest fra `taggkind_konfigurasjon` i eksporten, ikke skrevet inn i siden. Klasser, roller og
  områder er begrepstagger (§16). Ingen nye farger.
- **Markeringen er en knapp**, ikke en lenke: et klikk åpner et oppslag under leddet. Oppslaget har navnet på aktøren eller begrepet, navneformen
  (gjeldende navn, kortform eller generisk omtale), lenke til aktørsiden (`aktorer/?id=<id>#<id>`, så både dagens `#id` og en framtidig `?id=` virker)
  eller gruppesiden, kilden og statusen, og koblingene i leddet som taggen støtter.
- **Kilde er kilden til koblingen, ikke til taggen.** Taggen lagrer ikke hvor den kom fra. Kilden er oppdagelseskilden på kantene i samme ledd der
  referenten er avsender eller motpart: manuell, fasit, mønster eller KI. Uten slik kant står «Ingen kobling i leddet» (`warning`) og datoen taggen ble
  laget. Det er et synlig hull, ikke en gjetning (§59).
- **Stiplet ramme** betyr at alle koblingene bak taggen er forslag, eller at taggen ikke har noen kobling.
- **Generisk omtale** («regjeringen») viser lesningen per forekomst med samme ord som §57 («Forekomst: slutning, ikke avklart»).
- **Lange tekster** viser bare ledd med tagger som standard (over 12 ledd), med en avkrysning for hele teksten. Overskriftene over et tagget ledd står.
- **Kilden til lovteksten** står under teksten: Lovdata, konsolidert dato og NLOD 2.0.

## 65. Kilden til taggen, ansvarlig aktør og klassesiden (oppdraget 2026-12-18 «tagg alt», docs/39)

- **Taggen har nå sin egen kilde** (`tekst_tagger.kilde`): Manuell, Fasit, Mønster, KI eller Begrepsforekomst. Den vises som et merke i taggraden i
  rettskildevisningen (maskinelle kilder `info`, manuell og fasit `neutral`) og i hover på markeringen («Kilde: Mønster (monster:tagging-klasse)»).
  Tagger fra før kilden ble lagret, har «Kilde ikke registrert» med stiplet ramme. Kilden gjettes ikke. På nettsiden står kilden til taggen
  («Taggen: Mønster») foran kilden til koblingen (§64), som er uendret.
- **Et aktørnavn viser aktøren som har ansvaret nå.** Er aktøren i teksten utgått, peker lenken på etterfølgeren og et `warning`-merke sier
  «Utgått: X». Deler kjeden seg, står alle etterfølgerne uten lenke; er etterfølgeren ukjent, står det. Ingen etterfølger velges (§61).
- **En generisk omtale uten binding eller standardregel** står som «binding mangler». Den gjettes ikke.
- **Klasse-, rolle- og områdetagger** viser kategorien med `BegrepskategoriTag` og lenker til begrepssiden, der medlemmene står (utledet medlemskap
  for «kommune», ellers M-, I-, O- og A-kantene). På nettsiden lenker de til `klasser/?id=<id>`, en ny side med medlemmene (data:
  `data/klasser/<id>.json`). Lenken til et medlem går til aktørsiden.

## 67. Begrepsregisteret på nettsiden (oppdraget 2026-12-24, docs/39 §9)

`nettside/begreper/` viser hele begrepsregisteret (data: `begreper/oversikt.json` og `begreper/eier/<eier>.json`, se datakontrakten).
- **KI-sporet uten bryter.** Nettsiden viser bare KI-sporet, som skjemasiden (§66): banneret sier at de maskinelt foreslåtte begrepene ikke er
  godkjent av et menneske, at presisjonen er målt av en KI-jurist, og terskelen i klartekst.
- **Merket er §62-merket.** Et maskinelt foreslått begrep har «KI-forslag, 0,96 (0,85–0,99), n=45, målt av KI-jurist 24. desember 2026» på
  begrepet. I tabellen står den korte formen («KI-forslag, 0,96 (0,85–0,99)»), med hele merket i `title`. Uten måling står «KI-forslag, ikke
  målt» med stiplet ramme. Publisert er en `success`-pille, utkast `neutral`.
- **Presisjonen står per regel** i en tabell over lista (begreper, presisjon med Wilson 95 % og k av n, hvem som målte og når, merknaden), og
  «Forslag under terskel» står under den med antall og grunn, eller «Ingen» med terskelen.
- **Filtrene** er fritekst (termen), status (publisert, maskinelt foreslått, utkast), eier (med antall) og kategori (definert i en rettskilde,
  klasse, rolle, område). `?q=`, `?status=`, `?eier=` og `?kategori=` står i adressen. Lista viser 100 om gangen med «Vis flere».
- **Begrepet åpnes** med `#<id>`, `#begrep-<id>` (eldre lenker fra kjeden) eller `?id=<id>`. Detaljen har definisjonen med hjemmelen som sitat
  (lenke til paragrafen hos Lovdata, `S.lovdataLenke`), eier, statusen i registeret, kunnskapsstatus, oppdagelseskilde og «Brukt i
  rettskildene (tagget)»: rettskildene med flest tagger først, 50 om gangen, og de første 25 leddene per rettskilde med lenke til paragrafen.
  En rettskilde som har en eksempelside med lovteksten og taggene, lenker dit (`../rettskilder/eksempel/#<nøkkel>`), de andre til Lovdata. En
  klasse, rolle eller et område med en klasseside har «Se medlemmene →».

## 68. Kommunale mastertjenester i appen og på nettsiden (oppdraget 2026-12-24, docs/41)

- **Ord for variasjonsnivået** (felles i `tjeneste/kommunetjenester.ts` og på nettsiden): «Lik i hele landet», «Lokalt skjønn», «Kan ha lokal
  forskrift» og «Skal ha lokal forskrift». Lokal pris er et eget fasett («Lokal pris: <hjemmel>») og vises aldri som et nivå.
- **Pliktart som merke:** «Lovpålagt» (`accent`), «Kompetanse (kommunen velger)» og «Ikke lovpålagt» (`neutral`) for tilleggstjenestene.
- **Masterens oversikt** (`/tjenester/:id`, bare når masteren gjelder kommunene): kortet «Kommunene» (`KommuneDekningKort`) står øverst i
  oversikten. Merkene (pliktart, nivå, «Styres av lokal plan», myndighetskilde), en metatekst med «gjelder alle N kommunene», antall
  instanser og ventende forslag, hjemmel for lokal forskrift og lokal pris, merknadene som liste, og en tabell Kommune | Skjema | Avvik.
  Kommuner med bare ventende forslag har «foreslått» (`warning`) og «Ingen instans ennå». En kommune uten instans er ikke et hull og står
  ikke som rad.
- **Avvik** (`AvvikListe`) er merker med typen og tittelen («Lokal forskrift: …»), lenke til kilden når den har adresse, og hjemmel, dato,
  merknad, kilde og godkjenning i `title`. Maskinelt foreslått er `info`, godkjent `neutral`.
- **Aktørsiden for en kommune** (oversikten, under rettskildene): kortet «Kommunens tjenester» (`KommunensTjenesterKort`) med to tabeller,
  «Lovpålagte tjenester og kompetanser» og «Tilleggstjenester», kolonnene Tjeneste | Variasjon | Skjema | Avvik. Metateksten sier at de
  andre lovpålagte masterne gjelder kommunen likevel.
- **Nettsiden** (`kommunetjenester/`) følger §66: KI-sporet uten bryter, banner med målingene og terskelen i klartekst. Hver dimensjon i
  målingen (hjemmel, variasjonsnivå, formål og resultat) har sitt eget «usikker»-merke. En lokal regel fra kommunens egne sider er
  «Mulig lokal regel» med stiplet ramme og teksten «gyldighet ikke kontrollert». Kommunen velges med `?kommune=<kommunenummer>`, og en
  master åpnes med `#m-<id>`.
- [ENDRET, lokale regler runde 2 2026-12-25] En lokal regel som er målt sikker, er «Lokal forskrift, sikker» (`success`). En regel fra et
  interkommunalt selskap har merket «IKS» (`neutral`) og «kilde: <selskap> (org.nr. …)» i metateksten. Hjemmelen står med status i parentes
  («lest fra dokumentet, ikke målt sikker» eller «utledet fra tittelen, usikker»); en hjemmel lest fra feil del av dokumentet vises ikke.
  Presisjonstabellen har én rad per kriterium, også de som er under terskelen; en rad under terskelen har merket «Mulig lokal regel».
- [ENDRET, prosjekteierens avgjørelse 2026-12-25] **IKS bare som kilde.** Reglene fra interkommunale selskaper vises ikke lenger som lokale
  regler, og merket «IKS» står ikke ved en regel. Kommunen har avsnittet «Interkommunale selskaper som kilde»: navnet med lenke til
  selskapets nettsted, merket «IKS» (`neutral`), organisasjonsnummer, område, antall dokumenter og «ikke koblet til en tjeneste». Telleren
  er «interkommunale selskaper som kilde». Et selskap uten kobling skal aldri se ut som en regel for en tjeneste.

## 69. Fylkeskommunenes og statsforvalternes mastere (byggesaken 2026-12-25, docs/42)

- **Samme kort som §68, ordene følger gruppen.** `KommuneDekningKort` og `KommunensTjenesterKort` tar forvaltningsnivået og henter ordene fra
  `GRUPPER` i `tjeneste/kommunetjenester.ts`: overskriften («Fylkeskommunene», «Statsforvalterne»), kolonnen («Fylkeskommune», «Embete»),
  «Fylkeskommunens tjenester» eller «Statsforvalterens tjenester», og myndigheten i pliktart og myndighetskilde («Kompetanse
  (statsforvalteren velger)», «Lagt til fylkeskommunen i loven»).
- **Regionalt, ikke lokalt.** For fylkeskommunene og statsforvalterne heter nivåene «Regionalt skjønn», «Kan ha regional forskrift» og «Skal ha
  regional forskrift» (`nivaTekst`), og hjemmelen står som «Hjemmel for regional forskrift». «Lik i hele landet» er felles.
- **Aktørsiden:** kortet vises for virksomheter med forvaltningsnivå kommune, fylkeskommune eller statsforvalter; API-et sier gruppen
  (`gruppe`). For et embete sier metateksten at sentraliserte oppgaver bare telles hos embetet de er lagt til.
- **Nettsiden** (`gruppetjenester/`) følger §66 og §68: KI-sporet uten bryter, banner med målingene og terskelen. Én side med faner (lenker med
  `aria-current="page"`, `?gruppe=`), fordi de to gruppene har samme struktur. Statsforvalterfanen har i tillegg «Sentraliserte oppgaver»
  (embetene og kilden for fordelingen, «Embetet står ikke i korpuset» som `warning`) og «Klager» (førsteinstansens mastere i `details`).
  Merkene på en master: «Lovpålagt» eller «Kompetanse», «Mot kommunene» (`neutral`), «Sentralisert» (`info`, embetene i `title`) og «Hjemmel
  usikker» (`warning`). Velgeren grupperer enhetene i gruppen og «Andre eiere i kilden» med `optgroup`.
- [Ny, prosjekteierens avgjørelse 2026-12-25] **Medlem av flere grupper (Oslo kommune).** Gruppen er forvaltningsnivået og de ekstra
  medlemmene (`Masteroppsett.EkstraMedlemmer`). På aktørsiden får hver gruppe sitt eget kort, eget forvaltningsnivå først
  (`KommunensTjenesterKort` med `gruppe`); kortet for den ekstra gruppen har merket «Også medlem av fylkeskommunene» (`neutral`) og grunnen
  med hjemmelen i metateksten. På nettsiden er telleren «medlemmer i gruppen», velgeren har alle medlemmene, også de uten skjema, og et
  ekstra medlem har samme merke og grunnen med lenke til hjemmelen. Et skjema hos et embete en
  sentralisert oppgave ikke er lagt til, står for seg under «Publisert, men oppgaven er lagt til et annet embete».

## 70. Arbeidssiden: hva vi gjør, og hvorfor (2026-12-25)

[Ny, arbeidssiden 2026-12-25] `nettside/arbeid/` viser arbeidet åpent, fordi prosjekteieren vil at «alle kan se hva vi gjør». Data:
`data/arbeid/` (se datakontrakten). Loggen bygges av `nettside/tools/eksporter-arbeidslogg.py`; beslutningene, spørsmålene og det som pågår, er
håndskrevne filer.
- **Fire deler i fast rekkefølge:** «Hva som er gjort», «Beslutninger», «Åpne spørsmål» og «Pågår nå», med hopplenker og antall øverst. Over
  hopplenkene står terskelen i klartekst (`purpose-box`) og at juristagentene er KI.
- **Loggen** er en tabell med Dato | Endringen | Målt presisjon, nyeste først. PR-nummeret og tittelen lenker til PR-en på GitHub, så kommer én
  setning om hva den gjør, og område og kategori som metatekst. Hver måling er én linje: hva som er målt, presisjonen med Wilson 95 % og k av n,
  og pillen «holder terskelen» (`success`) eller «under terskelen» (`warning`). `title` har hvem som målte, datoen, regelen og kilden.
- **Tall med to desimaler, tre når avrundingen ville krysset grensen.** 54 av 60 har nedre grense 0,7985; det står «0,799», ikke «0,80», fordi
  «0,80» ville sett ut som at terskelen holder.
- **Ingen gjettet setning.** En flettet PR uten merknad står med tittel og lenke og pillen «Ikke beskrevet ennå» (`neutral`). En PR uten måling
  har grunnen som metatekst («Ikke målt. …»), ikke en tom celle. PR-er som ikke endrer data eller metode (verktøy, tester, ny eksport), står i en
  lukket `details` under tabellen med grunnen.
- **Beslutninger og spørsmål er kort** (`kort-liste`). Overskriften er beslutningen eller spørsmålets tittel. Metalinjen har pillen «Tatt av
  prosjekteieren» eller «Tatt av modelleringen (KI-agent og juristagent)», begge `neutral`: teksten skiller dem, og ingen farge får en ny
  betydning. Kildene lenker til dokumentet på GitHub, og PR-ene til PR-en. Et åpent spørsmål har «Venter på prosjekteieren» (`neutral`), og et
  arbeid som pågår, har «Pågår» (`neutral`) og startdatoen. Hvert kort har id-en som anker (`#b-…`, `#s-…`, `#p-…`).
- **Ingen personnavn, e-postadresser eller interne id-er.** Beslutningstakerne heter bare «prosjekteieren» og «modelleringen (KI-agent og
  juristagent)». Skriptet stopper uten å skrive hvis det finner et navn, en e-postadresse eller en UUID i de fire filene.
- **Ikke i hovedmenyen ennå.** Siden lenkes fra «Siste nytt» på forsiden. Hovedmenyen står i hver side, og den ble ikke endret i samme runde fordi
  flere andre endret nettsiden samtidig.

## 71. Stabile URI-er for mastertjenestene (oppdraget 2027-01-02, docs/43)

[Ny, oppdraget 2027-01-02] `nettside/id/` er navnerommet for varige URI-er. Sidene lages av `nettside/tools/eksporter-tjeneste-uri.py` og
redigeres aldri for hånd.
- **Én side per URI** (`id/tjeneste/<nøkkel>.html`, som Pages svarer med på adressen uten `.html`). Samme hode, meny og fot som de andre
  sidene, men **uten skript**, så sida virker uten JavaScript og har ingen konsollfeil. Overskriften er tittelen, over den står «Mastertjeneste
  for kommunene» (eller «Tilleggstjeneste …») som `eyebrow`, og ingressen sier status med ord. Banneret for KI-sporet står som på oversiktene
  (§68).
- **Fakta i en tabell med radoverskrifter** (`th scope="row"`): URI, nøkkel (med id-en i fasitfila som metatekst), status, gruppe (lenke til
  `id/gruppe/<gruppe>`), pliktart, formål, resultat, hjemmel (med Lovdata-lenkene som på oversiktene), og for en flyttet eller avviklet
  tjeneste mottakeren, grunnen og eventuelt «Erstattet av». URI-er står i `<code>`.
- **Status er et nøytralt merke** («Gjeldende», «Flyttet», «Avviklet», alle `neutral`). Status er systemtilstand, ikke en måling, så den får
  ikke `success` eller `warning` (§68 bruker dem for målingene). Teksten skiller dem.
- **Oversiktene** (`kommunetjenester/`, `gruppetjenester/`) viser URI-en som metatekst («URI: …») i hver master- og tilleggstyperad, lenket
  relativt til `../id/tjeneste/<nøkkel>`. Tilleggstypene og de flyttede masterne har fått ankeret `#m-<id>`, som masterne alt hadde, så
  `side` i registeret virker for alle. Registeret hentes ved siden av oversikten; mangler det, vises sida uten URI-er.

## 72. Den stabile URI-en i appen (prosjekteierens bestilling 2027-01-02, docs/43 §7)

[Ny, 2027-01-02] Komponentene står i `tjeneste/StabilUri.tsx`, tekstene i den rene modulen `tjeneste/tjenesteUri.ts` (vitest). Ingen side lager
sin egen variant.
- **Tjenestesiden:** kortet står øverst i fanen Oversikt, over Metadata, fordi URI-en er tjenestens identitet utenfor appen. Overskriften er
  «Stabil URI» for en master og «Felles tjeneste» for en instans. En instans har metateksten «Instansen hører til mastertjenesten <tittel>»
  med lenke til masteren; er masteren ikke gjeldende i appen (flyttet), står tittelen uten lenke og «(ikke lenger gjeldende i appen)».
  Kortet vises ikke mens data lastes (§15), og en master uten URI sier det i metatekst, ikke som tomt felt.
- **URI-en er en ekstern lenke** (`Link` med `target="_blank"` og `rel="noopener noreferrer"`, §7) med hele URI-en i `<code>`. Kopier-knappen
  står rett etter: `Button` `tertiary` `data-size="sm"` (§27) med teksten «Kopier», som blir «Kopiert» (eller «Kunne ikke kopiere») i to
  sekunder. Første kopier-knapp i appen; bruk `KopierKnapp` for neste.
- **Status** er et `neutral`-merke («Flyttet», «Avviklet») som §71, og bare når tjenesten ikke er gjeldende. Under står statuslinjen
  («Flyttet til Statens vegvesen (org.nr. 971032081)», «Avviklet 04.03.2027, erstattet av bhg-plass»), grunnen og lenke til mottakerens URI.
  Datoer som DD.MM.ÅÅÅÅ (§61).
- **Listene** har URI-en som metatekst under tittelen, som oversiktene på nettsiden (§71): «URI: <nøkkel>» eller «Felles tjeneste: <nøkkel>»,
  nøkkelen som lenke med hele URI-en i `title`, kopier-knapp og statusmerket. Ingen egen kolonne: en URI er for bred, og lista er lang.
  Brukt i tjenestelista, i kommunens tjenester på aktørsiden (raden er en instans, så «Felles tjeneste») og i kjeden for en lov.

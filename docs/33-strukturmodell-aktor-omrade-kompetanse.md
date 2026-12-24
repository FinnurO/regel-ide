# 33. Strukturmodell for forvaltningen: aktør, område, kompetanse

**Status:** SPESIFIKASJON (2026-10-07) · **Gjelder:** virksomhetskatalogen, gruppe/rolle, relasjoner,
og automatisk konvertering av rettskildetekst til strukturdata · **Bygger på:** `docs/20`, `docs/29`,
`docs/32` · **Måledata:** `data/fasit/strukturmodell/` + `src/RegelIde.Data.Tests/Strukturfasit/`

## 0. Hvorfor dette dokumentet finnes

Johann, 2026-10-07: «hvis man ikke har kontroll på hvem som gjør hva og hvem som har ansvaret så gir
det ingen mening å gå videre på å identifisere tjenester, handlinger eller regler. […] prioriteten er å
bevise at modellene er robuste nok til å modellere et utvalg av rettskilder.»

Utgangspunktet var et forslag til konseptuell modell for forvaltning og rettslige subjekter (juridiske
subjekter, organer, organisatoriske enheter, roller, personer, geografiske områder, virkeområder,
seks relasjonskategorier, og skillet struktur/normativitet). Dette dokumentet

1. **måler** hvilke strukturutsagn rettskildene faktisk inneholder (§1–§2),
2. **tester** dagens modell og en revidert modell mot en fasit for fem rettskilder (§3, §6),
3. **spesifiserer** den reviderte modellen (§4) og den automatiske konverteringen (§5),
4. og deler arbeidet i byggbare saker (§8).

Prinsippet fra `docs/32` §1 gjelder uendret: **strukturering skal skje uten gjetting.** Alt i §4–§5 er
utformet slik at det maskinen ikke vet, forblir synlig ukjent.

En lettlest innføring i modellen for lesere uten forkunnskap ligger på nettsiden:
[finnuro.github.io/regel-ide/strukturmodell/](https://finnuro.github.io/regel-ide/strukturmodell/) (`nettside/strukturmodell/`, #325).

## 1. Korpusmåling — hvilke relasjoner står faktisk i teksten?

Målt 2026-10-07 mot den lokale basen: 757 gjeldende lover + 5110 gjeldende forskrifter (kun
`rettskilder.entitetsstatus = 'gjeldende'` — se §7.5 om erstattede versjoner), 407 516 tekstnoder.
For hver relasjonstype: regex-treff × presisjon målt ved manuell lesing av 15 tilfeldige treff
(10 lov + 5 forskrift). Tallene er størrelsesordener — utvalgene er små, og formuleringer mønsteret
ikke fanger er ikke telt.

| Relasjon (forslagets liste) | Treff (noder) | Presisjon | ≈ reelle | Merknad |
|---|---|---|---|---|
| klageinstans for | 1718 | 67 % | 1150 | Sterkest. Mottaker ofte navngitt, førsteinstans implisitt |
| delegerer til | 2875 | 47 % | 1350 | Nesten alltid avgrenset til paragraf |
| instruere | 908 | 27 % | 250 | Nesten bare **negativ** («kan ikke instruere») = uavhengighet |
| omgjøre | 454 | 38 % | 170 | Ofte negativ |
| administrativt underordnet | 775 | 13 % | 100 | Signal kun i frasen «administrativt underordnet» |
| styrer / ledes av | 649 | 13 % | 85 | |
| sekretariat for | 375 | 20–40 % | 75–150 | |
| eier | 631 | 7 % | 45 | «eies av staten» |
| oppretter (organ) | 81 | 36 % | 30 | De fleste organer opprettes ved kgl.res. — utenfor korpus |
| avvikler | 305 | 7 % | 20 | |
| samarbeider med / bistår | 966 / 642 | 40 / 13 % | 390 / 85 | Oppgavebundet, generisk motpart → handlingslag |
| tilsyn med *aktør* | 2246 | ~0 % | ≈ 0 | Tilsyn er nesten alltid «med at regelverket følges» |
| inngår i (organ) | 2105 | 0 % | ≈ 0 | |
| leverer tjenester til | 176 | 0 % | 0 | |
| virkeområde (ordet) | 560 | 7 % | 40 | Betyr nesten alltid *lovens* anvendelsesområde |

**Ikke i forslagets liste, men dominerende:**

| Utsagn | Treff | Presisjon | ≈ reelle | Form |
|---|---|---|---|---|
| kan gi forskrift om … | 5651 | 100 % | 5650 | aktør → tema/bestemmelse |
| treffer vedtak / avgjøres av | 1465 | 73 % | 1070 | aktør → sakstype |
| fører tilsyn med at … | 2246 | ~33 % | 740 | aktør → regelverk |
| oppnevner / utnevner | 1422 | 33 % | 470 | aktør → aktør |
| består av N medlemmer | 147 | 100 % | 150 | organsammensetning |
| rapporterer til | 296 | 45 % | 130 | aktør → aktør |
| gir råd til | 193 | 33 % | 65 | aktør → aktør |

**Konklusjon §1:** lovteksten uttrykker struktur i hovedsak som **kompetanse knyttet til en
bestemmelse** (hvem kan gi forskrift / treffe vedtak / behandle klage / føre tilsyn etter hvilken
paragraf), ikke som kanter mellom aktører. Kanter mellom aktører finnes, men er få, og nesten alle er
**avgrenset** (gjelder visse vedtak/paragrafer) — 85–90 % i utvalget.

## 2. Fasit — fem rettskilder annotert fullt

Fem rettskilder med ulik form, hver med de forskriftene som definerer områdene deres. Alle noder lest
(ikke stikkprøver), hvert utsagn med eksakt sitat og eId, sitatene maskinelt verifisert som
delstrenger av nodeteksten. Formatet: `data/fasit/strukturmodell/FORMAT.md`.

| Kilde (+ ledsagende) | Tekstnoder | Aktører | Utsagn | Tester særlig |
|---|---|---|---|---|
| Sameloven (+ forvaltningsområde-, språkregel-, delegerings-, overføringsforskrift) | 144 | 162 | 285 | områder, klasser av kommuner, valgkretser |
| Energiloven (+ vedtaksmyndighet-, delegerings-, overføringsvedtak) | 339 | 52 | 254 | kompetanse, delegering med unntak, uavhengighet |
| Helse- og omsorgstjenesteloven | 285 | 63 | 192 | organ/funksjon inne i kommunen (#300), statsforvalter |
| Spesialisthelsetjenesteloven + helseforetaksloven (+ refusjonsforskrift) | 378 | 70 | 302 | eierskap, foretaksorganer, helseregion utenfor korpus |
| Domstolloven (+ inndelingsforskrift, to delegeringer) | 726 | 613 | 832 | domssogn/lagdømme, uavhengighet, anke |

**Fasiten er KI-annotert og ikke menneskelig verifisert.** Den er laget for å måle, og målingene er
bare så gode som fasiten. Før terskler låses (§5.4) skal et stratifisert utvalg gjennomgås av et
menneske (sak i §8).

## 3. Funn fra fasiten — hva modellen MÅ kunne uttrykke

1. **Kompetanse er den største kategorien utenom områdelister** (514 av 1865 utsagn; 39 % i de fire
   kildene uten domstollovens kommunelister), og typene er flere enn
   forskrift/vedtak/klage/tilsyn: godkjenning, iverksetting, ikraftsetting, overprøving, utpeking,
   oppnevning, begjæring, samtykke, normering. → Kompetansetype må være **konfigurerbar**, ikke lukket.
2. **Generiske omtaler er vanlige.** Av 960 aktører har 701 en referent teksten selv avgjør (de fleste
   er navngitte kommuner/områder i inndelingslister). Resten avgjøres av **saksforhold** (160,
   «pasientens bostedsregion»), **område** (41, «Statsforvalteren … i sitt område»), **forskrift utenfor
   korpus** (28), lovens departement (5), foregående ledd (5), eller er ukjente (20). Utenom
   domstollovens inndelingslister er under halvparten av aktørene entydige fra teksten alene.
3. **Gruppe er ikke én ting.** Det som i dag heter `gruppe` er i fasiten fordelt på klasse (72),
   rolle (54), område (85) og organ (68). Sameloven viser at forvaltningsområdet og språkkategoriene
   er **både** klasse og område. Domstolloven viser det motsatte problemet: område og organ har samme
   navn («Agder» = fylke, lagsogn, tingrett og lagdømme), og rettskretsen har ikke eget navn — de brukes om kommunen som rettssubjekt og om kommunen som territorium
   i samme lov.
4. **Utsagn på klassenivå.** «Hver kommune skal ha …», «kommunen skal …» gjelder hvert medlem av en
   klasse for seg (distributivt). Modellen må kunne si «klassen K har organ/rolle R» og la det slå ut
   på hvert medlem — uten å liste 357 rader.
5. **Organer og funksjoner inne i ett rettssubjekt** (kommunestyret, koordinerende enhet,
   foretaksmøtet, styret) — bekrefter #300. «Kommunestyret selv» = kompetanse som ikke kan delegeres.
6. **Polaritet og unntak.** 57 negative utsagn (uavhengighet, ikke-delegerbar, «kan ikke omgjøre»).
   Energiloven har delegering med unntak *og* unntak fra unntakene.
7. **Rollenavn har ulik innehaver per paragraf** («beredskapsmyndigheten» = NVE, unntatt § 9-1 siste
   ledd; «departementet» i § 4-4 annet ledd = et annet departement). Avgrensning til paragraf/ledd er
   påkrevd på all tildeling — i dag finnes den på `Myndighetstildeling`, ikke på `VirksomhetRelasjon`.
8. **Kilder utenfor korpus.** 167 utsagn viser til noe som fastsettes utenfor teksten: helseregionene
   (vedtekter), statsforvalternes embetsområder (kgl.res.), RME/Energiklagenemnda (forskrift ikke i
   utvalget). Modellen må kunne ha en hjemmel som ikke er en Lovdata-node.
9. **Områder har intern struktur** som ikke er en flat liste: valgkretser definert ved komplement
   («kommunene som ikke tilhører valgkrets 6»), retning («fra og med Saltdal og nordover»),
   tre nivåer (rettskrets → lagsogn → lagdømme), en kommune delt mellom flere domssogn (domstolloven
   § 66), samme kommunenavn to ganger (Herøy, Våler) og flerspråklige navn i ulik rekkefølge —
   kommuner trenger kanonisk identitet (kommunenummer innen inndeling), ikke navn. Og
   inndelinger som endres over tid (kommunenummer er ikke stabilt, `docs/15` §3.3).

## 4. Revidert modell

### 4.1 Noder — de ekte begrepene som typer

| Nodetype | Eksempel | Bor i | Merknad |
|---|---|---|---|
| `rettssubjekt` | Staten, Oslo kommune, Helse Nord RHF | `Virksomhet` | |
| `organ` | Stortinget, Kongen i statsråd, departement, kommunestyret i Oslo, Energiklagenemnda | `Virksomhet` (orgnr valgfritt) | Organ med `del_av` → rettssubjekt |
| `organisatorisk_enhet` | RME (enhet i NVE), avdeling, koordinerende enhet | `Virksomhet` | |
| `rolle` | reguleringsmyndighet, kommunelege, beredskapsmyndigheten | `Begrep` | Innehas av en aktør, alltid avgrenset |
| `klasse` | kommunene, språkutviklingskommuner, forvaltningsorgan | `Begrep` | Ekstensjonal (listet med hjemmel) eller intensjonal (kriterium) |
| `omrade` | Troms, Karasjok (territorium), Agder tingretts rettskrets, forvaltningsområdet for samiske språk | `Begrep` | Gyldighetsperiode; kode (kommune-/fylkesnr) som attributt, aldri identitet |
| `ordning` | Folketrygden (trygdeordning), Energifondet (fond), en tilskuddsordning | `Virksomhet` (aktørtype `ordning`, orgnr NULL) | [Ny, #353] Ikke-aktør som loven gir en funksjon — se §4.5 |
| `person` | — | — | Utsatt: ingen av de fem kildene navngir personer |

Aktørtypen (`rettssubjekt`/`organ`/`organisatorisk_enhet`) legges som felt på `Virksomhet`, **NULL =
uavklart** — settes automatisk bare der det er entydig (Brreg `KOMM`/`FYLK` → rettssubjekt, samme
regel som `docs/20` §7.2 for forvaltningsnivå), ellers av et menneske. `Virksomhet` blir dermed «aktør»
i ordets juridiske forstand; registeret beskriver den, loven definerer den (CLAUDE.md §0).

**[Bygget, issue #310, 2026-10-07]** `Virksomhet.Aktortype` og `Begrepskategori` ∈ `klasse`/`rolle`/
`omrade` finnes nå (migrasjonen `InnforNodetypeakse`), og de 13 gruppebegrepene er reklassifisert etter
Johanns godkjente liste. Ett avvik fra tabellen over: tre godkjente «organ»-rader (Kongen i statsråd,
med «kongen» slått inn; «stortinget» i reindriftsloven) har ingen `Virksomhet`-rad å bo i — Stortinget
(orgnr 971524960) finnes ikke i katalogen lokalt, og en rad med gjettede data opprettes ikke. De ligger
derfor som `Begrepskategori = 'organ'` til noen oppretter virksomheten (migrasjonen gjør dem til
navneform automatisk der Stortinget-virksomheten alt finnes). Statsforvalter-radene er slått sammen til
én fast, nasjonal klasse.

**[Bygget, issue #311, 2026-10-07] Organene er virksomheter.** Johanns beslutning på #311: migrasjonen
`InnforStrukturkanttabell` oppretter **Stortinget** (orgnr 971524960, aktørtype `organ`) fra et committet
Brreg-øyeblikksbilde (`src/RegelIde.Data/Seed/brreg-971524960-stortinget.json`, hentet 2026-10-07 — en
migrasjon kan ikke kalle Brreg; en test holder SQL-en og fila like) og **«Kongen i statsråd»** som organ uten
orgnr, med hjemmelen (Grunnloven) i proveniensraden for opprettelsen. De tre organ-begrepene («Kongen i
statsråd», den arkiverte «kongen», «stortinget») er navneformer for dem, taggene er flyttet til
virksomhet-laget, og `'organ'` er fjernet som begrepskategori (CHECK og nodebegrep-indeksene). Et organ-
begrep med ukjent term i et annet miljø blir `'gruppe'` (uavklart) — det gjettes ikke på en virksomhet.

**[Bygget, issue #312, 2026-10-08] Områderegisteret.** `Begrep.Omradetype` (fylke | kommune | tettsted | lagsogn |
lagdomme | helseregion | annet) og `Begrep.Omradekode`; identitet = (type, kode) blant gjeldende rader, eller (type,
term) uten kode — ikke navn (Herøy og Våler finnes to ganger, Oslo er fylke og kommune). Bare områder en kilde
NAVNGIR får node (Johanns funn på #312): ingen rettskrets-node — tingretten har `A har_ansvarsomrade` direkte til
kommunene og `A har_sete_i` til rettsstedet, som er SAMME kommunenode der rettsstedet er en kommune og et
tettsted-område i kommunen ellers; lagsogn og lagdømme er områder; statsforvalteren har kantene direkte til
fylkene; helseregionen er et område (vedtektene navngir den). Målt i lokal `regelide` 2026-10-08: 414 områder
(15 fylker, 357 kommuner, 16 tettsteder, 15 lagsogn, 6 lagdømmer, 4 helseregioner, Svalbard), 1 559 kanter (1 553 etter at de 6 navnebaserte
lagmannsrett-kantene ble slettet), 34 nye domstolvirksomheter. Oppslaget «gitt kommune X» er `GET /api/omrader/kommuner/{nr}/tilhorighet`
(`OmradeOppslagTjeneste`). Inndelingsforskriften tolkes av `DomstolinndelingTolker` via #307-mønstrene: 0 uløste
navn, 0 kommuner delt mellom domssogn (domstolloven § 66 annet ledd håndteres som «ikke entydig», ingen velges).
**[ENDRET, Johanns beslutninger 2026-10-08 før merge]** (1) Alle kanter tolkeren leser ut av forskriften (790: tingrett →
kommune 357, sete 61, lagsogn → kommune 357, lagdømme → lagsogn 15) er FORSLAG (`foreslatt_av_ai`, oppdagelseskilde
`monster:inndeling-*`) og godkjennes samlet per hjemmel (`POST /api/strukturkanter/godkjenn-alle?hjemmelRettskildeId=…`,
knapp på områdefanen, hver kant logges i Proveniens). Registerkanter og de kuraterte filene er validert — data fra en
kilde, ikke tolket lovtekst. (2) Lagmannsrett → lagdømme kobles IKKE via navn: ingen tekst i korpus parer dem (domstolloven
§ 10 første ledd gjelder lagmannsrettenes dommere; § 16 første ledd og forskriften § 10 sier bare at hvert lagdømme har én),
så de seks kantene er slettet og rubrikken er «mangler» til en kilde avgjør paret. (3) Oppslaget tar med forslag, merket.
**[ENDRET, issue #345, Johann 2026-10-08] Lagmannsrett → lagdømme.** Punkt (2) bygde på en feillesning. Hjemmelen er
inndelingsforskriften (FOR-2021-01-22-163) § 10 første ledd: «Hvert lagdømme har en lagmannsrett som er ankeinstans for
flere rettskretser.» Domstolloven § 10 var feil kandidat. De seks kantene er lagt inn igjen som FORSLAG:
- Hjemmel: eId `…/163/nor/§10/ledd-1`. Oppdagelseskilde: `monster:lagdomme-lagmannsrett-navneregel`.
- Navneregel: lagmannsretten for lagdømmet «X lagdømme» er «X lagmannsrett»
  (`DomstolinndelingTolker.ParLagmannsretter`, slått opp i Enhetsregisteret). Johann bekreftet den som regel
  2026-10-08, med hjemmel i § 10 første ledd.
- Kantene godkjennes i samme samlede godkjenning som de andre domstolkantene.
- Finnes ikke «X lagmannsrett» eksakt, lages ingen kant, og lagdømmet listes.

**[ENDRET, issue #345, Johann 2026-10-08] Hele kjeden fra forskriften, ned til kommunenivå.** «Alt skal kunne utledes
fra forskriften ned på kommunenivå.» Bare det teksten sier, lagres:
- §§ 2–9: A tingrett `har_ansvarsomrade` kommune.
- §§ 11–16, sogner-leddene: **A tingrett `sogner_til` lagsogn.** Kanten er ny, har oppdagelseskilde
  `monster:inndeling-sogner-til` og hjemmel = ledd-eId. Typekoden er den samme som i fasiten og i mønsteret
  `inndeling-sogner`. O er utelukket fordi fra-noden er en aktør, og det finnes ingen rettskrets-node.
- §§ 11–16, første ledd: O lagdømme `bestar_av` lagsogn.
- **[FJERNET]** De 357 kantene «O lagsogn `bestar_av` kommune» fra #342 er slettet gjennom tjenesten. De var utflatet
  data som teksten ikke sier.
- Kommunens lagsogn og lagdømme **avledes** i `OmradeOppslagTjeneste`: kommune ← tingrett → lagsogn → lagdømme.
  Svaret er validert bare når begge kantene i leddet er validert.

### 4.2 Gruppe er en evne, ikke en type

Svar på Johanns spørsmål (2026-10-07): «er det bedre å ha grupper med en attributt som skiller ulike
grupper, eller modellere med de faktiske begrepene og legge til gruppefunksjonalitet på alle?»

**De faktiske begrepene som typer, og gruppefunksjonaliteten bygget ÉN gang som en felles kant.**

- Ikke «gruppe med type-attributt» — det er dagens tilstand, og fasiten viser hva det gir: én kasse der
  område, klasse, rolle og organ ligger om hverandre og typen er tapt.
- Ikke egen gruppemekanikk per type — `Myndighetstildeling` og `GruppeMedlemskap` har allerede
  identiske felt (koden sier selv at de er «to nivåer i det samme hierarkiet»).

Tre slags tilhørighet ser like ut, men traverseres ulikt — derfor er kanttypen bærende:

| Tilhørighet | Kant | Arves? | Eksempel |
|---|---|---|---|
| medlem av klasse | `M medlem_av` | Ja — det som gjelder klassen gjelder medlemmet (S6) | Karasjok kommune ∈ språkforvaltningskommuner |
| områdesammensetning | `O bestar_av` | Ja, geografisk | Agder tingretts rettskrets = {kommuner} |
| rolle/kompetanse | `I innehar` / `K` | **Nei** — gjelder bare avgrensningen | NVE innehar «konsesjonsmyndigheten» etter § 3-1 |

Statsforvalter-eksempelet (avklart med Johann 2026-10-07): gruppen «statsforvalter» defineres én gang
som fast, nasjonalt begrep (#298) med ti medlemmer; hver omtale i teksten tagges mot gruppen. For
omtaler som er **distributive** («kommunen skal …») er det nok. For omtaler som **parer to grupper**
(«Statsforvalteren er klageinstans for kommunens vedtak») velger området paret: medlemskapet får en
`A har_ansvarsomrade`-kant (Statsforvalteren i Troms og Finnmark → Troms + Finnmark), og oppslaget blir
tagg → gruppe → medlemmer → det medlemmet hvis område dekker saken.

### 4.3 Kanter — én tabell, typestyrt

Alle strukturutsagn lagres som én kanttype med kategori + konfigurerbar typekode (samme drift som
`RelasjonsTypeKonfigurasjon` i dag — nye typer er rader, ikke kode):

| Kat. | Fra → Til | Typekoder (startsett, utvidbart) |
|---|---|---|
| **R** relasjon | aktør → aktør | [ENDRET, #341] Struktur UTEN myndighet: eies_av, ledes_av, sekretariat_for, rapporterer_til, etterfolger, representerer, har_delegert_til (gjennomført delegering). [ENDRET, #352] Avgjort som R (struktur eller hendelse, ikke myndighet): administrativt_underordnet, radgir, oppretter, avvikler. velger og ankeinstans_for er flyttet til K. [Ny, #353] forvaltes_av (ordning → organet som forvalter den) |
| **P** plikt overfor motpart ([Ny, #353]) | aktør (også ordning)/rolle/klasse → **motpart** (valgfri) | samarbeid, avtale, betaling, bistand, informasjon, konsultasjon — med `modalitet` (skal/kan/bør). Se §4.5 |
| **K** kompetanse | aktør/rolle/klasse ([ENDRET, #418]: klasse lest distributivt) → **motpart** (valgfri) og bestemmelse/sakstype | [ENDRET, #341, #352, #355] beslutning; struktur: oppretting, avvikling, organisasjon; oppnevning: oppnevning (med undertype valg/ansettelse/utpeking/oppnevning/utnevning/konstitusjon), avsetting (med undertype avsetting/oppsigelse/avskjed); styring: instruksjon, samordning, delegering, godkjenning, samtykke, palegg; normgivning (med normform); kontroll: tilsyn, revisjon (~~forelegging~~ [FJERNET, #355]); klage og overprøving: klage, omgjoring, overproving (med undertype anke), stadfesting; vedtak (med undertype tilbakekall); sanksjon |
| **F** oppgave/funksjon ([Ny, #368]) | aktør/rolle/klasse → område/klasse/rolle/aktør (valgfri), objekt PÅKREVD | forvaltning, samordning, sorge_for, oversikt, bistand, sekretariatsfunksjon, radgivning, veiledning, kontroll — med `modalitet`. Gir aldri K eller P i seg selv. Se §4.7 |
| **M** medlemskap | aktør/klasse/område → klasse | medlem_av |
| **O** områdesammensetning | område → område | bestar_av |
| **A** ansvarsområde | aktør → område | har_ansvarsomrade, har_jurisdiksjon, har_sete_i, valgkrets_for |
| **G** organtilhørighet | organ/enhet/rolle → rettssubjekt ([ENDRET, #486] `har_medlemmer` også → rolle) | har_organ, del_av ([#355] også fra en stilling: «Høyesteretts direktør» del_av Høyesterett), har_medlemmer (organets faste medlemmer; til kan være rollen medlemmene har, som fasiten domstolloven u11 og statsrådet → statsråd), [Ny, #352] settes_med (sammensetningen i den enkelte sak — saksavhengig), [Ny, #353] tilhorer (ordning → rettssubjekt, bare når hjemlet) |
| **I** rolleinnehav | aktør/klasse ([ENDRET, #418]: klasse lest distributivt) → rolle | innehar (= dagens `Myndighetstildeling` når målet er en rolle) |
| **T** klassenivå | klasse → rolle/organ-type | skal_ha (distributivt: hvert medlem av klassen har …) |

Felles egenskaper på **alle** kanter:

- `HjemmelRettskildeId` + `HjemmelEid` — påkrevd, **eller** `KildeUtenforKorpus` (fritekst +
  lenke) når hjemmelen er kgl.res./vedtekter/instruks (funn 8).
- `AvgrensningParagrafspennJson` (samme strukturerte format som i dag, `docs/20` §7.1) og
  `AvgrensningTekst` (sakstype, «bare ugyldige vedtak») — funn 7.
- `Polaritet` (`positiv`|`negativ`) — funn 6. «Kommunestyret selv» = K med `delegerbar = false` ([Bygget, #341] — se under;
  [ENDRET, #367] nå `delegeringsadgang = uttrykkelig_forbudt`, §4.6).
- `GyldigFra`/`GyldigTil`, `Status` (`foreslatt_av_ai`|`validert`, `docs/20` §2.7), `OppdagelsesKilde`
  (`manuell` | `monster:<id>` | `ki:<modell>` | [Ny, #387] `fasit:<fil>:<id>`) — proveniens for automatisk konvertering (§5) og for
  utsagn lastet fra fasiten (§5.12).
- **[Ny, Johanns beslutninger 2026-10-07] `KildeUtenforKorpusType`** — kildens ART: `kgl_res` |
  `instruks` | `tildelingsbrev` | `vedtekter` | `styrevedtak` | `forarbeider` | `nettside_annet`.
  **`KildeUtenforKorpusDokumentasjon`** — HVOR den er dokumentert: `primaer` (lenken/teksten er selve
  kilden) | `sekundaer` (en tekst som refererer den). Begge er påkrevd når kanten har kilde utenfor
  korpus, og NULL når den har hjemmel i korpus — «ELLER» er eksklusivt (CHECK `ck_strukturkanter_kilde`).
  `nettside_annet` gir arbeidslista over forvaltningsstruktur som mangler forankring i en rettskilde
  (`GET /api/strukturkanter/uten-korpusforankring`). Skillet mellom art og dokumentasjon finnes fordi en
  sekundærkilde kan ta feil om kildens art: en debattartikkel påsto at Tilsynsutvalget for dommere ble
  *opprettet* ved kgl.res. 15. mai 2002, mens primærkilden viser at resolusjonen *oppnevnte* de første
  medlemmene. Rettet testtilfelle (#311): Domstoladministrasjonen `sekretariat_for` Tilsynsutvalget =
  `forarbeider` + `primaer` (Ot.prp. nr. 44 (2000–2001) kap. 11.5.12); Kongen i statsråd `oppnevner`
  Tilsynsutvalget hjemlet i domstolloven; ingen `oppretter`-kant.

**[Bygget, issue #311 «Strukturmodell 6», 2026-10-07]** Tabellen `strukturkanter` (`StrukturkantEntitet`,
`StrukturkantTjeneste`, `Strukturkanter.cs`) — Johanns valg **A: full konsolidering**. Den erstatter
`VirksomhetRelasjon`, `GruppeMedlemskap` og `Myndighetstildeling` (droppet; spor i `[FJERNET]`-kommentarer,
proveniensrad `migrert` per kant og migrasjonens `Down`).

- **Ender:** polymorfe — `FraVirksomhetId` | `FraBegrepId` (nøyaktig én, CHECK) og `TilVirksomhetId` |
  `TilBegrepId` (høyst én; begge NULL bare for K/T). Lovlige nodetyper per kategori står i
  `Strukturkanter.Noderegler` og håndheves i tjenesten (M: til = klasse/område; I: til = rolle; O: område →
  område; G: til = virksomhet …). `'gruppe'` (uavklart) godtas der et begrep med gruppefunksjon godtas.
- **K uten til-node** må si hva kompetansen gjelder: `Objekt` (sakstypen), paragrafspenn eller hjemmel-eId.
- **Typekoder** er rader i `relasjonstype_konfigurasjon`, som har fått `kategori` (identitet = (kategori,
  kode), siden `instruksjon` finnes både i R og K). Startsettet over seedes ved oppstart per (kategori, kode).
- **Sykel** avvises i M og O (bevart fra gruppe-av-gruppe, #164); R har bevisst ingen sykelsjekk.
- **Idempotens:** samme kategori/type/fra/til/objekt/polaritet/hjemmel/avgrensning ⇒ samme kant.
- **Åpne spørsmål (ikke avgjort i #311):** (1) ~~de fem R-kodene som fantes før (`underlagt`, `sekretariat`,
  `klageinstans`, `enhet_i`, `oppgaver_overfort_til`) er beholdt med samme kode~~ — **avgjort og bygget i
  #330**, se under. (2) K-kodene følger tabellen over (`forskrift`, `vedtak` …), ikke FORMAT.md/
  `Strukturkontrakt` (`forskriftskompetanse` …) — avbildningen hører til #313.

**[Bygget, issue #330 «harmoniser gamle og nye relasjonskoder», 2026-10-08]** Hvert forhold har nå ÉN kode og
én lagret retning. De fem R-kodene fra før #311 er konvertert og fjernet (migrasjonen `HarmoniserRelasjonskoder`,
`RelasjonskodeHarmonisering.cs`; fjernet også fra `Strukturkanter.Startsett`, så oppstartsseeden ikke legger dem
inn igjen):

| Gammel kode | Ny kode | Retning | Rader lokalt |
|---|---|---|---:|
| `klageinstans` («har klageinstans hos») | R `klageinstans_for` | fra/til **byttet** | 3 |
| `sekretariat` («har sekretariat hos») | R `sekretariat_for` | fra/til **byttet** | 4 |
| `oppgaver_overfort_til` («fikk oppgavene overført til») | R `etterfolger` | fra/til **byttet** | 2 |
| `enhet_i` | **G** `del_av` — en enhet i en annen virksomhet er organtilhørighet, ikke en relasjon mellom selvstendige aktører | samme | 1 |
| `underlagt` | R `administrativt_underordnet` | samme | 0 |

Migrasjonen teller før og etter og avbryter ved avvik (totalt antall, ingen gammel kode igjen, hver målkode =
før + konvertert, endene kontrollert mot proveniensraden). Målt i lokal `regelide` 2026-10-08: 29 → 29 kanter,
10 konvertert med samme id, 10 proveniensrader (`endret_av = 'migrasjon-330'`, gammel kode og opprinnelige ender
i `kilde_referanser`, som `Down` leser for å snu nøyaktig de radene). KI-oppdagelsen ber nå om
`klageinstans_for`/`sekretariat_for`/`administrativt_underordnet`/`del_av` med retningen spelt ut.

**Avgrensning kan oppdateres** (`PUT /api/strukturkanter/{id}/avgrensning`, `StrukturkantTjeneste.OppdaterAvgrensningAsync`)
— den første oppdateringsveien for en eksisterende kant. Brukt på Energiklagenemnda-raden (Johanns rettelse
2026-10-08, ikke i migrasjonen): «Energidepartementet er klageinstans for Energiklagenemnda» har fått
`AvgrensningTekst` «enkeltvedtak Energiklagenemnda treffer i første instans» og paragrafspenn
`https://lovdata.no/eli/forskrift/2019/10/24/1420/nor/§1/ledd-2` (forskrift om Energiklagenemnda § 1 annet ledd).

**[Bygget, issue #341 «kompetanse med motpart og typologi», Johanns beslutninger 2026-10-08] Grensen mellom K og R.**

*Prinsippet (P1):* A har kompetanse av typen X, eventuelt **overfor B**, når det gjelder Y (bestemmelse eller sakstype),
med avgrensning og hjemmel. Myndighet er **K**, og motparten er kantens til-node. **R** brukes bare om struktur uten
myndighet: eierskap, ledelse, sekretariat, rapportering, etterfølger og representasjon. Klageinstans, instruksjon,
omgjøring, oppnevning, tilsyn med en aktør, avsetting, sanksjon, samtykke, overprøving og forelegging er derfor K, ikke R. [ENDRET, #355] Forelegging er siden tatt ut som K-type og klassifiseres etter rettsvirkningen (se #355-avsnittet under).

| Spørsmål | Svar i modellen |
|---|---|
| «Hvem er klageinstans for B?» | K `klage` med til = B — samme retning som R `klageinstans_for` hadde (fra = klageinstansen) |
| «Kan X delegere?» | K `delegering` (kompetansen til å delegere, «X kan delegere til Y») |
| «Har X delegert til Y?» | R `har_delegert_til` — en GJENNOMFØRT delegering fra et delegeringsvedtak, avgrenset per paragraf. Unntakene i vedtaket («omfatter ikke …») er avgrensning av delegeringen, ikke negativ kompetanse (beslutning 1). [ENDRET, #356] De står i avgrensningen på den positive kanten (med hjemmelsstedet), ikke som egne negative kanter |
| «Kan X gi forskrift?» | K `normgivning` med `normform = forskrift`. Normformene: forskrift, reglement, arbeidsordning, vedtekter, instruks |
| Selvregulering | Ikke en egen type: normgivning der til = fra. Den eneste selvkanten CHECK `ck_strukturkanter_ikke_selv` tillater |
| Privatrettslig instruksjon (morselskap → nettforetak) | Samme modell, feltet `grunnlag = privatrettslig` (beslutning 3). `offentligrettslig`/NULL ellers |
| «Kan kompetansen delegeres videre?» | ~~Feltet `delegerbar` (bool)~~ [ENDRET, #367 / #335] `delegeringsadgang` etter TEKSTEN (`uttrykkelig_tillatt` «kan delegere» / `uttrykkelig_forbudt` «kan ikke delegeres», «X selv» / `ikke_regulert`) og `delegering_slutning` etter alminnelige regler, alltid merket slutning (`trolig_delegerbar` «Kongen» / `trolig_ikke_delegerbar` «Kongen i statsråd», «Grunnloven § 21»). Se §4.6 |

*Typologien og hierarkiet (P2 + Johanns hierarkibeslutning 2026-10-08):* hver K-type har en **familie** og en
**fvl-kategori** i typekonfigurasjonen (`relasjonstype_konfigurasjon.familie`/`fvl_kategori`, kilden er
`Strukturkanter.Kompetansetyper`). `beslutning` står over alle familiene og brukes når teksten bare sier
«beslutningsmyndighet» (sameloven § 2-1 fjerde ledd). Familiene: struktur (oppretting, avvikling, organisasjon), personell
— [ENDRET, #352] heter nå oppnevning, se under — (oppnevning, utpeking, ansettelse, avsetting), styring (instruksjon, samordning, delegering, godkjenning, samtykke, pålegg),
normgivning, kontroll (tilsyn, revisjon), klage og overprøving (klage, omgjøring, overprøving, stadfesting), vedtak og
sanksjon. `forelegging` (beslutning 2) er ikke plassert i en familie av Johann og har familie NULL. Kantene kan filtreres
på familie (`GET /api/strukturkanter?familie=…`), og VirksomhetDetalj grupperer kompetansen på familie.

**[Bygget, issue #352 «rester etter #341», Johanns beslutninger 2026-10-08]**

1. *Familien `personell` heter `oppnevning`.* Johann: «Oppnevningskompetanse … er den mest generelle kategorien. Eksempler:
   Kommunestyret velger forliksrådsmedlemmer. Stortinget velger sivilombud. Et styre ansetter direktør. Kongen i statsråd
   oppnevner et utvalg. Fellesnevner: En aktør gis myndighet til å bestemme hvem som skal inneha en rolle, et verv eller en
   funksjon.» R `velger`, K `utpeking` og K `ansettelse` er derfor K `oppnevning` med motpart, og verbet er bevart som
   **undertype** på kanten (`strukturkanter.undertype`: `valg` | `ansettelse` | `utpeking` | `oppnevning`). Verbene
   («velger», «ansetter», «utpeker», «oppnevner») og ordstammene som avgjør undertypen ut fra et sitat står i
   `kompetanseleksikon.json` («undertyper», versjon 2026-10-08.2). *Hvorfor et felt og ikke bare leksikonet:* leksikonet sier
   hvilke ord som gir oppnevning, ikke hvilket ord en bestemt kant kom fra; uten feltet ville de 26 fasitutsagnene som var
   utpeking/ansettelse mistet opplysningen. Undertypen er bygget som normformen (lukket liste per type, bare på K, NULL = ikke
   angitt, CHECK `ck_strukturkanter_undertype`), men er ikke slått sammen med den. Ansettelse er fortsatt enkeltvedtak: fvl-
   kategorien følger undertypen (`Strukturkanter.FvlKategoriFor`). `avsetting` er en egen type i familien oppnevning som
   motsatsen — **hovedøktens tolkning, Johann bekrefter**. `utnevning` og `konstitusjon` står i fasitsitatene, men er ikke på
   Johanns liste og er ikke lagt til (spørsmål i PR-en).
2. *`ankeinstans_for` er K `overproving`* (familien klage og overprøving) med motpart og undertype `anke` (fra =
   ankeinstansen, til = den hvis avgjørelser ankes). Undertypen `anke` er hovedøktens tolkning (Johann bekrefter): uten den
   kan «hvem er ankeinstans for tingrettene?» ikke skilles fra annen overprøving.
3. *`forelegging` har familien `kontroll`.* Leksikonregelen `vedtak-godkjennes-av` gir `godkjenningskompetanse` (styring),
   ikke vedtak; id-en er beholdt som mønsterets stabile id.
4. *R `administrativt_underordnet`, `radgir`, `oppretter` og `avvikler` blir stående:* de er struktur eller hendelser, ikke
   myndighet. Kompetansen til å opprette eller avvikle er K `oppretting`/`avvikling` (familien struktur).
5. *[Tillegg, Johann 2026-10-08, fasitkontrollen domstolloven u17] Sammensetningen i den enkelte sak er G `settes_med`*, ikke
   `har_medlemmer` (organets faste medlemmer): «I andre saker enn etter første ledd første punktum settes Høyesterett med fem
   dommere». Fra = rollen som deltar (dommer), til = organet; antallet står i `objekt` («fem dommere») og sakstypen i
   avgrensningen. Typen er merket **saksavhengig** i typekonfigurasjonen (`relasjonstype_konfigurasjon.saksavhengig`).
   *Antallet i `objekt`, ikke et tallfelt:* loven sier antallet i former et heltall ikke bærer («minst tre», «en dommer og en
   varadommer», plenum = «alle … som ikke er ugilde»), fasiten har det alt i objektet, og ingen av S1–S9 regner med det ennå.
   Bare u17 er konvertert; u16 og u18 har samme form og venter på Johann.

Migrasjonen `OppnevningsfamilienOgRester` gjør dette i basen (teller før/etter, proveniens, `Down` snur nøyaktig), og
`konvertering-352-oppnevning.py` i fasiten (1797 → 1797 utsagn).

**[Bygget, issue #355 «avslutning speiler innsetting», Johanns beslutninger 2026-10-09]**

Johann la fram to analyser (avslutning av en posisjon og ankedomenet) og godkjente tilpasningen 2026-10-09; samme dag kom
beslutningene om fasitkortene domstolloven:u22, sameloven:u165 og domstolloven:u118 og utfallet av juristdebatten (kort nr. 29 og 58).

1. *Avslutning speiler innsetting.* K `avsetting` (familien oppnevning) har undertypene `avsetting` (verv og styre — motsatsen til
   valg/oppnevning/utpeking: helseforetaksloven § 25 annet ledd, domstolloven § 33a fjerde ledd), `oppsigelse` og `avskjed` (motsatsen
   til ansettelse: helseforetaksloven § 36 første ledd). Oppnevning får `utnevning` (embete etter Grl. § 21: domstolloven § 55 første
   ledd; avskjed bare etter dom, femte ledd) og `konstitusjon` (midlertidig: §§ 55a, 55e, 55f; den opphører, varigheten står i
   avgrensningen). *Hvorfor:* utnevning er ikke ansettelse. Uten skillet svarer «hvem kan sette inn en fast dommer?» Kongen,
   Innstillingsrådet og domstollederen; med det bare Kongen (`GET /api/strukturkanter?begrepId=<dommere>&kategori=K&undertype=utnevning`).
2. *Tilbakekall er ikke oppnevning:* tilbakekall av en tillatelse eller autorisasjon er K `vedtak` med undertype `tilbakekall`.
   Tilbakekall av delegert myndighet hører til delegering.
3. *Sanksjon er en funksjon, ikke en disposisjonstype.* Domstolloven § 33a er en avsetting selv om den er en reaksjon; vilkåret står i
   avgrensningen. Familien sanksjon beholdes for disposisjoner som selv er reaksjoner. Ingen funksjonsfelt.
4. *Ankeinstansen er organet.* Inndelingsforskriften § 10 første ledd er K `overproving`/`anke` fra lagmannsretten til tingretten
   (klassen), avgrenset til eget lagdømme. Parene regnes ut via tingrett → lagsogn → lagdømme (#345) og lagres ikke dobbelt; rettskretsen
   er avgrensning, ikke motpart (L1). Oppslaget `GET /api/virksomheter/{id}/ankeinstans` (`OmradeOppslagTjeneste.AnkeinstansAsync`):
   domstolens områder (A har_ansvarsomrade/sogner_til + O-forfedre) → de positive anke-kantene der domstolen er til-siden (direkte, via
   registrert medlemskap, eller til en klasse uten registrert medlemskap — den siste med hull, teller ikke) → instansen hvis
   ansvarsområde dekker domstolens. Én → `entydig`, flere → `ikke_entydig` (ingen velges), ingen → `mangler`. Lokalt finnes ennå ingen
   anke-kanter og ingen klasse «tingrett» (målt 2026-10-09); de lastes ikke i denne saken (importen er #313).
5. *Ankeadgang er en partsposisjon i regellaget*, utenfor strukturlaget (som møteplikt, §4.4): domstolloven § 37 og § 46 annet ledd
   («departementet kan anke») og «Kommunen er part i saken» (hotl. § 10-7, kort nr. 29). Den strukturelle delen av § 37, «paa det
   offentliges vegne», er R `representerer` (departementet → staten).
6. *Ankehandlingen* (den konkrete anken) hører til sakslaget og er ikke i scope.
7. *«X skal ha en Y» for ett navngitt organ er G `del_av`*, ikke T (T er bare klassenivå): Sametingets administrasjon del_av Sametinget;
   STILLINGEN «Høyesteretts direktør» (en rolle knyttet til nettopp Høyesterett) del_av Høyesterett. G tillot alt rolle som fra; ingen ny
   type. En person kobles til stillingen med I `innehar`.
8. *Ingen modalitet på strukturkanter.* Struktur med lovhjemmel er lovpålagt; modalitet brukes bare på P (CHECK
   `ck_strukturkanter_modalitet` fra #353 håndhevet det alt).
9. *Forelegging er ikke lenger en K-type.* Den klassifiseres etter rettsvirkningen og formålet: bindende svar (godkjenning, samtykke,
   avgjørelse) er mottakerens kompetanse i familien den alt har, og selve foreleggelsen er saksgang (regellaget); rådgivende svar
   (uttalelse, tolkning, merknader) er P `konsultasjon` fra avsenderen med modalitet kan/skal og negativ polaritet for forbud; kontroll
   bare når mottakeren kan undersøke og følge opp. Domstolloven § 51 a første ledd: norsk domstol P konsultasjon (kan) overfor
   EFTA-domstolen, objekt «rådgivende tolkningsuttalelse», ODA artikkel 34 som kilde utenfor korpus; annet ledd: forliksrådene, samme kant,
   negativ; første ledd siste punktum («kan ikke angripes ved anke») er en egen negativ anke-rad. EFTA-domstolens egen kompetanse
   modelleres bare hvis ODA kommer inn i korpuset.

*Migrasjonen `AvslutningSpeilerInnsetting`* (`AvslutningMigrering.cs`): ny CHECK `ck_strukturkanter_undertype`; K `forelegging` ut av
typekonfigurasjonen med alle verdiene i proveniensen (`migrasjon-355`, `slettet`); avbryter og lister id-ene hvis det finnes K
forelegging-kanter (rettsvirkningen kan ikke avgjøres uten teksten); ingen eksisterende kant får undertype (basen har ikke sitatet).
`Down` legger inn nøyaktig den slettede raden (samme Id) og nekter når en undertype fra #355 finnes. **Målt mot lokal `regelide`
2026-10-09:** 1 261 → 1 261 kanter, typekonfigurasjonen 54 → 53 (−K forelegging), 0 K forelegging-kanter, 1 proveniensrad. `Down`
prøvd (53 → 54, proveniensraden borte, gammel CHECK) og kjørt opp igjen.

*Fasiten* (`konvertering-355-avslutning.py`, deterministisk, idempotent, også på `ki-utdata/`): 1 798 → 1 809 utsagn. Undertype fra
sitatet: konstitusjon 5, tilbakekall 5 (hotl. u186, sphl. u253, energiloven u205–u207), avsetting 2, utnevning 2 (domstolloven u120 og
spesialisthelsetjenesteloven u216 — rettet til oppnevning i juristrunden, se under). Kort nr. 58 (domstolloven § 55 femte ledd) er tre
rader, spesialisthelsetjenesteloven u118 («si opp eller avskjedige») to. Forelegging: de 2 K-radene (domstolloven u117, u118) → P
konsultasjon (kan); relasjon/annet:forelegges_for (u52, u56) og annet:intern_forelegging (hotl. u141, u142) står som saksgang. Nye rader:
§ 37 R representerer, § 51 a negativ anke. u275 til = tingrettene, u22/u165 → del_av, u102/u108 → annet:partsposisjon/annet:ankeadgang,
u145 → annet:partsposisjon (til = null). KI-utdata 1 043 → 1 043 (tilbakekall 6, utnevning 1).

*Juristrunden (CLAUDE.md §23, 2026-10-09):* agenten jurist-utfordrer vurderte de 29 radene konverteringen endret eller la til; 13
holdt og 16 fikk innvending (9 lav, 7 middels). Alle er akseptert og bygget inn som regel 10 i skriptet, så ingen uenighet gikk
videre til Johann: konstitusjonsradene fikk motparten dommere og vilkårene/varigheten i avgrensningen (u124, u133, u134, u136, u137);
Innstillingsrådets konstitusjon etter § 55 f annet ledd er en egen rad (L13); u120 har `delegerbar = false` (Grl. § 21: Kongen i
statsråd); u216 «kontaktpsykolog utnevnes» er oppnevning, ikke utnevning (ikke embete — verbet alene avgjør ikke); u94 er unntaket fra
avsettingen (undertype avsetting, fra = null som u93); vilkårene står i avgrensningen på tilbakekallene (u186, u205–u207) og § 51 a
(u117); nye rader for protokollsekretærer og utredere del_av Høyesterett (§ 9), Høyesteretts anke etter § 37 og § 55 h første ledd
(kort nr. 58 for midlertidige dommere).

| Måling (samme treffregel, samme utdata) | Før #355 | Etter #355 |
|---|---:|---:|
| Fasitutsagn | 1 798 | 1 809 |
| Mønster alle: P / G | 92,7 / 48,2 % | 92,7 / 47,9 % |
| Mønster K (fasit 577 → 582): P / G | 88,0 / 49,4 % | 88,0 / 49,0 % |
| KI alle: P / G | 36,5 / 21,2 % | 36,5 / 21,1 % |
| Union alle: P / G | 58,2 / 55,7 % | 58,2 / 55,4 % |
| designtest.py revidert ja / senere lag | 1 719 / 58 | 1 728 / 60 |

Prediksjonene er uendret (934 mønster, 1 043 KI); fallet i gjenfinning er bare at fasiten fikk elleve rader. Leksikonet (versjon
2026-10-09.3) har undertypene med verb og ordstammer; ingen nye mønster-regex er lagt til (ingen målt form med høy nok presisjon).

**[Bygget, issue #356 «konverteringsrester etter #341/#352», 2026-10-09]**

Fasitkontrollen (#309, gjennomgang v5) fant regler som var besluttet, men ikke slo til, og juristdebatten om fasitkortene ga 35 kort
(17 i #356, 18 i #309). Rettelsen er REGLER i `konvertering-356-fasitrester.py` (deterministisk, idempotent, også på `ki-utdata/`), ikke
håndrettede rader. Ingen modellendring og ingen migrasjon:

- *Oppretting og avvikling* (R1): konstituerende/oppretter eller avvikler med kompetanseordlyd («kan opprette/nedsette», «maa ikke
  nedsættes», «treffer vedtak om å opprette/oppløsning», «avgjør om … etablere») er K `oppretting`/`avvikling` (#352 beslutning 4).
  Hendelsen og plikten («skal opprette») står. 10 rader i fasiten, 3 i KI-utdataene (og 1 til oppnevning etter R2).
- *«Det kan oppnevnes»* (R2) er K `oppnevning`/`oppnevning` med fra = null, ikke G `har_medlemmer`.
- *«… kan ikke delegeres»* (R3): `delegerbar = false` på kompetansene i paragrafene loven nevner (sameloven § 2-12 fjerde ledd → §§ 2-9,
  2-10, 2-14). Tekstfunn, ikke slutning; skillet på feltet er #335. Den doble «X selv»-raden (hotl. u62) er slettet (R4).
- *«beslutningsmyndighet»* gir K `beslutning` (R5). Interne foretaksbeslutninger, fordeling mellom RHF-er, avtaleinngåelse mellom
  offentlige rettssubjekter og «øverste valgmyndighet» er også `beslutning` (kort og juristrunden). Leksikonregelen «X avgjør» er
  gjennomgått og står: 4 av 7 prediksjoner treffer et enkeltvedtak i fasiten (57 %), og verbet alene skiller ikke enkeltvedtak fra
  beslutning — en type som ikke kan leses av ordlyden, gjettes ikke av mønsterlaget.
- *Unntak i et delegeringsvedtak er avgrensning* (R6): de 13 negative `har_delegert_til`-radene i energilovens delegeringsvedtak er
  slettet, og unntakene står i avgrensningen på den positive kanten med hjemmelsstedet («FOR-2025-06-26-1340 kap. I femte ledd»). Uten
  en positiv kant blir raden stående og listes (0). I KI-utdataene: 1.
- *Gjennomført delegering* (R0, R7): `delegeringskompetanse` i et ledsagende delegeringsvedtak med «delegerer/delegeres» er R
  `har_delegert_til` (KI-utdataene: 7 rader). «Delegeringen omfatter myndigheten til å endre og oppheve forskrift …» er delegeringens
  rekkevidde (kort nr. 8), ikke departementets egen normgivning.
- *Negasjon som gjentar en positiv rad* føres som avgrensning (kort nr. 30, 50, 62): Tilsynsutvalget («kan ikke vurdere forhold som kan
  overprøves …») har avgrensningen på alle sine kanter; eierstyring i foretaksmøte (hfl § 16) er én kant med unntaket for vilkår ved
  bevilgning som egen kompetanse.
- `kilde_utenfor_korpus` gjelder hjemmelen (lærdom 1): 48 forskriftshjemler i spesialisthelsetjenesteloven-fasiten rettet.

*Juristrunden (CLAUDE.md §23):* to agenter vurderte 74 kort (33 regelendringer, 41 kortrettinger): 51 holdt, 23 fikk innvending (19 lav,
4 middels). 21 er akseptert og bygget inn som regel 10; to er delvis akseptert, og juristen godtok begge i runde 2, så ingen uenighet går
til Johann: oppløsningsverdien for en forskrift i korpuset mangler i formatet (lærdom 2 — egen sak; «ukjent» ville vært en ny feil), og
familien for eierstyring i foretaksmøtet (u51 beslutning mot u56 instruksjon) er et åpent valg for hovedøkta, merket på begge radene.

| Måling (samme treffregel, samme utdata) | Før #356 | Etter #356 |
|---|---:|---:|
| Fasitutsagn | 1 809 | 1 802 |
| KI-utsagn | 1 043 | 1 042 |
| Mønster alle: P / G | 92,7 / 47,9 % | 92,5 / 47,9 % |
| Mønster K (fasit 582 → 596): P / G | 88,0 / 49,0 % | 87,3 / 47,5 % |
| KI alle: P / G | 36,5 / 21,1 % | 36,8 / 21,3 % |
| Union alle: P / G | 58,2 / 55,4 % | 58,2 / 55,6 % |
| designtest.py revidert ja / senere lag | 1 728 / 60 | 1 720 / 61 |

Mønsterprediksjonene er uendret (934). Presisjonen faller fordi fasiten nå sier beslutning eller sanksjon der mønstrene `vedtak-treffe` og
`vedtak-avgjor` sier vedtak (domstolloven § 236, spesialisthelsetjenesteloven § 5-1). KI-laget vinner på R: `har_delegert_til` i
KI-utdataene treffer nå fasiten. Lokal `regelide` har ingen kanter som rettingene gjelder (målt 2026-10-09: 1 261 kanter, ingen K
oppretting/vedtak/delegering eller R `har_delegert_til`), så ingen dataoppdatering.

*Fvl-kategori — på typen, ikke på kanten:* `forskrift | enkeltvedtak | ikke_vedtak` (forvaltningsloven § 2: vedtak =
forskrift + enkeltvedtak). Det er en egenskap ved hva slags kompetanse det er (alle vedtakskompetanser er enkeltvedtak), så
den står på typen. Unntaket er normgivning, der normformen avgjør: `normform = forskrift` gir fvl-kategori `forskrift`
(`Strukturkanter.FvlKategoriFor`); andre normformer gir NULL, fordi om et reglement er en forskrift etter fvl. § 2 c ikke
følger av formen. Satt der det følger av loven uten skjønn: vedtak, pålegg og ansettelse = enkeltvedtak; instruksjon,
samordning, tilsyn og revisjon = ikke_vedtak. Resten er NULL = ikke avklart (f.eks. er en avskjed et enkeltvedtak, men
avsetting av et foretaksstyre er det ikke).

*Hjemmelssted og avgrensning (feilen fra #311):* kanten har to ulike opplysninger om paragrafer —
**hjemmelsstedet** (`hjemmel_eid`: HVOR det står, f.eks. naturgassforskriften § 1-4) og **avgrensningen**
(`avgrensning_paragrafspenn_json`: HVILKE paragrafer det gjelder for, f.eks. energiloven §§ 2-1, 2-2 for
konsesjonsmyndigheten). #311 la `Myndighetstildeling.ParagrafspennJson` i avgrensningen, men alle skriveveiene (veiviseren,
KI-oppdagelsen, samisk-seeden) hadde fylt det med noden der tildelingen står. Modellvalget er **den eksisterende
`hjemmel_eid`** for hvor, ikke et nytt `hjemmel_paragrafspenn_json`: fasiten og konverteringen bruker ett eId per utsagn,
R/K/A/O-kantene hadde alt `hjemmel_eid` med den betydningen, og to felt for «hvor» ville gitt to sannheter. Et spenn som
hvor-opplysning finnes ikke i data (0 av 19). M/I med hjemmel i korpus krever nå hjemmel-eId (før: et avgrensningsspenn).
Merk at docs/20 §2.5 beskrev det gamle feltet som «paragrafer i loven tildelingen dekker» (avgrensning), og «Legg til
tilhørighet»-skjemaet bygget det fra gruppebegrepets lov — migrasjonen skiller derfor på om punktet ligger i kantens EGEN
hjemmel, ikke på en antakelse.

*Migrasjonen `KompetanseMedMotpart`* (`KompetanseMigrering.cs`, teller før/etter og avbryter ved avvik). **Målt mot lokal
`regelide` 2026-10-08:**

| Måling | Før | Etter |
|---|---:|---:|
| Strukturkanter totalt | 1 261 | 1 261 |
| R `klageinstans_for` | 3 | 0 |
| K `klage` (samme fra/til, Energiklagenemnda-radens avgrensning beholdt) | 0 | 3 |
| M/I med avgrensningsspenn | 19 | 0 |
| M/I med hjemmel-eId (spennet var ett punkt i egen hjemmel i alle 19) | 0 | 19 |
| Proveniensrader `migrasjon-341` (gamle verdier, som `Down` leser) | — | 22 |
| K-typer i konfigurasjonen (med familie / med fvl-kategori) | 11 | 24 (22 / 7) |
| R-typer i konfigurasjonen | 17 | 13 |

Avbryter i stedet for å gjette ved R `delegerer_til` (kompetanse eller gjennomført?) og K `iverksetting` (ikke i
typologien) — 0 lokalt. `grunnlag` og `delegerbar` er ikke satt på noen rad.

**[Bygget, issue #418, Johanns avgjørelser 2026-10-29] Klasse som innehaver av kompetanse (K) og rolle (I).** Piloten på barnehageloven
(#375) viste at standardregelen fra #394 løser «kommunen» og «statsforvalteren» til klassene kommune og statsforvalter, mens `Noderegler`
bare tok aktør eller rolle som fra i K. 103 utsagn om kommunens og statsforvalterens myndighet falt derfor bort: godkjenning, dispensasjon,
lokal forskrift, tilsyn, pålegg, stenging, klage og tilskuddsvedtak.

- **(a) K tar klasse som fra**, lest **distributivt** som P (#353) og F (#368): «Kommunen kan gi lokal forskrift» i en lov som retter seg mot
  alle kommuner, gir hver kommune kompetansen. Det er ikke en slutning om lovens innhold; organet som utøver kompetansen, følger av
  kommuneloven. `Strukturkanter.Noderegler[K]`: «aktør, rolle eller klasse». Et område er fortsatt ikke en innehaver.
- **(b) I tar klasse som fra**, slik at en rolle loven selv navngir, kan registreres på klassen: «Kommunen er lokal barnehagemyndighet»
  (barnehageloven § 10 første ledd) er I `innehar` fra klassen kommune til rollen. Kompetanser kan stå både på klassen og på rollen; teksten
  avgjør hvilken. `Noderegler[I]`: «aktør eller klasse». (b) er et tillegg til (a), ikke et alternativ: mange kompetanser står på
  «kommunen» uten rollebetegnelse.
- **Svaret for ett medlem regnes ut og lagres ikke** (#345): `KompetanseViaKlasseTjeneste`,
  `GET /api/virksomheter/{id}/kompetanse-via-klasse`, seksjonen «Via klasse eller rolle (avledet)» under Kompetanse på aktørsiden
  (docs/09 §48). Veien er medlemskapet (utledet via territoriekanten for klassen kommune, #384, eller registrerte M-kanter, også klasse i
  klasse og område i klasse), eventuelt rolleinnehavet (I fra aktøren eller fra klassen), og K-kanten. Retning `har` er K fra klassen eller
  rollen; `overfor` er K med klassen eller rollen som motpart.
- **Svakeste premiss (§4.6)** håndheves i dette oppslaget: svaret er `avledet` bare når alle premissene er minst så sterke; en K-kant som
  ikke er vurdert, gir `uavklart`. Når samme kant nås langs flere veier, brukes den med sterkest svakeste premiss, så færrest forslag, så
  kortest. Kjent avgrensning: premissene er kanter. Klassens egen kunnskapsstatus og standardregelen som løste «kommunen» da K-kanten ble
  lastet, er ikke premisser, fordi kanten ikke bærer hvordan fra-noden ble løst. Det hører til #411.
- **Hull:** en klasse med K-kanter men uten registrert eller utledet medlemskap gir ingen treff. Den listes som hull («om aktøren er medlem,
  avgjøres ikke her»). Lokalt gjelder det klassen statsforvalter (ingen M-kanter, målt 2026-10-29).
- **Andre oppslag** som leser I-kanter, tar fortsatt bare aktør som fra: myndighetstildelingsfasadene (`/myndighetstildelinger`,
  `/gruppebegrep/{id}/tildelinger`) og motpartsoppløsningen i pliktoppslaget (en plikt overfor rollen «lokal barnehagemyndighet» løses ikke til
  kommunene via klassen). Ankeinstansoppslaget håndterte alt K fra et begrep.
- **Rollen som forslag:** `POST /api/gruppebegrep` tar valgfritt hjemmel-eId (`lovreferanseEid`, kontrollert mot korpus) og utsagnsstatus
  (kunnskapsstatus, begrunnelse, godkjenning bare som forslag, oppdagelseskilde). Rollen «lokal barnehagemyndighet» er lagt inn slik, se
  docs/profil/07 §8.

### 4.4 Bevisst ikke i strukturlaget (forslagets punkt 9)

~~11 % av fasit-utsagnene hører til et senere lag og lagres ikke som strukturkanter: samarbeid,
bistand, informasjonsdeling, konsultasjon, saksforberedelse, finansiering/betalingsansvar,
møteplikt. De står fortsatt i fasiten, så de kan måles når det laget bygges.~~

**[ENDRET, issue #353, Johanns godkjenning 2026-10-08] Snudd.** Fasitkontrollen (#309) viste det motsatte: samarbeid,
avtale, betaling, bistand, informasjon og konsultasjon handler om hvem som har ansvar overfor hvem — selve formålet med
strukturmodellen. De er nå kategorien **P** (§4.5). Det som **blir stående ute**, er møteplikt og saksforberedelse
(forelegging, oversending, forberedelse av sak, budsjettforslag), rettigheter som er motstykket til en plikt
(konsultasjonsrett, høringsrett, informasjonstilgang — å lage plikten av retten ville vært å slutte gjensidighet), plikter
for private («Enhver plikter …»), hefte/garanti, bevilgning og avtalens innhold. Målt etter konverteringen: 56 av 1 798
fasitutsagn (3 %) står igjen som «senere lag» (58 etter juristgjennomgangen) (før: 7–8 %, `designtest.py`).

### 4.5 Plikt overfor motpart (P) og nodetypen ordning (issue #353)

**[Bygget, issue #353, Johanns godkjenning 2026-10-08]** Johann la fram en analyse (struktur- vs pliktrelasjoner, plikt som egen
node, fem roller i en betalingsregel, folketrygden som ordning og ikke aktør) med beskjed om å tilpasse den til modellen vi
har. Tilpasningen:

1. **To normative kanttyper, ikke ett nytt lag.** R er beskrivende, K (kompetanse med motpart, #341) er normativ «kan». En plikt
   overfor en motpart er motstykket: **P**, i samme kanttabell, med samme felter som K (fra, valgfri til, hjemmel-eId,
   avgrensning, polaritet, status, oppdagelseskilde) og i tillegg **`modalitet`** (`skal` | `kan` | `bor`, NULL = ikke angitt;
   L14 «modalitet bevares»). Typene: `samarbeid`, `avtale`, `betaling`, `bistand`, `informasjon`, `konsultasjon` — lagt inn
   som **typekoder** i kategorien P (som K-typene), ikke i kantens `undertype`-felt (hovedøktens tolkning, Johann bekrefter).
2. **Den rike plikt-noden finnes i regellaget.** Vilkår, objekt, unntak, tid, mottaker og begunstiget er regel → vilkår →
   **rettsfølge** → unntak (docs/01 §7–§8, L16). P-kanten er den **aktørnære projeksjonen**: hvem som skal, overfor hvem, og
   hvor det står — koblet til regellaget via eId når det bygges.
3. **De fem rollene i en betalingsregel, uten nye felter:** normadressaten i ordlyden = taggens tekstform; ordningen =
   fra-noden; forvaltende organ = R `forvaltes_av` (hjemlet); rettslig ansvarsbærer = G `tilhorer` **bare når hjemlet**
   (ellers ingen kant, synlig hull); betalingsmottaker = `til`, **null når teksten ikke sier det** («utgiftene til X» sier ikke
   hvem som får pengene); begunstiget = avgrensning nå, regellaget senere.
4. **Nodetypen `ordning`** (ikke-aktør som rettskilden gir en funksjon) bor på `Virksomhet` som aktørtype, ved siden av
   rettssubjekt, organ og organisatorisk enhet, med `Virksomhet.Ordningstype` = `trygdeordning` | `fond` | `tilskuddsordning`
   (CHECK `ck_virksomheter_ordningstype`). Hvorfor `Virksomhet` og ikke en begrepskategori: P/R/G har virksomhet-ender, og et
   organ uten orgnr («Kongen i statsråd», #311) bor der alt (hovedøktens valg, Johann bekrefter). En ordning kan bare være
   fra-node i P, R `forvaltes_av` og G `tilhorer`, og til-node i P (`Strukturkanter.OrdningLovSomFra`); `forvaltes_av` og
   `tilhorer` krever en ordning som fra-node.
5. **Generelle parter løses opp til konkrete par, ikke lagret.** «Kommunen skal inngå samarbeidsavtale med det regionale
   helseforetaket i helseregionen» er én P-kant mellom klasser. S6 «hvem har kommune X samarbeidsplikt med?»
   (`GET /api/omrader/kommuner/{nr}/plikter?type=samarbeid`, `OmradeOppslagTjeneste.PlikterForKommunenummerAsync`):
   pliktene **direkte** (fra = kommunens virksomhet), **via registrert medlemskap** (M) og fra en **klasse uten registrert
   medlemskap** — den siste listes med hullet «om plikten gjelder kommunen, avgjøres ikke her» (intensjonal klasse,
   regelevaluering). Motparten løses som Statsforvalter-eksempelet i §4.2: medlemmene av til-klassen hvis
   `A har_ansvarsomrade` dekker kommunen eller et område den ligger i — `entydig` | `ikke_entydig` (ingen velges) | `mangler`
   med hull (helseregionenes inndeling står ikke i lov; den kommer fra vedtektene, ekstern kilde, #340) | `ikke_angitt`.
   Lokalt finnes helseregion → fylke-kantene fra vedtektene alt (#312), så paret kan regnes ut når RHF-klassens medlemmer er
   registrert. [ENDRET, #353-retting etter koordinatorens kaldtest 2026-10-09] Oppslaget går i **begge retninger**: det kommunen
   skal (`retning = kommunen_skal`) og det andre skal overfor kommunen (`overfor_kommunen`, kommunen er til-siden — direkte
   eller via registrert medlemskap); motparten er da pliktsubjektet, løst på samme måte. Klasser uten registrert medlemskap listes for ALLE kommuner (de kan gjelde dem) — det er støy til
   medlemskapet er lastet eller kan avgjøres, men den er merket, ikke skjult.
6. **Gjensidighet registreres som teksten sier den.** Én P-kant per pliktsubjekt (L13). Samarbeid mellom medlemmer av samme
   klasse er én kant fra klassen til seg selv (CHECK `ck_strukturkanter_ikke_selv` har unntaket for P med begrep-ende).
7. **Avtaleplikt, avtale og det avtalen etablerer er tre ting.** Plikten til å inngå avtale er P `avtale`. Den inngåtte
   avtalen er en ekstern kilde (kildetype `avtale`, #340 — ikke bygget). Det avtalen etablerer, er R/K-kanter hjemlet i den.

**Folketrygden — slått opp, ikke gjettet.** Folketrygdloven ligger i den lokale basen (ELI `lov/1997/02/28/19`, gjeldende).
§ 21-11 a første ledd: «Helsedirektoratet skal forvalte kapittel 5, sikre rett ytelse til den enkelte og ha ansvaret for å følge
opp og kontrollere tjenester, ytelser og utbetalinger» (eId `https://lovdata.no/eli/lov/1997/02/28/19/nor/§21-11a/ledd-1`).
Det gir R `forvaltes_av` Folketrygden → Helsedirektoratet, avgrenset til kapittel 5. For de andre kapitlene sier
folketrygdloven ikke «forvalte» om noen (§ 21-11 første ledd gir Arbeids- og velferdsdirektoratet **vedtakskompetanse**, ikke
forvaltning) — synlig hull. Ingen bestemmelse sier at folketrygden tilhører staten — ingen `tilhorer`-kant. Fasitkommentaren
«forvaltes av Nav (utenfor korpus)» var en antakelse uten kilde og er erstattet. Hvilket kapittel betalingsplikten i
spesialisthelsetjenesteloven § 5-3 annet ledd hører under, sier ikke loven.

**Migrasjonen `PliktOgOrdning`** (`PliktMigrering.cs`, teller før/etter, proveniens `migrasjon-353`, `Down` snur nøyaktig og
nekter når det finnes P-/forvaltes_av-/tilhorer-kanter, en modalitet eller en ordning). **Målt mot lokal `regelide`
2026-10-09:** 1 261 → 1 261 kanter, typekonfigurasjonen 46 → 54 (P ×6, R `forvaltes_av`, G `tilhorer`), 0 kanter flyttet (ingen
R `samarbeider_med`/`bistar` lokalt — kodene har aldri stått i startsettet), 0 proveniensrader. `Down` prøvd mot lokal base
(54 → 46, kolonnen `modalitet` borte) og kjørt opp igjen.

**[ENDRET, juristgjennomgangen 2026-10-09, godtatt av koordinatoren] Betalingsmottaker og modalitet.**
- *Betalingsmottakeren:* sier teksten HVEM utgiftene er sine — genitiv («Det regionale helseforetakets … utgifter») eller
  «utgifter som påføres X» — er `til` = X; det er en tekstlesning, ikke en slutning. Bare formål («utgifter til behandling …»,
  «utgiftene til kontrollkommisjonenes virksomhet») gir `til` = null. Spesialisthelsetjenesteloven § 5-2 første ledd første
  punktum: til = det behandlende RHF-et (at det må være et ANNET RHF, kodes ikke); annet punktum: null. Sameloven § 1-4 første
  ledd (u5/u6): til = fylkeskommunene og kommunene. § 5-3 første ledd siste punktum («… skal de dekkes av vedkommende
  helseinstitusjon») er tapsfordeling, ikke plikt overfor en motpart: `annet:tapsfordeling`.
- *Modalitet:* «Det samme gjelder …» arver modalverbet i setningen det viser til (§ 5-2 første ledd annet punktum → skal). Normativ
  presens uten modalverb («dekkes av staten», «Staten dekker», «Staten yter») = skal, notert som presens. Et punkt i en liste får
  innledningens modalverb («Plikten til å konsultere … gjelder for» → skal). «Departementet kan pålegge samarbeid mellom kommuner»
  (hotl. § 6-6): «kan» hører til departementets K `paleggskompetanse` (var vedtakskompetanse — samme regel gir også energiloven
  u119 og u204), kommunenes plikt er P samarbeid med modalitet skal, avgrensning «når pålegg er gitt», og det konkrete pålegget er
  en kilde utenfor korpus. Domstolloven § 19 annet ledd («Domstolens leder kan ellers be lagmannsretten om å foreta tilkalling …»,
  u43) er verken «A kan pålegge B» eller «B kan, etter samtykke fra A», men «A kan be B om»: en adgang til å be om bistand, ingen
  plikt for B → `relasjon/annet:anmodning_om_bistand`, ikke P.
- *Hjemmelen på punktumnivå:* § 5-2 første ledd har ingen punktum-noder i korpuset (bare ledd-eId), så punktumet står i
  kommentaren/avgrensningen, ikke i eId-en.

**Fasiten** (`konvertering-353-plikt.py`, deterministisk, idempotent, også på `ki-utdata/`): 1 797 → 1 798 utsagn. 77 til plikt
(samarbeid 21, betaling 18, bistand 14, informasjon 13, konsultasjon 8, avtale 3); modalitet fra sitatet 48, fra setningen 13,
fra innledningen til lista 7, normativ presens 6, «Det samme gjelder» 1, pålegg 1, null 1 (spesialisthelsetjenesteloven u190:
«skal … sørge for samarbeid …, slik at … kan ivareta» — to modalverb). Betalingsmottakeren beholdt i 3 utsagn (genitiv / «som
påføres»), satt til null i 3 (formål). Én betaling er `annet:tapsfordeling`, én bistand er `annet:anmodning_om_bistand`, og tre
vedtakskompetanser med «kan pålegge» er `paleggskompetanse`. Folketrygden (spesialisthelsetjenesteloven a39 og helse- og
omsorgstjenesteloven a56) og Energifondet er entitetstype `ordning`; «forvalteren av Energifondet» er snudd til `forvaltes_av`;
ett nytt `forvaltes_av` fra folketrygdloven (noden lagt i `noder/`, folketrygdloven som ledsagende kilde med bare den ene noden).
KI-utdata 1 043 → 1 043, 43 til plikt.

**Leksikonet** (versjon 2026-10-09.2): «skal samarbeide med» → samarbeidsplikt, «skal inngå (samarbeids)avtale med» →
avtaleplikt, «skal dekkes av» og den aktive «X skal dekke utgifter» → betalingsplikt (til = Y bare ved genitiv eller «som påføres
Y»; presens = skal), «skal gi opplysninger til» → informasjonsplikt, «skal innhente uttalelse fra» → konsultasjonsplikt (uten «fra»
er det saksforberedelse). Modaliteten tas fra modalverbet i treffet, ikke fra regelen.

| Måling (samme treffregel) | Før #353 | Etter #353 |
|---|---:|---:|
| Fasitutsagn | 1 797 | 1 798 |
| Mønster alle: P / G | 93,9 / 47,2 % | 92,7 / 48,2 % |
| Mønster P (fasit 77; før: «senere lag» 39): P / G | – / 0 % | 58,1 / 23,4 % |
| — samarbeidsplikt (21) / avtaleplikt (3) / betalingsplikt (18) | – | 77,8 / 33,3 · 66,7 / 66,7 · 47,4 / 50,0 % |
| — informasjonsplikt (13) / konsultasjonsplikt (8) | – | 0 treff (fasitens former er passiv «skal informasjon utleveres til» og lister) |
| KI alle (samme utdata, konvertert): P / G | 36,6 / 21,3 % | 36,5 / 21,2 % |
| KI P: P / G | (senere lag 35,9 / 35,9 %) | 32,6 / 18,2 % |
| Union alle: P / G | 58,3 / 55,1 % | 58,2 / 55,7 % |
| designtest.py revidert ja | 91 % (1 642) | 96 % (1 719) |

Flere av mønsterlagets falske positive i P er «ikke i fasiten» og ser ut som fasitutelatelser («Utgiftene dekkes av det
offentlige», domstolloven § 105 a; «Kommunen dekker reiseutgifter for behandlingspersonell …», hotl. § 11-1) — ikke målt som
riktige; de vurderes i #309. KI-tallene er de lagrede utdataene fra #308 konvertert med samme skript, ikke en ny kjøring med
den nye instruksen.

### 4.6 Utsagnsstatus: kunnskapsstatus, godkjenning, historikk og versjonert hjemmel (issue #367 + #335)

[Ny, issue #367, Johanns beslutning 2026-10-15: #367 og #335 i én migrasjon, `UtsagnsstatusOgDelegeringsadgang`] Bygget etter
docs/34 §3–5 og metodenotatet (docs/profil/03 §5 og §8). Hvert felt på `strukturkanter`:

| Felt | Verdier | Regel |
|---|---|---|
| `status` = **godkjenning** | `maskinelt_foreslatt` \| `manuelt_foreslatt` \| `faglig_vurdert` \| `godkjent` \| `avvist` | Gamle verdier: `foreslatt_av_ai` → `maskinelt_foreslatt`, `validert` → `godkjent`. Forslagskøen og «godkjenn» gjelder de tre første. [ENDRET, #313/#374, Johanns beslutning 2026-10-15] «Avvis» setter `avvist` med `sist_endret_av`/`sist_endret_tidspunkt` og valgfri `avvisning_begrunnelse` (CHECK-er i migrasjonen `AvvistSomStatus`); raden slettes ikke. Avviste skjules av den globale spørrefilteren (som foreldede) og vises med «vis avviste» |
| `kunnskapsstatus` = **metode** | `tekstfunn` \| `normalisering` \| `fortolkning` \| `avledet` \| `eksternt_dokumentert` \| `uavklart` \| `omstridt` \| `foreldet`; NULL = ikke vurdert | CHECK: eksternt dokumentert krever kilde utenfor korpus; tekstfunn og normalisering krever hjemmel i korpus med eId; fortolkning krever `begrunnelse` og minst ett av `tolkningsargumenter` (ordlyd, kontekst_system, formal, forarbeider, praksis, reelle_hensyn, antitetisk_analogisk); foreldet krever entitetsstatus foreldet. Avledet krever minst én rad i `strukturkant_premisser` (constraint-trigger, utsatt til commit). Ingen eksisterende rad fikk en verdi |
| `entitetsstatus`, `erstatter_kant_id` | `gjeldende` \| `foreldet` | En revisjon (`POST /api/strukturkanter/{id}/revisjon`) gir en ny rad; den gamle blir foreldet, ikke slettet. Alle oppslag ser bare gjeldende rader (global spørrefilter). Identitetsregelen gjelder ikke når kunnskapsstatus er `omstridt` |
| `profilversjon` | `arbeidsutkast-2026-10-09` | Settes på nye rader som får en kunnskapsstatus |
| `hjemmel_node_id`, `hjemmel_endret_tidspunkt` | FK til `rettskilde_noder` | Settes når kanten opprettes (nøyaktig én gjeldende node med eId-en). Migrerte rader fikk noden i sin egen hjemmel-rettskilde; NULL med eId vises «hjemmelversjon ukjent». Lovdata-resynken (`RettskildeImportTjeneste.OpprettNyVersjonAsync`) og håndbokrevisjonen flagger kanten når nodens deltre (noden og undernodene, også avslutningsnoder fra #361) har annen tekst i den nye versjonen — ellers ikke. Ingenting annet endres |
| `delegeringsadgang`, `delegering_slutning` | se tabellen i §4.3 | Bare på K; slutningen bare ved `ikke_regulert`. Delegeringskompetansen selv får ingen verdi (den ER delegeringsregelen) |

**Avledede svar** lagres ikke (#345): ankeinstans-oppslaget svarer med `kunnskapsstatus = avledet` og premissenes kant-id-er (anke-kanten,
områdekjeden, instansens ansvarsområde, medlemskapet); pliktoppslaget for en kommune merker et treff `avledet` når det bygger på mer enn
den ene lagrede plikten (medlemskap, motpartsoppløsning). [Ny, #418] Kompetanse via klasse eller rolle (§4.3) svarer med statusen etter
svakeste premiss (medlemskap, rolleinnehav, K-kanten), som tilhørigheten i §5.13.

**[Ny, Johanns beslutning 2026-10-27] Svakeste premiss — en generell regel.** Et avledet utsagn (en kant eller et svar som bygger på
andre utsagn) får **aldri** sterkere kunnskapsstatus enn det svakeste premisset. Regelen gjelder alle avledninger, lagrede og beregnede
(etterfølger, utledet medlemskap, standardregler, ankeinstans, pliktoppslag, F-kanter fra migrasjoner), ikke bare etterfølgeren i §5.9.3.
Den samme setningen står i metodenotatet (docs/profil/03 §5, «Statusen følger utsagnet»). Konkret:
- Et premiss som er `uavklart`, `omstridt` eller **ikke vurdert** (NULL) gir ikke et `avledet` svar som om det var avgjort: utsagnet
  blir `uavklart` (eller `omstridt`), og premisset nevnes.
- En lesning som selv er `tekstfunn` eller `normalisering`, men som bare gjelder fordi et annet utsagn er `fortolkning`, blir
  `fortolkning` (som etterfølgeren etter P2/S2 når opphøret er lest etter P1).
- Et premiss som er avvist eller foreldet, bærer ikke slutningen lenger.
- **Rangering** [Johanns beslutning 2026-10-27], sterkest først: `tekstfunn` = `eksternt_dokumentert` > `normalisering` > `avledet` >
  `fortolkning` > `uavklart` > `omstridt`. Et premiss uten vurdert kunnskapsstatus (NULL) regnes ikke som sterkere enn `uavklart`.
  `foreldet` bærer ingen slutning. Rangeringen gjelder bare når premisser sammenlignes i en avledning. Den gjør ikke vokabularet i
  docs/profil/03 §5 til en generell kvalitetsskala.
- **Målt 2026-10-27 (lokal base)** mot regelen: se §5.11 (#386). Bruddene er registrert i #411 og ikke rettet i #386.

**[Ny, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] To spor på samme modell.** Godkjenningen er filteret, ingen data kopieres:
- **KI-sporet** (standard) viser alt i sammenheng, også maskinelle forslag. Avvist vises aldri.
- **Kvalitetssikret** viser bare `godkjent` og `faglig_vurdert` (`Spor.ErKvalitetssikret`). Skjemaforslag teller bare som `Godkjent`. Et ledd som
  godkjennes, flytter seg fra det ene sporet til det andre. Et svar som går via et premiss utenfor sporet (områdekjeden, organet, medlemskapet),
  blir et hull, ikke et svar.
- [ENDRET, Johanns svar 2026-12-07 (1)] **`faglig_vurdert` fra en fasitimport** (oppdagelseskilde `fasit:`) er KI-sporet. Fasitene er laget av en
  KI-agent og kontrollert av juristagenten, ikke av et menneske. Dataene endres ikke; linsen avgjør.
- [Ny, Johanns svar 2026-12-07 (2)] **En node som bare er foreslått** (begrep med godkjenning `maskinelt_foreslatt`, `manuelt_foreslatt` eller
  fasit-`faglig_vurdert`; NULL regnes som gjeldende, §5.16) holder kantene og premissene som går til den, ute av «Kvalitetssikret»
  (`Spor.ErNodeKvalitetssikret`). [ENDRET, prosjekteierens avgjørelse 2026-12-07] Det gjelder også en aktør som bare er foreslått (§5.23). Rollen «kommunens klageorgan» opprettes som maskinelt forslag med `POST /api/ki-sporet/kommunens-klageorgan`
  (tørrkjøring som standard, `?skriv=true`, idempotent; `KiSporRolleTjeneste`). Hjemmel og tolkning er forhåndsklassifiseringens (n127, fvl.
  § 28 andre ledd, fortolkning), og navnet er «kommunens klageorgan», ordet importene slår opp. Utdanningsdirektoratet venter i aktørkøen. [ENDRET 2026-12-07] Det opprettes nå av KI-aktørsveipet som maskinelt forslag (§5.23).
- **Hvem som har målt** står i registeret (`malt_av`): `ki-jurist` (juristagenten, en KI) eller `ki-fasit` (treff mot den KI-annoterte
  strukturfasiten). Ingen måling er gjort av en menneskelig jurist.
- **Tillit er målt presisjon per regel**, ikke en vurdering per forslag. Hvert ledd slår opp regelen sin i presisjonsregisteret
  (`data/fasit/presisjon.json`, kontrollert av `presisjon.py`, beskrevet i `data/fasit/PRESISJON.md`) med lengste prefiks på oppdagelseskilden
  (`strukturkanter`, `tjenester`) eller regelen (`handling_masterforslag`). En regel uten måling er «ikke målt», aldri et anslag.
- **API:** `GET /api/kjeden/{id}?spor=ki|kvalitetssikret` (standard `ki`, ukjent verdi gir 400) har `spor`, `merker` per ledd og
  `utelatteTjenester`. Hver tjeneste har `utelatt` (premissene utenfor sporet). `GET /api/presisjon` gir registeret.

**Kategorier bundet til en lov** (docs/profil/03 §8): typekonfigurasjonen har `fvl_kategori_hjemmel` («forvaltningsloven (LOV-1967-02-10)
§ 2»), `fvl_kategori_gjelder_fra` (1970-01-01, lovens ikrafttredelse slik korpuset har den) og `fvl_kategori_gjelder_til` (tom: den nye
forvaltningsloven er ikke i kraft).

**«Kongen» og «Kongen i statsråd»** (#335 AC1, Johanns beslutning 2026-10-08: samme aktør, forskjellen ligger på kompetansen): virksomheten
Kongen i statsråd har fått navneformen «Kongen», og taggene med teksten «Kongen» er flyttet dit (lokalt 7 av 12; 5 står på «Kongen i statsråd»).

**Fasiten** er konvertert med `konvertering-367-utsagnsstatus.py` (regler D0–D5 og K1, se skriptet og FORMAT.md).

### 4.7 Oppgave/funksjon (kategori F, issue #368)

**[Bygget, issue #368, Johanns beslutning 2026-10-15: F er et eget begrep, og ingenting flyttes automatisk før en juristrunde på
kandidatene]** Definisjon, typer, eksempler, moteksempler og grenser står i begrepsmanualen (docs/profil/02 §F); her står modellen,
juristrunden og målingen.

**Modellen.** Kategori `F` i `strukturkanter`: fra = aktør, rolle eller klasse (ikke ordning); `objekt` = oppgaven, PÅKREVD (CHECK
`ck_strukturkanter_oppgave_objekt`); `til` valgfri (område, klasse, rolle eller aktør oppgaven gjelder); `modalitet` lov på P og F
(`ck_strukturkanter_modalitet`). Ni typer (`Strukturkanter.Oppgavetyper`): forvaltning, samordning, sorge_for, oversikt, bistand,
sekretariatsfunksjon (ikke «sekretariat» — det var R-koden #330 fjernet), radgivning, veiledning og kontroll — de to siste er lagt til i #368 (barnehageloven-piloten «veilede og påse»; juristrunden).
Visningen har ingen «overfor»: «har samordningsoppgave (skal) beredskapsarbeid», «… — gjelder B». **F gir aldri K eller P i seg selv**:
ingen kode slutter en K- eller P-kant fra F, og kompetanse- og pliktoppslagene ser ikke F (`OppgaveFunksjonTests`).

**Juristrunden (CLAUDE.md §23).** Kandidater: K `samordningskompetanse`, R `sekretariat_for`, R `radgir`, P `bistandsplikt`, `annet:*`
med oppgaveordlyd og andre typer der sitatet har «skal sørge for/samordne/føre oversikt/veilede/være sekretariat/forvalte» — 189 i
fasit, KI-utdata og lokal base (pluss fire rader runde 1 viste at søket bommet på). Utfallet per kort står i
`data/fasit/strukturmodell/juristrunde-368-oppgave.json`.

| | Fasit | KI-utdata | Lokal base | Sum |
|---|---:|---:|---:|---:|
| F (raden erstattes) | 29 | 20 | 0 | 49 |
| begge (raden står, F legges til) | 9 | 3 | 1 | 13 |
| behold | 75 | 53 | 3 | 131 |

Runde 1: 141 holder, 48 innvendinger (21 middels, 27 lav, 0 høy, 0 prinsipielle). Modelløren aksepterte 48 og svarte delvis på 4;
juristen godtok alle i runde 2 (1 godtar, 9 presiseringer, 0 fastholder). Ingen uenighet går til Johann. Det runden endret:
sekretariat og rådgiver er R alene når teksten bare sier relasjonen (F bare med eget innhold — `radgivning` brukes derfor ikke i
fasiten); «sørge for at» avgjør ikke typen alene (P konsultasjon og P avtale i to kort); ny type `kontroll` for «påse at»; modalitet
null ved attributiv form; K oppnevning ved siden av F «overordnet ansvar» står som egen fortolkning (hotl. u91/u92, shl. u213). Funn
som ikke er F (R radgir som er P konsultasjon, P bistand som er informasjonsplikt, P samarbeid sluttet fra F i shl. u187/u188 m.fl.)
er meldt som egen sak (#380). [Johanns beslutning på PR #381, 2026-10-16] Ingen ny type for innsats («arbeide for», «fremme») eller for en
tjenestesektor som bærer; begge står som åpne spørsmål med eksempler i begrepsmanualen (§F) og avgjøres i barnehageloven-piloten (#375).

**Fasiten** (`konvertering-368-oppgave.py`, deterministisk, idempotent, også på `ki-utdata/`): 1 802 → 1 825 utsagn, 52 oppgaverader
(sorge_for 23, oversikt 8, veiledning 8, samordning 6, forvaltning 4, bistand 2, kontroll 1; fortolkning 50, tekstfunn 2). KI-utdata
1 042 → 1 051, 29 oppgaverader (ingen kunnskapsstatus, som i #367).

**Migrasjonen `OppgaveFunksjon`** (`OppgaveMigrering.cs`): CHECK-ene over, de ni F-typene i typekonfigurasjonen, og BARE juristrundens
utfall for de fire lokale kandidatene (R sekretariat_for fra KLAGENEMNDSSEKRETARIATET): tre behold (Energi- og Konkurranseklagenemnda:
«de oppgavene som lederen pålegger» er en henvisning, ingen F; Klagenemnda for utdanning: ingen hjemmeltekst), én begge
(Stiftelsesklagenemnda: «sekretariat som foretar saksforberedelse» → ny F sekretariatsfunksjon, kunnskapsstatus `avledet` med R-kanten som
premiss, status `maskinelt_foreslatt`, oppdagelseskilde `ki:juristrunde-368` — godkjennes i forslagskøen). Ingen kant flyttet. Teller
før/etter og avbryter ved avvik; `Down` sletter nøyaktig radene med `migrasjon-368`-proveniens og nekter når det finnes F-kanter
registrert etter migrasjonen. **Målt mot lokal `regelide` 2026-10-16 (kjørt ved API-oppstart):** 1 303 → 1 304 kanter, typekonfigurasjonen +9 (F), 1 ny F-kant (KNS sekretariatsfunksjon «saksforberedelse» → Stiftelsesklagenemnda, avledet, premiss = R-kanten 6d5b8668…), 1 proveniensrad, 0 kanter flyttet. `Down` er prøvd i `OppgaveMigreringTests` (ikke mot lokal base).

**Leksikonet** (2026-10-16.2) og mønsterlaget: `oppgave-fore-oversikt`, `oppgave-veilede`, `oppgave-pase`, `oppgave-forvalte`, og `samordning-samordne` (fra #341) gir nå samordningsOPPGAVE, ikke samordningskompetanse: Johanns beslutning om F
og juristrunden (energiloven u160 «Beredskapsmyndigheten skal samordne beredskapsarbeid»). K samordning står i typologien for tekst som
gir bindende virkning, men den kan ikke leses av ordet alene.

| Måling (samme treffregel) | Før #368 | Etter #368 |
|---|---:|---:|
| Fasitutsagn / KI-utsagn | 1 802 / 1 042 | 1 825 / 1 051 |
| Mønster alle: P / G | 92,5 / 47,9 % | 92,5 / 47,5 % |
| Mønster K (fasit 596 → 595): P / G | 87,3 / 47,5 % | 87,9 / 47,4 % |
| Mønster F (fasit 52): P / G | – | 66,7 / 7,7 % |
| — oppgave-fore-oversikt / samordning-samordne | – | 100 / 100 % · 66,7 / 100 % |
| KI alle: P / G | 36,8 / 21,3 % | 37,9 / 21,8 % |
| KI F: P / G | – | 51,7 / 28,8 % |
| Union alle: P / G | 58,2 / 55,6 % | 58,8 / 55,7 % |
| designtest.py revidert ja | 1 720 (95 %) | 1 745 (96 %), F 52 |

[ENDRET, Johanns beslutning på PR #381, 2026-10-16] **`oppgave-sorge-for` er fjernet fra mønsterlaget; typen `sorge_for` står.** Målt
med regelen: 36 treff, 5 riktige (13,9 % presisjon), mønsterlaget alle 89,6 / 47,8 %. 27 treff hadde ingen rad i fasiten, blant dem
saksbehandling («Retten skal sørge for at dom i straffesak blir forkynt»), og juristrunden viste at «sørge for at» også kan være P
konsultasjon eller P avtale. Den står under «Forkastede mønstre» i maling-monster.md. F-gjenfinningen i mønsterlaget er derfor lav (7,7 %);
sørge-for-ansvaret settes av juristrunder og KI-laget (KI F 51,7 / 28,8 %). KI-tallene er de lagrede utdataene fra #308 konvertert med samme skript, ikke en ny kjøring.

### 4.8 Standardene modellen kobles mot [NY, CPRMV, 2026-12-02]

Strukturmodellen er vår egen. Koblingene til internasjonale og norske standarder står i profilforslagets mappingnotat
(docs/profil/04): ELI og Akoma Ntoso for kildelaget (§2), LKIF Core, UFO-L og LegalRuleML (§3), og standardlandskapet i §7
(LOMO, CPOV, CPSV-AP og CPSV-AP-NO, ELI-ontologien, FLINT, ODRL og nordiske initiativer). Mappingene er informative.

**CPRMV** (Core Public Rule Management Vocabulary, 0.4.3, MinBZK/ICTU) er vurdert, og prosjekteieren besluttet
2. desember 2026 å **følge med**, som for RUML og HTML4EU. Det er ikke en standard i profilen, og 04 har ingen koblingsrader
for det. CPRMV beskriver regelsett som resultatet av offentlige tjenester, med en kjede for hva som bygger på hva og lag fra
lovtekst til kjørbare regler. Det har **ingen** av begrepene i §4.1–4.7: ingen kompetanse (K), plikt (P), oppgave (F),
klasse, rolle, område, kunnskapsstatus, godkjenning eller hjemmel per kant. Demoen av barnehageloven bruker CPRMV, sammen
med CPSV-AP-NO, bare som illustrasjon av tjenesteleddet (rettskilde → organisasjon → tjeneste). Registerbegrepene i CPRMV
(anerkjent organisasjon, anerkjent tjeneste) er offisiell anerkjennelse i et register og skal ikke kobles til aktørene
eller til F `sorge_for`. Vurderingen, forslaget til koblinger og utløserne for å ta det opp igjen:
docs/profil/11-cprmv-vurdering.md.

## 5. Automatisk konvertering

### 5.1 Kontrakten er fasit-formatet

Konverteringen — deterministisk eller KI — produserer **nøyaktig samme JSON-format som fasiten**
(`data/fasit/strukturmodell/FORMAT.md`). Det gir tre ting gratis: (1) konverteringen kan måles mot
fasiten uten database, (2) mønster- og KI-laget kan sammenlignes på like vilkår, (3) lagring er et
eget, senere steg som ikke bestemmer hvordan uttrekket virker.

### 5.2 To lag

1. **Deterministisk mønsterlag** — bare mønstre med målt høy presisjon (§1): «kan gi forskrift(er)
   om», «treffer vedtak / avgjøres av», «er klageinstans for / påklages til», «administrativt
   underordnet», «består av N medlemmer», «oppnevnes av», «kan ikke instruere», og strukturerte
   lister av kommuner i inndelingsforskrifter. Navn løses kun ved eksakt treff mot navneform/område
   (`VirksomhetOppslagTjeneste`, ingen fuzzy) — ellers `referent = null`.

   **Bygget i #307 (2026-10-07):** `src/RegelIde.Data/Strukturkonvertering/` —
   `IStrukturkonverterer` (noder inn → fasit-formatet ut) og `MonsterStrukturkonverterer` med 30
   navngitte mønstre (`monster:<id>`, stabil id = senere `OppdagelsesKilde`). I tillegg til listen
   over: `vedtak-forvaltningsverb` (gi pålegg/dispensasjon, ilegge, trekke tilbake, fastsette
   vilkår), `vedtak-godkjennes-av`, `tilsyn-forer-tilsyn` (bare tilsyn med at *regelverk* følges,
   jf. §1), `har-sete-i`, og fra inndelingslistene også `O del_av` (kommune → fylke) og `A
   har_sete_i` (tingrett → rettssted). Aktører identifiseres i dette laget **bare ved tekstform** —
   oppslaget mot katalog/område i avsnittet over hører til #313/#314. Endepunkter setningen ikke
   avgjør (førsteinstansen i «… påklages til klagenemnda», «til disse») blir `null`; aktørfelt som
   krever skjønn (entitetstype, navngitt, referent, oppløsning) står `null`. Utsagnene har feltet
   `oppdagelseskilde` (tillegg til FORMAT.md, utelatt i fasiten). Prøvde og forkastede former står
   med begrunnelse nederst i målerapporten.
2. **KI-lag** — samme systeminstruks-mønster som `VirksomhetOgGruppeKiOppdagelseTjeneste` (#285),
   med fasit-formatet som svarskjema. Svar valideres hardt: sitat må være eksakt delstreng av noden,
   eId må finnes, ukjente typekoder avvises. Ugyldige rader kastes og telles — aldri «repareres».

   **Bygget i #308 (2026-10-07):** `KiStrukturkonverterer` (samme `IStrukturkonverterer`) via
   `IKiAgentKlient`. Kategoriene/typene i instruksen og valideringen er samme liste
   (`Strukturkontrakt`, holdt lik FORMAT.md av en test). Kildene deles i kall à maks 6000 tegn
   nodetekst, aldri midt i en node og aldri på tvers av en ledsagende kilde (som #295); ugyldig JSON
   halverer kallet. Noder refereres med korte tagger (`[n17]`) som slås opp til ekte eId — #285 målte
   at modellen forkorter lange eId-er. Validering: sitat eksakt (ordinal) delstreng av noden, tagg i
   kallets egne inndata, kategori/type i lista for kategorien eller `annet:<x>`, fra/til må peke på en
   aktør i samme svar, aktørens tekstform og varianter må stå i kallets tekst, polaritet må være satt
   (ingen standardverdi). `oppdagelseskilde = "ki:<modell>"`. Live-målingen er gated
   (`LiveIntegration` + `REGELIDE_KI_LIVE_MALING=1`), og utdataene lagres i
   `data/fasit/strukturmodell/ki-utdata/`, så rapporten regenereres uten nettverk.

### 5.3 Til databasen bare som forslag

Uttrekket skrives aldri som `validert`. Det går inn som `foreslatt_av_ai` (eller `monster`-proveniens)
i forslagskøen for strukturkanter, og et menneske godkjenner — samme prinsipp som `docs/20` §2.7.

**Bygget i #313 (2026-10-15).** `StrukturforslagTjeneste` (`src/RegelIde.Data/Strukturkonvertering/`) og
`POST /api/rettskilder/{id}/strukturforslag?lag=monster|ki`:

- **Grunnlag:** rettskildens egne gjeldende, ikke opphevede noder. En ledsagende forskrift lastes som egen rettskilde, fordi et utsagn bare
  har en eId. [ENDRET, #419] Merknader og veiledning i forskriftsteksten er ikke med, og et utsagn med slik eId lastes ikke (årsak
  `hjemmel_er_merknad`). Rapporten teller dem (`merknadsnoderUtelatt`). Se §5.14.
- **Skrivevei:** hvert utsagn går gjennom `StrukturkantTjeneste.OpprettAsync` med `status = maskinelt_foreslatt` og
  `oppdagelses_kilde = monster:<id> | ki:<modell>`. Feltene følger med: objekt, polaritet, avgrensning, normform, undertype, modalitet,
  grunnlag, delegeringsadgang/-slutning og kunnskapsstatus (mønsterlaget: `normalisering`, begrunnelse «Regel: monster:<id>»; KI: ingen).
  `hjemmel_node_id` settes av skriveveien. Sitatet står i `kommentar` («…»). `betinget`, `sikkerhet` og `kilde_utenfor_korpus` har ingen
  kolonne og følger ikke med.
- **Typene:** kompetanse og plikt via `KompetansetypeFraFasit`/`PlikttypeFraFasit`; relasjon `del_av` → G; konstituerende `oppretter`/
  `avvikler` → R, `skal_finnes` → T `skal_ha`; organsammensetning → G. Uten databasetype (ikke lastet, årsak `type_uten_typekode`):
  `annet:*`, kompetanse `ukjent` og medlemskap `inngar_i`. [ENDRET, #378 C9] Områdesammensetning `del_av` snus til O `bestar_av` med fra og til
  byttet (`Strukturkontrakt.NormaliserOmradesammensetning`), og mønsteret `inndeling-kommune-i-fylke` gir nå selv «X fylke bestar_av kommunen».
  KI-forslag om medlemskap sendes ikke (§5.5).
- **Aktører:** bare eksakt treff (uten skille på store/små bokstaver) på tekstformen eller en variant: registernavn eller navneform
  (`VirksomhetOppslagTjeneste`), eller termen til et gjeldende klasse-, rolle-, område- eller gruppebegrep. [ENDRET, #378] Et lovspesifikt
  begrep treffer bare i sin egen lov og i forskrifter med hjemmel i den, og en generisk navneform løses via bindingen (§5.7). Ingen treff → navnekandidat
  (kategori `gruppe`, oppdagelseskilde `strukturforslag`) og årsak `aktor_ikke_i_katalogen`; flere treff → `aktor_flertydig`. Et utsagn
  uten fra → `fra_ikke_i_teksten`. Det skriveveien avviser, telles som `avvist_av_valideringen` med meldingen.
- **Idempotens:** nøkkelen er hjemmel + eId + kategori + typekode + fra + til + undertype + normform, pluss polaritet og modalitet. Finnes
  nøkkelen (forslag, godkjent eller avvist), lages ingen rad; utfallet blir `fantes_som_forslag`, `fantes_godkjent` eller
  `tidligere_avvist`. Et avvist utsagn foreslås ikke på nytt (#374). `OpprettAsync` returnerer også selv den avviste raden for et identisk
  maskinelt forslag; et menneske som registrerer det samme, får en ny rad.
  - **[ENDRET, #420, Johanns valg 2026-10-29] Setningen hører til nøkkelen, og paringen er en-til-en.** Nøkkelen over manglet hva utsagnet
    gjaldt. To utsagn med samme aktør og type i samme ledd ble derfor ett: pålegget og stengingen i bhl. § 53 andre ledd, og tilsvarende i
    § 55 andre ledd og to steder i finansieringsforskriften. I pilotlastingen 2026-10-29 ble 4 utsagn i mønsterlaget og om lag 10 i KI-laget tapt.
    Nå er nøkkelen den samme pluss **setningsnummeret** til sitatet: den setningen sitatet starter i, med mønsterlagets setningsdeling
    (`MonsterStrukturkonverterer.Setningsnummer`). Hvert utsagn bruker opp høyst én eksisterende rad med samme nøkkel, og hver rad brukes
    høyst én gang per kjøring. Rekkefølgen er:
    1. eksakt samme sitat og objekt (mønsterlaget er deterministisk, så en ny kjøring parer alt her);
    2. samme setning (KI omformulerer objekt og sitatspenn, men holder seg i setningen);
    3. en rad eller et utsagn der setningen er ukjent.

    Et utsagn uten ledig rad blir et nytt forslag. Ulike setninger er altså ulike utsagn, og flere utsagn i samme setning enn det finnes rader
    gir nye forslag (§ 23 a andre ledd). `dublett_i_kjoringen` betyr nå identisk innhold: skriveveiens identitet, med objektet, traff en rad
    som alt er laget eller brukt i samme kjøring.
  - **Sitatet** leses fra `kommentar` («sitat» eller «sitat» — kommentar) og har ingen egen kolonne (Q2 = a, ingen migrering). Setningen regnes i
    den gjeldende nodeteksten. Rader uten sitat på den formen (fasit, manuell, de fleste livsløps- og inndelingsrader), og rader der sitatet
    ikke lenger står i noden, har ukjent setning og blokkerer som før.
  - **Avviste alternativer:**
    - *Objekt i nøkkelen:* KI omformulerer objektet. 0 av 6 par fra KI og mønsterlaget i samme setning i piloten hadde likt objekt, så nesten
      alle KI-forslag ville kommet på nytt ved neste kjøring. I korpuset skiller objektet dessuten bare 547 av 566 falske dubletter i
      mønsterlaget, mot 565 for setningen.
    - *Tegnspenn eller sitat-hash:* KI-sitatet er hele setningen i bare 44 av 129 KI-rader i piloten.
    - *Setningsnummer alene:* mister § 23 a, der to utsagn står i samme setning.
  - **Kjent restrisiko:** siterer KI en annen setning for samme utsagn, blir det et nytt forslag. Det gjelder også et utsagn som er avvist i
    den første setningen. Følgen er en synlig dublett i køen, ikke et stille tap.
  - **Eksisterende data** (målt i den delte basen 2026-10-29, bare SELECT): 251 av 252 rader skrevet av lasteren har et sitat som står i noden.
    Ingen av dem kolliderer under den nye nøkkelen. En ny mønsterkjøring av piloten gjenskaper alle 81 mønsterrader eksakt (sitat og objekt).
    De tapte utsagnene lastes ved neste pilotlasting (#375); de fra KI-laget bare hvis KI gir dem igjen. Testene står i
    `StrukturforslagTjenesteTests` (#420-delen).
- **Kaldsjekk, domstolloven (mønsterlaget, lokal base 2026-10-15):** 954 noder, 77 utsagn. K 71: 42 nye forslag, 1 dublett i kjøringen,
  28 ikke lastet. P 1, A 1 og G 4: ikke lastet. Ikke lastet med årsak: 32 `aktor_ikke_i_katalogen` (23 aktører, alle lagt i
  navnekandidatkøen: blant annet «Høyesterett» (katalogen har «Norges Høyesterett»), «Innstillingsrådet», «domstollederen»,
  «Tilsynsutvalget», «styret»), 2 `fra_ikke_i_teksten`. To godkjent og to avvist (én med begrunnelse) via API-et, aktørsiden viste de
  godkjente og skjulte de avviste (2 med `visAvviste=true`). Ny kjøring: 0 nye, 38 fantes som forslag, 2 fantes godkjent, 2 tidligere
  avvist, ingen nye rader. Testgodkjenningene og -avvisningene er tilbakestilt; de 42 forslagene og 23 navnekandidatene står igjen lokalt
  som ordinære forslag. KI-laget er ikke kjørt i kaldsjekken.
- **Pilot, barnehageloven med 19 forskrifter (#375, lokal base 2026-10-28, begge lag):** 472 utsagn, 71 nye forslag (38 mønster, 33 KI). Ikke lastet: 240 aktør ikke i katalogen, 103 avvist fordi K ikke tar klasse som fra (#418), 17 uten fra-aktør, 10 uten databasetype. Detaljer og sammenligning med BU: docs/profil/07.
- **Ny lasting etter #418 (lokal base 2026-10-29, begge lag):** 468 utsagn, 139 nye forslag (43 mønster, 96 KI), hvorav 106 K med klasse som fra. Ingen avvist for klasse som fra. 13 tapt som falske dubletter fordi idempotensnøkkelen mangler objekt (#420, rettet: setningen er nå med i nøkkelen, se Idempotens over). KI-laget er kjørt på nytt og er ikke deterministisk. Detaljer: docs/profil/07 §8.

### 5.4 Måling

`src/RegelIde.Data.Tests/Strukturfasit/` kjører konverteringen over de lagrede nodetekstene for de
fem kildene og regner presisjon/gjenfinning per kategori mot fasiten. Treff = samme eId + kategori +
type (+ samme fra/til-tekstform når de finnes). Mønsterlaget kjøres i vanlig testkjøring (ingen
nettverk); KI-laget er gated på samme måte som andre live-tester. Terskler låses først etter
menneskelig gjennomgang av fasiten.

**Målt 2026-10-07 (#307, mønsterlaget)** — full rapport med per-mønster-tall, de 20 vanligste
falske positive/negative og forkastede mønstre: `data/fasit/strukturmodell/maling-monster.md`
(regenereres av testen). «Samme tekstform» er tolket som at aktørenes former (tekstform ∪
varianter) har minst én felles skrivemåte, uten skille på store/små bokstaver; én-til-én-treff.

| Kanttype | Fasit | Predikert | Presisjon | Gjenfinning | Presisjon uten endepunktkrav |
|---|---:|---:|---:|---:|---:|
| R relasjon | 223 | 36 | 77,8 % | 12,6 % | 94,4 % |
| K kompetanse | 427 | 288 | 88,5 % | 59,7 % | 88,5 % |
| — herav forskriftskompetanse | 205 | 198 | **91,9 %** | 88,8 % | 91,9 % |
| — herav vedtakskompetanse | 158 | 85 | 80,0 % | 43,0 % | 80,0 % |
| M medlemskap | 48 | 0 | – | 0 % | – |
| O områdesammensetning | 578 | 509 | 97,4 % | 85,8 % | 99,6 % |
| A ansvarsområde | 120 | 62 | 100 % | 51,7 % | 100 % |
| G organtilhørighet | 43 | 6 | 66,7 % | 9,3 % | 100 % |
| I / T | 0 / 21 | 0 | – | 0 % | – |
| `annet:*` + senere lag | 405 | 0 | – | 0 % | – |
| **Alle** | **1865** | **901** | **93,8 %** | **45,3 %** | 95,9 % |

| Kilde | Presisjon | Gjenfinning |
|---|---:|---:|
| Domstolloven | 95,7 % | 62,3 % |
| Energiloven | 94,7 % | 42,5 % |
| Helse- og omsorgstjenesteloven | 91,8 % | 23,4 % |
| Sameloven | 87,7 % | 40,0 % |
| Spesialisthelsetjenesteloven + helseforetaksloven | 89,6 % | 19,9 % |

Lesning: mønsterlaget er presist der lovteksten har fast form — inndelingslistene (O/A) og
forskriftskompetanse — og finner lite av R/M/T, der formuleringene varierer og endepunktet ofte står
i en annen setning. Forskjellen mellom presisjon med og uten endepunktkrav (R 78 → 94 %, G 67 →
100 %) er aktører mønsteret ikke kan avgjøre fra setningen alene — nettopp det KI-laget (#308) og
oppløsningen (#313/#314) skal måles på. Gjenfinningen er lavest i de to helselovene, som uttrykker
struktur gjennom plikter og saksforhold heller enn faste kompetanseformler.

Terskler i testen: K forskriftskompetanse presisjon ≥ 0,9 (#307); øvrige kanttyper målt verdi − 5
prosentpoeng som regresjonsvern. **Foreløpige** — låses etter fasitgjennomgangen i #309, fordi en
del av de falske positive er sannsynlige fasitutelatelser (f.eks. kommune → fylke i samelovens
§ 2-4 punkt 6, «Kongen kan gi forskrift om at …» klassifisert som annen kompetansetype).

**Målt 2026-10-07 (#308, KI-laget)** — én live-kjøring med `deepseek-ai/DeepSeek-V4-Flash` via
HostYourAI, instruksen ikke iterert mot fasiten. Full rapport (per type, kastede rader med
eksempler, falske positive/negative): `data/fasit/strukturmodell/maling-ki.md`. Samme treffregel
som mønsterlaget. Union = alle mønsterutsagn + KI-utsagn som ikke dupliserer et mønsterutsagn.

| Kanttype | Fasit | Mønster P / G | KI P / G | Union P / G | Bare mønster | Bare KI |
|---|---:|---:|---:|---:|---:|---:|
| R relasjon | 223 | 77,8 / 12,6 % | 24,4 / 14,3 % | 34,5 / 25,6 % | 25 | 29 |
| K kompetanse | 427 | 88,5 / 59,7 % | 45,1 / 71,2 % | 46,3 / 78,0 % | 32 | 81 |
| — herav forskriftskompetanse | 205 | 91,9 / 88,8 % | 89,8 / 85,9 % | 89,3 / 93,2 % | 16 | 10 |
| — herav vedtakskompetanse | 158 | 80,0 / 43,0 % | 28,8 / 65,8 % | 30,4 / 75,3 % | 16 | 52 |
| — herav tilsynskompetanse | 16 | 100 / 31,3 % | 68,8 / 68,8 % | 71,4 / 62,5 % | 0 | 6 |
| M medlemskap | 48 | – / 0 % | 4,5 / 2,1 % | 4,5 / 2,1 % | 0 | 1 |
| O områdesammensetning | 578 | 97,4 / 85,8 % | 0 / 0 % | 95,4 / 85,8 % | 496 | 0 |
| A ansvarsområde | 120 | 100 / 51,7 % | 0 / 0 % | 54,9 / 51,7 % | 62 | 0 |
| G organtilhørighet | 43 | 66,7 / 9,3 % | 12,2 / 11,6 % | 12,8 / 14,0 % | 1 | 2 |
| T skal finnes | 21 | – / 0 % | 14,3 / 9,5 % | 14,3 / 9,5 % | 0 | 2 |
| `annet:*` | 366 | – / 0 % | 1,7 / 0,3 % | 1,7 / 0,3 % | 0 | 1 |
| senere lag | 39 | – / 0 % | 35,9 / 35,9 % | 35,9 / 35,9 % | 0 | 14 |
| **Alle** | **1865** | **93,8 / 45,3 %** | **34,4 / 19,2 %** | **57,2 / 52,1 %** | 616 | 130 |

| Kilde | Mønster P / G | KI P / G | Union P / G |
|---|---:|---:|---:|
| Domstolloven | 95,7 / 62,3 % | 16,3 / 6,7 % | 63,5 / 64,5 % |
| Energiloven | 94,7 / 42,5 % | 57,5 / 48,0 % | 60,8 / 57,5 % |
| Helse- og omsorgstjenesteloven | 91,8 / 23,4 % | 48,9 / 33,9 % | 48,1 / 33,3 % |
| Sameloven | 87,7 / 40,0 % | 27,1 / 6,7 % | 66,8 / 43,9 % |
| Spesialisthelsetjenesteloven + helseforetaksloven | 89,6 / 19,9 % | 34,2 / 32,1 % | 34,0 / 33,1 % |

Kostnad og drift: 79 kall, 259 316 tokens inn og 236 712 ut. Det gir ≈ 0,16 EUR for alle fem kildene
etter HostYourAIs listepris lest 2026-10-07 (0,29 €/M inn, 0,35 €/M ut, øvre grense fordi
hurtigbufrede tokens ikke rapporteres). Summert kalltid var 19 min, med 4 kall samtidig. 0 kall
returnerte ugyldig JSON. Ett kall feilet med 504 hos leverandøren, og da gikk 28 noder i en
domstolloven-forskrift (2021/01/22/163) tapt.

Valideringen kastet 272 av 1315 rader (21 %):

- falskt sitat: 91 (77 parafrase eller oppdiktet, 14 med feil tagg)
- ugyldig felt: 71 (f.eks. `sikkerhet: "høy"`)
- ugyldig aktør: 52. Aktørene som ble avvist, fordeler seg slik: ukjent oppløsning 17, tekstformen står
  ikke i teksten 14, ugyldig felt 9, varianten står ikke i teksten 2.
- ukjent type: 21
- ukjent eId: 17
- ukjent kategori: 14
- ukjent aktørreferanse: 4 (blant annet `"fra": "null"` som streng)
- duplikat: 2

Lesning:

- **KI er ikke uttømmende på lister.** Inndelingslistene i domstolloven og sameloven, O og A, blir
  oppsummert og ikke listet. Det gir 0 treff, og derfor er KI-gjenfinningen 6,7 % i begge kildene.
- **KI når der mønstrene ikke gjør det.** I de to helselovene og energiloven gir KI 21–40 treff hver
  som mønsterlaget ikke fant.
- **Rapporttallene i `annet:*` sier lite.** Treffregelen krever samme fritt valgte typenavn, og det
  blir nesten aldri likt.

**[ENDRET, issue #312, 2026-10-08] Fasitrettelse for domstollovens inndelingsdel** (Johanns funn fra fasitkontrollen,
`data/fasit/strukturmodell/rettelse-312-domstolinndeling.py`): rettskrets-aktørene er fjernet, de 357 kommunelisteradene
er «tingrett `har_ansvarsomrade` kommune», «lagsogn består av rettskrets» er «tingrett `annet:sogner_til` lagsogn»,
56 rader som bare beskrev rettskretsen er fjernet, 45 rettssteder er slått sammen med kommunen og 16 er tettsted +
`del_av`. Mønstrene fulgte: `inndeling-rettskrets` gir nå A, `inndeling-sogner` gir `annet:sogner_til`,
`inndeling-har-rettskretsen` er fjernet. Tallene i tabellene over er fra FØR rettelsen.

| Måling (mønsterlaget) | Før | Etter |
|---|---:|---:|
| Fasitutsagn (alle fem) | 1 865 | 1 797 |
| Alle: presisjon / gjenfinning | 93,8 / 45,3 % | 93,8 / 46,9 % |
| O: fasit, P / G | 578, 97,4 / 85,8 % | 177, 89,3 / 61,6 % |
| A: fasit, P / G | 120, 100 / 51,7 % | 449, 100 / 93,3 % |
| Domstolloven: fasit, P / G | 832, 95,7 / 62,3 % | 764, 95,7 / 67,5 % |
| KI alle P / G (samme utdata) | 34,4 / 19,2 % | 34,4 / 20,0 % |

Tersklene i `MonsterStrukturkonvertererMalingTests` er satt til de nye O/A-verdiene. O-gjenfinningen faller fordi de
357 lett-funne radene flyttet til A; det som står igjen i O er vanskeligere.

**[ENDRET, issue #341, 2026-10-08] Fasiten og konverteringen på kompetansemodellen.** Fasiten er konvertert deterministisk
(`konvertering-341-kompetanse.py`, idempotent, samme skript på `ki-utdata/`): 1 797 → 1 797 utsagn, relasjon 384 → 276,
kompetanse 522 → 630. 205 forskriftskompetanser → normgivningskompetanse/forskrift; 108 myndighetsrelasjoner → kompetanse
med motpart (oppnevning 23, instruksjon 21, klage 17, delegeringskompetanse 16, tilsyn 10, avsetting 5, overprøving 7,
omgjøring 3, forelegging 2, sanksjon 2, samtykke 1, revisjon 1); 20 `delegerer_til` i delegeringsvedtak →
`har_delegert_til`; `delegerbar` satt på 104 kompetanser etter #335-regelen på sitatet (89 true, 15 false). Ikke konvertert
(avventer Johann): velger 17, radgir 10, bistar 15, samarbeider_med 24, administrativt_underordnet 5, del_av 9,
annet:ankeinstans_for 3, annet:forelegges_for 2, annet:intern_forelegging 2, oppretter 14, avvikler 2.

**[ENDRET, issue #352, 2026-10-08] Restene konvertert** (`konvertering-352-oppnevning.py`, deterministisk, idempotent, samme
skript på `ki-utdata/`): fasit 1 797 → 1 797 utsagn, relasjon 276 → 256, kompetanse 630 → 650. velger 17 → oppnevning/valg,
utpekingskompetanse 21 → oppnevning/utpeking, ansettelseskompetanse 5 → oppnevning/ansettelse, annet:ankeinstans_for 3 →
overprøving/anke, 5 vedtak → godkjenning (leksikonregelens to uttrykk), 21 eksisterende oppnevningsutsagn fikk undertypen
fra sitatet (17 oppnevning, 2 ansettelse, 2 utpeking), domstolloven u17 har_medlemmer → settes_med. administrativt_underordnet,
radgir, oppretter og avvikler står (beslutning 4). Fortsatt ikke avgjort: bistar 15, samarbeider_med 24, del_av 9,
annet:forelegges_for 2, annet:intern_forelegging 2, annet:ankekompetanse 2 (en parts rett til å anke), annet:overordnet_domstol 2.
KI-utdata 1 043 → 1 043. Rapportene: mønster 93,8/47,1 % → 93,9/47,2 %; KI 36,1/21,0 % → 36,6/21,3 %; union 58,0/54,8 % →
58,3/55,1 %.

**Leksikonet** (`src/RegelIde.Data/Strukturkonvertering/kompetanseleksikon.json`, versjonert, innebygd) er Johanns
beslutning 3: det tilordner hvert lovuttrykk mønsterlaget kjenner til kategori, type, normform og familie; `Monsterkatalog`
henter betydningen derfra ved mønster-id (regex-en står i koden). Datafil framfor tabell fordi mønsterlaget måles uten
database og en regel bare gir mening sammen med regex-en sin. Nye regler: «beslutningsmyndighet» → beslutning, «samordne» →
samordning. KI-instruksen lister leksikonet og skal bare foreslå for uttrykk det ikke kjenner; et kompetanseuttrykk ingen
av dem kan typebestemme, blir `ukjent`. At et godkjent KI-forslag blir en ny leksikonregel, er ikke bygget (oppfølgingssak).

| Måling (samme treffregel) | Før #341 | Etter #341 |
|---|---:|---:|
| Mønster alle: P / G | 93,8 / 46,9 % | 93,8 / 47,1 % |
| Mønster R (fasit 223 → 139): P / G | 77,8 / 12,6 % | 75,0 / 2,2 % |
| Mønster K (fasit 427 → 557): P / G | 88,5 / 59,7 % | 87,7 / 51,0 % |
| Mønster forskrift → normgivning: P / G | 91,9 / 88,8 % | 92,9 / 87,6 % |
| Mønster klage (R klageinstans_for → K klagekompetanse): P / G | 55,6 / 29,4 % | 77,8 / 31,8 % |
| KI alle (samme utdata, konvertert): P / G | 34,4 / 20,0 % | 36,1 / 21,0 % |
| Union alle: P / G | 57,1 / 54,0 % | 58,0 / 54,8 % |
| designtest.py revidert ja | 91 % (1 640) | 91 % (1 642) |

R-gjenfinningen faller fordi R nå bare er struktur (mønsterlaget kjenner bare delegeringsvedtakets form); K-nevneren vokste
med de flyttede radene. De to nye mønstrene treffer 3 utsagn fasiten ikke har (Sametinget har beslutningsmyndighet;
kommunen/RHF skal samordne) — sannsynlige fasitutelatelser, ikke målt som riktige. KI-tallene er de lagrede utdataene fra
#308 konvertert med samme skript, ikke en ny kjøring med den nye instruksen.

**[Ny, 2026-12-24] Kantfila for sameloven kapittel 3** (docs/37 §17) er målt på nytt etter rettingene, slik kantene står i den delte basen:
59 av 60, presisjon 0,98 (Wilson 95 %: 0,91–1,00), med to uavhengige juristagenter i fem dimensjoner (aktør, rolle, område, kompetanse,
hjemmel), riktig bare når begge sier riktig (docs/37 §17.5, `data/fasit/strukturmodell/sameloven-kap3/maling-2/`). Runde 1 målte forslaget
før rettingene (0,61). Målingen er over terskelen, men statusen på kantene endres ikke: de står som `maskinelt_foreslatt` i KI-sporet, og
tilliten er den målte presisjonen i registeret (§4.6). Alle 22 medlemskapene fra enkeltkommunene og fylkeskommunene i forskrift 2005-06-17-657
§ 1 er riktige.

### 5.5 Anbefalt fordeling mellom mønster og KI (#308)

Fordelingen bygger på tallene over: én kjøring, en fasit som ikke er verifisert (#309) og én modell.
Den gjelder hvilket lag som skal levere forslag til forslagskøen (#313), og med hvilken tillit. Det
betyr ikke at noe skal lagres som validert (§5.3).

| Kanttype | Lag | Tillit i forslagskøen (#313) | Begrunnelse |
|---|---|---|---|
| O områdesammensetning | **Mønster alene** | normal | Mønster 97,4 / 85,8 %. KI 0 treff (oppsummerer lister) og bidrar ikke med noe. |
| A `har_sete_i` | **Mønster alene** | normal | Mønster 100 / 95,4 %. KI predikerte ingen. |
| A `har_ansvarsomrade` / `har_jurisdiksjon` | **Ingen av dem nå** → områderegisteret (#312/#314) | — | 55 i fasiten. Mønster 0 og KI 0 av 51 riktige. Fasitens konvensjon («tingrett har ansvarsområde = egen rettskrets») står ikke i teksten. |
| K forskriftskompetanse | **Mønster først, KI som supplement** | mønster normal. KI-rader uten mønstertreff i samme node: normal, merket `ki:` | Lagene er like gode (91,9 / 88,8 % mot 89,8 / 85,9 %). Unionen hever gjenfinningen til 93,2 % med 89,3 % presisjon. |
| K vedtakskompetanse | **Mønster + KI** | KI: **lav tillit, egen merking** | KI gir 52 treff mønsteret ikke har (G 43 → 75 % i union), men bare 28,8 % presisjon. Rundt 7 av 10 KI-forslag er feil. |
| K tilsynskompetanse | **Mønster + KI** | KI: middels | KI 68,8 / 68,8 % mot mønster 100 / 31,3 %. Grunnlaget er lite (16 i fasiten). |
| K utpeking/oppnevning/instruksjon/klage/delegering | **KI alene** (ingen mønstre) | **lav tillit, egen merking** | Presisjon 3,7–26 %, gjenfinning 23–40 %. KI-forslagene er hovedsakelig støy, men de er det eneste laget som finner noe. |
| R relasjon, typer med mønster (`delegerer_til`, `instruksjon`, `klageinstans_for`, `oppnevner`) | **Mønster** | normal (`klageinstans_for`/`oppnevner`: lav, jf. #307) | Mønster 55–100 % presisjon. KI 0–33 % og tilfører 0–2 treff per type. |
| R relasjon, typer uten mønster (`rapporterer_til`, `velger`, `ledes_av`, `eies_av`, `etterfolger`, `radgir`, `oppretter`, …) | **KI alene** | **lav tillit, egen merking** | R samlet: KI 24,4 / 14,3 %. `rapporterer_til` 31 %, `oppretter` 57 %, `etterfolger` 60 %, men på få utsagn. KI gir 29 R-treff mønsteret ikke har. |
| M medlemskap | **Ingen automatikk nå** | KI-forslag sendes **ikke** | KI 4,5 / 2,1 % er støy. Medlemskap i fasiten er mest klasser og områdeutvidelser, og det hører til #310/#314. |
| G organtilhørighet, T skal finnes | **KI** | **lav tillit, egen merking** | KI 12–14 % presisjon, 2 treff hver som mønsteret ikke har. Mønster `har_medlemmer` 66,7 % (#307). |
| `annet:*` | Ikke målbart med dagens treffregel | **lav tillit**, som hull-signal | Fritt typenavn treffer nesten aldri eksakt (1,7 %). Verdien ligger i at de avslører hull i modellen (FORMAT.md), ikke i treff. |

**Konklusjon:** Mønsterlaget bærer O, A `har_sete_i` og K forskriftskompetanse. KI bidrar mest i
de kildene og typene der formuleringene varierer: de to helselovene, energiloven, K vedtak og R-typer
uten mønster. Presisjonen er for lav til normal tillit, med ett unntak (forskriftskompetanse).

Alle KI-forslag utenfor forskriftskompetanse bør derfor merkes **lav tillit** i #313 og vises
adskilt fra mønsterforslag. Valideringens kassasjoner bør ikke «repareres» for å øke tallene (21 %
kastet).

Før tersklene settes, trengs to ting:

- en ny KI-måling etter fasitgjennomgangen (#309)
- en beslutning om KI-svar skal låses med strukturert utdata eller JSON-skjema hos leverandøren.
  Begge deler kan redusere `ugyldig_felt`/`ugyldig_aktor`.

### 5.7 Aktørsveip og generiske navneformer (#378, bygget 2026-10-16)

Johanns spørsmål 2026-10-15: navneformene skal kartlegges FØR forslagene, ikke samtidig (på domstolloven falt 34 av 77 utsagn bort fordi
aktøren ikke var kjent), og generiske omtaler («styret», «retten», «departementet») skal bli navneformer for hele korpuset med betydningen
bundet per rettskilde.

**Steg 1 — aktørsveip** (`POST /api/rettskilder/{id}/aktorsveip?lag=monster|ki[&navnekandidater=true]`, knappen «1. Aktørsveip» i
forslagskøen): samme konvertering som lasteren, men bare aktørene klassifiseres. Ingen forslag skrives. Statusene (`Aktorstatus`):

| Status | Når |
|---|---|
| `kjent` | Eksakt treff på én node, eller en generisk navneform med godkjent binding for alle forekomstene |
| `ny_navneform_for_kjent_aktor` | Ikke eksakt treff, men tekstformen står som hele ord inni et kjent registernavn eller en navneform («Høyesterett» i «Norges Høyesterett»). En kandidat, ikke en kobling |
| `ny_aktor` | Verken treff eller kandidat |
| `generisk` | Generisk navneform finnes, men minst én forekomst er ikke dekket av en godkjent binding |
| `flertydig` | Flere eksakte treff, eller to like smale bindinger med ulik referent |

Rekkefølgen er eksakt → generisk med binding → flertydig → kandidat → ny aktør. Med `navnekandidater=true` legges alle som ikke er kjent
eller flertydige i navnekandidatkøen (oppdagelseskilde `strukturforslag`); uten er sveipet en ren tørrkjøring. Gjennomgangen skjer i den
eksisterende veiviseren (docs/09 §38). **Steg 2** er lasteren (§5.3), som bruker samme klassifisering; lasterapporten viser aktørene per
status, så den kan sammenlignes med sveipet før gjennomgangen. Ny årsak: `aktor_generisk_uten_binding`.
[ENDRET, #440] Bare aktører som aktørkøens ruting ikke kjenner, blir navnekandidater (§5.16); hver rad har `aktorkoRute`. [ENDRET, #440,
Johanns avgjørelse 2026-10-31] Unntak: et generisk ord uten binding (status `generisk`, rute `generisk`) blir fortsatt navnekandidat, så
«Behandle» åpner én-skjermen for generisk omtale (docs/09 §42, §50). Andre kjente ord holdes utenfor.

**Generisk navneform:** `navneformgrunn = 'generisk'`, kategori `virksomhet`, ingen `virksomhet_referanse_id`
(CHECK `ck_begreper_generisk_uten_referanse`), termen med små bokstaver, én per term for hele korpuset (`ux_begreper_generisk_term`). En
term som alt er navneform for én virksomhet, kan ikke gjøres generisk (oppslaget ville blitt flertydig).

**Binding** (`navneform_bindinger`, `NavneformBindingEntitet`): (navneform, rettskilde, valgfritt paragrafspenn) → referent (virksomhet,
eller begrep av typen klasse eller rolle). Et modellutsagn med samme egenskaper som strukturkantene etter #367: hjemmel i korpus ELLER kilde
utenfor korpus (type og dokumentasjon), kunnskapsstatus (docs/profil/03 §5: `tekstfunn` når loven definerer ordet, ellers `fortolkning` med
tolkningsargumenter, eller `eksternt_dokumentert`; `avledet` og `foreldet` avvises), godkjenning, avvisning med hvem/hvorfor (slettes ikke).
[Ny, #390] En kortform for en aktør kan også bindes, og da også til et område (§5.13). Bare godkjente bindinger oppløser ([ENDRET, #394, Johanns beslutning 2 2026-10-23] godkjente OG faglig vurderte; se §5.10); det smaleste spennet som dekker noden vinner (et spenn dekker nodene fra–til i dokumentrekkefølge og alt
under dem; tomt = hele rettskilden). [ENDRET før merge, Johanns beslutning 2026-10-16 etter juristrunden B1] Bindingen har egen gyldighet
(`gyldig_fra`/`gyldig_til`): «departementet» følger ressortfordelingen ved kgl.res., som kan endres uten at loven endres (docs/profil/03 §8).
Oppslaget bruker bare bindinger som gjelder på datoen (standard i dag). Samme virkeområde kan ha bindinger etter hverandre i tid;
overlappende gyldighet avvises i tjenesten (ingen unik indeks). Brukes av
lasteren, taggvisningen (`GET /api/rettskilder/{id}/generiske-tagger`) og virksomhetens «brukt i». Oversikt (AC7):
`GET /api/navneformer/generiske[?term=]` — hvor termen er tagget eller bundet, og hva den betyr i hver rettskilde. Hva en generisk omtale
betyr i den enkelte SAKEN (hvilken kommune), er #314 og ikke bindingen.

**Målt på barnehageloven og forskriftene (lokal base 2026-10-16, mønsterlaget, tørrkjøring — ingen forslag lastet):** se PR #383 og #378.

**[Ny, issue #384, Johanns beslutning 2026-10-16] Bindingen følger verket, ikke versjonen.** En ny konsolidert versjon er en ny
rettskilde-rad med ny id (§2.1), og før #384 falt bindingen da bort. Nå gjelder bindingen VERKET. Verket er (`virksomhet_id`, `eli`) på
rettskilden: det samme paret importen bruker for å finne forrige versjon, og som de unike indeksene `ux_rettskilder_eli_gjeldende_*`
håndhever. `rettskilde_id` på bindingen er versjonen den ble registrert og vurdert mot, så versjonen er registrert.
- **Ingen ny kolonne og ingen migrasjon for dette.** ELI-en er målt lik over alle 1 113 versjonsoverganger i lokal `regelide`
  (2026-10-16).
- **Uten ELI er verket rettskilden selv.** Det gjelder 28 lokale virksomhetsdokumenter, og ingen av dem er versjonert.
- **Alt som leser bindinger, ser hele verket:** oppslaget, konflikten «samme virkeområde», listen per rettskilde, oversikten (AC7) og
  virksomhetens «brukt i».
- **En binding for hele rettskilden** følger verket uten videre.
- **En binding med paragrafspenn** følger bare når spennet dekker nøyaktig de samme eId-ene i begge versjonene. Ellers brukes den ikke i den
  nye versjonen, og det gjettes ikke hvilke noder den nå skulle dekke (teksten kan være omnummerert, CLAUDE.md §8).
- **[ENDRET, Johanns beslutning på PR #388] En binding som ikke kan flyttes, blokkerer bare seg selv.** De andre gyldige bindingene for
  navneformen brukes som før (smaleste spenn vinner). Dekker ingen av dem noden, er oppslaget `spenn_endret` med den uflyttbare bindingen,
  ikke `ubundet`.
- **Bindinger som ikke kan flyttes, listes** (`GET /api/navneform-bindinger/ikke-flyttbare`). Et menneske registrerer dem på nytt: avvis
  den gamle, og opprett en ny mot den gjeldende versjonen.
- **Lokalt 2026-10-16:** 0 bindinger, altså 0 å flytte og 0 på listen.

**[Ny, issue #384] Den felles klassen «kommune»** er referenten for den generiske navneformen «kommunen». Klassen
(`Klasseregler.KommuneKlasseId`) er hjemlet i kommuneloven § 2-1 første ledd («Norge er inndelt i kommuner og fylkeskommuner …»; [ENDRET, Johanns beslutning på PR #388: leddet, ikke hele paragrafen]) med kunnskapsstatus `tekstfunn`, og migrasjonen
`KlasseKommuneOgUtledetMedlemskap` oppretter den.
- **Medlemskapet utledes og lagres ikke** (`begreper.medlemskapsregel = 'omraderegister_kommune'`, `KlassemedlemskapTjeneste`). Medlemmene
  er kommunene i områderegisteret med sitt rettssubjekt. Regelen er den samme som rubrikken «kommune» i tilhørighetsoppslaget (#312).
- **Hvert medlemskap er `avledet`**, med territoriekanten som premiss. Ingen eller flere kandidater for en kommune gir et hull, ikke et
  medlem.
- **Medlemmene vises i** `GET /api/gruppebegrep/{id}/utledet-medlemskap`.
- **Lokalt 2026-10-16:** 357 av 357 kommuner er medlem, med 0 hull. Alle 357 premisser er godkjent.
- **Pliktoppslaget (§4.5, S6) og ankeinstansoppslaget** bruker det utledede medlemskapet. En P-kant fra «kommune» gjelder kommune X med
  grunnlaget `medlem_av` (avledet), ikke `klasse_uten_registrert_medlemskap`.
- **Den lovspesifikke klassen «kommunene»** i reindriftsloven (§ 2 annet ledd) beholdes. Den henviser til den felles klassen med
  `M medlem_av` «kommune», lagt inn som forslag (`manuelt_foreslatt`, tekstfunn) av `OmraderegisterSeed` steg 6.

**[Ny, issue #470, Johanns ja 2026-11-17] «fylkeskommunen»** er den fjerde generiske navneformen, med standardregelen «Klassen fylkeskommune»
(regelkode `klasse_fylkeskommune`, `GeneriskStandardregelTjeneste`). Mønsteret og rettskildegrunnlaget er det samme som for «kommunen».
Spørsmålet den flytter er S1/S6: hva betyr «fylkeskommunen» i rettskilde X, og hvilke kilder peker ut én bestemt?
- **Referenten er klassen fylkeskommune fra §5.18** (finnes på medlemsregelen `omraderegister_fylkeskommune`). Hjemlene står på regelen med eId
  og ordlyd (`GeneriskStandardregel.Hjemler`, også i `GET /api/navneformer/generiske/standardregler`): kommuneloven § 2-1 første ledd («Norge
  er inndelt i kommuner og fylkeskommuner med en egen folkevalgt ledelse.»), § 3-1 første ledd andre punktum («Hvert fylke unntatt Oslo utgjør
  en fylkeskommune.») og § 3-1 fjerde ledd («Fylkeskommunen skal ha samme navn som fylket.»). Grl. § 49 andre ledd er forankring og står bare i
  grunnlagsteksten. «kommunen» har fått den første hjemmelen på samme måte; regelen er ellers uendret.
- **Hvilken fylkeskommune i en sak** avgjøres av saken: den som har ansvar for fylket saken hører til (territoriekanten etter § 3-1 første
  ledd), eller den som er part. Det er #314, ikke regelen. Regelen gjetter ikke ut fra teksten.
- **Sperrene** er de fra §5.10, med to endringer for dette ordet: (a) «kilden definerer ordet» tillater opptil 60 tegn mellom ordet og
  «menes» (forskrift om regionale kulturfond § 3: «Med fylkeskommune i denne forskriften menes også Longyearbyen lokalstyre»). For «kommunen»
  ville den samme utvidelsen gitt 1 → 4 kilder; den er ikke gjort, fordi det endrer tall Johann har godtatt. (b) **kilden navngir en bestemt
  fylkeskommune**: ett eller to ord med stor forbokstav foran «fylkeskommune(r)» («Troms fylkeskommune», «Troms og Finnmark fylkeskommune»),
  eller «fylkeskommunen i X». Ord som innleder en setning («Den fylkeskommune hvor …», «Enhver fylkeskommune», «Flere fylkeskommuner») står i
  en lukket liste (`GeneriskStandardregelTjeneste.IkkeNavn`). Som for «statsforvalteren» gjelder sperren hele kilden.
- **Oslo** er aldri svaret. Klassen har ikke Oslo som medlem. Der kilden legger fylkeskommunens oppgaver også til Oslo kommune (opplæringslova
  § 28-2 sjette ledd, «fylkeskommunen, i Oslo kommunen»), er ordet fortsatt klassen, og svaret får en merknad som peker på #464. Det gir ikke hull.
- **Merknader ellers:** at klassen er et forslag (den er `manuelt_foreslatt` fra #442), og for en eldre versjon at medlemmene er dagens.
- **Bindinger:** der teksten peker ut én fylkeskommune, brukes den vanlige bindingen (over). Skrivingen foreslår bindingen bare der **én
  paragraf** navngir nøyaktig én fylkeskommune i entall, også bruker «fylkeskommunen», og navnet etter navneregelen («X fylkeskommune») treffer
  nøyaktig én levende aktør med forvaltningsnivå fylkeskommune. Spennet er paragrafen, hjemmelen er leddet, kunnskapsstatusen er
  `fortolkning`, og status er `maskinelt_foreslatt`, så forslaget brukes ikke før noen har vurdert det. Hele kilden bindes ikke automatisk:
  opplæringsforskrifta § 4-10 navngir Finnmark fylkeskommune («Inntaksnemnda i Finnmark fylkeskommune …»), mens ordet i de 170 andre nodene
  er klassen.
- **Skrivingen** (`FylkeskommunenOppsettTjeneste`, `POST /api/navneformer/generiske/fylkeskommunen[?skriv=true]`) følger mønsteret fra
  §5.18: tørrkjøring er standard, idempotent (`finnes`), og et avvist forslag foreslås ikke på nytt (`avvist`). Navneformen skrives med
  grunn `generisk`, uten aktør, som forslag (`manuelt_foreslatt`). Den kontrollerer først at klassen finnes og at de tre leddene står i
  korpuset med ordlyden over. Ellers skrives ingenting. Rapporten lister også kildene som må bindes manuelt (`BindManuelt`). Hovedøkta
  kjører den etter fletting.

**Målt 2026-11-17.** Den delte basen ble bare lest (`data/fasit/strukturmodell/maling-470-fylkeskommunen.sql`, READ ONLY). Kopien
`regelide_fkregel` ble målt gjennom API-et, med samme tall:

| Utfall | Kilder | Noder med ordet | Forekomster |
|---|---|---|---|
| Klassen fylkeskommune (standardregel) | 175 | 920 | 1 077 |
| – av dem med Oslo-merknad | 6 | | |
| Hull: kilden navngir en fylkeskommune | 10 | 267 (170 i opplæringsforskrifta) | 337 |
| Hull: kilden definerer ordet (kulturfond) | 1 | 15 | 16 |
| Hull: Svalbard | 3 | 4 | 4 |
| Sum (gjeldende primærkilder med ordet) | 189 | 1 206 | 1 434 |

I kopien ga tørrkjøringen og første skriving 1 navneform (`opprettet`) og 1 bindingsforslag: forskrift om midler til satsing på bærekraftig
matproduksjon i nord § 9 → Troms fylkeskommune. Andre skriving ga bare `finnes`. Aktørkøen i kopien endret seg slik:
- generisk ord 387 → 421 forekomster (3 → 4 ord; «fylkeskommunen» 34)
- bøyningsform 170 → 137 («fylkeskommunene» er nå en bøyning av det generiske ordet, ikke av klassen; «fylkeskommunens» kom til)
- aktørkøen 294 → 293 forekomster og 203 → 202 ord («fylkeskommunens», 1 forekomst, er ute)

### 5.8 Aktøridentitet: lovens navn er primært, registeret er attributt (#385, bygget 2026-10-16/23)

Johann 2026-10-16: «Strengt tatt så er orgnummer og orgnavnet i Brreg kun attributter.» Aktørens identitet og primærnavn kommer fra
rettskildene. Migrasjonen `Aktoridentitet`:
- **Navneformen er et modellutsagn** (`begreper`): `godkjenning` (vokabularet fra §4.6; NULL = registrert før #385, regnes som gjeldende,
  ingen gjettet status), hjemmel = `lovkilde_id` + `lovreferanse_eid`, kilde utenfor korpus med `kilde_utenfor_korpus_lenker` (én eller
  flere), `begrunnelse`, `tolkningsargumenter`, `oppdagelses_kilde`, `avvisning_begrunnelse`. Avvist = `godkjenning avvist` +
  `entitetsstatus arkivert` (slettes ikke; taggene som pekte på forslaget, slettes). `ck_begreper_kunnskapsstatus` tar nå også
  fortolkning og eksternt dokumentert.
- **Visningsnavnet** er bare en GODKJENT gjeldende navneform (`VirksomhetVisningsnavnTjeneste`, `StrukturkantTjeneste`); ellers
  registernavnet, merket «Navneform mangler». Brukes også i S-oppslagene (ankeinstans, kommunens ansvarlige), utledet medlemskap,
  bindingens referent og aktørsveipets referent.
- **Aktørtypen er et modellutsagn** (`aktortype_utsagn`): forslag med grunnlag og status. `virksomheter.aktortype` settes først ved
  godkjenning (eller av KOMM/FYLK-regelen fra #310, eller direkte av et menneske på aktørsiden).
- **Forslag til gjeldende navneform** (`POST /api/aktorer/navneformforslag`, AC1): registernavnet slås opp i lovteksten (hele ord, uten
  skille på store/små bokstaver). Én egennavnform (stor forbokstav, ikke bare versaler) gir forslag: `tekstfunn` når den er lik
  registernavnet, ellers `normalisering` med regelen i begrunnelsen. Flere skrivemåter («Norges Bank»/«Norges bank») gir ingen.
  Registernavnet normaliseres ALDRI uten en tekst som viser skrivemåten.
- **Navnetreff** (AC3 og Johanns presisering 2026-10-16): når aktørsveipet (skrivemodus) eller lasteren finner en kjent aktør, registreres
  navneformen som forslag når treffet gikk via registernavnet, navneformen får kilden der navnet står, og spennet tagges der teksten er
  NØYAKTIG lik navneformen. Konverteringens entitetstype gir et aktørtypeforslag (`maskinelt_foreslatt`, kunnskapsstatus ikke vurdert).
  Treff som alt finnes (strukturkanter med hjemmel-eId og en aktør i en ende) etterfylles med `POST /api/aktorer/etterfyll-kilde-og-tagger`.
- **Bindingene** har «hjemmel endret» (AC12) etter samme regel som kantene: hjemmelen eller spennet har annen tekst i den nye versjonen av
  verket. Et tomt spenn (hele rettskilden) flagges [ENDRET, #390, Johanns tillegg 2026-10-23] bare når en node med en tagget forekomst av navneformen endres (§5.13). «Hjemmel mangler» er lov som uavklart med begrunnelse.
- **Målt på en kopi av lokal `regelide` 2026-10-23:** 55 aktører uten gjeldende navneform → 31 forslag, 11 har navneformen uten grunnen
  «gjeldende», 7 uten treff, 6 med flere skrivemåter. Etterfyllingen: 133 kanttreff for 61 aktører → 53 kilder, 103 nye tagger (27
  fantes), 3 ikke tagget (annen skrivemåte), 0 uten eier.

### 5.9 Organiseringskildene og departementenes livsløp (#395, bygget 2026-10-23)

**Disposisjonstype** (`rettskilde_disposisjonstyper`, `Disposisjonstyper.cs`): lukket liste `oppretting`, `navneendring`, `nedleggelse`,
`omorganisering`, `overforing_ressortfordeling`, `delegering`, `instruks`, `ikrafttredelse`, `regulering`. En kilde kan ha flere.
Presisjon på juristutvalget (40 kilder): 79 % (42/53) før juristrundens rettinger, 96 % (46/48, én type ikke vurdert) etter — målt på det
SAMME utvalget som rettingene bygger på, så tallet er optimistisk. Hver rad har
metode (`tittel` | `monster` | `ki` | `manuell`), regel, treff og kunnskapsstatus `normalisering`. Ingen rad = uklassifisert. Tittelregler
først; innholdsmønstrene kjøres når tittelen ikke ga noen type (bare for kilder med høyst 30 noder) eller bare organiseringstyper.
Anledningen i tittelen («som følge av oppretting av …», «i forbindelse med etableringen av …», parenteser) gir ikke type. KI-laget er ikke
bygget. Hjemmelen for en tittelrad er dokumentet selv (dokumentnivå); livsløpet bruker aldri en tittelrad som hjemmel, bare noden der
hendelsen står. `POST /api/rettskilder/disposisjonstyper/klassifiser[?skriv=true]` erstatter bare maskinens egne rader. Rettskildelista har
filter på kildeform og disposisjonstype (docs/09 §41).

**Sveipefilter** (`Sveipeutvalg`): begreps- og navnekandidatsveipet over hele korpuset hopper som standard over kilder der alle typene er
`ikrafttredelse`, og kilder markert som rent endringsvedtak; `?inkluderIkrafttredelseOgEndring=true` tar dem med.

**[Ny, Johanns avgjørelse 6] Markøren for rene endringsvedtak** er en egen egenskap på rettskilden (`rettskilder.rent_endringsvedtak`,
med regelen i `rent_endringsvedtak_grunnlag`), ikke en disposisjonstype: den lukkede listen er uendret. Den settes når hodet sier at kilden
endrer andre dokumenter (`changesToDocuments`), tittelen har endringsform, og ingen organiseringstype slo til — to signaler fra kilden, ikke
tittelen alene. Målt: 222 kilder.
[ENDRET, #446 PR 2, prosjekteierens avgjørelse 2026-11-25] Markøren settes nå av `VedtaksformTjeneste` og betyr «uttømt virkning»: ren vedtaksform
og i kraft (§5.22). `DisposisjonstypeTjeneste` skriver den ikke lenger, og sveipefilteret leser vedtaksformen, ikke markøren.
Uklassifisert er ikke ikrafttredelse og blir alltid med.

**Livsløpet** (`DepartementLivslopTjeneste`, `POST /api/departementer/livslop[?skriv=true]`) bygger departementene som identiteter over tid
fra organiseringsvedtakene (konsoliderte og kunngjorte): opprettelse gir en ny identitet, navnebytte fører samme identitet videre,
nedleggelse avslutter den. Navn gjenbrukes (Arbeids- og sosialdepartementet 2004–2005 og 2014–2021), så et vedtak kobles aldri til katalogen
på navnet alene: bare en identitet som lever i dag, og bare på sitt nåværende navn. Konsoliderte tekster kan bruke dagens departementsnavn om
eldre vedtak (Lovdata oppdaterer dem); en slik identitet slås sammen ved navnebyttet og står i merknadene. Alt skrives som forslag
(`maskinelt_foreslatt`, `oppdagelses_kilde = monster:livslop`):
- **R oppretter** fra Kongen i statsråd (vedtaket er fastsatt ved kgl.res.) til departementet, med navnekjeden i begrunnelsen. K oppretting
  (kompetansen, Grl. § 12) skrives ikke: vedtaket sier den ikke.
- **Navneform `utgatt`** for hvert tidligere navn, med gyldig fra/til og hjemmel i navnevedtaket (genitiv → `normalisering`, ordrett →
  `tekstfunn`). [Avvik fra AK 5, juristrunden M1] Et navnebytte er samme aktør, ikke R etterfolger (det ville vært en kant til seg selv).
- **F forvaltning** (ressortfordeling) per lov i vedleggene («Oversikt over lover X skal ha forvaltningsansvaret for», åtte målte former) og
  i enkeltoverføringene, med `objekt_eli` (lovens ELI fra dato og nummer), gyldig fra vedtaket og til neste vedtak som gir samme HELE lov til
  et annet departement, eller til nedleggelsen. Modalitet er ikke satt: en ressortfordeling tildeler ansvar, den pålegger ingen plikt.
- **[ENDRET, Johanns avgjørelse M5 2026-10-23] Nedlagte departementer er aktører** (`virksomheter.livsstatus = 'nedlagt'`,
  `gyldig_fra`/`gyldig_til` fra vedtakene, ingen orgnr, `aktiv = false`). Nøkkelen er (nedlagt, navn, gyldig til), fordi navn gjenbrukes.
  Det siste navnet er navneform `gjeldende` (gyldig til nedleggelsen), tidligere navn `utgatt`, alle som forslag med hjemmel i vedtaket.
  Navneoppslagene «for i dag» (`VirksomhetOppslagTjeneste`, livsløpets katalogoppslag) treffer aldri en nedlagt aktør.
  Aktørsiden og aktørlisten viser merket «Nedlagt (til …)» (docs/09 §41). [ENDRET 2026-12-03] «Nedlagt fra <dato>», og navneformen
  `gjeldende` vises som «Offisielt navn (fra–til)» (docs/09 §61).
- **R avvikler** fra Kongen i statsråd til det nedlagte departementet (kgl.res.), hjemmel i nedleggelsesleddet, `normalisering`.
- **[ENDRET, Johanns avgjørelse 2] R etterfolger bare når ansvar går over til et annet organ** (sammenslåing eller oppdeling), aldri ved et
  rent navnebytte. Avledet (`avledet`, premissene er forvaltningskantene før og etter): X nedlegges i vedtaket V, og V gir SAMME del av en
  lov X hadde forvaltningsansvaret for (hele loven begge ganger, eller samme punkttekst) til Y. Fra = etterfølgeren. [ENDRET, Johann
  2026-10-24 på #134, bygget i #397] Det er ikke et felt for hoved- eller deletterfølger: **omfanget** (antall lovdeler som gikk over) står
  først i kommentaren og telles i API-et fra premissene (`omfang` på kanten, forvaltningskantene fra etterfølgeren), og vises som merket
  «Omfang: N lovdeler» (docs/09 §43). Ingen tallterskel (juristrunden M5).
- **K oppretting og K avvikling** for Kongen i statsråd er registrert én gang, manuelt (`manuelt_foreslatt`), med Grl. § 12 annet ledd
  som hjemmel og kunnskapsstatus `fortolkning` (ordlyd, praksis): vedtakene oppgir selv Grl. § 12 og Instruks for Regjeringen
  (LOV-1909-03-23) som hjemmel.
- **Sekundær kontroll:** siste ressortvedtak for hele loven mot Lovdatas «Ansvarlig departement»; avvik listes, ingenting rettes.
- **[Ny, prosjekteierens avgjørelse 2026-12-07] Forvaltningsdatabasen (Sikt)** brukes som kontroll ved opprettelse, nedlegging, sammenslåing,
  deling, navnebytte og flytting mellom departementer (CLAUDE.md §24). Navnet sjekkes der for å verifisere identiteten, datoene og
  etterfølgeren, og datoen og endringstypen brukes til å finne vedtaket i korpuset. Et treff kan gi `eksternt_dokumentert` med kilde utenfor
  korpus, men er aldri hjemmel: hjemmelen er vedtaket. Avvik mellom databasen og korpuset rapporteres og rettes ikke av seg selv.
- **[Ny, prosjekteierens avgjørelse 2026-12-07] Identiteten avgjøres av vedtaket**, ut fra ordlyd og sammenheng (P1/P2). Er vedtaket uklart, er
  identiteten uavklart; den faller ikke tilbake på Forvaltningsdatabasen. Databasens syn vises som en ekstern merknad, og identiteter slås ikke
  sammen. Verifiseringen 2026-12-07 fant 10 av 28 nedlagte departementer der databasen har et navnebytte og vedtaket sier «nedlegges» (blant
  andre Industridepartementet → Næringsdepartementet 1988, Utdannings- og forskningsdepartementet → Kunnskapsdepartementet og Arbeids- og
  sosialdepartementet → Arbeids- og inkluderingsdepartementet 2006, Kultur- og kirkedepartementet → Kulturdepartementet 2010). Juristen kontrollerte
  vedtakene (FOR-1987-12-18-971, FOR-2005-12-16-1479, FOR-2009-12-18-1582): de sier «nedlegges», så livsløpet står. Alle 28 sluttdatoene stemmer
  med databasen. En enhet i databasen er ikke et rettslig organ (sekretariat, etatspost, avdeling), og et navn som mangler der, beviser ingenting.

**Målt 2026-10-23 (lokal base):** 45 vedtak, 34 identiteter (16 lever og er i katalogen, 16 nedlagt), 829 ressorttildelinger. Skrevet:
7 R oppretter, 11 navneformer `utgatt`, 503 F forvaltning. Mot Lovdata: 221 samsvar, 9 avvik, 4 der siste ressortvedtak gjelder et nedlagt
departement, 178 lover som ikke er i korpuset. 6 ledd ble ikke lest (bl.a. skrivefeilen «regionaldepartementel» i FOR-2013-12-13-1455).
13 av 16 levende departementer har i dag en gjeldende navneform uten hjemmel eller med en tilfeldig hjemmel (Landbruks- og
matdepartementet: «Forskrift om avlsfremmende tiltak på bier» § 3), mens navnevedtaket står i rapporten — grunnlaget for del 4 (AK 9), som
bygges i #394 (navneformen får hjemmel i navnevedtaket som forslag, og den gamle hjemmelen settes som erstattet).

**Målt etter M5 (2026-10-23, lokal base):** 16 nedlagte departementer som aktører, 18 navneformer, 9 R oppretter og 16 R avvikler til dem,
319 F forvaltning for dem (ressortkjeden), 15 avledede R etterfolger. Juristrunden på aktørene og kantene: R oppretter og R avvikler holder
alle; 5 etterfølgere bygde på ELI alene og koblet ulike deler av samme lov — regelen krever nå samme del (7 tidligere forslag avledes ikke
lenger og står i forslagskøen til avvisning). Kjente hull: vedtakene fra 1989–1997 i korpuset er ikke lest (Utdannings- og
forskningsdepartementet 1990, «nytt» Arbeids- og administrasjonsdepartement 1998), og vedleggene 2–4 fra 2001 og 3 fra 2013 gir ingen
forvaltningskanter, så hovedetterfølgeren mangler for blant andre Sosial- og helsedepartementet og Fiskeri- og kystdepartementet. **[Fulgt opp i #397, se §5.9.1.]**

### 5.9.1 Hullene i livsløpet: vedtakene 1990–1998 og vedleggene (#397, bygget 2026-10-26)

**Kilden for vedtakene før 2001 (kartlagt 2026-10-26).** Lovdatas åpne API (`/v1/publicData/list`) har bare seks datasett:
gjeldende lover, gjeldende sentrale forskrifter og Lovtidend avd. I og II fra 2001. **Kunngjorte vedtak fra før 2001 finnes ikke i åpne
data.** Vedtakene fra 1989–1998 finnes bare som konsoliderte `DEL/`-tekster i gjeldende-uttrekket, og de var alt i korpuset:
FOR-1989-12-22-1273 (1990), FOR-1990-12-21-1022 (1991), FOR-1992-12-18-1074 (1993), FOR-1996-12-20-1156/1157/1158 (1997),
FOR-1997-12-19-1316 og FOR-1998-01-01-1 (1998), FOR-1999-12-03-1203 (2000). Det som **ikke** kan hentes:
- FOR-1992-12-18-1074 punkt 3–5 er «– – –» i den konsoliderte teksten. Innholdet er ukjent (opprettelsen av Sosial- og
  helsedepartementet står trolig der, men det er ikke kontrollert, og det gjettes ikke).
- FOR-1989-12-22-1273 har kapittel I–IV og IX; V–VIII mangler i den konsoliderte teksten.
- Vedtakene fra 1997 og 1998 er gjengitt som foredragstekst. De sier ikke «nedlegges» om Administrasjonsdepartementet,
  Nærings- og energidepartementet, Planleggings- og samordningsdepartementet eller Kommunal- og arbeidsdepartementet (1993–). Disse
  identitetene har derfor ingen slutt, blir ikke aktører og får ingen R oppretter (juristrunden P1, til Johann).
- Lovtidend før 2001, eller Lovdata Pro, ville vært kilden for disse. Det er ikke bygget noen omvei.

**Nye mønstre** (`DepartementLivslopMonstre`, alt som forslag):
- «opprettes N nye departementer …: A, B samt C» og kommaformen (1972), «nedlegges A, B og C» (1990, 1993).
- «… nedlegges X og det opprettes et nytt departementet, Y» (1988).
- Navnebytte som liste: «endrer følgende departementer navn; A til B, C til D, og E til F» (1991).
- 1997/1998: overskriften «Nytt X (FORK)» sammen med leddet «X organiseres ved opprettelsen …» i samme kapittel gir opprettelse
  (`monster:livslop-nytt-departement`, hjemmel = leddet, `normalisering`). Overskriften alene er ikke nok.
- Lov med tittelen før datoen: «Lov om folkebibliotek av 20. desember 1985 nr. 108» (ikke når «endring» eller en annen lov står før datoen).
- Vedlegg: et kapittel som bare heter et departement under et «Vedlegg» (2018, 2019, 2020), og en vedleggsoverskrift som står som
  ledd over lista (2024). Innledningen («Statsråd Monica Mæland», «Oversikt over lover statsråd … har forvaltningsansvar for …») står i
  kommentaren. **Tekstfunn bare når samme tekst navngir departementet og har funksjonsordet** (overskriften, eller en innledning som også
  nevner departementet); en statsrådliste under en departementsoverskrift er `normalisering`.
- «slås … sammen» leses ikke, men rapporteres som ulest (Departementet for utviklingshjelp 1990, Handelsdepartementet 1988).

**Parseren** (docs/08 §3.1.3): lovlistene i vedleggene 2002, 2014, 2018, 2019, 2020 og 2024 sto i et `defaultP`-avsnitt med liste og
ble hoppet over. **Ny versjon av et vedtak:** `POST /api/rettskilder/{id}/konverter-paa-nytt[?skriv=true]` konverterer den lagrede HTML-en
på nytt og klassifiserer den nye versjonen. Livsløpet foreslår ikke samme utsagn på nytt når hjemmelen er en annen versjon av samme
vedtak (samme ELI og eId), og en gammel kant står på versjonen den ble foreslått mot (#367).

**Gyldighet (rettet etter juristrunden).** Gyldig til er det tidligste av neste vedtak som gir samme hele lov til et annet departement,
og nedleggelsen. Et eget, uvurdert F-forslag får ny gyldig til og kommentar når et senere vedtak er lest; en tom gyldig fra på en
nedlagt aktør eller en egen uvurdert navneform fylles når opprettelsen er lest.

**Målt 2026-10-26 (lokal base), før → etter:**

| | Før (#396) | Etter (#397) |
|---|---|---|
| Vedtak lest | 45 | 49 |
| Identiteter | 34 | 45 |
| Ressorttildelinger | 829 | 1 175 |
| Mot Lovdata: samsvar | 221 | 272 |
| Mot Lovdata: avvik | 9 | 5 |
| Mot Lovdata: siste vedtak gjelder et nedlagt departement | 4 | 4 |
| Mot Lovdata: lov ikke i korpuset | 178 | 205 |
| Avledede R etterfolger | 15 | 20 |

Navnehistorikken fra 1990 for tre aktører: Familie- og forbrukerdepartementet (1990) → Barne- og familiedepartementet (1991–2005),
Utdannings- og forskningsdepartementet (1990) → Kirke-, utdannings- og forskningsdepartementet (1991–2001), Kirke- og kulturdepartementet
(1990) → Kulturdepartementet (1991–2001). Arbeids- og administrasjonsdepartementet 1990–1992 (nedlagt 1993) er skilt fra det «nye»
1998–2004. Olje- og energidepartementet 1978–1992 er skilt fra det som ble opprettet 1997 og heter Energidepartementet i dag.
Nye etterfølgere: Nærings- og handelsdepartementet → Nærings- og fiskeridepartementet (18 lovdeler), Fornyings-, administrasjons- og
kirkedepartementet → Nærings- og fiskeridepartementet (6), Helsedepartementet → Helse- og omsorgsdepartementet (21), Sosialdepartementet →
Arbeids- og sosialdepartementet (24), Utdannings- og forskningsdepartementet → Kunnskapsdepartementet (4). **Ikke avledet:** Sosial- og
helsedepartementet og Fiskeri- og kystdepartementet. Korpuset viser ikke at de hadde forvaltningsansvaret for noen lov før nedleggelsen
(vedleggene 2002 sier ikke «fra»), og avgjørelse 2 krever forvaltningskanter før og etter. Om en etterfølger skal kunne leses der vedtaket
selv sier «overtar ansvaret … fra» (2014 punkt 6), er juristrundens P2, til Johann.

**Virkning på «departementet» (§5.10), målt 2026-10-26.** Ressortfordelingen gir fortsatt 0 svar, fordi ingen ressortkant er vurdert
(207 kilder har et ressortforslag som venter, før 167). Ruten «Lovdata, utgått navn» gikk fra 29 til 14 og «flertydig» fra 12 til 27:
navnehistorikken viser nå at «Olje- og energidepartementet» er brukt av to identiteter (1978–1992 og 1997–2023), og etter regelen fra PR
#398 gir et navn flere identiteter har hatt, ikke svar (15 kilder). Dette er regelen som virker, ikke en feil; om datoen skal kunne
skille dem, er Johanns valg.

### 5.9.2 Johanns avgjørelser etter #405 (2026-10-26, bygget i oppfølgeren)

- **Datoskille for utgåtte navn** (§5.10): når flere identiteter har hatt navnet i Lovdatas felt, er svaret for gjeldende versjon den som
  SIST hadde navnet (navneformenes gyldig til), og for en eldre versjon den som hadde det på versjonens dato. Merket «Sekundær kilde, utgått
  navn, valgt etter dato» (`valgtEtterDato`). Ingen entydig → flertydig som før.
- **U1:** står «med virkning fra <dato>» i leddet, gjelder den datoen for hendelsene i leddet (FOR-1987-12-18-971: 1. januar 1988). Bare
  der; ellers vedtakets dato. En nedlagt aktør og egne uvurderte R-forslag får datoen flyttet (ikke en ny aktør).
- **U2:** «Forvaltningen av følgende lover overføres fra X» under «Til Y overføres følgende» (FOR-1989-12-22-1273 vedlegg 4) gir F
  forvaltning til Y. Y må finnes på vedtaksdatoen; vedlegg 3 bruker 2002-navnet «Kultur- og kirkedepartementet» og står som ulest.
- **P1:** opphør uten «nedlegges» («overtar alle arbeidsoppgavene til [det nåværende] X», «overtar de resterende oppgavene til X»,
  «det tidligere X», også i en overskrift) gir R avvikler med kunnskapsstatus `fortolkning` (ordlyd, kontekst_system). Leses bare i et
  vedtak som også oppretter et departement, og bare for et departement som finnes i livsløpet.
- **P2:** «Y overtar … fra X» (og «Y overtar alle arbeidsoppgavene/de resterende oppgavene til X») gir R etterfolger når X opphører i
  samme vedtak, også uten forvaltningskanter (`monster:livslop-etterfolger-tekst`, `normalisering`, eller `fortolkning` når opphøret selv
  er lest etter P1). Kommentaren sier at omfanget er det teksten sier, ikke lovdeler. Et par som alt er avledet, skrives ikke på nytt.
- **P3:** statsrådlistene «etter endringene» (2018, 2019) er nye tildelinger, som bygget i #405. Begrunnelsen sier at departementet er
  tatt fra overskriften.
- **P4:** en navneform med hjemmel i konsolidert `DEL/`-tekst fra før 2001 får merket «Ikke kontrollert mot kunngjort tekst»
  (`KunngjortKontroll`, avledet av hjemmelen, ikke lagret; `ikkeKontrollertMotKunngjort` på `/api/virksomheter/{id}/begrep`). Merket
  hindrer ikke godkjenning. Målt: 19 navneformer.

**Målt etterpå (lokal base):** nye forslag 5 nedlagte aktører (Nærings- og energidepartementet, Administrasjonsdepartementet,
Planleggings- og samordningsdepartementet, Kommunal- og arbeidsdepartementet 1993–1997, og Industridepartementet på ny dato, se under),
4 R avvikler `fortolkning` + 1 `normalisering`, 4 R oppretter, 15 F forvaltning (1990 vedlegg 4), 1 avledet R etterfolger og 5 R
etterfolger lest av teksten: Planleggings- og samordningsdepartementet ← Administrasjonsdepartementet, Nærings- og handelsdepartementet ←
Nærings- og energidepartementet, Energidepartementet (OED 1997) ← Nærings- og energidepartementet, Arbeids- og administrasjonsdepartementet ←
Planleggings- og samordningsdepartementet (1998), Samferdselsdepartementet ← Fiskeri- og kystdepartementet (2014 punkt 6, kyst- og
miljøsaker). Kommunal- og regionaldepartementet ← Kommunal- og arbeidsdepartementet er lest, men ikke skrevet: KRD (1998–) er ikke en aktør
fordi navnebyttet til KMD 2014 har skrivefeilen «regionaldepartementel» (ulest). **Fortsatt ikke:** Sosial- og helsedepartementet får
ingen etterfølger (2002-teksten sier ikke «fra»), og Fiskeri- og kystdepartementet ingen hovedetterfølger (NFD; teksten sier ikke «fra
Fiskeri- og kystdepartementet»). Juristrunden stiller tre spørsmål til Johann (PR-en). **Kjent rest:** Industridepartementet finnes nå som
to nedlagte aktører (gyldig til 1987-12-17 fra #405, og 1987-12-31 etter U1); den gamle og dens forslag bør avvises.

**«departementet» (§5.10) etter datoskillet:** Lovdata, utgått navn 14 → 34, flertydig 27 → 7 (bare «flere departementer i Lovdata»).
Ressortfordelingen gir fortsatt 0, fordi ingen ressortkant er vurdert.

### 5.9.3 S1–S3 og duplikatet (Johanns avgjørelser 2026-10-27)

- **S1, bekreftelse:** en statsrådliste («etter endringene», innledningen nevner en statsråd) som gir SAMME identitet samme del av en lov
  som den alt har på datoen, gir ingen ny F-kant. Vedtaket legges til som grunnlag på den eksisterende kanten i den nye tabellen
  `strukturkant_bekreftelser` (kant, hjemmel, dato, kommentar). Egne, uvurderte duplikater fra #405 er avvist med begrunnelse
  (reversibelt). Målt: 58 bekreftelser på 56 kanter, 58 duplikater avvist.
- **S2:** også «… overføres/tilbakeføres fra X til Y», «Y får overført fra X» og «Y overtar … Xs oppgaver» (og overskriften «Lover som
  overføres fra X til Y») gir R etterfolger når X opphører i samme vedtak — samme vilkår og samme kunnskapsstatus som P2 (`normalisering`;
  `fortolkning` når opphøret selv er lest etter P1, slik at kanten ikke er sterkere enn premisset — den generelle regelen står i §4.6,
  «Svakeste premiss»). Et vedtak med bare vanlige
  overføringer er ikke et livsløpsvedtak. Nye: Arbeids- og administrasjonsdepartementet ← Kommunal- og arbeidsdepartementet,
  Nærings- og handelsdepartementet ← Planleggings- og samordningsdepartementet, Finansdepartementet ← Planleggings- og
  samordningsdepartementet (1998), Samferdselsdepartementet ← Fornyings-, administrasjons- og kirkedepartementet (2014, bredbånd).
- **S3, «Hovedetterfølger ukjent»:** regnet ut (`EtterfolgerHull`, ikke lagret) for en nedlagt aktør uten en avledet etterfølger, uten en
  som overtok alle (de resterende) oppgavene, og uten en faglig vurdert eller godkjent etterfølger. Vises som `warning` på aktørsiden og i
  aktørlisten (docs/09 §45). Ingen etterfølger gjettes; hullet fylles ved å registrere en etterfølger med faglig vurdering. Målt: 13 aktører,
  blant dem Fiskeri- og kystdepartementet, Sosial- og helsedepartementet og Nærings- og energidepartementet (delt mellom to).
- **Duplikatet Industridepartementet:** R avvikler `5d354af1` og navneformen `44d84785` er avvist, og aktøren `257389e5` er merket
  erstattet av `dc29e208` (`virksomheter.erstattet_av_id`, `POST /api/virksomheter/{id}/erstattet-av`, null angrer). Ingenting er
  slettet. En erstattet aktør vises ikke i aktørlisten og brukes ikke av livsløpet.

### 5.10 Standardregler for generiske omtaler og navnevedtaket som hjemmel (#394, bygget 2026-10-24)

Johann 2026-10-23: det var tungvint å binde «departementet» til lovens eierdepartement, bindingen han lagde ble ikke brukt (bare godkjente
oppløste), taggen viste en rå id, og veiviseren hadde for mange steg. Beslutningene står i issue #394; reglene er beskrevet for fagfolk i
begrepsmanualen (docs/profil/02, «Generiske omtaler og standardregler»).

**Oppslaget** (`GeneriskNavneformTjeneste.LosOppAsync`): vurderte bindinger (godkjent eller faglig vurdert) først, smaleste spenn vinner.
Dekker ingen av dem noden — og ingen er uflyttbar (`spenn_endret`) eller flertydig — gir **standardregelen** svaret, med ny status `regel`.
Regelens svar står ved siden av også når en binding vant («regelen alene ville gitt …»). Svarene lagres ikke (som #345).
`GET /api/navneformer/generiske/oppslag?rettskildeId=&term=&eid=&dato=&bareRegel=` viser status, kilde (binding/regel), bindingen og
regelens premisser; `bareRegel=true` ser bort fra bindingene. Taggoppslaget (`/api/rettskilder/{id}/generiske-tagger`) har fått term,
kilde, bindingens status og regelsvaret. Lasteren behandler `regel` som `kjent` (forslagene er uansett forslag). Virksomhetens «brukt i»
teller bare bindinger.

**Standardreglene** (`GeneriskStandardregelTjeneste`, kode, ikke data — tre regler, bestemt av Johann, [ENDRET, #470] og «fylkeskommunen» →
klassen fylkeskommune som den fjerde, se §5.7; liste:
`GET /api/navneformer/generiske/standardregler`). Kunnskapsstatus `avledet`, med premissene:
- **«departementet» → ansvarlig departement.** [LÅST, Johanns kommentar på #394 2026-10-23] Ressortfordelingen fra §5.9 er grunnlaget:
  F forvaltning med `objekt_eli` = rettskildens ELI, for HELE loven (`DepartementLivslopTjeneste.ErHeleLoven`), gyldig på datoen,
  **godkjent eller faglig vurdert**. Én referent → svar, primær kilde; flere → flertydig. Ellers Lovdatas «Ansvarlig departement» når
  det er nøyaktig ett navn som finnes i katalogen i dag — **sekundær kilde**. Et ressortforslag som ikke er vurdert, brukes ALDRI som svar;
  det står i merknadene («et ressortforslag venter», og om det avviker fra Lovdata). Del av loven til et annet departement gir en merknad.
  [ENDRET, Johanns beslutning på PR #398, 2026-10-26] Et gammelt navn i Lovdatas felt gir svar når navnehistorikken (navneformer
  «utgått» fra §5.9) fører det til NØYAKTIG ÉN levende aktør, og ingen annen identitet har hatt navnet: rute `lovdata_utgatt_navn`,
  merket «Sekundær kilde, utgått navn», med navneformen som premiss (og en merknad når den bare er et forslag). Har flere identiteter
  hatt navnet (navn gjenbrukes, §5.9: Barne- og likestillingsdepartementet, Arbeids- og sosialdepartementet, Kulturdepartementet), er
  svaret flertydig. Fører navnet bare til et nedlagt departement (Fiskeridepartementet, Sosialdepartementet), eller finnes det ikke i
  historikken, gir det ikke svar. Før: bare en merknad.
- **Gyldighet:** datoen er i dag for den gjeldende versjonen og versjonens dato (konsolidert dato, ellers ikrafttredelse) for en eldre.
  En ressortkant til et nedlagt departement er svaret før nedleggelsen (`referentNedlagt`); etter den er kanten utløpt (§5.9).
- **Forskrifter:** ingen ressortkant (vedtakene fordeler lover); Lovdatas felt er eneste kilde. Hjemmelslovens departement brukes ikke.
- **«statsforvalteren» → klassen statsforvalter, «kommunen» → klassen kommune** (#384). [Ny etter juristrunden på PR-en] Fire sperrer gir
  «ikke avklart» når kilden selv sier hva ordet betyr: (a) kilden definerer ordet («med kommune forstås Longyearbyen lokalstyre»),
  (b) for «statsforvalteren»: kilden navngir et embete («Statsforvalteren i ‹sted›»), (c) kilden er et virksomhetsdokument (eid av én
  aktør — «kommunen» er utstederen), (d) kilden gjelder Svalbard, Jan Mayen eller Longyearbyen. Premisset viser klassens egen status; en
  klasse uten vurdert kunnskapsstatus vises med «hjemmel ikke vurdert» (klassen statsforvalter har i dag reindriftsloven § 62 fjerde ledd,
  som ikke er grunnlaget for klassen).
- **Kjent pris og hull:** sperrene gjelder hele kilden (vergemålsforskriften sperres for «statsforvalteren» i alle 47 forekomster fordi
  § 35 navngir et embete). Regelen kan treffe der ordet betyr søkeren (klimatiltaksforskriften § 3 nr. 2 og 4) eller kommunen som område;
  der binder et menneske paragrafen. Sperre (a) fanger bare «med X menes/forstås». Ordformene «statsforvaltaren» (200 noder i 43 kilder),
  «fylkesmannen» (187 noder i 88 kilder, også eldre versjoner av samme verk) og «kommuna» har ingen regel — det er Johanns valg.
  [ENDRET, prosjekteierens avgjørelse 2026-12-10, docs/37 §10.7] «statsforvaltaren», «statsforvalterens» og «statsforvaltarens» har nå
  regelen «Klassen statsforvalter», og «fylkesmannens» har regelen «Den historiske klassen fylkesmann» (klassen gjelder til og med 2020,
  kgl.res. 18. desember 2020 nr. 2867 punkt 1 og 4). Sperre (b) gjelder også «Statsforvaltaren i …» og «Fylkesmannen i …».
  «fylkesmannen» og «kommuna» har fortsatt ingen regel.

**Målt 2026-10-24, «departementet» på nytt 2026-10-26 etter regelen om utgått navn (lokal base, regelen alene, gjeldende
primærrettskilder der ordet står som eget ord; `GET /api/navneformer/generiske/standardregel-dekning?term=`):**

| Ord | Rettskilder | Ressortfordeling | Lovdata (sekundær) | Lovdata, utgått navn | Fast klasse | Ikke løst | Flertydig |
|---|---|---|---|---|---|---|---|
| departementet | 1 543 | 0 | 1 489 | 29 | – | 13 (11 navnet tilhører bare et nedlagt departement, 2 ikke i katalogen eller historikken) | 12 (7 flere departementer i Lovdata, 5 navnet brukt av flere identiteter) |
| statsforvalteren | 324 | – | – | – | 297 | 27 (sperret) | 0 |
| kommunen | 533 | – | – | – | 519 | 14 (sperret) | 0 |

Null ressortsvar fordi ingen av ressortkantene fra §5.9 er vurdert ennå; 167 av «departementet»-kildene har et ressortforslag som venter.

**Navnevedtaket som hjemmel (AK 9, Johanns avgjørelse 3 på #395)** (`DepartementNavneformHjemmelTjeneste`,
`POST /api/departementer/navneform-hjemmel?skriv=`): for hvert levende departement i katalogen der navnevedtaket (`navn[^1].gittVed` i
livsløpet) ikke alt er hjemmelen, en NY navneform med samme term, grunn «gjeldende», hjemmel i navnevedtaket (`tekstfunn` når navnet står
ordrett, ellers `normalisering`), `maskinelt_foreslatt`, `oppdagelses_kilde = monster:livslop-navnevedtak` og `erstatter_id` = den gamle.
Er den gamle bare et forslag, settes den som `erstattet` med en gang (to konkurrerende forslag skal ikke stå i køen) og taggene flyttes.
Er den gamle godkjent, settes den som `erstattet` — og taggene flyttes — først når det nye forslaget godkjennes
(`AktoridentitetTjeneste.GodkjennNavneformAsync`). Skrevet i lokal base 2026-10-24: 13 forslag av 16 levende (3 har navn eldre enn det
eldste vedtaket i korpuset: Utenriks-, Samferdsels- og Forsvarsdepartementet), 8 gamle forslag satt som erstattet, 3 godkjente
(Energi-, Justis- og beredskaps-, Nærings- og fiskeridepartementet) venter på at det nye godkjennes, 0 tagger flyttet. Forslagene står på
aktørsiden (fanen Navneformer) med Godkjenn/Avvis.

**Veiviseren** for generisk omtale er én skjerm (docs/09 §42), med forslag fra `GET /api/navnekandidater/{id}/generisk-kontekst`.

### 5.11 Organer registrert som rolle-, klasse- eller gruppebegrep blir aktører (#386, bygget 2026-10-27)

Restene fra den eldre begrepstaggingen («Tilsynsutvalget for dommere» som rolle) gjøres om til aktører. Ingenting skjer uten en
juristrunde (CLAUDE.md §23).
- **Kandidatene (AK 1)**, målt i lokal base 2026-10-26: begreper med kategori rolle, klasse eller gruppe der termen har et organord, eller
  som er tagget som aktør. 10 gjeldende rader (4 rolle, 6 klasse, 0 gruppe), 5 med organord, 0 tagget som aktør. Juristrunden
  (`data/fasit/strukturmodell/juristrunde-386-organer.json` og mappen `juristrunde-386/`, to runder, ingen uenighet): **aktør** Tilsynsutvalget
  for dommere; **rolle** reguleringsmyndighet (energiloven og naturgassloven); **klasse** statsforvalter; **generisk omtale** «departementet»
  (helse- og omsorgstjenesteloven), som gjøres om i en egen sak.
- **Omgjøringen** (`OmgjoringTjeneste`, `POST /api/begreper/{id}/omgjor-til-aktor`): aktøren opprettes (eller en eksisterende kobles), med
  navneformene og aktørtypen som forslag med grunnlag. Den gjeldende navneformen er hjemlet i bestemmelsen som oppretter eller navngir
  aktøren (#395); tjenesten nekter uten nøyaktig én gjeldende. Begrepet settes `erstattet`, og navneformen som arver taggene har
  `erstatter_id` = begrepet. Taggene og kantene flyttes; står navneformen i teksten fra taggens start, utvides spennet til hele navnet.
  Hver flytting har en proveniensrad (`flyttet`, de gamle verdiene i `kilde_referanser`). Etterpå tagges navnetreff med regelen fra §5.8
  (nøyaktig lik tekst, hele ord): alle navneformer i rettskilden der de er hjemlet, og den gjeldende også i andre rettskilder. En kortform
  tagges ikke alene i andre rettskilder («Tilsynsutvalget» i politiarrestforskriften er et annet organ). Bøyningsformer («Tilsynsutvalgets»)
  tagges ikke (#385-regelen for hele korpuset).
- **Angring** (`POST /api/begreper/{id}/angre-omgjoring`): begrepet, taggene og kantene settes tilbake fra proveniensen, og navneformene og
  aktørtypen fra omgjøringen avvises (ikke slettet). Er noe av det godkjent, angres det ikke. Å avvise den arvende navneformen direkte
  nektes, fordi det ville slettet de flyttede taggene.
- **Ny aktør med bare et navn** (Johanns tillegg 2026-10-23, `AktoridentitetTjeneste.RegistrerNavnetSomGjeldendeAsync`): navnet blir
  gjeldende navneform samtidig, med grunnlaget og statusen fra veiviseren (kobl-til-endepunktene med `nyAktorMedBareNavn`, og
  `POST /api/virksomheter` med `grunnlag`). Står navnet ikke som hele ord i bestemmelsen som er valgt, lagres «hjemmel mangler»
  (`uavklart`) med begrunnelsen; det gjettes ikke en annen bestemmelse. Har aktøren alt en gjeldende navneform, skjer ingenting; en
  navneform med samme navn uten grunnlag (SNL-bekreftelsen) fylles ut, ingen dublett. I generisk omtale (docs/09 §42) er hjemmelen noden
  der navnekandidaten står, med `tekstfunn` og bindingens godkjenning.

### 5.12 Fasiten i appen: verifiserte utsagn som faglig vurdert (#387, bygget 2026-10-27)

Johann 2026-10-16: det som er verifisert i fasiten (`data/fasit/strukturmodell`, 1 825 utsagn, kontrollert i #309 og juristrundene), fantes
ikke i appen. `POST /api/fasit/strukturmodell/import` (`StrukturforslagTjeneste.ImporterFasitAsync`, `Fasitimport.cs`) laster det inn gjennom
forslagskøens tjenestevei (§5.3): samme aktørklassifisering (§5.7, §5.8), samme typeavbildning (`KanttypeFor`) og samme skrivevei
(`StrukturkantTjeneste.OpprettAsync`/`ReviderAsync`).
- **Godkjenning** `faglig_vurdert`, aldri `godkjent`: fasiten er ikke uavhengig kontrollert (docs/profil/03 §10). **Opphav** i
  oppdagelseskilden: `fasit:<fil>:<id>`. **Kunnskapsstatus** er fasitens egen (NULL = ikke vurdert står som NULL). **Hjemmel** er eId-en;
  `kilde_utenfor_korpus: true` i fasiten (feltet gjelder hjemmelen, FORMAT.md #356) står i kommentaren, fordi en kant har hjemmel ELLER
  kilde utenfor korpus (`ck_strukturkanter_kilde`). Utsagn som ikke står i lovteksten, ligger i fasitens `utsagn_utenfor_korpus` med en
  strukturert kilde (FORMAT.md); første rad er Domstoladministrasjonen `sekretariat_for` Tilsynsutvalget for dommere (§4.3, #311).
- **Rettskilde og eId-drift:** rettskilden er ELI-en før «/nor» i eId-en (gjeldende versjon), eller for en eId uten ELI («kap-I/ledd-1»)
  den ene av fasitens kilder som har noden. eId-en må finnes som gjeldende node, og sitatet må stå i nodens tekst; ellers `eid_drift`,
  ingen ny avbildning gjettes.
- **Aktører (AK 2):** eksakt navn eller navneform, eller generisk omtale med vurdert binding eller standardregel (§5.7, §5.10). To
  tillegg, begge uten gjetting: et navn som treffer flere noder eksakt (Karasjok kommune og området Karasjok), skilles på fasitens
  `entitetstype` når nøyaktig ett treff har den arten; og fasitens `referent` (satt bare når teksten alene avgjør den) slås opp eksakt.
  Resten listes som uløst. Ingen aktør opprettes; navnekandidater bare med `?navnekandidater=true`.
- **Svakeste premiss (§4.6):** er en aktør løst via en binding eller standardregel, er det et premiss. Er premisset svakere enn fasitens
  kunnskapsstatus, får raden premissets nivå: fortolkning (med argumentene), avledet (med premisskantene), ellers uavklart eller omstridt,
  og begrunnelsen nevner premisset.
- **Kjøres på nytt (AK 3):** samme opphav og likt innhold → uendret; endret fasit → revisjon (ny rad, den gamle foreldet), men bare når raden
  fortsatt er faglig vurdert — er den godkjent etter importen, listes den som konflikt; avvist → respektert. Samme utsagn fra en annen
  kilde: avvist → respektert; godkjent eller faglig vurdert → uendret, eller **konflikt** når objekt, avgrensning, kunnskapsstatus,
  delegering eller grunnlag er ulikt (aldri overskrevet); ventende forslag → revidert til fasitraden. Nøkkelen er forslagskøens pluss objektet.
- **Synlig (AK 4):** merket «Fra fasiten, faglig vurdert, ikke uavhengig kontrollert» (docs/09 §46).
- **[Ny, Johanns avgjørelser 2026-10-26 på #387]** **Lav sikkerhet** (`sikkerhet: lav` i fasiten, annotatøren var usikker) lastes ikke som
  faglig vurdert, men som `manuelt_foreslatt` med kunnskapsstatus `uavklart` (begrunnelsen sier hvorfor) og vurderes i forslagskøen. De to
  radene som alt var lastet (energiloven u254, helse- og omsorgstjenesteloven u19), er revidert: ny rad, den gamle `foreldet` med
  `sist_endret_av`, ingenting slettet. **Bekreftelse:** finnes utsagnet alt som godkjent eller faglig vurdert med samme innhold, legges fasiten
  til som et ekstra grunnlag i `strukturkant_bekreftelser` (samme mekanisme som S1 i #408), med oppdagelseskilde `fasit:<fil>:<id>`. Kantens
  status, hjemmel og opphav endres ikke. Målt 2026-10-27: 401 bekreftelser (387 domstolinndelingen, 14 manuelle); ny kjøring gir 0 nye.
- **Målt 2026-10-27, lokal base** (første kjøring, så andre kjøring): 1 826 utsagn (1 825 + `x1`). 350 nye, 1 ventende forslag erstattet,
  401 fantes alt godkjent med samme innhold (387 domstolinndelingen fra mønsterlaget, 14 manuelle), 0 konflikter, 1 dublett, 1 073 ikke
  lastet: 733 aktør ikke i katalogen, 281 type uten databasetype (`annet:*`, `inngar_i`), 42 uten fra-aktør i teksten, 11 avvist av
  skriveveien (nodetype passer ikke kategorien), 6 flertydig aktør. 0 eId-drift, 0 rader markert omstridt eller uavklart i fasiten. 169
  rader løst via entitetstype, 0 via referent. 76 rader svekket normalisering → uavklart: «departementet» løst via standardregelen
  `ansvarlig_departement`, der ressortforslaget ikke er vurdert. 280 uløste aktører (260 ny aktør, 14 ny navneform for kjent aktør, 6
  flertydige). Andre kjøring: 351 uendret, 0 nye rader. Detaljene står i #387.

### 5.13 Kommunens tilhørighet via territoriet, kortform og registerkanter (#390, bygget 2026-10-27)

Johann 2026-10-16 (Alta-eksempelet): området «Alta» og rettssubjektet «Alta kommune» er bevisst skilt (§4.1). Tingretten har domsmyndighet over
territoriet, ikke over kommunen som juridisk person. Den som åpnet Alta kommune, så likevel ikke hvilken tingrett kommunen hører til.

**Område og tilhørighet sett fra aktøren (AK 1)** (`OmradeTilhorighetTjeneste`, `GET /api/virksomheter/{id}/omrade-tilhorighet`, fanen
«Område og tilhørighet» på et rettssubjekt, docs/09 §47):
- Territoriet er aktørens `A har_ansvarsomrade` til kommuneområdet med samme kommunenummer (regelen fra #384). Ingen eller flere → ingen svar,
  og hullet sies.
- Rubrikkene er fylke, tingrett, rettssted, lagsogn, lagdømme, lagmannsrett, statsforvalter, helseregion, RHF og valgkrets, pluss medlemskap i
  klasser. Kjedene er de samme som tilhørigheten på områdesiden, med territoriekanten først: kommune ← fylke (O), kommune ← tingrett →
  lagsogn (A + A sogner_til) → lagdømme (O) ← lagmannsrett (A), tingrett → rettssted (A har_sete_i).
- Ingenting lagres (#345). Hvert svar har premissene i kjedens rekkefølge.
- **Svakeste premiss (§4.6)** håndheves her: svaret er `avledet` bare når det svakeste premisset er minst like sterkt som `avledet`. Ellers
  får det premissets nivå, og et premiss som ikke er vurdert, gir `uavklart` (`SvakestePremiss`). Det svakeste premisset står i svaret.
  Å håndheve regelen i de andre avledningene er #411.
- Valgkretsen er ikke en områdetype i registeret og står som «mangler». Den utledes ikke av fylket.

**Registerkanter er eksternt dokumentert (AK 4)** (`RegisterkantKunnskapsstatusTjeneste`,
`POST /api/strukturkanter/registerkanter/eksternt-dokumentert[/angre]?skriv=`):
- Regel: kilde utenfor korpus av typen `register` og kunnskapsstatus ikke vurdert → `eksternt_dokumentert`. Godkjenningen endres ikke, og
  en kant med vurdert status overskrives aldri. Vedtekter, kgl.res. og kanter med hjemmel røres ikke.
- Endringen gjøres på raden, med én proveniensrad per kant (`regel = register_eksternt_dokumentert`). En revisjon ville gitt nye kant-id-er
  og brutt premisser og bekreftelser. `/angre` setter tilbake de kantene der siste kunnskapsstatus-endring var regelen.
- Nye registerkanter fra `OmraderegisterSeed` får statusen når de opprettes.

**Kortform per kommune (AK 2)** (`KommuneKortformTjeneste`, `POST /api/omrader/kommuner/kortformer?skriv=&kommunenummer=`):
- Kortformen er Kartverkets kommunenavn (`kommunenavnNorsk`). Den lages ikke ved å kutte «kommune» av registernavnet.
- Navneformen har grunn `kortform`, registeret som kilde og `maskinelt_foreslatt`. Den får ingen tagger (§5.11).
- [ENDRET, juristrunden k2] Kunnskapsstatus er `fortolkning` (`kontekst_system`), ikke eksternt dokumentert. Kartverket navngir
  kommuneområdet, og Enhetsregisteret gir orgnr og kommunenummer. At rettssubjektet bærer områdets navn, er en slutning
  (kommuneloven § 3-1).
- Kommuner som alt har kortformen, eller der et menneske har avvist den, hoppes over.
- [Ny, juristrunden k2] **Et kortformforslag som ikke er vurdert, brukes ikke i navneoppslaget** (`VirksomhetOppslagTjeneste`,
  aktørklassifisereren). Ellers ville forslagene gjort kommunenavn som før traff bare området, flertydige i hele korpuset.
- **Kollisjoner listes og stoppes ikke.** To kommuner med samme navn får hver sin kortform, og oppslaget blir flertydig til en binding
  eller konteksten avgjør. Kommunens eget territorium er ikke en kollisjon.
- Kjente hull (juristrunden k3/k4): sjekken ser bare dagens inndeling, ikke tidligere kommunenavn (Bø, Os, Nes, Sande før 2020). Den ser
  heller ikke kortformer som også er vanlige ord (Time, Sel, Ås, Fjord); oppslaget skiller ikke store og små bokstaver.
- [Ny, #390-oppfølging 2026-10-28] **Samiske og kvenske navn.** Kartverket-øyeblikksbildet er fornyet med `gyldigeNavn` (samme 357
  kommuner og norske navn som før). Hvert navn som ikke er norsk, foreslås som navneform med grunn `parallellnavn`, ikke `kortform`.
  Det er samme regel som registernavn-synken: et navn på et annet språk er likestilt, ikke en kortform. Ellers gjelder samme regel som
  for kortformen: registeret som kilde, `fortolkning`, forslag, og forslaget brukes ikke i navneoppslaget før det er vurdert. Språket og
  Kartverkets prioritet står i kildeteksten. Kartverket oppgir slike navn for 26 kommuner: 15 nordsamiske, 8 sørsamiske, 3 lulesamiske og
  4 kvenske, til sammen 30. Tallet 41 over teller kommuner som alt hadde et parallellnavn fra registernavn-synken (fulle navn som
  «Gáivuona suohkan»), ikke Kartverkets kortnavn.

**Binding av en kortform (AK 2)** (§5.7): en kortform for en aktør kan bindes per rettskilde, og da også til et **område**. En generisk
navneform kan fortsatt ikke bindes til et område. Aktørklassifisereren (§5.7) bruker en vurdert binding på en kortform når den dekker noden
(én referent → kjent), uten standardregel. «Alta» i forskrift om inndelingen av rettskretser og lagdømmer er bundet til området Alta. Hjemmelen er
§ 2 første ledd nr. 1, med kunnskapsstatus `fortolkning` (ordlyd, kontekst_system). Bindingen er et forslag, og juristrunden sa at den holder.
Utenfor den forskriften finnes ingen binding.

**«Hjemmel endret» for en binding uten spenn** (Johanns tillegg 2026-10-23, `HjemmelEndretFlagg`): flagget settes bare når en node med en
**tagget** forekomst av navneformen er endret eller borte i den nye versjonen. Før #390 ble flagget satt ved enhver tekstendring. Taggene
leses fra versjonen bindingen ble vurdert mot. En forekomst som ikke er tagget, gir ikke flagg.

**Relasjonstabellen på områdesiden (AK 3)** grupperes etter betydning: Er territoriet til, Ligger i ‹type›, Domstol (tingrett), Rettssted
for, Tingretter som sogner hit, Statsforvalter, Lagmannsrett, Regionalt helseforetak, Består av ‹typer›. Kilden står i egen kolonne
(docs/09 §47). `StrukturnodeDto` har fått `omradetype`.

**Målt og skrevet i lokal `regelide` 2026-10-26/27:**
- 730 registerkanter er satt til `eksternt_dokumentert`: 357 A territorium (Enhetsregisteret + Kartverket), 357 O fylke → kommune og
  16 O kommune → tettsted (Kartverket SSR). Det gir 730 proveniensrader.
- Av de 739 A-premissene i #411 er de 357 territoriekantene løftet. Det utledede medlemskapet i «kommune» har nå bare eksternt dokumenterte
  premisser, og det samme gjelder fylkessvaret på kommunesiden. Tingrett-, lagmannsrett-, statsforvalter- og RHF-kantene (382) er ikke vurdert.
  Svarene som bygger på dem, vises derfor som `uavklart`.
- 357 kommuner: 209 nye kortformforslag og 148 som hadde kortformen fra før. Kollisjoner: Herøy (1515/1818), Våler (3114/3419) og Oslo
  (kommune og fylke 03). 41 kommuner har samiske eller kvenske parallellnavn.
- Én binding: «Alta» → området Alta i forskrift om inndelingen av rettskretser og lagdømmer (forslag).
- Juristrunden ligger i `data/fasit/strukturmodell/juristrunde-390-kortform.json` og `juristrunde-390/`.

### 5.14 Merknader og veiledning i forskriftsteksten er aldri hjemmel (#419, bygget 2026-10-30)

Noen forskrifter har departementets merknader, veiledning eller kommentarer som eget kapittel etter selve forskriften. Konverteringen (begge
lag) og lasteren leste dem som normtekst. I piloten på barnehageloven (#375) ble Finansdepartementets anslag for kommunal deflator til vedtak
og forskrift, og satser som står i selve forskriften, ble til departementets enkeltvedtak.

**Johanns avgjørelser (#419, 2026-10-29 og 2026-10-30):**
1. Nodene merkes ved import. De kan aldri være hjemmel for en kant, men kan siteres som tolkningsargument i begrunnelsen.
2. Eksisterende forslag med slik hjemmel avvises maskinelt med begrunnelsen «hjemmel er merknad/veiledning (#419)». Godkjente kanter berøres
   ikke.
3. Regelen måles før bygging. Etter målingen valgte Johann alternativ A: regel 1 pluss en eksplisitt unntaksliste.

**Regelen** (`Merknadsnoder`, [LÅST]): et kapittel øverst i strukturen (ingen foreldernode) med eId som starter med `kap-merknad`,
`kap-veiledning` eller `kap-kommentar`, og hele undertreet. EId-en bærer tittelen fordi et unummerert kapittel får eId av overskriften.
Unntakslisten er nøklet på ELI og eId. Den har én rad: FOR-2008-01-09-50 `kap-merknader`. Der har Lovdata kalt det bindende vedlegget med
standardreglene «Merknader», og § 11 gjør «standardbestemmelsene fastsatt i vedlegget til denne forskrift» gjeldende. Lovdata-feilen er
kandidat i #429.

**Målt i den delte basen 2026-10-29 (bare SELECT, kommentaren på #419):**
- Regel 1 treffer 100 forskrifter og instrukser og 6 991 noder i gjeldende versjoner, 6 981 etter unntaket. Tildelings- og
  finansieringsforskriften har til sammen 210 (juristens telling).
- Bom: 11 kapitler, om lag 700 noder, behandles fortsatt som normtekst. Det gjelder «Veiledende materiale» i BSL E (én med eId
  `kap-veieledning-…`), «gule sider» i BSL D 2-4 og nummererte kommentarkapitler i RPR og instrukser. Ingen kanter har hjemmel der.
- Forkastet: regel 2 (samme prefiks på underinndelinger lenger ned) merker bindende takstvilkår i logopedforskriften. Regel 3
  (kapitteltittel) merker veiledning av doktorgradskandidater, «Veiledningsplikten etter forvaltningsloven § 11» og bindende «Merknader» i
  vedlegg til EU-forordninger.

**Egenskap, ikke nodetype.** `rettskilde_noder.er_merknad` (bool). `node_type` er strukturen (kapittel, ledd, punkt …) og styrer treet,
AKN-en og setningsdelingen. Et merknadskapittel har samme struktur som resten av forskriften. Merkingen følger samme mønster som `opphevet`:
en bool satt ved import, som konverteringen filtrerer på. Tabellen for håndbokkommentarer ble vurdert og forkastet, fordi den er
forfatterens arbeidsflyt (status, festenivå).

**Hvor den håndheves:**
- *Import:* `RettskildeImportTjeneste.SettInnNoderOgReferanserAsync` setter egenskapen. Første import, ny versjon ved resynk og «konverter på
  nytt» går alle den veien, så merkingen overlever en ny import.
- *Eksisterende noder:* migrasjonen `MerknadsnoderMerkes` fyller tilbake med samme regel og unntak, frosset i `MerknadsnodeMigrering`. Den er
  idempotent og gjelder alle versjoner. I den delte basen blir det 9 833 noder, hvorav 6 981 i gjeldende versjoner. Det er simulert med
  SELECT 2026-10-30.
- *Konvertering:* `ByggGrunnlagAsync` tar dem ikke med, så verken mønster- eller KI-laget ser dem. Antallet står i `merknadsnoderUtelatt`.
- *Laster:* et utsagn med eId i en merknadsnode lastes ikke (`hjemmel_er_merknad`). Det gjelder for eksempel en lagret konvertering fra før
  merkingen. Rapporten teller nodene.
- *Skrivevei:* `StrukturkantTjeneste.OpprettAsync` avviser hjemmel i en merknadsnode, også for en manuell kant. `GodkjennAsync` nekter å
  godkjenne et forslag med slik hjemmel, og «godkjenn alle» hopper over dem.

**Avvisning av eksisterende forslag** (`MerknadshjemmelAvvisningTjeneste`, `POST /api/strukturkanter/merknadshjemmel/avvis?skriv=`):
- Gjelder `maskinelt_foreslatt` og `manuelt_foreslatt` med hjemmel i en merknadsnode. Hjemmelen finnes via `hjemmel_node_id`, eller via
  rettskilde og eId for eldre rader.
- Hver kant avvises gjennom `AvvisAsync` med begrunnelsen over og `system-merknadsnoder` som avviser. Raden står igjen som avvist (#374) og
  foreslås ikke på nytt.
- Godkjente og faglig vurderte kanter røres ikke, men telles i `ikkeBerort`.
- Uten `skriv` er det en tørrkjøring. En ny kjøring finner 0.
- Forventet i den delte basen: 52 forslag, alle `maskinelt_foreslatt`. Det er tildelingsforskriften 34, finansieringsforskriften 11 og
  foreldrebetalingsforskriften 7. Ingen er godkjent. Tallet er simulert med SELECT 2026-10-30 (tilbakefyllingens utvalg pluss avvisningens).
- Operasjonen kjøres av hovedøkten etter fletting og migrering, ikke fra grenen.

**Tolkningsargument i begrunnelsen: hvor det hører hjemme (ikke bygget).** Avgjørelse 1 tillater at en merknad siteres som tolkningsargument.
I dag finnes bare fritekstfeltet `begrunnelse` og kodelista `tolkningsargumenter` (ordlyd, kontekst_system, formal, forarbeider, praksis,
reelle_hensyn, antitetisk_analogisk, §4.6). Ingen av dem kan peke på en node. Skriveveien hindrer ikke at en merknad siteres i
`begrunnelse`, men konverteringen ser ikke merknadene, så ingen av lagene siterer dem i dag. Den naturlige plassen er en henvisning fra
analysen til tolkningskilden: rettskilde, eId og node, ved siden av `tolkningsargumenter`, på samme måte som `hjemmel_node_id` peker på
hjemmelen.
- Først må Johann avgjøre hvilket tolkningsargument en departementsmerknad er: `forarbeider` eller `praksis`.
- KI-laget kan da få merknaden til den aktuelle paragrafen som kontekst, merket som ikke-hjemmel.
- Dette er ikke bygget.

**Testene:** `MerknadsnoderTests` (Data, med ekte Lovdata-HTML for foreldrebetalings- og fusjonsforskriften) og
`StrukturkantEndepunktTests.Merknadshjemmel_…` (API).

### 5.15 Funn til vurdering (#429, PR 1 bygget 2026-10-30, PR 2 maskinregelen 2026-10-31, PR 3 justeringen 2026-11-04, PR 4 rettingene 2026-11-04)

[Ny, Johanns avgjørelser 2026-10-29 og 2026-10-30 i #429] Når lovteksten gjøres maskinlesbar, kommer det fram steder der rettskildene ikke
stemmer med seg selv eller med virkeligheten. Registeret samler dem som **funn til vurdering**: observasjoner med kilder, ikke påstander om
feil i loven. Kildefeil (#249) er noe annet: tekniske feil i Lovdata-kopien.

**Datamodellen** (`Funn.cs`, migrasjonen `FunnTilVurdering`):
- `funn`: kategori (`utgatt_aktor` | `mulig_motstrid` | `uklarhet_hull`) og undertype (`nedlagt_aktor`, `utgatt_navn`; `hull`,
  `upresis_henvisning`, `publiseringsfeil_kilde`), tittel, påstand (`beskrivelse`), vurdering, intern merknad (publiseres aldri),
  oppdagelseskilde, saken funnet kom fram i, og hvem og når for hver overgang. `ekstern_nokkel` er idempotensnøkkelen for seed og agenter.
- `funn_koblinger`: nøyaktig ett mål per rad — bestemmelse (ELI, eId, og oppslått rettskilde og node; NULL når den ikke er i korpuset,
  aldri nærmeste treff), aktør, navneform, etterfølgerkant, kildefeil eller ekstern lenke. Rollen bestemmer målet (CHECK).
- `funn_vurderingspunkter`: prøvd bortforklaring, delvurdering med sikkerhet (`hoy` … `lav`), eller ikke avgjort.

**Statusflyten:** `oppdaget` → `juristvurdert` → `godkjent_for_publisering`, eller `forklart_bort`.
- Juristvurdert krever vurderingen og minst én prøvd bortforklaring (Johanns terskel: juristen prøver først å forklare funnet bort).
  `vurdert_av_type` skiller menneske fra juristagenten. KI-vurderingen teller som juristvurdert og vises med eget merke (docs/09 §49).
- **Godkjent for publisering** kan bare settes av en publiseringsansvarlig: bruker-id-ene i `RegelIde:Funn:Publiseringsansvarlige`, tom
  som standard, slik at ingen kan publisere før Johann har satt sin egen id. Dette er kodebasens første tilgangssjekk. Testbrukermodus er
  ikke sikkerhet; den reelle sperren er at nettsiden bare endres når en PR flettes.
- Ved godkjenning fryses den offentlige representasjonen (`godkjent_innhold_json` med SHA-256). Eksporten leser bare øyeblikksbildet.
  Endres det offentlige innholdet etterpå, går funnet tilbake til juristvurdert. Funn som er forklart bort, publiseres ikke.
- **Premissporten** (§4.6, svakeste premiss): et funn om en utgått aktør kan bare godkjennes når navneformen og etterfølgerkanten er faglig
  vurdert (`faglig_vurdert` eller `godkjent`). En navneform uten godkjenning (NULL, fra før #385) regnes ikke som vurdert.
  [ENDRET, PR 2, Johanns avgjørelse 2026-10-31 (3): porten for etterfølger gjelder alle fire gruppene, også navneendring] Et funn uten
  etterfølgerkant slapp før gjennom med «etterfølger ukjent». Nå krever porten et vurderingspunkt (type `vurdering`) med overskriften
  «Etterfølger» som sier hvem som har oppgaven nå, eller at det er ukjent. Punktet står i etterfølgerlinjen i forhåndsvisningen og på
  nettsiden. Grunnen er juristmålingen: i gruppe A ser det ut som om oppgaven ligger hos aktøren under nytt navn, men den kan være flyttet
  (ekom: KDD → DFD).
- **Kilde endret:** Lovdata-resynken flagger funn som peker på en bestemmelse med ny tekst (`HjemmelEndretFlagg`, samme deltre-regel som
  strukturkantene). Et flagg, ikke en statusendring; ny juristvurdering nuller det.

**Nettsiden:** `GET /api/funn/publiserbare` → `nettside/tools/eksporter-data.ps1` (steg 7) → `nettside/data/funn/register.json` →
`nettside/funn/index.html`. `FunnRegisterJsonTests` sjekker at fila bare inneholder godkjente funn, med nøyaktig den godkjente teksten.

**Seed:** de fem funnene som står i #429 (`Seed/funn-429.json`, gated av `RegelIde:Funn:SeedVedOppstart`): funn 1 om klageinstansen for
barnehage (godkjent for publisering av Johann 2026-10-29), kontrollen for lærere (forklart bort), og tre kandidater som oppdaget
(overgangsregelen, den upresise henvisningen, Lovdatas «Merknader» i FOR-2008-01-09-50).

**Maskinregelen for utgåtte aktører** (PR 2, `UtgattAktorFunnregel`, `monster:utgatt-aktor`; Johanns avgjørelser 2026-10-30 og
2026-10-31):
- **Navnene:** navneformer (virksomhet, gjeldende, ikke avvist) som hører til en aktør med `livsstatus = 'nedlagt'` eller har grunnen
  `utgatt`, minst åtte tegn. Søket er per term: hele ordet med valgfri genitiv-s, store og små bokstaver skilles.
- **Hvor:** gjeldende primære rettskilder, i noder (ledd, punkt, avslutning) som ikke er opphevet og ikke er merknad (`er_merknad`, #419).
- **Utelatt, men telt:** organiseringsvedtak (disposisjonstypene i `Disposisjonstyper.Livslopstyper`; delegering og instruks er med, fordi
  det er der funnene står), rene endringsvedtak (`rent_endringsvedtak = true`) og tvetydige navn (en term som er navneform for mer enn én
  aktøridentitet, for eksempel «Kulturdepartementet»).
- **R1–R4** (`UtgattAktorRegler`, portert ordrett fra juristmålingens `regler.py`): endringsinstruks, identifikasjon av et datert dokument,
  opphevingsformel og «(tidligere) X». Et par foreslås ikke når alle forekomstene treffes av en regel. Avgrensningene er låst: R3 slår ikke
  til når termen er den som opphever («oppheves av X»), og R4 krever «tidligere» rett foran termen.
- **`rent_endringsvedtak` NULL er ukjent**, ikke «ikke rent». Funn i en kilde som endrer andre vedtak, foreslås, men påstanden sier det, og
  målvedtaket kobles på (rollen `malvedtak`) når kilden endrer nøyaktig ett dokument. Ellers står det at målvedtaket ikke er entydig.
- [Ny, #446 PR 2, prosjekteierens avgjørelse 2026-11-25 (A)] **Sitert endringstekst** (`rettskilde_noder.endringsrolle` = `sitert_tekst` eller
  `endringsinstruks`) leses ikke når kilden er i kraft (`ikraft_status` `ja` eller `utlopt`): navnet står i målvedtaket. Det gjelder også blandede
  og selvstendige kilder (juristrunden D10). Et rent vedtak med et mål utenfor korpus utelates ikke stille, men får premissmangelen «Mål utenfor
  korpus». Lagrede funn som nå utelates, forklares bort maskinelt. Se §5.22.
- **Ett funn per (rettskilde, aktør):** én `gjelder_bestemmelse` per node, forankret som en tagg med ELI, eId og `quote_exact` (ny kolonne
  på `funn_koblinger`), pluss berørt aktør, navneformene og etterfølgerkantene. Undertype `utgatt_navn` (gruppe A, aktøren lever) eller
  `nedlagt_aktor` (B dekket hovedetterfølger, C hovedetterfølger ukjent, D ingen etterfølger; `EtterfolgerHull`).
- **Lagring og idempotens:** status `oppdaget`, nøkkel `utgatt-aktor:<ELI>:<aktør-id>`. En ny kjøring gir 0 nye og gjenåpner ikke funn som
  er forklart bort. `POST /api/funn/maskinregel/utgatt-aktor` tørrkjører uten `?skriv=true`, med telling per gruppe og per regel.
- **Målt mot den delte basen 2026-10-31 (tørrkjøring, bare lesing):** 43 termer, 2 107 nodetreff, 773 (rettskilde, term) som i fase 1,
  767 (rettskilde, aktør). R1–R4 tar bort 68 par (69 på (rettskilde, term), samme 69 som juristens simulering). **699 foreslås:** A 390,
  B 160, C 90, D 59. 165 står i endringsvedtak, 111 med entydig målvedtak.
- **Ikke gjort:** presisjonen skal måles på nytt (om lag 20 par, også aktører som ikke er departementer) før maskinfunn går videre fra
  «oppdaget». Statsrådsembeter og organiseringsvedtak som har uttømt virkningen er #438.
  [Merknad, PR 3] Målt 2026-11-02 (måling 2): 0,25 (0,11–0,47) på 20 lastede funn. Det ga PR 3 under.

**Justeringen av maskinregelen** (PR 3, Johanns avgjørelser 2026-11-02 etter måling 2; `UtgattAktorRegler`, `Opphevingskontroll`):
- **Nye tekstregler, teller men foreslår ikke** (portert ordrett fra juristens `regler_b.py`):
  - R2b: «X har ‹dato› bestemt/vedtatt/fastsatt/besluttet», bare når termen står én gang i noden (N19, Johann ga juristen rett).
  - R5: endringsingress, «I vedtak … gjøres følgende endring(er):» med termen i det som siteres.
  - R6: overgangsregel, med termen, en etterfølger fra modellen (i gruppe A aktøren selv) og et overføringsverb i samme setning.
  - R7: duplikat. Noden står ordrett i målvedtaket, målvedtakets `sist_endret_ved` peker på rettskilden, og målvedtaket har eget funn for
    samme aktør. Uten kravet om `sist_endret_ved` ville det levende vedtaket FOR-2019-11-08-1491 blitt holdt tilbake.
  - Rettinger i R3: «av Xs» er genitiv, ikke agent. Setningen deles ikke ved «2. august» (stor bokstav kreves etter skilletegnet). R1 er
    ikke endret.
- **R8, kilden er opphevet av en annen gjeldende primærkilde:** kilden står i den opphevendes «Endrer»-felt, og en setning der sier
  «oppheves/avløser/erstatter/Oppheving av» med kildens dato og nummer (juristens `r8_verifiser.py`). Kilden går til kildefeilkøen (type
  `opphevet_av_annen_kilde`, mekanisme `monster:utgatt-aktor`, én rad per kilde) og gir ingen funn.
  - [LÅST] Delvise opphevinger holdes utenfor: en del foran målet («kapitel VII i forskrift …», «I av kgl.res. …»), rett etter «oppheves»
    eller rett etter nummeret.
  - Sentrale forskrifter (SF) og lover (NL) holdes også utenfor. Lovdata vedlikeholder statusen deres, og alle tre SF-treffene var delvise.
- **R9, hjemmelsloven er opphevet av en gjeldende lov i korpus:** hjemmelen leses fra Lovdatas hjemmelsfelt og fra «lov ‹dato› nr. N» i
  funnets egne noder. Funnet **foreslås med en synlig premissmangel**, «Hjemmelsloven kan være opphevet …», også mens det er oppdaget. Det går
  ikke til kildefeilkøen.
  - Valgt etter juristens begrunnelse (N10, N12, N16, N18): om vedtaket overlever, avgjøres av overgangsregler i den nye loven (for
    eksempel havne- og farvannsloven § 53 første ledd). Det er et rettslig spørsmål, ikke en feil i Lovdata-kopien.
  - Mangelen nevner en mulig videreføringsregel når den finnes. Juristen lukker den med vurderingspunktet «Hjemmel».
- **Målvedtaket:** `rettskilde_endringer` har ingen kolonne som skiller endring fra oppheving. Når rettskildens egen tekst opphever hele
  målvedtaket, står «oppheves av rettskilden». Ellers står «endring eller oppheving», aldri bare «endres».
- **Etterfølgerkjeden:** hintet følger kantene til levende aktører. Det sier fra når en etterfølger selv er nedlagt («… fører videre til
  …»), og når kjeden ender i en nedlagt aktør uten etterfølger.
  - En aktør med livsstatus NULL og en avvikler-kant regnes ikke som levende.
  - Alle kantene i kjeden kobles på funnet, så premissporten krever hver av dem vurdert (svakeste premiss). Forslag leses som før.
    [ENDRET, PR 4, Johanns avgjørelse 2026-11-04 (3)] Gjelder nå bare kantene på den direkte veien. Se PR 4 under.
  - Lovdatas `ansvarlig_departement` står ved siden av hintet som sekundær kilde, med utgåtte navn merket.
- **Lastede funn som holdes tilbake** (R1–R8, status `oppdaget`) settes til `forklart_bort` av `FunnTjeneste.ForklarBortMaskineltAsync`:
  - `vurdert_av_type = 'maskinregel'` (ny verdi i CHECK-en, migrasjonen `FunnVurdertAvMaskinregel`);
  - `forklart_bort_av = 'monster:utgatt-aktor'`, og den som kjørte regelen, står i proveniensen;
  - begrunnelsen har regelen og beviset (eId, opphevende kilde, kildefeil-id).

  Et juristvurdert funn røres ikke, men telles. Ingenting slettes, og en ny kjøring gjenåpner ingenting.
- **Endepunktet** tørrkjører som før. `perGruppe` og `perRegel` skiller gjenværende, holdt tilbake, kildefeil, premissmangel og forklart
  bort. `?oppfrisk=true` (med `skriv`) skriver påstanden på nytt for lastede funn som er oppdaget og ikke rørt av et menneske. Uten den
  beholder de 625 lastede funnene hintet fra PR 2.
- **Tørrkjørt mot den delte basen 2026-11-04 (bare lesing):**
  - Grunnlaget: 767 par. 48 etterfølgerkanter, de 8 manuelt foreslåtte fra #397 medregnet.
  - Holdt tilbake: 142, før 68.
  - Til kildefeilkøen: 47 kilder (48 par).
  - Forklares bort: 74 lastede funn.
  - **Gjenværende: 625** (A 355, B 140, C 107, D 23). 97 av dem har premissmangel R9.
  - Alle 20 parene i måling 2 får utfallet juristen forventet, og alle fem ekte funn foreslås fortsatt.
- **Kaldsjekk mot en kopi av den delte basen** (`regelide_funn429c`, slettet etterpå), 2026-11-04:
  - Tørrkjøringen ga de samme tallene.
  - `?skriv=true` ga 47 kildefeil og 74 funn forklart bort av maskinregelen, og ingen nye funn.
  - En ny kjøring ga 0 nye, 0 kildefeil og 0 forklart bort, og ingenting ble gjenåpnet.
  - `?oppfrisk=true` skrev 625 påstander på nytt.
  - I lista sto 97 merker «Hjemmelsloven kan være opphevet» og 74 merker «Forklart bort av maskinregel».

**Små rettinger og to modellvalg** (PR 4, Johanns avgjørelser 2026-11-04 etter måling 3; ingen ny bred regelrunde):
- **(1a) Delvise opphevinger er en hviteliste** (`Opphevingskontroll.Delvis`). Svartelisten slapp gjennom «… nr. 33, oppheves for så
  vidt gjelder vedtaket del I …» (FOR-2022-10-21-1777) og «… 21. desember 1990 nr. 1017 pkt. II» (FOR-2005-04-29-378). Nå er en oppheving
  hel bare når det som står rett etter målets nummer, og rett etter verbet når verbet står etter målet, er på en liste over former som ikke
  avgrenser: slutten på setningen, en liste («og», «samt», komma og et nytt dokument), tittelen («om», «for», «hvor», tankestrek), og når
  opphevingen virker («med virkning fra», «fra», «ved ikraftsetting»). Alt annet er delvis. «for så vidt» er alltid delvis, og «pkt.» står i
  de gamle formene. Tittelen på målet leses ikke, fordi den har paragrafer og ledd i nesten alle hele opphevinger.
- **(1b) Videreføringen** (R9-hintet) godtar også «med hjemmel i» og «(skal) fortsatt gjelde» (ekomloven 2024 § 18-2 første ledd, M05).
- **(1c) Opphevingsformelen i noden over** (`UtgattAktorRegler.Opphevingsformel`: «oppheves:», «oppheves følgende delegeringer:», «Fra
  samme tid oppheves følgende lover:») leses av R3 (forelderen til noden med termen, M20) og av R9 (barnet leses med forelderens tekst
  foran, M16). R8 bruker den ikke: avgjørelsen gjaldt R3 og R9. [ENDRET, prosjekteierens avgjørelse 2026-11-24] R8 leser den også, se
  merknaden om #472 PR 3 under.
- **(2) Avgiverformel som undertype** (`avgiverformel`, ny verdi i `ck_funn_undertype`): navnet står bare i avgiverformelen — «Xs
  myndighet … delegeres», «X delegerer/gir med dette/herved», «X har (med dette) delegert», «X fatter … følgende vedtak», med termen én
  gang i noden. Alle forekomstene som ikke treffes av en annen regel, må være avgiverformel. Funnet holdes ikke tilbake (juristens presedens
  A09: ekte, lav prioritet), påstanden sier det, og `GET /api/funn` sorterer det sist. Kravet om at termen er lik Lovdatas «fastsatt av» er
  ikke med, fordi feltet er avkortet for M10 («Barne-»).
- **(3) Kjedeviften begrenses.** [Fraviker PR 3 over: «alle kantene i kjeden kobles på»] Kjeden følges bare gjennom de direkte kantene og
  videre der en nedlagt etterfølger har nøyaktig én etterfølgerkant. Ved en forgrening stopper den: grenen nevnes («Etter X forgrener
  kjeden seg til A og B …»), men følges ikke, og kantene i den kobles ikke på. Gir hele kjeden mer enn tre levende aktører, står bare
  antallet («forgrener seg til N levende aktører»). **Begrunnelse:** i måling 3 (M17) viftet Sosial- og helsedepartementet ut til 8
  departementer over 19 kanter. Hintet ledet ingen steder, og premissporten krevde 19 kantvurderinger for ett funn, mens en jurist bare kan
  ta stilling til den direkte veien. Svakeste premiss (§4.6) gjelder fortsatt for kantene som kobles på: premissporten krever dem vurdert,
  men ikke mer enn kantene på den direkte veien. En forgrenet kjede sier ikke hvem som har oppgaven, så juristen må uansett vurdere det.
- **(4) Skriveveier for menneskelig overstyring:**
  - `POST /api/funn/{id}/gjenapne` (begrunnelse): forklart bort → oppdaget, bare for rollen Jurist eller publiseringsansvarlige. Nye
    kolonner `gjenapnet_av`, `gjenapnet_tidspunkt`, `gjenapnet_begrunnelse` (CHECK `ck_funn_gjenapnet`, migrasjonen
    `FunnGjenapningOgKildefeilAvvist`). Begrunnelsen for at funnet var forklart bort, flyttes til proveniensen. Et gjenåpnet funn regnes som
    menneskelig vurdert: maskinregelen forklarer det ikke bort igjen, og det telles i `holdtTilbakeMenGjenapnet`.
  - `POST /api/kildefeil/{id}/avvis` (begrunnelse): ny status `Avvist` med `status_endret_av`, `status_endret_tidspunkt` og
    `statusbegrunnelse` (CHECK `ck_kildefeil_avvist`), samme tilgang. Raden slettes ikke og opprettes ikke på nytt. Maskinregelen behandler
    kilden som ikke opphevet (R8 overstyres, matchet på ELI) og teller det i `r8OverstyrtAvAvvistKildefeil`.
- **Tørrkjørt 2026-11-04 (bare lesing).** Den delte basen mangler migrasjonen, så den nye koden er tørrkjørt mot en kopi av den
  (`regelide_funn429d`, samme tall for funn, kildefeil og kanter). Den gamle koden er tørrkjørt mot den delte basen.
  - Gjenværende: 625 → **623**. Holdt tilbake: 142 → 144. R3: 27 → 31 par (formelen i forelderen; 3 lastede funn forklares bort: M20
    med to par og FOR-1999-07-01-791 § 8).
  - Kildefeil (R8): 47 → **46** kilder. 1990-12-21-1017 er ikke lenger R8.
  - **2020-01-10-33 forblir R8, med et nytt bevis:** SF/forskrift/2024-02-02-171 kap. II opphever hele vedtaket («Fra samme dato oppheves
    kongelig resolusjon 10. januar 2020 nr. 33 om delegering av myndighet etter postloven.»). Juristen i måling 3 så bare den delvise
    opphevingen i FOR-2022-10-21-1777. Funnet F06 og kildefeilen 77f58173 er derfor riktige i resultat, men har galt bevis.
  - R9: 97 → **104** funn med premissmangel (formelen i forelderen, for eksempel LOV-2016-08-12-77 § 87 og LOV-2022-03-18-12 § 38).
    M16 er fortsatt ikke med: Lovdatas «Endrer»-felt for deltakerloven 1999 viser bare loven fra 1917, ikke loven fra 1972.
  - Avgiverformel: **23** gjenværende funn har undertypen (30 har minst én slik forekomst).
  - Kjedeviften: 122 funn har en kjede som forgrener seg. Etterfølgerkanter koblet på de gjenværende funnene: 1 986 → **648**, flest per
    funn 24 → 4.
  - 144 lastede funn får ny påstand eller undertype ved `?oppfrisk=true`.
- **Kaldsjekk mot kopien** (`regelide_funn429d`, API på 5387, slettet etterpå), 2026-11-04:
  - Tørrkjøringen ga de samme tallene som over.
  - Saksbehandler fikk 403 på gjenåpning og avvisning. Juristen gjenåpnet F06 i kopien. Neste tørrkjøring holdt paret tilbake (R8), men
    forklarte det ikke bort (`holdtTilbakeMenGjenapnet` 1).
  - Etter at juristen avviste 77f58173 og 43d70df4, ble R8 overstyrt for 2020-01-10-33. Kildefeilkøen gikk til 45 kilder, gjenværende til
    624, og ingen kildefeil ble opprettet på nytt.
  - `?skriv=true&oppfrisk=true` forklarte bort 3 funn og frisket opp 144. En ny kjøring ga 0 nye, 0 forklart bort og 0 kildefeil.
  - I lista (`/funn`) sto de 23 funnene med «Utgått aktør: bare i avgiverformelen» sist. Detaljsiden for F06 viste «Gjenåpnet» uten
    maskinregelmerket, og kildefeillista viste «Avvist av Kari Jurist …».

**[Merknad, #472 PR 3, 2026-11-24] Den delte tekstlesingen fra hjemmelsstatusen** (Johanns avgjørelse 2026-11-18 (4), se §5.20 «Tekstlesingen
er delt»). R8, R9 og målvedtaket leser nå teksten som hjemmelsstatusen: passiv, «til» etter nummeret, hele noden når tittelen har punktum,
vakten (utvidet med lister og identifikasjon), lov uten nummer og videreføringsformene V1–V4. Kaldkjørt i kopien `regelide_472pr3` (laget med
`pg_dump` av den delte basen, slettet etterpå), før og etter, 699 maskinfunn (622 oppdaget og 77 forklart bort i kopien):
- **Svar:** ingen endret. Gjenværende 623, holdt tilbake 144, kildefeil 46 kilder med samme bevis og sitat som før. Ingen nye funn, ingen faller
  bort, ingen gjenåpnes og ingen nye forklares bort. Uten utvidelsen av vakten ville 8 kilder falt ut av kildefeilkøen (se §5.20).
- **Premiss (R9):** 16 funn har en endret premissmangel, alle oppdaget. R9 går fra 104 til 106 funn.
  - 3 funn får en ny premissmangel fordi R9 nå leser en lov uten nummer: skifteloven 1930 er opphevet av LOV-2019-06-14-21 § 179 andre ledd
    («Fra den tid loven trer i kraft, oppheves lov 21. februar 1930 om skifte og lov 3. mars 1972 nr. 5 om arv m.m.»). Funnene er i
    DEL/forskrift/1990-11-02-883, DEL/forskrift/1993-12-10-1120 og INS/forskrift/1984-12-10-3584 (som hadde R9 fra før, for folkeregisterloven
    1970).
  - 13 funn får vist en videreføring der det før ikke sto noen: straffeloven 1902 i 7 funn (V4, LOV-2005-05-20-28 § 411 første ledd: «Forskrifter
    gitt i medhold av straffeloven 1902 gjelder også etter at loven her har trådt i kraft.», for eksempel DEL/forskrift/1994-12-01-1066),
    oppdrettsloven 1985 i 2 funn (V2, LOV-2005-06-17-79 § 33 første ledd: «… gitt i medhold av lov 14. juni 1985 nr. 68 … videreføres.»),
    pengespilloven 1992 i 2 funn (V3, LOV-2022-03-18-12 § 38 andre ledd: «Forskrifter fastsatt med hjemmel i lovene nevnt i første ledd gjelder
    også …») og kommunehelsetjenesteloven 1982 og sosialtjenesteloven 1991 i 2 funn (V3, LOV-2011-06-24-30 § 13-2 første ledd: «… gitt med
    hjemmel i lov som oppheves eller endres når loven her trer i kraft, gjelder også …»).
  - Premissmanglene regnes ut når funnet leses (`FunnTjeneste.PremissmanglerForAsync`). De 16 endringene vises derfor i den delte basen straks
    koden er flettet, uten en ny kjøring.
- **Sitat i påstanden (målvedtaket):** 2 funn får ny påstand ved `?skriv=true&oppfrisk=true`:
  - FOR-2015-12-11-1667: «Rettskilden opphever …» blir «endrer eller opphever … ikke avklart». Setningen opphever bare en del av målvedtaket
    («Andre ledd siste strekpunkt i delegeringsbeslutning av 1. april 2002 nr. 1090 …»), og vakten avviser den nå.
  - FOR-2017-03-10-313: «endrer eller opphever» blir «Rettskilden opphever …» (punkt 11, nynorsk passiv: «Vedtak 19. april 2007 nr. 422 om
    delegering av mynde til statsforvaltarene etter inndelingslova blir oppheva.»).
- **Skrivekjøring i kopien:** `?skriv=true&oppfrisk=true` ga 0 nye, 0 kildefeil, 0 forklart bort og 2 oppfrisket. En ny kjøring ga 0 på alt.
  I appen (web 5473 mot API 5487) viste FOR-1990-11-02-883 den nye premissmangelen og vurderingspunktet «Hjemmel».
- **Ikke endret i PR 3:** R8 leste fortsatt ikke formelen i foreldrenoden. Med den ville to kilder til gått til kildefeilkøen
  (LTI/forskrift/2001-12-21-1708 med 3 funn og LTI/forskrift/2013-02-01-134 med 1 funn).

**[ENDRET, prosjekteierens avgjørelse 2026-11-24] R8 leser opphevingsformelen i noden over.** Fraviker #429 PR 4 (1c), der avgjørelsen gjaldt
bare R3 og R9. Nå leser R8 teksten som R3, R9 og hjemmelsstatusen: et barn under «oppheves:», «Følgende delegeringsvedtak oppheves:» og lignende
leses med forelderens tekst foran (`Hjemmelstekstlesing.MedForelderformel`). Begrunnelse: teksten er entydig, og R8 gir da samme svar som
hjemmelsstatusen på samme tekst. Målvedtaket leser fortsatt bare nodenes egen tekst. Kaldkjørt i kopien `regelide_r8` (slettet etterpå):
- Bare de to kildene endres. 4 funn går fra «foreslått» til kildefeil, og ingen andre funn endrer svar, bevis eller premissmangel:
  - LTI/forskrift/2001-12-21-1708 (3 funn: Helsedepartementet, Sosial- og helsedepartementet, Sosialdepartementet), opphevet av
    FOR-2010-03-18-425 kap. II andre ledd punkt 1: «Fra samme tid oppheves: Vedtak 21. desember 2001 nr. 1708 om delegering av myndighet til
    Sosial- og helsedirektoratet»;
  - LTI/forskrift/2013-02-01-134 (1 funn: Arbeids- og inkluderingsdepartementet), opphevet av FOR-2023-06-20-996 punkt 11 nr. 5: «Følgende
    delegeringsvedtak oppheves: kgl.res. 1. februar 2013 nr. 134 om delegering av myndighet etter lov om petroleumsvirksomhet § 9-3 …».
- Tall: gjenværende 623 → 619, holdt tilbake 144 → 148, kildefeil 46 → 48 kilder. R9 er uendret (106).
- `?skriv=true` ga 2 nye kildefeil og 4 funn forklart bort av maskinregelen. En ny kjøring ga 0 på alt.

**[ENDRET, #502, prosjekteierens avgjørelse 2026-11-27] Flere former for hel oppheving.** Hvitelisten fra #429 PR 4 (1a) leste åtte hele
opphevinger av LTI-vedtak som delvise (§5.21, «LTI»). Tre former er lagt til (`Opphevingskontroll.EtterMalet`, `EtterVerbet`). Testene står i
`R8FlereFormerTests`, én per form og én per avvisning.
- **«av» + det som delegeres, rett etter nummeret:** «Delegering 29. juni 2001 nr. 721 av myndighet til Forsvarsdepartementet …», «… nr. 1192 av
  departementets myndighet …», «… nr. 1093 av utøvelsen av …». Bare myndighet, mynde, kompetanse, fullmakt og utøvelse, også med en eier foran.
- **Utstederen etter «fra»:** «Samtidig oppheves instruks 18. mars 2017 nr. 357 fra Mattilsynet …». Bare et navn med stor bokstav, så «fra og med § 3»
  er fortsatt delvis.
- **En dato rett etter verbet**, når setningen slutter der: «… oppheves 1. januar 2019.» Datoen må være passert. En dato som ikke er passert, gir
  ingen hel oppheving («oppheves 31. desember 2026», SF/forskrift/2026-03-23-454 § 25). En dato som følges av noe annet («oppheves 1. januar 2006
  med virkning for regnskapsår påbegynt …»), er fortsatt delvis.

Datoen var det eneste som stoppet noen feil lesinger før. Derfor er vakten (`Hjemmelstekstlesing.MalErObjekt`) og lesingen strammet inn samtidig:
- det som oppheves, er gitt i medhold av målet («Tillatelser gitt med hjemmel i forskrift …», «forskrifter gitt i medhold av lov …»): `tillatelse`,
  `løyve`, `konsesjon`, `hjemmel` og `medhold` står nå blant ordene for et annet dokument;
- regler «i» målet («Reglane om røyrleggjarfaget i lov 19. juni 1970 nr. 59 …», `DelIMalet`). «regler» som dokumenttype («oppheves regler 6. januar
  1995 nr. 18 om …») godtas fortsatt;
- en annen setning i samme tekst avgrenser opphevingen («Delegeringen oppheves for saker der stevning er inngitt etter 31. desember 2016.»,
  `Hjemmelstekstlesing.Begrenset`). [LÅST] «Opphevelsen gis virkning for …» (arveavgiftsloven, M04 og M06) er ikke med. Den hører til #503.

**Sveipet** (alle par av node og mål i gjeldende primærkilder, 4 357, i kopien `regelide_502`, lest før og etter): 56 går fra avvist til godtatt, 9
fra godtatt til avvist (alle var feil godtatt før), og 11 fra avvist til avvist av vakten. Alle er lest. Ingen setning som ble avvist før, er
godtatt ved en feil. Lista står i `data/fasit/strukturmodell/juristrunde-472/maling-4/502/r8-setninger.tsv`. Regelversjonen for hjemmelsstatusen er
`502-2026-11-27`.

**Kaldkjørt i kopien** (`regelide_502`, pg_dump av den delte basen, API på 5387, 2026-11-27): hjemmelsstatus, «Hjemmel opphevet» og «Utgått aktør»
med `?skriv=true&oppfrisk=true`, og en ny kjøring.

| | Før (master) | Etter (#502) |
|---|---|---|
| Hjemmelsrader med endret status | — | 2: privatskulelova 1985 ukjent → opphevet (E2), skiltforskriftene 1980 ukjent → erstattet (E1) |
| #472, oppdaget | 404 | **397**: 8 forklart bort (forskriften selv opphevet, R8), 1 nytt (SF/forskrift/2003-02-13-224, privatskulelova) |
| #472, forskriften selv opphevet (R8) | 24 | 32 |
| #429, oppdaget | 592 | **591**: 1 forklart bort (LTI/forskrift/2014-09-11-1192) |
| #429, kildefeil (R8) | 48 kilder | 49 |
| Ny kjøring | — | 0 endrede statuser, 0 nye, 0 forklares bort, 0 kildefeil |

De åtte er nøyaktig de åtte fra §5.21: LTI/forskrift/2001-06-29-721, 2003-06-27-802, 2004-02-12-1221, 2003-07-04-900, 2005-09-26-1093,
2014-09-11-1192, 2017-03-18-357 og 2018-04-16-852.

**Målt 2026-11-27 (måling 4 del 1, to runder, i kopien).** 11 endrede utfall og 11 kontrollsetninger fra sveipet. Presisjon **1,00 (0,85–1,00)**,
21/21 og én usikker (E11, «erstattet» bygger på den eldre tildelingsregelen, ikke på #502). Ingen uenighet står igjen. Oppfølging som ikke er bygget:
datosjekken bør gi «ikke i kraft ennå» og også gjelde «fra ‹dato›», og kjøredatoen må oppgis i målinger; beviset for «erstattet» (E11); passiv form
med tittel gir ikke E1; dokumenter uten nummer i lister. Filene står i `data/fasit/strukturmodell/juristrunde-472/maling-4/502/`.

**[ENDRET, prosjekteierens avgjørelse 2026-12-08] Den passive formelen i noden over.** `UtgattAktorRegler.Opphevingsformel` leser også «blir/vert …
opphevet/oppheva/opphevd:» til slutt i noden: «Frå same tid blir desse forskriftene og delegeringane oppheva:» (oreigningsforskrifta § 10 andre
ledd), «Samtidig blir følgende forskrifter opphevet:». «er opphevet:» og «ble opphevet:» er ikke med; de forteller, men opphever ikke. Den delte
lesingen (`Hjemmelstekstlesing.UtvidetOpphevingssetning`) skriver formelen om til «oppheves:» bare når det mellom verbene er en liste av hele
dokumenter («desse forskriftene og delegeringane», «følgjande vedtak»). Sju noder i korpuset har formen. Uten rettingen sto kgl.res. 2003 nr. 348 og
794 etter oreigningslova som gjeldende uten at R8 så det (§5.23.3, docs/37 §9). Testene står i `FdbOppfolgingTests`.
- **Virkning, målt i kopien `regelide_fdbopp`** (tørrkjøring med koden på master og på grenen, samme kopi, rad for rad):
  - hjemmelsstatus (`lovtidend=false`): 5 rader går fra ukjent til opphevet (E2), ingen andre. Fire har hjemmel i folketrygdloven 1966, som
    folketrygdloven 1997 § 26-1 andre ledd opphever («Fra samme dato blir følgende lover opphevet:»), og én i sykehusloven 1969, som
    spesialisthelsetjenesteloven § 8-2 andre ledd opphever;
  - «Utgått aktør» (#429): 4 par går fra foreslått til holdt tilbake (R3, navnet står i et vedtak lista opphever): DEL/forskrift/2011-02-11-137,
    SF/forskrift/2006-07-03-881, SF/forskrift/2013-03-01-246 og oreigningsforskrifta (Nærings- og handelsdepartementet i punkt 17). De fire lastede
    funnene forklares bort ved neste skrivekjøring. R8 i #429 er uendret (52 kilder), fordi de to vedtakene ikke har funn.

**Ikke i PR 1:** statsrådsembeter og organiseringsvedtak som har uttømt virkningen (#438).

### 5.16 Aktørkøen: ruting, gruppering og hjemmelforslag (#440 PR 1, bygget 2026-10-31)

**Hvorfor.** Johann 2026-10-30: «gjentagelsen skjer vel på forslagsidene … altså før aktøren er opprettet». De ventende navnekandidatene var
én rad per forekomst, og det samme navnet måtte godkjennes på fem steder. Aktørkøen viser hvert ukjent navn én gang. PR 1 er bare lesing.

**Rutingen** (`Aktorkoregler.Ruter`, ren funksjon) gir hver ventende kandidat nøyaktig én rute, prøvd i rekkefølge:
1. likt ord (trimmet, mellomrom slått sammen, uten forskjell på store og små bokstaver) som en **generisk navneform** (§5.7; standardregelen
   §5.10 står i svaret);
2. likt ord som en **aktørs navneform eller registernavn** (ikke avviste navneformer; ikke aktører som er erstattet som duplikat);
3. likt ord som en **kjent klasse, rolle, område eller gruppe** som gjelder i rettskilden (et lovspesifikt begrep bare i loven og i
   rettskilder med hjemmel i den, samme regel som aktørsveipet);
4. en **bøyningsform** av et ord i 1–3, i samme rekkefølge: ett suffiks fra den lukkede lista (-ene, -ane, -ens, -ets, -en, -et, -er, -ar,
   -ne, -a, -e, -n, -r, -t, -s), og det korteste ordet har minst fire tegn. **En bøyningsform arver aldri regelen eller bindingen** til ordet
   den ligner («et departement» er ikke «departementet»);
5. ellers **aktørkøen**.

Treffene regnes ut ved lesing. Ingenting flyttes (Johanns avgjørelse).

**Grupperingen** (`Aktorkoregler.Grupper`): samme ord (regel 1) og bøyning med like forledd (regel 2) slås sammen automatisk, og regelen står
på varianten. Genitivforledd (regel 3, «barnehagens foreldreråd» mot «foreldrerådet») er bare forslag: «domstolens leder» slås aldri
sammen med «leder». Resultatet avhenger ikke av rekkefølgen på inndataene.

**[Ny, Johanns avgjørelse 2026-11-05] Forleddssperren gjelder også i grupperingen** (`Aktorkoregler.SperretFrase`), med samme frase og samme lukkede liste som hjemmelregelen (punkt 3 i §5.16.1): står en forekomst som kjernen i et ledd etter «skal … ha et» eller «det skal være», og står et annet ord enn et tall- eller mengdeord foran den, grupperes forekomsten som hele frasen. «samarbeidsutvalg» i bhl. § 5 første ledd («det skal være felles samarbeidsutvalg») blir dermed navnet «felles samarbeidsutvalg», ikke en bøyning av «samarbeidsutvalget», og får heller ikke genitivforslag. Andre steder vet regelen ikke hvor frasen begynner, og da gjettes det ikke. [ENDRET, #456] Rutingen var uendret i #440 (den leste bare forekomstens tekst); nå bruker den samme sperre, se under. **Målt mot den delte basen 2026-11-05 (bare lesing):** 192 → 193 navn; den eneste endringen er at «samarbeidsutvalget» går fra 3 til 2 forekomster og «felles samarbeidsutvalg» står for seg med 1. Navn med hjemmelforslag: 7 → 8, fordi det nye navnet får forslaget bhl. § 5 første ledd (tekstfunn). «samarbeidsutvalget» beholder § 4 første ledd, og sperren i § 5 vises der som før.

**[Ny, #456, Johanns klarsignal 2026-11-05] Forleddssperren gjelder også i rutingen.** Køen setter frasen (`Aktorkoregler.MedForleddssperre`, som bruker `SperretFrase`; ingen ny frasedeling) på alle ventende forekomster *før* rutingen, og rutingen leser frasen (`Aktorkoregler.Ruter` med forekomsten). En forekomst der et annet ord enn et tall- eller mengdeord står foran navnet i en lest frase, rutes derfor som hele frasen. «felles samarbeidsutvalg» er ikke en bøyningsform av «samarbeidsutvalget» (frasen har et ord mer), og blir i køen som eget navn også når «samarbeidsutvalget» er godkjent som aktør eller klasse. Før ville forekomsten i bhl. § 5 gått til ruten «bøyningsform» og ut av køen. Sperren gjelder alle fire reglene, ikke bare bøyningsformen: en sperret forekomst er et annet navn og er heller ikke «likt ord» med det kjente ordet, som i hjemmelregelen. Blir frasen selv kjent, treffer regel 1–4 den som før (bøyning med like forledd), og forekomsten går ut av køen. Vakten er den samme: frasen settes bare når nodeteksten fortsatt har navnet på posisjonen sveipet fant. **Sveipene** (navnekandidatsveipet, aktørsveipet, KI-oppdagelsen) ruter fortsatt på teksten alene og har ikke sperren. **Målt mot den delte basen 2026-11-05 (bare lesing, API på 5387), før og etter:** uendret, fordi «samarbeidsutvalget» ennå ikke er kjent: 1 211 ventende = generisk ord 387 + kjent aktør 233 + kjent klasse/rolle/område 75 + bøyningsform 123 + aktørkøen 393; 193 navn (47 med mer enn én forekomst, 208 ord, 11 genitivforslag); 8 navn med hjemmelforslag. Ingen ventende forekomst utenfor køen har en sperret frase. «felles samarbeidsutvalg» står med 1 forekomst (bhl. § 5 første ledd, forslaget tekstfunn), «samarbeidsutvalget» med 2. Hva som skjer når «samarbeidsutvalget» godkjennes, er testet uten database (`AktorkoreglerTests`), ikke målt i basen.

**Hjemmelforslaget** (`Aktorkoregler.FinnHjemmelforslag`) bygger på opprettelsesuttrykk i rettskildene der navnet står. Merknader og
veiledning (§5.14) er aldri med. Finnes det ingen bestemmelse, vises hullet. [ERSTATTET i PR 2, se under] I PR 1 var uttrykkene «skal … ha
et/en/ei» (navnet hvor som helst etter), «opprettes», «oppnevner» og «etableres» (navnet hvor som helst i setningen). Juristrunde-440 fant at
6 av 24 forslag holdt, og to av dem traff tilfeldig.

#### 5.16.1 Skrivingen (#440 PR 2, bygget 2026-11-05)

**Den presiserte hjemmelregelen** (juristrunde-440, `data/fasit/strukturmodell/juristrunde-440/sammendrag.md`, juristen og modellereren
enige etter runde 2), `Aktorkoregler.FinnHjemmeltreff`:
1. Uttrykkene er **«skal … ha et/en/ei/ett (eller flere)»** (høyst seks ord mellom «skal» og «ha») og **«det skal være (et) …» / «skal det …
   være (et) …»**. Artikkelen er valgfri bare ved «være»: «skal ha» uten artikkel ga fire falske forslag for «medlemmer».
2. Navnet (samme ord eller en bøyningsform) må være **kjernen i nominalfrasen** uttrykket styrer. Frasen går fram til første preposisjon
   (lukket liste), «som», «at», «enn», «å» eller et skilletegn. Den deles i ledd ved «og»/«eller» med valgfri ny artikkel, og et ledd har
   høyst tre ord. Kjernen er de siste ordene i leddet.
3. **Forleddssperren:** ord foran kjernen må være tall- eller mengdeord (`TillatteForledd`, lukket liste: «nitten andre dommere»). Alt annet
   sperrer: «felles forliksråd» og «felles samarbeidsutvalg» er andre organer. Et sperret treff er ikke forslag, men vises som metatekst.
4. **Oppnevning, valg, utnevnelse og tilsetting gir aldri forslag**, og «oppnevner», «opprettes» og «etableres» med navnet hvor som helst er
   tatt ut. KONTROLLER-mønstrene («det opprettes/etableres/nedsettes et X», «skal/kan opprette et X», «ledes av et X») er ikke med før de er
   målt.
5. **Kunnskapsstatus:** tekstfunn når kjernen står ordrett som en variant, ellers normalisering. Opprettelsen står i teksten i begge tilfeller.
   Lovbestemt i en annen lov og vedtekter søkes ikke.

**Målt** på de 24 forslagene fra juristrunden (`AktorkoHjemmelregelJuristrundeTests`) og i en kopi av den delte basen 2026-11-05: **8 treff**.
Forleddssperren stopper ett (bhl. § 5, «det skal være felles samarbeidsutvalg»), så **7 blir forslag, og 5 er riktige** (foreldrerådet bhl.
§ 4, styrer i forskrift om pedagogisk bemanning § 4, samarbeidsutvalget bhl. § 4, førstelagmannen dl. § 10, forliksrådet dl. § 27 første
ledd). De 2 gale skyldes grupperingen og aktørstatus (direktøren dl. § 9, Dommere dl. § 3). Juristens «8 forslag» teller med treffet sperren
stopper. Over hele køen gir regelen de samme 7 og ingen andre.

**Johanns avgjørelser 2026-11-01 om skjermen:** «Hjemmel for aktøren mangler» beholdes (låst tekst, #441), med metateksten «ikke funnet av
regelen; andre lover og vedtekter er ikke søkt» under (`AktorkoTjeneste.Hullmerknad`). Står hjemmelen i en annen paragraf enn ALLE
forekomstene, vises «hjemmelen står i § X; forekomstene i § Y» som nøytral metatekst, ikke som varsel (`AktorkoTjeneste.AnnenParagraf`).
Målt: tre av de 7 får den (direktøren, Dommere, førstelagmannen), som i juristens måling.

**Godkjenningen** (`POST /api/aktorko/{nøkkel}/godkjenn`, `AktorkoSkrivTjeneste`) er ÉN transaksjon. Den oppretter aktøren (uten orgnr; ikke
SNL-oppslag) eller klassen, rollen eller området, navnet og hjemmelen, tagger alle forekomstene, og setter kandidatene til Godkjent. Feiler et
steg, rulles alt tilbake, og navnet står i køen som før. Ingenting er forhåndsvalgt: typen, skrivemåten (en av dem i teksten, aldri omskrevet),
hjemmelen (et av forslagene eller «hjemmel mangler») og godkjenningen (faglig vurdert eller godkjent) må sendes. `forventetForekomster`
avviser med 409 når navnet er endret siden det ble lest.
- **Aktør:** navnet blir gjeldende navneform via `AktoridentitetTjeneste.RegistrerNavnetSomGjeldendeAsync`. Hjemmelens bøyningsform godtas
  («foreldreråd» for «foreldrerådet», normalisering). «Hjemmel mangler» lagres som uavklart med hullmerknaden i begrunnelsen. Taggene peker på
  navneformen (§5.8), også for bøyningsformene i navnet.
- **Klasse, rolle eller område:** begrepet er lovspesifikt i rettskilden hjemmelen står i. Uten hjemmel velges det eksplisitt: en rettskilde
  der navnet står, eller hele korpuset (fast begrep). Taggene peker på begrepet.
- **`begreper.hjemmel_art`** (#441): `oppretting` / `navnevedtak` / NULL, med CHECK (`ck_begreper_hjemmel_art`, krever hjemmel). Godkjenningen
  setter `oppretting` når et forslag velges, fordi begge uttrykkene er oppretting. Migrasjonen `AktorkoSkriving` fyller inn `navnevedtak` på
  navneformene livsløpet skrev med hjemmel i navnevedtaket (`monster:livslop-navnevedtak`, ikke avviste): **13 rader** i kopien av den delte
  basen, ikke 14 som #441 sa. Andre rader gjettes ikke.

**De andre handlingene** (samme transaksjonsregel):
- **Ikke en aktør** (`/ikke-aktor`): alle forekomstene avvises med begrunnelse (påkrevd). Radene slettes ikke.
- **Koble til en aktør som finnes** (`/koble`): navnet blir ny navneform med grunn (påkrevd), og forekomstene tagges mot den. Kvitteringen
  varsler ved utgått navn, kortform og nedlagt aktør.
- **Skill ut / ta med / tilbakestill** (`/skill-ut`, `/ta-med`, `/tilbakestill-gruppering`): `navnekandidater.aktorko_gruppe` (text, NULL =
  beregnet) overstyrer grupperingen per forekomst. En ventende forekomst uten verdi med samme ord havner i samme navn. Et ord som er tatt med
  uten å være en bøyning, får regelen `manuell` («Tatt med (menneske)»).
- **Tagg alle som generisk omtale** (`POST /api/aktorko/generisk-omtale`, Johanns avgjørelse 2026-10-30): per ord, bare nøyaktig ordet (ikke
  bøyningsformer), på rutene generisk ord og aktørkøen. Den generiske navneformen opprettes eller gjenbrukes, og kandidatene godkjennes uten
  binding. Tørrkjøringen er standard og gjør det samme i en transaksjon som rulles tilbake, så tallene er de skrivingen gir. Et ord som alt er
  navneform for en aktør, sperres.

**AK6, målt i kopien `regelide_aktorko2` 2026-11-05 (mønsterlaget, de 20 pilotkildene, ikke KI-laget):** før manglet 31 av 110 utsagn
aktør (19 ulike navn). De 19 navnene ble opprettet via godkjenningen i køen (alle som aktør med «hjemmel mangler»: målingen spør om navnet
finnes, ikke hva det er). Etter: 0 av 110.

**Sveipene** (navnekandidatsveipet, aktørsveipet og lasteren/fasitimporten via samme hjelper, KI-oppdagelsen) bruker samme ruting: et
treff som ikke havner i aktørkøen, blir ikke en ny navnekandidat. Tellingen per rute står i svaret. [ENDRET, Johanns avgjørelse 2026-10-31, valg 2 i PR #444]
Ett unntak, bare i aktørsveipet: et generisk ord uten binding blir fortsatt navnekandidat (`AktorsveipRad.BlirNavnekandidat`), så
lenken til én-skjermen for generisk omtale står. Kandidaten havner på ruten «generisk ord», ikke i aktørkøen.

**Målt mot den delte basen 2026-10-31** (etter #423): 1 211 ventende. Generisk ord 387, kjent aktør 233, kjent klasse/rolle/område 75,
bøyningsform 123, aktørkøen 393 forekomster i 80 rettskilder, som blir 192 navn (208 ord; 47 med mer enn én forekomst; 11
genitivforslag). 0 havner hos Agder fylkeskommune. Utdanningsdirektoratet står én gang, 9 forekomster i 5 rettskilder, med hullet.
Foreldrerådet får forslaget barnehageloven § 4 første ledd (normalisering). 18 navn har hjemmelforslag.

#### 5.16.2 Forhåndsklassifiseringen i køen (#440, Johanns avgjørelse 2026-11-05)

**Hvorfor.** De 193 navnene er forhåndsklassifisert av modellereren og vurdert av juristutfordreren i to runder (PR #462,
`data/fasit/strukturmodell/aktorko-forhand/`). Johann skal kunne godta forslaget med én knapp, men ingenting skal skrives uten at han ser det.

**Lasting.** `klassifisering.json` er innebygd i `RegelIde.Data` (`Forhandsklassifisering`, ressursen `RegelIde.Data.Aktorko.forhandsklassifisering.json`)
og skrives aldri til basen. Posten knyttes til navnet med nøkkelen. Står ikke nøkkelen i fila, prøves de andre variantene. Navnet merkes
«klassifisering kan være utdatert» når nøkkelen, antall forekomster eller variantene (ordene eller tallene per ord) er endret siden
2026-11-05. Teksten sier hva. Et navn som ikke står i fila, vises som «ikke forhåndsklassifisert».

**Handlingen** (`Forhandsklassifisering.Handling`) er samme utledning som «Anbefaling» i `anbefalinger.md`, med ett avvik:
- aktør, klasse, rolle og område → godkjenn (`/godkjenn`);
- ikke aktør → `/ikke-aktor`;
- omtale med «samme som» eller «utgått navn» til en aktør → `/koble`;
- omtale med `ta_med_i` → `/{det andre navnet}/ta-med`;
- annen omtale → `/generisk-omtale` for ordet;
- `venter_pa_modellvalg` → ingen knapp, «Venter på #463».

Avviket: Finland og Sverige har typen område i fila, men `venter_pa_modellvalg`. De teller derfor som venter (10, ikke 8), og opprett
område blir 4. Tallene (testet i `AktorkoForhandsklassifiseringTests`): godkjenn 62, generisk omtale 73, ikke aktør 39, venter 10, koble 7,
ta med 2.

**Skrivingen (Johanns avgjørelser 2026-11-05).** «Godta forslaget» fyller ut skjemaene fra PR 2 (§5.16.1) og sender ingenting. `/godkjenn`
er utvidet, så forslaget kan lagres uten å miste hjemmelen, men aldri fritt:
- **Hjemmelen** (`Aktorkohjemmel.Forhandsklassifisering`): eId-en må være nøyaktig filas for nøkkelen. Rettskilden løses som i visningen
  (`AktorkoTjeneste.ForhandBestemmelseAsync`), og en annen rettskilde i forespørselen avvises. Kunnskapsstatusen er filas. Sitatet og
  hjemmelmerknaden står i begrunnelsen. Hjemmelens art settes ikke (fila sier ikke om det er oppretting). Er kunnskapsstatusen fortolkning,
  er tolkningsargumentene filas (se under); andre avvises. Fila har ingen hjemmel utenfor
  korpus (type og lenke); en eId som ikke står entydig i korpus, kan ikke lagres og står som eget steg (0 av 57 i målingen).
- **Tolkningsargumentene** [ENDRET, Johanns oppdrag 2026-11-06]: `hjemmel.tolkningsargumenter` (lukket liste) og `hjemmel.tolkningsbegrunnelse`
  står i fila for de 29 hjemlene med fortolkning blant navnene som skal godkjennes. De er satt i en juristrunde i to runder
  (`aktorko-forhand/tolkningsargumenter/`: `inndata.json`, `runde1/`, `svar/`, `runde2/`, `endelig.json`), uten uenighet igjen. «Godta forslaget»
  og valget av filas hjemmel tar dem med; skjemaet viser dem låst. `/godkjenn` krever nøyaktig filas argumenter (som mengde) og lagrer filas
  liste; tolkningsbegrunnelsen står i begrunnelsen. Fila uten argumenter for en fortolkning kan ikke lagres med filas hjemmel. Kunnskapsstatusen
  er ikke endret stille: juristrunden foreslo sterkere status for sju, og Johann godkjente dem 2026-11-06. n13 er tekstfunn; n24, n36 og n192
  er tekstfunn med legaldefinisjonen i FOR-2017-06-22-1050 § 1 første ledd nr. 1–3 som hjemmel (eId og ordrett sitat kontrollert i basen);
  n57, n180 og n181 er normalisering, med normaliseringsregelen i hjemmelmerknaden. De sju har ingen tolkningsargumenter (godkjenningen
  avviser argumenter uten fortolkning), så 22 hjemler med fortolkning har argumenter. Samtidig er fire relasjoner rettet: n7 uten omtale_av
  regionalt helseforetak, n31 med shl. § 2-1 a femte ledd, n61 uten ledes_av direktoratet (ingen kilde i korpus), n192 med rolle_innehas_av
  kommune. 16 hjemmelmerknader som sa «mangler» eller var utdaterte, er skrevet om i samme runde, fordi merknaden lagres i begrunnelsen.
- **Navnet** kan være filas navn for nøkkelen (grunnformen «foreldreråd», eller «NOKUTs klagenemnd»), også når det ikke står i teksten.
  Forekomstene tagges mot det. Et annet navn som ikke står i teksten, avvises som før.
- **En aktør beholder hjemmelen** når kunnskapsstatusen er normalisering eller fortolkning, selv om bestemmelsen ikke viser navnet ordrett
  (`RegistrerNavnetSomGjeldendeAsync(…, kreverNavnetIHjemmelen: false)`). Ellers ville fem hjemler blitt «hjemmel mangler» (Sysselmesteren,
  Styret for domstoladministrasjonen, Felles klagenemnd, Folketrygden, Lånekassens klagenemnd). Tekstfunn krever fortsatt navnet ordrett.
- **Godkjenningsnivået** fylles ikke ut; mennesket velger.
- **Koblingen** tar navneformgrunnen fra relasjonen: utgått navn → `utgatt`, merknad «kortform» → `kortform`. Ellers velger mennesket; den
  leses ikke ut av fritekst.
- Ingen migrasjon. Testene står i `AktorkoForhandGodkjenningTests` (også at en annen eId, en annen rettskilde, et navn som ikke står i fila
  og tolkningsargumenter uten fortolkning avvises).

**Eget steg** (`AktorkoForhandsklassifisering.EgneSteg`, vist i kortet): alt handlingen ikke skriver:
- ~~alle relasjoner unntatt den koblingen skriver (Johann: egen sak for strukturkantene). Medlemsregler registreres på klassen. Omtale av en
  node registreres som navneformbinding (§5.7). En relasjon til en ny node krever at noden opprettes først;~~ [ENDRET, #469] Relasjonene står
  ikke lenger her. Hver relasjon har sin egen linje i kortet, med én knapp eller grunnen til at den ikke kan skrives (§5.16.3);
- en hjemmel som ikke står entydig i korpus;
- aktørtypen (organ, rettssubjekt, ordning).

**Hjemmelen i visningen.** Fila har sitatet for 35 av 61 hjemler. For de 26 andre vises bestemmelsens tekst i basen, eller leddene i
rekkefølge når eId-en er en paragraf. Rettskilden er fila sin, ellers den ene rettskilden med eId-en, eller den ene av dem der navnet står.
Ellers knyttes ingen rettskilde; den gjettes ikke.

**Knytningen** prøver nøkkelen, så de andre variantene som nøkkel, og til sist posten som har en av navnets varianter, når det er nøyaktig én.
Det siste er nytt etter #467: «fylkeskommunen» er nå bøyningsform av klassen og ute av køen, men «fylkeskommunens» (1 forekomst) står igjen og
får postens forslag merket «klassifisering kan være utdatert» (nøkkel, tall og varianter i teksten).

**Målt 2026-11-05 i kopien `regelide_forhand`, før utvidelsen:** av de 62 var 18 fylt helt ut, og 16 av dem lagret «hjemmel mangler»
selv om forslaget hadde en hjemmel.

**Målt 2026-11-06 i kopien `regelide_forhand2` av den delte basen etter #467 (API 5487, før kaldsjekken skrev noe):**
- 192 navn og 294 forekomster. 192 av 192 er knyttet. Bare «departementene» er ute av køen. 1 navn er utdatert: «fylkeskommunens».
- Handlingene: godkjenn 62, generisk omtale 73, ikke aktør 39, venter 9, koble 7, ta med 2.
- Av de 62 som skal godkjennes:
  - **28 er én knapp pluss godkjenningsnivået:** alt annet er fylt ut, og hjemmelen lagres;
  - **29 trenger i tillegg tolkningsargumentet**, fordi hjemmelen er fortolkning. [ENDRET 2026-11-06] Argumentene står nå i fila, så de 29
    er også én knapp pluss godkjenningsnivået: **57 av 62**. Målt 2026-11-06 med GET i kopien `regelide_tolk` etter Johanns avgjørelser:
    20 tekstfunn, 14 normalisering, 22 fortolkning med argumenter, og Utdanningsdirektoratet med «hjemmel mangler»; de 5 under står igjen;
  - **5 trenger «hvor den gjelder»**, fordi fila ikke har noen hjemmel: skolen, direktøren, domstollederen, Hedmark og Meldal;
  - ingen mister hjemmelen: alle 57 hjemler kan lagres.

Kaldsjekken 2026-11-06 godkjente:
- «bostedskommune» som rolle, med forskrift 2017/1050 § 2 første ledd (fortolkning, ordlyd, faglig vurdert);
- Utdanningsdirektoratet som aktør, med «hjemmel mangler».

Den tagget også «den kommunen» som generisk omtale (2 av 2). Alt gikk gjennom «Godta forslaget» og skjemaets knapp.

#### 5.16.3 Relasjonene som strukturkanter (#469, Johanns klarsignal 2026-11-17)

**Hvorfor.** Forhåndsklassifiseringen foreslår 189 relasjoner for de 193 navnene (rolle for, innehas av, medlem av, underklasse av, organ i
…). Køen kunne ikke skrive dem. Avgjort i #469: de skrives som **strukturkanter** med hjemmel og godkjenning, én knapp per relasjon, kontrollert
mot den innebygde fila, og alltid som forslag. Spørsmålene det flytter er S1 og S6 (docs/32 §3): hvilken rolle innehas av hvem, hvilket organ
hører til hvilken klasse, og hva som gjelder for medlemmene.

**Mappingen** (`ForhandRelasjonsmapping.Kartlegg`, ren funksjon med tester). En relasjon skrives bare når koden, hva navnet er (filas type) og
hva motparten er (basen når den har id, ellers fila) gir ÉN kategori og ÉN type i §4.3. Tallene er relasjonene i fila.

| Relasjon i fila | Navnet → motparten | Kant | Retning | Antall |
|---|---|---|---|---:|
| `rolle_innehas_av` | rolle → aktør eller klasse | I `innehar` | motparten → rollen | 8 |
| `rolle_for` | rolle → klasse, når hjemmelen sier «skal» | T `skal_ha` (hvert medlem har rollen) | klassen → rollen | 14 (9 med «skal», 2 er slutninger) |
| `rolle_for` | rolle → én aktør (rollen er rolle for bare den) | G `del_av` (stillingen, #355 punkt 7) | rollen → aktøren | 5 |
| `rolle_for` | rolle → aktør, når rollen er rolle for flere | ingen: tvetydig | | 2 |
| `rolle_for` | rolle → tekst, eller en ny node uten type i fila | ingen | | 2 |
| `organ_i` | klasse → klasse, når hjemmelen sier «skal» | T `skal_ha` («hver kommune skal ha et kommunestyre») | klassen → organet | 5 |
| `rolle_for`, `organ_i` | til en klasse, når hjemmelen sier «kan» eller ordlyden ikke avgjør det | ingen: «kan, ikke skal» / «ordlyden avgjør ikke» | | 3 |
| `organ_i` | aktør → aktør | G `har_organ` (er organ for) | organet → aktøren | 2 |
| `underklasse_av` | klasse → klasse | M `medlem_av` (klasse i klasse, #418) | navnet → klassen | 7 |
| `medlem` | klasse → aktør | M `medlem_av` | aktøren → klassen | 4 |
| `bestar_av` | område → område | O `bestar_av` | navnet → delen | 15 |
| `inngar_i` | område → område | O `bestar_av` | det større → navnet | 2 |
| `har_ansvarsomrade` | aktør → område | A `har_ansvarsomrade` | | 2 av 4 |
| `klageinstans_for` | aktør → aktør | K `klage` med motpart (#341) | | 2 |
| `forvaltes_av` | ordning → aktør | R `forvaltes_av` (krever aktørtypen ordning) | | 2 |
| `opprettet_av` | aktør → aktør | R `oppretter` | den som opprettet → navnet | 1 |
| `administrativt_underlagt`, `eies_av`, `sekretariat` | aktør → aktør | R `administrativt_underordnet`, `eies_av`, `sekretariat_for` | | 0 av 4 |
| `samme_som`, `utgatt_navn`, `kortform_for` | | ingen: navneform, ikke kant (koblingen skriver de to første) | | 9 |
| `omtale_av`, `generisk_omtale` | | ingen: binding av en generisk omtale (§5.7) | | 82 |
| `medlemsregel` | | ingen: lukket vokabular på klassen (#384, #442) | | 7 |
| `personkrets_i`, `fores_av`, `fores_for` | ikke aktør | ingen: navnet får ingen node | | 5 |
| `kan_bestemmes_av`, `ansvarlig`, `organ_for`, `underlagt` | | ingen: tvetydig (typen eller målnoden står ikke i fila) | | 4 |
| `venter` | | ingen: venter på #463 | | 3 |

En kode med feil nodeart får ingen kategori, og grunnen sier hva kanten krever: forliksråd (klasse) med «ansvarsområde» kommune (klasse),
helseforetak (klasse) som «eies av». R-kodene i fila har tekst som mål («departementet», «namsfogden») eller en klasse som navn. En relasjon
tolkes aldri ut av merknaden.

**Hva som må være på plass før knappen virker** (`AktorkoRelasjonTjeneste`):
- **Navnets node finnes.** Aktør: en gjeldende navneform med navnet i fila (§5.8: lovens navn, ikke registernavnet). Klasse, rolle, område: et
  gjeldende begrep med kategorien og termen. Flere lovspesifikke begreper med samme term snevres inn til det i hjemmelens rettskilde; ellers er
  det tvetydig. Finnes den ikke, er knappen av: «Opprett navnet først».
- **Motparten finnes**: id-en i fila, eller navnet til en ny node slått opp på samme måte, med typen fra posten som har den som navn eller fra
  tilleggsnodene. En ny node uten type i fila («jordskifterett») slås ikke opp. Finnes den ikke: «Opprett «X» først».
- ~~**Hjemmelen** er navnets hjemmel i fila (fila har ikke egen hjemmel per relasjon) …~~ [ENDRET, Johanns avgjørelse 2026-11-17] **Hjemmelen er
  relasjonens egen**, i feltet `hjemmel` på relasjonen i fila (se «Hjemmel per relasjon» under). Uten det feltet er det ingen knapp: navnets
  hjemmel arves ikke. Rettskilden løses med samme regel som visningen (filas rettskilde, den ene med eId-en, eller den ene der navnet står), og
  **sitatet må stå ordrett i bestemmelsen i basen** (mellomrom normalisert); ellers er det ingen knapp («teksten kan være endret siden
  juristrunden»). En merknadsnode er aldri hjemmel (#419). Kunnskapsstatusen, tolkningsargumentene, tolkningsbegrunnelsen og avgrensningsteksten
  er relasjonens i fila.
- **[Ny, Johanns avgjørelse 2026-11-17] T `skal_ha` bare ved «skal».** «Rolle for» eller «organ i» en klasse skrives som T bare når hjemmelen sier
  «skal», eller et tilsvarende pliktuttrykk, for at hvert medlem skal ha rollen eller organet (`modalitet` = `skal` i fila). Ved «kan» står
  «kan, ikke skal: hjemmelen sier «…»», og når ordlyden ikke avgjør det, «ordlyden avgjør ikke …». Ingen knapp i noen av dem.
- **En relasjon merket «[slutning]» i fila skrives ikke.** Den bygger ikke på navnets hjemmel alene, og en avledet kant krever premisser fila
  ikke har (11 relasjoner, blant dem medlemmene i regionalt helseforetak).
- **R `forvaltes_av`** krever at navnet har aktørtypen ordning (#353). Godkjenningen oppretter aktøren uten type, så knappen er av til typen er
  satt på aktørsiden.
- Noderegelen i §4.3 kontrolleres mot det nodene er i basen, før knappen vises.

**Skrivingen** (`POST /api/aktorko/forhand/{nr}/relasjoner/{indeks}`) regner ut forslaget på nytt og skriver gjennom
`StrukturkantTjeneste.OpprettAsync` med status `manuelt_foreslatt` og oppdagelseskilde `manuell`: et menneske har sett og bekreftet kanten.
`fasit:` ville gitt merket «Fra fasiten» (#387), og forhåndsklassifiseringen er ikke fasit. Opphavet (fil, nummer, relasjon), sitatet, merknaden
og tolkningsbegrunnelsen står i begrunnelsen. Forespørselen har bare nodene brukeren så; er de andre nå, avvises den (409).

**Idempotens.** En kant med samme kategori, type, fra og til (uansett hjemmel) vises som «Finnes som forslag», «Finnes, faglig vurdert» eller
«Finnes, godkjent» og skrives ikke på nytt. En avvist kant vises som avvist, med hvem og hvorfor, og skrives heller ikke på nytt (409). Det er
strengere enn `OpprettAsync`, som lar et menneske registrere et avvist utsagn på nytt; her er det samme forslag fra samme fil.

**Nøkkelen er nummeret i fila**, ikke navnet i køen. Etter godkjenningen er navnet ute av køen. Relasjonene står da under kvitteringen, og
under køen i «Relasjoner for navn som er opprettet» (`GET /api/aktorko/forhand/relasjoner?bareOpprettede=true`).

**Tall fra fila** (189 relasjoner): ~~57 kan skrives~~ [ENDRET, 2026-11-18, etter juristrunden og T-regelen] **53** kan skrives med én knapp når
nodene finnes; to av dem (Folketrygden) krever i tillegg aktørtypen ordning. 136 kan ikke skrives: 110 er ikke strukturkanter eller er tvetydige
etter koden, 11 er slutninger, 4 har tekst som mål, 3 har feil nodeart, 2 er roller hos flere organer, 1 mangler hjemmel, 1 har en motpart uten
type i fila, 3 er T uten «skal» (barnehageeier, avdelingsleder i tingrett, lagmann) og 1 skal ikke skrives etter juristrunden (kommunen som
tilsynsmyndighet). Målt i kopien `regelide_relasjoner2` 2026-11-18 (53 «Opprett navnet først», 7 «Skrives av koblingen», 129 «Kan ikke skrives»), se docs/09 §54.

**Hjemmel per relasjon** (Johanns avgjørelse 2026-11-17, juristrunde etter CLAUDE.md §23 i `aktorko-forhand/relasjonshjemler/`: `inndata.json`,
`runde1/`, `svar/`, `runde2/`, `endelig.json`). Modellereren foreslo hjemmel, ordrett sitat (kontrollert i basen), kunnskapsstatus og modalitet for
hver av de 57; juristen vurderte i to runder. Runde 1: 30 holder og 27 innvendinger (24 lave, 3 middels). Modellereren aksepterte 25 og svarte
delvis på 2 (Folketrygden). Runde 2: juristen presiserte den ene og godtok den andre. Ingen uenighet står igjen. Resultatet står i `hjemmel` på
relasjonen i `klassifisering.json` (`kilde` = `navnets` når juristrunden bekreftet navnets hjemmel, ellers `egen`): 39 navnets og 18 egne.
Endringene fra navnets hjemmel:

| Relasjon | Navnets hjemmel | Relasjonens hjemmel | Merknad |
|---|---|---|---|
| kommune innehar barnehageeier (n3) | bhl. § 7, fortolkning | bhl. § 11 første ledd, tekstfunn («som barnehageeier») | |
| kommune innehar tilsynsmyndighet (n15) | helsetilsynsloven § 3 første ledd | FOR-2023-03-28-449 § 20 første ledd | skrives ikke: hører til en utskilt rolle |
| NOKUTs klagenemnd, K klage overfor NOKUT (n33) | FOR-2025-07-02-1462 § 1 første ledd nr. 1 | § 2 første ledd, normalisering | |
| tingrett, lagmannsrett, forliksråd skal ha dommer (n86) | dl. § 52 første ledd | dl. § 19, § 10 og § 27 andre ledd, fortolkning med § 52 | ikke § 55 (utnevning) |
| felles samarbeidsutvalg medlem av samarbeidsutvalg (n101) | bhl. § 5 første ledd, tekstfunn | samme ledd, tredje punktum, fortolkning | |
| Folketrygden forvaltes av Helsedirektoratet (n102) | ftrl. § 1-1 første ledd | ftrl. § 21-11 a første ledd, tekstfunn | avgrensning «folketrygdloven kapittel 5 (stønad ved helsetjenester)» |
| Folketrygden forvaltes av Arbeids- og velferdsetaten (n102) | ftrl. § 1-1 første ledd | Nav-loven § 4 andre ledd, tekstfunn | avgrensning «folketrygdloven unntatt kapittel 5 (stønad ved helsetjenester)» |
| Høyesteretts ankeutvalg organ for Høyesterett (n116) | dl. § 5 første ledd | dl. § 4 første ledd, normalisering | fasiten u14 har G del_av, knappen G har_organ |
| kommune skal ha kommunestyre (n139) | kl. § 5-3 første ledd, tekstfunn | samme ledd, fortolkning | konstitutiv «er» lest som pliktuttrykk |
| leder og nestleder del av NOKUTs klagenemnd (n144, n150) | § 3 andre ledd | § 3 andre ledd nr. 1, normalisering | |
| Trollheimen og omegn består av kommunene (n190 ×7) | Trollheimenloven § 1 første ledd | reindriftsloven § 2 andre ledd, fortolkning | § 1 er formålsbestemmelsen |

I tillegg fikk 10 relasjoner en annen kunnskapsstatus med samme eId: 8 ble tekstfunn fordi «skal ha» eller formen står ordrett (bl.a.
foreldreråd, samarbeidsutvalg, kommunelege, førstelagmann og barnevernstjeneste), og 2 ble fortolkning (felles samarbeidsutvalg, kommunestyret), og 10 fikk et smalere sitat (tiltakssonen: definisjonen i siste punktum; pedagogisk
leder: hele normen). Merknaden i fila leses fortsatt ikke maskinelt; hjemmelen per relasjon er det som skrives.

**Avgjort av Johann 2026-11-18:** en konstitutiv «er» teller som pliktuttrykk for T `skal_ha`, med status fortolkning. Det gjelder kommuneloven
§ 5-3 første ledd (kommunestyret, n139) og fvl. § 28 andre ledd (kommunens klageinstans, n127). Modellereren og juristen leste begge som «skal».
Det gir 53 kanter (ved bokstavelig lesning ville det blitt 51).

**Det som ikke skrives, og hva som mangler:**
- **Medlemsregler** (7): `begreper.medlemskapsregel` er et lukket vokabular av utregnede regler (kommune via områderegisteret, fylkeskommune,
  departement). Fila har regelen som tekst («godkjente barnehager etter bhl. § 14 a»). Det finnes ingen skrivevei for en intensjonal regel som
  tekst. Det krever et nytt felt eller en ny regeltype.
- **Bindingen av en generisk omtale** (82): skriveveien finnes (`GeneriskNavneformTjeneste.OpprettBindingAsync`, én-skjermen i §5.10). Men en
  binding gjelder per rettskilde og spenn, og fila har verken rettskilde, spenn, hjemmel eller kunnskapsstatus for den. Én-skjermen fyller inn
  grunnlaget («Fortolkning, sammenhengen i loven»). En knapp her måtte gjort det samme uten at fila sier det, og det er fri inndata.
- **Aktørtypen** settes fortsatt på aktørsiden.
- **Tilleggsnodene** (barnekoordinator, Longyearbyen arealplanområde) er ikke navn i køen og har ingen knapp.

### 5.17 Den samlede aktørsiden: hjemmel for aktøren og de andre rettskildene (#441, bygget 2026-11-05)

**Hvorfor.** Johann 2026-10-30: «Kan vi få til en enklere visning der aktøren er samlet, og at man fremhever rettskilden der hvor aktøren er
hjemlet først? og så blir de andre rettskildene relasjoner?» KD hadde 449 rader i én flat rekke under «Myndighet & relasjoner», og hjemmelen
var gjemt som «Bygger på» i navneformforslaget. Spørsmålet siden svarer på er S1 fra aktørens side: hvorfor finnes aktøren, og hvor står den.

**Hjemmelregelen** (`AktorsideTjeneste.HjemmelAsync`, [LÅST #441]), prøvd i rekkefølge:
1. **R oppretter** til aktøren (livsløpet, §5.9). Navneformen som godkjennes sammen med kanten, er den gjeldende navneformen med hjemmel i samme
   vedtak, ellers den gjeldende med `hjemmel_art` (da vist som «Navnet:»). Målt: 30 kanter, aldri mer enn én per aktør. Skulle det komme flere,
   velges den med nyeste gyldighet.
2. **En navneform med `hjemmel_art`** (oppretting / navnevedtak). Flere: den gjeldende; ellers ingen.
3. **Den gjeldende navneformen** når hjemmelen dens står i en kilde med disposisjonstype oppretting, navneendring eller omorganisering (#395).
4. Ellers **hullet**: «Hjemmel for aktøren mangler» med hullmerknaden fra aktørkøen (`AktorkoTjeneste.Hullmerknad`). En hjemmel der navnet bare
   står, er ikke hjemmel for at aktøren finnes.

**«Mest omtalt i (ikke hjemmel)»** regnes av direkte utsagn (kanter der aktøren er part, med hjemmel i korpus) og taggede forekomster av
navneformene (`VirksomhetWhereUsedTjeneste`), aldri av fritekst eller treff via klasse. Står flere rettskilder likt, vises alle. **«Det som
finnes»** er klassene aktøren er utledet medlem av (#384) og registeret (orgnr, organisasjonsform og kanter med kilde utenfor korpus av typen
register). Ingen av dem er hjemmel.

**«Godkjenn hjemmelen»** (`POST /api/virksomheter/{id}/hjemmel/godkjenn`) godkjenner navneformen og R oppretter i ÉN transaksjon og setter
`hjemmel_art` når navneformen mangler den: oppretting når kilden er oppretterkanten; etter disposisjonstypen oppretting eller navnevedtak når
bare én av dem står på kilden. Står begge, eller bare omorganisering, avgjør regelen det ikke, og et menneske velger (`hjemmelArt` i kroppen).
En `hjemmel_art` som alt er satt (de 13 navnevedtakene), beholdes. Feiler et steg, rulles alt tilbake (testet med en oppretterkant i en merknad,
#419).

**Rettskildelista** (`GET /api/virksomheter/{id}/rettskilder`, erstatter sju kall): én rad per rettskilde, gruppe `direkte` eller `via_klasse`.
- Direkte: kantene der aktøren er part (samme sett som «Etter kategori»), hver i raden til hjemmelrettskilden, kanter uten hjemmel i én rad per
  kildetype utenfor korpus. Tellerne er K, P, F og annet. «Venter» er ventende utsagn + navnetreff (virksomhetskandidater) + navneformforslag med
  hjemmel i rettskilden. Merkene er Lovdatas «Ansvarlig departement» (sekundær kilde, aldri et utsagn), «Fastsatt av» (#215) og «Navnet tagget».
  Regelen for de to første er flyttet til `AktorRettskildeoppslag` (Data), så de gamle endepunktene og lista svarer likt.
- Rettskilden med hjemmelen gjentas ikke; utsagnene der står i hjemmelkortet. Kontrollsum (AK 3): tellerne i de direkte radene + utsagnene i
  hjemmelkortet = alle kantene der aktøren er part.
- Via klasse: kompetansen (#418) og, for en kommune, pliktene via registrert eller utledet medlemskap (#353, grunnlag `medlem_av`), med svakeste
  premiss. Klasser uten avgjort medlemskap gir ikke treff. Oppgaver (F) via klasse er ikke med: det finnes ikke et oppslag for dem ennå.
- Sortering: direkte før via klasse; rader med utsagn først; så flest utsagn, flest som venter, og tittelen.
- «Godkjenn alle N» (`POST …/rettskilder/{rettskildeId}/godkjenn-alle`) godkjenner bare aktørens egne ventende utsagn i rettskilden, aldri andre
  aktørers forslag i samme kilde (det gjør `godkjenn-alle` per hjemmel). Forslag med hjemmel i en merknad hoppes over.

**Målt i kopien `regelide_aktorside` av den delte basen 2026-11-05:**
- KD: hjemmelen er FOR-2005-12-16-1479 punkt 1 (oppretterkanten, normalisering, forslag; navneformen tekstfunn, forslag, `navnevedtak`). 391 rader,
  8 med utsagn, 8 som venter, 384 «ansvarlig departement», 93 «fastsatt av», 3 med navnet tagget. 65 kanter = 50 i radene + 15 i vedtaket.
  «Godkjenn hjemmelen» i kopien godkjente navneformen og R oppretter; `hjemmel_art` ble stående som `navnevedtak`.
- Karasjok kommune: hullet; «mest omtalt i» er forskriften om samiske språk § 1 første ledd (1 utsagn, 1 tagget forekomst), ikke
  politidistriktforskriften. Det som finnes: medlem av klassen «kommune» (avledet) og Enhetsregisteret/territoriet. 13 rader: 2 direkte
  (samiske språk, register) og 11 via klassen «kommune» med 87 kompetanser og 9 plikter (skissen 2026-10-30 sa 10), alle 96 venter.
- Fiskeri- og kystdepartementet (nedlagt): regel 3, FOR-2004-10-01-1304 punkt 7 («Fiskeridepartementets navn endres til …»). Kilden er både
  oppretting og navneendring, så `hjemmel_art` må velges.
- Over alle aktører (unntatt erstattede): 42 hjemlet (30 oppretterkant, 4 `hjemmel_art`, 8 disposisjonstype), 524 mangler. Av 538 levende har 14
  en hjemmel.
- Utdanningsdirektoratet finnes ikke som aktør i basen (står i aktørkøen), og ble ikke åpnet.

### 5.18 Klassene fylkeskommune og departement (#442, modell B, bygget 2026-11-05)

**Hvorfor.** Johanns avgjørelse 2026-11-05 etter beslutningsnotatet «Norge, staten og forvaltningsnivåene»: modell B («to lag»). Territoriet
(fylker, kommuneområder) og rettssubjektene (fylkeskommunene, kommunene) er atskilt og bundet med territoriekanter (A), og klassene ligger over
rettssubjektene. Saken er sak 1 av 3. Norge, staten og Svalbard er sak 2; navneform for områder, avgrensning på M-kanter, Oslo kommune og
Statsministerens kontor er sak 3 (#464). Spørsmålene saken flytter er S1 (hvorfor finnes klassen, og hvem er medlem?) og S6 (gitt en
fylkeskommune eller et departement: hva gjelder via klassen?).

**[LÅST, #442] Klasser må ha minst hjemmel eller medlemsregel, og kan ha begge.** `Klassegrunnlag.Vurder` (ren funksjon): `begge` | `hjemmel` |
`medlemsregel` | `mangler`. Hjemmel er `lovreferanse_eid` (eller kilde utenfor korpus på begrepet). Hullet vises bare ved `mangler`, i
klassevisningen (`GET /api/klasser/{id}/grunnlag`, docs/09 §53) og i aktørsidens hjemmelkort («Det som finnes», `DetSomFinnes.Grunnlag`).
Grunnloven er forankring og står i begrunnelsen, aldri som hjemmel (notatet avsnitt 2, juristrunden N7/N8).

| Klasse | Hjemmel | Medlemsregel (`Klasseregler`) | Medlemmer |
|---|---|---|---|
| kommune (#384) | kl. § 2-1 første ledd | `omraderegister_kommune` | 357 |
| fylkeskommune | kl. § 2-1 første ledd (tekstfunn). Forankring: Grl. § 49 andre ledd og § 72 tredje ledd bokstav b | `omraderegister_fylkeskommune`, kilde kl. § 3-1 første ledd andre punktum og fjerde ledd | 14 |
| departement | ingen (ingen lovdefinisjon; Grunnloven bruker ikke ordet). Forankring: Grl. § 12 andre ledd og § 28 | `organiseringsvedtak_departement`, kilde organiseringsvedtakene | 16 |

CHECK `ck_begreper_medlemskapsregel` er utvidet med de to nye reglene (migrasjonen `KlasserFylkeskommuneOgDepartement`; `Down` nekter når en
klasse bruker dem). Migrasjonen skriver ingen data.

**Regelen for fylkeskommunen** (`KlassemedlemskapTjeneste.FylkeskommuneAsync`, juristrunden N8): for hvert gjeldende fylke unntatt Oslo, aktøren
som har forvaltningsnivå fylkeskommune, aktørtype rettssubjekt, lever, og har `A har_ansvarsomrade` til fylket med hjemmel i kl. § 3-1 første
ledd. Nøyaktig én → medlem, med kanten som premiss; ingen eller flere → hull. Statsforvalteren har også kant til fylkene, men verken nivået,
aktørtypen eller hjemmelen, og blir ikke medlem. Oslo står i `Unntatt` med lovteksten, ikke som hull. Lovspesifikke medlemmer (Oslo kommune
etter opplæringslova § 28-2 sjette ledd og andre) skrives ikke før oppslagene leser avgrensningen på M-kanter (#464).

**Territoriekanten fylkeskommune → fylke** (juristrunden N9): hjemmel kl. § 3-1 første ledd, `tekstfunn`, oppdagelseskilde
`monster:fylkeskommune-navneregel`, `maskinelt_foreslatt`. Paret finnes med navneregelen i fjerde ledd («Fylkeskommunen skal ha samme navn som
fylket»): fylkeskommunen for fylket «X» er aktøren med forvaltningsnivå fylkeskommune og registernavn eller navneform «X fylkeskommune», uten
forskjell på store og små bokstaver (Brreg skriver «AGDER FYLKESKOMMUNE»). Uten nøyaktig ett treff lages ingen kant (#345-mønsteret).
Registeret identifiserer partene, men er ikke kilden for kanten.

**Regelen for departementene** (`KlassemedlemskapTjeneste.DepartementAsync`, juristrunden N12): levende aktører (ikke nedlagt, ikke erstattet)
med (a) livsløpets R oppretter (oppdagelseskilde `monster:livslop*`, docs/33 §5.9; en manuell R oppretter teller ikke, fordi Kongen i statsråd
også oppretter utvalg og råd), eller (b) en M-kant til klassen uten avgrensning. Premissene prøves sammen, og det sterkeste vinner. Hull: en
levende aktør med navneform hjemlet i navnevedtaket uten noen av premissene. For de 9 med oppretterkant er medlemskapet `avledet` (kanten er
normalisering, men et forslag). For de 7 uten er premisset en M-kant, merket `fortolkning` (vedtaket forutsetter departementet, men oppretter
det ikke):
- Finans-, Justis- og beredskaps-, Kommunal- og distrikts- og Landbruks- og matdepartementet: hjemmel i navnevedtaket i korpus (navneformen fra
  §5.10 med `hjemmel_art = navnevedtak`), oppdagelseskilde `monster:klasse-departement-navnevedtak`, `maskinelt_foreslatt`.
- Utenriks-, Samferdsels- og Forsvarsdepartementet: kgl.res. utenfor korpus (`kgl_res`, `sekundaer`), med sitat og lenke fra
  `Seed/departementer-kgl-res-442.json` (slått opp på organisasjonsnummeret), `manuelt_foreslatt`. Ingen primærkilde ble funnet i åpne kilder;
  regjeringen.no sine historiske artikler er sekundærkilden, og sitatene er kontrollert ordrett mot sidene 2026-11-05. UD: «resolusjon av
  7. juni 1905» (siden sier ikke «kongelig»), formelt opprettet 1. desember 1905. SD: kgl.res. 22. februar 1946 (navnebytte fra
  Arbeidsdepartementet). FD: kgl.res. 30. juli 1885, knyttet med «Samtidig» (ikke uttrykkelig samme resolusjon).
Statsministerens kontor er ikke medlem etter den alminnelige regelen (statsansatteloven § 2 tredje ledd); en M-kant med avgrensning
(karanteneloven § 1) teller ikke i regelen og er sak 3.

**[ENDRET] `UtledetMedlem`:** `Kommunenummer` heter `Omradekode`, området er valgfritt (departementene har ikke noe), og hvert medlem har
`Premissart` (territoriekant | oppretterkant | medlemskant) og sitt eget svar etter svakeste premiss (§4.6). Det samlede svaret for kommunene er
uendret (`avledet`); for de nye klassene er det det svakeste premissets svar (`fortolkning` for departement). Kompetanse via klasse (#418) tar et
medlem uten område uten territoriet som mellomledd.

**Skrivingen** (`KlasseoppsettTjeneste`, `POST /api/klasser/fylkeskommune-departement[?skriv=true]`): de to klassene (`manuelt_foreslatt`), 14
territoriekanter, 7 M-kanter, og arkiveringen av klassen «kommunene». Alt nytt er forslag. Tørrkjøring er standard og gjør det samme i en
transaksjon som rulles tilbake, så tallene er de skrivingen gir. Idempotent: en ny kjøring gir `finnes`, og et avvist forslag foreslås ikke på
nytt (`avvist`). Skrivingen kontrollerer først at de tre leddene i kommuneloven står i én gjeldende rettskilde med ordlyden avgjørelsen bygger på
(også «unntatt Oslo»); ellers skrives ingenting. Kjøres av hovedøkta etter fletting.

**Klassen «kommunene» er arkivert** (juristrunden N18): ordet i reindriftsloven § 2 andre ledd er en del av tittelen på lov 21. desember 1984
nr. 101, og klassen har 0 medlemmer. Det fantes ingen arkiveringsvei for en klasse; den følger #310 (`entitetsstatus = 'arkivert'`, aldri DELETE)
og avvisningen av en navneform (#385: `godkjenning = avvist` med begrunnelse). Taggen arkiveres, og M-kanten «kommunene» → «kommune»
(godkjent, kan ikke avvises) settes `foreldet`. Hver har en proveniensrad med de gamle verdiene. Klassen nektes arkivert hvis den har medlemmer.

**Målt 2026-11-05.** Den delte basen, bare SELECT (`torrkjoring-delt-base.sql` i PR-en): 14 av 14 fylker har nøyaktig ett treff på navneregelen,
0 kanter finnes; 0 klasser med de nye reglene og 0 konflikter; 9 levende departementer med R oppretter, 4 med navnevedtak, 3 med orgnr fra
kgl.res.-fila; «kommunene» har 1 tagg, 1 kant og 0 medlemmer; kommunelovens tre ledd står én gang. I kopien `regelide_klasser` (migrasjonen, så
skrivingen to ganger): tørrkjøring og første skriving 2 klasser, 14 territoriekanter, 7 medlemskanter, 1 arkivering; fylkeskommune 14 medlemmer,
0 hull; departement 16 medlemmer, 0 hull; andre skriving bare `finnes`. Aktørkøen i kopien etterpå: kjent klasse 75 → 127 («departement» 32,
«fylkeskommune» 20), bøyningsform 123 → 170 («fylkeskommunen» 34, «fylkeskommuner» 26, «fylkeskommunene» 13, «departementene» 6), aktørkøen
393 → 294 forekomster. «fylkeskommunen» rutes som bøyningsform av klassen og arver ingen standardregel (§5.16 regel 4); en fjerde standardregel
er Johanns valg (§5.10). [ENDRET, #470] Johann sa ja 2026-11-17: «fylkeskommunen» er nå en generisk navneform med standardregel (§5.7).

### 5.19 Norge, staten og departementene som organer for staten (#463, modell B, bygget 2026-11-17, rettet 2026-11-20)

**Hvorfor.** Sak 2 av 3 etter beslutningsnotatet «Norge, staten og forvaltningsnivåene» (Johann 2026-11-05, modell B; klarsignal 2026-11-17).
Spørsmålene saken flytter er S1 (hva er Norge og staten, og hvor er de hjemlet?) og S8 (hvilket område hører et fylke eller Svalbard til, og
hvilke organer hører til staten?). Sak 1 er #442 (§5.18), sak 3 er #464.

**Områdetypen `rike`** (migrasjonen `NorgeRike`, bare CHECK `ck_begreper_omradetype`; `Down` nekter når et område har typen). Bare Norge har
den. Finland og Sverige i aktørkøen er ikke avgjort.

**Skrivingen** (`NorgeStatenTjeneste`, `POST /api/norge-staten[?skriv=true]`). Alt nytt er forslag. Tørrkjøring er standard og gjør det samme i
en transaksjon som rulles tilbake. Norge og staten har faste id-er, så en ny kjøring gir `finnes`, og et avvist forslag foreslås ikke på nytt.
Før noe skrives, kontrolleres ordlyden i de fem bestemmelsene (ellers skrives ingenting):

| Utsagn | Hjemmel | Kunnskapsstatus | Godkjenning |
|---|---|---|---|
| Området **Norge** (`rike`) | Grl. § 1 første ledd: «Kongeriket Norge er et fritt, selvstendig, udelelig og uavhendelig rike.» | tekstfunn | `manuelt_foreslatt` |
| Norge `O bestar_av` hvert gjeldende fylke (15, også Oslo) | kl. § 2-1 første ledd («Norge er inndelt i kommuner og fylkeskommuner …»), med § 3-1 første ledd i begrunnelsen | fortolkning (ordlyd, kontekst og system) | `maskinelt_foreslatt`, `monster:norge-fylkene` |
| Norge `O bestar_av` Svalbard | svalbardloven § 1 første ledd: «Svalbard er en del av kongeriket Norge.» | tekstfunn | `manuelt_foreslatt` |
| Aktøren **staten** (uten orgnr) med gjeldende navneform «staten» | Grl. § 16 første ledd («understøttes som sådan av staten») | tekstfunn | `manuelt_foreslatt` |
| Staten er rettssubjekt (aktørtypeutsagn) | tvl. § 2-1 første ledd bokstav b («stat, kommuner og fylkeskommuner» har partsevne) | fortolkning (ordlyd, kontekst og system) | `manuelt_foreslatt` |
| Hvert medlem av klassen departement (#442) `G har_organ` staten («er organ for staten»; fra staten: «har organet …») | premissets hjemmel eller kilde utenfor korpus (organiseringsvedtaket) | avledet, premiss = medlemskapets premiss (R oppretter eller M-kanten) | `maskinelt_foreslatt`, `monster:departement-organ-for-staten` |

Grunnloven § 1 er hjemmel for området, ikke for staten. Regelen «et departement er et organ for staten» står i klassens definisjon (#442).
[ENDRET, Johanns avgjørelse 2026-11-18 på PR #480] Kanten er `har_organ`, ikke `del_av`, som PR-en først hadde. Retningen følger noderegelen
for G (organ → rettssubjekt). Hjemmelen er premissets, så «Mest omtalt i» på staten viser et organiseringsvedtak. Johann godkjente samme dag
fylkene med kl. § 2-1 som fortolkning og Grl. § 16 første ledd som tekstfunn for «staten».
Jan Mayen er ikke et område i registeret og får ingen kant (Jan Mayen-loven § 1 sier det samme som svalbardloven). Johann 2026-11-18: egen sak,
opprettes av hovedøkta.

**Ikke registrert: navneformer for området.** «Kongeriket Norge» og «riket» hører til området Norge, men navneformer finnes bare for aktører
(begreper med `virksomhet_referanse_id`). De står i begrunnelsen og i rapportens `ikkeRegistrert`, og bygges i #464. «Kongeriket Norge» er
territorielt (svalbardloven og Jan Mayen-loven), ikke navnet på staten.

**Ordsperren** (`Ordsperrer`, kode, ikke data). «staten» er gjeldende navneform, men ordet står også om andre stater. Sperren gjelder IKKE:
- **«den (adj.) staten»**: «den» og et adjektiv i svak form (ender på -e), eventuelt med ett ord foran, eller ingen («den staten der …»).
  «den norske staten» gjelder;
- **«staten der/hvor/hvis»**. [ENDRET, Johanns avgjørelse 2026-11-18] «hvis» sperrer bare når et substantiv i ubestemt form følger («staten
  hvis flagg»), ikke det betingede «hvis» («erstatning av staten hvis tapet skyldes», «dekkes av staten hvis den unge …»):
  `Ordsperrer.ErPossessivtHvis`, med en lukket liste over pronomen og artikler og bestemt endelse (-en, -et, -a, -ne, -ene). Kjent grense: et
  substantiv i ubestemt form som ender på -et eller -en («myndighet»), regnes som bestemt og sperrer ikke. Ingen slik forekomst etter «staten
  hvis» i korpuset 2026-11-20;
- **konvensjonstekst**: en overskrift fra noden og opp, eller rettskildens tittel, begynner med konvensjon, overenskomst, avtale, traktat, pakt
  eller protokoll fulgt av om/av/mellom/til, med et navn på «-konvensjonen», eller med «EØS-avtalen vedlegg/protokoll»
  (`Ordsperrer.ErKonvensjonsoverskrift`);
- **bindestrek rett foran** («EØS-staten»). `AktoridentitetTjeneste.HeleOrd` regner ikke lenger bindestrek rett foran som ordgrense (for alle
  navneformer: «Nord-Norge» er heller ikke «Norge»). Bindestrek rett etter er fortsatt ordgrense.

Sperren brukes i taggingen (`SikreTreffAsync`: en sperret forekomst tagges ikke og telles som `Ordsperre`) og i lasteren (alle forekomstene i
noden sperret → årsaken `aktor_ordsperre`, ingen kobling). Aktørkøens ruting bruker den ikke: «Staten yter …» (hol. § 11-5) er den ene
forekomsten i køen, og den gjelder. Målingen: `GET /api/ordsperre/maling?term=staten`. [ENDRET, Refs #486, 2026-11-25] Rutingen bruker nå sperren (en sperret forekomst går til aktørkøen, §5.19.2); for «staten» endret det ingenting i køen.

**Målt 2026-11-17 i kopien `regelide_norge` av den delte basen, «staten der/hvor/hvis» og summene målt på nytt 2026-11-20 i `regelide_norge2`
etter Johanns avgjørelse om «hvis»** (korpuset er det samme; gjeldende, ikke opphevede noder i gjeldende
rettskilder, uten skille på store og små bokstaver):

| | Forekomster | Rettskilder |
|---|---|---|
| Med ordgrensen før #463 | 2 511 | 695 |
| Bindestrek rett foran (ikke lenger treff) | 240 | 39 |
| Med ny ordgrense | 2 271 | |
| «den (adj.) staten» | 226 | 67 |
| «staten der/hvor/hvis» (før: 35 i 23) | 32 | 20 |
| Konvensjonstekst | 81 | 22 |
| **Sperret i alt** (med bindestrek; før: 582) | **579** | |
| Gjelder | 1 932 (1 757 med liten forbokstav) | |

Notatets anslag var 600–800. Kjent pris: «den rente staten oppnår» (1) sperres som «den (adj.) staten», selv om det er den norske staten. De tre
betingede «staten hvis» gjelder nå. «denne staten» sperres ikke (Johann 2026-11-18): 56 forekomster står blant dem som gjelder. «den staten»
uten adjektiv sperres fortsatt (145 av de 226), og konvensjonstekst avgjøres av overskriften, med EØS-vedleggene (Johann 2026-11-18).

**Tørrkjøringen mot den delte basen** (bare SELECT, spørringene i PR-en): de fem bestemmelsene står én gang med ordlyden; Norge og staten finnes
ikke og har ingen konflikt; 15 fylker og Svalbard; klassen departement finnes (`manuelt_foreslatt`) med 9 premisser fra livsløpet og 7
M-kanter. Det gir 1 område, 16 O-kanter, staten med navneform og aktørtype, og 16 G-kanter. I kopien gav tørrkjøringen og den første skrivingen
de samme tallene, og den andre skrivingen bare `finnes`. Aktørkøen i kopien etterpå: 190 navn, og «norge» og «staten» står ikke i den (rutes som kjent
område og kjent aktør; antallet før skrivingen ble ikke målt i denne kopien). Kaldsjekket på nytt 2026-11-20 i `regelide_norge2` etter
rettingene og flettingen av #478 og #479: samme tall, 16 G `har_organ` (avledet), og aktørkøen viser 189.

**Venter fortsatt** (forhåndsklassifiseringen er ikke endret): «regjeringen», «det offentlige», «fremmed stat», «myndighetsnivåene», Finland og
Sverige. Saken avgjør dem ikke.

**«regjeringen»: juristrunde (Johann 2026-11-18). [ENDRET, #486] Bygget i §5.19.1.** `data/fasit/strukturmodell/regjeringen/` (sammendrag, inndata, to runder).
Utvalget er 50 av 268 forekomster i 97 rettskilder. Anbefalingen er verken A (statsrådet) eller B (Kongen i statsråd): ordet er kontekstavhengig
(Grunnloven bruker det om styringen, statsrådskollegiet og medlemmene; Dok. 19 (2011–2012) pkt. 3.4.4). Statsrådet og Kongen i statsråd skal
begge finnes som organer, og «regjeringen» blir ikke navneform for noen av dem. Ordlydsregler (fremmed, generisk konvensjonsstat, ikke aktør,
rollen statsråd, funksjonen, «Regjeringens res.» = Kongen i statsråd etter Grl. § 32) setter tagger per forekomst; resten er forslag merket
slutning. Bindingen gjelder noden som standard, med tre vilkår fra runde 2. Ingen uenighet igjen. Johann må velge hvem plikten ligger hos når
«regjeringen skal legge fram for Stortinget» (kollegiet eller Kongen i statsråd).

#### 5.19.1 «regjeringen»: statsrådet som organ og tagg per forekomst (#486, bygget 2026-11-20)

**Hvorfor.** Utskilt fra #463 etter juristrunden i `data/fasit/strukturmodell/regjeringen/`. Spørsmålet saken flytter er S1: hva er «regjeringen» i
denne setningen, og hvem er statsrådet? Grunnloven bruker ordet om styringen av riket, om statsrådskollegiet og om medlemmene (Dok. 19 (2011–2012)
pkt. 3.4.4), så valget mellom statsrådet og Kongen i statsråd var falskt. Johann 2026-11-20: anbefalingen bygges.

**Statsrådet** (`RegjeringenTjeneste`, fast id `StatsradetId`) er et eget organ ved siden av Kongen i statsråd, som finnes. Alt er forslag:

| Utsagn | Hjemmel (eId og ordlyd kontrollert i korpus) | Kunnskapsstatus | Godkjenning |
|---|---|---|---|
| Aktøren **statsrådet** (uten orgnr) med gjeldende navneform «statsrådet», `hjemmel_art = oppretting` | Grl. § 12 første ledd: «Kongen velger selv et råd av stemmeberettigede norske borgere.» | fortolkning (ordlyd, kontekst og system): navnet står i § 12 annet ledd og § 15, ikke i første ledd | `manuelt_foreslatt` |
| Aktørtypen organ | Grl. § 12 første ledd | fortolkning (ordlyd, kontekst og system) | `manuelt_foreslatt` |
| Statsrådet `G har_organ` staten («er organ for staten») | Grl. § 12 første ledd | fortolkning | `manuelt_foreslatt` |
| **Rollebegrepet «statsråd»** (fast id, for hele korpuset) | Grl. § 15 første ledd: «… mistillit til vedkommende statsråd alene …» | tekstfunn | `manuelt_foreslatt` |
| Statsrådet `G har_medlemmer` rollen statsråd, objekt «en statsminister og minst syv andre medlemmer» | Grl. § 12 første ledd | fortolkning | `manuelt_foreslatt` |

[ENDRET, Johanns avgjørelser 2026-11-20 på PR #489] (1) Navneformen hadde først Grl. § 15 første ledd som tekstfunn, og aktørsiden viste «Hjemmel for
aktøren mangler». Med § 12 første ledd og `hjemmel_art = oppretting` gir hjemmelregelen i §5.17 (regel 2) hjemmelen. § 15 står i begrunnelsen.
(2) Rollen statsråd er et eget rollebegrep, og forekomstene med lesningen `rolle_statsrad` peker på det, ikke på organet. Rollen knyttes til organet
med `G har_medlemmer` (juristmålingen j3: samme form som domstolloven § 3 første ledd, fasiten u11 «Høyesterett har_medlemmer dommer»; først bygget
som `G del_av` rollen → statsrådet, men `del_av` i §4.3 punkt 7 gjelder en stilling ved organet, ikke medlemmene). Skriveveien godtok ikke en rolle
som til-node på G; nå gjør den det **bare for `har_medlemmer`** (`Strukturkanter.TilBegrep`). `har_organ` og `del_av` til en rolle avvises som før.
Det betyr også at fasitens `har_medlemmer` → rolle (domstolloven u11, u19, u25, u39) nå kan lastes; før ble de avvist av valideringen.
Rollebegrepet bindes bare via regel 4 eller av et menneske: «statsråd» i ubestemt form betyr nesten alltid organet eller beslutningsformen (254 av
364 forekomster har «i» foran, juristmålingen j2). Lasteren og aktørkøen slår opp et helt aktørnavn mot termen, så bare en aktørfrase som er
nøyaktig «statsråd», treffer rollen; om ordet trenger en ordsperre som «staten», er ikke avgjort.

«regjeringen» er IKKE navneform for statsrådet eller Kongen i statsråd. Ordet blir en **generisk navneform** (grunn `generisk`, ingen aktør, som
«departementet»), slik at hver forekomst kan tagges. Grl. § 32 første ledd kontrolleres også (hjemmelen for «Regjeringens res.»).

**Tagg per forekomst** (migrasjonen `ForekomstbindingOgLesning`). Juristens tre vilkår fra runde 2 er bygget generelt i oppslaget, ikke bare for
«regjeringen»:
1. **En tagg for én forekomst har samme status som en binding.** `navneform_bindinger.tekst_tagg_id` peker på taggen, og bindingen er spennet for
   den ene forekomsten, med godkjenning, gyldighet, hjemmel og kunnskapsstatus som andre bindinger. Den følger verket fordi taggen flyttes ved
   resynk (quoteSelector, docs/05 §3.1); blir taggen ikke flyttet entydig, gjelder bindingen ikke i den nye versjonen og står i lista over
   bindinger som ikke kan flyttes. Ingen ny bindingstype per tegnposisjon: spennet er en tagg som alt finnes. `paragrafspenn_json` er `[]`
   (CHECK `ck_navneform_bindinger_forekomst_spenn`).
2. **Taggen går foran nodens binding**, og **er bare noen av forekomstene i noden tagget, er svaret «flertydig»** (`LosOppAsync(…, taggId)`):
   oppslaget for en forekomst uten vurdert tagg, og for noden som helhet, gir `flertydig` når en annen forekomst i noden har en vurdert tagg.
   Har alle forekomstene vurderte tagger med samme svar, er det nodens svar; ulike svar gir `flertydig` for noden og hvert sitt svar per tagg.
   Forekomstene i noden er taggene av navneformen i noden (en forekomst uten tagg kan ikke ses, som i §5.8).
3. **Ordlydsreglene settes som tagger** (under).

Bare vurderte forekomstbindinger (godkjent eller faglig vurdert) teller, som for bindinger. Finnes ingen i noden, er oppslaget nøyaktig det samme som
før. Ny status `ikke_aktor`: en vurdert tagg sier at ordet her ikke er en aktør; lasteren gir årsaken `aktor_ikke_aktor` og ingen kobling.

**Lesningen** (`navneform_bindinger.lesning`, lukket liste `Forekomstlesninger`): `fremmed_stat`, `generisk_konvensjonsstat`, `ikke_aktor`,
`funksjon` og `slutning` har ingen referent (CHECK `ck_navneform_bindinger_referent_en`); `rolle_statsrad` har rollebegrepet «statsråd» og
`regjeringens_resolusjon` Kongen i statsråd som referent. En `slutning` kan ikke godkjennes som den er (CHECK og tjenesten): et menneske avviser
den og registrerer forekomsten med referenten.

**Ordlydsreglene** (`RegjeringenOrdlydsregler`, kode, ikke data), prøvd i denne rekkefølgen; den første som slår til, gjelder:

| Regel | Kode | Eksempel | Kunnskapsstatus, hjemmel |
|---|---|---|---|
| 1 Fremmed stat | `fremmed:regjeringen_i_stat`, `:nasjonalitet`, `:genitiv`, `:regjeringen_for`, til sist `:sanksjonstittel` | «regjeringen i Republikken Ungarn», «den syriske regjeringen», «Belarus' regjeringen», «Regjeringen for Det Forente Kongerike» | tekstfunn i noden; fortolkning for tittelregelen |
| 2 Generisk konvensjonsstat | `generisk:konvensjonsstat`, `generisk:skjemamal` | «regjeringen i den staten hvis flagg …», «i en annen stat som er part», «den regjeringen som …», «regjeringen i ... (statens offisielle betegnelse)» | fortolkning i noden |
| 3 Ikke aktør | `ikke_aktor:nettsted`, `:avtaletittel`, `:navn` | «regjeringen.no», «Avtale mellom regjeringen i Kongeriket Norge og …», «Regjeringens sikkerhetsutvalg» (lukket liste, ikke prefiks) | tekstfunn i noden |
| 4 Rollen statsråd | `rolle:medlem_av`, `rolle:regjeringens_medlemmer` | «medlemmer av Stortinget og regjeringen», «medlemmer av Kongehuset, Stortinget, regjeringen, Høyesterett», «regjeringens ordinære medlemmer»; ikke «statsråder … i regjeringen» (r14) | fortolkning, Grl. § 15 første ledd (begrunnelsen: § 72 tredje ledd nr. 1 og 3, § 62 annet ledd, § 82 første ledd) |
| 5 Funksjonen | `funksjon:styret_av_riket` | «føre/forestå/tiltre/ivareta/bestyre/anordne regjeringen» | fortolkning i noden (ordlyd, forarbeider: Dok. 19) |
| 6 «Regjeringens res.» | `resolusjon:grl_32` | «Regjeringens res. av 5. november 1999», «opprettet ved regjeringens resolusjon» (`FastsattAvTolker.ErRegjeringensResolusjon`) | fortolkning, Grl. § 32 første ledd |

Alt annet er `slutning`: kunnskapsstatus uavklart, ingen referent, begrunnelsen merket [slutning], og signalordene («legge fram for», «fremme sak
for», «rapportere til» …) bare som opplysning i kommentaren. Det gjelder også «Regjeringen skal legge fram for Stortinget …»: hvem plikten ligger
hos, er ikke avgjort (Johann 2026-11-20). [ENDRET etter juristmålingen m1] Ordlyden prøves før sanksjonstittelen, så «den syriske regjeringen» i
en sanksjonsforskrift er tekstfunn; tittelregelen tar resten, også den russiske «regjeringens resolusjon» før regel 6.

**Skrivingen** (`POST /api/regjeringen[?skriv=true][&medForekomster=false]`): tørrkjøring er standard, idempotent (statsrådet har fast id; en tagg
og en forekomstbinding som finnes, skrives ikke på nytt; et avvist forslag foreslås ikke på nytt). Taggen eies av rettskildens ansvarlige
departement, som i `AktoridentitetTjeneste` (`TaggForekomstAsync`, skilt ut fra `TaggSpennAsync`). Alle forekomstbindinger er
`maskinelt_foreslatt` med oppdagelseskilde `monster:regjeringen-<lesning>`. Hovedøkta kjører migrasjonen og skrivingen etter fletting.

**Målt 2026-11-20.** Den delte basen ble bare lest: nodene med ordet er de samme som i kopien (239 noder, samme md5 over rettskilde, eId og tekst,
READ ONLY). Kopien `regelide_regjeringen` (pg_dump av delt base) gav gjennom API-et:

| Lesning | Forekomster | Regler |
|---|---|---|
| fremmed stat | 21 | i stat 5, nasjonalitet 11, genitiv 2, «regjeringen for» 2, sanksjonstittel 1 |
| generisk konvensjonsstat | 24 | konvensjonsstat 21, skjemamal 3 |
| ikke aktør | 15 | nettsted 2, avtaletittel 4, navn 9 |
| rollen statsråd | 25 | «medlem av» 20, «regjeringens medlemmer» 5 |
| funksjonen | 8 | |
| «Regjeringens res.» | 5 | |
| **regler i alt** | **98** | |
| slutning | 170 | |
| **sum** | **268** (239 noder, 97 rettskilder) | |

- **Tagget:** 254. 14 forekomster i to kilder («Endr. i instruks for håndtering av bygge- og leiesaker» 6, «Endr. i instruks om håndtering av
  bygge- og leiesaker» 8) har ingen ansvarlig departement i katalogen som kan eie taggen, og får verken tagg eller forekomstbinding. [Johanns
  avgjørelse 2026-11-20 på PR #489] De blir stående utagget og vises som hull i rapporten; ingen eier gjettes. 0 kollisjoner med andre tagger.
- **Flertydig hvis regeltaggene godkjennes og slutningene ikke** (vilkår 2): 5 forekomster i 4 noder (EØS-transportforskriften art. 11 nr. 3,
  miljøvernkonvensjonen art. 11, avgraderingsreglementet § 2 annet ledd (2), samfunnssikkerhetsinstruksen kap. VIII). Noder med ulike svar: 8
  (de 4 og 4 avtaletitler der den norske parten er avtaletittel og den andre fremmed stat). 25 noder har mer enn én forekomst.
- Tørrkjøringen og første skriving gav de samme tallene (statsrådet, navneformen, aktørtypen, G-kanten og «regjeringen» `opprettet`, 254 nye
  forekomstbindinger); andre skriving gav bare `finnes`.

**Andre navneformer, før og etter skrivingen i kopien:** standardregel-dekningen for «kommunen» (519 av 533), «departementet» (1 489 Lovdata, 34
utgått navn, 13 ikke løst, 7 flertydige av 1 543), «statsforvalteren» (297 av 324) og «fylkeskommunen» (175 av 189) er identisk; ordsperren for
«staten» (1 932 gjelder, 579 sperret) er identisk; de 3 eksisterende bindingene og oversikten for de fire generiske ordene er uendret. Aktørkøen gikk
fra 189 til 188 navn: «regjeringen» (2 forekomster) rutes nå som generisk ord. Oppslaget for andre navneformer går samme vei som før, fordi ingen av
dem har forekomstbindinger (testet i `RegjeringenTjenesteTests`, og hele Data- og Api-suiten for de berørte klassene er grønn).

**Juristmålingen** (`data/fasit/strukturmodell/regjeringen/maling-486/`, CLAUDE.md §23): 20 av 98 regeltagger, stratifisert per regel (seed 486).
Runde 1: 19 holder, 1 innvending (m1, lav: kunnskapsstatusen for «den syriske regjeringen» i en sanksjonsforskrift skulle vært tekstfunn). Svar:
begge aksepteres (m1: rekkefølgen i regel 1; m12–m15: rollebegrunnelsen med Grl. §§ 62, 72 og 82). Runde 2: juristen godtar begge. Ingen uenighet
igjen.

**Juristmålingen etter Johanns avgjørelser** (`maling-486/b/`, j1–j4): j1 (navneformen med § 12 første ledd, oppretting, fortolkning) og j4
(forekomstene peker på rollebegrepet) holder; j2 (rollebegrepet, § 15 tekstfunn) holder, med merknaden om ubestemt «statsråd» over; j3 (middels):
`G har_medlemmer` fra statsrådet til rollen, ikke `del_av`. Modellereren aksepterte alle (`b/svar.json`). Ingen uenighet igjen.

**Kaldsjekket på nytt 2026-11-20** i en ny kopi `regelide_regjeringen` (API 5687, web 5373): samme fordeling (98 regeltagger, 170 slutninger, 14
utagget), tørrkjøring = første skriving, andre skriving bare `finnes`, andre navneformer uendret og aktørkøen 189 → 188 som før. Aktørsiden for
statsrådet viser hjemmelen Grl. § 12 første ledd («Navneform med hjemmel for aktøren», fortolkning, oppretting) og «har medlemmer fra statsråd»;
Grl. § 72 tredje ledd nr. 1 lenker til rollebegrepet «statsråd». Kopien er slettet.

**Avgjort av Johann 2026-11-20 (PR #489):** hjemmelen § 12 første ledd som oppretting; rollebegrepet «statsråd»; de 14 forekomstene uten eier
står utagget som hull; plikten i «legge fram for Stortinget» er fortsatt slutning. **Ikke avgjort:** hvem plikten ligger hos (slutning til da), og
om «statsråd» trenger en ordsperre.

[ENDRET, 2026-11-25] Prosjekteieren avgjorde ordsperren for «statsråd» og «statsrådet» (§5.19.2) og tagg per forekomst (§5.19.3).

#### 5.19.2 «statsråd»: ordsperre (Refs #486, PR 1, bygget 2026-11-25)

**Hvorfor.** Ordet «statsråd» betyr tre ting: organet statsrådet, møtet der Kongen i statsråd beslutter, og rollen statsråd. Rollebegrepet
«statsråd» og navneformen «statsrådet» for organet finnes (§5.19.1). Uten sperre kan en forekomst om organet eller møtet kobles til rollen, og
«i statsrådet» om møtet kobles til organet. Prosjekteieren ga klarsignal 2026-11-25 etter juristrunden i `data/fasit/strukturmodell/statsrad/`
(to runder, ingen uenighet igjen), og valgte samme dag sperre (PR 1) og positiv tagg per forekomst (PR 2, §5.19.3).

**Sperren** (`Ordsperrer`, kode, ikke data, samme mønster som «staten» i §5.19). For **«statsråd»** sier den når ordet IKKE betyr rollen:

| Grunn | Kode | Eksempel |
|---|---|---|
| «i» rett foran | `i_foran` | «Kongen i statsråd», «vedtak i statsråd», «behandling i statsråd» |
| intetkjønn foran | `intetkjonn` | «det samlede statsråd» (Grl. § 15), «sitt statsråd» (§ 21), «et statsråd» |
| møtet | `motet` | «avholdelse av (beslutningsdyktig) statsråd», «et beslutningsdyktig statsråd», «hvert statsråd», «forberedende statsråd», «trekkes fra statsråd»; «fra» bare uten et navn etter («fra statsråd Jan Christian Vestre» er rollen) |
| konvensjonstekst | `konvensjonstekst` | «vedkommende statsråd … i virksomhetslandet» (nordisk miljøvernkonvensjon art. 11) |

For **«statsrådet»** sier den når ordet IKKE betyr organet: «i statsrådet» (`i_foran`, men ikke «sete i statsrådet») og «utenfor statsrådet»
(`utenfor_foran`, Grl. § 14), som er møtet der Kongen i statsråd beslutter (Grl. §§ 20, 28, 30), og konvensjonstekst. Kjent pris (juristrunden,
a2): Regjeringsinstruksen § 1 («I statsrådet, som består av …») og Grl. § 27 («nærværende i statsrådet») sperres selv om de kan leses som
organet. Sperren er konservativ: den gir ingen tagg og ingen kobling, aldri en feil kobling. Sammensetninger («statsrådsprotokollen»,
«fagstatsråds») er ikke treff, og bindestrek rett foran er ikke ordgrense (`AktoridentitetTjeneste.HeleOrd`).

**Konvensjonsoverskriften** (`Ordsperrer.ErKonvensjonsoverskrift`) treffer nå også et sammensatt ord på «konvensjon» fulgt av av/om/mellom/til
(«Miljøvernkonvensjon av 19. februar 1974, mellom Danmark, Finland, Norge og Sverige»). Regelen er felles med «staten»; i korpuset treffer
utvidelsen bare den ene overskriften, og målingen av «staten» er identisk før og etter (under).

**Fire brukssteder:**
1. **Taggingen av aktører** (`SikreTreffAsync`): som før, nå også for «statsrådet» (en sperret forekomst tagges ikke og telles som `Ordsperre`).
2. **Lasteren** (`StrukturforslagTjeneste`): sperren gjelder nå også når referenten er et begrep, ikke bare en aktør. En aktør med tekstformen
   «statsråd» i et ledd der alle forekomstene er sperret («vedtak i statsråd»), gir årsaken `aktor_ordsperre` og ingen kobling til rollen.
3. **Rutingen** (prosjekteierens avgjørelse 2026-11-25): en sperret forekomst rutes til aktørkøen, så et menneske avgjør, og ikke til det
   kjente ordet (rollen). Det gjelder aktørkøen (`KoForekomst.Ordsperre`, `Aktorkoregler.MedOrdsperre`) og begge sveipene
   (mønstersveipet og KI-sveipet). Det gjelder alle ord med sperre, også «staten».
4. **Taggingen av begrepsforekomster** (`BegrepsforekomstTjeneste`, de andre forekomstene i kilden når en definisjon godkjennes): samme
   ordgrense som aktørtaggingen (før ``, som regnet bindestrek som ordgrense) og ordsperren.

**Målingen:** `GET /api/ordsperre/maling?term=statsråd` (og `statsrådet`, `staten`).

**Målt 2026-11-25 i kopien `regelide_statsrad`** (pg_dump av den delte basen; API 5587):

| | «statsråd» | «statsrådet» |
|---|---:|---:|
| Forekomster (hele ord) | 364 i 304 noder, 127 kilder | 47 i 40 noder, 4 kilder |
| Bindestrek rett foran | 0 | 0 |
| «i» rett foran | 254 | 13 |
| «utenfor» | | 1 |
| intetkjønn | 4 | |
| møtet | 6 | |
| konvensjonstekst | 1 | 0 |
| **Sperret** | **265** | **14** |
| Gjelder | 99 (rollen) | 33 (organet) |

Før og etter i samme kopi: «staten» identisk (2 511 / 2 271, sperret 579 med konvensjonstekst 81, gjelder 1 932), aktørkøen identisk (1 211
ventende, 188 navn, samme fordeling per rute), og tørrkjøringen for «regjeringen» identisk (98 regeltagger, 170 slutninger). Ingen tagger eller
bindinger er endret (12 tagger på «Kongen i statsråd», 25 forekomstbindinger med `rolle_statsrad`): PR 1 skriver ingenting.

#### 5.19.3 «statsråd»: tagg per forekomst (Refs #486, PR 2, bygget 2026-11-26)

**Hvorfor.** Prosjekteieren valgte 2026-11-25 alternativ (b): sperre (§5.19.2) og positiv tagg per forekomst, etter mønsteret fra «regjeringen»
(§5.19.1) og med juristens tre vilkår for tagger og bindinger.

**Modellen.** «statsråd» blir en **generisk navneform** (grunn `generisk`, ingen aktør), som «regjeringen», og hver forekomst av ordet (alle
bøyninger, `StatsradOrdlydsregler.Ordet`) får en tagg og en forekomstbinding med lesning, som `maskinelt_foreslatt`. Rollebegrepet «statsråd» og
navneformen «statsrådet» for organet står uendret. Også forekomstene av «statsrådet» tagges mot den generiske navneformen: en tagg mot organets
navneform ville koblet forekomsten til organet straks, uten vurdering. Forekomstene i «Kongen i statsråd» tagges ikke (aktørens navneform), og
rene endringsvedtak tagges ikke (som sveipene; juristmålingen t3). To nye lesninger (migrasjonen `StatsradLesninger`, bare CHECK):
`kongen_i_statsrad` (referent Kongen i statsråd) og `statsradet` (referent organet statsrådet).

**Ordlydsreglene** (`StatsradOrdlydsregler`, kode, ikke data), prøvd i denne rekkefølgen:

| Regel | Kode | Lesning | Hjemmel, kunnskapsstatus |
|---|---|---|---|
| «Kongen i statsråd(s)» | `dekket:kongen_i_statsrad` | ikke tagget | navneformen |
| konvensjonstekst | `generisk:konvensjonstekst` | generisk konvensjonsstat | noden, fortolkning |
| «i statsråd» med beslutningsord (behandl-, vedta-, avgj-, beslutt-, truffet, fattet, oppnevn-, utnevn-, resolusjon), ikke i en kilde om krig | `kongen:i_statsrad` | Kongen i statsråd | Grl. § 28 første ledd (og § 30 annet ledd i begrunnelsen), fortolkning |
| tittel foran navn («Statsråd Kallmyr») | `rolle:tittel_navn` | rollen; ingen kant avledes | noden, tekstfunn |
| «det samlede» / «sitt» foran | `organ:intetkjonn` | organet | Grl. § 12 første ledd, fortolkning |
| sideordning med «statsminister»/«embetsverk», rolleord foran | `rolle:sideordning`, `rolle:rolleord` | rollen | noden, tekstfunn |
| «statsrådet(s)», ikke «i/utenfor statsrådet» | `organ:statsradet` | organet | noden, tekstfunn |
| bestemt form og flertall | `rolle:bestemt_flertall` | rollen | noden, tekstfunn |
| «lov/forskrift … om pensjonsordning for statsråder» | `ikke_aktor:lovtittel` | ikke aktør | noden, tekstfunn |

Alt annet er `slutning` (kunnskapsstatus uavklart, ingen referent, grunnen i kommentaren): møtet («hvert statsråd», «avholdelse av statsråd»),
bare «et statsråd» (juristmålingen t2), «i statsråd» i en kilde om krig (suksesjonsforskriften §§ 5 og 6: kongen kan være borte, Grl. §§ 13 og 41),
og «i statsrådet» og «utenfor statsrådet» (møtet).

**Skrivingen** (`POST /api/statsrad[?skriv=true][&medForekomster=false]`): tørrkjøring er standard og idempotent, som for «regjeringen». Krever
statsrådet og rollebegrepet (`POST /api/regjeringen?skriv=true`) og Kongen i statsråd; mangler en, får lesningen ingen binding, og det står som hull.

**Målt 2026-11-26 i kopien `regelide_statsrad`** (ny pg_dump av den delte basen, migrasjonen kjørt i kopien, API 5587):

| | Forekomster |
|---|---:|
| Alle forekomster av ordet (uten sammensetninger) | 529 |
| i rene endringsvedtak (ikke tagget) | 8 |
| i «Kongen i statsråd» (ikke tagget) | 241 |
| Rollen statsråd (tittel 71, rolleord 24, sideordning 2, bestemt form og flertall 82) | 179 |
| Organet statsrådet («statsrådet» 53, «det samlede»/«sitt» 3) | 56 |
| Kongen i statsråd | 11 |
| Ikke aktør (lovtittel) | 9 |
| Generisk konvensjonsstat | 1 |
| Slutning | 24 |
| **Tagget med forekomstbinding** | **278** (2 uten eier: Instruks for KRU, Vedtak om ASDs forskriftsverk; hull) |

- Flertydig hvis regeltaggene godkjennes og slutningene ikke (vilkår 2): 13 forekomster i 13 noder. 0 kollisjoner med andre tagger.
- Tørrkjøringen og første skriving gav de samme tallene; andre skriving bare `finnes`. Tagger 1 158 → 1 436 og bindinger 257 → 535 (+278).
- Før og etter skrivingen i samme kopi: «staten» identisk, tørrkjøringen for «regjeringen» identisk (rapporten viser nå også de to nye lesningene
  med 0), aktørkøen identisk (1 211 ventende, 188 navn, samme fordeling per rute).

**Juristmålingen** (`data/fasit/strukturmodell/statsrad/maling-pr2/`, CLAUDE.md §23): 20 av 285 forekomstbindinger i første skriving,
stratifisert per regel (frø 48602). Runde 1: 17 holder, 3 innvendinger (lav, samme årsak: begrunnelsen for Kongen i statsråd skulle vise til
Grl. § 30 annet ledd, ikke bare § 28), ingen feil lesning, referent eller kunnskapsstatus; juristen leste alle 285 og fant ingen motbeksempler.
Svar b1–b5: § 30 annet ledd i begrunnelsen; bare «et» blir slutning (t2); rene endringsvedtak tagges ikke (t3, 7 bindinger færre); ingen
kanter avledes; tallene fra en ren kopi. Runde 2: juristen godtar alle. **Ingen uenighet står igjen.**

### 5.20 Hjemmelsstatus: statusen per hjemmel og maskinregelen (#472 PR 1, bygget 2026-11-20)

[Ny, Johanns avgjørelser 2026-11-18 i #472, etter fase 1 og to juristrunder] Spørsmålet: «Hvilke hjemler har forskriften, hvilke av dem er
opphevet, av hvilken bestemmelse, og er forskriften videreført?» Johann 2026-11-06: en forskrift kan stå på en opphevet hjemmel. Lovdata viser
alle disse forskriftene som gjeldende, så svaret er alltid en lesning av premissene, aldri en statusendring. #445 er slått sammen inn i #472.

**Tabellen `hjemmelsstatus`** (`Hjemmelsstatus.cs`, migrasjonen `Hjemmelsstatus`): én rad per rad i `rettskilde_hjemler`, avledet og skrevet på
nytt av maskinregelen. Importtabellen røres ikke. Feltene:
- **rolle** (normalisering etter en navngitt regel i `rolle_regel`, ellers NULL = ikke vurdert): `materiell` (hjemmelsteksten nevner loven etter
  «med hjemmel i»), `kompetanseledd` (hjemmelen er selv et delegeringsvedtak, DEL-basen eller tittelen; vedtaket står etter «jf.»; Grl. § 12),
  `overgangsgrunnlag` (bestemmelsen står i en paragraf med «overgang» i overskriften), `gjenstand` (ressortvedtak etter Grl. § 12 der
  hjemmelsteksten ikke nevner loven, S08);
- **status**: `aktiv`, `opphevet` (uten funnet videreføring), `opphevet_bestemmelse` (merket opphevet i en gjeldende lov; videreføringen står i
  endringsloven og er ikke undersøkt, R5), `viderefort`, `videreforing_utlopt`, `erstattet` (et opphevet kompetanseledd der vedtaket som opphever
  det, selv tildeler kompetanse), `gjenstandslos` (eget merke, Johanns avgjørelse (5)), `ukjent` med `ukjent_grunn`
  (EN, END, E3, INGEN, eId ikke funnet, opphevingen ikke i kraft);
- **bevistrinn** for en oppheving lest av teksten: E1 (hel opphevingssetning i en kilde med målet i «Endrer»), E1u (utvidet form: passiv,
  «til» etter nummeret, hele noden når tittelen har punktum), E2 (uten «Endrer», med vakten), EN_LTI (setningen står bare i den kunngjorte
  teksten i Norsk Lovtidend avd. I, Johanns avgjørelse (3));
- **opphevet av**: rettskilde, node (NULL når sitatet er fra Lovtidend), eId, sitat ordrett, dato (ikrafttredelsen til kilden, dokumentnivå, R2);
- **videreføring**: rettskilde, node, eId, sitat, form V1–V4 (V1 #429s `Videreforingssetning`, V2 utvidet ordform, V2a i en annen lov eller en
  overgangsforskrift, V3 generisk, V4 kortnavn), forbehold, tidsfrist og dekning (`dekket`, `dokumenttype_ikke_nevnt`,
  `avgrensning_ikke_kontrollert`). En avgrensning som ikke dekker hjemmelens paragraf («kapittel 4a og § 7-9», S12), er ikke et gyldig bevis;
- **erstattet av**, **premissmangel** («ikraftsetting av opphevingsbestemmelsen ikke kontrollert» når loven kan settes i kraft til ulik tid),
  **kunnskapsstatus** og proveniensen (`regel` `monster:hjemmelsstatus`, `regelversjon`, `beregnet_av`, `beregnet_tidspunkt`).

Kunnskapsstatus per hjemmel: aktiv og gjenstandsløs `normalisering`; opphevet `tekstfunn` (EN_LTI `eksternt_dokumentert`); videreført
`tekstfunn` (V3/V4 `normalisering`), men `fortolkning` med forbehold eller når dekningen ikke er `dekket`; erstattet `fortolkning`; ukjent
`uavklart`.

**Samlet status lagres ikke** (#345). `HjemmelsstatusSamlet` regner den ut ved oppslag, med svakeste premiss (§4.6) og rekursjon:
1. Premissene er hjemlene med rolle materiell eller NULL; er det ingen, kompetanseledd og overgangsgrunnlag. Gjenstand teller aldri.
2. En hjemmel som selv er en gjeldende forskrift, arver forskriftens samlede status (R1). En syklus gir ukjent. «Blandede hjemler» og
   «uavklart» arves som ukjent.
3. Én premiss ukjent → **ukjent** (den strenge varianten).
4. Alle faller → **hjemmel opphevet, videreføring ikke funnet** (mulig bortfalt), eller **videreføringen er utløpt** når alle er utløpt.
5. Noen faller og noen bærer → **blandede hjemler**, men **uavklart** når alle som bærer har rolle NULL (runde 2 R1). Delen pekes ikke ut (R6).
6. Ellers **videreført** eller **aktiv**.

Kunnskapsstatusen er det svakeste premisset, og aldri sterkere enn `fortolkning` når en hjemmel faller (Lovteknikk og lovforberedelse pkt. 7.3.5).

**Maskinregelen** (`HjemmelsstatusRegel`, `POST /api/hjemmelsstatus/maskinregel`): tørrkjøring som standard, `?skriv=true` skriver tabellen,
`?lovtidend=false` lar være å laste ned arkivet, `?medRader=true` og `?rettskildeId=` (med forskriftene den bygger på). Rapporten teller per
status, bevistrinn, ukjent-grunn, rolle, videreføringsform, dekning og kunnskapsstatus, referanseradene (AK 4), Lovtidend-oppslaget, og den samlede
statusen for gjeldende primære forskrifter med minst én hjemmel, med rene endringsvedtak (#446) og prefiks for seg.
`GET /api/rettskilder/{id}/hjemmelsstatus` gir radene og den samlede statusen til rettskildesiden (docs/09 §56).

**Tekstlesingen er delt** (`Hjemmelstekstlesing`): passiv, «til», hele noden, vakten mot et mål i tittelen til noe annet, og videreføringsformene.
[LÅST, oppdraget for PR 1] De er IKKE koblet inn i R8/R9 i #429; det er PR 3. `Opphevingskontroll` tar bare målmønsteret utenfra (lov uten
nummer), med samme svar for R8 og R9 (Pr3- og Pr4-testene er grønne).
[LØST, #472 PR 3, 2026-11-24] Koblet inn. Dette er nå delt mellom hjemmelsstatusen og maskinregelen for utgåtte aktører:
- **Lesingen av én tekst** (`Hjemmelstekstlesing.LesOppheving`): hel setning, ellers passiv, «til» etter nummeret og hele noden når tittelen
  har punktum, og alt gjennom vakten. R8, R9 og målvedtaket bruker den. En hel setning går foran den utvidede formen, som E1 går foran E1u.
- **Målet** (`Hjemmelstekstlesing.Mal`): også en lov uten nummer («lov 21. februar 1930 om skifte»). R9 leser den nå.
- **Formelen i foreldrenoden** (`Hjemmelstekstlesing.MedForelderformel`): én funksjon for hjemmelsstatusen (korpus og Lovtidend) og R9.
  R8 leser den fortsatt ikke (#429 PR 4 (1c)). [ENDRET, prosjekteierens avgjørelse 2026-11-24] R8 leser den også (se #429-avsnittet).
- **Videreføringen** (`Hjemmelstekstlesing.Videreforinger`): V1, V2, V4 og V3 (også bokmål «regler som blir opphevet») i samme rekkefølge.
  R9-hintet leser alle nodene i den opphevende loven, ikke bare nodene med et oppheve-ord. V2a (en annen lov) er ikke med i R9, fordi R9 leser
  den opphevende loven.

Det som fortsatt er ulikt, er kravene rundt teksten, ikke lesingen: R8 og R9 krever «Endrer» (hjemmelsstatusen godtar også E2 med vakten), R8
holder SF og NL utenfor, R9 godtar bare en lov som opphever, og ingen av dem leser Lovtidend.

**Vakten utvidet** (PR 3). Da vakten ble koblet inn i R8, falt 8 av 46 kilder ut av kildefeilkøen, sju av dem kontrollert som hele opphevinger
av juristen i #429 måling 3 (den åttende, 1991-10-24-742, var «usikker»). Vakten leste dem som et mål i tittelen til noe annet. To former er
lagt til. Den gamle vakten gjelder fortsatt, så tillegget kan bare gjøre flere setninger godtatt:
- **Liste av hele dokumenter**, også uten nummer, med nummerering eller loddstrek: «oppheves følgende vedtak: 4.1. | Vedtak 18. juli 2013
  nr. 921 om … 4.4. | Vedtak 30. juni 2006 nr. 735 …» (FOR-2018-06-04-810 kap. 4), «avløser kgl.res. 12. desember 1997 – Retningslinjer …, og
  kgl.res. 18. april 2008 nr. 388» (FOR-2015-06-19-703). Bare målets eget ledd leses. Hvert ledd foran må ha egen dato, og teksten foran
  lista må være tom eller «følgende vedtak/forskrifter/…», uten delmarkører («følgende bestemmelser:», FOR-2010-06-16-820).
- **Beskrivelse og identifikasjon:** «oppheves: Delegering av myndighet … § 22, fastsatt ved kgl.res. 17. januar 2003 nr. 38»
  (FOR-2008-04-11-337 kap. VI), «oppheves departementets delegering av myndighet til Sentralenheten ved vedtak 2. februar 2012 nr. 1490»
  (FOR-2022-12-22-2499). Beskrivelsen må begynne med et dokument og ha ingen annen dato. Tittelen leses ikke (#429 PR 4 (1a)). Den svake
  formen «forskrift om … av ‹dato›» godtas bare når beskrivelsen ikke nevner et annet dokument. Et paragrafspenn etter målet («… § 1 til § 9»,
  FOR-1978-12-22-4) gir avvisning som før.

Målt mot kopien `regelide_472pr3` (alle setninger i gjeldende primærkilder som nevner et mål med et oppheve-ord): 207 avvisninger før, 93
etter. Alle de 114 som ble godtatt, er gått gjennom for hånd. Ingen ble avvist som var godtatt før. Virkningen på hjemmelsstatusen er én rad:
FOR-1984-03-16-681 er nå opphevet (E2) av FOR-1991-05-31-349 («Forskriften erstatter forskrift om støysertifisering av sivile luftfartøyer
av 16. mars 1984 nr. 681.»), og én forskrift går fra «ukjent» til «uavklart». Med Lovtidend: aktiv 21 545, videreført 1 376, ukjent 1 204,
opphevet 679, og vakten avviste 33.

Endringer fra fase 1 som var nødvendige for riktige tall (PR 1):
- vakten godtar utstederen mellom dokumenttypen og datoen («Kongelig resolusjon fra X-departementet av …», AK 7);
- V3 godtar bokmålsformen «regler som blir opphevet» (uhl. 2024 § 17-3; uten den sto 465 rader til uhl. 2005 som opphevet uten videreføring);
- Lovtidend-teksten leses også i endringsblokkene (`article.change`/`document-change`), som parseren bevisst hopper over i konsolidert tekst. I
  den kunngjorte uhl. 2024 står opphevingen av uhl. 2005 nettopp der (`data-repeal-part="lov/2005-04-01-15"`). Parseren er ikke endret.

**Tørrkjørt mot den delte basen 2026-11-20 (bare lesing, `default_transaction_read_only=on`, Lovtidend fra Lovdatas API), mot fase 1 (før
juristens rettinger):**

| | Fase 1 | PR 1 |
|---|---|---|
| Hjemmelsrader (alle, også eldre versjoner) | — | 25 011 |
| Referanserader for gjeldende primære forskrifter | 3 206 | 3 206, alle `entitetsstatus = gjeldende`, **0 aktive** (AK 4); 34 aktive via en fulgt endringslov |
| E1 / E1u / E2 | 1 109 / 20 / 55 | 1 153 / 20 / 55 (+8 dokumenter fra formelen i forelderen og vakten, +19 fra fulgte endringslover) |
| EN | 1 176 | 258 igjen; 892 rader lest i Lovtidend (EN_LTI). 26 av 110 EN-dokumenter løst; 93 av 109 kilder finnes i arkivet |
| END / E3 / INGEN | 190 / 167 / 489 | 138 / 166 / 490 (34 fulgt til en gjeldende lov) |
| Opphevet med tekstbevis (rader / dokumenter) | 1 184 / 154 | 2 120 / 214 |
| Status per hjemmel (alle rader) | — | aktiv 21 545, videreført 1 376, ukjent 1 205, opphevet 678, opphevet (bestemmelse) 141, utløpt 44, erstattet 18, gjenstandsløs 4 |
| Rolle | — | materiell 16 279, NULL 5 675, kompetanseledd 2 611, overgangsgrunnlag 380, gjenstand 66 |
| Videreføringsform | 650 rader | V3 747, V1 675, V2a 36, V4 33, V2 28; dekket 1 010, dokumenttype ikke nevnt 506, avgrensning ikke kontrollert 3 |
| Forskrifter med hjemmel | 5 595 | 5 595 |
| Samlet: aktiv | 4 001 | 4 013 |
| Samlet: videreført | 240 | 439 |
| Samlet: ukjent | 1 095 | 821 |
| Samlet: sovende → hjemmel opphevet, videreføring ikke funnet | 151 | 213 |
| Samlet: delvis sovende → blandede hjemler / uavklart | 108 | 74 / 25 |
| Samlet: videreføringen er utløpt | (i videreført) | 10 |
| Rene endringsvedtak (#446 = true), telt for seg | — | 98 (aktiv 72, ukjent 12, videreført 8, hjemmel opphevet 3, blandede 3); resten 5 497 er ikke klassifisert |
| Minst én hjemmel opphevet med tekstbevis | 637 | 913 |

Vakten avviste 34 setninger. Kjøretid 2 minutter med nedlasting.

**Ikke i PR 1:** funnundertypen og premissporten (PR 2: «Hjemmel opphevet, videreføring ikke funnet», vurderingspunktet «Ny hjemmel»), rettingene i
#429-koden (PR 3), og flagget ved Lovdata-resynk (`HjemmelEndretFlagg`). En resynk som lager nye hjemmelsrader, gir rader uten status til regelen
kjøres igjen. Funnene står som «oppdaget» til #446 er klassifisert og juristen har målt presisjonen (Johanns avgjørelse (4)). [Merknad, PR 2] Funnundertypen og premissporten er bygget, se §5.21.

#### 5.20.1 basedOn-rader som hjemmelsteksten ikke nevner, og kildefeilkøen (#504, prosjekteierens avgjørelse 2026-12-08)

[Ny, prosjekteierens avgjørelse 2026-12-08: klarsignal til #504] To punkter fra #472 PR 4.

**(a) En lov i basedOn som hjemmelsteksten ikke nevner, teller ikke som premiss** (juristens forslag). Lovdatas hjemmelsliste tar også med
hjemmelen bak en hjemmel. LTI/forskrift/2001-12-21-1552 (H16 i måling 1) og LTI/forskrift/2021-10-11-3043 er fastsatt «med hjemmel i forskrift … 1995
nr. 772 … § 3 første ledd», men basedOn har også barnevernloven 1992 § 1-2. Uten regelen var den opphevede loven den eneste premissen som telte.
- **Rollen `ikke_nevnt`** (regel `ikke_nevnt_i_hjemmelsteksten`) teller aldri, som gjenstand. Den settes bare når ingen annen regel har gitt rollen,
  og alle vilkårene holder (CLAUDE.md §8):
  1. hjemmelen er en lov, ikke Grunnloven;
  2. hoveddelen av hjemmelsteksten (foran «Tilføyd hjemmel», «Endret ved» og «Endret hjemmel») har et hjemmelsuttrykk og nevner en annen hjemmel
     for samme forskrift med dato;
  3. teksten nevner ikke loven med dato og nummer, ikke uten punktum, og ikke med datoen alene;
  4. teksten nevner ingen av kortnavnene kildene gir loven (også de tvetydige) og ikke tittelen.
- Ellers står rollen som NULL (ikke vurdert), og hjemmelen teller som før.
- **Rettet etter første kaldkjøring:** vilkår 2 og datoen alene i vilkår 3 kom til etter to falske treff.
  - «lov om luftfart av 16. desember 1960 § 9 b)» (SF/forskrift/1991-05-31-349) har ikke nummer.
  - «Hjemmel: Fastsatt ved kgl.res. 11. desember 1992. … Tilføyd hjemmel: Omorganiseringsvedtak …» (DEL/forskrift/1992-12-11-1050) nevner ikke
    den opprinnelige hjemmelen i det hele tatt.
  - Rettingen tok 47 av 770 rader ut. En annen lov med samme dato stopper også regelen, bevisst.
- Migrasjonen `RolleIkkeNevnt` endrer bare CHECK-en. Regelversjonen er `504-2026-12-08`. Testene står i `HjemmelBasedOnOgKildefeilTests`.

**(b) En forskrift som selv er opphevet, går til kildefeilkøen**, som R8 gjør (avsnitt 1 under «Rettingene» i §5.21).
- `HjemmelOpphevetFunnregel` oppretter kildefeilen med type `opphevet_av_annen_kilde` og mekanisme `monster:hjemmel-opphevet`.
- Står kilden der alt fra R8 i #429, brukes den raden, så kilden står der én gang.
- En kildefeil av samme type som et menneske har avvist, overstyrer lesingen, som i R8 (#429 PR 4, avgjørelse (4)). Det gjelder uansett hvilken
  regel som sendte den.
- Rapporten teller `tilKildefeil`, `kildefeilNye`, `kildefeilFinnesFraR8` og `r8OverstyrtAvAvvistKildefeil`.

**Vakten for kompetanseledd utenfor korpus** [Ny, måling 5, juristen og modellereren enige]. Når samlet status blir ukjent fordi et kompetanseledd
som teller, er en forskrift som ikke finnes blant de gjeldende (status ukjent, uten mål), forklares et lagret funn ikke bort
(`beholdt_kompetanseledd_ikke_funnet`, telt i `kompetanseleddIkkeFunnetBeholdt`).
- At forskriften mangler blant de gjeldende, er et tegn på at grunnlaget er falt, ikke på at funnet er feil. I05, I06, I14 og I17: forskriftene er
  opphevet, avløst eller utløpt.
- Vakten gjelder ikke rene endringsvedtak, fordi #446 går foran (I11).
- Funnet røres ikke, så teksten er den gamle. Den begrunner med lover som nå har rollen `ikke_nevnt` (åpent forslag).

**Kaldkjørt i kopien `regelide_test`** (CLAUDE.md §25, API på 5387, 2026-12-10), etter #503 (§5.21.1). Det er rekkefølgen for den delte basen.
Kjørt med `?skriv=true&oppfrisk=true`, så en ny kjøring. (Første kaldkjøring 2026-12-08 i `regelide_503` var uten vakten.)

| | Etter #503 | Etter #504 |
|---|---|---|
| Rolle `ikke_nevnt` | — | **723 rader** i 249 forskrifter (SF 320 rader, LTI 225, DEL 154, INS 24). Status: aktiv 582, videreført 67, ukjent 44, opphevet 20, opphevet bestemmelse 8, opphevet for nye tilfeller 2. Ingen status per hjemmel endres |
| Samlet: aktiv / ukjent / videreført | 4 136 / 693 / 321 | 4 091 / 748 / 315. Når den eneste aktive premissen faller ut, er premissen som står igjen, ofte ukjent (svakeste premiss) |
| Samlet: hjemmel opphevet / uavklart / blandede | 200 / 185 / 45 | 207 / 176 / 43. Utløpt 10 og opphevet for nye tilfeller 5 er uendret |
| #472, oppdaget | 396 | **391**: 6 forklart bort (samlet ukjent 4, aktiv 1, videreført 1), 5 beholdt av vakten, 1 nytt (LTI/forskrift/2000-11-01-1701, hjemmel opphevet), oppfrisket (2 uavklart → hjemmel opphevet) |
| Kildefeil fra «Hjemmel opphevet» | 0 | **26 nye**. 6 av de 32 forskriftene som selv er opphevet, sto der alt fra R8 i #429. Ingen avvist |
| Ny kjøring | — | 0 endrede statuser, 0 nye, 0 forklart bort, 0 oppfrisket, 0 nye kildefeil |

**Målt (måling 5, to juristrunder, `data/fasit/strukturmodell/juristrunde-472/maling-5/`):**
- (a) 26/29 (0,90, Wilson 0,74–0,96). Tallet gjelder både rollen og utfallet for funnet. Kontrollen (regelen slo ikke til) er 5/5, med 1 usikker.
  Feilene er to mønstre, og ingen av dem er bygget:
  - **B:** tittelen på en opphevet lov som ikke er i korpus, ses ikke av vilkår 4 (I07, I28). Anslått 2 av 723 rader.
  - **C:** loven er gjenstand for vedtakets eget innhold, men får `ikke_nevnt` (I09, I28).
- (b) 6/6 (Wilson 0,61–1).
- I runde 1, før vakten, var (a) 21/28. Ingen uenighet står igjen.

[Merknad] Telleren `undertypeEndret` teller lagrede funn som er forklart bort, men som regelen ville gitt en annen undertype. De gjenåpnes aldri
(§5.21).

### 5.21 Funnet «Hjemmel opphevet»: undertyper og premissporten (#472 PR 2, bygget 2026-11-24)

[Ny, Johanns avgjørelser 2026-11-18 og 2026-11-20 i #472] Hjemmelsstatusen fra §5.20 blir funn til vurdering i registeret fra §5.15. Lovdata viser
forskriftene som gjeldende, så funnet er alltid en lesning av premissene, aldri en statusendring. Funnet heter «Hjemmel opphevet, videreføring ikke
funnet» (mulig bortfalt), aldri «sovende».

**Kategori og undertyper** (`Funn.HjemmelOpphevet`, `HjemmelOpphevetFunnregel.Undertyper`, migrasjonen `HjemmelOpphevetFunn`). Undertypene er de
samme ordene som den samlede statusen:
- `hjemmel_opphevet`: alle hjemlene som teller, er opphevet uten funnet videreføring («Hjemmel opphevet, videreføring ikke funnet»);
- `blandede_hjemler`: minst én faller og minst én bærer;
- `uavklart`: som blandede, men de som bærer, har rolle som ikke er vurdert (juristrunde 2 R1). Egen undertype, ikke slått sammen med blandede, så
  navnet er det samme som i den samlede statusen;
- `videreforing_utlopt`: alle hjemlene som faller, er videreført med en frist som er passert;
- `gjenstandslos`: gjenstanden er opphevet (eget merke, avgjørelse (5)). Står bare når ingen av de andre undertypene gjelder.

Ukjent gir aldri funn. En hjemmel som selv er en forskrift med blandede eller uavklarte hjemler, arves som ukjent (svakeste premiss, Johann
2026-11-20). Det gjør `HjemmelsstatusSamlet` allerede, og en test holder det fast.

**Koblingene:** forskriften (`gjelder_bestemmelse`, uten eId), den opphevende bestemmelsen (`opphevende_bestemmelse`, ny rolle) og overgangsregelen
når den finnes (`videreforingsbestemmelse`, ny rolle: for en utløpt videreføring, og for hjemler som er videreført og bærer i blandede hjemler).
Er opphevingen lest i Norsk Lovtidend, står koblingen med ELI og eId uten node. Funnet står i forskriften: rettskildesiden til den opphevende loven
viser det ikke (som målvedtaket i §5.15).

**Påstanden** sier at Lovdata viser forskriften som gjeldende, hvilke hjemler som faller (slått sammen per hjemmelsdokument og opphevende setning,
med sitatet ordrett), at «ikke funnet» ikke betyr at videreføringen ikke finnes, og at om forskriften fortsatt har virkning, er en tolkning
(Lovteknikk og lovforberedelse pkt. 7.3.5). Premissmangelen fra hjemmelsstatusen (ikraftsettingen ikke kontrollert) står som egen linje.

**Premissporten** (`FunnTjeneste.LeggTilPremissmanglerHjemmelOpphevetAsync`). Manglene står også på et funn som bare er oppdaget, som R9:
- **«Ny hjemmel»** (`Funn.NyHjemmelOverskrift`): juristen sier om forskriften kan stå på en ny hjemmel som gir samme kompetanse, eller merker punktet
  «ikke vurdert» (type `ikke_avgjort`). Et maskinsignal for «ny tilsvarende hjemmel» er avvist (juristrunde 2). **Til punktet finnes, vises funnet
  ikke som «mulig bortfalt»** (`FunnTjeneste.MuligBortfaltVises`, `FunnDto.MuligBortfalt`), heller ikke på rettskildesiden (docs/09 §56 og §58).
  Merket gjelder bare undertypene `hjemmel_opphevet` og `videreforing_utlopt`. Blandede, uavklart og gjenstandsløs kalles aldri «mulig bortfalt», og
  gjenstandsløs trenger ikke punktet.
- **«Hjemmel»** (som R9): om forskriften fortsatt har virkning, det vil si videreført, erstattet eller uten virkning.
- **#446:** forskriften er ikke klassifisert som rent endrings-, opphevings- eller ikrafttredelsesvedtak (`rent_endringsvedtak` er NULL).

Regelen lager aldri punktene selv.

**Uttømt virkning og #446-bryteren:**
- `rent_endringsvedtak = true` gir ikke funn.
- **NULL i #446-kolonnen er én bryter**, `RegelIde:Hjemmelsstatus:IkkeKlassifisertGirFunn`, **standard `true`**
  (`HjemmelOpphevetFunnregel.StandardIkkeKlassifisertGirFunn`). NULL gir funn med premissmangelen «Uttømt virkning ikke klassifisert (#446)», så
  ingen av dem kan godkjennes før #446 er gjort. Kolonnen settes aldri til `false` (`DisposisjonstypeTjeneste` skriver `true` eller NULL), så
  tolkningen i fase 1 (NULL gir ikke funn, bryteren av) gir 0 funn. Rapporten viser alltid begge tolkningene, per undertype og per prefiks.
  [ENDRET, #446 PR 2] Kolonnen er nå «uttømt virkning» fra `VedtaksformTjeneste`: `true`, `false` eller NULL (§5.22). Bare NULL gir mangelen.
- Rene ikrafttredelsesvedtak har ingen egen markør. Disposisjonstypen fra tittelen er ikke nok: den treffer også «Forskrift om ikrafttredelse av og
  overgangsregler til …» (DEL/forskrift/1999-06-25-711), som ikke har uttømt virkningen. De telles derfor for seg og utelates ikke.
  [ENDRET, #446 PR 2] Rene ikrafttredelsesvedtak dekkes av markøren. DEL/forskrift/1999-06-25-711 er blandet og gir funn. Et rent vedtak med et mål
  utenfor korpus gir funn med premissmangelen «Mål utenfor korpus» (`RentMenMalUtenforKorpus` i rapporten).

**Prosjekteierens avgjørelse 2026-11-24** (Johann, på spørsmålene i PR #492):
1. **#446:** uklassifiserte forskrifter gir funn med premissmangelen «#446 ikke klassifisert» (tolkning B, 318 funn i kopien). Bryteren er satt til
   standard `true` og står, så den kan slås av.
2. **Ikrafttredelsesvedtak:** de 12 med ikrafttredelse som eneste disposisjonstype gir funn med premissmangel nå. Regelen er ikke endret. #446 skal
   senere også klassifisere rene ikrafttredelsesvedtak; da faller de ut som rene endringsvedtak gjør i dag.
3. **«Uavklart»** er en egen undertype. **Gjenstandsløs** virker slik den er bygget: eget funn når ingen annen undertype gjelder, uten punktet «Ny
  hjemmel».

**Maskinregelen** (`HjemmelOpphevetFunnregel`, `monster:hjemmel-opphevet`, regelversjon `472-pr2-2026-11-24`,
`POST /api/funn/maskinregel/hjemmel-opphevet`) leser de lagrede radene i `hjemmelsstatus` og regner den samlede statusen for gjeldende primære
forskrifter. Den skriver ett funn per forskrift med status `oppdaget` og nøkkelen `hjemmel-opphevet:<ELI uten prefiks>`. Regelversjonen og
hjemmelsstatusens regelversjon står i den interne merknaden. Tørrkjøring er standard; `?skriv=true` skriver, og `?medRader=true` og `?rettskildeId=`
virker som før. En ny kjøring gir 0 nye, endrer ikke lagrede funn og gjenåpner ingenting. Et lagret funn der forskriften ikke lenger gir funn,
telles i `utenGrunnlag` og røres ikke.

**Tørrkjørt i en kopi av den delte basen** (`regelide_472pr2`, API på 5387, 2026-11-24, hjemmelsstatus fra PR 1 skrevet 2026-11-20):

| | Antall |
|---|---|
| Gjeldende primære forskrifter med hjemmelsstatus | 5 595 (aktiv 4 020, ukjent 814, videreført 439, hjemmel opphevet 213, blandede 74, uavklart 25, utløpt 10; 2 gjenstandsløse) |
| Kandidater (har en undertype) | 324: hjemmel opphevet 213, blandede 74, uavklart 25, utløpt 10, gjenstandsløs 2 |
| Utelatt som rent endringsvedtak (`true`) | 6 |
| Ikrafttredelse som eneste disposisjonstype (telt, ikke utelatt) | 12 |
| #446-kolonnen NULL blant resten | 318 (alle) |
| Tolkning A, fase 1 ordrett (NULL gir ikke funn, bryteren av) | 0 |
| **Tolkning B (NULL gir funn med premissmangel, standard fra 2026-11-24)** | **318**: hjemmel opphevet 210, blandede 71, uavklart 25, utløpt 10, gjenstandsløs 2; DEL 140, SF 87, LTI 84, INS 6, STV 1 |
| Holdt av premissporten (ikke «mulig bortfalt» før «Ny hjemmel») | 220 av 318 (alle med undertype hjemmel opphevet eller utløpt) |

FOR-1993-12-17-1314 er videreført og gir ikke funn (AK 2). SF/forskrift/2017-06-16-1124 gir `videreforing_utlopt` med fagskoleloven 2018 § 44 andre
ledd som opphevende bestemmelse og tredje ledd som overgangsregel (AK 5).

**Kaldkjørt i kopien med bryteren på:** `?skriv=true` skrev 318 funn, alle `oppdaget`. En ny kjøring ga 0 nye og 318 som finnes. Etter at «Ny
hjemmel» ble merket «ikke vurdert» på FOR-2016-12-02-1426 i appen, fikk funnet merket «Mulig bortfalt», og rettskildesiden viste «(mulig
bortfalt)». FOR-1994-06-03-375, uten punktet, viste bare «Hjemmel opphevet, videreføring ikke funnet». I lista sto «Ny hjemmel ikke vurdert» på de
315 andre (gjenstandsløs trenger ikke punktet). Kopien er slettet.

**Ikke i PR 2:** rettingene i #429-koden (PR 3), flagget ved Lovdata-resynk og juristens presisjonsmåling (fase 1 AK 8). Ingenting publiseres før #446.

[Merknad, #472] **Målt 2026-11-24 (måling 1).** Målt på 20 av de 319 funnene, stratifisert etter undertype og prefiks (frø 20261124), med to runder
etter CLAUDE.md §23. Mot den delte basen er det bare gjort lesing. Filene ligger i `data/fasit/strukturmodell/juristrunde-472/`.
- **Presisjon** (riktig / (riktig + feil), Wilson 95 %):
  - totalt **0,58 (0,36–0,77)**, 11/19;
  - uten #446 **0,61 (0,39–0,80)**, 11/18 (H18 er et rent ikrafttredelsesvedtak);
  - én usikker (H14).
- **Per undertype:** hjemmel opphevet 7/10, blandede 2/3, uavklart 0/2, utløpt 1/2, gjenstandsløs 1/2.
- **Per prefiks:** DEL 7/9, SF 4/5, LTI 0/5.
- **Største feilkilde, populasjonen (5 av 8 feil):** LTI-vedtak som korpuset bare har som kunngjort versjon («Gjeldende»), men som Lovdata har
  i DELO som opphevet. Tre av dem er opphevet av en kilde i korpus. Uten disse er presisjonen 0,79 (0,52–0,92).
- **De andre feilene:**
  - en endringslov fulgt til hovedloven fra ikrafttredelsesbestemmelsen (H18);
  - gjenstandsløs satt når bare én av flere gjenstander er opphevet (`Any`, H20);
  - en forskrift i basedOn med rolle NULL som teller som materiell premiss (H15).
- **Ingen uenighet står igjen.** Rettingene er foreslått i `sammendrag.md` der, men ikke bygget. [Merknad, PR 4] Bygget, se under.

[ENDRET, prosjekteierens avgjørelse 2026-11-24 etter måling 1: «Bygg rettingene, mål på nytt»] **Rettingene (#472 PR 4).** Regelversjonene er
`472-pr4-2026-11-24` for både hjemmelsstatusen og funnregelen. Testene står i `HjemmelOpphevetRettingerTests`, én per eksempel.
1. **Forskriften er selv opphevet** (H08, H13, H16). En kandidat som er opphevet i sin helhet av en annen gjeldende kilde i korpus, gir ikke funn.
   Lesingen er R8 i #429 (`Opphevingskontroll.OpphevetAvAnnenKildeAsync`): kilden har forskriften i «Endrer», hel setning eller den utvidede
   formen gjennom vakten, og formelen i foreldrenoden. SF og NL holdes utenfor som i R8. Utfallet er `utelatt_forskriften_opphevet`, med
   opphevingen ordrett som bevis. Treffet går ikke til kildefeilkøen (åpent spørsmål). [LØST, #504, prosjekteierens avgjørelse 2026-12-08]
   Det går dit nå, se §5.20.1.
2. **Kunngjort versjon** (H07, H09). Har korpuset bare den kunngjorte versjonen (`kildeform = kunngjort`), står det ikke «Lovdata viser … som
   gjeldende» i påstanden, men at korpuset har vedtaket bare slik det ble kunngjort. Funnet får premissmangelen «Kunngjort versjon, gjeldende
   status ikke kontrollert» (`FunnTjeneste.KunngjortMangelStart`). Den forsvinner når juristen har et vurderingspunkt «Gjeldende status».
   - Militærnekterloven § 10 (H07, H09) falt med kap. III ved LOV-2012-04-20-19. Den loven er bare en referanse-stub i korpus. Den eneste teksten
     som nevner den, er SF/forskrift/2012-05-25-465 § 1 andre ledd («slik den lyder etter endringslov 20. april 2012 nr. 19»), som ikke sier hva
     som er opphevet. Korpuset kan altså ikke se det. Funnene står, med premissmangelen.
3. **Endringslovens egne deler** (H18). Viser hjemmelsteksten til en annen del enn I av endringsloven («… om fagskoleutdanning del II nr. 1»),
   følges ikke endringsloven til hovedloven (`Hjemmelstekstlesing.EndringslovensEgenDel`). Statusen blir ukjent (END). Av 78 hjemmelsrader der
   endringsloven ble fulgt, viser 56 til en egen del (del II–XII), og 22 følges fortsatt.
4. **Gjenstandsløs krever alle gjenstandene** (H20). `Any` er byttet med `All`. En gjenstand som er aktiv eller ukjent, gir ikke merket. Det er
   ikke laget noen status «delvis gjenstandsløs». Hvilken del av vedtaket som står uten gjenstand, kan ikke leses uten fortolkning (som R6 for
   blandede hjemler). Det er det enkleste som ikke gjetter, og det er stilt som spørsmål.
5. **Rollen og dekningen** (H15, H14):
   - En hjemmel som selv er en forskrift eller et vedtak, og som ingen annen regel har gitt rolle, får rollen kompetanseledd
     (`rolle_regel = forskrift_som_hjemmel`, 1 581 rader).
   - En videreføring med dekningen `dokumenttype_ikke_nevnt` bærer ikke alene. Står bare slike (eller rolle NULL) igjen når noe faller, er
     samlet status uavklart (`Hjemmelsstatus.BaererVurdert`). Når ingenting faller, endrer den ingenting.
   - FOR-1993-12-17-1314 er fortsatt videreført etter konkurranseloven 2004 § 49 første ledd («så langt de passer»), og testen AK2 er grønn.
     Ingenting faller der, så H14-regelen slår ikke inn.
6. **Funn som faller bort, forklares bort og slettes ikke**, som i #429. Gjelder et lagret funn som står som oppdaget og ikke er gjenåpnet
   (`FunnTjeneste.ForklarBortMaskineltAsync`, vurdert av maskinregel, med grunnen i begrunnelsen). Det skjer når forskriften selv er opphevet,
   når den samlede statusen ikke lenger gir en undertype, og når forskriften er et rent endringsvedtak. Et funn et menneske har vurdert eller
   gjenåpnet, røres ikke. Holder bryteren for #446 et funn tilbake, røres det heller ikke.
7. **Oppfrisking** (`?oppfrisk=true` med `skriv`), som i #429. Påstanden, undertypen og koblingene skrives på nytt for lagrede funn som står som
   oppdaget og ikke er rørt av noen. Uten den ville H14 stått som «blandede» og LTI-funnene uten den nye påstanden.

**Kaldkjørt i en kopi av den delte basen** (`regelide_472pr4`, API på 5387, 2026-11-24). Grunnlinjen er master-koden kjørt i samme kopi
(hjemmelsstatus skrevet med Lovtidend, så funnregelen tørrkjørt). Den ga de samme 319 funnene som er lagret. Deretter ble PR 4 kjørt:
hjemmelsstatus `?skriv=true`, funnregelen `?skriv=true&oppfrisk=true`, og en ny kjøring for å sjekke at den er idempotent.

| | Før (master) | Etter (PR 4) |
|---|---|---|
| Hjemmelsrader med endret status | — | 70 av 25 011 |
| Status per hjemmel | aktiv 21 545, videreført 1 376, ukjent 1 204, opphevet 679, utløpt 44, erstattet 18 | aktiv 21 516, videreført 1 371, ukjent 1 255, opphevet 644, utløpt 43, erstattet 37 |
| END | 138 | 189 |
| Rolle NULL / kompetanseledd | 5 675 / 2 611 | 4 094 / 4 192 |
| Samlet: aktiv / ukjent / videreført | 4 013 / 820 / 439 | 4 136 / 697 / 471 |
| Samlet: hjemmel opphevet / blandede / uavklart / utløpt / gjenstandsløs | 213 / 74 / 26 / 10 / 2 | 211 / 58 / 12 / 10 / 1 |
| **Funn (oppdaget)** | **319**: hjemmel opphevet 210, blandede 71, uavklart 26, utløpt 10, gjenstandsløs 2; DEL 140, SF 88, LTI 84, INS 6, STV 1 | **264**: hjemmel opphevet 191, blandede 50, uavklart 12, utløpt 10, gjenstandsløs 1; DEL 121, SF 77, LTI 61, INS 4, STV 1 |
| Forklart bort (lagret, slettes ikke) | 0 | **67**: forskriften selv opphevet 20 (LTI 19, DEL 1), samlet aktiv 26, ukjent 11, videreført 10. Per prefiks: LTI 29, DEL 21, SF 15, INS 2 |
| Endret undertype | — | 3: H14 blandede → uavklart; LTI/forskrift/2004-02-12-1221 og LTI/forskrift/2021-10-11-3043 uavklart → hjemmel opphevet |
| Nye funn | — | 12: hjemmel opphevet 6, uavklart 3, blandede 2, utløpt 1 (DEL 2, LTI 6, SF 4) |
| Kunngjort versjon, premissmangel | — | 61 funn (alle LTI) |
| Ny kjøring | — | 0 nye, 0 forklares bort, 0 oppfriskes, 264 finnes |

**Hvorfor de 47 som ikke er «forskriften opphevet», faller bort** (lest av radene): rollen for en forskrift som hjemmel 35, endringslovens egen del
(END) 11, gjenstandsløs 1. De 12 nye og de to som går fra uavklart til hjemmel opphevet, kommer alle fra rollen. Hjemmelen som var en forskrift
med rolle NULL, var ukjent (11) eller aktiv (3) og avgjorde samlet status. Som kompetanseledd teller den ikke lenger når det finnes materielle
hjemler eller hjemler med rolle NULL (punkt 1 i §5.20).
- LTI/forskrift/2021-10-11-3043 er samme mønster som det juristen kalte sekundærfeilen i H16. Svalbard-forskriften er kompetanseledd, og bare
  barnevernloven 1992 § 1-2 fra Lovdatas basedOn (rolle NULL) står igjen.
- Juristens andre forslag til rollen (en basedOn-rad som hjemmelsteksten ikke nevner, teller ikke) er ikke bygget. Det er stilt som spørsmål.

**LTI (de 84 funnene før):** 19 faller bort fordi forskriften selv er opphevet, og 10 av andre grunner. 55 står, alle med premissmangelen.
- Juristen anslo minst 28 med en opphevingssetning i en annen kilde. Tellingen gjentatt i kopien gir 28: 18 tas av R8, 2 faller bort av andre
  grunner, og 8 leser R8 som delvise. R8 tar i tillegg én som tellemønsteret ikke fanger.
- De åtte er hele opphevinger etter ordlyden, men hvitelisten i R8 (#429 PR 4 (1a)) godtar ikke det som står rett etter målet. To former går
  igjen:
  - en tittel som begynner med «av»: «Delegering 29. juni 2001 nr. 721 av myndighet til Forsvarsdepartementet etter sikkerhetsloven § 12 … oppheves
    1. januar 2019.» (DEL/forskrift/2018-12-20-2052);
  - en dato rett etter verbet: «oppheves 1. januar 2019».
- Rettingen hører til R8 og endrer også #429. Den er stilt som spørsmål, ikke bygget. [LØST, #502, prosjekteierens avgjørelse 2026-11-27] Bygget.
  De åtte forklares bort, se #502 i §5.15.

**H01–H20 etter rettingene:**
- De elleve riktige (H01–H06, H10, H11, H12, H17, H19) står uendret.
- H08, H13 og H16 forklares bort fordi forskriften selv er opphevet.
- H15 (videreført), H18 (ukjent, END) og H20 (aktiv) forklares bort fordi samlet status ikke lenger gir funn.
- H07 og H09 står, med premissmangelen for kunngjort versjon. Opphevingen i 2012 er ikke i korpus.
- H14 (usikker) er nå uavklart, ikke blandede.

[Merknad, #472] **Målt 2026-11-24 (måling 2, i kopi, før skriving mot delt base).** Målt på 20 nye funn blant de 264 i kopien `regelide_472pr4`
etter PR 4 (frø 20261125, stratifisert og om lag proporsjonalt, uten H01–H20), med to runder etter CLAUDE.md §23. Filene ligger i
`data/fasit/strukturmodell/juristrunde-472/maling-2/`.
- **Presisjon:** totalt **0,75 (0,53–0,89)**, 15/20; uten #446 **0,72 (0,49–0,88)**, 13/18 (M08 og M09); vektet etter lagene om lag 0,73.
  Ingen usikre.
- **Per undertype:** hjemmel opphevet 9/12, blandede 2/4, uavklart 2/2, utløpt 2/2. **Per prefiks:** DEL 6/8, SF 7/8, LTI 2/4.
- **Feilene (5):**
  - Videreføringen leses ikke når kortnavnet ikke står i opphevingssetningen. Viltressursloven § 61 andre ledd, «Forskrifter gitt i medhold av
    viltloven gjelder også …», gjelder 23 av de 264 funnene (M13).
  - Opphevingen gis virkning bare for nye tilfeller (lov 2013 nr. 110 om arveavgiftsloven, M04 og M06). Ingen undertype passer.
  - To av de åtte R8-hullene (M10, M16).
- **Ingen uenighet står igjen.** Forslagene står i `maling-2/sammendrag.md`, men er ikke bygget. [Merknad, #501] Det første er bygget, se under.

[ENDRET, #501 (#472 PR 5), prosjekteierens klarsignal 2026-11-25] **Videreføringen med lovens kortnavn fra tittelen.** Viltressursloven § 61
andre ledd sier «Forskrifter gitt i medhold av viltloven gjelder også etter at loven her har trådt i kraft.» Opphevingssetningen («Fra samme tid
oppheves lov 29. mai 1981 nr. 38 om jakt og fangst av vilt.») nevner ikke kortnavnet, og V4 leste før bare kortnavn som den opphevende loven selv
bruker om målet. Nå leses kortnavnet også fra tittelen til den opphevede loven. Testene står i `HjemmelKortnavnTests`.
- **Hvor tittelen leses** (`Kortnavnregister`, i `Hjemmelstekstlesing.cs`): lovens egen tittel og kortnavn-feltet når loven er i korpus, og
  titlene hjemmelstekstene siterer («med hjemmel i lov 29. mai 1981 nr. 38 om jakt og fangst av vilt (viltloven) § 26»). En opphevet lov er i
  korpus bare som en referanse-stub med ELI-en som tittel, så det er i hjemmelstekstene tittelen står. En sitert tittel godtas bare når teksten
  mellom nummeret og parentesen er tom eller begynner med «om», «til», «for» og lignende, og ikke nevner en annen dato, et nummer, en paragraf,
  «jf.» eller en endring. Ellers kan parentesen høre til en annen lov («lov … om endringer i lov … (folketrygdloven)»).
- **Bare når det er entydig:** alle kildene gir loven samme kortnavn (bokmål og nynorsk regnes som samme navn), og ingen annen lov har det.
  Straffeloven 1902 og 2005 heter begge «straffeloven», så en setning om «straffeloven» kobles ikke til den gamle. Er det ikke entydig, gis det
  ikke noe kortnavn, og videreføringen leses som før. Det gjettes ikke (§8).
- **Hvor det godtas:** som mål i V4, etter kortnavnene den opphevende loven selv bruker, så et treff som fantes før, er uendret. V1 og V2 krever
  fortsatt dato og nummer, og V3 har ikke noe mål. Et treff med kortnavnet er derfor alltid V4, med kunnskapsstatus normalisering: at kortnavnet
  peker på loven, er lest av tittelen, ikke av setningen.
- **Delt med #429:** hjemmelsstatusen og R9 laster registeret på samme måte (`Kortnavnregister.LastAsync`) og sender kortnavnet til
  `Hjemmelstekstlesing.Videreforinger`. Rapporten fra hjemmelsstatusen teller lesingen per opphevet lov (`kortnavnFraTittel`, og med
  `?medRader=true` lista `kortnavnPerLov`).
- **Ikke lest:** kortnavn som bare står i lovtekst (nodene), og titler utenfor korpus. Regelversjonen for hjemmelsstatusen er
  `472-pr5-2026-11-25`. Funnregelen er ikke endret.

**Kaldkjørt i en kopi av den delte basen** (`regelide_501`, API på 5387, 2026-11-25). Før er de lagrede radene i kopien (master, PR 4). For #429
er master-koden tørrkjørt i samme kopi. Deretter er PR 5 kjørt: hjemmelsstatus `?skriv=true`, funnregelen `?skriv=true&oppfrisk=true` to ganger, og
maskinregelen for utgåtte aktører tørrkjørt.

| | Før (PR 4) | Etter (PR 5) |
|---|---|---|
| Hjemmelsrader med endret status | — | **73 av 25 011**, alle til viltloven 1981: opphevet → videreført (V4). 62 dekket (normalisering), 11 dokumenttype ikke nevnt (fortolkning) |
| Status per hjemmel: opphevet / videreført | 644 / 1 371 | 571 / 1 444. De andre statusene er uendret |
| V4 | 33 | 106 |
| Opphevede lover med en lest oppheving | 136 | kortnavnet entydig 18, brukes om flere lover 32, ingen tittel med kortnavn 86. Bare viltloven gir et nytt treff |
| Samlet: videreført / hjemmel opphevet / blandede / uavklart | 471 / 211 / 58 / 12 | 495 / 201 / 45 / 11. Aktiv, ukjent og utløpt er uendret |
| **Funn (oppdaget)** | **264** | **241**: hjemmel opphevet 181, blandede 38, uavklart 11, utløpt 10, gjenstandsløs 1; DEL 113, SF 65, LTI 58, INS 4, STV 1 |
| Forklart bort (samlet status videreført) | — | **23, alle de 23 med viltressursloven som opphevende lov**: blandede 12 (SF 11, DEL 1), hjemmel opphevet 10 (DEL 6, LTI 3, SF 1), uavklart 1 (DEL) |
| Nye funn / endret undertype | — | 0 / 0 |
| Ny kjøring | — | 0 nye, 0 forklares bort, 0 oppfriskes, 241 finnes |
| #429 (utgåtte aktører, tørrkjørt) | 767 par, 619 foreslått, 118 R9-mangler | Uendret, 0 endrede rader |

#429 endres ikke fordi R9 ikke finner opphevingen av viltloven: den konsoliderte viltressursloven har ikke opphevingssetningen, som bare står i
Lovtidend, og R9 leser ikke Lovtidend. Lesingen er den samme, og testen `R9_viser_videreforingen_med_kortnavnet_fra_tittelen…` holder det fast.

[Merknad, #472] **Målt 2026-11-25 (måling 3, i kopi, før skriving mot delt base).** Målt på 15 av de 22 endrede funnene (uten M13) og 8
kontrollfunn som fortsatt står, der en lov som faller, har kortnavn i tittelen (frø 20261126), med to runder etter CLAUDE.md §23. Filene ligger i
`data/fasit/strukturmodell/juristrunde-472/maling-3/`.
- **Presisjon:** totalt **0,65 (0,45–0,81)**, 15/23. Endret **0,53 (0,30–0,75)**, 8/15; uten #446 0,62 (0,36–0,82). Kontroll **0,88
  (0,53–0,98)**, 7/8. Ingen usikre.
- **Per prefiks (endret):** SF 8/8, DEL 0/5, LTI 0/2. Lest av radene er om lag 12 av alle 23 riktige: de 12 SF-forskriftene.
- **Feilene (8):**
  - **Delegeringsvedtak regnes som videreført** (5). Paragraf 61 viderefører bare «forskrifter», og dekningen blir «dokumenttype ikke nevnt».
    Når ingenting annet faller, blir samlet status likevel videreført, fordi `BaererVurdert` (H14) bare slår inn når noe faller. Ikke bygget, se
    spørsmålet under.
  - **En særskilt oppheving blir oversett** (2, E12 og E13). Endringsforskrifter til forskrifter som ble opphevet ved forskrift 2026 nr. 1158 kap. II.
    Gjelder #446, ikke kortnavnet.
  - **K01:** vedtaket er selv opphevet (R8-hullet «Delegering ‹dato› … av …», #502). Kirkeordningen § 44 viderefører dessuten med kortnavnet
    («i medhold av kirkeloven»), men V2a søker bare i forskrifter med «overgang» i tittelen og krever dato og nummer. Egen sak.
- **Kortnavnet selv ga ingen feil.** Der det er tvetydig (sentralbankloven, revisorloven, statistikkloven), finnes ingen videreføring som går tapt.
- **Ingen uenighet står igjen.**

**Spørsmålet til prosjekteieren etter måling 3:** skal en videreføring med dekningen «dokumenttype ikke nevnt» bære når ingenting faller? To
alternativer: (a) svak, samlet status uavklart når alle premissene som bærer, ikke er vurdert; (b) sterk, videreføringen teller ikke, og hjemmelen
faller (AK2 blir blandede hjemler). [LØST, prosjekteierens avgjørelse 2026-11-25: alternativ (a)]

[ENDRET, prosjekteierens avgjørelse 2026-11-25] **En videreføring som ikke nevner vedtakstypen, bærer ikke alene, heller ikke når ingenting
faller.** Når ingen premiss faller, minst én bare bærer ved en videreføring med dekningen «dokumenttype ikke nevnt», og ingen premiss som bærer, er
vurdert (rolle NULL, eller bare slik videreføring), er samlet status **uavklart**, ikke videreført
(`Hjemmelsstatus.BaererBareUvurdertVidereforing`). Det er samme vilkår som H14 bruker når noe faller.
- **AK2 er uendret:** FOR-1993-12-17-1314 er fortsatt videreført, fordi lov 11. juni 1993 nr. 66 er aktiv og har rollen materiell.
- **E08 tettes ikke:** DEL/forskrift/1996-10-25-1008 har andre hjemler som bærer og er vurdert, så den er fortsatt videreført og forklart bort.
  Juristen pekte på dette i replikken i måling 3.
- Uten en slik videreføring endres ingenting: en forskrift med bare aktive hjemler med rolle NULL er fortsatt aktiv.
- **Påstanden:** når ingenting faller, heter funnet «Hjemmel opphevet, videreføringen nevner ikke vedtakstypen». Påstanden sier at hjemmelen er
  videreført av en overgangsregel som ikke nevner denne typen vedtak, og at det ikke er vurdert om den dekker vedtaket. Den sier ikke at noe er
  opphevet uten funnet videreføring.
- Regelversjonen for funnregelen er `472-pr5-2026-11-25`. Testene er `H14_…` i `HjemmelOpphevetRettingerTests` og
  `E09_Et_delegeringsvedtak_som_bare_videreføres_som_forskrift_er_uavklart_og_gir_funn` i `HjemmelKortnavnTests`.

**Kaldkjørt i en ny kopi** (`regelide_501b`, API på 5387, 2026-11-25), med kortnavnet og avgjørelsen (a). Før er master (de lagrede radene og
funnene i kopien).

| | Før (master, PR 4) | Etter (PR 5 med (a)) |
|---|---|---|
| Hjemmelsrader med endret status | — | 73, alle til viltloven 1981 (som i første kaldkjøring). Ny kjøring: 0 |
| Samlet: videreført / uavklart | 471 / 12 | 317 / 189 |
| Samlet: hjemmel opphevet / blandede | 211 / 58 | 201 / 45. Aktiv 4 136, ukjent 697 og utløpt 10 er uendret |
| **Funn (oppdaget)** | **264**: hjemmel opphevet 191, blandede 50, uavklart 12, utløpt 10, gjenstandsløs 1 | **411**: hjemmel opphevet 181, uavklart 181, blandede 38, utløpt 10, gjenstandsløs 1 |
| Nye funn | — | **163**, alle uavklart (DEL 150, INS 11, LTI 1, SF 1). Forskriftene var videreført og ga ikke funn |
| Forklart bort (samlet videreført) | — | **16** av de 23 med viltressursloven: blandede 12 (SF 11, DEL 1 = E08), hjemmel opphevet 4 (LTI 3, SF 1) |
| Endret undertype | — | 6 hjemmel opphevet → uavklart (DEL-vedtakene etter viltloven, blant dem E09–E11). Oppfrisket 7 (også E15) |
| Ny kjøring | — | 0 nye, 0 forklares bort, 0 oppfriskes, 416 finnes |
| #429 (utgåtte aktører, tørrkjørt) | 767 par | Uendret, 0 endrede rader |

- 416 foreslås, 411 står som oppdaget. **Fem funn som PR 4 forklarte bort, ville nå vært uavklart:** DEL/forskrift/1996-12-09-1097,
  DEL/forskrift/1997-09-12-1549, INS/forskrift/2003-03-13-292, INS/forskrift/2003-05-08-594 og LTI/forskrift/2005-01-07-89. Maskinregelen
  gjenåpner aldri et funn som er forklart bort, så de står som forklart bort. Fire av dem telles som «endret undertype» ved hver kjøring. Om de
  skal gjenåpnes for hånd, er et spørsmål til prosjekteieren.

[Merknad, #472] **Måling 3 lest på nytt etter avgjørelsen** (`maling-3/b/status-etter-avgjorelsen.json`). E09–E11 og E15 står som uavklart og er
riktige. E08, E12 og E13 er fortsatt feil. Endret 12/15, 0,80 (0,55–0,93); uten #446 0,92 (0,67–0,99). Kontroll 7/8. Totalt 19/23, 0,83 (0,63–0,93).

[Merknad, #472] **Målt 2026-11-25 (måling 3b, de nye funnene, én runde).** Avgjørelsen ga 163 nye funn, så prosjekteieren ba om én runde. Utvalget
er 16 av de 163 (DEL 12, INS 2, LTI 1, SF 1, frø 20261127). Filene ligger i `data/fasit/strukturmodell/juristrunde-472/maling-3/b/`.
- **Presisjon:** **0,69 (0,44–0,86)**, 11/16. DEL 10/12, INS 1/2, LTI 0/1, SF 0/1. Vektet etter lagene om lag 0,80. Ingen usikre.
- **For delegeringsvedtak er «uavklart» riktig.**
- **Feilene (5):**
  - enkeltvedtak i INS og SF som overgangsregelen dekker, fordi den nevner enkeltvedtak (N14, N16). Regelen leser vedtakstypen av basen, ikke av
    innholdet. Juristen anslår om lag 8 av de 12 INS- og SF-funnene;
  - en endringslovs egen myndighet, der hjemmelsteksten ikke nevner delen (N05, END-hullet fra PR 4);
  - et vedtak som er opphevet utenfor korpus (N15);
  - en ordning som ikke finnes i den nye loven, så undertypen burde vært hjemmel opphevet (N09).
- **Ingen uenighet står igjen.**
- **Spørsmål til prosjekteieren (ikke bygget):** skal et SF- eller INS-vedtak som er et enkeltvedtak (tillatelse, godkjenning eller status til en
  navngitt part), regnes som dekket når overgangsregelen nevner enkeltvedtak? Det krever at vedtaket leses.

**Mot den delte basen etter fletting** (skal godkjennes av prosjekteieren):
1. `POST /api/hjemmelsstatus/maskinregel?skriv=true`: ventet 73 endrede statuser.
2. `POST /api/funn/maskinregel/hjemmel-opphevet?skriv=true&oppfrisk=true`: ventet 163 nye, 16 forklart bort, 7 oppfrisket (6 med endret
   undertype), 411 oppdaget.
3. En ny kjøring av begge: ventet 0 endrede statuser, 0 nye, 0 forklares bort og 0 oppfriskes.

#429 trenger ingen ny kjøring.

[ENDRET, #514, prosjekteierens avgjørelse 2026-11-27] **Enkeltvedtak som overgangsregelen dekker** (spørsmålet etter måling 3b, N14 og N16). Noen
SF- og INS-kilder er enkeltvedtak, ikke forskrifter eller instrukser. Lovdatas base sier ikke det, så det leses av vedtaket (`Enkeltvedtaklesing`).
Det gjettes ikke (§8): alle vilkårene må holde.
1. **Innholdet** har en operativ setning som gir en navngitt part en avgjørelse: «meddeles/gis/tildeles/innvilges X tillatelse/konsesjon/løyve/
   dispensasjon/fritak/godkjenning/samtykke/bevilling/autorisasjon/akkreditering/status som …», «får X (med virkning fra ‹dato›) status som …» eller
   «X godkjennes som …».
2. **Tittelen** eller kortnavnet nevner parten (det første ordet i navnet), og tittelen begynner ikke med «Forskrift».
3. **Vedtaket er kort** (høyst 8 noder med tekst) og har ingen generelle regler («Formål», «Virkeområde», «Denne forskrift gjelder»).
4. **Parten er ikke et statlig organ** («Høgskolen i …», «Universitetet i …», «Statens …», «…departementet», «…direktoratet», «…tilsynet»). Status,
   navn og fusjon for et statlig organ er organiseringsvedtak (#438, avgjørelse B i #446), ikke enkeltvedtak etter fvl. § 2 første ledd bokstav b.
   Kjent begrensning: organet kjennes bare på navnet. Ingen institusjon i korpus faller feil i dag.

**Hjemmelsteksten** («vedtak om …» rettet mot en navngitt part) er undersøkt og gir 0 treff blant de 1 533 korte vedtakene utenom DEL. Den brukes ikke.

**Dekningen:** et vedtak som er lest som enkeltvedtak, er dekket når overgangsregelen nevner «enkeltvedtak» eller «vedtak» (ordet, ikke
«vedtaksmyndighet»). «vedtak» alene dekker enkeltvedtak (fvl. § 2 første ledd bokstav a og b), men det er ikke prøvd i målingen: alle treffene sier
«enkeltvedtak». Regelen kan bare gjøre flere videreføringer dekket. Dekningen bygger da på lesingen av vedtakstypen, så kunnskapsstatusen er
fortolkning. Rapporten fra hjemmelsstatusen teller enkeltvedtakene (`enkeltvedtak`, med `?medRader=true` lista `enkeltvedtakListe`). Regelversjonen
for hjemmelsstatusen er `514-2026-11-27`. Testene står i `EnkeltvedtakTests`.

**Treffene** (hele populasjonen): INS/forskrift/2011-06-24-650 (Lovisenberg diakonale høgskole, N14), SF/forskrift/2001-08-31-1074 (Posten Norge BA,
N16), INS/forskrift/2011-06-24-649 (Ansgar Teologiske Høgskole) og INS/forskrift/2007-03-16-304 (Norsk Lærerakademi). Overgangsreglene er uhl. 2024
§ 17-3 («Forskrifter og enkeltvedtak …») og postloven 2015 § 57 fjerde ledd («Enkeltvedtak med hjemmel i lov 29. november 1996 nr. 73 …»).

**Kaldkjørt i kopien** (`regelide_502`, etter #502, API på 5387, 2026-11-27):

| | Før (#502) | Etter (#514) |
|---|---|---|
| Hjemmelsrader med endret dekning | — | 4: dokumenttype ikke nevnt → dekket (kunnskapsstatus fortolkning). Ingen status endres |
| Samlet: videreført / uavklart | 317 / 189 | 321 / 185 |
| #472, oppdaget | 397 | **393**: N14, N16, Ansgar og NLA forklart bort (samlet videreført) |
| #429 | 591 | uendret |
| Ny kjøring | — | 0 på alt |

Juristen anslo i måling 3b om lag 8 av 12 INS- og SF-funn. Det var for høyt, fordi anslaget regnet med de statlige høgskolevedtakene (Molde, Bodø,
fusjonen HiO/HiAk og navneendringen for KHiB), som står som uavklart.

**Målt 2026-11-27 (måling 4 del 2, to runder, i kopien).** Alle 5 treffene fra første versjon og 12 kontrollvedtak. Treffene etter rettingene er
4/4 riktige, **1,00 (Wilson 95 % 0,51–1,00)**. Før rettingen var det 4/5, 0,80 (0,38–0,96): TONO-vedtaket (SF/forskrift/1971-06-25-3800) har også en
generell regel og er nå utelatt (vilkår 2). Kontroll (med TONO) 13/13, 1,00 (0,77–1,00). Totalt 17/17, 1,00 (0,82–1,00). Rettet etter runde 1:
kunnskapsstatusen (fortolkning), TONO, og «vedtaksmyndighet». Ingen uenighet står igjen. Kjent begrensning (juristens presisering i runde 2): vilkår 3
fanger ikke en generell regel som ikke står under en overskrift; rettingen for TONO ser bare på tittelen. Rettingen kan bare fjerne treff. En ny
kaldkjøring med rettingene ga de samme fire treffene og funnene, og 0 i andre kjøring. Filene står i `data/fasit/strukturmodell/juristrunde-472/maling-4/514/`.

#### 5.21.1 Opphevet for nye tilfeller (#503, prosjekteierens avgjørelse 2026-12-08)

[Ny, prosjekteierens avgjørelse 2026-12-08: klarsignal til #503] Fra #472 måling 2 (M04, M06). Lov 13. desember 2013 nr. 110 kap. I første ledd
opphever arveavgiftsloven 1964, men «Opphevelsen gis virkning for gaver som ytes 1. januar 2014 eller senere og arv etter dødsfall som skjer
1. januar 2014 eller senere». For de eldre tilfellene gjelder loven etter ordlyden fortsatt. Ingen undertype passet, og juristen anbefalte en egen
markering framfor «ukjent»: den viser begge sidene og gjetter ikke.

**Formuleringene, målt i kopien `regelide_503` (2026-12-08).** Søkt i alle noder i de opphevende kildene for hjemmelsrader med bevis: i noden med
opphevingssetningen, i søsken-leddene og i hele dokumentet («gis virkning for», «gjelder fortsatt/likevel/framleis for», «skal fortsatt gjelde for»,
«opphevelsen gjelder» og nynorskformene). Bare én lov har formen: arveavgiftsloven 1964, i **18 hjemmelsrader** (10 forskrifter). Treffene ellers
handler om den nye lovens egne regler («Kapitlet gjelder likevel for …»), ikke om at den opphevede loven gjelder videre.
- Leses: setningen **rett etter** opphevingssetningen i samme tekst, som begynner med «Opphevelsen/Opphevingen/Opphevinga» og «gis/får/blir gitt/vert
  gitt (bare) virkning/verknad (bare) for» (`Hjemmelstekstlesing.VirkningBareForNyeTilfeller`).
- Leses ikke: «Opphevelsen gis likevel virkning for» og «Opphevingen gis også virkning for» (andre og tredje ledd i samme lov). De utvider
  opphevingen. «Delegeringen oppheves for saker der …» (#502, `Begrenset`) er en annen form som R8 også bruker, og den er ikke endret.

**Markeringen:**
- **Per hjemmel:** status `opphevet_for_nye_tilfeller`, med bevistrinn og opphevende bestemmelse som for `opphevet`. Sitatet er begge setningene
  ordrett. Kunnskapsstatus tekstfunn (EN_LTI eksternt dokumentert). En videreføring eller et erstattet kompetanseledd går foran, fordi de bærer
  fullt ut. En gjenstand som er opphevet for nye tilfeller, er ikke gjenstandsløs.
- **Samlet, etter svakeste premiss:** hjemmelen hverken bærer fullt ut eller faller.
  - Faller ingenting, og minst én er opphevet for nye tilfeller: samlet status **`opphevet_for_nye_tilfeller`**, også når andre hjemler bærer. Om de
    bærer de nye tilfellene, kan ikke leses (som R6).
  - Faller en annen hjemmel: den teller som en som bærer de eldre tilfellene, altså blandede hjemler (uavklart når rollen ikke er vurdert).
  - Ukjent går foran. Rekursjonen arver statusen.
  - Kunnskapsstatus er aldri sterkere enn fortolkning: at forskriften gjelder for de eldre tilfellene, er en slutning fra ordlyden.
- **Funn med egen undertype** [LÅST, prosjekteierens avgjørelse 2026-12-08, alternativ (a)]: undertypen `opphevet_for_nye_tilfeller` («Hjemmel
  opphevet for nye tilfeller»). Funnet kalles aldri «mulig bortfalt», krever ikke punktet «Ny hjemmel» og har ikke setningen om at forskriften
  «i utgangspunktet [er] uten rettslig virkning». Funnet ber juristen vurdere om det fortsatt finnes eldre tilfeller som ikke er avsluttet.
  - Bryteren `RegelIde:Hjemmelsstatus:OpphevetForNyeTilfellerGirFunn` står **på** som standard. Den står, så den kan slås av med `false`.
  - Av holder den forskriftene tilbake, som bryteren for #446: ingen nye funn, og lagrede funn røres ikke (`utelatt_nye_tilfeller_ikke_avgjort`,
    telt i `nyeTilfellerHoldtTilbake` og `utenGrunnlag`).
- Migrasjonen `OpphevetForNyeTilfeller` endrer bare CHECK-ene. Regelversjonene er `503-2026-12-08`. Testene står i `OpphevetForNyeTilfellerTests`.

**Kaldkjørt i kopien `regelide_test`** (klone av den delte basen 2026-12-08, CLAUDE.md §25, API på 5387, kjørt på nytt 2026-12-10 med bryteren
på): hjemmelsstatus og «Hjemmel opphevet» med `?skriv=true&oppfrisk=true`, så en ny kjøring. (Første kaldkjøring 2026-12-08 i `regelide_503` var
med bryteren av.)

| | Før (delt base) | Etter #503 |
|---|---|---|
| Hjemmelsrader med endret status | — | 18, alle til arveavgiftsloven: opphevet → opphevet for nye tilfeller |
| Samlet: opphevet for nye tilfeller | — | 5 (DEL/forskrift/1993-08-06-801, 1997-06-23-629, 2007-03-02-1264, 2011-07-06-746 og -747). De fem andre er blandede, uavklart eller ukjent som før |
| Samlet: hjemmel opphevet | 205 | 200. De 5 forskriftene over var hjemmel opphevet før |
| #472, oppdaget | 393 | 396. De 5 funnene er oppfrisket til undertypen opphevet for nye tilfeller, og LTI/forskrift/2007-12-19-1562 (uavklart) fikk linjen om arveavgiftsloven. 3 nye funn er drift i den delte basen, ikke #503: hjemmelsstatusen ble regnet på nytt 2026-12-08 uten at funnregelen ble kjørt etterpå (SF/forskrift/1972-09-22-3, DEL/forskrift/1990-06-15-452 og 1992-01-17-16) |
| Ny kjøring | — | 0 endrede statuser, 0 nye, 0 forklart bort, 0 oppfrisket |

**Målt (måling 5, to juristrunder, `data/fasit/strukturmodell/juristrunde-472/maling-5/`):** 6/6 riktig (Wilson 0,61–1), N01–N06. Etter
juristens merknad sier funnteksten nå at den opphevende bestemmelsen kan gi opphevingen virkning også for noen eldre tilfeller, og at det ikke er
lest (lov 2013 nr. 110 kap. I andre og tredje ledd).

**Avgjort 2026-12-08: (a), funn med egen undertype.** Det var juristens anbefaling i måling 2. «Ikke funn» (b) ville skjult at forskriften har en
sluttdato i praksis (når de siste eldre sakene er avsluttet). Juristen pekte på at retting og omgjøring etter arveavgiftsloven §§ 34–35 kan skje i
inntil ti år.

### 5.22 Vedtaksformen: rene endrings-, ikrafttredelses- og opphevingsvedtak (#446 PR 1, bygget 2026-11-26)

[Ny, prosjekteierens avgjørelse 2026-11-25 i #446] Et vedtak som bare endrer, setter i kraft eller opphever andre dokumenter, har uttømt
virkningen når det er i kraft. Innholdet står da i dokumentet det endret. Markøren fra #395 (`rent_endringsvedtak`, §5.9) leste bare tittelen og
hodet. Den kunne derfor bare si «ja» eller «vet ikke», og 101 av de 222 som sto som `true`, har eget innhold (for eksempel overgangsregler eller
«Departementet kan gi overgangsregler»).

**Regelen** (`Vedtaksform`, ren funksjon, regelversjon `446-pr1-v3-2026-11-26`):
- **Kilden er Lovdatas rå HTML** (`rettskilder.innhold`), ikke nodene. Endringsinstruksene («I lov … gjøres følgende endringer:», «§ 3 skal lyde:»)
  er `defaultP`, og parseren gjør dem ikke til noder.
- **Hver enhet får én rolle**, setning for setning: endringsinstruks, sitert tekst, ikrafttredelse, oppheving av et annet dokument eller eget
  innhold.
  - Sitert tekst er alt etter en instruks i samme romertallsdel eller paragraf, og alt i Lovdatas markering for endret eller foreslått tekst
    (`futureLegalArticle`, `document-change`, `change`).
  - En overskrift «Overgangsregel …» eller «Ikrafttredelse …» utenfor den markeringen avslutter endringsdelen.
  - En setning er eget innhold når den har en overgangsregel, en delegering eller kompetanse («gis myndighet», «delegeres», «kan gi forskrift»),
    «gjelder ikke», «fortsatt», «får anvendelse» eller en ikrafttredelse bare i en leddsetning («… når loven trer i kraft, avsluttes»). En
    hovedsetning om ikrafttredelse («Forskriften trer i kraft når loven trer i kraft») er fortsatt ikrafttredelse.
  - Ingresser, lister over endrede lover og Lovdatas merknader telles ikke.
- **Klassene** (`rettskilder.vedtaksform`, CHECK):

| Klasse | Regel | Kunnskapsstatus |
|---|---|---|
| `rent_endringsvedtak` | Ingen eget innhold. Minst én instruks eller sitert tekst, eller endringsdelen er innarbeidet hos Lovdata (tittel med endringsform og «Endrer» i hodet) | normalisering |
| `rent_ikrafttredelsesvedtak` | Ingen eget innhold. Bare ikrafttredelse og oppheving, og tittelen har ikrafttredelsesform | normalisering |
| `rent_opphevingsvedtak` | Ingen eget innhold. Minst én oppheving av et annet dokument | normalisering |
| `blandet` | Tittelen har endrings-, opphevings- eller ikrafttredelsesform (eller nevner overgangsregler), men minst ett ledd har eget innhold. Grunnlaget har første ledd (id og sitat) | normalisering |
| `selvstendig` | Eget innhold, og tittelen har ikke slik form | normalisering |
| `ukjent` | Rå tekst mangler, ingen operativ tekst, eller formen i teksten og tittelen spriker | uavklart |

- **En ren klasse krever tittelform** (endring, oppheving eller ikrafttredelse). «Endrer» i hodet alene er ikke nok etter måling 1. Et nytt
  delegeringsvedtak som «endrer» det forrige og opphever det i samme vedtak, har det forrige i «Endrer», men innholdet står bare i det nye vedtaket.
- «Endring av navn» og «endring av … struktur» er ikke endringsform. Tittelformen «endring av» krever et dokument etter seg.

**Ikraftstatusen** (`rettskilder.ikraft_status`: `ja`, `delvis`, `ikke_i_kraft`, `utlopt`, `ukjent`, med grunnlag i `ikraft_status_grunnlag`):
- **Kilden er Lovdatas «I kraft fra»** (`ikrafttredelse_raa`).
  - Et intervall («2004-01-17 – 2004-12-31») som er passert, gir `utlopt`.
  - Datoer som alle er passert, gir `ja`. Er bare noen passert, blir det `delvis`. Er ingen passert, blir det `ikke_i_kraft`.
  - En del uten dato («Kongen bestemmer») gir `ukjent`. Feltet er frosset fra kunngjøringen.
- **Ved `ukjent` følges en ikraftsetting i korpus.** Det må være et rent ikrafttredelsesvedtak som har kilden som hjemmel i hodet, og som setter
  hele loven i kraft på en dato som er passert. Grunnlaget har dokument-id og sitat.
- **Kjent begrensning (juristen godtok den i måling 1 og 2):** `ukjent` betyr her «ikke lest», ikke at kilden er uklar.
  - Fotnoter («Fra … iflg. res. … med unntak av …»), Lovdatas statusfelt og målets endringsmerknader kan si sikkert at bare deler er i kraft.
    De leses ikke i dag.
  - Fotnoten har fast form og står i kildens egen HTML. Den er den billigste sikre kilden hvis dette skal bygges senere.
  - Lovdatas statusfelt «Ikke i kraft» finnes ikke i den rå HTML-en i korpuset.
  - Utelatelsen endres ikke av dette, fordi både NULL og false gir funn.

**Rollen per ledd** (`rettskilde_noder.endringsrolle`, CHECK: `endringsinstruks`, `sitert_tekst`, `ikrafttredelse`, `oppheving`):
- Rollen kobles til noden på Lovdatas id (`kilde_id`). Et listepunkt har id-en til listeelementet.
- Eget innhold lagres ikke. NULL på en node i en klassifisert kilde betyr eget innhold eller ikke koblet.
- Rollen leses av #429 i PR 2 (prosjekteierens valg A).

**Uttømt virkning** (`Vedtaksform.UttomtVirkning`, prosjekteierens valg C) er det `rent_endringsvedtak` skal bety fra PR 2. Kolonnenavnet
beholdes (valg D).

| Verdi | Når |
|---|---|
| `true` | Ren form, og ikraftstatusen er `ja` eller `utlopt` |
| `false` | `blandet` eller `selvstendig`, eller ren form der det er sikkert at vedtaket ikke er helt i kraft (`delvis`, `ikke_i_kraft`) |
| NULL | `ukjent` eller ikke vurdert, eller ren form der ikraftstatusen er `ukjent` |

**Tjenesten og endepunktet:**
- Tjenesten er `VedtaksformTjeneste`, og endepunktet er `POST /api/rettskilder/vedtaksform/klassifiser`.
- Populasjonen er den samme som for disposisjonstypene: gjeldende, primære og delte lover og forskrifter.
- Uten parametere tørrkjøres endepunktet. Med `?skriv=true` lagres resultatet. `?medRader=true` tar med hver kilde, og `?medEnheter=true` tar i tillegg
  med rollen per lest enhet.
- PR 1 skriver ikke `rent_endringsvedtak`.
- Tjenesten er idempotent: i kopien endret andre kjøring 0 kilder og 0 noder.

**Kjørt i en kopi av den delte basen** (`regelide_446`, 2026-11-26), 6 680 kilder:

| Prefiks | Rent endring | Rent ikrafttredelse | Rent oppheving | Blandet | Selvstendig | Ukjent |
|---|---|---|---|---|---|---|
| DEL | 4 | 5 | 0 | 159 | 1 247 | 9 |
| INS | 0 | 0 | 0 | 3 | 180 | 2 |
| LTI | 310 | 18 | 52 | 62 | 347 | 20 |
| NL | 30 | 0 | 0 | 78 | 649 | 1 |
| SF | 43 | 1 | 0 | 27 | 3 321 | 3 |
| STV | 1 | 1 | 0 | 0 | 82 | 0 |
| uten dokument-id | 1 | 0 | 0 | 0 | 0 | 24 |
| **Sum** | **389** | **25** | **52** | **329** | **5 826** | **59** |

- **Overgangen fra markøren fra #395:**
  - Av de 222 med `true` blir 116 rent endringsvedtak, 3 rent opphevingsvedtak, 101 blandet, 1 selvstendig og 1 ukjent.
  - Av de 6 458 med NULL blir 347 rene.
- **Ikraftstatusen:** ja 6 299, delvis 30, ikke i kraft 18, utløpt 22 og ukjent 311. En ikraftsetting i korpus ble fulgt for 8 kilder.
- **Uttømt virkning:** true 406, false 6 174, NULL 100.
- **Roller per ledd:** endringsinstruks 2 030, sitert tekst 27 436, ikrafttredelse 6 093 og oppheving 952. Av disse er 20 061 koblet til noder.
- **DEL/forskrift/1999-06-25-711** er blandet. Grunnlaget er § 1 andre ledd: «Revisorloven kapittel 4 og 5 gjelder ikke for …».

**Presisjonen** (Wilson 95 %; bare lesing mot den delte basen). Filene ligger i `data/fasit/strukturmodell/juristrunde-446/`.

| Måling | Utvalg | Rene | Merknad |
|---|---|---|---|
| Fase 1 | 30, stratifisert per klasse | 16/16 (0,81–1,00) | Totalt 25/30 |
| Måling 1 | 45 rene, stratifisert etter prefiks og tittelsignal, frø 20261126 | 39/45 (0,74–0,94) | Laget med bare hodesignal: 6/10 |
| **Måling 2** | **45 nye rene, frø 20261127, uten kildene fra fase 1 og måling 1** | **44/45 (0,884–0,996)** | Endring 34/34 (0,90–1,00), ikrafttredelse 4/4 (0,51–1,00), oppheving 6/7 (0,49–0,97) |

- **Kravet:** prosjekteieren krevde nedre grense minst 0,85 for de rene klassene samlet (valg E). Måling 2 når kravet med 0,884.
- **Per klasse** er utvalgene for ikrafttredelses- og opphevingsvedtak for små til å nå kravet hver for seg. Det er 25 og 52 slike kilder i hele
  populasjonen.
- **Feilen i måling 2** er N40 (NL/lov/2019-12-13-83). En overgangsregel med «når loven trer i kraft» i en leddsetning ble lest som ikrafttredelse.
  - Feilen er rettet etter målingen.
  - Ingen annen kilde i populasjonen endret klasse av rettingen. De fem lignende kandidatene juristen fant ved tekstsøk, er alle blandet.
  - Presisjonen er regnet som målt, før rettingen.
- **Rettingene etter måling 1:** tittelform kreves (M01, M03, M05 og M08), overgangsoverskriften avslutter endringsdelen (M40), og en tittel med
  overgangsregler gir blandet (M29).
- **Ingen uenighet står igjen.** I runde 2 godtok juristen svarene på innvendingene om ikraftstatusen.
- **Ført til prosjekteieren under #438:** om en kilde som bare er blandet på grunn av en overgangsregel som har løpt ut (M29, M40, N40), skal regnes
  som uttømt.

**Prosjekteierens avgjørelser 2026-11-25** (Johann, på spørsmålene i fase 1 av #446):
- **A.** Rollen per ledd bygges nå, og #429 hopper over sitert tekst og endringsinstrukser i kilder som er i kraft (PR 2). Juristen fastholdt at
  #446 ellers ville gjort #429 dårligere (D10).
- **B.** Navnevedtak og andre engangsvedtak hører til #438.
- **C.** `false` brukes bare når det er sikkert at vedtaket ikke er i kraft. NULL brukes når ikrafttredelsen er ukjent.
- **D.** Kolonnenavnet `rent_endringsvedtak` beholdes, med betydningen «uttømt virkning».
- **E.** Nedre Wilson-grense 0,85 for de rene klassene på et nytt utvalg, og ingen uenighet med juristen igjen, før noe skrives til den delte basen.

**Ikke i PR 1:**
- [Bygget i PR 2, se under] Koblingen til #472, #429 og sveipeutvalget, og avledningen av `rent_endringsvedtak`.
- Fotnoter og målets endringsmerknader i ikraftstatusen.
- De 24 kildene uten rå tekst. Juristen fant at én av dem er opphevet hos Lovdata (fase 1, D11).

**[Ny, #446 PR 2, bygget 2026-11-26] Koblingen til #472, #429 og sveipeutvalget** (prosjekteierens avgjørelse 2026-11-25):
- **`VedtaksformTjeneste` skriver `rent_endringsvedtak`** som «uttømt virkning» (`Vedtaksform.UttomtVirkning`, valg C og D), med grunnlag i
  `rent_endringsvedtak_grunnlag`. Et eksempel på grunnlaget: «Uttømt virkning (#446, …): vedtaksform rent_endringsvedtak, ikraftstatus ja → true».
  `DisposisjonstypeTjeneste` skriver ikke markøren lenger.
- **Sveipeutvalget** (`Sveipeutvalg`) hopper over kilder med ren vedtaksform. Det leser formen, ikke markøren.
- **#472** (`HjemmelOpphevetFunnregel`):
  - `true` gir ikke funn.
  - `false` gir funn uten premissmangelen for #446.
  - NULL gir funn med den mangelen.
  - Et rent vedtak der et mål i «Endrer» ikke er en gjeldende primærkilde i korpus, gir funn med premissmangelen «Mål utenfor korpus» (AK 7,
    `FunnTjeneste.MalUtenforKorpusMangelStart`).
- **#429** (`UtgattAktorFunnregel`):
  - Noder med rollen `sitert_tekst` eller `endringsinstruks` leses ikke når kilden er i kraft (valg A, `NodetreffSitertEndringstekst`).
  - Et rent vedtak med mål utenfor korpus utelates ikke stille: forekomstene leses, og funnet får samme premissmangel.
  - Lagrede funn (oppdaget, ikke gjenåpnet) for par som nå utelates, forklares bort maskinelt, med grunnen i begrunnelsen. De slettes ikke.

**Kaldkjørt i kopien** (`regelide_446`, API på 5487, 2026-11-26):
- Grunnlinjen er funnreglene tørrkjørt med PR 1-koden, som oppfører seg som master. Deretter ble disse kjørt med `?skriv=true`, i denne
  rekkefølgen: vedtaksformen, #472 (med `oppfrisk`) og #429 (med `oppfrisk`).
- Hver kjøring ble gjentatt for å sjekke at den er idempotent. Andre gang ga 0 endrede kilder, 0 nye funn, 0 som forklares bort og 0 som oppfriskes.

| | Før (markøren fra #395) | Etter #446 |
|---|---|---|
| `rent_endringsvedtak` true / false / NULL | 222 / 0 / 6 458 | 406 / 6 174 / 100 |
| Overgang | — | NULL → false 6 054, NULL → true 339, true → false 120, true → NULL 35 |
| **#472**: oppdagede funn | 264, alle med premissmangelen for #446 | **252** |
| #472: utelatt som uttømt virkning | 6 | 18 |
| #472: forklart bort maskinelt (slettes ikke) | — | 17 |
| #472: nye funn (markøren gikk fra true til false: blandet) | — | 5 |
| #472: premissmangelen for #446 (NULL) | 264 | 3 |
| #472: premissmangelen «Mål utenfor korpus» | — | 17 |
| #472: uten noen #446-mangel | 0 | 232 |
| #472 per prefiks | DEL 121, SF 77, LTI 61, INS 4, STV 1 | DEL 120, SF 79, LTI 48, INS 4, STV 1 |
| **#429**: foreslåtte par | 619 | **593** (A 337, B 131, C 125) |
| #429: nodetreff utelatt som uttømt virkning | 43 | 113 |
| #429: nodetreff i sitert endringstekst (ny) | — | 75 |
| #429: nodetreff i rene vedtak med mål utenfor korpus (leses) | — | 54 |
| #429: forklart bort maskinelt (slettes ikke) | — | 33 |
| #429: nye funn | — | 7 (alle i eget innhold i blandede kilder) |

Den nye påstanden er skrevet på 245 av #472-funnene (`oppfrisk`).

[Merknad, kjørt på nytt 2026-11-26 etter at master fikk #506 (#472 PR 5) og #510, i en ny kopi av den delte basen] Utgangspunktet var 416 oppdagede #472-funn (411 og 5 gjenåpnede) og 619 #429-funn. Vedtaksformen ga de samme tallene som over. Endringene etter kjøringen:
- **#472:** 416 → **404** oppdagede funn: 17 forklart bort, 5 nye. Utelatt som uttømt virkning: 18. Premissmangelen for #446 står på 5 funn og «Mål utenfor korpus» på 14. Uten noen #446-mangel: 385. De 5 gjenåpnede er ikke rørt.
- **#429:** 619 → **593** foreslåtte par: 33 forklart bort, 7 nye. Uendret fra kjøringen over.
- **Avvikene skyldes #506:**
  - Grunnlaget i #472 er større (264 → 416, mest nye «uavklart»).
  - To nye kandidater står i kilder med ukjent form (mangelen for #446 gikk fra 3 til 5).
  - Tre rene kilder med mål utenfor korpus er ikke lenger kandidater (17 → 14).
  - Antallet som forklares bort, nye funn, utelatte, klassene og #429 er de samme som over.
- En ny kjøring ga 0 i alle steg.

**Ikke i PR 2:**
- Påstanden i #429 sier fortsatt «Om den bare er et endringsvedtak, er ikke avklart». Den bruker ikke klassen.
- LTI/forskrift/2005-02-18-167 («… gjøres det endringer …») er blandet etter regelen. Ett av de sju nye #429-funnene står der, og bør ses på i
  neste #429-måling.

### 5.23 KI-aktørsveipet: hullet i aktørkatalogen (prosjekteierens avgjørelse 2026-12-07)

**Hvorfor.** Utdanningsdirektoratet (970018131) sto i 175 ledd uten å være en aktør. Ni navnekandidater fra `strukturforslag` var «Godkjent»,
men som generisk omtale (navneformen «utdanningsdirektoratet» uten aktør, Anne Systemforvalter 2026-12-03). Tjenesten «Tilsyn med økonomien i
private barnehager» (t15) kunne derfor ikke importeres. Katalogen bygde på seedet fra august pluss kommunene, og navnesveipene hadde bare dekket en
liten del av korpuset. Prosjekteieren avgjorde at hullet tettes med et maskinelt sveip over hele korpuset. Alt skrives som `maskinelt_foreslatt`,
vises i KI-sporet og skjules i «Kvalitetssikret» (§4.6). Ingen skal godkjenne hundrevis av aktører for hånd. Spørsmålet det flytter er S1
(docs/32 §3): hvem er aktøren bak navnet i loven?

**Aktøren har godkjenning** (migrasjonen `VirksomhetGodkjenning`, docs/20 §2.10): `virksomheter.godkjenning` med strukturkantenes ordliste, og
`virksomheter.oppdagelses_kilde`. Alle eksisterende rader er `godkjent`. `Spor.ErNodeKvalitetssikret` gjelder også aktører. I kjeden er en kant
til eller fra en foreslått aktør et hull i «Kvalitetssikret», og en tjeneste den eier, står i «Hull» (docs/09 §62).

**Sveipet** (`KiAktorsveipTjeneste`, reglene i `KiAktorsveipRegler`, `POST /api/ki-sporet/aktorsveip[?skriv=true]`, tørrkjøring er standard):
- **Utvalget** er gjeldende noder i alle gjeldende, delte rettskilder med tekst: 6 671 kilder og 415 007 noder 2026-12-07. Det er de 10 412
  gjeldende delte kildene minus referansene uten noder. Alle kildeformer er med, også rene endringsvedtak, fordi de har endringsformlene (se under).
- **Kandidatene** kommer fra to mønstre:
  - Ett ord med stor forbokstav som ender på et organord i bestemt entall (lukket liste `Organendelser`: -direktoratet, -tilsynet, -etaten,
    -verket, -nemnda, -ombudet, -kontoret, -registeret, -rådet, -utvalget, -retten osv.). Det må være minst tre bokstaver foran endelsen, og
    genitiv-s fjernes.
  - Flerords- og forkortelsesmønstrene fra navnekandidatsveipet (`FinnKandidaterITekst`, kategorien virksomhet).

  Det brede stor-bokstav-mønsteret er ikke brukt. Det ville sendt hvert egennavn i korpuset til Enhetsregisteret.
- **Klassene**, prøvd i rekkefølge:

| Klasse | Regel | Når | Skrives |
|---|---|---|---|
| a kjent | A1 registernavn, A2 navneform, A3 nodebegrep, A4 orgnr i katalogen, A5 generisk ord | Navnet finnes alt (uten skille på store og små bokstaver). En generisk navneform gir a bare når Enhetsregisteret ikke gir b eller c | Lovens skrivemåte som navneformforslag når treffet gikk via registernavnet eller orgnr (samme regel som #385 AC3) |
| d ikke aktør | D1 | Navnet ender på «-registeret» eller «-registret»: et register, ikke en aktør | Ventende navnekandidater med navnet avvises av maskinen (`behandlet_av` NULL), med regelen som begrunnelse |
| b ny aktør | B1 | Ett aktivt, eksakt navnetreff i Enhetsregisteret i offentlig forvaltning (sektor 6100 eller 6500) | Aktøren (registernavnet rått, #158) og lovens skrivemåte som gjeldende navneform med hjemmel der navnet står (`tekstfunn`), begge `maskinelt_foreslatt` |
| c utgått navn | C1 | Eksakt tidligere navn på én aktiv enhet i Enhetsregisteret (`historiskeNavn`, samme orgnr) | Utgått navneform på enheten, med kilde utenfor korpus «register» (sekundær, lenke til Enhetsregisteret). Et navnebytte er samme aktør, så det skrives ingen etterfølgerkant (§5.9) |
| e tvetydig | E1 flere treff, E2 utenfor offentlig forvaltning, E3 ingen treff, E4 registeret svarte ikke, E5 historisk navn på flere enheter, E6 slettet, E7 registernavnet er det gamle navnet med et tillegg, E8 navnet står i en kilde vedtatt etter navnebyttet | Alt annet | Ingenting. Navnet står i aktørkøen der det alt står |

- **Forvaltningsnivå** settes bare for KOMM og FYLK (docs/20 §7.2). Alle 25 nye fikk «ikke satt».
- **De godkjente kandidatene (punkt 3):** en navnekandidat med status Godkjent og navnet kobles til den nye navneformen, når spennet ikke er tagget
  mot en aktør. En tagg mot en generisk navneform med samme ord flyttes, og den gamle referansen står i proveniensen. Ellers tagges spennet. Den
  generiske navneformen slettes ikke (se «Åpent»).
- **Enhetsregisteret:**
  - Ett navnesøk per ukjent navn, og ett oppslag per aktør i katalogen med orgnr (utenom kommuner og fylkeskommuner) for historikken.
  - Bare organisasjonsnavn sendes.
  - Svarene caches i prosessen, og eventuelt i en fil (`RegelIde:KiAktorsveip:Cachefil`). Det går minst 200 ms mellom kallene, og en feil
    caches aldri.
  - 992 oppslag tok ca. 9 minutter.
- **Idempotent:** en ny kjøring finner de nye aktørene og navneformene i katalogen (A1, A2) og skriver ingenting. b skrives før c, så en enhet
  som både er ny og har et utgått navn, opprettes én gang.
- **Sammenslåinger** (et navn som er gått over i en ANNEN enhet) skrives ikke. Rapporten viser bevisene fra endringsformelen «X» endres til «Y»
  (`Sammenslaing`).
- **[Ny, prosjekteierens avgjørelse 2026-12-07] Forvaltningsdatabasen (Sikt).** Ved opprettelse, nedlegging, sammenslåing, deling, navnebytte og
  flytting mellom departementer sjekkes navnet i Forvaltningsdatabasen (CLAUDE.md §24). Det gjelder særlig klassene c og e og reglene B2, C1–C3
  og E7–E11. Treffet verifiserer funnet fra Enhetsregisteret og endringsformelen, kan gi `eksternt_dokumentert` med kilde utenfor korpus, og
  datoen og endringstypen brukes til å finne vedtaket i korpuset. Det er aldri hjemmel. Sveipet gjør ikke dette maskinelt ennå.
  [Ny, prosjekteierens avgjørelse 2026-12-07, forslag B] Oppslaget: `GET /api/eksterne/forvaltningsdatabasen/sok?navn=` (delstreng, også tidligere
  navn; eksakte treff først) og `GET /api/eksterne/forvaltningsdatabasen/enheter/{id}` (enheten med endringshistorien: kode, dato, bekreftet dato,
  navn, relasjoner, dokumentasjon). `ForvaltningsdatabaseKlient` bruker bare de åpne endepunktene i Sikts API, med cache i prosessen (24 timer,
  feil caches ikke) og minst 300 ms mellom kallene. Ingenting lagres i basen. Hvert svar har Sikts faste sitering og forbeholdet (aldri hjemmel,
  en enhet er ikke nødvendigvis et rettslig organ, datoene er ikke regnet om). Svarer Sikt ikke, gir endepunktet 502.
  ~~Import av endringshendelser (forslag C) venter på svar fra Sikt om lisens og token.~~ [ENDRET 2026-12-08, lest i Sikts API-dokumentasjon og
  på forsiden] Token trengs bare til bulkuttrekkene, og dem trenger vi ikke: oppslag på enkeltenheter er åpne, og en import kan gå enhet for
  enhet for aktørene i katalogen (prosjekteierens avgjørelse 2026-12-08). Sikt oppgir ingen lisens; det eneste vilkåret som står, er sitering i
  fast form. Om forslag C skal bygges, avgjør prosjekteieren; det venter ikke på Sikt. Lovkoblingene per enhet er sammenlignet med DigRett i
  docs/37.

**Kaldkjøringen 2026-12-07** ble gjort i kopien `regelide_aktorsveip` (pg_dump av delt `regelide` samme dag, API 5387). Rapportene står i
`data/fasit/strukturmodell/ki-aktorsveip/kaldkjoring.json`.

| Klasse | Navn | Forekomster |
|---|---:|---:|
| a kjent | 278 (A1 252, A2 26) | 21 497 |
| b ny aktør | 25 | 3 033 |
| c utgått navn | 7 | 237 |
| d ikke aktør | 97 | 2 437 |
| e tvetydig | 882 (E3 863, E2 9, E8 4, E7 3, E1 2, E5 1) | 11 298 |
| Sum | 1 289 | 38 502 |

- **Skrevet:**
  - 25 aktører;
  - 26 navneformer (25 gjeldende for de nye og 1 for en kjent aktør);
  - 7 utgåtte navneformer;
  - 2 navnekandidater avvist (registre);
  - 9 tagger flyttet fra den generiske «utdanningsdirektoratet» til Utdanningsdirektoratet.
- **Ny kjøring:** 0 skrivinger (a 310, b 0, c 0).
- **De 25 nye** (forekomster): Patentstyret 828, Riksrevisjonen 337, Innkrevingsmyndigheten 333, Folketrygdfondet 287, Utdanningsdirektoratet 194,
  Forbrukertilsynet 186, Utlendingsnemnda 134, Trygderetten 127, Nasjonalarkivet 126, Jernbanedirektoratet 97, Nord universitet 66,
  Arbeidsretten 56, Veterinærinstituttet 43, Vegtilsynet 43, Finnmarkskommisjonen 38, Valgdirektoratet 30, Forbrukerrådet 23,
  Mesterbrevnemnda 23, Artsdatabanken 15, Diskrimineringsnemnda 15, Barneombudet 11, Skogtiltaksfondet 8, Regelrådet 7, Bioteknologirådet 4,
  Dagligvaretilsynet 2.
- **De 7 utgåtte navnene** (enheten i parentes): Oljedirektoratet (Sokkeldirektoratet) 65, Petroleumstilsynet (Havindustritilsynet) 64,
  Pasientskadenemnda (Nasjonalt klageorgan for helsetjenesten) 52, Kredittilsynet (Finanstilsynet) 40, Arkivverket (Nasjonalarkivet) 12,
  Bioteknologinemnda (Bioteknologirådet) 3, Kvam kommune (Kvam herad) 1.
- **Utdanningsdirektoratet:**
  - opprettet som `maskinelt_foreslatt` med orgnr 970018131 og Kunnskapsdepartementet som overordnet;
  - navneformen «Utdanningsdirektoratet» er gjeldende, `tekstfunn`, med hjemmel i forskrift 2024/900 § 19-4 første ledd (kilden der navnet står
    flest ganger), og har de 9 taggene;
  - `POST /api/fasit/tjenester/import?fil=barnehageloven.json&torrkjoring=false` ga deretter 16 tjenester (før 15);
  - kjeden for barnehageloven viser 16 tjenester i KI-sporet og 0 i «Kvalitetssikret», fordi alle er fra en KI-laget fasit.
- **Sammenslåinger med bevis i korpuset** (ikke skrevet): Vegdirektoratet → Statens vegvesen (350 forekomster), Rikstrygdeverket → Arbeids- og
  velferdsdirektoratet (37, ikke i katalogen), Regionvegkontoret → Statens vegvesen (7).
- **Kaldsjekket i nettleseren** (web 5373 mot API 5387), fra forsiden via menyen «Aktører»: KI-sporet viser 594 aktører og «25 aktører er bare
  maskinelt foreslått»; ARBEIDSRETTEN har merket «KI-forslag, 1,00 (0,87–1,00), n=25, målt av KI-jurist 2026-12-07». Bryteren gir
  `?spor=kvalitetssikret` og 569 aktører. Aktørsiden for Utdanningsdirektoratet har merket, med regelen og målingen i `title`.

**Målt** av juristagenten (en KI, ikke en menneskelig jurist) på et stratifisert utvalg: `ki-aktorsveip/inndata.json` (76 kort, bygget av
`utvalg.py`) og `runde1/svar.json`. Presisjon = holder / (holder + holder ikke), med Wilson 95 %. Tallene står i presisjonsregisteret med
`malt_av` = `ki-jurist`.

| Klasse | Utvalg | Presisjon | Feil |
|---|---|---|---|
| a | 12 av 278 | 0,92 (0,65–0,99), 11/12 | «Forsvarsombudet» er lederrollen i Ombudsnemnda (forsvarsombudsloven §§ 7 og 9) |
| b | alle 25 | 1,00 (0,87–1,00), 25/25 | ingen |
| c | alle 11 før E8 | 0,73, 8/11. Etter E8: 0,86 (0,49–0,97), 6/7 (samme utvalg, så tallet er optimistisk) | Skattedirektoratet og Tolldirektoratet er gjeldende i lover vedtatt etter navnebyttet (rettet med E8). Pasientskadenemnda er en egen nemnd, ikke et tidligere navn på Helseklage (står igjen) |
| d | 12 av 97 | 1,00 (0,76–1,00), 12/12 | ingen |
| e | 16 av 882 | 0,94 (0,72–0,99), 15/16 | «Polarinstituttet» er kortform for Norsk Polarinstitutt |

Merket på en ny aktør viser b-målingen. Regel E8 ble lagt til etter runde 1. Den tok også Forbrukerombudet og Riksarkivet ut av c, selv om
juristen godtok dem. Prisen er lavere gjenfinning, ikke gjetning.

**Åpent, til prosjekteieren:** [Avgjort 2026-12-07, se §5.23.1]
- **Sammenslåinger (modellvalg).** Skal et navn som er gått over i en annen enhet (Vegdirektoratet → Statens vegvesen, Stiftelsestilsynet →
  Lotteri- og stiftelsestilsynet) bli en utgått navneform på den nye enheten, eller en nedlagt aktør med R etterfolger (§5.9)? Anbefaling: en
  nedlagt aktør med etterfølger, med endringsformelen eller overføringssetningen i korpuset som hjemmel, fordi det var et annet organ (som
  departementene i §5.9).
- **Den generiske navneformen «utdanningsdirektoratet»** står igjen uten tagger. Anbefaling: avvis den. Et egennavn er ikke en generisk omtale, og
  oppslaget er flertydig så lenge begge finnes (§5.7).
- **Pasientskadenemnda** (c) bør avvises som utgått navn og opprettes som egen aktør uten orgnr. Det samme gjelder organer uten egen enhet i
  registeret, som Forbrukerklageutvalget og Riksvalgstyret (e, juristens merknad).
- **Visningsnavnet** for en ny aktør er registernavnet med «Navneform mangler». Grunnen er at bare en godkjent navneform blir visningsnavn (§5.8).

#### 5.23.1 Oppfølgeren: organer uten orgnr, sammenslåinger og rettingene (prosjekteierens avgjørelse 2026-12-07)

**Avgjørelsene** etter #540:
1. Etater som er slått sammen, modelleres som nedlagt aktør med etterfølgerkant, maskinelt foreslått, som departementene i §5.9. Det gjelder bare
   når beviset er dokumentert; uten bevis står navnet i e.
2. Pasientskadenemnda avvises som utgått navn og opprettes som egen aktør uten orgnr, med hjemmel fra lovteksten.
3. Den generiske navneformen «utdanningsdirektoratet» avvises.
4. Organer uten orgnr opprettes som maskinelt foreslåtte aktører med hjemmel fra lovteksten, når lovteksten oppretter dem entydig. Forsvarsombudet
   (rolle) og Polarinstituttet (kortform) rettes etter juristrunde 1.

**Nye regler i sveipet** (samme endepunkt, tørrkjøring er standard, idempotent):

| Regel | Når | Skrives |
|---|---|---|
| B2 (b) | Ingen enhet i Enhetsregisteret har navnet, og lovteksten oppretter eller definerer organet i nøyaktig én rettskilde. Merknader er aldri med (§5.14). Opprettelsesreglene: **O1** «NAVN er/skal være et … organ/nemnd/utvalg/råd …» (høyst fire ord foran organordet); **O2** «Kongen/Stortinget/departementet (skal) oppnevne/opprette/nedsette et <navnet i ubestemt form>», ikke ved «kan» og ikke når andre oppretter (et organ per sak eller virksomhet); **O3** «<navnet i ubestemt form> (NAVN)». B2 går foran C1: et organ loven oppretter, er ikke et utgått navn | Aktøren uten orgnr (`ki-aktorsveip:lovtekst-opprettelse`), lovens skrivemåte som gjeldende navneform med hjemmel i bestemmelsen (`tekstfunn` ved O1/O3, `normalisering` ved O2). Sveipets eget utgåtte forslag med samme navn trekkes tilbake (avvist og arkivert) |
| C2 (c) | Endringsformelen «X» endres til «Y» i korpuset, Y (også i genitiv) er en kjent aktør, og ingen enhet har navnet | Nedlagt aktør X (`livsstatus nedlagt`, `aktiv false`, ingen datoer: formelen sier når teksten ble endret, ikke når organet ble nedlagt), navnet som gjeldende navneform med hjemmel i formelen, og R etterfolger Y → X (`fortolkning`, ordlyd og kontekst_system, `monster:aktorsveip-endringsformel`) |
| E9 | Lovteksten oppretter et organ med navnet i flere rettskilder | Ingenting |
| E10 | Lovteksten oppretter organet, men registeret har en enhet i offentlig forvaltning med navnet i ubestemt form til slutt («NORGES FORSKNINGSRÅD» for «Forskningsrådet»): mulig kortform | Ingenting |
| E11 | C2-beviset finnes, men navnet står i en kilde vedtatt etter endringsvedtaket (juristrunde 2, c2-01) | Ingenting |

**Rettingene** (`KjorRettingerAsync`, idempotente, i rapporten under `rettinger`):
- **G1:** en generisk navneform uten tagger med samme ord som en aktørs navneform avvises: «utdanningsdirektoratet».
- **J1:** navneformen «Forsvarsombudet» på Ombudsnemnda (971527439) avvises. Rollen «forsvarsombudet» opprettes med hjemmel i forsvarsombudsloven § 7
  første ledd («Stortingets forsvarsombud (forsvarsombudet)»), `tekstfunn`.
- **J2:** Norsk Polarinstitutt (971022264) opprettes fra Enhetsregisteret, med «Norsk Polarinstitutt» som gjeldende navneform der navnet står, og
  kortformen «Polarinstituttet». Kortformen står bare i merknader, som aldri er hjemmel (§5.14), og har derfor ingen hjemmel og ingen
  kunnskapsstatus.
- Sveipets egne utgåtte navneformer som ingen har vurdert, regnes ikke lenger som kjent, så reglene vurderer dem på nytt. Det er slik
  Pasientskadenemnda blir trukket tilbake. Gir C1 det samme, skrives ingenting («finnes» telles ikke som skriving).

**Kaldkjøringen 2026-12-07** ble gjort i kopien `regelide_aktorsveip3`, en pg_dump av delt `regelide` etter #540 (API 5387, rapportene i
`ki-aktorsveip/kaldkjoring2.json`):
- **Klassene:** a 303, b 15 (alle B2), c 7 (C1 6, C2 1), d 97, e 867 (E3 840, E9 6, E10 1, E11 1 og de andre som før).
- **Skrevet:**
  - 15 aktører uten orgnr med gjeldende navneform: Undersøkelsesmyndigheten, Forbrukerklageutvalget, Pasientskadenemnda, Fordelingsutvalget,
    Tariffnemnda, Partilovnemnda, Godkjenningsnemnda, Finansfondet, Personvernnemnda, Arbeidsmiljøutvalget, Riksvalgstyret, Abortklagenemnda,
    Polarutvalget, Elevrådet, Samordningsrådet;
  - 1 utgått navneform trukket tilbake (Pasientskadenemnda på Helseklage);
  - 1 nedlagt aktør med etterfølger (Regionvegkontoret ← Statens vegvesen);
  - 6 rettinger (G1, J1 ×2, J2 ×3).
- **Ny kjøring:** `skrivinger` er tom (a 320).
- **Uendret:** tjenesteimporten gir fortsatt 16 tjenester.
- **Ikke skrevet:**
  - Vegdirektoratet er E11, fordi navnet står i kilder vedtatt etter endringsforskriften 2019.
  - Rikstrygdeverket står i e, fordi «Arbeids- og velferdsdirektoratet» ikke er en kjent aktør og ikke er i registeret.
  - Stiftelsestilsynet, Landbrukstilsynet og Luftfartsverket står i e, fordi korpuset ikke har en endringsformel for dem. Stiftelsesloven bruker
    fortsatt «Stiftelsestilsynet».

**Målt** av juristagenten (KI) på alle navn i de nye klassene, `ki-aktorsveip/inndata2.json` og `runde2/svar.json` (30 kort):

| Regel | Presisjon (Wilson 95 %) | Feil |
|---|---|---|
| B2 | 0,80 (0,55–0,93), 12/15 | «Undersøkelsesmyndigheten» er et definert begrep (Statens havarikommisjon er undersøkelsesmyndighet); «Arbeidsmiljøutvalget» og «Elevrådet» er ett organ per virksomhet eller skole |
| C2 | 0/2 før E11, 0/1 etter (samme utvalg) | Vegdirektoratet er ikke nedlagt (rettet med E11). «Regionvegkontoret» betegnet flere regionkontorer i samme etat |
| E9 og E10 | 0,71 (0,36–0,92), 5/7 | Kulturrådet og Kystvaktrådet er ett organ som en lov og en forskrift eller instruks begge oppretter |
| Rettingene | 1,00 (0,61–1,00), 6/6 | ingen |

**Uenighet som står igjen** (juristen mot avgjørelsen, til prosjekteieren):
- ~~**Regionvegkontoret.**~~ [Avgjort på #542: juristen fikk rett, se under (C3).]
  - Juristen: navnet betegnet flere regionkontorer innenfor Statens vegvesen. Det bør være en utgått, generisk navneform under 971032081, ikke én
    nedlagt aktør.
  - Avgjørelsen (1): navnet er nevnt som en sammenslåing, og formelen er beviset.
  - Bygget etter avgjørelsen. Kan avvises på aktørsiden.
- **Vegdirektoratet.** Juristen mener det bør registreres som organisasjonsledd under Statens vegvesen, slik som Skatte- og Tolldirektoratet (E8).
  Det er ikke bygget, fordi det er en ny modell for ledd i en etat.
- ~~**B2-feilene**~~ [Avgjort på #542: rettet med E12 og E13, se under.] (Undersøkelsesmyndigheten, Arbeidsmiljøutvalget, Elevrådet) står som maskinelle forslag i KI-sporet. Merket viser 0,80, og de kan
  avvises på aktørsiden. Ingen regel skiller «ett organ per virksomhet» fra «ett organ» uten å gjette.
- **Juristens tilleggsrettinger, ikke bygget:**
  - hovednavnet «Statens finansfond» og «Det interdepartementale polarutvalg» med kortformen;
  - «Klagenemnden» i patentloven bundet til Klagenemnda for industrielle rettar;
  - «Forskningsrådet» som kortform for Norges forskningsråd;
  - E9 for Kulturrådet og Kystvaktrådet.

**[Ny, prosjekteierens avgjørelse 2026-12-07 på #542] Rettet etter juristrunde 2:**
1. **E12, ett organ per enhet.** Et organ som loven pålegger hver virksomhet, skole eller lignende å ha, er ikke én aktør. Sveipet ser etter
   «hver/kvar/enhver/alle …» eller «I virksomhet …» foran «skal (det) ha/være (et) <ubestemt form>» i samme setning:
   - opplæringslova: «Kvar grunnskole og vidaregåande skole skal ha eit elevråd»;
   - arbeidsmiljøforskriftene: «I virksomhet hvor det jevnlig sysselsettes minst 30 arbeidstakere, skal det være arbeidsmiljøutvalg».
2. **E13, en rolle.** «Statens havarikommisjon er undersøkelsesmyndighet» betyr at et navngitt organ ER ordet, uten artikkel og med et organord
   til slutt. Da er ordet en rolle det organet har.
3. **E12 og E13 stopper bare B2.** De avgjør ikke noe annet. Korpuset har også en setning med «hver … skal ha et regionvegkontor».
4. **C3, utgått generisk navn.** C2-beviset finnes, men navnet står i flertall med liten forbokstav («regionvegkontorene»). Da betegnet navnet flere
   enheter i etterfølgeren. Det blir en utgått navneform på etterfølgeren (grunn `utgatt`, hjemmel i endringsformelen), ikke en nedlagt aktør.
   Juristen fikk rett for Regionvegkontoret.
5. **Egne forslag trekkes tilbake.** Sveipets egne B2- og C2-aktører som ingen har vurdert, regnes ikke som kjent og vurderes på nytt hver gang. En
   aktør reglene ikke lenger gir, settes til `avvist` med navneformene og etterfølgerkantene (`TrekkEgneAktorerAsync`). Et avvist forslag foreslås
   ikke på nytt. Aktørlista viser aldri en avvist aktør, i noen av sporene.

**Kaldsjekket 2026-12-07:**
- **I kopien `regelide_aktorsveip3`**, som hadde skrivingen fra før rettingen:
  - tørrkjøringen trakk tilbake Undersøkelsesmyndigheten, Arbeidsmiljøutvalget, Elevrådet og Regionvegkontoret (C2);
  - skrivingen la til «Regionvegkontoret» som utgått navn på Statens vegvesen;
  - en ny kjøring ga tom `skrivinger`, og tjenesteimporten gir 16.
- **I en ny kopi `regelide_aktorsveip4`** av den delte basen, uten noe fra oppfølgeren:
  - **Tørrkjøringen:** a 303, b 12 (alle B2), c 7 (C1 6, C3 1), d 97, e 870 (E3 840, E12 2, E13 1, E11 1, E9 6, E10 1, resten som før).
  - **Skrivingen:** 12 aktører uten orgnr, 12 navneformer, 1 utgått navneform trukket tilbake (Pasientskadenemnda), 1 utgått navn
    (Regionvegkontoret) og 6 rettinger.
  - **Ny kjøring:** tom `skrivinger`. Tjenesteimporten gir 16.

**Målingen** (presisjonsregisteret):
- B2 er 12/12 etter E12/E13, mot 12/15 før. Det er samme utvalg, så tallet er optimistisk.
- C3 er 1/1 og E12/E13 3/3. Begge er det juristen korrigerte til, på samme utvalg.
- C2 er ikke målt. Regelen gir ingen forslag i korpuset nå.

#### 5.23.2 Rettinger etter verifiseringen mot Forvaltningsdatabasen (prosjekteierens avgjørelse 2026-12-07)

**Hvorfor.** Verifiseringen mot Forvaltningsdatabasen (CLAUDE.md §24) viste at to av de 25 nye aktørene fra §5.23 er nedlagt etter vedtak i
korpuset, og at to etterfølgerkanter har en forgjenger som lever. Databasen pekte på feilene. Hjemmelen er vedtakene; databasen leses ikke av
rettingen. Spørsmålet det flytter er S1: hvem var aktøren bak navnet på datoen?

**Rettingene** (`ForvaltningsdatabaseRettinger`, `POST /api/ki-sporet/fdb-rettinger[?skriv=true]`, tørrkjøring er standard, idempotent,
`oppdagelses_kilde = monster:fdb-retting`):
- **Regelrådet** (916195613) blir nedlagt aktør: `livsstatus nedlagt`, `aktiv false`, gyldig til 2026-02-28, og den gjeldende navneformen får samme
  gyldig til. R avvikler fra Kongen i statsråd som `tekstfunn`, gyldig fra 2026-03-01, hjemmel FOR-2025-08-15-1659 første ledd («Regelrådet
  avvikles fra 1. mars 2026»). Ingen etterfølger følger av teksten, så aktøren viser «Hovedetterfølger ukjent» (§5.9.3 S3).
- **Dagligvaretilsynet** (925775908) blir nedlagt aktør med R avvikler som `tekstfunn`, gyldig fra 2026-04-30, hjemmel FOR-2026-04-17-601
  punkt 2 («Dagligvaretilsynet avvikles 30. april 2026»). Gyldig til settes ikke: vedtaket sier ikke entydig om 30. april er siste dag.
  R etterfolger Konkurransetilsynet → Dagligvaretilsynet er bare en fortolkning (ordlyd, kontekst_system) og et maskinelt forslag. Vedtaket sier
  ikke hvem som overtar; hjemmelen er dagligvareloven § 11 første ledd («Konkurransetilsynet fører tilsyn …») slik ikraftsettingen gjør den
  gjeldende. Et maskinelt forslag teller ikke for S3, så aktøren viser fortsatt «Hovedetterfølger ukjent» til et menneske har vurdert kanten.
- **Avvist med begrunnelse** (kanten slettes ikke): R etterfolger Kommunal- og distriktsdepartementet → Digitaliserings- og
  forvaltningsdepartementet (2024, utskilling) og fasitkanten u252 i energiloven (Klima- og miljødepartementet → Energidepartementet,
  ressortoverføring av en lovdel). Forgjengeren lever i begge, så de bryter avgjørelse 2 i §5.9. Fasitimporten lager ikke u252 på nytt
  (`tidligere_avvist`); fasitfila er uendret.
- Et forslag et menneske har avvist, foreslås ikke på nytt. Godkjenningen på aktørene endres ikke (de er fortsatt `maskinelt_foreslatt`).

**Funnet i utredningsinstruksen** kommer fra maskinregelen for utgåtte aktører (§5.15), ikke fra rettingen: når Regelrådet er nedlagt, gir
`POST /api/funn/maskinregel/utgatt-aktor?rettskildeId=<utredningsinstruksen>&skriv=true` ett funn (gruppe D) med forekomstene i punkt 4-3 første og
andre ledd («Regelrådet», «Regelrådets»). Regelen kjøres avgrenset til den ene rettskilden: en kjøring over hele korpuset ville også skrevet
andre ventende funn (65 nye i kopien), blant dem to treff i vedlegget til fullmakten om felles innkjøpsavtaler (lista per 1. juli 2021), som
ikke er vurdert.

**Kaldkjøringen 2026-12-07** i kopien `regelide_fdb` (pg_dump av delt `regelide`, API 5387): tørrkjøringen ga 7 endringer og 0 «ikke gjort»;
skrivingen ga de samme 7; en ny kjøring ga 0. Maskinregelen avgrenset til utredningsinstruksen ga 0 par før rettingen og 1 nytt funn etter, og 0
nye ved ny kjøring. Kaldsjekket i nettleseren (web 5373 mot API 5387, fra forsiden via «Aktører»): Regelrådet viser «Nedlagt fra 01.03.2026» og
«Hovedetterfølger ukjent», Dagligvaretilsynet «Nedlagt» og «Hovedetterfølger ukjent».

#### 5.23.3 Oppfølgerne etter docs/37 (prosjekteierens avgjørelse 2026-12-08)

Tre oppfølgere etter sammenligningen av lovkoblingene (docs/37 §9). Kaldsjekket i kopien `regelide_fdbopp` (pg_dump av delt `regelide`
2026-12-08, API på 5387).

**1. Prioriteringen** (`KiPrioriteringTjeneste`, `GET /api/ki-sporet/prioritering[?topp=N]`): gjeldende lover i korpuset der en statlig aktør
som er koblet entydig til en enhet i Forvaltningsdatabasen, står i enhetens lovliste, navnet står i loven, og DigRett ikke har noen kobling.
Rangert etter antall aktører, så ledd med navnet. Den lager ingen forslag og ingen kanter; den sier bare hvilke lover KI-sveipene bør analysere
først. Bare gruppen der navnet står i loven er med (juristen: 12 av 12, mot 4 av 12 uten). Bruker oppslaget fra #545 (`ForvaltningsdatabaseKlient`,
utvidet med orgnr, grunndata og lovlisten), åpne endepunkter, cache i prosessen og Sikts sitering i svaret. I kopien: 129 lover og 425 par. Toppen
står i docs/37, vedlegget. [Endret, prosjekteierens avgjørelse 2026-12-08] Statsforvalterembetene teller som én aktør, klassen «statsforvalter»
(`SlaSammenKlasse`): klassens ledd er leddene der minst ett embete er nevnt. Kaldsjekket i `regelide_test` 2026-12-10: 129 lover, 182 par etter
klassen. Se docs/37 §9 punkt 1.

**2. Statsforvalterne i klassen** (`StatsforvalterKlasseTjeneste`, `POST /api/ki-sporet/statsforvalter-klasse[?skriv=true]`, tørrkjøring er
standard, idempotent):
- **Hvorfor en kant:** klassen «statsforvalter» har ingen medlemsregel (`medlemskapsregel` NULL). `KlassemedlemskapTjeneste.UtledAsync` gir derfor
  ikke noe svar, og `KompetanseViaKlasseTjeneste` leser bare registrerte M-kanter. Kanten manglet altså ikke bare i en visning. For kommunene
  utledes medlemskapet av områderegisteret, og der skrives ingen kant (#384); for statsforvalterne finnes ingen slik regel.
- **Kanten:** M `medlem_av` fra hvert levende embete med forvaltningsnivået «statsforvalter» til klassen koden peker på
  (`kodeliste_koder.klasse_begrep_id`). Hjemmelen er klassens egen (FOR-2020-12-18-2867 punkt 1, navnet Statsforvalteren på fylkesmannsembetene),
  `fortolkning` (ordlyd, kontekst_system), `maskinelt_foreslatt`, `oppdagelses_kilde = monster:forvaltningsniva-klasse`. Begrunnelsen sier at
  grunnlaget er forvaltningsnivået, satt fra den håndleste lista over de ti embetene (#312).
- **Ikke gjort:** finnes det en M-kant fra embetet til klassen, avvist eller ikke, skrives ingen ny. Har klassen fått en medlemsregel, skrives ingenting.
- **I kopien:** tørrkjøring 10 nye, skriving 10, ny kjøring 10 «finnes». Statsforvalteren i Vestfold og Telemark får 28 kompetanser via klassen
  (15 fortolkning, 13 uavklart), før 0.
- **Ikke endret:** kjeden (`KjedeTjeneste`) for et valgt embete sier fortsatt at klassen ikke har en medlemsregel. Den spør bare regelen, ikke
  M-kantene.

**3. Oreigningslova** (§5.15, merknaden om den passive formelen): kgl.res. 2003 nr. 348 og 794 sto som gjeldende, men oreigningsforskrifta § 10
andre ledd opphever dem. `OpphevetKildeTjeneste` (`POST /api/kildefeil/opphevet-av-annen-kilde?dokumentId=…[&skriv=true]`) kjører R8 for oppgitte
kilder og sender dem med bevis til kildefeilkøen (type `opphevet_av_annen_kilde`, mekanisme `monster:r8-oppgitte-kilder`). Uten bevis skrives
ingenting, og kilden legges fram som funn til vurdering. En kildefeil av samme type fra en annen mekanisme gir ingen ny, og en avvist kildefeil
overstyrer beviset. I kopien: 2 nye, ny kjøring 0.

### 5.6 Konvertering av eksisterende data

| Fra | Til | Automatisk? |
|---|---|---|
| `VirksomhetRelasjon` (10 rader lokalt) | R-kanter, samme typekode | Ja — 1:1, ingen tap. **Bygget #311:** 10 → 10 (8 hjemlet; 2 uten hjemmel → kilde utenfor korpus `nettside_annet` + `sekundaer`). **Kodene harmonisert i #330:** 10 → 10, se §4.3 |
| `GruppeMedlemskap` (3) | M-kanter | Ja — 1:1. **Bygget #311:** 3 → 3 |
| `Myndighetstildeling` (16) | M eller I, avhengig av målets nye nodetype | **Bygget #311** (etter #310): 16 → 15 M (14 klasse + 1 område) + 1 I (rolle) |
| `Begrep(gruppe)` (13) | klasse / rolle / område / organ | **Nei** — må avgjøres av et menneske (liste i sak) |
| `Begrep(administrativ_inndeling)` (0) | område | Ja |
| Kommuner/fylker | område-noder fra Kartverket kommuneinfo (15 fylker, 357 kommuner) + `O bestar_av` + `A har_ansvarsomrade` kommune→eget territorium | Ja — entydig nøkkel (kommunenummer innen gyldig inndeling). **Bygget #312:** 357 O-kanter; 355 territoriekanter (Herøy 1515 og Våler 3114 mangler som virksomhet i katalogen — `OrganisasjonsregisterSeed` slår like navn sammen, egen sak) |

## 6. Designtest — kan modellen uttrykke fasiten?

`designtest.py` (lagt ved under `data/fasit/strukturmodell/`) klassifiserer hvert utsagn: kan dagens
modell / den reviderte modellen lagre det? «Delvis» for revidert betyr at utsagnet kan lagres, men
ikke avgjøres uten regelevaluering (intensjonale klasser, bostedsregion, komplement).

| Kilde | Strukturutsagn | Dagens: ja | Dagens: delvis | Revidert: ja |
|---|---|---|---|---|
| Sameloven | 269 | 10 % | 19 % | 93 % |
| Energiloven | 229 | 1 % | 81 % | 100 % |
| Helse- og omsorgstjenesteloven | 156 | 6 % | 63 % | 100 % |
| Spesialisthelsetjenesteloven + helseforetaksloven | 268 | 4 % | 38 % | 99 % |
| Domstolloven | 807 | 2 % | 15 % | 100 % |
| **Alle 1865 utsagn** | — | **3 %** | **30 %** | **92 %** (+ 1 % delvis, 7 % senere lag) |

Dagens «delvis» er nesten bare kompetanse, som kan presses inn i `Myndighetstildeling` via et
gruppebegrep («forskriftsmyndighet etter § X»), men uten at kompetansetypen blir spørrbar. Revidert
«ja» fordeler seg slik på kanttypene: O 578, K 514, R 266, A 176, M 65, G 61, T 21, I 14 (P 77 etter juristgjennomgangen).

[ENDRET, issue #312] Etter fasitrettelsen gir `designtest.py` 1 797 utsagn, revidert ja 91 % (1 640), delvis 1 %,
senere lag 8 %; domstolloven 739 strukturutsagn, revidert ja 100 %.

[ENDRET, issue #356] Etter konverteringen for #356 (med juristrunden): 1 802 utsagn, revidert ja 95 % (1 720), delvis 21, senere lag 61 (+ «avtalene kan ikke overdras», avtalens innhold).

[ENDRET, issue #355] Etter konverteringen for #355: 1 809 utsagn, revidert ja 96 % (1 728), senere lag 60 (+ ankeadgang u102/u108).

[ENDRET, issue #353] Etter plikt-konverteringen (§4.5): 1 798 utsagn, revidert ja 96 % (1 719), delvis 1 %, senere lag 3 % (56:
møteplikt, saksforberedelse, rettigheter, hefte, avtalens innhold). Revidert «ja» per element: K 637, A 508, O 177, R 159, P 77,
M 65, G 61, T 21, I 14.

**Forbehold:** «ja» for revidert modell betyr at utsagnet har en plass med de egenskapene det trenger
— ikke at modellen er bevist. Beviset er at strukturen for de fem kildene faktisk lastes inn og at
spørsmålene i §6.1 besvares fra data. Det er akseptansekriteriet for epic-saken.

### 6.1 Spørsmålene beviset måles mot

Tommelfingerreglene fra forslaget, som spørringer mot de fem kildene:

1. Hvilke rettssubjekter finnes? 2. Hvilke organer tilhører et rettssubjekt? 3. Hvilke
organisatoriske enheter finnes? 4. Hvilke roller finnes? 5. Hvilke geografiske/jurisdiksjonelle
områder finnes? 6. Hvilke relasjoner finnes mellom disse? 7. Hvem er underlagt hvem? 8. Hvem fører
tilsyn med hvem (og med hvilket regelverk)? 9. Hvem er klageinstans for hvem? 10. Hvilke aktører har
ansvarsområde i hvilke områder? 11. Hvilke aktører har myndighet innenfor hvilke områder?

Pluss to som følger av funnene: 12. Hvem har hvilken kompetanse etter hvilken paragraf (S1)?
13. Gitt en kommune: hvilken statsforvalter, tingrett og helseregion gjelder for den (S6)?
[Ny, #355] 16. Hvem kan sette inn en fast dommer (utnevning, ikke konstitusjon)? 17. Hvem er ankeinstans for X tingrett (avledet)?
[Ny, #353] 14. Gitt en kommune: hvem har den plikt overfor (samarbeid, avtale, betaling …), og hvor står det (S6)?
15. Hvem forvalter en ordning (folketrygden), etter hvilket kapittel (S1)?

## 7. Ikke løst / åpne beslutninger

1. ~~**Konsolidering av kanttabellene**~~ — **avgjort og bygget (#311):** Johann valgte A, full
   konsolidering. Se §4.3.
2. **Reklassifisering av de 13 gruppebegrepene** — liste i sak; Johanns valg per rad.
3. **Sametinget** passer ikke rent i én nodetype (folkevalgt organ uten oppgitt rettssubjekt som
   likevel ansetter og trer inn i rettigheter). Fasiten bruker `organ` med kommentar.
4. **Intensjonale og geometriske klasser** («offentlig organ» = tjenestekrets overlapper
   forvaltningsområdet) lagres som kriterium-tekst; å *avgjøre* medlemskap krever regelevaluering
   (senere lag).
5. **Erstattede rettskildeversjoner** har noder med `entitetsstatus = 'gjeldende'` — alle korpus-
   tellinger må filtrere på rettskildens status. Egen sak.
6. **Fasiten er ikke menneskelig verifisert** (§2).

## 8. Byggerekkefølge

Se epic-saken #318 (delsaker #306–#317). Kort: (1) fasit + måleoppsett + dette notatet → (2) deterministisk
konvertering målt mot fasit → (3) KI-konvertering, samme kontrakt → (4) områderegister fra Kartverket
→ (5) nodetype-akse + reklassifisering → (6) kanttabell (etter Johanns konsolideringsvalg) →
(7) import av konverteringsresultat til forslagskø → (8) oppløsning av generiske omtaler →
(9) beviset: de fem kildene lastet, §6.1 besvart.

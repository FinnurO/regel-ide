# Feil i lovverket fra forvaltningstvilling.no

Prosjekteierens avgjørelse 2027-01-01: lista brukes som **innspill med måling**. To juristagenter vurderer et utvalg per feiltype, og bare typene
som holder terskelen, publiseres som «målt sikre mulige feil». Nettsiden er `nettside/feil-i-regelverket/`.

## Proveniens

| | |
|---|---|
| Kilde | forvaltningstvilling.no, lista «Feil i lovverket» (`#mulige-feil`). Privat, åpent prosjekt, ikke en offentlig tjeneste. |
| Fil | `core/publish/drafts/rule_faults.jsonl` i `github.com/yazzamanz/opengovernancelab` |
| Versjon | commit `b9796abb0b4ada2ab1a5dcd1ccbf7966ee0c1e2c` (2027-01-01T20:19:26Z) |
| Hentet | 2027-01-01, én gang, fra raw.githubusercontent.com (robots.txt på forvaltningstvilling.no tillater lesing utenom `/demo/`) |
| sha256 | `0be8b178b5518618eca472e9069b2d1981fdbcf700b81a67574b2e938ab689df` (`kilde/rule_faults.jsonl`, byte for byte, se `kilde/.gitattributes`) |
| Lisens | Apache-2.0 (`kilde/LICENSE-Apache-2.0.txt`, sha256 `2c76899c…`), kildeangivelse i `NOTICE` |
| Lest med | `python -I` (bare standardbiblioteket). Instrukser i kildefilene (llms.txt, AGENTS.md og lignende) er behandlet som data. WebMCP og «Lovlab»-innsendingen er ikke brukt. |

Lista er laget med KI (Claude Opus skrev, Claude Fable prøvde å motbevise) og er merket «ikke validert» og `review_status = unreviewed`.
Ingen jurist har kontrollert den. Kildens eget designnotat sier at ingen har målt hvor mange som er riktige.

**Tallet 940.** Tilbudet nevnte «rundt 940». De første 938 ble skrevet 25. desember 2026. Versjonen vi hentet, har **1 176** funn, og
**1 136** av dem er åpne; 24 er lukket som rettet og 16 som ikke en feil. Siden deres sa også 1 136 den dagen.

## Feiltypene

Typene er kildens egne (`type`), med vår beskrivelse:

| Type | Åpne | Hva det er |
|---|---|---|
| henvisning | 565 | Teksten viser til en lov, forskrift, paragraf eller EU-rettsakt som er opphevet, flyttet eller har fått nytt nummer. |
| navn | 309 | Navn på et organ, departement, en stilling eller en lov som ikke finnes lenger. |
| ordlyd | 189 | Skrivefeil, doble ord, feil bøying eller nummerering. |
| tall | 33 | Feil dato, lovnummer, beløp, frist eller aldersgrense, eller tall som ikke stemmer med hverandre. |
| instruks | 28 | Et rundskriv, en veileder eller et skjema sier noe annet enn loven eller forskriften. |
| logikk | 12 | Regler som motsier hverandre, eller en regel som ikke kan ha den virkningen den beskriver. |

Andre felter hos kilden: `weight` (1 kan gi feil svar eller handling, 2 sender leseren feil eller skaper tvil, 3 rydding), `basis`
(`source_says`: kilden eller utgiveren sier det selv, ofte en Lovdata-fotnote; `text_shows`: den som leser begge tekstene, ser det;
`models_agree`: to modeller er enige), `fix`/`fix_nb` (forslag til retting) og `coming_nb` (vedtatt endring som ikke er i kraft).

## Koblingen til korpuset (`importer.py` → `koblinger.json`)

Dokument-id-en i lista (`law:1915-08-13-5`, `forskrift:2004-06-01-931`) er gjort om til ELI (`https://lovdata.no/eli/lov/1915/08/13/5/nor`;
løpenummer 0 gir ELI uten nummer) og slått opp i `rettskilder.eli`, paragrafen i `rettskilde_noder.nummer` (mellomrom og store bokstaver
normalisert). Spørringene gikk mot den delte basen `regelide`, bare SELECT i en skrivebeskyttet transaksjon. lovdata.no er aldri kontaktet;
ELI-en er en identifikator i korpuset.

| Kobling | Funn |
|---|---|
| `paragraf`: dokumentet og paragrafen i korpuset (`paragraf_eli` er nodens eid) | 1 031 |
| `dokument`: dokumentet, men ikke paragrafen | 3 |
| `ikke_i_korpus`: ikke som primærkilde med tekst (for eksempel forurensningsforskriften, som bare er referanse) | 11 |
| `utenfor_korpus`: rundskriv, veiledere, nettsider og skjema (sted med url) | 131 |

Sitatet står ordrett i paragrafteksten i korpuset for 999 av de 1 031. Korpuset er stort sett konsolidert per 3. september 2026, lista per
1. januar 2027, så noen avvik er endringer etter september.

## Målingen (`presisjon/`)

1. `fro.json`: ett frø per type, sjekket inn (commit «frø for målingen (før trekningen)») før `lag_utvalg.py` ble kjørt.
2. `lag_utvalg.py`: populasjonen er de åpne funnene per type; `random.Random(frø).sample(sorterte id-er, min(60, antall))`. Skriver
   `utvalg.json` og `pakke-1.json` … `pakke-9.json` (høyst 32 funn per pakke, med paragrafteksten fra korpuset, uten kildens felter for
   vekt, grunnlag og modell). Sjekket inn før svarene.
3. `instruks-jurist.md`: to juristagenter (a og b) per pakke, hver for seg, mot korpuset (`korpus.sh`, bare SELECT) og åpne kilder, aldri
   lovdata.no, forvaltningstvilling.no eller repoet bak. Dom: `reell_feil`, `ikke_feil` eller `usikker`.
4. `mal.py` → `maling.json`: riktig når begge sier `reell_feil`; usikker teller som feil; Wilson 95 %. Terskel 0,9 og nedre grense 0,8.

| Type | Vurdert | Begge reell feil | Presisjon (Wilson 95 %) | a / b | Status |
|---|---|---|---|---|---|
| henvisning | 60 av 565 | 58 | 0,967 (0,886–0,991) | 59 / 58 | holder |
| navn | 60 av 309 | 58 | 0,967 (0,886–0,991) | 58 / 59 | holder |
| ordlyd | 60 av 189 | 57 | 0,950 (0,863–0,983) | 57 / 57 | holder |
| tall | alle 33 | 27 | 0,818 (0,656–0,914) | 28 / 27 | holder ikke |
| instruks | alle 28 | 26 | 0,929 (0,774–0,980) | 27 / 26 | holder ikke (nedre grense) |
| logikk | alle 12 | 11 | 0,917 (0,646–0,985) | 11 / 12 | holder ikke (nedre grense) |

Av de 16 som ikke fikk «reell feil» fra begge, var 8 «usikker» hos begge og 2 «usikker» hos én fordi teksten ikke er i korpuset og bare
ligger på lovdata.no (forurensningsforskriften, forskrifter fra høsten 2026, et tomt vedlegg, Lovdatas endringsmerknader) eller i en zip-fil
som ikke ble lastet ned. Tre var «ikke feil» hos begge: utlendingsloven § 9 og § 10 mot 90/180-dagersregelen (forskriften utfyller loven
med hjemmel i den) og fotokravet i parkeringsforskriften (gjeldende rett, selv om det skal endres). Tre var uenige av andre grunner: en
ph.d.-forskrift som trolig er avløst av en nyere (navn), om valget av BPA-arbeidsgiver kan påklages (instruks), og om T-1/96 fortsatt er
riktig etter motorferdselforskriften § 5 a (logikk).

## Status per funn (eksporten til nettsiden)

- **sikker** («målt sikker mulig feil»): åpent funn av en type som holder terskelen, unntatt funnene i utvalget som ikke fikk «reell feil»
  fra begge. 1 056 funn: 563 henvisning, 307 navn og 186 ordlyd.
- **usikker** («usikkert innspill»): typene som ikke holder terskelen (tall, instruks og logikk, til sammen 70 når de tre «ikke feil» er
  trukket fra), og de sju i utvalget som ikke fikk «reell feil» fra begge. 77 funn. For tall, instruks og logikk ble alle vurdert, og
  dommene står ved funnet; typen er likevel usikker fordi terskelen gjelder typen, ikke funnet.
- **utelatt**: de 40 som er lukket hos kilden (bare tellet), og de tre som begge juristagentene sa ikke er feil (vist med begrunnelsen).

«Sikker» betyr at typen er målt over terskelen, ikke at hvert funn er kontrollert, og heller ikke at feilen er rettet eller at de
ansvarlige er enige. Alle målinger er gjort av KI, ikke av et menneske. Reglene står i `data/fasit/presisjon.json`
(`forvaltningstvilling-feil-*`).

## Kjøre på nytt

    python -I data/fasit/eksterne/forvaltningstvilling/importer.py          # SELECT mot regelide, skriver koblinger.json og korpustekst.json
    python -I data/fasit/eksterne/forvaltningstvilling/presisjon/lag_utvalg.py
    python -I data/fasit/eksterne/forvaltningstvilling/presisjon/mal.py
    python -I nettside/tools/eksporter-feil-i-regelverket.py

`korpustekst.json` sjekkes ikke inn (paragraftekstene står i pakkene). En ny versjon av lista er en ny import med ny sha256 og ny måling.

# Juristrunde 1 og 2: måling av KI-sveipet for aktører uten hjemmel

Gjennomført 2026-12-16 av agenten jurist-utfordrer (en KI, CLAUDE.md §23) på 70 kort (`inndata.json`): 30 mønsterkanter og 40 KI-kanter,
trukket per lag med `utvalg_jurist.py` (md5 av seed `ki-sveip-aktorer-2026-12-16` og kant-id) blant kantene sveipet skrev i `regelide_test`.
Utvalget er ikke stratifisert på kategori, så det speiler populasjonen (K dominerer). Det finnes ingen fasit for disse kildene; hvert forslag
er vurdert mot leddet og resten av bestemmelsen. Forvaltningsdatabasen er brukt til å kontrollere navneendringer, aldri som hjemmel.

Runde 1 ble gjort i to deler (`del1/` a1–a35, `del2/` a36–a70), hver med egen `utfordringer.json` og `sammendrag.md`. Den samlede
`utfordringer.json` her har modellererens svar (`svar`: aksepter eller delvis, og `motargument`) og målingen etter runde 2 (`maling`;
`maling_runde1` er dommen før replikken). Runde 2 står i `replikk.json`.

## Tall (etter runde 2)

| Lag | Riktig | Feil | Usikker | Sum | Presisjon (Wilson 95 %) |
|---|---:|---:|---:|---:|---|
| Mønster (`monster:<id>`) | 24 | 5 | 1 | 30 | **0,80** (0,63–0,90) |
| KI (`ki:deepseek-ai/DeepSeek-V4-Flash:aktorer-uten-hjemmel`) | 25 | 15 | 0 | 40 | **0,62** (0,47–0,76) |
| Sum | 49 | 20 | 1 | 70 | 0,70 |

**Aktørkoblingen** (rett aktør knyttet til rett ledd, uansett type og motpart) er riktig på **alle 70** (Wilson 0,95–1,00). Begge
juristdelene sier det samme: feilene gjelder type, kategori eller motpart, aldri hvem som er ansvarlig.

## Feilene

**Mønster (5):**
- Motparten mangler: a5 (statsborgerloven § 27, førsteinstansen UDI), a23 (revisorloven § 15-1, mottakeren Finanstilsynsklagenemnda) og a27
  (Kystverket overfor kommunen; i tillegg pålegg, ikke vedtak).
- Gjennomført delegering lest som kompetanse til å delegere: a28 (mønsteret `delegerer-kan-delegere` slår til på presens «delegerer»).
- Pålegg typet som vedtak: a29 (`vedtak-forvaltningsverb` fanger «gi pålegg»).

**KI (15):**
- Høy alvorsgrad: a39 (rettshjelploven § 8, en instruksjonslinje fra Justis- og beredskapsdepartementet til Innkrevingsmyndigheten som ikke
  står i teksten) og a53 (barnelova § 6, «kan … reise saka» lest som vedtakskompetanse; samme som p52 og p67 i §10.7).
- Gjennomført delegering lest som K delegering eller K vedtak: a42, a46, a63.
- Normgivning lest som vedtak eller godkjenning: a56, a58, a65.
- Andre typefeil: a31 (saksforberedelse), a34 (innkreving), a40 (offentlig rapportering), a47 (dispensasjon), a48 («ankes» er klage, #355),
  a64 (opphør av etatsstyring), a69 (skranke som egen negativ rad).

## Uenigheten etter runde 2 (til prosjekteier)

Modellereren aksepterte 17 av feilene og svarte «delvis» på fem. Juristen godtok a11 (klagen går internt i Fiskeridirektoratet, nå riktig),
presiserte a13 og fastholdt a5, a23 og a27.

1. **Er en kant uten motpart feil eller ufullstendig? (a5, a23, a27)**
   - Modellereren: aktøren, kategorien og hjemmelen er riktige, bare motparten mangler. Mønsteret leser setning for setning. Sveipet skal
     vise hva aktøren er ansvarlig for, og det gjør kanten.
   - Juristen: et tomt motpartfelt betyr «ikke angitt i teksten». Når teksten angir motparten, er det tomme feltet en feil påstand. I a5 sier
     kanten uten avgrensning dessuten at nemnda er klageinstans for alle vedtak etter loven, og resten av leddet sier det motsatte.
   - Virkning: regnes de tre som riktige, blir mønsterlaget 27 av 30 (0,90, Wilson 0,74–0,97).
2. **Adgang til å inngå avtale (a13, NTNU).** Modellen har ingen avklart type for en «kan inngå avtale» med både offentlige og private
   motparter. Juristen anbefaler K beslutning (K er «kan», P er «skal», og #356 bruker beslutning for avtaleinngåelse). Modellereren lastet
   P avtale, den nærmeste bygde typen. Står som usikker til det er avgjort.

De to høye feilene (a39, a53) er akseptert og er ikke uenighet. Forslag: avvis de to kantene i delt base etter skrivingen (docs/37 §12.7).

## Prosjekteierens avgjørelse 2026-12-17

1. **Juristen har rett på a5, a23 og a27.** En kant uten motpart der teksten angir motparten, teller som feil. Mønsterlaget står på
   24 av 30 (0,80). Lasteren er ikke endret for dette: å hente motparten fra en intern henvisning (a5), en genitiv etter leddnummeret
   (a23) eller en genitiv i objektet (a27) er ikke en enkel retting, og en motpart som ikke finnes i katalogen ville gjort at hele
   kanten ikke ble lastet.
2. **Juristen har rett på a13.** «kan inngå avtale» er K beslutning, ikke P avtale. Mønsteret `plikt-inngaa-avtale` tar nå bare
   «skal/bør/plikter å», og det nye mønsteret `beslutning-kan-inngaa-avtale` gir K beslutningskompetanse for «kan». Målingen over er
   ikke regnet om: a13 står som usikker, slik den ble vurdert.

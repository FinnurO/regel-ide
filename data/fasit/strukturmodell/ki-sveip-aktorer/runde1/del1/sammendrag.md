# Juristrunde 1, del 1: KI-sveipet for aktører uten hjemmel (kort a1–a35)

Gjennomført 2026-12-16 av agenten jurist-utfordrer på kortene a1–a35 i `../inndata.json`. Det er alle 30 mønsterkortene og de fem første
KI-kortene. Det finnes ingen fasit for disse kildene. Hvert forslag er vurdert mot leddet og resten av paragrafen i testkopien
`regelide_test` (gjeldende noder, bare SELECT). Revisorloven § 15-1 er kontrollert på Lovdata. Organisasjonsendringer er slått opp i
Forvaltningsdatabasen via API-et på 5387, som dokumentasjon og aldri som hjemmel. Kilde: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.).
Forvaltningsdatabasen. Hentet 16. desember 2026, fra https://forvaltningsdatabasen.sikt.no/.

## Tall

**Måling (35 kort):** 26 riktig, 8 feil, 1 usikker.

| Lag | Riktig | Feil | Usikker | Sum | Presisjon (riktig / avgjorte) |
|---|---:|---:|---:|---:|---:|
| Mønster (`monster:<id>`) | 23 | 6 | 1 | 30 | 79 % |
| KI (`ki:deepseek-ai/DeepSeek-V4-Flash:aktorer-uten-hjemmel`) | 3 | 2 | 0 | 5 | 60 % |

| Lag × kategori | Riktig | Feil | Usikker | Sum |
|---|---:|---:|---:|---:|
| Mønster K | 20 | 5 | 0 | 25 |
| Mønster P | 1 | 1 | 1 | 3 |
| Mønster F | 1 | 0 | 0 | 1 |
| Mønster R | 1 | 0 | 0 | 1 |
| KI K | 3 | 2 | 0 | 5 |

**Dom og alvor:** 17 holder, 17 innvending (9 lav, 8 middels, 0 høy), 1 kontroller, 0 prinsipiell. Innvending med lav alvorsgrad er
målt som riktig, middels som feil og kontroller som usikker.

Merk: KI-laget har bare fem kort i denne delen, så tallet sier nesten ingenting. Resten av KI-utvalget (a36–a70) er i en annen del.

## De viktigste innvendingene

1. **Klagekant uten motpart (a5 statsborgerloven § 27 tredje ledd, a11 FOR-2003-01-22-58 punkt 7, middels).** Førsteinstansen er
   navngitt i samme paragraf eller punkt: UDI i a5, Fiskeridirektoratets regionkontor i a11. I a11 mangler også objekt og avgrensning.
   Setningen «Fiskeridirektoratet er klageinstans» står i tre punkter, og uten avgrensning blir de tre kantene like bortsett fra hjemmelen.
   Det er samme feil som p46 i forrige runde.
2. **Gjennomført delegering lest som kompetanse til å delegere (a28 FOR-2022-03-29-484 § 3, middels).** «Finansdepartementet
   delegerer til Finanstilsynet …» er R har_delegert_til (FORMAT R0/R7). Mønsteret `delegerer-kan-delegere` gir K delegering også for
   presens «delegerer». Mønsteret `delegerer-delegeres-til` gjør det riktig (a20).
3. **Innkreving lest som vedtak (a34 småbåtloven § 41a femte ledd, KI, middels).** «Tvangsmulkt kreves inn av Innkrevingsmyndigheten»
   er en oppgave (F forvaltning). Hvem som treffer vedtak om tvangsmulkt, avgjør Kongen i forskrift (sjette ledd). Kanten gir derfor
   Innkrevingsmyndigheten en vedtakskompetanse den ikke har etter leddet.
4. **Pålegg som vedtak, og kommunen mangler som motpart (a29 FOR-2016-06-20-752 § 1 fjerde ledd, a27 FOR-2022-01-04-10 § 3 tredje
   ledd, middels).** «Kan gi pålegg» og «kan i enkeltvedtak gi utfyllende krav til kommunens beredskap» er K palegg (styring), ikke den
   generelle vedtakstypen. I a27 mangler også motparten kommunen (klasse, #418), og da forsvinner nettopp den statlige styringen av
   kommunene.
5. **Betalingsmottaker i genitiv mangler (a23 revisorloven § 15-1 tredje ledd, middels).** «Klagenemndens utgifter … dekkes av
   Finanstilsynet» skal ha nemnda som til. Forskriften om klagenemnd for revisor-, regnskapsfører- og inkassosaker er opphevet ved
   finanstilsynsforskriften § 7-4, og klagebehandlingen ligger nå i Finanstilsynsklagenemnda. Dette er en slutning: identiteten må
   kontrolleres mot finanstilsynsloven.

Andre: a31 (KI) leser en saksforberedende avgjørelse, Luftfartstilsynets spesifikasjon av søknadsdokumentasjon, som enkeltvedtak.
Strukturkompetansen er godkjenningen i § 23 første ledd (middels).

## Tverrgående mønstre

- **Mønsterlaget finner riktig aktør og hovedfamilie, men mister motpart og omfang.** Alle 30 mønsterkort har riktig fra-aktør. Fem av de
  seks feilene skyldes at motparten (a5, a11, a23, a27), omfanget (a11) eller typen (a28, a29) ikke leses ut fra resten av leddet eller
  paragrafen. Ingen feil har feil subjekt.
- **`vedtak-forvaltningsverb` er bred.** Mønsteret treffer dispensasjon (a8, a10, a14, a15 holder), men også «gi pålegg» (a29). En
  sperre eller egen regel «gi pålegg / pålegge» → palegg ville rettet det.
- **Objektet får med tekstrester:** leddmarkøren «(3)» og «(4)» (a3, a23), en avkortet relativsetning «Kurssteder som» (a1) og et ekko
  av sitatet (a19). Vilkår havner i objektet i stedet for avgrensningen eller faller bort (a14, a16). Alt dette er lav alvorsgrad, men det
  er systematisk.
- **Forutsatt hjemmel i stedet for primær hjemmel:** a1 bruker relativsetningen i § 17h, mens kompetansen står selvstendig i § 17d første
  ledd. Når begge skrives, blir det to kanter for samme kompetanse.
- **Normform forskrift settes på «nærmere regler / bestemmelser»** (a7, a12, a19). For direktorater er det en forsvarlig slutning. For
  Finnmarkseiendommen, et eget rettssubjekt der forvaltningsloven bare gjelder delvis (§§ 6 og 18), har den ingen støtte (a12).
- **delegeringsadgang settes ikke i mønsterlaget**, selv der sitatet sier «kan delegere» (a21). D3-regelen fra #367 bør kjøres også på
  sveipets kanter.
- **Organisasjonsendringer holdt:** Sokkeldirektoratet (FDB 2813, tidligere Oljedirektoratet), Direktoratet for medisinske produkter
  (7668, tidligere Statens legemiddelverk) og Digitaliserings- og forvaltningsdepartementet (57905, fra 2024-01-01). «Innkrevingsmyndigheten»
  (a34) finnes ikke som navn i Forvaltningsdatabasen, bare Statens innkrevingssentral (13513). Hvilken enhet som har rollen, er ikke kontrollert.

## Kontroller (usikker)

- **a13 (NTNU-forskriften § 24-1):** «NTNU kan inngå avtale med … institusjoner» er en adgang, ikke en plikt. Må det være P avtale med
  modalitet kan, eller K beslutning, som #356 bruker for avtaleinngåelse mellom offentlige rettssubjekter? Motpartene her er blandede
  (norske og utenlandske, offentlige og private). Modellen har ingen avklart type for dette.

## Prinsipielle innvendinger

Ingen. Alle feilene kan rettes med regler som er avgjort (#341, #352, #353, #356, #367, #368, #418). Den eneste typen som ikke er bygget
(`annet:saksforberedelse` i a31), er merket `ikke_bygget`.

## Kontroll før levering

35 objekter (a1–a35), ett per id og i samme rekkefølge som inndataene. Gyldig JSON. `alvor` står bare ved innvending. `retting` bruker bare
feltnavn fra `foreslatt` (kontrollert maskinelt) og er null der ingenting rettes. `motargument` er null på alle. Tallene over er regnet fra
`utfordringer.json`.

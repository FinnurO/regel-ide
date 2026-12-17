# Juristrunde 1: måling av KI-sveipet for kommuner og fylkeskommuner nevnt med egennavn

Gjennomført 2026-12-17 av agenten jurist-utfordrer (en KI, CLAUDE.md §23) på alle 27 nye kanter fra skrivingen i `regelide_test`
(`inndata.json`, docs/37 §13): 4 mønsterkanter og 23 KI-kanter. Det er hele populasjonen, ikke et utvalg. Hvert forslag er vurdert mot
leddet og resten av bestemmelsen, lest i `rettskilde_noder` i kopien. Lovdata ga 404 for forskrift 2016-05-20-508. Hjemmelsopplysningen
for den er derfor hentet fra rettskildemetadataene i kopien og er ikke kontrollert på Lovdata. Forvaltningsdatabasen har ikke
fylkeskommunene (søk på Troms, Finnmark og Vestland fylkeskommune ga tomt svar), så navneendringene (Troms og Finnmark delt 2024, Vestland
2020) er kontrollert mot teksten selv, og den bruker de nye navnene. Prosjekteierens avgjørelse 2026-12-17 er lagt til grunn: en kant uten
motpart der teksten angir motparten, teller som feil.

## Tall

| Lag | Riktig | Feil | Usikker | Sum | Presisjon (Wilson 95 %) |
|---|---:|---:|---:|---:|---|
| Mønster (`monster:<id>`) | 2 | 2 | 0 | 4 | **0,50** (0,15–0,85) |
| KI (`ki:deepseek-ai/DeepSeek-V4-Flash:kommuner-med-navn`) | 20 | 3 | 0 | 23 | **0,87** (0,68–0,95) |
| Sum | 22 | 5 | 0 | 27 | 0,81 (0,63–0,92) |

Per kategori: mønster F 1/1 og K 1/3, KI K 17/20, P 2/2 og F 1/1.

**Aktørkoblingen** (er kommunen eller fylkeskommunen faktisk avsender eller motpart for det leddet sier) er riktig på **alle 27**:

| Lag | Riktig | Feil | Presisjon (Wilson 95 %) |
|---|---:|---:|---|
| Mønster | 4 | 0 | 1,00 (0,51–1,00) |
| KI | 23 | 0 | 1,00 (0,86–1,00) |
| Begge | 27 | 0 | **1,00** (0,88–1,00) |

Ingen av de 27 kantene bygger på en ren stedsangivelse. I a13 står «kommunal veg i Oslo» i samme setning som aktøren, men subjektet er
Oslo kommune («overtar Oslo kommune»). I a11 er kommunen reell motpart, men den står på feil side av kanten (se under).

**Forbehold om KI-tallet:** 16 av de 23 KI-kortene kommer fra fire ledd i to nesten like akvakulturforskrifter (2020 og 2022) og er
avgjort med samme argument. Wilson-intervallet forutsetter uavhengige kort, så den reelle usikkerheten er større enn 0,68–0,95. Uten
akvakulturkortene er KI-laget 4 av 7.

## Dommer og alvor

| Dom | Antall |
|---|---:|
| holder | 6 (a2, a6, a9, a20, a23, a26) |
| innvending, lav | 16 |
| innvending, middels | 3 (a3, a4, a27) |
| innvending, høy | 2 (a11, a13) |
| kontroller | 0 |
| prinsipiell | 0 |

## Feilene

**Mønster (2):**
- **a3 (Arktis 2030 § 14 første ledd, middels):** «kan delegere … til Nordland og Finnmark fylkeskommuner» er riktig K delegering, men
  mønsteret har kuttet motparten til «Nordland» og løst den til et område. Finnmark fylkeskommune mangler som egen rad (L13).
- **a4 (tunnelsikkerhetsforskriften § 6 første ledd, middels):** «Oslo kommune oppnevner sikkerhetskontrollør …» er lastet uten
  motpart, selv om teksten angir rollen som oppnevnes. Feil etter avgjørelsen 2026-12-17.

**KI (3):**
- **a11 (Kristiansand, samtykke, høy):** «Kristiansand kommune gis samtykke» er lest som at kommunen har samtykkekompetanse. Kommunen
  mottar samtykket, som er gitt ved kgl.res. etter barnevernloven 1992 § 2-4. Retningen er snudd.
- **a13 (omklassifiseringsloven 2009 § 2 første ledd, høy):** «overtar Oslo kommune statens rettigheter og forpliktelser» er en
  rettsovergang ved lov, ikke K beslutning. Nærmeste bygde type er R etterfolger (Oslo kommune → staten), avgrenset til de omklassifiserte
  vegene.
- **a27 (tunnelsikkerhetsforskriften § 5 første ledd, middels):** «peker ut tunnelforvalter» er riktig K oppnevning med undertype
  utpeking, men rollen står i objektet i stedet for i motparten. Dette er samme feil som a4 her og a27 i §12.4.

## De lave innvendingene (målt som riktig)

- **Akvakulturforskriftene (13 kort, i tillegg tre som holder):** «skal skjemaet sendes til X fylkeskommune» og «sendes søknaden til X fylkeskommune» er saksgang
  i seg selv. Men forskriftene gjør nettopp den fylkeskommunen til vedtaksorgan: 2020 § 9 og § 15 første ledd, § 13 sjuende ledd
  («fylkeskommunen nevnt i femte ledd som fatter vedtak»), og 2022 § 12 og § 18 første ledd. Vedtakene kan påklages til
  Fiskeridirektoratet (§ 25). Derfor er K vedtak riktig, slik a62 ble vurdert i §12.4. Innvendingene gjelder to forhold:
  - Åtte kort i 2020-forskriften har type **beslutning** der teksten sier «gjøre vedtak» eller «fatte vedtak», og de skal være vedtak.
    KI-laget brukte vedtak på de samme leddene i 2022-forskriften, så valget er inkonsekvent.
  - De ti kortene fra femte ledd (§ 13 i 2020-forskriften, § 16 i 2022-forskriften) har objektet «skjema for lokaliteter» i stedet for
    søknaden vedtaket gjelder.
- **a1:** «skal påse at relevant organ» har objektet «relevant organ». Selve oppgaven står i punkt 1–4 under leddet, som mønsteret ikke
  leste.
- **a10 og a21 (Mabit § 12):** setningen er passiv («skal forvaltes i nært samarbeid med»). At Troms fylkeskommune er pliktsubjektet, er
  en slutning fra annet punktum og femte ledd. Slutningen er riktig, men den bør merkes som fortolkning. I a21 er tidsavgrensningen
  «Fra 1. januar 2024» kopiert fra Finnmark-delen og gjelder ikke Nordland.

## Tverrgående mønstre

1. **Motparten i objektet eller ingen motpart ved oppnevning** (a4, a27). Rollene «sikkerhetskontrollør» og «tunnelforvalter» finnes ikke
   i katalogen (søkt i `begreper` i kopien). Lasteren kunne derfor ikke ha lastet kanten med motpart. Samme hull som i §12.5 punkt 1.
2. **Saksgang lest som kompetanse.** I akvakulturkortene redder bestemmelsen lesningen, men KI-laget treffer på riktig resultat fordi
   forskriften har en intern henvisning tilbake til leddet. Hjemmel-eId peker på saksgangsleddet, ikke kompetanseleddet. Feltet finnes
   ikke i `foreslatt`, så det står bare i `innvending`.
3. **Passiv form** («gis samtykke», «skal forvaltes») gir enten en snudd retning (a11, høy) eller en utledet fra-aktør uten merking
   (a10, a21, lav). FORMAT sier fra = null i passive setninger.
4. **Mønsteret kutter sammensatte motparter** («Nordland og Finnmark fylkeskommuner» → «Nordland»): a3.
5. **Ingen stedsangivelser kom gjennom.** Aktørkoblingen er 27 av 27. Navneformsøket med egennavn ser ut til å treffe aktøromtaler,
   ikke stedsnavn, i det som ble skrevet. Om stedsangivelsene ble filtrert ut før lasting, viser ikke dette utvalget (ikke kontrollert).

## Prinsipielle innvendinger

Ingen. Både a13 (rettsovergang ved lov) og a11 (mottaker av et samtykke) har en bygd type eller en retting innenfor modellen. Spørsmålet
om R etterfolger passer for en rettsovergang som gjelder bestemte rettigheter, og ikke en hel organisasjon, bør likevel avklares. Det
gjelder også om den privatrettslige delen av omklassifiseringsloven § 2 skal annoteres i det hele tatt.

## Modellererens svar (2026-12-17)

Modellereren aksepterer alle 21 innvendingene (`svar` og `motargument` i `utfordringer.json`). Det er ingen uenighet, så runde 2 er ikke
kjørt, og ingenting går til prosjekteieren som uenighet.

- a4 og a27 følger prosjekteierens avgjørelse 2026-12-17 (docs/37 §12.5 punkt 1): en kant uten motpart der teksten angir motparten, er feil.
- De to høye (a11, a13) foreslås avvist i delt base etter skrivingen (docs/37 §13.6).
- Ett modellspørsmål står åpent fra a13: om R etterfølger passer for en lovbestemt overtakelse av bestemte rettigheter og plikter.

# Juristrunde 2: sykt barn (111 kort etter rettingene)

Vurdert av jurist-utfordrer 2026-12-11. Runde 2 er en ny, selvstendig vurdering av alle kortene i `runde2-forslag.json` og en replikk på de to kortene modellereren svarte «delvis» eller «avvis» på. Detaljene står i `runde2-utfordringer.json` og `runde2-replikk.json`.

## Antall

| Dom | Totalt | hjemmel (12) | ansvarlig (18) | klageinstans (18) | vilkar (63) |
|---|---:|---:|---:|---:|---:|
| holder | 103 | 11 | 17 | 18 | 57 |
| innvending, høy | 0 | 0 | 0 | 0 | 0 |
| innvending, middels | 0 | 0 | 0 | 0 | 0 |
| innvending, lav | 8 | 1 | 1 | 0 | 6 |
| kontroller | 0 | 0 | 0 | 0 | 0 |
| prinsipiell | 0 | 0 | 0 | 0 | 0 |

Sammenlignet med runde 1 (99 kort: 69 holder, 7 middels, 22 lav, 1 kontroller) er alle de middels innvendingene borte. Alle 29 innvendingene fra runde 1 er rettet i kortene slik de ble godtatt. Jeg har kontrollert hver retting mot kortet. De 13 nye kortene er vurdert for seg.

## Rettingene står i kortene

- **Selvkanten i Nav er borte** i alle seks `klageinstans-2`-kortene (`til = null`, objektet i det første kortet).
- **Pasientreiser** har nå F sorge_for (spesialisthelsetjenesteloven § 2-1 a første ledd nr. 6), K vedtak (helseforetaket), P betaling (RHF) og klage med helseforetaket som motpart. Klassene står som kjente hull til aktørkøen har opprettet dem.
- **Andre rettinger:**
  - kravvilkårene og legeerklæringene er egne kort,
  - institusjonsvilkåret for hjelpestønad og fellesvilkårene for omsorgsdager er lagt inn,
  - punktnodene er brukt,
  - beskrivelsene er rettet,
  - vurderingstypene er rettet til hybrid,
  - samordningskortet for omsorgsstønad er merket som utmåling.

## Det som fortsatt er galt (8 innvendinger, alle lav)

1. **Kravkortene bør være hybrid (5 kort: pleiepenger, opplæringspenger, omsorgsdager, hjelpestønad, grunnstønad).** Unntaket i ftrl. § 22-13 sjuende ledd («åpenbart ikke har vært i stand til», «misvisende opplysninger») er skjønn. Det er samme mønster som hjelpemidler/v4, som ble rettet til hybrid. Dette er selvkritikk: ny_rad-en jeg foreslo i runde 1, hadde «regelbasert». Hjelpemidler/krav holder, fordi den bare har første ledd.
2. **pasientreiser/v5 bør være hybrid.** Unntaket i pasientreiseforskriften § 25 andre ledd («sannsynliggjort at … ikke har vært i stand til») er skjønn. Det burde vært påpekt i runde 1.
3. **pasientreiser/hjemler.** Rettingen la inn «§1a/ledd-2», som er et innledningsledd uten innhold. Pek på bokstav a og b (punkt-1 og punkt-2).
4. **pasientreiser/ansvarlig-2.** K vedtak-kanten bør hjemles i pasientreiseforskriften § 9 første ledd bokstav b («vedtak om reisestønad fra et helseforetak»), ikke i § 26 første ledd. § 26 handler om dokumentasjon og nevner bare vedtak om tapt arbeidsfortjeneste. Det var jeg som foreslo § 26 i runde 1.

Ingen av disse endrer hvem som er ansvarlig eller klageinstans, eller hva rettigheten går ut på.

## Merknader uten dom

- **Kildefeil i korpuset (ikke i kortet).** Teksten til pbrl. § 2-1 a ligger under eId «§2-1», og det finnes ingen node «§2-1a», mens § 2-1 b til e har egne eId-er. bpa/hjemler bruker «§2-1/ledd-2». Det gir riktig tekst nå, men vil bryte hvis korpuset rettes. Bør meldes til kildefeilkøen (docs/33 §5.20.1).
- **Asymmetri.** Hjelpestønad har bortfallet ved institusjonsopphold som eget vilkår (v7), grunnstønad har § 6-8 bare i hjemlene. Det er forsvarlig, fordi § 6-8 fjerde ledd gjør bortfallet for grunnstønad mindre absolutt, men det bør være et bevisst valg.
- **`til = null`.** For Nav er det en pragmatisk løsning, fordi klageorganet er en enhet inne i etaten, ikke en egen aktør. For pasientreiser ble `til = null` rettet til klassen helseforetak, fordi motparten der er en egen klasse som skal finnes.

## Replikker

| Kort | Modellerens svar | Replikk |
|---|---|---|
| pasientreiser/ansvarlig-1 | delvis (beholder P betaling som tredje premiss) | **godtar.** Jeg innvendte at vedtaksorganet og sørge-for-ansvaret manglet, ikke at betalingsplikten var feil. Nå står alle tre. Gjenværende merknad om hjemmelsstedet for K vedtak står på ansvarlig-2. |
| barnekoordinator/ansvarlig-1 | avvis (ingen K oppnevning) | **godtar.** Kortet var «kontroller». Oppnevning gjelder posisjoner i forvaltningen. Hvilken ansatt som blir barnekoordinator, er intern arbeidsfordeling. Det familien har krav på, er funksjonen, og det er F sorge_for. Klage går uansett etter pbrl. § 7-2 («enkeltvedtaket eller avgjørelsen»). |

Det er ingen gjenværende uenighet mellom jurist og modellerer som må til prosjekteieren. Begge replikkene er «godtar», så feltet `til_prosjekteieren` er ikke brukt.

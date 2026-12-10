# Juristrunde 472: måling 5 for #503 og #504

Målingen er gjort i kopien `regelide_test` (klone av den delte basen 2026-12-08, CLAUDE.md §25). Først ble #503 kjørt alene, med bryteren
for «opphevet for nye tilfeller» på (prosjekteierens avgjørelse 2026-12-08, alternativ (a)). Deretter ble #503 og #504 kjørt sammen.
Juristen (ki-jurist) har bare lest fra kopien. Det er gjort to runder.

## Filene

| Fil | Innhold |
|---|---|
| `inndata.py`, `inndata.json` | De 47 vurderingskortene (frø 20261208). Utvalget står i docstringen |
| `a/utfordringer.json`, `a/sammendrag.md` | Juristens runde 1: 38 riktig, 7 feil, 2 usikre |
| `a/svar.json`, `a/etter-runde-1.json` | Modellererens svar og funnene etter rettingene |
| `a/replikk.json` | Juristens runde 2: 42 riktig, 4 feil, 1 usikker |
| `resultat.json` | Endelig klasse per kort og tallene under |

## Resultat etter to runder

| Gruppe | Riktig / n | Presisjon (Wilson 95 %) |
|---|---|---|
| **Totalt** | 43/46 | **0,935 (0,82–0,98)** |
| N, #503 (opphevet for nye tilfeller) | 6/6 | 1 (0,61–1) |
| I, #504 a (rollen «ikke nevnt» og utfallet) | 26/29 | **0,897 (0,74–0,96)** |
| I, endrede #472-funn | 15/17 | 0,88 (0,66–0,97) |
| I, andre rader | 11/12 | 0,92 (0,65–0,99) |
| Q, #504 b (kildefeilkøen) | 6/6 | 1 (0,61–1) |
| K, kontroll for a (regelen slo ikke til) | 5/5 | 1 (0,57–1) |

- **Feil (3):** I07 og I28: tittelen på en opphevet lov som ikke er i korpus, ses ikke av vilkår 4. I09: loven er gjenstand for vedtakets
  innhold, ikke uten betydning.
- **Usikker (1):** K04.
- **Ingen uenighet står igjen.**

## Rettet underveis

1. **Mønster A** (I05, I06, I14 og I17 var feil, og I03 var usikker). Samlet status ble ukjent fordi kompetanseleddet er en forskrift som ikke
   finnes blant de gjeldende, og da ble funnet forklart bort. Grunnlaget var likevel falt.
   - Rettingen er en vakt: funnet forklares ikke bort i dette tilfellet (`beholdt_kompetanseledd_ikke_funnet`).
2. **I11, etter runde 2:** vakten gjelder ikke rene endringsvedtak, fordi #446 går foran. Det var juristens forslag.
   - Kortet er satt til riktig etter at utfallet er kjørt i kopien.
3. **#503:** funnteksten sier nå at den opphevende bestemmelsen også kan gi opphevingen virkning for noen eldre tilfeller, og at det ikke er
   lest. Bakgrunnen er lov 2013 nr. 110 kap. I andre og tredje ledd.

## Åpne forslag (ikke bygget)

- **B:** hente tittelen på en opphevet lov fra opphevingssitatet (I07 og I28; anslått 2 av 723 rader).
- **C:** gi rollen gjenstand til lover i vedtakets eget innhold (I09 og I28).
- **Funntekst:** teksten i de fem funnene vakten beholder, er fra 2026-12-08 og begrunner med lover som nå har rollen «ikke nevnt». Den bør si at
  kompetanseleddet ikke finnes blant de gjeldende forskriftene. Det endrer ingen klasse.

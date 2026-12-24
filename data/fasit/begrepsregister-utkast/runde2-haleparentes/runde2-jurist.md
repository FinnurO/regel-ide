# Begrepsregister-utkast: juristvurdering, runde 2, retting av haleparentesen (2026-12-25)

Utvalg: 60 M1-begreper der en avsluttende parentes før kolon er tatt ut av termen (frø 2413, populasjon 127). Hver rad er vurdert
bare mot teksten i `utvalg.json`: punktteksten, det overordnede leddet, paragrafen og metadataene. Jeg har ikke brukt Lovdata eller API-er.
Hovedspørsmålet er kriterium 2: er den rettede termen fortsatt den betegnelsen loven definerer? At kortformen ikke er lagret som
alternativ term, er ikke regnet som feil. `usikker` telles som feil.

## Tall

| Rader | Riktig | Feil | Usikker |
|---|---|---|---|
| 60 | 59 | 1 | 0 |

| Kriterium | Holder | Feil | Usikker |
|---|---|---|---|
| definert_begrep | 60 | 0 | 0 |
| term_avgrensning | 59 | 1 | 0 |
| hjemmel | 60 | 0 | 0 |
| eier | 60 | 0 | 0 |

Hva som ble fjernet, i de 60 radene:

- forkortelse etter en norsk term: 22 rader
- engelsk term, med eller uten forkortelse: 11 rader
- full engelsk form der termen selv er forkortelsen: 15 rader
- symbol eller måleenhet: 5 rader
- alternativ norsk term, full form eller forklaring: 6 rader
- presisering av betydningen: 1 rad (P-13)

## Feil

- **P-13 «nivå»** (tidligere «nivå (eksponering)», arbeidsmiljøforskriften for skip § 16-2): parentesen er verken forkortelse,
  symbol eller alternativ term. Den sier hvilken betydning av «nivå» som defineres. Uten parentesen står det alminnelige ordet «nivå» igjen. Det er tvetydig og
  vil treffe alle forekomster av «nivå» i kapittelet. Parentesen må beholdes i termen.

  Retting: unnta presiserende parenteser fra regelen. Det gjelder parenteser med et alminnelig norsk ord som ikke er forkortelse, symbol, enhet eller
  engelsk term, og som står etter en term på ett ord.

## Grensetilfeller som holder

- **Termen er forkortelsen** (SAIDIK, CAIFIL, IMO, BVLOS, VLOS, EVLOS, WLL, DNIC, PNIC, HLO m.fl., 15 rader): loven setter
  forkortelsen først og bruker den som betegnelse. Parentesen er den engelske fulle formen. Det er riktig å beholde forkortelsen. I
  leveringskvalitetsforskriften er den fulle formen lik for SAIDIK og SAIDIL (P-02/P-22) og for SAIFIK og SAIFIL (P-15/P-39), så bare forkortelsen
  skiller begrepene.
- **P-30 «normal beregningsmåte D»** (tidligere «… (anvendelse av parallelltakst)»): parentesen er en forklaring. Termen er entydig
  alene fordi bokstaven skiller den fra de andre beregningsmåtene.
- **P-42 «sameiet»** (tidligere «… (eierseksjonssameiet)»): parentesen er den fulle formen. Loven setter «sameiet» først, og i
  eierseksjonsloven er ordet ikke tvetydig [slutning].
- **P-57 «spesifikk brannenergi»** (tidligere «… (MJ/m2)»): parentesen er en måleenhet og hører ikke til termen.
- **P-17** er samme begrep som runde 1-feilen M1-35. Den feilen er nå rettet.

## Usikre

Ingen.

## Sidefunn (gjør ikke begrepet feil)

1. **Taggingen treffer bare definisjonen når loven bruker kortformen i teksten.** 59 av 60 rader har 1 til 3 tagger (unntaket er P-40 med 21), og som regel er det
   bare definisjonen selv. Det gjelder særlig sikkerhetsforskriften, der definisjonene bruker SSO, SSP, CSO og PFSO (P-17, P-32 og P-41). Det samme gjelder
   trolig SOLAS, G og «nullinnslag» (P-07, P-03 og P-19) [slutning]. Dette er ingen feil i termen, men det viser hvorfor et felt for alternativ term trengs.
2. **Feltet «fjernet» blander forkortelser, engelske termer, symboler (Q1, Q2, Q3, L) og måleenheter (MJ/m2).** I P-31 står
   også ordet «eller» («eller gylne visa»). Feltet må renses før det brukes som alternative termer.
3. **Virkeområdet blir for vidt** (som sidefunn 3 i runde 1). Definisjonen gjelder bare en del av kilden i disse radene:
   - «i dette avsnittet»: P-01, P-12 og P-53
   - «i dette kapittelet»: P-06, P-13, P-47 og P-57
   - «i § 2-24 til § 2-26 og vedlegg VII»: P-25
   - «i denne forskrift § 7-3»: P-34
4. **Samme begrep står i søsterkilder** og er kandidater for kobling:
   - SOLAS: P-07, P-16 og P-60
   - TPF: P-05 og P-29
   - folketrygdens grunnbeløp: P-03 og P-18
5. **Stavefeil i kilden følger med i termen:**
   - P-41 «terrorberedsskapsoffiser»
   - i definisjonen eller i parentesen som er fjernet: P-33 «luftfatshindre», P-10 «Spesific», P-23 «arerodrome» og P-05 «forvalter av»
6. **Store og små bokstaver:**
   - Egennavn får liten forbokstav (P-20, P-33, P-38 og P-59).
   - P-44 er normalisert inkonsekvent («periodisk Faglig Oppdatering»).
7. **Lagret definisjon:**
   - P-13 ender med en tom henvisning «().».
   - P-03 beskriver bruken av grunnbeløpet, ikke hva det er.
   - P-10, P-32 og P-41 tar med tilleggssetninger.
   - Flere ender med komma eller semikolon fra listen.
8. **Norsk term bare i definisjonsteksten:** i P-56 står «helikopterdekkleder» i parentes til slutt i definisjonen av HLO.

## Vurdering

Rettingen virker etter hensikten. I 59 av 60 rader er parentesen en forkortelse, en engelsk term, et symbol, en enhet eller en
alternativ term, og termen som står igjen, er betegnelsen loven definerer. Regelen er også riktig når termen selv er forkortelsen. Den eneste
feilen er en presiserende parentes etter et alminnelig ord (P-13). Den bør unntas. Hjemmel og eier holder i alle radene.

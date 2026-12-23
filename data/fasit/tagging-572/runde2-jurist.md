# Tagging #572, runde 2: juristens vurdering

Utvalg: 75 tagger (25 per lag: klasse, omrade, omrade-kommune), kjørt i testkopien 2026-12-23 etter Johanns avgjørelse samme dag om at geografisk «kommunen» tagges som området «kommunens område». Hver rad er vurdert for seg etter kriteriene i oppdraget og docs/39 §1.

## Tall per lag

| Lag | Riktig | Feil | Usikker | Presisjon (riktig/alle) |
|---|---|---|---|---|
| klasse | 17 | 6 | 2 | 68 % (76 % hvis de usikre er riktige) |
| omrade | 18 | 7 | 0 | 72 % |
| omrade-kommune | 20 | 1 | 4 | 80 % (96 % hvis de usikre er riktige) |
| **Sum** | **55** | **14** | **6** | **73 %** |

## Feilmønstre

### Klasse (6 feil)

1. **Kommuneord i geografisk betydning som sperren ikke fanger** (5 feil): klasse-02, -06, -18, -20 og -23. Sperren `omradebetydning` krever at navnene følger rett etter ordet. Den bommer når
   - listen kommer etter kolon og linjeskift: «geografisk ansvarsområde for følgende kommuner:» (-02), «Dette gjelder følgende kommuner:» (-23),
   - en relativsetning avgrenser området: «i de kommuner som frem til 1. januar 2020 tilhørte Finnmark fylke» (-06),
   - ordet står foran en tabell: «tilskuddssats per kommune per dyr» (-20),
   - ordet er første ledd i en bindestreksammensetning: «kommune- og fylkestilhørighet» (-18). Det bør sperres uansett betydning.

   Forslag til sperre: «følgende kommuner» med kolon, «i de kommuner som», «per kommune», og et kommuneord fulgt av bindestrek.
2. **Homonym fra utenlandsk forvaltning** (1 feil): «de franske oversjøiske departementene Guadeloupe …» (klasse-08). Det er franske territorielle enheter, ikke norske departementer. Forslag: sperre «departement» når et nasjonalitetsadjektiv står foran eller en rekke egennavn følger.

### Område (7 feil)

1. **Staten som rettssubjekt** (3 feil): «har en avtale med Norge» (omrade-02), «Norges eller en EU-medlemsstats lovgivning» (omrade-04) og «skal Norge yte barnetillegget» (omrade-25). Samme mønster som omrade-01 i runde 1. Norge er subjekt eller avtalepart, eller står parallelt med «stat». Forslag: sperre «Norge» som subjekt for et handlingsverb, etter «avtale med» og i genitiv foran «lovgivning/rett/lover».
2. **Spennet står i et lengre egennavn** (3 feil): «Voss politistasjonsdistrikt» (omrade-12), «Lyngen politistasjon» (omrade-20) og «Høgskolen i Oslo og Akershus» (omrade-23). `egennavn_etter` krever stor forbokstav i ordet etter, og det har ikke «politistasjon(sdistrikt)». `institusjon_foran` ser ikke forbi «og». Forslag: liste over etterledd med liten forbokstav som gjør stedsnavnet til et navn (politistasjon, politidistrikt, tingrett, lagmannsrett, kommune osv.), og la `institusjon_foran` gjelde gjennom «og».
3. **Kommunenavn brukt om kommunen som aktør** (1 feil): «saker som reises av kommunene Asker, …, Flesberg» (omrade-05). Kommunen reiser saken, og det burde vært en aktørtagg.

### Område-kommune (1 feil, 4 usikre)

1. **Idiom** (1 feil): «det ikke ligger i kommunens hånd» (omrade-kommune-05) betyr i kommunens makt. Kommunen er aktør. Forslag: sperre «i kommunens hånd/makt».
2. **Organ + «i den kommune(n) der/hvor …»** (3 usikre): «kommunelegen i den kommunen der den smittede bor» (-10), «krigsskadenemnda i den kommune hvor …» (-18) og «barnevernstjenesten i den kommunen der …» (-19). Bostedet velger kommunen geografisk, og mønsteret er dekket av Johanns eksempel «i kommunen der eiendommen ligger». Men her står et kommunalt organ foran, og det er kommunen som aktør som mottar meldingen eller skal uttale seg. Med område-taggen går koblingen til den ansvarlige aktøren tapt. **Spørsmål til Johann:** skal «[organ] i den kommune(n) der …» tagges som aktør (kommunen), eller som område slik avgjørelsen sier i dag?
3. **Utenlandsk kommune** (1 usikker): «Kommunen Guadalix de la Sierra» i provinsen Madrid (-07). Betydningen er geografisk, men det må avgjøres om «kommunens område» også skal dekke utenlandske kommuner.

## Tverrgående risiko

- Sperren `omradebetydning` («kommunene» fulgt av en navnerekke) gjør «kommunene» til område også når kommunene er aktører. I omrade-05 («saker som reises av kommunene Asker, Bærum …») vil kommuneordet etter samme regel bli tagget som «kommunens område», og det blir feil. Forslag: sperren skal ikke slå til etter «av» eller når kommunene er grammatisk subjekt.
- Klasse-07 (usikker): ordet står i en sitert paragrafoverskrift («§ 23-9 Tilskott fra kommunene og fylkeskommunene»). Det må avgjøres om siterte paragrafoverskrifter skal sperres slik som lovtitler.
- Klasse-25 (usikker): «videokonsultasjon i kommuner med en legevaktordning der …». «i» er stedsangivelse, men vilkåret er hvordan kommunen har organisert legevakten.

## Sammenligning med runde 1

Område-kommune-laget virker etter hensikten: 20 av 25 er klart riktige, og fire av de fem andre gjelder grensetilfeller og ikke feil i mønsteret. Klasselaget har fortsatt geografiske kommuneord (5 av 6 feil). De nye feilene er varianter som sperren ikke fanger, ikke de samme mønstrene som i runde 1. Område-laget har de samme to hovedmønstrene som i runde 1: staten som rettssubjekt og stedsnavn i et lengre navn.

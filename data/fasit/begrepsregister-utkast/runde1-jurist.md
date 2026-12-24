# Begrepsregister-utkast: juristvurdering, runde 1 (2026-12-24)

Utvalg: 70 begreper (45 M1, 25 M11), stratifisert på departement, frø 2412. Hver rad er vurdert mot lovteksten i basen
(rettskilde_noder) på fire kriterier. Eier er kontrollert mot Lovdata-metadataene som ligger i `rettskilder`
(ansvarlig_departement, fastsatt_av, etat). ELI-sidene på Lovdata viser ikke departementsfeltet, så de fire WebFetch-kallene
ga ikke noe. Alle radene er derfor kontrollert mot metadataene i basen. `usikker` telles som feil.

## Tall

| Mønster | Rader | Riktig | Feil | Usikker |
|---|---|---|---|---|
| M1 | 45 | 43 | 2 | 0 |
| M11 | 25 | 25 | 0 | 0 |
| Sum | 70 | 68 | 2 | 0 |

| Kriterium | M1 holder / feil / usikker | M11 holder / feil / usikker |
|---|---|---|
| definert_begrep | 45 / 0 / 0 | 25 / 0 / 0 |
| term_avgrensning | 43 / 2 / 0 | 25 / 0 / 0 |
| hjemmel | 45 / 0 / 0 | 25 / 0 / 0 |
| eier | 45 / 0 / 0 | 25 / 0 / 0 |

## Feilmønster

Det eneste feilmønsteret er **en parentes med en alternativ term eller forkortelse som blir med i termen** (M1, «term (ALT): forklaring»):

- **M1-33** «rettsgebyr (R)»: termen skal være «rettsgebyr», og «R» skal være forkortelse eller alternativ term.
- **M1-35** «havneterminalens sikkerhets- og terrorberedskapsplan (Port facility security Plan, PFSP)»: termen skal være den norske
  hovedtermen. Den engelske termen og PFSP skal være alternative termer.

Retting: M1-uttrekket bør skille ut en avsluttende parentes før kolon som alternativ term eller forkortelse, i stedet for å ta den med i termen.

## Usikre

Ingen.

## Sidefunn (gjør ikke begrepet feil)

1. **Lagret definisjon er ufullstendig når definisjonen fortsetter i en punktliste** (kjent fra #572): M11-52, M11-53, M11-58 og M11-60.
   Bare innledningen er lagret, for eksempel «Med de nærmeste menes».
2. **Lagret definisjon tar med hele leddet**: der kommer pliktsetninger, vilkår eller tilleggsbegreper med. Gjelder M11-50, M11-55,
   M11-61, M11-65, M11-67 og M11-68, og M1-33 (en ekstra setning). Leddnummeret «(1)» står først i definisjonen i M11-64, M11-67 og M11-68.
3. **Virkeområdet blir for vidt.** Sveipen setter alltid virkeområdet til hele dokumentet, men noen definisjoner gjelder bare en del av det:
   - M1-11 gjelder bare «i dette kapittel» (bokføringsforskriften delkapittel 5-3),
   - M1-43, M1-44 og M1-45 gjelder bare «i denne forordning», altså den innarbeidede EU-forordningen og ikke resten av sanksjonsforskriften,
   - M11-57 står i kapittel 1 A i straffegjennomføringsloven.

   Fordi taggingen av bruken følger virkeområdet, blir den for vid i disse kildene.
4. **Syntetisk eId:** hjemmelen til M1-43 er «a1-duplikat-2». Den peker på rett node (art. 1 i forordning (EU) nr. 356/2010), men eId-en
   er ikke en stabil Lovdata-referanse og sier ikke hvilken forordning det gjelder.
5. **Duplikate noder:** særavgiftsforskriften § 3-3-5 med undernoder ligger to ganger som gjeldende i basen (M11-53).
6. **Samme begrep i søsterkilder:** «frysing av penger» står i M1-43 og M1-45, og «maritimt sikringsnivå» i M11-67 og M11-68. Etter
   docs/39 §4 skal det være ett begrep per kilde, men disse er kandidater for kobling.
7. **Kilden er fastsatt av et annet organ enn departementet:**
   - M1-03 er fastsatt av Kirkemøtet,
   - M11-63 og M11-64 er fastsatt av universitetsstyrer,
   - M1-35 og M1-42 er fastsatt av direktorater eller tilsyn.

   Eieren følger regelen, fordi Lovdata oppgir departementet, men den faktiske forvalteren er det organet som fastsatte kilden.
8. Mindre ting: avsluttende komma eller semikolon fra listen i den lagrede definisjonen (M1-04, M1-11, M1-12, M1-16, M1-41, M1-44 og M1-45),
   definisjoner ved henvisning til en annen lov (M1-04 og M1-24) og en delvis sirkulær definisjon (M1-32). Alle er likevel reelle definisjoner.

## Vurdering

Begge mønstrene treffer reelle, ekte legaldefinisjoner. Hjemmelen peker på riktig punkt eller ledd, og eieren samsvarer med
Lovdata-departementet i alle 70 radene. Departementsnavn med store bokstaver (f.eks. «ENERGIDEPARTEMENTET») er ikke regnet som feil.
Svakhetene ligger i den lagrede definisjonsteksten og i virkeområdet, ikke i om begrepet finnes.

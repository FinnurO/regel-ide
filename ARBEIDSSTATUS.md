# ARBEIDSSTATUS

Status per 2026-12-23. Fila beskriver bare arbeid som er I GANG (CLAUDE.md §12). Det som er landet, står i PR-ene og i `docs/`. Det som er åpent
uten at noen jobber med det, står i sakene. Er alt landet, slettes fila.

## Landet siden oktober

Alle radene i forrige versjon (oktober–desember, #306–#540) er flettet. Oppfølgingen står i sakene (for eksempel #309, #316, #357, #415).
Hovedlinjene, med PR-ene:

- Strukturmodellen (#318): fasit, kanttabell, nodetyper, kompetanse, plikt, oppgave, utsagnsstatus og aktøridentitet (#319–#392, #409, #416).
- Aktørkøen (#440): #444, #448, #466. Klasser, Norge og staten, «regjeringen» og «statsråd»: #467, #479, #480, #489, #510, #511, #556.
- Hjemmelsstatus og sovende forskrifter (#472, #446): #484–#550.
- «Til vurdering» som startside (#517): #518–#521. Barnehagedemoen: #526–#535.
- KI-sporet og KI-aktørsveipet: #536–#542, #548, #555, #568.
- Forvaltningsdatabasen (docs/37): #543–#547, #554, #557–#560.
- Pilot sykt barn og den åpne tjenestekatalogen (docs/38): #561, #567.
- Aktørlista med lovkoblinger, tilhørighet, eierskap og «departementet»: #570–#573, #575.

**Målt i den delte basen 2026-12-23 (bare SELECT):** KI-sveipet for aktører uten hjemmel er kjørt (5 675 kanter med oppdagelseskilden
`ki:…:aktorer-uten-hjemmel`, docs/37 §12.7). Domstolklassene fra #573 er skrevet (59 kanter `monster:domstolklasser`). Migrasjonen fra #574 er
ikke kjørt (`tekst_tagger.kilde` finnes ikke).

## I gang

| Spor | Gren og PR | Status | Verifisert hvordan |
|---|---|---|---|
| Tagging av alle lag (#572, docs/39 i PR-en) | `572-tagging-alle-lag`, PR #574 | **Åpen.** Prosjekteieren sa ja til fletting og skrivekallene 2026-12-23. Kallrekkefølgen står i PR-en. Avgjort 2026-12-23: «kommunen» om et geografisk område («i kommunen») tagges som område, ikke som klassen «kommune» | Testkopi 2026-12-19: 113 609 tagger, ny kjøring 0 nye. Juristmåling på 157 tilfeldige (tabellen i PR-en) |
| Skjemakobling: cirka 17 400 høstede skjema kobles til riktig aktør med lovhjemmel | `skjemakobling-aktor-hjemmel` og `forarbeid/skjema-kilder` | **Startet 2026-12-23, ingen PR ennå.** Rekkefølgen er statsforvalterne, fylkesmennene, oppgaveregisteret, ressursregisteret og til slutt kommunene. Sikre koblinger publiseres på nettsiden, de usikre i en egen liste med det som er uklart | Ikke målt ennå |
| «departementet»: bindingene føres over på koblingene, så hvert departement ser sine på aktørsiden (i dag bare Helse- og omsorgsdepartementet) | `573-departementet-kanter` | **Byggesak startet 2026-12-23, ingen PR ennå** | Ikke målt ennå |
| Sameloven kap. 3: pliktene modelleres på språkkommunegruppene og forvaltningsområdet, så Kautokeino og de andre kommunene får dem på aktørsiden | `samelov-kap3-kanter` | **Byggesak startet 2026-12-23, ingen PR ennå** | Ikke målt ennå |
| Korpusimport: trykt nummer, underledd og ny konvertering av den delte basen (#508) | PR #522, #524, #528 | **Åpne, ikke flettet.** Konverteringen av den delte basen kjøres etter fletting | Se PR-ene og docs/35 |
| Trygderetten får navneform (#563) og denne fila (#564) | `fix/563-564-trygderetten-arbeidsstatus` | **PR åpen.** Kallene mot den delte basen gjør koordinatoren etter fletting (rekkefølgen står i PR-en) | Se PR-en |

Avhengighets-PR-ene #399, #523 og #569 er åpne (CLAUDE.md §11).

## Mot den delte basen etter fletting

1. #574: kallrekkefølgen i PR-en (eierskap, så taggingen).
2. #563: navneformen for Trygderetten, så ny eksport av `nettside/katalog/tjenester/` (rekkefølgen i PR-en).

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
- Flettet 2026-12-23: tagging av alle lag (#574, docs/39, eksempelet eksportert fra den delte basen i #579), «departementet» på kantene (#580, #582) og sameloven kap. 3 (#581, #584). «kommunen» om et geografisk område tagges som område, ikke som klassen «kommune» (prosjekteierens avgjørelse 2026-12-23).

**Målt i den delte basen 2026-12-23 (bare SELECT):** KI-sveipet for aktører uten hjemmel er kjørt (5 675 kanter med oppdagelseskilden
`ki:…:aktorer-uten-hjemmel`, docs/37 §12.7). Domstolklassene fra #573 er skrevet (59 kanter `monster:domstolklasser`).

## I gang

| Spor | Gren og PR | Status | Verifisert hvordan |
|---|---|---|---|
| Skjemakobling: cirka 17 400 høstede skjema kobles til riktig aktør med lovhjemmel | `skjemakobling-aktor-hjemmel` | **I gang.** Statsforvalterne og fylkeskommunene er flettet (#583, 2026-12-23). Gjenstår: oppgaveregisteret, ressursregisteret og kommunene. Sikre koblinger publiseres på nettsiden, de usikre i en egen liste med det som er uklart | Se #583 (juristrunde) |
| Korpusimport: trykt nummer, underledd og ny konvertering av den delte basen (#508) | PR #522, #524, #528 | **Åpne, ikke flettet.** Konverteringen av den delte basen kjøres etter fletting | Se PR-ene og docs/35 |
| Trygderetten får navneform (#563) og denne fila (#564) | `fix/563-564-trygderetten-arbeidsstatus` | **PR åpen.** Kallene mot den delte basen gjør koordinatoren etter fletting (rekkefølgen står i PR-en) | Se PR-en |

Avhengighets-PR-ene #399, #523 og #569 er åpne (CLAUDE.md §11).

## Mot den delte basen etter fletting

#563: navneformen for Trygderetten (to kall, rekkefølgen i PR #577). Eksporten 1.2.1 er alt med i PR-en, laget fra en kopi.

# Begrepsregisteret, utkastene fra definisjonsbestemmelsene: modellererens svar på runde 1

Juristens runde 1 står i `runde1-jurist.md` og `runde1-jurist.json` (70 begreper, frø 2412, trukket med `trekk.py` fra den delte basen
2026-12-24, bare SELECT). Svaret følger CLAUDE.md §23.

| Rad | Juristens dom | Svar | Begrunnelse |
|---|---|---|---|
| M1-33 «rettsgebyr (R)» | feil, termen | aksepter | Forkortelsen i parentes er en alternativ term, ikke en del av termen. |
| M1-35 «havneterminalens sikkerhets- og terrorberedskapsplan (Port facility security Plan, PFSP)» | feil, termen | aksepter | Samme feil: den engelske termen og akronymet er alternative termer. |

Ingen dommer er avvist eller delvis godtatt, så det er ingen runde 2 og ingen gjenstående uenighet.

**Målingen** (usikre ville vært telt som feil; det var ingen):

| Delmengde | Riktige | Presisjon | Wilson 95 % | Populasjon | På nettsiden |
|---|---|---|---|---|---|
| M1 (definisjonslister) | 43/45 | 0,96 | 0,85–0,99 | 4 312 | ja |
| M11 (egne definisjonsbestemmelser) | 25/25 | 1,00 | 0,87–1,00 | 111 | ja |
| Samlet | 68/70 | 0,97 | 0,90–0,99 | 4 423 | |

Begge holder målet (presisjon minst 0,9 og nedre grense minst 0,8), så ingen forslag er under terskelen. Per kriterium holdt definisjonen,
hjemmelen og eieren i alle 70.

**Feilmønsteret er systematisk.** 131 av de 4 312 M1-termene slutter med en parentes (telt 2026-12-24), for eksempel «folketrygdens grunnbeløp
(G)» og «sjøsikkerhetskonvensjonen (SOLAS)». Rettingen hører hjemme i uttrekket av begrepsforekomstene (parentesen rett før kolon blir en
alternativ term), ikke i dataene for hånd. Den er ikke gjort her, fordi oppdraget bare leser den delte basen.

**Sidefunn fra juristen** som ikke gjør begrepene feil: avkuttet definisjon før en punktliste (M11-52, -53, -58, -60), hele leddet lagret som
definisjon (6 av 25 i M11), virkeområdet satt til hele dokumentet når definisjonen gjelder et kapittel eller en forordning (M1-11, -43, -44,
-45, M11-57), en syntetisk eId (M1-43, «a1-duplikat-2») og en node som ligger to ganger (særavgiftsforskriften § 3-3-5).

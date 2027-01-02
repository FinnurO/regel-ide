# 41. Kommunale mastertjenester: felles tjenester for alle kommunene, med lokale avvik

[Ny, oppdraget 2026-12-24] Status: bygget, ikke flettet. Alt er maskinelt foreslått og ingenting er godkjent av et menneske.
[ENDRET, hjemmelsrunden 2026-12-24] Hjemmelen er rettet på 48 mastere og målt på nytt over terskelen; den står som sikker per master (§7).
Lokale forskrifter med lokal Lovdata-id fra kommunens egen lenke som er koblet til en master, er målt sikre (§6).
[ENDRET, lokale regler runde 2 2026-12-25] Biblioteket er tatt inn på nytt med 6 219 regler og 63 interkommunale selskaper (IKS); de lokale
forskriftene med Lovdata-id er målt på nytt med to juristagenter og er fortsatt sikre (§6.1). Status: PR, ikke flettet.
[ENDRET, prosjekteierens avgjørelse 2026-12-25] Reglene fra interkommunale selskaper (målt 0,38) kobles ikke lenger til en master; selskapene
vises bare som kilde, og de 616 IKS-avvikene blir historiske ved importen (§6.2).
[ENDRET, nivårunde 2 2026-12-25] Variasjonsnivået er rettet og målt på nytt over terskelen (57 av 60, 0,95; Wilson 95 % 0,86–0,98) og står som
sikkert per master, unntatt tre (§4, §7). Dermed holder alle tre dimensjonene (hjemmel, nivå, formål og resultat) terskelen. Status: PR, ikke flettet.
[Ny, 2026-12-25] Samme modell for fylkeskommunene og statsforvalterne, med klage som handling og sentraliserte oppgaver: [docs/42](42-fylkeskommune-og-statsforvaltermastere.md).
[Ny, 2027-01-02] Masterne som bare viste til kapitler i forurensningsforskriften, har fått paragrafer, unntatt oljeholdig avløpsvann. Regelen er under terskelen, så hjemmelen står som usikker (§10).

## 1. Formål

Kommunenes lovpålagte tjenester har i prinsippet samme formål og resultat i hele landet. Det som varierer, er vilkårene. Derfor beskrives
hver tjeneste én gang, som en master for gruppen «kommunene» (`gjelder_forvaltningsniva = kommune`), og det lokale står som avvik på
kommunens instans. Kommunenes egne tilbud (stipend, tilskudd og lignende) grupperes på tvers av kommunene som tilleggstyper merket
«ikke lovpålagt».

## 2. Bindende valg (prosjekteieren og koordinatoren, 2026-12-24)

1. **Masteren gjelder hele gruppen.** En kommune får en egen instans bare der den har skjema, en lokal forskrift eller et annet avvik. Det
   lages ikke 357 × N tomme instanser. En kommune uten instans er ikke et hull.
2. **Lokale forskrifter hentes ikke fra lovdata.no.** Biblioteket over lokale regler er bygget fra kommunenes egne nettsider (§6).
3. **Tilleggstyper** grupperes på tvers av kommunene og merkes «ikke lovpålagt».
4. **Juristrundens avgjørelser** (koordinatoren, bindende): alle hjemmelsfeil og 23 nivåuenigheter er rettet; motorferdsel følger loven
   fra 1977; tilskudd til private barnehager og skoleplass har nivå påkrevd; fellingstillatelse er påkrevd bare der jakt er åpnet; de fire
   matrikkelsakene, gratis kjernetid, filmkonsesjon, ulovlighetsoppfølging og forurenset grunn kan ha lokal forskrift; badeanlegg er lik i
   hele landet; vakter med dato for vedtatte endringer som ikke er satt i kraft (hol. § 3-2 a, bhl. § 25 tredje ledd, finansieringsforskriften
   2027); gravlegging og gravfeste er ikke kommunemastere (lokal gravplassmyndighet, normalt kirkelig fellesråd), men «gravferd når ingen
   andre sørger for den» og avgjørelsen ved uenighet (§ 9 tredje ledd) er det; bostøtte er tatt ut (Husbanken treffer vedtaket); feltet
   `myndighetskilde`; instansen eies alltid av kommunen som har ansvaret, og utføreren er et avvik av typen `utfort_av_vertskommune`; pris er
   eget fasett (`lokal_pris`); kornethet med tre tester, og 11 dublettgrupper er slått sammen; 20 manglende mastere er lagt til.
5. **Lokale regler** (koordinatoren, bindende): avvikene er «maskinelt foreslått» og vises som «mulig lokal regel»; koblingen bruker
   hjemmelen for lokal forskrift på masteren, ellers tjenesteområdet; hjemler merket «[utledet]» er svakere; gebyrregulativ går til
   `lokal_pris`; bare metadata i basen og på nettsiden; «gyldighet ikke kontrollert».

## 3. Modellen

Valget er minimalt: masterne og instansene er vanlige rader i `tjenester` (docs/17 §12). Det nye er noen kolonner og én tabell.

| Hvor | Felt | Innhold |
|---|---|---|
| `tjenester` (master) | `lovpalagt`, `pliktart` | `plikt`, `kompetanse` (kommunen velger) eller `tillegg` (ikke lovpålagt). |
| | `lokal_variasjon_niva` | `nasjonalt_lik`, `lokalt_skjonn`, `lokal_forskrift_mulig` eller `lokal_forskrift_pakrevd` (CHECK). |
| | `lokal_forskrift_hjemmel`, `styres_av_lokal_plan` | Hjemmelen for lokal forskrift, og om tjenesten styres av en lokal plan. |
| | `myndighetskilde` | `lov_direkte`, `forskrift_tillagt` eller `delegert_statlig` (CHECK). |
| | `lokal_pris_hjemmel`, `lokal_pris_form` | Fasetten lokal pris. Den påvirker ikke variasjonsnivået. |
| | `ytre_lister`, `merknader` | Hvor tjenesten også finnes (KF, PTV, NOU 2023: 9, IPLOS), og merknader og ikrafttredelsesvakter. |
| `tjeneste_avvik` (ny) | `type` | `lokal_forskrift`, `egne_vilkar`, `egenbetaling`, `utfort_av_vertskommune` eller `annet` (CHECK). |
| | `tittel`, `kilde_url`, `dato`, `hjemmel`, `utfort_av_virksomhet_id`, `merknad` | Metadata. Ingen tekst fra kilden. |
| | `godkjenning`, `oppdagelses_kilde` | Samme akse som tjenestene. Unik på (`tjeneste_id`, `oppdagelses_kilde`). |

Migrasjonen er `20261224104304_KommunemasterLokalVariasjon`. Koden står i `src/RegelIde.Data/Kommunemastere.cs` (`KommunemasterTjeneste`).

## 4. Fasitfila og reglene

`data/fasit/tjenester/kommune-mastere.json` er generert av `kommune-mastere/lag_kommune_mastere.py` fra forarbeidet og
`kommune-mastere/rettelser.json`. Rett i `rettelser.json` og kjør skriptet på nytt; rett aldri i den genererte fila.

- **Kornethet:** én master per vedtakstype eller lovfestet tilbud mot innbygger eller virksomhet, med egen hjemmel. Endring, klage,
  vedlegg og meldinger i samme sak er handlinger under masteren.
- **Gjenbruk:** 18 mastere finnes fra før (barnehageloven.json, sykt-barn.json). Importen oppdaterer bare de nye feltene på dem.
- **Tildeling av skjema** (`kommune-mastere/tildeling.py`, speilet i C# `KommunemasterTjeneste.Tildel`): utelatte handlinger, delte
  klynger med regex-regler, klynge til master, fjernede klynger, hele tilleggsklynger, og tilskuddsklynger med navneregler. Testen
  `KommunemasterTests.Tildelingen_er_lik_i_csharp_og_python` sjekker at C# og Python gir samme svar på eksemplene i `tildeling-eksempler.json`.
- **Hjemmelsrunden** (2026-12-24, `kommune-mastere/hjemmelsrunde/`): fem juristagenter kontrollerte hjemmelen på alle 177 mastere mot
  paragraftekstene i korpuset (bærende bestemmelse, paragraf og ledd, i kraft, forskriftshjemler, hjemmel for lokal forskrift og lokal pris).
  48 mastere er rettet i `rettelser.json` (`rettet_i_hjemmelsrunden`): 37 hjemler var feil, 11 hjemler for lokal forskrift og 9 prishjemler
  er rettet. Uenighetene ble avgjort i runde 2 (`runde2-g3.json`); ingen står igjen. Fire mastere der hjemmelen ikke kan kontrolleres i
  korpuset, har `hjemmel_usikker` og står som usikre for hjemmelen. `beslutninger.json` har hver avgjørelse med begrunnelse.
  `slaa_opp_lover.py` har fått 11 nye forskrifter, og `hjemmeltekst.py` leser paragrafer med bokstav etter bindestreken (§ 2-10A).
  Hjemlene med node økte fra 302 til 361; 20 står uløst (lover utenfor korpuset og bevisst ukoblede tekster).
- [Ny, nivårunden 2026-12-24] **Nivårunden** (`kommune-mastere/nivarunde/`): fem juristagenter kontrollerte variasjonsnivået (hjemmel for
  lokal forskrift med paragraf og ledd, lokalt skjønn, lik i hele landet, påkrevd) og formål og resultat på alle 177 mastere mot korpuset,
  etter definisjonene i `presisjon/definisjoner-niva.md` (pris teller ikke; statens og statsforvalterens forskrift er ikke lokal forskrift;
  et inngrep kommunen «kan» gjøre når nasjonale vilkår er oppfylt, er ikke skjønn). 100 mastere er rettet i `rettelser.json`
  (`rettet_i_nivarunden`): nivå 22, hjemmel for lokal forskrift 22, lokalt skjønn 54, formål 21, resultat 24, målgruppe 33, styres av lokal
  plan 4, betinget 7 og lokal pris 1. Uenighetene ble avgjort i runde 2 (`runde2-g1..g4.json`); ingen står igjen, men fem spørsmål står på
  uklarhetslista (§9). De bindende nivåene er fulgt. Ni mastere er rettet etter målingen (§7). `beslutninger.json` har hver endring med
  fra, til og grunnlag. Lovpålagte per nivå: lik i hele landet 73 (før 87), lokalt skjønn 56 (39), lokal forskrift mulig 29 (31), påkrevd 8 (9).
- [Ny, skjemarunden 2026-12-24] **Skjemarunden** (2026-12-24, `kommune-mastere/skjemarunde/`): fem juristagenter vurderte et stratifisert utvalg på 429 tildelte skjema
  (frø 20261229; delte klynger overrepresentert) og gikk gjennom navnelistene for hele klynger. Svarene: 338 riktig, 60 feil, 31 usikker.
  Reglene er rettet for hele mønstre, ikke enkeltkort, i `skjemarunde/regler.py`, som generatoren leser: 111 delte klynger med
  navneregler (der «@» er klyngens mål), to navneregler for skjema som ikke er handlinger i en tjeneste (personal og rekruttering av
  oppdragstakere), 33 navneregler for tilskuddsklyngene (`tillegg_regler`, før typenes egne navneregler) og 31 navneregler for skjema i
  klynger uten master (`uplassert_regler`). Tildelingen i C# (`KommunemasterTjeneste.Tildel`) har de samme stegene. Prinsippet er presisjon
  først: et navn som ikke sikkert hører til én master, står utildelt med grunnen, og havner på uklarhetslista (§9) når ingen master passer.
  2 304 skjema fikk et annet mål. Etter runden er 10 181 av 15 256 skjema tildelt (8 162 til lovpålagte og kompetanser, 2 019 til
  tilleggstyper); 5 075 står utildelt (før 4 164): 1 482 i klynger uten master, 1 476 i fjernede klynger, 1 153 utelatt av en delt
  klynges regel, 649 i klynger som ikke er tjenester, 194 personal og rekruttering, 75 i tilskuddsklyngene og 46 med en annen ansvarlig.
  Modellerersvaret på hver vurdering står i `skjemarunde/modeller-svar.json`: 79 av 91 feil eller usikre er rettet som juristen foreslo,
  og 12 er tatt ut (utildelt) fordi juristen selv mente at ingen master passer eller ikke kunne avgjøre det. Fem som juristen sa var
  riktige, har fått målene juristen la til. Ingen uenighet sto igjen, så ingen gikk til runde 2.
- [Ny, nivårunde 2 2026-12-25] **Nivårunde 2** (`kommune-mastere/nivarunde2/`): seks juristagenter kontrollerte variasjonsnivået på alle 177
  mastere, fordelt på tjenesteområder, mot korpuset (paragraf og ledd), biblioteket over lokale regler (sikre lokale forskrifter er et sterkt
  tegn på minst «kan ha lokal forskrift») og åpne kilder: veiledere og rundskriv på regjeringen.no, direktoratenes veiledere (Udir,
  Helsedirektoratet, DiBK, Miljødirektoratet, Landbruksdirektoratet) og kommunenes egne sider, aldri lovdata.no. Hver endring har kilde:
  et ledd i korpuset eller en URL (`nivarunde2/beslutninger.json`, med juristenes vurderinger i `runde1-g1..g6.json`). 52 mastere er rettet
  (`rettet_i_nivarunde2`): nivå 10, hjemmel for lokal forskrift 16, lokalt skjønn 46 (mest paragrafhenvisninger), betinget 3 og lokal pris 1.
  Nivåene som er endret: skoleplass påkrevd → mulig, ulovlighetsoppfølging mulig → skjønn og forurenset grunn mulig → lik (de tre
  særskilte, der lovteksten avgjør etter oppdraget; §9), redusert foreldrebetaling mulig → lik (hjemmelen gjaldt pris og er flyttet til lokal
  pris), dispensasjon fra grunnbemanningen mulig → skjønn, øyeblikkelig hjelp døgnopphold, drenering, klage på parkeringsgebyr og kjøletårn
  lik → skjønn, og refusjon for opparbeidet infrastruktur skjønn → mulig (pbl. § 18-7 første ledd tredje punktum). Etter målingen er
  skolehelsetjenesten rettet fra lik til skjønn (begge måleagentene; `etter_niva2`, ikke målt på nytt). Ett forslag er ikke fulgt: gratis
  kjernetid er bindende «mulig», mens juristen og begge måleagentene mener lik (§9). Per nivå, alle 177: lik i hele landet 71 (før 74), lokalt
  skjønn 67 (61), kan ha lokal forskrift 31 (33), skal ha lokal forskrift 8 (9); lovpålagte: 71 (73), 61 (56), 27 (29) og 7 (8).
  Lokale regler er koblet på nytt (§6.3).
- **Tallene:** 166 lovpålagte, 11 kompetanser og 36 tilleggstyper [ENDRET, kontrollmåling 6 2026-12-26: 164 lovpålagte og 13 kompetanser,
  fordi fritak fra driveplikt og omdisponering er kompetanse]. 40 kandidater er tatt ut (handling 10, dublett 4, statlig 1, uklarhet 2,
  aktørplikt 3, intern 20). 11 092 av 15 256 skjema er tildelt (8 941 til lovpålagte og kompetanser, 2 151 til tilleggstyper).

**Hvorfor ikke «ca. 200»?** Tallet kommer trolig fra KF Tjenestebeskrivelser (197 hos Stord, over 220 i katalogen), som også har statlige
ordninger, frivillige tilbud og rene informasjonssider. Uten dem er det ca. 155 kommunale, lovregulerte beskrivelser. NOU 2023: 9 teller
plikter (minst 450 i lov og 550 i forskrift), som er finere enn tjenester. Forarbeidet står i `kommune-mastere/forarbeid/ytre-lister.md`.
Juristrunden ventet 150–158; med alle 20 manglende mastere (avgjørelse 8) ble det 166.

## 5. Endepunktene og kallrekkefølgen

Alle er tørrkjøring som standard (`skriv=false`), idempotente og skriver proveniens. Samme mønster som `/api/skjema/aktor-hjemmel`.

| Kall | Gjør |
|---|---|
| `POST /api/kommunetjenester/mastere?skriv=` | Masterne og tilleggstypene, med regelverksreferanser og kjente hull. Nye mastere er `maskinelt_foreslatt`. |
| `POST /api/kommunetjenester/instanser?skriv=` | Kommunenes skjema (forarbeidet) til masterne. Over presisjonsterskelen: instans per kommune × master og koblinger. Under: forslag i `handling_masterforslag` (`Regel = kommune-mastere:<regel>`). |
| `POST /api/kommunetjenester/avvik?fil=<fil>&skriv=` | Avvik fra en JSON-fil i `kommune-mastere/avvik/`. Lager instansen ved behov. Poster som forsvinner fra fila, blir historiske; godkjente og avviste røres ikke. |
| `GET /api/kommunetjenester/mastere/{id}/dekning` | Masterens kommuner: instanser med skjema og avvik, og kommunene med ventende forslag. |
| `GET /api/kommunetjenester/kommuner/{virksomhetId}` | Kommunens lovpålagte tjenester og tilleggstjenester fra masterne. |

**Rekkefølgen mot den delte basen** (etter fletting, av koordinatoren): migrasjonen, så for hvert kall først tørrkjøring, så `skriv=true`,
så en kontrollkjøring som skal gi 0 nye og 0 endrede:
1. `POST /api/kommunetjenester/mastere`
2. `POST /api/kommunetjenester/instanser`
3. `POST /api/kommunetjenester/avvik?fil=lokale-regler.json`

Kjøringen mot testkopien 2026-12-24: mastere 195 nye og 18 oppdaterte, kontroll 213 uendrede; instanser 11 444 nye forslag (406 fantes),
0 instanser fordi presisjonen er under terskelen, kontroll 0 nye; avvik 1 744 nye og 1 096 nye instanser, kontroll 1 744 uendrede.

[Ny, hjemmelsrunden 2026-12-24] Kjøringen mot testkopien etter hjemmelsrunden (`kommune-mastere/kjoring-testkopi/hjemmelsrunden/`, på en
kopi som allerede hadde importen fra 2026-12-24): mastere 177 oppdaterte og 36 uendrede, 329 regelverksreferanser (før 271), kontroll 213
uendrede; instanser 0 nye forslag (11 850 fantes), uendret fordi skjemakoblingen fortsatt er under terskelen; avvik 22 nye, 262
oppdaterte, 25 historiske og 14 nye instanser, kontroll 1 741 uendrede. Samme rekkefølge gjelder mot den delte basen; migrasjonen er
allerede kjørt.

[Ny, nivårunden 2026-12-24] Samme rekkefølge gjelder etter nivårunden. Ventet utfall: mastere oppdaterer nivå, hjemmel for lokal
forskrift, formål, resultat, målgruppe og merknader (lokalt skjønn, betinget og «målt sikre» for formål og resultat); instanser
uendret, fordi skjemakoblingen fortsatt er under terskelen; avvik endres for postene som er koblet på nytt (§6). Kjøringen mot
testkopien er ikke gjort: disken hadde under 10 GB ledig (CLAUDE.md §25). Testen `Den_ekte_fasitfila_leses...` leser den nye fasitfila.

[Ny, skjemarunden 2026-12-25] Kjøringen mot en fersk testkopi av den delte basen etter skjemarunden, med skjemakoblingen over terskelen
(`kommune-mastere/kjoring-testkopi/skjemarunden/`). Migrasjonen `20261224213801_ForslagErstattet` (status «Erstattet») ble kjørt ved
oppstart. Mastere: 213 uendrede (nivårunden var allerede importert). Instanser, modus kobling: 10 181 skjema tildelt, 7 991 nye
instanser, 321 eksisterende (fra avvikene) brukt, 11 485 nye koblinger, 303 kommuner med instans fra skjema; 10 143 ventende forslag
erstattet (9 657 fra denne regelen og 486 fra skjemareglene i docs/17 §12 for samme skjema og master), 1 787 trukket fordi regelen ikke
lenger gir dem, ingen avvist av et menneske, ingen hull; kontroll 0 nye og 11 485 koblinger som fantes. Avvik: 1 740 uendrede. 37
forslag fra skjemareglene venter fortsatt, der den regelen gir en annen master enn denne (et menneske avgjør). Kontrollen i basen etterpå:
9 105 instanser, ingen dubletter per master og kommune, alle eid av en kommune, ingen kobling til en annen kommunes instans, 315
instanser har både avvik og skjema (én instans), og nettsidens tall per kommune er like basens.

**Kallrekkefølgen mot den delte basen** (av koordinatoren etter fletting; API mot `regelide`, hvert kall som tørrkjøring, `skriv=true` og
kontroll):
1. Migrasjonen `20261224213801_ForslagErstattet` (API-et kjører den ved oppstart).
2. `POST /api/kommunetjenester/mastere` (ventet: 0 nye, 0 oppdaterte, 213 uendrede).
3. `POST /api/kommunetjenester/instanser` (ventet: som over; tallene kan avvike hvis basen har endret seg).
4. `POST /api/kommunetjenester/avvik?fil=lokale-regler.json` (ventet: 1 740 uendrede). [ENDRET, lokale regler runde 2 2026-12-25] Etter
   fletting av runde 2 er ventet utfall det samme som i testkopien under: 1 400 nye, 780 oppdaterte, 485 uendrede og 481 historiske; antall
   nye instanser blir lavere når instansene fra skjemarunden finnes (700 i testkopien, som ikke hadde skjemarunden).
5. Nettsiden: `python nettside/tools/eksporter-kommunetjenester.py` (leser bare repoet).
6. [Ny, prosjekteierens avgjørelse 2026-12-25, IKS bare som kilde] `POST /api/kommunetjenester/avvik?fil=lokale-regler.json` på nytt etter
   fletting (tørrkjøring, `skriv=true`, kontroll). Ventet: de 616 IKS-avvikene blir historiske, de 2 049 andre er uendrede, ingen nye (§6.2).
7. [Ny, lokale regler runde 3 2026-12-25] `POST /api/kommunetjenester/avvik?fil=lokale-regler.json` etter fletting (tørrkjøring,
   `skriv=true`, kontroll), så eksporten. Ventet som i testkopien (§6.4): 270 nye, 1 034 oppdaterte, 792 uendrede, 239 historiske; kontroll
   2 096 uendrede. Tallene kan avvike hvis basen har endret seg.
8. [Ny, lokale regler runde 4 2027-01-01] `POST /api/kommunetjenester/avvik?fil=lokale-regler.json` etter fletting (tørrkjøring,
   `skriv=true`, kontroll), så eksporten. Ventet som i testkopien (§6.5): 406 nye, 451 oppdaterte, 947 uendrede, 699 historiske; kontroll
   1 804 uendrede. `kommune-mastere.json` er endret bare i uklarhetslista, så
   mastere- og instanskallet trengs ikke.
9. [Ny, lokale regler runde 5 2027-01-02] Samme kall med fila fra runde 5 i stedet for punkt 8 (§6.6): tørrkjøring, `skriv=true`, kontroll,
   så eksporten. Ventet som i testkopien (§6.6): 392 nye, 442 oppdaterte, 911 uendrede, 744 historiske; kontroll 1 745 uendrede.

[Ny, lokale regler runde 2 2026-12-25] Kjøringen mot en fersk testkopi (`regelide_test`, pg_dump av den delte basen 2026-12-25, før
skjemarunden var importert; `kommune-mastere/kjoring-testkopi/lokale-regler-r2/`), bare avvikskallet: tørrkjøring og skriving 2 665 poster,
1 400 nye, 780 oppdaterte (774 med ny merknad, type eller tittel og 6 gjenopprettede), 485 uendrede, 481 historiske og 700 nye instanser,
ingen hull; kontrollkjøringen 2 665 uendrede, 0 nye, 0 oppdaterte og 0 historiske. I basen etterpå: 2 665 gjeldende og 505 historiske avvik
fra kilden. Importen er rettet (`AvvikAsync`): et avvik som var blitt historisk og kommer tilbake i fila, gjenopprettes på samme rad. Før
rettingen feilet skrivingen på den unike indeksen (tjeneste, kilde) for seks avvik fra runde 1 som ble historiske i hjemmelsrunden. Testen
`KommunemasterTests` dekker det. Kopien er slettet.

[Ny, nivårunde 2 2026-12-25] Kjøringen mot en fersk testkopi (`regelide_test`, pg_dump av den delte basen 2026-12-25 kl. 20.00, API på 5392
uten KI; `kommune-mastere/kjoring-testkopi/nivarunde2/`), alle tre kallene som tørrkjøring, skriving og kontroll:
1. `POST /api/kommunetjenester/mastere`: 175 oppdaterte og 38 uendrede (av 213: 166 lovpålagte, 11 kompetanser og 36 tilleggstyper; nytt
   nivå, nye hjemler og målestatus i merknaden), 331 regelverksreferanser; kontroll 213 uendrede.
2. `POST /api/kommunetjenester/instanser`: modus kobling (115/120), 0 nye instanser, 0 nye koblinger og 11 485 som fantes; kontroll uendret.
3. `POST /api/kommunetjenester/avvik?fil=lokale-regler.json`: 2 063 poster, 32 nye, 2 oppdaterte, 2 029 uendrede, 20 historiske og 22 nye
   instanser (§6.3); kontroll 2 063 uendrede, 0 nye, 0 oppdaterte og 0 historiske.
4. `python nettside/tools/eksporter-kommunetjenester.py` (gjort i PR-en).

Samme rekkefølge mot den delte basen etter fletting; ventet utfall er det samme. Kopien er slettet etter omtrent åtte minutter.

[Ny, avgjørelsesrunden 2026-12-26, #600, #617] **De 37 skjemaforslagene i konflikt.** Modelleren og to uavhengige juristagenter avgjorde
hvert mønster (`data/fasit/skjema/avgjorelser/2026-12-26.json`, med begge svarene og kildene). Reglene er rettet for mønstrene, ikke per
post: i kommunereglene (`skjemarunde/regler.py`) går klage på tildelt barnehageplass til `bhg-plass` og klage på kvalifiseringsprogram til
`sos-kvp` (delt klynge `k:klage-enkeltvedtak`; klageinstansen for opptak er kommunens klageorgan, opptaksforskriften § 8), samleskjema for
plass og betaling får begge masterne, foresattportaler med søknad om plass får `bhg-plass` ved siden av SFO, tilsyn med barnehager går til
`bhg-tilsyn` (bhl. § 53; ikke miljørettet helsevern eller statsforvalteren), og samarbeidsavtale om § 37-vedtak til `bhg-tilrettelegging`.
I barnehagereglene (`barnehageloven-skjemaregler.json`) gir skyss (`bhg-skyss`, bhl. § 36 tredje ledd), samlesider for plass, testskjema,
refusjon og oppgjør med private barnehager (forskrift om foreldrebetaling § 3f), tilskudd ved etablering, grunnbemanning under t12, tilsyn
med fosterhjem og prissider ikke lenger forslag. Skjemakoblingen (docs/17 §12) trekker nå ventende forslag fra samme regelfil som reglene ikke
lenger gir (status «Erstattet» med grunnen, `trukket` i rapporten; aldri «Avvist»).

Kjøringen mot en fersk testkopi (`regelide_test`, pg_dump av den delte basen 2026-12-26, API på 5398 uten KI;
`kommune-mastere/kjoring-testkopi/avgjorelser/`), hvert kall som tørrkjøring, skriving og kontroll:
1. `POST /api/kommunetjenester/mastere`: 213 uendrede.
2. `POST /api/kommunetjenester/instanser`: 10 195 tildelt (før 10 181), 4 nye instanser, 18 nye koblinger, 14 ventende skjemaforslag erstattet
   av direkte kobling; kontroll 0 nye.
3. `POST /api/fasit/tjenester/skjemakobling?fil=barnehageloven-skjemaregler.json&torrkjoring=false`: 0 nye forslag, 20 trukket; kontroll 0
   trukket. Tre forslag venter på et menneske: Drammen og Kristiansund (søke plass, t01, riktig etter begge juristagentene) og søskenmoderasjon
   i Austevoll (t02, juristagentene uenige, se uklarhetene).
4. Skjemakoblingen for statsforvalterne og Altinn (docs/40 §14), klagekanten k11 og statsforvaltermasterne (docs/42 §9).

Samme rekkefølge mot den delte basen etter fletting; ventet utfall er det samme. Kopien er slettet.

[Ny, jordlova-runden og kontrollmåling 6 2026-12-26] Ingen migrasjon. Kjøringen mot en fersk testkopi (`regelide_test`, pg_dump av den delte
basen, API på 5398 uten KI; `fsm-mastere/kjoring-testkopi/kontroll-6/`), hvert kall som tørrkjøring, skriving og kontroll:
1. `POST /api/kommunetjenester/mastere`: 10 oppdatert, 203 uendret (164 lovpålagte, 13 kompetanser, 36 tilleggstyper, 344
   regelverksreferanser); kontroll 213 uendret. De ti er masterne i kontrollmåling 6 (§7).
2. Fylkeskommune- og statsforvaltermasterne (docs/42 §5 punkt 12).
3. `POST /api/kommunetjenester/instanser` (bare tørrkjøring): modus kobling, 10 195 tildelt, 0 nye instanser og 0 nye koblinger.

Samme rekkefølge mot den delte basen etter fletting. Kopien er slettet med `DROP DATABASE … WITH (FORCE)`.

## 6. Lokale regler fra kommunenes egne nettsider

Biblioteket (forarbeid 2026-12-24, skrapeagent) har 3 881 poster fra 327 kommuner: 1 427 forskrifter, 1 367 gebyrregulativ, 585 vedtekter,
479 retningslinjer og 23 tjenestebeskrivelser med hjemmel. Ingenting er hentet fra lovdata.no; en lenke til Lovdata på kommunens side gir
bare id-en, og lenken følges ikke. Tekstene ligger ikke i repoet.

`kommune-mastere/lag_avvik.py <bibliotek>` kobler postene til masterne med regler, ikke KI:
1. Postens hjemmel mot masterens hjemmel for lokal forskrift (for gebyr: hjemmelen for lokal pris). Treffer den flere mastere, avgjør
   tittelregelen, ellers kobles posten ikke.
2. Ellers tittelen og tjenesteområdet (`TITTELREGLER`).
3. Gebyr (gebyrregulativ, et gebyrord i tittelen eller en prishjemmel som pbl. § 33-1) går bare til mastere med `lokal_pris`, og avviket får
   typen `egenbetaling`. Andre poster går ikke til en master som er «lik i hele landet».

[ENDRET, hjemmelsrunden 2026-12-24] Et hjemmeltreff på loven alene (uten paragraf) viker for tittelregelen når de peker på ulike mastere,
gebyr for saksbehandling og tilsyn med private avløpsanlegg går til utslippstillatelsen, de 11 Våler-postene som også var lagt på Våler i
Innlandet er tatt ut (www.valer.kommune.no er Våler i Østfold), og én Kragerø-post med tittel og id fra to ulike dokumenter kobles ikke.

Resultat: 1 562 poster er koblet og gir 1 741 avvik; 2 308 er ikke koblet (for eksempel politivedtekter, reglement for folkevalgte og
gravplassvedtekter). Skriptet skriver `avvik/lokale-regler.json` (importfila) og `avvik/lokale-regler-oversikt.json` (alle postene, for
nettsiden).

**Presisjon:** skrapeagentens egen kontroll på 40 (frø 20261224) fant 32 reelle lokale regler (0,80), 34 riktige tjenesteområder og 11 av
15 riktige hjemler. Filteret ble etterpå strammet mot det samme utvalget, så det er ikke en uavhengig måling. Koblingen til master er ikke
målt. Alt står derfor som «mulig lokal regel». En avgrenset delmengde (kildetype forskrift med lokal Lovdata-id fra kommunens egen lenke)
kan kalles sikker bare etter en ny, uavhengig måling (fast frø, minst 50, juristagent med kilde-URL-en, uten å følge lenker til lovdata.no)
som holder 0,9 / 0,8.

[Ny, hjemmelsrunden 2026-12-24] Den målingen er gjort (`presisjon/lag_utvalg_lokale.py`, `mal_hjemmelsrunden.py`, `maling-lokale.json`):
60 av 239 poster med lokal Lovdata-id som er koblet til en master (frø 20261228), én juristagent per post mot kommunens egen side eller PDF,
uten lovdata.no.

| Mål | Riktige | Presisjon (Wilson 95 %) | Status |
|---|---|---|---|
| (a) Reell lokal forskrift fra kommunen | 59 av 60 | 0,98 (0,91–1,00) | sikker |
| (b) Koblingen til masteren | 57 av 60 | 0,95 (0,86–0,98) | sikker |
| (a) og (b) | 56 av 60 | 0,93 (0,84–0,97) | sikker |
| (c) Hjemmelen i biblioteket (31 med hjemmel, alle utledet fra tittelen) | 6 av 31 | 0,19 (0,09–0,36) | usikker |

(a) og (b) holder terskelen, så delmengden er sikker: 236 poster og 242 avvik har `sikker = true` i oversikten og merknaden «Lokal forskrift
… Målt sikker» i importfila. Hjemmelen i biblioteket og gyldigheten er ikke kontrollert. De fire feilene (Våler, Kragerø og to gebyr for
private avløpsanlegg) er rettet i `lag_avvik.py` etter målingen. Regelen er `kommunemaster-lokale-forskrifter` i presisjonsregisteret.
Resten av biblioteket er fortsatt «mulig lokal regel».

[Ny, nivårunden 2026-12-24] Etter nivårunden er koblingen kjørt på nytt: 1 561 poster koblet og 1 740 avvik (før 1 562 og 1 741), 235 sikre
(før 236). Endret kobling: 3 viltforskrifter til fellingsavgift (viltfond), 1 ordensreglement til voksenopplæring, 3 retningslinjer for
skoleskyss og 1 motorferdselsforskrift er ikke lenger koblet, og Sandnes' vedtekt om frikjøp av parkeringsplass er ikke lenger koblet til
beboerparkering (den var en av de sikre). De 3 retningslinjene for skoleskyss står som `mulige_nivafeil`, fordi skoleskyss nå er lik i hele
landet.

### 6.1 Runde 2 (2026-12-25)

[Ny, lokale regler runde 2 2026-12-25] Skrapeagentens runde 2 (forarbeid 2026-12-24/25, ikke i repoet) har 6 219 poster: 1 665 forskrifter,
2 842 gebyrregulativ, 927 retningslinjer, 636 vedtekter og 149 tjenestebeskrivelser med hjemmel. 355 av 357 kommuner har egne poster;
Bærum (botvern) og Guovdageaidnu har bare IKS-poster. 1 175 poster kommer fra 63 interkommunale selskaper (renovasjon, brann, havn, vann og
avløp), koblet til eierkommunene fra Enhetsregisteret. Hjemmelen er lest fra dokumentet for 1 072 poster og utledet fra tittelen for 1 085.
Ingenting er hentet fra lovdata.no.

`lag_avvik.py <lfx-lokale-regler.json>` er utvidet:
- **Nøklene beholdes.** Importkilden er fortsatt `lokale-regler-2026-12-24`, så nøkkelen i basen er den samme. En post i runde 2 får nøkkelen
  fra runde 1 når samme dokument finnes der (samme id, eller samme kommune, URL og Lovdata-id, også blant de sammenslåtte URL-ene;
  `avvik/runde1-nokler.json`). 2 844 poster har nøkkel fra runde 1. Av de 1 740 avvikene fra runde 1 er 1 259 beholdt og 481 blir
  historiske: 265 fordi skrapeagenten tok posten ut (høringer, nyheter, samlesider), 173 fordi to poster fra runde 1 er slått sammen til
  én, og 43 fordi koblingen er endret. Gir tittelen i runde 2 ingen regel («Lokal forskrift <id> (lenketekst mangler)»), prøves
  lenketeksten fra runde 1 for samme dokument (24 poster).
- **IKS:** avviket ligger på eierkommunen, og merknaden sier «Kilden er <selskap> (interkommunalt selskap, org.nr. …)». Oversikten har `iks`
  med navn, organisasjonsnummer og koblingen («alle eierkommuner» eller «tittel nevner eierkommunen»).
- **Hjemmel lest fra dokumentet** (`vurder_hjemmel`): 95 er «lest, usikker» fordi de er lest fra et definisjonsavsnitt («som med hjemmel i
  pbl. § 27-1 har krevd tilknyttet»), en intern henvisning («forskrifta § 6-2»), en tabellinje eller et klageavsnitt. De brukes ikke i
  koblingen, og hjemmelen står ikke i avviket eller på nettsiden. 977 er «lest».
- **Nye regler:** prislister for næringskunder kobles ikke; havnas kaiavgift og anløpsavgift går ikke til tillatelse til tiltak i sjø;
  utkast med plassholdere og versjoner som «gjelder til» et tidligere år kobles ikke (12). Etter den første målingen (under): en forskrift
  med hjemmelen for lokal forskrift er ikke et gebyrregulativ selv om den også nevner prishjemmelen (renovasjonsforskrifter fikk typen
  egenbetaling); for gebyr avgjør tittelen når hjemmelen peker på en annen master; salgstider går bare til salgsbevilling; løypeforskrifter
  og forskrifter om motorferdsel på vassdrag går ikke til dispensasjon for motorferdsel; tilskudd til private barnehager går til
  tilskuddsmasteren; hovedmål og skolerute har ingen master; typen følger lenketeksten når den ga koblingen.

**Målingen** (`presisjon/lag_utvalg_lokale_r2.py`, `mal_lokale_r2.py`, `maling-lokale-r2.json`): tre kriterier, definert før målingen i
`KRITERIER`, 60 poster hver med eget frø. To uavhengige juristagenter vurderte hver post mot den lagrede teksten eller kommunens (selskapets)
egen side, aldri lovdata.no: (a) reell lokal regel for kommunen, (b) koblingen (master og avvikstype), (c) hjemmelen. Riktig = begge sier
riktig; usikker teller som feil. Kriteriet er sikkert når (a) og (b) sammen holder 0,9 / 0,8.

| Kriterium | Utvalg (frø) | (a) | (b) | (a) og (b) | Hjemmelen (c) | Status |
|---|---|---|---|---|---|---|
| Lovdata-id fra kommunens egen lenke | 60 av 236 (20261230) | 59 | 51 | 50, 0,83 (0,72–0,91) | 13 av 32 | under terskelen |
| Samme, nytt utvalg etter rettingen | 60 av 174, uten de første 60 (20261233) | 59 | 57 | **56, 0,93 (0,84–0,97)** | 23 av 32 | **sikker** |
| Hjemmel lest fra dokumentet | 60 av 408 (20261231) | 52 | 55 | 48, 0,80 (0,68–0,88) | 51 av 60, 0,85 (0,74–0,92) | mulig |
| Interkommunale selskaper | 60 av 617 (20261232) | 37 | 36 | 23, 0,38 (0,27–0,51) | 18 av 56 | mulig |

Den første målingen av Lovdata-id-kriteriet holdt ikke terskelen. Feilene var i koblingen (avvikstype for gebyrforskrifter, løypeforskrifter,
salgstider), og reglene ble rettet. Fordi rettingen er valgt etter at resultatet var sett, er kriteriet målt på nytt på et nytt, uavhengig
utvalg (`utvalg-lokale-r2-lovdata_id_uavhengig.json`), og bare det tallet gjelder. To feil der (slamtømming koblet til vann og avløp) er
rettet etterpå og ikke målt på nytt. Ikke rettet: Orklands opphevede konsesjonsforskrift (en høring om å oppheve den) og Hamarøys forskrift
om frister for oppmålingsforretning koblet til ulovlighetsoppfølging. Hjemmel lest fra dokumentet og IKS holder ikke terskelen: feil er
utkast, nasjonale dokumenter, saksframlegg og utløpte versjoner, og for IKS nyheter, informasjonssider og kommersielle havnepriser. Ingen
delmengde av dem er valgt etter resultatet.

**Resultat:** 2 492 poster er koblet og gir 2 665 avvik i 340 kommuner (runde 1: 1 561 og 1 740). 231 poster og 237 avvik er sikre (138
kommuner); 2 428 avvik er «mulig lokal regel». 616 avvik kommer fra 46 av de 63 selskapene. Reglene er `kommunemaster-lokale-forskrifter`
(nå runde 2), `kommunemaster-lokale-regler-hjemmel-lest` og `kommunemaster-lokale-regler-iks` i presisjonsregisteret.

### 6.2 IKS bare som kilde (prosjekteierens avgjørelse 2026-12-25)

[Ny, prosjekteierens avgjørelse 2026-12-25] Reglene fra interkommunale selskaper målte 0,38 (23 av 60) for reell regel og kobling, og
kommersielle prislister og gebyrer havnet ofte på feil tjeneste. Prosjekteieren avgjorde at de bare skal vises som kilde.
- `lag_avvik.py` kobler ikke en post fra et selskap til en master (`mastere = []`). Grunnen i oversikten sier «interkommunalt selskap: vises
  bare som kilde …» og hvilken master regelen ville gitt. `iks_kilder` i oversikten har per selskap navn, organisasjonsnummer, lenke
  (selskapets domene i biblioteket), område, antall dokumenter (ulike kilde-URL-er), antall poster og eierkommunene med antall dokumenter.
- Avviksfila har ingen IKS-poster, så importen gjør de 616 IKS-avvikene historiske (samme nøkkel, `avvik:lokale-regler-2026-12-24:<id>`).
- Nettsiden viser postene ikke som lokale regler. Kommunesiden har avsnittet «Interkommunale selskaper som kilde» med navn (lenke),
  organisasjonsnummer, område og antall dokumenter, uten kobling til en tjeneste. Telleren er «interkommunale selskaper som kilde».
- Målingen står uendret i presisjonsregisteret (`kommunemaster-lokale-regler-iks`), med en merknad om avgjørelsen.

| Teller (`lokale-regler-oversikt.json`) | Før | Etter |
|---|---|---|
| Avvik | 2 665 | 2 049 |
| Avvik fra IKS | 616 | 0 |
| Mulige avvik | 2 428 | 1 812 |
| Koblede poster | 2 492 | 1 876 |
| IKS-poster koblet | 616 | 0 (`iks_ville_vaert_koblet` 616) |
| Selskaper koblet | 46 | 0 |
| Kommuner med avvik | 340 | 325 |
| Ikke koblet | 3 717 | 4 333 |
| Avvik fra runde 1 beholdt / historiske | 1 259 / 481 | 1 255 / 485 |
| Selskaper som kilde / dokumenter / eierkommuner | – | 63 / 234 / 238 |

Sikre poster og avvik (231 og 237, 138 kommuner) er uendret. Nettsiden har 5 034 lokale regler (før 6 209 med IKS).

**Kjøringen i testkopien** (`regelide_test`, pg_dump av den delte basen 2026-12-25 kl. 14.17, API på 5393 uten KI;
`kommune-mastere/kjoring-testkopi/oslo-iks-kilde/`): avvikskallet som tørrkjøring 2 049 poster, 0 nye, 0 oppdaterte, 2 049 uendrede og 616
historiske; skriving likt; kontrollkjøringen 2 049 uendrede og 0 historiske, ingen hull. I basen etterpå: 2 049 gjeldende og 1 121 historiske
avvik fra kilden (616 fra IKS). Av 9 641 kommuneinstanser har 338 verken gjeldende avvik eller skjema (116 før), så 222 instanser hadde bare
IKS-avvik. De står igjen; importen sletter ikke.

### 6.3 Etter nivårunde 2 (2026-12-25)

[Ny, nivårunde 2 2026-12-25] `lag_avvik.py` er kjørt på nytt fordi hjemlene for lokal forskrift er endret: 1 890 poster koblet og 2 063 avvik
(før 1 876 og 2 049), 233 sikre poster og 239 sikre avvik (231 og 237), 326 kommuner med avvik (325). Endret kobling: 25 forskrifter om
skolereglar går nå til bortvising (opplæringslova § 10-7 står ikke lenger på skoleplass), ni skolerute-forskrifter er ikke lenger koblet til
skoleplass, vinterforskriftene for oppmålingsforretning (Hamarøy og Nannestad, sikre, og Vestre Slidre) går til deling i stedet for
ulovlighetsoppfølging, og Fredrikstads VA-gebyrforskrift er ikke lenger koblet til oljetank. To tjenestebeskrivelser fra Drammen går nå til
refusjon og én vedtekt fra Nes til gratis kjernetid (mulige). De andre feilkoblingene juristene fant, står på uklarhetslista (§9).

### 6.4 Runde 3: feilkoblingene rettet som mønstre (2026-12-25)

[Ny, lokale regler runde 3 2026-12-25] Juristene i nivårunde 2 fant feilkoblinger i biblioteket som ikke ble rettet (§9). I runde 3 er et bredt
tilfeldig utvalg lest, og feilene er rettet som hele mønstre i `lag_avvik.py`, ikke post for post. Hvert mønster har en kilde i korpuset eller på
kommunens egen side, aldri lovdata.no. 400 poster og 523 avvik er endret (`lokale-regler-oversikt.json`, `grunn` per post).

| Mønster | Poster | Avvik | Retting og kilde |
|---|---|---|---|
| M01 vinterforskrift for oppmålingsforretning | 6 | 27 | De fire matrikkelmasterne, type lokal forskrift (matrikkelforskriften § 18 tredje ledd) |
| M02 olje- og fettholdig avløpsvann | 18 | 20 | `avl-oljeholdig` før utslipp (forskrift om kommunens myndighet etter forurensningsloven § 7) |
| M03 åpning av jakt og minsteareal | 18 | 21 | Vald og fellingstillatelse (hjorteviltforskriften § 5 og § 6) |
| M04 skjenketid | 22 | 27 | Også enkelt anledning (alkoholloven § 4-4 andre ledd) |
| M05 skolereglar og ordensreglement | 53 | 54 | Bortvising (opplæringslova § 10-7), ikke voksenopplæring eller SFO |
| M06 delord («elg» i Helgeland, «bygge», «vass») | 6 | 9 | Ordgrenser i reglene |
| M07 informasjonssider om gebyr, faktura og selvkost | 51 | 115 | Ikke koblet |
| M08 saksdokumenter (forslag, høring, revisjon, svar, saksframlegg) | 23 | 26 | Ikke koblet |
| M09 «pris» som utmerkelse | 3 | 3 | Ikke koblet |
| M10 støtte til gebyr og nyheter om gebyr | 6 | 8 | Ikke koblet |
| M11 navn på en privatperson i tittelen | 2 | 2 | Ikke koblet og ikke publisert (5 poster i alt) |
| M12 ikke en tjenesteregel (miljø, kosthold, IKT, utleie, utvalg, nasjonale lover) | 19 | 19 | Ikke koblet |
| M13 hjemmel alene uten paragraf (havneregulativ o.l.) | 27 | 27 | Ikke koblet uten paragraf eller tittelregel |
| M14 eiendomsskatt | 11 | 14 | Klage bare for vedtekter, takst og nemnd; ettergivelse egen regel |
| M15 utslipp | 9 | 12 | Utslipp, utslepp og spredt avløp til utslippstillatelse |
| M16 hjemmel og tittel peker ulikt | 7 | 14 | Tittelen avgjør |
| M17 SFO-priser | 52 | 52 | `skole-sfo` som lokal pris (opplæringslova § 4-5 sjette ledd) |
| M18 nynorsk «skulefritidsordning» og «barnehagar» | 47 | 47 | SFO, barnehageplass og tilskudd |
| M19 likebehandling i barnehage | 1 | 2 | Tilskudd til private barnehager |
| M20 betalingsvedtekter for barnehage | 4 | 4 | Pris; barnehageplass har ingen lokal pris, så ukoblet |
| M21 nedsatt konsesjonsgrense | 2 | 4 | Type «annet» (statlig forskrift) |
| M22 sykehjem | 2 | 2 | Bare langtidsopphold og tildeling |
| M23 «kloakk» | 4 | 4 | Vann og avløp |
| M24 handel med fyrverkeri | 2 | 2 | `brann-fyrverkeri-handel` som lokal pris |
| M25 fartsgrense i sjø | 1 | 1 | Havne- og farvannsloven § 8 |
| M26 betalingsreglement for SFO | 1 | 2 | Lokal pris |
| M27 sikre gebyrforskrifter | 101 | – | Vises som «Lokal pris (gebyrforskrift), sikker», ikke som lokal forskrift |

Tre poster er endret av andre grunner. Etter rettingen: 1 928 poster koblet og 2 096 avvik (før 1 890 og 2 063), 271 sikre poster (233) med 309
sikre avvik, 101 av dem gebyrforskrifter (lokal pris) og 170 lokale forskrifter og regler, 329 kommuner med avvik (326). Fem poster med navn på
en privatperson i tittelen publiseres ikke (`publiseres: false`).

**Målingen** (`presisjon/lag_utvalg_lokale_r3.py`, `utvalg-lokale-r3.json`, `mal_lokale_r3.py`, `maling-lokale-r3.json`). To delmengder og frø
ble skrevet inn i repoet før trekningen: de sikre (frø 20261251, 60 av 271) og alle koblede (frø 20261252, 60 av 1 928). To juristagenter per
kort som ikke så rettingene, mot kommunens egen side eller den lagrede teksten, aldri lovdata.no. Riktig når begge sier riktig om reell regel og
kobling med avvikstype; usikker teller som feil.

| Delmengde | Reell regel | Kobling | Begge | Wilson 95 % | Terskel |
|---|---|---|---|---|---|
| Sikre | 59/60 | 57/60 | **56/60 = 0,93** | 0,84–0,97 | holder |
| Alle koblede | 45/60 | 49/60 | **42/60 = 0,70** | 0,57–0,80 | holder ikke |

De sikre står fortsatt som sikre; `lag_avvik.py` fjerner «sikker» hvis delmengden ikke holder terskelen. Alle de andre står som «mulig lokal
regel». Ikke riktig blant de sikre: tre tømme- og VA-forskrifter der agentene mener avvikstypen er feil (lokal forskrift eller lokal pris) og en
renovasjonsforskrift fra 2019 som er erstattet av en fra 2025. Ikke riktig i helheten: sider uten selve regelen (tomme sider og lenkesider, 6),
høringsutkast (2), utløpte versjoner og budsjettnotater (3), vedtekter for en privat barnehage, en forskrift fastsatt av fylkesmannen, en
endringsforskrift om jaktutøvelse, en tømmeforskrift koblet til utslippstillatelse, VA-gebyrsider uten tilknytningsgebyr og en side som ikke
svarte. Ingen av dem er rettet etter målingen. Hjemmelen er ikke sikker (sikre: 1 av 35 bekreftet; alle: 12 av 31).

**Kjøringen i testkopien** (`regelide_test`, pg_dump av den delte basen 2026-12-26 kl. 00.29 med 2 063 gjeldende og 1 139 historiske avvik
fra kilden, API på 5397 uten KI; `kommune-mastere/kjoring-testkopi/lokale-regler-r3/`), bare avvikskallet:
`POST /api/kommunetjenester/avvik?fil=lokale-regler.json` som tørrkjøring og med `skriv=true` ga likt: 2 096 poster, 270 nye, 1 034
oppdaterte (ny merknad eller type, og 2 historiske gjenopprettet), 792 uendrede, 239 historiske og 148 nye instanser, ingen hull og 0 ikke
importert. Kontrollkjøringen: 2 096 uendrede, 0 nye, 0 oppdaterte, 0 historiske. I basen etterpå: 2 096 gjeldende avvik fra kilden (919
egenbetaling, 659 egne vilkår, 516 lokal forskrift, 2 annet; 309 med merknaden «målt sikker») og 1 376 historiske. Kopien er slettet etter
omtrent ti minutter. `kommune-mastere.json` er endret bare i uklarhetslista, så mastere- og instanskallet er ikke kjørt.

### 6.5 Runde 4: kildekontroll og ny måling (2026-12-26, målt 2027-01-01)

[Ny, lokale regler runde 4 2027-01-01] Runde 3 lot helheten stå under terskelen (42/60), mest fordi kilden ikke var en regel. I runde 4 er
et nytt bredt utvalg lest (150 poster, frø 20261260, `presisjon/gjennomgang-lokale-r4.json` med svarene), og kommunenes egne sider for alle
koblede poster er hentet på nytt (2 292 adresser, robots.txt og crawl-delay fulgt, aldri lovdata.no). Fra de nedlastede sidene er bare
metadata trukket ut (status, filtype, antall ord og paragrafer, kronebeløp, høring, plassholdere, år, Lovdata-id-er i lenkene); det ligger i
`avvik/innholdsprove-r4.json`, uten tekst. Ingen side inneholdt instrukser. `lag_avvik.py` har fått en kildekontroll (`kildekontroll`) som
tar en post ut av koblingen når kilden ikke er en regel. Posten slettes ikke; den står i oversikten med grunnen, og avvikene fra den blir
historiske ved importen. Den kjører mot innholdsprøven, så skriptet gir samme fil hver gang (året i kontrollen er kontrollåret 2026, ikke dagens).

**Typespørsmålet.** To juristagenter avgjorde hver for seg ut fra forurensningsloven §§ 26, 30 og 34 om en tømme- eller renovasjonsforskrift
med gebyrkapittel er lokal forskrift eller lokal pris (`presisjon/typesporsmal-r4.json`). Begge: en forskrift som regulerer tjenesten og også
har gebyrregler, er `lokal_forskrift`; bare en ren gebyrforskrift etter § 34 er `egenbetaling`. Med bare tittelen avgjør hovedleddet
(«forskrift om tømming … og gebyr» er lokal forskrift). Avgjørelsen gjelder fordi begge var enige.

| Mønster | Poster | Avvik | Retting |
|---|---|---|---|
| K01 lenkeside eller side uten selve regelen (html uten Lovdata-id, under 3 paragrafer, færre enn 2 kronebeløp for gebyr og under 500 ord ellers) | 361 | 396 | Ikke koblet |
| K02 utløpt gebyrregulativ (år i tittel eller filnavn før 2026) | 77 | 92 | Ikke koblet |
| K03 vedtekter for en privat barnehage (AS, SA, BA, stiftelse i kildens tekst) | 43 | 43 | Ikke koblet |
| K04 kilden kan ikke leses (skannet PDF, under 50 ord) | 32 | 32 | Ikke koblet |
| K05 høringsside eller sak | 29 | 31 | Ikke koblet |
| K06 retningslinjer for taksering i eiendomsskatt | 24 | 24 | Ikke koblet (ingen master) |
| K07 kilden svarte ikke ved kontrollen | 23 | 29 | Ikke koblet |
| K08 hjemlet i opplæringslova 1998, ikke forskrift og ikke nyere enn 2024 | 15 | 15 | Ikke koblet |
| K09 avsnitt av et regulativ (tittelen starter med «§») | 6 | 6 | Ikke koblet |
| K10 lenketekst i en setning på en tjenesteside | 6 | 6 | Ikke koblet |
| K11 utkast (plassholdere) | 6 | 6 | Ikke koblet |
| K12 arkiv | 5 | 8 | Ikke koblet |
| K13 endringsforskrift | 2 | 3 | Ikke koblet |
| K14 fastsatt av staten | 2 | 2 | Ikke koblet |
| M28 gebyr for oppmåling og matrikkel | 79 | 273 | Alle fire matrikkelmasterne (matrikkellova § 32) |
| M29 eiendomsskattevedtekter | 37 | 37 | `lokal_forskrift` for klage (eigedomsskattelova § 10) |
| M30 renovasjon og slam i samme tittel | 6 | 6 | Begge masterne |
| M31 samleregulativ plan og bygg | 6 | 6 | Alle tjenestene tittelen nevner |
| M32 tømme- og renovasjonsforskrift med gebyrkapittel | 5 | 5 | `lokal_forskrift` (typespørsmålet) |
| M33 skoleregler som tjenestebeskrivelse | 3 | 3 | `lokal_forskrift` for bortvising |
| M34 samlegebyr for kommunale avgifter | 2 | 2 | Bare masterne kilden nevner |

To poster er endret av andre grunner. I alt er 771 poster endret mot runde 3, og 631 av dem er tatt ut av koblingen (1 928 koblede før). Etter runde 4: 1 297 poster
koblet, 1 682 avvik, 309 kommuner.

**Målingen** (`presisjon/lag_utvalg_lokale_r4.py`, `utvalg-lokale-r4.json`, `mal_lokale_r4.py`, `maling-lokale-r4.json`, svarene i
`svar-lokale-r4-*.json`). Frøene ble skrevet inn før trekningen: alle koblede (frø 20261262, 60 av 1 113) og de sikre (frø 20261261, 60 av
181); postene i gjennomgangen og i utvalgene fra runde 3 var tatt ut. To nye juristagenter per delmengde, som ikke så rettingene eller tidligere
målinger, mot kommunens egen side eller den lagrede teksten, aldri lovdata.no, med referansedatoen 2026-12-26. Riktig når begge sier riktig om
reell regel og kobling med avvikstype; usikker teller som feil; Wilson regnet eksakt.

| Delmengde | Reell regel | Kobling | Begge | Wilson 95 % | Terskel |
|---|---|---|---|---|---|
| Sikre (fra runde 3) | 57/60 | 48/60 | **46/60 = 0,77** | 0,65–0,86 | holder ikke |
| Alle koblede | 55/60 | 39/60 | **36/60 = 0,60** | 0,47–0,71 | holder ikke |

Kildekontrollen virket på det den skulle: reell regel gikk fra 45/60 til 55/60 i helheten. Men koblingen ble ikke bedre, og de sikre holdt
ikke lenger. Derfor står ingen post lenger som sikker (`lag_avvik.py` leser `maling-lokale-r4.json`, `maling_r4` i oversikten). Agentene var
uenige på 7 kort i helheten (J1 43/60, J2 36/60) og 4 blant de sikre (J1 50/60, J2 46/60). Ikke riktig i helheten (24): samleregulativ som
mangler en master (plan, seksjonering, VA-tilknytning, alkoholsalg, kulturskole; 9), SFO-vedtekter som `egne_vilkar` der agentene mener forskrift
(4, to av dem hos begge), eiendomsskattevedtekter som `lokal_forskrift` (4, bare én agent), en ren VA-gebyrforskrift som lokal forskrift og en
feieforskrift med gebyrdel som lokal pris (2), tomme eller uklare sider (3), en polsk oversettelse av barnehagevedtektene og en
alkoholpolitisk plan fra 2021. Blant de sikre (14): gebyrforskrifter etter plan- og bygningsloven, eierseksjonsloven og matrikkellova koblet
bare til matrikkelmasterne (4), alkoholforskrifter som også fastsetter åpningstider for serveringssteder uten serveringsbevillingen (2), rene
gebyrforskrifter for VA og feiing som lokal forskrift (2), en utløpt og en ennå ikke ikraftsatt forskrift (2), en Lovdata-id som hører til en
annen forskrift enn lenketeksten, og manglende master for slam, utslipp og vald (3). Hjemmelen er ikke målt sikker.

**Rettet etter målingen (teller ikke i resultatet, ikke målt).** Fire mønstre fra feilene over er rettet i `lag_avvik.py` og merket «etter
målingen av runde 4»: gebyr «etter plan- og bygningsloven» og «plan, byggesak og …» gjelder både byggesak og private planforslag, og tittelen
avgjør mellom tjenestene etter plan- og bygningsloven, matrikkellova og eierseksjonsloven også når hjemmelen treffer færre («geodata» er
matrikkel); en alkoholforskrift som også fastsetter åpningstider for serveringssteder går også til serveringsbevillingen; «salg av
alkoholholdig drikke …, samt … skjenketider» går til salg; en forskrift om feiing og tilsyn med et gebyrkapittel er lokal forskrift (samme
avgjørelse som typespørsmålet). 66 poster er endret (42 med flere mastere for plan, bygg, matrikkel og seksjonering, 13 nye koblinger av
gebyrregulativ etter plan- og bygningsloven og for geodata, 6 med serveringsbevilling, 1 med alkoholsalg, 4 feieforskrifter til lokal
forskrift), og 5 har bare fått masterne i ny rekkefølge. Etter det: 1 310 poster koblet, 1 804 avvik, 309 kommuner, ingen sikre. Ikke rettet,
fordi tittelen ikke avgjør: SFO- og eiendomsskattevedtekter, «forskrift for vann og avløp» og «feieforskrift» uten mer i tittelen, og
forskrifter med bare Lovdata-id (§9).

**Kjøringen i testkopien** (`regelide_test`, pg_dump av den delte basen 2027-01-01 med 2 096 gjeldende og 1 376 historiske avvik fra
kilden, API på 5397 uten KI; `kommune-mastere/kjoring-testkopi/lokale-regler-r4/`), bare avvikskallet, med fila etter rettingene etter
målingen: `POST /api/kommunetjenester/avvik?fil=lokale-regler.json` som tørrkjøring og med `skriv=true` ga likt: 1 804 poster, 406 nye, 451
oppdaterte (ny merknad, type eller master, og ett historisk gjenopprettet), 947 uendrede, 699 historiske og 277 nye instanser, ingen hull og 0
ikke importert. Kontrollkjøringen: 1 804 uendrede, 0 nye, 0 oppdaterte, 0 historiske. I basen etterpå: 1 804 gjeldende avvik fra kilden (932
egenbetaling, 500 lokal forskrift, 370 egne vilkår, 2 annet; ingen med «målt sikker etter») og 2 074 historiske. Kopien er slettet etter
omtrent en halvtime.

### 6.6 Runde 5: mønstrene rettet, forsiktig kobling og ny måling (2027-01-02)

[Ny, lokale regler runde 5 2027-01-02] Runde 4 ble ikke flettet slik den var: koblingen ble dårligere enn i runde 3, og noe skyldtes mønstre
runden selv innførte. Kildekontrollen (§6.5) er beholdt. I runde 5 er feilene fra målingen av runde 4 rettet som hele mønstre, der tittelen og
innholdsprøven avgjør, og en «forsiktig kobling» tar ut poster der mønsteret er usikkert og juristagentene i runde 4 var uenige eller usikre.
Rettingene etter målingen av runde 4 (plan, bygg og matrikkel; servering og salg i alkoholforskrifter; feieforskrift med gebyrkapittel) er med.

**Typespørsmålet** (`presisjon/typesporsmal-r5.json`). To nye juristagenter avgjorde hver for seg ut fra opplæringslova § 4-5, eigedomsskattelova
§§ 8 A-3, 10, 20 og 29 og forvaltningsloven § 2 (korpuset) og åpne kilder, aldri lovdata.no. Begge var enige: kommunens vedtekter for SFO er
forskriften § 4-5 sjette ledd krever («Kommunen gir forskrift om skolefritidsordninga»), også eldre vedtekter etter 1998-loven § 13-7 (Prop. 57 L
(2022–2023) kap. 38), så `lokal_forskrift` (en privat SFO gir egne vilkår). Eiendomsskattevedtekter (nemnder og saksgang) er ikke forskrift etter
forvaltningsloven § 2 første ledd bokstav c, så `egne_vilkar` på `eskatt-klage`; begge mener § 10 ikke er treffende hjemmel for vedtektene.
Om en eiendomsskatteregel med «forskrift» i tittelen er forskrift, var de uenige, så de postene kobles ikke.

| Mønster | Poster | Avvik | Retting |
|---|---|---|---|
| R01 eiendomsskattevedtekter | 37 | 37 | `egne_vilkar` (typespørsmålet), ikke `lokal_forskrift` som i runde 4 |
| R02 kommunens SFO-vedtekter | 33 | 33 | `lokal_forskrift` (typespørsmålet), ikke `egne_vilkar` |
| R03 samleregulativ for vann, avløp og slam | 4 | 4 | Både `va-tilknytning` og `avl-slam`; tittelen avgjør når den nevner flere tjenester enn hjemmelen treffer |
| F01 gebyrregulativ uten satser (ingen kronebeløp, under 300 ord) | 14 | – | Ikke koblet |
| F02 gjelder først fra 2027 | 10 | – | Ikke koblet (ikke i kraft på kontrolldatoen) |
| F03 gebyrside med under 30 ord | 5 | – | Ikke koblet |
| F04 samleregulativ som også gjelder kulturskole eller barnehage (ingen master med lokal pris) | 4 | – | Ikke koblet; uklarhet |
| F05 «forskrift for vann og avløp» uten mer i tittelen | 3 | – | Ikke koblet (ren gebyrforskrift eller regulering, avgjøres ikke av tittelen) |
| F06 eiendomsskatt med «forskrift» i tittelen | 2 | – | Ikke koblet (agentene uenige) |
| F07 «feieforskrift» uten mer i tittelen | 1 | – | Ikke koblet |
| F08 oversettelse | 1 | – | Ikke koblet |
| F09 alkoholpolitisk plan fra forrige bevillingsperiode | 1 | – | Ikke koblet |

I alt er 117 poster endret mot fila etter rettingene i runde 4, og 41 er tatt ut av koblingen (ikke slettet). Etter runde 5: 1 269 poster
koblet, 1 745 avvik (885 egenbetaling, 488 lokal forskrift, 370 egne vilkår, 2 annet), 309 kommuner.

«Sikker» følger nå den siste målingen: en post er kandidat (`sikker_kandidat`) når den er i kriteriet som ble målt sikkert i runde 2 (lokal
forskrift med Lovdata-id fra kommunens egen lenke), og den står som sikker bare når delmengden holder terskelen i den siste målingen
(`lag_avvik.py`, `MALING_R5`).

**Målingen** (`presisjon/lag_utvalg_lokale_r5.py`, `utvalg-lokale-r5.json`, `mal_lokale_r5.py`, `maling-lokale-r5.json`, svarene i
`svar-lokale-r5-*.json`). Nye frø ble skrevet inn og pushet før trekningen (e838fff2; etter rebase c648ccf5): alle koblede (frø 20270121, 60 av 980) og kandidatene for
sikker (frø 20270122, 60 av 110). Postene i gjennomgangen av runde 4 og i målingene av runde 3 og 4 var tatt ut. Fire nye juristagenter som ikke
så rettingene eller tidligere målinger, mot kommunens egen side eller den lagrede teksten, aldri lovdata.no, referansedato 2026-12-26. Riktig
når begge sier riktig; usikker teller som feil; Wilson regnet eksakt.

| Delmengde | Reell regel | Kobling | Begge | Wilson 95 % | Terskel |
|---|---|---|---|---|---|
| Sikre (kandidatene) | 58/60 | 59/60 | **57/60 = 0,95** | 0,86–0,98 | holder |
| Alle koblede | 51/60 | 45/60 | **43/60 = 0,72** | 0,59–0,81 | holder ikke |

De 254 kandidatene står derfor som sikre (383 avvik, 148 kommuner; 91 gebyrforskrifter som lokal pris og 163 lokale forskrifter og regler).
Alle de andre står som «mulig lokal regel». Agentene var enige på alle kortene blant de sikre og på 59 av 60 i helheten.

Ikke riktig blant de sikre (3): to lenker på kommunens side som peker til en annen kommunes forskrift (Stad: en malside som nevner «Engeviken
kommune»; Lærdal: Aurlands minstearealforskrift under overskriften Aurland) og en fartsforskrift for sjøen koblet til tillatelse til tiltak i sjø.
Ikke riktig i helheten (17): samleregulativ der kilden også har satser for en tjeneste som ikke er koblet (utslipp, slam, seksjonering, deling, VA
og feiing; 8), vedtekter for to private stiftelsesbarnehager, et budsjettdokument, et forslag til forskrift, en gebyrforskrift som trer i kraft i
2027, utløpte takseringsretningslinjer fra 2007, et statlig dokument, et ordensreglement etter den gamle opplæringsloven og SFO-vedtekter der
agentene var usikre på typen fordi dokumentet ikke kaller seg forskrift. Ingenting er rettet etter målingen. Hjemmelen er ikke sikker; agentene
påpeker at VA-forskrifter gitt etter 1. januar 2026 har hjemmel i ny vass- og avløpsanleggslov § 4, ikke § 3.

**Kjøringen i testkopien** (`regelide_test`, pg_dump av den delte basen 2027-01-02 med 2 096 gjeldende og 1 376 historiske avvik fra
kilden, API på 5397 uten KI; `kommune-mastere/kjoring-testkopi/lokale-regler-r5/`), bare avvikskallet med fila fra runde 5:
`POST /api/kommunetjenester/avvik?fil=lokale-regler.json` som tørrkjøring og med `skriv=true` ga likt: 1 745 poster, 392 nye, 442
oppdaterte, 911 uendrede, 744 historiske og 273 nye instanser, ingen hull og 0 ikke importert. Kontrollkjøringen: 1 745 uendrede, 0 nye, 0
oppdaterte, 0 historiske. I basen etterpå: 1 745 gjeldende avvik fra kilden (885 egenbetaling, 488 lokal forskrift, 370 egne vilkår, 2 annet;
383 med «målt sikker etter») og 2 119 historiske. Kopien ble laget først da en annen agents kopi var borte (ventet i 20 minutter), og ble slettet
etter omtrent ti minutter. `kommune-mastere.json` er endret bare i uklarhetslista, så mastere- og instanskallet trengs ikke.

## 7. Presisjonen

To juristagenter per utvalg, uten tilgang til juristrundens filer. Riktig = begge sier riktig; usikker teller som feil. Utvalgene og
svarene ligger i `kommune-mastere/presisjon/` (`lag_utvalg.py`, `mal.py`, `maling.json`).

| Mål | Utvalg (frø) | Riktige | Presisjon (Wilson 95 %) |
|---|---|---|---|
| Hjemmel, før hjemmelsrunden | 60 av 166 lovpålagte (20261225) | 42 | 0,70 (0,57–0,80) |
| Hjemmel, etter hjemmelsrunden | 60 av alle 177 (20261227), to nye agenter | 58 | 0,97 (0,89–0,99) |
| Variasjonsnivå, før nivårunden | 60 av 166 lovpålagte (20261225) | 49 | 0,82 (0,70–0,89) |
| Formål og resultat, før nivårunden | samme | 54 | 0,90 (0,80–0,95) |
| Variasjonsnivå, etter nivårunden | 60 av alle 177 (20261229), to nye agenter | 51 | 0,85 (0,74–0,92) |
| Formål og resultat, etter nivårunden | samme | 56 | 0,93 (0,84–0,97) |
| Variasjonsnivå, etter nivårunde 2 | 60 av alle 177 (20261241), to nye agenter | 57 | **0,95 (0,86–0,98)** |
| Skjema til master | 60 av 11 092 tildelte (20261226) | 51 | 0,85 (0,74–0,92) |
| Skjema til master, etter skjemarunden | 120 av 10 181 tildelte (20261230), to nye agenter | 115 | 0,96 (0,91–0,98) |

Ingen holdt terskelen (0,9 og nedre grense 0,8) i den første målingen. 18 feil som begge agentene var enige om, er rettet etter målingen
(`rettet_etter_maling`); tallene for nivå og formål er fra før rettingen.

[ENDRET, hjemmelsrunden 2026-12-24] Hjemmelen er målt på nytt etter hjemmelsrunden (§4) av to nye juristagenter som ikke hadde sett
rettingsrunden, `rettelser.json` eller de tidligere målingene; de fikk bare navn, formål, resultat og hjemmel, og korpuset
(`presisjon/lag_utvalg_hjemmel.py`, `svar-hjemmel-a1.json`, `svar-hjemmel-a2.json`, `maling-hjemmel.json`). A1 sa riktig på 59, A2 på 58;
begge riktig på 58 (ikke riktig: tilskudd til etablering og tilpasning, og oljeholdig avløpsvann). Den holder terskelen, så hjemmelen står
som sikker per master (`maling.hjemmel.status`, og en merknad i basen), unntatt de fire med `hjemmel_usikker`. 14 av de 60 var rettet i
runden. Variasjonsnivå, formål og resultat og skjemakoblingen holder fortsatt ikke terskelen og publiseres som usikre; skjemakoblingen blir
forslag. Reglene `kommunemaster-hjemmel`, `kommunemaster-liste` (nå nivået, 49/60, den svakeste dimensjonen), `kommunemaster-skjemakobling`
og `kommunemaster-lokale-forskrifter` står i `data/fasit/presisjon.json` og `data/fasit/PRESISJON.md`.

[Ny, nivårunden 2026-12-25] Variasjonsnivået og formål og resultat er målt på nytt etter nivårunden (§4) av to nye juristagenter som ikke
hadde sett nivårunden, `rettelser.json` eller de tidligere målingene. De fikk navn, hjemmel, nivå med hjemmel for lokal forskrift og lokalt
skjønn, formål og resultat, definisjonene og korpuset (`presisjon/lag_utvalg_niva.py`, `mal_nivarunden.py`, `svar-niva-c1.json`,
`svar-niva-c2.json`, `maling-niva.json`). 36 av de 60 var rettet i runden.
- **Formål og resultat:** C1 56, C2 57, begge 56 av 60, 0,93 (0,84–0,97). Holder terskelen, så formål og resultat står som sikre per master
  (`maling.formal_resultat.status`, og en merknad i basen), unntatt fire som er rettet etter målingen og ikke målt på nytt (konsesjon,
  skogfond, vernskog og klage på helseskadelige miljøforhold; `etter_nivamaling`).
- **Variasjonsnivå:** C1 53, C2 51, begge 51 av 60, 0,85 (0,74–0,92). Holder ikke terskelen og står som usikkert. Rettet etter målingen
  (begge eller én feil, og samme mekanisme som andre mastere): skadefelling og brannfarlige forhold til lokalt skjønn («kan»-vedtak og
  tilsyn prioritert etter risiko), og BPA og helse- og omsorgstjenester til internerte og innsatte til lokalt skjønn som de andre tjenestene
  etter helse- og omsorgstjenesteloven. Ikke rettet: ulovlighetsoppfølging og skoleplass (bindende nivå, på uklarhetslista), vernskog
  (forskriftene er ikke i korpuset), barnehagens driftsgodkjenning og tiltak i sjø (én agent usikker, på uklarhetslista). Et nytt
  utvalg må til før nivået kan kalles sikkert.

Reglene `kommunemaster-niva` og `kommunemaster-formal-resultat` er nye; `kommunemaster-liste` er nivået, 51/60, som fortsatt er den
svakeste dimensjonen. [ENDRET, nivårunde 2 2026-12-25] `kommunemaster-niva` er nå 57/60 (0,95); `kommunemaster-liste` er formål og resultat,
56/60 (0,93), som nå er den svakeste dimensjonen, og alle tre holder terskelen.

[Ny, nivårunde 2 2026-12-25] Variasjonsnivået er målt på nytt etter rettingsrunden i nivårunde 2 (§4): et enkelt tilfeldig utvalg på 60 av
alle 177 mastere med nytt frø 20261241, valgt før trekningen (`presisjon/lag_utvalg_niva2.py`, `utvalg-niva2.json`). To nye juristagenter (D1,
D2) som ikke hadde sett rettingsrunden, `rettelser.json`, merknadene eller tidligere målinger, fikk utvalget (nivå, hjemmel for lokal forskrift,
lokalt skjønn, betinget, styres av lokal plan og lokal pris, med navn, hjemmel, formål og resultat som kontekst), definisjonene (uendret fra
nivårunden), korpuset og åpne kilder, ikke lovdata.no (`svar-niva2-d1.json`, `svar-niva2-d2.json`, `mal_nivarunde2.py`, `maling-niva2.json`).
19 av de 60 var rettet i runden. D1 sa riktig på 57, D2 på 58; begge riktig på **57 av 60, 0,95 (Wilson 95 % 0,86–0,98)**. Den holder
terskelen, så nivået står som sikkert per master (`maling.niva.status`, og en merknad i basen). Unntak: de tre som ikke var riktige i utvalget,
står som usikre (`lag_kommune_mastere.py`): gratis kjernetid (begge feil: hjemmelen gjelder pris; bindende, §9), skolehelsetjenesten (begge feil:
omfanget innenfor «nødvendige» tjenester er skjønn; rettet etter målingen og ikke målt på nytt) og valg (D1 feil: søndagsvalg og lengre
åpningstid etter valgloven § 9-1 fjerde og femte ledd; D2 organisering; ikke endret). Ingen delmengde er valgt etter svarene. De to
grensetilfellene begge nevnte (melding om brannfarlige forhold og barnehagens driftsgodkjenning) står på uklarhetslista.

[Ny, nivårunde 2 2026-12-25] De fire hjemlene som ikke kan kontrolleres i korpuset, er målt mot åpne kilder av to juristagenter (H1, H2;
`svar-hjemmel4-h1.json`, `svar-hjemmel4-h2.json`, `maling-hjemmel4.json`). Begge sa riktig om oljeholdig avløpsvann (Miljødirektoratets
kommentarer til forurensningsforskriften kap. 15) og regionale miljøtilskudd (Landbruksdirektoratets rundskriv 2026/23 kap. 8); de står nå
som sikre (`hjemmel_kontrollert_apne_kilder`). Begge sa feil om tilskudd til etablering og tilpasning (ordningen ble lagt til kommunene fra
2020 og står i bustøttelova § 14 og § 15, som er i korpuset) og vernskog (meldeplikten og kommunens oppgave kommer fra statsforvalterens
regionale vernskogforskrift); begge er rettet og står som usikre til de er målt på nytt. Fire elementer gir ingen presisjon for lista.

[Ny, måling 5 2026-12-26] **Kontrollmåling 5 av de rettede masterne.** De seks kommunemasterne som sto som usikre fordi en dimensjon var
rettet etter en måling og ikke målt på nytt (`etter_niva2`: skolehelsetjenesten; hjemmelen rettet mot åpne kilder: tilskudd til etablering og
tilpasning og vernskog; `etter_nivamaling` for formål og resultat: klage på helseskadelige miljøforhold, konsesjon, skogfond og vernskog), ble
vurdert av to nye juristagenter (J1, J2) sammen med masterne hos fylkeskommunene og statsforvalterne (docs/42 §7). De vurderte alle tre
dimensjonene uten å vite hvilken som var rettet, mot korpuset og åpne kilder (Husbanken, Landbruksdirektoratet, kommunenes sider, aldri
lovdata.no). Ikke tilfeldig, så ingen presisjon for regelen; bare status per master (`presisjon/lag_utvalg_kontroll5.py`,
`utvalg-kontroll5.json`, `svar-kontroll5-j1.json`, `svar-kontroll5-j2.json`, `mal_kontroll5.py`, `maling-kontroll5.json`).
- **Bekreftet (begge riktig), nå sikre:** hjemmelen for tilskudd til etablering og tilpasning (bustøttelova § 14 og § 15; ikke lenger
  `hjemmel_usikker`), nivået for skolehelsetjenesten (lokalt skjønn) og formål og resultat for konsesjon og skogfond. 4 av 7 rettede
  dimensjoner.
- **Ikke bekreftet:** hjemmelen for vernskog (J1 usikker: kommunens oppgave står i den regionale vernskogforskriften, som ikke er i
  korpuset, og Landbruksdirektoratet sier at statsforvalteren i utgangspunktet behandler meldingene; J2 riktig ut fra kommunenes sider). Står
  fortsatt med `hjemmel_usikker`. Formålet for vernskog (J2: manglet § 12 første ledd andre punktum) og for klage på helseskadelige
  miljøforhold (begge: beskrev kommunens aktivitet, ikke formålet i folkehelseloven § 1 andre ledd og § 8) er rettet.
- **Nye feil i dimensjoner som sto som sikre** (begge feil): formål og målgruppe for tilskudd til etablering og tilpasning (§ 15 gjelder også
  eldre og er ikke avgrenset til vanskeligstilte), formålet for skolehelsetjenesten (forskriftens § 1: også forebygging, utjevning og vold,
  overgrep og omsorgssvikt) og hjemmelen for konsesjon (tildelingen til kommunen i forskrift 8. desember 2003 nr. 1479 § 1 første ledd og
  konsesjonsloven § 9 første ledd og § 11 manglet). Teksten om lokalt skjønn for tilskuddet («innenfor rammen fra Husbanken») var utdatert
  etter begge; den er rettet, og nivået står derfor også som usikkert.
- Rettingene står i `rettelser.json` med `etter_kontroll5` og en merknad, og dimensjonene er usikre til de er målt på nytt. Samme mønster som
  for konsesjon kan gjelde jordlova-masterne (driveplikt, deling og omdisponering), der tildelingen til kommunen bare står som
  `myndighetskilde = delegert_statlig` og ikke i hjemmelteksten; de er ikke målt i kontrollmålingen og står på uklarhetslista (§9).

[Ny, 2026-12-26] **Jordlova-runden.** Alle kommunemastere og alle mastere hos fylkeskommunene og statsforvalterne med
`myndighetskilde = delegert_statlig` er gått gjennom for å se om tildelingen står i hjemmelen.
- Jordlova sier at «departementet» avgjør. Forskrift 8. desember 2003 nr. 1479 § 1 første ledd (i korpuset, gitt med hjemmel i jordlova § 3
  første ledd) sier at kommunen avgjør saker etter jordlova § 8 andre og tredje ledd, § 8a, § 9 andre og femte ledd og § 12 første ledd.
  Rundskriv M-2/2021 fra Landbruks- og matdepartementet (regjeringen.no) beskriver kommunens behandling av driveplikt, omdisponering og
  deling. Tildelingen står nå i hjemmelen for **driveplikt** (§ 8a), **deling** (§ 12) og **omdisponering** (§ 9), slik den allerede gjorde
  for konsesjon. For deling avgjør statsforvalteren hvis saken gjelder en driftsenhet (forskriften § 3 nr. 4); det står som merknad.
- **Landbruksveg** og **skogfond** fikk `myndighetskilde = forskrift_tillagt`: forskriftene legger oppgaven direkte til kommunen, uten et
  delegeringsvedtak. Juristrunden 2026-12-24 hadde sagt det samme.
- Hos fylkeskommunene og statsforvalterne sto delegeringen allerede i hjemmelen for alle (`fk:kml-dispensasjon` og åtte statsforvaltermastere).
- `delegert_statlig` for lovpålagte kommunemastere gikk fra 7 til 2 (konsesjon og deling); de andre ble kompetanse eller forskrift_tillagt.

[Ny, 2026-12-26] **Kontrollmåling 6.** De ti kommunemasterne som var rettet etter kontrollmåling 5 eller i jordlova-runden (tilskudd til
etablering og tilpasning, skolehelsetjenesten, klage på helseskadelige miljøforhold, driveplikt, deling, omdisponering, konsesjon,
landbruksveg, vernskog og skogfond), ble vurdert av to nye juristagenter (K1, K2) på alle tre dimensjonene, sammen med sju mastere hos
fylkeskommunene og statsforvalterne (docs/42 §7). De visste ikke hva som var rettet. Ikke tilfeldig, så ingen presisjon for regelen; bare
status per master (`presisjon/lag_utvalg_kontroll6.py`, `utvalg-kontroll6.json`, `svar-kontroll6-k1.json`, `svar-kontroll6-k2.json`,
`mal_kontroll6.py`, `maling-kontroll6.json`; `lag_kommune_mastere.py` → `kontroll6`).
- **Bekreftet (begge riktig), nå sikre:** 8 av 12 rettede dimensjoner. Nivå og formål for tilskudd til etablering og tilpasning, formålet for
  skolehelsetjenesten, klage på helseskadelige miljøforhold og vernskog, og hjemmelen for deling, landbruksveg og skogfond. Nivået var riktig
  for alle ti.
- **Ikke bekreftet:**
  - **Driveplikt og omdisponering:** begge sa at tildelingen er riktig, men at pliktarten er kompetanse. § 8a og § 9 andre ledd sier «kan»,
    uten rettskrav (M-2/2021). Rettet til kompetanse.
  - **Konsesjon:** begge sa at § 9 a første ledd (priskontroll) og § 10 (nedsatt konsesjonsgrense) manglet, og at forskrift om
    konsesjonsfrihet § 4 ikke bærer avgjørelsen. Rettet.
  - **Vernskog:** begge sa at myndighetskilden skal være `forskrift_tillagt`, fordi det er den regionale vernskogforskriften som legger
    oppgaven til kommunen. Rettet, og § 12 tredje ledd er lagt til. Hjemmelen er fortsatt usikker, fordi forskriftene ikke er i korpuset.
- **Nye feil i dimensjoner som sto som sikre:**
  - Begge sa feil om hjemmelen for skolehelsetjenesten (forskriften uten paragraf; nå § 3 første ledd nr. 2, § 5 og § 6) og om formålet for
    landbruksveg og omdisponering (for snevert). Målgruppen for omdisponering er utvidet til andre med rett til å disponere arealet.
  - Én av dem sa feil om formålet for driveplikt (beskrev plikten, ikke fritaket) og for deling (bruksstrukturen og leie over 10 år
    manglet), og om hjemmelen for klage på helseskadelige miljøforhold (forskriften uten paragraf; nå § 4 andre og tredje ledd, § 7 og § 9).
- Rettingene står i `rettelser.json` med `etter_kontroll6` og en merknad. Dimensjonene er usikre til de er målt på nytt. Navnet på forskriften
  om helsestasjons- og skolehelsetjenesten er lagt til i `slaa_opp_lover.py`, og `forarbeid/lover.json` og `noder.json` er laget på nytt mot
  den delte basen (bare SELECT). Alle de nye paragrafene finnes som noder.

[Ny, skjemarunden 2026-12-24] Skjemakoblingen er målt på nytt etter skjemarunden (§4): et enkelt tilfeldig utvalg på 120 av alle
10 181 tildelte skjema (`presisjon/lag_utvalg_skjema2.py`, frø 20261230), trukket etter rettingene og før svarene, vurdert av to nye
juristagenter som ikke hadde sett skjemarunden, rettelsene eller de tidligere målingene (`svar-skjema2-c1.json`, `svar-skjema2-c2.json`,
`mal_skjema2.py`, `maling-skjema2.json`). C1 sa riktig på 119, C2 på 115; begge riktig på 115: 0,96 (Wilson 95 % 0,91–0,98). Den holder
terskelen, så `POST /api/kommunetjenester/instanser` lager instanser per kommune og master og kobler skjemaene, og ventende forslag fra
regelen settes til «Erstattet» (§5). Ikke riktig: to «registrering av vannmåler» og én vannmåler til (gebyr, ikke tilknytning), et
TT-skjema på fylkeskommunens domene og en plan for arbeidsvarsling. Ingen delmengde er valgt etter svarene; de kjente feilene står på
uklarhetslista og rettes i neste runde med ny måling.

## 8. Visningene

- **Appen** (docs/09 §68): oversikten for en kommunemaster har kortet «Kommunene» (variasjon, pris, myndighetskilde, merknader, instanser
  med skjema og avvik, og kommuner med ventende forslag). Aktørsiden for en kommune har kortet «Kommunens tjenester» med de lovpålagte
  og tilleggstjenestene.
- **Nettsiden** `nettside/kommunetjenester/` (`nettside/tools/eksporter-kommunetjenester.py`): telleren mot de ytre listene, presisjonen,
  masterne med variasjonsnivå og dekning, kommunevelgeren med skjema og mulige lokale regler, tilleggstypene og uklarhetene.
  [ENDRET, lokale regler runde 2 2026-12-25] Tellere for sikre lokale forskrifter, mulige lokale regler, IKS og kommuner med avvik; målingen
  per kriterium; kommunevelgeren viser avvikene med status, hjemmel med status og IKS med navn og organisasjonsnummer. Bare tittel, lenke,
  hjemmel og status, aldri dokumentteksten. [ENDRET, prosjekteierens avgjørelse 2026-12-25] IKS står ikke lenger ved en regel: kommunevelgeren
  har avsnittet «Interkommunale selskaper som kilde» (navn med lenke, organisasjonsnummer, antall dokumenter), og telleren er selskaper som
  kilde (§6.2).
  [ENDRET, lokale regler runde 3 2026-12-25] En sikker gebyrforskrift vises som «Lokal pris (gebyrforskrift), sikker», tellerne skiller
  sikre forskrifter og regler fra sikre gebyrforskrifter, tabellen viser målingen i runde 3 for begge delmengdene, og poster med navn på en
  privatperson eksporteres ikke (§6.4).
- [Ny, oppdraget 2027-01-02] **Stabile URI-er** ([docs/43](43-stabile-uri-mastertjenester.md)): hver master og tilleggstype har URI-en
  `https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>`, med side og JSON-LD (CPSV-AP-NO). Oversikten viser URI-en i hver rad, og
  tilleggstypene har ankeret `#m-<id>`. En URI gjenbrukes aldri.

## 9. Uklarheter

Uklarhetslista står i fasitfila (`uklarheter`) og på nettsiden. De viktigste:
- [Ny, måling 5 2026-12-26] Tildelingen til kommunen etter forskrift 8. desember 2003 nr. 1479 står nå i hjemmelen for konsesjon, men bare som
  `myndighetskilde` for jordlova-masterne (driveplikt, deling, omdisponering). Hjemmelen for vernskog er fortsatt usikker (J1 og J2 uenige, §7).
  [LØST, jordlova-runden 2026-12-26] Tildelingen står nå i hjemmelen for alle tre (§7). Åpent: hjemmelen for vernskog er fortsatt usikker,
  fordi de regionale vernskogforskriftene ikke er i korpuset. K1 kalte deling et grensetilfelle mellom plikt og kompetanse, men begge sa at
  plikt er riktig. Myndighetskilden for skadefelling er ikke vurdert på nytt, fordi den ikke er `delegert_statlig`.
- [Ny, lokale regler runde 5 2027-01-02] De sikre holder terskelen igjen (57/60, §6.6); helheten holder ikke (43/60). Åpne spørsmål: SFO-vedtekter
  som ikke kaller seg forskrift (typespørsmålet sier lokal forskrift, men måleagentene var usikre), samleregulativ med satser for flere tjenester
  enn tittelen nevner, kulturskole og foreldrebetaling i barnehage uten master med lokal pris, vedtekter for private stiftelsesbarnehager som
  kildekontrollen ikke fanger, lenker på kommunens side til en annen kommunes forskrift, hjemmelen for VA-forskrifter etter ny vass- og
  avløpsanleggslov (§ 4), og om masteren for eiendomsskatteklage skal ha hjemmel i § 8 A-3 og § 20 i stedet for § 10.
- [Ny, lokale regler runde 4 2027-01-01] Kildekontrollen tok 631 poster ut av koblingen (§6.5); de er ikke slettet og blir historiske ved
  importen. Verken de sikre (46/60) eller helheten (36/60) holder terskelen, så ingen post står som sikker. Åpne spørsmål: om SFO-vedtekter er
  forskrift (opplæringslova § 4-5; agentene uenige), om eiendomsskattevedtekter er forskrift (agentene uenige; skriptet gir lokal forskrift),
  om en «forskrift for vann og avløp» eller «feieforskrift» uten mer i tittelen er en ren gebyrforskrift, VA-regulativ med både tilknytning,
  årsgebyr og slam, lenkesider som bare lenker til én PDF (lenken følges ikke, så siden står uten selve regelen), datofeltet som noen steder er
  lovens dato, feil kommune der to kommuner har felles kontor (Lærdal og Årdal), og gebyrregulativ for 2027 som ikke er utløpt, men ikke
  gjaldt på kontrolldatoen. Rettingene etter målingen (§6.5) er ikke målt.
- [Ny, lokale regler runde 3 2026-12-25] Feilkoblingene fra nivårunde 2 er rettet (§6.4). Helheten holder ikke terskelen (0,70). Gjenstår:
  sider uten selve regelen, høringsutkast, utløpte versjoner, vedtekter for private barnehager, om en tømme- eller renovasjonsforskrift med
  gebyrkapittel er lokal forskrift eller lokal pris (agentene er uenige), og VA-gebyrsider uten tilknytningsgebyr. Uten master eller lokal pris:
  forbudssoner for fyrverkeri (bare et forslag funnet), gebyr for skjenking ved en enkelt anledning, foreldrebetaling i barnehage og forskrifter
  om bever og grågås. Biblioteket har tittelen fra lenketeksten; for Tjeldsunds skoleregler er datoen lovens, ikke forskriftens.
- Tallet 166 mot juristrundens 150–158 (§4). [ENDRET, kontrollmåling 6 2026-12-26] Nå 164, fordi to ble kompetanse.
- Målingen sier noe annet enn de bindende avgjørelsene for nivået på matrikkelsakene (arealoverføring, klarlegging) og forurenset grunn.
  Nivået følger avgjørelsen, med en merknad.
- PPT og ITO, og oljeholdig avløp og påslipp, er ikke slått sammen, etter juristens egen anbefaling.
- Fritak fra opplæringsplikten (`skole-fritak-opplaering`) består ikke test 1 i målingen, men er beholdt etter avgjørelse 8.
- Begge måleagentene sa at dispensasjon fra grunnbemanningen i barnehage ikke har hjemmel.
- [Ny, avgjørelsesrunden 2026-12-26] Fem uklarheter med `kilde: avgjørelsesrunden 2026-12-26`: de 37 skjemaforslagene (avgjort), klage på
  barnehageplass (avgjort), søskenmoderasjon (åpen; juristagentene uenige om t02), tilskudd ved etablering og utvidelse av private barnehager
  (åpen; hvilken master) og refusjon til private barnehager (åpen; ingen master for § 3f).
- Gravplassmyndigheten er normalt kirkelig fellesråd; gravskjemaene er ikke koblet.
- [Ny, prosjekteierens avgjørelse 2026-12-25] 222 instanser hadde bare IKS-avvik og blir stående uten gjeldende avvik og uten skjema etter
  importen (i alt 338 med de 116 fra før). De slettes ikke (importen sletter aldri), og visningen viser dem som instans uten avvik. Om de
  skal trekkes, er ikke avgjort.
- [ENDRET, lokale regler runde 2 2026-12-25] Lokale regler: Bærum har bare IKS-poster (botvern), IKS organisert som AS er ikke med,
  reglene fra IKS og hjemmelen lest fra dokumentet holder ikke terskelen, og gyldigheten er ikke kontrollert. Skrapeagentens domeneliste
  har valer.kommune.no på Våler i Innlandet; juristen fant at det er Våler i Østfold, og postene tas ut på domenet. Om en renovasjons- eller
  slamforskrift med gebyrkapittel er `lokal_forskrift` eller `egenbetaling`, vurderte agentene ulikt; skriptet bruker nå `lokal_forskrift`.
- [Ny, hjemmelsrunden 2026-12-24] Fire mastere har hjemmel som ikke kan kontrolleres i korpuset (oljeholdig avløpsvann, tilskudd til
  etablering og tilpasning, hogst i vernskog, regionale miljøtilskudd). Inkurien i barnehageloven om kommunens forskrift om pedagogisk
  bemanning kan ikke kontrolleres i korpuset. Om kommunens vedtak om eiendomsskatt er forskrift, er uklart.
- [Ny, skjemarunden 2026-12-24] Elleve uklarheter fra skjemarunden står i fasitfila med `kilde: skjemarunden`: VA-gebyr og vannmåler (kjent
  feil fra målingen), TT-ordningen (kjent feil), arbeidsvarsling, tilbud uten master (matombringing, trygghetsalarm, dag- og
  arbeidstilbud, salg av kommunale boliger og leie-til-eie, spørretime, forsøpling), melding om tiltak unntatt søknadsplikt, tilsyn og
  prøver, «norm om bemanning», motorferdsel i verneområder, samleskjema med flere mulige mål, vertskommune (fem skjema som gjelder flere kommuner, men bare gir
  instans hos kommunen som har skjemaet; ingen avvik har utfører ennå) og tre spørsmål om tilleggstypene.
- Hjemmelen i biblioteket over lokale forskrifter er utledet fra tittelen og er ikke sikker (6 av 31 bekreftet); for sykehjemsforskrifter
  er den sannsynligvis feil. Tre eldre lokale forskrifter i utvalget kan være erstattet.
- [Ny, nivårunden 2026-12-24; ENDRET, nivårunde 2 2026-12-25: de tre er nå avgjort etter lovteksten, se punktet om nivårunde 2] Tre bindende nivåer står mot lovteksten eller målingen, uendret til prosjekteieren avgjør: ulovlighetsoppfølging
  (hjemmelen for lokal forskrift er gebyrhjemmelen pbl. § 33-1, og begge måleagentene sa lokalt skjønn), forurenset grunn (bare en
  gebyrforskrift) og skoleplass (§ 2-6 er en «kan»-hjemmel for skolekretser; begge måleagentene usikre). Fra målingen står også barnehagens
  driftsgodkjenning og tiltak i sjø uendret (én agent usikker). Bibliotekreglementet (folkebibliotekloven § 4 tredje ledd) er ikke forskrift; vernskog er lik i hele
  landet etter runde 2, men forskriftene er ikke i korpuset.
- [Ny, nivårunde 2 2026-12-25] Nivårunde 2 (`kilde: nivårunde 2` i fasitfila): de tre særskilte nivåene (ulovlighetsoppfølging,
  forurenset grunn, skoleplass) er avgjort etter lovteksten, og grunnen står per punkt; prosjekteieren kan avvise endringene. Gratis kjernetid
  er bindende «mulig», men juristen og begge måleagentene mener lik (hjemmelen gjelder pris). Generell dispensasjonsadgang i badeanleggs- og
  frisørforskriften (kjøletårn er satt til skjønn, de andre står som lik). Lokale forskrifter uten hjemmel som gjelder tjenesten (tildeling av
  kommunal bolig og omsorgsbolig, korttidsopphold, feiing). Grensetilfeller satt med lav sikkerhet, og helsestasjon og svangerskapsomsorg som
  står som lik mens skolehelse er rettet til skjønn. Feilkoblinger i biblioteket over lokale regler (gebyrforskrifter koblet som forskrift,
  oljeholdig avløpsvann uten poster, parkeringsforskrift på fellingstillatelse m.fl.). Hjemmeltekster som bør utvides (skoleskyss,
  koordinator, svangerskap, ny fastlegeforskrift) og korpusspørsmål (hol. § 3-2 a tredje ledd i hakeparentes, pbrl. kap. 4 A, ny
  motorferdsellov uten ikrafttredelse).
- Funn utenfor nivå og formål: ambulerende skjenkebevilling er en kompetanse; rollen ved fyrverkeri; myndighetskilden for landbruksveg,
  skogfond og skadefelling; lokal pris mangler for voksenvaksiner og korttids- og langtidsopphold; renovasjon står under vann og avløp;
  snøscooterløyper kan være en egen master; parkeringsklage blander to ordninger.

## 10. Forurensningsforskriften i masterne (prosjekteierens avgjørelse 2027-01-02)

[Ny, 2027-01-02] Seks mastere viste bare til kapitler i forurensningsforskriften (FOR-2004-06-01-931), fordi forskriften bare var en
referanse i korpuset. Den ble importert fra Lovdatas åpne datasett i #626 (docs/40 §15). Fire av masterne er kommunemastere og to er
statsforvaltermastere (docs/42 §10). Alt står i `data/fasit/tjenester/forurensning-masterhjemmel/`.

**Slik er det avgjort.** To uavhengige juristagenter avgjorde hver master ut fra lovteksten i korpuset (bare SELECT) og åpne kilder, aldri
lovdata.no. Riktig krever at begge sier riktig; «usikker» teller som uenig. Seks mastere er hele populasjonen. Frø og utvalg ble committet før
svarene kom inn (`lag_utvalg.py`, `instruks.md`, `utvalg.json`, `nokkel.json`).
- **Runde 1** (frø `20270102:forurensning-masterhjemmel`, forslaget i `forslag.json`): 1 av 6 riktige. I de fem andre ville begge juristene legge
  til eller ta ut paragrafer (søknadsparagrafene § 12-4 og § 15-4, § 27-20 for forbrenningsanleggene, forbudene i § 22-3 og § 22-4, og
  virkeområdet § 1-2 ut). I fire av dem ga de samme liste.
- **Runde 2** (nytt frø `…:runde2`, `forslag-runde2.json`): der begge i runde 1 ga samme liste, ble den forslaget. For
  `sf:forurensning-tillatelse` ville den ene også ha § 22-5 (plassering av materiale); den er ikke med, fordi § 22-8 første ledd gjør
  statsforvalteren til myndighet bare for mudring og dumping. To nye juristagenter som ikke så runde 1, vurderte alle seks: **5 av 6, presisjon
  0,83, Wilson 95 % 0,44–0,97** (`mal.py`, `maling.json`, `presisjon.json` regelen `master-hjemmel-forurensningsforskriften`).
- [ENDRET, prosjekteierens avgjørelse 2027-01-02] Regelen er under terskelen. Terskelen gjelder regelen, ikke den enkelte masteren, også når
  hele populasjonen er vurdert (samme avgjørelse som for feillisten). De fem der begge sa riktig, har fått paragrafene
  (`rettet_i_forurensningsrunden`), men hjemmelen står derfor som **usikker (ikke målt sikker)**, med begge juristdommene i grunnen og i
  merknaden på masteren. Den kan bli sikker når samme regel holder terskelen på en større populasjon. Der juristene var uenige, beholder
  masteren kapittelet, og saken står på uklarhetslista.

| Master | Ny hjemmel i forurensningsforskriften | Runde 2 |
|---|---|---|
| `avl-utslipp` | § 12-2, § 12-3, § 12-4 og § 12-5 | riktig, riktig |
| `oljetank` | § 1-8, § 1-9 og § 1-10 | riktig, riktig |
| `forurenset-grunn` | § 2-6 og § 2-8 | riktig, riktig |
| `avl-oljeholdig` | uendret: «kap. 15 og § 15A-4» | usikker, riktig |
| `sf:melding-bransje` | § 24-11, § 26-8, § 27-4, § 27-20, § 28-7, § 29-11, § 30-11 og § 33-16 | riktig, riktig |
| `sf:forurensning-tillatelse` | § 14-3, § 14-4, § 22-3, § 22-4, § 22-7 og § 22-8 | riktig, riktig |

**Koden.** `slaa_opp_lover.py` slår opp forurensningsforskriften (ELI i korpuset), så hjemmeltekstene tolkes til paragrafer. `§ 15A-4` på
`avl-oljeholdig` er derfor nå en regelverksreferanse, mens kapittelhenvisningen står som hull. Hjemmeltekstene er rettet i `rettelser.json`,
og `lag_kommune_mastere.py` leser målingen (`forurensningsrunden`: status etter regelens terskel, grunnen med juristdommene og feltet
`forurensningsrunden` med svarene). Forarbeidets merknad «ligger i korpuset bare som metadata» er fjernet
(`merknad` kan nå overstyres i `rettelser.json`). Testen `KommunemasterTests.Forurensningsmasterne_har_de_malte_paragrafene` sjekker at
fasitfilene har nøyaktig de målte paragrafene og at målingen og fasitfilene ikke glir fra hverandre.

**Testkopien** (2027-01-02, pg_dump av den delte basen, API på 5394 uten KI; `forurensning-masterhjemmel/kjoring-testkopi/`). Kjørt på nytt
med en fersk kopi etter at hjemmelen ble satt som usikker; tallene er de samme, og merknaden i basen sier «ikke målt sikker». Kopien er slettet
med `DROP DATABASE … WITH (FORCE)` etterpå.
- `POST /api/kommunetjenester/mastere`: tørrkjøring og skriving 4 oppdaterte og 209 uendrede (354 regelverksreferanser); kontroll 0 nye,
  0 oppdaterte og 213 uendrede.
- `POST /api/gruppetjenester/statsforvalter/mastere`: 2 oppdaterte og 55 uendrede (204 regelverksreferanser), klageinstans 0 nye og 57 fantes,
  sentraliserte 0 nye; kontroll 0 nye, 0 oppdaterte og 57 uendrede.
- Fylkeskommunemasterne 65 uendrede; instanskallene for kommunene og statsforvalterne 0 nye instanser og 0 nye koblinger (11 503 og 296 fantes).
- I basen etterpå peker 24 regelverksreferanser på forurensningsforskriften: 4, 3, 2 og 1 for kommunemasterne og 8 og 6 for
  statsforvaltermasterne.

**Kallrekkefølgen mot den delte basen** (etter fletting, av koordinatoren; API mot `regelide`, hvert kall som tørrkjøring, `skriv=true` og
kontroll). Ingen migrasjon og ingen ny kantfil. Forurensningsforskriften må være importert (docs/40 §15, trinn 2), ellers blir de nye
paragrafene hull.
1. `POST /api/kommunetjenester/mastere`: ventet 4 oppdaterte (`avl-utslipp`, `avl-oljeholdig`, `oljetank`, `forurenset-grunn`), 209 uendrede,
   354 regelverksreferanser; kontroll 213 uendrede.
2. `POST /api/gruppetjenester/statsforvalter/mastere`: ventet 2 oppdaterte (`sf:melding-bransje`, `sf:forurensning-tillatelse`), 55 uendrede,
   204 regelverksreferanser; klageinstans 0 nye; sentraliserte 0 nye; kontroll 57 uendrede.
3. `POST /api/gruppetjenester/fylkeskommune/mastere`, `POST /api/kommunetjenester/instanser` og `…/statsforvalter/instanser` (bare
   tørrkjøring): ventet 65 uendrede, og 0 nye instanser og 0 nye koblinger. Trenger ikke skrives.
4. Nettsiden, i denne rekkefølgen: `python nettside/tools/eksporter-kommunetjenester.py`, `python nettside/tools/eksporter-gruppetjenester.py` og
   `python nettside/tools/eksporter-tjeneste-uri.py` (gjort i PR-en; URI-ene er uendret).

Tallene kan avvike hvis basen har endret seg.

**Uklarheter** (står på uklarhetslista i `kommune-mastere/rettelser.json`, og for statsforvalterne i `fsm-mastere/rettelser.json`
«uklarheter»). `avl-oljeholdig`: etter § 15A-1 andre ledd gjelder § 15A-4 ikke påslipp av oljeholdig avløpsvann fra virksomhet under kap. 15.
Spørsmålet er om masteren skal deles i oljeholdig avløpsvann (kap. 15) og påslipp fra virksomhet (kap. 15A, med § 15A-3), eller om § 15A-3 skal
med. Modellereren merket også at § 12-6 og § 15-6 gir kommunen hjemmel for lokal forskrift, mens masterne viser til forskrift om kommunens
myndighet § 7. Det er ikke endret her. Statsforvaltermasterne: se docs/42 §10.

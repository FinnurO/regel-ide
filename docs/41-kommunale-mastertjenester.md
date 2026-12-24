# 41. Kommunale mastertjenester: felles tjenester for alle kommunene, med lokale avvik

[Ny, oppdraget 2026-12-24] Status: bygget, ikke flettet. Alt er maskinelt foreslått og ingenting er godkjent av et menneske.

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
- **Tallene:** 166 lovpålagte, 11 kompetanser og 36 tilleggstyper. 40 kandidater er tatt ut (handling 10, dublett 4, statlig 1, uklarhet 2,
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

Resultat: 1 561 poster er koblet og gir 1 744 avvik; 2 320 er ikke koblet (for eksempel politivedtekter, reglement for folkevalgte og
gravplassvedtekter). Skriptet skriver `avvik/lokale-regler.json` (importfila) og `avvik/lokale-regler-oversikt.json` (alle postene, for
nettsiden).

**Presisjon:** skrapeagentens egen kontroll på 40 (frø 20261224) fant 32 reelle lokale regler (0,80), 34 riktige tjenesteområder og 11 av
15 riktige hjemler. Filteret ble etterpå strammet mot det samme utvalget, så det er ikke en uavhengig måling. Koblingen til master er ikke
målt. Alt står derfor som «mulig lokal regel». En avgrenset delmengde (kildetype forskrift med lokal Lovdata-id fra kommunens egen lenke)
kan kalles sikker bare etter en ny, uavhengig måling (fast frø, minst 50, juristagent med kilde-URL-en, uten å følge lenker til lovdata.no)
som holder 0,9 / 0,8. Den er ikke gjort.

## 7. Presisjonen

To juristagenter per utvalg, uten tilgang til juristrundens filer. Riktig = begge sier riktig; usikker teller som feil. Utvalgene og
svarene ligger i `kommune-mastere/presisjon/` (`lag_utvalg.py`, `mal.py`, `maling.json`).

| Mål | Utvalg (frø) | Riktige | Presisjon (Wilson 95 %) |
|---|---|---|---|
| Hjemmel | 60 av 166 lovpålagte (20261225) | 42 | 0,70 (0,57–0,80) |
| Variasjonsnivå | samme | 49 | 0,82 (0,70–0,89) |
| Formål og resultat | samme | 54 | 0,90 (0,80–0,95) |
| Skjema til master | 60 av 11 092 tildelte (20261226) | 51 | 0,85 (0,74–0,92) |

Ingen holder terskelen (0,9 og nedre grense 0,8). Alt publiseres som usikkert, og skjemakoblingen blir forslag. 18 feil som begge agentene
var enige om, er rettet etter målingen (`rettet_etter_maling`); tallene over er fra før rettingen. Reglene `kommunemaster-liste` og
`kommunemaster-skjemakobling` står i `data/fasit/presisjon.json` og `data/fasit/PRESISJON.md`.

## 8. Visningene

- **Appen** (docs/09 §68): oversikten for en kommunemaster har kortet «Kommunene» (variasjon, pris, myndighetskilde, merknader, instanser
  med skjema og avvik, og kommuner med ventende forslag). Aktørsiden for en kommune har kortet «Kommunens tjenester» med de lovpålagte
  og tilleggstjenestene.
- **Nettsiden** `nettside/kommunetjenester/` (`nettside/tools/eksporter-kommunetjenester.py`): telleren mot de ytre listene, presisjonen,
  masterne med variasjonsnivå og dekning, kommunevelgeren med skjema og mulige lokale regler, tilleggstypene og uklarhetene.

## 9. Uklarheter

Uklarhetslista står i fasitfila (`uklarheter`) og på nettsiden. De viktigste:
- Tallet 166 mot juristrundens 150–158 (§4).
- Målingen sier noe annet enn de bindende avgjørelsene for nivået på matrikkelsakene (arealoverføring, klarlegging) og forurenset grunn.
  Nivået følger avgjørelsen, med en merknad.
- PPT og ITO, og oljeholdig avløp og påslipp, er ikke slått sammen, etter juristens egen anbefaling.
- Fritak fra opplæringsplikten (`skole-fritak-opplaering`) består ikke test 1 i målingen, men er beholdt etter avgjørelse 8.
- Begge måleagentene sa at dispensasjon fra grunnbemanningen i barnehage ikke har hjemmel.
- Gravplassmyndigheten er normalt kirkelig fellesråd; gravskjemaene er ikke koblet.
- Lokale regler: 28 kommuner uten treff (JavaScript-sider), Bærum (403), Vadsø (SSL-feil), interkommunale selskaper ikke dekket, og
  gyldigheten er ikke kontrollert.

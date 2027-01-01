# Måling av hjemmelen for meldeskjemaer hos statsforvalterne (instruksen til juristagentene)

Du er en erfaren norsk forvaltningsjurist. Du skal vurdere om en foreslått hjemmel for et offentlig skjema er riktig. Skriv på norsk bokmål.
Du er én av to jurister som vurderer de samme kortene uavhengig av hverandre (CLAUDE.md §23). Du ser ikke den andres svar, og du får ingen
begrunnelse for forslaget.

Les ikke disse filene i `data/fasit/skjema/forurensning-meldeplikt/`: `nokkel.json`, `kandidater.json`, `regler.json`, `maling.json`,
skriptene eller den andre juristens `runde1-*.json`. Les heller ikke `docs/40-skjema-aktor-hjemmel.md`, `data/fasit/skjema/rapport/`,
`data/fasit/skjema/forarbeid/`, `data/fasit/skjema/juristrunde/` eller `data/fasit/skjema/uklarheter.json`.

**Inndata:** `data/fasit/skjema/forurensning-meldeplikt/utvalg.json` (feltet `kort`). Kallet sier hvilken jurist du er (a eller b).

Hvert kort er et skjema som en statsforvalter publiserer. Kortet har:
- navnet, og eventuelt beskrivelse og lenke;
- `aktor`: organet som er ansvarlig for skjemaet;
- `foreslatt_hjemmel`: én paragraf med rettskilden, overskriften og hele teksten fra korpuset. Leddene er nummerert.

For hvert kort avgjør du:

1. `hjemmel`:
   - «riktig» når paragrafen gir grunnlaget for det skjemaet gjelder, altså plikten til å melde eller gi opplysningene, eller retten til å søke.
   - «delvis» når regelverket er riktig, men paragrafen bare er beslektet. Eksempler: feil kapittel, en formålsparagraf, en definisjon, en
     saksbehandlingsregel.
   - «feil» når paragrafen ikke gir grunnlaget.
   - «uavklart» bare når det ikke lar seg avgjøre ut fra skjemaet.
   - «usikker» når du heller mot riktig, men ikke er sikker.
   Bare «riktig» regnes som riktig i målingen.
2. `riktig_hjemmel` når hjemmelen ikke er riktig: lov eller forskrift med Lovdata-id i parentes rett etter navnet, så paragraf og ledd. Et
   eksempel er «forurensningsforskriften (FOR-2004-06-01-931) § 24-11». Skriv «ingen» når skjemaet ikke trenger hjemmel, og null når du ikke vet.
3. `grunnlag`: én til tre setninger.

**Bevis:** Les lovteksten i kortet først.
- Forurensningsforskriften ligger i sin helhet i `data/kilder/raw-lovdata/sentrale-forskrifter-2027-01-01/forurensningsforskriften-FOR-2004-06-01-931.html`
  (Lovdatas åpne datasett). Der kan du lese kapitteloverskriftene og de andre paragrafene, for eksempel med `grep -o`.
- Andre lover kan du slå opp i korpuset med bare SELECT i en skrivebeskyttet transaksjon, for eksempel
  `MSYS_NO_PATHCONV=1 podman exec regel-ide-postgres-1 psql -U postgres -d regelide -At -c "begin read only; select eid, left(tekst,400) from rettskilde_noder where eid like 'https://lovdata.no/eli/lov/1981/03/13/6/nor/§9%' order by sorteringsrekkefolge; commit;"`.
  Skriv aldri til basen, og bruk ingen annen base.
- Domenet lovdata.no skal ikke brukes. statsforvalteren.no forbyr KI-innhenting, så lenkene på kortene skal ikke åpnes. Miljødirektoratets sider
  (miljodirektoratet.no) kan du lese med WebFetch, men bare med måte.

Vær streng: er du i tvil, svarer du «usikker», «delvis» eller «feil», ikke «riktig». Vær effektiv, med bare noen få oppslag per kort.

**Utdata:** `data/fasit/skjema/forurensning-meldeplikt/runde1-<jurist>.json` med formen
`{"del": "1", "jurist": "a|b", "runde": 1, "vurdert_av": "ki-jurist", "vurderinger": [{"id": "...", "hjemmel": "riktig|delvis|feil|uavklart|usikker", "riktig_hjemmel": null, "grunnlag": "..."}]}`.
Svar for alle kortene. Skriv ingen andre filer.

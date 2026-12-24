# Forarbeid for skjemakoblingen: aktør og hjemmel per kildetype

[Ny 2026-12-23, prosjekteierens oppdrag samme dag] Johann har bedt om at de høstede skjemaene (cirka 17 400, i `eksterne_kilder` og
`handlinger`) kobles til riktig aktør med lovhjemmel. Denne mappa er **forarbeidet**: filer som er lest ut av den delte basen `regelide` med
bare SELECT, og som en senere pipeline kan bruke som inndata. Ingenting her er skrevet til basen, og ingenting er godkjent. Alt er forslag
(CLAUDE.md §8: ingen gjettede verdier; et forslag har alltid et grunnlag).

Én undermappe per kildetype, med samme filnavn og format, slik at pipelinen kan lese dem likt:

| Undermappe | Kilde |
|---|---|
| `kommune_tjeneste/` | Kommunenes skjemakataloger (samletjenestene «Kommunale skjema — X») |
| `<kildetype>/` | Tilsvarende for `statsforvalter_tjeneste`, `fylkeskommune_dialogtjeneste`, `oppgaveregister_skjema`, `altinn_ressurs`, `altinn_skjemaoversikt` |

## Filene i hver undermappe

Alle filene er UTF-8, JSON med `ensure_ascii=False`. Lister som er store, skrives med én post per linje, slik at diffen blir lesbar. Hver fil
har et hode med `kildetype`, `generert` (dato), `skript` (stien til skriptet som lager fila) og `beskrivelse`.

**`eiere.json`** — hvilken aktør som eier hvert skjema.
- `aktorer`: oppslag `virksomhet_id → {navn, organisasjonsnummer, kommunenummer, forvaltningsniva}` for aktørene som brukes.
- `skjema`: én post per handling (skjema): `handling_id`, `ekstern_kilde_id`, `navn`, `url`, `plattform`, `aktor_id` (virksomhet_id eller
  `null`), `koblingsregel` og eventuelt `klynge_id`, `leverandor`, `ekstern_lenke_til` og `merknad`.
- `koblingsregel` er én av: `orgnr` (organisasjonsnummeret i kilden er aktørens), `kommunenummer`, `navn`, `domene` (vertsnavnet i
  URL-en, når orgnr peker feil), `etterfolger` (kilden peker på en nedlagt aktør, og etterfølgerkjeden er fulgt), `ingen`.
- `sammendrag`: antall skjema, antall koblet per `koblingsregel`, antall aktører med og uten skjema.

**`mangler-aktor.json`** — skjema som ikke fikk en sikker aktør, med `arsak` og eventuelt `forslag` (aktøren som trolig er riktig, med
grunnlag). Her står også kildeposter som ikke har noen handling, og aktører i katalogen som ikke har noen skjema, når det er relevant for
kildetypen.

**`lovreferanser.json`** — lovreferansene som står i selve kilden (felt i `raa_json`, eller i navnet), normalisert til ELI og eId:
`ekstern_kilde_id`, `tekst` (slik den står), `eli` (dokumentets ELI), `eid` (kortform, for eksempel `§12` eller `§12/ledd-1`, samme form som
`data/fasit/tjenester/*.json`), `node_eid` (full eId i `rettskilde_noder`), `i_korpus` (om noden finnes i korpuset) og `regel`.

**`klynger.json`** — skjemanavnene gruppert i klynger av samme skjematype på tvers av aktørene, rangert etter antall aktører. Hjemmelen
avgjøres én gang per klynge. Hver klynge har:
- `klynge_id` (stabil, for eksempel `k:skjenkebevilling-enkelt-anledning`), `navn` (normalisert), `rang`;
- `varianter` (de vanligste skjemanavnene med antall) og `antall_varianter`;
- `antall_skjema`, `antall_aktorer` (for kommunene: antall kommuner);
- `regel` (mønsteret som laget klyngen, eller `tokennokkel` for restklyngene);
- `myndighetsutovelse`: `ja` (skjemaet starter eller inngår i en sak der det offentlige utøver myndighet med hjemmel), `nei` (kontaktskjema,
  tips, påmelding, intern bruk, arbeidsgiverskjema, høringsinnspill og lignende), `uavklart`;
- `hjemmel`: liste med `{eli, eid, node_eid, tittel, i_korpus, rolle}`, der `rolle` er `hjemmel` (gir myndigheten eller retten) eller
  `kontekst` (relevant, men ikke grunnlaget for vedtaket);
- `hjemmel_kilde`: `monster` (ordliste/mønster skrevet for hånd), `ki`, `monster+ki` (begge linsene er enige) eller `ingen`;
- `grunnlag`: hvorfor forslaget er gitt, med begge linsene når de er uenige;
- `tillit`: `hoy` (begge linsene peker på samme paragraf, og noden finnes i korpuset), `middels` (bare mønsteret, eller samme lov men
  ulik paragraf), `lav` (bare KI-linsen, linsene er uenige om loven, eller noden mangler i korpuset), `null` (ingen hjemmel foreslått);
- `ki`: KI-linsens eget svar (myndighetsutøvelse, myndighet, lover, hjemler), også når det ikke er brukt i `hjemmel`.

`klynger.json` har også `uklart`: klyngene blant de største som juristen bør se på, med `hvorfor`.

KI-svarene lagres i `ki-svar.json` i samme mappe, med modell, instruks, tokens og kostnad, slik at skriptet kan kjøres på nytt uten nye kall.

**`README.md`** i undermappa — kilden, tallene, hva som er usikkert, og hvordan filene lages på nytt.

## Regler for skriptene

- Bare SELECT mot `regelide`, i en `begin read only`-transaksjon (mønsteret fra `data/fasit/strukturmodell/juristrunde-472/maling-5/inndata.py`).
- Ingen testkopi trengs (CLAUDE.md §25).
- Skriptet skal gi de samme filene ved en ny kjøring så lenge basen er den samme. KI kalles bare for klynger som mangler i `ki-svar.json`.
- Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24). Det er heller ikke Enhetsregisteret eller SSB; de kan bare brukes til å finne aktøren.

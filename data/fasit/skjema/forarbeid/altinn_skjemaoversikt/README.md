# Forarbeid: `altinn_skjemaoversikt`

Formatet følger `../README.md`. Filene lages av `data/fasit/skjema/forarbeid/lag_forarbeid_registre.py` med bare SELECT mot `regelide`.

## Kilden

Altinns skjemaoversikt (`info.altinn.no/skjemaoversikt`), skrapet. Eier: etatsslugen i `ekstern_id`, som slås opp på Altinns indeksside (navn og orgkode) og i `altinn-orgs.json` (orgnr). Lovreferanser: Lovdata-lenker i `lenker[]`, og fritekst i `tjeneste` og `seksjoner[].innhold` (datokoder, titler og korttitler).

## Tallene

- **Skjema:** 1401.
- **Eier koblet til en aktør:** 1320 (til en gjeldende aktør etter etterfølgerkjeden: 1320).
  Koblingsregler: orgnr 1214, navn 95, klasse 72, ingen 9, navneform 7, slug 4.
- **Eiere som ikke ble koblet:** 12 (81 skjema), se `mangler-aktor.json`.
- **Lovreferanser:** 1961, fordelt på nivå: ledd 44, paragraf 384, kapittel 171, dokument 1211, ikke_i_korpus 8, ikke_tolket 143.
  - Paragraf eller ledd: 428.
  - Bare kapittel eller dokument: 1382.
  - Ikke treff: 151.
  - Henvisninger på dokumentnivå med uløste deler: 20. Av dem har 6 et dokument uten struktur i korpuset (`Utkast`).
- **Skjema med minst én lovreferanse:** 720. Beste nivå per skjema: ledd 38, paragraf 248, kapittel 59, dokument 350, ikke_i_korpus 0, ikke_tolket 25.
- **Overlapp:** 995 par, 757 skjema. Per kilde: altinn_ressurs 535, oppgaveregister_skjema 430, statsforvalter_tjeneste 30. Per sikkerhet: hoy 930, middels 61, lav 4.

## Tillegg til det felles formatet

Disse feltene kommer i tillegg til feltene i `../README.md`:

- `eiere.json` → `skjema[]`:
  - `ekstern_id` og `handling_ider` (alle handlinger som peker på kilden);
  - `eier` (`organisasjonsnummer`, `navn`, `orgkode`, `slug`, `kildefelt`) slik kilden oppgir den;
  - `direkte_aktor_id` (før etterfølgerkjeden), `etterfolgerkjede` og `kandidater` (ved tvetydighet);
  - `koblingsregel_detalj`, for eksempel `orgnr+etterfolger`.
  - `aktor_id` er den gjeldende aktøren etter kjeden. Den er `null` hvis kjeden deler seg (fisjon).
- `koblingsregel` har også disse verdiene:
  - `navneform`: lik en navneform for aktøren, det vil si et `begreper`-oppslag med `virksomhet_referanse_id`;
  - `fdb_navn`: likt et navn i Forvaltningsdatabasen-referansene i `virksomhet_eksterne_referanser`;
  - `slug`: bare etatsslugen, når Altinn ikke lenger har navnet;
  - `tvetydig`;
  - `klasse`: «kommunene», «statsforvalteren», «politiet» og lignende;
  - `ikke_aktor`: Altinns testorganisasjon.
- `mangler-aktor.json`:
  - `eiere[]` er én post per manglende eier, med `enhetsregisteret`, `forvaltningsdatabasen` (med Sikts `sitering`) og `forslag`.
  - `forslag.type` er én av `trolig_eksisterende_aktor` (med `aktor_ider`), `del_av_eksisterende_aktor`, `ny_aktor_vurderes`, `klasse`, `ikke_aktor` og `uavklart`.
  - `skjema[]` er én post per skjema, med `arsak` og `forslag`.
- `lovreferanser.json` → `referanser[]`:
  - `referanse_id` binder sammen postene fra samme referanse;
  - `nivaa` er referansens beste nivå: `ledd`, `paragraf`, `kapittel`, `dokument`, `ikke_i_korpus` eller `ikke_tolket`;
  - `node_nivaa` er nivået til posten;
  - `uloste_deler` er deler av henvisningen som ikke ble bekreftet mot en node;
  - `kandidater` er ELI-ene når en tittel passet flere dokumenter;
  - `rettskilde_*` gir rettskildens id, tittel, status og om den har struktur.
  - `regel` er én av `datokode`, `lovdata_url`, `tittel`, `korttittel` og `…_tvetydig`/`…_ukjent`, eventuelt flere slått sammen med `+`.
- `overlapp.json` (ny fil): `par[]` sett fra denne kilden.
  - Feltene er `ekstern_id`, `tittel`, `annen_kildetype`, `annen_ekstern_id`, `annen_tittel`, `metoder` (`url`, `kode`, `tittel`), `nokler`, `samme_aktor`, `aktor_id`, `annen_aktor_id` og `sikkerhet`.
  - `sikkerhet` er `hoy` (url, kode og tittel, eller kode uten motstridende aktør), `middels` eller `lav`.
  - Lik tittel hos ulike aktører, eller lik tittel med ulike skjemakoder, regnes ikke som overlapp.

## Usikkert

- **Henvisningene:**
  - Henvisninger i fritekst tolkes bare for §, kapittel og ledd. Alt etter «jf.», «forordning», «direktiv» og «artikkel» hoppes over.
  - Et mål teller bare når noden finnes i dokumentet.
  - Lovdatas ankre `#KAPITTEL_n` er løpenumre, ikke kapittelnumre, og tolkes ikke.
- **Flere dokumenter med samme korttittel:** gjeldende versjon velges, så i kraft, så lov framfor forskrift. Står flere igjen, er referansen tvetydig.
- **Navnetreff i Enhetsregisteret og Forvaltningsdatabasen:** de er forslag. Identiteten avgjøres av vedtaket (CLAUDE.md §24), og Forvaltningsdatabasen er aldri hjemmel.
- **Eier er ikke det samme som myndighet:** eieren i kilden er den som eier skjemaet. Den er ikke nødvendigvis myndigheten etter loven (for eksempel Statsforvalterens fellestjenester eller vertskommunen for et interkommunalt samarbeid). Se `merknad`.

## Lage filene på nytt

`python -I data/fasit/skjema/forarbeid/lag_forarbeid_registre.py` (legg til `--uten-eksterne` for å hoppe over Altinn, Enhetsregisteret og Forvaltningsdatabasen). Appen må kjøre på port 5187 for oppslagene i Forvaltningsdatabasen.

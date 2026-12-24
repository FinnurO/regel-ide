# 40. Skjema til aktør og hjemmel

Oppdraget 2026-12-23: koble de høstede skjemaene (handlinger med ekstern kilde) til aktøren som er ansvarlig for dem og til hjemmelen i lov
eller forskrift, publisere de sikre koblingene, legge de usikre i en egen liste og samle det som er uklart. Rekkefølgen er
statsforvalter_tjeneste, fylkeskommune_dialogtjeneste, oppgaveregister_skjema, altinn_ressurs (med altinn_skjemaoversikt) og
kommune_tjeneste. Denne saken kjører de to første; de tre siste er nye kjøringer med samme kode og konfigurasjon (§8).

«Fylkesmennene» i oppdraget er tolket som fylkeskommunene (kilden fylkeskommune_dialogtjeneste), fordi fylkesmennene i dag er
statsforvalterne og allerede er første kilde. Tolkningen står på uklarhetslista (u01).

## 1. Datamodellen

Tabellen `skjemakoblinger` har én rad per handling, lag og nøkkel. `lag` er `aktor` eller `hjemmel`. Aktørlaget peker på en virksomhet
(`v:<id>`) eller på en klasse (`b:<id>`, for eksempel «kommunen» i et nasjonalt skjema). Hjemmellaget peker på en bestemmelse
(`r:<rettskilde>:<eId>`) eller sier `ingen` (utfallet `uten_lovhjemmel`). Hver rad har `sikkerhet` (sikker/usikker) med `grunn`, `art`
(vedtak, søknad, melding, tilskudd, klage, innsyn, intern, informasjon), `konfidens`, `regel`, `oppdagelses_kilde`, `proveniens` og
`godkjenning` = `maskinelt_foreslatt`. Unik nøkkel (handling, lag, nøkkel), så kjøringen er idempotent. En rad som et menneske har tatt
stilling til, endres aldri; en maskinell rad som ikke lenger foreslås, blir `foreldet`.

Aktøren som publiserer skjemaet (`tilbys_av` på handlingen) er utgangspunktet. Den ansvarlige kan være en annen: et nasjonalt skjema som
kommunen behandler, en søknad til statsforvalteren som fylkeskommunen publiserer. Myndigheten skal komme fra loven, ikke fra hvem som eier
eller drifter skjemaet.

## 2. Lagene

1. **Regellaget** (`data/fasit/skjema/skjemakobling.json`, `regler`, og `regler-jurist.json`): en regel treffer på kilde og navn
   (regulært uttrykk) og gir art, ansvarlig og hjemler med full eId. Reglene i `regler-jurist.json` er laget av
   `juristrunde/lag_regler.py` fra juristagentens svar: den første bestemmelsen juristagenten nevner, med lov eller forskrift identifisert
   ved navn, Lovdata-id eller «Forskrift <dato> nr. <nr>», og paragrafen og leddet funnet i korpuset. Svar som ikke kan tolkes sikkert
   (forskrift uten id, rettskilde som bare er en referanse, flere lover med samme navn), står i `juristrunde/uloste-regler.json`.
2. **Steg A (KI)**, tolv skjema per kall: art, ansvarlig (utgiveren, en annen virksomhet eller en klasse) og hjemmelforslag (lov,
   paragraf, ledd, Lovdata-id). Lovnavnet slås opp i lovregisteret (kortnavn og tittel på primærkilder med tekst, ikke rene endringsvedtak;
   ved flere: i kraft, lov før forskrift). En lov som bare er en referanse i korpuset, gir grunnen «bare en referanse i korpuset».
3. **Steg B (KI), kontroll mot lovteksten**, fem skjema per kall: forslaget med full tekst av paragrafen og leddene, søsterparagrafene,
   de ti paragrafene som ligner mest på skjemanavnet, og overskriftene i resten av loven. Svaret er hjemmel ja/delvis/nei, valgte eId-er,
   aktør ja/delegert/nei/usikker og paragrafer den vil se. **Steg B2** gir full tekst av de paragrafene og spør på nytt; svaret brukes hvis
   det er bedre.
4. **Klassifiseringen** (`SkjemaAktorHjemmelTjeneste.Klassifiser`) setter sikkerheten per lag etter terskelen (§4).

Alle KI-svar lagres i `data/fasit/skjema/ki-utdata/<kilde>/` med en innholdsnøkkel (promptversjon, navn, beskrivelse, lenke, utgiver,
eventuelle lovreferanser fra forarbeidet). En ny kjøring mot den delte basen kaller ikke KI så lenge nøkkelen finnes. Forbruket står i
`kall.json`.

Forarbeidet for kildene 3–5 (`data/fasit/skjema/forarbeid/<kildetype>/`) leses når det finnes: `eiere.json` (eieren fra registeret, også
der den avviker fra handlingen, som Herøy) og `lovreferanser.json` (referanser i korpuset går inn i steg A).

## 3. Kjøring

`POST /api/skjema/aktor-hjemmel?kilde=<kildetype>&skriv=false|true&kiKall=false|true&kiMaks=<n>&kiParallelle=<n>&utenResultater=` med
`X-Bruker-Id`. Uten `skriv=true` er det en tørrkjøring. Uten `kiKall=true` brukes bare lagrede svar; skjema uten svar blir usikre med
grunnen «ikke vurdert av KI». Rapporten har tallene per lag, per art og per grunn, og resultatet per skjema.

Nettsiden eksporteres med `python nettside/tools/eksporter-skjemakobling.py` fra rapportene i `data/fasit/skjema/rapport/`.

## 4. Terskelen

Målet er presisjon minst 0,9 med nedre Wilson-grense minst 0,8 i laget som publiseres som sikkert.

- **Aktøren** er sikker når den er utgiveren og kontrollen ikke sier at kompetansen ligger hos en annen (aktør «nei» teller bare når
  kontrollen også fant hjemmelen), og konfidensen i steg A er høy eller middels, eller kontrollen sier ja eller delegert. En annen aktør
  enn utgiveren må finnes i katalogen, kontrollen må si ja og konfidensen være høy.
- **Hjemmelen fra KI er aldri sikker.** Juristrunden (§5) fant 0,58 og 0,42, også for forslagene kontrollen hadde godkjent. Ingen
  delmengde (kontroll ja, høy konfidens, bestemte arter, «uten lovhjemmel» for interne skjema) nådde målet.
- **Hjemmelen fra regellaget er sikker** når bestemmelsen finnes i korpuset. Reglene fra juristrunden er juristagentens egne svar; de er
  ikke målt som presisjon (det ville vært å måle juristen mot seg selv), og det står i presisjonsregisteret.

Terskelen står i `terskel` i konfigurasjonen med beskrivelsen i klartekst, og vises på nettsiden.

## 5. Juristrunden

`juristrunde/lag_utvalg.py` trekker et stratifisert utvalg på 85 skjema per kilde med fast frø (45 med hjemmelen over den første
terskelen, 25 med aktøren sikker og hjemmelen usikker, 15 med aktøren usikker), med lovteksten fra korpuset. Juristagenten (runde 1, etter
CLAUDE.md §23 uten modellens begrunnelser) svarer per skjema: aktøren riktig/feil/uavklart med riktig aktør, og hjemmelen
riktig/delvis/feil/uavklart med riktig hjemmel. «Delvis» (riktig lov, feil paragraf eller ledd) teller som feil. `juristrunde/mal.py`
regner presisjonen per kilde og lag.

| Kilde | Aktør (sikre) | Hjemmel fra KI (beste forslag) |
|---|---|---|
| Statsforvalterne | 60/63 = 0,95 [0,87–0,98] | 26/45 = 0,58 [0,43–0,71] |
| Fylkeskommunene | 64/68 = 0,94 [0,86–0,98] | 19/45 = 0,42 [0,29–0,57] |

Målingene står i `data/fasit/presisjon.json` (`skjemakobling-<kilde>-aktor/-hjemmel`). Uenighetene som ikke er feil i modellen, men
spørsmål om hvordan noe skal modelleres, står i `data/fasit/skjema/uklarheter.json` med argumentene. Runde 2 (replikk) er ikke kjørt:
der juristagenten og modellen var uenige om hjemmelen, er juristens svar brukt som regel, og hjemmelen fra KI publiseres ikke som sikker.

## 6. Resultatet

| Kilde | Skjema | Koblet | Aktør sikker, hjemmel usikker | Aktør usikker |
|---|---|---|---|---|
| statsforvalter_tjeneste | 231 | 62 | 136 | 33 |
| fylkeskommune_dialogtjeneste | 655 | 78 | 434 | 143 |
| kommune_tjeneste (§9) | 15 256 | 6 875 | 8 361 | 20 |

Et skjema er her en unik ekstern kilde; samme skjema publisert av alle embetene er ett skjema med flere utgivere. KI-forbruket var
4,2 millioner tokens inn og 0,2 millioner ut, cirka 1,3 euro.

## 7. Kallrekkefølge mot den delte basen

1. Migreringen `Skjemakoblinger` (bare en ny tabell).
2. `POST /api/skjema/aktor-hjemmel?kilde=statsforvalter_tjeneste&skriv=true` (uten `kiKall`: svarene ligger i repoet).
3. `POST /api/skjema/aktor-hjemmel?kilde=fylkeskommune_dialogtjeneste&skriv=true`.
4. Det samme kallet en gang til per kilde skal gi null nye og null oppdaterte.

## 8. Kildene 3–5

Samme kall med `kiKall=true`. Anslaget er 0,3–1 euro per 1000 skjema med begge KI-stegene.

- **oppgaveregister_skjema** (903 skjema): eieren og lovreferansene fra forarbeidet; 143 referanser peker på rettskilder uten paragrafer
  (u17). Tolletaten finnes som to aktører, og myndigheten velges etter loven (u19).
- **altinn_ressurs og altinn_skjemaoversikt** (822 og 1 401 kilder): har ennå ingen handlinger; de må opprettes av importen først.
  683 skjema finnes i flere av kildene 3–4 og skal ikke publiseres to ganger. Ressurser eid av Statsforvaltarens fellestenester (53) får
  myndigheten fra loven (u16).
- **kommune_tjeneste** (15 256 skjema, 10 072 unike navn): klyngene i forarbeidet gjør at de 300 største dekker 90 prosent. Før kjøringen
  flyttes de 76 handlingene fra skjema.heroy.kommune.no til Herøy kommune i Møre og Romsdal (u18). De 405 skjemaene som lenker til en
  statlig tjeneste, har den statlige etaten som ansvarlig. Eksporten deles per aktør.

## 9. Kommunene (kilde 5)

[Ny, kilde 5, 2026-12-24] Kommunenes 15 256 skjema i 326 kommuner er koblet med regler, ikke med KI. Aktøren og klyngen kommer fra
forarbeidet (`data/fasit/skjema/forarbeid/kommune_tjeneste/`, #576), og hjemmelen er avgjort per klynge av juristagenten.

**Regelfil per kilde.** `SkjemakoblingKonfig.Les` leser også `data/fasit/skjema/<kilde>/regler.json`, med kildens konfigurasjon, aliasene
og reglene. En regel kan treffe på navn (som før), på klynge (`klynger`, fra `klynge_id` i forarbeidet) eller på handling (`handlinger`).
Den kan selv si at aktøren eller hjemmelen er usikker, med grunn (`aktor_sikkerhet`, `aktor_grunn`, `hjemmel_sikkerhet`, `hjemmel_grunn`),
og skille «uten lovhjemmel» fra «ikke avgjort» (`uten_lovhjemmel`). Kildespesifikk logikk ligger i egne filer; felles kode er bare utvidet.

**Regellaget** (`data/fasit/skjema/kommune_tjeneste/regler.json`, laget av `lag_regler.py`), i denne rekkefølgen:

1. Regler per handling: 34 eksterne lenker utenfor de 300 største klyngene, 5 skjema på en nabokommunes domene, og lenkene i de store
   klyngene der juristagenten har en annen ansvarlig enn kommunen (Husbanken for bostøtte, Kartverket for tinglysing, Skatteetaten,
   Mattilsynet, Miljødirektoratet, Bufdir, statsforvalteren). Hjemmelen for disse er usikker når den er klyngens.
2. Én regel per klynge blant de 300 største (90 prosent av skjemaene): juristagentens art, ansvarlig og hjemmel. 157 av 300 har sikker
   aktør og sikker hjemmel, 61 av dem uten lovhjemmel.
3. En restregel for de 1 448 klyngene hos én kommune: aktøren er kommunen, art «uavklart», hjemmelen ikke vurdert (k5-07).

**Lenker til statlige tjenester** (404 skjema): juristagenten fant at loven ofte legger saken til kommunen selv om skjemaet ligger hos
etaten (startlån, sosialhjelp, byggesak, landbruk). Da er kommunen ansvarlig; ellers etaten (k5-01).

**Juristrunden** (`juristrunde/`): runde 1 i sju deler (339 kort: 300 klynger, 34 eksterne lenker, 5 nabodomener), modellererens svar
(`svar.json`: aksepter, unntatt 23 kort der delene hadde svart ulikt), og runde 2 (`runde2.json`: 11 godtar, 12 presiserer, ingen
fastholder). Pbrl. § 2-1 a er omnummerert til § 2-1 fra 1. juni 2024, så sak #562 er ikke en kildefeil (k5-03).

**Presisjonen** (`presisjon/`, tre uavhengige juristagenter, 120 skjema, fast frø): aktøren 117/120 = 0,975 [0,93–0,99], hjemmelen
75/83 = 0,904 [0,82–0,95]. Begge er over målet. Feilene i hjemmelen samlet seg i to klynger (feiing og fyringsanlegg; høringssvar), som er
gjort usikre etterpå (`presisjon/innsnevring.json`).

**Resultatet** (kjørt mot testkopien 2026-12-24): 6 875 av 15 256 skjema er koblet (aktør og hjemmel sikre), 8 361 har sikker aktør
og usikker hjemmel, 20 har usikker aktør (gravplass, byggegrense mot riks- eller fylkesveg, vertskommuner). Art: 9 339
myndighetsutøvelse, 2 108 annet, 1 428 uavklart, 1 301 tilskudd, 1 005 intern, 75 informasjon. Ingen KI-kall (kostnad 0 euro; juristarbeidet
er gjort av agenter, og KI-linsen fra forarbeidet kostet 0,22 euro). Andre kjøring: 36 362 uendrede rader, null nye og null oppdaterte.
Utfallet per skjema i presisjonsutvalget, regnet ut fra regellaget, er det samme som i kjøringen, bortsett fra de seks kortene i de to
innsnevrede klyngene.

**Herøy** (u18): `POST /api/skjema/kommune-tjeneste/domeneretting` flytter de 76 handlingene fra skjema.heroy.kommune.no og
plassholdertjenesten «Kommunale skjema — HERØY KOMMUNE» fra Herøy i Nordland til Herøy i Møre og Romsdal, og bytter til kildepostene med
riktig organisasjonsnummer. Kallet er idempotent, har tørrkjøring og skriver proveniens. En ny import gjenskaper feilen (k5-08).

**Nettsiden**: `nettside/tools/eksporter-skjemakobling-kommune.py` kondenserer rapporten til `kommune_tjeneste/resultat.json` og skriver
`nettside/data/skjema/kommune_tjeneste/` (indeks og én fil per kommune). Siden har valg av kommune og klynge, og viser «Denne skjematypen hos
N kommuner, med hjemmel X».

**Kallrekkefølge mot den delte basen** (etter §7):

1. `POST /api/skjema/kommune-tjeneste/domeneretting` (tørrkjøring), så `?skriv=true`.
2. `POST /api/skjema/aktor-hjemmel?kilde=kommune_tjeneste&skriv=true` (uten `kiKall`).
3. Begge kallene en gang til skal gi null endringer.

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

**Modellen i oppdagelseskilden** ([Ny, kh-04, #611]). KI-rader har oppdagelseskilden `ki:<modell>:skjemakobling`. Modellen er den som laget
svaret, ikke den som er konfigurert når kjøringen går (`RegelIde:KiAgent:Modell`). Steg A, B og B2 lagrer derfor modellen med svaret i
`ki-utdata/<kilde>/` (feltet `modell`), og oppdagelseskilden lages av modellen i svaret fra steg A. Svar som ble laget før modellen ble lagret,
har ikke feltet. For dem beholder skrivingen oppdagelseskilden som står i basen. En ny rad fra et slikt svar får den konfigurerte modellen,
fordi det ikke finnes noen annen kilde for modellen. En ny kjøring uten `kiKall` gir dermed 0 oppdaterte rader, også når den konfigurerte modellen
er endret. Det låses av `SkjemakoblingModellproveniensTests`. Før rettingen ga en slik kjøring på testkopien 450 oppdaterte rader for
fylkeskommunene og 183 for statsforvalterne, uten at sikkerheten endret seg.

Nettsiden eksporteres med `python nettside/tools/eksporter-skjemakobling.py` fra rapportene i `data/fasit/skjema/rapport/`.

## 4. Terskelen

Målet er presisjon minst 0,9 med nedre Wilson-grense minst 0,8 i laget som publiseres som sikkert.

- **Aktøren** er sikker når den er utgiveren og kontrollen ikke sier at kompetansen ligger hos en annen (aktør «nei» teller bare når
  kontrollen også fant hjemmelen), og konfidensen i steg A er høy eller middels, eller kontrollen sier ja eller delegert. En annen aktør
  enn utgiveren må finnes i katalogen, kontrollen må si ja og konfidensen være høy.
- **Hjemmelen fra KI er aldri sikker.** Juristrunden (§5) fant 0,58 og 0,42, også for forslagene kontrollen hadde godkjent. Ingen
  delmengde (kontroll ja, høy konfidens, bestemte arter, «uten lovhjemmel» for interne skjema) nådde målet.
- **Hjemmelen fra regellaget er sikker** når bestemmelsen finnes i korpuset. Reglene fra juristrunden er juristagentens egne svar; de er
  ikke målt som presisjon (det ville vært å måle juristen mot seg selv), og det står i presisjonsregisteret. [Ny 2026-12-25] Det gjelder også
  mønsterreglene fra åpne kilder (§13), som er målt av to uavhengige juristagenter og bare tatt i bruk over terskelen.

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
| Oppgaveregisteret (§8.1) | 187/200 = 0,94 [0,89–0,96] | registerets hjemler 31/60 = 0,52 [0,39–0,64]; KI-valg av forskriftsbestemmelse blant dem, uavhengig målt, 37/45 = 0,82 [0,69–0,91] |

Målingene står i `data/fasit/presisjon.json` (`skjemakobling-<kilde>-aktor/-hjemmel`). Uenighetene som ikke er feil i modellen, men
spørsmål om hvordan noe skal modelleres, står i `data/fasit/skjema/uklarheter.json` med argumentene. Runde 2 (replikk) er ikke kjørt:
der juristagenten og modellen var uenige om hjemmelen, er juristens svar brukt som regel, og hjemmelen fra KI publiseres ikke som sikker.

## 6. Resultatet

| Kilde | Skjema | Koblet | Aktør sikker, hjemmel usikker | Aktør usikker |
|---|---|---|---|---|
| statsforvalter_tjeneste | 231 | 62 | 136 | 33 |
| fylkeskommune_dialogtjeneste | 655 | 78 | 434 | 143 |
| kommune_tjeneste (§9) | 15 256 | 6 875 | 8 361 | 20 |
| oppgaveregister_skjema | 903 (900 publisert) | 185 | 666 | 52 |

Et skjema er her en unik ekstern kilde; samme skjema publisert av alle embetene er ett skjema med flere utgivere. KI-forbruket var
4,2 millioner tokens inn og 0,2 millioner ut, cirka 1,3 euro.

## 7. Kallrekkefølge mot den delte basen

1. Migreringen `Skjemakoblinger` (bare en ny tabell).
2. `POST /api/skjema/aktor-hjemmel?kilde=statsforvalter_tjeneste&skriv=true` (uten `kiKall`: svarene ligger i repoet).
3. `POST /api/skjema/aktor-hjemmel?kilde=fylkeskommune_dialogtjeneste&skriv=true`.
4. Det samme kallet en gang til per kilde skal gi null nye og null oppdaterte.
5. Kilde 3: `POST /api/skjema/aktor-hjemmel?kilde=oppgaveregister_skjema&skriv=true` (uten `kiKall`), og det samme kallet en gang til
   (prøvd på en testkopi: 1 909 nye, så 0 nye, 0 oppdatert og 1 909 uendret).

## 8. Kildene 3–5

Samme kall med `kiKall=true`. Anslaget er 0,3–1 euro per 1000 skjema med begge KI-stegene.

- **oppgaveregister_skjema** (903 skjema): eieren og lovreferansene fra forarbeidet; 143 referanser peker på rettskilder uten paragrafer
  (u17). Tolletaten finnes som to aktører, og myndigheten velges etter loven (u19).
- **altinn_ressurs og altinn_skjemaoversikt** (822 og 1 401 kilder): handlingene lages av importen; se §10.
  683 skjema finnes i flere av kildene 3–4 og skal ikke publiseres to ganger. Ressurser eid av Statsforvaltarens fellestenester (53) får
  myndigheten fra loven (u16).
- **kommune_tjeneste** (15 256 skjema, 10 072 unike navn): klyngene i forarbeidet gjør at de 300 største dekker 90 prosent. Før kjøringen
  flyttes de 76 handlingene fra skjema.heroy.kommune.no til Herøy kommune i Møre og Romsdal (u18). De 405 skjemaene som lenker til en
  statlig tjeneste, har den statlige etaten som ansvarlig. Eksporten deles per aktør.

### 8.1 Oppgaveregisteret (kilde 3, kjørt 2026-12-24)

Alt som er særskilt for kilden, ligger i `data/fasit/skjema/oppgaveregister_skjema/`: `regler.json` (kildens konfigurasjon og reglene,
laget av `lag_regler.py`), `ki-steg.json` (KI-svarene per skjema), `juristrunde/`, `duplikater.json` (`lag_duplikater.py`) og
`uklarheter.json`. Felleskoden fikk fire små tillegg: `dokumentreferanser` i kildekonfigurasjonen (lovreferansene uten paragraf går til KI
som hint), `orgnr:<nummer>` som navn i regler (Tolletaten er to aktører med samme navn), et navn som slås opp til utgiveren selv er
utgiveren, og `hjemmel_sikkerhet`/`hjemmel_grunn` og `handlinger` i regler (samme felter som kilde 5).

Regellaget, før KI:

1. **Juristreglene** (185): juristens svar for hvert skjema i de to utvalgene, med riktig aktør og hjemmel.
2. **Registerreglene** (494): skjema der alle registerets henvisninger er løst og minst én er en paragraf i korpuset. Aktøren er eieren,
   unntatt der loven legger saken til en annen (Tolletaten etaten, Skattedirektoratet for valutaregisteret, kommunen, statsforvalteren,
   Arbeids- og velferdsdirektoratet). Hjemmelen er registerets liste (høyst tre), og den er **usikker**: juristen fant den riktig i 31 av
   60. I 97 regler sa KI-kontrollen ja og valgte en forskriftsbestemmelse blant registerets egne. Da er KI-valget forslaget, men også det er
   usikkert. Delmengden så sikker ut (33 av 34), men den var valgt etter at utvalg 2 var vurdert, og en uavhengig måling (utvalg 3, 45 av de
   60 publiserte, ny jurist) ga 37 av 45 (u-or02).
3. Resten (409 skjema) går gjennom KI steg A og B som før, med registerets henvisninger som hint. Hjemmel fra KI er aldri sikker.

Juristrunden: utvalg 1 (116 skjema: 60 fra registeret, 25 der KI-aktøren var sikker, 15 med aktøren usikker, 16 fra Tolletaten), runde 1,
modellererens svar og runde 2 (replikk). Utvalg 2 (70 skjema der KI valgte blant registerets bestemmelser og kontrollen sa ja), runde 1 og
modellererens svar. Utvalg 3 (45 skjema fra delmengden over, ingen fra utvalg 1 eller 2), runde 1 hos en ny jurist og modellererens svar.
Modellereren var enig i alt i utvalg 2 og 3, så det ble ingen runde 2 for dem. Tallene står i `juristrunde/maling.json`.

Duplikatene: kilden som kommer først i rekkefølgen, publiserer skjemaet. De tre skjemaene som også finnes hos statsforvalteren,
publiseres ikke her. De 411 som også finnes i Altinn-kildene, publiseres her, og Altinn-kildene publiserer dem ikke på nytt. Parene
er de kilde 4 valgte i importplanen, én partner per Altinn-post (k4-08).
Eksporten leser `duplikater.json`, og uklarhetene for kilden (u-or01 til u-or10) flettes inn i lista på nettsiden.

KI: A for alle skjema og B for de fleste (268 kall, 4,8 millioner tokens inn og 0,24 millioner ut, 1,48 euro). Kreditten hos leverandøren
tok slutt (402) før B2 og de siste 19 B-kallene. De skjemaene står som usikre.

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
riktig organisasjonsnummer. Kallet er idempotent, har tørrkjøring og skriver proveniens.

[ENDRET 2026-12-24, k5-08] Årsaken er at skrapeskriptet lager domenet av kommunenavnet, så begge Herøy-kommunene fikk de samme skjemaene under hvert sitt
organisasjonsnummer. Koblingen (`EksternTjenestelisteHandlingSeed`, punkt (i)) lar nå domenet avgjøre for kommuner med samme navn i
Enhetsregisteret (`KommuneNavnebrodre`, hjemmesiden i `Seed/brreg-kommuner.json`): navnebrorens skjema hoppes over når navnebroren har samme
url som egen kildepost, legges under navnebroren ellers, og skjema på et domene ingen av dem eier, kobles ikke. En ny kobling gjenskaper
dermed ikke feilen. Det gjelder også Våler; Os, Sande og Bø har ingen navnebror etter 2020.

**Nettsiden**: `nettside/tools/eksporter-skjemakobling-kommune.py` kondenserer rapporten til `kommune_tjeneste/resultat.json` og skriver
`nettside/data/skjema/kommune_tjeneste/` (indeks og én fil per kommune). Siden har valg av kommune og klynge, og viser «Denne skjematypen hos
N kommuner, med hjemmel X».

**Kallrekkefølge mot den delte basen** (etter §7):

1. `POST /api/skjema/kommune-tjeneste/domeneretting` (tørrkjøring), så `?skriv=true`.
2. `POST /api/skjema/aktor-hjemmel?kilde=kommune_tjeneste&skriv=true` (uten `kiKall`).
3. Begge kallene en gang til skal gi null endringer.

## 10. Kilde 4: ressursregisteret i Altinn

[Ny, oppdraget 2026-12-23] `altinn_ressurs` (822 apper) og `altinn_skjemaoversikt` (1 401 sider) hadde ingen handlinger. Importen lager dem
etter en importplan, og skjemakoblingen kjøres med et kildelag fordi KI ikke var tilgjengelig. Kostnaden for KI var 0 euro, fordi
kontoen hos HostYourAI var tom (402).

**Importen.** Planen lages av `data/fasit/skjema/import/altinn/lag_importplan.py`. Skriptet leser bare forarbeidet (`eiere.json` og
`overlapp.json`) og skriver `importplan.json`. Reglene står i `import/altinn/README.md`. Det blir én handling per reelt skjema.

- Finnes skjemaet i en kilde som kom før (Oppgaveregisteret eller statsforvalterne), eier den kilden handlingen. Altinn-posten blir en
  referanse i den nye tabellen `handling_kildereferanser`, og den handlingen endres ikke.
- Klasseeiere legges under en mastertjeneste uten eier. Det gjelder statsforvalter, kommune, fylkeskommune, «Politi- og
  lensmannsdistrikter» og tingretter.
- Kildens lovreferanser som finnes i korpuset, blir regelverksreferanser.

Rettelsene etter juristrunden ligger i planen (`RETTELSER`) og gjelder søsterskjemaene også. Testapper utelates, og ingen aktører opprettes.

| | ressurs | skjemaoversikt | sum |
|---|---|---|---|
| Nye handlinger | 563 | 649 | 1 212 |
| Slått sammen med en tidligere kilde | 198 | 432 | 630 (582 Oppgaveregisteret, 52 statsforvalterne; 25 flertydige) |
| Utelatt: testapper | 52 | 1 | 53 |
| Utelatt: eieren mangler i katalogen | 3 | 2 | 5 (k4-02) |

Planen har 1 112 referanser og 522 regelverksreferanser, og 83 handlinger har en klasse som eier. En ny kjøring med samme plan gir 0 nye
og 0 endrede.

**Kildelaget.** Konfigurasjonen for de to kildene står i regelfilen `data/fasit/skjema/altinn/regler.json` (§9). Kildelaget har to flagg:

- `aktor_fra_kilden` gjør eieren i kilden til sikker aktør, med mindre kontrollen mot lovteksten legger kompetansen til en annen.
- `hjemmel_fra_kilden` ville gjort bestemmelsene kilden selv viser til (paragraf eller ledd), til hjemmel.

Flaggene gjelder bare kilder der laget er målt. `hjemmel_ved_kildesamsvar` krever KI og er ikke målt, så det er av.

**Juristrunden** (`altinn/juristrunde/`). `altinn/lag_utvalg.py` trakk 50 skjema per kilde: 25 der kilden selv viser til en paragraf, og 25 andre.
Runde 1 var uten begrunnelser fra modellereren. Runde 2 var replikk, med standpunktene i `altinn/juristrunde/runde2-standpunkter.json`.
Juristen fikk medhold i at driftsleverandørene gir klassen og at kjernejournal hører til Helsedirektoratet. Mønsterrettelsene og den
utvidede testregelen er også juristens.

| Kilde | Aktør (eieren i kilden) | Hjemmel fra kilden |
|---|---|---|
| altinn_ressurs | 45/48 = 0,94 [0,83–0,98] | 12/25 = 0,48 [0,30–0,67] |
| altinn_skjemaoversikt | 46/50 = 0,92 [0,81–0,97] | 4/25 = 0,16 [0,06–0,35] |

To testkort er tatt ut fordi testregelen utelater dem fra hele populasjonen. Aktøren holder målet og publiseres som sikker. Hjemmelen fra
kilden holder ikke målet og er av (k4-07). Rettelsene i planen er ikke regnet med i målingen. Juristens hjemler er 79 regler i
`altinn/regler.json`, laget av `altinn/lag_regler.py` (id `jurist-<kilde>-<kort>`). Målingen lages av `altinn/mal.py`. Hjemler juristen selv kalte antakelser, er holdt utenfor.

**Resultatet uten KI** (#588): aktøren var sikker for alle 1 212, og hjemmelen var sikker for 83 skjema (44 og 39). Alle de sikre
hjemlene kom fra juristreglene.

**KI-stegene** (kjørt mot en testkopi 2026-12-24). Steg A, B og B2 ble kjørt med `kiKall=true` for skjemaene uten regel. Modellen var
`deepseek-ai/DeepSeek-V4.1-Flash-1214`, og den står i oppdagelseskilden per rad. Svarene ligger i `ki-utdata/altinn_ressurs/` og
`ki-utdata/altinn_skjemaoversikt/`, og forbruket står i `kall.json`.

| | ressurs | skjemaoversikt | sum |
|---|---|---|---|
| Kall (A / B / B2) | 43 / 80 / 18 | 51 / 77 / 17 | 286 |
| Tokens inn / ut | 2,21 M / 0,11 M | 2,16 M / 0,12 M | 4,37 M / 0,23 M |
| Euro etter V4-Flash-listeprisen | 0,68 | 0,67 | 1,35 |

Modellen koster omtrent dobbelt så mye som V4-Flash, så den reelle kostnaden er cirka 2,7 euro. Steg B koster mest: en batch på fem skjema
med lovtekst er 25–30 000 tokens. For å holde meg under 3 euro stoppet jeg før de siste 13 B-batchene. Derfor står 62 skjema i skjemaoversikten
uten steg B (kontrollen mot lovteksten). De kjøres ikke senere: med presisjon 0,50 kunne de ikke blitt sikre uten en ny måling, og hjemmelen
deres er usikker. En ny kjøring med `kiKall=true` ville tatt dem.

**Målingen** (`altinn/ki-maling/`). `lag_utvalg.py` trakk 50 skjema per kilde med fast frø. Utvalget er enkelt tilfeldig blant skjemaene der
KI ga hjemmel: 286 i ressursregisteret og 266 i skjemaoversikten. Utvalget er trukket uten strata og uten å se på kontrollsvaret.

To uavhengige juristagenter fikk skjemaet, aktøren og bestemmelsen med lovteksten. De fikk ikke modellens begrunnelse, konfidens eller
kontrollsvar (`instruks.md`). Et kort teller som riktig bare når begge sier «riktig». Delvis, feil og uavklart teller som feil (`mal.py`,
`maling.json`).

| Kilde | Hjemmel fra KI | Jurist a | Jurist b |
|---|---|---|---|
| altinn_ressurs | 25/50 = 0,50 [0,37–0,63] | 25/50 | 25/50 |
| altinn_skjemaoversikt | 25/50 = 0,50 [0,37–0,63] | 25/50 | 26/50 |

Hjemmelen fra KI holder ikke målet og forblir usikker, som for kildene 1–3. Der kontrollen sa ja, var 23 av 28 og 22 av 32 riktige
(0,82 [0,64–0,92] og 0,69 [0,51–0,82]). De tallene er bare beskrivende: delmengden er valgt etter resultatet, og den er heller ikke over målet.
Ingen skjema går fra usikker til sikker hjemmel.

**Aktøren etter KI.** Kildelaget gjør eieren til sikker aktør, med mindre kontrollen mot lovteksten legger kompetansen til en annen (§4).
Med KI-svarene ble derfor 121 aktører usikre: 88 i ressursregisteret og 33 i skjemaoversikten. Disse er ikke målt. Aktørmålingen over
(0,94 og 0,92) gjelder eieren i kilden.

**Resultatet med KI:**

| | ressurs | skjemaoversikt |
|---|---|---|
| Koblet (aktør og hjemmel sikre) | 44 | 39 |
| Aktør sikker, hjemmel usikker | 431 | 577 |
| Aktør usikker | 88 | 33 |

Art: 956 myndighetsutøvelse, 102 annet, 90 tilskudd, 33 intern og 31 informasjon. Andre kjøring uten `kiKall` ga 0 nye, 0 oppdaterte og
1 045 og 1 108 uendrede rader.

**Kallrekkefølge mot den delte basen:**

1. Migreringen `HandlingKildereferanser` (bare en ny tabell).
2. `POST /api/eksterne-kilder/altinn/koble-til-handlinger` (tørrkjøring), så `?skriv=true`, så det samme kallet en gang til. Det skal gi
   0 nye og 0 endrede.
3. `POST /api/skjema/aktor-hjemmel?kilde=altinn_ressurs&skriv=true` og `?kilde=altinn_skjemaoversikt&skriv=true` (uten `kiKall`), så de
   samme kallene en gang til. Det skal gi 0 nye og 0 oppdaterte.
4. Etter KI-stegene: de samme to kallene, fortsatt uten `kiKall`. Svarene ligger i repoet. Så kalles de en gang til. På testkopien,
   som var en kopi av den delte basen etter trinn 3, ga det første kallet 474 nye, 482 oppdaterte og 37 foreldede rader for
   `altinn_ressurs`, og 434 nye, 595 oppdaterte og 15 foreldede for `altinn_skjemaoversikt`. Det andre kallet ga 0 nye og 0 oppdaterte.

## 11. Aktørrunden: eierne som manglet (oppdraget 2026-12-24)

[Ny, aktørrunden 2026-12-24] Sju aktører ga usikker aktør eller ingen aktør, fordi de manglet i katalogen eller ikke hadde en navneform
korpuset bruker. Organisasjonsforholdet er sjekket i Forvaltningsdatabasen og Enhetsregisteret, som aldri er hjemmel (CLAUDE.md §24).
Hjemmelen for hver navneform er lov eller forskrift i korpuset.

| Aktør | Hva var galt | Rettingen |
|---|---|---|
| Statsforvalteren i Rogaland, Vestland og Møre og Romsdal | Aktørene finnes (seedet med orgnr). Registernavnet og navneformen er nynorsk («Statsforvaltaren i …»), men korpuset skriver bokmål. Ingen tagger i korpuset. k4-02 sa feilaktig at Vestland og Møre og Romsdal manglet. | Navneform `parallellnavn` på bokmål, `tekstfunn` |
| Norsk helsenett SF | Ikke i katalogen. Statsforetak under Helse- og omsorgsdepartementet (Forvaltningsdatabasen enhet 39601), ikke nedlagt. Pasientjournalloven § 21 nevner det. | Aktør fra Enhetsregisteret (994598759) og navneform `gjeldende` |
| Norges sjømatråd AS | Ikke i katalogen. Heleid statsaksjeselskap (enhet 6622), het Eksportutvalget for fisk AS til 2012-01-01. Fiskeeksportloven § 2 nevner det. | Aktør (988597627), navneformene `gjeldende`, `kortform` («Sjømatrådet») og `utgatt` («Eksportutvalget for fisk AS»), og R `eies_av` staten med hjemmel i § 2 første ledd |
| REK | Ikke én aktør: forskningsetikkloven § 10 første ledd sier at departementet oppnevner «regionale komiteer for medisinsk og helsefaglig forskningsetikk». Ikke i Forvaltningsdatabasen. | Klasse med lovens ord som term |
| KS Digitale fellestjenester | Driftsleverandør, ikke myndighet (juristrunden, k4-02). Skjemaet er alt koblet til klassen kommune. | Ingen. Morselskapet KS er heller ikke opprettet: spørsmål til prosjekteieren. [Prosjekteierens avgjørelse 2026-12-25: KS blir aktør, §12] |

Selskapene følger §11.6 punkt 1 i docs/37: de blir aktører fordi en lov nevner dem. Forvaltningsdatabasen er brukt til å verifisere.

**Skjemaene.** Importplanen (`lag_importplan.py`, `NYE_AKTORER` og `NYE_KLASSER`) gjør de fem utelatte skjemaene til nye handlinger. De nye
aktørene har ulik id i hver base, så planen har orgnr, og importen slår opp aktøren på orgnr når `aktor_id` mangler. REK-klassen fikk
forvaltningsnivå stat i `NivaaForKlasse`. To regler i `aktorrunden/regler.json` foreslår hjemmel for REK-skjemaet (helseforskningsloven §§ 25
og 29) og eksportørregisteret (forskrift 1991-03-22-157 § 1). Hjemmelen er usikker til juristen har vurdert den. Aktøren er eieren i kilden.

**Kilde:** Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 24. desember 2026, fra
https://forvaltningsdatabasen.sikt.no/

**Kallrekkefølge mot den delte basen:**

1. `python -I data/fasit/skjema/aktorrunden/kallsett.py --base <api> --bruker <id>` (tørrkjøring), så med `--skriv`. Settet gjør i rekkefølge:
   `POST /api/virksomheter/fra-brreg` for 994598759 og 988597627 (409 når orgnr finnes), sju par med `POST /api/navnekandidater/manuell` og
   `POST /api/navnekandidater/{id}/kobl-til-virksomhet` (de tre statsforvalterne, Norsk helsenett SF og tre former for Sjømatrådet),
   `POST /api/strukturkanter` (R `eies_av` staten), og for REK `manuell`, `PATCH /api/navnekandidater/{id}` til kategori klasse og
   `POST /api/navnekandidater/{id}/godkjenn-som-fast-gruppebegrep?nodetype=klasse`. Alt er idempotent, så settet kan kjøres en gang til.
2. `POST /api/eksterne-kilder/altinn/koble-til-handlinger` (tørrkjøring), så `?skriv=true`, så det samme kallet en gang til. Det skal gi
   5 nye handlinger, så 0 nye og 0 endrede.
3. `POST /api/skjema/aktor-hjemmel?kilde=altinn_ressurs&skriv=true` og `?kilde=altinn_skjemaoversikt&skriv=true` (uten `kiKall`), så de
   samme kallene en gang til.
4. `POST /api/tagging/alle-lag?skriv=true`, så det samme kallet en gang til.

**Prøvd på en testkopi 2026-12-25** (kopi av den delte basen):

- Kallsettet: 2 nye aktører, 7 navneformer, 2 aktørtyper (`rettssubjekt`), 1 R-kant og 1 klasse. Andre og tredje kjøring ga 409 på
  fra-brreg og 200 ellers, uten nye rader. `fra-brreg` la i tillegg inn navneformen «Norges sjømatråd» (`gjeldende`) som SNL bekreftet.
- `koble-til-handlinger`: 5 nye handlinger og 3 nye plassholdere, så 0 nye og 0 endrede. Ingen eier mangler lenger (`utelattManglerEier` 0).
- `aktor-hjemmel`: de fem skjemaene fikk sikker aktør, 3 apper hos Norsk helsenett SF, eksportørregisteret hos Norges sjømatråd AS og
  forskningsbiobanken hos REK-klassen. Hjemmelen er usikker for alle fem: 3 lovkoblinger fra reglene (forskrift 1991-03-22-157 § 1 første
  ledd og helseforskningsloven § 25 og § 29 første ledd) venter på juristen, og appene hos Norsk helsenett har ingen hjemmel. Andre kjøring
  ga 0 nye og 0 oppdaterte. Første kjøring oppdaterte også 474 og 434 rader. Det er KI-svarene fra §10 som ligger i repoet, ikke denne runden.
- `tagging/alle-lag`: 56 nye tagger, alle for disse aktørene: 25 for Sjømatrådet, 18 for Norsk helsenett SF, 11 for Statsforvalteren i
  Rogaland og 2 for REK-klassen. Andre kjøring ga 0. Vestland og Møre og Romsdal har bare forekomsten kallsettet tagget. REK-klassen tagges bare
  i flertall. Entallsformen «den regionale komiteen …» tagges ikke.

## 12. KS – Kommunesektorens organisasjon (prosjekteierens avgjørelse 2026-12-25)

[Ny, KS-runden 2026-12-25] Prosjekteieren har bestemt at KS (Enhetsregisteret 971032146) blir aktør i katalogen, og at KS legges inn der en lov
eller forskrift i korpuset nevner KS. Spørsmålet kom fra §11: KS Digitale fellestjenester er driftsleverandør, men morselskapet manglet.

**Aktøren.** KS er en forening (organisasjonsform FLI, sektor 2500 private organisasjoner), en interesse- og arbeidsgiverorganisasjon for
kommunesektoren, og ingen myndighet. Modellen har fire aktørtyper (rettssubjekt, organ, organisatorisk enhet, ordning) og ingen egen type for
organisasjoner. Den minste riktige løsningen er `rettssubjekt`, som utsagn med kilde Enhetsregisteret (`eksternt_dokumentert`,
`faglig_vurdert`), ikke hjemmel. Forvaltningsnivået står tomt. Det lages ingen organisatoriske kanter mot staten. En ny aktørtype for
organisasjoner ville kreve migrasjon av CHECK-en og endringer i alt som leser aktørtypen, for én aktør. Forvaltningsdatabasen har ikke KS
(søk på «Kommunesektorens organisasjon» og «Kommunenes Sentralforbund» ga 0 treff, 2026-12-25). Søket på «KS» ga 1388 treff, blant dem
Kirkeseksjonen og Kulturmiljø- og samfunnsseksjonen med kortnavn KS.

**Forekomstene** (SELECT mot den delte basen, gjeldende noder i gjeldende kilder, 2026-12-25):

| Tekst | Forekomster | Viser til KS | Tagget |
|---|---|---|---|
| «KS» | 25 | 16 | 14 |
| «Kommunesektorens organisasjon» (også «kommunesektorens organisasjon» i parentes) | 3 | 3 | 3 |
| «Kommunenes Sentralforbund» | 3 | 3 | 2 |
| «Kommunesektorens interesse- og arbeidsgiverorganisasjon» | 1 | 1 | 1 |

Av de 25 forekomstene av «KS» er 9 ikke KS: kommandittselskap i foretaksnavneloven § 2-2 og i Stortingets verv-reglement § 9, og KS-ordningen,
statens kvalitetssikringsordning, sju ganger i byggeinstruksen og endringene i den. To forekomster står i Stavangers delegeringsreglement. Det er
en lokal regel uten ansvarlig departement som kan eie en tagg (uklarhet ks-03). «Kommunenes Sentralforbund» i matforvaltningsloven § 6 tredje
ledd fikk ikke tagg: kildens ansvarlige departement står som «Landbruksdepartementet», som ikke finnes i katalogen (ks-02).

**Navneformene**, hver med hjemmel i leddet der formen står:

| Navneform | Grunn | Hjemmel | Kunnskapsstatus |
|---|---|---|---|
| Kommunesektorens organisasjon | `gjeldende` | forskrift 2026-06-23-1356 § 1 andre ledd nr. 4 | tekstfunn |
| KS | `kortform` | forskrift 2021-09-10-2796 (instruks for Heimevernet) kap. 2 pkt. 1: «Kommunesektorens organisasjon (KS)» | tekstfunn |
| Kommunenes Sentralforbund | `utgatt` | helseforetaksloven § 52 nr. 9 | normalisering |
| Kommunesektorens interesse- og arbeidsgiverorganisasjon | `utgatt` | forskrift 1988-01-01-4458 § 6 fjerde ledd | normalisering |

At de utgåtte formene er samme organisasjon, står ikke i korpuset. Det er dokumentert i SNL («tidligere Kommunenes sentralforbund og Norske
kommuners sentralforbund», med orgnr 971032146 i faktaboksen) og i Riksmeklerens møtebok 2006-031. Juristagentene oppga også en
navnehistorikk fra Enhetsregisteret. Den er ikke kontrollert: det åpne API-et har ikke noe historikkoppslag for enheten. Den siste formen har aldri vært registrert navn (ks-01).
`fra-brreg` legger inn SNLs oppslagsord «KS» som gjeldende navneform uten grunnlag og godkjenning. Kallsettet sletter den raden så lenge den er
akkurat slik, og lager «KS» på nytt som kortform med hjemmel. Grunnen er at grunnlaget ikke kan skrives på en navneform uten godkjenning.

**Kortformen er tvetydig.** Taggingen av alle lag søker ikke former under tre tegn (`Navneformsok.MinLengde`), så «KS» blir aldri tagget av
mønsteret. Kallsettet tagger forekomstene én for én. Testen `TaggingAlleLagTests.Kortformen_KS_soekes_ikke_av_taggingen` låser dette.
Målt i testkopien: 14 tagger med teksten «KS», alle mot KS, og 0 tagger på kommandittselskap eller KS-ordningen. De fulle navnene har tre tegn
eller mer og tagges av mønsteret som vanlig.

**Rollene** er sporbare gjennom taggene, men ikke modellert som kanter: oppnevning (helseforetaksloven § 52 nr. 9, matforvaltningsloven § 6,
forskriften om tvister mellom NAV og kommunene § 5), forslag til medlemmer (stadnamnforskriften § 12, e-helseforskriften § 18,
yrkessykdomsforskriften § 1, pasientskadereglene § 6), avtalepart (fastlegeforskriften § 40), kopi til orientering og representasjon i
Landsrådet for Heimevernet (ks-04).

**Kallsettet:** `data/fasit/skjema/aktorrunden/kallsett_ks.py`, i fast rekkefølge:

1. `POST /api/virksomheter/fra-brreg` for 971032146 (409 når orgnr finnes).
2. `GET /api/virksomheter/{id}/aktortype-utsagn`, og `POST` samme sti (rettssubjekt) bare når utsagnet mangler.
3. `GET /api/virksomheter/{id}/begrep`, og `DELETE /api/virksomhetsbegrep/{id}` for SNL-formen «KS» når den står uten grunnlag og godkjenning.
4. 21 par med `POST /api/navnekandidater/manuell` og `POST /api/navnekandidater/{id}/kobl-til-virksomhet`. Grunnlaget sendes bare med den første
   forekomsten av hver form, og bare når navneformen ikke alt har hjemmel. Ellers ville et nytt kall skrive hjemmelen om.

**Prøvd på en testkopi 2026-12-25** (`regelide_test`, kopi av den delte basen):

- Tørrkjøringen skrev 0 rader.
- Skrivingen ga 1 ny aktør, 4 navneformer, 1 aktørtype-utsagn, 21 navnekandidater og 20 tagger. Strukturkanter: 0.
- Kontrollkjøringen ga 0 nye rader og 0 nye proveniensrader. Den første versjonen av settet skrev grunnlaget på nytt ved hver kjøring
  (5 proveniensrader). Den er rettet før målingen.
- `POST /api/tagging/alle-lag` (tørrkjøring, skriving og en kjøring til) ga 0 nye tagger i alle lag. Alle forekomstene av de fulle navnene var
  alt tagget av kallsettet.

**Måling.** Alle 20 taggene gikk til to uavhengige juristagenter. En tagg teller som riktig bare når begge sier riktig, og usikker teller som feil.
Resultat: 20 av 20, presisjon 1,00 (Wilson 95 %: 0,84–1,00). Begge mente at matforvaltningsloven § 6 og Stavanger § 5-1 b burde vært tagget (ks-02,
ks-03), og begge pekte på at fullformen i pasientskadereglene aldri var registrert navn (ks-01). Kortene, dommene og tallene ligger i
`data/fasit/skjema/aktorrunden/ks-jurist/`.

**Kilder:** Enhetsregisteret, https://data.brreg.no/enhetsregisteret/api/enheter/971032146. Store norske leksikon, «KS – Kommunesektorens
organisasjon», https://snl.no/KS_-_Kommunesektorens_organisasjon. Riksmeklerens møtebok i sak 2006-031. Sikt – Kunnskapssektorens
tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 25. desember 2026, fra https://forvaltningsdatabasen.sikt.no/

**Kallrekkefølge mot den delte basen:**

1. `python -I data/fasit/skjema/aktorrunden/kallsett_ks.py --base <api> --bruker <id>` (tørrkjøring), så med `--skriv`, så med `--skriv` en gang
   til (skal gi 0).
2. `POST /api/tagging/alle-lag` (tørrkjøring), så `?skriv=true`, så det samme kallet en gang til (skal gi 0).

Kjøres etter §11. Når settet er kjørt, oppdateres aktørlista på nettsiden.

## 13. Hjemmel fra åpne kilder (oppdraget 2026-12-25)

[Ny, kildehjemmel-runden 2026-12-25] Mange skjema hadde sikker aktør, men usikker hjemmel: 1 129 i Altinn, 666 i Oppgaveregisteret, 434 hos
fylkeskommunene og 136 hos statsforvalterne. Hjemmelen fra KI holdt 0,50–0,58 (§5, §8.1, §10). Målet var flere skjema med sikker hjemmel, med
en ærlig måling. Alt ligger i `data/fasit/skjema/kildehjemmel/`.

**Kildene.** Vi brukte åpne kilder som sier hjemmelen direkte, og fulgte robots.txt for hvert nettsted. Domenet lovdata.no er ikke brukt.

- SSBs sider om opplysningsplikt (ssb.no/innrapportering, for eksempel lastebilundersøkelsen og IKT i næringslivet, lest 2026-12-25) sier at
  plikten til å gi opplysninger følger av statistikkloven § 10.
- Tjenestesidene i Altinns skjemaoversikt har feltet «Lovhjemler for det aktuelle yrket». Feltet ligger allerede i kilden (`raa_json`).
- Oppgaveregisterets lovhjemler og lenkene på Altinn-sidene ligger i forarbeidet (`forarbeid/<kilde>/lovreferanser.json`).
- statsforvalteren.no forbyr KI-innhenting i robots.txt, så de sidene er ikke lest på nytt (kh-02). Fylkeskommunenes portaler oppgir ingen
  hjemmel (kh-03).

**Mønstrene** (`lag_regler.py`, skrevet før målingen). Hjemmelen er alltid en bestemmelse i korpuset. Teksten fra nettet er bare grunnlaget.

| Mønster | Kildetype | Hjemmel | Kandidater |
|---|---|---|---|
| `ssb-statistikkloven-10`: eieren er SSB, og kilden viser ikke til annet regelverk enn statistikkloven og forskriftene til den. Navn med KOSTRA, samtykke eller «Meldinger fra SSB» er tatt ut. | etatens skjemaside og kildens lovhenvisning | statistikkloven § 10 første ledd | 165 (87 OR, 68 ressurs, 10 skjemaoversikt) |
| `helsepersonell-autorisasjon-48a`: yrkessidene hos Helsedirektoratet for utenlandske yrkeskvalifikasjoner. Allmennlege er tatt ut, fordi det er spesialistgodkjenning. | tjenestesiden i Altinn | helsepersonelloven § 48 a første ledd | 28 (skjemaoversikt) |
| `kilde-pliktparagraf`: kilden viser til nøyaktig én bestemmelse der overskriften sier at den er en plikt eller en søknad. Er bestemmelsen et ledd, må det være første ledd. | kildens lovhenvisning | bestemmelsen kilden viser til | 97 (92 OR, 5 skjemaoversikt) |

SSB-mønsteret og plikt-mønsteret er laget ut fra juristrundene i Oppgaveregisteret (§8.1). De skjemaene er derfor tatt ut av målingen.

**Målingen** (`lag_utvalg.py`, `instruks.md`, `mal.py`, `maling.json`). Utvalget har fast frø (`20261225:kildehjemmel`):

- SSB: 60 tilfeldige av 153 kandidater.
- Plikt-mønsteret: alle 84 som ikke var vurdert før.
- Helsepersonell: alle 28.

Kortene ble blandet på tvers av mønstrene og fikk nøytrale id-er. De viste ikke kildetypen eller kildens egne henvisninger. To uavhengige
juristagenter vurderte alle 172 kortene, i fire deler hver. Et kort er riktig bare når begge sier riktig. Delvis, feil og uavklart teller som feil.

| Mønster | Riktige | Presisjon (Wilson 95 %) | Jurist a / b | Utfall |
|---|---|---|---|---|
| ssb-statistikkloven-10 | 57/60 | 0,95 (0,86–0,98) | 57/60 / 58/60 | over terskelen |
| helsepersonell-autorisasjon-48a | 28/28 | 1,00 (0,88–1,00) | 28/28 / 28/28 | over terskelen |
| kilde-pliktparagraf | 49/84 | 0,58 (0,48–0,68) | 50/84 / 51/84 | under, ingen regel (kh-01) |

To av SSB-skjemaene som ikke var riktige, har en annen hjemmel: et KOSTRA-skjema uten «KOSTRA» i navnet (kommuneloven § 16-1) og næringsoppgaven
(skatteforvaltningsloven § 8-2). Det tredje er en kvalitetsrapport der én jurist svarte delvis. De tre skjemaene har ikke fått regelen. Presisjonen
gjelder mønsteret slik det ble målt, med dem. Plikt-mønsteret så ut som 47 av 51 på dataene det ble laget av, men ga 49 av 84 i den uavhengige
målingen. Det er samme lærdom som i u-or02: en delmengde som er valgt etter resultatet, må måles på nytt.

**Reglene** (`regler.json`). Regelfila lages av `lag_regler.py` når `maling.json` finnes. Bare mønstrene over terskelen gir regler. Det blir én
regel per mønster, kilde, art og ansvarlig, med handlingene og et navnemønster (samme vakt som registerreglene, §8.1). Reglene gir samme
aktør og art som før, nå fra regelen, og sikker hjemmel. `SkjemakoblingKonfig.Les` leser fila, fordi den ligger i en undermappe. Mappa
`kildehjemmel/` kommer før `oppgaveregister_skjema/` i sorteringen, så reglene går foran registerreglene for de samme handlingene. Kodeendringer
var ikke nødvendig.

**Kjøringen** på testkopien (`regelide_test`, pg_dump av den delte basen 2026-12-25 kl. 15.11, API på 5393, uten `kiKall`). Tørrkjøring, så
skriving, så kontroll for hver kilde:

| Kilde | Sikker hjemmel før | Etter | Skriving (nye / oppdatert / foreldet) | Kontroll |
|---|---|---|---|---|
| oppgaveregister_skjema | 185 | 271 | 69 / 305 / 81 | 0 / 0 / 0 |
| altinn_ressurs | 44 | 110 | 23 / 109 / 27 | 0 / 0 / 0 |
| altinn_skjemaoversikt | 39 | 77 | 22 / 54 / 46 | 0 / 0 / 0 |
| fylkeskommune_dialogtjeneste | 84 | 84 | 0 / 450 / 0 | 0 / 0 / 0 |
| statsforvalter_tjeneste | 63 | 63 | 0 / 183 / 0 | 0 / 0 / 0 |

Tellingen er skjema med minst én sikker hjemmelrad som ikke er foreldet. I nettsideeksporten er tallet for Oppgaveregisteret det samme (271),
fordi de tre skjemaene som publiseres hos statsforvalteren, ikke har sikker hjemmel. Aktøren og arten er de samme som før for alle 190 skjemaene
med en ny regel. Ingen andre skjema endret sikkerhet. De foreldede radene er KI-forslagene til hjemmel som regelen erstatter.

For fylkeskommunene og statsforvalterne endret ingen sikkerhet seg. Oppdateringene der kom av at modellnavnet i oppdagelseskilden ble skrevet om
etter modellen som var konfigurert, og ikke etter modellen som laget svaret (kh-04). Disse kildene skal derfor ikke kjøres mot den delte basen
i denne runden. [ENDRET, kh-04 løst i #611] Feilen er rettet (§3). Tallene i tabellen er målt før rettingen. Kjøres kallene under etter at #611
er flettet, ventes færre oppdaterte rader for Oppgaveregisteret, fordi de lagrede svarene beholder modellnavnet som står i basen (ikke målt).

**Kallrekkefølge mot den delte basen** (etter §12):

1. `POST /api/skjema/aktor-hjemmel?kilde=oppgaveregister_skjema` (tørrkjøring), så `&skriv=true`, så det samme kallet en gang til. Det skal gi
   0 nye, 0 oppdaterte og 0 foreldede.
2. Det samme for `kilde=altinn_ressurs`.
3. Det samme for `kilde=altinn_skjemaoversikt`.

Alle kallene er uten `kiKall`. Etterpå eksporteres nettsiden med `python -I nettside/tools/eksporter-skjemakobling.py`.

**Uklarheter:** kh-01 til kh-04 i `uklarheter.json`. kh-04 er løst i #611 (§3).

## 14. Avgjørelsesrunden: regler som navngir ett embete (2026-12-26, #617)

Modelleren og to uavhengige juristagenter avgjorde hvem som godkjenner petroleums- og dykkerleger (`data/fasit/skjema/avgjorelser/2026-12-26.json`).

- **Regelen `avg-petroleumslege`** (håndskrevet, i `skjemakobling.json` → `regler`, går foran juristreglene) gjelder
  `statsforvalter_tjeneste`, `altinn_skjemaoversikt` og `altinn_ressurs`: ansvarlig `orgnr:974763230` (Statsforvalteren i Rogaland), hjemmel
  helsekravforskriften § 7 andre ledd, art myndighetsutøvelse. Kilden er Helsedirektoratets veileder IS-1879 kap. 4.1: godkjenningen gis av
  Statsforvalteren i Rogaland etter delegasjon fra Helsedirektoratet. Selve delegeringsvedtaket er ikke funnet (uklarhet av-01).
- **`LosAktor` med `fraRegel`.** Når en regel navngir én bestemt aktør som ikke er blant utgiverne, binder regelen den aktøren, også når navnet
  starter som en av kildens utgiverformer («Statsforvalteren i …»). Før ble et slikt navn tolket som utgiveren, og alle embetene som publiserer
  skjemaet, ble stående. KI-svarene vurderes som før. Rettingen gjelder også juristregelen for Digital gravferdsmelding (jurist-st077):
  Statsforvalteren i Vestfold og Telemark i stedet for Møre og Romsdal og Vestland (begge juristagentene enige; kilde og hjemmel for
  embetet står som uklarhet av-02).

**Testkopien** (2026-12-26, API på 5398 uten KI), `POST /api/skjema/aktor-hjemmel?kilde=…` som tørrkjøring, `skriv=true` og kontroll:
`statsforvalter_tjeneste` 20 nye og 20 foreldede (ni rader petroleumslege, aktør og hjemmel, og to rader gravferdsmelding), kontroll 0 nye og
761 uendrede; `altinn_skjemaoversikt` 2 nye og 1 foreldet (koblet 77 → 78), kontroll 0 nye; `altinn_ressurs` uendret (1 044). Rapportene i
`rapport/` er oppdatert for de endrede radene.

**Kallrekkefølge mot den delte basen** (etter fletting, etter kallene i docs/41 §5 for avgjørelsesrunden): `POST /api/skjema/aktor-hjemmel?kilde=statsforvalter_tjeneste`,
deretter `altinn_skjemaoversikt` og `altinn_ressurs`, hvert som tørrkjøring, `&skriv=true` og kontroll; så `POST /api/fasit/kantfil/import?fil=fsm-klager`
og `POST /api/gruppetjenester/statsforvalter/mastere` (docs/42 §9); så eksporten av nettsiden.

## 15. Forurensningsforskriften fra Lovdatas åpne datasett (oppdraget 2027-01-01)

[Ny, 2027-01-02] Prosjekteieren tillot 2027-01-01 å hente Lovdatas åpne datasett for gjeldende sentrale forskrifter
(`https://api.lovdata.no/v1/publicData/get/gjeldende-sentrale-forskrifter.tar.bz2`, NLOD 2.0, kilde: Lovdata). Tillatelsen gjelder bare dette
datasettet. Nettstedet lovdata.no og lokale forskrifter er ikke brukt. Arkivet ble hentet én gang 2027-01-01 20:51 UTC (21 447 870 byte,
sha256 `ae9c377b5df942e91af8fa24cf93cf0d5c6807b1a74d0da7a2f81c8e017a9e7a`) og er ikke lagt i repoet. Fiksturene og proveniensen står i
`data/kilder/raw-lovdata/sentrale-forskrifter-2027-01-01/`.

**Feilen i parseren.** 25 sentrale forskrifter lot seg ikke importere (`lovdata_importstatus`), blant dem forurensningsforskriften. Seks
stoppet på et punkt med bare marginnummer, eventuelt med en liste under (forurensningsforskriften vedlegg I til kap. 36, punkt «6.4.»), eller
på en feilformet lenke i Lovdatas egne data (`forskrift/20261208-2754`). De 19 andre stoppet på fem andre former: en leddfortsettelse rett under
et kapittel (EU-konsolideringsmerker som «◄M7»), en kapitteloverskrift med et annet nummer enn `data-name` (innlemmede EU-forordninger), en
ramme (`div.box`), en figur eller et språkomslag i løpeteksten, og en hjemmel til et helt kapittel (`lov/2019-12-06-77/kapviii`). Hver form er
rettet for seg, uten gjettet fallback (§3.3), med tester mot utdrag fra arkivet (`MarginnummerUtenTekstKonverteringTests`,
`SentraleForskrifterRestKonverteringTests`). Hele arkivet (3 417 forskrifter) er konvertert med master og med rettingen: 27 dokumenter gikk fra feil til ok (de 25, og to nye
forskrifter fra desember 2026), og nodene og referansene i alle dokumentene som var ok fra før, var uendret. Ett nytt dokument feiler fortsatt: FOR-2026-10-09-2216 har «Endrer»
med paragrafnummer, og modellen har bare «Endrer» på dokumentnivå.

**Importen.** `POST /api/rettskilder/lovdata {"datokode": "FOR-2004-06-01-931"}`, én per forskrift. `LovdataBulkHenter` leser arkivet fra mappa
i `RegelIde:Lovdata:LokalArkivmappe` når den er satt; ellers henter den det samme åpne datasettet fra api.lovdata.no, som før. På testkopien er
alle 25 importert fra den lokale fila, uten nettrafikk (forurensningsforskriften 3 472 noder; `lovdata_importstatus` 5 895 importert, 0 feilet).
Svarene står i `data/fasit/skjema/forurensning-meldeplikt/kjoring-testkopi/`.

**Juristreglene.** `juristrunde/lag_regler.py` mot testkopien gjør 14 av de 27 uløste juristreglene til regler, alle med hjemmel i
forurensningsforskriften (blant dem st016, st022, st026, st027, st042, og rapporteringsskjemaene st059, st060 og st084).

**Mønsteret `forurensningsforskriften-meldeplikt`.** Meldeskjemaet hos statsforvalteren gjelder ett bransjekapittel, og hjemmelen er kapitlets
paragraf om meldeplikt (§ 24-11, 26-8, 27-4, 28-7, 29-11, 30-11 eller 33-16). Kildetype: skjemanavnet og kapitteloverskriftene i forskriften.
Reglene står i `forurensning-meldeplikt/` (`lag_regler.py`, `lag_utvalg.py`, `mal.py`, `instruks.md`). 53 kandidater; de 11 som juristrunden
hadde vurdert, er tatt ut. Alle 42 andre er målt, med frøet `20270101:forurensningsforskriften-meldeplikt` committet før trekningen. To
uavhengige juristagenter, riktig bare når begge sier riktig: **42/42, presisjon 1,00, Wilson 95 % 0,92–1,00**, over terskelen. Sju regler
(`regler.json`). Begge juristene merket at ett skjema har beskrivelsen til kap. 28 men navnet til kap. 29, og at tre skjema bruker den eldre
kapitteltittelen «rene brensler».

**Testkopien** (2027-01-02, API på 5396 uten KI). `POST /api/skjema/aktor-hjemmel?kilde=statsforvalter_tjeneste` som tørrkjøring: koblede
62 → 118, hjemmel sikker 63 → 119, usikre 169 → 113. Av de 55 skjemaene som viser til forurensningsforskriften, har 53 sikker hjemmel: 12 fra
juristreglene og 41 fra mønsteret. Tre skjema til fikk sikker hjemmel (et meldeskjema for fiskeforedling og to rapporteringsskjema). Fortsatt
usikre: «akutt» og «planlagt utslepp av avløpsvatn» (ingen bestemmelse funnet, kh-02). `&skriv=true`: 56 nye, 56 oppdaterte, 701 uendrede og
4 foreldede; kontrollen 0 nye, 0 oppdaterte og 813 uendrede. De andre kildene er uendret. Mastertørrkjøringene (statsforvalterne,
fylkeskommunene, kommunene) gir 0 opprettede og 0 oppdaterte (docs/42 §9). Hullene i masterne som viser til kapitler i forskriften, er
forslag til en egen sak. [ENDRET, 2027-01-02] Avgjort i egen sak: fem av seks mastere har fått paragrafer, men hjemmelen står som usikker fordi regelen er under terskelen (docs/41 §10). `rapport/statsforvalter_tjeneste.json` og nettsiden er oppdatert.

**Kallrekkefølge mot den delte basen** (etter fletting):
1. Start API-et med `RegelIde:Lovdata:LokalArkivmappe` satt til en mappe med `gjeldende-sentrale-forskrifter.tar.bz2` (sjekk sha256). Uten
   innstillingen henter hvert kall det åpne datasettet fra api.lovdata.no.
2. `POST /api/rettskilder/lovdata {"datokode": …}` for hver rad i `lovdata_importstatus` der `importert` er false (25 på den delte basen).
   Hvert kall skal gi 201.
3. `POST /api/skjema/aktor-hjemmel?kilde=statsforvalter_tjeneste` som tørrkjøring (118 koblede), `&skriv=true` og kontroll (0 nye).
4. `POST /api/gruppetjenester/statsforvalter/mastere` som tørrkjøring (0 opprettet, 0 oppdatert); så eksporten av nettsiden.

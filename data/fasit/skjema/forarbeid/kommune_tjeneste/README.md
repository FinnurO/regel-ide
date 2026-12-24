# Forarbeid: kommunenes skjema (`kildetype = kommune_tjeneste`)

[Ny 2026-12-23] Dette er forarbeidet for kommunene. Det dekker 15 256 skjema, og formatet er beskrevet i `../README.md`. Alt her er lest
ut av den delte basen `regelide` med bare SELECT. Ingenting er skrevet til basen, og ingenting er godkjent.

## Kilden

**`raa_json`** har seks nøkler, og ingen av dem er et lovfelt:
- `tjenestenavn`: skjemanavnet;
- `url`;
- `kategori`: kommunens egen inndeling, ulik fra plattform til plattform, og ofte tom;
- `beskrivelse`: alltid tom;
- `tilbys_av`: alltid nøyaktig én `{organisasjon, organisasjonsnummer}`;
- `kilder`: liste med `{url, metode}`.

Alt ble høstet 2026-08-19. Høstingen er beskrevet i `data/kilder/kommune-skraping/README.md`.

**Kildeposter og skjema.** Det er 15 332 kildeposter. 15 256 av dem har en handling under en samletjeneste «Kommunale skjema — X». De 76
som mangler handling, er dubletter fra Herøy (se nedenfor).

**Høstemetode**, for skjemaene som har handling:

| Metode | Skjema |
|---|---|
| ACOS_API | 5 845 |
| UNNTAK_HTML_KATALOG | 3 448 |
| HTML_INNEBYGD_JSON | 2 947 |
| SKJEMA_NO_API | 2 750 |
| HTML | 266 |

**Plattform**, utledet fra URL-en (`plattform` i `eiere.json`):

| Plattform | Skjema |
|---|---|
| Acos (dialog/skjema-API) | 5 845 |
| skjema.<kommune>.kommune.no (innebygd JSON) | 2 842 |
| skjema.no | 2 791 |
| Kommuneforlaget, skjema.kf.no | 1 373 |
| Kommunens nettside (HTML) | 953 |
| Dokument (PDF/Word) | 768 |
| Kommuneforlaget, multiform.kf.no | 227 |
| Lenke til en statlig eller annen ekstern tjeneste | 405 |
| Annet | 53 |

Den største gruppen eksterne lenker går til DiBK (100). Deretter kommer Landbruksdirektoratet (71), Kartverket (50), Visma (46), Husbanken
(38) og Altinn (29). Disse skjemaene eies av den statlige etaten, ikke av kommunen. De står likevel under kommunen her, fordi kommunen
tilbyr lenken. Feltet `ekstern_lenke_til` sier hvem som eier dem, så pipelinen kan velge å koble dem til etaten.

**Per kommune.** 326 kommuner har skjema. Medianen er 45 skjema per kommune. Flest har Bjørnafjorden (171), Bærum (140), Fredrikstad og Årdal
(133 hver) og Skien (131). Seks kommuner har bare ett skjema, blant dem Suldal, Tysvær, Høyanger og Tana. Fordelingen:

| Skjema per kommune | Kommuner |
|---|---|
| 1–24 | 85 |
| 25–49 | 108 |
| 50–74 | 83 |
| 75–99 | 27 |
| 100–124 | 15 |
| 125 eller flere | 8 |

## Kommunen: aktørkobling

**Alle 15 256 skjemaene er koblet til en kommune i aktørkatalogen (100 %).**
- 15 180 er koblet på organisasjonsnummeret i kilden. Det samme nummeret eier samletjenesten.
- 76 er koblet på domenet.

Ingen skjema går til fylkeskommunene.

**Katalogen** har 357 kommuner med kommunenummer og 14 fylkeskommuner. Ingen av dem er nedlagt, og ingen har `erstattet_av_id`. Det betyr
at katalogen allerede følger kommuneinndelingen fra 2024. Etterfølgerkjeden er derfor bygd inn i skriptet, men den trengs ikke i dag.

**Uten skjema.** 31 kommuner har ingen skjema:

Austrheim, Bergen, Bømlo, Fedje, Frøya, Gulen, Hamar, Herøy (Nordland), Indre Østfold, Karasjok, Kristiansand, Kvinesdal, Kviteseid, Leka,
Lørenskog, Målselv, Nome, Oslo, Osterøy, Rælingen, Røst, Salangen, Samnanger, Steigen, Sveio, Sømna, Trondheim, Vaksdal, Våler (Østfold),
Våler (Innlandet) og Værøy.

Blant dem er Oslo, Bergen, Trondheim og Kristiansand. De har egne plattformer som skrapingen ikke dekket (`STOPP_UTEN_SKJEMAKILDE` i
skrapingen). Alle 31 står i `mangler-aktor.json`.

### Funn: Herøy-skjemaene lå under feil kommune

Skrapingen slo opp kommunene på navn, og det finnes to kommuner som heter Herøy:
- Herøy i Møre og Romsdal: 1515, org.nr. 964978840.
- Herøy i Nordland: 1818, org.nr. 872417982.

Begge fikk de samme 76 URL-ene på skjema.heroy.kommune.no. Handlingene ble lagt under Herøy i Nordland.

Enhetsregisteret (feltet hjemmeside, lest 2026-12-23) viser at domenet tilhører Herøy i Møre og Romsdal. Herøy i Nordland har
www.heroy-no.kommune.no. Skjemanavnene er dessuten på nynorsk.

Skriptet kobler derfor de 76 skjemaene til 964978840 (`koblingsregel = domene`). De står også i `mangler-aktor.json` med årsaken. Handlingene i
basen henger fortsatt under feil samletjeneste, og en pipeline som skriver til basen, bør flytte dem.

Det finnes to kommuner som heter Våler. Ingen av dem har skjema, så de er ikke berørt.

### Skjema som ligger på en nabokommunes domene

Fire andre domener er oppgitt for to kommuner: aure, bjornafjorden, nordreisa og vennesla. Eieren av domenet er den kommunen som har
navnet sitt i det.

Fem skjema ligger på en nabokommunes domene, men står på skjemasiden til en annen kommune. Eksempler er barnevern for Aure og Smøla,
landbrukskontoret i Bjørnafjorden for Tysnes, og feiing i Nordreisa for Skjervøy. Dette er trolig felles tjenester.

Skjemaene er koblet til kommunen som tilbyr lenken, og de står i `mangler-aktor.json` til vurdering. Sørreisa har en jordleieavtale fra
Vennesla. Det ser ut som en feil i høstingen.

### Kommuner som er slått sammen eller delt etter 2020

Kilden er SSB KLASS 131, kommuneendringer 2020–2026, lest 2026-12-23. SSB er ikke hjemmel. Forvaltningsdatabasen har ikke kommunene.

- **2020-01-01:** Kommunereformen. 317 endringer i KLASS. Katalogen har bare kommunene slik de er etter reformen.
- **2024-01-01:** Haram ble skilt ut fra Ålesund. Ålesund fikk nummer 1508 (org.nr. 929911709), og Haram fikk 1580 (829912252). Begge står i
  katalogen med nye organisasjonsnumre. Samme dag fikk kommunene i Østfold, Akershus og Buskerud nye nummer, men det var bare nummerendringer
  uten sammenslåing.
- **2026-01-01:** Grensejustering der deler av Indre Østfold (3118) gikk til Nordre Follo (3207) og Vestby (3216). Ingen av kommunene er
  nedlagt, og Indre Østfold har ingen skjema i kilden.
- **2022–2026:** Samiske parallellnavn for Evenes, Trondheim, Røros, Rana, Sørfold, Oslo, Steinkjer og Lyngen. Dette er bare navneendringer.

Ingen skjema peker på en nedlagt kommune.

## Navneklynger

Skjemanavnene er normalisert. Normaliseringen fjerner disse delene:
- skjemakoder som KF-123, MF-53 og Acos-koder;
- årstall;
- «Lenke til et annet nettsted»;
- filstørrelser.

Deretter går navnene gjennom 177 mønsterregler i `klyngeregler.py`. Hver regel er et regulært uttrykk med unntak, og den første regelen som
passer, vinner. Navn som ingen regel fanger, er gruppert på de sorterte innholdsordene, og det kalles restklynger.

| | |
|---|---|
| Klynger | 1 748 (175 mønsterklynger, resten restklynger) |
| Skjema i mønsterklyngene | 13 472 (88,3 %) |
| De 300 største klyngene | 13 792 skjema (90,4 %) |

Restklyngene er små. Den største av dem har åtte kommuner.

Mønstrene er kontrollert ved stikkprøver av hver regel, og de er strammet inn etter feilfangster. Eksempler på slike feilfangster:
- «stilling» fanget «bestilling»;
- «bod» fanget «tilbod»;
- «tilskudd» fanget landbrukstilskudd;
- «innsyn» fanget overføring av helsejournal.

Noe støy er igjen i de største samleklyngene, særlig `kultur-tilskudd`, `tilskudd-annet`, `arbeidsgiver-internt`, `skole-generell` og
`kontaktskjema`.

## Hjemmel per klynge: to linser

Klyngene vurderes med to linser:
- **Mønsterlinsen** er skrevet for hånd i `klyngeregler.py`. Hver regel har myndighetsutøvelse (ja, nei eller uavklart), paragrafer med ELI og
  eId, og en grunnlagstekst. Alle paragrafene er slått opp i `rettskilde_noder`.
- **KI-linsen** er HostYourAI med modellen DeepSeek-V4-Flash, brukt på de 300 største klyngene. Den arbeider i to steg:
  - Steg A tar ti klynger per kall. For hver klynge avgjør den myndighetsutøvelse og velger høyst tre lover fra katalogen over lover og
    forskrifter i korpuset som står i `ALIAS`.
  - Steg B tar én klynge per kall. Den velger paragraf blant overskriftene i de valgte lovene, og den kan bare velge paragrafer som finnes i
    korpuset.

  Svarene ligger i `ki-svar.json`, med instruks, tokens og kostnad. Kjøringen hadde 232 kall og kostet **0,22 €**. To kall feilet og står med
  `feil`.

**Resultat for de 300 største klyngene:**

| | Klynger |
|---|---|
| Myndighetsutøvelse | 180 ja, 88 nei, 32 uavklart |
| Med hjemmelsforslag | 162 |
| Tillit høy (begge linsene på samme paragraf) | 92 |
| Tillit middels (bare mønsteret, eller samme lov men ulik paragraf) | 21 |
| Tillit lav (bare KI-linsen, eller uenige om loven) | 49 |

**Vurdering av forslagene:**
- **Høy tillit (92 klynger).** Forslagene holder god kvalitet. Paragrafene er kontrollert for hånd mot korpuset, og KI-linsen kom til den samme
  uavhengig. Gruppen dekker bevillinger, byggesak, matrikkel, barnehage, skole, parkeringskort, motorferdsel, eiendomsskatt, gravemelding og
  kommunal bolig.
- **Middels tillit (21 klynger).** Forslagene er stort sett riktige, men KI-linsen svarte ikke eller valgte en nabo-paragraf.
- **Lav tillit (49 klynger).** Forslagene må vurderes:
  - 35 av dem er bare KI-forslag. Noen er gode, for eksempel kvalifiseringsprogram (sosialtjenesteloven § 29), læreplass og prøvebo. Andre
    er feil. Søknad om boligtomt ble for eksempel knyttet til plan- og bygningsloven, men tomtesalg er privatrett.
  - 14 er mønsterforslag der KI pekte på en annen lov.

Klyngene som ikke er myndighetsutøvelse, er merket `nei`. De får ingen hjemmel, selv om KI foreslo en. Eksempler er kontaktskjema,
høringssvar, interne skjema og arbeidsgiverskjema, leie av lokaler, påmelding og tips.

**Uklart-lista.** `uklart` i `klynger.json` har 111 klynger til juristen. Årsakene er disse:
- bare KI-linsen har en hjemmel;
- myndighetsutøvelsen er uavklart;
- linsene er uenige;
- noden mangler i korpuset.

**Hull i korpuset:**
- Pasient- og brukerrettighetsloven § 2-1 a finnes ikke i korpuset. Derfor er helse- og omsorgsklyngene hjemlet i helse- og
  omsorgstjenesteloven §§ 3-1 og 3-2.
- Forurensningsforskriften er bare importert som referanse, så § 2-6 og §§ 12-4 og 15-1 har `i_korpus = false`.
- Motorferdselloven fra 2026 har ingen ikrafttredelse ennå, så den gamle loven fra 1977 er brukt.

## Lovreferanser i kilden

Kilden har ingen lovfelt. Referansene er derfor lest ut av skjemanavnene med en liste over lovnavn. Resultatet er 192 referanser i 190
skjema, og 148 av dem finnes i korpuset. Reglene som ble brukt:

| Regel | Referanser |
|---|---|
| Bare lovnavn | 96 |
| Lovnavn og paragraf | 62 |
| Paragraf uten lovnavn | 33 |
| Lovnavn og kapittel | 1 |

Referansene med paragraf uten lovnavn har ikke `eli`. Ett eksempel er «fritak for eigedomsskatt etter § 7». Loven går fram av
sammenhengen, og klyngen gir hjemmelen, men skriptet gjetter ikke loven ut fra navnet.

## Slik lages filene på nytt

Kjør `python data/fasit/skjema/forarbeid/kommune_tjeneste/lag.py` fra roten av repoet. På Windows trengs `PYTHONIOENCODING=utf-8`.
Skriptet bruker `podman exec` mot containeren `regel-ide-postgres-1` og bare SELECT i en `begin read only`-transaksjon. Det trenger ingen
testkopi og ingen Python-pakker utover standardbiblioteket.

Valg:
- `--dekning` skriver bare dekningstall og restklyngene.
- `--uten-ki` bruker bare svarene som ligger i `ki-svar.json`.

KI kalles bare for klynger som mangler i `ki-svar.json`. Nøkkelen leses fra user-secrets (`RegelIde:KiAgent:*`) og skrives aldri ut.
Taket er 5 €.

Enhetsregisteret er brukt én gang, for Herøy. Oppslaget står i `DOMENEFASIT` i `lag.py` med dato.

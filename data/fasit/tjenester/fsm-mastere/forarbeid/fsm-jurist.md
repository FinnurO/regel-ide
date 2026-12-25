# Juristangrep på kandidatlistene for fylkeskommunen og statsforvalteren

Dato: 2026-12-25.

En uavhengig juristagent fikk bare kandidatfilene og leseverktøyene, ikke konklusjonene mine. Den leste korpuset lokalt (lp.py, finn.py og SELECT) og brukte ikke lovdata.no. Den kontrollerte rundt 45 FK-kandidater og 55 SF-kandidater.

Rettingene ligger i fsm-arbeid/rett.py. JSON-filene er bygd på nytt med dem. Hver kandidat som er endret, har feltet `jurist_funn` med funn-id-ene. Disse funnene er stikkprøvekontrollert mot korpuset: SF-01 (delegeringen i 2024/2873 gjelder Digdir), SF-05 (førerkortforskriften vedlegg 1 § 7) og FK-11 (selforskriften § 6).

## Hovedbildet

- Rundt ti hjemler var feil. Tre av dem var alvorlige:
  - sf:teieplikt: feil delegering.
  - sf:klage-miljo: forurensningsloven § 85 og vannressursloven § 64 bærer ikke en klage til statsforvalteren.
  - sf:kantvegetasjon: delegeringen gjelder oppfølging, ikke fritak.
- «Kan»-hjemler var merket som plikt. Etter retting er det 10 kompetanser hos FK og 15 hos SF.
- Fem kandidater var merket hjemmel_usikker selv om hjemmelen fantes: kystsel, akvakultur, førerkort, psykisk helsevern og RMP.
- 2 lovpålagte FK-oppgaver og 13 SF-oppgaver manglet. De fleste SF-oppgavene var klager, og flere gjaldt barnelova og opplæringsforskrifta.

## Funn og hva som er gjort

### Fylkeskommunen

| Funn | Kandidat | Retting |
|---|---|---|
| FK-01 | fk:vgo-vurdering | Forskr. § 9-22 tredje ledd (fritak i fremmedspråk) er SFs oppgave. Er unntatt i hjemmelen; ny sf:fritak-framandsprak. |
| FK-02 | (ny) | Ny master fk:godkjenning-bestatt (forskr. § 5-11, § 14-6). Skjemaene er flyttet dit. |
| FK-03 | fk:vgo-inntak | Skjemaene er plassert på nytt: avbrudd i læretid går til lærekontrakt, fravær og YFF til vurdering, avbrudd til OT, kombinasjonsklasse til overgang, «annen skole enn nærskole» og yrkessjåfør til feil gruppe. Masteren har nå 60 skjema, mot 82 før. |
| FK-04 | fk:skoleskyss | Lagt til § 9-2, § 21-1 tredje ledd og SFs påleggsrett i § 28-7. |
| FK-05 | fk:vgo-bortvising-skolebyte | Lagt til § 20-4. Merknad om at påkrevd lokal forskrift bare gjelder bortvising. |
| FK-06 | fk:dokumentasjon | Hjemmelen er byttet til forskr. § 9-54. Klagen på prøve er flyttet til fagprøve. |
| FK-07 | fk:fagprove | EASA er flyttet til feil gruppe og kontinueringseksamen til fagskole (eier). Prøvenemndskjemaene (ID-kort, reise, egenerklæring) er interne. Klageinstansene i forskr. §§ 10-9 og 10-10 er lagt inn som handlinger. |
| FK-08 | fk:realkompetanse | Snevret inn til § 18-8 andre ledd og § 18-3 andre ledd. RKV-skjemaene er flyttet til vaksne-vgo. |
| FK-09 | Flere | Skjemaene er plassert på nytt. Integreringsloven § 11 er lagt til fk:karriere (MANGEL-FK2). |
| FK-10 | fk:kml-dispensasjon | Delt i to: § 15a for vedtaksfredet (kompetanse) og § 8 for automatisk fredet (ny master). Begge er delegert_statlig og usikre fordi delegeringsforskriften 1990/351 er tom i korpuset. |
| FK-11 | fk:kystsel | Hjemmelen er funnet: forskrift 2009/12/22/1745 §§ 6, 8, 9, 10 og 13. Endret til kompetanse og forskrift_tillagt, ikke lenger usikker. |
| FK-12 | fk:akvakultur | Hjemmelen er funnet: laksetildelingsforskriften §§ 3-1 og 7-1, og forskriften om andre arter § 9. Ny master for klarering av lokalitet (kap. 8). |
| FK-13/14 | Tilretteleggingsmidler, kml-tilskudd, friluftsliv | Én regel for alle tre: der forskriften legger vedtaket til FK, er myndighetskilden forskrift_tillagt. Feil merknad om SF er fjernet. |
| FK-15 | fk:kollektiv | Endret til **kompetanse**: § 22 gir finansieringsansvar med fritt skjønn. § 33 (tilleggsavgift) er tatt ut. Kontaktskjema for bysykkel, chatbot og hittegods er interne. |
| FK-16 | fk:veg-* (6) | Nivået er satt til lokal_forskrift_mulig, fordi FK kan legge vegstyremakten til Statens vegvesen eller kommunen (§ 9 andre ledd). Reklame (§ 33 «kan») er kompetanse. veg-skilt er usikker. Teknisk plangodkjenning har fått hjemmel i § 40. |
| FK-17 | fk:tannhelse-prioritert | Nivået er satt til lokal_forskrift_mulig (§ 2-2, § 1-3 g). Innsynsskjemaet er flyttet til aktørplikt. Klagen er lagt til SF. |
| FK-18 | fk:fisk-utsetting | Endret til kompetanse. Ny master fk:innlandsfisk-uttak (innlandsfiskeforskriften § 4, § 5), og skjemaene for «fisketillatelse» er flyttet dit. |
| FK-19 | fk:kml-undersoking | Usikker, fordi forskriften om myndighet etter kml. § 28 ikke er i korpuset. |
| FK-20 | fk:fagskole | Er nå «tilskudd til fagskoler» (§ 29, 5 skjema). § 3 er intern (ny fk:fagskole-tilbod). 31 studentskjema er flyttet til tilleggstypen fk-t:fagskole-eigar. |
| MANGEL-FK1 | (nye) | fk:vgo-samisk (§ 6-2) og fk:vgo-teiknsprak-punktskrift (§ 6-3, § 6-4). |
| MANGEL-FK7 | | Viltfond (viltressursloven § 9). Ikke tatt inn, fordi disponeringsreglene ikke er lest. |

### Statsforvalteren

| Funn | Kandidat | Retting |
|---|---|---|
| SF-01 | sf:teieplikt | Hjemmelen er byttet til strpl. § 118 og tvl. § 22-3, med delegeringene 2012/955, 2024/1377, 2022/1304 kap. II og 2012/474. |
| SF-02 | sf:klage-miljo | Fjernet: forurl. § 85 og vrl. § 64. Lagt til: nml. § 18. Forurensningsdelen er usikker (forurensningsforskriften kap. 41 er ikke i korpuset). |
| SF-03 | sf:kantvegetasjon | Fritaksmasteren er beholdt fordi SF publiserer skjemaene, men den er merket usikker. Delegeringen 2025/2429 står nå som hjemmel for oppfølging og sanksjoner. |
| SF-04 | sf:laksefiske | Bygd om rundt forskrift 797 § 6 og 798 §§ 5 og 7: kompetanse, og lokal_forskrift_mulig fordi SF fastsetter anadrom strekning og fredningssoner. Registrering og fangst er flyttet til sf:laksefiske-registrering (statlig, Miljødirektoratet etter forskrift 2026/859 § 3). |
| SF-05 | sf:forerkort-helse | Hjemmelen er funnet: førerkortforskriften vedlegg 1 § 7. Ikke lenger usikker. |
| SF-06 | sf:klage-phvl | Hjemmelen er byttet til § 3-1 og § 4-4 a. § 1-7 er fjernet (den gjelder advokat). |
| SF-07 | sf:rmp-forskrift | Delegeringen 2018/1751 er bekreftet. Ikke lenger usikker. |
| SF-08 | sf:ekteskap-samtykke | Delt i fire kompetansemastere (§§ 2, 3, 4 og 7; § 4 er sentralisert) og ny sf:klage-provingsattest (§ 10). Skjemaet for skiftedokumentasjon er ikke plassert (§ 8 har ingen SF-hjemmel). |
| SF-09 | sf:anerkjenne-ekteskap | Lagt til § 18 c. Endret til kompetanse. |
| SF-10 | Askespredning, privat gravsted, utenlandsk skilsmisse, skadefelling | Endret til kompetanse («kan»). |
| SF-11 | sf:gravplass-styring | Hjemlene er rettet til §§ 4, 21 og 25. Ny sf:klage-gravplass (§ 24) som teller. |
| SF-12 | sf:partistotte | Lagt til § 12 fjerde ledd. |
| SF-13 | sf:skogfond | Ny sf:skogfond-fritak (skogbrukslova § 14). Rentemidler er beholdt, men usikker. Skogbrukslova § 21 er lagt til sf:klage-landbruk. |
| SF-14 | sf:avfallsanlegg | Usikker (forurensningsmyndigheten er ikke kontrollert). |
| SF-15 | sf:verneomrade | Ny nivåverdi `omradeforskrift_kongen`. Snøskuterløyper er flyttet til feil gruppe (kommunen). |
| SF-16 | sf:lovlighetskontroll | Endret til styring med målgruppe folkevalgte, teller ikke. |
| SF-17 | sf:klage-opplaering | Unntaket for gjesteelev og inntak (FKs klagenemnd) er lagt inn. Feil skjema er flyttet til intern. |
| SF-18 | sf:tvang-hol9 | Lagt til § 9-11. |
| SF-19 | sf:klage-plan-bygg | Unntaket for områderegulering og vindkraft er lagt inn. |
| SF-20 | sf:trossamfunn | Merknad om at fordelingen mellom Agder og ØBOA bare følger av hovedinstruksen. |
| MANGEL-SF | 11 nye | Tvangskraft for foreldreavtale (bl. § 55 / ny § 14-1); klage på opplysningsrett (bl. § 47 / ny § 6-12); klage på tannhelse (§ 2-3); klage på avkjørsel fra riksveg (vegl. § 11); klage etter integreringsloven (§ 47); fritak fra karakter i fremmedspråk (forskr. § 9-22); eksamen i utlandet (§ 9-35, Agder); godkjenning av ugyldig ekteskap (§ 16, sentralisert); utsetting av fisk (utsettingsforskriften § 2 tredje ledd); innlandsfisk-løyve (§§ 3 og 5); klage etter friluftsloven (§ 24). Klage etter skogbrukslova og gravplassloven er dekket under SF-11 og SF-13. |

## Hvor jeg avviker fra juristen

- **FK-03.** Skjemaene for «mer opplæring» ligger fortsatt under inntak, fordi inntaksvedtaket er resultatet. Juristen ville flytte bare skjemaet for voksne, og det er gjort.
- **FK-16.** Bare § 33 er endret til kompetanse. For de andre vegløyvene er konvensjonen at søknad krever avgjørelse og at det er plikt. Juristen ba om én konvensjon for alle løyveordninger, og det er et spørsmål til Johann (se notatet).
- **SF-03.** Fritaksmasteren er ikke gjort om til en oppfølgingsmaster, fordi statsforvalterne faktisk publiserer fritaksskjema. Den er merket usikker til vassdragsmyndigheten er avklart.

## Hva juristen ikke kunne kontrollere

Disse kildene mangler i korpuset:
- skiltforskriften;
- forurensningsforskriften kap. 41;
- forskriften om faglig ansvarsfordeling etter kulturminneloven;
- innholdet i delegeringen 1990/351;
- hovedinstruksen, som sentraliseringen for gravplass og privat gravsted bygger på.

Alle kandidater som hviler på disse kildene, er merket `hjemmel_usikker`.

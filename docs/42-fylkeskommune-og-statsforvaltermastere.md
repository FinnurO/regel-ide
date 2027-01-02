# 42. Mastertjenester for fylkeskommunene og statsforvalterne

[Ny, byggesaken 2026-12-25] Status: bygget, ikke flettet. Alt er maskinelt foreslått og ingenting er godkjent av et menneske. Samme modell
som kommunemasterne i [docs/41](41-kommunale-mastertjenester.md), generalisert til `gjelder_forvaltningsniva` = `fylkeskommune` og
`statsforvalter`.
[ENDRET, prosjekteierens avgjørelse 2026-12-25] Oslo kommune er medlem av gruppen «fylkeskommunene» i tillegg til «kommunene», så gruppen har
15 medlemmer (§3).

## 1. Formål

Fylkeskommunene og statsforvalterne har, som kommunene, lovpålagte tjenester med samme formål og resultat i hele landet. Hver tjeneste
beskrives én gang som en master for gruppen, og det regionale står som variasjonsnivå på masteren og som avvik på enhetens instans. For
statsforvalterne kommer to ting i tillegg: statsforvalteren er klageinstans for vedtak fra kommunene og fylkeskommunene, og noen oppgaver er
lagt til ett eller noen få embeter for hele landet.

## 2. Bindende avgjørelser (koordinatoren, 2026-12-25)

1. **Klage som handling.** Statsforvalteren som klageinstans er en handling under førsteinstansens master. Klageinstansen markeres med
   `tjeneste_premisser` (rollen «klageinstans») mot en klagekant. Unntak: der statsforvalteren selv er førsteinstans, er saken en egen master.
2. **Tjenester mot kommunene** (tilsyn, lovlighetskontroll, garantier, gravplassvedtekter og lignende) får målgruppen «kommuner» og telles for
   seg (`teller = kommuner`).
3. **Kompetanser telles for seg.** For løyver: har søkeren rett når vilkårene er oppfylt, er det plikt. Har myndigheten fritt skjønn, er det
   kompetanse.
4. **TT er en tilleggstype.** Kollektivtransport er en kompetanse (yrkestransportlova § 22).
5. **Fagskoler:** skjemaet registreres på institusjonen hvis den finnes som egen virksomhet i registeret, ellers på fylkeskommunen med en
   merknad.
6. **Sentraliserte oppgaver** får én master og en liste over embetene oppgaven er lagt til (`sentralisert.embeter`). Bare de embetene får
   instans. Et annet embete som publiserer skjemaet, får ikke instans.
7. **Kilder som mangler i korpuset:** hjemmelen settes som usikker (`hjemmel_usikker`), og den er aldri sikker i målingen.
8. [Ny, prosjekteierens avgjørelse 2026-12-25] **Oslo kommune i begge grupper.** Oslo kommune er medlem av fylkeskommunene i tillegg til
   kommunene. Hjemmelen er kommuneloven § 3-1 første ledd.

Der juristagenten er uenig i en avgjørelse ut fra lovteksten, står det på uklarhetslista (§8). Ingenting er endret stille.

## 3. Fasitfilene og generatoren

| Fil | Innhold |
|---|---|
| `data/fasit/tjenester/fylkeskommune-mastere.json` | 33 lovpålagte (alle mot innbyggere og virksomheter), 21 kompetanser [ENDRET, måling 5 2026-12-26: `fk:akvakultur-lokalitet` er kompetanse], 11 tilleggstyper, 7 kandidater tatt ut, 1 flyttet (`flyttede`: `fk:veg-skilt` til Statens vegvesen, §9). 0 usikre hjemler. |
| `data/fasit/tjenester/statsforvalter-mastere.json` | 30 lovpålagte (23 mot innbyggere og virksomheter, 7 mot kommunene), 26 kompetanser (2 mot kommunene), 2 tilleggstyper, 21 klager som handling, 4 tatt ut, 12 sentraliserte. 3 usikre hjemler (§9). |
| `data/fasit/tjenester/skiltforskriften.json` | [Ny, oppfølgingen av #607 2026-12-25] Statens vegvesens tjeneste for serviceskilt (tidligere `fk:veg-skilt`), importert med tjenestefasit-importen som en instans eid av Statens vegvesen. |
| `data/fasit/tjenester/fsm-mastere/skjema-<nivå>.json` | Skjemaene i kilden (646 og 440) med eier og klynge. |
| `data/fasit/strukturmodell/fsm-klager/kanter.json` | 9 nye klagekanter (statsforvalter → kommune eller fylkeskommune), oppdagelseskilde `fasit:fsm-klager:kNN`. |
| `data/fasit/tjenester/fsm-mastere/maling.json` | Gjeldende måling per mål og status per master (`presisjon/samle_maling.py`). |

`fsm-mastere/lag_fsm_mastere.py` lager fasitfilene fra forarbeidet (`forarbeid/`), avgjørelsene (`rettelser.json`) og rettingsrundene
(`rettingsrunde/svar-*.json`; senere filer overstyrer: `svar-korpushull.json`, `svar-oppfolging-607.json` og `svar-maling-4.json` sist).
[Ny, oppfølgingen av #607 2026-12-25] `rettelser.json` har også `flyttede` (masteren tas ut av gruppen, klyngene får grunnen), `nye_mastere`
(mastere som ikke er i forarbeidet: `sf:digital-gravferdsmelding`) og `klager[…].ny_kandidat` (en klage som ikke er i forarbeidet:
`sf:klage-tvang-hol9`). `rettingsrunde/svar-monstre.json` har mønsterrettingene for skjemakoblingen (regex over klyngenavnet, eventuelt bare
klynger som alt er tildelt et mål); de går foran klyngerettingene, og fasitfila viser hvilke klynger hvert mønster traff (`skjemaregler.monstre`). En post i `kontroll` kan være en paragraf
(`[eli-del, paragraf]`) eller en node uten paragraf (`{eli, eid}`): et ledd eller punkt i et delegeringsvedtak med romertallskapitler, eller et
punkt i et statlig dokument fra `data/kilder/raw-statlig` (rundskriv T-3/12). Nodene i de statlige dokumentene finnes fra tekstfila, så
fasiten kan genereres før dokumentet er importert. `lag_tildelingseksempler.py` lager eksemplene testen bruker for å sjekke at
tildelingen er lik i C# og Python (`kommune-mastere/tildeling.py`).

**Reproduserbar** [Ny, 2026-12-26]. I #617 ga generatoren et annet resultat mot den delte basen enn i repoet, og
`statsforvalter-mastere.json` og `kanter.json` ble lappet for hånd. Årsaken var cachen med lovtekst (`forarbeid/cache`, gitignorert), som
hjemmelskontrollen leser. Den var tom i en ny worktree og ble bare fylt når noen kjørte `prefetch.py` for hånd. En fil som manglet, ga stille
statusen `ikke_i_cache` og dermed `hjemmel_usikker`, og en fil som fantes, ble aldri fornyet. Med tom cache ble 51 mastere hos fylkeskommunene
og 50 hos statsforvalterne usikre. Skjemalista (`skjema-statsforvalter.json`) var heller ikke laget på nytt etter rettingen av
skjemakoblingen, så petroleumsradene sto fortsatt under hvert embete.
- `forarbeid/sjekk.py` → `sikre()`: generatoren henter selv alle filene kontrollen trenger, med én SELECT (`md5(akn_xml)` per ELI). Den henter
  bare de som mangler eller er endret i korpuset. En ELI som ikke er i korpuset, får statusen `ikke_i_korpus` (usikker), ikke en stille feil.
  `prefetch.py` kaller samme funksjon.
- `REGELIDE_DB` velger basen (standard `regelide`, alltid en lesetransaksjon), `FSM_CACHE` velger cachemappa, og `--ut <mappe>` skriver alle
  utdata dit i stedet for i repoet.
- `python data/fasit/tjenester/fsm-mastere/sjekk_reproduserbar.py` kjører generatoren to ganger i midlertidige mapper (tom cache og vanlig
  cache, ulik `PYTHONHASHSEED`) og sammenligner byte for byte med hverandre og med repoet. Ved avvik viser den diffen og gir exit 1.
  Rett etter regenereringen var alle sju filene like. Kjøretid: under ett minutt.
- `GruppemasterTests.Skjemalista_og_tellerne_er_generert_fra_rapporten_i_repoet` sjekker at skjemalista og tellerne er laget fra rapporten
  for skjemakoblingen som ligger i repoet. Testen feiler på filene fra #617.
- Regenereringen endret bare det forventede: petroleumsradene ligger hos Statsforvalteren i Rogaland, gravferdsmeldingen hos Statsforvalteren
  i Vestfold og Telemark (`enheter_med_skjema` 2 → 1 for `sf:digital-gravferdsmelding`, telleren 13 → 14), og `sf:klage-landbruk` har ikke
  lenger usikker hjemmel (lappen i #617 kom fra en delvis cache).

**Variasjonsnivå:** samme fire verdier som for kommunene, men i visningene heter de «Lik i hele landet», «Regionalt skjønn», «Kan ha regional
forskrift» og «Skal ha regional forskrift». [ENDRET, måling 5 2026-12-26] FK: 26 lik, 15 skjønn, 11 mulig, 2 påkrevd (skoleskyss er «mulig»). SF: 30 lik,
23 skjønn, 2 mulig, 1 påkrevd (privat gravsted er «lik», fordi oppgaven er lagt til ett embete). [ENDRET, kontrollmåling 6 2026-12-26] SF: 29 lik,
25 skjønn, 1 mulig, 1 påkrevd (privat gravsted og laksefiske er regionalt skjønn).

**Oslo kommune** [ENDRET, prosjekteierens avgjørelse 2026-12-25, avgjørelse 8] har fylkeskommunale oppgaver, men står med forvaltningsnivået
`kommune` i registeret, og det er ikke endret. Oslo er i stedet et **ekstra gruppemedlem** på organisasjonsnummeret (958935420): gruppen
«fylkeskommunene» er forvaltningsnivået `fylkeskommune` (14) og Oslo kommune, i alt 15. Oslo er fortsatt i gruppen «kommunene».
- Hjemmelen er kommuneloven § 3-1 første ledd («Hvert fylke unntatt Oslo utgjør en fylkeskommune»). At Oslo kommune har fylkeskommunens
  oppgaver, står i særlovene, ikke i kommuneloven (#464).
- **Ikke en M-kant til klassen fylkeskommune.** Kompetanse via klasse (`KompetanseViaKlasseTjeneste`) følger alle M-kanter uten å lese
  avgrensningen, så en M-kant ville gitt Oslo kommune alle fylkeskommunens kompetanser i hele korpuset. Det er spørsmålet i #464, som ikke
  er avgjort. Medlemsregelen for klassen (`omraderegister_fylkeskommune`, Oslo som unntak) er uendret. Tilhørigheten gjelder bare
  mastergruppen.
- Forvaltningsdatabasen er ikke hjemmel, og den har ingen egen klasse for Oslo som fylkeskommune.
- Listen står i koden (`Masteroppsett.EkstraMedlemmer`, `Masteroppsett.OsloKommune`) og i `rettelser.json` (`gruppe_ekstra_medlemmer`). Generatoren
  skriver `gruppe_medlemmer` (regel, ekstra medlemmer og alle medlemmer lest fra den delte basen) og `teller.medlemmer` i fasitfilene.
  `GruppemasterTests` sjekker at listene er like.
- **Skjema:** et skjema Oslo kommune eier i kilden for fylkeskommunene, tildeles fylkeskommunemasterne (ikke «utenfor gruppen»). Ingen av
  kildene har skjema fra Oslo kommune i dag (Oslo er et hull i kilden), så ingen skjema er tildelt.

## 4. Koden

- `Masteroppsett` (`src/RegelIde.Data/Kommunemastere.cs`) samler det som skiller gruppene: forvaltningsnivå, fasitfil, forslagsregel,
  instansprefiks, tilleggsområde og endepunkt (`Masteroppsett.Kommune`, `.Fylkeskommune`, `.Statsforvalter`, `For(niva)`).
  `KommunemasterTjeneste.MastereAsync` og `InstanserAsync` tar oppsettet som valgfri parameter; uten oppsett gjelder kommunene som før.
  [ENDRET, prosjekteierens avgjørelse 2026-12-25] `EkstraMedlemmer` er medlemmer utover forvaltningsnivået (Oslo kommune i fylkeskommunene).
  `Medlemmer(...)`, `ErMedlem(...)` og `GrupperFor(virksomhet)` brukes i instansene (eier i gruppen), dekningen (antall i gruppen) og
  aktørsiden.
- `GruppemasterTjeneste` (`src/RegelIde.Data/Gruppemastere.cs`) legger til det som er nytt:
  - **Klageinstans:** for hver klage og hver del finnes klagekanten (på `kantfil_kilde`, ellers typekode `klage` + fra- og til-begrep +
    `hjemmel_eid`). Er det ikke nøyaktig ett treff, blir det et hull. Premisset legges på hver av førsteinstansens mastere (også kommunemastere).
  - **Sentraliserte oppgaver:** instans hos embetet (orgnr) med kilden `<instansprefiks><id>`. Et embete som ikke står i korpuset, gir et hull
    og ingen instans (`sf:ekteskap-tidlegare`, `sf:ugyldig-ekteskap-godkjenning`).
  - [Ny, oppfølgingen av #607 2026-12-25] **Flyttede mastere** (`GruppeFlyttet`, fasitfila `flyttede`): masteren blir `historisk`, og
    forslag som venter, settes til `Erstattet` med «Trukket: <grunn>» i grunnlaget (`BehandletAv` er null: maskinen har trukket dem, ikke
    avvist). En master eller et forslag et menneske har godkjent eller avvist, og instanser av masteren, røres ikke; de står som hull.
  - **Skjemafilteret:** et skjema hos et annet embete enn det oppgaven er lagt til, utelates. I direkte modus flyttes det til embetet når
    nøyaktig ett embete er tildelt.
- `GET /api/kommunetjenester/mastere/{id}/dekning` og `GET /api/kommunetjenester/kommuner/{virksomhetId}` gjelder nå alle tre gruppene.
  Svaret for en virksomhet har feltet `gruppe`. Sentraliserte mastere telles ikke som manglende hos et embete de ikke er lagt til.
  [ENDRET, prosjekteierens avgjørelse 2026-12-25] Svaret har også `grupper` (alle gruppene, eget forvaltningsnivå først) og `medlemsgrunn`
  (for et ekstra medlem). `?gruppe=fylkeskommune` velger gruppen for en virksomhet som er medlem av flere. Dekningen for en
  fylkeskommunemaster teller 15.

- [ENDRET, oppfølgingen av #607 2026-12-25] `Presisjonsporten` regner nedre Wilson-grense eksakt av riktige og n. Registeret lagrer to
  desimaler, og 54/60 (eksakt 0,7985) står der som 0,80; uten endringen ville porten ha sluppet fylkeskommunenes skjemakobling gjennom.
  [ENDRET, måling 5 2026-12-26] Etter måling 5 (58/60, eksakt 0,886) slipper porten fylkeskommunenes skjemakobling gjennom, og
  `/instanser` lager koblinger for begge gruppene.

## 5. Endepunktene og kallrekkefølgen

Tørrkjøring er standard; `?skriv=true` skriver. Idempotente. Ukjent nivå gir 400.

| Kall | Gjør |
|---|---|
| `POST /api/fasit/kantfil/import?fil=fsm-klager` | De 9 klagekantene som forslag. |
| `POST /api/gruppetjenester/{nivå}/mastere` | Masterne, kompetansene og tilleggstypene med regelverksreferanser. For statsforvalterne også klageinstans-premissene og instansene for de sentraliserte oppgavene. |
| `POST /api/gruppetjenester/{nivå}/instanser` | Skjemaene til masterne. Under presisjonsterskelen: forslag i `handling_masterforslag` (`Regel = <nivå>-mastere:<regel>`). Over: instans per enhet og master og koblinger. |

**Kallrekkefølgen mot den delte basen** (av koordinatoren etter fletting; API mot `regelide`, hvert kall som tørrkjøring, `skriv=true` og
kontroll). Kjørt i testkopien `regelide_test` 2026-12-25 (API på 5391), med tallene som ventes:

1. Ingen ny migrasjon (siste er `20261224213801_ForslagErstattet`, som alt er på master).
   - Korpushull-runden: `POST /api/kilder/statlig-dokument/import?fil=kld-rundskriv-T-3-12.json` (tørrkjøring), så `&torrkjoring=false`
     (rundskriv T-3/12, 20 noder; se §9). Kjøres før trinn 5, ellers står hjemlene til rundskrivet som hull. Prøvd i testkopien
     2026-12-25 (API på 5394), der masterne fantes fra før: importen «opprettet», 20 noder, kontroll «uendret». Deretter trinn 4 med
     1 oppdatert og 65 uendret (190 regelverksreferanser), og trinn 5 med 9 oppdatert og 48 uendret (181 regelverksreferanser, 11 til
     T-3/12). Kontrollen gir 0 oppdatert for begge.
2. `POST /api/fasit/kantfil/import?fil=fsm-klager`: 9 nye; kontroll 9 finnes.
3. `POST /api/kommunetjenester/mastere` (tørrkjøring er nok): 0 nye, 0 oppdaterte, 213 uendrede. Kommunemasterne må finnes før
   klageinstans-premissene.
4. `POST /api/gruppetjenester/fylkeskommune/mastere`: 66 opprettet (34 lovpålagte, 21 kompetanser, 11 tilleggstyper, 189 regelverksreferanser);
   kontroll 66 uendret.
5. `POST /api/gruppetjenester/statsforvalter/mastere`: 57 opprettet (30, 25, 2; 151 regelverksreferanser), klageinstans 11 kanter og 45 nye
   premisser (10 fantes fra før), sentraliserte 14 instanser hos embetene og 2 hull; kontroll 57 uendret, 55 premisser finnes, 14 instanser
   finnes. Tørrkjøringen før skrivingen viser 11 hull for de sentraliserte, fordi masterne ikke finnes ennå; det er ventet.
6. `POST /api/gruppetjenester/fylkeskommune/instanser`: modus forslag, 646 skjema, 443 tildelt, 203 ikke tildelt, 447 nye forslag;
   kontroll 447 finnes.
7. `POST /api/gruppetjenester/statsforvalter/instanser`: modus forslag, 424 skjema (16 utelatt fordi oppgaven er lagt til et annet embete),
   266 tildelt, 151 ikke tildelt, 7 utenfor gruppen, 293 nye forslag; kontroll 293 finnes.
8. Nettsiden: `python nettside/tools/eksporter-gruppetjenester.py` (leser bare repoet).
9. [Ny, prosjekteierens avgjørelse 2026-12-25, Oslo i fylkeskommunene] Ingen migrasjon og ingen nye mastere. `POST /api/gruppetjenester/fylkeskommune/instanser`
   som tørrkjøring: ventet 0 nye forslag og 0 utenfor gruppen, fordi kilden ikke har skjema fra Oslo kommune. Skriv bare hvis tørrkjøringen
   viser noe nytt. Kontroll: `GET /api/kommunetjenester/mastere/{id}/dekning` for en fylkeskommunemaster gir `kommunerIAlt` 15, og
   `GET /api/kommunetjenester/kommuner/{Oslo kommune}?gruppe=fylkeskommune` gir gruppen `fylkeskommune`. Kjørt i testkopien 2026-12-25
   (API på 5393, `kommune-mastere/kjoring-testkopi/oslo-iks-kilde/`): fylkeskommunene 646 skjema, 443 tildelt, 0 utenfor, 0 nye forslag,
   447 finnes; statsforvalterne 0 nye forslag, 293 finnes; dekningen 15; Oslo kommune med gruppene `kommune` og `fylkeskommune`.

10. [Ny, oppfølgingen av #607 2026-12-25] **Serviceskilt til Statens vegvesen, måling 4 og rettingene.** Ingen migrasjon. Kjørt i en ny
    testkopi `regelide_test` 2026-12-25 (API på 5391, uten KI); svarene ligger i `fsm-mastere/kjoring-testkopi/oppfolging-607/`. Hvert kall
    som tørrkjøring, skriving og kontroll:
    1. `POST /api/fasit/kantfil/import?fil=fsm-klager`: 1 ny (k10, helse- og omsorgstjenesteloven § 9-11 første ledd), 9 finnes; kontroll 10 finnes.
    2. `POST /api/fasit/tjenester/import?fil=skiltforskriften.json` (tørrkjøring), så `&torrkjoring=false`: 1 opprettet (instans hos Statens
       vegvesen, 2 hjemler, 1 premiss koblet til den eksisterende K-kanten vedtak på § 29 nr. 1, 0 nye kanter); kontroll «oppdatert», ingen nye.
    3. `POST /api/kommunetjenester/mastere` (tørrkjøring): 213 uendrede.
    4. `POST /api/gruppetjenester/fylkeskommune/mastere`: 1 oppdatert (fk:dokumentasjon), 64 uendret; flyttede: 1 tatt ut (`fk:veg-skilt`
       historisk) og 5 forslag trukket; kontroll 65 uendret, 1 allerede ute, 0 trukket.
    5. `POST /api/gruppetjenester/statsforvalter/mastere`: 1 opprettet (sf:digital-gravferdsmelding), 6 oppdatert, 51 uendret (193
       regelverksreferanser); klageinstans 1 ny (sf:klage-tvang-hol9 på kommunemasteren `ho-tvang-utviklingshemming`), 55 fantes;
       sentraliserte 1 ny instans (Statsforvalteren i Vestfold og Telemark), 14 fantes. Tørrkjøringen viser et hull for den nye masteren fordi
       den ikke finnes ennå; det er ventet. Kontroll 58 uendret, 56 premisser, 15 instanser.
    6. `POST /api/gruppetjenester/fylkeskommune/instanser`: modus forslag (54/60, nedre grense 0,7985), 646 skjema, 421 tildelt, 6 nye
       forslag, 419 finnes, 23 trukket (mønsterrettingene); kontroll 425 finnes.
    7. `POST /api/gruppetjenester/statsforvalter/instanser`: modus **kobling** (57/60, nedre grense 0,863), 432 skjema, 270 tildelt, 151 nye
       instanser og 7 eksisterende (sentraliserte), 296 koblinger, 286 forslag erstattet av koblingene og 7 trukket; 10 skjema ligger under
       en annen virksomhet i basen enn i rapporten (hull, instansen er lagt på aktøren i rapporten); kontroll 158 instanser og 296 koblinger finnes.
    8. Nettsiden: `python nettside/tools/eksporter-gruppetjenester.py`.

11. [Ny, måling 5 2026-12-26] **Måling 5 og rettingene etter kontrollmålingen.** Ingen migrasjon og ingen ny kantfil. Kjørt i en ny testkopi
    `regelide_test` 2026-12-26 (pg_dump av den delte basen, API på 5395, uten KI), slettet etterpå med `DROP DATABASE … WITH (FORCE)`. Svarene
    ligger i `fsm-mastere/kjoring-testkopi/maling-5/`. Hvert kall som tørrkjøring, skriving og kontroll:
    1. `POST /api/kommunetjenester/mastere`: 6 oppdatert, 207 uendret (333 regelverksreferanser); kontroll 213 uendret. De seks er
       kommunemasterne i kontrollmålingen (docs/41 §7).
    2. `POST /api/gruppetjenester/fylkeskommune/mastere`: 2 oppdatert (`fk:skoleskyss`, `fk:akvakultur-lokalitet`), 63 uendret (33 lovpålagte,
       21 kompetanser, 11 tilleggstyper, 190 regelverksreferanser); kontroll 65 uendret.
    3. `POST /api/gruppetjenester/statsforvalter/mastere`: 5 oppdatert, 53 uendret (192 regelverksreferanser); klageinstans 0 nye, 56 fantes;
       sentraliserte 0 nye, 15 fantes; kontroll 58 uendret.
    4. `POST /api/gruppetjenester/fylkeskommune/instanser`: modus **kobling** (58/60, nedre grense 0,886), 646 skjema, 421 tildelt, 198 nye
       instanser hos 11 fylkeskommuner, 425 nye koblinger og 425 forslag erstattet av koblingene; kontroll 198 eksisterende instanser, 425
       koblinger finnes, 0 nye.
    5. `POST /api/gruppetjenester/statsforvalter/instanser` (bare tørrkjøring): modus kobling, 0 nye instanser og 0 nye koblinger, 296
       koblinger finnes. Trenger ikke skrives.
    6. Nettsiden: `python nettside/tools/eksporter-gruppetjenester.py` og `python nettside/tools/eksporter-kommunetjenester.py`.

12. [Ny, kontrollmåling 6 2026-12-26] **Jordlova-runden og rettingene etter kontrollmåling 6.** Ingen migrasjon og ingen ny kantfil. Kjørt i en
    ny testkopi `regelide_test` 2026-12-26 (pg_dump av den delte basen, API på 5398, uten KI), slettet etterpå med `DROP DATABASE … WITH
    (FORCE)`. Svarene ligger i `fsm-mastere/kjoring-testkopi/kontroll-6/`. Kallene skal mot den delte basen i denne rekkefølgen:
    1. `POST /api/fasit/kantfil/import?fil=fsm-klager` (tørrkjøring): 0 nye kanter. Trenger ikke skrives.
    2. `POST /api/kommunetjenester/mastere`: 10 oppdatert, 203 uendret (164 lovpålagte, 13 kompetanser, 36 tilleggstyper, 344
       regelverksreferanser); kontroll 213 uendret. De ti er kommunemasterne i kontrollmåling 6 (docs/41 §7).
    3. `POST /api/gruppetjenester/fylkeskommune/mastere`: 65 uendret (190 regelverksreferanser); kontroll 65 uendret. Bare statusen per
       master er endret, og den ligger ikke i basen.
    4. `POST /api/gruppetjenester/statsforvalter/mastere`: 3 oppdatert (`sf:privat-gravsted`, `sf:laksefiske`, `sf:verneomrade`), 54 uendret
       (190 regelverksreferanser); klageinstans 0 nye, 57 fantes; sentraliserte 0 nye, 15 fantes; kontroll 57 uendret.
    5. `POST /api/gruppetjenester/fylkeskommune/instanser`, `…/statsforvalter/instanser` og `POST /api/kommunetjenester/instanser` (bare
       tørrkjøring): modus kobling, 0 nye instanser og 0 nye koblinger (425, 296 og 11 503 finnes). Trenger ikke skrives.
    6. Nettsiden: `python nettside/tools/eksporter-gruppetjenester.py` og `python nettside/tools/eksporter-kommunetjenester.py`.

## 6. Skjemakoblingen

Tildelingen er den samme som for kommunene (`tildeling.py` og `KommunemasterTjeneste.Tildel`), med skjemareglene i fasitfilene. En klynge
med flere mål bruker delte klynger (modus «alle»). Et skjema som hører til en klage, tildeles ingen master; grunnen sier hvilken klage
(`Klage: handling under førsteinstansens master (sf:klage-…)`), og nettsiden viser det under klagen. Under terskelen blir koblingene forslag.

## 7. Presisjonen

To juristagenter per mål, uavhengige, uten tilgang til hverandres svar eller rettingsrundene. Riktig = begge sier riktig; usikker teller som
feil. Terskel 0,9 og nedre grense (Wilson 95 %) 0,8. Utvalgene er felles for begge gruppene: 60 av de 110 masterne og 60 av de tildelte
skjemaene. Frøene er faste tall, ikke datoer (`presisjon/lag_utvalg.py`). Agentene leste korpuset med `presisjon/les.py` (bare SELECT).

| Mål | Måling 1 (frø 734211 / 518377) | Måling 2 (902157 / 376640) | Måling 3 (418093 / 660251) | Måling 4 (frø 583921) | Måling 5 (frø 847263) |
|---|---|---|---|---|---|
| Hjemmel og pliktart | 34/60 | **58/60, 0,97 (0,89–0,99), sikker** | ikke målt | kontroll 10/12 | kontroll 7/11 |
| Formål, resultat og målgruppe | 32/60 | **57/60, 0,95 (0,86–0,98), sikker** | ikke målt | kontroll 11/11 | kontroll 7/11 |
| Variasjonsnivå | 40/60 | 52/60, 0,87 (0,76–0,93) | **55/60, 0,92 (0,82–0,96), sikker** | kontroll 8/11 | kontroll 8/11 |
| Skjema til master (felles) | 44/60 av 808 | 54/60 av 766, 0,90 (0,80–0,95) | 54/60 av 735, 0,90 (0,799–0,953), under nedre grense | 111/120 (60 per gruppe) | |
| Skjema, fylkeskommunene | 36/41 (del) | | | 54/60 av 428, 0,90 (0,7985–0,95), under nedre grense | **58/60 av 421, 0,97 (0,886–0,991), sikker** |
| Skjema, statsforvalterne | 18/19 (del) | | | **57/60 av 280, 0,95 (0,863–0,98), sikker** | ikke målt |

- **Rettingsrunde 1** (etter måling 1): fire agenter gikk gjennom alle 110 masterne, én alle 638 skjemaklyngene (76 endret). 22 mastere fikk ny
  pliktart, nesten alle fra plikt til kompetanse.
- **Rettingsrunde 2** (etter måling 2): nivået for alle 110 mastere (9 endret) og skjemaklyngene (27 endret), og de enige feilene.
- **Etter måling 3:** de enige feilene er rettet (`rettingsrunde/svar-maling-3.json`, `svar-klynger-3.json`). En master som er rettet etter
  målingen eller var feil i utvalget, står som usikker for det målet.
- **Skjemakoblingen holder ikke terskelen** (nedre grense 0,799), så den står som forslag. Per gruppe (delmengdene av det felles utvalget):
  fylkeskommunene 36/41, 0,88 (0,74–0,95); statsforvalterne 18/19, 0,95 (0,75–0,99). Begge er under nedre grense.

- [Ny, oppfølgingen av #607 2026-12-25] **Måling 4.** To nye juristagenter (G1, G2) uten tilgang til rettingsfilene målte alle masterne som
  ble rettet etter måling 3: de ni hos statsforvalterne fra #607, `fk:dokumentasjon` (fikk opplæringsforskrifta § 9-49), `sf:tvang-hol9`
  (klagedelen flyttet ut) og Statens vegvesens serviceskilt. Det er en kontrollmåling, ikke tilfeldig, og den endrer ikke regelpresisjonen,
  bare statusen per master (`maling.json`). Begge sa riktig om hjemmelen for 10 av 12, også serviceskiltene (skiltforskriften § 29 nr. 1);
  `sf:melding-bransje` og `sf:verneomrade` er usikre fordi kildene ikke er i korpuset. Nivået: `sf:verneomrade` hadde feil grunnlag (§ 62 i
  stedet for § 34), og `sf:tvang-hol9` tar med dispensasjon etter § 9-9 tredje ledd («kan i særlige tilfeller»), så nivået er nå regionalt
  skjønn. Disse er rettet etter målingen (`rettingsrunde/svar-maling-4.json`) og står som usikre.
- **Skjemakoblingen, måling 4:** først mønsterrettinger for hele feiltyper (M1–M5: landbrukstilskudd der kommunen vedtar, tvillinger av
  rettede klynger, unntak fra fellesfag som dokumentasjon etter § 9-49, prøvenemnda som intern, samlesider), så et nytt utvalg på 60 per gruppe
  (stratifisert, frø 583921) og to nye agenter per gruppe. Statsforvalterne holder terskelen, og `/instanser` lager nå koblinger.
  Fylkeskommunene er 0,0015 under nedre grense og forblir forslag. Feilene i målingen er rettet etter den (M6–M12, blant annet interne
  blanketter, Erasmus+, YFF for privatister og fisketillatelse); en ny måling må til for fylkeskommunene.

- [Ny, måling 5 2026-12-26] **Skjemakoblingen for fylkeskommunene, måling 5.** Etter rettingene M6–M12 ble et nytt frø (847263) valgt og
  committet i `presisjon/lag_utvalg.py` før trekningen. 60 av de 421 tildelte skjemaene ble trukket tilfeldig (`utvalg-skjema-5.json`; 9 av dem
  var også i utvalget i måling 4, som er ventet ved et nytt trekk). To nye juristagenter (I1, I2) som ikke så rettingene, tidligere målinger
  eller hverandres svar, vurderte kortene mot korpuset og åpne kilder (`svar-skjema-i1.json`, `svar-skjema-i2.json`, `maling-5.json`). Begge sa
  riktig på 58 og feil på de samme 2: «Samarbeidsavtale som Læreplassgarantist» (Nordland) er en frivillig avtale om læreplasser, ikke
  godkjenning som lærebedrift (oppll. § 7-7, ikke § 7-5), og «Overgangsskjema om behov for tilrettelegging» (Finnmark) er overføring av
  informasjon fra grunnskolen (oppll. § 9-5), ikke søknad etter §§ 11-4 og 11-5. **58/60 = 0,967, Wilson 95 % 0,886–0,991**, over terskelen.
  `/instanser` lager nå koblinger også for fylkeskommunene. De to feilene er ikke rettet; de står på uklarhetslista til neste runde, slik
  at målingen gjelder tildelingen slik den ble målt. Ingen delmengde er valgt etter svarene.
- [Ny, måling 5 2026-12-26] **Kontrollmåling 5.** Alle masterne som sto som usikre fordi de var rettet etter en måling (`maling.json`,
  `rettet_etter_malingen`), 11 hos fylkeskommunene og statsforvalterne, og de 6 kommunemasterne med samme merke (docs/41 §7), ble vurdert av
  to nye juristagenter (J1, J2) på alle tre målene. Agentene visste ikke hvilket mål som var rettet. De brukte korpuset og åpne kilder
  (regjeringen.no, Miljødirektoratet, Husbanken, Landbruksdirektoratet, digdir.no, kommunenes sider), aldri lovdata.no eller statsforvalteren.no.
  Det er en kontrollmåling, ikke et tilfeldig utvalg, så den endrer ikke regelpresisjonen, bare statusen per master
  (`presisjon/utvalg-mastere-5.json`, `svar-mastere-j1.json`, `svar-mastere-j2.json`).
  - **Det som var rettet:** 10 av 14 rettede mål hos fylkeskommunene og statsforvalterne fikk riktig av begge og er nå sikre: nivået for
    `fk:akvakultur-lokalitet`, `sf:tvang-hol9` og `sf:verneomrade`, hjemmelen for `sf:teieplikt`, `sf:utenlandske-treslag` og
    `sf:digital-gravferdsmelding`, nivået for `sf:digital-gravferdsmelding` og formål og resultat for `sf:melding-bransje`, `sf:vergemal-voksen`
    og `sf:verneomrade`. Ikke riktig av begge: formål og resultat for `fk:skoleskyss`, `sf:digital-gravferdsmelding` og `sf:laksefiske` (uenige),
    og nivået for `sf:privat-gravsted` (uenige).
  - **Nye feil i mål som sto som sikre:** begge agentene sa feil om hjemmelen for `fk:skoleskyss` (§ 21-1 første og andre ledd og § 28-7
    andre ledd manglet) og `fk:akvakultur-lokalitet` (pliktarten er kompetanse: «kan … dersom», ingen rettskrav) og om målgruppen for
    `sf:teieplikt` (også fylkeskommunalt tilsette). De var uenige om nivået for `sf:laksefiske`. Utvalget er de masterne som alt var rettet én
    gang, og det er ikke representativt, men det viser at «sikker per master» bare er så god som regelens presisjon.
  - **Rettet etter målingen** (`rettingsrunde/svar-maling-5.json`, står som usikre til de er målt på nytt): `fk:skoleskyss` (hjemmel, nivå
    «kan ha regional forskrift» etter opplæringsforskrifta § 8-2 første ledd, formål og resultat), `fk:akvakultur-lokalitet` (kompetanse, og
    andre arter-forskriften § 4 tredje ledd), `sf:privat-gravsted` (nivået «lik i hele landet», fordi oppgaven er lagt til ett embete),
    `sf:teieplikt` og `sf:digital-gravferdsmelding` (målgruppen), `sf:laksefiske` (formålet avgrenset; uttak av eget tiltak er ikke
    enkeltvedtak) og `sf:verneomrade` (naturmangfoldloven § 34 fjerde ledd andre punktum; noder i forskrift 1983 nr. 1385 kap. II uten tekst
    er tatt ut).

- [Ny, kontrollmåling 6 2026-12-26] **Kontrollmåling 6.** De sju masterne som var rettet etter kontrollmåling 5, og de ti kommunemasterne som
  var rettet etter den eller i jordlova-runden (docs/41 §7), ble vurdert av to nye juristagenter (K1, K2) på alle tre målene. De visste ikke
  hva som var rettet. Det er en kontrollmåling, så den endrer ikke regelpresisjonen, bare statusen per master (`presisjon/utvalg-mastere-6.json`,
  `svar-mastere-k1.json`, `svar-mastere-k2.json`, `maling-6.json`, `maling.json` → `kontrollmaling_6`). Begge sa riktig om hjemmelen for 6 av 7,
  nivået for 5 av 7 og formål og resultat for 6 av 7.
  - **Bekreftet** (8 av 10 rettede mål, nå sikre): hjemmel, nivå og formål for `fk:skoleskyss`, hjemmelen for `fk:akvakultur-lokalitet` og
    formål og resultat for `sf:teieplikt`, `sf:digital-gravferdsmelding` og `sf:laksefiske`. `fk:skoleskyss`, `fk:akvakultur-lokalitet`,
    `sf:teieplikt` og `sf:digital-gravferdsmelding` er sikre på alle tre målene.
  - **Ikke bekreftet:** nivået for `sf:privat-gravsted` og hjemmelen for `sf:verneomrade`.
  - **Rettet etter målingen** (`rettingsrunde/svar-maling-6.json`, usikre til de er målt på nytt):
    - `sf:privat-gravsted`: nivået er regionalt skjønn. Begge sa at «særlige grunner» er et skjønn som ikke er bundet av forskrift, og at
      ett embete ikke gjør skjønnet likt.
    - `sf:laksefiske`: nivået er regionalt skjønn, og vassdragsforskrifta § 7 er tatt ut av hjemmelen og formålet. Begge sa at § 7 gir
      fiskeregler for allmennheten, ikke regler for løyvet. Hjemmelen er forskrift 2021 nr. 797 § 6 og forskrift 2021 nr. 798 § 5, og tittelen
      sier at løyvet gjelder uttak av rømt oppdrettsfisk.
    - `sf:verneomrade`: begge sa at forskrift 2013 nr. 1223 gjelder nasjonalparkstyrene og verneområdestyrene, ikke statsforvalteren.
      Forvaltningsmyndigheten står i hver verneforskrift og i Miljødirektoratets vedtak om forvaltningsmyndighet. Noden er tatt ut, og hjemmelen
      er fortsatt usikker. Formål og resultat dekker nå også særskilt løyve etter § 34 fjerde ledd.

Reglene i `data/fasit/presisjon.json` og `PRESISJON.md`: `fsm-master-hjemmel`, `fsm-master-formal-resultat`, `fsm-master-niva`,
`fylkeskommunemaster-skjemakobling` og `statsforvaltermaster-skjemakobling`. Målt av KI, ikke av et menneske.

## 8. Visningene

- **Appen** ([docs/09 §69](09-design-konvensjoner.md)): kortet «Fylkeskommunene» eller «Statsforvalterne» på masterens oversikt og «Fylkeskommunens
  tjenester» eller «Statsforvalterens tjenester» på aktørsiden, med ordene for gruppen. [ENDRET, 2026-12-25] Oslo kommune får to kort på
  aktørsiden: «Kommunens tjenester» og «Fylkeskommunens tjenester», det siste med merkelappen «Også medlem av fylkeskommunene» og grunnen.
- **Nettsiden** `gruppetjenester/` (én side med faner, `?gruppe=fylkeskommune|statsforvalter`, `?enhet=<orgnr>`, `#m-<id>`): tellere, de ytre
  listene, presisjonen, masterne, de sentraliserte oppgavene, klagene, velgeren for fylkeskommune eller embete, tilleggstjenestene og
  uklarhetene. [ENDRET, 2026-12-25] Telleren «medlemmer i gruppen» (15) og alle medlemmene i velgeren, også de uten skjema; Oslo
  kommune med grunnen og hjemmelen. JSON for andre prosjekter: `data/gruppetjenester/<nivå>/oversikt.json` og `enheter/<orgnr>.json` (datakontrakten i
  `nettside/data/README.md`).
- [Ny, oppdraget 2027-01-02] **Stabile URI-er** ([docs/43](43-stabile-uri-mastertjenester.md)): hver master og tilleggstype har URI-en
  `https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>`, med side og JSON-LD (CPSV-AP-NO). Oversikten viser URI-en i hver rad, og
  tilleggstypene og de flyttede masterne har ankeret `#m-<id>`. En URI gjenbrukes aldri.

## 9. Uklarheter

Hele lista står i fasitfilene (`uklarheter`) og på nettsiden. De viktigste:

- **Serviceskilt (tidligere `fk:veg-skilt`)** [ENDRET, prosjekteierens avgjørelse 2026-12-25]: flyttet til Statens vegvesen
  (`skiltforskriften.json`). Skiltforskriften § 29 nr. 1 legger vedtaket for riksveg, fylkesveg og privat veg til Statens vegvesen; begge
  juristagentene i måling 4 sa riktig. Skjemaforslagene mot fylkeskommunemasteren er **trukket, ikke flyttet**: å godkjenne et forslag lager
  en instans hos skjemaets eier (fylkeskommunen), og det ville gitt fylkeskommunen en tjeneste den ikke er myndighet for. Det som fortsatt
  ligger hos fylkeskommunen eller er uklart:
  - fylkeskommunen tar imot søknaden og forbereder saken etter Statens vegvesens rutine fra mai 2020 (høringsnotat 24-54309 s. 16), og
    vegvesen.no sier «Gjelder det fylkesvei, må du kontakte fylkeskommunen»; rutinen er ikke en rettskilde;
  - egenandelen (skiltforskriften §§ 38–44) vedtas av vegmyndigheten, som for fylkesveg er fylkeskommunen; den er ikke modellert;
  - klage: Håndbok N300 åpner for klage på vedtak om serviceskilt (høringsnotatet s. 34), men N300 er ikke i korpuset;
  - Statens vegvesen sendte 5. mars 2026 på høring et forslag om å overføre skiltmyndigheten på fylkesveg til fylkeskommunene (høring
    24-54309, frist 30. juni 2026, hjemmel i vegtrafikkloven § 5 andre ledd). Korpuset (skiltforskriften konsolidert 12. august 2026) har
    ingen slik endring. Blir den vedtatt, skal tjenesten for fylkesveg tilbake til fylkeskommunene.
- **fk:akvakultur og fk:akvakultur-lokalitet** [ENDRET, måling 5 2026-12-26]: begge er nå kompetanse. Begge juristagentene i kontrollmåling 5
  sa at lokalitetsklareringen er «kan … dersom» uten rettskrav (Ot.prp. nr. 61 (2004–2005) s. 57, omtalt i MarIus nr. 518). Forarbeidene er
  ikke i korpuset.
- [Ny, måling 5 2026-12-26] **sf:privat-gravsted:** nivået er «lik i hele landet» etter definisjonen (ett embete for hele landet er ikke
  variasjon), men vedtaket er et «kan» ved «særlige grunner». J1 mente regionalt skjønn, J2 lik. Står som usikker. [ENDRET, kontrollmåling 6
  2026-12-26] Begge de nye juristagentene sa regionalt skjønn; rettet og usikker til den er målt på nytt. Åpent: definisjonen av nivået sier
  ikke om ett embete for hele landet er «regionalt».
- [Ny, måling 5 2026-12-26] **sf:laksefiske:** J1 mener nivået er regionalt skjønn fordi løyvet er et «kan»-vedtak og vassdragsforskrifta § 7
  ikke gir regler om vilkårene for løyvet; J2 mener «kan ha regional forskrift» fordi § 7 gir regionale fiskeregler. Ikke endret.
  [ENDRET, kontrollmåling 6 2026-12-26] Begge de nye juristagentene sa regionalt skjønn og at § 7 ikke hører til løyvet; rettet. Åpent:
  § 7 (statsforvalterens regionale fiskeregler) er ikke modellert som egen tjeneste.
- [Ny, kontrollmåling 6 2026-12-26] **sf:verneomrade:** hjemmelen er fortsatt usikker. Miljødirektoratets vedtak om forvaltningsmyndighet og
  de enkelte verneforskriftene er ikke i korpuset. K1 og K2 var uenige om formål og resultat (K2 mente at særskilt løyve etter § 34 fjerde
  ledd manglet); det er lagt til.
- [Ny, måling 5 2026-12-26] **fk:skoleskyss:** rabattordningen etter opplæringsforskrifta § 8-2 er tatt som regional forskrift om innholdet i
  retten, ikke som pris. Begge agentene mente det; definisjonen sier at pris ikke teller.
- [Ny, måling 5 2026-12-26] **To skjema som er feil i måling 5** (ikke rettet før neste runde): «Samarbeidsavtale som Læreplassgarantist»
  (Nordland, tildelt `fk:laerebedrift`) og «Overgangsskjema om behov for tilrettelegging» (Finnmark, tildelt `fk:vgo-tilrettelegging`).
  Juristagentene foreslår rekruttering av lærebedrifter (oppll. § 7-7) og overgangen fra grunnskolen (§ 9-5); ingen master passer i dag.
- **sf:grensejustering:** målgruppen mot avgjørelse 2. Grensejustering er ikke tilsyn med kommunene.
- [Ny, 2026-12-25] **Oslo kommune:** kommuneloven § 3-1 sier etter ordlyden at Oslo fylke ikke er en fylkeskommune; at Oslo kommune har
  oppgavene, følger av særlovene. Hjemmelen for tilhørigheten er derfor indirekte. Ingen skjema fra Oslo kommune finnes i kildene.
- **Sentralisert uten embete i korpuset:** `sf:ekteskap-tidlegare` og `sf:ugyldig-ekteskap-godkjenning` (lokalt skjønn til embetet er kjent).
- **sf:verneomrade:** nivået står som «Skal ha regional forskrift» («områdeforskrift fra Kongen»). Juristagenten er uenig: forskriften er ikke
  gitt av statsforvalteren.
- **Avløsningstilskuddet** og tilleggstypen for landbrukstilskudd der kommunen treffer vedtaket [ENDRET, 2026-12-25]: mønster M1 tar
  skjemaene ut av statsforvalterne (kommunen vedtar, forskrift 2014/1821 § 9). For regionalt miljøtilskudd og organisert beitebruk er
  forskriftene ikke i korpuset. [LØST, avgjørelsesrunden 2026-12-26, #617] Tjenesten er kommunens (kommunemasteren `lb-avlosning`):
  «Vedtak om tilskot gjerast av kommunen» (§ 9 første ledd); Landbruksdirektoratet administrerer ordningen, og statsforvalteren er
  klageinstans (§ 9 tredje ledd; Landbruksdirektoratets rundskriv 2026/7 «Ansvar og roller»). Tilleggstypen `sf-t:landbrukstilskudd` er tatt
  ut (`rettelser.json` → `tatt_ut_tilleggstyper`, står i `flyttede` og blir historisk), og klagen `sf:klage-landbruk` har fått klagekanten k11
  (§ 9 tredje ledd første punktum) med `lb-avlosning` som førsteinstans. Begge juristagentene var enige. Åpent: statsforvalterens egne vedtak
  (dispensasjon etter § 9 andre ledd, kontroll etter § 10) er ikke modellert, og klagen på dem til Landbruksdirektoratet (§ 9 tredje ledd
  andre punktum) har ingen kant. Testkopien (2026-12-26, API på 5398 uten KI): `POST /api/fasit/kantfil/import?fil=fsm-klager` 1 ny kant
  (k11), kontroll 11 som finnes; `POST /api/gruppetjenester/statsforvalter/mastere` 1 tatt ut (historisk), 1 ny klageinstans-kobling,
  57 uendrede mastere; kontroll uendret. Kallene kjøres i den rekkefølgen mot den delte basen. Avgjørelsene på uklarhetene står i `rettelser.json` → `avgjorte_uklarheter`, og generatoren legger dem til
  teksten på uklarheten.
- **Petroleumslege og dykkerlege:** godkjenning etter helsekravforskriften § 7 mangler master; kan være delegert til Statsforvalteren i Rogaland.
  [DELVIS LØST, 2026-12-26, #617] Delegeringen er bekreftet av Helsedirektoratets veileder IS-1879 kap. 4.1. Skjemakoblingen er rettet
  til Statsforvalteren i Rogaland med § 7 andre ledd (docs/40 §14). Masteren mangler fortsatt, og selve delegeringsvedtaket er ikke funnet.
- **Vilttiltak** og **kulturminnetilskudd («tette tak»)**: usikker tildeling.
- **sf:tvang-hol9** [ENDRET, 2026-12-25]: klagedelen er nå klagen `sf:klage-tvang-hol9` under kommunemasteren `ho-tvang-utviklingshemming`
  (helse- og omsorgstjenesteloven § 9-11 første ledd, ny klagekant k10). Masteren har bare § 9-8 og § 9-9.
- **sf:gravplass-styring** [ENDRET, 2026-12-25]: statsforvalteren.no sier at gravplassoppgavene for hele landet er samlet hos Statsforvalteren
  i Vestfold og Telemark, også vedtekter og planer; den gamle uklarheten («gjelder trolig bare § 25») var feil. Den digitale
  gravferdsmeldingen er nå en egen master, `sf:digital-gravferdsmelding` (kompetanse; gravplassloven § 25 første ledd og forskrift 2024/940
  §§ 3–5; begge juristagentene sa ja), lagt til samme embete etter digdir.no og statsforvalteren.no. Korpuset legger ikke oppgaven til ett
  embete. Masteren er ikke målt.
- **Delegeringsvedtak i hjemmellista** [Ny, 2026-12-25]: `sf:teieplikt` og `sf:utenlandske-treslag` har nå delegeringsnodene i lista (begge
  juristagentene sa ja); rettet etter målingen.
- **Avløpsvarsler** [Ny, 2026-12-25]: varsel om akutt eller planlagt utslipp av avløpsvann er tildelt løyvemasteren; måleagentene var uenige
  (rapportering i løyvesaken eller tilsyn). Ikke endret.
- **Huller i korpuset** (korpushull-runden 2026-12-25; bare åpne kilder, aldri lovdata.no):
  - **Hentet:** delegeringen etter forurensningsloven § 81 er KLDs rundskriv T-3/12 (regjeringen.no, oppdatert 14.03.2025). Det ligger i
    `data/kilder/raw-statlig` og importeres med `POST /api/kilder/statlig-dokument/import`. Kjeden er § 81 andre ledd, kgl.res. 8.7.1983
    nr. 1245 punkt 2 (Kongen til KLD, i korpuset) og T-3/12 pkt. 2 og 4. Rundskrivet er ikke kunngjøringsteksten.
  - **Delegeringsvedtak uten paragrafer** (2019 nr. 1096, 2022 nr. 1304, 2017 nr. 313, 2025 nr. 1739 og 2025 nr. 2429) står nå i
    kontrollista med nodene sine (relativ eId); `KommunemasterTjeneste` finner dem.
  - **Forurensningsforskriften** [ENDRET, 2027-01-02]: importert fra Lovdatas åpne datasett (gjeldende sentrale forskrifter, hentet
    2027-01-01, NLOD 2.0, kilde: Lovdata; prosjekteieren tillot bare dette datasettet). Importen stoppet før på et punkt med bare
    marginnummer (vedlegg I til kap. 36, punkt «6.4.»); parseren er rettet, og alle 25 sentrale forskrifter som feilet, er importert på
    testkopien (docs/40 §15). Masterne er uendret: hullene for `sf:forurensning-tillatelse`, `sf:melding-bransje`, `avl-utslipp`,
    `avl-oljeholdig`, `oljetank` og `forurenset-grunn` står i fasitfilene og viser til kapitler. Paragrafene finnes nå i korpuset, men å
    velge dem er et eget juridisk valg (forslag: meldepliktparagrafene § 24-11, 26-8, 27-4, 28-7, 29-11, 30-11 og 33-16 for
    `sf:melding-bransje`, som skjemakoblingen har målt til 42/42). Tørrkjøringen på testkopien ga 0 opprettede og 0 oppdaterte mastere
    (statsforvalterne 57 uendret, fylkeskommunene 65, kommunene 213).
  - **Mangler fortsatt:** hovedinstruksen for statsforvalteren
    2026 (bare på Styringsportalen, som stenger for automatisk henting i robots.txt) og en samlet delegering etter naturmangfoldloven
    § 48 (den finnes ikke; forvaltningsmyndigheten står i hver verneforskrift). Grunnene står i `data/kilder/raw-statlig/README.md`.
    Kap. 41 i forurensningsforskriften gjelder klage og straff, ikke myndighetsfordelingen.
  - **Hjemmelsstatus etter to uavhengige juristagenter** (begge sa riktig): `sf:avfallsanlegg` og `sf:tilsyn-forurensning` er ikke lenger
    usikre. `sf:forurensning-tillatelse` (mudring og dumping som ikke utføres fra land, kap. 22 og 14), `sf:melding-bransje` (meldeplikten
    i kap. 24–33) og `sf:verneomrade` (verneforskriftene) er fortsatt usikre. `fk:veg-skilt` er feil, ikke usikker (over). Kommunemasteren
    `avl-oljeholdig` er fortsatt usikker (forurensningsforskriften kap. 15). Masterne som er rettet, står som usikre i målingen til de er
    målt på nytt (§7).
- **Huller i kilden:** skjema mangler for Akershus, Rogaland og Vestland fylkeskommune og for Statsforvalteren i Rogaland.

## 10. Forurensningsforskriften i statsforvaltermasterne (prosjekteierens avgjørelse 2027-01-02)

[Ny, 2027-01-02] Målingen og framgangsmåten står i docs/41 §10. To statsforvaltermastere er rettet, og begge juristagentene i runde 2 sa riktig:
- `sf:melding-bransje`: forurensningsforskriften § 24-11, § 26-8, § 27-4, § 28-7, § 29-11, § 30-11 og § 33-16 (meldeplikten i hvert
  bransjekapittel) og § 27-20 (statsforvalteren er myndighet for forbrenningsanleggene; § 27-4 sier bare «forurensningsmyndigheten»). Samme
  paragrafer som mønsteret for meldeskjemaene (docs/40 §15), pluss § 27-20.
- `sf:forurensning-tillatelse`: § 14-3 og § 14-4 (avløp fra større tettbebyggelse) og § 22-3, § 22-4, § 22-7 og § 22-8 (mudring og dumping).
  Lovhjemlene og T-3/12 står som før.

Kilden er nå i korpuset, så ingen av dem har lenger `hjemmel_usikker` (statsforvalterne har nå 1 master med kilde utenfor korpuset,
`sf:verneomrade`). [ENDRET, prosjekteierens avgjørelse 2027-01-02] Regelen `master-hjemmel-forurensningsforskriften` er under terskelen (5/6 =
0,83, Wilson 95 % 0,44–0,97), og terskelen gjelder regelen, ikke den enkelte masteren, også når hele populasjonen er vurdert. Hjemmelen står
derfor som usikker (ikke målt sikker), med begge juristdommene i grunnen (`maling_hjemmel`). Den kan bli sikker når samme regel holder
terskelen på en større populasjon. Rettingen står i
`fsm-mastere/rettingsrunde/svar-forurensning.json`, som generatoren leser sist. En retting kan nå erstatte forarbeidets merknad (`merknad`). Uklarheten
«Meldepliktige bransjer og verneområder» er merket avgjort for meldeplikten. Forarbeidet (`fsm-statsforvalter-kandidater.json`) er laget på nytt og
viser nå hjemlene fra skjemakoblingen i #626. `sjekk_reproduserbar.py` gir like filer.

**Uklarheter** (ny liste `uklarheter` i `fsm-mastere/rettelser.json`, som generatoren legger på uklarhetslista for gruppen). Resultatet til `sf:forurensning-tillatelse` nevner «melding om avløpsutslepp» som handling, men kap. 14 har ingen meldeplikt. Det er
heller ikke avklart hvem som er myndighet for plassering av materiale (§ 22-5) innenfor grunnlinjen.

Kallrekkefølgen mot den delte basen står i docs/41 §10 (kommunemasterne først, så statsforvalterne, så eksportene).

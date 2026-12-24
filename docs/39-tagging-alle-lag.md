# 39. Tagging av alle lag i rettskildene

Oppdraget 2026-12-18 («tagg alt»): alt som skal tagges i rettskildene, skal tagges. Det gjelder aktørene, de generiske omtalene, klassene, rollene,
områdene og ordene som er definert i en rettskilde (begrepsforekomstene). To klikk skal virke: «kommune» fører til klassen med alle kommunene, og et
navn fører til aktøren som faktisk har ansvaret.

Koden ligger i `TaggingAlleLagTjeneste`, `TaggOppslagTjeneste` og `TaggEierskapTjeneste` (RegelIde.Data). Ingen KI-kall: alt er mønster mot registeret.

## 1. Hva som tagges

Korpuset er de gjeldende, primære lovene og forskriftene, uten rene endringsvedtak. Lagene går i denne rekkefølgen, og et spenn tagges én gang:

1. **Aktør** (`aktor`): egennavn fra registeret («Oslo kommune», «Mattilsynet»), bare navneformer med stor forbokstav. For kommunale aktører brukes
   bare formene som `KommunaleNavneformer.ErEgennavn` godtar.
2. **Generisk omtale** (`generisk`): navneformene med grunn `generisk` («kommunen», «departementet», «statsforvalteren»). Taggen er kind
   `virksomhet` mot den generiske navneformen. Hva omtalen betyr i leddet, avgjør bindingene og standardreglene (`GeneriskNavneformTjeneste`), ikke
   taggen. «regjeringen» og «statsråd» har vurderinger per forekomst (#486) og tas ikke med.
3. **Klasse** (`klasse`): klassens term og bøyningsformene i `TaggingRegler.Boyningsformer` (ubestemt entall og flertall, bestemt flertall).
   Bestemt entall («kommunen») er en generisk omtale og hører til lag 2.
4. **Rolle** (`rolle`) og 5. **Område** (`omrade`): termen som skrevet. Klasser og roller med en `LovkildeId` tagges bare i den kilden.
6. **Begrepsforekomst, definisjon** (`forekomst-definisjon`) og 7. **bruk** (`forekomst-bruk`): se §4.

**Geografisk «kommunen»** (`omrade-kommune`, Johanns avgjørelse 2026-12-23): når et kommuneord i lag 2 eller 3 brukes om området
(sperren `omradebetydning` slår til), tagges det som området «kommunens område», ikke som klassen «kommune» eller den generiske omtalen. Eksempler:
«bosatt i kommunen», «eiendommer i hele kommunen», «utenfor kommunens grenser», «i kommunen der eiendommen ligger», «kommunene Sveio og Etne» og
«deler av kommuner». Begrepet har kategori `omrade`, områdetype `kommune` og ingen kode, og det sier ikke hvilken kommune. Det lages av taggingen
første gang (`maskinelt_foreslatt`, oppdagelseskilde `monster:tagging-omrade-kommune`), og ingen form søkes etter termen. Fylkeskommunen i
geografisk betydning tagges fortsatt ikke.

Tagger som alt finnes (alle eiere, alle kilder), holder av sine spenn. En form som peker på flere aktører eller områder (`flertydig`), tagges ikke.

### Sperrer

`TaggingRegler.Vurder` lar være å tagge når ordet står i et lengre navn eller betyr noe annet:

- `egennavn_foran`: et kommuneord rett etter et ord med stor forbokstav («Voss kommune»), unntatt først i en setning etter et bestemmerord («Hver kommune»).
- `stedsnavn_etter`: en klasse eller generisk form fulgt av «i» og et stedsnavn («Statsforvalteren i Vestland»).
- `egennavn_etter`: et områdenavn fulgt av et ord med stor forbokstav («Norges Bank»).
- `rettighet`: «retten» som en rettighet («retten til», «har retten», «miste retten»), ikke domstolen.
- `omradebetydning`: et kommuneord i geografisk betydning: fulgt av en rekke navn («kommunene Sveio og Etne»), «deler av kommuner» og «i den
  kommune der» (juristrunde 1).
- `institusjon_foran`: et områdenavn i et institusjonsnavn («Høgskolen i Finnmark»). Først i en setning gjelder sperren bare når ordet foran «i»
  er i bestemt form, så «Forskrifter i Norge» tagges.
- `lovtittel`: ordet står i tittelen på en lov («lov … om helsetjenesten i kommunene»). Henvisningen gjelder loven.
- Juristrunde 2 (2026-12-23): `omradebetydning` dekker også «følgende kommuner:», «i de kommuner som», «per kommune», «i kommunen der» og
  geografiske verb og preposisjoner foran («bosatt i», «utenfor», «i hele»), men ikke «reises av kommunene Asker, …» (kommunene handler) eller «i
  kommunens hånd». `sammensatt_ord` («kommune- og fylkestilhørighet»), `fremmed_stat` («de franske oversjøiske departementene»), `statsbetydning`
  («avtale med Norge», «skal Norge yte», «Norges eller en EU-medlemsstats lovgivning») og `egennavn_etter` for et stedsnavn foran en institusjon med
  liten forbokstav («Voss politistasjonsdistrikt»). `institusjon_foran` ser forbi «og» («Høgskolen i Oslo og Akershus»).
- Sperrene i `Ordsperrer` (fra #568) gjelder også.

## 2. Eier og synlighet

- **Eier** er det første departementet i rettskildens `ansvarlig_departement` som finnes i katalogen. En kilde uten slikt departement tagges ikke.
  Den telles som «uten eier».
- **Synlighet** (modellvalg): `GET /api/rettskilder/{id}/tagger` viser nå også alle aktørtagger og alle tagger med en delt kilde (fasit, mønster, KI,
  forekomst) for alle brukere, ikke bare for eieren og det ansvarlige departementet. En tagg sier hva teksten handler om. Det er felles kunnskap.
  En virksomhets eget arbeid (manuelle vilkår, tjenester og regler) er fortsatt bare synlig for eieren og departementet.
- **Testkommunen** (Johanns testbruker) eide 603 tagger i den delte basen. `POST /api/tagging/eierskap` flytter de nasjonale (aktørtagger og
  tagger mot en klasse, rolle eller et område) til departementet. Finnes samme tagg alt hos departementet, arkiveres duplikatet. Vilkår, tjenester og
  egne faktabegreper flyttes ikke. De listes («ikke_nasjonal»), og eieren må avgjøre dem.

## 3. Kilde (proveniens)

`tekst_tagger.kilde` (migrasjonen `TaggProveniens`) er én av `manuell`, `fasit`, `monster`, `ki` og `forekomst`. `kilde_detalj` er oppdagelseskilden
i klartekst, for eksempel `monster:tagging-klasse` eller `forekomst:<id>`. Tagger fra før migrasjonen har `NULL` («ikke registrert»). Kilden gjettes
ikke i ettertid.

## 4. Begrepsforekomstene

En begrepsforekomst er en definisjon i teksten («I loven her menes med …»). Taggingen gjør hver forekomst om til en begrepstagg på definisjonen:

1. Er spennet alt tagget som klasse, rolle eller område, knyttes forekomsten dit.
2. Er spennet tagget med noe annet (oftest et aktørnavn), lages ikke noe begrep («spennet er opptatt»).
3. Finnes et faktabegrep med samme term fra samme kilde, brukes det.
4. Ellers lages et nytt begrep med godkjenning `maskinelt_foreslatt`, kunnskapsstatus `tekstfunn` og oppdagelseskilde `forekomst:<mønster>`. Eieren
   er departementet. Termen renses for anførselstegn («planter» blir planter).

Deretter tagges bruken av termen i samme rettskilde (definisjonen gjelder bare der). Når en forekomst avvises, avvises det maskinelle begrepet, og
taggene arkiveres. Når den godkjennes, brukes det samme begrepet.

## 5. Navigasjon

`GET /api/rettskilder/{id}/tagger/oppslag` gir per tagg referansen (term, kategori, godkjenning), kilden og den ansvarlige aktøren:

- **Klasse, rolle, område**: lenken går til begrepssiden, som viser medlemmene (utledet medlemskap for «kommune», ellers medlemskantene).
- **Aktørnavn**: følger etterfølgerkjeden i `Etterfolgerkjeder` (#572), den samme som aktørlista. Entydig kjede gir aktøren som lever i enden. Deler
  kjeden seg, vises alle aktørene i enden av grenene, og ingen velges. Uten kjede står «etterfølger ukjent».
- **Generisk omtale**: bindingen eller standardregelen. Uten dem står «binding mangler».

## 6. Nettsiden

`nettside/tools/eksporter-taggeksempel.py --api … --bruker-id …` leser i tillegg generiske tagger, oppslaget og utledet medlemskap fra API-et. Hver
klasse, rolle og hvert område som er tagget i eksemplene, får en fil under `data/klasser/`. Siden `klasser/?id=<id>` viser medlemmene.

## 7. Kallrekkefølge mot den delte basen

Etter fletting og omstart av appen på master. Kjør etter at bindingene for «departementet» og «retten» (#573) er kjørt, så de generiske taggene
har noe å peke på:

1. `POST /api/tagging/eierskap` (tørrkjøring). Se over `perUtfall` og radene.
2. `POST /api/tagging/eierskap?skriv=true`.
3. `POST /api/tagging/alle-lag?utvalgPerLag=0` (tørrkjøring). Sammenlign tallene per lag med PR-en.
4. `POST /api/tagging/alle-lag?skriv=true`.
5. `POST /api/tagging/alle-lag` igjen. Forventet: 0 nye tagger og 0 nye begreper.
Forventede tall fra testkopien 2026-12-23 (kopi av den delte basen etter skrivekallene for #572), før reglene fra juristrunde 2:
eierskap 603 vurdert, 587 flyttet, 15 ikke nasjonale, 1 uten departement. Taggingen ga 117 140 nye tagger og 4 423 nye begreper: aktør 33 204,
generisk 26 261, klasse 4 865, rolle 7, område 16 299, geografisk kommune 487, definisjon 4 445 og bruk 31 572. 172 kilder er uten eier. Andre
kjøring ga 0 nye. Reglene fra runde 2 tar bort noen hundre klasse- og områdetagger (anslag), så tallene i tørrkjøringen blir noe lavere.

6. Eksporter nettsiden på nytt: `python -I nettside/tools/eksporter-taggeksempel.py --database regelide --api http://localhost:5187 --bruker-id <id>`.
7. [Ny, 2026-12-24] Eksporter begrepsregisteret (§9): `python -I nettside/tools/eksporter-begrepsregister.py --api http://localhost:5187 --bruker-id <id>`.

**[Ny, 2026-12-25] Rettingen av hale-parentesen i M1-termene (§10).** Etter fletting og omstart av appen på master, etter trinn 1–5 over:

8. `POST /api/begrepsforekomster/rett-haleparentes` (tørrkjøring). Forventet fra testkopien 2026-12-25: 127 begreper rettet, 0 slått sammen,
   192 forekomster rettet, 164 tagger rettet, 0 flyttet, 0 duplikater arkivert, 0 foreldet, 7 beholdt (fire begreper og tre forekomster der
   parentesen hører til termen eller er ubalansert), 0 nye kortformer.
9. `POST /api/begrepsforekomster/rett-haleparentes?skriv=true`. Samme tall.
10. `POST /api/begrepsforekomster/rett-haleparentes` igjen. Forventet: 0 i alle tallene unntatt `beholdt` (7).
11. `POST /api/tagging/alle-lag` (tørrkjøring). Forventet: 529 nye tagger, alle i laget `forekomst-bruk` (bruken av de rettede termene, for
    eksempel «verdipapirfond» og «sameiet»), 0 nye begreper og 0 i de andre lagene.
12. `POST /api/tagging/alle-lag?skriv=true`, så `POST /api/tagging/alle-lag` igjen. Forventet: 0 nye.
13. Eksporter begrepsregisteret på nytt (trinn 7).

## 8. Presisjon

**Runde 2** (2026-12-23, etter avgjørelsen om geografisk «kommunen», frø 1223, `runde2-jurist.md`):

| Lag | Riktige | Presisjon | Wilson 95 % |
|---|---|---|---|
| klasse | 17/25 | 0,68 | 0,48–0,83 |
| område | 18/25 | 0,72 | 0,52–0,86 |
| geografisk kommune (`omrade-kommune`) | 20/25 | 0,80 | 0,61–0,91 |

Reglene fra runde 2 (se §1) ble lagt til etter målingen og fanger 13 av de 14 feilene i utvalget (ikke Flesberg som aktør i en navneliste) (testet med teksten fra utvalget), men er ikke målt
på nytt. To spørsmål til prosjekteieren står åpne: skal «barnevernstjenesten i den kommunen der X bor» tagges som område (3 usikre), og gjelder
«kommunens område» også kommuner i utlandet (1 usikker)?

**Runde 1**:

Målt av juristagenten på 157 tilfeldige nye tagger fra kjøringen i testkopien 2026-12-19 (frø 572, `data/fasit/tagging-572/`). Usikre er telt
som feil. Wilson 95 % står i `data/fasit/presisjon.json` (`tagging-alle-lag-*`).

| Lag | Riktige | Presisjon | Wilson 95 % |
|---|---|---|---|
| aktør | 23/25 | 0,92 | 0,75–0,98 |
| generisk omtale | 24/25 | 0,96 | 0,80–0,99 |
| klasse | 19/25 | 0,76 | 0,57–0,89 |
| rolle | 7/7 | 1,00 | 0,65–1,00 |
| område | 19/25 | 0,76 | 0,57–0,89 |
| begrepsforekomst (definisjon og bruk) | 49/50 | 0,98 | 0,90–1,00 |

Sperrene `omradebetydning`, `institusjon_foran` og `lovtittel` kom etter målingen. De ville ha stoppet 9 av de 16 feilene og usikre i utvalget (klasse-03, -07, -09, -12, -18 og -24, aktor-25, omrade-21 og -24), og
er ikke målt på nytt. Det åpne modellspørsmålet: dekker klassen «kommune» også kommunens territorium? Gjør den det, er 5 av klassefeilene riktige.

## 9. Begrepsregisteret på nettsiden (oppdraget 2026-12-24)

Begrepene som §4 lager av definisjonsbestemmelsene, har status `utkast` og godkjenning `maskinelt_foreslatt`, og `GET /api/begreper` viser dem
ikke (den viser brukerens egne begreper og de delte nodebegrepene, fordi den mater taggvelgeren). Prosjekteierens avgjørelse 2026-12-24: de skal
med på nettsiden, merket «maskinelt foreslått», etter at presisjonen er målt.

- **Leseendepunktene** (`BegrepsregisterLeseTjeneste`, bare lesing, krever ingen bruker): `GET /api/begreper/register` gir alle begrepene unntatt
  aktørenes navneformer og de avviste, med visningsstatus (`maskinelt_foreslatt` går foran `publisert`, ellers statusen), eier, rettskilden
  begrepet er definert i, antall delte tagger og rettskilder (kilde fasit, mønster, KI eller forekomst, §2) og merket med målt presisjon
  (`LeddMerke.ForBegrep`, presisjonsfeltet `begreper.oppdagelses_kilde`). `GET /api/begreper/register/tagget-i` gir per begrep rettskildene og
  leddene med antall tagger. Begge tar `?eier=<id>` eller `?eier=ingen`. `GET /api/begreper` er uendret.
- **Presisjonen** er målt av juristagenten på 70 begreper, stratifisert per departement (frø 2412, `data/fasit/begrepsregister-utkast/`), på fire
  kriterier: reelt definert begrep, termen riktig avgrenset, hjemmelen riktig og eieren riktig. M1 (definisjonslister): 43/45, 0,96
  (0,85–0,99). M11 (egne definisjonsbestemmelser): 25/25, 1,00 (0,87–1,00). Begge feilene er en parentes rett før kolon som er tatt med i termen
  («rettsgebyr (R)»); 131 av 4 312 M1-termer slutter med en parentes. Ingen uenighet sto igjen etter svaret (`svar-modellerer.md`).
  [ENDRET 2026-12-25] Etter rettingen (§10): M1 102/103, 0,99 (0,95–1,00). Det er 59 av 60 rettede termer (frø 2413,
  `runde2-haleparentes/`) og de 43 termene fra runde 1 som rettingen ikke endret. Den ene feilen er «nivå (eksponering)» → «nivå».
- **Terskelen** er den samme som for skjemaene (docs/09 §66): en regel under 0,9, eller med nedre grense under 0,8, kommer ikke på nettsiden som
  begreper. Eksporten teller dem i `underTerskel` med grunnen. Per 2026-12-24 er ingen under terskelen.

## 10. Hale-parentesen i M1-termene (2026-12-25)

Juristrunde 1 på begrepsregisteret fant én feil: en parentes rett før kolon i en definisjonsliste ble med i termen («rettsgebyr (R): …»). I den
delte basen gjaldt det 131 av 4 312 M1-termer.

- **Uttrekket** (`BegrepsoppdagelseSveipTjeneste.M1TermSpenn` og `UtenHaleparentes`) tar bort én eller flere balanserte parenteser helt til
  slutt, også med nøsting. Parentesen står når den henger direkte på ordet og bare har sifre («MSC.81(70)», «A(8)»), når termen bare er
  parentesen, og når parentesene er ubalanserte («(A((8))», CLAUDE.md §8).
- **Kortformen** lagres ikke som egen betegnelse. `BegrepEntitet` har ikke noe felt for alternativ term (skos:altLabel), og navneformgrunnen
  «kortform» gjelder bare aktører. Parentesen står i begrepets begrunnelse og i proveniensen (`kilde_referanser.retting = m1-haleparentes`).
  Juristrunde 2 viser at et slikt felt trengs: taggingen finner ikke bruken av kortformene (SOLAS, G, PFSP).
- **Rettingen av basen** (`POST /api/begrepsforekomster/rett-haleparentes`, `BegrepHaleparentesRettingTjeneste`) retter de maskinelt foreslåtte
  begrepene (id beholdes), forekomstene (status Venter) og spennet på taggene (id og kilde beholdes), og skriver proveniens. En dublett er et
  annet gjeldende faktabegrep hos samme eier med samme term i samme rettskilde (samme regel som §4 punkt 3). Den slås sammen, og taggene og
  forekomstene flyttes. Samme term i en annen rettskilde er et eget begrep, fordi definisjonen gjelder der den står. I testkopien ga det 0
  sammenslåinger: der den rettede termen alt fantes hos samme eier (26 par i den delte basen 2026-12-24, for eksempel «sjøsikkerhetskonvensjonen» og «flyplass»), står den i en annen kilde.
- **Kjent feil:** en parentes som sier hvilken betydning som defineres, hører til termen («nivå (eksponering)»). Regelen skiller den ikke fra en
  forklarende parentes («normal beregningsmåte D (anvendelse av parallelltakst)»), og vi gjetter ikke. 1 av 60 i runde 2.


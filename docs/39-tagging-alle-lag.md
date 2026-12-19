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
- **Aktørnavn**: følger `erstattet_av_id` (duplikat) og deretter én hovedetterfølger gjennom R-kantene `etterfolger`. Deler kjeden seg, vises alle
  etterfølgerne, og ingen velges. Uten etterfølger står «etterfølger ukjent». Aktørlista (#571) har sin egen kjede (`Etterfolgerkjeder`). De to bør
  slås sammen senere.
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
6. Eksporter nettsiden på nytt: `python -I nettside/tools/eksporter-taggeksempel.py --database regelide --api http://localhost:5187 --bruker-id <id>`.

## 8. Presisjon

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

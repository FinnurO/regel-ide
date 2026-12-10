# Juristrunde på #557: aktive statlige virksomheter fra Forvaltningsdatabasen (`monster:fdb-statlige`)

Mekanismen skrev 2026-12-10 til den delte basen `regelide`: 63 nye aktører, 63 navneformer, 63 R-kanter `administrativt_underordnet` og 179
koblinger, alt `maskinelt_foreslatt` (docs/37 §11). Juristagenten (ki-jurist, `.claude/agents/jurist-utfordrer.md`, CLAUDE.md §23) har vurdert
34 kort i to runder. Basen er bare lest (SELECT), og API-et på 5187 bare med GET. Kilde for enhetene: Sikt – Kunnskapssektorens
tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 10. desember 2026, fra https://forvaltningsdatabasen.sikt.no/. Forvaltningsdatabasen
og Enhetsregisteret er dokumentasjon, aldri hjemmel (CLAUDE.md §24).

## Filene

| Fil | Innhold |
|---|---|
| `inndata.py`, `inndata.json` | De 34 kortene: H01–H09 (alle nye aktører med typet hjemmelsfunn), C01–C10 (de ti c-ene i docs/37 §11.3), S01–S15 (15 av de 54 uten typet funn, frø `fdb-statlige-jurist-2026-12-10`). Hjemmelsfunnene er regnet ut på nytt med samme regel som mekanismen; de lagres ikke i basen |
| `runde1/utfordringer.json`, `runde1/sammendrag.md` | Juristens runde 1 |
| `runde1/inndata-runde1.json` | Kortene slik juristen så dem i runde 1 |
| `runde1/svar.json` | Modellererens svar (20 aksepter, 2 delvis) og rettingen av kortene |
| `runde2/replikk.json`, `runde2/sammendrag.md`, `runde2/svar.json` | Juristens replikk og modellererens sluttsvar |
| `resultat.py`, `resultat.json` | Tallene under, regnet av klassene i runde 1 og 2 |

**Retting av kortene etter runde 1.** Funngruppene ble skilt på tittelen, ikke på rettskilden. H02 g3 slo derfor sammen to instrukser med samme
tittel (Norad 2013 og 2020), og juristen trodde den gjeldende 2020-instruksen ikke var funnet. `inndata.py` skiller nå på rettskildens id
(H02 g4 = FOR-2020-01-31-101), og spørringene er sortert, så kortene er like fra kjøring til kjøring. Ingen andre kort endret seg. Juristen vurderte
H02 på nytt i runde 2; ingen av juristens klasser er endret av modellereren.

## Presisjon (Wilson 95 %, usikre utenfor nevneren)

| Del | Riktig / n | Presisjon |
|---|---|---|
| **Ledd skrevet i basen: aktøren og R-kanten, H og S** | 48/48 | **1,00 (0,93–1,00)** |
| H: aktøren | 9/9 | 1,00 (0,70–1,00) |
| H: departementet (R) | 9/9 | 1,00 (0,70–1,00) |
| S: aktøren | 15/15 | 1,00 (0,80–1,00) |
| S: departementet (R) | 15/15 | 1,00 (0,80–1,00) |
| **H: hjemmelsfunnene** (funngruppe er et gjeldende grunnlag for aktøren av oppgitt type) | 9/19, 3 usikre | **0,47 (0,27–0,68)** |
| H1 instruks / H2 oppretting / H3 navnevedtak | 7/14 (1 usikker) / 1/4 / 1/1 (2 usikre) | 0,50 / 0,25 / 1,00 |
| H: typen alene (juristens type = oppgitt type) | 16/22 | 0,73 (0,52–0,87) |
| **C: riktig holdt tilbake** | 6/10 | **0,60 (0,31–0,83)** |

Ingen av de 24 nye aktørene i utvalget er feil identifisert eller lagt under feil departement. Navneformen er ikke med i tallet: to var feil
(H04, S15), og to har hjemmel i en opphevet instruks som står som Gjeldende i korpuset (H03, H05).

**Hjemmelsfunnene** er svake. Av de 10 feile er 4 opphevede instrukser (som korpuset har som Gjeldende) og 6 feil type: samarbeids- og
oppgaveinstrukser tatt som instruks for aktøren (H06, H09), og «opprette» om en konto eller verneområder (H08, H09). Typene mangler «lov om NAVN»
(S04, S11, Statens pensjonskasse), «vedtekter for NAVN» (S05) og «organiseres … under navnet» (S15). Funnene skrives ikke i basen, så de har ingen
nøkkel i presisjonsregisteret.

## De ti c-ene: forslag

| Kort | Enhet | Riktig holdt tilbake? | Forslag |
|---|---|---|---|
| C01 | Forbrukerrådet (7824) | nei | Koble aktør 37a3d407-548e-4c8e-b247-e07d891599f3 (orgnr 871033382 beholdes) til enhet 7824. Orgnr i databasen (974705834) er en underenhet av vårt |
| C02 | IMDi (38602) | nei | Koble bd70cc5b-274d-4b71-ad9e-364587cbf3e3 (987879696 beholdes) til enhet 38602. 987880562 er hovedkontoret, en underenhet |
| C03 | Maritim pensjonskasse (7810) | nei | Koble fbd69b93-6dd6-4127-be06-aab903c0711b (940415683 beholdes) til enhet 7810. Ingen R før tilknytningsformen er avklart |
| C04 | Vegtilsynet (57043) | nei | Koble 2331338e-34c0-4820-99cf-2b22997e7263 (917928010 beholdes) til enhet 57043. 997871588 er en underenhet fra tiden i Statens vegvesen |
| C05 | Domstolsetaten (13657) + Domstoladministrasjonen (13658) | ja | Koble 34e89712-fac3-403b-8eab-e80e7e175c9b (DOMSTOLADMINISTRASJONEN, 926721720 beholdes) til 13658. Opprett DOMSTOLENE I NORGE (984195796) som aktør koblet til 13657, aktørtype organisatorisk enhet, uten R til departementet, uten navneformen «domstolene», og med en kobling «administreres av» Domstoladministrasjonen (domstolloven § 33; ny R-type, ikke bygget). Unntak fra ordlyden i §11.6 punkt 3, se under |
| C06 | Politi- og lensmannsetaten (55340) + Politidirektoratet (13655) | ja | Koble 6b38d6a7-19c1-4dc8-98e8-6ab2afd3f422 (POLITIDIREKTORATET, 982531950 beholdes) til 13655. Opprett POLITIET (915429785) koblet til 55340, navneform «Politiet» (politiloven § 15 første ledd), R ledes_av departementet; koblingen direktorat → etat viser at ledelsen er delegert |
| C07 | Den høyere påtalemyndighet (55310) + Riksadvokaten (13618) | ja | Opprett RIKSADVOKATEN (971524758) koblet til 13618, navneform etter strpl. § 56 (står i 88 ledd, mangler i katalogen). Opprett DEN HØYERE PÅTALEMYNDIGHET (979529805) koblet til 55310, ledes_av Riksadvokaten, R administrativt_underordnet JD avgrenset etter strpl. § 55 første ledd |
| C08 | Husleietvistutvalget (9631) | ja | Opprett Husleietvistutvalget uten orgnr (det gamle er slettet 2026-01-19; utvalget er lagt til Husbanken), navneform etter husleieloven § 12-5, koblet til 9631. Ingen R før LOV-2025-12-22-127 er lest |
| C09 | Samisk vgs. og reindriftsskole, Kautokeino (21822) | ja | Opprett aktøren uten orgnr (974759896 er en underenhet av 971578807, som dekker begge skolene), koblet til 21822, R til Kunnskapsdepartementet |
| C10 | Samisk vgs., Karasjok (21765) | ja | Som C09, koblet til 21765. Om 971578807 skal bli en fellesaktør, er prosjekteierens valg |

**Regelforslag (A3, ikke bygget):** når orgnr i Forvaltningsdatabasen er en aktiv underenhet med hovedenhet = orgnr til nøyaktig én aktør med
samme navn, kobles aktøren. Det hadde gjort C01–C04 og hovedkontorene i C05 og C06 til a.

## Uenighet som står igjen

Mellom juristen og modellereren: **ingen**. Ett punkt går til prosjekteieren:

- **Domstolene (C05) som unntak fra ordlyden i docs/37 §11.6 punkt 3** («begge blir aktører, med en kobling der direktoratet leder etaten»).
  - *Juristen:* Domstoladministrasjonen har «den sentrale administrasjonen av domstolene» (domstolloven § 33), men leder dem ikke. Domstolene er
    uavhengige, og de står ikke under Justisdepartementet. En kobling «ledes av» eller en R til departementet gir en styringslinje som ikke finnes.
    I runde 1 mente juristen at etaten ikke burde bli aktør i det hele tatt.
  - *Modellereren:* avgjørelsen nevner Domstolsetaten ved navn og binder: etaten blir aktør. Men typen kobling er ikke låst. Derfor: aktøren
    opprettes, uten R til departementet, og koblingen sier «administreres av», ikke «ledes av».
  - Juristen godtok dette i runde 2. Det som gjenstår, er at prosjekteieren bekrefter unntaket og den nye R-typen.

## Andre forslag (ikke bygget)

- R-kanten kan få hjemmel i korpuset (tekstfunn) i stedet for eksternt dokumentert for minst åtte aktører: Norad (FOR-2020-01-31-101 § 1),
  Hovedredningssentralen (FOR-2019-12-06-1740 punkt 1-3), Norec (FOR-2021-06-04-2544 § 1), PST (FOR-2005-08-19-920 § 2), Statens
  pensjonskasse (LOV-1949-07-28-26 § 2), Sysselmesteren (FOR-1953-03-20-3454), Likestillings- og diskrimineringsombudet
  (diskrimineringsombudsloven § 4) og Meteorologisk institutt (vedtektene § 5).
- Utgåtte navneformer: «Norsk Romsenter» (38 ledd), «Sysselmannen på Svalbard» (17 ledd), «Det norske fredskorpset».
- Hjemmelstypene: stram inn H1 til «Instruks for NAVN» og endringer i den; H2 krever aktøren som objekt for «opprette» og kan tillate «den» foran
  organordet når organordet avslutter frasen; nye typer «lov om NAVN» og «vedtekter for NAVN»; foretrekk den nyeste av flere instrukser med samme
  tittel; normaliser bindestrek og tankestrek.
- Navnekilden for en navneform velges på navnet uten tillegget etter komma («Norsk kulturminnefond, Sekretariatet»).

## Rettinger i den delte basen (til prosjekteieren, ikke gjort)

Navneformer (`begreper`):
1. `af655ea7-a2a7-43d3-b1b4-34a0da8f45de`: «Norsk kulturminnefond, Sekretariatet» → «Norsk kulturminnefond», tekstfunn FOR-2003-06-27-801 § 5 første ledd.
2. `5511a743-61c7-4890-b771-22730a8a739f`: «Universitetet i Tromsø - Norges arktiske universitet» → tankestrek («… Tromsø – Norges …»), tekstfunn i korpuset (FOR-2013-02-15-186 ledd 1).
3. `971df08a-23c7-45c5-9818-8fda8c6079ea` (Hovedredningssentralen): hjemmelen flyttes til FOR-2019-12-06-1740 kap. 1 punkt 1-3 annet ledd.
4. `215a62bd-c1bf-418c-bb03-389d451cfeec` (Norec): hjemmelen flyttes til FOR-2021-06-04-2544 § 1 første ledd.

Koblinger og aktører: C01–C10 i tabellen over (fire koblinger til eksisterende aktører, to koblinger av direktorat til hovedkontor, og sju nye
aktører: POLITIET, DOMSTOLENE I NORGE, RIKSADVOKATEN, DEN HØYERE PÅTALEMYNDIGHET, Husleietvistutvalget og de to samiske skolene).

R-kanter som kan få hjemmel i korpuset (valgfritt, ikke feil): `501ecd62-1b24-4e58-b94a-ee5db61a1b96` (Norad), `6f098ae2-84c0-44ce-862c-dd912388d642`
(Hovedredningssentralen), `75b9ea3e-324e-46d6-a61b-0e0f21cd4b7a` (Norec), `5a870468-d0d5-4df8-b8e9-5ebce4c1ff19` (PST),
`03885bc7-c3c5-4149-81aa-61026a7c4836` (Statens pensjonskasse), `8a409e63-254b-4c0c-aa3d-d4457d39bf70` (Sysselmesteren),
`74f78671-99a4-42d0-bc92-4e677a69b171` (LDO), `303c537a-2665-466d-86dd-0a3a7d0af9fd` (Meteorologisk institutt).

Kildefeil i korpuset (status Gjeldende, men opphevet etter Lovdata): `aae8e43d-28e1-4fb0-922b-ee7ea9af3342` (FOR-2004-03-26-576),
`5b86c076-20d5-49a1-bb32-d8d67d5f8531` (FOR-2013-12-13-1498), `d880d326-1b50-4e54-bc92-a83ff848c044` (FOR-2013-09-13-1102),
`593d5265-fb87-4ce3-ab8b-b6e177b7d3b7` (FOR-2018-08-10-1242).

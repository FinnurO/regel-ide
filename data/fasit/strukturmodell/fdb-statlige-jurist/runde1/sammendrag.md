# Juristrunde 1 på #557 (`monster:fdb-statlige`): sammendrag

Grunnlaget er 34 kort i `inndata.json`: H01–H09 (nye aktører med typet hjemmelsfunn), C01–C10 (de ti tvetydige) og S01–S15 (et tilfeldig utvalg av
nye aktører uten typet funn). Basen `regelide` er bare lest med SELECT. Lovdata er lest 2026-12-10 for statusen til instruksene og for
domstolloven § 33 og husleieloven § 12-5. Enhetsregisteret er kontrollert på nytt for 974769484, 971578807 og 979529805. For de andre orgnr er
dataene i kortet brukt. Forvaltningsdatabasen er brukt som ekstern merknad, aldri som hjemmel. Sikt – Kunnskapssektorens tjenesteleverandør.
(u.å.). Forvaltningsdatabasen. Hentet 10. desember 2026, fra https://forvaltningsdatabasen.sikt.no/.

## Tall

**Dom (34 kort):** 17 holder, 16 innvending (9 lav, 7 middels, 0 høy), 1 prinsipiell, 0 kontroller.

| Del | Holder | Innvending lav | Innvending middels | Prinsipiell |
|---|---:|---:|---:|---:|
| H (9) | 1 | 1 | 7 | 0 |
| C (10) | 5 | 4 | 0 | 1 |
| S (15) | 11 | 4 | 0 | 0 |

**Målefeltene**

- **H, aktør:** 9 riktig. **H, departement:** 9 riktig.
- **H, funn (21 funngrupper):** 8 riktig, 10 feil, 3 usikker.
  - Fire av de feile er instrukser for aktøren som er opphevet, men står som Gjeldende i korpuset: H02 g2 og g3, H03 g1 og H05 g1.
  - Seks har feil type: tre samarbeidsinstrukser for PST (H06 g3–g5), «opprette … en konto» (H08 g2), en oppgaveinstruks (H09 g1) og «verneområder
    opprettet» (H09 g2).
  - Usikre: H08 g1 er en endring i en instruks Lovdata oppgir opphevet. H09 g3 og g4 er følgeendringer etter navnebyttet, ikke selve navnevedtaket.
  - Per oppgitt type: H1 instruks 6 riktig, 7 feil og 1 usikker av 14. H2 oppretting 1 riktig og 3 feil av 4. H3 navnevedtak 1 riktig og 2 usikre av 3.
- **C, maling_c:** 6 riktig (det var riktig å holde dem tilbake: C05–C10), 4 feil (C01–C04 kunne trygt vært koblet).
- **C, forslag:** 4 koble_til_eksisterende, 3 opprette_ny_aktor, 2 etat_og_direktorat_med_kobling, 1 annet.
- **S, aktør:** 15 riktig. **S, departement:** 15 riktig.

## De viktigste innvendingene

1. **Opphevede instrukser står som gjeldende i korpuset, og mekanismen bygger på dem** (H02, H03, H05; middels).
   - Norads instrukser fra 2004 og 2013 er opphevet. 2013-instruksen opphever selv 2004-instruksen i § 7 annet ledd, og Lovdata viser at 2013-instruksen
     er opphevet ved FOR-2020-01-31-101. Den gjeldende 2020-instruksen ligger i korpuset, men ble ikke funnet.
   - Instruks for redningstjenesten 2013 er opphevet to ganger. Den gjeldende er Organisasjonsplan for redningstjenesten FOR-2019-12-06-1740.
   - Norecs instruks fra 2018 er opphevet i 2021.
   - For Hovedredningssentralen og Norec står også navneformens hjemmel i den opphevede kilden. Filteret «gjeldende rettskilde» beskytter ikke, fordi
     instruksene står som Gjeldende i korpuset.
2. **Domstolsetaten (C05, prinsipiell).** Avgjørelsen i docs/37 §11.6 punkt 3 nevner Domstolsetaten og Domstoladministrasjonen og gir en kobling
   «der direktoratet leder etaten».
   - Domstoladministrasjonen leder ikke domstolene. Den har «den sentrale administrasjonen av domstolene» (domstolloven § 33).
   - Domstolene er uavhengige, og departementet har ingen alminnelig instruksjonsmyndighet over Domstoladministrasjonen.
   - En etat «Domstolene i Norge» med R administrativt_underordnet til JD og «ledes av» Domstoladministrasjonen ville gi en styringslinje som ikke
     finnes. Regelen bør ha et unntak for domstolene. Hvis domstolene skal ha en samleaktør, bør det være en klasse (§11.6 punkt 2).
3. **Riksadvokaten og Husleietvistutvalget mangler i katalogen** (C07, C08). Maskinen holdt dem riktig tilbake, men funnet er større enn tvetydigheten.
   - «Riksadvokaten» står i 88 ledd i 32 gjeldende kilder og har den overordnede ledelsen av påtalemyndigheten (strpl. § 56 annet ledd). Den finnes
     ikke som aktør eller navneform.
   - Husleietvistutvalget er et faglig uavhengig organ etter husleieloven § 12-5, som ble endret fra 1.1.2026. Det har ikke lenger eget orgnr fordi
     det er lagt inn i Husbanken. Det bør opprettes uten orgnr.
4. **Feil navneform fra Forvaltningsdatabasen** (H04, middels). «Norsk kulturminnefond, Sekretariatet» er sekretariatsenhetens navn. Vedtektene § 5
   bruker «Norsk kulturminnefond». CLAUDE.md §24 advarer mot dette.
5. **H1 og H2 har for mange falske treff** (H06, H08, H09; middels).
   - Samarbeidsinstrukser og oppgaveinstrukser («Instruks om samarbeidet mellom …», «Instruks for statsforvalteren og Sysselmesteren … sitt arbeid
     med …») forutsetter aktøren, men er ikke grunnlag for den.
   - «Opprette» om en konto eller et verneområde er ikke oppretting av aktøren.

## Tverrgående mønstre

- **C3 slår til på underenheter.** I C01–C04 er orgnr i Forvaltningsdatabasen en underenhet, og hovedenheten er orgnr til aktøren hos oss.
  - Det gjelder Forbrukerrådet, IMDi, Maritim pensjonskasse og Vegtilsynet, og det samme gjelder hovedkontorene til Domstoladministrasjonen og
    Politidirektoratet (C05, C06).
  - Orgnr hos oss er riktig i alle seks. Ingen skal rettes.
  - Forslag til regel A3: koble når underenhetens hovedenhet er orgnr til nøyaktig én aktør med samme navn.
- **R har oftere hjemmel i korpuset enn mekanismen antar.** Alle 63 R-kanter er eksternt dokumentert. Underordningen står ordrett i korpuset for blant
  andre:
  - Norad (FOR-2020-01-31-101 § 1)
  - Norec (FOR-2021-06-04-2544 § 1)
  - PST (FOR-2005-08-19-920 § 2)
  - Hovedredningssentralen (FOR-2019-12-06-1740 punkt 1-3)
  - Meteorologisk institutt (vedtektene § 5)
  - Likestillings- og diskrimineringsombudet (diskrimineringsombudsloven § 4 annet ledd)
  - Statens pensjonskasse (lov om Statens pensjonskasse § 2)
  - Sysselmesteren (kgl.res. FOR-1953-03-20-3454)

  Et søk på «administrativt underlagt/underordnet» og «er underlagt» med aktørnavnet eller en definert kortform ville gitt tekstfunn.
- **Grunnlaget er ofte ikke en instruks.** H-typene mangler «lov om NAVN» (Statens pensjonskasse, Riksteatret, Likestillings- og
  diskrimineringsombudet), «vedtekter for NAVN» (Meteorologisk institutt, Norsk kulturminnefond), organisasjonsplaner og formelen «organiseres …
  under navnet» (UiT). H2 fanger heller ikke nynorsk («skipast») eller kortformer i parentes («(ombudet)»).
- **Utgåtte navn mangler.** «Norsk Romsenter» (38 ledd) og «Sysselmannen på Svalbard» (17 ledd) står i gjeldende kilder, men er ikke navneformer.
  Navnevedtaket for Romsenteret er i korpuset. For Sysselmesteren er bare følgeendringene funnet.
- **Rene endringsvedtak** (Norad 2024, Regjeringsadvokaten 2001, PST 2013) er instrukser for aktøren og holder som H1, men hjemmelen bør være
  hovedinstruksen (docs/33 §5.22, uttømt virkning).
- **Tankestrek og bindestrek.** UiT fikk en eksternt dokumentert navneform med bindestrek, mens korpuset har navnet med tankestrek i 20 ledd.
- **Identitet og departement for de nye aktørene holder i alle 24 kort.** Ingen av de 24 nye aktørene i H og S er feil identifisert eller lagt under
  feil departement. Feilene ligger i hjemmelsfunnene og navneformene, ikke i aktørbildet.

## Prinsipielle innvendinger

- **C05:** §11.6 punkt 3 («begge blir aktører, med en kobling der direktoratet leder etaten») passer ikke på domstolene. Domstoladministrasjonen
  administrerer domstolene, men leder dem ikke, og domstolene er ikke administrativt underordnet departementet (domstolloven § 33). Regelen bør ha et
  unntak, og koblingen for politiet bør vise at ledelsen er delegert (politiloven § 15 første ledd). Det er ingen lovbestemt ledelse.

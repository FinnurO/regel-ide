# Juristutfordring: uklarhetene i mst-notat.md

Dato: 2026-12-24. Arbeidet var bare lesing. Paragraftekst er lest i den delte basen (`rettskilder.akn_xml`), ikke på lovdata.no.

Filer i samme mappe:
- mstj-utvalg.json;
- mstj-variasjon.json;
- mstj-mangler.json.

Hver uklarhet nedenfor har en anbefaling og begrunnelsen for den.

## 1. Gravplassmyndighet

**Funn i korpuset**
- Gravplassloven § 23 første ledd: lokal gravplassmyndighet er «det organet som etter Kirkemøtets beslutning opptrer på soknets vegne». I praksis er det kirkelig fellesråd.
- § 23 andre ledd: statsforvalteren kan etter søknad fra kommunen bestemme at ansvaret skal ligge til kommunen.
- § 3 andre ledd: kommunen finansierer.
- § 21: gravplassmyndigheten fastsetter vedtektene, som statsforvalteren godkjenner, mens kommunen fastsetter avgiftene.
- § 9 tredje og femte ledd: kommunen har selv ansvaret for å avgjøre uenighet om hvem som skal sørge for gravferden, og for gravferd når ingen andre gjør det.

**Anbefaling**
1. Gravlegging og fri grav (gravlegging) og feste av grav (gravfeste) blir mastere for aktørgruppen «lokal gravplassmyndighet». Gruppen består av kirkelige fellesråd og kommuner med ansvar etter § 23 andre ledd.
   - Mastrene skal ikke ha `gjelder_forvaltningsniva = kommune`.
   - De skal ikke telles blant de lovpålagte kommunale tjenestene, men vises som «kommunalt finansiert, forvaltet av gravplassmyndigheten».
2. Kommunens egen del legges inn som avvik på instansen:
   - avgiftene etter § 21 andre ledd er et kommunalt vilkårsavvik;
   - finansieringen etter § 3 er et kommunalt bidrag.
3. Gravferd når ingen andre sørger for den (gravferd-kommune), forblir en ren kommunemaster.
4. Avgjørelse ved uenighet om gravferd (§ 9 tredje og fjerde ledd) legges til som ny ren kommunemaster. Se mstj-mangler.json.
5. Søket etter lokale forskrifter må også dekke fellesrådenes gravplassvedtekter, ikke bare kommunale forskrifter.

**Effekt på telleren:** 163 − 2 + 1 = 162 før de andre endringene.

## 2. Bostøtte og andre statlige ordninger

**Prøven:** Hvem treffer vedtaket, og hvem eier regelverket? Om kommunen tar imot søknaden, er ikke avgjørende.

| Ordning | Hvem treffer vedtaket | Hvem eier regelverket | Anbefaling |
|---|---|---|---|
| Bostøtte | Husbanken. Bustøttelova § 7: «Husbanken og kommunane administrerer bustøtteordninga» | Staten | **Statlig master.** Kommunens rolle (mottak, veiledning, kontroll) blir en handling eller medvirkerrolle. Tas ut av de 163. |
| Startlån og boligtilskudd | Kommunen | Staten (forskrift om lån fra Husbanken) og kommunens retningslinjer | Kommunal master med art **kompetanse**, som i forslaget. Kommunen velger selv om den vil ha ordningen. |
| Produksjonstilskudd, avløsning, SMIL, NMSK, drenering og skogfond | Kommunen. Produksjonstilskuddforskriften § 9: «Vedtak om tilskudd fattes av kommunen» | Staten | **Kommunal master**, slik forslaget har det. Kommunen er det organet som treffer vedtaket, og plikten til å behandle søknaden er reell. |
| Jordlova, konsesjonsloven og skogbrukslova | Kommunen, med myndighet overført fra departementet ved forskrift 8. desember 2003 nr. 1479 | Staten | Kommunal master. Heimelen må nevne delegeringsforskriften, fordi lovteksten sier «departementet». |

**Ny fasett:** `myndighetskilde` med verdiene `lov_direkte`, `forskrift_tillagt` og `delegert_statlig`. Fasetten viser forskjellen uten å flytte noen master. Den gjør også synlig at disse mastrene er nasjonalt like av konstruksjon.

**Effekt på telleren:** −1 (bostøtte).

## 3. Vertskommune og interkommunal drift

**Funn i korpuset**
- Kommuneloven § 20-2 og § 20-3: samarbeidskommunen delegerer myndighet til vertskommunen.
- Folkevalgte organer i vertskommunen har ikke instruksjons- eller omgjøringsmyndighet.
- Samarbeidskommunen kan gi instruks og kan omgjøre vertskommunens vedtak etter forvaltningsloven § 35 første ledd.
- Plikten og ansvaret blir altså liggende hos den enkelte kommunen.
- Særlover kan åpne for andre former. Ett eksempel er alkoholloven § 1-7 femte ledd, som gjelder delegering til en interkommunal sammenslutning med klage til vertskommunens klageorgan.

**Anbefaling**
1. **Instansen eies alltid av den ansvarlige kommunen**, aldri av vertskommunen eller IKS-et. Utføreren registreres som en egen rolle på instansen (`utforer` med henvisning til samarbeidsavtalen), i tråd med modellen for ansvarlig og utfører i docs/17.
2. **Et IKS kan ikke uten særlig heimel treffe enkeltvedtak** på vegne av kommunen.
   - Ved renovasjon, brann og feiing utfører IKS-et tjenesten.
   - Forskrifter og gebyrvedtak treffes av hver deltakerkommune.
   - Resultatet er ofte likelydende forskrifter i alle deltakerkommunene.
   - Søket etter lokale forskrifter bør gruppere disse forskriftene etter tekstlikhet, men koble dem til hver kommune.
3. **Klageinstansen kan variere** med samarbeidsformen. Ved alkoholbevilling og vertskommune er det vertskommunens klageorgan. Klageinstans bør derfor være et felt på instansen, ikke på masteren.
4. **Barnevern og andre tjenester med enkeltvedtak** kan ikke legges til et IKS uten særlig heimel. Ingen slik heimel er funnet i barnevernsloven i korpuset. Vertskommune etter kommuneloven § 20-2 eller § 20-3 er den vanlige formen. Modellen bør derfor ikke godta IKS som utfører av enkeltvedtak uten en heimel registrert på instansen.

## 4. Gebyrregulativ kontra forskrift

**Funn i korpuset**

| Paragraf | Hva den sier |
|---|---|
| Pbl. § 33-1 | «Kommunestyret selv kan gi forskrift om gebyr». Skal være forskrift. |
| Matrikkellova § 32 | «regulativ fastsett av kommunestyret sjølv» |
| Eierseksjonsloven § 15 | «Kommunen kan fastsette et seksjoneringsgebyr». Formen står ikke. |
| Bevl. § 28 og havne- og farvannsloven § 33 | Lokal forskrift om gebyr. |
| Vass- og avløpsanleggslova § 4 | «Kommunen kan gi forskrift». |
| Forurensningsloven § 34 | «Kommunen skal fastsette gebyrer». Formen står ikke. |

**Vurdering**
- Om noe er en forskrift, avgjøres av innholdet etter forvaltningsloven § 2 første ledd bokstav c, ikke av hva vedtaket kalles.
- Et generelt gebyrregulativ med satser for alle som bruker en tjeneste, retter seg mot en ubestemt krets. Det er derfor normalt en forskrift i materiell forstand, selv om loven bruker ordet «regulativ».
- Kommunenes praksis spriker. Mange matrikkelregulativer er aldri kunngjort i Norsk Lovtidend.
- Nivået kan derfor ikke bygge på hva vedtaket kalles.

**Anbefaling**
1. **Skill prisen ut som egen fasett**, for eksempel `lokal_pris: {hjemmel, form: forskrift | regulativ | vedtak}`, adskilt fra `niva`.
   - `niva` skal bare måle om lokale regler kan endre vilkårene for tildeling eller innholdet i tjenesten.
   - Ellers blir nesten hver tjeneste med gebyr «lokal_forskrift_mulig», og signalet om trygg sammenslåing drukner.
   - Formålet og resultatet er det samme uansett pris. Det er i tråd med rammen om at vilkårene varierer.
2. **Nivået for matrikkel og seksjonering skal ikke styres av regulativspørsmålet.** For matrikkelsakene finnes det uansett en ekte forskriftsheimel som gjelder et vilkår: forskrift om vinterfrist etter matrikkelforskriften § 18 tredje ledd. Oppmåling, arealoverføring, grensejustering og klarlegging bør derfor stå som lokal_forskrift_mulig. Se mstj-variasjon.json.
3. **Salgs- og skjenketider** (alkoholloven § 3-7 andre ledd og § 4-4 andre ledd) som kommunestyret fastsetter «generelt for kommunen», er forskrift i materiell forstand. «Ofte i lokal forskrift» bør endres til «er forskrift når de fastsettes generelt».
4. **Søket etter lokale forskrifter** må lete etter både forskrift og regulativ og gi funnet merket `form`.

## 5. Kornethetsregelen

**Vurdering:** Regelen er god i prinsippet, men brukes ikke konsekvent. Disse kandidatene bryter regelen og er likevel mastere:
- igangsettingstillatelse og ferdigattest (handlinger i byggesaken);
- skjenkeutvidelse, endringsmelding og bevillingsgebyr;
- vannmåler;
- oppmålingsforretning (saksbehandlingsform);
- karakterklage (klage);
- søskenmoderasjon (uten eget vedtak);
- samlemasteren «Kommunale gebyrer».

Samtidig mangler vedtakstyper som oppfyller regelen:
- tvang etter hol. kap. 9 og pbrl. kap. 4 A;
- bortvising;
- akuttvedtak i barnevernet;
- personlig assistanse og tekniske hjelpemidler i skolen;
- ASK.

Se mstj-mangler.json.

**Anbefaling: presiser regelen med tre prøver.** En kandidat er master bare hvis alle tre er oppfylt:
1. **Egen heimel for avgjørelsen**, enten en rettighet eller en vedtakskompetanse.
2. **Eget formål og resultat** overfor innbyggeren eller virksomheten, ikke bare et steg i en annen sak.
3. **Kan oppstå selvstendig**, det vil si søkes, kreves eller treffes uten en annen pågående sak.

**Følger av prøvene**
- Klage, endring, gebyr, nabovarsel, igangsetting, ferdigattest og oppmålingsforretning blir handlinger.
- Plikter uten søknad, som aktivitetsplikten i barnehage og skole og kommunens tilsyn med barnehager, blir egen art: `plikt_uten_søknad` eller tilsyn. De telles for seg og ikke som tjenester.
- I helse og omsorg er hol. § 3-2 første ledd nr. 6 bokstav a, b og c den naturlige kornetheten. Trygghetsalarm og andre innholdstyper blir variant eller innhold, ikke mastere.

**Tallet på tjenester:** Regelen brukt konsekvent gir omtrent 150–158.

| Endring | Effekt |
|---|---|
| Handlinger og dubletter tas ut | ca. −15 |
| Bostøtte tas ut | −1 |
| Gravlegging og gravfeste flyttes til gravplassmyndigheten | −2 |
| Manglende vedtakstyper legges til (mstj-mangler.json, de med høy eller middels sikkerhet) | ca. +15–18 |

Tallet ligger nær KF-kjernen og støtter fortsatt forklaringen på «ca. 200».

## 6. Øvrige punkter i notatet

**Nr. 3, ikke alle kommuner:** Enig i at dette bør være et flagg og ikke ny struktur. Disse bør legges til:
- helsetjenester på utlendingsinternat (hol. § 3-9 a);
- hjortevilt og vald (bare kommuner som har åpnet jakt ved forskrift);
- viltfond (samme betingelse);
- gravlegging (bare der kommunen er gravplassmyndighet).

Merk at forslaget er feil om jakt: en kommune uten forskrift om hjortevilt har ikke tjenesten, og skal **ikke** vises som hull.

**Nr. 6, samlesøknader:** Søknadsskjemaet bør være en handling med en liste over mastere den gjelder (`gjelder_mastere[]`). Klyngen bør ikke deles per skjemanavn. En samlesøknad er rettslig én søknad som kan gi flere vedtak.

**Nr. 8, nye lover:**

| Lov eller forskrift | Status i korpuset | Følge for kandidatene |
|---|---|---|
| Motorferdselloven 2026 | Ikke i kraft (`ikraft_status = ukjent`, «Kongen bestemmer») | Masteren må bruke 1977-loven og den nasjonale forskriften nå. |
| Viltressursloven | I kraft 1. juli 2026 | Viltforskriften fra 2020 er ikke opphevet ved overgangsforskriften, og hjorteviltforskriften gjelder. |
| Vass- og avløpsanleggslova | I kraft 1. januar 2026 | Har en ny søknadsordning i § 3 som mangler blant kandidatene. |
| Forurensningsforskriften | Ingen noder i korpuset | Forskrift om kommunens myndighet etter forurensningsloven (2024) er i korpuset med noder og gir de lokale forskriftsheimlene (§ 6 og § 7). Bruk den. |

To kommende endringer bør få en ikrafttredelsesvakt på masteren:
- hol. § 3-2 a, der forskriftskompetansen for langtidsopphold flyttes til Kongen;
- finansieringsforskriften for barnehager, der kommunal satsforskrift blir påkrevd fra 2027.

**Nr. 9, grensetilfeller:**
- PPT er en støttetjeneste som avgir sakkyndig vurdering, mens vedtaket fattes under ITO. Den kan godtas som master, men skal ha rolle `tjenesteyting` og ikke telles som vedtakstype.
- Ledsagerbevis er en tilleggstjeneste.
- Tilsyn med barnehager er en plikt uten søknad (se kornethetsregelen).

## 7. Andre forbehold ved rammen «sikkert ingen lokal forskrift»

1. **Lokale planer er ikke forskrifter, men er rettslig bindende og varierer per kommune.** Kommuneplanens arealdel og reguleringsplaner styrer utfallet i byggesak, deling, dispensasjon, avkjørsel og byggegrense.
   - Modellen fanger ikke dette, fordi nivåene bare skiller mellom forskrift og skjønn.
   - Anbefaling: et eget flagg `styres_av_lokal_plan`.
2. **Generelle hjemler.** Politivedtekt (politiloven § 14) og hundeloven kan gi lokale regler som berører tjenester uten egen forskriftsheimel, for eksempel anleggsstøy og torghandel. «Sikker» betyr derfor «ingen særlovsheimel», ikke «ingen lokal regel». Det bør stå i visningen.
3. **Forskrifter uten heimel.** Kommuner gir forskrifter uten heimel, for eksempel om korttidsopphold i forskriften om langtidsopphold.
   - Funn i lf-*.json bør kobles til masteren selv om heimelen ikke passer.
   - De bør merkes `heimel_avvik`, ikke kastes.

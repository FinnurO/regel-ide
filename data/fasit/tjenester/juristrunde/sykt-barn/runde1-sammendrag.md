# Juristrunde 1: sykt barn (99 kort, 12 tjenester)

Vurdert av jurist-utfordrer 2026-12-11 mot korpuset i `regelide` (lovtekst hentet direkte fra `rettskilde_noder`), docs/33 §4.3, docs/17 §12, docs/36 F6 og koden for strukturkanter. Detaljene står i `runde1-utfordringer.json`.

## Antall

| Dom | Totalt | hjemmel (12) | ansvarlig (16) | klageinstans (18) | vilkar (53) |
|---|---:|---:|---:|---:|---:|
| holder | 69 | 2 | 14 | 11 | 42 |
| innvending, høy | 0 | 0 | 0 | 0 | 0 |
| innvending, middels | 7 | 0 | 1 | 6 | 0 |
| innvending, lav | 22 | 10 | 0 | 1 | 11 |
| kontroller | 1 | 0 | 1 | 0 | 0 |
| prinsipiell | 0 | 0 | 0 | 0 | 0 |

Totalt 29 innvendinger (7 middels, 22 lav), 1 kontroller og ingen prinsipielle innvendinger. Ingen innvending gjelder feil rettsgrunnlag eller feil ansvarlig organ. Hovedvalgene står seg: Nav (§ 21-11) og Trygderetten (§ 21-12, trygderettsloven § 2) for folketrygdytelsene, og kommunen og statsforvalteren (pbrl. § 7-2) for de kommunale tjenestene.

## De viktigste innvendingene

1. **Klagekanten i Nav går fra etaten til seg selv (6 kort, middels).** `K klage` fra `virksomhet:889640782` til `virksomhet:889640782` avvises av `ck_strukturkanter_ikke_selv` og av selvkantsjekken i `StrukturkantTjeneste`. Selvkant er bare lov for K normgivning og P innad i en klasse. Premisset blir derfor et hull for alle seks Nav-tjenestene. Juridisk er klageordningen riktig, fordi § 21-12 første ledd gir intern klage til organet direktoratet bestemmer (Nav klageinstans). **Retting:** `til = null` med avgrensningen i `objekt`, eller opprett Nav klageinstans som enhet (G `del_av` etaten) og la `fra` peke på den. Hullet står ikke i `kjente_hull`.
2. **Pasientreiser mangler vedtaksorgan og sørge-for (middels og lav).** P betaling fra «regionalt helseforetak» er en rimelig lesning av forskriften § 25 tredje ledd, men klassen finnes ikke (kjent hull). Det finnes heller ingen K vedtak-kant: forskriften forutsetter at helseforetaket treffer vedtak (§ 9 bokstav b og § 26). Uten den har klagen til statsforvalteren ikke noe vedtak å henge på (F6). RHF-enes sørge-for-ansvar for transport (spesialisthelsetjenesteloven § 2-1 a første ledd nr. 6) mangler også. Alle fire RHF-ene finnes som aktører, så klassen kan opprettes. Klagekortet har `til = null`, som i formatet betyr «ingen motpart». Det er galt.
3. **Kravvilkåret i ftrl. § 22-13 mangler for alle Nav-ytelsene (lav, 6 hjemmelkort).** Krav må settes fram, og ytelser per dag eller måned gis bare tre måneder tilbake (unntak i sjuende ledd). Pasientreiser har den tilsvarende fristen som vilkår, så modellen er inkonsistent.
4. **Hjelpestønad og grunnstønad mangler bortfall ved institusjonsopphold (§ 6-8).** Unntakene er særlig viktige for barn: barn under 18 år beholder hjelpestønaden ved opphold i spesialisthelsetjenesten, og ved langvarige deltidsopphold kan stønaden fortsette så langt det fortsatt er et privat pleieforhold.
5. **Samordningen med hjelpestønad er ikke et vilkår for omsorgsstønad (lav).** Ftrl. § 6-4 sjette ledd er en forrangs- og utmålingsregel. Modellert som vilkår kan den leses som at hjelpestønad må være søkt eller avslått først, og det sier loven ikke.

## Tverrgående mønstre

- **Innledningsledd i stedet for punktnoder.** Flere kort peker på et ledd som slutter med kolon eller er et innledningsledd, mens innholdet står i punktnodene: ftrl. § 9-4 andre ledd, § 9-5 første ledd, § 6-3 første ledd, § 6-5 tredje ledd og § 10-7 første ledd, og hol. § 7-2 a andre ledd. Rettingene peker på punktene (punkt-4 og punkt-5 i § 6-3 er opphevet).
- **Dokumentasjonskrav slått sammen med materielle vilkår.** Legeerklæringene i § 9-16 første og femte ledd er formelle vilkår, men står i materielle, skjønnsbaserte kort (pleiepenger/v3 og opplaeringspenger/v2). Foreslått skilt ut.
- **Beskrivelser som er snevrere enn loven.** Pleie- og opplæringspenger gjelder «et medlem som har omsorg», ikke bare foreldre. Pasientreiser gjelder også fastlege, helsestasjon og tjenester etter ftrl. kap. 5. Avlastning gir ingen individuell rett til avlastning som sådan; plikten er å tilby nødvendig pårørendestøtte, og kommunen velger tiltak.
- **Vurderingstype.** Prognoser og «særlige grunner» bør være hybrid, ikke regelbasert: BPA «behov ut over 2 år», hjelpemidler opphold og hjelpemidler «vanlige leker». Det gjør det samme som forslaget selv gjør med «varig» i ftrl. § 6-2.
- **Ansvarlig Nav.** At etaten bærer kanten når § 21-11 navngir direktoratet, er en slutning. Den er riktig merket som «fortolkning» og er et kjent hull (NAV-loven § 3: direktoratet leder etaten). Den holder.
- **Klage til statsforvalteren etter pbrl. § 7-2.** Den holder for alle de kommunale tjenestene. For avlastning og omsorgsstønad er pårørende «bruker» etter pbrl. § 1-3 bokstav f, så «tekstfunn» står seg.
- **Anke til Trygderetten** holder for alle fem ytelsene. Forskrift om unntak fra anke til Trygderetten § 1 unntar ingen av dem. Trygderettsloven § 2 første ledd bokstav a kan tilføyes som hjemmel.

## Kontroller

- **barnekoordinator/ansvarlig-1:** «skal kommunen oppnevne en barnekoordinator» (hol. § 7-2 a). Bør disposisjonen også modelleres som K oppnevning (kommune → rollen barnekoordinator) etter #352, eller gjelder oppnevning bare verv og organer? Er avgjørelsen et enkeltvedtak? F sorge_for holder som ansvarlig-premiss.

## Manglende vilkår og premisser (ny_rad)

| Kort | Ny rad |
|---|---|
| pleiepenger, opplaeringspenger, omsorgsdager, hjelpestonad, grunnstonad (hjemler) | Formelt vilkår «Krav er satt fram», ftrl. § 22-13 første, tredje og sjuende ledd |
| hjelpemidler/hjemler | Samme vilkår, bare § 22-13 første ledd |
| pleiepenger/v3 | Formelt vilkår: legeerklæring fra spesialisthelsetjenesten (§ 9-16 første og andre ledd) |
| opplaeringspenger/v2 | Formelt vilkår: legeerklæring om at opplæringen er nødvendig (§ 9-16 femte ledd) |
| omsorgsdager/v5 | Tapt inntekt og opphold (§ 9-3 første og andre ledd, § 9-4 første ledd) |
| hjelpestonad/v4 | Ikke opphold i institusjon (§ 6-8 første, femte, sjette og sjuende ledd) |
| pasientreiser/hjemler | Premiss: F sorge_for, klasse:regionalt helseforetak, spesialisthelsetjenesteloven § 2-1 a første ledd nr. 6 |
| pasientreiser/ansvarlig-1 | Premiss: K vedtak, klasse:helseforetak (finnes ikke), pasientreiseforskriften § 26 første ledd, fortolkning |

Grunnstønad § 6-8 er tatt med i rettingen av hjemmelkortet, ikke som ny_rad.

## Ikke kontrollert eller utenfor korpus

- Delegeringsvedtaket til Nasjonalt klageorgan for helsetjenesten (forskrift 2015/12/18/1741) er registrert i korpuset, men har ingen tekstnoder. At pasientreiseklager går til Statsforvalteren, støttes av pbrl. § 7-2 og av praksis (Pasientreiser oversender klagesaker til Statsforvalteren).
- Pbrl. § 2-1 a ser ut til å ligge i korpuset med eId «§2-1» (andre ledd: «rett til nødvendige helse- og omsorgstjenester fra kommunen»). eId-en bør kontrolleres før den brukes som hjemmel.
- Forvaltningsdatabasen er ikke brukt. Ingen av kortene gjelder en organisasjonsendring.

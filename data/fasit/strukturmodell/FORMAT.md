# Fasit-format: strukturelle utsagn om forvaltningen i en rettskilde

Formål: en NØYTRAL annotasjon av hva rettskilden faktisk sier om forvaltningens STRUKTUR — hvem som
finnes, hvordan de er organisert, hvilke relasjoner og hvilken myndighet de har, og hvilke områder de
virker i. Fasiten skal brukes til å MÅLE (1) om en datamodell kan uttrykke utsagnene, og (2) hvor godt en
automatisk konvertering (mønstre + KI) finner dem. Den skal derfor være modell-uavhengig: annoter det
teksten sier, ikke hvordan regel-ide i dag lagrer det.

Ikke annoter: plikter/rettigheter for private, saksbehandlingsregler, frister, materielle vilkår
(«normativt lag», kommer senere). MEN: kompetanse («X kan gi forskrift om …», «X treffer vedtak i saker
etter …», «klage over vedtak etter § 5 går til Y», «X fører tilsyn med at …») ER struktur og SKAL
annoteres — det sier hvem som har hvilken myndighet.

## Prinsipper

- **Ingen gjetting.** Sitatet skal være en eksakt delstreng av nodens tekst (kopier, ikke parafraser).
  Kan en referent ikke avgjøres fra teksten, sett `referent: null` og angi hvordan den MÅTTE løses
  (`oppløsning`).
- **Én rad per utsagn** (en setning kan gi flere utsagn).
- **Usikkerhet er data**: bruk `sikkerhet: "lav"` + `kommentar` heller enn å utelate.
- Passer ingen type: bruk `"annet:<kort_navn>"` og forklar i `kommentar`. Det er nettopp disse som
  avslører hull i modellen — de er verdifulle, ikke feil.

## Fil

Én JSON-fil per hovedrettskilde (inkludert ledsagende forskrifter), UTF-8:

{
  "rettskilde": "<tittel>",
  "eli": "<eli for hovedkilden>",
  "ledsagende": [{"tittel": "...", "eli": "..."}],
  "annotert_av": "KI-agent (Claude), <dato> — UTKAST, ikke menneskelig verifisert",
  "noder_lest": <antall>,
  "aktorer": [ ... ],
  "utsagn": [ ... ]
}

### `aktorer` — ett innslag per DISTINKT omtale-form i kilden (ikke per forekomst)

{
  "id": "a1",
  "tekstform": "Statsforvalteren",            // slik den står (første forekomst)
  "varianter": ["statsforvalteren", "statsforvaltaren"],
  "eid_eksempler": ["kapittel-2/paragraf-2-1/ledd-1", "..."],   // inntil 5
  "antall_forekomster": 12,                  // ca., i denne kilden
  "entitetstype": "rettssubjekt" | "organ" | "organisatorisk_enhet" | "rolle" | "person" | "omrade" | "klasse" | "ordning" | "annet:<x>",
  "undertype": "trygdeordning" | "fond" | "tilskuddsordning",  // [Ny, #353] KUN på entitetstype ordning. Utelatt/null = ikke angitt
  "navngitt": true | false,                  // true = peker på én bestemt (Sametinget, NVE); false = generisk (kommunen, statsforvalteren, departementet)
  "referent": "<konkret navn>" | null,       // kun hvis teksten ALENE avgjør det
  "oppløsning": "tekstlig" | "lovens_departement" | "foregaende_ledd" | "omrade" | "saksforhold" | "forskrift_utenfor" | "ukjent",
  "distributiv": true | false | null,        // gjelder regelen hvert medlem for seg («kommunen skal …» = true)
  "kommentar": "..."
}

Veiledning `entitetstype`:
- rettssubjekt: Staten, en kommune (som juridisk person), fylkeskommune, RHF/HF, stiftelse, AS.
- organ: Stortinget, Kongen (i statsråd), regjeringen, departement, direktorat/tilsyn (organ for staten),
  kommunestyre, styre, nemnd, domstol.
- organisatorisk_enhet: intern enhet uten selvstendig myndighet (avdeling, sekretariat som enhet).
- rolle: en funksjon som innehas av en aktør i en sammenheng (koordinator, kommuneoverlege,
  behandlingsansvarlig, «forvaltningsmyndigheten»).
- klasse: en kategori av subjekter («kommuner i forvaltningsområdet», «språkutviklingskommuner»).
- omrade: geografisk/jurisdiksjonelt område (domssogn, lagdømme, forvaltningsområdet, helseregion, fylke).
- ordning ([Ny, #353]): en IKKE-AKTØR som rettskilden gir en funksjon — folketrygden (undertype trygdeordning), et fond
  (Energifondet), en tilskuddsordning. Den forvaltes av et organ (relasjon `forvaltes_av`), kan tilhøre et rettssubjekt
  (organsammensetning `tilhorer`, BARE når en bestemmelse sier det) og kan være pliktsubjekt («Folketrygden skal dekke …»).
  Rettstekstens subjekt er ikke nødvendigvis modellens rettssubjekt.
Merk dobbeltnatur eksplisitt i kommentar (f.eks. «kommune» både rettssubjekt og område).

### `utsagn` — ett innslag per strukturelt utsagn

{
  "id": "u1",
  "eid": "<node-eid>",   // [ENDRET, #508] noden sitatet står i: ledd, punkt, avslutning («…/avslutning») eller underledd («…/underledd-2»)
  "sitat": "<eksakt delstreng, maks ~30 ord>",
  "kategori": "relasjon" | "kompetanse" | "plikt" | "oppgave" | "medlemskap" | "sammensetning_omrade" | "ansvarsomrade" | "konstituerende" | "organsammensetning" | "annet:<x>",
  "type": "<se lister under>",
  "fra": "a1",                // aktør-id (eller null hvis ikke i teksten)
  "til": "a2",                // aktør-id ELLER null. [ENDRET, #341] For kompetanse: MOTPARTEN («A har klagekompetanse
                              // overfor B»), null når kompetansen ikke har en motpart i teksten. til = fra på
                              // normgivning = selvregulering (avledet, ikke en egen type).
  "objekt": "<for kompetanse: bestemmelse/sakstype/regelverk, f.eks. 'vedtak etter § 3-1', 'forskrift om …'>",
  "normform": "forskrift" | "reglement" | "arbeidsordning" | "vedtekter" | "instruks",  // [Ny, #341] KUN på
                              // normgivningskompetanse; utelatt/null = ikke angitt
  "undertype": "valg" | "ansettelse" | "utpeking" | "oppnevning" | "utnevning" | "konstitusjon"   // oppnevningskompetanse
             | "avsetting" | "oppsigelse" | "avskjed" | "anke" | "tilbakekall",  // [ENDRET, #355] avsettings-, overprøvings-, vedtakskompetanse
                              // [Ny, #352] HVORDAN kompetansen utøves:
                              // KUN på oppnevningskompetanse (valg/ansettelse/utpeking/oppnevning — verbet «velger»,
                              // «ansetter», «utpeker», «oppnevner») og overprovingskompetanse (anke). Utelatt/null = ikke angitt.
                              // Verbene og ordstammene står i kompetanseleksikon.json («undertyper»).
                              // [ENDRET, #355] Avslutning speiler innsetting: avsettingskompetanse har avsetting (verv/styre),
                              // oppsigelse og avskjed; oppnevning også utnevning (embete) og konstitusjon (midlertidig);
                              // vedtakskompetanse har tilbakekall (av tillatelse/autorisasjon)
  "modalitet": "skal" | "kan" | "bor",          // [Ny, #353] KUN på plikt [ENDRET, #368: og oppgave] (L14: modaliteten bevares): «skal», «plikter», «har plikt
                              // til» = skal; «bør» = bor. [ENDRET, juristgjennomgangen 2026-10-09] Normativ presens uten modalverb
                              // («dekkes av staten», «Staten dekker») = skal; «Det samme gjelder …» arver modalverbet i setningen
                              // det viser til; «A kan pålegge B …» = B skal når pålegg er gitt (se under). Utelatt/null = ikke avgjort
  "grunnlag": "offentligrettslig" | "privatrettslig",  // [Ny, #341] KUN på kompetanse; privatrettslig = eierskap/
                              // selskapsrett. Utelatt/null = ikke angitt (settes av et menneske, aldri utledet)
  "delegeringsadgang": "uttrykkelig_tillatt" | "uttrykkelig_forbudt" | "ikke_regulert",
                              // [ENDRET, #367/#335 — erstatter "delegerbar"] KUN på kompetanse (ikke på delegeringskompetansen
                              // selv): det TEKSTEN sier. «X kan delegere» = tillatt; «kan ikke delegeres», «X selv» = forbudt;
                              // bestemmelsen sier ingenting = ikke_regulert. Utelatt = ikke vurdert
  "delegering_slutning": "trolig_delegerbar" | "trolig_ikke_delegerbar",
                              // [Ny, #367/#335] KUN ved ikke_regulert: en SLUTNING etter alminnelige regler, aldri et tekstfunn.
                              // «Kongen» uten «i statsråd» = trolig_delegerbar; «Kongen i statsråd», «Grunnloven § 21» = trolig_ikke
  "kunnskapsstatus": "tekstfunn" | "normalisering" | "fortolkning" | "avledet" | "eksternt_dokumentert" | "uavklart" | "omstridt" | "foreldet",
                              // [Ny, #367] HVORDAN utsagnet er kommet fram (docs/profil/03 §5). Utelatt = ikke vurdert
  "begrunnelse": "...",       // [Ny, #367] for normalisering: regelen som er brukt; for fortolkning: begrunnelsen
  "tolkningsargumenter": ["ordlyd", "kontekst_system", "formal", "forarbeider", "praksis", "reelle_hensyn", "antitetisk_analogisk"],
                              // [Ny, #368] KUN ved kunnskapsstatus fortolkning (docs/profil/03 §6), minst ett. Settes i juristrunder
  "polaritet": "positiv" | "negativ",           // «kan ikke instruere» = negativ
  "avgrensning": "<paragraf/sakstype/vilkår som begrenser utsagnet, ellers null>",
  "betinget": true | false,
  "kilde_utenfor_korpus": true | false,         // utsagnet viser til noe som fastsettes utenfor teksten (kgl.res., vedtekter, «Kongen bestemmer»)
                                                // [ENDRET, #356, lærdom 1 i #309] Feltet gjelder HJEMMELEN: «X kan gi forskrift om …» i loven er
                                                // false (forskriften som gis, er bruken av hjemmelen), og en kilde som er i Lovdata-korpuset er
                                                // aldri utenfor korpus
  "sikkerhet": "hoy" | "middels" | "lav",
  "kommentar": "...",
  "oppdagelseskilde": "monster:<id>"          // [Ny, #307, 2026-10-07] KUN i maskinell konvertering: hvilket mønster/
                                              // hvilken modell som fant utsagnet («monster:forskrift-gi», senere «ki:<modell>»).
                                              // Fasiten (manuell) har ikke feltet. Blir OppdagelsesKilde ved lagring (#313).
  "verifisert_av": "<hvem, hvorfor, dato>"    // [Ny, #312, 2026-10-08] Valgfritt, på utsagn OG aktører: raden er rettet/
                                              // verifisert av et menneske (første bruk: Johanns systemiske rettelse av
                                              // domstollovens inndelingsdel via fasitkontrollen #309). Konverteringen setter det aldri.
}

**[ENDRET, issue #341, Johanns beslutninger 2026-10-08]** Grensen mellom relasjon og kompetanse:
- **Kompetanse** er myndighet: «A har kompetanse av typen X, eventuelt OVERFOR B (`til`), når det gjelder Y
  (`objekt`/`avgrensning`)». Klageinstans, instruksjon, omgjøring, oppnevning, tilsyn med en aktør, avsetting,
  sanksjon, samtykke, overprøving og forelegging er kompetanse med motpart — ikke relasjon.
- **Relasjon** er struktur UTEN myndighet: eierskap, ledelse, sekretariat, rapportering, etterfølger, representasjon —
  og den GJENNOMFØRTE delegeringen (`har_delegert_til`, fra et delegeringsvedtak; ~~unntakene i vedtaket er egne rader
  med negativ polaritet~~ [ENDRET, #356] unntakene i vedtaket står i `avgrensning` på den positive `har_delegert_til`-kanten,
  med hjemmelsstedet i parentes — ingen egne negative rader). Kompetansen til å delegere («X kan delegere til Y») er
  `delegeringskompetanse`.
- [ENDRET, #352] `administrativt_underordnet`, `radgir`, og (under konstituerende) `oppretter` og `avvikler` er avgjort
  som struktur/hendelse, ikke myndighet (Johanns beslutning 4); kompetansen til å opprette eller avvikle er
  `opprettingskompetanse`/`avviklingskompetanse`. `bistar`, `samarbeider_med` og `del_av` står fortsatt under relasjon
  uten å være avgjort.
- Kompetansetypene har en **familie** (struktur, oppnevning, styring, normgivning, kontroll, klage_overproving, vedtak,
  sanksjon) og en **fvl-kategori**; begge er egenskaper ved TYPEN og står i `Strukturkanter.Kompetansetyper` i koden,
  ikke i fasiten. `beslutningskompetanse` står over alle familiene og brukes når teksten bare sier
  «beslutningsmyndighet». `vedtakskompetanse` betyr enkeltvedtak; forskrift er `normgivningskompetanse` med normform
  `forskrift`.
- Konverteringen av fasiten fra de gamle typene er deterministisk: `konvertering-341-kompetanse.py`.

**[ENDRET, issue #352, Johanns beslutninger 2026-10-08]** Restene etter #341:
- Familien `personell` heter **oppnevning**: «En aktør gis myndighet til å bestemme hvem som skal inneha en rolle, et
  verv eller en funksjon.» `velger` (relasjon), `utpekingskompetanse` og `ansettelseskompetanse` er
  `oppnevningskompetanse` med motpart og `undertype` (`valg`, `utpeking`, `ansettelse`; `oppnevning` når teksten sier
  «oppnevner»). `avsettingskompetanse` står i familien oppnevning som motsatsen (hovedøktens tolkning, Johann bekrefter).
- `ankeinstans_for` er `overprovingskompetanse` med motpart og `undertype` `anke` (familien klage og overprøving).
- ~~`foreleggingskompetanse` er i familien kontroll.~~ [FJERNET, #355 — se under] «… skal/må godkjennes av X» / «Godkjenning … gis av X» er
  `godkjenningskompetanse` (styring), ikke `vedtakskompetanse`.
- [Tillegg, Johann 2026-10-08, fasitkontrollen domstolloven u17] Sammensetningen i den enkelte sak er
  `organsammensetning`/`settes_med` (saksavhengig), ikke `har_medlemmer` (organets faste medlemmer): antallet i `objekt`,
  sakstypen i `avgrensning`. Bare u17 er konvertert; u16 og u18 har samme form og venter på Johann.
- Konverteringen er deterministisk: `konvertering-352-oppnevning.py` (fasit 1797 → 1797 utsagn, KI-utdata 1043 → 1043).

**[ENDRET, issue #353, Johanns godkjenning 2026-10-08]** Plikt overfor motpart og ordning:
- **Plikt** (`plikt`) er motstykket til kompetanse: det A SKAL overfor B, der kompetanse er det A KAN. «Kommunen skal inngå
  samarbeidsavtale med det regionale helseforetaket», «Reguleringsmyndigheten skal samarbeide med andre lands
  reguleringsmyndigheter», «Utgiftene skal dekkes av det regionale helseforetaket i pasientens bostedsregion». `fra` =
  pliktsubjektet, `til` = motparten (null når teksten ikke sier det), `modalitet` = skal/kan/bor. Den rike plikten (vilkår,
  unntak, beløp, begunstiget) hører til regellaget (rettsfølge, L16); plikt-utsagnet er den aktørnære projeksjonen.
- **Betalingsmottakeren:** [ENDRET, juristgjennomgangen 2026-10-09] Sier teksten HVEM utgiftene er sine — genitiv («Xs
  utgifter», «Det regionale helseforetakets … utgifter») eller «utgifter som påføres X» — er `til` = X (en ren tekstlesning). Sier
  den bare hva utgiftene går TIL (formål: «utgifter til behandling …», «utgiftene til kontrollkommisjonenes virksomhet»), er `til`
  null. «Yte X kompensasjon», «yter tilskudd til X» sier det. At mottakeren må være en annen enn betaleren, kodes ikke.
- **Pålegg:** «A kan pålegge B …»: «kan» hører til A sin `paleggskompetanse` (styring); B sin plikt er `plikt` med modalitet
  `skal`, avgrensning «når pålegg er gitt», `betinget`, og det konkrete pålegget er en kilde utenfor korpus. «A kan be B om å …» er
  en adgang til å be om bistand, ingen plikt for B (ikke `plikt`).
- **Tapsfordeling** («Dersom pasienten ikke kan dekke utgiftene selv, skal de dekkes av vedkommende helseinstitusjon») er ikke en
  plikt overfor en motpart: `annet:tapsfordeling`.
- **Én rad per pliktsubjekt (L13).** Står begge parter som pliktsubjekt, blir det to rader. Gjensidighet sluttes aldri fra et
  ensidig «A skal samarbeide med B». Samarbeid mellom medlemmer av samme klasse: `fra` = `til` = klassen.
- **Står utenfor:** møteplikt og saksforberedelse (forelegging, oversending, forberedelse av sak), rettigheter som er
  motstykket til en plikt (konsultasjonsrett, høringsrett), plikter for private («Enhver plikter …»).
- `bistar` og `samarbeider_med` er ikke lenger relasjonstyper. Ny relasjonstype `forvaltes_av` (ordning → organet som forvalter
  den), ny organsammensetning `tilhorer` (ordning → rettssubjekt, bare når hjemlet). Ny entitetstype `ordning` med `undertype`.
- Konverteringen er deterministisk: `konvertering-353-plikt.py` (fasit 1797 → 1798 utsagn: 77 til plikt, ett nytt
  `forvaltes_av` slått opp i folketrygdloven § 21-11 a første ledd; KI-utdata 1043 → 1043, 43 til plikt).

**[ENDRET, issue #355, Johanns beslutninger 2026-10-09]** Avslutning speiler innsetting, forelegging etter rettsvirkning:
- **Avslutning:** `avsettingskompetanse` har `undertype` `avsetting` (verv/styre — motsatsen til valg/oppnevning/utpeking),
  `oppsigelse` og `avskjed` (motsatsen til ansettelse). Oppnevning har i tillegg `utnevning` (embete etter Grl. § 21) og
  `konstitusjon` (midlertidig; varigheten i `avgrensning`, den opphører). Ett utsagn per regel (L13): «si opp eller avskjedige»
  er to rader, «kan ikke sies opp eller forflyttes mot sin vilje og kan bare avskjediges etter rettergang og dom» tre
  (oppsigelse, avskjed med avgrensning «unntatt etter rettergang og dom», og `annet:forflytning` — forflytning er ikke avsetting).
- **Tilbakekall** av en tillatelse eller autorisasjon er `vedtakskompetanse` med `undertype` `tilbakekall`, ikke oppnevning.
  Tilbakekall av delegert myndighet hører til delegering.
- **Sanksjon er en funksjon, ikke en type:** en avsetting som er en reaksjon (domstolloven § 33a), er `avsettingskompetanse`;
  vilkåret står i `avgrensning`. `sanksjonskompetanse` er for disposisjoner som selv er reaksjoner (gebyr, tvangsmulkt).
- **Forelegging er ikke en kompetansetype.** Klassifiser etter rettsvirkningen og formålet: bindende svar (godkjenning,
  samtykke, avgjørelse) = MOTTAKERENS kompetanse i familien den alt har, og selve foreleggelsen er saksgang (regellaget);
  rådgivende svar (uttalelse, tolkning, merknader) = `plikt`/`konsultasjonsplikt` fra AVSENDEREN med `modalitet` `kan` eller
  `skal`, `polaritet` negativ for forbud (domstolloven § 51 a: «kan … forelegge tolkningsspørsmålet for EFTA-domstolen» = kan,
  objekt «rådgivende tolkningsuttalelse», ODA artikkel 34 som kilde utenfor korpus; forliksrådene: samme, negativ); kontroll bare
  når mottakeren kan undersøke og følge opp med korreksjon eller reaksjon.
- **Ankeinstans:** målet er ORGANET. «ankeinstans for flere rettskretser» (inndelingsforskriften § 10) er
  `overprovingskompetanse`/`anke` fra lagmannsretten til tingrettene; rettskretsen er `avgrensning` (L1). Paret regnes ut via
  tingrett → lagsogn → lagdømme og lagres ikke dobbelt. «… kan ikke angripes ved anke» er en egen negativ anke-rad.
- **Ankeadgang og partsposisjon er regellaget**, utenfor strukturlaget (som møteplikt): en parts adgang til å anke
  (domstolloven §§ 37, 46) er `annet:partsposisjon`/`annet:ankeadgang`; «Kommunen er part i saken» er `annet:partsposisjon` med
  `til` = null. Den strukturelle delen («paa det offentliges vegne») er relasjon `representerer` (departementet → staten).
- **«X skal ha en Y» for ETT navngitt organ er ikke `skal_finnes`** (T er bare klassenivå): det er G `del_av` (i fasiten
  `relasjon`/`del_av`, som designtest.py regner som G), fra = enheten eller STILLINGEN (en rolle knyttet til nettopp det organet,
  «Høyesteretts direktør»), til = organet. En person kobles til stillingen med I `innehar`.
- **Ingen `modalitet` på strukturkanter.** Struktur med lovhjemmel er lovpålagt; modalitet brukes bare på `plikt`.
- Konverteringen er deterministisk: `konvertering-355-avslutning.py` (fasit 1798 → 1809 utsagn, inkludert juristrundens rettinger; KI-utdata 1043 → 1043).
- Verbet alene avgjør ikke undertypen når disposisjonen er en annen: «kontaktpsykolog utnevnes» er oppnevning (ikke embete).

**[ENDRET, issue #356, 2026-10-09] Konverteringsrester etter #341/#352** (fasitkontrollen #309 v5, tilleggene på #356 og utfallet av
juristdebatten om fasitkortene). Reglene som ikke slo til, er rettet som REGLER i `konvertering-356-fasitrester.py` (deterministisk,
idempotent, også på `ki-utdata/`):
- **Oppretting/avvikling:** konstituerende/oppretter eller avvikler med kompetanseordlyd («kan … opprette/nedsette/beslutte å ha»,
  «maa ikke nedsættes», «treffer vedtak om å opprette/oppløsning», «avgjør om … etablere») → `opprettingskompetanse`/
  `avviklingskompetanse` (#352 beslutning 4), med delegerbar-regelen på sitatet. Hendelsen og plikten («skal opprette») står.
- **«Det kan oppnevnes …»** (passiv, L14) → `oppnevningskompetanse`/`oppnevning`, fra = null, til = organet, ikke `har_medlemmer`.
- **«… kan ikke delegeres»** med paragrafhenvisning → `delegerbar = false` på kompetansene i de paragrafene (samme fra). Den negative
  delegeringsraden står som sporingsgrunnlag. En negativ delegeringsrad som bare er «X selv» og dobler en kompetanse som alt har
  `delegerbar = false`, slettes. Skillet tekstfunn/slutning på feltet hører til #335.
- **«beslutningsmyndighet»** i sitatet → `beslutningskompetanse`, ikke `vedtakskompetanse` (som betyr enkeltvedtak). Interne
  foretaksbeslutninger og fordeling mellom RHF-er er også `beslutningskompetanse` (kortene, ikke en regel: «X avgjør» alene avgjør det ikke).
- **Unntak i et delegeringsvedtak er avgrensning** på den positive `har_delegert_til`-kanten med samme ender — kantene i samme ledd,
  ellers den ene kanten i dokumentet der noden innleder unntakslisten («med følgende unntak»). Hjemmelsstedet står i parentes
  («FOR-2025-06-26-1340 kap. I femte ledd»). Finnes ingen positiv kant, står den negative raden og listes (gjettes ikke).
- **Gjennomført delegering**: `delegeringskompetanse` i et ledsagende delegeringsvedtak der sitatet sier «delegerer», «delegeres» eller
  «Delegeringen omfatter …» → `har_delegert_til` (#341-regelen gjaldt bare den gamle relasjonstypen). «Delegeringen omfatter myndigheten
  til å endre og oppheve forskrift …» er delegeringens rekkevidde, ikke departementets egen normgivning.
- **Negasjon som bare gjentar en positiv rad** (juristkort nr. 30, 50, 62) føres som avgrensning på den positive raden, ikke som egen
  negativ rad.
- `kilde_utenfor_korpus` gjelder HJEMMELEN (lærdom 1): en forskriftshjemmel i loven er ikke kilde utenfor korpus.
- Juristrunden (CLAUDE.md §23) la til 23 rettinger (regel 10 i skriptet), blant annet hovedregelen i domstolloven § 213 første ledd,
  avgrensningen fra § 236 fjerde ledd på hele Tilsynsutvalgets virksomhet, organisasjonsformkravene i hfl § 42 tredje ledd og vilkårene
  for bevilgning i hfl § 16 tredje ledd som egen kompetanse.
- Fasit 1 809 → 1 802 utsagn (13 negative unntaksrader i energiloven og 4 andre rader slettet, 10 nye), KI-utdata 1 043 → 1 042.
- Formatet mangler en oppløsningsverdi for en forskrift som ER i korpuset (lærdom 2): «forskrift_utenfor» brukes inntil videre, med
  kommentar (sameloven a141).

**[ENDRET, issue #367 / #335, 2026-10-15] Utsagnsstatus og delegeringsadgang** (`konvertering-367-utsagnsstatus.py`, deterministisk og
idempotent, også på `ki-utdata/`):
- `delegerbar` er erstattet av `delegeringsadgang` + `delegering_slutning` (D0–D5 i skriptet): D0 delegeringskompetansen selv og negative
  kompetanserader får ingen verdi; D1 «kan ikke delegeres»/«X selv» i sitatet eller samme ledd og D2 «kan ikke delegeres» med
  paragrafhenvisning → uttrykkelig_forbudt; D3 «X kan delegere» i sitatet eller samme ledd og D3b en generell delegeringsfullmakt for
  aktøren i loven («delegere myndighet … såfremt ikke annet fremgår», sameloven § 2-12 tredje ledd) → uttrykkelig_tillatt; D4 en setning i
  paragrafen nevner både delegering og aktøren → ingen verdi, raden listes for Johann; D5 ellers ikke_regulert, og for «Kongen»-aktøren en
  slutning på sitatet («Kongen i statsråd», «Grunnloven § 21» → trolig_ikke_delegerbar; «Kongen» → trolig_delegerbar).
- `kunnskapsstatus` settes bare der regelen er sikker: `normalisering` når typen er avgjort av en RENT ORDFORMBASERT regel i
  kompetanseleksikonet (normgivning og plikt; uttrykket står i sitatet), med regelen i `begrunnelse`. Tekstfunn, fortolkning og avledet
  settes i juristrunder. KI-utdataene får ingen kunnskapsstatus; mønsterlaget setter `normalisering`.
- Fasit, 668 kompetanseutsagn: D0 47, D1 5, D2 3, D3 4, D3b 15, D4 8 (listet), D5 588 (88 trolig delegerbar, 13 trolig ikke delegerbar).
  150 utsagn fikk kunnskapsstatus normalisering. KI-utdata: D0 56, D1 7, D2 3, D3 4, D3b 4, D4 9, D5 659.
- Juristrunden (CLAUDE.md §23) endret reglene: D3b og D0 for negative rader er nye, D4 er innsnevret, K1 er avgrenset til ordformregler.
  Runde 2: kompetansen i selve fullmaktsleddet (sameloven u168) og et sitat med både «Kongen» og «Kongen i statsråd» (energiloven u14)
  får ingen verdi og listes.

**[ENDRET, issue #368, Johanns beslutning 2026-10-15] Oppgave/funksjon** (`oppgave`, kategori F; docs/profil/02-begrepsmanual.md §F):
- Et arbeidsfelt eller ansvar loven legger til en aktør uten at det gir myndighet (kompetanse) eller en plikt overfor en bestemt motpart
  (plikt): «skal samordne», «skal sørge for at», «skal føre register over», «skal veilede om», «skal påse at», «forvaltningsansvaret
  for». `fra` = aktøren, `objekt` = oppgaven (PÅKREVD), `til` = det oppgaven gjelder eller null (aldri = `fra`), `modalitet` bare ved
  modalverb eller normativ presens av en handling (attributiv form: null). **Gir aldri kompetanse eller plikt i seg selv**, heller ikke
  for en tredjepart («A skal sørge for at B …» gir ingen plikt for B).
- «A er sekretariat for B» / «A skal være rådgiver for B» alene er relasjon (`sekretariat_for`/`radgir`); `sekretariatsfunksjon` legges
  til bare når teksten sier hva funksjonen går ut på. «sørge for at X blir hørt» er konsultasjonsplikt, «sørge for at det inngås avtaler»
  med en motpart avtaleplikt.
- `kunnskapsstatus` `fortolkning` med `tolkningsargumenter` når leddet har et kompetanse- eller pliktsignal som måtte vurderes.
- Konverteringen gjør bare det juristrunden avgjorde: `konvertering-368-oppgave.py` leser `juristrunde-368-oppgave.json` (fasit 1 802 →
  1 825, 52 oppgaverader; KI-utdata 1 042 → 1 051, 29).

**[Ny, issue #387, 2026-10-27] Fasiten i appen og `utsagn_utenfor_korpus`.** Fasiten lastes inn i basen som `faglig_vurdert` med
oppdagelseskilde `fasit:<fil>:<id>` (`POST /api/fasit/strukturmodell/import`, docs/33 §5.12). Formatet har fått én valgfri liste på toppnivå:

"utsagn_utenfor_korpus": [{
  "id": "x1", "kategori": "relasjon", "type": "sekretariat_for", "fra": "da", "til": "tilsyn",
  "objekt": null, "polaritet": "positiv", "avgrensning": null,
  "kilde": {"tekst": "Ot.prp. nr. 44 (2000–2001) kap. 11.5.12", "lenke": "https://…", "type": "forarbeider", "dokumentasjon": "primaer"},
  "kunnskapsstatus": "eksternt_dokumentert", "begrunnelse": "…", "kommentar": "…", "verifisert_av": "…"
}]

Den er for utsagn som er avklart i fasitkontrollen, men som ikke står i lovteksten: de har ingen eId og intet sitat, men en kilde utenfor
korpus med type og dokumentasjon (samme lukkede lister som `strukturkanter`, docs/33 §4.3). Aktørene er id-er i samme fil. Første og eneste
rad: domstolloven `x1`, Domstoladministrasjonen `sekretariat_for` Tilsynsutvalget for dommere (kildesøket og rettelsen i #311). Målingene
(`Strukturfasit/`, `designtest.py`) leser bare `utsagn` og ser ikke lista.

Typer per kategori (bruk disse når de passer, ellers "annet:<x>"):
- relasjon (aktør→aktør): `eies_av`, `ledes_av`, `sekretariat_for`, `rapporterer_til`, `etterfolger`,
  `representerer`, `har_delegert_til` (gjennomført delegering, når BÅDE fra og til er gitt),
  `administrativt_underordnet`, `radgir`, `del_av` ([ENDRET, #355] organtilhørighet G: enhet/stilling → organet),
  `forvaltes_av` ([Ny, #353] ordning → organet som forvalter den, hjemlet
  og avgrenset per kapittel/stønadsområde). [ENDRET, #353] bistar og samarbeider_med er plikt.
- kompetanse (aktør→motpart/bestemmelse/sakstype): `beslutningskompetanse`, `opprettingskompetanse`,
  `avviklingskompetanse`, `organisasjonskompetanse`, `oppnevningskompetanse` (med undertype: valg, ansettelse,
  utpeking — X bestemmer hvem som er myndighet —, oppnevning, [#355] utnevning, konstitusjon), `avsettingskompetanse` ([#355]
  undertype avsetting, oppsigelse, avskjed), `instruksjonskompetanse`
  (bruk polaritet), `samordningskompetanse`, `delegeringskompetanse` (X kan delegere), `godkjenningskompetanse`,
  `samtykkekompetanse`, `paleggskompetanse`, `normgivningskompetanse` (med normform), `tilsynskompetanse`,
  `revisjonskompetanse`, `klagekompetanse`, `omgjoringskompetanse`, `overprovingskompetanse` (undertype anke),
  `stadfestingskompetanse`, `vedtakskompetanse` (enkeltvedtak, undertype tilbakekall), `sanksjonskompetanse`,
  `ukjent` (maskinell konvertering: et kompetanseuttrykk verken leksikonet eller KI kan typebestemme — gjettes ikke).
- plikt (aktør/rolle/klasse/ordning → motpart, valgfri): `samarbeidsplikt`, `avtaleplikt` (plikt til å inngå avtale — den
  inngåtte avtalen er en ekstern kilde), `betalingsplikt` (til = betalingsmottakeren, null når teksten ikke sier det),
  `bistandsplikt`, `informasjonsplikt` (gi opplysninger, varsle, utlevere informasjon), `konsultasjonsplikt` (konsultere, innhente
  uttalelse fra; [#355] forelegge for et organ som svarer rådgivende — modalitet kan/skal). [Ny, #353]
- oppgave (aktør/rolle/klasse → område/klasse/aktør, valgfri; objekt PÅKREVD): `forvaltningsoppgave`, `samordningsoppgave`,
  `sorge_for_ansvar`, `oversiktsoppgave`, `bistandsoppgave`, `sekretariatsfunksjon`, `radgivningsoppgave`, `veiledningsoppgave`, `kontrolloppgave`.
  [Ny, #368] Gir aldri kompetanse eller plikt i seg selv (docs/profil/02-begrepsmanual.md §F).
- medlemskap (aktør/klasse → klasse): `medlem_av`, `inngar_i`.
- sammensetning_omrade (område → område): `bestar_av`, `del_av`.
- ansvarsomrade (aktør → område): `har_ansvarsomrade`, `har_jurisdiksjon`, `har_sete_i`.
- konstituerende: `oppretter`, `avvikler`, `skal_finnes` («Hver kommune skal ha …»). [ENDRET, #356] oppretter og avvikler er
  HENDELSEN («som er opprettet i medhold av», «organ nedsatt av»); «X kan opprette/nedsette», «treffer vedtak om å opprette» og
  «avgjør om den vil etablere» er opprettings- eller avviklingskompetanse (kategorien kompetanse).
- organsammensetning: `har_medlemmer` (organets FASTE medlemmer: antall, hvem oppnevner), `har_organ` (rettssubjekt →
  organ, f.eks. «kommunestyret»), `settes_med` ([Ny, #352] sammensetningen i den ENKELTE SAK, saksavhengig: «I andre saker
  enn etter første ledd første punktum settes Høyesterett med fem dommere» — antallet i feltet objekt, sakstypen i feltet avgrensning),
  `tilhorer` ([Ny, #353] ordning → rettssubjektet den tilhører — BARE når en bestemmelse sier det; ellers ingen rad).

## Lesing

Les ALLE noder (ikke stikkprøver). Spørring (bytt RID):

select nd.eid, nd.node_type, nd.overskrift, nd.tekst from rettskilde_noder nd
where nd.rettskilde_id='RID' and nd.entitetsstatus='gjeldende' and not nd.opphevet
order by nd.sorteringsrekkefolge;

Store kilder: les i bolker (offset/limit), men les alt.

## eId etter samlekjøringen (#508, 2026-12-02)

- `eid` er noden sitatet står i. Etter #361 og #508 kan det være en avslutning (`{ledd}/avslutning`, teksten etter en punktliste) eller
  et underledd (`{ledd}/underledd-N`, et nestet ledd i et nummerert ledd).
- `konvertering-508-eid.py` retter eId-en når sitatet har flyttet til en annen node under samme paragraf (nøyaktig ett treff), og
  lister resten. Kjørt mot kopien `regelide_508b` 2026-12-02: 1 910 rader uendret, 2 flyttet (helse-og-omsorgstjenesteloven u179 og
  KI-utdata u122, § 12-4 fjerde ledd → `/avslutning`, #361 AK7), 0 ikke løst. Andre kjøring: 0 endringer.
- Filene uten `eli` øverst (juristrundenes inndata, `regjeringen/`) er arbeidsfiler fra tidligere runder og er ikke rettet.

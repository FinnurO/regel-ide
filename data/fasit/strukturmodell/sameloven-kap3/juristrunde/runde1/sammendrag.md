# Juristrunde 1: sameloven kapittel 3 og forskriftene (jurist-utfordrer)

96 kort vurdert. Utfallet per kort står i `utfordringer.json`.

## Tall

| Dom | Antall |
|---|---:|
| holder | 57 |
| innvending | 37 |
| kontroller | 2 |
| prinsipiell | 0 |

| Alvor (bare innvending) | Antall | Kort |
|---|---:|---|
| høy | 1 | k77 |
| middels | 13 | k04, k40, k47, k53, k55, k56, k61, k62, k69, k71, k73, k75, k79 |
| lav | 23 | k03, k12, k25–k33, k37, k38, k50, k51, k54, k57–k60, k63, k64, k84 |

36 innvendinger gjelder raden og én gjelder noe utenfor raden (k84). Kontroller: k44 og k45.

## Hovedspørsmålet: rettigheter for den enkelte som F hos organet

Grepet holder. Begrepsmanualen §F test 2 sier at private begunstigede hører til regellaget, og at F-raden er projeksjonen. Det er ikke
en slutning om gjensidighet, slik docs/33 §4.4 advarer mot. Plikten for organet er korrelatet til en rett som retter seg mot nettopp det
organet, og teksten forutsetter den selv: § 3-11 («Dersom et offentlig organ ikke følger bestemmelsene i dette kapitlet») og forskrift til
samelovens språkregler § 1 annet ledd («plikter å sørge for at reglene blir fulgt»). Modalitet null der teksten bare sier «har rett til» er
riktig. Begrunnelsen bør ha tolkningsargumentene ordlyd og kontekst_system, med de to bestemmelsene.

Grensen går ved friheter. En rett til å *bruke* samisk overfor andre private (k40, innsatte overfor hverandre og pårørende) har ikke en
ytelse som korrelat, bare en grense for anstaltens kontroll. Den er ikke sorge_for.

## De viktigste innvendingene

1. **k77 (høy) og k69, k71, k73, k75 (middels): forskrift til samelovens språkregler § 3 viser til den gamle § 3-3.** I 2003 ga første
   ledd lokale organer plikt til svar på samisk, muntlig og skriftlig, og annet ledd ga regionale organer plikt til skriftlig svar. Kapitlet
   ble skrevet om fra 1.1.2024, men forskriften ble ikke endret. Kortene leser henvisningene mekanisk som dagens ledd. UiT (k77) får da plikt
   til *samtidig muntlig* svar, den sterkeste retten i kapitlet, i stedet for skriftlig svar. Sametinget, Samisk høgskole og de statlige
   samiske skolene får bare skriftlig svar, selv om forskriften likestilte dem med lokale organer. Kilde for den gamle ordlyden: KMDs
   *Gjennomgang av samelovens språkregler*, som gjengir § 3-3 første og annet ledd. Hvilket ledd i dagens § 3-3 henvisningene svarer til, er
   uavklart og bør stå på uklarhetslisten.
2. **k79 (middels): forvaltningsansvaret for kapittel 3 ble flyttet 1.1.2010.** FOR-2009-12-18-1582 vedlegg 3 punkt 10 (i korpus) gir
   Fornyings-, administrasjons- og kirkedepartementet ansvaret for sameloven. Forvaltningsdatabasen fører det gamle AID (enhet 38000)
   «nedlagt til» JD, BFD og dagens AID (41000), ikke til FAD, selv om same- og minoritetsavdelingen gikk til FAD. En etterfølgerkjede
   bygget fra «nedlagt til» gir dagens AID ansvaret for kapittel 3, og det er feil subjekt. Det samme gjelder tilsynet i forskriften § 1
   første ledd (u270).
3. **k53 (middels): Statsforvalteren som klageinstans har for vid motpart.** Til = klassen offentlig organ gir Statsforvalteren
   klagekompetanse overfor statlige organer. Loven sier «kommunale eller fylkeskommunale organ». Det bør være to rader: kommunene og
   fylkeskommunene i forvaltningsområdet.
4. **k55, k56 (middels): Sametingets tildeling av midler er ikke enkeltvedtak.** Kommunene og fylkeskommunene får midlene som offentlig
   myndighet, ikke «i samme egenskap som en privat person» (fvl. § 2 første ledd bokstav e). Typen bør være beslutning. Fasiten u225 har
   samme feil.
5. **k47 (middels): «nettskole godkjent av departementet» er ingen godkjenningskompetanse i forskriften.** Det er et vilkår som viser til
   voksenopplæringsloven, og der finnes godkjenningen ikke lenger (bare studieforbund siden 2021; § 13 lar gamle godkjenninger gjelde ut
   2026). I samme sak: delegeringsvedtaket 2009/869 punkt 2 annet punktum delegerer Kongens myndighet etter § 3-8 til
   Kunnskapsdepartementet. Det er fortsatt gjeldende, og det bør bli en R `har_delegert_til`-rad.
6. **k61, k62 (middels): «kan etterspørre samisk språkkunnskap» i § 3-14 er ikke K.** Bestemmelsen binder ingen. Den sier at kravet er
   et lovlig kvalifikasjonskrav, og det er regellaget.
7. **k04 (middels): skjemaansvaret ligger hos organet som lager skjemaet.** Objektet binder ansvaret til organet skjemaet skal brukes
   overfor.

## Tverrgående mønstre

- **Til = forvaltningsområdet på domstols- og politiklassene (k25–k28, k32, k33, k37, k38, lav).** Området er kriteriet for klassen,
  ikke det oppgaven gjelder. Pliktene gjelder alle saker og alle kontorer. Til bør være null. På kunngjøringene (k03) holder til =
  forvaltningsområdet, for der står det i teksten.
- **Normalisering der typen ikke følger av en ordform i typetabellen (k03, k54, k57–k60, lav).** «skal skje», «arbeide for» og «drøfte»
  står ikke i tabellen. k54 er fasiten u224, som begrepsmanualen bruker som eksempel på åpent spørsmål 1.
- **Organet teksten navngir, er byttet ut med klassen (k30, k31 «rettens leder»; k50, k51 «kommunestyret selv», lav).** Klasse som fra er
  riktig når teksten sier «kommunen» (#418), men ikke når den navngir organet.
- **«vedtak» om beslutninger som ikke er enkeltvedtak, også i fasiten.** u202 og u203 (domstolsavgjørelser) og u217, u220 og u225 har
  vedtakskompetanse og bør bli beslutning. Kortene k30, k31, k50 og k51 har riktig type, men k55 og k56 ikke.
- **Klassen «offentlig organ i forvaltningsområdet».** Etter § 3-1 nr. 2 omfatter den også landsomfattende organer, fordi tjenestekretsen
  deres omfatter kommunene i området. Det er derfor § 3-2 tredje ledd, § 3-3 femte ledd og § 3-5 annet ledd har egne unntak for dem. Navnet
  og definisjonen i nye_klasser bør si det, så ingen leser klassen som «organer som ligger i området».
- **ikke_modellert:** punktet om del09:punkt-2 sier at ingen av paragrafene har Kongens myndighet i dag. Det overser annet punktum (§ 3-8 →
  Kunnskapsdepartementet, gjeldende). § 3-3 har også Kongens myndighet i dag (femte ledd, u199). Om delegeringen fra 2009 dekker dagens
  § 3-3 femte ledd, kan ikke avgjøres uten den gamle ordlyden (kontroller). Reindriftsforvaltningen og Direktoratet for naturforvaltning
  bør få etterfølgerne sine vurdert (Landbruksdirektoratet og Miljødirektoratet), ikke bare stå på uklarhetslisten. De andre punktene i
  ikke_modellert holder: partsposisjon i § 3-11 annet ledd, språkvalget i § 3-2 fjerde ledd og § 3-3 fjerde ledd, og «bør» i forskriften
  § 2 fjerde ledd.
- **Mangler (utenfor raden):** § 3-3 a gjelder også Finnmarkskommisjonen, som er omfattet av § 3-4 gjennom finnmarksloven § 44 (ny rad på
  k84). Godkjenning av tolk i § 3-4 nr. 3 er en egen rad (k29).

## Prinsipielle innvendinger

Ingen. Modellreglene (F-projeksjon av private rettigheter, klasse som fra, til som gruppen oppgaven gjelder) holder. Innvendingene gjelder
bruken av dem.

## Kontroller (k44, k45)

«i Den norske kirkes menigheter» er et stedsledd. Prestene, som utfører de individuelle kirkelige tjenestene, er ansatt i Den norske kirke
som rettssubjekt [slutning]. Ansvarsbæreren kan derfor være Den norske kirke og ikke klassen av menigheter. Det bør kontrolleres i
kirkeordningen og trossamfunnsloven (ikke kontrollert i korpus).

## Merknad om fremgangsmåten

Jeg slo opp nodekartet i `kanter.json` for å se hvilke aktører kortene peker på (særlig om «Arbeids- og inkluderingsdepartementet» var
enheten fra 2006 eller i dag). Da så jeg modellererens begrunnelse på m01 og k79. Ingen andre begrunnelser er lest. Kildene som er kontrollert:
korpuset (sameloven kap. 3, forskriftene, voksenopplæringsloven, opplæringslova § 3-2, FOR-2009-12-18-1582), Forvaltningsdatabasen (enhet 38000
og 41000) og KMDs gjennomgang av språkreglene for den gamle § 3-3.

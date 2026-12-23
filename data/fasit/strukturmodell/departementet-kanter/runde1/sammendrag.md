# Juristutfordreren, runde 1: «departementet» bundet til et departement som part i en strukturkant

Utvalg: 50 av 311 kanter (d1–d50). Spørsmålet er aktørkoblingen: er departementet i fra/til det departementet ordet «departementet» betyr i leddet, i den rollen kanten gir det? Grunnlaget er docs/37 §14.

Hvordan feltene er brukt:
- `dom` følger aktørkoblingen: holder = riktig, innvending = feil, kontroller = usikker.
- Feil type eller kategori står bare i `kanttype_merknad` og påvirker ikke `dom`, fordi typen er målt i andre runder.
- Aktørkoblingen er «feil» når departementet er feil. Den er også «feil» når ordet i leddet ikke står i rollen kanten gir departementet (d37). I d23 og d43 er departementet part i samme forhold, men typen eller retningen er feil. Der er aktørkoblingen «riktig», og feilen står i merknaden.

## Tall

| | Antall |
|---|---|
| Aktørkobling riktig | 46 |
| Aktørkobling feil | 3 (d30, d45, d37) |
| Aktørkobling usikker | 1 (d28) |
| Dom holder / innvending / kontroller / prinsipiell | 46 / 3 / 1 / 0 |
| Alvor høy / middels / lav | 2 / 1 / 0 |
| Kort med kanttype-merknad | 8 (d10, d23, d28, d33, d36, d37, d43, d45) |

- **Presisjon:** 46 av 50 = 92,0 % (Wilson 95 %: 81,2–96,8 %).
- Uten det usikre kortet: 46 av 49 = 93,9 %.
- Hvis bare departementets identitet telles (d37 regnes som riktig): 47 av 50 = 94,0 %.
- Feil departement: 2 av 50 (d30 og d45). Begge kommer fra samme kilde og har samme årsak.

## De viktigste innvendingene

1. **d30 og d45: sameloven § 2-11, delegeringen fra 2004 (høy).** Bindingen går til dagens Arbeids- og inkluderingsdepartement, men departementet som menes er Kommunal- og regionaldepartementet. Det står i vedtaket selv, og i dag er det Kommunal- og distriktsdepartementet.
   - Lovdatas felt sier «Arbeids- og inkluderingsdepartementet». Det er det gamle AID (2006–2009), som fikk samepolitikken ved res. 16. desember 2005.
   - Forvaltningsdatabasen har to enheter med dette navnet: 38000, nedlagt 2009, og 41000, som er dagens AID.
   - Lovdata fører sameloven og sametingsvalgforskriften under Kommunal- og distriktsdepartementet.
   - Vernet «annet departement navngitt» burde ha slått til, fordi leddet navngir KRD.
   - d45 er i tillegg bare en gjengivelse av Ot.prp. nr. 33 (1986–1987) og gir ingen kompetanse selv.
2. **d37: mandatet for Statens fond i Tromsø § 5-1 annet ledd (middels).** Finansdepartementet er riktig departement, men står som betaler. I leddet fastsetter departementet bare kostnadsrammen. Dekningssetningen er passiv, og tredje ledd sier at kostnadene trekkes fra fondets kapital. Etter FORMAT skal fra være null.
3. **d28: konkursloven § 144 fjerde ledd (kontroller).** Justisdepartementet bestemmer hva utskriften skal inneholde (forskrift om konkursregisteret, FOR-1993-08-23-824). Gebyret fastsettes derimot av Nærings- og fiskeridepartementet i forskrift om gebyr til Brønnøysundregistrene (FOR-2015-12-11-1668), som har hjemmel i § 144. Leddet ser altså ut til å ha to departementer. Kanten bør deles, eller leddet bør bli et funn. Ingen ressortvedtak er funnet.
4. **d43: delegeringen til Oljedirektoratet 1998 (bare kanttype).** Energidepartementet er riktig. Kanten er likevel modellert som en beslutning fra Sokkeldirektoratet med departementet som mottaker. Den burde vært R har_delegert_til fra Energidepartementet.
5. **d23: forskrift om tilskudd til pensjonistorganisasjoner § 15 (bare kanttype).** AID er riktig, men står som mottaker av et «vedtak». Leddet gir AID egen beslutningskompetanse og et samråd med direktoratet, og en beslutning om evaluering er ikke enkeltvedtak.

## Tverrgående mønstre

- **Navnekollisjon i Lovdatas felt.** Lovdatas felt kan bruke et historisk navn som er likt et departement som finnes i dag, men som er en annen enhet: det gamle AID 2006–2009 mot dagens AID. Bindingen tolker navnet som dagens departement. Feilen rammer eldre forskrifter der grunnlaget er «Lovdatas felt (sekundær kilde)», og særlig områder som har flyttet mellom departementer (samepolitikk, integrering, innvandring).
  - Forslag: når hjemmelsfeltet har «Ansvaret … flyttet til X ved res. …» og X har to enheter med samme navn i navnehistorikken, skal det bli et funn (`nedlagt_departement` eller `kildene_spriker`), ikke en binding.
- **Grunnlaget for bindingene.** Alle bindinger med grunnlag «ressortvedtak i korpus» holdt (30 av 30). Bindinger med grunnlag i Lovdatas felt: 16 riktige, 3 feil og 1 usikker av 20. Alle feilene og det usikre kortet (d28, der to departementer ser ut til å dele leddet) har dette grunnlaget.
- **Rollefeil fra KI-kantene.** KI-kantene ga noen ganger departementet rollen som mottaker eller betaler der det ikke står i teksten (d23, d37, d43). Bindingen gir riktig departement, men kanten er gal. Bindingen bør bare tagges i leddet når departementet er subjekt eller uttrykkelig motpart.
- **Gjennomførte delegeringer.** «delegeres til» og «legges til» er modellert som K delegering (adgang) i d33 og d36, men som R har_delegert_til i d8, d26 og d48. Gjennomførte delegeringer bør være R.
- **Navneendringer gikk bra.** OED ble ED, BLD ble BFD, Kulturdepartementet ble KUD, Miljøverndepartementet ble KLD, AD og ASD ble AID, og FAD gikk til AID for SPK. Alle disse ble fulgt riktig.

## Prinsipielle innvendinger

Ingen.

## Etter runde 2 (2026-12-23)

Modellereren godtok d28, d30 og d45 og svarte «delvis» på d37 (`svar.json`). Juristen presiserte og godtok at d37 telles som riktig
aktørkobling (`replikk.json`): tallet måler hvilket departement ordet peker på, ikke rollen departementet har i kanten. Rollefeilene (d23, d37,
d43) står som merknad til kantene. Tallene i `utfordringer.json` og over er fra runde 1; tallene som gjelder:

- riktig 47, feil 2 (d30, d45), usikker 1 (d28);
- 47/50 = 94,0 % (Wilson 95 %: 83,8–97,9 %). Uenighet: ingen.

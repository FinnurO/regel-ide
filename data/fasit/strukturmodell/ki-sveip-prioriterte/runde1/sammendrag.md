# Juristrunde 1: måling av KI-sveipet på de prioriterte lovene

Gjennomført 2026-12-10 av agenten jurist-utfordrer på 70 kort (`inndata.json`, 14 per lov, stratifisert på kategori og lag). Det finnes ingen fasit
for disse lovene. Hvert forslag er vurdert mot leddet og, der det trengtes, mot resten av bestemmelsen i korpuset (`regelide_test`, gjeldende
noder). Organisasjonsendringene er sjekket i Forvaltningsdatabasen via API-et på 5387. Forvaltningsdatabasen er brukt som dokumentasjon,
aldri som hjemmel. Kilde: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 10. desember 2026, fra
https://forvaltningsdatabasen.sikt.no/.

## Tall

**Måling (alle 70):** 55 riktig, 15 feil, 0 usikker (presisjon 79 %).

| Lag | Riktig | Feil | Usikker | Sum | Presisjon |
|---|---:|---:|---:|---:|---:|
| Mønster (`monster:<id>`) | 35 | 1 | 0 | 36 | 97 % |
| KI (`ki:deepseek-ai/DeepSeek-V4-Flash:prioriterte-lover`) | 20 | 14 | 0 | 34 | 59 % |

| Lov | Riktig | Feil | Usikker | Sum |
|---|---:|---:|---:|---:|
| Smittevernloven | 11 | 3 | 0 | 14 |
| Serveringsloven | 12 | 2 | 0 | 14 |
| Konkursloven | 12 | 2 | 0 | 14 |
| Ekteskapsloven | 8 | 6 | 0 | 14 |
| Barnelova | 12 | 2 | 0 | 14 |

| Kategori | Riktig | Feil | Usikker | Sum |
|---|---:|---:|---:|---:|
| K kompetanse | 44 | 12 | 0 | 56 |
| P plikt | 4 | 2 | 0 | 6 |
| F oppgave | 4 | 0 | 0 | 4 |
| R relasjon | 3 | 0 | 0 | 3 |
| T klassenivå | 0 | 1 | 0 | 1 |

| Lag × kategori | Riktig | Feil | Sum |
|---|---:|---:|---:|
| Mønster K | 30 | 1 | 31 |
| Mønster P / F / R | 1 / 1 / 3 | 0 | 5 |
| KI K | 14 | 11 | 25 |
| KI P | 3 | 2 | 5 |
| KI F | 3 | 0 | 3 |
| KI T | 0 | 1 | 1 |

**Dom og alvor:** 42 holder, 28 innvending (13 lav, 11 middels, 4 høy), 0 kontroller, 0 prinsipiell. Alle innvendinger med lav alvorsgrad er
målt som riktig, og alle med middels eller høy som feil.

Merk: utvalget er stratifisert og ikke vektet mot populasjonen. Mønsterlagets kort er for det meste normgivningshjemler («departementet kan i
forskrift …»), der mønsteret er nesten feilfritt. Med 34 og 36 kort per lag er usikkerheten stor (grovt ±15 prosentpoeng for KI).

## De viktigste innvendingene

1. **Partsadgang lest som ankeinstans (p52 ekteskapsloven § 30 a, p67 barnelova § 29 b, høy).** Statsforvalterens og NAVs rett til å
   «erklære anke» eller «anke eller krevje gjenopning» for å ivareta offentlige interesser er lastet som K overproving/anke. Da blir de
   ankeinstans for domstolen. #355 har avgjort dette for domstolloven §§ 37 og 46: annet:partsposisjon/annet:ankeadgang, regellaget.
2. **Feil pliktsubjekt (p54 forskrift om saksbehandling ved separasjon § 7, høy).** «Fra slikt møte skal det settes opp rapport som sendes
   statsforvalteren» er lastet som statsforvalterens informasjonsplikt. Statsforvalteren er mottakeren. Leddet er dessuten saksforberedelse.
3. **Uten hjemmel i leddet (p10 KMDs dispensasjonsvedtak 2020, høy).** Kompetansen til å avgjøre hvem som er «personell i kritiske
   samfunnsfunksjoner», er utledet av samfunnssikkerhetsinstruksen (instruks utenfor korpus), som premissene i vedtaket viser til. Med
   hjemmel i leddet får kanten feil rettsgrunnlag, og typen er vedtak der det er beslutning.
4. **Gjennomført delegering lest som kompetanse til å delegere (p4 FOR-2020-12-21-2890, p51 FOR-2002-04-01-1090, middels).** Begge er
   delegeringsvedtak og skal være R har_delegert_til (FORMAT R0/R7). Mønsterlaget gjør det riktig for samme ordning (p14). I p51 mangler
   mottakeren, Statens ungdoms- og adopsjonskontor. Etter Forvaltningsdatabasen (enhet 7827) het det BUFA fra 2002 og ble innlemmet i
   Barne-, ungdoms- og familiedirektoratet 30.06.2004. Mottakeren er altså en utgått aktør, og saken hører til funnet «utgått aktør».
5. **Vedtak brukt der det ikke er enkeltvedtak (p8, p20, p32, p65, middels).** Det gjelder krav om opplysninger (fasiten:
   annet:innhentingskompetanse, sphl. u229), en generell overgangsfrist, regler for registerutskrift og gebyr (normgivning) og et
   stortingsvedtak (beslutning; fvl. gjelder ikke Stortinget).

Andre feil: tapsfordeling lest som betalingsplikt (p42 konkursloven § 73 tredje ledd), «gi tillatelse» lest som godkjenning i stedet for
vedtak (p45 ekteskapsloven § 2), «er ansvarlig for å avholde» lest som vedtak i stedet for F (p26), «skal ha et vigselstilbud» lest som T i
stedet for F (p56), og klagekant uten motpart der § 10 første ledd navngir folkeregistermyndigheten (p46, mønsterlagets eneste feil).

## Tverrgående mønstre

- **KI-laget feiler på hovedtypen, ikke på aktøren.** 13 av de 14 KI-feilene har rett fra-aktør, og bare p54 har feil subjekt. Feilen er
  typen (vedtak, delegering, overproving, godkjenning, T) eller kategorien. I p52 og p67 er aktøren riktig, men rollen er feil. Aktørløsningen (departementet → lovens departement, Kongen → Kongen i statsråd,
  gamle departementsnavn → dagens enhet) holdt i alle kortene. KMD → KDD, JPD → JD og BLD → BFD er bekreftet som samme enhet i
  Forvaltningsdatabasen (enhet 9000, 13000, 18000).
- **«Vedtak» er KI-lagets standardvalg for K.** Ti av KI-lagets K-kort har typen vedtak, og seks av dem er feil (p8, p10, p20, p26, p32, p65). Regelen om at «vedtak», «bestemmer» og
  «beslutter» ikke er nok uten fvl. § 2, slår ikke inn i KI-laget.
- **Ankestammen i kompetanseleksikonet** («anke» → overprovingskompetanse/anke, verbet «er ankeinstans for») skiller ikke ankeinstans fra
  ankeadgang. To av de fire feilene med høy alvorsgrad (p52, p67, begge fra KI-laget) har denne formen. Det bør bli en sperre: subjektet for «kan (erklære) anke» / «rett til å
  anke» er en part.
- **Delegeringsvedtak:** mønsterlaget treffer «delegeres til», KI-laget leser tittelform og «delegeringsbeslutning» som K delegering. R7 bør
  også dekke delegeringsvedtak uten verbet når kilden er et delegeringsvedtak, og mottakeren bør hentes fra leddet med «delegeres til».
- **Mindre ting (lav):** mønsterlagets objekt kuttes ved 200 tegn (p11, p29, p33, og p7 ved punktlisten). Normform forskrift settes på
  blanketter (p47, p53). Modalitet mangler ved normativ presens (p69). Vilkår står i objektet i stedet for i avgrensningen (p23, p49, p61).
- **Mønsterlaget** var 35 av 36 riktig. Utvalget er dominert av normgivningshjemler, der mønsteret er sikkert. Den ene feilen er en klagekant
  der motparten står i et annet ledd enn sitatet.

## Prinsipielle innvendinger

Ingen. Alle feilene kan rettes med regler som er avgjort (#341, #353, #355, #356, #368). Det som ikke er bygget som type
(annet:ankeadgang, annet:tapsfordeling, annet:innhentingskompetanse, annet:saksforberedelse), er merket `ikke_bygget`.

## Kontroll før levering

70 objekter, ett per id og i samme rekkefølge som inndataene. Gyldig JSON. `alvor` står bare ved innvending. `retting` bruker bare feltnavn
fra `foreslatt` og er null når ingenting rettes. `motargument` står på alle feil-kort. Tallene over er regnet fra `utfordringer.json`.

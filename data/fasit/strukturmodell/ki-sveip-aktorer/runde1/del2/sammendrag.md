# Juristrunde 1, del 2: KI-sveipet for aktører uten hjemmel (kort a36–a70)

Gjennomført 2026-12-16 av agenten jurist-utfordrer (en KI, ikke en menneskelig jurist) på 35 kort fra `../inndata.json` (a36–a70).
Det finnes ingen fasit for disse kildene. Hvert forslag er vurdert mot leddet og mot resten av bestemmelsen eller dokumentet. Kilden er
testkopien `regelide_test` (gjeldende noder), og bare SELECT er brukt. Organisasjonsendringene er sjekket i Forvaltningsdatabasen via API-et på
5387. Den er brukt som dokumentasjon, aldri som hjemmel. Kilde: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen.
Hentet 16. desember 2026, fra https://forvaltningsdatabasen.sikt.no/.

## Tall

Alle 35 kortene i denne delen er fra KI-laget (`ki:deepseek-ai/DeepSeek-V4-Flash:aktorer-uten-hjemmel`). Mønsterkortene ligger i a1–a35.

| Lag | Riktig | Feil | Usikker | Sum | Presisjon (Wilson 95 %) |
|---|---:|---:|---:|---:|---|
| Mønster | 0 | 0 | 0 | 0 | – |
| KI | 22 | 13 | 0 | 35 | 0,63 (0,46–0,77) |

| Kategori (forslaget) | Riktig | Feil | Sum |
|---|---:|---:|---:|
| K kompetanse | 20 | 11 | 31 |
| R relasjon | 1 | 1 | 2 |
| F oppgave | 1 | 1 | 2 |

**Dom og alvor:** 18 holder og 17 innvendinger: 4 lav, 11 middels og 2 høy. Ingen fikk kontroller eller prinsipiell. Alle innvendinger
med lav alvorsgrad er målt som riktig, og alle med middels eller høy som feil.

Riktig med lav innvending: a36, a51, a57, a70. Feil: a39 (høy), a53 (høy), a40, a42, a46, a47, a48, a56, a58, a63, a64, a65, a69 (middels).

Merk: utvalget er tilfeldig per lag og ikke stratifisert på kategori. Med 35 kort er usikkerheten stor (grovt ±15 prosentpoeng).

## De viktigste innvendingene

1. **Styringslinje som ikke finnes (a39, rettshjelploven § 8 annet ledd, høy).** «… innkreves av Innkrevingsmyndigheten med mindre
   departementet bestemmer annet» er lastet som K instruksjon fra Justis- og beredskapsdepartementet til Innkrevingsmyndigheten.
   Innkrevingsmyndigheten (tidligere Statens innkrevingssentral) har ligget under Finansdepartementet siden 2001 og har vært i Skatteetaten
   siden 2015 (Forvaltningsdatabasen enhet 13513). Unntaket gir departementet adgang til å velge en annen innkrevingsordning. Det er en
   beslutning uten motpart, og Innkrevingsmyndighetens egen rolle er en F-oppgave (ny rad foreslått).
2. **Søksmålsadgang lest som vedtakskompetanse (a53, barnelova § 6 første ledd, høy).** «kan Arbeids- og velferdsdirektoratet reise
   saka» er lastet som K vedtak om farskap, men domstolen avgjør farskapet. Det er samme feil som p52 og p67 i forrige runde (partsadgang).
   Lastersperren `Partsadgang.Gjelder` fanger det ikke, fordi den bare gjelder K overproving, og KI-laget valgte vedtak her.
3. **Gjennomført delegering lest som noe annet (a42, a46, a63, middels).** Alle tre er delegeringsvedtak. a46 og a63 er lastet som
   K delegering, og a42 som K vedtak på mottakeren. Etter FORMAT (#356 R0/R7, kort nr. 8) skal de være R har_delegert_til med rekkevidden
   i objekt. Det er samme feil som p4 og p51 i forrige runde. Delegeringsvedtaket i a38 («delegeres til») er riktig lest.
4. **Vedtak brukt om generelle regler (a58, a65, middels).** Generelle overføringslisenser som kunngjøres og kan brukes av alle registrerte
   leverandører, og årlige fradragssatser for alle skattytere, er ikke enkeltvedtak etter fvl. § 2. Riktig er normgivning uten normform.
   a56 (norsk farmakopé) har samme feil med godkjenning: forskriften selv er fastsettingen, og leddet er bruken av kompetansen, ikke
   hjemmelen for den (#309 lærdom 1).
5. **Feil relasjonstype og motpart (a40, a64, middels).** Folketrygdfondets halvårsrapportering er lastet som F bistand til
   Finansdepartementet. Teksten sier at rapporteringen er offentlig og skal offentliggjøres, så riktig er P informasjon uten motpart.
   Opphøret av LMDs etatsstyring av Miljødirektoratet er lastet som negativ R rapporterer_til. Etatsstyring er en styringslinje
   (administrativt_underordnet), og et opphør hører hjemme som gyldig_til på den positive kanten, ikke som negativ polaritet.

Andre feil: «tillate» lest som godkjenning der det er dispensasjon (a47, samme lesning som p45). Forvaltningsklage lest som anke fordi
verbet er «ankes» (a48, #355: verbet avgjør ikke undertypen). En materiell skranke for krisetiltak er lastet som egen negativ vedtakskant
i stedet for avgrensning på den positive kanten (a69, #356).

## Tverrgående mønstre

- **Aktøren er nesten alltid riktig, typen ikke.** Fra-aktøren holder i alle 35 kortene. Feilene er type eller kategori, og to ganger
  rollen: a53 gjør en part til vedtaksorgan, og a39 skaper en styringslinje som ikke finnes.
- **Navneløsningen holder mot Forvaltningsdatabasen.** Petroleumstilsynet → Havindustritilsynet (enhet 29603), Kulturdepartementet →
  Kultur- og likestillingsdepartementet (34000) og BLD → BFD (18000) er samme enhet. Registernavnet «POLITIETS SIKKERHETSTJENESTE DEN
  SENTRALE ENHET» har PSTs orgnr (974769484, enhet 13510), så PST er riktig aktør. Direktoratet for arbeidstilsynet er en egen aktiv enhet
  under Arbeidstilsynet (enhet 7806).
- **Delegeringsvedtak er fortsatt KI-lagets svakeste punkt.** Tre av tretten feil er her. Regelen R7 bør også slå inn når KI-laget
  foreslår K vedtak eller K delegering i en kilde der tittelen er «Delegering av myndighet …».
- **«Vedtak» og «godkjenning» som standardvalg.** 13 av KI-lagets 31 K-kort er vedtak, og 5 av dem er feil (a42, a53, a58, a65,
  a69). Ni er godkjenning, og 2 av dem er feil (a47, a56). Ordformregelen («godkjenne», «godkjent av») treffer godt. «tillate» og «godkjenner følgende
  som del av» gjør det ikke.
- **Partsadgangssperren er for smal.** Den bør gjelde uansett hvilken K-type KI-laget foreslår, og «reise sak(a)» bør være et sterkt tegn
  på linje med «erklære anke».
- **Mindre ting (lav):** normform forskrift på «retningslinjer» (a57, a70, som p47 og p53 før). delegering_slutning er satt for en annen
  aktør enn Kongen (a57). Vilkår mangler i avgrensningen (a36, a51). a36 er dessuten en uttømt overgangsregel fra 2001.

## Prinsipielle innvendinger

Ingen. Alle feilene kan rettes med regler som alt er avgjort (#341, #353, #355, #356, #368, #309 lærdom 1). Det som ikke er bygget som type
(annet:prosessuell_adgang i a53), er merket `ikke_bygget`. Formatet mangler `gyldig_til` i forslaget (a64). Det er en mangel i formatet, og
innvendingen er ført i teksten.

## Ikke kontrollert

- Om forskriften om mekaniske vibrasjoner fra 2005 (a38) og kgl.res. 1988 nr. 250 (a42) fortsatt gjelder.
- Hjemmelen for DMPs fastsetting av norsk farmakopé (a56). Søk på «farmakop» i korpuset ga ingen hjemmel.

## Kontroll før levering

35 objekter, ett per id fra a36 til a70 og i samme rekkefølge som inndataene. Gyldig JSON. `alvor` står bare ved innvending. `retting`
bruker bare feltnavn fra `foreslatt` og er null når ingenting rettes. `implementeringsstatus` står bare når `retting` endrer type.
`motargument` er null overalt (runde 1). Tallene over er regnet fra `utfordringer.json`.

# Tagging #572, runde 1: juristens vurdering

Utvalg: 157 tagger (seed 572; 25 per lag, rolle 7). Hver rad er vurdert for seg etter kriteriene i oppdraget og docs/39 §1 og §4.

## Tall per lag

| Lag | Riktig | Feil | Usikker | Presisjon (riktig/alle) |
|---|---|---|---|---|
| aktor | 23 | 2 | 0 | 92 % |
| generisk | 24 | 1 | 0 | 96 % |
| klasse | 19 | 6 | 0 | 76 % |
| rolle | 7 | 0 | 0 | 100 % |
| omrade | 19 | 3 | 3 | 76 % (88 % hvis de usikre er riktige) |
| forekomst-definisjon | 25 | 0 | 0 | 100 % |
| forekomst-bruk | 24 | 0 | 1 | 96 % |
| **Sum** | **141** | **12** | **4** | **90 %** |

## Viktigste feilmønstre

1. **Kommuneord i geografisk betydning tagges som klasse eller generisk** (6 av 12 feil): klasse-03, -07, -09, -12, -24 og generisk-02. Eksempler er «sonen dekker kommunene X, Y», «rettskretsen dekker kommunene …», «holdes i den kommune der …», «deler av kommuner» og «utvikling i kommunen». Klassen «kommune» er en klasse av aktører, men her viser ordet til området. Et forslag til sperre: «kommunene» fulgt av en rekke egennavn, «deler av kommuner», «i den kommune der» og verbene «dekker» og «omfatter» foran. *Prinsipielt:* vurderingen forutsetter at klasse-taggen bare gjelder kommunen som aktør. Bestemmer modellen at klassen også dekker territoriet, blir disse fem klasseradene riktige.
2. **Spennet står i et lengre egennavn** (4 feil): «Norges Banks pensjonskasse» (aktor-03), «Kriminalasylet i Trondheim» (omrade-21) og «Høgskolen i Finnmark» (omrade-24). Sperrene `egennavn_etter` og `stedsnavn_etter` fanger ikke genitiv-s («Norges Banks …»), og de gjelder ikke for område-laget når et institusjonsnavn står foran «i».
3. **Spennet står i en lovtittel** (2 feil): «lov om Statens undersøkelseskommisjon …» (aktor-25) og «lov … om helsetjenesten i kommunene» (klasse-18). Henvisningen gjelder loven. Et forslag til sperre: et spenn etter «lov(en) [dato] [nr.] om».
4. **Stat som rettssubjekt tagget som område** (1 feil): «som Norge har akseptert» (omrade-01). Med en verbalhandling der Norge er subjekt, er Norge staten og ikke riket.

## Usikre

- omrade-13 og omrade-22: kommunenavn i en tabell over datoer for konstituerende møte (ikrafttredelsen av kommuneloven). Navnet betegner kommunen som organisasjon. En aktørtagg ville vært mer presis.
- omrade-16: «Norges økonomiske sone». Sonen ligger utenfor riket, så genitiven peker på staten som innehaver.
- forekomst-bruk-07: «kontroll som er omfattet av andre gebyrordninger» kan ha en videre betydning enn den definerte (kontroll med krav etter fire bestemte regelverk).

## Sidefunn (påvirker ikke vurderingen)

- Lagret definisjonstekst er avkuttet ved bokstavlister: forekomst-definisjon-08 («særlig») og -13 (smittevernloven § 1-3 nr. 3, der de kumulative vilkårene mangler). Den som viser definisjonen til brukeren, får en rettslig ufullstendig tekst.
- Termnormaliseringen til små bokstaver ødelegger akronymer og egennavn: «metar», «n-arc», «krim», «sevastopol».
- forekomst-bruk-08: «Direktoratet» er definert som Bufdir. Det er en aktørkortform som helst burde vært en aktørtagg.
- Rolle-laget består av seks forsvarsombud-rader og én barnehagemyndighet-rad, så det sier lite om presisjonen generelt.

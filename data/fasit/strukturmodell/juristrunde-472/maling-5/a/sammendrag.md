# Juristutfordring, #472 måling 5 (#503 og #504), runde 1 (47 kort)

Grunnlag:
- Kortene i `inndata.json`, docs/33 §5.20.1 og §5.21.1.
- Kopien `regelide_test`, bare lest med `default_transaction_read_only=on`.
- Lest i korpus:
  - lov 2013 nr. 110 kap. I (alle tre ledd) og lov 2005 nr. 123 § 12;
  - forskrift 2011 nr. 1355 § 16-3 og forskrift 2022 nr. 2124 om grasrotandel;
  - pasientjournalloven § 33, straffeloven 2005 § 411 og opphevingssetningene for Q01–Q06;
  - innholdet i I01, I09, I10 og I27, og opphevingssitatene på radene med `ikke_nevnt`.
- Lovdata på nett er ikke slått opp.

## Klasser per gruppe

| Gruppe | Kort | Riktig | Feil | Usikker |
|---|---|---|---|---|
| N (#503) | N01–N06 | 6 | 0 | 0 |
| I, endrede funn (#504 a) | I01–I17 | 10 | 6 | 1 |
| I, andre rader (#504 a) | I18–I29 | 11 | 1 | 0 |
| Q (#504 b) | Q01–Q06 | 6 | 0 | 0 |
| K (kontroll) | K01–K06 | 5 | 0 | 1 |
| **Totalt** | 47 | **38** | **7** | **2** |

**Feil:** I05, I06, I07, I09, I14, I17 og I28. **Usikker:** I03 og K04.

Bare rollen `ikke_nevnt` vurdert (uten utfallet for funnet): riktig i 26 av 29 I-kort. Feil rolle i I07, I09 og I28.

## Feilmønstre

| Mønster | Kort | Hva skjer | Forslag |
|---|---|---|---|
| A. Kompetanseledd utenfor korpus | I05, I06, I14, I17 (I03 usikker) | Rollen er riktig. Men kompetanseleddet er en forskrift som ikke finnes blant de gjeldende (ukjent, INGEN), så samlet status blir ukjent og funnet forklares bort. I fire av fem er forskriften påviselig opphevet, avløst eller utløpt: 1997 nr. 1322, grasrotandel 2009, tollvedtaket 2009 og petroleumsfondforskriften 1997 (loven er opphevet uten videreføring). Det gamle funnet var materielt riktig, men begrunnet med feil ledd | La ukjent INGEN på et forskrift-kompetanseledd gi funn med premissmangel («grunnlaget ikke funnet blant gjeldende forskrifter»), eller la funnet stå som uavklart i stedet for forklart bort |
| B. Tittelen på en opphevet lov er ukjent for vilkår 4 | I07, I28 | Hjemmelsteksten nevner loven med tittel («lov om verdipapirfond § 6-4», «endringer i lov om offentlige anskaffelser»). Loven er opphevet og ikke i korpus, så vilkår 4 ser ikke tittelen | Hent tittelen fra opphevingssitatet på samme rad. Stopp regelen bare når «lov om <tittel>» står med paragraf etter eller i en endringslovs tittel, ikke inne i en forskrifts tittel (H16 skal fortsatt slå til). Et grovt søk gir 2 av 723 rader |
| C. Gjenstand for vedtakets innhold | I09, I28 (uskadelig i I19, I23, I27) | Lover som et overgangs-, ikrafttredelses- eller departementsvedtak handler om, er gjenstand, ikke uten betydning. I09 ledd 2 legger myndigheten etter regnskapsloven § 1-7, som er aktiv. Likevel gir regelen nytt «hjemmel opphevet» | Gi rollen gjenstand når loven står i vedtakets eget innhold eller i en endringslovs tittel |

## Det viktigste

1. **#503 holder.**
   - Lov 2013 nr. 110 kap. I første ledd gir opphevingen virkning bare fra 1.1.2014, så status «opphevet for nye tilfeller» er riktig både per rad og samlet.
   - Funnteksten følger avgjørelsen.
   - Én merknad som ikke endrer klassen: funnet siterer bare første ledd. Andre og tredje ledd utvider opphevingen til visse eldre tilfeller. Tredje ledd gjelder arv før 2014 der avgiften ikke hadde forfalt innen 1.1.2021. Setningen «for de eldre tilfellene gjelder loven etter ordlyden fortsatt» er derfor for bred. Funnet bør si i én linje at leddene finnes og ikke er lest.
2. **#504 a: regelen er riktig, men den tar bort funn den ikke burde ta** (mønster A).
   - Problemet er ikke rollen. Kjeden er: faller loven uten videreføring, faller også forskriften gitt etter den, og vedtak som bygger på forskriften.
   - Den opphevede loven bak var derfor et gyldig indirekte bevis, så lenge kompetanseleddet ikke kunne vurderes.
3. **#504 b holder.** Alle seks kildefeilene er rene opphevingssetninger med dato og nummer, og de er i kraft. Q01 er omdøpt ved endringer i 2001 og 2002, men det er samme dokument.
4. **Kontrollen holder.**
   - Uten hjemmelsuttrykk er Lovdatas basedOn den eneste kilden til hjemmelen, så det er riktig at regelen avstår (vilkår 2).
   - I K01, K03 og K05 er loven nevnt i tittelen.
   - K04 (EØS-loven for et stortingsvedtak) er usikker, men rollen har ingen virkning der.

## Mindre merknader

- Videreføringsparagrafer i den nye loven er overgangsgrunnlag: petroleumsloven 1996 § 12-1, pasientjournalloven § 33 og straffeloven 2005 § 411. Videreføringen står alt på raden for den gamle loven, så rollen har ingen virkning.
- N05: kompetanseleddet 1997 nr. 629 vises som «aktiv», men vedtaket er selv «opphevet for nye tilfeller». Samlet status blir riktig.
- I09 og I10 er ikrafttredelsesvedtak (vedtaksform blandet). Ikrafttredelsesdelen er uttømt (#446).

## Ikke kontrollert

- Om forskrift 1974 nr. 1 om løfteinnretninger er opphevet (I03). Jeg fant ingen opphevingssetning i korpus.
- Om Etikkrådet avløste folkerettsrådet i 2004 (I05). Konklusjonen står uansett, fordi loven er opphevet uten videreføring.
- De 723 radene utover utvalget og de to grove søkene.

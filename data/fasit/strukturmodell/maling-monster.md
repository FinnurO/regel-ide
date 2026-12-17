# Måling: mønsterkonvertering mot strukturfasiten

Generert av `MonsterStrukturkonvertererMalingTests` (`src/RegelIde.Data.Tests/Strukturfasit/`) — **ikke rediger for hånd**.
Kjør `dotnet test src/RegelIde.Data.Tests --filter "FullyQualifiedName~Strukturfasit"` for å regenerere. Sak: #307, designgrunnlag: `docs/33` §5.

**Forbehold:** fasiten er KI-annotert og ikke menneskelig verifisert (`docs/33` §2). Tallene er bare så gode som fasiten,
og tersklene i testen er regresjonsvern, ikke kvalitetskrav — de låses først etter gjennomgangen i #309.

**Treffregel:** samme eId + kategori + type, og for hvert endepunkt fasiten har (fra/til): samme tekstform uten skille på store/små
bokstaver, der «tekstform» er aktørens tekstform ∪ varianter (minst én felles skrivemåte). Én-til-én. «Uten endepunktkrav» =
bare eId + kategori + type — forskjellen mellom de to viser hvor mye av feilen som er feil/manglende aktør, ikke feil gjenkjenning.

## Totalt

1825 fasitutsagn, 937 predikerte, 867 treff → presisjon **92,5 %**, gjenfinning **47,5 %**
(uten endepunktkrav: presisjon 94,9 %, gjenfinning 48,7 %).

## Per kategori (kanttype, `docs/33` §4.3)

Bokstaven følger `STD`-tabellen i `designtest.py`. `annet:*`-typer står i egen rad. P = plikt overfor motpart (#353; samarbeid og bistand var «senere lag» før). F = oppgave/funksjon (#368).

| Kategori | Fasit | Predikert | Treff | Presisjon | Gjenfinning | Presisjon u/endepunkt | Gjenfinning u/endepunkt |
|---|---:|---:|---:|---:|---:|---:|---:|
| R | 104 | 4 | 3 | 75,0 % | 2,9 % | 75,0 % | 2,9 % |
| K | 595 | 321 | 282 | 87,9 % | 47,4 % | 89,7 % | 48,4 % |
| P | 77 | 31 | 18 | 58,1 % | 23,4 % | 64,5 % | 26,0 % |
| F | 52 | 6 | 4 | 66,7 % | 7,7 % | 83,3 % | 9,6 % |
| M | 47 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| O | 177 | 122 | 109 | 89,3 % | 61,6 % | 98,4 % | 67,8 % |
| A | 447 | 419 | 419 | 100,0 % | 93,7 % | 100,0 % | 93,7 % |
| G | 45 | 6 | 4 | 66,7 % | 8,9 % | 100,0 % | 13,3 % |
| I | 0 | 0 | 0 | – | – | – | – |
| T | 19 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| annet | 262 | 28 | 28 | 100,0 % | 10,7 % | 100,0 % | 10,7 % |

## Per kilde

| Kilde | Fasit | Predikert | Treff | Presisjon | Gjenfinning | Presisjon u/endepunkt | Gjenfinning u/endepunkt |
|---|---:|---:|---:|---:|---:|---:|---:|
| domstolloven | 779 | 542 | 518 | 95,6 % | 66,5 % | 96,7 % | 67,3 % |
| energiloven | 242 | 117 | 110 | 94,0 % | 45,5 % | 94,0 % | 45,5 % |
| helse-og-omsorgstjenesteloven | 200 | 58 | 52 | 89,7 % | 26,0 % | 93,1 % | 27,0 % |
| sameloven | 288 | 133 | 118 | 88,7 % | 41,0 % | 97,7 % | 45,1 % |
| spesialisthelsetjenesteloven | 316 | 87 | 69 | 79,3 % | 21,8 % | 81,6 % | 22,5 % |

## Per type mønsterlaget produserer

| Kategori / type | Fasit | Predikert | Treff | Presisjon | Gjenfinning | Presisjon u/endepunkt | Gjenfinning u/endepunkt |
|---|---:|---:|---:|---:|---:|---:|---:|
| K kompetanse / normgivningskompetanse | 208 | 198 | 183 | 92,4 % | 88,0 % | 92,9 % | 88,5 % |
| K kompetanse / vedtakskompetanse | 144 | 78 | 61 | 78,2 % | 42,4 % | 78,2 % | 42,4 % |
| K kompetanse / godkjenningskompetanse | 8 | 7 | 6 | 85,7 % | 75,0 % | 85,7 % | 75,0 % |
| K kompetanse / klagekompetanse | 22 | 9 | 7 | 77,8 % | 31,8 % | 100,0 % | 40,9 % |
| R relasjon / administrativt_underordnet | 5 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| G organsammensetning / har_medlemmer | 20 | 6 | 4 | 66,7 % | 20,0 % | 100,0 % | 30,0 % |
| K kompetanse / oppnevningskompetanse | 82 | 10 | 7 | 70,0 % | 8,5 % | 100,0 % | 12,2 % |
| K kompetanse / instruksjonskompetanse | 26 | 4 | 4 | 100,0 % | 15,4 % | 100,0 % | 15,4 % |
| K kompetanse / delegeringskompetanse | 18 | 9 | 8 | 88,9 % | 44,4 % | 88,9 % | 44,4 % |
| R relasjon / har_delegert_til | 9 | 4 | 3 | 75,0 % | 33,3 % | 75,0 % | 33,3 % |
| K kompetanse / tilsynskompetanse | 25 | 5 | 5 | 100,0 % | 20,0 % | 100,0 % | 20,0 % |
| K kompetanse / beslutningskompetanse | 12 | 1 | 1 | 100,0 % | 8,3 % | 100,0 % | 8,3 % |
| F oppgave / samordningsoppgave | 6 | 3 | 2 | 66,7 % | 33,3 % | 100,0 % | 50,0 % |
| P plikt / samarbeidsplikt | 21 | 9 | 7 | 77,8 % | 33,3 % | 77,8 % | 33,3 % |
| P plikt / avtaleplikt | 3 | 3 | 2 | 66,7 % | 66,7 % | 100,0 % | 100,0 % |
| P plikt / betalingsplikt | 18 | 19 | 9 | 47,4 % | 50,0 % | 52,6 % | 55,6 % |
| P plikt / informasjonsplikt | 13 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| P plikt / konsultasjonsplikt | 10 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| F oppgave / oversiktsoppgave | 8 | 2 | 2 | 100,0 % | 25,0 % | 100,0 % | 25,0 % |
| F oppgave / veiledningsoppgave | 8 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| F oppgave / kontrolloppgave | 1 | 0 | 0 | – | 0,0 % | – | 0,0 % |
| F oppgave / forvaltningsoppgave | 4 | 1 | 0 | 0,0 % | 0,0 % | 0,0 % | 0,0 % |
| A ansvarsomrade / har_sete_i | 65 | 62 | 62 | 100,0 % | 95,4 % | 100,0 % | 95,4 % |
| O sammensetning_omrade / bestar_av | 177 | 122 | 109 | 89,3 % | 61,6 % | 98,4 % | 67,8 % |
| A ansvarsomrade / har_ansvarsomrade | 379 | 357 | 357 | 100,0 % | 94,2 % | 100,0 % | 94,2 % |
| annet ansvarsomrade / annet:sogner_til | 28 | 28 | 28 | 100,0 % | 100,0 % | 100,0 % | 100,0 % |

### Per kilde, K normgivningskompetanse — fasitens forskriftskompetanse før #341 (terskel ≥ 0,9 presisjon)

| Kilde | Fasit | Predikert | Treff | Presisjon | Gjenfinning | Presisjon u/endepunkt | Gjenfinning u/endepunkt |
|---|---:|---:|---:|---:|---:|---:|---:|
| domstolloven | 38 | 37 | 32 | 86,5 % | 84,2 % | 86,5 % | 84,2 % |
| energiloven | 65 | 61 | 58 | 95,1 % | 89,2 % | 95,1 % | 89,2 % |
| helse-og-omsorgstjenesteloven | 39 | 37 | 36 | 97,3 % | 92,3 % | 97,3 % | 92,3 % |
| sameloven | 19 | 16 | 13 | 81,3 % | 68,4 % | 87,5 % | 73,7 % |
| spesialisthelsetjenesteloven | 47 | 47 | 44 | 93,6 % | 93,6 % | 93,6 % | 93,6 % |

## Per mønster

«Gjenkjent» = andelen av mønsterets utsagn der fasiten har et utsagn med samme eId + kategori + type (uansett aktør, ikke én-til-én).
Stor avstand mellom presisjon og gjenkjent betyr at mønsteret finner riktig utsagn, men feil eller manglende aktør.

| Mønster | Type | Predikert | Treff | Presisjon | Gjenkjent | Korpusgrunnlag (`docs/33` §1) |
|---|---|---:|---:|---:|---:|---|
| `forskrift-gi` | normgivningskompetanse | 105 | 97 | 92,4 % | 95,2 % | docs/33 §1: «kan gi forskrift om» 5651 treff, 100 % presisjon. |
| `forskrift-i-ved` | normgivningskompetanse | 64 | 61 | 95,3 % | 95,3 % | docs/33 §1: variant av «kan gi forskrift om» (5651 treff, 100 %); formen er ikke målt separat. |
| `forskrift-naermere-regler` | normgivningskompetanse | 22 | 20 | 90,9 % | 95,5 % | Ikke målt i docs/33 §1. Med fordi lovteksten bruker «gi (nærmere) regler» om forskrift uten å si ordet; presisjonen måles mot fasiten. |
| `forskrift-gitt-av` | normgivningskompetanse | 7 | 5 | 71,4 % | 71,4 % | Ikke målt i docs/33 §1 (passiv form av forskriftskompetanse). Krever at aktøren står i setningen. |
| `vedtak-treffe` | vedtakskompetanse | 24 | 19 | 79,2 % | 79,2 % | docs/33 §1: «treffer vedtak / avgjøres av» 1465 treff, 73 % presisjon. |
| `vedtak-avgjores-av` | vedtakskompetanse | 21 | 12 | 57,1 % | 57,1 % | docs/33 §1: «treffer vedtak / avgjøres av» 1465 treff, 73 %. Krever at aktøren står i setningen — «av» uten aktør er ikke et kompetanseutsagn. |
| `vedtak-godkjennes-av` | godkjenningskompetanse | 7 | 6 | 85,7 % | 85,7 % | Ikke målt i docs/33 §1. [ENDRET, #352] Gir godkjenningskompetanse (familien styring), ikke vedtakskompetanse (Johanns beslutning 3); mønsteret krever at godkjen … |
| `vedtak-forvaltningsverb` | vedtakskompetanse | 26 | 26 | 100,0 % | 100,0 % | Ikke målt i docs/33 §1. Tatt med etter fasitens falske negative: energiloven uttrykker vedtakskompetanse nesten bare slik, ikke som «treffe vedtak». Verbet «pål … |
| `vedtak-avgjor` | vedtakskompetanse | 7 | 4 | 57,1 % | 57,1 % | Ikke målt separat i docs/33 §1 (del av «avgjøres av»-familien). |
| `klage-paklages-til` | klagekompetanse | 4 | 3 | 75,0 % | 100,0 % | docs/33 §1: «klageinstans for / påklages til» 1718 treff, 67 % presisjon. Førsteinstansen er ofte implisitt. |
| `klage-er-klageinstans` | klagekompetanse | 3 | 2 | 66,7 % | 100,0 % | docs/33 §1: «klageinstans for / påklages til» 1718 treff, 67 %. |
| `klage-ikke-paklages` | klagekompetanse | 2 | 2 | 100,0 % | 100,0 % | docs/33 §1: del av «klageinstans for / påklages til» (1718 treff, 67 %); negativ form ikke målt separat. |
| `administrativt-underordnet` | administrativt_underordnet | 0 | 0 | – | – | docs/33 §1: 775 treff på «underordnet», 13 % — signalet er KUN i frasen «administrativt underordnet», som er det eneste mønsteret tar. |
| `har-medlemmer` | har_medlemmer | 6 | 4 | 66,7 % | 100,0 % | docs/33 §1: «består av N medlemmer» 147 treff, 100 % presisjon. |
| `oppnevnt-av` | oppnevningskompetanse | 5 | 2 | 40,0 % | 100,0 % | docs/33 §1: «oppnevner / utnevner» 1422 treff, 33 % presisjon. |
| `oppnevner-aktivt` | oppnevningskompetanse | 5 | 5 | 100,0 % | 100,0 % | docs/33 §1: «oppnevner / utnevner» 1422 treff, 33 %. |
| `instruksjon-kan-ikke-instrueres` | instruksjonskompetanse | 4 | 4 | 100,0 % | 100,0 % | docs/33 §1: «instruere» 908 treff, 27 % — og nesten bare NEGATIV («kan ikke instruere») = uavhengighet. Mønsteret tar bare den negative formen. |
| `instruksjon-kan-ikke-instruere` | instruksjonskompetanse | 0 | 0 | – | – | docs/33 §1: «instruere» 908 treff, 27 %, nesten bare negativ. |
| `delegerer-kan-delegere` | delegeringskompetanse | 9 | 8 | 88,9 % | 88,9 % | docs/33 §1: «delegerer til» 2875 treff, 47 % presisjon — nesten alltid avgrenset til paragraf (avgrensningen tolkes ikke her). |
| `delegerer-delegeres-til` | har_delegert_til | 4 | 3 | 75,0 % | 75,0 % | docs/33 §1: «delegerer til» 2875 treff, 47 %. |
| `tilsyn-forer-tilsyn` | tilsynskompetanse | 5 | 5 | 100,0 % | 100,0 % | docs/33 §1: «fører tilsyn med at …» 2246 treff, ~33 % presisjon, og «tilsyn med aktør» ≈ 0 % som kompetanse. Første versjon tok alle objekter og fikk 5 av 9 mot … |
| `beslutning-beslutningsmyndighet` | beslutningskompetanse | 1 | 1 | 100,0 % | 100,0 % | Ikke målt i docs/33 §1. Tatt med etter Johanns beslutning 3 på #341 («beslutningsmyndighet» → beslutning). |
| `samordning-samordne` | samordningsoppgave | 3 | 2 | 66,7 % | 100,0 % | Ikke målt i docs/33 §1. Tatt med etter Johanns beslutning 3 på #341 («samordne» → samordning). [ENDRET, #368] Gir samordningsOPPGAVE (F), ikke kompetanse — Joha … |
| `plikt-samarbeide` | samarbeidsplikt | 9 | 7 | 77,8 % | 88,9 % | docs/33 §1: «samarbeider med» 966 treff, 40 % presisjon (oppgavebundet, generisk motpart). Tatt inn etter Johanns godkjenning av #353 (energiloven:u27). |
| `plikt-inngaa-avtale` | avtaleplikt | 3 | 2 | 66,7 % | 100,0 % | Ikke målt i docs/33 §1. Tatt inn etter Johanns godkjenning av #353 (helse- og omsorgstjenesteloven § 6-1, a44): avtaleplikten er en P-kant; den inngåtte avtalen … |
| `beslutning-kan-inngaa-avtale` | beslutningskompetanse | 0 | 0 | – | – | Ikke målt i docs/33 §1. Tatt inn etter prosjekteierens avgjørelse 2026-12-17 (docs/37 §12.5, a13). |
| `plikt-dekkes-av` | betalingsplikt | 12 | 5 | 41,7 % | 50,0 % | Ikke målt i docs/33 §1 (finansiering sto utenfor strukturlaget til #353). Tatt inn etter Johanns godkjenning av #353 (spesialisthelsetjenesteloven:u269, a39). |
| `plikt-dekke-utgifter` | betalingsplikt | 7 | 4 | 57,1 % | 57,1 % | Ikke målt i docs/33 §1. Den aktive formen av plikt-dekkes-av, samme leksikonregel-familie (betalingsplikt). |
| `plikt-gi-opplysninger` | informasjonsplikt | 0 | 0 | – | – | Ikke målt i docs/33 §1 (informasjonsdeling sto utenfor strukturlaget til #353). Tatt inn etter Johanns godkjenning av #353 (energiloven:u201). |
| `plikt-innhente-uttalelse` | konsultasjonsplikt | 0 | 0 | – | – | Ikke målt i docs/33 §1. Tatt inn etter Johanns godkjenning av #353 (konsultasjonsplikt). |
| `oppgave-fore-oversikt` | oversiktsoppgave | 2 | 2 | 100,0 % | 100,0 % | Ikke målt i docs/33 §1. Tatt inn etter #368 (domstolloven u171/u198: «Fortegnelse over de valgte meddommere føres av kommunen», «Registeret over sidegjøremål fø … |
| `oppgave-veilede` | veiledningsoppgave | 0 | 0 | – | – | Ikke målt i docs/33 §1. Tatt inn etter #368 (barnehageloven-piloten #375: «veilede og påse»). |
| `oppgave-pase` | kontrolloppgave | 0 | 0 | – | – | Ikke målt i docs/33 §1. Tatt inn etter juristrunden i #368 (barnehageloven § 10 «påse at» mot § 53 «fører tilsyn med»). |
| `oppgave-forvalte` | forvaltningsoppgave | 1 | 0 | 0,0 % | 0,0 % | Ikke målt i docs/33 §1. Tatt inn etter #368 (folketrygdloven § 21-11 a: «Helsedirektoratet skal forvalte kapittel 5»). |
| `har-sete-i` | har_sete_i | 1 | 1 | 100,0 % | 100,0 % | Ikke målt i docs/33 §1. Fast lovformulering for sete; Y tas slik den står («rikets hovedstad»), uten oppslag. |
| `inndeling-kommune-i-fylke` | bestar_av | 47 | 39 | 83,0 % | 100,0 % | Ikke målt i docs/33 §1. Fylkestilhørigheten står eksplisitt i setningen. |
| `inndeling-rettskrets` | har_ansvarsomrade | 357 | 357 | 100,0 % | 100,0 % | docs/33 §1 nevner strukturerte kommunelister i inndelingsforskrifter som høypresisjonskilde (ikke tallfestet). |
| `inndeling-rettssted` | har_sete_i | 61 | 61 | 100,0 % | 100,0 % | Samme kilde som inndeling-rettskrets. |
| `inndeling-kommuneliste` | bestar_av | 56 | 56 | 100,0 % | 100,0 % | Strukturerte kommunelister (docs/33 §1, ikke tallfestet). Retnings- og komplementdefinisjoner kan ikke avgjøres uten et områderegister (#312). |
| `inndeling-utgjor` | bestar_av | 15 | 10 | 66,7 % | 100,0 % | Strukturerte lister i inndelingsforskrifter (docs/33 §1, ikke tallfestet). |
| `inndeling-sogner` | annet:sogner_til | 28 | 28 | 100,0 % | 100,0 % | Strukturerte lister i inndelingsforskrifter (docs/33 §1, ikke tallfestet). |
| `inndeling-bestar-av-liste` | bestar_av | 4 | 4 | 100,0 % | 100,0 % | Ikke målt i docs/33 §1. Generell listeform; kravet om egennavn holder organsammensetning ute. |

## Falske positive (70)

Gruppert på mønster og om eId+kategori+type fantes i fasiten (= feil/manglende aktør) eller ikke (= feil gjenkjenning).

| Mønster | Årsak | Antall |
|---|---|---:|
| `monster:vedtak-avgjores-av` | ikke i fasiten | 9 |
| `monster:inndeling-kommune-i-fylke` | feil/manglende aktør | 8 |
| `monster:plikt-dekkes-av` | ikke i fasiten | 6 |
| `monster:forskrift-gi` | ikke i fasiten | 5 |
| `monster:inndeling-utgjor` | feil/manglende aktør | 5 |
| `monster:vedtak-treffe` | ikke i fasiten | 5 |
| `monster:forskrift-gi` | feil/manglende aktør | 3 |
| `monster:forskrift-i-ved` | ikke i fasiten | 3 |
| `monster:oppnevnt-av` | feil/manglende aktør | 3 |
| `monster:plikt-dekke-utgifter` | ikke i fasiten | 3 |
| `monster:vedtak-avgjor` | ikke i fasiten | 3 |
| `monster:forskrift-gitt-av` | ikke i fasiten | 2 |
| `monster:har-medlemmer` | feil/manglende aktør | 2 |
| `monster:delegerer-delegeres-til` | ikke i fasiten | 1 |
| `monster:delegerer-kan-delegere` | ikke i fasiten | 1 |
| `monster:forskrift-naermere-regler` | feil/manglende aktør | 1 |
| `monster:forskrift-naermere-regler` | ikke i fasiten | 1 |
| `monster:klage-er-klageinstans` | feil/manglende aktør | 1 |
| `monster:klage-paklages-til` | feil/manglende aktør | 1 |
| `monster:oppgave-forvalte` | ikke i fasiten | 1 |
| `monster:plikt-dekkes-av` | feil/manglende aktør | 1 |
| `monster:plikt-inngaa-avtale` | feil/manglende aktør | 1 |
| `monster:plikt-samarbeide` | feil/manglende aktør | 1 |
| `monster:plikt-samarbeide` | ikke i fasiten | 1 |
| `monster:samordning-samordne` | feil/manglende aktør | 1 |
| `monster:vedtak-godkjennes-av` | ikke i fasiten | 1 |

De 20 vanligste (én fra hver gruppe i tur, vanligste gruppe først):

| # | Kilde | eId | Mønster | fra → til | Sitat |
|---|---|---|---|---|---|
| 1 | domstolloven | lov/1915/08/13/5/nor/§5/ledd-1 | `monster:vedtak-avgjores-av` | Høyesteretts ankeutvalg → null | I saker som etter lov skal avgjøres av Høyesteretts ankeutvalg, settes Høyesterett med tre dommere. |
| 2 | sameloven | lov/1987/06/12/56/nor/§2-4/ledd-1/punkt-6 | `monster:inndeling-kommune-i-fylke` | Møre og Romsdal fylke → Surnadal | Surnadal |
| 3 | domstolloven | lov/1915/08/13/5/nor/§105a/ledd-2 | `monster:plikt-dekkes-av` | det offentlige → null | Utgiftene dekkes av det offentlige. |
| 4 | energiloven | lov/1990/06/29/50/nor/§2-4/ledd-1 | `monster:forskrift-gi` | Kongen → null | Kongen kan gi forskrift om at nærmere bestemte vedtak etter § 3-1 skal fattes av Kongen i statsråd. |
| 5 | domstolloven | forskrift/2021/01/22/163/nor/§15/ledd-1 | `monster:inndeling-utgjor` | Borgarting lagdømme → Oslo | Oslo |
| 6 | domstolloven | lov/1915/08/13/5/nor/§33/ledd-3 | `monster:vedtak-treffe` | Kongen i statsråd → null | Kongen i statsråd kan treffe vedtak om domstoladministrasjonens virksomhet og administrasjonen av domstolene. |
| 7 | domstolloven | lov/1915/08/13/5/nor/§122/ledd-2 | `monster:forskrift-gi` | Kongen → null | Kongen kan gi forskrift om at opplysninger som nevnt skal gis ved oppslag ved rettens kontor. |
| 8 | domstolloven | lov/1915/08/13/5/nor/§86/ledd-1 | `monster:forskrift-i-ved` | domstoladministrasjonen → null | Domstoladministrasjonen kan ved forskrift dele lagsogn og domssogn i flere trekningskretser. |
| 9 | domstolloven | lov/1915/08/13/5/nor/§43/ledd-2 | `monster:oppnevnt-av` | Kongen → særskilt organ | En granskingskommisjon, et kontrollutvalg eller et annet særskilt organ som er oppnevnt av Kongen, Stortinget eller et departement eller en statsforvalter for å … |
| 10 | helse-og-omsorgstjenesteloven | lov/2011/06/24/30/nor/§11-1/ledd-4 | `monster:plikt-dekke-utgifter` | Kommunen → null | Kommunen dekker reiseutgifter for behandlingspersonell som gir helsetjenester etter folketrygdloven kapittel 5. |
| 11 | domstolloven | lov/1915/08/13/5/nor/§6/ledd-2 | `monster:vedtak-avgjor` | domstollederen → null | Domstollederen avgjør da om retten skal settes med 11 eller med alle Høyesteretts dommere. |
| 12 | domstolloven | lov/1915/08/13/5/nor/§105a/ledd-1 | `monster:forskrift-gitt-av` | Kongen → null | Godtgjørelsen til jordskiftemeddommer og meddommer fastsettes av rettens leder etter forskrifter gitt av Kongen. |
| 13 | domstolloven | lov/1915/08/13/5/nor/§27/ledd-2 | `monster:har-medlemmer` | Forliksrådet → medlemmer | Forliksrådet skal ha tre medlemmer og like mange varamedlemmer. |
| 14 | sameloven | forskrift/2004/12/10/1607/nor/ledd-3 | `monster:delegerer-delegeres-til` | Kongen → Kommunal- og regionaldepartementet | Departementet foreslår at Kongens myndighet etter samelovens § 2-11 delegeres delvis til Kommunal- og regionaldepartementet. |
| 15 | energiloven | kap-I/ledd-2 | `monster:delegerer-kan-delegere` | Departementet → Norges vassdrags- og energidirektorat | Departementet delegerer all myndighet etter lov 29. juni 1990 nr. 50 om produksjon, omforming, overføring, omsetning, fordeling og bruk av energi m.m. (energilo … |
| 16 | sameloven | lov/1987/06/12/56/nor/§2-14/ledd-1 | `monster:forskrift-naermere-regler` | Sametinget → null | Sametinget gir bestemmelser om sammenkalling og arbeidsordningen i Sametinget. |
| 17 | domstolloven | lov/1915/08/13/5/nor/§33c/ledd-2 | `monster:forskrift-naermere-regler` | domstoladministrasjonen → null | Domstoladministrasjonen gir nærmere bestemmelser om organiseringen av disse dommernes tjenester. |
| 18 | sameloven | lov/1987/06/12/56/nor/§3-11/ledd-1 | `monster:klage-er-klageinstans` | Statsforvalteren → null | Statsforvalteren er klageinstans når klagen angår kommunale eller fylkeskommunale organ. |
| 19 | sameloven | lov/1987/06/12/56/nor/§2-12/ledd-5 | `monster:klage-paklages-til` | Sametinget → styre | Enkeltvedtak fattet av styre, råd eller utvalg oppnevnt av Sametinget, kan i samsvar med forvaltningslovens bestemmelser påklages til Sametinget eller særskilt  … |
| 20 | spesialisthelsetjenesteloven | lov/1997/02/28/19/nor/§21-11a/ledd-1 | `monster:oppgave-forvalte` | Helsedirektoratet → null | Helsedirektoratet skal forvalte kapittel 5, sikre rett ytelse til den enkelte og ha ansvaret for å følge opp og kontrollere tjenester, ytelser og utbetalinger. |

## Falske negative (958)

Gruppert på kategori/type. Typer mønsterlaget ikke har mønster for, er forventet her — de er KI-lagets (#308) nevner.

| Kategori / type | Har mønster | Antall |
|---|---|---:|
| K kompetanse / vedtakskompetanse | ja | 83 |
| K kompetanse / oppnevningskompetanse | ja | 75 |
| O sammensetning_omrade / bestar_av | ja | 68 |
| R relasjon / rapporterer_til | nei | 31 |
| M medlemskap / medlem_av | nei | 29 |
| K kompetanse / normgivningskompetanse | ja | 25 |
| F oppgave / sorge_for_ansvar | nei | 23 |
| A ansvarsomrade / har_ansvarsomrade | ja | 22 |
| K kompetanse / instruksjonskompetanse | ja | 22 |
| K kompetanse / tilsynskompetanse | ja | 20 |
| T konstituerende / skal_finnes | nei | 19 |
| M medlemskap / inngar_i | nei | 18 |
| G organsammensetning / har_medlemmer | ja | 16 |
| K kompetanse / klagekompetanse | ja | 15 |
| P plikt / samarbeidsplikt | ja | 14 |
| K kompetanse / overprovingskompetanse | nei | 13 |
| P plikt / informasjonsplikt | ja | 13 |
| R relasjon / eies_av | nei | 13 |
| P plikt / bistandsplikt | nei | 12 |
| G relasjon / del_av | nei | 12 |
| R relasjon / ledes_av | nei | 12 |
| K kompetanse / beslutningskompetanse | ja | 11 |
| K kompetanse / delegeringskompetanse | ja | 10 |
| G organsammensetning / har_organ | nei | 10 |
| P plikt / konsultasjonsplikt | ja | 10 |
| R relasjon / radgir | nei | 10 |
| annet kompetanse / annet:forkynningskompetanse | nei | 9 |
| K kompetanse / avsettingskompetanse | nei | 9 |
| K kompetanse / opprettingskompetanse | nei | 9 |
| annet medlemskap / annet:klasse_definert_ved_tjenestekrets | nei | 9 |
| P plikt / betalingsplikt | ja | 9 |
| F oppgave / veiledningsoppgave | ja | 8 |
| annet medlemskap / annet:virkeomrade_utvidet_til | nei | 7 |
| annet organsammensetning / annet:valgkrets_for | nei | 7 |
| R relasjon / etterfolger | nei | 7 |
| R relasjon / representerer | nei | 7 |
| annet kompetanse / annet:ikraftsettingskompetanse | nei | 6 |
| annet konstituerende / annet:organisasjonsformkrav | nei | 6 |
| F oppgave / oversiktsoppgave | ja | 6 |
| R relasjon / har_delegert_til | ja | 6 |
| … 156 typer til (alle `annet:*` eller ≤ 5 utsagn) | | 247 |

De 20 vanligste blant typene med mønster (én fra hver type i tur, vanligste type først):

| # | Kilde | eId | Type | fra → til (fasit) | Sitat |
|---|---|---|---|---|---|
| 1 | domstolloven | lov/1915/08/13/5/nor/§13/ledd-1 | vedtakskompetanse | førstelagmann → null | Avgjørelser og andre forføyninger, som ikke gjelder de enkelte rettssaker, treffer førstelagmannen alene |
| 2 | domstolloven | lov/1915/08/13/5/nor/§20/ledd-1 | oppnevningskompetanse | domstoladministrasjonen → null | Domstoladministrasjonen kan oppnevne en særskilt dommer |
| 3 | domstolloven | lov/1915/08/13/5/nor/§16/ledd-1 | bestar_av | Rikets → lagdømmer | Rikets inddeling i lagdømmer |
| 4 | domstolloven | lov/1915/08/13/5/nor/§48/ledd-4 | normgivningskompetanse | Kongen → null | ved regler, som Kongen gir |
| 5 | domstolloven | lov/1915/08/13/5/nor/§16/ledd-1 | har_ansvarsomrade | lagmannsrettene → lagdømmer | lagdømmer for hver lagmandsret |
| 6 | domstolloven | lov/1915/08/13/5/nor/§33/ledd-2 | instruksjonskompetanse | Stortinget → domstoladministrasjonen | Gjennom Stortingets behandling av budsjettproposisjonen gis årlige retningslinjer for domstoladministrasjonens virksomhet |
| 7 | domstolloven | lov/1915/08/13/5/nor/§33a/ledd-4 | tilsynskompetanse | Riksrevisjonen → domstoladministrasjonen | kritikk fra Riksrevisjonen |
| 8 | domstolloven | lov/1915/08/13/5/nor/§3/ledd-1 | har_medlemmer | Høyesterett → dommere | Retten skal ha en justitiarius og nitten andre dommere. |
| 9 | domstolloven | lov/1915/08/13/5/nor/§33b/ledd-1 | klagekompetanse | Kongen → styre | for styrets vedtak Kongen i statsråd |
| 10 | energiloven | kap-I/ledd-9 | samarbeidsplikt | Norges vassdrags- og energidirektorat → Departementet | Gjennomføring av rapportering etter energiloven § 10-1 tredje ledd annet punktum skal samordnes med departementet. |
| 11 | domstolloven | lov/1915/08/13/5/nor/§217a/ledd-1 | informasjonsplikt | Domstolene → Advokattilsynet | varsle Advokattilsynet om avgjørelsen |
| 12 | domstolloven | lov/1915/08/13/5/nor/§201/ledd-1 | beslutningskompetanse | den domstol som er nærmest overordnet → dommere | kan den paalægge den skyldige dommer helt eller delvis at utrede de økede omkostninger |
| 13 | domstolloven | lov/1915/08/13/5/nor/§238/ledd-6 | delegeringskompetanse | Tilsynsutvalget for dommere → null | Tilsynsutvalget kan gi utvalgets leder eller et annet av utvalgets medlemmer myndighet til |
| 14 | domstolloven | lov/1915/08/13/5/nor/§51a/ledd-1 | konsultasjonsplikt | Domstolene → EFTA-domstolen | forelegge tolkningsspørsmålet for EFTA-domstolen |
| 15 | helse-og-omsorgstjenesteloven | lov/2011/06/24/30/nor/§5-3/ledd-3 | betalingsplikt | den kommunen som har bistandsbehovet → andre kommuner | Den kommunen som mottar bistand etter andre ledd, skal yte kommunen som bidrar med hjelp, kompensasjon |
| 16 | helse-og-omsorgstjenesteloven | lov/2011/06/24/30/nor/§7-3/ledd-1 | veiledningsoppgave | koordinerende enhet → koordinator | og for oppnevning, opplæring og veiledning av koordinator og barnekoordinator |
| 17 | helse-og-omsorgstjenesteloven | lov/2011/06/24/30/nor/§7-2a/ledd-2/punkt-2 | oversiktsoppgave | barnekoordinator → kommunen | bidra aktivt til å ivareta kommunens ansvar |
| 18 | domstolloven | forskrift/2012/02/03/119/nor/punkt-1 | har_delegert_til | Kongen → Justisdepartementet | Delegeringen omfatter myndigheten til å endre og oppheve forskrift 11. oktober 1985 nr. 1810 om postforkynning fastsatt av Kongen. |
| 19 | energiloven | lov/1990/06/29/50/nor/§9-1/ledd-5 | administrativt_underordnet | kraftforsyningen → Kraftforsyningens beredskapsorganisasjon (KBO) | Beredskapsmyndigheten kan under beredskap og i krig underlegge kraftforsyningen KBO. |
| 20 | domstolloven | lov/1915/08/13/5/nor/§33/ledd-1 | forvaltningsoppgave | domstoladministrasjonen → Domstolene | den sentrale administrasjonen av domstolene |

## Forkastede mønstre

- `oppgave-sorge-for: «X skal sørge for (at) …» → sorge_for_ansvar (#368)` — Målt 2026-10-16: 36 treff, 5 riktige (13,9 % presisjon, 25 % gjenfinning). 27 hadde ingen rad i fasiten, blant dem saksbehandling («Retten skal sørge for at dom i straffesak blir forkynt»), og juristrunden i #368 viste at «sørge for at» også er P konsultasjon («… blir hørt») og P avtale («… det inngås samarbeidsavtaler»). Fjernet etter Johanns beslutning på PR #381; typen står.
- `vedtak-forvaltningsverb: verbet «pålegge»` — Prøvd sammen med «gi pålegg/dispensasjon, ilegge, trekke tilbake». Formen ga 11 utsagn, hvorav 8 falske positive: «En domstol kan pålegge en klager …», «Retten kan pålegge …», «Arbeidsgiver kan pålegge helsepersonell …», «Kommunen kan pålegge personell …» — prosessuelle pålegg og arbeidsgivers instruks, ikke enkeltvedtak. De 3 riktige: energiloven § 5-3 og § 10-1a («Departementet kan pålegge ethvert fjernvarmeanlegg …», «Konsesjonsmyndigheten kan … pålegge konsesjonæren …») og helse- og omsorgstjenesteloven § 6-6 («Departementet kan pålegge samarbeid mellom kommuner»). Uten verbet: 26 av 26.
- `tilsyn-forer-tilsyn: alle objekter etter «tilsyn med»` — 5 av 9. Tre av de fire feilene var tilsyn med en AKTØR («fører tilsyn med forliksrådets virksomhet», «med daglig leder», «med helseforetak»), den fjerde «Riksrevisjonen fører kontroll med forvaltningen av statens interesser» — samme skille som korpusmålingen i docs/33 §1 viste. Nå bare «tilsyn/kontroll med at …» og «med lovligheten/etterlevelsen/gjennomføringen/overholdelsen av …».
- `vedtak-godkjennes-av: «er godkjent av X»` — 6 av 12. Perfektum partisipp beskriver en tilstand eller et vilkår («Når avviklingsoppgjøret er godkjent av foretaksmøtet, skal …», «før det er godkjent av statsforvalteren»), ikke hvem som har kompetansen. Nå bare «skal/må/kan (være) godkjennes/godkjent av».
- `Navneliste: siste element med to «og» delt på det første` — Ga «Møre» + «Romsdal og Trööndelagen/Trøndelag» som lagsogn (domstolloven-inndelingen § 12). Tvetydig — teksten sier ikke hvilket «og» som er inne i et navn — så hele lista forkastes nå.
- `oppnevnt-av: ordet rett foran finitt passiv som den oppnevnte` — «Dommere til Høyesterett, …, tingrettene og jordskifterettene utnevnes … av Kongen» ga «jordskifterettene». For «oppnevnes/utnevnes» brukes nå setningens subjekt.
- `(ikke bygget) rapporterer_til` — Fasiten har 31, men uttrykt som «sende melding til», «varsle», «forelegges», «underrette» — formuleringer som like ofte er informasjonsplikter for private (docs/33 §1: «rapporterer til» 45 %). Ingen form med høy nok presisjon til mønsterlaget; overlatt til KI-laget (#308).
- `(ikke bygget) A har_ansvarsomrade tingrett → egen rettskrets` — Fasiten hadde 52 slike («Vestre Finnmark tingrett» har ansvarsområde «Vestre Finnmark tingrett»), men rettskretsens navn står ikke i teksten. [Løst i #312, 2026-10-08:] Johann forkastet rettskrets-aktørene i fasitkontrollen; fasiten er rettet til «tingrett har_ansvarsomrade kommune», som inndeling-rettskrets nå gir direkte.
- `inndeling-har-rettskretsen (fjernet i #312)` — «X fylke har rettskretsen N tingrett» → N del_av X fylke uttrykte tingretten som et område. Fjernet sammen med rettskrets-aktørene i fasiten (Johanns funn på #312).

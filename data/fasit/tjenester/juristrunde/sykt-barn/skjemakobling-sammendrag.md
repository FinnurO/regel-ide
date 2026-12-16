# Skjemakobling, sykt barn: måling av presisjon (juristagenten, 2026-12-11)

Dette er én runde med måling, ikke en debatt. Utvalget er de 36 kortene i `skjemakobling-utvalg.json`, trukket stratifisert fra 101 forslag etter `sykt-barn-skjemaregler.json`. Dommene står i `skjemakobling-jurist.json`, ett objekt per kort i samme rekkefølge.

Spørsmålet for hvert kort var om skjemaet er det en søker (familien, pasienten, brukeren eller noen på deres vegne) bruker for å søke, be om eller melde behov for nettopp den foreslåtte tjenesten. Kortene ble vurdert, ikke reglene. Navn, kategori og lenke var grunnlaget. Lenken ble åpnet der navnet ikke var nok, eller for å kontrollere et representativt skjema.

## Tall

| Tjeneste | Kort | Riktig | Feil | Usikker | Presisjon |
|---|---:|---:|---:|---:|---:|
| Avlastning | 8 | 7 | 0 | 1 | 7/7 = 100 % |
| Omsorgsstønad | 8 | 8 | 0 | 0 | 8/8 = 100 % |
| BPA | 6 | 5 | 0 | 1 | 5/5 = 100 % |
| Barnekoordinator | 6 | 5 | 0 | 1 | 5/5 = 100 % |
| Individuell plan | 8 | 8 | 0 | 0 | 8/8 = 100 % |
| **Totalt** | **36** | **33** | **0** | **3** | **33/33 = 100 %** |

Presisjon = riktig / (riktig + feil). De usikre er holdt utenfor nevneren. Med 33 av 33 er den nedre grensen i et tosidig 95 %-intervall (Clopper–Pearson) om lag 89 %. Utvalget kan altså ikke utelukke en feilrate på noen få prosent i populasjonen.

## Feil

Ingen.

## Usikre (3)

- **S08 og S17, Sogndal, «Bu og miljø – Avlastning/BPA (4640)»** (samme skjema, foreslått for både avlastning og BPA). Navnet er tjenesteenhetens navn pluss to tjenester. Det har ikke noe søknadsord. Enheten rekrutterer selv avlastere, så skjemaet kan like gjerne gjelde avlastere eller assistenter som familien. Lenken krever ID-porten, og forsiden har ingen ingress.
- **S28, Bodø, «Henvisning om barnekoordinator/ koordinator»**. «Henvisning» brukes ofte om skjema som fagfolk (helsestasjon, fastlege, sykehus) sender til koordinerende enhet etter meldeplikten i helsepersonelloven § 38 a. Er det slik her, er det et skjema for fagfolk og dermed feil. Lenken svarte ikke: tilkoblingen ble avbrutt ved alle tre forsøk.

## Åpnede kilder

- S23 Drammen (PDF): «Henvendelse om koordinator, barnekoordinator og individuell plan» med «Opplysninger om søker», verge/fullmektig og søkerens behov. Det er et søkerskjema, og dommen er riktig.
- S34 Sunndal (PDF): overskriften i selve skjemaet er bare «Henvendelse om barnekoordinator/koordinator». Søkeren eller foresatte signerer. Individuell plan står ikke i skjemaet, men kommunen oppgir det som skjemaet for individuell plan, og koordinatoren skal sørge for arbeidet med planen (hol. § 7-2 og § 7-2 a). Dommen er riktig [slutning], men svakere enn de andre.
- S16 Vardø, KF-133 «Omsorgslønn»: et elektronisk søknadsskjema til kommunen. Omsorgslønn er det tidligere navnet på omsorgsstønad. Dommen er riktig.
- skjema.no (malene 701212 og 700245) og Acos-dialogene (dialog.*.kommune.no) er skall som lastes med JavaScript og kunne ikke leses. Der bygger dommen bare på navnet, som i disse tilfellene er entydig («– søknad», «Søknad om …»).

## Mønstre

1. **Ingen feil i utvalget.** Inkluder-mønstrene treffer tjenestenavn som er så spesifikke at et treff i praksis alltid er en søknad eller melding fra familien. Utelat-listen (bli avlaster, timeliste, rapport, ansvarsgruppe, reservasjon og lignende) fjerner de kjente feilkildene før forslaget lages.
2. **Malene gjør målingen mindre bred enn den ser ut.** Mange kort er samme nasjonale mal i ulike kommuner: skjema.no 701212 (3 kort), 700245 (4), 701198 (5 av 6 BPA-kort) og KF-127 (3). Avlastning har bare fire og BPA bare to forskjellige skjema i utvalget. For BPA bygger alle de fem riktige dommene på én og samme mal (701198), og det sjette kortet er usikkert. 100 % for BPA sier derfor bare at ett skjema er riktig.
3. **Gjenværende risiko ligger i navn uten søknadsord.** Det gjelder skjema som er oppkalt etter tjenesteenheten («Bu og miljø – …»), og skjema der handlingen er en henvisning. Begge kan være skjema for ansatte eller fagfolk, og navnet avgjør det ikke.
4. **Samleskjema fungerer.** Skjema som dekker flere tjenester (avlastning, personlig assistanse og omsorgsstønad, eller koordinator, barnekoordinator og individuell plan) er riktig koblet til hver av dem, slik `tillatte_par` forutsetter.

## Forslag til regelendringer (ikke gjennomført, regelfilen er ikke endret)

- **«henvisning»:** et skjema med «henvisning» i navnet bør ikke kobles automatisk, men holdes tilbake til kontroll, på samme måte som de tre tvilsomme i dag. Begrunnelsen er at «henvisning» ofte er fagfolkenes skjema (hpl. § 38 a). Det bør ikke være et absolutt utelat-mønster før noen har sett Bodøs skjema.
- **Navn som begynner med en enhet:** et navn som starter med enhetens navn og ikke har noe søknadsord (søknad, søk, melding, henvendelse, forespørsel), bør flagges for kontroll. Et generelt krav om søknadsord anbefales ikke, fordi det ville fjerne riktige forslag som S05 «Avlastning barn og unge» og S16 «Omsorgslønn (KF-133)».
- **Dekning, ikke presisjon (utenfor målingen):** S12 Gloppen nevner «personleg assistanse». Det fanges ikke av BPA-regelen, og det er riktig så lenge «brukerstyrt» ikke står i navnet. Ingen endring foreslås.

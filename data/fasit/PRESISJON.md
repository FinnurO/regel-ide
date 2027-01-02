# Presisjonsregisteret (`presisjon.json`)

Prosjekteierens beslutning 2026-12-07: «Tillit = målt presisjon per regel.» Hvert maskinelle ledd i appen viser regelen som laget det og den
målte presisjonen, for eksempel «0,91 (0,80–0,97), n=46, 2026-12-03». En regel uten måling vises «ikke målt». Registeret er oppslagstabellen.

**Format.** `regler` er sortert etter `id`. Hver regel har `navn`, `art` (`monster` = tekstmønster, `ki` = KI-forslag, `fasit` = importert
fasit, `maskinregel` = deterministisk regel over data i basen), `nokler` (`felt` + `prefiks`), `maling`, `tidligere` og `merknad`.
`maling` er `{riktige, n, presisjon, wilson95, dato, kilde, utvalg, sak}` eller `null`. `presisjon` (3 desimaler) og `wilson95`
(Wilson 95 %, z = 1,96, 2 desimaler, halv opp) regnes alltid av `riktige` og `n`. [Ny, 2026-12-25] Presisjonsporten for skjemakoblingene regner nedre grense eksakt av `riktige` og `n`, ikke av de to desimalene. `merknad` sier hva tallet ikke dekker.

**Oppslag.** For et ledd med verdien `v` i kolonnen `felt`: ta regelen med det lengste `prefiks` blant nøklene med samme `felt` som `v`
begynner med. Ingen treff gir «ikke målt». `monster:klage-paklages-til` slår altså samlepostens `monster:` på `strukturkanter`. En regel med
`"nokler": []` er målt, men leddene har ingen nøkkel som skiller den ut; den vises bare der appen vet hvilken regel som ga utfallet.
**Fare:** samleposten `monster:` gjelder hver mønsternøkkel på `strukturkanter` uten egen post. Regler utenfor Monsterkatalog har derfor egne
poster med `maling: null`, og en ny slik regel må få sin egen post.

**Hva som regnes som måling.** Tallet må komme fra kilden som k av n: et juristutvalg (CLAUDE.md §23, riktig / (riktig + feil), usikre
utenfor nevneren når kilden gjør det) eller treff / predikert mot strukturfasiten. En juristrunde som bare gjennomgikk forslag som så ble
rettet (holder/innvending), er ikke en måling av det appen viser. En simulert effekt er ikke en måling. Har kilden bare en prosent, står den i
`merknad`. Dato er målingens dato fra fila eller saken, ellers commit-datoen (`git log -1 --format=%cs`), og da står det i `merknad`.

**Kontroll.** `python data/fasit/presisjon.py` feiler (exit 1) hvis et tall avviker fra k og n, ids ikke er sortert og unike, eller samme
nøkkel står på to regler. `--skriv` regner tallene og sorterer, `--tabell` gir hele tabellen (147 regler), og `--slaa-opp <felt> <verdi>`
viser hvilken regel oppslaget gir.

## Tabellen (per 2026-12-07)

| Regel | Presisjon (Wilson 95 %) | k/n | Dato | Kilde |
|---|---|---|---|---|
| begrepsregister-forekomst-m1 | 0,99 (0,95–1,00) | 102/103 | 2026-12-25 | begrepsregister-utkast/runde2-haleparentes/runde2-jurist.md (etter rettingen av hale-parentesen: 59/60 rettede termer og de 43 uendrede fra runde 1; før: 0,96, 43/45) |
| begrepsregister-forekomst-m11 | 1,00 (0,87–1,00) | 25/25 | 2026-12-24 | begrepsregister-utkast/runde1-jurist.md (begrepene fra de egne definisjonsbestemmelsene) |
| skjemakobling | 0,91 (0,80–0,97) | 42/46 | 2026-12-03 | tjenester/juristrunde/skjemakobling-jurist.json (før rettingene) |
| fsm-master-hjemmel | 0,97 (0,89–0,99) | 58/60 | 2026-12-25 | tjenester/fsm-mastere/presisjon/maling-2.json (fylkeskommunene og statsforvalterne, felles utvalg; to nye agenter etter rettingsrunden; over terskelen; før: 0,57, 34/60) |
| fsm-master-formal-resultat | 0,95 (0,86–0,98) | 57/60 | 2026-12-25 | samme fil (over terskelen; tre rettet etter målingen står som usikre; før: 0,53, 32/60) |
| fsm-master-niva | 0,92 (0,82–0,96) | 55/60 | 2026-12-25 | tjenester/fsm-mastere/presisjon/maling-3.json (etter rettingsrunde 2; over terskelen; før: 0,67 og 0,87) |
| fylkeskommunemaster-skjemakobling | 0,97 (0,89–0,99) | 58/60 | 2026-12-25 | tjenester/fsm-mastere/presisjon/maling-5.json (måling 5 etter rettingene M6–M12: nytt frø 847263 skrevet i repoet før trekningen, 60 av 421 skjema, to nye agenter, begge må si riktig; nedre grense eksakt 0,886, over terskelen, så koblinger; før: 0,90, 54/60, nedre grense 0,7985) |
| statsforvaltermaster-skjemakobling | 0,95 (0,86–0,98) | 57/60 | 2026-12-25 | samme fil (60 skjema for gruppen; over terskelen, så koblinger; før: 0,95, 18/19) |
| kommunemaster-skjemakobling | 0,96 (0,91–0,98) | 115/120 | 2026-12-24 | tjenester/kommune-mastere/presisjon/maling-skjema2.json (etter skjemarunden; to nye agenter, begge må si riktig; over terskelen, så koblinger. Før: 0,85, 51/60) |
| kommunemaster-liste (formål og resultat) | 0,93 (0,84–0,97) | 56/60 | 2026-12-25 | tjenester/kommune-mastere/presisjon/maling-niva.json; den svakeste dimensjonen etter nivårunde 2; alle tre dimensjonene holder terskelen (før: nivået 0,85, 51/60, og 0,82, 49/60) |
| kommunemaster-niva | 0,95 (0,86–0,98) | 57/60 | 2026-12-25 | tjenester/kommune-mastere/presisjon/maling-niva2.json (nivårunde 2: rettingsrunde mot korpuset og åpne kilder, så to nye agenter, 60 av 177, nytt frø 20261241; over terskelen, sikker per master unntatt tre; før: 0,85, 51/60, og 0,82, 49/60) |
| master-hjemmel-forurensningsforskriften | 0,83 (0,44–0,97) | 5/6 | 2027-01-02 | tjenester/forurensning-masterhjemmel/maling.json (hele populasjonen, seks mastere; runde 2 med to nye agenter etter at begge i runde 1 hadde gitt samme liste; under terskelen som regel, men statusen gjelder per master: fem sikre, avl-oljeholdig beholder kapittelet og står som uklarhet; før: 0,17, 1/6) |
| kommunemaster-formal-resultat | 0,93 (0,84–0,97) | 56/60 | 2026-12-25 | samme fil (over terskelen, sikker per master unntatt fire rettet etter målingen; før: 0,90, 54/60) |
| kommunemaster-hjemmel | 0,97 (0,89–0,99) | 58/60 | 2026-12-24 | tjenester/kommune-mastere/presisjon/maling-hjemmel.json (to nye agenter etter hjemmelsrunden, 60 av 177; over terskelen, sikker per master unntatt to: de fire utenfor korpuset er målt mot åpne kilder 2026-12-25 i maling-hjemmel4.json, to riktige og to rettet; før: 0,70, 42/60) |
| kommunemaster-lokale-forskrifter | 0,95 (0,86–0,98) | 57/60 | 2027-01-02 | tjenester/kommune-mastere/presisjon/maling-lokale-r5.json (runde 5, etter rettingen av koblingsmønstrene og forsiktig kobling; kandidatene for sikker skrevet inn før trekningen, frø 20270122, 60 av 110; to nye agenter som ikke så rettingene, begge må si riktig: reell forskrift 58/60, kobling 59/60, over terskelen, så sikker, 254 poster, 91 av dem gebyrforskrifter som lokal pris; runde 4 0,77, runde 3 0,93, runde 2 0,93 og 0,83; runde 1 0,93, én agent; hjemmelen ikke sikker) |
| kommunemaster-lokale-regler-alle | 0,72 (0,59–0,81) | 43/60 | 2027-01-02 | samme fil (alle koblede poster etter runde 5, frø 20270121, 60 av 980; reell regel 51/60, kobling 45/60; under terskelen, så alle utenom de sikre står som mulige; feil: samleregulativ med ukoblede satser, private barnehager, budsjett, forslag og utløpte dokumenter; runde 4 0,60, runde 3 0,70) |
| kommunemaster-lokale-regler-hjemmel-lest | 0,80 (0,68–0,88) | 48/60 | 2026-12-25 | samme fil (regler med hjemmel lest fra dokumentet; under terskelen, mulige; hjemmelen selv 0,85, 51/60, ikke sikker) |
| kommunemaster-lokale-regler-iks | 0,38 (0,27–0,51) | 23/60 | 2026-12-25 | samme fil (regler fra interkommunale selskaper, koblet til eierkommunen; under terskelen; fra 2026-12-25 ikke koblet, selskapene vises bare som kilde) |
| forvaltningstvilling-feil-henvisning | 0,97 (0,89–0,99) | 58/60 | 2027-01-01 | eksterne/forvaltningstvilling/presisjon/maling.json (ekstern KI-liste «Feil i lovverket» fra forvaltningstvilling.no, Apache-2.0, innspill med måling; 60 av 565 åpne, frø skrevet inn før trekningen, to juristagenter, begge må si reell feil; over terskelen, så «målt sikre mulige feil») |
| forvaltningstvilling-feil-navn | 0,97 (0,89–0,99) | 58/60 | 2027-01-01 | samme fil (60 av 309; over terskelen) |
| forvaltningstvilling-feil-ordlyd | 0,95 (0,86–0,98) | 57/60 | 2027-01-01 | samme fil (60 av 189; over terskelen) |
| forvaltningstvilling-feil-instruks | 0,93 (0,77–0,98) | 26/28 | 2027-01-01 | samme fil (alle 28; nedre grense under 0,8, så usikre innspill) |
| forvaltningstvilling-feil-logikk | 0,92 (0,65–0,99) | 11/12 | 2027-01-01 | samme fil (alle 12; nedre grense under 0,8, så usikre innspill) |
| forvaltningstvilling-feil-tall | 0,82 (0,66–0,91) | 27/33 | 2027-01-01 | samme fil (alle 33; under terskelen, så usikre innspill; de fleste som ikke holdt, er tekst bare på lovdata.no) |
| skjemakobling-sykt-barn | 1,00 (0,90–1,00) | 33/33 | 2026-12-11 | tjenester/juristrunde/sykt-barn/skjemakobling-jurist.json (3 usikre utenfor nevneren) |
| skjemakobling-altinn-ressurs-hjemmel | 0,50 (0,37–0,63) | 25/50 | 2026-12-24 | skjema/altinn/ki-maling/ (hjemmel fra KI, DeepSeek-V4.1-Flash-1214, to uavhengige juristagenter, riktig når begge sier riktig; før: fra kilden 0,48, 12/25) |
| skjemakobling-altinn-skjemaoversikt-hjemmel | 0,50 (0,37–0,63) | 25/50 | 2026-12-24 | skjema/altinn/ki-maling/ (som over; før: fra kilden 0,16, 4/25) |
| skjemakobling-forurensningsforskriften-meldeplikt | 1,00 (0,92–1,00) | 42/42 | 2027-01-02 | skjema/forurensning-meldeplikt/ (alle 42 kandidater som ingen jurist hadde vurdert, to uavhengige juristagenter, riktig når begge sier riktig; over terskelen, så sikker hjemmel) |
| skjemakobling-kildehjemmel-helsepersonell-autorisasjon-48a | 1,00 (0,88–1,00) | 28/28 | 2026-12-25 | skjema/kildehjemmel/ (hele populasjonen, to uavhengige juristagenter, riktig når begge sier riktig; over terskelen, så sikker hjemmel) |
| skjemakobling-kildehjemmel-kilde-pliktparagraf | 0,58 (0,48–0,68) | 49/84 | 2026-12-25 | skjema/kildehjemmel/ (som over; under terskelen, ingen regel. På dataene mønsteret ble laget av: 47/51) |
| skjemakobling-kildehjemmel-ssb-statistikkloven-10 | 0,95 (0,86–0,98) | 57/60 | 2026-12-25 | skjema/kildehjemmel/ (som over, 60 av 153; over terskelen, så sikker hjemmel; de tre som ikke var riktige, har ikke fått regelen) |
| tjenestefasit-sykt-barn | 0,93 (0,86–0,96) | 103/111 | 2026-12-11 | tjenester/juristrunde/sykt-barn/runde2-utfordringer.json (før: 0,70, 69/98, runde 1) |
| strukturfasit-sameloven-kap3 | 0,98 (0,91–1,00) | 59/60 | 2026-12-24 | strukturmodell/sameloven-kap3/maling-2/maling.json (to nye agenter etter rettingene, 60 av 101 kanter i den delte basen, begge må si riktig; over terskelen; kommunene 22/22 riktig bundet; før: 0,61, 57/94, runde 1) |
| tjenestefasit, kommunal-fasit, strukturfasit | ikke målt | | | gjennomgang i juristrunde, ikke måling |
| hjemmel-opphevet | 0,75 (0,53–0,89) | 15/20 | 2026-11-24 | juristrunde-472/maling-2 (før: 0,58, 11/19) |
| hjemmel-opphevet-uavklart | 0,69 (0,44–0,86) | 11/16 | 2026-11-25 | juristrunde-472/maling-3/b |
| hjemmelsstatus-kortnavn | 0,80 (0,55–0,93) | 12/15 | 2026-11-25 | juristrunde-472/maling-3/b (før: 0,53, 8/15) |
| r8-hel-oppheving | 1,00 (0,85–1,00) | 21/21 | 2026-11-27 | juristrunde-472/maling-4/502 |
| enkeltvedtak-dekning | 1,00 (0,51–1,00) | 4/4 | 2026-11-27 | juristrunde-472/maling-4/514 |
| utgatt-aktor | 0,38 (0,21–0,59) | 8/21 | 2026-11-04 | sak #429, måling 3 (før: 0,25 og 0,70) |
| utgatt-aktor-kildefeil | 0,96 (0,85–0,99) | 44/46 | 2026-11-04 | sak #429, måling 3 |
| utgatt-aktor-bortforklaring | 0,88 (0,53–0,98) | 7/8 | 2026-11-04 | sak #429, måling 3 |
| vedtaksform | 0,98 (0,88–1,00) | 44/45 | 2026-11-26 | juristrunde-446/maling-2 (før: 0,87, 39/45) |
| uttomt-virkning | 0,97 (0,85–0,99) | 34/35 | 2026-11-26 | juristrunde-446/maling-2 |
| statsrad-ordlydsregler | 1,00 (0,84–1,00) | 20/20 | 2026-11-26 | statsrad/maling-pr2 |
| regjeringen-ordlydsregler | 1,00 (0,84–1,00) | 20/20 | 2026-11-20 | regjeringen/maling-486/a |
| disposisjonstype | 0,96 (0,86–0,99) | 46/48 | 2026-10-24 | docs/33 §5.9 (samme utvalg som rettingene) |
| monster-strukturfasit (samlepost `monster:`) | 0,93 (0,91–0,94) | 867/937 | 2026-10-16 | strukturmodell/maling-monster.md |
| monster-&lt;id&gt; (41 katalogmønstre) | 0,00–1,00 | 0/1 … 357/357 | 2026-10-16 | maling-monster.md; 6 mønstre ga 0 utsagn og er ikke målt |
| ki-strukturkonvertering | 0,38 (0,35–0,41) | 398/1051 | 2026-10-07 | strukturmodell/maling-ki.md |
| ki-aktorsveip-b-ny-aktor | 1,00 (0,87–1,00) | 25/25 | 2026-12-07 | strukturmodell/ki-aktorsveip/runde1/svar.json (alle i klassen) |
| ki-aktorsveip-a-kjent, -d-register, -e-tvetydig | 0,92 / 1,00 / 0,94 | 11/12, 12/12, 15/16 | 2026-12-07 | samme fil (utvalg per klasse) |
| ki-aktorsveip-c-utgatt-navn | 0,86 (0,49–0,97) | 6/7 | 2026-12-07 | samme fil, etter regel E8 (før: 8/11; samme utvalg, optimistisk) |
| ki-aktorsveip-b2-uten-orgnr | 1,00 (0,76–1,00) | 12/12 | 2026-12-07 | strukturmodell/ki-aktorsveip/runde2/svar.json, etter E12/E13 (før: 12/15; samme utvalg, optimistisk) |
| ki-aktorsveip-c2-sammenslaing | ikke målt | | | gir ingen forslag etter E11 og C3 (før: 0/2) |
| ki-aktorsveip-c3-utgatt-generisk, ki-aktorsveip-e12-e13 | 1,00 / 1,00 | 1/1, 3/3 | 2026-12-07 | samme fil (samme utvalg som rettingene) |
| ki-aktorsveip-e9-e10, ki-aktorsveip-retting | 0,71 / 1,00 | 5/7, 6/6 | 2026-12-07 | samme fil |
| aktorko-hjemmelforslag | ikke målt | | | første versjon 6/24 (juristrunde-440), regelen er erstattet |
| aktorko-forhandsklassifisering, ki-juristrunde-368, kommune-kortform, hjemmelsstatus, statsrad-slutning, regjeringen-slutning, monster-livslop og åtte andre mønsterregler utenfor katalogen | ikke målt | | | se `merknad` |

Kildene står relativt til `data/fasit/` der ikke annet er sagt. Alle juristmålinger er gjort av juristagenten (KI), ikke av et menneske.

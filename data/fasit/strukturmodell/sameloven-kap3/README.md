# Kantfil: sameloven kapittel 3 (samisk språk)

`kanter.json` modellerer pliktene, oppgavene og kompetansen i sameloven kapittel 3 og forskriftene etter kapitlet, slik at kommunene og
fylkeskommunene i forvaltningsområdet for samiske språk viser dem på aktørsiden gjennom gruppene sine (docs/37 §17). Før fila hadde gruppene
ingen hjemmelskanter, og aktørsiden viste «Ikke modellert ennå» (docs/37 §15.1).

Fila er laget av en KI-agent og angrepet av juristagenten i to runder (CLAUDE.md §23). Den er ikke menneskelig verifisert. Kantene skrives
som `maskinelt_foreslatt`.

## Innhold

101 kanter: 71 F, 18 K, 8 M, 2 P, 2 R. Kildene:

- sameloven kapittel 3 (§§ 3-1 til 3-15)
- forskrift om forvaltningsområdet for samiske språk (2005-06-17-657) § 1
- forskrift til samelovens språkregler (2003-01-07-13) §§ 1–3
- forskrift om opplæring i samisk for voksne (1992-03-31-204) § 2
- delegeringsvedtaket 2009-06-26-869 og ressortvedtaket 2009-12-18-1582 vedlegg 3
- delegeringsvedtaket 2004-12-10-1607 etter § 2-11 (s01, s02; utenfor kapittel 3, rettet fordi fasitkantene u281 og u282 har feil departement)
- bestemmelsene i andre lover som peker på gruppene: helse- og omsorgstjenesteloven § 3-10 fjerde ledd, helseforetaksloven § 35 tredje
  ledd, finnmarksloven § 44 og opplæringslova § 3-2 annet ledd

`ikke_modellert` sier hva som bevisst er utelatt, og hvorfor. `beslutninger` sier hvordan rettigheter for den enkelte er ført: som F hos
organet retten retter seg mot, med kunnskapsstatus `fortolkning` (begrepsmanualen §F).

Ti nye klasser (`noder` med `ny_klasse`), blant annet «offentlig organ i forvaltningsområdet for samiske språk» (§ 3-1 nr. 2) og
«fylkeskommune i forvaltningsområdet for samiske språk». Kommunekategoriene og de fire fylkeskommunene er medlemmer, så pliktene som gjelder
alle offentlige organer i området (§ 3-2, § 3-7, forskriften § 1), når også Kautokeino, Karasjok og Troms fylkeskommune.

## Format

- `rettskilder`: alias → ELI. Rettskilden må være gjeldende i korpuset.
- `noder`: alias → `{begrep, term}` (id og term må stemme), `{orgnr, navn}`, `{virksomhet, navn}` (id og navn må stemme) eller
  `{ny_klasse: {term, hjemmel, definisjon}}`.
- `kanter`: `id`, `kategori`, `type`, `fra`, `til`, `objekt`, `objekt_eli`, `modalitet`, `polaritet`, `avgrensning`, `hjemmel`
  (`alias:eId-hale`, for eksempel `sl:§3-2/ledd-3`), `sitat` (må stå ordrett i hjemmelnoden), `kunnskapsstatus`, `begrunnelse`,
  `tolkningsargumenter`, `normform`, `undertype`, `delegeringsadgang`, `delegering_slutning`, `gyldig_fra`, `gyldig_til`, `kommentar`.

## Import

`POST /api/fasit/kantfil/import?fil=sameloven-kap3` (tørrkjøring) og `&skriv=true` (skriver). Tjenesten er `KantfilImportTjeneste`
(src/RegelIde.Data/Kantfil.cs). Oppdagelseskilden er `fasit:sameloven-kap3:<id>` for kantene og `fasit:sameloven-kap3:<node>` for de nye
klassene. Idempotent: en kant fra en tidligere kjøring skrives ikke på nytt, en endret rad rapporteres i `IkkeGjort`, og en avvist kant
foreslås ikke på nytt. Finnes ikke en node, en hjemmel eller et sitat nøyaktig, skrives ingenting.

## Juristrundene og presisjonen

- `juristrunde/inndata.json`: kortene til runde 1 (uten modellererens begrunnelser).
- `juristrunde/runde1/`: 57 holder, 37 innvendinger (1 høy, 13 middels, 23 lave), 2 kontroller.
- `juristrunde/svar.json`: modellererens svar (32 aksepter, 1 delvis, 6 avvis).
- `juristrunde/runde2/`: 5 godtar, 2 presiserer, 0 fastholder. Ingen uenighet står igjen.
- `juristrunde/tillegg-s01-s02/`: tilleggskontrollen av s01 og s02 (to lave innvendinger, rettet). Ikke med i presisjonsmålingen.

Presisjonen i runde 1 var 0,61 (Wilson 95 %: 0,51–0,70), 57/94, med de to kontrollene utenfor nevneren. Den målte forslaget før rettingene.

## Ny måling etter rettingene (`maling-2/`, 2026-12-24)

Kantene slik de står i den delte basen er målt på nytt: 59 av 60, presisjon 0,98 (Wilson 95 %: 0,91–1,00), over terskelen (0,9 og nedre
grense 0,8). Registeret er oppdatert (data/fasit/presisjon.json, `strukturfasit-sameloven-kap3`). Alle 22 medlemskapene fra enkeltkommunene og
fylkeskommunene er riktige. Detaljer i docs/37 §17.5.

- `eksport.sql`, `delt-base-2026-12-24.json`: kantene i den delte basen (SELECT).
- `lag_utvalg.py`, `utvalg.json`: 60 av 101, frø 20261224, uten modellererens begrunnelser.
- `korpusutdrag.json`: lovteksten agentene fikk.
- `kommunebinding.sql`, `kommunebinding.json`: M-kantene fra enkeltkommuner og fylkeskommuner til gruppene, kontrollert mot forskrift
  2005-06-17-657 § 1.
- `svar-a1.json`, `svar-a2.json`: de to juristagentene; `mal.py` regner `maling.json`.

Kjente feil som ikke er rettet i basen: k29b skulle hatt `fortolkning` (krever revisjon av kanten). Fasitkantene u280, u281 og u282 (§ 2-11)
er utenfor målingen og venter på et menneske (avvis u280 og u281; revider eller avvis u282, den riktige kanten er s02).

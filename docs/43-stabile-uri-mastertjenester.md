# 43. Stabile URI-er for mastertjenestene

[Ny, oppdraget 2027-01-02] Status: bygget og flettet (#628). Appen viser URI-en (§7, egen PR). Prosjekteieren avgjorde 2. januar 2027 at hver mastertjeneste skal ha en stabil
URI. forvaltningstvilling.no bruker dataene våre og ba om det, så andre prosjekter kan lenke til tjenestene. Regelen i §3 er bindende.

## 1. Hva som har URI

Alle mastertjenestene for kommunene (docs/41), fylkeskommunene og statsforvalterne (docs/42), og tilleggstypene deres. Masterne som er flyttet
til en annen aktør (`flyttede`, #612), har også URI, med status «flyttet».

| Gruppe | Mastere | Tilleggstyper | Flyttet | I alt |
|---|---|---|---|---|
| Kommunene | 177 | 36 | 0 | 213 |
| Fylkeskommunene | 54 | 11 | 1 (`fk:veg-skilt`) | 66 |
| Statsforvalterne | 56 | 1 | 1 (`sf-t:landbrukstilskudd`) | 58 |
| **I alt** | 287 | 48 | 2 | **337** |

Klagene hos statsforvalterne (`sf:klage-…`) har ikke URI. De er handlinger under førsteinstansens master, ikke egne mastere (docs/42 §2
avgjørelse 1). Kandidatene som er tatt ut (`ikke_mastere`), har heller ikke URI.

## 2. Mønsteret

    https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>

- **Nøkkelen** er id-en i fasitfila med «:» byttet til «-». Den lages én gang, når tjenesten får URI, og lagres i registeret. Eksempler:
  `bhg-plass` → `…/id/tjeneste/bhg-plass`, `fk:vgo-inntak` → `…/id/tjeneste/fk-vgo-inntak`, `sf:separasjon` → `…/id/tjeneste/sf-separasjon`,
  `fk-t:kultur` → `…/id/tjeneste/fk-t-kultur`.
- **Ikke tittelen.** Nøkkelen følger ikke navnet. Endres tittelen, står den gamle i `tidligere_titler` og i JSON-LD som `skos:hiddenLabel`.
- **Ingen aktør eller gruppe i stien.** En tjeneste som flyttes til en annen aktør, beholder URI-en sin. Gruppen står i dataene (`gruppe`),
  ikke i adressen. Prefikset i nøkkelen (`fk-`, `sf-`) er en del av id-en, ikke en sti, og det endres ikke om tjenesten flyttes.
- **`id/` er navnerommet for varige URI-er.** Resten av nettstedet kan endre struktur; `id/` skal ikke.
- **Hvorfor ikke `kommunetjenester/#m-<id>`?** Ankeret virker bare med JavaScript, gir ingen maskinlesbar representasjon og flytter seg hvis
  sida endres. Det finnes fortsatt, og URI-siden lenker dit.
- **Kolon kan ikke stå i stien** fordi filnavn med kolon ikke kan lages på Windows, der repoet utvikles.

Hver URI løses til en side på GitHub Pages. Pages svarer på adressen uten `.html` med fila `<nøkkel>.html` (kontrollert 2. januar 2027 mot
katalogens livshendelse: 200 `text/html`). I tillegg gir `<nøkkel>.jsonld` tjenesten som CPSV-AP-NO (Pages svarer med
`application/ld+json`). Sida har den samme noden i `<script type="application/ld+json">` og `<link rel="alternate">` til fila.

| Adresse | Gir |
|---|---|
| `https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>` | Sida for tjenesten: tittel, status, gruppe, pliktart, formål, resultat, hjemmel og lenke til oversikten. |
| `https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>.jsonld` | Tjenesten som `cpsv:PublicService` (JSON-LD). |
| `https://finnuro.github.io/regel-ide/id/tjeneste/` | Lista over alle URI-ene. |
| `https://finnuro.github.io/regel-ide/id/gruppe/<kommune\|fylkeskommune\|statsforvalter>` | Gruppen som ansvarlig myndighet, med tjenestene. |
| `https://finnuro.github.io/regel-ide/data/mastertjenester/uri.json` | Registeret: alle URI-ene med status. |

## 3. Regelen: en URI gjenbrukes aldri [LÅST, prosjekteierens avgjørelse 2027-01-02]

1. **En URI peker alltid på den samme tjenesten.** Den blir aldri brukt om noe annet, heller ikke når tjenesten er borte.
2. **Registeret er bare til å legge til.** Ingen post slettes. Løpenumrene går fra 1 uten hull, så en slettet post oppdages.
3. **En avviklet tjeneste beholder URI-en sin** med status «avviklet», dato og grunn. Er den slått sammen med en annen master (`under` i
   `ikke_mastere`), peker `erstattet_av` (`dct:isReplacedBy`) på den andre masterens URI.
4. **En flyttet tjeneste beholder URI-en sin** med status «flyttet», grunnen og mottakeren (`flyttet_til`: navn, organisasjonsnummer, fasitfil
   og id). Er mottakeren selv en master med URI, står den URI-en i `flyttet_til.uri` og i `rdfs:seeAlso`.
5. **Kommer en tjeneste tilbake** med samme id, får den den samme URI-en og status «gjeldende».
6. **Id-en i fasitfila endres ikke** for en tjeneste som har URI. Skal en tjeneste få ny id (for eksempel fordi den blir en annen tjeneste),
   er det en ny tjeneste med ny URI, og den gamle blir avviklet. Skriptet stopper hvis en ny id ville fått en nøkkel som er brukt før.

Statusene:

| Status | Betyr | I JSON-LD |
|---|---|---|
| `gjeldende` | Master eller tilleggstype i fasitfila. | Ansvarlig myndighet og eier. |
| `flyttet` | Tatt ut av gruppen fordi en annen aktør har oppgaven (fasitfilas `flyttede`). | `owl:deprecated`, `skos:historyNote`, `rdfs:seeAlso` til mottakeren. |
| `avviklet` | Ikke lenger i fasitfila (tatt ut, slått sammen eller fjernet). | `owl:deprecated`, `skos:historyNote`, eventuelt `dct:isReplacedBy`. |

`status_endret` er datoen skriptet så endringen. For de to som alt var flyttet da URI-ene ble laget, er den tom, og datoen for flyttingen står i
grunnen.

## 4. Registeret og JSON-LD

`nettside/data/mastertjenester/uri.json` har `monster`, `nokkelregel`, `regel`, `statuser`, `neste_lopenummer`, `teller` (per gruppe og
status), `grupper` og `tjenester`. Hver post har `lopenummer`, `uri`, `nokkel`, `fasit_id`, `gruppe`, `art` (`master` eller `tilleggstype`),
`pliktart`, `tittel`, `status`, `opprettet`, `status_endret`, `merknad`, `flyttet_til`, `erstattet_av`, `tidligere_titler`, `side` (raden i
oversikten), `gjenbruk` (samme rad som en tjeneste i en annen fasitfil) og `jsonld`.

JSON-LD følger CPSV-AP-NO 1.2 der det passer, med samme kontekst og samme valg som den åpne katalogen (docs/38 §5):
- `cpsv:PublicService` med `@id` = URI-en og `dct:identifier` = nøkkelen, `dct:title`, `dct:description` (formålet), `dct:issued` (datoen
  URI-en ble laget), `dct:license` (NLOD 2.0 fra EUs liste), `dct:language` og `dct:spatial`.
- `cv:hasCompetentAuthority` og `cv:ownedBy` er gruppen (`…/id/gruppe/<gruppe>`, `cv:PublicOrganisation` med `dct:type` fra ADMS:
  `LocalAuthority` for kommunene, `RegionalAuthority` for fylkeskommunene og statsforvalterne). En sentralisert oppgave (docs/42 avgjørelse 6)
  har embetene i stedet, med IRI i Digdirs organisasjonskatalog, som i katalogen. Gruppene for kommunene og statsforvalterne har
  `rdfs:seeAlso` til klassene i katalogen.
- `cv:hasLegalResource` er hjemlene med ELI, prosentkodet som i katalogen (`…/nor/%C2%A710`), med `eli:is_part_of` til loven eller forskriften.
- `cpsvno:hasPossibleOutput` er resultatet.
- `rdfs:seeAlso` er raden i oversikten, og for de fem helse- og omsorgsmasterne som er samme rad som en tjeneste i den åpne katalogen
  (`sykt-barn.json`), også katalogens node. Det er ikke `owl:sameAs`, fordi katalogen beskriver rettigheten for familier med sykt barn, som er
  smalere.

Filene er ikke validert mot Digdirs SHACL i denne runden (pyshacl er ikke installert). Kontaktpunkt (`cv:contactPoint`) er ikke med, fordi
kontaktpunktet er den enkelte kommunen eller embetet.

## 5. Slik oppdateres det

`python nettside/tools/eksporter-tjeneste-uri.py` leser bare repoet: oversiktene fra `eksporter-kommunetjenester.py` og
`eksporter-gruppetjenester.py` (titler, formål, resultat, hjemler, flyttede og kandidatene som er tatt ut) og `gjenbruk` i
`data/fasit/tjenester/kommune-mastere.json`. Kjør det etter de to eksportene når en fasitfil er endret. Det er idempotent: en ny kjøring uten
endringer i fasiten gir de samme filene, også med en annen dato (`--dato` brukes bare for nye URI-er og statusendringer).

Ingen database. Ingenting skal kjøres mot den delte basen. API-et leser registeret innebygd (§7), så et nytt register kommer i appen når
PR-en er flettet og API-et er bygget på nytt.

Testen `TjenesteUriRegisterTests` (`RegelIde.Data.Tests`) sjekker at hver master, tilleggstype og flyttet master i de tre fasitfilene har URI
med riktig status, at registeret er uten hull og med unike URI-er, og at hver URI har en side og en JSON-LD-node som sier det samme som
registeret.

## 6. Uklarheter

- **Klagene har ikke URI.** De er handlinger, ikke mastere. Trenger andre prosjekter å lenke til en klage, må det avgjøres om handlinger
  skal ha URI under masteren (for eksempel `…/id/tjeneste/<master>#<handling>`).
- **Fylkeskommunene og gruppene har ingen klasse i katalogen.** Gruppesidene under `id/gruppe/` er derfor nye URI-er. Om de skal slås sammen
  med klassene i katalogen (docs/38), er ikke avgjort.
- **Masterne er maskinelle forslag.** URI-en sier at tjenesten finnes i modellen, ikke at den er godkjent av et menneske. Målingene står i
  oversiktene (docs/41 §7, docs/42 §7).
- [ENDRET 2027-01-02] ~~Appen viser ikke URI-en ennå.~~ Appen viser den nå, se §7.

## 7. URI-en i appen [Ny, prosjekteierens bestilling 2027-01-02]

**Hvor URI-en kommer fra.** API-et leser registeret, ikke en kolonne i basen. `nettside/data/mastertjenester/uri.json` er bygget inn i
`RegelIde.Data` (`TjenesteUriRegister`, samme mønster som presisjonsregisteret), og oppslaget går på oppdagelseskilden masteren har i basen
(`fasit:tjenester/<fasitfil>:<id>`, eller `fasit:tjenester/<gjenbruk>` for en master som er samme rad som en tjeneste i en annen fasitfil,
for eksempel `barnehageloven.json:t01` for `bhg-plass`). Valget:

| Alternativ | Vurdering |
|---|---|
| Lese registeret (valgt) | Én sannhet. Ingen migrasjon, ingen kjøring mot den delte basen, og status, mottaker og «erstattet av» følger med. |
| Lagre URI-en på tjenesten i basen gjennom importen | En kopi av registeret som må holdes i takt, med migrasjon og en importkjøring mot den delte basen etter hver endring. |
| Avlede URI-en av fasit-id-en | Riktig adresse, men ikke status: en flyttet eller avviklet tjeneste ville sett gjeldende ut. |

Målt mot den delte basen 2. januar 2027 (bare SELECT): alle 337 postene treffer én master. De 12 masterne uten treff har ingen post i
registeret (barnehageloven t02 og t16, pasientreiser og ni fra Altinn-importplanen), og de viser «ingen stabil URI». Testen
`TjenesteUriOppslagTests` går gjennom de tre fasitfilene med den samme funksjonen som importen (`KommunemasterTjeneste.KildeFor`), så et brudd
mellom importen og registeret blir rødt der.

**API-et.**
- `TjenesteDto.stabilUri`: masterens egen URI (null for en instans og for en master uten URI). Også i `GET /api/tjenester/mastere` og i
  kjeden (`KjedeTjenesteDto.stabilUri`).
- `TjenesteDto.fellesUri`: masterens URI på en instans, bare i lista `GET /api/tjenester`.
- `KommunensTjeneste.stabilUri`: masterens URI på raden i kommunens (gruppens) tjenester.
- `GET /api/tjenester/{id}/uri`: egen URI og masterens («felles»), med masterens tittel og entitetsstatus. Leser uansett entitetsstatus,
  fordi en flyttet master er historisk i basen (`GET /api/tjenester/{id}` finner den ikke), mens instansene som peker på den, skal vise
  status «flyttet».

**Visningen** (docs/09 §72):
- **Tjenestesiden** (`/tjenester/:id`, fanen Oversikt): kortet «Stabil URI» for en master og «Felles tjeneste» for en instans, med lenke
  til masteren. URI-en er en lenke til siden på Pages, med kopier-knapp. En flyttet eller avviklet tjeneste har merket «Flyttet» eller
  «Avviklet», en linje med mottakeren eller erstatningen, grunnen og lenke til mottakerens URI. Under står nøkkelen, id-en i fasitfila og
  lenke til JSON-LD.
- **Listene:** metatekst under tittelen, «URI: <nøkkel>» for en master og «Felles tjeneste: <nøkkel>» for en instans, med lenke, kopier-knapp
  og status når den ikke er gjeldende. I tjenestelista (`/tjenester`), i kommunens tjenester på aktørsiden (raden er kommunens instans) og i
  kjeden for en lov.

Ingen kallrekkefølge mot den delte basen: ingen migrasjon, ingen import. Etter fletting holder det å bygge og starte API-et på nytt.

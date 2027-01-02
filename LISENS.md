# Lisens

Alt i dette repoet er åpent. Lisensen avhenger av hva slags innhold det er.

| Innhold | Lisens |
|---|---|
| Kildekode: `src/`, skript og verktøy (for eksempel `*.py`, `*.cs`, `*.ts`, `*.sh`), tester og byggefiler | [MIT](LICENSE) |
| Data: `data/` (fasit, målinger, uklarheter, beslutninger og eksporter), med unntakene under | [NLOD 2.0](LICENSE-NLOD.md) |
| Dokumentasjon: `docs/`, `README.md`, `PRESISJON.md` og andre tekstfiler | [NLOD 2.0](LICENSE-NLOD.md) |
| Nettsiden: `nettside/`, både tekst og data (`nettside/data/`). Koden i nettsiden (HTML, CSS og JavaScript) er MIT. | [NLOD 2.0](LICENSE-NLOD.md) |

Du kan kopiere, bruke, endre og videreformidle innholdet, også kommersielt.

## Slik oppgir du kilden

For data og tekst under NLOD 2.0 skal bidragsyterne navngis (lisensen punkt 5):

    Kilde: regel-ide, https://github.com/FinnurO/regel-ide (NLOD 2.0)

Inneholder det du bruker tekst fra Lovdata, skal du i tillegg oppgi Lovdata, se under.

## Innhold fra andre

Lisensen over gjelder bare det prosjektet selv har laget. Innhold fra andre beholder sine egne vilkår:

- **Lov- og forskriftstekst fra Lovdata** (`data/kilder/raw-lovdata/`, `data/kilder/raw-lovtidend/` og nodetekster i fasitene) er hentet fra Lovdatas åpne datasett under NLOD 2.0. Oppgi kilden som «Lovdata». Lover, forskrifter og vedtak fra offentlig myndighet er dessuten ikke vernet etter åndsverkloven § 14.
- **Tekst og dokumenter hentet fra kommuner og statlige etater** brukes som testdata og referanser. Det gjelder `data/kilder/raw-nettside/`, `raw-handbok/`, `raw-kommunal/`, `raw-statlig/` og `referanser/`. Det som er vedtak fra offentlig myndighet, er trolig fritt etter åndsverkloven § 14. Annet innhold, som veiledere og informasjonssider, tilhører utgiveren og er ikke lisensiert av prosjektet. Se README-fila i hver mappe for kilde og hentedato.
- **Lista «Feil i lovverket» fra forvaltningstvilling.no** (`data/fasit/eksterne/forvaltningstvilling/kilde/`) er en uendret kopi under Apache-2.0. Kildeangivelsen står i `NOTICE` i samme mappe. Koblingen til korpuset, juristpakkene, svarene og målingen er prosjektets og NLOD 2.0.
- **Data høstet fra åpne kataloger**, som skjemaoversikten og ressursregisteret i Altinn, Oppgaveregisteret og kommunenes skjemakataloger, er oppgitt med kilde per post. Prosjektets sammenstilling, koblinger og vurderinger er NLOD 2.0. Opplysninger fra kilden følger kildens vilkår.

Finner du noe i repoet som ikke burde vært publisert, så lag en sak (issue).

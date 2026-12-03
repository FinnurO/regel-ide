# Kommunale reglementer — rå-HTML (barnehagedemoen PR 6)

| Fil | Kilde | Hentet | Metode |
|---|---|---|---|
| `stavanger-delegeringsreglement.html` | Stavanger kommune, *Delegeringsreglement for Stavanger kommune*. Bystyrets reglement etter kommuneloven § 5-3, vedtatt 23.10.2023, revidert 22.4.2024, 26.5.2025, 23.6.2025 og 17.12.2025. https://www.stavanger.kommune.no/politikk/reglement-og-styringsdokumenter/delegeringsreglementet-for-stavanger-kommune/ | 2026-12-03 | `python -I hent.py <url> <fil>`: bare `<main>`, uten skript, bilder (fotokreditt) og skjulte felt; mailto/tel-lenker fjernes; stopper uten å lagre hvis teksten har noe som ligner en e-postadresse eller et telefonnummer. |
| `stavanger-delegeringsreglement.json` | Metadata lest av siden (tittel, vedtatt, revidert, URL) og eierens organisasjonsnummer. Ingenting er utledet. | 2026-12-03 | For hånd. |

**Lisens (vurdering, ikke kontrollert av jurist):** reglementet er et vedtak fra offentlig myndighet og er trolig fritt etter åndsverkloven § 14.
Kommunens nettside oppgir ingen lisens.

**Import:** `POST /api/kilder/kommunalt-reglement/import?fil=stavanger-delegeringsreglement.json` (tørrkjøring er standard, `&torrkjoring=false`
skriver). Rettskilden får kildetypen `Reglement`, eies av Stavanger kommune, og har ingen ELI. Nodene har dokumentets egen nummerering
(`§4-9/ledd-a/punkt-i`), AKN-en er ekte (`act name="reglement"`, URI med organisasjonsnummeret, docs/15 §3.3), og rå-HTML-en ligger i
`rettskilder.innhold`. Endret innhold ved ny henting importeres ikke (versjonering av kommunale reglementer er ikke bygget).

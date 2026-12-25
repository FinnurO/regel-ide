# Statlige dokumenter uten ELI — tekstlag fra åpne kilder (korpushull-runden)

[Ny, korpushull-runden 2026-12-25, docs/42 §9] Rettskilder som mastertjenestene for statsforvalteren hviler på, men som ikke er kunngjort i
Lovdata og derfor ikke kommer inn gjennom Lovdata-importen. **Prosjekteierens avgjørelse 2026-12-25:** kildene skal hentes fra åpne kilder,
aldri fra lovdata.no (heller ikke api.lovdata.no). Brukeravtalen der forbyr massenedlasting.

## Filene

| Fil | Kilde | Hentet | Metode |
|---|---|---|---|
| `kld-rundskriv-T-3-12.txt` | Klima- og miljødepartementet, rundskriv T-3/12 *Statsforvalterens myndighet etter forurensningsloven, oreigningslova og produktkontrolloven* (ref. 12/5062), fastsatt 21.11.2012, sist endret 14.03.2025. Dokumentside: https://www.regjeringen.no/no/dokumenter/statsforvalterens-myndighet-etter-forurensningsloven-oreigningslova-og-produktkontrolloven/id2814779/. PDF: https://www.regjeringen.no/contentassets/35a427d8593e490883fd5f8c38b7b5de/t-3-12-250314.pdf (SHA-256 `cea39966b3fe10c72f39db4e9a65d9233fd2dacbae387bcdd5f9d1ad9fc5c958`). | 2026-12-25 | `curl` av PDF-en (robots.txt på regjeringen.no tillater `/contentassets/*.pdf`), `pdftotext -enc UTF-8 -layout` og `python -I forbered_tekst.py`. |
| `kld-rundskriv-T-3-12.json` | Sidefila: identifikator, tittel, dokumentnummer, eier (organisasjonsnummeret står i brevhodet), vedtaksdato, endringsdatoene fra endringsloggen i brevhodet, URL, hentedato og kildeangivelse. Ingenting er utledet. | 2026-12-25 | For hånd. |
| `forbered_tekst.py` | Lager tekstfila fra tekstlaget. | | |

**Hva rundskrivet er.** Departementets delegering etter forurensningsloven § 81: hvilke saksområder statsforvalteren er forurensningsmyndighet
for (pkt. 2), en oversikt over myndigheten i forskriftene (pkt. 3), hvilke paragrafer i loven statsforvalteren kan bruke (pkt. 4), klage (pkt. 5),
oreigningslova (pkt. 6) og produktkontrolloven (pkt. 7). Rundskrivet erstatter T-5/91 og tidligere delegeringer av saksområder (pkt. 1).

**Ikke kunngjøringsteksten.** Rundskrivet er ikke kunngjort i Norsk Lovtidend. Teksten er departementets egen oppdaterte utgave, med alle
endringene fra 2013 til 2025 innarbeidet. Endringsbrevet 25.03.2025 (datalagringssentre i pkt. 2.4 og klageinstansen i pkt. 5) er ikke tatt med,
fordi endringene står i den oppdaterte utgaven. Kildeangivelsen ligger i `annet_om_dokumentet` på rettskilden.

**Tekstlaget.** Ordlyden er uendret. `forbered_tekst.py` tar bare bort det som ikke er en del av delegeringen, og stopper hvis dokumentet ikke ser
ut som forventet:
1. brevhodet og innholdsfortegnelsen før «1. GENERELT …» (endringsloggen står i sidefila),
2. sidetallene («Side N»),
3. hilsenen og underskriften (repoet skal ikke ha personnavn),
4. fire linjeskift som PDF-en har midt i en overskrift eller rett foran «4.3.», som parseren ellers ville lest som et nytt punkt.
Innrykk fjernes.

**Lisens (vurdering, ikke kontrollert av jurist):** rundskrivet er en avgjørelse fra offentlig myndighet og er trolig fritt etter åndsverkloven
§ 14. Regjeringen.no oppgir ingen egen lisens for tekst.

## Import

`POST /api/kilder/statlig-dokument/import?fil=kld-rundskriv-T-3-12.json` (tørrkjøring er standard, `&torrkjoring=false` skriver;
`StatligDokumentImport`). Rettskilden får kildetypen `Rundskriv`, eies av Klima- og miljødepartementet (972417882), og har identifikatoren
(dokumentsiden på regjeringen.no) i `eli`-feltet, slik at en master kan peke på en node. Nodene har rundskrivets egen nummerering
(`kap2/pkt2.2`, `kap4`) fra `HandbokTekstParser`. Tekstlaget ligger i `rettskilder.innhold`. Endret tekst ved ny henting importeres ikke
(versjonering er ikke bygget).

## Kilder som ikke er hentet, og hvorfor

| Kilde | Hvorfor den mangler |
|---|---|
| Forurensningsforskriften (FOR-2004-06-01-931), særlig kap. 15, kap. 22, meldeplikten i kap. 24–33 og kap. 41 | Den gjeldende teksten finnes bare hos Lovdata. Miljødirektoratet og statsforvalterne gjengir den ikke; de lenker til Lovdata. Forskriften ligger i korpuset bare som referanse uten tekst: Lovdata-importen 2026-09-03 stoppet på en struktur parseren ikke kjenner (`kap-del8/rom-36/rom-vedleggI/punkt-39`, `lovdata_importstatus`). Merk at kap. 41 er «Klage, straff» (T-3/12 pkt. 3.1), ikke myndighetsfordelingen; myndighetsfordelingen står i T-3/12. |
| Hovedinstruksen for statsforvalteren (DFD, 2026) | Den gjeldende instruksen publiseres bare i Styringsportalen (styringsportalen.statsforvalteren.no), som har `Disallow: /` for alle roboter. Regjeringen.no lenker dit. 2024-utgaven på regjeringen.no er ikke gjeldende og er ikke tatt inn. Et menneske kan laste den ned og legge den her. |
| En delegering etter naturmangfoldloven § 48 til statsforvalteren | Det finnes ingen samlet delegering. Forvaltningsmyndigheten fastsettes i hver verneforskrift eller av Miljødirektoratet for hvert verneområde. Verneforskriftene er lokale forskrifter og finnes bare hos Lovdata. Delegeringene etter naturmangfoldloven som er i korpuset (2021 nr. 97 og 2025 nr. 399), gjelder §§ 20, 21 og 69–73, ikke § 48. |

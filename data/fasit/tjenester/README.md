# Fasit: tjenester etter en lov

Tjenestelister for kjeden rettskilde → virksomhet → tjeneste (barnehagedemoen, desember 2026; docs/17 §12).

| Fil | Innhold |
|---|---|
| `barnehageloven.json` | De 16 tjenestene etter barnehageloven med forskrifter: hjemler på leddnivå, premisser (ansvarlig, klageinstans, deltaker) og kjente hull. Formatet står i fila. |
| `sykt-barn.json` | [Ny, prosjekteierens avgjørelse 2026-12-11] 12 rettigheter for familier med alvorlig sykt barn (docs/38): hjemler, premisser, vilkår med hjemmel, handlinger (søke, klage), livshendelse, resultat og kontaktpunkt, og en `katalog`-blokk for den åpne katalogen. Formatet står i fila. |
| `sykt-barn-skjemaregler.json` | Regler som foreslår koblinger fra kommunenes skjema til de fem kommunale masterne (avlastning, omsorgsstønad, BPA, barnekoordinator, individuell plan). Målt 33/33 (juristrunde/sykt-barn/skjemakobling-*); de tvilsomme og usikre holdes tilbake. |
| `skiltforskriften.json` | [Ny, prosjekteierens avgjørelse 2026-12-25, docs/42 §9] Statens vegvesens vedtak om serviceskilt og virksomhetsvisning (skiltforskriften § 29 nr. 1), flyttet fra fylkeskommunemasteren `fk:veg-skilt`. Én instans eid av Statens vegvesen; premisset er K-kanten vedtak på § 29 nr. 1. Kjente hull: fylkeskommunen forbereder saken på fylkesveg, egenandelen (§§ 38–44) og høringen 24-54309. Formatet står i fila. |
| `kommune-mastere.json` | [Ny, 2026-12-24, docs/41] Felles mastere for gruppen «kommunene»: 166 lovpålagte, 11 kompetanser og 36 tilleggstyper, med formål, resultat, hjemmel, variasjonsnivå, lokal pris, myndighetskilde, måling og ytre lister, og reglene for skjemaene. Generert av `kommune-mastere/lag_kommune_mastere.py`; rett i `kommune-mastere/rettelser.json` og kjør på nytt. |
| `kommune-mastere/` | Forarbeidet, juristrundens filer, rettelsene, tildelingen (`tildeling.py` og eksemplene testen bruker), målingen (`presisjon/`) og avvikene (`lag_avvik.py`, `avvik/lokale-regler.json` for importen og `avvik/lokale-regler-oversikt.json` for nettsiden). Import: `POST /api/kommunetjenester/mastere`, `/instanser` og `/avvik?fil=…`, se docs/41 §5. |
| `valider-katalog.py` | Validerer den åpne katalogen mot Digdirs SHACL for CPSV-AP-NO 1.2 (docs/38 §5). |
| `juristrunde/sykt-barn/` | To runder med juristagenten på 99 og 111 kort: forslag, dommer, svar, replikker og sammendrag. Presisjon 69/98 før og 103/111 etter rettingene; ingen uenighet. |
| `juristrunde/` | Forslaget som gikk til juristagenten (`runde1-forslag.json`), juristens vurdering (`runde1-jurist.json`) og modellererens svar (`runde1-svar.json`). Uenigheten om tilsyn i demoen ble avgjort av Johann 2026-12-02: begge tilsynene er med. |

**Import:** `POST /api/fasit/tjenester/import?fil=barnehageloven.json` er tørrkjøring. `&torrkjoring=false` skriver. Importen er
idempotent på oppdagelseskilden `fasit:tjenester/<fil>:<id>` og skriver alt som **faglig vurdert**, aldri godkjent: fasiten er laget av en
KI-agent og kontrollert i én juristrunde, ikke av to uavhengige menneskelige jurister (docs/profil/03 §10). Aktører opprettes aldri av importen;
det som mangler (for eksempel kommunens klageorgan og Utdanningsdirektoratet), står som hull til det er godkjent i aktørkøen, og importen
kjøres da på nytt.

**Proveniens:** lovteksten er fra Lovdata via korpuset (NLOD 2.0). Udirs tolkning 17.02.2015 og KDs klagevedtak 5. mai 2026 er oppgitt av
juristrunden som kilder for to fortolkninger; de er ikke kopiert inn.

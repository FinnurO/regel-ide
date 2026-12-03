# Fasit: tjenester etter en lov

Tjenestelister for kjeden rettskilde → virksomhet → tjeneste (barnehagedemoen, desember 2026; docs/17 §12).

| Fil | Innhold |
|---|---|
| `barnehageloven.json` | De 16 tjenestene etter barnehageloven med forskrifter: hjemler på leddnivå, premisser (ansvarlig, klageinstans, deltaker) og kjente hull. Formatet står i fila. |
| `juristrunde/` | Forslaget som gikk til juristagenten (`runde1-forslag.json`), juristens vurdering (`runde1-jurist.json`) og modellererens svar (`runde1-svar.json`). Uenigheten om tilsyn i demoen ble avgjort av Johann 2026-12-02: begge tilsynene er med. |

**Import:** `POST /api/fasit/tjenester/import?fil=barnehageloven.json` er tørrkjøring. `&torrkjoring=false` skriver. Importen er
idempotent på oppdagelseskilden `fasit:tjenester/<fil>:<id>` og skriver alt som **faglig vurdert**, aldri godkjent: fasiten er laget av en
KI-agent og kontrollert i én juristrunde, ikke av to uavhengige menneskelige jurister (docs/profil/03 §10). Aktører opprettes aldri av importen;
det som mangler (for eksempel kommunens klageorgan og Utdanningsdirektoratet), står som hull til det er godkjent i aktørkøen, og importen
kjøres da på nytt.

**Proveniens:** lovteksten er fra Lovdata via korpuset (NLOD 2.0). Udirs tolkning 17.02.2015 og KDs klagevedtak 5. mai 2026 er oppgitt av
juristrunden som kilder for to fortolkninger; de er ikke kopiert inn.

# Importen av ressursregisteret (kilde 4)

[Ny, oppdraget 2026-12-23, docs/40 §10] Kilde 4 er ressursregisteret i Altinn: `altinn_ressurs` (822 apper) og `altinn_skjemaoversikt` (1 401
sider i skjemaoversikten). Postene lå i `eksterne_kilder` uten handlinger. Importen gjør dem om til handlinger, slik de andre kildene ble
importert, og slår sammen duplikatene.

## Filene

- `lag_importplan.py` leser forarbeidet (`../../forarbeid/altinn_ressurs/` og `altinn_skjemaoversikt/`: `eiere.json` og `overlapp.json`) og
  skriver `importplan.json`. Uten database og uten nettverk. Reglene står i skriptet.
- `importplan.json` sier for hver post om den blir en **ny** handling (eller en referanse på en ny), blir **sammenslått** med en handling
  fra en tidligere kilde, eller blir **utelatt**.
- `importrapport.json` er svaret fra importen mot testkopien.

## Kallet

`POST /api/eksterne-kilder/altinn/koble-til-handlinger?skriv=false|true` med `X-Bruker-Id`. Tørrkjøring er standard. Importen er idempotent:
en ny kjøring med samme plan gir null nye og null endrede.

## Reglene

1. Et par fra `overlapp.json` teller som samme skjema når sikkerheten er høy eller middels.
2. Hver post bruker bare de beste partnerne i hver annen kilde. Rekkefølgen er høy før middels, så flest metoder (url, kode, tittel), så tittel.
3. En ressurs som bare deler lenke med sider hos flere ulike eiere, er en felles innsendingsportal og blir ikke slått sammen.
4. Finnes skjemaet i en kilde som kom før (Oppgaveregisteret eller statsforvalternes tjenester), eier den kilden handlingen. Altinn-posten blir
   en referanse (`handling_kildereferanser`), og den handlingen endres ikke. Er posten like godt koblet til flere handlinger, får alle referansen,
   merket `flertydig`.
5. Ellers blir det én ny handling per skjema. Den eies av ressursen når den finnes, ellers av siden i skjemaoversikten. De andre Altinn-postene
   blir referanser. Kildens lovreferanser som finnes i korpuset, blir regelverksreferanser på handlingen.
6. Eieren kommer fra forarbeidet. Når kilden peker på en klasse, blir eieren klassen: «Statsforvalteren», «Kommunene», «Fylkeskommunene»
   og «Politiet» (k4-01). Det gjelder også ressursene til Statsforvalterens fellestjenester, der myndigheten er statsforvalteren. Disse
   handlingene ligger under en mastertjeneste uten eier. Har ressursen og skjemaoversikten ulike eiere, brukes eieren fra
   skjemaoversikten. Det gjelder bare IT-leverandøren Hemit mot helseforetakene.
7. Navneendringer fra Forvaltningsdatabasen (CLAUDE.md §24) binder eieren til aktøren katalogen har (`FDB_AKTORER`): Sysselmannen er nå
   Sysselmesteren, og Pensjonstrygden for sjømenn er nå Maritim pensjonskasse. Bare registrerte navneendringer brukes, ikke fusjon eller fisjon.
8. Rettelser etter juristrunden (`RETTELSER`, k4-02 og k4-03) gjelder der appeieren er en fellestjeneste, en driftsleverandør eller et
   direktorat som lager skjemaet, mens saken behandles av en annen. Rettelsen bruker et mønster på identifikatoren, så søsterskjemaene blir
   også rettet.
9. Testapper utelates. Det gjelder Testdepartementets apper og apper og sider der identifikatoren eller tittelen sier test, demo, dummy,
   dev eller mal (k4-06). Poster der eieren mangler i katalogen, utelates også og står på uklarhetslista (k4-02). Vi oppretter ingen aktører.

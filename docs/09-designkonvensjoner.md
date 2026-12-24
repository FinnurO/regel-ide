
## 66. Skjema, aktør og hjemmel på nettsiden (oppdraget 2026-12-23, docs/40)

`nettside/skjema/` viser de høstede skjemaene koblet til ansvarlig aktør og hjemmel (data: `skjema/`, se datakontrakten).
- **Lagene vurderes hver for seg.** Aktøren og hjemmelen har hver sin sikkerhet, grunn og presisjon. Status per skjema er «Koblet» (begge
  sikre), «Hjemmel usikker» (aktøren sikker) eller «Aktør usikker», med hver sin fane. Uklarhetene er den fjerde fanen.
- **Bare KI-sporet.** Ingenting er godkjent av et menneske, så siden har ikke bryteren til «Kvalitetssikret»; banneret sier at alt er
  maskinelt, og viser terskelen i klartekst.
- **Presisjonen står per kilde og lag** i tabellen øverst (andel, Wilson 95 %, k av n). Et lag under målet (0,9, nedre grense 0,8) er
  aldri merket sikkert, og siden sier hvorfor.
- **Aktøren lenker til aktørlista** (`../aktorer/?id=<id>#<id>`), hjemmelen til Lovdata (`S.lovdataLenke`), med paragraf og ledd i klartekst.
  Et skjema som flere aktører publiserer, viser de tre første og «og N andre».
- **De usikre viser forslaget, grunnen og KI-ens begrunnelse**, så leseren ser hva som er foreslått og hvorfor det ikke er sikkert.
- **Filtrene** er kilde, aktør, art (med «Uten interne skjema») og fritekst; `?liste=`, `?kilde=` og `?aktor=` står i adressen.
  Uklarhetene har egne ankre (`#u01-…`).

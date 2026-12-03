# Fasit: kommunale organer fra kommunale reglementer (barnehagedemoen PR 6)

| Fil | Innhold |
|---|---|
| `stavanger-klagenemnd.json` | Stavanger kommunes særskilte klagenemnd: R oppretter (bystyret, § 2-1 b), G har_organ (§ 2-1 c nr. 9), I innehar rollen «kommunens klageorgan» (§ 4-9 a, fortolkning) og K klage med unntakene i–iii som avgrensning (§ 4-9 a). |
| `juristrunde/stavanger-klagenemnd-jurist.json` | Én juristrunde: u2 holdt; u1, u3 og u4 er rettet etter innvendingene. Uavklart: om bystyret ved et eget vedtak (barnehagevedtektene) har lagt barnehageklager til en annen instans. |

**Import:** `POST /api/fasit/kommunal/import?fil=stavanger-klagenemnd.json` (tørrkjøring er standard). Krever at reglementet er importert. Utsagnene
skrives som faglig vurdert. En aktør som mangler (bystyret, rollen «kommunens klageorgan»), blir et hull; kjør importen på nytt etter aktørkøen.

**I kjeden:** et premiss med rollen «kommunens klageorgan» løses til organet i kommunen som innehar rollen (G har_organ + I innehar). For Stavanger blir
klagenemnda klageinstans for opptak og foreldrebetaling, med kunnskapsstatus fortolkning, fordi reglementet ikke nevner barnehage særskilt.

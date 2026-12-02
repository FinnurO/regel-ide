# docs/profil · Forslag til norsk profil for maskinlesbar rett

Denne mappen holder **profilen**, altså det teknologinøytrale begrepsapparatet, adskilt fra **implementasjonen** (Regel-IDE, docs/33 og resten av docs/). Skillet kommer fra grunnlagsdokumentet §14.

**Terminologi** (besluttet av Johann 2026-10-15):
- Profilen heter **«forslag til norsk profil»**, ikke «standard».
- Regel-IDE er **«utprøvingsarena og kandidatreferanseimplementasjon»**.
- Dette gjelder til det finnes styringsmodell, åpen høring, spesifikasjon, testpakke og konformitetstester.

## Dokumentene

| Nr. | Dokument | Status | Normativt? |
|---|---|---|---|
| 00 | [Grunnlagsdokument](00-grunnlagsdokument.md): Johanns forslag til norsk profil, revidert 9.10.2026 | REFERAT (oppdateres ikke) | Nei. Grunnlag |
| 01 | Profilspesifikasjon: definisjoner, krav, status | Ikke skrevet | Ja, når den publiseres |
| 02 | [Begrepsmanual](02-begrepsmanual.md): definisjon, eksempel, moteksempel og grense per begrep, fra fasitkontrollen. Påbegynt i #368 med F oppgave/funksjon | Arbeidsutkast | Ja, sammen med 01 |
| 03 | [Metodenotat](03-metodenotat.md): rettslig metode og status for modellutsagn | Arbeidsutkast | Nei. Grunnlag for 01 |
| 04 | [Mappingnotat](04-mappingnotat.md): regel-ide mot ELI/AKN, LKIF Core, UFO-L, LegalRuleML (verifisert mot primærkildene 2026-10-09). [ENDRET, #473] §7: standardlandskapet (LOMO, SEMIC-vokabularene, ELI-ontologien og ELI-DL, FLINT/eFLINT, ODRL, forskning, Norden), med koblingstabeller, juristrunde ([juristrunde-473-koblinger.json](juristrunde-473-koblinger.json)) og utvidet verifiseringslogg (2026-11-12). [ENDRET, CPRMV-juristrunden, 2026-12-02] Rettinger i §7.2, §7.5 og §7.8 (folkevalgte organer i CPOV, rolletypen «tjenestetilbyder») | Arbeidsutkast | Nei. Informativt (§5.7) |
| 05 | Plan for testkorpus: låst utvalg, uavhengig menneskelig annotering | Ikke skrevet | – |
| 06 | Beslutningslogg for typevekst (§18): samlet fra beslutningene i sakene | Ikke skrevet | – |
| 07 | [Pilot: barnehageloven](07-pilot-barnehageloven.md): konvertering, juristrunde og sammenligning med BU-kartleggingen (#375), med lærdommer for profilen | REFERAT 2026-10-28, før Johanns gjennomgang. §8 tillegg 2026-10-29 (ny lasting etter #418). §9 tillegg 2026-10-30 (tredje lasting etter #420 og #419) | Nei. Erfaringsgrunnlag |
| 08 | [Sjekkliste for standardlandskapet](08-standardlandskap-sjekkliste.md): kilder og steder som sjekkes for hver profilversjon, med dato for siste sjekk (#473) | Arbeidsliste, oppdateres ved hver profilversjon | Nei |
| 09 | [RUML-vurdering](09-ruml-vurdering.md): RUML 1.0.0 (Rulemapping Logic Format) mot profilforslaget og strukturmodellen, med forslag til koblinger, import- og eksportregler, KI-vurdering, anbefaling og juristrunde ([juristrunde-ruml-koblinger.json](juristrunde-ruml-koblinger.json)). [Ny, 2026-11-24] | Arbeidsutkast, venter på prosjekteierens valg | Nei. Informativt |
| 10 | [HTML4EU-vurdering](10-html4eu-vurdering.md): HTML4EU 2.0.0.0 (Publikasjonskontorets HTML-profil for EU-rettsakter) mot rettskildenodene, eId og ELI, med eksemplene, mappingtabell, betydning for #495, anbefaling og juristrunde ([juristrunde-html4eu-koblinger.json](juristrunde-html4eu-koblinger.json)). [Ny, 2026-11-24] | Besluttet 2026-11-24: følge med. Artikkel på nettsiden (`nettside/html4eu/`) | Nei. Informativt |
| 11 | [CPRMV-vurdering](11-cprmv-vurdering.md): CPRMV 0.4.3 (Core Public Rule Management Vocabulary, MinBZK/ICTU) mot strukturmodellen og profilforslaget, med forholdet til andre standarder, mappingtabell, forslag til tjenesteleddet i barnehageloven (rettskilde → organisasjon → tjeneste, med CPSV-AP-NO) og juristrunde ([juristrunde-cprmv.json](juristrunde-cprmv.json)). Koblingene er forslag hvis CPRMV tas opp igjen; 04 er ikke endret for CPRMV. [NY, CPRMV, 2026-12-02] | Besluttet 2026-12-02: følge med. Artikkel på nettsiden (`nettside/cprmv/`) | Nei. Informativt |

Implementasjonens svar på profilen: [../34-arkitekturvurdering-norsk-profil.md](../34-arkitekturvurdering-norsk-profil.md).

## Rangordning ved motstrid (grunnlagsdokumentet §14.6)

1. Profilspesifikasjonen (01).
2. Maskinlesbar profil og SHACL-former, i den grad 01 gjør dem normative.
3. Normative eksempler og testtilfeller.
4. Mappinger (informative i første versjon).
5. Regel-IDE (ikke-normativ).

Motstrid mellom disse er en feil i dokumentpakken. Den rettes med en versjonert endring, ikke ved at implementasjonen velger.

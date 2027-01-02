# Sentrale forskrifter fra Lovdatas åpne datasett (2027-01-01)

Testfiksturer for parserrettingene i `LovdataHtmlParser` og `LovdataHrefTolker`
(`src/RegelIde.Kildekonvertering.Tests/MarginnummerUtenTekstKonverteringTests.cs` og `SentraleForskrifterRestKonverteringTests.cs`).

## Proveniens

| Felt | Verdi |
|---|---|
| Kilde | `https://api.lovdata.no/v1/publicData/get/gjeldende-sentrale-forskrifter.tar.bz2` (Lovdatas åpne datasett, uten nøkkel) |
| Lisens | NLOD 2.0 (Norsk lisens for offentlige data). Kildeangivelse: **Lovdata** |
| Hentet | 2027-01-01 20:51 UTC (svarhodet `Date: Fri, 01 Jan 2027 20:51:26 GMT`), én nedlasting |
| Arkivet | 21 447 870 byte, sha256 `ae9c377b5df942e91af8fa24cf93cf0d5c6807b1a74d0da7a2f81c8e017a9e7a`. 3 417 `sf/`-filer (og `del/`, `ins/`, `stv/`). Arkivet er ikke lagt i repoet. |
| Bruk | Prosjekteierens tillatelse 2027-01-01 gjelder bare dette åpne datasettet. Nettstedet lovdata.no er ikke brukt, og ingen lokale forskrifter er hentet. |

| Fil | Fra arkivet | sha256 |
|---|---|---|
| `forurensningsforskriften-FOR-2004-06-01-931.html` | `sf/sf-20040601-0931.xml`, hele fila, byte for byte | `7df541696c2bfbbcdf21b4266acf27e09de26e713c6e17372ab1169b06aa07b5` |
| `fiskefartoy-under-15m-FOR-2013-11-22-1404-utdrag-kap2-vedlegg4-delI.html` | utdrag av `sf/sf-20131122-1404.xml` (sha256 `879465bdcf0dda62deb15bd4b3aa38d4aadfdb9fc073749df1cb6faa55846500`) | `8c6a64f7231d4d60f9752cde2ed770c45973432ddcefbf32e73e13348b88c809` |
| `godtgjorelse-ledende-personer-FOR-2020-12-11-2730.html` | `sf/sf-20201211-2730.xml`, hele fila, byte for byte | `b95c9607f7be251193e5d632761d1a7cdbc58da59dbe025955348f7844e83784` |
| `nettoinnhold-ferdigpakninger-FOR-2021-06-16-2130.html` | `sf/sf-20210616-2130.xml`, hele fila, byte for byte | `e4e5bde01b03dd69cb267aa379c8d8347ba3bb8a784f3ab91bb285d1be78ca9e` |
| `naeringsmiddelhygiene-FOR-2008-12-22-1623-utdrag-mikrobiologiske-kriterier-vedlegg.html` | utdrag av `sf/sf-20081222-1623.xml` (sha256 `a5ceb95a03b1fd177859c20601c5521d42e1b5544c6dd66b4360ef69fc0555c7`), seksjonen `kapittel-10-kapittel-4-kapittel-1-kapittel-1-kapittel-1` | `f30f089d8ddcb63dca813955fed16ca6b34dc28fda35edc77c7111aabae4ef49` |
| `nye-naeringsmidler-FOR-2017-07-25-1215-utdrag-forordning-2017-2468-kap4.html` | utdrag av `sf/sf-20170725-1215.xml` (sha256 `71e514f2d76b8a426c8110e262f0b7444664fb87e5c50e48f7c40dccbfe4a213`), seksjonen `kapittel-1-kapittel-1-kapittel-1-kapittel-4` | `681f1f19389f872db41dcf0f50796f4d509fa03ab30e280b011e4f2a7cb97d97` |
| `menerstatning-pasientskader-FOR-2021-03-01-622-utdrag-del2.html` | utdrag av `sf/sf-20210301-0622.xml` (sha256 `ee023a842eda640a21829c99cac342f90ecd2535e7287d24c6e6b3be2bef088a`), seksjonen `kapittel-2` | `a7c1c9fe58fff721b3d6594ea396a652c3e4900e837e1587c9d06406999b6153` |
| `fagskulen-vestland-FOR-2025-03-07-529-utdrag-kap7.html` | utdrag av `sf/sf-20250307-0529.xml` (sha256 `386cd68f70cae4e978fe3dc386cb478fe0ab747097f119e79dd1a5a54d7ddbd8`), seksjonen `kapittel-7` | `43d5b200525d9043818204e579d7acd6d036a92116b95bf45303ce29ccc33b2e` |

**Utdragene** er laget med samme framgangsmåte. Utdraget av FOR-2013-11-22-1404 er satt sammen av byteskiver fra kildefila, uten ny serialisering: `<header>` ordrett (med innholdsfortegnelsen for hele
forskriften), starttaggen for `<main>` og `<h1>` ordrett, seksjonene `kapittel-2` (kap. 2 Konstruksjon) og `kapittel-14-kapittel-1`
(vedlegg 4 del I) ordrett, og til slutt `</main></body></html>` og et linjeskift. Del I står direkte under `<main>` i utdraget, ikke under
vedlegg 4 som i kilden. Derfor har nodene andre eId-er enn i hele forskriften. Testene bruker kilde-id-ene (`id`-attributtene), og de er uendret.

## Hva fiksturene viser

- **Punkt med bare marginnummer og liste.** I forurensningsforskriften, vedlegg I til kap. 36, er punkt «6.4.» et `marginIdArticle` med
  `<span class="data-marginOriginalId">6.4.</span>` og en `<ol>` med a–c. Det er ingen `legalP` og ingen `miscHeadline`. Samme form
  finnes i FOR-2000-03-28-305 og FOR-2017-04-19-674 § 2.
- **Punkt med bare marginnummer.** I FOR-2013-11-22-1404, vedlegg 4 del I, er punkt «2.2.» bare marginnummeret. Samme form finnes i
  FOR-2014-07-01-1099 («2.2.1.1») og FOR-2006-05-12-545 («Vedlegg»).
- **Feilformet lenke i Lovdatas data.** FOR-2013-11-22-1404 kap. 2 § 4 annet ledd har `<a href="forskrift/20261208-2754">`, uten bindestreker
  i datoen. Samme lenke står i FOR-2000-06-13-660. FOR-2026-12-18-2981 har `forskrift/20261218-2981/§3`.

- **Leddfortsettelse rett under et kapittel** (FOR-2008-12-22-1623, og FOR-2004-03-30-595, 2005-04-12-319, 2010-02-17-187,
  2010-07-09-1131, 2011-06-06-668, 2013-04-08-391, 2020-03-09-720 og 2026-12-14-2965). EU-konsolideringsmerker som «►M7» og «◄M7» står som
  `<p class="leddfortsettelse">` etter en fotnoteliste. Står det et ledd eller punkt foran, fortsetter teksten det. Står det en merknad
  (`defaultP`) foran, hoppes den over med merknaden.
- **Kapitteloverskrift med et annet nummer enn `data-name`** (FOR-2017-07-25-1215, og FOR-2013-03-21-370, 2016-09-14-1064 og 2020-03-03-704).
  I innlemmede EU-forordninger har seksjonen for eksempel `data-name="kap2"` og overskriften `KAPITTEL IV<br />YTTERLIGERE …`. Nummeret kommer
  fra `data-name`, og hele overskriften står ordrett som tittel.
- **Ramme, `<div class="box">`** (FOR-2021-03-01-622 Del II, og FOR-2018-06-22-954). Rammen er gjennomsiktig, som `<div class="indent">`.
  Tabellen i Del II står i en merknad (`defaultP`) og blir derfor ikke noder. Det er en eldre regel og er notert som uklarhet.
- **Figur i løpeteksten, `<figure>`** (FOR-2021-06-16-2130, og FOR-2024-03-06-538 og 2026-12-14-2965). Figuren gir alt-teksten som
  «[bilde: …]» og figurteksten.
- **Språkomslag, `<div lang="nb">`** (FOR-2025-03-07-529 § 7-1). Listene i omslaget blir underpunkter.
- **Hjemmel til et helt kapittel** (FOR-2020-12-11-2730, `lov/2019-12-06-77/kapviii`). Den blir en hjemmel på dokumentnivå.

FOR-2026-10-09-2216 feiler fortsatt: «Endrer» peker på enkeltparagrafer (`lov/1981-03-13-6/§88`). Modellen har bare «Endrer» på dokumentnivå.

## Hvorfor en undermappe

Oppstarten (`Program.cs`) importerer alle `*.html` på toppnivået i `raw-lovdata/` når basen er tom. Testprosjektene kopierer den samme
mappa, og noen tester teller rettskildene. Globbene går ikke ned i undermapper. Et utdrag på toppnivået ville dessuten blitt importert som
en ny versjon av forskriften med bare to seksjoner.

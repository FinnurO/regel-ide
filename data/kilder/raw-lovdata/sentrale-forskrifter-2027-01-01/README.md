# Sentrale forskrifter fra Lovdatas åpne datasett (2027-01-01)

Testfiksturer for parserrettingen i `LovdataHtmlParser.ParsePunkt` og `LovdataHrefTolker`
(`src/RegelIde.Kildekonvertering.Tests/MarginnummerUtenTekstKonverteringTests.cs`).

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

**Utdraget** er satt sammen av byteskiver fra kildefila, uten ny serialisering: `<header>` ordrett (med innholdsfortegnelsen for hele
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

## Hvorfor en undermappe

Oppstarten (`Program.cs`) importerer alle `*.html` på toppnivået i `raw-lovdata/` når basen er tom. Testprosjektene kopierer den samme
mappa, og noen tester teller rettskildene. Globbene går ikke ned i undermapper. Et utdrag på toppnivået ville dessuten blitt importert som
en ny versjon av forskriften med bare to seksjoner.

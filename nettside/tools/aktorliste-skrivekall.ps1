#Requires -Version 7.0
<#
.SYNOPSIS
    Skrivekallene for aktørlista (oppdraget 2026-12-18 «aktørlista, fire krav», docs/37 §14), i rekkefølge. Uten -Skriv er alt en tørrkjøring.

.DESCRIPTION
    Rekkefølgen er bindende: kantene og funnene først, så etterfølgerfunnene, så eksporten (eksporter-data.ps1 -BareAktorliste).

    1. Tre medlemskap (M medlem_av) fra Finnmark, Nordland og Trøndelag fylkeskommune til «forvaltningsområdet for samiske språk», med
       hjemmel i forskrift 2005-06-17-657 § 1 annet ledd. Troms fylkeskommune har den samme kanten fra før. De nye kantene lagres som
       manuelle forslag (manuelt_foreslatt), ikke som godkjent: godkjenningen er prosjekteierens.
    2. Tre funn (uklarhet_hull/hull, oppdagelseskilde manuell) med fast ekstern nøkkel:
       a. Sameloven § 2-12 femte ledd: Sametinget er klageinstans, men kanten mangler.
       b. Taggene i forskrift 2005-06-17-657 § 1 eies av Testkommunen, ikke departementet.
       c. Sameloven § 3-2 første ledd: «Kommunene» og «fylkeskommunene» er ikke tagget.
    3. Etterfølgerfunnene: POST /api/aktorer/etterfolgerkjeder?skriv=true.

    Alt er idempotent. Kantene er idempotente i StrukturkantTjeneste.OpprettAsync (et identisk utsagn gir 200), og funnene er idempotente på
    den eksterne nøkkelen. Scriptet kan derfor kjøres på nytt.

.EXAMPLE
    ./aktorliste-skrivekall.ps1 -BaseUrl http://localhost:5187 -BrukerId <id>
    Tørrkjøring: viser kallene og etterfølgerrapporten uten å skrive.

.EXAMPLE
    ./aktorliste-skrivekall.ps1 -BaseUrl http://localhost:5187 -BrukerId <id> -Skriv
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BaseUrl,
    [Parameter(Mandatory)][string]$BrukerId,
    [switch]$Skriv
)
$ErrorActionPreference = "Stop"
$H = @{ "X-Bruker-Id" = $BrukerId }

$Forskrift = "894b7cc1-5297-4181-ac92-f2d756ccc75d"          # forskrift 2005-06-17-657 (forvaltningsområdet for samiske språk)
$ForskriftEli = "https://lovdata.no/eli/forskrift/2005/06/17/657/nor"
$Sameloven = "https://lovdata.no/eli/lov/1987/06/12/56/nor"
$Forvaltningsomradet = "7057ff4b-bc2e-4d23-af7b-c681a082ea32"
$Sametinget = "e0a41e43-744b-4aa1-8e54-d660c478e959"
$Kdd = "28b7a7a4-b1e7-4a9f-a106-ad2acbad19be"
$Testkommunen = "fad7e5fd-2f18-4990-81c0-c16dc289d9e2"

function Send($metode, $sti, $kropp) {
    $json = $kropp | ConvertTo-Json -Depth 8
    if (-not $Skriv) { Write-Host "[tørrkjøring] $metode $sti"; Write-Host $json; return }
    $svar = Invoke-RestMethod -Method $metode -Uri "$BaseUrl$sti" -Headers $H -ContentType "application/json; charset=utf-8" `
        -Body ([Text.Encoding]::UTF8.GetBytes($json))
    Write-Host "$metode $sti -> $($svar.id)"
}

# 1. Medlemskapene etter § 1 annet ledd.
foreach ($fk in @(
        @{ Id = "86132c42-63a4-432c-a93e-2592412a1ae2"; Navn = "Finnmark fylkeskommune" },
        @{ Id = "774a0183-b131-4741-b088-2768e7cf0c27"; Navn = "Nordland fylkeskommune" },
        @{ Id = "3437ef53-87ce-40c6-beb7-9d19994ef616"; Navn = "Trøndelag fylkeskommune" })) {
    Send POST "/api/strukturkanter" @{
        kategori = "M"; typekode = "medlem_av"; fraVirksomhetId = $fk.Id; tilBegrepId = $Forvaltningsomradet
        hjemmelRettskildeId = $Forskrift; hjemmelEid = "$ForskriftEli/§1/ledd-2"; polaritet = "positiv"; status = "manuelt_foreslatt"
        kommentar = "Forvaltningsområdet for samiske språk består i tillegg av Troms fylkeskommune, Finnmark fylkeskommune, Nordland fylkeskommune og Trøndelag fylkeskommune."
    }
}

# 2. Funnene.
Send POST "/api/funn" @{
    kategori = "uklarhet_hull"; undertype = "hull"; oppdagelsesKilde = "manuell"; funnetI = "Aktørlista: taggeksempel"
    eksternNokkel = "aktorliste-2026-12-18:sameloven-2-12-5-klageinstans"
    tittel = "Sameloven § 2-12 femte ledd: Sametinget er klageinstans, men kanten mangler"
    beskrivelse = "Enkeltvedtak fra styre, råd eller utvalg oppnevnt av Sametinget kan påklages til Sametinget eller en særskilt klagenemnd oppnevnt av Sametinget. Sametinget er tagget i leddet, men ingen K klage-kant har hjemmel i § 2-12. Kanten er ikke laget: motparten («styre, råd eller utvalg oppnevnt av Sametinget») har ingen node, og leddet gir et alternativ (særskilt klagenemnd) som må modelleres som enten–eller. En kant uten motpart regnes som feil (prosjekteierens avgjørelse ved #568)."
    koblinger = @(
        @{ rolle = "gjelder_bestemmelse"; etikett = "Sameloven § 2-12 femte ledd"; rettskildeEli = $Sameloven; eid = "$Sameloven/§2-12/ledd-5" },
        @{ rolle = "berort_aktor"; etikett = "Sametinget"; virksomhetId = $Sametinget })
}
Send POST "/api/funn" @{
    kategori = "uklarhet_hull"; undertype = "hull"; oppdagelsesKilde = "manuell"; funnetI = "Aktørlista: taggeksempel"
    eksternNokkel = "aktorliste-2026-12-18:forskrift-2005-657-taggeier"
    tittel = "Forskrift om forvaltningsområdet for samiske språk § 1: elleve tagger eies av Testkommunen"
    beskrivelse = "I § 1 eies de tre fylkeskommunetaggene i annet ledd (Finnmark, Nordland og Trøndelag fylkeskommune) og de åtte begrepstaggene (forvaltningsområdet, språkutviklings-, språkvitaliserings- og språkstimuleringskommuner) av Testkommunen. De andre taggene i paragrafen eies av Kommunal- og distriktsdepartementet, som er ansvarlig departement for forskriften. En tagg eies av virksomheten til brukeren som lagde den, og eieren kan ikke endres i appen. Taggene må lages på nytt av en bruker i departementet, eller eierskapet flyttes med et eget vedtak."
    koblinger = @(
        @{ rolle = "gjelder_bestemmelse"; etikett = "Forskriften § 1 annet ledd"; rettskildeEli = $ForskriftEli; eid = "$ForskriftEli/§1/ledd-2" },
        @{ rolle = "gjelder_bestemmelse"; etikett = "Forskriften § 1 første ledd"; rettskildeEli = $ForskriftEli; eid = "$ForskriftEli/§1/ledd-1" },
        @{ rolle = "berort_aktor"; etikett = "Testkommunen (eier av taggene)"; virksomhetId = $Testkommunen },
        @{ rolle = "berort_aktor"; etikett = "Kommunal- og distriktsdepartementet (ansvarlig departement)"; virksomhetId = $Kdd })
}
Send POST "/api/funn" @{
    kategori = "uklarhet_hull"; undertype = "hull"; oppdagelsesKilde = "manuell"; funnetI = "Aktørlista: taggeksempel"
    eksternNokkel = "aktorliste-2026-12-18:sameloven-3-2-1-tagger"
    tittel = "Sameloven § 3-2 første ledd: «Kommunene» og «fylkeskommunene» er ikke tagget"
    beskrivelse = "Leddet har en F sorge_for-kant fra klassen «kommune» (eb25cd79-007e-404d-9cd5-c85800b65272, faglig vurdert), men ordene «Kommunene» og «fylkeskommunene» er ikke tagget, så kanten kan ikke vises i teksten. Fylkeskommunene har ingen kant fra leddet."
    koblinger = @(
        @{ rolle = "gjelder_bestemmelse"; etikett = "Sameloven § 3-2 første ledd"; rettskildeEli = $Sameloven; eid = "$Sameloven/§3-2/ledd-1"; quoteExact = "Kommunene" })
}

# 3. Etterfølgerfunnene (tørrkjøring uten -Skriv).
$s = if ($Skriv) { "true" } else { "false" }
$r = Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/aktorer/etterfolgerkjeder?skriv=$s" -Headers $H
Write-Host ("Etterfølgerkjeder: {0} nedlagte, {1} med ansvar, {2} koblet helt, {3} delvis, {4} nye funn, {5} fantes fra før" -f `
        $r.nedlagte, $r.medAnsvar, $r.koblet, $r.delvisKoblet, $r.nye, $r.fantes)
$r.funn | ForEach-Object { Write-Host (" - {0} ({1}): {2} av {3} ikke fulgt" -f $_.navn, $_.status, $_.ikkeFulgt, $_.ansvar) }

Write-Host "Til slutt: ./eksporter-data.ps1 -BaseUrl $BaseUrl -BrukerId $BrukerId -BareAktorliste"

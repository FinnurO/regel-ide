#Requires -Version 7.0
<#
.SYNOPSIS
    Eksporterer katalog- og detaljdata fra en kjørende lokal RegelIde.Api til nettside/data/.

.DESCRIPTION
    Henter data via Invoke-RestMethod og skriver JSON-filer i katalog-/detalj-strukturen som
    nettside/data/README.md dokumenterer. Trygt å kjøre på nytt — hver fil overskrives i sin
    helhet (aldri append), så to kjøringer mot samme API gir samme resultat.

    Scriptet gjør ALDRI skriving mot API-et — kun GET-kall. Det leser fra src/RegelIde.Api, det
    endrer det aldri.

.PARAMETER BaseUrl
    Rot-URL-en til den kjørende RegelIde.Api-instansen. Default matcher "https"-profilen i
    src/RegelIde.Api/Properties/launchSettings.json.

.PARAMETER BrukerId
    X-Bruker-Id-header brukt mot endepunkter som krever en innlogget testbruker (kun
    aktørlista og kjeden i dette scriptet; begrepsregisteret sender den videre). Default er "Kari Jurist" (samme bruker
    SamiskSprakforvaltningSeed kjører som), fra GET /api/brukere i et ferskt dev-miljø.
    Overstyr med en annen bruker-id fra ditt eget miljø om denne ikke finnes.

.EXAMPLE
    ./eksporter-data.ps1
    Eksporterer mot https://localhost:7010 (default).

.EXAMPLE
    ./eksporter-data.ps1 -BaseUrl http://localhost:5187
    Eksporterer mot http-profilen i stedet.
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = "https://localhost:7010",
    [string]$BrukerId = "33c42690-e92c-4b09-b9ff-960963c13240",
    # [Ny, barnehagedemoen PR 5] Bare kjeden (steg 8), uten å skrive de andre filene på nytt.
    [switch]$BareKjeden,
    # [Ny, nettside-oppdatering 2026-12-16] Bare aktørkatalogen (steg 2), uten å skrive de andre filene på nytt. Brukt da katalogen gikk fra 569
    # til 742 aktører etter Forvaltningsdatabasen-rundene (#557, #560) og klassene for helseforetak (#561).
    [switch]$BareVirksomheter,
    # [Ny, oppdraget 2026-12-17 «komplett aktørliste»] Bare aktørlista med lovkoblinger (steg 9, nettside/aktorer/), uten å skrive de andre filene på nytt.
    [switch]$BareAktorliste
)

$ErrorActionPreference = "Stop"

# nettside/data, uansett hvor scriptet kjøres fra
$DataRoot = Join-Path (Split-Path -Parent $PSScriptRoot) "data"

# ---------------------------------------------------------------------------------------------
# Startutvalget for detaljfiler (docs: nettside/data/README.md). Legg til flere id-er her for å
# utvide utvalget — se README.md punkt "Slik legger du til en ny detaljfil".
# ---------------------------------------------------------------------------------------------
$VirksomhetIderForDetalj = @(
    "455d90bf-3b8e-4d75-a735-b6b2768d17fa"  # Karasjok kommune (orgnr 963376030)
)
$GruppeIderForDetalj = @(
    "7057ff4b-bc2e-4d23-af7b-c681a082ea32", # forvaltningsområdet for samiske språk
    "52dcc48d-d228-42d6-8bb1-d9397e29b734", # språkutviklingskommuner
    "ea37d4ce-b7a2-439b-91b0-b79920759ddf", # språkvitaliseringskommuner
    "86eefdfb-3c5f-46e4-80ec-95ea5dc51dd8"  # språkstimuleringskommuner
)

# [Ny, issue #286] Rettskilder å eksportere statistikk for. Til FORSKJELL fra de to listene over
# (som alle er opake databaseGuid-er, kun gyldige mot ÉN bestemt lokal instans) identifiseres
# rettskilder her ved sin ELI — en stabil, offentlig URI som er DEN SAMME uansett hvilken lokal
# instans/import som kjørte (samme dokument har samme ELI overalt). Scriptet slår selv opp gjeldende
# Guid mot den allerede hentede rettskilder-katalogen (steg [1/7] under) — ingen hardkodet Guid å
# holde i synk, og scriptet kjører uendret mot enhver instans som har dokumentet importert.
$RettskilderEliForDetalj = @(
    "https://lovdata.no/eli/lov/1989/06/02/27/nor" # alkoholloven
)

function Get-Api {
    param([string]$Sti, [switch]$MedBrukerHeader)
    $uri = "$BaseUrl$Sti"
    $headers = @{}
    if ($MedBrukerHeader) { $headers["X-Bruker-Id"] = $BrukerId }
    Write-Host "  GET $Sti" -ForegroundColor DarkGray
    Invoke-RestMethod -Uri $uri -Headers $headers -SkipCertificateCheck
}

function Write-JsonFile {
    param([Parameter(Mandatory)]$Data, [Parameter(Mandatory)][string]$RelPath)
    $full = Join-Path $DataRoot $RelPath
    $dir = Split-Path -Parent $full
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $json = $Data | ConvertTo-Json -Depth 20
    # Nettsiden bruker rollen, ikke personnavnet (prosjekteierens avgjørelse 2026-11-23). Begrunnelser i
    # basen skriver «Johanns avgjørelse …»; det byttes her. Funnregisteret er frosset tekst og byttes ikke,
    # men sperren nederst stopper eksporten hvis et navn likevel står igjen.
    if ($RelPath -notlike "funn/*") {
        $json = $json -creplace "Johanns avgjørelse", "Prosjekteierens avgjørelse"
    }
    $json | Set-Content -Path $full -Encoding utf8NoBOM
    Write-Host "  skrev $RelPath" -ForegroundColor Green
}

function Nu {
    [DateTime]::UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
}

Write-Host "Eksporterer fra $BaseUrl ..." -ForegroundColor Cyan

# ---------------------------------------------------------------------------------------------
# 8. [Ny, barnehagedemoen PR 5] Kjeden rettskilde → virksomhet → tjeneste for én lov og én kommune (nettside/kjeden/). Loven og kommunen
#    identifiseres med ELI og organisasjonsnummer, ikke database-id. Lovteksten til hjemlene hentes node for node, og virksomhetene får
#    visningsnavnet (navneformen), ikke registernavnet. Kjøres sist, eller alene med -BareKjeden.
# ---------------------------------------------------------------------------------------------
$KjedeLovEli = "https://lovdata.no/eli/lov/2005/06/17/64/nor"   # barnehageloven
$KjedeOrgnr  = "964965226"                                        # Stavanger kommune
$KjedeFil    = "kjeden/barnehageloven-stavanger.json"

function Export-Kjeden {
    Write-Host "`n[8/8] Kjeden ($KjedeFil)" -ForegroundColor Cyan
    $alleRettskilder = Get-Api "/api/rettskilder"
    $lov = @($alleRettskilder | Where-Object { $_.eli -eq $KjedeLovEli -and $_.entitetsstatus -ne "erstattet" })[0]
    if (-not $lov) { throw "Fant ikke loven $KjedeLovEli i katalogen. Ingen fil er skrevet." }
    $virksomheter = Get-Api "/api/virksomheter"
    $kommune = @($virksomheter | Where-Object { $_.organisasjonsnummer -eq $KjedeOrgnr })
    if ($kommune.Count -ne 1) { throw "Fant $($kommune.Count) virksomheter med organisasjonsnummer $KjedeOrgnr. Ingen fil er skrevet." }
    # [ENDRET, KI-sporet PR 3, prosjekteierens avgjørelser 2026-12-07] Begge sporene: KI-sporet (standard på nettsiden, også maskinelle forslag
    # med målt presisjon) og «Kvalitetssikret» (bare godkjent eller faglig vurdert). Samme kall, to filtre i API-et; ingenting kopieres der.
    $spor = [ordered]@{}
    foreach ($s in "ki", "kvalitetssikret") {
        $spor[$s] = Get-Api "/api/kjeden/$($lov.id)?virksomhet=$($kommune[0].id)&spor=$s"
        if ($spor[$s].spor -ne $s) { throw "API-et svarte med sporet '$($spor[$s].spor)' for spor=$s. Er API-et eldre enn KI-sporet PR 1? Ingen fil er skrevet." }
    }
    $kjede = $spor["ki"]
    # Hvem som opprettet eller endret en kant, er en person i basen og hører ikke hjemme på nettsiden (personnavnsperren under).
    foreach ($k in @($spor["ki"].kanter) + @($spor["kvalitetssikret"].kanter)) {
        foreach ($felt in "opprettetAv", "sistEndretAv", "sistEndretTidspunkt") { $k.PSObject.Properties.Remove($felt) }
    }
    $tekster = [ordered]@{}
    foreach ($h in @($kjede.tjenester | ForEach-Object { $_.hjemler }) + @($kjede.kanter | Where-Object { $_.hjemmelEid } |
            ForEach-Object { [pscustomobject]@{ rettskildeId = $_.hjemmelRettskildeId; eid = $_.hjemmelEid } })) {
        if ($tekster.Contains($h.eid)) { continue }
        $node = Get-Api "/api/rettskilder/$($h.rettskildeId)/noder/oppslag?eid=$([uri]::EscapeDataString($h.eid))"
        $tekster[$h.eid] = $node.tekst
    }
    $navn = [ordered]@{}
    foreach ($v in $virksomheter) { $navn[$v.id] = $v.visningsnavn }
    $aktorIder = @($kjede.kanter | ForEach-Object { $_.fra.id; if ($_.til) { $_.til.id } }) + @($kjede.tjenester.lost | ForEach-Object { if ($_.aktor) { $_.aktor.id } }) + @($kommune[0].id)
    $visningsnavn = [ordered]@{}
    foreach ($id in ($aktorIder | Sort-Object -Unique)) { if ($navn.Contains($id)) { $visningsnavn[$id] = $navn[$id] } }
    Write-JsonFile -RelPath $KjedeFil -Data ([ordered]@{
        "_kilde"       = "GET /api/kjeden/{lov}?virksomhet={kommune}&spor=ki|kvalitetssikret + /api/rettskilder/{id}/noder/oppslag per hjemmel — eksportert $(Nu) fra $BaseUrl"
        "_merk"        = "Barnehagedemoen. Statusene er de som gjaldt ved eksporten: faglig vurdert og forslag er ikke godkjent. Hull er data, ikke feil. spor.ki er KI-sporet (maskinelt laget, ikke kvalitetssikret, med målt presisjon per regel i merker), spor.kvalitetssikret bare det et menneske har godkjent eller vurdert faglig."
        "lov"          = [ordered]@{ "id" = $lov.id; "tittel" = $lov.tittel; "eli" = $lov.eli }
        "kommune"      = [ordered]@{ "id" = $kommune[0].id; "visningsnavn" = $kommune[0].visningsnavn; "organisasjonsnummer" = $KjedeOrgnr }
        "visningsnavn" = $visningsnavn
        "tekster"      = $tekster
        "spor"         = $spor
    })
}

if ($BareKjeden) {
    Export-Kjeden
    $treff = Select-String -Path (Join-Path $DataRoot $KjedeFil) -Pattern "Johann", "Olafsson", "Ólafsson" -SimpleMatch -List
    if ($treff) {
        Remove-Item (Join-Path $DataRoot $KjedeFil)
        throw "Personnavn stod igjen i $KjedeFil, og fila er slettet. Bytt til rollen før publisering."
    }
    Write-Host "`nFerdig (bare kjeden)." -ForegroundColor Cyan
    return
}

# ---------------------------------------------------------------------------------------------
# 9. [Ny, oppdraget 2026-12-17 «komplett aktørliste med alle lovkoblinger»] Aktørlista (nettside/aktorer/, docs/37 §13). Ett kall
#    (GET /api/aktorer/lovkoblinger) gir alle aktørene, klassene og reglene. Fila deles opp: aktorer/register.json (lista, tallene og
#    reglene fra presisjonsregisteret), aktorer/<aktør-id>.json (egne koblinger og klassene med veien) og aktorer/klasser/<klasse-id>.json
#    (koblingene medlemmene arver). En kommune har 200+ arvede koblinger; de står én gang i klassefila, ikke i 357 kommunefiler. Mappa
#    skrives på nytt hver gang, så en aktør som er borte, ikke blir stående. JSON-en skrives kompakt og med æøå som tegn (filstørrelsen).
#    Avviste kanter er ikke med (API-et), og Forvaltningsdatabasen er aldri hjemmel.
# ---------------------------------------------------------------------------------------------
function Export-Aktorliste {
    Write-Host "`n[9/9] Aktørlista med lovkoblinger (aktorer/)" -ForegroundColor Cyan
    Write-Host "  GET /api/aktorer/lovkoblinger" -ForegroundColor DarkGray
    $svar = Invoke-WebRequest -Uri "$BaseUrl/api/aktorer/lovkoblinger" -Headers @{ "X-Bruker-Id" = $BrukerId } -SkipCertificateCheck
    $dok = [System.Text.Json.JsonDocument]::Parse([string]$svar.Content)
    $rot = $dok.RootElement
    $valg = [System.Text.Json.JsonSerializerOptions]::new()
    $valg.Encoder = [System.Text.Encodings.Web.JavaScriptEncoder]::UnsafeRelaxedJsonEscaping
    $tid = Nu
    $mappe = Join-Path $DataRoot "aktorer"
    if (Test-Path $mappe) { Remove-Item $mappe -Recurse -Force }
    New-Item -ItemType Directory -Path (Join-Path $mappe "klasser") -Force | Out-Null
    $utf8 = [System.Text.UTF8Encoding]::new($false)
    function Skriv([string]$RelPath, [string]$Kilde, [string]$Kompakt) {
        # _kilde først, så resten av objektet. Rollen i stedet for personnavnet, som i Write-JsonFile.
        $json = '{"_kilde":' + (ConvertTo-Json $Kilde -Compress) + ',' + $Kompakt.Substring(1)
        # Kommentarene på kantene og merknadene i presisjonsregisteret kan også nevne prosjekteieren med navn («Bekreftet som regel av …»).
        $json = $json -creplace "Johanns avgjørelse", "Prosjekteierens avgjørelse" -creplace "\bJohanns\b", "prosjekteierens" -creplace "\bJohann\b", "prosjekteieren"
        [System.IO.File]::WriteAllText((Join-Path $mappe $RelPath), $json, $utf8)
    }
    function Kompakt($element) { [System.Text.Json.JsonSerializer]::Serialize($element, [System.Text.Json.JsonElement], $valg) }

    $n = 0
    foreach ($a in $rot.GetProperty("aktorer").EnumerateArray()) {
        $id = $a.GetProperty("aktor").GetProperty("id").GetString()
        Skriv "$id.json" "GET /api/aktorer/lovkoblinger (aktorer[], denne aktøren) — eksportert $tid fra $BaseUrl" (Kompakt $a)
        $n++
    }
    $klasser = @()
    foreach ($k in $rot.GetProperty("klasser").EnumerateArray()) {
        $node = $k.GetProperty("klasse")
        $id = $node.GetProperty("id").GetString()
        Skriv "klasser/$id.json" "GET /api/aktorer/lovkoblinger (klasser[], denne klassen eller rollen) — eksportert $tid fra $BaseUrl" (Kompakt $k)
        $klasser += [ordered]@{ "id" = $id; "navn" = $node.GetProperty("navn").GetString(); "nodetype" = $node.GetProperty("nodetype").GetString()
            "aktorer" = $k.GetProperty("aktorer").GetInt32(); "koblinger" = $k.GetProperty("koblinger").GetArrayLength() }
        # [Ny, 2026-12-18 krav 1] Grupper med omtaler i stedet for koblinger, og områdene med aktørene som har ansvar der.
        $o = [System.Text.Json.JsonElement]::new(); if ($k.TryGetProperty("omtaler", [ref]$o)) { $klasser[-1]["omtaler"] = $o.GetArrayLength() }
    }
    $merk = "Hele aktørlista med lovkoblingene: egne kanter med hjemmel i korpus (aktøren er avsender eller motpart) og kantene aktøren arver " +
        "gjennom en klasse eller rolle («via klassen X», i aktorer/klasser/). Også maskinelle forslag (KI-sporet); merke.regelId viser til regler, " +
        "med målt presisjon fra data/fasit/presisjon.json. Avviste og ikke lenger gjeldende kanter er ikke med. Forvaltningsdatabasen er aldri hjemmel. " +
        "[2026-12-18, docs/37 §14] Hver aktørfil har også tilhørigheten gjennom grupper og områder (klasser[] med arver=false for områder), " +
        "eierskap (rettskildene aktøren forvalter: lokal, ansvarlig_departement, fastsatt_av, forvaltning), arvet (koblinger fra nedlagte aktører, " +
        "arvetFra og fordeling), forgjengere og bundne (kanter der «departementet», «tingretten» o.l. er bundet til aktøren, som). kjeder viser " +
        "etterfølgerkjeden for hver nedlagt aktør; det som ikke kunne følges, er funn (monster:aktorliste-etterfolger)."
    $register = '{"_merk":' + (ConvertTo-Json $merk -Compress) + ',"generert":' + (Kompakt $rot.GetProperty("generert")) +
        ',"antall":' + $rot.GetProperty("register").GetArrayLength() + ',"regler":' + (Kompakt $rot.GetProperty("regler")) +
        ',"klasser":' + (ConvertTo-Json @($klasser) -Compress -Depth 5) + ',"kjeder":' + (Kompakt $rot.GetProperty("kjeder")) +
        ',"ukobledeEiere":' + (Kompakt $rot.GetProperty("ukobledeEiere")) + ',"aktorer":' + (Kompakt $rot.GetProperty("register")) + '}'
    Skriv "register.json" "GET /api/aktorer/lovkoblinger (register, regler og klassene) — eksportert $tid fra $BaseUrl" $register
    $dok.Dispose()
    $storrelse = (Get-ChildItem $mappe -Recurse -File | Measure-Object Length -Sum).Sum
    Write-Host ("  skrev aktorer/register.json, {0} aktørfiler og {1} klassefiler ({2:N1} MB)" -f $n, $klasser.Count, ($storrelse / 1MB)) -ForegroundColor Green
}

if ($BareAktorliste) {
    Export-Aktorliste
    $treff = Get-ChildItem -Path (Join-Path $DataRoot "aktorer") -Recurse -Filter *.json |
        Select-String -Pattern "Johann", "Olafsson", "Ólafsson" -SimpleMatch -List
    if ($treff) {
        Remove-Item (Join-Path $DataRoot "aktorer") -Recurse -Force
        throw "Personnavn stod igjen i aktorer/ ($(($treff | ForEach-Object { $_.Path }) -join ', ')), og mappa er slettet. Bytt til rollen før publisering."
    }
    Write-Host "`nFerdig (bare aktørlista)." -ForegroundColor Cyan
    return
}

# [Ny, nettside-oppdatering 2026-12-16] Aktørkatalogen (steg 2) som funksjon, så -BareVirksomheter kan kjøre den alene før steg 1.
function Export-Virksomheter {
    Write-Host "`n[2/7] Virksomheter-katalog" -ForegroundColor Cyan
    $alle = Get-Api "/api/virksomheter"
    # [ENDRET, nettside-oppdatering 2026-12-16] _merk: aktører som bare er maskinelt foreslått, er med (KI-sporet) og har merket med målt presisjon.
    Write-JsonFile -RelPath "virksomheter/katalog.json" -Data ([ordered]@{
        "_kilde"        = "GET /api/virksomheter (hele resultatet, ingen filtrering) — eksportert $(Nu)"
        "_merk"         = "Hele aktørkatalogen, også aktører som bare er maskinelt foreslått (godkjenning maskinelt_foreslatt, KI-sporet). merke.regel.maling er den målte presisjonen fra data/fasit/presisjon.json; null betyr ikke målt. 'aktiv' styrer bare velgerne i appen og betyr ikke at aktøren finnes eller er nedlagt (se livsstatus)."
        "antall"        = $alle.Count
        "virksomheter"  = $alle
    })
    return $alle
}

if ($BareVirksomheter) {
    $null = Export-Virksomheter
    $fil = Join-Path $DataRoot "virksomheter/katalog.json"
    $treff = Select-String -Path $fil -Pattern "Johann", "Olafsson", "Ólafsson" -SimpleMatch -List
    if ($treff) {
        Remove-Item $fil
        throw "Personnavn stod igjen i virksomheter/katalog.json, og fila er slettet. Bytt til rollen før publisering."
    }
    Write-Host "`nFerdig (bare aktørkatalogen)." -ForegroundColor Cyan
    return
}

# ---------------------------------------------------------------------------------------------
# 1. Katalogfiler — hele resultatet, ingen filtrering
# ---------------------------------------------------------------------------------------------
Write-Host "`n[1/7] Rettskilder-katalog" -ForegroundColor Cyan
$rettskilder = Get-Api "/api/rettskilder"
Write-JsonFile -RelPath "rettskilder/katalog.json" -Data ([ordered]@{
    "_kilde"    = "GET /api/rettskilder (hele resultatet, ingen filtrering) — eksportert $(Nu)"
    "_merk"     = "Katalogfil: kun metadata (id, tittel, kildetype, departement, eier). Ingen fulltekst."
    "antall"    = $rettskilder.Count
    "rettskilder" = $rettskilder
})

$virksomheter = Export-Virksomheter

# ---------------------------------------------------------------------------------------------
# 2. Virksomhets-detaljfiler
# ---------------------------------------------------------------------------------------------
Write-Host "`n[3/7] Virksomhets-detaljfiler ($($VirksomhetIderForDetalj.Count) stk)" -ForegroundColor Cyan
foreach ($id in $VirksomhetIderForDetalj) {
    $v = $virksomheter | Where-Object { $_.id -eq $id }
    if (-not $v) {
        Write-Warning "Fant ikke virksomhet $id i katalogen — hopper over detaljfil."
        continue
    }
    $whereUsed = Get-Api "/api/virksomheter/$id/where-used"
    $tildelinger = Get-Api "/api/virksomheter/$id/myndighetstildelinger"
    $navneformer = Get-Api "/api/virksomheter/$id/begrep"
    Write-JsonFile -RelPath "virksomheter/$id.json" -Data ([ordered]@{
        "_kilde"                  = "GET /api/virksomheter/{id}/where-used + /myndighetstildelinger + /begrep for id=$id — eksportert $(Nu)"
        "id"                      = $id
        "navn"                    = $v.navn
        "visningsnavn"            = $v.visningsnavn
        "organisasjonsnummer"     = $v.organisasjonsnummer
        "forvaltningsniva"        = $v.forvaltningsniva
        "whereUsed"               = $whereUsed
        "myndighetstildelinger"   = $tildelinger
        "navneformer"             = $navneformer
    })
}

# ---------------------------------------------------------------------------------------------
# 3. Gruppe-register + detaljfiler
# ---------------------------------------------------------------------------------------------
Write-Host "`n[4/7] Gruppebegrep-register + detaljfiler ($($GruppeIderForDetalj.Count) stk)" -ForegroundColor Cyan
$alleGrupper = Get-Api "/api/gruppebegrep"
Write-JsonFile -RelPath "grupper/register.json" -Data ([ordered]@{
    "_kilde"        = "GET /api/gruppebegrep (hele resultatet) — eksportert $(Nu)"
    "_merk"         = "Støtteregister for navnoppslag på grupper-/koblinger-sidene (id -> term/hjemmel)."
    "antall"        = $alleGrupper.Count
    "gruppebegrep"  = $alleGrupper
})

foreach ($id in $GruppeIderForDetalj) {
    $g = $alleGrupper | Where-Object { $_.id -eq $id }
    if (-not $g) {
        Write-Warning "Fant ikke gruppebegrep $id i registeret — hopper over detaljfil."
        continue
    }
    $medlemsgrupper = Get-Api "/api/gruppebegrep/$id/medlemsgrupper"
    $overordnede = Get-Api "/api/gruppebegrep/$id/overordnede-grupper"
    $tildelinger = Get-Api "/api/gruppebegrep/$id/tildelinger"
    Write-JsonFile -RelPath "grupper/$id.json" -Data ([ordered]@{
        "_kilde"            = "GET /api/gruppebegrep/{id}/medlemsgrupper + /overordnede-grupper + /tildelinger for id=$id — eksportert $(Nu)"
        "id"                = $id
        "term"              = $g.term
        "status"            = $g.status
        "lovkildeId"        = $g.lovkildeId
        "lovreferanseEid"   = $g.lovreferanseEid
        "medlemsgrupper"    = $medlemsgrupper
        "overordnedeGrupper" = $overordnede
        "tildelinger"       = $tildelinger
    })
}

# ---------------------------------------------------------------------------------------------
# 4. Begrepsregisteret
# [ENDRET, begrepsregisteret på nettsiden, 2026-12-24] Hele registeret, også utkastene fra definisjonsbestemmelsene, eksporteres nå med
# nettside/tools/eksporter-begrepsregister.py (GET /api/begreper/register og /register/tagget-i): én oversikt og én fil per eier. Steget
# kaller det scriptet, så oversikt.json aldri skrives i det gamle formatet. Detaljfilene per begrep-id er borte; siden leser eierfilene.
# ---------------------------------------------------------------------------------------------
Write-Host "`n[5/7] Begrepsregisteret (eksporter-begrepsregister.py)" -ForegroundColor Cyan
$begrepArgs = @("-I", (Join-Path $PSScriptRoot "eksporter-begrepsregister.py"), "--api", $BaseUrl)
if ($BrukerId) { $begrepArgs += @("--bruker-id", $BrukerId) }
& python @begrepArgs
if ($LASTEXITCODE -ne 0) { throw "eksporter-begrepsregister.py feilet (exit $LASTEXITCODE)" }

# ---------------------------------------------------------------------------------------------
# 5. Rettskilde-statistikk-detaljfiler (issue #286) — «Denne loven forvaltes av X virksomheter,
#    har Y begrep, har Z tjenester». Kun DATA-en her, ingen visningsside (dekkes av en egen sak, se
#    issue #286 sin "Ikke i denne saken"-seksjon).
# ---------------------------------------------------------------------------------------------
Write-Host "`n[6/7] Rettskilde-statistikk-detaljfiler ($($RettskilderEliForDetalj.Count) stk)" -ForegroundColor Cyan
foreach ($eli in $RettskilderEliForDetalj) {
    $r = $rettskilder | Where-Object { $_.eli -eq $eli }
    if (-not $r) {
        Write-Warning "Fant ikke rettskilde med ELI '$eli' i katalogen — hopper over statistikk-detaljfil."
        continue
    }
    $statistikk = Get-Api "/api/rettskilder/$($r.id)/statistikk"
    Write-JsonFile -RelPath "rettskilder/$($r.id).json" -Data ([ordered]@{
        "_kilde"           = "GET /api/rettskilder/{id}/statistikk for id=$($r.id) (eli=$eli) — eksportert $(Nu)"
        "_merk"            = "Presis telledefinisjon (antallVirksomheter/antallBegrep/antallTjenester): se RettskildeRepository.StatistikkAsync sin doc-kommentar i src/RegelIde.Api, gjengitt i PR-beskrivelsen for issue #286."
        "id"               = $r.id
        "tittel"           = $r.tittel
        "eli"              = $r.eli
        "statistikk"       = $statistikk
    })
}

# ---------------------------------------------------------------------------------------------
# 6. [Ny, issue #429] Funn til vurdering — BARE funn som er godkjent for publisering, og bare det frosne
#    øyeblikksbildet (GET /api/funn/publiserbare filtrerer på serveren). Scriptet stopper i stedet for å
#    skrive en fil hvis serveren holdt noe tilbake (hashen stemte ikke) eller et funn mangler godkjent-dato:
#    ingenting skal publiseres som ikke er godkjent (#429 AK3). Den siste sperren er PR-en: nettsiden endres
#    først når en PR med denne fila flettes til master (deploy-nettside.yml).
# ---------------------------------------------------------------------------------------------
Write-Host "`n[7/7] Funn til vurdering (bare godkjente)" -ForegroundColor Cyan
$publiserbare = Get-Api "/api/funn/publiserbare"
if (@($publiserbare.holdtTilbake).Count -gt 0) {
    throw "Serveren holdt tilbake funn med feil hash: $(@($publiserbare.holdtTilbake) -join ', '). Ingen fil er skrevet."
}
foreach ($f in @($publiserbare.funn)) {
    if (-not $f.godkjentDato -or -not $f.id) { throw "Et funn i eksporten mangler id eller godkjentDato. Ingen fil er skrevet." }
}
Write-JsonFile -RelPath "funn/register.json" -Data ([ordered]@{
    "_kilde" = "GET /api/funn/publiserbare (bare funn godkjent for publisering, frosset innhold) — eksportert $(Nu)"
    "_merk"  = "Funn til vurdering (#429). Teksten er den som ble godkjent, uendret. Ingen personnavn."
    "antall" = @($publiserbare.funn).Count
    "funn"   = @($publiserbare.funn)
})

Export-Kjeden
Export-Aktorliste

# ---------------------------------------------------------------------------------------------
# [Ny, kommunale mastertjenester 2026-12-24, docs/41] Kommunenes tjenester (kommunetjenester/). Leser bare filer i repoet
# (data/fasit/tjenester/kommune-mastere.json, kommunenes skjema i forarbeidet og avvik/lokale-regler-oversikt.json), ikke API-et.
# ---------------------------------------------------------------------------------------------
Write-Host "`n[Kommunetjenester] eksporter-kommunetjenester.py" -ForegroundColor Cyan
& python -I (Join-Path $PSScriptRoot "eksporter-kommunetjenester.py")
if ($LASTEXITCODE -ne 0) { throw "eksporter-kommunetjenester.py feilet (exit $LASTEXITCODE)" }

# ---------------------------------------------------------------------------------------------
# [Ny, byggesaken 2026-12-25, docs/42] Fylkeskommunenes og statsforvalternes tjenester (gruppetjenester/). Leser bare filer i repoet
# (data/fasit/tjenester/<nivå>-mastere.json, fsm-mastere/skjema-<nivå>.json og maling.json), ikke API-et.
# ---------------------------------------------------------------------------------------------
Write-Host "`n[Gruppetjenester] eksporter-gruppetjenester.py" -ForegroundColor Cyan
& python -I (Join-Path $PSScriptRoot "eksporter-gruppetjenester.py")
if ($LASTEXITCODE -ne 0) { throw "eksporter-gruppetjenester.py feilet (exit $LASTEXITCODE)" }

# Personnavnsperre: ingen fil under nettside/data skal inneholde prosjekteierens navn.
$navnetreff = Get-ChildItem -Path $DataRoot -Recurse -Filter *.json |
    Select-String -Pattern "Johann", "Olafsson", "Ólafsson" -SimpleMatch -List
if ($navnetreff) {
    throw "Personnavn står igjen i eksporten: $(($navnetreff | ForEach-Object { $_.Path }) -join ', '). Bytt til rollen før publisering."
}

Write-Host "`nFerdig. Alle filer skrevet under $DataRoot" -ForegroundColor Cyan
Write-Host "Husk: sjekk gjennom nettside/data/README.md sin personvern-seksjon etter en eksport av NYE id-er." -ForegroundColor Yellow

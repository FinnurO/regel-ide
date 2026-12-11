using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Formatet i <c>data/fasit/tjenester/&lt;lov&gt;.json</c> — se feltet «format» i fila.</summary>
public sealed record TjenestefasitFil(
    [property: JsonPropertyName("rettskilde")] string Rettskilde,
    [property: JsonPropertyName("eli")] string Eli,
    [property: JsonPropertyName("kilder")] Dictionary<string, string> Kilder,
    [property: JsonPropertyName("tjenester")] IReadOnlyList<TjenestefasitRad> Tjenester,
    // [Ny, pilot sykt barn] Metadata for den åpne katalogen (docs/38 §5). Bare eksporten leser den.
    [property: JsonPropertyName("katalog")] TjenestefasitKatalog? Katalog = null);

/// <summary>[Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Katalogens tittel og beskrivelse, og livshendelsene tjenestene viser
/// til, med typer i Digdirs vokabular (https://data.norge.no/vocabulary/life-event-type).</summary>
public sealed record TjenestefasitKatalog(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("tittel")] string Tittel,
    [property: JsonPropertyName("beskrivelse")] string Beskrivelse,
    [property: JsonPropertyName("livshendelser")] IReadOnlyList<TjenestefasitLivshendelse> Livshendelser);

public sealed record TjenestefasitLivshendelse(
    [property: JsonPropertyName("navn")] string Navn,
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("beskrivelse")] string Beskrivelse,
    [property: JsonPropertyName("typer")] IReadOnlyList<string> Typer,
    [property: JsonPropertyName("merknad")] string? Merknad);

public sealed record TjenestefasitRad(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("tittel")] string Tittel,
    [property: JsonPropertyName("gruppe")] string? Gruppe,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("gjelder_forvaltningsniva")] string? GjelderForvaltningsniva,
    [property: JsonPropertyName("eier")] string? Eier,
    [property: JsonPropertyName("beskrivelse")] string? Beskrivelse,
    [property: JsonPropertyName("malgruppe")] IReadOnlyList<string>? Malgruppe,
    [property: JsonPropertyName("hjemler")] IReadOnlyList<TjenestefasitHjemmel> Hjemler,
    [property: JsonPropertyName("premisser")] IReadOnlyList<TjenestefasitPremiss> Premisser,
    [property: JsonPropertyName("kjente_hull")] IReadOnlyList<string>? KjenteHull,
    // [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Valgfrie felt; barnehageloven.json har dem ikke (docs/38 §3).
    [property: JsonPropertyName("vilkar")] IReadOnlyList<TjenestefasitVilkar>? Vilkar = null,
    [property: JsonPropertyName("handlinger")] IReadOnlyList<TjenestefasitHandling>? Handlinger = null,
    [property: JsonPropertyName("livshendelser")] IReadOnlyList<string>? Livshendelser = null,
    [property: JsonPropertyName("resultat")] TjenestefasitResultat? Resultat = null,
    [property: JsonPropertyName("kontaktpunkt")] string? Kontaktpunkt = null,
    [property: JsonPropertyName("sektor")] string? Sektor = null);

/// <summary>[Ny, pilot sykt barn] Et vilkår for rettigheten, med hjemmel. Skrives til tabellen vilkar på tjenesten (docs/38 §3).</summary>
public sealed record TjenestefasitVilkar(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("tittel")] string Tittel,
    [property: JsonPropertyName("beskrivelse")] string? Beskrivelse,
    [property: JsonPropertyName("vilkarstype")] string Vilkarstype,
    [property: JsonPropertyName("vurderingstype")] string Vurderingstype,
    [property: JsonPropertyName("hjemler")] IReadOnlyList<TjenestefasitHjemmel> Hjemler);

/// <summary>[Ny, pilot sykt barn] Hvordan man søker eller klager: en handling på tjenesten med kanal eller lenke.</summary>
public sealed record TjenestefasitHandling(
    [property: JsonPropertyName("navn")] string Navn,
    [property: JsonPropertyName("handlingstype")] string Handlingstype,
    [property: JsonPropertyName("utfort_av")] string? UtfortAv,
    [property: JsonPropertyName("kanaler")] IReadOnlyList<TjenestefasitKanal>? Kanaler,
    [property: JsonPropertyName("hjemler")] IReadOnlyList<TjenestefasitHjemmel>? Hjemler);

public sealed record TjenestefasitKanal([property: JsonPropertyName("kanal")] string Kanal, [property: JsonPropertyName("adresse")] string? Adresse);

/// <summary>[Ny, pilot sykt barn] Resultatet tjenesten gir. <see cref="Type"/> er et begrep i Digdirs service-output-type.</summary>
public sealed record TjenestefasitResultat([property: JsonPropertyName("tittel")] string Tittel, [property: JsonPropertyName("type")] string? Type);

public sealed record TjenestefasitHjemmel([property: JsonPropertyName("kilde")] string Kilde, [property: JsonPropertyName("eid")] string Eid);

public sealed record TjenestefasitPremiss(
    [property: JsonPropertyName("rolle")] string Rolle,
    [property: JsonPropertyName("kant")] TjenestefasitKant Kant,
    [property: JsonPropertyName("ny")] TjenestefasitNyKant? Ny);

/// <summary>Nøkkelen til en strukturkant. <see cref="Til"/> er ikke en del av nøkkelen når den er utelatt i fila (<see cref="TilOppgitt"/>).</summary>
public sealed record TjenestefasitKant(
    [property: JsonPropertyName("kilde")] string Kilde,
    [property: JsonPropertyName("eid")] string Eid,
    [property: JsonPropertyName("kategori")] string Kategori,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("fra")] string Fra,
    [property: JsonPropertyName("til")] string? Til)
{
    [JsonIgnore] public bool TilOppgitt { get; init; }
}

public sealed record TjenestefasitNyKant(
    [property: JsonPropertyName("objekt")] string? Objekt,
    [property: JsonPropertyName("modalitet")] string? Modalitet,
    [property: JsonPropertyName("kunnskapsstatus")] string? Kunnskapsstatus,
    [property: JsonPropertyName("begrunnelse")] string? Begrunnelse,
    [property: JsonPropertyName("tolkningsargumenter")] IReadOnlyList<string>? Tolkningsargumenter,
    // [Ny, pilot sykt barn] Bare K oppnevning/overproving/avsetting/vedtak, for eksempel «anke» (docs/33 §4.3).
    [property: JsonPropertyName("undertype")] string? Undertype = null);

/// <summary>Hva importen gjorde (eller ville gjort, ved tørrkjøring) med én tjeneste.</summary>
public sealed record TjenestefasitRadRapport(
    string Id, string Tittel, string Utfall, int Hjemler, int PremisserKoblet, int NyeKanter, IReadOnlyList<string> Hull,
    int Vilkar = 0, int Handlinger = 0); // [Ny, pilot sykt barn]

public sealed record TjenestefasitRapport(string Fil, bool Torrkjoring, IReadOnlyList<TjenestefasitRadRapport> Tjenester)
{
    public int Opprettet => Tjenester.Count(t => t.Utfall == "opprettet");
    public int Oppdatert => Tjenester.Count(t => t.Utfall == "oppdatert");
    public int IkkeImportert => Tjenester.Count(t => t.Utfall == "ikke_importert");
    public int NyeKanter => Tjenester.Sum(t => t.NyeKanter); // [Ny, pilot sykt barn] «andre kjøring gir 0»
}

/// <summary>
/// [Ny, barnehagedemoen PR 3, Johanns avgjørelser 2026-12-02] Importerer tjenestelista for en lov fra <c>data/fasit/tjenester/</c> som
/// mastertjenester (eller som en instans når én navngitt aktør yter tjenesten). Den eneste veien som skriver en mastertjeneste (docs/17 §12).
/// <list type="bullet">
/// <item>Alt skrives som <c>faglig_vurdert</c> med oppdagelseskilden <c>fasit:tjenester/&lt;fil&gt;:&lt;id&gt;</c>, aldri som godkjent
/// (fasiten er ikke uavhengig kontrollert, docs/profil/03 §10). Et menneske godkjenner i appen.</item>
/// <item>Idempotent på oppdagelseskilden: en ny kjøring oppdaterer feltene, hjemlene og premissene til det fila sier. En tjeneste et menneske
/// har godkjent eller avvist, får beholde godkjenningen.</item>
/// <item>Ingen gjetting (CLAUDE.md §8): en hjemmel som ikke finnes som node, en aktør som ikke finnes og en flertydig kant blir hull i
/// rapporten og i <see cref="TjenesteEntitet.KjenteHull"/>, ikke et nærmeste treff. Aktører opprettes aldri her; det gjøres i aktørkøen, og
/// importen kjøres på nytt etterpå.</item>
/// </list>
/// </summary>
public sealed class TjenestefasitImport(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    public const string Mappe = "tjenester";

    private static readonly JsonSerializerOptions Valg = new() { PropertyNameCaseInsensitive = true };

    /// <summary>Leser fila. <see cref="TjenestefasitKant.TilOppgitt"/> settes fra rå-JSON, fordi «til: null» og en utelatt «til» betyr ulikt.</summary>
    public static TjenestefasitFil Les(string sti)
    {
        var tekst = File.ReadAllText(sti);
        var fil = JsonSerializer.Deserialize<TjenestefasitFil>(tekst, Valg) ?? throw new InvalidOperationException($"{sti} er tom.");
        using var dok = JsonDocument.Parse(tekst);
        var tjenester = dok.RootElement.GetProperty("tjenester").EnumerateArray().ToList();
        var rader = fil.Tjenester.Select((t, i) =>
        {
            var premisser = tjenester[i].GetProperty("premisser").EnumerateArray().ToList();
            return t with
            {
                Premisser = t.Premisser.Select((p, j) =>
                    p with { Kant = p.Kant with { TilOppgitt = premisser[j].GetProperty("kant").TryGetProperty("til", out _) } }).ToList(),
            };
        }).ToList();
        return fil with { Tjenester = rader };
    }

    public async Task<TjenestefasitRapport> ImporterAsync(string filnavn, TjenestefasitFil fil, bool torrkjoring, string brukernavn,
        CancellationToken ct = default)
    {
        var rapporter = new List<TjenestefasitRadRapport>();
        foreach (var rad in fil.Tjenester)
        {
            rapporter.Add(await ImporterRadAsync(filnavn, fil, rad, torrkjoring, brukernavn, ct));
        }
        if (!torrkjoring) await db.SaveChangesAsync(ct);
        return new TjenestefasitRapport(filnavn, torrkjoring, rapporter);
    }

    private async Task<TjenestefasitRadRapport> ImporterRadAsync(string filnavn, TjenestefasitFil fil, TjenestefasitRad rad, bool torrkjoring,
        string brukernavn, CancellationToken ct)
    {
        var kilde = $"fasit:{Mappe}/{filnavn}:{rad.Id}";
        var hull = new List<string>(rad.KjenteHull ?? []);

        // Nivå eller eier.
        Guid? eierId = null;
        if (rad.Eier is { } orgnr)
        {
            eierId = await db.Virksomheter.Where(v => v.Organisasjonsnummer == orgnr).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
            if (eierId is null)
            {
                return new TjenestefasitRadRapport(rad.Id, rad.Tittel, "ikke_importert", 0, 0, 0,
                    [.. hull, $"Eieren (organisasjonsnummer {orgnr}) finnes ikke i virksomhetskatalogen. Tjenesten importeres når aktøren er opprettet."]);
            }
        }
        else if (rad.GjelderForvaltningsniva is null || !await Forvaltningsnivaer.ErGyldigAsync(db, rad.GjelderForvaltningsniva, ct))
        {
            return new TjenestefasitRadRapport(rad.Id, rad.Tittel, "ikke_importert", 0, 0, 0,
                [.. hull, $"«{rad.GjelderForvaltningsniva}» er ikke en kode i {Forvaltningsnivaer.KodelisteKode}."]);
        }

        // Hjemlene.
        var hjemler = new List<(Guid RettskildeId, string Eid)>();
        foreach (var h in rad.Hjemler)
        {
            var node = await NodeAsync(fil, h.Kilde, h.Eid, ct);
            if (node is null) hull.Add($"Hjemmelen {h.Kilde} {h.Eid} finnes ikke som node i korpuset.");
            else hjemler.Add(node.Value);
        }

        // Premissene.
        var premisser = new List<(string Rolle, Guid KantId)>();
        var nyeKanter = 0;
        foreach (var p in rad.Premisser)
        {
            var (kantId, ny, feil) = await PremissAsync(fil, filnavn, rad, p, torrkjoring, brukernavn, ct);
            if (feil is not null) hull.Add(feil);
            if (kantId is { } id) premisser.Add((p.Rolle, id));
            if (ny) nyeKanter++;
        }

        // [Ny, pilot sykt barn] Vilkårenes og handlingenes hjemler slås opp på samme måte som tjenestens: en node som ikke finnes, blir hull
        // og tas ikke med (ingen gjetting). Et vilkår uten noen gyldig hjemmel skrives likevel, med hullet synlig.
        var vilkar = new List<(TjenestefasitVilkar Rad, List<JuridiskGrunnlagInput> Grunnlag)>();
        foreach (var v in rad.Vilkar ?? [])
        {
            if (!GyldigeVilkarstyper.Contains(v.Vilkarstype) || !GyldigeVurderingstyper.Contains(v.Vurderingstype))
            {
                hull.Add($"Vilkår {v.Id}: ugyldig vilkarstype «{v.Vilkarstype}» eller vurderingstype «{v.Vurderingstype}». Ikke importert.");
                continue;
            }
            var grunnlag = new List<JuridiskGrunnlagInput>();
            foreach (var h in v.Hjemler)
            {
                var node = await NodeAsync(fil, h.Kilde, h.Eid, ct);
                if (node is null) hull.Add($"Vilkår {v.Id}: hjemmelen {h.Kilde} {h.Eid} finnes ikke som node i korpuset.");
                else grunnlag.Add(new JuridiskGrunnlagInput(fil.Kilder[h.Kilde], node.Value.Eid));
            }
            vilkar.Add((v, grunnlag));
        }
        var handlinger = new List<(TjenestefasitHandling Rad, List<(Guid RettskildeId, string Eid)> Hjemler)>();
        foreach (var h in rad.Handlinger ?? [])
        {
            if (!HandlingregisterTjeneste.GyldigeHandlingstyper.Contains(h.Handlingstype))
            {
                hull.Add($"Handling «{h.Navn}»: ukjent handlingstype «{h.Handlingstype}». Ikke importert.");
                continue;
            }
            var hjemlerForHandling = new List<(Guid, string)>();
            foreach (var x in h.Hjemler ?? [])
            {
                var node = await NodeAsync(fil, x.Kilde, x.Eid, ct);
                if (node is null) hull.Add($"Handling «{h.Navn}»: hjemmelen {x.Kilde} {x.Eid} finnes ikke som node i korpuset.");
                else hjemlerForHandling.Add(node.Value);
            }
            handlinger.Add((h, hjemlerForHandling));
        }

        var tjeneste = await db.Tjenester.FirstOrDefaultAsync(t => t.OppdagelsesKilde == kilde && t.Entitetsstatus == "gjeldende", ct);
        var utfall = tjeneste is null ? "opprettet" : "oppdatert";
        if (!torrkjoring)
        {
            if (tjeneste is null)
            {
                tjeneste = new TjenesteEntitet
                {
                    Id = Guid.NewGuid(), Tittel = rad.Tittel, Status = "utkast", OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
                    OppdagelsesKilde = kilde, Godkjenning = "faglig_vurdert", Kanaler = [], Sprak = ["nb"],
                };
                db.Tjenester.Add(tjeneste);
            }
            tjeneste.Tjenestenivaa = eierId is null ? Tjenestenivaer.Master : Tjenestenivaer.Instans;
            tjeneste.VirksomhetId = eierId;
            tjeneste.GjelderForvaltningsniva = eierId is null ? rad.GjelderForvaltningsniva : null;
            tjeneste.Tittel = rad.Tittel;
            tjeneste.Beskrivelse = rad.Beskrivelse;
            tjeneste.Type = rad.Type;
            tjeneste.Tjenesteomrade = rad.Gruppe;
            tjeneste.Malgruppe = rad.Malgruppe?.ToList() ?? [];
            // [Ny, pilot sykt barn] Feltene fasiten ikke har, settes ikke til null: barnehageloven.json skal ikke tømme dem.
            if (rad.Livshendelser is not null) tjeneste.Livshendelser = rad.Livshendelser.ToList();
            if (rad.Resultat is not null) tjeneste.Output = rad.Resultat.Tittel;
            if (rad.Kontaktpunkt is not null) tjeneste.Kontaktpunkt = rad.Kontaktpunkt;
            if (rad.Handlinger is not null)
            {
                tjeneste.Kanaler = rad.Handlinger.SelectMany(h => h.Kanaler ?? []).Select(k => k.Adresse ?? k.Kanal).Distinct().ToList();
            }
            tjeneste.KjenteHull = hull;
            // Et menneskes godkjenning eller avvisning står; ellers er raden faglig vurdert.
            if (tjeneste.Godkjenning is not ("godkjent" or "avvist")) tjeneste.Godkjenning = "faglig_vurdert";
            tjeneste.SistEndretAv = brukernavn;
            tjeneste.SistEndretTidspunkt = DateTimeOffset.UtcNow;

            var gamleRef = await db.TjenesteRegelverksreferanser.Where(r => r.TjenesteId == tjeneste.Id && r.Felt == null).ToListAsync(ct);
            db.TjenesteRegelverksreferanser.RemoveRange(gamleRef.Where(r => !hjemler.Contains((r.TilRettskildeId, r.TilEid))));
            foreach (var h in hjemler.Distinct().Where(h => !gamleRef.Any(r => r.TilRettskildeId == h.RettskildeId && r.TilEid == h.Eid)))
            {
                db.TjenesteRegelverksreferanser.Add(new TjenesteRegelverksreferanseEntitet
                {
                    Id = Guid.NewGuid(), TjenesteId = tjeneste.Id, TilRettskildeId = h.RettskildeId, TilEid = h.Eid,
                });
            }
            var gamlePremisser = await db.TjenestePremisser.Where(x => x.TjenesteId == tjeneste.Id).ToListAsync(ct);
            db.TjenestePremisser.RemoveRange(gamlePremisser);
            var i = 0;
            foreach (var (rolle, kantId) in premisser.Distinct())
            {
                db.TjenestePremisser.Add(new TjenestePremissEntitet
                {
                    Id = Guid.NewGuid(), TjenesteId = tjeneste.Id, StrukturkantId = kantId, Rolle = rolle, Rekkefolge = i++,
                    OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
                });
            }
            if (rad.Vilkar is not null) await SkrivVilkarAsync(kilde, tjeneste, vilkar, brukernavn, ct);
            if (rad.Handlinger is not null) await SkrivHandlingerAsync(tjeneste, handlinger, brukernavn, ct);
            db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", tjeneste.Id, tjeneste.VirksomhetId, $"fasitimport ({utfall})", brukernavn));
            await db.SaveChangesAsync(ct);
        }
        return new TjenestefasitRadRapport(rad.Id, rad.Tittel, utfall, hjemler.Count, premisser.Count, nyeKanter, hull, vilkar.Count, handlinger.Count);
    }

    private static readonly string[] GyldigeVilkarstyper = ["formell", "materiell"];
    private static readonly string[] GyldigeVurderingstyper = ["regelbasert", "skjonnsbasert", "hybrid"];

    /// <summary>
    /// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Vilkårene skrives på tjenesten med eierløs rad (samlenivå) og
    /// oppdagelseskilden <c>&lt;tjenestens kilde&gt;:&lt;vilkår-id&gt;</c>. Idempotent på kilden. Et vilkår som er tatt ut av fila, settes til
    /// historisk (aldri hard sletting: et vilkårstre eller en tagg kan peke på det). Status «utkast» som andre vilkår; godkjenningen bærer
    /// tjenesten (Godkjenning) og presisjonsregisteret.
    /// </summary>
    private async Task SkrivVilkarAsync(string kilde, TjenesteEntitet tjeneste,
        List<(TjenestefasitVilkar Rad, List<JuridiskGrunnlagInput> Grunnlag)> vilkar, string brukernavn, CancellationToken ct)
    {
        var prefiks = kilde + ":";
        var gamle = await db.Vilkar.Where(v => v.OppdagelsesKilde != null && v.OppdagelsesKilde.StartsWith(prefiks) && v.Entitetsstatus == "gjeldende")
            .ToListAsync(ct);
        var nokler = vilkar.Select(v => prefiks + v.Rad.Id).ToHashSet();
        foreach (var g in gamle.Where(g => !nokler.Contains(g.OppdagelsesKilde!)))
        {
            g.Entitetsstatus = "historisk";
            g.SistEndretAv = brukernavn;
            g.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        }
        foreach (var (v, grunnlag) in vilkar)
        {
            var nokkel = prefiks + v.Id;
            var rad = gamle.FirstOrDefault(g => g.OppdagelsesKilde == nokkel);
            if (rad is null)
            {
                rad = new VilkarEntitet
                {
                    Id = Guid.NewGuid(), VirksomhetId = tjeneste.VirksomhetId, OppdagelsesKilde = nokkel, Tittel = v.Tittel,
                    Vilkarstype = v.Vilkarstype, Vurderingstype = v.Vurderingstype, Status = "utkast", OpprettetAv = brukernavn,
                    OpprettetTidspunkt = DateTimeOffset.UtcNow,
                };
                db.Vilkar.Add(rad);
            }
            var json = JsonSerializer.Serialize(grunnlag, JsonSerialiseringHjelper.Innstillinger);
            if (rad.TjenesteId == tjeneste.Id && rad.Tittel == v.Tittel && rad.Beskrivelse == v.Beskrivelse && rad.Vilkarstype == v.Vilkarstype
                && rad.Vurderingstype == v.Vurderingstype && rad.JuridiskGrunnlagJson == json) continue;
            rad.TjenesteId = tjeneste.Id;
            rad.VirksomhetId = tjeneste.VirksomhetId;
            rad.Tittel = v.Tittel;
            rad.Beskrivelse = v.Beskrivelse;
            rad.Vilkarstype = v.Vilkarstype;
            rad.Vurderingstype = v.Vurderingstype;
            rad.JuridiskGrunnlagJson = json;
            rad.SistEndretAv = brukernavn;
            rad.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        }
    }

    /// <summary>
    /// [Ny, pilot sykt barn] Handlingene (søke, klage) på tjenesten. En master skrives bare av fasitimporten (docs/17 §12), så importen eier
    /// alle handlingene tjenesten selv eier, og matcher dem på navn. En handling som er tatt ut av fila, settes til historisk. Hjemlene
    /// skrives som regelverksreferanser på handlingen.
    /// </summary>
    private async Task SkrivHandlingerAsync(TjenesteEntitet tjeneste,
        List<(TjenestefasitHandling Rad, List<(Guid RettskildeId, string Eid)> Hjemler)> handlinger, string brukernavn, CancellationToken ct)
    {
        var gamle = await db.Handlinger.Where(h => h.TjenesteId == tjeneste.Id && h.EksternKildeId == null && h.Entitetsstatus == "gjeldende")
            .ToListAsync(ct);
        var navn = handlinger.Select(h => h.Rad.Navn).ToHashSet();
        foreach (var g in gamle.Where(g => !navn.Contains(g.Navn)))
        {
            g.Entitetsstatus = "historisk";
            g.SistEndretAv = brukernavn;
            g.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        }
        foreach (var (h, hjemler) in handlinger)
        {
            var rad = gamle.FirstOrDefault(g => g.Navn == h.Navn);
            if (rad is null)
            {
                rad = new HandlingEntitet
                {
                    Id = Guid.NewGuid(), TjenesteId = tjeneste.Id, Navn = h.Navn, Handlingstype = h.Handlingstype, Status = "utkast",
                    OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
                };
                db.Handlinger.Add(rad);
            }
            var kanaler = JsonSerializer.Serialize((h.Kanaler ?? []).Select(k => new HandlingKanalInput(k.Kanal, k.Adresse)).ToList(),
                JsonSerialiseringHjelper.Innstillinger);
            if (rad.Handlingstype != h.Handlingstype || rad.UtfortAv != h.UtfortAv || rad.KanalerJson != kanaler)
            {
                rad.Handlingstype = h.Handlingstype;
                rad.UtfortAv = h.UtfortAv;
                rad.KanalerJson = kanaler;
                rad.SistEndretAv = brukernavn;
                rad.SistEndretTidspunkt = DateTimeOffset.UtcNow;
            }
            var gamleRef = await db.HandlingRegelverksreferanser.Where(r => r.HandlingId == rad.Id).ToListAsync(ct);
            db.HandlingRegelverksreferanser.RemoveRange(gamleRef.Where(r => !hjemler.Contains((r.TilRettskildeId, r.TilEid))));
            foreach (var (rettskildeId, eid) in hjemler.Distinct().Where(x => !gamleRef.Any(r => r.TilRettskildeId == x.RettskildeId && r.TilEid == x.Eid)))
            {
                db.HandlingRegelverksreferanser.Add(new HandlingRegelverksreferanseEntitet
                {
                    Id = Guid.NewGuid(), HandlingId = rad.Id, TilRettskildeId = rettskildeId, TilEid = eid,
                });
            }
        }
    }

    private async Task<(Guid RettskildeId, string Eid)?> NodeAsync(TjenestefasitFil fil, string kildeNokkel, string eid, CancellationToken ct)
    {
        if (!fil.Kilder.TryGetValue(kildeNokkel, out var eli)) return null;
        var rettskildeId = await db.Rettskilder.Where(r => r.Eli == eli && r.Entitetsstatus == "gjeldende").Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
        if (rettskildeId is null) return null;
        var fullEid = $"{eli}/{eid}";
        var finnes = await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == rettskildeId && n.Eid == fullEid && n.Entitetsstatus == "gjeldende", ct);
        return finnes ? (rettskildeId.Value, fullEid) : null;
    }

    /// <summary>Slår opp en node i nøkkelen: <c>klasse:&lt;term&gt;</c>, <c>rolle:&lt;term&gt;</c> eller <c>virksomhet:&lt;orgnr&gt;</c>.
    /// Null med feiltekst når den ikke finnes eller er flertydig.</summary>
    private async Task<(Kantnode? Node, string? Feil)> NodeForAsync(string referanse, CancellationToken ct)
    {
        var deler = referanse.Split(':', 2);
        if (deler.Length != 2) return (null, $"Ugyldig nodereferanse «{referanse}».");
        if (deler[0] == "virksomhet")
        {
            var v = await db.Virksomheter.Where(x => x.Organisasjonsnummer == deler[1]).Select(x => (Guid?)x.Id).ToListAsync(ct);
            return v.Count == 1 ? (Kantnode.Virksomhet(v[0]!.Value), null)
                : (null, $"Aktøren med organisasjonsnummer {deler[1]} finnes ikke i virksomhetskatalogen. Den opprettes i aktørkøen; kjør importen på nytt etterpå.");
        }
        // Termen sammenlignes uten store og små bokstaver: aktørkøen kan ha opprettet «Kommunens klageorgan» der fasiten skriver
        // «kommunens klageorgan». Kategorien (klasse/rolle) må stemme; to treff er fortsatt flertydig.
        var term = deler[1].ToLower();
        var b = await db.Begreper.Where(x => x.Begrepskategori == deler[0] && x.Term.ToLower() == term && x.Entitetsstatus == "gjeldende")
            .Select(x => x.Id).ToListAsync(ct);
        return b.Count switch
        {
            1 => (Kantnode.Begrep(b[0]), null),
            0 => (null, $"Aktøren «{deler[1]}» ({deler[0]}) finnes ikke i katalogen. Den opprettes i aktørkøen; kjør importen på nytt etterpå."),
            _ => (null, $"«{deler[1]}» ({deler[0]}) er flertydig: {b.Count} gjeldende begreper."),
        };
    }

    private async Task<(Guid? KantId, bool Ny, string? Feil)> PremissAsync(TjenestefasitFil fil, string filnavn, TjenestefasitRad rad,
        TjenestefasitPremiss p, bool torrkjoring, string brukernavn, CancellationToken ct)
    {
        var k = p.Kant;
        if (!Tjenestenivaer.Roller.Contains(p.Rolle)) return (null, false, $"Ukjent rolle «{p.Rolle}».");
        var beskrivelse = $"{p.Rolle}: {k.Kategori} {k.Type} fra {k.Fra}{(k.TilOppgitt ? $" til {k.Til ?? "ingen"}" : "")} ({k.Kilde} {k.Eid})";
        var node = await NodeAsync(fil, k.Kilde, k.Eid, ct);
        if (node is null) return (null, false, $"Premiss {beskrivelse}: hjemmelen finnes ikke som node.");
        var (fra, fraFeil) = await NodeForAsync(k.Fra, ct);
        if (fra is null) return (null, false, $"Premiss {beskrivelse}: {fraFeil}");
        Kantnode? til = null;
        if (k.TilOppgitt && k.Til is not null)
        {
            var (t, tilFeil) = await NodeForAsync(k.Til, ct);
            if (t is null) return (null, false, $"Premiss {beskrivelse}: {tilFeil}");
            til = t;
        }

        var (rettskildeId, eid) = node.Value;
        var treff = await db.Strukturkanter.Where(x => x.Entitetsstatus == "gjeldende" && x.Status != Strukturkanter.Avvist
                && x.HjemmelRettskildeId == rettskildeId && x.HjemmelEid == eid && x.Kategori == k.Kategori && x.Typekode == k.Type
                && x.FraVirksomhetId == fra.VirksomhetId && x.FraBegrepId == fra.BegrepId)
            .ToListAsync(ct);
        if (k.TilOppgitt) treff = treff.Where(x => x.TilVirksomhetId == til?.VirksomhetId && x.TilBegrepId == til?.BegrepId).ToList();
        if (treff.Count == 1) return (treff[0].Id, false, null);
        if (treff.Count > 1) return (null, false, $"Premiss {beskrivelse}: flertydig, {treff.Count} kanter passer. Ingen er valgt.");
        if (p.Ny is null) return (null, false, $"Premiss {beskrivelse}: kanten finnes ikke.");
        if (torrkjoring) return (null, true, null);

        var ny = p.Ny;
        var opprettet = await kanttjeneste.OpprettAsync(new NyStrukturkant(k.Kategori, k.Type, fra, til,
            HjemmelRettskildeId: rettskildeId, HjemmelEid: eid, Objekt: ny.Objekt, Status: "faglig_vurdert",
            OppdagelsesKilde: $"fasit:{Mappe}/{filnavn}:{rad.Id}", Modalitet: ny.Modalitet, Kunnskapsstatus: ny.Kunnskapsstatus,
            Begrunnelse: ny.Begrunnelse, Tolkningsargumenter: ny.Tolkningsargumenter, Undertype: ny.Undertype,
            Kommentar: $"Fra tjenestefasiten ({rad.Tittel}). Faglig vurdert i juristrunden, ikke uavhengig kontrollert."), brukernavn, ct);
        return (opprettet.Kant.Id, opprettet.VarNy, null);
    }
}

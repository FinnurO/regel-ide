using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Formatet i <c>data/fasit/tjenester/&lt;lov&gt;.json</c> — se feltet «format» i fila.</summary>
public sealed record TjenestefasitFil(
    [property: JsonPropertyName("rettskilde")] string Rettskilde,
    [property: JsonPropertyName("eli")] string Eli,
    [property: JsonPropertyName("kilder")] Dictionary<string, string> Kilder,
    [property: JsonPropertyName("tjenester")] IReadOnlyList<TjenestefasitRad> Tjenester);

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
    [property: JsonPropertyName("kjente_hull")] IReadOnlyList<string>? KjenteHull);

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
    [property: JsonPropertyName("tolkningsargumenter")] IReadOnlyList<string>? Tolkningsargumenter);

/// <summary>Hva importen gjorde (eller ville gjort, ved tørrkjøring) med én tjeneste.</summary>
public sealed record TjenestefasitRadRapport(
    string Id, string Tittel, string Utfall, int Hjemler, int PremisserKoblet, int NyeKanter, IReadOnlyList<string> Hull);

public sealed record TjenestefasitRapport(string Fil, bool Torrkjoring, IReadOnlyList<TjenestefasitRadRapport> Tjenester)
{
    public int Opprettet => Tjenester.Count(t => t.Utfall == "opprettet");
    public int Oppdatert => Tjenester.Count(t => t.Utfall == "oppdatert");
    public int IkkeImportert => Tjenester.Count(t => t.Utfall == "ikke_importert");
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
            db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", tjeneste.Id, tjeneste.VirksomhetId, $"fasitimport ({utfall})", brukernavn));
            await db.SaveChangesAsync(ct);
        }
        return new TjenestefasitRadRapport(rad.Id, rad.Tittel, utfall, hjemler.Count, premisser.Count, nyeKanter, hull);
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
            Begrunnelse: ny.Begrunnelse, Tolkningsargumenter: ny.Tolkningsargumenter,
            Kommentar: $"Fra tjenestefasiten ({rad.Tittel}). Faglig vurdert i juristrunden, ikke uavhengig kontrollert."), brukernavn, ct);
        return (opprettet.Kant.Id, opprettet.VarNy, null);
    }
}

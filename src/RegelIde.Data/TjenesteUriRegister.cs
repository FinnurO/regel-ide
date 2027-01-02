using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

namespace RegelIde.Data;

/// <summary>
/// [Ny, URI-en i appen 2027-01-02, docs/43 §7] Registeret over de stabile URI-ene for mastertjenestene
/// (<c>nettside/data/mastertjenester/uri.json</c>), innebygd i assemblyen slik at API-et slår opp uten filsti. Samme mønster som
/// <see cref="Presisjonsregister"/>.
/// <para>
/// Hvorfor fila, og ikke en kolonne i basen: registeret er den ene sannheten om URI-ene [LÅST, docs/43 §3]. Det er bare til å legge til,
/// og en URI gjenbrukes aldri. En kopi i basen måtte holdes i takt med fila gjennom importen av mastere, med en migrasjon og en kjøring mot
/// den delte basen etter hver endring, og den kunne gått i utakt uten at noe sa fra. Å avlede URI-en av fasit-id-en alene ville gitt riktig
/// adresse, men ikke status (flyttet, avviklet), mottaker eller «erstattet av», som bare står i registeret. Innebygd fil gir samme svar i
/// API-et, i testene og på nettsiden, og endres bare når skriptet <c>nettside/tools/eksporter-tjeneste-uri.py</c> kjøres og PR-en flettes.
/// </para>
/// <para>
/// Oppslaget går på oppdagelseskilden til mastertjenesten i basen, som importen lager med <see cref="KommunemasterTjeneste.KildeFor(KommunemasterRad, Masteroppsett)"/>:
/// <c>fasit:tjenester/&lt;fasitfil&gt;:&lt;id&gt;</c>, eller <c>fasit:tjenester/&lt;gjenbruk&gt;</c> når masteren er samme rad som en tjeneste i
/// en annen fasitfil (for eksempel <c>barnehageloven.json:t01</c> for <c>bhg-plass</c>). Målt mot den delte basen 2027-01-02 (bare SELECT):
/// alle 337 postene i registeret treffer én master, og de 12 masterne uten treff er ikke med i registeret (barnehageloven t02 og t16,
/// pasientreiser og ni fra Altinn-importplanen). En master uten treff har ingen URI, og det vises som det (ingen gjettet URI, CLAUDE.md §8).
/// </para>
/// </summary>
public sealed class TjenesteUriRegister
{
    public const string Ressursnavn = "RegelIde.Data.Mastertjenester.uri.json";

    private static readonly Lazy<TjenesteUriRegister> Innebygd = new(() => new TjenesteUriRegister(LesFil()));

    /// <summary>Registeret slik det er bygget inn i assemblyen.</summary>
    public static TjenesteUriRegister Standard => Innebygd.Value;

    public TjenesteUriFil Fil { get; }

    private readonly Dictionary<string, TjenesteUri> _perKilde;
    private readonly Dictionary<string, TjenesteUri> _perFasitId;

    public TjenesteUriRegister(TjenesteUriFil fil)
    {
        Fil = fil;
        _perKilde = new(StringComparer.Ordinal);
        _perFasitId = new(StringComparer.Ordinal);
        foreach (var p in fil.Tjenester)
        {
            var uri = TjenesteUri.Fra(p);
            _perFasitId[p.FasitId] = uri;
            // Både kilden importen bruker for en gjenbrukt master og den «egne» formen. Den egne formen brukes ikke av noen annen rad, så
            // den gir ikke falske treff; den gjør oppslaget robust om importen en gang slutter å gjenbruke raden.
            if (Masteroppsett.For(p.Gruppe) is { } o) _perKilde[o.Kildeprefiks + p.FasitId] = uri;
            if (!string.IsNullOrEmpty(p.Gjenbruk)) _perKilde[$"fasit:{TjenestefasitImport.Mappe}/{p.Gjenbruk}"] = uri;
        }
    }

    internal static TjenesteUriFil LesFil()
    {
        using var strom = typeof(TjenesteUriRegister).Assembly.GetManifestResourceStream(Ressursnavn)
            ?? throw new InvalidOperationException($"Fant ikke den innebygde ressursen {Ressursnavn}.");
        return JsonSerializer.Deserialize<TjenesteUriFil>(strom, Lesevalg) ?? throw new InvalidOperationException($"{Ressursnavn} er tom.");
    }

    private static readonly JsonSerializerOptions Lesevalg = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>URI-en til mastertjenesten med denne oppdagelseskilden, eller null.</summary>
    public TjenesteUri? ForKilde(string? oppdagelsesKilde) =>
        oppdagelsesKilde is not null && _perKilde.TryGetValue(oppdagelsesKilde, out var u) ? u : null;

    /// <summary>URI-en til mastertjenesten, eller null. Bare en master har URI; en instans viser masterens (docs/43 §7).</summary>
    public TjenesteUri? For(TjenesteEntitet t) => t.Tjenestenivaa == Tjenestenivaer.Master ? ForKilde(t.OppdagelsesKilde) : null;

    /// <summary>
    /// URI-ene til masterne med disse id-ene, uansett entitetsstatus: en master som er flyttet, er historisk i basen, men instansene som
    /// peker på den, skal fortsatt vise URI-en med status «flyttet». Masterne uten URI er ikke med.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, TjenesteUri>> ForMastereAsync(IQueryable<TjenesteEntitet> tjenester, IReadOnlyCollection<Guid> masterIder,
        CancellationToken ct = default)
    {
        if (masterIder.Count == 0) return new Dictionary<Guid, TjenesteUri>();
        var ider = masterIder.Distinct().ToList();
        var kilder = await tjenester.AsNoTracking().Where(t => ider.Contains(t.Id) && t.Tjenestenivaa == Tjenestenivaer.Master)
            .Select(t => new { t.Id, t.OppdagelsesKilde }).ToListAsync(ct);
        return kilder.Select(k => (k.Id, Uri: ForKilde(k.OppdagelsesKilde))).Where(x => x.Uri is not null).ToDictionary(x => x.Id, x => x.Uri!);
    }

    /// <summary>URI-en for en id i fasitfila (for eksempel <c>fk:vgo-inntak</c>), eller null.</summary>
    public TjenesteUri? ForFasitId(string fasitId) => _perFasitId.GetValueOrDefault(fasitId);
}

/// <summary>[Ny, docs/43 §7] Det appen viser om en URI: adressen, nøkkelen, status med dato og grunn, og mottakeren eller erstatningen.</summary>
public sealed record TjenesteUri(
    string Uri, string Nokkel, string FasitId, string Gruppe, string Art, string Status, string? StatusEndret, string? Merknad,
    TjenesteUriFlyttetTil? FlyttetTil, string? ErstattetAv, string Side, string Jsonld)
{
    public static TjenesteUri Fra(TjenesteUriPost p) => new(
        p.Uri, p.Nokkel, p.FasitId, p.Gruppe, p.Art, p.Status, p.StatusEndret, p.Merknad,
        p.FlyttetTil is { } f ? new TjenesteUriFlyttetTil(f.Navn, f.Organisasjonsnummer, f.Uri) : null,
        p.ErstattetAv, p.Side, p.Jsonld ?? p.Uri + ".jsonld");
}

/// <summary>Mottakeren av en flyttet tjeneste. <see cref="Uri"/> står når mottakeren selv er en master med URI (docs/43 §3 punkt 4).</summary>
public sealed record TjenesteUriFlyttetTil(string Navn, string? Organisasjonsnummer, string? Uri);

/// <summary>Fila slik skriptet skriver den (docs/43 §4). Bare feltene appen bruker er med.</summary>
public sealed record TjenesteUriFil(string Monster, int NesteLopenummer, IReadOnlyList<TjenesteUriPost> Tjenester);

public sealed record TjenesteUriPost(
    int Lopenummer, string Uri, string Nokkel, string FasitId, string Gruppe, string Art, string? Pliktart, string Tittel, string Status,
    string? Opprettet, string? StatusEndret, string? Merknad, TjenesteUriPostMottaker? FlyttetTil, string? ErstattetAv, string Side,
    string? Gjenbruk, string? Jsonld);

public sealed record TjenesteUriPostMottaker(string? Fasit, string? Id, string? Organisasjonsnummer, string Navn, string? Uri);

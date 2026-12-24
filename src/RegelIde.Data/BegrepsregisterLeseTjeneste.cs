using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, begrepsregisteret på nettsiden, oppdraget 2026-12-24] Leser hele det nasjonale begrepsregisteret for eksport: også begrepene som
/// taggingen har laget av definisjonsbestemmelsene (<c>forekomst:M1</c> og <c>forekomst:M11</c>, docs/39 §4), som har status <c>utkast</c> og
/// godkjenning <c>maskinelt_foreslatt</c>. <c>GET /api/begreper</c> er uendret: den viser fortsatt bare brukerens egne begreper og de delte
/// nodebegrepene, fordi den mater taggvelgeren i appen.
/// <para>
/// <b>Hva som er med</b> (<see cref="ErIRegisteret"/>): alle gjeldende begreper som ikke er navneformer for en aktør (de hører til aktørsidene)
/// og ikke er avvist. Også de manuelle utkastene, som nettsiden har vist før (for eksempel «uklanderlig vandel», som kjeden lenker til). De får
/// statusen sin (<c>utkast</c>), så de ikke blandes med de publiserte eller de maskinelt foreslåtte.
/// </para>
/// <para>
/// <b>Taggene</b> telles bare når kilden er delt (<see cref="TaggKilder.ErDelt"/>: fasit, mønster, KI eller forekomst) og rettskilden er
/// gjeldende. Det er de samme taggene som alle brukere ser i rettskildevisningen (docs/39 §2).
/// </para>
/// </summary>
public sealed class BegrepsregisterLeseTjeneste(RegelIdeDbContext db)
{
    public const string StatusPublisert = "publisert";
    public const string StatusMaskineltForeslatt = Strukturkanter.MaskineltForeslatt;

    private static readonly string[] DelteKilder = [TaggKilder.Fasit, TaggKilder.Monster, TaggKilder.Ki, TaggKilder.Forekomst];

    /// <summary>Hører begrepet til registeret som vises utenfor appen? Se klassekommentaren.</summary>
    public static bool ErIRegisteret(BegrepEntitet b) =>
        b.Entitetsstatus == "gjeldende" && b.Begrepskategori != "virksomhet" && b.Godkjenning != Strukturkanter.Avvist;

    /// <summary>
    /// Statusen slik registeret viser den: <c>maskinelt_foreslatt</c> når en maskin har foreslått begrepet og ingen har godkjent det, ellers
    /// <c>publisert</c> når statusen er publisert, ellers selve statusen. Godkjenningen går foran statusen, fordi mange nodebegreper har status
    /// <c>publisert</c> fra seeden, men er laget av et mønster og aldri vurdert.
    /// </summary>
    public static string Visningsstatus(BegrepEntitet b) =>
        b.Godkjenning == Strukturkanter.MaskineltForeslatt ? StatusMaskineltForeslatt
        : b.Status == StatusPublisert ? StatusPublisert
        : b.Status;

    /// <summary>Hele registeret, sortert på term. <paramref name="eier"/> avgrenser til én eier; <see cref="UtenEier"/> gir begrepene uten eier
    /// (klasser, roller og områder).</summary>
    public async Task<List<BegrepsregisterRad>> AlleAsync(Guid? eier = null, CancellationToken ct = default)
    {
        var begreper = (await Utvalg(eier).ToListAsync(ct)).Where(ErIRegisteret).ToList();
        var ider = begreper.Select(b => b.Id).ToHashSet();

        var eierIder = begreper.Where(b => b.VirksomhetId != null).Select(b => b.VirksomhetId!.Value).Distinct().ToList();
        var eiere = await db.Virksomheter.Where(v => eierIder.Contains(v.Id))
            .Select(v => new BegrepsregisterEier(v.Id, v.Navn, v.Organisasjonsnummer)).ToDictionaryAsync(v => v.Id, ct);

        var kildeIder = begreper.Where(b => b.LovkildeId != null).Select(b => b.LovkildeId!.Value).Distinct().ToList();
        var kilder = await db.Rettskilder.Where(r => kildeIder.Contains(r.Id))
            .Select(r => new BegrepsregisterRettskilde(r.Id, r.Tittel, r.Kortnavn, r.Eli)).ToDictionaryAsync(r => r.Id, ct);

        // Én rad per begrep og rettskilde, så antallet rettskilder kan telles uten COUNT(DISTINCT) i spørringen.
        var perKilde = await DelteBegrepstagger()
            .GroupBy(t => new { t.RefId, t.RettskildeId })
            .Select(g => new { g.Key.RefId, Antall = g.Count() })
            .ToListAsync(ct);
        var tellinger = perKilde.Where(x => x.RefId != null && ider.Contains(x.RefId.Value))
            .GroupBy(x => x.RefId!.Value)
            .ToDictionary(g => g.Key, g => (Tagger: g.Sum(x => x.Antall), Rettskilder: g.Count()));

        var register = Presisjonsregister.Standard;
        return begreper.OrderBy(b => b.Term, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("nb-NO"), true))
            .ThenBy(b => b.Id)
            .Select(b =>
            {
                var (tagger, rettskilder) = tellinger.GetValueOrDefault(b.Id);
                return new BegrepsregisterRad(b, Visningsstatus(b),
                    b.VirksomhetId is { } v ? eiere.GetValueOrDefault(v) : null,
                    b.LovkildeId is { } k ? kilder.GetValueOrDefault(k) : null,
                    tagger, rettskilder, LeddMerke.ForBegrep(b, register));
            })
            .ToList();
    }

    /// <summary>
    /// Hvor begrepene er tagget: per begrep rettskildene og leddene (node-eId) med antall tagger, sortert på tittel og eId. Bare begreper i
    /// registeret, og bare delte tagger. <paramref name="eier"/> avgrenser som i <see cref="AlleAsync"/>.
    /// </summary>
    public async Task<List<BegrepTaggetI>> TaggetIAsync(Guid? eier = null, CancellationToken ct = default)
    {
        var ider = (await Utvalg(eier).ToListAsync(ct)).Where(ErIRegisteret).Select(b => b.Id).ToHashSet();

        var perNode = await DelteBegrepstagger()
            .GroupBy(t => new { t.RefId, t.RettskildeId, t.NodeEid })
            .Select(g => new { g.Key.RefId, g.Key.RettskildeId, g.Key.NodeEid, Antall = g.Count() })
            .ToListAsync(ct);
        perNode = perNode.Where(x => x.RefId != null && ider.Contains(x.RefId.Value)).ToList();

        var kildeIder = perNode.Select(x => x.RettskildeId).Distinct().ToList();
        var kilder = await db.Rettskilder.Where(r => kildeIder.Contains(r.Id))
            .Select(r => new BegrepsregisterRettskilde(r.Id, r.Tittel, r.Kortnavn, r.Eli)).ToDictionaryAsync(r => r.Id, ct);

        return perNode.GroupBy(x => x.RefId!.Value).OrderBy(g => g.Key)
            .Select(g => new BegrepTaggetI(g.Key, g.GroupBy(x => x.RettskildeId)
                .Select(k => new BegrepTaggetIRettskilde(kilder[k.Key], k.Sum(x => x.Antall),
                    k.OrderBy(x => x.NodeEid, StringComparer.Ordinal).Select(x => new BegrepTaggetINode(x.NodeEid, x.Antall)).ToList()))
                .OrderBy(r => r.Rettskilde.Tittel, StringComparer.Ordinal).ThenBy(r => r.Rettskilde.Id)
                .ToList()))
            .ToList();
    }

    /// <summary>Verdien av <c>?eier=</c> for begrepene uten eier.</summary>
    public static readonly Guid UtenEier = Guid.Empty;

    private IQueryable<BegrepEntitet> Utvalg(Guid? eier)
    {
        var q = db.Begreper.AsNoTracking()
            .Where(b => b.Entitetsstatus == "gjeldende" && (b.Begrepskategori == null || b.Begrepskategori != "virksomhet"));
        if (eier == UtenEier) q = q.Where(b => b.VirksomhetId == null);
        else if (eier is { } e) q = q.Where(b => b.VirksomhetId == e);
        return q;
    }

    private IQueryable<TekstTaggEntitet> DelteBegrepstagger() =>
        from t in db.TekstTagger
        join r in db.Rettskilder on t.RettskildeId equals r.Id
        where t.Entitetsstatus == "gjeldende" && t.Kind == "begrep" && t.RefId != null && r.Entitetsstatus == "gjeldende"
              && t.Kilde != null && DelteKilder.Contains(t.Kilde)
        select t;
}

public sealed record BegrepsregisterEier(Guid Id, string Navn, string? Organisasjonsnummer);

public sealed record BegrepsregisterRettskilde(Guid Id, string Tittel, string? Kortnavn, string? Eli);

/// <summary>Én rad i registeret: begrepet, statusen slik den vises, eieren, rettskilden det er definert i, antall delte tagger og merket med
/// målt presisjon (KI-sporet, docs/09 §62).</summary>
public sealed record BegrepsregisterRad(
    BegrepEntitet Begrep, string Visningsstatus, BegrepsregisterEier? Eier, BegrepsregisterRettskilde? Lovkilde,
    int AntallTagger, int AntallRettskilder, LeddMerke Merke);

public sealed record BegrepTaggetINode(string Eid, int Antall);

public sealed record BegrepTaggetIRettskilde(BegrepsregisterRettskilde Rettskilde, int Antall, IReadOnlyList<BegrepTaggetINode> Noder);

public sealed record BegrepTaggetI(Guid BegrepId, IReadOnlyList<BegrepTaggetIRettskilde> Rettskilder);

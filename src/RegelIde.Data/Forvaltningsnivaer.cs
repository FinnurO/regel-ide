using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, barnehagedemoen PR 1, Johanns avgjørelse A 2026-12-02] <see cref="Virksomhet.Forvaltningsniva"/> ER organisasjonstypen fra
/// docs/17: docs/20 §0 punkt 2 slo de to aksene sammen, og verdisettet ligger i kodelista <see cref="KodelisteKode"/>. Her samles det
/// som før lå spredt: gyldighetssjekken mot kodelista (før bare i PUT-endepunktet), statsforvalterlista og koblingen fra en kode til
/// klassen den svarer til (<see cref="KodelisteKodeEntitet.KlasseBegrepId"/>).
/// <para>
/// Statsforvalter settes aldri automatisk fra Brreg (docs/20 §7.2: embetene har orgForm ORGL, som ikke er entydig). Lista over de ti
/// embetene er <c>Seed/statsforvalter-embetsomrader.json</c> (lest for hånd 2026-10-08, #312), godkjent av prosjekteieren i PR-en for
/// barnehagedemoen. Et embete som alt har et ANNET nivå, overskrives ikke: det rapporteres som konflikt (et menneske har valgt).
/// </para>
/// </summary>
public static class Forvaltningsnivaer
{
    public const string KodelisteKode = "KL-FORVALTNINGSNIVA";
    public const string Kommune = "kommune";
    public const string Fylkeskommune = "fylkeskommune";
    public const string Statsforvalter = "statsforvalter";
    public const string Stat = "stat";

    /// <summary>Fila med de ti embetene (samme fil som <see cref="OmraderegisterSeed"/> bruker for embetsområdene).</summary>
    public const string Statsforvalterfil = OmraderegisterKilder.Statsforvalterfil;

    /// <summary>Er <paramref name="verdi"/> en kode i <see cref="KodelisteKode"/>? Ukjente verdier (som «regjering») avvises; finnes ikke
    /// kodelista, er ingen verdi gyldig (ingen gjettet fallback).</summary>
    public static async Task<bool> ErGyldigAsync(RegelIdeDbContext db, string verdi, CancellationToken ct = default)
    {
        var kodelisteId = await db.Kodelister.Where(k => k.Kode == KodelisteKode).Select(k => (Guid?)k.Id).FirstOrDefaultAsync(ct);
        return kodelisteId is not null && await db.KodelisteKoder.AnyAsync(k => k.KodelisteId == kodelisteId && k.Kode == verdi, ct);
    }

    /// <summary>Kodene i <see cref="KodelisteKode"/> (tom når kodelista ikke finnes).</summary>
    public static async Task<IReadOnlyList<string>> GyldigeAsync(RegelIdeDbContext db, CancellationToken ct = default) =>
        await db.KodelisteKoder
            .Where(k => db.Kodelister.Any(l => l.Id == k.KodelisteId && l.Kode == KodelisteKode))
            .Select(k => k.Kode).ToListAsync(ct);

    private sealed record Embete(
        [property: JsonPropertyName("organisasjonsnummer")] string Organisasjonsnummer,
        [property: JsonPropertyName("navn")] string Navn);

    private sealed record Embetsfil([property: JsonPropertyName("embeter")] IReadOnlyList<Embete> Embeter);

    /// <summary>Organisasjonsnumrene i statsforvalterlista. Null når fila mangler.</summary>
    public static IReadOnlyList<string>? LesStatsforvalterlista(string mappe)
    {
        var sti = Path.Combine(mappe, Statsforvalterfil);
        if (!File.Exists(sti)) return null;
        var fil = JsonSerializer.Deserialize<Embetsfil>(File.ReadAllText(sti))
                  ?? throw new InvalidOperationException($"{Statsforvalterfil} er tom.");
        return fil.Embeter.Select(e => e.Organisasjonsnummer).ToList();
    }

    public sealed record StatsforvalterResultat(int Satt, int AlleredeSatt, IReadOnlyList<string> Mangler, IReadOnlyList<string> Konflikter);

    /// <summary>Setter nivået <see cref="Statsforvalter"/> på embetene i lista. Idempotent på organisasjonsnummer. Rører bare rader med
    /// NULL; et annet nivå rapporteres som konflikt, og et organisasjonsnummer som ikke finnes, som mangel.</summary>
    public static async Task<StatsforvalterResultat> SettStatsforvalterAsync(
        RegelIdeDbContext db, IReadOnlyList<string> organisasjonsnumre, CancellationToken ct = default)
    {
        var rader = await db.Virksomheter.Where(v => v.Organisasjonsnummer != null && organisasjonsnumre.Contains(v.Organisasjonsnummer))
            .ToListAsync(ct);
        int satt = 0, alleredeSatt = 0;
        var konflikter = new List<string>();
        foreach (var v in rader)
        {
            if (v.Forvaltningsniva == Statsforvalter) alleredeSatt++;
            else if (v.Forvaltningsniva is null) { v.Forvaltningsniva = Statsforvalter; satt++; }
            else konflikter.Add($"{v.Navn} ({v.Organisasjonsnummer}) har nivået «{v.Forvaltningsniva}» — ikke overskrevet.");
        }
        var mangler = organisasjonsnumre.Except(rader.Select(v => v.Organisasjonsnummer!)).ToList();
        if (satt > 0) await db.SaveChangesAsync(ct);
        return new StatsforvalterResultat(satt, alleredeSatt, mangler, konflikter);
    }
}

using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Svaret på <c>POST /api/navneformer/generiske/politidistrikt-former[?skriv=true]</c>.
/// <see cref="KlasseId"/> er klassen fra gruppen «Politi- og lensmannsdistrikter» i Forvaltningsdatabasen. Tallene er de skrivingen gir, også i
/// tørrkjøringen (samme arbeid i en transaksjon som rulles tilbake).</summary>
public sealed record PolitidistriktNavneformerRapport(bool Skrevet, Guid KlasseId, string KlasseTerm, IReadOnlyList<StatsforvalterNavneform> Navneformer);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-11, docs/37 §11.13] Registrerer lovens ord «politidistrikt» med bøyningsformene
/// (<see cref="GeneriskStandardregelTjeneste.Politidistriktformer"/>) som generiske navneformer med standardregelen «Klassen politidistrikt», slik
/// <see cref="StatsforvalterNavneformerOppsettTjeneste"/> gjør for statsforvalteren. Klassen er gruppen «Politi- og lensmannsdistrikter» i
/// Forvaltningsdatabasen (skrevet av <see cref="ForvaltningsdatabaseGrupperTjeneste"/>), og termen dens er gruppens navn. Politiloven § 16 første ledd
/// bruker «politidistrikter». Navngir kilden et distrikt («Oslo politidistrikt»), gir regelen ikke svar (sperren i standardregelen).
/// <list type="bullet">
/// <item><b>Forutsetninger</b> (ellers skrives ingenting): klassen finnes, og politiloven § 16 første ledd står i korpuset med ordlyden.</item>
/// <item>Tørrkjøring er standard, alt nytt er forslag (<c>manuelt_foreslatt</c>), operasjonen er idempotent, og et avvist forslag foreslås ikke på
/// nytt.</item>
/// </list>
/// </summary>
public sealed class PolitidistriktNavneformerOppsettTjeneste(RegelIdeDbContext db)
{
    public async Task<PolitidistriktNavneformerRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            var rapport = await GjorAsync(bruker, ct) with { Skrevet = skriv };
            if (skriv && tx is not null) await tx.CommitAsync(ct);
            else if (tx is not null) await tx.RollbackAsync(ct);
            if (!skriv) db.ChangeTracker.Clear();
            return rapport;
        }
        catch
        {
            if (tx is not null) await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<PolitidistriktNavneformerRapport> GjorAsync(string bruker, CancellationToken ct)
    {
        var n = await db.RettskildeNoder.Where(x => x.Eid == GeneriskStandardregelTjeneste.PolitidistriktEid && x.Entitetsstatus == "gjeldende")
            .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende"), x => x.RettskildeId, r => r.Id, (x, r) => x.Tekst).ToListAsync(ct);
        if (n.Count != 1 || n[0] is null || !n[0]!.Contains(GeneriskStandardregelTjeneste.PolitidistriktSitat, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Fant ikke nøyaktig én gjeldende node {GeneriskStandardregelTjeneste.PolitidistriktEid} med "
                + $"«{GeneriskStandardregelTjeneste.PolitidistriktSitat}» ({n.Count} treff). Ingenting skrives.");
        }
        var klasse = await new GeneriskStandardregelTjeneste(db).PolitidistriktKlasseAsync(ct)
            ?? throw new InvalidOperationException("Klassen fra gruppen «Politi- og lensmannsdistrikter» (Forvaltningsdatabasen "
                + $"{GeneriskStandardregelTjeneste.PolitidistriktGruppeFdbId}) finnes ikke. Kjør fdb-grupper først. Ingenting skrives.");
        var navneformer = new List<StatsforvalterNavneform>();
        foreach (var term in GeneriskStandardregelTjeneste.Politidistriktformer)
        {
            navneformer.Add(await StatsforvalterNavneformerOppsettTjeneste.NavneformAsync(db, term, "2026-12-11", "docs/37 §11.13", bruker, ct));
        }
        return new(false, klasse.Id, klasse.Term, navneformer);
    }
}

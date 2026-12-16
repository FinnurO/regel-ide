using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] Én generisk navneform i <see cref="StatsforvalterNavneformerRapport"/>. <see cref="Utfall"/>:
/// <c>opprettet</c> | <c>finnes</c> | <c>avvist</c> (et menneske har avvist den; den foreslås ikke på nytt) | <c>konflikt</c> (termen er alt
/// navneform for en aktør; ingenting skrives for den).</summary>
public sealed record StatsforvalterNavneform(string Term, string Regelkode, string Utfall, Guid? NavneformId, string? Godkjenning, string? Merknad);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] Den historiske klassen fylkesmann. <see cref="Utfall"/>: <c>opprettet</c> | <c>finnes</c>.</summary>
public sealed record FylkesmannKlasse(string Utfall, Guid KlasseId, string? Godkjenning, DateOnly? GyldigTil);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] Svaret på <c>POST /api/navneformer/generiske/statsforvalter-former[?skriv=true]</c>. Tallene
/// er de skrivingen gir, også i tørrkjøringen (samme arbeid i en transaksjon som rulles tilbake).</summary>
public sealed record StatsforvalterNavneformerRapport(
    bool Skrevet, Guid StatsforvalterKlasseId, FylkesmannKlasse Fylkesmann, IReadOnlyList<StatsforvalterNavneform> Navneformer);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §10.6] Registrerer de generiske navneformene «statsforvaltaren», «statsforvalterens» og
/// «statsforvaltarens» (standardregelen «Klassen statsforvalter») og «fylkesmannens» (standardregelen «Den historiske klassen fylkesmann»), og
/// den historiske klassen «fylkesmann» når den ikke finnes. Standardreglene selv er kode (<see cref="GeneriskStandardregelTjeneste"/>). Samme
/// mønster som <see cref="FylkeskommunenOppsettTjeneste"/> (#470): tørrkjøring er standard, alt nytt er forslag (<c>manuelt_foreslatt</c>, fordi
/// det er prosjekteierens avgjørelse), operasjonen er idempotent, og et avvist forslag foreslås ikke på nytt.
/// <list type="bullet">
/// <item><b>Forutsetninger</b> (ellers skrives ingenting): klassen statsforvalter finnes, og kgl.res. 18. desember 2020 nr. 2867 står i korpuset
/// med ordlyden i punkt 1 og 4.</item>
/// <item><b>Den historiske klassen</b>: termen «fylkesmann», fast nasjonalt begrep (ingen lovkilde), gyldig til og med 31. desember 2020, hjemmel
/// punkt 1 (navnebyttet), kunnskapsstatus <c>fortolkning</c> (punktet bytter navnet; at det er samme klasse under et eldre navn, er en
/// tolkning). Ingen medlemsregel og ingen medlemmer: embetene er medlemmer av klassen statsforvalter i dag.</item>
/// </list>
/// </summary>
public sealed class StatsforvalterNavneformerOppsettTjeneste(RegelIdeDbContext db)
{
    public static readonly string[] Termer = ["statsforvaltaren", "statsforvalterens", "statsforvaltarens", "fylkesmannens"];

    public const string FylkesmannDefinisjon =
        "Fylkesmann: navnet på embetene som fra 1. januar 2021 heter statsforvalter (kgl.res. 18. desember 2020 nr. 2867 punkt 1 og 4). "
        + "Klassen er historisk: et eldre navn på klassen statsforvalter, brukt i kilder som ikke er oppdatert.";

    public async Task<StatsforvalterNavneformerRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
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

    private async Task<StatsforvalterNavneformerRapport> GjorAsync(string bruker, CancellationToken ct)
    {
        await KontrollerKildeteksten(ct);
        var statsforvalter = await db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Klasse
                && b.Term == GeneriskStandardregelTjeneste.StatsforvalterKlasseTerm && b.LovkildeId == null && b.Omradetype == null
                && b.Entitetsstatus == "gjeldende")
            .Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Klassen statsforvalter finnes ikke. Ingenting skrives.");
        var fylkesmann = await FylkesmannAsync(bruker, ct);
        var navneformer = new List<StatsforvalterNavneform>();
        foreach (var term in Termer)
        {
            navneformer.Add(await NavneformAsync(db, term, "2026-12-10", "docs/37 §10.6", bruker, ct));
        }
        return new(false, statsforvalter, fylkesmann, navneformer);
    }

    /// <summary>Kgl.res. 2020 nr. 2867 punkt 1 og 4 skal stå i korpuset med ordlyden, én gang hver. Ellers skrives ingenting (CLAUDE.md §8).</summary>
    private async Task KontrollerKildeteksten(CancellationToken ct)
    {
        foreach (var (eid, sitat) in new[]
                 {
                     (GeneriskStandardregelTjeneste.NavnebytteEid, GeneriskStandardregelTjeneste.NavnebytteSitat),
                     (GeneriskStandardregelTjeneste.NavnebytteFraEid, GeneriskStandardregelTjeneste.NavnebytteFraSitat),
                 })
        {
            var n = await db.RettskildeNoder.Where(x => x.Eid == eid && x.Entitetsstatus == "gjeldende")
                .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende"), x => x.RettskildeId, r => r.Id, (x, r) => x.Tekst)
                .ToListAsync(ct);
            if (n.Count != 1 || n[0] is null || !n[0]!.Contains(sitat, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Fant ikke nøyaktig én gjeldende node {eid} med «{sitat}» ({n.Count} treff). Ingenting skrives.");
            }
        }
    }

    private async Task<FylkesmannKlasse> FylkesmannAsync(string bruker, CancellationToken ct)
    {
        var finnes = await db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Klasse && b.Term == GeneriskStandardregelTjeneste.FylkesmannKlasseTerm
                && b.LovkildeId == null && b.Omradetype == null && b.Entitetsstatus == "gjeldende")
            .FirstOrDefaultAsync(ct);
        if (finnes is not null) return new("finnes", finnes.Id, finnes.Godkjenning, finnes.GyldigTil);
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            Term = GeneriskStandardregelTjeneste.FylkesmannKlasseTerm,
            Definisjon = FylkesmannDefinisjon,
            Begrepskategori = Nodetyper.Klasse,
            LovkildeId = null,
            LovreferanseEid = GeneriskStandardregelTjeneste.NavnebytteEid,
            Kunnskapsstatus = Strukturkanter.Fortolkning,
            GyldigTil = GeneriskStandardregelTjeneste.FylkesmannGyldigTil,
            Begrunnelse = "Den historiske klassen for «fylkesmannens» (prosjekteierens avgjørelse 2026-12-10). Kgl.res. 18. desember 2020 nr. 2867 "
                + "punkt 1 bytter navnet på fylkesmannsembetene til statsforvalter, og punkt 4 sier at det gjelder fra 1. januar 2021.",
            Godkjenning = Strukturkanter.ManueltForeslatt,
            OppdagelsesKilde = "manuell",
            Status = "publisert",
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        var p = ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "foreslatt", bruker);
        p.KildeReferanserJson = JsonSerializer.Serialize(new
        {
            beslutning = "prosjekteieren 2026-12-10", hjemmel = GeneriskStandardregelTjeneste.NavnebytteEid,
            gyldigTil = GeneriskStandardregelTjeneste.FylkesmannGyldigTil,
        });
        db.Proveniens.Add(p);
        await db.SaveChangesAsync(ct);
        return new("opprettet", b.Id, b.Godkjenning, b.GyldigTil);
    }

    /// <summary>Én generisk navneform med standardregelen for termen, som forslag (<c>manuelt_foreslatt</c>: prosjekteierens avgjørelse
    /// <paramref name="dato"/>). Brukes også av <see cref="PolitidistriktNavneformerOppsettTjeneste"/>.</summary>
    internal static async Task<StatsforvalterNavneform> NavneformAsync(RegelIdeDbContext db, string term, string dato, string henvisning, string bruker,
        CancellationToken ct)
    {
        var regel = GeneriskStandardregelTjeneste.For(term)
            ?? throw new InvalidOperationException($"«{term}» har ingen standardregel.");
        var finnes = await new GeneriskNavneformTjeneste(db).FinnAsync(term, ct);
        if (finnes is not null)
        {
            var avvist = finnes.Godkjenning == Strukturkanter.Avvist;
            return new(term, regel.Regelkode, avvist ? "avvist" : "finnes", finnes.Id, finnes.Godkjenning, avvist ? finnes.AvvisningBegrunnelse : null);
        }
        // Samme kontroll som FylkeskommunenOppsettTjeneste: er termen navneform for en aktør, ville oppslaget blitt flertydig.
        var bundne = await db.Begreper
            .Where(b => b.Begrepskategori == "virksomhet" && b.Entitetsstatus == "gjeldende" && b.VirksomhetReferanseId != null
                        && b.Godkjenning != Strukturkanter.Avvist && b.Term.ToLower() == term)
            .Join(db.Virksomheter, b => b.VirksomhetReferanseId, v => v.Id, (b, v) => v.Navn).Take(3).ToListAsync(ct);
        if (bundne.Count > 0)
        {
            return new(term, regel.Regelkode, "konflikt", null, null,
                $"«{term}» er alt en navneform for {string.Join(", ", bundne)}. Et menneske retter den først; ingenting skrives.");
        }
        var nf = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            VirksomhetId = null,
            Begrepskategori = "virksomhet",
            VirksomhetReferanseId = null,
            Navneformgrunn = VirksomhetsbegrepTjeneste.Generisk,
            Term = term,
            Begrunnelse = $"Generisk navneform for «{term}» med standardregelen «{regel.Navn}» (prosjekteierens avgjørelse {dato}, {henvisning}). "
                + regel.Grunnlag,
            Godkjenning = Strukturkanter.ManueltForeslatt,
            OppdagelsesKilde = "manuell",
            Status = "publisert",
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(nf);
        var p = ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker);
        p.KildeReferanserJson = JsonSerializer.Serialize(new
        {
            beslutning = $"prosjekteieren {dato}", standardregel = regel.Regelkode, hjemler = regel.Hjemler.Select(h => h.Eid),
        });
        db.Proveniens.Add(p);
        await db.SaveChangesAsync(ct);
        return new(term, regel.Regelkode, "opprettet", nf.Id, nf.Godkjenning, null);
    }
}

using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én navneform som rettes: termen (null = beholdes) og hjemmelen der termen står ordrett. <paramref name="Eli"/> er rettskildens ELI, og
/// <paramref name="Eid"/> er noden slik den er lagret. Termen må stå i noden; ellers gjøres ingenting (CLAUDE.md §8).</summary>
public sealed record FdbNavneformRetting(Guid BegrepId, string Gjelder, string? NyTerm, string Eli, string Eid, string Grunn);

public sealed record FdbJuristrettingRapport(bool Skrevet, IReadOnlyList<string> Endringer, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10: «flett, og bygg rettingene»] Rettingene av navneformene fra juristrunden på de statlige virksomhetene
/// (docs/37 §11.8, <c>data/fasit/strukturmodell/fdb-statlige-jurist/sammendrag.md</c>, «Rettinger i den delte basen» punkt 1–4). Navneformen får
/// riktig term og hjemmel i noden der termen står ordrett, som tekstfunn. Godkjenningen endres ikke: navneformen er fortsatt et maskinelt forslag.
/// De andre rettingene fra juristrunden (koblingene for c-ene og de nye aktørene) gjøres av reglene A3, B2 og B3 i
/// <see cref="ForvaltningsdatabaseStatligeTjeneste"/> og av <see cref="ForvaltningsdatabaseEtatHovedkontorTjeneste"/>, ikke her.
/// Idempotent: en ny kjøring endrer ingenting. Tørrkjøring er standard.
/// </summary>
public sealed class ForvaltningsdatabaseJuristrettinger(RegelIdeDbContext db)
{
    public const string OppdagelsesKilde = "monster:fdb-juristretting";
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-10 etter juristrunden på fdb-statlige (docs/37 §11.8)";

    public static readonly IReadOnlyList<FdbNavneformRetting> Navneformer =
    [
        new(Guid.Parse("af655ea7-a2a7-43d3-b1b4-34a0da8f45de"), "Norsk kulturminnefond", "Norsk kulturminnefond",
            "https://lovdata.no/eli/forskrift/2003/06/27/801/nor", "https://lovdata.no/eli/forskrift/2003/06/27/801/nor/§5/ledd-1",
            "Navneformen hadde sekretariatets navn i Forvaltningsdatabasen («Norsk kulturminnefond, Sekretariatet»). Vedtektene § 5 første ledd: "
            + "«Norsk kulturminnefond er et statlig forvaltningsorgan»."),
        new(Guid.Parse("5511a743-61c7-4890-b771-22730a8a739f"), "Universitetet i Tromsø – Norges arktiske universitet",
            "Universitetet i Tromsø – Norges arktiske universitet",
            "https://lovdata.no/eli/forskrift/2013/02/15/186/nor", "https://lovdata.no/eli/forskrift/2013/02/15/186/nor/ledd-1",
            "Navnet står med tankestrek i vedtaket om sammenslåingen (FOR-2013-02-15-186), ikke med bindestrek."),
        new(Guid.Parse("971df08a-23c7-45c5-9818-8fda8c6079ea"), "Hovedredningssentralen", null,
            "https://lovdata.no/eli/forskrift/2019/12/06/1740/nor", "kap-1/rom-1-3/ledd-2",
            "Hjemmelen var i den opphevede instruksen for redningstjenesten (FOR-2013-09-13-1102, som korpuset har som Gjeldende). Den gjeldende "
            + "instruksen (FOR-2019-12-06-1740) punkt 1-3 annet ledd sier hva Hovedredningssentralen er."),
        new(Guid.Parse("215a62bd-c1bf-418c-bb03-389d451cfeec"), "Norsk senter for utvekslingssamarbeid", null,
            "https://lovdata.no/eli/forskrift/2021/06/04/2544/nor", "https://lovdata.no/eli/forskrift/2021/06/04/2544/nor/§1/ledd-1",
            "Hjemmelen var i den opphevede instruksen fra 2018 (FOR-2018-08-10-1242, som korpuset har som Gjeldende). Den gjeldende instruksen er "
            + "FOR-2021-06-04-2544 § 1 første ledd."),
    ];

    private readonly IReadOnlyList<FdbNavneformRetting> _navneformer = Navneformer;

    /// <summary>For tester: egne, oppdiktede rettinger.</summary>
    internal ForvaltningsdatabaseJuristrettinger(RegelIdeDbContext db, IReadOnlyList<FdbNavneformRetting> navneformer) : this(db) => _navneformer = navneformer;

    public async Task<FdbJuristrettingRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        var endringer = new List<string>();
        var ikkeGjort = new List<string>();
        foreach (var r in _navneformer)
        {
            var b = await db.Begreper.FirstOrDefaultAsync(x => x.Id == r.BegrepId && x.Entitetsstatus == "gjeldende", ct);
            if (b is null) { ikkeGjort.Add($"{r.Gjelder}: navneformen {r.BegrepId} finnes ikke (eller er ikke gjeldende)"); continue; }
            if (b.Godkjenning == Strukturkanter.Avvist) { ikkeGjort.Add($"{r.Gjelder}: navneformen er avvist"); continue; }
            var term = r.NyTerm ?? b.Term;
            var node = await db.RettskildeNoder.AsNoTracking()
                .Where(x => x.Eid == r.Eid && x.Entitetsstatus == "gjeldende" && !x.ErMerknad)
                .Join(db.Rettskilder.Where(k => k.Eli == r.Eli && k.Entitetsstatus == "gjeldende"), x => x.RettskildeId, k => k.Id,
                    (x, k) => new { x.RettskildeId, x.Tekst, k.Tittel })
                .FirstOrDefaultAsync(ct);
            if (node is null) { ikkeGjort.Add($"{r.Gjelder}: fant ikke {r.Eid} i {r.Eli}"); continue; }
            if (node.Tekst is null || !node.Tekst.Contains(term, StringComparison.Ordinal))
            {
                ikkeGjort.Add($"{r.Gjelder}: «{term}» står ikke ordrett i {r.Eid}");
                continue;
            }
            if (b.Term == term && b.LovkildeId == node.RettskildeId && b.LovreferanseEid == r.Eid && b.Kunnskapsstatus == Strukturkanter.Tekstfunn) continue;

            endringer.Add($"navneform {r.BegrepId}: «{b.Term}» → «{term}», tekstfunn {r.Eid} ({node.Tittel})");
            if (!skriv) continue;
            b.Term = term;
            b.LovkildeId = node.RettskildeId;
            b.LovreferanseEid = r.Eid;
            b.Kunnskapsstatus = Strukturkanter.Tekstfunn;
            b.KildeUtenforKorpusType = null;
            b.KildeUtenforKorpusDokumentasjon = null;
            b.KildeUtenforKorpusTekst = null;
            b.KildeUtenforKorpusLenker = null;
            b.Begrunnelse = $"Rettet ({Avgjorelse}, {OppdagelsesKilde}), fortsatt et maskinelt forslag som ikke er vurdert av et menneske. {r.Grunn} "
                + $"Termen står ordrett i {node.Tittel} ({r.Eid}).";
            db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "endret", bruker));
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new FdbJuristrettingRapport(skriv, endringer, ikkeGjort);
    }
}

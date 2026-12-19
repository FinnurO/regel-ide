using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 krav 1] Én bestemmelse som nevner en gruppe med ordet («språkutviklingskommune»).</summary>
public sealed record Gruppeomtale(Guid RettskildeId, string Eid);

/// <summary>
/// [Ny, oppdraget 2026-12-18 «aktørlista, fire krav» krav 1] Hvor i lovene og forskriftene en gruppe nevnes med navn. Brukes for gruppene en aktør er
/// medlem av som ikke har egne kanter, for eksempel «språkutviklingskommuner» og «forvaltningsområdet for samiske språk»: sameloven kapittel 3 gir
/// plikter til kommunene i forvaltningsområdet, men pliktene er ikke modellert som kanter på gruppen ennå. Da viser aktørlista hvor gruppen er nevnt,
/// merket som en omtale (søk på ordet), ikke som en vurdert kobling.
/// <para>
/// Søket er det samme som navneformsøket i KI-sveipene (<see cref="Navneformsok"/>): hele ord, som skrevet, valgfri genitiv-s. Formene er termen,
/// termen med stor forbokstav (setningsstart), og for et flertall på «-er» også entall («språkutviklingskommuner» → «språkutviklingskommune»).
/// Korpuset er det samme som i sveipene: gjeldende, primære lover og forskrifter som ikke er rene endringsvedtak, og ledd som ikke er opphevet eller
/// merknad. Høyst <see cref="Maks"/> treff per gruppe.
/// </para>
/// </summary>
public static class Gruppeomtaler
{
    public const int Maks = 200;

    public static IEnumerable<string> Former(string term)
    {
        var t = term.Trim();
        var former = new List<string> { t };
        if (t.EndsWith("er", StringComparison.Ordinal) && !t.Contains(' ')) former.Add(t[..^1]);
        foreach (var f in former.ToList()) if (f.Length > 0 && char.IsLower(f[0])) former.Add(char.ToUpperInvariant(f[0]) + f[1..]);
        return former.Distinct(StringComparer.Ordinal);
    }

    public static async Task<Dictionary<Guid, List<Gruppeomtale>>> FinnAsync(RegelIdeDbContext db, IReadOnlyDictionary<Guid, string> grupper,
        CancellationToken ct = default)
    {
        var ut = grupper.Keys.ToDictionary(k => k, _ => new List<Gruppeomtale>());
        if (grupper.Count == 0) return ut;
        var sok = new Navneformsok(grupper.SelectMany(g => Former(g.Value).Select(f => (g.Key, f))));
        var kildeIder = await db.Rettskilder.AsNoTracking()
            .Where(r => (r.Kildetype == "Lov" || r.Kildetype == "Forskrift") && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende"
                        && r.RentEndringsvedtak != true)
            .Select(r => r.Id).ToListAsync(ct);
        // Forhåndsfilter i basen på delstrengen (uten bøyning og store/små bokstaver), så bare kandidatnodene leses.
        var stammer = grupper.Values.Select(t => t.Trim().EndsWith("er", StringComparison.Ordinal) && !t.Contains(' ') ? t.Trim()[..^2] : t.Trim())
            .Distinct().ToList();
        foreach (var stamme in stammer)
        {
            var monster = "%" + stamme.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var noder = await db.RettskildeNoder.AsNoTracking()
                .Where(n => kildeIder.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende" && !n.Opphevet && !n.ErMerknad && n.Tekst != null
                            && EF.Functions.ILike(n.Tekst, monster))
                .OrderBy(n => n.RettskildeId).ThenBy(n => n.Sorteringsrekkefolge)
                .Select(n => new { n.RettskildeId, n.Eid, n.Tekst }).ToListAsync(ct);
            foreach (var n in noder)
            {
                foreach (var g in sok.Finn(n.Tekst))
                {
                    var l = ut[g];
                    if (l.Count < Maks && !l.Any(x => x.RettskildeId == n.RettskildeId && x.Eid == n.Eid)) l.Add(new Gruppeomtale(n.RettskildeId, n.Eid));
                }
            }
        }
        return ut;
    }
}

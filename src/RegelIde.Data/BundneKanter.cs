using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 «aktørlista, fire krav» krav 4] En kant med en generisk betegnelse som fra eller til («departementet»), der
/// betegnelsen i denne rettskilden er bundet til én bestemt aktør. <see cref="Posisjon"/>: <c>fra</c> eller <c>til</c>. <see cref="Kilde"/>:
/// <c>binding</c> (en vurdert navneformbinding) eller <c>regel</c> (standardregelen for termen). <see cref="Rute"/> er standardregelens rute
/// (<c>ressortfordeling</c>, <c>lovdata_felt</c> …) eller null.</summary>
public sealed record BundenKant(Guid KantId, Guid AktorId, string Posisjon, string Term, string Kilde, string? BindingStatus, string? Rute);

/// <summary>
/// [Ny, oppdraget 2026-12-18 krav 4] Kantene der en generisk betegnelse i lovteksten («departementet», «tingretten») er bundet til en bestemt aktør i
/// rettskilden kanten har hjemmel i. Bindingene lages andre steder (navneformbindingene, standardreglene); her leses de bare, med
/// <see cref="GeneriskNavneformTjeneste.LosOppAsync"/> for noden kanten har hjemmel i, så svaret er det samme som i appen.
/// <para>
/// En kant har et begrep (rolle eller klasse) som fra eller til, for eksempel rollen «departementet». Navneformene som prøves, er de generiske
/// navneformene (navneform uten aktør) med samme term, eller termen i bestemt form («tingrett» → «tingretten», «kommune» → «kommunen»). Bare svar
/// som peker på en aktør, tas med: en standardregel som peker på en klasse («kommunen» → klassen kommune), er arv gjennom klassen og vises der.
/// </para>
/// </summary>
public static class BundneKanter
{
    /// <summary>Termen og bestemt form. Ingen bøyning utover det: et ord som ikke står slik, bindes ikke her.</summary>
    public static IEnumerable<string> Former(string term)
    {
        var t = GeneriskNavneformTjeneste.NormaliserTerm(term);
        yield return t;
        if (t.EndsWith('e')) yield return t + "n";
        else if (!t.EndsWith("en") && !t.EndsWith("et")) { yield return t + "en"; yield return t + "et"; }
    }

    public static async Task<List<BundenKant>> ByggAsync(RegelIdeDbContext db, IReadOnlyCollection<StrukturkantEntitet> kanter, CancellationToken ct = default)
    {
        var medBegrep = kanter.Where(k => k.HjemmelRettskildeId != null && k.HjemmelEid != null && (k.FraBegrepId != null || k.TilBegrepId != null)).ToList();
        var begrepIder = medBegrep.SelectMany(k => new[] { k.FraBegrepId, k.TilBegrepId }).OfType<Guid>().Distinct().ToList();
        var termer = await db.Begreper.AsNoTracking().Where(b => begrepIder.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Term, ct);
        // De generiske navneformene (samme utvalg som GeneriskNavneformTjeneste.FinnAsync).
        var generiske = await db.Begreper.AsNoTracking()
            .Where(b => b.Navneformgrunn == VirksomhetsbegrepTjeneste.Generisk && b.Entitetsstatus == "gjeldende")
            .Select(b => new { b.Id, b.Term }).ToListAsync(ct);
        var perTerm = generiske.GroupBy(g => GeneriskNavneformTjeneste.NormaliserTerm(g.Term)).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
        var navneformer = termer.ToDictionary(t => t.Key, t => Former(t.Value).SelectMany(f => perTerm.GetValueOrDefault(f) ?? []).Distinct().ToList());

        var generisk = new GeneriskNavneformTjeneste(db);
        var ut = new List<BundenKant>();
        var cache = new Dictionary<(Guid, Guid, string), GeneriskOppslag>();
        foreach (var k in medBegrep)
        {
            foreach (var (node, posisjon) in new[] { (k.FraBegrepId, "fra"), (k.TilBegrepId, "til") })
            {
                if (node is not { } b || !navneformer.TryGetValue(b, out var nf)) continue;
                foreach (var n in nf)
                {
                    var nokkel = (n, k.HjemmelRettskildeId!.Value, k.HjemmelEid!);
                    if (!cache.TryGetValue(nokkel, out var o))
                        cache[nokkel] = o = await generisk.LosOppAsync(n, k.HjemmelRettskildeId.Value, k.HjemmelEid, ct);
                    if (o.Status is not (GeneriskOppslagstatus.Bundet or GeneriskOppslagstatus.Regel) || o.Referent?.VirksomhetId is not { } aktor) continue;
                    ut.Add(new BundenKant(k.Id, aktor, posisjon, termer[b], o.Status == GeneriskOppslagstatus.Bundet ? "binding" : "regel",
                        o.Binding?.Status, o.Regel?.Rute));
                    break;
                }
            }
        }
        return ut;
    }
}

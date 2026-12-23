using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 «aktørlista, fire krav» krav 3] Utfallet for én nedlagt aktør.</summary>
public static class Kjedestatus
{
    /// <summary>Kjeden går til nøyaktig én aktør som lever. Alt ansvaret følger den.</summary>
    public const string Entydig = "entydig";
    /// <summary>Kjeden deler seg (flere etterfølgere). Ansvaret fordeles etter forvaltningsansvaret for rettskilden: en kobling eller rettskilde
    /// går til den ene av etterfølgerne som forvalter rettskilden i dag. Det som ikke kan fordeles slik, blir et funn.</summary>
    public const string Fordeling = "fordeling";
    /// <summary>Kjeden kan ikke følges: ingen etterfølger, eller etterfølgeren er selv nedlagt uten videre kobling. Ansvaret blir et funn.</summary>
    public const string IkkeEntydig = "ikke_entydig";
}

/// <summary>[Ny, krav 3] Etterfølgerkjeden fra én nedlagt aktør. <see cref="Kjede"/> er aktørene i rekkefølge fra den nedlagte til den som lever
/// (bare ved <see cref="Kjedestatus.Entydig"/>). <see cref="Kandidater"/> er aktørene som lever og kan ha fått ansvaret (ved
/// <see cref="Kjedestatus.Fordeling"/>, og den ene ved entydig). <see cref="Kanter"/> er etterfølgerkantene kjeden bygger på.</summary>
public sealed record Etterfolgerkjede(Guid NedlagtId, string Navn, DateOnly? Nedlagt, string Status, Guid? Til, IReadOnlyList<Guid> Kjede,
    IReadOnlyList<Guid> Kandidater, string? Grunn, IReadOnlyList<Guid> Kanter);

/// <summary>
/// [Ny, oppdraget 2026-12-18 krav 3] Kjeden fra en nedlagt aktør til den som har ansvaret nå. Prosjekteieren: ansvaret til en utgått aktør skal
/// følge etterfølgerne fram til den aktive aktøren, så den aktive viser det komplette bildet; går det ikke entydig, er det et funn, ikke en gjetning.
/// <para>
/// <b>Etterfølgerne</b> er R etterfolger-kantene til aktøren (ikke avvist, gjeldende; fra = den som tar over) og <see cref="Virksomhet.ErstattetAvId"/>.
/// Forvaltningsdatabasen brukes ikke her: den er aldri hjemmel (CLAUDE.md §24), og en etterfølger den nevner, står bare som ekstern merknad i funnet
/// (<see cref="EtterfolgerFunnTjeneste"/>).
/// </para>
/// <para><b>Reglene</b>, i rekkefølge:</para>
/// <list type="number">
/// <item>Ingen etterfølger → <see cref="Kjedestatus.IkkeEntydig"/> («ingen etterfølger i modellen»).</item>
/// <item>Én etterfølger som lever → <see cref="Kjedestatus.Entydig"/>. Er den selv nedlagt, følges kjeden videre; ender den der ikke entydig, er
/// grunnen «etterfølgeren X er selv nedlagt …».</item>
/// <item>Flere etterfølgere → <see cref="Kjedestatus.Fordeling"/> med alle aktørene som lever i enden av hver gren. Ingen fordeling gjettes: hvert
/// enkelt ansvar går bare videre når nøyaktig én av kandidatene forvalter rettskilden det står i (<see cref="Eierskapsgrunnlag.Forvaltningsansvar"/>).</item>
/// </list>
/// </summary>
public static class Etterfolgerkjeder
{
    public static bool ErNedlagt(Virksomhet v, DateOnly idag) =>
        v.Livsstatus == "nedlagt" || v.ErstattetAvId != null || (v.GyldigTil is { } t && t < idag);

    public static async Task<Dictionary<Guid, Etterfolgerkjede>> ByggAsync(RegelIdeDbContext db, IReadOnlyCollection<Virksomhet> aktorer,
        CancellationToken ct = default)
    {
        var idag = DateOnly.FromDateTime(DateTime.Today);
        var perId = aktorer.ToDictionary(a => a.Id);
        var nedlagte = aktorer.Where(a => ErNedlagt(a, idag)).ToList();
        var ider = nedlagte.Select(a => a.Id).ToList();
        // Spørringsfilteret tar avviste og foreldede kanter.
        var kanter = await db.Strukturkanter.AsNoTracking()
            .Where(k => k.Kategori == Strukturkanter.Relasjon && k.Typekode == "etterfolger" && k.TilVirksomhetId != null && k.FraVirksomhetId != null
                        && ider.Contains(k.TilVirksomhetId.Value))
            .Select(k => new { k.Id, Fra = k.FraVirksomhetId!.Value, Til = k.TilVirksomhetId!.Value }).ToListAsync(ct);
        var etterfolgere = nedlagte.ToDictionary(a => a.Id, a =>
        {
            var e = kanter.Where(k => k.Til == a.Id && k.Fra != a.Id && perId.ContainsKey(k.Fra)).Select(k => (k.Fra, (Guid?)k.Id)).ToList();
            if (a.ErstattetAvId is { } x && x != a.Id && perId.ContainsKey(x) && e.All(y => y.Fra != x)) e.Add((x, null));
            return e;
        });

        var ut = new Dictionary<Guid, Etterfolgerkjede>();
        Etterfolgerkjede Los(Virksomhet a, HashSet<Guid> besokt)
        {
            if (ut.TryGetValue(a.Id, out var ferdig)) return ferdig;
            Etterfolgerkjede Ikke(string grunn, IReadOnlyList<Guid> kanterIVeien) =>
                new(a.Id, a.Navn, a.GyldigTil, Kjedestatus.IkkeEntydig, null, [], [], grunn, kanterIVeien);
            if (!besokt.Add(a.Id)) return Ikke("Etterfølgerkjeden går i ring.", []);
            var s = etterfolgere[a.Id].GroupBy(x => x.Fra).Select(g => (Fra: g.Key, Kanter: g.Select(x => x.Item2).OfType<Guid>().ToList())).ToList();
            Etterfolgerkjede svar;
            if (s.Count == 0) svar = Ikke("Ingen etterfølger i modellen (ingen R etterfolger-kant og ingen «erstattet av»).", []);
            else if (s.Count == 1)
            {
                var y = perId[s[0].Fra];
                if (!ErNedlagt(y, idag))
                    svar = new(a.Id, a.Navn, a.GyldigTil, Kjedestatus.Entydig, y.Id, [a.Id, y.Id], [y.Id], null, s[0].Kanter);
                else
                {
                    var videre = Los(y, besokt);
                    svar = videre.Status switch
                    {
                        Kjedestatus.Entydig => new(a.Id, a.Navn, a.GyldigTil, Kjedestatus.Entydig, videre.Til, [a.Id, .. videre.Kjede], videre.Kandidater, null,
                            [.. s[0].Kanter, .. videre.Kanter]),
                        Kjedestatus.Fordeling => new(a.Id, a.Navn, a.GyldigTil, Kjedestatus.Fordeling, null, [a.Id, y.Id], videre.Kandidater,
                            $"Etterfølgeren {y.Navn} er selv nedlagt og har flere etterfølgere.", [.. s[0].Kanter, .. videre.Kanter]),
                        _ => Ikke($"Etterfølgeren {y.Navn} er selv nedlagt, uten videre kobling: {videre.Grunn}", [.. s[0].Kanter, .. videre.Kanter]),
                    };
                }
            }
            else
            {
                var kandidater = new List<Guid>();
                var kanterIVeien = s.SelectMany(x => x.Kanter).ToList();
                foreach (var (fra, k) in s)
                {
                    var y = perId[fra];
                    if (!ErNedlagt(y, idag)) { kandidater.Add(y.Id); continue; }
                    var videre = Los(y, besokt);
                    kandidater.AddRange(videre.Kandidater);
                    kanterIVeien.AddRange(videre.Kanter);
                }
                kandidater = kandidater.Distinct().ToList();
                svar = kandidater.Count == 0
                    ? Ikke("Flere etterfølgere, men ingen av grenene ender i en aktør som lever.", kanterIVeien)
                    : new(a.Id, a.Navn, a.GyldigTil, Kjedestatus.Fordeling, null, [a.Id], kandidater,
                        $"{s.Count} etterfølgere uten fordeling i modellen; ansvaret fordeles etter hvem som forvalter rettskilden i dag.", kanterIVeien);
            }
            besokt.Remove(a.Id);
            ut[a.Id] = svar;
            return svar;
        }
        foreach (var a in nedlagte) Los(a, []);
        return ut;
    }

    /// <summary>Hvem av <paramref name="kjede"/>-kandidatene ansvaret for noe i <paramref name="rettskildeId"/> går til, og hvorfor. Null når det ikke
    /// kan avgjøres (funn). <paramref name="forvaltere"/> er aktørene som forvalter rettskilden i dag (direkte, ikke arvet).</summary>
    public static (Guid Til, string Fordeling)? Rut(Etterfolgerkjede kjede, Guid? rettskildeId, IReadOnlyDictionary<Guid, HashSet<Guid>> forvaltere)
    {
        if (kjede.Status == Kjedestatus.Entydig && kjede.Til is { } til) return (til, "eneste_etterfolger");
        if (kjede.Status != Kjedestatus.Fordeling || rettskildeId is not { } rid || !forvaltere.TryGetValue(rid, out var f)) return null;
        var treff = kjede.Kandidater.Where(f.Contains).ToList();
        return treff.Count == 1 ? (treff[0], "forvaltningsansvar") : null;
    }
}

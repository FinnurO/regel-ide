using Microsoft.EntityFrameworkCore;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data;

/// <summary>
/// [Ny, issue #508 AK4, juristrunden J3, prosjekteierens avgjørelse 2026-11-27] Slår opp Lovdatas presisering («ledd/6»,
/// «ledd/3/bokstav/a», «nummer/2») via forelder, nodetype og <c>nummer</c>, ikke ved å bygge en eId av den.
///
/// <para>
/// <b>Hvorfor:</b> Lovdata bruker det trykte nummeret, og vår eId bygges av løpenummeret (docs/08 §1.2). Før #508 ble «ledd/6» gjort
/// om til eId <c>ledd-6</c>. Der et utrykt «ledd» står foran (skatteloven § 10-5: «Vurderingen i bokstav a og b …» er <c>ledd-5</c>,
/// «(5)» er <c>ledd-6</c>, «(6)» er <c>ledd-7</c>; FOR-2015-12-18-1824 § 5-11: mellomoverskriften «Bransjer» er <c>ledd-1</c>), traff
/// det feil ledd. Bokstaven traff aldri, fordi det ikke fantes noen <c>bokstav-a</c>-eId. Målt i den delte basen 2026-11-27: ingen av de
/// 477 hjemlene med presisering traff feil ledd i dag, 12 når nå bokstaven.
/// </para>
///
/// <para>
/// <b>Regelen</b> (juristrunden J3): «ledd/N» er leddet med <c>nummer</c> N blant leddene direkte under noden. Har noden minst ett ledd
/// med trykt nummer (<see cref="Nummerkilder.ErTrykt"/>), teller bare de trykte. «bokstav/a», «nr/1», «nummer/1» og «punkt/1» er punktet
/// med <c>nummer</c> a eller 1 under, med samme regel for trykte. Andre ledd i presiseringen («setning/2») har ingen node. Ett treff:
/// gå videre. Ingen eller flere treff: stopp. Hjemmelen peker på det dypeste trinnet som er løst entydig, og resten lagres som uløst i
/// nodeform («ledd-4», «bokstav-a»), som før #508. Noder importert før #508 har løpenummeret i <c>nummer</c> og <c>nummer_kilde</c>
/// <c>lopenummer</c>; der gir regelen samme svar som det gamle eId-oppslaget.
/// </para>
/// </summary>
public static class PresiseringOppslag
{
    public sealed record Steg(string Ledd, string Verdi)
    {
        public string Nodeform => $"{Ledd}-{Verdi}";
    }

    /// <summary>«ledd/3/bokstav/a» → [(ledd, 3), (bokstav, a)]. En ujevn hale ignoreres i stedet for å gjettes.</summary>
    public static List<Steg> Del(string presisering)
    {
        var ledd = presisering.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var steg = new List<Steg>();
        for (var i = 0; i + 1 < ledd.Length; i += 2) steg.Add(new Steg(ledd[i], ledd[i + 1]));
        return steg;
    }

    public sealed record Kandidat(Guid Id, Guid? ParentNodeId, string Eid, string NodeType, string? Nummer, string? NummerKilde);

    /// <summary>
    /// Ren regel over et allerede hentet nodesett (alle noder i rettskilden, eller deltreet under <paramref name="startEid"/>).
    /// Returnerer eId-en til det dypeste entydige trinnet og resten av presiseringen i nodeform (null når alt er løst).
    /// </summary>
    public static (string Eid, string? Ulost) Los(string startEid, IReadOnlyList<Steg> steg, IReadOnlyList<Kandidat> noder)
    {
        var start = noder.FirstOrDefault(n => n.Eid == startEid);
        if (steg.Count == 0) return (startEid, null);
        if (start is null) return (startEid, string.Join('/', steg.Select(s => s.Nodeform)));

        // Barna finnes på eId-en (forelderens eId + ett segment), ikke på parent_node_id: eId-en er bygget av treet, og en node uten
        // parent_node_id (en paragraf- og kapittelfri lov, eller testdata) skal gi samme svar.
        static bool ErBarn(string eid, string forelder) =>
            eid.Length > forelder.Length + 1 && eid.StartsWith(forelder + "/", StringComparison.Ordinal) && eid.IndexOf('/', forelder.Length + 1) < 0;
        var gjeldende = start;
        var løst = 0;
        foreach (var s in steg)
        {
            var nodetype = s.Ledd switch
            {
                "ledd" => "ledd",
                "bokstav" or "nr" or "nummer" or "punkt" => "punkt",
                _ => null,
            };
            if (nodetype is null) break;
            var barn = noder.Where(n => n.NodeType == nodetype && ErBarn(n.Eid, gjeldende.Eid)).ToList();
            if (barn.Any(n => Nummerkilder.ErTrykt(n.NummerKilde))) barn = barn.Where(n => Nummerkilder.ErTrykt(n.NummerKilde)).ToList();
            var treff = barn.Where(n => string.Equals(n.Nummer, s.Verdi, StringComparison.Ordinal)).ToList();
            if (treff.Count != 1) break;
            gjeldende = treff[0];
            løst++;
        }
        var rest = steg.Skip(løst).ToList();
        return (gjeldende.Eid, rest.Count == 0 ? null : string.Join('/', rest.Select(s => s.Nodeform)));
    }

    /// <summary>Henter deltreet under <paramref name="hjemmelEid"/> i <paramref name="rettskildeId"/> og løser presiseringen.</summary>
    public static async Task<(string Eid, string? Ulost)> LosAsync(
        RegelIdeDbContext db, Guid rettskildeId, string hjemmelEid, string? presisering, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(presisering)) return (hjemmelEid, null);
        var steg = Del(presisering);
        if (steg.Count == 0) return (hjemmelEid, presisering);
        var under = hjemmelEid + "/";
        var noder = await db.RettskildeNoder.AsNoTracking()
            .Where(n => n.RettskildeId == rettskildeId && (n.Eid == hjemmelEid || n.Eid.StartsWith(under)))
            .Select(n => new Kandidat(n.Id, n.ParentNodeId, n.Eid, n.NodeType, n.Nummer, n.NummerKilde))
            .ToListAsync(ct);
        return Los(hjemmelEid, steg, noder);
    }
}

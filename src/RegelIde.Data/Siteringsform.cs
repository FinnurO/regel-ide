using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data;

/// <summary>
/// [Ny, issue #508 AK5, juristrunden J4, prosjekteierens avgjørelse 2026-11-27] Hvordan en paragraf med nummererte ledd siteres:
/// «nr. 4» eller «fjerde ledd». Visningen bruker svaret til å skrive leddets etikett; uten svar vises bare den trykte etiketten «(4)».
///
/// <para>
/// <b>Hvorfor ikke dokumentets art:</b> ferieloven § 5 er norsk lov, trykt «(1)» til «(6)», og siterer seg selv «nr. 4 annet ledd».
/// Eldre norske lover bruker «1.». Målt i den delte basen 2026-11-27: paragrafer trykt «(N)» siteres «N-te ledd» 1 859 ganger og «nr.»
/// 8 ganger i lenker fra Lovdata; paragrafer trykt «N.» siterer seg selv med «nr.» 1 555 ganger og «ledd» 90 ganger. Formen følger
/// altså stort sett trykket, men ikke alltid, og visningen skal ikke gjette.
/// </para>
///
/// <para>
/// <b>Rekkefølgen</b> (juristrunden J4):
/// (1) paragrafens egne entydige henvisninger, når den bare bruker én form: «nr. N» der N er et trykt leddnummer i paragrafen og ikke står
/// etter en henvisning til en annen paragraf, artikkel, lov, liste, et vedlegg eller et ledd; «N-te ledd» bare i paragrafer uten underledd
/// (i ferieloven § 9 og permitteringslønnsloven § 1 viser «første ledd» til et underledd). Har paragrafen en nummerert punktliste med tall,
/// teller ikke «nr.», fordi det kan vise til punktene.
/// (2) ellers lenketeksten i andre kilder som viser til akkurat denne paragrafens ledd (Lovdatas «…/§X/ledd/N»), når den bare bruker én
/// form. Dokumentets øvrige paragrafer avgjør ikke (det ville vært en slutning, J4).
/// (3) ellers null: bare etiketten.
/// </para>
/// </summary>
public static partial class Siteringsform
{
    public const string Nr = "nr";
    public const string Ledd = "ledd";

    private const string Ordenstall = "første|fyrste|annet|andre|tredje|fjerde|femte|sjette|sjuende|syvende|åttende|niende|tiende|ellevte|tolvte";

    [GeneratedRegex(@"(?<![§\w])[Nn]r\.\s*(\d+[a-z]?)\b")]
    private static partial Regex NrMønster();

    [GeneratedRegex(@"\b(?:" + Ordenstall + @")\s+ledd\b", RegexOptions.IgnoreCase)]
    private static partial Regex OrdenstallLeddMønster();

    /// <summary>Det som står like foran en henvisning og gjør at den viser til noe annet enn paragrafens egne nummererte ledd.</summary>
    [GeneratedRegex(@"(§+\s*[\w-]+|artikkel\s+\w+|art\.\s*\w+|\blov\w*|forordning\w*|direktiv\w*|vedlegg\s*\w*|kapittel\s*\w*|avtale\w*|\d{4}|\bledd\b|\bpunkt\w*|bokstav\s*\w|liste\w*|[Nn]r\.\s*\d+[a-z]?)\s*[,:]?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex FremmedForanMønster();

    public sealed record Node(string Eid, string NodeType, string? Nummer, string? NummerKilde, string? Tekst);

    /// <summary>Regel (1): paragrafens egen tekst. <paramref name="deltre"/> er paragrafen og alle noder under den.</summary>
    public static string? FraEgenTekst(string paragrafEid, IReadOnlyList<Node> deltre)
    {
        var ledd = deltre.Where(n => n.NodeType == "ledd" && ParentEr(n.Eid, paragrafEid)).ToList();
        var numre = ledd.Where(n => Nummerkilder.ErTrykt(n.NummerKilde) && n.Nummer is not null).Select(n => n.Nummer!).ToHashSet();
        if (numre.Count == 0) return null;
        var harUnderledd = deltre.Any(n => n.NodeType == "underledd");
        var harTallpunkt = deltre.Any(n => n.NodeType == "punkt" && n.NummerKilde == Nummerkilder.Tall);

        var nr = 0;
        var ord = 0;
        foreach (var t in deltre.Select(n => n.Tekst).OfType<string>())
        {
            if (!harTallpunkt)
            {
                foreach (Match m in NrMønster().Matches(t))
                {
                    if (numre.Contains(m.Groups[1].Value) && !FremmedForanMønster().IsMatch(t[Math.Max(0, m.Index - 30)..m.Index])) nr++;
                }
            }
            if (!harUnderledd)
            {
                foreach (Match m in OrdenstallLeddMønster().Matches(t))
                {
                    if (!FremmedForanMønster().IsMatch(t[Math.Max(0, m.Index - 30)..m.Index])) ord++;
                }
            }
        }
        return nr > 0 && ord == 0 ? Nr : ord > 0 && nr == 0 ? Ledd : null;
    }

    /// <summary>Regel (2): lenketekstene i andre kilder som viser til et ledd i paragrafen (tekst fra lenkestart og litt etter).</summary>
    public static string? FraLenketekst(IEnumerable<string> lenketekster)
    {
        var nr = 0;
        var ord = 0;
        foreach (var t in lenketekster)
        {
            if (OrdenstallLeddMønster().IsMatch(t)) ord++;
            else if (NrMønster().IsMatch(t)) nr++;
        }
        return nr > 0 && ord == 0 ? Nr : ord > 0 && nr == 0 ? Ledd : null;
    }

    private static bool ParentEr(string eid, string forelderEid) =>
        eid.StartsWith(forelderEid + "/", StringComparison.Ordinal) && eid.IndexOf('/', forelderEid.Length + 1) < 0;

    /// <summary>
    /// Siteringsformen for hver paragraf med trykte leddnummer i <paramref name="noder"/> (nodene i én versjon av rettskilden). Paragrafer
    /// uten svar er ikke med.
    /// </summary>
    public static async Task<Dictionary<string, string>> ForRettskildeAsync(
        RegelIdeDbContext db, string? eli, IReadOnlyList<RettskildeNodeEntitet> noder, CancellationToken ct = default)
    {
        var svar = new Dictionary<string, string>(StringComparer.Ordinal);
        var paragrafer = noder.Where(n => n.NodeType == "paragraf").ToList();
        if (paragrafer.Count == 0) return svar;
        var nummererte = noder.Where(n => n.NodeType == "ledd" && Nummerkilder.ErTrykt(n.NummerKilde)).Select(n => n.ParentNodeId).ToHashSet();
        var aktuelle = paragrafer.Where(p => nummererte.Contains(p.Id)).ToList();
        if (aktuelle.Count == 0) return svar;

        var mangler = new List<RettskildeNodeEntitet>();
        foreach (var p in aktuelle)
        {
            var under = p.Eid + "/";
            var deltre = noder.Where(n => n.Eid == p.Eid || n.Eid.StartsWith(under, StringComparison.Ordinal))
                .Select(n => new Node(n.Eid, n.NodeType, n.Nummer, n.NummerKilde, n.Tekst)).ToList();
            if (FraEgenTekst(p.Eid, deltre) is { } form) svar[p.Eid] = form;
            else mangler.Add(p);
        }
        if (mangler.Count == 0 || eli is null) return svar;

        // Regel (2): løpetekstreferanser med Lovdatas form «{paragraf}/ledd/N» i til_eid (de er ikke løst til noder, docs/35 §8).
        var prefiks = eli + "/";
        var lenker = await db.RettskildeReferanser.AsNoTracking()
            .Where(r => r.TilEid.StartsWith(prefiks) && r.TilEid.Contains("/ledd/") && r.TekstStart != null && r.TekstLengde != null)
            .Join(db.RettskildeNoder, r => r.FraNodeId, n => n.Id, (r, n) => new { r.TilEid, r.TekstStart, r.TekstLengde, n.Tekst })
            .ToListAsync(ct);
        foreach (var p in mangler)
        {
            var mål = p.Eid + "/ledd/";
            var tekster = lenker.Where(l => l.TilEid.StartsWith(mål, StringComparison.Ordinal) && l.Tekst is not null)
                .Select(l =>
                {
                    var start = Math.Min(l.TekstStart!.Value, l.Tekst!.Length);
                    var lengde = Math.Min(l.TekstLengde!.Value + 30, l.Tekst.Length - start);
                    return l.Tekst.Substring(start, lengde);
                });
            if (FraLenketekst(tekster) is { } form) svar[p.Eid] = form;
        }
        return svar;
    }
}

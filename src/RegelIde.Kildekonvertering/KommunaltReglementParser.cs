using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace RegelIde.Kildekonvertering;

/// <summary>Metadata for et kommunalt reglement, lest av en sidefil (data/kilder/raw-kommunal/*.json), ikke utledet.</summary>
public sealed record KommunaltReglementMetadata(
    string Tittel, string EierOrganisasjonsnummer, string VedtattAv, DateOnly Vedtaksdato, string Kortnavn);

/// <summary>
/// [Ny, barnehagedemoen PR 6, Johanns avgjørelse 2026-12-03] Parser et kommunalt reglement publisert som HTML (først: Stavanger kommunes
/// delegeringsreglement) til samme nodemodell og AKN som Lovdata-importen, med kildetypen <see cref="Kildetype.Reglement"/>.
/// <para>
/// Strukturen er dokumentets egen nummerering (docs/15 §13: «eId fra dokumentets egen nummerering»):
/// <list type="bullet">
/// <item><c>Kapittel N: Tittel</c> (h2) → kapittel, eId <c>kap-N</c>.</item>
/// <item><c>§ N-M Tittel</c> (h3) → paragraf, eId <c>§N-M</c>.</item>
/// <item><c>a)</c> i et avsnitt uten innrykk → ledd, eId <c>§N-M/ledd-a</c>, nummer <c>a</c>.</item>
/// <item>Listepunkter i et innrykket avsnitt eller en <c>&lt;ol&gt;</c> → punkt, eId <c>…/punkt-i</c>. Den første punkttypen i en liste
/// (romertall, tall eller bokstav) er punktnivået; punkter av en annen type inni lista er underpunkter og legges i punktets tekst (AKN-skriveren
/// skriver ikke underpunkter, se AknXmlSkriver.SkrivPunkt). To lister under samme ledd som begge starter på 1, får eId-suffiks
/// (<c>punkt-1</c>, <c>punkt-1_2</c>); nummeret er det dokumentet sier.</item>
/// <item>Fotnoter (<c>[1] …</c> til slutt) festes på paragrafen der markøren står.</item>
/// </list>
/// Tekst som ikke kan plasseres (før første paragraf), forkastes ikke stille: den står i <see cref="KommunaltReglementResultat.Uplassert"/>.
/// </para>
/// </summary>
public static class KommunaltReglementParser
{
    private static readonly Regex Kapittel = new(@"^Kapittel\s+(\d+)\s*[:.]\s*(.+)$");
    private static readonly Regex Paragraf = new(@"^§\s*(\d+(?:-\d+)?)\s+(.+)$");
    private static readonly Regex Bokstav = new(@"^([a-zæøå])\)\s*(.*)$");
    private static readonly Regex Romertall = new(@"^([ivxlc]+)\.\s+(.*)$");
    private static readonly Regex Tall = new(@"^(\d+)\.\s+(.*)$");
    private static readonly Regex Fotnote = new(@"^\[(\d+)\]\s*(.+)$");

    private enum Punkttype { Romertall, Tall, Bokstav }

    private sealed class Bygg
    {
        public required string Eid;
        public string? ParentEid;
        public NodeType NodeType;
        public string? Nummer;
        public string? Overskrift;
        public string KildeId = "";
        public readonly StringBuilder Tekst = new();
        public readonly List<Fotnote> Fotnoter = [];
        public int Rekkefolge;
    }

    public static KommunaltReglementResultat Parse(string html)
    {
        var start = html.IndexOf("plan__page__rich_text", StringComparison.Ordinal);
        if (start < 0) throw new FormatException("Fant ikke reglementsteksten (plan__page__rich_text). Ingenting er importert.");
        var innhold = html[start..];

        var noder = new List<Bygg>();
        var uplassert = new List<string>();
        var fotnoter = new Dictionary<string, string>();
        Bygg? kapittel = null, paragraf = null, ledd = null, punkt = null;
        Punkttype? listetype = null;
        var rekkefolge = 0;

        Bygg Ny(string eid, string? parent, NodeType type, string? nummer, string? overskrift, string kildeId)
        {
            var b = new Bygg { Eid = eid, ParentEid = parent, NodeType = type, Nummer = nummer, Overskrift = overskrift, KildeId = kildeId, Rekkefolge = rekkefolge++ };
            noder.Add(b);
            return b;
        }
        string UnikEid(string onsket)
        {
            if (noder.All(n => n.Eid != onsket)) return onsket;
            for (var i = 2; ; i++) if (noder.All(n => n.Eid != $"{onsket}_{i}")) return $"{onsket}_{i}";
        }
        static void Legg(StringBuilder sb, string linje) { if (sb.Length > 0) sb.Append('\n'); sb.Append(linje); }

        void Linje(string linje, bool liste, Punkttype? olType, string? olNummer)
        {
            var m = Fotnote.Match(linje);
            if (m.Success && paragraf is not null && !liste && olType is null && linje.StartsWith('['))
            {
                fotnoter[m.Groups[1].Value] = m.Groups[2].Value.Trim();
                return;
            }
            if (paragraf is null) { uplassert.Add(linje); return; }

            if (!liste)
            {
                var b = Bokstav.Match(linje);
                if (b.Success)
                {
                    ledd = Ny(UnikEid($"{paragraf.Eid}/ledd-{b.Groups[1].Value}"), paragraf.Eid, NodeType.Ledd, b.Groups[1].Value, null,
                        $"{paragraf.Nummer} {b.Groups[1].Value})");
                    punkt = null;
                    listetype = null;
                    Legg(ledd.Tekst, b.Groups[2].Value.Trim());
                    return;
                }
                Legg((ledd ?? paragraf).Tekst, linje);
                return;
            }

            // Et listepunkt: fra <ol> (nummeret er gitt) eller fra en linje i et innrykket avsnitt.
            (Punkttype Type, string Nummer, string Tekst)? element = olType is { } ot ? (ot, olNummer!, linje)
                : Romertall.Match(linje) is { Success: true } r ? (Punkttype.Romertall, r.Groups[1].Value, r.Groups[2].Value)
                : Tall.Match(linje) is { Success: true } t ? (Punkttype.Tall, t.Groups[1].Value, t.Groups[2].Value)
                : Bokstav.Match(linje) is { Success: true } bo ? (Punkttype.Bokstav, bo.Groups[1].Value, bo.Groups[2].Value)
                : null;
            if (element is null)
            {
                Legg((punkt ?? ledd ?? paragraf).Tekst, linje); // overskrift i lista eller fortsettelse
                return;
            }
            var (type, nummer, tekst) = element.Value;
            if (listetype is null || type == listetype)
            {
                listetype ??= type;
                var forelder = ledd ?? paragraf;
                punkt = Ny(UnikEid($"{forelder.Eid}/punkt-{nummer}"), forelder.Eid, NodeType.Punkt, nummer, null,
                    $"{forelder.KildeId} {nummer}.");
                Legg(punkt.Tekst, tekst.Trim());
            }
            else
            {
                // Et underpunkt (en annen nummertype enn lista begynte med): i punktets tekst, med nummeret.
                Legg((punkt ?? ledd ?? paragraf).Tekst, type == Punkttype.Bokstav ? $"{nummer}) {tekst.Trim()}" : $"{nummer}. {tekst.Trim()}");
            }
        }

        foreach (Match blokk in Regex.Matches(innhold, @"<(h2|h3|p|ol)\b([^>]*)>(.*?)</\1>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var tag = blokk.Groups[1].Value.ToLowerInvariant();
            var attr = blokk.Groups[2].Value;
            var kropp = blokk.Groups[3].Value;
            if (tag is "h2" or "h3")
            {
                var tekst = Rens(kropp);
                if (Kapittel.Match(tekst) is { Success: true } k)
                {
                    kapittel = Ny($"kap-{k.Groups[1].Value}", null, NodeType.Kapittel, k.Groups[1].Value, k.Groups[2].Value.Trim(), $"Kapittel {k.Groups[1].Value}");
                    paragraf = ledd = punkt = null; listetype = null;
                }
                else if (Paragraf.Match(tekst) is { Success: true } p)
                {
                    paragraf = Ny($"§{p.Groups[1].Value}", kapittel?.Eid, NodeType.Paragraf, $"§ {p.Groups[1].Value}", p.Groups[2].Value.Trim(),
                        $"§ {p.Groups[1].Value}");
                    ledd = punkt = null; listetype = null;
                }
                else if (tekst.Length > 0) Linje(tekst, liste: false, null, null);
                continue;
            }
            if (tag == "ol")
            {
                var type = Regex.Match(attr, "type=\"(.)\"").Groups[1].Value switch { "i" => Punkttype.Romertall, "a" => Punkttype.Bokstav, _ => Punkttype.Tall };
                var nr = int.TryParse(Regex.Match(attr, "start=\"(\\d+)\"").Groups[1].Value, out var s) ? s : 1;
                foreach (Match li in Regex.Matches(kropp, @"<li\b[^>]*>(.*?)</li>", RegexOptions.Singleline))
                {
                    var tekst = Rens(li.Groups[1].Value);
                    if (tekst.Length > 0) Linje(tekst, liste: true, type, Nummer(type, nr));
                    nr++;
                }
                continue;
            }
            var innrykk = attr.Contains("padding-left", StringComparison.OrdinalIgnoreCase);
            if (innrykk && punkt is null) listetype = null; // en ny liste begynner
            foreach (var del in Regex.Split(kropp, @"<br\s*/?>", RegexOptions.IgnoreCase))
            {
                var tekst = Rens(del);
                if (tekst.Length > 0) Linje(tekst, liste: innrykk, null, null);
            }
            if (!innrykk) { punkt = null; listetype = null; }
        }

        // Fotnoter på paragrafen der markøren «[n]» står.
        foreach (var (nr, tekst) in fotnoter)
        {
            var eier = noder.FirstOrDefault(n => n.Tekst.ToString().Contains($"[{nr}]"));
            var paragrafEid = eier is null ? null : eier.NodeType == NodeType.Paragraf ? eier.Eid : eier.Eid.Split('/')[0];
            var p = noder.FirstOrDefault(n => n.Eid == paragrafEid);
            if (p is null) uplassert.Add($"[{nr}] {tekst}");
            else p.Fotnoter.Add(new Fotnote(nr, tekst));
        }

        var resultat = noder.Select(b =>
        {
            var tekst = b.Tekst.Length > 0 ? b.Tekst.ToString() : null;
            return new RettskildeNode
            {
                Eid = b.Eid, Kildesystem = "kommune", KildeId = b.KildeId, ParentEid = b.ParentEid, NodeType = b.NodeType, Nummer = b.Nummer,
                Overskrift = b.Overskrift, Tekst = tekst, TekstHash = tekst is null ? null : LovdataIdentifikatorer.BeregnTekstHash(tekst),
                SorteringsRekkefolge = b.Rekkefolge, Fotnoter = b.Fotnoter,
                Segmenter = tekst is null ? null : [new TekstSegment(tekst, null, false)],
            };
        }).ToList();
        return new KommunaltReglementResultat(resultat, uplassert);
    }

    /// <summary>Hele konverteringen: noder, AKN og metadata. AKN-URI-en bruker eierens organisasjonsnummer (docs/15 §3.3, LÅST), aldri
    /// kommunenummeret, og er ikke en ELI (dokumentet er ikke kunngjort i Lovdata).</summary>
    public static (KonverteringResultat Konvertert, IReadOnlyList<string> Uplassert) Konverter(
        string html, KommunaltReglementMetadata meta, DateOnly? importDato = null)
    {
        var parset = Parse(html);
        var dato = importDato ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var uri = $"https://regel-ide.no/akn/no/kommune/{meta.EierOrganisasjonsnummer}/reglement/{meta.Vedtaksdato:yyyy-MM-dd}/{meta.Kortnavn}/nor";
        var metadata = new RettskildeMetadata
        {
            Kildetype = Kildetype.Reglement, Tittel = meta.Tittel, Kortnavn = meta.Kortnavn, Eli = uri, Datokode = $"{meta.Vedtaksdato:yyyy-MM-dd}",
            Utgiver = meta.VedtattAv, AnsvarligDepartement = [], FrbrAuthorHref = $"org-{meta.EierOrganisasjonsnummer}",
            FrbrAuthorShowAs = meta.VedtattAv,
        };
        var akn = AknXmlSkriver.Skriv(metadata, parset.Noder, dato);
        return (new KonverteringResultat
        {
            Metadata = metadata, Noder = parset.Noder, Referanser = [], Hjemler = [], Endringer = [], AknXml = akn, ImportDato = dato, RaaHtml = html,
        }, parset.Uplassert);
    }

    private static string Nummer(Punkttype type, int n) => type switch
    {
        Punkttype.Romertall => Romersk(n),
        Punkttype.Bokstav => ((char)('a' + n - 1)).ToString(),
        _ => n.ToString(),
    };

    private static string Romersk(int n)
    {
        (int V, string S)[] t = [(10, "x"), (9, "ix"), (5, "v"), (4, "iv"), (1, "i")];
        var sb = new StringBuilder();
        foreach (var (v, s) in t) while (n >= v) { sb.Append(s); n -= v; }
        return sb.ToString();
    }

    private static string Rens(string html)
    {
        var t = Regex.Replace(html, "<[^>]+>", "");
        t = WebUtility.HtmlDecode(t).Replace(' ', ' ');
        return Regex.Replace(t, @"\s+", " ").Trim();
    }
}

public sealed record KommunaltReglementResultat(IReadOnlyList<RettskildeNode> Noder, IReadOnlyList<string> Uplassert);

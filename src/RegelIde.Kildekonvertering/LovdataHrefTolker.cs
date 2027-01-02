using System.Text.RegularExpressions;

namespace RegelIde.Kildekonvertering;

public sealed record TolketHref(Kildetype Kildetype, string Datokode, string? Paragrafnummer)
{
    /// <summary>
    /// [Ny, hjemmel-presisjon-runden, 2026-09-10, issue #217] Paragrafnummeret ALENE, uten en
    /// eventuell presisering etter det.
    ///
    /// <para><see cref="Paragrafnummer"/> er bevisst uendret: det er ALT etter datokoden, altså
    /// «§13-1/ledd/4» for en href som presiserer et ledd. Alle eksisterende kallsteder
    /// (løpetekst-kryssreferanser) bygger paragraf-eId-er direkte fra det feltet, og å dele det opp
    /// der ville endret data de allerede har skrevet. De to egenskapene her er derfor et TILLEGG som
    /// hjemmel-stien bruker, ikke en omskriving.</para>
    /// </summary>
    public string? BareParagrafnummer => Paragrafnummer?.Split('/', 2)[0];

    /// <summary>
    /// Presiseringen etter paragrafnummeret, i Lovdatas EGEN form: «ledd/4», «ledd/3/bokstav/a»,
    /// «ledd/4/setning/2». <c>null</c> når href-en bare peker på paragrafen.
    ///
    /// <para>Målt i korpuset 2026-09-10 (400 forskrifter, 335 med hjemmelslinje, 1712
    /// paragrafnivå-lenker): 38 lenker har presiseringen i href-en, og NULL lenke har et ordenstall
    /// («fjerde ledd») i lenketeksten UTEN at href-en også har «/ledd/4». Presisjonen er altså
    /// struktur i kilden, ikke bare prosa — den skal leses, ikke tolkes ut av tekst.</para>
    /// </summary>
    public string? Presisering =>
        Paragrafnummer is null || !Paragrafnummer.Contains('/') ? null : Paragrafnummer.Split('/', 2)[1];
}

/// <summary>
/// Tolker Lovdatas interne href-mønster i løpetekst: "lov/{datokode}[/{§X-Y}]" eller
/// "forskrift/{datokode}[/{§X-Y}]" (data/kilder/README.md, bekreftet mot ekte data — kun disse to
/// prefiksene forekommer i dokumentkroppen). Header-metadata (EØS-henvisninger, «Endrer») bruker andre
/// prefikser («avtale/», «eu/») og behandles ikke her — de er bevisst utenfor kryssreferanse-steget
/// (§3.1 steg 6, Vedlegg A.7).
/// </summary>
public static partial class LovdataHrefTolker
{
    // [ENDRET, 2027-01-01] Datokoden må ha formen ÅÅÅÅ-MM-DD[-løpenummer], samme form som
    // LovdataIdentifikatorer.AvledEliFraDatokode krever. Før var den «[\d-]+». Da slapp en feilformet lenke i Lovdatas egne
    // data gjennom her og fikk ELI-avledningen til å kaste, slik at hele dokumentet ikke lot seg importere. Eksempelet er
    // FOR-2013-11-22-1404, gjeldende-uttrekket 2027-01-01: <a href="forskrift/20261208-2754">, uten bindestreker i datoen.
    // En slik lenke behandles nå som alle andre ukjente lenkemønstre: synlig tekst, ingen kryssreferanse. Lenkemålet
    // gjettes ikke.
    [GeneratedRegex(@"^(lov|forskrift)/(\d{4}-\d{2}-\d{2}(?:-\d+)?)(?:/(§.+))?$")]
    private static partial Regex HrefMønster();

    public static TolketHref? TolkLøpetekstHref(string href)
    {
        var m = HrefMønster().Match(href);
        if (!m.Success)
        {
            return null;
        }

        var kildetype = m.Groups[1].Value == "lov" ? Kildetype.Lov : Kildetype.Forskrift;
        var datokodeSuffiks = m.Groups[2].Value; // f.eks. "1989-06-02-27"
        var prefiks = kildetype == Kildetype.Lov ? "LOV" : "FOR";
        var datokode = $"{prefiks}-{datokodeSuffiks}";
        var paragraf = m.Groups[3].Success ? m.Groups[3].Value : null;
        return new TolketHref(kildetype, datokode, paragraf);
    }

    // [Ny, 2027-01-01] En lenke til et helt kapittel i en lov eller forskrift: «lov/2019-12-06-77/kapviii», «lov/1992-06-26-86/kap13».
    [GeneratedRegex(@"^(lov|forskrift)/(\d{4}-\d{2}-\d{2}(?:-\d+)?)/kap([0-9]+|[IVXLCDM]+|[ivxlcdm]+)$")]
    private static partial Regex KapittelHrefMønster();

    /// <summary>
    /// [Ny, 2027-01-01] Dokumentet en kapittellenke peker til. Lenken gir ikke noe paragrafnummer (<see cref="TolketHref.Paragrafnummer"/>
    /// er null). Kapittelnummeret står ikke i resultatet, fordi modellen ikke har noen global eId for kapitler i andre dokumenter
    /// (<see cref="LovdataIdentifikatorer.KapittelEid"/> er lokal). Brukes bare i hodefeltet «Hjemmel». Der gir lenken en hjemmel på
    /// dokumentnivå, samme form som en hjemmel til hele loven. Bekreftet i Lovdatas åpne datasett (2027-01-01): FOR-2020-12-11-2730 har
    /// «Hjemmel: lov/2019-12-06-77/kapviii». I løpeteksten er kapittellenker fortsatt ren tekst, som før.
    /// </summary>
    public static TolketHref? TolkKapittelHref(string href)
    {
        var m = KapittelHrefMønster().Match(href);
        if (!m.Success) return null;
        var kildetype = m.Groups[1].Value == "lov" ? Kildetype.Lov : Kildetype.Forskrift;
        var prefiks = kildetype == Kildetype.Lov ? "LOV" : "FOR";
        return new TolketHref(kildetype, $"{prefiks}-{m.Groups[2].Value}", null);
    }
}

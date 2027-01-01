using RegelIde.Kildekonvertering;

namespace RegelIde.Kildekonvertering.Tests;

/// <summary>
/// [Ny, 2027-01-01] Seks sentrale forskrifter lot seg ikke importere. Blant dem var forurensningsforskriften (FOR-2004-06-01-931).
/// Fem stoppet i <c>ParsePunkt</c> med «har ingen nestet &lt;article class="legalP"…&gt; og ingen &lt;span class="miscHeadline"&gt;».
/// Den sjette, FOR-2013-11-22-1404, stoppet i gjeldende-uttrekket 2027-01-01 på en feilformet lenke i Lovdatas egne data.
///
/// <para>Strukturen er lest i Lovdatas åpne datasett «gjeldende sentrale forskrifter», hentet 2027-01-01 (NLOD 2.0, kilde: Lovdata).
/// Proveniensen står i <c>data/kilder/raw-lovdata/sentrale-forskrifter-2027-01-01/README.md</c>. Det er ett
/// <c>marginIdArticle</c>-punkt som bare har marginnummeret, eventuelt fulgt av en liste:</para>
/// <list type="bullet">
/// <item>nummer og liste: forurensningsforskriften vedlegg I til kap. 36, punkt «6.4.» med a–c under seg;</item>
/// <item>bare nummer: FOR-2013-11-22-1404 vedlegg 4 del I, punkt «2.2.».</item>
/// </list>
/// <para>Med de samme fiksturene i hele arkivet (3 417 sf-filer) endret rettingen bare de åtte dokumentene som gikk fra feil til ok.
/// Nodene og referansene i de 3 389 andre var identiske.</para>
/// </summary>
public class MarginnummerUtenTekstKonverteringTests
{
    private static string Les(string filnavn) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Testdata", "Sentrale", filnavn));

    private static KonverteringResultat Forurensningsforskriften() =>
        LovdataKonverterer.Konverter(Les("forurensningsforskriften-FOR-2004-06-01-931.html"));

    private static KonverteringResultat FiskefartøyUtdrag() =>
        LovdataKonverterer.Konverter(Les("fiskefartoy-under-15m-FOR-2013-11-22-1404-utdrag-kap2-vedlegg4-delI.html"));

    [Fact]
    public void Punkt_med_bare_marginnummer_og_liste_blir_punkt_uten_egen_tekst_med_listen_som_underpunkter()
    {
        var resultat = Forurensningsforskriften();

        var punkt = resultat.Noder.Single(n => n.KildeId == "kapittel-10-kapittel-1-kapittel-9-punkt-39");
        Assert.Equal("kap-del8/rom-36/rom-vedleggI/punkt-39", punkt.Eid);
        Assert.Equal(NodeType.Punkt, punkt.NodeType);
        Assert.Equal("", punkt.Tekst);
        Assert.Empty(punkt.Segmenter!);

        var underpunkter = resultat.Noder.Where(n => n.ParentEid == punkt.Eid).OrderBy(n => n.SorteringsRekkefolge).ToList();
        Assert.Equal(
            ["kapittel-10-kapittel-1-kapittel-9-punkt-39-punkt-1", "kapittel-10-kapittel-1-kapittel-9-punkt-39-punkt-2",
             "kapittel-10-kapittel-1-kapittel-9-punkt-39-punkt-3"],
            underpunkter.Select(n => n.KildeId));
        Assert.All(underpunkter, n => Assert.Equal(NodeType.Punkt, n.NodeType));
        Assert.Equal("Drift av slakterier med en produksjonskapasitet på over 50 tonn skrotter/dag.", underpunkter[0].Tekst);
        Assert.Equal($"{punkt.Eid}/punkt-1", underpunkter[0].Eid);

        // Underpunktene kommer etter punktet og før neste punkt i dokumentrekkefølgen.
        Assert.All(underpunkter, n => Assert.True(n.SorteringsRekkefolge > punkt.SorteringsRekkefolge));
    }

    [Fact]
    public void Marginnummeret_tas_ikke_inn_i_teksten_akkurat_som_for_punkt_med_legalP()
    {
        var resultat = Forurensningsforskriften();

        var forrige = resultat.Noder.Single(n => n.KildeId == "kapittel-10-kapittel-1-kapittel-9-punkt-38");
        Assert.Equal(
            "Garving av huder og skinn, hvor behandlingskapasiteten er på over 12 tonn ferdige produkter per dag", forrige.Tekst);
        Assert.DoesNotContain(resultat.Noder, n => n.Tekst?.StartsWith("6.4.", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void Punkt_med_bare_marginnummer_blir_tomt_punkt_og_nummerrekken_holdes_hel()
    {
        var resultat = FiskefartøyUtdrag();

        var punkter = resultat.Noder
            .Where(n => n.KildeId is "kapittel-14-kapittel-1-punkt-4" or "kapittel-14-kapittel-1-punkt-5" or "kapittel-14-kapittel-1-punkt-6")
            .OrderBy(n => n.SorteringsRekkefolge)
            .ToList();
        Assert.Equal(3, punkter.Count);
        Assert.StartsWith("Sentralen skal minst kunne gi akustisk alarm", punkter[0].Tekst);
        Assert.Equal("", punkter[1].Tekst);
        Assert.Equal(NodeType.Punkt, punkter[1].NodeType);
        Assert.DoesNotContain(resultat.Noder, n => n.ParentEid == punkter[1].Eid);
        Assert.Equal("Sentralen skal gi akustisk feilvarsel ved feil på", punkter[2].Tekst);
        Assert.Equal(["4", "5", "6"], punkter.Select(n => n.Nummer));
    }

    [Fact]
    public void Feilformet_lenke_i_kilden_blir_synlig_tekst_uten_kryssreferanse()
    {
        // Lovdatas egne data (gjeldende-uttrekket 2027-01-01) har <a href="forskrift/20261208-2754">, uten bindestreker i datoen.
        // Før stoppet hele dokumentet i ELI-avledningen. Lenkemålet gjettes ikke.
        var resultat = FiskefartøyUtdrag();

        var ledd = resultat.Noder.Single(n => n.KildeId == "kapittel-2-paragraf-4-nummer-2");
        Assert.Equal(
            "(2) Blokker, sjakler og annet løst utstyr skal være dimensjonert i samsvar med forskrift om løfteinnretninger, løst " +
            "løfteutstyr og løfteoperasjoner på skip.",
            ledd.Tekst);
        Assert.All(ledd.Segmenter!, s => Assert.Null(s.ReferanseTilEid));
        Assert.DoesNotContain(resultat.Referanser, r => r.FraNodeEid == ledd.Eid);
    }

    [Theory]
    [InlineData("forskrift/20261208-2754")]
    [InlineData("forskrift/20261218-2981/§3")]
    [InlineData("lov/1989-06-2-27")]
    public void Href_med_feilformet_datokode_tolkes_ikke(string href) =>
        Assert.Null(LovdataHrefTolker.TolkLøpetekstHref(href));

    [Theory]
    [InlineData("lov/1989-06-02-27/§4-3", "LOV-1989-06-02-27", "§4-3")]
    [InlineData("lov/1967-02-10", "LOV-1967-02-10", null)]
    [InlineData("forskrift/2005-12-01-1392/§2", "FOR-2005-12-01-1392", "§2")]
    [InlineData("lov/2024-03-08-9/§13-1/ledd/4", "LOV-2024-03-08-9", "§13-1/ledd/4")]
    public void Href_med_gyldig_datokode_tolkes_som_for(string href, string datokode, string? paragraf)
    {
        var tolket = LovdataHrefTolker.TolkLøpetekstHref(href);
        Assert.NotNull(tolket);
        Assert.Equal(datokode, tolket.Datokode);
        Assert.Equal(paragraf, tolket.Paragrafnummer);
    }

    [Fact]
    public void Punkt_med_marginnummer_og_noe_annet_enn_lister_kaster_fortsatt()
    {
        // Samme form som punkt «6.4.», men med et ukjent element i stedet for lista. Skal kaste, ikke godtas (§3.3).
        var html = """
            <!DOCTYPE html><html lang="no"><head><title>Test</title></head><body>
            <header class="documentHeader" id="hode"><dl class="data-document-key-info">
            <dt class="legacyID">Datokode</dt><dd class="legacyID">FOR-2004-06-01-931</dd>
            <dt class="ministry">Departement</dt><dd class="ministry"><ul><li>Klima- og miljødepartementet</li></ul></dd>
            <dt class="title">Tittel</dt><dd class="title">Test</dd>
            </dl></header>
            <main class="documentBody" id="dokument"><h1>Test</h1>
            <section class="section" data-name="kap1" id="kapittel-1"><h2>Kapittel 1. Test</h2>
            <article class="marginIdArticle" id="kapittel-1-punkt-1"><span class="data-marginOriginalId">6.4.</span><div class="ukjent">x</div></article>
            </section></main></body></html>
            """;

        var ex = Assert.Throws<FormatException>(() => LovdataKonverterer.Konverter(html));
        Assert.Contains("uventet struktur", ex.Message);
    }
}

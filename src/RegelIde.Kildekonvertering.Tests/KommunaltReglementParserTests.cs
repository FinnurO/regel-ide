namespace RegelIde.Kildekonvertering.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 6] Stavanger kommunes delegeringsreglement (data/kilder/raw-kommunal), lest som kommunalt reglement. Spørsmålene:
/// får hver paragraf, hvert ledd og hvert punkt sin egen node med dokumentets nummerering? Står § 4-9 a med unntakene i–iii som punkter?
/// Blir underpunkter og en ny liste med samme nummer håndtert uten å miste tekst? Validerer AKN-en mot AKN 3.0-skjemaet?
/// </summary>
public class KommunaltReglementParserTests
{
    private static string LesFixture()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var f = Path.Combine(d.FullName, "data", "kilder", "raw-kommunal", "stavanger-delegeringsreglement.html");
            if (File.Exists(f)) return File.ReadAllText(f);
            d = d.Parent;
        }
        throw new FileNotFoundException("Fant ikke stavanger-delegeringsreglement.html.");
    }

    private static readonly KommunaltReglementMetadata Meta =
        new("Delegeringsreglement for Stavanger kommune", "964965226", "Bystyret", new DateOnly(2023, 10, 23), "delegeringsreglement");

    private static IReadOnlyList<RettskildeNode> Noder() => KommunaltReglementParser.Parse(LesFixture()).Noder;

    [Fact]
    public void Kapitler_og_paragrafer_er_dokumentets_egne()
    {
        var noder = Noder();
        Assert.Equal(7, noder.Count(n => n.NodeType == NodeType.Kapittel));
        Assert.Equal(42, noder.Count(n => n.NodeType == NodeType.Paragraf));
        var p = noder.Single(n => n.Eid == "§4-9");
        Assert.Equal(("§ 4-9", "Stavanger kommunes særskilte klagenemnd", "kap-4"), (p.Nummer, p.Overskrift, p.ParentEid));
    }

    [Fact]
    public void Paragraf_4_9_har_ledd_a_til_f_og_unntakene_i_til_iii_som_punkter()
    {
        var noder = Noder();
        Assert.Equal(["a", "b", "c", "d", "e", "f"], noder.Where(n => n.ParentEid == "§4-9").Select(n => n.Nummer));
        var a = noder.Single(n => n.Eid == "§4-9/ledd-a");
        Assert.StartsWith("Klagenemnda behandler klager på enkeltvedtak", a.Tekst);
        var punkter = noder.Where(n => n.ParentEid == "§4-9/ledd-a").ToList();
        Assert.Equal(["i", "ii", "iii"], punkter.Select(n => n.Nummer));
        Assert.Equal("De tilfeller der særlov fastsetter en annen klageinstans.", punkter[0].Tekst);
        Assert.Contains("forvaltningsloven § 28, andre ledd siste punkt", punkter[2].Tekst);
    }

    [Fact]
    public void Organlista_har_klagenemnda_som_punkt_9_og_den_andre_lista_far_eget_suffiks()
    {
        var noder = Noder();
        Assert.Equal("Stavanger kommunes særskilte klagenemnd", noder.Single(n => n.Eid == "§2-1/ledd-c/punkt-9").Tekst);
        // «11. By-/kommunedelsutvalg for:» har romertallene i–ix som underpunkter, i punktets tekst.
        Assert.Contains("i. Finnøy", noder.Single(n => n.Eid == "§2-1/ledd-c/punkt-11").Tekst);
        // «Andre kommunale organ» begynner på 1 igjen: eget suffiks, samme nummer.
        var andre = noder.Single(n => n.Eid == "§2-1/ledd-c/punkt-1_2");
        Assert.Equal(("1", "Partssammensatt utvalg"), (andre.Nummer, andre.Tekst));
    }

    [Fact]
    public void Ordnet_liste_og_fotnote_blir_punkter_og_fotnote_pa_paragrafen()
    {
        var noder = Noder();
        Assert.Equal("Klima, miljø og forurensning.", noder.Single(n => n.Eid == "§4-4/ledd-a/punkt-i").Tekst);
        var fotnote = Assert.Single(noder.Single(n => n.Eid == "§1-3").Fotnoter);
        Assert.StartsWith("Når det gjelder anker", fotnote.Tekst);
        Assert.Empty(KommunaltReglementParser.Parse(LesFixture()).Uplassert);
    }

    [Fact]
    public void AKN_er_et_reglement_med_kommunens_URI_og_validerer_mot_skjemaet()
    {
        var (k, _) = KommunaltReglementParser.Konverter(LesFixture(), Meta, new DateOnly(2026, 12, 3));
        Assert.Contains("<act name=\"reglement\">", k.AknXml);
        Assert.Contains("https://regel-ide.no/akn/no/kommune/964965226/reglement/2023-10-23/delegeringsreglement/nor", k.AknXml);
        Assert.DoesNotContain("lovdata", k.AknXml.ToLowerInvariant().Replace("lovdata.no", ""));
        Assert.Empty(AknXmlSkjemaValideringTests.Valider(k.AknXml));
    }
}

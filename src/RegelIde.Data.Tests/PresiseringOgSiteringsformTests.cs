using RegelIde.Kildekonvertering;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, issue #508 AK4 og AK5, juristrunden J3 og J4] De to rene reglene: presiseringsoppslaget via nummer og siteringsformen.
/// Nodene er bygget etter de ekte paragrafene (skatteloven § 10-5, FOR-2015-12-18-1824 § 5-11, ferieloven § 5, permitteringslønnsloven
/// § 1, GDPR art. 6); fixture-testene i Kildekonvertering.Tests viser at parseren lager dem slik.
/// </summary>
public class PresiseringOgSiteringsformTests
{
    private const string P = "https://lovdata.no/eli/lov/1999/03/26/14/nor/§10-5";

    private static readonly Guid ParId = Guid.NewGuid();

    private static PresiseringOppslag.Kandidat K(string hale, string type, string nummer, string kilde, Guid? forelder = null, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), forelder ?? ParId, $"{P}/{hale}", type, nummer, kilde);

    /// <summary>Skatteloven § 10-5 slik parseren lager den: «Vurderingen i bokstav a og b …» er et utrykt ledd mellom (4) og (5).</summary>
    private static List<PresiseringOppslag.Kandidat> Skatteloven10_5()
    {
        var ledd4 = Guid.NewGuid();
        var ledd7 = Guid.NewGuid();
        return
        [
            new(ParId, null, P, "paragraf", "§ 10-5", null),
            K("ledd-4", "ledd", "4", Nummerkilder.Tall, id: ledd4),
            K("ledd-4/punkt-1", "punkt", "a", Nummerkilder.Bokstav, ledd4),
            K("ledd-4/punkt-2", "punkt", "b", Nummerkilder.Bokstav, ledd4),
            K("ledd-5", "ledd", "5", Nummerkilder.Lopenummer),
            K("ledd-6", "ledd", "5", Nummerkilder.Tall),
            K("ledd-7", "ledd", "6", Nummerkilder.Tall, id: ledd7),
            K("ledd-7/punkt-1", "punkt", "a", Nummerkilder.Bokstav, ledd7),
        ];
    }

    [Fact]
    public void Ledd_6_er_leddet_trykt_6_ikke_eId_ledd_6()
    {
        Assert.Equal(($"{P}/ledd-7", (string?)null), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/6"), Skatteloven10_5()));
    }

    [Fact]
    public void Ledd_5_teller_bare_de_trykte_leddene()
    {
        Assert.Equal(($"{P}/ledd-6", (string?)null), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/5"), Skatteloven10_5()));
    }

    [Fact]
    public void Bokstav_treffer_punktet()
    {
        Assert.Equal(($"{P}/ledd-4/punkt-2", (string?)null), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/4/bokstav/b"), Skatteloven10_5()));
    }

    [Fact]
    public void Ulost_trinn_gir_dypeste_entydige_trinn_og_resten_som_ulost()
    {
        Assert.Equal(($"{P}/ledd-4", "bokstav-c"), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/4/bokstav/c"), Skatteloven10_5()));
        Assert.Equal(($"{P}/ledd-7", "setning-2"), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/6/setning/2"), Skatteloven10_5()));
    }

    [Fact]
    public void Ingen_treff_pa_leddet_gir_paragrafen_og_hele_presiseringen_som_ulost()
    {
        Assert.Equal((P, "ledd-12"), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/12"), Skatteloven10_5()));
    }

    [Fact]
    public void Flere_treff_er_ikke_entydig()
    {
        // To trykte ledd med samme nummer (finnes ikke i eksemplet, men regelen skal ikke velge det første).
        var noder = Skatteloven10_5();
        noder.Add(K("ledd-8", "ledd", "6", Nummerkilder.Tall));
        Assert.Equal((P, "ledd-6"), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/6"), noder));
    }

    [Fact]
    public void Noder_fra_for_508_gir_samme_svar_som_eId_oppslaget()
    {
        // Før samlekjøringen har alle ledd løpenummeret og nummerkilde lopenummer.
        List<PresiseringOppslag.Kandidat> noder =
        [
            new(ParId, null, P, "paragraf", "§ 10-5", null),
            K("ledd-1", "ledd", "1", Nummerkilder.Lopenummer),
            K("ledd-2", "ledd", "2", Nummerkilder.Lopenummer),
        ];
        Assert.Equal(($"{P}/ledd-2", (string?)null), PresiseringOppslag.Los(P, PresiseringOppslag.Del("ledd/2"), noder));
    }

    // ---------- Siteringsform ----------

    private const string F5 = "https://lovdata.no/eli/lov/1988/04/29/21/nor/§5";

    private static Siteringsform.Node L(string par, string hale, string type, string nummer, string kilde, string tekst) =>
        new($"{par}/{hale}", type, nummer, kilde, tekst);

    [Fact]
    public void Ferieloven_5_siterer_seg_selv_med_nr()
    {
        List<Siteringsform.Node> deltre =
        [
            new(F5, "paragraf", "§ 5", null, null),
            L(F5, "ledd-4", "ledd", "4", Nummerkilder.Tall, "(4) Arbeidstaker som arbeider på søndager kan kreve å få arbeidsfri."),
            L(F5, "ledd-4/underledd-2", "underledd", "2", Nummerkilder.Lopenummer, "Arbeidstaker kan kreve at tiden …"),
            L(F5, "ledd-6", "ledd", "6", Nummerkilder.Tall, "(6) Bestemmelsene i nr. 4 annet ledd kan fravikes ved tariffavtale."),
        ];
        Assert.Equal(Siteringsform.Nr, Siteringsform.FraEgenTekst(F5, deltre));
    }

    [Fact]
    public void Ordenstall_teller_ikke_i_paragraf_med_underledd()
    {
        // Permitteringslønnsloven § 1 nr. 2: «Som permittering etter første ledd» viser til underleddet, ikke til (1).
        const string p1 = "https://lovdata.no/eli/lov/1988/05/06/22/nor/§1";
        List<Siteringsform.Node> deltre =
        [
            new(p1, "paragraf", "§ 1", null, null),
            L(p1, "ledd-2", "ledd", "2", Nummerkilder.Tall, "(2) Med permittering menes i denne lov at arbeidstaker midlertidig fritas."),
            L(p1, "ledd-2/underledd-2", "underledd", "2", Nummerkilder.Lopenummer, "Som permittering etter første ledd regnes både fritak …"),
        ];
        Assert.Null(Siteringsform.FraEgenTekst(p1, deltre));
    }

    [Fact]
    public void Paragraf_uten_underledd_med_ordenstall_siteres_med_ledd()
    {
        List<Siteringsform.Node> deltre =
        [
            new(P, "paragraf", "§ 10-5", null, null),
            L(P, "ledd-1", "ledd", "1", Nummerkilder.Tall, "(1) Et morselskap kan kreve fradrag."),
            L(P, "ledd-2", "ledd", "2", Nummerkilder.Tall, "(2) Fradrag etter første ledd gis bare når …"),
        ];
        Assert.Equal(Siteringsform.Ledd, Siteringsform.FraEgenTekst(P, deltre));
    }

    [Fact]
    public void Begge_former_eller_henvisning_til_annen_paragraf_avgjor_ikke()
    {
        List<Siteringsform.Node> begge =
        [
            new(P, "paragraf", "§ 10-5", null, null),
            L(P, "ledd-1", "ledd", "1", Nummerkilder.Tall, "(1) Etter nr. 2 og første ledd …"),
            L(P, "ledd-2", "ledd", "2", Nummerkilder.Tall, "(2) Tekst."),
        ];
        Assert.Null(Siteringsform.FraEgenTekst(P, begge));

        List<Siteringsform.Node> fremmed =
        [
            new(P, "paragraf", "§ 10-5", null, null),
            L(P, "ledd-1", "ledd", "1", Nummerkilder.Tall, "(1) Etter § 10-4 første ledd og lov 17. juni 2005 nr. 2 …"),
            L(P, "ledd-2", "ledd", "2", Nummerkilder.Tall, "(2) Tekst."),
        ];
        Assert.Null(Siteringsform.FraEgenTekst(P, fremmed));
    }

    [Fact]
    public void Lenketekst_avgjor_nar_den_bare_bruker_en_form()
    {
        Assert.Equal(Siteringsform.Ledd, Siteringsform.FraLenketekst(["§ 5-11 første ledd", "§ 5-11 tredje ledd."]));
        Assert.Equal(Siteringsform.Nr, Siteringsform.FraLenketekst(["foreldelsesloven § 16 nr. 2 bokstav a"]));
        Assert.Null(Siteringsform.FraLenketekst(["§ 7 nr. 4", "§ 7 annet ledd"]));
        Assert.Null(Siteringsform.FraLenketekst(["§ 3-1 (3), dvs. emner"]));
    }
}

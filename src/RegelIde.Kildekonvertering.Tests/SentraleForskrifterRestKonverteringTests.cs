using RegelIde.Kildekonvertering;

namespace RegelIde.Kildekonvertering.Tests;

/// <summary>
/// [Ny, 2027-01-02] Resten av de sentrale forskriftene som ikke lot seg importere (<c>lovdata_importstatus</c>). De er rettet med strukturen
/// slik den faktisk står i Lovdatas åpne datasett «gjeldende sentrale forskrifter», hentet 2027-01-01 (NLOD 2.0, kilde: Lovdata).
/// Proveniensen står i <c>data/kilder/raw-lovdata/sentrale-forskrifter-2027-01-01/README.md</c>.
///
/// <para>Hele arkivet (3 417 sf-filer) ble konvertert før og etter. 19 dokumenter gikk fra feil til ok (27 mot master). Nodene og referansene i
/// alle dokumentene som var ok fra før, var identiske. Ett dokument feiler fortsatt: FOR-2026-10-09-2216 («Endrer» med paragrafnummer).</para>
/// </summary>
public class SentraleForskrifterRestKonverteringTests
{
    private static string Les(string filnavn) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Testdata", "Sentrale", filnavn));

    private static KonverteringResultat Konverter(string filnavn) => LovdataKonverterer.Konverter(Les(filnavn));

    private const string Hode = """
        <!DOCTYPE html><html lang="no"><head><title>Test</title></head><body>
        <header class="documentHeader" id="hode"><dl class="data-document-key-info">
        <dt class="legacyID">Datokode</dt><dd class="legacyID">FOR-2008-12-22-1623</dd>
        <dt class="ministry">Departement</dt><dd class="ministry"><ul><li>Helse- og omsorgsdepartementet</li></ul></dd>
        <dt class="title">Tittel</dt><dd class="title">Test</dd>
        </dl></header>
        <main class="documentBody" id="dokument"><h1>Test</h1>
        """;

    // ---------- Leddfortsettelse på kapittelnivå ----------

    [Fact]
    public void Leddfortsettelse_under_kapittel_etter_merknad_hoppes_over_og_etter_ledd_fortsetter_leddet()
    {
        // Vedlegget om mikrobiologiske kriterier: EU-konsolideringsmerkene «►M7» og «◄M7» står som <p class="leddfortsettelse">
        // rett under seksjonen. «►M7» står etter en merknad (defaultP) og hoppes over med den. «◄M7» står etter et ledd og fortsetter det.
        var resultat = Konverter("naeringsmiddelhygiene-FOR-2008-12-22-1623-utdrag-mikrobiologiske-kriterier-vedlegg.html");

        var ledd = resultat.Noder.Single(n => n.KildeId == "kapittel-10-kapittel-4-kapittel-1-kapittel-1-kapittel-1-ledd-1");
        Assert.Equal("De angitte grenseverdiene viser til hver prøveenhet som er undersøkt.◄M7", ledd.Tekst);
        Assert.DoesNotContain(resultat.Noder, n => n.Tekst?.Contains("►M7") == true);
    }

    [Fact]
    public void Leddfortsettelse_forst_i_kapittel_uten_noe_foran_kaster_fortsatt()
    {
        var html = Hode + """
            <section class="section" data-name="kap1" id="kapittel-1"><h2>Kapittel 1. Test</h2>
            <p class="leddfortsettelse">x</p>
            </section></main></body></html>
            """;

        var ex = Assert.Throws<NotSupportedException>(() => LovdataKonverterer.Konverter(html));
        Assert.Contains("har ingen forutgående ledd/punkt", ex.Message);
    }

    // ---------- Kapitteloverskrift med et annet nummer enn data-name ----------

    [Fact]
    public void Kapitteloverskrift_med_annet_synlig_nummer_enn_data_name_beholdes_ordrett_som_tittel()
    {
        // Forordning (EU) 2017/2468 i FOR-2017-07-25-1215: seksjonen har data-name="kap2", men overskriften er «KAPITTEL IV<br />YTTERLIGERE …».
        var resultat = Konverter("nye-naeringsmidler-FOR-2017-07-25-1215-utdrag-forordning-2017-2468-kap4.html");

        var kapittel = resultat.Noder.Single(n => n.KildeId == "kapittel-1-kapittel-1-kapittel-1-kapittel-4");
        Assert.Equal(NodeType.Kapittel, kapittel.NodeType);
        Assert.Equal("2", kapittel.Nummer);
        Assert.Equal("kap-2", kapittel.Eid);
        Assert.Equal("KAPITTEL IVYTTERLIGERE SAKSBEHANDLINGSREGLER OG ANDRE KRAV", kapittel.Overskrift);
    }

    [Fact]
    public void Kapitteloverskrift_med_samme_nummer_som_data_name_far_fortsatt_nummeret_fjernet()
    {
        var html = Hode + """
            <section class="section" data-name="kapIV" id="kapittel-1"><h2>KAPITTEL IV<br />YTTERLIGERE KRAV</h2>
            <article class="legalP" id="kapittel-1-ledd-1">Tekst.</article>
            </section></main></body></html>
            """;

        var kapittel = LovdataKonverterer.Konverter(html).Noder.Single(n => n.NodeType == NodeType.Kapittel);
        Assert.Equal("YTTERLIGERE KRAV", kapittel.Overskrift);
    }

    // ---------- div.box ----------

    [Fact]
    public void Ramme_div_box_under_kapittel_er_gjennomsiktig()
    {
        // FOR-2021-03-01-622 Del II: <div class="box"> rundt en innledende merknad (defaultP). Merknaden hoppes over, som uten ramme.
        var resultat = Konverter("menerstatning-pasientskader-FOR-2021-03-01-622-utdrag-del2.html");

        var kapittel = Assert.Single(resultat.Noder);
        Assert.Equal("kapittel-2", kapittel.KildeId);
        Assert.Equal("Del II. Invaliditetstabell", kapittel.Overskrift);
    }

    [Fact]
    public void Ramme_div_box_med_ledd_gir_vanlige_ledd()
    {
        // Samme form som standardskjemaene i FOR-2018-06-22-954: <div class="box"> med legalP-ledd rett under seksjonen.
        var html = Hode + """
            <section class="section" data-name="kap1" id="kapittel-1"><h2>Kapittel 1. Skjema</h2>
            <div class="box"><article class="legalP" id="kapittel-1-ledd-1">Første.</article><article class="legalP" id="kapittel-1-ledd-2">Andre.</article></div>
            </section></main></body></html>
            """;

        var ledd = LovdataKonverterer.Konverter(html).Noder.Where(n => n.NodeType == NodeType.Ledd).OrderBy(n => n.SorteringsRekkefolge).ToList();
        Assert.Equal(["Første.", "Andre."], ledd.Select(n => n.Tekst));
        Assert.Equal(["kapittel-1-ledd-1", "kapittel-1-ledd-2"], ledd.Select(n => n.KildeId));
    }

    // ---------- figure og språkomslag i løpeteksten ----------

    [Fact]
    public void Figur_i_lopeteksten_gir_alt_tekst_og_figurtekst()
    {
        var resultat = Konverter("nettoinnhold-ferdigpakninger-FOR-2021-06-16-2130.html");

        var punkt = resultat.Noder.Single(n => n.KildeId == "kapittel-2-paragraf-6-punkt-3");
        Assert.EndsWith("volum. [bilde: Bilde av utforming av e-merke] Figur 1. Utforming av e-merket", punkt.Tekst);
    }

    [Fact]
    public void Lister_i_sprakomslag_div_lang_blir_underpunkter()
    {
        // FOR-2025-03-07-529 § 7-1 fjerde ledd: karakterskalaen på bokmål og engelsk står i <div lang="nb"> og <div lang="en">, hver med en liste.
        var resultat = Konverter("fagskulen-vestland-FOR-2025-03-07-529-utdrag-kap7.html");

        var forelder = resultat.Noder.Single(n => n.KildeId == "kapittel-7-paragraf-1-nummer-4-punkt-1");
        var underpunkter = resultat.Noder.Where(n => n.ParentEid == forelder.Eid).OrderBy(n => n.SorteringsRekkefolge).ToList();
        Assert.Equal(
            ["kapittel-7-paragraf-1-nummer-4-punkt-1-ledd-1-punkt-1", "kapittel-7-paragraf-1-nummer-4-punkt-1-ledd-1-punkt-2"],
            underpunkter.Select(n => n.KildeId));
        Assert.StartsWith("Bokmål:", underpunkter[0].Tekst);
        Assert.StartsWith("Engelsk:", underpunkter[1].Tekst);
        Assert.DoesNotContain("Bokmål:", forelder.Tekst);
    }

    // ---------- Hjemmel til et helt kapittel ----------

    [Fact]
    public void Hjemmel_til_kapittel_blir_hjemmel_pa_dokumentniva()
    {
        var resultat = Konverter("godtgjorelse-ledende-personer-FOR-2020-12-11-2730.html");

        Assert.Equal(
            ["https://lovdata.no/eli/lov/1997/06/13/45/nor/§6-16a", "https://lovdata.no/eli/lov/1997/06/13/45/nor/§6-16b",
             "https://lovdata.no/eli/lov/2019/12/06/77/nor"],
            resultat.Hjemler.OrderBy(h => h.Sorteringsrekkefolge).Select(h => h.Eid));
    }

    [Theory]
    [InlineData("lov/2019-12-06-77/kapviii", "LOV-2019-12-06-77")]
    [InlineData("lov/1992-06-26-86/kap13", "LOV-1992-06-26-86")]
    [InlineData("forskrift/2004-06-01-931/kapVI", "FOR-2004-06-01-931")]
    public void Kapittelhref_tolkes_til_dokumentet(string href, string datokode)
    {
        var tolket = LovdataHrefTolker.TolkKapittelHref(href);
        Assert.NotNull(tolket);
        Assert.Equal(datokode, tolket.Datokode);
        Assert.Null(tolket.Paragrafnummer);
        Assert.Null(LovdataHrefTolker.TolkLøpetekstHref(href)); // i løpeteksten er en kapittellenke fortsatt ren tekst
    }

    [Theory]
    [InlineData("lov/2019-12-06-77/kapviii/ledd/2")]
    [InlineData("lov/20191206-77/kapviii")]
    [InlineData("lov/2019-12-06-77/kap")]
    public void Andre_former_er_ikke_kapittelhref(string href) => Assert.Null(LovdataHrefTolker.TolkKapittelHref(href));
}

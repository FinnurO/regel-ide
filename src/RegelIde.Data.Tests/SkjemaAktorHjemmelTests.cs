using System.Text.Json;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, oppdraget 2026-12-23, docs/40] De rene delene av skjemakoblingen: eId til klartekst, lovnavn til nøkler, Lovdata-id til ELI,
/// oppslaget i lovregisteret (kortnavn foran tittel, endringsvedtak og referanser utenfor navneoppslaget), terskelen for sikker og usikker,
/// tolkingen av KI-svaret, og at konfigurasjonen i data/fasit/skjema leses.
/// </summary>
public class SkjemaAktorHjemmelTests
{
    [Theory]
    [InlineData("§20/ledd-1", "§ 20 første ledd")]
    [InlineData("§18a", "§ 18 a")]
    [InlineData("§29-3/ledd-2", "§ 29-3 andre ledd")]
    [InlineData("§16a/ledd-12", "§ 16 a 12. ledd")]
    [InlineData("kapittel-3", "kapittel-3")]
    public void Etikett_gir_paragraf_og_ledd_i_klartekst(string eid, string forventet) =>
        Assert.Equal(forventet, Skjemakoblinger.Etikett(eid));

    [Fact]
    public void KortEid_fjerner_eli_prefikset()
    {
        const string eli = "https://lovdata.no/eli/lov/1991/07/04/47/nor";
        Assert.Equal("§20/ledd-1", Skjemakoblinger.KortEid(eli + "/§20/ledd-1", eli));
        Assert.Equal("annen/§1", Skjemakoblinger.KortEid("annen/§1", eli));
    }

    [Theory]
    [InlineData("LOV-1991-07-04-47", "https://lovdata.no/eli/lov/1991/07/04/47/nor")]
    [InlineData("FOR-2004-06-01-0931", "https://lovdata.no/eli/forskrift/2004/06/01/931/nor")]
    [InlineData("for-2004-06-01-931", "https://lovdata.no/eli/forskrift/2004/06/01/931/nor")]
    [InlineData("ekteskapsloven", null)]
    [InlineData(null, null)]
    public void EliFraLovdataId(string? id, string? eli) => Assert.Equal(eli, Skjemakoblinger.EliFraLovdataId(id));

    [Fact]
    public void Lovnokler_dekker_kortnavn_forkortelse_og_parentesen_i_tittelen()
    {
        var n = Skjemakoblinger.Lovnokler("Lov om ekteskap (ekteskapsloven)", "Ekteskapsloven – el").ToList();
        Assert.Contains(Skjemakoblinger.NormaliserLovnavn("ekteskapsloven"), n);
        Assert.Contains(Skjemakoblinger.NormaliserLovnavn("Lov om ekteskap"), n);
    }

    private static SkjemaAktorHjemmelTjeneste.Lovregister Register() => new(
    [
        new(Guid.NewGuid(), "Lov om ekteskap (ekteskapsloven)", "Ekteskapsloven – el", "https://lovdata.no/eli/lov/1991/07/04/47/nor", "Lov", "primaer", "ja"),
        new(Guid.NewGuid(), "Forskrift om pasienters, ledsageres og pårørendes rett til dekning av utgifter ved reise til helsetjenester (pasientreiseforskriften)",
            "Pasientreiseforskriften", "https://lovdata.no/eli/forskrift/2015/06/25/793/nor", "Forskrift", "primaer", "ja"),
        new(Guid.NewGuid(), "Forskrift om endring i forskrift om pasienters, ledsageres og pårørendes rett til dekning av utgifter ved reise til helsetjenester (pasientreiseforskriften)",
            "Endr. i pasientreiseforskriften", "https://lovdata.no/eli/forskrift/2026/06/09/1053/nor", "Forskrift", "primaer", "ikke_i_kraft", Endring: true),
        new(Guid.NewGuid(), "Lov om saksbehandlingen i offentlig forvaltning (forvaltningsloven)", "Forvaltningsloven",
            "https://lovdata.no/eli/lov/2025/06/20/81/nor", "Lov", "primaer", "ikke_i_kraft"),
        new(Guid.NewGuid(), "Lov om behandlingsmåten i forvaltningssaker (forvaltningsloven)", "Forvaltningsloven – fvl",
            "https://lovdata.no/eli/lov/1967/02/10/nor", "Lov", "primaer", "ja"),
        new(Guid.NewGuid(), "https://lovdata.no/eli/forskrift/2004/06/01/931/nor", null, "https://lovdata.no/eli/forskrift/2004/06/01/931/nor",
            "Forskrift", "referanse"),
    ]);

    [Fact]
    public void Lovregisteret_finner_kortnavn_og_lar_endringsvedtaket_ligge()
    {
        var r = Register();
        Assert.Equal("https://lovdata.no/eli/lov/1991/07/04/47/nor", r.Finn("ekteskapsloven")?.Eli);
        Assert.Equal("https://lovdata.no/eli/forskrift/2015/06/25/793/nor", r.Finn("pasientreiseforskriften")?.Eli);
    }

    [Fact]
    public void Lovregisteret_velger_den_som_er_i_kraft_ved_likt_navn()
    {
        Assert.Equal("https://lovdata.no/eli/lov/1967/02/10/nor", Register().Finn("forvaltningsloven")?.Eli);
        Assert.Equal("https://lovdata.no/eli/lov/2025/06/20/81/nor", Register().Finn("forvaltningsloven", "LOV-2025-06-20-81")?.Eli);
    }

    [Fact]
    public void En_referanse_finnes_bare_med_Lovdata_id_og_er_merket_som_referanse()
    {
        var r = Register();
        Assert.Null(r.Finn("forurensningsforskriften"));
        var rad = r.Finn("forurensningsforskriften", "FOR-2004-06-01-931");
        Assert.NotNull(rad);
        Assert.Equal("referanse", rad.Importrolle);
    }

    // Terskelen i testene er satt her, uavhengig av den målte terskelen i skjemakobling.json (der hjemmelen fra KI aldri er sikker), så
    // testene prøver logikken i Klassifiser og ikke dagens innstilling.
    private static readonly SkjemaTerskel Terskel = new("test", ["ja"], ["hoy", "middels"], ["ja", "delvis"], ["intern", "informasjon"], ["hoy"],
        ["hoy", "middels"], ["hoy"]);

    internal static string FinnKonfig()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var kandidat = Path.Combine(d.FullName, "data", "fasit", "skjema", "skjemakobling.json");
            if (File.Exists(kandidat)) return kandidat;
            d = d.Parent;
        }
        throw new FileNotFoundException("Fant ikke data/fasit/skjema/skjemakobling.json.");
    }

    private static SkjemaAktorHjemmelTjeneste.Signal Signal(string konfidens = "hoy", bool erUtgiver = true, string? kontrollAktor = "ja",
        bool harHjemmel = true, string? kontrollHjemmel = "ja", bool stotte = false, bool utenLovhjemmel = false, string art = "myndighetsutovelse",
        IReadOnlyList<string>? ikkeImportert = null) =>
        new(art, konfidens, true, erUtgiver, kontrollAktor, harHjemmel, utenLovhjemmel, kontrollHjemmel, stotte, true, [], null, false, ikkeImportert);

    [Fact]
    public void Kontroll_ja_og_hoy_konfidens_er_sikkert_i_begge_lag()
    {
        var (a, _, h, _) = SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, Signal());
        Assert.Equal("sikker", a);
        Assert.Equal("sikker", h);
    }

    [Fact]
    public void Kontroll_nei_for_aktoren_gjor_aktoren_usikker()
    {
        var (a, grunn, _, _) = SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, Signal(kontrollAktor: "nei"));
        Assert.Equal("usikker", a);
        Assert.Contains("en annen", grunn);
    }

    [Fact]
    public void Delegert_myndighet_holder_for_utgiveren_men_ikke_for_en_annen()
    {
        Assert.Equal("sikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, Signal(konfidens: "middels", kontrollAktor: "delegert")).Aktor);
        Assert.Equal("usikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, Signal(erUtgiver: false, kontrollAktor: "delegert")).Aktor);
    }

    [Fact]
    public void Delvis_kontroll_er_sikker_bare_med_stotte_fra_en_kompetansekant()
    {
        Assert.Equal("usikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, Signal(kontrollHjemmel: "delvis")).Hjemmel);
        Assert.Equal("sikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, Signal(kontrollHjemmel: "delvis", stotte: true)).Hjemmel);
    }

    [Fact]
    public void Tilskudd_uten_lovhjemmel_er_usikkert_med_egen_grunn()
    {
        var (_, _, h, grunn) = SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel,
            Signal(art: "tilskudd", harHjemmel: false, kontrollHjemmel: null, utenLovhjemmel: true));
        Assert.Equal("usikker", h);
        Assert.Contains("Tilskudd", grunn);
    }

    [Fact]
    public void Ikke_importert_rettskilde_gir_egen_grunn()
    {
        var (_, _, h, grunn) = SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel,
            Signal(harHjemmel: false, kontrollHjemmel: null, ikkeImportert: ["forurensningsforskriften (FOR-2004-06-01-931)"]));
        Assert.Equal("usikker", h);
        Assert.Contains("referanse", grunn);
    }

    [Fact]
    public void KI_svaret_tolkes_ogsa_i_kodeblokk()
    {
        var a = SkjemaAktorHjemmelTjeneste.TolkSvar("```json\n{\"skjema\":[{\"id\":\"S1\"}]}\n```", "skjema");
        Assert.NotNull(a);
        Assert.Single(a);
        Assert.Null(SkjemaAktorHjemmelTjeneste.TolkSvar("ikke json", "skjema"));
    }

    [Fact]
    public void Innholdsnokkelen_er_stabil_og_avhenger_av_promptversjonen()
    {
        var a = Skjemakoblinger.Innholdsnokkel("v1", "Søknad", "b", "t");
        Assert.Equal(a, Skjemakoblinger.Innholdsnokkel("v1", "Søknad", "b", "t"));
        Assert.NotEqual(a, Skjemakoblinger.Innholdsnokkel("v2", "Søknad", "b", "t"));
    }

    [Fact]
    public void Den_maalte_terskelen_gjor_aldri_hjemmelen_fra_KI_sikker()
    {
        var t = SkjemakoblingKonfig.Les(FinnKonfig()).Terskel;
        Assert.Equal("usikker", SkjemaAktorHjemmelTjeneste.Klassifiser(t, Signal(stotte: true)).Hjemmel);
        Assert.Equal("sikker", SkjemaAktorHjemmelTjeneste.Klassifiser(t, Signal(konfidens: "middels", kontrollAktor: "usikker")).Aktor);
    }

    [Fact]
    public void Reglene_fra_juristrunden_leses_med_konfigurasjonen()
    {
        var k = SkjemakoblingKonfig.Les(FinnKonfig());
        Assert.Contains(k.Regler, r => r.Id.StartsWith("jurist-", StringComparison.Ordinal));
        Assert.All(k.Regler, r => Assert.NotEmpty(r.Kilder));
    }

    [Fact]
    public void Konfigurasjonen_har_kildene_i_rekkefolgen()
    {
        var k = SkjemakoblingKonfig.Les(FinnKonfig());
        Assert.Contains("statsforvalter_tjeneste", k.Kilder.Keys);
        Assert.Contains("fylkeskommune_dialogtjeneste", k.Kilder.Keys);
        Assert.All(k.Kilder.Keys, kilde => Assert.Contains(kilde, Skjemakoblinger.Rekkefolge));
    }
}

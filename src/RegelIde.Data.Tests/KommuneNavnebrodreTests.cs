namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny 2026-12-24, k5-08 i docs/40 §9] <see cref="KommuneNavnebrodre"/> mot det ekte øyeblikksbildet i <c>Seed/brreg-kommuner.json</c>:
/// <list type="bullet">
/// <item>Hvilken Herøy og hvilken Våler eier et skjemadomene?</item>
/// <item>Har Os, Sande og Bø navnebrødre i dag (nei, etter kommunereformen 2020)?</item>
/// </list>
/// Ren lesing, ingen database.
/// </summary>
public class KommuneNavnebrodreTests
{
    private static readonly KommuneNavnebrodre Register = KommuneNavnebrodre.FraStandardmappe()
        ?? throw new InvalidOperationException("Seed/brreg-kommuner.json mangler i testutdataene.");

    [Theory]
    [InlineData("https://skjema.heroy.kommune.no/skjema/HER078/x", "heroy.kommune.no")]
    [InlineData("www.heroy-no.kommune.no/", "heroy-no.kommune.no")]
    [InlineData("os.kommune.no", "os.kommune.no")]
    [InlineData("https://skjema.kf.no/boe/1", "kf.no")]
    [InlineData("", null)]
    public void Basisdomenet_leses_av_url_og_hjemmeside(string inn, string? forventet) =>
        Assert.Equal(forventet, KommuneNavnebrodre.Basisdomene(inn));

    [Fact]
    public void Heroy_avgjores_av_domenet_ikke_av_orgnr_i_kilden()
    {
        const string nordland = "872417982", more = "964978840";
        Assert.Equal(new[] { more }, Register.Navnebrodre(nordland));
        var a = Register.Avgjor(nordland, "https://skjema.heroy.kommune.no/skjema/HER041/HyringssvarInnspel");
        Assert.Equal(KommuneNavnebrodre.Utfall.Navnebrors, a.Utfall);
        Assert.Equal(more, a.EierOrgnr);
        Assert.Equal(KommuneNavnebrodre.Utfall.Egen, Register.Avgjor(more, "https://skjema.heroy.kommune.no/skjema/HER041/x").Utfall);
        Assert.Equal(KommuneNavnebrodre.Utfall.Egen, Register.Avgjor(nordland, "https://www.heroy-no.kommune.no/skjema").Utfall);
        Assert.Equal(KommuneNavnebrodre.Utfall.Uavklart, Register.Avgjor(nordland, "https://skjema.no/heroy/1").Utfall);
    }

    [Fact]
    public void Valer_avgjores_av_domenet()
    {
        const string innlandet = "871034222", ostfold = "959272581";
        Assert.Equal(new[] { ostfold }, Register.Navnebrodre(innlandet));
        var a = Register.Avgjor(innlandet, "https://skjema.valer.kommune.no/1");
        Assert.Equal((KommuneNavnebrodre.Utfall.Navnebrors, ostfold), (a.Utfall, a.EierOrgnr));
        var b = Register.Avgjor(ostfold, "https://www.vaaler-he.kommune.no/1");
        Assert.Equal((KommuneNavnebrodre.Utfall.Navnebrors, innlandet), (b.Utfall, b.EierOrgnr));
    }

    [Theory]
    [InlineData("943464723", "https://dialog.os.kommune.no/1")]     // Os
    [InlineData("822534422", "https://skjema.sande.kommune.no/1")]  // Sande
    [InlineData("945452676", "https://www.boe.kommune.no/1")]       // Bø
    public void Os_Sande_og_Bo_har_ingen_navnebror_i_dag(string orgnr, string url)
    {
        Assert.Empty(Register.Navnebrodre(orgnr));
        Assert.Equal(KommuneNavnebrodre.Utfall.IngenNavnebror, Register.Avgjor(orgnr, url).Utfall);
    }

    [Fact]
    public void Et_domene_som_oppgis_av_to_kommuner_eier_ingen_av_dem()
    {
        var r = new KommuneNavnebrodre([
            new OmraderegisterKilder.BrregKommune("1", "X KOMMUNE", null, "www.x.kommune.no"),
            new OmraderegisterKilder.BrregKommune("2", "X KOMMUNE", null, "x.kommune.no/"),
        ]);
        Assert.Null(r.Domeneeier("x.kommune.no"));
        Assert.Equal(KommuneNavnebrodre.Utfall.Uavklart, r.Avgjor("1", "https://skjema.x.kommune.no/a").Utfall);
    }
}

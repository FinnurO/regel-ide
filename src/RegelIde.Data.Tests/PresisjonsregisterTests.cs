namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] Presisjonsregisteret og sporene, uten database. Spørsmålene: slår et ledd opp
/// regelen sin med lengste prefiks, slik at en egen måling vinner over samleposten? Får et ledd uten post «ikke målt» (null), aldri et lånt tall?
/// Er tallene i den innebygde fila de som står i kildene (skjemakoblingen 42 av 46)? Hører bare godkjent og faglig vurdert til «Kvalitetssikret»?
/// </summary>
public class PresisjonsregisterTests
{
    private static readonly Presisjonsregister Register = Presisjonsregister.Standard;

    [Fact]
    public void Skjemakoblingen_har_den_malte_presisjonen()
    {
        var regel = Register.SlaOpp(Presisjonsfelt.Skjemaforslag, "skjemaregler:barnehageloven.json:t03");
        Assert.NotNull(regel);
        Assert.Equal("skjemakobling", regel.Id);
        var m = regel.Maling!;
        Assert.Equal((42, 46), (m.Riktige, m.N));
        Assert.Equal(0.913, m.Presisjon, 3);
        Assert.Equal([0.80, 0.97], m.Wilson95);
        Assert.Equal("2026-12-03", m.Dato);
    }

    [Fact]
    public void Lengste_prefiks_vinner_over_samleposten()
    {
        var egen = Register.SlaOpp(Presisjonsfelt.Strukturkant, "monster:vedtak-treffe");
        var samle = Register.SlaOpp(Presisjonsfelt.Strukturkant, "monster:et-monster-ingen-har-malt");
        Assert.Equal("monster-vedtak-treffe", egen!.Id);
        Assert.Equal("monster-strukturfasit", samle!.Id);
        // Tjenestefasiten er en egen post foran strukturfasiten («fasit:»).
        Assert.Equal("tjenestefasit", Register.SlaOpp(Presisjonsfelt.Strukturkant, "fasit:tjenester/barnehageloven.json:t01")!.Id);
        Assert.Equal("strukturfasit", Register.SlaOpp(Presisjonsfelt.Strukturkant, "fasit:energiloven:u10")!.Id);
    }

    [Fact]
    public void Ikke_malt_er_null_og_manuelt_har_ingen_regel()
    {
        Assert.Null(Register.SlaOpp(Presisjonsfelt.Tjeneste, "fasit:tjenester/barnehageloven.json:t01")!.Maling);
        Assert.Null(Register.SlaOpp(Presisjonsfelt.Strukturkant, "manuell"));
        Assert.Null(Register.SlaOpp(Presisjonsfelt.Strukturkant, null));
        Assert.Null(Register.SlaOpp(Presisjonsfelt.Strukturkant, "ki:test"));
        // Feltet teller: en skjemaregel slås ikke opp som en strukturkant.
        Assert.Null(Register.SlaOpp(Presisjonsfelt.Strukturkant, "skjemaregler:barnehageloven.json:t03"));
        Assert.False(LeddMerke.ErMaskinelt("manuell"));
        Assert.False(LeddMerke.ErMaskinelt(null));
        Assert.True(LeddMerke.ErMaskinelt("monster:vedtak-treffe"));
    }

    [Fact]
    public void Alle_malinger_har_k_n_intervall_og_dato()
    {
        foreach (var r in Register.Fil.Regler.Where(r => r.Maling is not null))
        {
            var m = r.Maling!;
            Assert.InRange(m.Riktige, 0, m.N);
            Assert.True(m.N > 0, r.Id);
            Assert.Equal(2, m.Wilson95.Length);
            Assert.True(m.Wilson95[0] <= m.Presisjon && m.Presisjon <= m.Wilson95[1], r.Id);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", m.Dato);
            Assert.False(string.IsNullOrWhiteSpace(m.Kilde), r.Id);
        }
    }

    [Theory]
    [InlineData("godkjent", "manuell", true)]
    [InlineData("godkjent", "fasit:tjenester/barnehageloven.json:t01", true)]
    [InlineData("faglig_vurdert", "manuell", true)]
    [InlineData("faglig_vurdert", null, true)]
    // [Johanns svar 2026-12-07 (1)] Faglig vurdert fra en fasitimport er KI-laget og hører til KI-sporet.
    [InlineData("faglig_vurdert", "fasit:tjenester/barnehageloven.json:t01", false)]
    [InlineData("faglig_vurdert", "fasit:energiloven:u10", false)]
    [InlineData("faglig_vurdert", "fasit:kommunal/stavanger-klagenemnd.json:u3", false)]
    [InlineData("maskinelt_foreslatt", "monster:vedtak-treffe", false)]
    [InlineData("manuelt_foreslatt", "manuell", false)]
    [InlineData("avvist", "manuell", false)]
    [InlineData(null, null, false)]
    public void Kvalitetssikret_er_godkjent_eller_faglig_vurdert_utenom_fasiten(string? godkjenning, string? kilde, bool forventet)
    {
        Assert.Equal(forventet, Spor.ErKvalitetssikret(godkjenning, kilde));
        Assert.Equal(godkjenning != "avvist", Spor.Vises(Spor.Ki, godkjenning, kilde));
        Assert.Equal(forventet, Spor.Vises(Spor.Kvalitetssikret, godkjenning, kilde));
    }

    [Theory]
    [InlineData(null, null, true)] // registrert før godkjenningen fantes (#385): gjeldende
    [InlineData("godkjent", "aktorko", true)]
    [InlineData("maskinelt_foreslatt", "forhandsklassifisering:n127", false)]
    [InlineData("faglig_vurdert", "fasit:energiloven:u10", false)]
    public void En_node_som_bare_er_foreslatt_er_ikke_kvalitetssikret(string? godkjenning, string? kilde, bool forventet) =>
        Assert.Equal(forventet, Spor.ErNodeKvalitetssikret(godkjenning, kilde));

    [Fact]
    public void Hver_maling_sier_hvem_som_har_malt()
    {
        var alle = Register.Fil.Regler.SelectMany(r => (r.Maling is null ? [] : new[] { r.Maling }).Concat(r.Tidligere)).ToList();
        Assert.All(alle, m => Assert.Contains(m.MaltAv, new[] { "ki-jurist", "ki-fasit" }));
        Assert.Equal("ki-jurist", Register.SlaOpp(Presisjonsfelt.Skjemaforslag, "skjemaregler:barnehageloven.json:t03")!.Maling!.MaltAv);
        Assert.Equal("ki-fasit", Register.SlaOpp(Presisjonsfelt.Strukturkant, "monster:vedtak-treffe")!.Maling!.MaltAv);
    }

    [Theory]
    [InlineData(null, "ki")]
    [InlineData("", "ki")]
    [InlineData("KI", "ki")]
    [InlineData("kvalitetssikret", "kvalitetssikret")]
    [InlineData("godkjent", null)]
    public void Sporet_tolkes_uten_gjetting(string? verdi, string? forventet) => Assert.Equal(forventet, Spor.Tolk(verdi));
}

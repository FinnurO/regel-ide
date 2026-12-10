using RegelIde.Data.Strukturkonvertering;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] KI-sveipet på de prioriterte lovene: de rene delene uten database og nettverk. Spørsmålene: hvilke lover
/// er valgt, hvor ligger KI-utdataene for en rettskilde, og hvilke lagrede utsagn kan lastes når teksten er endret siden kaldkjøringen (CLAUDE.md §8:
/// et sitat som ikke står i noden, gjettes ikke inn)?
/// </summary>
public class KiSveipPrioriterteTests
{
    [Fact]
    public void Utvalget_er_fem_lover_uten_barnehageloven_og_fasitlovene()
    {
        var utvalg = KiSveipPrioriterteTjeneste.Utvalg;
        Assert.Equal(5, utvalg.Count);
        Assert.Equal([1, 2, 3, 4, 5], utvalg.Select(u => u.Rang));
        string[] bortvalgt =
        [
            "https://lovdata.no/eli/lov/2005/06/17/64/nor", // barnehageloven
            "https://lovdata.no/eli/lov/1915/08/13/5/nor", // domstolloven
            "https://lovdata.no/eli/lov/1990/06/29/50/nor", // energiloven
            "https://lovdata.no/eli/lov/2011/06/24/30/nor", // helse- og omsorgstjenesteloven
            "https://lovdata.no/eli/lov/1987/06/12/56/nor", // sameloven
            "https://lovdata.no/eli/lov/1999/07/02/61/nor", // spesialisthelsetjenesteloven
            "https://lovdata.no/eli/lov/2001/06/15/93/nor", // helseforetaksloven (fasit sammen med spesialisthelsetjenesteloven)
        ];
        Assert.DoesNotContain(utvalg, u => bortvalgt.Contains(u.Eli));
        Assert.Equal(utvalg.Count, utvalg.Select(u => u.Eli).Distinct().Count());
    }

    [Theory]
    [InlineData("https://lovdata.no/eli/lov/1994/08/05/55/nor", "lov-1994-08-05-55.json")]
    [InlineData("https://lovdata.no/eli/forskrift/2000/01/18/46/nor", "forskrift-2000-01-18-46.json")]
    [InlineData("https://lovdata.no/eli/lov/1967/02/10/nor", "lov-1967-02-10.json")]
    [InlineData(null, null)]
    [InlineData("urn:noe-annet", null)]
    public void Filnavnet_kommer_fra_ELI(string? eli, string? forventet) =>
        Assert.Equal(forventet, KiSveipPrioriterteTjeneste.Filnavn(eli));

    private static StrukturUtsagn Utsagn(string id, string eid, string sitat) =>
        new(id, eid, sitat, "kompetanse", "vedtak", "a1", null, null, "positiv", null, null, null, null, null) { Oppdagelseskilde = "ki:test" };

    [Fact]
    public void Lagrede_utsagn_lastes_bare_naar_sitatet_staar_ordrett_i_den_gjeldende_noden()
    {
        var grunnlag = new Strukturkonverteringsgrunnlag("Lov", "eli", [
            new Strukturnode("Lov", "eli", "§1/ledd-1", "ledd", null, "Kommunen treffer vedtak om skjenkebevilling."),
            new Strukturnode("Lov", "eli", "§2/ledd-1", "ledd", null, "Statsforvalteren er klageinstans."),
        ]);
        var dok = new Strukturdokument("Lov", "eli", [], "ki", 2, [], [
            Utsagn("u1", "§1/ledd-1", "Kommunen treffer vedtak"), // står ordrett
            Utsagn("u2", "§2/ledd-1", "Fylkesmannen er klageinstans"), // teksten er endret
            Utsagn("u3", "§3/ledd-1", "Kommunen treffer vedtak"), // noden finnes ikke lenger
            Utsagn("u4", "§1/ledd-1", "kommunen treffer vedtak"), // store og små bokstaver teller
        ]);

        var (filtrert, foreldet) = KiSveipPrioriterteTjeneste.FiltrerMotNoder(dok, grunnlag);

        Assert.Equal(["u1"], filtrert.Utsagn.Select(u => u.Id));
        Assert.Equal(3, foreldet);
    }

    [Fact]
    public void Summen_over_kildene_legger_sammen_per_kategori_og_aarsak()
    {
        var a = new KiSveipLag(3, new Dictionary<string, int> { ["K"] = 2 }, new Dictionary<string, int> { ["ny"] = 2, ["ikke_lastet"] = 1 },
            new Dictionary<string, int> { ["aktor_ikke_i_katalogen"] = 1 }, new Dictionary<string, int> { ["kjent"] = 1 }, new Treffidentitet(TaggerOpprettet: 2),
            KiInputTokens: 10);
        var b = new KiSveipLag(2, new Dictionary<string, int> { ["K"] = 1, ["P"] = 1 }, new Dictionary<string, int> { ["ny"] = 2 },
            new Dictionary<string, int>(), new Dictionary<string, int> { ["kjent"] = 2 }, new Treffidentitet(TaggerOpprettet: 1));

        var s = KiSveipLag.Sum([a, b]);

        Assert.Equal(5, s.Utsagn);
        Assert.Equal(3, s.NyePerKategori["K"]);
        Assert.Equal(1, s.NyePerKategori["P"]);
        Assert.Equal(4, s.Utfall["ny"]);
        Assert.Equal(3, s.AktorerPerStatus["kjent"]);
        Assert.Equal(3, s.Aktoridentitet.TaggerOpprettet);
        Assert.Equal(10, s.KiInputTokens);
        Assert.Null(s.KiOutputTokens);
    }
}

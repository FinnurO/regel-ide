namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] Reglene for aktive statlige virksomheter fra Forvaltningsdatabasen, med oppdiktede enheter (rene
/// funksjoner, ingen base og ikke nettverk). Spørsmålene: kommer nasjonale organisasjoner og etater under departementet med, og regionledd,
/// selskaper, stiftelser og etater under en annen etat ikke? Slås hovedkontoret sammen med etaten? Kobles en aktør bare når treffet er entydig?
/// Gir et orgnr som deles med et regionledd i samme etat, likevel kobling? Leses en instruks, en oppretting og et navnevedtak, og ikke en omtale?
/// </summary>
public class FdbStatligeReglerTests
{
    private static FdbTabellrad Rad(int id, string navn, int tf, string g, string? orgnr, int dep = 1000, string? kort = null) =>
        new(id, navn, kort, tf, g, dep, "Prøvedepartementet", orgnr);

    private static FdbGrunndata Grunn(int id, int? overordnet, string? navn = null) =>
        new(id, "", null, null, null, overordnet, navn, true, []);

    private static readonly IReadOnlyList<FdbTabellrad> Rader =
    [
        Rad(1, "Prøvedirektoratet", 20, "0", "900000001"),
        Rad(2, "Prøveetaten", 33, "10", "900000002"),
        Rad(3, "Prøvedirektoratet sentralt", 20, "11", "900000003"),
        Rad(4, "Prøveetaten region nord", 33, "21", "900000002"),
        Rad(5, "Regionkontorene", 33, "20", null),
        Rad(6, "Prøve AS", 41, "0", "900000006"),
        Rad(7, "Stiftelsen Prøve", 50, "0", "900000007"),
        Rad(8, "Prøvebanken", 35, "0", "900000008"),
        Rad(9, "Prøvegrenen", 33, "10", "900000009"),
        Rad(10, "Prøvegrenen hovedkontor", 20, "11", "900000010"),
    ];

    private static readonly Dictionary<int, FdbGrunndata> Grunndata = new()
    {
        [2] = Grunn(2, 1000), [3] = Grunn(3, 2, "Prøveetaten"), [9] = Grunn(9, 2, "Prøveetaten"), [10] = Grunn(10, 9, "Prøvegrenen"),
    };

    [Fact]
    public void Utvalget_tar_med_nasjonale_organisasjoner_og_etater_under_departementet()
    {
        var u = FdbStatligeRegler.Velg(Rader, Grunndata);

        Assert.Equal(["Prøvedirektoratet", "Prøveetaten"], u.Med.Select(m => m.Navn));
        var etat = u.Med.Single(m => m.Id == 2);
        Assert.Equal([3], etat.Hovedkontor.Select(h => h.Id));
        Assert.Equal(["900000002", "900000003"], etat.AlleOrgnr);
        Assert.Equal("X1", u.Utelatt.Single(x => x.Id == 4).Regel);
        Assert.Equal("X1", u.Utelatt.Single(x => x.Id == 5).Regel);
        Assert.Equal("P1", u.Utelatt.Single(x => x.Id == 6).Regel);
        Assert.Equal("P2", u.Utelatt.Single(x => x.Id == 7).Regel);
        Assert.Equal("P3", u.Utelatt.Single(x => x.Id == 8).Regel);
        Assert.Equal("X2", u.Utelatt.Single(x => x.Id == 9).Regel);
        Assert.Equal("X3", u.Utelatt.Single(x => x.Id == 10).Regel);
        Assert.True(u.Utelatt.Where(x => x.Regel.StartsWith('P')).All(x => x.TilProsjekteieren));
        Assert.DoesNotContain(u.Utelatt, x => x.Regel.StartsWith('X') && x.TilProsjekteieren);
    }

    [Fact]
    public void En_etat_uten_hentet_overordnet_er_utelatt_ikke_gjettet_inn()
    {
        var u = FdbStatligeRegler.Velg(Rader, new Dictionary<int, FdbGrunndata>());
        Assert.DoesNotContain(u.Med, m => m.Id == 2);
        Assert.Contains(u.Utelatt, x => x.Id == 2 && x.Regel == "X2");
    }

    [Fact]
    public void Avstemmingen_kobler_bare_entydige_treff()
    {
        var u = FdbStatligeRegler.Velg(Rader, Grunndata);
        var etaten = Guid.NewGuid();
        var katalog = new List<FdbKatalogaktor>
        {
            // Hovedkontorets orgnr gir treff på etaten (A1); orgnr som deles med regionleddet (id 4), gjør det ikke tvetydig.
            new(etaten, "PRØVEETATEN", "900000003", false, ["PRØVEETATEN"]),
        };
        var a = FdbStatligeRegler.Avstem(u.Med, Rader, katalog);
        Assert.Equal(("a", "A1", etaten), (a.Single(x => x.Enhet.Id == 2).Utfall, a.Single(x => x.Enhet.Id == 2).Regel, a.Single(x => x.Enhet.Id == 2).AktorId!.Value));
        Assert.Equal(("b", "B1"), (a.Single(x => x.Enhet.Id == 1).Utfall, a.Single(x => x.Enhet.Id == 1).Regel));

        // A2: eksakt navn (navneform), aktøren har ikke orgnr. C3: samme navn, annet orgnr.
        var uten = Guid.NewGuid();
        Assert.Equal("A2", FdbStatligeRegler.Avstem(u.Med, Rader, [new(uten, "X", null, false, ["prøvedirektoratet"])]).Single(x => x.Enhet.Id == 1).Regel);
        Assert.Equal("C3", FdbStatligeRegler.Avstem(u.Med, Rader, [new(uten, "X", "123456789", false, ["Prøvedirektoratet"])]).Single(x => x.Enhet.Id == 1).Regel);
        // C5: nedlagt hos oss.
        Assert.Equal("C5", FdbStatligeRegler.Avstem(u.Med, Rader, [new(uten, "X", "900000001", true, ["X"])]).Single(x => x.Enhet.Id == 1).Regel);
        // C6: samme aktør truffet av to enheter.
        var c6 = FdbStatligeRegler.Avstem(u.Med, Rader, [new(uten, "X", null, false, ["Prøvedirektoratet", "Prøveetaten"])]);
        Assert.All(c6, x => Assert.Equal("C6", x.Regel));
        // C2: to aktører med etatens orgnr og hovedkontorets.
        var c2 = FdbStatligeRegler.Avstem(u.Med, Rader, [new(Guid.NewGuid(), "Y", "900000002", false, []), new(Guid.NewGuid(), "Z", "900000003", false, [])]);
        Assert.Equal("C2", c2.Single(x => x.Enhet.Id == 2).Regel);
    }

    [Fact]
    public void Orgnr_som_en_annen_nasjonal_enhet_har_gir_C1()
    {
        IReadOnlyList<FdbTabellrad> rader = [.. Rader, Rad(11, "Annet råd", 33, "0", "900000001")];
        var u = FdbStatligeRegler.Velg(rader, Grunndata);
        var a = FdbStatligeRegler.Avstem(u.Med, rader, []);
        Assert.Equal("C1", a.Single(x => x.Enhet.Id == 1).Regel);
        Assert.Equal("C1", a.Single(x => x.Enhet.Id == 11).Regel);
    }

    [Theory]
    [InlineData("Instruks for Prøvetilsynet", "Prøvetilsynet skal føre tilsyn.", "H1 instruks")]
    [InlineData("Lov om prøving", "Prøvetilsynet er et uavhengig forvaltningsorgan underlagt departementet.", "H2 oppretting")]
    [InlineData("Lov om prøving", "Kongen oppretter Prøvetilsynet.", "H2 oppretting")]
    [InlineData("Endringsforskrift", "I § 3 endres «Gammeltilsynet» til «Prøvetilsynet».", "H3 navnevedtak")]
    [InlineData("Lov om prøving", "Klagen sendes til Prøvetilsynet. Departementet oppretter et register.", null)]
    [InlineData("Lov om prøving", "Prøvetilsynet fører tilsyn med at loven følges.", null)]
    public void Hjemmelstypen_leses_av_ordlyden(string tittel, string tekst, string? forventet) =>
        Assert.Equal(forventet, FdbStatligeRegler.Hjemmelstype("Prøvetilsynet", tittel, tekst));

    [Fact]
    public void Sokenavnene_tar_med_delen_foran_tillegget()
    {
        var v = new FdbVirksomhet(1, "Riksantikvaren - direktoratet for kulturminneforvaltning", "Riksantikvaren", "nasjonal", 20, 1, "D", "1", []);
        Assert.Equal(["Riksantikvaren - direktoratet for kulturminneforvaltning", "Riksantikvaren"], FdbStatligeRegler.Sokenavn(v));
        var w = new FdbVirksomhet(2, "Distriktssenteret (Kompetansesenter for distriktsutvikling)", null, "etat", 33, 1, "D", "2", []);
        Assert.Contains("Distriktssenteret", FdbStatligeRegler.Sokenavn(w));
    }
}

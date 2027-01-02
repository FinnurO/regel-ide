using System.Text.Json.Nodes;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, URI-en i appen 2027-01-02, docs/43 §7] Oppslaget appen bruker: <see cref="TjenesteUriRegister"/> leser det innebygde registeret og
/// finner URI-en på oppdagelseskilden til masteren i basen. Testen går gjennom de tre fasitfilene med den samme funksjonen som importen
/// (<see cref="KommunemasterTjeneste.KildeFor(KommunemasterRad, Masteroppsett)"/>), så et brudd mellom importen og registeret blir rødt her,
/// ikke en tom URI i appen. Ingen database.
/// </summary>
public class TjenesteUriOppslagTests
{
    private static readonly TjenesteUriRegister Register = TjenesteUriRegister.Standard;

    private static string FinnRepoRot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "nettside", "data", "README.md"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Fant ikke repo-roten (nettside/data).");
    }

    private static string Fasit(string fil) => Path.Combine(FinnRepoRot(), "data", "fasit", "tjenester", fil);

    [Fact]
    public void Det_innebygde_registeret_er_fila_i_nettside_data()
    {
        var fil = JsonNode.Parse(File.ReadAllText(Path.Combine(FinnRepoRot(), "nettside", "data", "mastertjenester", "uri.json")))!.AsObject();
        var poster = fil["tjenester"]!.AsArray();
        Assert.Equal(poster.Count, Register.Fil.Tjenester.Count);
        Assert.Equal((int)fil["neste_lopenummer"]!, Register.Fil.NesteLopenummer);
        Assert.Equal(poster.Select(p => (string)p!["uri"]!), Register.Fil.Tjenester.Select(p => p.Uri));
        Assert.Equal(poster.Select(p => (string)p!["status"]!), Register.Fil.Tjenester.Select(p => p.Status));
    }

    [Theory]
    [InlineData("kommune")]
    [InlineData("fylkeskommune")]
    [InlineData("statsforvalter")]
    public void Hver_master_og_tilleggstype_finnes_paa_kilden_importen_gir(string gruppe)
    {
        var o = Masteroppsett.For(gruppe)!;
        var fil = KommunemasterTjeneste.Les(Fasit(o.Fasitfil));
        foreach (var m in fil.Mastere)
        {
            var u = Register.ForKilde(KommunemasterTjeneste.KildeFor(m, o));
            Assert.True(u is not null, $"{o.Fasitfil}: masteren «{m.Id}» har ingen URI på kilden {KommunemasterTjeneste.KildeFor(m, o)}.");
            Assert.Equal(m.Id, u!.FasitId);
            Assert.Equal("gjeldende", u.Status);
            Assert.Equal("master", u.Art);
        }
        foreach (var t in fil.Tilleggstyper)
        {
            var u = Register.ForKilde(KommunemasterTjeneste.KildeFor(t, o));
            Assert.True(u is not null, $"{o.Fasitfil}: tilleggstypen «{t.Id}» har ingen URI.");
            Assert.Equal(t.Id, u!.FasitId);
            Assert.Equal("tilleggstype", u.Art);
        }
    }

    [Fact]
    public void En_gjenbrukt_master_finnes_paa_kilden_i_den_andre_fasitfila()
    {
        // bhg-plass er samme rad som barnehageloven.json:t01 (docs/41), og importen lager kilden fra den fila.
        var u = Register.ForKilde("fasit:tjenester/barnehageloven.json:t01");
        Assert.NotNull(u);
        Assert.Equal("https://finnuro.github.io/regel-ide/id/tjeneste/bhg-plass", u!.Uri);
        Assert.Equal("bhg-plass", u.Nokkel);
        Assert.Equal("https://finnuro.github.io/regel-ide/id/tjeneste/bhg-plass.jsonld", u.Jsonld);
    }

    [Fact]
    public void En_flyttet_master_har_status_grunn_og_mottaker()
    {
        var veg = Register.ForKilde(Masteroppsett.Fylkeskommune.Kildeprefiks + "fk:veg-skilt");
        Assert.NotNull(veg);
        Assert.Equal("flyttet", veg!.Status);
        Assert.Equal("fk-veg-skilt", veg.Nokkel);
        Assert.Equal("Statens vegvesen", veg.FlyttetTil!.Navn);
        Assert.Equal("971032081", veg.FlyttetTil.Organisasjonsnummer);
        Assert.Null(veg.FlyttetTil.Uri);
        Assert.False(string.IsNullOrWhiteSpace(veg.Merknad));

        // Mottakeren er selv en master med URI (docs/43 §3 punkt 4).
        var lb = Register.ForFasitId("sf-t:landbrukstilskudd");
        Assert.Equal("flyttet", lb!.Status);
        Assert.Equal("https://finnuro.github.io/regel-ide/id/tjeneste/lb-avlosning", lb.FlyttetTil!.Uri);
    }

    [Fact]
    public void Bare_en_master_har_uri_og_en_ukjent_kilde_gir_ingen()
    {
        var kilde = "fasit:tjenester/barnehageloven.json:t01";
        TjenesteEntitet Tjeneste(string nivaa) => new()
        {
            Tittel = "Barnehageplass", Status = "publisert", OpprettetAv = "test", Tjenestenivaa = nivaa, OppdagelsesKilde = kilde,
        };
        Assert.NotNull(Register.For(Tjeneste(Tjenestenivaer.Master)));
        // En instans viser masterens URI via masteren, aldri sin egen (docs/43 §7).
        Assert.Null(Register.For(Tjeneste(Tjenestenivaer.Instans)));
        // Ingen gjettet URI (CLAUDE.md §8): barnehageloven t02 er ikke en kommunemaster og har ingen post.
        Assert.Null(Register.ForKilde("fasit:tjenester/barnehageloven.json:t02"));
        Assert.Null(Register.ForKilde(null));
    }
}

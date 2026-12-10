using Microsoft.EntityFrameworkCore;
using static RegelIde.Data.Tests.HjemmelsstatusTests;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, #504, prosjekteierens klarsignal 2026-12-08] To punkter fra #472 PR 4: (a) en lov i Lovdatas hjemmelsliste (basedOn) som hjemmelsteksten
/// ikke nevner, teller ikke som premiss (H16 i måling 1, LTI/forskrift/2021-10-11-3043), og (b) en forskrift som selv er opphevet, går til
/// kildefeilkøen, som R8 i #429. Korpusene er bygget med tilfeldige numre, som i <see cref="HjemmelsstatusTests"/>.
/// </summary>
[Collection(DataTestCollection.Navn)]
public class HjemmelBasedOnOgKildefeilTests(EmbeddedPostgresFixture fixture)
{
    private sealed record Svalbard(RettskildeEntitet Vedtak, RettskildeEntitet Bvl1992, RettskildeEntitet SvalbardForskrift, DateOnly D1992, int N1992);

    /// <summary>H16: LTI/forskrift/2001-12-21-1552 er fastsatt «med hjemmel i forskrift av 1. september 1995 nr. 772 … § 3 første ledd».
    /// basedOn har også barnevernloven 1992 § 1-2, som barnevernloven 2021 § 18-1 andre ledd opphever. <paramref name="annetOm"/> erstatter
    /// hjemmelsteksten når den er gitt.</summary>
    private static async Task<Svalbard> ByggH16Async(Korpus k, Func<DateOnly, int, DateOnly, int, string>? annetOm = null)
    {
        DateOnly d1992 = new(1992, 7, 17), d1995 = new(1995, 9, 1);
        int n1992 = Nr(), n1995 = Nr();
        var bvl1992 = await k.StubAsync("lov", d1992, n1992);
        var bvl2021 = await k.DokumentAsync("lov", new(2021, 6, 18), Nr(), "NL", "Lov om barnevern (barnevernsloven)",
            [("§18-1", null, "Ikrafttredelse"), ("§18-1/ledd-2", $"Fra den tid loven trer i kraft oppheves lov {Ref(d1992, n1992)} om barneverntjenester.", null)]);
        await k.EndrerAsync(bvl2021, bvl1992);
        // Svalbard-forskriften er gjeldende og har en aktiv hjemmel (svalbardloven), så den bærer.
        var svalbardloven = await k.DokumentAsync("lov", new(1925, 7, 17), Nr(), "NL", "Lov om Svalbard (svalbardloven)", [("§4", "Kongen kan gi forskrifter.", null)]);
        var svalbard = await k.DokumentAsync("forskrift", d1995, n1995, "SF", "Forskrift om lov om barneverntjenesters anvendelse på Svalbard",
            [("§3", "Myndigheten kan delegeres.", null)], annetOm: "Fastsatt ved kgl.res. med hjemmel i lov 17. juli 1925 om Svalbard § 4.");
        await k.HjemlerAsync(svalbard, (svalbardloven, "§4"));
        var vedtak = await k.DokumentAsync("forskrift", new(2001, 12, 21), Nr(), "LTI",
            "Delegering av myndighet til Longyearbyen lokalstyre etter forskrift om lov om barneverntjenesters anvendelse på Svalbard § 3 første ledd.",
            [("ledd-1", "Myndigheten delegeres til Longyearbyen lokalstyre.", null)],
            annetOm: annetOm?.Invoke(d1992, n1992, d1995, n1995)
                ?? $"Fastsatt av Barne- og familiedepartementet 21. desember 2001 med hjemmel i forskrift av {d1995.Day}. september {d1995.Year} nr. {n1995} "
                   + "om lov om barneverntjenesters anvendelse på Svalbard § 3 første ledd.");
        await k.HjemlerAsync(vedtak, (svalbard, "§3"), (bvl1992, "§1-2"));
        return new Svalbard(vedtak, bvl1992, svalbard, d1992, n1992);
    }

    private static HjemmelsstatusEntitet Rad(IReadOnlyDictionary<Guid, HjemmelsstatusEntitet> rader, Guid forskrift, RettskildeEntitet mal) =>
        rader.Values.Single(r => r.RettskildeId == forskrift && r.HjemmelEli == mal.Eli);

    [Fact]
    public async Task H16_Teller_barnevernloven_1992_som_premiss_nar_hjemmelsteksten_bare_nevner_Svalbard_forskriften_Nei()
    {
        await using var db = fixture.NyDbContext();
        var s = await ByggH16Async(new Korpus(db));
        var rapport = await new HjemmelsstatusRegel(db).KjorAsync(skriv: true, "Test", lesLovtidend: false, forskriftIder: [s.Vedtak.Id]);
        Assert.Equal(1, rapport.PerRolleregel[Hjemmelsstatus.RolleregelIkkeNevnt]);
        var (samlet, rader) = (await new HjemmelsstatusRegel(db).LesAsync(s.Vedtak.Id))!.Value;

        var bvl = Rad(rader, s.Vedtak.Id, s.Bvl1992);
        Assert.Equal((Hjemmelsstatus.IkkeNevnt, Hjemmelsstatus.RolleregelIkkeNevnt, Hjemmelsstatus.Opphevet), (bvl.Rolle, bvl.RolleRegel, bvl.Status));
        Assert.False(samlet.Premisser.Single(p => p.Rad.HjemmelId == bvl.RettskildeHjemmelId).Teller);
        // Svalbard-forskriften (kompetanseledd) er den eneste som teller, og den arver sin egen status: aktiv. Ingen funn.
        Assert.Equal(Hjemmelsstatus.SamletAktiv, samlet.Status);
        Assert.Null(HjemmelOpphevetFunnregel.Undertype(samlet));
    }

    [Theory]
    [InlineData("dato uten punktum")]
    [InlineData("kortnavn")]
    [InlineData("ingen annen hjemmel nevnt")]
    [InlineData("ingen hjemmelstekst")]
    [InlineData("dato uten nummer")]
    [InlineData("hjemmelen står bare som tilføyd")]
    public async Task Gir_regelen_ikke_nevnt_nar_teksten_kan_nevne_loven_eller_ikke_er_en_liste_over_hjemler_Nei(string variant)
    {
        await using var db = fixture.NyDbContext();
        var k = new Korpus(db);
        // En annen forskrift siterer barnevernloven 1992 med kortnavnet, så registeret kjenner det.
        Svalbard? s = null;
        s = await ByggH16Async(k, variant switch
        {
            "dato uten punktum" => (d92, n92, d95, n95) => $"Fastsatt med hjemmel i forskrift {d95.Day}. september {d95.Year} nr. {n95} § 3, jf. lov {d92.Day} juli {d92.Year} nr {n92} § 1-2.",
            "kortnavn" => (d92, n92, d95, n95) => $"Fastsatt med hjemmel i forskrift {d95.Day}. september {d95.Year} nr. {n95} § 3, jf. barnevernloven § 1-2.",
            "ingen annen hjemmel nevnt" => (_, _, _, _) => "Fastsatt av Barne- og familiedepartementet.",
            // SF/forskrift/1991-05-31-349: «lov om luftfart av 16. desember 1960 § 9 b)».
            "dato uten nummer" => (d92, _, d95, n95) => $"Fastsatt med hjemmel i forskrift {d95.Day}. september {d95.Year} nr. {n95} § 3 og lov om barnevern av {d92.Day}. juli {d92.Year} § 1-2.",
            // DEL/forskrift/1992-12-11-1050: hoveddelen nevner ingen hjemmel, bare «Tilføyd hjemmel».
            "hjemmelen står bare som tilføyd" => (_, _, d95, n95) => $"Hjemmel: Fastsatt ved kgl.res. 21. desember 2001. | Tilføyd hjemmel: forskrift {d95.Day}. september {d95.Year} nr. {n95} § 3.",
            _ => (_, _, _, _) => "",
        });
        if (variant == "kortnavn")
        {
            var annen = await k.DokumentAsync("forskrift", new(2000, 1, 1), Nr(), "SF", "Forskrift om fosterhjem", [("§1", "Tekst.", null)],
                annetOm: $"Fastsatt med hjemmel i lov {Ref(s.D1992, s.N1992)} om barneverntjenester (barnevernloven) § 4-22.");
            await k.HjemlerAsync(annen, (s.Bvl1992, "§4-22"));
        }
        await new HjemmelsstatusRegel(db).KjorAsync(skriv: true, "Test", lesLovtidend: false, forskriftIder: [s.Vedtak.Id]);
        var (_, rader) = (await new HjemmelsstatusRegel(db).LesAsync(s.Vedtak.Id))!.Value;
        Assert.NotEqual(Hjemmelsstatus.IkkeNevnt, Rad(rader, s.Vedtak.Id, s.Bvl1992).Rolle);
    }

    /// <summary>H08-mønsteret: et LTI-vedtak etter utlendingsloven 1988, der både loven og vedtaket selv er opphevet av kilder i korpus.</summary>
    /// <summary>[Ny, #504, måling 5, mønster A] Som H16, men forskriften som er kompetanseledd, finnes ikke blant de gjeldende (I05, I06, I14, I17).
    /// Funnet fra før regelen forklares ikke bort når samlet status blir ukjent.</summary>
    [Fact]
    public async Task A_Forklares_et_funn_bort_nar_kompetanseleddet_er_en_forskrift_som_ikke_finnes_blant_de_gjeldende_Nei()
    {
        await using var db = fixture.NyDbContext();
        var k = new Korpus(db);
        DateOnly d1992 = new(1992, 7, 17), d1995 = new(1995, 9, 1);
        int n1992 = Nr(), n1995 = Nr();
        var bvl1992 = await k.StubAsync("lov", d1992, n1992);
        var bvl2021 = await k.DokumentAsync("lov", new(2021, 6, 18), Nr(), "NL", "Lov om barnevern (barnevernsloven)",
            [("§18-1", null, "Ikrafttredelse"), ("§18-1/ledd-2", $"Fra den tid loven trer i kraft oppheves lov {Ref(d1992, n1992)} om barneverntjenester.", null)]);
        await k.EndrerAsync(bvl2021, bvl1992);
        var svalbard = await k.StubAsync("forskrift", d1995, n1995);
        var vedtak = await k.DokumentAsync("forskrift", new(2001, 12, 21), Nr(), "LTI", "Delegering av myndighet til Longyearbyen lokalstyre.",
            [("ledd-1", "Myndigheten delegeres til Longyearbyen lokalstyre.", null)]);
        await k.HjemlerAsync(vedtak, (svalbard, "§3"), (bvl1992, "§1-2"));

        // Uten hjemmelstekst slår regelen ikke til: barnevernloven 1992 teller, og forskriften gir funn.
        var for_ = await KjorAsync(db, vedtak, skriv: true);
        Assert.Equal(1, for_.Nye);

        // Med hjemmelstekst som bare nevner forskriften, får loven rollen ikke_nevnt, og samlet status blir ukjent.
        var tekst = $"Fastsatt av Barne- og familiedepartementet 21. desember 2001 med hjemmel i forskrift av {d1995.Day}. september {d1995.Year} nr. {n1995} "
            + "§ 3 første ledd.";
        await db.Rettskilder.Where(r => r.Id == vedtak.Id).ExecuteUpdateAsync(u => u.SetProperty(r => r.AnnetOmDokumentet, tekst));
        var etter = await KjorAsync(db, vedtak, skriv: true);
        var rad = Assert.Single(etter.Rader!);
        Assert.Equal((Hjemmelsstatus.SamletUkjent, HjemmelOpphevetFunnregel.UtfallKompetanseleddIkkeFunnet), (rad.SamletStatus, rad.Utfall));
        Assert.Equal((0, 1), (etter.ForklaresBort, etter.KompetanseleddIkkeFunnetBeholdt));
        Assert.Equal(Funn.Oppdaget, (await db.Funn.SingleAsync(f => f.OppdagelsesKilde == HjemmelOpphevetFunnregel.OppdagelsesKilde
            && f.EksternNokkel == rad.EksternNokkel)).Status);

        // Et rent endringsvedtak (#446) går foran: funnet forklares bort (I11 i måling 5).
        await db.Rettskilder.Where(r => r.Id == vedtak.Id).ExecuteUpdateAsync(u => u.SetProperty(r => r.RentEndringsvedtak, true));
        var rent = await KjorAsync(db, vedtak, skriv: true);
        Assert.Equal((1, 0), (rent.ForklaresBort, rent.KompetanseleddIkkeFunnetBeholdt));
    }

    private static async Task<(RettskildeEntitet Vedtak, RettskildeEntitet Opphever)> ByggOpphevetVedtakAsync(Korpus k)
    {
        DateOnly d1988 = new(1988, 6, 24), dVedtak = new(2005, 4, 29);
        int n1988 = Nr(), nVedtak = Nr();
        var l1988 = await k.StubAsync("lov", d1988, n1988);
        var l2008 = await k.DokumentAsync("lov", new(2008, 5, 15), Nr(), "NL", "Lov om utlendingers adgang til riket (utlendingsloven)",
            [("§140", null, "Ikrafttredelse"), ("§140/ledd-1", $"Fra den tiden loven trer i kraft oppheves lov {Ref(d1988, n1988)} om utlendingers adgang til riket.", null)]);
        await k.EndrerAsync(l2008, l1988);
        var vedtak = await k.DokumentAsync("forskrift", dVedtak, nVedtak, "LTI", "Delegering av myndighet etter utlendingsloven.",
            [("kap-I", null, null), ("kap-I/ledd-1", "Myndigheten delegeres til departementet.", null)],
            annetOm: $"Fastsatt ved kgl.res. med hjemmel i lov {Ref(d1988, n1988)} om utlendingers adgang til riket (utlendingsloven).");
        await k.HjemlerAsync(vedtak, (l1988, null));
        var opphever = await k.DokumentAsync("forskrift", new(2006, 6, 30), Nr(), "DEL", "Delegering av myndighet etter utlendingsloven.",
            [("punkt-2", $"Vedtak {Ref(dVedtak, nVedtak)} om delegering av myndighet etter utlendingsloven oppheves.", null)]);
        await k.EndrerAsync(opphever, vedtak);
        return (vedtak, opphever);
    }

    private static async Task<HjemmelOpphevetRapport> KjorAsync(RegelIdeDbContext db, RettskildeEntitet f, bool skriv)
    {
        await new HjemmelsstatusRegel(db).KjorAsync(skriv: true, "Test", lesLovtidend: false, forskriftIder: [f.Id]);
        return await new HjemmelOpphevetFunnregel(db, new FunnTjeneste(db)).KjorAsync(skriv, "Test", true, [f.Id], medRader: true);
    }

    [Fact]
    public async Task B_Gar_en_forskrift_som_selv_er_opphevet_til_kildefeilkoen_en_gang()
    {
        await using var db = fixture.NyDbContext();
        var (vedtak, _) = await ByggOpphevetVedtakAsync(new Korpus(db));

        var torr = await KjorAsync(db, vedtak, skriv: false);
        Assert.Equal((1, 1, 1, 0), (torr.ForskriftenOpphevet, torr.TilKildefeil, torr.KildefeilNye, torr.KildefeilFinnesFraR8));
        Assert.Equal(0, await db.Kildefeil.CountAsync(x => x.RettskildeId == vedtak.Id));

        var skrevet = await KjorAsync(db, vedtak, skriv: true);
        Assert.Equal((1, 1), (skrevet.TilKildefeil, skrevet.KildefeilNye));
        var kf = await db.Kildefeil.SingleAsync(x => x.RettskildeId == vedtak.Id);
        Assert.Equal((UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde, HjemmelOpphevetFunnregel.OppdagelsesKilde, "Ny"),
            (kf.Type, kf.FunnetAvMekanisme, kf.Status));
        Assert.Contains("står som gjeldende, men", kf.Beskrivelse);
        Assert.Contains("/punkt-2", Assert.Single(skrevet.Rader!).Bevis);

        // En ny kjøring lager ingen ny kildefeil.
        var igjen = await KjorAsync(db, vedtak, skriv: true);
        Assert.Equal((1, 0), (igjen.TilKildefeil, igjen.KildefeilNye));
        Assert.Equal(1, await db.Kildefeil.CountAsync(x => x.RettskildeId == vedtak.Id));
    }

    [Fact]
    public async Task B_Brukes_kildefeilen_fra_R8_i_429_nar_kilden_alt_star_i_koen()
    {
        await using var db = fixture.NyDbContext();
        var (vedtak, _) = await ByggOpphevetVedtakAsync(new Korpus(db));
        await new KildefeilTjeneste(db).OpprettEllerFinnAsync(vedtak.Id, null, UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde, "Fra R8.",
            UtgattAktorFunnregel.OppdagelsesKilde, "Test");

        var r = await KjorAsync(db, vedtak, skriv: true);
        Assert.Equal((1, 0, 1), (r.TilKildefeil, r.KildefeilNye, r.KildefeilFinnesFraR8));
        Assert.Equal(1, await db.Kildefeil.CountAsync(x => x.RettskildeId == vedtak.Id));
    }

    [Fact]
    public async Task B_Overstyrer_en_avvist_kildefeil_lesingen_som_i_R8()
    {
        await using var db = fixture.NyDbContext();
        var (vedtak, _) = await ByggOpphevetVedtakAsync(new Korpus(db));
        var tjeneste = new KildefeilTjeneste(db);
        var kf = await tjeneste.OpprettEllerFinnAsync(vedtak.Id, null, UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde, "Fra R8.",
            UtgattAktorFunnregel.OppdagelsesKilde, "Test");
        await tjeneste.AvvisAsync(kf.Id, "Bare delvis opphevet.", "Jurist");

        var r = await KjorAsync(db, vedtak, skriv: false);
        Assert.Equal((0, 1, 0), (r.ForskriftenOpphevet, r.R8OverstyrtAvAvvistKildefeil, r.TilKildefeil));
        Assert.Equal(HjemmelOpphevetFunnregel.UtfallForeslatt, Assert.Single(r.Rader!).Utfall);
    }
}

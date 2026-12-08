using Microsoft.EntityFrameworkCore;
using static RegelIde.Data.Tests.HjemmelsstatusTests;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08, oppfølgerne etter docs/37] Spørsmålene modellen skal kunne besvare (CLAUDE.md §0):
/// <list type="bullet">
/// <item>Er statsforvalterembetene medlemmer av klassen «statsforvalter», så kompetansen klassen har, gjelder hvert embete? (oppfølger 2)</item>
/// <item>Står et delegeringsvedtak som gjeldende når en annen gjeldende kilde opphever det med en passiv formel i noden over («Frå same tid blir desse
/// forskriftene og delegeringane oppheva:»)? Går det da til kildefeilkøen med beviset, og bare da? (oppfølger 3)</item>
/// <item>Rangeres lovene etter antall aktører, så forekomster? (oppfølger 1, uten nettverk)</item>
/// </list>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class FdbOppfolgingTests(EmbeddedPostgresFixture fixture)
{
    // ---------------- Oppfølger 3: oreigningslova ----------------

    [Theory]
    [InlineData("Frå same tid blir desse forskriftene og delegeringane oppheva:", true)] // oreigningsforskrifta § 10 andre ledd
    [InlineData("Samtidig blir følgende forskrifter opphevet:", true)] // SF/forskrift/2001-12-14-1411 § 7
    [InlineData("Endringane trer i kraft straks. Frå same tidspunkt blir følgjande vedtak oppheva:", true)] // DEL/forskrift/2011-02-11-137
    [InlineData("Fra samme tid oppheves følgende lover:", true)] // uendret (M16)
    [InlineData("Følgende forskrifter er opphevet:", false)] // forteller hva som har skjedd, opphever ikke
    [InlineData("Følgende forskrifter ble opphevet:", false)]
    [InlineData("Frå same tid blir desse forskriftene oppheva", false)] // uten kolon er det ingen liste
    public void Passiv_opphevingsformel_i_noden_over(string forelder, bool formel) =>
        Assert.Equal(formel, UtgattAktorRegler.Opphevingsformel(forelder));

    [Fact]
    public void Barnet_under_den_passive_formelen_leses_som_hel_oppheving()
    {
        var tekst = Hjemmelstekstlesing.MedForelderformel("Frå same tid blir desse forskriftene og delegeringane oppheva:",
            "kongelig resolusjon 21. mars 2003 nr. 348 om delegering av myndighet til Norges vassdrags- og energidirektorat etter lov om oreigning av fast eigedom § 2 nr. 45");
        var l = Hjemmelstekstlesing.LesOppheving(tekst, new Dokumentmal("forskrift", 2003, 3, 21, "348")).Lesning;
        Assert.NotNull(l);
        Assert.True(l.Utvidet);
        Assert.StartsWith("Frå same tid blir desse forskriftene og delegeringane oppheva:", l.Sitat);
        // Et annet dokument i samme barn er ikke målet.
        Assert.Null(Hjemmelstekstlesing.LesOppheving(tekst, new Dokumentmal("forskrift", 2003, 6, 27, "794")).Lesning);
    }

    [Fact]
    public async Task Opphevet_delegeringsvedtak_gar_til_kildefeilkoen_med_bevis_og_bare_en_gang()
    {
        await using var db = fixture.NyDbContext();
        var k = new Korpus(db);
        DateOnly d348 = new(2003, 3, 21), d794 = new(2003, 6, 27), dUten = new(2003, 9, 1);
        int n348 = Nr(), n794 = Nr(), nUten = Nr();
        var v348 = await k.DokumentAsync("forskrift", d348, n348, "LTI", "Delegering av myndighet til Norges vassdrags- og energidirektorat etter lov om oreigning av fast eigedom § 2 nr. 45.",
            [("ledd-1", "Myndigheten delegeres til Norges vassdrags- og energidirektorat.", null)]);
        var v794 = await k.DokumentAsync("forskrift", d794, n794, "LTI", "Delegering av myndighet til Olje- og energidepartementet og Norges vassdrags- og energidirektorat etter lov om oreigning av fast eigedom § 2 nr. 48.",
            [("ledd-1", "Myndigheten delegeres.", null)]);
        var uten = await k.DokumentAsync("forskrift", dUten, nUten, "LTI", "Delegering som ingen opphever.", [("ledd-1", "Myndigheten delegeres.", null)]);
        var forskrift = await k.DokumentAsync("forskrift", new(2026, 5, 22), Nr(), "SF", "Forskrift til oreigningslova (oreigningsforskrifta)",
        [
            ("§10", null, null),
            ("§10/ledd-1", "Forskrifta tek til å gjelde 1. juni 2026.", null),
            ("§10/ledd-2", "Frå same tid blir desse forskriftene og delegeringane oppheva:", null),
            ("§10/ledd-2/punkt-19", $"kongelig resolusjon {Ref(d348, n348)} om delegering av myndighet til Norges vassdrags- og energidirektorat etter lov om oreigning av fast eigedom § 2 nr. 45", null),
            ("§10/ledd-2/punkt-20", $"kongelig resolusjon {Ref(d794, n794)} om delegering av myndighet til Energidepartementet og Norges vassdrags- og energidirektorat etter lov om oreigning av fast eigedom § 2 nr. 48", null),
        ]);
        await k.EndrerAsync(forskrift, v348);
        await k.EndrerAsync(forskrift, v794);
        await k.EndrerAsync(forskrift, uten);

        var tjeneste = new OpphevetKildeTjeneste(db);
        string[] dok = [v348.DokumentId!, v794.DokumentId!, uten.DokumentId!, forskrift.DokumentId!, "LTI/forskrift/1900-01-01-1"];

        // Tørrkjøring: beviset står i rapporten, ingenting skrives.
        var torr = await tjeneste.KjorAsync(dok, skriv: false, "test");
        Assert.Equal(new[] { "kildefeil_ny", "kildefeil_ny", "ikke_bevist", "sf_eller_nl", "ikke_funnet" }, torr.Kilder.Select(r => r.Utfall));
        var r348 = torr.Kilder[0];
        Assert.EndsWith("/§10/ledd-2/punkt-19", r348.Eid);
        Assert.Contains("blir desse forskriftene og delegeringane oppheva", r348.Sitat);
        Assert.Equal(0, await db.Kildefeil.CountAsync(x => x.RettskildeId == v348.Id || x.RettskildeId == v794.Id || x.RettskildeId == uten.Id));

        // Skriving: én kildefeil per opphevet kilde, ingen for kilden uten bevis.
        var skrevet = await tjeneste.KjorAsync(dok, skriv: true, "test");
        Assert.Equal(2, skrevet.Nye);
        var kf = await db.Kildefeil.SingleAsync(x => x.RettskildeId == v348.Id);
        Assert.Equal(UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde, kf.Type);
        Assert.Equal(OpphevetKildeTjeneste.Mekanisme, kf.FunnetAvMekanisme);
        Assert.Contains("står som gjeldende, men", kf.Beskrivelse);
        Assert.Contains($"{d348.Year}", kf.Beskrivelse);
        Assert.Equal(0, await db.Kildefeil.CountAsync(x => x.RettskildeId == uten.Id));

        // Ny kjøring: ingenting nytt.
        var igjen = await tjeneste.KjorAsync(dok, skriv: true, "test");
        Assert.Equal(0, igjen.Nye);
        Assert.Equal(new[] { "kildefeil_finnes", "kildefeil_finnes" }, igjen.Kilder.Take(2).Select(r => r.Utfall));

        // En kildefeil et menneske har avvist, overstyrer beviset.
        var avvis = await db.Kildefeil.SingleAsync(x => x.RettskildeId == v794.Id);
        avvis.Status = KildefeilTjeneste.Avvist;
        avvis.StatusEndretAv = "Kari Jurist";
        avvis.StatusEndretTidspunkt = DateTimeOffset.UtcNow;
        avvis.Statusbegrunnelse = "test";
        await db.SaveChangesAsync();
        var etterAvvisning = await tjeneste.KjorAsync([v794.DokumentId!], skriv: true, "test");
        Assert.Equal("avvist_av_menneske", Assert.Single(etterAvvisning.Kilder).Utfall);
        Assert.Equal(1, await db.Kildefeil.CountAsync(x => x.RettskildeId == v794.Id));
    }

    // ---------------- Oppfølger 2: statsforvalterne i klassen ----------------

    [Fact]
    public async Task Statsforvalterembetene_blir_medlemmer_av_klassen_som_forslag_og_bare_en_gang()
    {
        await using var db = fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var eier = await db.Virksomheter.FirstOrDefaultAsync(v => v.Navn == "Testkommunen");
        if (eier is null)
        {
            eier = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommunen" };
            db.Virksomheter.Add(eier);
            await db.SaveChangesAsync();
        }
        await OrganisasjonsregisterSeed.SeedForvaltningsnivaKodelisteAsync(db, eier.Id, default);
        var kanter = new StrukturkantTjeneste(db);
        var k = new Korpus(db);
        var navnevedtak = await k.DokumentAsync("forskrift", new(2020, 12, 18), Nr(), "LTI", "Endring av navn på fylkesmannsembetene fra fylkesmann til statsforvalter",
            [("punkt-1", "Navn på fylkesmannsembetene endres fra «Fylkesmannen» til «Statsforvalteren» på bokmål og «Statsforvaltaren» på nynorsk.", null)]);
        var klasse = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = "statsforvalter " + Guid.NewGuid().ToString("N")[..6], Status = "publisert",
            LovreferanseEid = navnevedtak.Eli + "/punkt-1", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(klasse);
        var levende = new Virksomhet { Id = Guid.NewGuid(), Navn = "TESTEMBETE " + Guid.NewGuid().ToString("N")[..6], Forvaltningsniva = Forvaltningsnivaer.Statsforvalter };
        var andre = new Virksomhet { Id = Guid.NewGuid(), Navn = "TESTEMBETE B " + Guid.NewGuid().ToString("N")[..6], Forvaltningsniva = Forvaltningsnivaer.Statsforvalter };
        var nedlagt = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = "TESTEMBETE NEDLAGT " + Guid.NewGuid().ToString("N")[..6], Forvaltningsniva = Forvaltningsnivaer.Statsforvalter, Livsstatus = "nedlagt",
        };
        db.Virksomheter.AddRange(levende, andre, nedlagt);
        var kodeliste = await db.Kodelister.SingleAsync(x => x.Kode == Forvaltningsnivaer.KodelisteKode);
        (await db.KodelisteKoder.SingleAsync(x => x.KodelisteId == kodeliste.Id && x.Kode == Forvaltningsnivaer.Statsforvalter)).KlasseBegrepId = klasse.Id;
        await db.SaveChangesAsync();

        var tjeneste = new StatsforvalterKlasseTjeneste(db, kanter);
        var torr = await tjeneste.KjorAsync(skriv: false, "test");
        Assert.Equal(klasse.Id, torr.KlasseId);
        Assert.Equal("ny", torr.Embeter.Single(r => r.VirksomhetId == levende.Id).Utfall);
        Assert.DoesNotContain(torr.Embeter, r => r.VirksomhetId == nedlagt.Id);
        Assert.False(await db.Strukturkanter.AnyAsync(x => x.TilBegrepId == klasse.Id));

        var skrevet = await tjeneste.KjorAsync(skriv: true, "test");
        var rad = skrevet.Embeter.Single(r => r.VirksomhetId == levende.Id);
        Assert.Equal("ny", rad.Utfall);
        var kant = await db.Strukturkanter.SingleAsync(x => x.Id == rad.KantId);
        Assert.Equal(Strukturkanter.Medlemskap, kant.Kategori);
        Assert.Equal(Strukturkanter.MedlemAv, kant.Typekode);
        Assert.Equal(levende.Id, kant.FraVirksomhetId);
        Assert.Equal(Strukturkanter.MaskineltForeslatt, kant.Status);
        Assert.Equal(StatsforvalterKlasseTjeneste.OppdagelsesKilde, kant.OppdagelsesKilde);
        Assert.Equal(Strukturkanter.Fortolkning, kant.Kunnskapsstatus);
        Assert.Equal(navnevedtak.Id, kant.HjemmelRettskildeId);
        Assert.Equal(klasse.LovreferanseEid, kant.HjemmelEid);
        Assert.Contains("forvaltningsnivået", kant.Begrunnelse);

        // Kompetansen via klassen leser M-kanten: en K-kant på klassen gjelder embetet.
        var klage = await kanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "klage", Kantnode.Begrep(klasse.Id), null,
            HjemmelRettskildeId: navnevedtak.Id, HjemmelEid: klasse.LovreferanseEid, Kunnskapsstatus: Strukturkanter.Tekstfunn), "test");
        var via = await new KompetanseViaKlasseTjeneste(db, kanter).ForVirksomhetAsync(levende.Id);
        Assert.Contains(via!.Treff, t => t.Kant.Id == klage.Kant.Id && t.Retning == "har");

        // Ny kjøring: ingenting nytt. Et avvist forslag foreslås ikke på nytt.
        var igjen = await tjeneste.KjorAsync(skriv: true, "test");
        Assert.Equal("finnes", igjen.Embeter.Single(r => r.VirksomhetId == levende.Id).Utfall);
        var b = skrevet.Embeter.Single(r => r.VirksomhetId == andre.Id);
        await kanter.AvvisAsync(b.KantId!.Value, "Kari Jurist", "test");
        var etterAvvisning = await tjeneste.KjorAsync(skriv: true, "test");
        Assert.Equal("avvist", etterAvvisning.Embeter.Single(r => r.VirksomhetId == andre.Id).Utfall);
        Assert.Equal(1, await kanter.GjeldendeInklAvviste.CountAsync(x => x.FraVirksomhetId == andre.Id && x.TilBegrepId == klasse.Id));
    }

    // ---------------- Oppfølger 1: rangeringen ----------------

    [Fact]
    public void Lovene_rangeres_etter_antall_aktorer_og_sa_forekomster()
    {
        PrioritertAktor A(string navn, int n) => new(Guid.NewGuid(), navn, 1, ForvaltningsdatabaseKlient.Lenke(1), n, "e", ["x"]);
        var par = new List<(string, string, Guid, string, PrioritertAktor)>
        {
            ("lov/2000-01-01-1", "eli1", Guid.NewGuid(), "B-loven", A("a", 1)),
            ("lov/2000-01-01-2", "eli2", Guid.NewGuid(), "A-loven", A("a", 9)),
            ("lov/2000-01-01-3", "eli3", Guid.NewGuid(), "C-loven", A("a", 1)),
            ("lov/2000-01-01-3", "eli3", Guid.NewGuid(), "C-loven", A("b", 2)),
        };
        var r = KiPrioriteringTjeneste.Ranger(par);
        Assert.Equal(new[] { "C-loven", "A-loven", "B-loven" }, r.Select(x => x.Tittel));
        Assert.Equal(new[] { 1, 2, 3 }, r.Select(x => x.Rang));
        Assert.Equal(3, r[0].Forekomster);
        Assert.Equal("b", r[0].AktorListe[0].Navn);
    }

    [Theory]
    [InlineData(20010615059L, "lov/2001-06-15-59")]
    [InlineData(19250715000L, "lov/1925-07-15")]
    public void Lovnummeret_fra_Sikt_blir_samme_nokkel_som_ELI_en(long nummer, string nokkel)
    {
        Assert.Equal(nokkel, new FdbLov(nummer, "", null).Nokkel);
        var eli = nokkel.EndsWith("-59") ? "https://lovdata.no/eli/lov/2001/06/15/59/nor" : "https://lovdata.no/eli/lov/1925/07/15/nor";
        Assert.Equal(nokkel, KiPrioriteringTjeneste.Nokkel(eli));
    }
}

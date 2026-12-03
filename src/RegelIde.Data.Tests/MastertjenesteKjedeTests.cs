using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 2, docs/17 §5.3/§5.6 og §12] Mastertjenester og kjeden. Spørsmålene: vises en master aldri i en virksomhets egen
/// liste? Holder databasen nivåreglene? Kan noe annet enn importen endre en master? Gir kjeden for en kommune tjenestene med hjemmel, hvem som
/// yter dem, og statsforvalteren som klageinstans — med premissene og aldri sterkere status enn det svakeste? Står det som ikke kan løses, som
/// hull?
/// <para>Testbasen er delt: alt er opprettet av testen selv. Koblingen fra koden «statsforvalter» til en klasse settes av testen.</para>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class MastertjenesteKjedeTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public MastertjenesteKjedeTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<RegelIdeDbContext> DbAsync()
    {
        var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var testkommunen = await db.Virksomheter.FirstOrDefaultAsync(v => v.Navn == "Testkommunen");
        if (testkommunen is null)
        {
            testkommunen = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommunen" };
            db.Virksomheter.Add(testkommunen);
            await db.SaveChangesAsync();
        }
        await OrganisasjonsregisterSeed.SeedForvaltningsnivaKodelisteAsync(db, testkommunen.Id, default);
        return db;
    }

    private static TjenesteEntitet Master(string tittel, string niva) => new()
    {
        Id = Guid.NewGuid(), Tittel = tittel, Status = "utkast", OpprettetAv = "test", Tjenestenivaa = Tjenestenivaer.Master,
        GjelderForvaltningsniva = niva, Godkjenning = "faglig_vurdert", OppdagelsesKilde = "fasit:test", Kanaler = [], Sprak = [],
    };

    private static async Task<Guid> KlasseAsync(RegelIdeDbContext db, string term)
    {
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = term, Status = "publisert", OpprettetAv = "test",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        await db.SaveChangesAsync();
        return b.Id;
    }

    [Fact]
    public async Task Master_vises_aldri_i_virksomhetens_liste_og_er_skrivebeskyttet()
    {
        await using var db = await DbAsync();
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommune " + Guid.NewGuid().ToString("N")[..6] };
        db.Virksomheter.Add(v);
        var master = Master("Testmaster", "kommune");
        var instans = new TjenesteEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = "Testinstans", Status = "utkast", OpprettetAv = "test", MasterTjenesteId = master.Id,
            Kanaler = [], Sprak = [],
        };
        db.Tjenester.AddRange(master, instans);
        await db.SaveChangesAsync();
        var register = new TjenesteregisterTjeneste(db);

        Assert.Equal([instans.Id], (await register.ListerForAsync(v.Id)).Select(t => t.Id));
        Assert.Contains(await register.ListerMastereAsync("kommune"), t => t.Id == master.Id);
        Assert.DoesNotContain(await register.ListerMastereAsync("kommune"), t => t.Id == instans.Id);
        await Assert.ThrowsAsync<MastertjenesteSkrivebeskyttetException>(() => register.SikreIkkeMasterAsync(master.Id));
        await register.SikreIkkeMasterAsync(instans.Id); // en instans kan endres
        Assert.Null(await register.SettStatusAsync(master.Id, v.Id, "validert", "test"));

        // Godkjenningen er unntaket, og bare godkjent/avvist kan settes.
        Assert.Equal("godkjent", (await register.SettGodkjenningAsync(master.Id, "godkjent", "test"))!.Godkjenning);
        await Assert.ThrowsAsync<ArgumentException>(() => register.SettGodkjenningAsync(master.Id, "faglig_vurdert", "test"));
    }

    [Fact]
    public async Task Databasen_holder_nivareglene()
    {
        await using var db = await DbAsync();
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommune " + Guid.NewGuid().ToString("N")[..6] };
        db.Virksomheter.Add(v);
        await db.SaveChangesAsync();

        var masterMedEier = Master("Master med eier", "kommune");
        masterMedEier.VirksomhetId = v.Id;
        db.Tjenester.Add(masterMedEier);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        var masterUtenNiva = Master("Master uten nivå", "kommune");
        masterUtenNiva.GjelderForvaltningsniva = null;
        db.Tjenester.Add(masterUtenNiva);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        db.Tjenester.Add(new TjenesteEntitet { Id = Guid.NewGuid(), Tittel = "Instans uten eier", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    /// <summary>AK 1 og 4: kjeden for en kommune — tjenesten med hjemmel i en forskrift etter loven, kommunen yter den (nivå kommune), og
    /// klageinstansen er statsforvalteren for kommunens fylke, med kanten for klagen og områdekjeden som premisser.</summary>
    [Fact]
    public async Task Kjeden_for_en_kommune_gir_hjemmel_yter_og_statsforvalteren_som_klageinstans()
    {
        await using var db = await DbAsync();
        var kanter = new StrukturkantTjeneste(db);
        var r = await KommuneTilhorighetTests.RegisterAsync(db, KommuneTilhorighetTests.Kode());
        var kommune = await db.Virksomheter.SingleAsync(x => x.Id == r.V);
        var niva = "testniva" + Guid.NewGuid().ToString("N")[..6];
        kommune.Forvaltningsniva = niva;
        var embete = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testembete", Forvaltningsniva = Forvaltningsnivaer.Statsforvalter };
        db.Virksomheter.Add(embete);
        await db.SaveChangesAsync();
        await KommuneTilhorighetTests.KantAsync(kanter, Strukturkanter.Ansvarsomrade, "har_ansvarsomrade", Kantnode.Virksomhet(embete.Id),
            Kantnode.Begrep(r.F), "kgl_res");

        // Kodelista: testnivået peker på en testklasse (uten medlemsregel), «statsforvalter» på en testklasse for statsforvaltere.
        var kommuneklasse = await KlasseAsync(db, "testklasse " + niva);
        var sfKlasse = await KlasseAsync(db, "teststatsforvalter " + niva);
        var kodeliste = await db.Kodelister.SingleAsync(k => k.Kode == Forvaltningsnivaer.KodelisteKode);
        db.KodelisteKoder.Add(new KodelisteKodeEntitet { Id = Guid.NewGuid(), KodelisteId = kodeliste.Id, Kode = niva, Term = niva, KlasseBegrepId = kommuneklasse });
        (await db.KodelisteKoder.SingleAsync(k => k.KodelisteId == kodeliste.Id && k.Kode == Forvaltningsnivaer.Statsforvalter)).KlasseBegrepId = sfKlasse;
        await db.SaveChangesAsync();

        // Loven og forskriften etter den.
        var lov = await KommuneTilhorighetTests.RettskildeAsync(db, "Departementet kan gi forskrift om testtjenesten.");
        var forskrift = await KommuneTilhorighetTests.RettskildeAsync(db, "Kommunen fatter vedtak om testtjenesten. Vedtaket kan påklages.");
        db.RettskildeHjemler.Add(new RettskildeHjemmelEntitet { Id = Guid.NewGuid(), RettskildeId = forskrift.Id, HjemmelRettskildeId = lov.Id, HjemmelEid = lov.Eid });
        await db.SaveChangesAsync();
        var ansvarlig = await kanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "vedtak", Kantnode.Begrep(kommuneklasse), null,
            HjemmelRettskildeId: forskrift.Id, HjemmelEid: forskrift.Eid, Objekt: "testtjenesten", Kunnskapsstatus: Strukturkanter.Tekstfunn), "test");
        var klage = await kanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "klage", Kantnode.Begrep(sfKlasse), Kantnode.Begrep(kommuneklasse),
            HjemmelRettskildeId: forskrift.Id, HjemmelEid: forskrift.Eid, Kunnskapsstatus: Strukturkanter.Tekstfunn, Status: "maskinelt_foreslatt", OppdagelsesKilde: "ki:test"), "test");
        var rolle = await KlasseAsync(db, "testklageorgan " + niva);
        var uløst = await kanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "klage", Kantnode.Begrep(rolle), Kantnode.Begrep(kommuneklasse),
            HjemmelRettskildeId: forskrift.Id, HjemmelEid: forskrift.Eid, Kunnskapsstatus: Strukturkanter.Fortolkning, Begrunnelse: "test",
            Tolkningsargumenter: ["ordlyd"]), "test");

        var master = Master("Testtjenesten", niva);
        var annen = Master("Tjeneste for et annet nivå", "fylkeskommune");
        db.Tjenester.AddRange(master, annen);
        db.TjenesteRegelverksreferanser.AddRange(
            new TjenesteRegelverksreferanseEntitet { Id = Guid.NewGuid(), TjenesteId = master.Id, TilRettskildeId = forskrift.Id, TilEid = forskrift.Eid },
            new TjenesteRegelverksreferanseEntitet { Id = Guid.NewGuid(), TjenesteId = annen.Id, TilRettskildeId = lov.Id, TilEid = lov.Eid });
        db.TjenestePremisser.AddRange(
            new TjenestePremissEntitet { Id = Guid.NewGuid(), TjenesteId = master.Id, StrukturkantId = ansvarlig.Kant.Id, Rolle = Tjenestenivaer.Ansvarlig, OpprettetAv = "test" },
            new TjenestePremissEntitet { Id = Guid.NewGuid(), TjenesteId = master.Id, StrukturkantId = klage.Kant.Id, Rolle = Tjenestenivaer.Klageinstans, Rekkefolge = 1, OpprettetAv = "test" },
            new TjenestePremissEntitet { Id = Guid.NewGuid(), TjenesteId = annen.Id, StrukturkantId = uløst.Kant.Id, Rolle = Tjenestenivaer.Klageinstans, OpprettetAv = "test" });
        await db.SaveChangesAsync();

        var kjede = new KjedeTjeneste(db, kanter, new KlassemedlemskapTjeneste(db, kanter), new OmradeTilhorighetTjeneste(db, kanter));
        var svar = await kjede.ForRettskildeAsync(lov.Id, r.V);

        Assert.NotNull(svar);
        Assert.Equal([forskrift.Id], svar.Forskrifter.Select(f => f.Id));
        Assert.Equal(2, svar.Tjenester.Count);
        var t = svar.Tjenester.Single(x => x.Id == master.Id);
        Assert.Equal(forskrift.Eid, Assert.Single(t.Hjemler).Eid);
        Assert.True(t.Yter);
        Assert.False(svar.Tjenester.Single(x => x.Id == annen.Id).Yter);

        // Klassen har ingen medlemsregel: hull på virksomheten, ikke et gjettet medlemskap.
        Assert.Contains("medlemsregel", svar.Virksomhet!.Hull);

        // Klageinstansen: statsforvalteren for fylket, med klagekanten først og områdekjeden etter.
        var klageinstans = t.Lost.Single(l => l.Rolle == Tjenestenivaer.Klageinstans);
        Assert.Equal(embete.Id, klageinstans.Aktor!.Id);
        Assert.Equal(klage.Kant.Id, klageinstans.Premisser[0]);
        Assert.Contains(r.Territorie, klageinstans.Premisser);
        Assert.True(klageinstans.Forslag); // klagekanten er et forslag
        Assert.True(t.Forslag);

        // Et klageorgan som ikke kan løses til en virksomhet, er et hull.
        var annenLost = Assert.Single(svar.Tjenester.Single(x => x.Id == annen.Id).Lost);
        Assert.Null(annenLost.Aktor);
        Assert.Contains("ikke registrert", annenLost.Hull);
        Assert.Equal(Strukturkanter.Fortolkning, svar.Tjenester.Single(x => x.Id == annen.Id).Kunnskapsstatus);
    }

    /// <summary>[Ny, PR 3b] Godkjent forslag: skjemaet knyttes til kommunens instans av masteren, som opprettes én gang (docs/17 §5.3).</summary>
    [Fact]
    public async Task Godkjent_skjemaforslag_knyttes_til_kommunens_instans_av_masteren()
    {
        await using var db = await DbAsync();
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommune " + Guid.NewGuid().ToString("N")[..6] };
        var samle = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = "Kommunale skjema", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        var master = Master("Testmaster skjema", "kommune");
        db.Virksomheter.Add(v);
        db.Tjenester.AddRange(samle, master);
        var h1 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = samle.Id, Navn = "Skjema 1", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        var h2 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = samle.Id, Navn = "Skjema 2", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.AddRange(h1, h2);
        var f1 = new HandlingMasterforslagEntitet { Id = Guid.NewGuid(), HandlingId = h1.Id, MasterTjenesteId = master.Id, Regel = "test", Grunnlag = "test", OpprettetAv = "test" };
        var f2 = new HandlingMasterforslagEntitet { Id = Guid.NewGuid(), HandlingId = h2.Id, MasterTjenesteId = master.Id, Regel = "test", Grunnlag = "test", OpprettetAv = "test" };
        db.HandlingMasterforslag.AddRange(f1, f2);
        await db.SaveChangesAsync();
        var kobling = new SkjemakoblingTjeneste(db);

        await kobling.GodkjennAsync(f1.Id, "test");
        await kobling.GodkjennAsync(f2.Id, "test");

        var instans = await db.Tjenester.SingleAsync(t => t.MasterTjenesteId == master.Id);
        Assert.Equal((v.Id, Tjenestenivaer.Instans, master.Tittel), (instans.VirksomhetId!.Value, instans.Tjenestenivaa, instans.Tittel));
        Assert.Equal(2, await db.HandlingTjenester.CountAsync(x => x.TjenesteId == instans.Id));
        Assert.All(await db.HandlingMasterforslag.Where(f => f.MasterTjenesteId == master.Id).ToListAsync(), f => Assert.Equal("Godkjent", f.Status));
    }
}

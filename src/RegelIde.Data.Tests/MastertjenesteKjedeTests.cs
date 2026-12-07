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
        var (kjede, lov, r, master, annen, forskrift, embete, klage, _) = await KommunekjedeAsync(db);
        var svar = await kjede.ForRettskildeAsync(lov, r.V);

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
        Assert.Equal(embete, klageinstans.Aktor!.Id);
        Assert.Equal(klage, klageinstans.Premisser[0]);
        Assert.Contains(r.Territorie, klageinstans.Premisser);
        Assert.True(klageinstans.Forslag); // klagekanten er et forslag
        Assert.True(t.Forslag);

        // Et klageorgan som ikke kan løses til en virksomhet, er et hull.
        var annenLost = Assert.Single(svar.Tjenester.Single(x => x.Id == annen.Id).Lost);
        Assert.Null(annenLost.Aktor);
        Assert.Contains("ikke registrert", annenLost.Hull);
        Assert.Equal(Strukturkanter.Fortolkning, svar.Tjenester.Single(x => x.Id == annen.Id).Kunnskapsstatus);
    }

    /// <summary>
    /// [Ny, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] Samme kjede i to spor. Spørsmålene: viser KI-sporet hele kjeden, også det som
    /// bare er maskinelt foreslått, med regel og målt presisjon (eller «ikke målt») på hvert ledd? Viser «Kvalitetssikret» bare det som er godkjent
    /// eller faglig vurdert, og står resten som hull, uten at noe er kopiert?
    /// </summary>
    [Fact]
    public async Task Kvalitetssikret_viser_bare_godkjent_og_faglig_vurdert_og_resten_som_hull()
    {
        await using var db = await DbAsync();
        var (kjede, lov, r, master, annen, forskrift, embete, klage, ansvarlig) = await KommunekjedeAsync(db);
        // En tjeneste som bare er maskinelt foreslått, og et godkjent skjemaforslag ved siden av et som venter.
        var maskinell = Master("Maskinelt foreslått tjeneste", "kommune");
        maskinell.Godkjenning = Strukturkanter.MaskineltForeslatt;
        maskinell.OppdagelsesKilde = "monster:test-ikke-i-registeret";
        db.Tjenester.Add(maskinell);
        db.TjenesteRegelverksreferanser.Add(new TjenesteRegelverksreferanseEntitet
        {
            Id = Guid.NewGuid(), TjenesteId = maskinell.Id, TilRettskildeId = forskrift.Id, TilEid = forskrift.Eid,
        });
        var samle = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = r.V, Tittel = "Kommunale skjema", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        db.Tjenester.Add(samle);
        var h1 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = samle.Id, Navn = "Godkjent skjema", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        var h2 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = samle.Id, Navn = "Ventende skjema", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.AddRange(h1, h2);
        var f1 = new HandlingMasterforslagEntitet
        {
            Id = Guid.NewGuid(), HandlingId = h1.Id, MasterTjenesteId = master.Id, Regel = "skjemaregler:barnehageloven.json:t01", Grunnlag = "test",
            OpprettetAv = "test", Status = "Godkjent",
        };
        var f2 = new HandlingMasterforslagEntitet
        {
            Id = Guid.NewGuid(), HandlingId = h2.Id, MasterTjenesteId = master.Id, Regel = "skjemaregler:barnehageloven.json:t01", Grunnlag = "test",
            OpprettetAv = "test",
        };
        db.HandlingMasterforslag.AddRange(f1, f2);
        // [Johanns svar 2026-12-07 (1)] Masteren er godkjent av et menneske; den andre masteren er faglig vurdert FRA FASITEN (fasit:test) og
        // hører derfor til KI-sporet.
        master.Godkjenning = Strukturkanter.Godkjent;
        // [Johanns svar 2026-12-07 (2)] En godkjent kant til en rolle som bare er maskinelt foreslått: med i KI-sporet, ikke i «Kvalitetssikret».
        var maskinellRolle = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Rolle, Term = "testrolle maskinell " + Guid.NewGuid().ToString("N")[..6], Status = "publisert",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow, Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = "forhandsklassifisering:test",
        };
        db.Begreper.Add(maskinellRolle);
        await db.SaveChangesAsync();
        var tilRolle = await new StrukturkantTjeneste(db).OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "vedtak",
            Kantnode.Begrep(maskinellRolle.Id), null, HjemmelRettskildeId: forskrift.Id, HjemmelEid: forskrift.Eid, Objekt: "testtjenesten",
            Kunnskapsstatus: Strukturkanter.Tekstfunn), "test");
        db.TjenestePremisser.Add(new TjenestePremissEntitet
        {
            Id = Guid.NewGuid(), TjenesteId = master.Id, StrukturkantId = tilRolle.Kant.Id, Rolle = Tjenestenivaer.Deltaker, Rekkefolge = 2, OpprettetAv = "test",
        });
        await db.SaveChangesAsync();

        var ki = await kjede.ForRettskildeAsync(lov, r.V, Spor.Ki);
        var ks = await kjede.ForRettskildeAsync(lov, r.V, Spor.Kvalitetssikret);
        Assert.NotNull(ki);
        Assert.NotNull(ks);
        Assert.Equal((Spor.Ki, Spor.Kvalitetssikret), (ki.Spor, ks.Spor));

        // KI-sporet: alle tre tjenestene, klageinstansen løst via det maskinelle klagepremisset, og merker på hvert ledd.
        Assert.Equal(3, ki.Tjenester.Count);
        Assert.Empty(ki.UtelatteTjenester);
        var kiT = ki.Tjenester.Single(x => x.Id == master.Id);
        Assert.Equal(embete, kiT.Lost.Single(l => l.Rolle == Tjenestenivaer.Klageinstans).Aktor!.Id);
        Assert.Empty(kiT.Utelatt);
        Assert.Equal(2, kiT.LokaleSkjema.Count);
        Assert.All(ki.Kanter, k => Assert.True(ki.Merker.ContainsKey(k.Id)));
        var klagemerke = ki.Merker[klage];
        Assert.Equal((Strukturkanter.MaskineltForeslatt, false, true), (klagemerke.Godkjenning, klagemerke.Kvalitetssikret, klagemerke.Maskinelt));
        Assert.Null(klagemerke.Regel); // «ki:test» har ingen post i registeret: «ikke målt», ikke et lånt tall
        var maskinellMerke = ki.Merker[maskinell.Id];
        Assert.Equal((LeddMerke.ArtTjeneste, true), (maskinellMerke.Art, maskinellMerke.Maskinelt));
        // Skjemaforslaget slås opp i registeret med regelen sin: skjemakoblingen er målt (42 av 46).
        var skjemamerke = ki.Merker[f2.Id];
        Assert.Equal("skjemakobling", skjemamerke.Regel!.Id);
        Assert.Equal((42, 46), (skjemamerke.Regel.Maling!.Riktige, skjemamerke.Regel.Maling.N));

        // KI-sporet har premisset til den maskinelt foreslåtte rollen.
        Assert.Contains(kiT.Premisser, p => p.StrukturkantId == tilRolle.Kant.Id);

        // Kvalitetssikret: den maskinelle tjenesten og fasittjenesten er hull, ikke rader; klagepremisset og premisset til den maskinelle rollen
        // er utelatt med grunnen; det godkjente skjemaet står, det ventende ikke.
        var ksT = Assert.Single(ks.Tjenester);
        Assert.Equal(master.Id, ksT.Id);
        Assert.Equal(new[] { annen.Id, maskinell.Id }.Order(), ks.UtelatteTjenester.Select(t => t.Id).Order());
        Assert.Equal(2, ksT.Utelatt.Count);
        var ute = ksT.Utelatt.Single(u => u.StrukturkantId == klage);
        Assert.Equal((Tjenestenivaer.Klageinstans, Strukturkanter.MaskineltForeslatt), (ute.Rolle, ute.Godkjenning));
        Assert.Contains("maskinelt foreslått", ute.Grunn);
        var uteRolle = ksT.Utelatt.Single(u => u.StrukturkantId == tilRolle.Kant.Id);
        Assert.Equal(Strukturkanter.Godkjent, uteRolle.Godkjenning); // kanten selv er godkjent; det er noden som bare er foreslått
        Assert.Contains(maskinellRolle.Term, uteRolle.Grunn);
        Assert.DoesNotContain(ks.Kanter, k => k.Id == tilRolle.Kant.Id);
        Assert.DoesNotContain(ksT.Lost, l => l.Rolle == Tjenestenivaer.Klageinstans);
        Assert.DoesNotContain(ks.Kanter, k => k.Id == klage);
        Assert.All(ks.Kanter, k => Assert.True(ks.Merker[k.Id].Kvalitetssikret));
        Assert.Equal(f1.Id, Assert.Single(ksT.LokaleSkjema).ForslagId);
        // Det godkjente ansvarlig-premisset står i begge spor.
        Assert.Contains(ksT.Premisser, p => p.StrukturkantId == ansvarlig);

        // Ingenting er kopiert: kantene i «Kvalitetssikret» er en delmengde av kantene i KI-sporet, med samme id-er.
        Assert.Subset(ki.Kanter.Select(k => k.Id).ToHashSet(), ks.Kanter.Select(k => k.Id).ToHashSet());
    }

    /// <summary>Oppsettet for kjeden for én kommune: en lov med en forskrift, en master med et godkjent ansvarlig-premiss og et maskinelt
    /// klagepremiss til statsforvalterklassen, og en master for et annet nivå med et klageorgan som ikke kan løses.</summary>
    private static async Task<Kommunekjede> KommunekjedeAsync(RegelIdeDbContext db)
    {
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
        return new Kommunekjede(kjede, lov.Id, r, master, annen, forskrift, embete.Id, klage.Kant.Id, ansvarlig.Kant.Id);
    }

    private sealed record Kommunekjede(KjedeTjeneste Kjede, Guid Lov, KommuneTilhorighetTests.Register R, TjenesteEntitet Master,
        TjenesteEntitet Annen, (Guid Id, string Eid) Forskrift, Guid Embete, Guid Klage, Guid Ansvarlig);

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

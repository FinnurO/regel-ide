using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 3] Tjenestefasiten. Spørsmålene: skriver tørrkjøringen ingenting? Blir tjenesten en master som er faglig vurdert,
/// aldri godkjent, med hjemmel og premisser? Kobles en kant som finnes, og opprettes en som mangler, som faglig vurdert med fasiten som
/// oppdagelseskilde? Blir en aktør som ikke finnes, et hull i stedet for et gjettet valg? Er importen idempotent, og står et menneskes
/// godkjenning? Importeres en tjeneste med en eier som ikke finnes?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class TjenestefasitImportTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public TjenestefasitImportTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record Oppsett(string Filnavn, string Eli, Guid RettskildeId, string Klasseterm, Guid KlasseId, Guid EksisterendeKant, TjenestefasitFil Fil);

    private async Task<(RegelIdeDbContext Db, Oppsett O)> OppsettAsync()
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

        var id = Guid.NewGuid();
        var eli = $"https://test/{id:N}";
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = id, Doctype = "doc", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "referanse", Tittel = "Testlov " + id, Eli = eli,
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        foreach (var (eid, tekst) in new[] { ("§1/ledd-1", "Kommunen fatter vedtak om testtjenesten."), ("§2/ledd-1", "Kommunen skal sørge for testtilbudet.") })
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = id, Eid = $"{eli}/{eid}", KildeId = eid, NodeType = "ledd", Tekst = tekst, Sorteringsrekkefolge = 0,
            });
        }
        var term = "testkommuneklasse " + id.ToString("N")[..8];
        var klasse = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = term, Status = "publisert", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(klasse);
        await db.SaveChangesAsync();
        var kant = await new StrukturkantTjeneste(db).OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "vedtak", Kantnode.Begrep(klasse.Id), null,
            HjemmelRettskildeId: id, HjemmelEid: $"{eli}/§1/ledd-1", Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: "ki:test"), "test");

        var fil = new TjenestefasitFil("Testlov", eli, new() { ["lov"] = eli },
        [
            new("t01", "Testtjenesten", "Til innbyggere", "ytelse", "kommune", null, "Test.", ["Innbyggere"],
                [new("lov", "§1/ledd-1"), new("lov", "§9/ledd-1")],
                [
                    new("ansvarlig", new TjenestefasitKant("lov", "§1/ledd-1", "K", "vedtak", $"klasse:{term}", null), null),
                    new("ansvarlig", new TjenestefasitKant("lov", "§2/ledd-1", "F", "sorge_for", $"klasse:{term}", null),
                        new TjenestefasitNyKant("testtilbudet", "skal", Strukturkanter.Tekstfunn, null, null)),
                    new("klageinstans", new TjenestefasitKant("lov", "§1/ledd-1", "K", "klage", "rolle:finnes ikke " + id, $"klasse:{term}") { TilOppgitt = true }, null),
                ],
                ["Et kjent hull."]),
            new("t02", "Tjeneste med eier som ikke finnes", null, null, null, "T" + id.ToString("N")[..8], null, null, [], [], null),
        ]);
        return (db, new Oppsett($"test-{id:N}.json", eli, id, term, klasse.Id, kant.Kant.Id, fil));
    }

    [Fact]
    public async Task Torrkjoring_skriver_ingenting()
    {
        var (db, o) = await OppsettAsync();
        await using var _ = db;
        var antall = await db.Tjenester.CountAsync();

        var rapport = await new TjenestefasitImport(db, new StrukturkantTjeneste(db)).ImporterAsync(o.Filnavn, o.Fil, torrkjoring: true, "test");

        Assert.Equal("opprettet", rapport.Tjenester[0].Utfall);
        Assert.Equal(1, rapport.Tjenester[0].NyeKanter);
        Assert.Equal(antall, await db.Tjenester.CountAsync());
        Assert.False(await db.Strukturkanter.AnyAsync(k => k.HjemmelRettskildeId == o.RettskildeId && k.Kategori == "F"));
    }

    [Fact]
    public async Task Import_gir_master_faglig_vurdert_med_hjemler_premisser_og_hull_og_er_idempotent()
    {
        var (db, o) = await OppsettAsync();
        await using var _ = db;
        var import = new TjenestefasitImport(db, new StrukturkantTjeneste(db));

        var rapport = await import.ImporterAsync(o.Filnavn, o.Fil, torrkjoring: false, "test");

        var t = await db.Tjenester.SingleAsync(x => x.OppdagelsesKilde == $"fasit:tjenester/{o.Filnavn}:t01");
        Assert.Equal((Tjenestenivaer.Master, (Guid?)null, "kommune", "faglig_vurdert"), (t.Tjenestenivaa, t.VirksomhetId, t.GjelderForvaltningsniva, t.Godkjenning));
        Assert.Equal([$"{o.Eli}/§1/ledd-1"], await db.TjenesteRegelverksreferanser.Where(r => r.TjenesteId == t.Id).Select(r => r.TilEid).ToListAsync());
        var premisser = await db.TjenestePremisser.Where(p => p.TjenesteId == t.Id).OrderBy(p => p.Rekkefolge).ToListAsync();
        Assert.Equal(2, premisser.Count);
        Assert.Equal(o.EksisterendeKant, premisser[0].StrukturkantId); // kanten som fantes, er koblet, ikke kopiert
        var ny = await db.Strukturkanter.SingleAsync(k => k.Id == premisser[1].StrukturkantId);
        Assert.Equal((Strukturkanter.FagligVurdert, $"fasit:tjenester/{o.Filnavn}:t01", "skal"), (ny.Status, ny.OppdagelsesKilde, ny.Modalitet));
        // Hull: den kjente, noden som ikke finnes, og aktøren som ikke finnes.
        Assert.Contains("Et kjent hull.", t.KjenteHull);
        Assert.Contains(t.KjenteHull, h => h.Contains("§9/ledd-1"));
        Assert.Contains(t.KjenteHull, h => h.Contains("finnes ikke i katalogen"));
        // Eieren finnes ikke: ikke importert.
        Assert.Equal("ikke_importert", rapport.Tjenester[1].Utfall);

        // Et menneske godkjenner; en ny kjøring oppdaterer, oppretter ingen nye kanter og beholder godkjenningen.
        await new TjenesteregisterTjeneste(db).SettGodkjenningAsync(t.Id, "godkjent", "test");
        var andre = await import.ImporterAsync(o.Filnavn, o.Fil, torrkjoring: false, "test");
        Assert.Equal(("oppdatert", 0), (andre.Tjenester[0].Utfall, andre.Tjenester[0].NyeKanter));
        db.ChangeTracker.Clear();
        Assert.Equal("godkjent", (await db.Tjenester.SingleAsync(x => x.Id == t.Id)).Godkjenning);
        Assert.Equal(2, await db.TjenestePremisser.CountAsync(p => p.TjenesteId == t.Id));
    }

    /// <summary>[Ny, pilot sykt barn, 2026-12-11] Spørsmålene: blir vilkårene skrevet på masteren uten eier (samlenivå), med hjemmelen som
    /// finnes og hullet for den som ikke finnes? Får tjenesten handlingen med kanal og hjemmel, livshendelsen, resultatet og kontaktpunktet?
    /// Gir en ny kjøring ingen nye kanter, vilkår eller handlinger, og blir et vilkår som er tatt ut av fila historisk (ikke slettet)?
    /// Er et vilkår på samlenivå skrivebeskyttet i vilkårsregisteret?</summary>
    [Fact]
    public async Task Vilkar_handlinger_og_livshendelser_skrives_pa_samleniva_og_er_idempotente()
    {
        var (db, o) = await OppsettAsync();
        await using var _ = db;
        var rad = o.Fil.Tjenester[0] with
        {
            Vilkar =
            [
                new("v1", "Testvilkåret", "Beskrivelse.", "materiell", "skjonnsbasert", [new("lov", "§1/ledd-1"), new("lov", "§9/ledd-1")]),
                new("v2", "Formelt vilkår", null, "formell", "regelbasert", [new("lov", "§2/ledd-1")]),
            ],
            Handlinger = [new("Søke om testtjenesten", "soke", "soker", [new("nettsted", "https://example.test/sok")], [new("lov", "§1/ledd-1")])],
            Livshendelser = ["Alvorlig sykt barn"],
            Resultat = new TjenestefasitResultat("Vedtak om testtjenesten", "rights"),
            Kontaktpunkt = "https://example.test/kontakt",
        };
        var fil = o.Fil with { Tjenester = [rad] };
        var import = new TjenestefasitImport(db, new StrukturkantTjeneste(db));

        var forste = await import.ImporterAsync(o.Filnavn, fil, torrkjoring: false, "test");

        Assert.Equal((2, 1), (forste.Tjenester[0].Vilkar, forste.Tjenester[0].Handlinger));
        var t = await db.Tjenester.SingleAsync(x => x.OppdagelsesKilde == $"fasit:tjenester/{o.Filnavn}:t01");
        Assert.Equal(["Alvorlig sykt barn"], t.Livshendelser);
        Assert.Equal(("Vedtak om testtjenesten", "https://example.test/kontakt"), (t.Output, t.Kontaktpunkt));
        var vilkar = await db.Vilkar.Where(v => v.TjenesteId == t.Id).OrderBy(v => v.OppdagelsesKilde).ToListAsync();
        Assert.Equal(2, vilkar.Count);
        Assert.All(vilkar, v => Assert.Null(v.VirksomhetId));
        Assert.Equal($"fasit:tjenester/{o.Filnavn}:t01:v1", vilkar[0].OppdagelsesKilde);
        Assert.Contains($"{o.Eli}/§1/ledd-1", vilkar[0].JuridiskGrunnlagJson);
        Assert.DoesNotContain("§9/ledd-1", vilkar[0].JuridiskGrunnlagJson); // noden finnes ikke: hull, ikke gjettet
        Assert.Contains(t.KjenteHull, h => h.StartsWith("Vilkår v1:") && h.Contains("§9/ledd-1"));
        var handling = await db.Handlinger.SingleAsync(h => h.TjenesteId == t.Id);
        Assert.Contains("https://example.test/sok", handling.KanalerJson);
        Assert.Equal([$"{o.Eli}/§1/ledd-1"], await db.HandlingRegelverksreferanser.Where(r => r.HandlingId == handling.Id).Select(r => r.TilEid).ToListAsync());

        // Vilkåret på samlenivå kan ikke endres i vilkårsregisteret (bare fasitimporten skriver det).
        await Assert.ThrowsAsync<ArgumentException>(() => new VilkarregisterTjeneste(db).SettStatusAsync(vilkar[0].Id, "validert", "test"));

        // Ny kjøring med v2 tatt ut: ingen nye kanter, ingen nye rader, v2 blir historisk.
        var andreFil = fil with { Tjenester = [rad with { Vilkar = [rad.Vilkar![0]] }] };
        var andre = await import.ImporterAsync(o.Filnavn, andreFil, torrkjoring: false, "test");
        Assert.Equal(0, andre.NyeKanter);
        db.ChangeTracker.Clear();
        Assert.Equal(1, await db.Vilkar.CountAsync(v => v.TjenesteId == t.Id && v.Entitetsstatus == "gjeldende"));
        Assert.Equal("historisk", (await db.Vilkar.SingleAsync(v => v.Id == vilkar[1].Id)).Entitetsstatus);
        Assert.Equal(1, await db.Handlinger.CountAsync(h => h.TjenesteId == t.Id && h.Entitetsstatus == "gjeldende"));
        Assert.Equal(1, await db.HandlingRegelverksreferanser.CountAsync(r => r.HandlingId == handling.Id));
    }
}

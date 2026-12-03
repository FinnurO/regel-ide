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
}

using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 7] Sjekklista på «Til vurdering». Spørsmålene: står de fem stegene i rekkefølge? Telles det som gjenstår av dataene
/// (tjenester som mangler, premisser som er hull, utsagn og tjenester som ikke er godkjent)? Blir et steg ferdig når det som gjenstår, er gjort?
/// <para>Testbasen er delt: påstandene sammenligner før og etter testens egne rader, ikke absolutte tall.</para>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class BarnehagedemoTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public BarnehagedemoTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Stegene_star_i_rekkefolge_og_teller_det_som_gjenstar()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var tjeneste = new BarnehagedemoTjeneste(db);
        var for_ = await tjeneste.HentAsync();

        var lov = await KommuneTilhorighetTests.RettskildeAsync(db, "Kommunen fatter vedtak.");
        var klasse = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = "testklasse demo " + Guid.NewGuid().ToString("N")[..6], Status = "publisert",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(klasse);
        await db.SaveChangesAsync();
        var kant = await new StrukturkantTjeneste(db).OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "vedtak", Kantnode.Begrep(klasse.Id), null,
            HjemmelRettskildeId: lov.Id, HjemmelEid: lov.Eid, Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: "ki:test"), "test");
        var t = new TjenesteEntitet
        {
            Id = Guid.NewGuid(), Tittel = "Demotjeneste", Status = "utkast", OpprettetAv = "test", Tjenestenivaa = Tjenestenivaer.Master,
            GjelderForvaltningsniva = "kommune", Godkjenning = "faglig_vurdert", Kanaler = [], Sprak = [],
            OppdagelsesKilde = $"fasit:tjenester/barnehageloven.json:test-{Guid.NewGuid():N}",
            KjenteHull = ["Premiss klageinstans: K klage fra rolle:x (opptak §8/ledd-1): Aktøren «x» (rolle) finnes ikke i katalogen."],
        };
        db.Tjenester.Add(t);
        db.TjenestePremisser.Add(new TjenestePremissEntitet { Id = Guid.NewGuid(), TjenesteId = t.Id, StrukturkantId = kant.Kant.Id, Rolle = "ansvarlig", OpprettetAv = "test" });
        await db.SaveChangesAsync();

        var etter = await tjeneste.HentAsync();
        Assert.Equal(["aktorer", "import", "utsagn", "tjenester", "skjema"], etter.Steg.Select(s => s.Id));
        Assert.Equal([1, 2, 3, 4, 5], etter.Steg.Select(s => s.Nr));
        int G(BarnehagedemoSjekkliste l, string id) => l.Steg.Single(s => s.Id == id).Gjenstar ?? -1;
        Assert.Equal(G(for_, "utsagn") + 1, G(etter, "utsagn"));
        Assert.Equal(G(for_, "tjenester") + 1, G(etter, "tjenester"));
        Assert.Contains(kant.Kant.Id.ToString(), etter.Steg.Single(s => s.Id == "utsagn").Lenke);
        Assert.StartsWith("/ki-oppdagelse?kant=", etter.Steg.Single(s => s.Id == "utsagn").Lenke);
        Assert.False(etter.Ferdig);

        // Godkjent tjeneste og godkjent utsagn: tallene går ned igjen.
        await new TjenesteregisterTjeneste(db).SettGodkjenningAsync(t.Id, "godkjent", "test");
        (await db.Strukturkanter.SingleAsync(k => k.Id == kant.Kant.Id)).Status = Strukturkanter.Godkjent;
        await db.SaveChangesAsync();
        var godkjent = await tjeneste.HentAsync();
        Assert.Equal(G(for_, "utsagn"), G(godkjent, "utsagn"));
        Assert.Equal(G(for_, "tjenester"), G(godkjent, "tjenester"));
    }
}

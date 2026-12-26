using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, avgjørelsesrunden 2026-12-26, #600] Når skjemareglene (docs/17 §12) rettes, trekkes ventende forslag som reglene ikke lenger gir:
/// status «Erstattet» med grunnen, aldri «Avvist» (bare et menneske avviser). Godkjente og avviste forslag, og forslag fra andre regelfiler,
/// røres ikke. Tørrkjøringen teller uten å skrive. Samme SQLite-mønster som <see cref="SkjemakoblingOppgaveregisterTests"/>.
/// </summary>
public sealed class SkjemakoblingTrekkTests : IAsyncLifetime
{
    private string _filsti = "";

    public Task InitializeAsync()
    {
        _filsti = Path.Combine(Path.GetTempPath(), $"regelide-skjematrekk-{Guid.NewGuid():N}.db");
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_filsti)) File.Delete(_filsti);
        return Task.CompletedTask;
    }

    private static readonly Skjemaregler Regler = new("test.json", "barnehag", null, [], [],
        [new Skjemaregel("t05", ["spesialpedagogisk"], ["skyss"]), new Skjemaregel("t01", ["plass"], [])]);

    [Fact]
    public async Task Forslag_reglene_ikke_lenger_gir_trekkes_uten_aa_avvises()
    {
        await using var db = new RegelIdeDbContext(new DbContextOptionsBuilder<RegelIdeDbContext>().UseSqlite($"Data Source={_filsti}").Options);
        await Databaseoppsett.SorgForSkjemaAsync(db);
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommune", OpprettetTidspunkt = DateTimeOffset.UtcNow };
        var samle = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = "Skjema", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        TjenesteEntitet Master(string id) => new()
        {
            Id = Guid.NewGuid(), Tittel = id, Status = "utkast", OpprettetAv = "test", Tjenestenivaa = Tjenestenivaer.Master, GjelderForvaltningsniva = "kommune",
            OppdagelsesKilde = $"fasit:{TjenestefasitImport.Mappe}/test.json:{id}", Kanaler = [], Sprak = [],
        };
        var t05 = Master("t05");
        var t01 = Master("t01");
        db.Virksomheter.Add(v);
        db.Tjenester.AddRange(samle, t05, t01);
        HandlingEntitet Skjema(string navn)
        {
            var e = new EksternKildeEntitet { Id = Guid.NewGuid(), Kildetype = SkjemakoblingTjeneste.Kildetype, EksternId = navn, RaaJson = "{}", InnholdsHash = navn };
            db.EksterneKilder.Add(e);
            var h = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = samle.Id, Navn = navn, Handlingstype = "annet", Status = "utkast", OpprettetAv = "test", EksternKildeId = e.Id };
            db.Handlinger.Add(h);
            return h;
        }
        var skyss = Skjema("Barnehage - skyss til spesialpedagogisk hjelp");
        var spesped = Skjema("Barnehage - spesialpedagogisk hjelp");
        var godkjent = Skjema("Barnehage - skyss, spesialpedagogisk (godkjent)");
        var annenFil = Skjema("Barnehage - skyss (annen fil)");
        HandlingMasterforslagEntitet Forslag(HandlingEntitet h, TjenesteEntitet m, string status, string regel = "skjemaregler:test.json:t05") => new()
        {
            Id = Guid.NewGuid(), HandlingId = h.Id, MasterTjenesteId = m.Id, Regel = regel, Grunnlag = "Navnet inneholder «spesialpedagogisk».",
            Status = status, OpprettetAv = "test",
        };
        var fSkyss = Forslag(skyss, t05, "Venter");
        var fSpesped = Forslag(spesped, t05, "Venter");
        var fGodkjent = Forslag(godkjent, t05, "Godkjent");
        var fAnnen = Forslag(annenFil, t05, "Venter", "skjemaregler:annen.json:t05");
        db.HandlingMasterforslag.AddRange(fSkyss, fSpesped, fGodkjent, fAnnen);
        await db.SaveChangesAsync();
        var kobling = new SkjemakoblingTjeneste(db);

        var torr = await kobling.KjorAsync(Regler, torrkjoring: true, "test");
        Assert.Equal(1, torr.Trukket);
        Assert.Equal("Venter", (await db.HandlingMasterforslag.AsNoTracking().SingleAsync(f => f.Id == fSkyss.Id)).Status);

        var rapport = await kobling.KjorAsync(Regler, torrkjoring: false, "test");
        Assert.Equal(1, rapport.Trukket);
        var etter = await db.HandlingMasterforslag.AsNoTracking().ToDictionaryAsync(f => f.Id);
        Assert.Equal("Erstattet", etter[fSkyss.Id].Status);
        Assert.Contains("Trukket", etter[fSkyss.Id].Grunnlag);
        Assert.Equal(("Venter", "Godkjent", "Venter"), (etter[fSpesped.Id].Status, etter[fGodkjent.Id].Status, etter[fAnnen.Id].Status));
        Assert.DoesNotContain(etter.Values, f => f.Status == "Avvist");

        Assert.Equal(0, (await kobling.KjorAsync(Regler, torrkjoring: false, "test")).Trukket);
    }
}

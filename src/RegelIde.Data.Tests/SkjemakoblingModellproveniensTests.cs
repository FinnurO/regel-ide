using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, kh-04 i data/fasit/skjema/uklarheter.json, docs/40 §3] En ny kjøring av skjemakoblingen uten KI-kall skal ikke skrive om
/// oppdagelseskilden til de lagrede KI-svarene. Før rettingen ble «ki:&lt;modell&gt;:skjemakobling» laget av modellen som var konfigurert da
/// kjøringen gikk (<c>RegelIde:KiAgent:Modell</c>), og en annen konfigurert modell ga 450 «oppdaterte» rader for fylkeskommunene uten at
/// sikkerheten endret seg. Nå lagres modellen med svaret, og et svar uten lagret modell beholder det som står i basen.
/// Hele løpet (<see cref="SkjemaAktorHjemmelTjeneste.KjorAsync"/>) mot SQLite, med en falsk KI-klient. Ingen ekte KI-kall.
/// </summary>
public sealed class SkjemakoblingModellproveniensTests : IAsyncLifetime
{
    private const string Kilde = "fylkeskommune_dialogtjeneste";
    private const string Navn = "Kh04 testskjema for modellproveniens";
    private string _filsti = "", _mappe = "";

    public Task InitializeAsync()
    {
        _filsti = Path.Combine(Path.GetTempPath(), $"regelide-kh04-{Guid.NewGuid():N}.db");
        _mappe = Directory.CreateTempSubdirectory("regelide-kh04-").FullName;
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_filsti)) File.Delete(_filsti);
        if (Directory.Exists(_mappe)) Directory.Delete(_mappe, true);
        return Task.CompletedTask;
    }

    private string Utdata => Path.Combine(_mappe, "ki-utdata");

    /// <summary>Den ekte konfigurasjonen uten regler, så skjemaet alltid går gjennom KI-laget.</summary>
    private static SkjemakoblingKonfig Konfig => SkjemakoblingKonfig.Les(SkjemaAktorHjemmelTests.FinnKonfig()) with { Regler = [] };

    private RegelIdeDbContext Db() =>
        new(new DbContextOptionsBuilder<RegelIdeDbContext>().UseSqlite($"Data Source={_filsti}").Options);

    /// <summary>Én fylkeskommune med ett skjema (én handling) fra kilden.</summary>
    private async Task SeedAsync()
    {
        await using var db = Db();
        await Databaseoppsett.SorgForSkjemaAsync(db);
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testfylke fylkeskommune", Organisasjonsnummer = "999999999", OpprettetTidspunkt = DateTimeOffset.UtcNow };
        var t = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = "Dialogtjenester", Status = "utkast", OpprettetAv = "test" };
        var e = new EksternKildeEntitet
        {
            Id = Guid.NewGuid(), Kildetype = Kilde, EksternId = "kh04-1", RaaJson = $$"""{"navn":"{{Navn}}","kategori":"Opplæring"}""",
            InnholdsHash = "kh04", HentetTidspunkt = DateTimeOffset.UtcNow,
        };
        var h = new HandlingEntitet
        {
            Id = Guid.NewGuid(), TjenesteId = t.Id, Navn = Navn, Handlingstype = "annet", EksternKildeId = e.Id, Status = "utkast", OpprettetAv = "test",
        };
        db.AddRange(v, t, e, h);
        await db.SaveChangesAsync();
    }

    /// <summary>Et lagret svar fra steg A slik det lå i ki-utdata før modellen ble lagret med svaret: uten «modell».</summary>
    private void LagreGammeltSvar()
    {
        var lager = new SkjemaAktorHjemmelTjeneste.SkjemaKiLager(Path.Combine(Utdata, Kilde));
        var k = Skjemakoblinger.Innholdsnokkel(Konfig.Promptversjon, Navn, null, "Opplæring");
        lager.A[k] = JsonNode.Parse($$"""
            {"id":"{{k}}","art":"informasjon","ansvarlig":"utgiver","hjemler":[],"konfidens":"hoy","begrunnelse":"Kontaktskjema."}
            """)!;
        lager.Lagre();
    }

    private async Task<SkjemaAktorHjemmelRapport> KjorAsync(string konfigurertModell, IKiAgentKlient? ki = null)
    {
        await using var db = Db();
        return await new SkjemaAktorHjemmelTjeneste(db).KjorAsync(Kilde, Konfig, Utdata, skriv: true, "test", ki, konfigurertModell, parallelle: 1);
    }

    private async Task<List<string>> KiKilderAsync()
    {
        await using var db = Db();
        return await db.Skjemakoblinger.AsNoTracking().Where(x => x.Kildetype == Kilde && x.OppdagelsesKilde.StartsWith("ki:"))
            .Select(x => x.OppdagelsesKilde).ToListAsync();
    }

    [Fact]
    public async Task Ny_kjoring_uten_kiKall_gir_null_oppdaterte_selv_om_den_konfigurerte_modellen_er_endret()
    {
        await SeedAsync();

        // Første kjøring gjør KI-kallet med modell A. Modellen lagres med svaret, og står i oppdagelseskilden.
        var forste = await KjorAsync("modell-A", new FalskKi());
        Assert.Equal(1, forste.KiKallGjort);
        Assert.True(forste.Nye > 0);
        Assert.Equal(["ki:modell-A:skjemakobling"], (await KiKilderAsync()).Distinct());
        var lagret = File.ReadAllText(Assert.Single(Directory.GetFiles(Path.Combine(Utdata, Kilde), "a-*.json")));
        Assert.Contains("\"modell\": \"modell-A\"", lagret);

        // Ny kjøring uten KI-kall, med en annen konfigurert modell: ingenting endres, og modellen som laget svaret beholdes.
        var andre = await KjorAsync("modell-B");
        Assert.Equal(0, andre.KiKallGjort);
        Assert.Equal(0, andre.Oppdatert);
        Assert.Equal(0, andre.Nye);
        Assert.Equal(0, andre.Foreldet);
        Assert.Equal(forste.Nye, andre.Uendret);
        Assert.Equal(["ki:modell-A:skjemakobling"], (await KiKilderAsync()).Distinct());
    }

    [Fact]
    public async Task Svar_uten_lagret_modell_beholder_oppdagelseskilden_i_basen()
    {
        await SeedAsync();
        LagreGammeltSvar();

        // Raden finnes ikke fra før: den konfigurerte modellen er det eneste som finnes (som før rettingen).
        var forste = await KjorAsync("modell-A");
        Assert.Equal(0, forste.KiKallGjort);
        Assert.True(forste.Nye > 0);
        Assert.Equal(["ki:modell-A:skjemakobling"], (await KiKilderAsync()).Distinct());

        // Raden finnes: det som står i basen beholdes, og kjøringen er idempotent.
        var andre = await KjorAsync("modell-B");
        Assert.Equal(0, andre.Oppdatert);
        Assert.Equal(forste.Nye, andre.Uendret);
        Assert.Equal(["ki:modell-A:skjemakobling"], (await KiKilderAsync()).Distinct());
    }

    [Fact]
    public void Oppdagelseskilden_kommer_fra_svaret_naar_modellen_er_lagret()
    {
        var medModell = new KiSkjemaforslag("x", "informasjon", "utgiver", [], "hoy", null, "deepseek-ai/DeepSeek-V4-Flash");
        var utenModell = medModell with { Modell = null };
        Assert.Equal("ki:deepseek-ai/DeepSeek-V4-Flash:skjemakobling", SkjemaAktorHjemmelTjeneste.Oppdagelse(medModell, "ki:annen:skjemakobling"));
        Assert.Equal("ki:annen:skjemakobling", SkjemaAktorHjemmelTjeneste.Oppdagelse(utenModell, "ki:annen:skjemakobling"));
        Assert.Equal("ki:annen:skjemakobling", SkjemaAktorHjemmelTjeneste.Oppdagelse(null, "ki:annen:skjemakobling"));
    }

    /// <summary>Svarer på steg A med ett forslag uten hjemmel (informasjon, utgiveren er ansvarlig), så steg B ikke kalles.</summary>
    private sealed class FalskKi : IKiAgentKlient
    {
        public Task<KiSvar> GenererAsync(string systemInstruks, string kontekst, CancellationToken ct = default) =>
            Task.FromResult(new KiSvar("""
                {"skjema":[{"id":"S1","art":"informasjon","ansvarlig":"utgiver","hjemler":[],"konfidens":"hoy","begrunnelse":"Kontaktskjema."}]}
                """, 100, 50));
    }
}

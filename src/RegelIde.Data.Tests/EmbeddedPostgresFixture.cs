using Microsoft.EntityFrameworkCore;
using MysticMind.PostgresEmbed;
using RegelIde.TestInfrastruktur;

namespace RegelIde.Data.Tests;

/// <summary>
/// Kjører migrasjonene mot en ekte, engangs Postgres-instans (ingen Docker/Podman nødvendig i
/// dette miljøet — se src/README.md). Delt per testklasse via IClassFixture, ikke per test,
/// siden oppstart av embedded Postgres tar noen sekunder.
/// </summary>
public sealed class EmbeddedPostgresFixture : IAsyncLifetime
{
    private PgServer? _server;
    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        // Eksplisitt instanceId OG fast port: unngår kollisjon med andre embedded Postgres-instanser
        // når `dotnet test` kjøres for hele løsningen og flere testprosjekter starter embedded
        // Postgres samtidig — PgServers auto-portvalg (port: 0) viste seg upålitelig under akkurat
        // denne samtidigheten. RegelIde.Api.Tests bruker i dag auto-portvalg (se
        // EmbeddedPostgresApiFixture.cs) — i prinsippet kunne den lande på nettopp 55432 i vinduet
        // før denne fixturen binder den, men det er IKKE bekreftet som en reell årsak til noe
        // observert flaky-tilfelle (GitHub-issue #10) — kun et teoretisk, samme-klasse problem.
        // [ENDRET 2026-10-23] Standardporten er flyttet fra 55432 til 15432: Windows (WSL/Hyper-V) reserverte
        // portområdet 55431–55530, så Data-testene startet ikke lokalt. Porten kan overstyres med
        // REGELIDE_TEST_PG_PORT. CI (Linux) bruker standardverdien.
        var port = int.TryParse(Environment.GetEnvironmentVariable("REGELIDE_TEST_PG_PORT"), out var p) ? p : 15432;
        // [ENDRET, CI-mellomlagring, 2026-12-08] dbDir fra REGELIDE_TEST_PG_DIR (null = PgServers standard, som før), og
        // oppstarten prøves på nytt ved nedlastings- eller nettverksfeil. Bakgrunn: run 47923164865 (RegelIde.Api.Tests)
        // feilet med «Failed to download PgBinary». Se EmbeddedPostgresHjelper og .github/workflows/tester.yml.
        _server = new PgServer(EmbeddedPostgresHjelper.PgVersjon, dbDir: EmbeddedPostgresHjelper.PgMappeFraMiljo(),
            instanceId: Guid.NewGuid(), port: port, clearInstanceDirOnStop: true);
        await EmbeddedPostgresHjelper.StartMedNyeForsokAsync(_server.Start);
        ConnectionString = $"Host=localhost;Port={_server.PgPort};Username=postgres;Password=postgres;Database=regelide_test";

        // PgServer.Start() returnerer før Postgres faktisk tar imot tilkoblinger — under samtidig
        // `dotnet test` av flere prosjekter (denne + RegelIde.Api.Tests sin egen embedded Postgres)
        // rekker oppstarten ikke alltid å bli klar før dette første kallet, og
        // ExecuteSqlRawAsync-en under timer ut (GitHub-issue #10, "flaky, ikke deterministisk").
        var masterConnString = "Host=localhost;Port=" + _server.PgPort + ";Username=postgres;Password=postgres;Database=postgres";
        await EmbeddedPostgresHjelper.VentTilKlarAsync(masterConnString);

        await using var master = new RegelIdeDbContext(NyOptions(masterConnString));
        // [Ny, issue #310, 2026-10-07] Server-loggen skrus ned til FATAL. Målt: med flere tester som
        // FORVENTER en DB-skranke-feil (hver gir en ERROR-linje + hele INSERT-setningen i loggen) hang den
        // N-te slike INSERT-en til 30 s timeout — backend «active» uten ventehendelse i pg_stat_activity,
        // uavhengig av hvilken test/tabell det var (TjenestelisteImporterTests og VirksomhetsbegrepTjenesteTests
        // i samme kjøring; master hadde akkurat færre slike feil og var grønn). Antatt årsak, IKKE bevist:
        // postgres' stderr-rør (arvet via pg_ctl) leses ikke lenger, og når det er fullt blokkerer neste
        // logglinje. Testene trenger ikke serverloggen — feilen kommer uansett til klienten.
        await master.Database.ExecuteSqlRawAsync(
            "ALTER SYSTEM SET log_min_messages = 'fatal'; ALTER SYSTEM SET log_min_error_statement = 'panic'; "
            + "ALTER SYSTEM SET log_checkpoints = 'off'; SELECT pg_reload_conf();");
        await master.Database.ExecuteSqlRawAsync("CREATE DATABASE regelide_test;");

        await using var db = new RegelIdeDbContext(NyOptions(ConnectionString));
        await db.Database.MigrateAsync();

        // Speiler seeding-blokken i RegelIde.Api/Program.cs -- TekstTaggTjeneste validerer kind mot
        // denne tabellen nå (2026-07-25), ikke en hardkodet liste, så testene trenger radene her.
        db.TaggKindKonfigurasjoner.AddRange(
            new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "begrep", Navn = "Begrep", Farge = "accent", Sorteringsrekkefolge = 0 },
            new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "tjeneste", Navn = "Tjeneste", Farge = "info", Sorteringsrekkefolge = 1 },
            new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "vilkar", Navn = "Vilkår", Farge = "warning", Sorteringsrekkefolge = 2 },
            new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "regel", Navn = "Regel", Farge = "success", Sorteringsrekkefolge = 3 },
            // [Ny, navnekandidat-wizard-runden, 2026-09-07] Femte kind, se Program.cs-seeden.
            new TaggKindKonfigurasjonEntitet { Id = Guid.NewGuid(), Kode = "virksomhet", Navn = "Virksomhet", Farge = "brand1", Sorteringsrekkefolge = 4 });
        await db.SaveChangesAsync();
    }

    public RegelIdeDbContext NyDbContext() => new(NyOptions(ConnectionString));

    private static DbContextOptions<RegelIdeDbContext> NyOptions(string connString) =>
        new DbContextOptionsBuilder<RegelIdeDbContext>().UseNpgsql(connString).Options;

    public Task DisposeAsync()
    {
        try
        {
            _server?.Stop();
        }
        catch (UnauthorizedAccessException)
        {
            // Kjent Windows-spesifikt opprydningsproblem i MysticMind.PostgresEmbed — en fillås
            // (f.eks. icudt*.dll) kan henge igjen kort tid etter at Postgres-prosessen er stoppet.
            // Ufarlig for testresultatet (selve testen er allerede ferdig når dette skjer); scratch-
            // mappen ryddes uansett bort av OS-et over tid.
        }
        try
        {
            // PgServer.Dispose() kaller SELV Stop() -> RemoveInstanceDir() internt (samme kode-sti,
            // samme fillås-risiko som over) — uten denne try/catch-en propagerer akkurat samme
            // UnauthorizedAccessException herfra i stedet, som xUnit rapporterer som en
            // "Test Collection Cleanup Failure" og (observert 2026-08-10) får til å blåse opp
            // rapportert test-totalt/feilantall kraftig, selv om alle testene selv allerede er ferdige
            // og grønne på dette tidspunktet.
            _server?.Dispose();
        }
        catch (UnauthorizedAccessException)
        {
            // Samme begrunnelse som over.
        }
        return Task.CompletedTask;
    }
}

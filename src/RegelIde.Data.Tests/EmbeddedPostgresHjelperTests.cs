using System.Net.Http;
using RegelIde.TestInfrastruktur;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, CI-mellomlagring, 2026-12-08] Nye forsøk i <see cref="EmbeddedPostgresHjelper.StartMedNyeForsokAsync"/>
/// skal bare skje ved nedlastings- og nettverksfeil (run 47923164865, «Failed to download PgBinary»). Andre
/// oppstartsfeil skal kastes med én gang, som før. Ingen Postgres her: <c>start</c> er en stubb som kaster
/// feilene PgServer 4.0.0 kaster (samme innpakning som i PgServer.cs <c>DownloadPgBinary</c>).
/// </summary>
public class EmbeddedPostgresHjelperTests
{
    private static Exception Nedlastingsfeil() =>
        new("Failed to download PgBinary", new HttpRequestException("Name or service not known"));

    [Fact]
    public async Task Nedlastingsfeil_proves_paa_nytt_til_det_lykkes()
    {
        var kall = 0;
        await EmbeddedPostgresHjelper.StartMedNyeForsokAsync(() =>
        {
            kall++;
            if (kall < 3) throw Nedlastingsfeil();
        }, forstePause: TimeSpan.Zero);

        Assert.Equal(3, kall);
    }

    [Fact]
    public async Task Nedlastingsfeil_kastes_etter_tre_forsok()
    {
        var kall = 0;
        var ex = await Assert.ThrowsAsync<Exception>(() => EmbeddedPostgresHjelper.StartMedNyeForsokAsync(() =>
        {
            kall++;
            throw Nedlastingsfeil();
        }, forstePause: TimeSpan.Zero));

        Assert.Equal(3, kall);
        Assert.Equal("Failed to download PgBinary", ex.Message);
    }

    [Fact]
    public async Task Andre_feil_kastes_med_en_gang()
    {
        var kall = 0;
        await Assert.ThrowsAsync<Exception>(() => EmbeddedPostgresHjelper.StartMedNyeForsokAsync(() =>
        {
            kall++;
            throw new Exception("InitDb execution returned an error code 1");
        }, forstePause: TimeSpan.Zero));

        Assert.Equal(1, kall);
    }

    [Fact]
    public void Gjenkjenner_nettverksfeil_ogsaa_uten_innpakning()
    {
        Assert.True(EmbeddedPostgresHjelper.ErNedlastingsEllerNettverksfeil(new HttpRequestException("timeout")));
        Assert.True(EmbeddedPostgresHjelper.ErNedlastingsEllerNettverksfeil(new AggregateException(new System.Net.Sockets.SocketException())));
        Assert.False(EmbeddedPostgresHjelper.ErNedlastingsEllerNettverksfeil(new IOException("Gave up waiting for server to start after 30000ms")));
    }
}

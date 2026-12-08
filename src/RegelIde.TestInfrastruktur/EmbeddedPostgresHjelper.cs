using System.Net.Sockets;
using Npgsql;

namespace RegelIde.TestInfrastruktur;

/// <summary>
/// Delt mellom <c>RegelIde.Data.Tests</c> sin <c>EmbeddedPostgresFixture</c> og
/// <c>RegelIde.Api.Tests</c> sin <c>EmbeddedPostgresApiFixture</c> (GitHub-issue #10, "Flaky: hele
/// RegelIde.Data.Tests faller ved fullkjøring av løsningen").
/// <para>
/// <c>PgServer.Start()</c> returnerer før Postgres faktisk tar imot tilkoblinger (serveren rapporterer
/// "57P03 the database system is starting up" en liten stund etter oppstart). Under normal last rekker
/// serveren å bli klar før første kall — men når `dotnet test` kjører flere testprosjekter i parallell
/// og flere embedded Postgres-instanser starter samtidig, blir oppstarten treg nok til at den aller
/// første tilkoblingen (typisk et <c>CREATE DATABASE</c>-kall rett etter <c>Start()</c>) timer ut.
/// Ikke-deterministisk — derav "flaky", ikke en ekte feil i produksjonskoden.
/// </para>
/// <para>
/// Fantes tidligere som to nesten-identiske private metoder i de to fixturene, med risiko for å drifte
/// fra hverandre (og de gjorde det — kun <c>EmbeddedPostgresApiFixture</c> hadde ventingen). Ett delt
/// sted i stedet.
/// </para>
/// </summary>
public static class EmbeddedPostgresHjelper
{
    /// <summary>
    /// [Ny, CI-mellomlagring, 2026-12-08] Postgres-versjonen begge fiksturene starter. Samlet her i stedet
    /// for som to løse strenger, fordi <c>.github/workflows/tester.yml</c> leser akkurat denne linja for å
    /// bygge cache-nøkkelen til binærene. Endres versjonen, får CI automatisk en ny nøkkel.
    /// </summary>
    public const string PgVersjon = "15.4.0";

    /// <summary>
    /// [Ny, CI-mellomlagring, 2026-12-08] Mappa PgServer skal bruke som <c>dbDir</c>, fra miljøvariabelen
    /// <c>REGELIDE_TEST_PG_DIR</c>. <c>null</c> når variabelen mangler, og da bruker PgServer sin egen
    /// standard (<c>./pg_embed</c> under arbeidsmappa, altså testprosjektets bin-mappe), som før.
    /// <para>
    /// Hvorfor: testkjøringen 47923164865 (commit 9f6c42a) feilet med «Failed to download PgBinary» i
    /// RegelIde.Api.Tests. Hver CI-jobb lastet ned binærene på nytt fra Maven Central, fordi de lå i bin-
    /// mappa til en fersk utsjekk. Med en fast mappe kan workflowen mellomlagre dem.
    /// </para>
    /// <para>
    /// Lest fra kildekoden til MysticMind.PostgresEmbed 4.0.0 (PgServer.cs, commit 3b08c71) og bekreftet med
    /// refleksjon mot 4.0.0-DLL-en 2026-12-08: <c>dbDir</c> er konstruktørparameteren, og PgServer legger
    /// alt under <c>&lt;dbDir&gt;/pg_embed</c>. Nedlastingen havner i <c>pg_embed/binaries</c> (jar + txz),
    /// instansene i <c>pg_embed/&lt;instanceId&gt;</c>. Nedlastingen hoppes over når txz-fila allerede finnes.
    /// Derfor mellomlagrer workflowen bare <c>pg_embed/binaries</c>.
    /// </para>
    /// </summary>
    public static string? PgMappeFraMiljo()
    {
        var mappe = Environment.GetEnvironmentVariable("REGELIDE_TEST_PG_DIR");
        return string.IsNullOrWhiteSpace(mappe) ? null : mappe;
    }

    /// <summary>
    /// [Ny, CI-mellomlagring, 2026-12-08] Kjører <paramref name="start"/> (i praksis <c>PgServer.Start</c>)
    /// og prøver på nytt opptil <paramref name="maksAntallForsok"/> ganger, med doblet pause hver gang,
    /// men bare når feilen er en nedlastings- eller nettverksfeil (se <see cref="ErNedlastingsEllerNettverksfeil"/>).
    /// Alle andre feil kastes med én gang, som før.
    /// <para>
    /// Hvorfor: run 47923164865 feilet på «Failed to download PgBinary». Biblioteket prøver allerede tre ganger
    /// selv (Polly, 1 + 2 + 4 s), men så korte pauser hjelper ikke når Maven Central eller nettet på runneren er
    /// borte et halvt minutt. Dette ytre laget gir lengre pauser.
    /// </para>
    /// <para>
    /// Å kalle <c>Start()</c> på samme PgServer igjen er trygt etter en nedlastingsfeil. <c>Start()</c> lager
    /// instansmappa først etter at nedlastingen er ferdig, og velger nedlastingssteget så lenge mappa mangler
    /// (lest i PgServer.cs 4.0.0, ikke testet mot en ekte nettverksfeil).
    /// </para>
    /// </summary>
    public static async Task StartMedNyeForsokAsync(Action start, int maksAntallForsok = 3, TimeSpan? forstePause = null)
    {
        var pause = forstePause ?? TimeSpan.FromSeconds(10);
        for (var forsok = 1; ; forsok++)
        {
            try
            {
                await Task.Run(start);
                return;
            }
            catch (Exception ex) when (forsok < maksAntallForsok && ErNedlastingsEllerNettverksfeil(ex))
            {
                Console.Error.WriteLine(
                    $"[EmbeddedPostgresHjelper] Forsøk {forsok} av {maksAntallForsok} på å starte embedded Postgres feilet " +
                    $"med en nedlastings- eller nettverksfeil ({ex.GetBaseException().Message}). Prøver igjen om {pause.TotalSeconds:0} s.");
                await Task.Delay(pause);
                pause *= 2;
            }
        }
    }

    /// <summary>
    /// [Ny, CI-mellomlagring, 2026-12-08] Sann når feilen, eller en indre feil, er en nedlastings- eller
    /// nettverksfeil. PgServer 4.0.0 pakker alle feil fra nedlastingssteget inn i en vanlig
    /// <c>Exception("Failed to download PgBinary")</c> (PgServer.cs, <c>DownloadPgBinary</c>), så meldingen er det
    /// eneste som skiller den fra andre oppstartsfeil. <c>HttpRequestException</c> og <c>SocketException</c> fanges
    /// i tillegg, i tilfelle de kommer uten innpakningen.
    /// </summary>
    public static bool ErNedlastingsEllerNettverksfeil(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e.Message.StartsWith("Failed to download", StringComparison.Ordinal)) return true;
            if (e is HttpRequestException or SocketException) return true;
            if (e is AggregateException agg && agg.InnerExceptions.Any(ErNedlastingsEllerNettverksfeil)) return true;
        }
        return false;
    }

    public static async Task VentTilKlarAsync(string connString, int maksAntallForsok = 20, int forsinkelseMs = 250)
    {
        for (var forsok = 1; forsok <= maksAntallForsok; forsok++)
        {
            try
            {
                await using var conn = new NpgsqlConnection(connString);
                await conn.OpenAsync();
                return;
            }
            catch (PostgresException) when (forsok < maksAntallForsok)
            {
                await Task.Delay(forsinkelseMs);
            }
            catch (NpgsqlException) when (forsok < maksAntallForsok)
            {
                await Task.Delay(forsinkelseMs);
            }
        }
    }
}

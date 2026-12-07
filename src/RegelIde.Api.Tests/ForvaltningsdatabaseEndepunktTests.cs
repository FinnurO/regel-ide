using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-07] Oppslaget i Forvaltningsdatabasen, med et stubbet API (testene avhenger ikke av nettverket).
/// Spørsmålene: står eksakte treff først? Har hvert svar Sikts sitering og forbeholdet? Kommer endringshistorien med koder, datoer og relasjoner?
/// Brukes cachen (ett kall per sti)? Gir en feil hos Sikt 502 med meldingen, og caches den ikke? Gir en ukjent enhet 404?
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class ForvaltningsdatabaseEndepunktTests
{
    private readonly EmbeddedPostgresApiFixture _fixture;

    public ForvaltningsdatabaseEndepunktTests(EmbeddedPostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed class Stub : HttpMessageHandler
    {
        public readonly List<string> Kall = [];
        public bool Feil { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var sti = request.RequestUri!.PathAndQuery;
            Kall.Add(sti);
            if (Feil) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            var (status, body) = sti switch
            {
                _ when sti.StartsWith("/api/v1/enheter?q=") => (HttpStatusCode.OK, """
                    [ { "id": 2, "name": "Prøverådet i Nord", "established": "2001-01-01", "active": true },
                      { "id": 1, "name": "Prøverådet", "shortName": "PR", "established": "2016-04-01", "dissolved": "2026-03-01", "active": false } ]
                    """),
                "/api/v1/enheter/1" => (HttpStatusCode.OK, """
                    { "id": 1, "name": "Prøverådet", "affiliationTypeName": "Andre ordinære forvaltningsorgan", "parentName": "Prøvedepartementet",
                      "established": "2016-04-01", "establishmentType": "Nyopprettelse", "dissolved": "2026-03-01", "dissolutionType": "Nedlagt",
                      "active": false, "organizationNumbers": [916195613], "creationRelations": [], "dissolutionRelations": [] }
                    """),
                "/api/v1/enheter/1/endringshistorie" => (HttpStatusCode.OK, """
                    [ { "id": 11, "endringskode": 310, "endringskodeNavn": "Nedlagt", "tidspunkt": "2026-03-01", "bekreftetDato": true,
                        "dok": "Beslutning om nedleggelse.", "stortingetsaksnummer": [], "relasjoner": [] },
                      { "id": 10, "endringskode": 101, "endringskodeNavn": "Nyopprettelse", "tidspunkt": "2016-04-01", "bekreftetDato": true,
                        "langtNavn": "Prøverådet", "relasjoner": [ { "id": 5, "name": "Prøvedepartementet" } ] } ]
                    """),
                _ => (HttpStatusCode.NotFound, "{}"),
            };
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }

    private (HttpClient Klient, IDisposable Factory) Klient(Stub stub)
    {
        ForvaltningsdatabaseKlient.TomCache();
        ForvaltningsdatabaseKlient.Pause = TimeSpan.Zero;
        var f = _fixture.Factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
            s.AddHttpClient<ForvaltningsdatabaseKlient>().ConfigurePrimaryHttpMessageHandler(() => stub)));
        return (f.CreateClient(), f);
    }

    [Fact]
    public async Task Sok_og_enhet_har_sitering_forbehold_og_bruker_cachen()
    {
        var stub = new Stub();
        var (klient, factory) = Klient(stub);
        using var _ = factory;

        var sok = JsonDocument.Parse(await klient.GetStringAsync("/api/eksterne/forvaltningsdatabasen/sok?navn=Prøverådet")).RootElement;
        var forste = sok.GetProperty("data")[0];
        Assert.Equal((1, true), (forste.GetProperty("id").GetInt32(), forste.GetProperty("eksakt").GetBoolean()));
        Assert.StartsWith("Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet ", sok.GetProperty("sitering").GetString());
        Assert.Contains("aldri hjemmel", sok.GetProperty("forbehold").GetString());

        var enhet = JsonDocument.Parse(await klient.GetStringAsync("/api/eksterne/forvaltningsdatabasen/enheter/1")).RootElement;
        var data = enhet.GetProperty("data");
        Assert.Equal(916195613, data.GetProperty("organisasjonsnumre")[0].GetInt64());
        var hist = data.GetProperty("endringshistorie");
        Assert.Equal((101, 310), (hist[0].GetProperty("endringskode").GetInt32(), hist[1].GetProperty("endringskode").GetInt32()));
        Assert.Equal("Prøvedepartementet", hist[0].GetProperty("relasjoner")[0].GetProperty("navn").GetString());
        Assert.Equal("https://forvaltningsdatabasen.sikt.no/enheter/1", data.GetProperty("lenke").GetString());

        // Andre gang kommer alt fra cachen.
        var antall = stub.Kall.Count;
        var igjen = JsonDocument.Parse(await klient.GetStringAsync("/api/eksterne/forvaltningsdatabasen/enheter/1")).RootElement;
        Assert.True(igjen.GetProperty("fraCache").GetBoolean());
        Assert.Equal(antall, stub.Kall.Count);

        Assert.Equal(HttpStatusCode.NotFound, (await klient.GetAsync("/api/eksterne/forvaltningsdatabasen/enheter/99")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await klient.GetAsync("/api/eksterne/forvaltningsdatabasen/sok?navn=a")).StatusCode);
    }

    [Fact]
    public async Task Feil_hos_Sikt_gir_502_og_caches_ikke()
    {
        var stub = new Stub { Feil = true };
        var (klient, factory) = Klient(stub);
        using var _ = factory;

        var svar = await klient.GetAsync("/api/eksterne/forvaltningsdatabasen/sok?navn=Prøverådet");
        Assert.Equal(HttpStatusCode.BadGateway, svar.StatusCode);
        Assert.Contains("503", await svar.Content.ReadAsStringAsync());

        stub.Feil = false;
        Assert.Equal(HttpStatusCode.OK, (await klient.GetAsync("/api/eksterne/forvaltningsdatabasen/sok?navn=Prøverådet")).StatusCode);
    }
}

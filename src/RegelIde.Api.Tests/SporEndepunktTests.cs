using System.Net;
using System.Text.Json;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] Sporet i kjeden og presisjonsregisteret over HTTP. Spørsmålene: avvises et ukjent
/// spor (ingen gjettet verdi), og svarer registeret med målingen for skjemakoblingen og null for en regel som ikke er målt?
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class SporEndepunktTests
{
    private readonly HttpClient _client;

    public SporEndepunktTests(EmbeddedPostgresApiFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Ukjent_spor_gir_400()
    {
        var svar = await _client.GetAsync($"/api/kjeden/{Guid.NewGuid()}?spor=godkjent");
        Assert.Equal(HttpStatusCode.BadRequest, svar.StatusCode);
        Assert.Contains("kvalitetssikret", await svar.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("?spor=ki")]
    [InlineData("?spor=kvalitetssikret")]
    public async Task Gyldig_spor_naar_tjenesten(string sporet)
    {
        // Rettskilden finnes ikke: 404 fra tjenesten, ikke 400 fra sporet.
        var svar = await _client.GetAsync($"/api/kjeden/{Guid.NewGuid()}{sporet}");
        Assert.Equal(HttpStatusCode.NotFound, svar.StatusCode);
    }

    [Fact]
    public async Task Presisjonsregisteret_har_malingen_og_ikke_malt()
    {
        var svar = await _client.GetAsync("/api/presisjon");
        Assert.Equal(HttpStatusCode.OK, svar.StatusCode);
        using var dok = JsonDocument.Parse(await svar.Content.ReadAsStringAsync());
        var regler = dok.RootElement.GetProperty("regler").EnumerateArray().ToList();
        var skjema = regler.Single(r => r.GetProperty("id").GetString() == "skjemakobling").GetProperty("maling");
        Assert.Equal(42, skjema.GetProperty("riktige").GetInt32());
        Assert.Equal(46, skjema.GetProperty("n").GetInt32());
        var tjenestefasit = regler.Single(r => r.GetProperty("id").GetString() == "tjenestefasit");
        Assert.Equal(JsonValueKind.Null, tjenestefasit.GetProperty("maling").ValueKind);
    }
}

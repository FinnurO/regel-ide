using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 2, Johanns avgjørelse 2026-12-02] Mastertjenester er skrivebeskyttet i API-et: et skrivende kall på
/// /api/tjenester/{id}/… gir 409 når {id} er en master, unntatt godkjenningen. Masteren vises i GET /api/tjenester/mastere uten eier.
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class MastertjenesteEndepunktTests
{
    private readonly EmbeddedPostgresApiFixture _fixture;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonInnstillinger = new(JsonSerializerDefaults.Web);

    public MastertjenesteEndepunktTests(EmbeddedPostgresApiFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Master_er_skrivebeskyttet_unntatt_godkjenningen()
    {
        var id = Guid.NewGuid();
        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
            db.Tjenester.Add(new TjenesteEntitet
            {
                Id = id, Tittel = "Testmaster " + id, Status = "utkast", OpprettetAv = "test", Tjenestenivaa = Tjenestenivaer.Master,
                GjelderForvaltningsniva = "kommune", Godkjenning = "faglig_vurdert", Kanaler = [], Sprak = [],
            });
            await db.SaveChangesAsync();
        }
        var bruker = (await _client.GetFromJsonAsync<List<BrukerDto>>("/api/brukere", JsonInnstillinger))!.First();
        _client.DefaultRequestHeaders.Remove("X-Bruker-Id");
        _client.DefaultRequestHeaders.Add("X-Bruker-Id", bruker.Id.ToString());

        var status = await _client.PostAsJsonAsync($"/api/tjenester/{id}/status", new { status = "validert" });
        Assert.Equal(HttpStatusCode.Conflict, status.StatusCode);
        var hendelse = await _client.PostAsJsonAsync($"/api/tjenester/{id}/hendelser", new { hendelseId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Conflict, hendelse.StatusCode);

        var godkjenn = await _client.PostAsJsonAsync($"/api/tjenester/{id}/godkjenning", new { godkjenning = "godkjent" });
        Assert.Equal(HttpStatusCode.OK, godkjenn.StatusCode);

        var mastere = await _client.GetFromJsonAsync<List<TjenesteDto>>("/api/tjenester/mastere?forvaltningsniva=kommune", JsonInnstillinger);
        var master = Assert.Single(mastere!, t => t.Id == id);
        Assert.Null(master.VirksomhetId);
        Assert.Equal(("master", "godkjent"), (master.Tjenestenivaa, master.Godkjenning));
    }
}

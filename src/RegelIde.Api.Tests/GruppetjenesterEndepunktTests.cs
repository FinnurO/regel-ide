using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, byggesaken 2026-12-25, docs/42] Endepunktene for mastertjenestene til fylkeskommunene og statsforvalterne: tjenesten er registrert (DI),
/// tørrkjøringen leser de ekte fasitfilene og svarer 200 uten å skrive, og et ukjent nivå gir 400.
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class GruppetjenesterEndepunktTests(EmbeddedPostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Torrkjoringen_svarer_for_begge_gruppene_og_ukjent_niva_gir_400()
    {
        var client = fixture.Factory.CreateClient();
        var bruker = (await client.GetFromJsonAsync<List<BrukerDto>>("/api/brukere", Json))!.First();
        client.DefaultRequestHeaders.Add("X-Bruker-Id", bruker.Id.ToString());

        foreach (var niva in new[] { "fylkeskommune", "statsforvalter" })
        {
            var svar = await client.PostAsync($"/api/gruppetjenester/{niva}/mastere", null);
            Assert.Equal(HttpStatusCode.OK, svar.StatusCode);
            var r = await svar.Content.ReadFromJsonAsync<GruppemasterRapport>(Json);
            Assert.Equal(niva, r!.Gruppe);
            Assert.False(r.Mastere.Skrevet);
            Assert.True(r.Mastere.Opprettet + r.Mastere.Oppdatert + r.Mastere.Uendret > 50);
            var inst = await client.PostAsync($"/api/gruppetjenester/{niva}/instanser", null);
            Assert.Equal(HttpStatusCode.OK, inst.StatusCode);
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/gruppetjenester/kommune/mastere", null)).StatusCode);
    }
}

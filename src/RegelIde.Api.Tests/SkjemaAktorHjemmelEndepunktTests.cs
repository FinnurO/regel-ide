using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>[Ny, oppdraget 2026-12-23, docs/40] <c>POST /api/skjema/aktor-hjemmel</c>: tjenesten er registrert, ukjent kilde gir 400, og en
/// tørrkjøring skriver ingenting. Ingen KI-kall (uten <c>kiKall=true</c> brukes bare lagrede svar).</summary>
[Collection(ApiTestCollection.Navn)]
public class SkjemaAktorHjemmelEndepunktTests(EmbeddedPostgresApiFixture fixture)
{
    private async Task<HttpClient> KlientAsync()
    {
        var klient = fixture.Factory.CreateClient();
        using var brukere = JsonDocument.Parse(await klient.GetStringAsync("/api/brukere"));
        klient.DefaultRequestHeaders.Add("X-Bruker-Id", brukere.RootElement[0].GetProperty("id").GetString());
        return klient;
    }

    [Fact]
    public async Task Ukjent_kilde_gir_400()
    {
        var svar = await (await KlientAsync()).PostAsync("/api/skjema/aktor-hjemmel?kilde=finnes_ikke", content: null);
        Assert.Equal(HttpStatusCode.BadRequest, svar.StatusCode);
        Assert.Contains("Ukjent kilde", await svar.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Torrkjoring_svarer_med_rapport_og_skriver_ingenting()
    {
        var svar = await (await KlientAsync()).PostAsync("/api/skjema/aktor-hjemmel?kilde=statsforvalter_tjeneste&utenResultater=true", content: null);
        Assert.True(svar.StatusCode == HttpStatusCode.OK, await svar.Content.ReadAsStringAsync());
        using var json = JsonDocument.Parse(await svar.Content.ReadAsStringAsync());
        Assert.Equal("statsforvalter_tjeneste", json.RootElement.GetProperty("kilde").GetString());
        using var scope = fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
        Assert.Equal(0, await db.Skjemakoblinger.CountAsync());
    }
}

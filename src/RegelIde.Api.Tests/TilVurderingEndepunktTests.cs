using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, issue #517 «Til vurdering»] Endepunktet mot hele API-et: svarer det uten innlogging, uten å skrive, og med de samme tallene som køene
/// (aktørkøen og forslagskøen) gir (AK 1)?
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class TilVurderingEndepunktTests(EmbeddedPostgresApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Tallene_er_de_samme_som_koene_gir_og_kallet_skriver_ingenting()
    {
        await using var db = fixture.NyDbContext();
        var forBegreper = await db.Begreper.CountAsync();
        var forKanter = await db.Strukturkanter.IgnoreQueryFilters().CountAsync();

        var tv = await _client.GetFromJsonAsync<TilVurdering>("/api/til-vurdering", Json);
        Assert.NotNull(tv);

        var fordeling = await _client.GetFromJsonAsync<AktorkoFordeling>("/api/aktorko/fordeling", Json);
        Assert.Equal(fordeling!.AntallNavn, tv.Aktorko.AntallNavn);
        Assert.Equal(tv.Aktorko.AntallNavn, tv.Aktorko.PerHandling.Values.Sum());
        Assert.Equal(tv.Aktorko.PerHandling.GetValueOrDefault(Forhandshandling.Godkjenn), tv.Aktorko.Klare + tv.Aktorko.TrengerSted);

        var perHjemmel = await _client.GetFromJsonAsync<List<JsonElement>>("/api/strukturkanter/forslag-per-hjemmel", Json);
        Assert.True(tv.ForslagskoTotalt >= perHjemmel!.Sum(g => g.GetProperty("antall").GetInt32()));
        Assert.Equal(await db.Strukturkanter.CountAsync(k => Strukturkanter.Ventende.Contains(k.Status)), tv.ForslagskoTotalt);

        Assert.Equal((forBegreper, forKanter), (await db.Begreper.CountAsync(), await db.Strukturkanter.IgnoreQueryFilters().CountAsync()));
    }

    /// <summary>[Ny, nedlagte aktører, Johanns avgjørelse 2026-12-03] Svaret bærer livsløpet per aktør med de feltnavnene frontenden leser
    /// (<c>livsstatus</c>, <c>aktiv</c>, <c>gyldigFra</c>, <c>gyldigTil</c>, datoene som ÅÅÅÅ-MM-DD), og verdiene er aktørens egne.</summary>
    [Fact]
    public async Task Aktorene_har_livslopet_med_feltnavnene_frontenden_leser()
    {
        await using var db = fixture.NyDbContext();
        var oppsett = new NedlagtOppsett(db);
        var (aktor, navneform) = await oppsett.NedlagtAktorMedFunnAsync();

        var svar = await _client.GetFromJsonAsync<JsonElement>("/api/til-vurdering", Json);
        var rad = svar.GetProperty("departementer").GetProperty("aktorer").EnumerateArray()
            .Single(a => a.GetProperty("virksomhetId").GetGuid() == aktor.Id);
        Assert.Equal("nedlagt", rad.GetProperty("livsstatus").GetString());
        Assert.False(rad.GetProperty("aktiv").GetBoolean());
        Assert.Equal("2002-01-01", rad.GetProperty("gyldigFra").GetString());
        Assert.Equal("2004-09-30", rad.GetProperty("gyldigTil").GetString());
        Assert.Equal(navneform.Id, rad.GetProperty("navneformer")[0].GetProperty("begrepId").GetGuid());
    }

    /// <summary>En nedlagt aktør med en gjeldende navneform (forslag) og et oppdaget funn om utgått aktør som peker på den.</summary>
    private sealed class NedlagtOppsett(RegelIdeDbContext db)
    {
        public async Task<(Virksomhet Aktor, BegrepEntitet Navneform)> NedlagtAktorMedFunnAsync()
        {
            var term = "Testsosial" + Guid.NewGuid().ToString("N")[..8] + "departementet";
            var v = new Virksomhet
            {
                Id = Guid.NewGuid(), Navn = term, Livsstatus = "nedlagt", Aktiv = false,
                GyldigFra = new DateOnly(2002, 1, 1), GyldigTil = new DateOnly(2004, 9, 30),
            };
            db.Virksomheter.Add(v);
            var b = new BegrepEntitet
            {
                Id = Guid.NewGuid(), Begrepskategori = "virksomhet", VirksomhetReferanseId = v.Id, Navneformgrunn = "gjeldende", Term = term,
                Status = "publisert", OpprettetAv = "test", Godkjenning = Strukturkanter.MaskineltForeslatt,
            };
            db.Begreper.Add(b);
            await db.SaveChangesAsync();
            await new FunnTjeneste(db).OpprettAsync(new NyttFunn(Funn.UtgattAktor, "nedlagt_aktor", $"Nedlagt {Guid.NewGuid():N}", "Test.", "test",
                Koblinger: [new NyKobling(Funn.Navneform, b.Term, BegrepId: b.Id)]), "test");
            return (v, b);
        }
    }
}

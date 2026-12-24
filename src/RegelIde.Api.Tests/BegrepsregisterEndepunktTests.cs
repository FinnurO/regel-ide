using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, begrepsregisteret på nettsiden 2026-12-24] <c>GET /api/begreper/register</c> og <c>/register/tagget-i</c> over HTTP: ruting,
/// serialisering og <c>?eier=</c>. Reglene for hva som er med, testes i <c>RegelIde.Data.Tests/BegrepsregisterLeseTjenesteTests</c>.
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class BegrepsregisterEndepunktTests(EmbeddedPostgresApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Ugyldig_eier_gir_400()
    {
        var svar = await _client.GetAsync("/api/begreper/register?eier=ikke-en-id");
        Assert.Equal(HttpStatusCode.BadRequest, svar.StatusCode);
    }

    [Fact]
    public async Task Registeret_gir_utkastet_med_status_eier_hjemmel_tagger_og_merke()
    {
        var dep = new Virksomhet { Id = Guid.NewGuid(), Navn = "Endepunktdepartementet " + Guid.NewGuid() };
        var kilde = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), Doctype = "doc", Kildetype = "Forskrift", Status = "Gjeldende", Importrolle = "referanse",
            Tittel = "Forskrift om endepunktbegreper", Eli = "https://lovdata.no/eli/forskrift/test/" + Guid.NewGuid().ToString("N") + "/nor",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        var begrep = new BegrepEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = dep.Id, Term = "endepunktbegrep", Definisjon = "et begrep i en test",
            LovreferanseEid = kilde.Eli + "/§1/ledd-1/punkt-1", LovkildeId = kilde.Id, Begrepstype = "faktabegrep", Status = "utkast",
            Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = "forekomst:M1", Kunnskapsstatus = "tekstfunn",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        await using (var db = fixture.NyDbContext())
        {
            db.Virksomheter.Add(dep);
            db.Rettskilder.Add(kilde);
            db.Begreper.Add(begrep);
            db.TekstTagger.Add(new TekstTaggEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = dep.Id, RettskildeId = kilde.Id, NodeEid = begrep.LovreferanseEid, StartOffset = 0,
                EndOffset = 14, QuotePrefix = "", QuoteExact = "endepunktbegrep", QuoteSuffix = "", NodeTekstHash = "x", Kind = "begrep",
                RefId = begrep.Id, OpprettetAv = "test", Kilde = TaggKilder.Forekomst, KildeDetalj = "forekomst:test",
            });
            await db.SaveChangesAsync();
        }

        var rader = await _client.GetFromJsonAsync<JsonElement>($"/api/begreper/register?eier={dep.Id}", Json);
        var rad = Assert.Single(rader.EnumerateArray());
        Assert.Equal("endepunktbegrep", rad.GetProperty("begrep").GetProperty("term").GetString());
        Assert.Equal("utkast", rad.GetProperty("begrep").GetProperty("status").GetString());
        Assert.Equal("forekomst:M1", rad.GetProperty("begrep").GetProperty("oppdagelsesKilde").GetString());
        Assert.Equal(begrep.LovreferanseEid, rad.GetProperty("begrep").GetProperty("lovreferanseEid").GetString());
        Assert.Equal("maskinelt_foreslatt", rad.GetProperty("visningsstatus").GetString());
        Assert.Equal(dep.Navn, rad.GetProperty("eier").GetProperty("navn").GetString());
        Assert.Equal(1, rad.GetProperty("antallTagger").GetInt32());
        Assert.Equal("begrepsregister-forekomst-m1", rad.GetProperty("merke").GetProperty("regel").GetProperty("id").GetString());

        var taggetI = await _client.GetFromJsonAsync<JsonElement>($"/api/begreper/register/tagget-i?eier={dep.Id}", Json);
        var forekomst = Assert.Single(taggetI.EnumerateArray());
        var rettskilde = Assert.Single(forekomst.GetProperty("rettskilder").EnumerateArray());
        Assert.Equal(kilde.Eli, rettskilde.GetProperty("rettskilde").GetProperty("eli").GetString());
        Assert.Equal(begrep.LovreferanseEid, Assert.Single(rettskilde.GetProperty("noder").EnumerateArray()).GetProperty("eid").GetString());
    }
}

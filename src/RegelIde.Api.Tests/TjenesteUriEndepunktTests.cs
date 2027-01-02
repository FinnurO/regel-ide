using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RegelIde.Data;

namespace RegelIde.Api.Tests;

/// <summary>
/// [Ny, URI-en i appen 2027-01-02, docs/43 §7] API-et gir den stabile URI-en fra registeret (<see cref="TjenesteUriRegister"/>) på en master:
/// i <c>GET /api/tjenester/{id}</c>, i lista over mastere og på raden i kommunens (gruppens) tjenester. En instans har ingen egen URI; visningen
/// henter masterens. En flyttet master har status, grunn og mottaker. En master uten post i registeret har ingen URI (ingen gjettet URI).
/// </summary>
[Collection(ApiTestCollection.Navn)]
public class TjenesteUriEndepunktTests(EmbeddedPostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private const string Monster = "https://finnuro.github.io/regel-ide/id/tjeneste/";
    private const string Sf = "fasit:tjenester/statsforvalter-mastere.json:";

    private static TjenesteEntitet Master(string kilde, string entitetsstatus = "gjeldende") => new()
    {
        Id = Guid.NewGuid(), Tittel = "URI-test " + kilde, Status = "utkast", OpprettetAv = "test", Tjenestenivaa = Tjenestenivaer.Master,
        GjelderForvaltningsniva = "statsforvalter", Godkjenning = "maskinelt_foreslatt", OppdagelsesKilde = kilde, Entitetsstatus = entitetsstatus,
        Kanaler = [], Sprak = [],
    };

    [Fact]
    public async Task Masteren_har_uri_med_status_og_instansen_har_ingen_egen()
    {
        var gjeldende = Master(Sf + "sf:separasjon");
        var flyttet = Master(Sf + "sf-t:landbrukstilskudd", "historisk");
        var utenUri = Master("fasit:tjenester/barnehageloven.json:t02-uri-test");
        var embete = new Virksomhet { Id = Guid.NewGuid(), Navn = "URI-test embete " + Guid.NewGuid(), Forvaltningsniva = "statsforvalter" };
        var instans = new TjenesteEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = embete.Id, Tittel = "Separasjon hos embetet", Status = "utkast", OpprettetAv = "test",
            Tjenestenivaa = Tjenestenivaer.Instans, MasterTjenesteId = gjeldende.Id, OppdagelsesKilde = "statsforvalter-mastere:instans:uri-test",
            Kanaler = [], Sprak = [],
        };
        using (var scope = fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
            db.Virksomheter.Add(embete);
            db.Tjenester.AddRange(gjeldende, flyttet, utenUri);
            await db.SaveChangesAsync();
            db.Tjenester.Add(instans);
            await db.SaveChangesAsync();
        }
        try
        {
            var client = fixture.Factory.CreateClient();
            var bruker = (await client.GetFromJsonAsync<List<BrukerDto>>("/api/brukere", Json))!.First();
            client.DefaultRequestHeaders.Add("X-Bruker-Id", bruker.Id.ToString());

            var m = await client.GetFromJsonAsync<TjenesteDto>($"/api/tjenester/{gjeldende.Id}", Json);
            Assert.Equal(Monster + "sf-separasjon", m!.StabilUri!.Uri);
            Assert.Equal(("sf-separasjon", "sf:separasjon", "gjeldende"), (m.StabilUri.Nokkel, m.StabilUri.FasitId, m.StabilUri.Status));
            Assert.Equal(Monster + "sf-separasjon.jsonld", m.StabilUri.Jsonld);

            // En flyttet master er historisk i basen, så GET /api/tjenester/{id} finner den ikke; /uri gjør det, med status, grunn og mottaker.
            var f = await client.GetFromJsonAsync<TjenesteUriSvarDto>($"/api/tjenester/{flyttet.Id}/uri", Json);
            Assert.Equal("flyttet", f!.StabilUri!.Status);
            Assert.Equal(Monster + "lb-avlosning", f.StabilUri.FlyttetTil!.Uri);
            Assert.False(string.IsNullOrWhiteSpace(f.StabilUri.Merknad));
            Assert.Null(f.Felles);

            Assert.Null((await client.GetFromJsonAsync<TjenesteDto>($"/api/tjenester/{utenUri.Id}", Json))!.StabilUri);
            Assert.Null((await client.GetFromJsonAsync<TjenesteUriSvarDto>($"/api/tjenester/{utenUri.Id}/uri", Json))!.StabilUri);
            var i = await client.GetFromJsonAsync<TjenesteDto>($"/api/tjenester/{instans.Id}", Json);
            Assert.Null(i!.StabilUri);
            Assert.Equal(gjeldende.Id, i.MasterTjenesteId);

            // Instansen: ingen egen URI, masterens som «Felles tjeneste».
            var iu = await client.GetFromJsonAsync<TjenesteUriSvarDto>($"/api/tjenester/{instans.Id}/uri", Json);
            Assert.Null(iu!.StabilUri);
            Assert.Equal((gjeldende.Id, "gjeldende"), (iu.Felles!.MasterId, iu.Felles.Entitetsstatus));
            Assert.Equal(Monster + "sf-separasjon", iu.Felles.StabilUri!.Uri);
            Assert.Equal(System.Net.HttpStatusCode.NotFound, (await client.GetAsync($"/api/tjenester/{Guid.NewGuid()}/uri")).StatusCode);

            var mastere = await client.GetFromJsonAsync<List<TjenesteDto>>("/api/tjenester/mastere?forvaltningsniva=statsforvalter", Json);
            Assert.Equal(Monster + "sf-separasjon", Assert.Single(mastere!, t => t.Id == gjeldende.Id).StabilUri!.Uri);

            // Lista: instansen har masterens URI som FellesUri, også en instans av en flyttet (historisk) master.
            var instansAvFlyttet = new TjenesteEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = embete.Id, Tittel = "Landbrukstilskudd hos embetet", Status = "utkast", OpprettetAv = "test",
                Tjenestenivaa = Tjenestenivaer.Instans, MasterTjenesteId = flyttet.Id, OppdagelsesKilde = "statsforvalter-mastere:instans:uri-test-2",
                Kanaler = [], Sprak = [],
            };
            using (var scope = fixture.Factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
                db.Tjenester.Add(instansAvFlyttet);
                await db.SaveChangesAsync();
            }
            var alle = await client.GetFromJsonAsync<List<TjenesteDto>>("/api/tjenester", Json);
            Assert.Equal(Monster + "sf-separasjon", Assert.Single(alle!, t => t.Id == instans.Id).FellesUri!.Uri);
            Assert.Equal("flyttet", Assert.Single(alle!, t => t.Id == instansAvFlyttet.Id).FellesUri!.Status);
            Assert.Null(Assert.Single(alle!, t => t.Id == gjeldende.Id).FellesUri);

            // Raden i embetets tjenester har masterens URI.
            var k = await client.GetFromJsonAsync<KommunensTjenester>($"/api/kommunetjenester/kommuner/{embete.Id}", Json);
            var rad = Assert.Single(k!.Tjenester, t => t.MasterId == gjeldende.Id);
            Assert.Equal(instans.Id, rad.TjenesteId);
            Assert.Equal(Monster + "sf-separasjon", rad.StabilUri!.Uri);
        }
        finally
        {
            // [ENDRET, CI på #631] Ryddes alltid: fiksturen deles av hele samlingen, og VirksomhetEndepunktTests teller virksomhetene med
            // forvaltningsnivå statsforvalter. Testen skal ikke etterlate data, heller ikke når en påstand feiler.
            using var scope = fixture.Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
            await db.Tjenester.Where(t => t.VirksomhetId == embete.Id).ExecuteDeleteAsync();
            var masterIder = new[] { gjeldende.Id, flyttet.Id, utenUri.Id };
            await db.Tjenester.Where(t => masterIder.Contains(t.Id)).ExecuteDeleteAsync();
            await db.Virksomheter.Where(v => v.Id == embete.Id).ExecuteDeleteAsync();
        }
    }
}

using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] Skrivingen for aktive statlige virksomheter fra Forvaltningsdatabasen, med oppdiktede enheter, et
/// falskt Sikt og et falskt Enhetsregister mot den delte testbasen. Spørsmålene: skriver tørrkjøringen ingenting? Blir en enhet med orgnr hos oss
/// bare koblet (a), og blir en ny enhet en aktør med registernavnet, en navneform, R administrativt_underordnet og koblingen, alt som maskinelle
/// forslag (b)? Blir et regionledd ikke skrevet? Gjør en ny kjøring ingenting?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class ForvaltningsdatabaseStatligeTjenesteTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public ForvaltningsdatabaseStatligeTjenesteTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed class FalskHandler(Func<Uri, (HttpStatusCode, string)> svar) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (kode, json) = svar(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(kode) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }

    [Fact]
    public async Task Torrkjoring_skriving_og_ny_kjoring()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var s = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        var idA = Random.Shared.Next(900_000, 999_999);
        int idB = idA + 1, idRegion = idA + 2;
        var depNavn = $"Prøvedepartementet {s}";
        var dep = new Virksomhet { Id = Guid.NewGuid(), Navn = depNavn.ToUpperInvariant(), Organisasjonsnummer = "7" + s };
        var kjent = new Virksomhet { Id = Guid.NewGuid(), Navn = $"KJENTTILSYNET {s}", Organisasjonsnummer = "1" + s };
        db.Virksomheter.AddRange(dep, kjent);
        await db.SaveChangesAsync();

        object Rad(int id, string navn, string g, string orgnr) => new
        {
            idnum = id, verdier = new Dictionary<string, string?> { ["1"] = navn, ["2"] = null, ["3"] = "20", ["4"] = g, ["7"] = "1000", ["8"] = depNavn, ["41"] = orgnr },
        };
        var tabell = JsonSerializer.Serialize(new
        {
            dato = "2026-12-08", antall = 3,
            rader = new[] { Rad(idA, $"Kjenttilsynet {s}", "0", "1" + s), Rad(idB, $"Nyttilsynet {s}", "0", "2" + s), Rad(idRegion, $"Nyttilsynet region {s}", "21", "3" + s) },
        });
        var brreg = JsonSerializer.Serialize(new
        {
            organisasjonsnummer = "2" + s, navn = $"NYTTILSYNET {s}", organisasjonsform = new { kode = "ORGL", beskrivelse = "Organisasjonsledd" },
            institusjonellSektorkode = new { kode = "6100", beskrivelse = "Statsforvaltningen" },
        });
        var handler = new FalskHandler(u => u.Host switch
        {
            "forvaltningsdatabasen-api.sikt.no" when u.AbsolutePath == "/api/v1/tabell" => (HttpStatusCode.OK, tabell),
            "data.brreg.no" when u.AbsolutePath.EndsWith("/enheter/2" + s, StringComparison.Ordinal) => (HttpStatusCode.OK, brreg),
            _ => (HttpStatusCode.NotFound, "{}"),
        });
        ForvaltningsdatabaseKlient.TomCache();
        ForvaltningsdatabaseKlient.Pause = TimeSpan.Zero;
        var tjeneste = new ForvaltningsdatabaseStatligeTjeneste(db, new ForvaltningsdatabaseKlient(new HttpClient(handler)),
            new BrregKlient(new HttpClient(handler)), new StrukturkantTjeneste(db));
        var ider = new[] { idA, idB, idRegion }.Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToList();

        var torr = await tjeneste.KjorAsync(skriv: false, "test", new DateOnly(2026, 12, 8));
        Assert.False(torr.Skrevet);
        Assert.Equal(("a", "A1"), (torr.Avstemming.Single(r => r.FdbId == idA).Utfall, torr.Avstemming.Single(r => r.FdbId == idA).Regel));
        Assert.Equal(("b", "B1"), (torr.Avstemming.Single(r => r.FdbId == idB).Utfall, torr.Avstemming.Single(r => r.FdbId == idB).Regel));
        Assert.DoesNotContain(torr.Avstemming, r => r.FdbId == idRegion);
        Assert.NotEmpty(torr.Skrivinger);
        Assert.False(await db.VirksomhetEksterneReferanser.AnyAsync(x => ider.Contains(x.EksternId)));
        Assert.False(await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == "2" + s));

        var forste = await tjeneste.KjorAsync(skriv: true, "test", new DateOnly(2026, 12, 8));
        Assert.True(forste.Skrevet);
        Assert.Empty(forste.IkkeGjort);
        var koblinger = await db.VirksomhetEksterneReferanser.AsNoTracking().Where(x => ider.Contains(x.EksternId)).ToListAsync();
        Assert.Equal(2, koblinger.Count);
        Assert.All(koblinger, k => Assert.Equal((Strukturkanter.MaskineltForeslatt, ForvaltningsdatabaseStatligeTjeneste.OppdagelsesKilde), (k.Godkjenning, k.OppdagelsesKilde)));
        Assert.All(koblinger, k => Assert.Contains("Forvaltningsdatabasen", k.Sitering, StringComparison.Ordinal));
        Assert.Equal((kjent.Id, "orgnr"), koblinger.Where(k => k.EksternId == ider[0]).Select(k => (k.VirksomhetId, k.Koblingsregel)).Single());

        var ny = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Organisasjonsnummer == "2" + s);
        Assert.Equal(($"NYTTILSYNET {s}", Strukturkanter.MaskineltForeslatt, ForvaltningsdatabaseStatligeTjeneste.OppdagelsesKilde, (string?)null), (ny.Navn, ny.Godkjenning, ny.OppdagelsesKilde, ny.Forvaltningsniva));
        Assert.Equal((ny.Id, "ny"), koblinger.Where(k => k.EksternId == ider[1]).Select(k => (k.VirksomhetId, k.Koblingsregel)).Single());
        var nf = await db.Begreper.AsNoTracking().SingleAsync(b => b.VirksomhetReferanseId == ny.Id);
        Assert.Equal(($"Nyttilsynet {s}", "gjeldende", Strukturkanter.EksterntDokumentert, Strukturkanter.MaskineltForeslatt),
            (nf.Term, nf.Navneformgrunn, nf.Kunnskapsstatus, nf.Godkjenning));
        var kant = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == ny.Id);
        Assert.Equal((dep.Id, Strukturkanter.MaskineltForeslatt, Strukturkanter.EksterntDokumentert), (kant.TilVirksomhetId!.Value, kant.Status, kant.Kunnskapsstatus));

        var andre = await tjeneste.KjorAsync(skriv: true, "test", new DateOnly(2026, 12, 8));
        Assert.Empty(andre.Skrivinger);
        Assert.Equal(("a", "A1"), (andre.Avstemming.Single(r => r.FdbId == idB).Utfall, andre.Avstemming.Single(r => r.FdbId == idB).Regel));
        Assert.Equal(2, await db.VirksomhetEksterneReferanser.CountAsync(x => ider.Contains(x.EksternId)));
        Assert.Equal(1, await db.Virksomheter.CountAsync(v => v.Organisasjonsnummer == "2" + s));
        ForvaltningsdatabaseKlient.Pause = TimeSpan.FromMilliseconds(300);
    }
}

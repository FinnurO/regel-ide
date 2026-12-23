using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, sameloven kap. 3, 2026-12-23] Kantfil-importen. Spørsmålene: skriver tørrkjøringen ingenting? Får skrivingen klassen, kantene,
/// statusen og oppdagelseskilden fra fila? Gir andre kjøring 0 nye? Stopper et sitat som ikke står i hjemmelen hele kjøringen? Gir en endret rad
/// en melding i stedet for en ny kant? Og er kantfila for sameloven kap. 3 velformet (alias, noder, felt)?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class KantfilImportTests(EmbeddedPostgresFixture fixture)
{
    private sealed record Oppsett(RegelIdeDbContext Db, string Eli, Guid KommuneId, Guid KlasseId, string S);

    private async Task<Oppsett> OppsettAsync()
    {
        var db = fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var s = Guid.NewGuid().ToString("N")[..8];
        var eli = $"https://lovdata.no/eli/lov/2099/01/01/{s}/nor";
        var rk = Guid.NewGuid();
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = rk, Doctype = "lov", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "referanse", Tittel = $"Testloven {s}",
            Eli = eli, OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        foreach (var (eid, tekst) in new[]
                 {
                     ($"{eli}/kapittel-3/paragraf-3-1/ledd-1", "Med offentlig organ menes ethvert organ for stat og kommune i testområdet."),
                     ($"{eli}/kapittel-3/paragraf-3-10/ledd-1", "Offentlige organer skal sørge for et samisk språktilbud til barn."),
                 })
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = rk, Eid = eid, KildeId = eid, NodeType = "ledd", Tekst = tekst, Sorteringsrekkefolge = 0,
            });
        }
        var kommune = new Virksomhet { Id = Guid.NewGuid(), Navn = $"TESTDAL {s} KOMMUNE", Organisasjonsnummer = $"9{s}" };
        db.Virksomheter.Add(kommune);
        var klasse = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Term = $"testkommuner {s}", Begrepskategori = Nodetyper.Klasse, Status = "publisert", OpprettetAv = "test",
        };
        db.Begreper.Add(klasse);
        await db.SaveChangesAsync();
        return new Oppsett(db, eli, kommune.Id, klasse.Id, s);
    }

    private static JsonElement Fil(Oppsett o, string sitat = "skal sørge for et samisk språktilbud", string objekt = "samisk språktilbud til barn") =>
        JsonDocument.Parse(JsonSerializer.Serialize(new
        {
            id = $"test-{o.S}",
            status = "maskinelt_foreslatt",
            rettskilder = new Dictionary<string, string> { ["tl"] = o.Eli },
            noder = new Dictionary<string, object>
            {
                ["kommune"] = new { virksomhet = o.KommuneId.ToString(), navn = $"TESTDAL {o.S} KOMMUNE" },
                ["kat"] = new { begrep = o.KlasseId.ToString(), term = $"testkommuner {o.S}" },
                ["oo"] = new { ny_klasse = new { term = $"offentlig organ i testområdet {o.S}", hjemmel = "tl:kapittel-3/paragraf-3-1/ledd-1", definisjon = "Organ for stat og kommune i testområdet." } },
            },
            kanter = new object[]
            {
                new { id = "m01", kategori = "M", type = "medlem_av", fra = "kat", til = "oo", hjemmel = "tl:kapittel-3/paragraf-3-1/ledd-1",
                      sitat = "ethvert organ for stat og kommune", kunnskapsstatus = "fortolkning", tolkningsargumenter = new[] { "ordlyd" },
                      begrunnelse = "Kommunens organer har kommunen som tjenestekrets." },
                new { id = "k01", kategori = "F", type = "sorge_for", fra = "oo", hjemmel = "tl:kapittel-3/paragraf-3-10/ledd-1", objekt, modalitet = "skal",
                      sitat, kunnskapsstatus = "normalisering", begrunnelse = "«skal sørge for»." },
            },
        })).RootElement;

    [Fact]
    public async Task Torrkjoring_skriver_ingenting_skriving_gir_klasse_og_kanter_og_andre_kjoring_gir_0()
    {
        var o = await OppsettAsync();
        await using var db = o.Db;
        var tjeneste = new KantfilImportTjeneste(db, new StrukturkantTjeneste(db));
        var kilde = $"fasit:test-{o.S}:";

        var torr = await tjeneste.KjorAsync(Fil(o), false, "test");
        Assert.False(torr.Skrevet);
        Assert.Equal(1, torr.Tall["klasser_nye"]);
        Assert.Equal(2, torr.Tall["kanter_nye"]);
        Assert.False(await db.Strukturkanter.AnyAsync(k => k.OppdagelsesKilde.StartsWith(kilde)));
        Assert.False(await db.Begreper.AnyAsync(b => b.OppdagelsesKilde == kilde + "oo"));

        var skrevet = await tjeneste.KjorAsync(Fil(o), true, "test");
        Assert.True(skrevet.Skrevet);
        Assert.Equal(2, skrevet.Tall["kanter_nye"]);
        var klasse = await db.Begreper.SingleAsync(b => b.OppdagelsesKilde == kilde + "oo");
        Assert.Equal(Nodetyper.Klasse, klasse.Begrepskategori);
        Assert.Equal(Strukturkanter.MaskineltForeslatt, klasse.Godkjenning);
        Assert.EndsWith("paragraf-3-1/ledd-1", klasse.LovreferanseEid);
        var f = await db.Strukturkanter.SingleAsync(k => k.OppdagelsesKilde == kilde + "k01");
        Assert.Equal((Strukturkanter.MaskineltForeslatt, "sorge_for", "skal", klasse.Id), (f.Status, f.Typekode, f.Modalitet, f.FraBegrepId!.Value));
        Assert.EndsWith("paragraf-3-10/ledd-1", f.HjemmelEid);
        Assert.Contains("Sitat:", f.Kommentar);
        Assert.True(await db.Proveniens.AnyAsync(p => p.EntitetId == f.Id));

        var andre = await tjeneste.KjorAsync(Fil(o), true, "test");
        Assert.Equal(0, andre.Tall["kanter_nye"]);
        Assert.Equal(0, andre.Tall["klasser_nye"]);
        Assert.Equal(2, andre.Tall["kanter_finnes"]);

        var endret = await tjeneste.KjorAsync(Fil(o, objekt: "et annet tilbud"), true, "test");
        Assert.Equal(0, endret.Tall["kanter_nye"]);
        Assert.Single(endret.IkkeGjort);
        Assert.Equal(1, await db.Strukturkanter.CountAsync(k => k.OppdagelsesKilde == kilde + "k01"));
    }

    [Fact]
    public async Task Et_sitat_som_ikke_star_i_hjemmelen_stopper_hele_kjoringen()
    {
        var o = await OppsettAsync();
        await using var db = o.Db;
        var tjeneste = new KantfilImportTjeneste(db, new StrukturkantTjeneste(db));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => tjeneste.KjorAsync(Fil(o, sitat: "kan sørge for"), true, "test"));
        Assert.Contains("k01", ex.Message);
        Assert.False(await db.Strukturkanter.AnyAsync(k => k.OppdagelsesKilde.StartsWith($"fasit:test-{o.S}:")));
        Assert.False(await db.Begreper.AnyAsync(b => b.OppdagelsesKilde == $"fasit:test-{o.S}:oo"));
    }

    [Fact]
    public void Kantfila_for_sameloven_kap3_er_velformet()
    {
        var sti = Path.Combine(Repo(), "data", "fasit", "strukturmodell", "sameloven-kap3", KantfilImportTjeneste.Filnavn);
        using var dok = JsonDocument.Parse(File.ReadAllText(sti));
        var rot = dok.RootElement;
        Assert.Equal("sameloven-kap3", rot.GetProperty("id").GetString());
        var alias = rot.GetProperty("rettskilder").EnumerateObject().Select(p => p.Name).ToHashSet();
        var noder = rot.GetProperty("noder").EnumerateObject().Select(p => p.Name).ToHashSet();
        var ider = new HashSet<string>();
        foreach (var k in rot.GetProperty("kanter").EnumerateArray())
        {
            var id = k.GetProperty("id").GetString()!;
            Assert.True(ider.Add(id), $"dublett {id}");
            Assert.Contains(k.GetProperty("hjemmel").GetString()!.Split(':')[0], alias);
            Assert.Contains(k.GetProperty("fra").GetString()!, noder);
            if (k.TryGetProperty("til", out var til)) Assert.Contains(til.GetString()!, noder);
            Assert.False(string.IsNullOrWhiteSpace(k.GetProperty("sitat").GetString()), id);
            Assert.Contains(k.GetProperty("kunnskapsstatus").GetString(), new[] { "tekstfunn", "normalisering", "fortolkning" });
            if (k.GetProperty("kunnskapsstatus").GetString() == "fortolkning") Assert.True(k.TryGetProperty("tolkningsargumenter", out _), id);
        }
        Assert.True(ider.Count > 80);
    }

    private static string Repo()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !Directory.Exists(Path.Combine(d.FullName, "data", "fasit"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Fant ikke repoet.");
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, handlingstype-runden 2027-01-02, docs/40 §16] Handlingstypen for skjema-handlingene: mønstrene (også nynorsk), utelatelsen, at C# og
/// Python gir samme spor på eksemplene, sikkerheten fra målingen per spor, og skrivingen mot SQLite (idempotent, rører ikke verdier andre har satt,
/// og skjemakoblingen for aktør og hjemmel gjør ikke radene for handlingstype foreldet). Ingen ekte KI-kall.
/// </summary>
public sealed class SkjemaHandlingstypeTests : IAsyncLifetime
{
    private string _filsti = "", _mappe = "";

    public Task InitializeAsync()
    {
        _filsti = Path.Combine(Path.GetTempPath(), $"regelide-hty-{Guid.NewGuid():N}.db");
        _mappe = Directory.CreateTempSubdirectory("regelide-hty-").FullName;
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_filsti)) File.Delete(_filsti);
        if (Directory.Exists(_mappe)) Directory.Delete(_mappe, true);
        return Task.CompletedTask;
    }

    internal static string FinnMappe() => Path.Combine(Path.GetDirectoryName(SkjemaAktorHjemmelTests.FinnKonfig())!, "handlingstype");

    private static HandlingstypeKonfig Ekte => HandlingstypeKonfig.Les(FinnMappe());

    private static string? Spor(string navn, string? tema = null) => Handlingstyper.Monstertreff(Ekte, navn, tema) is { } t ? Handlingstyper.Spor(t) : null;
    private static string? Type(string navn, string? tema = null) => Handlingstyper.Monstertreff(Ekte, navn, tema)?.Handlingstype;

    [Theory]
    [InlineData("Søknad om kommunal bolig", "soke")]
    [InlineData("Skorstein som ikke er i bruk – melding", "melde")]
    [InlineData("Omsetningsoppgåve for alkoholhaldig drikk", "rapportere")]
    [InlineData("Omsetningsoppgave for alkohol", "rapportere")]
    [InlineData("Klage på vedtak om skoleskyss", "klage")]
    [InlineData("Krav om innsyn i journal", "be_om_innsyn")]
    [InlineData("Journalinnsyn", "be_om_innsyn")]
    [InlineData("Oppseiing av barnehageplass", "si_opp")]
    [InlineData("Oppsigelse av leieforhold kommunal bolig", "si_opp")]
    [InlineData("Endringsmelding for serveringsbevilling", "endre")]
    [InlineData("Ettersending av dokumentasjon", "ettersende_dokumentasjon")]
    [InlineData("Bestilling av vitnemål", "bestille")]
    [InlineData("Registrering av nedgravde oljetanker", "registrere")]
    [InlineData("Trekke tilbake samtykke", "trekke_samtykke")]
    [InlineData("Samtykke til samarbeid med PPT", "gi_samtykke")]
    [InlineData("Søknad om skjenkeløyve", "soke")]
    [InlineData("Skjenkeløyve alkohol", "soke")]
    [InlineData("Søkje om plass i kulturskulen", "soke")]
    [InlineData("Varsel om oppstart av reguleringsplanarbeid", "melde")]
    public void Monstrene_gir_typen(string navn, string forventet) => Assert.Equal(forventet, Type(navn));

    [Fact]
    public void Henvisning_er_soknad_fra_en_tredjepart()
    {
        var t = Handlingstyper.Monstertreff(Ekte, "Henvisning til hverdagsrehabilitering", null)!;
        Assert.Equal(("henvisning", "soke", "tredjepart"), (t.Id, t.Handlingstype, t.UtfortAv));
        Assert.Equal("tredjepart", Handlingstyper.Monstertreff(Ekte, "Bekymringsmelding til barnevernstjenesten", null)!.UtfortAv);
    }

    [Theory]
    [InlineData("Mine skjema", null)]
    [InlineData("Samtykkeskjema for bilde og video", null)]
    [InlineData("Høringsuttalelse til kommuneplanen", null)]
    [InlineData("Høyringsinnspel til planprogram", null)]
    [InlineData("Kursevaluering", null)]
    [InlineData("Reiseregning", null)]
    [InlineData("Bli støttekontakt", null)]
    [InlineData("Bestilling av adgangskort", null)]
    [InlineData("Egenmelding", "For ansatte i kommunen")]
    [InlineData("Kontaktskjema", null)]
    public void Skjema_som_ikke_er_en_handling_i_en_tjeneste_faar_ingen_type(string navn, string? tema)
    {
        var t = Handlingstyper.Monstertreff(Ekte, navn, tema);
        Assert.NotNull(t);
        Assert.True(t.Utelat, $"«{navn}» skulle vært utelatt, men traff {t.Id}");
        Assert.Null(t.Handlingstype);
    }

    [Fact]
    public void Temaet_henvisninger_for_ansatte_er_ikke_internt() =>
        Assert.Equal("henvisning", Spor("Henvisning til PPT", "Henvisninger (for ansatte/fagpersoner)"));

    [Fact]
    public void Navn_uten_treff_gaar_til_KI() => Assert.Null(Spor("Trygghetsalarm"));

    /// <summary>C# og Python (<c>handlingstype/klassifiser.py</c>) skal gi samme spor. Eksemplene er ekte navn fra kildene, laget av
    /// <c>lag_eksempler.py</c>. Samme form som <c>KommunemasterTests.Tildelingen_er_lik_i_csharp_og_python</c>.</summary>
    [Fact]
    public void Sporet_er_likt_i_csharp_og_python()
    {
        var fil = Path.Combine(FinnMappe(), "eksempler.json");
        var eks = JsonNode.Parse(File.ReadAllText(fil))!["eksempler"]!.AsArray();
        Assert.True(eks.Count > 100);
        var avvik = eks.Select(e => (Navn: (string)e!["navn"]!, Tema: (string?)e["tema"], Forventet: (string?)e["spor"]))
            .Where(e => Spor(e.Navn, e.Tema) != e.Forventet).Select(e => $"{e.Navn} | {e.Tema}: C# {Spor(e.Navn, e.Tema)}, Python {e.Forventet}").ToList();
        Assert.Empty(avvik);
    }

    [Fact]
    public void Hashen_av_sporet_er_lik_i_csharp_og_python()
    {
        var fil = Path.Combine(FinnMappe(), "eksempler.json");
        var hasher = JsonNode.Parse(File.ReadAllText(fil))!["hasher"]!.AsObject();
        foreach (var (spor, h) in hasher) Assert.Equal((string)h!, Ekte.Hash(spor));
    }

    // ------------------------------------------------------------------------------------------------------------------------------
    // Sikkerheten per spor
    // ------------------------------------------------------------------------------------------------------------------------------

    private static HandlingstypeKonfig MedMaling(bool over, string? versjon = null)
    {
        var k = Ekte;
        var maling = new Dictionary<(string, string, string), HandlingstypeSpormaling>
        {
            [("kommune_tjeneste", "soke", "handlingstype")] = new(58, 60, 0.967, over ? 0.886 : 0.7, over, versjon ?? k.Hash("soke")),
            [("kommune_tjeneste", "soke", "utfort_av")] = new(50, 60, 0.833, 0.72, false, versjon ?? k.Hash("soke")),
        };
        return new HandlingstypeKonfig
        {
            Versjon = k.Versjon, Promptversjon = k.Promptversjon, Utelat = k.Utelat, Monstre = k.Monstre, Kilder = k.Kilder, Malegrupper = k.Malegrupper,
            Maling = maling,
        };
    }

    [Fact]
    public void Sporet_er_sikkert_bare_over_terskelen_og_med_versjonen_som_ble_maalt()
    {
        Assert.Equal("sikker", MedMaling(true).Sikkerhet("kommune_tjeneste", "soke", "handlingstype", Ekte.Hash("soke")).Sikkerhet);
        Assert.Equal("usikker", MedMaling(false).Sikkerhet("kommune_tjeneste", "soke", "handlingstype", Ekte.Hash("soke")).Sikkerhet);
        var endret = MedMaling(true, "gammel").Sikkerhet("kommune_tjeneste", "soke", "handlingstype", Ekte.Hash("soke"));
        Assert.Equal("usikker", endret.Sikkerhet);
        Assert.Contains("endret etter målingen", endret.Grunn);
        Assert.Contains("ikke målt", MedMaling(true).Sikkerhet("altinn", "soke", "handlingstype", Ekte.Hash("soke")).Grunn);
        // utfort_av måles for seg: typen kan være sikker mens utfort_av er usikker.
        var r = Handlingstyper.FraMonster(MedMaling(true), "kommune_tjeneste", Handlingstyper.Monstertreff(Ekte, "Søknad om kommunal bolig", null)!);
        Assert.Equal(("sikker", "usikker"), (r.Sikkerhet, r.UtfortAvSikkerhet));
    }

    [Fact]
    public void De_to_Altinn_kildene_maales_samlet() =>
        Assert.Equal(("altinn", "altinn"), (Ekte.Malegruppe("altinn_ressurs"), Ekte.Malegruppe("altinn_skjemaoversikt")));

    [Fact]
    public void KI_svar_med_ukjent_type_er_usikkert_og_ikke_handling_gir_ingen_type()
    {
        var ukjent = Handlingstyper.FraKi(Ekte, "kommune_tjeneste", new KiHandlingstypesvar("x", true, "sokke", "soker", "hoy", null, "m"), "m");
        Assert.Equal(("annet", "usikker"), (ukjent.Handlingstype, ukjent.Sikkerhet));
        var ikke = Handlingstyper.FraKi(Ekte, "kommune_tjeneste", new KiHandlingstypesvar("x", false, null, null, "hoy", "Internt.", "m"), "m");
        Assert.Equal(("ikke_handling", (string?)null), (ikke.Utfall, ikke.Handlingstype));
        Assert.Equal("ki:m:handlingstype", ikke.Oppdagelseskilde);
    }

    // ------------------------------------------------------------------------------------------------------------------------------
    // Skrivingen mot SQLite
    // ------------------------------------------------------------------------------------------------------------------------------

    private RegelIdeDbContext Db() => new(new DbContextOptionsBuilder<RegelIdeDbContext>().UseSqlite($"Data Source={_filsti}").Options);

    private const string Kilde = "kommune_tjeneste";

    /// <summary>Tre kommuneskjema: ett som treffer «soke», ett der et menneske har satt typen, og ett uten treff (går til KI).</summary>
    private async Task<(Guid Soknad, Guid Manuell, Guid Ki)> SeedAsync()
    {
        await using var db = Db();
        await Databaseoppsett.SorgForSkjemaAsync(db);
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommune kommune", Organisasjonsnummer = "999999998", OpprettetTidspunkt = DateTimeOffset.UtcNow };
        var t = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = "Kommunale skjema — Testkommune", Status = "utkast", OpprettetAv = "test" };
        db.AddRange(v, t);
        Guid Legg(string navn, string type)
        {
            var e = new EksternKildeEntitet
            {
                Id = Guid.NewGuid(), Kildetype = Kilde, EksternId = navn, RaaJson = JsonSerializer.Serialize(new { tjenestenavn = navn, kategori = "Bolig" }),
                InnholdsHash = navn, HentetTidspunkt = DateTimeOffset.UtcNow,
            };
            var h = new HandlingEntitet
            {
                Id = Guid.NewGuid(), TjenesteId = t.Id, Navn = navn, Handlingstype = type, UtfortAv = "soker", EksternKildeId = e.Id, Status = "utkast",
                OpprettetAv = "kommune_tjeneste-import",
            };
            db.AddRange(e, h);
            return h.Id;
        }
        var ids = (Legg("Søknad om kommunal bolig", "annet"), Legg("Søknad om startlån", "klage"), Legg("Trygghetsalarm", "annet"));
        await db.SaveChangesAsync();
        return ids;
    }

    private async Task<HandlingstypeRapport> KjorAsync(HandlingstypeKonfig k, IKiAgentKlient? ki = null)
    {
        await using var db = Db();
        return await new SkjemaHandlingstypeTjeneste(db).KjorAsync(Kilde, k, _mappe, skriv: true, "test", ki, "modell-A", parallelle: 1);
    }

    [Fact]
    public async Task Skrivingen_er_idempotent_og_setter_bare_sikre_verdier_paa_handlingen()
    {
        var (soknad, manuell, kiId) = await SeedAsync();

        var forste = await KjorAsync(MedMaling(true), new FalskKi());
        Assert.Equal(1, forste.KallGjort);
        // Søknaden og den manuelle gir to rader hver (type og utfort_av), KI-skjemaet to.
        Assert.Equal(6, forste.Skriving.Nye);
        await using (var db = Db())
        {
            var h = await db.Handlinger.AsNoTracking().ToDictionaryAsync(x => x.Id);
            Assert.Equal("soke", h[soknad].Handlingstype);      // sporet er sikkert
            Assert.Equal("soker", h[soknad].UtfortAv);          // utfort_av er usikker: importens standard står
            Assert.Equal("klage", h[manuell].Handlingstype);    // satt av noen andre: røres ikke
            Assert.Equal("annet", h[kiId].Handlingstype);       // KI-sporet er ikke målt: usikker
            var rader = await db.Skjemakoblinger.AsNoTracking().Where(x => x.HandlingId == kiId).ToListAsync();
            Assert.Contains(rader, r => r.Lag == "handlingstype" && r.Nokkel == "bestille" && r.Sikkerhet == "usikker" && r.OppdagelsesKilde == "ki:modell-A:handlingstype");
        }
        Assert.Equal(1, forste.Skriving.HandlingerBeskyttet);

        // Andre kjøring, uten KI: ingenting endres.
        var andre = await KjorAsync(MedMaling(true));
        Assert.Equal((0, 0, 0, 6), (andre.KallGjort, andre.Skriving.Nye + andre.Skriving.Oppdatert, andre.Skriving.Foreldet, andre.Skriving.Uendret));
        Assert.Equal(0, andre.Skriving.HandlingerOppdatert);

        // Sporet faller under terskelen: raden blir usikker, og handlingen får importens standard tilbake.
        var tredje = await KjorAsync(MedMaling(false));
        Assert.Equal(1, tredje.Skriving.HandlingerOppdatert);
        await using (var db = Db())
            Assert.Equal("annet", (await db.Handlinger.AsNoTracking().SingleAsync(x => x.Id == soknad)).Handlingstype);
    }

    [Fact]
    public async Task Skjemakoblingen_for_aktor_og_hjemmel_gjor_ikke_radene_for_handlingstype_foreldet()
    {
        await SeedAsync();
        await KjorAsync(MedMaling(true), new FalskKi());
        await using (var db = Db())
        {
            var konfig = SkjemakoblingKonfig.Les(SkjemaAktorHjemmelTests.FinnKonfig()) with { Regler = [] };
            await new SkjemaAktorHjemmelTjeneste(db).KjorAsync(Kilde, konfig, Path.Combine(_mappe, "sk"), skriv: true, "test", null, "m", parallelle: 1);
        }
        await using (var db = Db())
        {
            var lag = await db.Skjemakoblinger.AsNoTracking().Where(x => x.Lag == "handlingstype" || x.Lag == "utfort_av").ToListAsync();
            Assert.Equal(6, lag.Count);
            Assert.All(lag, r => Assert.Equal("gjeldende", r.Entitetsstatus));
        }
    }

    /// <summary>Svarer «bestille» for alle skjemaene i batchen.</summary>
    private sealed class FalskKi : IKiAgentKlient
    {
        public Task<KiSvar> GenererAsync(string systemInstruks, string kontekst, CancellationToken ct = default)
        {
            var n = kontekst.Split('\n').Count(l => l.StartsWith("{\"id\":\"S", StringComparison.Ordinal));
            var svar = new JsonObject
            {
                ["skjema"] = new JsonArray(Enumerable.Range(1, n).Select(i => (JsonNode)new JsonObject
                {
                    ["id"] = $"S{i}", ["handling"] = true, ["handlingstype"] = "bestille", ["utfort_av"] = "soker", ["konfidens"] = "middels",
                    ["begrunnelse"] = "Test.",
                }).ToArray()),
            };
            return Task.FromResult(new KiSvar(svar.ToJsonString(), 100, 50, 0.0001m));
        }
    }
}

using Microsoft.EntityFrameworkCore;
using RegelIde.Data.Migrasjoner;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 1, Johanns avgjørelser 2026-12-02] Forvaltningsnivået er organisasjonstypen (docs/17 lest etter docs/20 §0
/// punkt 2). Spørsmålene: avvises en verdi som ikke er en kode i KL-FORVALTNINGSNIVA («regjering»)? Gir seedene bare gyldige verdier? Er
/// statsforvalterlista i migrasjonen den samme som i Seed/? Setter lista nivået uten å overskrive et menneskes valg?
/// <para>Testbasen er delt: påstandene gjelder bare testens egne rader og de ekte organisasjonsnumrene fra kildefilene.</para>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class ForvaltningsnivaerTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public ForvaltningsnivaerTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private static string SeedMappe => Path.Combine(AppContext.BaseDirectory, "Seed");

    /// <summary>KL-FORVALTNINGSNIVA slik OrganisasjonsregisterSeed lager den, med samme forutsetningskjede som
    /// <see cref="OrganisasjonsregisterSeedTests"/> (ellers oppretter seeden kommunene før Agder/Bergen-seedene, og de testene ser to rader).</summary>
    private static async Task SikreKodelistaAsync(RegelIdeDbContext db)
    {
        await OrganisasjonsregisterSeedTests.ForberedEksisterendeVirksomheterAsync(db);
        await OrganisasjonsregisterSeed.SeedAsync(db);
    }

    [Fact]
    public async Task Ukjent_verdi_avvises_og_kodene_i_kodelista_godtas()
    {
        await using var db = _fixture.NyDbContext();
        await SikreKodelistaAsync(db);

        Assert.False(await Forvaltningsnivaer.ErGyldigAsync(db, "regjering"));
        Assert.False(await Forvaltningsnivaer.ErGyldigAsync(db, "fylke")); // den gamle, grove verdien (docs/20 §2.1)
        foreach (var kode in new[] { "stat", "kommune", "fylkeskommune", "statsforvalter", "tingrett", "lagmannsrett", "jordskifterett" })
        {
            Assert.True(await Forvaltningsnivaer.ErGyldigAsync(db, kode), kode);
        }
    }

    [Fact]
    public async Task Seedene_gir_bare_verdier_fra_kodelista()
    {
        await using var db = _fixture.NyDbContext();
        await SikreKodelistaAsync(db);
        await DepartementSeed.SeedAsync(db);

        var gyldige = await Forvaltningsnivaer.GyldigeAsync(db);
        var fraKildene = Forvaltningsnivaer.LesStatsforvalterlista(SeedMappe)!
            .Concat(System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(SeedMappe, "organisasjoner-norge.json")))
                .RootElement.EnumerateArray().Select(e => e.GetProperty("organisasjonsnummer").GetString()!))
            .ToHashSet();
        var verdier = await db.Virksomheter
            .Where(v => v.Organisasjonsnummer != null && fraKildene.Contains(v.Organisasjonsnummer) && v.Forvaltningsniva != null)
            .Select(v => new { v.Organisasjonsnummer, v.Forvaltningsniva }).ToListAsync();

        Assert.NotEmpty(verdier);
        Assert.All(verdier, v => Assert.Contains(v.Forvaltningsniva, gyldige));
    }

    [Fact]
    public void Statsforvalterlista_i_migrasjonen_er_den_samme_som_i_Seed()
    {
        var fraSeed = Forvaltningsnivaer.LesStatsforvalterlista(SeedMappe);

        Assert.NotNull(fraSeed);
        Assert.Equal(10, fraSeed.Count);
        Assert.Equal(fraSeed.Order(), ForvaltningsnivaStatsforvalterOgKlasse.StatsforvalterOrganisasjonsnumre.Order());
    }

    [Fact]
    public async Task Statsforvalterlista_setter_NULL_rapporterer_konflikt_og_mangel_og_er_idempotent()
    {
        await using var db = _fixture.NyDbContext();
        var tom = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testembete A", Organisasjonsnummer = "T" + Guid.NewGuid().ToString("N")[..8] };
        var valgt = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = "Testembete B", Organisasjonsnummer = "T" + Guid.NewGuid().ToString("N")[..8], Forvaltningsniva = "stat",
        };
        db.Virksomheter.AddRange(tom, valgt);
        await db.SaveChangesAsync();
        var finnesIkke = "T" + Guid.NewGuid().ToString("N")[..8];

        var forste = await Forvaltningsnivaer.SettStatsforvalterAsync(db, [tom.Organisasjonsnummer!, valgt.Organisasjonsnummer!, finnesIkke]);
        var andre = await Forvaltningsnivaer.SettStatsforvalterAsync(db, [tom.Organisasjonsnummer!, valgt.Organisasjonsnummer!, finnesIkke]);

        Assert.Equal((1, 0), (forste.Satt, forste.AlleredeSatt));
        Assert.Equal([finnesIkke], forste.Mangler);
        Assert.Single(forste.Konflikter);
        Assert.Equal((0, 1), (andre.Satt, andre.AlleredeSatt));
        db.ChangeTracker.Clear();
        Assert.Equal("statsforvalter", (await db.Virksomheter.SingleAsync(v => v.Id == tom.Id)).Forvaltningsniva);
        Assert.Equal("stat", (await db.Virksomheter.SingleAsync(v => v.Id == valgt.Id)).Forvaltningsniva); // et menneskes valg står
    }
}

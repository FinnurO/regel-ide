using Microsoft.EntityFrameworkCore;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, korpushull-runden 2026-12-25, docs/42 §9] Rundskriv T-3/12 (delegeringen til statsforvalteren etter forurensningsloven § 81) fra
/// data/kilder/raw-statlig. Spørsmålene:
/// <list type="bullet">
/// <item>Blir tekstlaget delt etter rundskrivets egen nummerering (8 deler og 12 punkter, ingen falske punkter fra løpeteksten)?</item>
/// <item>Blir det en rettskilde med identifikatoren i eli-feltet, utstederen som eier og kildeangivelsen som sier at teksten ikke er kunngjort i
/// Lovtidend? Skriver tørrkjøringen ingenting, og er importen idempotent?</item>
/// <item>Kan en master peke på en node med relativ eId (kap2/pkt2.2 i rundskrivet, kap-IX/ledd-1 i et delegeringsvedtak med romertall)?</item>
/// </list>
/// Eieren er en egen testvirksomhet, så testen ikke berører andre testers rader.
/// </summary>
[Collection(DataTestCollection.Navn)]
public class StatligDokumentImportTests(EmbeddedPostgresFixture fixture)
{
    private static string Mappe()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var m = Path.Combine(d.FullName, "data", "kilder", "raw-statlig");
            if (Directory.Exists(m)) return m;
            d = d.Parent;
        }
        throw new DirectoryNotFoundException("Fant ikke data/kilder/raw-statlig.");
    }

    private static async Task<(StatligDokumentKilde Kilde, string Tekst, Virksomhet Eier)> OppsettAsync(RegelIdeDbContext db)
    {
        var orgnr = "8" + Random.Shared.Next(10_000_000, 99_999_999);
        var eier = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testdepartement " + orgnr, Organisasjonsnummer = orgnr, Aktortype = "rettssubjekt" };
        db.Virksomheter.Add(eier);
        await db.SaveChangesAsync();
        var kilde = StatligDokumentKilde.Les(Path.Combine(Mappe(), "kld-rundskriv-T-3-12.json")) with
        {
            EierOrganisasjonsnummer = orgnr, Identifikator = "https://example.test/rundskriv/" + orgnr, Tittel = "Rundskriv " + orgnr,
        };
        return (kilde, (await File.ReadAllTextAsync(Path.Combine(Mappe(), kilde.Fil))).Replace("\r\n", "\n"), eier);
    }

    [Fact]
    public void Tekstlaget_deles_etter_rundskrivets_egen_nummerering()
    {
        var tekst = File.ReadAllText(Path.Combine(Mappe(), "kld-rundskriv-T-3-12.txt"));
        var noder = HandbokTekstParser.Parse(tekst).Noder;
        Assert.Equal(["kap1", "kap2", "kap2/pkt2.1", "kap2/pkt2.2", "kap2/pkt2.3", "kap2/pkt2.4", "kap2/pkt2.5", "kap2/pkt2.6", "kap3", "kap3/pkt3.1",
            "kap3/pkt3.2", "kap4", "kap5", "kap6", "kap7", "kap7/pkt7.1", "kap7/pkt7.2", "kap7/pkt7.3", "kap7/pkt7.4", "kap8"], noder.Select(n => n.Eid));
        Assert.Contains("Statsforvalteren er myndighet for avfallsanlegg som nevnt i § 29 første ledd", noder.Single(n => n.Eid == "kap2/pkt2.2").Tekst);
        Assert.Contains("§ 48: føre tilsyn", noder.Single(n => n.Eid == "kap4").Tekst);
        Assert.Equal("HJEMLER I FORURENSNINGSLOVEN SOM STATSFORVALTEREN KAN ANVENDE", noder.Single(n => n.Eid == "kap4").Overskrift);
    }

    [Fact]
    public async Task Rundskrivet_blir_en_rettskilde_med_identifikator_eier_og_kildeangivelse_og_importen_er_idempotent()
    {
        await using var db = fixture.NyDbContext();
        var (kilde, tekst, eier) = await OppsettAsync(db);
        var import = new StatligDokumentImport(db);

        var torr = await import.ImporterAsync(kilde, tekst, torrkjoring: true, "test");
        Assert.Equal(("opprettet", (Guid?)null, 20), (torr.Utfall, torr.RettskildeId, torr.Noder));
        Assert.False(await db.Rettskilder.AnyAsync(r => r.Eli == kilde.Identifikator));

        var forste = await import.ImporterAsync(kilde, tekst, torrkjoring: false, "test");
        var andre = await import.ImporterAsync(kilde, tekst, torrkjoring: false, "test");
        var endret = await import.ImporterAsync(kilde, tekst + "\nendret", torrkjoring: false, "test");
        Assert.Equal(("opprettet", 20), (forste.Utfall, forste.Noder));
        Assert.Equal(("uendret", forste.RettskildeId), (andre.Utfall, andre.RettskildeId));
        Assert.Equal("endret_ikke_importert", endret.Utfall);

        var r = await db.Rettskilder.AsNoTracking().SingleAsync(x => x.Id == forste.RettskildeId);
        Assert.Equal((eier.Id, "Rundskriv", "primaer", kilde.Identifikator, "T-3/12"), (r.VirksomhetId!.Value, r.Kildetype, r.Importrolle, r.Eli, r.InterntDokNr));
        Assert.Contains("ikke kunngjort i Norsk Lovtidend", r.AnnetOmDokumentet);
        Assert.Equal(kilde.Hentet, DateOnly.FromDateTime(r.Hentet!.Value.UtcDateTime));
        Assert.Equal(tekst, System.Text.Encoding.UTF8.GetString(r.Innhold!));
        Assert.NotNull(r.InnholdsHash);
        Assert.Null(r.Kildeform);
    }

    [Fact]
    public async Task En_master_kan_peke_paa_en_node_med_relativ_eid()
    {
        await using var db = fixture.NyDbContext();
        var (kilde, tekst, _) = await OppsettAsync(db);
        var import = await new StatligDokumentImport(db).ImporterAsync(kilde, tekst, torrkjoring: false, "test");
        var sfx = Guid.NewGuid().ToString("N")[..8];
        var fasit = new KommunemasterFil(
            new Dictionary<string, string> { ["rundskriv"] = kilde.Identifikator },
            [
                new KommunemasterRad($"rel-{sfx}", "Test: relativ eId", null, "Test", "plikt", true, "delegert_statlig", "tjenesteyting", "tjenesteyting",
                    "Formål", "Resultat", ["Alle"], "rundskrivet pkt. 2.2", [new TjenestefasitHjemmel("rundskriv", "kap2/pkt2.2"),
                        new TjenestefasitHjemmel("rundskriv", "kap2/pkt2.9")], [],
                    new KommuneLokalVariasjon("nasjonalt_lik", null, null, null, false), null, null, [], [$"k:rel-{sfx}"], [], []),
            ],
            [],
            new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, null, new Dictionary<string, string>(),
                new Dictionary<string, string>(), null, null),
            null);

        var rapport = await new KommunemasterTjeneste(db).MastereAsync(fasit, true, "test");
        Assert.Equal(1, rapport.Opprettet);
        db.ChangeTracker.Clear();
        var master = await db.Tjenester.AsNoTracking().SingleAsync(t => t.OppdagelsesKilde == KommunemasterTjeneste.Kildeprefiks + $"rel-{sfx}");
        var refs = await db.TjenesteRegelverksreferanser.AsNoTracking().Where(x => x.TjenesteId == master.Id).ToListAsync();
        Assert.Equal([(import.RettskildeId!.Value, "kap2/pkt2.2")], refs.Select(x => (x.TilRettskildeId, x.TilEid)));
        // Den ukjente noden (pkt2.9) er et hull, ikke en gjettet referanse.
        Assert.Contains(master.KjenteHull, h => h.Contains("kap2/pkt2.9"));
    }
}

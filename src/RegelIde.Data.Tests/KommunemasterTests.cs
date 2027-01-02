using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, kommunale mastertjenester 2026-12-24, docs/41] Importen av kommune-mastere.json:
/// <list type="bullet">
/// <item>Gir C#-tildelingen samme mål og regel som tildeling.py for eksemplene i tildeling-eksempler.json?</item>
/// <item>Leses den ekte fasitfila, og finnes alle masterne de delte klyngene peker på?</item>
/// <item>Er mastere, instanser og avvik idempotente (andre kjøring gir 0 nye og 0 endrede), og skriver tørrkjøringen ingenting?</item>
/// <item>Blir koblingen et forslag når presisjonen er under terskelen, og en instans med kobling over terskelen?</item>
/// </list>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class KommunemasterTests(EmbeddedPostgresFixture fixture)
{
    private static string FinnMappe()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var kandidat = Path.Combine(d.FullName, "data", "fasit", "tjenester");
            if (File.Exists(Path.Combine(kandidat, KommunemasterTjeneste.Fasitfil))) return kandidat;
            d = d.Parent;
        }
        throw new FileNotFoundException("Fant ikke data/fasit/tjenester/kommune-mastere.json.");
    }

    [Fact]
    public void Tildelingen_er_lik_i_csharp_og_python()
    {
        var mappe = FinnMappe();
        var fasit = KommunemasterTjeneste.Les(Path.Combine(mappe, KommunemasterTjeneste.Fasitfil));
        using var dok = JsonDocument.Parse(File.ReadAllText(Path.Combine(mappe, "kommune-mastere", "tildeling-eksempler.json")));
        var n = 0;
        foreach (var e in dok.RootElement.GetProperty("eksempler").EnumerateArray())
        {
            var t = KommunemasterTjeneste.Tildel(fasit, e.GetProperty("handling_id").GetGuid(), e.GetProperty("navn").GetString()!,
                e.GetProperty("klynge").GetString()!);
            var mal = e.GetProperty("mal").EnumerateArray().Select(x => x.GetString()!).ToList();
            var regel = e.GetProperty("regel").ValueKind == JsonValueKind.Null ? null : e.GetProperty("regel").GetString();
            Assert.True(mal.SequenceEqual(t.Mal) && regel == t.Regel,
                $"{e.GetProperty("navn").GetString()} ({e.GetProperty("klynge").GetString()}): python {string.Join(",", mal)} / {regel}, C# {string.Join(",", t.Mal)} / {t.Regel}");
            n++;
        }
        Assert.True(n > 500, $"bare {n} eksempler");
    }

    [Fact]
    public void Den_ekte_fasitfila_leses_og_de_delte_klyngene_peker_paa_mastere_som_finnes()
    {
        var fasit = KommunemasterTjeneste.Les(Path.Combine(FinnMappe(), KommunemasterTjeneste.Fasitfil));
        var ider = fasit.Mastere.Select(m => m.Id).Concat(fasit.Tilleggstyper.Select(t => t.Id)).ToHashSet();
        Assert.All(fasit.Skjemaregler.DelteKlynger.Values.SelectMany(d => d.Regler).SelectMany(r => r.Mastere), m => Assert.Contains(m, ider));
        Assert.All(fasit.Mastere, m => Assert.Contains(m.LokalVariasjon.Niva, KommunemasterTjeneste.Nivaer));
        Assert.All(fasit.Mastere, m => Assert.Contains(m.Myndighetskilde, new[] { "lov_direkte", "forskrift_tillagt", "delegert_statlig" }));
        Assert.True(fasit.Mastere.Count(m => m.Lovpalagt) > 100);
    }

    /// <summary>[Ny, forurensningsrunden 2027-01-02, docs/41 §10] De seks masterne som bare viste til kapitler i forurensningsforskriften: de
    /// som begge juristagentene i siste runde sa riktig om (forurensning-masterhjemmel/maling.json), har nøyaktig de målte paragrafene som
    /// hjemler og ingen kapittelhenvisning igjen. De andre beholder kapittelet i hjemmelteksten. Fasitfilene og målingen må ikke gli fra
    /// hverandre. [ENDRET, prosjekteierens avgjørelse 2027-01-02] Terskelen gjelder regelen: er regelen under terskelen, står hjemmelen til de
    /// rettede masterne som usikker, med begge juristdommene i grunnen.</summary>
    [Fact]
    public void Forurensningsmasterne_har_de_malte_paragrafene()
    {
        const string Kilde = "forskrift-2004-06-01-931";
        var mappe = FinnMappe();
        var mastere = new[] { KommunemasterTjeneste.Fasitfil, Masteroppsett.Statsforvalter.Fasitfil }
            .Select(f => KommunemasterTjeneste.Les(Path.Combine(mappe, f)))
            .SelectMany(f => f.Mastere.Select(m => (Master: m, f.Kilder)))
            .ToDictionary(x => x.Master.Id);
        using var maling = JsonDocument.Parse(File.ReadAllText(Path.Combine(mappe, "forurensning-masterhjemmel", "maling.json")));
        var siste = maling.RootElement.GetProperty("runder").EnumerateObject().OrderBy(r => r.Name).Last().Value;
        var overTerskelen = siste.GetProperty("over_terskelen").GetBoolean();
        var status = new[] { KommunemasterTjeneste.Fasitfil, Masteroppsett.Statsforvalter.Fasitfil }
            .SelectMany(f => JsonDocument.Parse(File.ReadAllText(Path.Combine(mappe, f))).RootElement.GetProperty("mastere").EnumerateArray())
            .ToDictionary(m => m.GetProperty("id").GetString()!, m => m.GetProperty("maling").GetProperty("hjemmel").Clone());
        var n = 0;
        foreach (var p in siste.GetProperty("per_master").EnumerateObject())
        {
            var (m, kilder) = mastere[p.Name];
            var paragrafer = p.Value.GetProperty("paragrafer").EnumerateArray().Select(x => "§" + x.GetString()).ToList();
            if (p.Value.GetProperty("begge_riktig").GetBoolean())
            {
                Assert.Equal(paragrafer, m.Hjemler.Where(h => h.Kilde == Kilde).Select(h => h.Eid).ToList());
                Assert.Equal("https://lovdata.no/eli/forskrift/2004/06/01/931/nor", kilder[Kilde]);
                Assert.DoesNotContain("forurensningsforskriften kap.", m.HjemmelTekst!, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain(m.HjemlerUloste ?? [], u => u.Contains("forurensningsforskriften", StringComparison.OrdinalIgnoreCase));
                Assert.Equal(overTerskelen ? "sikker" : "usikker", status[p.Name].GetProperty("status").GetString());
                Assert.Contains("Juristdommene", status[p.Name].GetProperty("grunn").GetString());
                n++;
            }
            else
            {
                Assert.Contains("forurensningsforskriften kap.", m.HjemmelTekst);
            }
        }
        Assert.Equal(6, siste.GetProperty("per_master").EnumerateObject().Count());
        Assert.Equal(5, n);
    }

    private static KommunemasterFil Liten(string sfx) => new(
        new Dictionary<string, string>(),
        [
            new KommunemasterRad($"m1-{sfx}", "Test: plikt", null, "Test", "plikt", true, "lov_direkte", "tjenesteyting", "ytelse", "Formål", "Resultat",
                ["Alle"], "testloven § 1", [], ["«testloven»: ikke i korpuset"],
                new KommuneLokalVariasjon("lokal_forskrift_mulig", null, "testloven § 2", null, true), new KommuneLokalPris("testloven § 3", "forskrift"),
                null, [new KommuneVakt("2026-12-24", "Endring vedtatt")], [$"k:a-{sfx}"], ["KS"], ["Merknad"]),
        ],
        [new KommuneTilleggstype($"tl-{sfx}", "Test: tillegg", null, [$"k:b-{sfx}"], null)],
        new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, $"tl-{sfx}", new Dictionary<string, string>(),
            new Dictionary<string, string>(), null, null),
        null);

    [Fact]
    public async Task Mastere_instanser_og_avvik_er_idempotente_og_torrkjoringen_skriver_ingenting()
    {
        var sfx = Guid.NewGuid().ToString("N")[..8];
        var fasit = Liten(sfx);
        await using var db = fixture.NyDbContext();
        var kommune = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = "TEST KOMMUNE " + sfx, Organisasjonsnummer = "9" + sfx, Kommunenummer = "K" + sfx[..3], Forvaltningsniva = "kommune",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Virksomheter.Add(kommune);
        var plass = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = kommune.Id, Tittel = "Plassholder", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        db.Tjenester.Add(plass);
        var h1 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = "Søknad a", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        var h2 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = "Søknad b", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.AddRange(h1, h2);
        await db.SaveChangesAsync();
        var skjema = new List<KommuneSkjemapost> { new(h1.Id, "Søknad a", null, kommune.Id, $"k:a-{sfx}"), new(h2.Id, "Søknad b", null, kommune.Id, $"k:b-{sfx}") };

        var torr = await new KommunemasterTjeneste(db).MastereAsync(fasit, false, "test");
        Assert.Equal(2, torr.Opprettet);
        db.ChangeTracker.Clear();
        Assert.False(await db.Tjenester.AnyAsync(t => t.OppdagelsesKilde == KommunemasterTjeneste.Kildeprefiks + $"m1-{sfx}"));

        var skrevet = await new KommunemasterTjeneste(db).MastereAsync(fasit, true, "test");
        Assert.Equal(2, skrevet.Opprettet);
        db.ChangeTracker.Clear();
        var master = await db.Tjenester.AsNoTracking().SingleAsync(t => t.OppdagelsesKilde == KommunemasterTjeneste.Kildeprefiks + $"m1-{sfx}");
        Assert.Equal(Tjenestenivaer.Master, master.Tjenestenivaa);
        Assert.Null(master.VirksomhetId);
        Assert.Equal("kommune", master.GjelderForvaltningsniva);
        Assert.Equal("maskinelt_foreslatt", master.Godkjenning);
        Assert.Equal(true, master.Lovpalagt);
        Assert.Equal("lokal_forskrift_mulig", master.LokalVariasjonNiva);
        Assert.Equal(true, master.StyresAvLokalPlan);
        Assert.Equal("testloven § 3", master.LokalPrisHjemmel);
        Assert.Contains(master.Merknader, m => m.StartsWith("Ikrafttredelsesvakt (2026-12-24)"));
        Assert.Contains(master.KjenteHull, h => h.Contains("ikke i korpuset"));

        db.ChangeTracker.Clear();
        var igjen = await new KommunemasterTjeneste(db).MastereAsync(fasit, true, "test");
        Assert.Equal(0, igjen.Opprettet);
        Assert.Equal(0, igjen.Oppdatert);
        Assert.Equal(2, igjen.Uendret);

        // Under terskelen: forslag, ingen instans.
        db.ChangeTracker.Clear();
        var forslag = await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, false, "ikke målt", true, "test");
        Assert.Equal(2, forslag.NyeForslag);
        Assert.Equal(0, forslag.NyeInstanser);
        db.ChangeTracker.Clear();
        Assert.Equal(2, await db.HandlingMasterforslag.CountAsync(f => f.HandlingId == h1.Id || f.HandlingId == h2.Id));
        var forslagIgjen = await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, false, "ikke målt", true, "test");
        Assert.Equal(0, forslagIgjen.NyeForslag);
        Assert.Equal(2, forslagIgjen.ForslagFantes);

        // Over terskelen: instans og kobling.
        db.ChangeTracker.Clear();
        var direkte = await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, true, "målt", true, "test");
        Assert.Equal(2, direkte.NyeInstanser);
        Assert.Equal(2, direkte.NyeKoblinger);
        db.ChangeTracker.Clear();
        var inst = await db.Tjenester.AsNoTracking().SingleAsync(t => t.MasterTjenesteId == master.Id && t.VirksomhetId == kommune.Id);
        Assert.Equal(Tjenestenivaer.Instans, inst.Tjenestenivaa);
        Assert.True(await db.HandlingTjenester.AnyAsync(x => x.HandlingId == h1.Id && x.TjenesteId == inst.Id));
        var direkteIgjen = await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, true, "målt", true, "test");
        Assert.Equal(0, direkteIgjen.NyeInstanser);
        Assert.Equal(0, direkteIgjen.NyeKoblinger);

        // Avvik: på instansen, idempotent, og historisk når det forsvinner fra fila.
        var avvik = new KommuneAvvikFil("test-" + sfx, [
            new KommuneAvvikPost("a1", null, kommune.Organisasjonsnummer, $"m1-{sfx}", "lokal_forskrift", "Forskrift om test", "https://test.kommune.no/f",
                new DateOnly(2025, 1, 1), "testloven § 2", null, null),
            new KommuneAvvikPost("a2", null, kommune.Organisasjonsnummer, $"m1-{sfx}", "egne_vilkår", "Egne vilkår", null, null, null, null, null),
            new KommuneAvvikPost("a3", null, kommune.Organisasjonsnummer, $"m1-{sfx}", "ukjent", "Feil type", null, null, null, null, null),
        ]);
        db.ChangeTracker.Clear();
        var a = await new KommunemasterTjeneste(db).AvvikAsync(fasit, avvik, true, "test");
        Assert.Equal(2, a.Nye);
        Assert.Equal(1, a.IkkeImportert);
        Assert.Equal(0, a.NyeInstanser);
        db.ChangeTracker.Clear();
        Assert.Equal(2, await db.TjenesteAvvik.CountAsync(x => x.TjenesteId == inst.Id && x.Godkjenning == "maskinelt_foreslatt"));
        var aIgjen = await new KommunemasterTjeneste(db).AvvikAsync(fasit, avvik, true, "test");
        Assert.Equal(0, aIgjen.Nye);
        Assert.Equal(2, aIgjen.Uendrede);
        db.ChangeTracker.Clear();
        var faerre = await new KommunemasterTjeneste(db).AvvikAsync(fasit, avvik with { Avvik = avvik.Avvik.Take(1).ToList() }, true, "test");
        Assert.Equal(1, faerre.Historiske);
        // [Ny, lokale regler runde 2 2026-12-25] Et historisk avvik som kommer tilbake i fila, gjenopprettes (samme rad), ikke en ny rad med
        // samme nøkkel (unik på tjeneste og kilde).
        db.ChangeTracker.Clear();
        var tilbake = await new KommunemasterTjeneste(db).AvvikAsync(fasit, avvik, true, "test");
        Assert.Equal(0, tilbake.Nye);
        Assert.Equal(1, tilbake.Oppdaterte);
        Assert.Equal(1, tilbake.Uendrede);
        db.ChangeTracker.Clear();
        Assert.Equal(2, await db.TjenesteAvvik.CountAsync(x => x.TjenesteId == inst.Id && x.Entitetsstatus == "gjeldende"));
        var faerreIgjen = await new KommunemasterTjeneste(db).AvvikAsync(fasit, avvik with { Avvik = avvik.Avvik.Take(1).ToList() }, true, "test");
        Assert.Equal(1, faerreIgjen.Historiske);

        // Visningene.
        db.ChangeTracker.Clear();
        var dekning = await new KommunemasterTjeneste(db).DekningAsync(master.Id);
        var rad = Assert.Single(dekning!.Instanser);
        Assert.Equal(1, rad.Skjema);
        Assert.Single(rad.Avvik);
        var kommunens = await new KommunemasterTjeneste(db).KommuneAsync(kommune.Id);
        Assert.Contains(kommunens!.Tjenester, t => t.MasterId == master.Id && t.TjenesteId == inst.Id);
    }

    /// <summary>
    /// [Ny, skjemarunden, docs/41 §5] Instansmodusen: ventende forslag fra regelen blir «Erstattet» når koblingen lages direkte; et forslag et
    /// menneske har avvist, gir ingen kobling og står urørt; et erstattet forslag venter på nytt i forslagsmodus; et forslag regelen ikke lenger
    /// gir, trekkes (Erstattet, ikke Avvist). En kommune med et avvik og skjema får én instans per master, eid av kommunen.
    /// </summary>
    [Fact]
    public async Task Instansmodusen_rydder_forslag_og_gir_en_instans_per_master_og_kommune()
    {
        var sfx = Guid.NewGuid().ToString("N")[..8];
        var fasit = Liten(sfx);
        await using var db = fixture.NyDbContext();
        var kommune = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = "TEST KOMMUNE " + sfx, Organisasjonsnummer = "8" + sfx, Kommunenummer = "L" + sfx[..3], Forvaltningsniva = "kommune",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Virksomheter.Add(kommune);
        var plass = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = kommune.Id, Tittel = "Plassholder", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        db.Tjenester.Add(plass);
        HandlingEntitet Ny(string navn) => new() { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = navn, Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        var (h1, h2, h3) = (Ny("Søknad a"), Ny("Søknad b"), Ny("Endring a"));
        db.Handlinger.AddRange(h1, h2, h3);
        await db.SaveChangesAsync();
        var skjema = new List<KommuneSkjemapost>
        {
            new(h1.Id, "Søknad a", null, kommune.Id, $"k:a-{sfx}"), new(h2.Id, "Søknad b", null, kommune.Id, $"k:b-{sfx}"),
            new(h3.Id, "Endring a", null, kommune.Id, $"k:a-{sfx}"),
        };
        await new KommunemasterTjeneste(db).MastereAsync(fasit, true, "test");
        db.ChangeTracker.Clear();
        var master = await db.Tjenester.AsNoTracking().SingleAsync(t => t.OppdagelsesKilde == KommunemasterTjeneste.Kildeprefiks + $"m1-{sfx}");

        // Avviket kommer først og lager instansen.
        var avvik = new KommuneAvvikFil("test2-" + sfx,
            [new KommuneAvvikPost("a1", null, kommune.Organisasjonsnummer, $"m1-{sfx}", "egne_vilkår", "Egne vilkår", null, null, null, null, null)]);
        var a = await new KommunemasterTjeneste(db).AvvikAsync(fasit, avvik, true, "test");
        Assert.Equal(1, a.NyeInstanser);

        // Et ventende forslag fra en annen regel (skjemaregler, docs/17 §12) for h1 og samme master.
        db.HandlingMasterforslag.Add(new HandlingMasterforslagEntitet
        {
            Id = Guid.NewGuid(), HandlingId = h1.Id, MasterTjenesteId = master.Id, Regel = "skjemaregler:test", Grunnlag = "test", OpprettetAv = "test",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        // Forslagsmodus: to nye forslag (h1 har ett fra før). Et menneske avviser forslaget for h2.
        db.ChangeTracker.Clear();
        Assert.Equal(2, (await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, false, "under", true, "test")).NyeForslag);
        db.ChangeTracker.Clear();
        var avvist = await db.HandlingMasterforslag.SingleAsync(f => f.HandlingId == h2.Id);
        avvist.Status = "Avvist";
        avvist.BehandletAv = "menneske";
        await db.SaveChangesAsync();

        // Instansmodus: h1 og h3 kobles til den samme instansen avviket laget; forslagene deres erstattes (også det fra den andre regelen);
        // h2 kobles ikke.
        db.ChangeTracker.Clear();
        var direkte = await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, true, "over", true, "test");
        Assert.Equal(0, direkte.NyeInstanser);
        Assert.Equal(2, direkte.NyeKoblinger);
        Assert.Equal(2, direkte.ForslagErstattet);
        Assert.Equal(1, direkte.AvvistAvMenneske);
        Assert.Equal(1, direkte.KommunerMedInstans);
        db.ChangeTracker.Clear();
        var inst = await db.Tjenester.AsNoTracking().SingleAsync(t => t.MasterTjenesteId == master.Id && t.Entitetsstatus == "gjeldende");
        Assert.Equal(kommune.Id, inst.VirksomhetId);
        Assert.Equal(1, await db.TjenesteAvvik.CountAsync(x => x.TjenesteId == inst.Id));
        Assert.Equal(2, await db.HandlingTjenester.CountAsync(x => x.TjenesteId == inst.Id && (x.HandlingId == h1.Id || x.HandlingId == h3.Id)));
        Assert.False(await db.HandlingTjenester.AnyAsync(x => x.HandlingId == h2.Id));
        Assert.Equal("Avvist", (await db.HandlingMasterforslag.SingleAsync(f => f.HandlingId == h2.Id)).Status);
        Assert.All(await db.HandlingMasterforslag.Where(f => f.HandlingId == h1.Id || f.HandlingId == h3.Id).ToListAsync(),
            f => { Assert.Equal("Erstattet", f.Status); Assert.Null(f.BehandletAv); });

        // Forslagsmodus igjen: de erstattede venter på nytt; det avviste røres ikke.
        db.ChangeTracker.Clear();
        var igjen = await new KommunemasterTjeneste(db).InstanserAsync(fasit, skjema, false, "under", true, "test");
        Assert.Equal(2, igjen.ForslagGjenapnet);
        Assert.Equal(0, igjen.NyeForslag);
        db.ChangeTracker.Clear();
        Assert.Equal("Avvist", (await db.HandlingMasterforslag.SingleAsync(f => f.HandlingId == h2.Id)).Status);

        // Regelen gir ikke lenger h3 (klyngen er ikke plassert): forslaget trekkes, men avvises ikke.
        db.ChangeTracker.Clear();
        var flyttet = skjema.Select(s => s.HandlingId == h3.Id ? s with { KlyngeId = $"k:ingen-{sfx}" } : s).ToList();
        var trukket = await new KommunemasterTjeneste(db).InstanserAsync(fasit, flyttet, false, "under", true, "test");
        Assert.Equal(1, trukket.ForslagTrukket);
        db.ChangeTracker.Clear();
        Assert.Equal("Erstattet", (await db.HandlingMasterforslag.SingleAsync(f => f.HandlingId == h3.Id)).Status);
        Assert.False(await db.HandlingMasterforslag.AnyAsync(f => (f.HandlingId == h1.Id || f.HandlingId == h2.Id || f.HandlingId == h3.Id) && f.Status == "Avvist" && f.BehandletAv == null));
    }

    [Fact]
    public void Presisjonsporten_slipper_bare_maalinger_over_terskelen_gjennom()
    {
        Assert.False(KommunemasterTjeneste.Presisjonsporten(Presisjonsregister.Standard, "finnes-ikke").Ok);
        // [Skjemarunden] Den uavhengige målingen etter skjemarunden (115/120, nedre grense 0,91) er over terskelen; den første (51/60) var under.
        Assert.True(KommunemasterTjeneste.Presisjonsporten(Presisjonsregister.Standard, "kommunemaster-skjemakobling").Ok);
        // [Ny, oppfølgingen av #607 2026-12-25] Nedre grense regnes eksakt: 54/60 gir 0,7985 (lagret som 0,80) og er under; 57/60 (0,863) er over.
        Assert.True(KommunemasterTjeneste.WilsonNedre(54, 60) is > 0.798 and < 0.8);
        // [ENDRET, måling 5 2026-12-26] Fylkeskommunenes skjemakobling er målt på nytt (58/60, nedre grense 0,886) og er nå over.
        Assert.True(KommunemasterTjeneste.WilsonNedre(58, 60) > 0.88);
        Assert.True(KommunemasterTjeneste.Presisjonsporten(Presisjonsregister.Standard, "fylkeskommunemaster-skjemakobling").Ok);
        Assert.True(KommunemasterTjeneste.Presisjonsporten(Presisjonsregister.Standard, "statsforvaltermaster-skjemakobling").Ok);
        Assert.Equal("egne_vilkar", KommunemasterTjeneste.NormaliserType("egne_vilkår"));
        Assert.Null(KommunemasterTjeneste.NormaliserType("noe annet"));
    }
}

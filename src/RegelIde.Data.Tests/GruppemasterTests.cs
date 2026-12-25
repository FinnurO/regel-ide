using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, byggesaken 2026-12-25, docs/42] Mastertjenestene for fylkeskommunene og statsforvalterne:
/// <list type="bullet">
/// <item>Gir C#-tildelingen samme mål og regel som tildeling.py for alle skjemaene i de to fasitfilene?</item>
/// <item>Leses de ekte fasitfilene, med gyldige verdier, og peker klagene og de delte klyngene på mastere som finnes?</item>
/// <item>Er importen idempotent: klageinstansen som premiss én gang, en sentralisert oppgave med instans bare hos det tildelte embetet, og
/// skjema hos et annet embete uten instans og forslag?</item>
/// </list>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class GruppemasterTests(EmbeddedPostgresFixture fixture)
{
    private static string FinnMappe()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var kandidat = Path.Combine(d.FullName, "data", "fasit", "tjenester");
            if (File.Exists(Path.Combine(kandidat, Masteroppsett.Statsforvalter.Fasitfil))) return kandidat;
            d = d.Parent;
        }
        throw new FileNotFoundException("Fant ikke data/fasit/tjenester/statsforvalter-mastere.json.");
    }

    [Fact]
    public void Tildelingen_er_lik_i_csharp_og_python()
    {
        var mappe = FinnMappe();
        using var dok = JsonDocument.Parse(File.ReadAllText(Path.Combine(mappe, "fsm-mastere", "tildeling-eksempler.json")));
        foreach (var o in new[] { Masteroppsett.Fylkeskommune, Masteroppsett.Statsforvalter })
        {
            var fasit = KommunemasterTjeneste.Les(Path.Combine(mappe, o.Fasitfil));
            var n = 0;
            foreach (var e in dok.RootElement.GetProperty(o.Forvaltningsniva).EnumerateArray())
            {
                var t = KommunemasterTjeneste.Tildel(fasit, e.GetProperty("handling_id").GetGuid(), e.GetProperty("navn").GetString()!, e.GetProperty("klynge").GetString()!);
                var mal = e.GetProperty("mal").EnumerateArray().Select(x => x.GetString()!).ToList();
                var regel = e.GetProperty("regel").ValueKind == JsonValueKind.Null ? null : e.GetProperty("regel").GetString();
                Assert.True(mal.SequenceEqual(t.Mal) && regel == t.Regel,
                    $"{o.Forvaltningsniva}: {e.GetProperty("navn").GetString()}: python {string.Join(",", mal)} / {regel}, C# {string.Join(",", t.Mal)} / {t.Regel}");
                n++;
            }
            Assert.True(n > 400, $"bare {n} eksempler for {o.Forvaltningsniva}");
        }
    }

    [Fact]
    public void De_ekte_fasitfilene_leses_og_klagene_peker_paa_mastere_som_finnes()
    {
        var mappe = FinnMappe();
        var kommune = KommunemasterTjeneste.Les(Path.Combine(mappe, KommunemasterTjeneste.Fasitfil)).Mastere.Select(m => m.Id).ToHashSet();
        var fk = KommunemasterTjeneste.Les(Path.Combine(mappe, Masteroppsett.Fylkeskommune.Fasitfil));
        foreach (var o in new[] { Masteroppsett.Fylkeskommune, Masteroppsett.Statsforvalter })
        {
            var sti = Path.Combine(mappe, o.Fasitfil);
            var fasit = KommunemasterTjeneste.Les(sti);
            var ider = fasit.Mastere.Select(m => m.Id).Concat(fasit.Tilleggstyper.Select(t => t.Id)).ToHashSet();
            Assert.All(fasit.Skjemaregler.DelteKlynger.Values.SelectMany(d => d.Regler).SelectMany(r => r.Mastere), m => Assert.Contains(m, ider));
            Assert.All(fasit.Mastere, m => Assert.Contains(m.LokalVariasjon.Niva, KommunemasterTjeneste.Nivaer));
            Assert.All(fasit.Mastere, m => Assert.Contains(m.Pliktart, new[] { "plikt", "kompetanse" }));
            Assert.All(fasit.Mastere, m => Assert.Contains(m.Myndighetskilde, new[] { "lov_direkte", "forskrift_tillagt", "delegert_statlig" }));
            Assert.All(fasit.Mastere, m => Assert.Null(m.Gjenbruk));
            Assert.True(fasit.Mastere.Count(m => m.Lovpalagt) > 20);
            var tillegg = GruppemasterTjeneste.LesTillegg(sti);
            Assert.All(tillegg.SentralisertOrgnr.Keys, id => Assert.Contains(id, ider));
            foreach (var (fil, id) in tillegg.Klager.SelectMany(k => k.Deler).SelectMany(d => d.Forsteinstans))
                Assert.True(fil == KommunemasterTjeneste.Fasitfil ? kommune.Contains(id) : fk.Mastere.Any(m => m.Id == id), $"{fil}:{id}");
            if (o == Masteroppsett.Statsforvalter)
            {
                // [ENDRET, oppfølgingen av #607 2026-12-25] 12 sentraliserte (ny: sf:digital-gravferdsmelding) og 21 klager (ny: sf:klage-tvang-hol9).
                Assert.Equal(12, tillegg.SentralisertOrgnr.Count);
                Assert.Equal(21, tillegg.Klager.Count);
            }
            // [Ny, prosjekteierens avgjørelse 2026-12-25] De ekstra medlemmene i fasitfila (generert fra rettelser.json) er de samme som i koden.
            using var dok = JsonDocument.Parse(File.ReadAllText(sti));
            var ekstra = dok.RootElement.GetProperty("gruppe_medlemmer").GetProperty("ekstra").EnumerateArray()
                .Select(e => e.GetProperty("organisasjonsnummer").GetString()!).ToList();
            Assert.Equal(o.EkstraMedlemmer.Select(e => e.Organisasjonsnummer), ekstra);
        }
        // 14 med forvaltningsnivå fylkeskommune og Oslo kommune.
        using var fkDok = JsonDocument.Parse(File.ReadAllText(Path.Combine(mappe, Masteroppsett.Fylkeskommune.Fasitfil)));
        Assert.Equal(15, fkDok.RootElement.GetProperty("gruppe_medlemmer").GetProperty("medlemmer").GetArrayLength());
    }

    /// <summary>
    /// [Ny, prosjekteierens avgjørelse 2026-12-25, docs/42 §3] Oslo kommune er medlem av både kommunene og fylkeskommunene:
    /// <list type="bullet">
    /// <item>Hvilke grupper er Oslo kommune medlem av? Kommunene (eget forvaltningsnivå) først, så fylkeskommunene, ikke statsforvalterne.</item>
    /// <item>Tildeles et skjema Oslo eier i kilden for fylkeskommunene, til fylkeskommunemasteren (ikke «utenfor gruppen»)?</item>
    /// <item>Teller dekningen Oslo med blant fylkeskommunene, og viser aktørsiden begge gruppene?</item>
    /// </list>
    /// </summary>
    [Fact]
    public async Task Oslo_kommune_er_medlem_av_fylkeskommunene_i_tillegg_til_kommunene()
    {
        var osloRegister = new Virksomhet { Id = Guid.NewGuid(), Navn = "OSLO KOMMUNE", Organisasjonsnummer = "958935420", Forvaltningsniva = "kommune" };
        Assert.Equal(["kommune", "fylkeskommune"], Masteroppsett.GrupperFor(osloRegister).Select(g => g.Forvaltningsniva));
        Assert.False(Masteroppsett.Statsforvalter.ErMedlem(osloRegister));
        Assert.Equal(Klasseregler.KommunelovenFylkeskommuneEid, Masteroppsett.OsloKommune.HjemmelEid);

        var sfx = Guid.NewGuid().ToString("N")[..8];
        await using var db = fixture.NyDbContext();
        // Oslo kommune fra organisasjonsregisterseeden; finnes den ikke i testbasen, legges den inn slik seeden gjør (på organisasjonsnummeret).
        var oslo = await db.Virksomheter.FirstOrDefaultAsync(v => v.Organisasjonsnummer == Masteroppsett.OsloKommune.Organisasjonsnummer);
        if (oslo is null)
        {
            oslo = new Virksomhet { Id = Guid.NewGuid(), Navn = "OSLO KOMMUNE", Organisasjonsnummer = Masteroppsett.OsloKommune.Organisasjonsnummer,
                Forvaltningsniva = "kommune", Aktiv = false, OpprettetTidspunkt = DateTimeOffset.UtcNow };
            db.Virksomheter.Add(oslo);
        }
        var plass = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = oslo.Id, Tittel = "Plassholder " + sfx, Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        db.Tjenester.Add(plass);
        var h = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = "Søknad om skoleskyss " + sfx, Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.Add(h);
        await db.SaveChangesAsync();

        var o = Masteroppsett.Fylkeskommune with { Fasitfil = $"test-{sfx}-mastere.json", Forslagsregel = $"test-{sfx}:", Instansprefiks = $"test-{sfx}:instans:" };
        Assert.Single(o.EkstraMedlemmer);
        var fasit = new KommunemasterFil(new Dictionary<string, string>(), [Rad($"f-{sfx}", "Test: fylkeskommunens vedtak", $"kf-{sfx}")], [],
            new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, "", new Dictionary<string, string>(), new Dictionary<string, string>(), null, null), null);
        var tillegg = new GruppemasterTillegg(new Dictionary<string, IReadOnlyList<string>>(), []);
        db.ChangeTracker.Clear();
        await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, fasit, tillegg, Path.GetTempPath(), true, "test");

        var skjema = new List<KommuneSkjemapost> { new(h.Id, h.Navn, null, oslo.Id, $"kf-{sfx}") };
        db.ChangeTracker.Clear();
        var uten = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db))
            .InstanserAsync(o with { EkstraMedlemmer = [] }, fasit, tillegg, skjema, false, "ikke målt", false, "test");
        Assert.Equal(1, uten.Instanser.UtenforKommunene);
        db.ChangeTracker.Clear();
        var med = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).InstanserAsync(o, fasit, tillegg, skjema, false, "ikke målt", true, "test");
        Assert.Equal(0, med.Instanser.UtenforKommunene);
        Assert.Equal(1, med.Instanser.Tildelt);
        Assert.Equal(1, med.Instanser.NyeForslag);

        db.ChangeTracker.Clear();
        var master = await db.Tjenester.AsNoTracking().SingleAsync(t => t.OppdagelsesKilde == o.Kildeprefiks + $"f-{sfx}");
        Assert.Equal("fylkeskommune", master.GjelderForvaltningsniva);
        var dekning = await new KommunemasterTjeneste(db).DekningAsync(master.Id);
        var fylkeskommuner = await db.Virksomheter.CountAsync(v => v.Forvaltningsniva == "fylkeskommune" && v.Livsstatus != "nedlagt");
        Assert.Equal(fylkeskommuner + 1, dekning!.KommunerIAlt);
        Assert.Contains(dekning.Foreslatte, f => f.VirksomhetId == oslo.Id);

        var somKommune = await new KommunemasterTjeneste(db).KommuneAsync(oslo.Id);
        Assert.Equal("kommune", somKommune!.Gruppe);
        Assert.Equal(["kommune", "fylkeskommune"], somKommune.Grupper);
        Assert.Null(somKommune.Medlemsgrunn);
        var somFylkeskommune = await new KommunemasterTjeneste(db).KommuneAsync(oslo.Id, gruppenavn: "fylkeskommune");
        Assert.Equal("fylkeskommune", somFylkeskommune!.Gruppe);
        Assert.NotNull(somFylkeskommune.Medlemsgrunn);
        Assert.Contains(somFylkeskommune.Tjenester, t => t.MasterId == master.Id && t.ForeslatteSkjema == 1);
        // En gruppe virksomheten ikke er medlem av, gir gruppen for eget forvaltningsnivå.
        Assert.Equal("kommune", (await new KommunemasterTjeneste(db).KommuneAsync(oslo.Id, gruppenavn: "statsforvalter"))!.Gruppe);
    }

    private static KommunemasterRad Rad(string id, string tittel, string klynge) => new(id, tittel, null, "Test", "plikt", true, "lov_direkte", "tjenesteyting", "ytelse",
        "Formål", "Resultat", ["innbyggere"], "testloven § 1", [], [], new KommuneLokalVariasjon("nasjonalt_lik", null, null, null, false), null, null, [], [klynge], [], []);

    [Fact]
    public async Task Klageinstans_og_sentralisering_er_idempotente_og_gir_bare_instans_hos_det_tildelte_embetet()
    {
        var sfx = Guid.NewGuid().ToString("N")[..8];
        var mappe = Path.Combine(Path.GetTempPath(), "gruppemaster-" + sfx);
        Directory.CreateDirectory(mappe);
        await using var db = fixture.NyDbContext();

        // To embeter; oppgaven er lagt til A.
        Virksomhet Embete(string bokstav) => new()
        {
            Id = Guid.NewGuid(), Navn = $"STATSFORVALTEREN {bokstav} {sfx}", Organisasjonsnummer = bokstav + sfx, Forvaltningsniva = "statsforvalter",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        var a = Embete("A");
        var b = Embete("B");
        db.Virksomheter.AddRange(a, b);
        var plass = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = b.Id, Tittel = "Plassholder", Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [] };
        db.Tjenester.Add(plass);
        var h = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = "Søknad sentral", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.Add(h);

        // En kommunemaster (førsteinstans) og en klagekant fra statsforvalteren til kommunen.
        var sf = new BegrepEntitet { Id = Guid.NewGuid(), Begrepskategori = "virksomhet", Term = "Statsforvalter " + sfx, Status = "publisert", OpprettetAv = "test" };
        var ko = new BegrepEntitet { Id = Guid.NewGuid(), Begrepskategori = "virksomhet", Term = "Kommune " + sfx, Status = "publisert", OpprettetAv = "test" };
        db.Begreper.AddRange(sf, ko);
        var kant = new StrukturkantEntitet
        {
            Id = Guid.NewGuid(), Kategori = "K", Typekode = "klage", FraBegrepId = sf.Id, TilBegrepId = ko.Id, Objekt = "test", Polaritet = "positiv",
            Status = "maskinelt_foreslatt", OppdagelsesKilde = $"fasit:test-{sfx}:k1", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
            KildeUtenforKorpusTekst = "test", KildeUtenforKorpusType = Strukturkanter.NettsideAnnet, KildeUtenforKorpusDokumentasjon = "primaer",
        };
        db.Strukturkanter.Add(kant);
        await db.SaveChangesAsync();

        var kfasit = new KommunemasterFil(new Dictionary<string, string>(), [Rad($"k-{sfx}", "Test: kommunens vedtak", $"kk-{sfx}")], [],
            new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, "", new Dictionary<string, string>(), new Dictionary<string, string>(), null, null), null);
        var kommunemaster = new KommunemasterTjeneste(db);
        await kommunemaster.MastereAsync(kfasit, true, "test");
        // LesTillegg slår opp førsteinstansen i kommune-mastere.json i mappa; testen skriver sin egen.
        await File.WriteAllTextAsync(Path.Combine(mappe, KommunemasterTjeneste.Fasitfil), JsonSerializer.Serialize(kfasit,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }));

        var o = Masteroppsett.Statsforvalter with { Fasitfil = $"test-{sfx}-mastere.json", Forslagsregel = $"test-{sfx}:", Instansprefiks = $"test-{sfx}:instans:" };
        var fasit = new KommunemasterFil(new Dictionary<string, string>(), [Rad($"s-{sfx}", "Test: sentralisert", $"ks-{sfx}")], [],
            new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, "", new Dictionary<string, string>(), new Dictionary<string, string>(), null, null), null);
        var tillegg = new GruppemasterTillegg(new Dictionary<string, IReadOnlyList<string>> { [$"s-{sfx}"] = [a.Organisasjonsnummer!] },
            [new GruppeKlage($"klage-{sfx}", "Test: klage", [new GruppeKlagedel(new GruppeKlagekant("x", sf.Id, ko.Id, kant.OppdagelsesKilde), [(KommunemasterTjeneste.Fasitfil, $"k-{sfx}")])])]);

        db.ChangeTracker.Clear();
        var torr = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, fasit, tillegg, mappe, false, "test");
        Assert.Equal(1, torr.Mastere.Opprettet);
        Assert.Equal(1, torr.Klageinstans!.Nye);
        db.ChangeTracker.Clear();
        Assert.False(await db.TjenestePremisser.AnyAsync(p => p.StrukturkantId == kant.Id));

        var skrevet = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, fasit, tillegg, mappe, true, "test");
        Assert.Equal(1, skrevet.Klageinstans!.Nye);
        Assert.Equal(1, skrevet.Sentraliserte!.NyeInstanser);
        db.ChangeTracker.Clear();
        var master = await db.Tjenester.AsNoTracking().SingleAsync(t => t.OppdagelsesKilde == o.Kildeprefiks + $"s-{sfx}");
        Assert.Equal("statsforvalter", master.GjelderForvaltningsniva);
        var premiss = await db.TjenestePremisser.SingleAsync(p => p.StrukturkantId == kant.Id);
        Assert.Equal(GruppemasterTjeneste.Klagerolle, premiss.Rolle);
        Assert.True(await db.Tjenester.AnyAsync(t => t.MasterTjenesteId == master.Id && t.VirksomhetId == a.Id));

        db.ChangeTracker.Clear();
        var igjen = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, fasit, tillegg, mappe, true, "test");
        Assert.Equal(0, igjen.Mastere.Opprettet + igjen.Mastere.Oppdatert);
        Assert.Equal(0, igjen.Klageinstans!.Nye);
        Assert.Equal(1, igjen.Klageinstans.Fantes);
        Assert.Equal(0, igjen.Sentraliserte!.NyeInstanser);

        // Skjema hos embete B: i forslagsmodus verken forslag eller instans; i direkte modus koblet til instansen hos A.
        var skjema = new List<KommuneSkjemapost> { new(h.Id, h.Navn, null, b.Id, $"ks-{sfx}") };
        db.ChangeTracker.Clear();
        var forslag = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).InstanserAsync(o, fasit, tillegg, skjema, false, "ikke målt", true, "test");
        Assert.Equal(1, forslag.SentralisertUtelatt);
        Assert.Equal(0, forslag.Instanser.NyeForslag);
        db.ChangeTracker.Clear();
        Assert.False(await db.HandlingMasterforslag.AnyAsync(f => f.HandlingId == h.Id));
        var direkte = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).InstanserAsync(o, fasit, tillegg, skjema, true, "målt", true, "test");
        Assert.Equal(1, direkte.SentralisertFlyttet);
        Assert.Equal(0, direkte.Instanser.NyeInstanser);
        Assert.Equal(1, direkte.Instanser.NyeKoblinger);
        db.ChangeTracker.Clear();
        Assert.False(await db.Tjenester.AnyAsync(t => t.MasterTjenesteId == master.Id && t.VirksomhetId == b.Id));

        // Visningen for embetene: A har oppgaven; B mangler den ikke (den er sentralisert).
        var visA = await new KommunemasterTjeneste(db).KommuneAsync(a.Id);
        Assert.Equal("statsforvalter", visA!.Gruppe);
        Assert.Contains(visA.Tjenester, t => t.MasterId == master.Id);
        Directory.Delete(mappe, true);
    }

    /// <summary>[Ny, oppfølgingen av #607 2026-12-25] fk:veg-skilt er flyttet til Statens vegvesen og står under «flyttede» i den ekte fasitfila.</summary>
    [Fact]
    public void Flyttede_mastere_leses_fra_fasitfila_og_er_ikke_lenger_mastere()
    {
        var mappe = FinnMappe();
        var tillegg = GruppemasterTjeneste.LesTillegg(Path.Combine(mappe, Masteroppsett.Fylkeskommune.Fasitfil));
        var veg = Assert.Single(tillegg.Flyttede!, f => f.Id == "fk:veg-skilt");
        Assert.Equal("Statens vegvesen", veg.Til);
        Assert.Contains("§ 29", veg.Grunn);
        Assert.DoesNotContain(KommunemasterTjeneste.Les(Path.Combine(mappe, Masteroppsett.Fylkeskommune.Fasitfil)).Mastere, m => m.Id == "fk:veg-skilt");
        // [Endret, avgjørelsesrunden 2026-12-26] Tilleggstypen for landbrukstilskudd kommunen vedtar, er tatt ut av statsforvalteren
        // (forskrift 2014/1821 § 9 første ledd): kommunen eier tjenesten.
        var landbruk = Assert.Single(GruppemasterTjeneste.LesTillegg(Path.Combine(mappe, Masteroppsett.Statsforvalter.Fasitfil)).Flyttede!);
        Assert.Equal("sf-t:landbrukstilskudd", landbruk.Id);
        Assert.Contains("§ 9", landbruk.Grunn);
    }

    /// <summary>
    /// [Ny, oppfølgingen av #607 2026-12-25] En flyttet master tas ut (historisk), forslaget som venter trekkes med grunnen, et forslag et menneske
    /// har godkjent røres ikke, tørrkjøringen skriver ingenting, og en ny kjøring finner masteren allerede ute.
    /// </summary>
    [Fact]
    public async Task Flyttet_master_tas_ut_og_ventende_forslag_trekkes()
    {
        var sfx = Guid.NewGuid().ToString("N")[..8];
        await using var db = fixture.NyDbContext();
        var o = Masteroppsett.Fylkeskommune with { Fasitfil = $"test-{sfx}-mastere.json", Forslagsregel = $"test-{sfx}:", Instansprefiks = $"test-{sfx}:instans:" };
        var regler = new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, "", new Dictionary<string, string>(), new Dictionary<string, string>(), null, null);
        var med = new KommunemasterFil(new Dictionary<string, string>(), [Rad($"f-{sfx}", "Test: flyttes", $"kf-{sfx}")], [], regler, null);
        var tom = new KommuneSkjemaregler(new Dictionary<string, KommuneDeltKlynge>(), [], null, "", new Dictionary<string, string>(), new Dictionary<string, string>(), null, null);
        var uten = new KommunemasterFil(new Dictionary<string, string>(), [], [], tom, null);
        var ingen = new GruppemasterTillegg(new Dictionary<string, IReadOnlyList<string>>(), []);
        await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, med, ingen, Path.GetTempPath(), true, "test");
        var master = await db.Tjenester.SingleAsync(t => t.OppdagelsesKilde == o.Kildeprefiks + $"f-{sfx}");

        var plass = new TjenesteEntitet { Id = Guid.NewGuid(), Tittel = "Plassholder " + sfx, Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [],
            Tjenestenivaa = Tjenestenivaer.Master, GjelderForvaltningsniva = "fylkeskommune" };
        db.Tjenester.Add(plass);
        var h1 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = "Søknad A " + sfx, Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        var h2 = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = "Søknad B " + sfx, Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.AddRange(h1, h2);
        var venter = new HandlingMasterforslagEntitet { Id = Guid.NewGuid(), HandlingId = h1.Id, MasterTjenesteId = master.Id, Regel = o.Forslagsregel + "x",
            Grunnlag = "Klyngen.", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow };
        var godkjent = new HandlingMasterforslagEntitet { Id = Guid.NewGuid(), HandlingId = h2.Id, MasterTjenesteId = master.Id, Regel = o.Forslagsregel + "x",
            Grunnlag = "Klyngen.", Status = "Godkjent", BehandletAv = "et menneske", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow };
        db.HandlingMasterforslag.AddRange(venter, godkjent);
        await db.SaveChangesAsync();

        var flytt = new GruppemasterTillegg(new Dictionary<string, IReadOnlyList<string>>(), [], [new GruppeFlyttet($"f-{sfx}", "Statens vegvesen", "Flyttet: testgrunn.")]);
        db.ChangeTracker.Clear();
        var torr = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, uten, flytt, Path.GetTempPath(), false, "test");
        Assert.Equal((1, 1, 0, 1), (torr.Flyttede!.Flyttede, torr.Flyttede.TattUt, torr.Flyttede.AlleredeUte, torr.Flyttede.ForslagTrukket));
        Assert.Contains(torr.Flyttede.Hull, x => x.Contains("behandlet av et menneske"));
        db.ChangeTracker.Clear();
        Assert.Equal("gjeldende", (await db.Tjenester.SingleAsync(t => t.Id == master.Id)).Entitetsstatus);
        Assert.Equal("Venter", (await db.HandlingMasterforslag.SingleAsync(x => x.Id == venter.Id)).Status);

        var skriv = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, uten, flytt, Path.GetTempPath(), true, "test");
        Assert.Equal(1, skriv.Flyttede!.TattUt);
        db.ChangeTracker.Clear();
        Assert.Equal("historisk", (await db.Tjenester.SingleAsync(t => t.Id == master.Id)).Entitetsstatus);
        var trukket = await db.HandlingMasterforslag.SingleAsync(x => x.Id == venter.Id);
        Assert.Equal("Erstattet", trukket.Status);
        Assert.Null(trukket.BehandletAv);
        Assert.Contains("testgrunn", trukket.Grunnlag);
        Assert.Equal("Godkjent", (await db.HandlingMasterforslag.SingleAsync(x => x.Id == godkjent.Id)).Status);

        db.ChangeTracker.Clear();
        var igjen = await new GruppemasterTjeneste(db, new KommunemasterTjeneste(db)).MastereAsync(o, uten, flytt, Path.GetTempPath(), true, "test");
        Assert.Equal((0, 1, 0), (igjen.Flyttede!.TattUt, igjen.Flyttede.AlleredeUte, igjen.Flyttede.ForslagTrukket));
    }
}

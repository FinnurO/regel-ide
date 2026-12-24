using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, kilde 5 i skjemakoblingen, docs/40 §8] Kommunenes skjema:
/// <list type="bullet">
/// <item>Treffer en regel på klyngen fra forarbeidet og på bestemte handlinger, og bare når alle kriteriene som er satt, treffer?</item>
/// <item>Leses regelfila per kilde (kommune_tjeneste/regler.json) med kildens konfigurasjon og aliasene?</item>
/// <item>Flyttes skjemaene fra Herøy i Nordland til Herøy i Møre og Romsdal, med riktig kildepost, bare når det skrives, og bare én gang?</item>
/// </list>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class KommuneskjemaTests(EmbeddedPostgresFixture fixture)
{
    private static SkjemaInn Skjema(string navn, Guid handling) =>
        new(Guid.NewGuid(), "x", "kommune_tjeneste", navn, null, null, null, [new SkjemaUtgiver(handling, Guid.NewGuid(), "TESTKOMMUNE", "999")], []);

    private static SkjemaRegel Regel(string? navn = null, IReadOnlyList<string>? klynger = null, IReadOnlyList<Guid>? handlinger = null) =>
        new("r", ["kommune_tjeneste"], navn, null, "myndighetsutovelse", "utgiver", [], "test", klynger, handlinger);

    [Fact]
    public void Regelen_treffer_paa_klyngen_og_handlingene_og_alle_kriteriene_maa_treffe()
    {
        var h = Guid.NewGuid();
        var s = Skjema("Søknad om startlån", h);
        Assert.True(Regel(klynger: ["k:startlan"]).Treffer("kommune_tjeneste", s, "k:startlan"));
        Assert.False(Regel(klynger: ["k:startlan"]).Treffer("kommune_tjeneste", s, "k:bostotte"));
        Assert.False(Regel(klynger: ["k:startlan"]).Treffer("kommune_tjeneste", s, null));
        Assert.True(Regel(handlinger: [h]).Treffer("kommune_tjeneste", s, null));
        Assert.False(Regel(klynger: ["k:startlan"], handlinger: [Guid.NewGuid()]).Treffer("kommune_tjeneste", s, "k:startlan"));
        Assert.False(Regel(navn: "bostøtte", klynger: ["k:startlan"]).Treffer("kommune_tjeneste", s, "k:startlan"));
        Assert.False(Regel(klynger: ["k:startlan"]).Treffer("statsforvalter_tjeneste", s, "k:startlan"));
        Assert.False(Regel().Treffer("kommune_tjeneste", s, "k:startlan")); // uten kriterier treffer regelen ingenting
        Assert.True(Regel(navn: "startlån").Treffer("kommune_tjeneste", s, null)); // navneregelen virker som før
    }

    [Fact]
    public void Regelfila_per_kilde_leses_med_kilden_og_aliasene()
    {
        var mappe = Directory.CreateTempSubdirectory("skjemakobling-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(mappe, "skjemakobling.json"), File.ReadAllText(SkjemaAktorHjemmelTests.FinnKonfig()));
            Directory.CreateDirectory(Path.Combine(mappe, "kommune_tjeneste"));
            File.WriteAllText(Path.Combine(mappe, "kommune_tjeneste", "regler.json"), """
                {"kilder": {"kommune_tjeneste": {"navn": "k", "utgiver": "kommunen", "utgiverformer": ["kommunen"], "klasse": "kommune", "kontekst": ""}},
                 "aktoralias": [{"former": ["Husbanken"], "orgnr": "974760983", "klasse": null}],
                 "regler": [{"id": "k1", "kilder": ["kommune_tjeneste"], "navn": null, "utelat": null, "art": "annet", "ansvarlig": "utgiver",
                             "hjemler": [], "begrunnelse": "b", "klynger": ["k:x"], "uten_lovhjemmel": false, "hjemmel_sikkerhet": "usikker",
                             "hjemmel_grunn": "ikke vurdert"}]}
                """);
            var k = SkjemakoblingKonfig.Les(Path.Combine(mappe, "skjemakobling.json"));
            Assert.Contains("kommune_tjeneste", k.Kilder.Keys);
            Assert.Contains("statsforvalter_tjeneste", k.Kilder.Keys);
            Assert.Contains(k.Aktoralias, a => a.Orgnr == "974760983");
            var r = Assert.Single(k.Regler, r => r.Id == "k1");
            Assert.Equal(["k:x"], r.Klynger);
            Assert.False(r.UtenLovhjemmel);
            Assert.Equal("usikker", r.HjemmelSikkerhet);
        }
        finally { Directory.Delete(mappe, true); }
    }

    [Fact]
    public void Den_ekte_regelfila_for_kommunene_leses_naar_den_finnes()
    {
        var k = SkjemakoblingKonfig.Les(SkjemaAktorHjemmelTests.FinnKonfig());
        var fil = Path.Combine(Path.GetDirectoryName(SkjemaAktorHjemmelTests.FinnKonfig())!, "kommune_tjeneste", "regler.json");
        if (!File.Exists(fil)) return;
        Assert.Contains("kommune_tjeneste", k.Kilder.Keys);
        Assert.All(k.Regler.Where(r => r.Kilder.Contains("kommune_tjeneste")),
            r => Assert.True(r.Navn is not null || r.Klynger is not null || r.Handlinger is not null, r.Id));
    }

    [Fact]
    public async Task Heroy_skjemaene_flyttes_til_riktig_kommune_og_kildepost_bare_ved_skriving_og_bare_en_gang()
    {
        await using var db = fixture.NyDbContext();
        var sfx = Guid.NewGuid().ToString("N")[..6];
        var nordland = new Virksomhet { Id = Guid.NewGuid(), Navn = "HERØY KOMMUNE", Organisasjonsnummer = "8" + sfx, OpprettetTidspunkt = DateTimeOffset.UtcNow };
        var more = new Virksomhet { Id = Guid.NewGuid(), Navn = "HERØY KOMMUNE", Organisasjonsnummer = "9" + sfx, OpprettetTidspunkt = DateTimeOffset.UtcNow };
        db.Virksomheter.AddRange(nordland, more);
        var plass = new TjenesteEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = nordland.Id, Tittel = KommuneskjemaDomeneretting.Prefiks + "HERØY KOMMUNE", Status = "utkast",
            OpprettetAv = "test", Kanaler = [], Sprak = [],
        };
        db.Tjenester.Add(plass);
        var poster = new List<KommuneskjemaDomeneretting.Post>();
        var riktigeKilder = new List<Guid>();
        foreach (var navn in new[] { "Kommunal bustad", "Lærar - tilfeldig vikar" })
        {
            var url = $"https://skjema.heroy.kommune.no/{sfx}/{navn}";
            var feil = Kilde(nordland.Organisasjonsnummer + "::" + url);
            var riktig = Kilde(more.Organisasjonsnummer + "::" + url);
            db.EksterneKilder.AddRange(feil, riktig);
            riktigeKilder.Add(riktig.Id);
            var h = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = plass.Id, Navn = navn, Handlingstype = "annet", Status = "utkast", OpprettetAv = "test", EksternKildeId = feil.Id };
            db.Handlinger.Add(h);
            poster.Add(new(h.Id, more.Id, url, "Domenet tilhører Herøy i Møre og Romsdal."));
        }
        await db.SaveChangesAsync();
        var tjeneste = new KommuneskjemaDomeneretting(db);

        var torr = await tjeneste.KjorAsync(poster, skriv: false);
        Assert.Equal(2, torr.Endret);
        Assert.Equal(1, torr.TjenesterFlyttet);
        Assert.Equal(2, torr.KilderByttet);
        Assert.Empty(torr.Hull);
        db.ChangeTracker.Clear();
        Assert.Equal(nordland.Id, (await db.Tjenester.AsNoTracking().SingleAsync(t => t.Id == plass.Id)).VirksomhetId);

        var skrevet = await new KommuneskjemaDomeneretting(db).KjorAsync(poster, skriv: true);
        Assert.Equal(2, skrevet.Endret);
        db.ChangeTracker.Clear();
        Assert.Equal(more.Id, (await db.Tjenester.AsNoTracking().SingleAsync(t => t.Id == plass.Id)).VirksomhetId);
        var ider = poster.Select(p => p.HandlingId).ToList();
        var etter = await db.Handlinger.AsNoTracking().Where(h => ider.Contains(h.Id)).ToListAsync();
        Assert.All(etter, h => Assert.Contains(h.EksternKildeId!.Value, riktigeKilder));
        Assert.Equal(3, await db.Proveniens.CountAsync(p => p.EndretAv == "skjemakobling-domeneretting" && (ider.Contains(p.EntitetId) || p.EntitetId == plass.Id)));

        var igjen = await new KommuneskjemaDomeneretting(db).KjorAsync(poster, skriv: true);
        Assert.Equal(0, igjen.Endret);
        Assert.Equal(2, igjen.Uendret);
    }

    [Fact]
    public async Task Har_kommunen_alt_en_plassholder_flyttes_handlingen_dit()
    {
        await using var db = fixture.NyDbContext();
        var sfx = Guid.NewGuid().ToString("N")[..6];
        var fra = new Virksomhet { Id = Guid.NewGuid(), Navn = "A KOMMUNE", Organisasjonsnummer = "7" + sfx, OpprettetTidspunkt = DateTimeOffset.UtcNow };
        var til = new Virksomhet { Id = Guid.NewGuid(), Navn = "B KOMMUNE", Organisasjonsnummer = "6" + sfx, OpprettetTidspunkt = DateTimeOffset.UtcNow };
        db.Virksomheter.AddRange(fra, til);
        TjenesteEntitet Plass(Virksomhet v) => new()
        {
            Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = KommuneskjemaDomeneretting.Prefiks + v.Navn, Status = "utkast", OpprettetAv = "test", Kanaler = [], Sprak = [],
        };
        var p1 = Plass(fra); var p2 = Plass(til);
        db.Tjenester.AddRange(p1, p2);
        var flytt = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = p1.Id, Navn = "Flyttes", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        var bli = new HandlingEntitet { Id = Guid.NewGuid(), TjenesteId = p1.Id, Navn = "Blir", Handlingstype = "annet", Status = "utkast", OpprettetAv = "test" };
        db.Handlinger.AddRange(flytt, bli);
        await db.SaveChangesAsync();

        var r = await new KommuneskjemaDomeneretting(db).KjorAsync([new(flytt.Id, til.Id, null, null)], skriv: true);
        Assert.Equal(1, r.Endret);
        Assert.Equal(0, r.TjenesterFlyttet);
        db.ChangeTracker.Clear();
        Assert.Equal(p2.Id, (await db.Handlinger.AsNoTracking().SingleAsync(h => h.Id == flytt.Id)).TjenesteId);
        Assert.Equal(p1.Id, (await db.Handlinger.AsNoTracking().SingleAsync(h => h.Id == bli.Id)).TjenesteId);
        Assert.Equal(fra.Id, (await db.Tjenester.AsNoTracking().SingleAsync(t => t.Id == p1.Id)).VirksomhetId);
    }

    private static EksternKildeEntitet Kilde(string eksternId) => new()
    {
        Id = Guid.NewGuid(), Kildetype = KommuneTjenesteHenter.Kildetype, EksternId = eksternId, RaaJson = "{}", InnholdsHash = "test",
        HentetTidspunkt = DateTimeOffset.UtcNow,
    };
}

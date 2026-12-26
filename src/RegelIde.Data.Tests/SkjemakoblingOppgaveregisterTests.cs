using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// Det kilde 3 (Oppgaveregisteret, docs/40 §8.1) la til i skjemakoblingen: «orgnr:» i regler (to aktører med samme navn, Tolletaten), et navn
/// som slås opp til utgiveren selv regnes som utgiveren, lovreferansene uten paragraf som hint til KI (dokumentreferanser), og regelfila per
/// kilde med kildens konfigurasjon og regler per handling. Samme SQLite-mønster som <see cref="HandbokImportTjenesteTests"/>.
/// </summary>
public sealed class SkjemakoblingOppgaveregisterTests : IAsyncLifetime
{
    private const string Kilde = "oppgaveregister_skjema";
    private static readonly Guid Etaten = Guid.NewGuid(), Hovedkontoret = Guid.NewGuid();
    private string _filsti = "";

    public Task InitializeAsync()
    {
        _filsti = Path.Combine(Path.GetTempPath(), $"regelide-oppgaveregistertest-{Guid.NewGuid():N}.db");
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_filsti)) File.Delete(_filsti);
        return Task.CompletedTask;
    }

    private async Task<RegelIdeDbContext> NyBaseAsync()
    {
        var db = new RegelIdeDbContext(new DbContextOptionsBuilder<RegelIdeDbContext>().UseSqlite($"Data Source={_filsti}").Options);
        await Databaseoppsett.SorgForSkjemaAsync(db);
        db.Virksomheter.AddRange(
            new Virksomhet { Id = Etaten, Navn = "Tolletaten", Organisasjonsnummer = "880455702", OpprettetTidspunkt = DateTimeOffset.UtcNow },
            new Virksomhet { Id = Hovedkontoret, Navn = "Tolletaten", Organisasjonsnummer = "974761343", OpprettetTidspunkt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        return db;
    }

    private static SkjemaKildeKonfig Konfig => new("Oppgaveregisteret", "eieren", [], null, "");

    private static SkjemaInn Skjema(Guid utgiver, string utgivernavn) =>
        new(Guid.NewGuid(), "1", Kilde, "Tolldeklarasjon", null, null, null, [new SkjemaUtgiver(Guid.NewGuid(), utgiver, utgivernavn, null)], []);

    [Fact]
    public async Task Orgnr_peker_entydig_der_navnet_er_tvetydig()
    {
        await using var db = await NyBaseAsync();
        var ao = await SkjemaAktorHjemmelTjeneste.Aktoroppslag.LesAsync(db, [], default);

        Assert.Null(ao.Finn("Tolletaten"));
        Assert.Equal(Etaten, ao.Finn("orgnr:880455702")?.Id);
        Assert.Equal(Hovedkontoret, ao.Finn("orgnr:974761343")?.Id);
    }

    [Fact]
    public async Task Navn_som_slaas_opp_til_utgiveren_er_utgiveren()
    {
        await using var db = await NyBaseAsync();
        var ao = await SkjemaAktorHjemmelTjeneste.Aktoroppslag.LesAsync(db, [], default);

        // Utgiveren er etaten (registeret staver navnet annerledes); regelen peker på den samme aktøren med orgnr.
        var (aktorer, erUtgiver, uloest) = SkjemaAktorHjemmelTjeneste.LosAktor(Skjema(Etaten, "TOLLETATEN (ETATEN)"), "orgnr:880455702", Konfig, ao);
        Assert.True(erUtgiver);
        Assert.Null(uloest);
        Assert.Equal("TOLLETATEN (ETATEN)", Assert.Single(aktorer).Navn);

        // Er utgiveren hovedkontoret, flytter regelen ansvaret til etaten.
        (aktorer, erUtgiver, _) = SkjemaAktorHjemmelTjeneste.LosAktor(Skjema(Hovedkontoret, "TOLLETATEN"), "orgnr:880455702", Konfig, ao);
        Assert.False(erUtgiver);
        Assert.Equal(Etaten, Assert.Single(aktorer).Id);
    }

    /// <summary>[Ny, avgjørelsesrunden 2026-12-26] En regel som navngir ett bestemt embete som ikke publiserer skjemaet (Statsforvalteren i
    /// Rogaland godkjenner petroleumsleger for hele landet, helsekravforskriften § 7 andre ledd), binder det embetet, selv om navnet starter med
    /// en utgiverform («statsforvalteren»). Et KI-svar med samme navn vurderes som før.</summary>
    [Fact]
    public async Task Regel_som_navngir_et_annet_embete_binder_embetet()
    {
        await using var db = await NyBaseAsync();
        Guid agder = Guid.NewGuid(), rogaland = Guid.NewGuid();
        db.Virksomheter.AddRange(
            new Virksomhet { Id = agder, Navn = "Statsforvalteren i Agder", Organisasjonsnummer = "974762994", OpprettetTidspunkt = DateTimeOffset.UtcNow },
            new Virksomhet { Id = rogaland, Navn = "Statsforvaltaren i Rogaland", Organisasjonsnummer = "974763230", OpprettetTidspunkt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        var ao = await SkjemaAktorHjemmelTjeneste.Aktoroppslag.LesAsync(db, [], default);
        var konfig = new SkjemaKildeKonfig("statsforvalteren.no", "embetet", ["statsforvalteren", "statsforvaltaren"], null, "");
        var skjema = new SkjemaInn(Guid.NewGuid(), "1", "statsforvalter_tjeneste", "Petroleumslege og dykkerlege", null, null, null,
            [new SkjemaUtgiver(Guid.NewGuid(), agder, "Statsforvalteren i Agder", "974762994")], []);

        var (aktorer, erUtgiver, _) = SkjemaAktorHjemmelTjeneste.LosAktor(skjema, "Statsforvaltaren i Rogaland", konfig, ao, fraRegel: true);
        Assert.False(erUtgiver);
        Assert.Equal(rogaland, Assert.Single(aktorer).Id);

        (aktorer, erUtgiver, _) = SkjemaAktorHjemmelTjeneste.LosAktor(skjema, "orgnr:974763230", konfig, ao, fraRegel: true);
        Assert.Equal((false, rogaland), (erUtgiver, Assert.Single(aktorer).Id));

        // Utgiveren selv og den generelle formen er fortsatt utgiveren; KI-svaret vurderes som før.
        Assert.True(SkjemaAktorHjemmelTjeneste.LosAktor(skjema, "Statsforvalteren i Agder", konfig, ao, fraRegel: true).ErUtgiver);
        Assert.True(SkjemaAktorHjemmelTjeneste.LosAktor(skjema, "statsforvalteren", konfig, ao, fraRegel: true).ErUtgiver);
        Assert.True(SkjemaAktorHjemmelTjeneste.LosAktor(skjema, "Statsforvaltaren i Rogaland", konfig, ao).ErUtgiver);
    }

    [Fact]
    public void Dokumentreferanser_tas_med_bare_naar_kilden_ber_om_det()
    {
        var mappe = Directory.CreateTempSubdirectory("regelide-forarbeid-").FullName;
        try
        {
            var skjema = Guid.NewGuid();
            File.WriteAllText(Path.Combine(mappe, "lovreferanser.json"), $$"""
                {"referanser": [
                  {"ekstern_kilde_id": "{{skjema}}", "node_eid": "https://lovdata.no/eli/lov/2007/06/29/89/nor/§4", "i_korpus": true, "tekst": "tolloven § 4"},
                  {"ekstern_kilde_id": "{{skjema}}", "eli": "https://lovdata.no/eli/lov/2022/03/11/9/nor", "i_korpus": true, "tekst": "vareførselsloven"},
                  {"ekstern_kilde_id": "{{skjema}}", "tekst": "forskrift om noe som ikke er i korpuset"}
                ]}
                """);
            var inn = new SkjemaInn(skjema, "1", Kilde, "Skjema", null, null, null, [], []);

            var uten = Skjemaforarbeid.Les(mappe)!.Bruk([inn], new Dictionary<Guid, (string, string?)>()).Skjema[0];
            Assert.Equal(["https://lovdata.no/eli/lov/2007/06/29/89/nor/§4"], uten.Kildereferanser.Select(k => k.Eid));

            var med = Skjemaforarbeid.Les(mappe, medDokument: true)!.Bruk([inn], new Dictionary<Guid, (string, string?)>()).Skjema[0];
            Assert.Equal(["https://lovdata.no/eli/lov/2007/06/29/89/nor/§4", "https://lovdata.no/eli/lov/2022/03/11/9/nor", "(ikke i korpus)"],
                med.Kildereferanser.Select(k => k.Eid));
            Assert.Equal("vareførselsloven", med.Kildereferanser[1].Fritekst);
        }
        finally { Directory.Delete(mappe, true); }
    }

    [Fact]
    public void Regelfila_for_oppgaveregisteret_har_kilden_og_regler_per_handling()
    {
        var konfig = SkjemakoblingKonfig.Les(SkjemaAktorHjemmelTests.FinnKonfig());

        Assert.True(konfig.Kilder[Kilde].Dokumentreferanser);
        var regler = konfig.Regler.Where(r => r.Kilder.Contains(Kilde)).ToList();
        Assert.NotEmpty(regler);
        // Sju navn står to ganger i registeret: hver regel gjelder bare handlingene til ett skjema, og navnet må også treffe.
        Assert.All(regler, r => Assert.True(r.Handlinger is { Count: > 0 } && r.Navn is not null, r.Id));
        // Registerets egen hjemmelliste og KI-valget blant forskriftsbestemmelsene der er begge målt under terskelen (31/60 og, uavhengig,
        // 37/45), så hjemmelen fra en registerregel er aldri sikker. Bare juristreglene gir sikker hjemmel.
        Assert.All(regler.Where(r => r.Id.StartsWith("register")), r => Assert.Equal(Skjemakoblinger.Usikker, r.HjemmelSikkerhet));
        Assert.All(regler.Where(r => r.Id.StartsWith("jurist-")), r => Assert.Null(r.HjemmelSikkerhet));
    }
}

using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, oppdraget 2026-12-23, kilde 4, docs/40 §10] Importen av ressursregisteret og skjemaoversikten i Altinn
/// (<see cref="AltinnHandlingImport"/>): tørrkjøringen skriver ingenting, en ny handling får de andre Altinn-postene som referanser og kildens
/// lovreferanser, en post som finnes i en tidligere kilde blir bare en referanse på den handlingen, og en ny kjøring endrer ingenting. I tillegg
/// de rene delene: beskrivelsen fra Altinns flerspråklige felt og seksjoner, og konfigurasjonen per kilde (altinn/regler.json).
/// Samme delte embedded Postgres som resten av prosjektet, med ferske ekstern-id-er per test.
/// </summary>
[Collection(DataTestCollection.Navn)]
public class AltinnHandlingImportTests(EmbeddedPostgresFixture fixture)
{
    [Fact]
    public void Beskrivelsen_leses_fra_flerspraklige_felt_og_seksjoner()
    {
        Assert.Equal("Bokmål", AltinnSkjemakilde.Beskrivelse("""{"title":{"nb":"T"},"description":{"en":"English","nb":"Bokmål"}}"""));
        Assert.Equal("Nynorsk", AltinnSkjemakilde.Beskrivelse("""{"description":null,"rightDescription":{"nn":"Nynorsk"}}"""));
        Assert.Equal("Søkeren sender til etaten.", AltinnSkjemakilde.Beskrivelse(
            """{"tjeneste":"X","seksjoner":[{"overskrift":"Om","innhold":"Annet"},{"overskrift":"Hvem skal bruke skjemaet?","innhold":" Søkeren  sender til etaten. "}]}"""));
        Assert.Null(AltinnSkjemakilde.Beskrivelse("""{"description":null}"""));
        Assert.Null(AltinnSkjemakilde.Beskrivelse("ikke json"));
    }

    [Fact]
    public void Konfigurasjonen_for_Altinn_ligger_i_egen_fil_og_leses_med_resten()
    {
        var mappe = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "data", "fasit", "skjema"));
        var k = SkjemakoblingKonfig.Les(Path.Combine(mappe, "skjemakobling.json"));
        Assert.Contains("altinn_ressurs", k.Kilder.Keys);
        Assert.Contains("altinn_skjemaoversikt", k.Kilder.Keys);
        Assert.Contains("statsforvalter_tjeneste", k.Kilder.Keys);
        var plan = AltinnImportplan.Les(Path.Combine(mappe, "import", "altinn", "importplan.json"));
        Assert.NotEmpty(plan.Nye);
        Assert.All(plan.Nye, n => Assert.Contains(n.Eier.Type, new[] { "aktor", "klasse" }));
        Assert.Contains(plan.Utelatt, u => u.Eier.Type == "test");
    }

    [Fact]
    public async Task Import_lager_en_handling_per_skjema_og_legger_duplikatene_som_referanser()
    {
        await using var db = fixture.NyDbContext();
        var id = Guid.NewGuid().ToString("N")[..10];
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "ETATEN " + id, Organisasjonsnummer = null, OpprettetTidspunkt = DateTimeOffset.UtcNow };
        db.Virksomheter.Add(v);
        var r1 = Kilde("altinn_ressurs", "app_" + id, """{"title":{"nb":"Søknad"},"description":{"nb":"Søknad om løyve."}}""");
        var s1 = Kilde("altinn_skjemaoversikt", "/so/" + id + "/soknad/", """{"tjeneste":"Søknad","seksjoner":[]}""");
        var s2 = Kilde("altinn_skjemaoversikt", "/so/" + id + "/melding/", """{"tjeneste":"Melding","seksjoner":[]}""");
        var o1 = Kilde("oppgaveregister_skjema", "O" + id, """{"navn":"Melding"}""");
        db.EksterneKilder.AddRange(r1, s1, s2, o1);
        var t = new TjenesteEntitet { Id = Guid.NewGuid(), VirksomhetId = v.Id, Tittel = "Oppgaveregister — " + id, Status = "utkast", OpprettetAv = "test" };
        db.Tjenester.Add(t);
        var ho = new HandlingEntitet
        {
            Id = Guid.NewGuid(), TjenesteId = t.Id, Navn = "Melding", Handlingstype = "annet", EksternKildeId = o1.Id, Status = "utkast", OpprettetAv = "test",
        };
        db.Handlinger.Add(ho);
        await db.SaveChangesAsync();

        var plan = new AltinnImportplan(
            [new AltinnPlanNy("altinn_ressurs", r1.EksternId, "Søknad", "https://x.apps.altinn.no/x/" + id, new AltinnPlanEier("aktor", v.Id, Navn: "Etaten"),
                [new AltinnPlanReferanse("altinn_skjemaoversikt", s1.EksternId, "Søknad", ["tittel", "url"], "hoy")])],
            [new AltinnPlanSammenslatt("altinn_skjemaoversikt", s2.EksternId, "Melding", [new AltinnPlanReferanse("oppgaveregister_skjema", o1.EksternId, "Melding", ["tittel"], "middels")], false)],
            []);

        var torr = await new AltinnHandlingImport(db).KjorAsync(plan, AltinnLovreferanser.Tom, skriv: false);
        Assert.Equal(1, torr.NyeHandlinger);
        Assert.Equal(2, torr.NyeReferanser);
        Assert.False(await db.Handlinger.AnyAsync(h => h.EksternKildeId == r1.Id));

        var forste = await new AltinnHandlingImport(db).KjorAsync(plan, AltinnLovreferanser.Tom, skriv: true);
        Assert.Equal(1, forste.NyeHandlinger);
        Assert.Equal(1, forste.NyePlassholdere);
        await using var les = fixture.NyDbContext();
        var h = await les.Handlinger.SingleAsync(x => x.EksternKildeId == r1.Id);
        Assert.Equal("Søknad", h.Navn);
        Assert.Equal("Søknad om løyve.", h.Merknad);
        Assert.Equal("Altinn ressursregister — " + v.Navn, (await les.Tjenester.SingleAsync(x => x.Id == h.TjenesteId)).Tittel);
        Assert.Equal(s1.Id, (await les.HandlingKildereferanser.SingleAsync(x => x.HandlingId == h.Id)).EksternKildeId);
        var paaTidligere = await les.HandlingKildereferanser.SingleAsync(x => x.HandlingId == ho.Id);
        Assert.Equal(s2.Id, paaTidligere.EksternKildeId);
        Assert.Equal("tittel", paaTidligere.Metoder);
        Assert.False(await les.Handlinger.AnyAsync(x => x.EksternKildeId == s2.Id));

        var andre = await new AltinnHandlingImport(les).KjorAsync(plan, AltinnLovreferanser.Tom, skriv: true);
        Assert.Equal((0, 0, 1, 0, 0, 0), (andre.NyeHandlinger, andre.OppdaterteHandlinger, andre.UendredeHandlinger, andre.NyeReferanser,
            andre.OppdaterteReferanser, andre.NyePlassholdere));
    }

    /// <summary>[Ny, aktørrunden 2026-12-24] En eier uten aktør-id slås opp på orgnr; et orgnr ingen aktør har, gir et hull.</summary>
    [Fact]
    public async Task Eier_uten_aktor_id_slaas_opp_paa_organisasjonsnummeret()
    {
        await using var db = fixture.NyDbContext();
        var id = Guid.NewGuid().ToString("N")[..10];
        var orgnr = "9" + Random.Shared.Next(10_000_000, 99_999_999);
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = "SELSKAPET " + id, Organisasjonsnummer = orgnr, OpprettetTidspunkt = DateTimeOffset.UtcNow };
        db.Virksomheter.Add(v);
        var r1 = Kilde("altinn_ressurs", "app_" + id, """{"title":{"nb":"Skjema"}}""");
        var r2 = Kilde("altinn_ressurs", "app_ukjent_" + id, """{"title":{"nb":"Annet"}}""");
        db.EksterneKilder.AddRange(r1, r2);
        await db.SaveChangesAsync();

        var plan = new AltinnImportplan(
            [new AltinnPlanNy("altinn_ressurs", r1.EksternId, "Skjema", null, new AltinnPlanEier("aktor", null, Navn: "Selskapet", Orgnr: orgnr), []),
             new AltinnPlanNy("altinn_ressurs", r2.EksternId, "Annet", null, new AltinnPlanEier("aktor", null, Navn: "Ukjent", Orgnr: "800000001"), [])],
            [], []);
        var rapport = await new AltinnHandlingImport(db).KjorAsync(plan, AltinnLovreferanser.Tom, skriv: true);
        Assert.Equal(1, rapport.NyeHandlinger);
        await using var les = fixture.NyDbContext();
        var h = await les.Handlinger.SingleAsync(x => x.EksternKildeId == r1.Id);
        Assert.Equal(v.Id, (await les.Tjenester.SingleAsync(x => x.Id == h.TjenesteId)).VirksomhetId);
        Assert.False(await les.Handlinger.AnyAsync(x => x.EksternKildeId == r2.Id));
    }

    private static readonly SkjemaTerskel Terskel = new("test", ["ja"], ["hoy", "middels"], ["ja", "delvis"], ["intern", "informasjon"], ["hoy"],
        ["hoy", "middels"], ["hoy"]);

    private static SkjemaAktorHjemmelTjeneste.Signal UtenKi(bool aktorFraKilden, bool hjemmelFraKilden, bool erUtgiver = true, bool harHjemmel = true) =>
        new("annet", null, true, erUtgiver, null, harHjemmel, false, null, false, false, [], null, false, null, false, aktorFraKilden, hjemmelFraKilden);

    [Fact]
    public void Kildelaget_gjor_eieren_og_kildens_bestemmelser_sikre_uten_KI_bare_naar_kilden_er_malt()
    {
        var (a, _, h, _) = SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, UtenKi(true, true));
        Assert.Equal(("sikker", "sikker"), (a, h));
        var (a2, ag2, h2, _) = SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, UtenKi(false, false));
        Assert.Equal(("usikker", "usikker"), (a2, h2));
        Assert.Contains("KI svarte ikke", ag2);
        // En annen enn eieren, eller ingen bestemmelse i kilden, gir ikke kildelaget.
        Assert.Equal("usikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, UtenKi(true, true, erUtgiver: false)).Aktor);
        Assert.Equal("usikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, UtenKi(true, true, harHjemmel: false)).Hjemmel);
    }

    [Fact]
    public void Kildelaget_viker_naar_kontrollen_legger_kompetansen_til_en_annen()
    {
        var x = UtenKi(true, false) with { KiSvar = true, KontrollAktor = "nei", Konfidens = "hoy", KontrollHjemmel = "ja" };
        Assert.Equal("usikker", SkjemaAktorHjemmelTjeneste.Klassifiser(Terskel, x).Aktor);
    }

    private static EksternKildeEntitet Kilde(string kildetype, string eksternId, string raa) => new()
    {
        Id = Guid.NewGuid(), Kildetype = kildetype, EksternId = eksternId, RaaJson = raa, InnholdsHash = "test", HentetTidspunkt = DateTimeOffset.UtcNow,
    };
}

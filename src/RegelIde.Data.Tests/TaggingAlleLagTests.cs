using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, oppdraget 2026-12-18 «tagg alt», docs/39] Reglene for ett treff (rene funksjoner) og taggingen mot ekte embedded Postgres. Spørsmålene:
/// <list type="bullet">
/// <item>Skilles egennavnet («Oslo kommune») fra klassen («kommune») og den generiske omtalen («kommunen»)?</item>
/// <item>Blir begrepsforekomstene tagger, med et maskinelt foreslått begrep, og blir bruken av ordet tagget i samme kilde?</item>
/// <item>Har taggene kilde og riktig eier, og ser en annen virksomhet dem?</item>
/// <item>Er kjøringen idempotent, og gir tørrkjøringen de samme tallene?</item>
/// <item>Retter eierskapsrettingen en tagg med feil eier, og viser oppslaget etterfølgeren til en utgått aktør?</item>
/// </list>
/// Navnene er unike per test (Guid), fordi testsamlingen deler database.
/// </summary>
[Collection(DataTestCollection.Navn)]
public class TaggingAlleLagTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public TaggingAlleLagTests(EmbeddedPostgresFixture fixture) => _fixture = fixture;

    private static string Unik() => new string(Guid.NewGuid().ToString("N").Where(char.IsLetter).Take(8).ToArray()).PadRight(8, 'x');

    // ---------- Reglene ----------

    [Theory]
    [InlineData("Oslo kommune skal sørge for dette.", "kommune", TaggingRegler.EgennavnForan)]
    [InlineData("Søknaden sendes til Bergen kommunes kontor.", "kommune", TaggingRegler.EgennavnForan)]
    [InlineData("Hver kommune skal ha en plan.", "kommune", null)]
    [InlineData("Departementet kan gi forskrift. Alle kommuner skal rapportere.", "kommuner", null)]
    [InlineData("tilskudd til kommune og fylkeskommune", "kommune", null)]
    [InlineData("Statsforvalteren i Vestland avgjør saken.", "Statsforvalteren", TaggingRegler.StedsnavnEtter)]
    [InlineData("Statsforvalteren avgjør saken.", "Statsforvalteren", null)]
    [InlineData("Han har retten til å kreve dette.", "retten", TaggingRegler.Rettighet)]
    [InlineData("Arvingen kan miste retten etter første ledd.", "retten", TaggingRegler.Rettighet)]
    [InlineData("Fristen for å bruke retten løper fra varselet.", "retten", TaggingRegler.Rettighet)]
    [InlineData("Saken bringes inn for retten ved stevning.", "retten", null)]
    [InlineData("Retten kan oppnevne en sakkyndig.", "Retten", null)]
    public void Klasse_og_generisk_form_skiller_egennavn_fra_klassen(string tekst, string form, string? forventet)
    {
        var start = tekst.IndexOf(form, StringComparison.Ordinal);
        var lag = form.StartsWith("Statsforvalteren", StringComparison.Ordinal) ? TaggLag.Generisk : TaggLag.Klasse;
        Assert.Equal(forventet, TaggingRegler.Vurder(lag, form, tekst, start, start + form.Length));
    }

    [Theory]
    [InlineData("Norges Bank skal", "Norge", TaggingRegler.EgennavnEtter)]
    [InlineData("i Norge og på Svalbard", "Norge", null)]
    [InlineData("Norges territorium", "Norge", null)]
    public void Omrade_som_del_av_et_lengre_navn_tagges_ikke(string tekst, string form, string? forventet)
    {
        var start = tekst.IndexOf(form, StringComparison.Ordinal);
        Assert.Equal(forventet, TaggingRegler.Vurder(TaggLag.Omrade, form, tekst, start, start + form.Length));
    }

    [Fact]
    public void Varianter_gir_stor_og_liten_forbokstav_bare_for_generisk_klasse_og_rolle()
    {
        Assert.Equal(["kommunen", "Kommunen"], TaggingRegler.Varianter("kommunen", TaggLag.Generisk).ToArray());
        Assert.Equal(["Lagmannsrettene", "lagmannsrettene"], TaggingRegler.Varianter("Lagmannsrettene", TaggLag.Klasse).ToArray());
        Assert.Equal(["Oslo"], TaggingRegler.Varianter("Oslo", TaggLag.Omrade).ToArray());
        Assert.Equal(["Oslo kommune"], TaggingRegler.Varianter("Oslo kommune", TaggLag.Aktor).ToArray());
    }

    [Fact]
    public void Klasseformene_er_boyningsformene_uten_bestemt_entall()
    {
        var former = TaggingRegler.KlasseFormer("kommune").ToList();
        Assert.Contains("kommunene", former);
        Assert.DoesNotContain("kommunen", former); // generisk omtale av én aktør, aktørlaget
        Assert.Equal(["ukjent klasse"], TaggingRegler.KlasseFormer("ukjent klasse").ToArray());
    }

    [Theory]
    [InlineData("«planter»", "planter")]
    [InlineData(" «aktive stoffer» ", "aktive stoffer")]
    [InlineData("forbruker", "forbruker")]
    public void Termen_i_en_forekomst_renses_for_anforselstegn(string term, string forventet) =>
        Assert.Equal(forventet, TaggingRegler.RensTerm(term));

    [Theory]
    [InlineData("Parkering", "parkering", "parkering")]
    [InlineData("varer med opprinnelse på Krim", "varer med opprinnelse på krim", "varer med opprinnelse på Krim")]
    [InlineData("METAR (Aviation Routine Weather Report)", "metar (aviation routine weather report)", "METAR (Aviation Routine Weather Report)")]
    [InlineData("«krav»", "«krav»", "krav")]
    public void Nytt_begrep_far_originalens_skrivemate(string original, string normalisert, string forventet) =>
        Assert.Equal(forventet, TaggingRegler.Visningsterm(original, normalisert));

    [Fact]
    public void Definisjonsspennet_tas_uten_anforselstegn()
    {
        const string tekst = "«krav»: ethvert krav";
        var (s, e) = TaggingRegler.UtenAnforsel(tekst, 0, 6);
        Assert.Equal("krav", tekst[s..e]);
    }

    [Theory]
    [InlineData("monster:vedtak-treffe", TaggKilder.Monster)]
    [InlineData("ki:deepseek-ai/DeepSeek-V4-Flash:aktorer-uten-hjemmel", TaggKilder.Ki)]
    [InlineData("fasit:energiloven.json:u12", TaggKilder.Fasit)]
    [InlineData("manuell", TaggKilder.Manuell)]
    [InlineData("issue-418", null)]
    [InlineData(null, null)]
    public void Oppdagelseskilden_blir_taggkilde_uten_gjetning(string? oppdagelseskilde, string? forventet) =>
        Assert.Equal(forventet, TaggKilder.FraOppdagelseskilde(oppdagelseskilde));

    // ---------- Mot basen ----------

    [Fact]
    public async Task Alle_lag_tagges_med_kilde_og_eier_og_kjoringen_er_idempotent()
    {
        await using var db = _fixture.NyDbContext();
        var u = Unik();
        var departement = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Testdepartementet{u}" };
        var annen = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Annenkommune{u}" };
        var aktor = new Virksomhet { Id = Guid.NewGuid(), Navn = $"TESTRÅDET{u.ToUpperInvariant()}" };
        db.Virksomheter.AddRange(departement, annen, aktor);
        var navneform = Navneform($"Testrådet{u}", aktor.Id, "gjeldende");
        var generisk = Navneform($"testnemnda{u}", null, "generisk");
        var klasseterm = $"testklasse{u}";
        var klasse = Nodebegrep(klasseterm, "klasse");
        var omrade = Nodebegrep($"Teststad{u}", "omrade");
        db.Begreper.AddRange(navneform, generisk, klasse, omrade);

        var definert = $"testsøknad{u}";
        var tekster = new[]
        {
            $"I loven her menes med {definert}: en søknad om noe.",
            $"Testrådet{u} avgjør saker. Testnemnda{u} kan klage. Hver {klasseterm} skal ha en {definert} i Teststad{u}.",
            $"En {definert} sendes til Testrådet{u}s sekretariat.",
        };
        var (kildeId, eider) = await NyRettskildeAsync(db, departement.Navn, tekster);
        db.Begrepsforekomster.Add(new BegrepsforekomstEntitet
        {
            Id = Guid.NewGuid(), RettskildeId = kildeId, NodeEid = eider[0], StartOffset = tekster[0].IndexOf(definert, StringComparison.Ordinal),
            EndOffset = tekster[0].IndexOf(definert, StringComparison.Ordinal) + definert.Length, Begrep = definert, BegrepOriginal = definert,
            Definisjon = "en søknad om noe", Kildetype = "eksplisitt_liste", MonsterId = "M1", Konfidens = "hoy", Scope = "hele_dokumentet",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var tjeneste = new TaggingAlleLagTjeneste(db, new VirksomhetOppslagTjeneste(db));
        var torr = await tjeneste.KjorAsync(skriv: false, "test", rettskildeIder: [kildeId]);
        Assert.Equal(0, await db.TekstTagger.CountAsync(t => t.RettskildeId == kildeId));

        var skrevet = await tjeneste.KjorAsync(skriv: true, "test", utvalgPerLag: 5, rettskildeIder: [kildeId]);
        Assert.Equal(torr.NyeTagger, skrevet.NyeTagger);
        var tagger = await db.TekstTagger.AsNoTracking().Where(t => t.RettskildeId == kildeId).ToListAsync();
        Assert.All(tagger, t => Assert.Equal(departement.Id, t.VirksomhetId));

        // Egennavnet to ganger (også med genitiv-s), den generiske omtalen med stor forbokstav, klassen, området.
        Assert.Equal(2, tagger.Count(t => t.Kind == "virksomhet" && t.RefId == navneform.Id && t.Kilde == TaggKilder.Monster
                                          && t.KildeDetalj == TaggLag.Kildedetalj(TaggLag.Aktor)));
        Assert.Single(tagger, t => t.RefId == generisk.Id && t.QuoteExact == $"Testnemnda{u}");
        Assert.Single(tagger, t => t.Kind == "begrep" && t.RefId == klasse.Id);
        Assert.Single(tagger, t => t.Kind == "begrep" && t.RefId == omrade.Id);

        // Forekomsten: et nytt, maskinelt foreslått begrep, definisjonen og bruken tagget, forekomsten fortsatt i køen med begrepet satt.
        var forekomst = await db.Begrepsforekomster.AsNoTracking().SingleAsync(f => f.RettskildeId == kildeId);
        Assert.Equal("Venter", forekomst.Status);
        var nytt = await db.Begreper.AsNoTracking().SingleAsync(b => b.Id == forekomst.BegrepId);
        Assert.Equal(Strukturkanter.MaskineltForeslatt, nytt.Godkjenning);
        Assert.Equal("forekomst:M1", nytt.OppdagelsesKilde);
        Assert.Equal(3, tagger.Count(t => t.RefId == nytt.Id && t.Kilde == TaggKilder.Forekomst && t.KildeDetalj == $"forekomst:{forekomst.Id}"));
        Assert.Contains(skrevet.Utvalg, r => r.Lag == TaggLag.ForekomstDefinisjon && r.Utfall == "nytt");

        // Idempotent: andre kjøring skriver ingenting.
        var igjen = await tjeneste.KjorAsync(skriv: true, "test", rettskildeIder: [kildeId]);
        Assert.Equal(0, igjen.NyeTagger);
        Assert.Equal(0, igjen.Forekomster.NyeBegreper);
        Assert.Equal(tagger.Count, await db.TekstTagger.CountAsync(t => t.RettskildeId == kildeId));

        // Synlig for en annen virksomhet: kilden er en delt prosess.
        var sett = await new TekstTaggTjeneste(db, new VirksomhetOppslagTjeneste(db)).ListerForAsync(kildeId, annen.Id);
        Assert.Equal(tagger.Count, sett.Count);
    }

    [Fact]
    public async Task Egennavn_pa_en_kommune_gar_foran_klassen()
    {
        await using var db = _fixture.NyDbContext();
        var u = Unik();
        var departement = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Testdepartementet{u}" };
        var kommune = new Virksomhet { Id = Guid.NewGuid(), Navn = $"TEST{u.ToUpperInvariant()} KOMMUNE", Forvaltningsniva = "kommune" };
        db.Virksomheter.AddRange(departement, kommune);
        var egennavn = Navneform($"Test{u} kommune", kommune.Id, "gjeldende");
        var kortform = Navneform($"Test{u}", kommune.Id, "kortform");
        db.Begreper.AddRange(egennavn, kortform);
        await db.SaveChangesAsync();
        var tekst = $"Test{u} kommune og Test{u} er nevnt.";
        var (kildeId, _) = await NyRettskildeAsync(db, departement.Navn, tekst);

        await new TaggingAlleLagTjeneste(db, new VirksomhetOppslagTjeneste(db)).KjorAsync(true, "test", rettskildeIder: [kildeId]);
        var tagger = await db.TekstTagger.AsNoTracking().Where(t => t.RettskildeId == kildeId).ToListAsync();
        // Egennavnet tagges; kortformen («Bergen») er ikke med for en kommune (docs/37 §13.1), og «kommune» i egennavnet er ikke klassen.
        var t = Assert.Single(tagger);
        Assert.Equal(egennavn.Id, t.RefId);
    }

    [Fact]
    public async Task Eierskapet_rettes_til_ansvarlig_departement_og_oppslaget_folger_etterfolgeren()
    {
        await using var db = _fixture.NyDbContext();
        var u = Unik();
        var departement = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Testdepartementet{u}" };
        var feilEier = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Feileier{u}" };
        var gammel = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Gamlerådet{u}", Livsstatus = "nedlagt", Aktiv = false };
        var ny = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Nyrådet{u}" };
        db.Virksomheter.AddRange(departement, feilEier, gammel, ny);
        var nf = Navneform($"Gamlerådet{u}", gammel.Id, "gjeldende");
        db.Begreper.Add(nf);
        var tekst = $"Gamlerådet{u} avgjør.";
        var (kildeId, eider) = await NyRettskildeAsync(db, departement.Navn, tekst);
        var tagg = new TekstTaggEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = feilEier.Id, RettskildeId = kildeId, NodeEid = eider[0], StartOffset = 0,
            EndOffset = $"Gamlerådet{u}".Length, QuotePrefix = "", QuoteExact = $"Gamlerådet{u}", QuoteSuffix = " avgjør.", NodeTekstHash = "x",
            Kind = "virksomhet", RefId = nf.Id, OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.TekstTagger.Add(tagg);
        db.Strukturkanter.Add(new StrukturkantEntitet
        {
            Id = Guid.NewGuid(), Kategori = Strukturkanter.Relasjon, Typekode = "etterfolger", FraVirksomhetId = ny.Id, TilVirksomhetId = gammel.Id,
            Status = Strukturkanter.FagligVurdert, OppdagelsesKilde = "manuell", KildeUtenforKorpusTekst = "test",
            KildeUtenforKorpusType = "nettside_annet", KildeUtenforKorpusDokumentasjon = "sekundaer", Kunnskapsstatus = Strukturkanter.EksterntDokumentert,
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var tjeneste = new TaggEierskapTjeneste(db, new VirksomhetOppslagTjeneste(db));
        var rapport = await tjeneste.RettAsync(skriv: true, "test", rettskildeIder: [kildeId]);
        Assert.Contains(rapport.Rader, r => r.RettskildeId == kildeId && r.Utfall == "flyttet" && r.GammelEierId == feilEier.Id
                                            && r.NyEierId == departement.Id);
        Assert.Equal(departement.Id, (await db.TekstTagger.AsNoTracking().SingleAsync(t => t.Id == tagg.Id)).VirksomhetId);

        var oppslag = await new TaggOppslagTjeneste(db, new TekstTaggTjeneste(db, new VirksomhetOppslagTjeneste(db)))
            .OppslagAsync(kildeId, feilEier.Id);
        var o = Assert.Single(oppslag);
        Assert.Equal(ny.Id, o.Ansvarlig!.Id);
        Assert.Equal(gammel.Id, Assert.Single(o.Ansvarlig.Utgatt).Id);
    }

    private static BegrepEntitet Navneform(string term, Guid? aktor, string grunn) => new()
    {
        Id = Guid.NewGuid(), Term = term, Begrepskategori = "virksomhet", VirksomhetReferanseId = aktor, Navneformgrunn = grunn, GjelderFor = [],
        Status = "publisert", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    private static BegrepEntitet Nodebegrep(string term, string kategori) => new()
    {
        Id = Guid.NewGuid(), Term = term, Begrepskategori = kategori, GjelderFor = [], Status = "publisert", OpprettetAv = "test",
        OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    /// <summary>En primær lov (taggingen går bare over primære lover og forskrifter) med én node per tekst.</summary>
    private static async Task<(Guid Id, List<string> Eider)> NyRettskildeAsync(RegelIdeDbContext db, string departement, params string[] tekster)
    {
        var id = Guid.NewGuid();
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = id, Doctype = "doc", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "primaer", AknXml = "<akomaNtoso/>", Tittel = "Testlov " + id,
            Eli = $"https://test/{id:N}", AnsvarligDepartement = [departement], OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        var eider = new List<string>();
        for (var i = 0; i < tekster.Length; i++)
        {
            var eid = $"https://test/{id:N}/§{i + 1}/ledd-1";
            eider.Add(eid);
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = id, Eid = eid, KildeId = $"ledd-{i + 1}", NodeType = "ledd", Tekst = tekster[i],
                Sorteringsrekkefolge = i,
            });
        }
        await db.SaveChangesAsync();
        return (id, eider);
    }
}

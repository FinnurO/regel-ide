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
    [InlineData("Sonen dekker kommunene Elverum, Våler og Åsnes.", "kommunene", TaggingRegler.Omradebetydning)]
    [InlineData("Sonen omfatter deler av kommuner langs kysten.", "kommuner", TaggingRegler.Omradebetydning)]
    [InlineData("Generalforsamlingen skal holdes i den kommune der selskapet har sitt forretningskontor.", "kommune", TaggingRegler.Omradebetydning)]
    [InlineData("jf. lov 19. november 1982 nr. 66 om helsetjenesten i kommunene § 1-3", "kommunene", TaggingRegler.Lovtittel)]
    [InlineData("Kommunene skal rapportere til departementet.", "Kommunene", null)]
    [InlineData("Den som er bosatt i kommunen, kan søke.", "kommunen", TaggingRegler.Omradebetydning)]
    [InlineData("Tiltaket gjelder eiendommer i hele kommunen.", "kommunen", TaggingRegler.Omradebetydning)]
    [InlineData("Ferdsel utenfor kommunens grenser.", "kommunen", TaggingRegler.Omradebetydning)]
    [InlineData("Saken avgjøres i kommunen der eiendommen ligger.", "kommunen", TaggingRegler.Omradebetydning)]
    [InlineData("Den som er ansatt i kommunen, har taushetsplikt.", "kommunen", null)]
    [InlineData("Søknaden sendes til kommunen.", "kommunen", null)]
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
    [InlineData("Høgskolen i Finnmark og Universitetet i Tromsø slås sammen.", "Finnmark", TaggingRegler.InstitusjonForan)]
    [InlineData("Saken gjelder Kriminalasylet i Trondheim.", "Trondheim", TaggingRegler.InstitusjonForan)]
    [InlineData("Forskrifter i Norge skal kunngjøres.", "Norge", null)]
    [InlineData("tilsynet med fisket i Finnmark", "Finnmark", null)]
    [InlineData("jf. lov om Statens undersøkelseskommisjon i Norge", "Norge", TaggingRegler.Lovtittel)]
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

    /// <summary>[Ny, KS-runden 2026-12-25, docs/40 §12] Kortformen «KS» er tvetydig (kommandittselskap, KS-ordningen). Taggingen søker ikke former
    /// under tre tegn, så «KS» tagges bare forekomst for forekomst av kallsettet. Det fulle navnet tagges som vanlig, også i genitiv.</summary>
    [Theory]
    [InlineData("organisert som kommandittselskap (KS).")]
    [InlineData("eller forkortelsen KS.")]
    [InlineData("kvalitetssikret gjennom KS-ordningen")]
    [InlineData("KS og Arbeids- og velferdsdirektoratet oppnevner ett medlem hver.")]
    public void Kortformen_KS_soekes_ikke_av_taggingen(string tekst)
    {
        Assert.Null(TaggingRegler.Monster(["KS"]));
        var monster = TaggingRegler.Monster(["KS", "Kommunesektorens organisasjon"])!;
        Assert.False(monster.IsMatch(tekst));
        Assert.Equal("Kommunesektorens organisasjon",
            monster.Match("innstilling fra Kommunesektorens organisasjons styre").Groups["form"].Value);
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
    public async Task Geografisk_kommune_tagges_som_omrade_og_ikke_som_klassen()
    {
        await using var db = _fixture.NyDbContext();
        var u = Unik();
        var departement = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Testdepartementet{u}" };
        db.Virksomheter.Add(departement);
        await db.SaveChangesAsync();
        var tekster = new[] { "Kommunene skal rapportere til departementet.", "Den som er bosatt i kommunene Testby og Testvik, kan søke." };
        var (kildeId, _) = await NyRettskildeAsync(db, departement.Navn, tekster);
        // Klassen gjelder bare i testloven, så den ikke kolliderer med en klasse «kommune» fra andre tester.
        var klasse = Nodebegrep("kommune", "klasse");
        klasse.LovkildeId = kildeId;
        db.Begreper.Add(klasse);
        await db.SaveChangesAsync();

        var tjeneste = new TaggingAlleLagTjeneste(db, new VirksomhetOppslagTjeneste(db));
        var rapport = await tjeneste.KjorAsync(true, "test", rettskildeIder: [kildeId]);
        var tagger = await db.TekstTagger.AsNoTracking().Where(t => t.RettskildeId == kildeId).ToListAsync();
        var omrade = await db.Begreper.AsNoTracking().FirstAsync(b => b.OppdagelsesKilde == TaggingAlleLagTjeneste.KommuneomradeKilde);
        Assert.Equal("omrade", omrade.Begrepskategori);
        Assert.Equal("kommune", omrade.Omradetype);
        Assert.Single(tagger, t => t.RefId == klasse.Id && t.QuoteExact == "Kommunene");
        var geo = Assert.Single(tagger, t => t.RefId == omrade.Id);
        Assert.Equal("kommunene", geo.QuoteExact);
        Assert.Equal(TaggLag.Kildedetalj(TaggLag.OmradeKommune), geo.KildeDetalj);
        Assert.Equal(1, rapport.PerLag[TaggLag.OmradeKommune].Nye);

        var igjen = await tjeneste.KjorAsync(true, "test", rettskildeIder: [kildeId]);
        Assert.Equal(0, igjen.NyeTagger);
        Assert.True(igjen.PerLag[TaggLag.OmradeKommune].Fantes >= 1);
        Assert.Equal(0, igjen.PerLag[TaggLag.OmradeKommune].Nye);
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

    /// <summary>De ni feilene i juristrunde 1 (#572) som sperrene skal stoppe, med teksten fra utvalget.</summary>
    [Theory]
    [InlineData("klasse-03", "klasse", "…ylkene Rogaland, Agder, Buskerud, Telemark, Oslo, Akershus, Vestfold og Østfold. Vaksinasjonssonen dekker i tillegg kommunene Sveio og Etne i Vestland fylke og kommunene Elverum, Våler, Åsnes, Grue, Nord-Odal, Sør-Odal, Kongsvinger, Gran, Hamar, Lillehammer, Gjøvik, Ringsaker, Løten, Stange, Nord-Aurdal, Sør-Aurdal, Etnedal, No…", 161, 170)]
    [InlineData("klasse-07", "klasse", "Vestfold tingrett, med rettssted i Tønsberg, som dekker kommunene Færder, Holmestrand, Horten, Larvik, Sandefjord og Tønsberg.", 56, 65)]
    [InlineData("klasse-09", "klasse", "…stasjonsdistrikt med tjenestestedene Mosjøen politistasjon og Grane og Hattfjelldal politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Vefsn, Grane, og Hattfjelldal.", 161, 170)]
    [InlineData("klasse-12", "klasse", "Generalforsamlingen skal holdes i den kommune der selskapet har sitt forretningskontor, med mindre annet er fastsatt i vedtektene. Generalforsamlingen kan holdes et annet sted hvis det er nødvendig av særl…", 38, 45)]
    [InlineData("klasse-18", "klasse", "Sykehjemsplasser eller boform for heldøgns pleie og omsorg etter lov 19. november 1982 nr. 66 om helsetjenesten i kommunene § 1-3 annet ledd nr. 5.", 114, 123)]
    [InlineData("klasse-24", "klasse", "Pærebrannsone Det opprettes en pærebrannsone hvor følgende kommuner eller deler av kommuner inngår:", 83, 91)]
    [InlineData("aktor-25", "aktor", "…t alvorlig skade på pasient eller bruker som følge av tjenesteytelsen eller ved at en pasient eller bruker skader en annen, jf. helsetilsynsloven § 6 og lov om Statens undersøkelseskommisjon for helse- og omsorgstjenesten § 7. Meldeplikten gjelder dersom utfallet er uventet ut fra påregnelig risiko. En kopi av meldingen skal sendes til Statens helsetilsyn.", 161, 222)]
    [InlineData("omrade-21", "omrade", "…gsel | gnr./bnr. 2/3 | Vik kommune | Vedlegg 17\nMøre og Romsdal sivilforsvarsleir, Isfjorden | gnr./bnr. 53/26-28 | Rauma kommune | Vedlegg 18\nKriminalasylet i Trondheim | gnr./bnr. 403/231 | Trondheim kommune | Vedlegg 19\nTrondheim fengsel, Kongens gate avdeling | gnr./bnr. 403/231 og 403/289 | Trondheim kommune | Vedlegg 20\nT…", 161, 170)]
    [InlineData("omrade-24", "omrade", "Høgskolen i Finnmark og Universitetet i Tromsø organiseres fra 1. august 2013 som én institusjon under navnet Universitetet i Tromsø – Norges arktiske universitet.", 12, 20)]
    public void Feilene_fra_juristrunde_1_sperres(string kort, string lag, string tekst, int start, int slutt)
    {
        Assert.False(string.IsNullOrEmpty(kort));
        Assert.NotNull(TaggingRegler.Vurder(lag, tekst[start..slutt], tekst, start, slutt));
    }

    /// <summary>De riktige taggene i juristrunde 1 (#572) for mønsterlagene: sperrene skal ikke stoppe noen av dem.</summary>
    [Theory]
    [InlineData("aktor-01", "aktor", "Kongen kan ved forskrift bestemme at loven skal gjelde for vilkår, avtaler og handlinger som utelukkende har eller er egnet til å ha virkning utenfor riket.", 0, 6)]
    [InlineData("aktor-02", "aktor", "fartøyet må være skriftlig påmeldt til Fiskeridirektoratet.", 39, 58)]
    [InlineData("aktor-04", "aktor", "Lova gjeld frå den tid Kongen fastset. Frå same tid som lova trer i kraft, blir lov 27. november 1992 nr. 112 om gjennomføring i norsk rett av EØS-avtalens vedlegg V punkt 2 (rådsforordning…", 23, 29)]
    [InlineData("aktor-05", "aktor", "…omsette det konkrete næringsmidlet, herunder kosttilskuddet, tilsatt det aktuelle «andre stoffet», i den aktuelle mengden mv., på det norske markedet, fram til Mattilsynet har tatt stilling til meldingen eller søknaden, enten i form av enkeltvedtak eller endringer i vedlegg 3.", 161, 172)]
    [InlineData("aktor-06", "aktor", "Utvalg til å vurdere samlerørledning for gass, oppnevnt med Industridepartementets brev 8. februar 1977.", 60, 81)]
    [InlineData("aktor-07", "aktor", "Kongen kan gi nærmere forskrifter om import, eksport, omsetning, omplassering, utlodning, leie og lån av dyr samt om ervervsmessig ivaretakelse av andres dyr, herunde…", 0, 6)]
    [InlineData("aktor-08", "aktor", "Fiskeridirektoratet kan i vedtaket stille krav til fartøyets egnethet, bemanning, utstyr og fremstilling for kontroll.", 0, 19)]
    [InlineData("aktor-09", "aktor", "Avvises krav om administrativ overprøving, skal Patentstyret tilbakebetale halve gebyret.", 48, 60)]
    [InlineData("aktor-10", "aktor", "Instruksen trer i kraft straks. Samtidig oppheves instruks 3. juni 2004 fra Mattilsynet til Debio for kontroll av primærproduksjon og med pakking, foredling og import av økologiske landbruksvarer.", 76, 87)]
    [InlineData("aktor-11", "aktor", "har vært fulltidsstudent ved høyere utdanning. Det er et vilkår at utdanningsinstitusjonen er godkjent av Lånekassen og kvalifiserer til studielån eller stipend", 106, 116)]
    [InlineData("aktor-12", "aktor", "(4) Luftfartstilsynet kan etter en konkret helhetsvurdering godkjenne annen merking enn det som ellers fremgår av forskriften for ett eller flere konkrete luftfartshinder. Annen mer…", 4, 21)]
    [InlineData("aktor-13", "aktor", "Digitaliserings- og forvaltningsdepartementet avgjer klage over enkeltvedtak fatta av Nasjonal kommunikasjonsmyndigheit.", 0, 45)]
    [InlineData("aktor-14", "aktor", "Ved situasjoner hvor et større antall dyr lider, skal Miljødirektoratet og Mattilsynet varsles. Hjelp etter første ledd skal skje etter anvisning fra Miljødirektoratet.", 54, 71)]
    [InlineData("aktor-15", "aktor", "Enhver som utfører tjeneste eller arbeid for Riksrevisjonen, er inhabil til å delta i utførelsen av Riksrevisjonens revisjonsoppgaver dersom det foreligger særegne forhold som er egnet til å svekke tilliten til at oppgaven vil bli utført på en uavhengig og objektiv måte.", 100, 114)]
    [InlineData("aktor-16", "aktor", "(2) Etter forhåndsmelding til Finanstilsynet kan vedkommende myndigheter i forvalterens hjemstat, i samarbeid med Finanstilsynet, foreta stedlig kontroll i filial etablert i henhold til § 8-2.", 114, 128)]
    [InlineData("aktor-17", "aktor", "…else fra Fiskeridirektoratet. En slik godkjennelse kan skje i form av godkjent ONF-melding i systemet for elektronisk rapportering eller ved godkjent skjema på Fiskeridirektoratets nettsider. Godkjenning gjelder bare frem til fastsatt dato eller ved at fartøyet tas i bruk. Ved behov for forlengelse av fastsatt dato må ny ONF-melding elle…", 161, 180)]
    [InlineData("aktor-18", "aktor", "Loven gjelder fra den tid Kongen bestemmer. Kongen kan sette i kraft de enkelte bestemmelsene i loven til forskjellig tid. Kongen kan gi overgangsbestemmelser.", 123, 129)]
    [InlineData("aktor-19", "aktor", "Ved flyging i strid med forskriftens bestemmelser kan Luftfartstilsynet begrense, midlertidig oppheve eller tilbakekalle luftfartsforetakets godkjenning til å utføre offshore helikopteroperasjoner.", 54, 71)]
    [InlineData("aktor-20", "aktor", "…3 fjerde ledd delegeres til Justisdepartementet. Kongens myndighet etter lov 13. august 1915 nr 5 om domstolene § 105 a første ledd annet punktum delegeres til Justis- og politidepartementet.", 161, 191)]
    [InlineData("aktor-21", "aktor", "…s til den lokale klagenemnda etter bestemmelsene i denne forskriftens kapittel 4. Klagen sendes til fagskolen. Øvrige vedtak etter denne bestemmelsen fattes av Direktoratet for høyere utdanning og kompetanse og kan påklages til den nasjonale klagenemnda etter bestemmelsene i denne forskriftens Kapittel 4. Klagen sendes til Direktoratet for høyere utdanning og kompe…", 161, 208)]
    [InlineData("aktor-22", "aktor", "Politiet kan gje løyve til å erverve, ha, importere, tilverke eller omsette gjenstandar som er nemnde i eller i medhald av § 5 andre og tredje ledd, § 6 andre og tredje…", 0, 8)]
    [InlineData("aktor-23", "aktor", "Nasjonalitetsbeviset skal utleveres til rederen/skipsføreren eller den han har bemyndiget. Dokumentet kan også utleveres gjennom Sjøfartsdirektoratets stasjoner. Befinner skipet seg i utlandet, skal nasjonalitetsbeviset sendes rederen for videresending til skipsfører.", 129, 149)]
    [InlineData("aktor-24", "aktor", "Ved Justis- og beredskapsdepartementets brev 20. mai 2015 nr. 522 ble myndigheten til å fastsette nærmere regler om uniform delegert fra departementet til Politidirektoratet. Myndigheten til å bestemme hvilke grader det skal være ble imidlertid ikke delegert.", 155, 173)]
    [InlineData("generisk-01", "generisk", "Virksomheten skal informere departementet om vesentlige avvik i forhold til vedtatte planer eller tildelingsbrev straks virksomheten får kjennskap til slike avvik. Virksomheten skal videre fremme forsl…", 28, 41)]
    [InlineData("generisk-03", "generisk", "…mmunene kan finansiere tiltak og programmer i egen regi, utarbeide egne tilskuddsordninger og medfinansiere nasjonale eller regionale prosjekter og programmer. Fylkeskommunen kan unntaksvis tildele enkelttilskudd ved særskilt å navngi mottakeren i vedtak fattet av fylkestinget. Forvalter skal rapportere på lik linje med øvrige tilsk…", 161, 175)]
    [InlineData("generisk-04", "generisk", "Departementet kan videre gi forskrift om lovens anvendelse på Svalbard, herunder fastsette særlige regler av hensyn til stedlige forhold.", 0, 13)]
    [InlineData("generisk-05", "generisk", "…nnlate å åpne for fiske i deler av vassdrag dersom fiskerettshaver bryter eller unnlater å følge opp brudd på bestemmelser som nevnt i annet punktum om fisket. Departementet kan gi forskrift om utøvelsen av fellesforvaltningen, samt om oppfølging av brudd på fellesforvaltningens bestemmelser.", 161, 174)]
    [InlineData("generisk-06", "generisk", "Fiskeridirektoratet og fylkeskommunene står for den offentlige utlysingen av produksjonskapasiteten. Utlysningsteksten publiseres på det tidspunkt departementet bestemmer.", 147, 160)]
    [InlineData("generisk-07", "generisk", "Det departementet som helselovgivningen hører under gir alminnelige bestemmelser om utstedelse av resept og kan fastsette at resept på spesielt nevnte legemidler skal oppbevares…", 4, 17)]
    [InlineData("generisk-08", "generisk", "…. Private barnehager skal i tillegg rapportere slike tjenestedata til kommunen. Tjenestedataene skal ikke inneholde direkte identifiserbare personopplysninger. Departementet kan gi forskrift om rapportering av tjenestedata og om Utdanningsdirektoratets behandling av disse.", 161, 174)]
    [InlineData("generisk-09", "generisk", "Frittståande skolar kan organisere særskilt opplæringstilbod for nykomne elevar i eigne grupper eller klassar når det ligg føre vedtak frå kommunen eller fylkeskommunen om slik organisering, og om at den private skolen kan gi slikt opplæringstilbod. Frittståande skolar som vil gi enkeltelevar slikt opplæringstilbod, må gi komm…", 154, 168)]
    [InlineData("generisk-10", "generisk", "Departementet skal sende melding til registeret om nye rapporteringsplikter og om endringer i gjeldende rapporteringsplikter. Departementet kan gi forskrift om hvordan meldingen skal gis, hvilke opplysninger som skal gis i meldingen, og hvordan registeret skal behandle opplysningene.", 126, 139)]
    [InlineData("generisk-11", "generisk", "(3) Departementet kan fastsette utfyllende forskrifter til bestemmelsen her.", 4, 17)]
    [InlineData("generisk-12", "generisk", "Departementet kan gi forskrift om lovens anvendelse for utsendte arbeidstakere, jf. arbeidsmiljøloven § 1-7.", 0, 13)]
    [InlineData("generisk-13", "generisk", "(8) Departementet kan gi forskrift til utfylling av denne paragrafen og fastsette nærmere vilkår for å få støtte. Departementet kan også gi nærmere bestemmelser om beregning av …", 4, 17)]
    [InlineData("generisk-14", "generisk", "…olen bør utveksle kunnskap og informasjon som utgangspunkt for samarbeid om tilbudet til de eldste barna i barnehagen, deres overgang til og oppstart i skolen. Barnehagen må ha samtykke fra foreldrene for å dele opplysninger om enkeltbarn med skolen.", 161, 171)]
    [InlineData("generisk-15", "generisk", "I områder som reguleres til virksomhet hvor sprinkling er aktuelt, skal kommunen sørge for at det er tilstrekkelig vannforsyning til å dekke behovet.", 72, 80)]
    [InlineData("generisk-16", "generisk", "Departementet kan fastsette endringer i denne forskriften.", 0, 13)]
    [InlineData("generisk-17", "generisk", "Departementet tildeler tilskuddsmidler til fylkeskommunen som tilskudd uten krav om tilbakebetaling. Fylkeskommunen kan dermed disponere midlene uavhengig av bevilgningsår, og det fremgår av statsbudsjettet hvorvidt m…", 43, 57)]
    [InlineData("generisk-18", "generisk", "…der av trygdens midler. Om det skal betales renter og i tilfelle fra hvilken tid og etter hvilken rentesats, avgjøres av Krigsskadeskipnaden med godkjenning av departementet. På samme måte kan fastsettes at det skal betales tillegg til eller gjøres fradrag i erstatningen på grunn av endring i prisnivået. Er en trygds midler ikke ti…", 161, 174)]
    [InlineData("generisk-19", "generisk", "Kommunen og fylkeskommunen skal sørgje for at alle elevar har ein kontaktlærar. Kontaktlæraren har eit særleg ansvar for eleven, for kontakten med heimen og for adminis…", 0, 8)]
    [InlineData("generisk-20", "generisk", "Barnehagen skal være en arena for daglig fysisk aktivitet og fremme barnas bevegelsesglede og motoriske utvikling. Måltider og matlaging i barnehagen skal gi barna et gru…", 0, 10)]
    [InlineData("generisk-21", "generisk", "Overdragelse av rettighetshavers eiendomsrett til faste innretninger kan ikke skje uten departementets samtykke.", 88, 101)]
    [InlineData("generisk-22", "generisk", "Ekteskap etter første ledd bokstav d skal likevel anerkjennes der dette er påkrevd etter EØS-avtalen. Departementet kan gi forskrift om anerkjennelse etter første punktum.", 102, 115)]
    [InlineData("generisk-23", "generisk", "(2) Departementet kan i forskrift gi nærmere regler om forbud mot å ha ledelsesfunksjon.", 4, 17)]
    [InlineData("generisk-24", "generisk", "Departementet kan gi forskrift om forbrukskontroll og forbruksgrensen etter andre ledd.", 0, 13)]
    [InlineData("generisk-25", "generisk", "Treffer departementet bestemmelse om at det skal anvendes sikring, behandles saken deretter som vanlig sikringssak.", 8, 21)]
    [InlineData("klasse-01", "klasse", "Statens helsetilsyn har det overordnede faglige tilsynet med barnevernsvirksomheten i de enkelte kommuner og med barnevernsinstitusjoner, sentre for foreldre og barn og omsorgssentre for enslige mindreårige asylsøkere, samt med andre statlige tjenester og tiltak et…", 97, 105)]
    [InlineData("klasse-02", "klasse", "Kravet til revisjon gjelder ikke for fylkeskommuner og kommuner som mottar under kr 500 000 i samlet tilskudd. Dersom det samlede tilskuddet er på kr 500 000 eller mer, må regnskapet være revidert av kommunerevisjonen eller…", 55, 63)]
    [InlineData("klasse-04", "klasse", "Departementene er ansvarlige for leieforhold som de selv eller underliggende virksomheter inngår i markedet.", 0, 14)]
    [InlineData("klasse-05", "klasse", "…r i fare, kan bestemmelsene i denne del av loven og gjeldende vedtak om forskudd på og endelig utskriving av trygdeavgift, skatt til staten, fylkeskommunene og kommunene fravikes ved beslutning av Kongen, når det finnes nødvendig for å lette gjennomføringen av utskriving, betaling, innkreving eller fordeling av forskudd på skat…", 161, 170)]
    [InlineData("klasse-06", "klasse", "Fylkeskommunene har ansvar for å tildele tilskudd og skal ved tildelinger fastsette eventuelt øvrige vilkår som er nødvendig for å sikre at bevilgningene blir brukt i samsvar …", 0, 15)]
    [InlineData("klasse-08", "klasse", "kommunene til å forebygge brann", 0, 9)]
    [InlineData("klasse-10", "klasse", "den del av privat tjenesteyters virksomhet som finansieres gjennom avtale med staten, regionale helseforetak, helseforetak, fylkeskommune eller kommune om driftstilskudd eller kjøp av helse- og omsorgstjenester", 110, 122)]
    [InlineData("klasse-11", "klasse", "kommune, i forbindelse med behandling av søknad om startlån eller søknad om endring av vilkår for innvilget startlån,", 0, 7)]
    [InlineData("klasse-13", "klasse", "…sjon. Her er begrepet attestasjon endret og begrepet registrert revisor tatt ut i tråd med lov om revisjon og revisorer. I punkt 6.4.1 Tilskudd til kommuner og fylkeskommuner er beløpsgrensen hevet og ordlyden er justert for å tydeliggjøre bestemmelsen.", 161, 175)]
    [InlineData("klasse-14", "klasse", "Forskriften gjelder for kommuner som finansierer oppgaver nevnt i havne- og farvannsloven § 36 med farvannsavgift.", 24, 32)]
    [InlineData("klasse-15", "klasse", "Registrerte tros- og livssynssamfunn kan kreve tilskudd fra staten. Tilskuddet skal være av en slik størrelse at det per medlem om lag svarer til statens og kommunenes tilskudd til Den norske kirke per medlem.", 157, 166)]
    [InlineData("klasse-16", "klasse", "…første og annet ledd gjelder for all kommunal og fylkeskommunal eiendom, herunder eiendom tilhørende selskap som eies fullt ut av én eller flere kommuner eller fylkeskommuner i fellesskap.", 161, 175)]
    [InlineData("klasse-17", "klasse", "Ved endringene har departementene, og statsrådene i de departementene som har to statsråder, forvaltningsanvar for lover i samsvar med vedlagte forslag.", 19, 33)]
    [InlineData("klasse-19", "klasse", "… statsforvalteren eller en annen statlig tilsynsmyndighet vedtar pålegg om retting etter første ledd eller annen reaksjon hjemlet i lov mot en kommune eller en fylkeskommune, skal tilsynsmyndigheten vurdere virkningene for kommunens eller fylkeskommunens øvrige virksomhet.", 161, 174)]
    [InlineData("klasse-20", "klasse", "Justis- og beredskapsdepartementet kan ved behov og i samråd med andre aktuelle departementer, endre sammensetningen av redningsledelsen.", 80, 93)]
    [InlineData("klasse-21", "klasse", "…partementet tildeler tilskuddsmidlene til fylkeskommunene som tilskudd uten krav om tilbakebetaling innenfor de økonomiske rammene Stortinget fastsetter årlig. Fylkeskommunene kan dermed disponere midlene uavhengig av bevilgningsår. Fylkeskommunene har ansvaret for forvaltning av ordningen. Bruken av tilskuddsmidler skal være i tråd …", 161, 176)]
    [InlineData("klasse-22", "klasse", "Regionale helseforetak inngår avtale med båteier i forhold til fastsatt plan jf. § 2. Regionale helseforetak forestår det økonomiske oppgjøret overfor båteierne. Godtgjørelsen til bå…", 0, 22)]
    [InlineData("klasse-23", "klasse", "Kommunene og fylkeskommunene utøver sitt selvstyre innenfor nasjonale rammer. Begrensninger i det kommunale og fylkeskommunale selvstyret må ha hjemmel i lov.", 13, 28)]
    [InlineData("klasse-25", "klasse", "staten, fylkeskommune eller kommune.", 28, 35)]
    [InlineData("rolle-01", "rolle", "Forsvarsombudet utgjør full stilling. Lønn til forsvarsombudet og godtgjørelse for nemndsmedlemmene fastsettes av Stortinget.", 47, 62)]
    [InlineData("rolle-02", "rolle", "Nemnda kan ikke treffe avgjørelser med mindre minst fire medlemmer er til stede. Ved stemmelikhet i nemndas møter er forsvarsombudets stemme avgjørende. Ved forsvarsombudets fravær ledes nemndas møte av nestleder.", 157, 172)]
    [InlineData("rolle-03", "rolle", "Kommunen er lokal barnehagemyndighet. Kommunen skal gi veiledning om og påse at barnehagene drives i samsvar med bestemmelsene i denne loven med forskrifter, med unntak av bestemmelsene i kapittel…", 12, 36)]
    [InlineData("rolle-04", "rolle", "Ombudsnemnda skal bestå av syv medlemmer, som alle oppnevnes av Stortinget. Ett av medlemmene oppnevnes til Stortingets forsvarsombud (forsvarsombudet) og er leder av nemnda, og en annen oppnevnes til nestleder.", 135, 150)]
    [InlineData("rolle-05", "rolle", "Nemnda kan ikke treffe avgjørelser med mindre minst fire medlemmer er til stede. Ved stemmelikhet i nemndas møter er forsvarsombudets stemme avgjørende. Ved forsvarsombudets fravær ledes nemndas møte av nestleder.", 117, 132)]
    [InlineData("rolle-06", "rolle", "Forsvarsombudet utgjør full stilling. Lønn til forsvarsombudet og godtgjørelse for nemndsmedlemmene fastsettes av Stortinget.", 0, 15)]
    [InlineData("rolle-07", "rolle", "Ombudsnemnda skal gi Stortinget årlig melding om sin virksomhet. Meldingen bør gjøre rede for utviklingstrekk og de konkrete anbefalinger forsvarsombudet har kommet med i løpet av året. Meldingen skal gis innen 1. april hvert år og omfatte virksomheten i perioden 1. januar til 31. desember det foregående året. M…", 138, 153)]
    [InlineData("omrade-02", "omrade", "…n forutsetning at søker i hovedsak holder til og har sitt virke i Norge. Når det anses som rimelig, kan det gjøres unntak fra regelen om å holde til og virke i Norge.", 161, 166)]
    [InlineData("omrade-03", "omrade", "…en skal være fanget rundt Lofoten og Vesterålen, levert til mottak i Lofoten og naturtørket, sortert og pakket i Lofoten. Lofoten består av kommunene Flakstad, Moskenes, Røst, Vestvågøy, Værøy og Vågan.", 161, 169)]
    [InlineData("omrade-04", "omrade", "Øen Jan Mayen er en del av Kongeriket Norge.", 38, 43)]
    [InlineData("omrade-05", "omrade", "Det er bare tillatt å fange anadrome laksefisk som er minst 35 centimeter. I Nordland, Troms og Finnmark er det likevel tillatt å fange sjøørret og sjørøye som er minst 30 centimeter.", 87, 92)]
    [InlineData("omrade-06", "omrade", "Foretak med hovedsete i en annen EØS-stat som etter finansforetaksloven § 5-5 kan drive grensekryssende utlånsvirksomhet i Norge i henhold til direktiv 2013/36/EU (CRD IV) vedlegg I punkt 2, kan etter søknad tildeles en andel av garantiordningens samlede ramme. Eksfin mottar søknader og …", 123, 128)]
    [InlineData("omrade-07", "omrade", "Medieregion Vestlandet består av Sogn og Fjordane bortsett fra Eid, Hornindal, Selje, Stryn og Vågsøy kommuner, og Hordaland bortsett fra Bømlo, Sveio og Etne kommuner.", 154, 158)]
    [InlineData("omrade-08", "omrade", "… ivaretar sivilrettslige gjøremål for kommunene Horten, Holmestrand, Tønsberg, Færder, Larvik, Sandefjord, Skien, Porsgrunn, Bamble, Siljan, Kragerø, Nissedal, Drangedal, Midt-Telemark, Nome, Kviteseid, Seljord, Vinje, Tokke, Fyresdal, Notodden, Hjartdal, Tinn, Drammen, Lier, Øvre Eiker, Kongsberg, Flesberg, Rollag, Nore og Uvd…", 161, 170)]
    [InlineData("omrade-09", "omrade", "Ved første gangs markedsføring i Norge skal aerosolbeholdere være konstruert, produsert, fylt, kontrollert og merket i samsvar med kravene i denne forskriften, senest 1. januar 1997.", 33, 38)]
    [InlineData("omrade-10", "omrade", "Import av uslepne diamanter til Norge er bare tillatt i de tilfeller der:", 32, 37)]
    [InlineData("omrade-11", "omrade", "…kattilsynet for sikkerhetsstilleren og sikkerhetsstillelse for personer med utenlandsk advokatbevilling som skal opptre som prosessfullmektig eller forsvarer i Norge.", 161, 166)]
    [InlineData("omrade-12", "omrade", "Loven gjelder fra den tiden Kongen bestemmer. Kongen kan bestemme at loven skal gjøres gjeldende for ulike deler av Svalbard til ulik tid.", 116, 124)]
    [InlineData("omrade-14", "omrade", "Forskrifter med hjemmel i helsepersonelloven som gjelder for Svalbard, er", 61, 69)]
    [InlineData("omrade-15", "omrade", "…Norge. Loven gjelder også for utenlandske statsborgere som på grunn av arbeid, utdanning, ekteskap, slektskap eller andre forhold har en særlig tilknytning til Norge, eller som har kommet til landet av politiske eller humanitære grunner, eller som deltar i særskilte utdanningsprogram som er godkjent av departementet.", 161, 166)]
    [InlineData("omrade-17", "omrade", "Russiske borgere som er bosatte i Barentsregionen, og som pendler for deltidsarbeid i virksomhet i Nordland, Troms eller Finnmark, kan få oppholdstillatelse for deltidsarbeid, det vil si 80 prosent stilling eller lavere. Det er et vilkår at det foreligger godkjenning eller autorisasjon fr…", 121, 129)]
    [InlineData("omrade-18", "omrade", "disse pengene eller formuesgodene er nødvendige for avhending eller overføring av verdipapirer fra en enhet som er etablert i Norge eller EU, og som kontrolleres eller tidligere har vært kontrollert av VTB Bank,", 126, 131)]
    [InlineData("omrade-19", "omrade", "(2) Departementet gir forskrift om adgangen for personer med utenlandsk advokatbevilling til å utøve advokatvirksomhet i Norge på permanent basis og om Advokattilsynets saksbehandling ved behandling av saker etter første ledd.", 121, 126)]
    [InlineData("omrade-20", "omrade", "…liemedlemmet ikke være den EØS- eller EFTA-arbeidstakeren som gir grunnlaget for retten til lån og stipend. Søkeren skal enten bo sammen med familiemedlemmet i Norge når utdanningen starter, eller ha bodd sammen med familiemedlemmet i minst 2 år i Norge eller i utlandet. Søkeren skal ha norskkunnskaper på nivå B1 etter Det …", 161, 166)]
    [InlineData("omrade-23", "omrade", "…testedene Sandnes politistasjon, Sola politistasjon og Stavanger lufthavn politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Sandnes, Sola og Gjesdal. Namsfogden i Stavanger-Sandnes ivaretar sivilrettslige gjøremål for kommunene Sandnes, Sola, Gjesdal, Stavanger, Randaberg og Kvitsøy.", 161, 168)]
    [InlineData("omrade-25", "omrade", "…Lærdal i Vestland og alle kommuner i Trøndelag med unntak av kommuner som inngår i region A og B.\nSone B1 | Kommunene Kinn, Gulen, Solund, Hyllestad, Høyanger, Vik, Sogndal, Aurland, Lærdal, Årdal, Luster, Askvoll, Fjaler, Sunnfjord, Bremanger, Stad, Gloppen og Stryn i Vestland.\nSone B2 | Følgende kommuner i Møre og Romsd…", 161, 164)]
    public void De_riktige_fra_juristrunde_1_sperres_ikke(string kort, string lag, string tekst, int start, int slutt)
    {
        Assert.False(string.IsNullOrEmpty(kort));
        Assert.Null(TaggingRegler.Vurder(lag, tekst[start..slutt], tekst, start, slutt));
    }

    /// <summary>Feilene i juristrunde 2 (#574) som de nye reglene skal fange, med teksten fra utvalget.</summary>
    [Theory]
    [InlineData("klasse-02", "klasse", "Oslo politidistrikt med geografisk ansvarsområde for følgende kommuner:", 62, 70)]
    [InlineData("klasse-06", "klasse", "grågås unntatt i de kommuner som frem til 1. januar 2020 tilhørte Finnmark fylke", 20, 28)]
    [InlineData("klasse-08", "klasse", "Når det gjelder de franske oversjøiske departementene Guadeloupe, Fransk Guyana, Martinique og Mayotte, skal vedkommende myndighet gjennomføre regelmessige inspeksjoner av husdyrlokalene for dyr som skal bringes i…", 39, 53)]
    [InlineData("klasse-18", "klasse", "… det aktuelle grunnlagsår, datert og signert av lederen for lokallaget, eller av to av styrets medlemmer. Rapporten skal inneholde opplysninger om lagets navn, kommune- og fylkestilhørighet, dato for valg av styre, styrets funksjonsperiode, navn på styrets medlemmer pr. 31. desember i grunnlagsåret og en bekreftelse på at det…", 161, 168)]
    [InlineData("klasse-20", "klasse", "Store slakterianlegg, tilskuddssats per kommune per dyr\nFylke/kommune | GRIS | SMÅFE | STORFE\nOSLO\n0301 | Oslo | 0,00 | 0,00 | 0,00\nROGALAND\n1101 | Eigersund | 33,78 | 41,93 | 0,00\n1103 | Stavanger | 0,00 | …", 40, 47)]
    [InlineData("klasse-23", "klasse", "Kysten i Oslo, Viken, Vestfold og Telemark er sentrale områder med særlig stort press på arealene. Dette gjelder følgende kommuner:", 122, 130)]
    [InlineData("omrade-02", "omrade", "dette landet har en avtale med Norge om automatisk utveksling av land-for-land-rapporter for skatteformål, med virkning ved utløpet av rapporteringsåret etter skatteforvaltningsloven § 8-12 første…", 31, 36)]
    [InlineData("omrade-04", "omrade", "…i Russland før 31. januar 2023, og som eies av eller, alene eller i fellesskap, kontrolleres av en juridiske person som er etablert eller stiftet i henhold til Norges eller en EU-medlemsstats lovgivning.", 161, 166)]
    [InlineData("omrade-12", "omrade", "Voss politistasjonsdistrikt med tjenestestedene Voss politistasjon og Osterøy politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene …", 0, 4)]
    [InlineData("omrade-20", "omrade", "Nord-Troms politistasjonsdistrikt med tjenestestedene Nordreisa og Kvænangen politistasjon (Storslett), Skjervøy politistasjon og Lyngen politistasjon. Lensmannsdistriktet ivaretar politimessige gjøremål for kommunene Nordreisa, Kvænangen, Skjervøy, Storfjord, Lyngen og Kåfjord", 130, 136)]
    [InlineData("omrade-23", "omrade", "Høgskolen i Oslo og Akershus, Arbeidsforskningsinstituttet AS og Norsk institutt for forskning om oppvekst, velferd og aldring organiseres fra 1. januar 2014 som én institusjon under navne…", 20, 28)]
    [InlineData("omrade-25", "omrade", "…oven (jfr § 1-5 i loven) i lengre tid enn han eller hun har vært omfattet av trygdelovgivninga i noe annet EØS-land. Dersom trygdeperiodene er like lange, skal Norge yte barnetillegget dersom vedkommende sist var medlem av folketrygden.", 161, 166)]
    public void Feilene_fra_juristrunde_2_fanges(string kort, string lag, string tekst, int start, int slutt)
    {
        Assert.False(string.IsNullOrEmpty(kort));
        Assert.NotNull(TaggingRegler.Vurder(lag, tekst[start..slutt], tekst, start, slutt));
    }

    /// <summary>De riktige klasse- og områdetaggene i juristrunde 2 (#574): ingen regel skal stoppe dem.</summary>
    [Theory]
    [InlineData("klasse-01", "klasse", "Fylkestinget skal ha minst 19 medlemmer i fylkeskommuner som ikke har over 150 000 innbyggere.", 42, 56)]
    [InlineData("klasse-03", "klasse", "Det kan gis tilskudd til tiltak som bidrar til å oppfylle formålet med tilskuddsordningen. Fylkeskommuner, kommuner, museer, organisasjoner, bedrifter og privatpersoner kan søke tilskudd etter ordningen.", 107, 115)]
    [InlineData("klasse-04", "klasse", "…ng av akvakulturtillatelse, herunder krav til søknad og kriterier for innvilgelse av søknad og gi nærmere bestemmelser om hvilke søknader som skal behandles av fylkeskommunene.", 161, 176)]
    [InlineData("klasse-05", "klasse", "…ltatoppnåelse. Tilskuddsmottaker skal redegjøre for og begrunne endringer, og eventuelt legge frem oppdatert prosjektbeskrivelse og budsjett. Miljødirektoratet/statsforvalter avgjør om endringene kan godkjennes.", 161, 175)]
    [InlineData("klasse-09", "klasse", "(1) Bestemmelsene i denne forskrift § 2-5 gjelder for kommuner og fylkeskommuner som både omsetter kraft ervervet i henhold til vilkår for konsesjon (konsesjonskraft), jf. vannfallrettighetsloven § 19 og vassdragsreguleringsloven § 22, og d…", 66, 80)]
    [InlineData("klasse-10", "klasse", "Fylkeskommuner, kommuner, Longyearbyen lokalstyre, museer, organisasjoner, bedrifter og privatpersoner kan søke tilskudd etter ordningen.", 0, 14)]
    [InlineData("klasse-11", "klasse", "I forklaringene til statsregnskapet må departementene vise til hjemmelsgrunnlaget og påvise at de foretatte disposisjonene ligger innenfor fullmaktene. Forklaringene til statsregnskapet sendes Riksrevisjonen med k…", 39, 53)]
    [InlineData("klasse-12", "klasse", "En kommune har namsmyndighet etter bestemmelsene i avsnittet her for krav den har på", 3, 10)]
    [InlineData("klasse-13", "klasse", "(5) Fritatt for skatt til kommune og fylkeskommune er eierinntekt til personlig skattyter. Som eierinntekt anses utbytte og annen inntekt som skal oppreguleres etter § 5-22 annet ledd tredje pu…", 26, 33)]
    [InlineData("klasse-14", "klasse", "kommunens administrasjonssjef (medlemmene av kommunerådet i kommuner med et parlamentarisk styringssystem) og andre kommunale tjenestemenn som tar direkte del i forberedelsen eller gjennomføringen av valget.", 60, 68)]
    [InlineData("klasse-15", "klasse", "(2) Statens vegvesen, fylkeskommunene, kommunene og statlig utbyggingsselskap for veg skal stille krav til sikkerhet og beskyttelse, inkludert tilgangsstyring, i henhold til sikkerhetsstandarder og…", 22, 37)]
    [InlineData("klasse-16", "klasse", "…fremt ansvaret ikke skyldes forhold på foretakets side. Regressen er begrenset til det vedkommende har mottatt. Krav etter dette leddet gjøres gjeldende for de alminnelige domstoler.", 161, 182)]
    [InlineData("klasse-17", "klasse", "Miljødirektoratet eller statsforvalter kan", 24, 38)]
    [InlineData("klasse-19", "klasse", "Miljødirektoratet eller statsforvalter kan kontrollere at tilskuddsmottaker oppfyller kravene i forskriften og tilskuddsvedtaket, at opplysningene i søknaden er riktige og at organisasjonen drives i…", 24, 38)]
    [InlineData("klasse-21", "klasse", "…ninger og redusert transportbehov. Planleggingen skal legge til rette for tilstrekkelig boligbygging og næringsutvikling, med vekt på gode regionale løsninger. Kommunene skal ha handlingsrom til å kunne bestemme hvor nye boliger skal bygges ut fra lokale forutsetninger. Områdene og handlingsrommet er beskrevet i kapittel 5.", 161, 170)]
    [InlineData("klasse-22", "klasse", "Pengekrav mot en kommune, fylkeskommune, et interkommunalt selskap, regionalt helseforetak eller helseforetak kan ikke tvangsfullbyrdes etter kapittel 7, jf. kommuneloven § 29-1, lov om interkommunal…", 26, 39)]
    [InlineData("klasse-24", "klasse", "Fylkeskommunene kan finansiere tiltak og programmer i egen regi, utarbeide egne tilskuddsordninger og medfinansiere nasjonale eller regionale prosjekter og programmer. Fylkesk…", 0, 15)]
    [InlineData("omrade-01", "omrade", "…og Kviteseid | 3\nTinn, Hjartdal, Seljord, Nissedal, Fyresdal, Tokke og Vinje | 2\nAgder\nRisør, Grimstad, Arendal, Tvedestrand, Lillesand, Kristiansand, Farsund, Flekkefjord, Lindesnes og Lyngdal | 4\nGjerstad, Vegårdshei, Froland, Birkenes, Åmli, Iveland, Evje og Hornnes, Bygland Vennesla, Åseral, Hægebostad, Kvinesdal og Sirdal | …", 161, 172)]
    [InlineData("omrade-03", "omrade", "… | Alpeasal; Mougeot's Whotebeam\nViolaceae | Fiolfamilien; Violet family\nViola odorata L. | Marsfiol; Sweet Violet | Krav om tillatelse gjelder kun i Akershus, Buskerud, Hedmark, Hordaland, Nord-Trøndelag, Oppland, Oslo, Sogn og Fjordane, Sør-Trøndelag, Telemark, Vestfold og Østfold fylker.", 161, 169)]
    [InlineData("omrade-06", "omrade", "personer som er frivillige medlemmer av norsk folketrygd og som arbeider i internasjonale organisasjoner, uavhengig av om de er skattepliktig som bosatt i Norge.", 155, 160)]
    [InlineData("omrade-07", "omrade", "Fenalår fra Norge skal være produsert, bearbeidet og foredlet i Norge.", 64, 69)]
    [InlineData("omrade-08", "omrade", "Med riket menes i forskotteringsloven og i forskriften her Norge, unntatt Svalbard, Jan Mayen og norske biland.", 59, 64)]
    [InlineData("omrade-09", "omrade", "…4 | Aremark | 91,73 | 74,03 | 679,63\nAKERSHUS\n3201 | Bærum | 0,00 | 0,00 | 0,00\n3203 | Asker | 0,00 | 0,00 | 0,00\n3205 | Lillestrøm | 0,00 | 0,00 | 0,00\n3207 | Nordre Follo | 0,00 | 0,00 | 0,00\n3209 | Ullensaker | 0,00 | 0,00 | 0,00\n3212 | Nesodden | 0,00 | 60,53 | 322,95\n3214 | Frogn | 0,00 | 0,00 | 0,00\n3216 | Vestby | 0,00 | 0,…", 161, 173)]
    [InlineData("omrade-10", "omrade", "…ndlingen deltar ikke det siste styremedlemmet valgt av fylkestinget dersom saken gjelder endret bruk av utmark i Karasjok, Kautokeino, Nesseby, Porsanger eller Tana kommuner. Gjelder saken endret bruk av utmark i resten av Finnmark, deltar ikke det siste styremedlemmet valgt av Sametinget som ikke representerer reindriften…", 161, 165)]
    [InlineData("omrade-11", "omrade", "…ordre Land, Gjøvik, Lillehammer, Gausdal, Øyer, Ringebu, Sør-Fron, Etnedal, Sør-Aurdal, Nord-Aurdal, Vestre Slidre, Øystre Slidre, Vang, Nord-Fron, Sel, Dovre, Lesja, Vågå, Lom og Skjåk.", 161, 166)]
    [InlineData("omrade-13", "omrade", "…ed tjenestested Etne og Vindafjord politistasjon (Ølen). Politistasjonsdistriktet ivaretar politimessige og sivilrettslige gjøremål for kommunene Vindafjord og Etne.", 161, 165)]
    [InlineData("omrade-14", "omrade", "Lov 27. juni 2003 nr. 64 om alternativ behandling av sykdom mv. gjelder for Svalbard.", 76, 84)]
    [InlineData("omrade-15", "omrade", "…and | 322,87 | 46,25 | 245,14\n3449 | Sør-Aurdal | 0,00 | 45,35 | 330,16\n3450 | Etnedal | 0,00 | 44,16 | 314,29\n3451 | Nord-Aurdal | 232,55 | 0,00 | 0,00\n3452 | Vestre Slidre | 0,00 | 50,39 | 415,38\n3453 | Øystre Slidre | 225,03 | 45,85 | 374,41\n3454 | Vang | 211,42 | 61,35 | 558,81\nVESTFOLD\n3901 | Horten | 0,00 | 73,93 | 568,32\n390…", 161, 174)]
    [InlineData("omrade-16", "omrade", "er født i Norge eller", 10, 15)]
    [InlineData("omrade-17", "omrade", "…en nærmere angitt straff, i samsvar med denne loven og vedkommende norske straffebud (som rammer forholdet eller ville ha rammet det om det hadde funnet sted i Norge).", 161, 166)]
    [InlineData("omrade-18", "omrade", "Ved flyging til Svalbard skal første landing skje på Svalbard lufthavn, Longyear. Ved flyging fra Svalbard skal siste avgang skje fra samme lufthavn. Luftfartsverket kan i særlige tilfelle gjøre unntak fra denne bestemmelse.", 98, 106)]
    [InlineData("omrade-19", "omrade", "En utenlandsk statsborger som har beskyttelse i Norge og som ikke mottar introduksjonsstønad etter integreringsloven, har rett til lån og stipend som flyktningstipend.", 48, 53)]
    [InlineData("omrade-21", "omrade", "…omfattes av skatteloven § 7-3) skal det ikke foretas noen generell økning av formuesverdiene for inntektsåret 2025. Dette gjelder også for fritidseiendommer på Svalbard og i utlandet.", 161, 169)]
    [InlineData("omrade-22", "omrade", "(1) Personlig skattyter som etter § 3-1 er skattemessig bosatt i en kommune i Finnmark fylke eller kommunene Karlsøy, Kvænangen, Kåfjord, Lyngen, Nordreisa, Skjervøy og Storfjord i Troms fylke, og som får fastsatt personfradrag etter § 15-4, skal…", 78, 86)]
    [InlineData("omrade-24", "omrade", "Alle bulkskip, uansett flagg, som anløper en terminal i Norge for lasting eller lossing av faste bulklaster,", 56, 61)]
    public void De_riktige_fra_juristrunde_2_beholdes(string kort, string lag, string tekst, int start, int slutt)
    {
        Assert.False(string.IsNullOrEmpty(kort));
        Assert.Null(TaggingRegler.Vurder(lag, tekst[start..slutt], tekst, start, slutt));
    }

    /// <summary>De riktige geografiske kommunetaggene i juristrunde 2 (#574) er fortsatt geografiske.</summary>
    [Theory]
    [InlineData("omrade-kommune-01", "klasse", "Vest-Lofoten politistasjonsdistrikt med tjenestested Vest-Lofoten politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Vestvågøy, Flakstad og Moskenes.", 142, 151)]
    [InlineData("omrade-kommune-02", "klasse", "…istasjon, Båtsfjord politistasjon, Vadsø politistasjon, Vardø politistasjon og Tana politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Berlevåg, Båtsfjord, Nesseby, Sør-Varanger, Tana, Vadsø og Vardø.", 161, 170)]
    [InlineData("omrade-kommune-03", "klasse", "Nord-Østerdal politistasjonsdistrikt med tjenestested Tynset politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Tynset, Os, Tolga, Alvdal, Folldal og Rendalen.", 137, 146)]
    [InlineData("omrade-kommune-04", "klasse", "Tromsø politistasjonsdistrikt med tjenestested Tromsø politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Tromsø og Karlsøy.", 130, 139)]
    [InlineData("omrade-kommune-06", "klasse", "Kommunen skal sørge for at personer som oppholder seg i kommunen, tilbys nødvendige helse- og omsorgstjenester.", 56, 64)]
    [InlineData("omrade-kommune-08", "klasse", "kommunene Vanylven, Surnadal og Aure i Møre og Romsdal fylke,", 0, 9)]
    [InlineData("omrade-kommune-09", "klasse", "…kriften, kan geitemelkkvote, eller produksjon på slik kvote, ikke flyttes til kommuner uten geitemelkkvote fra før. Geitemelkkvoter kan heller ikke flyttes til kommunene Indre Fosen, Namsskogan, Røyrvik og Ås.", 161, 170)]
    [InlineData("omrade-kommune-11", "klasse", "området som består av Rogaland og kommunene Sveio og Etne i Hordaland.", 34, 43)]
    [InlineData("omrade-kommune-12", "klasse", "Innenfor rammene av § 10 er jakt på og fangst av bever tillatt dersom kommunen har gitt forskrift som åpner for slik jakt og fangst i hele eller deler av kommunen. Kommunen kan fastsette kvoter for uttaket.", 154, 162)]
    [InlineData("omrade-kommune-13", "klasse", "…ööndelagen fylhke/Trøndelag fylke har rettskretsen Trøndelag tingrett, med rettssteder i Brekstad, Nåavmesjenjaelmie/Namsos, Steinkjer og Trondheim, som dekker kommunene Flatanger, Frosta, Frøya, Grong, Heim, Hitra, Holtålen, Høylandet, Inderøy, Indre Fosen, Leka, Levanger, Lierne, Malvik, Melhus, Meråker, Midtre Gauldal, Nåavm…", 161, 170)]
    [InlineData("omrade-kommune-14", "klasse", "Kommunestyret kan bestemme at forskriften, eller enkelte bestemmelser i forskriften, ikke skal gjelde deler av kommunens sjøområde og havner innenfor samme område. Slik begrensning må godkjennes av Kystverkets hovedkontor.", 111, 119)]
    [InlineData("omrade-kommune-15", "klasse", "Kommunen skal oppfylle retten til spesialpedagogisk hjelp for barn bosatt i kommunen.", 76, 84)]
    [InlineData("omrade-kommune-16", "klasse", "…ne Aure politistasjon og Smøla politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Aure og Smøla. Sivilrettslige gjøremål for kommunene Aure og Smøla ivaretas av Kristiansund politistasjonsdistrikt.", 161, 170)]
    [InlineData("omrade-kommune-17", "klasse", "…er kommunene Alvdal, Engerdal, Folldal, Os, Rendalen, Tolga og Tynset og området Atndalen i Hedmark fylke, og kommunene Holtålen, Røros, Tydal, og de tidligere kommunene Singsås og Budal i nåværende Midtre Gauldal kommune og deler av gamle Kvikne kommune i nåværende Rennebu kommune i Sør-Trøndelag fylke.", 161, 170)]
    [InlineData("omrade-kommune-20", "klasse", "Ullensaker politistasjonsdistrikt med tjenestested Ullensaker politistasjon (Jessheim). Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Ullensaker, Nannestad, og Gjerdrum, med unntak av politimessige gjøremål på Gardermoen lufthavn som ivaretas av Gardermoen politistasjonsdistrikt.", 149, 158)]
    [InlineData("omrade-kommune-21", "klasse", "Namsfogden i Oslo, Asker og Bærum ivaretar sivilrettslige gjøremål for kommunene Oslo, Asker og Bærum.", 71, 80)]
    [InlineData("omrade-kommune-22", "klasse", "Røros-traktene omfatter kommunene Alvdal, Engerdal, Folldal, Os, Rendalen, Tolga og Tynset og området Atndalen i Hedmark fylke, og kommunene Holtålen, Røros, Tydal, og de tidligere kommunene Si…", 24, 33)]
    [InlineData("omrade-kommune-23", "klasse", "Helgeland tingrett, med rettssteder i Brønnøysund, Mo i Rana og Sandnessjøen, som dekker kommunene Alstahaug, Aarborte/Hattfjelldal, Bindal, Brønnøy, Dønna, Grane, Hemnes, Herøy, Leirfjord, Lurøy, Nesna, Rana, Sømna, Træna, Vefsn, Vega og Vevelstad.", 89, 98)]
    [InlineData("omrade-kommune-24", "klasse", "Sogn og Fjordane valgdistrikt, som består av kommunene Askvoll, Aurland, Bremanger, Fjaler, Gloppen, Gulen, Hyllestad, Høyanger, Kinn, Luster, Lærdal, Sogndal, Solund, Stad, Stryn, Sunnfjord, Vik og Årdal", 45, 54)]
    [InlineData("omrade-kommune-25", "klasse", "…kt med tjenestestedene Kongsvinger politistasjon, Flisa politistasjon og Magnormoen politistasjon. Politistasjonsdistriktet ivaretar politimessige gjøremål for kommunene Kongsvinger, Åsnes, Eidskog, Nord-Odal, Sør-Odal, Våler og Grue.", 161, 170)]
    public void De_riktige_geografiske_fra_juristrunde_2_beholdes(string kort, string lag, string tekst, int start, int slutt)
    {
        Assert.False(string.IsNullOrEmpty(kort));
        Assert.Equal(TaggingRegler.Omradebetydning, TaggingRegler.Vurder(lag, tekst[start..slutt], tekst, start, slutt));
    }

    [Fact]
    public void Kommunens_hand_er_ikke_geografisk()
    {
        const string tekst = "vilkår som det ikke ligger i kommunens hånd å kunne oppfylle";
        var start = tekst.IndexOf("kommunen", StringComparison.Ordinal);
        Assert.Null(TaggingRegler.Vurder(TaggLag.Generisk, "kommunen", tekst, start, start + "kommunen".Length));
    }
}

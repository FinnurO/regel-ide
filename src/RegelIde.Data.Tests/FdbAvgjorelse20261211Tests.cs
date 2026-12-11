using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-11, docs/37 §11.13] Tre avgjørelser om organiseringen fra Forvaltningsdatabasen. Spørsmålene: Får kantene
/// til og i Domstolsetaten og lagmannsrettene merknaden om at de ikke gir instruksjonsmyndighet over domstolene? Kan lovens ord «høyskole»,
/// «høyskolene» eller «statlige høyskoler» treffe klassen «Statlige høgskoler»? Betyr «politidistrikt» med bøyningsformene klassen
/// «Politi- og lensmannsdistrikter», unntatt der kilden navngir et distrikt?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class FdbAvgjorelse20261211Tests(EmbeddedPostgresFixture fixture)
{
    // ---- 1. Domstolene ----

    [Theory]
    [InlineData(13657, null, null)]      // Domstolsetaten selv (R til departementet, ledes_av)
    [InlineData(13658, 13657, null)]     // Domstoladministrasjonen, hovedkontoret i etaten (G del_av)
    [InlineData(55331, 55330, 13658)]    // en lagmannsrett i gruppen Lagmannsrettene under Domstoladministrasjonen
    public void Kantene_i_Domstolsetaten_far_merknaden(int enhet, int? ledd2, int? ledd3)
    {
        var m = FdbSkriving.DomstolsmerknadFor(enhet, ledd2, ledd3);
        Assert.Equal(FdbSkriving.Domstolsmerknad, m);
        Assert.Contains("Grunnloven §§ 91 og 95", m);
        Assert.Contains("domstolloven § 33", m);
        Assert.Contains("instruksjonsmyndighet", m);
    }

    [Fact]
    public void Andre_etater_far_ingen_merknad()
    {
        Assert.Null(FdbSkriving.DomstolsmerknadFor(13655, 13621, null)); // Politidirektoratet og politidistriktene
        Assert.Null(FdbSkriving.DomstolsmerknadFor(55001, 1000));        // Statlige høgskoler under departementet
    }

    [Fact]
    public async Task Merknaden_lagres_som_kantens_kommentar()
    {
        await using var db = fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var fra = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Prøvedomstolsetaten {Guid.NewGuid():N}" };
        var til = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Prøvedepartementet {Guid.NewGuid():N}" };
        db.Virksomheter.AddRange(fra, til);
        await db.SaveChangesAsync();
        List<string> skrivinger = [], ikkeGjort = [];
        var id = await FdbSkriving.KantAsync(db, new StrukturkantTjeneste(db), Strukturkanter.Relasjon, "administrativt_underordnet", fra.Id, fra.Navn, til.Id,
            til.Navn, "Forvaltningsdatabasen: test", 13657, "test", "monster:fdb-test", skriv: true, "test", skrivinger, ikkeGjort, default,
            kommentar: FdbSkriving.DomstolsmerknadFor(13657));
        var kant = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.Id == id);
        Assert.Equal(FdbSkriving.Domstolsmerknad, kant.Kommentar);
        Assert.Contains("(med merknad)", Assert.Single(skrivinger));
    }

    // ---- 2. Statlige høgskoler ----

    [Theory]
    [InlineData("høyskole")]
    [InlineData("høyskolen")]
    [InlineData("høyskolene")]
    [InlineData("statlige høyskoler")]
    [InlineData("høgskole")]
    [InlineData("høgskolene")]
    [InlineData("statlige høgskoler")]
    public void Lovens_ord_om_hoyskoler_har_ingen_standardregel(string term)
    {
        Assert.Null(GeneriskStandardregelTjeneste.For(term));
        // Ingen standardregel nevner skoler i det hele tatt, så en ny form må legges til med vilje (og denne testen endres).
        Assert.DoesNotContain(GeneriskStandardregelTjeneste.Alle, r => r.Term.Contains("skol", StringComparison.Ordinal)
            || r.Term.Contains("skul", StringComparison.Ordinal));
    }

    // ---- 3. Politiet ----

    [Theory]
    [InlineData("politidistrikt")]
    [InlineData("politidistriktet")]
    [InlineData("politidistrikter")]
    [InlineData("politidistriktene")]
    [InlineData("politidistrikta")]
    [InlineData("politidistrikts")]
    [InlineData("politidistriktets")]
    [InlineData("politidistriktenes")]
    [InlineData("politidistriktas")]
    [InlineData("Politidistriktet")]
    public void Politidistrikt_og_boyningsformene_har_standardregelen(string term)
    {
        var regel = GeneriskStandardregelTjeneste.For(term);
        Assert.NotNull(regel);
        Assert.Equal(GeneriskStandardregelTjeneste.KlassePolitidistrikt, regel!.Regelkode);
        Assert.Contains(regel.Hjemler, h => h.Eid == GeneriskStandardregelTjeneste.PolitidistriktEid);
        Assert.Null(GeneriskStandardregelTjeneste.For("politistasjonsdistrikt"));
    }

    [Theory]
    [InlineData("Saken avgjøres av Oslo politidistrikt.", "Oslo politidistrikt")]
    [InlineData("Sør-Øst politidistrikts område.", "Sør-Øst politidistrikt")]
    [InlineData("Møre og Romsdal politidistrikt", "Romsdal politidistrikt")]
    [InlineData("Hvert politidistrikt har en politimester.", null)]
    [InlineData("Det enkelte politidistrikt skal …", null)]
    [InlineData("Riket inndeles i politidistrikter.", null)]
    [InlineData("Politidistriktet skal sørge for …", null)]
    public void Navngitte_politidistrikter_finnes(string tekst, string? navn)
    {
        var funnet = GeneriskStandardregelTjeneste.NavngittePolitidistrikter(tekst);
        if (navn is null) Assert.Empty(funnet);
        else Assert.Equal(navn, Assert.Single(funnet));
    }

    private static async Task<RettskildeEntitet> KildeAsync(RegelIdeDbContext db, string eli, string tittel, params (string Eid, string Tekst)[] noder)
    {
        var finnes = await db.Rettskilder.FirstOrDefaultAsync(r => r.Eli == eli);
        if (finnes is not null) return finnes;
        var r = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), Doctype = "act", Kildetype = "Lov", Tittel = tittel, Eli = eli, OpprettetAv = "Test", Status = "Gjeldende",
            AknXml = "<akomaNtoso/>",
        };
        db.Rettskilder.Add(r);
        foreach (var (eid, tekst) in noder)
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet { Id = Guid.NewGuid(), RettskildeId = r.Id, Eid = $"{eli}/{eid}", KildeId = "x", NodeType = "ledd", Tekst = tekst });
        }
        await db.SaveChangesAsync();
        return r;
    }

    private static Task<RettskildeEntitet> LovAsync(RegelIdeDbContext db, string tekst)
    {
        var n = Guid.NewGuid().ToString("N")[..8];
        return KildeAsync(db, $"https://lovdata.no/eli/lov/2098/03/03/{n}/nor", $"Testlov {n}", ("§1/ledd-1", tekst));
    }

    [Fact]
    public async Task Oppsettet_skriver_politidistriktformene_en_gang_og_regelen_gir_klassen_unntatt_ved_navngitt_distrikt()
    {
        await using var db = fixture.NyDbContext();
        var tjeneste = new PolitidistriktNavneformerOppsettTjeneste(db);
        // Uten politiloven § 16 og uten klassen skrives ingenting.
        await Assert.ThrowsAsync<InvalidOperationException>(() => tjeneste.KjorAsync(skriv: true, "test"));

        await KildeAsync(db, "https://lovdata.no/eli/lov/1995/08/04/53/nor", "Lov om politiet (politiloven)",
            ("§16/ledd-1", GeneriskStandardregelTjeneste.PolitidistriktSitat + " Inndelingen fastsettes av Kongen."));
        var lenke = ForvaltningsdatabaseKlient.Lenke(GeneriskStandardregelTjeneste.PolitidistriktGruppeFdbId);
        var klasse = await db.Begreper.FirstOrDefaultAsync(b => b.Begrepskategori == Nodetyper.Klasse && b.KildeUtenforKorpusLenker!.Contains(lenke));
        if (klasse is null)
        {
            klasse = new BegrepEntitet
            {
                Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = "Politi- og lensmannsdistrikter", Status = "publisert",
                Kunnskapsstatus = Strukturkanter.EksterntDokumentert, KildeUtenforKorpusType = Strukturkanter.Register,
                KildeUtenforKorpusDokumentasjon = Strukturkanter.Sekundaer, KildeUtenforKorpusTekst = "Forvaltningsdatabasen: gruppe 13621",
                KildeUtenforKorpusLenker = [lenke], Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = ForvaltningsdatabaseGrupperTjeneste.OppdagelsesKilde,
                OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
            };
            db.Begreper.Add(klasse);
            await db.SaveChangesAsync();
        }

        var torr = await tjeneste.KjorAsync(skriv: false, "test");
        Assert.Equal(klasse.Id, torr.KlasseId);
        Assert.Equal(GeneriskStandardregelTjeneste.Politidistriktformer.Length, torr.Navneformer.Count);
        Assert.All(torr.Navneformer, n => Assert.Equal("opprettet", n.Utfall));
        Assert.Null(await new GeneriskNavneformTjeneste(db).FinnAsync("politidistriktet"));

        await tjeneste.KjorAsync(skriv: true, "test");
        foreach (var term in GeneriskStandardregelTjeneste.Politidistriktformer)
        {
            var nf = await new GeneriskNavneformTjeneste(db).FinnAsync(term);
            Assert.Equal((VirksomhetsbegrepTjeneste.Generisk, Strukturkanter.ManueltForeslatt, (Guid?)null), (nf!.Navneformgrunn, nf.Godkjenning, nf.VirksomhetReferanseId));
        }
        Assert.All((await tjeneste.KjorAsync(skriv: true, "test")).Navneformer, n => Assert.Equal("finnes", n.Utfall));

        // Regelen gir klassen for lovens ord …
        var regler = new GeneriskStandardregelTjeneste(db);
        var lov = await LovAsync(db, "Politidistriktet skal ha en politimester. Klage over politidistriktets vedtak går til Politidirektoratet.");
        foreach (var term in new[] { "politidistriktet", "politidistriktets", "politidistrikt" })
        {
            var s = (await regler.LosAsync(term, lov.Id))!;
            Assert.Equal((StandardregelUtfall.Lost, StandardregelRute.FastReferent, klasse.Id), (s.Utfall, s.Rute, s.Referent!.BegrepId!.Value));
        }
        var nfId = (await new GeneriskNavneformTjeneste(db).FinnAsync("politidistriktet"))!.Id;
        var o = await new GeneriskNavneformTjeneste(db).LosOppAsync(nfId, lov.Id, $"{lov.Eli}/§1/ledd-1");
        Assert.Equal((GeneriskOppslagstatus.Regel, klasse.Id), (o.Status, o.Referent!.BegrepId!.Value));

        // … men ikke der kilden navngir et distrikt.
        var navngir = await LovAsync(db, "Oslo politidistrikt avgjør saken. Politidistriktet kan kreve opplysninger.");
        var sperret = (await regler.LosAsync("politidistriktet", navngir.Id))!;
        Assert.Equal(StandardregelUtfall.IkkeLost, sperret.Utfall);
        Assert.StartsWith("Kilden navngir et bestemt politidistrikt (Oslo politidistrikt)", sperret.Forklaring);

        // Høyskolene: ingen navneform eller regel treffer lovens ord.
        var uhl = await LovAsync(db, "Statlige høyskoler er forvaltningsorganer. Høyskolene skal gi utdanning. En høyskole kan gi doktorgrad.");
        foreach (var term in new[] { "høyskole", "høyskolene", "statlige høyskoler" })
        {
            Assert.Null(await regler.LosAsync(term, uhl.Id));
            Assert.Null(await new GeneriskNavneformTjeneste(db).FinnAsync(term));
            Assert.False(await db.Begreper.AnyAsync(b => b.Begrepskategori == "virksomhet" && b.Entitetsstatus == "gjeldende" && b.Term.ToLower() == term));
        }
    }
}

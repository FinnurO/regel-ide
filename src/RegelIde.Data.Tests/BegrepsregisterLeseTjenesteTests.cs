namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, begrepsregisteret på nettsiden 2026-12-24] <see cref="BegrepsregisterLeseTjeneste"/>: hvilke begreper som er med, statusen slik den
/// vises, eieren, tellingen av delte tagger og merket med målt presisjon. Databasen deles av testklassene, så hver test lager sin egen eier og
/// avgrenser med <c>eier</c>.
/// </summary>
[Collection(DataTestCollection.Navn)]
public class BegrepsregisterLeseTjenesteTests(EmbeddedPostgresFixture fixture)
{
    private static BegrepEntitet Begrep(Guid? eier, string term, string status, string? godkjenning = null, string? kilde = null,
        string? kategori = null, Guid? lovkilde = null) => new()
    {
        Id = Guid.NewGuid(), VirksomhetId = eier, Term = term, Status = status, Godkjenning = godkjenning, OppdagelsesKilde = kilde,
        Begrepskategori = kategori, LovkildeId = lovkilde, Begrepstype = kategori is null ? "faktabegrep" : null,
        OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    private static RettskildeEntitet Kilde(string tittel, string entitetsstatus = "gjeldende") => new()
    {
        Id = Guid.NewGuid(), Doctype = "doc", Kildetype = "Forskrift", Status = "Gjeldende", Importrolle = "referanse", Entitetsstatus = entitetsstatus,
        Tittel = tittel, Eli = $"https://lovdata.no/eli/forskrift/test/{Guid.NewGuid():N}/nor", OpprettetAv = "test",
        OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    private static TekstTaggEntitet Tagg(Guid eier, RettskildeEntitet kilde, string ledd, Guid begrep, string? taggkilde, int start) => new()
    {
        Id = Guid.NewGuid(), VirksomhetId = eier, RettskildeId = kilde.Id, NodeEid = $"{kilde.Eli}/§1/{ledd}", StartOffset = start,
        EndOffset = start + 4, QuotePrefix = "", QuoteExact = "term", QuoteSuffix = "", NodeTekstHash = "x", Kind = "begrep", RefId = begrep,
        OpprettetAv = "test", Kilde = taggkilde, KildeDetalj = taggkilde is null ? null : $"{taggkilde}:test",
    };

    [Fact]
    public async Task Registeret_tar_med_utkastene_fra_definisjonene_teller_delte_tagger_og_gir_maalt_presisjon()
    {
        await using var db = fixture.NyDbContext();
        var dep = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testdepartementet " + Guid.NewGuid(), Organisasjonsnummer = "999999999" };
        db.Virksomheter.Add(dep);
        var forskrift = Kilde("Forskrift om testbegreper");
        var annen = Kilde("Annen forskrift");
        var erstattet = Kilde("Erstattet forskrift", "erstattet");
        db.Rettskilder.AddRange(forskrift, annen, erstattet);

        var m1 = Begrep(dep.Id, "testfartøy", "utkast", Strukturkanter.MaskineltForeslatt, "forekomst:M1", lovkilde: forskrift.Id);
        var m11 = Begrep(dep.Id, "testmegling", "utkast", Strukturkanter.MaskineltForeslatt, "forekomst:M11", lovkilde: forskrift.Id);
        var publisert = Begrep(dep.Id, "testbegrep publisert", "publisert");
        var egetUtkast = Begrep(dep.Id, "eget utkast", "utkast");
        var avvist = Begrep(dep.Id, "avvist begrep", "utkast", Strukturkanter.Avvist, "forekomst:M1");
        var navneform = Begrep(dep.Id, "Testdepartementet", "publisert", kategori: "virksomhet");
        db.Begreper.AddRange(m1, m11, publisert, egetUtkast, avvist, navneform);

        db.TekstTagger.AddRange(
            Tagg(dep.Id, forskrift, "ledd-1", m1.Id, TaggKilder.Forekomst, 0),
            Tagg(dep.Id, forskrift, "ledd-2", m1.Id, TaggKilder.Forekomst, 0),
            Tagg(dep.Id, forskrift, "ledd-2", m1.Id, TaggKilder.Forekomst, 10),
            Tagg(dep.Id, annen, "ledd-1", m1.Id, TaggKilder.Monster, 0),
            Tagg(dep.Id, annen, "ledd-1", m1.Id, null, 20), // ikke registrert kilde: virksomhetens eget arbeid, telles ikke
            Tagg(dep.Id, annen, "ledd-1", m1.Id, TaggKilder.Manuell, 30), // manuell: telles ikke
            Tagg(dep.Id, erstattet, "ledd-1", m1.Id, TaggKilder.Forekomst, 0)); // rettskilden er erstattet: telles ikke
        await db.SaveChangesAsync();

        var tjeneste = new BegrepsregisterLeseTjeneste(db);
        var rader = await tjeneste.AlleAsync(dep.Id);

        // Navneformen og det avviste er ikke med. Det manuelle utkastet er med, med sin egen status.
        Assert.Equal(["eget utkast", "testbegrep publisert", "testfartøy", "testmegling"], rader.Select(r => r.Begrep.Term).ToArray());
        Assert.Equal("utkast", rader.Single(r => r.Begrep.Id == egetUtkast.Id).Visningsstatus);

        var rad = rader.Single(r => r.Begrep.Id == m1.Id);
        Assert.Equal(BegrepsregisterLeseTjeneste.StatusMaskineltForeslatt, rad.Visningsstatus);
        Assert.Equal(dep.Navn, rad.Eier!.Navn);
        Assert.Equal("Forskrift om testbegreper", rad.Lovkilde!.Tittel);
        Assert.Equal(4, rad.AntallTagger);
        Assert.Equal(2, rad.AntallRettskilder);
        Assert.True(rad.Merke.Maskinelt);
        Assert.False(rad.Merke.Kvalitetssikret);
        Assert.Equal("begrepsregister-forekomst-m1", rad.Merke.Regel!.Id);
        Assert.Equal("begrepsregister-forekomst-m11", rader.Single(r => r.Begrep.Id == m11.Id).Merke.Regel!.Id);

        var pub = rader.Single(r => r.Begrep.Id == publisert.Id);
        Assert.Equal(BegrepsregisterLeseTjeneste.StatusPublisert, pub.Visningsstatus);
        Assert.False(pub.Merke.Maskinelt);
        Assert.Null(pub.Merke.Regel);
        Assert.Equal(0, pub.AntallTagger);

        var taggetI = await tjeneste.TaggetIAsync(dep.Id);
        var iM1 = Assert.Single(taggetI);
        Assert.Equal(m1.Id, iM1.BegrepId);
        Assert.Equal(["Annen forskrift", "Forskrift om testbegreper"], iM1.Rettskilder.Select(r => r.Rettskilde.Tittel).ToArray());
        var iForskrift = iM1.Rettskilder.Single(r => r.Rettskilde.Id == forskrift.Id);
        Assert.Equal(3, iForskrift.Antall);
        Assert.Equal([1, 2], iForskrift.Noder.Select(n => n.Antall).ToArray());
    }

    [Fact]
    public async Task Eier_ingen_gir_nodebegrepene_uten_eier_og_maskinelt_foreslatt_gaar_foran_publisert()
    {
        await using var db = fixture.NyDbContext();
        var term = "Testområde " + Guid.NewGuid();
        var omrade = Begrep(null, term, "publisert", Strukturkanter.MaskineltForeslatt, "monster:test-omrade", kategori: "omrade");
        db.Begreper.Add(omrade);
        await db.SaveChangesAsync();

        var rad = (await new BegrepsregisterLeseTjeneste(db).AlleAsync(BegrepsregisterLeseTjeneste.UtenEier)).Single(r => r.Begrep.Id == omrade.Id);
        Assert.Null(rad.Eier);
        Assert.Equal(BegrepsregisterLeseTjeneste.StatusMaskineltForeslatt, rad.Visningsstatus);
        Assert.Null(rad.Merke.Regel); // ingen post i registeret: «ikke målt»
    }
}

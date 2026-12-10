using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §10.6] De generiske navneformene «statsforvaltaren», «statsforvalterens» og
/// «statsforvaltarens» (klassen statsforvalter) og «fylkesmannens» (den historiske klassen fylkesmann). Spørsmålene modellen skal kunne besvare:
/// hvem er «statsforvaltaren» i en nynorsk lov — klassen statsforvalter, eller ingen når kilden navngir et embete? Hvem er «fylkesmannens» i en
/// kilde som ikke er oppdatert, og når gjaldt det navnet? Skriver oppsettet bare forslag, bare én gang, og ingenting i tørrkjøringen?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class StatsforvalterNavneformerTests(EmbeddedPostgresFixture fixture)
{
    private const string NavnevedtakEli = "https://lovdata.no/eli/forskrift/2020/12/18/2867/nor";

    [Theory]
    [InlineData("statsforvaltaren", GeneriskStandardregelTjeneste.KlasseStatsforvalter)]
    [InlineData("Statsforvalterens", GeneriskStandardregelTjeneste.KlasseStatsforvalter)]
    [InlineData("statsforvaltarens", GeneriskStandardregelTjeneste.KlasseStatsforvalter)]
    [InlineData("statsforvalteren", GeneriskStandardregelTjeneste.KlasseStatsforvalter)]
    [InlineData("fylkesmannens", GeneriskStandardregelTjeneste.KlasseFylkesmann)]
    public void Formene_har_standardregel_med_navnebyttet_som_hjemmel(string term, string regelkode)
    {
        var regel = GeneriskStandardregelTjeneste.For(term);
        Assert.NotNull(regel);
        Assert.Equal(regelkode, regel!.Regelkode);
        Assert.Equal(Strukturkanter.Avledet, regel.Kunnskapsstatus);
        if (term != "statsforvalteren")
        {
            Assert.Contains(regel.Hjemler, h => h.Eid == GeneriskStandardregelTjeneste.NavnebytteEid);
        }
        // «fylkesmannen» (ubestemt form) er ikke med i avgjørelsen og har ingen regel.
        Assert.Null(GeneriskStandardregelTjeneste.For("fylkesmannen"));
    }

    private static async Task<RettskildeEntitet> KildeAsync(RegelIdeDbContext db, string eli, string kildetype, string tittel,
        params (string Eid, string Tekst)[] noder)
    {
        var finnes = await db.Rettskilder.FirstOrDefaultAsync(r => r.Eli == eli);
        if (finnes is not null) return finnes;
        var r = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), Doctype = "act", Kildetype = kildetype, Tittel = tittel, Eli = eli, OpprettetAv = "Test", Status = "Gjeldende",
            AknXml = "<akomaNtoso/>",
        };
        db.Rettskilder.Add(r);
        foreach (var (eid, tekst) in noder)
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = r.Id, Eid = $"{eli}/{eid}", KildeId = "x", NodeType = "ledd", Tekst = tekst,
            });
        }
        await db.SaveChangesAsync();
        return r;
    }

    private static Task<RettskildeEntitet> LovAsync(RegelIdeDbContext db, string tekst)
    {
        var n = Guid.NewGuid().ToString("N")[..8];
        return KildeAsync(db, $"https://lovdata.no/eli/lov/2099/02/02/{n}/nor", "Lov", $"Testlov {n}", ("§1/ledd-1", tekst));
    }

    private static async Task<BegrepEntitet> StatsforvalterKlasseAsync(RegelIdeDbContext db)
    {
        var finnes = await db.Begreper.FirstOrDefaultAsync(b => b.Begrepskategori == Nodetyper.Klasse
            && b.Term == GeneriskStandardregelTjeneste.StatsforvalterKlasseTerm && b.LovkildeId == null && b.Omradetype == null
            && b.Entitetsstatus == "gjeldende");
        if (finnes is not null) return finnes;
        var k = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = GeneriskStandardregelTjeneste.StatsforvalterKlasseTerm, Status = "publisert",
            LovreferanseEid = GeneriskStandardregelTjeneste.NavnebytteEid, Kunnskapsstatus = Strukturkanter.Normalisering, OpprettetAv = "test",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(k);
        await db.SaveChangesAsync();
        return k;
    }

    [Fact]
    public async Task Oppsettet_skriver_formene_og_den_historiske_klassen_som_forslag_en_gang_og_regelen_loser_dem()
    {
        await using var db = fixture.NyDbContext();
        await KildeAsync(db, NavnevedtakEli, "Forskrift", "Endring av navn på fylkesmannsembetene fra fylkesmann til statsforvalter",
            ("punkt-1", GeneriskStandardregelTjeneste.NavnebytteSitat), ("punkt-4", GeneriskStandardregelTjeneste.NavnebytteFraSitat));
        var statsforvalter = await StatsforvalterKlasseAsync(db);
        var tjeneste = new StatsforvalterNavneformerOppsettTjeneste(db);

        // Tørrkjøring: samme tall som skrivingen, men ingenting står igjen.
        var torr = await tjeneste.KjorAsync(skriv: false, "test");
        Assert.False(torr.Skrevet);
        Assert.Equal(statsforvalter.Id, torr.StatsforvalterKlasseId);
        Assert.Equal("opprettet", torr.Fylkesmann.Utfall);
        Assert.All(torr.Navneformer, n => Assert.Equal("opprettet", n.Utfall));
        Assert.False(await db.Begreper.AnyAsync(b => b.Term == GeneriskStandardregelTjeneste.FylkesmannKlasseTerm && b.Begrepskategori == Nodetyper.Klasse));
        Assert.Null(await new GeneriskNavneformTjeneste(db).FinnAsync("statsforvaltaren"));

        var skrevet = await tjeneste.KjorAsync(skriv: true, "test");
        Assert.True(skrevet.Skrevet);
        var fylkesmann = await db.Begreper.SingleAsync(b => b.Id == skrevet.Fylkesmann.KlasseId);
        Assert.Equal((Nodetyper.Klasse, "fylkesmann", Strukturkanter.ManueltForeslatt), (fylkesmann.Begrepskategori, fylkesmann.Term, fylkesmann.Godkjenning));
        Assert.Equal(new DateOnly(2020, 12, 31), fylkesmann.GyldigTil);
        Assert.Equal(GeneriskStandardregelTjeneste.NavnebytteEid, fylkesmann.LovreferanseEid);
        Assert.Equal(Strukturkanter.Fortolkning, fylkesmann.Kunnskapsstatus);
        Assert.Null(fylkesmann.LovkildeId);
        foreach (var term in StatsforvalterNavneformerOppsettTjeneste.Termer)
        {
            var nf = await new GeneriskNavneformTjeneste(db).FinnAsync(term);
            Assert.NotNull(nf);
            Assert.Equal((VirksomhetsbegrepTjeneste.Generisk, Strukturkanter.ManueltForeslatt, (Guid?)null),
                (nf!.Navneformgrunn, nf.Godkjenning, nf.VirksomhetReferanseId));
        }

        // Idempotent.
        var igjen = await tjeneste.KjorAsync(skriv: true, "test");
        Assert.Equal("finnes", igjen.Fylkesmann.Utfall);
        Assert.All(igjen.Navneformer, n => Assert.Equal("finnes", n.Utfall));
        Assert.Equal(1, await db.Begreper.CountAsync(b => b.Term == "fylkesmann" && b.Begrepskategori == Nodetyper.Klasse && b.Entitetsstatus == "gjeldende"));

        // Regelen: nynorsk og genitiv gir klassen statsforvalter, «fylkesmannens» den historiske klassen med merknad om navnebyttet.
        var regler = new GeneriskStandardregelTjeneste(db);
        var nynorsk = await LovAsync(db, "Statsforvaltaren kan gje løyve. Klage over statsforvaltarens vedtak går til departementet.");
        foreach (var term in new[] { "statsforvaltaren", "statsforvaltarens", "statsforvalterens" })
        {
            var s = (await regler.LosAsync(term, nynorsk.Id))!;
            Assert.Equal((StandardregelUtfall.Lost, StandardregelRute.FastReferent, statsforvalter.Id), (s.Utfall, s.Rute, s.Referent!.BegrepId!.Value));
            Assert.Equal(term, s.Term);
        }
        var gammel = await LovAsync(db, "Klage over fylkesmannens vedtak går til departementet.");
        var f = (await regler.LosAsync("fylkesmannens", gammel.Id))!;
        Assert.Equal((StandardregelUtfall.Lost, fylkesmann.Id), (f.Utfall, f.Referent!.BegrepId!.Value));
        Assert.Contains(f.Merknader, m => m.Contains("1. januar 2021"));

        // Oppslaget via navneformen (det lasteren bruker) gir regelen.
        var nfId = (await new GeneriskNavneformTjeneste(db).FinnAsync("statsforvaltaren"))!.Id;
        var o = await new GeneriskNavneformTjeneste(db).LosOppAsync(nfId, nynorsk.Id, $"{nynorsk.Eli}/§1/ledd-1");
        Assert.Equal(GeneriskOppslagstatus.Regel, o.Status);
        Assert.Equal(statsforvalter.Id, o.Referent!.BegrepId);

        // Sperren: kilden navngir et embete, også på nynorsk og med det gamle navnet.
        var navngirNynorsk = await LovAsync(db, "Statsforvaltaren i Vestland avgjer saka. Statsforvaltaren kan krevje opplysningar.");
        Assert.StartsWith("Kilden navngir", (await regler.LosAsync("statsforvaltaren", navngirNynorsk.Id))!.Forklaring);
        var navngirGammel = await LovAsync(db, "Fylkesmannen i Agder avgjør saken. Klage over fylkesmannens vedtak.");
        Assert.StartsWith("Kilden navngir", (await regler.LosAsync("fylkesmannens", navngirGammel.Id))!.Forklaring);
    }
}

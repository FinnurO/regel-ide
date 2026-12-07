using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, Johanns svar 2026-12-07 (2)] Rollen «kommunens klageorgan» som maskinelt forslag for KI-sporet. Spørsmålene: skriver tørrkjøringen
/// ingenting? Får rollen forhåndsklassifiseringens hjemmel og tolkning, godkjenning <c>maskinelt_foreslatt</c> og en oppdagelseskilde som ikke er
/// fasit? Er importen idempotent? Hører rollen til «Kvalitetssikret»? (Nei.)
/// <para>Testbasen er delt. Forvaltningsloven og noden for § 28 andre ledd legges inn med forhåndsklassifiseringens id og eId hvis de mangler.</para>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class KiSporRolleTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public KiSporRolleTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Rollen_opprettes_som_maskinelt_forslag_med_forhandsklassifiseringens_hjemmel_og_bare_en_gang()
    {
        await using var db = _fixture.NyDbContext();
        var h = Forhandsklassifisering.Alle.Single(p => p.Nokkel == KiSporRolleTjeneste.Forhandsnokkel).Hjemmel!;
        if (!await db.Rettskilder.AnyAsync(r => r.Id == h.RettskildeId))
        {
            db.Rettskilder.Add(new RettskildeEntitet
            {
                Id = h.RettskildeId!.Value, Doctype = "doc", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "referanse", Tittel = "Testforvaltningslov",
                OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
            });
        }
        if (!await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == h.RettskildeId && n.Eid == h.Eid))
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = h.RettskildeId!.Value, Eid = h.Eid, KildeId = "ledd-2", NodeType = "ledd", Tekst = h.Sitat ?? "test",
                Sorteringsrekkefolge = 0,
            });
        }
        await db.SaveChangesAsync();
        var tjeneste = new KiSporRolleTjeneste(db);
        var fantes = await db.Begreper.AnyAsync(b => b.Begrepskategori == Nodetyper.Rolle && b.Term.ToLower() == KiSporRolleTjeneste.Term);

        var torr = await tjeneste.KommunensKlageorganAsync(skriv: false, "test");
        if (!fantes)
        {
            Assert.False(torr.Skrevet);
            Assert.Null(torr.BegrepId);
            Assert.Null(torr.Hull);
            Assert.False(await db.Begreper.AnyAsync(b => b.Begrepskategori == Nodetyper.Rolle && b.Term.ToLower() == KiSporRolleTjeneste.Term));
        }

        var forste = await tjeneste.KommunensKlageorganAsync(skriv: true, "test");
        var andre = await tjeneste.KommunensKlageorganAsync(skriv: true, "test");
        Assert.Equal(!fantes, forste.Skrevet);
        Assert.False(andre.Skrevet);
        Assert.True(andre.Finnes);
        Assert.Equal(forste.BegrepId, andre.BegrepId);

        var rolle = await db.Begreper.AsNoTracking().SingleAsync(b => b.Id == forste.BegrepId);
        Assert.Equal((Nodetyper.Rolle, KiSporRolleTjeneste.Term), (rolle.Begrepskategori, rolle.Term));
        Assert.Equal((Strukturkanter.MaskineltForeslatt, KiSporRolleTjeneste.Oppdagelseskilde), (rolle.Godkjenning, rolle.OppdagelsesKilde));
        Assert.Equal((h.RettskildeId, h.Eid, h.Kunnskapsstatus), (rolle.LovkildeId, rolle.LovreferanseEid, rolle.Kunnskapsstatus));
        Assert.Equal(h.Tolkningsargumenter!.Order(), rolle.Tolkningsargumenter!.Order());
        Assert.False(Spor.ErNodeKvalitetssikret(rolle.Godkjenning, rolle.OppdagelsesKilde));
        Assert.Equal(2, andre.NesteSteg.Count);
    }
}

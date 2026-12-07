using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-07] Rettingene etter verifiseringen mot Forvaltningsdatabasen, med oppdiktede aktører og vedtak i den
/// delte testbasen. Spørsmålene: skriver tørrkjøringen ingenting? Blir aktøren nedlagt med gyldig til bare når vedtaket gir datoen, og med R avvikler
/// fra Kongen i statsråd som tekstfunn? Blir etterfølgeren en fortolkning og et maskinelt forslag? Avvises en etterfølgerkant uten å slettes? Gjør en
/// ny kjøring ingenting? Gjøres ingenting når sitatet ikke står i hjemmelsnoden?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class ForvaltningsdatabaseRettingerTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public ForvaltningsdatabaseRettingerTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Nedlagt_aktor_etterfolger_og_avvisning_er_idempotente()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var s = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        if (!await db.Virksomheter.AnyAsync(v => v.Navn == ForvaltningsdatabaseRettinger.KongenIStatsrad))
        {
            db.Virksomheter.Add(new Virksomhet { Id = Guid.NewGuid(), Navn = ForvaltningsdatabaseRettinger.KongenIStatsrad });
        }
        var radet = new Virksomhet { Id = Guid.NewGuid(), Navn = "PRØVERÅDET", Organisasjonsnummer = "1" + s, Godkjenning = Strukturkanter.MaskineltForeslatt };
        var tilsynet = new Virksomhet { Id = Guid.NewGuid(), Navn = "PRØVETILSYNET", Organisasjonsnummer = "2" + s, Godkjenning = Strukturkanter.MaskineltForeslatt };
        var overtar = new Virksomhet { Id = Guid.NewGuid(), Navn = "OVERTAKERTILSYNET", Organisasjonsnummer = "3" + s };
        var levende = new Virksomhet { Id = Guid.NewGuid(), Navn = "LEVENDEDEPARTEMENTET", Organisasjonsnummer = "4" + s };
        var utskilt = new Virksomhet { Id = Guid.NewGuid(), Navn = "UTSKILTDEPARTEMENTET", Organisasjonsnummer = "5" + s };
        db.Virksomheter.AddRange(radet, tilsynet, overtar, levende, utskilt);
        var vedtak = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), Doctype = "doc", Kildetype = "Forskrift", Status = "Gjeldende", Importrolle = "primaer", AknXml = "<akomaNtoso/>",
            Tittel = "Prøvevedtak om avvikling " + s, OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Rettskilder.Add(vedtak);
        string Eid(string del) => $"https://lovdata.no/eli/forskrift/prove/{s}/nor/{del}";
        db.RettskildeNoder.AddRange(
            new RettskildeNodeEntitet { Id = Guid.NewGuid(), RettskildeId = vedtak.Id, Eid = Eid("ledd-1"), KildeId = "ledd-1", NodeType = "ledd",
                Sorteringsrekkefolge = 0, Tekst = "Prøverådet avvikles fra 1. mars 2026." },
            new RettskildeNodeEntitet { Id = Guid.NewGuid(), RettskildeId = vedtak.Id, Eid = Eid("ledd-2"), KildeId = "ledd-2", NodeType = "ledd",
                Sorteringsrekkefolge = 1, Tekst = "Prøvetilsynet avvikles 30. april 2026." },
            new RettskildeNodeEntitet { Id = Guid.NewGuid(), RettskildeId = vedtak.Id, Eid = Eid("ledd-3"), KildeId = "ledd-3", NodeType = "ledd",
                Sorteringsrekkefolge = 2, Tekst = "Overtakertilsynet fører tilsyn med loven." });
        await db.SaveChangesAsync();
        var kanter = new StrukturkantTjeneste(db);
        var gammel = await kanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, "etterfolger", Kantnode.Virksomhet(utskilt.Id),
            Kantnode.Virksomhet(levende.Id), HjemmelRettskildeId: vedtak.Id, HjemmelEid: Eid("ledd-3"), Status: Strukturkanter.ManueltForeslatt,
            OppdagelsesKilde: "manuell"), "test");

        var tjeneste = new ForvaltningsdatabaseRettinger(db, kanter,
        [
            new FdbNedleggelse(radet.Organisasjonsnummer!, Eid("ledd-1"), "Prøverådet avvikles fra 1. mars 2026", new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 1)),
            new FdbNedleggelse(tilsynet.Organisasjonsnummer!, Eid("ledd-2"), "Prøvetilsynet avvikles 30. april 2026", null, new DateOnly(2026, 4, 30),
                new FdbEtterfolger(overtar.Organisasjonsnummer!, Eid("ledd-3"), "Overtakertilsynet fører tilsyn", "Prøvebegrunnelse.")),
            new FdbNedleggelse("9" + s, Eid("ledd-1"), "står ikke der", null, new DateOnly(2026, 1, 1)),
        ],
        [new FdbKantavvisning("Levende → utskilt", "Prøveavvisning.", FraOrgnr: utskilt.Organisasjonsnummer, TilOrgnr: levende.Organisasjonsnummer)]);

        var torr = await tjeneste.KjorAsync(skriv: false, "test");
        Assert.Equal(6, torr.Endringer.Count);
        Assert.Single(torr.IkkeGjort);
        Assert.Null((await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Id == radet.Id)).Livsstatus);

        var forste = await tjeneste.KjorAsync(skriv: true, "test");
        Assert.Equal(6, forste.Endringer.Count);
        var r = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Id == radet.Id);
        Assert.Equal(("nedlagt", false, (DateOnly?)new DateOnly(2026, 2, 28), Strukturkanter.MaskineltForeslatt), (r.Livsstatus, r.Aktiv, r.GyldigTil, r.Godkjenning));
        var t = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Id == tilsynet.Id);
        Assert.Equal(("nedlagt", (DateOnly?)null), (t.Livsstatus, t.GyldigTil));
        var avvikler = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.Typekode == "avvikler" && k.TilVirksomhetId == radet.Id);
        Assert.Equal((Strukturkanter.Tekstfunn, Strukturkanter.MaskineltForeslatt, Eid("ledd-1"), (DateOnly?)new DateOnly(2026, 3, 1)),
            (avvikler.Kunnskapsstatus, avvikler.Status, avvikler.HjemmelEid, avvikler.GyldigFra));
        var etterfolger = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.Typekode == "etterfolger" && k.TilVirksomhetId == tilsynet.Id);
        Assert.Equal((overtar.Id, Strukturkanter.Fortolkning, Strukturkanter.MaskineltForeslatt), (etterfolger.FraVirksomhetId!.Value, etterfolger.Kunnskapsstatus, etterfolger.Status));
        var avvist = await db.Strukturkanter.IgnoreQueryFilters().AsNoTracking().SingleAsync(k => k.Id == gammel.Kant.Id);
        Assert.Equal((Strukturkanter.Avvist, "Prøveavvisning."), (avvist.Status, avvist.AvvisningBegrunnelse));

        var andre = await tjeneste.KjorAsync(skriv: true, "test");
        Assert.Empty(andre.Endringer);

        // Et menneske avviser etterfølgeren: den foreslås ikke på nytt.
        await kanter.AvvisAsync(etterfolger.Id, "test", "Prøve.");
        Assert.Empty((await tjeneste.KjorAsync(skriv: true, "test")).Endringer);
    }
}

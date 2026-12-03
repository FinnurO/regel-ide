using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 6] Et kommunalt reglement og et kommunalt organ. Spørsmålene: blir reglementet en virksomhetseid rettskilde av
/// typen Reglement med paragraf, ledd og punkt, ekte AKN og rå-HTML, og er importen idempotent? Blir organet og utsagnene faglig vurdert, og
/// blir en manglende aktør et hull? Løses rollen «kommunens klageorgan» i kjeden til kommunens eget organ, med status etter svakeste premiss?
/// <para>Bruker den ekte fila (data/kilder/raw-kommunal) med en egen testkommune som eier, så testen ikke berører andre testers Stavanger-rader.</para>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class KommunaltReglementImportTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public KommunaltReglementImportTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private static string Mappe()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var m = Path.Combine(d.FullName, "data", "kilder", "raw-kommunal");
            if (Directory.Exists(m)) return m;
            d = d.Parent;
        }
        throw new DirectoryNotFoundException("Fant ikke data/kilder/raw-kommunal.");
    }

    private static async Task<(KommunaltReglementKilde Kilde, string Html, Virksomhet Kommune)> OppsettAsync(RegelIdeDbContext db)
    {
        var orgnr = "9" + Random.Shared.Next(10_000_000, 99_999_999);
        var kommune = new Virksomhet { Id = Guid.NewGuid(), Navn = "Testkommune " + orgnr, Organisasjonsnummer = orgnr, Aktortype = "rettssubjekt" };
        db.Virksomheter.Add(kommune);
        await db.SaveChangesAsync();
        var kilde = KommunaltReglementKilde.Les(Path.Combine(Mappe(), "stavanger-delegeringsreglement.json")) with
        {
            EierOrganisasjonsnummer = orgnr, Tittel = "Delegeringsreglement " + orgnr, Hjemmel = null,
        };
        return (kilde, await File.ReadAllTextAsync(Path.Combine(Mappe(), kilde.Fil)), kommune);
    }

    [Fact]
    public async Task Reglementet_blir_en_virksomhetseid_rettskilde_med_noder_AKN_og_raa_HTML_og_er_idempotent()
    {
        await using var db = _fixture.NyDbContext();
        var (kilde, html, kommune) = await OppsettAsync(db);
        var import = new KommunaltReglementImport(db);

        Assert.Null((await import.ImporterAsync(kilde, html, torrkjoring: true, "test")).RettskildeId);
        var forste = await import.ImporterAsync(kilde, html, torrkjoring: false, "test");
        var andre = await import.ImporterAsync(kilde, html, torrkjoring: false, "test");
        var endret = await import.ImporterAsync(kilde, html + "<!-- endret -->", torrkjoring: false, "test");

        Assert.Equal(("opprettet", 42), (forste.Utfall, forste.Paragrafer));
        Assert.Equal(("uendret", forste.RettskildeId), (andre.Utfall, andre.RettskildeId));
        Assert.Equal("endret_ikke_importert", endret.Utfall);
        var r = await db.Rettskilder.SingleAsync(x => x.Id == forste.RettskildeId);
        Assert.Equal((kommune.Id, "Reglement", "act", (string?)null), (r.VirksomhetId!.Value, r.Kildetype, r.Doctype, r.Eli));
        Assert.Contains("<act name=\"reglement\">", r.AknXml);
        Assert.Equal(html, System.Text.Encoding.UTF8.GetString(r.Innhold!));
        var punkt = await db.RettskildeNoder.SingleAsync(n => n.RettskildeId == r.Id && n.Eid == "§4-9/ledd-a/punkt-iii");
        Assert.Equal(("punkt", "iii", "kommune"), (punkt.NodeType, punkt.Nummer, punkt.Kildesystem));
    }

    [Fact]
    public async Task Organet_og_utsagnene_blir_faglig_vurdert_og_rollen_loses_til_organet_i_kjeden()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var (kilde, html, kommune) = await OppsettAsync(db);
        await new KommunaltReglementImport(db).ImporterAsync(kilde, html, torrkjoring: false, "test");
        var rolle = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Rolle, Term = "testklageorgan " + kommune.Organisasjonsnummer, Status = "publisert",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(rolle);
        await db.SaveChangesAsync();
        var fil = new KommunaltOrganFil(
            new() { ["reglement"] = new(kommune.Organisasjonsnummer, kilde.Tittel, "Reglement", null) },
            new KommunaltOrgan("Testklagenemnd " + kommune.Organisasjonsnummer, "organ", kommune.Organisasjonsnummer!),
            [
                new("u1", "R", "oppretter", "organnavn:Finnes ikke " + kommune.Organisasjonsnummer, "organ", "reglement", "§2-1/ledd-b", "tekstfunn", null, null, null, null, null, null),
                new("u2", "G", "har_organ", $"virksomhet:{kommune.Organisasjonsnummer}", "organ", "reglement", "§2-1/ledd-c/punkt-9", "tekstfunn", null, null, null, null, null, null),
                new("u3", "I", "innehar", "organ", $"rolle:{rolle.Term.ToUpper()}", "reglement", "§4-9/ledd-a", "fortolkning", "test", ["ordlyd"], null, null, null, null),
                new("u4", "K", "klage", "organ", $"virksomhet:{kommune.Organisasjonsnummer}", "reglement", "§4-9/ledd-a", "tekstfunn", null, null,
                    "klager", "Unntatt i–iii", [["§4-9/ledd-a/punkt-i", "§4-9/ledd-a/punkt-iii"]], null),
            ]);
        var kanter = new StrukturkantTjeneste(db);
        var import = new KommunaltOrganImport(db, kanter);

        var rapport = await import.ImporterAsync("test.json", fil, torrkjoring: false, "test");
        var igjen = await import.ImporterAsync("test.json", fil, torrkjoring: false, "test");

        Assert.Equal("opprettet", rapport.OrganUtfall);
        Assert.Equal([("u1", "hull"), ("u2", "opprettet"), ("u3", "opprettet"), ("u4", "opprettet")], rapport.Utsagn);
        Assert.Contains("aktørkøen", Assert.Single(rapport.Hull));
        Assert.Equal("fantes", igjen.OrganUtfall);
        Assert.All(igjen.Utsagn.Skip(1), u => Assert.Equal("fantes", u.Utfall));
        var organ = await db.Virksomheter.SingleAsync(v => v.Navn == fil.Organ.Navn);
        var k4 = await db.Strukturkanter.SingleAsync(k => k.FraVirksomhetId == organ.Id && k.Kategori == "K");
        Assert.Equal((Strukturkanter.FagligVurdert, "fasit:kommunal/test.json:u4", "Unntatt i–iii"), (k4.Status, k4.OppdagelsesKilde, k4.AvgrensningTekst));

        // Kjeden: en tjeneste med en klageinstans som er rollen løses til organet, og statusen er fortolkning (rolleutsagnet).
        var lov = await KommuneTilhorighetTests.RettskildeAsync(db, "Klage går til kommunens klageorgan.");
        var klagekant = await kanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, "klage", Kantnode.Begrep(rolle.Id), null,
            HjemmelRettskildeId: lov.Id, HjemmelEid: lov.Eid, Kunnskapsstatus: Strukturkanter.Tekstfunn), "test");
        var master = new TjenesteEntitet
        {
            Id = Guid.NewGuid(), Tittel = "Testtjeneste med klageorgan", Status = "utkast", OpprettetAv = "test", Tjenestenivaa = Tjenestenivaer.Master,
            GjelderForvaltningsniva = "kommune", Kanaler = [], Sprak = [],
        };
        db.Tjenester.Add(master);
        db.TjenesteRegelverksreferanser.Add(new TjenesteRegelverksreferanseEntitet { Id = Guid.NewGuid(), TjenesteId = master.Id, TilRettskildeId = lov.Id, TilEid = lov.Eid });
        db.TjenestePremisser.Add(new TjenestePremissEntitet
        {
            Id = Guid.NewGuid(), TjenesteId = master.Id, StrukturkantId = klagekant.Kant.Id, Rolle = Tjenestenivaer.Klageinstans, OpprettetAv = "test",
        });
        await db.SaveChangesAsync();

        var kjede = await new KjedeTjeneste(db, kanter, new KlassemedlemskapTjeneste(db, kanter), new OmradeTilhorighetTjeneste(db, kanter))
            .ForRettskildeAsync(lov.Id, kommune.Id);
        var lost = Assert.Single(kjede!.Tjenester.Single(t => t.Id == master.Id).Lost);
        Assert.Equal(organ.Id, lost.Aktor!.Id);
        Assert.Equal(Strukturkanter.Fortolkning, lost.Kunnskapsstatus);
        Assert.Equal(3, lost.Premisser.Count); // klagekanten, G har_organ og I innehar
        Assert.True(lost.Forslag);
    }
}

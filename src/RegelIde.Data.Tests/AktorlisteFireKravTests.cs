using Microsoft.EntityFrameworkCore;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, oppdraget 2026-12-18 «aktørlista, fire krav», docs/37 §14] Aktørlista med tilhørighet gjennom grupper og områder (krav 1), eierskap
/// (krav 2), arv fra nedlagte aktører med funn for det som ikke kan følges (krav 3) og kanter der en generisk betegnelse er bundet til aktøren
/// (krav 4). Testbasen er delt: navn er unike per test, og påstandene gjelder bare testens egne rader.
/// </summary>
[Collection(DataTestCollection.Navn)]
public class AktorlisteFireKravTests(EmbeddedPostgresFixture fixture)
{
    private static string Kode() => Guid.NewGuid().ToString("N")[..10];

    private async Task<(RegelIdeDbContext Db, Guid Lov, string Eid)> OppsettAsync()
    {
        var db = fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var lovId = await new RettskildeImportTjeneste(db).ImporterAsync(
            LovdataKonverterer.Konverter(Testdata.LesAlkoholloven(), new DateOnly(2026, 8, 22)));
        var eid = (await db.RettskildeNoder.Where(n => n.RettskildeId == lovId && n.NodeType == "paragraf")
            .OrderBy(n => n.Sorteringsrekkefolge).FirstAsync()).Eid;
        return (db, lovId, eid);
    }

    private static async Task<Guid> BegrepAsync(RegelIdeDbContext db, string kategori, string term, string? omradetype = null, string? kode = null)
    {
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = kategori, Term = term, Omradetype = omradetype, Omradekode = kode,
            Status = "publisert", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        await db.SaveChangesAsync();
        return b.Id;
    }

    private static async Task<Virksomhet> AktorAsync(RegelIdeDbContext db, string navn, string? livsstatus = null, DateOnly? gyldigTil = null)
    {
        var v = new Virksomhet { Id = Guid.NewGuid(), Navn = navn, Aktortype = "rettssubjekt", Livsstatus = livsstatus, GyldigTil = gyldigTil };
        db.Virksomheter.Add(v);
        await db.SaveChangesAsync();
        return v;
    }

    /// <summary>En gjeldende, primær lov med ett ledd per tekst. Returnerer id-en og eId-ene.</summary>
    private static async Task<(Guid Id, List<string> Eider)> LovAsync(RegelIdeDbContext db, string[] ansvarlig, params string[] tekster)
    {
        var id = Guid.NewGuid();
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = id, Doctype = "doc", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "primaer", Tittel = "Testlov " + id,
            AnsvarligDepartement = [.. ansvarlig], AknXml = "<akomaNtoso/>", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        var eider = new List<string>();
        for (var i = 0; i < tekster.Length; i++)
        {
            var eid = $"https://test/{id:N}/§{i + 1}/ledd-1";
            eider.Add(eid);
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = id, Eid = eid, KildeId = "n" + i, NodeType = "ledd", Tekst = tekster[i], Sorteringsrekkefolge = i,
            });
        }
        await db.SaveChangesAsync();
        return (id, eider);
    }

    /// <summary>Krav 1: kommune → gruppe → forvaltningsområde (medlemskap, arv) og kommune → territoriet → fylket (områder, ikke arv). Gruppen
    /// uten kanter får omtalene i lovteksten, også i entall. Tilhørigheten på aktørsiden viser medlemskapet også uten territorium.</summary>
    [Fact]
    public async Task Tilhorighet_folger_grupper_og_omrader_og_gruppen_uten_kanter_far_omtalene()
    {
        var (db, lov, eid) = await OppsettAsync();
        await using var _ = db;
        var tjeneste = new StrukturkantTjeneste(db);
        var k = Kode();
        var gruppe = await BegrepAsync(db, Nodetyper.Klasse, $"t{k}kommuner");
        var omradet = await BegrepAsync(db, Nodetyper.Omrade, $"forvaltningsområdet {k}");
        var territorium = await BegrepAsync(db, Nodetyper.Omrade, $"Testby {k}", Omradetyper.Kommune, k[..4]);
        var fylke = await BegrepAsync(db, Nodetyper.Omrade, $"Testfylke {k}", Omradetyper.Fylke, k[4..6]);
        var kommune = await AktorAsync(db, $"Testby {k} kommune");
        var fylkeskommune = await AktorAsync(db, $"Testfylke {k} fylkeskommune");
        var (tekstlov, _) = await LovAsync(db, [], $"Kommunen skal som t{k}kommune bruke samisk.", $"Alle t{k}kommuner har plikter.");

        async Task<Guid> Kant(string kat, string type, Kantnode fra, Kantnode til) => (await tjeneste.OpprettAsync(new NyStrukturkant(kat, type, fra, til,
            HjemmelRettskildeId: lov, HjemmelEid: eid, Status: Strukturkanter.Godkjent), "test")).Kant.Id;
        var m1 = await Kant(Strukturkanter.Medlemskap, "medlem_av", Kantnode.Virksomhet(kommune.Id), Kantnode.Begrep(gruppe));
        var m2 = await Kant(Strukturkanter.Medlemskap, "medlem_av", Kantnode.Begrep(gruppe), Kantnode.Begrep(omradet));
        var mFk = await Kant(Strukturkanter.Medlemskap, "medlem_av", Kantnode.Virksomhet(fylkeskommune.Id), Kantnode.Begrep(omradet));
        var a = await Kant(Strukturkanter.Ansvarsomrade, "har_ansvarsomrade", Kantnode.Virksomhet(kommune.Id), Kantnode.Begrep(territorium));
        var o = await Kant(Strukturkanter.Omradesammensetning, "bestar_av", Kantnode.Begrep(fylke), Kantnode.Begrep(territorium));

        var svar = await new AktorLovkoblingTjeneste(db, tjeneste).AlleAsync();
        var fil = svar.Aktorer.Single(x => x.Aktor.Id == kommune.Id);
        var vGruppe = fil.Klasser.Single(x => x.Id == gruppe);
        var vOmradet = fil.Klasser.Single(x => x.Id == omradet);
        Assert.True(vGruppe.Arver && vOmradet.Arver);
        Assert.Equal([m1, m2], vOmradet.Premisser);
        Assert.Equal([gruppe, omradet], vOmradet.Vei.Select(n => n.Id));
        var vFylke = fil.Klasser.Single(x => x.Id == fylke);
        Assert.False(vFylke.Arver);
        Assert.Equal([a, o], vFylke.Premisser);
        Assert.Equal([territorium, fylke], vFylke.Vei.Select(n => n.Id));
        Assert.DoesNotContain(svar.Register.Single(r => r.Id == kommune.Id).Klasser, n => n.Id == fylke);

        // Gruppen har ingen kanter: klassefila har omtalene (flertall og entall), ikke koblinger.
        Assert.True(vGruppe.Fil);
        var gfil = svar.Klasser.Single(x => x.Klasse.Id == gruppe);
        Assert.Empty(gfil.Koblinger);
        Assert.Equal(2, gfil.Omtaler!.Count(x => x.RettskildeId == tekstlov));
        // Området: aktørene med ansvar der.
        Assert.Contains(svar.Klasser.Single(x => x.Klasse.Id == territorium).Omradekanter!, p => p.Id == a && p.FraAktor == kommune.Id);

        // Tilhørigheten på aktørsiden: fylkeskommunen har ikke territorium, men medlemskapet vises.
        var t = await new OmradeTilhorighetTjeneste(db, tjeneste).ForVirksomhetAsync(fylkeskommune.Id);
        Assert.NotNull(t!.Hull);
        Assert.Contains(t.Klasser, x => x.Node.Id == omradet && x.Premisser.SequenceEqual([mFk]));
    }

    /// <summary>Krav 2 og 3: eierskap etter Lovdatas felt, og arven fra nedlagte aktører. Én etterfølger: alt følger. To etterfølgere: det som
    /// står i en rettskilde den ene forvalter, følger; resten er et funn. Ingen etterfølger: funn. Funnene er idempotente.</summary>
    [Fact]
    public async Task Eierskap_og_arv_folger_etterfolgerkjeden_og_det_som_ikke_kan_folges_blir_funn()
    {
        var (db, lov, eid) = await OppsettAsync();
        await using var _ = db;
        var tjeneste = new StrukturkantTjeneste(db);
        var k = Kode();
        var ny = await AktorAsync(db, $"Nytt {k}departement");
        var gammel = await AktorAsync(db, $"Gammelt {k}departement", "nedlagt", new DateOnly(2010, 1, 1));
        var b = await AktorAsync(db, $"B {k}departement");
        var c = await AktorAsync(db, $"C {k}departement");
        var delt = await AktorAsync(db, $"Delt {k}departement", "nedlagt", new DateOnly(2012, 1, 1));
        var foreldrelos = await AktorAsync(db, $"Foreldreløst {k}direktorat", "nedlagt", new DateOnly(2014, 1, 1));
        var (l1, _) = await LovAsync(db, [gammel.Navn], "Lov én.");
        var (l2, _) = await LovAsync(db, [delt.Navn, b.Navn], "Lov to.");

        async Task<Guid> Kant(string kat, string type, Kantnode fra, Kantnode? til) => (await tjeneste.OpprettAsync(new NyStrukturkant(kat, type, fra, til,
            HjemmelRettskildeId: lov, HjemmelEid: eid, Objekt: Kode(), Status: Strukturkanter.Godkjent), "test")).Kant.Id;
        await Kant(Strukturkanter.Relasjon, "etterfolger", Kantnode.Virksomhet(ny.Id), Kantnode.Virksomhet(gammel.Id));
        await Kant(Strukturkanter.Relasjon, "etterfolger", Kantnode.Virksomhet(b.Id), Kantnode.Virksomhet(delt.Id));
        await Kant(Strukturkanter.Relasjon, "etterfolger", Kantnode.Virksomhet(c.Id), Kantnode.Virksomhet(delt.Id));
        var kGammel = await Kant(Strukturkanter.Kompetanse, "vedtak", Kantnode.Virksomhet(gammel.Id), null);
        var kDelt = await Kant(Strukturkanter.Kompetanse, "vedtak", Kantnode.Virksomhet(delt.Id), null);
        await Kant(Strukturkanter.Kompetanse, "vedtak", Kantnode.Virksomhet(foreldrelos.Id), null);

        var svar = await new AktorLovkoblingTjeneste(db, tjeneste).AlleAsync();
        var nyFil = svar.Aktorer.Single(x => x.Aktor.Id == ny.Id);
        // Eierskapet til l1 og kanten følger den eneste etterfølgeren.
        var e1 = Assert.Single(nyFil.Eierskap, x => x.RettskildeId == l1);
        Assert.Equal((Eierskapsgrunnlag.AnsvarligDepartement, gammel.Id, "eneste_etterfolger"),
            (e1.Grunnlag.Single().Type, e1.Grunnlag.Single().ArvetFra!.Value, e1.Grunnlag.Single().Fordeling));
        Assert.Equal(gammel.Id, Assert.Single(nyFil.Arvet, x => x.Id == kGammel).ArvetFra);
        Assert.Equal((1, 1), (nyFil.Forgjengere.Single().Koblinger, nyFil.Forgjengere.Single().Eierskap));
        // Delt på to: l2 forvaltes av B i dag, så eierskapet går dit; kanten (i en lov ingen av dem forvalter) går ingen steder.
        var bFil = svar.Aktorer.Single(x => x.Aktor.Id == b.Id);
        var e2 = bFil.Eierskap.Single(x => x.RettskildeId == l2);
        Assert.Contains(e2.Grunnlag, g => g.ArvetFra == delt.Id && g.Fordeling == "forvaltningsansvar");
        Assert.Contains(e2.Grunnlag, g => g.ArvetFra == null);
        Assert.DoesNotContain(bFil.Arvet.Concat(svar.Aktorer.Single(x => x.Aktor.Id == c.Id).Arvet), x => x.Id == kDelt);
        var kjede = svar.Kjeder.Single(x => x.Id == delt.Id).Kjede;
        Assert.Equal((Kjedestatus.Fordeling, 2, 1, 1), (kjede.Status, kjede.Ansvar, kjede.Fulgt, kjede.IkkeFulgt));
        Assert.Equal(Kjedestatus.IkkeEntydig, svar.Kjeder.Single(x => x.Id == foreldrelos.Id).Kjede.Status);

        // Funnene: ett for den delte og ett for den foreldreløse, ingen for den med én etterfølger. Andre kjøring lager ingen nye.
        var funn = new EtterfolgerFunnTjeneste(db, tjeneste);
        var forste = await funn.KjorAsync(skriv: true, "test");
        Assert.Contains(forste.Funn, f => f.AktorId == delt.Id);
        Assert.Contains(forste.Funn, f => f.AktorId == foreldrelos.Id);
        Assert.DoesNotContain(forste.Funn, f => f.AktorId == gammel.Id);
        var andre = await funn.KjorAsync(skriv: true, "test");
        Assert.All(andre.Funn.Where(f => f.AktorId == delt.Id || f.AktorId == foreldrelos.Id), f => Assert.True(f.Fantes));
        var lagret = await db.Funn.AsNoTracking().Where(f => f.EksternNokkel == EtterfolgerFunnTjeneste.NokkelPrefiks + delt.Id).ToListAsync();
        var f1 = Assert.Single(lagret);
        Assert.Equal((Funn.UklarhetHull, "hull", EtterfolgerFunnTjeneste.OppdagelsesKilde), (f1.Kategori, f1.Undertype, f1.OppdagelsesKilde));
    }

    /// <summary>Krav 4: en kant fra rollen «departementet» står hos departementet som Lovdatas felt peker på for den rettskilden.</summary>
    [Fact]
    public async Task Departementet_i_rettskilden_bindes_til_det_ansvarlige_departementet()
    {
        var (db, _, _) = await OppsettAsync();
        await using var _db = db;
        // Den generiske navneformen «departementet» er felles for hele testbasen, og andre tester (navnekandidater, strukturforslag) forutsetter
        // at den ikke finnes. Alt i testen skjer derfor i en transaksjon som rulles tilbake.
        await using var tx = await db.Database.BeginTransactionAsync();
        var tjeneste = new StrukturkantTjeneste(db);
        var k = Kode();
        var dep = await AktorAsync(db, $"Test{k}departementet");
        var (lov, eider) = await LovAsync(db, [dep.Navn], "Departementet kan gi forskrift.");
        await new GeneriskNavneformTjeneste(db).OpprettEllerFinnAsync("departementet", "test");
        var rolle = await BegrepAsync(db, Nodetyper.Rolle, "departementet");
        var kant = (await tjeneste.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, Strukturkanter.Normgivning, Kantnode.Begrep(rolle), null,
            HjemmelRettskildeId: lov, HjemmelEid: eider[0], Normform: "forskrift", Objekt: "forskrift", Status: Strukturkanter.Godkjent), "test")).Kant.Id;

        var svar = await new AktorLovkoblingTjeneste(db, tjeneste).AlleAsync();
        var fil = svar.Aktorer.Single(x => x.Aktor.Id == dep.Id);
        var b = Assert.Single(fil.Bundne, x => x.Id == kant);
        Assert.Equal(("departementet", "regel"), (b.Som!.Term, b.Som.Kilde));
        Assert.Equal(1, svar.Register.Single(r => r.Id == dep.Id).Bundne);
        await tx.RollbackAsync();
    }

    /// <summary>[Ny, byggesaken 2026-12-23 «departementet» på kantene, docs/37 §16] Lasteren har gjort «departementet» om til departementet, så
    /// departementet er selv part. Kanten står blant de bundne (bindingen for rettskilden) og ikke blant de egne, så lenge leddet ikke nevner
    /// departementet med navn. Er «departementet» et funn i rettskilden, merkes kanten med funnet. Peker bindingen på et annet departement, står
    /// kanten blant de egne.</summary>
    [Fact]
    public async Task Departementet_som_lasteren_har_lost_opp_vises_gjennom_bindingen_per_hjemmel()
    {
        var (db, _, _) = await OppsettAsync();
        await using var _db = db;
        await using var tx = await db.Database.BeginTransactionAsync();
        var tjeneste = new StrukturkantTjeneste(db);
        var k = Kode();
        var dep = await AktorAsync(db, $"Test{k}departementet");
        var annet = await AktorAsync(db, $"Annet{k}departementet");
        var (lov, eider) = await LovAsync(db, [dep.Navn], "Departementet kan gi forskrift.", $"Test{k}departementets vedtak kan påklages til departementet.");
        var (funnlov, funneider) = await LovAsync(db, [dep.Navn], "Departementet kan gi forskrift om gebyr.");
        var (annenlov, annenEider) = await LovAsync(db, [annet.Navn], "Departementet kan gi forskrift om ordningen.");
        var generiske = new GeneriskNavneformTjeneste(db);
        var nf = (await generiske.OpprettEllerFinnAsync("departementet", "test")).Navneform;
        foreach (var (rid, d) in new[] { (lov, dep.Id), (annenlov, annet.Id) })
        {
            await generiske.OpprettBindingAsync(new NyNavneformBinding(nf.Id, rid, Kantnode.Virksomhet(d), KildeUtenforKorpusTekst: "Lovdata, feltet «Ansvarlig departement».",
                KildeUtenforKorpusType: Strukturkanter.Register, KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer,
                Kunnskapsstatus: Strukturkanter.EksterntDokumentert, Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: DepartementetBindingTjeneste.OppdagelsesKilde), "test");
        }
        await new FunnTjeneste(db).OpprettAsync(new NyttFunn(Funn.UklarhetHull, "hull", "«departementet» kan ikke bindes: funnloven", "Test.",
            DepartementetBindingTjeneste.OppdagelsesKilde, EksternNokkel: DepartementetBindingTjeneste.FunnNokkelPrefiks + funnlov), "test");
        async Task<Guid> Kant(Guid rid, string eid, Guid fra) => (await tjeneste.OpprettAsync(new NyStrukturkant(Strukturkanter.Kompetanse, Strukturkanter.Normgivning,
            Kantnode.Virksomhet(fra), null, HjemmelRettskildeId: rid, HjemmelEid: eid, Normform: "forskrift", Objekt: "forskrift",
            Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: "monster:test-departementet"), "test")).Kant.Id;
        var bundet = await Kant(lov, eider[0], dep.Id);
        var navngitt = await Kant(lov, eider[1], dep.Id);
        var iFunn = await Kant(funnlov, funneider[0], dep.Id);
        var feilDept = await Kant(annenlov, annenEider[0], dep.Id);

        var svar = await new AktorLovkoblingTjeneste(db, tjeneste).AlleAsync();
        var fil = svar.Aktorer.Single(x => x.Aktor.Id == dep.Id);
        var b = Assert.Single(fil.Bundne, x => x.Id == bundet);
        Assert.Equal(("departementet", "binding", Strukturkanter.MaskineltForeslatt, true), (b.Som!.Term, b.Som.Kilde, b.Som.BindingStatus, b.Som.Direkte));
        var f = Assert.Single(fil.Bundne, x => x.Id == iFunn);
        Assert.Equal(("funn", "«departementet» kan ikke bindes: funnloven"), (f.Som!.Kilde, f.Som.Funn));
        Assert.DoesNotContain(fil.Egne, x => x.Id == bundet || x.Id == iFunn);
        Assert.Contains(fil.Egne, x => x.Id == navngitt);
        Assert.Contains(fil.Egne, x => x.Id == feilDept);
        Assert.DoesNotContain(fil.Bundne, x => x.Id == navngitt || x.Id == feilDept);
        var rad = svar.Register.Single(r => r.Id == dep.Id);
        Assert.Equal((2, 2), (rad.Egne, rad.Bundne));
        await tx.RollbackAsync();
    }

    [Theory]
    [InlineData("Departementet kan gi forskrift.", true)]
    [InlineData("etter samtykke fra departementets leder", true)]
    [InlineData("Finansdepartementet kan gi forskrift.", false)]
    [InlineData("Departementenes sikkerhets- og serviceorganisasjon", false)]
    public void SierDepartementet_tar_ordet_og_genitiv_men_ikke_sammensetninger(string tekst, bool forventet) =>
        Assert.Equal(forventet, BundneKanter.SierDepartementet(tekst));

    [Theory]
    [InlineData("Finansdepartementets vedtak kan påklages til departementet.", true)]
    [InlineData("FINANSDEPARTEMENTET kan gi forskrift.", true)]
    [InlineData("Departementet kan gi forskrift.", false)]
    public void NevnerNavnet_tar_genitiv_og_store_bokstaver(string tekst, bool forventet) =>
        Assert.Equal(forventet, BundneKanter.NevnerNavnet(tekst, ["Finansdepartementet", "departementet"]));
}

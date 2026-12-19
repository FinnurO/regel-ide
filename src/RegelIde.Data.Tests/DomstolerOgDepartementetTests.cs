using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-18, docs/37 §14] «tingretten», «lagmannsretten» og «retten» som klasser, og «departementet» bundet til
/// det departementet som menes. Spørsmålene: Leser vi tingrettene og lagmannsrettene riktig ut av forskriften om rettskretser? Gir «retten»
/// tingrettene der loven legger behandlingen til tingretten, og ellers de alminnelige domstolene? Sperrer en navngitt domstol eller en særdomstol?
/// Blir «departementet» et funn, ikke en binding, der Lovdata oppgir et organ som ikke er et departement, eller der et annet departement er
/// navngitt i leddet?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class DomstolerOgDepartementetTests(EmbeddedPostgresFixture fixture)
{
    // ---- Forskriften om rettskretser ----

    [Theory]
    [InlineData("Vestre Finnmark tingrett, med rettssteder i Alta og Hammerfest.", "Vestre Finnmark tingrett")]
    [InlineData("Agder fylke har rettskretsen Agder tingrett, med rettssteder i Arendal, Kristiansand og Flekkefjord.", "Agder tingrett")]
    [InlineData("Trööndelagen fylhke/Trøndelag fylke har rettskretsen Trøndelag tingrett, med rettssteder i Trondheim.", "Trøndelag tingrett")]
    [InlineData("Sis- ja Nuorta-Finnmárkku diggegoddi/Indre og Østre Finnmark tingrett, med rettssteder i Tana og Vadsø.",
        "Sis- ja Nuorta-Finnmárkku diggegoddi/Indre og Østre Finnmark tingrett")]
    public void Tingretten_leses_ut_av_leddet(string tekst, string forventet) =>
        Assert.Equal(forventet, Assert.Single(DomstolKlasserTjeneste.TingretterI(tekst)));

    [Fact]
    public void Lagmannsretten_har_lagdommets_navn_og_samisk_navn_er_samme_navn()
    {
        Assert.Equal("Hålogaland lagmannsrett", Assert.Single(DomstolKlasserTjeneste.LagmannsretterI("Rettskretsene i Nordland og Troms utgjør Hålogaland lagdømme.")));
        Assert.Equal(DomstolKlasserTjeneste.Navnenokkel("SIS-JA NUORTA-FINNMÁRKKU DIGGEGODDI /INDRE OG ØSTRE FINNMARK TINGRETT"),
            DomstolKlasserTjeneste.Navnenokkel("Sis- ja Nuorta-Finnmárkku diggegoddi/Indre og Østre Finnmark tingrett"));
        Assert.Empty(DomstolKlasserTjeneste.TingretterI("Tingretten avgjør saken."));
    }

    // ---- Sperrene ----

    [Fact]
    public void Navngitte_domstoler_og_saerdomstoler()
    {
        Assert.Equal(["Oslo tingrett"], GeneriskStandardregelTjeneste.NavngitteDomstoler("Saken hører under Oslo tingrett.", "tingrett"));
        Assert.Empty(GeneriskStandardregelTjeneste.NavngitteDomstoler("Hver tingrett skal ha en sorenskriver. Den tingrett som …", "tingrett"));
        Assert.Equal(["Borgarting lagmannsrett"], GeneriskStandardregelTjeneste.NavngitteDomstoler("Anke går til Borgarting lagmannsretts avdeling.", "lagmannsrett"));
        Assert.Equal(["Arbeidsretten", "jordskifteretten"],
            GeneriskStandardregelTjeneste.SardomstolerIKilden("Arbeidsretten avgjør tvisten. Saken kan bringes inn for jordskifteretten."));
        // Forliksrådet og skjønnsretten er ikke på lista: de sperrer ikke tvisteloven og straffeprosessloven.
        Assert.Empty(GeneriskStandardregelTjeneste.SardomstolerIKilden("Forliksrådet mekler. Skjønnsretten settes med to skjønnsmedlemmer."));
        Assert.True(GeneriskStandardregelTjeneste.LeggerTilTingretten("Det hører under tingretten å avgjøre:"));
        Assert.True(GeneriskStandardregelTjeneste.LeggerTilTingretten("Det hører under den tingrett som har behandlet begjæringen å avgjøre:"));
        Assert.False(GeneriskStandardregelTjeneste.LeggerTilTingretten("Overtakst hører under tingretten, men retten settes med en annen dommer."));
    }

    [Fact]
    public async Task Retten_er_tingrettene_der_loven_legger_saken_dit_ellers_de_alminnelige_domstolene()
    {
        await using var db = fixture.NyDbContext();
        var ting = await KlasseAsync(db, "Tingretter", lenke: ForvaltningsdatabaseKlient.Lenke(GeneriskStandardregelTjeneste.TingrettGruppeFdbId));
        var alm = await KlasseAsync(db, GeneriskStandardregelTjeneste.AlminneligeDomstolerTerm, eid: GeneriskStandardregelTjeneste.AlminneligeDomstolerEid);
        var regler = new GeneriskStandardregelTjeneste(db);

        var konkurs = await LovAsync(db, "Det hører under tingretten å avgjøre:", "Retten kan beslutte at boet skal innkalles.");
        var s = (await regler.LosAsync("retten", konkurs.Id))!;
        Assert.Equal((StandardregelUtfall.Lost, ting.Id), (s.Utfall, s.Referent!.BegrepId!.Value));
        Assert.Contains(s.Premisser, p => p.HjemmelRettskildeId == konkurs.Id && p.HjemmelEid == $"{konkurs.Eli}/§1/ledd-1");

        var prosess = await LovAsync(db, "Retten skal sørge for at saken blir forsvarlig behandlet.");
        Assert.Equal(alm.Id, (await regler.LosAsync("retten", prosess.Id))!.Referent!.BegrepId!.Value);
        Assert.Equal(ting.Id, (await regler.LosAsync("tingretten", prosess.Id))!.Referent!.BegrepId!.Value);

        var arbeidsrett = await LovAsync(db, "Retten avgjør tvisten. Arbeidsretten er ankeinstans.");
        Assert.Equal(StandardregelUtfall.IkkeLost, (await regler.LosAsync("retten", arbeidsrett.Id))!.Utfall);
        var oslo = await LovAsync(db, "Saken hører under Oslo tingrett. Tingretten avgjør saken.");
        var sperret = (await regler.LosAsync("tingretten", oslo.Id))!;
        Assert.Equal(StandardregelUtfall.IkkeLost, sperret.Utfall);
        Assert.StartsWith("Kilden navngir en bestemt domstol (Oslo tingrett)", sperret.Forklaring);
    }

    [Fact]
    public async Task En_forskrift_arver_tingrettspremisset_fra_hjemmelsloven()
    {
        await using var db = fixture.NyDbContext();
        var ting = await KlasseAsync(db, "Tingretter", lenke: ForvaltningsdatabaseKlient.Lenke(GeneriskStandardregelTjeneste.TingrettGruppeFdbId));
        var alm = await KlasseAsync(db, GeneriskStandardregelTjeneste.AlminneligeDomstolerTerm, eid: GeneriskStandardregelTjeneste.AlminneligeDomstolerEid);
        var konkurs = await LovAsync(db, "Det hører under tingretten å avgjøre:", "Retten kan beslutte at boet skal innkalles.");
        var prosess = await LovAsync(db, "Retten skal sørge for at saken blir forsvarlig behandlet.");
        var forskrift = await LovAsync(db, "Retten kan kreve at bostyreren stiller sikkerhet.");
        var blandet = await LovAsync(db, "Retten fastsetter sikkerheten.");
        db.RettskildeHjemler.AddRange(
            new RettskildeHjemmelEntitet { Id = Guid.NewGuid(), RettskildeId = forskrift.Id, HjemmelRettskildeId = konkurs.Id, HjemmelEid = $"{konkurs.Eli}/§1/ledd-1" },
            new RettskildeHjemmelEntitet { Id = Guid.NewGuid(), RettskildeId = blandet.Id, HjemmelRettskildeId = konkurs.Id, HjemmelEid = $"{konkurs.Eli}/§1/ledd-1" },
            new RettskildeHjemmelEntitet { Id = Guid.NewGuid(), RettskildeId = blandet.Id, HjemmelRettskildeId = prosess.Id, HjemmelEid = $"{prosess.Eli}/§1/ledd-1" });
        // Hjemmel-eId-ene treffer ekte noder, så hjemmelsvalideringen i andre tester i samme base ikke finner kildefeil her.
        await db.SaveChangesAsync();
        var regler = new GeneriskStandardregelTjeneste(db);

        var s = (await regler.LosAsync("retten", forskrift.Id))!;
        Assert.Equal((StandardregelUtfall.Lost, ting.Id), (s.Utfall, s.Referent!.BegrepId!.Value));
        Assert.Contains(s.Premisser, p => p.HjemmelRettskildeId == konkurs.Id && p.HjemmelEid == $"{konkurs.Eli}/§1/ledd-1");
        // Hjemmel også i en lov uten premisset: instansen er ikke gitt, og «retten» er de alminnelige domstolene.
        Assert.Equal(alm.Id, (await regler.LosAsync("retten", blandet.Id))!.Referent!.BegrepId!.Value);
    }

    [Fact]
    public void Instansmerket_gjelder_hoyesterett_og_lagmannsrettene_ikke_tingrettene()
    {
        Guid alm = Guid.NewGuid(), ting = Guid.NewGuid(), lag = Guid.NewGuid();
        Assert.Equal(Instansmerke.Kode, Instansmerke.For([alm], alm, ting));         // Høyesterett
        Assert.Equal(Instansmerke.Kode, Instansmerke.For([lag, alm], alm, ting));    // en lagmannsrett
        Assert.Null(Instansmerke.For([ting, alm], alm, ting));                       // en tingrett
        Assert.Null(Instansmerke.For([lag], alm, ting));                             // klassen Lagmannsrettene selv
        Assert.Null(Instansmerke.For([alm], null, ting));                            // klassen finnes ikke
    }

    // ---- «departementet» ----

    [Fact]
    public void Funngrunnene_for_departementet()
    {
        var dept = Guid.NewGuid();
        Assert.Null(DepartementetBindingTjeneste.Grunn(Svar("Klima- og miljødepartementet", dept), definerer: false));
        Assert.Equal("kilden_definerer", DepartementetBindingTjeneste.Grunn(Svar("Klima- og miljødepartementet", dept), definerer: true));
        Assert.Equal("ikke_departement", DepartementetBindingTjeneste.Grunn(Svar("STORTINGET", dept), definerer: false));
        Assert.Equal("ikke_departement", DepartementetBindingTjeneste.Grunn(Svar("Statsministerens kontor", dept), definerer: false));
        // En del av loven lagt til samme departement (andre skrivemåte) er ikke et annet departement.
        Assert.Null(DepartementetBindingTjeneste.Grunn(Svar("ARBEIDS- OG INKLUDERINGSDEPARTEMENTET", dept,
            "En del av loven er lagt til Arbeids- og inkluderingsdepartementet («…»)."), definerer: false));
        Assert.Equal("del_av_loven", DepartementetBindingTjeneste.Grunn(Svar("Nærings- og fiskeridepartementet", dept,
            "En del av loven er lagt til Arbeids- og inkluderingsdepartementet («…»)."), definerer: false));
        Assert.True(DepartementetBindingTjeneste.DefinererOrdet("Med departementet menes Finansdepartementet i lov 19. juni 1997 nr. 79."));
        Assert.False(DepartementetBindingTjeneste.DefinererOrdet("Departementet kan gi forskrift."));
        Assert.True(DepartementetBindingTjeneste.VariabeltDepartement("Løyve vert gjeve av vedkomande departement."));
        Assert.True(DepartementetBindingTjeneste.VariabeltDepartement("Virksomheten skal søke sitt overordnede departement."));
        Assert.False(DepartementetBindingTjeneste.VariabeltDepartement("Departementet kan gi forskrift om departementets saksbehandling."));
    }

    [Fact]
    public void Et_annet_navngitt_departement_i_leddet()
    {
        Guid hod = Guid.NewGuid(), kld = Guid.NewGuid(), nfd = Guid.NewGuid();
        var navn = new Dictionary<string, IReadOnlySet<Guid>>
        {
            ["helse- og omsorgsdepartementet"] = new HashSet<Guid> { hod }, ["klima- og miljødepartementet"] = new HashSet<Guid> { kld },
            ["nærings- og fiskeridepartementet"] = new HashSet<Guid> { nfd }, ["fiskeridepartementet"] = new HashSet<Guid> { Guid.NewGuid() },
            // Et gammelt navn som både er en nedlagt aktør og utgått navneform hos dagens departement.
            ["miljøverndepartementet"] = new HashSet<Guid> { Guid.NewGuid(), kld },
        };
        Assert.Equal(["Helse- og omsorgsdepartementet"], DepartementetBindingTjeneste.AndreDepartementer(
            "Helse- og omsorgsdepartementet eller den departementet bemyndiger kan kreve utredning.", navn, kld));
        Assert.Empty(DepartementetBindingTjeneste.AndreDepartementer(
            "Helse- og omsorgsdepartementets vedtak kan påklages til departementet.", navn, hod));
        // Lengste kjente navn vinner: «Nærings- og fiskeridepartementet» er ikke «Fiskeridepartementet».
        Assert.Empty(DepartementetBindingTjeneste.AndreDepartementer("Nærings- og fiskeridepartementet. Departementet kan …", navn, nfd));
        // Det gamle navnet på det samme departementet stopper ikke bindingen.
        Assert.Empty(DepartementetBindingTjeneste.AndreDepartementer("Miljøverndepartementet kan gi forskrift. Departementet kan …", navn, kld));
        // Ukjente navn (et utenlandsk departement) og ordet selv telles ikke.
        Assert.Empty(DepartementetBindingTjeneste.AndreDepartementer("Det amerikanske forsvarsdepartementet. Departementets vedtak.", navn, kld));
    }

    private static StandardregelSvar Svar(string referent, Guid id, params string[] merknader) =>
        new("departementet", GeneriskStandardregelTjeneste.AnsvarligDepartement, "Ansvarlig departement", StandardregelUtfall.Lost, "lovdata",
            Kantnode.Virksomhet(id), new KantnodeVisning("virksomhet", id, referent, null), Strukturkanter.Avledet, null,
            DateOnly.FromDateTime(DateTime.Today), null, null, "test", [], merknader);

    private static async Task<BegrepEntitet> KlasseAsync(RegelIdeDbContext db, string term, string? lenke = null, string? eid = null)
    {
        var finnes = await db.Begreper.FirstOrDefaultAsync(b => b.Begrepskategori == Nodetyper.Klasse && b.Term == term
            && (lenke == null || b.KildeUtenforKorpusLenker!.Contains(lenke)) && (eid == null || b.LovreferanseEid == eid));
        if (finnes is not null) return finnes;
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = Nodetyper.Klasse, Term = term, Status = "publisert", LovreferanseEid = eid,
            Kunnskapsstatus = lenke is null ? Strukturkanter.Tekstfunn : Strukturkanter.EksterntDokumentert,
            KildeUtenforKorpusType = lenke is null ? null : Strukturkanter.Register, KildeUtenforKorpusDokumentasjon = lenke is null ? null : Strukturkanter.Sekundaer,
            KildeUtenforKorpusTekst = lenke is null ? null : "Forvaltningsdatabasen: test", KildeUtenforKorpusLenker = lenke is null ? null : [lenke],
            Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = DomstolKlasserTjeneste.OppdagelsesKilde, OpprettetAv = "test",
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        await db.SaveChangesAsync();
        return b;
    }

    private static async Task<RettskildeEntitet> LovAsync(RegelIdeDbContext db, params string[] ledd)
    {
        var n = Guid.NewGuid().ToString("N")[..8];
        var eli = $"https://lovdata.no/eli/lov/2097/04/04/{n}/nor";
        var r = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), Doctype = "act", Kildetype = "Lov", Tittel = $"Testlov {n}", Eli = eli, OpprettetAv = "Test", Status = "Gjeldende",
            AknXml = "<akomaNtoso/>",
        };
        db.Rettskilder.Add(r);
        for (var i = 0; i < ledd.Length; i++)
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = r.Id, Eid = $"{eli}/§1/ledd-{i + 1}", KildeId = "x", NodeType = "ledd", Tekst = ledd[i],
                Sorteringsrekkefolge = i,
            });
        }
        await db.SaveChangesAsync();
        return r;
    }
}

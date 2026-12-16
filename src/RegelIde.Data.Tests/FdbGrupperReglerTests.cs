namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10] Reglene for enheter i gruppe og for identiteten til en enhet (rene funksjoner, ingen base og ikke
/// nettverk). Spørsmålene: hvem er medlem av hvilken gruppe, og kommer en enhet i etat (ikke gruppe) eller et selskap med? Blir en gruppe med færre
/// enn to egne aktører ingen klasse, og blir statsforvalterne (alle alt i én klasse) ikke laget på nytt? Kjennes en underenhet igjen som aktøren den
/// hører til (A3), også når navnet treffer en aktør med et annet orgnr? Blir kontorene til én etat ikke etaten (C6)? Opprettes en aktør uten orgnr bare
/// når det er tillatt (B2)?
/// </summary>
public class FdbGrupperReglerTests
{
    private static FdbTabellrad Rad(int id, string navn, int tf, string g, string? orgnr, string? kort = null) =>
        new(id, navn, kort, tf, g, 1000, "Prøvedepartementet", orgnr);

    private static FdbGrunndata Grunn(int id, int? overordnet, string? navn = null) => new(id, "", null, null, null, overordnet, navn, true, []);

    [Fact]
    public void Medlemmene_er_enhetene_med_gruppen_som_naermeste_overordnede()
    {
        var rader = new[]
        {
            Rad(1, "Prøverettene", 33, "20", null), Rad(2, "Nord prøverett", 33, "21", "900000002"), Rad(3, "Sør prøverett", 33, "21", "900000003"),
            Rad(4, "Prøveetatens høgskole", 33, "21", "900000004"), Rad(5, "Prøvekirken", 47, "20", null), Rad(6, "Tomgruppen", 33, "20", null),
            Rad(7, "Prøvesokn", 47, "21", "900000007"),
        };
        var grunndata = new Dictionary<int, FdbGrunndata>
        {
            [2] = Grunn(2, 1), [3] = Grunn(3, 1), [4] = Grunn(4, 99, "Prøveetaten"), [7] = Grunn(7, 5), [1] = Grunn(1, 50, "Prøveadministrasjonen"),
        };

        var g = FdbGrupperRegler.Grupper(rader, grunndata);

        var rettene = g.Single(x => x.Rad.Id == 1);
        Assert.Equal(("G1", "Prøveadministrasjonen"), (rettene.Regel, rettene.Overordnet));
        Assert.Equal([2, 3], rettene.Medlemmer.Select(m => m.Id).Order());
        Assert.Equal("GP", g.Single(x => x.Rad.Id == 5).Regel);
        Assert.Equal("GX1", g.Single(x => x.Rad.Id == 6).Regel);
        Assert.DoesNotContain(g, x => x.Medlemmer.Any(m => m.Id == 4)); // enhet i etat, ikke i gruppe
    }

    [Theory]
    [InlineData(5, 5, false, "statsforvalter", 5, false, "K3")]
    [InlineData(5, 5, false, "statsforvalter", 3, false, "K6")]
    [InlineData(1, 1, false, null, 0, false, "K2")]
    [InlineData(4, 4, false, null, 0, true, "K4")]
    [InlineData(4, 4, false, null, 0, false, "K1")]
    [InlineData(4, 4, true, "Prøverettene", 4, false, "K5")]
    public void Klasseregelen(int egne, int aktorer, bool egenKlasse, string? klasse, int antall, bool termTatt, string forventet)
    {
        var klasser = klasse is null ? new List<(string, int)>() : [(klasse, antall)];
        Assert.Equal(forventet, FdbGrupperRegler.Klasseregel(egne, aktorer, egenKlasse, klasser, termTatt).Regel);
    }

    private static FdbKatalogaktor Aktor(Guid id, string navn, string? orgnr) => new(id, navn, orgnr, false, [navn]);

    private static FdbRegisteroppslag Under(string orgnr, string mor, string navn) => new([], [(orgnr, mor, navn)], [], null);

    [Fact]
    public void En_underenhet_er_aktoren_den_horer_til_ogsa_naar_navnet_treffer_med_et_annet_orgnr()
    {
        var pod = Guid.NewGuid();
        var katalog = new[] { Aktor(pod, "PRØVEDIREKTORATET", "900000100") };
        var enhet = FdbGrupperRegler.SomVirksomhet(Rad(10, "Prøvedirektoratet", 33, "11", "900000101"));
        var forste = FdbStatligeRegler.Avstem([enhet], [], katalog);
        Assert.Equal("C3", forste.Single().Regel);
        Assert.True(FdbIdentitet.TrengerOppslag(forste.Single()));

        var ut = FdbIdentitet.Fullfor(forste, katalog, new Dictionary<int, FdbRegisteroppslag> { [10] = Under("900000101", "900000100", "PRØVEDIREKTORATET") },
            utenOrgnrTillatt: false).Single();

        Assert.Equal(("a", "A3", pod), (ut.Utfall, ut.Regel, ut.AktorId!.Value));
    }

    [Fact]
    public void Kontorene_til_en_etat_blir_ikke_etaten()
    {
        var etat = Guid.NewGuid();
        var katalog = new[] { Aktor(etat, "PRØVEETATEN", "900000200") };
        var kontor = new[] { Rad(21, "Prøvekontoret nord", 33, "21", "900000201"), Rad(22, "Prøvekontoret sør", 33, "21", "900000202") }
            .Select(FdbGrupperRegler.SomVirksomhet).ToList();
        var forste = FdbStatligeRegler.Avstem(kontor, [], katalog);
        var oppslag = new Dictionary<int, FdbRegisteroppslag>
        {
            [21] = Under("900000201", "900000200", "PRØVEETATEN NORD"), [22] = Under("900000202", "900000200", "PRØVEETATEN SØR"),
        };

        var ut = FdbIdentitet.Fullfor(forste, katalog, oppslag, utenOrgnrTillatt: false);

        Assert.All(ut, a => Assert.Equal(("c", "C6"), (a.Utfall, a.Regel)));
    }

    [Fact]
    public void En_aktiv_hovedenhet_blir_ny_og_en_slettet_blir_ny_uten_orgnr_bare_naar_det_er_tillatt()
    {
        var enheter = new[] { Rad(31, "Nyrådet", 33, "21", "900000301"), Rad(32, "Gamledirektoratet", 33, "11", "900000302") }
            .Select(FdbGrupperRegler.SomVirksomhet).ToList();
        var forste = FdbStatligeRegler.Avstem(enheter, [], []);
        var oppslag = new Dictionary<int, FdbRegisteroppslag>
        {
            [31] = new([new BrregEnhet { Organisasjonsnummer = "900000301", Navn = "NYRÅDET" }], [], [], null),
            [32] = new([], [], ["900000302 slettet 2016-01-01"], null),
        };

        var uten = FdbIdentitet.Fullfor(forste, [], oppslag, utenOrgnrTillatt: false);
        var med = FdbIdentitet.Fullfor(forste, [], oppslag, utenOrgnrTillatt: true);

        Assert.Equal(("b", "B1", "900000301"), (uten[0].Utfall, uten[0].Regel, uten[0].NyttOrgnr));
        Assert.Equal(("c", "C7"), (uten[1].Utfall, uten[1].Regel));
        Assert.Equal(("b", "B2", (string?)null), (med[1].Utfall, med[1].Regel, med[1].NyttOrgnr));
    }

    [Fact]
    public void Et_kontor_som_er_underenhet_av_en_annen_aktor_er_ikke_den_aktoren()
    {
        var distrikt = Guid.NewGuid();
        var katalog = new[] { Aktor(distrikt, "NORD PRØVEDISTRIKT", "900000500") };
        var enhet = FdbGrupperRegler.SomVirksomhet(Rad(51, "Prøvefogden i Nord", 33, "21", "900000501"));
        var forste = FdbStatligeRegler.Avstem([enhet], [], katalog);
        var ut = FdbIdentitet.Fullfor(forste, katalog,
            new Dictionary<int, FdbRegisteroppslag> { [51] = Under("900000501", "900000500", "PRØVEFOGDEN I NORD") }, utenOrgnrTillatt: true).Single();
        Assert.Equal(("c", "C7"), (ut.Utfall, ut.Regel));
    }

    [Fact]
    public void To_kontor_med_samme_nye_hovedenhet_blir_ikke_to_aktorer()
    {
        var enheter = new[] { Rad(61, "Prøvefogden, kontor A", 33, "21", "900000601"), Rad(62, "Prøvefogden, kontor B", 33, "21", "900000602") }
            .Select(FdbGrupperRegler.SomVirksomhet).ToList();
        var felles = new BrregEnhet { Organisasjonsnummer = "900000600", Navn = "PRØVEFOGDEN" };
        var oppslag = new Dictionary<int, FdbRegisteroppslag> { [61] = new([felles], [], [], null), [62] = new([felles], [], [], null) };
        var ut = FdbIdentitet.Fullfor(FdbStatligeRegler.Avstem(enheter, [], []), [], oppslag, utenOrgnrTillatt: false);
        Assert.All(ut, a => Assert.Equal(("c", "C6"), (a.Utfall, a.Regel)));
    }

    [Fact]
    public void Et_registeroppslag_som_feiler_gir_c9_ikke_en_ny_aktor()
    {
        var enhet = FdbGrupperRegler.SomVirksomhet(Rad(41, "Feilrådet", 33, "21", "900000401"));
        var forste = FdbStatligeRegler.Avstem([enhet], [], []);
        var ut = FdbIdentitet.Fullfor(forste, [], new Dictionary<int, FdbRegisteroppslag> { [41] = new([], [], [], "HTTP 500") }, utenOrgnrTillatt: true);
        Assert.Equal(("c", "C9"), (ut[0].Utfall, ut[0].Regel));
    }

    [Fact]
    public void En_underenhet_av_en_hovedenhet_som_ikke_er_en_enhet_i_Forvaltningsdatabasen_blir_aktor_uten_orgnr()
    {
        // De samiske videregående skolene: egne enheter i Forvaltningsdatabasen, underenheter av en felles hovedenhet som ikke er det.
        var enhet = FdbGrupperRegler.SomVirksomhet(Rad(71, "Prøveskole nord", 33, "0", "900000701"));
        var forste = FdbStatligeRegler.Avstem([enhet], [], []);
        var oppslag = new Dictionary<int, FdbRegisteroppslag> { [71] = Under("900000701", "900000700", "PRØVESKOLE NORD") };
        Assert.Equal(("b", "B3"), FdbIdentitet.Fullfor(forste, [], oppslag, utenOrgnrTillatt: true, new HashSet<string>()).Select(a => (a.Utfall, a.Regel)).Single());
        // Er hovedenheten en enhet i Forvaltningsdatabasen, eller er det ikke tillatt, opprettes ingenting.
        Assert.Equal("C7", FdbIdentitet.Fullfor(forste, [], oppslag, utenOrgnrTillatt: true, new HashSet<string> { "900000700" }).Single().Regel);
        Assert.Equal("C7", FdbIdentitet.Fullfor(forste, [], oppslag, utenOrgnrTillatt: false, new HashSet<string>()).Single().Regel);
    }

    [Theory]
    [InlineData("Statens prøvevesen", "Prøvedirektoratet", "STATENS PRØVEVESEN", "hovedkontor")]
    [InlineData("Prøveetaten", "Prøvedirektoratet", "PRØVEDIREKTORATET", "etat")]
    [InlineData("Prøvetilsynet", "Prøvetilsynet", "PRØVETILSYNET", null)]
    [InlineData("Prøvetilsynet", "Prøvetilsynet - hovedkontoret", "PRØVETILSYNET", null)]
    [InlineData("Prøvedirektoratet", "Prøvedirektoratet – direktoratet for prøver", "PRØVEDIREKTORATET", null)]
    [InlineData("Prøveetaten", "Prøvedirektoratet", "NOE ANNET", null)]
    public void Etat_og_hovedkontor_som_er_samme_aktor_deles_naar_navnene_skiller_dem(string etat, string hk, string aktor, string? forventet) =>
        Assert.Equal(forventet, ForvaltningsdatabaseEtatHovedkontorTjeneste.Deling(etat, hk, [aktor]));
}

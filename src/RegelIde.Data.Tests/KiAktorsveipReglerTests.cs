namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] De rene reglene uten database og nettverk. Spørsmålene: hvilke navn i en tekst er
/// kandidater, og hvilken klasse (a–e) gir katalogen og Enhetsregisteret? Treffene er bygget som registeret svarte 2026-12-07 (verifisert live
/// for Utdanningsdirektoratet, Skatteetaten, Klagenemnda og Patentstyret), ikke hentet i testen.
/// </summary>
public class KiAktorsveipReglerTests
{
    private static KiBrregTreff Treff(string orgnr, string navn, string sektor = "6100", bool aktiv = true, params string[] historikk) =>
        new(orgnr, navn, "ORGL", sektor, aktiv, null, null, historikk.Select(h => new BrregHistoriskNavn { Navn = h, FraDato = "1995-01-01", TilDato = "2011-01-03" }).ToList());

    [Fact]
    public void Kandidatene_er_organord_med_stor_forbokstav_og_genitiv_gir_grunnformen()
    {
        var funn = KiAktorsveipRegler.FinnKandidater(
            "Utdanningsdirektoratet fører tilsyn. Saken sendes Utdanningsdirektoratets klagenemnd, jf. Foretaksregisteret og Området.");
        Assert.Equal(["Utdanningsdirektoratet", "Utdanningsdirektoratet", "Foretaksregisteret"], funn.Select(f => f.Grunnform));
        Assert.True(funn[1].Genitiv);
        Assert.Equal("Utdanningsdirektoratets", funn[1].Tekst);
    }

    [Fact]
    public void Smaa_bokstaver_og_ord_etter_bindestrek_er_ikke_kandidater()
    {
        Assert.Empty(KiAktorsveipRegler.FinnKandidater("direktoratet kan be Arbeids- og velferdsetaten om opplysninger, jf. EØS-Tilsynet"));
    }

    [Fact]
    public void Flerordsmonsteret_fra_navnekandidatsveipet_er_med()
    {
        var funn = KiAktorsveipRegler.FinnKandidater("Saken avgjøres av Statens vegvesen og EOS-utvalget.");
        Assert.Contains(funn, f => f.Grunnform == "Statens vegvesen");
        Assert.Contains(funn, f => f.Grunnform == "EOS-utvalget");
    }

    private static KiAktorKjente Kjente()
    {
        var k = new KiAktorKjente();
        k.Aktorer["mattilsynet"] = (Guid.NewGuid(), "navneform");
        k.Aktorer["skatteetaten"] = (Guid.NewGuid(), "registernavn");
        k.Orgnr["974761076"] = k.Aktorer["skatteetaten"].VirksomhetId;
        k.Nodebegreper["kommunestyret"] = "klasse";
        k.Generiske.Add("utdanningsdirektoratet");
        k.Generiske.Add("departementet");
        return k;
    }

    [Fact]
    public void Kjent_navneform_og_nodebegrep_er_a_uten_oppslag()
    {
        Assert.Equal(("a", "A2"), Klasse(KiAktorsveipRegler.Klassifiser("Mattilsynet", Kjente(), null, null, [])));
        Assert.Equal(("a", "A3"), Klasse(KiAktorsveipRegler.Klassifiser("Kommunestyret", Kjente(), null, null, [])));
    }

    [Fact]
    public void Et_register_er_ikke_en_aktor()
    {
        Assert.Equal(("d", "D1"), Klasse(KiAktorsveipRegler.Klassifiser("Foretaksregisteret", Kjente(), null, null, [])));
        // Brønnøysundregistrene er flertall og en etat, ikke regel D1.
        Assert.NotEqual("D1", KiAktorsveipRegler.Klassifiser("Brønnøysundregistrene", Kjente(), [], null, []).Regel);
    }

    [Fact]
    public void Ett_eksakt_aktivt_treff_i_offentlig_forvaltning_er_b_ogsaa_naar_ordet_er_tagget_generisk()
    {
        var udir = Treff("970018131", "UTDANNINGSDIREKTORATET");
        var k = KiAktorsveipRegler.Klassifiser("Utdanningsdirektoratet", Kjente(), [udir, Treff("1", "NTL UTDANNINGSDIREKTORATET", "7000")], null, []);
        Assert.Equal(("b", "B1"), Klasse(k));
        Assert.Equal("970018131", k.Treff!.Orgnr);
        Assert.Equal("utdanningsdirektoratet", k.GeneriskNavneform);
    }

    [Fact]
    public void Mellomrom_i_registernavnet_slaas_sammen()
    {
        var k = KiAktorsveipRegler.Klassifiser("Lotteri- og stiftelsestilsynet", new KiAktorKjente(), [Treff("982391490", "LOTTERI-  OG STIFTELSESTILSYNET")], null, []);
        Assert.Equal("B1", k.Regel);
    }

    [Fact]
    public void Ingen_gjetting_flere_treff_utenfor_sektor_slettet_og_ingen_treff_er_e()
    {
        Assert.Equal("E1", KiAktorsveipRegler.Klassifiser("Klagenemnda", new KiAktorKjente(), [Treff("1", "KLAGENEMNDA"), Treff("2", "KLAGENEMNDA")], null, []).Regel);
        Assert.Equal("E2", KiAktorsveipRegler.Klassifiser("Utstyret", new KiAktorKjente(), [Treff("3", "UTSTYRET", "2100")], null, []).Regel);
        Assert.Equal("E6", KiAktorsveipRegler.Klassifiser("Vegtilsynet", new KiAktorKjente(), [Treff("4", "VEGTILSYNET", aktiv: false)], null, []).Regel);
        Assert.Equal("E3", KiAktorsveipRegler.Klassifiser("Studentombudet", new KiAktorKjente(), [Treff("5", "STUDENTOMBUDET VED UIO")], null, []).Regel);
        Assert.Equal("E4", KiAktorsveipRegler.Klassifiser("Valgdirektoratet", new KiAktorKjente(), null, "Tidsavbrudd", []).Regel);
    }

    [Fact]
    public void Et_generisk_ord_uten_treff_er_a5_ikke_e()
    {
        Assert.Equal(("a", "A5"), Klasse(KiAktorsveipRegler.Klassifiser("Departementet", Kjente(), [], null, [])));
    }

    [Fact]
    public void Treff_med_orgnr_som_alt_er_i_katalogen_er_a4()
    {
        var k = KiAktorsveipRegler.Klassifiser("Skatteetaten", new KiAktorKjente { Orgnr = { ["974761076"] = Guid.Empty } }, [Treff("974761076", "SKATTEETATEN")], null, []);
        Assert.Equal(("a", "A4"), Klasse(k));
    }

    [Fact]
    public void Et_historisk_navn_paa_en_enhet_er_c_med_enheten_og_flere_er_e5()
    {
        var skatteetaten = Treff("974761076", "SKATTEETATEN", historikk: "SKATTEDIREKTORATET");
        var k = KiAktorsveipRegler.Klassifiser("Skattedirektoratet", Kjente(), [], null, [skatteetaten]);
        Assert.Equal(("c", "C1"), Klasse(k));
        Assert.Equal("974761076", k.Treff!.Orgnr);
        Assert.NotNull(k.VirksomhetId); // målet er i katalogen
        var annen = Treff("999", "ANNEN ETAT", historikk: "SKATTEDIREKTORATET");
        Assert.Equal("E5", KiAktorsveipRegler.Klassifiser("Skattedirektoratet", Kjente(), [], null, [skatteetaten, annen]).Regel);
    }

    [Fact]
    public void Et_registernavn_med_bare_et_tillegg_gjor_ikke_lovens_navn_utgatt()
    {
        var e = Treff("974789221", "ETTERRETNINGSTJENESTEN E", historikk: "ETTERRETNINGSTJENESTEN");
        Assert.Equal("E7", KiAktorsveipRegler.Klassifiser("Etterretningstjenesten", new KiAktorKjente(), [], null, [e]).Regel);
    }

    [Fact]
    public void Et_tidligere_registernavn_som_brukes_i_en_senere_lov_er_e8_ikke_utgatt()
    {
        var skatteetaten = Treff("974761076", "SKATTEETATEN", historikk: "SKATTEDIREKTORATET"); // til 2011-01-03
        Assert.Equal("E8", KiAktorsveipRegler.Klassifiser("Skattedirektoratet", Kjente(), [], null, [skatteetaten], new DateOnly(2016, 5, 27)).Regel);
        Assert.Equal("C1", KiAktorsveipRegler.Klassifiser("Skattedirektoratet", Kjente(), [], null, [skatteetaten], new DateOnly(2005, 6, 17)).Regel);
        Assert.Equal(new DateOnly(2016, 5, 27), KiAktorsveipRegler.DatoFraEli("https://lovdata.no/eli/lov/2016/05/27/14/nor"));
    }

    // [Ny, prosjekteierens avgjørelse 2026-12-07, oppfølgeren] Oppretter lovteksten organet (B2)? Er et navn gått over i en kjent aktør (C2)? Teksten er
    // ordrett fra korpuset (forbrukerklageloven § 3 andre ledd, valgloven § 4-1 første ledd, forskrift om Norsk Pasientskadeerstatning § 1 andre ledd).

    [Fact]
    public void Opprettelsesreglene_O1_O2_O3()
    {
        var t1 = "Forbrukerklageutvalget er et faglig uavhengig forvaltningsorgan som ikke kan instrueres.";
        Assert.Equal("O1", KiAktorsveipRegler.Opprettelsesregel(t1, KiAktorsveipRegler.FinnKandidater(t1)[0]));
        var t3 = "Det oppnevnes en prøvenemnd (Prøvenemnda) for saker etter loven.";
        Assert.Equal("O3", KiAktorsveipRegler.Opprettelsesregel(t3, KiAktorsveipRegler.FinnKandidater(t3).Single(f => f.Grunnform == "Prøvenemnda")));
        var t0 = "Saken kan påklages til Pasientskadenemnda av den som krever erstatning.";
        Assert.Null(KiAktorsveipRegler.Opprettelsesregel(t0, KiAktorsveipRegler.FinnKandidater(t0)[0]));
        var kilde = "Håndbok – Del 1 Trafikkskilt (Vegdirektoratet).";
        Assert.Null(KiAktorsveipRegler.Opprettelsesregel(kilde, KiAktorsveipRegler.FinnKandidater(kilde).Single(f => f.Grunnform == "Vegdirektoratet")));
        Assert.Empty(KiAktorsveipRegler.FinnO2("Når åpning av gjeldsforhandling er avsagt, skal retten straks oppnevne en gjeldsnemnd."));
        var o2 = KiAktorsveipRegler.FinnO2("(1) Etter hvert stortingsvalg skal Stortinget oppnevne et riksvalgstyre som fungerer i fire år.").Single();
        Assert.Equal("riksvalgstyre", o2.Ord);
        Assert.Contains("riksvalgstyre", KiAktorsveipRegler.UbestemteFormer("Riksvalgstyret"));
        Assert.Contains("klagenemnd", KiAktorsveipRegler.UbestemteFormer("Klagenemnda"));
    }

    private static KiOpprettelse Opp(Guid kilde) => new(kilde, "§1/ledd-1", "O1", "…");

    [Fact]
    public void Opprettet_i_en_rettskilde_og_uten_treff_er_b2_og_gaar_foran_et_historisk_navn()
    {
        var kilde = Guid.NewGuid();
        Assert.Equal(("b", "B2"), Klasse(KiAktorsveipRegler.Klassifiser("Forbrukerklageutvalget", new KiAktorKjente(), [], null, [], null, [Opp(kilde)])));
        var helseklage = Treff("984936966", "NASJONALT KLAGEORGAN FOR HELSETJENESTEN", historikk: "PASIENTSKADENEMNDA");
        Assert.Equal("C1", KiAktorsveipRegler.Klassifiser("Pasientskadenemnda", new KiAktorKjente(), [], null, [helseklage]).Regel);
        Assert.Equal("B2", KiAktorsveipRegler.Klassifiser("Pasientskadenemnda", new KiAktorKjente(), [], null, [helseklage], null, [Opp(kilde)]).Regel);
    }

    [Fact]
    public void En_mulig_kortform_for_en_enhet_i_registeret_er_e10()
    {
        var nfr = Treff("970141669", "NORGES FORSKNINGSRÅD");
        Assert.Equal("E10", KiAktorsveipRegler.Klassifiser("Forskningsrådet", new KiAktorKjente(), [nfr], null, [], null, [Opp(Guid.NewGuid())]).Regel);
    }

    [Fact]
    public void Opprettet_i_flere_rettskilder_er_e9_og_et_treff_i_registeret_gaar_foran()
    {
        Assert.Equal("E9", KiAktorsveipRegler.Klassifiser("Klagenemnda", new KiAktorKjente(), [], null, [], null,
            [Opp(Guid.NewGuid()), Opp(Guid.NewGuid())]).Regel);
        Assert.Equal("B1", KiAktorsveipRegler.Klassifiser("Valgdirektoratet", new KiAktorKjente(), [Treff("916132727", "VALGDIREKTORATET")], null, [], null,
            [Opp(Guid.NewGuid())]).Regel);
    }

    [Fact]
    public void Sammenslaing_med_kjent_etterfolger_er_c2_og_uten_kjent_etterfolger_e3()
    {
        var vegvesen = Guid.NewGuid();
        var bevis = new KiAktorSammenslaing("Vegdirektoratet", 350, "Statens vegvesen", vegvesen, Guid.NewGuid(), "kap-XV/ledd-1", "Endr. i en rekke forskrifter");
        var k = KiAktorsveipRegler.Klassifiser("Vegdirektoratet", new KiAktorKjente(), [], null, [], null, null, bevis);
        Assert.Equal(("c", "C2"), Klasse(k));
        Assert.Equal(vegvesen, k.VirksomhetId);
        Assert.Equal("E3", KiAktorsveipRegler.Klassifiser("Rikstrygdeverket", new KiAktorKjente(), [], null, [], null, null,
            bevis with { NyVirksomhetId = null }).Regel);
    }

    [Fact]
    public void Et_navn_som_brukes_i_en_kilde_vedtatt_etter_endringen_er_e11_ikke_nedlagt()
    {
        // Juristrunde 2 (c2-01): endringsforskriften er fra 2019, og oreigningsforskrifta 2026 sier fortsatt «Vegdirektoratet er klageinstans».
        var bevis = new KiAktorSammenslaing("Vegdirektoratet", 350, "Statens vegvesen", Guid.NewGuid(), Guid.NewGuid(), "kap-XV/ledd-1", "Endr.",
            new DateOnly(2019, 12, 13));
        Assert.Equal("E11", KiAktorsveipRegler.Klassifiser("Vegdirektoratet", new KiAktorKjente(), [], null, [], new DateOnly(2026, 1, 1), null, bevis).Regel);
        Assert.Equal("C2", KiAktorsveipRegler.Klassifiser("Vegdirektoratet", new KiAktorKjente(), [], null, [], new DateOnly(2019, 12, 13), null, bevis).Regel);
    }

    // [Ny, prosjekteierens avgjørelse 2026-12-07 på #542] Ett organ per virksomhet eller skole (E12), et ord et navngitt organ «er» (E13), og et navn i
    // flertall som er gått over i en annen enhet (C3). Tekstene er ordrett fra korpuset.

    [Fact]
    public void Et_organ_hver_skole_eller_virksomhet_skal_ha_er_e12()
    {
        Assert.Contains("elevråd", KiAktorsveipRegler.FinnPerEnhet("Kvar grunnskole og vidaregåande skole skal ha eit elevråd som er valt av elevane ved skolen."));
        Assert.Contains("arbeidsmiljøutvalg", KiAktorsveipRegler.FinnPerEnhet(
            "(1) I virksomhet hvor det jevnlig sysselsettes minst 30 arbeidstakere, skal det være arbeidsmiljøutvalg, der arbeidsgiveren er representert."));
        // Riksvalgstyret er ett organ: «Etter hvert stortingsvalg skal Stortinget oppnevne …» sier ikke at hver enhet skal ha et.
        Assert.Empty(KiAktorsveipRegler.FinnPerEnhet("(1) Etter hvert stortingsvalg skal Stortinget oppnevne et riksvalgstyre som fungerer i fire år."));
        Assert.Equal("E12", KiAktorsveipRegler.Klassifiser("Elevrådet", new KiAktorKjente(), [], null, [], null, [Opp(Guid.NewGuid())], null, perEnhet: true).Regel);
    }

    [Fact]
    public void Et_ord_et_navngitt_organ_er_er_en_rolle_e13()
    {
        Assert.Contains("undersøkelsesmyndighet", KiAktorsveipRegler.FinnRolleord("Statens havarikommisjon er undersøkelsesmyndighet."));
        Assert.Contains("undersøkelsesmyndighet", KiAktorsveipRegler.FinnRolleord(
            "Statens havarikommisjon er undersøkelsesmyndighet som nevnt i forsvarsundersøkelsesloven § 4 første ledd."));
        // Med artikkel er det en definisjon av organet selv (O1), ikke en rolle.
        Assert.Empty(KiAktorsveipRegler.FinnRolleord("Pasientskadenemnda er et uavhengig forvaltningsorgan opprettet med hjemmel i pasientskadeloven § 16."));
        Assert.Equal("E13", KiAktorsveipRegler.Klassifiser("Undersøkelsesmyndigheten", new KiAktorKjente(), [], null, [], null, [Opp(Guid.NewGuid())], null,
            rolle: true).Regel);
    }

    [Fact]
    public void Et_navn_i_flertall_som_er_gaatt_over_i_en_annen_enhet_er_c3()
    {
        var bevis = new KiAktorSammenslaing("Regionvegkontoret", 7, "Statens vegvesens", Guid.NewGuid(), Guid.NewGuid(), "kap-XIII/ledd-1", "Endr.",
            new DateOnly(2019, 12, 13)) { Flertall = true };
        var k = KiAktorsveipRegler.Klassifiser("Regionvegkontoret", new KiAktorKjente(), [], null, [], new DateOnly(2019, 12, 13), null, bevis);
        Assert.Equal(("c", "C3"), Klasse(k));
        Assert.Equal(bevis.NyVirksomhetId, k.VirksomhetId);
        // E12 stopper bare B2: korpuset har også «hver … skal ha et regionvegkontor», men navnet er fortsatt C3.
        Assert.Equal("C3", KiAktorsveipRegler.Klassifiser("Regionvegkontoret", new KiAktorKjente(), [], null, [], new DateOnly(2019, 12, 13), null, bevis,
            perEnhet: true).Regel);
    }

    [Fact]
    public void Forvaltningsnivaa_bare_for_komm_og_fylk()
    {
        Assert.Equal("kommune", KiAktorsveipTjeneste.Forvaltningsnivaa("KOMM"));
        Assert.Equal("fylkeskommune", KiAktorsveipTjeneste.Forvaltningsnivaa("FYLK"));
        Assert.Null(KiAktorsveipTjeneste.Forvaltningsnivaa("ORGL"));
    }

    [Fact]
    public void Endringsformelen_gir_bevis_for_en_sammenslaing()
    {
        var bevis = KiAktorsveipRegler.FinnEndringsformel("I § 3 skal «Stiftelsestilsynet» endres til «Lotteri- og stiftelsestilsynet».", "Stiftelsestilsynet").ToList();
        Assert.Equal("Lotteri- og stiftelsestilsynet", Assert.Single(bevis).Ny);
    }

    [Fact]
    public void Spor_en_maskinelt_foreslatt_aktor_er_ikke_kvalitetssikret()
    {
        Assert.False(Spor.ErNodeKvalitetssikret(Strukturkanter.MaskineltForeslatt, KiAktorsveipTjeneste.KildeNyAktor));
        Assert.True(Spor.ErNodeKvalitetssikret(Strukturkanter.Godkjent, "seed"));
        var merke = LeddMerke.ForVirksomhet(new Virksomhet { Navn = "UTDANNINGSDIREKTORATET", Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = KiAktorsveipTjeneste.KildeNyAktor }, Presisjonsregister.Standard);
        Assert.True(merke.Maskinelt);
        Assert.False(merke.Kvalitetssikret);
        Assert.False(LeddMerke.ForVirksomhet(new Virksomhet { Navn = "X", OppdagelsesKilde = "seed" }, Presisjonsregister.Standard).Maskinelt);
    }

    private static (string, string) Klasse(KiAktorKlassifisering k) => (k.Klasse, k.Regel);
}

using RegelIde.Data.Strukturkonvertering;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, oppdraget 2026-12-16] KI-sveipet for aktører uten hjemmel (docs/37 §12): de rene delene uten database og nettverk. Spørsmålene: hvem er med i
/// målgruppen og hvorfor ikke de andre, hvilke ledd nevner en aktør, hvilke utsagn gjelder aktøren, og hva koster KI-laget før det kjøres?
/// </summary>
public class KiSveipAktorerTests
{
    private static AktorMalgruppeFakta Fakta(string? niva = null, string? type = null, bool nedlagt = false, bool egen = false, params string[] klasser) =>
        new(Guid.NewGuid(), "X", niva, type, nedlagt, egen, klasser);

    [Fact]
    public void Malgruppen_er_aktorer_uten_egen_hjemmelskant_som_ikke_er_dekket_av_en_klasse()
    {
        Assert.Equal(AktorMalgruppeRegler.Med, AktorMalgruppeRegler.Vurder(Fakta()).Regel);
        Assert.Equal(AktorMalgruppeRegler.Med, AktorMalgruppeRegler.Vurder(Fakta(niva: "stat")).Regel);
        Assert.Equal(AktorMalgruppeRegler.EgenHjemmelskant, AktorMalgruppeRegler.Vurder(Fakta(egen: true)).Regel);
        Assert.Equal(AktorMalgruppeRegler.KommunalKlasse, AktorMalgruppeRegler.Vurder(Fakta(niva: "kommune")).Regel);
        Assert.Equal(AktorMalgruppeRegler.KommunalKlasse, AktorMalgruppeRegler.Vurder(Fakta(niva: "fylkeskommune")).Regel);
        var klasse = AktorMalgruppeRegler.Vurder(Fakta(klasser: ["helseforetak"]));
        Assert.Equal(AktorMalgruppeRegler.DekketAvKlasse, klasse.Regel);
        Assert.Contains("«helseforetak»", klasse.Grunn);
    }

    [Fact]
    public void Nedlagte_og_organisatoriske_enheter_er_utelatt_foran_de_andre_reglene()
    {
        // D2 (docs/37 §11.14): en enhet bare Forvaltningsdatabasen nevner, får ingen egne kanter, selv uten hjemmelskant.
        Assert.Equal(AktorMalgruppeRegler.OrganisatoriskEnhet, AktorMalgruppeRegler.Vurder(Fakta(type: "organisatorisk_enhet")).Regel);
        Assert.Equal(AktorMalgruppeRegler.Nedlagt, AktorMalgruppeRegler.Vurder(Fakta(nedlagt: true, egen: true)).Regel);
    }

    private static readonly Guid Ft = Guid.NewGuid(), Pol = Guid.NewGuid(), Sv = Guid.NewGuid();

    private static Navneformsok Sok() => new([
        (Ft, "Finanstilsynet"), (Ft, "FINANSTILSYNET"), (Pol, "POLITIET"), (Pol, "Politi- og lensmannsetaten"), (Sv, "Statens vegvesen"), (Sv, "SV"),
    ]);

    [Theory]
    [InlineData("Finanstilsynet kan gi forskrift.", true)]
    [InlineData("etter samtykke fra Finanstilsynets styre", true)] // genitiv
    [InlineData("Finanstilsynet-saken", true)] // bindestreken er ikke bokstav eller siffer, så navnet står som helt ord
    [InlineData("EØS-finanstilsynet", false)] // liten forbokstav: ikke navneformen
    [InlineData("Finanstilsynetsjef", false)] // ikke hele ord
    public void Navnet_treffes_som_helt_ord_med_valgfri_genitiv(string tekst, bool treff)
        => Assert.Equal(treff, Sok().Finn(tekst).Contains(Ft));

    [Fact]
    public void Registernavnet_i_versaler_treffer_ikke_ordet_i_liten_bokstav()
    {
        // «politiet» er ikke navneformen «POLITIET» (CLAUDE.md §0: loven definerer, registeret beskriver).
        Assert.Empty(Sok().Finn("Saken meldes til politiet."));
        Assert.Contains(Pol, Sok().Finn("Politi- og lensmannsetaten skal varsles."));
    }

    [Fact]
    public void Former_kortere_enn_tre_tegn_soekes_ikke()
    {
        Assert.Empty(Sok().Finn("Kontakt SV om saken."));
        Assert.Contains(Sv, Sok().Finn("Statens vegvesen kan treffe vedtak."));
    }

    [Theory]
    [InlineData("Finanstilsynet", true)]
    [InlineData("finanstilsynet", true)] // lasteren slår opp uten skille på store og små bokstaver
    [InlineData("Finanstilsynets", true)]
    [InlineData("departementet", false)]
    public void Tekstformen_paa_aktorplass_gjenkjennes_som_lasteren_gjor(string tekstform, bool treff) =>
        Assert.Equal(treff, Sok().AktorerFor(tekstform).Contains(Ft));

    private static StrukturUtsagn U(string id, string eid, string? fra, string? til) =>
        new(id, eid, "sitat", "kompetanse", "vedtak", fra, til, null, "positiv", null, null, null, null, null);

    private static StrukturAktor A(string id, string form) => new(id, form, [], [], 1, null, null, null, null, null, null);

    [Fact]
    public void Bare_utsagn_der_en_aktor_som_er_nevnt_i_leddet_er_avsender_eller_motpart_beholdes()
    {
        var dok = new Strukturdokument("F", "eli", [], "test", 3,
            [A("a1", "Finanstilsynet"), A("a2", "departementet"), A("a3", "Statens vegvesen"), A("a4", "Kongen")],
            [
                U("u1", "§1/ledd-1", "a1", null), // Finanstilsynet avsender: med
                U("u2", "§1/ledd-1", "a2", "a1"), // departementet → Finanstilsynet: med (motpart)
                U("u3", "§1/ledd-1", "a4", null), // Kongen: ikke målgruppen
                U("u4", "§2/ledd-1", "a3", null), // Statens vegvesen, men leddet er ikke tillatt for vegvesenet
                U("u5", "§1/ledd-1", "a3", null), // Statens vegvesen i §1: ikke nevnt der etter treffene
            ]);
        var tillatt = new Dictionary<string, HashSet<Guid>>(StringComparer.Ordinal) { ["§1/ledd-1"] = [Ft], ["§2/ledd-1"] = [Ft] };

        var avgrenset = Sok().Avgrens(dok, tillatt);

        Assert.Equal(["u1", "u2"], avgrenset.Utsagn.Select(u => u.Id));
        Assert.Equal(["a1", "a2"], avgrenset.Aktorer.Select(a => a.Id)); // Kongen og vegvesenet tagges ikke
    }

    [Fact]
    public void Anslaget_teller_kall_etter_oppdelingen_og_bare_for_kilder_uten_lagret_fil()
    {
        var lang = new string('x', 5000);
        var g1 = new Strukturkonverteringsgrunnlag("F1", "eli1", [
            new Strukturnode("F1", "eli1", "§1/ledd-1", "ledd", null, lang), new Strukturnode("F1", "eli1", "§1/ledd-2", "ledd", null, lang)]);
        var g2 = new Strukturkonverteringsgrunnlag("F2", "eli2", [new Strukturnode("F2", "eli2", "§1/ledd-1", "ledd", null, "kort")]);

        var a = KiSveipPrioriterteTjeneste.Anslag([(g1, false), (g2, true)]);

        Assert.Equal(3, a.Kall); // to deler for F1 (5 000 + 5 000 > 6 000), én for F2
        Assert.Equal(2, a.KallUtenFil);
        Assert.Equal(1, a.KilderMedFil);
        Assert.True(a.InnTokens > 2 * (KiStrukturkonverterer.SystemInstruks.Length / 4));
        Assert.Null(a.KostnadEur); // [ENDRET 2026-12-24] uten konfigurert pris er kostnaden ukjent, ikke listeprisen for en annen modell
        var medPris = KiSveipPrioriterteTjeneste.Anslag([(g1, false), (g2, true)], new KiPris(1m, 2m));
        Assert.Equal(Math.Round((medPris.InnTokens * 1m + medPris.UtTokens * 2m) / 1_000_000m, 2), medPris.KostnadEur);
    }

    // ---------------------------------------------------------------- [Ny, oppdraget 2026-12-17] Kommunene som er nevnt med egennavn (docs/37 §13)

    [Fact]
    public void Kommunemalgruppen_er_kommunene_og_fylkeskommunene_som_lever_ogsaa_med_egne_kanter_og_klasse()
    {
        Assert.Equal(AktorMalgruppeRegler.KommuneMed, AktorMalgruppeRegler.VurderKommune(Fakta(niva: "kommune")).Regel);
        Assert.Equal(AktorMalgruppeRegler.KommuneMed, AktorMalgruppeRegler.VurderKommune(Fakta(niva: "fylkeskommune", egen: true, klasser: ["kommune"])).Regel);
        Assert.Equal(AktorMalgruppeRegler.IkkeKommune, AktorMalgruppeRegler.VurderKommune(Fakta(niva: "stat")).Regel);
        Assert.Equal(AktorMalgruppeRegler.IkkeKommune, AktorMalgruppeRegler.VurderKommune(Fakta()).Regel);
        Assert.Equal(AktorMalgruppeRegler.Nedlagt, AktorMalgruppeRegler.VurderKommune(Fakta(niva: "kommune", nedlagt: true)).Regel);
        // Den andre målgruppen er uendret: kommunene er fortsatt utelatt der (X3).
        Assert.Equal(AktorMalgruppeRegler.KommunalKlasse, AktorMalgruppeRegler.Vurder(Fakta(niva: "kommune")).Regel);
    }

    [Theory]
    [InlineData("Oslo kommune", true)]
    [InlineData("Møre og Romsdal fylkeskommune", true)]
    [InlineData("Voss herad", true)]
    [InlineData("Kárášjoga gielda", true)]
    [InlineData("Kaivuonon komuuni", true)]
    [InlineData("Osloven tjïelte", true)]
    [InlineData("Nordre Follo kommune", true)]
    [InlineData("Oslo", false)] // stedsnavnet alene treffer Oslo tingrett og Oslo politidistrikt
    [InlineData("OSLO KOMMUNE", false)] // registernavnet i versaler
    [InlineData("kommune", false)]
    [InlineData("Fylkeskommune", false)] // ingen egennavn foran
    [InlineData("en kommune", false)]
    public void En_kommune_sokes_bare_med_egennavnet(string form, bool egennavn) => Assert.Equal(egennavn, KommunaleNavneformer.ErEgennavn(form));

    [Fact]
    public void Kommunens_egennavn_treffer_ogsaa_i_genitiv_men_ikke_det_generiske_kommunen()
    {
        Guid oslo = Guid.NewGuid(), follo = Guid.NewGuid(), nordreFollo = Guid.NewGuid();
        var sok = new Navneformsok([(oslo, "Oslo kommune"), (follo, "Follo kommune"), (nordreFollo, "Nordre Follo kommune")]);
        Assert.Contains(oslo, sok.Finn("Oslo kommune kan gi forskrift om parkering."));
        Assert.Contains(oslo, sok.Finn("etter samtykke fra Oslo kommunes bystyre"));
        Assert.Empty(sok.Finn("Kommunen kan gi forskrift. Saken avgjøres av kommunen."));
        Assert.Empty(sok.Finn("Oslo tingrett og Oslo politidistrikt"));
        // Lengste form først: «Nordre Follo kommune» er ikke «Follo kommune».
        Assert.Equal([nordreFollo], sok.Finn("Nordre Follo kommune skal varsles."));
    }
}

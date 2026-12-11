using System.Text.Json.Nodes;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Den åpne katalogen (docs/38 §5). Uten base: byggeren er en ren funksjon.
/// Spørsmålene: har hver tjenestefil det CPSV-AP-NO 1.2 krever (identifikator, tittel, beskrivelse, kompetent organ med type, kontaktpunkt,
/// mulig resultat)? Peker kompetent organ på organisasjonskatalogen når orgnr finnes, og på en klasse-IRI ellers? Peker hjemmelen på ELI-en
/// ned på paragraf, med leddet i ri:eId og en lesbar henvisning? Står klageinstansen og vilkårene med hjemmel i utvidelsen? Har filene versjon,
/// dato og lisensen NLOD 2.0 fra EUs liste? Er livshendelsen typet i Digdirs vokabular? Gir samme inndata samme filer?
/// </summary>
public class ApenTjenestekatalogJsonLdTests
{
    private static readonly KatalogValg Valg = new("1.0.0", new DateOnly(2026, 12, 11), KatalogValg.StandardBasisUrl);
    private const string Ftrl = "https://lovdata.no/eli/lov/1997/02/28/19/nor";

    private static (TjenestefasitFil Fil, IReadOnlyList<KatalogTjeneste> Tjenester) Oppsett()
    {
        var katalog = new TjenestefasitKatalog("sykt-barn", "Rettigheter", "Beskrivelse av katalogen.",
            [new("Alvorlig sykt barn", "alvorlig-sykt-barn", "Familien har et alvorlig sykt barn.",
                ["https://data.norge.no/vocabulary/life-event-type#becoming-a-caretaker"], "Ikke i vokabularet.")]);
        var rad = new TjenestefasitRad("pleiepenger", "Pleiepenger", null, "ytelse", "stat", null, "B.", [], [], [], [],
            Resultat: new TjenestefasitResultat("Vedtak om pleiepenger", "financial-benefit"), Sektor: "SOCI");
        var kommunerad = new TjenestefasitRad("avlastning", "Avlastning", null, "ytelse", "kommune", null, "B.", [], [], [], [],
            Resultat: new TjenestefasitResultat("Vedtak om avlastningstiltak", "rights"));
        var fil = new TjenestefasitFil("Test", Ftrl, new() { ["ftrl"] = Ftrl }, [rad, kommunerad], katalog);

        var nav = new KatalogAktor("virksomhet", "Arbeids- og velferdsetaten", "889640782");
        var trygderetten = new KatalogAktor("virksomhet", "Trygderetten", "974761084");
        var ledd = new KatalogHjemmel(Ftrl, "§9-10/ledd-1", "folketrygdloven", "lov");
        var pleiepenger = new KatalogTjeneste("pleiepenger", "Pleiepenger ved sykt barn", "Erstatter tapt inntekt.", "master", "stat", "faglig_vurdert",
            ["Medlem"], ["Alvorlig sykt barn"], "Vedtak om pleiepenger", "https://www.nav.no/kontaktoss",
            [ledd, new KatalogHjemmel(Ftrl, "§9-10/ledd-2", "folketrygdloven", "lov")],
            [
                new("ansvarlig", "K", "vedtak", null, nav, null, "vedtak etter folketrygdloven", "faglig_vurdert", "fortolkning",
                    new KatalogHjemmel(Ftrl, "§21-11/ledd-1", "folketrygdloven", "lov")),
                new("klageinstans", "K", "overproving", "anke", trygderetten, nav, "anke", "faglig_vurdert", "tekstfunn",
                    new KatalogHjemmel(Ftrl, "§21-12/ledd-1", "folketrygdloven", "lov")),
            ],
            [new("v1", "Medlem av folketrygden", "Søkeren er medlem.", "materiell", "regelbasert", [ledd, new KatalogHjemmel(Ftrl, "§2-1/ledd-1", "folketrygdloven", "lov")])],
            [new("Søke om pleiepenger", "soke", [new("nav.no", "https://www.nav.no/pleiepenger-barn")], [new KatalogHjemmel(Ftrl, "§21-2/ledd-1", "folketrygdloven", "lov")])],
            ["Et hull."]);
        var avlastning = new KatalogTjeneste("avlastning", "Avlastning", "Pårørendestøtte.", "master", "kommune", "faglig_vurdert", [], ["Alvorlig sykt barn"],
            "Vedtak om avlastningstiltak", "Helse- og omsorgstjenesten i kommunen der familien bor", [],
            [new("ansvarlig", "F", "sorge_for", null, new KatalogAktor(Nodetyper.Klasse, "kommune", null), null, "pårørendestøtte", "faglig_vurdert", "tekstfunn", null)],
            [], [], []);
        return (fil, [pleiepenger, avlastning]);
    }

    private static JsonObject Fil(string navn)
    {
        var (fil, tjenester) = Oppsett();
        return ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg)[navn];
    }

    [Fact]
    public void Gir_en_fil_per_tjeneste_og_katalogen()
    {
        var (fil, tjenester) = Oppsett();
        Assert.Equal(["avlastning.jsonld", "catalog.jsonld", "pleiepenger.jsonld"], ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg).Keys);
    }

    [Fact]
    public void Tjenesten_har_det_CPSV_AP_NO_krever_med_versjon_dato_og_lisens()
    {
        var t = Fil("pleiepenger.jsonld");
        Assert.NotNull(t["@context"]);
        Assert.Equal("cpsv:PublicService", (string?)t["@type"]);
        Assert.Equal("https://finnuro.github.io/regel-ide/katalog/tjenester/pleiepenger.jsonld", (string?)t["dct:identifier"]);
        Assert.Equal("nb", (string?)t["dct:title"]!["@language"]);
        Assert.Equal("Erstatter tapt inntekt.", (string?)t["dct:description"]!["@value"]);
        Assert.Equal("1.0.0", (string?)t["owl:versionInfo"]);
        Assert.Equal("2026-12-11", (string?)t["dct:modified"]!["@value"]);
        Assert.Equal("http://publications.europa.eu/resource/authority/licence/NLOD_2_0", (string?)t["dct:license"]!["@id"]);
        var kontakt = t["cv:contactPoint"]!.AsArray().Single()!;
        Assert.Equal(("cv:ContactPoint", "https://www.nav.no/kontaktoss"), ((string?)kontakt["@type"], (string?)kontakt["cv:contactPage"]!["@id"]));
        var resultat = t["cpsvno:hasPossibleOutput"]!.AsArray().Single()!;
        Assert.Equal("https://data.norge.no/vocabulary/service-output-type#financial-benefit", (string?)resultat["dct:type"]!["@id"]);
        Assert.NotNull(resultat["dct:description"]);
        Assert.Equal("http://publications.europa.eu/resource/authority/data-theme/SOCI", (string?)t["cv:sector"]![0]!["@id"]);
    }

    [Fact]
    public void Kompetent_organ_er_organisasjonskatalogen_for_orgnr_og_en_klasse_iri_ellers()
    {
        var nav = Fil("pleiepenger.jsonld")["cv:hasCompetentAuthority"]!.AsArray().Single()!;
        Assert.Equal("https://organization-catalog.fellesdatakatalog.digdir.no/organizations/889640782", (string?)nav["@id"]);
        Assert.Equal(("cv:PublicOrganisation", "Arbeids- og velferdsetaten"), ((string?)nav["@type"], (string?)nav["skos:prefLabel"]!["@value"]));
        Assert.NotNull(nav["dct:spatial"]);
        Assert.Equal("https://organization-catalog.fellesdatakatalog.digdir.no/organizations/889640782",
            (string?)Fil("pleiepenger.jsonld")["cv:ownedBy"]![0]!["@id"]); // påkrevd for cpsvno:Service
        Assert.Null(Fil("pleiepenger.jsonld")["dct:isPartOf"]); // peker på en tjeneste i CPSV-AP-NO, ikke på katalogen

        var kommune = Fil("avlastning.jsonld")["cv:hasCompetentAuthority"]!.AsArray().Single()!;
        Assert.Equal("https://finnuro.github.io/regel-ide/katalog/tjenester/aktorer/klasse/kommune", (string?)kommune["@id"]);
        Assert.Equal("klasse", (string?)kommune["ri:aktortype"]);
        // Lokalt kontaktpunkt uten felles adresse: tekst, ingen gjettet lenke.
        Assert.Null(Fil("avlastning.jsonld")["cv:contactPoint"]![0]!["cv:contactPage"]);
    }

    [Fact]
    public void Hjemmelen_peker_pa_ELI_ned_pa_paragraf_med_leddet_og_en_henvisning()
    {
        var t = Fil("pleiepenger.jsonld");
        var paragrafer = t["cv:hasLegalResource"]!.AsArray().Select(x => (string?)x!["@id"]).ToList();
        Assert.Contains($"{Ftrl}/§9-10", paragrafer);
        Assert.Contains($"{Ftrl}/§21-12", paragrafer); // premissenes hjemler er med
        var p910 = t["cv:hasLegalResource"]!.AsArray().First(x => (string?)x!["@id"] == $"{Ftrl}/§9-10")!;
        Assert.Equal(["§9-10/ledd-1", "§9-10/ledd-2"], p910["ri:eId"]!.AsArray().Select(x => (string?)x));
        Assert.Equal("https://lovdata.no/lov/1997-02-28-19/§9-10", (string?)p910["rdfs:seeAlso"]!["@id"]);
        Assert.Equal("https://data.norge.no/vocabulary/legal-resource-type#act", (string?)p910["dct:type"]!["@id"]);
        Assert.Equal("folketrygdloven § 9-10 første ledd", (string?)t["ri:hjemmel"]![0]!["ri:henvisning"]!["@value"]);
    }

    [Fact]
    public void Klageinstans_og_vilkar_med_hjemmel_star_i_utvidelsen()
    {
        var t = Fil("pleiepenger.jsonld");
        var klage = t["ri:klageinstans"]!.AsArray().Single()!;
        Assert.Equal(("overproving", "anke"), ((string?)klage["ri:type"], (string?)klage["ri:undertype"]));
        Assert.Equal("https://organization-catalog.fellesdatakatalog.digdir.no/organizations/974761084", (string?)klage["ri:aktor"]!["@id"]);
        Assert.Equal("folketrygdloven § 21-12 første ledd", (string?)klage["ri:hjemmel"]!["ri:henvisning"]!["@value"]);
        var vilkar = t["cv:holdsRequirement"]!.AsArray().Single()!;
        Assert.Equal(("cv:Requirement", "https://finnuro.github.io/regel-ide/katalog/tjenester/pleiepenger.jsonld#v1"),
            ((string?)vilkar["@type"], (string?)vilkar["dct:identifier"]));
        Assert.Equal(2, vilkar["ri:hjemmel"]!.AsArray().Count);
        Assert.Equal("Et hull.", (string?)t["ri:kjentHull"]![0]!["@value"]);
    }

    [Fact]
    public void Livshendelsen_er_typet_i_Digdirs_vokabular_og_katalogen_lister_tjenestene()
    {
        var livshendelse = Fil("pleiepenger.jsonld")["cv:isGroupedBy"]!.AsArray().Single()!;
        Assert.Equal("cv:LifeEvent", (string?)livshendelse["@type"]);
        Assert.Equal("https://data.norge.no/vocabulary/life-event-type#becoming-a-caretaker", (string?)livshendelse["dct:type"]![0]!["@id"]);
        Assert.NotNull(livshendelse["cv:contactPoint"]);

        var katalog = Fil("catalog.jsonld");
        Assert.Equal("dcat:Catalog", (string?)katalog["@type"]);
        Assert.Equal(2, katalog["dcatno:containsService"]!.AsArray().Count);
        Assert.NotNull(katalog["dct:publisher"]);
        Assert.Equal("http://publications.europa.eu/resource/authority/licence/NLOD_2_0", (string?)katalog["dct:license"]!["@id"]);
    }

    [Fact]
    public void Katalogen_har_malt_presisjon_fra_registeret_eller_ikke_malt()
    {
        var (fil, tjenester) = Oppsett();
        Assert.Equal("ikke målt", (string?)ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg)["catalog.jsonld"]["ri:presisjon"]);
        var regel = Presisjonsregister.Standard.SlaOpp(Presisjonsfelt.Tjeneste, "fasit:tjenester/sykt-barn.json:pleiepenger");
        Assert.Equal("tjenestefasit-sykt-barn", regel?.Id);
        var p = ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg, regel)["catalog.jsonld"]["ri:presisjon"]!;
        Assert.Equal((regel!.Maling!.Riktige, regel.Maling.N, "ki-jurist"), ((int)p["ri:riktige"]!, (int)p["ri:n"]!, (string?)p["ri:maltAv"]));
    }

    [Fact]
    public void Samme_inndata_gir_samme_filer()
    {
        var (fil, tjenester) = Oppsett();
        var a = ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg).ToDictionary(x => x.Key, x => ApenTjenestekatalogJsonLd.Serialiser(x.Value));
        var b = ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg).ToDictionary(x => x.Key, x => ApenTjenestekatalogJsonLd.Serialiser(x.Value));
        Assert.Equal(a, b);
        Assert.Contains("«", ApenTjenestekatalogJsonLd.Serialiser(new JsonObject { ["x"] = "«ø»" })); // ekte UTF-8, ikke \\uXXXX
    }

    [Theory]
    [InlineData("§3-2/ledd-1/punkt-6/punkt-2", "helse- og omsorgstjenesteloven § 3-2 første ledd punkt 6 punkt 2")]
    [InlineData("§9-6/ledd-7", "helse- og omsorgstjenesteloven § 9-6 sjuende ledd")]
    public void Henvisningen_gjetter_ikke_bokstav_eller_nummer(string eid, string forventet) =>
        Assert.Equal(forventet, ApenTjenestekatalogJsonLd.Henvisning(new KatalogHjemmel("https://lovdata.no/eli/lov/2011/06/24/30/nor", eid,
            "helse- og omsorgstjenesteloven", "lov")));

    [Theory]
    [InlineData("Folketrygdloven – ftrl", "Lov om folketrygd", "folketrygdloven")]
    [InlineData("Pasientreiseforskriften", "Forskrift om …", "pasientreiseforskriften")]
    [InlineData(null, "Forskrift om individuell plan ved ytelse av velferdstjenester", "Forskrift om individuell plan ved ytelse av velferdstjenester")]
    public void Kildenavnet_er_kortnavnet_uten_forkortelse(string? kortnavn, string tittel, string forventet) =>
        Assert.Equal(forventet, ApenTjenestekatalogTjeneste.Kildenavn(kortnavn, tittel));
}

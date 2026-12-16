using System.Text.Json.Nodes;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Den åpne katalogen (docs/38 §5). Uten base: byggeren er en ren funksjon.
/// Spørsmålene: har hver tjenestefil det CPSV-AP-NO 1.2 krever (identifikator, tittel, beskrivelse, kompetent organ med type, kontaktpunkt,
/// mulig resultat)? Peker kompetent organ på organisasjonskatalogen når orgnr finnes, og på en klasse-IRI ellers? Peker hjemmelen på ELI-en
/// ned på paragraf, med leddet i ri:eId og en lesbar henvisning? Står klageinstansen og vilkårene med hjemmel i utvidelsen? Har filene versjon,
/// dato og lisensen NLOD 2.0 fra EUs liste? Er livshendelsen typet i Digdirs vokabular? Gir samme inndata samme filer?
/// [Utvidet, #566, 2026-12-16] Får en konsument alle tjenestene i én fil? Er alle IRI-ene gyldige URI-er? Har tjenesten en kort, stabil
/// dct:identifier lik filnavnet? Svarer IRI-ene til livshendelsen og klassene (de har en side med de samme dataene)?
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
        Assert.Equal(["avlastning.jsonld", "catalog-full.jsonld", "catalog.jsonld", "pleiepenger.jsonld"], ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg).Keys);
    }

    [Fact]
    public void Tjenesten_har_det_CPSV_AP_NO_krever_med_versjon_dato_og_lisens()
    {
        var t = Fil("pleiepenger.jsonld");
        Assert.NotNull(t["@context"]);
        Assert.Equal("cpsv:PublicService", (string?)t["@type"]);
        Assert.Equal("https://finnuro.github.io/regel-ide/katalog/tjenester/pleiepenger.jsonld", (string?)t["@id"]);
        Assert.Equal("pleiepenger", (string?)t["dct:identifier"]); // [ENDRET, #566] den korte id-en, lik filnavnet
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
        // [ENDRET, #566] «§» er prosentkodet: IRI-en er en gyldig URI.
        Assert.Contains($"{Ftrl}/%C2%A79-10", paragrafer);
        Assert.Contains($"{Ftrl}/%C2%A721-12", paragrafer); // premissenes hjemler er med
        var p910 = t["cv:hasLegalResource"]!.AsArray().First(x => (string?)x!["@id"] == $"{Ftrl}/%C2%A79-10")!;
        Assert.Equal(["§9-10/ledd-1", "§9-10/ledd-2"], p910["ri:eId"]!.AsArray().Select(x => (string?)x));
        Assert.Equal("https://lovdata.no/lov/1997-02-28-19/%C2%A79-10", (string?)p910["rdfs:seeAlso"]!["@id"]);
        Assert.Equal($"{Ftrl}/%C2%A79-10", (string?)t["ri:hjemmel"]![0]!["cv:hasLegalResource"]!["@id"]); // samme IRI som ressursen, så den slås opp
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

    // [Ny, #566] Én fil med alt: samme katalog som catalog.jsonld, men med hele tjenestene innbakt.
    [Fact]
    public void Den_samlede_fila_er_katalogen_med_hele_tjenestene_innbakt()
    {
        var (fil, tjenester) = Oppsett();
        var filer = ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg);
        var samlet = filer[ApenTjenestekatalogJsonLd.SamletFil];
        var katalog = filer["catalog.jsonld"];
        Assert.Equal("catalog-full.jsonld", ApenTjenestekatalogJsonLd.SamletFil);
        Assert.Equal(((string?)katalog["@id"], (string?)katalog["@type"]), ((string?)samlet["@id"], (string?)samlet["@type"]));
        Assert.NotNull(samlet["@context"]);
        var innbakt = samlet["dcatno:containsService"]!.AsArray().Select(x => x!.AsObject()).ToList();
        Assert.Equal(katalog["dcatno:containsService"]!.AsArray().Select(x => (string?)x!["@id"]), innbakt.Select(x => (string?)x["@id"]));
        foreach (var t in innbakt)
        {
            // Hele tjenestenoden, lik tjenestefila bortsett fra @context, som katalogens gjelder.
            var tjenestefil = filer[$"{(string?)t["dct:identifier"]}.jsonld"].DeepClone().AsObject();
            tjenestefil.Remove("@context");
            Assert.Null(t["@context"]);
            Assert.True(JsonNode.DeepEquals(tjenestefil, t));
        }
        // Resten av katalogen er den samme, så triplene fra de to filene ikke strider mot hverandre.
        var a = samlet.DeepClone().AsObject(); a.Remove("dcatno:containsService");
        var b = katalog.DeepClone().AsObject(); b.Remove("dcatno:containsService");
        Assert.True(JsonNode.DeepEquals(a, b));
    }

    // [Ny, #566] Ingen IRI med tegn som ikke er lov i en URI, i noen av filene.
    [Fact]
    public void Alle_IRI_ene_er_gyldige_URI_er()
    {
        var (fil, tjenester) = Oppsett();
        var iri = new List<string>();
        void Samle(JsonNode? n)
        {
            switch (n)
            {
                case JsonObject o:
                    foreach (var (k, v) in o)
                    {
                        if (k == "@id" && v is JsonValue s) iri.Add((string)s!);
                        else if (k != "@context") Samle(v);
                    }
                    break;
                case JsonArray a:
                    foreach (var x in a) Samle(x);
                    break;
            }
        }
        foreach (var f in ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg).Values) Samle(f);
        Assert.Contains(iri, x => x.Contains("%C2%A7", StringComparison.Ordinal));
        Assert.All(iri, x =>
        {
            Assert.Matches("^[A-Za-z0-9\\-._~:/?#\\[\\]@!$&'()*+,;=%]+$", x);
            Assert.True(Uri.TryCreate(x, UriKind.Absolute, out _), x);
        });
    }

    [Theory]
    [InlineData("https://lovdata.no/eli/lov/1997/02/28/19/nor/§9-10", "https://lovdata.no/eli/lov/1997/02/28/19/nor/%C2%A79-10")]
    [InlineData("https://lovdata.no/eli/lov/1997/02/28/19/nor/%C2%A79-10", "https://lovdata.no/eli/lov/1997/02/28/19/nor/%C2%A79-10")] // kodes ikke på nytt
    [InlineData("https://eksempel.no/a b/ø?x=æ#å", "https://eksempel.no/a%20b/%C3%B8?x=%C3%A6#%C3%A5")]
    [InlineData("https://eksempel.no/100%", "https://eksempel.no/100%25")] // en løs «%» er ikke en kode
    [InlineData("https://eksempel.no/x<y>{z}|^`\\\"", "https://eksempel.no/x%3Cy%3E%7Bz%7D%7C%5E%60%5C%22")]
    [InlineData("https://www.nav.no/pleiepenger-barn", "https://www.nav.no/pleiepenger-barn")]
    public void SomUri_prosentkoder_det_som_ikke_er_lov_i_en_URI(string inn, string ut) => Assert.Equal(ut, ApenTjenestekatalogJsonLd.SomUri(inn));

    // [Ny, #566] Id-en er filnavnet og dct:identifier, så den må være en slug.
    [Fact]
    public void En_tjeneste_id_som_ikke_er_en_slug_avvises()
    {
        var (fil, tjenester) = Oppsett();
        var feil = tjenester[0] with { Id = "Pleie penger" };
        Assert.Throws<ArgumentException>(() => ApenTjenestekatalogJsonLd.Bygg(fil, [feil], Valg));
    }

    // [Ny, #566] IRI-ene til livshendelsen og klassene svarte 404. Nå har hver en side på den adressen (Pages gir x.html for x), med de samme
    // dataene som JSON-LD.
    [Fact]
    public void Livshendelsen_og_klassene_har_en_side_pa_IRI_en_sin()
    {
        var (fil, tjenester) = Oppsett();
        var filer = ApenTjenestekatalogJsonLd.Bygg(fil, tjenester, Valg);
        var sider = ApenTjenestekatalogJsonLd.Sider(fil, tjenester, Valg);
        Assert.Equal(["aktorer/klasse/kommune.html", "livshendelser/alvorlig-sykt-barn.html"], sider.Keys);

        // Hver IRI i filene som peker inn i katalogmappa, har en side eller en fil.
        var iri = filer.Values.SelectMany(f => System.Text.RegularExpressions.Regex.Matches(ApenTjenestekatalogJsonLd.Serialiser(f), "\"@id\": \"([^\"#]+)")
                .Select(m => m.Groups[1].Value))
            .Where(x => x.StartsWith(Valg.BasisUrl, StringComparison.Ordinal)).Select(x => Uri.UnescapeDataString(x[Valg.BasisUrl.Length..])).Distinct().ToList();
        Assert.Contains("aktorer/klasse/kommune", iri);
        Assert.Contains("livshendelser/alvorlig-sykt-barn", iri);
        // "" er foaf:homepage, katalogmappa selv, som har den håndskrevne index.html.
        Assert.All(iri.Where(x => x.Length > 0), x => Assert.True(filer.ContainsKey(x) || sider.ContainsKey(x + ".html"), x));

        var kommune = sider["aktorer/klasse/kommune.html"];
        Assert.Contains("<link rel=\"canonical\" href=\"https://finnuro.github.io/regel-ide/katalog/tjenester/aktorer/klasse/kommune\">", kommune);
        Assert.Contains("href=\"../../../../assets/css/site.css\"", kommune); // nettstedets rot fra aktorer/klasse/
        Assert.Contains("href=\"../../avlastning.jsonld\"", kommune);
        Assert.Contains("<h1>Kommune (hver for sitt område)</h1>", kommune); // ekte UTF-8, ikke &#229;
        var data = JsonNode.Parse(System.Text.RegularExpressions.Regex.Match(kommune, "<script type=\"application/ld\\+json\">(.*?)</script>",
            System.Text.RegularExpressions.RegexOptions.Singleline).Groups[1].Value)!;
        Assert.Equal(("https://finnuro.github.io/regel-ide/katalog/tjenester/aktorer/klasse/kommune", "cv:PublicOrganisation", "klasse"),
            ((string?)data["@id"], (string?)data["@type"], (string?)data["ri:aktortype"]));
        Assert.NotNull(data["@context"]);

        var livshendelse = sider["livshendelser/alvorlig-sykt-barn.html"];
        Assert.Contains("href=\"../pleiepenger.jsonld\"", livshendelse);
        Assert.Contains("href=\"../../../assets/css/site.css\"", livshendelse);
        Assert.Contains("cv:LifeEvent", livshendelse);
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

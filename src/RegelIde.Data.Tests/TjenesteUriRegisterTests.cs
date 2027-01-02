using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, stabile URI-er 2027-01-02, docs/43] Registeret over de stabile URI-ene for mastertjenestene
/// (<c>nettside/data/mastertjenester/uri.json</c>) og sidene det gir (<c>nettside/id/tjeneste/</c>). Filene lages av
/// <c>nettside/tools/eksporter-tjeneste-uri.py</c>, som leser fasitfilene. Testen sier:
/// <list type="bullet">
/// <item>hver master og tilleggstype i de tre fasitfilene har én gjeldende URI, og hver flyttet master har en URI med status «flyttet»;</item>
/// <item>registeret er bare til å legge til: løpenumrene er 1..N uten hull, og URI, nøkkel og fasit-id er unike [LÅST, docs/43 §3];</item>
/// <item>hver URI har en side og en JSON-LD-node som sier det samme som registeret.</item>
/// </list>
/// Blir testen rød etter en endring i fasiten, er retten å kjøre skriptet på nytt, ikke å endre testen. Blir den rød fordi en post er
/// fjernet fra registeret, er det registeret som er feil: en URI gjenbrukes aldri, og en avviklet tjeneste beholder sin.
/// </summary>
public class TjenesteUriRegisterTests
{
    private const string Monster = "https://finnuro.github.io/regel-ide/id/tjeneste/";
    private static readonly string[] Fasitfiler = ["kommune-mastere.json", "fylkeskommune-mastere.json", "statsforvalter-mastere.json"];
    private static readonly string[] Statuser = ["gjeldende", "flyttet", "avviklet"];
    private static readonly Regex Slug = new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant);

    private static string FinnRepoRot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "nettside", "data", "README.md"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Fant ikke repo-roten (nettside/data).");
    }

    private static JsonObject Les(params string[] sti) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine([FinnRepoRot(), .. sti])))!.AsObject();

    private static JsonObject Register() => Les("nettside", "data", "mastertjenester", "uri.json");

    private static List<JsonObject> Poster() => Register()["tjenester"]!.AsArray().Select(x => x!.AsObject()).ToList();

    private static IEnumerable<string> Ider(JsonObject fasit, string liste) =>
        (fasit[liste]?.AsArray() ?? []).Select(x => (string)x!["id"]!);

    [Fact]
    public void Hver_master_tilleggstype_og_flyttet_tjeneste_i_fasiten_har_en_uri()
    {
        var perId = Poster().ToDictionary(p => (string)p["fasit_id"]!);
        var gjeldende = new HashSet<string>();
        foreach (var fil in Fasitfiler)
        {
            var fasit = Les("data", "fasit", "tjenester", fil);
            foreach (var id in Ider(fasit, "mastere").Concat(Ider(fasit, "tilleggstyper")))
            {
                Assert.True(perId.TryGetValue(id, out var p), $"{fil}: «{id}» mangler URI. Kjør nettside/tools/eksporter-tjeneste-uri.py.");
                Assert.Equal("gjeldende", (string)p!["status"]!);
                gjeldende.Add(id);
            }
            foreach (var id in Ider(fasit, "flyttede"))
            {
                Assert.True(perId.TryGetValue(id, out var p), $"{fil}: den flyttede «{id}» mangler URI.");
                Assert.Equal("flyttet", (string)p!["status"]!);
            }
        }
        // Omvendt: en post som står som gjeldende, skal være i fasiten. Ellers skulle den vært avviklet.
        var ekstra = perId.Where(kv => (string)kv.Value["status"]! == "gjeldende" && !gjeldende.Contains(kv.Key)).Select(kv => kv.Key).ToList();
        Assert.True(ekstra.Count == 0, "Gjeldende i registeret, men ikke i fasiten: " + string.Join(", ", ekstra));
    }

    [Fact]
    public void Registeret_er_bare_til_aa_legge_til_og_en_uri_brukes_aldri_om_noe_annet()
    {
        var reg = Register();
        var poster = Poster();
        // Løpenumrene er 1..N uten hull, og neste er N+1. En post som er slettet, gir et hull (eller et for høyt «neste»).
        Assert.Equal(Enumerable.Range(1, poster.Count), poster.Select(p => (int)p["lopenummer"]!));
        Assert.Equal(poster.Count + 1, (int)reg["neste_lopenummer"]!);
        Assert.Equal(Monster + "{nokkel}", (string)reg["monster"]!);
        foreach (var felt in new[] { "uri", "nokkel", "fasit_id" })
        {
            var verdier = poster.Select(p => (string)p[felt]!).ToList();
            var dubletter = verdier.GroupBy(v => v).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.True(dubletter.Count == 0, $"«{felt}» er ikke unikt: {string.Join(", ", dubletter)}");
        }
        foreach (var p in poster)
        {
            var nokkel = (string)p["nokkel"]!;
            var id = (string)p["fasit_id"]!;
            Assert.Matches(Slug, nokkel);
            // Nøkkelregelen (docs/43 §2): id-en med «:» byttet til «-», laget én gang. Id-en i fasiten endres aldri for en tjeneste med URI.
            Assert.Equal(id.Replace(':', '-'), nokkel);
            Assert.Equal(Monster + nokkel, (string)p["uri"]!);
            Assert.Equal(Monster + nokkel + ".jsonld", (string)p["jsonld"]!);
            Assert.Contains((string)p["status"]!, Statuser);
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", (string)p["opprettet"]!);
            if ((string)p["status"]! != "gjeldende")
                Assert.False(p["merknad"] is null && p["flyttet_til"] is null, $"«{id}» er {(string)p["status"]!} uten grunn.");
        }
        // Tellerne per gruppe og status stemmer med postene.
        var teller = reg["teller"]!.AsObject();
        foreach (var (gruppe, t) in teller)
            foreach (var s in Statuser)
                Assert.Equal(poster.Count(p => (string)p["gruppe"]! == gruppe && (string)p["status"]! == s), (int)t![s]!);
    }

    [Fact]
    public void Hver_uri_har_en_side_og_en_jsonld_node_som_sier_det_samme_som_registeret()
    {
        var rot = FinnRepoRot();
        var mappe = Path.Combine(rot, "nettside", "id", "tjeneste");
        foreach (var p in Poster())
        {
            var nokkel = (string)p["nokkel"]!;
            var uri = (string)p["uri"]!;
            var jsonldSti = Path.Combine(mappe, nokkel + ".jsonld");
            var htmlSti = Path.Combine(mappe, nokkel + ".html");
            Assert.True(File.Exists(jsonldSti), $"Mangler {nokkel}.jsonld.");
            Assert.True(File.Exists(htmlSti), $"Mangler {nokkel}.html. Pages svarer på URI-en (uten .html) med denne fila.");

            var node = JsonNode.Parse(File.ReadAllText(jsonldSti))!.AsObject();
            Assert.Equal(uri, (string)node["@id"]!);
            Assert.Equal("cpsv:PublicService", (string)node["@type"]!);
            Assert.Equal(nokkel, (string)node["dct:identifier"]!);
            Assert.Equal((string)p["tittel"]!, (string)node["dct:title"]!["@value"]!);
            var gjeldende = (string)p["status"]! == "gjeldende";
            Assert.Equal(!gjeldende, node["owl:deprecated"] is not null && (bool)node["owl:deprecated"]!);
            // En gjeldende tjeneste har ansvarlig myndighet og eier (påkrevd i CPSV-AP-NO 1.2); en flyttet eller avviklet har det ikke.
            Assert.Equal(gjeldende, node["cv:hasCompetentAuthority"] is not null);
            Assert.Equal(gjeldende, node["cv:ownedBy"] is not null);

            var html = File.ReadAllText(htmlSti);
            Assert.Contains($"<link rel=\"canonical\" href=\"{uri}\">", html);
            Assert.Contains("<script type=\"application/ld+json\">", html);
            Assert.Contains($"href=\"{nokkel}.jsonld\"", html);
        }
        Assert.True(File.Exists(Path.Combine(mappe, "index.html")), "Mangler lista over URI-ene (id/tjeneste/index.html).");
        foreach (var g in Register()["grupper"]!.AsArray())
        {
            var gruppe = (string)g!["gruppe"]!;
            var node = JsonNode.Parse(File.ReadAllText(Path.Combine(rot, "nettside", "id", "gruppe", gruppe + ".jsonld")))!.AsObject();
            Assert.Equal((string)g["uri"]!, (string)node["@id"]!);
            Assert.True(File.Exists(Path.Combine(rot, "nettside", "id", "gruppe", gruppe + ".html")));
        }
    }
}

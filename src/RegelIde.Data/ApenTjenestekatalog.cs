using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Den åpne tjenestekatalogen: CPSV-AP-NO 1.2 som JSON-LD, én fil per tjeneste og
// en DCAT-katalog, publisert som statiske filer på GitHub Pages (nettside/katalog/tjenester/). Se docs/38 §5–§7.
//
// To lag:
// - ApenTjenestekatalogTjeneste leser modellen fra basen: tjenestene fasitfila har importert (oppdagelseskilden fasit:tjenester/<fil>:<id>),
//   hjemlene, premissene (strukturkantene med aktørene), vilkårene, handlingene og de kjente hullene. Ingenting gjettes: et premiss som ikke
//   er importert (aktøren mangler), finnes ikke i basen og kommer derfor ikke med; hullet står i ri:kjentHull.
// - ApenTjenestekatalogJsonLd bygger filene. Ren funksjon av modellen, fasitens katalogblokk og valgene (versjon, dato, basis-URL), slik at
//   den kan testes uten base og gir samme utdata for samme inndata.
//
// Det CPSV-AP-NO ikke dekker (vilkår med hjemmel, klageinstans, ansvarlig med hjemmel, kjente hull, godkjenning), ligger i utvidelsen
// https://finnuro.github.io/regel-ide/ns/rettighet# (prefiks ri), dokumentert i nettside/ns/rettighet.md og docs/38 §6.

/// <summary>Én hjemmel: rettskildens ELI, nodens relative eId og en lesbar henvisning.</summary>
public sealed record KatalogHjemmel(string Eli, string Eid, string Kildenavn, string Doctype);

/// <summary>En aktør i et premiss: en virksomhet (med orgnr), en klasse eller en rolle.</summary>
public sealed record KatalogAktor(string Nodetype, string Navn, string? Organisasjonsnummer);

public sealed record KatalogPremiss(string Rolle, string Kategori, string Typekode, string? Undertype, KatalogAktor? Fra, KatalogAktor? Til,
    string? Objekt, string Status, string? Kunnskapsstatus, KatalogHjemmel? Hjemmel);

public sealed record KatalogVilkar(string Id, string Tittel, string? Beskrivelse, string Vilkarstype, string Vurderingstype, IReadOnlyList<KatalogHjemmel> Hjemler);

public sealed record KatalogKanal(string Kanal, string? Adresse);

public sealed record KatalogHandling(string Navn, string Handlingstype, IReadOnlyList<KatalogKanal> Kanaler, IReadOnlyList<KatalogHjemmel> Hjemler);

public sealed record KatalogTjeneste(string Id, string Tittel, string? Beskrivelse, string Tjenestenivaa, string? GjelderForvaltningsniva,
    string? Godkjenning, IReadOnlyList<string> Malgruppe, IReadOnlyList<string> Livshendelser, string? Resultat, string? Kontaktpunkt,
    IReadOnlyList<KatalogHjemmel> Hjemler, IReadOnlyList<KatalogPremiss> Premisser, IReadOnlyList<KatalogVilkar> Vilkar,
    IReadOnlyList<KatalogHandling> Handlinger, IReadOnlyList<string> KjenteHull);

/// <summary>Valgene for én eksport. <see cref="BasisUrl"/> slutter med «/» og er mappen filene publiseres i.</summary>
public sealed record KatalogValg(string Versjon, DateOnly Dato, string BasisUrl)
{
    public const string StandardBasisUrl = "https://finnuro.github.io/regel-ide/katalog/tjenester/";
}

public sealed class ApenTjenestekatalogTjeneste(RegelIdeDbContext db)
{
    /// <summary>Tjenestene fra fasitfila, i fasitens rekkefølge. En tjeneste som ikke er importert, er ikke med.</summary>
    public async Task<IReadOnlyList<KatalogTjeneste>> HentAsync(string filnavn, TjenestefasitFil fil, CancellationToken ct = default)
    {
        var prefiks = $"fasit:{TjenestefasitImport.Mappe}/{filnavn}:";
        var tjenester = await db.Tjenester.Where(t => t.OppdagelsesKilde != null && t.OppdagelsesKilde.StartsWith(prefiks) && t.Entitetsstatus == "gjeldende")
            .ToListAsync(ct);
        var rettskilder = await db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.Eli != null && fil.Kilder.Values.Contains(r.Eli))
            .Select(r => new { r.Id, r.Eli, r.Kortnavn, r.Tittel, r.Doctype }).ToListAsync(ct);
        var visningsnavn = new VirksomhetVisningsnavnTjeneste(db);

        KatalogHjemmel? Hjemmel(Guid rettskildeId, string eid)
        {
            var r = rettskilder.FirstOrDefault(x => x.Id == rettskildeId);
            if (r is null || !eid.StartsWith(r.Eli + "/", StringComparison.Ordinal)) return null;
            return new KatalogHjemmel(r.Eli!, eid[(r.Eli!.Length + 1)..], Kildenavn(r.Kortnavn, r.Tittel), r.Doctype);
        }

        async Task<KatalogAktor?> AktorAsync(Guid? virksomhetId, Guid? begrepId)
        {
            if (virksomhetId is { } v)
            {
                var rad = await db.Virksomheter.Where(x => x.Id == v).Select(x => new { x.Navn, x.Organisasjonsnummer }).FirstAsync(ct);
                return new KatalogAktor("virksomhet", await visningsnavn.ForAsync(v, ct) ?? rad.Navn, rad.Organisasjonsnummer);
            }
            if (begrepId is { } b)
            {
                var rad = await db.Begreper.Where(x => x.Id == b).Select(x => new { x.Begrepskategori, x.Term }).FirstAsync(ct);
                return new KatalogAktor(rad.Begrepskategori, rad.Term, null);
            }
            return null;
        }

        var resultat = new List<KatalogTjeneste>();
        foreach (var rad in fil.Tjenester)
        {
            var t = tjenester.FirstOrDefault(x => x.OppdagelsesKilde == prefiks + rad.Id);
            if (t is null) continue;

            var hjemler = (await db.TjenesteRegelverksreferanser.Where(r => r.TjenesteId == t.Id && r.Felt == null).ToListAsync(ct))
                .Select(r => Hjemmel(r.TilRettskildeId, r.TilEid)).OfType<KatalogHjemmel>().ToList();
            hjemler = SorterEtterFasit(hjemler, rad.Hjemler, fil);

            var premisser = new List<KatalogPremiss>();
            var premissrader = await db.TjenestePremisser.Where(p => p.TjenesteId == t.Id).OrderBy(p => p.Rekkefolge)
                .Join(db.Strukturkanter, p => p.StrukturkantId, k => k.Id, (p, k) => new { p.Rolle, k }).ToListAsync(ct);
            foreach (var p in premissrader)
            {
                var k = p.k;
                premisser.Add(new KatalogPremiss(p.Rolle, k.Kategori, k.Typekode, k.Undertype, await AktorAsync(k.FraVirksomhetId, k.FraBegrepId),
                    await AktorAsync(k.TilVirksomhetId, k.TilBegrepId), k.Objekt, k.Status, k.Kunnskapsstatus,
                    k.HjemmelRettskildeId is { } hr && k.HjemmelEid is { } he ? Hjemmel(hr, he) : null));
            }

            var vilkarPrefiks = prefiks + rad.Id + ":";
            var vilkar = (await db.Vilkar.Where(v => v.TjenesteId == t.Id && v.Entitetsstatus == "gjeldende" && v.OppdagelsesKilde != null
                    && v.OppdagelsesKilde.StartsWith(vilkarPrefiks)).ToListAsync(ct))
                .Select(v => new KatalogVilkar(v.OppdagelsesKilde![vilkarPrefiks.Length..], v.Tittel, v.Beskrivelse, v.Vilkarstype, v.Vurderingstype,
                    (JsonSerializer.Deserialize<List<JuridiskGrunnlagInput>>(v.JuridiskGrunnlagJson, JsonSerialiseringHjelper.Innstillinger) ?? [])
                        .Select(g => rettskilder.FirstOrDefault(r => r.Eli == g.Kilde) is { } r && g.EId.StartsWith(r.Eli + "/", StringComparison.Ordinal)
                            ? new KatalogHjemmel(r.Eli!, g.EId[(r.Eli!.Length + 1)..], Kildenavn(r.Kortnavn, r.Tittel), r.Doctype) : null)
                        .OfType<KatalogHjemmel>().ToList()))
                .ToList();
            var vilkarRekkefolge = (rad.Vilkar ?? []).Select(v => v.Id).ToList();
            vilkar = vilkar.OrderBy(v => vilkarRekkefolge.IndexOf(v.Id) is var i && i < 0 ? int.MaxValue : i).ToList();

            var handlinger = new List<KatalogHandling>();
            var handlingsrader = await db.Handlinger.Where(h => h.TjenesteId == t.Id && h.EksternKildeId == null && h.Entitetsstatus == "gjeldende").ToListAsync(ct);
            var handlingsRekkefolge = (rad.Handlinger ?? []).Select(h => h.Navn).ToList();
            foreach (var h in handlingsrader.OrderBy(h => handlingsRekkefolge.IndexOf(h.Navn) is var i && i < 0 ? int.MaxValue : i))
            {
                var kanaler = (JsonSerializer.Deserialize<List<HandlingKanalInput>>(h.KanalerJson, JsonSerialiseringHjelper.Innstillinger) ?? [])
                    .Select(k => new KatalogKanal(k.Kanal, k.Adresse)).ToList();
                var hh = (await db.HandlingRegelverksreferanser.Where(r => r.HandlingId == h.Id).ToListAsync(ct))
                    .Select(r => Hjemmel(r.TilRettskildeId, r.TilEid)).OfType<KatalogHjemmel>().ToList();
                var fasitHandling = (rad.Handlinger ?? []).FirstOrDefault(x => x.Navn == h.Navn);
                handlinger.Add(new KatalogHandling(h.Navn, h.Handlingstype, kanaler, SorterEtterFasit(hh, fasitHandling?.Hjemler ?? [], fil)));
            }

            resultat.Add(new KatalogTjeneste(rad.Id, t.Tittel, t.Beskrivelse, t.Tjenestenivaa, t.GjelderForvaltningsniva, t.Godkjenning, t.Malgruppe,
                t.Livshendelser, t.Output, t.Kontaktpunkt, hjemler, premisser, vilkar, handlinger, t.KjenteHull));
        }
        return resultat;
    }

    private static List<KatalogHjemmel> SorterEtterFasit(List<KatalogHjemmel> hjemler, IReadOnlyList<TjenestefasitHjemmel> fasit, TjenestefasitFil fil)
    {
        var rekkefolge = fasit.Select(h => (fil.Kilder.GetValueOrDefault(h.Kilde), h.Eid)).ToList();
        return hjemler.OrderBy(h => rekkefolge.IndexOf((h.Eli, h.Eid)) is var i && i < 0 ? int.MaxValue : i).ThenBy(h => h.Eli).ThenBy(h => h.Eid).ToList();
    }

    /// <summary>Kortnavnet uten forkortelsen («Folketrygdloven – ftrl» → «folketrygdloven»), ellers tittelen.</summary>
    internal static string Kildenavn(string? kortnavn, string tittel)
    {
        if (string.IsNullOrWhiteSpace(kortnavn)) return tittel;
        var navn = kortnavn.Split(" – ")[0].Trim();
        if (navn.Length == 0) return tittel;
        // Kortnavnet på en lov eller forskrift skrives med liten forbokstav i en henvisning («folketrygdloven § 9-10»).
        var lovnavn = navn.EndsWith("loven", StringComparison.Ordinal) || navn.EndsWith("forskriften", StringComparison.Ordinal);
        return lovnavn ? char.ToLowerInvariant(navn[0]) + navn[1..] : navn;
    }
}

/// <summary>Bygger filene i den åpne katalogen. Ren funksjon: samme inndata gir samme filer.</summary>
public static class ApenTjenestekatalogJsonLd
{
    public const string Utvidelse = "https://finnuro.github.io/regel-ide/ns/rettighet#";
    public const string Lisens = "http://publications.europa.eu/resource/authority/licence/NLOD_2_0";
    public const string Organisasjonskatalog = "https://organization-catalog.fellesdatakatalog.digdir.no/organizations/";
    public const string Resultattyper = "https://data.norge.no/vocabulary/service-output-type#";
    public const string Datatema = "http://publications.europa.eu/resource/authority/data-theme/";
    public const string Norge = "http://publications.europa.eu/resource/authority/country/NOR";
    public const string Bokmal = "http://publications.europa.eu/resource/authority/language/NOB";
    public const string Prosjektkontakt = "https://github.com/FinnurO/regel-ide/issues";

    public static JsonObject Kontekst() => new()
    {
        ["cpsv"] = "http://purl.org/vocab/cpsv#",
        ["cpsvno"] = "https://data.norge.no/vocabulary/cpsvno#",
        ["cv"] = "http://data.europa.eu/m8g/",
        ["dct"] = "http://purl.org/dc/terms/",
        ["dcat"] = "http://www.w3.org/ns/dcat#",
        ["dcatno"] = "https://data.norge.no/vocabulary/dcatno#",
        ["eli"] = "http://data.europa.eu/eli/ontology#",
        ["foaf"] = "http://xmlns.com/foaf/0.1/",
        ["owl"] = "http://www.w3.org/2002/07/owl#",
        ["rdfs"] = "http://www.w3.org/2000/01/rdf-schema#",
        ["skos"] = "http://www.w3.org/2004/02/skos/core#",
        ["vcard"] = "http://www.w3.org/2006/vcard/ns#",
        ["adms"] = "http://www.w3.org/ns/adms#",
        ["xsd"] = "http://www.w3.org/2001/XMLSchema#",
        ["ri"] = Utvidelse,
    };

    /// <summary>Filene: «catalog.jsonld» og «&lt;tjeneste-id&gt;.jsonld», relativt til <see cref="KatalogValg.BasisUrl"/>.</summary>
    public static IReadOnlyDictionary<string, JsonObject> Bygg(TjenestefasitFil fil, IReadOnlyList<KatalogTjeneste> tjenester, KatalogValg valg,
        PresisjonRegel? presisjon = null)
    {
        var katalog = fil.Katalog ?? throw new ArgumentException("Fasitfila har ingen «katalog»-blokk. Den trengs for tittel, beskrivelse og livshendelser.");
        var filer = new SortedDictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var t in tjenester)
        {
            var rad = fil.Tjenester.First(r => r.Id == t.Id);
            filer[$"{t.Id}.jsonld"] = Tjeneste(t, rad, katalog, valg);
        }
        filer["catalog.jsonld"] = Katalog(katalog, tjenester, valg, presisjon);
        return filer;
    }

    public static string TjenesteUri(KatalogValg valg, string id) => $"{valg.BasisUrl}{id}.jsonld";
    public static string LivshendelseUri(KatalogValg valg, string id) => $"{valg.BasisUrl}livshendelser/{id}";

    private static JsonObject Tekst(string verdi) => new() { ["@language"] = "nb", ["@value"] = verdi };
    private static JsonObject Iri(string iri) => new() { ["@id"] = iri };
    private static JsonObject Dato(DateOnly d) => new() { ["@type"] = "xsd:date", ["@value"] = d.ToString("yyyy-MM-dd") };
    private static JsonArray Liste(IEnumerable<JsonNode?> noder) => new(noder.ToArray());

    private static JsonObject Kontaktpunkt(string? kontakt)
    {
        var k = new JsonObject { ["@type"] = "cv:ContactPoint" };
        if (kontakt is null) k["cv:contactPage"] = Iri(Prosjektkontakt);
        else if (kontakt.StartsWith("https://", StringComparison.Ordinal)) k["cv:contactPage"] = Iri(kontakt);
        // Et lokalt kontaktpunkt (kommunen der familien bor) har ingen felles adresse. Det står som tekst; CPSV-AP-NO gir da en advarsel,
        // ikke et brudd (ContactPointShape2 har sh:Warning). Ingen adresse gjettes.
        else k["dct:description"] = Tekst(kontakt);
        return k;
    }

    private static JsonObject Livshendelse(TjenestefasitLivshendelse l, KatalogValg valg, bool full)
    {
        var o = new JsonObject
        {
            ["@id"] = LivshendelseUri(valg, l.Id),
            ["@type"] = "cv:LifeEvent",
            ["dct:identifier"] = LivshendelseUri(valg, l.Id),
            ["dct:title"] = Tekst(l.Navn),
        };
        if (!full) return o;
        o["dct:description"] = Tekst(l.Beskrivelse);
        o["dct:type"] = Liste(l.Typer.Select(x => (JsonNode)Iri(x)));
        o["cv:contactPoint"] = Liste([Kontaktpunkt(null)]);
        if (l.Merknad is not null) o["ri:merknad"] = Tekst(l.Merknad);
        return o;
    }

    /// <summary>Nummeret på et ledd eller punkt som ord: «§9-10/ledd-1/punkt-2» → «§ 9-10 første ledd punkt 2». Bokstav eller nr. avhenger
    /// av lovteksten og gjettes ikke; punktet står med nummer.</summary>
    public static string Henvisning(KatalogHjemmel h)
    {
        var deler = h.Eid.Split('/');
        var tekst = new List<string> { h.Kildenavn, deler[0].StartsWith('§') ? "§ " + deler[0][1..] : deler[0] };
        foreach (var d in deler.Skip(1))
        {
            if (d.StartsWith("ledd-", StringComparison.Ordinal) && int.TryParse(d[5..], out var n)) tekst.Add(Ordenstall(n) + " ledd");
            else if (d.StartsWith("punkt-", StringComparison.Ordinal)) tekst.Add("punkt " + d[6..]);
            else tekst.Add(d);
        }
        return string.Join(' ', tekst);
    }

    private static readonly string[] Ordenstallene =
        ["første", "andre", "tredje", "fjerde", "femte", "sjette", "sjuende", "åttende", "niende", "tiende", "ellevte", "tolvte"];

    private static string Ordenstall(int n) => n >= 1 && n <= Ordenstallene.Length ? Ordenstallene[n - 1] : $"{n}.";

    /// <summary>Paragrafens IRI: ELI-en med paragrafen («…/nor/§9-10»), som Lovdata svarer på. Leddet står i ri:eId.</summary>
    public static string ParagrafIri(KatalogHjemmel h) => $"{h.Eli}/{h.Eid.Split('/')[0]}";

    /// <summary>Lenken til paragrafen på Lovdata («https://lovdata.no/lov/1997-02-28-19/§9-10»), avledet av ELI-en.</summary>
    public static string? LovdataLenke(KatalogHjemmel h)
    {
        var d = h.Eli.Replace("https://lovdata.no/eli/", "", StringComparison.Ordinal).Split('/');
        if (d.Length < 5 || d[0] is not ("lov" or "forskrift")) return null;
        return $"https://lovdata.no/{d[0]}/{d[1]}-{d[2]}-{d[3]}-{d[4]}/{h.Eid.Split('/')[0]}";
    }

    private static JsonObject Hjemmelobjekt(KatalogHjemmel h) => new()
    {
        ["@type"] = "ri:Hjemmel",
        ["ri:eli"] = Iri(h.Eli),
        ["ri:eId"] = h.Eid,
        ["ri:henvisning"] = Tekst(Henvisning(h)),
        ["cv:hasLegalResource"] = Iri(ParagrafIri(h)),
    };

    private static JsonObject Regelverk(IGrouping<string, KatalogHjemmel> paragraf)
    {
        var h = paragraf.First();
        var o = new JsonObject
        {
            ["@id"] = paragraf.Key,
            ["@type"] = "eli:LegalResource",
            ["dct:identifier"] = paragraf.Key,
            ["dct:title"] = Tekst($"{h.Kildenavn} § {h.Eid.Split('/')[0].TrimStart('§')}"),
            ["dct:type"] = Iri(h.Doctype.Contains("forskrift", StringComparison.OrdinalIgnoreCase) || h.Eli.Contains("/forskrift/", StringComparison.Ordinal)
                ? "https://data.norge.no/vocabulary/legal-resource-type#regulation" : "https://data.norge.no/vocabulary/legal-resource-type#act"),
            ["dct:language"] = Iri(Bokmal),
            ["ri:eId"] = Liste(paragraf.Select(x => x.Eid).Distinct().Order(StringComparer.Ordinal).Select(e => (JsonNode)JsonValue.Create(e)!)),
        };
        if (LovdataLenke(h) is { } lenke) o["rdfs:seeAlso"] = Iri(lenke);
        return o;
    }

    /// <summary>Aktørens IRI: organisasjonskatalogen for en virksomhet med orgnr (CPSV-AP-NO 1.2), ellers en IRI i katalogen for klassen eller
    /// rollen.</summary>
    public static string AktorIri(KatalogAktor a, KatalogValg valg) => a.Organisasjonsnummer is { } orgnr
        ? Organisasjonskatalog + orgnr
        : $"{valg.BasisUrl}aktorer/{a.Nodetype}/{Uri.EscapeDataString(a.Navn.ToLowerInvariant().Replace(' ', '-'))}";

    private static JsonObject Organisasjon(KatalogAktor a, KatalogValg valg)
    {
        var iri = AktorIri(a, valg);
        var o = new JsonObject
        {
            ["@id"] = iri,
            ["@type"] = "cv:PublicOrganisation",
            ["dct:identifier"] = iri,
            ["skos:prefLabel"] = Tekst(a.Organisasjonsnummer is null ? Generisk(a) : a.Navn),
            ["dct:spatial"] = Iri(Norge),
        };
        if (a.Organisasjonsnummer is null)
        {
            o["ri:aktortype"] = a.Nodetype; // klasse eller rolle: hver aktør i klassen for sitt område (docs/33 §4.3, klasse lest distributivt)
            if (a.Nodetype == Nodetyper.Klasse && a.Navn == "kommune") o["dct:type"] = Iri("http://purl.org/adms/publishertype/LocalAuthority");
        }
        else
        {
            o["ri:organisasjonsnummer"] = a.Organisasjonsnummer;
            o["dct:type"] = Iri("http://purl.org/adms/publishertype/NationalAuthority");
        }
        return o;
    }

    private static string Generisk(KatalogAktor a) => a.Nodetype == Nodetyper.Klasse ? $"{char.ToUpperInvariant(a.Navn[0])}{a.Navn[1..]} (hver for sitt område)" : a.Navn;

    private static JsonObject Premiss(KatalogPremiss p, KatalogValg valg)
    {
        var o = new JsonObject
        {
            ["@type"] = "ri:Premiss",
            ["ri:rolle"] = p.Rolle,
            ["ri:kategori"] = p.Kategori,
            ["ri:type"] = p.Typekode,
        };
        if (p.Undertype is not null) o["ri:undertype"] = p.Undertype;
        if (p.Fra is not null) o["ri:aktor"] = Organisasjon(p.Fra, valg);
        if (p.Til is not null) o["ri:motpart"] = Organisasjon(p.Til, valg);
        if (p.Objekt is not null) o["ri:gjelder"] = Tekst(p.Objekt);
        if (p.Hjemmel is not null) o["ri:hjemmel"] = Hjemmelobjekt(p.Hjemmel);
        o["ri:status"] = p.Status;
        if (p.Kunnskapsstatus is not null) o["ri:kunnskapsstatus"] = p.Kunnskapsstatus;
        return o;
    }

    private static JsonObject Tjeneste(KatalogTjeneste t, TjenestefasitRad rad, TjenestefasitKatalog katalog, KatalogValg valg)
    {
        var uri = TjenesteUri(valg, t.Id);
        var o = new JsonObject
        {
            ["@context"] = Kontekst(),
            ["@id"] = uri,
            ["@type"] = "cpsv:PublicService",
            ["dct:identifier"] = uri,
            ["dct:title"] = Tekst(t.Tittel),
            ["dct:description"] = Tekst(t.Beskrivelse ?? t.Tittel),
            ["owl:versionInfo"] = valg.Versjon,
            ["dct:modified"] = Dato(valg.Dato),
            ["dct:license"] = Iri(Lisens),
            ["dct:language"] = Liste([Iri(Bokmal)]),
            ["dct:spatial"] = Liste([Iri(Norge)]),
            // dct:isPartOf er ikke brukt: i CPSV-AP-NO 1.2 peker den på en annen tjeneste, ikke på katalogen (SHACL-brudd, docs/38 §5).
        };

        // Kompetent organ: aktørene i premissene med rollen ansvarlig. Finnes ingen (aktøren mangler i katalogen), står hullet i ri:kjentHull.
        var ansvarlige = t.Premisser.Where(p => p.Rolle == Tjenestenivaer.Ansvarlig && p.Fra is not null).Select(p => p.Fra!)
            .DistinctBy(a => AktorIri(a, valg)).ToList();
        o["cv:hasCompetentAuthority"] = Liste(ansvarlige.Select(a => (JsonNode)Organisasjon(a, valg)));
        // cv:ownedBy er påkrevd for cpsvno:Service, som cpsv:PublicService er en underklasse av (cpsvno.ttl, SHACL 1.2). Eieren er den samme
        // ansvarlige aktøren; det finnes ingen annen kilde for eierskap i modellen, og ingen gjettes.
        o["cv:ownedBy"] = Liste(ansvarlige.Select(a => (JsonNode)Iri(AktorIri(a, valg))));

        var allehjemler = t.Hjemler.Concat(t.Vilkar.SelectMany(v => v.Hjemler)).Concat(t.Premisser.Select(p => p.Hjemmel).OfType<KatalogHjemmel>()).ToList();
        o["cv:hasLegalResource"] = Liste(allehjemler.GroupBy(ParagrafIri).Select(g => (JsonNode)Regelverk(g)));
        o["ri:hjemmel"] = Liste(t.Hjemler.Select(h => (JsonNode)Hjemmelobjekt(h)));

        o["cv:holdsRequirement"] = Liste(t.Vilkar.Select(v =>
        {
            var vo = new JsonObject
            {
                ["@id"] = $"{uri}#{v.Id}",
                ["@type"] = "cv:Requirement",
                ["dct:identifier"] = $"{uri}#{v.Id}",
                ["dct:title"] = Tekst(v.Tittel),
            };
            if (v.Beskrivelse is not null) vo["dct:description"] = Tekst(v.Beskrivelse);
            vo["ri:vilkarstype"] = v.Vilkarstype;
            vo["ri:vurderingstype"] = v.Vurderingstype;
            vo["ri:hjemmel"] = Liste(v.Hjemler.Select(h => (JsonNode)Hjemmelobjekt(h)));
            return (JsonNode)vo;
        }));

        var livshendelser = t.Livshendelser.Select(n => katalog.Livshendelser.FirstOrDefault(l => l.Navn == n)).OfType<TjenestefasitLivshendelse>().ToList();
        o["cv:isGroupedBy"] = Liste(livshendelser.Select(l => (JsonNode)Livshendelse(l, valg, full: true)));
        o["cv:contactPoint"] = Liste([Kontaktpunkt(t.Kontaktpunkt)]);

        if (t.Resultat is not null)
        {
            var r = new JsonObject
            {
                ["@type"] = "cpsvno:PossibleOutput",
                ["dct:title"] = Tekst(t.Resultat),
                ["dct:description"] = Tekst(t.Resultat),
            };
            if (rad.Resultat?.Type is { } type) r["dct:type"] = Iri(Resultattyper + type);
            o["cpsvno:hasPossibleOutput"] = Liste([r]);
            // cpsvno:hasOutputType er fra utkastet til CPSV-AP-NO 2.0 og tas med fordi bestillingen ba om den. I 1.2, som valideres, er det
            // cpsvno:hasPossibleOutput over som gjelder (docs/38 §5).
            if (rad.Resultat?.Type is { } type2) o["cpsvno:hasOutputType"] = Iri(Resultattyper + type2);
        }
        if (rad.Sektor is { } sektor) o["cv:sector"] = Liste([Iri(Datatema + sektor)]);

        var kanaler = t.Handlinger.Where(h => h.Handlingstype == "soke").SelectMany(h => h.Kanaler).Where(k => k.Adresse is not null).ToList();
        o["cv:hasChannel"] = Liste(kanaler.Select((k, i) => (JsonNode)new JsonObject
        {
            ["@id"] = $"{uri}#kanal-{i + 1}",
            ["@type"] = "cv:Channel",
            ["dct:identifier"] = $"{uri}#kanal-{i + 1}",
            ["dct:type"] = Iri("https://data.norge.no/vocabulary/service-channel-type#homepage"),
            ["vcard:hasURL"] = Iri(k.Adresse!),
        }));

        // Utvidelsen: det CPSV-AP-NO ikke dekker.
        o["ri:ansvarlig"] = Liste(t.Premisser.Where(p => p.Rolle == Tjenestenivaer.Ansvarlig).Select(p => (JsonNode)Premiss(p, valg)));
        o["ri:klageinstans"] = Liste(t.Premisser.Where(p => p.Rolle == Tjenestenivaer.Klageinstans).Select(p => (JsonNode)Premiss(p, valg)));
        var deltakere = t.Premisser.Where(p => p.Rolle == Tjenestenivaer.Deltaker).ToList();
        if (deltakere.Count > 0) o["ri:deltaker"] = Liste(deltakere.Select(p => (JsonNode)Premiss(p, valg)));
        o["ri:handling"] = Liste(t.Handlinger.Select(h => (JsonNode)new JsonObject
        {
            ["@type"] = "ri:Handling",
            ["dct:title"] = Tekst(h.Navn),
            ["ri:handlingstype"] = h.Handlingstype,
            ["ri:kanal"] = Liste(h.Kanaler.Select(k =>
            {
                var ko = new JsonObject { ["dct:title"] = Tekst(k.Kanal) };
                if (k.Adresse is not null) ko["vcard:hasURL"] = Iri(k.Adresse);
                return (JsonNode)ko;
            })),
            ["ri:hjemmel"] = Liste(h.Hjemler.Select(x => (JsonNode)Hjemmelobjekt(x))),
        }));
        o["ri:malgruppe"] = Liste(t.Malgruppe.Select(m => (JsonNode)Tekst(m)));
        o["ri:tjenestenivaa"] = t.Tjenestenivaa;
        if (t.GjelderForvaltningsniva is not null) o["ri:gjelderForvaltningsniva"] = t.GjelderForvaltningsniva;
        o["ri:godkjenning"] = t.Godkjenning;
        o["ri:kjentHull"] = Liste(t.KjenteHull.Select(h => (JsonNode)Tekst(h)));
        return o;
    }

    private static JsonObject Katalog(TjenestefasitKatalog k, IReadOnlyList<KatalogTjeneste> tjenester, KatalogValg valg, PresisjonRegel? presisjon)
    {
        var uri = valg.BasisUrl + "catalog.jsonld";
        var o = new JsonObject
        {
            ["@context"] = Kontekst(),
            ["@id"] = uri,
            ["@type"] = "dcat:Catalog",
            ["dct:identifier"] = uri,
            ["dct:title"] = Tekst(k.Tittel),
            ["dct:description"] = Tekst(k.Beskrivelse),
            // Utgiveren er prosjektet, som ikke har eget organisasjonsnummer. Før høsting til data.norge.no må prosjekteieren velge en
            // utgiver med orgnr (docs/38 §8).
            ["dct:publisher"] = new JsonObject
            {
                ["@id"] = "https://finnuro.github.io/regel-ide/",
                ["@type"] = "foaf:Agent",
                ["dct:identifier"] = "https://finnuro.github.io/regel-ide/",
                ["dct:title"] = Tekst("Regel-IDE"),
                ["foaf:name"] = Tekst("Regel-IDE"),
            },
            ["cv:contactPoint"] = Liste([Kontaktpunkt(null)]),
            ["owl:versionInfo"] = valg.Versjon,
            ["dct:issued"] = Dato(valg.Dato),
            ["dct:modified"] = Dato(valg.Dato),
            ["dct:license"] = Iri(Lisens),
            ["dct:language"] = Liste([Iri(Bokmal)]),
            ["dct:spatial"] = Liste([Iri(Norge)]),
            ["foaf:homepage"] = Iri("https://finnuro.github.io/regel-ide/katalog/tjenester/"),
            ["dcatno:containsService"] = Liste(tjenester.Select(t => (JsonNode)new JsonObject
            {
                ["@id"] = TjenesteUri(valg, t.Id),
                ["@type"] = "cpsv:PublicService",
                ["dct:title"] = Tekst(t.Tittel),
            })),
            ["dcatno:containsEvent"] = Liste(k.Livshendelser.Select(l => (JsonNode)Livshendelse(l, valg, full: true))),
        };
        // Målt presisjon fra presisjonsregisteret (data/fasit/presisjon.json), eller «ikke målt». Tillit = målt presisjon per regel
        // (prosjekteierens beslutning 2026-12-07).
        o["ri:presisjon"] = presisjon?.Maling is { } m
            ? new JsonObject
            {
                ["@type"] = "ri:Presisjon",
                ["ri:regel"] = presisjon.Id,
                ["ri:riktige"] = m.Riktige,
                ["ri:n"] = m.N,
                ["ri:verdi"] = m.Presisjon,
                ["ri:wilson95"] = Liste(m.Wilson95.Select(x => (JsonNode)JsonValue.Create(x)!)),
                ["ri:dato"] = m.Dato,
                ["ri:maltAv"] = m.MaltAv,
                ["ri:kilde"] = m.Kilde,
            }
            : JsonValue.Create("ikke målt");
        return o;
    }

    /// <summary>Skriver JSON-en med innrykk og ekte UTF-8 (ikke \uXXXX), som de andre genererte filene i repoet.</summary>
    public static string Serialiser(JsonObject o) => o.ToJsonString(new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    }) + "\n";
}

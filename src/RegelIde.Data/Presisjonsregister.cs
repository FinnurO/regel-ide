using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegelIde.Data;

// [Ny, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] Én modell, to linser. «KI-sporet» viser alt, også maskinelle forslag, med merke og
// MÅLT presisjon per regel. «Kvalitetssikret» viser bare det et menneske har godkjent eller vurdert faglig. Ingen data kopieres: linsen er et
// filter på godkjenningen (docs/33 §4.6), og et ledd flytter seg fra det ene sporet til det andre når godkjenningen endres. Tillit er målt
// presisjon per regel, ikke en KI-jurist per forslag (avgjørelse 2). Regler uten måling vises «ikke målt», aldri med et gjettet tall (CLAUDE.md §8).

/// <summary>De to linsene på samme modell. Avvist vises aldri, i noen av dem.</summary>
public static class Spor
{
    /// <summary>Alt i sammenheng, også maskinelle forslag. Standard (avgjørelse 3).</summary>
    public const string Ki = "ki";

    /// <summary>Bare det et menneske har godkjent eller vurdert faglig.</summary>
    public const string Kvalitetssikret = "kvalitetssikret";

    public static readonly string[] Alle = [Ki, Kvalitetssikret];

    /// <summary>Tolker <c>?spor=</c>. Tomt gir standard (KI-sporet); en ukjent verdi gir null, og endepunktet svarer 400 (ingen gjettet verdi).</summary>
    public static string? Tolk(string? verdi) => string.IsNullOrWhiteSpace(verdi) ? Ki
        : Alle.FirstOrDefault(s => string.Equals(s, verdi.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Oppdagelseskilden fasitimportene skriver (<c>fasit:&lt;fil&gt;:&lt;id&gt;</c>, <c>fasit:tjenester/…</c>, <c>fasit:kommunal/…</c>).</summary>
    public const string FasitPrefiks = "fasit:";

    /// <summary>
    /// [LÅST, prosjekteierens avgjørelser 2026-12-07] Hører et ledd til «Kvalitetssikret»? Ja for <c>godkjent</c>, og for <c>faglig_vurdert</c>
    /// når vurderingen ikke kommer fra en fasitimport. Nei for <c>maskinelt_foreslatt</c>, <c>manuelt_foreslatt</c> og NULL. <c>avvist</c> vises
    /// aldri.
    /// <para>[ENDRET, Johanns svar 2026-12-07 (1)] <c>faglig_vurdert</c> med oppdagelseskilde <c>fasit:</c> er KI-sporet: fasitene er laget av en
    /// KI-agent og kontrollert av juristagenten, ikke av et menneske (data/fasit/tjenester/README.md, docs/09 §46). Importene skriver likevel
    /// <c>faglig_vurdert</c>, og det endres ikke her: det er linsen som avgjør, ikke dataene.</para>
    /// </summary>
    public static bool ErKvalitetssikret(string? godkjenning, string? oppdagelsesKilde) => godkjenning switch
    {
        Strukturkanter.Godkjent => true,
        Strukturkanter.FagligVurdert => oppdagelsesKilde is null || !oppdagelsesKilde.StartsWith(FasitPrefiks, StringComparison.Ordinal),
        _ => false,
    };

    /// <summary>
    /// [Ny, Johanns svar 2026-12-07 (2)] Er en NODE (et begrep: klasse, rolle, område) med i «Kvalitetssikret»? En node som bare er foreslått (for
    /// eksempel rollen «kommunens klageorgan», opprettet som <c>maskinelt_foreslatt</c> for KI-sporet), er ikke det, og kanter og premisser som
    /// går til den, skjules i «Kvalitetssikret». NULL er registrert før godkjenningen fantes (#385) og regnes som gjeldende (docs/33 §5.16).
    /// <para>[ENDRET, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Gjelder også en AKTØR (<c>virksomheter.godkjenning</c>): en aktør
    /// KI-aktørsveipet har opprettet som <c>maskinelt_foreslatt</c>, vises i KI-sporet med merke og holdes, med kantene og tjenestene sine, ute
    /// av «Kvalitetssikret». Aktører som fantes før sveipet, er <c>godkjent</c> (migrasjonen <c>VirksomhetGodkjenning</c>).</para>
    /// </summary>
    public static bool ErNodeKvalitetssikret(string? godkjenning, string? oppdagelsesKilde) =>
        godkjenning is null || ErKvalitetssikret(godkjenning, oppdagelsesKilde);

    /// <summary>Skjemaforslag har sin egen statusliste (Venter | Godkjent | Avvist). Bare et godkjent forslag er kvalitetssikret.</summary>
    public static bool ErKvalitetssikretSkjema(string status) => status == "Godkjent";

    /// <summary>Skal leddet vises i sporet? Avvist vises aldri.</summary>
    public static bool Vises(string spor, string? godkjenning, string? oppdagelsesKilde) => godkjenning != Strukturkanter.Avvist
        && (spor == Ki || ErKvalitetssikret(godkjenning, oppdagelsesKilde));
}

// ------------------------------------------------------------------------------------------------ Registeret slik fila står

/// <summary>Én måling: k av n riktige i et juristutvalg (eller treff mot fasiten, se <see cref="Utvalg"/>), med Wilson 95 % regnet av
/// <c>data/fasit/presisjon.py</c>.</summary>
public sealed record PresisjonMaling
{
    [JsonPropertyName("riktige")] public int Riktige { get; init; }
    [JsonPropertyName("n")] public int N { get; init; }
    [JsonPropertyName("presisjon")] public double Presisjon { get; init; }
    [JsonPropertyName("wilson95")] public double[] Wilson95 { get; init; } = [];
    [JsonPropertyName("dato")] public string Dato { get; init; } = "";
    [JsonPropertyName("kilde")] public string Kilde { get; init; } = "";
    [JsonPropertyName("utvalg")] public string? Utvalg { get; init; }
    [JsonPropertyName("sak")] public string? Sak { get; init; }

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-07] Hvem som har målt: <c>ki-jurist</c> (juristagenten, en KI, på et utvalg) eller
    /// <c>ki-fasit</c> (treff mot den KI-annoterte strukturfasiten). Ingen måling er gjort av en menneskelig jurist.</summary>
    [JsonPropertyName("malt_av")] public string MaltAv { get; init; } = "";
}

public sealed record PresisjonNokkel
{
    [JsonPropertyName("felt")] public string Felt { get; init; } = "";
    [JsonPropertyName("prefiks")] public string Prefiks { get; init; } = "";
}

/// <summary>Én regel i registeret. <see cref="Maling"/> er null når regelen ikke er målt.</summary>
public sealed record PresisjonRegel
{
    [JsonPropertyName("id")] public string Id { get; init; } = "";
    [JsonPropertyName("navn")] public string Navn { get; init; } = "";
    [JsonPropertyName("art")] public string Art { get; init; } = "";
    [JsonPropertyName("nokler")] public List<PresisjonNokkel> Nokler { get; init; } = [];
    [JsonPropertyName("maling")] public PresisjonMaling? Maling { get; init; }
    [JsonPropertyName("tidligere")] public List<PresisjonMaling> Tidligere { get; init; } = [];
    [JsonPropertyName("merknad")] public string? Merknad { get; init; }
}

public sealed record PresisjonFil
{
    [JsonPropertyName("versjon")] public string Versjon { get; init; } = "";
    [JsonPropertyName("beskrivelse")] public string Beskrivelse { get; init; } = "";
    [JsonPropertyName("metode")] public string Metode { get; init; } = "";
    [JsonPropertyName("regler")] public List<PresisjonRegel> Regler { get; init; } = [];
}

/// <summary>Feltene et ledd slås opp med (<c>nokler[].felt</c> i fila).</summary>
public static class Presisjonsfelt
{
    public const string Strukturkant = "strukturkanter.oppdagelses_kilde";
    public const string Tjeneste = "tjenester.oppdagelses_kilde";
    public const string Vilkar = "vilkar.oppdagelses_kilde"; // [Ny, pilot sykt barn, 2026-12-11]
    public const string Skjemaforslag = "handling_masterforslag.regel";

    /// <summary>[Ny, KI-aktørsveipet 2026-12-07] En aktør som maskinen har opprettet (<c>ki-aktorsveip:brreg</c>).</summary>
    public const string Virksomhet = "virksomheter.oppdagelses_kilde";

    /// <summary>[Ny, begrepsregisteret på nettsiden 2026-12-24] Et begrep som maskinen har opprettet (<c>forekomst:M1</c>, <c>forekomst:M11</c>).</summary>
    public const string Begrep = "begreper.oppdagelses_kilde";
}

/// <summary>
/// [Ny, KI-sporet PR 1] Presisjonsregisteret (<c>data/fasit/presisjon.json</c>, innebygd). Oppslaget er lengste prefiks per felt, så
/// <c>monster:klage-paklages-til</c> treffer sin egen post før samleposten <c>monster:</c>. <c>manuell</c> og en tom kilde har ingen regel: det
/// er ikke et maskinelt ledd. En kilde uten treff gir null, og visningen sier «ikke målt», aldri et tall fra en annen regel.
/// </summary>
public sealed class Presisjonsregister
{
    public const string Ressursnavn = "RegelIde.Data.Presisjon.presisjon.json";

    private static readonly Lazy<Presisjonsregister> Innebygd = new(() => new Presisjonsregister(LesFil()));

    /// <summary>Registeret slik det er bygget inn i assemblyen.</summary>
    public static Presisjonsregister Standard => Innebygd.Value;

    public PresisjonFil Fil { get; }

    private readonly List<(string Felt, string Prefiks, PresisjonRegel Regel)> _nokler;

    public Presisjonsregister(PresisjonFil fil)
    {
        Fil = fil;
        _nokler = fil.Regler.SelectMany(r => r.Nokler.Where(n => n.Prefiks.Length > 0).Select(n => (n.Felt, n.Prefiks, r)))
            .OrderByDescending(x => x.Prefiks.Length).ToList();
    }

    internal static PresisjonFil LesFil()
    {
        using var strom = typeof(Presisjonsregister).Assembly.GetManifestResourceStream(Ressursnavn)
            ?? throw new InvalidOperationException($"Fant ikke den innebygde ressursen {Ressursnavn}.");
        return JsonSerializer.Deserialize<PresisjonFil>(strom) ?? throw new InvalidOperationException($"{Ressursnavn} er tom.");
    }

    /// <summary>Regelen bak verdien i feltet (lengste prefiks), eller null. Skiller mellom store og små bokstaver: nøklene er koder.</summary>
    public PresisjonRegel? SlaOpp(string felt, string? verdi)
    {
        if (string.IsNullOrWhiteSpace(verdi) || verdi == "manuell") return null;
        foreach (var (f, prefiks, regel) in _nokler)
        {
            if (f == felt && verdi.StartsWith(prefiks, StringComparison.Ordinal)) return regel;
        }
        return null;
    }
}

/// <summary>
/// [Ny, KI-sporet PR 1] Merket for ett ledd (strukturkant, tjeneste eller skjemaforslag): godkjenningen, om det hører til «Kvalitetssikret», kilden
/// (oppdagelseskilden eller regelen) og regelen fra registeret med målingen. <see cref="Regel"/> er null for et manuelt ledd og for en maskinell
/// kilde uten post i registeret; da er <see cref="Maskinelt"/> avgjørende for om visningen sier «ikke målt».
/// </summary>
public sealed record LeddMerke(string Art, string? Godkjenning, bool Kvalitetssikret, string? Kilde, bool Maskinelt, PresisjonRegel? Regel)
{
    public const string ArtKant = "kant";
    public const string ArtTjeneste = "tjeneste";
    public const string ArtSkjema = "skjema";
    public const string ArtVirksomhet = "virksomhet";
    public const string ArtBegrep = "begrep";

    /// <summary>Er leddet laget av en maskin? Alt med en kilde som ikke er <c>manuell</c>; en tom kilde regnes ikke som maskinell (ingen gjetting
    /// om opphav), men har heller ingen regel.</summary>
    public static bool ErMaskinelt(string? kilde) => !string.IsNullOrWhiteSpace(kilde) && kilde != "manuell";

    public static LeddMerke ForKant(StrukturkantEntitet k, Presisjonsregister register) => new(ArtKant, k.Status,
        Spor.ErKvalitetssikret(k.Status, k.OppdagelsesKilde), k.OppdagelsesKilde, ErMaskinelt(k.OppdagelsesKilde),
        register.SlaOpp(Presisjonsfelt.Strukturkant, k.OppdagelsesKilde));

    public static LeddMerke ForTjeneste(TjenesteEntitet t, Presisjonsregister register) => new(ArtTjeneste, t.Godkjenning,
        Spor.ErKvalitetssikret(t.Godkjenning, t.OppdagelsesKilde), t.OppdagelsesKilde, ErMaskinelt(t.OppdagelsesKilde),
        register.SlaOpp(Presisjonsfelt.Tjeneste, t.OppdagelsesKilde));

    /// <summary>[Ny, KI-aktørsveipet 2026-12-07] Merket for en aktør: godkjenningen, om den er med i «Kvalitetssikret» (noderegelen) og regelen fra
    /// registeret når den er maskinelt opprettet. Aktører fra seedene (<c>seed</c>) og livsløpet er godkjent og får bare «Godkjent».</summary>
    public static LeddMerke ForVirksomhet(Virksomhet v, Presisjonsregister register) => new(ArtVirksomhet, v.Godkjenning,
        Spor.ErNodeKvalitetssikret(v.Godkjenning, v.OppdagelsesKilde), v.OppdagelsesKilde,
        v.Godkjenning != Strukturkanter.Godkjent && ErMaskinelt(v.OppdagelsesKilde) && v.OppdagelsesKilde != "seed",
        register.SlaOpp(Presisjonsfelt.Virksomhet, v.OppdagelsesKilde));

    /// <summary>[Ny, begrepsregisteret på nettsiden 2026-12-24] Merket for et begrep, med noderegelen som for en aktør. Et begrep fra
    /// definisjonsbestemmelsene (<c>forekomst:M1</c>/<c>forekomst:M11</c>) får målingen fra registeret. Maskinelt er det som har godkjenningen
    /// <c>maskinelt_foreslatt</c>; nodebegreper med kilden <c>manuell:…</c> er ikke det.</summary>
    public static LeddMerke ForBegrep(BegrepEntitet b, Presisjonsregister register) => new(ArtBegrep, b.Godkjenning,
        Spor.ErNodeKvalitetssikret(b.Godkjenning, b.OppdagelsesKilde), b.OppdagelsesKilde,
        b.Godkjenning == Strukturkanter.MaskineltForeslatt,
        register.SlaOpp(Presisjonsfelt.Begrep, b.OppdagelsesKilde));

    /// <summary>Et skjemaforslag er alltid maskinelt (skjemareglene). Godkjenningen oversettes til samme vokabular som kantene.</summary>
    public static LeddMerke ForSkjema(string status, string regel, Presisjonsregister register) => new(ArtSkjema,
        status switch { "Godkjent" => Strukturkanter.Godkjent, "Avvist" => Strukturkanter.Avvist, _ => Strukturkanter.MaskineltForeslatt },
        Spor.ErKvalitetssikretSkjema(status), regel, true, register.SlaOpp(Presisjonsfelt.Skjemaforslag, regel));
}

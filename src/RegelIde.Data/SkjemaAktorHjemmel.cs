using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace RegelIde.Data;

/// <summary>
/// [Ny, oppdraget 2026-12-23 «skjema til aktør og hjemmel», docs/40] Ansvarlig aktør og hjemmel for ett høstet skjema (en handling fra
/// <see cref="EksternKildeEntitet"/>), som maskinelt forslag. Én rad per handling, lag og mål: aktørlaget peker på en aktør
/// (<see cref="VirksomhetId"/>) eller en klasse (<see cref="BegrepId"/>, for eksempel «kommune» når et skjema hos statsforvalteren behandles av
/// kommunen); hjemmelslaget peker på en bestemmelse (<see cref="RettskildeId"/> og <see cref="Eid"/>), eller sier at skjemaet ikke har hjemmel i
/// lov eller forskrift (<c>uten_lovhjemmel</c>, for interne skjema og tilskudd som bare bygger på budsjettvedtak).
/// <para>
/// <see cref="Sikkerhet"/> er terskelen fra <c>data/fasit/skjema/skjemakobling.json</c> (docs/40 §5): «sikker» publiseres på nettsiden, «usikker»
/// står i egen liste med <see cref="Grunn"/>. Ingen rad er godkjent av et menneske; <see cref="Godkjenning"/> er alltid maskinelt_foreslatt fra
/// kjøringen. <see cref="Nokkel"/> gjør kjøringen idempotent (unik per handling og lag): samme mål gir samme rad, og en rad som ikke lenger
/// foreslås, blir <c>foreldet</c>, aldri slettet.
/// </para>
/// </summary>
public sealed class SkjemakoblingEntitet
{
    public Guid Id { get; set; }
    public Guid HandlingId { get; set; }
    public Guid? EksternKildeId { get; set; }
    public required string Kildetype { get; set; }
    public required string Lag { get; set; }       // aktor | hjemmel
    public required string Nokkel { get; set; }    // v:<id> | b:<id> | r:<rettskilde>:<eid> | ingen
    public required string Utfall { get; set; }    // aktor | klasse | hjemmel | uten_lovhjemmel
    public string? Art { get; set; }               // myndighetsutovelse | tilskudd | intern | informasjon | annet
    public Guid? VirksomhetId { get; set; }
    public Guid? BegrepId { get; set; }
    public Guid? RettskildeId { get; set; }
    public string? Eid { get; set; }
    /// <summary>Kompetansekanten (K, P eller F) for aktøren eller klassen med samme hjemmel, når den finnes. Støtte, ikke grunnlag.</summary>
    public Guid? StotteKantId { get; set; }
    public required string Sikkerhet { get; set; } // sikker | usikker
    public string? Grunn { get; set; }             // hvorfor usikker
    public string? Grunnlag { get; set; }          // begrunnelsen i klartekst
    public string? Konfidens { get; set; }
    public string? Regel { get; set; }
    public string Godkjenning { get; set; } = Strukturkanter.MaskineltForeslatt;
    public required string OppdagelsesKilde { get; set; }
    /// <summary>Proveniens i klartekst: hva i kilden og i korpuset forslaget bygger på (orgnr i kilden, regelen, KI-svaret og kontrollen).</summary>
    public string? Proveniens { get; set; }
    public string Entitetsstatus { get; set; } = "gjeldende";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>Konstantene for skjemakoblingen (docs/40).</summary>
public static class Skjemakoblinger
{
    public const string LagAktor = "aktor", LagHjemmel = "hjemmel";
    public const string UtfallAktor = "aktor", UtfallKlasse = "klasse", UtfallHjemmel = "hjemmel", UtfallUtenLovhjemmel = "uten_lovhjemmel";
    public const string Sikker = "sikker", Usikker = "usikker";
    public const string Myndighetsutovelse = "myndighetsutovelse", Tilskudd = "tilskudd", Intern = "intern", Informasjon = "informasjon", Annet = "annet";

    /// <summary>Kildene i Johanns rekkefølge (bestillingen 2026-12-23). «fylkesmennene» er tolket som fylkeskommunene (docs/40 §1).</summary>
    public static readonly IReadOnlyList<string> Rekkefolge =
    [
        TjenestelisteImporter.Statsforvalter, TjenestelisteImporter.FylkeskommuneDialog, "oppgaveregister_skjema", "altinn_ressurs",
        "altinn_skjemaoversikt", "kommune_tjeneste",
    ];

    /// <summary>Oppdagelseskilden for KI-laget: «ki:&lt;modell&gt;:skjemakobling», så presisjonsregisteret kan slå opp målingen.</summary>
    public const string KiSuffiks = ":skjemakobling";
    public const string KildeTilbysAv = "kilde:tilbys_av";
    public const string RegelPrefiks = "regel:skjema:";

    /// <summary>Nøkkelen som skiller to skjema i KI-laget: navn, beskrivelse og tema, normalisert. Like skjema hos flere utgivere (samme
    /// navn i ti statsforvalterembeter) får samme svar, så KI kalles én gang.</summary>
    public static string Innholdsnokkel(string promptversjon, string navn, string? beskrivelse, string? tema)
    {
        static string N(string? s) => Regex.Replace((s ?? "").Trim().ToLowerInvariant(), @"\s+", " ");
        var b = Encoding.UTF8.GetBytes($"{promptversjon}\u001f{N(navn)}\u001f{N(beskrivelse)}\u001f{N(tema)}");
        return Convert.ToHexString(SHA256.HashData(b))[..16].ToLowerInvariant();
    }

    /// <summary>Normaliserer et lov- eller forskriftsnavn til oppslagsnøkkel: små bokstaver, uten forkortelsen etter tankestrek, uten
    /// avsluttende punktum og med enkle mellomrom. «Forurensningsloven – forurl» og «forurensningsloven» gir samme nøkkel.</summary>
    public static string NormaliserLovnavn(string s)
    {
        var t = s.Trim();
        var strek = t.IndexOf(" – ", StringComparison.Ordinal);
        if (strek > 0) t = t[..strek];
        t = t.Replace('–', '-').Replace('—', '-');
        t = Regex.Replace(t.ToLowerInvariant(), @"\s+", " ").Trim().TrimEnd('.').Trim();
        return t;
    }

    /// <summary>Alle oppslagsnøklene for én rettskilde: kortnavnet, navnet i parentes eller klammer i tittelen, tittelen og tittelen uten
    /// parentesen. Ren funksjon.</summary>
    public static IEnumerable<string> Lovnokler(string tittel, string? kortnavn)
    {
        if (!string.IsNullOrWhiteSpace(kortnavn)) yield return NormaliserLovnavn(kortnavn);
        yield return NormaliserLovnavn(tittel);
        foreach (Match m in Regex.Matches(tittel, @"[\(\[]([^\)\]]+)[\)\]]"))
        {
            var inni = m.Groups[1].Value;
            if (inni.Length > 3 && !inni.Contains(' ') || inni.EndsWith("loven", StringComparison.OrdinalIgnoreCase)
                || inni.EndsWith("lova", StringComparison.OrdinalIgnoreCase) || inni.EndsWith("forskriften", StringComparison.OrdinalIgnoreCase))
                yield return NormaliserLovnavn(inni);
        }
        var uten = Regex.Replace(tittel, @"\s*[\(\[][^\)\]]*[\)\]]\s*", " ");
        if (uten != tittel) yield return NormaliserLovnavn(uten);
    }

    /// <summary>Normaliserer et paragrafnummer til sammenligning: «§ 18 a» og «18a» gir «18a».</summary>
    /// <summary>ELI fra Lovdatas dokument-id: «LOV-1981-03-13-6» blir https://lovdata.no/eli/lov/1981/03/13/6/nor. Null når formen er en annen.</summary>
    public static string? EliFraLovdataId(string? id)
    {
        if (id is null) return null;
        var m = Regex.Match(id.Trim(), @"^(LOV|FOR)-(\d{4})-(\d{2})-(\d{2})-(\d+)$", RegexOptions.IgnoreCase);
        if (!m.Success) return null;
        var type = m.Groups[1].Value.Equals("LOV", StringComparison.OrdinalIgnoreCase) ? "lov" : "forskrift";
        return $"https://lovdata.no/eli/{type}/{m.Groups[2].Value}/{m.Groups[3].Value}/{m.Groups[4].Value}/{int.Parse(m.Groups[5].Value)}/nor";
    }

    public static string NormaliserParagraf(string s) => Regex.Replace(s.Replace("§", "").ToLowerInvariant(), @"\s+", "");

    /// <summary>Kortformen av en eId (uten ELI-prefikset), for prompten og visningen: «§20/ledd-1».</summary>
    public static string KortEid(string eid, string? eli) =>
        eli is not null && eid.StartsWith(eli + "/", StringComparison.Ordinal) ? eid[(eli.Length + 1)..] : eid;

    private static readonly string[] Ordenstall = ["", "første", "andre", "tredje", "fjerde", "femte", "sjette", "sjuende", "åttende", "niende", "tiende"];

    /// <summary>Paragraf og ledd i klartekst fra en eId: «§20/ledd-1» blir «§ 20 første ledd», «§18a» blir «§ 18 a». Ren funksjon.</summary>
    public static string Etikett(string kortEid)
    {
        var m = Regex.Match(kortEid, @"§([0-9]+)([a-z]?)(?:-([0-9]+)([a-z]?))?(?:/ledd-([0-9]+))?(?:/punkt-([0-9a-z]+))?");
        if (!m.Success) return kortEid;
        var p = "§ " + m.Groups[1].Value + (m.Groups[2].Value != "" ? " " + m.Groups[2].Value : "")
                + (m.Groups[3].Success && m.Groups[3].Value != "" ? "-" + m.Groups[3].Value + (m.Groups[4].Value != "" ? " " + m.Groups[4].Value : "") : "");
        if (m.Groups[5].Success && int.TryParse(m.Groups[5].Value, out var l))
            p += " " + (l < Ordenstall.Length ? Ordenstall[l] : l + ".") + " ledd";
        if (m.Groups[6].Success && m.Groups[6].Value != "") p += " bokstav/nr. " + m.Groups[6].Value;
        return p;
    }
}

// ------------------------------------------------------------------------------------------------------------------------------------------
// Konfigurasjonen (data/fasit/skjema/skjemakobling.json)
// ------------------------------------------------------------------------------------------------------------------------------------------

public sealed record SkjemakoblingKonfig(
    [property: JsonPropertyName("versjon")] string Versjon,
    [property: JsonPropertyName("promptversjon")] string Promptversjon,
    [property: JsonPropertyName("promptversjon_kontroll")] string PromptversjonKontroll,
    [property: JsonPropertyName("terskel")] SkjemaTerskel Terskel,
    [property: JsonPropertyName("kilder")] IReadOnlyDictionary<string, SkjemaKildeKonfig> Kilder,
    [property: JsonPropertyName("aktoralias")] IReadOnlyList<SkjemaAktoralias> Aktoralias,
    [property: JsonPropertyName("regler")] IReadOnlyList<SkjemaRegel> Regler)
{
    /// <summary>Leser konfigurasjonen, og reglene fra juristrunden (regler-jurist.json i samme mappe) når fila finnes. Reglene i
    /// konfigurasjonen går foran, så en håndskrevet regel kan overstyre en fra juristrunden.
    /// [Ny, kilde 5] Deretter regelfilene per kilde (<c>&lt;mappe&gt;/&lt;kilde&gt;/regler.json</c>, for eksempel kommune_tjeneste/), som også kan
    /// ha kildens konfigurasjon og egne aktøralias. Kildespesifikke regler ligger dermed i egne filer og ikke i skjemakobling.json.</summary>
    public static SkjemakoblingKonfig Les(string sti)
    {
        var k = JsonSerializer.Deserialize<SkjemakoblingKonfig>(File.ReadAllText(sti)) ?? throw new InvalidOperationException($"{sti} er tom.");
        var mappe = Path.GetDirectoryName(Path.GetFullPath(sti))!;
        var jurist = Path.Combine(mappe, "regler-jurist.json");
        if (File.Exists(jurist))
            k = k with { Regler = [.. k.Regler, .. JsonSerializer.Deserialize<SkjemaRegelfil>(File.ReadAllText(jurist))?.Regler ?? []] };
        foreach (var fil in Directory.GetDirectories(mappe).Order(StringComparer.Ordinal).Select(d => Path.Combine(d, "regler.json")).Where(File.Exists))
        {
            var f = JsonSerializer.Deserialize<SkjemaRegelfil>(File.ReadAllText(fil));
            if (f is null) continue;
            var kilder = new Dictionary<string, SkjemaKildeKonfig>(k.Kilder);
            foreach (var (navn, kk) in f.Kilder ?? new Dictionary<string, SkjemaKildeKonfig>()) kilder.TryAdd(navn, kk);
            k = k with { Kilder = kilder, Aktoralias = [.. k.Aktoralias, .. f.Aktoralias ?? []], Regler = [.. k.Regler, .. f.Regler] };
        }
        return k;
    }
}

/// <summary>regler-jurist.json: reglene som data/fasit/skjema/juristrunde/lag_regler.py lager av juristens vurderinger. Regelfilene per kilde
/// (<c>&lt;kilde&gt;/regler.json</c>) har samme form, og kan i tillegg ha kildens konfigurasjon og aktøralias.</summary>
public sealed record SkjemaRegelfil(
    [property: JsonPropertyName("regler")] IReadOnlyList<SkjemaRegel> Regler,
    [property: JsonPropertyName("kilder")] IReadOnlyDictionary<string, SkjemaKildeKonfig>? Kilder = null,
    [property: JsonPropertyName("aktoralias")] IReadOnlyList<SkjemaAktoralias>? Aktoralias = null);

/// <summary>Terskelen for «sikker» (docs/40 §5). Satt slik at målt presisjon for det som publiseres er minst 0,9 med nedre Wilson-grense
/// minst 0,8; tallene står i presisjonsregisteret.</summary>
public sealed record SkjemaTerskel(
    [property: JsonPropertyName("beskrivelse")] string Beskrivelse,
    [property: JsonPropertyName("hjemmel_kontroll")] IReadOnlyList<string> HjemmelKontroll,
    [property: JsonPropertyName("hjemmel_konfidens")] IReadOnlyList<string> HjemmelKonfidens,
    [property: JsonPropertyName("hjemmel_kontroll_med_stotte")] IReadOnlyList<string> HjemmelKontrollMedStotte,
    [property: JsonPropertyName("uten_lovhjemmel_arter")] IReadOnlyList<string> UtenLovhjemmelArter,
    [property: JsonPropertyName("uten_lovhjemmel_konfidens")] IReadOnlyList<string> UtenLovhjemmelKonfidens,
    [property: JsonPropertyName("aktor_utgiver_konfidens")] IReadOnlyList<string> AktorUtgiverKonfidens,
    [property: JsonPropertyName("aktor_annen_konfidens")] IReadOnlyList<string> AktorAnnenKonfidens);

/// <summary>Én kilde: hvem utgiveren er (til KI), formene KI kan bruke om utgiveren, og klassen utgiverne er medlemmer av (støtten fra
/// kompetansekantene).</summary>
public sealed record SkjemaKildeKonfig(
    [property: JsonPropertyName("navn")] string Navn,
    [property: JsonPropertyName("utgiver")] string Utgiver,
    [property: JsonPropertyName("utgiverformer")] IReadOnlyList<string> Utgiverformer,
    [property: JsonPropertyName("klasse")] string? Klasse,
    [property: JsonPropertyName("kontekst")] string Kontekst,
    // [Ny, kilde 4] Hjemmelen fra KI er sikker når kontrollen sier ja og den valgte paragrafen er en kilden selv viser til (målt per kilde).
    [property: JsonPropertyName("hjemmel_ved_kildesamsvar")] bool HjemmelVedKildesamsvar = false,
    // [Ny, kilde 4] Kildelaget, målt per kilde i juristrunden: eieren i kilden er den ansvarlige (sikker med mindre kontrollen mot lovteksten
    // sier at kompetansen ligger hos en annen), og bestemmelsene kilden selv viser til (paragraf eller ledd i korpuset) er hjemmelen.
    [property: JsonPropertyName("aktor_fra_kilden")] bool AktorFraKilden = false,
    [property: JsonPropertyName("hjemmel_fra_kilden")] bool HjemmelFraKilden = false,
    // [Ny, kilde 3] Også lovreferansene i forarbeidet som bare peker på dokumentet (uten paragraf), som hint til KI steg A. Av som standard, så
    // nøkkelen til de lagrede svarene ikke endres for kildene som alt er kjørt.
    [property: JsonPropertyName("dokumentreferanser")] bool Dokumentreferanser = false);

/// <summary>Et navn KI bruker om en aktør eller klasse, og hva det peker på (organisasjonsnummer eller klassens term).</summary>
public sealed record SkjemaAktoralias(
    [property: JsonPropertyName("former")] IReadOnlyList<string> Former,
    [property: JsonPropertyName("orgnr")] string? Orgnr,
    [property: JsonPropertyName("klasse")] string? Klasse);

/// <summary>En regel i mønsterlaget: et regulært uttrykk på navnet (og eventuelt beskrivelsen) gir art, ansvarlig og hjemmel. Regelen er en
/// faglig vurdering skrevet av modellereren og målt av juristen som resten.
/// <para>[Ny, kilde 5, docs/40 §8] En regel kan i stedet treffe på klyngen fra forarbeidet (<see cref="Klynger"/>, <c>klynge_id</c> i
/// eiere.json) eller på bestemte handlinger (<see cref="Handlinger"/>); alle kriteriene som er satt, må treffe, og en regel uten noen av dem
/// treffer ingenting. <see cref="AktorSikkerhet"/> og <see cref="HjemmelSikkerhet"/> med grunn lar regelen si «usikker» (en klynge som blander
/// skjematyper, en restklynge som ikke er vurdert). <see cref="UtenLovhjemmel"/> skiller «uten hjemmel i lov» fra «ikke avgjort» når
/// <see cref="Hjemler"/> er tom; uten feltet betyr tom liste «uten lovhjemmel», som før.</para></summary>
public sealed record SkjemaRegel(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("kilder")] IReadOnlyList<string> Kilder,
    [property: JsonPropertyName("navn")] string? Navn,
    [property: JsonPropertyName("utelat")] string? Utelat,
    [property: JsonPropertyName("art")] string Art,
    [property: JsonPropertyName("ansvarlig")] string Ansvarlig,
    [property: JsonPropertyName("hjemler")] IReadOnlyList<SkjemaRegelHjemmel> Hjemler,
    [property: JsonPropertyName("begrunnelse")] string Begrunnelse,
    [property: JsonPropertyName("klynger")] IReadOnlyList<string>? Klynger = null,
    [property: JsonPropertyName("handlinger")] IReadOnlyList<Guid>? Handlinger = null,
    [property: JsonPropertyName("uten_lovhjemmel")] bool? UtenLovhjemmel = null,
    [property: JsonPropertyName("aktor_sikkerhet")] string? AktorSikkerhet = null,
    [property: JsonPropertyName("aktor_grunn")] string? AktorGrunn = null,
    [property: JsonPropertyName("hjemmel_sikkerhet")] string? HjemmelSikkerhet = null,
    [property: JsonPropertyName("hjemmel_grunn")] string? HjemmelGrunn = null)
{
    /// <summary>Om regelen treffer skjemaet: kilden, og alle kriteriene som er satt (navn og utelat, klyngen, handlingene). Ren funksjon.</summary>
    public bool Treffer(string kilde, SkjemaInn s, string? klynge)
    {
        if (!Kilder.Contains(kilde) || (Navn is null && Klynger is null && Handlinger is null)) return false;
        if (Handlinger is not null && !s.Utgivere.Any(u => Handlinger.Contains(u.HandlingId))) return false;
        if (Klynger is not null && (klynge is null || !Klynger.Contains(klynge))) return false;
        if (Navn is not null && !Regex.IsMatch(s.Navn, Navn, RegexOptions.IgnoreCase)) return false;
        return Utelat is null || !Regex.IsMatch(s.Navn, Utelat, RegexOptions.IgnoreCase);
    }
}

public sealed record SkjemaRegelHjemmel(
    [property: JsonPropertyName("eli")] string Eli,
    [property: JsonPropertyName("eid")] string Eid);

// ------------------------------------------------------------------------------------------------------------------------------------------
// Inndata, KI-svar og resultat
// ------------------------------------------------------------------------------------------------------------------------------------------

/// <summary>Utgiveren av ett skjema (én handling). <see cref="Utfall"/> er «klasse» når eieren i kilden er en klasse (kilde 4); da er
/// <see cref="VirksomhetId"/> klassens begrep-id.</summary>
public sealed record SkjemaUtgiver(Guid HandlingId, Guid VirksomhetId, string Navn, string? Orgnr, string Utfall = Skjemakoblinger.UtfallAktor);
public sealed record SkjemaKildereferanse(Guid RettskildeId, string Eid, string? Fritekst);

/// <summary>Ett skjema fra kilden (én <see cref="EksternKildeEntitet"/>) med handlingene, én per utgiver.</summary>
public sealed record SkjemaInn(Guid EksternKildeId, string EksternId, string Kildetype, string Navn, string? Beskrivelse, string? Tema, string? Url,
    IReadOnlyList<SkjemaUtgiver> Utgivere, IReadOnlyList<SkjemaKildereferanse> Kildereferanser);

public sealed record KiHjemmelforslag(
    [property: JsonPropertyName("lov")] string? Lov,
    [property: JsonPropertyName("paragraf")] string? Paragraf,
    [property: JsonPropertyName("ledd")] int? Ledd,
    [property: JsonPropertyName("lovdata_id")] string? LovdataId = null);

/// <summary>Svaret i steg A (forslaget) for ett skjema. [Ny, kh-04] <see cref="Modell"/> er modellen som laget svaret, lagret med svaret i ki-utdata
/// (<c>RegelIde:KiAgent:Modell</c> da kallet ble gjort). Null for svar som ble laget før modellen ble lagret.</summary>
public sealed record KiSkjemaforslag(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("art")] string? Art,
    [property: JsonPropertyName("ansvarlig")] string? Ansvarlig,
    [property: JsonPropertyName("hjemler")] IReadOnlyList<KiHjemmelforslag>? Hjemler,
    [property: JsonPropertyName("konfidens")] string? Konfidens,
    [property: JsonPropertyName("begrunnelse")] string? Begrunnelse,
    [property: JsonPropertyName("modell")] string? Modell = null);

/// <summary>Svaret i steg B (kontrollen mot lovteksten) for ett skjema.</summary>
public sealed record KiSkjemakontroll(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("hjemmel")] string? Hjemmel,
    [property: JsonPropertyName("valgt")] IReadOnlyList<string>? Valgt,
    [property: JsonPropertyName("aktor")] string? Aktor,
    [property: JsonPropertyName("begrunnelse")] string? Begrunnelse,
    [property: JsonPropertyName("se")] IReadOnlyList<string>? Se = null);

/// <summary>Aktøren i resultatet: en virksomhet (id, navn, orgnr) eller en klasse (id, term).</summary>
public sealed record SkjemaAktorUt(string Utfall, Guid Id, string Navn, string? Orgnr, Guid HandlingId);

/// <summary>Hjemmelen i resultatet: rettskilden og bestemmelsen, med etiketten og om en kompetansekant støtter den.</summary>
public sealed record SkjemaHjemmelUt(Guid RettskildeId, string Rettskilde, string? Kortnavn, string Eli, string Eid, string KortEid, string Etikett,
    Guid? StotteKantId);

/// <summary>Resultatet for ett skjema: forslaget per lag, sikkerheten og grunnen, og hva det bygger på.</summary>
public sealed record SkjemaResultat(
    Guid EksternKildeId, string EksternId, string Navn, string? Beskrivelse, string? Tema, string? Url, string Kilde, string Art, string Lag1Kilde,
    string? AnsvarligForslag, IReadOnlyList<SkjemaAktorUt> Aktorer, string AktorSikkerhet, string? AktorGrunn,
    IReadOnlyList<SkjemaHjemmelUt> Hjemler, bool UtenLovhjemmel, string HjemmelSikkerhet, string? HjemmelGrunn,
    string? Konfidens, string? Kontroll, string? KontrollAktor, string? Begrunnelse, string? KontrollBegrunnelse, string? Regel,
    IReadOnlyList<string> UloesteLover, string? UloestAktor, string Oppdagelseskilde, string Innholdsnokkel, bool KildeSamsvar = false, bool HjemmelFraKilden = false)
{
    /// <summary>[Ny, kh-04] Sann når KI-oppdagelseskilden ikke kommer fra det lagrede svaret (svaret ble laget før modellen ble lagret med det), men
    /// fra modellen som er konfigurert nå. Skrivingen beholder da oppdagelseskilden som står i basen, så en ny kjøring ikke skriver om proveniensen.</summary>
    public bool KiModellUkjent { get; init; }

    /// <summary>Publiseres i lista over koblede skjema når begge lag er sikre.</summary>
    public bool Koblet => AktorSikkerhet == Skjemakoblinger.Sikker && HjemmelSikkerhet == Skjemakoblinger.Sikker;
}

/// <summary>Anslaget for KI-laget før kjøringen (steg A og B), og det som faktisk ble brukt. [ENDRET 2026-12-24] <see cref="KostnadEur"/> er null
/// når prisen er ukjent (verken kostnad fra leverandøren i tidligere kall eller konfigurert pris), se <see cref="KiPris"/>.</summary>
public sealed record SkjemaKiAnslag(int Skjema, int UnikeInnhold, int MedRegel, int StegAUtenSvar, int StegAKall, int StegBUtenSvar, int StegBKall,
    long InnTokens, long UtTokens, decimal? KostnadEur, string Grunnlag);

public sealed record SkjemaAktorHjemmelRapport(
    string Kilde, bool Skrevet, bool KiKall, string Promptversjon, int Skjema, int Handlinger, int Koblede, int Usikre,
    IReadOnlyDictionary<string, int> PerArt, IReadOnlyDictionary<string, int> AktorPerSikkerhet, IReadOnlyDictionary<string, int> HjemmelPerSikkerhet,
    IReadOnlyDictionary<string, int> PerGrunn, IReadOnlyDictionary<string, int> UkjenteAktorer, IReadOnlyDictionary<string, int> UkjenteLover,
    SkjemaKiAnslag Anslag, int KiKallGjort, long KiInnTokens, long KiUtTokens, decimal? KiKostnadEur, int Nye, int Oppdatert, int Uendret, int Foreldet,
    IReadOnlyList<string> Hull, IReadOnlyList<SkjemaResultat> Resultater)
{
    public string Bruk { get; init; } = SkjemaAktorHjemmelTjeneste.Bruk;

    /// <summary>[Ny 2026-12-24] Hvor <see cref="KiKostnadEur"/> kommer fra: leverandørens usage.cost, konfigurert pris, eller ukjent (da er den null).</summary>
    public string? KiKostnadGrunnlag { get; init; }
}

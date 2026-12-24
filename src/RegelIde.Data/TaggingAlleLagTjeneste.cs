using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 «tagg alt», docs/39] Lagene taggingen går gjennom, i rekkefølge. Et spenn som et tidligere lag (eller en tagg som
/// alt finnes) har tatt, tagges ikke igjen: egennavnet («Oslo kommune») går foran klassen («kommune»), og den generiske omtalen («kommunen») går
/// foran klassen.</summary>
public static class TaggLag
{
    /// <summary>Egennavn på en aktør (navneformene, ikke de generiske): kind <c>virksomhet</c>.</summary>
    public const string Aktor = "aktor";
    /// <summary>Generisk omtale («kommunen», «departementet»): kind <c>virksomhet</c> mot den generiske navneformen. Hva den betyr, avgjør
    /// bindingen eller standardregelen når taggen vises (<see cref="GeneriskNavneformTjeneste"/>).</summary>
    public const string Generisk = "generisk";
    public const string Klasse = "klasse";
    public const string Rolle = "rolle";
    public const string Omrade = "omrade";
    /// <summary>[Ny, Johanns avgjørelse 2026-12-23] Et kommuneord i geografisk betydning («bosatt i kommunen», «kommunene Sveio og Etne»): kind
    /// <c>begrep</c> mot området <see cref="TaggingAlleLagTjeneste.KommuneomradeTerm"/>, ikke klassen «kommune» eller den generiske omtalen.</summary>
    public const string OmradeKommune = "omrade-kommune";
    /// <summary>Definisjonen i en begrepsforekomst («I loven her menes med …»).</summary>
    public const string ForekomstDefinisjon = "forekomst-definisjon";
    /// <summary>Bruken av det definerte ordet i samme rettskilde.</summary>
    public const string ForekomstBruk = "forekomst-bruk";

    public static readonly string[] Alle = [Aktor, Generisk, Klasse, Rolle, Omrade, OmradeKommune, ForekomstDefinisjon, ForekomstBruk];

    /// <summary>Oppdagelseskilden for mønsterlagene, lagret i <see cref="TekstTaggEntitet.KildeDetalj"/> og brukt som nøkkel i presisjonsregisteret.</summary>
    public static string Kildedetalj(string lag) => "monster:tagging-" + lag;
}

/// <summary>[Ny, docs/39 §2] En form taggingen søker etter, og hva den peker på.</summary>
/// <param name="KunIRettskilde">Satt for en klasse eller rolle som bare gjelder i én lov (<see cref="BegrepEntitet.LovkildeId"/>).</param>
public sealed record Taggform(string Form, string Lag, Guid RefId, Guid? KunIRettskilde = null);

/// <summary>
/// [Ny, docs/39 §2] Reglene for ett treff, som rene funksjoner (testes uten base). En regel som slår til, gir en grunn; treffet tagges ikke, og spennet
/// holdes av så en kortere form ikke treffer inni det.
/// </summary>
public static class TaggingRegler
{
    public const string EgennavnForan = "egennavn_foran";
    public const string EgennavnEtter = "egennavn_etter";
    public const string StedsnavnEtter = "stedsnavn_etter";
    /// <summary>«retten» i betydningen en rettighet («retten til», «har retten», «sin rett»), ikke domstolen.</summary>
    public const string Rettighet = "rettighet";

    /// <summary>Ordet står i tittelen på en lov («lov om helsetjenesten i kommunene»): henvisningen gjelder loven (juristrunde 1, #572).</summary>
    public const string Lovtittel = "lovtittel";
    /// <summary>Et kommuneord i geografisk betydning: fulgt av en rekke navn («kommunene Sveio og Etne»), «deler av kommuner», «i den kommune
    /// der» (juristrunde 1, #572). Ordet viser til området, ikke til kommunen som aktør.</summary>
    public const string Omradebetydning = "omradebetydning";
    /// <summary>[Ny, Johanns avgjørelse 2026-12-23] Ordene foran et kommuneord som gjør det geografisk: å bo, oppholde seg, ha eiendom eller ligge
    /// i kommunen, og «innenfor/utenfor (hele) kommunen».</summary>
    private static readonly Regex GeografiskForan = new(
        @"(?:\b(?:bosatt|busett|busette|bor|bur|bodde|budde|oppholder\s+seg|opphalder\s+seg|oppholdt\s+seg|opphald|opphold|hjemmehørende|"
        + @"heimehøyrande|innbyggere|innbyggerne|innbyggjarar|innbyggjarane|eiendom|eiendommer|eiendommen|eigedom|eigedomar|arealer|arealene|areala|"
        + @"ligger|ligg|beliggende|utvikling)\s+(?:i|innen|innenfor|innanfor)\s+(?:(?:hele|heile|den|denne)\s+)?"
        + @"|\b(?:innenfor|innanfor|utenfor|utanfor)\s+(?:(?:hele|heile|den|denne)\s+)?|\bi\s+(?:hele|heile)\s+)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Om en klasse- eller generisk form er et ord for kommunen (ikke fylkeskommunen): da blir den geografiske bruken en områdetagg.</summary>
    public static bool ErKommuneform(string form) => form.Trim().ToLowerInvariant() is var f && (f.StartsWith("kommun", StringComparison.Ordinal));

    /// <summary>[Ny, juristrunde 2] Første del av et sammensatt ord med bindestrek («kommune- og fylkestilhørighet»).</summary>
    public const string SammensattOrd = "sammensatt_ord";
    /// <summary>[Ny, juristrunde 2] En klasse i en fremmed stat («de franske oversjøiske departementene»).</summary>
    public const string FremmedStat = "fremmed_stat";
    /// <summary>[Ny, juristrunde 2] «Norge» som staten, en avtalepart eller et rettssubjekt, ikke riket som område («avtale med Norge», «skal Norge
    /// yte», «Norges eller en EU-medlemsstats lovgivning»).</summary>
    public const string Statsbetydning = "statsbetydning";

    /// <summary>Et områdenavn etter «i» og et ord med stor forbokstav: del av et institusjonsnavn («Høgskolen i Finnmark»).</summary>
    public const string InstitusjonForan = "institusjon_foran";

    /// <summary>[Ny, juristrunde 2] Et områdenavn fulgt av en institusjon med liten forbokstav («Voss politistasjonsdistrikt», «Lyngen
    /// politistasjon»): del av et lengre navn.</summary>
    private const string InstitusjonEtter = @"^s?\s+(?:politi\p{L}*|tingrett\p{L}*|lagmannsrett\p{L}*|sjukehus\p{L}*|sykehus\p{L}*|lufthavn\p{L}*|"
        + @"fengsel\p{L}*|bispedømme\p{L}*|prosti\p{L}*|lensmann\p{L}*|namsfogd\p{L}*|havn\b|hamn\b|stasjon\p{L}*)";

    private static readonly Regex LovtittelForan = new(@"\blov(?:\s+(?:av\s+)?\d{1,2}\.\s*\p{L}+\s+\d{4}(?:\s+nr\.?\s*\d+)?)?\s+om\s[^.;:§()]*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Formene av «rett» som kan være både domstolen og en rettighet.</summary>
    private static readonly HashSet<string> Rettformer = new(StringComparer.OrdinalIgnoreCase) { "retten", "rettens", "retter", "rettene" };
    /// <summary>Ordet etter som gjør «retten» til en rettighet: «retten til», «retten etter», «retten på».</summary>
    private static readonly string[] RettighetEtter = ["til", "etter", "på", "over", "som"];
    /// <summary>Ordet foran som gjør «retten» til en rettighet: «har retten», «sin rett», «miste retten».</summary>
    private static readonly HashSet<string> RettighetForan = new(StringComparer.OrdinalIgnoreCase)
    {
        "har", "hadde", "ha", "få", "får", "fikk", "gi", "gir", "gis", "gitt", "miste", "mister", "mistet", "tape", "taper", "tapt", "bruke",
        "bruker", "utøve", "utøver", "sin", "sine", "sitt", "hans", "hennes", "deres", "dens", "dets", "denne", "slik", "første", "forkjøpsretten",
        "overdra", "overdras", "overdratt", "frafalle", "beholde", "beholder", "kreve",
    };

    /// <summary>
    /// Bøyningsformene til klassene, i liten bokstav. Bare formene som betyr klassen: ubestemt entall og flertall, og bestemt flertall, på bokmål og
    /// nynorsk. Bestemt entall («kommunen», «statsforvalteren», «departementet», «tingretten») er en generisk omtale av én aktør og hører til
    /// aktørlaget (<see cref="TaggLag.Generisk"/>). Lista er skrevet for hånd og gjelder bare klassene som står her; andre klasser søkes med
    /// termen slik den er registrert. Den utvides når en ny klasse trenger det.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> Boyningsformer = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["kommune"] = ["kommune", "kommuner", "kommunene", "kommunar", "kommunane"],
        ["fylkeskommune"] = ["fylkeskommune", "fylkeskommuner", "fylkeskommunene", "fylkeskommunar", "fylkeskommunane"],
        ["statsforvalter"] = ["statsforvalter", "statsforvaltere", "statsforvalterne", "statsforvaltar", "statsforvaltarar", "statsforvaltarane"],
        ["fylkesmann"] = ["fylkesmann", "fylkesmenn", "fylkesmennene"],
        ["departement"] = ["departement", "departementer", "departementene", "departementa"],
        ["helseforetak"] = ["helseforetak", "helseforetakene", "helseføretak", "helseføretaka"],
        ["regionalt helseforetak"] = ["regionalt helseforetak", "regionale helseforetak", "regionale helseforetakene", "regionalt helseføretak",
            "regionale helseføretak", "regionale helseføretaka"],
        ["tingrett"] = ["tingrett", "tingretter", "tingrettene", "tingrettar", "tingrettane"],
        ["lagmannsrett"] = ["lagmannsrett", "lagmannsretter", "lagmannsrettene", "lagmannsrettar", "lagmannsrettane"],
    };

    /// <summary>Ordene som gjør at en klasse- eller generisk form står i et kommunenavn («Oslo kommune», «Ullensvang herad»).</summary>
    private static readonly string[] Kommuneord = KommunaleNavneformer.Kommuneord;

    /// <summary>Ord med stor forbokstav i starten av en setning som ikke er et stedsnavn («Hver kommune», «Alle kommunar»).</summary>
    private static readonly HashSet<string> Bestemmerord = new(StringComparer.Ordinal)
    {
        "Hver", "Hvert", "Kvar", "Kvart", "En", "Ei", "Et", "Ein", "Eit", "Den", "Det", "De", "Dei", "Denne", "Dette", "Disse", "Desse", "Alle",
        "Andre", "Annen", "Anna", "Annan", "Enhver", "Ingen", "Noen", "Nokon", "Nokre", "Flere", "Fleire", "Begge", "Berørte", "Berørt",
        "Vedkommende", "Vedkomande", "Samme", "Same", "Slik", "Slike", "Hvilken", "Kva", "Hvilke", "Kor", "Når", "Om", "Dersom", "Hvis", "For",
        "I", "Til", "Fra", "Frå", "Av", "Med", "Ved", "Etter", "Mellom", "Hos", "Under", "Over", "Uten", "Utan", "Enkelte", "Øvrige", "Ny", "Nye",
        "Større", "Mindre", "Små", "Store", "Kongen", "Staten", "Ansvarlig", "Ansvarleg", "Sin", "Sitt", "Sine", "Si",
    };

    /// <summary>Variantene av en form: som skrevet, og (for generiske omtaler, klasser og roller) med liten og stor forbokstav, så både «kommunen»
    /// midt i en setning og «Kommunen» først i en setning treffer. Egennavn og områder søkes bare som skrevet.</summary>
    public static IEnumerable<string> Varianter(string form, string lag)
    {
        yield return form;
        if (lag is not (TaggLag.Generisk or TaggLag.Klasse or TaggLag.Rolle) || form.Length == 0) yield break;
        var liten = char.ToLowerInvariant(form[0]) + form[1..];
        var stor = char.ToUpperInvariant(form[0]) + form[1..];
        if (liten != form) yield return liten;
        if (stor != form) yield return stor;
    }

    /// <summary>Formene en klasse søkes med: bøyningsformene når klassen står i tabellen, ellers termen.</summary>
    public static IEnumerable<string> KlasseFormer(string term) =>
        Boyningsformer.TryGetValue(term.Trim(), out var f) ? f : [term.Trim()];

    /// <summary>
    /// Om treffet [start, slutt) skal stå over, og hvorfor. Null = tagg det.
    /// <list type="bullet">
    ///   <item><see cref="EgennavnForan"/>: en klasse- eller generisk form som er et kommuneord, rett etter et ord med stor forbokstav («Voss kommune»,
    ///     «Bergen kommunes»): et kommunenavn, ikke klassen. Først i en setning gjelder det ikke etter et bestemmerord («Hver kommune»).</item>
    ///   <item><see cref="StedsnavnEtter"/>: en generisk form eller klasse fulgt av «i» og et ord med stor forbokstav («Statsforvalteren i Vestland»):
    ///     et egennavn på én bestemt aktør.</item>
    ///   <item><see cref="EgennavnEtter"/>: et områdenavn fulgt av et ord med stor forbokstav («Norges Bank», «Oslo Børs»): del av et lengre navn.</item>
    /// </list>
    /// </summary>
    public static string? Vurder(string lag, string form, string tekst, int start, int slutt)
    {
        if (lag is TaggLag.Aktor or TaggLag.Generisk or TaggLag.Klasse or TaggLag.Rolle or TaggLag.Omrade
            && LovtittelForan.IsMatch(tekst[Math.Max(0, start - 160)..start]))
        {
            return Lovtittel;
        }
        if (Regex.IsMatch(tekst[slutt..Math.Min(tekst.Length, slutt + 3)], @"^-\s", RegexOptions.CultureInvariant))
        {
            return SammensattOrd;
        }
        if (lag == TaggLag.Omrade && form.Trim() == "Norge")
        {
            var foranN = tekst[Math.Max(0, start - 60)..start];
            var etterN = tekst[slutt..Math.Min(tekst.Length, slutt + 30)];
            if (Regex.IsMatch(foranN, @"\bavtal\p{L}*\s+(?:\p{L}+\s+){0,3}med\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                || Regex.IsMatch(foranN, @"\b(?:skal|kan|må|har|vil)\s+$", RegexOptions.CultureInvariant)
                || Regex.IsMatch(etterN, @"^s\s+(?:eller|og)\s+(?:en\s+|et\s+)?(?:annen\s+|annet\s+)?(?:EU|EØS|stat|land)", RegexOptions.CultureInvariant))
            {
                return Statsbetydning;
            }
        }
        if (lag == TaggLag.Omrade
            && Regex.IsMatch(tekst[slutt..Math.Min(tekst.Length, slutt + 40)], InstitusjonEtter, RegexOptions.CultureInvariant))
        {
            return EgennavnEtter;
        }
        if (lag == TaggLag.Omrade)
        {
            // «Høgskolen i Finnmark», «Kriminalasylet i Trondheim»: et ord med stor forbokstav, «i», så området. Først i en setning bare når ordet
            // er i bestemt form (en institusjon), ikke «Forskrifter i Norge».
            var fra = Math.Max(0, start - 60);
            var m = Regex.Match(tekst[fra..start], @"(\p{Lu}\p{Ll}+)\s+i\s+(?:\p{Lu}\p{Ll}+\s+og\s+)?$", RegexOptions.CultureInvariant);
            if (m.Success)
            {
                var ordStart = fra + m.Groups[1].Index;
                var setningsstart = ForrigeOrd(tekst, ordStart) is not { } f || f.Setningsstart;
                var bestemt = Regex.IsMatch(m.Groups[1].Value, "(?:en|et|a|ene)$", RegexOptions.CultureInvariant);
                if (!setningsstart || bestemt) return InstitusjonForan;
            }
        }
        if (lag is TaggLag.Generisk or TaggLag.Klasse && Rettformer.Contains(form.Trim()))
        {
            var neste = Regex.Match(tekst[slutt..Math.Min(tekst.Length, slutt + 20)], @"^\s+(\p{L}+)", RegexOptions.CultureInvariant);
            if (neste.Success && RettighetEtter.Contains(neste.Groups[1].Value.ToLowerInvariant())) return Rettighet;
            if (ForrigeOrd(tekst, start) is { } f && RettighetForan.Contains(f.Ord)) return Rettighet;
        }
        if (lag is TaggLag.Generisk or TaggLag.Klasse
            && Regex.IsMatch(tekst[Math.Max(0, start - 40)..start], @"\b(?!norske\b)\p{Ll}+ske\s+$", RegexOptions.CultureInvariant))
        {
            return FremmedStat;
        }
        if (lag is TaggLag.Generisk or TaggLag.Klasse or TaggLag.Rolle)
        {
            var sisteOrd = form.Trim().Split(' ')[^1].ToLowerInvariant();
            var erKommuneord = Kommuneord.Any(k => sisteOrd.StartsWith(k, StringComparison.Ordinal));
            if (erKommuneord && ForrigeOrd(tekst, start) is { } forrige && forrige.Ord.Length > 0 && char.IsUpper(forrige.Ord[0])
                && !(forrige.Setningsstart && Bestemmerord.Contains(forrige.Ord)))
            {
                return EgennavnForan;
            }
            if (erKommuneord)
            {
                var foran = tekst[Math.Max(0, start - 60)..start];
                var etter = tekst[slutt..Math.Min(tekst.Length, slutt + 40)];
                // «saker som reises av kommunene Asker, …»: kommunene handler. Ikke «består av kommunene …».
                var avAktor = Regex.IsMatch(foran, @"\bav\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                    && !Regex.IsMatch(foran, @"\b(?:består|bestående|beståande|sammensatt|utgjort)\s+av\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
                var uttrykk = Regex.IsMatch(etter, @"^s?\s+hånd\b", RegexOptions.CultureInvariant);
                if (!uttrykk && (!avAktor && Regex.IsMatch(etter, @"^s?\s+\p{Lu}\p{Ll}", RegexOptions.CultureInvariant)
                    || (Regex.IsMatch(foran, @"\bfølgende\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) && Regex.IsMatch(etter, @"^\s*:"))
                    || Regex.IsMatch(foran, @"\bper\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                    || GeografiskForan.IsMatch(foran) || Regex.IsMatch(etter, @"^s\s+(?:område|grense|grenser|territorium|areal|areala|arealer)\b",
                        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                    || (Regex.IsMatch(foran, @"\bi\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                        && Regex.IsMatch(etter, @"^\s+(?:der|hvor|kor)\b", RegexOptions.CultureInvariant))
                    || Regex.IsMatch(foran, @"\bdel(?:er)?\s+av\s+(?:\p{L}+\s+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                    || (Regex.IsMatch(foran, @"\bi\s+de[n]?\s+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
                        && Regex.IsMatch(etter, @"^\s+(?:der|hvor|som)\b", RegexOptions.CultureInvariant))))
                {
                    return Omradebetydning;
                }
            }
            if (Regex.IsMatch(tekst[slutt..Math.Min(tekst.Length, slutt + 40)], @"^s?\s+i\s+\p{Lu}", RegexOptions.CultureInvariant))
            {
                return StedsnavnEtter;
            }
        }
        if (lag == TaggLag.Omrade && Regex.IsMatch(tekst[slutt..Math.Min(tekst.Length, slutt + 40)], @"^s?\s+\p{Lu}", RegexOptions.CultureInvariant))
        {
            return EgennavnEtter;
        }
        return null;
    }

    /// <summary>Ordet rett foran <paramref name="start"/>, og om det står først i en setning (tekststart, eller etter punktum, kolon, semikolon
    /// eller et nummer i parentes).</summary>
    internal static (string Ord, bool Setningsstart)? ForrigeOrd(string tekst, int start)
    {
        var i = start - 1;
        while (i >= 0 && char.IsWhiteSpace(tekst[i])) i--;
        if (i < 0 || !char.IsLetter(tekst[i])) return null;
        var slutt = i + 1;
        while (i >= 0 && char.IsLetterOrDigit(tekst[i])) i--;
        var ord = tekst[(i + 1)..slutt];
        var j = i;
        while (j >= 0 && char.IsWhiteSpace(tekst[j])) j--;
        var setningsstart = j < 0 || tekst[j] is '.' or ':' or ';' or ')' or '!' or '?' or '«' or '"' or '–' or '-';
        return (ord, setningsstart);
    }

    /// <summary>Ett regulært uttrykk over formene: hele ord (ingen bokstav, siffer eller bindestrek rett foran, samme ordgrense som
    /// <see cref="AktoridentitetTjeneste.HeleOrd"/>), lengste form først, valgfri genitiv-s. Gruppen <c>form</c> er spennet som tagges.</summary>
    public static Regex? Monster(IEnumerable<string> former, bool ignorerKasus = false)
    {
        var liste = former.Where(f => f.Length >= Navneformsok.MinLengde).Distinct(StringComparer.Ordinal)
            .OrderByDescending(f => f.Length).ThenBy(f => f, StringComparer.Ordinal).ToList();
        if (liste.Count == 0) return null;
        var alternativer = string.Join("|", liste.Select(f => Regex.Escape(f).Replace(@"\ ", @"\s+")));
        return new Regex($@"(?<![\p{{L}}\p{{N}}-])(?<form>{alternativer})s?(?![\p{{L}}\p{{N}}])",
            RegexOptions.CultureInvariant | RegexOptions.Compiled | (ignorerKasus ? RegexOptions.IgnoreCase : RegexOptions.None));
    }

    /// <summary>Normalisert nøkkel for en form (mellomrom slått sammen).</summary>
    /// <summary>Termen i en begrepsforekomst uten anførselstegn og mellomrom rundt: «planter» blir planter. 520 forekomster har tegnene med.</summary>
    public static string RensTerm(string? term) => (term ?? "").Trim().Trim('«', '»', '"', '“', '”', '\'').Trim();

    private static readonly char[] Anforsel = ['«', '»', '"', '“', '”', '\''];

    /// <summary>Termen slik et nytt begrep får den: originalen uten anførselstegn, med liten forbokstav når første ord bare har stor forbokstav (et
    /// ord først i en definisjonsliste, «Parkering»). Resten beholdes som skrevet («på Krim», «METAR», «N-ARC»).</summary>
    public static string Visningsterm(string? original, string? normalisert)
    {
        var t = RensTerm(string.IsNullOrWhiteSpace(original) ? normalisert : original);
        return t.Length >= 2 && char.IsUpper(t[0]) && char.IsLower(t[1]) ? char.ToLowerInvariant(t[0]) + t[1..] : t;
    }

    /// <summary>Spennet [start, slutt) uten anførselstegn i endene. Et spenn utenfor teksten returneres uendret.</summary>
    public static (int Start, int Slutt) UtenAnforsel(string tekst, int start, int slutt)
    {
        if (start < 0 || slutt > tekst.Length || start >= slutt) return (start, slutt);
        while (start < slutt && Array.IndexOf(Anforsel, tekst[start]) >= 0) start++;
        while (slutt > start && Array.IndexOf(Anforsel, tekst[slutt - 1]) >= 0) slutt--;
        return (start, slutt);
    }

    public static string Nokkel(string form) => Regex.Replace(form.Trim(), @"\s+", " ");
}

/// <summary>Tallene for ett lag.</summary>
public sealed record TaggLagTall(int Treff, int Nye, int Fantes, int Kolliderer, int Flertydig, int Sperret, int UtenEier)
{
    public static TaggLagTall operator +(TaggLagTall a, TaggLagTall b) => new(a.Treff + b.Treff, a.Nye + b.Nye, a.Fantes + b.Fantes,
        a.Kolliderer + b.Kolliderer, a.Flertydig + b.Flertydig, a.Sperret + b.Sperret, a.UtenEier + b.UtenEier);
    public static readonly TaggLagTall Null = new(0, 0, 0, 0, 0, 0, 0);
}

/// <summary>Tallene for begrepsforekomstene.</summary>
/// <param name="KnyttetRegister">Knyttet til et begrep som alt er i registeret (samme term, definert i samme rettskilde).</param>
/// <param name="KnyttetNodebegrep">Definisjonen står på et spenn som alt er tagget som klasse, rolle eller område: forekomsten knyttes dit.</param>
/// <param name="SpennOpptatt">Definisjonen står på et spenn som alt er tagget med noe annet, oftest et aktørnavn: ingen nytt begrep.</param>
/// <param name="NyeBegreper">Nye begreper, maskinelt foreslått.</param>
/// <param name="Foreldet">Teksten i forekomstens spenn er endret siden sveipet.</param>
public sealed record ForekomstTall(int Forekomster, int KnyttetRegister, int KnyttetNodebegrep, int SpennOpptatt, int NyeBegreper,
    int GjenbruktForslag, int Fantes, int Foreldet, int UtenEier);

/// <summary>Antall nye tagger for én referanse i ett lag.</summary>
public sealed record TaggFormTall(string Referanse, int Antall);

/// <summary>Én tagg i utvalget til presisjonsmålingen: det juristen trenger for å vurdere den.</summary>
public sealed record TaggUtvalgRad(string Kort, string Lag, string Rettskilde, string? Eli, string Eid, string Sitat, string Kontekst,
    string Referanse, string Referansetype, string? Definisjon, string? Utfall);

public sealed record TaggingRapport(bool Skrevet, int Kilder, int Noder, int KilderUtenEier, IReadOnlyDictionary<string, TaggLagTall> PerLag,
    IReadOnlyDictionary<string, int> SperretPerGrunn, ForekomstTall Forekomster, int NyeTagger, IReadOnlyList<TaggUtvalgRad> Utvalg,
    IReadOnlyList<string> FlertydigeFormer)
{
    /// <summary>De vanligste referansene per lag i de nye taggene (de 40 største), så utrullingen kan sjekkes før den skrives.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<TaggFormTall>> ToppReferanser { get; init; } = new Dictionary<string, IReadOnlyList<TaggFormTall>>();

    public string Bruk { get; init; } = TaggingAlleLagTjeneste.Bruk;
}

/// <summary>
/// [Ny, oppdraget 2026-12-18 «tagg alt», docs/39] Tagger alt som skal tagges i de gjeldende, primære lovene og forskriftene: aktørene med egennavn,
/// de generiske omtalene, klassene, rollene og områdene, og ordene som er definert i en begrepsforekomst. Ingen KI-kall: alt er mønster mot registeret.
/// <para>
/// <b>Rekkefølgen</b> (<see cref="TaggLag"/>): et spenn tagges én gang. Tagger som alt finnes (alle eiere, alle lag), holder av sine spenn.
/// </para>
/// <para>
/// <b>Eier og synlighet.</b> Taggen eies av rettskildens ansvarlige departement (samme regel som <see cref="AktoridentitetTjeneste"/>). Uten et
/// departement i katalogen tagges ikke kilden (telt som «uten eier»). Taggene har kilde <c>monster</c> eller <c>forekomst</c> og vises for alle
/// (<see cref="TekstTaggTjeneste.ListerForAsync"/>).
/// </para>
/// <para>
/// <b>Begrepsforekomstene</b> (status Venter) blir tagger: knyttet til et begrep i registeret når det finnes (samme term, definert i samme
/// rettskilde), ellers et nytt begrep med godkjenning <c>maskinelt_foreslatt</c> og oppdagelseskilde <c>forekomst:&lt;mønster&gt;</c>. Forekomsten
/// står fortsatt som Venter i begrepskandidatkøen, nå med begrepet satt; godkjenning der godkjenner forslaget (<see cref="BegrepsforekomstTjeneste"/>).
/// Bruken av ordet tagges bare i samme rettskilde, som ved godkjenning før.
/// </para>
/// <para>
/// <b>Tørrkjøring</b> er standard. Planen regnes ut først og skrives bare med <c>skriv</c>, så tallene er de samme. En ny kjøring skriver ingenting
/// nytt (taggene holder av spennene, og forekomstene har begrepet).
/// </para>
/// </summary>
public sealed class TaggingAlleLagTjeneste(RegelIdeDbContext db, VirksomhetOppslagTjeneste virksomhetOppslag)
{
    public const string Bruk = "Taggingen av alle lag (oppdraget 2026-12-18, docs/39): aktører med egennavn, generiske omtaler, klasser, roller, områder "
        + "og begrepsforekomster i gjeldende, primære lover og forskrifter. Mønster mot registeret, ingen KI-kall. Tørrkjøring er standard.";

    /// <summary>Prefikset på oppdagelseskilden til begrepene taggingen foreslår.</summary>
    public const string ForekomstKildePrefiks = "forekomst:";

    /// <summary>[Ny, Johanns avgjørelse 2026-12-23] Området en geografisk «kommunen» peker på: kommunens område, uten å si hvilken kommune. Hvilken
    /// kommune det er, avgjøres av sammenhengen, som for den generiske omtalen «kommunen». Begrepet lages av taggingen og kjennes igjen på
    /// oppdagelseskilden.</summary>
    public const string KommuneomradeTerm = "kommunens område";
    public const string KommuneomradeKilde = "monster:tagging-omrade-kommune";

    private async Task<Guid> OpprettKommuneomradeAsync(string bruker, CancellationToken ct)
    {
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            VirksomhetId = null,
            Term = KommuneomradeTerm,
            Definisjon = "Området til kommunen leddet handler om (geografisk bruk av «kommunen», for eksempel «bosatt i kommunen»). Hvilken kommune, "
                         + "avgjøres av sammenhengen. Medlemmene er områdene med områdetype kommune i områderegisteret.",
            GjelderFor = [],
            Begrepstype = "faktabegrep",
            Begrepskategori = "omrade",
            Omradetype = "kommune",
            Status = "utkast",
            Begrunnelse = "Johanns avgjørelse 2026-12-23: geografisk bruk av «kommunen» tagges som område, ikke som klassen «kommune». Laget av "
                          + "taggingen av alle lag (docs/39).",
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = KommuneomradeKilde,
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        return b.Id;
    }
    internal const int Kontekstlengde = 30; // [ENDRET 2026-12-24] internal: BegrepHaleparentesRettingTjeneste regner konteksten på samme måte

    private sealed record Plan(string Lag, Guid RettskildeId, string Eid, int Start, int Slutt, string Sitat, string Kind, Guid RefId, string Kilde,
        string KildeDetalj, string Tekst, string Referanse, string Referansetype, string? Definisjon = null, string? Utfall = null);

    private sealed record Reservert(int Start, int Slutt, Guid? RefId, string? Kategori);

    /// <param name="rettskildeIder">Bare disse kildene (tester, eller én lov om gangen). NULL = hele korpuset.</param>
    public async Task<TaggingRapport> KjorAsync(bool skriv, string bruker, int utvalgPerLag = 0, int fro = 572, CancellationToken ct = default,
        IReadOnlyCollection<Guid>? rettskildeIder = null)
    {
        // ---------- Registeret: formene per lag ----------
        var begreper = await db.Begreper.AsNoTracking()
            .Where(b => b.Entitetsstatus == "gjeldende" && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist))
            .Select(b => new { b.Id, b.Term, b.Begrepskategori, b.Navneformgrunn, b.VirksomhetReferanseId, b.LovkildeId, b.LovreferanseEid,
                b.Omradetype, b.OppdagelsesKilde })
            .ToListAsync(ct);
        var virksomheter = await db.Virksomheter.AsNoTracking()
            .Select(v => new { v.Id, v.Navn, v.Forvaltningsniva, v.Godkjenning }).ToDictionaryAsync(v => v.Id, ct);
        var visningsnavn = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);

        // Termene som en prosess per forekomst eier («regjeringen», «statsråd», #486): de tagges ikke her i noe lag.
        var forekomstTermer = (await db.NavneformBindinger.AsNoTracking().Where(b => b.TekstTaggId != null && b.Entitetsstatus == "gjeldende")
                .Join(db.Begreper, b => b.NavneformId, nf => nf.Id, (b, nf) => nf.Term).Distinct().ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var former = new List<Taggform>();
        var refTekst = new Dictionary<Guid, (string Tekst, string Type)>();
        foreach (var b in begreper)
        {
            if (forekomstTermer.Contains(b.Term.Trim())) continue;
            switch (b.Begrepskategori)
            {
                case "virksomhet" when b.Navneformgrunn == "generisk":
                    foreach (var v in TaggingRegler.Varianter(b.Term.Trim(), TaggLag.Generisk)) former.Add(new(v, TaggLag.Generisk, b.Id));
                    refTekst[b.Id] = ($"«{b.Term}» (generisk omtale)", "generisk");
                    break;
                case "virksomhet" when b.VirksomhetReferanseId is { } vid && virksomheter.TryGetValue(vid, out var v):
                    if (v.Godkjenning == Strukturkanter.Avvist) break;
                    var term = b.Term.Trim();
                    // Egennavn: stor forbokstav. Kommuner og fylkeskommuner bare med egennavnet («Oslo kommune»), som i docs/37 §13.1: «Bergen»
                    // treffer domstoler, politidistrikter og steder.
                    if (term.Length == 0 || !char.IsUpper(term[0])) break;
                    if (v.Forvaltningsniva is "kommune" or "fylkeskommune" && !KommunaleNavneformer.ErEgennavn(term)) break;
                    former.Add(new(term, TaggLag.Aktor, b.Id));
                    refTekst[b.Id] = (visningsnavn.GetValueOrDefault(vid) ?? v.Navn, "aktor");
                    break;
                case "klasse":
                    foreach (var f in TaggingRegler.KlasseFormer(b.Term))
                    foreach (var vf in TaggingRegler.Varianter(f, TaggLag.Klasse))
                        former.Add(new(vf, TaggLag.Klasse, b.Id, b.LovkildeId));
                    refTekst[b.Id] = (b.Term, "klasse");
                    break;
                case "rolle":
                    foreach (var vf in TaggingRegler.Varianter(b.Term.Trim(), TaggLag.Rolle)) former.Add(new(vf, TaggLag.Rolle, b.Id, b.LovkildeId));
                    refTekst[b.Id] = (b.Term, "rolle");
                    break;
                case "omrade" when b.OppdagelsesKilde == KommuneomradeKilde:
                    refTekst[b.Id] = (b.Term, "område (kommune, geografisk)");
                    break;
                case "omrade":
                    // Et område søkes som skrevet. Små bokstaver først («lagsogn Agder», «forvaltningsområdet for samiske språk») er greit; et ord på
                    // to bokstaver er for kort (Navneformsok.MinLengde).
                    former.Add(new(b.Term.Trim(), TaggLag.Omrade, b.Id));
                    refTekst[b.Id] = (b.Term, b.Omradetype is null ? "område" : $"område ({b.Omradetype})");
                    break;
            }
        }
        // Samme form på flere referenter (to kommuner som heter Våler, samme kortform på to aktører) er flertydig: spennet holdes av, men tagges ikke.
        var perForm = former.GroupBy(f => (f.Lag, Form: TaggingRegler.Nokkel(f.Form)))
            .ToDictionary(g => g.Key, g => g.DistinctBy(f => (f.RefId, f.KunIRettskilde)).ToList());
        var flertydige = perForm.Where(p => p.Value.Where(f => f.KunIRettskilde is null).Select(f => f.RefId).Distinct().Count() > 1)
            .Select(p => $"{p.Key.Lag}: {p.Key.Form}").OrderBy(s => s, StringComparer.Ordinal).ToList();
        var globaleMonstre = new[] { TaggLag.Aktor, TaggLag.Generisk, TaggLag.Klasse, TaggLag.Rolle, TaggLag.Omrade }
            .ToDictionary(l => l, l => TaggingRegler.Monster(former.Where(f => f.Lag == l && f.KunIRettskilde is null).Select(f => f.Form)));
        var lokaleFormer = former.Where(f => f.KunIRettskilde is not null).GroupBy(f => f.KunIRettskilde!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Faktabegrepene i registeret, til å knytte en forekomst (samme term, definert i samme rettskilde).
        var faktabegreper = begreper.Where(b => b.Begrepskategori == null).ToList();
        var kategoriPerBegrep = begreper.ToDictionary(b => b.Id, b => b.Begrepskategori);
        var navneformgrunnPerBegrep = begreper.ToDictionary(b => b.Id, b => b.Navneformgrunn);

        // ---------- Korpuset ----------
        var kilder = await db.Rettskilder.AsNoTracking()
            .Where(r => (r.Kildetype == "Lov" || r.Kildetype == "Forskrift") && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende"
                        && r.RentEndringsvedtak != true && (rettskildeIder == null || rettskildeIder.Contains(r.Id)))
            .Select(r => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel, r.Eli, r.Kildetype, r.AnsvarligDepartement })
            .OrderBy(r => r.Kildetype == "Lov" ? 0 : 1).ThenBy(r => r.Eli)
            .ToListAsync(ct);

        var perLag = TaggLag.Alle.ToDictionary(l => l, _ => TaggLagTall.Null);
        // [Ny, Johanns avgjørelse 2026-12-23] Området en geografisk «kommunen» peker på. Lages første gang det skrives; i en tørrkjøring står en
        // midlertidig id.
        var kommuneomradeId = begreper.FirstOrDefault(b => b.OppdagelsesKilde == KommuneomradeKilde)?.Id
                              ?? (skriv ? await OpprettKommuneomradeAsync(bruker, ct) : Guid.NewGuid());
        refTekst[kommuneomradeId] = (KommuneomradeTerm, "område (kommune, geografisk)");
        var sperretPerGrunn = new Dictionary<string, int>(StringComparer.Ordinal);
        var ft = new ForekomstTall(0, 0, 0, 0, 0, 0, 0, 0, 0);
        var alleplaner = new List<Plan>();
        var noderTotalt = 0;
        var kilderUtenEier = 0;
        var eierCache = new Dictionary<string, Guid?>(StringComparer.Ordinal);

        foreach (var kilde in kilder)
        {
            ct.ThrowIfCancellationRequested();
            var noder = await db.RettskildeNoder.AsNoTracking()
                .Where(n => n.RettskildeId == kilde.Id && n.Entitetsstatus == "gjeldende" && !n.Opphevet && !n.ErMerknad && n.Tekst != null)
                .OrderBy(n => n.Sorteringsrekkefolge)
                .Select(n => new { n.Id, n.Eid, Tekst = n.Tekst! }).ToListAsync(ct);
            noderTotalt += noder.Count;
            if (noder.Count == 0) continue;

            Guid? eier = null;
            foreach (var d in kilde.AnsvarligDepartement ?? [])
            {
                if (!eierCache.TryGetValue(d, out var e)) eierCache[d] = e = await virksomhetOppslag.FinnVirksomhetIdForNavnAsync(d);
                if (e is not null) { eier = e; break; }
            }

            var eksisterende = await db.TekstTagger.AsNoTracking()
                .Where(t => t.RettskildeId == kilde.Id && t.Entitetsstatus == "gjeldende")
                .Select(t => new { t.NodeEid, t.StartOffset, t.EndOffset, t.RefId }).ToListAsync(ct);
            var reservert = eksisterende.GroupBy(t => t.NodeEid, StringComparer.Ordinal).ToDictionary(g => g.Key,
                g => g.Select(t => new Reservert(t.StartOffset, t.EndOffset, t.RefId,
                    t.RefId is { } r ? kategoriPerBegrep.GetValueOrDefault(r) : null)).ToList(), StringComparer.Ordinal);
            List<Reservert> Res(string eid) => reservert.TryGetValue(eid, out var l) ? l : reservert[eid] = [];

            // Ordsperren («staten», «statsråd»): konvensjonsteksten slås opp bare når en form med sperre står i kilden.
            HashSet<Guid>? konvensjon = null;
            async Task<bool> IKonvensjon(Guid nodeId)
            {
                konvensjon ??= await Ordsperrer.KonvensjonsnoderAsync(db, noder.Select(n => n.Id).ToList(), ct);
                return konvensjon.Contains(nodeId);
            }

            var lokale = lokaleFormer.TryGetValue(kilde.Id, out var lf) ? lf : null;
            var planer = new List<Plan>();
            var kildeUtenEier = false;

            // ---------- Mønsterlagene ----------
            foreach (var lag in new[] { TaggLag.Aktor, TaggLag.Generisk, TaggLag.Klasse, TaggLag.Rolle, TaggLag.Omrade })
            {
                var monstre = new List<Regex>();
                if (globaleMonstre[lag] is { } g) monstre.Add(g);
                if (lokale?.Where(f => f.Lag == lag).Select(f => f.Form).ToList() is { Count: > 0 } lfl && TaggingRegler.Monster(lfl) is { } lm)
                {
                    monstre.Add(lm);
                }
                if (monstre.Count == 0) continue;
                foreach (var node in noder)
                foreach (var monster in monstre)
                foreach (Match m in monster.Matches(node.Tekst))
                {
                    var grp = m.Groups["form"];
                    var (start, slutt) = (grp.Index, grp.Index + grp.Length);
                    var form = TaggingRegler.Nokkel(grp.Value);
                    var kandidater = (perForm.GetValueOrDefault((lag, form)) ?? [])
                        .Where(f => f.KunIRettskilde is null || f.KunIRettskilde == kilde.Id).ToList();
                    // Et lovspesifikt begrep går foran et globalt med samme form i sin egen lov.
                    if (kandidater.Any(f => f.KunIRettskilde == kilde.Id)) kandidater = kandidater.Where(f => f.KunIRettskilde == kilde.Id).ToList();
                    if (kandidater.Count == 0) continue;
                    var tall = TaggLagTall.Null with { Treff = 1 };
                    var res = Res(node.Eid);
                    if (res.FirstOrDefault(r => start < r.Slutt && r.Start < slutt) is { } over)
                    {
                        var sammeSpenn = over.Start == start && over.Slutt == slutt;
                        if (sammeSpenn && over.RefId == kommuneomradeId)
                        {
                            perLag[TaggLag.OmradeKommune] += tall with { Fantes = 1 };
                            continue;
                        }
                        tall = sammeSpenn && kandidater.Any(k => k.RefId == over.RefId) ? tall with { Fantes = 1 } : tall with { Kolliderer = 1 };
                        perLag[lag] += tall;
                        continue;
                    }
                    if (kandidater.Select(k => k.RefId).Distinct().Count() > 1)
                    {
                        res.Add(new(start, slutt, null, null));
                        perLag[lag] += tall with { Flertydig = 1 };
                        continue;
                    }
                    var valgt = kandidater[0];
                    var grunn = TaggingRegler.Vurder(lag, grp.Value, node.Tekst, start, slutt);
                    if (grunn is null && Ordsperrer.HarSperre(grp.Value))
                    {
                        grunn = Ordsperrer.Vurder(grp.Value, node.Tekst, start, slutt, await IKonvensjon(node.Id));
                    }
                    if (grunn == TaggingRegler.Omradebetydning && lag is TaggLag.Generisk or TaggLag.Klasse && TaggingRegler.ErKommuneform(grp.Value))
                    {
                        // Geografisk bruk av «kommunen»: tagges som området, ikke som klassen eller aktøren.
                        res.Add(new(start, slutt, kommuneomradeId, "omrade"));
                        var ok = TaggLagTall.Null with { Treff = 1 };
                        if (eier is null)
                        {
                            kildeUtenEier = true;
                            perLag[TaggLag.OmradeKommune] += ok with { UtenEier = 1 };
                            continue;
                        }
                        planer.Add(new Plan(TaggLag.OmradeKommune, kilde.Id, node.Eid, start, slutt, grp.Value, "begrep", kommuneomradeId,
                            TaggKilder.Monster, TaggLag.Kildedetalj(TaggLag.OmradeKommune), node.Tekst, KommuneomradeTerm, "område (kommune, geografisk)"));
                        perLag[TaggLag.OmradeKommune] += ok with { Nye = 1 };
                        continue;
                    }
                    if (grunn is not null)
                    {
                        res.Add(new(start, slutt, null, null));
                        sperretPerGrunn[grunn] = sperretPerGrunn.GetValueOrDefault(grunn) + 1;
                        perLag[lag] += tall with { Sperret = 1 };
                        continue;
                    }
                    res.Add(new(start, slutt, valgt.RefId, kategoriPerBegrep.GetValueOrDefault(valgt.RefId)));
                    if (eier is null)
                    {
                        kildeUtenEier = true;
                        perLag[lag] += tall with { UtenEier = 1 };
                        continue;
                    }
                    var (rt, rtype) = refTekst.GetValueOrDefault(valgt.RefId, (form, lag));
                    planer.Add(new Plan(lag, kilde.Id, node.Eid, start, slutt, grp.Value,
                        lag is TaggLag.Aktor or TaggLag.Generisk ? "virksomhet" : "begrep", valgt.RefId, TaggKilder.Monster,
                        TaggLag.Kildedetalj(lag), node.Tekst, rt, rtype));
                    perLag[lag] += tall with { Nye = 1 };
                }
            }

            // ---------- Begrepsforekomstene ----------
            var forekomster = await db.Begrepsforekomster.AsNoTracking()
                .Where(f => f.RettskildeId == kilde.Id && f.Status == "Venter")
                .OrderBy(f => f.NodeEid).ThenBy(f => f.StartOffset).ToListAsync(ct);
            var nodePerEid = noder.ToDictionary(n => n.Eid, StringComparer.Ordinal);
            var nyePerTerm = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
            var nyeBegreper = new List<BegrepEntitet>();
            var forekomstKobling = new Dictionary<Guid, Guid>();
            foreach (var f in forekomster)
            {
                ft = ft with { Forekomster = ft.Forekomster + 1 };
                if (!nodePerEid.TryGetValue(f.NodeEid, out var node) || f.StartOffset < 0 || f.EndOffset > node.Tekst.Length
                    || f.EndOffset <= f.StartOffset || node.Tekst[f.StartOffset..f.EndOffset] != f.BegrepOriginal)
                {
                    ft = ft with { Foreldet = ft.Foreldet + 1 };
                    continue;
                }
                var res = Res(f.NodeEid);
                var over = res.FirstOrDefault(r => f.StartOffset < r.Slutt && r.Start < f.EndOffset && r.RefId is not null);
                // En ny kjøring: definisjonen er alt tagget mot forekomstens begrep. Bruken sjekkes likevel (den gir «finnes»).
                if (over is not null && f.BegrepId is { } alt && over.RefId == alt)
                {
                    forekomstKobling[f.Id] = alt;
                    ft = ft with { Fantes = ft.Fantes + 1 };
                    perLag[TaggLag.ForekomstDefinisjon] += TaggLagTall.Null with { Treff = 1, Fantes = 1 };
                    continue;
                }
                if (over is not null && Nodetyper.HarGruppefunksjon(over.Kategori))
                {
                    forekomstKobling[f.Id] = over.RefId!.Value;
                    ft = ft with { KnyttetNodebegrep = ft.KnyttetNodebegrep + 1 };
                    perLag[TaggLag.ForekomstDefinisjon] += TaggLagTall.Null with { Treff = 1, Fantes = 1 };
                    continue;
                }
                if (over is not null)
                {
                    ft = ft with { SpennOpptatt = ft.SpennOpptatt + 1 };
                    perLag[TaggLag.ForekomstDefinisjon] += TaggLagTall.Null with { Treff = 1, Kolliderer = 1 };
                    continue;
                }
                if (eier is null)
                {
                    kildeUtenEier = true;
                    ft = ft with { UtenEier = ft.UtenEier + 1 };
                    perLag[TaggLag.ForekomstDefinisjon] += TaggLagTall.Null with { Treff = 1, UtenEier = 1 };
                    continue;
                }

                Guid begrepId;
                string utfall;
                if (f.BegrepId is { } fb)
                {
                    begrepId = fb;
                    utfall = "forslag_finnes";
                    ft = ft with { GjenbruktForslag = ft.GjenbruktForslag + 1 };
                }
                else if (faktabegreper.FirstOrDefault(b => string.Equals(b.Term.Trim(), TaggingRegler.RensTerm(f.Begrep), StringComparison.OrdinalIgnoreCase)
                             && (b.LovkildeId == kilde.Id || (kilde.Eli != null && b.LovreferanseEid != null
                                 && b.LovreferanseEid.StartsWith(kilde.Eli + "/", StringComparison.Ordinal)))) is { } reg)
                {
                    begrepId = reg.Id;
                    utfall = "register";
                    ft = ft with { KnyttetRegister = ft.KnyttetRegister + 1 };
                }
                else if (nyePerTerm.TryGetValue(TaggingRegler.RensTerm(f.Begrep), out var ny))
                {
                    begrepId = ny;
                    utfall = "ny_samme_term";
                }
                else
                {
                    var b = new BegrepEntitet
                    {
                        Id = Guid.NewGuid(),
                        VirksomhetId = eier,
                        Term = TaggingRegler.Visningsterm(f.BegrepOriginal, f.Begrep),
                        Definisjon = f.Definisjon,
                        LovkildeId = kilde.Id,
                        LovreferanseEid = f.NodeEid,
                        GjelderFor = [],
                        Begrepstype = "faktabegrep",
                        Status = "utkast",
                        Kunnskapsstatus = Strukturkanter.Tekstfunn,
                        Begrunnelse = $"Definert i {kilde.Tittel} ({f.MonsterId}, konfidens {f.Konfidens}). Foreslått av taggingen av alle lag; ikke "
                                      + "vurdert av et menneske.",
                        Godkjenning = Strukturkanter.MaskineltForeslatt,
                        OppdagelsesKilde = ForekomstKildePrefiks + f.MonsterId,
                        OpprettetAv = bruker,
                        OpprettetTidspunkt = DateTimeOffset.UtcNow,
                    };
                    if (string.IsNullOrWhiteSpace(b.Definisjon))
                    {
                        ft = ft with { Foreldet = ft.Foreldet + 1 };
                        continue;
                    }
                    nyeBegreper.Add(b);
                    nyePerTerm[b.Term] = b.Id;
                    refTekst[b.Id] = (b.Term, "begrep (nytt forslag)");
                    begrepId = b.Id;
                    utfall = "nytt";
                    ft = ft with { NyeBegreper = ft.NyeBegreper + 1 };
                }
                forekomstKobling[f.Id] = begrepId;
                // Spennet uten anførselstegn rundt: «krav» tagges som krav.
                var (ds, de) = TaggingRegler.UtenAnforsel(node.Tekst, f.StartOffset, f.EndOffset);
                res.Add(new(f.StartOffset, f.EndOffset, begrepId, null));
                var (bt, btype) = refTekst.GetValueOrDefault(begrepId, (TaggingRegler.RensTerm(f.Begrep), "begrep"));
                planer.Add(new Plan(TaggLag.ForekomstDefinisjon, kilde.Id, f.NodeEid, ds, de, node.Tekst[ds..de], "begrep",
                    begrepId, TaggKilder.Forekomst, $"forekomst:{f.Id}", node.Tekst, bt, btype, f.Definisjon, utfall));
                perLag[TaggLag.ForekomstDefinisjon] += TaggLagTall.Null with { Treff = 1, Nye = 1 };
            }

            // Bruken av de definerte ordene i samme rettskilde (lengste term først, så «offentlig organ» går foran «organ»).
            var definert = forekomster.Where(f => forekomstKobling.ContainsKey(f.Id) && TaggingRegler.RensTerm(f.Begrep).Length >= Navneformsok.MinLengde)
                .GroupBy(f => TaggingRegler.RensTerm(f.Begrep), StringComparer.OrdinalIgnoreCase)
                .Select(g => (Term: g.Key, Forekomst: g.First(), BegrepId: forekomstKobling[g.First().Id]))
                .OrderByDescending(x => x.Term.Length).ToList();
            foreach (var (term, forekomst, begrepId) in definert)
            {
                var monster = AktoridentitetTjeneste.HeleOrd(term, RegexOptions.IgnoreCase);
                var (bt, btype) = refTekst.GetValueOrDefault(begrepId, (term, "begrep"));
                foreach (var node in noder)
                foreach (Match m in monster.Matches(node.Tekst))
                {
                    var (start, slutt) = (m.Index, m.Index + m.Length);
                    var tall = TaggLagTall.Null with { Treff = 1 };
                    var res = Res(node.Eid);
                    if (res.FirstOrDefault(r => start < r.Slutt && r.Start < slutt) is { } over)
                    {
                        perLag[TaggLag.ForekomstBruk] += over.Start == start && over.Slutt == slutt && over.RefId == begrepId
                            ? tall with { Fantes = 1 } : tall with { Kolliderer = 1 };
                        continue;
                    }
                    if (Ordsperrer.HarSperre(term) && Ordsperrer.Vurder(term, node.Tekst, start, slutt, await IKonvensjon(node.Id)) is { } g)
                    {
                        res.Add(new(start, slutt, null, null));
                        sperretPerGrunn[g] = sperretPerGrunn.GetValueOrDefault(g) + 1;
                        perLag[TaggLag.ForekomstBruk] += tall with { Sperret = 1 };
                        continue;
                    }
                    res.Add(new(start, slutt, begrepId, null));
                    if (eier is null)
                    {
                        perLag[TaggLag.ForekomstBruk] += tall with { UtenEier = 1 };
                        continue;
                    }
                    planer.Add(new Plan(TaggLag.ForekomstBruk, kilde.Id, node.Eid, start, slutt, m.Value, "begrep", begrepId, TaggKilder.Forekomst,
                        $"forekomst:{forekomst.Id}", node.Tekst, bt, btype, forekomst.Definisjon, null));
                    perLag[TaggLag.ForekomstBruk] += tall with { Nye = 1 };
                }
            }
            if (kildeUtenEier) kilderUtenEier++;

            alleplaner.AddRange(planer.Select(p => p with { Tekst = utvalgPerLag > 0 ? p.Tekst : "" }));
            if (skriv && (planer.Count > 0 || forekomstKobling.Count > 0))
            {
                await SkrivAsync(kilde.Id, eier!.Value, planer, nyeBegreper, forekomstKobling, bruker, ct);
            }
        }

        var utvalg = utvalgPerLag > 0 ? TrekkUtvalg(alleplaner, kilder.ToDictionary(k => k.Id, k => (k.Tittel, k.Eli)), utvalgPerLag, fro) : [];
        var topp = alleplaner.GroupBy(p => p.Lag).ToDictionary(g => g.Key, g => (IReadOnlyList<TaggFormTall>)g
            .GroupBy(p => p.Referanse).Select(f => new TaggFormTall(f.Key, f.Count())).OrderByDescending(f => f.Antall).ThenBy(f => f.Referanse, StringComparer.Ordinal)
            .Take(40).ToList());
        return new TaggingRapport(skriv, kilder.Count, noderTotalt, kilderUtenEier, perLag, sperretPerGrunn, ft, alleplaner.Count, utvalg,
            flertydige) { ToppReferanser = topp };
    }

    private async Task SkrivAsync(Guid rettskildeId, Guid eier, List<Plan> planer, List<BegrepEntitet> nyeBegreper,
        Dictionary<Guid, Guid> forekomstKobling, string bruker, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        foreach (var b in nyeBegreper)
        {
            db.Begreper.Add(b);
            db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, b.VirksomhetId, "foreslatt", bruker));
        }
        if (forekomstKobling.Count > 0)
        {
            var ider = forekomstKobling.Keys.ToList();
            foreach (var f in await db.Begrepsforekomster.Where(f => ider.Contains(f.Id) && f.BegrepId == null).ToListAsync(ct))
            {
                f.BegrepId = forekomstKobling[f.Id];
            }
        }
        var naa = DateTimeOffset.UtcNow;
        foreach (var p in planer)
        {
            var t = new TekstTaggEntitet
            {
                Id = Guid.NewGuid(),
                VirksomhetId = eier,
                RettskildeId = rettskildeId,
                NodeEid = p.Eid,
                StartOffset = p.Start,
                EndOffset = p.Slutt,
                QuotePrefix = p.Tekst[Math.Max(0, p.Start - Kontekstlengde)..p.Start],
                QuoteExact = p.Sitat,
                QuoteSuffix = p.Tekst[p.Slutt..Math.Min(p.Tekst.Length, p.Slutt + Kontekstlengde)],
                NodeTekstHash = RegelIde.Kildekonvertering.LovdataIdentifikatorer.BeregnTekstHash(p.Tekst),
                Kind = p.Kind,
                RefId = p.RefId,
                OpprettetAv = bruker,
                OpprettetTidspunkt = naa,
                Kilde = p.Kilde,
                KildeDetalj = p.KildeDetalj,
            };
            db.TekstTagger.Add(t);
            db.Proveniens.Add(ProveniensHjelper.NyRad("tekst_tagg", t.Id, eier, "opprettet", bruker));
        }
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }

    /// <summary>Et tilfeldig, men gjentakbart utvalg per lag (fast frø), med lovteksten rundt treffet.</summary>
    private static List<TaggUtvalgRad> TrekkUtvalg(List<Plan> planer, Dictionary<Guid, (string Tittel, string? Eli)> kilder, int perLag, int fro)
    {
        var rnd = new Random(fro);
        var ut = new List<TaggUtvalgRad>();
        foreach (var lag in TaggLag.Alle)
        {
            var rader = planer.Where(p => p.Lag == lag).ToList();
            var valgt = rader.OrderBy(_ => rnd.Next()).Take(perLag).ToList();
            var i = 0;
            foreach (var p in valgt)
            {
                i++;
                var fra = Math.Max(0, p.Start - 160);
                var til = Math.Min(p.Tekst.Length, p.Slutt + 160);
                var kontekst = (fra > 0 ? "…" : "") + p.Tekst[fra..p.Start] + "[[" + p.Tekst[p.Start..p.Slutt] + "]]" + p.Tekst[p.Slutt..til]
                               + (til < p.Tekst.Length ? "…" : "");
                var (tittel, eli) = kilder[p.RettskildeId];
                ut.Add(new TaggUtvalgRad($"{lag}-{i:D2}", lag, tittel, eli, p.Eid, p.Sitat, kontekst, p.Referanse, p.Referansetype, p.Definisjon,
                    p.Utfall));
            }
        }
        return ut;
    }
}

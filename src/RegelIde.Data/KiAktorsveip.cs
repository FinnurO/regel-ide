using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Hullet i aktørkatalogen tettes med et maskinelt sveip over hele korpuset, og
// resultatet er maskinelle forslag i KI-sporet, ikke en kø et menneske må godkjenne rad for rad. Bakgrunnen: Utdanningsdirektoratet (970018131)
// sto i 175 ledd uten å være en aktør. Katalogen bygger på seedet fra august (447 rader) pluss kommunene, og navnesveipene har bare dekket en
// liten del av korpuset. Reglene (docs/33 §5.23):
//
//   a  eksisterende aktør, navneform eller nodebegrep             → kobles (navneform som forslag når treffet gikk via registernavnet)
//   b  ny aktør med ÉTT aktivt, eksakt treff i Enhetsregisteret   → aktør + gjeldende navneform, begge maskinelt_foreslatt
//      i offentlig forvaltning (sektor 6100/6500)
//   c  utgått navn: eksakt historisk navn på ÉN enhet i Enhetsregisteret → utgått navneform på den enheten (navnebytte = samme aktør, §5.9)
//   d  register (navnet ender på «-registeret»/«-registret»)      → «ikke aktør»; ventende navnekandidater avvises av maskinen
//   e  alt annet: flere treff, treff utenfor offentlig forvaltning, ingen treff → skrives ikke; står i aktørkøen der det alt står
//
// Ingenting gjettes (CLAUDE.md §8): et treff må være eksakt og entydig, ellers står navnet.
//
// [ENDRET, prosjekteierens avgjørelse 2026-12-07, oppfølgeren] To regler til, og rettingene etter juristrunde 1:
//   B2 ny aktør uten orgnr: lovteksten oppretter organet entydig (opprettelsesregel O1–O3 i én rettskilde) → aktør + navneform, maskinelt.
//      Går foran C1: et organ loven oppretter i dag, er ikke et utgått navn (Pasientskadenemnda).
//   C2 sammenslåing: endringsformelen «X» endres til «Y» der Y er en kjent aktør → nedlagt aktør X med R etterfolger Y → X, maskinelt, som
//      departementene i §5.9. Uten bevis, eller når Y ikke er kjent, står navnet i e.
//   Rettingene: en generisk navneform uten tagger med samme ord som en aktørs navneform avvises (G1), og juristfunnene J1 (Forsvarsombudet er
//   en rolle) og J2 (Polarinstituttet er kortform for Norsk Polarinstitutt).

/// <summary>Klassene i sveipet. Kodene står i rapporten og i begrunnelsene.</summary>
public static class KiAktorklasse
{
    public const string Kjent = "a";
    public const string NyBrreg = "b";
    public const string UtgattNavn = "c";
    public const string IkkeAktor = "d";
    public const string Tvetydig = "e";
    public static readonly string[] Alle = [Kjent, NyBrreg, UtgattNavn, IkkeAktor, Tvetydig];
}

/// <summary>Klassifiseringen av ett navn: klassen, regelen og grunnen i klart språk, og treffet regelen bygger på.</summary>
public sealed record KiAktorKlassifisering(string Klasse, string Regel, string Grunn)
{
    /// <summary>Den kjente aktøren (a, eller målet for et utgått navn i c når den finnes i katalogen).</summary>
    public Guid? VirksomhetId { get; init; }
    /// <summary>Treffet i Enhetsregisteret (b, c, og a når orgnr alt står i katalogen).</summary>
    public KiBrregTreff? Treff { get; init; }
    /// <summary>For c: det historiske navnet slik registeret har det, med registreringsdatoene.</summary>
    public BrregHistoriskNavn? HistorisktNavn { get; init; }
    /// <summary>Det finnes en generisk navneform med samme ord (oppslaget er da flertydig, docs/33 §5.7).</summary>
    public string? GeneriskNavneform { get; init; }
    /// <summary>[Ny, oppfølgeren] For B2: bestemmelsen som oppretter organet.</summary>
    public KiOpprettelse? Opprettelse { get; init; }
    /// <summary>[Ny, oppfølgeren] For C2: beviset for sammenslåingen. <see cref="VirksomhetId"/> er etterfølgeren.</summary>
    public KiAktorSammenslaing? Sammenslaing { get; init; }
}

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-07, oppfølgeren] En bestemmelse som oppretter (eller definerer) et organ med navnet:
/// O1 «NAVN er et … organ/nemnd/utvalg …», O2 «… oppnevne/opprette/nedsette et NAVN-i-ubestemt-form», O3 «… (NAVN)».</summary>
public sealed record KiOpprettelse(Guid RettskildeId, string Eid, string Regel, string Utdrag);

/// <summary>Et treff i Enhetsregisteret, bare feltene sveipet bruker (ingen persondata).</summary>
public sealed record KiBrregTreff(string Orgnr, string Navn, string? Orgform, string? Sektor, bool Aktiv, string? Overordnet, string? Hjemmeside,
    IReadOnlyList<BrregHistoriskNavn> Historikk)
{
    public static KiBrregTreff Fra(BrregEnhet e) => new(e.Organisasjonsnummer, e.Navn, e.Organisasjonsform?.Kode, e.InstitusjonellSektorkode?.Kode,
        e.ErAktiv, e.OverordnetEnhet, e.Hjemmeside, e.HistoriskeNavn);

    public string Url => $"https://data.brreg.no/enhetsregisteret/oppslag/enheter/{Orgnr}";
}

/// <summary>Det kjente: navn i små bokstaver → hva navnet er i basen. Bygget én gang per sveip.</summary>
public sealed class KiAktorKjente
{
    /// <summary>Registernavn og navneformer (ikke avviste) for aktører som ikke er erstattet.</summary>
    public Dictionary<string, (Guid VirksomhetId, string Hva)> Aktorer { get; } = new(StringComparer.Ordinal);
    /// <summary>Gjeldende nodebegreper (klasse, rolle, område, gruppe).</summary>
    public Dictionary<string, string> Nodebegreper { get; } = new(StringComparer.Ordinal);
    /// <summary>Generiske navneformer (docs/33 §5.7): ord som «departementet», «kommunen».</summary>
    public HashSet<string> Generiske { get; } = new(StringComparer.Ordinal);
    /// <summary>Orgnr i katalogen → aktøren.</summary>
    public Dictionary<string, Guid> Orgnr { get; } = new(StringComparer.Ordinal);
}

/// <summary>
/// [Ny, KI-aktørsveipet] De rene reglene: kandidatene i en tekst og klassifiseringen av ett navn. Uten database og nettverk, så de kan testes
/// (<c>KiAktorsveipReglerTests</c>).
/// </summary>
public static class KiAktorsveipRegler
{
    /// <summary>
    /// Endelsene som gjør et sammensatt ord med stor forbokstav til en kandidat: organordet i bestemt entall (lukket liste). Lista er den
    /// prosjekteieren nevnte (-direktoratet, -tilsynet, -etaten, -verket, -nemnda, -ombudet, -kontoret, -registeret) og organordene med samme
    /// form i korpuset. Den sier bare hva som er verdt et oppslag; klassen avgjøres av katalogen og Enhetsregisteret, aldri av endelsen alene
    /// (unntaket er registrene, regel D1).
    /// </summary>
    public static readonly string[] Organendelser =
    [
        "direktoratet", "tilsynet", "etaten", "verket", "nemnda", "nemnden", "ombudet", "kontoret", "registeret", "registret", "registrene",
        "rådet", "utvalget", "senteret", "instituttet", "styret", "banken", "kassen", "fondet", "retten", "revisjonen", "forvaltningen",
        "myndigheten", "tjenesten", "arkivet", "biblioteket", "akademiet", "departementet", "domstolen", "kommisjonen", "sekretariatet",
    ];

    /// <summary>Stor forbokstav, minst tre bokstaver foran endelsen (så «Området» og «Utstyret» ikke er «om-rådet» og «ut-styret»), og valgfri
    /// genitiv-s. Ingen bokstav, siffer eller bindestrek rett foran (samme ordgrense som <see cref="AktoridentitetTjeneste.HeleOrd"/>).</summary>
    private static readonly Regex Endelsesmonster = new(
        @"(?<![\p{L}\p{N}-])(?<navn>\p{Lu}\p{Ll}{2,}?(?:" + string.Join('|', Organendelser.OrderByDescending(e => e.Length)) + @"))(?<gen>s)?(?![\p{L}\p{N}])",
        RegexOptions.CultureInvariant);

    /// <summary>Et funn i en tekst: posisjonen og lengden slik teksten står, og grunnformen (genitiv-s fjernet for endelsesmønsteret).</summary>
    public sealed record Funn(int Start, int Lengde, string Tekst, string Grunnform, bool Genitiv, string Monster);

    public const string MonsterEndelse = "endelse";
    public const string MonsterFlerord = "flerord";

    /// <summary>Kandidatene i én tekst: endelsesmønsteret og de eksisterende flerords- og forkortelsesmønstrene fra navnekandidatsveipet
    /// (<see cref="NavnekandidatOppdagelseTjeneste.FinnKandidaterITekst"/>, bare kategorien virksomhet). Overlapp: det lengste vinner.</summary>
    public static List<Funn> FinnKandidater(string tekst)
    {
        var alle = new List<Funn>();
        foreach (var (start, lengde, kategori) in NavnekandidatOppdagelseTjeneste.FinnKandidaterITekst(tekst))
        {
            if (kategori != "virksomhet") continue;
            var t = tekst.Substring(start, lengde);
            alle.Add(new Funn(start, lengde, t, t, false, MonsterFlerord));
        }
        foreach (Match m in Endelsesmonster.Matches(tekst))
        {
            alle.Add(new Funn(m.Index, m.Length, m.Value, m.Groups["navn"].Value, m.Groups["gen"].Success, MonsterEndelse));
        }
        var valgt = new List<Funn>();
        foreach (var f in alle.OrderByDescending(f => f.Lengde).ThenBy(f => f.Start))
        {
            if (valgt.Any(v => f.Start < v.Start + v.Lengde && v.Start < f.Start + f.Lengde)) continue;
            valgt.Add(f);
        }
        return valgt.OrderBy(f => f.Start).ToList();
    }

    /// <summary>Organordene en opprettelse kan bruke (O1 og O2), i ubestemt form.</summary>
    private const string Organord = "forvaltningsorgan|organ|nemnd|utvalg|råd|styre|direktorat|tilsyn|etat|ombud|kontor|institutt|domstol|kommisjon|"
        + "sekretariat|klageorgan|klagenemnd|myndighet";

    /// <summary>O1: navnet er subjekt i en definisjon: «Forbrukerklageutvalget er et faglig uavhengig forvaltningsorgan», «Pasientskadenemnda er et
    /// uavhengig forvaltningsorgan». Høyst fire ord mellom artikkelen og organordet, og organordet må avslutte et ord (sammensetninger som
    /// «forvaltningsorgan» treffer).</summary>
    private static readonly Regex O1 = new(@"^\s+(?:er|skal\s+være)\s+(?:et|en|ei)\s+(?:[\p{L}-]+\s+){0,4}?[\p{Ll}]*(?:" + Organord + @")(?![\p{L}])",
        RegexOptions.CultureInvariant);

    /// <summary>O2: «skal Stortinget oppnevne et riksvalgstyre», «Kongen oppnevner en tariffnemnd», «Departementet oppnevner en godkjenningsnemnd».
    /// Ordet etter artikkelen er navnet i ubestemt form med liten forbokstav; det kobles til navnet av <see cref="UbestemteFormer"/>.
    /// [ENDRET etter tørrkjøringen 2026-12-07] Bare når den som oppretter, er Kongen, Stortinget eller departementet: «skal retten oppnevne en
    /// gjeldsnemnd», «skal Finanstilsynet oppnevne et administrasjonsstyre» og «Den dataansvarlige skal opprette et fagråd» oppretter ett organ per
    /// sak eller per virksomhet, ikke ett bestemt organ (målt: 14 av 18 O2-treff i tørrkjøringen var slike). Heller ikke ved «kan»: «Stortinget kan
    /// nedsette en granskingskommisjon» gir adgang til å opprette, ikke et organ (samme skille som T skal_ha, §5.16.3).</summary>
    private static readonly Regex O2 = new(@"(?:\b(?:Kongen|Stortinget|[Dd]epartementet)\s+(?:skal\s+)?|\bskal\s+(?:Kongen|Stortinget|[Dd]epartementet)\s+)"
        + @"(?:oppnevne|opprette|nedsette|oppnevner|oppretter|nedsetter)\s+(?:et|en|ei)\s+(?<ord>\p{Ll}+(?:" + Organord + @"))(?![\p{L}])",
        RegexOptions.CultureInvariant);

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-07 på #542] E12: et organ loven pålegger hver virksomhet, skole eller lignende å ha, er ett organ
    /// per enhet og ikke én aktør. «Kvar grunnskole og vidaregåande skole skal ha eit elevråd» (opplæringslova), «I virksomhet hvor det jevnlig
    /// sysselsettes minst 30 arbeidstakere, skal det være arbeidsmiljøutvalg». Fordelingsordet (hver, kvar, enhver, alle) eller «I virksomhet»
    /// må stå i samme setning før «skal (det) ha/være».</summary>
    private static readonly Regex PerEnhet = new(
        @"(?:\b(?:[Hh]ver|[Hh]vert|[Kk]var|[Kk]vart|[Ee]nhver|[Ee]thvert|[Aa]lle)\b|(?:^|[.;:]\s+)(?:\(\d+\)\s*)?I\s+(?:en\s+|ei\s+|eit\s+)?"
        + @"(?:virksomhet|virksomheter|verksemd|verksemder|bedrift|bedrifter|skole|skoler|skule|skular|foretak))"
        + @"[^.]{0,200}?\bskal\s+(?:det\s+)?(?:ha|være|vere|velges|veljast|opprettes)\s+(?:(?:et|en|ei|eit|ein)\s+)?(?<ord>\p{Ll}+)",
        RegexOptions.CultureInvariant);

    /// <summary>[Ny, avgjørelsen på #542] E13: «Statens havarikommisjon er undersøkelsesmyndighet»: et organ med egennavn ER ordet, uten artikkel. Da er
    /// ordet en rolle det organet har, ikke et eget organ. Ordet må ende på et organord.</summary>
    private static readonly Regex Rollesetning = new(@"\p{Lu}[\p{L}-]*(?:\s+[\p{L}-]+){0,5}?\s+er\s+(?<ord>\p{Ll}+(?:" + Organord + @"))(?=\s*(?:[.,;]|som\b|etter\b|$))",
        RegexOptions.CultureInvariant);

    /// <summary>Ordene (ubestemt form) en tekst pålegger hver enhet å ha (E12).</summary>
    public static IEnumerable<string> FinnPerEnhet(string tekst)
    {
        foreach (Match m in PerEnhet.Matches(tekst)) yield return m.Groups["ord"].Value;
    }

    /// <summary>Ordene (ubestemt form) en tekst bruker som rolle for et navngitt organ (E13).</summary>
    public static IEnumerable<string> FinnRolleord(string tekst)
    {
        foreach (Match m in Rollesetning.Matches(tekst)) yield return m.Groups["ord"].Value;
    }

    /// <summary>Opprettelsestreffene O1 og O3 for ett funn i en tekst.</summary>
    public static string? Opprettelsesregel(string tekst, Funn f)
    {
        if (f.Genitiv) return null;
        // O3: navnet i parentes, og ordet rett foran parentesen er navnet i ubestemt form («Det interdepartementale polarutvalg (Polarutvalget)»,
        // «Statens finansfond (Finansfondet)»). [ENDRET etter tørrkjøringen] Uten det kravet traff parentesen kildehenvisninger («Trafikkskilt
        // (Vegdirektoratet)»), forkortelser for utenlandske rettsakter («… verdipapirhandel m.v. (Kredittilsynet)») og koordinatlister.
        if (f.Start > 1 && tekst[f.Start - 1] == '(' && f.Start + f.Lengde < tekst.Length && tekst[f.Start + f.Lengde] == ')')
        {
            var foran = Regex.Match(tekst[..(f.Start - 1)], @"(\p{L}+)\s*$");
            return foran.Success && UbestemteFormer(f.Grunnform).Contains(foran.Groups[1].Value) ? "O3" : null;
        }
        return O1.IsMatch(tekst[(f.Start + f.Lengde)..]) ? "O1" : null;
    }

    /// <summary>O2-treffene i en tekst: ordet i ubestemt form, med posisjon.</summary>
    public static IEnumerable<(string Ord, int Start)> FinnO2(string tekst)
    {
        foreach (Match m in O2.Matches(tekst)) yield return (m.Groups["ord"].Value, m.Index);
    }

    /// <summary>Ubestemte former et navn i bestemt entall kan ha: «Riksvalgstyret» → «riksvalgstyre», «Klagenemnda» → «klagenemnd», «Utvalget» →
    /// «utvalg». Grammatikk (lukket liste av endelser), ikke en ordliste.</summary>
    public static IEnumerable<string> UbestemteFormer(string navn)
    {
        var n = navn.ToLowerInvariant();
        foreach (var e in new[] { "et", "en", "t", "n", "a" })
        {
            if (n.Length > e.Length + 2 && n.EndsWith(e, StringComparison.Ordinal)) yield return n[..^e.Length];
        }
    }

    /// <summary>Navn slik de sammenlignes: store bokstaver, mellomrom slått sammen («LOTTERI-  OG STIFTELSESTILSYNET» i registeret).</summary>
    public static string Normaliser(string s) => Regex.Replace(s.Trim(), @"\s+", " ").ToUpperInvariant();

    /// <summary>Nøkkelen i <see cref="KiAktorKjente"/>: små bokstaver, mellomrom slått sammen.</summary>
    public static string Nokkel(string s) => Regex.Replace(s.Trim(), @"\s+", " ").ToLowerInvariant();

    /// <summary>Institusjonell sektor i offentlig forvaltning (SSB): statsforvaltningen og kommuneforvaltningen. Et treff utenfor er ikke
    /// entydig nok til å bli en aktør maskinelt (en forening eller et selskap med samme navn som et organord), og står som e.</summary>
    public static readonly string[] OffentligSektor = ["6100", "6500"];

    /// <summary>
    /// Klassifiserer ett navn. <paramref name="sok"/> er de eksakte og ikke-eksakte treffene for navnet (null = ikke slått opp: navnet er alt
    /// avgjort av katalogen eller regel D1); <paramref name="brregFeil"/> er satt når oppslaget feilet; <paramref name="historikk"/> er alle
    /// enheter sveipet kjenner historikken til (katalogens og søkenes).
    /// </summary>
    /// <param name="sisteVedtaksdato">Den seneste vedtaksdatoen (fra ELI-en) blant kildene der navnet står. Brukes av regel E8.</param>
    /// <param name="opprettelser">[Ny, oppfølgeren 2026-12-07] Opprettelsestreffene for navnet (regel O1–O3), høyst ett per rettskilde.</param>
    /// <param name="sammenslaing">[Ny, oppfølgeren] Bevis fra endringsformelen der det nye navnet er en kjent aktør (regel C2).</param>
    public static KiAktorKlassifisering Klassifiser(string navn, KiAktorKjente kjente, IReadOnlyList<KiBrregTreff>? sok, string? brregFeil,
        IReadOnlyCollection<KiBrregTreff> historikk, DateOnly? sisteVedtaksdato = null, IReadOnlyList<KiOpprettelse>? opprettelser = null,
        KiAktorSammenslaing? sammenslaing = null, bool perEnhet = false, bool rolle = false)
    {
        var nokkel = Nokkel(navn);
        var generisk = kjente.Generiske.Contains(nokkel) ? nokkel : null;
        if (kjente.Aktorer.TryGetValue(nokkel, out var aktor))
        {
            return new KiAktorKlassifisering(KiAktorklasse.Kjent, aktor.Hva == "registernavn" ? "A1" : "A2",
                aktor.Hva == "registernavn" ? "Samme navn som registernavnet til en aktør i katalogen." : "Samme ord som en navneform for en aktør i katalogen.")
            { VirksomhetId = aktor.VirksomhetId, GeneriskNavneform = generisk };
        }
        if (kjente.Nodebegreper.TryGetValue(nokkel, out var kategori))
        {
            return new KiAktorKlassifisering(KiAktorklasse.Kjent, "A3", $"Samme ord som et kjent begrep ({kategori}).") { GeneriskNavneform = generisk };
        }
        if (nokkel.EndsWith("registeret", StringComparison.Ordinal) || nokkel.EndsWith("registret", StringComparison.Ordinal))
        {
            return new KiAktorKlassifisering(KiAktorklasse.IkkeAktor, "D1",
                "Navnet er et register (bestemt entall av «register»): et datasett som føres av en aktør, ikke en aktør selv.");
        }
        if (brregFeil is not null)
        {
            return new KiAktorKlassifisering(KiAktorklasse.Tvetydig, "E4", $"Enhetsregisteret svarte ikke: {brregFeil}") { GeneriskNavneform = generisk };
        }
        if (sok is null)
        {
            return new KiAktorKlassifisering(KiAktorklasse.Tvetydig, "E0", "Ikke slått opp i Enhetsregisteret.") { GeneriskNavneform = generisk };
        }

        var norm = Normaliser(navn);
        var eksakte = sok.Where(t => Normaliser(t.Navn) == norm).GroupBy(t => t.Orgnr).Select(g => g.First()).ToList();
        if (eksakte.Count > 1)
        {
            return Ute("E1", $"{eksakte.Count} enheter i Enhetsregisteret har navnet ({string.Join(", ", eksakte.Select(t => t.Orgnr))}).");
        }
        if (eksakte.Count == 1)
        {
            var t = eksakte[0];
            if (!t.Aktiv) return Ute("E6", $"Treffet {t.Orgnr} er slettet i Enhetsregisteret.");
            if (!OffentligSektor.Contains(t.Sektor)) return Ute("E2", $"Treffet {t.Orgnr} er ikke i offentlig forvaltning (sektor {t.Sektor ?? "ukjent"}).");
            if (kjente.Orgnr.TryGetValue(t.Orgnr, out var finnes))
            {
                return new KiAktorKlassifisering(KiAktorklasse.Kjent, "A4", $"Enhetsregisteret gir {t.Orgnr}, som alt er i katalogen under et annet navn.")
                { VirksomhetId = finnes, Treff = t, GeneriskNavneform = generisk };
            }
            return new KiAktorKlassifisering(KiAktorklasse.NyBrreg, "B1",
                $"Ett aktivt, eksakt treff i Enhetsregisteret i offentlig forvaltning: {t.Orgnr} {t.Navn} ({t.Orgform}, sektor {t.Sektor}).")
            { Treff = t, GeneriskNavneform = generisk };
        }

        // [Ny, prosjekteierens avgjørelse 2026-12-07 (4 og 2)] Ingen enhet har navnet i dag. Oppretter lovteksten organet entydig (i én rettskilde),
        // er det en aktør uten orgnr. Det går foran historikken: et organ loven oppretter, er ikke et utgått navn (Pasientskadenemnda, juristrunde 1).
        var oKilder = (opprettelser ?? []).Select(o => o.RettskildeId).Distinct().Count();
        // [Ny etter tørrkjøringen] Har registeret en enhet i offentlig forvaltning med navnet i ubestemt form til slutt («NORGES FORSKNINGSRÅD» for
        // «Forskningsrådet»), kan navnet være en kortform for den. Det gjettes ikke, og det opprettes heller ikke en aktør uten orgnr ved siden av.
        var ubestemte = UbestemteFormer(navn).Select(u => " " + u.ToUpperInvariant()).ToList();
        var kortformFor = sok.Where(t => t.Aktiv && OffentligSektor.Contains(t.Sektor) && ubestemte.Any(u => Normaliser(t.Navn).EndsWith(u, StringComparison.Ordinal)))
            .Select(t => t.Orgnr + " " + t.Navn).Distinct().ToList();
        if (oKilder >= 1 && kortformFor.Count > 0)
        {
            return Ute("E10", $"Lovteksten oppretter eller definerer organet, men registeret har {string.Join(", ", kortformFor)}: navnet kan være en kortform. "
                + "Ingen aktør opprettes.");
        }
        if (oKilder == 1)
        {
            // [Ny, avgjørelsen på #542] Et organ hver virksomhet eller skole skal ha (E12), og et ord et navngitt organ «er» (E13), er ikke én aktør.
            // Reglene stopper bare B2: de avgjør ikke noe annet (et navn i flertall som er gått over i en annen enhet, er fortsatt C3).
            if (perEnhet)
            {
                return Ute("E12", "Loven pålegger hver virksomhet, skole eller lignende å ha et slikt organ: det er ett organ per enhet, ikke én aktør.");
            }
            if (rolle)
            {
                return Ute("E13", "Korpuset sier at et navngitt organ «er» dette (for eksempel «Statens havarikommisjon er undersøkelsesmyndighet»): det er "
                    + "en rolle, ikke et eget organ.");
            }
            var o = opprettelser![0];
            return new KiAktorKlassifisering(KiAktorklasse.NyBrreg, "B2",
                $"Ingen enhet i Enhetsregisteret har navnet, men lovteksten oppretter organet (regel {o.Regel}): «{o.Utdrag}».")
            { Opprettelse = o, GeneriskNavneform = generisk };
        }

        // Ingen med navnet i dag: er det et tidligere navn på én enhet?
        var historiske = historikk
            .SelectMany(t => t.Historikk.Where(h => Normaliser(h.Navn) == norm).Select(h => (Treff: t, Navn: h)))
            .GroupBy(x => x.Treff.Orgnr).Select(g => g.First()).ToList();
        if (historiske.Count > 1)
        {
            return Ute("E5", $"Navnet er et tidligere navn på {historiske.Count} enheter ({string.Join(", ", historiske.Select(h => h.Treff.Orgnr))}).");
        }
        if (historiske.Count == 1)
        {
            var (t, h) = historiske[0];
            if (!t.Aktiv) return Ute("E6", $"Navnet er et tidligere navn på {t.Orgnr}, som er slettet.");
            // [Ny etter tørrkjøringen 2026-12-07] Er registernavnet i dag det gamle navnet med et tillegg («ETTERRETNINGSTJENESTEN E»,
            // «BARENTSSEKRETARIATET IKS»), er det registreringen som er endret, ikke navnet loven bruker. Lovens navn kan godt være gjeldende, og det
            // gjettes ikke at det er utgått.
            if (Normaliser(t.Navn).StartsWith(norm + " ", StringComparison.Ordinal))
            {
                return Ute("E7", $"Registernavnet til {t.Orgnr} er i dag «{t.Navn}», altså det tidligere navnet med et tillegg. Det sier ikke at lovens "
                    + "navn er utgått.");
            }
            if (!OffentligSektor.Contains(t.Sektor)) return Ute("E2", $"Navnet er et tidligere navn på {t.Orgnr}, som ikke er i offentlig forvaltning.");
            // [Ny etter juristrunde 1, 2026-12-07 (c07, c08)] Står navnet i en kilde vedtatt ETTER at registeret byttet navn, bruker lovgiveren det
            // fortsatt («Skattedirektoratet» i skatteforvaltningsloven 2016, «Tolldirektoratet» i vareførselsloven 2022). Da kan det være et gjeldende
            // navn på et nivå i enheten, og det gjettes ikke at det er utgått.
            if (sisteVedtaksdato is { } sist && DateOnly.TryParse(Dato(h.TilDato), out var byttet) && sist > byttet)
            {
                return Ute("E8", $"Navnet er et tidligere registernavn på {t.Orgnr} {t.Navn} (til {Dato(h.TilDato)}), men står i en kilde vedtatt "
                    + $"{sist:yyyy-MM-dd}, etter navnebyttet. Det kan være gjeldende i loven.");
            }
            return new KiAktorKlassifisering(KiAktorklasse.UtgattNavn, "C1",
                $"Tidligere navn på {t.Orgnr} {t.Navn} i Enhetsregisteret ({Dato(h.FraDato)}–{Dato(h.TilDato)}). Samme enhet, så et navnebytte, "
                + "ikke en etterfølger (docs/33 §5.9).")
            { Treff = t, HistorisktNavn = h, VirksomhetId = kjente.Orgnr.TryGetValue(t.Orgnr, out var v) ? v : null, GeneriskNavneform = generisk };
        }
        // [Ny, prosjekteierens avgjørelse 2026-12-07 (1)] Sammenslåing: korpuset sier «X» endres til «Y», og Y er en kjent aktør.
        if (sammenslaing?.NyVirksomhetId is not null)
        {
            // [Ny etter juristrunde 2 (c2-01)] Står navnet i en kilde vedtatt ETTER endringsvedtaket, bruker lovgiveren det fortsatt («Vegdirektoratet er
            // klageinstans» i oreigningsforskrifta 2026, mens endringsforskriften er fra 2019). Da er organet ikke nedlagt, og det gjettes ikke at det er.
            // [Ny, avgjørelsen på #542 (2)] Står navnet i flertall i korpuset («regionvegkontorene»), betegnet det flere enheter i etterfølgeren, ikke ett
            // organ. Da er det et utgått, generisk navn på etterfølgeren (C3), ikke en nedlagt aktør (Regionvegkontoret, juristrunde 2).
            if (sammenslaing.Flertall)
            {
                return new KiAktorKlassifisering(KiAktorklasse.UtgattNavn, "C3",
                    $"Endringsformelen i «{sammenslaing.Tittel}» ({sammenslaing.Eid}) endrer «{navn}» til «{sammenslaing.NyttNavn}», og navnet står i flertall i "
                    + "korpuset: det betegnet flere enheter i etterfølgeren. Utgått navn på etterfølgeren, ikke en nedlagt aktør.")
                { VirksomhetId = sammenslaing.NyVirksomhetId, Sammenslaing = sammenslaing, GeneriskNavneform = generisk };
            }
            if (sisteVedtaksdato is { } sist && sammenslaing.Dato is { } endret && sist > endret)
            {
                return Ute("E11", $"Endringsformelen i «{sammenslaing.Tittel}» ({endret:yyyy-MM-dd}) endrer «{navn}» til «{sammenslaing.NyttNavn}», men navnet står "
                    + $"i en kilde vedtatt {sist:yyyy-MM-dd}. Organet er ikke vist nedlagt.");
            }
            return new KiAktorKlassifisering(KiAktorklasse.UtgattNavn, "C2",
                $"Endringsformelen i «{sammenslaing.Tittel}» ({sammenslaing.Eid}) sier at «{navn}» endres til «{sammenslaing.NyttNavn}». Navnet var et annet "
                + "organ som er gått over i en kjent aktør: nedlagt aktør med etterfølger (§5.9).")
            { VirksomhetId = sammenslaing.NyVirksomhetId, Sammenslaing = sammenslaing, GeneriskNavneform = generisk };
        }
        if (generisk is not null)
        {
            return new KiAktorKlassifisering(KiAktorklasse.Kjent, "A5", "Samme ord som en generisk navneform (docs/33 §5.7).") { GeneriskNavneform = generisk };
        }
        if (oKilder > 1)
        {
            return Ute("E9", $"Lovteksten oppretter et organ med dette navnet i {oKilder} rettskilder: navnet er ikke ett bestemt organ.");
        }
        return Ute("E3", "Ingen enhet i Enhetsregisteret har navnet, i dag eller tidligere.");

        KiAktorKlassifisering Ute(string regel, string grunn) => new(KiAktorklasse.Tvetydig, regel, grunn) { GeneriskNavneform = generisk };
    }

    /// <summary>Vedtaksdatoen i en Lovdata-ELI (<c>…/eli/lov/2016/05/27/14/nor</c> → 2016-05-27), ellers null.</summary>
    public static DateOnly? DatoFraEli(string? eli)
    {
        if (eli is null) return null;
        var m = Regex.Match(eli, @"/(?:lov|forskrift)/(\d{4})/(\d{2})/(\d{2})/");
        return m.Success && DateOnly.TryParse($"{m.Groups[1].Value}-{m.Groups[2].Value}-{m.Groups[3].Value}", out var d) ? d : null;
    }

    private static string Dato(string? d) => string.IsNullOrEmpty(d) ? "?" : d.Length >= 10 ? d[..10] : d;

    /// <summary>
    /// Bevis for en sammenslåing i korpuset: endringsformelen «X» endres til «Y» (eller «erstattes med»), der X er navnet. Lest bare som bevis
    /// i rapporten. Om X skal bli en utgått navneform på Y eller en nedlagt aktør med Y som etterfølger, er et modellvalg (docs/33 §5.23).
    /// </summary>
    private static readonly Regex Endringsformel = new(
        @"«(?<gammel>[^«»]{3,80}?)»\s*(?:endres\s+til|erstattes\s+med|blir)\s*«(?<ny>[^«»]{3,120})»", RegexOptions.CultureInvariant);

    /// <summary>Alle endringsformler i en tekst: (gammelt ord, nytt ord). Brukes i strømmen over nodene, så bevisene ikke krever egne spørringer.</summary>
    public static IEnumerable<(string Gammel, string Ny)> FinnEndringsformler(string tekst)
    {
        if (!tekst.Contains('«')) yield break;
        foreach (Match m in Endringsformel.Matches(tekst)) yield return (m.Groups["gammel"].Value.Trim(), m.Groups["ny"].Value.Trim());
    }

    public static IEnumerable<(string Ny, int Start)> FinnEndringsformel(string tekst, string navn)
    {
        var r = new Regex(@"«" + Regex.Escape(navn) + @"s?»\s*(?:endres\s+til|erstattes\s+med|blir)\s*«(?<ny>[^»]{3,120})»",
            RegexOptions.CultureInvariant);
        foreach (Match m in r.Matches(tekst)) yield return (m.Groups["ny"].Value.Trim(), m.Index);
    }
}

// ------------------------------------------------------------------------------------------------ Rapporten

public sealed record KiAktorForekomst(Guid RettskildeId, string Eid, int Start, int Lengde, string Tekst, bool Genitiv, bool Merknad = false);

/// <summary>Ett navn i rapporten.</summary>
public sealed record KiAktorNavn(string Navn, int Forekomster, int Rettskilder, string Klasse, string Regel, string Grunn)
{
    public string? Orgnr { get; init; }
    public string? Registernavn { get; init; }
    public string? Forvaltningsniva { get; init; }
    public Guid? VirksomhetId { get; set; }
    public string? Navneform { get; init; }
    public string? GeneriskNavneform { get; init; }
    /// <summary>Hva skrivingen gjorde (eller ville gjort) for navnet: «opprettet», «finnes», «navneform», «avvist N», tom = ingenting.</summary>
    public List<string> Skrevet { get; init; } = [];
}

/// <summary>Et navn som korpuset sier er gått over i en annen aktør (endringsformelen). Skrives ikke: modellvalg.</summary>
public sealed record KiAktorSammenslaing(string Navn, int Forekomster, string NyttNavn, Guid? NyVirksomhetId, Guid RettskildeId, string Eid, string Tittel,
    DateOnly? Dato = null)
{
    /// <summary>[Ny, avgjørelsen på #542] Navnet står i flertall i korpuset (ubestemt form + «-ene»/«-er»): det betegnet flere enheter (C3).</summary>
    public bool Flertall { get; init; }
}

public sealed record KiAktorsveipRapport(bool Skrevet, int Rettskilder, int Noder, int Navn, int Forekomster)
{
    public Dictionary<string, int> NavnPerKlasse { get; init; } = [];
    public Dictionary<string, int> ForekomsterPerKlasse { get; init; } = [];
    public Dictionary<string, int> NavnPerRegel { get; init; } = [];
    /// <summary>Nye aktører (b) per forvaltningsnivå etter docs/20 §7.2 (bare KOMM/FYLK gir et nivå; resten er «ikke satt»).</summary>
    public Dictionary<string, int> NyePerForvaltningsniva { get; init; } = [];
    public int BrregOppslag { get; init; }
    public int BrregFraCache { get; init; }
    public Dictionary<string, int> Skrivinger { get; init; } = [];
    public List<KiAktorNavn> Nye { get; init; } = [];
    public List<KiAktorNavn> Utgatte { get; init; } = [];
    public List<KiAktorNavn> IkkeAktorer { get; init; } = [];
    public List<KiAktorNavn> Tvetydige { get; init; } = [];
    public List<KiAktorNavn> Kjente { get; init; } = [];
    public List<KiAktorSammenslaing> Sammenslaing { get; init; } = [];
    /// <summary>Navnekandidater med status Godkjent som er koblet til en ny aktør (punkt 3), per navn.</summary>
    public Dictionary<string, int> GodkjenteKoblet { get; init; } = [];
    /// <summary>[Ny, oppfølgeren] Rettingene etter juristrunde 1 som ble gjort (eller ville blitt gjort) i denne kjøringen.</summary>
    public List<string> Rettinger { get; init; } = [];
}

// ------------------------------------------------------------------------------------------------ Tjenesten

/// <summary>
/// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Sveipet over alle gjeldende, delte rettskilder med tekst. Tørrkjøring er standard
/// (bare lesing og oppslag i Enhetsregisteret); <c>skriv</c> skriver i én transaksjon. Idempotent: en ny kjøring finner de nye aktørene i
/// katalogen (klasse a, regel A1/A4) og skriver ingenting.
/// <para>Enhetsregisteret: ett navnesøk per ukjent navn og ett oppslag per aktør i katalogen med orgnr (utenom kommuner og fylkeskommuner),
/// for historikken. Svarene caches i prosessen, og det går minst <see cref="Pause"/> mellom kallene. Bare organisasjonsnavn sendes.</para>
/// </summary>
public sealed class KiAktorsveipTjeneste(RegelIdeDbContext db, BrregKlient brreg, TekstTaggTjeneste tekstTagger, VirksomhetOppslagTjeneste oppslag,
    StrukturkantTjeneste strukturkanter)
{
    public const string KildeNyAktor = "ki-aktorsveip:brreg";
    /// <summary>[Ny, oppfølgeren] B2: aktør uten orgnr som lovteksten oppretter.</summary>
    public const string KildeOpprettelse = "ki-aktorsveip:lovtekst-opprettelse";
    /// <summary>[Ny, oppfølgeren] C2: nedlagt aktør og R etterfolger fra endringsformelen.</summary>
    public const string KildeSammenslaing = "ki-aktorsveip:sammenslaing";
    /// <summary>[Ny, oppfølgeren] Oppdagelseskilden på R etterfolger fra C2. Strukturkantene har et lukket vokabular (monster:&lt;id&gt;), og
    /// presisjonsregisteret har en egen post for den, så samleposten «monster:» ikke slår til.</summary>
    public const string KantkildeSammenslaing = "monster:aktorsveip-endringsformel";
    /// <summary>[Ny, oppfølgeren] Rettingene etter juristrunde 1 (G1, J1, J2).</summary>
    public const string KildeRetting = "ki-aktorsveip:retting";
    public const string KildeNavneform = "ki-aktorsveip:lovtekst";
    public const string KildeUtgatt = "ki-aktorsveip:brreg-historikk";
    public const string KildeAvvisning = "ki-aktorsveip";

    public static TimeSpan Pause { get; set; } = TimeSpan.FromMilliseconds(200);

    private static readonly ConcurrentDictionary<string, (IReadOnlyList<KiBrregTreff> Treff, DateTimeOffset Hentet)> Sokecache = new();
    private static readonly ConcurrentDictionary<string, KiBrregTreff?> Enhetcache = new();
    private static readonly SemaphoreSlim Port = new(1, 1);
    private static DateTimeOffset _sisteKall = DateTimeOffset.MinValue;

    private int _oppslag;
    private int _fraCache;

    private sealed class Navnedata(string navn)
    {
        public string Navn { get; } = navn;
        public List<KiAktorForekomst> Forekomster { get; } = [];
        public Dictionary<string, int> Skrivemater { get; } = new(StringComparer.Ordinal);
        /// <summary>[Ny, oppfølgeren] O1/O3-treff (O2 kobles til etter strømmen). Høyst ett per rettskilde.</summary>
        public Dictionary<Guid, KiOpprettelse> Opprettelser { get; } = [];
    }

    public async Task<KiAktorsveipRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default, int minForekomster = 1,
        IReadOnlyCollection<Guid>? bareRettskilder = null)
    {
        // 1. Kandidatene i korpuset: gjeldende noder i gjeldende, delte rettskilder (samme utvalg som navnekandidatsveipet, men alle kildeformer).
        var kilder = await db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.VirksomhetId == null)
            .Where(r => bareRettskilder == null || bareRettskilder.Contains(r.Id))
            .Select(r => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel, r.Kildetype, r.Importrolle, r.Eli }).ToDictionaryAsync(r => r.Id, ct);
        var kildeIder = kilder.Keys.ToList();
        var navn = new Dictionary<string, Navnedata>(StringComparer.Ordinal);
        var noder = 0;
        var rettskilderMedTekst = new HashSet<Guid>();
        var nodestrom = db.RettskildeNoder.AsNoTracking()
            .Where(n => n.Entitetsstatus == "gjeldende" && !n.Opphevet && n.Tekst != null && kildeIder.Contains(n.RettskildeId))
            .Select(n => new { n.RettskildeId, n.Eid, n.Tekst, n.ErMerknad }).AsAsyncEnumerable();
        var endringer = new List<(string Gammel, string Ny, Guid RettskildeId, string Eid)>();
        // [Ny, oppfølgeren] O2: ubestemt form → (rettskilde, eId, utdrag). Merknader er aldri hjemmel (§5.14), så de gir ingen opprettelse.
        var o2 = new Dictionary<string, List<KiOpprettelse>>(StringComparer.Ordinal);
        // [Ny, avgjørelsen på #542] Ordene loven pålegger hver enhet å ha (E12), og ordene et navngitt organ «er» (E13).
        var perEnhetOrd = new HashSet<string>(StringComparer.Ordinal);
        var rolleord = new HashSet<string>(StringComparer.Ordinal);
        await foreach (var n in nodestrom.WithCancellation(ct))
        {
            noder++;
            rettskilderMedTekst.Add(n.RettskildeId);
            foreach (var (gammel, ny) in KiAktorsveipRegler.FinnEndringsformler(n.Tekst!)) endringer.Add((gammel, ny, n.RettskildeId, n.Eid));
            if (!n.ErMerknad)
            {
                foreach (var ord in KiAktorsveipRegler.FinnPerEnhet(n.Tekst!)) perEnhetOrd.Add(ord);
                foreach (var ord in KiAktorsveipRegler.FinnRolleord(n.Tekst!)) rolleord.Add(ord);
                foreach (var (ord, start) in KiAktorsveipRegler.FinnO2(n.Tekst!))
                {
                    if (!o2.TryGetValue(ord, out var l)) o2[ord] = l = [];
                    if (l.All(x => x.RettskildeId != n.RettskildeId)) l.Add(new KiOpprettelse(n.RettskildeId, n.Eid, "O2", Utdrag(n.Tekst!, start)));
                }
            }
            foreach (var f in KiAktorsveipRegler.FinnKandidater(n.Tekst!))
            {
                var nokkel = KiAktorsveipRegler.Nokkel(f.Grunnform);
                if (!navn.TryGetValue(nokkel, out var d)) navn[nokkel] = d = new Navnedata(f.Grunnform);
                d.Forekomster.Add(new KiAktorForekomst(n.RettskildeId, n.Eid, f.Start, f.Lengde, f.Tekst, f.Genitiv, n.ErMerknad));
                if (!f.Genitiv) d.Skrivemater[f.Grunnform] = d.Skrivemater.GetValueOrDefault(f.Grunnform) + 1;
                if (!n.ErMerknad && !d.Opprettelser.ContainsKey(n.RettskildeId) && KiAktorsveipRegler.Opprettelsesregel(n.Tekst!, f) is { } regel)
                {
                    d.Opprettelser[n.RettskildeId] = new KiOpprettelse(n.RettskildeId, n.Eid, regel, Utdrag(n.Tekst!, f.Start));
                }
            }
        }

        LesCachefil();

        // 2. Det kjente.
        var kjente = await ByggKjenteAsync(ct);

        // 3. Historikken til katalogens enheter (navnebytter på samme orgnr).
        var historikk = new Dictionary<string, KiBrregTreff>(StringComparer.Ordinal);
        var katalogOrgnr = await db.Virksomheter
            .Where(v => v.Organisasjonsnummer != null && v.ErstattetAvId == null && v.Livsstatus == null
                        && (v.Forvaltningsniva == null || (v.Forvaltningsniva != "kommune" && v.Forvaltningsniva != "fylkeskommune")))
            .Select(v => v.Organisasjonsnummer!).ToListAsync(ct);

        // 4. Klassifiser hvert navn.
        var utvalg = navn.Values.Where(d => d.Forekomster.Count >= minForekomster).OrderByDescending(d => d.Forekomster.Count).ToList();
        var sok = new Dictionary<string, (IReadOnlyList<KiBrregTreff>? Treff, string? Feil)>(StringComparer.Ordinal);
        foreach (var d in utvalg)
        {
            var nokkel = KiAktorsveipRegler.Nokkel(d.Navn);
            var forelopig = KiAktorsveipRegler.Klassifiser(d.Navn, kjente, null, null, []);
            if (forelopig.Klasse is KiAktorklasse.Kjent or KiAktorklasse.IkkeAktor) continue; // avgjort av katalogen eller D1: ikke slått opp
            sok[nokkel] = await SokAsync(d.Navn, ct);
            foreach (var t in sok[nokkel].Treff ?? []) historikk.TryAdd(t.Orgnr, t);
        }
        if (sok.Values.Any(s => s.Treff is { Count: > 0 } || s.Feil is null))
        {
            foreach (var orgnr in katalogOrgnr.Where(o => !historikk.ContainsKey(o)))
            {
                if (await HentEnhetAsync(orgnr, ct) is { } t) historikk[orgnr] = t;
            }
        }

        SkrivCachefil();
        // [Ny, oppfølgeren] Bevisene for sammenslåinger (endringsformelen) for alle navn; Klassifiser bruker dem bare når ingen enhet har navnet.
        var titler = kilder.ToDictionary(k => k.Key, k => k.Value.Tittel);
        var sammenslaing = FinnSammenslaing(utvalg, kjente, endringer, titler,
            kilder.ToDictionary(k => k.Key, k => KiAktorsveipRegler.DatoFraEli(k.Value.Eli)));
        var klassifisert = new List<(Navnedata Data, KiAktorKlassifisering K)>();
        foreach (var d in utvalg)
        {
            var nokkel = KiAktorsveipRegler.Nokkel(d.Navn);
            var (treff, feil) = sok.TryGetValue(nokkel, out var s) ? s : (null, null);
            var sist = d.Forekomster.Select(f => f.RettskildeId).Distinct()
                .Select(id => kilder.TryGetValue(id, out var k) ? KiAktorsveipRegler.DatoFraEli(k.Eli) : null).Max();
            var opprettelser = d.Opprettelser.Values
                .Concat(KiAktorsveipRegler.UbestemteFormer(d.Navn).SelectMany(u => o2.GetValueOrDefault(u) ?? []))
                .GroupBy(o => o.RettskildeId).Select(g => g.First()).ToList();
            var bevis = sammenslaing.FirstOrDefault(x => x.Navn == d.Navn && x.NyVirksomhetId is not null);
            if (bevis is not null) bevis = bevis with { Flertall = await StaarIFlertallAsync(d.Navn, ct) };
            var ubestemte = KiAktorsveipRegler.UbestemteFormer(d.Navn).ToList();
            var perEnhet = ubestemte.Any(perEnhetOrd.Contains);
            var rolle = ubestemte.Any(rolleord.Contains);
            klassifisert.Add((d, KiAktorsveipRegler.Klassifiser(d.Navn, kjente, treff, feil, historikk.Values, sist, opprettelser, bevis, perEnhet, rolle)));
        }

        // 6. Skriv.
        var skrivinger = new Dictionary<string, int>();
        var navnerader = new List<KiAktorNavn>();
        var koblet = new Dictionary<string, int>();
        await using var tx = skriv && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        // b skrives før c, så en enhet som både er ny (b) og har et utgått navn (c), opprettes én gang og får den gjeldende navneformen.
        var rekkefolge = new[] { KiAktorklasse.NyBrreg, KiAktorklasse.Kjent, KiAktorklasse.UtgattNavn, KiAktorklasse.IkkeAktor, KiAktorklasse.Tvetydig };
        var nyeOrgnr = klassifisert.Where(x => x.K.Treff is not null && x.K.Regel == "B1").Select(x => x.K.Treff!.Orgnr).ToHashSet();
        foreach (var (d, k) in klassifisert.OrderBy(x => Array.IndexOf(rekkefolge, x.K.Klasse)).ThenByDescending(x => x.Data.Forekomster.Count))
        {
            var rad = new KiAktorNavn(d.Navn, d.Forekomster.Count, d.Forekomster.Select(f => f.RettskildeId).Distinct().Count(), k.Klasse, k.Regel, k.Grunn)
            {
                Orgnr = k.Treff?.Orgnr, Registernavn = k.Treff?.Navn, VirksomhetId = k.VirksomhetId, GeneriskNavneform = k.GeneriskNavneform,
                Forvaltningsniva = k.Regel == "B1" ? Forvaltningsnivaa(k.Treff!.Orgform) : null,
                Navneform = EnSkrivemate(d),
            };
            switch (k.Klasse)
            {
                case KiAktorklasse.NyBrreg when k.Regel == "B2":
                    await SkrivNyUtenOrgnrAsync(d, k, rad, skriv, bruker, titler, ct);
                    break;
                case KiAktorklasse.UtgattNavn when k.Regel == "C3":
                    await SkrivUtgattGeneriskAsync(d, k, rad, skriv, bruker, ct);
                    break;
                case KiAktorklasse.UtgattNavn when k.Regel == "C2":
                    await SkrivSammenslaingAsync(d, k, rad, skriv, bruker, ct);
                    break;
                case KiAktorklasse.NyBrreg:
                    await SkrivNyAsync(d, k, rad, skriv, bruker, kilder.ToDictionary(x => x.Key, x => (x.Value.Tittel, x.Value.Kildetype, x.Value.Importrolle)), koblet, ct);
                    break;
                case KiAktorklasse.Kjent when k.Regel is "A1" or "A4" && k.VirksomhetId is { } vid:
                    await SkrivNavneformForKjentAsync(d, vid, rad, skriv, bruker, kilder.ToDictionary(x => x.Key, x => (x.Value.Tittel, x.Value.Kildetype, x.Value.Importrolle)), ct);
                    break;
                case KiAktorklasse.UtgattNavn:
                    await SkrivUtgattAsync(d, k, rad, skriv, bruker, nyeOrgnr, ct);
                    break;
                case KiAktorklasse.IkkeAktor:
                    await AvvisVentendeAsync(d, k, rad, skriv, ct);
                    break;
            }
            // [ENDRET, oppfølgeren] «finnes» og «flere-skrivemater» er ikke skrivinger: de står på raden, men ikke i tellingen, så en ny kjøring gir
            // en tom `skrivinger` (C1 vurderes nå på nytt hver gang og gir «finnes» for det som alt er skrevet).
            foreach (var s in rad.Skrevet.Where(s => s is not ("finnes" or "flere-skrivemater")))
            {
                skrivinger[s.Split(' ')[0]] = skrivinger.GetValueOrDefault(s.Split(' ')[0]) + 1;
            }
            navnerader.Add(rad);
        }
        // [Ny, oppfølgeren] Rettingene etter juristrunde 1 (G1, J1, J2). Idempotente: det som alt er rettet, telles ikke.
        // [ENDRET, KI-sveip på de prioriterte lovene, prosjekteierens avgjørelse 2026-12-08] Rettingene og tilbaketrekkingen gjelder hele korpuset, og
        // tilbaketrekkingen ser bare navnene i utvalget. Et avgrenset sveip (bareRettskilder) ville derfor trukket tilbake B2- og C2-aktører fra
        // andre lover. Avgrenset gjør sveipet ingen av delene; de kjøres i det fulle sveipet.
        var rettinger = bareRettskilder is null ? await KjorRettingerAsync(skriv, bruker, ct) : [];
        // [Ny, avgjørelsen på #542] Sveipets egne aktører fra B2 og C2 som reglene ikke lenger gir, trekkes tilbake (avvist, ikke slettet).
        if (bareRettskilder is null) rettinger.AddRange(await TrekkEgneAktorerAsync(
            klassifisert.Where(x => x.K.Regel == "B2").Select(x => x.Data.Navn).ToHashSet(StringComparer.OrdinalIgnoreCase),
            klassifisert.Where(x => x.K.Regel == "C2").Select(x => x.Data.Navn).ToHashSet(StringComparer.OrdinalIgnoreCase), skriv, bruker, ct));
        foreach (var r in rettinger) skrivinger["retting"] = skrivinger.GetValueOrDefault("retting") + 1;
        if (tx is not null) await tx.CommitAsync(ct);

        var rapport = new KiAktorsveipRapport(skriv, rettskilderMedTekst.Count, noder, utvalg.Count, utvalg.Sum(d => d.Forekomster.Count))
        {
            NavnPerKlasse = KiAktorklasse.Alle.ToDictionary(c => c, c => navnerader.Count(r => r.Klasse == c)),
            ForekomsterPerKlasse = KiAktorklasse.Alle.ToDictionary(c => c, c => navnerader.Where(r => r.Klasse == c).Sum(r => r.Forekomster)),
            NavnPerRegel = navnerader.GroupBy(r => r.Regel).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count()),
            NyePerForvaltningsniva = navnerader.Where(r => r.Klasse == KiAktorklasse.NyBrreg)
                .GroupBy(r => r.Forvaltningsniva ?? "ikke satt").ToDictionary(g => g.Key, g => g.Count()),
            BrregOppslag = _oppslag,
            BrregFraCache = _fraCache,
            Skrivinger = skrivinger,
            Nye = navnerader.Where(r => r.Klasse == KiAktorklasse.NyBrreg).ToList(),
            Utgatte = navnerader.Where(r => r.Klasse == KiAktorklasse.UtgattNavn).ToList(),
            IkkeAktorer = navnerader.Where(r => r.Klasse == KiAktorklasse.IkkeAktor).ToList(),
            Tvetydige = navnerader.Where(r => r.Klasse == KiAktorklasse.Tvetydig).ToList(),
            Kjente = navnerader.Where(r => r.Klasse == KiAktorklasse.Kjent).ToList(),
            Sammenslaing = sammenslaing,
            GodkjenteKoblet = koblet,
            Rettinger = rettinger,
        };
        return rapport;
    }

    /// <summary>docs/20 §7.2: bare KOMM og FYLK gir et forvaltningsnivå. Alt annet er NULL og settes av et menneske.</summary>
    public static string? Forvaltningsnivaa(string? orgform) => orgform switch { "KOMM" => "kommune", "FYLK" => "fylkeskommune", _ => null };

    /// <summary>Skrivemåten loven bruker, når det bare er én (docs/33 §5.8: flere skrivemåter gir ingen navneform).</summary>
    private static string? EnSkrivemate(Navnedata d) => d.Skrivemater.Count == 1 ? d.Skrivemater.Keys.First()
        : d.Skrivemater.Count == 0 ? d.Navn : null;

    private async Task<KiAktorKjente> ByggKjenteAsync(CancellationToken ct)
    {
        var k = new KiAktorKjente();
        // [ENDRET, avgjørelsen på #542] Avviste aktører er ikke kjent, og sveipets egne B2- og C2-aktører som ingen har vurdert, vurderes på nytt hver
        // gang (samme grunn som de utgåtte navneformene under): da kan et forslag reglene ikke lenger gir, trekkes tilbake.
        var aktorer = await db.Virksomheter.Where(v => v.ErstattetAvId == null && v.Godkjenning != Strukturkanter.Avvist
                && !((v.OppdagelsesKilde == KildeOpprettelse || v.OppdagelsesKilde == KildeSammenslaing) && v.Godkjenning == Strukturkanter.MaskineltForeslatt))
            .Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer }).ToListAsync(ct);
        foreach (var v in aktorer)
        {
            k.Aktorer.TryAdd(KiAktorsveipRegler.Nokkel(v.Navn), (v.Id, "registernavn"));
            if (v.Organisasjonsnummer is { } o) k.Orgnr.TryAdd(o, v.Id);
        }
        // [ENDRET, oppfølgeren] Sveipets egne utgåtte navneformer som ingen har vurdert, er ikke «kjent»: de klassifiseres på nytt hver gang, så et
        // forslag reglene ikke lenger gir (Pasientskadenemnda etter B2), kan trekkes tilbake. Gir reglene det samme, skriver C1 ingenting («finnes»).
        var former = await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.Godkjenning != Strukturkanter.Avvist
                && b.Entitetsstatus != "arkivert"
                && !(b.OppdagelsesKilde == KildeUtgatt && b.Godkjenning == Strukturkanter.MaskineltForeslatt))
            .Select(b => new { b.Term, b.VirksomhetReferanseId, b.Navneformgrunn }).ToListAsync(ct);
        var levende = aktorer.Select(a => a.Id).ToHashSet();
        foreach (var f in former)
        {
            if (f.Navneformgrunn == "generisk") k.Generiske.Add(KiAktorsveipRegler.Nokkel(f.Term));
            else if (f.VirksomhetReferanseId is { } vid && levende.Contains(vid)) k.Aktorer.TryAdd(KiAktorsveipRegler.Nokkel(f.Term), (vid, "navneform"));
        }
        var nodebegreper = await db.Begreper.Where(b => b.Entitetsstatus == "gjeldende" && b.Godkjenning != Strukturkanter.Avvist
                && (b.Begrepskategori == "klasse" || b.Begrepskategori == "rolle" || b.Begrepskategori == "omrade" || b.Begrepskategori == "gruppe"))
            .Select(b => new { b.Term, b.Begrepskategori }).ToListAsync(ct);
        foreach (var b in nodebegreper) k.Nodebegreper.TryAdd(KiAktorsveipRegler.Nokkel(b.Term), b.Begrepskategori!);
        return k;
    }

    // ---------------------------------------------------------------- Enhetsregisteret (høflig: cache og pause)

    private async Task<(IReadOnlyList<KiBrregTreff>? Treff, string? Feil)> SokAsync(string navn, CancellationToken ct)
    {
        var nokkel = KiAktorsveipRegler.Nokkel(navn);
        if (Sokecache.TryGetValue(nokkel, out var c)) { _fraCache++; return (c.Treff, null); }
        await VentAsync(ct);
        var (enheter, feil) = await brreg.SokMedFeilAsync(navn, 100, ct);
        _oppslag++;
        if (feil is not null) return (null, feil); // en feil caches aldri (docs/31 §3)
        var treff = enheter.Select(KiBrregTreff.Fra).ToList();
        Sokecache[nokkel] = (treff, DateTimeOffset.UtcNow);
        return (treff, null);
    }

    private async Task<KiBrregTreff?> HentEnhetAsync(string orgnr, CancellationToken ct)
    {
        if (Enhetcache.TryGetValue(orgnr, out var c)) { _fraCache++; return c; }
        await VentAsync(ct);
        var (enhet, feil) = await brreg.HentHovedenhetMedFeilAsync(orgnr, ct);
        _oppslag++;
        if (feil is not null && !feil.StartsWith("HTTP 404", StringComparison.Ordinal) && !feil.StartsWith("HTTP 410", StringComparison.Ordinal)) return null;
        var t = enhet is null ? null : KiBrregTreff.Fra(enhet);
        Enhetcache[orgnr] = t;
        return t;
    }

    private static async Task VentAsync(CancellationToken ct)
    {
        await Port.WaitAsync(ct);
        try
        {
            var vent = _sisteKall + Pause - DateTimeOffset.UtcNow;
            if (vent > TimeSpan.Zero) await Task.Delay(vent, ct);
            _sisteKall = DateTimeOffset.UtcNow;
        }
        finally { Port.Release(); }
    }

    /// <summary>Tømmer cachen (tester).</summary>
    public static void TomCache() { Sokecache.Clear(); Enhetcache.Clear(); }

    /// <summary>[Ny, KI-aktørsveipet] Valgfri fil for cachen (konfig <c>RegelIde:KiAktorsveip:Cachefil</c>, ingen standard), så en omstart av API-et
    /// ikke gir nye oppslag for de samme navnene. Bare ekte svar ligger i cachen (en feil caches aldri).</summary>
    public static string? Cachefil { get; set; }

    private sealed record CacheFil(Dictionary<string, List<KiBrregTreff>> Sok, Dictionary<string, KiBrregTreff?> Enheter);

    private static void LesCachefil()
    {
        if (Cachefil is null || !File.Exists(Cachefil) || !Sokecache.IsEmpty) return;
        var c = System.Text.Json.JsonSerializer.Deserialize<CacheFil>(File.ReadAllText(Cachefil));
        foreach (var (k, v) in c?.Sok ?? []) Sokecache[k] = (v, DateTimeOffset.UtcNow);
        foreach (var (k, v) in c?.Enheter ?? []) Enhetcache[k] = v;
    }

    private static void SkrivCachefil()
    {
        if (Cachefil is null) return;
        File.WriteAllText(Cachefil, System.Text.Json.JsonSerializer.Serialize(new CacheFil(
            Sokecache.ToDictionary(x => x.Key, x => x.Value.Treff.ToList()), Enhetcache.ToDictionary(x => x.Key, x => x.Value))));
    }

    // ---------------------------------------------------------------- Skrivingen

    /// <summary>Forekomsten som blir navneformens kilde: der skrivemåten står ordrett (ikke genitiv), i rettskilden med flest forekomster, en
    /// primær lov foran en forskrift, første forekomst. Samme regel som navneformforslagene i #385.</summary>
    private static KiAktorForekomst? VelgKilde(Navnedata d, string form, IReadOnlyDictionary<Guid, (string Tittel, string Kildetype, string Importrolle)> kilder) =>
        d.Forekomster.Where(f => !f.Genitiv && !f.Merknad && f.Tekst == form)
            .GroupBy(f => f.RettskildeId)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => kilder.TryGetValue(g.Key, out var k) && k.Importrolle == "primaer" ? 0 : 1)
            .ThenBy(g => kilder.TryGetValue(g.Key, out var k) && k.Kildetype == "Lov" ? 0 : 1)
            .ThenBy(g => g.Key)
            .Select(g => g.First()).FirstOrDefault();

    private async Task SkrivNyAsync(Navnedata d, KiAktorKlassifisering k, KiAktorNavn rad, bool skriv, string bruker,
        IReadOnlyDictionary<Guid, (string Tittel, string Kildetype, string Importrolle)> kilder, Dictionary<string, int> koblet, CancellationToken ct)
    {
        var t = k.Treff!;
        if (await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == t.Orgnr, ct)) { rad.Skrevet.Add("finnes"); return; }
        rad.Skrevet.Add("aktor");
        var form = rad.Navneform;
        var kilde = form is null ? null : VelgKilde(d, form, kilder);
        if (form is not null && kilde is not null) rad.Skrevet.Add("navneform");
        var godkjente = await GodkjenteUtenAktorAsync(d, ct);
        if (godkjente.Count > 0) rad.Skrevet.Add($"koblet {godkjente.Count}");
        if (!skriv) return;

        var v = new Virksomhet
        {
            Id = Guid.NewGuid(),
            Navn = t.Navn, // [LÅST, #158] registernavnet rått
            Organisasjonsnummer = t.Orgnr,
            OrganisasjonsformKode = t.Orgform,
            Sektorkode = t.Sektor,
            Forvaltningsniva = Forvaltningsnivaa(t.Orgform), // docs/20 §7.2
            Aktortype = Nodetyper.UtledAktortypeAutomatisk(t.Orgform, forvaltningsniva: null),
            OverordnetEnhetId = t.Overordnet is { } mor
                ? await db.Virksomheter.Where(x => x.Organisasjonsnummer == mor).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct) : null,
            SistBrregSynkronisert = DateOnly.FromDateTime(DateTime.UtcNow),
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true,
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = KildeNyAktor,
        };
        db.Virksomheter.Add(v);
        if (!string.IsNullOrWhiteSpace(t.Hjemmeside))
        {
            db.VirksomhetNettsider.Add(new VirksomhetNettsideEntitet { Id = Guid.NewGuid(), VirksomhetId = v.Id, Url = t.Hjemmeside, Type = "Hovedside" });
        }
        var p = ProveniensHjelper.NyRad("virksomhet", v.Id, virksomhetId: null, "opprettet", bruker);
        db.Proveniens.Add(p);
        await db.SaveChangesAsync(ct);
        rad.Skrevet[0] = "opprettet";

        BegrepEntitet? navneform = null;
        if (form is not null && kilde is not null)
        {
            var tittel = kilder.TryGetValue(kilde.RettskildeId, out var kt) ? kt.Tittel : "rettskilden";
            navneform = NyNavneform(v.Id, form, "gjeldende", kilde, Strukturkanter.Tekstfunn,
                $"Maskinelt forslag fra KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07), ikke vurdert av et menneske. Navnet står ordrett i "
                + $"{tittel} ({kilde.Eid}) og {d.Forekomster.Count} ganger i {rad.Rettskilder} rettskilder. Bestemmelsen er der navnet står, ikke "
                + $"nødvendigvis der aktøren opprettes; den er ikke søkt. Aktøren er {t.Orgnr} {t.Navn} i Enhetsregisteret (regel {k.Regel}).",
                KildeNavneform, bruker);
            db.Begreper.Add(navneform);
            db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", navneform.Id, virksomhetId: null, "foreslatt", bruker));
            await db.SaveChangesAsync(ct);
            rad.VirksomhetId = v.Id;
        }
        if (navneform is not null && godkjente.Count > 0)
        {
            koblet[d.Navn] = await KoblGodkjenteAsync(godkjente, navneform, bruker, ct);
        }
    }

    private static BegrepEntitet NyNavneform(Guid virksomhetId, string term, string? grunn, KiAktorForekomst kilde, string kunnskapsstatus,
        string begrunnelse, string oppdagelsesKilde, string bruker) => new()
    {
        Id = Guid.NewGuid(),
        Begrepskategori = "virksomhet",
        VirksomhetReferanseId = virksomhetId,
        Navneformgrunn = grunn,
        Term = term,
        Status = "publisert",
        LovkildeId = kilde.RettskildeId,
        LovreferanseEid = kilde.Eid,
        Kunnskapsstatus = kunnskapsstatus,
        Begrunnelse = begrunnelse,
        Godkjenning = Strukturkanter.MaskineltForeslatt,
        OppdagelsesKilde = oppdagelsesKilde,
        OpprettetAv = bruker,
        OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    /// <summary>a via registernavnet eller orgnr: aktøren finnes, men lovens skrivemåte er ikke en navneform. Den registreres som forslag (samme
    /// regel som navnetreffene i #385, AC3): bare en egennavnform, ikke en skrivemåte et menneske har avvist, grunn «gjeldende» bare når aktøren
    /// mangler en.</summary>
    private async Task SkrivNavneformForKjentAsync(Navnedata d, Guid virksomhetId, KiAktorNavn rad, bool skriv, string bruker,
        IReadOnlyDictionary<Guid, (string Tittel, string Kildetype, string Importrolle)> kilder, CancellationToken ct)
    {
        var form = rad.Navneform;
        if (form is null || !AktoridentitetTjeneste.ErEgennavnform(form) || form.All(c => !char.IsLetter(c) || char.IsUpper(c))) return;
        var former = await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == virksomhetId)
            .Select(b => new { b.Term, b.Navneformgrunn, b.Godkjenning, b.Entitetsstatus }).ToListAsync(ct);
        if (former.Any(f => f.Term == form)) return; // finnes (også avvist: maskinen gjentar ikke)
        var kilde = VelgKilde(d, form, kilder);
        if (kilde is null) return;
        rad.Skrevet.Add("navneform");
        if (!skriv) return;
        var harGjeldende = former.Any(f => f.Navneformgrunn == "gjeldende" && f.Godkjenning != Strukturkanter.Avvist && f.Entitetsstatus == "gjeldende");
        var v = await db.Virksomheter.FirstAsync(x => x.Id == virksomhetId, ct);
        var tittel = kilder.TryGetValue(kilde.RettskildeId, out var kt) ? kt.Tittel : "rettskilden";
        var nf = NyNavneform(virksomhetId, form, harGjeldende ? null : "gjeldende", kilde,
            form.Equals(v.Navn, StringComparison.Ordinal) ? Strukturkanter.Tekstfunn : Strukturkanter.Normalisering,
            $"Maskinelt forslag fra KI-aktørsveipet, ikke vurdert av et menneske. Aktøren ({v.Navn}) står som «{form}» i {tittel} ({kilde.Eid}). "
            + $"Regel {rad.Regel}: samme ord uten skille på store og små bokstaver, hele ord.", KildeNavneform, bruker);
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
    }

    /// <summary>c: det historiske navnet blir en utgått navneform på enheten, med registeret som kilde utenfor korpus. Er enheten ikke i
    /// katalogen, opprettes den først som maskinelt forslag (uten gjeldende navneform: registernavnet normaliseres aldri uten en tekst).</summary>
    private async Task SkrivUtgattAsync(Navnedata d, KiAktorKlassifisering k, KiAktorNavn rad, bool skriv, string bruker,
        IReadOnlySet<string> nyeOrgnr, CancellationToken ct)
    {
        var t = k.Treff!;
        var form = rad.Navneform ?? d.Navn;
        var vid = await db.Virksomheter.Where(v => v.Organisasjonsnummer == t.Orgnr).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
        if (vid is { } finnes && await db.Begreper.AnyAsync(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == finnes && b.Term == form, ct))
        {
            rad.Skrevet.Add("finnes");
            return;
        }
        if (vid is null && !nyeOrgnr.Contains(t.Orgnr)) rad.Skrevet.Add("aktor"); // en b i samme kjøring oppretter den
        rad.Skrevet.Add("utgatt");
        if (!skriv) return;
        if (vid is null)
        {
            var v = new Virksomhet
            {
                Id = Guid.NewGuid(), Navn = t.Navn, Organisasjonsnummer = t.Orgnr, OrganisasjonsformKode = t.Orgform, Sektorkode = t.Sektor,
                Forvaltningsniva = Forvaltningsnivaa(t.Orgform), Aktortype = Nodetyper.UtledAktortypeAutomatisk(t.Orgform, forvaltningsniva: null),
                OverordnetEnhetId = t.Overordnet is { } mor
                    ? await db.Virksomheter.Where(x => x.Organisasjonsnummer == mor).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct) : null,
                SistBrregSynkronisert = DateOnly.FromDateTime(DateTime.UtcNow), OpprettetTidspunkt = DateTimeOffset.UtcNow, Aktiv = true,
                Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = KildeNyAktor,
            };
            db.Virksomheter.Add(v);
            db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", v.Id, virksomhetId: null, "opprettet", bruker));
            vid = v.Id;
        }
        var h = k.HistorisktNavn!;
        var nf = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            Begrepskategori = "virksomhet",
            VirksomhetReferanseId = vid,
            Navneformgrunn = "utgatt",
            Term = form,
            Status = "publisert",
            Kunnskapsstatus = Strukturkanter.EksterntDokumentert,
            KildeUtenforKorpusType = "register",
            KildeUtenforKorpusDokumentasjon = "sekundaer",
            KildeUtenforKorpusTekst = $"Enhetsregisteret: «{h.Navn}» er et tidligere navn på {t.Orgnr} {t.Navn} (registrert {h.FraDato?[..10] ?? "?"} til "
                + $"{h.TilDato?[..10] ?? "?"}).",
            KildeUtenforKorpusLenker = [t.Url],
            Begrunnelse = $"Maskinelt forslag fra KI-aktørsveipet, ikke vurdert av et menneske. «{form}» står {d.Forekomster.Count} ganger i "
                + $"{rad.Rettskilder} rettskilder. Regel C1: eksakt tidligere navn på én enhet i Enhetsregisteret. Datoene er registreringsdatoene i "
                + "registeret, ikke vedtaksdatoer, og er derfor ikke satt som gyldighet. Et navnebytte er samme aktør (docs/33 §5.9).",
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = KildeUtgatt,
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        rad.VirksomhetId = vid.Value;
    }

    /// <summary>d: ventende navnekandidater med navnet (også genitiv) avvises av maskinen (<c>behandlet_av</c> NULL, CLAUDE.md §9) med regelen
    /// som begrunnelse. Godkjente og avviste røres ikke.</summary>
    private async Task AvvisVentendeAsync(Navnedata d, KiAktorKlassifisering k, KiAktorNavn rad, bool skriv, CancellationToken ct)
    {
        var former = new[] { d.Navn.ToLower(), d.Navn.ToLower() + "s" };
        var ventende = await db.Navnekandidater.Where(n => n.Status == "Venter" && former.Contains(n.ForeslattTekst.ToLower())).ToListAsync(ct);
        if (ventende.Count == 0) return;
        rad.Skrevet.Add($"avvist {ventende.Count}");
        if (!skriv) return;
        foreach (var n in ventende)
        {
            n.Status = "Avvist";
            n.BehandletAv = null;
            n.BehandletTidspunkt = DateTimeOffset.UtcNow;
            n.AvvisningBegrunnelse = $"Ikke en aktør (KI-aktørsveipet, regel {k.Regel}): {k.Grunn}";
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Punkt 3: navnekandidater med status Godkjent og navnet, der spennet ikke er tagget mot en aktørs navneform (ingen tagg, eller en
    /// tagg mot en generisk navneform med samme ord).</summary>
    private async Task<List<(NavnekandidatEntitet Kandidat, TekstTaggEntitet? Tagg)>> GodkjenteUtenAktorAsync(Navnedata d, CancellationToken ct)
    {
        var lower = d.Navn.ToLower();
        var kandidater = await db.Navnekandidater.Where(n => n.Status == "Godkjent" && n.ForeslattTekst.ToLower() == lower).ToListAsync(ct);
        var ut = new List<(NavnekandidatEntitet, TekstTaggEntitet?)>();
        foreach (var n in kandidater)
        {
            var tagger = await db.TekstTagger.Where(t => t.RettskildeId == n.RettskildeId && t.NodeEid == n.NodeEid && t.StartOffset == n.StartOffset
                && t.Entitetsstatus == "gjeldende").ToListAsync(ct);
            var refIder = tagger.Where(t => t.RefId != null).Select(t => t.RefId!.Value).ToList();
            var refs = await db.Begreper.Where(b => refIder.Contains(b.Id)).Select(b => new { b.Id, b.Navneformgrunn, b.VirksomhetReferanseId, b.Term })
                .ToListAsync(ct);
            if (refs.Any(r => r.VirksomhetReferanseId != null)) continue; // alt koblet til en aktør
            var generisk = tagger.FirstOrDefault(t => refs.Any(r => r.Id == t.RefId && r.Navneformgrunn == "generisk" && r.Term.ToLower() == lower));
            if (tagger.Any(t => t.RefId != null) && generisk is null) continue; // tagget mot noe annet: røres ikke
            ut.Add((n, generisk));
        }
        return ut;
    }

    /// <summary>Kobler de godkjente kandidatene til den nye navneformen: en tagg mot den generiske navneformen med samme ord flyttes (den gamle
    /// referansen står i proveniensen), ellers tagges spennet. Den generiske navneformen slettes ikke (et menneskes valg; se rapporten).</summary>
    private async Task<int> KoblGodkjenteAsync(List<(NavnekandidatEntitet Kandidat, TekstTaggEntitet? Tagg)> godkjente, BegrepEntitet navneform, string bruker,
        CancellationToken ct)
    {
        var antall = 0;
        foreach (var (n, tagg) in godkjente)
        {
            if (tagg is not null)
            {
                var gammel = tagg.RefId;
                tagg.RefId = navneform.Id;
                var p = ProveniensHjelper.NyRad("tekst_tagg", tagg.Id, tagg.VirksomhetId, "endret", bruker);
                p.KildeReferanserJson = System.Text.Json.JsonSerializer.Serialize(
                    new { forrige_ref_id = gammel, grunn = "KI-aktørsveipet: koblet fra generisk navneform til ny aktør" });
                db.Proveniens.Add(p);
                antall++;
                continue;
            }
            var tekst = await db.RettskildeNoder.Where(x => x.RettskildeId == n.RettskildeId && x.Eid == n.NodeEid && x.Entitetsstatus == "gjeldende")
                .Select(x => x.Tekst).FirstOrDefaultAsync(ct);
            if (tekst is null || n.EndOffset > tekst.Length) continue;
            var ident = new AktoridentitetTjeneste(db, tekstTagger, oppslag);
            var (utfall, _) = await ident.TaggForekomstAsync(n.RettskildeId, n.NodeEid, tekst, n.StartOffset, n.EndOffset, navneform.Id, bruker, ct);
            if (utfall == AktoridentitetTjeneste.TaggUtfall.Opprettet) antall++;
        }
        await db.SaveChangesAsync(ct);
        return antall;
    }

    private static List<KiAktorSammenslaing> FinnSammenslaing(List<Navnedata> utenTreff, KiAktorKjente kjente,
        List<(string Gammel, string Ny, Guid RettskildeId, string Eid)> endringer, Dictionary<Guid, string> titler, Dictionary<Guid, DateOnly?> datoer)
    {
        // Nøkkelen er det gamle ordet, og uten genitiv-s («Stiftelsestilsynets» → «Stiftelsestilsynet»).
        var perGammel = endringer
            .SelectMany(e => (e.Gammel.EndsWith('s') ? new[] { e.Gammel, e.Gammel[..^1] } : [e.Gammel]).Select(g => (Nokkel: KiAktorsveipRegler.Nokkel(g), E: e)))
            .GroupBy(x => x.Nokkel).ToDictionary(g => g.Key, g => g.Select(x => x.E).ToList());
        var ut = new List<KiAktorSammenslaing>();
        foreach (var d in utenTreff)
        {
            if (!perGammel.TryGetValue(KiAktorsveipRegler.Nokkel(d.Navn), out var liste)) continue;
            foreach (var e in liste)
            {
                // Etterfølgeren må være en kjent aktør, også i genitiv («Statens vegvesens»). Ellers gjettes den ikke.
                var vid = kjente.Aktorer.TryGetValue(KiAktorsveipRegler.Nokkel(e.Ny), out var a) ? a.VirksomhetId
                    : e.Ny.EndsWith('s') && kjente.Aktorer.TryGetValue(KiAktorsveipRegler.Nokkel(e.Ny[..^1]), out var ag) ? ag.VirksomhetId : (Guid?)null;
                ut.Add(new KiAktorSammenslaing(d.Navn, d.Forekomster.Count, e.Ny, vid, e.RettskildeId, e.Eid, titler.GetValueOrDefault(e.RettskildeId) ?? "",
                    datoer.GetValueOrDefault(e.RettskildeId)));
            }
        }
        return ut.GroupBy(s => (s.Navn, s.NyttNavn)).Select(g => g.First()).OrderByDescending(s => s.Forekomster).ToList();
    }

    // ---------------------------------------------------------------- Oppfølgeren (prosjekteierens avgjørelse 2026-12-07)

    private static string Utdrag(string tekst, int start)
    {
        var fra = Math.Max(0, start - 60);
        var til = Math.Min(tekst.Length, start + 160);
        return (fra > 0 ? "…" : "") + tekst[fra..til].Replace('\n', ' ') + (til < tekst.Length ? "…" : "");
    }

    /// <summary>Trekker tilbake sveipets egne utgåtte navneformer med dette ordet som ingen har vurdert (et menneskes valg røres ikke): godkjenning
    /// avvist og entitetsstatus arkivert (§5.8), med grunnen. Gir antallet.</summary>
    private async Task<int> TrekkUtgattAsync(string term, string grunn, bool skriv, string bruker, CancellationToken ct)
    {
        var egne = await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.OppdagelsesKilde == KildeUtgatt
            && b.Godkjenning == Strukturkanter.MaskineltForeslatt && b.Entitetsstatus == "gjeldende" && b.Term == term).ToListAsync(ct);
        if (!skriv) return egne.Count;
        foreach (var b in egne)
        {
            b.Godkjenning = Strukturkanter.Avvist;
            b.Entitetsstatus = "arkivert";
            b.AvvisningBegrunnelse = grunn;
            b.SistEndretAv = bruker;
            b.SistEndretTidspunkt = DateTimeOffset.UtcNow;
            db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "avvist", bruker));
        }
        await db.SaveChangesAsync(ct);
        return egne.Count;
    }

    /// <summary>B2: aktøren uten orgnr, med lovens skrivemåte som navn og gjeldende navneform, og hjemmel i bestemmelsen som oppretter den
    /// (<c>tekstfunn</c> når navnet står ordrett der, O1/O3; <c>normalisering</c> når bestemmelsen har navnet i ubestemt form, O2). Begge
    /// <c>maskinelt_foreslatt</c>. Forvaltningsnivå og aktørtype settes ikke (docs/20 §7.2).</summary>
    private async Task SkrivNyUtenOrgnrAsync(Navnedata d, KiAktorKlassifisering k, KiAktorNavn rad, bool skriv, string bruker,
        IReadOnlyDictionary<Guid, string> titler, CancellationToken ct)
    {
        var o = k.Opprettelse!;
        var form = rad.Navneform;
        if (form is null) { rad.Skrevet.Add("flere-skrivemater"); return; }
        if (await db.Virksomheter.AnyAsync(v => v.OppdagelsesKilde == KildeOpprettelse && v.Navn == form, ct))
        {
            rad.Skrevet.Add("finnes"); // også når den er avvist: maskinen gjentar ikke et forslag som er avvist
            return;
        }
        var trukket = await TrekkUtgattAsync(form, $"Trukket tilbake av KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07): lovteksten oppretter "
            + $"«{form}» som eget organ (regel B2, {o.Regel}), så det er ikke et utgått navn.", skriv, bruker, ct);
        if (trukket > 0) rad.Skrevet.Add($"trukket {trukket}");
        rad.Skrevet.Add("aktor");
        rad.Skrevet.Add("navneform");
        if (!skriv) return;
        var v = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = form, Organisasjonsnummer = null, Forvaltningsniva = null, OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true, Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = KildeOpprettelse,
        };
        db.Virksomheter.Add(v);
        db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", v.Id, virksomhetId: null, "opprettet", bruker));
        var tittel = titler.GetValueOrDefault(o.RettskildeId) ?? "rettskilden";
        var nf = NyNavneform(v.Id, form, "gjeldende", new KiAktorForekomst(o.RettskildeId, o.Eid, 0, 0, form, false),
            o.Regel == "O2" ? Strukturkanter.Normalisering : Strukturkanter.Tekstfunn,
            $"Maskinelt forslag fra KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07), ikke vurdert av et menneske. Regel B2/{o.Regel}: {tittel} "
            + $"({o.Eid}) oppretter eller definerer organet: «{o.Utdrag}»"
            + (o.Regel == "O2" ? $". Bestemmelsen har navnet i ubestemt form; «{form}» er den bestemte formen loven bruker ellers." : ".")
            + " Organet har ingen enhet i Enhetsregisteret.", KildeOpprettelse, bruker);
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        rad.VirksomhetId = v.Id;
    }

    /// <summary>C2: navnet var et annet organ som er gått over i en kjent aktør (prosjekteierens avgjørelse 2026-12-07 (1), som departementene i §5.9):
    /// nedlagt aktør uten orgnr (<c>livsstatus = nedlagt</c>, <c>aktiv = false</c>), navnet som gjeldende navneform med hjemmel i endringsformelen,
    /// og R etterfolger fra etterfølgeren til den nedlagte. Alt <c>maskinelt_foreslatt</c>. Datoene settes ikke: endringsformelen sier når teksten
    /// ble endret, ikke når organet ble nedlagt, og den gjettes ikke.</summary>
    private async Task SkrivSammenslaingAsync(Navnedata d, KiAktorKlassifisering k, KiAktorNavn rad, bool skriv, string bruker, CancellationToken ct)
    {
        var b = k.Sammenslaing!;
        var form = rad.Navneform ?? d.Navn;
        if (await db.Virksomheter.AnyAsync(v => v.OppdagelsesKilde == KildeSammenslaing && v.Navn == form, ct))
        {
            rad.Skrevet.Add("finnes");
            return;
        }
        rad.Skrevet.Add("nedlagt");
        rad.Skrevet.Add("etterfolger");
        if (!skriv) return;
        var v = new Virksomhet
        {
            Id = Guid.NewGuid(), Navn = form, Organisasjonsnummer = null, Aktiv = false, Livsstatus = "nedlagt", OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = KildeSammenslaing,
        };
        db.Virksomheter.Add(v);
        db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", v.Id, virksomhetId: null, "opprettet", bruker));
        var nf = NyNavneform(v.Id, form, "gjeldende", new KiAktorForekomst(b.RettskildeId, b.Eid, 0, 0, form, false), Strukturkanter.Tekstfunn,
            $"Maskinelt forslag fra KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07), ikke vurdert av et menneske. Navnet står ordrett i "
            + $"endringsformelen i «{b.Tittel}» ({b.Eid}), der det endres til «{b.NyttNavn}».", KildeSammenslaing, bruker);
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, "etterfolger", Kantnode.Virksomhet(k.VirksomhetId!.Value),
            Kantnode.Virksomhet(v.Id), HjemmelRettskildeId: b.RettskildeId, HjemmelEid: b.Eid,
            Kommentar: $"Omfang: det endringsformelen sier («{form}» endres til «{b.NyttNavn}»), ikke talt i lovdeler.",
            Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: KantkildeSammenslaing,
            Kunnskapsstatus: Strukturkanter.Fortolkning, Tolkningsargumenter: ["ordlyd", "kontekst_system"],
            Begrunnelse: $"Regel C2 (KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07): «{b.Tittel}» endrer «{form}» til «{b.NyttNavn}» i regelverket. "
                + "At oppgavene gikk over til etterfølgeren, er lest av endringsformelen og sammenhengen (fortolkning); datoen for nedleggelsen står ikke der."),
            bruker, ct);
        rad.VirksomhetId = v.Id;
    }

    /// <summary>
    /// Rettingene etter juristrunde 1 (prosjekteierens avgjørelse 2026-12-07 (3) og (4)). Hver er idempotent og gir en linje i rapporten bare når
    /// noe er (eller ville blitt) endret:
    /// <list type="bullet">
    /// <item><b>G1</b>: en generisk navneform uten tagger med samme ord som en aktørs navneform avvises (et egennavn er ikke en generisk omtale, og
    /// oppslaget blir flertydig så lenge begge finnes, §5.7). Gjelder «utdanningsdirektoratet».</item>
    /// <item><b>J1</b> (juristkort a06): «Forsvarsombudet» er lederen av Ombudsnemnda (forsvarsombudsloven § 7 første ledd: «Stortingets forsvarsombud
    /// (forsvarsombudet)»), ikke nemnda. Navneformen på nemnda avvises, og rollen «forsvarsombudet» opprettes som maskinelt forslag med hjemmel der.</item>
    /// <item><b>J2</b> (juristkort e02): «Polarinstituttet» er kortform for Norsk Polarinstitutt (971022264). Aktøren opprettes fra Enhetsregisteret
    /// når den mangler, med «Norsk Polarinstitutt» som gjeldende navneform der navnet står, og kortformen. Kortformen står bare i merknader, som aldri
    /// er hjemmel (§5.14), så den har ingen hjemmel og ingen kunnskapsstatus.</item>
    /// </list>
    /// </summary>
    private async Task<List<string>> KjorRettingerAsync(bool skriv, string bruker, CancellationToken ct)
    {
        var ut = new List<string>();
        var na = DateTimeOffset.UtcNow;

        // G1
        var aktorformer = (await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null
                && b.Godkjenning != Strukturkanter.Avvist && b.Entitetsstatus == "gjeldende").Select(b => b.Term).ToListAsync(ct))
            .Select(t => t.ToLowerInvariant()).ToHashSet();
        var generiske = await db.Begreper.Where(b => b.Navneformgrunn == "generisk" && b.Entitetsstatus == "gjeldende"
            && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist)).ToListAsync(ct);
        foreach (var g in generiske.Where(g => aktorformer.Contains(g.Term.ToLowerInvariant())))
        {
            if (await db.TekstTagger.AnyAsync(t => t.RefId == g.Id && t.Entitetsstatus == "gjeldende", ct)) continue;
            ut.Add($"G1: generisk navneform «{g.Term}» avvist (ingen tagger; ordet er navneform for en aktør)");
            if (!skriv) continue;
            Avvis(g, "Avvist av KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07 (3)): ordet er et egennavn for en aktør, ikke en generisk omtale, "
                + "og navneformen har ingen tagger.");
        }

        // J1
        const string ombudsnemnda = "971527439";
        var nemnd = await db.Virksomheter.FirstOrDefaultAsync(v => v.Organisasjonsnummer == ombudsnemnda, ct);
        if (nemnd is not null)
        {
            var feil = await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == nemnd.Id && b.Term == "Forsvarsombudet"
                && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist)).ToListAsync(ct);
            foreach (var f in feil)
            {
                ut.Add("J1: navneformen «Forsvarsombudet» på Ombudsnemnda avvist (det er lederrollen)");
                if (skriv) Avvis(f, "Avvist av KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07, juristkort a06): «Forsvarsombudet» er lederen av "
                    + "nemnda (forsvarsombudsloven § 7 første ledd), ikke nemnda. Registrert som rollen «forsvarsombudet».");
            }
        }
        var hjemmel = await db.RettskildeNoder.Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.VirksomhetId == null),
                n => n.RettskildeId, r => r.Id, (n, r) => new { n.RettskildeId, n.Eid, n.Tekst, n.Entitetsstatus, n.ErMerknad })
            .Where(n => n.Entitetsstatus == "gjeldende" && !n.ErMerknad && n.Tekst != null && n.Tekst.Contains("Stortingets forsvarsombud (forsvarsombudet)"))
            .FirstOrDefaultAsync(ct);
        if (hjemmel is not null && !await db.Begreper.AnyAsync(b => b.Begrepskategori == Nodetyper.Rolle && b.Term == "forsvarsombudet"
                && b.Entitetsstatus == "gjeldende", ct))
        {
            ut.Add("J1: rollen «forsvarsombudet» opprettet (forsvarsombudsloven § 7 første ledd)");
            if (skriv)
            {
                var rolle = await new VirksomhetsbegrepTjeneste(db).OpprettGruppebegrepAsync(Nodetyper.Rolle, hjemmel.RettskildeId, "forsvarsombudet", bruker,
                    hjemmel.Eid, ct);
                new Utsagnsgrunnlag
                {
                    Grunnlag = Utsagnsgrunnlag.Hjemmel, HjemmelRettskildeId = hjemmel.RettskildeId, HjemmelEid = hjemmel.Eid,
                    Kunnskapsstatus = Strukturkanter.Tekstfunn, Godkjenning = Strukturkanter.MaskineltForeslatt,
                    Begrunnelse = "Maskinelt forslag fra KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07, juristkort a06): «Ett av medlemmene "
                        + "oppnevnes til Stortingets forsvarsombud (forsvarsombudet) og er leder av nemnda.»",
                }.SkrivTil(rolle, KildeRetting);
                rolle.SistEndretAv = bruker;
                rolle.SistEndretTidspunkt = na;
                await db.SaveChangesAsync(ct);
            }
        }

        // J2
        const string polar = "971022264";
        var np = await db.Virksomheter.FirstOrDefaultAsync(v => v.Organisasjonsnummer == polar, ct);
        var npKommer = np is not null; // finnes, eller opprettes i denne kjøringen; ellers gjøres ingenting for J2
        if (np is null)
        {
            var t = await HentEnhetAsync(polar, ct);
            if (t is { Aktiv: true })
            {
                npKommer = true;
                ut.Add($"J2: aktøren {polar} {t.Navn} opprettet fra Enhetsregisteret");
                if (skriv)
                {
                    np = new Virksomhet
                    {
                        Id = Guid.NewGuid(), Navn = t.Navn, Organisasjonsnummer = t.Orgnr, OrganisasjonsformKode = t.Orgform, Sektorkode = t.Sektor,
                        Forvaltningsniva = Forvaltningsnivaa(t.Orgform), Aktortype = Nodetyper.UtledAktortypeAutomatisk(t.Orgform, forvaltningsniva: null),
                        OverordnetEnhetId = t.Overordnet is { } mor
                            ? await db.Virksomheter.Where(x => x.Organisasjonsnummer == mor).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct) : null,
                        SistBrregSynkronisert = DateOnly.FromDateTime(DateTime.UtcNow), OpprettetTidspunkt = na, Aktiv = true,
                        Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = KildeRetting,
                    };
                    db.Virksomheter.Add(np);
                    db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", np.Id, virksomhetId: null, "opprettet", bruker));
                    await db.SaveChangesAsync(ct);
                }
            }
        }
        var npFormer = !npKommer ? ["Norsk Polarinstitutt", "Polarinstituttet"] : np is null ? [] : await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == np.Id)
            .Select(b => b.Term).ToListAsync(ct);
        if (!npFormer.Contains("Norsk Polarinstitutt"))
        {
            var kilde = await db.RettskildeNoder.Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.VirksomhetId == null),
                    n => n.RettskildeId, r => r.Id, (n, r) => new { n.RettskildeId, n.Eid, n.Tekst, n.Entitetsstatus, n.ErMerknad, n.Opphevet, r.Kildetype })
                .Where(n => n.Entitetsstatus == "gjeldende" && !n.ErMerknad && !n.Opphevet && n.Tekst != null && n.Tekst.Contains("Norsk Polarinstitutt"))
                .OrderBy(n => n.Kildetype == "Lov" ? 0 : 1).ThenBy(n => n.RettskildeId).ThenBy(n => n.Eid).FirstOrDefaultAsync(ct);
            if (kilde is not null)
            {
                ut.Add("J2: gjeldende navneform «Norsk Polarinstitutt»");
                if (skriv && np is not null)
                {
                    var nf = NyNavneform(np.Id, "Norsk Polarinstitutt", "gjeldende", new KiAktorForekomst(kilde.RettskildeId, kilde.Eid, 0, 0, "", false),
                        Strukturkanter.Tekstfunn, "Maskinelt forslag fra KI-aktørsveipet (juristkort e02), ikke vurdert av et menneske. Navnet står ordrett i "
                        + $"bestemmelsen ({kilde.Eid}).", KildeRetting, bruker);
                    db.Begreper.Add(nf);
                    db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
                }
            }
        }
        if (!npFormer.Contains("Polarinstituttet"))
        {
            ut.Add("J2: kortformen «Polarinstituttet»");
            if (skriv && np is not null)
            {
                var kf = new BegrepEntitet
                {
                    Id = Guid.NewGuid(), Begrepskategori = "virksomhet", VirksomhetReferanseId = np.Id, Navneformgrunn = "kortform", Term = "Polarinstituttet",
                    Status = "publisert", Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = KildeRetting, OpprettetAv = bruker,
                    OpprettetTidspunkt = na,
                    Begrunnelse = "Maskinelt forslag fra KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07, juristkort e02): kortform for Norsk "
                        + "Polarinstitutt i merknadene til forskrift om miljøvern og sikkerhet i Antarktis, som også bruker «NP». Merknader er aldri hjemmel "
                        + "(§5.14), så kortformen har ingen hjemmel i korpus.",
                };
                db.Begreper.Add(kf);
                db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", kf.Id, virksomhetId: null, "foreslatt", bruker));
            }
        }
        await db.SaveChangesAsync(ct);
        return ut;

        void Avvis(BegrepEntitet b, string grunn)
        {
            b.Godkjenning = Strukturkanter.Avvist;
            b.Entitetsstatus = "arkivert";
            b.AvvisningBegrunnelse = grunn;
            b.SistEndretAv = bruker;
            b.SistEndretTidspunkt = na;
            db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "avvist", bruker));
        }
    }

    /// <summary>[Ny, avgjørelsen på #542] Står navnet i flertall i korpuset, med liten forbokstav («regionvegkontorene», «regionvegkontorer»)?</summary>
    private async Task<bool> StaarIFlertallAsync(string navn, CancellationToken ct)
    {
        foreach (var u in KiAktorsveipRegler.UbestemteFormer(navn).Where(u => u.Length > 3))
        {
            var monster = $"\\m{u}(ene|enes|er)\\M";
            if (await db.RettskildeNoder.AnyAsync(n => n.Entitetsstatus == "gjeldende" && n.Tekst != null && n.Tekst.Contains(u)
                    && System.Text.RegularExpressions.Regex.IsMatch(n.Tekst, monster), ct))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>C3: navnet blir en utgått navneform på etterfølgeren (grunn <c>utgatt</c>), med hjemmel i endringsformelen og begrunnelsen at det var
    /// en generisk betegnelse for flere enheter. Ingen nedlagt aktør, ingen etterfølgerkant. Sveipets egen C2-aktør med navnet trekkes tilbake
    /// av <see cref="TrekkEgneAktorerAsync"/>.</summary>
    private async Task SkrivUtgattGeneriskAsync(Navnedata d, KiAktorKlassifisering k, KiAktorNavn rad, bool skriv, string bruker, CancellationToken ct)
    {
        var b = k.Sammenslaing!;
        var form = rad.Navneform ?? d.Navn;
        var y = k.VirksomhetId!.Value;
        if (await db.Begreper.AnyAsync(x => x.Begrepskategori == "virksomhet" && x.VirksomhetReferanseId == y && x.Term == form, ct))
        {
            rad.Skrevet.Add("finnes");
            return;
        }
        rad.Skrevet.Add("utgatt");
        if (!skriv) return;
        var nf = NyNavneform(y, form, "utgatt", new KiAktorForekomst(b.RettskildeId, b.Eid, 0, 0, form, false), Strukturkanter.Tekstfunn,
            $"Maskinelt forslag fra KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07 på #542), ikke vurdert av et menneske. Regel C3: "
            + $"endringsformelen i «{b.Tittel}» ({b.Eid}) endrer «{form}» til «{b.NyttNavn}», og navnet står i flertall i korpuset. Det var en generisk "
            + "betegnelse for flere enheter i etterfølgeren, ikke ett organ, og er et utgått navn.", KildeSammenslaing, bruker);
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        rad.VirksomhetId = y;
    }

    /// <summary>
    /// [Ny, avgjørelsen på #542] Trekker tilbake sveipets egne aktører fra B2 og C2 som reglene ikke lenger gir (for eksempel Elevrådet etter E12, og
    /// Regionvegkontoret etter C3). Bare <c>maskinelt_foreslatt</c>: et menneskes vurdering røres ikke. Aktøren settes til <c>avvist</c> (slettes ikke),
    /// navneformene avvises og arkiveres, og etterfølgerkantene sveipet skrev, avvises. Ingenting skjer med det reglene fortsatt gir.
    /// </summary>
    private async Task<List<string>> TrekkEgneAktorerAsync(IReadOnlySet<string> b2, IReadOnlySet<string> c2, bool skriv, string bruker, CancellationToken ct)
    {
        var ut = new List<string>();
        var egne = await db.Virksomheter.Where(v => (v.OppdagelsesKilde == KildeOpprettelse || v.OppdagelsesKilde == KildeSammenslaing)
            && v.Godkjenning == Strukturkanter.MaskineltForeslatt).ToListAsync(ct);
        var na = DateTimeOffset.UtcNow;
        foreach (var v in egne)
        {
            var gyldig = v.OppdagelsesKilde == KildeOpprettelse ? b2 : c2;
            if (gyldig.Contains(v.Navn)) continue;
            ut.Add($"Trukket: {v.Navn} ({(v.OppdagelsesKilde == KildeOpprettelse ? "B2" : "C2")} gjelder ikke lenger)");
            if (!skriv) continue;
            var grunn = "Trukket tilbake av KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07 på #542): regelen som laget forslaget, gjelder ikke lenger.";
            v.Godkjenning = Strukturkanter.Avvist;
            v.Aktiv = false;
            db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", v.Id, virksomhetId: null, "avvist", bruker));
            foreach (var nf in await db.Begreper.Where(x => x.VirksomhetReferanseId == v.Id && x.Godkjenning == Strukturkanter.MaskineltForeslatt).ToListAsync(ct))
            {
                nf.Godkjenning = Strukturkanter.Avvist;
                nf.Entitetsstatus = "arkivert";
                nf.AvvisningBegrunnelse = grunn;
                nf.SistEndretAv = bruker;
                nf.SistEndretTidspunkt = na;
                db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "avvist", bruker));
            }
            await db.SaveChangesAsync(ct);
            foreach (var kantId in await db.Strukturkanter.Where(x => x.OppdagelsesKilde == KantkildeSammenslaing && x.TilVirksomhetId == v.Id
                         && x.Status == Strukturkanter.MaskineltForeslatt).Select(x => x.Id).ToListAsync(ct))
            {
                await strukturkanter.AvvisAsync(kantId, bruker, grunn, ct);
            }
        }
        return ut;
    }
}

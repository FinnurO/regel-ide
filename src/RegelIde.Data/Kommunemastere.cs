using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

// [Ny, oppdraget 2026-12-24 «kommunale mastertjenester», docs/41] Lovpålagte kommunale mastertjenester for gruppen «kommunene», kommunenes
// tilleggstyper, instanser per kommune der kommunen har skjema, og lokale avvik. Prosjekteierens bindende valg:
//  1. Masteren gjelder hele gruppen «kommunene». En kommune får egen instans bare der den har skjema, lokal forskrift eller et avvik
//     (ingen 357 × N tomme instanser).
//  2. Lokale forskrifter hentes ikke fra lovdata.no; avvikene kommer fra et eget bibliotek bygget fra kommunenes egne nettsider (lf-*.json),
//     via den enkle JSON-inngangen i AvvikAsync.
//  3. Tilleggstjenestene grupperes på tvers av kommunene som felles typer merket «ikke lovpålagt».

/// <summary>[Ny, docs/41 §3] Et lokalt avvik på en kommunes instans av en master: en lokal forskrift, egne vilkår, egenbetaling, at tjenesten
/// utføres av en vertskommune, eller annet. Kilden er kommunens egen side (aldri lovdata.no). Maskinelt foreslått til et menneske godkjenner.</summary>
public sealed class TjenesteAvvikEntitet
{
    public Guid Id { get; set; }

    /// <summary>Instansen avviket gjelder (en kommunes tjeneste med <see cref="TjenesteEntitet.MasterTjenesteId"/>).</summary>
    public Guid TjenesteId { get; set; }

    /// <summary>lokal_forskrift | egne_vilkar | egenbetaling | utfort_av_vertskommune | annet (CHECK).</summary>
    public required string Type { get; set; }
    public required string Tittel { get; set; }
    public string? KildeUrl { get; set; }
    public DateOnly? Dato { get; set; }

    /// <summary>Hjemmelen slik kilden oppgir den, i klartekst («forurensningsloven § 30»). Ikke tolket til en node: teksten er kommunens.</summary>
    public string? Hjemmel { get; set; }

    /// <summary>Bare for <c>utfort_av_vertskommune</c>: virksomheten som utfører tjenesten (vertskommunen eller IKS-et).</summary>
    public Guid? UtfortAvVirksomhetId { get; set; }
    public string? Merknad { get; set; }

    /// <summary>Idempotensnøkkelen: <c>avvik:&lt;kilde&gt;:&lt;id i kilden&gt;</c>.</summary>
    public required string OppdagelsesKilde { get; set; }

    /// <summary>Samme ordliste som på tjenestene. Importen skriver <c>maskinelt_foreslatt</c>; et menneske godkjenner eller avviser.</summary>
    public string Godkjenning { get; set; } = "maskinelt_foreslatt";
    public string Entitetsstatus { get; set; } = "gjeldende";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

// ------------------------------------------------------------------ Fasitfila ------------------------------------------------------------------

public sealed record KommunemasterFil(
    IReadOnlyDictionary<string, string> Kilder,
    IReadOnlyList<KommunemasterRad> Mastere,
    IReadOnlyList<KommuneTilleggstype> Tilleggstyper,
    KommuneSkjemaregler Skjemaregler,
    string? Presisjon);

public sealed record KommunemasterRad(
    string Id, string Tittel, string? Gjenbruk, string? Omrade, string Pliktart, bool Lovpalagt, string? Myndighetskilde, string? Rolle, string? Type,
    string? Formal, string? Resultat, IReadOnlyList<string>? Malgruppe, string? HjemmelTekst, IReadOnlyList<TjenestefasitHjemmel> Hjemler,
    IReadOnlyList<string>? HjemlerUloste, KommuneLokalVariasjon LokalVariasjon, KommuneLokalPris? LokalPris, string? Betinget,
    IReadOnlyList<KommuneVakt>? Vakter, IReadOnlyList<string> Klynger, IReadOnlyList<string>? YtreLister, IReadOnlyList<string>? Merknader);

public sealed record KommuneLokalVariasjon(string Niva, string? Etikett, string? HjemmelLokalForskrift, string? LokaltSkjonn, bool StyresAvLokalPlan);

/// <summary>[Juristrunden 2026-12-24, avgjørelse 6] Prisen i egen fasett: gebyr- eller egenbetalingsregulativ, med heimel og form
/// (forskrift, regulativ eller vedtak). Trekker ikke variasjonsnivået opp.</summary>
public sealed record KommuneLokalPris(string Hjemmel, string? Form);

/// <summary>[Juristrunden 2026-12-24, avgjørelse 2] En vedtatt endring som ikke er satt i kraft. Lagres som merknad med dato.</summary>
public sealed record KommuneVakt(string Dato, string Tekst);

public sealed record KommuneTilleggstype(string Id, string Tittel, string? Navn, IReadOnlyList<string> HeleKlynger, IReadOnlyList<string>? Merknader);

public sealed record KommuneSkjemaregler(
    IReadOnlyDictionary<string, KommuneDeltKlynge> DelteKlynger,
    IReadOnlyList<string> TilleggKlynger,
    KommuneTilleggUtelat? TilleggUtelat,
    string TilleggRest,
    IReadOnlyDictionary<string, string> IkkeTjenesteKlynger,
    IReadOnlyDictionary<string, string> UtelatHandlinger,
    IReadOnlyDictionary<string, string>? FjernedeKlynger,
    IReadOnlyList<KommuneTilleggTilMaster>? TilleggTilMaster,
    IReadOnlyList<KommuneTilleggUtelat>? NavnUtelat = null,
    IReadOnlyList<KommuneDeltRegel>? UplassertRegler = null,
    IReadOnlyList<KommuneDeltRegel>? TilleggRegler = null);

public sealed record KommuneTilleggTilMaster(string Navn, string Master);

public sealed record KommuneDeltKlynge(string Modus, string? Utelat, string? UtelatGrunn, IReadOnlyList<KommuneDeltRegel> Regler);

public sealed record KommuneDeltRegel(string Navn, IReadOnlyList<string> Mastere, string? Grunn);

public sealed record KommuneTilleggUtelat(string Navn, string Grunn);

/// <summary>Ett skjema i forarbeidet (<c>data/fasit/skjema/forarbeid/kommune_tjeneste/eiere.json</c>).</summary>
public sealed record KommuneSkjemapost(Guid HandlingId, string Navn, string? Url, Guid AktorId, string KlyngeId);

/// <summary>Tildelingen av ett skjema: målene (master- eller tilleggs-id-er i fasiten; tom = ikke tildelt), regelen og grunnen.</summary>
public sealed record KommuneTildeling(IReadOnlyList<string> Mal, string? Regel, string? Grunn);

// ------------------------------------------------------------------ Rapporter ------------------------------------------------------------------

public sealed record KommunemasterRadRapport(string Id, string Tittel, string Utfall, IReadOnlyList<string> Hull);

public sealed record KommunemasterImportRapport(bool Skrevet, int Opprettet, int Oppdatert, int Uendret, int IkkeFunnet, int Lovpalagte,
    int Kompetanse, int Tilleggstyper, int Regelverksreferanser, IReadOnlyList<KommunemasterRadRapport> Rader);

public sealed record KommuneinstansRapport(
    bool Skrevet, string Modus, string? PresisjonGrunn, int Skjema, int Tildelt, int IkkeTildelt, int UtenforKommunene, int UkjentHandling,
    int NyeInstanser, int EksisterendeInstanser, int NyeKoblinger, int KoblingerFantes, int NyeForslag, int ForslagFantes, int KommunerMedInstans,
    int EierAvvikerFraBasen, IReadOnlyDictionary<string, int> PerMal, IReadOnlyDictionary<string, int> IkkeTildeltPerGrunn, IReadOnlyList<string> Hull,
    int ForslagErstattet = 0, int ForslagTrukket = 0, int ForslagGjenapnet = 0, int AvvistAvMenneske = 0, int GodkjentAvvikerFraRegelen = 0);

public sealed record KommuneAvvikRapport(bool Skrevet, int Poster, int Nye, int Oppdaterte, int Uendrede, int Historiske, int NyeInstanser,
    int IkkeImportert, IReadOnlyList<string> Hull);

public sealed record AvvikDto(Guid Id, string Type, string Tittel, string? KildeUrl, DateOnly? Dato, string? Hjemmel, Guid? UtfortAvVirksomhetId,
    string? Merknad, string Godkjenning, string OppdagelsesKilde)
{
    public static AvvikDto Fra(TjenesteAvvikEntitet a) =>
        new(a.Id, a.Type, a.Tittel, a.KildeUrl, a.Dato, a.Hjemmel, a.UtfortAvVirksomhetId, a.Merknad, a.Godkjenning, a.OppdagelsesKilde);
}

public sealed record KommuneinstansDto(Guid TjenesteId, Guid VirksomhetId, string Kommune, string? Kommunenummer, string? Godkjenning, int Skjema,
    IReadOnlyList<AvvikDto> Avvik);

public sealed record KommunemasterDekning(Guid MasterId, string Tittel, bool? Lovpalagt, string? Pliktart, string? Myndighetskilde,
    string? LokalVariasjonNiva, string? LokalForskriftHjemmel, bool StyresAvLokalPlan, string? LokalPrisHjemmel, string? LokalPrisForm,
    IReadOnlyList<string> Merknader, IReadOnlyList<string> YtreLister, int KommunerIAlt, int VentendeForslag,
    IReadOnlyList<KommuneForslagDto> Foreslatte, IReadOnlyList<KommuneinstansDto> Instanser);

/// <summary>En kommune med skjema som er foreslått koblet til masteren (handling_masterforslag, «Venter»), men ennå ikke godkjent.</summary>
public sealed record KommuneForslagDto(Guid VirksomhetId, string Kommune, string? Kommunenummer, int Skjema);

/// <summary>En av kommunens tjenester fra en master. <see cref="TjenesteId"/> er null når kommunen bare har ventende forslag
/// (<see cref="ForeslatteSkjema"/>), ikke en instans.
/// <para>[ENDRET, URI-en i appen 2027-01-02, docs/43 §7] <see cref="StabilUri"/> er masterens stabile URI fra registeret, eller null når masteren
/// ikke har URI.</para></summary>
public sealed record KommunensTjeneste(Guid MasterId, Guid? TjenesteId, string Tittel, string? Omrade, bool? Lovpalagt, string? Pliktart,
    string? LokalVariasjonNiva, string? Godkjenning, int Skjema, int ForeslatteSkjema, IReadOnlyList<AvvikDto> Avvik, TjenesteUri? StabilUri = null);

public sealed record KommunensTjenester(Guid VirksomhetId, string Navn, bool ErKommune, int LovpalagteMastere, int LovpalagteUtenInstans,
    IReadOnlyList<KommunensTjeneste> Tjenester, string? Gruppe = null)
{
    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-25] Alle gruppene virksomheten er medlem av, eget forvaltningsnivå først
    /// (Oslo kommune: <c>kommune</c> og <c>fylkeskommune</c>).</summary>
    public IReadOnlyList<string> Grupper { get; init; } = [];

    /// <summary>[Ny, 2026-12-25] Grunnen når virksomheten er ekstra medlem av <see cref="Gruppe"/> (kommuneloven § 3-1 for Oslo), ellers null.</summary>
    public string? Medlemsgrunn { get; init; }
}

/// <summary>Inngangen for avvik (docs/41 §5): én post per avvik. Laget av konverteringen fra lf-biblioteket eller for hånd.</summary>
public sealed record KommuneAvvikFil(string Kilde, IReadOnlyList<KommuneAvvikPost> Avvik);

public sealed record KommuneAvvikPost(string Id, string? Kommunenummer, string? Organisasjonsnummer, string Master, string Type, string Tittel,
    string? KildeUrl, DateOnly? Dato, string? Hjemmel, string? UtfortAv, string? Merknad);

/// <summary>
/// [Ny, byggesaken 2026-12-25, docs/42] Hva som skiller en gruppe av virksomheter (kommunene, fylkeskommunene, statsforvalterne) i importen av
/// mastere og instanser: forvaltningsnivået, fasitfila, kildene og teksten for tilleggstypene. <see cref="Kommune"/> er standarden, slik at
/// kommuneimporten er uendret; <see cref="GruppemasterTjeneste"/> bruker de to andre.
/// </summary>
/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-25, docs/42 §3] Et medlem av en mastergruppe utover forvaltningsnivået, med hjemmelen (eId i
/// korpuset) og grunnen i klartekst.</summary>
public sealed record EkstraGruppemedlem(string Organisasjonsnummer, string Navn, string HjemmelEid, string Grunn);

public sealed record Masteroppsett(string Forvaltningsniva, string Fasitfil, string Forslagsregel, string Instansprefiks, string TilleggOmrade,
    string TilleggMerknad, string Endepunkt)
{
    public string Kildeprefiks => "fasit:" + TjenestefasitImport.Mappe + "/" + Fasitfil + ":";

    /// <summary>
    /// [Ny, prosjekteierens avgjørelse 2026-12-25, docs/42 §3] Oslo kommune er medlem av gruppen «fylkeskommunene» i tillegg til gruppen
    /// «kommunene». Registeret har forvaltningsnivået <c>kommune</c>, og det endres ikke: Oslo er én kommune, og et nytt forvaltningsnivå ville
    /// tatt Oslo ut av kommunegruppen. Hjemmelen er kommuneloven § 3-1 første ledd («Hvert fylke unntatt Oslo utgjør en fylkeskommune»): Oslo
    /// er et fylke uten fylkeskommune, og Oslo kommune har fylkeskommunens oppgaver der. Forvaltningsdatabasen er ikke hjemmel.
    /// <para>[LÅST, prosjekteierens avgjørelse 2026-12-25] Tilhørigheten gjelder bare mastergruppen (mastere, instanser, dekning og visning). Den
    /// er ikke en M-kant til klassen «fylkeskommune»: kompetanseoppslaget via klasse leser ikke avgrensningen på M-kanter, og en slik kant ville
    /// gitt Oslo alle fylkeskommunens kompetanser i hele korpuset (#464). Klassens medlemsregel er uendret.</para>
    /// </summary>
    public static readonly EkstraGruppemedlem OsloKommune = new("958935420", "Oslo kommune", Klasseregler.KommunelovenFylkeskommuneEid,
        "Kommuneloven § 3-1 første ledd: hvert fylke unntatt Oslo utgjør en fylkeskommune. Oslo kommune har fylkeskommunens oppgaver i Oslo, og "
        + "er medlem av gruppen i tillegg til gruppen «kommunene» (prosjekteierens avgjørelse 2026-12-25).");

    public static readonly Masteroppsett Kommune = new(KommunemasterTjeneste.Forvaltningsniva, KommunemasterTjeneste.Fasitfil,
        KommunemasterTjeneste.Forslagsregel, KommunemasterTjeneste.Instansprefiks, "Kommunens egne tilbud",
        "Ikke lovpålagt: kommunens eget tilbud, gruppert på tvers av kommunene.", "/api/kommunetjenester");

    public static readonly Masteroppsett Fylkeskommune = new("fylkeskommune", "fylkeskommune-mastere.json", "fylkeskommune-mastere:",
        "fylkeskommune-mastere:instans:", "Fylkeskommunens egne tilbud",
        "Ikke lovpålagt: fylkeskommunens eget tilbud, gruppert på tvers av fylkeskommunene.", "/api/gruppetjenester/fylkeskommune")
    {
        EkstraMedlemmer = [OsloKommune],
    };

    public static readonly Masteroppsett Statsforvalter = new("statsforvalter", "statsforvalter-mastere.json", "statsforvalter-mastere:",
        "statsforvalter-mastere:instans:", "Statsforvalterens tilleggsoppgaver",
        "Ikke lovpålagt: tilskudd og oppgaver som statsforvalteren forvalter uten lovpålagt vedtak, gruppert på tvers av embetene.",
        "/api/gruppetjenester/statsforvalter");

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-25] Virksomheter som er medlem av gruppen uten å ha gruppens forvaltningsnivå (Oslo
    /// kommune i fylkeskommunene). Nøkkelen er organisasjonsnummeret (den stabile nøkkelen, CLAUDE.md §4), aldri navnet.</summary>
    public IReadOnlyList<EkstraGruppemedlem> EkstraMedlemmer { get; init; } = [];

    /// <summary>[Ny, 2026-12-25] Gruppens medlemmer: forvaltningsnivået, og de ekstra medlemmene på organisasjonsnummer.</summary>
    public IQueryable<Virksomhet> Medlemmer(IQueryable<Virksomhet> virksomheter)
    {
        var ekstra = EkstraMedlemmer.Select(e => e.Organisasjonsnummer).ToList();
        var niva = Forvaltningsniva;
        return virksomheter.Where(v => v.Forvaltningsniva == niva || (v.Organisasjonsnummer != null && ekstra.Contains(v.Organisasjonsnummer)));
    }

    /// <summary>[Ny, 2026-12-25] Er virksomheten medlem av gruppen (på forvaltningsnivået eller som ekstra medlem)?</summary>
    public bool ErMedlem(Virksomhet v) =>
        v.Forvaltningsniva == Forvaltningsniva || (v.Organisasjonsnummer is { } nr && EkstraMedlemmer.Any(e => e.Organisasjonsnummer == nr));

    /// <summary>[Ny, 2026-12-25] Alle gruppene med mastere.</summary>
    public static readonly IReadOnlyList<Masteroppsett> Alle = [Kommune, Fylkeskommune, Statsforvalter];

    /// <summary>[Ny, 2026-12-25] Gruppene virksomheten er medlem av: først gruppen for eget forvaltningsnivå, så gruppene den er ekstra medlem av
    /// (Oslo kommune: kommunene og fylkeskommunene).</summary>
    public static IReadOnlyList<Masteroppsett> GrupperFor(Virksomhet v) =>
        Alle.Where(o => o.ErMedlem(v)).OrderBy(o => o.Forvaltningsniva == v.Forvaltningsniva ? 0 : 1).ToList();

    /// <summary>Oppsettet for et forvaltningsnivå, eller null når nivået ikke har mastere.</summary>
    public static Masteroppsett? For(string? forvaltningsniva) => forvaltningsniva switch
    {
        KommunemasterTjeneste.Forvaltningsniva => Kommune,
        "fylkeskommune" => Fylkeskommune,
        "statsforvalter" => Statsforvalter,
        _ => null,
    };
}

/// <summary>
/// [Ny, oppdraget 2026-12-24, docs/41] Importen av kommune-mastere.json og instansene per kommune. Bare regler, ingen KI. Alle tre kallene er
/// tørrkjøring som standard, idempotente og skriver proveniens; en andre kjøring gir 0 nye og 0 endrede.
/// </summary>
public sealed class KommunemasterTjeneste(RegelIdeDbContext db)
{
    public const string Fasitfil = "kommune-mastere.json";
    public const string Kildeprefiks = "fasit:" + TjenestefasitImport.Mappe + "/" + Fasitfil + ":";
    public const string Forslagsregel = "kommune-mastere:";

    /// <summary>Kilden for en instans laget av importen. Ikke samme prefiks som masterne, så presisjonen for lista ikke arves av instansene.</summary>
    public const string Instansprefiks = "kommune-mastere:instans:";
    public const string Forvaltningsniva = "kommune";
    public const double Terskel = 0.9;

    /// <summary>[Ny, byggesaken 2026-12-25] Starten på merknaden en sentralisert statsforvaltermaster har (lag_fsm_mastere.py, avgjørelse 6).</summary>
    public const string Sentralmerknad = "Sentralisert (avgjørelse 6)";
    public const double NedreGrense = 0.8;

    public static readonly string[] Nivaer = ["nasjonalt_lik", "lokalt_skjonn", "lokal_forskrift_mulig", "lokal_forskrift_pakrevd"];
    public static readonly string[] Pliktarter = ["plikt", "kompetanse", "tillegg"];
    public static readonly string[] Avvikstyper = ["lokal_forskrift", "egne_vilkar", "egenbetaling", "utfort_av_vertskommune", "annet"];

    private static readonly JsonSerializerOptions Valg = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, PropertyNameCaseInsensitive = true };
    private const RegexOptions Flagg = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static KommunemasterFil Les(string sti) =>
        JsonSerializer.Deserialize<KommunemasterFil>(File.ReadAllText(sti), Valg) ?? throw new InvalidOperationException($"{sti} er tom.");

    public static KommuneAvvikFil LesAvvik(string sti) =>
        JsonSerializer.Deserialize<KommuneAvvikFil>(File.ReadAllText(sti), Valg) ?? throw new InvalidOperationException($"{sti} er tom.");

    /// <summary>Skjemaene i forarbeidet (handling, navn, eier og klynge).</summary>
    public static List<KommuneSkjemapost> LesSkjema(string eiereSti)
    {
        using var dok = JsonDocument.Parse(File.ReadAllText(eiereSti));
        return dok.RootElement.GetProperty("skjema").EnumerateArray().Select(s => new KommuneSkjemapost(
            s.GetProperty("handling_id").GetGuid(), s.GetProperty("navn").GetString() ?? "",
            s.TryGetProperty("url", out var u) ? u.GetString() : null, s.GetProperty("aktor_id").GetGuid(), s.GetProperty("klynge_id").GetString() ?? "")).ToList();
    }

    public static string KildeFor(KommunemasterRad m) => KildeFor(m, Masteroppsett.Kommune);

    public static string KildeFor(KommuneTilleggstype t) => KildeFor(t, Masteroppsett.Kommune);

    // [Ny, byggesaken 2026-12-25] Samme kilde for en annen gruppe (fylkeskommunene, statsforvalterne).
    public static string KildeFor(KommunemasterRad m, Masteroppsett o) => m.Gjenbruk is { } g ? $"fasit:{TjenestefasitImport.Mappe}/{g}" : o.Kildeprefiks + m.Id;

    public static string KildeFor(KommuneTilleggstype t, Masteroppsett o) => o.Kildeprefiks + t.Id;

    /// <summary>
    /// Ren funksjon: tildelingen av ett skjema. Samme regel som <c>data/fasit/tjenester/kommune-mastere/tildeling.py</c> (rekkefølgen står der).
    /// </summary>
    public static KommuneTildeling Tildel(KommunemasterFil fil, Guid handlingId, string navn, string klynge)
    {
        var sr = fil.Skjemaregler;
        if (sr.UtelatHandlinger.TryGetValue(handlingId.ToString(), out var utelatGrunn)) return new([], "utelat-handling", utelatGrunn);
        // [Ny, skjemarunden] Utelat-mønstre som gjelder alle klynger (rekruttering, interne skjema og lignende).
        if (sr.NavnUtelat is { } nu)
        {
            for (var i = 0; i < nu.Count; i++)
                if (Regex.IsMatch(navn, nu[i].Navn, Flagg)) return new([], $"navn-utelat:{i}", nu[i].Grunn);
        }
        if (sr.DelteKlynger.TryGetValue(klynge, out var d))
        {
            if (d.Utelat is { } u && Regex.IsMatch(navn, u, Flagg)) return new([], $"delt:{klynge}:utelat", d.UtelatGrunn);
            var treff = new List<string>();
            var regler = new List<string>();
            for (var i = 0; i < d.Regler.Count; i++)
            {
                var r = d.Regler[i];
                if (!Regex.IsMatch(navn, r.Navn, Flagg)) continue;
                foreach (var m in r.Mastere) if (!treff.Contains(m)) treff.Add(m);
                regler.Add(i.ToString());
                if (d.Modus == "forste")
                {
                    if (r.Mastere.Count == 0) return new([], $"delt:{klynge}:{i}", r.Grunn);
                    break;
                }
            }
            return treff.Count == 0
                ? new([], $"delt:{klynge}:ingen", "Delt klynge: navnet passer ingen regel.")
                : new(treff, $"delt:{klynge}:{string.Join('+', regler)}", null);
        }
        var mastere = fil.Mastere.Where(m => m.Klynger.Contains(klynge)).Select(m => m.Id).ToList();
        if (mastere.Count > 0) return new(mastere, $"klynge:{klynge}", null);
        if (sr.FjernedeKlynger?.TryGetValue(klynge, out var fjernetGrunn) == true) return new([], $"fjernet:{klynge}", fjernetGrunn);
        var hel = fil.Tilleggstyper.FirstOrDefault(t => t.HeleKlynger.Contains(klynge));
        if (hel is not null) return new([hel.Id], $"tillegg-klynge:{klynge}", null);
        if (sr.TilleggKlynger.Contains(klynge))
        {
            // [Ny, skjemarunden] Navneregler for tilskuddsklyngene går foran resten; første treff gjelder, tom liste = ikke tildelt.
            if (sr.TilleggRegler is { } tr)
            {
                for (var i = 0; i < tr.Count; i++)
                {
                    if (!Regex.IsMatch(navn, tr[i].Navn, Flagg)) continue;
                    return tr[i].Mastere.Count == 0 ? new([], $"tillegg-regel:{i}", tr[i].Grunn) : new(tr[i].Mastere.ToList(), $"tillegg-regel:{i}", null);
                }
            }
            var tilMaster = sr.TilleggTilMaster?.FirstOrDefault(x => Regex.IsMatch(navn, x.Navn, Flagg));
            if (tilMaster is not null) return new([tilMaster.Master], $"tillegg-til-master:{tilMaster.Master}", null);
            if (sr.TilleggUtelat is { } tu && Regex.IsMatch(navn, tu.Navn, Flagg)) return new([], "tillegg:utelat", tu.Grunn);
            var t = fil.Tilleggstyper.FirstOrDefault(x => x.Navn is { } rx && Regex.IsMatch(navn, rx, Flagg));
            var id = t?.Id ?? sr.TilleggRest;
            return new([id], $"tillegg:{id}", null);
        }
        // [Ny, skjemarunden] Uplasserte klynger (ikke «ikke tjeneste»): navnereglene, første treff gjelder.
        if (sr.UplassertRegler is { } ur && !sr.IkkeTjenesteKlynger.ContainsKey(klynge))
        {
            for (var i = 0; i < ur.Count; i++)
            {
                if (!Regex.IsMatch(navn, ur[i].Navn, Flagg)) continue;
                return ur[i].Mastere.Count == 0 ? new([], $"uplassert:{i}", ur[i].Grunn) : new(ur[i].Mastere.ToList(), $"uplassert:{i}", null);
            }
        }
        return new([], null, null);
    }

    /// <summary>Er koblingen målt over terskelen (presisjon ≥ 0,9 og nedre Wilson-grense ≥ 0,8)? Bare målte tall; uten måling er svaret nei.</summary>
    public static (bool Ok, string Grunn) Presisjonsporten(Presisjonsregister register, string? regelId)
    {
        var regel = regelId is null ? null : register.Fil.Regler.FirstOrDefault(r => r.Id == regelId);
        if (regel?.Maling is not { } m) return (false, $"Koblingen er ikke målt ({regelId ?? "ingen regel"} har ingen måling i presisjonsregisteret).");
        // [ENDRET, oppfølgingen av #607 2026-12-25] Nedre grense regnes eksakt av riktige og n. Registeret lagrer to desimaler (54/60 gir 0,7985,
        // lagret som 0,80), og en avrundet verdi skal ikke slippe en måling gjennom porten.
        var nedre = m.N > 0 ? WilsonNedre(m.Riktige, m.N) : m.Wilson95.Length > 0 ? m.Wilson95[0] : 0;
        var ok = m.Presisjon >= Terskel && nedre >= NedreGrense;
        return (ok, $"{regel.Id}: {m.Riktige}/{m.N} = {m.Presisjon:0.000} (Wilson 95 % {nedre:0.000}–{(m.Wilson95.Length > 1 ? m.Wilson95[1] : 0):0.00}), "
                    + (ok ? "over terskelen" : "under terskelen (0,9 og nedre grense 0,8)"));
    }

    /// <summary>Nedre grense i Wilson-intervallet (95 %, z = 1,96), uten avrunding.</summary>
    public static double WilsonNedre(int k, int n)
    {
        if (n <= 0) return 0;
        const double z = 1.96;
        double p = (double)k / n, d = 1 + z * z / n;
        return (p + z * z / (2 * n) - z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n))) / d;
    }

    // -------------------------------------------------------------- Mastere --------------------------------------------------------------

    /// <summary>
    /// Mastere og tilleggstyper fra fasitfila. En master med <c>gjenbruk</c> finnes fra før (barnehageloven.json, sykt-barn.json): den får bare
    /// de nye feltene (lovpålagt, pliktart, lokal variasjon, ytre lister, merknader), ikke tittel, hjemler eller godkjenning, som eies av den
    /// fila. Finnes den ikke, opprettes den ikke her (det ville gitt en dublett); den står som hull. Nye mastere skrives som
    /// <c>maskinelt_foreslatt</c>; et menneskes godkjenning eller avvisning står.
    /// </summary>
    public async Task<KommunemasterImportRapport> MastereAsync(KommunemasterFil fil, bool skriv, string brukernavn, CancellationToken ct = default,
        Masteroppsett? oppsett = null)
    {
        // [Endret, byggesaken 2026-12-25] Gruppen er en parameter; standarden er kommunene.
        var o = oppsett ?? Masteroppsett.Kommune;
        var rader = new List<KommunemasterRadRapport>();
        int opprettet = 0, oppdatert = 0, uendret = 0, ikkeFunnet = 0, refs = 0;
        var rettskilder = new Dictionary<string, Guid?>();
        foreach (var m in fil.Mastere)
        {
            var hull = new List<string>();
            if (!Nivaer.Contains(m.LokalVariasjon.Niva)) hull.Add($"Ukjent nivå for lokal variasjon «{m.LokalVariasjon.Niva}».");
            if (!Pliktarter.Contains(m.Pliktart)) hull.Add($"Ukjent pliktart «{m.Pliktart}».");
            var kilde = KildeFor(m, o);
            var t = await db.Tjenester.FirstOrDefaultAsync(x => x.OppdagelsesKilde == kilde && x.Entitetsstatus == "gjeldende"
                                                                 && x.Tjenestenivaa == Tjenestenivaer.Master, ct);
            if (m.Gjenbruk is not null && t is null)
            {
                ikkeFunnet++;
                rader.Add(new(m.Id, m.Tittel, "ikke_funnet", [.. hull, $"Masteren {m.Gjenbruk} finnes ikke. Importer den fila først; masteren opprettes ikke her (dublett)."]));
                continue;
            }
            // Hjemlene (bare for nye mastere; de gjenbrukte eier sine egne).
            var hjemler = new List<(Guid RettskildeId, string Eid)>();
            if (m.Gjenbruk is null)
            {
                foreach (var h in m.Hjemler)
                {
                    if (!fil.Kilder.TryGetValue(h.Kilde, out var eli)) { hull.Add($"Ukjent kilde «{h.Kilde}»."); continue; }
                    if (!rettskilder.TryGetValue(eli, out var rid))
                    {
                        rid = await db.Rettskilder.Where(r => r.Eli == eli && r.Entitetsstatus == "gjeldende").Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
                        rettskilder[eli] = rid;
                    }
                    // [ENDRET, korpushull-runden 2026-12-25, docs/42 §9] Paragrafnoder har eId med ELI foran («…/nor/§5-1»). Noder uten paragraf
                    // har relativ eId: kapittel og ledd i delegeringsvedtak med romertall («kap-IX/ledd-1», forskrift 2019 nr. 1096) og nodene i
                    // statlige dokumenter uten ELI («kap2/pkt2.2», StatligDokumentImport). Finnes ikke den fulle formen, prøves den relative i
                    // samme rettskilde; referansen får nodens egen eId. Begge krever at noden finnes; ellers er det et hull som før.
                    var full = $"{eli}/{h.Eid}";
                    var nodeEid = rid is null ? null : await db.RettskildeNoder
                        .Where(n => n.RettskildeId == rid && (n.Eid == full || n.Eid == h.Eid) && n.Entitetsstatus == "gjeldende")
                        .OrderBy(n => n.Eid == full ? 0 : 1).Select(n => n.Eid).FirstOrDefaultAsync(ct);
                    if (nodeEid is null)
                    {
                        hull.Add($"Hjemmelen {h.Eid} i {eli} finnes ikke som node i korpuset.");
                        continue;
                    }
                    hjemler.Add((rid!.Value, nodeEid));
                }
                hull.AddRange((m.HjemlerUloste ?? []).Select(u => $"Hjemmel ikke koblet: {u}."));
            }
            var ny = t is null;
            if (ny)
            {
                t = new TjenesteEntitet
                {
                    Id = Guid.NewGuid(), Tittel = m.Tittel, Status = "utkast", OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
                    OppdagelsesKilde = kilde, Godkjenning = "maskinelt_foreslatt", Kanaler = [], Sprak = ["nb"],
                    Tjenestenivaa = Tjenestenivaer.Master, GjelderForvaltningsniva = o.Forvaltningsniva,
                };
            }
            var endret = SettFelt(t!, m, hull);
            var gamleRef = ny ? [] : await db.TjenesteRegelverksreferanser.Where(r => r.TjenesteId == t!.Id && r.Felt == null).ToListAsync(ct);
            var fjernRef = m.Gjenbruk is null ? gamleRef.Where(r => !hjemler.Contains((r.TilRettskildeId, r.TilEid))).ToList() : [];
            var nyeRef = m.Gjenbruk is null
                ? hjemler.Distinct().Where(h => !gamleRef.Any(r => r.TilRettskildeId == h.RettskildeId && r.TilEid == h.Eid)).ToList()
                : [];
            refs += hjemler.Distinct().Count();
            var utfall = ny ? "opprettet" : (endret || fjernRef.Count > 0 || nyeRef.Count > 0) ? "oppdatert" : "uendret";
            if (utfall == "opprettet") opprettet++; else if (utfall == "oppdatert") oppdatert++; else uendret++;
            if (skriv && utfall != "uendret")
            {
                if (ny) db.Tjenester.Add(t!);
                t!.SistEndretAv = brukernavn;
                t.SistEndretTidspunkt = DateTimeOffset.UtcNow;
                db.TjenesteRegelverksreferanser.RemoveRange(fjernRef);
                foreach (var h in nyeRef)
                {
                    db.TjenesteRegelverksreferanser.Add(new TjenesteRegelverksreferanseEntitet
                    {
                        Id = Guid.NewGuid(), TjenesteId = t.Id, TilRettskildeId = h.RettskildeId, TilEid = h.Eid,
                    });
                }
                db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", t.Id, null, $"{Ord(o)} ({utfall}, {o.Fasitfil}:{m.Id})", brukernavn));
            }
            else if (!skriv && !ny)
            {
                // Tørrkjøring: ingen endringer skal bli med i en senere SaveChanges.
                db.Entry(t!).State = EntityState.Detached;
            }
            rader.Add(new(m.Id, m.Tittel, utfall, hull));
        }
        foreach (var tl in fil.Tilleggstyper)
        {
            var kilde = KildeFor(tl, o);
            var t = await db.Tjenester.FirstOrDefaultAsync(x => x.OppdagelsesKilde == kilde && x.Entitetsstatus == "gjeldende", ct);
            var ny = t is null;
            t ??= new TjenesteEntitet
            {
                Id = Guid.NewGuid(), Tittel = tl.Tittel, Status = "utkast", OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
                OppdagelsesKilde = kilde, Godkjenning = "maskinelt_foreslatt", Kanaler = [], Sprak = ["nb"],
                Tjenestenivaa = Tjenestenivaer.Master, GjelderForvaltningsniva = o.Forvaltningsniva,
            };
            var endret = SettTillegg(t, tl, o);
            var utfall = ny ? "opprettet" : endret ? "oppdatert" : "uendret";
            if (utfall == "opprettet") opprettet++; else if (utfall == "oppdatert") oppdatert++; else uendret++;
            if (skriv && utfall != "uendret")
            {
                if (ny) db.Tjenester.Add(t);
                t.SistEndretAv = brukernavn;
                t.SistEndretTidspunkt = DateTimeOffset.UtcNow;
                db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", t.Id, null, $"{Ord(o)}, tilleggstype ({utfall}, {o.Fasitfil}:{tl.Id})", brukernavn));
            }
            else if (!skriv && !ny)
            {
                db.Entry(t).State = EntityState.Detached;
            }
            rader.Add(new(tl.Id, tl.Tittel, utfall, []));
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new KommunemasterImportRapport(skriv, opprettet, oppdatert, uendret, ikkeFunnet, fil.Mastere.Count(m => m.Lovpalagt),
            fil.Mastere.Count(m => m.Pliktart == "kompetanse"), fil.Tilleggstyper.Count, refs, rader);
    }

    /// <summary>Setter feltene fra fasiten. Sann når noe ble endret. For en gjenbrukt master settes bare de nye kommunefeltene.</summary>
    private static bool SettFelt(TjenesteEntitet t, KommunemasterRad m, List<string> hull)
    {
        var endret = false;
        void Sett<T>(T naa, T ny, Action<T> sett)
        {
            if (EqualityComparer<T>.Default.Equals(naa, ny)) return;
            sett(ny);
            endret = true;
        }
        void SettListe(List<string> naa, List<string> ny, Action<List<string>> sett)
        {
            if (naa.SequenceEqual(ny)) return;
            sett(ny);
            endret = true;
        }
        Sett(t.Lovpalagt, m.Lovpalagt, v => t.Lovpalagt = v);
        Sett(t.Pliktart, m.Pliktart, v => t.Pliktart = v);
        Sett(t.LokalVariasjonNiva, m.LokalVariasjon.Niva, v => t.LokalVariasjonNiva = v);
        Sett(t.LokalForskriftHjemmel, m.LokalVariasjon.HjemmelLokalForskrift, v => t.LokalForskriftHjemmel = v);
        Sett(t.StyresAvLokalPlan, m.LokalVariasjon.StyresAvLokalPlan ? true : (bool?)null, v => t.StyresAvLokalPlan = v);
        Sett(t.Myndighetskilde, m.Myndighetskilde, v => t.Myndighetskilde = v);
        Sett(t.LokalPrisHjemmel, m.LokalPris?.Hjemmel, v => t.LokalPrisHjemmel = v);
        Sett(t.LokalPrisForm, m.LokalPris?.Form, v => t.LokalPrisForm = v);
        SettListe(t.YtreLister, [.. m.YtreLister ?? []], v => t.YtreLister = v);
        var merknader = new List<string>(m.Merknader ?? []);
        if (m.LokalVariasjon.LokaltSkjonn is { } s) merknader.Add($"Lokalt skjønn: {s}");
        if (m.Betinget is { } b) merknader.Add($"Betinget: {b}");
        foreach (var v in m.Vakter ?? []) merknader.Add($"Ikrafttredelsesvakt ({v.Dato}): {v.Tekst}");
        SettListe(t.Merknader, merknader, v => t.Merknader = v);
        if (m.Gjenbruk is not null) return endret;
        Sett(t.Tittel, m.Tittel, v => t.Tittel = v);
        Sett(t.Formal, m.Formal, v => t.Formal = v);
        Sett(t.Output, m.Resultat, v => t.Output = v);
        Sett(t.Tjenesteomrade, m.Omrade, v => t.Tjenesteomrade = v);
        Sett(t.Type, m.Type, v => t.Type = v);
        SettListe(t.Malgruppe, [.. m.Malgruppe ?? []], v => t.Malgruppe = v);
        SettListe(t.KjenteHull, hull, v => t.KjenteHull = v);
        return endret;
    }

    /// <summary>Ordet i proveniensen: «kommunemaster», «fylkeskommunemaster» eller «statsforvaltermaster».</summary>
    internal static string Ord(Masteroppsett o) => o.Forvaltningsniva + "master";

    private static bool SettTillegg(TjenesteEntitet t, KommuneTilleggstype tl, Masteroppsett o)
    {
        var endret = false;
        if (t.Tittel != tl.Tittel) { t.Tittel = tl.Tittel; endret = true; }
        if (t.Lovpalagt != false) { t.Lovpalagt = false; endret = true; }
        if (t.Pliktart != "tillegg") { t.Pliktart = "tillegg"; endret = true; }
        if (t.Tjenesteomrade != o.TilleggOmrade) { t.Tjenesteomrade = o.TilleggOmrade; endret = true; }
        List<string> merknader = [o.TilleggMerknad, .. tl.Merknader ?? []];
        if (!t.Merknader.SequenceEqual(merknader)) { t.Merknader = merknader; endret = true; }
        return endret;
    }

    // -------------------------------------------------------------- Instanser ------------------------------------------------------------

    /// <summary>
    /// Instanser per kommune × master der kommunen har skjema, og koblingen fra skjemaet (handlingen) til instansen (<c>handling_tjenester</c>).
    /// Over terskelen kobles skjemaet direkte, med instansen som maskinelt foreslått. Under terskelen, eller uten måling, blir koblingen et
    /// forslag i <c>handling_masterforslag</c> (status «Venter»), og ingen instans opprettes; et menneske godkjenner forslaget, som før
    /// (docs/17 §12). Instansen finnes på (master, kommune), så en instans et menneske har laget ved å godkjenne et forslag, gjenbrukes.
    /// Bare kommuner (forvaltningsnivå kommune) får instanser.
    /// <para>[Ny, skjemarunden, docs/41 §5] Forslagene fra denne regelen (<c>Regel</c> begynner med <c>kommune-mastere:</c>) ryddes, men et
    /// menneskes avgjørelse står alltid: et forslag som venter, settes til <c>Erstattet</c> (av maskinen, <c>BehandletAv</c> er null) når
    /// koblingen er laget direkte (også et ventende forslag fra en annen regel for samme skjema og master, siden koblingen oppfyller det), eller
    /// når regelen ikke lenger gir det (trukket; bare forslag fra denne regelen). Et forslag et menneske har avvist, gir aldri en direkte
    /// kobling. Et godkjent forslag røres ikke; avviker det fra regelen, står det som hull. Et erstattet forslag som regelen gir igjen i
    /// forslagsmodus, venter på nytt (også et fra en annen regel, siden bare maskinen
    /// setter «Erstattet»). Ingenting avvises av maskinen.</para>
    /// </summary>
    public async Task<KommuneinstansRapport> InstanserAsync(KommunemasterFil fil, IReadOnlyList<KommuneSkjemapost> skjema, bool direkte,
        string? presisjonGrunn, bool skriv, string brukernavn, CancellationToken ct = default, Masteroppsett? oppsett = null)
    {
        // [Endret, byggesaken 2026-12-25] Gruppen er en parameter; standarden er kommunene.
        var o = oppsett ?? Masteroppsett.Kommune;
        var hull = new List<string>();
        // Masterne i basen, per id i fasiten.
        var maler = new Dictionary<string, TjenesteEntitet>();
        foreach (var (id, kilde) in fil.Mastere.Select(m => (m.Id, KildeFor(m, o))).Concat(fil.Tilleggstyper.Select(t => (t.Id, KildeFor(t, o)))))
        {
            var t = await db.Tjenester.AsNoTracking().FirstOrDefaultAsync(x => x.OppdagelsesKilde == kilde && x.Entitetsstatus == "gjeldende"
                                                                                && x.Tjenestenivaa == Tjenestenivaer.Master, ct);
            if (t is null) hull.Add($"Masteren {id} ({kilde}) finnes ikke. Kjør POST {o.Endepunkt}/mastere?skriv=true først.");
            else maler[id] = t;
        }
        var masterIder = maler.Values.Select(m => m.Id).ToList();

        // Handlingene i basen, med eieren av plassholdertjenesten.
        var handlingIder = skjema.Select(s => s.HandlingId).ToList();
        var handlinger = new Dictionary<Guid, Guid?>();
        foreach (var bit in handlingIder.Chunk(2000))
        {
            var rader = await db.Handlinger.Where(h => bit.Contains(h.Id) && h.Entitetsstatus == "gjeldende")
                .Join(db.Tjenester, h => h.TjenesteId, t => t.Id, (h, t) => new { h.Id, t.VirksomhetId }).ToListAsync(ct);
            foreach (var r in rader) handlinger[r.Id] = r.VirksomhetId;
        }
        // [ENDRET, prosjekteierens avgjørelse 2026-12-25] Gruppens medlemmer, også de ekstra (Oslo kommune i fylkeskommunene): et skjema Oslo eier
        // i kilden for fylkeskommunene, tildeles fylkeskommunemasterne i stedet for å telles som «utenfor gruppen».
        var kommuner = (await o.Medlemmer(db.Virksomheter).Select(v => v.Id).ToListAsync(ct)).ToHashSet();
        var instanser = (await db.Tjenester.Where(t => t.MasterTjenesteId != null && masterIder.Contains(t.MasterTjenesteId.Value)
                                                       && t.Entitetsstatus == "gjeldende" && t.VirksomhetId != null)
                .ToListAsync(ct))
            .GroupBy(t => (t.MasterTjenesteId!.Value, t.VirksomhetId!.Value)).ToDictionary(g => g.Key, g => g.OrderBy(t => t.OpprettetTidspunkt).First());
        var instansIder = instanser.Values.Select(t => t.Id).ToList();
        var koblinger = (await db.HandlingTjenester.Where(x => instansIder.Contains(x.TjenesteId)).Select(x => new { x.HandlingId, x.TjenesteId })
            .ToListAsync(ct)).Select(x => (x.HandlingId, x.TjenesteId)).ToHashSet();
        var forslagRader = await db.HandlingMasterforslag.Where(f => masterIder.Contains(f.MasterTjenesteId)).ToListAsync(ct);
        var forslag = forslagRader.Select(f => (f.HandlingId, f.MasterTjenesteId)).ToHashSet();
        var forslagPer = forslagRader.GroupBy(f => (f.HandlingId, f.MasterTjenesteId)).ToDictionary(g => g.Key, g => g.First());
        var produsert = new HashSet<(Guid, Guid)>();
        var iSkjema = skjema.Select(x => x.HandlingId).ToHashSet();
        int erstattet = 0, trukket = 0, gjenapnet = 0, avvistAvMenneske = 0, godkjentAvviker = 0;
        var naa = DateTimeOffset.UtcNow;
        bool VaarRegel(HandlingMasterforslagEntitet f) => f.Regel.StartsWith(o.Forslagsregel, StringComparison.Ordinal);

        int tildelt = 0, ikkeTildelt = 0, utenfor = 0, ukjent = 0, nyeInst = 0, nyeKobl = 0, koblFantes = 0, nyeForsl = 0, forslFantes = 0, eierAvvik = 0;
        var perMal = new SortedDictionary<string, int>();
        var perGrunn = new SortedDictionary<string, int>();
        var brukteInstanser = new HashSet<Guid>();
        foreach (var s in skjema)
        {
            var t = Tildel(fil, s.HandlingId, s.Navn, s.KlyngeId);
            if (t.Mal.Count == 0)
            {
                ikkeTildelt++;
                var grunn = fil.Skjemaregler.IkkeTjenesteKlynger.ContainsKey(s.KlyngeId) ? "ikke en tjeneste"
                    : t.Regel is null ? "klyngen er ikke plassert" : t.Regel.StartsWith("utelat-handling") ? "annen ansvarlig enn kommunen"
                    : t.Regel.StartsWith("tillegg:utelat") ? "statlig ordning i en tilskuddsklynge"
                    : t.Regel.StartsWith("navn-utelat") ? "ikke en handling i tjenesten (navneregel)"
                    : t.Regel.StartsWith("uplassert") ? "utelatt av navneregelen for uplasserte skjema"
                    : t.Regel.StartsWith("fjernet") ? "klyngen er tatt ut (intern, handling eller ikke kommunal)" : "utelatt av regelen for en delt klynge";
                perGrunn[grunn] = perGrunn.GetValueOrDefault(grunn) + 1;
                continue;
            }
            if (!handlinger.TryGetValue(s.HandlingId, out var eierIBasen)) { ukjent++; continue; }
            if (!kommuner.Contains(s.AktorId)) { utenfor++; continue; }
            if (eierIBasen != s.AktorId) eierAvvik++;
            tildelt++;
            foreach (var malId in t.Mal)
            {
                if (!maler.TryGetValue(malId, out var master)) continue;
                perMal[malId] = perMal.GetValueOrDefault(malId) + 1;
                produsert.Add((s.HandlingId, master.Id));
                forslagPer.TryGetValue((s.HandlingId, master.Id), out var eksisterendeForslag);
                if (!direkte)
                {
                    if (eksisterendeForslag is { Status: "Erstattet" })
                    {
                        // Regelen gir forslaget igjen: det venter på et menneske på nytt.
                        gjenapnet++;
                        if (skriv) { eksisterendeForslag.Status = "Venter"; eksisterendeForslag.BehandletTidspunkt = null; }
                        continue;
                    }
                    if (forslag.Contains((s.HandlingId, master.Id))) { forslFantes++; continue; }
                    nyeForsl++;
                    forslag.Add((s.HandlingId, master.Id));
                    if (skriv)
                    {
                        db.HandlingMasterforslag.Add(new HandlingMasterforslagEntitet
                        {
                            Id = Guid.NewGuid(), HandlingId = s.HandlingId, MasterTjenesteId = master.Id, Regel = o.Forslagsregel + t.Regel,
                            Grunnlag = $"Klyngen «{s.KlyngeId}» og regelen {t.Regel} i {o.Fasitfil}. {presisjonGrunn}", OpprettetAv = brukernavn,
                            OpprettetTidspunkt = DateTimeOffset.UtcNow,
                        });
                    }
                    continue;
                }
                // Et menneske har avvist koblingen: den lages ikke direkte.
                if (eksisterendeForslag is { Status: "Avvist" }) { avvistAvMenneske++; continue; }
                // [Endret, skjemarunden] Også et ventende forslag fra en annen regel (skjemaregler, docs/17 §12) for samme skjema og master er
                // oppfylt av den direkte koblingen og erstattes; et godkjent eller avvist forslag røres ikke.
                if (eksisterendeForslag is { Status: "Venter" })
                {
                    erstattet++;
                    if (skriv) { eksisterendeForslag.Status = "Erstattet"; eksisterendeForslag.BehandletTidspunkt = naa; }
                }
                if (!instanser.TryGetValue((master.Id, s.AktorId), out var instans))
                {
                    instans = new TjenesteEntitet
                    {
                        Id = Guid.NewGuid(), VirksomhetId = s.AktorId, Tittel = master.Tittel, Status = "utkast", OpprettetAv = brukernavn,
                        OpprettetTidspunkt = DateTimeOffset.UtcNow, Tjenestenivaa = Tjenestenivaer.Instans, MasterTjenesteId = master.Id,
                        OppdagelsesKilde = o.Instansprefiks + malId, Godkjenning = "maskinelt_foreslatt", Kanaler = [], Sprak = [],
                        Lovpalagt = master.Lovpalagt, Pliktart = master.Pliktart,
                    };
                    instanser[(master.Id, s.AktorId)] = instans;
                    nyeInst++;
                    if (skriv)
                    {
                        db.Tjenester.Add(instans);
                        db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", instans.Id, s.AktorId,
                            $"{Ord(o)}: instans opprettet fra skjema ({o.Fasitfil}:{malId})", brukernavn));
                    }
                }
                brukteInstanser.Add(instans.Id);
                if (koblinger.Contains((s.HandlingId, instans.Id))) { koblFantes++; continue; }
                koblinger.Add((s.HandlingId, instans.Id));
                nyeKobl++;
                if (skriv)
                {
                    var kobling = new HandlingTjenesteEntitet { Id = Guid.NewGuid(), HandlingId = s.HandlingId, TjenesteId = instans.Id };
                    db.HandlingTjenester.Add(kobling);
                    db.Proveniens.Add(ProveniensHjelper.NyRad("handling_tjeneste", kobling.Id, s.AktorId,
                        $"{Ord(o)}: skjema koblet til instans ({t.Regel})", brukernavn));
                }
            }
        }
        // Forslag fra regelen som regelen ikke lenger gir (skjemaet er flyttet eller ikke tildelt): trukket, ikke avvist.
        foreach (var f in forslagRader.Where(f => VaarRegel(f) && iSkjema.Contains(f.HandlingId) && !produsert.Contains((f.HandlingId, f.MasterTjenesteId))))
        {
            if (f.Status == "Venter")
            {
                trukket++;
                if (skriv) { f.Status = "Erstattet"; f.BehandletTidspunkt = naa; }
            }
            else if (f.Status == "Godkjent") godkjentAvviker++;
        }
        if (godkjentAvviker > 0)
            hull.Add($"{godkjentAvviker} forslag er godkjent av et menneske, men regelen gir nå en annen master eller ingen. De er ikke endret; et menneske må se på dem.");
        if (avvistAvMenneske > 0)
            hull.Add($"{avvistAvMenneske} koblinger er ikke laget fordi et menneske har avvist forslaget.");
        if (skriv) await db.SaveChangesAsync(ct);
        var eksisterende = direkte ? brukteInstanser.Count - nyeInst : 0;
        var kommunerMedInstans = direkte ? instanser.Values.Where(i => brukteInstanser.Contains(i.Id)).Select(i => i.VirksomhetId).Distinct().Count() : 0;
        if (eierAvvik > 0 && o != Masteroppsett.Kommune)
        {
            hull.Add($"{eierAvvik} skjema ligger under en annen virksomhet i basen enn i rapporten fra skjemakoblingen. Instansen er lagt på aktøren i rapporten.");
        }
        else if (eierAvvik > 0)
        {
            hull.Add($"{eierAvvik} skjema ligger under en annen kommune i basen enn i forarbeidet (Herøy). Instansen er lagt på kommunen i forarbeidet; "
                     + "kjør POST /api/skjema/kommune-tjeneste/domeneretting?skriv=true for å flytte handlingene.");
        }
        return new KommuneinstansRapport(skriv, direkte ? "kobling" : "forslag", presisjonGrunn, skjema.Count, tildelt, ikkeTildelt, utenfor, ukjent,
            nyeInst, eksisterende, nyeKobl, koblFantes, nyeForsl, forslFantes, kommunerMedInstans, eierAvvik, perMal, perGrunn, hull,
            erstattet, trukket, gjenapnet, avvistAvMenneske, godkjentAvviker);
    }

    // -------------------------------------------------------------- Avvik ----------------------------------------------------------------

    /// <summary>
    /// Avvik fra en enkel JSON-inngang (<see cref="KommuneAvvikFil"/>). Kommunen finnes på kommunenummer eller organisasjonsnummer, masteren på
    /// id-en i fasiten. Instansen opprettes ved behov (prosjekteierens valg 1: en lokal forskrift eller et avvik gir instans). Idempotent på
    /// <c>avvik:&lt;kilde&gt;:&lt;id&gt;</c>; et avvik fra samme kilde som ikke lenger står i fila, blir historisk (aldri slettet). Et avvik et
    /// menneske har godkjent eller avvist, endres ikke.
    /// </summary>
    public async Task<KommuneAvvikRapport> AvvikAsync(KommunemasterFil fasit, KommuneAvvikFil fil, bool skriv, string brukernavn, CancellationToken ct = default)
    {
        var hull = new List<string>();
        int nye = 0, oppdaterte = 0, uendrede = 0, historiske = 0, nyeInst = 0, ikke = 0;
        var prefiks = $"avvik:{fil.Kilde}:";
        // [ENDRET, lokale regler runde 2 2026-12-25] Også de historiske, så et avvik som kommer tilbake i fila, gjenopprettes i stedet for å
        // gi en ny rad med samme nøkkel (unik på tjeneste og kilde; seks avvik fra runde 1 som ble historiske i hjemmelsrunden, er med igjen).
        var gamle = await db.Set<TjenesteAvvikEntitet>().Where(a => a.OppdagelsesKilde.StartsWith(prefiks)
                                                                     && (a.Entitetsstatus == "gjeldende" || a.Entitetsstatus == "historisk")).ToListAsync(ct);
        var sett = new HashSet<string>();
        var nyeInstanser = new Dictionary<(Guid, Guid), TjenesteEntitet>();
        foreach (var p in fil.Avvik)
        {
            var type = NormaliserType(p.Type);
            if (type is null) { ikke++; hull.Add($"{p.Id}: ukjent type «{p.Type}»."); continue; }
            var rad = fasit.Mastere.FirstOrDefault(m => m.Id == p.Master);
            if (rad is null) { ikke++; hull.Add($"{p.Id}: ukjent master «{p.Master}»."); continue; }
            var kilde = KildeFor(rad);
            var master = await db.Tjenester.AsNoTracking().FirstOrDefaultAsync(x => x.OppdagelsesKilde == kilde && x.Entitetsstatus == "gjeldende"
                                                                                     && x.Tjenestenivaa == Tjenestenivaer.Master, ct);
            if (master is null) { ikke++; hull.Add($"{p.Id}: masteren {p.Master} er ikke importert."); continue; }
            var kommuneId = await db.Virksomheter.Where(v => v.Forvaltningsniva == Forvaltningsniva && v.Livsstatus != "nedlagt"
                    && ((p.Organisasjonsnummer != null && v.Organisasjonsnummer == p.Organisasjonsnummer)
                        || (p.Organisasjonsnummer == null && p.Kommunenummer != null && v.Kommunenummer == p.Kommunenummer)))
                .Select(v => (Guid?)v.Id).ToListAsync(ct);
            if (kommuneId.Count != 1)
            {
                ikke++;
                hull.Add($"{p.Id}: kommunen ({p.Organisasjonsnummer ?? p.Kommunenummer}) gir {kommuneId.Count} treff blant kommunene som ikke er nedlagt. Ingen er valgt.");
                continue;
            }
            Guid? utfortAv = null;
            if (p.UtfortAv is { } orgnr)
            {
                utfortAv = await db.Virksomheter.Where(v => v.Organisasjonsnummer == orgnr).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
                if (utfortAv is null) hull.Add($"{p.Id}: utføreren ({orgnr}) finnes ikke i virksomhetskatalogen.");
            }
            var kid = kommuneId[0]!.Value;
            var instans = await db.Tjenester.Where(t => t.MasterTjenesteId == master.Id && t.VirksomhetId == kid && t.Entitetsstatus == "gjeldende")
                .OrderBy(t => t.OpprettetTidspunkt).FirstOrDefaultAsync(ct);
            if (instans is null && !nyeInstanser.TryGetValue((master.Id, kid), out instans))
            {
                instans = new TjenesteEntitet
                {
                    Id = Guid.NewGuid(), VirksomhetId = kid, Tittel = master.Tittel, Status = "utkast", OpprettetAv = brukernavn,
                    OpprettetTidspunkt = DateTimeOffset.UtcNow, Tjenestenivaa = Tjenestenivaer.Instans, MasterTjenesteId = master.Id,
                    OppdagelsesKilde = Instansprefiks + rad.Id, Godkjenning = "maskinelt_foreslatt", Kanaler = [], Sprak = [],
                    Lovpalagt = master.Lovpalagt, Pliktart = master.Pliktart,
                };
                nyeInstanser[(master.Id, kid)] = instans;
                nyeInst++;
                if (skriv)
                {
                    db.Tjenester.Add(instans);
                    db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", instans.Id, kid, $"kommunemaster: instans opprettet fra avvik ({fil.Kilde})", brukernavn));
                }
            }
            var nokkel = prefiks + p.Id;
            sett.Add(nokkel);
            var a = gamle.FirstOrDefault(x => x.OppdagelsesKilde == nokkel && x.Entitetsstatus == "gjeldende")
                    ?? gamle.FirstOrDefault(x => x.OppdagelsesKilde == nokkel && x.TjenesteId == instans.Id)
                    ?? gamle.FirstOrDefault(x => x.OppdagelsesKilde == nokkel);
            if (a is null)
            {
                nye++;
                if (skriv)
                {
                    a = new TjenesteAvvikEntitet
                    {
                        Id = Guid.NewGuid(), TjenesteId = instans.Id, Type = type, Tittel = p.Tittel, KildeUrl = p.KildeUrl, Dato = p.Dato, Hjemmel = p.Hjemmel,
                        UtfortAvVirksomhetId = utfortAv, Merknad = p.Merknad, OppdagelsesKilde = nokkel, OpprettetAv = brukernavn,
                        OpprettetTidspunkt = DateTimeOffset.UtcNow,
                    };
                    db.Set<TjenesteAvvikEntitet>().Add(a);
                    db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste_avvik", a.Id, kid, $"kommunemaster: avvik importert ({fil.Kilde})", brukernavn));
                }
                continue;
            }
            if (a.Godkjenning is "godkjent" or "avvist") { uendrede++; continue; }
            var lik = a.Entitetsstatus == "gjeldende" && a.TjenesteId == instans.Id && a.Type == type && a.Tittel == p.Tittel && a.KildeUrl == p.KildeUrl && a.Dato == p.Dato
                      && a.Hjemmel == p.Hjemmel && a.UtfortAvVirksomhetId == utfortAv && a.Merknad == p.Merknad;
            if (lik) { uendrede++; continue; }
            oppdaterte++;
            if (!skriv) continue;
            a.TjenesteId = instans.Id; a.Type = type; a.Tittel = p.Tittel; a.KildeUrl = p.KildeUrl; a.Dato = p.Dato; a.Hjemmel = p.Hjemmel;
            a.UtfortAvVirksomhetId = utfortAv; a.Merknad = p.Merknad; a.SistEndretAv = brukernavn; a.SistEndretTidspunkt = DateTimeOffset.UtcNow;
            a.Entitetsstatus = "gjeldende";
            db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste_avvik", a.Id, kid, $"kommunemaster: avvik oppdatert ({fil.Kilde})", brukernavn));
        }
        foreach (var g in gamle.Where(g => g.Entitetsstatus == "gjeldende" && !sett.Contains(g.OppdagelsesKilde) && g.Godkjenning is not ("godkjent" or "avvist")))
        {
            historiske++;
            if (!skriv) continue;
            g.Entitetsstatus = "historisk";
            g.SistEndretAv = brukernavn;
            g.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new KommuneAvvikRapport(skriv, fil.Avvik.Count, nye, oppdaterte, uendrede, historiske, nyeInst, ikke, hull);
    }

    /// <summary>Godtar typene med og uten norske bokstaver («egne_vilkår» og «egne_vilkar»). Ukjent gir null.</summary>
    public static string? NormaliserType(string type)
    {
        var t = type.Trim().ToLowerInvariant().Replace('å', 'a').Replace('ø', 'o').Replace('æ', 'e');
        return Avvikstyper.Contains(t) ? t : null;
    }

    // -------------------------------------------------------------- Lesing ---------------------------------------------------------------

    /// <summary>Dekningen for én master: kommunene som har en instans, med antall skjema og avvikene. Bare lesing.</summary>
    public async Task<KommunemasterDekning?> DekningAsync(Guid masterId, CancellationToken ct = default)
    {
        var m = await db.Tjenester.AsNoTracking().FirstOrDefaultAsync(t => t.Id == masterId && t.Tjenestenivaa == Tjenestenivaer.Master, ct);
        if (m is null) return null;
        // [Endret, byggesaken 2026-12-25] Antallet i gruppen masteren gjelder (kommunene, fylkeskommunene eller statsforvalterne).
        // [ENDRET, prosjekteierens avgjørelse 2026-12-25] Med de ekstra medlemmene: fylkeskommunene er 15 med Oslo kommune.
        var gruppe = Masteroppsett.For(m.GjelderForvaltningsniva) ?? Masteroppsett.Kommune;
        var kommuner = await gruppe.Medlemmer(db.Virksomheter).CountAsync(v => v.Livsstatus != "nedlagt", ct);
        var inst = await db.Tjenester.AsNoTracking().Where(t => t.MasterTjenesteId == masterId && t.Entitetsstatus == "gjeldende" && t.VirksomhetId != null)
            .Join(db.Virksomheter, t => t.VirksomhetId, v => v.Id, (t, v) => new { t.Id, t.VirksomhetId, v.Navn, v.Kommunenummer, t.Godkjenning })
            .ToListAsync(ct);
        var ider = inst.Select(i => i.Id).ToList();
        var skjema = await db.HandlingTjenester.Where(h => ider.Contains(h.TjenesteId)).GroupBy(h => h.TjenesteId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var avvik = (await db.TjenesteAvvik.AsNoTracking().Where(a => ider.Contains(a.TjenesteId) && a.Entitetsstatus == "gjeldende").ToListAsync(ct))
            .ToLookup(a => a.TjenesteId);
        var forslag = await db.HandlingMasterforslag.CountAsync(f => f.MasterTjenesteId == masterId && f.Status == "Venter", ct);
        // Kommunene med ventende forslag (skjema som er foreslått koblet til masteren, men ikke godkjent): eieren av handlingens plassholdertjeneste.
        var foreslatte = await db.HandlingMasterforslag.Where(f => f.MasterTjenesteId == masterId && f.Status == "Venter")
            .Join(db.Handlinger, f => f.HandlingId, h => h.Id, (f, h) => h.TjenesteId)
            .Join(db.Tjenester, tid => tid, t => t.Id, (tid, t) => t.VirksomhetId)
            .Join(db.Virksomheter, vid => vid, v => v.Id, (vid, v) => new { v.Id, v.Navn, v.Kommunenummer })
            .GroupBy(x => new { x.Id, x.Navn, x.Kommunenummer })
            .Select(g => new { g.Key.Id, g.Key.Navn, g.Key.Kommunenummer, N = g.Count() }).ToListAsync(ct);
        return new KommunemasterDekning(m.Id, m.Tittel, m.Lovpalagt, m.Pliktart, m.Myndighetskilde, m.LokalVariasjonNiva, m.LokalForskriftHjemmel,
            m.StyresAvLokalPlan == true, m.LokalPrisHjemmel, m.LokalPrisForm, m.Merknader, m.YtreLister,
            kommuner, forslag,
            foreslatte.OrderBy(f => f.Navn).Select(f => new KommuneForslagDto(f.Id, f.Navn, f.Kommunenummer, f.N)).ToList(),
            inst.OrderBy(i => i.Navn).Select(i => new KommuneinstansDto(i.Id, i.VirksomhetId!.Value, i.Navn, i.Kommunenummer, i.Godkjenning,
                skjema.GetValueOrDefault(i.Id), avvik[i.Id].Select(AvvikDto.Fra).ToList())).ToList());
    }

    /// <summary>En kommunes tjenester fra masterne: instansene (lovpålagte, kompetanse og tilleggstyper) og hvor mange lovpålagte mastere som gjelder
    /// kommunen uten egen instans. Bare lesing.</summary>
    /// <param name="gruppenavn">[Ny, prosjekteierens avgjørelse 2026-12-25] Gruppen (forvaltningsnivået til masterne) når virksomheten er medlem av
    /// flere: Oslo kommune er både kommune og fylkeskommune. Uten den, eller når virksomheten ikke er medlem av den, gjelder gruppen for eget
    /// forvaltningsnivå. <see cref="KommunensTjenester.Grupper"/> sier alle gruppene virksomheten er medlem av.</param>
    public async Task<KommunensTjenester?> KommuneAsync(Guid virksomhetId, CancellationToken ct = default, string? gruppenavn = null)
    {
        var v = await db.Virksomheter.AsNoTracking().FirstOrDefaultAsync(x => x.Id == virksomhetId, ct);
        if (v is null) return null;
        var erKommune = v.Forvaltningsniva == Forvaltningsniva;
        // [Endret, byggesaken 2026-12-25] Også fylkeskommunene og statsforvalterne: masterne for virksomhetens eget nivå (kommune for de andre).
        // [ENDRET, prosjekteierens avgjørelse 2026-12-25] Og de gruppene virksomheten er ekstra medlem av (Oslo kommune i fylkeskommunene).
        var grupper = Masteroppsett.GrupperFor(v);
        var gruppe = grupper.FirstOrDefault(g => g.Forvaltningsniva == gruppenavn) ?? grupper.FirstOrDefault() ?? Masteroppsett.Kommune;
        var erMedlem = grupper.Count > 0;
        var mastere = await db.Tjenester.AsNoTracking().Where(t => t.Tjenestenivaa == Tjenestenivaer.Master && t.GjelderForvaltningsniva == gruppe.Forvaltningsniva
                                                                   && t.Entitetsstatus == "gjeldende")
            .Select(t => new { t.Id, t.Tittel, t.Lovpalagt, t.Pliktart, t.LokalVariasjonNiva, t.Tjenesteomrade, t.Merknader, t.OppdagelsesKilde }).ToListAsync(ct);
        var masterIder = mastere.Select(m => m.Id).ToList();
        var inst = await db.Tjenester.AsNoTracking().Where(t => t.VirksomhetId == virksomhetId && t.MasterTjenesteId != null
                                                                && masterIder.Contains(t.MasterTjenesteId.Value) && t.Entitetsstatus == "gjeldende")
            .Select(t => new { t.Id, t.MasterTjenesteId, t.Godkjenning }).ToListAsync(ct);
        var ider = inst.Select(i => i.Id).ToList();
        var skjema = await db.HandlingTjenester.Where(h => ider.Contains(h.TjenesteId)).GroupBy(h => h.TjenesteId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var avvik = (await db.TjenesteAvvik.AsNoTracking().Where(a => ider.Contains(a.TjenesteId) && a.Entitetsstatus == "gjeldende").ToListAsync(ct))
            .ToLookup(a => a.TjenesteId);
        var perMaster = mastere.ToDictionary(m => m.Id);
        var harInstans = inst.Select(i => i.MasterTjenesteId!.Value).ToHashSet();
        var foreslatt = await db.HandlingMasterforslag.Where(f => masterIder.Contains(f.MasterTjenesteId) && f.Status == "Venter")
            .Join(db.Handlinger, f => f.HandlingId, h => h.Id, (f, h) => new { f.MasterTjenesteId, h.TjenesteId })
            .Join(db.Tjenester.Where(t => t.VirksomhetId == virksomhetId), x => x.TjenesteId, t => t.Id, (x, t) => x.MasterTjenesteId)
            .GroupBy(m => m).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var rader = inst.Select(i =>
        {
            var m = perMaster[i.MasterTjenesteId!.Value];
            return new KommunensTjeneste(m.Id, i.Id, m.Tittel, m.Tjenesteomrade, m.Lovpalagt, m.Pliktart, m.LokalVariasjonNiva, i.Godkjenning,
                skjema.GetValueOrDefault(i.Id), 0, avvik[i.Id].Select(AvvikDto.Fra).ToList(), TjenesteUriRegister.Standard.ForKilde(m.OppdagelsesKilde));
        }).Concat(foreslatt.Where(f => !harInstans.Contains(f.Key)).Select(f =>
        {
            var m = perMaster[f.Key];
            return new KommunensTjeneste(m.Id, null, m.Tittel, m.Tjenesteomrade, m.Lovpalagt, m.Pliktart, m.LokalVariasjonNiva, null, 0, f.N, [], TjenesteUriRegister.Standard.ForKilde(m.OppdagelsesKilde));
        })).OrderBy(r => r.Pliktart == "tillegg").ThenBy(r => r.Omrade).ThenBy(r => r.Tittel).ToList();
        // [Endret, byggesaken 2026-12-25] En sentralisert statsforvalteroppgave (docs/42, avgjørelse 6) gjelder bare embetene den er lagt til, og
        // telles ikke som manglende hos de andre.
        var lovpalagte = mastere.Count(m => m.Lovpalagt == true && (harInstans.Contains(m.Id) || !m.Merknader.Any(x => x.StartsWith(Sentralmerknad, StringComparison.Ordinal))));
        var medInstans = rader.Count(r => r.Lovpalagt == true);  // instans eller forslag
        return new KommunensTjenester(v.Id, v.Navn, erKommune, erMedlem ? lovpalagte : 0, erMedlem ? Math.Max(0, lovpalagte - medInstans) : 0, rader,
            erMedlem ? gruppe.Forvaltningsniva : null)
        {
            Grupper = grupper.Select(g => g.Forvaltningsniva).ToList(),
            Medlemsgrunn = gruppe.EkstraMedlemmer.FirstOrDefault(e => e.Organisasjonsnummer == v.Organisasjonsnummer)?.Grunn,
        };
    }

    // -------------------------------------------------------------- Modell ---------------------------------------------------------------

    /// <summary>Modellen for de nye feltene og tabellen, kalt fra <see cref="RegelIdeDbContext"/>.</summary>
    public static void Konfigurer(ModelBuilder b, bool sqlite)
    {
        b.Entity<TjenesteEntitet>(e =>
        {
            e.Property(x => x.Lovpalagt).HasColumnName("lovpalagt");
            e.Property(x => x.Pliktart).HasColumnName("pliktart");
            e.Property(x => x.LokalVariasjonNiva).HasColumnName("lokal_variasjon_niva");
            e.Property(x => x.LokalForskriftHjemmel).HasColumnName("lokal_forskrift_hjemmel");
            e.Property(x => x.StyresAvLokalPlan).HasColumnName("styres_av_lokal_plan");
            e.Property(x => x.Myndighetskilde).HasColumnName("myndighetskilde");
            e.Property(x => x.LokalPrisHjemmel).HasColumnName("lokal_pris_hjemmel");
            e.Property(x => x.LokalPrisForm).HasColumnName("lokal_pris_form");
            e.Property(x => x.YtreLister).HasColumnName("ytre_lister").HasDefaultValueSql("'{}'");
            e.Property(x => x.Merknader).HasColumnName("merknader").HasDefaultValueSql("'{}'");
            e.ToTable(t =>
            {
                t.HasCheckConstraint("ck_tjenester_lokal_variasjon_niva",
                    "lokal_variasjon_niva IS NULL OR lokal_variasjon_niva IN ('nasjonalt_lik', 'lokalt_skjonn', 'lokal_forskrift_mulig', 'lokal_forskrift_pakrevd')");
                t.HasCheckConstraint("ck_tjenester_pliktart", "pliktart IS NULL OR pliktart IN ('plikt', 'kompetanse', 'tillegg')");
                t.HasCheckConstraint("ck_tjenester_myndighetskilde",
                    "myndighetskilde IS NULL OR myndighetskilde IN ('lov_direkte', 'forskrift_tillagt', 'delegert_statlig')");
            });
        });
        b.Entity<TjenesteAvvikEntitet>(e =>
        {
            e.ToTable("tjeneste_avvik", t =>
            {
                t.HasCheckConstraint("ck_tjeneste_avvik_type",
                    "type IN ('lokal_forskrift', 'egne_vilkar', 'egenbetaling', 'utfort_av_vertskommune', 'annet')");
                t.HasCheckConstraint("ck_tjeneste_avvik_godkjenning",
                    "godkjenning IN ('godkjent', 'faglig_vurdert', 'maskinelt_foreslatt', 'manuelt_foreslatt', 'avvist')");
            });
            e.HasKey(x => x.Id).HasName("tjeneste_avvik_pkey");
            e.Property(x => x.TjenesteId).HasColumnName("tjeneste_id");
            e.Property(x => x.Type).HasColumnName("type");
            e.Property(x => x.Tittel).HasColumnName("tittel");
            e.Property(x => x.KildeUrl).HasColumnName("kilde_url");
            e.Property(x => x.Dato).HasColumnName("dato");
            e.Property(x => x.Hjemmel).HasColumnName("hjemmel");
            e.Property(x => x.UtfortAvVirksomhetId).HasColumnName("utfort_av_virksomhet_id");
            e.Property(x => x.Merknad).HasColumnName("merknad");
            e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
            e.Property(x => x.Godkjenning).HasColumnName("godkjenning").HasDefaultValue("maskinelt_foreslatt");
            e.Property(x => x.Entitetsstatus).HasColumnName("entitetsstatus").HasDefaultValue("gjeldende");
            e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
            e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
            e.Property(x => x.SistEndretAv).HasColumnName("sist_endret_av");
            e.Property(x => x.SistEndretTidspunkt).HasColumnName("sist_endret_tidspunkt");
            e.HasOne<TjenesteEntitet>().WithMany().HasForeignKey(x => x.TjenesteId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Virksomhet>().WithMany().HasForeignKey(x => x.UtfortAvVirksomhetId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => x.TjenesteId).HasDatabaseName("ix_tjeneste_avvik_tjeneste");
            e.HasIndex(x => new { x.TjenesteId, x.OppdagelsesKilde }).IsUnique().HasDatabaseName("ux_tjeneste_avvik_kilde");
        });
    }
}

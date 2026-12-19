using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Én rettskilde i <see cref="DepartementetBindingRapport"/>: «departementet» bundet til ett
/// departement. <see cref="Grunnlag"/>: <c>ressortvedtak</c> (hjemmel i korpus, ressortforslaget sier det samme som Lovdata) | <c>lovdata</c> |
/// <c>lovdata_utgatt_navn</c>. <see cref="Utfall"/>: <c>skrives</c> | <c>finnes</c> (en binding for hele kilden finnes alt) | <c>avvist</c>.</summary>
public sealed record DepartementetBinding(Guid RettskildeId, string Tittel, string? Eli, Guid DepartementId, string Departement, string Grunnlag,
    string Utfall, IReadOnlyList<string> Merknader);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] En rettskilde der «departementet» ikke kan bindes entydig. Den blir et funn.
/// <see cref="Grunn"/> er en stabil kode (se <see cref="DepartementetBindingTjeneste.Grunner"/>).</summary>
public sealed record DepartementetFunn(Guid RettskildeId, string Tittel, string? Eli, string Grunn, string Kategori, string? Undertype, string Forklaring,
    string Utfall);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] En lovspesifikk rolle «departementet» (fasitene, f.eks. helse- og omsorgstjenesteloven) og
/// departementet som får I <c>innehar</c> den, så kantene på rollen kommer fram hos departementet.</summary>
public sealed record DepartementetRolle(Guid RolleId, string Lov, Guid? DepartementId, string? Departement, int Kanter, string Utfall, string? Grunn);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Svaret på <c>POST /api/navneformer/generiske/departementet-bindinger[?skriv=true]</c>. Tallene
/// er de skrivingen gir, også i tørrkjøringen (samme arbeid i en transaksjon som rulles tilbake).</summary>
public sealed record DepartementetBindingRapport(bool Skrevet, Guid NavneformId, int Rettskilder, int NyeBindinger, int Finnes, int NyeFunn,
    IReadOnlyDictionary<string, int> PerDepartement, IReadOnlyDictionary<string, int> PerGrunnlag, IReadOnlyDictionary<string, int> FunnPerGrunn,
    IReadOnlyList<DepartementetBinding> Bindinger, IReadOnlyList<DepartementetFunn> Funn, IReadOnlyList<DepartementetRolle> Roller)
{
    /// <summary>Taggene av «departementet» i leddene der departementet har en kant med hjemmel: utfall (<c>opprettet</c>, <c>finnes</c>,
    /// <c>kolliderer</c>, <c>uten_eier</c>) → antall.</summary>
    public IReadOnlyDictionary<string, int> Tagger { get; init; } = new Dictionary<string, int>();
}

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-18, docs/37 §14] Binder den generiske navneformen «departementet» i hver gjeldende lov og forskrift der ordet
/// står, til det departementet som menes, slik at en tagg av ordet peker på et bestemt departement og kantene kommer fram hos det.
/// <para>
/// <b>Hvilket departement.</b> Standardregelen «Ansvarlig departement» (<see cref="GeneriskStandardregelTjeneste"/>, #394) avgjør: en vurdert
/// ressortkant for hele loven (organiseringsvedtakene), ellers Lovdatas felt «Ansvarlig departement» (sekundær kilde), og et utgått navn i feltet følges
/// gjennom navnehistorikken til det departementet som har navnet nå. Et ressortforslag som ikke er vurdert, brukes ikke som svar; sier det det samme som
/// Lovdata og har hjemmel i korpus, blir det bindingens hjemmel (<c>ressortvedtak</c>).
/// </para>
/// <para>
/// <b>Ingen gjetting.</b> Bindingen skrives ikke, og kilden blir et funn (<see cref="Grunner"/>), når regelen ikke gir svar (flere departementer i
/// Lovdata, et navn som bare fører til et nedlagt departement, ingen kilde), når kilden definerer ordet selv, når en del av loven er lagt til et annet
/// departement, eller når ressortforslaget og Lovdata spriker. Et nedlagt departement følges ikke videre langs etterfølgerkantene: kjeden deler seg
/// (Arbeids- og inkluderingsdepartementet har to etterfølgere), og hvem som fikk ansvaret for akkurat denne loven, avgjøres av ressortvedtaket.
/// </para>
/// <para>
/// Bindingene er forslag (<c>maskinelt_foreslatt</c>). Oppslaget bruker bare vurderte bindinger, så standardregelen svarer som før til et menneske har
/// vurdert dem. Tørrkjøring er standard, og operasjonen er idempotent: en kilde med en binding for hele kilden (også en avvist), eller et funn med samme
/// nøkkel, hoppes over.
/// </para>
/// </summary>
public sealed class DepartementetBindingTjeneste(RegelIdeDbContext db, StrukturkantTjeneste strukturkanter)
{
    public const string Term = "departementet";
    public const string OppdagelsesKilde = "monster:departementet-ansvarlig";
    public const string FunnNokkelPrefiks = "departementet-binding:";
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-18, docs/37 §14";

    /// <summary>Grunnene til at «departementet» ikke bindes, med kategori og undertype i funnlista.</summary>
    public static readonly IReadOnlyDictionary<string, (string Kategori, string? Undertype, string Tekst)> Grunner =
        new Dictionary<string, (string, string?, string)>
        {
            ["flere_departementer"] = (Funn.UklarhetHull, "hull", "Lovdata oppgir flere ansvarlige departementer, og kilden sier ikke hvilket «departementet» er."),
            ["nedlagt_departement"] = (Funn.UtgattAktor, "nedlagt_aktor", "Lovdata oppgir et departement som er nedlagt, og hvem som har ansvaret for kilden nå, står ikke i et ressortvedtak i korpuset."),
            ["navnet_finnes_ikke"] = (Funn.UtgattAktor, "utgatt_navn", "Lovdata oppgir et departementsnavn som ikke finnes i katalogen eller i navnehistorikken."),
            ["navnet_brukt_av_flere"] = (Funn.UtgattAktor, "utgatt_navn", "Lovdata oppgir et navn flere departementer har hatt, og datoen skiller dem ikke."),
            ["ingen_kilde"] = (Funn.UklarhetHull, "hull", "Verken ressortvedtakene i korpuset eller Lovdata sier hvilket departement som har ansvaret for kilden."),
            ["kilden_definerer"] = (Funn.UklarhetHull, "hull", "Kilden definerer selv hva «departementet» betyr. Definisjonen går foran standardregelen."),
            ["del_av_loven"] = (Funn.UklarhetHull, "hull", "En del av loven er lagt til et annet departement, så «departementet» kan bety ulike departementer i ulike deler."),
            ["kildene_spriker"] = (Funn.UklarhetHull, "hull", "Ressortforslaget og Lovdata oppgir ulike departementer."),
            ["ikke_departement"] = (Funn.UklarhetHull, "hull", "Lovdata oppgir et organ som ikke er et departement (Stortinget, Statsministerens kontor), så det sier ikke hvilket departement «departementet» er."),
            ["annet_departement_navngitt"] = (Funn.UklarhetHull, "hull", "Et annet departement er navngitt i et ledd der «departementet» står (typisk en delegerings- eller ikrafttredelsesforskrift), så ordet kan vise til det."),
            ["departementet_saken_horer_under"] = (Funn.UklarhetHull, "hull", "Kilden bruker «vedkommende departement» eller viser til et overordnet eller eget departement, så «departementet» kan bety det departementet saken hører under, ikke ett bestemt."),
            ["annet"] = (Funn.UklarhetHull, "hull", "Standardregelen gir ikke svar."),
        };

    private static readonly Regex Definisjon = new(@"(?<![\p{L}])(med|ved)\s+«?departementet»?\s+(menes|meinast|forstås|forstås)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Kilden definerer «departementet» (ren funksjon, for testene).</summary>
    public static bool DefinererOrdet(string tekst) => Definisjon.IsMatch(tekst);

    public async Task<DepartementetBindingRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            var rapport = await GjorAsync(bruker, ct) with { Skrevet = skriv };
            if (skriv && tx is not null) await tx.CommitAsync(ct);
            else if (tx is not null) await tx.RollbackAsync(ct);
            if (!skriv) db.ChangeTracker.Clear();
            return rapport;
        }
        catch
        {
            if (tx is not null) await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<DepartementetBindingRapport> GjorAsync(string bruker, CancellationToken ct)
    {
        var generiske = new GeneriskNavneformTjeneste(db);
        var navneform = await generiske.FinnAsync(Term, ct)
            ?? throw new InvalidOperationException("Den generiske navneformen «departementet» finnes ikke. Ingenting skrives.");
        var regler = new GeneriskStandardregelTjeneste(db);
        var funnTjeneste = new FunnTjeneste(db);

        var monster = $@"\m{Term}\M";
        var ider = await db.Database.SqlQueryRaw<Guid>(
            """
            SELECT DISTINCT r."Id" AS "Value" FROM rettskilder r JOIN rettskilde_noder n ON n.rettskilde_id = r."Id"
            WHERE r.entitetsstatus = 'gjeldende' AND r.importrolle = 'primaer' AND n.entitetsstatus = 'gjeldende' AND n.tekst ~* {0}
            """, monster).ToListAsync(ct);
        var kilder = await db.Rettskilder.Where(r => ider.Contains(r.Id))
            .Select(r => new { r.Id, r.Eli, Tittel = r.Kortnavn ?? r.Tittel, r.AnsvarligDepartement }).ToListAsync(ct);
        var bindinger = new List<DepartementetBinding>();
        var funn = new List<DepartementetFunn>();
        var visning = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var oppslag = new VirksomhetOppslagTjeneste(db);
        var identitet = new AktoridentitetTjeneste(db, new TekstTaggTjeneste(db, oppslag), oppslag);
        var tagger = new Dictionary<string, int>();
        var departementsnavn = await DepartementsnavnAsync(ct);

        foreach (var k in kilder.OrderBy(k => k.Tittel, StringComparer.Ordinal))
        {
            // Idempotens: en binding for hele kilden (ikke en forekomst eller et spenn) i verket, også en avvist.
            var tidligere = await db.NavneformBindinger.Where(b => b.NavneformId == navneform.Id && b.Entitetsstatus == "gjeldende" && b.TekstTaggId == null
                    && b.ParagrafspennJson == "[]"
                    && (b.RettskildeId == k.Id || (k.Eli != null && db.Rettskilder.Any(r => r.Id == b.RettskildeId && r.Eli == k.Eli))))
                .Select(b => new { b.Status, b.TilVirksomhetId }).ToListAsync(ct);
            var svar = (await regler.LosAsync(Term, k.Id, null, ct))!;
            if (tidligere.Count > 0)
            {
                var t = tidligere.OrderBy(x => x.Status == Strukturkanter.Avvist ? 1 : 0).First();
                var vid = t.TilVirksomhetId ?? Guid.Empty;
                bindinger.Add(new(k.Id, k.Tittel, k.Eli, vid, visning.GetValueOrDefault(vid) ?? "(ikke en aktør)", "eksisterende",
                    t.Status == Strukturkanter.Avvist ? "avvist" : "finnes", []));
                if (t.Status != Strukturkanter.Avvist && t.TilVirksomhetId is { } bundet) await TaggAsync(identitet, navneform.Id, k.Id, bundet, tagger, bruker, ct);
                continue;
            }
            var noder = await db.RettskildeNoder.Where(n => n.RettskildeId == k.Id && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                    && Regex.IsMatch(n.Tekst, monster, RegexOptions.IgnoreCase))
                .OrderBy(n => n.Sorteringsrekkefolge).Select(n => new { n.Eid, Tekst = n.Tekst! }).ToListAsync(ct);

            var grunn = Grunn(svar, noder.Any(n => DefinererOrdet(n.Tekst)));
            if (grunn is not null)
            {
                funn.Add(await FunnAsync(funnTjeneste, navneform.Id, k.Id, k.Tittel, k.Eli, noder.FirstOrDefault()?.Eid, grunn, svar, k.AnsvarligDepartement,
                    bruker, ct));
                continue;
            }

            var dept = svar.Referent!.VirksomhetId!.Value;
            var deptNavn = visning.GetValueOrDefault(dept) ?? svar.ReferentVisning!.Navn;
            // [Ny, presisjonsmålingen 2026-12-19] «vedkommende departement», «sitt overordnede departement»: kilden bruker ordet om det
            // departementet saken hører under, så det er ikke ett bestemt departement.
            if (await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == k.Id && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                    && Regex.IsMatch(n.Tekst, VariabeltPostgres, RegexOptions.IgnoreCase), ct))
            {
                funn.Add(await FunnAsync(funnTjeneste, navneform.Id, k.Id, k.Tittel, k.Eli, noder.FirstOrDefault()?.Eid, "departementet_saken_horer_under",
                    svar, k.AnsvarligDepartement, bruker, ct));
                continue;
            }
            // [Ny, juristrunden 2026-12-18] Et annet departement er navngitt i et ledd der «departementet» står (delegerings- og
            // ikrafttredelsesforskrifter, «Helse- og omsorgsdepartementet eller den departementet bemyndiger»): ordet kan vise til det.
            var andre = noder.SelectMany(n => AndreDepartementer(n.Tekst, departementsnavn, dept).Select(a => (n.Eid, Navn: a))).ToList();
            if (andre.Count > 0)
            {
                var ekstra = $" Navngitt i kilden: {string.Join(", ", andre.Select(a => a.Navn).Distinct().Take(3))} ({andre[0].Eid}).";
                funn.Add(await FunnAsync(funnTjeneste, navneform.Id, k.Id, k.Tittel, k.Eli, andre[0].Eid, "annet_departement_navngitt",
                    svar with { Forklaring = svar.Forklaring + ekstra }, k.AnsvarligDepartement, bruker, ct));
                continue;
            }
            // Et ressortforslag som sier det samme og har hjemmel i korpus, blir hjemmelen. Ellers er Lovdata kilden.
            var ressort = await RessortHjemmelAsync(svar, dept, ct);
            var felt = string.Join(", ", k.AnsvarligDepartement ?? []);
            var grunnlag = ressort is not null ? "ressortvedtak" : svar.Rute ?? "lovdata";
            var begrunnelse = $"Maskinelt forslag ({Avgjorelse}) etter standardregelen «Ansvarlig departement». {svar.Forklaring}"
                + (svar.Merknader.Count > 0 ? " Merknader: " + string.Join(" ", svar.Merknader) : "");
            NyNavneformBinding ny = ressort is { } h
                ? new(navneform.Id, k.Id, Kantnode.Virksomhet(dept), HjemmelRettskildeId: h.RettskildeId, HjemmelEid: h.Eid,
                    Kunnskapsstatus: Strukturkanter.Fortolkning, Tolkningsargumenter: ["kontekst_system"],
                    Begrunnelse: begrunnelse + $" Ressortvedtaket gir {deptNavn} forvaltningsansvaret for loven (forslag, ikke vurdert), og Lovdata oppgir det "
                        + "samme. «departementet» i loven leses som departementet som forvalter loven.",
                    Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde)
                : new(navneform.Id, k.Id, Kantnode.Virksomhet(dept),
                    KildeUtenforKorpusTekst: $"Lovdata, feltet «Ansvarlig departement» for «{k.Tittel}»: {felt}."
                        + (svar.Rute == StandardregelRute.LovdataUtgattNavn ? $" Navnet er utgått; navnehistorikken fører det til {deptNavn}." : ""),
                    KildeUtenforKorpusLenke: k.Eli, KildeUtenforKorpusType: Strukturkanter.Register,
                    KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer, Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
                    Begrunnelse: begrunnelse, Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde);
            await generiske.OpprettBindingAsync(ny, bruker, ct);
            bindinger.Add(new(k.Id, k.Tittel, k.Eli, dept, deptNavn, grunnlag, "skrives", svar.Merknader));
            await TaggAsync(identitet, navneform.Id, k.Id, dept, tagger, bruker, ct);
        }

        var roller = await RollerAsync(regler, visning, bruker, ct);
        var nye = bindinger.Where(b => b.Utfall == "skrives").ToList();
        return new(false, navneform.Id, kilder.Count, nye.Count, bindinger.Count(b => b.Utfall != "skrives"), funn.Count(f => f.Utfall == "skrives"),
            Telling(nye.Select(b => b.Departement)), Telling(nye.Select(b => b.Grunnlag)), Telling(funn.Select(f => f.Grunn)), bindinger, funn, roller)
        { Tagger = tagger };
    }

    private static readonly Regex Ordet = new(@"(?<![\p{L}\p{N}\-])departementet(?![\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>
    /// Tagger «departementet» i leddene der det bundne departementet har en gjeldende kant (ikke avvist) med hjemmel i kilden (sameloven § 2-1 tredje
    /// ledd hadde kanten, men ikke taggen). Taggen peker på den generiske navneformen; bindingen sier hvilket departement den betyr. En annen tagg på
    /// samme sted (rollen «departementet» i helse- og omsorgstjenesteloven) står, og telles som <c>kolliderer</c>.
    /// </summary>
    private async Task TaggAsync(AktoridentitetTjeneste identitet, Guid navneformId, Guid rettskildeId, Guid dept, Dictionary<string, int> tagger, string bruker,
        CancellationToken ct)
    {
        var eider = await strukturkanter.GjeldendeInklAvviste.Where(k => k.HjemmelRettskildeId == rettskildeId && k.HjemmelEid != null
                && k.Status != Strukturkanter.Avvist && (k.FraVirksomhetId == dept || k.TilVirksomhetId == dept))
            .Select(k => k.HjemmelEid!).Distinct().ToListAsync(ct);
        if (eider.Count == 0) return;
        var noder = await db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && eider.Contains(n.Eid!) && n.Entitetsstatus == "gjeldende"
                && !n.Opphevet && n.Tekst != null)
            .Select(n => new { n.Eid, Tekst = n.Tekst! }).ToListAsync(ct);
        foreach (var n in noder)
        {
            foreach (Match m in Ordet.Matches(n.Tekst))
            {
                var (utfall, _) = await identitet.TaggForekomstAsync(rettskildeId, n.Eid!, n.Tekst, m.Index, m.Index + m.Length, navneformId, bruker, ct);
                tagger[utfall] = tagger.GetValueOrDefault(utfall) + 1;
            }
        }
    }

    /// <summary>Alle departementsnavn vi kjenner (også nedlagte og utgåtte navneformer), med små bokstaver → aktørene som har hatt navnet (et gammelt
    /// navn som også er utgått navneform hos dagens departement, gir begge).</summary>
    private async Task<Dictionary<string, IReadOnlySet<Guid>>> DepartementsnavnAsync(CancellationToken ct)
    {
        var aktorer = await db.Virksomheter.AsNoTracking().Where(v => v.Godkjenning != Strukturkanter.Avvist && EF.Functions.ILike(v.Navn, "%departement%"))
            .Select(v => new { v.Id, v.Navn }).ToListAsync(ct);
        var ider = aktorer.Select(a => a.Id).ToList();
        var former = await db.Begreper.AsNoTracking().Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null
                && ider.Contains(b.VirksomhetReferanseId!.Value) && b.Godkjenning != Strukturkanter.Avvist && b.Navneformgrunn != "generisk")
            .Select(b => new { Id = b.VirksomhetReferanseId!.Value, Navn = b.Term }).ToListAsync(ct);
        var ut = new Dictionary<string, HashSet<Guid>>(StringComparer.Ordinal);
        foreach (var (navn, id) in aktorer.Select(a => (a.Navn, a.Id)).Concat(former.Select(f => (f.Navn, f.Id))))
        {
            var n = navn.Trim().ToLowerInvariant();
            if (!n.Contains("departement", StringComparison.Ordinal) || n is Term or "departement") continue;
            if (!ut.TryGetValue(n, out var e)) ut[n] = e = [];
            e.Add(id);
        }
        return ut.ToDictionary(x => x.Key, x => (IReadOnlySet<Guid>)x.Value, StringComparer.Ordinal);
    }

    /// <summary>Uttrykk for «det departementet saken hører under» (Postgres- og .NET-regex).</summary>
    public const string VariabeltPostgres =
        @"(vedkommende|vedkomande|vedkommande|rette|overordnede?|overordna|eget|eige|sitt|sitt eget|aktuelle) departement";

    public static bool VariabeltDepartement(string tekst) => Regex.IsMatch(tekst, VariabeltPostgres, RegexOptions.IgnoreCase);

    private static readonly Regex Ord = new(@"[\p{L}\-]+", RegexOptions.Compiled);

    /// <summary>Departementer navngitt i teksten som ikke er <paramref name="dept"/> (ren funksjon, for testene). Et navn er et ord som slutter på
    /// «departement(et/ets)», med opptil fire ord foran; lengste kjente navn vinner. Ukjente navn telles ikke (et utenlandsk departement).
    /// «Departementet for handel og skipsfart» og andre navn som begynner med ordet selv, er ikke med.</summary>
    public static IReadOnlyList<string> AndreDepartementer(string tekst, IReadOnlyDictionary<string, IReadOnlySet<Guid>> navn, Guid dept)
    {
        var ord = Ord.Matches(tekst);
        var ut = new List<string>();
        for (var i = 0; i < ord.Count; i++)
        {
            var w = ord[i].Value.ToLowerInvariant();
            if (!Regex.IsMatch(w, "departement(et|ets|s)?$") || w is "departementet" or "departementets" or "departement" or "departements") continue;
            for (var j = Math.Max(0, i - 4); j <= i; j++)
            {
                var kandidat = tekst[ord[j].Index..(ord[i].Index + ord[i].Length)];
                var n = Regex.Replace(kandidat.ToLowerInvariant(), @"\s+", " ");
                var varianter = new[] { n, n.EndsWith("ets") ? n[..^1] : n, n.EndsWith("departement") ? n + "et" : n, n.EndsWith("departements") ? n[..^1] + "et" : n };
                var treff = varianter.FirstOrDefault(navn.ContainsKey);
                if (treff is null) continue;
                if (!navn[treff].Contains(dept)) ut.Add(kandidat);
                break;
            }
        }
        return ut.Distinct().ToList();
    }

    private static IReadOnlyDictionary<string, int> Telling(IEnumerable<string> verdier) =>
        verdier.GroupBy(v => v).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count());

    /// <summary>Grunnen til at «departementet» ikke bindes i kilden, eller null når svaret er entydig.</summary>
    public static string? Grunn(StandardregelSvar svar, bool definerer)
    {
        if (definerer) return "kilden_definerer";
        if (svar.Utfall != StandardregelUtfall.Lost)
        {
            var f = svar.Forklaring;
            return f.Contains("brukt av flere departementer over tid", StringComparison.Ordinal) ? "navnet_brukt_av_flere"
                : f.Contains("flere departementer", StringComparison.Ordinal) ? "flere_departementer"
                : f.Contains("bare til et nedlagt departement", StringComparison.Ordinal) ? "nedlagt_departement"
                : f.Contains("finnes ikke som et departement", StringComparison.Ordinal) ? "navnet_finnes_ikke"
                : f.StartsWith("Ingen vurdert ressortfordeling for rettskilden, og Lovdata oppgir ikke", StringComparison.Ordinal) ? "ingen_kilde"
                : "annet";
        }
        if (svar.Referent?.VirksomhetId is null) return "annet";
        var referent = svar.ReferentVisning?.Navn ?? "";
        // Stortinget (skattevedtakene) og Statsministerens kontor (regjeringsinstruksen, endringer i departementsstrukturen) er ikke departementer:
        // der betyr «departementet» et annet organ eller et hvilket som helst departement.
        if (!referent.Contains("departement", StringComparison.OrdinalIgnoreCase)) return "ikke_departement";
        if (svar.Merknader.Any(m => m.StartsWith("En del av loven er lagt til", StringComparison.Ordinal)
                && !m.StartsWith($"En del av loven er lagt til {referent} ", StringComparison.OrdinalIgnoreCase)))
        {
            return "del_av_loven";
        }
        if (svar.Merknader.Any(m => m.Contains("avviker fra", StringComparison.Ordinal))) return "kildene_spriker";
        if (svar.ReferentNedlagt is not null) return "nedlagt_departement";
        return null;
    }

    /// <summary>Hjemmelen til et ressortforslag for hele loven som gir det samme departementet, eller null.</summary>
    private async Task<(Guid RettskildeId, string Eid)?> RessortHjemmelAsync(StandardregelSvar svar, Guid dept, CancellationToken ct)
    {
        var kantIder = svar.Premisser.Where(p => p.Type == "ressortkant" && p.KantId is not null && p.HjemmelRettskildeId is not null && p.HjemmelEid is not null)
            .Select(p => p.KantId!.Value).ToList();
        if (kantIder.Count == 0) return null;
        var kanter = await db.Strukturkanter.Where(k => kantIder.Contains(k.Id) && k.Status != Strukturkanter.Avvist)
            .Select(k => new { k.FraVirksomhetId, k.HjemmelRettskildeId, k.HjemmelEid }).ToListAsync(ct);
        if (kanter.Count == 0 || kanter.Any(k => k.FraVirksomhetId != dept)) return null;
        var h = kanter[0];
        var finnes = await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == h.HjemmelRettskildeId && n.Eid == h.HjemmelEid && n.Entitetsstatus == "gjeldende", ct);
        return finnes ? (h.HjemmelRettskildeId!.Value, h.HjemmelEid!) : null;
    }

    private async Task<DepartementetFunn> FunnAsync(FunnTjeneste funnTjeneste, Guid navneformId, Guid rettskildeId, string tittel, string? eli, string? eid,
        string grunn, StandardregelSvar svar, List<string>? lovdata, string bruker, CancellationToken ct)
    {
        var (kategori, undertype, tekst) = Grunner[grunn];
        var nokkel = FunnNokkelPrefiks + (eli is null ? rettskildeId.ToString() : eli.Replace("https://lovdata.no/eli/", "", StringComparison.Ordinal));
        var finnes = await db.Funn.AnyAsync(f => f.EksternNokkel == nokkel, ct);
        var forklaring = $"{tekst} Standardregelen: {svar.Forklaring}" + (svar.Merknader.Count > 0 ? " " + string.Join(" ", svar.Merknader) : "");
        if (finnes) return new(rettskildeId, tittel, eli, grunn, kategori, undertype, forklaring, "finnes");
        var koblinger = new List<NyKobling>();
        if (eli is not null)
        {
            koblinger.Add(new(Funn.GjelderBestemmelse, eid is null ? tittel : $"{tittel}, der «departementet» står første gang", RettskildeEli: eli, Eid: eid,
                QuoteExact: eid is null ? null : Term));
        }
        koblinger.Add(new(Funn.Navneform, "«departementet» (generisk navneform)", BegrepId: navneformId));
        foreach (var navn in (lovdata ?? []).Distinct())
        {
            if (await new VirksomhetOppslagTjeneste(db).FinnVirksomhetIdForNavnEllerNavneformAsync(navn, ct) is { } vid)
            {
                koblinger.Add(new(Funn.BerortAktor, $"{navn} (Lovdatas felt «Ansvarlig departement»)", VirksomhetId: vid));
            }
        }
        await funnTjeneste.OpprettAsync(new NyttFunn(kategori, undertype, $"«departementet» kan ikke bindes: {tittel}",
            $"{tekst} Lovdata oppgir: {(lovdata is { Count: > 0 } ? string.Join(", ", lovdata) : "ingenting")}. Bindingen er ikke gjort; det gjettes ikke.",
            OppdagelsesKilde, InternMerknad: $"{Avgjorelse}. Standardregelen: {svar.Forklaring}", FunnetI: tittel, EksternNokkel: nokkel,
            Koblinger: koblinger), bruker, ct);
        return new(rettskildeId, tittel, eli, grunn, kategori, undertype, forklaring, "skrives");
    }

    /// <summary>De lovspesifikke rollene «departementet» (fra fasitene): departementet loven gir, får I <c>innehar</c> rollen, så kantene på rollen
    /// arves av det (<see cref="KompetanseViaKlasseTjeneste"/>). Samme regel og samme sperrer som bindingen.</summary>
    private async Task<List<DepartementetRolle>> RollerAsync(GeneriskStandardregelTjeneste regler, IReadOnlyDictionary<Guid, string> visning, string bruker,
        CancellationToken ct)
    {
        var ut = new List<DepartementetRolle>();
        var roller = await db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Rolle && b.Entitetsstatus == "gjeldende" && b.Term.ToLower() == Term
                && b.LovkildeId != null && b.Godkjenning != Strukturkanter.Avvist)
            .Select(b => new { b.Id, LovkildeId = b.LovkildeId!.Value }).ToListAsync(ct);
        foreach (var rolle in roller)
        {
            var lov = await db.Rettskilder.Where(r => r.Id == rolle.LovkildeId).Select(r => new { r.Eli, Tittel = r.Kortnavn ?? r.Tittel }).FirstAsync(ct);
            var gjeldende = lov.Eli is null ? rolle.LovkildeId
                : await db.Rettskilder.Where(r => r.Eli == lov.Eli && r.Entitetsstatus == "gjeldende").Select(r => r.Id).FirstOrDefaultAsync(ct);
            var kanter = await db.Strukturkanter.CountAsync(k => (k.FraBegrepId == rolle.Id || k.TilBegrepId == rolle.Id) && k.Status != Strukturkanter.Avvist, ct);
            if (gjeldende == Guid.Empty)
            {
                ut.Add(new(rolle.Id, lov.Tittel, null, null, kanter, "ikke_gjort", "Loven har ingen gjeldende versjon i korpuset."));
                continue;
            }
            var svar = (await regler.LosAsync(Term, gjeldende, null, ct))!;
            var definerer = await db.RettskildeNoder.Where(n => n.RettskildeId == gjeldende && n.Entitetsstatus == "gjeldende" && n.Tekst != null)
                .AnyAsync(n => Regex.IsMatch(n.Tekst!, @"(med|ved)\s+«?departementet»?\s+(menes|meinast|forstås)", RegexOptions.IgnoreCase), ct);
            if (Grunn(svar, definerer) is { } grunn)
            {
                ut.Add(new(rolle.Id, lov.Tittel, null, null, kanter, "ikke_gjort", $"{grunn}: {svar.Forklaring}"));
                continue;
            }
            var dept = svar.Referent!.VirksomhetId!.Value;
            var navn = visning.GetValueOrDefault(dept) ?? svar.ReferentVisning!.Navn;
            var finnes = await strukturkanter.GjeldendeInklAvviste.Where(k => k.Kategori == Strukturkanter.Rolleinnehav && k.TilBegrepId == rolle.Id)
                .Select(k => new { k.Status, k.FraVirksomhetId }).ToListAsync(ct);
            if (finnes.Any(f => f.Status == Strukturkanter.Avvist && f.FraVirksomhetId == dept))
            {
                ut.Add(new(rolle.Id, lov.Tittel, dept, navn, kanter, "avvist", null));
                continue;
            }
            if (finnes.Any(f => f.Status != Strukturkanter.Avvist))
            {
                ut.Add(new(rolle.Id, lov.Tittel, dept, navn, kanter, "finnes", null));
                continue;
            }
            var felt = string.Join(", ", await db.Rettskilder.Where(r => r.Id == gjeldende).Select(r => r.AnsvarligDepartement).FirstAsync(ct) ?? []);
            await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Rolleinnehav, Strukturkanter.Innehar, Kantnode.Virksomhet(dept),
                Kantnode.Begrep(rolle.Id), KildeUtenforKorpusTekst: $"Lovdata, feltet «Ansvarlig departement» for «{lov.Tittel}»: {felt}.",
                KildeUtenforKorpusLenke: lov.Eli, Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde,
                KildeUtenforKorpusType: Strukturkanter.Register, KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer,
                Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
                Begrunnelse: $"Maskinelt forslag ({Avgjorelse}). Rollen «departementet» i {lov.Tittel} er det departementet som forvalter loven. "
                    + svar.Forklaring), bruker, ct);
            ut.Add(new(rolle.Id, lov.Tittel, dept, navn, kanter, "skrives", null));
        }
        return ut;
    }
}

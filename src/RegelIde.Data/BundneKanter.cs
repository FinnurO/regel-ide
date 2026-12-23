using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 «aktørlista, fire krav» krav 4] En kant med en generisk betegnelse som fra eller til («departementet»), der
/// betegnelsen i denne rettskilden er bundet til én bestemt aktør. <see cref="Posisjon"/>: <c>fra</c> eller <c>til</c>. <see cref="Kilde"/>:
/// <c>binding</c> (en vurdert navneformbinding) eller <c>regel</c> (standardregelen for termen). <see cref="Rute"/> er standardregelens rute
/// (<c>ressortfordeling</c>, <c>lovdata_felt</c> …) eller null.</summary>
public sealed record BundenKant(Guid KantId, Guid AktorId, string Posisjon, string Term, string Kilde, string? BindingStatus, string? Rute)
{
    /// <summary>[Ny, byggesaken 2026-12-23 «departementet» på kantene] Aktøren er selv part i kanten (lasteren løste «departementet» til
    /// departementet da kanten ble laget), men leddet nevner den bare med betegnelsen. Kanten står da her og ikke blant de egne koblingene
    /// («aktøren er nevnt med navn»). False for en kant med et begrep (rollen «departementet») som part.</summary>
    public bool Direkte { get; init; }

    /// <summary>[Ny, byggesaken 2026-12-23] For <see cref="Kilde"/> <c>funn</c>: tittelen på funnet som sier at «departementet» ikke kan bindes
    /// entydig i rettskilden.</summary>
    public string? Funn { get; init; }
}

/// <summary>
/// [Ny, oppdraget 2026-12-18 krav 4] Kantene der en generisk betegnelse i lovteksten («departementet», «tingretten») er bundet til en bestemt aktør i
/// rettskilden kanten har hjemmel i. Bindingene lages andre steder (navneformbindingene, standardreglene); her leses de bare, med
/// <see cref="GeneriskNavneformTjeneste.LosOppAsync"/> for noden kanten har hjemmel i, så svaret er det samme som i appen.
/// <para>
/// En kant har et begrep (rolle eller klasse) som fra eller til, for eksempel rollen «departementet». Navneformene som prøves, er de generiske
/// navneformene (navneform uten aktør) med samme term, eller termen i bestemt form («tingrett» → «tingretten», «kommune» → «kommunen»). Bare svar
/// som peker på en aktør, tas med: en standardregel som peker på en klasse («kommunen» → klassen kommune), er arv gjennom klassen og vises der.
/// </para>
/// <para>
/// [ENDRET, byggesaken 2026-12-23 «departementet» på kantene, docs/37 §16] Lasteren (<c>Aktorklassifiserer.ForekomstAsync</c>) løser
/// «departementet» med standardregelen allerede når kanten lages, så kanten har departementet selv som part, ikke den generiske navneformen.
/// <see cref="DirekteAsync"/> finner dem gjennom bindingen per hjemmel (#573): et departement er part, leddet sier «departementet» og nevner ikke
/// departementet med navn, og bindingen for rettskilden peker på det samme departementet. Er «departementet» et funn i rettskilden, merkes kanten
/// med funnet (kilde <c>funn</c>): den er ikke bundet, og det gjettes ikke. Ingenting skrives.
/// </para>
/// </summary>
public static class BundneKanter
{
    /// <summary>Termen og bestemt form. Ingen bøyning utover det: et ord som ikke står slik, bindes ikke her.</summary>
    public static IEnumerable<string> Former(string term)
    {
        var t = GeneriskNavneformTjeneste.NormaliserTerm(term);
        yield return t;
        if (t.EndsWith('e')) yield return t + "n";
        else if (!t.EndsWith("en") && !t.EndsWith("et")) { yield return t + "en"; yield return t + "et"; }
    }

    public static async Task<List<BundenKant>> ByggAsync(RegelIdeDbContext db, IReadOnlyCollection<StrukturkantEntitet> kanter, CancellationToken ct = default)
    {
        // [ENDRET, byggesaken 2026-12-23] Ikke medlemskap og rolleinnehav: de er veien til klassen eller rollen, ikke noe aktøren gjør. Før ble
        // «X departement medlem av klassen departement» vist hos Statsministerens kontor (standardregelen i en kilde der «departementet» er et funn).
        var medBegrep = kanter.Where(k => k.HjemmelRettskildeId != null && k.HjemmelEid != null && (k.FraBegrepId != null || k.TilBegrepId != null)
            && AktorLovkoblingTjeneste.ArvesGjennomKlassen(k.Kategori)).ToList();
        var begrepIder = medBegrep.SelectMany(k => new[] { k.FraBegrepId, k.TilBegrepId }).OfType<Guid>().Distinct().ToList();
        var termer = await db.Begreper.AsNoTracking().Where(b => begrepIder.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Term, ct);
        // De generiske navneformene (samme utvalg som GeneriskNavneformTjeneste.FinnAsync).
        var generiske = await db.Begreper.AsNoTracking()
            .Where(b => b.Navneformgrunn == VirksomhetsbegrepTjeneste.Generisk && b.Entitetsstatus == "gjeldende")
            .Select(b => new { b.Id, b.Term }).ToListAsync(ct);
        var perTerm = generiske.GroupBy(g => GeneriskNavneformTjeneste.NormaliserTerm(g.Term)).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
        var navneformer = termer.ToDictionary(t => t.Key, t => Former(t.Value).SelectMany(f => perTerm.GetValueOrDefault(f) ?? []).Distinct().ToList());

        var generisk = new GeneriskNavneformTjeneste(db);
        // [Ny, byggesaken 2026-12-23] Er «departementet» et funn i rettskilden (#573), brukes ikke standardregelens svar: det gjettes ikke.
        var funn = await FunnPerVerkAsync(db, ct);
        var rids = medBegrep.Select(k => k.HjemmelRettskildeId!.Value).Distinct().ToList();
        var eli = await db.Rettskilder.AsNoTracking().Where(r => rids.Contains(r.Id)).Select(r => new { r.Id, r.Eli })
            .ToDictionaryAsync(r => r.Id, r => r.Eli ?? r.Id.ToString(), ct);
        var ut = new List<BundenKant>();
        var cache = new Dictionary<(Guid, Guid, string), GeneriskOppslag>();
        foreach (var k in medBegrep)
        {
            foreach (var (node, posisjon) in new[] { (k.FraBegrepId, "fra"), (k.TilBegrepId, "til") })
            {
                if (node is not { } b || !navneformer.TryGetValue(b, out var nf)) continue;
                foreach (var n in nf)
                {
                    var nokkel = (n, k.HjemmelRettskildeId!.Value, k.HjemmelEid!);
                    if (!cache.TryGetValue(nokkel, out var o))
                        cache[nokkel] = o = await generisk.LosOppAsync(n, k.HjemmelRettskildeId.Value, k.HjemmelEid, ct);
                    if (o.Status is not (GeneriskOppslagstatus.Bundet or GeneriskOppslagstatus.Regel) || o.Referent?.VirksomhetId is not { } aktor) continue;
                    if (o.Status == GeneriskOppslagstatus.Regel && Former(termer[b]).Contains(DepartementetBindingTjeneste.Term)
                        && funn.ContainsKey(eli.GetValueOrDefault(k.HjemmelRettskildeId.Value) ?? "")) break;
                    ut.Add(new BundenKant(k.Id, aktor, posisjon, termer[b], o.Status == GeneriskOppslagstatus.Bundet ? "binding" : "regel",
                        o.Binding?.Status, o.Regel?.Rute));
                    break;
                }
            }
        }
        return ut;
    }

    /// <summary>Funnene fra #573 («departementet» kan ikke bindes), per verk (ELI, eller rettskilde-id-en når kilden ikke har ELI) → tittelen.
    /// Nøkkelen er <see cref="DepartementetBindingTjeneste.FunnNokkelPrefiks"/> pluss ELI-en uten «https://lovdata.no/eli/».</summary>
    private static async Task<Dictionary<string, string>> FunnPerVerkAsync(RegelIdeDbContext db, CancellationToken ct)
    {
        const string lovdata = "https://lovdata.no/eli/";
        var ut = new Dictionary<string, string>();
        foreach (var f in await db.Funn.AsNoTracking().Where(f => f.EksternNokkel != null && f.EksternNokkel.StartsWith(DepartementetBindingTjeneste.FunnNokkelPrefiks))
                     .Select(f => new { f.EksternNokkel, f.Tittel }).ToListAsync(ct))
        {
            var rest = f.EksternNokkel![DepartementetBindingTjeneste.FunnNokkelPrefiks.Length..];
            ut[Guid.TryParse(rest, out _) ? rest : lovdata + rest] = f.Tittel;
        }
        return ut;
    }

    /// <summary>«departementet» og genitiv som hele ord.</summary>
    private static readonly Regex Departementet = new(@"(?<![\p{L}\p{N}\-])departementets?(?![\p{L}\p{N}])", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Leddet sier «departementet» (ren funksjon, for testene).</summary>
    public static bool SierDepartementet(string tekst) => Departementet.IsMatch(tekst);

    /// <summary>Leddet nevner departementet med et av navnene (ren funksjon, for testene). Et navn som slutter på «departementet», prøves også uten
    /// den bestemte endingen, så «Finansdepartements» og «Finansdepartementets» teller. Store og små bokstaver er likegyldige.</summary>
    public static bool NevnerNavnet(string tekst, IEnumerable<string> navn) => navn.Select(n => n.Trim())
        .Where(n => n.Length > 0 && !n.Equals(DepartementetBindingTjeneste.Term, StringComparison.OrdinalIgnoreCase))
        .Select(n => n.EndsWith("departementet", StringComparison.OrdinalIgnoreCase) ? n[..^2] : n)
        .Any(n => tekst.Contains(n, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// [Ny, byggesaken 2026-12-23] Kantene der et departement selv er part, men leddet bare sier «departementet» (se klassekommentaren). Svaret per
    /// kant og posisjon:
    /// <list type="bullet">
    /// <item>bindingen for rettskilden (verket, etter ELI) peker på departementet: kilde <c>binding</c> med bindingens status;</item>
    /// <item>«departementet» er et funn for rettskilden (<see cref="DepartementetBindingTjeneste.FunnNokkelPrefiks"/>): kilde <c>funn</c>;</item>
    /// <item>bindingen peker på et annet departement, eller det finnes verken binding eller funn: ingenting (kanten står blant de egne).</item>
    /// </list>
    /// Bare bindinger for hele rettskilden brukes (ikke forekomst eller spenn), og ikke avviste. Gir verket flere departementer, brukes ingen.
    /// </summary>
    public static async Task<List<BundenKant>> DirekteAsync(RegelIdeDbContext db, IReadOnlyCollection<StrukturkantEntitet> kanter, CancellationToken ct = default)
    {
        var nf = await new GeneriskNavneformTjeneste(db).FinnAsync(DepartementetBindingTjeneste.Term, ct);
        if (nf is null) return [];
        var departementer = await db.Virksomheter.AsNoTracking().Where(v => EF.Functions.ILike(v.Navn, "%departement%"))
            .Select(v => new { v.Id, v.Navn }).ToDictionaryAsync(v => v.Id, v => v.Navn, ct);
        var kandidater = kanter.Where(k => k.HjemmelRettskildeId != null && k.HjemmelEid != null
            && ((k.FraVirksomhetId is { } f && departementer.ContainsKey(f)) || (k.TilVirksomhetId is { } t && departementer.ContainsKey(t)))).ToList();
        if (kandidater.Count == 0) return [];

        // Navnene til departementene: registernavnet og navneformene som ikke er generiske (også utgåtte og kortformer).
        var ider = departementer.Keys.ToList();
        var navn = departementer.ToDictionary(d => d.Key, d => new List<string> { d.Value });
        foreach (var f in await db.Begreper.AsNoTracking().Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null
                         && ider.Contains(b.VirksomhetReferanseId!.Value) && b.Navneformgrunn != VirksomhetsbegrepTjeneste.Generisk)
                     .Select(b => new { Id = b.VirksomhetReferanseId!.Value, b.Term }).ToListAsync(ct))
            navn[f.Id].Add(f.Term);

        // Bindingene og funnene, per verk (ELI; uten ELI rettskilde-id-en).
        var bindinger = await db.NavneformBindinger.AsNoTracking().Where(b => b.NavneformId == nf.Id && b.Entitetsstatus == "gjeldende"
                && b.Status != Strukturkanter.Avvist && b.TekstTaggId == null && b.ParagrafspennJson == "[]" && b.TilVirksomhetId != null)
            .Select(b => new { b.RettskildeId, Dept = b.TilVirksomhetId!.Value, b.Status }).ToListAsync(ct);
        var rids = bindinger.Select(b => b.RettskildeId).Concat(kandidater.Select(k => k.HjemmelRettskildeId!.Value)).Distinct().ToList();
        var eli = await db.Rettskilder.AsNoTracking().Where(r => rids.Contains(r.Id)).Select(r => new { r.Id, r.Eli })
            .ToDictionaryAsync(r => r.Id, r => r.Eli ?? r.Id.ToString(), ct);
        var bindingPerVerk = bindinger.GroupBy(b => eli[b.RettskildeId])
            .Where(g => g.Select(b => b.Dept).Distinct().Count() == 1)
            .ToDictionary(g => g.Key, g => (g.First().Dept, Status: g.OrderBy(b => b.Status == Strukturkanter.Godkjent ? 0 : b.Status == Strukturkanter.FagligVurdert ? 1 : 2).First().Status));
        var funnPerVerk = await FunnPerVerkAsync(db, ct);

        // Teksten i leddene kantene har hjemmel i.
        var noder = kandidater.Select(k => (k.HjemmelRettskildeId!.Value, k.HjemmelEid!)).ToHashSet();
        var kilder = noder.Select(n => n.Item1).Distinct().ToList();
        var tekster = new Dictionary<(Guid, string), string>();
        foreach (var n in await db.RettskildeNoder.AsNoTracking().Where(n => kilder.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende" && n.Tekst != null)
                     .Select(n => new { n.RettskildeId, n.Eid, n.Tekst }).ToListAsync(ct))
        {
            if (n.Eid is { } e && noder.Contains((n.RettskildeId, e))) tekster[(n.RettskildeId, e)] = n.Tekst!;
        }

        var ut = new List<BundenKant>();
        foreach (var k in kandidater)
        {
            if (!tekster.TryGetValue((k.HjemmelRettskildeId!.Value, k.HjemmelEid!), out var tekst) || !SierDepartementet(tekst)) continue;
            var verk = eli.GetValueOrDefault(k.HjemmelRettskildeId.Value) ?? k.HjemmelRettskildeId.Value.ToString();
            foreach (var (aktor, posisjon) in new[] { (k.FraVirksomhetId, "fra"), (k.TilVirksomhetId, "til") })
            {
                if (aktor is not { } d || !departementer.ContainsKey(d) || NevnerNavnet(tekst, navn[d])) continue;
                if (bindingPerVerk.TryGetValue(verk, out var b))
                {
                    if (b.Dept == d)
                        ut.Add(new BundenKant(k.Id, d, posisjon, DepartementetBindingTjeneste.Term, "binding", b.Status, null) { Direkte = true });
                }
                else if (funnPerVerk.TryGetValue(verk, out var funn))
                {
                    ut.Add(new BundenKant(k.Id, d, posisjon, DepartementetBindingTjeneste.Term, "funn", null, null) { Direkte = true, Funn = funn });
                }
            }
        }
        return ut;
    }
}

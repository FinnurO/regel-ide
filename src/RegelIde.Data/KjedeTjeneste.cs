using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én hjemmel for tjenesten (regelverksreferanse til et ledd).</summary>
public sealed record KjedeHjemmel(Guid RettskildeId, string RettskildeTittel, string Eid, Guid? NodeId);

/// <summary>Ett premiss med rollen det har for tjenesten.</summary>
public sealed record KjedePremiss(string Rolle, Guid StrukturkantId, int Rekkefolge);

/// <summary>
/// Klageinstansen (eller den ansvarlige) slik den er løst for den valgte virksomheten: en navngitt aktør, med premissene som gir svaret
/// (kanten for tjenesten, pluss f.eks. områdekjeden fram til statsforvalteren), eller et hull når den ikke kan løses.
/// </summary>
public sealed record KjedeLost(string Rolle, Guid PremissKantId, KantnodeVisning? Aktor, IReadOnlyList<Guid> Premisser, string? Kunnskapsstatus,
    bool Forslag, string? Hull);

/// <summary>[Ny, PR 3b] Et lokalt skjema for den valgte virksomheten som er foreslått eller godkjent koblet til tjenesten.</summary>
public sealed record KjedeSkjema(Guid HandlingId, Guid ForslagId, string Navn, string? Url, string Status, string Grunnlag)
{
    /// <summary>[Ny, KI-sporet PR 1] Skjemaregelen som laget forslaget (<c>handling_masterforslag.regel</c>), slått opp i presisjonsregisteret.</summary>
    public string? Regel { get; init; }
}

/// <summary>[Ny, KI-sporet PR 1] Et premiss som finnes, men ikke hører til sporet (i «Kvalitetssikret»: ikke godkjent eller faglig vurdert). Innholdet
/// vises ikke i det sporet; bare at det er et hull, og hvorfor.</summary>
public sealed record KjedeUtelatt(string Rolle, Guid StrukturkantId, string Godkjenning)
{
    /// <summary>[Ny, Johanns svar 2026-12-07] Hvorfor premisset er utenfor sporet, i klart språk (forslag, KI-laget fasit, eller en node som
    /// bare er foreslått).</summary>
    public string Grunn { get; init; } = "";
}

/// <summary>[Ny, KI-sporet PR 1] En mastertjeneste som finnes, men ikke hører til sporet.</summary>
public sealed record KjedeUtelattTjeneste(Guid Id, string Tittel, string? Tjenesteomrade, string? Godkjenning);

/// <summary>En mastertjeneste i kjeden.</summary>
public sealed record KjedeTjenesteRad(
    Guid Id, string Tittel, string? Beskrivelse, string? Type, string? Tjenesteomrade, IReadOnlyList<string> Malgruppe, string? Godkjenning,
    string? OppdagelsesKilde, string? GjelderForvaltningsniva, IReadOnlyList<KjedeHjemmel> Hjemler, IReadOnlyList<KjedePremiss> Premisser,
    IReadOnlyList<string> KjenteHull, string Kunnskapsstatus, Guid? SvakestePremissId, bool Forslag, bool? Yter,
    IReadOnlyList<KjedeLost> Lost, IReadOnlyList<Guid> Instanser)
{
    public IReadOnlyList<KjedeSkjema> LokaleSkjema { get; init; } = [];

    /// <summary>[Ny, KI-sporet PR 1] Premissene som ikke hører til sporet (tom i KI-sporet).</summary>
    public IReadOnlyList<KjedeUtelatt> Utelatt { get; init; } = [];
}

/// <summary>Virksomheten kjeden er vist for, og hvordan forvaltningsnivået henger sammen med klassen (docs/17 §12).</summary>
public sealed record KjedeVirksomhet(
    Guid Id, string Navn, string? Organisasjonsnummer, string? Forvaltningsniva, Guid? KlasseId, string? KlasseTerm, Guid? KlassePremissKantId,
    string? KlasseKunnskapsstatus, string? Hull);

public sealed record KjedeResultat(
    Guid RettskildeId, string RettskildeTittel, IReadOnlyList<(Guid Id, string Tittel)> Forskrifter, KjedeVirksomhet? Virksomhet,
    IReadOnlyList<KjedeTjenesteRad> Tjenester, IReadOnlyList<StrukturkantVisning> Kanter, IReadOnlyList<string> Hull)
{
    /// <summary>[Ny, KI-sporet PR 1] Sporet svaret er laget i (<see cref="Data.Spor"/>).</summary>
    public string Spor { get; init; } = Data.Spor.Ki;

    /// <summary>[Ny, KI-sporet PR 1] Merket per ledd i svaret (kant-, tjeneste- og skjemaforslag-id): godkjenning, kilde og regelen med målingen.</summary>
    public IReadOnlyDictionary<Guid, LeddMerke> Merker { get; init; } = new Dictionary<Guid, LeddMerke>();

    /// <summary>[Ny, KI-sporet PR 1] Tjenestene som finnes, men ikke hører til sporet. De er hull i «Kvalitetssikret».</summary>
    public IReadOnlyList<KjedeUtelattTjeneste> UtelatteTjenester { get; init; } = [];
}

/// <summary>
/// [Ny, barnehagedemoen PR 2, docs/17 §12] Kjeden rettskilde → virksomhet → tjeneste for én lov: mastertjenestene med hjemmel i loven eller i
/// en forskrift med hjemmel i loven, deres premisser (ansvarlig, klageinstans, deltaker) og, når en virksomhet er valgt, svaret for den.
/// <para>
/// Regler (ingen gjetting, CLAUDE.md §8):
/// <list type="bullet">
/// <item>Om virksomheten yter tjenesten, avgjøres av forvaltningsnivået mot masterens <see cref="TjenesteEntitet.GjelderForvaltningsniva"/>.
/// Klassen koden peker på (<see cref="KodelisteKodeEntitet.KlasseBegrepId"/>) gir hjemmelen; sier nivået og klassemedlemskapet ulikt, er det
/// et hull på virksomheten.</item>
/// <item>Et premiss der aktøren er en klasse som koden «statsforvalter» peker på, løses til statsforvalteren for virksomheten via
/// områdeoppslaget (#390). Er rubrikken ikke entydig, er det et hull.</item>
/// <item>Et premiss med en navngitt virksomhet som aktør er løst. Andre klasser og roller (for eksempel kommunens klageorgan) løses ikke,
/// og det står som hull.</item>
/// <item>Statusen er aldri sterkere enn det svakeste premisset (docs/09 §47). Forslag: et premiss som ikke er godkjent, eller en tjeneste som
/// ikke er godkjent.</item>
/// </list>
/// </para>
/// </summary>
public sealed class KjedeTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste, KlassemedlemskapTjeneste klassemedlemskap,
    OmradeTilhorighetTjeneste tilhorighet)
{
    /// <summary>[Ny, PR 4] Lovene som har en kjede: rettskildene mastertjenestene (og instansene fra fasiten) har hjemmel i, med en forskrift
    /// regnet til loven den har hjemmel i. Antall tjenester per lov.</summary>
    public async Task<IReadOnlyList<(Guid RettskildeId, string Tittel, int AntallTjenester)>> OversiktAsync(CancellationToken ct = default)
    {
        var refs = await db.TjenesteRegelverksreferanser
            .Join(db.Tjenester.Where(t => t.Entitetsstatus == "gjeldende"
                    && (t.Tjenestenivaa == Tjenestenivaer.Master || (t.OppdagelsesKilde != null && t.OppdagelsesKilde.StartsWith("fasit:")))),
                r => r.TjenesteId, t => t.Id, (r, t) => new { r.TjenesteId, r.TilRettskildeId })
            .Distinct().ToListAsync(ct);
        var kilder = refs.Select(r => r.TilRettskildeId).Distinct().ToList();
        var hjemmelPer = (await db.RettskildeHjemler.Where(h => kilder.Contains(h.RettskildeId)).Select(h => new { h.RettskildeId, h.HjemmelRettskildeId })
            .ToListAsync(ct)).GroupBy(h => h.RettskildeId).ToDictionary(g => g.Key, g => g.Select(x => x.HjemmelRettskildeId).Distinct().ToList());
        var perLov = refs.SelectMany(r => (hjemmelPer.GetValueOrDefault(r.TilRettskildeId) ?? [r.TilRettskildeId]).Select(l => (Lov: l, r.TjenesteId)))
            .Distinct().GroupBy(x => x.Lov).ToDictionary(g => g.Key, g => g.Count());
        var lovIder = perLov.Keys.ToList();
        var titler = await db.Rettskilder.Where(r => lovIder.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Tittel, ct);
        return perLov.Where(p => titler.ContainsKey(p.Key)).Select(p => (p.Key, titler[p.Key], p.Value))
            .OrderByDescending(x => x.Value).ThenBy(x => x.Item2).ToList();
    }

    public Task<KjedeResultat?> ForRettskildeAsync(Guid rettskildeId, Guid? virksomhetId, CancellationToken ct = default) =>
        ForRettskildeAsync(rettskildeId, virksomhetId, Spor.Ki, ct);

    /// <summary>
    /// [ENDRET, KI-sporet PR 1, prosjekteierens avgjørelser 2026-12-07] Kjeden i ett av de to sporene. I KI-sporet er alt med (unntatt avvist,
    /// som den globale spørrefilteren skjuler). I «Kvalitetssikret» er bare ledd med godkjenning <c>godkjent</c> eller <c>faglig_vurdert</c> med
    /// (<see cref="Spor.ErKvalitetssikret"/>): en tjeneste som ikke er det, står i <see cref="KjedeResultat.UtelatteTjenester"/>; et premiss som
    /// ikke er det, står i <see cref="KjedeTjenesteRad.Utelatt"/>; et svar som går via et slikt premiss (områdekjeden, organet, medlemskapet),
    /// blir et hull; og bare godkjente skjemaforslag vises. Ingenting kopieres; samme rader, et annet filter.
    /// </summary>
    public async Task<KjedeResultat?> ForRettskildeAsync(Guid rettskildeId, Guid? virksomhetId, string spor, CancellationToken ct = default)
    {
        var kvalitetssikret = spor == Spor.Kvalitetssikret;
        var register = Presisjonsregister.Standard;
        var rettskilde = await db.Rettskilder.Where(r => r.Id == rettskildeId).Select(r => new { r.Id, r.Tittel }).FirstOrDefaultAsync(ct);
        if (rettskilde is null) return null;
        var forskrifter = await db.RettskildeHjemler.Where(h => h.HjemmelRettskildeId == rettskildeId)
            .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende"), h => h.RettskildeId, r => r.Id, (h, r) => new { r.Id, r.Tittel })
            .Distinct().OrderBy(r => r.Tittel).ToListAsync(ct);
        var kildeIder = forskrifter.Select(f => f.Id).Append(rettskildeId).ToList();

        var referanser = await db.TjenesteRegelverksreferanser.Where(r => kildeIder.Contains(r.TilRettskildeId)).ToListAsync(ct);
        var refTjenester = referanser.Select(r => r.TjenesteId).Distinct().ToList();
        // Mastertjenestene, og instansene fra tjenestefasiten (en tjeneste én navngitt aktør yter, for eksempel Udirs tilsyn, PR 3).
        var mastere = await db.Tjenester
            .Where(t => refTjenester.Contains(t.Id) && t.Entitetsstatus == "gjeldende"
                        && (t.Tjenestenivaa == Tjenestenivaer.Master || (t.OppdagelsesKilde != null && t.OppdagelsesKilde.StartsWith("fasit:"))))
            .OrderBy(t => t.Tittel).ToListAsync(ct);
        var masterIder = mastere.Select(t => t.Id).ToList();
        var alleReferanser = await db.TjenesteRegelverksreferanser.Where(r => masterIder.Contains(r.TjenesteId)).ToListAsync(ct);
        var refKildeIder = alleReferanser.Select(r => r.TilRettskildeId).Distinct().ToList();
        var kildetitler = await db.Rettskilder.Where(r => refKildeIder.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => string.IsNullOrWhiteSpace(r.Kortnavn) ? r.Tittel : r.Kortnavn!, ct);
        var noder = await db.RettskildeNoder.Where(n => refKildeIder.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende")
            .Where(n => alleReferanser.Select(r => r.TilEid).Contains(n.Eid))
            .Select(n => new { n.RettskildeId, n.Eid, n.Id }).ToListAsync(ct);
        var premisser = await db.TjenestePremisser.Where(p => masterIder.Contains(p.TjenesteId)).OrderBy(p => p.Rekkefolge).ToListAsync(ct);
        var kantIder = premisser.Select(p => p.StrukturkantId).Distinct().ToList();
        var kanter = await db.Strukturkanter.Where(k => kantIder.Contains(k.Id)).ToDictionaryAsync(k => k.Id, ct);
        var instanser = await db.Tjenester
            .Where(t => t.MasterTjenesteId != null && masterIder.Contains(t.MasterTjenesteId.Value) && t.Entitetsstatus == "gjeldende"
                        && (virksomhetId == null || t.VirksomhetId == virksomhetId))
            .Select(t => new { t.Id, Master = t.MasterTjenesteId!.Value }).ToListAsync(ct);

        // [Ny, PR 3b] Lokale skjema for den valgte virksomheten: forslag og godkjente koblinger (ikke avviste).
        var skjema = virksomhetId is null ? [] : await db.HandlingMasterforslag
            .Where(f => masterIder.Contains(f.MasterTjenesteId) && f.Status != "Avvist")
            .Join(db.Handlinger, f => f.HandlingId, h => h.Id, (f, h) => new { f, h })
            .Join(db.Tjenester.Where(t => t.VirksomhetId == virksomhetId), x => x.h.TjenesteId, t => t.Id, (x, t) => x)
            .GroupJoin(db.EksterneKilder, x => x.h.EksternKildeId, e => e.Id, (x, e) => new { x.f, x.h, e })
            .SelectMany(x => x.e.DefaultIfEmpty(), (x, e) => new { x.f.MasterTjenesteId, x.f.Id, x.f.Status, x.f.Grunnlag, x.f.Regel, HandlingId = x.h.Id, x.h.Navn, Raa = e != null ? e.RaaJson : null })
            .ToListAsync(ct);

        // Klassene kodene i KL-FORVALTNINGSNIVA peker på.
        var kodeKlasser = await db.KodelisteKoder
            .Where(k => db.Kodelister.Any(l => l.Id == k.KodelisteId && l.Kode == Forvaltningsnivaer.KodelisteKode))
            .Select(k => new { k.Kode, k.KlasseBegrepId }).ToDictionaryAsync(k => k.Kode, k => k.KlasseBegrepId, ct);
        var statsforvalterKlasse = kodeKlasser.GetValueOrDefault(Forvaltningsnivaer.Statsforvalter);

        // Virksomheten, nivået og klassen.
        KjedeVirksomhet? valgt = null;
        TilhorighetSvar? statsforvalterSvar = null;
        var ekstraPremisser = new List<Guid>();
        var organPerRolle = new Dictionary<Guid, List<(KantnodeVisning Organ, List<Guid> Premisser)>>();
        if (virksomhetId is { } vid)
        {
            var v = await db.Virksomheter.FirstOrDefaultAsync(x => x.Id == vid, ct);
            if (v is null) return null;
            var klasseId = v.Forvaltningsniva is null ? null : kodeKlasser.GetValueOrDefault(v.Forvaltningsniva);
            string? klasseTerm = null, klasseStatus = null, hull = null;
            Guid? klassePremiss = null;
            if (v.Forvaltningsniva is null) hull = "Virksomheten har ikke forvaltningsnivå. Om den yter tjenestene, kan ikke avgjøres.";
            else if (klasseId is null) hull = $"Koden «{v.Forvaltningsniva}» i KL-FORVALTNINGSNIVA er ikke koblet til en klasse. Hjemmelen for nivået mangler i kjeden.";
            else
            {
                klasseTerm = await db.Begreper.Where(b => b.Id == klasseId).Select(b => b.Term).FirstOrDefaultAsync(ct);
                var medlemskap = await klassemedlemskap.UtledAsync(klasseId.Value, vid, ct);
                var medlem = medlemskap?.Medlemmer.FirstOrDefault(m => m.VirksomhetId == vid);
                if (medlem is null)
                {
                    hull = medlemskap is null
                        ? $"Klassen «{klasseTerm}» har ingen medlemsregel, så medlemskapet kan ikke kontrolleres mot forvaltningsnivået."
                        : $"Avvik: virksomheten har nivået «{v.Forvaltningsniva}», men er ikke medlem av klassen «{klasseTerm}» etter regelen.";
                }
                else
                {
                    klassePremiss = medlem.PremissKantId;
                    klasseStatus = medlem.Kunnskapsstatus;
                    ekstraPremisser.Add(medlem.PremissKantId);
                }
            }
            valgt = new KjedeVirksomhet(v.Id, v.Navn, v.Organisasjonsnummer, v.Forvaltningsniva, klasseId, klasseTerm, klassePremiss, klasseStatus, hull);
            // [Ny, barnehagedemoen PR 6] Rollene virksomhetens egne organer innehar: organ (G har_organ fra virksomheten) som innehar rollen
            // (I innehar). Et premiss med rollen som aktør løses da til organet for denne virksomheten (for eksempel «kommunens klageorgan» →
            // Stavanger kommunes særskilte klagenemnd). Avviste og foreldede kanter brukes ikke.
            var organKanter = await db.Strukturkanter.Where(k => k.Entitetsstatus == "gjeldende" && k.Status != Strukturkanter.Avvist
                    && k.Kategori == Strukturkanter.Organtilhorighet && k.Typekode == "har_organ" && k.FraVirksomhetId == vid && k.TilVirksomhetId != null)
                .ToListAsync(ct);
            var organIder = organKanter.Select(k => k.TilVirksomhetId!.Value).ToList();
            var rolleKanter = await db.Strukturkanter.Where(k => k.Entitetsstatus == "gjeldende" && k.Status != Strukturkanter.Avvist
                    && k.Kategori == Strukturkanter.Rolleinnehav && k.Typekode == "innehar" && k.FraVirksomhetId != null
                    && organIder.Contains(k.FraVirksomhetId.Value) && k.TilBegrepId != null)
                .ToListAsync(ct);
            var organNavn = await db.Virksomheter.Where(x => organIder.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => (x.Navn, x.Aktortype), ct);
            foreach (var r in rolleKanter)
            {
                var g = organKanter.First(k => k.TilVirksomhetId == r.FraVirksomhetId);
                var (n, a) = organNavn[r.FraVirksomhetId!.Value];
                if (!organPerRolle.TryGetValue(r.TilBegrepId!.Value, out var liste)) organPerRolle[r.TilBegrepId!.Value] = liste = [];
                liste.Add((new KantnodeVisning("virksomhet", r.FraVirksomhetId.Value, n, a), [g.Id, r.Id]));
                ekstraPremisser.AddRange([g.Id, r.Id]);
            }
            var tilh = await tilhorighet.ForVirksomhetAsync(vid, ct);
            statsforvalterSvar = tilh?.Svar.FirstOrDefault(s => s.Rubrikk == "statsforvalter");
            if (statsforvalterSvar?.Kandidater is [var sf]) ekstraPremisser.AddRange(sf.Premisser);
        }

        // Kantene som skal vises: tjenestenes premisser og premissene i de løste svarene.
        var ekstraKanter = await db.Strukturkanter.Where(k => ekstraPremisser.Contains(k.Id)).ToListAsync(ct);
        foreach (var k in ekstraKanter) kanter.TryAdd(k.Id, k);
        var visninger = await kanttjeneste.ByggVisningerAsync(kanter.Values.ToList(), perspektiv: null, ct);
        var visningPerId = visninger.ToDictionary(v => v.Id);

        // [Ny, KI-sporet PR 1] Hører kanten til sporet? En id uten rad (ikke lastet, avvist eller foreldet) kan ikke kontrolleres og teller ikke.
        // [ENDRET, Johanns svar 2026-12-07 (1) og (2)] Faglig vurdert fra en fasitimport er KI-sporet, og en kant til et begrep som bare er
        // foreslått (for eksempel den maskinelt foreslåtte rollen «kommunens klageorgan»), er heller ikke med i «Kvalitetssikret».
        var nodeIder = kanter.Values.SelectMany(k => new[] { k.FraBegrepId, k.TilBegrepId }).OfType<Guid>().Distinct().ToList();
        var nodestatus = kvalitetssikret
            ? await db.Begreper.Where(b => nodeIder.Contains(b.Id)).Select(b => new { b.Id, b.Term, b.Godkjenning, b.OppdagelsesKilde })
                .ToDictionaryAsync(b => b.Id, b => (b.Term, Ok: Spor.ErNodeKvalitetssikret(b.Godkjenning, b.OppdagelsesKilde)), ct)
            : [];
        // [Ny, KI-aktørsveipet 2026-12-07] Det samme gjelder en AKTØR som bare er foreslått (virksomheter.godkjenning, for eksempel
        // Utdanningsdirektoratet fra sveipet): kanter til og fra den, og tjenester den eier, er ikke med i «Kvalitetssikret».
        var aktorIder = kanter.Values.SelectMany(k => new[] { k.FraVirksomhetId, k.TilVirksomhetId })
            .Concat(mastere.Select(t => (Guid?)t.VirksomhetId)).OfType<Guid>().Distinct().ToList();
        var aktorstatus = kvalitetssikret
            ? await db.Virksomheter.Where(v => aktorIder.Contains(v.Id)).Select(v => new { v.Id, v.Navn, v.Godkjenning, v.OppdagelsesKilde })
                .ToDictionaryAsync(v => v.Id, v => (Term: v.Navn, Ok: Spor.ErNodeKvalitetssikret(v.Godkjenning, v.OppdagelsesKilde)), ct)
            : [];
        foreach (var (id, a) in aktorstatus) nodestatus[id] = a;
        bool NodeOk(Guid? nodeId) => nodeId is not { } b || (nodestatus.TryGetValue(b, out var n) && n.Ok);
        bool ISporet(Guid id) => kanter.TryGetValue(id, out var k)
            && (!kvalitetssikret || (Spor.ErKvalitetssikret(k.Status, k.OppdagelsesKilde) && NodeOk(k.FraBegrepId) && NodeOk(k.TilBegrepId)
                && NodeOk(k.FraVirksomhetId) && NodeOk(k.TilVirksomhetId)));
        // Hvorfor en kant er utenfor «Kvalitetssikret», i klart språk (vises som hull, innholdet vises ikke).
        string Grunn(StrukturkantEntitet k)
        {
            if (!Spor.ErKvalitetssikret(k.Status, k.OppdagelsesKilde))
            {
                return k.Status switch
                {
                    Strukturkanter.MaskineltForeslatt => "Bare maskinelt foreslått, ikke kvalitetssikret.",
                    Strukturkanter.ManueltForeslatt => "Bare manuelt foreslått, ikke godkjent ennå.",
                    Strukturkanter.FagligVurdert => "Fra en KI-laget fasit, ikke kvalitetssikret av et menneske.",
                    _ => $"Ikke kvalitetssikret ({k.Status}).",
                };
            }
            var node = new[] { k.FraBegrepId, k.TilBegrepId, k.FraVirksomhetId, k.TilVirksomhetId }.OfType<Guid>().First(b => !NodeOk(b));
            return $"Går til «{(nodestatus.TryGetValue(node, out var n) ? n.Term : "en node")}», som bare er foreslått.";
        }
        if (kvalitetssikret && valgt?.KlassePremissKantId is { } medlemskant && !ISporet(medlemskant))
        {
            valgt = valgt with
            {
                KlassePremissKantId = null, KlasseKunnskapsstatus = null,
                Hull = $"Medlemskapet i klassen «{valgt.KlasseTerm}» er ikke kvalitetssikret ({kanter.GetValueOrDefault(medlemskant)?.Status ?? "ukjent"}).",
            };
        }
        var utelatteTjenester = new List<KjedeUtelattTjeneste>();

        var rader = new List<KjedeTjenesteRad>();
        foreach (var t in mastere)
        {
            // [ENDRET, KI-aktørsveipet] Også en tjeneste som eies av en aktør som bare er foreslått, er utenfor «Kvalitetssikret».
            if (kvalitetssikret && (!Spor.ErKvalitetssikret(t.Godkjenning, t.OppdagelsesKilde) || !NodeOk(t.VirksomhetId)))
            {
                utelatteTjenester.Add(new KjedeUtelattTjeneste(t.Id, t.Tittel, t.Tjenesteomrade, t.Godkjenning));
                continue;
            }
            var hjemler = alleReferanser.Where(r => r.TjenesteId == t.Id)
                .Select(r => new KjedeHjemmel(r.TilRettskildeId, kildetitler.GetValueOrDefault(r.TilRettskildeId) ?? "", r.TilEid,
                    noder.FirstOrDefault(n => n.RettskildeId == r.TilRettskildeId && n.Eid == r.TilEid)?.Id))
                .ToList();
            var alleEgne = premisser.Where(p => p.TjenesteId == t.Id && kanter.ContainsKey(p.StrukturkantId)).ToList();
            var egne = alleEgne.Where(p => ISporet(p.StrukturkantId)).ToList();
            var utelatt = alleEgne.Where(p => !ISporet(p.StrukturkantId))
                .Select(p => new KjedeUtelatt(p.Rolle, p.StrukturkantId, kanter[p.StrukturkantId].Status) { Grunn = Grunn(kanter[p.StrukturkantId]) })
                .ToList();
            var lost = new List<KjedeLost>();
            if (valgt is not null)
            {
                foreach (var p in egne.Where(p => p.Rolle is Tjenestenivaer.Klageinstans or Tjenestenivaer.Ansvarlig))
                {
                    var l = Los(p, kanter[p.StrukturkantId], valgt, statsforvalterKlasse, statsforvalterSvar, visningPerId, organPerRolle, kanter);
                    // [Ny, KI-sporet PR 1] Går svaret via et premiss som ikke er i sporet (for eksempel en maskinelt foreslått områdekant), er det et
                    // hull i «Kvalitetssikret». Premissene som er i sporet, beholdes, så leseren ser hvor kjeden stopper.
                    var ute = l.Premisser.Where(id => !ISporet(id)).ToList();
                    if (ute.Count > 0)
                    {
                        var hvilke = string.Join("; ", ute.Select(id => visningPerId.TryGetValue(id, out var v)
                            ? $"«{v.Visningstekst}» ({Grunn(kanter[id]).TrimEnd('.')})" : "et premiss som ikke kan kontrolleres"));
                        l = l with
                        {
                            Aktor = null, Premisser = l.Premisser.Where(ISporet).ToList(), Kunnskapsstatus = null,
                            Hull = $"Svaret går via premisser som ikke er kvalitetssikret: {hvilke}.",
                        };
                    }
                    lost.Add(l);
                }
            }
            var kjedeIder = egne.Select(p => p.StrukturkantId)
                .Concat(valgt?.KlassePremissKantId is { } kp ? [kp] : [])
                .Concat(lost.SelectMany(l => l.Premisser)).Distinct().ToList();
            var svakest = SvakestePremiss.Finn(kjedeIder.Where(kanter.ContainsKey).Select(id => (id, kanter[id].Kunnskapsstatus)));
            var forslag = t.Godkjenning != Strukturkanter.Godkjent || kjedeIder.Where(kanter.ContainsKey).Any(id => kanter[id].Status != Strukturkanter.Godkjent);
            bool? yter = valgt is null ? null
                : t.Tjenestenivaa == Tjenestenivaer.Instans ? t.VirksomhetId == valgt.Id
                : valgt.Forvaltningsniva is null ? null : valgt.Forvaltningsniva == t.GjelderForvaltningsniva;
            rader.Add(new KjedeTjenesteRad(t.Id, t.Tittel, t.Beskrivelse, t.Type, t.Tjenesteomrade, t.Malgruppe, t.Godkjenning, t.OppdagelsesKilde,
                t.GjelderForvaltningsniva, hjemler, egne.Select(p => new KjedePremiss(p.Rolle, p.StrukturkantId, p.Rekkefolge)).ToList(),
                t.KjenteHull, SvakestePremiss.SvarStatus(svakest?.Kunnskapsstatus), svakest?.Id, forslag, yter, lost,
                instanser.Where(i => i.Master == t.Id).Select(i => i.Id).ToList())
            {
                LokaleSkjema = skjema.Where(s => s.MasterTjenesteId == t.Id && (!kvalitetssikret || Spor.ErKvalitetssikretSkjema(s.Status)))
                    .Select(s => new KjedeSkjema(s.HandlingId, s.Id, s.Navn, Url(s.Raa), s.Status, s.Grunnlag) { Regel = s.Regel })
                    .OrderBy(s => s.Navn).ToList(),
                Utelatt = utelatt,
            });
        }

        var hullListe = new List<string>();
        if (valgt?.Hull is { } vh) hullListe.Add(vh);
        if (statsforvalterKlasse is null) hullListe.Add("Koden «statsforvalter» i KL-FORVALTNINGSNIVA er ikke koblet til en klasse.");

        // [Ny, KI-sporet PR 1] Bare kantene som er i sporet, vises; et merke per ledd som vises.
        var visteKanter = visninger.Where(v => ISporet(v.Id)).ToList();
        var merker = new Dictionary<Guid, LeddMerke>();
        foreach (var v in visteKanter) merker[v.Id] = LeddMerke.ForKant(kanter[v.Id], register);
        foreach (var t in mastere.Where(m => rader.Any(r => r.Id == m.Id))) merker[t.Id] = LeddMerke.ForTjeneste(t, register);
        foreach (var s in rader.SelectMany(r => r.LokaleSkjema)) merker[s.ForslagId] = LeddMerke.ForSkjema(s.Status, s.Regel ?? "", register);
        return new KjedeResultat(rettskilde.Id, rettskilde.Tittel, forskrifter.Select(f => (f.Id, f.Tittel)).ToList(), valgt, rader,
            visteKanter, hullListe)
        {
            Spor = spor, Merker = merker, UtelatteTjenester = utelatteTjenester,
        };
    }

    private static string? Url(string? raa)
    {
        if (raa is null) return null;
        using var d = System.Text.Json.JsonDocument.Parse(raa);
        return d.RootElement.TryGetProperty("url", out var u) && u.ValueKind == System.Text.Json.JsonValueKind.String ? u.GetString() : null;
    }

    private static KjedeLost Los(TjenestePremissEntitet p, StrukturkantEntitet kant, KjedeVirksomhet valgt, Guid? statsforvalterKlasse,
        TilhorighetSvar? statsforvalterSvar, Dictionary<Guid, StrukturkantVisning> visningPerId,
        Dictionary<Guid, List<(KantnodeVisning Organ, List<Guid> Premisser)>> organPerRolle, Dictionary<Guid, StrukturkantEntitet> kanter)
    {
        var status = kant.Kunnskapsstatus;
        var forslag = kant.Status != Strukturkanter.Godkjent;
        if (kant.FraVirksomhetId is not null)
        {
            var node = visningPerId.TryGetValue(kant.Id, out var vis) ? vis.Fra : null;
            return new KjedeLost(p.Rolle, kant.Id, node, [kant.Id], SvakestePremiss.SvarStatus(status), forslag, null);
        }
        if (p.Rolle == Tjenestenivaer.Ansvarlig && kant.FraBegrepId == valgt.KlasseId && valgt.KlasseId is not null)
        {
            var premisser = valgt.KlassePremissKantId is { } kp ? new List<Guid> { kant.Id, kp } : [kant.Id];
            var node = new KantnodeVisning("virksomhet", valgt.Id, valgt.Navn, null);
            return new KjedeLost(p.Rolle, kant.Id, node, premisser, SvakestePremiss.SvarStatus(SvakestePremiss.Finn(
                [(kant.Id, status), .. valgt.KlassePremissKantId is { } k2 ? new[] { (k2, valgt.KlasseKunnskapsstatus) } : []])?.Kunnskapsstatus),
                forslag, valgt.Hull);
        }
        if (kant.FraBegrepId is not null && kant.FraBegrepId == statsforvalterKlasse)
        {
            if (statsforvalterSvar is { Status: "entydig", Kandidater: [var sf] })
            {
                var premisser = new List<Guid> { kant.Id };
                premisser.AddRange(sf.Premisser);
                return new KjedeLost(p.Rolle, kant.Id, sf.Node, premisser,
                    SvakestePremiss.SvarStatus(SvakestePremiss.Rang(status) > SvakestePremiss.Rang(sf.Kunnskapsstatus) ? status : sf.Kunnskapsstatus),
                    forslag || sf.Forslag, null);
            }
            return new KjedeLost(p.Rolle, kant.Id, null, [kant.Id], null, forslag,
                statsforvalterSvar?.Hull ?? "Statsforvalteren for virksomheten er ikke entydig i områdeoppslaget.");
        }
        // [Ny, PR 6] En rolle som et av virksomhetens organer innehar: organet, med G har_organ og I innehar som premisser.
        if (kant.FraBegrepId is { } rolleId && organPerRolle.TryGetValue(rolleId, out var organer))
        {
            if (organer.Count > 1)
            {
                return new KjedeLost(p.Rolle, kant.Id, null, [kant.Id], null, forslag,
                    $"{organer.Count} organer i {valgt.Navn} innehar rollen: {string.Join(", ", organer.Select(o => o.Organ.Navn))}. Ikke valgt.");
            }
            var (organ, organPremisser) = organer[0];
            var alle = new List<Guid> { kant.Id };
            alle.AddRange(organPremisser);
            var svakest = SvakestePremiss.Finn(alle.Where(kanter.ContainsKey).Select(id => (id, kanter[id].Kunnskapsstatus)));
            return new KjedeLost(p.Rolle, kant.Id, organ, alle, SvakestePremiss.SvarStatus(svakest?.Kunnskapsstatus),
                alle.Where(kanter.ContainsKey).Any(id => kanter[id].Status != Strukturkanter.Godkjent), null);
        }
        var navn = visningPerId.TryGetValue(kant.Id, out var v2) ? v2.Fra?.Navn : null;
        return new KjedeLost(p.Rolle, kant.Id, null, [kant.Id], null, forslag,
            $"Hvilket organ «{navn ?? "aktøren"}» er for {valgt.Navn}, er ikke registrert.");
    }
}

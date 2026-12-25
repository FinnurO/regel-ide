using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

// [Ny, byggesaken 2026-12-25, docs/42] Felles mastertjenester for fylkeskommunene og statsforvalterne. Gjenbruker importen og tildelingen for
// kommunene (KommunemasterTjeneste med et Masteroppsett) og legger til det som bare finnes for disse gruppene: statsforvalteren som klageinstans
// (avgjørelse 1, tjeneste_premisser på førsteinstansens master) og sentraliserte statsforvalteroppgaver (avgjørelse 6, instans bare hos de
// embetene oppgaven er lagt til). Bare regler, ingen KI.

/// <summary>Det fra fasitfila som ikke er i <see cref="KommunemasterFil"/>: sentraliseringen per master og klagene.</summary>
public sealed record GruppemasterTillegg(IReadOnlyDictionary<string, IReadOnlyList<string>> SentralisertOrgnr, IReadOnlyList<GruppeKlage> Klager,
    IReadOnlyList<GruppeFlyttet>? Flyttede = null);

/// <summary>[Ny, oppfølgingen av #607 2026-12-25] En master som er flyttet ut av gruppen til en annen aktør (fasitfila «flyttede»), for eksempel
/// fk:veg-skilt til Statens vegvesen (skiltforskriften.json). <paramref name="Til"/> er navnet på den nye eieren.</summary>
public sealed record GruppeFlyttet(string Id, string Til, string Grunn);

/// <summary>Masterne som er tatt ut (historisk), forslagene som ventet og er trukket, og det et menneske må se på.</summary>
public sealed record GruppeFlyttetRapport(int Flyttede, int TattUt, int AlleredeUte, int ForslagTrukket, IReadOnlyList<string> Hull);

/// <summary>Én klageinstansoppgave (bare statsforvalterne): delene med kanten og førsteinstansmasterne.</summary>
public sealed record GruppeKlage(string Id, string Tittel, IReadOnlyList<GruppeKlagedel> Deler);

/// <summary>Kanten er null når loven ikke gjør statsforvalteren til klageinstans (departementet; markeringen står da bare i fasit og på nettsiden).</summary>
public sealed record GruppeKlagedel(GruppeKlagekant? Kant, IReadOnlyList<(string Fasit, string Id)> Forsteinstans);

public sealed record GruppeKlagekant(string Hjemmel, Guid FraBegrep, Guid? TilBegrep, string? KantfilKilde);

public sealed record GruppePremissRapport(int Kanter, int KanterIkkeFunnet, int Nye, int Fantes, int MastereIkkeFunnet, IReadOnlyList<string> Hull);

public sealed record GruppeSentralRapport(int Mastere, int Embeter, int NyeInstanser, int Fantes, IReadOnlyList<string> Hull);

public sealed record GruppemasterRapport(string Gruppe, KommunemasterImportRapport Mastere, GruppePremissRapport? Klageinstans, GruppeSentralRapport? Sentraliserte,
    GruppeFlyttetRapport? Flyttede = null);

public sealed record GruppeinstansRapport(string Gruppe, KommuneinstansRapport Instanser, int SentralisertFlyttet, int SentralisertUtelatt);

public sealed class GruppemasterTjeneste(RegelIdeDbContext db, KommunemasterTjeneste kommune)
{
    public const string Klagerolle = "klageinstans";

    /// <summary>Kilden for en instans av en sentralisert master (avgjørelse 6). Samme prefiks som instansene fra skjema, så de finnes på nytt.</summary>
    public static string SentralKilde(Masteroppsett o, string masterId) => o.Instansprefiks + masterId;

    public static GruppemasterTillegg LesTillegg(string sti)
    {
        using var dok = JsonDocument.Parse(File.ReadAllText(sti));
        var rot = dok.RootElement;
        var sentral = new Dictionary<string, IReadOnlyList<string>>();
        foreach (var m in rot.GetProperty("mastere").EnumerateArray())
        {
            if (m.TryGetProperty("sentralisert", out var s) && s.ValueKind == JsonValueKind.Object)
                sentral[m.GetProperty("id").GetString()!] = s.GetProperty("embeter").EnumerateArray().Select(e => e.GetProperty("orgnr").GetString()!).ToList();
        }
        var klager = new List<GruppeKlage>();
        if (rot.TryGetProperty("klager", out var kl))
        {
            foreach (var k in kl.EnumerateArray())
            {
                var deler = k.GetProperty("deler").EnumerateArray().Select(d =>
                {
                    GruppeKlagekant? kant = null;
                    if (d.GetProperty("kant") is { ValueKind: JsonValueKind.Object } ka)
                    {
                        kant = new GruppeKlagekant(ka.GetProperty("hjemmel").GetString()!, ka.GetProperty("fra_begrep").GetGuid(),
                            ka.TryGetProperty("til_begrep", out var tb) && tb.ValueKind == JsonValueKind.String ? tb.GetGuid() : null,
                            ka.TryGetProperty("kantfil_kilde", out var kk) && kk.ValueKind == JsonValueKind.String ? kk.GetString() : null);
                    }
                    var fi = d.GetProperty("forsteinstans").EnumerateArray()
                        .Select(f => (f.GetProperty("fasit").GetString()!, f.GetProperty("id").GetString()!)).ToList();
                    return new GruppeKlagedel(kant, fi);
                }).ToList();
                klager.Add(new GruppeKlage(k.GetProperty("id").GetString()!, k.GetProperty("tittel").GetString()!, deler));
            }
        }
        var flyttede = new List<GruppeFlyttet>();
        if (rot.TryGetProperty("flyttede", out var fl) && fl.ValueKind == JsonValueKind.Array)
        {
            foreach (var f in fl.EnumerateArray())
                flyttede.Add(new GruppeFlyttet(f.GetProperty("id").GetString()!, f.GetProperty("til").GetProperty("navn").GetString()!, f.GetProperty("grunn").GetString()!));
        }
        return new GruppemasterTillegg(sentral, klager, flyttede);
    }

    /// <summary>
    /// Masterne og tilleggstypene (samme import som for kommunene), deretter statsforvalteren som klageinstans på førsteinstansmasterne og
    /// instansene for de sentraliserte oppgavene. Tørrkjøring som standard; idempotent. Rekkefølgen: kantfila fsm-klager, kommunemasterne og
    /// fylkeskommunemasterne må være importert før statsforvaltermasterne (klagene peker på dem). Tjenestefasit-importen (barnehageloven.json,
    /// sykt-barn.json) skriver premissene til sine egne mastere på nytt; kjør den før denne.
    /// </summary>
    public async Task<GruppemasterRapport> MastereAsync(Masteroppsett o, KommunemasterFil fil, GruppemasterTillegg tillegg, string fasitmappe, bool skriv,
        string brukernavn, CancellationToken ct = default)
    {
        var mastere = await kommune.MastereAsync(fil, skriv, brukernavn, ct, o);
        GruppePremissRapport? premisser = tillegg.Klager.Count > 0 ? await KlageinstansAsync(tillegg, fasitmappe, skriv, brukernavn, ct) : null;
        GruppeSentralRapport? sentral = tillegg.SentralisertOrgnr.Count > 0 ? await SentraliserteAsync(o, fil, tillegg, skriv, brukernavn, ct) : null;
        GruppeFlyttetRapport? flyttede = tillegg.Flyttede is { Count: > 0 } ? await FlyttedeAsync(o, tillegg.Flyttede, skriv, brukernavn, ct) : null;
        return new GruppemasterRapport(o.Forvaltningsniva, mastere, premisser, sentral, flyttede);
    }

    /// <summary>
    /// [Ny, oppfølgingen av #607 2026-12-25] En master som er flyttet til en annen aktør, tas ut av gruppen: masteren blir historisk, og forslag
    /// om å koble skjema til den som venter, trekkes («Erstattet», ikke avvist; grunnen står i grunnlaget). Et forslag et menneske har godkjent
    /// eller avvist, en master et menneske har godkjent eller avvist, og instanser av masteren røres ikke; de står som hull. Den nye eieren
    /// importeres for seg (tjenestefasit, for eksempel skiltforskriften.json). Idempotent; tørrkjøring som standard.
    /// </summary>
    private async Task<GruppeFlyttetRapport> FlyttedeAsync(Masteroppsett o, IReadOnlyList<GruppeFlyttet> flyttede, bool skriv, string brukernavn, CancellationToken ct)
    {
        var hull = new List<string>();
        int tattUt = 0, alleredeUte = 0, trukket = 0;
        var naa = DateTimeOffset.UtcNow;
        foreach (var f in flyttede)
        {
            var kilde = o.Kildeprefiks + f.Id;
            var master = await db.Tjenester.FirstOrDefaultAsync(t => t.OppdagelsesKilde == kilde && t.Tjenestenivaa == Tjenestenivaer.Master
                                                                     && t.Entitetsstatus == "gjeldende", ct);
            if (master is null) { alleredeUte++; continue; }
            if (master.Godkjenning is "godkjent" or "avvist")
            {
                hull.Add($"{f.Id}: masteren er {master.Godkjenning} av et menneske og er ikke tatt ut. Et menneske må ta den ut (flyttet til {f.Til}).");
                continue;
            }
            var instanser = await db.Tjenester.CountAsync(t => t.MasterTjenesteId == master.Id && t.Entitetsstatus == "gjeldende", ct);
            if (instanser > 0)
                hull.Add($"{f.Id}: {instanser} instanser peker på masteren. De er ikke endret; et menneske må se på dem.");
            var forslag = await db.HandlingMasterforslag.Where(x => x.MasterTjenesteId == master.Id).ToListAsync(ct);
            foreach (var x in forslag)
            {
                if (x.Status == "Venter")
                {
                    trukket++;
                    if (!skriv) continue;
                    x.Status = "Erstattet";
                    x.BehandletTidspunkt = naa;
                    x.Grunnlag = $"{x.Grunnlag} Trukket: {f.Grunn}";
                }
            }
            var behandlet = forslag.Count(x => x.Status is "Godkjent" or "Avvist");
            if (behandlet > 0)
                hull.Add($"{f.Id}: {behandlet} forslag er behandlet av et menneske og er ikke endret.");
            tattUt++;
            if (!skriv) continue;
            master.Entitetsstatus = "historisk";
            master.SistEndretAv = brukernavn;
            master.SistEndretTidspunkt = naa;
            db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", master.Id, null,
                $"{KommunemasterTjeneste.Ord(o)}: tatt ut av gruppen, flyttet til {f.Til} ({o.Fasitfil}:{f.Id})", brukernavn));
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new GruppeFlyttetRapport(flyttede.Count, tattUt, alleredeUte, trukket, hull);
    }

    /// <summary>Avgjørelse 1: klageinstansen som premiss (rolle «klageinstans») på hver førsteinstansmaster, via klagekanten.</summary>
    private async Task<GruppePremissRapport> KlageinstansAsync(GruppemasterTillegg tillegg, string fasitmappe, bool skriv, string brukernavn, CancellationToken ct)
    {
        var hull = new List<string>();
        int kanter = 0, ikkeFunnet = 0, nye = 0, fantes = 0, mastereIkke = 0;
        var filer = new Dictionary<string, (KommunemasterFil Fil, Masteroppsett O)>();
        (KommunemasterFil, Masteroppsett)? Fasit(string navn)
        {
            if (filer.TryGetValue(navn, out var f)) return f;
            var o = navn == Masteroppsett.Kommune.Fasitfil ? Masteroppsett.Kommune : navn == Masteroppsett.Fylkeskommune.Fasitfil ? Masteroppsett.Fylkeskommune : null;
            var sti = Path.Combine(fasitmappe, navn);
            if (o is null || !File.Exists(sti)) return null;
            filer[navn] = (KommunemasterTjeneste.Les(sti), o);
            return filer[navn];
        }
        var lagt = new HashSet<(Guid, Guid)>();
        var rekke = new Dictionary<Guid, int>();
        foreach (var k in tillegg.Klager)
        {
            foreach (var del in k.Deler.Where(d => d.Kant is not null))
            {
                var kant = del.Kant!;
                var treff = kant.KantfilKilde is { } kilde
                    ? await db.Strukturkanter.Where(x => x.OppdagelsesKilde == kilde && x.Entitetsstatus == "gjeldende" && x.Status != "avvist")
                        .Select(x => x.Id).ToListAsync(ct)
                    : await db.Strukturkanter.Where(x => x.Typekode == "klage" && x.FraBegrepId == kant.FraBegrep && x.HjemmelEid == kant.Hjemmel
                                                         && (kant.TilBegrep == null || x.TilBegrepId == kant.TilBegrep)
                                                         && x.Entitetsstatus == "gjeldende" && x.Status != "avvist")
                        .Select(x => x.Id).ToListAsync(ct);
                if (treff.Count != 1)
                {
                    ikkeFunnet++;
                    hull.Add($"{k.Id}: klagekanten ({kant.KantfilKilde ?? kant.Hjemmel}) gir {treff.Count} treff, ikke ett. "
                             + (kant.KantfilKilde is not null ? "Importer kantfila fsm-klager først. " : "") + "Ingen premiss er lagt.");
                    continue;
                }
                kanter++;
                var kantId = treff[0];
                foreach (var (fasitnavn, id) in del.Forsteinstans)
                {
                    var f = Fasit(fasitnavn);
                    var rad = f?.Item1.Mastere.FirstOrDefault(m => m.Id == id);
                    if (f is null || rad is null) { mastereIkke++; hull.Add($"{k.Id}: førsteinstansmasteren {id} ({fasitnavn}) finnes ikke i fasiten."); continue; }
                    var mkilde = KommunemasterTjeneste.KildeFor(rad, f.Value.Item2);
                    var masterId = await db.Tjenester.Where(t => t.OppdagelsesKilde == mkilde && t.Entitetsstatus == "gjeldende" && t.Tjenestenivaa == Tjenestenivaer.Master)
                        .Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
                    if (masterId is null) { mastereIkke++; hull.Add($"{k.Id}: førsteinstansmasteren {id} er ikke importert ({mkilde})."); continue; }
                    if (!lagt.Add((masterId.Value, kantId))) continue;
                    if (await db.TjenestePremisser.AnyAsync(p => p.TjenesteId == masterId && p.StrukturkantId == kantId && p.Rolle == Klagerolle, ct))
                    {
                        fantes++;
                        continue;
                    }
                    nye++;
                    if (!skriv) continue;
                    if (!rekke.TryGetValue(masterId.Value, out var rekkefolge))
                        rekkefolge = await db.TjenestePremisser.Where(p => p.TjenesteId == masterId).Select(p => (int?)p.Rekkefolge).MaxAsync(ct) ?? -1;
                    rekke[masterId.Value] = ++rekkefolge;
                    db.TjenestePremisser.Add(new TjenestePremissEntitet
                    {
                        Id = Guid.NewGuid(), TjenesteId = masterId.Value, StrukturkantId = kantId, Rolle = Klagerolle,
                        Rekkefolge = rekkefolge, OpprettetAv = brukernavn,
                        OpprettetTidspunkt = DateTimeOffset.UtcNow,
                    });
                    db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", masterId.Value, null,
                        $"statsforvaltermaster: statsforvalteren som klageinstans ({k.Id}, avgjørelse 1)", brukernavn));
                }
            }
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new GruppePremissRapport(kanter, ikkeFunnet, nye, fantes, mastereIkke, hull);
    }

    /// <summary>Avgjørelse 6: en instans hos hvert embete en sentralisert oppgave er lagt til, og ingen andre steder.</summary>
    private async Task<GruppeSentralRapport> SentraliserteAsync(Masteroppsett o, KommunemasterFil fil, GruppemasterTillegg tillegg, bool skriv, string brukernavn,
        CancellationToken ct)
    {
        var hull = new List<string>();
        int embeter = 0, nye = 0, fantes = 0;
        foreach (var (id, orgnr) in tillegg.SentralisertOrgnr)
        {
            var rad = fil.Mastere.FirstOrDefault(m => m.Id == id);
            if (rad is null) continue;
            var kilde = KommunemasterTjeneste.KildeFor(rad, o);
            var master = await db.Tjenester.AsNoTracking().FirstOrDefaultAsync(t => t.OppdagelsesKilde == kilde && t.Entitetsstatus == "gjeldende"
                                                                                     && t.Tjenestenivaa == Tjenestenivaer.Master, ct);
            if (master is null) { hull.Add($"{id}: masteren er ikke importert ennå (kjør med ?skriv=true)."); continue; }
            if (orgnr.Count == 0) hull.Add($"{id}: embetet oppgaven er lagt til, står ikke i korpuset. Ingen instans.");
            foreach (var nr in orgnr)
            {
                var vid = await db.Virksomheter.Where(v => v.Organisasjonsnummer == nr && v.Forvaltningsniva == o.Forvaltningsniva)
                    .Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
                if (vid is null) { hull.Add($"{id}: embetet {nr} finnes ikke som {o.Forvaltningsniva} i virksomhetskatalogen."); continue; }
                embeter++;
                if (await db.Tjenester.AnyAsync(t => t.MasterTjenesteId == master.Id && t.VirksomhetId == vid && t.Entitetsstatus == "gjeldende", ct))
                {
                    fantes++;
                    continue;
                }
                nye++;
                if (!skriv) continue;
                var instans = new TjenesteEntitet
                {
                    Id = Guid.NewGuid(), VirksomhetId = vid, Tittel = master.Tittel, Status = "utkast", OpprettetAv = brukernavn,
                    OpprettetTidspunkt = DateTimeOffset.UtcNow, Tjenestenivaa = Tjenestenivaer.Instans, MasterTjenesteId = master.Id,
                    OppdagelsesKilde = SentralKilde(o, id), Godkjenning = "maskinelt_foreslatt", Kanaler = [], Sprak = [],
                    Lovpalagt = master.Lovpalagt, Pliktart = master.Pliktart,
                };
                db.Tjenester.Add(instans);
                db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", instans.Id, vid,
                    $"{KommunemasterTjeneste.Ord(o)}: instans for sentralisert oppgave ({o.Fasitfil}:{id}, avgjørelse 6)", brukernavn));
            }
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new GruppeSentralRapport(tillegg.SentralisertOrgnr.Count, embeter, nye, fantes, hull);
    }

    /// <summary>
    /// Instansene fra skjema, med samme regel som for kommunene. For en sentralisert oppgave (avgjørelse 6) gir skjemaet hos et annet embete ingen
    /// instans og intet forslag (å godkjenne forslaget ville gitt embetet en instans). I direkte modus kobles skjemaet til instansen hos det
    /// tildelte embetet når det er nøyaktig ett.
    /// </summary>
    public async Task<GruppeinstansRapport> InstanserAsync(Masteroppsett o, KommunemasterFil fil, GruppemasterTillegg tillegg, IReadOnlyList<KommuneSkjemapost> skjema,
        bool direkte, string? presisjonGrunn, bool skriv, string brukernavn, CancellationToken ct = default)
    {
        var (poster, flyttet, utelatt) = await SentralFilterAsync(o, fil, tillegg, skjema, direkte, ct);
        var r = await kommune.InstanserAsync(fil, poster, direkte, presisjonGrunn, skriv, brukernavn, ct, o);
        return new GruppeinstansRapport(o.Forvaltningsniva, r, flyttet, utelatt);
    }

    internal async Task<(List<KommuneSkjemapost> Poster, int Flyttet, int Utelatt)> SentralFilterAsync(Masteroppsett o, KommunemasterFil fil,
        GruppemasterTillegg tillegg, IReadOnlyList<KommuneSkjemapost> skjema, bool direkte, CancellationToken ct)
    {
        if (tillegg.SentralisertOrgnr.Count == 0) return (skjema.ToList(), 0, 0);
        var orgnr = tillegg.SentralisertOrgnr.Values.SelectMany(x => x).Distinct().ToList();
        var perOrgnr = await db.Virksomheter.Where(v => v.Organisasjonsnummer != null && orgnr.Contains(v.Organisasjonsnummer) && v.Forvaltningsniva == o.Forvaltningsniva)
            .ToDictionaryAsync(v => v.Organisasjonsnummer!, v => v.Id, ct);
        var tildelt = tillegg.SentralisertOrgnr.ToDictionary(x => x.Key, x => x.Value.Where(perOrgnr.ContainsKey).Select(n => perOrgnr[n]).ToList());
        var ut = new List<KommuneSkjemapost>();
        int flyttet = 0, utelatt = 0;
        foreach (var s in skjema)
        {
            var mal = KommunemasterTjeneste.Tildel(fil, s.HandlingId, s.Navn, s.KlyngeId).Mal;
            // Bare når alle målene er sentraliserte (et skjema med et vanlig mål i tillegg beholdes som det er).
            if (mal.Count == 0 || !mal.All(tildelt.ContainsKey)) { ut.Add(s); continue; }
            var embeter = mal.SelectMany(m => tildelt[m]).Distinct().ToList();
            if (embeter.Contains(s.AktorId)) { ut.Add(s); continue; }
            if (direkte && embeter.Count == 1) { ut.Add(s with { AktorId = embeter[0] }); flyttet++; continue; }
            utelatt++;
        }
        return (ut, flyttet, utelatt);
    }
}

using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data;

/// <summary>
/// [Ny, issue #508 PR 3, prosjekteierens avgjørelse 2026-11-27] Samlekjøringen: konverterer den LAGREDE kilde-HTML-en til alle gjeldende
/// Lovdata-kilder på nytt med dagens parser, fyller inn trykt nummer der kilden ikke får ny versjon, peker dokumentpekere om til gjeldende
/// versjon, og lager koblingsrapporten. Kjøres med tørrkjøring først (<c>skriv=false</c>), og mot den delte basen bare etter pg_dump og
/// prosjekteierens godkjenning (ikke før demoen av barnehageloven, prosjekteierens føring 2026-12-02).
///
/// <para><b>Rekkefølgen</b> (docs/35 §8):</para>
/// <list type="number">
/// <item><b>Kildene</b>, lover før forskrifter, hver i sitt eget scope og sine egne transaksjoner. Én kilde som feiler, stopper ikke de
/// andre; feilen står i rapporten. Kjøres den på nytt, gir en kilde som alt er konvertert «Uendret» (idempotent).</item>
/// <item><b>Ny versjon</b> når AKN endres (#361, #397 og #508s underledd endrer teksten), som ved en resynk
/// (<see cref="RettskildeImportTjeneste"/>): tagger flyttes etter sitatet, strukturkanter, bindinger og funn flagges når deltreet er
/// endret. Faglig vurderte kanter som ikke flagges, blir stående på den gamle versjonen og listes (prosjekteierens avgjørelse 2026-11-27:
/// flytting i #509). Den nye versjonen klassifiseres med disposisjonstyper med en gang, som i «konverter på nytt».</item>
/// <item><b>Innfylling (alternativ B):</b> får kilden ikke ny versjon, fylles <c>nummer</c> og <c>nummer_kilde</c> inn på de lagrede
/// nodene der eId og tekst-hash er uendret, fra kildens egen lagrede HTML. Gammel og ny verdi logges per node
/// (<see cref="KonverteringsloggEntitet"/>), og versjonen får en proveniensrad (juristrunden J5).</item>
/// <item><b>Dokumentpekere</b> (hjemler og løpetekstreferanser fra andre kilder) som peker på en erstattet versjon, pekes om til den
/// gjeldende versjonen av samme verk bare når eId-en finnes i begge og deltreet (eId, overskrift, hash) er likt. Resten listes og skrives
/// ikke. Hjemler med presisering løses på nytt via nummer (<see cref="PresiseringOppslag"/>). Alt logges.</item>
/// <item><b>Koblingsrapporten:</b> hva som ble flagget, hva som ble stående på en gammel versjon, og koblinger til noder som fikk ny tekst
/// eller forsvant, per tabell.</item>
/// </list>
/// </summary>
public sealed class SamlekonverteringTjeneste(IServiceScopeFactory scopes)
{
    public const string Bruker = "samlekonvertering-508";
    private const int MaksListe = 300;

    public sealed record Kilderesultat(
        Guid RettskildeId, string? Eli, string Utfall, Guid? NyRettskildeId, int NyeEider, int BorteEider, int EndretTekst,
        int NummerInnfylt, IReadOnlyList<string> Borte, IReadOnlyList<string> Endret, string? Feil);

    public sealed record Pekerrad(string Tabell, Guid RadId, string Eid, Guid GammelRettskildeId, Guid? NyRettskildeId, string Grunn);

    public sealed record Rapport(
        Guid KjoringId, bool Skrevet, DateTimeOffset Start, double Sekunder,
        Dictionary<string, int> Utfall, int Kilder, int NyVersjon, int NyeEider, int BorteEider, int EndretTekst, int NummerInnfylt,
        int Feil, IReadOnlyList<Kilderesultat> Feilede,
        Dictionary<string, int> Pekere, IReadOnlyList<Pekerrad> PekereIkkeFlyttet, IReadOnlyList<object> PresiseringEndret,
        Dictionary<string, object> Koblinger,
        Dictionary<string, int> Gjennomgang, IReadOnlyList<object> GjennomgangListe);

    public async Task<Rapport> KjorAsync(bool skriv, int? antall = null, IReadOnlyCollection<Guid>? ider = null, CancellationToken ct = default)
    {
        var kjoringId = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow;
        var klokke = Stopwatch.StartNew();

        List<(Guid Id, string Kildetype, string? Eli)> kilder;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
            var q = db.Rettskilder.AsNoTracking()
                .Where(r => r.Entitetsstatus == "gjeldende" && r.Importrolle == "primaer" && r.Innhold != null);
            if (ider is { Count: > 0 }) q = q.Where(r => ider.Contains(r.Id));
            var rader = await q.Select(r => new { r.Id, r.Kildetype, r.Eli }).ToListAsync(ct);
            kilder = rader.OrderBy(r => r.Kildetype == "Lov" ? 0 : 1).ThenBy(r => r.Eli, StringComparer.Ordinal)
                .Select(r => (r.Id, r.Kildetype, r.Eli)).ToList();
        }
        if (antall is { } n) kilder = kilder.Take(n).ToList();

        var resultater = new List<Kilderesultat>();
        var gjennomgang = new List<(string Eli, Gjennomgangspunkt Punkt)>();
        foreach (var (id, _, eli) in kilder)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                resultater.Add(await KonverterEnAsync(id, skriv, kjoringId, gjennomgang, ct));
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                resultater.Add(new Kilderesultat(id, eli, "Feil", null, 0, 0, 0, 0, [], [], $"{e.GetType().Name}: {e.Message}"));
            }
        }

        // Alle andre Lovdata-ledd og -punkt (erstattede versjoner, noder som ikke ble fylt inn) får nummer_kilde 'lopenummer': nummeret er
        // løpenummeret og er ikke trykt (juristrunden J5). Lå først i migrasjonen, men brukte over 30 sekunder på 726 000 rader.
        var lopenummerSatt = 0;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
            db.Database.SetCommandTimeout(TimeSpan.FromMinutes(20));
            const string vilkar = "kildesystem = 'lovdata' AND node_type IN ('ledd', 'punkt') AND nummer IS NOT NULL AND nummer_kilde IS NULL";
            lopenummerSatt = skriv
                ? await db.Database.ExecuteSqlRawAsync("UPDATE rettskilde_noder SET nummer_kilde = 'lopenummer' WHERE " + vilkar, ct)
                : await db.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM rettskilde_noder WHERE " + vilkar).SingleAsync(ct);
        }

        var (pekere, ikkeFlyttet, presisering) = await PekOmAsync(skriv, kjoringId, ct);
        pekere["nummer_kilde_lopenummer_satt"] = lopenummerSatt;
        var koblinger = await KoblingsrapportAsync(resultater, start, ct);

        return new Rapport(
            kjoringId, skriv, start, Math.Round(klokke.Elapsed.TotalSeconds, 1),
            resultater.GroupBy(r => r.Utfall).ToDictionary(g => g.Key, g => g.Count()),
            resultater.Count, resultater.Count(r => r.Utfall.StartsWith("NyVersjon", StringComparison.Ordinal)),
            resultater.Sum(r => r.NyeEider), resultater.Sum(r => r.BorteEider), resultater.Sum(r => r.EndretTekst),
            resultater.Sum(r => r.NummerInnfylt), resultater.Count(r => r.Feil is not null), resultater.Where(r => r.Feil is not null).ToList(),
            pekere, ikkeFlyttet.Take(MaksListe).ToList(), presisering, koblinger,
            gjennomgang.GroupBy(g => g.Punkt.Art).ToDictionary(g => g.Key, g => g.Count()),
            gjennomgang.Take(MaksListe * 3).Select(g => (object)new { g.Eli, g.Punkt.Art, g.Punkt.Eid, g.Punkt.Utdrag }).ToList());
    }

    private static readonly Regex ImportDatoLinje = new("""<FRBRdate date="[^"]*" name="regel-ide-import"/>""", RegexOptions.Compiled);

    private async Task<Kilderesultat> KonverterEnAsync(
        Guid id, bool skriv, Guid kjoringId, List<(string Eli, Gjennomgangspunkt Punkt)> gjennomgang, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
        var kilde = await db.Rettskilder.AsNoTracking().Where(r => r.Id == id)
            .Select(r => new { r.Id, r.Eli, r.Innhold, r.VirksomhetId, r.AknXml }).FirstAsync(ct);
        var resultat = LovdataKonverterer.Konverter(Encoding.UTF8.GetString(kilde.Innhold!));
        gjennomgang.AddRange(resultat.Gjennomgang.Select(g => (kilde.Eli ?? "", g)));

        var gamle = await db.RettskildeNoder.AsNoTracking().Where(n => n.RettskildeId == id)
            .Select(n => new { n.Id, n.Eid, n.TekstHash, n.Nummer, n.NummerKilde }).ToListAsync(ct);
        var gamleVedEid = gamle.GroupBy(n => n.Eid).ToDictionary(g => g.Key, g => g.First());
        var nyeVedEid = resultat.Noder.ToDictionary(n => n.Eid);
        var nye = nyeVedEid.Keys.Count(e => !gamleVedEid.ContainsKey(e));
        var borte = gamleVedEid.Keys.Where(e => !nyeVedEid.ContainsKey(e)).Order(StringComparer.Ordinal).ToList();
        var endret = nyeVedEid.Values.Where(n => gamleVedEid.TryGetValue(n.Eid, out var g) && g.TekstHash != n.TekstHash)
            .Select(n => n.Eid).Order(StringComparer.Ordinal).ToList();
        var aknEndret = kilde.AknXml is null || ImportDatoLinje.Replace(kilde.AknXml, "") != ImportDatoLinje.Replace(resultat.AknXml, "");

        // Innfylling er bare aktuell når kilden ikke får ny versjon: noder med samme eId og samme tekst-hash, der nummeret er et annet.
        var innfylling = gamle.Where(g => nyeVedEid.TryGetValue(g.Eid, out var ny) && ny.TekstHash == g.TekstHash
                                          && (ny.Nummer != g.Nummer || ny.NummerKilde != g.NummerKilde))
            .Select(g => (Gammel: g, Ny: nyeVedEid[g.Eid])).ToList();

        if (!skriv)
        {
            return new Kilderesultat(id, kilde.Eli, aknEndret ? "NyVersjon (tørrkjøring)" : "Uendret (tørrkjøring)", null, nye, borte.Count,
                endret.Count, aknEndret ? 0 : innfylling.Count, borte, endret, null);
        }

        var importer = scope.ServiceProvider.GetRequiredService<RettskildeImportTjeneste>();
        var import = await importer.ImporterMedUtfallAsync(resultat, kilde.VirksomhetId, Bruker, ct);
        var innfylt = 0;
        if (import.Utfall == RettskildeImportUtfall.NyVersjon)
        {
            var klassifiserer = scope.ServiceProvider.GetRequiredService<DisposisjonstypeTjeneste>();
            await klassifiserer.KlassifiserAsync(skriv: true, rettskildeId: import.RettskildeId, bruker: Bruker, ct: ct);
        }
        else if (import.Utfall == RettskildeImportUtfall.Uendret && innfylling.Count > 0)
        {
            var ider = innfylling.Select(i => i.Gammel.Id).ToList();
            var noder = await db.RettskildeNoder.Where(n => ider.Contains(n.Id)).ToDictionaryAsync(n => n.Id, ct);
            foreach (var (gammel, ny) in innfylling)
            {
                var node = noder[gammel.Id];
                db.Konverteringslogg.Add(new KonverteringsloggEntitet
                {
                    Id = Guid.NewGuid(), KjoringId = kjoringId, Art = "nummer", Tabell = "rettskilde_noder", RadId = node.Id,
                    RettskildeId = id, Eid = node.Eid, Gammel = $"{node.Nummer}|{node.NummerKilde}", Ny = $"{ny.Nummer}|{ny.NummerKilde}",
                    Tidspunkt = DateTimeOffset.UtcNow, Bruker = Bruker,
                });
                node.Nummer = ny.Nummer;
                node.NummerKilde = ny.NummerKilde;
                innfylt++;
            }
            var prov = ProveniensHjelper.NyRad("rettskilde", id, kilde.VirksomhetId, "endret", Bruker);
            prov.KildeReferanserJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                felt = "nummer", issue = 508, kjoring = kjoringId, noder = innfylt,
                merknad = "Trykt bokstav og nummer fylt inn fra versjonens egen lagrede kilde-HTML. eId, tekst og hash er uendret. Se konverteringslogg.",
            });
            db.Proveniens.Add(prov);
            await db.SaveChangesAsync(ct);
        }
        return new Kilderesultat(id, kilde.Eli, import.Utfall.ToString(), import.Utfall == RettskildeImportUtfall.NyVersjon ? import.RettskildeId : null,
            nye, borte.Count, endret.Count, innfylt, borte, endret, null);
    }

    private sealed record Avtrykk(string Eid, string? Overskrift, string? TekstHash);

    /// <summary>Deltreet under <paramref name="eid"/> (noden og alt med eId under den), sortert, som sammenligningsgrunnlag.</summary>
    private static List<Avtrykk> Deltre(IReadOnlyList<Avtrykk> noder, string eid) =>
        noder.Where(n => n.Eid == eid || n.Eid.StartsWith(eid + "/", StringComparison.Ordinal)).OrderBy(n => n.Eid, StringComparer.Ordinal).ToList();

    /// <summary>
    /// Steg 4: dokumentpekere til erstattede versjoner. <c>til_eid</c> kan være dokumentets ELI (peker på verket: flyttes), en node-eId,
    /// eller Lovdatas presiseringsform («…/§5-11/ledd/1», ikke en node). For de to siste sammenlignes deltreet til den lengste delen av eId-en
    /// som er en node i den gamle versjonen.
    /// </summary>
    private async Task<(Dictionary<string, int> Tall, List<Pekerrad> IkkeFlyttet, List<object> Presisering)> PekOmAsync(
        bool skriv, Guid kjoringId, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
        db.ChangeTracker.AutoDetectChangesEnabled = false;
        var tall = new Dictionary<string, int>();
        void Tell(string k) => tall[k] = tall.GetValueOrDefault(k) + 1;
        var ikkeFlyttet = new List<Pekerrad>();

        var gjeldende = await db.Rettskilder.AsNoTracking()
            .Where(r => r.Entitetsstatus == "gjeldende" && r.Importrolle == "primaer" && r.Eli != null && r.VirksomhetId == null)
            .Select(r => new { r.Id, r.Eli }).ToListAsync(ct);
        var gjeldendeVedEli = gjeldende.GroupBy(r => r.Eli!).ToDictionary(g => g.Key, g => g.First().Id);
        var erstattet = await db.Rettskilder.AsNoTracking().Where(r => r.Entitetsstatus == "erstattet" && r.VirksomhetId == null)
            .Select(r => new { r.Id, r.Eli }).ToDictionaryAsync(r => r.Id, r => r.Eli, ct);

        var nodecache = new Dictionary<Guid, List<Avtrykk>>();
        async Task<List<Avtrykk>> NoderAsync(Guid rid)
        {
            if (nodecache.TryGetValue(rid, out var l)) return l;
            l = await db.RettskildeNoder.AsNoTracking().Where(n => n.RettskildeId == rid)
                .Select(n => new Avtrykk(n.Eid, n.Overskrift, n.TekstHash)).ToListAsync(ct);
            if (nodecache.Count > 40) nodecache.Clear();
            nodecache[rid] = l;
            return l;
        }

        async Task<(Guid? Ny, string Grunn)> VurderAsync(Guid gammelId, string eid)
        {
            if (!erstattet.TryGetValue(gammelId, out var eli) || eli is null) return (null, "ikke_erstattet");
            if (!gjeldendeVedEli.TryGetValue(eli, out var nyId)) return (null, "ingen_gjeldende_versjon");
            if (eid == eli) return (nyId, "dokumentniva");
            var gamle = await NoderAsync(gammelId);
            var anker = eid;
            var gamleEider = gamle.Select(n => n.Eid).ToHashSet(StringComparer.Ordinal);
            while (!gamleEider.Contains(anker) && anker.LastIndexOf('/') > eli.Length) anker = anker[..anker.LastIndexOf('/')];
            if (!gamleEider.Contains(anker)) return (null, "eid_finnes_ikke_i_gammel_versjon");
            var nyeNoder = await NoderAsync(nyId);
            return Deltre(gamle, anker).SequenceEqual(Deltre(nyeNoder, anker)) ? (nyId, "likt_deltre") : (null, "deltre_endret");
        }

        // Hjemler.
        var erstattetIder = erstattet.Keys.ToList();
        var hjemler = await db.RettskildeHjemler.Where(h => erstattetIder.Contains(h.HjemmelRettskildeId)).ToListAsync(ct);
        foreach (var h in hjemler.OrderBy(h => h.HjemmelRettskildeId))
        {
            var (ny, grunn) = await VurderAsync(h.HjemmelRettskildeId, h.HjemmelEid);
            if (ny is null) { Tell($"hjemmel_ikke_flyttet_{grunn}"); ikkeFlyttet.Add(new("rettskilde_hjemler", h.Id, h.HjemmelEid, h.HjemmelRettskildeId, null, grunn)); continue; }
            Tell($"hjemmel_flyttet_{grunn}");
            if (!skriv) continue;
            db.Konverteringslogg.Add(Logg(kjoringId, "hjemmel_peker", "rettskilde_hjemler", h.Id, h.RettskildeId, h.HjemmelEid, h.HjemmelRettskildeId.ToString(), ny.ToString()));
            h.HjemmelRettskildeId = ny.Value;
            db.Entry(h).Property(x => x.HjemmelRettskildeId).IsModified = true;
        }
        if (skriv) await db.SaveChangesAsync(ct);

        // Løpetekstreferanser, gruppert per gammel målversjon.
        var referanser = await db.RettskildeReferanser.Where(r => erstattetIder.Contains(r.TilRettskildeId)).ToListAsync(ct);
        var finnes = (await db.RettskildeReferanser.AsNoTracking().Select(r => new { r.FraNodeId, r.TilRettskildeId, r.TilEid }).ToListAsync(ct))
            .Select(r => (r.FraNodeId, r.TilRettskildeId, r.TilEid)).ToHashSet();
        var teller = 0;
        foreach (var r in referanser.OrderBy(r => r.TilRettskildeId))
        {
            var (ny, grunn) = await VurderAsync(r.TilRettskildeId, r.TilEid);
            if (ny is null) { Tell($"referanse_ikke_flyttet_{grunn}"); ikkeFlyttet.Add(new("rettskilde_referanser", r.Id, r.TilEid, r.TilRettskildeId, null, grunn)); continue; }
            if (finnes.Contains((r.FraNodeId, ny.Value, r.TilEid))) { Tell("referanse_ikke_flyttet_finnes_alt"); continue; }
            Tell($"referanse_flyttet_{grunn}");
            if (!skriv) continue;
            db.Konverteringslogg.Add(Logg(kjoringId, "referanse_peker", "rettskilde_referanser", r.Id, null, r.TilEid, r.TilRettskildeId.ToString(), ny.ToString()));
            finnes.Add((r.FraNodeId, ny.Value, r.TilEid));
            r.TilRettskildeId = ny.Value;
            db.Entry(r).Property(x => x.TilRettskildeId).IsModified = true;
            if (++teller % 5000 == 0) await db.SaveChangesAsync(ct);
        }
        if (skriv) await db.SaveChangesAsync(ct);

        // Presisering via nummer (#508 AK4, J3): alle hjemler der kilden har en presisering, mot målets gjeldende versjon.
        var presisering = new List<object>();
        var gjeldendeIder = gjeldende.Select(g => g.Id).ToList();
        var medPresisering = await db.RettskildeHjemler.Where(h => gjeldendeIder.Contains(h.RettskildeId)).ToListAsync(ct);
        foreach (var gruppe in medPresisering.GroupBy(h => h.RettskildeId))
        {
            var innhold = await db.Rettskilder.AsNoTracking().Where(r => r.Id == gruppe.Key).Select(r => r.Innhold).FirstOrDefaultAsync(ct);
            if (innhold is null) continue;
            var pres = LovdataHtmlParser.TolkHjemmelPresiseringer(Encoding.UTF8.GetString(innhold));
            if (pres.Count == 0) continue;
            var eksisterende = gruppe.Select(h => h.HjemmelEid).ToHashSet(StringComparer.Ordinal);
            foreach (var h in gruppe)
            {
                var nokkel = pres.Keys.FirstOrDefault(k => h.HjemmelEid == k || h.HjemmelEid.StartsWith(k + "/", StringComparison.Ordinal));
                if (nokkel is null) continue;
                var (eid, ulost) = await PresiseringOppslag.LosAsync(db, h.HjemmelRettskildeId, nokkel, pres[nokkel], ct);
                if (eid == h.HjemmelEid && ulost == h.UlostPresisering) { Tell("presisering_uendret"); continue; }
                if (eid != h.HjemmelEid && eksisterende.Contains(eid)) { Tell("presisering_ikke_skrevet_finnes_alt"); continue; }
                Tell("presisering_endret");
                presisering.Add(new { h.Id, Kilde = h.RettskildeId, Presisering = pres[nokkel], Gammel = h.HjemmelEid, GammelUlost = h.UlostPresisering, Ny = eid, NyUlost = ulost });
                if (!skriv) continue;
                db.Konverteringslogg.Add(Logg(kjoringId, "presisering", "rettskilde_hjemler", h.Id, h.RettskildeId, nokkel,
                    $"{h.HjemmelEid}|{h.UlostPresisering}", $"{eid}|{ulost}"));
                eksisterende.Remove(h.HjemmelEid);
                eksisterende.Add(eid);
                h.HjemmelEid = eid;
                h.UlostPresisering = ulost;
                db.Entry(h).Property(x => x.HjemmelEid).IsModified = true;
                db.Entry(h).Property(x => x.UlostPresisering).IsModified = true;
            }
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return (tall, ikkeFlyttet, presisering);
    }

    private static KonverteringsloggEntitet Logg(Guid kjoring, string art, string tabell, Guid rad, Guid? rettskilde, string? eid, string? gammel, string? ny) =>
        new()
        {
            Id = Guid.NewGuid(), KjoringId = kjoring, Art = art, Tabell = tabell, RadId = rad, RettskildeId = rettskilde, Eid = eid,
            Gammel = gammel, Ny = ny, Tidspunkt = DateTimeOffset.UtcNow, Bruker = Bruker,
        };

    /// <summary>Steg 5: koblingene til versjonene som ble erstattet i kjøringen.</summary>
    private async Task<Dictionary<string, object>> KoblingsrapportAsync(List<Kilderesultat> resultater, DateTimeOffset start, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RegelIdeDbContext>();
        var rapport = new Dictionary<string, object>();
        var erstattet = resultater.Where(r => r.NyRettskildeId is not null).Select(r => r.RettskildeId).ToList();
        // Noder som fikk ny tekst eller forsvant, per erstattet versjon.
        var endretEller = resultater.Where(r => r.NyRettskildeId is not null)
            .SelectMany(r => r.Endret.Select(e => (r.RettskildeId, Eid: e, Hva: "ny_tekst")).Concat(r.Borte.Select(e => (r.RettskildeId, Eid: e, Hva: "borte"))))
            .ToList();
        var endretSett = endretEller.Select(x => (x.RettskildeId, x.Eid)).ToHashSet();

        var kanter = await db.Strukturkanter.AsNoTracking().Where(k => k.HjemmelRettskildeId != null && erstattet.Contains(k.HjemmelRettskildeId.Value))
            .Select(k => new { k.Id, k.HjemmelEid, k.Status, Flagget = k.HjemmelEndretTidspunkt != null && k.HjemmelEndretTidspunkt >= start }).ToListAsync(ct);
        rapport["strukturkanter"] = new
        {
            PaaErstattetVersjon = kanter.Count,
            Flagget = kanter.Count(k => k.Flagget),
            FagligVurdertIkkeFlagget = kanter.Where(k => !k.Flagget && (k.Status == Strukturkanter.FagligVurdert || k.Status == Strukturkanter.Godkjent))
                .Select(k => new { k.Id, k.HjemmelEid, k.Status }).ToList(),
            Flaggede = kanter.Where(k => k.Flagget).Select(k => new { k.Id, k.HjemmelEid, k.Status }).ToList(),
        };
        rapport["navneform_bindinger_flagget"] = await db.NavneformBindinger.CountAsync(b => b.HjemmelEndretTidspunkt != null && b.HjemmelEndretTidspunkt >= start, ct);
        rapport["funn_kilde_endret"] = await db.Funn.CountAsync(f => f.KildeEndretTidspunkt != null && f.KildeEndretTidspunkt >= start, ct);
        var tagger = await db.TekstTagger.AsNoTracking().Where(t => erstattet.Contains(t.RettskildeId))
            .Select(t => new { t.Id, t.NodeEid, t.QuoteExact, t.Kind, t.KreverGjennomgang }).ToListAsync(ct);
        rapport["tagger_krever_gjennomgang"] = tagger.Where(t => t.KreverGjennomgang).Select(t => new { t.Id, t.NodeEid, t.QuoteExact, t.Kind }).ToList();

        async Task<object> UflaggetAsync<T>(IQueryable<T> rader, Func<T, Guid> rid, Func<T, string?> eid)
        {
            var liste = await rader.ToListAsync(ct);
            var berort = liste.Where(x => eid(x) is { } e && endretSett.Contains((rid(x), e))).Select(x => new { Eid = eid(x) }).Take(MaksListe).ToList();
            return new { PaaErstattetVersjon = liste.Count, TilNodeMedNyTekstEllerBorte = berort.Count, Liste = berort };
        }
        rapport["begrepsforekomster"] = await UflaggetAsync(db.Begrepsforekomster.AsNoTracking().Where(x => erstattet.Contains(x.RettskildeId)).Select(x => new { x.RettskildeId, x.NodeEid }), x => x.RettskildeId, x => x.NodeEid);
        rapport["navnekandidater"] = await UflaggetAsync(db.Navnekandidater.AsNoTracking().Where(x => erstattet.Contains(x.RettskildeId)).Select(x => new { x.RettskildeId, x.NodeEid }), x => x.RettskildeId, x => x.NodeEid);
        rapport["virksomhet_kandidater"] = await UflaggetAsync(db.VirksomhetKandidater.AsNoTracking().Where(x => erstattet.Contains(x.RettskildeId)).Select(x => new { x.RettskildeId, x.NodeEid }), x => x.RettskildeId, x => x.NodeEid);
        rapport["rettskilde_disposisjonstyper"] = await UflaggetAsync(db.RettskildeDisposisjonstyper.AsNoTracking().Where(x => erstattet.Contains(x.RettskildeId)).Select(x => new { x.RettskildeId, x.NodeEid }), x => x.RettskildeId, x => x.NodeEid);
        rapport["kildefeil"] = await UflaggetAsync(db.Kildefeil.AsNoTracking().Where(x => erstattet.Contains(x.RettskildeId)).Select(x => new { x.RettskildeId, x.RettskildeEid }), x => x.RettskildeId, x => x.RettskildeEid);
        rapport["handling_regelverksreferanser"] = await UflaggetAsync(db.HandlingRegelverksreferanser.AsNoTracking().Where(x => erstattet.Contains(x.TilRettskildeId)).Select(x => new { x.TilRettskildeId, x.TilEid }), x => x.TilRettskildeId, x => x.TilEid);
        rapport["tjeneste_regelverksreferanser"] = await UflaggetAsync(db.TjenesteRegelverksreferanser.AsNoTracking().Where(x => erstattet.Contains(x.TilRettskildeId)).Select(x => new { x.TilRettskildeId, x.TilEid }), x => x.TilRettskildeId, x => x.TilEid);
        rapport["strukturkant_bekreftelser"] = await UflaggetAsync(db.StrukturkantBekreftelser.AsNoTracking().Where(x => erstattet.Contains(x.HjemmelRettskildeId)).Select(x => new { x.HjemmelRettskildeId, x.HjemmelEid }), x => x.HjemmelRettskildeId, x => x.HjemmelEid);
        rapport["aktortype_utsagn"] = await UflaggetAsync(db.AktortypeUtsagn.AsNoTracking().Where(x => x.HjemmelRettskildeId != null && erstattet.Contains(x.HjemmelRettskildeId.Value)).Select(x => new { x.HjemmelRettskildeId, x.HjemmelEid }), x => x.HjemmelRettskildeId!.Value, x => x.HjemmelEid);

        // Koblinger som bare lagrer eId (slås opp i gjeldende versjon): treffer de en eId som fikk ny tekst eller forsvant?
        var endretEider = endretEller.Select(x => x.Eid).ToHashSet(StringComparer.Ordinal);
        var begreper = await db.Begreper.AsNoTracking().Where(b => b.LovreferanseEid != null).Select(b => new { b.Id, b.LovreferanseEid }).ToListAsync(ct);
        // En lokal eId («kap-I/ledd-1», ledd direkte under et kapittel) sier ikke hvilket dokument den gjelder, så den kan ikke kontrolleres
        // her; den listes for seg (prøven i kopien 2026-12-02 ga 11 falske treff før dette skillet).
        rapport["begreper_bare_eid"] = new
        {
            Antall = begreper.Count,
            Berort = begreper.Where(b => b.LovreferanseEid!.StartsWith("https://", StringComparison.Ordinal) && endretEider.Contains(b.LovreferanseEid)).ToList(),
            LokalEidUtenDokument = begreper.Count(b => !b.LovreferanseEid!.StartsWith("https://", StringComparison.Ordinal)),
        };
        return rapport;
    }
}

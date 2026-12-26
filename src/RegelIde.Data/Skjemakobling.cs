using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Formatet i <c>data/fasit/tjenester/&lt;lov&gt;-skjemaregler.json</c>.</summary>
public sealed record Skjemaregler(
    [property: JsonPropertyName("fasit")] string Fasit,
    [property: JsonPropertyName("kontekst")] string Kontekst,
    [property: JsonPropertyName("kontekst_bare_kategori_utelat")] string? KontekstBareKategoriUtelat,
    [property: JsonPropertyName("utelat_alltid")] IReadOnlyList<string> UtelatAlltid,
    [property: JsonPropertyName("tillatte_par")] IReadOnlyList<IReadOnlyList<string>> TillattePar,
    [property: JsonPropertyName("regler")] IReadOnlyList<Skjemaregel> Regler)
{
    public static Skjemaregler Les(string sti) =>
        JsonSerializer.Deserialize<Skjemaregler>(File.ReadAllText(sti)) ?? throw new InvalidOperationException($"{sti} er tom.");
}

public sealed record Skjemaregel(
    [property: JsonPropertyName("tjeneste")] string Tjeneste,
    [property: JsonPropertyName("inkluder")] IReadOnlyList<string> Inkluder,
    [property: JsonPropertyName("utelat")] IReadOnlyList<string> Utelat);

/// <summary>Utfallet for ett skjema: hvilke tjenester reglene peker på, og grunnlaget. <see cref="Tvetydig"/> når flere tjenester som ikke
/// er et tillatt par, passer.</summary>
public sealed record Skjematreff(IReadOnlyList<(string Tjeneste, string Grunnlag)> Treff, bool Tvetydig);

/// <summary>[Endret, avgjørelsesrunden 2026-12-26] <see cref="Trukket"/>: ventende forslag fra samme regelfil som reglene ikke lenger gir (status
/// «Erstattet», med grunnen i grunnlaget). Et forslag et menneske har godkjent eller avvist, røres ikke.</summary>
public sealed record SkjemakoblingRapport(
    bool Torrkjoring, int Vurdert, int IKontekst, int NyeForslag, int FantesFra, int Tvetydige, int Ukoblede,
    IReadOnlyDictionary<string, int> PerTjeneste, IReadOnlyList<string> TvetydigeEksempler, IReadOnlyList<string> Hull, int Trukket = 0);

/// <summary>
/// [Ny, barnehagedemoen PR 3b, Johanns avgjørelse 2026-12-02] Foreslår koblinger fra kommunenes skjema til mastertjenestene. Reglene er
/// data (en JSON-fil per lov) og leser bare skjemaets navn og kategori. Et skjema utenfor konteksten (uten «barnehag» i navn eller kategori)
/// vurderes ikke. Passer flere tjenester, og de ikke er et tillatt par (for eksempel redusert foreldrebetaling og gratis kjernetid i samme
/// skjema), blir skjemaet stående ukoblet. Forslaget har grunnlaget i klartekst og godkjennes av et menneske.
/// </summary>
public sealed class SkjemakoblingTjeneste(RegelIdeDbContext db)
{
    public const string Kildetype = "kommune_tjeneste";

    /// <summary>Ren funksjon: hvilke tjenester passer navnet og kategorien? Null når skjemaet er utenfor konteksten eller utelatt.</summary>
    public static Skjematreff? Vurder(Skjemaregler regler, string navn, string? kategori)
    {
        // Konteksten står i navnet, eller bare i kategorien. I det siste tilfellet utelates skjema som navngir skole, SFO eller opplæring
        // (kategorier som «Barnehage og skule» dekker begge).
        if (!Regex.IsMatch(navn, regler.Kontekst, RegexOptions.IgnoreCase))
        {
            if (kategori is null || !Regex.IsMatch(kategori, regler.Kontekst, RegexOptions.IgnoreCase)) return null;
            if (regler.KontekstBareKategoriUtelat is { } u && Regex.IsMatch(navn, u, RegexOptions.IgnoreCase)) return null;
        }
        if (regler.UtelatAlltid.Any(u => Regex.IsMatch(navn, u, RegexOptions.IgnoreCase))) return null;
        var treff = new List<(string, string)>();
        foreach (var r in regler.Regler)
        {
            if (r.Utelat.Any(u => Regex.IsMatch(navn, u, RegexOptions.IgnoreCase))) continue;
            var m = r.Inkluder.Select(i => Regex.Match(navn, i, RegexOptions.IgnoreCase)).FirstOrDefault(x => x.Success);
            if (m is not null) treff.Add((r.Tjeneste, $"Navnet inneholder «{m.Value}» (regel {r.Tjeneste})."));
        }
        var tjenester = treff.Select(t => t.Item1).Distinct().ToList();
        var tvetydig = tjenester.Count > 1
            && !regler.TillattePar.Any(p => tjenester.All(t => p.Contains(t)));
        return new Skjematreff(tvetydig ? [] : treff, tvetydig);
    }

    public async Task<SkjemakoblingRapport> KjorAsync(Skjemaregler regler, bool torrkjoring, string brukernavn, CancellationToken ct = default)
    {
        var hull = new List<string>();
        var mastere = new Dictionary<string, Guid>();
        foreach (var id in regler.Regler.Select(r => r.Tjeneste).Distinct())
        {
            var kilde = $"fasit:{TjenestefasitImport.Mappe}/{regler.Fasit}:{id}";
            var m = await db.Tjenester.Where(t => t.OppdagelsesKilde == kilde && t.Tjenestenivaa == Tjenestenivaer.Master && t.Entitetsstatus == "gjeldende")
                .Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
            if (m is null) hull.Add($"Mastertjenesten {id} finnes ikke (er tjenestefasiten importert?). Regelen er ikke brukt.");
            else mastere[id] = m.Value;
        }

        var skjema = await db.Handlinger
            .Join(db.EksterneKilder.Where(e => e.Kildetype == Kildetype), h => h.EksternKildeId, e => e.Id,
                (h, e) => new { h.Id, h.Navn, Kategori = e.RaaJson })
            .ToListAsync(ct);
        var eksisterende = (await db.HandlingMasterforslag.Select(f => new { f.HandlingId, f.MasterTjenesteId }).ToListAsync(ct))
            .Select(f => (f.HandlingId, f.MasterTjenesteId)).ToHashSet();

        int iKontekst = 0, nye = 0, fantes = 0, tvetydige = 0, ukoblede = 0;
        var produsert = new HashSet<(Guid, Guid)>();
        var perTjeneste = new Dictionary<string, int>();
        var tvetydigeEksempler = new List<string>();
        foreach (var s in skjema)
        {
            var kategori = Kategori(s.Kategori);
            var vurdering = Vurder(regler, s.Navn, kategori);
            if (vurdering is null) continue;
            iKontekst++;
            if (vurdering.Tvetydig)
            {
                tvetydige++;
                if (tvetydigeEksempler.Count < 25) tvetydigeEksempler.Add(s.Navn);
                continue;
            }
            if (vurdering.Treff.Count == 0) { ukoblede++; continue; }
            foreach (var (tjeneste, grunnlag) in vurdering.Treff)
            {
                if (!mastere.TryGetValue(tjeneste, out var masterId)) continue;
                perTjeneste[tjeneste] = perTjeneste.GetValueOrDefault(tjeneste) + 1;
                produsert.Add((s.Id, masterId));
                if (eksisterende.Contains((s.Id, masterId))) { fantes++; continue; }
                nye++;
                if (!torrkjoring)
                {
                    db.HandlingMasterforslag.Add(new HandlingMasterforslagEntitet
                    {
                        Id = Guid.NewGuid(), HandlingId = s.Id, MasterTjenesteId = masterId, Regel = $"skjemaregler:{regler.Fasit}:{tjeneste}",
                        Grunnlag = grunnlag, OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
                    });
                    eksisterende.Add((s.Id, masterId));
                }
            }
        }
        // [Ny, avgjørelsesrunden 2026-12-26, #600] Et ventende forslag fra denne regelfila som reglene ikke lenger gir (regelen er rettet), trekkes:
        // status «Erstattet», ikke avvist. Bare et menneske avviser. Godkjente og avviste forslag røres ikke.
        var prefiks = $"skjemaregler:{regler.Fasit}:";
        var trukket = 0;
        var naa = DateTimeOffset.UtcNow;
        foreach (var f in await db.HandlingMasterforslag.Where(f => f.Regel.StartsWith(prefiks) && f.Status == "Venter").ToListAsync(ct))
        {
            if (produsert.Contains((f.HandlingId, f.MasterTjenesteId))) continue;
            trukket++;
            if (torrkjoring) continue;
            f.Status = "Erstattet";
            f.BehandletTidspunkt = naa;
            f.Grunnlag = $"{f.Grunnlag} Trukket: reglene i {regler.Fasit.Replace(".json", "-skjemaregler.json")} gir ikke lenger forslaget.";
        }
        if (!torrkjoring) await db.SaveChangesAsync(ct);
        return new SkjemakoblingRapport(torrkjoring, skjema.Count, iKontekst, nye, fantes, tvetydige, ukoblede, perTjeneste, tvetydigeEksempler, hull,
            trukket);
    }

    /// <summary>Godkjenner forslaget: handlingen knyttes til kommunens instans av masteren, som opprettes ved behov (docs/17 §5.3). Instansen
    /// får masterens tittel og ingen andre felt (ren kobling, ingen feltarv, §5.1).</summary>
    public async Task<HandlingMasterforslagEntitet?> GodkjennAsync(Guid forslagId, string brukernavn, CancellationToken ct = default)
    {
        var f = await db.HandlingMasterforslag.FirstOrDefaultAsync(x => x.Id == forslagId, ct);
        if (f is null) return null;
        var virksomhetId = await db.Handlinger.Where(h => h.Id == f.HandlingId)
            .Join(db.Tjenester, h => h.TjenesteId, t => t.Id, (h, t) => t.VirksomhetId).FirstOrDefaultAsync(ct)
            ?? throw new ArgumentException("Skjemaet hører ikke til en virksomhet.");
        var master = await db.Tjenester.FirstAsync(t => t.Id == f.MasterTjenesteId, ct);
        var instans = await db.Tjenester.FirstOrDefaultAsync(t => t.MasterTjenesteId == master.Id && t.VirksomhetId == virksomhetId
                                                                  && t.Entitetsstatus == "gjeldende", ct);
        if (instans is null)
        {
            instans = new TjenesteEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = virksomhetId, Tittel = master.Tittel, Status = "utkast", OpprettetAv = brukernavn,
                OpprettetTidspunkt = DateTimeOffset.UtcNow, Tjenestenivaa = Tjenestenivaer.Instans, MasterTjenesteId = master.Id,
                OppdagelsesKilde = "skjemakobling", Kanaler = [], Sprak = [],
            };
            db.Tjenester.Add(instans);
        }
        if (!await db.HandlingTjenester.AnyAsync(x => x.HandlingId == f.HandlingId && x.TjenesteId == instans.Id, ct))
        {
            db.HandlingTjenester.Add(new HandlingTjenesteEntitet { Id = Guid.NewGuid(), HandlingId = f.HandlingId, TjenesteId = instans.Id });
        }
        f.Status = "Godkjent";
        f.BehandletAv = brukernavn;
        f.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return f;
    }

    public async Task<HandlingMasterforslagEntitet?> AvvisAsync(Guid forslagId, string brukernavn, CancellationToken ct = default)
    {
        var f = await db.HandlingMasterforslag.FirstOrDefaultAsync(x => x.Id == forslagId, ct);
        if (f is null) return null;
        f.Status = "Avvist";
        f.BehandletAv = brukernavn;
        f.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return f;
    }

    private static string? Kategori(string? raaJson)
    {
        if (string.IsNullOrEmpty(raaJson)) return null;
        using var d = JsonDocument.Parse(raaJson);
        return d.RootElement.TryGetProperty("kategori", out var k) && k.ValueKind == JsonValueKind.String ? k.GetString() : null;
    }
}

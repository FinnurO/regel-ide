using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, kilde 5 i skjemakoblingen, docs/40 §8 og uklarheten u18] Flytter kommuneskjema som ligger under feil kommune fordi skrapingen slo opp
/// kommunen på navn (to kommuner heter Herøy). Fasiten er forarbeidet (<c>data/fasit/skjema/forarbeid/kommune_tjeneste/mangler-aktor.json</c>):
/// postene med årsaken «domenet tilhører en annen kommune enn den handlingen henger under» og <c>forslag_aktor_id</c>, der domeneeieren er
/// lest i Enhetsregisteret (feltet hjemmeside). Andre årsaker (skjema på en nabokommunes domene) røres ikke; de er uklarheter, ikke datafeil.
/// <para>
/// For hver handling: (1) handlingen flyttes til kommunens plassholdertjeneste «Kommunale skjema — X». Har kommunen ingen, og alle handlingene
/// i den gamle plassholderen skal flyttes, flyttes selve plassholderen (virksomheten byttes); ellers står det som hull. (2) Handlingen peker
/// deretter på kildeposten som oppgir riktig organisasjonsnummer (<c>&lt;orgnr&gt;::&lt;url&gt;</c>), når den finnes, så importen
/// (<see cref="EksternTjenestelisteHandlingSeed"/>) finner den igjen. Kildepostene selv røres aldri. Hver endring får en proveniensrad.
/// </para>
/// Tørrkjøring er standard. Idempotent: en handling som alt står riktig, er uendret.
/// </summary>
public sealed class KommuneskjemaDomeneretting(RegelIdeDbContext db)
{
    public const string Arsak = "domenet tilhører en annen kommune enn den handlingen henger under";
    public const string Prefiks = "Kommunale skjema — ";
    private const string Endretav = "skjemakobling-domeneretting";

    public sealed record Endring(Guid HandlingId, string Navn, string FraKommune, string TilKommune, bool TjenesteFlyttet, bool KildeByttet);

    public sealed record Rapport(bool Skrevet, int Kandidater, int Endret, int Uendret, int TjenesterFlyttet, int KilderByttet,
        IReadOnlyList<Endring> Endringer, IReadOnlyList<string> Hull);

    public sealed record Post(Guid HandlingId, Guid TilAktorId, string? Url, string? Grunnlag);

    public static List<Post> LesFasit(string sti)
    {
        var rot = JsonNode.Parse(File.ReadAllText(sti));
        return (rot?["skjema"] as JsonArray ?? [])
            .Where(x => (string?)x?["arsak"] == Arsak && Guid.TryParse((string?)x?["handling_id"], out _) && Guid.TryParse((string?)x?["forslag_aktor_id"], out _))
            .Select(x => new Post(Guid.Parse((string)x!["handling_id"]!), Guid.Parse((string)x["forslag_aktor_id"]!), (string?)x["url"], (string?)x["grunnlag"]))
            .ToList();
    }

    public async Task<Rapport> KjorAsync(IReadOnlyList<Post> poster, bool skriv, CancellationToken ct = default)
    {
        var hull = new List<string>();
        var endringer = new List<Endring>();
        int uendret = 0, tjFlyttet = 0, kilder = 0;
        var naa = DateTimeOffset.UtcNow;
        var ider = poster.Select(p => p.HandlingId).ToHashSet();
        var handlinger = await db.Handlinger.Where(h => ider.Contains(h.Id) && h.Entitetsstatus == "gjeldende").ToDictionaryAsync(h => h.Id, ct);
        var tjenesteIder = handlinger.Values.Select(h => h.TjenesteId).ToHashSet();
        var tilIder = poster.Select(p => p.TilAktorId).Distinct().ToList();
        var tjenester = await db.Tjenester.Where(t => tjenesteIder.Contains(t.Id) || (t.Entitetsstatus == "gjeldende" && t.Tittel.StartsWith(Prefiks)
                                                       && t.VirksomhetId != null && tilIder.Contains(t.VirksomhetId.Value)))
            .ToDictionaryAsync(t => t.Id, ct);
        var aktorIder = poster.Select(p => p.TilAktorId).Concat(tjenester.Values.Where(t => t.VirksomhetId != null).Select(t => t.VirksomhetId!.Value)).ToHashSet();
        var virksomheter = await db.Virksomheter.AsNoTracking().Where(v => aktorIder.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, v => (v.Navn, v.Organisasjonsnummer), ct);
        var eksternIder = poster.Where(p => p.Url is not null && virksomheter.ContainsKey(p.TilAktorId))
            .Select(p => virksomheter[p.TilAktorId].Organisasjonsnummer + "::" + p.Url).ToHashSet();
        var kildeposter = await db.EksterneKilder.AsNoTracking().Where(e => e.Kildetype == KommuneTjenesteHenter.Kildetype && eksternIder.Contains(e.EksternId))
            .ToDictionaryAsync(e => e.EksternId, e => e.Id, ct);
        var kildeIder = kildeposter.Values.ToList();
        var opptatt = (await db.Handlinger.AsNoTracking().Where(h => h.EksternKildeId != null && kildeIder.Contains(h.EksternKildeId.Value))
            .Select(h => new { h.Id, K = h.EksternKildeId!.Value, h.TjenesteId }).ToListAsync(ct));

        // Plassholderne som må flyttes: den gamle plassholderen flyttes til kommunen når kommunen ikke har en, og alle de gjeldende
        // handlingene i den skal flyttes til samme kommune.
        var iTjeneste = await db.Handlinger.AsNoTracking().Where(h => tjenesteIder.Contains(h.TjenesteId) && h.Entitetsstatus == "gjeldende")
            .GroupBy(h => h.TjenesteId).Select(g => new { g.Key, Ider = g.Select(h => h.Id).ToList() }).ToDictionaryAsync(x => x.Key, x => x.Ider, ct);

        var opprinnelig = tjenester.ToDictionary(x => x.Key, x => x.Value.VirksomhetId);
        var flyttede = new Dictionary<Guid, Guid>(); // gammel plassholder -> kommunen den flyttes til (i denne kjøringen)
        foreach (var p in poster)
        {
            if (!handlinger.TryGetValue(p.HandlingId, out var h)) { hull.Add($"Handlingen {p.HandlingId} finnes ikke, eller er ikke gjeldende."); continue; }
            if (!virksomheter.TryGetValue(p.TilAktorId, out var til)) { hull.Add($"Aktøren {p.TilAktorId} for «{h.Navn}» finnes ikke i katalogen."); continue; }
            var t = tjenester[h.TjenesteId];
            var fraNavn = opprinnelig[t.Id] is { } fv && virksomheter.TryGetValue(fv, out var fra) ? $"{fra.Navn} ({fra.Organisasjonsnummer})" : "ukjent";
            var mal = flyttede.TryGetValue(t.Id, out var flyttetTil) && flyttetTil == p.TilAktorId ? t
                : tjenester.Values.FirstOrDefault(x => x.VirksomhetId == p.TilAktorId && x.Entitetsstatus == "gjeldende" && x.Tittel.StartsWith(Prefiks));
            var flyttTjeneste = false;
            if (mal is null)
            {
                var alle = iTjeneste.GetValueOrDefault(t.Id) ?? [];
                if (!t.Tittel.StartsWith(Prefiks) || alle.Any(x => !poster.Any(q => q.HandlingId == x && q.TilAktorId == p.TilAktorId)))
                {
                    hull.Add($"«{h.Navn}»: {til.Navn} har ingen plassholdertjeneste, og den gamle har handlinger som ikke skal flyttes. Ikke flyttet.");
                    continue;
                }
                flyttTjeneste = true;
                mal = t;
                flyttede[t.Id] = p.TilAktorId;
            }
            var nyKilde = p.Url is not null && kildeposter.TryGetValue(til.Organisasjonsnummer + "::" + p.Url, out var k) ? k : (Guid?)null;
            if (nyKilde is { } nk && opptatt.Any(o => o.K == nk && o.TjenesteId == mal.Id && o.Id != h.Id))
            {
                hull.Add($"«{h.Navn}»: kildeposten med riktig organisasjonsnummer har alt en handling i {til.Navn}s plassholder; kilden er ikke byttet.");
                nyKilde = null;
            }
            var byttKilde = nyKilde is not null && h.EksternKildeId != nyKilde;
            if (!flyttTjeneste && h.TjenesteId == mal.Id && !byttKilde) { uendret++; continue; }

            endringer.Add(new Endring(h.Id, h.Navn, fraNavn, $"{til.Navn} ({til.Organisasjonsnummer})", flyttTjeneste, byttKilde));
            if (byttKilde) kilder++;
            if (flyttTjeneste) tjFlyttet++;
            if (!skriv) continue;
            if (flyttTjeneste)
            {
                t.VirksomhetId = p.TilAktorId;
                t.Tittel = Prefiks + til.Navn;
                t.Versjon++; t.SistEndretAv = Endretav; t.SistEndretTidspunkt = naa;
                db.Proveniens.Add(Proveniensrad("tjeneste", t.Id, p, fraNavn, til));
            }
            h.TjenesteId = mal.Id;
            if (byttKilde) h.EksternKildeId = nyKilde;
            h.Versjon++; h.SistEndretAv = Endretav; h.SistEndretTidspunkt = naa;
            db.Proveniens.Add(Proveniensrad("handling", h.Id, p, fraNavn, til));
        }
        if (skriv) await db.SaveChangesAsync(ct);
        return new Rapport(skriv, poster.Count, endringer.Count, uendret, tjFlyttet, kilder, endringer, hull);

        ProveniensEntitet Proveniensrad(string type, Guid id, Post p, string fra, (string Navn, string? Orgnr) til) => new()
        {
            Id = Guid.NewGuid(), VirksomhetId = p.TilAktorId, EntitetType = type, EntitetId = id, EndretAv = Endretav, Dato = naa, Handling = "endret",
            KildeReferanserJson = JsonSerializer.Serialize(new
            {
                endring = $"flyttet fra {fra} til {til.Navn} ({til.Orgnr})",
                grunnlag = p.Grunnlag,
                fasit = "data/fasit/skjema/forarbeid/kommune_tjeneste/mangler-aktor.json",
            }),
        };
    }
}

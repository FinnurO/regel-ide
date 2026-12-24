using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én endring i rettingen av hale-parentesene.</summary>
/// <param name="Art"><c>begrep</c> | <c>forekomst</c> | <c>tagg</c>.</param>
/// <param name="Utfall"><c>rettet</c> | <c>slatt_sammen</c> (begrepet ble en dublett og er erstattet av <paramref name="SlattSammenMed"/>) |
/// <c>flyttet</c> (taggen eller forekomsten peker nå på det som ble igjen) | <c>duplikat_arkivert</c> (taggen fantes alt på det som ble igjen) |
/// <c>foreldet</c> (teksten i spennet er endret siden sveipet; ikke rørt) | <c>beholdt</c> (parentesen er en del av termen, eller den er ubalansert).</param>
public sealed record HaleparentesRad(string Art, Guid Id, string For, string Etter, IReadOnlyList<string> Fjernet, string Utfall, Guid? SlattSammenMed);

/// <summary>Tallene for rettingen. <paramref name="NyeKortformer"/> er alltid 0: modellen har ikke felt for alternativ term (se tjenesten).</summary>
public sealed record HaleparentesRapport(bool Skrevet, int BegreperRettet, int BegreperSlattSammen, int ForekomsterRettet, int TaggerRettet,
    int TaggerFlyttet, int TaggerDuplikatArkivert, int Foreldet, int Beholdt, int NyeKortformer, IReadOnlyList<HaleparentesRad> Rader);

/// <summary>
/// [Ny, begrepsregisteret 2026-12-24] Retter begrepene som M1-uttrekket laget med en hale-parentes i termen («rettsgebyr (R)»), etter at uttrekket
/// selv er rettet (<see cref="BegrepsoppdagelseSveipTjeneste.UtenHaleparentes"/>). Juristrunden fant feilen i 2 av 45 M1-begreper, og 131 av
/// 4 312 M1-termer i den delte basen sluttet med en parentes (data/fasit/begrepsregister-utkast/runde1-jurist.md).
/// <para>
/// <b>Hva som rettes</b>, med samme regel som uttrekket:
/// <list type="number">
/// <item><b>Forekomstene</b> (M1, status Venter): termen, originalen og tegn-intervallet, så <c>GodkjennAsync</c> og taggingen finner ordet i
/// teksten. En forekomst der teksten i spennet ikke lenger er originalen, er foreldet og røres ikke.</item>
/// <item><b>Begrepene</b> (oppdagelseskilde <c>forekomst:M1</c>, maskinelt foreslått, gjeldende): termen. Id-en beholdes. Parentesene skrives i
/// begrunnelsen og proveniensen, fordi <see cref="BegrepEntitet"/> ikke har noe felt for alternativ term (skos:altLabel), og
/// <see cref="BegrepEntitet.Navneformgrunn"/> «kortform» bare gjelder navneformer for en aktør. Et begrep et menneske har vurdert, røres ikke.</item>
/// <item><b>Taggene</b> på disse begrepene (definisjon og bruk): spennet krympes til termen. Id og kilde beholdes.</item>
/// </list>
/// </para>
/// <para>
/// <b>Dublett</b> betyr et annet gjeldende faktabegrep hos samme eier, med samme term og definert i samme rettskilde. Det er samme regel som
/// taggingen bruker for å knytte en forekomst til registeret (<see cref="TaggingAlleLagTjeneste"/>, «samme term, definert i samme rettskilde»).
/// Samme term i en annen rettskilde er et eget begrep, fordi definisjonen gjelder bare i sin egen kilde (docs/39 §4); i den delte basen har 952
/// M1/M11-begreper samme eier og term som et annet i en annen kilde (målt 2026-12-24). En dublett slås sammen: det som fantes fra før, blir igjen,
/// taggene og forekomstene flyttes dit, og dubletten får entitetsstatus <c>erstattet</c>. Id-en til det som ble igjen, står i begrunnelsen
/// og proveniensen (<see cref="BegrepEntitet.ErstatterId"/> brukes ikke: den peker fra en ny versjon til den den erstatter). Finnes taggen alt på det som blir igjen (samme spenn), arkiveres den flyttede.
/// </para>
/// <para>Tørrkjøring er standard. Rettingen er idempotent: en ny kjøring finner ingen hale-parentes å ta bort.</para>
/// </summary>
public sealed class BegrepHaleparentesRettingTjeneste(RegelIdeDbContext db)
{
    public const string Retting = "m1-haleparentes";
    private const string M1Kilde = TaggingAlleLagTjeneste.ForekomstKildePrefiks + "M1";

    /// <param name="rettskildeIder">Bare forekomstene og begrepene fra disse rettskildene (tester). NULL = alle.</param>
    public async Task<HaleparentesRapport> RettAsync(bool skriv, string bruker, CancellationToken ct = default,
        IReadOnlyCollection<Guid>? rettskildeIder = null)
    {
        db.ChangeTracker.Clear();
        var rader = new List<HaleparentesRad>();
        var naa = DateTimeOffset.UtcNow;
        var dato = naa.ToString("yyyy-MM-dd");
        string Json(object o) => JsonSerializer.Serialize(o);

        // ---------- Forekomstene ----------
        var forekomster = await db.Begrepsforekomster
            .Where(f => f.MonsterId == "M1" && f.Status == "Venter" && f.BegrepOriginal.EndsWith(")")
                        && (rettskildeIder == null || rettskildeIder.Contains(f.RettskildeId))).ToListAsync(ct);
        var nodenokler = forekomster.Select(f => f.RettskildeId).Distinct().ToList();
        var nodetekster = (await db.RettskildeNoder.AsNoTracking()
                .Where(n => nodenokler.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende" && n.Tekst != null)
                .Select(n => new { n.RettskildeId, n.Eid, n.Tekst }).ToListAsync(ct))
            .GroupBy(n => (n.RettskildeId, n.Eid)).ToDictionary(g => g.Key, g => g.First().Tekst!);
        var forekomsterRettet = 0;
        var foreldet = 0;
        var beholdt = 0;
        foreach (var f in forekomster)
        {
            var (s, l, fjernet) = BegrepsoppdagelseSveipTjeneste.M1TermSpenn(f.BegrepOriginal);
            if (fjernet.Count == 0)
            {
                beholdt++;
                rader.Add(new("forekomst", f.Id, f.BegrepOriginal, f.BegrepOriginal, [], "beholdt", null));
                continue;
            }
            var ny = f.BegrepOriginal.Substring(s, l);
            if (!nodetekster.TryGetValue((f.RettskildeId, f.NodeEid), out var tekst) || f.StartOffset < 0 || f.EndOffset > tekst.Length
                || f.EndOffset <= f.StartOffset || tekst[f.StartOffset..f.EndOffset] != f.BegrepOriginal)
            {
                foreldet++;
                rader.Add(new("forekomst", f.Id, f.BegrepOriginal, ny, fjernet, "foreldet", null));
                continue;
            }
            rader.Add(new("forekomst", f.Id, f.BegrepOriginal, ny, fjernet, "rettet", null));
            db.Proveniens.Add(Proveniens("begrepsforekomst", f.Id, null, bruker,
                Json(new { retting = Retting, original_for = f.BegrepOriginal, original_etter = ny, start_for = f.StartOffset, slutt_for = f.EndOffset, fjernet })));
            f.StartOffset += s;
            f.EndOffset = f.StartOffset + l;
            f.BegrepOriginal = ny;
            f.Begrep = ny.ToLowerInvariant();
            forekomsterRettet++;
        }

        // ---------- Begrepene ----------
        var begreper = await db.Begreper
            .Where(b => b.OppdagelsesKilde == M1Kilde && b.Godkjenning == Strukturkanter.MaskineltForeslatt && b.Entitetsstatus == "gjeldende"
                        && b.Term.EndsWith(")") && (rettskildeIder == null || (b.LovkildeId != null && rettskildeIder.Contains(b.LovkildeId.Value))))
            .OrderBy(b => b.OpprettetTidspunkt).ThenBy(b => b.Id).ToListAsync(ct);
        var eiere = begreper.Where(b => b.VirksomhetId != null).Select(b => b.VirksomhetId!.Value).Distinct().ToList();
        var kandidater = await db.Begreper.AsNoTracking()
            .Where(b => b.VirksomhetId != null && eiere.Contains(b.VirksomhetId.Value) && b.Begrepskategori == null && b.Entitetsstatus == "gjeldende"
                        && b.LovkildeId != null && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist))
            .Select(b => new { b.Id, b.VirksomhetId, b.LovkildeId, b.Term }).ToListAsync(ct);
        var rettes = begreper.Select(b => b.Id).ToHashSet();
        // Det som blir igjen per (eier, kilde, term): begreper som ikke rettes, og de rettede i rekkefølge (det eldste blir igjen).
        var gjenstar = kandidater.Where(k => !rettes.Contains(k.Id))
            .GroupBy(k => Nokkel(k.VirksomhetId, k.LovkildeId, k.Term))
            .ToDictionary(g => g.Key, g => (Id: g.OrderBy(x => x.Id).First().Id, Term: g.OrderBy(x => x.Id).First().Term));
        var sammenslatt = new Dictionary<Guid, Guid>();
        var rettedeBegreper = new HashSet<Guid>();
        foreach (var b in begreper)
        {
            var (lengde, fjernet) = BegrepsoppdagelseSveipTjeneste.UtenHaleparentes(b.Term);
            if (fjernet.Count == 0)
            {
                beholdt++;
                rader.Add(new("begrep", b.Id, b.Term, b.Term, [], "beholdt", null));
                continue;
            }
            var ny = TaggingRegler.RensTerm(b.Term[..lengde]);
            var parenteser = string.Join(", ", fjernet.Select(p => $"({p})"));
            if (b.LovkildeId is not null && gjenstar.TryGetValue(Nokkel(b.VirksomhetId, b.LovkildeId, ny), out var igjen))
            {
                rader.Add(new("begrep", b.Id, b.Term, igjen.Term, fjernet, "slatt_sammen", igjen.Id));
                db.Proveniens.Add(Proveniens("begrep", b.Id, b.VirksomhetId, bruker,
                    Json(new { retting = Retting, term_for = b.Term, term_etter = ny, fjernet, slatt_sammen_med = igjen.Id }), "erstattet"));
                b.Entitetsstatus = "erstattet";
                b.Begrunnelse = $"{b.Begrunnelse} [Slått sammen {dato}: termen «{b.Term}» uten hale-parentesen {parenteser} er «{ny}», som alt "
                                + $"fantes hos samme eier i samme rettskilde (begrep {igjen.Id}). Taggene og forekomstene er flyttet dit.]".Trim();
                b.SistEndretAv = bruker;
                b.SistEndretTidspunkt = naa;
                sammenslatt[b.Id] = igjen.Id;
                continue;
            }
            rader.Add(new("begrep", b.Id, b.Term, ny, fjernet, "rettet", null));
            db.Proveniens.Add(Proveniens("begrep", b.Id, b.VirksomhetId, bruker,
                Json(new { retting = Retting, term_for = b.Term, term_etter = ny, fjernet })));
            b.Begrunnelse = $"{b.Begrunnelse} [Termen rettet {dato}: hale-parentesen {parenteser} er tatt ut av termen «{b.Term}». Den er en kortform, "
                            + "et symbol eller en annen betegnelse, og modellen har ikke noe felt for alternativ term.]".Trim();
            b.Term = ny;
            b.SistEndretAv = bruker;
            b.SistEndretTidspunkt = naa;
            rettedeBegreper.Add(b.Id);
            if (b.LovkildeId is not null) gjenstar[Nokkel(b.VirksomhetId, b.LovkildeId, ny)] = (b.Id, ny);
        }

        // Forekomstene som pekte på en dublett, peker nå på det som ble igjen.
        if (sammenslatt.Count > 0)
        {
            var dublettIder = sammenslatt.Keys.ToList();
            foreach (var f in await db.Begrepsforekomster.Where(f => f.BegrepId != null && dublettIder.Contains(f.BegrepId.Value)).ToListAsync(ct))
            {
                var til = sammenslatt[f.BegrepId!.Value];
                rader.Add(new("forekomst", f.Id, f.BegrepId.Value.ToString(), til.ToString(), [], "flyttet", til));
                db.Proveniens.Add(Proveniens("begrepsforekomst", f.Id, null, bruker,
                    Json(new { retting = Retting, begrep_for = f.BegrepId, begrep_etter = til })));
                f.BegrepId = til;
            }
        }

        // ---------- Taggene ----------
        var berorte = rettedeBegreper.Concat(sammenslatt.Keys).ToList();
        var mal = sammenslatt.Values.Distinct().ToList();
        var alleRef = berorte.Concat(mal).ToList();
        // Alle tagger på begrepene, også de arkiverte: den unike nøkkelen (eier, kilde, node, spenn, kind, ref) gjelder dem også.
        var tagger = await db.TekstTagger.Where(t => t.RefId != null && alleRef.Contains(t.RefId.Value)).ToListAsync(ct);
        var nokler = tagger.Select(Taggnokkel).ToHashSet();
        var taggkilder = tagger.Where(t => berorte.Contains(t.RefId!.Value)).Select(t => t.RettskildeId).Distinct().ToList();
        var taggtekster = (await db.RettskildeNoder.AsNoTracking()
                .Where(n => taggkilder.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende" && n.Tekst != null)
                .Select(n => new { n.RettskildeId, n.Eid, n.Tekst }).ToListAsync(ct))
            .GroupBy(n => (n.RettskildeId, n.Eid)).ToDictionary(g => g.Key, g => g.First().Tekst!);
        var taggerRettet = 0;
        var taggerFlyttet = 0;
        var taggerArkivert = 0;
        foreach (var t in tagger.Where(t => t.Entitetsstatus == "gjeldende" && berorte.Contains(t.RefId!.Value))
                     .OrderBy(t => t.OpprettetTidspunkt).ThenBy(t => t.Id))
        {
            var gammelNokkel = Taggnokkel(t);
            var refEtter = sammenslatt.TryGetValue(t.RefId!.Value, out var m) ? m : t.RefId.Value;
            var (s, l, fjernet) = BegrepsoppdagelseSveipTjeneste.M1TermSpenn(t.QuoteExact);
            var start = t.StartOffset;
            var slutt = t.EndOffset;
            string? tekst = null;
            if (fjernet.Count > 0)
            {
                if (!taggtekster.TryGetValue((t.RettskildeId, t.NodeEid), out tekst) || t.StartOffset < 0 || t.EndOffset > tekst.Length
                    || t.EndOffset <= t.StartOffset || tekst[t.StartOffset..t.EndOffset] != t.QuoteExact)
                {
                    // Teksten er endret siden taggingen. Spennet røres ikke; peker taggen på en dublett, flyttes den likevel under.
                    foreldet++;
                    rader.Add(new("tagg", t.Id, t.QuoteExact, t.QuoteExact, fjernet, "foreldet", null));
                    fjernet = [];
                }
                else
                {
                    start = t.StartOffset + s;
                    slutt = start + l;
                }
            }
            if (fjernet.Count == 0 && refEtter == t.RefId) continue;
            var nyNokkel = (t.VirksomhetId, t.RettskildeId, t.NodeEid, start, slutt, t.Kind, (Guid?)refEtter);
            if (nyNokkel != gammelNokkel && nokler.Contains(nyNokkel))
            {
                // Samme tagg finnes alt (på det som ble igjen, eller med det krympede spennet): denne arkiveres med spennet urørt.
                rader.Add(new("tagg", t.Id, t.QuoteExact, tekst is null ? t.QuoteExact : tekst[start..slutt], fjernet, "duplikat_arkivert",
                    refEtter == t.RefId ? null : refEtter));
                db.Proveniens.Add(Proveniens("tekst_tagg", t.Id, t.VirksomhetId, bruker,
                    Json(new { retting = Retting, duplikat_av_spenn = new[] { start, slutt }, ref_etter = refEtter }), "arkivert"));
                t.Entitetsstatus = "arkivert";
                taggerArkivert++;
                continue;
            }
            var quoteFor = t.QuoteExact;
            if (fjernet.Count > 0 && tekst is not null)
            {
                t.StartOffset = start;
                t.EndOffset = slutt;
                t.QuoteExact = tekst[start..slutt];
                t.QuotePrefix = tekst[Math.Max(0, start - TaggingAlleLagTjeneste.Kontekstlengde)..start];
                t.QuoteSuffix = tekst[slutt..Math.Min(tekst.Length, slutt + TaggingAlleLagTjeneste.Kontekstlengde)];
                taggerRettet++;
            }
            var refFor = t.RefId;
            if (refEtter != t.RefId)
            {
                t.RefId = refEtter;
                taggerFlyttet++;
            }
            nokler.Remove(gammelNokkel);
            nokler.Add(nyNokkel);
            rader.Add(new("tagg", t.Id, quoteFor, t.QuoteExact, fjernet, refFor == refEtter ? "rettet" : "flyttet", refFor == refEtter ? null : refEtter));
            db.Proveniens.Add(Proveniens("tekst_tagg", t.Id, t.VirksomhetId, bruker,
                Json(new { retting = Retting, quote_for = quoteFor, quote_etter = t.QuoteExact, ref_for = refFor, ref_etter = refEtter, fjernet })));
        }

        if (skriv) await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        return new HaleparentesRapport(skriv, rettedeBegreper.Count, sammenslatt.Count, forekomsterRettet, taggerRettet, taggerFlyttet,
            taggerArkivert, foreldet, beholdt, 0, rader);
    }

    private static string Nokkel(Guid? eier, Guid? kilde, string term) => $"{eier}|{kilde}|{term.Trim().ToLowerInvariant()}";

    private static (Guid, Guid, string, int, int, string, Guid?) Taggnokkel(TekstTaggEntitet t) =>
        (t.VirksomhetId, t.RettskildeId, t.NodeEid, t.StartOffset, t.EndOffset, t.Kind, t.RefId);

    private static ProveniensEntitet Proveniens(string type, Guid id, Guid? eier, string bruker, string json, string handling = "endret")
    {
        var p = ProveniensHjelper.NyRad(type, id, eier, handling, bruker);
        p.KildeReferanserJson = json;
        return p;
    }
}

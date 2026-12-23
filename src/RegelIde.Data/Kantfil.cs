using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, sameloven kap. 3, 2026-12-23] Resultatet av én kjøring av <see cref="KantfilImportTjeneste"/>.</summary>
/// <param name="Nye">Kanter og klasser som ble (eller ved tørrkjøring ville blitt) skrevet.</param>
/// <param name="Finnes">Kanter og klasser som alt fantes: fra en tidligere kjøring av samme fil, eller identiske fra en annen kilde.</param>
/// <param name="IkkeGjort">Kanter som ikke skrives fordi raden fra fila er endret siden forrige kjøring, eller fordi et menneske har avvist den.</param>
public sealed record KantfilRapport(bool Skrevet, string Fil, IReadOnlyDictionary<string, int> Tall, IReadOnlyList<string> Nye,
    IReadOnlyList<string> Finnes, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, sameloven kap. 3, 2026-12-23] Importerer en kantfil (<c>data/fasit/strukturmodell/&lt;id&gt;/kanter.json</c>, formatet i README-en der):
/// strukturkanter med hjemmel på leddnivå, et ordrett sitat som må stå i hjemmelnoden, og noder som er begrep, aktør eller en ny klasse med
/// definisjon fra loven. Kantene skrives med statusen fila oppgir (maskinelt eller manuelt foreslått) og oppdagelseskilden
/// <c>fasit:&lt;id&gt;:&lt;kant-id&gt;</c>, som presisjonsregisteret slår opp på.
/// <para>
/// Tørrkjøring er standard: alt gjøres i en transaksjon som rulles tilbake. Idempotent: en kant fra en tidligere kjøring (samme
/// oppdagelseskilde) skrives ikke på nytt, og er raden endret i fila, rapporteres den i stedet for å gi en ny kant. Avviste kanter foreslås
/// ikke på nytt. Finnes ikke en node, hjemmel eller et sitat nøyaktig, skrives ingenting (CLAUDE.md §8). Ingen nettverkskall, og
/// kjøres bare når den kalles.
/// </para>
/// </summary>
public sealed class KantfilImportTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    public const string Filnavn = "kanter.json";

    /// <summary>Filen for kantfil-id-en <paramref name="fil"/> i fasitmappen, eller null når id-en ikke er et gyldig mappenavn.</summary>
    public static string? Sti(string mappe, string fil) =>
        System.Text.RegularExpressions.Regex.IsMatch(fil, "^[a-z0-9][a-z0-9-]*$") ? Path.Combine(mappe, fil, Filnavn) : null;

    public async Task<KantfilRapport> KjorAsync(string sti, bool skriv, string bruker, CancellationToken ct = default)
    {
        using var dok = JsonDocument.Parse(await File.ReadAllTextAsync(sti, ct));
        return await KjorAsync(dok.RootElement, skriv, bruker, ct);
    }

    public async Task<KantfilRapport> KjorAsync(JsonElement fil, bool skriv, string bruker, CancellationToken ct = default)
    {
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            var rapport = await GjorAsync(fil, bruker, ct) with { Skrevet = skriv };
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

    private sealed record Hjemmel(Guid RettskildeId, string Eid, string Tekst);

    private async Task<KantfilRapport> GjorAsync(JsonElement fil, string bruker, CancellationToken ct)
    {
        var filId = Tekst(fil, "id") ?? throw new InvalidOperationException("Kantfila mangler id.");
        if (Sti("", filId) is null) throw new InvalidOperationException($"Kantfil-id «{filId}» er ikke et gyldig mappenavn.");
        var prefiks = $"fasit:{filId}:";
        var status = Tekst(fil, "status") ?? Strukturkanter.MaskineltForeslatt;
        if (status != Strukturkanter.MaskineltForeslatt && status != Strukturkanter.ManueltForeslatt)
        {
            throw new InvalidOperationException($"Status «{status}»: en kantfil gir bare forslag (maskinelt_foreslatt eller manuelt_foreslatt).");
        }
        var nye = new List<string>();
        var finnes = new List<string>();
        var ikkeGjort = new List<string>();
        var tall = new Dictionary<string, int> { ["klasser_nye"] = 0, ["klasser_finnes"] = 0, ["kanter_nye"] = 0, ["kanter_finnes"] = 0, ["kanter_ikke_gjort"] = 0 };

        // ---- Rettskildene: alias → gjeldende rettskilde med ELI-en ----
        var rettskilder = new Dictionary<string, (Guid Id, string Eli)>();
        foreach (var r in fil.GetProperty("rettskilder").EnumerateObject())
        {
            var eli = r.Value.GetString()!;
            var treff = await db.Rettskilder.Where(x => x.Eli == eli && x.Entitetsstatus == "gjeldende").Select(x => x.Id).ToListAsync(ct);
            if (treff.Count != 1) throw new InvalidOperationException($"Rettskilden {r.Name} ({eli}): {treff.Count} gjeldende treff, ikke ett. Ingenting skrives.");
            rettskilder[r.Name] = (treff[0], eli);
        }

        async Task<Hjemmel> HjemmelAsync(string h)
        {
            var del = h.Split(':', 2);
            if (del.Length != 2 || !rettskilder.TryGetValue(del[0], out var rk)) throw new InvalidOperationException($"Hjemmel «{h}»: ukjent rettskildealias.");
            // eId-en er lagret med full ELI for de fleste kilder, men relativt for noen (vedlegg). Begge formene prøves; nøyaktig én må finnes.
            var full = $"{rk.Eli}/{del[1]}";
            var noder = await db.RettskildeNoder.Where(n => n.RettskildeId == rk.Id && n.Entitetsstatus == "gjeldende" && (n.Eid == full || n.Eid == del[1]))
                .Select(n => new { n.Eid, n.Tekst }).ToListAsync(ct);
            if (noder.Count != 1) throw new InvalidOperationException($"Hjemmel «{h}»: {noder.Count} gjeldende noder, ikke én. Ingenting skrives.");
            return new Hjemmel(rk.Id, noder[0].Eid!, noder[0].Tekst ?? "");
        }

        // ---- Nodene ----
        var noder = new Dictionary<string, Kantnode>();
        foreach (var n in fil.GetProperty("noder").EnumerateObject())
        {
            var v = n.Value;
            if (v.TryGetProperty("ny_klasse", out var nk))
            {
                noder[n.Name] = Kantnode.Begrep(await KlasseAsync(n.Name, nk, prefiks, status, bruker, HjemmelAsync, nye, finnes, tall, ct));
            }
            else if (Tekst(v, "begrep") is { } begrepId)
            {
                var id = Guid.Parse(begrepId);
                var term = Tekst(v, "term");
                var b = await db.Begreper.Where(x => x.Id == id && x.Entitetsstatus == "gjeldende").Select(x => x.Term).FirstOrDefaultAsync(ct);
                if (b is null || !string.Equals(b, term, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Noden {n.Name}: begrepet {id} med termen «{term}» finnes ikke som gjeldende (fant «{b}»). Ingenting skrives.");
                }
                noder[n.Name] = Kantnode.Begrep(id);
            }
            else if (Tekst(v, "orgnr") is { } orgnr)
            {
                var treff = await db.Virksomheter.Where(x => x.Organisasjonsnummer == orgnr).Select(x => x.Id).ToListAsync(ct);
                if (treff.Count != 1) throw new InvalidOperationException($"Noden {n.Name}: {treff.Count} aktører med orgnr {orgnr}, ikke én. Ingenting skrives.");
                noder[n.Name] = Kantnode.Virksomhet(treff[0]);
            }
            else if (Tekst(v, "virksomhet") is { } virksomhetId)
            {
                var id = Guid.Parse(virksomhetId);
                var navn = await db.Virksomheter.Where(x => x.Id == id).Select(x => x.Navn).FirstOrDefaultAsync(ct);
                if (navn is null || !string.Equals(navn, Tekst(v, "navn"), StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Noden {n.Name}: aktøren {id} «{Tekst(v, "navn")}» finnes ikke (fant «{navn}»). Ingenting skrives.");
                }
                noder[n.Name] = Kantnode.Virksomhet(id);
            }
            else throw new InvalidOperationException($"Noden {n.Name} er verken begrep, aktør eller ny klasse.");
        }

        Kantnode? Node(JsonElement k, string felt) => Tekst(k, felt) is { } alias
            ? noder.TryGetValue(alias, out var node) ? node : throw new InvalidOperationException($"Ukjent node «{alias}».")
            : null;

        // ---- Kantene ----
        foreach (var k in fil.GetProperty("kanter").EnumerateArray())
        {
            var kid = Tekst(k, "id") ?? throw new InvalidOperationException("En kant mangler id.");
            var kilde = prefiks + kid;
            var hjemmel = await HjemmelAsync(Tekst(k, "hjemmel") ?? throw new InvalidOperationException($"{kid}: mangler hjemmel."));
            var sitat = Tekst(k, "sitat") ?? throw new InvalidOperationException($"{kid}: mangler sitat.");
            if (!hjemmel.Tekst.Contains(sitat, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"{kid}: sitatet «{sitat}» står ikke i {hjemmel.Eid}. Ingenting skrives.");
            }
            var ny = new NyStrukturkant(
                Tekst(k, "kategori")!, Tekst(k, "type")!, Node(k, "fra") ?? throw new InvalidOperationException($"{kid}: mangler fra."), Node(k, "til"),
                HjemmelRettskildeId: hjemmel.RettskildeId, HjemmelEid: hjemmel.Eid, AvgrensningTekst: Tekst(k, "avgrensning"),
                Objekt: Tekst(k, "objekt"), Polaritet: Tekst(k, "polaritet") ?? "positiv",
                GyldigFra: Tekst(k, "gyldig_fra") is { } gf ? DateOnly.Parse(gf) : null,
                GyldigTil: Tekst(k, "gyldig_til") is { } gt ? DateOnly.Parse(gt) : null,
                Kommentar: $"Fasitfil data/fasit/strukturmodell/{filId}/{Filnavn}, kant {kid}. Sitat: «{sitat}»."
                    + (Tekst(k, "kommentar") is { } km ? " " + km : ""),
                Status: status, OppdagelsesKilde: kilde,
                Normform: Tekst(k, "normform"), Delegeringsadgang: Tekst(k, "delegeringsadgang"), DelegeringSlutning: Tekst(k, "delegering_slutning"),
                Undertype: Tekst(k, "undertype"), Modalitet: Tekst(k, "modalitet"),
                Kunnskapsstatus: Tekst(k, "kunnskapsstatus"), Begrunnelse: Tekst(k, "begrunnelse"),
                Tolkningsargumenter: k.TryGetProperty("tolkningsargumenter", out var ta) ? ta.EnumerateArray().Select(x => x.GetString()!).ToList() : null,
                ObjektEli: Tekst(k, "objekt_eli"));

            // Idempotens per rad: en kant fra en tidligere kjøring av samme fil har samme oppdagelseskilde.
            var tidligere = await kanttjeneste.GjeldendeInklAvviste.Where(x => x.OppdagelsesKilde == kilde).ToListAsync(ct);
            if (tidligere.Count > 0)
            {
                var t = tidligere[0];
                if (t.Status == Strukturkanter.Avvist)
                {
                    ikkeGjort.Add($"{kid}: avvist av et menneske, foreslås ikke på nytt");
                    tall["kanter_ikke_gjort"]++;
                }
                else if (t.Kategori == ny.Kategori && t.Typekode == ny.Typekode && t.FraVirksomhetId == ny.Fra.VirksomhetId && t.FraBegrepId == ny.Fra.BegrepId
                         && t.TilVirksomhetId == ny.Til?.VirksomhetId && t.TilBegrepId == ny.Til?.BegrepId && t.HjemmelEid == ny.HjemmelEid
                         && t.Objekt == ny.Objekt && t.Modalitet == ny.Modalitet && t.AvgrensningTekst == ny.AvgrensningTekst)
                {
                    finnes.Add($"{kid}: uendret fra forrige kjøring");
                    tall["kanter_finnes"]++;
                }
                else
                {
                    ikkeGjort.Add($"{kid}: raden i fila er endret siden forrige kjøring; revider kanten {t.Id} i stedet (ingen ny kant)");
                    tall["kanter_ikke_gjort"]++;
                }
                continue;
            }
            StrukturkantOpprettet resultat;
            try { resultat = await kanttjeneste.OpprettAsync(ny, bruker, ct); }
            catch (ArgumentException ex) { throw new InvalidOperationException($"{kid}: {ex.Message} Ingenting skrives.", ex); }
            if (resultat.VarNy)
            {
                nye.Add($"{kid}: {ny.Kategori} {ny.Typekode} ({hjemmel.Eid})");
                tall["kanter_nye"]++;
            }
            else
            {
                finnes.Add($"{kid}: identisk kant finnes alt ({resultat.Kant.OppdagelsesKilde}, {resultat.Kant.Status})");
                tall["kanter_finnes"]++;
            }
        }
        await db.SaveChangesAsync(ct);
        return new KantfilRapport(false, filId, tall, nye, finnes, ikkeGjort);
    }

    private async Task<Guid> KlasseAsync(string alias, JsonElement nk, string prefiks, string status, string bruker, Func<string, Task<Hjemmel>> hjemmelAsync,
        List<string> nye, List<string> finnes, Dictionary<string, int> tall, CancellationToken ct)
    {
        var kilde = prefiks + alias;
        var term = Tekst(nk, "term") ?? throw new InvalidOperationException($"Den nye klassen {alias} mangler term.");
        var egen = await db.Begreper.Where(b => b.OppdagelsesKilde == kilde && b.Entitetsstatus == "gjeldende").Select(b => new { b.Id, b.Term }).ToListAsync(ct);
        if (egen.Count == 1)
        {
            finnes.Add($"klassen «{egen[0].Term}» fra forrige kjøring");
            tall["klasser_finnes"]++;
            return egen[0].Id;
        }
        // En annen gjeldende node med samme term gjør oppslag på term flertydig. Det gjettes ikke at det er samme klasse (CLAUDE.md §8).
        var lik = await db.Begreper.CountAsync(b => b.Entitetsstatus == "gjeldende" && b.Omradetype == null && b.Term.ToLower() == term.ToLower()
                                                    && Nodetyper.MedGruppefunksjon.Contains(b.Begrepskategori!), ct);
        if (lik > 0) throw new InvalidOperationException($"Klassen «{term}»: det finnes alt {lik} gjeldende nodebegrep med termen. Ingenting skrives.");
        var hjemmel = await hjemmelAsync(Tekst(nk, "hjemmel") ?? throw new InvalidOperationException($"Den nye klassen {alias} mangler hjemmel."));
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Term = term, Definisjon = Tekst(nk, "definisjon"), Begrepskategori = Nodetyper.Klasse,
            LovkildeId = hjemmel.RettskildeId, LovreferanseEid = hjemmel.Eid, Kunnskapsstatus = Strukturkanter.Tekstfunn,
            Begrunnelse = $"Gruppen loven peker på, med definisjonen fra hjemmelen. Kantfila data/fasit/strukturmodell/{prefiks.Split(':')[1]}/{Filnavn}, node {alias}.",
            Godkjenning = status, OppdagelsesKilde = kilde, Status = "publisert", OpprettetAv = bruker, OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        var p = ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "foreslatt", bruker);
        p.KildeReferanserJson = JsonSerializer.Serialize(new { kantfil = prefiks.TrimEnd(':'), hjemmel = hjemmel.Eid });
        db.Proveniens.Add(p);
        await db.SaveChangesAsync(ct);
        nye.Add($"klassen «{term}» ({hjemmel.Eid})");
        tall["klasser_nye"]++;
        return b.Id;
    }

    private static string? Tekst(JsonElement e, string felt) =>
        e.TryGetProperty(felt, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}

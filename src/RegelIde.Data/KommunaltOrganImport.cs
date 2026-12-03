using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Formatet i data/fasit/kommunal/*.json (se stavanger-klagenemnd.json).</summary>
public sealed record KommunaltOrganFil(
    [property: JsonPropertyName("kilder")] Dictionary<string, KommunaltOrganKilde> Kilder,
    [property: JsonPropertyName("organ")] KommunaltOrgan Organ,
    [property: JsonPropertyName("utsagn")] IReadOnlyList<KommunaltOrganUtsagn> Utsagn)
{
    public static KommunaltOrganFil Les(string sti) =>
        JsonSerializer.Deserialize<KommunaltOrganFil>(File.ReadAllText(sti)) ?? throw new InvalidOperationException($"{sti} er tom.");
}

public sealed record KommunaltOrganKilde(
    [property: JsonPropertyName("eier")] string? Eier, [property: JsonPropertyName("tittel")] string? Tittel,
    [property: JsonPropertyName("kildetype")] string? Kildetype, [property: JsonPropertyName("eli")] string? Eli);

public sealed record KommunaltOrgan(
    [property: JsonPropertyName("navn")] string Navn, [property: JsonPropertyName("aktortype")] string Aktortype,
    [property: JsonPropertyName("eier")] string Eier);

public sealed record KommunaltOrganUtsagn(
    [property: JsonPropertyName("id")] string Id, [property: JsonPropertyName("kategori")] string Kategori,
    [property: JsonPropertyName("type")] string Type, [property: JsonPropertyName("fra")] string Fra, [property: JsonPropertyName("til")] string? Til,
    [property: JsonPropertyName("kilde")] string Kilde, [property: JsonPropertyName("eid")] string Eid,
    [property: JsonPropertyName("kunnskapsstatus")] string? Kunnskapsstatus, [property: JsonPropertyName("begrunnelse")] string? Begrunnelse,
    [property: JsonPropertyName("tolkningsargumenter")] IReadOnlyList<string>? Tolkningsargumenter,
    [property: JsonPropertyName("objekt")] string? Objekt, [property: JsonPropertyName("avgrensning_tekst")] string? AvgrensningTekst,
    [property: JsonPropertyName("paragrafspenn")] IReadOnlyList<IReadOnlyList<string>>? Paragrafspenn,
    [property: JsonPropertyName("kommentar")] string? Kommentar);

public sealed record KommunaltOrganRapport(string Organ, bool Torrkjoring, string OrganUtfall, IReadOnlyList<(string Id, string Utfall)> Utsagn,
    IReadOnlyList<string> Hull);

/// <summary>
/// [Ny, barnehagedemoen PR 6, Johanns avgjørelse 2026-12-03] Oppretter et kommunalt organ (først: Stavanger kommunes særskilte klagenemnd)
/// og utsagnene om det fra et kommunalt reglement: opprettet av og organ i kommunen, innehar rollen «kommunens klageorgan», og har
/// klagekompetanse med unntakene som avgrensning.
/// <list type="bullet">
/// <item>Utsagnene skrives som <c>faglig_vurdert</c> med oppdagelseskilden <c>fasit:kommunal/&lt;fil&gt;:&lt;id&gt;</c>, aldri godkjent. Et menneske
/// godkjenner i forslagskøen. Organet er en virksomhet uten organisasjonsnummer; dets hjemmel er R-utsagnet (oppretter).</item>
/// <item>Idempotent: organet slås opp på navn, type organ og eierens R oppretter-utsagn; utsagnene på kanttjenestens egen identitet.</item>
/// <item>Finnes ikke en node (aktør, rolle eller hjemmel), blir utsagnet et hull i rapporten, ikke et gjettet valg. Rollen «kommunens
/// klageorgan» opprettes i aktørkøen; kjør importen på nytt etterpå.</item>
/// </list>
/// </summary>
public sealed class KommunaltOrganImport(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    public const string Mappe = "kommunal";

    public async Task<KommunaltOrganRapport> ImporterAsync(string filnavn, KommunaltOrganFil fil, bool torrkjoring, string brukernavn,
        CancellationToken ct = default)
    {
        var hull = new List<string>();
        var eier = await db.Virksomheter.Where(v => v.Organisasjonsnummer == fil.Organ.Eier).Select(v => (Guid?)v.Id).ToListAsync(ct);
        if (eier.Count != 1) return new(fil.Organ.Navn, torrkjoring, "ikke_importert", [], [$"Fant {eier.Count} virksomheter med orgnr {fil.Organ.Eier}."]);
        var eierId = eier[0]!.Value;

        // Organet: navn + type organ, og ikke en annen kommunes (eieren har R oppretter til det, eller det er nytt).
        var kandidater = await db.Virksomheter.Where(v => v.Navn == fil.Organ.Navn && v.Aktortype == fil.Organ.Aktortype && v.Organisasjonsnummer == null)
            .Select(v => v.Id).ToListAsync(ct);
        if (kandidater.Count > 1) return new(fil.Organ.Navn, torrkjoring, "flertydig", [], [$"{kandidater.Count} virksomheter heter «{fil.Organ.Navn}»."]);
        var organUtfall = kandidater.Count == 1 ? "fantes" : "opprettet";
        Guid organId;
        if (kandidater.Count == 1) organId = kandidater[0];
        else if (torrkjoring) organId = Guid.Empty;
        else
        {
            var v = new Virksomhet { Id = Guid.NewGuid(), Navn = fil.Organ.Navn, Aktortype = fil.Organ.Aktortype, OpprettetTidspunkt = DateTimeOffset.UtcNow };
            db.Virksomheter.Add(v);
            await db.SaveChangesAsync(ct);
            organId = v.Id;
        }

        var utfall = new List<(string, string)>();
        foreach (var u in fil.Utsagn)
        {
            var (hjemmelKilde, hjemmelEid, kildeFeil) = await HjemmelAsync(fil, u.Kilde, u.Eid, ct);
            if (kildeFeil is not null) { hull.Add($"{u.Id}: {kildeFeil}"); utfall.Add((u.Id, "hull")); continue; }
            var (fra, fraFeil) = await NodeAsync(u.Fra, organId, ct);
            var (til, tilFeil) = u.Til is null ? (null, null) : await NodeAsync(u.Til, organId, ct);
            if (fraFeil is not null || tilFeil is not null) { hull.Add($"{u.Id}: {fraFeil ?? tilFeil}"); utfall.Add((u.Id, "hull")); continue; }
            if (torrkjoring) { utfall.Add((u.Id, organUtfall == "opprettet" ? "opprettes" : "opprettes_eller_finnes")); continue; }
            var opprettet = await kanttjeneste.OpprettAsync(new NyStrukturkant(u.Kategori, u.Type, fra!, til,
                HjemmelRettskildeId: hjemmelKilde, HjemmelEid: hjemmelEid, Objekt: u.Objekt,
                Paragrafspenn: u.Paragrafspenn?.Select(p => new ParagrafspennPar(p[0], p.Count > 1 ? p[1] : null)).ToList(),
                AvgrensningTekst: u.AvgrensningTekst, Status: Strukturkanter.FagligVurdert, OppdagelsesKilde: $"fasit:{Mappe}/{filnavn}:{u.Id}",
                Kunnskapsstatus: u.Kunnskapsstatus, Begrunnelse: u.Begrunnelse, Tolkningsargumenter: u.Tolkningsargumenter,
                Kommentar: u.Kommentar), brukernavn, ct);
            utfall.Add((u.Id, opprettet.VarNy ? "opprettet" : "fantes"));
        }
        return new(fil.Organ.Navn, torrkjoring, organUtfall, utfall, hull);
    }

    /// <summary>Hjemmelen: en kommunal rettskilde (eier, tittel, kildetype; relativ eId) eller en Lovdata-kilde (ELI + eId).</summary>
    private async Task<(Guid? RettskildeId, string? Eid, string? Feil)> HjemmelAsync(KommunaltOrganFil fil, string kildeNokkel, string eid, CancellationToken ct)
    {
        if (!fil.Kilder.TryGetValue(kildeNokkel, out var k)) return (null, null, $"Ukjent kilde «{kildeNokkel}».");
        Guid? id;
        string fullEid;
        if (k.Eli is { } eli)
        {
            id = await db.Rettskilder.Where(r => r.Eli == eli && r.Entitetsstatus == "gjeldende").Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
            fullEid = $"{eli}/{eid}";
        }
        else
        {
            var eierId = await db.Virksomheter.Where(v => v.Organisasjonsnummer == k.Eier).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
            id = await db.Rettskilder.Where(r => r.VirksomhetId == eierId && r.Tittel == k.Tittel && r.Kildetype == k.Kildetype && r.Entitetsstatus == "gjeldende")
                .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
            fullEid = eid;
        }
        if (id is null) return (null, null, $"Rettskilden «{kildeNokkel}» finnes ikke (er reglementet importert?).");
        return await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == id && n.Eid == fullEid && n.Entitetsstatus == "gjeldende", ct)
            ? (id, fullEid, null) : (null, null, $"Noden {fullEid} finnes ikke i «{kildeNokkel}».");
    }

    /// <summary><c>organ</c>, <c>virksomhet:&lt;orgnr&gt;</c>, <c>rolle:&lt;term&gt;</c> eller <c>klasse:&lt;term&gt;</c> (term uten store/små bokstaver).</summary>
    private async Task<(Kantnode? Node, string? Feil)> NodeAsync(string referanse, Guid organId, CancellationToken ct)
    {
        if (referanse == "organ") return organId == Guid.Empty ? (null, "Organet er ikke opprettet (tørrkjøring).") : (Kantnode.Virksomhet(organId), null);
        var deler = referanse.Split(':', 2);
        if (deler.Length != 2) return (null, $"Ugyldig nodereferanse «{referanse}».");
        if (deler[0] == "organnavn")
        {
            // Et organ uten organisasjonsnummer (for eksempel «Stavanger bystyre»), slått opp på navn og type organ.
            var o = await db.Virksomheter.Where(x => x.Navn == deler[1] && x.Aktortype == "organ").Select(x => x.Id).ToListAsync(ct);
            return o.Count == 1 ? (Kantnode.Virksomhet(o[0]), null)
                : (null, o.Count == 0 ? $"Organet «{deler[1]}» finnes ikke. Det opprettes i aktørkøen; kjør importen på nytt etterpå." : $"«{deler[1]}» er flertydig.");
        }
        if (deler[0] == "virksomhet")
        {
            var v = await db.Virksomheter.Where(x => x.Organisasjonsnummer == deler[1]).Select(x => x.Id).ToListAsync(ct);
            return v.Count == 1 ? (Kantnode.Virksomhet(v[0]), null) : (null, $"Fant {v.Count} virksomheter med orgnr {deler[1]}.");
        }
        var term = deler[1].ToLower();
        var b = await db.Begreper.Where(x => x.Begrepskategori == deler[0] && x.Term.ToLower() == term && x.Entitetsstatus == "gjeldende")
            .Select(x => x.Id).ToListAsync(ct);
        return b.Count switch
        {
            1 => (Kantnode.Begrep(b[0]), null),
            0 => (null, $"Aktøren «{deler[1]}» ({deler[0]}) finnes ikke. Den opprettes i aktørkøen; kjør importen på nytt etterpå."),
            _ => (null, $"«{deler[1]}» ({deler[0]}) er flertydig."),
        };
    }
}

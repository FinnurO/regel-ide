using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data;

/// <summary>Sidefila ved et kommunalt reglement i data/kilder/raw-kommunal (se stavanger-delegeringsreglement.json).</summary>
public sealed record KommunaltReglementKilde(
    [property: JsonPropertyName("fil")] string Fil,
    [property: JsonPropertyName("tittel")] string Tittel,
    [property: JsonPropertyName("eierOrganisasjonsnummer")] string EierOrganisasjonsnummer,
    [property: JsonPropertyName("kildetype")] string Kildetype,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("vedtattAv")] string VedtattAv,
    [property: JsonPropertyName("vedtaksdato")] DateOnly Vedtaksdato,
    [property: JsonPropertyName("revidert")] IReadOnlyList<DateOnly> Revidert,
    [property: JsonPropertyName("hentet")] DateOnly Hentet,
    [property: JsonPropertyName("hjemmel")] KommunaltReglementHjemmel? Hjemmel,
    [property: JsonPropertyName("lisens")] string? Lisens)
{
    public static KommunaltReglementKilde Les(string sti) =>
        JsonSerializer.Deserialize<KommunaltReglementKilde>(File.ReadAllText(sti)) ?? throw new InvalidOperationException($"{sti} er tom.");

    /// <summary>Kortnavnet i AKN-URI-en: filnavnet uten kommunenavnet og endelsen («delegeringsreglement»).</summary>
    public string Kortnavn => Path.GetFileNameWithoutExtension(Fil).Split('-', 2) is [_, var rest] ? rest : Path.GetFileNameWithoutExtension(Fil);
}

public sealed record KommunaltReglementHjemmel([property: JsonPropertyName("eli")] string Eli, [property: JsonPropertyName("eid")] string Eid);

public sealed record KommunaltReglementRapport(
    string Tittel, bool Torrkjoring, string Utfall, Guid? RettskildeId, int Noder, int Paragrafer, int Ledd, int Punkter, bool HjemmelKoblet,
    IReadOnlyList<string> Uplassert, IReadOnlyList<string> Merknader);

/// <summary>
/// [Ny, barnehagedemoen PR 6, Johanns avgjørelse 2026-12-03] Importerer et kommunalt reglement (HTML fra kommunens nettside) som en
/// virksomhetseid rettskilde av typen <c>Reglement</c>, med nodene fra <see cref="KommunaltReglementParser"/> (paragraf, ledd, punkt), ekte
/// AKN og rå-HTML som kildedokument (<see cref="RettskildeEntitet.Innhold"/>). Samme mønster som Bergens kommunale dokumenter (docs/15):
/// <see cref="RettskildeEntitet.VirksomhetId"/> er eieren, <c>Eli</c> er tom (dokumentet er ikke kunngjort i Lovdata), og eId-ene er relative
/// («§4-9/ledd-a/punkt-i»).
/// <list type="bullet">
/// <item>Idempotent på (eier, tittel, kildetype). Samme innhold igjen: «uendret». Endret innhold: avvist med melding, fordi versjonering av
/// kommunale reglementer ikke er bygget (ingen stille overskriving).</item>
/// <item><c>NormativVirkning</c> og <c>FunksjonellRolle</c> settes ikke: de er juristfelt (docs/15 §3.3) og skal ikke utledes.</item>
/// <item>Hjemmelen (kommuneloven § 5-3) kobles bare når noden finnes i korpuset.</item>
/// </list>
/// </summary>
public sealed class KommunaltReglementImport(RegelIdeDbContext db)
{
    public const string Kildesystem = "kommune";

    public async Task<KommunaltReglementRapport> ImporterAsync(KommunaltReglementKilde kilde, string html, bool torrkjoring, string brukernavn,
        CancellationToken ct = default)
    {
        var merknader = new List<string>();
        var eier = await db.Virksomheter.Where(v => v.Organisasjonsnummer == kilde.EierOrganisasjonsnummer).Select(v => (Guid?)v.Id).ToListAsync(ct);
        if (eier.Count != 1)
        {
            return new(kilde.Tittel, torrkjoring, "ikke_importert", null, 0, 0, 0, 0, false, [],
                [$"Fant {eier.Count} virksomheter med organisasjonsnummer {kilde.EierOrganisasjonsnummer}."]);
        }
        var eierId = eier[0]!.Value;

        var meta = new KommunaltReglementMetadata(kilde.Tittel, kilde.EierOrganisasjonsnummer, kilde.VedtattAv, kilde.Vedtaksdato, kilde.Kortnavn);
        var (konvertert, uplassert) = KommunaltReglementParser.Konverter(html, meta);
        var noder = konvertert.Noder;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(html))).ToLowerInvariant();
        int Antall(NodeType t) => noder.Count(n => n.NodeType == t);

        var eksisterende = await db.Rettskilder.FirstOrDefaultAsync(r => r.VirksomhetId == eierId && r.Tittel == kilde.Tittel
            && r.Kildetype == kilde.Kildetype && r.Entitetsstatus == "gjeldende", ct);
        if (eksisterende is not null)
        {
            var utfall = eksisterende.InnholdsHash == hash ? "uendret" : "endret_ikke_importert";
            if (utfall != "uendret") merknader.Add("Innholdet er endret siden forrige import. Versjonering av kommunale reglementer er ikke bygget, så ingenting er skrevet.");
            return new(kilde.Tittel, torrkjoring, utfall, eksisterende.Id, noder.Count, Antall(NodeType.Paragraf), Antall(NodeType.Ledd),
                Antall(NodeType.Punkt), false, uplassert, merknader);
        }

        // Hjemmelen i kommuneloven (bare når noden finnes).
        Guid? hjemmelKilde = null;
        string? hjemmelEid = null;
        if (kilde.Hjemmel is { } h)
        {
            hjemmelKilde = await db.Rettskilder.Where(r => r.Eli == h.Eli && r.Entitetsstatus == "gjeldende").Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
            hjemmelEid = $"{h.Eli}/{h.Eid}";
            if (hjemmelKilde is null || !await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == hjemmelKilde && n.Eid == hjemmelEid, ct))
            {
                merknader.Add($"Hjemmelen {h.Eli} {h.Eid} finnes ikke i korpuset og er ikke koblet.");
                hjemmelKilde = null;
            }
        }
        if (torrkjoring)
        {
            return new(kilde.Tittel, true, "opprettet", null, noder.Count, Antall(NodeType.Paragraf), Antall(NodeType.Ledd), Antall(NodeType.Punkt),
                hjemmelKilde is not null, uplassert, merknader);
        }

        var rettskilde = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = eierId, Doctype = "act", Kildetype = kilde.Kildetype, Importrolle = "primaer", Tittel = kilde.Tittel,
            Kortnavn = kilde.Tittel, AknXml = konvertert.AknXml, Status = "Gjeldende", Url = kilde.Url, VedtattAv = kilde.VedtattAv,
            Vedtaksdato = kilde.Vedtaksdato, Revisjonsnr = kilde.Revidert.Count > 0 ? $"revidert {kilde.Revidert[^1]:yyyy-MM-dd}" : null,
            Hentet = new DateTimeOffset(kilde.Hentet.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            Innhold = Encoding.UTF8.GetBytes(html), InnholdsHash = hash, HjemmelEid = hjemmelKilde is null ? null : hjemmelEid,
            AnnetOmDokumentet = kilde.Lisens, OpprettetAv = brukernavn, OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Rettskilder.Add(rettskilde);
        var idVed = noder.ToDictionary(n => n.Eid, _ => Guid.NewGuid());
        foreach (var n in noder)
        {
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = idVed[n.Eid], RettskildeId = rettskilde.Id, Eid = n.Eid, Kildesystem = Kildesystem, KildeId = n.KildeId,
                ParentNodeId = n.ParentEid is null ? null : idVed[n.ParentEid], NodeType = n.NodeType.TilDbVerdi(), Nummer = n.Nummer,
                Overskrift = n.Overskrift, Tekst = n.Tekst, TekstHash = n.TekstHash, Sorteringsrekkefolge = n.SorteringsRekkefolge,
            });
        }
        if (hjemmelKilde is not null)
        {
            db.RettskildeHjemler.Add(new RettskildeHjemmelEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = rettskilde.Id, HjemmelRettskildeId = hjemmelKilde.Value, HjemmelEid = hjemmelEid!, Sorteringsrekkefolge = 0,
            });
        }
        db.Proveniens.Add(ProveniensHjelper.NyRad("rettskilde", rettskilde.Id, eierId, "importert (kommunalt reglement)", brukernavn));
        await db.SaveChangesAsync(ct);
        return new(kilde.Tittel, false, "opprettet", rettskilde.Id, noder.Count, Antall(NodeType.Paragraf), Antall(NodeType.Ledd), Antall(NodeType.Punkt),
            hjemmelKilde is not null, uplassert, merknader);
    }
}

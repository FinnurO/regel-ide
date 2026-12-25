using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using RegelIde.Kildekonvertering;

namespace RegelIde.Data;

/// <summary>
/// Sidefila ved et statlig dokument i data/kilder/raw-statlig (se kld-rundskriv-T-3-12.json). Alt er lest av dokumentet eller av siden det ble
/// hentet fra, ikke utledet. Beskrivelsen av feltene står i data/kilder/raw-statlig/README.md.
/// </summary>
public sealed record StatligDokumentKilde(
    [property: JsonPropertyName("fil")] string Fil,
    [property: JsonPropertyName("identifikator")] string Identifikator,
    [property: JsonPropertyName("tittel")] string Tittel,
    [property: JsonPropertyName("dokumentnummer")] string? Dokumentnummer,
    [property: JsonPropertyName("kildetype")] string Kildetype,
    [property: JsonPropertyName("eierOrganisasjonsnummer")] string EierOrganisasjonsnummer,
    [property: JsonPropertyName("vedtattAv")] string VedtattAv,
    [property: JsonPropertyName("vedtaksdato")] DateOnly Vedtaksdato,
    [property: JsonPropertyName("revidert")] IReadOnlyList<DateOnly> Revidert,
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("hentet")] DateOnly Hentet,
    [property: JsonPropertyName("kildeangivelse")] string Kildeangivelse)
{
    public static StatligDokumentKilde Les(string sti) =>
        JsonSerializer.Deserialize<StatligDokumentKilde>(File.ReadAllText(sti)) ?? throw new InvalidOperationException($"{sti} er tom.");
}

public sealed record StatligDokumentRapport(
    string Tittel, string Identifikator, bool Torrkjoring, string Utfall, Guid? RettskildeId, int Noder, IReadOnlyList<string> Eider,
    IReadOnlyList<string> Merknader);

/// <summary>
/// [Ny, korpushull-runden 2026-12-25, docs/42 §9] Importerer et statlig dokument som ikke er kunngjort i Lovdata (først: Klima- og
/// miljødepartementets rundskriv T-3/12, delegeringen til statsforvalteren etter forurensningsloven § 81) fra tekstlaget i dokumentets PDF.
/// <para>
/// Gjenbruker importveien for hentede tekstdokumenter: <see cref="HandbokTekstParser"/> deler teksten etter dokumentets egen nummerering
/// («1. GENERELT …» blir <c>kap1</c>, «2.2 Avfallssaker» blir <c>kap2/pkt2.2</c>), og <see cref="HandbokImportTjeneste"/> skriver rettskilden og
/// nodene. Sidefila og mappa følger mønsteret fra <see cref="KommunaltReglementImport"/> (data/kilder/raw-kommunal).
/// </para>
/// <list type="bullet">
/// <item><b>Identifikator i <c>eli</c>-feltet.</b> Dokumentet har ingen ELI. Den stabile adressen der utstederen publiserer det (for regjeringen.no
/// dokumentsiden med <c>id</c>-nummeret), står derfor i <see cref="RettskildeEntitet.Eli"/>, slik at en master kan peke på en node i det
/// (<c>kilder</c> i fasitfila, <see cref="KommunemasterTjeneste.MastereAsync"/>). Nodenes eId er relative (<c>kap2/pkt2.2</c>).</item>
/// <item><b>Eieren er utstederen</b> (organisasjonsnummeret i sidefila), samme modell som det kommunale reglementet. Finnes ikke nøyaktig én
/// virksomhet med nummeret, importeres ingenting.</item>
/// <item><b>Merket som ikke kunngjort tekst.</b> <see cref="RettskildeEntitet.AnnetOmDokumentet"/> får kildeangivelsen fra sidefila, som sier hvem som
/// har publisert teksten og at det ikke er kunngjøringsteksten i Norsk Lovtidend. <see cref="RettskildeEntitet.Kildeform"/> står tom: den gjelder
/// bare Lovdata-uttrekkene.</item>
/// <item><b>Idempotent på identifikatoren.</b> Samme tekst igjen: «uendret». Endret tekst: «endret_ikke_importert» med melding (versjonering av
/// disse dokumentene er ikke bygget; ingen stille overskriving).</item>
/// <item><c>NormativVirkning</c> og <c>FunksjonellRolle</c> settes ikke: de er juristfelt (docs/15 §3.3).</item>
/// </list>
/// </summary>
public sealed class StatligDokumentImport(RegelIdeDbContext db)
{
    public async Task<StatligDokumentRapport> ImporterAsync(StatligDokumentKilde kilde, string tekst, bool torrkjoring, string brukernavn,
        CancellationToken ct = default)
    {
        var merknader = new List<string>();
        // Linjeskiftene normaliseres, så hashen er den samme om fila er sjekket ut med CRLF (core.autocrlf på Windows) eller LF.
        tekst = tekst.Replace("\r\n", "\n");
        var parset = HandbokTekstParser.Parse(tekst);
        var eider = parset.Noder.Select(n => n.Eid).ToList();
        var innhold = Encoding.UTF8.GetBytes(tekst);
        var hash = Convert.ToHexString(SHA256.HashData(innhold)).ToLowerInvariant();

        var eier = await db.Virksomheter.Where(v => v.Organisasjonsnummer == kilde.EierOrganisasjonsnummer).Select(v => v.Id).ToListAsync(ct);
        if (eier.Count != 1)
        {
            return new(kilde.Tittel, kilde.Identifikator, torrkjoring, "ikke_importert", null, eider.Count, eider,
                [$"Fant {eier.Count} virksomheter med organisasjonsnummer {kilde.EierOrganisasjonsnummer}. Ingenting er importert."]);
        }
        if (parset.Noder.Count == 0)
        {
            return new(kilde.Tittel, kilde.Identifikator, torrkjoring, "ikke_importert", null, 0, eider,
                ["Teksten ga ingen noder. Ingenting er importert."]);
        }

        var eksisterende = await db.Rettskilder.FirstOrDefaultAsync(r => r.Eli == kilde.Identifikator && r.Entitetsstatus == "gjeldende", ct);
        if (eksisterende is not null)
        {
            var utfall = eksisterende.InnholdsHash == hash ? "uendret" : "endret_ikke_importert";
            if (utfall != "uendret") merknader.Add("Teksten er endret siden forrige import. Versjonering er ikke bygget, så ingenting er skrevet.");
            return new(kilde.Tittel, kilde.Identifikator, torrkjoring, utfall, eksisterende.Id, eider.Count, eider, merknader);
        }
        if (torrkjoring)
        {
            return new(kilde.Tittel, kilde.Identifikator, true, "opprettet", null, eider.Count, eider, merknader);
        }

        var resultat = await new HandbokImportTjeneste(db).ImporterAsync(
            parset, kilde.Tittel, eier[0], kilde.Kildetype, doctype: "doc", opprettetAv: brukernavn, url: kilde.Url,
            interntDokNr: kilde.Dokumentnummer,
            revisjonsnr: kilde.Revidert.Count > 0 ? $"revidert {kilde.Revidert[^1]:yyyy-MM-dd}" : null,
            vedtattAv: kilde.VedtattAv, vedtaksdato: kilde.Vedtaksdato,
            hentet: new DateTimeOffset(kilde.Hentet.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            eli: kilde.Identifikator, annetOmDokumentet: kilde.Kildeangivelse, innhold: innhold, ct: ct);
        if (resultat.AntallNoderMedUlostForelder > 0)
        {
            merknader.Add($"{resultat.AntallNoderMedUlostForelder} noder fikk ingen forelder.");
        }
        return new(kilde.Tittel, kilde.Identifikator, false, "opprettet", resultat.RettskildeId, resultat.AntallNoder, eider, merknader);
    }
}

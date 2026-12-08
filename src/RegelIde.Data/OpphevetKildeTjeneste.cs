using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én kilde i rapporten. <c>Utfall</c>: <c>kildefeil_ny</c> (skrevet, eller ville blitt skrevet i en tørrkjøring) | <c>kildefeil_finnes</c> |
/// <c>avvist_av_menneske</c> (en kildefeil av samme type er avvist; R8 overstyres som i #429 PR 4) | <c>ikke_bevist</c> (ingen hel oppheving i korpus;
/// ingenting skrives, legges fram som funn til vurdering) | <c>ikke_funnet</c> | <c>flere_versjoner</c> | <c>sf_eller_nl</c> (Lovdata vedlikeholder
/// statusen, R8 holder dem utenfor).</summary>
public sealed record OpphevetKildeRad(
    string DokumentId, Guid? RettskildeId, string? Tittel, string Utfall, string? OpphevetAv, string? Eid, string? Sitat, Guid? KildefeilId, string Merknad);

public sealed record OpphevetKildeRapport(bool Skrevet, int Nye, IReadOnlyList<OpphevetKildeRad> Kilder);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08, oppfølger 3 etter docs/37] <b>R8 for oppgitte kilder.</b> Kontrollerer om hver kilde er opphevet i sin
/// helhet av en annen gjeldende primærkilde i korpus, med samme lesing som R8 i #429 og hjemmelsstatusen i #472
/// (<see cref="Opphevingskontroll.OpphevetAvAnnenKildeAsync"/>: kilden står i den opphevendes «Endrer»-felt, og teksten sier det, også med formelen i
/// noden over). Med bevis går kilden til kildefeilkøen som R8 (type <see cref="UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde"/>), med den
/// opphevende bestemmelsen og sitatet i beskrivelsen.
/// <para>
/// Bakgrunn: juristrunden for docs/37 fant to delegeringsvedtak etter oreigningslova (kgl.res. 21. mars 2003 nr. 348 og 27. juni 2003 nr. 794) som står som
/// gjeldende i korpuset, men er opphevet av oreigningsforskrifta § 10 andre ledd fra 1. juni 2026. R8 hadde ikke sett dem, av to grunner: R8 kjøres bare
/// på kilder med et funn i maskinregelen for utgåtte aktører, og formelen i noden over var passiv nynorsk («blir … oppheva:»), som ingen regel leste
/// (rettet i <see cref="UtgattAktorRegler.Opphevingsformel"/>).
/// </para>
/// <para>
/// <b>Aldri gjett (CLAUDE.md §8).</b> Uten en hel oppheving i korpus skrives ingenting; kilden står som <c>ikke_bevist</c> og legges fram som funn til
/// vurdering. Idempotent: finnes det alt en kildefeil av typen for kilden (fra hvilken som helst mekanisme), lages ingen ny. En kildefeil et menneske har
/// avvist, overstyrer beviset. Tørrkjøring er standard.
/// </para>
/// </summary>
public sealed class OpphevetKildeTjeneste(RegelIdeDbContext db)
{
    public const string Mekanisme = "monster:r8-oppgitte-kilder";

    public async Task<OpphevetKildeRapport> KjorAsync(IReadOnlyList<string> dokumentIder, bool skriv, string bruker, CancellationToken ct = default)
    {
        var rader = new List<OpphevetKildeRad>();
        var nye = 0;
        foreach (var dok in dokumentIder.Select(d => d.Trim()).Where(d => d.Length > 0).Distinct(StringComparer.Ordinal))
        {
            var kilder = await db.Rettskilder.AsNoTracking()
                .Where(r => r.DokumentId == dok && r.Entitetsstatus == "gjeldende" && r.Importrolle == "primaer")
                .Select(r => new { r.Id, r.Eli, r.Tittel }).ToListAsync(ct);
            if (kilder.Count != 1)
            {
                rader.Add(new(dok, null, null, kilder.Count == 0 ? "ikke_funnet" : "flere_versjoner", null, null, null, null,
                    kilder.Count == 0 ? "Ingen gjeldende primærkilde med dokument-id-en." : $"{kilder.Count} gjeldende versjoner. Ingen valgt."));
                continue;
            }
            var k = kilder[0];
            if (dok.StartsWith("SF/", StringComparison.Ordinal) || dok.StartsWith("NL/", StringComparison.Ordinal))
            {
                rader.Add(new(dok, k.Id, k.Tittel, "sf_eller_nl", null, null, null, null,
                    "Sentrale forskrifter og lover holdes utenfor R8: Lovdata vedlikeholder statusen for dem."));
                continue;
            }
            var funnet = k.Eli is null ? [] : await Opphevingskontroll.OpphevetAvAnnenKildeAsync(db, [(k.Id, k.Eli)], ct);
            if (!funnet.TryGetValue(k.Id, out var o))
            {
                rader.Add(new(dok, k.Id, k.Tittel, "ikke_bevist", null, null, null, null,
                    "Ingen hel oppheving i en annen gjeldende primærkilde i korpus (kilden i «Endrer» og teksten som sier det). Ingenting skrevet; "
                    + "legges fram som funn til vurdering (CLAUDE.md §8)."));
                continue;
            }
            var eksisterende = await db.Kildefeil.AsNoTracking()
                .Where(x => x.RettskildeId == k.Id && x.Type == UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde)
                .OrderBy(x => x.Status == KildefeilTjeneste.Avvist ? 0 : 1).ThenBy(x => x.OpprettetTidspunkt).FirstOrDefaultAsync(ct);
            if (eksisterende is not null)
            {
                var avvist = eksisterende.Status == KildefeilTjeneste.Avvist;
                rader.Add(new(dok, k.Id, k.Tittel, avvist ? "avvist_av_menneske" : "kildefeil_finnes", o.Etikett, o.Eid, o.Sitat, eksisterende.Id,
                    avvist ? $"Et menneske har avvist kildefeilen ({eksisterende.StatusEndretAv}). Beviset overstyres, og ingenting skrives."
                           : $"Kildefeilen finnes alt (mekanisme {eksisterende.FunnetAvMekanisme}, status {eksisterende.Status})."));
                continue;
            }
            Guid? id = null;
            if (skriv)
            {
                var kf = await new KildefeilTjeneste(db).OpprettEllerFinnAsync(k.Id, null, UtgattAktorFunnregel.KildefeiltypeOpphevetAvAnnenKilde,
                    Beskrivelse(k.Tittel, dok, o), Mekanisme, bruker, ct);
                id = kf.Id;
                nye++;
            }
            rader.Add(new(dok, k.Id, k.Tittel, "kildefeil_ny", o.Etikett, o.Eid, o.Sitat, id,
                skriv ? "Sendt til kildefeilkøen." : "Tørrkjøring: ville blitt sendt til kildefeilkøen."));
        }
        return new OpphevetKildeRapport(skriv, nye, rader);
    }

    /// <summary>Samme form som R8 i #429: hvem som opphever, og sitatet ordrett.</summary>
    public static string Beskrivelse(string tittel, string dokumentId, Oppheving o) =>
        $"«{tittel}» ({UtgattAktorFunnregel.Dokumentreferanse(dokumentId) ?? dokumentId}) står som gjeldende, men {o.Etikett} opphever den: "
        + $"«{Opphevingskontroll.Kort(o.Sitat)}». Lovdata-statusen er ikke vedlikeholdt for denne kilden (R8 for oppgitte kilder, docs/37 §9).";
}

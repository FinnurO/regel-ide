using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Ett steg i sjekklista: hvor mange som gjenstår (null = appen kan ikke telle det), lenken og hva steget gjelder.</summary>
public sealed record BarnehagedemoSteg(int Nr, string Id, string Tittel, int? Gjenstar, string? Lenke, string Forklaring, IReadOnlyList<string> Detaljer);

public sealed record BarnehagedemoSjekkliste(bool Ferdig, IReadOnlyList<BarnehagedemoSteg> Steg);

/// <summary>
/// [Ny, barnehagedemoen PR 7, Johanns avgjørelse 2026-12-03] Sjekklista på «Til vurdering» for demoen 16. desember: de fem stegene prosjekteieren
/// gjør før demoen, i rekkefølge, med det som gjenstår regnet av dataene (ingen gjettet null, docs/09 §59):
/// <list type="number">
/// <item>Aktørene: rollen «kommunens klageorgan» og Utdanningsdirektoratet (970018131).</item>
/// <item>Tjenesteimporten kjøres på nytt (gjøres av koordinatoren, ikke i appen): tjenester som mangler fra fasiten, og premisser som står som hull.</item>
/// <item>Utsagnene tjenestene bygger på (premissene) som ikke er godkjent, med forslagskøen filtrert på hjemlene deres.</item>
/// <item>Tjenestene fra fasiten som ikke er godkjent eller avvist, på kjeden for demokommunen.</item>
/// <item>Skjemaforslagene for demokommunen som venter.</item>
/// </list>
/// Lova, fasitfila og demokommunen er faste for demoen (konstantene under).
/// </summary>
public sealed class BarnehagedemoTjeneste(RegelIdeDbContext db)
{
    public const string LovEli = "https://lovdata.no/eli/lov/2005/06/17/64/nor";
    public const string Fasitfil = "barnehageloven.json";
    public const int AntallTjenesterIFasiten = 16;
    public const string Demokommune = "964965226"; // Stavanger kommune
    public const string Klageorganrolle = "kommunens klageorgan";
    public const string Utdanningsdirektoratet = "970018131";
    public const string OpptaksforskriftEli = "https://lovdata.no/eli/forskrift/2005/12/16/1477/nor";

    public async Task<BarnehagedemoSjekkliste> HentAsync(CancellationToken ct = default)
    {
        var lov = await db.Rettskilder.Where(r => r.Eli == LovEli && r.Entitetsstatus == "gjeldende").Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
        var opptak = await db.Rettskilder.Where(r => r.Eli == OpptaksforskriftEli && r.Entitetsstatus == "gjeldende").Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
        var kommune = await db.Virksomheter.Where(v => v.Organisasjonsnummer == Demokommune).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);

        // 1. Aktørene.
        var rolleFinnes = await db.Begreper.AnyAsync(b => b.Begrepskategori == Nodetyper.Rolle && b.Term.ToLower() == Klageorganrolle && b.Entitetsstatus == "gjeldende", ct);
        var udirFinnes = await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == Utdanningsdirektoratet, ct);
        var manglerAktorer = new List<string>();
        if (!rolleFinnes) manglerAktorer.Add("Rollen «kommunens klageorgan» (opptaksforskriften § 8). Opprett den som rolle.");
        if (!udirFinnes) manglerAktorer.Add($"Utdanningsdirektoratet (orgnr. {Utdanningsdirektoratet}).");

        // 2. Tjenesteimporten: tjenester som mangler, og premisser som står som hull fordi en aktør manglet.
        var kilde = $"fasit:{TjenestefasitImport.Mappe}/{Fasitfil}:";
        var tjenester = await db.Tjenester.Where(t => t.OppdagelsesKilde != null && t.OppdagelsesKilde.StartsWith(kilde) && t.Entitetsstatus == "gjeldende")
            .ToListAsync(ct);
        var premissHull = tjenester.Sum(t => t.KjenteHull.Count(h => h.StartsWith("Premiss ") && h.Contains("finnes ikke")));
        var manglendeTjenester = Math.Max(0, AntallTjenesterIFasiten - tjenester.Count);

        // 3. Premissene som ikke er godkjent.
        var tjenesteIder = tjenester.Select(t => t.Id).ToList();
        var premisser = await db.TjenestePremisser.Where(p => tjenesteIder.Contains(p.TjenesteId))
            .Join(db.Strukturkanter, p => p.StrukturkantId, k => k.Id, (p, k) => new { k.Id, k.Status, k.HjemmelRettskildeId })
            .Distinct().ToListAsync(ct);
        var ventende = premisser.Where(p => p.Status != Strukturkanter.Godkjent && p.Status != Strukturkanter.Avvist).ToList();
        var hjemler = ventende.Where(p => p.HjemmelRettskildeId != null).Select(p => p.HjemmelRettskildeId!.Value).Distinct().ToList();

        // 4. Tjenestene som ikke er godkjent eller avvist.
        var tjenesterIgjen = tjenester.Count(t => t.Godkjenning is not ("godkjent" or "avvist"));

        // 5. Skjemaforslagene for demokommunen.
        var skjema = kommune is null ? (int?)null : await db.HandlingMasterforslag.Where(f => f.Status == "Venter")
            .Join(db.Handlinger, f => f.HandlingId, h => h.Id, (f, h) => h.TjenesteId)
            .Join(db.Tjenester.Where(t => t.VirksomhetId == kommune), id => id, t => t.Id, (id, t) => id).CountAsync(ct);

        var kjeden = lov is null ? null : kommune is null ? $"/kjeden/{lov}" : $"/kjeden/{lov}?virksomhet={kommune}";
        var steg = new List<BarnehagedemoSteg>
        {
            new(1, "aktorer", "Aktørene", manglerAktorer.Count,
                // Køen filtrert på rettskilden der aktøren som mangler, står: opptaksforskriften for rollen, ellers barnehageloven (Udir).
                (!rolleFinnes ? opptak : !udirFinnes ? lov : null) is { } filter ? $"/aktorko?rettskildeId={filter}" : "/aktorko",
                "Opprett rollen «kommunens klageorgan» og Utdanningsdirektoratet i aktørkøen. Uten dem står klageinstansen for opptak og "
                + "foreldrebetaling som hull, og Udirs tilsyn importeres ikke.", manglerAktorer),
            new(2, "import", "Tjenesteimporten kjøres på nytt", manglendeTjenester + premissHull, null,
                "Koordinatoren kjører importen (POST /api/fasit/tjenester/import) etter steg 1. Du trenger ikke gjøre noe her.",
                [.. manglendeTjenester > 0 ? new[] { $"{manglendeTjenester} av {AntallTjenesterIFasiten} tjenester er ikke importert." } : [],
                 .. premissHull > 0 ? new[] { $"{premissHull} premisser står som hull fordi en aktør manglet ved forrige import." } : []]),
            new(3, "utsagn", "Utsagnene tjenestene bygger på", ventende.Count,
                hjemler.Count == 0 ? "/ki-oppdagelse" : $"/ki-oppdagelse?hjemmel={string.Join(',', hjemler)}",
                "Godkjenn eller avvis utsagnene i forslagskøen. Lenken filtrerer på hjemlene deres.", []),
            new(4, "tjenester", "Tjenestene", tjenesterIgjen, kjeden,
                "Fold ut hver tjeneste på kjeden for demokommunen og trykk «Godkjenn tjenesten» eller «Avvis».", []),
            new(5, "skjema", "Skjemaforslaget for demokommunen", skjema, kjeden,
                "Skjemaforslagene står under «Lokale skjema» i tjenesten på kjeden. Godkjenn eller avvis.", []),
        };
        return new BarnehagedemoSjekkliste(steg.All(s => s.Gjenstar == 0), steg);
    }
}

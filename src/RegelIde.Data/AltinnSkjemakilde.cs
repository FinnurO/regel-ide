using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, oppdraget 2026-12-23, kilde 4] Kildespesifikk tilpasning av skjemaene før skjemakoblingen (<see cref="SkjemaAktorHjemmelTjeneste"/>)
/// kjører: hver kilde som trenger det, har sin egen klasse, og fellesløpet kaller bare denne fordeleren. Andre kilder går rett gjennom.
/// </summary>
public static class SkjemaKildetilpasning
{
    public static Task<List<SkjemaInn>> TilpassAsync(RegelIdeDbContext db, string kilde, List<SkjemaInn> skjema, string skjemamappe, List<string> hull,
        CancellationToken ct) => kilde switch
    {
        AltinnRessursHenter.Kildetype or "altinn_skjemaoversikt" => AltinnSkjemakilde.TilpassAsync(db, kilde, skjema, skjemamappe, hull, ct),
        _ => Task.FromResult(skjema),
    };
}

/// <summary>
/// [Ny, oppdraget 2026-12-23, kilde 4, docs/40 §10] Ressursregisteret og skjemaoversikten i Altinn i skjemakoblingen:
/// <list type="bullet">
/// <item><b>Eieren</b> kommer fra importplanen (forarbeidet). Er den en klasse (statsforvalteren, kommunene, fylkeskommunene,
/// politidistriktene, og statsforvalteren når Statsforvalterens fellestjenester eier ressursen), blir utgiveren klassen, ikke én aktør.
/// Ellers står eieren med navnet slik Altinn skriver det, så KI kan kjenne den igjen.</item>
/// <item><b>Teksten</b>: Altinns felt er flerspråklige (<c>title.nb</c>, <c>description.nb</c>) eller seksjoner (skjemaoversikten), som
/// fellesløpet ikke leser. Beskrivelsen hentes her, fra eierposten og så fra referansene (samme skjema i den andre Altinn-kilden).</item>
/// <item><b>Handlingene under en mastertjeneste</b> (eieren er en klasse) har ingen virksomhet; fellesløpet gir dem en tom utgiver, som
/// erstattes her.</item>
/// </list>
/// </summary>
public static class AltinnSkjemakilde
{
    private const int MaksBeskrivelse = 600;

    public static async Task<List<SkjemaInn>> TilpassAsync(RegelIdeDbContext db, string kilde, List<SkjemaInn> skjema, string skjemamappe,
        List<string> hull, CancellationToken ct)
    {
        var planSti = Path.Combine(skjemamappe, "import", "altinn", "importplan.json");
        if (!File.Exists(planSti))
        {
            hull.Add($"Importplanen {planSti} finnes ikke; eierne er ikke lest fra den.");
            return skjema;
        }
        var plan = AltinnImportplan.Les(planSti).Nye.Where(n => n.EierKildetype == kilde).ToDictionary(n => n.EierEksternId);
        var klasser = await AltinnHandlingImport.KlasserAsync(db, ct);
        var hIder = skjema.SelectMany(s => s.Utgivere.Select(u => u.HandlingId)).ToList();
        var refs = (await db.Set<HandlingKildereferanseEntitet>().AsNoTracking().Where(r => hIder.Contains(r.HandlingId))
                .Join(db.EksterneKilder.AsNoTracking(), r => r.EksternKildeId, k => k.Id, (r, k) => new { r.HandlingId, r.Kildetype, r.EksternId, k.RaaJson })
                .ToListAsync(ct))
            .ToLookup(r => r.HandlingId);
        var eierRaa = (await db.EksterneKilder.AsNoTracking().Where(k => k.Kildetype == kilde).Select(k => new { k.Id, k.RaaJson }).ToListAsync(ct))
            .ToDictionary(k => k.Id, k => k.RaaJson);

        var ut = new List<SkjemaInn>();
        int klasse = 0, utenPlan = 0;
        foreach (var s in skjema)
        {
            var besk = s.Beskrivelse ?? Beskrivelse(eierRaa.GetValueOrDefault(s.EksternKildeId))
                       ?? s.Utgivere.SelectMany(u => refs[u.HandlingId]).OrderBy(r => r.Kildetype, StringComparer.Ordinal)
                           .ThenBy(r => r.EksternId, StringComparer.Ordinal) // fast rekkefølge: beskrivelsen inngår i KI-nøkkelen
                           .Select(r => Beskrivelse(r.RaaJson)).FirstOrDefault(b => b is not null);
            if (!plan.TryGetValue(s.EksternId, out var p))
            {
                utenPlan++;
                ut.Add(s with { Beskrivelse = besk });
                continue;
            }
            IReadOnlyList<SkjemaUtgiver> utgivere;
            if (p.Eier.Type == "klasse" && p.Eier.Klasse is { } term && klasser.TryGetValue(term, out var kid))
            {
                klasse++;
                utgivere = s.Utgivere.Select(u => new SkjemaUtgiver(u.HandlingId, kid, term, null, Skjemakoblinger.UtfallKlasse)).ToList();
            }
            else utgivere = s.Utgivere.Select(u => u.VirksomhetId == Guid.Empty ? u : u with { Navn = p.Eier.Navn ?? u.Navn }).ToList();
            ut.Add(s with { Beskrivelse = besk, Url = s.Url ?? p.Url, Utgivere = utgivere });
        }
        hull.Add($"Kilde 4 (importplanen): {klasse} skjema har en klasse som eier" + (utenPlan > 0 ? $"; {utenPlan} handlinger står ikke i planen." : "."));
        return ut;
    }

    /// <summary>Beskrivelsen i en Altinn-post: <c>description</c> (eller <c>rightDescription</c>) på bokmål, nynorsk eller engelsk i
    /// ressursregisteret; seksjonen «Hvem skal bruke skjemaet?» (ellers den første) i skjemaoversikten. Null når det ikke finnes noen.</summary>
    public static string? Beskrivelse(string? raa)
    {
        if (string.IsNullOrWhiteSpace(raa)) return null;
        try
        {
            using var d = JsonDocument.Parse(raa);
            var rot = d.RootElement;
            if (rot.ValueKind != JsonValueKind.Object) return null;
            foreach (var felt in new[] { "description", "rightDescription" })
                if (rot.TryGetProperty(felt, out var v) && Flersprak(v) is { } t) return Kort(t);
            if (rot.TryGetProperty("seksjoner", out var sek) && sek.ValueKind == JsonValueKind.Array)
            {
                var liste = sek.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Object).ToList();
                var valgt = liste.FirstOrDefault(x => x.TryGetProperty("overskrift", out var o) && o.ValueKind == JsonValueKind.String
                                                      && o.GetString()!.StartsWith("Hvem skal bruke", StringComparison.OrdinalIgnoreCase));
                foreach (var x in valgt.ValueKind == JsonValueKind.Object ? liste.Prepend(valgt) : liste)
                    if (x.TryGetProperty("innhold", out var i) && i.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(i.GetString()))
                        return Kort(i.GetString()!);
            }
            return null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Tittelen i en Altinn-post (<c>title</c> på et av språkene, eller <c>tjeneste</c>). Null når den mangler.</summary>
    public static string? Tittel(string? raa)
    {
        if (string.IsNullOrWhiteSpace(raa)) return null;
        try
        {
            using var d = JsonDocument.Parse(raa);
            foreach (var felt in new[] { "title", "tjeneste" })
                if (d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty(felt, out var v) && Flersprak(v) is { } t) return t;
            return null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Et flerspråklig felt ({nb, nn, en}) eller en streng: bokmål foran nynorsk foran engelsk.</summary>
    public static string? Flersprak(JsonElement v)
    {
        if (v.ValueKind == JsonValueKind.String) return string.IsNullOrWhiteSpace(v.GetString()) ? null : v.GetString()!.Trim();
        if (v.ValueKind != JsonValueKind.Object) return null;
        foreach (var sprak in new[] { "nb", "nn", "en" })
            if (v.TryGetProperty(sprak, out var t) && t.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(t.GetString())) return t.GetString()!.Trim();
        return null;
    }

    private static string Kort(string s)
    {
        s = System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"\s+", " ");
        return s.Length <= MaksBeskrivelse ? s : s[..MaksBeskrivelse] + " …";
    }
}

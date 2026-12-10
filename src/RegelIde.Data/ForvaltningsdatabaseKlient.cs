using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegelIde.Data;

/// <summary>Et søketreff i Forvaltningsdatabasen. <paramref name="Eksakt"/> = navnet eller kortnavnet er lik søketeksten (uten skille på store og
/// små bokstaver). Søket i databasen er et delstrengsøk, også i tidligere navn, så et treff som ikke er eksakt, kan likevel være riktig enhet.</summary>
public sealed record FdbSoketreff(int Id, string Navn, string? Kortnavn, string? Etablert, string? Nedlagt, bool Aktiv, bool Eksakt, string Lenke);

/// <summary>En hendelse i endringshistorien, slik databasen har den. <paramref name="Dato"/> betyr ulike ting per kode (siste dag, virkningsdag
/// eller første dag med nytt navn) og er ikke regnet om. <paramref name="BekreftetDato"/> = false betyr at databasen selv ikke har bekreftet den.</summary>
public sealed record FdbHendelse(int? Id, int? Endringskode, string? Endringstype, string? Dato, bool? BekreftetDato, string? Navn, string? Kortnavn,
    string? Overordnet, IReadOnlyList<FdbRelasjon> Relasjoner, string? Dokumentasjon, IReadOnlyList<string> Stortingssaker);

public sealed record FdbRelasjon(int Id, string Navn);

/// <summary>En enhet med endringshistorie. Feltene er databasens; ingenting er tolket inn i vår modell.</summary>
public sealed record FdbEnhet(int Id, string Navn, string? Kortnavn, string? Tilknytningsform, string? Overordnet, string? Etablert, string? Etableringstype,
    string? Nedlagt, string? Nedleggelsestype, bool Aktiv, IReadOnlyList<long> Organisasjonsnumre, IReadOnlyList<FdbRelasjon> OpprettetFra,
    IReadOnlyList<FdbRelasjon> NedlagtTil, IReadOnlyList<FdbHendelse> Endringshistorie, string Lenke);

/// <summary>[Ny, 2026-12-08] En lov registrert på en enhet. <paramref name="Nummer"/> er lovens dato og nummer som tall (20010615059 = lov
/// 15. juni 2001 nr. 59); nummer 0 betyr en lov uten nummer.</summary>
public sealed record FdbLov(long Nummer, string Navn, string? Url)
{
    /// <summary>«lov/2001-06-15-59», eller «lov/1925-07-15» uten nummer. Null når tallet ikke har formen.</summary>
    public string? Nokkel
    {
        get
        {
            var s = Nummer.ToString(CultureInfo.InvariantCulture);
            if (s.Length < 9 || !int.TryParse(s[8..], out var n)) return null;
            return $"lov/{s[..4]}-{s[4..6]}-{s[6..8]}" + (n > 0 ? $"-{n}" : "");
        }
    }
}

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-08] Én rad i uttaket «Lag tabell» (<c>/api/v1/tabell</c>, siden
/// forvaltningsdatabasen.sikt.no/tabell): en enhet som er aktiv på datoen, med tilknytningsform, grunnenhet, organisasjonsnummer og
/// overordnet departement. Feltene er databasens; ingenting er tolket.</summary>
public sealed record FdbTabellrad(int Id, string Navn, string? Kortnavn, int? Tilknytningsform, string? Grunnenhet, int? DepartementId,
    string? Departement, string? Orgnr);

/// <summary>[Ny, 2026-12-08] Enhetens plass i hierarkiet: grunnenheten og den nærmeste overordnede enheten (<paramref name="OverordnetId"/>),
/// som kan være et departement, en etat eller en annen enhet.</summary>
public sealed record FdbGrunndata(int Id, string Navn, string? Kortnavn, int? Grunnenhet, int? Tilknytningsform, int? OverordnetId,
    string? Overordnet, bool Aktiv, IReadOnlyList<long> Organisasjonsnumre);

/// <summary>Svaret med kildeangivelsen og forbeholdet som alltid følger med.</summary>
public sealed record FdbSvar<T>(T Data, string Sitering, string Forbehold, DateTimeOffset Hentet, bool FraCache);

/// <summary>Databasen svarte ikke, eller svarte med en feil. Meldingen sier hva som skjedde; ingenting gjettes.</summary>
public sealed class FdbUtilgjengeligException(string melding) : Exception(melding);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-07] Oppslag i Forvaltningsdatabasen (Sikt) for modellerere og agenter (CLAUDE.md §24). Bare de åpne
/// endepunktene i API-et (søk, enhet, endringshistorie), uten token. Ingenting lagres i basen: svarene caches i prosessen i
/// <see cref="CacheVarighet"/>, og en feil caches aldri. Det går minst <see cref="Pause"/> mellom kallene til Sikt.
/// <para>
/// Databasen er aldri hjemmel. Hvert svar har siteringen i Sikts faste form («All bruk av data må siteres», forsiden) og forbeholdet.
/// </para>
/// <para>
/// [ENDRET 2026-12-08, lest i API-dokumentasjonen og på forsiden] Oppslag på enkeltenheter er åpne uten token; bare bulkuttrekkene
/// (<c>/api/v1/enheter/eval/enheterkomplett</c>, <c>endringsrader</c>, <c>enheteraar</c>) krever token, og vi trenger dem ikke (prosjekteierens
/// avgjørelse 2026-12-08). Sikt oppgir ingen lisens; det eneste vilkåret som står, er siteringen. Se docs/37 §1.
/// </para>
/// </summary>
public sealed class ForvaltningsdatabaseKlient(HttpClient http)
{
    public const string ApiBase = "https://forvaltningsdatabasen-api.sikt.no";
    public const string Nettsted = "https://forvaltningsdatabasen.sikt.no/";
    /// <summary>[Ny, 2026-12-08] Kildenavnet i <see cref="VirksomhetEksternReferanseEntitet.Kilde"/>.</summary>
    public const string KildeFdb = "forvaltningsdatabasen";
    public static TimeSpan CacheVarighet { get; set; } = TimeSpan.FromHours(24);
    public static TimeSpan Pause { get; set; } = TimeSpan.FromMilliseconds(300);

    public const string Forbehold = "Ekstern kilde utenfor korpus, aldri hjemmel (CLAUDE.md §24). Brukes til å verifisere aktørfunn, som ekstern "
        + "dokumentasjon og til å finne vedtaket i korpuset. En enhet i databasen er ikke nødvendigvis et rettslig organ (sekretariat, etatspost, "
        + "avdeling), og identiteten avgjøres av vedtaket. Datoene er ikke regnet om til vår konvensjon. All bruk skal siteres i Sikts faste form.";

    /// <summary>Sikts faste siteringsform (forsiden av forvaltningsdatabasen.sikt.no), med hentedatoen.</summary>
    public static string Sitering(DateTimeOffset hentet) =>
        "Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet "
        + hentet.UtcDateTime.ToString("d. MMMM yyyy", CultureInfo.GetCultureInfo("nb-NO")) + ", "
        + $"fra {Nettsted}";

    private static readonly ConcurrentDictionary<string, (DateTimeOffset Hentet, string Json)> Cache = new();
    private static readonly SemaphoreSlim Laas = new(1, 1);
    private static DateTimeOffset _sisteKall = DateTimeOffset.MinValue;

    /// <summary>For tester.</summary>
    public static void TomCache() => Cache.Clear();

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { NumberHandling = JsonNumberHandling.AllowReadingFromString };

    public async Task<FdbSvar<IReadOnlyList<FdbSoketreff>>> SokAsync(string navn, CancellationToken ct = default)
    {
        var (json, hentet, fraCache) = await HentAsync("/api/v1/enheter?q=" + Uri.EscapeDataString(navn.Trim()), ct);
        var rader = JsonSerializer.Deserialize<List<Soketreff>>(json, Json) ?? [];
        var s = navn.Trim();
        var treff = rader.Select(r => new FdbSoketreff(r.Id, r.Name ?? "", r.ShortName, r.Established, r.Dissolved, r.Active ?? r.Dissolved is null,
                string.Equals(r.Name?.Trim(), s, StringComparison.OrdinalIgnoreCase) || string.Equals(r.ShortName?.Trim(), s, StringComparison.OrdinalIgnoreCase),
                Lenke(r.Id)))
            .OrderByDescending(t => t.Eksakt).ToList();
        return new FdbSvar<IReadOnlyList<FdbSoketreff>>(treff, Sitering(hentet), Forbehold, hentet, fraCache);
    }

    /// <returns>Null når databasen ikke har enheten (404).</returns>
    public async Task<FdbSvar<FdbEnhet>?> EnhetAsync(int id, CancellationToken ct = default)
    {
        var e = await HentAsync($"/api/v1/enheter/{id}", ct, tillat404: true);
        if (e.Json is null) return null;
        var h = await HentAsync($"/api/v1/enheter/{id}/endringshistorie", ct, tillat404: true);
        var r = JsonSerializer.Deserialize<Enhetsrad>(e.Json, Json)!;
        var hist = h.Json is null ? [] : JsonSerializer.Deserialize<List<Hendelsesrad>>(h.Json, Json) ?? [];
        var enhet = new FdbEnhet(r.Id, r.Name ?? "", r.ShortName, r.AffiliationTypeName, r.ParentName, r.Established, r.EstablishmentType, r.Dissolved,
            r.DissolutionType, r.Active ?? r.Dissolved is null, r.OrganizationNumbers ?? [], Rel(r.CreationRelations), Rel(r.DissolutionRelations),
            hist.OrderBy(x => x.Tidspunkt, StringComparer.Ordinal).Select(x => new FdbHendelse(x.Id, x.Endringskode, x.EndringskodeNavn, x.Tidspunkt,
                x.BekreftetDato, x.LangtNavn, x.KortNavn, x.OverordnetNavn, Rel(x.Relasjoner), x.Dok, x.Stortingetsaksnummer?.Select(s => s.ToString()).ToList() ?? []))
                .ToList(),
            Lenke(r.Id));
        var hentet = e.Hentet < h.Hentet ? e.Hentet : h.Hentet;
        return new FdbSvar<FdbEnhet>(enhet, Sitering(hentet), Forbehold, hentet, e.FraCache && h.FraCache);
    }

    /// <summary>
    /// [Ny, prosjekteierens avgjørelse 2026-12-08] Alle enheter som er aktive på <paramref name="dato"/>, med tilknytningsformene og
    /// grunnenhetene i <paramref name="tilknytningsformer"/> og <paramref name="grunnenheter"/>. Det er det samme uttaket som siden «Lag tabell»
    /// (forvaltningsdatabasen.sikt.no/tabell) gir, og det er åpent uten token. Variablene er langt og kort navn, tilknytningsform, grunnenhet,
    /// organisasjonsnummer og overordnet departement (id og navn). Ett kall.
    /// </summary>
    public async Task<FdbSvar<IReadOnlyList<FdbTabellrad>>> TabellAsync(DateOnly dato, IEnumerable<int> tilknytningsformer, IEnumerable<string> grunnenheter,
        CancellationToken ct = default)
    {
        var q = $"/api/v1/tabell?y={dato.Year}&m={dato.Month}&d={dato.Day}&"
            + string.Join("&", tilknytningsformer.Select(t => $"t={t}")) + "&" + string.Join("&", grunnenheter.Select(g => $"g={Uri.EscapeDataString(g)}"))
            + "&v=1&v=2&v=3&v=4&v=41&v=7&v=8";
        var (json, hentet, fraCache) = await HentAsync(q, ct);
        var t = JsonSerializer.Deserialize<Tabellsvar>(json!, Json);
        static string? V(Dictionary<string, string?>? d, string k) => d is not null && d.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
        static int? I(string? v) => int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : null;
        var rader = (t?.Rader ?? []).Select(r => new FdbTabellrad(r.Idnum, V(r.Verdier, "1") ?? "", V(r.Verdier, "2"), I(V(r.Verdier, "3")), V(r.Verdier, "4"),
            I(V(r.Verdier, "7")), V(r.Verdier, "8"), V(r.Verdier, "41"))).ToList();
        return new FdbSvar<IReadOnlyList<FdbTabellrad>>(rader, Sitering(hentet), Forbehold, hentet, fraCache);
    }

    /// <summary>[Ny, 2026-12-08] Grunnenhet og nærmeste overordnede enhet for én enhet (bare <c>/api/v1/enheter/{id}</c>, uten endringshistorien).
    /// Null når databasen ikke har enheten.</summary>
    public async Task<FdbSvar<FdbGrunndata>?> GrunndataAsync(int id, CancellationToken ct = default)
    {
        var e = await HentAsync($"/api/v1/enheter/{id}", ct, tillat404: true);
        if (e.Json is null) return null;
        var r = JsonSerializer.Deserialize<Enhetsrad>(e.Json, Json)!;
        return new FdbSvar<FdbGrunndata>(new FdbGrunndata(r.Id, r.Name ?? "", r.ShortName, r.Grunnenhet, r.AffiliationType, r.ParentId, r.ParentName,
            r.Active ?? r.Dissolved is null, r.OrganizationNumbers ?? []), Sitering(e.Hentet), Forbehold, e.Hentet, e.FraCache);
    }

    public static string Lenke(int id) => $"{Nettsted}enheter/{id}";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-08, docs/37 oppfølger 1] Enheten i Forvaltningsdatabasen som organisasjonsnummeret er
    /// registrert på (<c>/api/v1/enheter/enhetsregisteret/organisasjon/{orgnr}</c>, feltet <c>forvaltningsidnum</c>). Null når databasen ikke har
    /// nummeret, eller ikke knytter det til en enhet. Flere enheter kan ha samme nummer; det avgjøres av den som kaller (CLAUDE.md §24).</summary>
    public async Task<FdbSvar<int?>> EnhetForOrgnrAsync(string orgnr, CancellationToken ct = default)
    {
        var (json, hentet, fraCache) = await HentAsync($"/api/v1/enheter/enhetsregisteret/organisasjon/{Uri.EscapeDataString(orgnr.Trim())}", ct, tillat404: true);
        int? id = null;
        if (!string.IsNullOrWhiteSpace(json))
        {
            using var d = JsonDocument.Parse(json);
            if (d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty("enhet", out var e) && e.ValueKind == JsonValueKind.Object
                && e.TryGetProperty("forvaltningsidnum", out var f) && f.TryGetInt32(out var n))
            {
                id = n;
            }
        }
        return new FdbSvar<int?>(id, Sitering(hentet), Forbehold, hentet, fraCache);
    }

    /// <summary>[Ny, 2026-12-08] Lovene registrert på enheten (<c>/api/v1/enheter/{id}/lovdata</c>, åpent, docs/37 §1): nummer, navn og lenke. Ingen
    /// paragraf, dato eller type. Tom liste ved 404. Lovlisten er aldri hjemmel, og den lagres ikke (docs/37 §6 punkt 4).</summary>
    public async Task<FdbSvar<IReadOnlyList<FdbLov>>> LoverAsync(int id, CancellationToken ct = default)
    {
        var (json, hentet, fraCache) = await HentAsync($"/api/v1/enheter/{id}/lovdata", ct, tillat404: true);
        var rader = string.IsNullOrWhiteSpace(json) ? [] : JsonSerializer.Deserialize<List<Lovrad>>(json, Json) ?? [];
        return new FdbSvar<IReadOnlyList<FdbLov>>(rader.Where(l => l.Nummer is not null).Select(l => new FdbLov(l.Nummer!.Value, l.Navn?.Trim() ?? "", l.Url)).ToList(),
            Sitering(hentet), Forbehold, hentet, fraCache);
    }

    private static List<FdbRelasjon> Rel(List<Relasjonsrad>? r) => r?.Select(x => new FdbRelasjon(x.Id, x.Name ?? "")).ToList() ?? [];

    private async Task<(string? Json, DateTimeOffset Hentet, bool FraCache)> HentAsync(string sti, CancellationToken ct, bool tillat404 = false)
    {
        if (Cache.TryGetValue(sti, out var c) && DateTimeOffset.UtcNow - c.Hentet < CacheVarighet) return (c.Json, c.Hentet, true);
        await Laas.WaitAsync(ct);
        try
        {
            if (Cache.TryGetValue(sti, out c) && DateTimeOffset.UtcNow - c.Hentet < CacheVarighet) return (c.Json, c.Hentet, true);
            var vent = Pause - (DateTimeOffset.UtcNow - _sisteKall);
            if (vent > TimeSpan.Zero) await Task.Delay(vent, ct);
            HttpResponseMessage svar;
            try
            {
                svar = await http.GetAsync(ApiBase + sti, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                throw new FdbUtilgjengeligException($"Forvaltningsdatabasen svarte ikke ({ex.Message}).");
            }
            finally
            {
                _sisteKall = DateTimeOffset.UtcNow;
            }
            using (svar)
            {
                if (svar.StatusCode == HttpStatusCode.NotFound && tillat404) return (null, DateTimeOffset.UtcNow, false);
                if (!svar.IsSuccessStatusCode) throw new FdbUtilgjengeligException($"Forvaltningsdatabasen svarte {(int)svar.StatusCode} på {sti}.");
                var json = await svar.Content.ReadAsStringAsync(ct);
                var na = DateTimeOffset.UtcNow;
                Cache[sti] = (na, json);
                return (json, na, false);
            }
        }
        finally
        {
            Laas.Release();
        }
    }

    // ---- Databasens JSON (bare feltene vi viser) ----
    private sealed record Lovrad(long? Nummer, string? Navn, string? Url);
    private sealed record Soketreff(int Id, string? Name, string? ShortName, string? Established, string? Dissolved, bool? Active);
    private sealed record Relasjonsrad(int Id, string? Name);
    private sealed record Enhetsrad(int Id, string? Name, string? ShortName, string? AffiliationTypeName, string? ParentName, string? Established,
        string? EstablishmentType, string? Dissolved, string? DissolutionType, bool? Active, List<long>? OrganizationNumbers,
        List<Relasjonsrad>? CreationRelations, List<Relasjonsrad>? DissolutionRelations, int? AffiliationType = null, int? Grunnenhet = null,
        int? ParentId = null);
    private sealed record Tabellsvar(string? Dato, int? Antall, List<Tabellrad>? Rader);
    private sealed record Tabellrad(int Idnum, Dictionary<string, string?>? Verdier);
    private sealed record Hendelsesrad(int? Id, int? Endringskode, string? EndringskodeNavn, string? Tidspunkt, bool? BekreftetDato, string? LangtNavn,
        string? KortNavn, string? OverordnetNavn, List<Relasjonsrad>? Relasjoner, string? Dok, List<JsonElement>? Stortingetsaksnummer);
}

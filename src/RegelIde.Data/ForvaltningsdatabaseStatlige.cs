using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én statlig virksomhet i utvalget: en nasjonal organisasjon, eller en etat med hovedkontoret slått sammen inn i seg.</summary>
public sealed record FdbVirksomhet(int Id, string Navn, string? Kortnavn, string Grunnenhet, int? Tilknytningsform, int? DepartementId,
    string? Departement, string? Orgnr, IReadOnlyList<FdbTabellrad> Hovedkontor)
{
    public IEnumerable<int> AlleIder => [Id, .. Hovedkontor.Select(h => h.Id)];
    public IReadOnlyList<string> AlleOrgnr => new[] { Orgnr }.Concat(Hovedkontor.Select(h => h.Orgnr)).OfType<string>().Distinct().ToList();
    public IReadOnlyList<string> AlleNavn => new[] { Navn, Kortnavn }.Concat(Hovedkontor.SelectMany(h => new[] { h.Navn, h.Kortnavn }))
        .OfType<string>().Where(n => n.Length > 0).Distinct().ToList();
}

/// <summary>En enhet som ikke er med, med regelen. <paramref name="TilProsjekteieren"/> = selskaper, stiftelser og finansieringsinstitusjoner, som
/// prosjekteieren avgjør (oppdraget 2026-12-08).</summary>
public sealed record FdbUtelatt(int Id, string Navn, string Regel, string Grunn, int? Tilknytningsform, string? Grunnenhet, string? Departement,
    bool TilProsjekteieren);

public sealed record FdbUtvalg(IReadOnlyList<FdbVirksomhet> Med, IReadOnlyList<FdbUtelatt> Utelatt);

/// <summary>En aktør i katalogen slik avstemmingen ser den. <paramref name="Navn"/> er registernavnet og navneformene (ikke utgåtte, generiske eller
/// avviste).</summary>
public sealed record FdbKatalogaktor(Guid Id, string Visningsnavn, string? Orgnr, bool Nedlagt, IReadOnlyList<string> Navn);

/// <summary>Utfallet for én virksomhet: a (finnes hos oss), b (mangler) eller c (tvetydig), med regelen og grunnen.</summary>
public sealed record FdbAvstemming(FdbVirksomhet Enhet, string Utfall, string Regel, Guid? AktorId, string? Aktor, string Grunn);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] Reglene for å gjøre aktørbildet komplett for aktive statlige virksomheter fra
/// Forvaltningsdatabasen (Sikt). Rene funksjoner: utvalget, avstemmingen mot katalogen og søket etter hjemmel i en tekst. Databasen er aldri
/// hjemmel (CLAUDE.md §24). Se docs/37 §9.
/// </summary>
public static class FdbStatligeRegler
{
    /// <summary>Forvaltningsorganene: direktorat (20, 21), med særskilte fullmakter (31), forvaltningsbedrift (32) og andre ordinære (33).</summary>
    public static readonly int[] Forvaltningsorgan = [20, 21, 31, 32, 33];
    public static readonly int[] Selskap = [41, 42, 43, 44, 45, 46, 47];
    public static readonly int[] Stiftelse = [50, 51];
    public const int Finansieringsinstitusjon = 35;
    public static readonly int[] AlleTilknytningsformer = [.. Forvaltningsorgan, Finansieringsinstitusjon, .. Selskap, .. Stiftelse];

    /// <summary>Grunnenhetene i uttaket (sidens koder): nasjonal (0), etat (10), hovedkontor (11), grupper (20b, 20c) og enheter i etat eller
    /// gruppe (21). Alle hentes, så de utelatte kan telles.</summary>
    public static readonly string[] AlleGrunnenheter = ["0", "10", "11", "20b", "20c", "21"];

    public const string Nasjonal = "0", Etat = "10", Hovedkontor = "11";

    public static readonly IReadOnlyDictionary<string, string> Regeltekster = new Dictionary<string, string>
    {
        ["U1"] = "Med: nasjonal organisasjon (grunnenhet 0) med tilknytningsform forvaltningsorgan (20, 21, 31, 32, 33).",
        ["U2"] = "Med: etat (grunnenhet 10), forvaltningsorgan, med departementet som nærmeste overordnede.",
        ["U3"] = "Hovedkontoret (grunnenhet 11) slås sammen med etaten sin: én virksomhet med begge enhetene og alle orgnr.",
        ["X1"] = "Utelatt: gruppe (grunnenhet 20) eller enhet som inngår i etat eller gruppe (21): regionledd, avdelinger og grupper.",
        ["X2"] = "Utelatt: etat med en annen enhet enn departementet som nærmeste overordnede (et ledd i en annen etat).",
        ["X3"] = "Utelatt: hovedkontor for en enhet som ikke er med.",
        ["P1"] = "Til prosjekteieren: selskap (41–46) og kirkelig rettssubjekt (47).",
        ["P2"] = "Til prosjekteieren: statstilknyttet stiftelse (50, 51).",
        ["P3"] = "Til prosjekteieren: finansieringsinstitusjon (35).",
        ["A1"] = "a: nøyaktig én aktør hos oss har et av enhetens orgnr (etaten eller hovedkontoret).",
        ["A2"] = "a: ingen orgnr-treff, og nøyaktig én aktør uten orgnr har enhetens navn eller kortnavn som registernavn eller navneform.",
        ["B1"] = "b: ingen treff hos oss, og nøyaktig ett av enhetens orgnr er en aktiv hovedenhet i Enhetsregisteret.",
        ["C1"] = "c: en annen nasjonal enhet, etat eller hovedkontor i Forvaltningsdatabasen har samme orgnr.",
        ["C2"] = "c: flere aktører hos oss har enhetens orgnr.",
        ["C3"] = "c: eksakt navn på en aktør hos oss med et annet orgnr.",
        ["C4"] = "c: navnet treffer flere aktører hos oss.",
        ["C5"] = "c: aktøren er nedlagt hos oss, men enheten er aktiv i Forvaltningsdatabasen.",
        ["C6"] = "c: samme aktør treffes av flere enheter.",
        ["C7"] = "c: ingen av enhetens orgnr er en aktiv hovedenhet i Enhetsregisteret (mangler, underenhet eller slettet).",
        ["C8"] = "c: flere av enhetens orgnr er aktive hovedenheter i Enhetsregisteret.",
        ["C9"] = "c: Enhetsregisteret svarte ikke. Ingenting skrives (prøv igjen).",
    };

    public static string Nokkel(string s) => Regex.Replace(s.Normalize().Trim(), @"\s+", " ").ToLowerInvariant();

    /// <summary>Utvalget (U1–U3) og de utelatte (X1–X3, P1–P3). <paramref name="grunndata"/> trengs for etater og hovedkontor (nærmeste
    /// overordnede); mangler den, er enheten utelatt med det som grunn, ikke gjettet inn.</summary>
    public static FdbUtvalg Velg(IReadOnlyList<FdbTabellrad> rader, IReadOnlyDictionary<int, FdbGrunndata> grunndata)
    {
        var med = new List<FdbVirksomhet>();
        var utelatt = new List<FdbUtelatt>();
        FdbUtelatt Ut(FdbTabellrad r, string regel, string grunn, bool pe = false) =>
            new(r.Id, r.Navn, regel, grunn, r.Tilknytningsform, r.Grunnenhet, r.Departement, pe);

        var etater = new Dictionary<int, FdbTabellrad>();
        foreach (var r in rader)
        {
            var tf = r.Tilknytningsform ?? 0;
            if (r.Grunnenhet is "20" or "21") utelatt.Add(Ut(r, "X1", r.Grunnenhet == "20" ? "gruppe" : "enhet i etat eller gruppe"));
            else if (Selskap.Contains(tf)) utelatt.Add(Ut(r, "P1", "selskap", true));
            else if (Stiftelse.Contains(tf)) utelatt.Add(Ut(r, "P2", "stiftelse", true));
            else if (tf == Finansieringsinstitusjon) utelatt.Add(Ut(r, "P3", "finansieringsinstitusjon", true));
            else if (!Forvaltningsorgan.Contains(tf)) utelatt.Add(Ut(r, "X1", $"tilknytningsform {tf} er ikke et forvaltningsorgan"));
            else if (r.Grunnenhet == Nasjonal) med.Add(Ny(r, "nasjonal", []));
            else if (r.Grunnenhet == Etat)
            {
                if (!grunndata.TryGetValue(r.Id, out var g)) utelatt.Add(Ut(r, "X2", "nærmeste overordnede er ikke hentet"));
                else if (g.OverordnetId is { } o && o == r.DepartementId) etater[r.Id] = r;
                else utelatt.Add(Ut(r, "X2", $"under {g.Overordnet ?? "?"}"));
            }
        }
        var hovedkontor = new Dictionary<int, List<FdbTabellrad>>();
        foreach (var r in rader.Where(r => r.Grunnenhet == Hovedkontor && Forvaltningsorgan.Contains(r.Tilknytningsform ?? 0)))
        {
            if (grunndata.TryGetValue(r.Id, out var g) && g.OverordnetId is { } o && etater.ContainsKey(o))
            {
                (hovedkontor.TryGetValue(o, out var l) ? l : hovedkontor[o] = []).Add(r);
            }
            else utelatt.Add(Ut(r, "X3", grunndata.TryGetValue(r.Id, out var g2) ? $"hovedkontor for {g2.Overordnet ?? "?"}" : "overordnet er ikke hentet"));
        }
        foreach (var (id, r) in etater) med.Add(Ny(r, "etat", hovedkontor.TryGetValue(id, out var hk) ? hk : []));
        return new FdbUtvalg(med.OrderBy(v => v.Navn, StringComparer.Create(new System.Globalization.CultureInfo("nb-NO"), false)).ToList(), utelatt);

        static FdbVirksomhet Ny(FdbTabellrad r, string g, IReadOnlyList<FdbTabellrad> hk) =>
            new(r.Id, r.Navn, r.Kortnavn, g, r.Tilknytningsform, r.DepartementId, r.Departement, r.Orgnr, hk);
    }

    /// <summary>Avstemmingen mot katalogen (A1, A2, C1–C6). b er foreløpig: Enhetsregisteret avgjør (B1, C7–C9) i tjenesten.
    /// <paramref name="alleRader"/> er hele uttaket, for C1.</summary>
    public static IReadOnlyList<FdbAvstemming> Avstem(IReadOnlyList<FdbVirksomhet> med, IReadOnlyList<FdbTabellrad> alleRader,
        IReadOnlyList<FdbKatalogaktor> katalog)
    {
        var perOrgnr = katalog.Where(k => k.Orgnr is not null).ToLookup(k => k.Orgnr!);
        var perNavn = katalog.SelectMany(k => k.Navn.Select(n => (N: Nokkel(n), k))).ToLookup(x => x.N, x => x.k);
        var virksomhetsledd = alleRader.Where(r => r.Grunnenhet is Nasjonal or Etat or Hovedkontor && r.Orgnr is not null).ToList();
        var ut = new List<FdbAvstemming>();
        foreach (var v in med)
        {
            var egne = v.AlleIder.ToHashSet();
            var delt = v.AlleOrgnr.Where(o => virksomhetsledd.Any(r => r.Orgnr == o && !egne.Contains(r.Id))).ToList();
            var orgTreff = v.AlleOrgnr.SelectMany(o => perOrgnr[o]).DistinctBy(k => k.Id).ToList();
            var navnTreff = v.AlleNavn.SelectMany(n => perNavn[Nokkel(n)]).DistinctBy(k => k.Id).ToList();
            FdbAvstemming r;
            if (delt.Count > 0)
            {
                var andre = virksomhetsledd.Where(x => delt.Contains(x.Orgnr!) && !egne.Contains(x.Id)).Select(x => $"{x.Id} {x.Navn}");
                r = new(v, "c", "C1", null, null, $"orgnr {string.Join(", ", delt)} har også {string.Join(", ", andre)}");
            }
            else if (orgTreff.Count == 1) r = new(v, "a", "A1", orgTreff[0].Id, orgTreff[0].Visningsnavn, $"orgnr {orgTreff[0].Orgnr}");
            else if (orgTreff.Count > 1) r = new(v, "c", "C2", null, null, "flere aktører med orgnr: " + string.Join(", ", orgTreff.Select(k => k.Visningsnavn)));
            else if (navnTreff.Count == 1 && navnTreff[0].Orgnr is null) r = new(v, "a", "A2", navnTreff[0].Id, navnTreff[0].Visningsnavn, "eksakt navn");
            else if (navnTreff.Count == 1)
                r = new(v, "c", "C3", null, null, $"eksakt navn på {navnTreff[0].Visningsnavn}, men orgnr {navnTreff[0].Orgnr} hos oss mot "
                    + $"{string.Join(", ", v.AlleOrgnr)} i Forvaltningsdatabasen");
            else if (navnTreff.Count > 1) r = new(v, "c", "C4", null, null, "navnet treffer " + string.Join(", ", navnTreff.Select(k => k.Visningsnavn)));
            else r = new(v, "b", "B1", null, null, "ingen treff hos oss");

            if (r.Utfall == "a" && katalog.First(k => k.Id == r.AktorId).Nedlagt)
                r = r with { Utfall = "c", Regel = "C5", Grunn = $"{r.Aktor} er nedlagt hos oss", AktorId = null, Aktor = null };
            ut.Add(r);
        }
        var flere = ut.Where(x => x.Utfall == "a").GroupBy(x => x.AktorId).Where(g => g.Count() > 1).SelectMany(g => g).ToHashSet();
        return ut.Select(x => flere.Contains(x)
            ? x with { Utfall = "c", Regel = "C6", Grunn = $"{x.Aktor} treffes også av " + string.Join(", ", flere.Where(y => y.AktorId == x.AktorId && y != x)
                .Select(y => y.Enhet.Navn)), AktorId = null, Aktor = null }
            : x).ToList();
    }

    /// <summary>Navnene det søkes etter i korpuset: enhetens navn og kortnavn (også hovedkontorets), og delen foran « (», « - », « – » eller «, »
    /// når den har minst fem tegn («Riksantikvaren - direktoratet for kulturminneforvaltning» → «Riksantikvaren»).</summary>
    public static IReadOnlyList<string> Sokenavn(FdbVirksomhet v)
    {
        var ut = new List<string>();
        foreach (var n in v.AlleNavn)
        {
            ut.Add(n);
            var m = Regex.Match(n, @"^(.{5,}?)(?:\s+\(|\s+[-–]\s+|,\s+)");
            if (m.Success) ut.Add(m.Groups[1].Value.Trim());
        }
        return ut.Where(n => n.Length >= 5).Distinct().ToList();
    }

    private const string Organord = "organ|forvaltningsorgan|etat|direktorat|tilsyn|nemnd|nemnda|utval|utvalg|råd|institutt|institusjon|universitet|"
        + "høgskole|høyskole|høgskule|myndighet|ombud|kontor|senter|kommisjon|fond|statsbank|statsforetak|virksomhet|verk";

    /// <summary>
    /// Hva slags grunnlag en tekst kan være for at <paramref name="navn"/> finnes (H1–H3), eller null når navnet bare er nevnt. Det er et funn
    /// å vurdere, ikke en fastslått hjemmel: regelen sier bare hvilken ordlyd som står der.
    /// <list type="bullet">
    /// <item><b>H1 instruks:</b> rettskildens tittel har «instruks» og navnet.</item>
    /// <item><b>H2 oppretting:</b> setningen med navnet har «oppretter/opprettes/oppretta …», eller «NAVN er/skal være et … &lt;organord&gt;».</item>
    /// <item><b>H3 navnevedtak:</b> setningen med navnet har «endres/endrast til», «endres «gammelt» til «NAVN»», «skal hete/heite» eller «nytt navn».</item>
    /// </list>
    /// </summary>
    public static string? Hjemmelstype(string navn, string tittel, string tekst)
    {
        if (tittel.Contains("instruks", StringComparison.OrdinalIgnoreCase) && tittel.Contains(navn, StringComparison.Ordinal)) return "H1 instruks";
        foreach (var setning in Regex.Split(tekst, @"(?<=[.;:])\s+"))
        {
            var i = setning.IndexOf(navn, StringComparison.Ordinal);
            if (i < 0) continue;
            if (Regex.IsMatch(setning, @"\boppre(?:tt|tter|ttes|tta|ttet|ttast)\b", RegexOptions.IgnoreCase)
                || Regex.IsMatch(setning[i..], "^" + Regex.Escape(navn) + @"\s+(?:er|skal\s+være|skal\s+vere)\s+(?:et|en|ei|eit)\s+(?:[\p{L}-]+\s+){0,5}?[\p{L}-]*(?:"
                    + Organord + @")(?![\p{L}])", RegexOptions.IgnoreCase))
                return "H2 oppretting";
            if (Regex.IsMatch(setning, @"\b(?:endres|endrast|endret|endra)\s+til\b|\bskal\s+(?:hete|heite)\b|\bnytt\s+namn|\bnytt\s+navn", RegexOptions.IgnoreCase)
                || Regex.IsMatch(setning, @"\b(?:endres|endrast|endret|endra)\b.*\btil\s+«?" + Regex.Escape(navn), RegexOptions.IgnoreCase))
                return "H3 navnevedtak";
        }
        return null;
    }
}

/// <summary>Et funn i korpuset for en ny aktør: hjemmelstypen (H1–H3) eller «nevnt», med kilden og et utdrag.</summary>
public sealed record FdbHjemmelsfunn(string Type, string Navn, Guid RettskildeId, string Rettskilde, string Eid, string Utdrag);

public sealed record FdbAvstemt(int FdbId, string Navn, string? Kortnavn, string Grunnenhet, int? Tilknytningsform, string? Departement,
    IReadOnlyList<int> Hovedkontor, IReadOnlyList<string> Orgnr, string Utfall, string Regel, Guid? AktorId, string? Aktor, string Grunn,
    string Lenke, string? BrregOrgnr = null, string? BrregNavn = null, string? Hjemmel = null, IReadOnlyList<FdbHjemmelsfunn>? Hjemmelsfunn = null,
    int? Forekomster = null);

public sealed record FdbUtelattGruppe(string Regel, string Regeltekst, int Antall, IReadOnlyList<string> Eksempler);

public sealed record FdbTilbake(Guid AktorId, string Aktor, string? Orgnr, string Kategori, string? Forvaltningsdatabasen);

public sealed record FdbStatligeRapport(bool Skrevet, string Dato, string Kilde, string Sitering, string Forbehold,
    IReadOnlyDictionary<string, string> Regler, IReadOnlyDictionary<string, int> Tall, IReadOnlyList<FdbUtelattGruppe> Utelatt,
    IReadOnlyList<FdbUtelatt> TilProsjekteieren, IReadOnlyList<FdbAvstemt> Avstemming, IReadOnlyList<FdbTilbake> Tilbake,
    IReadOnlyList<string> Skrivinger, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] Komplett aktørbilde for aktive statlige virksomheter fra Forvaltningsdatabasen (Sikt), med bare
/// åpne oppslag: uttaket bak siden «Lag tabell» (<c>/api/v1/tabell</c>, ett kall) og én enhet per etat og hovedkontor for nærmeste overordnede.
/// Utvalget og avstemmingen er <see cref="FdbStatligeRegler"/>. Skriver:
/// <list type="bullet">
/// <item><b>a</b>: koblingen aktør → enhet (<see cref="VirksomhetEksternReferanseEntitet"/>) som ekstern dokumentasjon, maskinelt forslag.</item>
/// <item><b>b</b>: aktøren (registernavnet fra Enhetsregisteret rått, #158), en gjeldende navneform med Forvaltningsdatabasens navn (tekstfunn der
/// navnet står ordrett i korpuset, ellers eksternt dokumentert med Sikts sitering), R administrativt_underordnet til departementet (eksternt
/// dokumentert) og koblingen, alt <c>maskinelt_foreslatt</c> med <c>oppdagelses_kilde = monster:fdb-statlige</c>. Forvaltningsnivået settes ikke (docs/20 §7.2).
/// Hjemmelen for at aktøren finnes (instruks, oppretting, navnevedtak) søkes i korpuset og vises; den skrives ikke.</item>
/// <item><b>c</b>: ingenting.</item>
/// </list>
/// Databasen er aldri hjemmel (CLAUDE.md §24). Tørrkjøring er standard; idempotent.
/// </summary>
public sealed class ForvaltningsdatabaseStatligeTjeneste(RegelIdeDbContext db, ForvaltningsdatabaseKlient fdb, BrregKlient brreg,
    StrukturkantTjeneste strukturkanter)
{
    public const string OppdagelsesKilde = "monster:fdb-statlige";
    public const string Kilde = ForvaltningsdatabaseKlient.KildeFdb;
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-08";

    public async Task<FdbStatligeRapport> KjorAsync(bool skriv, string bruker, DateOnly? dato = null, CancellationToken ct = default)
    {
        var d = dato ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var tabell = await fdb.TabellAsync(d, FdbStatligeRegler.AlleTilknytningsformer, FdbStatligeRegler.AlleGrunnenheter, ct);
        var rader = tabell.Data;
        var grunndata = new Dictionary<int, FdbGrunndata>();
        foreach (var r in rader.Where(r => r.Grunnenhet is FdbStatligeRegler.Etat or FdbStatligeRegler.Hovedkontor
                     && FdbStatligeRegler.Forvaltningsorgan.Contains(r.Tilknytningsform ?? 0)))
        {
            if (await fdb.GrunndataAsync(r.Id, ct) is { } g) grunndata[r.Id] = g.Data;
        }
        var utvalg = FdbStatligeRegler.Velg(rader, grunndata);
        var katalog = await LesKatalogAsync(ct);
        var avstemt = FdbStatligeRegler.Avstem(utvalg.Med, rader, katalog);
        var sitering = tabell.Sitering;

        var rapport = new List<FdbAvstemt>();
        var skrivinger = new List<string>();
        var ikkeGjort = new List<string>();
        foreach (var a in avstemt)
        {
            var v = a.Enhet;
            var rad = new FdbAvstemt(v.Id, v.Navn, v.Kortnavn, v.Grunnenhet, v.Tilknytningsform, v.Departement, v.Hovedkontor.Select(h => h.Id).ToList(),
                v.AlleOrgnr, a.Utfall, a.Regel, a.AktorId, a.Aktor, a.Grunn, ForvaltningsdatabaseKlient.Lenke(v.Id));
            if (a.Utfall == "b") rad = await VerifiserIBrregAsync(rad, ct);
            if (rad.Utfall == "b")
            {
                var (funn, forekomster) = await SokHjemmelAsync(v, ct);
                var hjemmel = funn.Where(f => f.Type != "nevnt").ToList();
                rad = rad with
                {
                    Hjemmelsfunn = funn.Take(12).ToList(), Forekomster = forekomster,
                    Hjemmel = hjemmel.Count > 0 ? string.Join("; ", hjemmel.Select(f => f.Type).Distinct()) + " (å vurdere, ikke fastslått)"
                        : "hjemmel ikke funnet i korpuset",
                };
            }
            rapport.Add(rad);
        }

        // Én transaksjon for hele skrivingen: feiler ett ledd (for eksempel kanten), blir ingenting stående halvt.
        await using var tx = skriv ? await db.Database.BeginTransactionAsync(ct) : null;
        foreach (var r in rapport.Where(r => r.Utfall == "a"))
        {
            var v = avstemt.First(x => x.Enhet.Id == r.FdbId).Enhet;
            await KoblAsync(r.AktorId!.Value, v, r.Regel == "A1" ? "orgnr" : "navn", sitering, skriv, bruker, skrivinger, ikkeGjort, ct);
        }
        foreach (var r in rapport.Where(r => r.Utfall == "b"))
        {
            var v = avstemt.First(x => x.Enhet.Id == r.FdbId).Enhet;
            await OpprettAsync(r, v, sitering, skriv, bruker, skrivinger, ikkeGjort, ct);
        }
        if (skriv) await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);

        var tall = new Dictionary<string, int>
        {
            ["rader i uttaket"] = rader.Count,
            ["med (virksomheter)"] = utvalg.Med.Count,
            ["av dem etater med hovedkontor"] = utvalg.Med.Count(m => m.Hovedkontor.Count > 0),
            ["a"] = rapport.Count(r => r.Utfall == "a"),
            ["a A1 orgnr"] = rapport.Count(r => r.Regel == "A1"),
            ["a A2 navn"] = rapport.Count(r => r.Regel == "A2"),
            ["b"] = rapport.Count(r => r.Utfall == "b"),
            ["b med hjemmelsfunn"] = rapport.Count(r => r.Utfall == "b" && r.Hjemmel != "hjemmel ikke funnet i korpuset"),
            ["b hjemmel ikke funnet"] = rapport.Count(r => r.Utfall == "b" && r.Hjemmel == "hjemmel ikke funnet i korpuset"),
            ["c"] = rapport.Count(r => r.Utfall == "c"),
            ["utelatt"] = utvalg.Utelatt.Count(u => !u.TilProsjekteieren),
            ["til prosjekteieren"] = utvalg.Utelatt.Count(u => u.TilProsjekteieren),
        };
        var grupper = utvalg.Utelatt.GroupBy(u => u.Regel).OrderBy(g => g.Key)
            .Select(g => new FdbUtelattGruppe(g.Key, FdbStatligeRegler.Regeltekster[g.Key], g.Count(), g.Take(6).Select(u => $"{u.Id} {u.Navn} ({u.Grunn})").ToList()))
            .ToList();
        var tilbake = await VeiTilbakeAsync(katalog, avstemt, rader, utvalg, ct);
        return new FdbStatligeRapport(skriv, d.ToString("yyyy-MM-dd"),
            $"Forvaltningsdatabasen (Sikt), åpne oppslag: uttaket bak siden «Lag tabell» ({ForvaltningsdatabaseKlient.Nettsted}tabell, "
            + "/api/v1/tabell) og /api/v1/enheter/{id} for etater og hovedkontor. Enhetsregisteret for orgnr til nye aktører.",
            sitering, ForvaltningsdatabaseKlient.Forbehold, FdbStatligeRegler.Regeltekster, tall, grupper,
            utvalg.Utelatt.Where(u => u.TilProsjekteieren).OrderBy(u => u.Regel).ThenBy(u => u.Navn).ToList(),
            rapport.OrderBy(r => r.Utfall).ThenBy(r => r.Navn).ToList(), tilbake, skrivinger, ikkeGjort);
    }

    private async Task<List<FdbKatalogaktor>> LesKatalogAsync(CancellationToken ct)
    {
        var aktorer = await db.Virksomheter.AsNoTracking()
            .Where(v => v.Godkjenning != Strukturkanter.Avvist && v.ErstattetAvId == null
                && (v.Forvaltningsniva == null || (v.Forvaltningsniva != "kommune" && v.Forvaltningsniva != "fylkeskommune")))
            .Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer, v.Livsstatus }).ToListAsync(ct);
        var ider = aktorer.Select(a => a.Id).ToList();
        var former = await db.Begreper.AsNoTracking()
            .Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null && ider.Contains(b.VirksomhetReferanseId.Value)
                && b.Entitetsstatus == "gjeldende" && b.Godkjenning != Strukturkanter.Avvist
                && (b.Navneformgrunn == null || (b.Navneformgrunn != "utgatt" && b.Navneformgrunn != "generisk")))
            .Select(b => new { Id = b.VirksomhetReferanseId!.Value, b.Term }).ToListAsync(ct);
        var perAktor = former.ToLookup(f => f.Id, f => f.Term);
        return aktorer.Select(a => new FdbKatalogaktor(a.Id, a.Navn, a.Organisasjonsnummer, a.Livsstatus == "nedlagt",
            [a.Navn, .. perAktor[a.Id]])).ToList();
    }

    /// <summary>B1, C7–C9: nøyaktig ett av enhetens orgnr skal være en aktiv hovedenhet i Enhetsregisteret.</summary>
    private async Task<FdbAvstemt> VerifiserIBrregAsync(FdbAvstemt rad, CancellationToken ct)
    {
        var aktive = new List<BrregEnhet>();
        var merknader = new List<string>();
        foreach (var o in rad.Orgnr)
        {
            var (e, feil) = await brreg.HentHovedenhetMedFeilAsync(o, ct);
            if (e is not null) { if (e.ErAktiv) aktive.Add(e); else merknader.Add($"{o} slettet {e.Slettedato}"); }
            else if (feil is not null && feil.StartsWith("HTTP 404", StringComparison.Ordinal) || feil is not null && feil.StartsWith("HTTP 410", StringComparison.Ordinal))
                merknader.Add($"{o} er ikke en hovedenhet");
            else if (feil is not null) return rad with { Utfall = "c", Regel = "C9", Grunn = $"{o}: {feil}" };
        }
        if (aktive.Count == 1) return rad with { Regel = "B1", BrregOrgnr = aktive[0].Organisasjonsnummer, BrregNavn = aktive[0].Navn,
            Grunn = $"aktiv hovedenhet {aktive[0].Organisasjonsnummer} {aktive[0].Navn} ({aktive[0].Organisasjonsform?.Kode}, sektor "
                + $"{aktive[0].InstitusjonellSektorkode?.Kode ?? "?"})" + (merknader.Count > 0 ? "; " + string.Join("; ", merknader) : "") };
        if (aktive.Count > 1) return rad with { Utfall = "c", Regel = "C8", Grunn = "aktive hovedenheter: " + string.Join(", ", aktive.Select(e => $"{e.Organisasjonsnummer} {e.Navn}")) };
        return rad with { Utfall = "c", Regel = "C7", Grunn = rad.Orgnr.Count == 0 ? "enheten har ikke orgnr" : string.Join("; ", merknader) };
    }

    /// <summary>Navnet i gjeldende tekst i korpuset (ikke merknader), med hjemmelstypen per treff (<see cref="FdbStatligeRegler.Hjemmelstype"/>).
    /// Typede funn står først.</summary>
    private async Task<(List<FdbHjemmelsfunn> Funn, int Forekomster)> SokHjemmelAsync(FdbVirksomhet v, CancellationToken ct)
    {
        var navn = FdbStatligeRegler.Sokenavn(v);
        var funn = new List<FdbHjemmelsfunn>();
        var forekomster = 0;
        foreach (var n in navn)
        {
            var noder = await db.RettskildeNoder.AsNoTracking()
                .Where(x => x.Entitetsstatus == "gjeldende" && !x.ErMerknad && x.Tekst != null && x.Tekst.Contains(n))
                .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.Status == "Gjeldende"), x => x.RettskildeId, r => r.Id,
                    (x, r) => new { x.RettskildeId, x.Eid, x.Tekst, r.Tittel })
                .Take(500).ToListAsync(ct);
            var titler = await db.Rettskilder.AsNoTracking()
                .Where(r => r.Entitetsstatus == "gjeldende" && r.Status == "Gjeldende" && r.Tittel.Contains(n) && r.Tittel.ToLower().Contains("instruks"))
                .Select(r => new { r.Id, r.Tittel, r.Eli }).Take(20).ToListAsync(ct);
            foreach (var t in titler) funn.Add(new FdbHjemmelsfunn("H1 instruks", n, t.Id, t.Tittel, t.Eli ?? "", t.Tittel));
            forekomster += noder.Count;
            foreach (var x in noder)
            {
                var type = FdbStatligeRegler.Hjemmelstype(n, x.Tittel ?? "", x.Tekst!) ?? "nevnt";
                var i = x.Tekst!.IndexOf(n, StringComparison.Ordinal);
                var fra = Math.Max(0, i - 80);
                var utdrag = x.Tekst.Substring(fra, Math.Min(x.Tekst.Length - fra, n.Length + 200)).ReplaceLineEndings(" ");
                funn.Add(new FdbHjemmelsfunn(type, n, x.RettskildeId, x.Tittel ?? "", x.Eid ?? "", utdrag));
            }
        }
        var sortert = funn.DistinctBy(f => (f.Type, f.RettskildeId, f.Eid))
            .OrderBy(f => f.Type.StartsWith('H') ? 0 : 1).ThenBy(f => f.Type).ThenBy(f => f.Rettskilde).ToList();
        return (sortert, forekomster);
    }

    private async Task KoblAsync(Guid aktorId, FdbVirksomhet v, string regel, string sitering, bool skriv, string bruker, List<string> skrivinger,
        List<string> ikkeGjort, CancellationToken ct)
    {
        foreach (var (id, navn, ge, tf) in new[] { (v.Id, v.Navn, v.Grunnenhet, v.Tilknytningsform) }
                     .Concat(v.Hovedkontor.Select(h => (h.Id, h.Navn, "hovedkontor", h.Tilknytningsform))))
        {
            var eid = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var finnes = await db.VirksomhetEksterneReferanser.Where(x => x.Kilde == Kilde && x.EksternId == eid)
                .Select(x => (Guid?)x.VirksomhetId).FirstOrDefaultAsync(ct);
            if (finnes is { } annen)
            {
                if (annen != aktorId) ikkeGjort.Add($"{id} {navn}: enheten er alt koblet til en annen aktør ({annen})");
                continue;
            }
            if (db.VirksomhetEksterneReferanser.Local.Any(x => x.Kilde == Kilde && x.EksternId == eid)) continue;
            skrivinger.Add($"kobling: {navn} ({id}) → aktør {aktorId} ({regel})");
            if (!skriv) continue;
            db.VirksomhetEksterneReferanser.Add(new VirksomhetEksternReferanseEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = aktorId, Kilde = Kilde, EksternId = eid, EksterntNavn = navn,
                Lenke = ForvaltningsdatabaseKlient.Lenke(id), Koblingsregel = regel,
                Sitering = $"Forvaltningsdatabasen: enhet {id} «{navn}», grunnenhet {ge}, tilknytningsform {tf?.ToString() ?? "?"}, "
                    + $"overordnet departement {v.Departement ?? "?"}. {sitering}",
                Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = OppdagelsesKilde, OpprettetAv = bruker,
                OpprettetTidspunkt = DateTimeOffset.UtcNow,
            });
        }
    }

    private async Task OpprettAsync(FdbAvstemt r, FdbVirksomhet v, string sitering, bool skriv, string bruker, List<string> skrivinger,
        List<string> ikkeGjort, CancellationToken ct)
    {
        var orgnr = r.BrregOrgnr!;
        if (await db.Virksomheter.AnyAsync(x => x.Organisasjonsnummer == orgnr, ct)) { ikkeGjort.Add($"{v.Navn}: orgnr {orgnr} finnes alt"); return; }
        var dep = await FinnDepartementAsync(v.Departement, ct);
        if (dep is null) ikkeGjort.Add($"{v.Navn}: fant ikke departementet «{v.Departement}» som én aktiv aktør, så R administrativt_underordnet skrives ikke");
        var kilde = await VelgNavnekildeAsync(v.Navn, ct);
        skrivinger.Add($"ny aktør: {r.BrregNavn} {orgnr} (FDB {v.Id} {v.Navn})");
        skrivinger.Add($"navneform «{v.Navn}» ({(kilde is null ? "eksternt dokumentert" : "tekstfunn " + kilde.Value.Eid)})");
        if (dep is not null) skrivinger.Add($"R administrativt_underordnet → {dep.Value.Navn}");
        skrivinger.Add($"kobling: {v.Navn} ({string.Join(", ", v.AlleIder)}) → den nye aktøren (ny)");
        if (!skriv) return;

        var (e, _) = await brreg.HentHovedenhetMedFeilAsync(orgnr, ct);
        var aktor = new Virksomhet
        {
            Id = Guid.NewGuid(),
            Navn = e?.Navn ?? r.BrregNavn!, // [LÅST, #158] registernavnet rått
            Organisasjonsnummer = orgnr,
            OrganisasjonsformKode = e?.Organisasjonsform?.Kode,
            Sektorkode = e?.InstitusjonellSektorkode?.Kode,
            Forvaltningsniva = null, // docs/20 §7.2: bare KOMM/FYLK settes automatisk
            Aktortype = Nodetyper.UtledAktortypeAutomatisk(e?.Organisasjonsform?.Kode, null),
            OverordnetEnhetId = e?.OverordnetEnhet is { } mor
                ? await db.Virksomheter.Where(x => x.Organisasjonsnummer == mor).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct) : null,
            SistBrregSynkronisert = DateOnly.FromDateTime(DateTime.UtcNow),
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true,
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = OppdagelsesKilde,
        };
        db.Virksomheter.Add(aktor);
        if (!string.IsNullOrWhiteSpace(e?.Hjemmeside))
            db.VirksomhetNettsider.Add(new VirksomhetNettsideEntitet { Id = Guid.NewGuid(), VirksomhetId = aktor.Id, Url = e.Hjemmeside, Type = "Hovedside" });
        db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", aktor.Id, virksomhetId: null, "opprettet", bruker));

        var fdbTekst = $"Forvaltningsdatabasen: enhet {v.Id} «{v.Navn}» ({v.Grunnenhet}, tilknytningsform {v.Tilknytningsform}), aktiv, overordnet "
            + $"departement {v.Departement ?? "?"}, orgnr {string.Join(", ", v.AlleOrgnr)}. {sitering}";
        var nf = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = "virksomhet", VirksomhetReferanseId = aktor.Id, Navneformgrunn = "gjeldende", Term = v.Navn,
            Status = "publisert", Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = OppdagelsesKilde, OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        if (kilde is { } k)
        {
            nf.LovkildeId = k.RettskildeId;
            nf.LovreferanseEid = k.Eid;
            nf.Kunnskapsstatus = Strukturkanter.Tekstfunn;
            nf.Begrunnelse = $"Maskinelt forslag ({Avgjorelse}), ikke vurdert av et menneske. Navnet er Forvaltningsdatabasens og står ordrett i "
                + $"{k.Tittel} ({k.Eid}). Bestemmelsen er der navnet står, ikke nødvendigvis der aktøren opprettes. {fdbTekst}";
        }
        else
        {
            nf.Kunnskapsstatus = Strukturkanter.EksterntDokumentert;
            nf.KildeUtenforKorpusType = Strukturkanter.Register;
            nf.KildeUtenforKorpusDokumentasjon = Strukturkanter.Sekundaer;
            nf.KildeUtenforKorpusTekst = fdbTekst;
            nf.KildeUtenforKorpusLenker = [ForvaltningsdatabaseKlient.Lenke(v.Id)];
            nf.Begrunnelse = $"Maskinelt forslag ({Avgjorelse}), ikke vurdert av et menneske. Navnet står ikke ordrett i korpuset; det er "
                + "Forvaltningsdatabasens navn, som ikke er hjemmel (CLAUDE.md §24).";
        }
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);

        if (dep is not null)
        {
            await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, "administrativt_underordnet", Kantnode.Virksomhet(aktor.Id),
                Kantnode.Virksomhet(dep.Value.Id), KildeUtenforKorpusTekst: fdbTekst, KildeUtenforKorpusLenke: ForvaltningsdatabaseKlient.Lenke(v.Id),
                Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde, KildeUtenforKorpusType: Strukturkanter.Register,
                KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer, Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
                Begrunnelse: $"Maskinelt forslag ({Avgjorelse}). Forvaltningsdatabasen oppgir {v.Departement} som overordnet departement. Det er ikke "
                    + "hjemmel; vedtaket som legger virksomheten under departementet, er ikke søkt."), bruker, ct);
        }
        await KoblAsync(aktor.Id, v, "ny", sitering, true, bruker, [], ikkeGjort, ct);
    }

    /// <summary>Departementet som én aktiv, ikke avvist aktør med navnet (uten skille på store og små bokstaver). Ellers null: det gjettes ikke.</summary>
    private async Task<(Guid Id, string Navn)?> FinnDepartementAsync(string? navn, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(navn)) return null;
        var n = navn.Trim().ToLower();
        var treff = await db.Virksomheter.AsNoTracking()
            .Where(v => v.Navn.ToLower() == n && v.Livsstatus == null && v.Godkjenning != Strukturkanter.Avvist && v.ErstattetAvId == null)
            .Select(v => new { v.Id, v.Navn }).Take(2).ToListAsync(ct);
        return treff.Count == 1 ? (treff[0].Id, treff[0].Navn) : null;
    }

    /// <summary>Kilden der navnet står ordrett flest ganger (gjeldende, ikke merknad), med lov foran forskrift. Null når det ikke står der.</summary>
    private async Task<(Guid RettskildeId, string Eid, string Tittel)?> VelgNavnekildeAsync(string navn, CancellationToken ct)
    {
        var treff = await db.RettskildeNoder.AsNoTracking()
            .Where(x => x.Entitetsstatus == "gjeldende" && !x.ErMerknad && x.Tekst != null && x.Eid != null && x.Tekst.Contains(navn))
            .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.Status == "Gjeldende"), x => x.RettskildeId, r => r.Id,
                (x, r) => new { x.RettskildeId, x.Eid, x.Sorteringsrekkefolge, r.Tittel, r.Kildetype })
            .Take(2000).ToListAsync(ct);
        var beste = treff.GroupBy(x => x.RettskildeId).OrderByDescending(g => g.Count()).ThenBy(g => g.First().Kildetype == "Lov" ? 0 : 1)
            .ThenBy(g => g.Key).Select(g => g.OrderBy(x => x.Sorteringsrekkefolge).First()).FirstOrDefault();
        return beste is null ? null : (beste.RettskildeId, beste.Eid!, beste.Tittel ?? "");
    }

    /// <summary>Den andre veien: statlige aktører hos oss (ikke kommuner, fylkeskommuner eller avviste) som ingen virksomhet i utvalget treffer.</summary>
    private async Task<List<FdbTilbake>> VeiTilbakeAsync(IReadOnlyList<FdbKatalogaktor> katalog, IReadOnlyList<FdbAvstemming> avstemt,
        IReadOnlyList<FdbTabellrad> rader, FdbUtvalg utvalg, CancellationToken ct)
    {
        var truffet = avstemt.Where(a => a.AktorId is not null).Select(a => a.AktorId!.Value).ToHashSet();
        var iC = avstemt.Where(a => a.Utfall == "c").SelectMany(a => a.Enhet.AlleOrgnr).ToHashSet();
        var departementer = rader.Select(r => r.Departement).OfType<string>().Select(FdbStatligeRegler.Nokkel).ToHashSet();
        var utelatt = utvalg.Utelatt.ToDictionary(u => u.Id);
        var perOrgnr = rader.Where(r => r.Orgnr is not null).ToLookup(r => r.Orgnr!);
        var perNavn = rader.SelectMany(r => new[] { r.Navn, r.Kortnavn }.OfType<string>().Select(n => (N: FdbStatligeRegler.Nokkel(n), r))).ToLookup(x => x.N, x => x.r);
        var statsforvaltere = await db.Virksomheter.Where(v => v.Forvaltningsniva == "statsforvalter").Select(v => v.Id).ToListAsync(ct);
        var ut = new List<FdbTilbake>();
        foreach (var k in katalog.Where(k => !truffet.Contains(k.Id)))
        {
            string kat; string? fdbTekst = null;
            var navn = k.Navn.Select(FdbStatligeRegler.Nokkel).ToList();
            var rad = (k.Orgnr is not null ? perOrgnr[k.Orgnr].FirstOrDefault() : null) ?? navn.SelectMany(n => perNavn[n]).FirstOrDefault();
            if (k.Nedlagt) kat = "nedlagt hos oss";
            else if (k.Orgnr is not null && iC.Contains(k.Orgnr) || avstemt.Any(a => a.Utfall == "c" && a.Grunn.Contains(k.Visningsnavn, StringComparison.Ordinal)))
                kat = "tvetydig (c)";
            else if (navn.Any(departementer.Contains)) kat = "departement (ikke i uttaket)";
            else if (rad is not null)
            {
                kat = "aktiv i Forvaltningsdatabasen, utenfor utvalget";
                fdbTekst = $"{rad.Id} {rad.Navn}: " + (utelatt.TryGetValue(rad.Id, out var u) ? $"{u.Regel} {u.Grunn}" : $"grunnenhet {rad.Grunnenhet}");
            }
            else kat = "ikke i uttaket (verken orgnr eller eksakt navn): nedlagt, organ uten egen enhet eller annet navn";
            if (statsforvaltere.Contains(k.Id) && rad is null) kat += " (statsforvalter)";
            ut.Add(new FdbTilbake(k.Id, k.Visningsnavn, k.Orgnr, kat, fdbTekst));
        }
        return ut.OrderBy(t => t.Kategori).ThenBy(t => t.Aktor).ToList();
    }
}

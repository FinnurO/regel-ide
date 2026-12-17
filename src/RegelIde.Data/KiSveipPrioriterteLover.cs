using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RegelIde.Data.Strukturkonvertering;

namespace RegelIde.Data;

// [Ny, prosjekteierens avgjørelse 2026-12-08] KI-sveipene på lovene Forvaltningsdatabasens lovliste peker ut som viktigst (docs/37 §6, forslag 1:
// lovlisten som prioriteringssignal). Gruppen er «navnet står i loven, men DigRett har ingen kobling», der juristen målte 12 av 12. Spørsmålet det
// flytter er S1–S3 (docs/32 §3): hvem har myndighet etter loven, og hvilken? Alt skrives som maskinelt forslag og vises i KI-sporet med målt
// presisjon (data/fasit/presisjon.json). Ingen skal godkjenne for hånd.

/// <summary>Én lov i utvalget, med tallene fra prioriteringen som valgte den (docs/37 §3, rangert som <c>KiPrioriteringTjeneste</c> i grenen
/// fdb-oppfolging: flest aktører, så flest forekomster). Forvaltningsdatabasen er aldri hjemmel; tallene forklarer bare utvalget.</summary>
public sealed record PrioritertLovValg(int Rang, string Eli, string Kortnavn, int FdbAktorer, int AktorerMedNavnetILoven, int Forekomster,
    string Begrunnelse);

/// <summary>Én rettskilde i kjøringen: hva mønsterlaget og KI-laget ga, og hvor KI-utdataene kom fra.</summary>
public sealed record KiSveipKilde(Guid RettskildeId, string Tittel, string? Eli, int Noder, KiSveipLag? Monster, KiSveipLag? Ki, string KiUtdata,
    int KiUtsagnForeldet);

/// <summary>Tallene for ett lag i én rettskilde (eller summert over en lov).</summary>
public sealed record KiSveipLag(int Utsagn, IReadOnlyDictionary<string, int> NyePerKategori, IReadOnlyDictionary<string, int> Utfall,
    IReadOnlyDictionary<string, int> IkkeLastetPerArsak, IReadOnlyDictionary<string, int> AktorerPerStatus, Treffidentitet Aktoridentitet,
    int? KiInputTokens = null, int? KiOutputTokens = null, int? KiKastedeRader = null)
{
    public static KiSveipLag Fra(StrukturforslagRapport r) => new(r.UtsagnTotalt,
        r.PerKategori.Where(k => k.Nye > 0).ToDictionary(k => k.Kategori, k => k.Nye),
        r.Rader.GroupBy(x => x.Utfall).ToDictionary(g => g.Key, g => g.Count()),
        r.IkkeLastetPerArsak.ToDictionary(a => a.Arsak, a => a.Antall),
        r.AktorerPerStatus.ToDictionary(a => a.Status, a => a.Antall),
        r.Aktoridentitet ?? new Treffidentitet(), r.KiInputTokens, r.KiOutputTokens, r.KiKastedeRader);

    public static KiSveipLag Sum(IEnumerable<KiSveipLag> lag)
    {
        var l = lag.ToList();
        static Dictionary<string, int> S(IEnumerable<IReadOnlyDictionary<string, int>> d) =>
            d.SelectMany(x => x).GroupBy(x => x.Key).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Sum(x => x.Value));
        int? N(Func<KiSveipLag, int?> f) => l.Any(x => f(x) is not null) ? l.Sum(x => f(x) ?? 0) : null;
        return new(l.Sum(x => x.Utsagn), S(l.Select(x => x.NyePerKategori)), S(l.Select(x => x.Utfall)), S(l.Select(x => x.IkkeLastetPerArsak)),
            S(l.Select(x => x.AktorerPerStatus)), l.Aggregate(new Treffidentitet(), (a, b) => a + b.Aktoridentitet),
            N(x => x.KiInputTokens), N(x => x.KiOutputTokens), N(x => x.KiKastedeRader));
    }
}

/// <summary>Én lov: rettskildene (loven og forskriftene med hjemmel i den), summene per lag, aktørene som ikke kunne løses, og maskinreglene.</summary>
public sealed record KiSveipLov(string Eli, string Tittel, Guid? RettskildeId, string? Feil, IReadOnlyList<KiSveipKilde> Kilder, KiSveipLag Monster,
    KiSveipLag Ki, IReadOnlyList<KiSveipUloest> UloesteAktorer, KiSveipRegler? Regler)
{
    /// <summary>Forskrifter med hjemmel i loven og i minst én annen lov, som ikke er kjørt (docs/37 §6: en forskrift med flere hjemmelslover teller
    /// bare for den delen som bygger på loven, og den delen kan ikke avgjøres uten å gjette). Med <c>flereHjemmelslover</c> er de med i <see cref="Kilder"/>.</summary>
    public IReadOnlyList<string> UtelattFlereHjemmelslover { get; init; } = [];

    /// <summary>KI-aktørsveipet (docs/33 §5.23) avgrenset til lovens kilder, alltid som tørrkjøring: navnene per klasse (a–e). Det fulle sveipet over
    /// korpuset er det som skriver; et avgrenset sveip ser ikke alle kildene B2, C og E8–E11 bygger på.</summary>
    public IReadOnlyDictionary<string, int>? AktorsveipNavnPerKlasse { get; init; }
    public IReadOnlyList<KiAktorNavn>? AktorsveipNyeEllerUtgatte { get; init; }
}

/// <summary>En tekstform på aktørplass som ikke ble løst opp, summert over lovens rettskilder (lag, status og årsak).</summary>
public sealed record KiSveipUloest(string Tekstform, string Lag, string? Status, string Arsak, int Utsagn, int Rettskilder);

/// <summary>Hjemmelsstatus (#472) og funnreglene (#429, #472 PR 2) avgrenset til lovens rettskilder. Kalles gjennom tjenestene, uendret.</summary>
public sealed record KiSveipRegler(IReadOnlyDictionary<string, int>? HjemmelsstatusPerStatus, int? Hjemmelsrader, int? FunnHjemmelOpphevetNye,
    int? FunnHjemmelOpphevetForeslatt, int FunnUtgattAktorNye, int FunnUtgattAktorForeslatt);

public sealed record KiSveipRapport(bool Skrevet, bool KiKall, string Utdatamappe, IReadOnlyList<PrioritertLovValg> Utvalg, IReadOnlyList<KiSveipLov> Lover)
{
    public string Bruk { get; init; } = KiSveipPrioriterteTjeneste.Bruk;
}

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] Kjører de eksisterende sveipene på de prioriterte lovene: strukturforslagene fra mønsterlaget og
/// KI-laget for loven og hver gjeldende forskrift med hjemmel i den (samme laster som pilotene #375/#418, docs/33 §5.3), med aktørklassifiseringen
/// og taggingen lasteren gjør (§5.7, #385 AC3), og deretter hjemmelsstatus og funnreglene avgrenset til de samme kildene.
/// <para>
/// <b>Tørrkjøring er standard.</b> Uten <c>skriv</c> kjøres alt i én transaksjon som rulles tilbake, og maskinreglene kalles med sin egen
/// tørrkjøring. Rapporten viser da nøyaktig hva skrivingen ville gjort. <b>Idempotent:</b> lasteren lager ingen rad som finnes (forslag, godkjent
/// eller avvist), og maskinreglene er idempotente.
/// </para>
/// <para>
/// <b>KI-utdataene er lagret.</b> KI-laget er ikke deterministisk (docs/33 §5.3), og presisjonen er målt på det som ble skrevet i kaldkjøringen. Derfor
/// leser kjøringen KI-dokumentet per rettskilde fra <c>data/fasit/strukturmodell/ki-sveip-prioriterte/ki-utdata/</c> (fasit-formatet, samme som
/// <c>ki-utdata/</c> for #308). Bare med <c>kiKall</c> kalles KI for en kilde som mangler fil, og svaret lagres. Et lagret utsagn lastes bare når
/// eId-en finnes og sitatet står ordrett i den gjeldende noden; ellers telles det som foreldet (teksten er endret siden kaldkjøringen) og gjettes
/// ikke inn (CLAUDE.md §8).
/// </para>
/// </summary>
public sealed partial class KiSveipPrioriterteTjeneste(RegelIdeDbContext db, StrukturforslagTjeneste laster, HjemmelsstatusRegel hjemmelsstatus,
    UtgattAktorFunnregel utgattAktor, HjemmelOpphevetFunnregel hjemmelOpphevet, KiAktorsveipTjeneste aktorsveip)
{
    public const string Bruk = "KI-sveipene på de prioriterte lovene (prosjekteierens avgjørelse 2026-12-08, docs/37 §10). Skriver bare maskinelle "
        + "forslag (maskinelt_foreslatt), som vises i KI-sporet med målt presisjon. Forvaltningsdatabasens lovliste er bare prioriteringen, aldri hjemmel.";

    /// <summary>
    /// [LÅST, prosjekteierens avgjørelse 2026-12-08] De fem øverste lovene i prioriteringen (docs/37 §10.1), etter at lovene som alt er godt dekket
    /// er tatt ut: barnehageloven og de fem fasitlovene. Domstolloven (rang 3) er en fasitlov. Tallene er fra lovlistene lest 2026-12-08 (Sikt,
    /// Forvaltningsdatabasen) og navnesøket i korpuset. 0 av de koblede aktørene hadde en kobling i DigRett til noen av dem.
    /// </summary>
    public static readonly IReadOnlyList<PrioritertLovValg> Utvalg =
    [
        new(1, "https://lovdata.no/eli/lov/1994/08/05/55/nor", "smittevernloven", 16, 14, 127,
            "Rang 1. Helsedirektoratet, Folkehelseinstituttet, Statens helsetilsyn, Mattilsynet og ti statsforvaltere står i loven; 0 kanter i loven og 47 forskrifter"),
        new(2, "https://lovdata.no/eli/lov/1997/06/13/55/nor", "serveringsloven", 13, 13, 16,
            "Rang 2. Arbeidstilsynet, Diskrimineringsnemnda, Mattilsynet og ti statsforvaltere; 0 kanter"),
        new(3, "https://lovdata.no/eli/lov/1984/06/08/58/nor", "konkursloven", 14, 12, 16,
            "Rang 4 (domstolloven på rang 3 er fasitlov). Finanstilsynet, Norges Bank og ti statsforvaltere; 0 kanter"),
        new(4, "https://lovdata.no/eli/lov/1991/07/04/47/nor", "ekteskapsloven", 12, 11, 251,
            "Rang 5. Ti statsforvaltere (25 ledd med «statsforvalteren») og Registerenheten i Brønnøysund; 1 kant"),
        new(5, "https://lovdata.no/eli/lov/1981/04/08/7/nor", "barnelova", 13, 11, 99,
            "Rang 6. Arbeids- og velferdsetaten og ti statsforvaltere; 0 kanter"),
    ];

    /// <summary>Filnavnet for KI-utdataene til en rettskilde: «lov-1994-08-05-55.json». Uten gjenkjennelig ELI: null (kilden får ingen KI-fil).</summary>
    public static string? Filnavn(string? eli)
    {
        var m = Regex.Match(eli ?? "", @"/eli/(lov|forskrift)/(\d{4})/(\d{2})/(\d{2})(?:/([0-9A-Za-z\-]+))?/", RegexOptions.CultureInvariant);
        if (!m.Success) return null;
        return $"{m.Groups[1].Value}-{m.Groups[2].Value}-{m.Groups[3].Value}-{m.Groups[4].Value}"
               + (m.Groups[5].Success ? "-" + m.Groups[5].Value : "") + ".json";
    }

    /// <summary>
    /// [Ny, prosjekteierens avgjørelse 2026-12-08] Tillegget til oppdagelseskilden for KI-forslagene fra dette sveipet: «ki:&lt;modell&gt;:prioriterte-lover».
    /// Presisjonsregisteret slår opp lengste prefiks (<see cref="Presisjonsregister.SlaOpp"/>), så KI-sporet viser juristmålingen av akkurat disse
    /// forslagene, ikke fasitmålingen fra #308 (samme modell, andre lover og en eldre instruks). Formen er innenfor «ki:&lt;modell&gt;» (docs/33 §4.3).
    /// Mønsterlaget beholder «monster:&lt;id&gt;»: vokabularet er lukket, og hver regel har sin egen måling.
    /// </summary>
    public const string KiKildeSuffiks = ":prioriterte-lover";

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Et lagret utsagn lastes bare når eId-en finnes i grunnlaget og sitatet står ordrett i noden (CLAUDE.md §8). Ren funksjon.</summary>
    public static (Strukturdokument Dokument, int Foreldet) FiltrerMotNoder(Strukturdokument dok, Strukturkonverteringsgrunnlag grunnlag)
    {
        var tekst = grunnlag.Noder.GroupBy(n => n.Eid, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Tekst ?? "", StringComparer.Ordinal);
        var beholdt = dok.Utsagn.Where(u => tekst.TryGetValue(u.Eid, out var t) && !string.IsNullOrEmpty(u.Sitat) && t.Contains(u.Sitat, StringComparison.Ordinal))
            .ToList();
        return (dok with { Utsagn = beholdt }, dok.Utsagn.Count - beholdt.Count);
    }

    public async Task<KiSveipRapport> KjorAsync(IReadOnlyList<string> lovEli, bool skriv, string utdatamappe, string bruker, KiStrukturkonverterer? ki,
        bool lesLovtidend, bool ikkeKlassifisertGirFunn, CancellationToken ct = default, bool flereHjemmelslover = false, bool medAktorsveip = true)
    {
        // Tørrkjøring: én transaksjon som rulles tilbake. Skriving: ingen ytre transaksjon, fordi hjemmelsstatusen åpner sin egen når den skriver.
        await using var tx = !skriv && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        var lover = new List<KiSveipLov>();
        foreach (var eli in lovEli)
        {
            lover.Add(await KjorLovAsync(eli, skriv, utdatamappe, bruker, ki, lesLovtidend, ikkeKlassifisertGirFunn, flereHjemmelslover, medAktorsveip, ct));
        }
        if (tx is not null) await tx.RollbackAsync(ct);
        return new KiSveipRapport(skriv, ki is not null, utdatamappe, Utvalg.Where(u => lovEli.Contains(u.Eli)).ToList(), lover);
    }

    private async Task<KiSveipLov> KjorLovAsync(string eli, bool skriv, string utdatamappe, string bruker, KiStrukturkonverterer? ki,
        bool lesLovtidend, bool ikkeKlassifisertGirFunn, bool flereHjemmelslover, bool medAktorsveip, CancellationToken ct)
    {
        var tomt = KiSveipLag.Sum([]);
        var treff = await db.Rettskilder.AsNoTracking()
            .Where(r => r.Eli == eli && r.Kildetype == "Lov" && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende")
            .Select(r => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel }).ToListAsync(ct);
        if (treff.Count != 1)
        {
            return new KiSveipLov(eli, "", null, treff.Count == 0 ? "Ingen gjeldende primær lov med denne ELI-en." : $"{treff.Count} gjeldende lover med samme ELI.",
                [], tomt, tomt, [], null);
        }
        var lov = treff[0];
        // Forskriftene med hjemmel i loven: gjeldende, primære og ikke rene endringsvedtak (de har ingen struktur å foreslå, docs/33 §5.22).
        var forskrifter = await db.RettskildeHjemler.AsNoTracking().Where(h => h.HjemmelRettskildeId == lov.Id)
            .Join(db.Rettskilder.AsNoTracking(), h => h.RettskildeId, r => r.Id, (h, r) => r)
            .Where(r => r.Kildetype == "Forskrift" && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende" && r.RentEndringsvedtak != true)
            .Select(r => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel, r.Eli }).Distinct().ToListAsync(ct);
        // Antall hjemmelslover per forskrift. [LÅST, docs/37 §6] Standard er bare forskrifter med loven som eneste hjemmelslov.
        var fIder = forskrifter.Select(f => f.Id).ToList();
        var hjemmelslover = (await db.RettskildeHjemler.AsNoTracking().Where(h => fIder.Contains(h.RettskildeId))
                .Join(db.Rettskilder.AsNoTracking().Where(r => r.Kildetype == "Lov"), h => h.HjemmelRettskildeId, r => r.Id, (h, r) => new { h.RettskildeId, r.Id })
                .Distinct().ToListAsync(ct))
            .GroupBy(x => x.RettskildeId).ToDictionary(g => g.Key, g => g.Count());
        var utelatt = flereHjemmelslover ? [] : forskrifter.Where(f => hjemmelslover.GetValueOrDefault(f.Id) > 1).ToList();
        forskrifter = forskrifter.Except(utelatt).ToList();
        var kilder = new[] { (lov.Id, lov.Tittel, Eli: (string?)eli) }
            .Concat(forskrifter.OrderBy(f => f.Eli, StringComparer.Ordinal).Select(f => (f.Id, f.Tittel, Eli: f.Eli))).ToList();

        var resultat = new List<KiSveipKilde>();
        var uloest = new List<(string Tekstform, string Lag, string? Status, string Arsak, int Utsagn, Guid Kilde)>();
        foreach (var (id, tittel, keli) in kilder)
        {
            var grunnlag = await laster.ByggGrunnlagAsync(id, ct);
            if (grunnlag.Noder.Count == 0)
            {
                resultat.Add(new KiSveipKilde(id, tittel, keli, 0, null, null, "ingen noder", 0));
                continue;
            }
            var monster = await laster.LastAsync(id, new MonsterStrukturkonverterer().Konverter(grunnlag), "monster", "monster:ukjent", bruker, ct);
            uloest.AddRange(monster.UloesteAktorer.Select(u => (u.Tekstform, "monster", u.Status, u.Arsak, u.AntallUtsagn, id)));

            KiSveipLag? kiLag = null;
            var foreldet = 0;
            string kilde;
            var fil = Filnavn(keli) is { } f ? Path.Combine(utdatamappe, f) : null;
            Strukturdokument? dok = null;
            KiStrukturkonverteringsresultat? kjort = null;
            if (fil is not null && File.Exists(fil))
            {
                dok = JsonSerializer.Deserialize<Strukturdokument>(await File.ReadAllTextAsync(fil, ct))
                      ?? throw new InvalidOperationException($"{fil} er tom.");
                kilde = "lagret";
            }
            else if (ki is not null && fil is not null)
            {
                kjort = await ki.KonverterMedRapportAsync(grunnlag, ct);
                dok = kjort.Dokument;
                Directory.CreateDirectory(utdatamappe);
                await File.WriteAllTextAsync(fil, JsonSerializer.Serialize(dok, Json), ct);
                kilde = "nytt kall";
            }
            else kilde = fil is null ? "ingen ELI" : "mangler";
            if (dok is not null)
            {
                (dok, foreldet) = FiltrerMotNoder(dok, grunnlag);
                var standard = (dok.Utsagn.Select(u => u.Oppdagelseskilde).FirstOrDefault(o => o is not null) ?? "ki:ukjent") + KiKildeSuffiks;
                dok = dok with { Utsagn = dok.Utsagn.Select(u => u with { Oppdagelseskilde = u.Oppdagelseskilde is { } o ? o + KiKildeSuffiks : standard }).ToList() };
                var r = await laster.LastAsync(id, dok, "ki", standard, bruker, ct);
                if (kjort is not null) r = r with { KiInputTokens = kjort.InputTokens, KiOutputTokens = kjort.OutputTokens, KiKastedeRader = kjort.Kastet.Count };
                kiLag = KiSveipLag.Fra(r);
                uloest.AddRange(r.UloesteAktorer.Select(u => (u.Tekstform, "ki", u.Status, u.Arsak, u.AntallUtsagn, id)));
            }
            resultat.Add(new KiSveipKilde(id, tittel, keli, grunnlag.Noder.Count, KiSveipLag.Fra(monster), kiLag, kilde, foreldet));
        }

        // Hjemmelsstatus og funnreglene, avgrenset til lovens kilder. Tjenestene kalles uendret (#503/#504 eier koden).
        var forskriftIder = forskrifter.Select(f => f.Id).ToList();
        HjemmelsstatusRapport? hs = null;
        HjemmelOpphevetRapport? ho = null;
        if (forskriftIder.Count > 0)
        {
            hs = await hjemmelsstatus.KjorAsync(skriv, bruker, lesLovtidend, medRader: false, forskriftIder, ct);
            ho = await hjemmelOpphevet.KjorAsync(skriv, bruker, ikkeKlassifisertGirFunn, forskriftIder, medRader: false, ct);
        }
        var ua = await utgattAktor.KjorAsync(skriv, bruker, kilder.Select(k => k.Id).ToList(), medRader: false, ct);
        // KI-aktørsveipet avgrenset til kildene: alltid tørrkjøring (se AktorsveipNavnPerKlasse).
        var sveip = medAktorsveip ? await aktorsveip.KjorAsync(skriv: false, bruker, ct, 1, kilder.Select(k => k.Id).ToList()) : null;

        return new KiSveipLov(eli, lov.Tittel, lov.Id, null, resultat,
            KiSveipLag.Sum(resultat.Where(k => k.Monster is not null).Select(k => k.Monster!)),
            KiSveipLag.Sum(resultat.Where(k => k.Ki is not null).Select(k => k.Ki!)),
            uloest.GroupBy(u => (u.Tekstform, u.Lag, u.Status, u.Arsak))
                .Select(g => new KiSveipUloest(g.Key.Tekstform, g.Key.Lag, g.Key.Status, g.Key.Arsak, g.Sum(x => x.Utsagn), g.Select(x => x.Kilde).Distinct().Count()))
                .OrderByDescending(u => u.Utsagn).ThenBy(u => u.Tekstform, StringComparer.Ordinal).ToList(),
            new KiSveipRegler(hs?.PerStatus, hs?.Hjemmelsrader, ho?.Nye, ho?.Foreslatt, ua.Nye, ua.Foreslatt))
        {
            UtelattFlereHjemmelslover = utelatt.Select(f => $"{f.Tittel} ({hjemmelslover[f.Id]} hjemmelslover)").OrderBy(x => x, StringComparer.Ordinal).ToList(),
            AktorsveipNavnPerKlasse = sveip?.NavnPerKlasse,
            AktorsveipNyeEllerUtgatte = sveip is null ? null : sveip.Nye.Concat(sveip.Utgatte).ToList(),
        };
    }
}

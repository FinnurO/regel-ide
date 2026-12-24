namespace RegelIde.Data;

/// <summary>
/// [Ny 2026-12-24, k5-08 i docs/40 §9] Avgjør hvilken kommune et kommuneskjema tilhører når to kommuner har samme navn.
/// <para>
/// **Årsaken til Herøy-feilen.** Skrapeskriptet (<c>data/kilder/kommune-skraping/kommuner_hovedscript.py</c>, <c>process_commune</c>) lager
/// domenet av kommunenavnet: «HERØY KOMMUNE» → <c>heroy</c> → <c>skjema.heroy.kommune.no</c>. Begge Herøy-kommunene fikk derfor de samme 76
/// skjemaene, hver under sitt eget organisasjonsnummer (<c>872417982::url</c> og <c>964978840::url</c> i <see cref="EksternKildeEntitet"/>).
/// <see cref="EksternTjenestelisteHandlingSeed"/> koblet eksakt på organisasjonsnummeret i kilden og ga Herøy i Nordland en handling for
/// hvert av dem. <see cref="KommuneskjemaDomeneretting"/> rettet dataene, men en ny kobling laget handlingene på nytt. De navnebaserte
/// oppslagene i <c>kommuner_unntak.py</c> har samme svakhet (README-en der).
/// </para>
/// <para>
/// **Regelen.** For kommuner med samme navn i Enhetsregisteret er organisasjonsnummeret i kilden ikke bevis for hvem skjemaet tilhører,
/// fordi skriptet bare kjente navnet. Da avgjør domenet: den kommunen som har domenet som hjemmeside i Enhetsregisteret (feltet hjemmeside i
/// <c>Seed/brreg-kommuner.json</c>, hentet 2026-12-24), eier skjemaet. Ligger skjemaet på et domene ingen av navnebrødrene har som
/// hjemmeside (skjema.no, Acos, en nabokommune), er eieren uavklart, og skjemaet kobles ikke (CLAUDE.md §8). Kommuner uten navnebror
/// berøres ikke, heller ikke når skjemaet ligger på en nabokommunes domene: det er en uklarhet, ikke en datafeil (docs/40 §9).
/// </para>
/// <para>
/// Navnebrødre per 2026-12-24 (Enhetsregisteret, organisasjonsform KOMM): Herøy (872417982 Nordland, www.heroy-no.kommune.no; 964978840 Møre
/// og Romsdal, www.heroy.kommune.no) og Våler (871034222 Innlandet, www.vaaler-he.kommune.no; 959272581 Østfold, www.valer.kommune.no). Os,
/// Sande og Bø har hatt navnebrødre før kommunereformen 2020, men har det ikke lenger. Regelen leser registeret og gjelder derfor alle
/// kommuner med samme navn, også nye.
/// </para>
/// </summary>
public sealed class KommuneNavnebrodre
{
    public enum Utfall
    {
        /// <summary>Kommunen har ingen navnebror. Organisasjonsnummeret i kilden gjelder som før.</summary>
        IngenNavnebror,
        /// <summary>Domenet er kommunens egen hjemmeside.</summary>
        Egen,
        /// <summary>Domenet er hjemmesiden til en navnebror (<see cref="Avgjorelse.EierOrgnr"/>).</summary>
        Navnebrors,
        /// <summary>Kommunen har en navnebror, og domenet er ingen av deres hjemmeside.</summary>
        Uavklart,
    }

    public sealed record Avgjorelse(Utfall Utfall, string? EierOrgnr, string? Domene);

    private readonly Dictionary<string, string[]> _brodrePerOrgnr = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _eierPerDomene = new(StringComparer.OrdinalIgnoreCase);

    public KommuneNavnebrodre(IEnumerable<OmraderegisterKilder.BrregKommune> kommuner)
    {
        var liste = kommuner.ToList();
        foreach (var gruppe in liste.GroupBy(k => k.Navn.Trim().ToUpperInvariant()))
        {
            var orgnr = gruppe.Select(k => k.Organisasjonsnummer).Distinct().ToArray();
            if (orgnr.Length < 2) continue;
            foreach (var o in orgnr) _brodrePerOrgnr[o] = orgnr.Where(x => x != o).ToArray();
        }
        // Et domene som er oppgitt av mer enn én kommune, eier ingen av dem (ingen gjettet eier).
        foreach (var g in liste.Where(k => Basisdomene(k.Hjemmeside) is not null).GroupBy(k => Basisdomene(k.Hjemmeside)!, StringComparer.OrdinalIgnoreCase))
            if (g.Select(k => k.Organisasjonsnummer).Distinct().Count() == 1) _eierPerDomene[g.Key] = g.First().Organisasjonsnummer;
    }

    /// <summary>Fra <c>Seed/brreg-kommuner.json</c> ved siden av assemblyen. Null hvis fila mangler.</summary>
    public static KommuneNavnebrodre? FraStandardmappe(string? mappe = null) =>
        OmraderegisterKilder.LesBrregKommuner(mappe ?? OmraderegisterKilder.StandardMappe) is { } s ? new(s.Enheter) : null;

    /// <summary>De andre kommunene med samme navn som <paramref name="orgnr"/>. Tom hvis den ikke har noen.</summary>
    public IReadOnlyList<string> Navnebrodre(string orgnr) => _brodrePerOrgnr.GetValueOrDefault(orgnr) ?? [];

    /// <summary>
    /// Basisdomenet til en url eller en hjemmeside: «https://skjema.heroy.kommune.no/x» og «www.heroy.kommune.no/» gir begge
    /// «heroy.kommune.no». Under kommune.no er det tre ledd, ellers to («skjema.kf.no» → «kf.no»). Null når verten ikke kan leses.
    /// </summary>
    public static string? Basisdomene(string? urlEllerVert)
    {
        if (string.IsNullOrWhiteSpace(urlEllerVert)) return null;
        var s = urlEllerVert.Trim();
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host)) return null;
        var ledd = uri.Host.ToLowerInvariant().TrimEnd('.').Split('.');
        var antall = uri.Host.EndsWith(".kommune.no", StringComparison.OrdinalIgnoreCase) ? 3 : 2;
        return ledd.Length < antall ? null : string.Join('.', ledd[^antall..]);
    }

    /// <summary>Kommunen som har domenet som hjemmeside i Enhetsregisteret, når den er entydig.</summary>
    public string? Domeneeier(string? basisdomene) => basisdomene is null ? null : _eierPerDomene.GetValueOrDefault(basisdomene);

    /// <summary>Hvem skjemaet på <paramref name="url"/> tilhører, når kilden oppgir <paramref name="orgnr"/>. Se klassekommentaren.</summary>
    public Avgjorelse Avgjor(string orgnr, string? url)
    {
        var brodre = Navnebrodre(orgnr);
        var domene = Basisdomene(url);
        if (brodre.Count == 0) return new(Utfall.IngenNavnebror, orgnr, domene);
        var eier = Domeneeier(domene);
        if (eier == orgnr) return new(Utfall.Egen, orgnr, domene);
        if (eier is not null && brodre.Contains(eier)) return new(Utfall.Navnebrors, eier, domene);
        return new(Utfall.Uavklart, null, domene);
    }
}

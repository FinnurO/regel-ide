namespace RegelIde.Data;

/// <summary>Hva Enhetsregisteret sier om en enhets orgnr: aktive hovedenheter, hovedenheten et orgnr er underenhet av, og feil. Ingenting er
/// tolket.</summary>
public sealed record FdbRegisteroppslag(IReadOnlyList<BrregEnhet> AktiveHovedenheter, IReadOnlyList<(string Orgnr, string Hovedenhet, string Navn)> Underenheter,
    IReadOnlyList<string> Merknader, string? Feil);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10] Hvem en enhet i Forvaltningsdatabasen er hos oss, for klassene for enheter i gruppe og for etat og
/// hovedkontor (docs/37 §11.6 punkt 2 og 3). Reglene er de samme som for de statlige virksomhetene (<see cref="FdbStatligeRegler.Avstem"/>: A1, A2,
/// B1, C1–C9), med to tillegg:
/// <list type="bullet">
/// <item><b>A3 underenhet:</b> ingen aktør har enhetens orgnr, men orgnr er en underenhet i Enhetsregisteret, og hovedenheten er orgnr til nøyaktig én
/// aktør hos oss, og underenhetens navn begynner med aktørens registernavn. Forvaltningsdatabasen oppgir for eksempel Politidirektoratet med underenheten 982533767, som hører til 982531950 POLITIDIREKTORATET,
/// og Borgarting lagmannsrett med underenheten 974707128, som hører til 926721356. A3 går foran C3 og C4 (navnet treffer en aktør med et annet
/// orgnr), fordi registeret da forklarer hvorfor orgnr er ulike.</item>
/// <item><b>B2 uten orgnr</b> (når <c>utenOrgnrTillatt</c>: etat og hovedkontor, der prosjekteieren har avgjort at begge skal være aktører, og de
/// statlige virksomhetene etter juristrunden 2026-12-10): ingen treff hos oss, og
/// ingen av enhetens orgnr er en aktiv hovedenhet eller en underenhet i Enhetsregisteret (slettet eller mangler). Da opprettes aktøren uten orgnr,
/// med Forvaltningsdatabasens navn. Skattedirektoratet har 996250318, som er slettet i Enhetsregisteret.</item>
/// <item><b>B3 underenhet uten egen virksomhet</b> (når <c>fdbOrgnr</c> er gitt): orgnr er en underenhet av en hovedenhet som verken er en aktør
/// hos oss eller orgnr til en enhet i Forvaltningsdatabasen. Organiseringen i Forvaltningsdatabasen avgjør (prosjekteierens føring 2026-12-10):
/// den har enheten som egen virksomhet, og hovedenheten er ikke en enhet der. De samiske videregående skolene er underenheter av
/// 971578807 DE SAMISKE VIDEREGÅENDE SKOLER, KARASJOK OG KAUTOKEINO (organisasjonsledd under Kunnskapsdepartementet).</item>
/// </list>
/// C6 (samme aktør truffet av flere enheter) gjelder etter A3 også, så kontorene til én etat ikke blir etaten, og to enheter med samme nye
/// hovedenhet (B1) blir ikke to aktører.
/// </summary>
public static class FdbIdentitet
{
    public static readonly IReadOnlyDictionary<string, string> Regeltekster = new Dictionary<string, string>
    {
        ["A3"] = "a: ingen aktør har enhetens orgnr, men orgnr er en underenhet i Enhetsregisteret, hovedenheten er orgnr til nøyaktig én aktør hos oss, "
            + "og underenhetens navn begynner med aktørens registernavn.",
        ["B2"] = "b: ingen treff hos oss, og ingen av enhetens orgnr er en aktiv hovedenhet eller underenhet i Enhetsregisteret. Aktøren opprettes uten orgnr "
            + "med Forvaltningsdatabasens navn (etat og hovedkontor, og virksomhetene fra juristrunden: Husleietvistutvalget).",
        ["B3"] = "b: ingen treff hos oss, og enhetens orgnr er en underenhet av en hovedenhet som verken er en aktør hos oss eller en enhet i "
            + "Forvaltningsdatabasen. Forvaltningsdatabasen har enheten som egen virksomhet, så aktøren opprettes uten orgnr med Forvaltningsdatabasens "
            + "navn (de to samiske videregående skolene, under den felles hovedenheten 971578807).",
    };

    /// <summary>Første steg: <see cref="FdbStatligeRegler.Avstem"/>. Enhetene med utfall b, C3 eller C4 trenger et registeroppslag før
    /// <see cref="Fullfor"/>.</summary>
    public static bool TrengerOppslag(FdbAvstemming a) => a.Regel is "B1" or "C3" or "C4";

    /// <summary>
    /// Andre steg, med registeroppslagene (nøkkel: enhetens id). A3 går foran B1, C3 og C4; så B1 (nøyaktig én aktiv hovedenhet som ingen aktør har),
    /// C8 (flere), C9 (feil), B2 når <paramref name="utenOrgnrTillatt"/>, ellers C7. Til slutt C6 over alle a-ene.
    /// </summary>
    public static IReadOnlyList<FdbAvstemming> Fullfor(IReadOnlyList<FdbAvstemming> forste, IReadOnlyList<FdbKatalogaktor> katalog,
        IReadOnlyDictionary<int, FdbRegisteroppslag> oppslag, bool utenOrgnrTillatt, IReadOnlySet<string>? fdbOrgnr = null)
    {
        var perOrgnr = katalog.Where(k => k.Orgnr is not null).ToLookup(k => k.Orgnr!);
        var ut = new List<FdbAvstemming>();
        foreach (var a in forste)
        {
            if (!TrengerOppslag(a) || !oppslag.TryGetValue(a.Enhet.Id, out var o)) { ut.Add(a); continue; }
            // Underenheten må ha aktørens registernavn først i sitt eget navn («BORGARTING LAGMANNSRETT OSLO» under BORGARTING LAGMANNSRETT). Et
            // namsfogdkontor som er underenhet av et politidistrikt, er ikke politidistriktet.
            var mor = o.Underenheter.SelectMany(u => perOrgnr[u.Hovedenhet].Select(k => (u, k)))
                .Where(x => FdbStatligeRegler.Nokkel(x.u.Navn).StartsWith(FdbStatligeRegler.Nokkel(x.k.Navn[0]), StringComparison.Ordinal))
                .DistinctBy(x => x.k.Id).ToList();
            if (mor.Count == 1)
            {
                var (u, k) = mor[0];
                ut.Add(k.Nedlagt
                    ? a with { Utfall = "c", Regel = "C5", Grunn = $"{k.Visningsnavn} er nedlagt hos oss", AktorId = null, Aktor = null }
                    : a with { Utfall = "a", Regel = "A3", AktorId = k.Id, Aktor = k.Visningsnavn,
                        Grunn = $"orgnr {u.Orgnr} er underenheten {u.Navn} av {u.Hovedenhet} {k.Visningsnavn} i Enhetsregisteret" });
                continue;
            }
            if (mor.Count > 1)
            {
                ut.Add(a with { Utfall = "c", Regel = "C2", Grunn = "underenhet av flere aktører: " + string.Join(", ", mor.Select(x => x.k.Visningsnavn)) });
                continue;
            }
            if (a.Regel != "B1") { ut.Add(a); continue; } // C3 og C4 står når registeret ikke forklarer navnetreffet
            if (o.Feil is not null) { ut.Add(a with { Utfall = "c", Regel = "C9", Grunn = o.Feil }); continue; }
            var nye = o.AktiveHovedenheter.Where(e => !perOrgnr.Contains(e.Organisasjonsnummer)).ToList();
            if (nye.Count == 1)
            {
                ut.Add(a with { Regel = "B1", NyttOrgnr = nye[0].Organisasjonsnummer, Grunn = $"aktiv hovedenhet {nye[0].Organisasjonsnummer} {nye[0].Navn} ({nye[0].Organisasjonsform?.Kode}, sektor "
                    + $"{nye[0].InstitusjonellSektorkode?.Kode ?? "?"})" + (o.Merknader.Count > 0 ? "; " + string.Join("; ", o.Merknader) : "") });
            }
            else if (nye.Count > 1)
            {
                ut.Add(a with { Utfall = "c", Regel = "C8", Grunn = "aktive hovedenheter: " + string.Join(", ", nye.Select(e => $"{e.Organisasjonsnummer} {e.Navn}")) });
            }
            else if (o.Underenheter.Count > 0 && utenOrgnrTillatt && fdbOrgnr is not null && o.Underenheter.All(u => !fdbOrgnr.Contains(u.Hovedenhet)))
            {
                ut.Add(a with { Regel = "B3", Grunn = "orgnr er underenhet av en hovedenhet som verken er en aktør hos oss eller en enhet i Forvaltningsdatabasen: "
                    + string.Join(", ", o.Underenheter.Select(u => $"{u.Orgnr} {u.Navn} under {u.Hovedenhet}")) });
            }
            else if (o.Underenheter.Count > 0)
            {
                ut.Add(a with { Utfall = "c", Regel = "C7", Grunn = "underenhet, og hovedenheten er ingen aktør hos oss med et navn underenheten begynner med: "
                    + string.Join(", ", o.Underenheter.Select(u => $"{u.Orgnr} {u.Navn} under {u.Hovedenhet}"
                        + (perOrgnr[u.Hovedenhet].FirstOrDefault() is { } k ? $" ({k.Visningsnavn})" : "")) ) });
            }
            else if (utenOrgnrTillatt)
            {
                ut.Add(a with { Regel = "B2", Grunn = "ingen aktiv hovedenhet eller underenhet i Enhetsregisteret"
                    + (o.Merknader.Count > 0 ? ": " + string.Join("; ", o.Merknader) : (a.Enhet.AlleOrgnr.Count == 0 ? ": enheten har ikke orgnr" : "")) });
            }
            else
            {
                ut.Add(a with { Utfall = "c", Regel = "C7", Grunn = a.Enhet.AlleOrgnr.Count == 0 ? "enheten har ikke orgnr" : string.Join("; ", o.Merknader) });
            }
        }
        var flere = ut.Where(x => x.Utfall == "a").GroupBy(x => x.AktorId).Where(g => g.Count() > 1).SelectMany(g => g).ToHashSet();
        var sammeNye = ut.Where(x => x.Regel == "B1").GroupBy(x => x.NyttOrgnr).Where(g => g.Count() > 1).SelectMany(g => g).ToHashSet();
        return ut.Select(x => flere.Contains(x)
            ? x with { Utfall = "c", Regel = "C6", Grunn = $"{x.Aktor} treffes også av " + string.Join(", ", flere.Where(y => y.AktorId == x.AktorId && y != x)
                .Select(y => y.Enhet.Navn)), AktorId = null, Aktor = null, TrefferAktorId = x.AktorId }
            : sammeNye.Contains(x)
                ? x with { Utfall = "c", Regel = "C6", Grunn = $"hovedenheten {x.NyttOrgnr} treffes også av " + string.Join(", ", sammeNye
                    .Where(y => y.NyttOrgnr == x.NyttOrgnr && y != x).Select(y => y.Enhet.Navn)), NyttOrgnr = null }
                : x).ToList();
    }

    /// <summary>Slår opp enhetens orgnr i Enhetsregisteret: som hovedenhet, og som underenhet når det ikke er en hovedenhet.</summary>
    public static async Task<FdbRegisteroppslag> SlaOppAsync(BrregKlient brreg, IReadOnlyList<string> orgnr, CancellationToken ct)
    {
        var aktive = new List<BrregEnhet>();
        var under = new List<(string, string, string)>();
        var merknader = new List<string>();
        foreach (var o in orgnr)
        {
            var (e, feil) = await brreg.HentHovedenhetMedFeilAsync(o, ct);
            if (e is not null)
            {
                if (e.ErAktiv) aktive.Add(e); else merknader.Add($"{o} slettet {e.Slettedato}");
                continue;
            }
            if (!ErIkkeFunnet(feil)) return new([], [], merknader, $"{o}: {feil}");
            var (u, feilU) = await brreg.HentUnderenhetMedFeilAsync(o, ct);
            if (u is not null && u.ErAktiv && u.OverordnetEnhet is { } mor) under.Add((o, mor, u.Navn));
            else if (u is not null) merknader.Add($"{o} er en underenhet uten aktiv hovedenhet");
            else if (ErIkkeFunnet(feilU)) merknader.Add($"{o} finnes ikke i Enhetsregisteret");
            else return new([], [], merknader, $"{o}: {feilU}");
        }
        return new(aktive, under, merknader, null);
    }

    private static bool ErIkkeFunnet(string? feil) =>
        feil is not null && (feil.StartsWith("HTTP 404", StringComparison.Ordinal) || feil.StartsWith("HTTP 410", StringComparison.Ordinal));
}

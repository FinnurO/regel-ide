using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace RegelIde.Data;

/// <summary>
/// [Ny 2026-12-24] Prisen per million tokens når leverandøren ikke oppgir kostnaden selv. Leses fra
/// <c>RegelIde:KiAgent:PrisInnPerMTokens</c> og <c>RegelIde:KiAgent:PrisUtPerMTokens</c> (euro, punktum som desimaltegn). Erstatter den hardkodede
/// listeprisen for DeepSeek-V4-Flash (0,29/0,35 €/M, lest 2026-10-07), som ikke gjelder for <c>deepseek-ai/DeepSeek-V4.1-Flash-1017</c> med
/// <c>reasoning_effort</c> (#590). Er bare den ene satt, eller ingen, er prisen ukjent: da gjettes det ikke (CLAUDE.md §8).
/// </summary>
public sealed record KiPris(decimal InnPerMTokens, decimal UtPerMTokens)
{
    public const string InnNokkel = "RegelIde:KiAgent:PrisInnPerMTokens";
    public const string UtNokkel = "RegelIde:KiAgent:PrisUtPerMTokens";

    public static KiPris? FraKonfig(IConfiguration? konfig)
    {
        if (konfig is null) return null;
        return Les(konfig[InnNokkel]) is { } inn && Les(konfig[UtNokkel]) is { } ut ? new KiPris(inn, ut) : null;

        static decimal? Les(string? s) =>
            decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) && d >= 0 ? d : null;
    }

    public decimal Kostnad(long inn, long ut) => inn * InnPerMTokens / 1_000_000m + ut * UtPerMTokens / 1_000_000m;

    public string Beskrivelse => string.Create(CultureInfo.InvariantCulture,
        $"{InnPerMTokens} €/M inn og {UtPerMTokens} €/M ut (konfigurert i {InnNokkel} og {UtNokkel})");

    public static string Ukjent => $"Prisen er ukjent: leverandøren oppga ikke usage.cost, og {InnNokkel}/{UtNokkel} er ikke satt.";
}

/// <summary>
/// [Ny 2026-12-24] Summen av kostnaden for en serie KI-kall. For hvert kall gjelder, i denne rekkefølgen: kostnaden leverandøren oppga
/// (<see cref="KiSvar.KostnadEur"/>, <c>usage.cost</c> hos HostYourAI, i euro), ellers den konfigurerte prisen (<see cref="KiPris"/>) på
/// tokenene, ellers er kallet ukjent. Er ett kall ukjent, er summen ukjent (<see cref="Eur"/> er null). Trådsikker.
/// </summary>
public sealed class KiKostnadssum(KiPris? pris)
{
    private readonly object _lås = new();
    private decimal _sum;

    public int FraLeverandor { get; private set; }
    public int FraPris { get; private set; }
    public int Ukjente { get; private set; }

    public void Legg(long? inn, long? ut, decimal? kostnadFraLeverandor)
    {
        lock (_lås)
        {
            if (kostnadFraLeverandor is { } k) { _sum += k; FraLeverandor++; }
            else if (pris is not null && inn is not null && ut is not null) { _sum += pris.Kostnad(inn.Value, ut.Value); FraPris++; }
            else Ukjente++;
        }
    }

    public void Legg(KiSvar svar) => Legg(svar.InputTokens, svar.OutputTokens, svar.KostnadEur);

    /// <summary>Summen i euro, eller null når minst ett kall har ukjent kostnad.</summary>
    public decimal? Eur { get { lock (_lås) return Ukjente > 0 ? null : _sum; } }

    public string Grunnlag
    {
        get
        {
            lock (_lås)
            {
                var deler = new List<string>();
                if (FraLeverandor > 0) deler.Add($"{FraLeverandor} kall med kostnaden fra leverandøren (usage.cost)");
                if (FraPris > 0) deler.Add($"{FraPris} kall etter {pris!.Beskrivelse}");
                if (Ukjente > 0) deler.Add($"{Ukjente} kall med ukjent kostnad, så summen er ukjent. {KiPris.Ukjent}");
                return deler.Count == 0 ? "Ingen kall." : string.Join("; ", deler) + ".";
            }
        }
    }
}

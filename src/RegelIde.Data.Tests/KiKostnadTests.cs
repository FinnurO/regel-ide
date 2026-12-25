using Microsoft.Extensions.Configuration;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny 2026-12-24] KI-kostnaden:
/// <list type="bullet">
/// <item>Brukes kostnaden leverandøren oppgir (usage.cost) foran en konfigurert pris?</item>
/// <item>Faller den tilbake på RegelIde:KiAgent:PrisInnPerMTokens/PrisUtPerMTokens, og er den ukjent (null) uten noen av delene?</item>
/// <item>Bruker anslaget i skjemakoblingen snittet av leverandørens kostnad fra kallene som er gjort?</item>
/// </list>
/// Ren logikk, ingen database og ingen KI-kall.
/// </summary>
public class KiKostnadTests
{
    private static IConfiguration Konfig(string? inn, string? ut)
    {
        var v = new Dictionary<string, string?>();
        if (inn is not null) v[KiPris.InnNokkel] = inn;
        if (ut is not null) v[KiPris.UtNokkel] = ut;
        return new ConfigurationBuilder().AddInMemoryCollection(v).Build();
    }

    [Fact]
    public void Prisen_leses_fra_konfigurasjonen_bare_naar_begge_er_satt()
    {
        Assert.Equal(new KiPris(0.5m, 1.25m), KiPris.FraKonfig(Konfig("0.5", "1.25")));
        Assert.Null(KiPris.FraKonfig(Konfig("0.5", null)));
        Assert.Null(KiPris.FraKonfig(Konfig(null, null)));
        Assert.Null(KiPris.FraKonfig(Konfig("gratis", "1")));
        Assert.Null(KiPris.FraKonfig(Konfig("-1", "1")));
        Assert.Null(KiPris.FraKonfig(null));
        Assert.Equal(0.5m + 2.5m, new KiPris(0.5m, 1.25m).Kostnad(1_000_000, 2_000_000));
    }

    [Fact]
    public void Leverandorens_kostnad_brukes_foran_prisen_og_prisen_paa_kall_uten_den()
    {
        var sum = new KiKostnadssum(new KiPris(1m, 2m));
        sum.Legg(new KiSvar("[]", 1_000_000, 1_000_000, KostnadEur: 0.0123m)); // leverandøren: 0,0123, ikke 3 etter prisen
        sum.Legg(new KiSvar("[]", 500_000, 250_000));                            // prisen: 0,5 + 0,5
        Assert.Equal(1.0123m, sum.Eur);
        Assert.Equal(1, sum.FraLeverandor);
        Assert.Equal(1, sum.FraPris);
        Assert.Contains("usage.cost", sum.Grunnlag);
    }

    [Fact]
    public void Uten_kostnad_fra_leverandoren_og_uten_pris_er_summen_ukjent()
    {
        var sum = new KiKostnadssum(null);
        sum.Legg(new KiSvar("[]", 10, 10, KostnadEur: 0.01m));
        sum.Legg(new KiSvar("[]", 10, 10));
        Assert.Null(sum.Eur);
        Assert.Equal(1, sum.Ukjente);
        Assert.Contains("ukjent", sum.Grunnlag);
        Assert.Equal(0m, new KiKostnadssum(null).Eur); // ingen kall koster ingenting
    }

    [Fact]
    public void Prisen_brukes_ikke_paa_kall_uten_tokentall()
    {
        var sum = new KiKostnadssum(new KiPris(1m, 1m));
        sum.Legg(new KiSvar("[]", null, null));
        Assert.Null(sum.Eur);
    }

    [Fact]
    public void Skjemalageret_gir_snittet_av_leverandorens_kostnad_per_steg()
    {
        var mappe = Directory.CreateTempSubdirectory("ki-kostnad-").FullName;
        try
        {
            var lager = new SkjemaAktorHjemmelTjeneste.SkjemaKiLager(mappe);
            lager.LoggKall("A", 12, (2600, 1800, 0.002m));
            lager.LoggKall("A", 12, (2600, 1800, 0.004m));
            lager.LoggKall("A", 12, (2600, 1800, null));
            lager.LoggKall("B", 5, (9000, 900, null));
            lager.Lagre();
            var lest = new SkjemaAktorHjemmelTjeneste.SkjemaKiLager(mappe); // også etter lagring og ny lesing
            Assert.Equal(0.003m, lest.SnittKostnad("A"));
            Assert.Null(lest.SnittKostnad("B"));
            Assert.Null(lest.SnittKostnad("B2"));
        }
        finally { Directory.Delete(mappe, true); }
    }
}

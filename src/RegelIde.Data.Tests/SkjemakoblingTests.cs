namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, barnehagedemoen PR 3b] Reglene som foreslår kobling fra et kommunalt skjema til en mastertjeneste, med den ekte regelfila. Spørsmålene:
/// gir et entydig navn ett forslag med grunnlag? Blir et tvetydig skjema stående ukoblet? Er et tillatt par (redusert foreldrebetaling og gratis
/// kjernetid) to forslag? Holdes skole, SFO og miljørettet helsevern utenfor? Eksemplene er skjemanavn fra importen og fra juristrunden.
/// </summary>
public class SkjemakoblingTests
{
    private static readonly Skjemaregler Regler = Skjemaregler.Les(FinnRegelfil());

    private static string FinnRegelfil()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null)
        {
            var kandidat = Path.Combine(d.FullName, "data", "fasit", "tjenester", "barnehageloven-skjemaregler.json");
            if (File.Exists(kandidat)) return kandidat;
            d = d.Parent;
        }
        throw new FileNotFoundException("Fant ikke barnehageloven-skjemaregler.json.");
    }

    private static IReadOnlyList<string>? Tjenester(string navn, string? kategori = null) =>
        SkjemakoblingTjeneste.Vurder(Regler, navn, kategori)?.Treff.Select(t => t.Tjeneste).Distinct().Order().ToList();

    [Theory]
    [InlineData("Barnehageplass - søknad", "t01")]
    [InlineData("Barnehageplass - søknad om ny plass/endring", "t01")]
    [InlineData("Melding om behov for individuelt tilrettelagt barnehagetilbod for barn med nedsett funksjonsevne, jf Barnehagelova §37", "t06")]
    [InlineData("Barnehage – søknad om dispensasjon fra utdanningskravet i barnehageloven 25", "t11")]
    [InlineData("Tilbakemelding på førebels rapport - Tilsyn etter Lov om barnehager", "t14")]
    public void Entydig_navn_gir_ett_forslag_med_grunnlag(string navn, string tjeneste)
    {
        var v = SkjemakoblingTjeneste.Vurder(Regler, navn, null);
        Assert.NotNull(v);
        Assert.False(v.Tvetydig);
        var (t, grunnlag) = Assert.Single(v.Treff);
        Assert.Equal(tjeneste, t);
        Assert.Contains("Navnet inneholder", grunnlag);
    }

    [Fact]
    public void Redusert_foreldrebetaling_og_gratis_kjernetid_i_samme_skjema_er_et_tillatt_par()
    {
        Assert.Equal(["t03", "t04"], Tjenester("Barnehage - søknad om redusert foreldrebetaling/gratis kjernetid"));
        Assert.Equal(["t11", "t12"], Tjenester("Barnehage-søknad om mellombels dispensasjon frå utdanningskrav, norskkrav eller minimumsnorm"));
    }

    [Theory]
    [InlineData("Barnehage - søkje plass, endre, redusert foreldrebetaling")] // t01 og t03 er ikke et tillatt par
    public void Tvetydig_skjema_blir_ukoblet(string navn)
    {
        var v = SkjemakoblingTjeneste.Vurder(Regler, navn, null);
        Assert.NotNull(v);
        Assert.True(v.Tvetydig);
        Assert.Empty(v.Treff);
    }

    [Theory]
    [InlineData("Barnehage - søknad om lavere pris")] // «lavere pris» kan være t02, t03 eller t04: ingen regel, ikke gjettet
    [InlineData("Melding til barnehagemyndigheten")]
    [InlineData("Barnehage - søknad om godkjenning (barnehageloven)")] // etablering eller drift? ikke avgjort av navnet
    public void Skjema_uten_entydig_tjeneste_far_ingen_forslag(string navn) => Assert.Empty(Tjenester(navn)!);

    [Theory]
    [InlineData("SFO - søknad om redusert foreldrebetaling", "Barnehage og skule")]
    [InlineData("Skole/barnehage/skolefritidsordning - Søknad om godkjenning (helse og miljø)", null)]
    [InlineData("Søknad om skoleskyss", "Barnehage, skule")]
    [InlineData("Høring - forskrift om satser for tilskudd til private barnehager", null)]
    public void Skole_SFO_miljorettet_helsevern_og_horinger_holdes_utenfor(string navn, string? kategori)
    {
        var t = Tjenester(navn, kategori);
        Assert.True(t is null || t.Count == 0, $"{navn}: {string.Join(",", t ?? [])}");
    }

    /// <summary>[Ny, avgjørelsesrunden 2026-12-26, #600] Mønstrene som ga en annen master enn kommunemasterreglene, og som modelleren og to
    /// juristagenter avgjorde: skyss er egen vedtakstype (bhl. § 36 tredje ledd, bhg-skyss), samlesider for plass er ikke spesialpedagogisk hjelp,
    /// refusjon til private barnehager er ikke foreldrenes søknad (forskrift om foreldrebetaling § 3f), grunnbemanning er ikke pedagognormen,
    /// tilsyn med barn i fosterhjem er barnevern, og prissider og testskjema er ingen sak.</summary>
    [Theory]
    [InlineData("Skyss for barn med rett til spesialpedagogisk hjelp i barnehage - søknad", null)]
    [InlineData("Barnehage Søke eller endre plass, barnehagane, pris, barnehagerute, tilrettelegging og spesialpedagogisk hjelp", null)]
    [InlineData("Refusjon - Redusert foreldrebetaling og gratis kjernetid", null)]
    [InlineData("Rapport etter tilsyn med barn i fosterhjem", "Barnehage")]
    [InlineData("Hva koster barnehageplass?", null)]
    [InlineData("TEST - Tilrettelagt barnehagetilbud", null)]
    public void Avgjorte_feilmonstre_gir_ikke_forslag(string navn, string? kategori)
    {
        var t = Tjenester(navn, kategori);
        Assert.True(t is null || t.Count == 0, $"{navn}: {string.Join(",", t ?? [])}");
    }

    [Fact]
    public void Dispensasjon_fra_grunnbemanningen_er_ikke_pedagognormen() =>
        Assert.Equal(["t13"], Tjenester("Barnehage - søknad om midlertidig dispensasjon fra minimumsnorm for grunnbemanning"));
}

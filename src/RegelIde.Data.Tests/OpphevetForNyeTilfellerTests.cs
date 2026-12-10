using Microsoft.EntityFrameworkCore;
using static RegelIde.Data.Tests.HjemmelsstatusTests;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, #503, prosjekteierens klarsignal 2026-12-08] «Opphevet for nye tilfeller». Eksempelet er arveavgiftsloven 1964, som lov 13. desember 2013
/// nr. 110 kap. I første ledd opphever med virkning bare for gaver og dødsfall fra 1. januar 2014 (M04 og M06 i #472 måling 2). Korpusene er bygget
/// med tilfeldige numre, som i <see cref="HjemmelsstatusTests"/>. Hver test er et spørsmål modellen skal kunne besvare (CLAUDE.md §0).
/// </summary>
[Collection(DataTestCollection.Navn)]
public class OpphevetForNyeTilfellerTests(EmbeddedPostgresFixture fixture)
{
    private const string NyeTilfeller =
        "Opphevelsen gis virkning for gaver som ytes 1. januar 2014 eller senere og arv etter dødsfall som skjer 1. januar 2014 eller senere.";

    private sealed record Arveavgift(RettskildeEntitet F, RettskildeEntitet L1964, RettskildeEntitet L2013);

    /// <summary>DEL/forskrift/2011-07-06-746: delegering etter arveavgiftsloven § 35 første ledd fjerde punktum. <paramref name="etter"/> er
    /// teksten etter opphevingssetningen i lov 2013 nr. 110 kap. I første ledd.</summary>
    private static async Task<Arveavgift> ByggAsync(Korpus k, string? etter = NyeTilfeller)
    {
        DateOnly d1964 = new(1964, 6, 19);
        int n1964 = Nr();
        var l1964 = await k.StubAsync("lov", d1964, n1964);
        var l2013 = await k.DokumentAsync("lov", new(2013, 12, 13), Nr(), "NL", "Lov om oppheving av arveavgiftsloven",
        [
            ("kap-I", null, null),
            ("kap-I/ledd-1", $"Lov {Ref(d1964, n1964)} om avgift på arv og visse gaver (arveavgiftsloven) oppheves.{(etter is null ? "" : " " + etter)}", null),
        ]);
        await k.EndrerAsync(l2013, l1964);
        var f = await k.DokumentAsync("forskrift", new(2011, 7, 6), Nr(), "DEL", "Delegering til skattekontoret etter arveavgiftsloven",
            [("ledd-1", "Myndigheten delegeres til skattekontoret.", null)],
            annetOm: $"Fastsatt av Skattedirektoratet 6. juli 2011 med hjemmel i lov {Ref(d1964, n1964)} om avgift på arv og visse gaver "
                + "(arveavgiftsloven) § 35 første ledd fjerde punktum.");
        await k.HjemlerAsync(f, (l1964, "§35"));
        return new Arveavgift(f, l1964, l2013);
    }

    private static async Task<HjemmelOpphevetRapport> FunnregelAsync(RegelIdeDbContext db, RettskildeEntitet f, bool skriv, bool nyeGirFunn,
        bool oppfrisk = false) =>
        await new HjemmelOpphevetFunnregel(db, new FunnTjeneste(db)).KjorAsync(skriv, "Test", true, [f.Id], medRader: true, oppfrisk: oppfrisk,
            nyeTilfellerGirFunn: nyeGirFunn);

    private static Task<FunnEntitet?> FunnAsync(RegelIdeDbContext db, RettskildeEntitet f) =>
        db.Funn.Include(x => x.Koblinger).Include(x => x.Vurderingspunkter)
            .FirstOrDefaultAsync(x => x.EksternNokkel == HjemmelOpphevetFunnregel.NokkelPrefiks + UtgattAktorFunnregel.EliKort(f.Eli!));

    [Fact]
    public async Task M04_Er_arveavgiftsloven_opphevet_for_nye_tilfeller_og_hvilke_setninger_viser_det()
    {
        await using var db = fixture.NyDbContext();
        var a = await ByggAsync(new Korpus(db));
        var rapport = await new HjemmelsstatusRegel(db).KjorAsync(skriv: true, "Test", lesLovtidend: false, forskriftIder: [a.F.Id]);
        Assert.Equal(1, rapport.PerStatus[Hjemmelsstatus.OpphevetForNyeTilfeller]);
        var (samlet, rader) = (await new HjemmelsstatusRegel(db).LesAsync(a.F.Id))!.Value;

        var r = Assert.Single(rader.Values);
        Assert.Equal((Hjemmelsstatus.OpphevetForNyeTilfeller, Hjemmelsstatus.E1, Hjemmelsstatus.Materiell), (r.Status, r.Bevistrinn, r.Rolle));
        Assert.Equal(a.L2013.Id, r.OpphevetAvRettskildeId);
        // Sitatet er begge setningene, ordrett og etter hverandre.
        Assert.EndsWith("(arveavgiftsloven) oppheves. " + NyeTilfeller, r.OpphevetAvSitat);
        Assert.Equal(Strukturkanter.Tekstfunn, r.Kunnskapsstatus);
        Assert.Null(r.VidereforingForm);

        // Samlet: opphevet for nye tilfeller, ikke «hjemmel opphevet», og fortolkning: at forskriften gjelder for de eldre tilfellene, er en slutning.
        Assert.Equal(Hjemmelsstatus.SamletOpphevetForNyeTilfeller, samlet.Status);
        Assert.Equal(Strukturkanter.Fortolkning, samlet.Kunnskapsstatus);
        Assert.Equal(HjemmelOpphevetFunnregel.UndertypeOpphevetForNyeTilfeller, HjemmelOpphevetFunnregel.Undertype(samlet));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Opphevelsen gis likevel virkning for arv etter dødsfall som skjedde før 1. januar 2014.")]
    [InlineData("Opphevingen gis også virkning for arv etter dødsfall som skjedde før 1. januar 2014.")]
    public async Task Gir_en_setning_som_utvider_opphevingen_eller_ingen_setning_opphevet_for_nye_tilfeller_Nei(string? etter)
    {
        await using var db = fixture.NyDbContext();
        var a = await ByggAsync(new Korpus(db), etter);
        await new HjemmelsstatusRegel(db).KjorAsync(skriv: true, "Test", lesLovtidend: false, forskriftIder: [a.F.Id]);
        var (samlet, rader) = (await new HjemmelsstatusRegel(db).LesAsync(a.F.Id))!.Value;
        var r = Assert.Single(rader.Values);
        Assert.Equal(Hjemmelsstatus.Opphevet, r.Status);
        Assert.DoesNotContain("virkning", r.OpphevetAvSitat);
        Assert.Equal(Hjemmelsstatus.SamletHjemmelOpphevet, samlet.Status);
    }

    [Fact]
    public void Leses_setningen_bare_nar_den_star_rett_etter_opphevingssetningen()
    {
        const string oppheving = "Lov 19. juni 1964 nr. 14 om avgift på arv og visse gaver (arveavgiftsloven) oppheves.";
        Assert.Equal(NyeTilfeller, Hjemmelstekstlesing.VirkningBareForNyeTilfeller($"{oppheving} {NyeTilfeller}", oppheving));
        Assert.Null(Hjemmelstekstlesing.VirkningBareForNyeTilfeller($"{oppheving} Loven trer i kraft straks. {NyeTilfeller}", oppheving));
        Assert.Null(Hjemmelstekstlesing.VirkningBareForNyeTilfeller($"{NyeTilfeller} {oppheving}", oppheving));
        const string nynorsk = "Opphevinga får berre verknad for saker som kjem inn etter 1. januar 2020.";
        Assert.Equal(nynorsk, Hjemmelstekstlesing.VirkningBareForNyeTilfeller($"{oppheving} {nynorsk}", oppheving));
    }

    [Fact]
    public void Hvordan_virker_opphevet_for_nye_tilfeller_pa_samlet_status_etter_svakeste_premiss()
    {
        HjemmelPremiss P(string status, string? rolle = Hjemmelsstatus.Materiell) =>
            new(Guid.NewGuid(), "lov", rolle, status, Strukturkanter.Tekstfunn, null);
        string Samlet(params HjemmelPremiss[] p) => HjemmelsstatusSamlet.Beregn(Guid.NewGuid(), _ => p).Status;

        // Bare den: opphevet for nye tilfeller.
        Assert.Equal(Hjemmelsstatus.SamletOpphevetForNyeTilfeller, Samlet(P(Hjemmelsstatus.OpphevetForNyeTilfeller)));
        // Med en aktiv hjemmel ved siden av: fortsatt opphevet for nye tilfeller. Om den andre bærer de nye tilfellene, er ikke lest (R6).
        Assert.Equal(Hjemmelsstatus.SamletOpphevetForNyeTilfeller, Samlet(P(Hjemmelsstatus.OpphevetForNyeTilfeller), P(Hjemmelsstatus.Aktiv)));
        // Med en som faller: den bærer de eldre tilfellene, så blandede hjemler, eller uavklart når rollen ikke er vurdert.
        Assert.Equal(Hjemmelsstatus.SamletBlandede, Samlet(P(Hjemmelsstatus.OpphevetForNyeTilfeller), P(Hjemmelsstatus.Opphevet)));
        Assert.Equal(Hjemmelsstatus.SamletUavklart, Samlet(P(Hjemmelsstatus.OpphevetForNyeTilfeller, null), P(Hjemmelsstatus.Opphevet)));
        // Ukjent går foran (den strenge varianten).
        Assert.Equal(Hjemmelsstatus.SamletUkjent, Samlet(P(Hjemmelsstatus.OpphevetForNyeTilfeller), P(Hjemmelsstatus.Ukjent)));

        // Arv: en forskrift som bygger på en forskrift som er opphevet for nye tilfeller, er det også (rekursjonen).
        Guid barn = Guid.NewGuid(), forelder = Guid.NewGuid();
        var rader = new Dictionary<Guid, IReadOnlyList<HjemmelPremiss>>
        {
            [forelder] = [P(Hjemmelsstatus.OpphevetForNyeTilfeller)],
            [barn] = [new(Guid.NewGuid(), "forskrift", null, Hjemmelsstatus.Aktiv, Strukturkanter.Normalisering, forelder)],
        };
        var s = HjemmelsstatusSamlet.Beregn(barn, id => rader.GetValueOrDefault(id));
        Assert.Equal(Hjemmelsstatus.SamletOpphevetForNyeTilfeller, s.Status);
        Assert.Equal(Hjemmelsstatus.OpphevetForNyeTilfeller, Assert.Single(s.Premisser).Status);
    }

    [Fact]
    public async Task Gir_opphevet_for_nye_tilfeller_funn_bare_nar_bryteren_er_pa_og_rorer_bryteren_lagrede_funn_Nei()
    {
        await using var db = fixture.NyDbContext();
        var a = await ByggAsync(new Korpus(db));
        await new HjemmelsstatusRegel(db).KjorAsync(skriv: true, "Test", lesLovtidend: false, forskriftIder: [a.F.Id]);

        // Standard er på (prosjekteierens avgjørelse 2026-12-08, #503 (a)).
        Assert.True(HjemmelOpphevetFunnregel.StandardOpphevetForNyeTilfellerGirFunn);

        // Bryteren av: ingen funn, og forskriften telles som holdt tilbake.
        var av = await FunnregelAsync(db, a.F, skriv: true, nyeGirFunn: false);
        Assert.Equal((0, 1, 1, false), (av.Nye, av.OpphevetForNyeTilfeller, av.NyeTilfellerHoldtTilbake, av.OpphevetForNyeTilfellerGirFunn));
        Assert.Equal(HjemmelOpphevetFunnregel.UtfallNyeTilfellerIkkeAvgjort, Assert.Single(av.Rader!).Utfall);
        Assert.Null(await FunnAsync(db, a.F));

        // Bryteren på: funn med egen undertype, uten «mulig bortfalt» og uten punktet «Ny hjemmel».
        var pa = await FunnregelAsync(db, a.F, skriv: true, nyeGirFunn: true);
        Assert.Equal((1, 0), (pa.Nye, pa.NyeTilfellerHoldtTilbake));
        var funn = (await FunnAsync(db, a.F))!;
        Assert.Equal(HjemmelOpphevetFunnregel.UndertypeOpphevetForNyeTilfeller, funn.Undertype);
        Assert.StartsWith("Hjemmel opphevet for nye tilfeller:", funn.Tittel);
        Assert.Contains("gjelder loven etter ordlyden fortsatt", funn.Beskrivelse);
        Assert.Contains("virkning også for noen eldre tilfeller", funn.Beskrivelse);
        Assert.Contains(NyeTilfeller, funn.Beskrivelse);
        Assert.DoesNotContain("i utgangspunktet uten rettslig virkning", funn.Beskrivelse);
        Assert.Contains(funn.Koblinger, k => k.Rolle == Funn.OpphevendeBestemmelse && k.RettskildeEli == a.L2013.Eli);
        Assert.Null(FunnTjeneste.MuligBortfaltVises(funn));
        Assert.DoesNotContain(await new FunnTjeneste(db).PremissmanglerAsync(funn), m => m.StartsWith(FunnTjeneste.NyHjemmelMangelStart));

        // Bryteren av igjen: det lagrede funnet røres ikke (ikke forklart bort) og telles uten grunnlag, som for bryteren for #446.
        var igjen = await FunnregelAsync(db, a.F, skriv: true, nyeGirFunn: false, oppfrisk: true);
        Assert.Equal((0, 0, 1), (igjen.ForklaresBort, igjen.Oppfrisket, igjen.UtenGrunnlag));
        Assert.Equal(Funn.Oppdaget, (await FunnAsync(db, a.F))!.Status);
    }
}

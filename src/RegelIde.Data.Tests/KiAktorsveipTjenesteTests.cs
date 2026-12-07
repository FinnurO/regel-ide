using System.Net;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Sveipet mot testbasen med et stubbet Enhetsregister. Spørsmålene: skriver
/// tørrkjøringen ingenting? Blir et navn med ett eksakt treff i offentlig forvaltning en aktør som bare er maskinelt foreslått, med lovens
/// skrivemåte som gjeldende navneform og hjemmel der navnet står? Er sveipet idempotent (andre kjøring skriver ingenting)? Avvises ventende
/// navnekandidater for et register av maskinen (behandlet_av NULL)?
/// <para>Testbasen er delt, så sveipet avgrenses til testens egen rettskilde (<c>bareRettskilder</c>), og navnene er oppdiktet.</para>
/// </summary>
[Collection(DataTestCollection.Navn)]
public class KiAktorsveipTjenesteTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public KiAktorsveipTjenesteTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>Bare søket på «Prøvedirektoratet» gir et treff; alt annet er tomt eller 404.</summary>
    private sealed class StubHandler(string orgnr) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = Uri.UnescapeDataString(request.RequestUri!.ToString());
            if (url.Contains("navn=Prøvedirektoratet"))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($$"""
                        { "_embedded": { "enheter": [
                          { "organisasjonsnummer": "{{orgnr}}", "navn": "PRØVEDIREKTORATET", "organisasjonsform": { "kode": "ORGL", "beskrivelse": "Organisasjonsledd" },
                            "institusjonellSektorkode": { "kode": "6100", "beskrivelse": "Statsforvaltningen" }, "historiskeNavn": [] },
                          { "organisasjonsnummer": "800000002", "navn": "NTL PRØVEDIREKTORATET", "organisasjonsform": { "kode": "FLI", "beskrivelse": "Forening" },
                            "institusjonellSektorkode": { "kode": "7000", "beskrivelse": "Ideelle organisasjoner" } } ] } }
                        """),
                });
            }
            if (url.Contains("/enheter?")) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}") });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{}") });
        }
    }

    [Fact]
    public async Task Ny_aktor_blir_maskinelt_forslag_og_andre_kjoring_skriver_ingenting()
    {
        KiAktorsveipTjeneste.Pause = TimeSpan.Zero;
        KiAktorsveipTjeneste.TomCache();
        await using var db = _fixture.NyDbContext();
        var orgnr = "8" + Random.Shared.Next(10_000_000, 99_999_999);
        var kilde = new RettskildeEntitet
        {
            Id = Guid.NewGuid(), Doctype = "doc", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "primaer", AknXml = "<akomaNtoso/>", Tittel = "Prøvelov for aktørsveipet",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Rettskilder.Add(kilde);
        db.RettskildeNoder.Add(new RettskildeNodeEntitet
        {
            Id = Guid.NewGuid(), RettskildeId = kilde.Id, Eid = "§1/ledd-1", KildeId = "ledd-1", NodeType = "ledd", Sorteringsrekkefolge = 0,
            Tekst = "Prøvedirektoratet fører tilsyn etter loven. Opplysningene føres i Prøveregisteret.",
        });
        db.RettskildeNoder.Add(new RettskildeNodeEntitet
        {
            Id = Guid.NewGuid(), RettskildeId = kilde.Id, Eid = "§2/ledd-1", KildeId = "ledd-1", NodeType = "ledd", Sorteringsrekkefolge = 1,
            Tekst = "Vedtak etter § 1 kan påklages til departementet. Prøvedirektoratets vedtak er bindende.",
        });
        // [Ny, oppfølgeren 2026-12-07] B2 og C2: et organ loven oppretter, og en sammenslåing med en kjent etterfølger.
        var etterfolger = new Virksomhet { Id = Guid.NewGuid(), Navn = "Prøveetaten" + orgnr, Organisasjonsnummer = "9" + orgnr[1..] };
        db.Virksomheter.Add(etterfolger);
        db.RettskildeNoder.Add(new RettskildeNodeEntitet
        {
            Id = Guid.NewGuid(), RettskildeId = kilde.Id, Eid = "§3/ledd-1", KildeId = "ledd-1", NodeType = "ledd", Sorteringsrekkefolge = 2,
            Tekst = $"Prøveklageutvalget er et faglig uavhengig forvaltningsorgan. I forskriften skal «Prøvekontoret» endres til «{etterfolger.Navn}».",
        });
        var ventende = new NavnekandidatEntitet
        {
            Id = Guid.NewGuid(), ForeslattTekst = "Prøveregisteret", Kategori = "virksomhet", RettskildeId = kilde.Id, NodeEid = "§1/ledd-1",
            StartOffset = 64, EndOffset = 79, Status = "Venter", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Navnekandidater.Add(ventende);
        await db.SaveChangesAsync();

        var tjeneste = new KiAktorsveipTjeneste(db, new BrregKlient(new HttpClient(new StubHandler(orgnr))),
            new TekstTaggTjeneste(db, new VirksomhetOppslagTjeneste(db)), new VirksomhetOppslagTjeneste(db), new StrukturkantTjeneste(db));

        var torr = await tjeneste.KjorAsync(skriv: false, "test", bareRettskilder: [kilde.Id]);
        var ny = torr.Nye.Single(r => r.Regel == "B1");
        Assert.Equal(("b", "B1", orgnr, 2), (ny.Klasse, ny.Regel, ny.Orgnr, ny.Forekomster));
        Assert.Equal("D1", Assert.Single(torr.IkkeAktorer).Regel);
        Assert.False(await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == orgnr));
        Assert.Equal("Venter", (await db.Navnekandidater.AsNoTracking().SingleAsync(n => n.Id == ventende.Id)).Status);

        var forste = await tjeneste.KjorAsync(skriv: true, "test", bareRettskilder: [kilde.Id]);
        Assert.Contains("opprettet", forste.Nye.Single(r => r.Regel == "B1").Skrevet);
        var v = await db.Virksomheter.AsNoTracking().SingleAsync(x => x.Organisasjonsnummer == orgnr);
        Assert.Equal(("PRØVEDIREKTORATET", Strukturkanter.MaskineltForeslatt, KiAktorsveipTjeneste.KildeNyAktor), (v.Navn, v.Godkjenning, v.OppdagelsesKilde));
        Assert.Null(v.Forvaltningsniva); // docs/20 §7.2: ORGL gir ikke et nivå
        Assert.False(Spor.ErNodeKvalitetssikret(v.Godkjenning, v.OppdagelsesKilde));
        var nf = await db.Begreper.AsNoTracking().SingleAsync(b => b.VirksomhetReferanseId == v.Id);
        Assert.Equal(("Prøvedirektoratet", "gjeldende", Strukturkanter.Tekstfunn, Strukturkanter.MaskineltForeslatt, "§1/ledd-1"),
            (nf.Term, nf.Navneformgrunn, nf.Kunnskapsstatus, nf.Godkjenning, nf.LovreferanseEid));
        var utvalg = await db.Virksomheter.AsNoTracking().SingleAsync(x => x.Navn == "Prøveklageutvalget");
        Assert.Equal(((string?)null, Strukturkanter.MaskineltForeslatt, KiAktorsveipTjeneste.KildeOpprettelse),
            (utvalg.Organisasjonsnummer, utvalg.Godkjenning, utvalg.OppdagelsesKilde));
        var kontoret = await db.Virksomheter.AsNoTracking().SingleAsync(x => x.Navn == "Prøvekontoret");
        Assert.Equal(("nedlagt", false), (kontoret.Livsstatus, kontoret.Aktiv));
        var kant = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.TilVirksomhetId == kontoret.Id && k.Typekode == "etterfolger");
        Assert.Equal((etterfolger.Id, Strukturkanter.MaskineltForeslatt, Strukturkanter.Fortolkning), (kant.FraVirksomhetId!.Value, kant.Status, kant.Kunnskapsstatus));
        var avvist = await db.Navnekandidater.AsNoTracking().SingleAsync(n => n.Id == ventende.Id);
        Assert.Equal(("Avvist", (string?)null), (avvist.Status, avvist.BehandletAv));

        var andre = await tjeneste.KjorAsync(skriv: true, "test", bareRettskilder: [kilde.Id]);
        // [ENDRET, #542] Sveipets egne B2-aktører vurderes på nytt hver gang og står som «finnes»; ingenting skrives.
        Assert.All(andre.Nye, r => Assert.Contains("finnes", r.Skrevet));
        Assert.Empty(andre.Skrivinger);
        Assert.Contains(andre.Kjente, k => k.Navn == "Prøvedirektoratet" && k.VirksomhetId == v.Id);
        Assert.Equal(1, await db.Virksomheter.CountAsync(x => x.Organisasjonsnummer == orgnr));
    }
}

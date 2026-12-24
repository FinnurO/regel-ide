using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, begrepsregisteret 2026-12-24] Rettingen av M1-begrepene med hale-parentes i termen («rettsgebyr (R)»), mot ekte embedded Postgres.
/// Spørsmålene:
/// <list type="bullet">
/// <item>Får begrepet termen uten parentesen, med samme id, og står parentesen i begrunnelsen og proveniensen?</item>
/// <item>Krympes spennet på taggene (definisjon og bruk) og forekomsten, så de peker på termen?</item>
/// <item>Slås en dublett hos samme eier i samme rettskilde sammen, med taggene flyttet, og står samme term i en annen kilde urørt?</item>
/// <item>Endrer tørrkjøringen ingenting, og gir en ny kjøring 0?</item>
/// </list>
/// Tekstene er ekte punkttekster fra den delte basen 2026-12-24 (FOR-2014-06-30-925 § 3 og FOR-2026-08-27-1685 § 3).
/// </summary>
[Collection(DataTestCollection.Navn)]
public class BegrepHaleparentesRettingTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public BegrepHaleparentesRettingTests(EmbeddedPostgresFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Termen_rettes_med_samme_id_taggene_krympes_og_en_dublett_i_samme_kilde_slas_sammen()
    {
        await using var db = _fixture.NyDbContext();
        var departement = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Testdepartementet{Guid.NewGuid():N}" };
        db.Virksomheter.Add(departement);
        const string def1 = "rettsgebyr (R): betalingsenhet for tjenester i offentlig virksomhet.";
        const string bruk1 = "Gebyret er 2 rettsgebyr (R) per time.";
        const string def2 = "AFIS (Aerodrome Flight Information Service): lokal flygeinformasjons- og alarmtjeneste";
        var (kilde, eider) = await NyRettskildeAsync(db, def1, bruk1, def2);
        var (annenKilde, _) = await NyRettskildeAsync(db, "Annen tekst.");

        var rettsgebyr = M1Begrep(departement.Id, kilde, "rettsgebyr (R)", eider[0]);
        var afisMedParentes = M1Begrep(departement.Id, kilde, "AFIS (Aerodrome Flight Information Service)", eider[2]);
        var afis = M1Begrep(departement.Id, kilde, "AFIS", eider[2]);
        afis.OpprettetTidspunkt = DateTimeOffset.UtcNow.AddDays(-1);
        var rettsgebyrAnnenKilde = M1Begrep(departement.Id, annenKilde, "rettsgebyr", $"https://test/{annenKilde:N}/§3/ledd-1/punkt-1");
        db.Begreper.AddRange(rettsgebyr, afisMedParentes, afis, rettsgebyrAnnenKilde);
        var f1 = Forekomst(kilde, eider[0], "rettsgebyr (R)", 0, rettsgebyr.Id);
        var f2 = Forekomst(kilde, eider[2], "AFIS (Aerodrome Flight Information Service)", 0, afisMedParentes.Id);
        db.Begrepsforekomster.AddRange(f1, f2);
        var t1 = Tagg(departement.Id, kilde, eider[0], def1, 0, 14, rettsgebyr.Id, f1.Id);
        var t2 = Tagg(departement.Id, kilde, eider[1], bruk1, 13, 27, rettsgebyr.Id, f1.Id);
        var t3 = Tagg(departement.Id, kilde, eider[2], def2, 0, 43, afisMedParentes.Id, f2.Id);
        var t4 = Tagg(departement.Id, kilde, eider[2], def2, 0, 4, afis.Id, null);
        db.TekstTagger.AddRange(t1, t2, t3, t4);
        await db.SaveChangesAsync();

        var tjeneste = new BegrepHaleparentesRettingTjeneste(db);
        var torr = await tjeneste.RettAsync(skriv: false, "test", rettskildeIder: [kilde, annenKilde]);
        Assert.Equal((1, 1, 2, 2, 0), (torr.BegreperRettet, torr.BegreperSlattSammen, torr.ForekomsterRettet, torr.TaggerRettet, torr.TaggerFlyttet));
        Assert.Equal(1, torr.TaggerDuplikatArkivert);
        Assert.Equal(0, torr.NyeKortformer);
        Assert.Equal("rettsgebyr (R)", (await db.Begreper.AsNoTracking().SingleAsync(b => b.Id == rettsgebyr.Id)).Term);

        var skrevet = await tjeneste.RettAsync(skriv: true, "test", rettskildeIder: [kilde, annenKilde]);
        Assert.Equal(torr with { Skrevet = true, Rader = skrevet.Rader }, skrevet);

        // Samme id, ny term, parentesen i begrunnelsen og proveniensen.
        var b1 = await db.Begreper.AsNoTracking().SingleAsync(b => b.Id == rettsgebyr.Id);
        Assert.Equal("rettsgebyr", b1.Term);
        Assert.Equal("gjeldende", b1.Entitetsstatus);
        Assert.Contains("(R)", b1.Begrunnelse);
        var prov = await db.Proveniens.AsNoTracking().SingleAsync(p => p.EntitetId == rettsgebyr.Id && p.Handling == "endret");
        Assert.Contains(BegrepHaleparentesRettingTjeneste.Retting, prov.KildeReferanserJson);

        // Samme term i en annen kilde er et eget begrep.
        Assert.Equal("gjeldende", (await db.Begreper.AsNoTracking().SingleAsync(b => b.Id == rettsgebyrAnnenKilde.Id)).Entitetsstatus);

        // Forekomsten og taggene (samme id) peker på termen.
        var fo1 = await db.Begrepsforekomster.AsNoTracking().SingleAsync(f => f.Id == f1.Id);
        Assert.Equal(("rettsgebyr", "rettsgebyr", 0, 10), (fo1.Begrep, fo1.BegrepOriginal, fo1.StartOffset, fo1.EndOffset));
        var ta1 = await db.TekstTagger.AsNoTracking().SingleAsync(t => t.Id == t1.Id);
        Assert.Equal(("rettsgebyr", 0, 10, def1[10..40]), (ta1.QuoteExact, ta1.StartOffset, ta1.EndOffset, ta1.QuoteSuffix));
        var ta2 = await db.TekstTagger.AsNoTracking().SingleAsync(t => t.Id == t2.Id);
        Assert.Equal(("rettsgebyr", 13, 23, rettsgebyr.Id), (ta2.QuoteExact, ta2.StartOffset, ta2.EndOffset, ta2.RefId!.Value));
        Assert.Equal("Gebyret er 2 ", ta2.QuotePrefix);

        // Dubletten: erstattet, forekomsten flyttet til det som fantes, og taggen arkivert fordi den samme taggen fantes der.
        Assert.Equal("erstattet", (await db.Begreper.AsNoTracking().SingleAsync(b => b.Id == afisMedParentes.Id)).Entitetsstatus);
        var fo2 = await db.Begrepsforekomster.AsNoTracking().SingleAsync(f => f.Id == f2.Id);
        Assert.Equal((afis.Id, "AFIS", 4), (fo2.BegrepId!.Value, fo2.BegrepOriginal, fo2.EndOffset));
        Assert.Equal("arkivert", (await db.TekstTagger.AsNoTracking().SingleAsync(t => t.Id == t3.Id)).Entitetsstatus);
        Assert.Equal("gjeldende", (await db.TekstTagger.AsNoTracking().SingleAsync(t => t.Id == t4.Id)).Entitetsstatus);

        // Idempotent.
        var igjen = await tjeneste.RettAsync(skriv: true, "test", rettskildeIder: [kilde, annenKilde]);
        Assert.Equal((0, 0, 0, 0, 0, 0), (igjen.BegreperRettet, igjen.BegreperSlattSammen, igjen.ForekomsterRettet, igjen.TaggerRettet,
            igjen.TaggerFlyttet, igjen.TaggerDuplikatArkivert));
    }

    [Fact]
    public async Task Taggen_flyttes_til_det_som_blir_igjen_nar_den_ikke_finnes_der()
    {
        await using var db = _fixture.NyDbContext();
        var departement = new Virksomhet { Id = Guid.NewGuid(), Navn = $"Testdepartementet{Guid.NewGuid():N}" };
        db.Virksomheter.Add(departement);
        const string def = "AFIS (Aerodrome Flight Information Service): lokal flygeinformasjons- og alarmtjeneste";
        var (kilde, eider) = await NyRettskildeAsync(db, def);
        var medParentes = M1Begrep(departement.Id, kilde, "AFIS (Aerodrome Flight Information Service)", eider[0]);
        var uten = M1Begrep(departement.Id, kilde, "afis", eider[0]); // annen kasus: samme term
        uten.OpprettetTidspunkt = DateTimeOffset.UtcNow.AddDays(-1);
        db.Begreper.AddRange(medParentes, uten);
        var tagg = Tagg(departement.Id, kilde, eider[0], def, 0, 43, medParentes.Id, null);
        db.TekstTagger.Add(tagg);
        await db.SaveChangesAsync();

        var r = await new BegrepHaleparentesRettingTjeneste(db).RettAsync(skriv: true, "test", rettskildeIder: [kilde]);

        Assert.Equal((0, 1, 1, 1), (r.BegreperRettet, r.BegreperSlattSammen, r.TaggerRettet, r.TaggerFlyttet));
        var t = await db.TekstTagger.AsNoTracking().SingleAsync(x => x.Id == tagg.Id);
        Assert.Equal((uten.Id, "AFIS", "gjeldende"), (t.RefId!.Value, t.QuoteExact, t.Entitetsstatus));
    }

    private static BegrepEntitet M1Begrep(Guid eier, Guid kilde, string term, string? eid) => new()
    {
        Id = Guid.NewGuid(), VirksomhetId = eier, Term = term, Definisjon = "en definisjon", LovkildeId = kilde, LovreferanseEid = eid, GjelderFor = [],
        Begrepstype = "faktabegrep", Status = "utkast", Kunnskapsstatus = Strukturkanter.Tekstfunn, Godkjenning = Strukturkanter.MaskineltForeslatt,
        OppdagelsesKilde = "forekomst:M1", Begrunnelse = "Definert i Testlov (M1, konfidens hoy).", OpprettetAv = "test",
        OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    private static BegrepsforekomstEntitet Forekomst(Guid kilde, string eid, string original, int start, Guid begrepId) => new()
    {
        Id = Guid.NewGuid(), RettskildeId = kilde, NodeEid = eid, StartOffset = start, EndOffset = start + original.Length,
        Begrep = original.ToLowerInvariant(), BegrepOriginal = original, Definisjon = "en definisjon", Kildetype = "eksplisitt_liste", MonsterId = "M1",
        Konfidens = "hoy", Scope = "hele_dokumentet", BegrepId = begrepId, OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
    };

    private static TekstTaggEntitet Tagg(Guid eier, Guid kilde, string eid, string tekst, int start, int slutt, Guid refId, Guid? forekomstId) => new()
    {
        Id = Guid.NewGuid(), VirksomhetId = eier, RettskildeId = kilde, NodeEid = eid, StartOffset = start, EndOffset = slutt,
        QuotePrefix = tekst[Math.Max(0, start - 30)..start], QuoteExact = tekst[start..slutt], QuoteSuffix = tekst[slutt..Math.Min(tekst.Length, slutt + 30)],
        NodeTekstHash = RegelIde.Kildekonvertering.LovdataIdentifikatorer.BeregnTekstHash(tekst), Kind = "begrep", RefId = refId, OpprettetAv = "test",
        OpprettetTidspunkt = DateTimeOffset.UtcNow, Kilde = TaggKilder.Forekomst, KildeDetalj = forekomstId is { } f ? $"forekomst:{f}" : null,
    };

    private static async Task<(Guid Id, List<string> Eider)> NyRettskildeAsync(RegelIdeDbContext db, params string[] tekster)
    {
        var id = Guid.NewGuid();
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = id, Doctype = "doc", Kildetype = "Forskrift", Status = "Gjeldende", Importrolle = "primaer", AknXml = "<akomaNtoso/>",
            Tittel = "Testforskrift " + id, Eli = $"https://test/{id:N}", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        var eider = new List<string>();
        for (var i = 0; i < tekster.Length; i++)
        {
            var eid = $"https://test/{id:N}/§3/ledd-1/punkt-{i + 1}";
            eider.Add(eid);
            db.RettskildeNoder.Add(new RettskildeNodeEntitet
            {
                Id = Guid.NewGuid(), RettskildeId = id, Eid = eid, KildeId = $"punkt-{i + 1}", NodeType = "punkt", Tekst = tekster[i],
                Sorteringsrekkefolge = i,
            });
        }
        await db.SaveChangesAsync();
        return (id, eider);
    }
}

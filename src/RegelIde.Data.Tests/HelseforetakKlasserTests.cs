using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Klassene «regionalt helseforetak» og «helseforetak». Spørsmålene: skriver
/// tørrkjøringen ingenting? Får klassene hjemmel i helseforetaksloven § 2? Blir et medlem som ikke er aktør, ny aktør med registernavnet, og får
/// alle M medlem_av, eksternt dokumentert og maskinelt foreslått? Får bare medlemmene i Forvaltningsdatabasen koblingen og R til departementet?
/// Gir andre kjøring 0? Er den innebygde lista lesbar (4 RHF, 32 HF, 8 i Forvaltningsdatabasen)?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class HelseforetakKlasserTests(EmbeddedPostgresFixture fixture)
{
    private async Task<RegelIdeDbContext> OppsettAsync()
    {
        var db = fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        if (!await db.Rettskilder.AnyAsync(r => r.Eli == HelseforetakKlasserTjeneste.Helseforetaksloven))
        {
            var id = Guid.NewGuid();
            db.Rettskilder.Add(new RettskildeEntitet
            {
                Id = id, Doctype = "lov", Kildetype = "Lov", Status = "Gjeldende", Importrolle = "referanse", Tittel = "Lov om helseforetak m.m.",
                Eli = HelseforetakKlasserTjeneste.Helseforetaksloven, OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
            });
            foreach (var (eid, tekst) in new[]
            {
                (HelseforetakKlasserTjeneste.RhfEid, "Regionalt helseforetak er virksomhet som eies av staten alene og som er opprettet i medhold av § 8."),
                (HelseforetakKlasserTjeneste.HfEid, "Helseforetak er virksomhet som eies av ett eller flere regionale helseforetak eller helseforetak."),
            })
            {
                db.RettskildeNoder.Add(new RettskildeNodeEntitet
                {
                    Id = Guid.NewGuid(), RettskildeId = id, Eid = eid, KildeId = eid, NodeType = "ledd", Tekst = tekst, Sorteringsrekkefolge = 0,
                });
            }
        }
        if (!await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == HelseforetakKlasserTjeneste.HelseOgOmsorgsdepartementet))
        {
            db.Virksomheter.Add(new Virksomhet
            {
                Id = Guid.NewGuid(), Navn = "Helse- og omsorgsdepartementet", Organisasjonsnummer = HelseforetakKlasserTjeneste.HelseOgOmsorgsdepartementet,
            });
        }
        await db.SaveChangesAsync();
        return db;
    }

    private static HelseforetakListe Liste(string s) => new("test", "Sitering.",
        [new($"8{s}01", $"TEST {s} RHF", "SÆR", "6100", 90001, $"Test {s} RHF", true)],
        [new($"8{s}02", $"TESTSYKEHUSET {s} HF", "SÆR", "6100"), new($"8{s}03", $"FELLES {s} HF", "SÆR", "6100", 90002, $"Felles {s} HF", false)]);

    [Fact]
    public void Den_innebygde_lista_har_fire_RHF_32_HF_og_8_i_Forvaltningsdatabasen()
    {
        var l = HelseforetakKlasserTjeneste.LesListe();
        Assert.Equal(4, l.RegionaleHelseforetak.Count);
        Assert.Equal(32, l.Helseforetak.Count);
        Assert.Equal(8, l.RegionaleHelseforetak.Concat(l.Helseforetak).Count(m => m.FdbId is not null));
        Assert.All(l.RegionaleHelseforetak, m => Assert.EndsWith(" RHF", m.Registernavn));
        Assert.All(l.Helseforetak, m => Assert.EndsWith(" HF", m.Registernavn));
    }

    [Fact]
    public async Task Torrkjoring_skriver_ingenting_og_skriving_gir_klasser_medlemmer_og_organisering_og_andre_kjoring_0()
    {
        await using var db = await OppsettAsync();
        var s = Guid.NewGuid().ToString("N")[..6];
        var liste = Liste(s);
        // Basen deles med de andre testene i samlingen. AktorkoForhandGodkjenningTests godkjenner en lovspesifikk klasse «regionalt helseforetak»,
        // og da skriver tjenesten med rette ingen ny (konflikt). Den testen er ferdig når denne kjører (samlingen kjøres sekvensielt), så dens
        // begreper med de to termene arkiveres her, slik at denne testen er uavhengig av rekkefølgen. Konflikten testes for seg under.
        await ArkiverAndreAsync(db);
        var tjeneste = new HelseforetakKlasserTjeneste(db, new StrukturkantTjeneste(db));

        var torr = await tjeneste.KjorAsync(false, "test", liste);
        Assert.False(torr.Skrevet);
        Assert.Equal(3, torr.Tall["medlemskanter"]);
        Assert.False(await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == $"8{s}02"));

        var forste = await tjeneste.KjorAsync(true, "test", liste);
        db.ChangeTracker.Clear();
        Assert.Equal((3, 3, 2, 2), (forste.Tall["aktorer"], forste.Tall["medlemskanter"], forste.Tall["koblinger"], forste.Tall["r_kanter"]));
        var rhf = await db.Begreper.SingleAsync(b => b.Term == HelseforetakKlasserTjeneste.RhfTerm && b.Begrepskategori == Nodetyper.Klasse
                                                     && b.Entitetsstatus == "gjeldende");
        Assert.Equal((HelseforetakKlasserTjeneste.RhfEid, Strukturkanter.Tekstfunn), (rhf.LovreferanseEid, rhf.Kunnskapsstatus));
        var sykehus = await db.Virksomheter.SingleAsync(v => v.Organisasjonsnummer == $"8{s}02");
        Assert.Equal(($"TESTSYKEHUSET {s} HF", Strukturkanter.MaskineltForeslatt), (sykehus.Navn, sykehus.Godkjenning));
        var m = await db.Strukturkanter.SingleAsync(k => k.FraVirksomhetId == sykehus.Id && k.Kategori == Strukturkanter.Medlemskap);
        Assert.Equal((Strukturkanter.EksterntDokumentert, Strukturkanter.MaskineltForeslatt), (m.Kunnskapsstatus, m.Status));
        // Bare medlemmene i Forvaltningsdatabasen får R til departementet; sykehuset står ikke der.
        Assert.False(await db.Strukturkanter.AnyAsync(k => k.FraVirksomhetId == sykehus.Id && k.Kategori == Strukturkanter.Relasjon));
        var felles = await db.Virksomheter.SingleAsync(v => v.Organisasjonsnummer == $"8{s}03");
        Assert.True(await db.Strukturkanter.AnyAsync(k => k.FraVirksomhetId == felles.Id && k.Typekode == "administrativt_underordnet"));
        Assert.Equal("navn", (await db.VirksomhetEksterneReferanser.SingleAsync(r => r.VirksomhetId == felles.Id)).Koblingsregel);

        var andre = await tjeneste.KjorAsync(true, "test", liste);
        Assert.All(andre.Tall.Values, v => Assert.Equal(0, v));

        // Rydd: andre tester i samlingen (aktørkøen) skal ikke se klassene herfra, uansett rekkefølge.
        await db.Begreper.Where(b => b.OppdagelsesKilde == HelseforetakKlasserTjeneste.OppdagelsesKilde && b.Entitetsstatus == "gjeldende")
            .ExecuteUpdateAsync(x => x.SetProperty(b => b.Entitetsstatus, "arkivert"));
    }

    private static Task ArkiverAndreAsync(RegelIdeDbContext db) =>
        db.Begreper.Where(b => (b.Term == HelseforetakKlasserTjeneste.RhfTerm || b.Term == HelseforetakKlasserTjeneste.HfTerm)
                               && b.Entitetsstatus == "gjeldende" && b.OppdagelsesKilde != HelseforetakKlasserTjeneste.OppdagelsesKilde)
            .ExecuteUpdateAsync(x => x.SetProperty(b => b.Entitetsstatus, "arkivert"));

    /// <summary>En lovspesifikk klasse med samme term (fra aktørkøen) gir konflikt: ingen ny klasse og ingen medlemmer, fordi to klasser med samme
    /// term gjør oppslaget i tjenestefasiten flertydig.</summary>
    [Fact]
    public async Task En_lovspesifikk_klasse_med_samme_term_gir_konflikt_og_ingen_skriving()
    {
        await using var db = await OppsettAsync();
        await ArkiverAndreAsync(db);
        await db.Begreper.Where(b => b.OppdagelsesKilde == HelseforetakKlasserTjeneste.OppdagelsesKilde && b.Entitetsstatus == "gjeldende")
            .ExecuteUpdateAsync(x => x.SetProperty(b => b.Entitetsstatus, "arkivert"));
        var lov = await db.Rettskilder.Where(r => r.Eli == HelseforetakKlasserTjeneste.Helseforetaksloven).Select(r => r.Id).FirstAsync();
        var lovspesifikk = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Term = HelseforetakKlasserTjeneste.RhfTerm, Begrepskategori = Nodetyper.Klasse, LovkildeId = lov, Status = "publisert",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(lovspesifikk);
        await db.SaveChangesAsync();
        var s = Guid.NewGuid().ToString("N")[..6];

        var rapport = await new HelseforetakKlasserTjeneste(db, new StrukturkantTjeneste(db)).KjorAsync(false, "test", Liste(s));

        Assert.Contains(rapport.IkkeGjort, x => x.Contains("lovspesifikt"));
        Assert.Equal(2, rapport.Tall["medlemskanter"]); // bare de to HF-ene (klassen helseforetak) får medlemskant, ikke RHF-et
        // Tørrkjøringen tømmer ChangeTracker, så begrepet arkiveres direkte (andre tester i samlingen skal ikke se det).
        await db.Begreper.Where(b => b.Id == lovspesifikk.Id).ExecuteUpdateAsync(x => x.SetProperty(b => b.Entitetsstatus, "arkivert"));
    }
}

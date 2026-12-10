using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10] Skrivingen for enheter i gruppe (klasse med medlemmer) og for etat og hovedkontor (to aktører med
/// ledes_av), med oppdiktede enheter, et falskt Sikt og et falskt Enhetsregister mot den delte testbasen. Spørsmålene: skriver tørrkjøringen ingenting?
/// Blir en gruppe med to egne aktører en klasse med M medlem_av fra begge, og en gruppe med én ingen klasse? Blir hovedkontoret uten aktivt orgnr en
/// aktør uten orgnr, flyttes koblingen fra etaten, og får paret ledes_av? Er alt maskinelle forslag? Gjør en ny kjøring ingenting?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class ForvaltningsdatabaseGrupperTjenesteTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public ForvaltningsdatabaseGrupperTjenesteTests(EmbeddedPostgresFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed class FalskHandler(Func<Uri, (HttpStatusCode, string)> svar) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var (kode, json) = svar(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(kode) { Content = new StringContent(json, Encoding.UTF8, "application/json") });
        }
    }

    private static object Rad(int id, string navn, string tf, string g, string? orgnr, string dep) => new
    {
        idnum = id, verdier = new Dictionary<string, string?> { ["1"] = navn, ["2"] = null, ["3"] = tf, ["4"] = g, ["7"] = "1000", ["8"] = dep, ["41"] = orgnr },
    };

    private static string Enhet(int id, string navn, int grunnenhet, int? overordnet, string? overordnetNavn) => JsonSerializer.Serialize(new
    {
        id, name = navn, grunnenhet, affiliationType = 33, parentId = overordnet, parentName = overordnetNavn, active = true, organizationNumbers = Array.Empty<long>(),
    });

    private static string Brreg(string orgnr, string navn, string? slettet = null) => JsonSerializer.Serialize(new
    {
        organisasjonsnummer = orgnr, navn, organisasjonsform = new { kode = "ORGL", beskrivelse = "Organisasjonsledd" },
        institusjonellSektorkode = new { kode = "6100", beskrivelse = "Statsforvaltningen" }, slettedato = slettet,
    });

    [Fact]
    public async Task Grupper_og_etat_med_hovedkontor_torrkjoring_skriving_og_ny_kjoring()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var s = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        var b = Random.Shared.Next(800_000, 899_990);
        int gruppe = b, m1 = b + 1, m2 = b + 2, m3 = b + 3, liten = b + 4, m4 = b + 5, etat = b + 6, hk = b + 7;
        var depNavn = $"Prøvedepartementet {s}";
        var kjent = new Virksomhet { Id = Guid.NewGuid(), Navn = $"NORD PRØVERETT {s}", Organisasjonsnummer = "1" + s };
        var etatAktor = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVEETATEN {s}", Organisasjonsnummer = "5" + s };
        db.Virksomheter.AddRange(kjent, etatAktor);
        // Koblingen fra den statlige kjøringen (#557), der hovedkontoret ble koblet til etaten.
        db.VirksomhetEksterneReferanser.Add(new VirksomhetEksternReferanseEntitet
        {
            Id = Guid.NewGuid(), VirksomhetId = etatAktor.Id, Kilde = "forvaltningsdatabasen", EksternId = hk.ToString(System.Globalization.CultureInfo.InvariantCulture),
            EksterntNavn = $"Prøvedirektoratet {s}", Lenke = "x", Koblingsregel = "orgnr", Sitering = "x", OppdagelsesKilde = ForvaltningsdatabaseStatligeTjeneste.OppdagelsesKilde,
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var tabell = JsonSerializer.Serialize(new
        {
            dato = "2026-12-10", antall = 9,
            rader = new[]
            {
                Rad(gruppe, $"Prøverettene {s}", "33", "20", null, depNavn), Rad(m1, $"Nord prøverett {s}", "33", "21", "1" + s, depNavn),
                Rad(m2, $"Sør prøverett {s}", "33", "21", "2" + s, depNavn), Rad(m3, $"Prøverettenes kontor {s}", "33", "21", "3" + s, depNavn),
                Rad(liten, $"Småkontorene {s}", "33", "20", null, depNavn), Rad(m4, $"Småkontoret {s}", "33", "21", "4" + s, depNavn),
                Rad(etat, $"Prøveetaten {s}", "33", "10", "5" + s, depNavn), Rad(hk, $"Prøvedirektoratet {s}", "33", "11", "6" + s, depNavn),
            },
        });
        var enheter = new Dictionary<int, string>
        {
            [gruppe] = Enhet(gruppe, $"Prøverettene {s}", 20, 77, "Prøveadministrasjonen"), [m1] = Enhet(m1, "", 21, gruppe, "Prøverettene"),
            [m2] = Enhet(m2, "", 21, gruppe, "Prøverettene"), [m3] = Enhet(m3, "", 21, gruppe, "Prøverettene"), [liten] = Enhet(liten, "", 20, 1000, depNavn),
            [m4] = Enhet(m4, "", 21, liten, "Småkontorene"), [etat] = Enhet(etat, "", 10, 1000, depNavn), [hk] = Enhet(hk, "", 11, etat, "Prøveetaten"),
        };
        var hovedenheter = new Dictionary<string, string>
        {
            ["2" + s] = Brreg("2" + s, $"SØR PRØVERETT {s}"), ["4" + s] = Brreg("4" + s, $"SMÅKONTORET {s}"),
            ["6" + s] = Brreg("6" + s, $"PRØVEDIREKTORATET {s}", slettet: "2016-01-01"),
        };
        var handler = new FalskHandler(u =>
        {
            var siste = u.AbsolutePath.Split('/')[^1];
            return u.Host switch
            {
                "forvaltningsdatabasen-api.sikt.no" when u.AbsolutePath == "/api/v1/tabell" => (HttpStatusCode.OK, tabell),
                "forvaltningsdatabasen-api.sikt.no" when int.TryParse(siste, out var id) && enheter.TryGetValue(id, out var e) => (HttpStatusCode.OK, e),
                "data.brreg.no" when u.AbsolutePath.Contains("/enheter/", StringComparison.Ordinal) && hovedenheter.TryGetValue(siste, out var h) => (HttpStatusCode.OK, h),
                _ => (HttpStatusCode.NotFound, "{}"),
            };
        });
        ForvaltningsdatabaseKlient.TomCache();
        ForvaltningsdatabaseKlient.Pause = TimeSpan.Zero;
        try
        {
            var fdb = new ForvaltningsdatabaseKlient(new HttpClient(handler));
            var brreg = new BrregKlient(new HttpClient(handler));
            var grupper = new ForvaltningsdatabaseGrupperTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db));
            var etater = new ForvaltningsdatabaseEtatHovedkontorTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db));
            var dato = new DateOnly(2026, 12, 10);
            var term = $"Prøverettene {s}";

            // ---- Tørrkjøring ----
            var torr = await grupper.KjorAsync(skriv: false, "test", dato);
            Assert.False(torr.Skrevet);
            var rettene = torr.Grupper.Single(g => g.FdbId == gruppe);
            Assert.Equal(("K1", 3, 2), (rettene.Klasseregel, rettene.Medlemmer, rettene.EgneAktorer));
            Assert.Equal(("a", "A1"), rettene.Medlemsliste.Where(m => m.FdbId == m1).Select(m => (m.Utfall, m.Regel)).Single());
            Assert.Equal(("b", "B1"), rettene.Medlemsliste.Where(m => m.FdbId == m2).Select(m => (m.Utfall, m.Regel)).Single());
            Assert.Equal(("c", "C7"), rettene.Medlemsliste.Where(m => m.FdbId == m3).Select(m => (m.Utfall, m.Regel)).Single());
            Assert.Equal("K2", torr.Grupper.Single(g => g.FdbId == liten).Klasseregel);
            var etatTorr = await etater.KjorAsync(skriv: false, "test", dato);
            var par = etatTorr.Par.Single(p => p.Etat.FdbId == etat);
            Assert.Equal(("E1", "A1", "B2"), (par.Regel, par.Etat.Regel, par.Hovedkontor.Regel));
            Assert.False(await db.Begreper.AnyAsync(x => x.Term == term));
            Assert.False(await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == "2" + s || v.Navn == $"Prøvedirektoratet {s}"));

            // ---- Skriving ----
            var forste = await grupper.KjorAsync(skriv: true, "test", dato);
            Assert.True(forste.Skrevet);
            var klasse = await db.Begreper.AsNoTracking().SingleAsync(x => x.Term == term && x.Entitetsstatus == "gjeldende");
            Assert.Equal((Nodetyper.Klasse, Strukturkanter.MaskineltForeslatt, ForvaltningsdatabaseGrupperTjeneste.OppdagelsesKilde, Strukturkanter.EksterntDokumentert),
                (klasse.Begrepskategori, klasse.Godkjenning, klasse.OppdagelsesKilde, klasse.Kunnskapsstatus));
            Assert.Contains("Forvaltningsdatabasen", klasse.KildeUtenforKorpusTekst, StringComparison.Ordinal);
            var sor = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Organisasjonsnummer == "2" + s);
            Assert.Equal(($"SØR PRØVERETT {s}", Strukturkanter.MaskineltForeslatt), (sor.Navn, sor.Godkjenning));
            var medlemmer = await db.Strukturkanter.AsNoTracking().Where(k => k.Kategori == Strukturkanter.Medlemskap && k.TilBegrepId == klasse.Id).ToListAsync();
            Assert.Equal(new[] { kjent.Id, sor.Id }.Order(), medlemmer.Select(k => k.FraVirksomhetId!.Value).Order());
            Assert.All(medlemmer, k => Assert.Equal((Strukturkanter.MaskineltForeslatt, Strukturkanter.EksterntDokumentert), (k.Status, k.Kunnskapsstatus)));
            Assert.False(await db.Begreper.AnyAsync(x => x.Term == $"Småkontorene {s}"));

            var etatForste = await etater.KjorAsync(skriv: true, "test", dato);
            Assert.True(etatForste.Skrevet);
            var dir = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Navn == $"Prøvedirektoratet {s}");
            Assert.Null(dir.Organisasjonsnummer);
            var kobling = await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == hk.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal((dir.Id, ForvaltningsdatabaseEtatHovedkontorTjeneste.OppdagelsesKilde), (kobling.VirksomhetId, kobling.OppdagelsesKilde));
            var ledes = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.Typekode == "ledes_av" && k.FraVirksomhetId == etatAktor.Id);
            Assert.Equal((dir.Id, Strukturkanter.MaskineltForeslatt, Strukturkanter.EksterntDokumentert), (ledes.TilVirksomhetId!.Value, ledes.Status, ledes.Kunnskapsstatus));

            // ---- Ny kjøring ----
            var andre = await grupper.KjorAsync(skriv: true, "test", dato);
            Assert.Empty(andre.Skrivinger);
            Assert.Equal("K5", andre.Grupper.Single(g => g.FdbId == gruppe).Klasseregel);
            var etatAndre = await etater.KjorAsync(skriv: true, "test", dato);
            Assert.Empty(etatAndre.Skrivinger);
            Assert.Equal(1, await db.Begreper.CountAsync(x => x.Term == term));
            Assert.Equal(1, await db.Virksomheter.CountAsync(v => v.Navn == $"Prøvedirektoratet {s}"));
            Assert.Equal(1, await db.Strukturkanter.CountAsync(k => k.Typekode == "ledes_av" && k.FraVirksomhetId == etatAktor.Id));
        }
        finally
        {
            ForvaltningsdatabaseKlient.Pause = TimeSpan.FromMilliseconds(300);
        }
    }
}

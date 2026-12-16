using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data.Tests;

/// <summary>
/// [Ny, prosjekteierens føring 2026-12-10: de organisatoriske relasjonene følger organiseringen i Forvaltningsdatabasen] Med oppdiktede enheter, et
/// falskt Sikt og et falskt Enhetsregister mot den delte testbasen. Spørsmålene: Deles en etat og et hovedkontor som er samme aktør hos oss når
/// navnene skiller dem (E7), med G del_av og ledes_av, og står delingen i neste kjøring (A0)? Får medlemmene i en gruppe R administrativt_underordnet
/// gruppens overordnede, og en enhet i etat G del_av etaten (D1)? Kobler de statlige virksomhetene en underenhet med aktørens navn (A3), og
/// oppretter de en aktør uten orgnr når orgnr er slettet (B2, med R til den overordnede etaten) eller en underenhet av en hovedenhet som ikke er
/// en enhet i Forvaltningsdatabasen (B3)? Retter juristrettingen navneformen til tekstfunn? Gjør en ny kjøring ingenting?
/// </summary>
[Collection(DataTestCollection.Navn)]
public class ForvaltningsdatabaseOrganiseringTests
{
    private readonly EmbeddedPostgresFixture _fixture;

    public ForvaltningsdatabaseOrganiseringTests(EmbeddedPostgresFixture fixture)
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

    private static string Enhet(int id, int grunnenhet, int? overordnet, string? overordnetNavn) => JsonSerializer.Serialize(new
    {
        id, name = "", grunnenhet, affiliationType = 33, parentId = overordnet, parentName = overordnetNavn, active = true, organizationNumbers = Array.Empty<long>(),
    });

    private static string Brreg(string orgnr, string navn, string? slettet = null, string? overordnet = null) => JsonSerializer.Serialize(new
    {
        organisasjonsnummer = orgnr, navn, organisasjonsform = new { kode = "ORGL", beskrivelse = "Organisasjonsledd" },
        institusjonellSektorkode = new { kode = "6100", beskrivelse = "Statsforvaltningen" }, slettedato = slettet, overordnetEnhet = overordnet,
    });

    private static string Id(int i) => i.ToString(CultureInfo.InvariantCulture);

    [Fact]
    public async Task Organiseringen_i_Forvaltningsdatabasen_torrkjoring_skriving_og_ny_kjoring()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var s = Random.Shared.Next(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture);
        var b = Random.Shared.Next(700_000, 799_990);
        int etat = b, hk = b + 1, gruppe = b + 2, m1 = b + 3, m2 = b + 4, skole = b + 5, raad = b + 6, utvalg = b + 7, nord = b + 8;
        var depNavn = $"Prøvedepartementet {s}";
        var dep = new Virksomhet { Id = Guid.NewGuid(), Navn = depNavn };
        var vesenet = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVEVESENET {s}", Organisasjonsnummer = "5" + s };
        var kjent = new Virksomhet { Id = Guid.NewGuid(), Navn = $"NORD PRØVEDISTRIKT {s}", Organisasjonsnummer = "1" + s };
        var skolen = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVESKOLEN {s}", Organisasjonsnummer = "3" + s };
        var radet = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVERÅDET {s}", Organisasjonsnummer = "8" + s };
        db.Virksomheter.AddRange(dep, vesenet, kjent, skolen, radet);
        // Koblingene fra den statlige kjøringen (#557): etaten og hovedkontoret ble koblet til samme aktør.
        foreach (var (enhet, navn) in new[] { (etat, $"Prøvevesenet {s}"), (hk, $"Prøvevegdirektoratet {s}") })
        {
            db.VirksomhetEksterneReferanser.Add(new VirksomhetEksternReferanseEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = vesenet.Id, Kilde = "forvaltningsdatabasen", EksternId = Id(enhet), EksterntNavn = navn, Lenke = "x",
                Koblingsregel = "orgnr", Sitering = "x", OppdagelsesKilde = ForvaltningsdatabaseStatligeTjeneste.OppdagelsesKilde,
                Godkjenning = Strukturkanter.MaskineltForeslatt, OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
            });
        }
        // Juristrettingen: en navneform med sekretariatets navn, og vedtektene der navnet står.
        var rk = Guid.NewGuid();
        var eli = $"https://lovdata.no/eli/forskrift/2097/01/01/{s}/nor";
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = rk, Doctype = "doc", Kildetype = "Forskrift", Status = "Gjeldende", Importrolle = "referanse", Tittel = $"Vedtekter for Prøvefondet {s}", Eli = eli,
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        db.RettskildeNoder.Add(new RettskildeNodeEntitet
        {
            Id = Guid.NewGuid(), RettskildeId = rk, Eid = eli + "/§5/ledd-1", KildeId = "ledd-1", NodeType = "ledd",
            Tekst = $"Prøvefondet {s} er et statlig forvaltningsorgan.", Sorteringsrekkefolge = 1,
        });
        var fond = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVEFONDET {s}", Organisasjonsnummer = "0" + s[1..] + "1" };
        db.Virksomheter.Add(fond);
        var navneform = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = "virksomhet", VirksomhetReferanseId = fond.Id, Navneformgrunn = "gjeldende", Term = $"Prøvefondet {s}, Sekretariatet",
            Status = "publisert", Godkjenning = Strukturkanter.MaskineltForeslatt, Kunnskapsstatus = Strukturkanter.EksterntDokumentert,
            KildeUtenforKorpusTekst = "x", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(navneform);
        await db.SaveChangesAsync();

        var tabell = JsonSerializer.Serialize(new
        {
            dato = "2026-12-10", antall = 9,
            rader = new[]
            {
                Rad(etat, $"Prøvevesenet {s}", "33", "10", "5" + s, depNavn), Rad(hk, $"Prøvevegdirektoratet {s}", "20", "11", "6" + s, depNavn),
                Rad(gruppe, $"Prøvedistriktene {s}", "33", "20", null, depNavn), Rad(m1, $"Nord prøvedistrikt {s}", "33", "21", "1" + s, depNavn),
                Rad(m2, $"Sør prøvedistrikt {s}", "33", "21", "2" + s, depNavn), Rad(skole, $"Prøveskolen {s}", "33", "21", "3" + s, depNavn),
                Rad(raad, $"Prøverådet {s}", "33", "0", "7" + s, depNavn), Rad(utvalg, $"Prøveutvalget {s}", "33", "0", "9" + s, depNavn),
                Rad(nord, $"Prøveskole nord {s}", "33", "0", "4" + s, depNavn),
            },
        });
        var enheter = new Dictionary<int, string>
        {
            [etat] = Enhet(etat, 10, 1000, depNavn), [hk] = Enhet(hk, 11, etat, "Prøvevesenet"), [gruppe] = Enhet(gruppe, 20, hk, "Prøvevegdirektoratet"),
            [m1] = Enhet(m1, 21, gruppe, "Prøvedistriktene"), [m2] = Enhet(m2, 21, gruppe, "Prøvedistriktene"), [skole] = Enhet(skole, 21, etat, "Prøvevesenet"),
            [raad] = Enhet(raad, 0, 1000, depNavn), [utvalg] = Enhet(utvalg, 0, etat, "Prøvevesenet"), [nord] = Enhet(nord, 0, 1000, depNavn),
        };
        var hovedenheter = new Dictionary<string, string>
        {
            ["2" + s] = Brreg("2" + s, $"SØR PRØVEDISTRIKT {s}"), ["9" + s] = Brreg("9" + s, $"PRØVEUTVALGET {s}", slettet: "2026-01-19"),
        };
        var underenheter = new Dictionary<string, string>
        {
            ["6" + s] = Brreg("6" + s, $"PRØVEVESENET {s} PRØVEVEGDIREKTORATET", overordnet: "5" + s),
            ["7" + s] = Brreg("7" + s, $"PRØVERÅDET {s}", overordnet: "8" + s),
            ["4" + s] = Brreg("4" + s, $"PRØVESKOLE NORD {s}", overordnet: "0" + s),
        };
        var handler = new FalskHandler(u =>
        {
            var siste = u.AbsolutePath.Split('/')[^1];
            return u.Host switch
            {
                "forvaltningsdatabasen-api.sikt.no" when u.AbsolutePath == "/api/v1/tabell" => (HttpStatusCode.OK, tabell),
                "forvaltningsdatabasen-api.sikt.no" when int.TryParse(siste, out var id) && enheter.TryGetValue(id, out var e) => (HttpStatusCode.OK, e),
                "data.brreg.no" when u.AbsolutePath.Contains("/underenheter/", StringComparison.Ordinal) && underenheter.TryGetValue(siste, out var ue) => (HttpStatusCode.OK, ue),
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
            var statlige = new ForvaltningsdatabaseStatligeTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db));
            var etater = new ForvaltningsdatabaseEtatHovedkontorTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db));
            var grupper = new ForvaltningsdatabaseGrupperTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db));
            var retting = new ForvaltningsdatabaseJuristrettinger(db,
                [new FdbNavneformRetting(navneform.Id, "Prøvefondet", $"Prøvefondet {s}", eli, eli + "/§5/ledd-1", "test")]);
            var dato = new DateOnly(2026, 12, 10);

            // ---- Tørrkjøring ----
            Assert.Single((await retting.KjorAsync(skriv: false, "test")).Endringer);
            var st = await statlige.KjorAsync(skriv: false, "test", dato);
            Assert.Equal(("a", "A3"), st.Avstemming.Where(r => r.FdbId == raad).Select(r => (r.Utfall, r.Regel)).Single());
            Assert.Equal(("b", "B2"), st.Avstemming.Where(r => r.FdbId == utvalg).Select(r => (r.Utfall, r.Regel)).Single());
            Assert.Equal(("b", "B3"), st.Avstemming.Where(r => r.FdbId == nord).Select(r => (r.Utfall, r.Regel)).Single());
            var et = await etater.KjorAsync(skriv: false, "test", dato);
            Assert.Equal("E7", et.Par.Single(p => p.Etat.FdbId == etat).Regel);
            Assert.False(await db.Virksomheter.AnyAsync(v => v.Navn == $"Prøvevegdirektoratet {s}" || v.Navn == $"Prøveutvalget {s}"));
            Assert.Equal($"Prøvefondet {s}, Sekretariatet", (await db.Begreper.AsNoTracking().SingleAsync(x => x.Id == navneform.Id)).Term);

            // ---- Skriving: juristrettingen, de statlige, etat og hovedkontor, så gruppene ----
            await retting.KjorAsync(skriv: true, "test");
            var nf = await db.Begreper.AsNoTracking().SingleAsync(x => x.Id == navneform.Id);
            Assert.Equal(($"Prøvefondet {s}", Strukturkanter.Tekstfunn, rk, Strukturkanter.MaskineltForeslatt), (nf.Term, nf.Kunnskapsstatus, nf.LovkildeId!.Value, nf.Godkjenning));

            await statlige.KjorAsync(skriv: true, "test", dato);
            var raadKobling = await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(raad));
            Assert.Equal((radet.Id, "orgnr"), (raadKobling.VirksomhetId, raadKobling.Koblingsregel));
            var utvalget = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Navn == $"Prøveutvalget {s}");
            Assert.Null(utvalget.Organisasjonsnummer);
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == utvalget.Id && k.TilVirksomhetId == vesenet.Id));
            var skoleNord = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Navn == $"Prøveskole nord {s}");
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == skoleNord.Id && k.TilVirksomhetId == dep.Id));

            await etater.KjorAsync(skriv: true, "test", dato);
            var dir = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Navn == $"Prøvevegdirektoratet {s}");
            Assert.Equal(dir.Id, (await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(hk))).VirksomhetId);
            Assert.Equal(vesenet.Id, (await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(etat))).VirksomhetId);
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "ledes_av" && k.FraVirksomhetId == vesenet.Id && k.TilVirksomhetId == dir.Id));
            var delAv = await db.Strukturkanter.AsNoTracking().SingleAsync(k => k.Kategori == Strukturkanter.Organtilhorighet && k.FraVirksomhetId == dir.Id);
            Assert.Equal((vesenet.Id, Strukturkanter.MaskineltForeslatt, Strukturkanter.EksterntDokumentert), (delAv.TilVirksomhetId!.Value, delAv.Status, delAv.Kunnskapsstatus));

            var gr = await grupper.KjorAsync(skriv: true, "test", dato);
            Assert.Equal("D1", gr.EnheterIEtat!.Single(x => x.FdbId == skole).Regel);
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "del_av" && k.FraVirksomhetId == skolen.Id && k.TilVirksomhetId == vesenet.Id));
            var sor = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Organisasjonsnummer == "2" + s);
            foreach (var medlem in new[] { kjent.Id, sor.Id })
                Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == medlem && k.TilVirksomhetId == dir.Id));

            // ---- Ny kjøring ----
            Assert.Empty((await retting.KjorAsync(skriv: true, "test")).Endringer);
            Assert.Empty((await statlige.KjorAsync(skriv: true, "test", dato)).Skrivinger);
            var etAndre = await etater.KjorAsync(skriv: true, "test", dato);
            Assert.Empty(etAndre.Skrivinger);
            Assert.Equal(("E1", "A0"), etAndre.Par.Where(p => p.Etat.FdbId == etat).Select(p => (p.Regel, p.Hovedkontor.Regel)).Single());
            Assert.Empty((await grupper.KjorAsync(skriv: true, "test", dato)).Skrivinger);
            Assert.Equal(1, await db.Virksomheter.CountAsync(v => v.Navn == $"Prøvevegdirektoratet {s}"));
        }
        finally
        {
            ForvaltningsdatabaseKlient.Pause = TimeSpan.FromMilliseconds(300);
        }
    }

    /// <summary>
    /// [Prosjekteierens avgjørelse 2026-12-11] De tre reglene som fjernet E4: to hovedenheter med samme navn deles (E9, Tolletaten), hovedkontoret som bare er
    /// en underenhet av etatens aktør er samme aktør koblet til begge (E5, NIBIO), og en etat uten orgnr med hovedkontorets navn er samme aktør (E5,
    /// Hovedredningssentralen). En enhet i hovedkontoret som bare er underenhet av aktøren, blir organisatorisk enhet med G del_av når prosjekteieren
    /// har bedt om den (D2), egen aktør når en forskrift navngir den (D5), og ellers ingen oppføring, bare en kobling fra den overordnede (D6).
    /// </summary>
    [Fact]
    public async Task E4_parene_deles_eller_blir_en_aktor_etter_registeret()
    {
        await using var db = _fixture.NyDbContext();
        await Strukturkanter.SeedStartsettAsync(db);
        var s = Random.Shared.Next(10_000_000, 99_999_999).ToString(CultureInfo.InvariantCulture);
        var b = Random.Shared.Next(800_000, 899_990);
        int tEtat = b, tHk = b + 1, kEtat = b + 2, kHk = b + 3, hEtat = b + 4, hHk = b + 5, hNord = b + 6, kAvd = b + 7, tSkole = b + 8;
        var depNavn = $"Prøvedepartementet {s}";
        var dep = new Virksomhet { Id = Guid.NewGuid(), Navn = depNavn };
        var toll = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVETOLL {s}", Organisasjonsnummer = "2" + s };
        var kyst = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVEKYST {s}", Organisasjonsnummer = "3" + s };
        var redning = new Virksomhet { Id = Guid.NewGuid(), Navn = $"PRØVEREDNING {s}", Organisasjonsnummer = "4" + s };
        db.Virksomheter.AddRange(dep, toll, kyst, redning);
        var tollNavneform = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = "virksomhet", VirksomhetReferanseId = toll.Id, Navneformgrunn = "gjeldende", Term = $"Prøvetoll {s}",
            Status = "publisert", OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(tollNavneform);
        // D5: en forskrift navngir skolen under hovedkontoret.
        var rk = Guid.NewGuid();
        var eli = $"https://lovdata.no/eli/forskrift/2096/01/01/{s}/nor";
        db.Rettskilder.Add(new RettskildeEntitet
        {
            Id = rk, Doctype = "act", Kildetype = "Forskrift", Status = "Gjeldende", Tittel = $"Forskrift om prøveskolen {s}", Eli = eli, AknXml = "<akomaNtoso/>",
            OpprettetAv = "test", OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
        db.RettskildeNoder.Add(new RettskildeNodeEntitet
        {
            Id = Guid.NewGuid(), RettskildeId = rk, Eid = eli + "/§1/ledd-1", KildeId = "ledd-1", NodeType = "ledd",
            Tekst = $"Prøvetollskolen {s} gir utdanning.", Sorteringsrekkefolge = 1,
        });
        await db.SaveChangesAsync();

        var tabell = JsonSerializer.Serialize(new
        {
            dato = "2026-12-11", antall = 9,
            rader = new[]
            {
                Rad(tEtat, $"Prøvetoll {s}", "33", "10", "1" + s, depNavn), Rad(tHk, $"Prøvetoll {s}", "20", "11", "2" + s, depNavn),
                Rad(kEtat, $"Prøvekyst {s}", "33", "10", "3" + s, depNavn), Rad(kHk, $"Prøvekyst {s}", "20", "11", "5" + s, depNavn),
                Rad(hEtat, $"Prøveredning {s}", "33", "10", null, depNavn), Rad(hHk, $"Prøveredning {s}", "33", "11", "4" + s, depNavn),
                Rad(hNord, $"Prøveredning nord {s}", "33", "21", "6" + s, depNavn),
                Rad(kAvd, $"Prøvekyst avd Ås {s}", "33", "21", "7" + s, depNavn), Rad(tSkole, $"Prøvetollskolen {s}", "33", "21", "8" + s, depNavn),
            },
        });
        var enheter = new Dictionary<int, string>
        {
            [tEtat] = Enhet(tEtat, 10, 1000, depNavn), [tHk] = Enhet(tHk, 11, tEtat, "Prøvetoll"),
            [kEtat] = Enhet(kEtat, 10, 1000, depNavn), [kHk] = Enhet(kHk, 11, kEtat, "Prøvekyst"),
            [hEtat] = Enhet(hEtat, 10, 1000, depNavn), [hHk] = Enhet(hHk, 11, hEtat, "Prøveredning"), [hNord] = Enhet(hNord, 21, hHk, "Prøveredning"),
            [kAvd] = Enhet(kAvd, 21, kHk, "Prøvekyst"), [tSkole] = Enhet(tSkole, 21, tHk, "Prøvetoll"),
        };
        var hovedenheter = new Dictionary<string, string> { ["1" + s] = Brreg("1" + s, $"PRØVETOLL {s}") };
        var underenheter = new Dictionary<string, string>
        {
            ["5" + s] = Brreg("5" + s, $"PRØVESTED ÅS {s}", overordnet: "3" + s), // NIBIO ÅS under NIBIO: et annet navn enn aktøren
            ["6" + s] = Brreg("6" + s, $"PRØVEREDNING {s} NORD", overordnet: "4" + s),
            ["7" + s] = Brreg("7" + s, $"PRØVEKYST AVD ÅS {s}", overordnet: "3" + s), // som en avdeling i Bufdir
            ["8" + s] = Brreg("8" + s, $"PRØVETOLLSKOLEN {s}", overordnet: "2" + s),
        };
        var handler = new FalskHandler(u =>
        {
            var siste = u.AbsolutePath.Split('/')[^1];
            return u.Host switch
            {
                "forvaltningsdatabasen-api.sikt.no" when u.AbsolutePath == "/api/v1/tabell" => (HttpStatusCode.OK, tabell),
                "forvaltningsdatabasen-api.sikt.no" when int.TryParse(siste, out var id) && enheter.TryGetValue(id, out var e) => (HttpStatusCode.OK, e),
                "data.brreg.no" when u.AbsolutePath.Contains("/underenheter/", StringComparison.Ordinal) && underenheter.TryGetValue(siste, out var ue) => (HttpStatusCode.OK, ue),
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
            var etater = new ForvaltningsdatabaseEtatHovedkontorTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db));
            // D2 bare for enhetene prosjekteieren har bedt om (her den oppdiktede redningssentralen).
            var grupper = new ForvaltningsdatabaseGrupperTjeneste(db, fdb, brreg, new StrukturkantTjeneste(db), new HashSet<int> { hNord });
            var dato = new DateOnly(2026, 12, 11);

            var torr = await etater.KjorAsync(skriv: false, "test", dato);
            Assert.DoesNotContain(torr.Par, p => p.Regel == "E4");
            Assert.Equal("E9", torr.Par.Single(p => p.Etat.FdbId == tEtat).Regel);
            Assert.Equal("E5", torr.Par.Single(p => p.Etat.FdbId == kEtat).Regel);
            Assert.Equal("E5", torr.Par.Single(p => p.Etat.FdbId == hEtat).Regel);

            await etater.KjorAsync(skriv: true, "test", dato);
            // E9: etaten blir ny aktør med sitt orgnr, og aktøren som står (hovedkontoret), får typen i navnet. Navneformen beholder id-en.
            var tollEtat = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Organisasjonsnummer == "1" + s);
            Assert.Equal($"Prøvetoll {s} (hovedkontor)", (await db.Begreper.AsNoTracking().SingleAsync(x => x.Id == tollNavneform.Id)).Term);
            Assert.True(await db.Begreper.AnyAsync(x => x.VirksomhetReferanseId == tollEtat.Id && x.Term == $"Prøvetoll {s}"));
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "ledes_av" && k.FraVirksomhetId == tollEtat.Id && k.TilVirksomhetId == toll.Id));
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "del_av" && k.FraVirksomhetId == toll.Id && k.TilVirksomhetId == tollEtat.Id));
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == tollEtat.Id && k.TilVirksomhetId == dep.Id));
            // E5: én aktør, koblet til begge, uten ledes_av.
            foreach (var (aktor, ider) in new[] { (kyst.Id, new[] { kEtat, kHk }), (redning.Id, new[] { hEtat, hHk }) })
            {
                foreach (var id in ider)
                    Assert.Equal(aktor, (await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(id))).VirksomhetId);
                Assert.False(await db.Strukturkanter.AnyAsync(k => k.Typekode == "ledes_av" && k.FraVirksomhetId == aktor));
            }

            // D2: enheten i hovedkontoret er bare underenhet av aktøren: organisatorisk enhet uten orgnr, G del_av, ingen R.
            var gr = await grupper.KjorAsync(skriv: true, "test", dato);
            Assert.Equal("D2", gr.EnheterIEtat!.Single(x => x.FdbId == hNord).Regel);
            var nord = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Navn == $"Prøveredning nord {s}");
            Assert.Equal(("organisatorisk_enhet", (string?)null), (nord.Aktortype, nord.Organisasjonsnummer));
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "del_av" && k.FraVirksomhetId == nord.Id && k.TilVirksomhetId == redning.Id));
            Assert.False(await db.Strukturkanter.AnyAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == nord.Id));
            Assert.Equal(nord.Id, (await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(hNord))).VirksomhetId);

            // D6: avdelingen (som en avdeling i Bufdir) blir ingen oppføring, men den overordnede aktøren er koblet til enheten.
            Assert.Equal("D6", gr.EnheterIEtat!.Single(x => x.FdbId == kAvd).Regel);
            Assert.False(await db.Virksomheter.AnyAsync(v => v.Navn == $"Prøvekyst avd Ås {s}"));
            Assert.Equal(kyst.Id, (await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(kAvd))).VirksomhetId);

            // D5: forskriften navngir skolen, så den blir egen aktør (uten orgnr: Enhetsregisteret har den bare som underenhet), med G del_av og uten R.
            Assert.Equal("D5", gr.EnheterIEtat!.Single(x => x.FdbId == tSkole).Regel);
            var skolen = await db.Virksomheter.AsNoTracking().SingleAsync(v => v.Navn == $"Prøvetollskolen {s}");
            Assert.Equal(((string?)null, (string?)null), (skolen.Organisasjonsnummer, skolen.Aktortype));
            Assert.True(await db.Strukturkanter.AnyAsync(k => k.Typekode == "del_av" && k.FraVirksomhetId == skolen.Id && k.TilVirksomhetId == toll.Id));
            Assert.False(await db.Strukturkanter.AnyAsync(k => k.Typekode == "administrativt_underordnet" && k.FraVirksomhetId == skolen.Id));
            Assert.Equal(skolen.Id, (await db.VirksomhetEksterneReferanser.AsNoTracking().SingleAsync(x => x.EksternId == Id(tSkole))).VirksomhetId);

            // Ny kjøring: ingenting.
            var andre = await etater.KjorAsync(skriv: true, "test", dato);
            Assert.Empty(andre.Skrivinger);
            Assert.Equal("E1", andre.Par.Single(p => p.Etat.FdbId == tEtat).Regel);
            Assert.Empty((await grupper.KjorAsync(skriv: true, "test", dato)).Skrivinger);
        }
        finally
        {
            ForvaltningsdatabaseKlient.Pause = TimeSpan.FromMilliseconds(300);
        }
    }
}

using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10] Det de tre tjenestene for Forvaltningsdatabasen skriver likt: katalogen det avstemmes mot, en ny aktør
/// med navneform, og koblingen fra en aktør til en enhet (<see cref="VirksomhetEksternReferanseEntitet"/>). Flyttet ut av
/// <see cref="ForvaltningsdatabaseStatligeTjeneste"/> (docs/37 §11.4) uten endring i hva som skrives, så klassene for enheter i gruppe
/// (<see cref="ForvaltningsdatabaseGrupperTjeneste"/>) og etat og hovedkontor (<see cref="ForvaltningsdatabaseEtatHovedkontorTjeneste"/>) skriver på samme
/// måte. Alt er <c>maskinelt_foreslatt</c> med oppdagelseskilden til tjenesten som kaller. Databasen er aldri hjemmel (CLAUDE.md §24).
/// </summary>
public static class FdbSkriving
{
    public const string Kilde = ForvaltningsdatabaseKlient.KildeFdb;

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Domstolsetaten (13657) og hovedkontoret Domstoladministrasjonen (13658) i
    /// Forvaltningsdatabasen. Kantene til og i Domstolsetaten og gruppene under den følger organiseringen der, men får <see cref="Domstolsmerknad"/>.</summary>
    public static readonly IReadOnlySet<int> Domstolsetaten = new HashSet<int> { 13657, 13658 };

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Merknaden (kantens <c>kommentar</c>) på kantene til og i Domstolsetaten og lagmannsrettene.</summary>
    public const string Domstolsmerknad =
        "Kanten følger organiseringen i Forvaltningsdatabasen. Den gir ikke departementet eller Domstoladministrasjonen instruksjonsmyndighet over "
        + "domstolene. Statens myndigheter skal sikre en uavhengig administrasjon av domstolene og domstolenes og dommernes uavhengighet "
        + "(Grunnloven §§ 91 og 95), og Domstoladministrasjonen sørger for den sentrale administrasjonen av domstolene (domstolloven § 33). "
        + "Myndighet kommer bare fra loven (prosjekteierens avgjørelse 2026-12-11).";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] <see cref="Domstolsmerknad"/> når ett av leddene (enheten, gruppen eller den
    /// overordnede i Forvaltningsdatabasen) er i <see cref="Domstolsetaten"/>, ellers null.</summary>
    public static string? DomstolsmerknadFor(params int?[] ledd) =>
        ledd.Any(l => l is { } x && Domstolsetaten.Contains(x)) ? Domstolsmerknad : null;

    /// <summary>Aktørene det avstemmes mot: ikke kommuner, fylkeskommuner, avviste eller erstattede, med registernavnet og navneformene (ikke utgåtte,
    /// generiske eller avviste).</summary>
    public static async Task<List<FdbKatalogaktor>> LesKatalogAsync(RegelIdeDbContext db, CancellationToken ct)
    {
        var aktorer = await db.Virksomheter.AsNoTracking()
            .Where(v => v.Godkjenning != Strukturkanter.Avvist && v.ErstattetAvId == null
                && (v.Forvaltningsniva == null || (v.Forvaltningsniva != "kommune" && v.Forvaltningsniva != "fylkeskommune")))
            .Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer, v.Livsstatus }).ToListAsync(ct);
        var ider = aktorer.Select(a => a.Id).ToList();
        var former = await db.Begreper.AsNoTracking()
            .Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null && ider.Contains(b.VirksomhetReferanseId.Value)
                && b.Entitetsstatus == "gjeldende" && b.Godkjenning != Strukturkanter.Avvist
                && (b.Navneformgrunn == null || (b.Navneformgrunn != "utgatt" && b.Navneformgrunn != "generisk")))
            .Select(b => new { Id = b.VirksomhetReferanseId!.Value, b.Term }).ToListAsync(ct);
        var perAktor = former.ToLookup(f => f.Id, f => f.Term);
        return aktorer.Select(a => new FdbKatalogaktor(a.Id, a.Navn, a.Organisasjonsnummer, a.Livsstatus == "nedlagt",
            [a.Navn, .. perAktor[a.Id]])).ToList();
    }

    /// <summary>Kilden der navnet står ordrett flest ganger (gjeldende, ikke merknad), med lov foran forskrift. Null når det ikke står der.</summary>
    public static async Task<(Guid RettskildeId, string Eid, string Tittel)?> VelgNavnekildeAsync(RegelIdeDbContext db, string navn, CancellationToken ct)
    {
        var treff = await db.RettskildeNoder.AsNoTracking()
            .Where(x => x.Entitetsstatus == "gjeldende" && !x.ErMerknad && x.Tekst != null && x.Eid != null && x.Tekst.Contains(navn))
            .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && r.Status == "Gjeldende"), x => x.RettskildeId, r => r.Id,
                (x, r) => new { x.RettskildeId, x.Eid, x.Sorteringsrekkefolge, r.Tittel, r.Kildetype })
            .Take(2000).ToListAsync(ct);
        var beste = treff.GroupBy(x => x.RettskildeId).OrderByDescending(g => g.Count()).ThenBy(g => g.First().Kildetype == "Lov" ? 0 : 1)
            .ThenBy(g => g.Key).Select(g => g.OrderBy(x => x.Sorteringsrekkefolge).First()).FirstOrDefault();
        return beste is null ? null : (beste.RettskildeId, beste.Eid!, beste.Tittel ?? "");
    }

    /// <summary>
    /// En ny aktør med en gjeldende navneform, begge <c>maskinelt_foreslatt</c>. Med <paramref name="brreg"/> er navnet registernavnet rått (#158),
    /// med orgnr, organisasjonsform og sektorkode. Uten (enheten har ikke et aktivt orgnr i Enhetsregisteret) er navnet Forvaltningsdatabasens og
    /// orgnr tomt, som for en aktør lovteksten oppretter (docs/20 §2.10). Forvaltningsnivået settes ikke (docs/20 §7.2). Navneformen er
    /// <paramref name="fdbNavn"/>: tekstfunn når navnet står ordrett i korpuset, ellers eksternt dokumentert med <paramref name="fdbTekst"/>.
    /// </summary>
    public static async Task<Virksomhet> OpprettAktorAsync(RegelIdeDbContext db, BrregEnhet? brreg, string fdbNavn, int fdbId, string fdbTekst,
        string oppdagelsesKilde, string avgjorelse, string bruker, CancellationToken ct)
    {
        var aktor = new Virksomhet
        {
            Id = Guid.NewGuid(),
            Navn = brreg?.Navn ?? fdbNavn, // [LÅST, #158] registernavnet rått når det finnes
            Organisasjonsnummer = brreg?.Organisasjonsnummer,
            OrganisasjonsformKode = brreg?.Organisasjonsform?.Kode,
            Sektorkode = brreg?.InstitusjonellSektorkode?.Kode,
            Forvaltningsniva = null, // docs/20 §7.2: bare KOMM/FYLK settes automatisk
            Aktortype = brreg is null ? null : Nodetyper.UtledAktortypeAutomatisk(brreg.Organisasjonsform?.Kode, null),
            OverordnetEnhetId = brreg?.OverordnetEnhet is { } mor
                ? await db.Virksomheter.Where(x => x.Organisasjonsnummer == mor).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct) : null,
            SistBrregSynkronisert = brreg is null ? null : DateOnly.FromDateTime(DateTime.UtcNow),
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true,
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = oppdagelsesKilde,
        };
        db.Virksomheter.Add(aktor);
        if (!string.IsNullOrWhiteSpace(brreg?.Hjemmeside))
            db.VirksomhetNettsider.Add(new VirksomhetNettsideEntitet { Id = Guid.NewGuid(), VirksomhetId = aktor.Id, Url = brreg.Hjemmeside, Type = "Hovedside" });
        db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", aktor.Id, virksomhetId: null, "opprettet", bruker));

        var kilde = await VelgNavnekildeAsync(db, fdbNavn, ct);
        var nf = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Begrepskategori = "virksomhet", VirksomhetReferanseId = aktor.Id, Navneformgrunn = "gjeldende", Term = fdbNavn,
            Status = "publisert", Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = oppdagelsesKilde, OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        if (kilde is { } k)
        {
            nf.LovkildeId = k.RettskildeId;
            nf.LovreferanseEid = k.Eid;
            nf.Kunnskapsstatus = Strukturkanter.Tekstfunn;
            nf.Begrunnelse = $"Maskinelt forslag ({avgjorelse}), ikke vurdert av et menneske. Navnet er Forvaltningsdatabasens og står ordrett i "
                + $"{k.Tittel} ({k.Eid}). Bestemmelsen er der navnet står, ikke nødvendigvis der aktøren opprettes. {fdbTekst}";
        }
        else
        {
            nf.Kunnskapsstatus = Strukturkanter.EksterntDokumentert;
            nf.KildeUtenforKorpusType = Strukturkanter.Register;
            nf.KildeUtenforKorpusDokumentasjon = Strukturkanter.Sekundaer;
            nf.KildeUtenforKorpusTekst = fdbTekst;
            nf.KildeUtenforKorpusLenker = [ForvaltningsdatabaseKlient.Lenke(fdbId)];
            nf.Begrunnelse = $"Maskinelt forslag ({avgjorelse}), ikke vurdert av et menneske. Navnet står ikke ordrett i korpuset; det er "
                + "Forvaltningsdatabasens navn, som ikke er hjemmel (CLAUDE.md §24).";
        }
        db.Begreper.Add(nf);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        return aktor;
    }

    /// <summary>Hvilken navneform en ny aktør får, og hvor (til tørrkjøringens skrivingsliste).</summary>
    public static async Task<string> NavneformTekstAsync(RegelIdeDbContext db, string navn, CancellationToken ct) =>
        await VelgNavnekildeAsync(db, navn, ct) is { } k ? $"navneform «{navn}» (tekstfunn {k.Eid})" : $"navneform «{navn}» (eksternt dokumentert)";

    /// <summary>Én enhet i koblingen: id, navn, grunnenhet og tilknytningsform i Forvaltningsdatabasen.</summary>
    public sealed record Enhetsledd(int Id, string Navn, string Grunnenhet, int? Tilknytningsform);

    /// <summary>
    /// Kobler aktøren til enhetene. En enhet som alt er koblet til aktøren, hoppes over; en enhet som er koblet til en annen aktør, kobles ikke om
    /// (den rapporteres i <paramref name="ikkeGjort"/>). Idempotent også innenfor én kjøring.
    /// </summary>
    public static async Task KoblAsync(RegelIdeDbContext db, Guid aktorId, IEnumerable<Enhetsledd> enheter, string? departement, string regel,
        string sitering, string oppdagelsesKilde, bool skriv, string bruker, List<string> skrivinger, List<string> ikkeGjort, CancellationToken ct)
    {
        foreach (var (id, navn, ge, tf) in enheter)
        {
            var eid = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var finnes = await db.VirksomhetEksterneReferanser.Where(x => x.Kilde == Kilde && x.EksternId == eid)
                .Select(x => new { x.VirksomhetId, x.OppdagelsesKilde }).FirstOrDefaultAsync(ct);
            if (finnes is not null)
            {
                // Etat og hovedkontor som er delt med vilje (ForvaltningsdatabaseEtatHovedkontorTjeneste), rapporteres ikke på nytt.
                if (finnes.VirksomhetId != aktorId && finnes.OppdagelsesKilde != ForvaltningsdatabaseEtatHovedkontorTjeneste.OppdagelsesKilde)
                    ikkeGjort.Add($"{id} {navn}: enheten er alt koblet til en annen aktør ({finnes.VirksomhetId})");
                continue;
            }
            if (db.VirksomhetEksterneReferanser.Local.Any(x => x.Kilde == Kilde && x.EksternId == eid)) continue;
            skrivinger.Add($"kobling: {navn} ({id}) → aktør {aktorId} ({regel})");
            if (!skriv) continue;
            db.VirksomhetEksterneReferanser.Add(new VirksomhetEksternReferanseEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = aktorId, Kilde = Kilde, EksternId = eid, EksterntNavn = navn,
                Lenke = ForvaltningsdatabaseKlient.Lenke(id), Koblingsregel = regel,
                Sitering = $"Forvaltningsdatabasen: enhet {id} «{navn}», grunnenhet {ge}, tilknytningsform {tf?.ToString() ?? "?"}, "
                    + $"overordnet departement {departement ?? "?"}. {sitering}",
                Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = oppdagelsesKilde, OpprettetAv = bruker,
                OpprettetTidspunkt = DateTimeOffset.UtcNow,
            });
        }
    }

    /// <summary>Departementet som én aktiv, ikke avvist aktør med navnet (uten skille på store og små bokstaver). Ellers null: det gjettes ikke.</summary>
    public static async Task<(Guid Id, string Navn)?> FinnDepartementAsync(RegelIdeDbContext db, string? navn, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(navn)) return null;
        var n = navn.Trim().ToLower();
        var treff = await db.Virksomheter.AsNoTracking()
            .Where(v => v.Navn.ToLower() == n && v.Livsstatus == null && v.Godkjenning != Strukturkanter.Avvist && v.ErstattetAvId == null)
            .Select(v => new { v.Id, v.Navn }).Take(2).ToListAsync(ct);
        return treff.Count == 1 ? (treff[0].Id, treff[0].Navn) : null;
    }

    /// <summary>Aktøren en enhet i Forvaltningsdatabasen er koblet til (koblingen er ikke avvist). Med <paramref name="sikreFra"/> telles bare
    /// koblinger som er godkjent av et menneske eller skrevet av den oppdagelseskilden.</summary>
    public static async Task<(Guid Id, string Navn)?> KobletAktorAsync(RegelIdeDbContext db, int fdbId, CancellationToken ct, string? sikreFra = null)
    {
        var eid = fdbId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var q = db.VirksomhetEksterneReferanser.Where(x => x.Kilde == Kilde && x.EksternId == eid && x.Godkjenning != Strukturkanter.Avvist);
        if (sikreFra is not null) q = q.Where(x => x.OppdagelsesKilde == sikreFra || x.Godkjenning != Strukturkanter.MaskineltForeslatt);
        var treff = await q.Join(db.Virksomheter, x => x.VirksomhetId, v => v.Id, (x, v) => new { v.Id, v.Navn }).Distinct().Take(2).ToListAsync(ct);
        return treff.Count == 1 ? (treff[0].Id, treff[0].Navn) : null;
    }

    /// <summary>
    /// [Prosjekteierens føring 2026-12-10: de organisatoriske relasjonene følger organiseringen i Forvaltningsdatabasen] Den nærmeste overordnede
    /// enheten som aktør hos oss: departementet (på navn) når den overordnede er departementet, ellers aktøren den overordnede enheten er koblet til.
    /// Null når den ikke er én aktør hos oss; det gjettes ikke.
    /// </summary>
    public static async Task<(Guid Id, string Navn)?> OverordnetAktorAsync(RegelIdeDbContext db, int? overordnetId, int? departementId, string? departement,
        CancellationToken ct) =>
        overordnetId is not { } o ? null
            : o == departementId ? await FinnDepartementAsync(db, departement, ct)
            : await KobletAktorAsync(db, o, ct);

    /// <summary>
    /// Én strukturkant mellom to aktører, eksternt dokumentert (register, sekundær) med Sikts sitering, som maskinelt forslag. Idempotent: finnes
    /// kanten, skrives ingenting; er den avvist før, rapporteres det. Med <paramref name="ettOverordnet"/> skrives kanten ikke når aktøren alt har en
    /// kant av samme type (ikke avvist) til en annen aktør: eksisterende kanter flyttes ikke. <paramref name="fra"/> og <paramref name="til"/> er null
    /// for en aktør som opprettes i samme kjøring (tørrkjøring). Returnerer kantens id når den finnes eller skrives.
    /// </summary>
    public static async Task<Guid?> KantAsync(RegelIdeDbContext db, StrukturkantTjeneste strukturkanter, string kategori, string typekode,
        Guid? fra, string fraNavn, Guid? til, string tilNavn, string tekst, int fdbId, string begrunnelse, string oppdagelsesKilde, bool skriv,
        string bruker, List<string> skrivinger, List<string> ikkeGjort, CancellationToken ct, bool ettOverordnet = false, string? kommentar = null)
    {
        var visning = $"{kategori} {typekode}: {fraNavn} → {tilNavn}" + (kommentar is null ? "" : " (med merknad)");
        if (fra is { } f && til is { } t)
        {
            if (f == t) return null;
            var tidligere = await strukturkanter.GjeldendeInklAvviste.Where(k => k.Kategori == kategori && k.Typekode == typekode
                    && k.FraVirksomhetId == f && k.TilVirksomhetId == t)
                .OrderBy(k => k.Status == Strukturkanter.Avvist ? 1 : 0).FirstOrDefaultAsync(ct);
            if (tidligere?.Status == Strukturkanter.Avvist) { ikkeGjort.Add($"{visning}: kanten er avvist før"); return null; }
            if (tidligere is not null) return tidligere.Id;
            if (ettOverordnet)
            {
                var annen = await strukturkanter.GjeldendeInklAvviste.Where(k => k.Kategori == kategori && k.Typekode == typekode && k.FraVirksomhetId == f
                        && k.Status != Strukturkanter.Avvist && k.TilVirksomhetId != null && k.TilVirksomhetId != t)
                    .Join(db.Virksomheter, k => k.TilVirksomhetId, v => v.Id, (k, v) => v.Navn).FirstOrDefaultAsync(ct);
                if (annen is not null)
                {
                    ikkeGjort.Add($"{visning}: {fraNavn} har alt {typekode} → {annen}. Eksisterende kanter flyttes ikke.");
                    return null;
                }
            }
        }
        skrivinger.Add(visning);
        if (!skriv || fra is null || til is null) return null;
        return (await strukturkanter.OpprettAsync(new NyStrukturkant(kategori, typekode, Kantnode.Virksomhet(fra.Value), Kantnode.Virksomhet(til.Value),
            KildeUtenforKorpusTekst: tekst, KildeUtenforKorpusLenke: ForvaltningsdatabaseKlient.Lenke(fdbId), Status: Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde: oppdagelsesKilde, KildeUtenforKorpusType: Strukturkanter.Register, KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer,
            Kunnskapsstatus: Strukturkanter.EksterntDokumentert, Begrunnelse: begrunnelse, Kommentar: kommentar), bruker, ct)).Kant.Id;
    }
}

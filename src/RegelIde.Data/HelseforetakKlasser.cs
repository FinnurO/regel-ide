using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Ett medlem i <c>Seed/helseforetak-klasser.json</c>: hovedenheten i Enhetsregisteret, og enheten i Forvaltningsdatabasen når den finnes der.</summary>
public sealed record HelseforetakMedlem(
    [property: JsonPropertyName("organisasjonsnummer")] string Organisasjonsnummer,
    [property: JsonPropertyName("registernavn")] string Registernavn,
    [property: JsonPropertyName("organisasjonsform")] string? Organisasjonsform,
    [property: JsonPropertyName("sektorkode")] string? Sektorkode,
    [property: JsonPropertyName("fdb_id")] int? FdbId = null,
    [property: JsonPropertyName("fdb_navn")] string? FdbNavn = null,
    [property: JsonPropertyName("fdb_orgnr_i_fdb")] bool? FdbOrgnrIFdb = null);

public sealed record HelseforetakListe(
    [property: JsonPropertyName("_kilde")] string Kilde,
    [property: JsonPropertyName("sitering_fdb")] string SiteringFdb,
    [property: JsonPropertyName("regionale_helseforetak")] IReadOnlyList<HelseforetakMedlem> RegionaleHelseforetak,
    [property: JsonPropertyName("helseforetak")] IReadOnlyList<HelseforetakMedlem> Helseforetak);

/// <summary>Svaret på <c>POST /api/klasser/helseforetak[?skriv=true]</c>. Tallene er de skrivingen gir, også i tørrkjøringen (samme arbeid i en
/// transaksjon som rulles tilbake).</summary>
public sealed record HelseforetakKlasserRapport(bool Skrevet, IReadOnlyDictionary<string, int> Tall, IReadOnlyList<string> Skrivinger,
    IReadOnlyList<string> Finnes, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11, docs/38 §11] Klassene «regionalt helseforetak» og «helseforetak», som pasientreiser
/// trenger for ansvarlig og klageinstans (docs/38 §8 punkt 2). Laget som klassen statsforvalter (docs/20 §2.4–2.5: M <c>medlem_av</c> fra hver aktør
/// til klassen) og klassene for grupper i #560, men som egen tjeneste: #560 eier <c>ForvaltningsdatabaseGrupper.cs</c> og er ikke flettet.
/// <list type="bullet">
/// <item><b>Klassene</b> er faste nodebegreper med hjemmel i helseforetaksloven § 2 andre ledd («Regionalt helseforetak er virksomhet som eies av
/// staten alene …») og tredje ledd («Helseforetak er virksomhet som eies av ett eller flere regionale helseforetak …»), tekstfunn. Loven definerer
/// dem, så klassene bygger på loven; Forvaltningsdatabasen har ingen gruppe for dem.</item>
/// <item><b>Medlemmene</b> er de aktive hovedenhetene i Enhetsregisteret med organisasjonsform SÆR og navn som slutter på « RHF» (4) eller « HF» (32),
/// fra <c>Seed/helseforetak-klasser.json</c> (hentet 2026-12-11, aldri ved oppstart). En som ikke er aktør hos oss, blir ny aktør med registernavnet
/// rått (#158). M <c>medlem_av</c> er eksternt dokumentert (register, sekundær): navnet er det eneste tegnet på typen, og vedtakene som oppretter
/// foretakene (§ 8 og § 9), er ikke i korpuset.</item>
/// <item><b>Organiseringen følger Forvaltningsdatabasen</b> (prosjekteierens prinsipp, docs/37 §11.9): de åtte som står der (fire RHF og fire
/// felleseide HF, tilknytningsform 46, nærmeste overordnede Helse- og omsorgsdepartementet) får koblingen til enheten og R
/// <c>administrativt_underordnet</c> departementet, eksternt dokumentert med Sikts sitering. De 28 andre HF-ene står ikke i Forvaltningsdatabasen
/// og får ingen R (eieren etter § 2 tredje ledd er et RHF, men hvilket står ikke i registrene vi leser; det gjettes ikke).</item>
/// </list>
/// Alt nytt er <c>maskinelt_foreslatt</c> med <c>oppdagelses_kilde = monster:helseforetak-klasser</c>. Tørrkjøring er standard; idempotent: en ny
/// kjøring skriver ingenting, og et avvist forslag foreslås ikke på nytt. Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24).
/// </summary>
public sealed class HelseforetakKlasserTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    public const string OppdagelsesKilde = "monster:helseforetak-klasser";
    public const string Ressursnavn = "RegelIde.Data.Seed.helseforetak-klasser.json";
    public const string Helseforetaksloven = "https://lovdata.no/eli/lov/2001/06/15/93/nor";
    public const string RhfTerm = "regionalt helseforetak";
    public const string HfTerm = "helseforetak";
    public const string RhfEid = Helseforetaksloven + "/§2/ledd-2";
    public const string HfEid = Helseforetaksloven + "/§2/ledd-3";
    public const string HelseOgOmsorgsdepartementet = "983887406";
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-11 (pilot sykt barn, docs/38 §11)";

    public static HelseforetakListe LesListe()
    {
        using var strom = typeof(HelseforetakKlasserTjeneste).Assembly.GetManifestResourceStream(Ressursnavn)
            ?? throw new InvalidOperationException($"Fant ikke den innebygde ressursen {Ressursnavn}.");
        return JsonSerializer.Deserialize<HelseforetakListe>(strom) ?? throw new InvalidOperationException($"{Ressursnavn} er tom.");
    }

    public async Task<HelseforetakKlasserRapport> KjorAsync(bool skriv, string bruker, HelseforetakListe? liste = null, CancellationToken ct = default)
    {
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            var rapport = await GjorAsync(liste ?? LesListe(), bruker, ct) with { Skrevet = skriv };
            if (skriv && tx is not null) await tx.CommitAsync(ct);
            else if (tx is not null) await tx.RollbackAsync(ct);
            if (!skriv) db.ChangeTracker.Clear();
            return rapport;
        }
        catch
        {
            if (tx is not null) await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<HelseforetakKlasserRapport> GjorAsync(HelseforetakListe liste, string bruker, CancellationToken ct)
    {
        var skrivinger = new List<string>();
        var finnes = new List<string>();
        var ikkeGjort = new List<string>();
        var tall = new Dictionary<string, int> { ["klasser"] = 0, ["aktorer"] = 0, ["medlemskanter"] = 0, ["koblinger"] = 0, ["r_kanter"] = 0 };

        await KontrollerLovteksten(ct);
        var rhf = await KlasseAsync(RhfTerm, RhfEid,
            "Regionalt helseforetak: virksomhet som eies av staten alene og er opprettet etter helseforetaksloven § 8 (§ 2 andre ledd). Det legger til rette "
            + "for spesialisthelsetjenester i helseregionen og eier helseforetakene. Klassen leses distributivt: hvert regionalt helseforetak for sin helseregion.",
            bruker, skrivinger, finnes, ikkeGjort, tall, ct);
        var hf = await KlasseAsync(HfTerm, HfEid,
            "Helseforetak: virksomhet som eies av ett eller flere regionale helseforetak eller helseforetak og er opprettet etter helseforetaksloven § 9 "
            + "(§ 2 tredje ledd). Det yter spesialisthelsetjenester. Klassen leses distributivt.",
            bruker, skrivinger, finnes, ikkeGjort, tall, ct);
        var hod = await db.Virksomheter.Where(v => v.Organisasjonsnummer == HelseOgOmsorgsdepartementet).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
        if (hod is null) ikkeGjort.Add($"Helse- og omsorgsdepartementet ({HelseOgOmsorgsdepartementet}) finnes ikke som aktør, så ingen R administrativt_underordnet skrives.");

        foreach (var (klasse, medlemmer) in new[] { (rhf, liste.RegionaleHelseforetak), (hf, liste.Helseforetak) })
        {
            if (klasse is null) continue;
            foreach (var m in medlemmer)
            {
                var aktor = await AktorAsync(m, bruker, skrivinger, finnes, tall, ct);
                await MedlemAsync(aktor, m, klasse.Value, bruker, skrivinger, finnes, tall, ct);
                if (m.FdbId is { } fdbId) await FdbAsync(aktor, m, fdbId, hod, liste.SiteringFdb, bruker, skrivinger, finnes, tall, ct);
            }
        }
        await db.SaveChangesAsync(ct);
        return new HelseforetakKlasserRapport(false, tall, skrivinger, finnes, ikkeGjort);
    }

    /// <summary>Helseforetaksloven § 2 andre og tredje ledd skal stå i korpuset med ordlyden klassene bygger på. Ellers skrives ingenting (CLAUDE.md §8).</summary>
    private async Task KontrollerLovteksten(CancellationToken ct)
    {
        foreach (var (eid, tekst) in new[] { (RhfEid, "Regionalt helseforetak er virksomhet som eies av staten alene"),
                     (HfEid, "Helseforetak er virksomhet som eies av ett eller flere regionale helseforetak") })
        {
            var n = await db.RettskildeNoder.Where(x => x.Eid == eid && x.Entitetsstatus == "gjeldende")
                .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende"), x => x.RettskildeId, r => r.Id, (x, r) => new { r.Id, x.Tekst })
                .ToListAsync(ct);
            if (n.Count != 1 || n[0].Tekst is null || !n[0].Tekst!.Contains(tekst, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Fant ikke nøyaktig én gjeldende node {eid} med «{tekst}» ({n.Count} treff). Ingenting skrives.");
            }
        }
    }

    private async Task<Guid?> KlasseAsync(string term, string hjemmelEid, string definisjon, string bruker, List<string> skrivinger, List<string> finnes,
        List<string> ikkeGjort, Dictionary<string, int> tall, CancellationToken ct)
    {
        // [ENDRET 2026-12-11, etter CI på #561] Også en lovspesifikk klasse med samme term (fra aktørkøen, LovkildeId satt) regnes med: to gjeldende
        // klasser med samme term gjør oppslaget i tjenestefasiten flertydig (TjenestefasitImport.NodeForAsync). Da skrives ingen ny; et menneske avgjør.
        var treff = await db.Begreper.Where(b => b.Entitetsstatus == "gjeldende" && b.Omradetype == null
                                                 && b.Term.ToLower() == term && Nodetyper.MedGruppefunksjon.Contains(b.Begrepskategori!))
            .Select(b => new { b.Id, b.Begrepskategori, b.LovkildeId }).ToListAsync(ct);
        if (treff.Count == 1 && treff[0].Begrepskategori == Nodetyper.Klasse && treff[0].LovkildeId == null)
        {
            finnes.Add($"klassen «{term}»");
            return treff[0].Id;
        }
        if (treff.Count > 0)
        {
            ikkeGjort.Add($"«{term}»: det finnes alt {treff.Count} gjeldende nodebegrep med termen ("
                + string.Join(", ", treff.Select(t => t.Begrepskategori + (t.LovkildeId is null ? ", fast" : ", lovspesifikt"))) + "). "
                + "Det gjettes ikke at det er samme klasse; ingen medlemmer skrives.");
            return null;
        }
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(), Term = term, Definisjon = definisjon, Begrepskategori = Nodetyper.Klasse, LovkildeId = null, LovreferanseEid = hjemmelEid,
            Kunnskapsstatus = Strukturkanter.Tekstfunn,
            Begrunnelse = $"Hjemmel: helseforetaksloven § 2 {(hjemmelEid == RhfEid ? "andre" : "tredje")} ledd, som definerer begrepet. Medlemmene er fra "
                + $"Enhetsregisteret og organiseringen fra Forvaltningsdatabasen ({Avgjorelse}).",
            Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = OppdagelsesKilde, Status = "publisert", OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        var p = ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "foreslatt", bruker);
        p.KildeReferanserJson = JsonSerializer.Serialize(new { beslutning = Avgjorelse, hjemmel = hjemmelEid });
        db.Proveniens.Add(p);
        await db.SaveChangesAsync(ct);
        skrivinger.Add($"klassen «{term}» (hjemmel {hjemmelEid})");
        tall["klasser"]++;
        return b.Id;
    }

    private async Task<Guid> AktorAsync(HelseforetakMedlem m, string bruker, List<string> skrivinger, List<string> finnes, Dictionary<string, int> tall,
        CancellationToken ct)
    {
        var id = await db.Virksomheter.Where(v => v.Organisasjonsnummer == m.Organisasjonsnummer).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);
        if (id is { } kjent)
        {
            finnes.Add($"aktøren {m.Registernavn} ({m.Organisasjonsnummer})");
            return kjent;
        }
        var aktor = new Virksomhet
        {
            Id = Guid.NewGuid(),
            Navn = m.Registernavn, // [LÅST, #158] registernavnet rått
            Organisasjonsnummer = m.Organisasjonsnummer,
            OrganisasjonsformKode = m.Organisasjonsform,
            Sektorkode = m.Sektorkode,
            Forvaltningsniva = null, // docs/20 §7.2: bare KOMM/FYLK settes automatisk
            Aktortype = Nodetyper.UtledAktortypeAutomatisk(m.Organisasjonsform, null),
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            Aktiv = true,
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = OppdagelsesKilde,
        };
        db.Virksomheter.Add(aktor);
        db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", aktor.Id, aktor.Id, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        skrivinger.Add($"ny aktør {m.Registernavn} ({m.Organisasjonsnummer})");
        tall["aktorer"]++;
        return aktor.Id;
    }

    private async Task MedlemAsync(Guid aktor, HelseforetakMedlem m, Guid klasse, string bruker, List<string> skrivinger, List<string> finnes,
        Dictionary<string, int> tall, CancellationToken ct)
    {
        var tidligere = await kanttjeneste.GjeldendeInklAvviste.Where(k => k.Kategori == Strukturkanter.Medlemskap && k.Typekode == Strukturkanter.MedlemAv
                && k.FraVirksomhetId == aktor && k.TilBegrepId == klasse).Select(k => k.Status).ToListAsync(ct);
        if (tidligere.Count > 0)
        {
            finnes.Add($"M medlem_av for {m.Registernavn}{(tidligere.Contains(Strukturkanter.Avvist) ? " (avvist, foreslås ikke på nytt)" : "")}");
            return;
        }
        await kanttjeneste.OpprettAsync(new NyStrukturkant(Strukturkanter.Medlemskap, Strukturkanter.MedlemAv, Kantnode.Virksomhet(aktor),
            Kantnode.Begrep(klasse),
            KildeUtenforKorpusTekst: $"Enhetsregisteret: «{m.Registernavn}», orgnr {m.Organisasjonsnummer}, organisasjonsform {m.Organisasjonsform} "
                + "(annet foretak iflg. særskilt lov), hentet 2026-12-11.",
            KildeUtenforKorpusLenke: $"https://data.brreg.no/enhetsregisteret/oppslag/enheter/{m.Organisasjonsnummer}",
            Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde, KildeUtenforKorpusType: Strukturkanter.Register,
            KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer, Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
            Begrunnelse: $"Maskinelt forslag ({Avgjorelse}). Navnet slutter på «{(m.Registernavn.EndsWith(" RHF") ? "RHF" : "HF")}», og organisasjonsformen er "
                + "SÆR. Vedtaket som oppretter foretaket (helseforetaksloven § 8 eller § 9), er ikke i korpuset."), bruker, ct);
        skrivinger.Add($"M medlem_av {m.Registernavn} → klassen");
        tall["medlemskanter"]++;
    }

    private async Task FdbAsync(Guid aktor, HelseforetakMedlem m, int fdbId, Guid? hod, string sitering, string bruker, List<string> skrivinger,
        List<string> finnes, Dictionary<string, int> tall, CancellationToken ct)
    {
        var eid = fdbId.ToString();
        if (await db.VirksomhetEksterneReferanser.AnyAsync(r => r.Kilde == ForvaltningsdatabaseKlient.KildeFdb && r.EksternId == eid, ct))
        {
            finnes.Add($"koblingen til Forvaltningsdatabasen {fdbId} ({m.FdbNavn})");
        }
        else
        {
            db.VirksomhetEksterneReferanser.Add(new VirksomhetEksternReferanseEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = aktor, Kilde = ForvaltningsdatabaseKlient.KildeFdb, EksternId = eid, EksterntNavn = m.FdbNavn ?? m.Registernavn,
                Lenke = ForvaltningsdatabaseKlient.Lenke(fdbId), Koblingsregel = m.FdbOrgnrIFdb == false ? "navn" : "orgnr",
                Sitering = $"Forvaltningsdatabasen: enhet {fdbId} «{m.FdbNavn}», nasjonal organisasjon, tilknytningsform 46 (Helseforetak), nærmeste overordnede "
                    + $"Helse- og omsorgsdepartementet. {sitering}",
                Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = OppdagelsesKilde, OpprettetAv = bruker, OpprettetTidspunkt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync(ct);
            skrivinger.Add($"kobling {m.Registernavn} → Forvaltningsdatabasen {fdbId}");
            tall["koblinger"]++;
        }
        if (hod is null) return;
        // Eksisterende kanter flyttes ikke (docs/37 §11.9): har aktøren alt en R administrativt_underordnet, skrives ingen ny.
        if (await kanttjeneste.GjeldendeInklAvviste.AnyAsync(k => k.Kategori == Strukturkanter.Relasjon && k.Typekode == "administrativt_underordnet"
                && k.FraVirksomhetId == aktor, ct))
        {
            finnes.Add($"R administrativt_underordnet for {m.Registernavn}");
            return;
        }
        await kanttjeneste.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, "administrativt_underordnet", Kantnode.Virksomhet(aktor),
            Kantnode.Virksomhet(hod.Value),
            KildeUtenforKorpusTekst: $"Forvaltningsdatabasen: enhet {fdbId} «{m.FdbNavn}», nærmeste overordnede Helse- og omsorgsdepartementet. {sitering}",
            KildeUtenforKorpusLenke: ForvaltningsdatabaseKlient.Lenke(fdbId), Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde,
            KildeUtenforKorpusType: Strukturkanter.Register, KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer,
            Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
            Begrunnelse: $"Maskinelt forslag ({Avgjorelse}). Organiseringen følger Forvaltningsdatabasen (docs/37 §11.9). Det er ikke hjemmel; eieren etter "
                + "helseforetaksloven § 3 første ledd bokstav b er staten ved departementet (RHF) eller ved det regionale helseforetaket (HF)."), bruker, ct);
        skrivinger.Add($"R administrativt_underordnet {m.Registernavn} → Helse- og omsorgsdepartementet");
        tall["r_kanter"]++;
    }
}

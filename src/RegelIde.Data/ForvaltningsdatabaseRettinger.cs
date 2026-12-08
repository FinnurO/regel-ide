using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én aktør som et vedtak i korpuset avvikler. <paramref name="Sitat"/> må stå i hjemmelsnoden; ellers gjøres ingenting (CLAUDE.md §8).</summary>
/// <param name="GyldigTil">Siste dag aktøren fantes, når vedtaket gir den. Null = vedtaket gir den ikke entydig, og den gjettes ikke.</param>
/// <param name="AvvikletFra">Datoen vedtaket sier at aktøren avvikles (fra). Blir gyldig fra på R avvikler.</param>
public sealed record FdbNedleggelse(string Orgnr, string HjemmelEid, string Sitat, DateOnly? GyldigTil, DateOnly AvvikletFra, FdbEtterfolger? Etterfolger = null);

/// <summary>En etterfølger som bare er en fortolkning: vedtaket sier ikke hvem som overtar, men bestemmelsen i <paramref name="HjemmelEid"/>
/// gir oppgaven til <paramref name="Orgnr"/>.</summary>
public sealed record FdbEtterfolger(string Orgnr, string HjemmelEid, string Sitat, string Begrunnelse);

/// <summary>En etterfølgerkant som avvises. Finnes på <paramref name="OppdagelsesKilde"/>, eller på fra- og til-orgnr.</summary>
public sealed record FdbKantavvisning(string Navn, string Begrunnelse, string? OppdagelsesKilde = null, string? FraOrgnr = null, string? TilOrgnr = null);

public sealed record FdbRettingRapport(bool Skrevet, IReadOnlyList<string> Endringer, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-07, etter verifiseringen mot Forvaltningsdatabasen og juristrunden] Rettinger i katalogen som
/// Forvaltningsdatabasen (Sikt) pekte på, men som har hjemmel i vedtakene i korpuset. Databasen er ikke hjemmel (CLAUDE.md §24), og ingenting
/// her leser den. Se docs/33 §5.23.2.
/// <list type="bullet">
/// <item><b>Nedlagt aktør</b>: aktøren får <c>livsstatus = nedlagt</c>, <c>aktiv = false</c> og gyldig til når vedtaket gir den, og R avvikler fra
/// Kongen i statsråd (vedtakene er kgl.res.) som <c>tekstfunn</c> med hjemmel i noden der «… avvikles» står. Godkjenningen endres ikke.</item>
/// <item><b>Etterfølger</b> (bare Dagligvaretilsynet): R etterfolger som <c>fortolkning</c> (ordlyd, kontekst_system) og maskinelt forslag.
/// Vedtaket sier bare «avvikles»; at Konkurransetilsynet overtar, står i dagligvareloven § 11 slik ikraftsettingen gjør den gjeldende.</item>
/// <item><b>Avviste etterfølgerkanter</b>: KDD → DFD (2024) og fasitkanten u252 (KLD → Energidepartementet). Forgjengeren lever i begge, så de
/// bryter avgjørelse 2 i docs/33 §5.9. Kanten avvises med begrunnelse og slettes ikke; fasitimporten lager den ikke på nytt (tidligere avvist).</item>
/// </list>
/// Idempotent: en ny kjøring endrer ingenting. Tørrkjøring er standard.
/// </summary>
public sealed class ForvaltningsdatabaseRettinger(RegelIdeDbContext db, StrukturkantTjeneste strukturkanter)
{
    public const string OppdagelsesKilde = "monster:fdb-retting";
    public const string KongenIStatsrad = "Kongen i statsråd";
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-07 etter verifiseringen mot Forvaltningsdatabasen";

    public static readonly IReadOnlyList<FdbNedleggelse> Nedleggelser =
    [
        // Regelrådet: «Regelrådet avvikles fra 1. mars 2026.» Siste dag 2026-02-28 (vår konvensjon: gyldig til = siste dag).
        new("916195613", "https://lovdata.no/eli/forskrift/2025/08/15/1659/nor/ledd-1", "Regelrådet avvikles fra 1. mars 2026",
            new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 1)),
        // Dagligvaretilsynet: «Dagligvaretilsynet avvikles 30. april 2026.» Om 30. april er siste dag eller første dag uten tilsynet, sier ikke
        // vedtaket entydig, så gyldig til settes ikke.
        new("925775908", "https://lovdata.no/eli/forskrift/2026/04/17/601/nor/punkt-2", "Dagligvaretilsynet avvikles 30. april 2026",
            null, new DateOnly(2026, 4, 30),
            new FdbEtterfolger("974761246", "https://lovdata.no/eli/lov/2020/04/17/29/nor/§11/ledd-1",
                "Konkurransetilsynet fører tilsyn med at bestemmelsene i denne loven overholdes",
                "Ikraftsettingen (FOR-2026-04-17-601) setter endringsloven om tilsynsmyndighet i kraft 30. april 2026 (punkt 1) og avvikler "
                + "Dagligvaretilsynet samme dag (punkt 2). Vedtaket sier ikke hvem som overtar. Dagligvareloven § 11 første ledd gir i dag tilsynet til "
                + "Konkurransetilsynet. At Konkurransetilsynet er etterfølgeren, er lest av ordlyden og sammenhengen (fortolkning), ikke av vedtaket.")),
    ];

    public static readonly IReadOnlyList<FdbKantavvisning> Kantavvisninger =
    [
        new("Kommunal- og distriktsdepartementet → Digitaliserings- og forvaltningsdepartementet (2024)",
            "Avvist (" + Avgjorelse + "): Kommunal- og distriktsdepartementet ble ikke nedlagt 2024; DFD ble skilt ut. R etterfolger brukes bare når "
            + "ansvar går over ved sammenslåing eller oppdeling og forgjengeren opphører (docs/33 §5.9, avgjørelse 2). Forvaltningsdatabasen har "
            + "det samme (utskilling, kode 102/202).",
            FraOrgnr: "932384469", TilOrgnr: "972417858"),
        new("Klima- og miljødepartementet → Energidepartementet (fasit energiloven u252)",
            "Avvist (" + Avgjorelse + "): FOR-2024-12-20-3495 overfører forvaltningsansvaret for energiloven § 4-4 (unntatt annet ledd) fra KLD til "
            + "Energidepartementet. KLD lever, så det er en ressortoverføring av en lovdel, ikke en etterfølger (docs/33 §5.9, avgjørelse 2). "
            + "Overføringen står som F-kanten u253.",
            OppdagelsesKilde: "fasit:energiloven:u252"),
    ];

    private readonly IReadOnlyList<FdbNedleggelse> _nedleggelser = Nedleggelser;
    private readonly IReadOnlyList<FdbKantavvisning> _kantavvisninger = Kantavvisninger;

    /// <summary>For tester: egne, oppdiktede rettinger i den delte testbasen.</summary>
    internal ForvaltningsdatabaseRettinger(RegelIdeDbContext db, StrukturkantTjeneste strukturkanter, IReadOnlyList<FdbNedleggelse> nedleggelser,
        IReadOnlyList<FdbKantavvisning> kantavvisninger) : this(db, strukturkanter)
    {
        _nedleggelser = nedleggelser;
        _kantavvisninger = kantavvisninger;
    }

    public async Task<FdbRettingRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        var endringer = new List<string>();
        var ikkeGjort = new List<string>();
        var na = DateTimeOffset.UtcNow;
        var kongen = await db.Virksomheter.Where(v => v.Navn == KongenIStatsrad).Select(v => (Guid?)v.Id).FirstOrDefaultAsync(ct);

        foreach (var n in _nedleggelser)
        {
            var v = await db.Virksomheter.FirstOrDefaultAsync(x => x.Organisasjonsnummer == n.Orgnr, ct);
            if (v is null) { ikkeGjort.Add($"{n.Orgnr}: aktøren finnes ikke i katalogen"); continue; }
            if (v.Godkjenning == Strukturkanter.Avvist) { ikkeGjort.Add($"{v.Navn}: aktøren er avvist"); continue; }
            var hjemmel = await FinnNodeAsync(n.HjemmelEid, n.Sitat, ct);
            if (hjemmel is null) { ikkeGjort.Add($"{v.Navn}: fant ikke «{n.Sitat}» i {n.HjemmelEid}"); continue; }

            if (v.Livsstatus != "nedlagt" || v.Aktiv || (n.GyldigTil is not null && v.GyldigTil is null))
            {
                endringer.Add($"{v.Navn}: nedlagt" + (n.GyldigTil is { } gt && v.GyldigTil is null ? $", gyldig til {gt:yyyy-MM-dd}" : ""));
                if (skriv)
                {
                    v.Livsstatus = "nedlagt";
                    v.Aktiv = false;
                    if (v.GyldigTil is null) v.GyldigTil = n.GyldigTil;
                    db.Proveniens.Add(ProveniensHjelper.NyRad("virksomhet", v.Id, virksomhetId: null, "endret", bruker));
                    // Den gjeldende navneformen er gyldig til nedleggelsen (§5.9), når datoen er kjent.
                    if (n.GyldigTil is { } til)
                    {
                        foreach (var nf in await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == v.Id
                                     && b.Navneformgrunn == "gjeldende" && b.GyldigTil == null && b.Entitetsstatus == "gjeldende").ToListAsync(ct))
                        {
                            nf.GyldigTil = til;
                            nf.SistEndretAv = bruker;
                            nf.SistEndretTidspunkt = na;
                        }
                    }
                    await db.SaveChangesAsync(ct);
                }
            }

            if (kongen is null) ikkeGjort.Add($"{v.Navn}: fant ikke «{KongenIStatsrad}» i katalogen, så R avvikler skrives ikke");
            // Også avviste kanter teller (filteret skjuler dem): et avvist forslag foreslås ikke på nytt.
            else if (!await db.Strukturkanter.IgnoreQueryFilters().AnyAsync(k => k.Typekode == "avvikler" && k.TilVirksomhetId == v.Id
                         && k.Entitetsstatus == "gjeldende", ct))
            {
                endringer.Add($"{v.Navn}: R avvikler fra Kongen i statsråd, tekstfunn ({n.HjemmelEid})");
                if (skriv)
                {
                    await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, "avvikler", Kantnode.Virksomhet(kongen.Value),
                        Kantnode.Virksomhet(v.Id), HjemmelRettskildeId: hjemmel.Value.RettskildeId, HjemmelEid: hjemmel.Value.Eid, GyldigFra: n.AvvikletFra,
                        Kommentar: $"«{n.Sitat}.»", Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde,
                        Kunnskapsstatus: Strukturkanter.Tekstfunn,
                        Begrunnelse: $"Vedtaket er fastsatt ved kgl.res. (fra = Kongen i statsråd) og sier ordrett «{n.Sitat}». Lagt inn etter "
                            + Avgjorelse + "; databasen er ikke hjemmel."),
                        bruker, ct);
                }
            }

            if (n.Etterfolger is { } e)
            {
                var y = await db.Virksomheter.FirstOrDefaultAsync(x => x.Organisasjonsnummer == e.Orgnr, ct);
                var eh = await FinnNodeAsync(e.HjemmelEid, e.Sitat, ct);
                if (y is null || eh is null) { ikkeGjort.Add($"{v.Navn}: etterfølgeren {e.Orgnr} eller hjemmelen {e.HjemmelEid} finnes ikke"); continue; }
                if (!await db.Strukturkanter.IgnoreQueryFilters().AnyAsync(k => k.Typekode == "etterfolger" && k.FraVirksomhetId == y.Id
                        && k.TilVirksomhetId == v.Id && k.Entitetsstatus == "gjeldende", ct))
                {
                    endringer.Add($"{v.Navn}: R etterfolger {y.Navn}, fortolkning");
                    if (skriv)
                    {
                        await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, "etterfolger", Kantnode.Virksomhet(y.Id),
                            Kantnode.Virksomhet(v.Id), HjemmelRettskildeId: eh.Value.RettskildeId, HjemmelEid: eh.Value.Eid, GyldigFra: n.AvvikletFra,
                            Kommentar: "Omfang: tilsynet etter loven, det bestemmelsen sier; ikke talt i lovdeler.",
                            Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde,
                            Kunnskapsstatus: Strukturkanter.Fortolkning, Tolkningsargumenter: ["ordlyd", "kontekst_system"], Begrunnelse: e.Begrunnelse),
                            bruker, ct);
                    }
                }
            }
        }

        foreach (var a in _kantavvisninger)
        {
            var sporring = db.Strukturkanter.Where(k => k.Typekode == "etterfolger" && Strukturkanter.Ventende.Contains(k.Status));
            if (a.OppdagelsesKilde is { } kilde) sporring = sporring.Where(k => k.OppdagelsesKilde == kilde);
            else
            {
                var fra = await db.Virksomheter.Where(x => x.Organisasjonsnummer == a.FraOrgnr).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
                var til = await db.Virksomheter.Where(x => x.Organisasjonsnummer == a.TilOrgnr).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
                if (fra is null || til is null) { ikkeGjort.Add($"{a.Navn}: aktørene finnes ikke"); continue; }
                sporring = sporring.Where(k => k.FraVirksomhetId == fra && k.TilVirksomhetId == til);
            }
            foreach (var id in await sporring.Select(k => k.Id).ToListAsync(ct))
            {
                endringer.Add($"Avvist: {a.Navn}");
                if (skriv) await strukturkanter.AvvisAsync(id, bruker, a.Begrunnelse, ct);
            }
        }
        return new FdbRettingRapport(skriv, endringer, ikkeGjort);
    }

    /// <summary>Den gjeldende noden med eId-en, bare når teksten har sitatet (en ny versjon med annen tekst gir null: ingenting gjettes).</summary>
    private async Task<(Guid RettskildeId, string Eid)?> FinnNodeAsync(string eid, string sitat, CancellationToken ct)
    {
        var n = await db.RettskildeNoder.Where(x => x.Eid == eid && x.Entitetsstatus == "gjeldende" && !x.ErMerknad && x.Tekst != null && x.Tekst.Contains(sitat))
            .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende"), x => x.RettskildeId, r => r.Id, (x, r) => new { x.RettskildeId, x.Eid })
            .FirstOrDefaultAsync(ct);
        return n is null ? null : (n.RettskildeId, n.Eid);
    }
}

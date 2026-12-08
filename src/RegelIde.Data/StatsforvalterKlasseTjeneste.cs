using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Ett embete i rapporten. <c>Utfall</c>: <c>ny</c> (skrevet, eller ville blitt skrevet i en tørrkjøring) | <c>finnes</c> | <c>avvist</c> (et
/// avvist forslag foreslås ikke på nytt).</summary>
public sealed record StatsforvalterKlasseRad(Guid VirksomhetId, string Navn, string? Organisasjonsnummer, string Utfall, Guid? KantId);

public sealed record StatsforvalterKlasseRapport(
    bool Skrevet, Guid? KlasseId, string? Klasse, string? HjemmelEid, IReadOnlyList<StatsforvalterKlasseRad> Embeter, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08, oppfølger 2 etter docs/37] <b>Statsforvalterne i klassen.</b> M <c>medlem_av</c> fra hvert embete med
/// forvaltningsnivået «statsforvalter» til klassen koden peker på (<see cref="KodelisteKodeEntitet.KlasseBegrepId"/>), som maskinelt forslag.
/// <para>
/// <b>Hvorfor en kant, ikke en regel.</b> Klassen «statsforvalter» har ingen medlemsregel (<see cref="BegrepEntitet.Medlemskapsregel"/> er NULL), så
/// <see cref="KlassemedlemskapTjeneste.UtledAsync"/> gir ikke noe svar, og kompetansen via klassen (<see cref="KompetanseViaKlasseTjeneste"/>) leser bare
/// registrerte M-kanter. Klassen har 36 kanter (2026-12-08), men ingen av de ti embetene hadde en M-kant til den (juristrunden for docs/37). For
/// kommunene utledes medlemskapet av områderegisteret, og der skrives ingen kant (#384). For statsforvalterne finnes ingen slik regel, og nivået er
/// satt fra den håndleste lista over de ti embetene (<c>Seed/statsforvalter-embetsomrader.json</c>, #312, barnehagedemoen PR 1).
/// </para>
/// <para>
/// <b>Kanten:</b> hjemmel er klassens egen hjemmel (kgl.res. 18. desember 2020 nr. 2867 punkt 1: «Navn på fylkesmannsembetene endres fra «Fylkesmannen»
/// til «Statsforvalteren» …»), med kunnskapsstatus <c>fortolkning</c> (ordlyd, kontekst_system): vedtaket gir embetene navnet, og forvaltningsnivået
/// sier at aktøren er et av dem. Grunnlaget står i begrunnelsen. <c>maskinelt_foreslatt</c>, vises i KI-sporet. Hjemmelen leses fra klassen, ikke
/// fra koden; mangler den, gjøres ingenting (CLAUDE.md §8).
/// </para>
/// <para>Idempotent: en M-kant fra embetet til klassen, avvist eller ikke, gir ingen ny. Tørrkjøring er standard.</para>
/// </summary>
public sealed class StatsforvalterKlasseTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    public const string OppdagelsesKilde = "monster:forvaltningsniva-klasse";

    public async Task<StatsforvalterKlasseRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        var ikkeGjort = new List<string>();
        var klasseId = await db.KodelisteKoder
            .Where(k => k.Kode == Forvaltningsnivaer.Statsforvalter && db.Kodelister.Any(l => l.Id == k.KodelisteId && l.Kode == Forvaltningsnivaer.KodelisteKode))
            .Select(k => k.KlasseBegrepId).FirstOrDefaultAsync(ct);
        var klasse = klasseId is { } kid
            ? await db.Begreper.FirstOrDefaultAsync(b => b.Id == kid && b.Entitetsstatus == "gjeldende" && b.Begrepskategori == Nodetyper.Klasse, ct)
            : null;
        if (klasse is null)
        {
            ikkeGjort.Add($"Koden «{Forvaltningsnivaer.Statsforvalter}» i {Forvaltningsnivaer.KodelisteKode} peker ikke på en gjeldende klasse. Ingenting skrevet.");
            return new(skriv, null, null, null, [], ikkeGjort);
        }
        if (klasse.Medlemskapsregel is not null)
        {
            ikkeGjort.Add($"Klassen «{klasse.Term}» utleder medlemskapet ({klasse.Medlemskapsregel}). M-kanter ville lagret det samme to ganger (#384).");
            return new(skriv, klasse.Id, klasse.Term, klasse.LovreferanseEid, [], ikkeGjort);
        }
        var hjemmelEid = klasse.LovreferanseEid;
        var hjemmel = hjemmelEid is null ? null : klasse.LovkildeId is { } lk
            ? await db.Rettskilder.Where(r => r.Id == lk).Select(r => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel }).FirstOrDefaultAsync(ct)
            : await db.RettskildeNoder.Where(n => n.Eid == hjemmelEid && n.Entitetsstatus == "gjeldende")
                .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende"), n => n.RettskildeId, r => r.Id, (n, r) => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel })
                .Distinct().SingleOrDefaultAsync(ct);
        if (hjemmel is null)
        {
            ikkeGjort.Add($"Klassen «{klasse.Term}» har ingen hjemmel i korpus som kan slås opp ({hjemmelEid ?? "ingen eId"}). Ingenting skrevet.");
            return new(skriv, klasse.Id, klasse.Term, hjemmelEid, [], ikkeGjort);
        }
        var sitat = await db.RettskildeNoder.Where(n => n.RettskildeId == hjemmel.Id && n.Eid == hjemmelEid && n.Entitetsstatus == "gjeldende")
            .Select(n => n.Tekst).FirstOrDefaultAsync(ct);

        var embeter = await db.Virksomheter
            .Where(v => v.Forvaltningsniva == Forvaltningsnivaer.Statsforvalter && v.Livsstatus == null && v.ErstattetAvId == null)
            .OrderBy(v => v.Navn).Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer }).ToListAsync(ct);
        var visning = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var rader = new List<StatsforvalterKlasseRad>();
        foreach (var v in embeter)
        {
            var navn = visning.GetValueOrDefault(v.Id) ?? v.Navn;
            var tidligere = await kanttjeneste.GjeldendeInklAvviste
                .Where(k => k.Kategori == Strukturkanter.Medlemskap && k.FraVirksomhetId == v.Id && k.TilBegrepId == klasse.Id)
                .OrderBy(k => k.Status == Strukturkanter.Avvist ? 1 : 0).FirstOrDefaultAsync(ct);
            if (tidligere is not null)
            {
                rader.Add(new(v.Id, navn, v.Organisasjonsnummer, tidligere.Status == Strukturkanter.Avvist ? "avvist" : "finnes", tidligere.Id));
                continue;
            }
            if (!skriv)
            {
                rader.Add(new(v.Id, navn, v.Organisasjonsnummer, "ny", null));
                continue;
            }
            var ny = await kanttjeneste.OpprettAsync(new NyStrukturkant(Strukturkanter.Medlemskap, Strukturkanter.MedlemAv,
                Kantnode.Virksomhet(v.Id), Kantnode.Begrep(klasse.Id),
                HjemmelRettskildeId: hjemmel.Id, HjemmelEid: hjemmelEid,
                Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde,
                Kunnskapsstatus: Strukturkanter.Fortolkning, Tolkningsargumenter: ["ordlyd", "kontekst_system"],
                Begrunnelse: $"{navn} har forvaltningsnivået «{Forvaltningsnivaer.Statsforvalter}», og koden peker på klassen «{klasse.Term}» "
                             + $"(kodeliste_koder.klasse_begrep_id). Nivået er satt fra lista over de ti embetene (Seed/statsforvalter-embetsomrader.json, #312). "
                             + $"{hjemmel.Tittel} gir fylkesmannsembetene navnet Statsforvalteren"
                             + (sitat is null ? "" : $": «{(sitat.Length <= 200 ? sitat : sitat[..197].TrimEnd() + " …")}»")
                             + ". Vedtaket forutsetter embetene, men lister dem ikke (prosjekteierens avgjørelse 2026-12-08, docs/37).",
                Kommentar: "Premiss for klassen «statsforvalter» (forvaltningsnivået som grunnlag, ingen medlemsregel)."), bruker, ct);
            rader.Add(new(v.Id, navn, v.Organisasjonsnummer, ny.VarNy ? "ny" : "finnes", ny.Kant.Id));
        }
        return new(skriv, klasse.Id, klasse.Term, hjemmelEid, rader, ikkeGjort);
    }
}

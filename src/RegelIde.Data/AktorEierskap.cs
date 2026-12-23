using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 «aktørlista, fire krav» krav 2] Grunnlaget for at en aktør eier (forvalter) en rettskilde. Se
/// <see cref="AktorEierskap"/>.</summary>
public static class Eierskapsgrunnlag
{
    /// <summary>Lokal rettskilde registrert med aktøren som eier (<see cref="RettskildeEntitet.VirksomhetId"/>), for eksempel en kommunes egen
    /// forskrift eller delegeringsreglement.</summary>
    public const string Lokal = "lokal";
    /// <summary>Lovdatas felt «Ansvarlig departement» (<see cref="RettskildeEntitet.AnsvarligDepartement"/>). Metadata, ikke hjemmel.</summary>
    public const string AnsvarligDepartement = "ansvarlig_departement";
    /// <summary>Lovdatas felt «Fastsatt av» (<see cref="RettskildeEntitet.FastsattAvOrgannavn"/>): organet som fastsatte forskriften. Metadata.</summary>
    public const string FastsattAv = "fastsatt_av";
    /// <summary>En F forvaltning-kant med hjemmel i korpus der objektet er rettskilden (ressortfordelingen ved kongelig resolusjon).</summary>
    public const string Forvaltningskant = "forvaltning";

    /// <summary>Grunnlagene som sier hvem som har forvaltningsansvaret i dag. Brukes til å fordele ansvaret etter en nedlagt aktør med flere
    /// etterfølgere (<see cref="Etterfolgerkjeder"/>). «Fastsatt av» er ikke med: den sier hvem som fastsatte, ikke hvem som forvalter nå.</summary>
    public static readonly string[] Forvaltningsansvar = [AnsvarligDepartement, Forvaltningskant];
}

/// <summary>Én grunn til at <paramref name="AktorId"/> eier <paramref name="RettskildeId"/>. <paramref name="KantId"/> er satt for
/// <see cref="Eierskapsgrunnlag.Forvaltningskant"/>; <paramref name="Navn"/> er navnet slik Lovdata skriver det.</summary>
public sealed record Eierskap(Guid AktorId, Guid RettskildeId, string Grunnlag, Guid? KantId, string? Navn);

/// <summary>
/// [Ny, oppdraget 2026-12-18 krav 2] Hvilke rettskilder hver aktør eier: lovene og forskriftene et departement har forvaltningsansvaret for, og de
/// lokale rettskildene en kommune har registrert. Fire grunnlag (<see cref="Eierskapsgrunnlag"/>), hver for seg, så siden kan si hvor det kommer fra.
/// <para>
/// <b>Navneoppslaget er det samme som før.</b> «Ansvarlig departement» kobles ved eksakt navn (store og små bokstaver likt) mot en aktør som lever,
/// som <see cref="VirksomhetOppslagTjeneste.FinnVirksomhetIdForNavnAsync"/>. «Fastsatt av» prøver i tillegg navneformene, med de samme unntakene som
/// <see cref="VirksomhetOppslagTjeneste.FinnVirksomhetIdForNavnEllerNavneformAsync"/>. Det nye er ett steg til (krav 3): treffer navnet ingen aktør som
/// lever, men nøyaktig én nedlagt aktør med det navnet («Fiskeri- og kystdepartementet»), eies rettskilden av den nedlagte, og
/// <see cref="Etterfolgerkjeder"/> fører ansvaret videre. Flere treff eller ingen treff gir ingen kobling; navnet telles i <c>Ukoblet</c>.
/// </para>
/// <para>Bare gjeldende, primære lover og forskrifter som ikke er rene endringsvedtak, og lokale rettskilder. Ingenting lagres.</para>
/// </summary>
public static class AktorEierskap
{
    public static async Task<(List<Eierskap> Eierskap, Dictionary<string, int> Ukoblet)> ByggAsync(
        RegelIdeDbContext db, IReadOnlyCollection<Virksomhet> aktorer, IReadOnlyCollection<StrukturkantEntitet> kanter, CancellationToken ct = default)
    {
        static bool Lever(Virksomhet v) => v.Livsstatus == null;
        var perNavn = aktorer.GroupBy(a => a.Navn.Trim().ToLowerInvariant()).ToDictionary(g => g.Key, g => g.ToList());
        // Navneformene «Fastsatt av» kan treffe (samme unntak som FinnVirksomhetIdForNavnEllerNavneformAsync: ikke kortform- og parallellnavnforslag).
        var former = await db.Begreper.AsNoTracking()
            .Where(b => b.Begrepskategori == "virksomhet" && b.Entitetsstatus == "gjeldende" && b.VirksomhetReferanseId != null)
            .Where(b => !((b.Navneformgrunn == GeneriskNavneformTjeneste.Kortform || b.OppdagelsesKilde == KommuneKortformTjeneste.OppdagelsesKilde)
                          && (b.Godkjenning == Strukturkanter.MaskineltForeslatt || b.Godkjenning == Strukturkanter.ManueltForeslatt)))
            .Select(b => new { b.Term, Id = b.VirksomhetReferanseId!.Value }).ToListAsync(ct);
        var aktorPerId = aktorer.ToDictionary(a => a.Id);
        var formPerNavn = former.Where(f => aktorPerId.TryGetValue(f.Id, out var a) && Lever(a))
            .GroupBy(f => f.Term.Trim().ToLowerInvariant()).ToDictionary(g => g.Key, g => g.Select(x => x.Id).Distinct().ToList());

        Guid? Finn(string navn, bool medNavneformer)
        {
            var n = navn.Trim().ToLowerInvariant();
            var treff = perNavn.GetValueOrDefault(n) ?? [];
            var levende = treff.Where(Lever).ToList();
            if (levende.Count == 1) return levende[0].Id;
            if (levende.Count > 1) return null; // flertydig navn er ikke et svar
            if (medNavneformer && formPerNavn.TryGetValue(n, out var f) && f.Count == 1) return f[0];
            var nedlagte = treff.Where(a => !Lever(a)).ToList();
            if (nedlagte.Count == 1) return nedlagte[0].Id;
            // Lovdata skriver selv det nye navnet i parentes: «Landbruksdepartementet (nå Landbruks- og matdepartementet)». Da brukes det, med
            // samme regel (eksakt navn, én aktør som lever). Det er Lovdatas opplysning, ikke en gjetning.
            var na = System.Text.RegularExpressions.Regex.Match(navn, @"^.+?\s*\(nå\s+(.+)\)\s*$");
            return na.Success ? Finn(na.Groups[1].Value, medNavneformer) : null;
        }

        var ut = new List<Eierskap>();
        var ukoblet = new Dictionary<string, int>(StringComparer.Ordinal);
        var kilder = await db.Rettskilder.AsNoTracking()
            .Where(r => (r.Kildetype == "Lov" || r.Kildetype == "Forskrift") && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende"
                        && r.RentEndringsvedtak != true && r.VirksomhetId == null)
            .Select(r => new { r.Id, r.Eli, r.AnsvarligDepartement, r.FastsattAvOrgannavn }).ToListAsync(ct);
        foreach (var r in kilder)
        {
            foreach (var d in (r.AnsvarligDepartement ?? []).Where(d => !string.IsNullOrWhiteSpace(d)).Distinct())
            {
                if (Finn(d, medNavneformer: false) is { } id) ut.Add(new Eierskap(id, r.Id, Eierskapsgrunnlag.AnsvarligDepartement, null, d));
                else ukoblet[d] = ukoblet.GetValueOrDefault(d) + 1;
            }
            if (!string.IsNullOrWhiteSpace(r.FastsattAvOrgannavn))
            {
                if (Finn(r.FastsattAvOrgannavn, medNavneformer: true) is { } id) ut.Add(new Eierskap(id, r.Id, Eierskapsgrunnlag.FastsattAv, null, r.FastsattAvOrgannavn));
                else ukoblet[r.FastsattAvOrgannavn] = ukoblet.GetValueOrDefault(r.FastsattAvOrgannavn) + 1;
            }
        }

        // Lokale rettskilder med eier.
        foreach (var r in await db.Rettskilder.AsNoTracking().Where(r => r.VirksomhetId != null && r.Entitetsstatus == "gjeldende")
                     .Select(r => new { r.Id, r.VirksomhetId }).ToListAsync(ct))
        {
            if (aktorPerId.ContainsKey(r.VirksomhetId!.Value)) ut.Add(new Eierskap(r.VirksomhetId.Value, r.Id, Eierskapsgrunnlag.Lokal, null, null));
        }

        // F forvaltning med objektet som ELI (ressortfordelingen). Kantene er de gjeldende kantene med hjemmel som kalleren har filtrert.
        var perEli = kilder.Where(r => r.Eli != null).GroupBy(r => r.Eli!).ToDictionary(g => g.Key, g => g.First().Id);
        foreach (var k in kanter.Where(k => k.Typekode == "forvaltning" && k.ObjektEli != null && k.FraVirksomhetId != null))
        {
            if (perEli.TryGetValue(k.ObjektEli!, out var rid) && aktorPerId.ContainsKey(k.FraVirksomhetId!.Value))
                ut.Add(new Eierskap(k.FraVirksomhetId.Value, rid, Eierskapsgrunnlag.Forvaltningskant, k.Id, null));
        }
        return (ut, ukoblet);
    }
}

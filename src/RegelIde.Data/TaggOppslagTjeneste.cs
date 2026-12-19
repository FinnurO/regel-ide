using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Ett ledd i veien fra et utgått navn til aktøren som har ansvaret nå.</summary>
/// <param name="Hvorfor"><c>erstattet</c> (duplikat, <see cref="Virksomhet.ErstattetAvId"/>) | <c>etterfolger</c> (R etterfølger).</param>
public sealed record AnsvarligLedd(Guid Id, string Navn, string Hvorfor);

/// <summary>[Ny, docs/39 §5] Aktøren som har ansvaret nå for en tagg mot et aktørnavn: aktøren selv, eller etterfølgeren når den er utgått.</summary>
/// <param name="Utgatt">Veien fra aktøren taggen peker på til den ansvarlige (tom når aktøren selv gjelder).</param>
/// <param name="Etterfolgere">Når kjeden deler seg (flere hovedetterfølgere), alle sammen; ingen velges (CLAUDE.md §8).</param>
/// <param name="EtterfolgerUkjent">Aktøren er nedlagt, og ingen etterfølger tok over hovedansvaret (<see cref="EtterfolgerHull"/>).</param>
public sealed record TaggAnsvarlig(Guid Id, string Navn, IReadOnlyList<AnsvarligLedd> Utgatt, IReadOnlyList<AnsvarligLedd> Etterfolgere,
    bool EtterfolgerUkjent);

/// <summary>[Ny, docs/39 §5] Hva en tagg i en rettskilde peker på, og hvem som har ansvaret: grunnlaget for klikket i rettskildevisningen.</summary>
public sealed record TaggOppslag(Guid TaggId, string Kind, string? Kilde, string? KildeDetalj, Guid EierId, string? Eier, Guid? RefId, string? Term,
    string? Kategori, string? Navneformgrunn, string? Godkjenning, Guid? AktorId, TaggAnsvarlig? Ansvarlig);

/// <summary>
/// [Ny, oppdraget 2026-12-18 «tagg alt», docs/39 §5] Oppslaget bak et klikk på en tagg: begrepet (klasse, rolle, område, faktabegrep) eller aktøren,
/// og for en aktør hvem som har ansvaret nå. En utgått aktør følges til etterfølgeren: først <see cref="Virksomhet.ErstattetAvId"/> (duplikat), så
/// R etterfølger-kantene som tar over hovedansvaret (samme utvalg som <see cref="EtterfolgerHull"/>). Deler kjeden seg, vises alle etterfølgerne; finnes
/// ingen, står «etterfølger ukjent». Generiske omtaler slås opp av <see cref="GeneriskNavneformTjeneste"/> (bindingen), ikke her.
/// </summary>
public sealed class TaggOppslagTjeneste(RegelIdeDbContext db, TekstTaggTjeneste tagger)
{
    public async Task<IReadOnlyList<TaggOppslag>> OppslagAsync(Guid rettskildeId, Guid virksomhetId, CancellationToken ct = default)
    {
        var liste = await tagger.ListerForAsync(rettskildeId, virksomhetId, ct);
        var refIder = liste.Where(t => t.RefId != null && t.Kind is "virksomhet" or "begrep").Select(t => t.RefId!.Value).Distinct().ToList();
        var begreper = await db.Begreper.AsNoTracking().Where(b => refIder.Contains(b.Id))
            .Select(b => new { b.Id, b.Term, b.Begrepskategori, b.Navneformgrunn, b.Godkjenning, b.VirksomhetReferanseId })
            .ToDictionaryAsync(b => b.Id, ct);
        var eierIder = liste.Select(t => t.VirksomhetId).Distinct().ToList();
        var navn = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        // Eiernavnet: visningsnavnet der det finnes, ellers navnet i katalogen.
        var eiernavn = await db.Virksomheter.AsNoTracking().Where(v => eierIder.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Navn, ct);
        var ansvarlig = new Dictionary<Guid, TaggAnsvarlig>();
        var ut = new List<TaggOppslag>();
        foreach (var t in liste)
        {
            var b = t.RefId is { } r ? begreper.GetValueOrDefault(r) : null;
            TaggAnsvarlig? a = null;
            if (t.Kind == "virksomhet" && b?.VirksomhetReferanseId is { } aid)
            {
                if (!ansvarlig.TryGetValue(aid, out a)) ansvarlig[aid] = a = await AnsvarligAsync(aid, navn, ct);
            }
            ut.Add(new TaggOppslag(t.Id, t.Kind, t.Kilde, t.KildeDetalj, t.VirksomhetId, navn.GetValueOrDefault(t.VirksomhetId) ?? eiernavn.GetValueOrDefault(t.VirksomhetId), t.RefId, b?.Term,
                b?.Begrepskategori, b?.Navneformgrunn, b?.Godkjenning, b?.VirksomhetReferanseId, a));
        }
        return ut;
    }

    /// <summary>Følger aktøren til den som har ansvaret nå. Stopper ved en syklus (det som er nådd, står) og etter 20 ledd.</summary>
    public async Task<TaggAnsvarlig> AnsvarligAsync(Guid aktorId, IReadOnlyDictionary<Guid, string> navn, CancellationToken ct = default)
    {
        var sett = new HashSet<Guid>();
        var vei = new List<AnsvarligLedd>();
        var naa = aktorId;
        var idag = DateOnly.FromDateTime(DateTime.UtcNow);
        string Navn(Guid id, string? reserve) => navn.GetValueOrDefault(id) ?? reserve ?? id.ToString();
        for (var i = 0; i < 20 && sett.Add(naa); i++)
        {
            var v = await db.Virksomheter.AsNoTracking().Where(x => x.Id == naa)
                .Select(x => new { x.Id, x.Navn, x.ErstattetAvId, x.Livsstatus, x.GyldigTil }).FirstOrDefaultAsync(ct);
            if (v is null) break;
            if (v.ErstattetAvId is { } erstattet)
            {
                vei.Add(new AnsvarligLedd(v.Id, Navn(v.Id, v.Navn), "erstattet"));
                naa = erstattet;
                continue;
            }
            var utgatt = v.Livsstatus == "nedlagt" || (v.GyldigTil is { } til && til < idag);
            if (!utgatt) return new TaggAnsvarlig(v.Id, Navn(v.Id, v.Navn), vei, [], false);

            var etterfolgere = await db.Strukturkanter.AsNoTracking()
                .Where(k => k.Kategori == Strukturkanter.Relasjon && k.Typekode == "etterfolger" && k.TilVirksomhetId == v.Id
                            && k.FraVirksomhetId != null && k.Entitetsstatus == Strukturkanter.Gjeldende && k.Status != Strukturkanter.Avvist
                            && (k.OppdagelsesKilde == "monster:livslop-etterfolger"
                                || (k.OppdagelsesKilde == "monster:livslop-etterfolger-tekst" && k.Begrunnelse != null
                                    && k.Begrunnelse.Contains("monster:livslop-overtar-alle-oppgavene-til"))
                                || k.Status == Strukturkanter.FagligVurdert || k.Status == Strukturkanter.Godkjent))
                .Select(k => k.FraVirksomhetId!.Value).Distinct().ToListAsync(ct);
            if (etterfolgere.Count == 1)
            {
                vei.Add(new AnsvarligLedd(v.Id, Navn(v.Id, v.Navn), "etterfolger"));
                naa = etterfolgere[0];
                continue;
            }
            var delt = etterfolgere.Select(e => new AnsvarligLedd(e, Navn(e, null), "etterfolger")).OrderBy(e => e.Navn, StringComparer.Ordinal).ToList();
            return new TaggAnsvarlig(v.Id, Navn(v.Id, v.Navn), vei, delt, etterfolgere.Count == 0);
        }
        var sist = await db.Virksomheter.AsNoTracking().Where(x => x.Id == naa).Select(x => x.Navn).FirstOrDefaultAsync(ct);
        return new TaggAnsvarlig(naa, Navn(naa, sist), vei, [], false);
    }
}

/// <summary>Én gruppe tagger i eierskapsrettingen.</summary>
/// <param name="Utfall"><c>flyttet</c> (til rettskildens ansvarlige departement) | <c>duplikat_arkivert</c> (departementet hadde alt samme tagg) |
/// <c>uten_departement</c> (kilden har ikke et departement i katalogen; ikke endret) | <c>ikke_nasjonal</c> (vilkår, tjeneste, regel eller et
/// eget faktabegrep; virksomhetens arbeid, ikke endret).</param>
public sealed record EierskapRad(Guid RettskildeId, string Rettskilde, Guid GammelEierId, string GammelEier, Guid? NyEierId, string? NyEier, string Kind,
    int Antall, string Utfall);

public sealed record EierskapRapport(bool Skrevet, int Vurdert, IReadOnlyDictionary<string, int> PerUtfall, IReadOnlyList<EierskapRad> Rader);

/// <summary>
/// [Ny, oppdraget 2026-12-18 «tagg alt», docs/39 §3.2] Retter eierskapet til taggene som er nasjonale opplysninger om teksten (aktørlaget, og
/// begrepstagger mot en navneform, klasse, rolle, gruppe eller et område): de skal eies av rettskildens ansvarlige departement, samme regel som
/// sveipene bruker. Taggene i forvaltningsområdeforskriften var eid av Testkommunen fordi brukeren som kjørte sveipet, hørte til der.
/// <para>
/// Tagger som er en virksomhets eget arbeid (vilkår, tjeneste, regel, eget faktabegrep), flyttes ikke; de listes. En kilde uten departement i
/// katalogen gir ingen ny eier (CLAUDE.md §8). Tørrkjøring er standard; en ny kjøring flytter ingenting.
/// </para>
/// </summary>
public sealed class TaggEierskapTjeneste(RegelIdeDbContext db, VirksomhetOppslagTjeneste virksomhetOppslag)
{
    /// <param name="rettskildeIder">Bare taggene i disse kildene (tester). NULL = alle.</param>
    public async Task<EierskapRapport> RettAsync(bool skriv, string bruker, CancellationToken ct = default, IReadOnlyCollection<Guid>? rettskildeIder = null)
    {
        // Visningsnavnet der det finnes, ellers navnet i katalogen.
        var visning = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var katalognavn = await db.Virksomheter.AsNoTracking().Select(v => new { v.Id, v.Navn }).ToDictionaryAsync(v => v.Id, v => v.Navn, ct);
        string? Navn(Guid id) => visning.GetValueOrDefault(id) ?? katalognavn.GetValueOrDefault(id);
        // Alle versjoner: en tagg kan stå i en erstattet versjon, og eieren der er også departementet.
        var kilder = await db.Rettskilder.AsNoTracking()
            .Select(r => new { r.Id, Tittel = r.Kortnavn ?? r.Tittel, r.AnsvarligDepartement }).ToDictionaryAsync(r => r.Id, ct);
        var tagger = await db.TekstTagger.Where(t => t.Entitetsstatus == "gjeldende" && (rettskildeIder == null || rettskildeIder.Contains(t.RettskildeId)))
            .ToListAsync(ct);
        var refIder = tagger.Where(t => t.Kind == "begrep" && t.RefId != null).Select(t => t.RefId!.Value).Distinct().ToList();
        var kategori = await db.Begreper.AsNoTracking().Where(b => refIder.Contains(b.Id))
            .Select(b => new { b.Id, b.Begrepskategori }).ToDictionaryAsync(b => b.Id, b => b.Begrepskategori, ct);

        var departementer = new Dictionary<Guid, List<Guid>>();
        var cache = new Dictionary<string, Guid?>(StringComparer.Ordinal);
        async Task<List<Guid>> DepartementerAsync(Guid rettskildeId)
        {
            if (departementer.TryGetValue(rettskildeId, out var l)) return l;
            l = [];
            foreach (var d in kilder.GetValueOrDefault(rettskildeId)?.AnsvarligDepartement ?? [])
            {
                if (!cache.TryGetValue(d, out var e)) cache[d] = e = await virksomhetOppslag.FinnVirksomhetIdForNavnAsync(d);
                if (e is { } id) l.Add(id);
            }
            return departementer[rettskildeId] = l;
        }

        var nokler = tagger.Select(t => (t.VirksomhetId, t.RettskildeId, t.NodeEid, t.StartOffset, t.EndOffset, t.Kind, t.RefId)).ToHashSet();
        var rader = new Dictionary<(Guid, Guid, Guid?, string, string), int>();
        var vurdert = 0;
        foreach (var t in tagger)
        {
            var dep = await DepartementerAsync(t.RettskildeId);
            if (dep.Contains(t.VirksomhetId)) continue;
            vurdert++;
            var gammelEier = t.VirksomhetId;
            var nasjonal = t.Kind == "virksomhet"
                           || (t.Kind == "begrep" && t.RefId is { } r && kategori.GetValueOrDefault(r) is { } k && (k == "virksomhet" || Nodetyper.HarGruppefunksjon(k)));
            string utfall;
            Guid? ny = null;
            if (!nasjonal) utfall = "ikke_nasjonal";
            else if (dep.Count == 0) utfall = "uten_departement";
            else
            {
                ny = dep[0];
                var nokkel = (ny.Value, t.RettskildeId, t.NodeEid, t.StartOffset, t.EndOffset, t.Kind, t.RefId);
                if (nokler.Contains(nokkel))
                {
                    utfall = "duplikat_arkivert";
                    t.Entitetsstatus = "arkivert";
                    db.Proveniens.Add(ProveniensHjelper.NyRad("tekst_tagg", t.Id, t.VirksomhetId, "arkivert", bruker));
                }
                else
                {
                    utfall = "flyttet";
                    nokler.Add(nokkel);
                    db.Proveniens.Add(ProveniensHjelper.NyRad("tekst_tagg", t.Id, ny, "eier_endret", bruker));
                    t.VirksomhetId = ny.Value;
                }
            }
            var rk = (t.RettskildeId, gammelEier, ny, t.Kind, utfall);
            rader[rk] = rader.GetValueOrDefault(rk) + 1;
        }
        var ut = new List<EierskapRad>();
        foreach (var ((kilde, gammel, ny, kind, utfall), antall) in rader)
        {
            ut.Add(new EierskapRad(kilde, kilder.GetValueOrDefault(kilde)?.Tittel ?? kilde.ToString(), gammel,
                Navn(gammel) ?? gammel.ToString(), ny,
                ny is { } n ? Navn(n) : null, kind, antall, utfall));
        }
        if (skriv) await db.SaveChangesAsync(ct);
        else db.ChangeTracker.Clear();
        return new EierskapRapport(skriv, vurdert, ut.GroupBy(r => r.Utfall).ToDictionary(g => g.Key, g => g.Sum(r => r.Antall)),
            ut.OrderBy(r => r.Utfall, StringComparer.Ordinal).ThenBy(r => r.Rettskilde, StringComparer.Ordinal).ToList());
    }
}

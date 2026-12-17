using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

// [Ny, oppdraget 2026-12-17 «komplett aktørliste med alle lovkoblinger»] Hele aktørlista med lovkoblingene til hver aktør, for eksporten til den
// statiske nettsiden (nettside/aktorer/, docs/37 §13). Prosjekteieren vil se hva hver aktør er ansvarlig for etter loven, særlig for en kommune:
// egne kanter (aktøren er avsender eller motpart) og kantene aktøren arver gjennom en klasse eller rolle («via klassen kommune»). Bare kanter med
// hjemmel i korpus. Avviste og foreldede kanter er ute (spørringsfilteret), og kanter som ikke gjelder lenger (gyldighet eller opphevet hjemmel), er
// ute (FiltrerGjeldendeAsync). Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24): et medlemskap som bare bygger på den, vises som premiss med
// kilden utenfor korpus, aldri som en lovkobling. Ingenting lagres, og ingen personnavn (opprettet av, endret av) er med.

/// <summary>Merket for én kobling: samme felter som <see cref="LeddMerke"/>, men regelen som id. Regelen står én gang i <see cref="AktorLovkoblinger.Regler"/>.</summary>
public sealed record LovkoblingMerke(string? Godkjenning, bool Kvalitetssikret, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Kilde, bool Maskinelt, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RegelId)
{
    public static LovkoblingMerke Fra(LeddMerke m) => new(m.Godkjenning, m.Kvalitetssikret, m.Kilde, m.Maskinelt, m.Regel?.Id);
}

/// <summary>En node i en kobling: aktør (visningsnavnet) eller begrep (klasse, rolle, område).</summary>
public sealed record LovkoblingNode(string Type, Guid Id, string Navn, string? Nodetype)
{
    public static LovkoblingNode Fra(KantnodeVisning n) => new(n.Type, n.Id, n.Navn, n.Nodetype);
}

/// <summary>Rettskilden en kobling har hjemmel i. Står én gang per fil.</summary>
public sealed record LovkoblingRettskilde(string Tittel, string? Kortnavn, string Kildetype, string? Eli);

/// <summary>
/// Én lovkobling: en strukturkant med hjemmel i korpus. <see cref="Retning"/> sier hvordan den gjelder aktøren eller klassen i fila: <c>fra</c> (aktøren
/// er avsender), <c>til</c> (aktøren er motpart), <c>har</c> (fra klassen) eller <c>overfor</c> (til klassen). <see cref="Sitat"/> er kommentaren på
/// kanten (for maskinelle kanter sitatet fra leddet). Tomme felter skrives ikke (filstørrelsen på nettsiden).
/// </summary>
public sealed record Lovkobling(Guid Id, string Retning, string Kategori, string Typekode, string Visningstekst, LovkoblingNode Fra,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LovkoblingNode? Til, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Objekt, string Polaritet, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Modalitet,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Avgrensning, Guid RettskildeId, string Eid, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Kunnskapsstatus,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Sitat, LovkoblingMerke Merke);

/// <summary>Et premiss for et medlemskap eller rolleinnehav (M, I, eller territoriekanten for et utledet medlemskap). Kan ha kilde utenfor korpus.</summary>
public sealed record LovkoblingPremiss(Guid Id, string Kategori, string Typekode, string Visningstekst, Guid? RettskildeId, string? Eid,
    string? KildeUtenforKorpusType, string? KildeUtenforKorpusTekst, string? Kunnskapsstatus, LovkoblingMerke Merke);

/// <summary>Aktøren selv, uten koblinger.</summary>
public sealed record LovkoblingAktor(Guid Id, string Navn, string Registernavn, string? Organisasjonsnummer, string? Forvaltningsniva, string? Aktortype,
    string? Livsstatus, DateOnly? GyldigTil, Guid? ErstattetAvId, LovkoblingMerke Merke);

/// <summary>En klasse eller rolle aktøren er medlem av eller har: veien dit (nodene i rekkefølge), premissene, svaret etter svakeste premiss, og hvor
/// mange lovkoblinger klassen har (de står i klassens egen fil).</summary>
public sealed record LovkoblingKlassevei(Guid Id, string Term, string? Nodetype, IReadOnlyList<LovkoblingNode> Vei, IReadOnlyList<Guid> Premisser,
    string Kunnskapsstatus, bool Forslag, int Koblinger);

/// <summary>Fila for én aktør: egne koblinger, klassene med veien, premissene og rettskildene som brukes.</summary>
public sealed record AktorLovkoblingFil(LovkoblingAktor Aktor, IReadOnlyList<Lovkobling> Egne, IReadOnlyList<LovkoblingKlassevei> Klasser,
    IReadOnlyList<LovkoblingPremiss> Premisser, IReadOnlyDictionary<Guid, LovkoblingRettskilde> Rettskilder);

/// <summary>Fila for én klasse eller rolle: koblingene alle medlemmene arver, og hvor mange aktører i lista som når den.</summary>
public sealed record KlasseLovkoblingFil(LovkoblingNode Klasse, int Aktorer, IReadOnlyList<Lovkobling> Koblinger,
    IReadOnlyDictionary<Guid, LovkoblingRettskilde> Rettskilder);

/// <summary>Én rad i registeret: aktøren med tallene, så lista kan søkes og filtreres uten å hente filene.</summary>
public sealed record AktorLovkoblingRad(Guid Id, string Navn, string? Organisasjonsnummer, string? Forvaltningsniva, string? Aktortype, string? Livsstatus,
    LovkoblingMerke Merke, int Egne, IReadOnlyDictionary<string, int> EgnePerKategori, int EgneMaskinelle, int ViaKlasse,
    IReadOnlyList<LovkoblingNode> Klasser, int Rettskilder)
{
    /// <summary>Egne koblinger i «Kvalitetssikret» (godkjent eller faglig vurdert utenfor fasitimporten, docs/09 §62).</summary>
    public int EgneKvalitetssikret { get; init; }

    /// <summary>Arvede koblinger i «Kvalitetssikret»: kanten er kvalitetssikret og veien til klassen har ingen forslag.</summary>
    public int ViaKlasseKvalitetssikret { get; init; }
}

/// <summary>Hele svaret. <see cref="Regler"/> er reglene fra presisjonsregisteret som merkene viser til.</summary>
public sealed record AktorLovkoblinger(DateTimeOffset Generert, IReadOnlyList<AktorLovkoblingRad> Register, IReadOnlyDictionary<string, PresisjonRegel> Regler,
    IReadOnlyList<AktorLovkoblingFil> Aktorer, IReadOnlyList<KlasseLovkoblingFil> Klasser);

public sealed class AktorLovkoblingTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    /// <summary>M og I er premisser for veien til klassen (medlemskap, rolleinnehav), ikke noe medlemmene arver.</summary>
    public static bool ArvesGjennomKlassen(string kategori) => kategori is not (Strukturkanter.Medlemskap or Strukturkanter.Rolleinnehav);

    public async Task<AktorLovkoblinger> AlleAsync(CancellationToken ct = default)
    {
        var register = Presisjonsregister.Standard;
        var visningsnavn = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var aktorer = await db.Virksomheter.AsNoTracking().Where(v => v.Godkjenning != Strukturkanter.Avvist)
            .OrderBy(v => v.Navn).ThenBy(v => v.Id).ToListAsync(ct);

        // Alle kanter med hjemmel i korpus som gjelder (spørringsfilteret tar avvist og foreldet).
        var kanter = await kanttjeneste.FiltrerGjeldendeAsync(await db.Strukturkanter.AsNoTracking()
            .Where(k => k.HjemmelRettskildeId != null && k.HjemmelEid != null).ToListAsync(ct), ct);
        var visninger = (await kanttjeneste.ByggVisningerAsync(kanter, perspektiv: null, ct)).ToDictionary(v => v.Id);
        var kantPerId = kanter.ToDictionary(k => k.Id);
        var rettskildeIder = kanter.Select(k => k.HjemmelRettskildeId!.Value).Distinct().ToList();
        var rettskilder = await db.Rettskilder.AsNoTracking().Where(r => rettskildeIder.Contains(r.Id))
            .Select(r => new { r.Id, r.Tittel, r.Kortnavn, r.Kildetype, r.Eli }).ToDictionaryAsync(r => r.Id, r => new LovkoblingRettskilde(r.Tittel, r.Kortnavn, r.Kildetype, r.Eli), ct);

        Lovkobling Kobling(Guid id, string retning)
        {
            var k = kantPerId[id];
            var v = visninger[id];
            return new Lovkobling(id, retning, k.Kategori, k.Typekode, v.Visningstekst, LovkoblingNode.Fra(v.Fra), v.Til is null ? null : LovkoblingNode.Fra(v.Til),
                k.Objekt, k.Polaritet, k.Modalitet, k.AvgrensningTekst, k.HjemmelRettskildeId!.Value, k.HjemmelEid!, k.Kunnskapsstatus, k.Kommentar,
                LovkoblingMerke.Fra(LeddMerke.ForKant(k, register)));
        }
        IEnumerable<Lovkobling> Sortert(IEnumerable<Lovkobling> l) => l
            .OrderBy(x => rettskilder[x.RettskildeId].Kildetype == "Lov" ? 0 : 1).ThenBy(x => rettskilder[x.RettskildeId].Tittel, StringComparer.Ordinal)
            .ThenBy(x => x.Eid, StringComparer.Ordinal).ThenBy(x => x.Kategori, StringComparer.Ordinal).ThenBy(x => x.Id);
        IReadOnlyDictionary<Guid, LovkoblingRettskilde> Kilder(IEnumerable<Lovkobling> l, IEnumerable<Guid?> flere) =>
            l.Select(x => (Guid?)x.RettskildeId).Concat(flere).OfType<Guid>().Distinct().Where(rettskilder.ContainsKey).OrderBy(x => x)
                .ToDictionary(x => x, x => rettskilder[x]);

        // Egne kanter per aktør (avsender eller motpart).
        var egne = new Dictionary<Guid, List<(Guid Id, string Retning)>>();
        foreach (var k in kanter)
        {
            if (k.FraVirksomhetId is { } f) (egne.TryGetValue(f, out var lf) ? lf : egne[f] = []).Add((k.Id, "fra"));
            if (k.TilVirksomhetId is { } t && t != k.FraVirksomhetId) (egne.TryGetValue(t, out var lt) ? lt : egne[t] = []).Add((k.Id, "til"));
        }

        // Veiene til klassene og rollene (samme regel som kompetanse via klasse, #418), og koblingene per klasse.
        var (veier, premissKanter) = await new KompetanseViaKlasseTjeneste(db, kanttjeneste).KlasseveierAsync(aktorer.Select(a => a.Id).ToList(), ct);
        var noderIder = veier.Values.SelectMany(l => l.SelectMany(v => v.Noder)).ToHashSet();
        var noder = await db.Begreper.AsNoTracking().Where(b => noderIder.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => new LovkoblingNode("begrep", b.Id, b.Term, b.Begrepskategori), ct);
        var perKlasse = noderIder.ToDictionary(n => n, _ => new List<(Guid Id, string Retning)>());
        foreach (var k in kanter.Where(k => ArvesGjennomKlassen(k.Kategori)))
        {
            if (k.FraBegrepId is { } f && perKlasse.TryGetValue(f, out var lf)) lf.Add((k.Id, "har"));
            if (k.TilBegrepId is { } t && t != k.FraBegrepId && perKlasse.TryGetValue(t, out var lt)) lt.Add((k.Id, "overfor"));
        }
        var premissVisninger = (await kanttjeneste.ByggVisningerAsync(premissKanter.Values.ToList(), perspektiv: null, ct)).ToDictionary(v => v.Id);

        var filer = new List<AktorLovkoblingFil>();
        var rader = new List<AktorLovkoblingRad>();
        foreach (var a in aktorer)
        {
            var aktor = new LovkoblingAktor(a.Id, visningsnavn.GetValueOrDefault(a.Id) ?? a.Navn, a.Navn, a.Organisasjonsnummer, a.Forvaltningsniva,
                a.Aktortype, a.Livsstatus, a.GyldigTil, a.ErstattetAvId, LovkoblingMerke.Fra(LeddMerke.ForVirksomhet(a, register)));
            var mine = Sortert(egne.GetValueOrDefault(a.Id, []).Select(x => Kobling(x.Id, x.Retning))).ToList();
            var klasser = veier.GetValueOrDefault(a.Id, [])
                .Select(v =>
                {
                    var svakest = SvakestePremiss.Finn(v.Premisser.Select(id => (id, premissKanter[id].Kunnskapsstatus)));
                    var n = noder[v.NodeId];
                    return new LovkoblingKlassevei(n.Id, n.Navn, n.Nodetype, v.Noder.Select(x => noder[x]).ToList(), v.Premisser,
                        SvakestePremiss.SvarStatus(svakest?.Kunnskapsstatus), v.Premisser.Any(id => premissKanter[id].Status != Strukturkanter.Godkjent),
                        perKlasse[v.NodeId].Count);
                })
                .OrderBy(k => k.Vei.Count).ThenBy(k => k.Term, StringComparer.Ordinal).ToList();
            var premisser = klasser.SelectMany(k => k.Premisser).Distinct().Select(id =>
                {
                    var k = premissKanter[id];
                    return new LovkoblingPremiss(id, k.Kategori, k.Typekode, premissVisninger[id].Visningstekst, k.HjemmelRettskildeId, k.HjemmelEid,
                        k.KildeUtenforKorpusType, k.KildeUtenforKorpusTekst, k.Kunnskapsstatus, LovkoblingMerke.Fra(LeddMerke.ForKant(k, register)));
                })
                .OrderBy(p => p.Id).ToList();
            filer.Add(new AktorLovkoblingFil(aktor, mine, klasser, premisser, Kilder(mine, premisser.Select(p => p.RettskildeId))));

            // Samme kant kan nås gjennom flere klasser; den telles én gang.
            var arvet = klasser.SelectMany(k => perKlasse[k.Id].Select(x => x.Id)).ToHashSet();
            rader.Add(new AktorLovkoblingRad(a.Id, aktor.Navn, a.Organisasjonsnummer, a.Forvaltningsniva, a.Aktortype, a.Livsstatus, aktor.Merke, mine.Count,
                mine.GroupBy(x => x.Kategori).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
                mine.Count(x => x.Merke.Maskinelt && !x.Merke.Kvalitetssikret), arvet.Count,
                klasser.Select(k => noder[k.Id]).ToList(),
                mine.Select(x => x.RettskildeId).Concat(arvet.Select(id => kantPerId[id].HjemmelRettskildeId!.Value)).Distinct().Count())
            {
                EgneKvalitetssikret = mine.Count(x => x.Merke.Kvalitetssikret),
                ViaKlasseKvalitetssikret = klasser.Where(k => !k.Forslag).SelectMany(k => perKlasse[k.Id].Select(x => x.Id))
                    .Where(id => Spor.ErKvalitetssikret(kantPerId[id].Status, kantPerId[id].OppdagelsesKilde)).Distinct().Count(),
            });
        }

        var klassefiler = perKlasse.Where(k => k.Value.Count > 0).OrderBy(k => noder[k.Key].Navn, StringComparer.Ordinal).ThenBy(k => k.Key)
            .Select(k =>
            {
                var koblinger = Sortert(k.Value.Select(x => Kobling(x.Id, x.Retning))).ToList();
                return new KlasseLovkoblingFil(noder[k.Key], veier.Values.Count(l => l.Any(v => v.NodeId == k.Key)), koblinger, Kilder(koblinger, []));
            })
            .ToList();

        var regler = filer.SelectMany(f => f.Egne.Select(x => x.Merke).Append(f.Aktor.Merke).Concat(f.Premisser.Select(p => p.Merke)))
            .Concat(klassefiler.SelectMany(f => f.Koblinger.Select(x => x.Merke)))
            .Select(m => m.RegelId).OfType<string>().Distinct().Order(StringComparer.Ordinal)
            .ToDictionary(id => id, id => register.Fil.Regler.First(r => r.Id == id));

        return new AktorLovkoblinger(DateTimeOffset.UtcNow, rader, regler, filer, klassefiler);
    }
}

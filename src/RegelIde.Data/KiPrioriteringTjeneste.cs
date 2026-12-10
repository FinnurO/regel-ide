using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>En aktør på en lov i prioriteringen: hvor mange ledd i loven navnet står i, det første, og navneformene som ble søkt.
/// [ENDRET, prosjekteierens avgjørelse 2026-12-08] Statsforvalterembetene står som ÉN aktør, klassen «statsforvalter»: da er <paramref name="VirksomhetId"/>
/// klassens id, <paramref name="FdbId"/> og <paramref name="FdbLenke"/> er null, <paramref name="Medlemmer"/> er embetene, og forekomstene er leddene der
/// minst ett av dem er nevnt (ikke summen).</summary>
public sealed record PrioritertAktor(Guid VirksomhetId, string Navn, int? FdbId, string? FdbLenke, int Forekomster, string ForsteEid, IReadOnlyList<string> Former)
{
    public IReadOnlyList<string> Medlemmer { get; init; } = [];
}

/// <summary>Et par (lov, aktør) før rangeringen, med leddene navnet står i (i lovens rekkefølge).</summary>
public sealed record PrioriteringPar(string Lov, string Eli, Guid RettskildeId, string Tittel, PrioritertAktor Aktor, IReadOnlyList<string> Eider);

/// <summary>En gjeldende lov i korpuset med aktører fra Forvaltningsdatabasens lovliste som DigRett ikke har koblet til loven.</summary>
public sealed record PrioritertLov(int Rang, string Lov, string Eli, Guid RettskildeId, string Tittel, int Aktorer, int Forekomster,
    IReadOnlyList<PrioritertAktor> AktorListe);

/// <summary>Tellingene bak lista. <c>Grunner</c> er utfallet av koblingen aktør → enhet (CLAUDE.md §24).
/// [ENDRET, 2026-12-08] <c>ParMedNavnetILoven</c> teller embetene hver for seg; <c>ParEtterKlasse</c> teller klassen «statsforvalter» som én aktør.</summary>
public sealed record PrioriteringTelling(int AktorerProvd, int Koblet, IReadOnlyDictionary<string, int> Grunner, int ParILovlistene,
    int ParGjeldendeUtenKobling, int ParMedNavnetILoven, int Lover, int ParEtterKlasse = 0);

public sealed record KiPrioritering(DateTimeOffset Beregnet, string Sitering, string Forbehold, string Bruk, PrioriteringTelling Telling,
    IReadOnlyList<PrioritertLov> Lover);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08, oppfølger 1 etter docs/37] <b>Lovlisten som prioritering, ikke som forslag.</b> Hvilke gjeldende lover
/// i korpuset bør KI-sveipene analysere først? En lov kommer med når en statlig aktør er koblet entydig til en enhet i Forvaltningsdatabasen (Sikt),
/// loven står i enhetens lovliste, navnet til aktøren står i loven, og DigRett ikke har noen kobling mellom aktøren og loven. Rangert etter antall slike
/// aktører, så antall ledd navnene står i. [ENDRET, prosjekteierens avgjørelse 2026-12-08] Statsforvalterembetene teller som ÉN aktør, klassen
/// «statsforvalter» (<see cref="SlaSammenKlasse"/>).
/// <para>
/// <b>Lager ingenting.</b> Ingen forslag, ingen kanter, ingen tagger; ingenting fra Sikt lagres (cache i prosessen, <see cref="ForvaltningsdatabaseKlient"/>).
/// Svaret har Sikts faste sitering. Lovlisten er aldri hjemmel (CLAUDE.md §24, docs/37 §6).
/// </para>
/// <para>
/// <b>Bare der navnet står i loven.</b> Juristrunden for docs/37 målte 12 av 12 der navnet står i loven og 4 av 12 der det ikke står. Bare den første
/// gruppen er med. Navneformene som søkes, er aktørens egne (alle som ikke er avvist, også utgåtte), registernavnet, og for et medlem av en klasse
/// (M-kant eller forvaltningsnivået) de generiske navneformene som begynner med klassens term («statsforvalteren» for klassen «statsforvalter»).
/// Søket er en delstreng uten skille på store og små bokstaver, i gjeldende ledd som ikke er opphevet eller merknad. Nynorske former som ikke er
/// registrert («statsforvaltaren»), finnes ikke.
/// </para>
/// <para>
/// <b>Koblingen aktør → enhet</b> er den samme som i docs/37 §2: orgnr når nøyaktig én enhet har det, ellers eksakt navn når nøyaktig én enhet har det og
/// ikke har et annet orgnr. Flere enheter gir ingen kobling. <b>DigRetts koblinger</b> er de fem i docs/37 §2: strukturkant (hjemmel i loven eller i en
/// forskrift med hjemmel i den), ressort (F med loven som objekt), klasse, tagg og navneform-binding.
/// </para>
/// </summary>
public sealed class KiPrioriteringTjeneste(RegelIdeDbContext db, ForvaltningsdatabaseKlient klient)
{
    public const string Bruk = "Prioritering for KI-sveipene: hvilke lover som bør analyseres først. Lager ingen forslag eller kanter. "
        + "Forvaltningsdatabasens lovliste er aldri hjemmel; en kobling må ha hjemmel i teksten (docs/37 §6, prosjekteierens avgjørelse 2026-12-08).";

    private static readonly Regex EliNokkel = new(@"/eli/(lov|forskrift)/(\d{4})/(\d{2})/(\d{2})(?:/(\d+))?/", RegexOptions.CultureInvariant);

    /// <summary>«…/eli/lov/2001/06/15/59/nor» → «lov/2001-06-15-59». Null for andre former.</summary>
    public static string? Nokkel(string? eli)
    {
        var m = EliNokkel.Match(eli ?? "");
        if (!m.Success) return null;
        return $"{m.Groups[1].Value}/{m.Groups[2].Value}-{m.Groups[3].Value}-{m.Groups[4].Value}"
               + (m.Groups[5].Success ? $"-{int.Parse(m.Groups[5].Value)}" : "");
    }

    private static string Norm(string? s) => Regex.Replace((s ?? "").Normalize().Trim(), @"\s+", " ").ToLowerInvariant();

    /// <summary>
    /// [Ny, prosjekteierens avgjørelse 2026-12-08] <b>Statsforvalterembetene teller som én aktør.</b> Kompetansen hører hjemme på klassen (docs/37 §6),
    /// og ti embeter med samme lovtekst («statsforvalteren») ga ti aktører per lov. Parene for medlemmene av klassen slås sammen per lov til ett par for
    /// klassen: forekomstene er leddene der minst ett medlem er nevnt, og medlemmene står i <see cref="PrioritertAktor.Medlemmer"/>. Andre par er uendret.
    /// Ren funksjon, så den kan testes uten database og nettverk.
    /// </summary>
    public static IReadOnlyList<PrioriteringPar> SlaSammenKlasse(IEnumerable<PrioriteringPar> par, IReadOnlySet<Guid> medlemmer, Guid klasseId, string klasseterm)
    {
        var liste = par.ToList();
        var ut = liste.Where(p => !medlemmer.Contains(p.Aktor.VirksomhetId)).ToList();
        var sortering = StringComparer.Create(new System.Globalization.CultureInfo("nb-NO"), ignoreCase: true);
        foreach (var g in liste.Where(p => medlemmer.Contains(p.Aktor.VirksomhetId)).GroupBy(p => p.Lov))
        {
            var forste = g.First();
            // Leddene i lovens rekkefølge: rekkefølgen i hvert medlems liste er lovens, og de flettes uten duplikater.
            var eider = g.SelectMany(p => p.Eider).Distinct(StringComparer.Ordinal).ToList();
            var rekkefolge = g.SelectMany(p => p.Eider.Select((e, i) => (e, i))).GroupBy(x => x.e).ToDictionary(x => x.Key, x => x.Min(y => y.i));
            eider = eider.OrderBy(e => rekkefolge[e]).ToList();
            var klasse = new PrioritertAktor(klasseId, $"klassen «{klasseterm}» ({g.Count()} {(g.Count() == 1 ? "embete" : "embeter")})", null, null, eider.Count, eider[0],
                g.SelectMany(p => p.Aktor.Former).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList())
            { Medlemmer = g.Select(p => p.Aktor.Navn).Order(sortering).ToList() };
            ut.Add(forste with { Aktor = klasse, Eider = eider });
        }
        return ut;
    }

    /// <summary>Rangeringen: flest aktører, så flest forekomster, så tittelen. Ren funksjon, så den kan testes uten database og nettverk.</summary>
    public static IReadOnlyList<PrioritertLov> Ranger(IEnumerable<PrioriteringPar> par)
    {
        var sortering = StringComparer.Create(new System.Globalization.CultureInfo("nb-NO"), ignoreCase: true);
        return par.GroupBy(p => p.Lov)
            .Select(g => (g.First().Lov, g.First().Eli, g.First().RettskildeId, g.First().Tittel,
                Aktorer: g.Select(x => x.Aktor).OrderByDescending(a => a.Forekomster).ThenBy(a => a.Navn, sortering).ToList()))
            .OrderByDescending(x => x.Aktorer.Count).ThenByDescending(x => x.Aktorer.Sum(a => a.Forekomster)).ThenBy(x => x.Tittel, sortering)
            .Select((x, i) => new PrioritertLov(i + 1, x.Lov, x.Eli, x.RettskildeId, x.Tittel, x.Aktorer.Count, x.Aktorer.Sum(a => a.Forekomster), x.Aktorer))
            .ToList();
    }

    public async Task<KiPrioritering> BeregnAsync(int? topp, CancellationToken ct = default)
    {
        var eldste = DateTimeOffset.UtcNow;
        void Hentet(DateTimeOffset h) { if (h < eldste) eldste = h; }

        // ---- Aktørene: statlige, ikke avvist (docs/37 §2). ----
        var aktorer = await db.Virksomheter.AsNoTracking()
            .Where(v => (v.Forvaltningsniva == null
                         || (v.Forvaltningsniva != Forvaltningsnivaer.Kommune && v.Forvaltningsniva != Forvaltningsnivaer.Fylkeskommune))
                        && v.Godkjenning != Strukturkanter.Avvist)
            .OrderBy(v => v.Navn)
            .Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer, v.Forvaltningsniva }).ToListAsync(ct);

        // ---- Koblingen aktør → enhet (CLAUDE.md §24). ----
        var grunner = new Dictionary<string, int>();
        var koblet = new List<(Guid Id, string Navn, int Fdb)>();
        foreach (var a in aktorer)
        {
            var kand = new Dictionary<int, string>();
            if (!string.IsNullOrWhiteSpace(a.Organisasjonsnummer))
            {
                var o = await klient.EnhetForOrgnrAsync(a.Organisasjonsnummer, ct);
                Hentet(o.Hentet);
                if (o.Data is { } fid) kand[fid] = "orgnr";
            }
            var sok = await klient.SokAsync(Regex.Replace(a.Navn.Trim(), @"\s+", " "), ct);
            Hentet(sok.Hentet);
            foreach (var t in sok.Data.Where(t => Norm(t.Navn) == Norm(a.Navn) || Norm(t.Kortnavn) == Norm(a.Navn))) kand.TryAdd(t.Id, "navn");
            var detalj = new Dictionary<int, FdbGrunndata>();
            foreach (var k in kand.Where(x => x.Value == "orgnr").Select(x => x.Key).ToList())
            {
                var e = await klient.GrunndataAsync(k, ct);
                if (e is null) continue;
                Hentet(e.Hentet);
                detalj[k] = e.Data;
                // To enheter kan ha samme orgnr (Lotteri- og stiftelsestilsynet, Statped): også enhetene med samme navn som orgnr-treffet prøves.
                foreach (var nv in new[] { e.Data.Navn, e.Data.Kortnavn }.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct())
                {
                    var s2 = await klient.SokAsync(nv!, ct);
                    Hentet(s2.Hentet);
                    foreach (var t in s2.Data.Where(t => Norm(t.Navn) == Norm(nv) || Norm(t.Kortnavn) == Norm(nv))) kand.TryAdd(t.Id, "samme navn som orgnr-treffet");
                }
            }
            foreach (var k in kand.Keys.Where(k => !detalj.ContainsKey(k)).ToList())
            {
                var e = await klient.GrunndataAsync(k, ct);
                if (e is null) continue;
                Hentet(e.Hentet);
                detalj[k] = e.Data;
            }
            long? on = long.TryParse(a.Organisasjonsnummer, out var x) ? x : null;
            var medOrgnr = detalj.Where(d => on is { } n && d.Value.Organisasjonsnumre.Contains(n)).Select(d => d.Key).ToList();
            var navnTreff = detalj.Where(d => Norm(d.Value.Navn) == Norm(a.Navn) || Norm(d.Value.Kortnavn) == Norm(a.Navn)).Select(d => d.Key).ToList();
            string grunn;
            int? fdb = null;
            if (medOrgnr.Count == 1) { fdb = medOrgnr[0]; grunn = "orgnr"; }
            else if (medOrgnr.Count > 1) grunn = "flere enheter med samme orgnr";
            else if (navnTreff.Count == 1)
            {
                var eo = detalj[navnTreff[0]].Organisasjonsnumre;
                if (on is { } n && eo.Count > 0 && !eo.Contains(n)) grunn = "eksakt navn, men annet orgnr";
                else { fdb = navnTreff[0]; grunn = "eksakt navn"; }
            }
            else grunn = navnTreff.Count > 1 ? "flere enheter med samme navn" : "finnes ikke (verken orgnr eller eksakt navn)";
            grunner[grunn] = grunner.GetValueOrDefault(grunn) + 1;
            if (fdb is { } f) koblet.Add((a.Id, a.Navn, f));
        }

        // ---- Lovlistene. ----
        var lovlister = new Dictionary<Guid, List<FdbLov>>();
        foreach (var (id, _, fdb) in koblet)
        {
            var l = await klient.LoverAsync(fdb, ct);
            Hentet(l.Hentet);
            lovlister[id] = l.Data.ToList();
        }

        // ---- Korpuset: gjeldende lover og hvilke lover hver rettskilde hører til. ----
        var rettskilder = await db.Rettskilder.AsNoTracking().Where(r => r.Eli != null)
            .Select(r => new { r.Id, r.Eli, r.Kildetype, r.Importrolle, r.Entitetsstatus, r.Tittel, r.Kortnavn, r.RentEndringsvedtak }).ToListAsync(ct);
        var nokkelFor = rettskilder.ToDictionary(r => r.Id, r => Nokkel(r.Eli));
        var gjeldendeLover = rettskilder
            .Where(r => r.Kildetype == "Lov" && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende" && r.RentEndringsvedtak != true && nokkelFor[r.Id] is not null)
            .GroupBy(r => nokkelFor[r.Id]!).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.Single());
        var kildetype = rettskilder.ToDictionary(r => r.Id, r => r.Kildetype);
        var hjemmelLover = (await db.RettskildeHjemler.AsNoTracking().Select(h => new { h.RettskildeId, h.HjemmelRettskildeId }).ToListAsync(ct))
            .Where(h => kildetype.GetValueOrDefault(h.HjemmelRettskildeId) == "Lov" && nokkelFor.GetValueOrDefault(h.HjemmelRettskildeId) is not null)
            .GroupBy(h => h.RettskildeId).ToDictionary(g => g.Key, g => g.Select(h => nokkelFor[h.HjemmelRettskildeId]!).ToHashSet());
        IEnumerable<string> LoverFor(Guid? rettskildeId)
        {
            if (rettskildeId is not { } id) return [];
            var type = kildetype.GetValueOrDefault(id);
            if (type == "Lov" && nokkelFor.GetValueOrDefault(id) is { } n) return [n];
            return type == "Forskrift" ? hjemmelLover.GetValueOrDefault(id) ?? [] : [];
        }

        // ---- DigRetts koblinger aktør → lov (docs/37 §2). ----
        var aktorIder = koblet.Select(k => k.Id).ToList();
        var navneformer = await db.Begreper.AsNoTracking()
            .Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null && aktorIder.Contains(b.VirksomhetReferanseId.Value)
                        && b.Entitetsstatus == "gjeldende" && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist))
            .Select(b => new { b.Id, Aktor = b.VirksomhetReferanseId!.Value, b.Term }).ToListAsync(ct);
        var nfTilAktor = navneformer.ToDictionary(n => n.Id, n => n.Aktor);
        var dr = aktorIder.ToDictionary(id => id, _ => new HashSet<string>());
        var kanter = await db.Strukturkanter.AsNoTracking()
            .Select(k => new { k.Kategori, k.FraVirksomhetId, k.TilVirksomhetId, k.FraBegrepId, k.TilBegrepId, k.HjemmelRettskildeId, k.ObjektEli })
            .ToListAsync(ct); // spørrefilteret: gjeldende og ikke avvist
        foreach (var k in kanter)
        {
            var lo = Nokkel(k.ObjektEli);
            if (lo is not null && lo.StartsWith("lov/", StringComparison.Ordinal))
            {
                if (k.FraVirksomhetId is { } f && dr.TryGetValue(f, out var s)) s.Add(lo); // ressort
                continue;
            }
            foreach (var v in new[] { k.FraVirksomhetId, k.TilVirksomhetId })
            {
                if (v is { } id && dr.TryGetValue(id, out var s)) s.UnionWith(LoverFor(k.HjemmelRettskildeId));
            }
        }
        // Klasse: M-kant fra aktøren, eller forvaltningsnivået via kodelista.
        var kodeKlasser = await db.KodelisteKoder.AsNoTracking()
            .Where(k => k.KlasseBegrepId != null && db.Kodelister.Any(l => l.Id == k.KodelisteId && l.Kode == Forvaltningsnivaer.KodelisteKode))
            .ToDictionaryAsync(k => k.Kode, k => k.KlasseBegrepId!.Value, ct);
        var klasser = aktorIder.ToDictionary(id => id, _ => new HashSet<Guid>());
        foreach (var a in aktorer.Where(a => klasser.ContainsKey(a.Id) && a.Forvaltningsniva is not null && kodeKlasser.ContainsKey(a.Forvaltningsniva)))
            klasser[a.Id].Add(kodeKlasser[a.Forvaltningsniva!]);
        foreach (var k in kanter.Where(k => k.Kategori == Strukturkanter.Medlemskap && k.FraVirksomhetId is { } f && klasser.ContainsKey(f) && k.TilBegrepId is not null))
            klasser[k.FraVirksomhetId!.Value].Add(k.TilBegrepId!.Value);
        var perKlasse = kanter.Where(k => k.Kategori != Strukturkanter.Medlemskap && k.HjemmelRettskildeId is not null)
            .SelectMany(k => new[] { k.FraBegrepId, k.TilBegrepId }.Where(b => b is not null).Distinct().Select(b => (Klasse: b!.Value, k.HjemmelRettskildeId)))
            .GroupBy(x => x.Klasse).ToDictionary(g => g.Key, g => g.SelectMany(x => LoverFor(x.HjemmelRettskildeId)).ToHashSet());
        foreach (var (id, ks) in klasser)
            foreach (var b in ks) dr[id].UnionWith(perKlasse.GetValueOrDefault(b) ?? []);
        // Tagger på aktøren eller navneformene, og navneform-bindinger til aktøren.
        var refIder = aktorIder.Concat(navneformer.Select(n => n.Id)).ToList();
        var tagger = await db.TekstTagger.AsNoTracking().Where(t => t.Entitetsstatus == "gjeldende" && t.RefId != null && refIder.Contains(t.RefId.Value))
            .Select(t => new { RefId = t.RefId!.Value, t.RettskildeId }).Distinct().ToListAsync(ct);
        foreach (var t in tagger)
        {
            var aktor = dr.ContainsKey(t.RefId) ? t.RefId : nfTilAktor.GetValueOrDefault(t.RefId);
            if (dr.TryGetValue(aktor, out var s)) s.UnionWith(LoverFor(t.RettskildeId));
        }
        var bindinger = await db.NavneformBindinger.AsNoTracking()
            .Where(b => b.Entitetsstatus == "gjeldende" && b.Status != Strukturkanter.Avvist && b.TilVirksomhetId != null && aktorIder.Contains(b.TilVirksomhetId.Value))
            .Select(b => new { Aktor = b.TilVirksomhetId!.Value, b.RettskildeId }).Distinct().ToListAsync(ct);
        foreach (var b in bindinger) dr[b.Aktor].UnionWith(LoverFor(b.RettskildeId));

        // ---- Navneformene som søkes i loven. ----
        var klassetermer = await db.Begreper.AsNoTracking().Where(b => b.Begrepskategori == Nodetyper.Klasse && b.Entitetsstatus == "gjeldende")
            .ToDictionaryAsync(b => b.Id, b => b.Term, ct);
        var generiske = await db.Begreper.AsNoTracking()
            .Where(b => b.Begrepskategori == "virksomhet" && b.Navneformgrunn == "generisk" && b.Entitetsstatus == "gjeldende"
                        && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist))
            .Select(b => b.Term).ToListAsync(ct);
        var former = koblet.ToDictionary(k => k.Id, k =>
        {
            var f = navneformer.Where(n => n.Aktor == k.Id).Select(n => Norm(n.Term)).Append(Norm(k.Navn)).ToHashSet();
            foreach (var b in klasser[k.Id])
            {
                if (klassetermer.GetValueOrDefault(b) is not { Length: >= 4 } term) continue;
                f.UnionWith(generiske.Select(Norm).Where(g => g.StartsWith(Norm(term), StringComparison.Ordinal)));
            }
            return f.Where(x => x.Length >= 4).OrderBy(x => x, StringComparer.Ordinal).ToList();
        });

        // ---- Parene: i lovlisten, gjeldende i korpuset, ingen kobling hos oss, og navnet står i loven. ----
        int parILister = 0, parUtenKobling = 0;
        var kandidater = new List<(Guid Aktor, string Lov)>();
        foreach (var (id, _, _) in koblet)
        {
            foreach (var l in lovlister[id])
            {
                parILister++;
                if (l.Nokkel is not { } n || !gjeldendeLover.ContainsKey(n)) continue;
                if (Regex.IsMatch(l.Navn, @"^lov\s+om\s+endring", RegexOptions.IgnoreCase)) continue;
                if (dr[id].Contains(n)) continue;
                parUtenKobling++;
                kandidater.Add((id, n));
            }
        }
        kandidater = kandidater.Distinct().ToList();
        var lovIder = kandidater.Select(k => gjeldendeLover[k.Lov].Id).Distinct().ToList();
        var noder = (await db.RettskildeNoder.AsNoTracking()
                .Where(n => lovIder.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende" && !n.Opphevet && !n.ErMerknad && n.Tekst != null)
                .Select(n => new { n.RettskildeId, n.Eid, n.Tekst, n.Sorteringsrekkefolge }).ToListAsync(ct))
            .GroupBy(n => n.RettskildeId)
            .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Sorteringsrekkefolge).Select(n => (n.Eid, Tekst: n.Tekst!.ToLowerInvariant())).ToList());
        var navn = koblet.ToDictionary(k => k.Id, k => (k.Navn, k.Fdb));
        var visning = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var par = new List<PrioriteringPar>();
        foreach (var (aktor, lov) in kandidater)
        {
            var r = gjeldendeLover[lov];
            var f = former[aktor];
            var treff = (noder.GetValueOrDefault(r.Id) ?? []).Where(n => f.Any(x => n.Tekst.Contains(x, StringComparison.Ordinal))).ToList();
            if (treff.Count == 0) continue;
            var (an, fdb) = navn[aktor];
            par.Add(new PrioriteringPar(lov, r.Eli!, r.Id, r.Kortnavn ?? r.Tittel,
                new PrioritertAktor(aktor, visning.GetValueOrDefault(aktor) ?? an, fdb, ForvaltningsdatabaseKlient.Lenke(fdb), treff.Count, treff[0].Eid, f),
                treff.Select(t => t.Eid).ToList()));
        }
        // [Ny, prosjekteierens avgjørelse 2026-12-08] Embetene i klassen «statsforvalter» (forvaltningsnivået eller en M-kant) teller som én aktør.
        var etterKlasse = (IReadOnlyList<PrioriteringPar>)par;
        if (kodeKlasser.TryGetValue(Forvaltningsnivaer.Statsforvalter, out var sfKlasse))
        {
            var medlemmer = klasser.Where(k => k.Value.Contains(sfKlasse)).Select(k => k.Key).ToHashSet();
            etterKlasse = SlaSammenKlasse(par, medlemmer, sfKlasse, klassetermer.GetValueOrDefault(sfKlasse) ?? Forvaltningsnivaer.Statsforvalter);
        }
        var rangert = Ranger(etterKlasse);
        return new KiPrioritering(DateTimeOffset.UtcNow, ForvaltningsdatabaseKlient.Sitering(eldste), ForvaltningsdatabaseKlient.Forbehold, Bruk,
            new PrioriteringTelling(aktorer.Count, koblet.Count, grunner, parILister, parUtenKobling, par.Count, rangert.Count, etterKlasse.Count),
            topp is { } antall ? rangert.Take(antall).ToList() : rangert);
    }
}

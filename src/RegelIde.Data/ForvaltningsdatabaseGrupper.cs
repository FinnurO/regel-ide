using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>En gruppe (grunnenhet 20) i Forvaltningsdatabasen med medlemmene: enhetene (grunnenhet 21) som har gruppen som nærmeste overordnede.
/// <paramref name="Regel"/> er G1 (med) eller GX1, GX2, GP (utelatt).</summary>
public sealed record FdbGruppe(FdbTabellrad Rad, string? Overordnet, IReadOnlyList<FdbTabellrad> Medlemmer, string Regel, int? OverordnetId = null);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 2] Reglene for å gjøre enheter i gruppe til en klasse med medlemmer, slik
/// statsforvalterne er modellert (docs/20 §2.4–2.5: M <c>medlem_av</c> fra hver aktør til klassen). Rene funksjoner.
/// <para>
/// Tabelluttaket har ikke nærmeste overordnede enhet, så hvem som er i hvilken gruppe, leses av <c>/api/v1/enheter/{id}</c> for hver enhet i etat
/// eller gruppe (<see cref="FdbGrunndata.OverordnetId"/>). En enhet i etat (ikke gruppe), som Forsvarets høgskole under Forsvarets militære organisasjon,
/// er ikke med.
/// </para>
/// </summary>
public static class FdbGrupperRegler
{
    public const string Gruppe = "20", EnhetIGruppe = "21";

    /// <summary>Grunnenhetene i uttaket: nasjonale grupper under departement (20b), regionale grupper (20c) og enheter i etat eller gruppe (21).
    /// Nasjonale organisasjoner, etater og hovedkontor (0, 10, 11) hentes også, for C1 (samme orgnr som en virksomhet).</summary>
    public static readonly string[] Grunnenheter = ["0", "10", "11", "20b", "20c", "21"];

    /// <summary>Minste antall medlemmer som er egne aktører (a eller b) for at gruppen blir en klasse.</summary>
    public const int MinsteAntallMedlemmer = 2;

    public static readonly IReadOnlyDictionary<string, string> Regeltekster = new Dictionary<string, string>
    {
        ["G1"] = "Med: gruppe (grunnenhet 20) som er forvaltningsorgan, med minst ett medlem i uttaket: en enhet (grunnenhet 21) som er forvaltningsorgan "
            + "og har gruppen som nærmeste overordnede.",
        ["GX1"] = "Utelatt: gruppen har ingen medlemmer i uttaket (for eksempel Tingretter: tingrettene står ikke enkeltvis i Forvaltningsdatabasen).",
        ["GP"] = "Til prosjekteieren: gruppen er selskap, kirkelig rettssubjekt, stiftelse eller finansieringsinstitusjon. Prosjekteierens avgjørelse "
            + "2026-12-10 punkt 1: bare de en lov nevner, via aktørsveipet.",
        ["K1"] = $"Klasse: minst {MinsteAntallMedlemmer} medlemmer er aktører hos oss (a) eller aktive hovedenheter i Enhetsregisteret (b). Klassen, de nye "
            + "aktørene, koblingene og M medlem_av skrives.",
        ["K2"] = $"Ingen klasse: færre enn {MinsteAntallMedlemmer} medlemmer er egne aktører. Resten er underenheter, avdelinger eller mangler orgnr i "
            + "Enhetsregisteret (C6, C7). Ingenting skrives.",
        ["K3"] = "Eksisterende klasse: aktørene for medlemmene er alt medlem (M) av én og samme klasse, som statsforvalterne. Ingenting skrives.",
        ["K4"] = "Konflikt: et fast nodebegrep har alt gruppens navn, eller to grupper har samme navn. Det gjettes ikke at det er samme klasse.",
        ["K5"] = "Finnes: klassen er skrevet av en tidligere kjøring (samme gruppe, samme lenke). Bare manglende medlemmer skrives.",
        ["D1"] = "Enhet i etat: enheten (grunnenhet 21) har en etat eller et annet ledd enn en gruppe som nærmeste overordnede, enheten er en aktør hos oss "
            + "(a), og den overordnede er en annen aktør hos oss. Koblingen og G del_av den overordnede skrives (docs/33 §4.3: enhet_i).",
        ["D3"] = "Enhet i etat, ikke skrevet: den overordnede enheten er ikke én aktør hos oss (ikke koblet).",
        ["D4"] = "Enhet i etat, ikke skrevet: enheten og den overordnede er samme aktør hos oss.",
        ["D2"] = "Enhet i etat (prosjekteierens avgjørelse 2026-12-11): prosjekteieren har bedt om enheten som oppføring (OrganisatoriskeEnheter: "
            + "Hovedredningssentralen Nord-Norge og Sør-Norge), og Enhetsregisteret har den bare som underenheter av den overordnedes aktør. Den blir en "
            + "organisatorisk enhet uten orgnr, koblet til enheten, med G del_av den overordnede og ingen R.",
        ["D5"] = "Enhet i etat (prosjekteierens avgjørelse 2026-12-11): Enhetsregisteret knytter enheten til den overordnedes aktør, og en gjeldende lov "
            + "eller forskrift navngir den. Den blir egen aktør (med orgnr når Enhetsregisteret har én hovedenhet for den, ellers uten), koblet til "
            + "enheten, med G del_av den overordnede. Ingen R: den nærmeste overordnede i Forvaltningsdatabasen er ikke et departement.",
        ["D6"] = "Enhet i etat (prosjekteierens avgjørelse 2026-12-11): Enhetsregisteret har enheten bare som underenheter av den overordnedes aktør, "
            + "og korpuset navngir den ikke. Den blir ingen oppføring. Organiseringen holdes som en kobling fra den overordnede aktøren til enheten.",
        ["K6"] = "Delvis i en eksisterende klasse: noen, men ikke alle, aktørene for medlemmene er alt medlem av en klasse. Det gjettes ikke om gruppen er "
            + "den klassen. Ingenting skrives.",
    };

    /// <summary>Gruppene med medlemmer. <paramref name="grunndata"/> har nærmeste overordnede for enhetene i etat eller gruppe og for gruppene.</summary>
    public static IReadOnlyList<FdbGruppe> Grupper(IReadOnlyList<FdbTabellrad> rader, IReadOnlyDictionary<int, FdbGrunndata> grunndata)
    {
        var medlemmer = rader.Where(r => r.Grunnenhet == EnhetIGruppe && FdbStatligeRegler.Forvaltningsorgan.Contains(r.Tilknytningsform ?? 0)
                && grunndata.TryGetValue(r.Id, out var g) && g.OverordnetId is not null)
            .ToLookup(r => grunndata[r.Id].OverordnetId!.Value);
        return rader.Where(r => r.Grunnenhet == Gruppe)
            .Select(r =>
            {
                var tf = r.Tilknytningsform ?? 0;
                var m = medlemmer[r.Id].OrderBy(x => x.Navn, StringComparer.Ordinal).ToList();
                var regel = !FdbStatligeRegler.Forvaltningsorgan.Contains(tf) ? "GP" : m.Count == 0 ? "GX1" : "G1";
                return grunndata.TryGetValue(r.Id, out var g) ? new FdbGruppe(r, g.Overordnet, m, regel, g.OverordnetId) : new FdbGruppe(r, null, m, regel);
            })
            .OrderBy(g => g.Rad.Navn, StringComparer.Create(new System.Globalization.CultureInfo("nb-NO"), false)).ToList();
    }

    /// <summary>Medlemmet som en virksomhet for avstemmingen (uten hovedkontor).</summary>
    public static FdbVirksomhet SomVirksomhet(FdbTabellrad r) =>
        new(r.Id, r.Navn, r.Kortnavn, "enhet i gruppe", r.Tilknytningsform, r.DepartementId, r.Departement, r.Orgnr, []);

    /// <summary>
    /// K1–K6 for én gruppe. <paramref name="egenKlasse"/> = en tidligere kjøring har skrevet klassen for gruppen. <paramref name="klasser"/> er de
    /// gjeldende klassene aktørene for a-medlemmene alt er medlem av (M, ikke avvist), med hvor mange av de <paramref name="aktorer"/> aktørene som
    /// er med. <paramref name="termTatt"/> = et annet fast nodebegrep, eller en annen gruppe i kjøringen, har navnet.
    /// </summary>
    public static (string Regel, string Grunn) Klasseregel(int egneMedlemmer, int aktorer, bool egenKlasse,
        IReadOnlyList<(string Term, int Antall)> klasser, bool termTatt)
    {
        if (egenKlasse) return ("K5", "klassen finnes fra en tidligere kjøring");
        var alle = klasser.Where(k => aktorer > 0 && k.Antall == aktorer).ToList();
        if (alle.Count == 1) return ("K3", $"alle {aktorer} aktørene er alt medlem av klassen «{alle[0].Term}»");
        if (klasser.Count > 0)
            return ("K6", "noen av aktørene er alt medlem av en klasse: " + string.Join(", ", klasser.Select(k => $"«{k.Term}» ({k.Antall} av {aktorer})")));
        if (egneMedlemmer < MinsteAntallMedlemmer) return ("K2", $"{egneMedlemmer} medlem(mer) er egne aktører");
        if (termTatt) return ("K4", "navnet er tatt av et annet fast nodebegrep eller en annen gruppe");
        return ("K1", $"{egneMedlemmer} medlemmer er egne aktører");
    }
}

public sealed record FdbGruppemedlemRapport(int FdbId, string Navn, IReadOnlyList<string> Orgnr, string Utfall, string Regel, Guid? AktorId, string? Aktor,
    string Grunn, string Lenke);

public sealed record FdbGrupperapport(int FdbId, string Navn, string? Overordnet, string? Departement, int? Tilknytningsform, string Gruppeuttak,
    string Klasseregel, string Grunn, Guid? KlasseId, string Lenke, int Medlemmer, int EgneAktorer, IReadOnlyList<FdbGruppemedlemRapport> Medlemsliste);

public sealed record FdbGruppeUtelatt(int FdbId, string Navn, string Regel, int? Tilknytningsform, string? Overordnet);

/// <summary>En enhet i etat (grunnenhet 21 under et annet ledd enn en gruppe) som er en aktør hos oss: D1, D3 eller D4.</summary>
public sealed record FdbEnhetIEtat(int FdbId, string Navn, int? OverordnetFdbId, string? Overordnet, string Regel, Guid AktorId, string Aktor,
    Guid? OverordnetAktorId, string? OverordnetAktor, string Grunn, string Lenke);

public sealed record FdbGrupperRapport(bool Skrevet, string Dato, string Kilde, string Sitering, string Forbehold,
    IReadOnlyDictionary<string, string> Regler, IReadOnlyDictionary<string, int> Tall, IReadOnlyList<FdbGrupperapport> Grupper,
    IReadOnlyList<FdbGruppeUtelatt> Utelatt, IReadOnlyList<string> Skrivinger, IReadOnlyList<string> IkkeGjort,
    IReadOnlyList<FdbEnhetIEtat>? EnheterIEtat = null);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 2] Enheter i gruppe som klasse med medlemmer. For hver gruppe i uttaket
/// (<see cref="FdbGrupperRegler"/>) avstemmes medlemmene mot katalogen (<see cref="FdbIdentitet"/>), og gruppen får en av K1–K5. For K1 skrives, alt
/// <c>maskinelt_foreslatt</c> med <c>oppdagelses_kilde = monster:fdb-grupper</c>:
/// <list type="bullet">
/// <item>klassen (fast nodebegrep, kategori <c>klasse</c>) med gruppens navn som term, uten hjemmel og uten medlemsregel, eksternt dokumentert med
/// Sikts sitering og lenken til gruppen. Vedtaket som oppretter gruppen, er ikke søkt;</item>
/// <item>nye aktører for b-medlemmene (registernavnet rått, en navneform; ingen R-kant: gruppen er ikke en aktør, og en domstol er ikke
/// administrativt underordnet Domstoladministrasjonen);</item>
/// <item>koblingen fra aktøren til medlemmets enhet (<see cref="VirksomhetEksternReferanseEntitet"/>);</item>
/// <item>M <c>medlem_av</c> fra aktøren til klassen, eksternt dokumentert (register, sekundær).</item>
/// </list>
/// Statsforvalterne skrives ikke på nytt (K3). Databasen er aldri hjemmel (CLAUDE.md §24). Tørrkjøring er standard; idempotent.
/// </summary>
public sealed class ForvaltningsdatabaseGrupperTjeneste(RegelIdeDbContext db, ForvaltningsdatabaseKlient fdb, BrregKlient brreg,
    StrukturkantTjeneste strukturkanter)
{
    public const string OppdagelsesKilde = "monster:fdb-grupper";

    /// <summary>[Prosjekteierens avgjørelse 2026-12-11] Enhetene under et hovedkontor som prosjekteieren har bedt om som oppføringer (D2):
    /// Hovedredningssentralen Nord-Norge (13674) og Sør-Norge (13675). En enhet som korpuset navngir, blir egen aktør etter regelen D5.</summary>
    public static readonly IReadOnlySet<int> OrganisatoriskeEnheter = new HashSet<int> { 13674, 13675 };

    private readonly IReadOnlySet<int> _organisatoriskeEnheter = OrganisatoriskeEnheter;

    internal ForvaltningsdatabaseGrupperTjeneste(RegelIdeDbContext db, ForvaltningsdatabaseKlient fdb, BrregKlient brreg, StrukturkantTjeneste strukturkanter,
        IReadOnlySet<int> organisatoriskeEnheter) : this(db, fdb, brreg, strukturkanter) => _organisatoriskeEnheter = organisatoriskeEnheter;
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 2";

    public async Task<FdbGrupperRapport> KjorAsync(bool skriv, string bruker, DateOnly? dato = null, CancellationToken ct = default)
    {
        var d = dato ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var tabell = await fdb.TabellAsync(d, FdbStatligeRegler.AlleTilknytningsformer, FdbGrupperRegler.Grunnenheter, ct);
        var rader = tabell.Data;
        var sitering = tabell.Sitering;
        var grunndata = new Dictionary<int, FdbGrunndata>();
        foreach (var r in rader.Where(r => r.Grunnenhet == FdbGrupperRegler.EnhetIGruppe && FdbStatligeRegler.Forvaltningsorgan.Contains(r.Tilknytningsform ?? 0)))
        {
            if (await fdb.GrunndataAsync(r.Id, ct) is { } g) grunndata[r.Id] = g.Data;
        }
        var gruppeIder = rader.Where(r => r.Grunnenhet == FdbGrupperRegler.Gruppe).Select(r => r.Id).ToHashSet();
        foreach (var id in grunndata.Values.Select(g => g.OverordnetId).OfType<int>().Where(gruppeIder.Contains).Distinct().ToList())
        {
            if (await fdb.GrunndataAsync(id, ct) is { } g) grunndata[id] = g.Data;
        }
        var grupper = FdbGrupperRegler.Grupper(rader, grunndata);
        var med = grupper.Where(g => g.Regel == "G1").ToList();

        // Avstemmingen for alle medlemmene samlet, så C6 ser på tvers av gruppene.
        var katalog = await FdbSkriving.LesKatalogAsync(db, ct);
        var enheter = med.SelectMany(g => g.Medlemmer).DistinctBy(m => m.Id).Select(FdbGrupperRegler.SomVirksomhet).ToList();
        var forste = FdbStatligeRegler.Avstem(enheter, rader, katalog);
        var oppslag = new Dictionary<int, FdbRegisteroppslag>();
        foreach (var a in forste.Where(FdbIdentitet.TrengerOppslag)) oppslag[a.Enhet.Id] = await FdbIdentitet.SlaOppAsync(brreg, a.Enhet.AlleOrgnr, ct);
        var avstemt = FdbIdentitet.Fullfor(forste, katalog, oppslag, utenOrgnrTillatt: false).ToDictionary(a => a.Enhet.Id);

        var skrivinger = new List<string>();
        var ikkeGjort = new List<string>();
        var rapport = new List<FdbGrupperapport>();
        var termerIKjoringen = med.GroupBy(g => g.Rad.Navn.Trim()).Where(x => x.Count() > 1).Select(x => x.Key).ToHashSet();

        await using var tx = skriv ? await db.Database.BeginTransactionAsync(ct) : null;
        foreach (var g in med)
        {
            var lenke = ForvaltningsdatabaseKlient.Lenke(g.Rad.Id);
            var term = g.Rad.Navn.Trim();
            var medlemmer = g.Medlemmer.Select(m => avstemt[m.Id]).ToList();
            var egne = medlemmer.Where(m => m.Utfall is "a" or "b").ToList();
            var egenKlasse = await db.Begreper.FirstOrDefaultAsync(b => b.Begrepskategori == Nodetyper.Klasse && b.Entitetsstatus == "gjeldende"
                && b.OppdagelsesKilde == OppdagelsesKilde && b.KildeUtenforKorpusLenker != null && b.KildeUtenforKorpusLenker.Contains(lenke), ct);
            var aktorer = egne.Where(m => m.AktorId is not null).Select(m => m.AktorId!.Value).ToList();
            var medlemskap = egenKlasse is not null ? [] : await strukturkanter.GjeldendeInklAvviste
                .Where(k => k.Kategori == Strukturkanter.Medlemskap && k.Status != Strukturkanter.Avvist && k.FraVirksomhetId != null
                    && aktorer.Contains(k.FraVirksomhetId.Value) && k.TilBegrepId != null)
                .Join(db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Klasse && b.Entitetsstatus == "gjeldende"), k => k.TilBegrepId, b => b.Id,
                    (k, b) => new { b.Id, b.Term, Aktor = k.FraVirksomhetId!.Value })
                .Distinct().ToListAsync(ct);
            var eksisterende = medlemskap.GroupBy(x => (x.Id, x.Term)).Select(x => (x.Key.Id, x.Key.Term, Antall: x.Select(y => y.Aktor).Distinct().Count()))
                .OrderBy(x => x.Term).ToList();
            var termTatt = termerIKjoringen.Contains(term) || await db.Begreper.AnyAsync(b => b.Entitetsstatus == "gjeldende" && b.LovkildeId == null
                && b.Omradetype == null && b.Term.ToLower() == term.ToLower() && Nodetyper.MedGruppefunksjon.Contains(b.Begrepskategori!), ct);
            var (regel, grunn) = FdbGrupperRegler.Klasseregel(egne.Count, aktorer.Distinct().Count(), egenKlasse is not null,
                eksisterende.Select(e => (e.Term, e.Antall)).ToList(), termTatt);

            Guid? klasseId = egenKlasse?.Id ?? (regel == "K3" ? eksisterende.Single(e => e.Antall == aktorer.Distinct().Count()).Id : null);
            if (regel is "K1" or "K5")
            {
                // [Prosjekteierens føring 2026-12-10] Gruppens nærmeste overordnede i Forvaltningsdatabasen blir R administrativt_underordnet for hvert medlem.
                var overordnet = await FdbSkriving.OverordnetAktorAsync(db, g.OverordnetId, g.Rad.DepartementId, g.Rad.Departement, ct);
                if (overordnet is null)
                    ikkeGjort.Add($"{g.Rad.Navn}: den overordnede ({g.Overordnet ?? "?"}) er ikke én aktør hos oss, så R administrativt_underordnet skrives ikke");
                if (regel == "K1")
                {
                    skrivinger.Add($"klasse «{term}» (FDB {g.Rad.Id})");
                    if (skriv) klasseId = await OpprettKlasseAsync(g, term, lenke, sitering, bruker, ct);
                }
                foreach (var m in egne)
                {
                    var rad = g.Medlemmer.Single(x => x.Id == m.Enhet.Id);
                    await SkrivMedlemAsync(g, rad, m, klasseId, term, overordnet, sitering, skriv, bruker, skrivinger, ikkeGjort, ct);
                }
            }
            rapport.Add(new FdbGrupperapport(g.Rad.Id, g.Rad.Navn, g.Overordnet, g.Rad.Departement, g.Rad.Tilknytningsform,
                g.Rad.Grunnenhet ?? "", regel, grunn, klasseId, lenke, medlemmer.Count, egne.Count,
                medlemmer.Select(m => new FdbGruppemedlemRapport(m.Enhet.Id, m.Enhet.Navn, m.Enhet.AlleOrgnr, m.Utfall, m.Regel, m.AktorId, m.Aktor, m.Grunn,
                    ForvaltningsdatabaseKlient.Lenke(m.Enhet.Id))).ToList()));
        }
        var iEtat = await EnheterIEtatAsync(rader, grunndata, gruppeIder, katalog, sitering, skriv, bruker, skrivinger, ikkeGjort, ct);
        if (skriv) await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);

        var alleMedlemmer = rapport.SelectMany(r => r.Medlemsliste).ToList();
        var tall = new Dictionary<string, int>
        {
            ["rader i uttaket"] = rader.Count,
            ["grupper"] = grupper.Count,
            ["grupper med (G1)"] = med.Count,
            ["medlemmer i gruppene med"] = alleMedlemmer.Count,
            ["medlemmer a"] = alleMedlemmer.Count(m => m.Utfall == "a"),
            ["medlemmer b"] = alleMedlemmer.Count(m => m.Utfall == "b"),
            ["medlemmer c"] = alleMedlemmer.Count(m => m.Utfall == "c"),
        };
        foreach (var k in new[] { "K1", "K2", "K3", "K4", "K5", "K6" }) tall["grupper " + k] = rapport.Count(r => r.Klasseregel == k);
        foreach (var k in new[] { "GX1", "GP" }) tall["utelatt " + k] = grupper.Count(g => g.Regel == k);
        foreach (var k in new[] { "D1", "D2", "D3", "D4", "D5", "D6" }) tall["enheter i etat " + k] = iEtat.Count(x => x.Regel == k);
        var regler = FdbGrupperRegler.Regeltekster.Concat(FdbStatligeRegler.Regeltekster.Where(r => r.Key[0] is 'A' or 'B' or 'C'))
            .Concat(FdbIdentitet.Regeltekster.Where(r => r.Key != "B2")).ToDictionary(x => x.Key, x => x.Value);
        return new FdbGrupperRapport(skriv, d.ToString("yyyy-MM-dd"),
            $"Forvaltningsdatabasen (Sikt), åpne oppslag: uttaket bak siden «Lag tabell» ({ForvaltningsdatabaseKlient.Nettsted}tabell, /api/v1/tabell, "
            + "grunnenhet 20b, 20c og 21) og /api/v1/enheter/{id} for nærmeste overordnede. Enhetsregisteret for orgnr til medlemmene.",
            sitering, ForvaltningsdatabaseKlient.Forbehold, regler, tall,
            rapport.OrderBy(r => r.Klasseregel).ThenBy(r => r.Navn).ToList(),
            grupper.Where(g => g.Regel != "G1").Select(g => new FdbGruppeUtelatt(g.Rad.Id, g.Rad.Navn, g.Regel, g.Rad.Tilknytningsform, g.Overordnet)).ToList(),
            skrivinger, ikkeGjort, iEtat.OrderBy(x => x.Regel).ThenBy(x => x.Navn).ToList());
    }

    /// <summary>
    /// [Prosjekteierens føring 2026-12-10] Enheter i etat: en enhet med grunnenhet 21 som har en etat (eller et annet ledd enn en gruppe) som
    /// nærmeste overordnede, for eksempel Forsvarets høgskole i Forsvarets militære organisasjon. Er enheten en aktør hos oss (A1, A2, A3), og er den
    /// overordnede en annen aktør (koblet), skrives koblingen og G del_av den overordnede (D1). Det opprettes ingen nye aktører her: de fleste slike
    /// enheter er kontorer og avdelinger. C6 gjelder bare mellom disse enhetene, så gruppene ikke endres.
    /// </summary>
    private async Task<List<FdbEnhetIEtat>> EnheterIEtatAsync(IReadOnlyList<FdbTabellrad> rader, IReadOnlyDictionary<int, FdbGrunndata> grunndata,
        IReadOnlySet<int> gruppeIder, IReadOnlyList<FdbKatalogaktor> katalog, string sitering, bool skriv, string bruker, List<string> skrivinger,
        List<string> ikkeGjort, CancellationToken ct)
    {
        var enheter = rader.Where(r => r.Grunnenhet == FdbGrupperRegler.EnhetIGruppe && grunndata.TryGetValue(r.Id, out var g)
                && g.OverordnetId is { } o && !gruppeIder.Contains(o))
            .ToList();
        var forste = FdbStatligeRegler.Avstem(enheter.Select(FdbGrupperRegler.SomVirksomhet).ToList(), rader, katalog);
        var oppslag = new Dictionary<int, FdbRegisteroppslag>();
        // Navnetreffene (A3) og enhetene uten treff (D2) slås opp i Enhetsregisteret, med alle orgnr enheten har i Forvaltningsdatabasen.
        foreach (var a in forste.Where(a => a.Regel is "C3" or "C4" or "B1"))
        {
            var orgnr = a.Enhet.AlleOrgnr.Concat(grunndata[a.Enhet.Id].Organisasjonsnumre.Select(o => o.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                .Distinct().ToList();
            oppslag[a.Enhet.Id] = await FdbIdentitet.SlaOppAsync(brreg, orgnr, ct);
        }
        var ut = new List<FdbEnhetIEtat>();
        foreach (var a in FdbIdentitet.Fullfor(forste, katalog, oppslag, utenOrgnrTillatt: false))
        {
            var rad = enheter.Single(r => r.Id == a.Enhet.Id);
            var g = grunndata[rad.Id];
            var lenke = ForvaltningsdatabaseKlient.Lenke(rad.Id);
            // [Prosjekteierens avgjørelse 2026-12-11] Enheten er ingen aktør hos oss (eller registeret fører den til den overordnede selv, A3), og alle
            // dens orgnr er underenheter av den overordnedes aktør i Enhetsregisteret: en organisatorisk enhet med G del_av den overordnede (D2).
            if (a.Utfall != "a" || a.Regel == "A3")
            {
                if (await UnderenhetAsync(a, rad, g, oppslag, sitering, skriv, bruker, skrivinger, ikkeGjort, ct) is { } d2)
                {
                    ut.Add(d2);
                    continue;
                }
                if (a.Utfall != "a") continue;
            }
            var over = await FdbSkriving.OverordnetAktorAsync(db, g.OverordnetId, rad.DepartementId, rad.Departement, ct);
            if (over is null)
            {
                ut.Add(new(rad.Id, rad.Navn, g.OverordnetId, g.Overordnet, "D3", a.AktorId!.Value, a.Aktor!, null, null,
                    $"{a.Regel}: {a.Grunn}; den overordnede ({g.Overordnet ?? "?"}) er ikke én aktør hos oss", lenke));
                continue;
            }
            if (over.Value.Id == a.AktorId)
            {
                ut.Add(new(rad.Id, rad.Navn, g.OverordnetId, g.Overordnet, "D4", a.AktorId!.Value, a.Aktor!, over.Value.Id, over.Value.Navn,
                    $"{a.Regel}: {a.Grunn}", lenke));
                continue;
            }
            ut.Add(new(rad.Id, rad.Navn, g.OverordnetId, g.Overordnet, "D1", a.AktorId!.Value, a.Aktor!, over.Value.Id, over.Value.Navn, $"{a.Regel}: {a.Grunn}", lenke));
            await FdbSkriving.KoblAsync(db, a.AktorId!.Value, [new FdbSkriving.Enhetsledd(rad.Id, rad.Navn, "enhet i etat", rad.Tilknytningsform)], rad.Departement,
                a.Regel switch { "A2" => "navn", _ => "orgnr" }, sitering, OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct);
            await FdbSkriving.KantAsync(db, strukturkanter, Strukturkanter.Organtilhorighet, "del_av", a.AktorId, a.Aktor!, over.Value.Id, over.Value.Navn,
                $"Forvaltningsdatabasen: enhet {rad.Id} «{rad.Navn}» (grunnenhet 21, tilknytningsform {rad.Tilknytningsform}) er en enhet i {g.Overordnet ?? "?"} "
                    + $"({g.OverordnetId}). {sitering}", rad.Id,
                $"Maskinelt forslag ({Avgjorelse}; organiseringen i Forvaltningsdatabasen, prosjekteierens føring 2026-12-10): enheten inngår i "
                    + $"{g.Overordnet ?? "den overordnede"} (docs/33 §4.3: enhet_i er G del_av). Det er ikke hjemmel.",
                OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct, kommentar: FdbSkriving.DomstolsmerknadFor(rad.Id, g.OverordnetId));
        }
        return ut;
    }

    /// <summary>
    /// [Prosjekteierens avgjørelse 2026-12-11] En enhet (21) i et hovedkontor eller en etat som ikke er en aktør hos oss, og som Enhetsregisteret knytter
    /// til den overordnedes aktør: alle orgnr er underenheter av aktøren, og en eventuell aktiv hovedenhet har ingen aktør. Null når regelen ikke gjelder.
    /// <list type="bullet">
    /// <item><b>D5</b>: en gjeldende lov eller forskrift har enhetens navn i Forvaltningsdatabasen. Den blir egen aktør, med orgnr når Enhetsregisteret
    /// har én aktiv hovedenhet for den, ellers uten (koblingen og navneformen sier hvilken underenhet), og G <c>del_av</c> den overordnede. Ingen R.</item>
    /// <item><b>D2</b>: prosjekteieren har bedt om enheten (<see cref="OrganisatoriskeEnheter"/>). Organisatorisk enhet uten orgnr med G <c>del_av</c>.</item>
    /// <item><b>D6</b>: ellers. Ingen oppføring: den overordnede aktøren kobles til enheten, så organiseringen i Forvaltningsdatabasen står som lenke
    /// på den (en avdeling i Bufdir er koblet til Bufdir).</item>
    /// </list>
    /// </summary>
    private async Task<FdbEnhetIEtat?> UnderenhetAsync(FdbAvstemming a, FdbTabellrad rad, FdbGrunndata g, IReadOnlyDictionary<int, FdbRegisteroppslag> oppslag,
        string sitering, bool skriv, string bruker, List<string> skrivinger, List<string> ikkeGjort, CancellationToken ct)
    {
        if (!oppslag.TryGetValue(rad.Id, out var o) || o.Feil is not null || o.Underenheter.Count == 0 || o.AktiveHovedenheter.Count > 1) return null;
        var over = await FdbSkriving.OverordnetAktorAsync(db, g.OverordnetId, rad.DepartementId, rad.Departement, ct);
        if (over is null) return null;
        var overOrgnr = await db.Virksomheter.Where(v => v.Id == over.Value.Id).Select(v => v.Organisasjonsnummer).FirstOrDefaultAsync(ct);
        if (overOrgnr is null || !o.Underenheter.All(u => u.Hovedenhet == overOrgnr)) return null;
        var hovedenhet = o.AktiveHovedenheter.SingleOrDefault();
        if (hovedenhet is not null && await db.Virksomheter.AnyAsync(v => v.Organisasjonsnummer == hovedenhet.Organisasjonsnummer, ct)) return null;
        var lenke = ForvaltningsdatabaseKlient.Lenke(rad.Id);
        var under = string.Join(", ", o.Underenheter.Select(u => $"{u.Orgnr} {u.Navn}"));
        var navn = rad.Navn.Trim();
        var ledd = new FdbSkriving.Enhetsledd(rad.Id, rad.Navn, "enhet i etat", rad.Tilknytningsform);
        var iLov = await db.RettskildeNoder.Where(n => n.Entitetsstatus == "gjeldende" && n.Tekst != null && n.Tekst.Contains(navn))
            .Join(db.Rettskilder.Where(r => r.Entitetsstatus == "gjeldende" && (r.Kildetype == "Lov" || r.Kildetype == "Forskrift")),
                n => n.RettskildeId, r => r.Id, (n, r) => r.Tittel + " (" + n.Eid + ")").FirstOrDefaultAsync(ct);
        var fdbTekst = $"Forvaltningsdatabasen: enhet {rad.Id} «{navn}» (grunnenhet 21, tilknytningsform {rad.Tilknytningsform}) er en enhet i "
            + $"{g.Overordnet ?? "?"} ({g.OverordnetId}). Enhetsregisteret har den som underenhet av {overOrgnr} {over.Value.Navn}: {under}. {sitering}";
        var merknad = FdbSkriving.DomstolsmerknadFor(rad.Id, g.OverordnetId);

        if (iLov is null && !_organisatoriskeEnheter.Contains(rad.Id))
        {
            // D6: ingen oppføring, men den overordnede aktøren kobles til enheten.
            await FdbSkriving.KoblAsync(db, over.Value.Id, [ledd], rad.Departement, "orgnr", sitering, OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct);
            return new(rad.Id, rad.Navn, g.OverordnetId, g.Overordnet, "D6", over.Value.Id, over.Value.Navn, over.Value.Id, over.Value.Navn,
                $"{a.Regel}: alle orgnr er underenheter av {overOrgnr} {over.Value.Navn} ({under}), og korpuset navngir den ikke; koblet til {over.Value.Navn}", lenke);
        }

        var regel = iLov is not null ? "D5" : "D2";
        Guid? id = null;
        if (regel == "D5" && hovedenhet is not null)
        {
            skrivinger.Add($"ny aktør: {hovedenhet.Organisasjonsnummer} (FDB {rad.Id} {navn}, navngitt i {iLov})");
        }
        else skrivinger.Add($"{(regel == "D5" ? "ny aktør" : "ny organisatorisk enhet")} uten orgnr: «{navn}» (FDB {rad.Id}, underenhet av {over.Value.Navn}"
            + (iLov is null ? ")" : $", navngitt i {iLov})"));
        skrivinger.Add(await FdbSkriving.NavneformTekstAsync(db, navn, ct));
        if (skriv)
        {
            BrregEnhet? e = null;
            if (regel == "D5" && hovedenhet is not null)
            {
                (e, var feil) = await brreg.HentHovedenhetMedFeilAsync(hovedenhet.Organisasjonsnummer, ct);
                if (e is null) { ikkeGjort.Add($"{navn}: Enhetsregisteret svarte ikke ({feil})"); return null; }
            }
            var enhet = await FdbSkriving.OpprettAktorAsync(db, e, navn, rad.Id, fdbTekst, OppdagelsesKilde, Avgjorelse2, bruker, ct);
            if (regel == "D2") enhet.Aktortype = "organisatorisk_enhet";
            await db.SaveChangesAsync(ct);
            id = enhet.Id;
            await FdbSkriving.KoblAsync(db, enhet.Id, [ledd], rad.Departement, "ny", sitering, OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct);
        }
        await FdbSkriving.KantAsync(db, strukturkanter, Strukturkanter.Organtilhorighet, "del_av", id, navn, over.Value.Id, over.Value.Navn, fdbTekst, rad.Id,
            $"Maskinelt forslag ({Avgjorelse2}): enheten inngår i {over.Value.Navn} (docs/33 §4.3: enhet_i er G del_av). "
                + (regel == "D5" ? $"Den er egen aktør fordi {iLov} navngir den. " : "Den er en organisatorisk enhet, ikke en egen aktør. ")
                + "Ingen R: den nærmeste overordnede i Forvaltningsdatabasen er ikke et departement. Det er ikke hjemmel.",
            OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct, kommentar: merknad);
        return new(rad.Id, rad.Navn, g.OverordnetId, g.Overordnet, regel, id ?? Guid.Empty, navn, over.Value.Id, over.Value.Navn,
            $"{a.Regel}: alle orgnr er underenheter av {overOrgnr} {over.Value.Navn} ({under})" + (iLov is null ? "; prosjekteieren har bedt om den" : $"; navngitt i {iLov}"),
            lenke);
    }

    private const string Avgjorelse2 = "prosjekteierens avgjørelse 2026-12-11, docs/37 §11.14";

    private static string GruppeTekst(FdbGruppe g, string sitering) =>
        $"Forvaltningsdatabasen: gruppe {g.Rad.Id} «{g.Rad.Navn}» (grunnenhet 20, tilknytningsform {g.Rad.Tilknytningsform}), aktiv, nærmeste overordnede "
        + $"{g.Overordnet ?? "?"}, departement {g.Rad.Departement ?? "?"}, {g.Medlemmer.Count} enheter i gruppen. {sitering}";

    private async Task<Guid> OpprettKlasseAsync(FdbGruppe g, string term, string lenke, string sitering, string bruker, CancellationToken ct)
    {
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            Term = term,
            Definisjon = $"Enhetene i gruppen «{g.Rad.Navn}» i Forvaltningsdatabasen (Sikt), under {g.Overordnet ?? g.Rad.Departement ?? "?"}. Medlemmene er "
                + "enhetene i gruppen som er egne aktører hos oss.",
            Begrepskategori = Nodetyper.Klasse,
            LovkildeId = null, // fast, nasjonalt begrep (#298), som klassen «statsforvalter»
            LovreferanseEid = null,
            Medlemskapsregel = null, // medlemmene er M-kanter, som for statsforvalterne
            Kunnskapsstatus = Strukturkanter.EksterntDokumentert,
            KildeUtenforKorpusType = Strukturkanter.Register,
            KildeUtenforKorpusDokumentasjon = Strukturkanter.Sekundaer,
            KildeUtenforKorpusTekst = GruppeTekst(g, sitering),
            KildeUtenforKorpusLenker = [lenke],
            Begrunnelse = $"Maskinelt forslag ({Avgjorelse}), ikke vurdert av et menneske. Navnet er gruppens navn i Forvaltningsdatabasen, som ikke er "
                + "hjemmel (CLAUDE.md §24). Vedtaket som oppretter eller navngir gruppen, er ikke søkt.",
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = OppdagelsesKilde,
            Status = "publisert",
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        return b.Id;
    }

    private async Task SkrivMedlemAsync(FdbGruppe g, FdbTabellrad rad, FdbAvstemming m, Guid? klasseId, string term, (Guid Id, string Navn)? overordnet,
        string sitering, bool skriv, string bruker, List<string> skrivinger, List<string> ikkeGjort, CancellationToken ct)
    {
        var fdbTekst = $"Forvaltningsdatabasen: enhet {rad.Id} «{rad.Navn}» (grunnenhet 21, tilknytningsform {rad.Tilknytningsform}), aktiv, nærmeste "
            + $"overordnede er gruppen {g.Rad.Id} «{g.Rad.Navn}», departement {rad.Departement ?? "?"}, orgnr {rad.Orgnr ?? "ingen"}. {sitering}";
        var aktorId = m.AktorId;
        if (aktorId is null)
        {
            var orgnr = m.NyttOrgnr;
            if (orgnr is null || await db.Virksomheter.AnyAsync(x => x.Organisasjonsnummer == orgnr, ct))
            {
                ikkeGjort.Add($"{rad.Navn}: orgnr {orgnr ?? "?"} finnes alt eller mangler");
                return;
            }
            skrivinger.Add($"ny aktør: {orgnr} (FDB {rad.Id} {rad.Navn})");
            skrivinger.Add(await FdbSkriving.NavneformTekstAsync(db, rad.Navn, ct));
            if (skriv)
            {
                var (e, feil) = await brreg.HentHovedenhetMedFeilAsync(orgnr, ct);
                if (e is null) { ikkeGjort.Add($"{rad.Navn}: Enhetsregisteret svarte ikke ({feil})"); return; }
                aktorId = (await FdbSkriving.OpprettAktorAsync(db, e, rad.Navn, rad.Id, fdbTekst, OppdagelsesKilde, Avgjorelse, bruker, ct)).Id;
            }
        }
        var visning = m.Aktor ?? rad.Navn;
        // [Prosjekteierens avgjørelse 2026-12-11] En gruppe under Domstolsetaten (lagmannsrettene): kantene får merknaden om domstolenes uavhengighet.
        var merknad = FdbSkriving.DomstolsmerknadFor(rad.Id, g.Rad.Id, g.OverordnetId);
        if (overordnet is { } o)
        {
            await FdbSkriving.KantAsync(db, strukturkanter, Strukturkanter.Relasjon, "administrativt_underordnet", aktorId, visning, o.Id, o.Navn,
                $"Forvaltningsdatabasen: enhet {rad.Id} «{rad.Navn}» er i gruppen {g.Rad.Id} «{g.Rad.Navn}», og gruppens nærmeste overordnede er "
                    + $"{g.Overordnet ?? "?"}. {sitering}", rad.Id,
                $"Maskinelt forslag ({Avgjorelse}; organiseringen i Forvaltningsdatabasen, prosjekteierens føring 2026-12-10). Det er ikke hjemmel.",
                OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct, ettOverordnet: true, kommentar: merknad);
        }
        if (aktorId is { } aid)
        {
            await FdbSkriving.KoblAsync(db, aid, [new FdbSkriving.Enhetsledd(rad.Id, rad.Navn, "enhet i gruppe", rad.Tilknytningsform)], rad.Departement,
                m.Regel == "A2" ? "navn" : m.Utfall == "b" ? "ny" : "orgnr", sitering, OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct);
            if (klasseId is { } kid && await strukturkanter.GjeldendeInklAvviste.AnyAsync(k => k.Kategori == Strukturkanter.Medlemskap
                    && k.FraVirksomhetId == aid && k.TilBegrepId == kid, ct))
            {
                return;
            }
        }
        skrivinger.Add($"M medlem_av: {visning} → «{term}»" + (merknad is null ? "" : " (med merknad)"));
        if (!skriv || aktorId is null || klasseId is null) return;
        await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Medlemskap, Strukturkanter.MedlemAv, Kantnode.Virksomhet(aktorId.Value),
            Kantnode.Begrep(klasseId.Value), KildeUtenforKorpusTekst: fdbTekst, KildeUtenforKorpusLenke: ForvaltningsdatabaseKlient.Lenke(rad.Id),
            Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde, KildeUtenforKorpusType: Strukturkanter.Register,
            KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer, Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
            Begrunnelse: $"Maskinelt forslag ({Avgjorelse}). Forvaltningsdatabasen har enheten i gruppen «{g.Rad.Navn}» ({m.Regel}: {m.Grunn}). Det er ikke "
                + "hjemmel; vedtaket som gjør enheten til en av dem, er ikke søkt.", Kommentar: merknad), bruker, ct);
    }
}

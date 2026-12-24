using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

// [Ny, oppdraget 2026-12-17 «komplett aktørliste med alle lovkoblinger»] Hele aktørlista med lovkoblingene til hver aktør, for eksporten til den
// statiske nettsiden (nettside/aktorer/, docs/37 §13). Prosjekteieren vil se hva hver aktør er ansvarlig for etter loven, særlig for en kommune:
// egne kanter (aktøren er avsender eller motpart) og kantene aktøren arver gjennom en klasse eller rolle («via klassen kommune»). Bare kanter med
// hjemmel i korpus. Avviste og foreldede kanter er ute (spørringsfilteret), og kanter som ikke gjelder lenger (gyldighet eller opphevet hjemmel), er
// ute (FiltrerGjeldendeAsync). Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24): et medlemskap som bare bygger på den, vises som premiss med
// kilden utenfor korpus, aldri som en lovkobling. Ingenting lagres, og ingen personnavn (opprettet av, endret av) er med.
//
// [ENDRET, oppdraget 2026-12-18 «aktørlista, fire krav», docs/37 §14] Fire tillegg:
// 1. Tilhørighet: veien følger også aktørens ansvarsområder og områdesammensetningen oppover (kommune → territoriet → fylket), i tillegg til
//    medlemskap gjennom grupper (kommune → språkutviklingskommuner → forvaltningsområdet). Hvert ledd vises. Grupper uten egne kanter får
//    definisjonen og omtalene i lovteksten (Gruppeomtaler), og områdene får aktørene med ansvar for området.
// 2. Eierskap: rettskildene aktøren forvalter (AktorEierskap), som egen seksjon.
// 3. Arv fra nedlagte aktører: ansvaret følger etterfølgerkjeden (Etterfolgerkjeder) til aktøren som lever, merket med hvem det er arvet fra.
// 4. Bundne kanter: en generisk betegnelse («departementet») bundet til en bestemt aktør i rettskilden (BundneKanter).
//
// [ENDRET, byggesaken 2026-12-23 «departementet» på kantene, docs/37 §16] Kantene der lasteren alt har gjort «departementet» om til departementet
// (BundneKanter.DirekteAsync), står blant de bundne og ikke blant de egne: de egne er kantene der aktøren er nevnt med navn.

/// <summary>Merket for én kobling: samme felter som <see cref="LeddMerke"/>, men regelen som id. Regelen står én gang i <see cref="AktorLovkoblinger.Regler"/>.</summary>
public sealed record LovkoblingMerke(string? Godkjenning, bool Kvalitetssikret, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Kilde, bool Maskinelt, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? RegelId)
{
    public static LovkoblingMerke Fra(LeddMerke m) => new(m.Godkjenning, m.Kvalitetssikret, m.Kilde, m.Maskinelt, m.Regel?.Id);
}

/// <summary>En node i en kobling: aktør (visningsnavnet) eller begrep (klasse, rolle, område).</summary>
public sealed record LovkoblingNode(string Type, Guid Id, string Navn, string? Nodetype)
{
    /// <summary>[Ny, krav 1] Områdetypen (kommune, fylke, rike …) for et område.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Omradetype { get; init; }

    public static LovkoblingNode Fra(KantnodeVisning n) => new(n.Type, n.Id, n.Navn, n.Nodetype) { Omradetype = n.Omradetype };
}

/// <summary>Rettskilden en kobling har hjemmel i. Står én gang per fil.</summary>
public sealed record LovkoblingRettskilde(string Tittel, string? Kortnavn, string Kildetype, string? Eli);

/// <summary>[Ny, krav 4] Kanten gjelder aktøren fordi en generisk betegnelse i rettskilden er bundet til den: «som «departementet» i X».
/// <see cref="Kilde"/>: <c>binding</c> eller <c>regel</c>; <see cref="Rute"/>: standardregelens rute.
/// [ENDRET, byggesaken 2026-12-23] Også <c>funn</c>: aktøren er part i kanten, men «departementet» kan ikke bindes entydig i rettskilden, og
/// <see cref="Funn"/> er tittelen på funnet. <see cref="Direkte"/>: aktøren er selv part i kanten (ikke gjennom rollen «departementet»).</summary>
public sealed record LovkoblingSom(string Term, string Kilde, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? BindingStatus,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Rute)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Direkte { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Funn { get; init; }
}

/// <summary>
/// Én lovkobling: en strukturkant med hjemmel i korpus. <see cref="Retning"/> sier hvordan den gjelder aktøren eller klassen i fila: <c>fra</c> (aktøren
/// er avsender), <c>til</c> (aktøren er motpart), <c>har</c> (fra klassen) eller <c>overfor</c> (til klassen). <see cref="Sitat"/> er kommentaren på
/// kanten (for maskinelle kanter sitatet fra leddet). Tomme felter skrives ikke (filstørrelsen på nettsiden).
/// </summary>
public sealed record Lovkobling(Guid Id, string Retning, string Kategori, string Typekode, string Visningstekst, LovkoblingNode Fra,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LovkoblingNode? Til, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Objekt, string Polaritet, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Modalitet,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Avgrensning, Guid RettskildeId, string Eid, [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Kunnskapsstatus,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Sitat, LovkoblingMerke Merke)
{
    /// <summary>[Ny, krav 4] Satt når kanten står her fordi en generisk betegnelse er bundet til aktøren.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LovkoblingSom? Som { get; init; }

    /// <summary>[Ny, krav 3] Den nedlagte aktøren kanten er arvet fra (se <see cref="AktorLovkoblingFil.Forgjengere"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ArvetFra { get; init; }

    /// <summary>[Ny, krav 3] Hvordan arven er avgjort: <c>eneste_etterfolger</c> eller <c>forvaltningsansvar</c> (se <see cref="Etterfolgerkjeder.Rut"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Fordeling { get; init; }
}

/// <summary>Et premiss for et medlemskap eller rolleinnehav (M, I, eller territoriekanten for et utledet medlemskap). Kan ha kilde utenfor korpus.
/// [ENDRET, krav 1] Også ansvarsområde (A) og områdesammensetning (O) i veien til et område, og aktørene med ansvar for et område.</summary>
public sealed record LovkoblingPremiss(Guid Id, string Kategori, string Typekode, string Visningstekst, Guid? RettskildeId, string? Eid,
    string? KildeUtenforKorpusType, string? KildeUtenforKorpusTekst, string? Kunnskapsstatus, LovkoblingMerke Merke)
{
    /// <summary>[Ny, krav 1] Aktøren kanten går fra (for aktørene med ansvar for et område).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? FraAktor { get; init; }
}

/// <summary>Aktøren selv, uten koblinger.</summary>
public sealed record LovkoblingAktor(Guid Id, string Navn, string Registernavn, string? Organisasjonsnummer, string? Forvaltningsniva, string? Aktortype,
    string? Livsstatus, DateOnly? GyldigTil, Guid? ErstattetAvId, LovkoblingMerke Merke);

/// <summary>En klasse eller rolle aktøren er medlem av eller har: veien dit (nodene i rekkefølge), premissene, svaret etter svakeste premiss, og hvor
/// mange lovkoblinger klassen har (de står i klassens egen fil).</summary>
public sealed record LovkoblingKlassevei(Guid Id, string Term, string? Nodetype, IReadOnlyList<LovkoblingNode> Vei, IReadOnlyList<Guid> Premisser,
    string Kunnskapsstatus, bool Forslag, int Koblinger)
{
    /// <summary>[Ny, krav 1] Aktøren arver kantene på noden (klasse, rolle eller gruppe nådd gjennom medlemskap). False for et område aktøren hører
    /// til gjennom ansvarsområde og områdesammensetning: da vises veien og aktørene med ansvar for området, ikke arv.</summary>
    public bool Arver { get; init; } = true;

    /// <summary>[Ny, krav 1] Noden har en fil under klasser/ (koblinger, definisjon, omtaler eller aktører med ansvar for området).</summary>
    public bool Fil { get; init; }

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18/19 (#573)] <see cref="Data.Instansmerke.Kode"/> når kantene aktøren arver fra noden, er
    /// «arvet fra generisk klasse, instans ikke bestemt» (Høyesterett og lagmannsrettene gjennom klassen «alminnelige domstoler»), ellers null.
    /// Samme verdi som <see cref="Klassevei.Instansmerke"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Instansmerke { get; init; }
}

/// <summary>[Ny, krav 2] Én grunn til eierskapet. <see cref="Type"/> er en av <see cref="Eierskapsgrunnlag"/>.</summary>
public sealed record LovkoblingEiergrunnlag(string Type)
{
    /// <summary>F forvaltning-kanten (den står i egne eller arvede koblinger).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? KantId { get; init; }

    /// <summary>[Krav 3] Arvet fra denne nedlagte aktøren.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Guid? ArvetFra { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Fordeling { get; init; }
}

/// <summary>[Ny, krav 2] En rettskilde aktøren eier, med grunnlagene.</summary>
public sealed record LovkoblingEierskap(Guid RettskildeId, IReadOnlyList<LovkoblingEiergrunnlag> Grunnlag);

/// <summary>[Ny, krav 3] Etterfølgerkjeden for en nedlagt aktør, slik den vises. <see cref="Ansvar"/> er koblingene og eierskapene den nedlagte
/// hadde; <see cref="Fulgt"/> er de som gikk videre til en aktør som lever, <see cref="IkkeFulgt"/> de som ble funn.</summary>
public sealed record LovkoblingKjede(string Status, IReadOnlyList<LovkoblingNode> Kjede, IReadOnlyList<LovkoblingNode> Kandidater,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Grunn, int Ansvar, int Fulgt, int IkkeFulgt)
{
    /// <summary>Etterfølgerkantene kjeden bygger på (R etterfolger).</summary>
    public IReadOnlyList<Guid> Kanter { get; init; } = [];
}

/// <summary>[Ny, krav 3] En nedlagt aktør som aktøren i fila har arvet fra: navnet, datoen, kjeden og hvor mye som er arvet.</summary>
public sealed record LovkoblingForgjenger(Guid Id, string Navn, DateOnly? Nedlagt, string Status, IReadOnlyList<LovkoblingNode> Kjede, int Koblinger, int Eierskap);

/// <summary>Fila for én aktør: egne koblinger, klassene med veien, premissene og rettskildene som brukes.</summary>
public sealed record AktorLovkoblingFil(LovkoblingAktor Aktor, IReadOnlyList<Lovkobling> Egne, IReadOnlyList<LovkoblingKlassevei> Klasser,
    IReadOnlyList<LovkoblingPremiss> Premisser, IReadOnlyDictionary<Guid, LovkoblingRettskilde> Rettskilder)
{
    /// <summary>[Ny, krav 2] Rettskildene aktøren eier, også de som er arvet fra nedlagte aktører.</summary>
    public IReadOnlyList<LovkoblingEierskap> Eierskap { get; init; } = [];

    /// <summary>[Ny, krav 3] Koblingene arvet fra nedlagte aktører (<see cref="Lovkobling.ArvetFra"/>).</summary>
    public IReadOnlyList<Lovkobling> Arvet { get; init; } = [];

    /// <summary>[Ny, krav 3] De nedlagte aktørene det er arvet fra.</summary>
    public IReadOnlyList<LovkoblingForgjenger> Forgjengere { get; init; } = [];

    /// <summary>[Ny, krav 4] Kantene der en generisk betegnelse er bundet til aktøren (<see cref="Lovkobling.Som"/>).</summary>
    public IReadOnlyList<Lovkobling> Bundne { get; init; } = [];

    /// <summary>[Ny, krav 3] For en nedlagt aktør: hvor ansvaret har gått.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public LovkoblingKjede? Kjede { get; init; }
}

/// <summary>Fila for én klasse eller rolle: koblingene alle medlemmene arver, og hvor mange aktører i lista som når den.
/// [ENDRET, krav 1] Også for grupper uten koblinger (definisjonen og omtalene) og for områder (aktørene med ansvar for området).</summary>
public sealed record KlasseLovkoblingFil(LovkoblingNode Klasse, int Aktorer, IReadOnlyList<Lovkobling> Koblinger,
    IReadOnlyDictionary<Guid, LovkoblingRettskilde> Rettskilder)
{
    /// <summary>[Ny, krav 1] Bestemmelsen som definerer begrepet (<see cref="BegrepEntitet.LovreferanseEid"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Gruppeomtale? Definisjon { get; init; }

    /// <summary>[Ny, krav 1] Bestemmelsene som nevner gruppen med ordet (søk, ikke vurdert), for grupper uten koblinger.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<Gruppeomtale>? Omtaler { get; init; }

    /// <summary>[Ny, krav 1] For et område: kantene fra aktører med ansvarsområde, sete eller sogn i området.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<LovkoblingPremiss>? Omradekanter { get; init; }
}

/// <summary>Én rad i registeret: aktøren med tallene, så lista kan søkes og filtreres uten å hente filene.</summary>
public sealed record AktorLovkoblingRad(Guid Id, string Navn, string? Organisasjonsnummer, string? Forvaltningsniva, string? Aktortype, string? Livsstatus,
    LovkoblingMerke Merke, int Egne, IReadOnlyDictionary<string, int> EgnePerKategori, int EgneMaskinelle, int ViaKlasse,
    IReadOnlyList<LovkoblingNode> Klasser, int Rettskilder)
{
    /// <summary>Egne koblinger i «Kvalitetssikret» (godkjent eller faglig vurdert utenfor fasitimporten, docs/09 §62).</summary>
    public int EgneKvalitetssikret { get; init; }

    /// <summary>Arvede koblinger i «Kvalitetssikret»: kanten er kvalitetssikret og veien til klassen har ingen forslag.</summary>
    public int ViaKlasseKvalitetssikret { get; init; }

    /// <summary>[Ny, krav 2] Rettskilder aktøren eier.</summary>
    public int Eierskap { get; init; }

    /// <summary>[Ny, krav 3] Koblinger arvet fra nedlagte aktører.</summary>
    public int Arvet { get; init; }

    /// <summary>[Ny, krav 4] Kanter der en generisk betegnelse er bundet til aktøren.</summary>
    public int Bundne { get; init; }
}

/// <summary>[Ny, krav 3] Én nedlagt aktør i registeret med kjeden.</summary>
public sealed record AktorKjedeRad(Guid Id, string Navn, DateOnly? Nedlagt, LovkoblingKjede Kjede);

/// <summary>Hele svaret. <see cref="Regler"/> er reglene fra presisjonsregisteret som merkene viser til.</summary>
public sealed record AktorLovkoblinger(DateTimeOffset Generert, IReadOnlyList<AktorLovkoblingRad> Register, IReadOnlyDictionary<string, PresisjonRegel> Regler,
    IReadOnlyList<AktorLovkoblingFil> Aktorer, IReadOnlyList<KlasseLovkoblingFil> Klasser)
{
    /// <summary>[Ny, krav 3] Alle nedlagte aktører med kjeden (grunnlaget for funnene, <see cref="EtterfolgerFunnTjeneste"/>).</summary>
    public IReadOnlyList<AktorKjedeRad> Kjeder { get; init; } = [];

    /// <summary>[Ny, krav 2] Navn i Lovdatas «Ansvarlig departement» og «Fastsatt av» som ikke kunne kobles til én aktør, med antall rettskilder.</summary>
    public IReadOnlyDictionary<string, int> UkobledeEiere { get; init; } = new Dictionary<string, int>();
}

public sealed class AktorLovkoblingTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste)
{
    /// <summary>M og I er premisser for veien til klassen (medlemskap, rolleinnehav), ikke noe medlemmene arver.
    /// [ENDRET, krav 1] A og O heller ikke: de er veien til et område.</summary>
    public static bool ArvesGjennomKlassen(string kategori) => kategori is not (Strukturkanter.Medlemskap or Strukturkanter.Rolleinnehav
        or Strukturkanter.Ansvarsomrade or Strukturkanter.Omradesammensetning);

    /// <summary>[Ny, krav 3] Det en aktør som lever, arver fra en nedlagt forgjenger: kompetanse, plikter og oppgaver (K, P, F).</summary>
    public static bool ArvesFraNedlagt(string kategori) => kategori is Strukturkanter.Kompetanse or Strukturkanter.Plikt or Strukturkanter.Oppgave;

    public async Task<AktorLovkoblinger> AlleAsync(CancellationToken ct = default)
    {
        var register = Presisjonsregister.Standard;
        var visningsnavn = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var aktorer = await db.Virksomheter.AsNoTracking().Where(v => v.Godkjenning != Strukturkanter.Avvist)
            .OrderBy(v => v.Navn).ThenBy(v => v.Id).ToListAsync(ct);
        var aktorPerId = aktorer.ToDictionary(a => a.Id);
        string Navn(Guid id) => visningsnavn.GetValueOrDefault(id) ?? aktorPerId[id].Navn;
        LovkoblingNode AktorNode(Guid id) => new("virksomhet", id, Navn(id), aktorPerId[id].Aktortype);

        // Alle kanter med hjemmel i korpus som gjelder (spørringsfilteret tar avvist og foreldet).
        var kanter = await kanttjeneste.FiltrerGjeldendeAsync(await db.Strukturkanter.AsNoTracking()
            .Where(k => k.HjemmelRettskildeId != null && k.HjemmelEid != null).ToListAsync(ct), ct);
        var visninger = (await kanttjeneste.ByggVisningerAsync(kanter, perspektiv: null, ct)).ToDictionary(v => v.Id);
        var kantPerId = kanter.ToDictionary(k => k.Id);

        // Rettskildene, hentet etter behov (koblinger, premisser, eierskap, omtaler). Eli gir verket, så en kant med hjemmel i en eldre versjon
        // møter eierskapet til den gjeldende.
        var rettskilder = new Dictionary<Guid, LovkoblingRettskilde>();
        async Task Hent(IEnumerable<Guid> ider)
        {
            var mangler = ider.Distinct().Where(id => !rettskilder.ContainsKey(id)).ToList();
            if (mangler.Count == 0) return;
            foreach (var r in await db.Rettskilder.AsNoTracking().Where(r => mangler.Contains(r.Id))
                         .Select(r => new { r.Id, r.Tittel, r.Kortnavn, r.Kildetype, r.Eli }).ToListAsync(ct))
                rettskilder[r.Id] = new LovkoblingRettskilde(r.Tittel, r.Kortnavn, r.Kildetype, r.Eli);
        }
        await Hent(kanter.Select(k => k.HjemmelRettskildeId!.Value));
        string Verk(Guid rid) => rettskilder.TryGetValue(rid, out var r) && r.Eli is { } e ? e : rid.ToString();

        Lovkobling Kobling(Guid id, string retning)
        {
            var k = kantPerId[id];
            var v = visninger[id];
            return new Lovkobling(id, retning, k.Kategori, k.Typekode, v.Visningstekst, LovkoblingNode.Fra(v.Fra), v.Til is null ? null : LovkoblingNode.Fra(v.Til),
                k.Objekt, k.Polaritet, k.Modalitet, k.AvgrensningTekst, k.HjemmelRettskildeId!.Value, k.HjemmelEid!, k.Kunnskapsstatus, k.Kommentar,
                LovkoblingMerke.Fra(LeddMerke.ForKant(k, register)));
        }
        int Rekkefolge(Guid rid) => rettskilder.TryGetValue(rid, out var r) && r.Kildetype == "Lov" ? 0 : 1;
        string Tittel(Guid rid) => rettskilder.TryGetValue(rid, out var r) ? r.Tittel : "";
        IEnumerable<Lovkobling> Sortert(IEnumerable<Lovkobling> l) => l
            .OrderBy(x => Rekkefolge(x.RettskildeId)).ThenBy(x => Tittel(x.RettskildeId), StringComparer.Ordinal)
            .ThenBy(x => x.Eid, StringComparer.Ordinal).ThenBy(x => x.Kategori, StringComparer.Ordinal).ThenBy(x => x.Id);
        IReadOnlyDictionary<Guid, LovkoblingRettskilde> Kilder(IEnumerable<Guid?> ider) =>
            ider.OfType<Guid>().Distinct().Where(rettskilder.ContainsKey).OrderBy(x => x).ToDictionary(x => x, x => rettskilder[x]);

        // Egne kanter per aktør (avsender eller motpart).
        var egne = new Dictionary<Guid, List<(Guid Id, string Retning)>>();
        foreach (var k in kanter)
        {
            if (k.FraVirksomhetId is { } f) (egne.TryGetValue(f, out var lf) ? lf : egne[f] = []).Add((k.Id, "fra"));
            if (k.TilVirksomhetId is { } t && t != k.FraVirksomhetId) (egne.TryGetValue(t, out var lt) ? lt : egne[t] = []).Add((k.Id, "til"));
        }

        // (1) Veiene til klassene, rollene, gruppene og områdene (samme regel som kompetanse via klasse, #418, pluss geografien, krav 1), og
        // koblingene per node.
        var (veier, premissKanter) = await new KompetanseViaKlasseTjeneste(db, kanttjeneste)
            .KlasseveierAsync(aktorer.Select(a => a.Id).ToList(), ct, geografi: true);
        var noderIder = veier.Values.SelectMany(l => l.SelectMany(v => v.Noder.Append(v.NodeId))).ToHashSet();
        var begreper = await db.Begreper.AsNoTracking().Where(b => noderIder.Contains(b.Id))
            .Select(b => new { b.Id, b.Term, b.Begrepskategori, b.Omradetype, b.LovkildeId, b.LovreferanseEid }).ToDictionaryAsync(b => b.Id, ct);
        var noder = begreper.Values.ToDictionary(b => b.Id, b => new LovkoblingNode("begrep", b.Id, b.Term, b.Begrepskategori) { Omradetype = b.Omradetype });
        var perKlasse = noderIder.ToDictionary(n => n, _ => new List<(Guid Id, string Retning)>());
        foreach (var k in kanter.Where(k => ArvesGjennomKlassen(k.Kategori)))
        {
            if (k.FraBegrepId is { } f && perKlasse.TryGetValue(f, out var lf)) lf.Add((k.Id, "har"));
            if (k.TilBegrepId is { } t && t != k.FraBegrepId && perKlasse.TryGetValue(t, out var lt)) lt.Add((k.Id, "overfor"));
        }
        var arvNoder = veier.Values.SelectMany(l => l.Where(v => v.Arver).Select(v => v.NodeId)).ToHashSet();
        var omradeNoder = veier.Values.SelectMany(l => l.Where(v => !v.Arver).Select(v => v.NodeId)).ToHashSet();

        // (1b) Gruppene uten koblinger: definisjonen og omtalene. Ikke for klassene med medlemskapsregel («kommune»): ordet står i tusenvis av ledd,
        // og klassen har egne kanter.
        var medRegel = (await new KlassemedlemskapTjeneste(db, kanttjeneste).KlasserMedRegelAsync(ct)).Keys.ToHashSet();
        var tommeGrupper = arvNoder.Where(n => perKlasse[n].Count == 0 && !medRegel.Contains(n)).ToDictionary(n => n, n => noder[n].Navn);
        var omtaler = await Gruppeomtaler.FinnAsync(db, tommeGrupper, ct);
        var definisjoner = new Dictionary<Guid, Gruppeomtale>();
        var lovkilder = begreper.Values.Where(b => b.LovkildeId != null && b.LovreferanseEid != null).Select(b => b.LovkildeId!.Value).Distinct().ToList();
        var lovkildeEli = await db.Rettskilder.AsNoTracking().Where(r => lovkilder.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Eli, ct);
        var gjeldendeEli = await db.Rettskilder.AsNoTracking()
            .Where(r => r.Entitetsstatus == "gjeldende" && r.Eli != null && lovkildeEli.Values.Contains(r.Eli))
            .Select(r => new { r.Id, r.Eli }).ToListAsync(ct);
        foreach (var b in begreper.Values.Where(b => arvNoder.Contains(b.Id) && b.LovkildeId != null && b.LovreferanseEid != null))
        {
            var eli = lovkildeEli.GetValueOrDefault(b.LovkildeId!.Value);
            var rid = gjeldendeEli.FirstOrDefault(r => r.Eli == eli)?.Id ?? b.LovkildeId.Value;
            definisjoner[b.Id] = new Gruppeomtale(rid, b.LovreferanseEid!);
        }

        // (1c) Områdene: kantene fra aktører med ansvarsområde, sete eller sogn i området (med eller uten hjemmel).
        List<StrukturkantEntitet> omradeKanter = omradeNoder.Count == 0 ? [] : await kanttjeneste.FiltrerGjeldendeAsync(await db.Strukturkanter.AsNoTracking()
            .Where(k => k.Kategori == Strukturkanter.Ansvarsomrade && k.FraVirksomhetId != null && k.TilBegrepId != null && omradeNoder.Contains(k.TilBegrepId.Value))
            .ToListAsync(ct), ct);
        foreach (var k in omradeKanter) premissKanter.TryAdd(k.Id, k);
        var premissVisninger = (await kanttjeneste.ByggVisningerAsync(premissKanter.Values.ToList(), perspektiv: null, ct)).ToDictionary(v => v.Id);
        LovkoblingPremiss Premiss(Guid id)
        {
            var k = premissKanter[id];
            return new LovkoblingPremiss(id, k.Kategori, k.Typekode, premissVisninger[id].Visningstekst, k.HjemmelRettskildeId, k.HjemmelEid,
                k.KildeUtenforKorpusType, k.KildeUtenforKorpusTekst, k.Kunnskapsstatus, LovkoblingMerke.Fra(LeddMerke.ForKant(k, register)));
        }
        await Hent(premissKanter.Values.Select(k => k.HjemmelRettskildeId).OfType<Guid>()
            .Concat(definisjoner.Values.Select(d => d.RettskildeId)).Concat(omtaler.Values.SelectMany(l => l.Select(o => o.RettskildeId))));

        // (2) Eierskap, (3) etterfølgerkjedene og (4) de bundne kantene.
        var (eierskap, ukoblet) = await AktorEierskap.ByggAsync(db, aktorer, kanter, ct);
        await Hent(eierskap.Select(e => e.RettskildeId));
        var kjeder = await Etterfolgerkjeder.ByggAsync(db, aktorer, ct);
        var bundne = await BundneKanter.ByggAsync(db, kanter, ct);
        var sett = bundne.Select(b => (b.KantId, b.AktorId)).ToHashSet();
        bundne.AddRange((await BundneKanter.DirekteAsync(db, kanter, ct)).Where(b => !sett.Contains((b.KantId, b.AktorId))));
        // [Ny, byggesaken 2026-12-23] Kanter som står blant de bundne fordi aktøren bare er nevnt som «departementet», står ikke også blant de egne.
        var direkte = bundne.Where(b => b.Direkte).Select(b => (b.KantId, b.AktorId)).ToHashSet();
        var idag = DateOnly.FromDateTime(DateTime.Today);

        // Forvalterne i dag per verk: aktører som lever, med forvaltningsansvar direkte (ikke arvet). Grunnlaget for å fordele ansvaret etter en
        // nedlagt aktør med flere etterfølgere.
        var forvaltere = new Dictionary<Guid, HashSet<Guid>>();
        var forvaltereVerk = eierskap.Where(e => Eierskapsgrunnlag.Forvaltningsansvar.Contains(e.Grunnlag) && !Etterfolgerkjeder.ErNedlagt(aktorPerId[e.AktorId], idag))
            .GroupBy(e => Verk(e.RettskildeId)).ToDictionary(g => g.Key, g => g.Select(e => e.AktorId).ToHashSet());
        HashSet<Guid> ForvaltereAv(Guid rid) => forvaltereVerk.GetValueOrDefault(Verk(rid)) ?? [];
        (Guid Til, string Fordeling)? Rut(Etterfolgerkjede kjede, Guid rid)
        {
            if (!forvaltere.ContainsKey(rid)) forvaltere[rid] = ForvaltereAv(rid);
            return Etterfolgerkjeder.Rut(kjede, rid, forvaltere);
        }

        // Arven: koblingene og eierskapet til hver nedlagt aktør, fordelt på aktørene som lever.
        var arvKoblinger = new Dictionary<Guid, List<Lovkobling>>();
        var arvEierskap = new Dictionary<Guid, List<(Guid RettskildeId, LovkoblingEiergrunnlag Grunnlag)>>();
        var forgjengere = new Dictionary<Guid, Dictionary<Guid, (int Koblinger, int Eierskap)>>();
        var kjedeVisning = new Dictionary<Guid, LovkoblingKjede>();
        foreach (var (nedlagt, kjede) in kjeder)
        {
            int ansvar = 0, fulgt = 0;
            void Til(Guid aktor, bool kobling)
            {
                fulgt++;
                if (!forgjengere.TryGetValue(aktor, out var f)) forgjengere[aktor] = f = [];
                var (kk, ee) = f.GetValueOrDefault(nedlagt);
                f[nedlagt] = kobling ? (kk + 1, ee) : (kk, ee + 1);
            }
            // Bare ansvaret arves: kompetanse, plikter og oppgaver. Relasjonene (etterfølgerkanten selv, «underlagt», medlemskap) gjelder den
            // nedlagte aktøren som identitet og følger ikke med.
            foreach (var (id, retning) in egne.GetValueOrDefault(nedlagt, []).Where(x => ArvesFraNedlagt(kantPerId[x.Id].Kategori)))
            {
                ansvar++;
                if (Rut(kjede, kantPerId[id].HjemmelRettskildeId!.Value) is not { } r) continue;
                (arvKoblinger.TryGetValue(r.Til, out var l) ? l : arvKoblinger[r.Til] = []).Add(Kobling(id, retning) with { ArvetFra = nedlagt, Fordeling = r.Fordeling });
                Til(r.Til, kobling: true);
            }
            foreach (var e in eierskap.Where(e => e.AktorId == nedlagt))
            {
                ansvar++;
                if (Rut(kjede, e.RettskildeId) is not { } r) continue;
                (arvEierskap.TryGetValue(r.Til, out var l) ? l : arvEierskap[r.Til] = [])
                    .Add((e.RettskildeId, new LovkoblingEiergrunnlag(e.Grunnlag) { KantId = e.KantId, ArvetFra = nedlagt, Fordeling = r.Fordeling }));
                Til(r.Til, kobling: false);
            }
            kjedeVisning[nedlagt] = new LovkoblingKjede(kjede.Status, kjede.Kjede.Where(aktorPerId.ContainsKey).Select(AktorNode).ToList(),
                kjede.Kandidater.Where(aktorPerId.ContainsKey).Select(AktorNode).ToList(), kjede.Grunn, ansvar, fulgt, ansvar - fulgt) { Kanter = kjede.Kanter.Distinct().ToList() };
        }

        var filer = new List<AktorLovkoblingFil>();
        var rader = new List<AktorLovkoblingRad>();
        var bundnePerAktor = bundne.GroupBy(b => b.AktorId).ToDictionary(g => g.Key, g => g.ToList());
        var eierskapPerAktor = eierskap.GroupBy(e => e.AktorId).ToDictionary(g => g.Key, g => g.ToList());
        var filNoder = new HashSet<Guid>(perKlasse.Where(k => k.Value.Count > 0).Select(k => k.Key)
            .Concat(omtaler.Where(o => o.Value.Count > 0).Select(o => o.Key)).Concat(definisjoner.Keys)
            .Concat(omradeKanter.Select(k => k.TilBegrepId!.Value)));
        foreach (var a in aktorer)
        {
            var aktor = new LovkoblingAktor(a.Id, Navn(a.Id), a.Navn, a.Organisasjonsnummer, a.Forvaltningsniva,
                a.Aktortype, a.Livsstatus, a.GyldigTil, a.ErstattetAvId, LovkoblingMerke.Fra(LeddMerke.ForVirksomhet(a, register)));
            var mine = Sortert(egne.GetValueOrDefault(a.Id, []).Where(x => !direkte.Contains((x.Id, a.Id))).Select(x => Kobling(x.Id, x.Retning))).ToList();
            var klasser = veier.GetValueOrDefault(a.Id, [])
                .Select(v =>
                {
                    var svakest = SvakestePremiss.Finn(v.Premisser.Select(id => (id, premissKanter[id].Kunnskapsstatus)));
                    var n = noder[v.NodeId];
                    return new LovkoblingKlassevei(n.Id, n.Navn, n.Nodetype, v.Noder.Select(x => noder[x]).ToList(), v.Premisser,
                        SvakestePremiss.SvarStatus(svakest?.Kunnskapsstatus), v.Premisser.Any(id => premissKanter[id].Status != Strukturkanter.Godkjent),
                        v.Arver ? perKlasse[v.NodeId].Count : 0)
                    {
                        Arver = v.Arver, Fil = filNoder.Contains(v.NodeId),
                        Instansmerke = v.Arver ? v.Instansmerke : null,
                    };
                })
                .OrderBy(k => k.Arver ? 0 : 1).ThenBy(k => k.Vei.Count).ThenBy(k => k.Term, StringComparer.Ordinal).ToList();
            var premisser = klasser.SelectMany(k => k.Premisser).Distinct().Select(Premiss).OrderBy(p => p.Id).ToList();

            // [Krav 4] De bundne kantene.
            var mineBundne = Sortert(bundnePerAktor.GetValueOrDefault(a.Id, [])
                .Select(b => Kobling(b.KantId, b.Posisjon) with { Som = new LovkoblingSom(b.Term, b.Kilde, b.BindingStatus, b.Rute) { Direkte = b.Direkte, Funn = b.Funn } })).ToList();
            // [Krav 3] Arven fra nedlagte aktører.
            var arvet = Sortert(arvKoblinger.GetValueOrDefault(a.Id, [])).ToList();
            var forg = forgjengere.GetValueOrDefault(a.Id, []).Select(f => new LovkoblingForgjenger(f.Key, Navn(f.Key), aktorPerId[f.Key].GyldigTil,
                    kjeder[f.Key].Status, kjedeVisning[f.Key].Kjede, f.Value.Koblinger, f.Value.Eierskap))
                .OrderBy(f => f.Nedlagt).ThenBy(f => f.Navn, StringComparer.Ordinal).ToList();
            // [Krav 2] Eierskapet, egne grunnlag og arvede, én rad per rettskilde.
            var eier = eierskapPerAktor.GetValueOrDefault(a.Id, []).Select(e => (e.RettskildeId, Grunnlag: new LovkoblingEiergrunnlag(e.Grunnlag) { KantId = e.KantId }))
                .Concat(arvEierskap.GetValueOrDefault(a.Id, []))
                .GroupBy(e => e.RettskildeId)
                .Select(g => new LovkoblingEierskap(g.Key, g.Select(x => x.Grunnlag).DistinctBy(x => (x.Type, x.KantId, x.ArvetFra)).ToList()))
                .OrderBy(e => Rekkefolge(e.RettskildeId)).ThenBy(e => Tittel(e.RettskildeId), StringComparer.Ordinal).ToList();

            filer.Add(new AktorLovkoblingFil(aktor, mine, klasser, premisser,
                Kilder(mine.Concat(arvet).Concat(mineBundne).Select(x => (Guid?)x.RettskildeId)
                    .Concat(premisser.Select(p => p.RettskildeId)).Concat(eier.Select(e => (Guid?)e.RettskildeId))))
            {
                Eierskap = eier, Arvet = arvet, Forgjengere = forg, Bundne = mineBundne, Kjede = kjedeVisning.GetValueOrDefault(a.Id),
            });

            // Samme kant kan nås gjennom flere klasser; den telles én gang.
            var arvKlasser = klasser.Where(k => k.Arver).ToList();
            var viaKlasse = arvKlasser.SelectMany(k => perKlasse[k.Id].Select(x => x.Id)).ToHashSet();
            rader.Add(new AktorLovkoblingRad(a.Id, aktor.Navn, a.Organisasjonsnummer, a.Forvaltningsniva, a.Aktortype, a.Livsstatus, aktor.Merke, mine.Count,
                mine.GroupBy(x => x.Kategori).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
                mine.Count(x => x.Merke.Maskinelt && !x.Merke.Kvalitetssikret), viaKlasse.Count,
                arvKlasser.Select(k => noder[k.Id]).ToList(),
                mine.Concat(arvet).Concat(mineBundne).Select(x => x.RettskildeId).Concat(viaKlasse.Select(id => kantPerId[id].HjemmelRettskildeId!.Value))
                    .Concat(premisser.Select(p => p.RettskildeId).OfType<Guid>()).Distinct().Count())
            {
                EgneKvalitetssikret = mine.Count(x => x.Merke.Kvalitetssikret),
                ViaKlasseKvalitetssikret = arvKlasser.Where(k => !k.Forslag).SelectMany(k => perKlasse[k.Id].Select(x => x.Id))
                    .Where(id => Spor.ErKvalitetssikret(kantPerId[id].Status, kantPerId[id].OppdagelsesKilde)).Distinct().Count(),
                Eierskap = eier.Count, Arvet = arvet.Count, Bundne = mineBundne.Count,
            });
        }

        var klassefiler = filNoder.Where(noder.ContainsKey).OrderBy(n => noder[n].Navn, StringComparer.Ordinal).ThenBy(n => n)
            .Select(n =>
            {
                var koblinger = arvNoder.Contains(n) ? Sortert(perKlasse[n].Select(x => Kobling(x.Id, x.Retning))).ToList() : [];
                var omr = omradeKanter.Where(k => k.TilBegrepId == n).Select(k => Premiss(k.Id) with { FraAktor = k.FraVirksomhetId })
                    .OrderBy(p => p.Typekode, StringComparer.Ordinal).ThenBy(p => p.Visningstekst, StringComparer.Ordinal).ToList();
                var omt = omtaler.GetValueOrDefault(n);
                var def = definisjoner.GetValueOrDefault(n);
                return new KlasseLovkoblingFil(noder[n], veier.Values.Count(l => l.Any(v => v.NodeId == n)), koblinger,
                    Kilder(koblinger.Select(x => (Guid?)x.RettskildeId).Concat(omr.Select(p => p.RettskildeId))
                        .Concat(omt?.Select(o => (Guid?)o.RettskildeId) ?? []).Append(def?.RettskildeId)))
                {
                    Definisjon = def, Omtaler = omt is { Count: > 0 } ? omt : null, Omradekanter = omr.Count > 0 ? omr : null,
                };
            })
            .ToList();

        var regler = filer.SelectMany(f => f.Egne.Concat(f.Arvet).Concat(f.Bundne).Select(x => x.Merke).Append(f.Aktor.Merke).Concat(f.Premisser.Select(p => p.Merke)))
            .Concat(klassefiler.SelectMany(f => f.Koblinger.Select(x => x.Merke).Concat((f.Omradekanter ?? []).Select(p => p.Merke))))
            .Select(m => m.RegelId).OfType<string>().Distinct().Order(StringComparer.Ordinal)
            .ToDictionary(id => id, id => register.Fil.Regler.First(r => r.Id == id));

        var kjedeRader = kjeder.Values.Where(k => aktorPerId.ContainsKey(k.NedlagtId))
            .Select(k => new AktorKjedeRad(k.NedlagtId, Navn(k.NedlagtId), k.Nedlagt, kjedeVisning[k.NedlagtId]))
            .OrderBy(k => k.Navn, StringComparer.Ordinal).ThenBy(k => k.Id).ToList();
        return new AktorLovkoblinger(DateTimeOffset.UtcNow, rader, regler, filer, klassefiler)
        {
            Kjeder = kjedeRader,
            UkobledeEiere = ukoblet.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value),
        };
    }
}

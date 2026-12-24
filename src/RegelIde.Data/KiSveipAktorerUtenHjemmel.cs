using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using RegelIde.Data.Strukturkonvertering;

namespace RegelIde.Data;

// [Ny, oppdraget 2026-12-16 «koble aktør med rettskildene»] KI-sveipet for aktører uten hjemmel (docs/37 §12). Nå som aktørkatalogen er komplett
// (#557, #560), skal aktørsiden vise hva hver aktør er ansvarlig for etter loven. Spørsmålene det flytter er S1–S3 (docs/32 §3): hvem har
// myndighet, plikter og oppgaver etter loven, og hvilke? Det er de samme sveipene som på de prioriterte lovene (#548, docs/37 §10), men korpuset er
// leddene der en aktør uten egen hjemmelskant er nevnt med navn, ikke en lov. Alt skrives som maskinelle forslag og vises i KI-sporet med målt
// presisjon. Forvaltningsdatabasen brukes ikke her og er aldri hjemmel (CLAUDE.md §24).

/// <summary>Én aktør i målgruppen eller utenfor den, med regelen og grunnen i klart språk.</summary>
public sealed record AktorMalgruppeRad(Guid Id, string Navn, string Regel, string Grunn)
{
    /// <summary>Navneformene sveipet søker etter: gjeldende og utgåtte navneformer som ikke er avvist, og registernavnet.</summary>
    public IReadOnlyList<string> Former { get; init; } = [];
}

/// <summary>Fakta om én aktør som målgruppereglene trenger. Ren data, så reglene kan testes uten base.</summary>
/// <param name="Nedlagt">Livsstatus nedlagt, erstattet av en annen aktør eller gyldig til en dato som er passert.</param>
/// <param name="HarEgenHjemmelskant">Minst én gjeldende strukturkant som ikke er avvist, med hjemmel i korpus og aktøren som avsender eller motpart.</param>
/// <param name="KlasserMedKanter">Klassene og rollene aktøren er medlem av eller har (M eller I, ikke avvist) som selv har en hjemmelskant.</param>
public sealed record AktorMalgruppeFakta(Guid Id, string Navn, string? Forvaltningsniva, string? Aktortype, bool Nedlagt, bool HarEgenHjemmelskant,
    IReadOnlyList<string> KlasserMedKanter);

/// <summary>
/// [Ny, oppdraget 2026-12-16] Hvem sveipet gjelder. Med er aktører uten egen hjemmelskant som ikke er dekket gjennom en klasse. Reglene prøves i
/// rekkefølgen under, og den første som treffer, avgjør. Organiseringen følger Forvaltningsdatabasen slik katalogen alt har den (#557–#560, docs/37
/// §11.9): klassene er gruppene der, og en organisatorisk enhet (D2) får ingen egne kanter.
/// </summary>
public static class AktorMalgruppeRegler
{
    public const string Med = "M1";
    public const string Nedlagt = "X1";
    public const string OrganisatoriskEnhet = "X2";
    public const string KommunalKlasse = "X3";
    public const string EgenHjemmelskant = "X4";
    public const string DekketAvKlasse = "X5";

    // [Ny, oppdraget 2026-12-17 «komplett aktørliste»] Den andre målgruppen: kommuner og fylkeskommuner som er nevnt med egennavn (docs/37 §13).
    public const string KommuneMed = "K1";
    public const string IkkeKommune = "X6";

    public static string Tekst(string regel) => regel switch
    {
        Med => "Med: ingen egen hjemmelskant, og ikke medlem av en klasse som har hjemmelskanter",
        Nedlagt => "Utelatt: nedlagt, erstattet av en annen aktør eller ikke lenger gyldig. Gjeldende tekst som nevner den, er funnregelen «utgått aktør» sin sak",
        OrganisatoriskEnhet => "Utelatt: organisatorisk enhet som bare Forvaltningsdatabasen nevner (D2, docs/37 §11.14). Den får ingen egne kanter",
        KommunalKlasse => "Utelatt: kommune eller fylkeskommune. Medlemskapet i klassen er utledet (#384), og kantene ligger på klassen",
        EgenHjemmelskant => "Utelatt: har alt minst én egen strukturkant med hjemmel i korpus",
        DekketAvKlasse => "Utelatt: medlem av en klasse (eller har en rolle) som har hjemmelskanter, og arver dem gjennom kompetanse via klasse (#418)",
        KommuneMed => "Med: kommune eller fylkeskommune, søkt bare med egennavnet («Oslo kommune»). «kommunen» dekkes av klassen",
        IkkeKommune => "Utelatt: ikke kommune eller fylkeskommune (målgruppen «aktører uten hjemmel», docs/37 §12)",
        _ => regel,
    };

    /// <summary>Regelen for én aktør. Ren funksjon.</summary>
    public static (string Regel, string Grunn) Vurder(AktorMalgruppeFakta a)
    {
        if (a.Nedlagt) return (Nedlagt, Tekst(Nedlagt));
        if (a.Aktortype == "organisatorisk_enhet") return (OrganisatoriskEnhet, Tekst(OrganisatoriskEnhet));
        if (a.Forvaltningsniva is "kommune" or "fylkeskommune") return (KommunalKlasse, Tekst(KommunalKlasse));
        if (a.HarEgenHjemmelskant) return (EgenHjemmelskant, Tekst(EgenHjemmelskant));
        if (a.KlasserMedKanter.Count > 0)
        {
            return (DekketAvKlasse, Tekst(DekketAvKlasse) + ": " + string.Join(", ", a.KlasserMedKanter.Order(StringComparer.Ordinal).Select(k => $"«{k}»")));
        }
        return (Med, Tekst(Med));
    }

    /// <summary>
    /// [Ny, oppdraget 2026-12-17] Regelen for kommunemålgruppen (docs/37 §13). Kommunene og fylkeskommunene som lever, er med, også når de har
    /// egne kanter eller er medlem av klassen: klassen dekker «kommunen», ikke «Oslo kommune». Idempotensen kommer fra lasteren, som ikke lager en
    /// kant som finnes. Ren funksjon.
    /// </summary>
    public static (string Regel, string Grunn) VurderKommune(AktorMalgruppeFakta a)
    {
        if (a.Nedlagt) return (Nedlagt, Tekst(Nedlagt));
        if (a.Aktortype == "organisatorisk_enhet") return (OrganisatoriskEnhet, Tekst(OrganisatoriskEnhet));
        if (a.Forvaltningsniva is not ("kommune" or "fylkeskommune")) return (IkkeKommune, Tekst(IkkeKommune));
        return (KommuneMed, Tekst(KommuneMed));
    }
}

/// <summary>[Ny, oppdraget 2026-12-17] De to målgruppene sveipet kan kjøres på.</summary>
public static class AktorSveipMalgrupper
{
    /// <summary>Aktører uten egen hjemmelskant som ikke er dekket av en klasse (docs/37 §12, #568).</summary>
    public const string UtenHjemmel = "uten-hjemmel";

    /// <summary>Kommuner og fylkeskommuner, søkt bare med egennavnet (docs/37 §13).</summary>
    public const string Kommuner = "kommuner";
}

/// <summary>
/// [Ny, oppdraget 2026-12-17] Hvilke navneformer en kommune søkes med. Bare egennavnet: et stedsnavn med «kommune», «fylkeskommune», «herad» eller
/// den samiske eller kvenske formen bak («Oslo kommune», «Voss herad», «Kárášjoga gielda», «Kaivuonon komuuni»). Stedsnavnet alene («Oslo»,
/// «Bergen») er også en navneform, men treffer domstoler, politidistrikter og steder, og det generiske «kommunen» dekkes av klassen. Registernavnet i
/// versaler er heller ikke med. Ren funksjon.
/// </summary>
public static class KommunaleNavneformer
{
    /// <summary>Ordet bak stedsnavnet, i liten bokstav som i løpende tekst.</summary>
    public static readonly string[] Kommuneord =
        ["kommune", "fylkeskommune", "herad", "suohkan", "gielda", "tjïelte", "komuuni", "fylkkasuohkan", "fylhkentjïelte"];

    private static readonly Regex Egennavn = new(
        $@"^\p{{Lu}}[\p{{L}}\p{{N}}.'’-]*(?:\s+[\p{{L}}\p{{N}}.'’-]+)*\s+(?:{string.Join("|", Kommuneord)})$", RegexOptions.CultureInvariant);

    /// <summary>Er formen et egennavn på en kommune: stor forbokstav, minst ett ord foran og et kommuneord i liten bokstav til slutt?</summary>
    public static bool ErEgennavn(string? form) => form is not null && Egennavn.IsMatch(Regex.Replace(form.Trim(), @"\s+", " "));
}

/// <summary>
/// [Ny, oppdraget 2026-12-16] Navneformene til målgruppen som ett mønster: hele ord, store og små bokstaver som skrevet, og valgfri genitiv-s
/// («Finanstilsynets»). En navneform er et egennavn; «politiet» i liten bokstav er ikke navneformen «POLITIET» (registernavnet). Samme form på flere
/// aktører gir alle, og lasteren avgjør da (flertydig).
/// </summary>
public sealed class Navneformsok
{
    private readonly Dictionary<string, HashSet<Guid>> _former = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<Guid>> _formerUtenKasus = new(StringComparer.OrdinalIgnoreCase);
    private readonly Regex? _monster;

    /// <summary>Kortere former enn dette søkes ikke (to bokstaver treffer for mye).</summary>
    public const int MinLengde = 3;

    public Navneformsok(IEnumerable<(Guid Aktor, string Form)> former)
    {
        foreach (var (aktor, form) in former)
        {
            var f = Regex.Replace(form.Trim(), @"\s+", " ");
            if (f.Length < MinLengde) continue;
            if (!_former.TryGetValue(f, out var s)) _former[f] = s = [];
            s.Add(aktor);
            if (!_formerUtenKasus.TryGetValue(f, out var u)) _formerUtenKasus[f] = u = [];
            u.Add(aktor);
        }
        if (_former.Count == 0) return;
        // Lengste form først, så «Statens vegvesen» ikke blir kuttet av en kortere form som er et prefiks.
        var alternativer = string.Join("|", _former.Keys.OrderByDescending(f => f.Length).ThenBy(f => f, StringComparer.Ordinal)
            .Select(f => Regex.Escape(f).Replace(@"\ ", @"\s+")));
        _monster = new Regex($@"(?<![\p{{L}}\p{{N}}])(?<form>{alternativer})s?(?![\p{{L}}\p{{N}}])", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    }

    /// <summary>Aktørene som er nevnt i teksten (tom når ingen).</summary>
    public HashSet<Guid> Finn(string? tekst)
    {
        var ut = new HashSet<Guid>();
        if (_monster is null || string.IsNullOrEmpty(tekst)) return ut;
        foreach (Match m in _monster.Matches(tekst))
        {
            var f = Regex.Replace(m.Groups["form"].Value, @"\s+", " ");
            if (_former.TryGetValue(f, out var s)) ut.UnionWith(s);
        }
        return ut;
    }

    /// <summary>Aktørene en tekstform på aktørplass (fra konverteringen) kan være: formen eller formen uten genitiv-s, uten skille på store og
    /// små bokstaver. Lasteren slår opp på samme måte (<c>VirksomhetOppslagTjeneste</c>), så filteret slipper gjennom det lasteren kan løse.</summary>
    public HashSet<Guid> AktorerFor(string? tekstform)
    {
        var ut = new HashSet<Guid>();
        if (string.IsNullOrWhiteSpace(tekstform)) return ut;
        var f = Regex.Replace(tekstform.Trim(), @"\s+", " ");
        if (_formerUtenKasus.TryGetValue(f, out var s)) ut.UnionWith(s);
        if (f.Length > MinLengde && f.EndsWith('s') && _formerUtenKasus.TryGetValue(f[..^1], out var g)) ut.UnionWith(g);
        return ut;
    }

    /// <summary>
    /// Bare utsagnene der avsender eller motpart er en aktør i <paramref name="tillatt"/> for leddet (eId → aktørene). Aktørene i dokumentet avgrenses
    /// til dem utsagnene bruker, så lasteren verken tagger eller klassifiserer andre navn. Ren funksjon.
    /// </summary>
    public Strukturdokument Avgrens(Strukturdokument dok, IReadOnlyDictionary<string, HashSet<Guid>> tillatt)
    {
        var aktorer = dok.Aktorer.ToDictionary(a => a.Id, StringComparer.Ordinal);
        bool Treffer(string? id, string eid) => id is not null && aktorer.TryGetValue(id, out var a) && tillatt.TryGetValue(eid, out var t)
            && new[] { a.Tekstform }.Concat(a.Varianter).Any(f => AktorerFor(f).Overlaps(t));
        var utsagn = dok.Utsagn.Where(u => Treffer(u.Fra, u.Eid) || Treffer(u.Til, u.Eid)).ToList();
        var brukte = utsagn.SelectMany(u => new[] { u.Fra, u.Til }).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return dok with { Utsagn = utsagn, Aktorer = dok.Aktorer.Where(a => brukte.Contains(a.Id)).ToList() };
    }

    /// <summary>Aktørene i målgruppen et utsagn gjelder (avsender eller motpart).</summary>
    public HashSet<Guid> AktorerI(Strukturdokument dok, StrukturUtsagn u)
    {
        var ut = new HashSet<Guid>();
        foreach (var id in new[] { u.Fra, u.Til }.OfType<string>())
        {
            if (dok.Aktorer.FirstOrDefault(a => a.Id == id) is not { } a) continue;
            foreach (var f in new[] { a.Tekstform }.Concat(a.Varianter)) ut.UnionWith(AktorerFor(f));
        }
        return ut;
    }
}

/// <summary>Én rettskilde i sveipet: leddene med treff, hva mønsterlaget og KI-laget ga, og hvor KI-utdataene kom fra.</summary>
public sealed record AktorSveipKilde(Guid RettskildeId, string Tittel, string? Eli, string Kildetype, int NoderMedTreff, int KiNoder, int KiTegn,
    int KiKallAnslag, KiSveipLag? Monster, KiSveipLag? Ki, string KiUtdata, int KiUtsagnForeldet)
{
    public string? KiFeil { get; init; }
}

/// <summary>Én ny kant fra sveipet, med det juristen trenger for å vurdere den.</summary>
public sealed record AktorSveipKant(Guid KantId, string Lag, string Oppdagelseskilde, Guid RettskildeId, string Rettskilde, string Eid, string Sitat,
    string Kategori, string Typekode, string? Fra, string? Til, string? Objekt, IReadOnlyList<string> Aktorer);

/// <summary>Én aktør i målgruppen etter kjøringen: kantene per lag og, når den står uten kobling, hvorfor.</summary>
public sealed record AktorSveipResultat(Guid Id, string Navn, int NoderMedTreff, int Rettskilder, int NyeMonster, int NyeKi, int Fantes,
    IReadOnlyDictionary<string, int> IkkeLastetPerArsak, string? UtenKoblingFordi);

/// <summary>Anslaget for KI-laget: kall etter oppdelingen i <c>KiStrukturkonverterer</c>, tokens og pris. [ENDRET 2026-12-24] Prisen er den
/// konfigurerte (<see cref="KiPris"/>); er den ikke satt, er <see cref="KostnadEur"/> null (ukjent), ikke listeprisen for en annen modell.</summary>
public sealed record KiKallAnslag(int Kilder, int KilderMedFil, int KilderUtenFil, int Noder, int Tegn, int Kall, int KallUtenFil, long InnTokens,
    long UtTokens, decimal? KostnadEur, string Grunnlag);

public sealed record AktorSveipRapport(bool Skrevet, bool KiKall, string Utdatamappe, IReadOnlyList<AktorMalgruppeRad> Malgruppe,
    IReadOnlyList<AktorMalgruppeRad> Utelatt, IReadOnlyDictionary<string, int> PerRegel, int KorpusKilder, int KorpusNoder, int NoderMedTreff,
    IReadOnlyList<AktorSveipKilde> Kilder, KiSveipLag Monster, KiSveipLag Ki, KiKallAnslag Anslag, IReadOnlyList<AktorSveipResultat> Aktorer,
    IReadOnlyList<KiSveipUloest> UloesteMotparter)
{
    public string Bruk { get; init; } = KiSveipPrioriterteTjeneste.BrukAktorer;

    /// <summary>[Ny, 2026-12-17] Målgruppen som ble kjørt (<see cref="AktorSveipMalgrupper"/>).</summary>
    public string Malgruppevalg { get; init; } = AktorSveipMalgrupper.UtenHjemmel;
    public IReadOnlyList<AktorSveipKant>? Kanter { get; init; }
    public int? KiKallGjort { get; init; }
    public long? KiInnTokens { get; init; }
    public long? KiUtTokens { get; init; }
}

public sealed partial class KiSveipPrioriterteTjeneste
{
    public const string BrukAktorer = "KI-sveipet for aktører uten hjemmel (oppdraget 2026-12-16, docs/37 §12): mønsterlaget først og KI-laget på "
        + "resten, bare i leddene der aktøren er nevnt med navn. Skriver bare maskinelle forslag (maskinelt_foreslatt), som vises i KI-sporet med målt "
        + "presisjon. Tørrkjøring er standard.";

    /// <summary>
    /// [Ny, oppdraget 2026-12-16] Tillegget til oppdagelseskilden for KI-forslagene fra dette sveipet: «ki:&lt;modell&gt;:aktorer-uten-hjemmel», så
    /// KI-sporet viser målingen av akkurat disse (lengste prefiks, <see cref="Presisjonsregister.SlaOpp"/>). Mønsterlaget beholder «monster:&lt;id&gt;»
    /// som i #548.
    /// </summary>
    public const string KiKildeSuffiksAktorer = ":aktorer-uten-hjemmel";

    /// <summary>[Ny, oppdraget 2026-12-17] Tillegget for kommunemålgruppen (docs/37 §13): «ki:&lt;modell&gt;:kommuner-med-navn», med egen måling.</summary>
    public const string KiKildeSuffiksKommuner = ":kommuner-med-navn";

    public const string BrukKommuner = "KI-sveipet for kommuner og fylkeskommuner som er nevnt med egennavn (oppdraget 2026-12-17, docs/37 §13): samme "
        + "sveip som for aktører uten hjemmel, men målgruppen er kommunene og fylkeskommunene, og de søkes bare med egennavnet («Oslo kommune»). Det "
        + "generiske «kommunen» dekkes av klassen. Skriver bare maskinelle forslag (maskinelt_foreslatt), som vises i KI-sporet med målt presisjon. "
        + "Tørrkjøring er standard.";

    // [FJERNET 2026-12-24] EurPerMillionInn/EurPerMillionUt, listeprisen hos HostYourAI for DeepSeek-V4-Flash lest 2026-10-07 (0,29/0,35 €/M,
    // docs/33 §5.3). Modellen er nå deepseek-ai/DeepSeek-V4.1-Flash-1017 med reasoning_effort (#590), og prisen gjaldt ikke lenger. Kostnaden kommer
    // fra leverandøren (usage.cost, KiSvar.KostnadEur), ellers fra RegelIde:KiAgent:PrisInnPerMTokens/PrisUtPerMTokens (KiPris), ellers er den ukjent.

    /// <summary>Tegn per token i anslaget for teksten (norsk lovtekst i målingen 2026-10-07: 259 316 tokens inn for 79 kall à opptil 6 000 tegn
    /// pluss instruksen). Bare til anslaget; kjøringen rapporterer tokens fra leverandøren.</summary>
    public const double TegnPerToken = 3.0;

    /// <summary>Målgruppen fra basen: alle aktører i katalogen (ikke avviste) med regel og grunn, og navneformene til dem som er med.</summary>
    /// <param name="malgruppe">[Ny, 2026-12-17] <see cref="AktorSveipMalgrupper.UtenHjemmel"/> (standard) eller <see cref="AktorSveipMalgrupper.Kommuner"/>.
    /// For kommunene er formene bare egennavnene (<see cref="KommunaleNavneformer"/>), uten registernavnet.</param>
    public async Task<(List<AktorMalgruppeRad> Med, List<AktorMalgruppeRad> Utelatt)> MalgruppeAsync(CancellationToken ct = default,
        string malgruppe = AktorSveipMalgrupper.UtenHjemmel)
    {
        var kommuner = malgruppe == AktorSveipMalgrupper.Kommuner;
        var idag = DateOnly.FromDateTime(DateTime.UtcNow);
        var aktorer = await db.Virksomheter.AsNoTracking().Where(v => v.Godkjenning != Strukturkanter.Avvist)
            .Select(v => new { v.Id, v.Navn, v.Forvaltningsniva, v.Aktortype, v.Livsstatus, v.ErstattetAvId, v.GyldigTil }).ToListAsync(ct);
        var hk = db.Strukturkanter.AsNoTracking()
            .Where(k => k.HjemmelRettskildeId != null && k.Status != Strukturkanter.Avvist && k.Entitetsstatus == "gjeldende");
        var egne = (await hk.Where(k => k.FraVirksomhetId != null).Select(k => k.FraVirksomhetId!.Value)
                .Union(hk.Where(k => k.TilVirksomhetId != null).Select(k => k.TilVirksomhetId!.Value)).ToListAsync(ct)).ToHashSet();
        var klasserMedKanter = (await hk.Where(k => k.FraBegrepId != null).Select(k => k.FraBegrepId!.Value)
                .Union(hk.Where(k => k.TilBegrepId != null).Select(k => k.TilBegrepId!.Value)).ToListAsync(ct)).ToHashSet();
        var medlemskap = await db.Strukturkanter.AsNoTracking()
            .Where(k => (k.Kategori == Strukturkanter.Medlemskap || k.Kategori == Strukturkanter.Rolleinnehav) && k.Status != Strukturkanter.Avvist
                        && k.Entitetsstatus == "gjeldende" && k.FraVirksomhetId != null && k.TilBegrepId != null)
            .Join(db.Begreper.AsNoTracking(), k => k.TilBegrepId, b => b.Id, (k, b) => new { V = k.FraVirksomhetId!.Value, B = b.Id, b.Term })
            .ToListAsync(ct);
        var klasserPerAktor = medlemskap.Where(m => klasserMedKanter.Contains(m.B)).GroupBy(m => m.V)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(m => m.Term).Distinct(StringComparer.Ordinal).ToList());
        var navneformer = (await db.Begreper.AsNoTracking()
                .Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null && b.Entitetsstatus == "gjeldende"
                            && (b.Godkjenning == null || b.Godkjenning != Strukturkanter.Avvist))
                .Select(b => new { V = b.VirksomhetReferanseId!.Value, b.Term }).ToListAsync(ct))
            .GroupBy(b => b.V).ToDictionary(g => g.Key, g => g.Select(b => b.Term).ToList());

        var med = new List<AktorMalgruppeRad>();
        var utelatt = new List<AktorMalgruppeRad>();
        foreach (var a in aktorer.OrderBy(a => a.Navn, StringComparer.Ordinal).ThenBy(a => a.Id))
        {
            var fakta = new AktorMalgruppeFakta(a.Id, a.Navn, a.Forvaltningsniva, a.Aktortype,
                a.Livsstatus == "nedlagt" || a.ErstattetAvId is not null || (a.GyldigTil is { } t && t < idag),
                egne.Contains(a.Id), klasserPerAktor.GetValueOrDefault(a.Id) ?? []);
            var (regel, grunn) = kommuner ? AktorMalgruppeRegler.VurderKommune(fakta) : AktorMalgruppeRegler.Vurder(fakta);
            if (regel is AktorMalgruppeRegler.Med or AktorMalgruppeRegler.KommuneMed)
            {
                var former = (kommuner
                        ? navneformer.GetValueOrDefault(a.Id, []).Where(KommunaleNavneformer.ErEgennavn)
                        : navneformer.GetValueOrDefault(a.Id, []).Append(a.Navn))
                    .Select(f => f.Trim()).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
                med.Add(new AktorMalgruppeRad(a.Id, a.Navn, regel, grunn) { Former = former });
            }
            else utelatt.Add(new AktorMalgruppeRad(a.Id, a.Navn, regel, grunn));
        }
        return (med, utelatt);
    }

    private sealed record Treffnode(Guid RettskildeId, string Eid, string NodeType, string? Overskrift, string Tekst, int Rekkefolge, HashSet<Guid> Aktorer);

    /// <summary>
    /// [Ny, oppdraget 2026-12-16] Sveipet. For hver gjeldende primær lov og forskrift (ikke rene endringsvedtak) med minst ett ledd der en aktør i
    /// målgruppen er nevnt med navn:
    /// <list type="number">
    /// <item>mønsterlaget på leddene med treff, avgrenset til utsagnene der aktøren er avsender eller motpart, lastet som forslag;</item>
    /// <item>KI-laget på leddene der mønsterlaget ikke lastet noe for aktøren («KI tar resten»), avgrenset på samme måte. KI-utdataene leses fra
    /// <paramref name="utdatamappe"/>; bare med <paramref name="ki"/> kalles KI for kilder uten fil, og svaret lagres;</item>
    /// <item>resultatet per aktør, med hvorfor de som står uten kobling, gjør det.</item>
    /// </list>
    /// Tørrkjøring er standard: alt i én transaksjon som rulles tilbake. Idempotent: lasteren lager ingen rad som finnes, og en aktør som har fått en
    /// kant, er ikke lenger i målgruppen.
    /// </summary>
    /// <param name="kiMaks">Høyst så mange nye KI-kilder i denne kjøringen (null = alle). Til å måle tokens på et lite utvalg før en full kjøring.</param>
    /// <param name="malgruppe">[Ny, 2026-12-17] <see cref="AktorSveipMalgrupper.UtenHjemmel"/> (standard, docs/37 §12) eller
    /// <see cref="AktorSveipMalgrupper.Kommuner"/> (kommunene som er nevnt med egennavn, docs/37 §13). Bare målgruppen, formene og tillegget til
    /// oppdagelseskilden skiller dem; resten er samme kode.</param>
    public async Task<AktorSveipRapport> KjorAktorerAsync(bool skriv, string utdatamappe, string bruker, KiStrukturkonverterer? ki, bool medKanter,
        int kiParallelle = 4, int? kiMaks = null, CancellationToken ct = default, string malgruppe = AktorSveipMalgrupper.UtenHjemmel, KiPris? pris = null)
    {
        var (med, utelatt) = await MalgruppeAsync(ct, malgruppe);
        var kiSuffiks = malgruppe == AktorSveipMalgrupper.Kommuner ? KiKildeSuffiksKommuner : KiKildeSuffiksAktorer;
        var navn = med.ToDictionary(m => m.Id, m => m.Navn);
        var sok = new Navneformsok(med.SelectMany(m => m.Former.Select(f => (m.Id, f))));

        // Korpuset: gjeldende, primære lover og forskrifter som ikke er rene endringsvedtak, og deres gjeldende, ikke opphevede ledd som ikke er
        // merknad (samme grunnlag som ByggGrunnlagAsync).
        var kilder = await db.Rettskilder.AsNoTracking()
            .Where(r => (r.Kildetype == "Lov" || r.Kildetype == "Forskrift") && r.Importrolle == "primaer" && r.Entitetsstatus == "gjeldende"
                        && r.RentEndringsvedtak != true)
            .Select(r => new { r.Id, r.Tittel, r.Eli, r.Kildetype }).ToDictionaryAsync(r => r.Id, ct);
        var kildeIder = kilder.Keys.ToList();
        var treff = new List<Treffnode>();
        var korpusNoder = 0;
        await foreach (var n in db.RettskildeNoder.AsNoTracking()
                           .Where(n => kildeIder.Contains(n.RettskildeId) && n.Entitetsstatus == "gjeldende" && !n.Opphevet && !n.ErMerknad && n.Tekst != null)
                           .Select(n => new { n.RettskildeId, n.Eid, n.NodeType, n.Overskrift, n.Tekst, n.Sorteringsrekkefolge })
                           .AsAsyncEnumerable().WithCancellation(ct))
        {
            korpusNoder++;
            var a = sok.Finn(n.Tekst);
            if (a.Count > 0) treff.Add(new Treffnode(n.RettskildeId, n.Eid, n.NodeType, n.Overskrift, n.Tekst!, n.Sorteringsrekkefolge, a));
        }
        var perKilde = treff.GroupBy(t => t.RettskildeId)
            .Select(g => (Kilde: kilder[g.Key], Noder: g.OrderBy(t => t.Rekkefolge).ThenBy(t => t.Eid, StringComparer.Ordinal).ToList()))
            .OrderBy(k => k.Kilde.Kildetype == "Lov" ? 0 : 1).ThenBy(k => k.Kilde.Eli ?? k.Kilde.Tittel, StringComparer.Ordinal).ToList();

        // Tørrkjøring: én transaksjon som rulles tilbake.
        await using var tx = !skriv && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;

        var monsterLag = new Dictionary<Guid, KiSveipLag>();
        var kiLag = new Dictionary<Guid, (KiSveipLag Lag, int Foreldet)>();
        var rester = new Dictionary<Guid, Dictionary<string, HashSet<Guid>>>(); // kilde → eId → aktørene KI skal ta
        var lastet = new List<(string Lag, Guid Kilde, Strukturdokument Dok, StrukturforslagRapport R)>();
        var uloest = new List<(string Tekstform, string Lag, string? Status, string Arsak, int Utsagn, Guid Kilde)>();

        // 1. Mønsterlaget.
        foreach (var (kilde, noder) in perKilde)
        {
            var grunnlag = Grunnlag(kilde.Tittel, kilde.Eli, noder);
            var tillatt = noder.ToDictionary(n => n.Eid, n => n.Aktorer, StringComparer.Ordinal);
            var dok = sok.Avgrens(new MonsterStrukturkonverterer().Konverter(grunnlag), tillatt);
            var dekket = noder.ToDictionary(n => n.Eid, _ => new HashSet<Guid>(), StringComparer.Ordinal);
            if (dok.Utsagn.Count > 0)
            {
                var r = await laster.LastAsync(kilde.Id, dok, "monster", "monster:ukjent", bruker, ct, navnekandidater: false);
                monsterLag[kilde.Id] = KiSveipLag.Fra(r);
                lastet.Add(("monster", kilde.Id, dok, r));
                uloest.AddRange(r.UloesteAktorer.Select(u => (u.Tekstform, "monster", u.Status, u.Arsak, u.AntallUtsagn, kilde.Id)));
                foreach (var rad in r.Rader.Where(x => x.Utfall != Forslagsutfall.IkkeLastet))
                {
                    var u = dok.Utsagn.First(x => x.Id == rad.UtsagnId);
                    dekket[u.Eid].UnionWith(sok.AktorerI(dok, u));
                }
                db.ChangeTracker.Clear();
            }
            var rest = noder.Select(n => (n.Eid, A: n.Aktorer.Except(dekket[n.Eid]).ToHashSet())).Where(x => x.A.Count > 0)
                .ToDictionary(x => x.Eid, x => x.A, StringComparer.Ordinal);
            if (rest.Count > 0) rester[kilde.Id] = rest;
        }

        // 2. KI-laget: anslaget, så kallene for kilder uten lagret fil (parallelt; kallene bruker ikke basen), så lastingen.
        var kiGrunnlag = perKilde.Where(k => rester.ContainsKey(k.Kilde.Id))
            .Select(k => (k.Kilde, Grunnlag: Grunnlag(k.Kilde.Tittel, k.Kilde.Eli, k.Noder.Where(n => rester[k.Kilde.Id].ContainsKey(n.Eid)).ToList()),
                Fil: Filnavn(k.Kilde.Eli) is { } f ? Path.Combine(utdatamappe, f) : null))
            .ToList();
        var anslag = Anslag(kiGrunnlag.Select(k => (k.Grunnlag, k.Fil is not null && File.Exists(k.Fil))).ToList(), pris);
        var kiFeil = new Dictionary<Guid, string>();
        int? kallGjort = null;
        long? innTokens = null, utTokens = null;
        if (ki is not null)
        {
            var mangler = kiGrunnlag.Where(k => k.Fil is not null && !File.Exists(k.Fil)).Take(kiMaks ?? int.MaxValue).ToList();
            Directory.CreateDirectory(utdatamappe);
            using var sperre = new SemaphoreSlim(Math.Max(1, kiParallelle));
            var kall = 0;
            long inn = 0, ut = 0;
            await Task.WhenAll(mangler.Select(async k =>
            {
                await sperre.WaitAsync(ct);
                try
                {
                    var res = await ki.KonverterMedRapportAsync(k.Grunnlag, ct);
                    Interlocked.Add(ref kall, res.AntallKall);
                    Interlocked.Add(ref inn, res.InputTokens ?? 0);
                    Interlocked.Add(ref ut, res.OutputTokens ?? 0);
                    // Et delvis svar lagres ikke: da kalles KI på nytt neste gang i stedet for at hullet blir stående (CLAUDE.md §8).
                    if (res.FeiledeKall > 0 || res.TaptNoder > 0)
                    {
                        lock (kiFeil) kiFeil[k.Kilde.Id] = $"{res.FeiledeKall} kall feilet, {res.TaptNoder} noder uten svar: {string.Join("; ", res.Kallfeil.Take(2))}";
                        return;
                    }
                    await File.WriteAllTextAsync(k.Fil!, JsonSerializer.Serialize(res.Dokument, Json), ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    lock (kiFeil) kiFeil[k.Kilde.Id] = ex.Message;
                }
                finally
                {
                    sperre.Release();
                }
            }));
            (kallGjort, innTokens, utTokens) = (kall, inn, ut);
        }

        var kiKilde = new Dictionary<Guid, string>();
        foreach (var (kilde, grunnlag, fil) in kiGrunnlag)
        {
            if (fil is null || !File.Exists(fil))
            {
                kiKilde[kilde.Id] = fil is null ? "ingen ELI" : kiFeil.ContainsKey(kilde.Id) ? "feilet" : "mangler";
                continue;
            }
            var raa = JsonSerializer.Deserialize<Strukturdokument>(await File.ReadAllTextAsync(fil, ct)) ?? throw new InvalidOperationException($"{fil} er tom.");
            var (dok, foreldet) = FiltrerMotNoder(raa, grunnlag);
            dok = sok.Avgrens(dok, rester[kilde.Id]);
            var standard = (dok.Utsagn.Select(u => u.Oppdagelseskilde).FirstOrDefault(o => o is not null) ?? "ki:ukjent") + kiSuffiks;
            dok = dok with { Utsagn = dok.Utsagn.Select(u => u with { Oppdagelseskilde = u.Oppdagelseskilde is { } o ? o + kiSuffiks : standard }).ToList() };
            kiKilde[kilde.Id] = "lagret";
            if (dok.Utsagn.Count == 0)
            {
                kiLag[kilde.Id] = (KiSveipLag.Sum([]), foreldet);
                continue;
            }
            var r = await laster.LastAsync(kilde.Id, dok, "ki", standard, bruker, ct, navnekandidater: false);
            kiLag[kilde.Id] = (KiSveipLag.Fra(r), foreldet);
            lastet.Add(("ki", kilde.Id, dok, r));
            uloest.AddRange(r.UloesteAktorer.Select(u => (u.Tekstform, "ki", u.Status, u.Arsak, u.AntallUtsagn, kilde.Id)));
            db.ChangeTracker.Clear();
        }

        // 3. Resultatet per aktør. Kantene leses før tørrkjøringen rulles tilbake.
        var kantIder = lastet.SelectMany(l => l.R.Rader).Where(r => r.KantId is not null && r.Utfall != Forslagsutfall.IkkeLastet)
            .Select(r => r.KantId!.Value).Distinct().ToList();
        var kanter = await db.Strukturkanter.AsNoTracking().Where(k => kantIder.Contains(k.Id))
            .Select(k => new { k.Id, k.FraVirksomhetId, k.TilVirksomhetId, k.FraBegrepId, k.TilBegrepId, k.Objekt, k.Kategori, k.Typekode })
            .ToDictionaryAsync(k => k.Id, ct);
        var nodenavn = await NodenavnAsync(kanter.Values.SelectMany(k => new[] { k.FraVirksomhetId, k.TilVirksomhetId, k.FraBegrepId, k.TilBegrepId })
            .OfType<Guid>().Distinct().ToList(), ct);
        var perAktor = med.ToDictionary(m => m.Id, _ => (Monster: 0, Ki: 0, Fantes: 0, IkkeLastet: new Dictionary<string, int>(StringComparer.Ordinal)));
        var kantliste = new List<AktorSveipKant>();
        foreach (var (lag, kildeId, dok, r) in lastet)
        {
            foreach (var rad in r.Rader)
            {
                var u = dok.Utsagn.First(x => x.Id == rad.UtsagnId);
                var malAktorer = sok.AktorerI(dok, u);
                var faktiske = rad.KantId is { } kid && kanter.TryGetValue(kid, out var k)
                    ? new[] { k.FraVirksomhetId, k.TilVirksomhetId }.OfType<Guid>().Where(perAktor.ContainsKey).ToHashSet()
                    : [];
                foreach (var a in rad.Utfall == Forslagsutfall.IkkeLastet ? malAktorer.Where(perAktor.ContainsKey) : faktiske)
                {
                    var p = perAktor[a];
                    if (rad.Utfall == Forslagsutfall.Ny) p = lag == "ki" ? p with { Ki = p.Ki + 1 } : p with { Monster = p.Monster + 1 };
                    else if (rad.Utfall == Forslagsutfall.IkkeLastet) p.IkkeLastet[rad.Arsak ?? "ukjent"] = p.IkkeLastet.GetValueOrDefault(rad.Arsak ?? "ukjent") + 1;
                    else p = p with { Fantes = p.Fantes + 1 };
                    perAktor[a] = p;
                }
                if (medKanter && rad.Utfall == Forslagsutfall.Ny && rad.KantId is { } id && kanter.TryGetValue(id, out var kant))
                {
                    kantliste.Add(new AktorSveipKant(id, lag, rad.Oppdagelseskilde, kildeId, kilder[kildeId].Tittel, rad.Eid, rad.Sitat, kant.Kategori,
                        kant.Typekode, Navn(kant.FraVirksomhetId ?? kant.FraBegrepId), Navn(kant.TilVirksomhetId ?? kant.TilBegrepId), kant.Objekt,
                        new[] { kant.FraVirksomhetId, kant.TilVirksomhetId }.OfType<Guid>().Where(navn.ContainsKey).Select(x => navn[x]).ToList()));
                }
            }
        }
        string? Navn(Guid? id) => id is { } g ? nodenavn.GetValueOrDefault(g) : null;

        if (tx is not null) await tx.RollbackAsync(ct);

        var kildeRapport = perKilde.Select(k =>
        {
            var g = kiGrunnlag.FirstOrDefault(x => x.Kilde.Id == k.Kilde.Id);
            var kiNoder = g.Grunnlag?.Noder.Count ?? 0;
            var tegn = g.Grunnlag?.Noder.Sum(n => n.Tekst?.Length ?? 0) ?? 0;
            var kall = g.Grunnlag is null ? 0 : KiStrukturkonverterer.DelOpp(g.Grunnlag, new KiStrukturkonverteringsvalg().MaksTegnPerKall).Count;
            return new AktorSveipKilde(k.Kilde.Id, k.Kilde.Tittel, k.Kilde.Eli, k.Kilde.Kildetype, k.Noder.Count, kiNoder, tegn, kall,
                monsterLag.GetValueOrDefault(k.Kilde.Id), kiLag.TryGetValue(k.Kilde.Id, out var kl) ? kl.Lag : null,
                kiKilde.GetValueOrDefault(k.Kilde.Id, "ikke nødvendig"), kiLag.TryGetValue(k.Kilde.Id, out var kf) ? kf.Foreldet : 0)
            {
                KiFeil = kiFeil.GetValueOrDefault(k.Kilde.Id),
            };
        }).ToList();

        var treffPerAktor = treff.SelectMany(t => t.Aktorer.Select(a => (a, t.RettskildeId))).GroupBy(x => x.a)
            .ToDictionary(g => g.Key, g => (Noder: g.Count(), Kilder: g.Select(x => x.RettskildeId).Distinct().Count()));
        var kiManglerPerAktor = kiGrunnlag.Where(k => kiKilde.GetValueOrDefault(k.Kilde.Id) is "mangler" or "feilet" or "ingen ELI")
            .SelectMany(k => rester[k.Kilde.Id].Values.SelectMany(a => a)).ToHashSet();
        var resultat = med.Select(m =>
        {
            var p = perAktor[m.Id];
            var (noder, kilder2) = treffPerAktor.GetValueOrDefault(m.Id);
            string? fordi = p.Monster + p.Ki + p.Fantes > 0 ? null
                : m.Former.Count == 0 ? "Ingen navneform å søke med (kommunene søkes bare med egennavnet, som «Oslo kommune»)"
                : noder == 0 ? "Navnet står ikke i noe gjeldende ledd i lover og forskrifter (ingen treff på navneformene)"
                : p.IkkeLastet.Count > 0 ? "Utsagn med aktøren, men ingen lastet: " + string.Join(", ", p.IkkeLastet.OrderByDescending(x => x.Value).Select(x => $"{x.Key} ({x.Value})"))
                : kiManglerPerAktor.Contains(m.Id) ? "Nevnt, mønsterlaget fant ingen rolle, og KI-utdata mangler for minst én kilde"
                : "Nevnt, men verken mønsterlaget eller KI-laget fant en rolle for aktøren i leddene";
            return new AktorSveipResultat(m.Id, m.Navn, noder, kilder2, p.Monster, p.Ki, p.Fantes,
                p.IkkeLastet.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => x.Value), fordi);
        }).ToList();

        return new AktorSveipRapport(skriv, ki is not null, utdatamappe, med, utelatt,
            med.Concat(utelatt).GroupBy(r => r.Regel).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count()),
            kilder.Count, korpusNoder, treff.Count, kildeRapport,
            KiSveipLag.Sum(monsterLag.Values), KiSveipLag.Sum(kiLag.Values.Select(v => v.Lag)), anslag, resultat,
            uloest.GroupBy(u => (u.Tekstform, u.Lag, u.Status, u.Arsak))
                .Select(g => new KiSveipUloest(g.Key.Tekstform, g.Key.Lag, g.Key.Status, g.Key.Arsak, g.Sum(x => x.Utsagn), g.Select(x => x.Kilde).Distinct().Count()))
                .OrderByDescending(u => u.Utsagn).ThenBy(u => u.Tekstform, StringComparer.Ordinal).Take(200).ToList())
        {
            Bruk = malgruppe == AktorSveipMalgrupper.Kommuner ? BrukKommuner : BrukAktorer,
            Malgruppevalg = malgruppe,
            Kanter = medKanter ? kantliste : null,
            KiKallGjort = kallGjort,
            KiInnTokens = innTokens,
            KiUtTokens = utTokens,
        };
    }

    private static Strukturkonverteringsgrunnlag Grunnlag(string tittel, string? eli, IEnumerable<Treffnode> noder) =>
        new(tittel, eli ?? "", noder.Select(n => new Strukturnode(tittel, eli ?? "", n.Eid, n.NodeType, n.Overskrift, n.Tekst)).ToList());

    /// <summary>Anslaget for KI-laget: kall etter samme oppdeling som <see cref="KiStrukturkonverterer"/>, tokens inn (instruksen per kall pluss
    /// teksten) og ut (samme som teksten, øvre grense fra målingen 2026-10-07 der ut var 91 % av inn), og pris etter <paramref name="pris"/>
    /// (null: ukjent). Ren funksjon.</summary>
    public static KiKallAnslag Anslag(IReadOnlyList<(Strukturkonverteringsgrunnlag Grunnlag, bool HarFil)> kilder, KiPris? pris = null)
    {
        var maks = new KiStrukturkonverteringsvalg().MaksTegnPerKall;
        var instruks = (long)Math.Ceiling(KiStrukturkonverterer.SystemInstruks.Length / TegnPerToken);
        int kall = 0, kallUtenFil = 0, tegn = 0, noder = 0;
        foreach (var (g, harFil) in kilder)
        {
            var deler = KiStrukturkonverterer.DelOpp(g, maks).Count;
            kall += deler;
            if (!harFil) kallUtenFil += deler;
            tegn += g.Noder.Sum(n => (n.Tekst?.Length ?? 0) + (n.Overskrift?.Length ?? 0));
            noder += g.Noder.Count;
        }
        var tekstUtenFil = kilder.Where(k => !k.HarFil).Sum(k => k.Grunnlag.Noder.Sum(n => (long)(n.Tekst?.Length ?? 0)));
        var inn = kallUtenFil * instruks + (long)Math.Ceiling(tekstUtenFil / TegnPerToken);
        var ut = (long)Math.Ceiling(tekstUtenFil / TegnPerToken);
        decimal? eur = pris is null ? null : Math.Round(pris.Kostnad(inn, ut), 2);
        return new KiKallAnslag(kilder.Count, kilder.Count(k => k.HarFil), kilder.Count(k => !k.HarFil), noder, tegn, kall, kallUtenFil, inn, ut, eur,
            $"Kall: KiStrukturkonverterer.DelOpp ({maks} tegn). Tokens inn: instruksen ({instruks} tokens) per kall pluss teksten, {TegnPerToken} tegn per token. "
            + $"Ut: som teksten. {(pris is null ? KiPris.Ukjent : "Pris: " + pris.Beskrivelse + ".")} Bare for kilder uten lagret fil.");
    }

    private async Task<Dictionary<Guid, string>> NodenavnAsync(List<Guid> ider, CancellationToken ct)
    {
        var v = await db.Virksomheter.AsNoTracking().Where(x => ider.Contains(x.Id)).Select(x => new { x.Id, x.Navn }).ToListAsync(ct);
        var b = await db.Begreper.AsNoTracking().Where(x => ider.Contains(x.Id)).Select(x => new { x.Id, x.Term }).ToListAsync(ct);
        return v.Select(x => (x.Id, x.Navn)).Concat(b.Select(x => (x.Id, Navn: x.Term))).ToDictionary(x => x.Id, x => x.Navn);
    }
}

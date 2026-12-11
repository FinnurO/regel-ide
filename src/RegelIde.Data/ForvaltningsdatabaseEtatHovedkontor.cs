using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Én side av paret i rapporten: enheten, utfallet og aktøren hos oss.</summary>
public sealed record FdbParside(int FdbId, string Navn, IReadOnlyList<string> Orgnr, string Utfall, string Regel, Guid? AktorId, string? Aktor, string Grunn,
    string Lenke);

/// <summary>Ett par etat og hovedkontor. <paramref name="Regel"/>: E1 (skrives), E2 (samme orgnr), E3 (flere hovedkontor), E4 (en side er tvetydig),
/// E5 (samme aktør) eller E6 (kanten er avvist før).</summary>
public sealed record FdbEtatpar(FdbParside Etat, FdbParside Hovedkontor, string? Departement, string Regel, string Grunn, Guid? KantId);

public sealed record FdbEtatHovedkontorRapport(bool Skrevet, string Dato, string Kilde, string Sitering, string Forbehold,
    IReadOnlyDictionary<string, string> Regler, IReadOnlyDictionary<string, int> Tall, IReadOnlyList<FdbEtatpar> Par, IReadOnlyList<string> Skrivinger,
    IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 3] <b>Etat og hovedkontor blir to aktører, og direktoratet leder etaten.</b>
/// Forvaltningsdatabasen har etaten (grunnenhet 10) og hovedkontoret (11) som to enheter med hvert sitt orgnr, for eksempel Skatteetaten og
/// Skattedirektoratet. <see cref="ForvaltningsdatabaseStatligeTjeneste"/> slo dem sammen til én virksomhet (U3); nå blir hver side en aktør, og
/// paret får R <c>ledes_av</c> fra etaten til hovedkontoret («Skatteetaten ledes av Skattedirektoratet», lest fra den andre siden «leder»).
/// <para>
/// <b>Hvorfor <c>ledes_av</c>.</b> Kanttypen finnes i startsettet (docs/33 §4.3, R er struktur uten myndighet: eierskap, ledelse, sekretariat …), og
/// den sier det prosjekteieren avgjorde. G <c>del_av</c> sier at hovedkontoret er en del av etaten, men ikke at det leder den;
/// <c>administrativt_underordnet</c> brukes mellom virksomheten og departementet. Instruksjonsmyndighet er K <c>instruksjon</c> og krever hjemmel.
/// </para>
/// <para>
/// Hvem hver side er hos oss: <see cref="FdbIdentitet"/> (A1–A3, B1, B2, C1–C9), med B2 tillatt: begge sidene skal være aktører, også når
/// hovedkontoret ikke har et aktivt orgnr (Skattedirektoratet). Alt nytt er <c>maskinelt_foreslatt</c> med <c>oppdagelses_kilde =
/// monster:fdb-etat-hovedkontor</c>. Kanten er eksternt dokumentert (register, sekundær) med Sikts sitering: Forvaltningsdatabasen er aldri hjemmel
/// (CLAUDE.md §24), og vedtaket som legger etaten under direktoratet, er ikke søkt.
/// </para>
/// <para>
/// <b>Eksisterende kanter flyttes ikke.</b> Hvilken av de to aktørene en lov kobles til, avgjøres av vedtaket (§6, juristens merknad: Skatteetaten er
/// ikke Skattedirektoratet). Det eneste som flyttes, er koblingen til hovedkontorets enhet i <c>virksomhet_eksterne_referanser</c> når den er et
/// maskinelt forslag fra <see cref="ForvaltningsdatabaseStatligeTjeneste"/> og peker på etaten: den sa at etaten og hovedkontoret var én aktør.
/// </para>
/// <para>
/// <b>Organiseringen i Forvaltningsdatabasen</b> (prosjekteierens føring 2026-12-10: de organisatoriske relasjonene følger Forvaltningsdatabasens
/// overordnede og underordnede enheter, ikke vår eller juristens vurdering; loven avgjør bare kompetansen). Hovedkontoret er en enhet i etaten, så
/// det får G <c>del_av</c> etaten (docs/33 §4.3: <c>enhet_i</c>), og en ny etat får R <c>administrativt_underordnet</c> departementet, som er etatens
/// nærmeste overordnede. Er begge sidene samme aktør hos oss, deles de når navnene skiller dem (<see cref="Deling"/>, E7 og E8).
/// </para>
/// Tørrkjøring er standard; idempotent.
/// </summary>
public sealed class ForvaltningsdatabaseEtatHovedkontorTjeneste(RegelIdeDbContext db, ForvaltningsdatabaseKlient fdb, BrregKlient brreg,
    StrukturkantTjeneste strukturkanter)
{
    public const string OppdagelsesKilde = "monster:fdb-etat-hovedkontor";
    public const string LedesAv = "ledes_av";
    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-10, docs/37 §11.6 punkt 3";

    public static readonly IReadOnlyDictionary<string, string> Regeltekster = new Dictionary<string, string>
    {
        ["E1"] = "Skrives: begge sidene er eller blir aktører (a eller b), og de er to ulike aktører. R ledes_av fra etaten til hovedkontoret.",
        ["E2"] = "Ikke skrevet: etaten og hovedkontoret har samme orgnr i Forvaltningsdatabasen. Registeret skiller dem ikke.",
        ["E3"] = "Ikke skrevet: etaten har flere hovedkontor.",
        ["E4"] = "Ikke skrevet: en av sidene er tvetydig (c).",
        ["E5"] = "Én aktør, koblet til begge enhetene: begge sidene er samme aktør hos oss (hovedkontoret er bare en underenhet av etatens aktør i "
            + "Enhetsregisteret, eller den ene siden er ingen enhet der), og navnene skiller dem ikke: Forvaltningsdatabasen gir begge samme navn, eller "
            + "hovedkontoret heter «… hovedkontor(et)» eller «… sentralt». Ingen ledes_av (prosjekteierens avgjørelse 2026-12-11).",
        ["E7"] = "Delt (organiseringen i Forvaltningsdatabasen): begge sidene er samme aktør, aktøren har etatens navn, og hovedkontoret har et eget navn. "
            + "Hovedkontoret blir ny aktør uten orgnr, og paret skrives som E1.",
        ["E8"] = "Delt (organiseringen i Forvaltningsdatabasen): begge sidene er samme aktør, aktøren har hovedkontorets navn, og etaten har et eget navn. "
            + "Etaten blir ny aktør uten orgnr, og paret skrives som E1.",
        ["A0"] = "a: enheten er koblet til aktøren av denne tjenesten (eller koblingen er godkjent). En deling fra en tidligere kjøring står seg.",
        ["E6"] = "Ikke skrevet: kanten ledes_av mellom de to aktørene er avvist før. Et avvist forslag foreslås ikke på nytt.",
        ["E9"] = "Delt (prosjekteierens avgjørelse 2026-12-11): to hovedenheter med samme navn i Enhetsregisteret. Siden uten aktør blir ny aktør med sitt "
            + "eget orgnr, aktøren som står, får typen i navnet («Tolletaten (hovedkontor)»), og paret skrives som E1.",
    };

    /// <summary>
    /// Hvilken side som deles ut når begge sidene er samme aktør (E7, E8), eller null (E5). <paramref name="aktorNavn"/> er aktørens registernavn og
    /// navneformer. Navnene avgjør, fordi aktøren hos oss er den lovene og navneformene knytter seg til: har aktøren etatens navn og ikke
    /// hovedkontorets, blir hovedkontoret ny aktør («Statens vegvesen» og «Vegdirektoratet»); har den hovedkontorets navn og ikke etatens, blir
    /// etaten ny aktør (aktøren «Barne-, ungdoms- og familiedirektoratet» og etaten «Barne-, ungdoms- og familieetaten»). Ingen deling når
    /// Forvaltningsdatabasen gir begge samme navn, når hovedkontoret heter «… hovedkontor(et)» eller «… sentralt», eller når navnet foran
    /// « - »/« – » er etatens.
    /// </summary>
    public static string? Deling(string etatNavn, string hovedkontorNavn, IReadOnlyList<string> aktorNavn)
    {
        var navn = aktorNavn.Select(FdbStatligeRegler.Nokkel).ToHashSet();
        var e = FdbStatligeRegler.Nokkel(etatNavn);
        var h = FdbStatligeRegler.Nokkel(hovedkontorNavn);
        var hForan = System.Text.RegularExpressions.Regex.Split(h, @"\s+[-–]\s+")[0];
        if (e == h || hForan == e || System.Text.RegularExpressions.Regex.IsMatch(h, @"\b(?:hovedkontor|hovedkontoret|sentralt)\b")) return null;
        var etatKjent = navn.Contains(e);
        var hovedkontorKjent = navn.Contains(h) || navn.Contains(hForan);
        return etatKjent && !hovedkontorKjent ? "hovedkontor" : hovedkontorKjent && !etatKjent ? "etat" : null;
    }

    public async Task<FdbEtatHovedkontorRapport> KjorAsync(bool skriv, string bruker, DateOnly? dato = null, CancellationToken ct = default)
    {
        var d = dato ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var tabell = await fdb.TabellAsync(d, FdbStatligeRegler.Forvaltningsorgan, [FdbStatligeRegler.Nasjonal, FdbStatligeRegler.Etat, FdbStatligeRegler.Hovedkontor], ct);
        var rader = tabell.Data;
        var sitering = tabell.Sitering;
        var grunndata = new Dictionary<int, FdbGrunndata>();
        foreach (var r in rader.Where(r => r.Grunnenhet is FdbStatligeRegler.Etat or FdbStatligeRegler.Hovedkontor))
        {
            if (await fdb.GrunndataAsync(r.Id, ct) is { } g) grunndata[r.Id] = g.Data;
        }
        var par = FdbStatligeRegler.Velg(rader, grunndata).Med.Where(v => v.Hovedkontor.Count > 0).ToList();

        var katalog = await FdbSkriving.LesKatalogAsync(db, ct);
        FdbVirksomhet Side(FdbTabellrad r, string ge) => new(r.Id, r.Navn, r.Kortnavn, ge, r.Tilknytningsform, r.DepartementId, r.Departement, r.Orgnr, []);
        var sider = par.Where(p => p.Hovedkontor.Count == 1)
            .SelectMany(p => new[] { Side(rader.Single(r => r.Id == p.Id), "etat"), Side(p.Hovedkontor[0], "hovedkontor") }).ToList();
        var forste = FdbStatligeRegler.Avstem(sider, rader, katalog);
        var oppslag = new Dictionary<int, FdbRegisteroppslag>();
        // [Prosjekteierens avgjørelse 2026-12-11] Alle orgnr enheten har i Forvaltningsdatabasen, ikke bare det første i uttaket: hovedkontoret til
        // Kystverket har 974713616 (underenheten KYSTVERKET ÅLESUND) og 970237372 (slettet 2014).
        IReadOnlyList<string> AlleOrgnr(FdbVirksomhet v) => v.AlleOrgnr.Concat(grunndata.TryGetValue(v.Id, out var g)
            ? g.Organisasjonsnumre.Select(o => o.ToString(System.Globalization.CultureInfo.InvariantCulture)) : []).Distinct().ToList();
        foreach (var a in forste.Where(FdbIdentitet.TrengerOppslag)) oppslag[a.Enhet.Id] = await FdbIdentitet.SlaOppAsync(brreg, AlleOrgnr(a.Enhet), ct);
        // C1 og C6 gjelder ikke mellom de to sidene i samme par: at etaten og hovedkontoret treffer samme aktør, er E5.
        var avstemt = FdbIdentitet.Fullfor(forste, katalog, oppslag, utenOrgnrTillatt: true).ToDictionary(a => a.Enhet.Id);
        static Guid? Treff(FdbAvstemming x) => x.AktorId ?? x.TrefferAktorId;
        var treff = avstemt.Values.Select(Treff).OfType<Guid>().GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var navnPerAktor = katalog.ToDictionary(k => k.Id);

        var perOrgnr = katalog.Where(k => k.Orgnr is not null).ToLookup(k => k.Orgnr!);
        bool NavnPa(Guid aktor, string navn) =>
            navnPerAktor.TryGetValue(aktor, out var k) && k.Navn.Any(n => FdbStatligeRegler.Nokkel(n) == FdbStatligeRegler.Nokkel(navn));
        // Siden (c, navnet treffer den andre sidens aktør) er ingen enhet i Enhetsregisteret: samme aktør som den andre siden.
        FdbAvstemming UtenEgenEnhet(FdbAvstemming x, FdbTabellrad rad, FdbAvstemming andre)
        {
            if (x.Utfall != "c" || x.Regel != "C3" || andre.Utfall != "a" || andre.AktorId is not { } a || !NavnPa(a, rad.Navn)) return x;
            var ingen = x.Enhet.AlleOrgnr.Count == 0 || oppslag.TryGetValue(rad.Id, out var o) && o.Feil is null && o.AktiveHovedenheter.Count == 0
                && o.Underenheter.Count == 0;
            return ingen ? x with { Utfall = "a", Regel = "A2", AktorId = a, Aktor = andre.Aktor, Grunn = $"enheten er ingen enhet i Enhetsregisteret, og navnet er "
                + $"{andre.Aktor}, som er den andre siden ({x.Grunn})" } : x;
        }
        // Siden (C3: navnet treffer den andre sidens aktør) har én aktiv hovedenhet med samme registernavn som aktøren, og den har ingen aktør:
        // B1 med det orgnr. Null når regelen ikke gjelder.
        FdbAvstemming? ToHovedenheter(FdbAvstemming x, FdbAvstemming andre)
        {
            if (x.Regel != "C3" || andre.Utfall != "a" || andre.AktorId is not { } a || !navnPerAktor.TryGetValue(a, out var k) || k.Orgnr is null
                || !NavnPa(a, x.Enhet.Navn) || !oppslag.TryGetValue(x.Enhet.Id, out var o) || o.Feil is not null) return null;
            var nye = o.AktiveHovedenheter.Where(h => !perOrgnr.Contains(h.Organisasjonsnummer)).ToList();
            return nye.Count == 1 && o.AktiveHovedenheter.Count == 1 && FdbStatligeRegler.Nokkel(nye[0].Navn) == FdbStatligeRegler.Nokkel(k.Navn[0])
                ? x with { Utfall = "b", Regel = "B1", AktorId = null, Aktor = null, NyttOrgnr = nye[0].Organisasjonsnummer,
                    Grunn = $"aktiv hovedenhet {nye[0].Organisasjonsnummer} {nye[0].Navn}, samme registernavn som {k.Visningsnavn} ({k.Orgnr}) (E9)" }
                : null;
        }

        var skrivinger = new List<string>();
        var ikkeGjort = new List<string>();
        var rapport = new List<FdbEtatpar>();
        await using var tx = skriv ? await db.Database.BeginTransactionAsync(ct) : null;
        foreach (var p in par)
        {
            var etatRad = rader.Single(r => r.Id == p.Id);
            if (p.Hovedkontor.Count != 1)
            {
                rapport.Add(new(Tom(etatRad), Tom(p.Hovedkontor[0]), p.Departement, "E3", $"{p.Hovedkontor.Count} hovedkontor", null));
                continue;
            }
            var hkRad = p.Hovedkontor[0];
            var (e0, h0) = (avstemt[etatRad.Id], avstemt[hkRad.Id]);
            // C6 bare mellom de to sidene i paret betyr at begge er samme aktør hos oss (E5 eller deling), ikke at enheten er tvetydig.
            FdbAvstemming IParet(FdbAvstemming x) => x.Regel == "C6" && x.TrefferAktorId is { } t && treff[t] == new[] { e0, h0 }.Count(y => Treff(y) == t)
                ? x with { Utfall = "a", AktorId = t, Aktor = navnPerAktor[t].Visningsnavn, Grunn = $"samme aktør som den andre siden ({x.Grunn})" }
                : x;
            // A0: en kobling som denne tjenesten har skrevet (eller et menneske har godkjent), står seg. Slik blir en deling stående i neste kjøring.
            async Task<FdbAvstemming> A0Async(FdbAvstemming x) => await FdbSkriving.KobletAktorAsync(db, x.Enhet.Id, ct, sikreFra: OppdagelsesKilde) is { } k
                ? x with { Utfall = "a", Regel = "A0", AktorId = k.Id, Aktor = k.Navn, Grunn = "enheten er koblet til aktøren", TrefferAktorId = null }
                : IParet(x);
            var (e, h) = (await A0Async(e0), await A0Async(h0));
            // Hovedkontorets orgnr er en underenhet av etatens aktør, men med et annet navn (C7): da er det samme aktør hos oss, og navnene avgjør
            // om de deles (Arbeids- og velferdsdirektoratet under ARBEIDS- OG VELFERDSETATEN).
            // [Prosjekteierens avgjørelse 2026-12-11] Også når navnet treffer aktøren, men orgnr er ulike (C3): NIBIO ÅS under NIBIO, KYSTVERKET ÅLESUND
            // under KYSTVERKET. Hovedkontoret er da bare en underenhet, og paret er én aktør, koblet til begge (E5), med mindre navnene skiller dem.
            if (h.Regel is "C7" or "C3" && e.Utfall == "a" && e.AktorId is { } ea && navnPerAktor.TryGetValue(ea, out var ek) && ek.Orgnr is { } eo
                && oppslag.TryGetValue(hkRad.Id, out var ho) && ho.AktiveHovedenheter.Count == 0 && ho.Underenheter.Count > 0
                && ho.Underenheter.All(u => u.Hovedenhet == eo))
            {
                h = h with { Utfall = "a", AktorId = ea, Aktor = ek.Visningsnavn, Grunn = $"hovedkontoret er bare en underenhet av {eo} {ek.Visningsnavn} i "
                    + $"Enhetsregisteret: {string.Join(", ", ho.Underenheter.Select(u => $"{u.Orgnr} {u.Navn}"))} ({h.Grunn})" };
            }
            // [Prosjekteierens avgjørelse 2026-12-11] Den ene siden er ingen enhet i Enhetsregisteret (uten orgnr, eller bare slettede), og navnet er
            // aktøren til den andre siden: samme aktør (Hovedredningssentralen, der etaten ikke har orgnr).
            (e, h) = (UtenEgenEnhet(e, etatRad, h), UtenEgenEnhet(h, hkRad, e));
            string regel, grunn;
            // [Prosjekteierens avgjørelse 2026-12-11] To hovedenheter med samme navn i Enhetsregisteret (TOLLETATEN 880455702 og TOLLETATEN 974761343):
            // siden uten aktør blir ny aktør med sitt eget orgnr (E9), og aktøren som står, får typen i navnet (NavneformSkilleAsync).
            var (e9, h9) = (ToHovedenheter(e, h), ToHovedenheter(h, e));
            if (etatRad.Orgnr is not null && etatRad.Orgnr == hkRad.Orgnr) (regel, grunn) = ("E2", $"begge har orgnr {etatRad.Orgnr}");
            else if (e9 is not null || h9 is not null)
            {
                (e, h) = (e9 ?? e, h9 ?? h);
                var (ny, star) = e9 is not null ? (e, h) : (h, e);
                (regel, grunn) = ("E9", $"to hovedenheter med samme navn i Enhetsregisteret: {star.Aktor} har {navnPerAktor[star.AktorId!.Value].Orgnr}, og "
                    + $"{ny.Enhet.Navn} har {ny.NyttOrgnr}, som ingen aktør har. {ny.Enhet.Navn} blir ny aktør med sitt orgnr");
            }
            else if (e.Utfall == "c" || h.Utfall == "c") (regel, grunn) = ("E4", $"etaten {e.Regel}, hovedkontoret {h.Regel}");
            else if (e.AktorId is { } samme && samme == h.AktorId)
            {
                var hvem = oppslag.TryGetValue(hkRad.Id, out var o) && o.Underenheter.Count > 0
                    ? $"hovedkontorets orgnr {o.Underenheter[0].Orgnr} er underenhet av {o.Underenheter[0].Hovedenhet} i Enhetsregisteret" : "orgnr eller navn";
                switch (Deling(etatRad.Navn, hkRad.Navn, navnPerAktor.TryGetValue(samme, out var ka) ? ka.Navn : []))
                {
                    case "hovedkontor":
                        (regel, grunn) = ("E7", $"begge sidene er {e.Aktor} ({hvem}). Aktøren har etatens navn, og hovedkontoret har et eget navn, så hovedkontoret blir ny aktør");
                        h = h with { Utfall = "b", Regel = "B2", AktorId = null, Aktor = null, Grunn = "delt fra etaten etter organiseringen i Forvaltningsdatabasen (E7)" };
                        break;
                    case "etat":
                        (regel, grunn) = ("E8", $"begge sidene er {e.Aktor} ({hvem}). Aktøren har hovedkontorets navn, og etaten har et eget navn, så etaten blir ny aktør");
                        e = e with { Utfall = "b", Regel = "B2", AktorId = null, Aktor = null, Grunn = "delt fra hovedkontoret etter organiseringen i Forvaltningsdatabasen (E8)" };
                        break;
                    default:
                        (regel, grunn) = ("E5", $"begge sidene er {e.Aktor} ({hvem}), og navnene skiller dem ikke");
                        break;
                }
            }
            else (regel, grunn) = ("E1", $"etaten {e.Regel}, hovedkontoret {h.Regel}");

            Guid? kantId = null;
            if (regel == "E5" && e.AktorId is { } en)
            {
                // [Prosjekteierens avgjørelse 2026-12-11] Én aktør, koblet til begge enhetene i Forvaltningsdatabasen. Koblingen som finnes, står.
                await KoblAsync(en, etatRad, "etat", e, p.Departement, sitering, skriv, bruker, skrivinger, ikkeGjort, null, ct);
                await KoblAsync(en, hkRad, "hovedkontor", h, p.Departement, sitering, skriv, bruker, skrivinger, ikkeGjort, null, ct);
            }
            if (regel is "E1" or "E7" or "E8" or "E9")
            {
                if (regel == "E9")
                {
                    var (star, starRad, type) = e.Utfall == "a" ? (e, etatRad, "etat") : (h, hkRad, "hovedkontor");
                    await NavneformSkilleAsync(star.AktorId!.Value, starRad, type, skriv, bruker, skrivinger, ct);
                }
                var etatId = await AktorAsync(e, etatRad, sitering, skriv, bruker, skrivinger, ikkeGjort, ct);
                var hkId = await AktorAsync(h, hkRad, sitering, skriv, bruker, skrivinger, ikkeGjort, ct);
                if (etatId is { } ei) await KoblAsync(ei, etatRad, "etat", e, p.Departement, sitering, skriv, bruker, skrivinger, ikkeGjort, hkId, ct);
                if (hkId is { } hi) await KoblAsync(hi, hkRad, "hovedkontor", h, p.Departement, sitering, skriv, bruker, skrivinger, ikkeGjort, etatId, ct);
                var etatNavn = e.Aktor ?? etatRad.Navn;
                var hkNavn = h.Aktor ?? hkRad.Navn;
                // [Prosjekteierens avgjørelse 2026-12-11] Domstolsetaten følger organiseringen, men kantene får merknaden om domstolenes uavhengighet.
                var merknad = FdbSkriving.DomstolsmerknadFor(etatRad.Id, hkRad.Id);
                // [Prosjekteierens føring 2026-12-10] Organiseringen i Forvaltningsdatabasen: etaten står under departementet, og hovedkontoret er en enhet i
                // etaten. En ny etat får R administrativt_underordnet til departementet, og hovedkontoret får G del_av etaten.
                if (e.Utfall == "b")
                {
                    var dep = await FdbSkriving.FinnDepartementAsync(db, p.Departement, ct);
                    if (dep is null) ikkeGjort.Add($"{etatRad.Navn}: fant ikke departementet «{p.Departement}» som én aktiv aktør, så R administrativt_underordnet skrives ikke");
                    else await FdbSkriving.KantAsync(db, strukturkanter, Strukturkanter.Relasjon, "administrativt_underordnet", etatId, etatNavn, dep.Value.Id,
                        dep.Value.Navn, $"Forvaltningsdatabasen: etaten {etatRad.Id} «{etatRad.Navn}» (grunnenhet 10, tilknytningsform {etatRad.Tilknytningsform}) har "
                            + $"departementet {p.Departement} som nærmeste overordnede. {sitering}", etatRad.Id,
                        $"Maskinelt forslag ({Avgjorelse}; organiseringen i Forvaltningsdatabasen, prosjekteierens føring 2026-12-10). Det er ikke hjemmel.",
                        OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct, ettOverordnet: true, kommentar: merknad);
                }
                await FdbSkriving.KantAsync(db, strukturkanter, Strukturkanter.Organtilhorighet, "del_av", hkId, hkNavn, etatId, etatNavn,
                    $"Forvaltningsdatabasen: enhet {hkRad.Id} «{hkRad.Navn}» er hovedkontor (grunnenhet 11) med etaten {etatRad.Id} «{etatRad.Navn}» som nærmeste "
                        + $"overordnede. {sitering}", hkRad.Id,
                    $"Maskinelt forslag ({Avgjorelse}; organiseringen i Forvaltningsdatabasen, prosjekteierens føring 2026-12-10): hovedkontoret er en enhet i "
                        + "etaten (docs/33 §4.3: enhet_i er G del_av). Det er ikke hjemmel.",
                    OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct, kommentar: merknad);
                var tidligere = etatId is { } a1 && hkId is { } a2
                    ? await strukturkanter.GjeldendeInklAvviste.Where(k => k.Kategori == Strukturkanter.Relasjon && k.Typekode == LedesAv
                        && k.FraVirksomhetId == a1 && k.TilVirksomhetId == a2).OrderBy(k => k.Status == Strukturkanter.Avvist ? 1 : 0).FirstOrDefaultAsync(ct)
                    : null;
                if (tidligere?.Status == Strukturkanter.Avvist) (regel, grunn, kantId) = ("E6", "kanten er avvist før", tidligere.Id);
                else if (tidligere is not null) kantId = tidligere.Id;
                else
                {
                    skrivinger.Add($"R ledes_av: {etatNavn} → {hkNavn}" + (merknad is null ? "" : " (med merknad)"));
                    if (skriv && etatId is not null && hkId is not null)
                    {
                        var tekst = $"Forvaltningsdatabasen: enhet {hkRad.Id} «{hkRad.Navn}» er hovedkontor (grunnenhet 11) for etaten {etatRad.Id} «{etatRad.Navn}» "
                            + $"(grunnenhet 10, nærmeste overordnede er departementet {p.Departement ?? "?"}). {sitering}";
                        kantId = (await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Relasjon, LedesAv, Kantnode.Virksomhet(etatId.Value),
                            Kantnode.Virksomhet(hkId.Value), KildeUtenforKorpusTekst: tekst, KildeUtenforKorpusLenke: ForvaltningsdatabaseKlient.Lenke(hkRad.Id),
                            Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde, KildeUtenforKorpusType: Strukturkanter.Register,
                            KildeUtenforKorpusDokumentasjon: Strukturkanter.Sekundaer, Kunnskapsstatus: Strukturkanter.EksterntDokumentert,
                            Begrunnelse: $"Maskinelt forslag ({Avgjorelse}): etaten og hovedkontoret er to aktører, og direktoratet leder etaten. "
                                + "Forvaltningsdatabasen oppgir hovedkontoret som enhet i etaten. Det er ikke hjemmel; vedtaket som legger ledelsen av etaten "
                                + "til direktoratet, er ikke søkt. Lovkoblingene til de to aktørene er ikke flyttet: hvilken av dem en lov gjelder, avgjøres av "
                                + "vedtaket (docs/37 §6).", Kommentar: merknad), bruker, ct)).Kant.Id;
                    }
                }
            }
            rapport.Add(new(Del(e), Del(h), p.Departement, regel, grunn, kantId));
        }
        if (skriv) await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);

        var tall = new Dictionary<string, int>
        {
            ["rader i uttaket"] = rader.Count,
            ["etater med hovedkontor"] = par.Count,
            ["sider a"] = rapport.Sum(r => (r.Etat.Utfall == "a" ? 1 : 0) + (r.Hovedkontor.Utfall == "a" ? 1 : 0)),
            ["sider b"] = rapport.Sum(r => (r.Etat.Utfall == "b" ? 1 : 0) + (r.Hovedkontor.Utfall == "b" ? 1 : 0)),
            ["sider c"] = rapport.Sum(r => (r.Etat.Utfall == "c" ? 1 : 0) + (r.Hovedkontor.Utfall == "c" ? 1 : 0)),
        };
        foreach (var k in Regeltekster.Keys.Where(k => k[0] == 'E')) tall["par " + k] = rapport.Count(r => r.Regel == k);
        var regler = Regeltekster.Concat(FdbStatligeRegler.Regeltekster.Where(r => r.Key[0] is 'A' or 'B' or 'C')).Concat(FdbIdentitet.Regeltekster)
            .ToDictionary(x => x.Key, x => x.Value);
        return new FdbEtatHovedkontorRapport(skriv, d.ToString("yyyy-MM-dd"),
            $"Forvaltningsdatabasen (Sikt), åpne oppslag: uttaket bak siden «Lag tabell» ({ForvaltningsdatabaseKlient.Nettsted}tabell, /api/v1/tabell) og "
            + "/api/v1/enheter/{id} for etater og hovedkontor. Enhetsregisteret for orgnr.",
            sitering, ForvaltningsdatabaseKlient.Forbehold, regler, tall, rapport.OrderBy(r => r.Regel).ThenBy(r => r.Etat.Navn).ToList(), skrivinger, ikkeGjort);

        static FdbParside Tom(FdbTabellrad r) => new(r.Id, r.Navn, r.Orgnr is null ? [] : [r.Orgnr], "", "", null, null, "", ForvaltningsdatabaseKlient.Lenke(r.Id));
        static FdbParside Del(FdbAvstemming a) => new(a.Enhet.Id, a.Enhet.Navn, a.Enhet.AlleOrgnr, a.Utfall, a.Regel, a.AktorId, a.Aktor, a.Grunn,
            ForvaltningsdatabaseKlient.Lenke(a.Enhet.Id));
    }

    /// <summary>
    /// [Prosjekteierens avgjørelse 2026-12-11] E9: aktøren som står, får typen i navnet, så de to aktørene skilles («Tolletaten» blir «Tolletaten
    /// (hovedkontor)», og den nye aktøren for etaten får «Tolletaten»). Typen er grunnenheten i Forvaltningsdatabasen (10 etat, 11 hovedkontor).
    /// Navneformen beholder id-en, så lovkoblingene og taggene som peker på den, står (§6). Den blir et maskinelt forslag med en proveniensrad.
    /// </summary>
    private async Task NavneformSkilleAsync(Guid aktorId, FdbTabellrad rad, string type, bool skriv, string bruker, List<string> skrivinger, CancellationToken ct)
    {
        var nokkel = FdbStatligeRegler.Nokkel(rad.Navn);
        var former = (await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == aktorId && b.Entitetsstatus == "gjeldende"
                && b.Navneformgrunn != VirksomhetsbegrepTjeneste.Generisk && b.Godkjenning != Strukturkanter.Avvist).ToListAsync(ct))
            .Where(b => FdbStatligeRegler.Nokkel(b.Term) == nokkel).ToList();
        foreach (var nf in former)
        {
            var ny = $"{rad.Navn.Trim()} ({type})";
            skrivinger.Add($"navneform «{nf.Term}» → «{ny}» (FDB {rad.Id}, {type})");
            if (!skriv) continue;
            nf.Term = ny;
            nf.Godkjenning = Strukturkanter.MaskineltForeslatt;
            nf.Begrunnelse = $"Maskinelt forslag (prosjekteierens avgjørelse 2026-12-11, docs/37 §11.14): Forvaltningsdatabasen og Enhetsregisteret har to "
                + $"enheter med navnet «{rad.Navn.Trim()}», etaten og hovedkontoret. Denne aktøren er {(type == "etat" ? "etaten" : "hovedkontoret")} (FDB {rad.Id}), og typen står i navnet så de "
                + "to skilles. " + nf.Begrunnelse;
            db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", nf.Id, virksomhetId: null, "endret", bruker));
        }
        if (skriv) await db.SaveChangesAsync(ct);
    }

    /// <summary>Aktøren for én side: den som finnes (a), eller en ny (B1 med orgnr fra Enhetsregisteret, B2 uten orgnr). Null i en tørrkjøring for b.</summary>
    private async Task<Guid?> AktorAsync(FdbAvstemming a, FdbTabellrad rad, string sitering, bool skriv, string bruker, List<string> skrivinger,
        List<string> ikkeGjort, CancellationToken ct)
    {
        if (a.AktorId is { } finnes) return finnes;
        var fdbTekst = $"Forvaltningsdatabasen: enhet {rad.Id} «{rad.Navn}» (grunnenhet {rad.Grunnenhet}, tilknytningsform {rad.Tilknytningsform}), aktiv, "
            + $"overordnet departement {rad.Departement ?? "?"}, orgnr {rad.Orgnr ?? "ingen"}. {sitering}";
        BrregEnhet? e = null;
        if (a.Regel == "B1")
        {
            if (await db.Virksomheter.AnyAsync(x => x.Organisasjonsnummer == a.NyttOrgnr, ct)) { ikkeGjort.Add($"{rad.Navn}: orgnr {a.NyttOrgnr} finnes alt"); return null; }
            skrivinger.Add($"ny aktør: {a.NyttOrgnr} (FDB {rad.Id} {rad.Navn})");
            if (skriv)
            {
                (e, var feil) = await brreg.HentHovedenhetMedFeilAsync(a.NyttOrgnr!, ct);
                if (e is null) { ikkeGjort.Add($"{rad.Navn}: Enhetsregisteret svarte ikke ({feil})"); return null; }
            }
        }
        else skrivinger.Add($"ny aktør uten orgnr: «{rad.Navn}» (FDB {rad.Id}, {a.Grunn})");
        skrivinger.Add(await FdbSkriving.NavneformTekstAsync(db, rad.Navn, ct));
        if (!skriv) return null;
        return (await FdbSkriving.OpprettAktorAsync(db, e, rad.Navn, rad.Id, fdbTekst, OppdagelsesKilde, Avgjorelse, bruker, ct)).Id;
    }

    /// <summary>Koblingen fra aktøren til enheten. En kobling som peker på den andre siden i paret (<paramref name="andreId"/>), flyttes når den er et
    /// maskinelt forslag fra <see cref="ForvaltningsdatabaseStatligeTjeneste"/> (den slo etaten og hovedkontoret sammen); ellers rapporteres den.</summary>
    private async Task KoblAsync(Guid aktorId, FdbTabellrad rad, string ge, FdbAvstemming a, string? departement, string sitering, bool skriv, string bruker,
        List<string> skrivinger, List<string> ikkeGjort, Guid? andreId, CancellationToken ct)
    {
        var eid = rad.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var regel = a.Regel switch { "A2" => "navn", _ => a.Utfall == "b" ? "ny" : "orgnr" };
        var gammel = await db.VirksomhetEksterneReferanser.FirstOrDefaultAsync(x => x.Kilde == FdbSkriving.Kilde && x.EksternId == eid, ct);
        if (gammel is not null && andreId is not null && gammel.VirksomhetId == andreId && gammel.VirksomhetId != aktorId
            && gammel.OppdagelsesKilde == ForvaltningsdatabaseStatligeTjeneste.OppdagelsesKilde && gammel.Godkjenning == Strukturkanter.MaskineltForeslatt)
        {
            skrivinger.Add($"kobling flyttet: {rad.Navn} ({rad.Id}) fra {(ge == "etat" ? "hovedkontoret" : "etaten")} til {(a.AktorId is { } id ? $"aktør {id}" : "ny aktør")} ({regel})");
            if (!skriv) return;
            gammel.VirksomhetId = aktorId;
            gammel.Koblingsregel = regel;
            gammel.OppdagelsesKilde = OppdagelsesKilde;
            gammel.Sitering = $"Forvaltningsdatabasen: enhet {rad.Id} «{rad.Navn}», grunnenhet {ge}, tilknytningsform {rad.Tilknytningsform?.ToString() ?? "?"}, "
                + $"overordnet departement {departement ?? "?"}. Flyttet fra {(ge == "etat" ? "hovedkontoret" : "etaten")} ({Avgjorelse}). {sitering}";
            return;
        }
        await FdbSkriving.KoblAsync(db, aktorId, [new FdbSkriving.Enhetsledd(rad.Id, rad.Navn, ge, rad.Tilknytningsform)], departement, regel, sitering,
            OppdagelsesKilde, skriv, bruker, skrivinger, ikkeGjort, ct);
    }
}

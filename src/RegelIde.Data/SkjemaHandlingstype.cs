using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, handlingstype-runden 2027-01-02, docs/40 §16] Prosjekteierens modell: en tjeneste består av hendelser eller handlinger (søke, melde,
/// rapportere, endre, si opp, klage), og de realiseres ofte av skjema. Importene la alle skjema-handlingene inn med handlingstypen «annet»
/// (<see cref="EksternTjenestelisteHandlingSeed"/> punkt (e), <see cref="AltinnHandlingImport"/>), fordi kildene ikke har noe felt å klassifisere
/// fra. Denne klassen setter handlingstypen og <c>utfort_av</c> fra tittelen, i tre lag:
/// <list type="number">
/// <item><b>Utelatelse</b>: skjema som ikke er en handling i en tjeneste (interne skjema, høringer, evalueringer, «Mine skjema»), etter
/// utelatelsesreglene i tildelingen (docs/41 §4). De får ingen handlingstype, men en rad med utfallet <c>ikke_handling</c>.</item>
/// <item><b>Mønstrene</b> (<c>data/fasit/skjema/handlingstype/monstre.json</c>): første treff i rekkefølgen, deterministisk, med nynorsk.</item>
/// <item><b>KI</b> for resten. Svarene lagres i <c>handlingstype/ki-utdata/&lt;kilde&gt;/</c>, så en kjøring mot den delte basen ikke kaller KI.</item>
/// </list>
/// Sikkerheten avgjøres per spor (mønster eller KI, per målegruppe), ikke per handling: sporet er sikkert når målingen i <c>maling.json</c>
/// har presisjon ≥ 0,9 og nedre Wilson-grense ≥ 0,8 (prosjekteierens avgjørelse 2027-01-02). Et mønster som er endret etter målingen, står som
/// usikkert til det er målt på nytt.
/// <para>
/// Den stabile formen andre leser (docs/40 §16): <see cref="SkjemakoblingEntitet"/> med <c>lag</c> = <c>handlingstype</c> (nøkkel = typen, eller
/// <c>ingen</c> med utfallet <c>ikke_handling</c>) og <c>lag</c> = <c>utfort_av</c> (nøkkel = soker, forvaltning eller tredjepart). Bare de sikre
/// skrives også på selve handlingen (<see cref="HandlingEntitet.Handlingstype"/>, <see cref="HandlingEntitet.UtfortAv"/>).
/// </para>
/// </summary>
public sealed class SkjemaHandlingstypeTjeneste(RegelIdeDbContext db)
{
    public const string LagHandlingstype = "handlingstype", LagUtfortAv = "utfort_av";
    public const string UtfallHandlingstype = "handlingstype", UtfallUtfortAv = "utfort_av", UtfallIkkeHandling = "ikke_handling";
    public const string Ingen = "ingen";
    public const string SporKi = "ki";
    public const string KiSuffiks = ":handlingstype";
    /// <summary>Importens standardverdier. En handling med disse verdiene er ikke rørt av et menneske.</summary>
    public const string StandardType = "annet", StandardUtfortAv = "soker";

    public const string Bruk = "Handlingstypen for skjema-handlingene (docs/40 §16): utelatelse, mønstre på tittelen og KI for resten. Sikker når " +
        "sporet (mønster eller KI, per kilde) er målt over terskelen. Bare maskinelle forslag. Tørrkjøring er standard, ?skriv=true skriver; " +
        "idempotent. ?kiKall=true kaller KI for skjema uten lagret svar, ellers leses bare filene.";

    private const int Batch = 25;

    /// <summary>Endres instruksen, skal <c>promptversjon</c> i monstre.json økes, så de lagrede svarene ikke brukes om igjen.</summary>
    public const string Instruks = """
Du er en norsk forvaltningsjurist. En offentlig tjeneste består av handlinger, som å søke, melde, rapportere, endre, si opp og klage, og et digitalt skjema realiserer ofte én slik handling. Du får en liste over skjema fra en offentlig virksomhet. For hvert skjema avgjør du:

1. handling: true når skjemaet er en handling i en tjeneste til innbyggere eller virksomheter. false når skjemaet er internt for virksomheten (personal, ansatte, folkevalgte, IT, innkjøp, møter), en høringsuttalelse eller et innspill til en plan, en evaluering eller undersøkelse, en påmelding til kurs eller arrangement, en nominasjon til en pris, en generell henvendelse eller et kontaktskjema, en samleside, informasjon, en veileder eller en kalkulator, eller et testskjema.
2. handlingstype, bare når handling er true, én av:
   - "soke": søke om en ytelse, plass, tillatelse, bevilling, dispensasjon, fritak, tilskudd eller godkjenning.
   - "endre": endre en søknad, et vedtak, en plass, en bevilling eller opplysninger.
   - "si_opp": si opp eller melde seg ut av en tjeneste.
   - "melde": gi melding eller varsel, også etter meldeplikt og bekymringsmelding.
   - "registrere": registrere seg eller noe i et register.
   - "rapportere": pålagt eller periodisk rapportering, oppgaver, statistikk, regnskap og rapport om bruk av tilskudd.
   - "ettersende_dokumentasjon": sende vedlegg, erklæringer eller dokumentasjon til en sak.
   - "klage": klage på et vedtak eller en tjeneste.
   - "gi_samtykke", "trekke_samtykke", "be_om_innsyn".
   - "bestille": bestille en vare, en tjeneste, en time, et lokale eller et dokument.
   - "kontrolleres": skjema som brukes når myndigheten kontrollerer eller fører tilsyn.
   - "avslutte": avslutte en sak eller et forhold.
   - "annet": en handling som ikke passer i noen av typene.
3. utfort_av, bare når handling er true: "soker" (den som har retten eller plikten handlingen gjelder, også virksomheter og offentlige organer som rapporterer, og foresatte eller fullmektig på vegne av dem), "tredjepart" (en annen som handler om noen andre, for eksempel fastlegen som henviser, den som melder bekymring, eller en sakkyndig som gir en erklæring), "forvaltning" (myndigheten som behandler tjenesten, for eksempel når kommunen selv fyller ut skjemaet i saken) eller null når det ikke lar seg avgjøre.
4. konfidens: "hoy", "middels" eller "lav".
5. begrunnelse: én kort setning.

Se på navnet først, og bruk beskrivelsen og temaet når navnet ikke sier nok. Ikke gjett: er navnet bare et emne uten handling, og beskrivelsen ikke sier mer, velg den mest sannsynlige typen og sett konfidens "lav".
Svar bare med JSON, uten tekst rundt: {"skjema":[{"id":"S1","handling":true,"handlingstype":"soke","utfort_av":"soker","konfidens":"hoy","begrunnelse":"..."}]}
Svar for hvert skjema i lista, med samme id.
""";

    public async Task<HandlingstypeRapport> KjorAsync(string kilde, HandlingstypeKonfig konfig, string mappe, bool skriv, string brukernavn,
        IKiAgentKlient? ki, string modell, int parallelle = 4, int? kiMaks = null, CancellationToken ct = default, KiPris? pris = null)
    {
        if (!konfig.Kilder.TryGetValue(kilde, out var kildebeskrivelse))
            throw new ArgumentException($"Kilden «{kilde}» står ikke i monstre.json. Kjente: {string.Join(", ", konfig.Kilder.Keys)}.");
        var hull = new List<string>();
        var skjema = await new SkjemaAktorHjemmelTjeneste(db).LesSkjemaAsync(kilde, ct);
        var gruppe = konfig.Malegruppe(kilde);
        var lager = new SkjemaAktorHjemmelTjeneste.SkjemaKiLager(Path.Combine(mappe, "ki-utdata", kilde));

        // 1–2. Utelatelse og mønstre.
        var treff = skjema.ToDictionary(s => s.EksternKildeId, s => Handlingstyper.Monstertreff(konfig, s.Navn, s.Tema));
        var nokkel = skjema.ToDictionary(s => s.EksternKildeId, s => Handlingstyper.Innholdsnokkel(konfig.Promptversjon, s.Navn, s.Beskrivelse, s.Tema));

        // 3. KI for det unike innholdet uten treff.
        var unike = skjema.Where(s => treff[s.EksternKildeId] is null).GroupBy(s => nokkel[s.EksternKildeId]).Select(g => g.First()).ToList();
        var mangler = unike.Where(s => !lager.A.ContainsKey(nokkel[s.EksternKildeId])).ToList();
        int kall = 0; long inn = 0, ut = 0;
        var kostnad = new KiKostnadssum(pris);
        if (ki is not null && mangler.Count > 0)
        {
            var batcher = mangler.Chunk(Batch).ToList();
            if (kiMaks is { } m) batcher = batcher.Take(Math.Max(0, m)).ToList();
            var res = await SkjemaAktorHjemmelTjeneste.KjorBatcherAsync(batcher, b => ByggPrompt(kildebeskrivelse, b), Instruks, "skjema", ki, parallelle, ct);
            foreach (var (b, svar, usage, feil) in res)
            {
                kall++; inn += usage.Inn; ut += usage.Ut; kostnad.Legg(usage.Inn, usage.Ut, usage.Eur);
                if (feil is not null) { hull.Add($"KI feilet for {b.Length} skjema ({feil})."); continue; }
                for (var i = 0; i < b.Length; i++)
                {
                    var el = svar!.FirstOrDefault(x => (string?)x?["id"] == $"S{i + 1}");
                    if (el is null) { hull.Add($"KI svarte ikke for «{b[i].Navn}»."); continue; }
                    el["id"] = nokkel[b[i].EksternKildeId];
                    el["modell"] = modell;
                    lager.A[nokkel[b[i].EksternKildeId]] = el.DeepClone();
                }
                lager.LoggKall("A", b.Length, usage);
            }
            lager.Lagre();
        }

        // 4. Resultatet per skjema, med sikkerheten fra målingen av sporet.
        var resultater = new List<HandlingstypeResultat>();
        foreach (var s in skjema)
        {
            var k = nokkel[s.EksternKildeId];
            var handlinger = s.Utgivere.Select(u => u.HandlingId).ToList();
            var r = treff[s.EksternKildeId] is { } t
                ? Handlingstyper.FraMonster(konfig, gruppe, t)
                : Handlingstyper.FraKi(konfig, gruppe, lager.A.TryGetValue(k, out var el) ? el.Deserialize<KiHandlingstypesvar>() : null, modell);
            resultater.Add(r with
            {
                EksternKildeId = s.EksternKildeId, Navn = s.Navn, Beskrivelse = s.Beskrivelse, Tema = s.Tema, Url = s.Url, Nokkel = k, Handlinger = handlinger,
            });
        }

        // 5. Skrivingen.
        var skrevet = skriv ? await SkrivAsync(kilde, resultater, brukernavn, ct) : new HandlingstypeSkriving();
        var gjenstar = unike.Count(s => !lager.A.ContainsKey(nokkel[s.EksternKildeId]));
        if (gjenstar > 0) hull.Add($"{gjenstar} unike skjema uten mønstertreff har ikke noe lagret KI-svar; de står uten handlingstype (kjør med ?kiKall=true).");

        return new HandlingstypeRapport(kilde, gruppe, skriv, ki is not null, konfig.Versjon, konfig.Promptversjon, skjema.Count, skjema.Sum(s => s.Utgivere.Count),
            unike.Count, gjenstar,
            Fordeling(resultater, r => r.Handlingstype ?? (r.Utfall == UtfallIkkeHandling ? "(ikke handling)" : "(uten svar)")),
            Fordeling(resultater.Where(r => r.Sikkerhet == Skjemakoblinger.Sikker), r => r.Handlingstype ?? "(ikke handling)"),
            Fordeling(resultater, r => r.Spor),
            Fordeling(resultater, r => r.UtfortAv ?? "(ingen)"),
            kall, inn, ut, kostnad.Eur is { } eur ? Math.Round(eur, 4) : null, kall == 0 ? null : kostnad.Grunnlag, skrevet, hull, resultater);

        static Dictionary<string, int> Fordeling(IEnumerable<HandlingstypeResultat> rr, Func<HandlingstypeResultat, string> f) =>
            rr.GroupBy(f).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count());
    }

    private static string ByggPrompt(string kildebeskrivelse, SkjemaInn[] b)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Kilde: {kildebeskrivelse}.");
        sb.AppendLine();
        sb.AppendLine("Skjemaene:");
        for (var i = 0; i < b.Length; i++)
        {
            var s = b[i];
            var o = new JsonObject { ["id"] = $"S{i + 1}", ["navn"] = s.Navn };
            if (!string.IsNullOrWhiteSpace(s.Beskrivelse)) o["beskrivelse"] = s.Beskrivelse.Length <= 300 ? s.Beskrivelse : s.Beskrivelse[..300] + " …";
            if (!string.IsNullOrWhiteSpace(s.Tema)) o["tema"] = s.Tema;
            if (s.Utgivere.Count == 1 && !string.IsNullOrWhiteSpace(s.Utgivere[0].Navn)) o["utgiver"] = s.Utgivere[0].Navn;
            sb.AppendLine(o.ToJsonString(JsonOpt));
        }
        return sb.ToString();
    }

    internal static readonly JsonSerializerOptions JsonOpt = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Skrivingen
    // ----------------------------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// Skriver radene i <see cref="SkjemakoblingEntitet"/> (lagene <c>handlingstype</c> og <c>utfort_av</c>) og, for de sikre, selve handlingen.
    /// Idempotent: samme forslag gir samme rad, et forslag som ikke lenger gis, blir <c>foreldet</c>, og en rad et menneske har tatt stilling til,
    /// endres aldri. Handlingen endres bare når verdien der er importens standardverdi eller verdien denne klassen selv skrev sist (den sikre
    /// raden fra før). Ellers har noen andre satt den, og den står (telles som «beskyttet»).
    /// </summary>
    private async Task<HandlingstypeSkriving> SkrivAsync(string kilde, List<HandlingstypeResultat> res, string brukernavn, CancellationToken ct)
    {
        var naa = DateTimeOffset.UtcNow;
        var eksisterende = await db.Skjemakoblinger.Where(x => x.Kildetype == kilde && (x.Lag == LagHandlingstype || x.Lag == LagUtfortAv)).ToListAsync(ct);
        var perNokkel = eksisterende.ToDictionary(x => (x.HandlingId, x.Lag, x.Nokkel));
        // Verdiene denne klassen skrev på handlingen sist: de sikre, gjeldende radene fra før.
        var forrigeSikre = eksisterende.Where(x => x.Entitetsstatus == "gjeldende" && x.Sikkerhet == Skjemakoblinger.Sikker
                                                   && x.Godkjenning == Strukturkanter.MaskineltForeslatt)
            .GroupBy(x => (x.HandlingId, x.Lag)).ToDictionary(g => g.Key, g => g.First().Nokkel);
        var onsket = new HashSet<(Guid, string, string)>();
        var s = new HandlingstypeSkriving();
        var hIder = res.SelectMany(r => r.Handlinger).ToList();
        var handlinger = new Dictionary<Guid, HandlingEntitet>();
        foreach (var del in hIder.Chunk(2000))
            foreach (var h in await db.Handlinger.Where(h => del.Contains(h.Id)).ToListAsync(ct)) handlinger[h.Id] = h;

        foreach (var r in res)
        {
            if (r.Utfall is null) continue; // uten KI-svar: ingen rad
            foreach (var hid in r.Handlinger)
            {
                var rader = new List<SkjemakoblingEntitet>
                {
                    Ny(r, hid, LagHandlingstype, r.Handlingstype ?? Ingen, r.Utfall, r.Sikkerhet, r.Grunn),
                };
                if (r.UtfortAv is not null) rader.Add(Ny(r, hid, LagUtfortAv, r.UtfortAv, UtfallUtfortAv, r.UtfortAvSikkerhet!, r.UtfortAvGrunn));
                foreach (var ny in rader)
                {
                    onsket.Add((ny.HandlingId, ny.Lag, ny.Nokkel));
                    if (perNokkel.TryGetValue((ny.HandlingId, ny.Lag, ny.Nokkel), out var gml))
                    {
                        if (gml.Godkjenning != Strukturkanter.MaskineltForeslatt) { s.Uendret++; continue; }
                        var endret = gml.Sikkerhet != ny.Sikkerhet || gml.Grunn != ny.Grunn || gml.Grunnlag != ny.Grunnlag || gml.Utfall != ny.Utfall
                                     || gml.OppdagelsesKilde != ny.OppdagelsesKilde || gml.Regel != ny.Regel || gml.Konfidens != ny.Konfidens
                                     || gml.Proveniens != ny.Proveniens || gml.Entitetsstatus != "gjeldende";
                        if (!endret) { s.Uendret++; continue; }
                        gml.Sikkerhet = ny.Sikkerhet; gml.Grunn = ny.Grunn; gml.Grunnlag = ny.Grunnlag; gml.Utfall = ny.Utfall;
                        gml.OppdagelsesKilde = ny.OppdagelsesKilde; gml.Regel = ny.Regel; gml.Konfidens = ny.Konfidens; gml.Proveniens = ny.Proveniens;
                        gml.Entitetsstatus = "gjeldende"; gml.SistEndretTidspunkt = naa;
                        s.Oppdatert++;
                    }
                    else
                    {
                        ny.OpprettetAv = brukernavn; ny.OpprettetTidspunkt = naa;
                        db.Skjemakoblinger.Add(ny);
                        s.Nye++;
                    }
                }
            }
        }
        foreach (var gml in eksisterende.Where(x => x.Entitetsstatus == "gjeldende" && x.Godkjenning == Strukturkanter.MaskineltForeslatt
                                                    && !onsket.Contains((x.HandlingId, x.Lag, x.Nokkel))))
        {
            gml.Entitetsstatus = "foreldet"; gml.SistEndretTidspunkt = naa; s.Foreldet++;
        }

        // Handlingen: de sikre verdiene skrives; ellers settes importens standardverdi tilbake, men bare der denne klassen skrev verdien.
        foreach (var r in res)
            foreach (var hid in r.Handlinger)
            {
                if (!handlinger.TryGetValue(hid, out var h)) continue;
                var type = r.Sikkerhet == Skjemakoblinger.Sikker && r.Handlingstype is not null ? r.Handlingstype : StandardType;
                var ua = r.UtfortAvSikkerhet == Skjemakoblinger.Sikker && r.UtfortAv is not null ? r.UtfortAv : StandardUtfortAv;
                var forrigeType = forrigeSikre.GetValueOrDefault((hid, LagHandlingstype));
                var forrigeUa = forrigeSikre.GetValueOrDefault((hid, LagUtfortAv));
                var endret = false;
                if (h.Handlingstype != type)
                {
                    if (h.Handlingstype == StandardType || h.Handlingstype == forrigeType) { h.Handlingstype = type; endret = true; }
                    else s.HandlingerBeskyttet++;
                }
                if (h.UtfortAv != ua)
                {
                    if (h.UtfortAv is null or StandardUtfortAv || h.UtfortAv == forrigeUa) { h.UtfortAv = ua; endret = true; }
                    else s.HandlingerBeskyttet++;
                }
                if (endret)
                {
                    h.SistEndretAv = brukernavn; h.SistEndretTidspunkt = naa; h.Versjon++;
                    s.HandlingerOppdatert++;
                }
                else s.HandlingerUendret++;
            }
        await db.SaveChangesAsync(ct);
        return s;

        SkjemakoblingEntitet Ny(HandlingstypeResultat r, Guid handlingId, string lag, string nokkel, string utfall, string sikkerhet, string? grunn) => new()
        {
            Id = Guid.NewGuid(), HandlingId = handlingId, EksternKildeId = r.EksternKildeId, Kildetype = kilde, Lag = lag, Nokkel = nokkel, Utfall = utfall,
            Sikkerhet = sikkerhet, Grunn = sikkerhet == Skjemakoblinger.Sikker ? null : grunn, Grunnlag = r.Grunnlag, Konfidens = r.Konfidens,
            Regel = r.Regel, OppdagelsesKilde = r.Oppdagelseskilde, Proveniens = r.Proveniens, OpprettetAv = brukernavn,
        };
    }
}

/// <summary>Klassifiseringen, uten base: mønstrene, KI-svaret og sikkerheten fra målingen. Testet i <c>SkjemaHandlingstypeTests</c>.</summary>
public static class Handlingstyper
{
    /// <summary>Samme regex-flagg som Python-skriptene (<c>re.IGNORECASE</c>): store og små bokstaver likt, uavhengig av kultur.</summary>
    public const RegexOptions Flagg = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    /// <summary>Nøkkelen for det unike innholdet: promptversjon, navn, beskrivelse og tema, normalisert (samme som skjemakoblingen).</summary>
    public static string Innholdsnokkel(string promptversjon, string navn, string? beskrivelse, string? tema) =>
        Skjemakoblinger.Innholdsnokkel(promptversjon, navn, beskrivelse, tema);

    /// <summary>Første treff: utelatelse før mønstrene. Null når ingen treffer (da går skjemaet til KI).</summary>
    public static Handlingstypetreff? Monstertreff(HandlingstypeKonfig k, string navn, string? tema)
    {
        foreach (var u in k.Utelat)
        {
            if (u.Tema is { } t ? tema is not null && Regex.IsMatch(tema, t, Flagg) : u.Navn is { } n && Regex.IsMatch(navn, n, Flagg))
                return new Handlingstypetreff(u.Id, true, null, null, u.Grunn, u.Tema is null ? $"navnet «{navn}»" : $"temaet «{tema}»");
        }
        foreach (var m in k.Monstre)
            if (Regex.IsMatch(navn, m.Navn, Flagg))
                return new Handlingstypetreff(m.Id, false, m.Handlingstype, m.UtfortAv, null, $"navnet «{navn}»");
        return null;
    }

    /// <summary>Sporet for et mønster: <c>utelat</c> samlet for utelatelsesmønstrene (de måles samlet per målegruppe), ellers mønsterets id.</summary>
    public static string Spor(Handlingstypetreff t) => t.Utelat ? "utelat" : t.Id;

    public static HandlingstypeResultat FraMonster(HandlingstypeKonfig k, string gruppe, Handlingstypetreff t)
    {
        var spor = Spor(t);
        var (sikkerhet, grunn) = k.Sikkerhet(gruppe, spor, "handlingstype", k.Hash(spor));
        var regel = t.Utelat ? $"handlingstype:utelat:{t.Id}" : $"handlingstype:monster:{t.Id}";
        if (t.Utelat)
            return new HandlingstypeResultat(spor, regel, $"monster:handlingstype:{t.Id}", SkjemaHandlingstypeTjeneste.UtfallIkkeHandling, null, null,
                sikkerhet, grunn, null, null, null, $"Ikke en handling i en tjeneste: {t.Grunn}", $"{Stor(t.Felt)} treffer utelatelsesmønsteret {t.Id} (monstre.json {k.Versjon}).");
        var (uaS, uaG) = k.Sikkerhet(gruppe, spor, "utfort_av", k.Hash(spor));
        var m = k.Monstre.First(x => x.Id == t.Id);
        return new HandlingstypeResultat(spor, regel, $"monster:handlingstype:{t.Id}", SkjemaHandlingstypeTjeneste.UtfallHandlingstype, t.Handlingstype,
            t.UtfortAv, sikkerhet, grunn, uaS, uaG, null, $"Mønsteret {t.Id} gir «{t.Handlingstype}» og «{t.UtfortAv}».",
            $"{Stor(t.Felt)} treffer mønsteret {t.Id} ({m.Navn}) i monstre.json {k.Versjon}.");

        static string Stor(string s) => char.ToUpperInvariant(s[0]) + s[1..];
    }

    public static HandlingstypeResultat FraKi(HandlingstypeKonfig k, string gruppe, KiHandlingstypesvar? svar, string konfigurertModell)
    {
        if (svar is null)
            return new HandlingstypeResultat(SkjemaHandlingstypeTjeneste.SporKi, "handlingstype:ki", "", null, null, null, Skjemakoblinger.Usikker,
                "KI har ikke svart for skjemaet.", null, null, null, null, null);
        var modell = string.IsNullOrWhiteSpace(svar.Modell) ? konfigurertModell : svar.Modell.Trim();
        var oppdagelse = $"ki:{modell}{SkjemaHandlingstypeTjeneste.KiSuffiks}";
        var (sikkerhet, grunn) = k.Sikkerhet(gruppe, SkjemaHandlingstypeTjeneste.SporKi, "handlingstype", k.Promptversjon);
        var konf = svar.Konfidens is "hoy" or "middels" or "lav" ? svar.Konfidens : null;
        var prov = $"KI-svar ({modell}, {k.Promptversjon}), konfidens {konf ?? "ukjent"}.";
        if (svar.Handling == false)
            return new HandlingstypeResultat(SkjemaHandlingstypeTjeneste.SporKi, "handlingstype:ki", oppdagelse, SkjemaHandlingstypeTjeneste.UtfallIkkeHandling,
                null, null, sikkerhet, grunn, null, null, konf, "Ikke en handling i en tjeneste: " + (svar.Begrunnelse ?? ""), prov);
        var type = svar.Handlingstype is { } t && HandlingregisterTjeneste.GyldigeHandlingstyper.Contains(t) ? t : null;
        if (type is null)
            return new HandlingstypeResultat(SkjemaHandlingstypeTjeneste.SporKi, "handlingstype:ki", oppdagelse, SkjemaHandlingstypeTjeneste.UtfallHandlingstype,
                StandardAnnet, null, Skjemakoblinger.Usikker, $"KI svarte med en ukjent handlingstype («{svar.Handlingstype}»).", null, null, konf,
                svar.Begrunnelse, prov);
        var ua = svar.UtfortAv is { } u && HandlingregisterTjeneste.GyldigeUtfortAv.Contains(u) ? u : null;
        var (uaS, uaG) = ua is null ? ((string?)null, (string?)null) : k.Sikkerhet(gruppe, SkjemaHandlingstypeTjeneste.SporKi, "utfort_av", k.Promptversjon);
        return new HandlingstypeResultat(SkjemaHandlingstypeTjeneste.SporKi, "handlingstype:ki", oppdagelse, SkjemaHandlingstypeTjeneste.UtfallHandlingstype,
            type, ua, sikkerhet, grunn, uaS, uaG, konf, svar.Begrunnelse, prov);
    }

    private const string StandardAnnet = "annet";
}

/// <summary>Et treff i utelatelsen eller mønstrene. <see cref="Felt"/> sier hva som traff, i klartekst.</summary>
public sealed record Handlingstypetreff(string Id, bool Utelat, string? Handlingstype, string? UtfortAv, string? Grunn, string Felt);

public sealed record HandlingstypeMonster(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("handlingstype")] string Handlingstype,
    [property: JsonPropertyName("utfort_av")] string UtfortAv,
    [property: JsonPropertyName("navn")] string Navn);

public sealed record HandlingstypeUtelat(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("navn")] string? Navn,
    [property: JsonPropertyName("tema")] string? Tema,
    [property: JsonPropertyName("grunn")] string Grunn,
    [property: JsonPropertyName("kilde")] string? Kilde);

/// <summary>Målingen av ett spor i én målegruppe (<c>maling.json</c>, laget av <c>mal.py</c>): tallene per lag og hva som ble målt.</summary>
public sealed record HandlingstypeSpormaling(int Riktige, int N, double Presisjon, double NedreWilson, bool OverTerskelen, string MaltVersjon);

/// <summary>Konfigurasjonen: monstre.json og, når den finnes, maling.json i samme mappe.</summary>
public sealed class HandlingstypeKonfig
{
    public required string Versjon { get; init; }
    public required string Promptversjon { get; init; }
    public required IReadOnlyList<HandlingstypeUtelat> Utelat { get; init; }
    public required IReadOnlyList<HandlingstypeMonster> Monstre { get; init; }
    /// <summary>Kildetype → beskrivelsen KI får.</summary>
    public required IReadOnlyDictionary<string, string> Kilder { get; init; }
    /// <summary>Kildetype → målegruppe (importen). De to Altinn-kildene kommer fra samme import og måles samlet.</summary>
    public required IReadOnlyDictionary<string, string> Malegrupper { get; init; }
    /// <summary>(målegruppe, spor, lag) → målingen.</summary>
    public IReadOnlyDictionary<(string Gruppe, string Spor, string Lag), HandlingstypeSpormaling> Maling { get; init; } =
        new Dictionary<(string, string, string), HandlingstypeSpormaling>();

    public const double Terskel = 0.9, NedreTerskel = 0.8;

    public string Malegruppe(string kilde) => Malegrupper.GetValueOrDefault(kilde) ?? kilde;

    /// <summary>Innholdet i sporet som ble målt: hashen av mønstrene (for utelat: alle utelatelsesmønstrene). Endres mønsteret, er målingen
    /// ikke lenger gyldig for det (rettinger står som usikre til de er målt på nytt).</summary>
    public string Hash(string spor)
    {
        var tekst = spor == "utelat"
            ? string.Join("\u001f", Utelat.Select(u => $"{u.Id}\u001e{u.Navn}\u001e{u.Tema}"))
            : Monstre.FirstOrDefault(m => m.Id == spor) is { } m ? $"{m.Id}\u001e{m.Handlingstype}\u001e{m.UtfortAv}\u001e{m.Navn}" : spor;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tekst)))[..16].ToLowerInvariant();
    }

    /// <summary>Sikker når sporet er målt over terskelen, med den versjonen av sporet som gjelder nå. Ellers usikker med grunnen.</summary>
    public (string Sikkerhet, string Grunn) Sikkerhet(string gruppe, string spor, string lag, string versjon)
    {
        if (!Maling.TryGetValue((gruppe, spor, lag), out var m)) return (Skjemakoblinger.Usikker, $"Sporet «{spor}» er ikke målt for {gruppe}.");
        var tall = string.Create(CultureInfo.GetCultureInfo("nb-NO"), $"{m.Riktige}/{m.N} = {m.Presisjon:0.00}, nedre Wilson-grense {m.NedreWilson:0.00}");
        if (m.MaltVersjon != versjon)
            return (Skjemakoblinger.Usikker, $"Sporet «{spor}» er endret etter målingen ({tall}) og står som usikkert til det er målt på nytt.");
        return m.OverTerskelen ? (Skjemakoblinger.Sikker, "") : (Skjemakoblinger.Usikker, $"Sporet «{spor}» er under terskelen for {gruppe}: {tall}.");
    }

    public static HandlingstypeKonfig Les(string mappe)
    {
        var rot = JsonNode.Parse(File.ReadAllText(Path.Combine(mappe, "monstre.json")))!.AsObject();
        var maling = new Dictionary<(string, string, string), HandlingstypeSpormaling>();
        var malingFil = Path.Combine(mappe, "maling.json");
        if (File.Exists(malingFil))
        {
            var mr = JsonNode.Parse(File.ReadAllText(malingFil))!["spor"]!.AsObject();
            foreach (var (gruppe, sporene) in mr)
                foreach (var (spor, v) in sporene!.AsObject())
                    foreach (var lag in new[] { "handlingstype", "utfort_av" })
                        if (v![lag] is JsonObject l && l["n"] is not null && (int)l["n"]! > 0)
                            maling[(gruppe, spor, lag)] = new HandlingstypeSpormaling((int)l["riktige"]!, (int)l["n"]!, (double)l["presisjon"]!,
                                (double)l["nedre_eksakt"]!, (bool)l["over_terskelen"]!, (string)v["malt_versjon"]!);
        }
        return new HandlingstypeKonfig
        {
            Versjon = (string)rot["versjon"]!,
            Promptversjon = (string)rot["promptversjon"]!,
            Utelat = rot["utelat"]!.Deserialize<List<HandlingstypeUtelat>>()!,
            Monstre = rot["monstre"]!.Deserialize<List<HandlingstypeMonster>>()!,
            Kilder = rot["kilder"]!.Deserialize<Dictionary<string, string>>()!,
            Malegrupper = rot["malegrupper"]!.Deserialize<Dictionary<string, string>>()!,
            Maling = maling,
        };
    }
}

/// <summary>KI-svaret for ett skjema, slik det lagres i ki-utdata.</summary>
public sealed record KiHandlingstypesvar(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("handling")] bool? Handling,
    [property: JsonPropertyName("handlingstype")] string? Handlingstype,
    [property: JsonPropertyName("utfort_av")] string? UtfortAv,
    [property: JsonPropertyName("konfidens")] string? Konfidens,
    [property: JsonPropertyName("begrunnelse")] string? Begrunnelse,
    [property: JsonPropertyName("modell")] string? Modell = null);

/// <summary>Resultatet for ett skjema (én ekstern kilde, én eller flere handlinger). <see cref="Utfall"/> er null når KI ikke har svart; da
/// skrives ingen rad.</summary>
public sealed record HandlingstypeResultat(
    string Spor, string Regel, string Oppdagelseskilde, string? Utfall, string? Handlingstype, string? UtfortAv,
    string Sikkerhet, string? Grunn, string? UtfortAvSikkerhet, string? UtfortAvGrunn, string? Konfidens, string? Grunnlag, string? Proveniens)
{
    public Guid EksternKildeId { get; init; }
    public string Navn { get; init; } = "";
    public string? Beskrivelse { get; init; }
    public string? Tema { get; init; }
    public string? Url { get; init; }
    public string Nokkel { get; init; } = "";
    public IReadOnlyList<Guid> Handlinger { get; init; } = [];
}

public sealed class HandlingstypeSkriving
{
    public int Nye { get; set; }
    public int Oppdatert { get; set; }
    public int Uendret { get; set; }
    public int Foreldet { get; set; }
    public int HandlingerOppdatert { get; set; }
    public int HandlingerUendret { get; set; }
    /// <summary>Handlinger der noen andre har satt typen eller utfort_av; de røres ikke.</summary>
    public int HandlingerBeskyttet { get; set; }
}

public sealed record HandlingstypeRapport(
    string Kilde, string Malegruppe, bool Skriv, bool KiKall, string Versjon, string Promptversjon, int Skjema, int Handlinger, int UnikeTilKi,
    int UtenKiSvar, Dictionary<string, int> PerType, Dictionary<string, int> SikrePerType, Dictionary<string, int> PerSpor,
    Dictionary<string, int> PerUtfortAv, int KallGjort, long TokensInn, long TokensUt, decimal? KostnadEur, string? KostnadGrunnlag,
    HandlingstypeSkriving Skriving, List<string> Hull, List<HandlingstypeResultat> Resultater);

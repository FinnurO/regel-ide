using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, oppdraget 2026-12-23 «skjema til aktør og hjemmel», docs/40] Kobler de høstede skjemaene til ansvarlig aktør og hjemmel, én kilde om
/// gangen (<see cref="Skjemakoblinger.Rekkefolge"/>). Lagene, i rekkefølge:
/// <list type="number">
/// <item><b>Kilden</b>: utgiveren står i kilden (<c>tilbys_av</c> med organisasjonsnummer) og er alt koblet til aktøren i importen. Den er
/// standardsvaret for «ansvarlig».</item>
/// <item><b>Regellaget</b> (<c>regler</c> i <c>data/fasit/skjema/skjemakobling.json</c>): et regulært uttrykk på navnet gir art, ansvarlig og
/// hjemmel. Hjemmelen kontrolleres mot korpuset; en regel som peker på en bestemmelse som ikke finnes, er et hull i rapporten.</item>
/// <item><b>KI steg A</b> (forslaget): art, ansvarlig og lov og paragraf, for skjemaene ingen regel dekker. Likt innhold hos flere utgivere
/// spørres én gang (<see cref="Skjemakoblinger.Innholdsnokkel"/>).</item>
/// <item><b>Oppslaget i korpuset</b>: loven slås opp på kortnavn og tittel, paragrafen på nummeret. Ikke funnet er ikke funnet (CLAUDE.md §8).</item>
/// <item><b>KI steg B</b> (kontrollen): KI får paragrafen med leddene og overskriftene rundt fra korpuset, og velger eId-en som gir grunnlaget,
/// eller sier nei. Valget er begrenset til eId-er i utdraget, så eId-en finnes alltid.</item>
/// <item><b>Støtten</b>: en kompetansekant (K, P eller F) for utgiveren eller klassen med samme hjemmel.</item>
/// <item><b>Terskelen</b> (<see cref="Klassifiser"/>) deler i sikker og usikker.</item>
/// </list>
/// KI-svarene lagres under <c>data/fasit/skjema/ki-utdata/&lt;kilde&gt;/</c>, så en ny kjøring (også mot den delte basen) leser filene og ikke
/// kaller KI. Tørrkjøring er standard; <c>skriv</c> skriver <see cref="SkjemakoblingEntitet"/>-rader, idempotent.
/// </summary>
public sealed class SkjemaAktorHjemmelTjeneste(RegelIdeDbContext db)
{
    public const string Bruk = "Skjemakoblingen (oppdraget 2026-12-23, docs/40): ansvarlig aktør og hjemmel for hvert høstet skjema i én kilde. Kilden " +
        "(utgiveren), regellaget, KI steg A (forslag) og KI steg B (kontroll mot lovteksten). Bare maskinelle forslag; «sikker» etter terskelen " +
        "publiseres, «usikker» står i egen liste. Tørrkjøring er standard, ?skriv=true skriver; idempotent. ?kiKall=true kaller KI for skjema " +
        "uten lagret svar, ellers leses bare filene.";

    private const int BatchA = 12, BatchB = 5;
    private const int MaksOversikt = 400, MaksSoskenparagrafer = 30, MaksRangerte = 12, MaksLovparagrafer = 120, MaksLeddTegn = 900, MaksSoskenTegn = 160;

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Promptene. Endres de, skal promptversjon i skjemakobling.json økes, så de lagrede svarene ikke brukes om igjen.
    // ----------------------------------------------------------------------------------------------------------------------------------

    public const string InstruksA = """
Du er en norsk forvaltningsjurist. Du får en liste over digitale skjema som en offentlig virksomhet (utgiveren) publiserer. For hvert skjema skal du avgjøre:

1. art: hva skjemaet er.
   - "myndighetsutovelse": søknad, melding, klage, rapportering, varsel eller annet som inngår i saksbehandling eller tilsyn etter lov eller forskrift (enkeltvedtak, tillatelse, godkjenning, plikt til å melde eller rapportere, klagebehandling, registrering, innsyn).
   - "tilskudd": søknad om eller rapportering på tilskudd, stipend eller annen støtte.
   - "intern": internt eller administrativt skjema for virksomheten selv (bestilling, IT, HR, innkjøp, reiseregning, honorar, møtemat, samtykke til foto, påmelding til kurs eller arrangement, priser og nominasjoner, høringsinnspill, avtaler om lån av utstyr).
   - "informasjon": ikke et skjema, men en informasjonsside, veileder, kalkulator, sjekkliste eller samleside.
   - "annet": noe annet.
2. ansvarlig: hvem som har kompetansen eller plikten skjemaet gjelder, altså den som etter regelverket tar imot og behandler det.
   - "utgiver" når det er utgiveren selv.
   - ellers navnet på aktøren eller klassen slik loven omtaler den, for eksempel "kommunen", "fylkeskommunen", "Landbruksdirektoratet", "Miljødirektoratet", "Statens vegvesen", "Utlendingsdirektoratet".
3. hjemler: bestemmelsen eller bestemmelsene i norsk lov eller forskrift som gir hjemmel for det skjemaet gjelder: kompetansen til å fatte vedtaket, plikten til å melde eller rapportere, retten til å søke eller klage. Gi den mest presise bestemmelsen, med paragraf og ledd når du vet det, høyst to. Oppgi loven eller forskriften med korttittelen Lovdata bruker, for eksempel "ekteskapsloven", "forurensningsforskriften", "vergemålsloven", "opplæringslova", eller med hele tittelen for forskrifter uten korttittel, for eksempel "forskrift om tilskudd til avløsning ved sykdom og fødsel m.m.". Bruk loven eller forskriften som gjelder i dag (for eksempel barnevernsloven fra 2021, opplæringslova fra 2023, gravplassloven), aldri en opphevet. Bruk tom liste når det ikke finnes noen hjemmel i lov eller forskrift (typisk for "intern", "informasjon" og tilskudd som bare bygger på budsjettvedtak). Ikke gjett: er du usikker på paragrafen, oppgi loven og sett paragraf til null.
4. konfidens: "hoy", "middels" eller "lav" for hele svaret.
5. begrunnelse: én kort setning.

Svar bare med JSON, uten tekst rundt: {"skjema":[{"id":"S1","art":"...","ansvarlig":"...","hjemler":[{"lov":"...","lovdata_id":"LOV-1991-07-04-47","paragraf":"20","ledd":1}],"konfidens":"...","begrunnelse":"..."}]}
Paragraf skrives uten §-tegn ("20", "18 a", "29-3"). ledd er et tall eller null. lovdata_id er Lovdatas id for loven eller forskriften (LOV-ÅÅÅÅ-MM-DD-NR eller FOR-ÅÅÅÅ-MM-DD-NR) når du kjenner den, ellers null. Svar for hvert skjema i lista, med samme id.
""";

    public const string InstruksB = """
Du er en norsk forvaltningsjurist og kontrollerer forslag om hjemmel for offentlige skjema mot lovteksten. For hvert skjema får du skjemaet, aktøren som er foreslått som ansvarlig, og utdrag fra Lovdata: den foreslåtte paragrafen med leddene, paragrafene rundt med første ledd, og en oversikt med bare overskriftene til resten av rettskilden. Hver bestemmelse har eId-en i hakeparentes, for eksempel [§20/ledd-1].

Avgjør for hvert skjema:
- hjemmel: "ja" når en av bestemmelsene i utdraget gir grunnlaget for det skjemaet gjelder (kompetansen til vedtaket, plikten til å melde eller rapportere, retten til å søke eller klage, tilskuddsordningen). "delvis" når bestemmelsene er relevante, men ikke selve grunnlaget (for eksempel en formålsparagraf, en forskriftshjemmel eller en bestemmelse om noe beslektet). "nei" når ingen passer.
- valgt: eId-ene (høyst to) til bestemmelsene som gir grunnlaget, så presist som teksten tillater (ledd framfor paragraf når ett ledd er grunnlaget). Bruk bare eId-er som står i utdraget, skrevet nøyaktig som der. Tom liste ved "nei".
- aktor: "ja" når teksten legger kompetansen eller plikten skjemaet gjelder til den foreslåtte ansvarlige. "delegert" når teksten legger den til en generell myndighet (for eksempel "departementet", "Kongen", "forurensningsmyndigheten", "vassdragsmyndigheten", "vergemålsmyndigheten") som etter delegering eller forskrift utøves av den foreslåtte. "nei" når teksten legger den til en bestemt annen aktør (for eksempel kommunen eller et direktorat) og ikke til den foreslåtte. "usikker" når teksten ikke sier hvem.
- se: når hjemmel ikke er "ja", men en paragraf i oversikten (bare overskrift) ser ut til å være grunnlaget, eId-ene til høyst tre slike paragrafer, skrevet nøyaktig som i oversikten. Du får da teksten deres i en ny runde. Ellers tom liste.
- begrunnelse: én setning.

Svar bare med JSON, uten tekst rundt: {"kontroll":[{"id":"S1","hjemmel":"ja","valgt":["§20/ledd-1"],"aktor":"ja","se":[],"begrunnelse":"..."}]}
""";

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Hovedløpet
    // ----------------------------------------------------------------------------------------------------------------------------------

    public async Task<SkjemaAktorHjemmelRapport> KjorAsync(string kilde, SkjemakoblingKonfig konfig, string utdatamappe, bool skriv, string brukernavn,
        IKiAgentKlient? ki, string modell, int parallelle = 4, int? kiMaks = null, CancellationToken ct = default, KiPris? pris = null)
    {
        if (!konfig.Kilder.TryGetValue(kilde, out var kk))
            throw new ArgumentException($"Kilden «{kilde}» står ikke i konfigurasjonen. Kjente: {string.Join(", ", konfig.Kilder.Keys)}.");
        var hull = new List<string>();
        var skjema = await LesSkjemaAsync(kilde, ct);
        // Forarbeidet for kilden (data/fasit/skjema/forarbeid/<kilde>/, README der), når det finnes: eieren per handling og kildens egne
        // lovreferanser. Kildene 1–2 har ikke noe forarbeid; kildene 3–5 har.
        var forarbeid = Skjemaforarbeid.Les(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(utdatamappe))!, "forarbeid", kilde), kk.Dokumentreferanser);
        if (forarbeid is not null)
        {
            var aktorer = await db.Virksomheter.AsNoTracking().Where(v => forarbeid.AktorIder.Contains(v.Id))
                .ToDictionaryAsync(v => v.Id, v => (v.Navn, v.Organisasjonsnummer), ct);
            (skjema, var byttet, var refs) = forarbeid.Bruk(skjema, aktorer);
            hull.Add($"Forarbeidet er lest: {byttet} handlinger fikk eieren fra eiere.json, {refs} skjema fikk lovreferanser fra kilden.");
        }
        // [Ny, kilde 4] Kildespesifikke tilpasninger (SkjemaKildetilpasning.cs). En handling under en mastertjeneste har ingen virksomhet; står
        // utgiveren fortsatt tom etterpå, er skjemaet uten eier og tas ut.
        skjema = await SkjemaKildetilpasning.TilpassAsync(db, kilde, skjema, Path.GetDirectoryName(Path.GetFullPath(utdatamappe))!, hull, ct);
        var utenEier = skjema.Count(s => s.Utgivere.Any(u => u.VirksomhetId == Guid.Empty));
        if (utenEier > 0)
        {
            skjema = skjema.Select(s => s with { Utgivere = s.Utgivere.Where(u => u.VirksomhetId != Guid.Empty).ToList() }).Where(s => s.Utgivere.Count > 0).ToList();
            hull.Add($"{utenEier} skjema har handlinger uten virksomhet og uten eier fra kilden; de er tatt ut.");
        }
        var lovreg = await Lovregister.LesAsync(db, ct);
        var noder = new Nodelager(db);
        var lager = new SkjemaKiLager(Path.Combine(utdatamappe, kilde));
        // [ENDRET, kh-04] Oppdagelseskilden for KI-rader lages av modellen som laget det lagrede svaret (feltet «modell» i svaret, se
        // Oppdagelse under), ikke av modellen som er konfigurert nå. Den konfigurerte brukes bare for svar uten lagret modell, og skrivingen beholder
        // da det som står i basen (SkjemaResultat.KiModellUkjent). Før endringen ga en ny kjøring uten KI-kall, men med en annen konfigurert modell,
        // 450 «oppdaterte» rader for fylkeskommunene og 183 for statsforvalterne, uten at sikkerheten endret seg.
        var oppdagelseKi = $"ki:{modell}{Skjemakoblinger.KiSuffiks}";

        // 1. Regellaget, per skjema.
        var regelTreff = new Dictionary<Guid, SkjemaRegel>();
        foreach (var s in skjema)
        {
            var klynge = forarbeid?.Klynge(s.Utgivere.Select(u => u.HandlingId));
            var r = konfig.Regler.FirstOrDefault(r => r.Treffer(kilde, s, klynge));
            if (r is not null) regelTreff[s.EksternKildeId] = r;
        }

        // 2. Steg A for det unike innholdet uten regel.
        // Kildens lovreferanser står i prompten, og er derfor med i nøkkelen når de finnes (uten dem er nøkkelen den samme som før).
        var nokkel = skjema.ToDictionary(s => s.EksternKildeId,
            s => Skjemakoblinger.Innholdsnokkel(konfig.Promptversjon, s.Navn, s.Beskrivelse,
                s.Kildereferanser.Count == 0 ? s.Tema : s.Tema + "\u001f" + string.Join("|", s.Kildereferanser.Select(r => r.Eid).Order(StringComparer.Ordinal))));
        var unikeA = skjema.Where(s => !regelTreff.ContainsKey(s.EksternKildeId)).GroupBy(s => nokkel[s.EksternKildeId])
            .Select(g => g.First()).ToList();
        var manglerA = unikeA.Where(s => !lager.A.ContainsKey(nokkel[s.EksternKildeId])).ToList();
        var kallGjort = 0; long inn = 0, ut = 0;
        // [ENDRET 2026-12-24] Kostnaden fra leverandøren (usage.cost) per kall, ellers konfigurert pris, ellers ukjent. Erstatter listeprisen for
        // DeepSeek-V4-Flash, som ikke gjelder for V4.1-Flash med resonnering.
        var kostnad = new KiKostnadssum(pris);
        if (ki is not null && manglerA.Count > 0)
        {
            var batcher = manglerA.Chunk(BatchA).ToList();
            if (kiMaks is { } m) batcher = batcher.Take(Math.Max(0, m)).ToList();
            var resA = await KjorBatcherAsync(batcher, b => ByggA(kk, b), InstruksA, "skjema", ki, parallelle, ct);
            foreach (var (b, svar, usage, feil) in resA)
            {
                kallGjort++; inn += usage.Inn; ut += usage.Ut; kostnad.Legg(usage.Inn, usage.Ut, usage.Eur);
                if (feil is not null) { hull.Add($"KI steg A feilet for {b.Length} skjema ({feil})."); continue; }
                for (var i = 0; i < b.Length; i++)
                {
                    var el = svar!.FirstOrDefault(x => (string?)x?["id"] == $"S{i + 1}");
                    if (el is null) { hull.Add($"KI steg A svarte ikke for «{b[i].Navn}»."); continue; }
                    el["id"] = nokkel[b[i].EksternKildeId];
                    el["modell"] = modell; // [Ny, kh-04] modellen som laget svaret, lagret med svaret
                    lager.A[nokkel[b[i].EksternKildeId]] = el.DeepClone();
                }
                lager.LoggKall("A", b.Length, usage);
            }
            lager.Lagre();
        }

        // 3. Oppslaget i korpuset, og kandidatpakken til steg B.
        var forslag = new Dictionary<string, KiSkjemaforslag>();
        foreach (var s in unikeA)
        {
            var k = nokkel[s.EksternKildeId];
            if (lager.A.TryGetValue(k, out var el)) forslag[k] = el.Deserialize<KiSkjemaforslag>()!;
        }
        var pakker = new Dictionary<string, Kandidatpakke>();
        foreach (var s in unikeA)
        {
            var k = nokkel[s.EksternKildeId];
            if (!forslag.TryGetValue(k, out var f) || f.Hjemler is not { Count: > 0 }) continue;
            pakker[k] = await ByggPakkeAsync(f, Sokeord(s, f), lovreg, noder, ct);
        }

        // 4. Steg B for skjemaene med minst én lov funnet.
        var bNokkel = pakker.Where(p => p.Value.Lover.Count > 0)
            .ToDictionary(p => p.Key, p => Hash(konfig.PromptversjonKontroll + "\u001f" + p.Key + "\u001f" + p.Value.Tekst));
        var manglerB = unikeA.Where(s => bNokkel.ContainsKey(nokkel[s.EksternKildeId]) && !lager.B.ContainsKey(bNokkel[nokkel[s.EksternKildeId]]))
            .ToList();
        if (ki is not null && manglerB.Count > 0)
        {
            var batcher = manglerB.Chunk(BatchB).ToList();
            if (kiMaks is { } m) batcher = batcher.Take(Math.Max(0, m)).ToList();
            var resB = await KjorBatcherAsync(batcher, b => ByggB(kk, b, s => forslag[nokkel[s.EksternKildeId]], s => pakker[nokkel[s.EksternKildeId]]),
                InstruksB, "kontroll", ki, parallelle, ct);
            foreach (var (b, svar, usage, feil) in resB)
            {
                kallGjort++; inn += usage.Inn; ut += usage.Ut; kostnad.Legg(usage.Inn, usage.Ut, usage.Eur);
                if (feil is not null) { hull.Add($"KI steg B feilet for {b.Length} skjema ({feil})."); continue; }
                for (var i = 0; i < b.Length; i++)
                {
                    var el = svar!.FirstOrDefault(x => (string?)x?["id"] == $"S{i + 1}");
                    if (el is null) { hull.Add($"KI steg B svarte ikke for «{b[i].Navn}»."); continue; }
                    var bn = bNokkel[nokkel[b[i].EksternKildeId]];
                    el["id"] = bn;
                    el["modell"] = modell;
                    lager.B[bn] = el.DeepClone();
                }
                lager.LoggKall("B", b.Length, usage);
            }
            lager.Lagre();
        }
        // 4b. Andre kontrollrunde: der steg B ikke fant grunnlaget i teksten, men ba om å se paragrafer fra oversikten.
        var pakker2 = new Dictionary<string, Kandidatpakke>();
        foreach (var (k, bn) in bNokkel)
        {
            if (!lager.B.TryGetValue(bn, out var bel)) continue;
            var kb = bel.Deserialize<KiSkjemakontroll>()!;
            if (kb.Hjemmel == "ja" || kb.Se is not { Count: > 0 }) continue;
            if (await ByggPakke2Async(pakker[k], kb.Se, noder, ct) is { } p2) pakker2[k] = p2;
        }
        var b2Nokkel = pakker2.ToDictionary(p => p.Key, p => Hash(konfig.PromptversjonKontroll + "\u001fB2\u001f" + p.Key + "\u001f" + p.Value.Tekst));
        var manglerB2 = unikeA.Where(s => b2Nokkel.ContainsKey(nokkel[s.EksternKildeId]) && !lager.B.ContainsKey(b2Nokkel[nokkel[s.EksternKildeId]]))
            .ToList();
        if (ki is not null && manglerB2.Count > 0)
        {
            var batcher = manglerB2.Chunk(BatchB).ToList();
            if (kiMaks is { } m) batcher = batcher.Take(Math.Max(0, m)).ToList();
            var resB2 = await KjorBatcherAsync(batcher, b => ByggB(kk, b, s => forslag[nokkel[s.EksternKildeId]], s => pakker2[nokkel[s.EksternKildeId]]),
                InstruksB, "kontroll", ki, parallelle, ct);
            foreach (var (b, svar, usage, feil) in resB2)
            {
                kallGjort++; inn += usage.Inn; ut += usage.Ut; kostnad.Legg(usage.Inn, usage.Ut, usage.Eur);
                if (feil is not null) { hull.Add($"KI steg B2 feilet for {b.Length} skjema ({feil})."); continue; }
                for (var i = 0; i < b.Length; i++)
                {
                    var el = svar!.FirstOrDefault(x => (string?)x?["id"] == $"S{i + 1}");
                    if (el is null) { hull.Add($"KI steg B2 svarte ikke for «{b[i].Navn}»."); continue; }
                    var bn = b2Nokkel[nokkel[b[i].EksternKildeId]];
                    el["id"] = bn;
                    el["modell"] = modell;
                    lager.B[bn] = el.DeepClone();
                }
                lager.LoggKall("B2", b.Length, usage);
            }
            lager.Lagre();
        }
        // 5. Aktørene og støtten.
        var aktoroppslag = await Aktoroppslag.LesAsync(db, konfig.Aktoralias, ct);
        var klasseId = kk.Klasse is null ? null : aktoroppslag.Klasse(kk.Klasse);
        if (kk.Klasse is not null && klasseId is null) hull.Add($"Klassen «{kk.Klasse}» for kilden finnes ikke i katalogen; støtten fra klassens kanter er ikke brukt.");
        var stotte = await Stottelager.LesAsync(db, skjema.SelectMany(s => s.Utgivere.Select(u => u.VirksomhetId)).Distinct().ToList(), klasseId, ct);

        // 6. Resultatet per skjema.
        var resultater = new List<SkjemaResultat>();
        var ukjenteAktorer = new Dictionary<string, int>();
        var ukjenteLover = new Dictionary<string, int>();
        foreach (var s in skjema)
        {
            var k = nokkel[s.EksternKildeId];
            SkjemaResultat r;
            if (regelTreff.TryGetValue(s.EksternKildeId, out var regel))
            {
                r = await ResultatFraRegelAsync(s, regel, kk, lovreg, noder, aktoroppslag, stotte, klasseId, k, hull, ct);
            }
            else
            {
                forslag.TryGetValue(k, out var f);
                pakker.TryGetValue(k, out var pakke);
                KiSkjemakontroll? kontroll = null;
                if (bNokkel.TryGetValue(k, out var bn) && lager.B.TryGetValue(bn, out var bel)) kontroll = bel.Deserialize<KiSkjemakontroll>();
                // Den andre runden brukes når den kom lenger enn den første (ja foran delvis foran nei); aktørsvaret følger runden som brukes.
                if (kontroll is not null && b2Nokkel.TryGetValue(k, out var bn2) && lager.B.TryGetValue(bn2, out var bel2)
                    && bel2.Deserialize<KiSkjemakontroll>() is { } k2 && Rang(k2.Hjemmel) > Rang(kontroll.Hjemmel))
                {
                    kontroll = k2;
                    pakke = pakker2[k];
                }
                r = ResultatFraKi(s, f, pakke, kontroll, kk, konfig.Terskel, aktoroppslag, stotte, klasseId, k, Oppdagelse(f, oppdagelseKi), lovreg)
                    with { KiModellUkjent = string.IsNullOrWhiteSpace(f?.Modell) };
            }
            resultater.Add(r);
            if (r.UloestAktor is { } ua) ukjenteAktorer[ua] = ukjenteAktorer.GetValueOrDefault(ua) + 1;
            foreach (var l in r.UloesteLover) ukjenteLover[l] = ukjenteLover.GetValueOrDefault(l) + 1;
        }

        // 7. Skrivingen.
        int nye = 0, oppdatert = 0, uendret = 0, foreldet = 0;
        if (skriv) (nye, oppdatert, uendret, foreldet) = await SkrivAsync(kilde, skjema, resultater, brukernavn, ct);

        // 8. Anslaget (det som gjenstår uten lagret svar, etter kjøringen).
        var gjenA = unikeA.Count(s => !lager.A.ContainsKey(nokkel[s.EksternKildeId]));
        var gjenB = unikeA.Count(s => bNokkel.TryGetValue(nokkel[s.EksternKildeId], out var bn) && !lager.B.ContainsKey(bn));
        var anslag = Anslag(skjema.Count, unikeA.Count + regelTreff.Count, regelTreff.Count, gjenA, gjenB, lager, pris);

        string Grunn(string? g) => g is null ? "(sikker)" : Regex.Replace(g, "«[^»]*»", "«…»");
        return new SkjemaAktorHjemmelRapport(kilde, skriv, ki is not null, konfig.Promptversjon, skjema.Count, skjema.Sum(s => s.Utgivere.Count),
            resultater.Count(r => r.Koblet), resultater.Count(r => !r.Koblet),
            resultater.GroupBy(r => r.Art).ToDictionary(g => g.Key, g => g.Count()),
            resultater.GroupBy(r => r.AktorSikkerhet).ToDictionary(g => g.Key, g => g.Count()),
            resultater.GroupBy(r => r.HjemmelSikkerhet).ToDictionary(g => g.Key, g => g.Count()),
            resultater.SelectMany(r => new[] { "aktør: " + Grunn(r.AktorGrunn), "hjemmel: " + Grunn(r.HjemmelGrunn) })
                .GroupBy(x => x).OrderByDescending(g => g.Count()).ToDictionary(g => g.Key, g => g.Count()),
            ukjenteAktorer.OrderByDescending(x => x.Value).ToDictionary(), ukjenteLover.OrderByDescending(x => x.Value).ToDictionary(),
            anslag, kallGjort, inn, ut, kostnad.Eur is { } eur ? Math.Round(eur, 4) : null, nye, oppdatert, uendret, foreldet, hull, resultater)
        {
            KiKostnadGrunnlag = kallGjort == 0 ? null : kostnad.Grunnlag,
        };
    }

    /// <summary>[Ny, kh-04] Oppdagelseskilden for et KI-svar: «ki:&lt;modellen som laget svaret&gt;:skjemakobling». Svar uten lagret modell (laget
    /// før modellen ble lagret med svaret) får den konfigurerte, og skrivingen beholder da det som står i basen.</summary>
    internal static string Oppdagelse(KiSkjemaforslag? f, string konfigurert) =>
        string.IsNullOrWhiteSpace(f?.Modell) ? konfigurert : $"ki:{f.Modell.Trim()}{Skjemakoblinger.KiSuffiks}";

    private static int Rang(string? hjemmel) => hjemmel switch { "ja" => 2, "delvis" => 1, _ => 0 };

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Terskelen (ren funksjon, testet i SkjemaAktorHjemmelTests)
    // ----------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Inndata til terskelen for ett skjema.</summary>
    public sealed record Signal(string Art, string? Konfidens, bool AktorLost, bool AktorErUtgiver, string? KontrollAktor, bool HarHjemmel,
        bool UtenLovhjemmel, string? KontrollHjemmel, bool Stotte, bool KiSvar, IReadOnlyList<string> UloesteLover, string? UloestAktor,
        bool LovUtenParagraf, IReadOnlyList<string>? IkkeImportert = null, bool KildeSamsvar = false, bool AktorFraKilden = false,
        bool HjemmelFraKilden = false);

    /// <summary>
    /// Terskelen for «sikker» (docs/40 §5). Aktørlaget: utgiveren er sikker når kontrollen sier ja, eller når kontrollen ikke sier nei og
    /// konfidensen er i <see cref="SkjemaTerskel.AktorUtgiverKonfidens"/>; en annen aktør krever løst oppslag, kontrollen ja og konfidens i
    /// <see cref="SkjemaTerskel.AktorAnnenKonfidens"/>. Hjemmelslaget: kontrollen i <see cref="SkjemaTerskel.HjemmelKontroll"/> og konfidens i
    /// <see cref="SkjemaTerskel.HjemmelKonfidens"/>, eller kontrollen i <see cref="SkjemaTerskel.HjemmelKontrollMedStotte"/> med støtte fra en
    /// kompetansekant. «Uten lovhjemmel» er sikker bare for artene og konfidensen terskelen nevner. Grunnen til «usikker» er klartekst.
    /// </summary>
    public static (string Aktor, string? AktorGrunn, string Hjemmel, string? HjemmelGrunn) Klassifiser(SkjemaTerskel t, Signal x)
    {
        string aktor; string? ag = null;
        // [kilde 4] Kildelaget: eieren i kilden, med mindre kontrollen mot lovteksten legger kompetansen til en annen.
        if (x.AktorFraKilden && x.AktorLost && x.AktorErUtgiver && !(x.KontrollAktor == "nei" && x.HarHjemmel)) aktor = Skjemakoblinger.Sikker;
        else if (!x.KiSvar) { aktor = Skjemakoblinger.Usikker; ag = "KI svarte ikke for skjemaet."; }
        else if (!x.AktorLost) { aktor = Skjemakoblinger.Usikker; ag = $"Den ansvarlige, «{x.UloestAktor}», finnes ikke i katalogen."; }
        else if (x.KontrollAktor == "nei" && x.HarHjemmel) { aktor = Skjemakoblinger.Usikker; ag = "Kontrollen mot lovteksten sier at bestemmelsen legger kompetansen til en annen."; }
        else if (x.AktorErUtgiver)
        {
            var ok = x.KontrollAktor is "ja" or "delegert" || t.AktorUtgiverKonfidens.Contains(x.Konfidens ?? "");
            aktor = ok ? Skjemakoblinger.Sikker : Skjemakoblinger.Usikker;
            if (!ok) ag = x.KontrollAktor == "usikker" ? "Lovteksten sier ikke hvem som behandler skjemaet." : $"Konfidensen er {x.Konfidens ?? "ukjent"}.";
        }
        else
        {
            var ok = x.KontrollAktor == "ja" && t.AktorAnnenKonfidens.Contains(x.Konfidens ?? "");
            aktor = ok ? Skjemakoblinger.Sikker : Skjemakoblinger.Usikker;
            if (!ok) ag = "En annen enn utgiveren er foreslått som ansvarlig, og lovteksten bekrefter det ikke.";
        }

        string hjemmel; string? hg = null;
        if (x.HjemmelFraKilden && x.HarHjemmel) hjemmel = Skjemakoblinger.Sikker; // [kilde 4] bestemmelsene kilden selv viser til
        else if (!x.KiSvar) { hjemmel = Skjemakoblinger.Usikker; hg = "KI svarte ikke for skjemaet."; }
        else if (x.UtenLovhjemmel)
        {
            var ok = t.UtenLovhjemmelArter.Contains(x.Art) && t.UtenLovhjemmelKonfidens.Contains(x.Konfidens ?? "");
            hjemmel = ok ? Skjemakoblinger.Sikker : Skjemakoblinger.Usikker;
            if (!ok) hg = x.Art == Skjemakoblinger.Tilskudd ? "Tilskudd uten hjemmel i lov eller forskrift (se uklarhetene)."
                : x.Art == Skjemakoblinger.Myndighetsutovelse ? "Myndighetsutøvelse uten oppgitt hjemmel."
                : $"Ingen hjemmel oppgitt, og konfidensen er {x.Konfidens ?? "ukjent"}.";
        }
        else if (!x.HarHjemmel)
        {
            hjemmel = Skjemakoblinger.Usikker;
            hg = x.IkkeImportert is { Count: > 0 } ? $"Rettskilden «{x.IkkeImportert[0]}» er bare en referanse i korpuset; teksten er ikke importert."
                : x.UloesteLover.Count > 0 ? $"Fant ikke «{x.UloesteLover[0]}» i korpuset."
                : x.KontrollHjemmel == "nei" ? "Kontrollen mot lovteksten fant ingen bestemmelse som passer."
                : x.LovUtenParagraf ? "Loven er funnet, men ingen paragraf er valgt."
                : "Ingen bestemmelse er funnet.";
        }
        else
        {
            var ok = (t.HjemmelKontroll.Contains(x.KontrollHjemmel ?? "") && t.HjemmelKonfidens.Contains(x.Konfidens ?? ""))
                     || (x.Stotte && t.HjemmelKontrollMedStotte.Contains(x.KontrollHjemmel ?? ""))
                     || x.KildeSamsvar; // [kilde 4] bare satt når kilden har hjemmel_ved_kildesamsvar og kontrollen sier ja
            hjemmel = ok ? Skjemakoblinger.Sikker : Skjemakoblinger.Usikker;
            if (!ok) hg = x.KontrollHjemmel == "delvis" ? "Kontrollen mot lovteksten sier at bestemmelsen er relevant, men ikke selve grunnlaget."
                : $"Konfidensen er {x.Konfidens ?? "ukjent"}.";
        }
        return (aktor, ag, hjemmel, hg);
    }

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Inndata
    // ----------------------------------------------------------------------------------------------------------------------------------

    public async Task<List<SkjemaInn>> LesSkjemaAsync(string kilde, CancellationToken ct)
    {
        var rader = await (from h in db.Handlinger.AsNoTracking()
                           join e in db.EksterneKilder.AsNoTracking() on h.EksternKildeId equals e.Id
                           join t in db.Tjenester.AsNoTracking() on h.TjenesteId equals t.Id
                           // Venstre-join: en handling under en mastertjeneste har ingen virksomhet (kilde 4, SkjemaKildetilpasning).
                           from v in db.Virksomheter.AsNoTracking().Where(v => v.Id == t.VirksomhetId).DefaultIfEmpty()
                           where e.Kildetype == kilde && h.Entitetsstatus == "gjeldende"
                           select new { HandlingId = h.Id, HNavn = h.Navn, EId = e.Id, e.EksternId, e.RaaJson, VId = (Guid?)v.Id, VNavn = (string?)v.Navn,
                               Organisasjonsnummer = (string?)v.Organisasjonsnummer })
            .ToListAsync(ct);
        var hIder = rader.Select(r => r.HandlingId).ToList();
        var refs = (await db.HandlingRegelverksreferanser.AsNoTracking().Where(r => hIder.Contains(r.HandlingId))
            .Select(r => new { r.HandlingId, r.TilRettskildeId, r.TilEid, r.KildeHenvisningFritekst }).ToListAsync(ct))
            .ToLookup(r => r.HandlingId);
        return rader.GroupBy(r => r.EId).Select(g =>
        {
            var f = g.First();
            var (navn, besk, tema, url) = LesRaa(f.RaaJson, f.HNavn);
            return new SkjemaInn(g.Key, f.EksternId, kilde, navn, besk, tema, url,
                g.OrderBy(x => x.VNavn).Select(x => new SkjemaUtgiver(x.HandlingId, x.VId ?? Guid.Empty, x.VNavn ?? "", x.Organisasjonsnummer)).ToList(),
                g.SelectMany(x => refs[x.HandlingId]).Select(x => new SkjemaKildereferanse(x.TilRettskildeId, x.TilEid, x.KildeHenvisningFritekst))
                    .DistinctBy(x => (x.RettskildeId, x.Eid)).ToList());
        }).OrderBy(s => s.Navn, StringComparer.Ordinal).ThenBy(s => s.EksternId, StringComparer.Ordinal).ToList();
    }

    /// <summary>Navn, beskrivelse, tema og lenke fra rå-JSON. Feltene heter litt ulikt i kildene; det første som finnes, brukes.</summary>
    public static (string Navn, string? Beskrivelse, string? Tema, string? Url) LesRaa(string raa, string reserve)
    {
        try
        {
            using var d = JsonDocument.Parse(raa);
            string? F(params string[] n)
            {
                foreach (var x in n)
                    if (d.RootElement.ValueKind == JsonValueKind.Object && d.RootElement.TryGetProperty(x, out var v) && v.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(v.GetString())) return v.GetString()!.Trim();
                return null;
            }
            return (F("tjenestenavn", "navn", "tittel", "title") ?? reserve, F("beskrivelse", "description"), F("tema", "kategori"), F("url", "lenke"));
        }
        catch (JsonException) { return (reserve, null, null, null); }
    }

    // ----------------------------------------------------------------------------------------------------------------------------------
    // KI
    // ----------------------------------------------------------------------------------------------------------------------------------

    private static string ByggA(SkjemaKildeKonfig kk, SkjemaInn[] b)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Utgiver: {kk.Utgiver}. Kilde: {kk.Navn}.");
        sb.AppendLine(kk.Kontekst);
        sb.AppendLine();
        sb.AppendLine("Skjemaene:");
        for (var i = 0; i < b.Length; i++)
        {
            var s = b[i];
            var o = new JsonObject { ["id"] = $"S{i + 1}", ["navn"] = s.Navn };
            if (!string.IsNullOrWhiteSpace(s.Beskrivelse)) o["beskrivelse"] = Kort(s.Beskrivelse, 400);
            if (!string.IsNullOrWhiteSpace(s.Tema)) o["tema"] = s.Tema;
            if (!string.IsNullOrWhiteSpace(s.Url)) o["url"] = s.Url;
            if (s.Utgivere.Count == 1) o["utgiver"] = s.Utgivere[0].Navn;
            if (s.Kildereferanser.Count > 0) o["kildens_lovhenvisninger"] = string.Join("; ", s.Kildereferanser.Take(4).Select(r => r.Eid + (r.Fritekst is null ? "" : $" ({r.Fritekst})")));
            sb.AppendLine(o.ToJsonString(JsonOpt));
        }
        return sb.ToString();
    }

    private static string ByggB(SkjemaKildeKonfig kk, SkjemaInn[] b, Func<SkjemaInn, KiSkjemaforslag> f, Func<SkjemaInn, Kandidatpakke> p)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Utgiver: {kk.Utgiver}. Kilde: {kk.Navn}.");
        for (var i = 0; i < b.Length; i++)
        {
            var s = b[i];
            var fs = f(s);
            sb.AppendLine();
            sb.AppendLine($"=== Skjema S{i + 1}: «{s.Navn}»");
            if (!string.IsNullOrWhiteSpace(s.Beskrivelse)) sb.AppendLine("Beskrivelse: " + Kort(s.Beskrivelse, 300));
            if (!string.IsNullOrWhiteSpace(s.Tema)) sb.AppendLine("Tema: " + s.Tema);
            var ansv = string.IsNullOrWhiteSpace(fs.Ansvarlig) || fs.Ansvarlig == "utgiver" ? $"utgiveren ({kk.Utgiver})" : fs.Ansvarlig;
            sb.AppendLine($"Foreslått ansvarlig: {ansv}. Art: {fs.Art}.");
            sb.Append(p(s).Tekst);
        }
        return sb.ToString();
    }

    private static readonly JsonSerializerOptions JsonOpt = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static string Kort(string s, int n) => s.Length <= n ? s : s[..n] + " …";

    public static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..16].ToLowerInvariant();

    /// <summary>[ENDRET 2026-12-24] Usage har også kostnaden fra leverandøren for batchen (summen av usage.cost), eller null når ett av kallene
    /// ikke oppga den.</summary>
    // [ENDRET, handlingstype-runden 2027-01-02] internal, så SkjemaHandlingstypeTjeneste kan bruke den samme batchkjøringen.
    internal static async Task<List<(SkjemaInn[] Batch, JsonArray? Svar, (long Inn, long Ut, decimal? Eur) Usage, string? Feil)>> KjorBatcherAsync(
        List<SkjemaInn[]> batcher, Func<SkjemaInn[], string> bygg, string instruks, string felt, IKiAgentKlient ki, int parallelle, CancellationToken ct)
    {
        var res = new ConcurrentBag<(int, SkjemaInn[], JsonArray?, (long, long, decimal?), string?)>();
        using var sem = new SemaphoreSlim(parallelle);
        var oppgaver = batcher.Select(async (b, idx) =>
        {
            await sem.WaitAsync(ct);
            try
            {
                long i = 0, u = 0;
                decimal kost = 0m;
                var kostUkjent = false;
                string? feil = null;
                for (var forsok = 0; forsok < 2; forsok++)
                {
                    try
                    {
                        var svar = await ki.GenererAsync(instruks, bygg(b), ct);
                        i += svar.InputTokens ?? 0; u += svar.OutputTokens ?? 0;
                        if (svar.KostnadEur is { } k) kost += k; else kostUkjent = true;
                        var arr = TolkSvar(svar.Innhold, felt);
                        if (arr is not null) { res.Add((idx, b, arr, (i, u, kostUkjent ? null : kost), null)); return; }
                        feil = "svaret var ikke gyldig JSON";
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
                    {
                        feil = ex.Message.Length > 200 ? ex.Message[..200] : ex.Message;
                    }
                }
                res.Add((idx, b, null, (i, u, kostUkjent ? null : kost), feil));
            }
            finally { sem.Release(); }
        });
        await Task.WhenAll(oppgaver);
        return res.OrderBy(x => x.Item1).Select(x => (x.Item2, x.Item3, x.Item4, x.Item5)).ToList();
    }

    /// <summary>Tolker KI-svaret: JSON-objektet med lista under <paramref name="felt"/>, også når det står i en kodeblokk. Null når det ikke går.</summary>
    public static JsonArray? TolkSvar(string innhold, string felt)
    {
        var t = innhold.Trim();
        var start = t.IndexOf('{');
        var slutt = t.LastIndexOf('}');
        if (start < 0 || slutt <= start) return null;
        try
        {
            var n = JsonNode.Parse(t[start..(slutt + 1)]);
            return n?[felt] as JsonArray;
        }
        catch (JsonException) { return null; }
    }

    private static SkjemaKiAnslag Anslag(int skjema, int unike, int medRegel, int gjenA, int gjenB, SkjemaKiLager lager, KiPris? pris)
    {
        var kallA = (gjenA + BatchA - 1) / BatchA;
        var kallB = (gjenB + BatchB - 1) / BatchB;
        // Tokens per kall fra kallene som er gjort i denne kilden, eller fra prøvekallene 2026-12-23 (A: 2 600 inn og 1 800 ut for 12 skjema;
        // B: 9 000 inn og 900 ut for 5 skjema) når kilden ikke har kall ennå.
        var (aInn, aUt) = lager.Snitt("A") ?? (2600, 1800);
        var (bInn, bUt) = lager.Snitt("B") ?? (9000, 900);
        // Steg B anslås for alle som mangler A også: øvre grense, fordi noen av dem ikke får noen lov funnet.
        var kallBOvre = kallB + (gjenA + BatchB - 1) / BatchB;
        long inn = kallA * aInn + kallBOvre * bInn, ut = kallA * aUt + kallBOvre * bUt;
        // [ENDRET 2026-12-24] Prisen per steg: snittet av kostnaden leverandøren oppga (usage.cost) i kallene som er gjort i kilden, ellers den
        // konfigurerte prisen på tokenene, ellers ukjent (null). Den hardkodede listeprisen for DeepSeek-V4-Flash er fjernet.
        decimal? Steg(string steg, long kall, long tInn, long tUt) =>
            kall == 0 ? 0m : lager.SnittKostnad(steg) is { } s ? kall * s : pris?.Kostnad(kall * tInn, kall * tUt);
        var eurA = Steg("A", kallA, aInn, aUt);
        var eurB = Steg("B", kallBOvre, bInn, bUt);
        decimal? eur = eurA is { } x && eurB is { } y ? Math.Round(x + y, 3) : null;
        var prisgrunnlag = eur is null ? KiPris.Ukjent
            : "Pris per kall fra kostnaden leverandøren oppga (usage.cost) i kallene som er gjort i kilden, ellers " + (pris?.Beskrivelse ?? "(ikke brukt)") + ".";
        return new SkjemaKiAnslag(skjema, unike, medRegel, gjenA, kallA, gjenB, kallBOvre, inn, ut, eur,
            "Kall = batcher à 12 (A) og 5 (B) for skjemaene uten lagret svar; B regnet som øvre grense (alle uten A antas å få en lov). Tokens per " +
            "kall fra kallene som er gjort i kilden, ellers fra prøvekallene. " + prisgrunnlag);
    }

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Oppslaget i korpuset
    // ----------------------------------------------------------------------------------------------------------------------------------

    /// <summary>En lov fra forslaget, funnet i korpuset: rettskilden, og eId-ene som står i utdraget (og dermed kan velges i steg B).</summary>
    public sealed record PakkeLov(string Navn, Guid RettskildeId, string Tittel, string? Kortnavn, string Eli, Dictionary<string, string> Gyldige,
        string? ForeslattParagrafEid)
    {
        /// <summary>Paragrafene som bare står med overskrift i oversikten (kort eId → paragrafens id); kan ikke velges, bare bes om («se»).</summary>
        public Dictionary<string, Guid> Oversikt { get; } = new(StringComparer.Ordinal);
    }

    public sealed record Kandidatpakke(List<PakkeLov> Lover, List<string> Uloeste, List<string> IkkeImportert, bool LovUtenParagraf, string Tekst);

    /// <summary>Søkeordene for rangeringen av paragrafer: ordene på minst fem bokstaver i navnet, beskrivelsen og begrunnelsen fra steg A,
    /// kuttet til de fem første bokstavene (en grov stamme, så «forliksråd» og «forliksrådet» treffer hverandre).</summary>
    public static HashSet<string> Sokeord(SkjemaInn s, KiSkjemaforslag f)
    {
        var tekst = $"{s.Navn} {s.Beskrivelse} {f.Begrunnelse}".ToLowerInvariant();
        return Regex.Matches(tekst, @"\p{L}{5,}").Select(m => m.Value[..5]).Where(o => !Stoppord.Contains(o)).ToHashSet();
    }

    private static readonly HashSet<string> Stoppord = ["skjem", "søkna", "sokna", "melde", "meldi", "statsf", "statsf", "stats", "etter", "hjemm",
        "eller", "skal", "kapit", "paragr", "bestem", "forsk", "loven", "lovgi", "gjeld", "behan", "utgiv", "dette", "denne", "andre", "første",
        "annet", "ledd", "skjemaet", "fylke", "kommu", "tilla", "løyve"];

    private async Task<Kandidatpakke> ByggPakkeAsync(KiSkjemaforslag f, HashSet<string> sokeord, Lovregister lovreg, Nodelager noder, CancellationToken ct)
    {
        var lover = new List<PakkeLov>();
        var uloeste = new List<string>();
        var ikkeImportert = new List<string>();
        var utenParagraf = false;
        var sb = new StringBuilder();
        foreach (var h in f.Hjemler!.Where(h => !string.IsNullOrWhiteSpace(h.Lov)).Take(2))
        {
            var rk = lovreg.Finn(h.Lov!, h.LovdataId);
            if (rk is null) { uloeste.Add(h.Lov!.Trim()); continue; }
            if (rk.Importrolle != "primaer") { ikkeImportert.Add($"{h.Lov!.Trim()} ({rk.Eli})"); continue; }
            var tre = await noder.HentAsync(rk.Id, ct);
            var gyldige = new Dictionary<string, string>(StringComparer.Ordinal);
            var p = string.IsNullOrWhiteSpace(h.Paragraf) ? null : tre.Paragraf(h.Paragraf!);
            var eksisterende = lover.FirstOrDefault(l => l.RettskildeId == rk.Id);
            sb.AppendLine($"-- {rk.Tittel}{(rk.Kortnavn is null ? "" : $" ({Skjemakoblinger.NormaliserLovnavn(rk.Kortnavn)})")}");
            if (p is not null)
            {
                sb.AppendLine($"Foreslått: [{tre.Kort(p.Eid)}] {p.Nummer}{(p.Overskrift is null ? "" : " " + p.Overskrift)}");
                gyldige[tre.Kort(p.Eid)] = p.Eid;
                foreach (var l in tre.Ledd(p.Id))
                {
                    gyldige[tre.Kort(l.Eid)] = l.Eid;
                    sb.AppendLine($"  [{tre.Kort(l.Eid)}] {Kort(l.Tekst, MaksLeddTegn)}");
                }
                var sosken = tre.Sosken(p).Where(x => x.Id != p.Id).Take(MaksSoskenparagrafer)
                    .Concat(tre.Rangert(sokeord, MaksRangerte)).DistinctBy(x => x.Id).Where(x => x.Id != p.Id).ToList();
                if (sosken.Count > 0)
                {
                    sb.AppendLine("Andre paragrafer (i samme del, og de som ligner mest på skjemaet):");
                    foreach (var x in sosken)
                    {
                        gyldige[tre.Kort(x.Eid)] = x.Eid;
                        sb.AppendLine($"  [{tre.Kort(x.Eid)}] {x.Nummer}{(x.Overskrift is null ? "" : " " + x.Overskrift)}: {Kort(tre.ForsteTekst(x.Id), MaksSoskenTegn)}");
                    }
                }
            }
            else
            {
                utenParagraf = true;
                sb.AppendLine((h.Paragraf is null ? "Ingen paragraf foreslått." : $"§ {h.Paragraf} finnes ikke.")
                              + (tre.Paragrafer.Count <= MaksLovparagrafer ? " Paragrafene i rettskilden:" : $" Rettskilden har {tre.Paragrafer.Count} paragrafer; her er de som ligner mest på skjemaet:"));
                var utvalg = tre.Paragrafer.Count <= MaksLovparagrafer ? tre.Paragrafer : tre.Rangert(sokeord, MaksLovparagrafer);
                foreach (var x in utvalg)
                {
                    gyldige[tre.Kort(x.Eid)] = x.Eid;
                    sb.AppendLine($"  [{tre.Kort(x.Eid)}] {x.Nummer}{(x.Overskrift is null ? "" : " " + x.Overskrift)}: {Kort(tre.ForsteTekst(x.Id), MaksSoskenTegn)}");
                }
            }
            var pl = eksisterende ?? new PakkeLov(h.Lov!, rk.Id, rk.Tittel, rk.Kortnavn, rk.Eli, gyldige, p?.Eid);
            if (eksisterende is not null) foreach (var (g, e) in gyldige) eksisterende.Gyldige[g] = e;
            else lover.Add(pl);
            var resten = tre.Paragrafer.Where(x => !pl.Gyldige.ContainsKey(tre.Kort(x.Eid)) && !pl.Oversikt.ContainsKey(tre.Kort(x.Eid)) && x.Overskrift is not null)
                .Take(MaksOversikt).ToList();
            if (resten.Count > 0)
            {
                sb.AppendLine("Oversikt over resten av rettskilden (bare overskrifter; kan ikke velges, men kan føres opp i «se»):");
                foreach (var x in resten)
                {
                    pl.Oversikt[tre.Kort(x.Eid)] = x.Id;
                    sb.AppendLine($"  [{tre.Kort(x.Eid)}] {x.Overskrift}");
                }
            }
        }
        return new Kandidatpakke(lover, uloeste, ikkeImportert, utenParagraf, sb.ToString());
    }

    /// <summary>Pakken til den andre kontrollrunden: paragrafene steg B ba om («se»), med alle leddene. Bare paragrafer fra oversikten.</summary>
    private async Task<Kandidatpakke?> ByggPakke2Async(Kandidatpakke forrige, IReadOnlyList<string> se, Nodelager noder, CancellationToken ct)
    {
        var lover = new List<PakkeLov>();
        var sb = new StringBuilder();
        foreach (var l in forrige.Lover)
        {
            var valgte = se.Select(x => x.Trim().Trim('[', ']')).Where(l.Oversikt.ContainsKey).Distinct().Take(3).ToList();
            if (valgte.Count == 0) continue;
            var tre = await noder.HentAsync(l.RettskildeId, ct);
            var gyldige = new Dictionary<string, string>(StringComparer.Ordinal);
            sb.AppendLine($"-- {l.Tittel}{(l.Kortnavn is null ? "" : $" ({Skjemakoblinger.NormaliserLovnavn(l.Kortnavn)})")}");
            foreach (var v in valgte)
            {
                var p = tre.Paragrafer.First(x => x.Id == l.Oversikt[v]);
                gyldige[tre.Kort(p.Eid)] = p.Eid;
                sb.AppendLine($"[{tre.Kort(p.Eid)}] {p.Nummer}{(p.Overskrift is null ? "" : " " + p.Overskrift)}");
                foreach (var ledd in tre.Ledd(p.Id))
                {
                    gyldige[tre.Kort(ledd.Eid)] = ledd.Eid;
                    sb.AppendLine($"  [{tre.Kort(ledd.Eid)}] {Kort(ledd.Tekst, MaksLeddTegn)}");
                }
            }
            lover.Add(new PakkeLov(l.Navn, l.RettskildeId, l.Tittel, l.Kortnavn, l.Eli, gyldige, null));
        }
        return lover.Count == 0 ? null : new Kandidatpakke(lover, forrige.Uloeste, forrige.IkkeImportert, false, sb.ToString());
    }

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Resultatet
    // ----------------------------------------------------------------------------------------------------------------------------------

    private SkjemaResultat ResultatFraKi(SkjemaInn s, KiSkjemaforslag? f, Kandidatpakke? pakke, KiSkjemakontroll? kontroll, SkjemaKildeKonfig kk,
        SkjemaTerskel t, Aktoroppslag ao, Stottelager stotte, Guid? klasseId, string nokkel, string oppdagelse, Lovregister? lovreg = null)
    {
        var art = Normaliser(f?.Art, [Skjemakoblinger.Myndighetsutovelse, Skjemakoblinger.Tilskudd, Skjemakoblinger.Intern, Skjemakoblinger.Informasjon],
            Skjemakoblinger.Annet);
        var konfidens = Normaliser(f?.Konfidens, ["hoy", "middels", "lav"], null);
        var (aktorer, erUtgiver, uloestAktor) = LosAktor(s, f?.Ansvarlig, kk, ao);

        // Hjemlene: eId-ene kontrollen valgte, når de står i utdraget. Uten kontroll (ingen lov funnet) er det ingen hjemmel.
        var hjemler = new List<SkjemaHjemmelUt>();
        if (pakke is not null && kontroll?.Valgt is { } valgt)
        {
            foreach (var v in valgt.Take(2))
            {
                var vv = v.Trim().Trim('[', ']');
                var lov = pakke.Lover.FirstOrDefault(l => l.Gyldige.ContainsKey(vv));
                if (lov is null || hjemler.Any(h => h.KortEid == vv && h.RettskildeId == lov.RettskildeId)) continue;
                var eid = lov.Gyldige[vv];
                var aktorIder = aktorer.Select(a => a.Id).Append(klasseId ?? Guid.Empty).ToList();
                hjemler.Add(new SkjemaHjemmelUt(lov.RettskildeId, lov.Tittel, lov.Kortnavn, lov.Eli, eid, vv, Skjemakoblinger.Etikett(vv),
                    stotte.Finn(aktorIder, lov.RettskildeId, eid)));
            }
        }
        // [Ny, kilde 4] Kildelaget for hjemmelen: bestemmelsene (paragraf eller ledd) kilden selv viser til, høyst to, i kildens rekkefølge.
        // De erstatter KI-forslaget når kilden har slike; kapitler og lover uten paragraf teller ikke.
        var fraKilden = false;
        if (kk.HjemmelFraKilden && lovreg is not null)
        {
            var kildehjemler = new List<SkjemaHjemmelUt>();
            foreach (var r in s.Kildereferanser)
            {
                var i = r.Eid.IndexOf("/nor/", StringComparison.Ordinal);
                if (i < 0 || !r.Eid.Contains('§') || lovreg.FinnEli(r.Eid[..(i + 4)]) is not { } rk) continue;
                var kort = Skjemakoblinger.KortEid(r.Eid, rk.Eli);
                if (kildehjemler.Any(h => h.Eid == r.Eid) || kildehjemler.Count == 2) continue;
                kildehjemler.Add(new SkjemaHjemmelUt(rk.Id, rk.Tittel, rk.Kortnavn, rk.Eli, r.Eid, kort, Skjemakoblinger.Etikett(kort),
                    stotte.Finn(aktorer.Select(a => a.Id).Append(klasseId ?? Guid.Empty).ToList(), rk.Id, r.Eid)));
            }
            if (kildehjemler.Count > 0) { hjemler = kildehjemler; fraKilden = true; }
        }
        var kiSvar = f is not null;
        var utenLov = !fraKilden && kiSvar && f!.Hjemler is not { Count: > 0 };
        var signal = new Signal(art, konfidens, aktorer.Count > 0, erUtgiver, kontroll is null ? null : Normaliser(kontroll.Aktor, ["ja", "delegert", "nei", "usikker"], "usikker"),
            hjemler.Count > 0, utenLov, kontroll is null ? null : Normaliser(kontroll.Hjemmel, ["ja", "delvis", "nei"], "nei"), hjemler.Any(h => h.StotteKantId is not null),
            kiSvar, pakke?.Uloeste ?? [], uloestAktor, pakke?.LovUtenParagraf ?? false, pakke?.IkkeImportert);
        // [Ny, kilde 4] Kildesamsvar: kontrollen sier ja, og en valgt bestemmelse er i samme paragraf som en lovreferanse i kilden selv.
        var samsvar = signal.KontrollHjemmel == "ja" && hjemler.Any(h => s.Kildereferanser.Any(k => Paragrafdel(k.Eid) == Paragrafdel(h.Eid)));
        signal = signal with { KildeSamsvar = samsvar && kk.HjemmelVedKildesamsvar, AktorFraKilden = kk.AktorFraKilden, HjemmelFraKilden = fraKilden };
        var (ak, ag, hs, hg) = Klassifiser(t, signal);
        return new SkjemaResultat(s.EksternKildeId, s.EksternId, s.Navn, s.Beskrivelse, s.Tema, s.Url, s.Kildetype, art,
            erUtgiver ? Skjemakoblinger.KildeTilbysAv : oppdagelse, f?.Ansvarlig, aktorer, ak, ag, hjemler, utenLov, hs, hg, konfidens,
            signal.KontrollHjemmel, signal.KontrollAktor, f?.Begrunnelse, kontroll?.Begrunnelse, null,
            [.. pakke?.Uloeste ?? [], .. (pakke?.IkkeImportert ?? []).Select(x => x + " [ikke importert]")], uloestAktor, oppdagelse, nokkel, samsvar, fraKilden);
    }

    /// <summary>Paragrafen en eId hører til (leddet og punktet strøket).</summary>
    private static string Paragrafdel(string eid)
    {
        var i = eid.IndexOf("/ledd-", StringComparison.Ordinal);
        return i < 0 ? eid : eid[..i];
    }

    private async Task<SkjemaResultat> ResultatFraRegelAsync(SkjemaInn s, SkjemaRegel regel, SkjemaKildeKonfig kk, Lovregister lovreg, Nodelager noder,
        Aktoroppslag ao, Stottelager stotte, Guid? klasseId, string nokkel, List<string> hull, CancellationToken ct)
    {
        var (aktorer, erUtgiver, uloestAktor) = LosAktor(s, regel.Ansvarlig, kk, ao, fraRegel: true);
        var hjemler = new List<SkjemaHjemmelUt>();
        foreach (var h in regel.Hjemler)
        {
            var rk = lovreg.FinnEli(h.Eli);
            var eid = h.Eid.StartsWith("https://", StringComparison.Ordinal) ? h.Eid : h.Eli + "/" + h.Eid;
            if (rk is null || !await noder.FinnesAsync(rk.Id, eid, ct))
            {
                var melding = $"Regelen {regel.Id} peker på {eid}, som ikke finnes i korpuset.";
                if (!hull.Contains(melding)) hull.Add(melding);
                continue;
            }
            var kort = Skjemakoblinger.KortEid(eid, rk.Eli);
            hjemler.Add(new SkjemaHjemmelUt(rk.Id, rk.Tittel, rk.Kortnavn, rk.Eli, eid, kort, Skjemakoblinger.Etikett(kort),
                stotte.Finn(aktorer.Select(a => a.Id).Append(klasseId ?? Guid.Empty).ToList(), rk.Id, eid)));
        }
        // [Kilde 5] Regelen kan selv si «usikker» med grunn, og skille «uten lovhjemmel» fra «ikke avgjort» (SkjemaRegel).
        var utenLov = regel.UtenLovhjemmel ?? regel.Hjemler.Count == 0;
        var aktorSikker = aktorer.Count == 0 ? Skjemakoblinger.Usikker : regel.AktorSikkerhet ?? Skjemakoblinger.Sikker;
        var aktorGrunn = aktorer.Count == 0 ? $"Den ansvarlige, «{uloestAktor}», finnes ikke i katalogen."
            : aktorSikker == Skjemakoblinger.Sikker ? null : regel.AktorGrunn;
        var funnet = utenLov || (regel.Hjemler.Count > 0 && hjemler.Count == regel.Hjemler.Count);
        var hjemmelSikker = funnet ? regel.HjemmelSikkerhet ?? Skjemakoblinger.Sikker : Skjemakoblinger.Usikker;
        var hjemmelGrunn = hjemmelSikker == Skjemakoblinger.Sikker ? null
            : regel.HjemmelGrunn ?? (regel.Hjemler.Count == 0 ? "Ingen hjemmel er avgjort." : "Regelens hjemmel finnes ikke i korpuset.");
        return new SkjemaResultat(s.EksternKildeId, s.EksternId, s.Navn, s.Beskrivelse, s.Tema, s.Url, s.Kildetype, regel.Art,
            erUtgiver ? Skjemakoblinger.KildeTilbysAv : Skjemakoblinger.RegelPrefiks + regel.Id, regel.Ansvarlig, aktorer, aktorSikker,
            aktorGrunn, hjemler, utenLov, hjemmelSikker, hjemmelGrunn, null, null, null, regel.Begrunnelse, null,
            regel.Id, [], uloestAktor, Skjemakoblinger.RegelPrefiks + regel.Id, nokkel);
    }

    /// <summary>Den ansvarlige som aktører: utgiverne (én per handling) når forslaget er utgiveren, ellers aktøren eller klassen navnet peker på.
    /// Uløst navn gir tom liste og navnet tilbake.
    /// <para>[Endret, avgjørelsesrunden 2026-12-26] <paramref name="fraRegel"/>: en regel som navngir én bestemt aktør som ikke er blant utgiverne
    /// («Statsforvalteren i Rogaland» for et skjema alle embetene publiserer), binder den aktøren. Utgiverformene («statsforvalteren …») gjør den
    /// ikke til utgiveren. KI-svarene vurderes som før.</para></summary>
    internal static (List<SkjemaAktorUt> Aktorer, bool ErUtgiver, string? Uloest) LosAktor(SkjemaInn s, string? ansvarlig, SkjemaKildeKonfig kk, Aktoroppslag ao,
        bool fraRegel = false)
    {
        var a = (ansvarlig ?? "").Trim();
        var treff = a.Length == 0 ? null : ao.Finn(a);
        var navngittAnnen = fraRegel && treff is { } tr && tr.Utfall == Skjemakoblinger.UtfallAktor && s.Utgivere.All(u => u.VirksomhetId != tr.Id);
        // Er utgiveren en klasse (kilde 4: eieren i Altinn er «Kommunene» eller Statsforvalterens fellestjenester), er klassen selv utgiveren.
        var erUtgiver = !navngittAnnen && (a.Length == 0 || a.Equals("utgiver", StringComparison.OrdinalIgnoreCase)
                        || kk.Utgiverformer.Any(f => a.StartsWith(f, StringComparison.OrdinalIgnoreCase))
                        || s.Utgivere.Any(u => u.Navn.Equals(a, StringComparison.OrdinalIgnoreCase))
                        || (treff is { } tk && s.Utgivere.Any(u => u.Utfall == Skjemakoblinger.UtfallKlasse && u.VirksomhetId == tk.Id)));
        if (erUtgiver)
            return (s.Utgivere.Select(u => new SkjemaAktorUt(u.Utfall, u.VirksomhetId, u.Navn, u.Orgnr, u.HandlingId)).ToList(), true, null);
        if (treff is null) return ([], false, a);
        // [Ny, kilde 3] Et navn som slås opp til utgiveren selv (en navneform, som «Statistisk sentralbyrå» for STATISTISK SENTRALBYRÅ), er utgiveren.
        if (treff.Value.Utfall == Skjemakoblinger.UtfallAktor && s.Utgivere.Count > 0 && s.Utgivere.All(u => u.VirksomhetId == treff.Value.Id))
            return (s.Utgivere.Select(u => new SkjemaAktorUt(Skjemakoblinger.UtfallAktor, u.VirksomhetId, u.Navn, u.Orgnr, u.HandlingId)).ToList(), true, null);
        return (s.Utgivere.Select(u => new SkjemaAktorUt(treff.Value.Utfall, treff.Value.Id, treff.Value.Navn, treff.Value.Orgnr, u.HandlingId)).ToList(), false, null);
    }

    private static string Normaliser(string? v, string[] lovlige, string? ellers)
    {
        var x = (v ?? "").Trim().ToLowerInvariant().Replace("ø", "o");
        return lovlige.FirstOrDefault(l => l == x) ?? ellers!;
    }

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Skrivingen
    // ----------------------------------------------------------------------------------------------------------------------------------

    private async Task<(int Nye, int Oppdatert, int Uendret, int Foreldet)> SkrivAsync(string kilde, List<SkjemaInn> skjema, List<SkjemaResultat> res,
        string brukernavn, CancellationToken ct)
    {
        var naa = DateTimeOffset.UtcNow;
        // [ENDRET, handlingstype-runden 2027-01-02, docs/40 §16] Bare lagene aktør og hjemmel. Lagene handlingstype og utfort_av i samme tabell
        // skrives av SkjemaHandlingstypeTjeneste; uten filteret ville denne kjøringen gjort dem foreldet.
        var eksisterende = await db.Skjemakoblinger
            .Where(x => x.Kildetype == kilde && (x.Lag == Skjemakoblinger.LagAktor || x.Lag == Skjemakoblinger.LagHjemmel)).ToListAsync(ct);
        var perNokkel = eksisterende.ToDictionary(x => (x.HandlingId, x.Lag, x.Nokkel));
        var berort = new HashSet<Guid>();
        int nye = 0, oppd = 0, uendret = 0, foreldet = 0;
        var onsket = new HashSet<(Guid, string, string)>();
        var perSkjema = skjema.ToDictionary(s => s.EksternKildeId);
        foreach (var r in res)
        {
            var s = perSkjema[r.EksternKildeId];
            foreach (var u in s.Utgivere)
            {
                var rader = new List<SkjemakoblingEntitet>();
                foreach (var a in r.Aktorer.Where(a => a.HandlingId == u.HandlingId))
                    rader.Add(Ny(r, u.HandlingId, Skjemakoblinger.LagAktor, (a.Utfall == Skjemakoblinger.UtfallKlasse ? "b:" : "v:") + a.Id, a.Utfall,
                        a.Utfall == Skjemakoblinger.UtfallKlasse ? null : a.Id, a.Utfall == Skjemakoblinger.UtfallKlasse ? a.Id : null, null, null, null,
                        r.AktorSikkerhet, r.AktorGrunn, r.Lag1Kilde, Proveniens(r, a)));
                if (r.UtenLovhjemmel)
                    rader.Add(Ny(r, u.HandlingId, Skjemakoblinger.LagHjemmel, "ingen", Skjemakoblinger.UtfallUtenLovhjemmel, null, null, null, null, null,
                        r.HjemmelSikkerhet, r.HjemmelGrunn, r.Oppdagelseskilde, Proveniens(r, null)));
                foreach (var h in r.Hjemler)
                    rader.Add(Ny(r, u.HandlingId, Skjemakoblinger.LagHjemmel, $"r:{h.RettskildeId}:{h.Eid}", Skjemakoblinger.UtfallHjemmel, null, null,
                        h.RettskildeId, h.Eid, h.StotteKantId, r.HjemmelSikkerhet, r.HjemmelGrunn, r.Oppdagelseskilde, Proveniens(r, null)));
                foreach (var ny in rader)
                {
                    onsket.Add((ny.HandlingId, ny.Lag, ny.Nokkel));
                    if (perNokkel.TryGetValue((ny.HandlingId, ny.Lag, ny.Nokkel), out var gml))
                    {
                        if (gml.Godkjenning != Strukturkanter.MaskineltForeslatt) { uendret++; continue; } // et menneske har tatt stilling: rør ikke
                        // [Ny, kh-04] Svaret har ingen lagret modell: behold KI-oppdagelseskilden i basen, ikke skriv den om til modellen som er
                        // konfigurert nå. Gjelder bare når både den gamle og den nye raden er KI-rader.
                        if (r.KiModellUkjent && ErKiKilde(ny.OppdagelsesKilde) && ErKiKilde(gml.OppdagelsesKilde)) ny.OppdagelsesKilde = gml.OppdagelsesKilde;
                        var endret = gml.Sikkerhet != ny.Sikkerhet || gml.Grunn != ny.Grunn || gml.Grunnlag != ny.Grunnlag || gml.Art != ny.Art
                                     || gml.OppdagelsesKilde != ny.OppdagelsesKilde || gml.Regel != ny.Regel || gml.StotteKantId != ny.StotteKantId
                                     || gml.Konfidens != ny.Konfidens || gml.Proveniens != ny.Proveniens || gml.Entitetsstatus != "gjeldende";
                        if (!endret) { uendret++; continue; }
                        gml.Sikkerhet = ny.Sikkerhet; gml.Grunn = ny.Grunn; gml.Grunnlag = ny.Grunnlag; gml.Art = ny.Art; gml.OppdagelsesKilde = ny.OppdagelsesKilde;
                        gml.Regel = ny.Regel; gml.StotteKantId = ny.StotteKantId; gml.Konfidens = ny.Konfidens; gml.Proveniens = ny.Proveniens;
                        gml.Entitetsstatus = "gjeldende"; gml.SistEndretTidspunkt = naa;
                        oppd++;
                    }
                    else
                    {
                        ny.OpprettetAv = brukernavn; ny.OpprettetTidspunkt = naa;
                        db.Skjemakoblinger.Add(ny);
                        nye++;
                    }
                }
                berort.Add(u.HandlingId);
            }
        }
        foreach (var gml in eksisterende.Where(x => x.Entitetsstatus == "gjeldende" && x.Godkjenning == Strukturkanter.MaskineltForeslatt
                                                    && !onsket.Contains((x.HandlingId, x.Lag, x.Nokkel))))
        {
            gml.Entitetsstatus = "foreldet"; gml.SistEndretTidspunkt = naa; foreldet++;
        }
        await db.SaveChangesAsync(ct);
        return (nye, oppd, uendret, foreldet);

        static SkjemakoblingEntitet Ny(SkjemaResultat r, Guid handlingId, string lag, string nokkel, string utfall, Guid? v, Guid? b, Guid? rk, string? eid,
            Guid? stotte, string sikkerhet, string? grunn, string oppdagelse, string proveniens) => new()
        {
            Id = Guid.NewGuid(), HandlingId = handlingId, EksternKildeId = r.EksternKildeId, Kildetype = r.Kilde, Lag = lag, Nokkel = nokkel,
            Utfall = utfall, Art = r.Art, VirksomhetId = v, BegrepId = b, RettskildeId = rk, Eid = eid, StotteKantId = stotte, Sikkerhet = sikkerhet,
            Grunn = grunn, Grunnlag = lag == Skjemakoblinger.LagAktor ? r.Begrunnelse : r.KontrollBegrunnelse ?? r.Begrunnelse, Konfidens = r.Konfidens,
            Regel = r.Regel, OppdagelsesKilde = oppdagelse, Proveniens = proveniens, OpprettetAv = "", Godkjenning = Strukturkanter.MaskineltForeslatt,
        };

        static bool ErKiKilde(string? k) => k is not null && k.StartsWith("ki:", StringComparison.Ordinal) && k.EndsWith(Skjemakoblinger.KiSuffiks, StringComparison.Ordinal);

        static string Proveniens(SkjemaResultat r, SkjemaAktorUt? a)
        {
            var deler = new List<string>();
            if (a is not null && r.Lag1Kilde == Skjemakoblinger.KildeTilbysAv)
                deler.Add(a.Utfall == Skjemakoblinger.UtfallKlasse ? $"eieren i kilden er klassen «{a.Navn}» (importplanen)"
                    : $"utgiveren i kilden (tilbys_av, orgnr {a.Orgnr ?? "ukjent"})");
            if (r.Regel is not null) deler.Add($"regelen {r.Regel} i data/fasit/skjema/skjemakobling.json");
            else if (r.Konfidens is not null || r.Kontroll is not null) deler.Add($"KI steg A (konfidens {r.Konfidens ?? "ukjent"}, svar {r.Innholdsnokkel})" + (r.Kontroll is null ? "" : $", kontroll mot lovteksten: hjemmel {r.Kontroll}, aktør {r.KontrollAktor}"));
            if (r.HjemmelFraKilden) deler.Add("hjemmelen er bestemmelsene kilden selv viser til (lovreferansene i kilden, docs/40 §10)");
            return string.Join("; ", deler);
        }
    }

    // ----------------------------------------------------------------------------------------------------------------------------------
    // Hjelpeklasser: lovregisteret, nodene, aktørene, støtten og KI-lageret
    // ----------------------------------------------------------------------------------------------------------------------------------

    public sealed record LovRad(Guid Id, string Tittel, string? Kortnavn, string Eli, string Kildetype, string Importrolle, string? IkraftStatus = null,
        bool Endring = false);

    /// <summary>Gjeldende lover og forskrifter i korpuset (delte, ikke lokale), slått opp på kortnavn og tittel. Rene endringsvedtak får ingen
    /// navnenøkkel (tittelen «Forskrift om endring i … (pasientreiseforskriften)» ville ellers konkurrert med forskriften selv). Flere treff
    /// avgjøres i rekkefølge: kortnavnet foran tittelen, Lovdata-id-en fra KI, i kraft, lov foran forskrift. Står det fortsatt likt, er det
    /// ikke funnet (CLAUDE.md §8).</summary>
    public sealed class Lovregister
    {
        private readonly Dictionary<string, List<(LovRad Rad, int Styrke)>> _perNavn = new(StringComparer.Ordinal);
        private readonly Dictionary<string, LovRad> _perEli = new(StringComparer.Ordinal);

        public Lovregister(IEnumerable<LovRad> rader)
        {
            foreach (var r in rader.OrderBy(r => r.Importrolle == "primaer" ? 0 : 1))
            {
                _perEli.TryAdd(r.Eli, r);
                if (r.Importrolle != "primaer" || r.Endring) continue; // en referanse har ELI som tittel og ingen tekst
                var nokler = Skjemakoblinger.Lovnokler(r.Tittel, r.Kortnavn).ToList();
                for (var i = 0; i < nokler.Count; i++)
                {
                    var styrke = i == 0 && r.Kortnavn is not null ? 0 : 1;
                    if (!_perNavn.TryGetValue(nokler[i], out var l)) _perNavn[nokler[i]] = l = [];
                    if (!l.Any(x => x.Rad == r)) l.Add((r, styrke));
                }
            }
        }

        public static async Task<Lovregister> LesAsync(RegelIdeDbContext db, CancellationToken ct) =>
            new(await db.Rettskilder.AsNoTracking()
                .Where(r => r.Entitetsstatus == "gjeldende" && r.VirksomhetId == null && r.Eli != null
                            && (r.Kildetype == "Lov" || r.Kildetype == "Forskrift"))
                .Select(r => new LovRad(r.Id, r.Tittel, r.Kortnavn, r.Eli!, r.Kildetype, r.Importrolle, r.IkraftStatus,
                    r.RentEndringsvedtak == true || r.Tittel.StartsWith("Forskrift om endring") || r.Tittel.StartsWith("Lov om endring")
                    || (r.Kortnavn != null && r.Kortnavn.StartsWith("Endr."))))
                .ToListAsync(ct));

        public LovRad? FinnEli(string eli) => _perEli.GetValueOrDefault(eli);

        /// <summary>Navnet først, så Lovdata-id-en. Svaret kan være en referanse (ikke importert); kalleren skiller.</summary>
        public LovRad? Finn(string navn, string? lovdataId = null)
        {
            var idEli = Skjemakoblinger.EliFraLovdataId(lovdataId);
            var n = Skjemakoblinger.NormaliserLovnavn(navn);
            foreach (var kandidat in new[] { n, Regex.Replace(n, @"^forskrift til ", "forskrift om ") })
            {
                if (!_perNavn.TryGetValue(kandidat, out var l)) continue;
                IEnumerable<LovRad> rest = l.Where(x => x.Styrke == l.Min(y => y.Styrke)).Select(x => x.Rad).ToList();
                foreach (var filter in new Func<LovRad, bool>[] { x => x.Eli == idEli, x => x.IkraftStatus == "ja", x => x.Kildetype == "Lov" })
                {
                    if (rest.Count() == 1) break;
                    var smalere = rest.Where(filter).ToList();
                    if (smalere.Count > 0) rest = smalere;
                }
                return rest.Count() == 1 ? rest.First() : null;
            }
            return idEli is null ? null : FinnEli(idEli);
        }
    }

    public sealed record NodeRad(Guid Id, Guid? ParentId, string Eid, string NodeType, string? Nummer, string? Overskrift, string? Tekst, int Sortering);

    /// <summary>Nodetreet for én rettskilde, lastet ved behov og holdt i minnet under kjøringen.</summary>
    public sealed class Nodetre(string? eli, List<NodeRad> noder)
    {
        private readonly Dictionary<Guid, List<NodeRad>> _barn = noder.Where(n => n.ParentId is not null).GroupBy(n => n.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(n => n.Sortering).ToList());
        public List<NodeRad> Paragrafer { get; } = noder.Where(n => n.NodeType == "paragraf").OrderBy(n => n.Sortering).ToList();
        public HashSet<string> Eider { get; } = noder.Select(n => n.Eid).ToHashSet(StringComparer.Ordinal);

        public string Kort(string eid) => Skjemakoblinger.KortEid(eid, eli);

        public NodeRad? Paragraf(string nummer)
        {
            var n = Skjemakoblinger.NormaliserParagraf(nummer);
            var treff = Paragrafer.Where(p => p.Nummer is not null && Skjemakoblinger.NormaliserParagraf(p.Nummer) == n).ToList();
            return treff.Count == 1 ? treff[0] : null;
        }

        /// <summary>Leddene i paragrafen med teksten, også punktene under hvert ledd.</summary>
        public IEnumerable<(string Eid, string Tekst)> Ledd(Guid paragrafId)
        {
            foreach (var l in _barn.GetValueOrDefault(paragrafId) ?? [])
            {
                if (l.NodeType != "ledd") continue;
                var tekst = l.Tekst ?? "";
                foreach (var p in _barn.GetValueOrDefault(l.Id) ?? []) tekst += " " + (p.Tekst ?? "");
                yield return (l.Eid, tekst.Trim());
            }
        }

        public string ForsteTekst(Guid paragrafId) => Ledd(paragrafId).Select(l => l.Tekst).FirstOrDefault() ?? "";

        /// <summary>Paragrafene som ligner mest på søkeordene: treff i overskriften teller tre, treff i teksten én. Bare paragrafer med treff,
        /// i lovens rekkefølge.</summary>
        public List<NodeRad> Rangert(HashSet<string> sokeord, int n)
        {
            if (sokeord.Count == 0) return [];
            int Poeng(NodeRad p)
            {
                var o = (p.Overskrift ?? "").ToLowerInvariant();
                var t = string.Join(" ", Ledd(p.Id).Select(l => l.Tekst)).ToLowerInvariant();
                return sokeord.Sum(s => (o.Contains(s) ? 3 : 0) + (t.Contains(s) ? 1 : 0));
            }
            return Paragrafer.Select(p => (p, Poeng: Poeng(p))).Where(x => x.Poeng > 0).OrderByDescending(x => x.Poeng).Take(n)
                .Select(x => x.p).OrderBy(p => p.Sortering).ToList();
        }

        public IEnumerable<NodeRad> Sosken(NodeRad p) => p.ParentId is null ? [] : (_barn.GetValueOrDefault(p.ParentId.Value) ?? []).Where(x => x.NodeType == "paragraf");
    }

    public sealed class Nodelager(RegelIdeDbContext db)
    {
        private readonly Dictionary<Guid, Nodetre> _trar = [];

        public async Task<Nodetre> HentAsync(Guid rettskildeId, CancellationToken ct)
        {
            if (_trar.TryGetValue(rettskildeId, out var t)) return t;
            var eli = await db.Rettskilder.AsNoTracking().Where(r => r.Id == rettskildeId).Select(r => r.Eli).FirstOrDefaultAsync(ct);
            var noder = await db.RettskildeNoder.AsNoTracking()
                .Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && !n.ErMerknad && !n.Opphevet)
                .Select(n => new NodeRad(n.Id, n.ParentNodeId, n.Eid, n.NodeType, n.Nummer, n.Overskrift, n.Tekst, n.Sorteringsrekkefolge)).ToListAsync(ct);
            return _trar[rettskildeId] = new Nodetre(eli, noder);
        }

        public async Task<bool> FinnesAsync(Guid rettskildeId, string eid, CancellationToken ct) => (await HentAsync(rettskildeId, ct)).Eider.Contains(eid);
    }

    /// <summary>Navn til aktør eller klasse: aliasene i konfigurasjonen, så registernavn og navneformer (nøyaktig, uten store og små bokstaver),
    /// så klassene og rollene. Flertydig er ikke funnet.</summary>
    public sealed class Aktoroppslag
    {
        private readonly Dictionary<string, List<(string Utfall, Guid Id, string Navn, string? Orgnr)>> _navn = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Guid> _klasser = new(StringComparer.OrdinalIgnoreCase);

        public static async Task<Aktoroppslag> LesAsync(RegelIdeDbContext db, IReadOnlyList<SkjemaAktoralias> alias, CancellationToken ct)
        {
            var o = new Aktoroppslag();
            var virk = await db.Virksomheter.AsNoTracking().Where(v => v.Godkjenning != Strukturkanter.Avvist && v.Livsstatus == null)
                .Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer }).ToListAsync(ct);
            var perId = virk.ToDictionary(v => v.Id);
            var perOrgnr = virk.Where(v => v.Organisasjonsnummer != null).ToDictionary(v => v.Organisasjonsnummer!);
            foreach (var v in virk) o.Legg(v.Navn, Skjemakoblinger.UtfallAktor, v.Id, v.Navn, v.Organisasjonsnummer);
            // [Ny, kilde 3] «orgnr:<nummer>» i en regel peker på aktøren entydig, også når to aktører har samme navn (Tolletaten: etaten og hovedkontoret).
            foreach (var v in virk.Where(v => v.Organisasjonsnummer != null)) o.Legg("orgnr:" + v.Organisasjonsnummer, Skjemakoblinger.UtfallAktor, v.Id, v.Navn, v.Organisasjonsnummer);
            var former = await db.Begreper.AsNoTracking()
                .Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null && b.Navneformgrunn != "generisk"
                            && b.Entitetsstatus == "gjeldende" && b.Godkjenning != Strukturkanter.Avvist)
                .Select(b => new { b.Term, Id = b.VirksomhetReferanseId!.Value }).ToListAsync(ct);
            foreach (var f in former)
                if (perId.TryGetValue(f.Id, out var v)) o.Legg(f.Term, Skjemakoblinger.UtfallAktor, v.Id, v.Navn, v.Organisasjonsnummer);
            var klasser = await db.Begreper.AsNoTracking()
                .Where(b => (b.Begrepskategori == "klasse" || b.Begrepskategori == "rolle") && b.Entitetsstatus == "gjeldende"
                            && b.Godkjenning != Strukturkanter.Avvist && b.LovkildeId == null)
                .Select(b => new { b.Id, b.Term }).ToListAsync(ct);
            foreach (var k in klasser)
            {
                o._klasser.TryAdd(k.Term, k.Id);
                o.Legg(k.Term, Skjemakoblinger.UtfallKlasse, k.Id, k.Term, null);
                o.Legg(k.Term + "en", Skjemakoblinger.UtfallKlasse, k.Id, k.Term, null);
                o.Legg(k.Term + "n", Skjemakoblinger.UtfallKlasse, k.Id, k.Term, null);
            }
            foreach (var a in alias)
            {
                (string, Guid, string, string?)? mal = null;
                if (a.Orgnr is not null && perOrgnr.TryGetValue(a.Orgnr, out var v)) mal = (Skjemakoblinger.UtfallAktor, v.Id, v.Navn, v.Organisasjonsnummer);
                else if (a.Klasse is not null && o._klasser.TryGetValue(a.Klasse, out var kid)) mal = (Skjemakoblinger.UtfallKlasse, kid, a.Klasse, null);
                if (mal is null) continue;
                foreach (var f in a.Former) o._navn[f] = [mal.Value]; // aliaset vinner over navnetreffene
            }
            return o;
        }

        private void Legg(string navn, string utfall, Guid id, string visning, string? orgnr)
        {
            var n = navn.Trim();
            if (!_navn.TryGetValue(n, out var l)) _navn[n] = l = [];
            if (!l.Any(x => x.Id == id)) l.Add((utfall, id, visning, orgnr));
        }

        public (string Utfall, Guid Id, string Navn, string? Orgnr)? Finn(string navn)
        {
            var n = Regex.Replace(navn.Trim(), @"\s+", " ");
            if (_navn.TryGetValue(n, out var l) && l.Count == 1) return l[0];
            return null;
        }

        public Guid? Klasse(string term) => _klasser.TryGetValue(term, out var id) ? id : null;
    }

    /// <summary>Kompetansekantene (K, P, F) med hjemmel for utgiverne og klassen: støtten for en hjemmel er en kant fra samme aktør eller klasse
    /// i samme paragraf.</summary>
    public sealed class Stottelager
    {
        private readonly ILookup<(Guid Fra, Guid Rettskilde), (Guid Id, string Eid)> _kanter;
        private Stottelager(ILookup<(Guid, Guid), (Guid, string)> k) => _kanter = k;

        public static async Task<Stottelager> LesAsync(RegelIdeDbContext db, List<Guid> virksomheter, Guid? klasse, CancellationToken ct)
        {
            var k = await db.Strukturkanter.AsNoTracking()
                .Where(s => (s.Kategori == "K" || s.Kategori == "P" || s.Kategori == "F") && s.Status != Strukturkanter.Avvist
                            && s.Entitetsstatus == "gjeldende" && s.HjemmelRettskildeId != null && s.HjemmelEid != null
                            && ((s.FraVirksomhetId != null && virksomheter.Contains(s.FraVirksomhetId.Value)) || (klasse != null && s.FraBegrepId == klasse)))
                .Select(s => new { s.Id, Fra = s.FraVirksomhetId ?? s.FraBegrepId!.Value, R = s.HjemmelRettskildeId!.Value, E = s.HjemmelEid! })
                .ToListAsync(ct);
            return new Stottelager(k.ToLookup(x => (x.Fra, x.R), x => (x.Id, x.E)));
        }

        public Guid? Finn(IEnumerable<Guid> fra, Guid rettskilde, string eid)
        {
            var par = Paragrafdel(eid);
            foreach (var f in fra)
                foreach (var (id, e) in _kanter[(f, rettskilde)])
                    if (Paragrafdel(e) == par) return id;
            return null;
        }

        private static string Paragrafdel(string eid)
        {
            var i = eid.IndexOf("/ledd-", StringComparison.Ordinal);
            return i < 0 ? eid : eid[..i];
        }
    }

    /// <summary>KI-svarene lagret på disk, én fil per steg og første tegn i nøkkelen, så filene holder seg små og diffene lesbare.</summary>
    public sealed class SkjemaKiLager
    {
        private readonly string _mappe;
        public ConcurrentDictionary<string, JsonNode> A { get; } = new();
        public ConcurrentDictionary<string, JsonNode> B { get; } = new();
        private readonly List<JsonObject> _kall = [];

        public SkjemaKiLager(string mappe)
        {
            _mappe = mappe;
            if (!Directory.Exists(mappe)) return;
            foreach (var f in Directory.GetFiles(mappe, "*.json"))
            {
                var navn = Path.GetFileName(f);
                var n = JsonNode.Parse(File.ReadAllText(f));
                if (navn == "kall.json") { foreach (var x in n!.AsArray()) _kall.Add(x!.AsObject().DeepClone().AsObject()); continue; }
                var mal = navn.StartsWith("a-", StringComparison.Ordinal) ? A : navn.StartsWith("b-", StringComparison.Ordinal) ? B : null;
                if (mal is null) continue;
                foreach (var (k, v) in n!["svar"]!.AsObject()) mal[k] = v!.DeepClone();
            }
        }

        public void LoggKall(string steg, int skjema, (long Inn, long Ut, decimal? Eur) usage)
        {
            var post = new JsonObject { ["steg"] = steg, ["skjema"] = skjema, ["inn"] = usage.Inn, ["ut"] = usage.Ut, ["tid"] = DateTimeOffset.UtcNow.ToString("o") };
            // [Ny 2026-12-24] Kostnaden leverandøren oppga for kallet (usage.cost), når den gjorde det.
            if (usage.Eur is { } eur) post["kostnad_eur"] = eur;
            lock (_kall) _kall.Add(post);
        }

        /// <summary>[Ny 2026-12-24] Snittet av kostnaden leverandøren oppga per kall i steget, over kallene som har den. Null når ingen har den.</summary>
        public decimal? SnittKostnad(string steg)
        {
            var k = _kall.Where(x => (string?)x["steg"] == steg && x["kostnad_eur"] is not null).Select(x => (decimal)x["kostnad_eur"]!).ToList();
            return k.Count == 0 ? null : k.Average();
        }

        public (long Inn, long Ut)? Snitt(string steg)
        {
            var k = _kall.Where(x => (string?)x["steg"] == steg).ToList();
            if (k.Count == 0) return null;
            return ((long)k.Average(x => (long)x["inn"]!), (long)k.Average(x => (long)x["ut"]!));
        }

        public void Lagre()
        {
            Directory.CreateDirectory(_mappe);
            foreach (var (prefiks, kilde) in new[] { ("a", A), ("b", B) })
                foreach (var g in kilde.GroupBy(x => x.Key[0]))
                {
                    var svar = new JsonObject();
                    foreach (var (k, v) in g.OrderBy(x => x.Key, StringComparer.Ordinal)) svar[k] = v.DeepClone();
                    File.WriteAllText(Path.Combine(_mappe, $"{prefiks}-{g.Key}.json"),
                        new JsonObject { ["svar"] = svar }.ToJsonString(new JsonSerializerOptions(JsonOpt) { WriteIndented = true }) + "\n");
                }
            var arr = new JsonArray();
            lock (_kall) foreach (var x in _kall) arr.Add(x.DeepClone());
            File.WriteAllText(Path.Combine(_mappe, "kall.json"), arr.ToJsonString(new JsonSerializerOptions(JsonOpt) { WriteIndented = true }) + "\n");
        }
    }
}

/// <summary>
/// Forarbeidet for én kilde (data/fasit/skjema/forarbeid/&lt;kilde&gt;/, formatet i README.md der): eieren per handling (eiere.json) og
/// lovreferansene som står i selve kilden (lovreferanser.json). Lest bare når mappa finnes. Eieren erstatter utgiveren fra importen når
/// koblingsregelen er en annen enn «ingen» og aktøren finnes i katalogen; lovreferansene som finnes i korpuset blir kildens lovhenvisninger.
/// </summary>
public sealed class Skjemaforarbeid
{
    private readonly Dictionary<Guid, (Guid AktorId, string Regel)> _eier = [];
    private readonly ILookup<Guid, (string NodeEid, string? Tekst)> _refs;
    private readonly Dictionary<Guid, string> _klynge = [];

    public HashSet<Guid> AktorIder => _eier.Values.Select(v => v.AktorId).ToHashSet();

    private Skjemaforarbeid(Dictionary<Guid, (Guid, string)> eier, ILookup<Guid, (string, string?)> refs, Dictionary<Guid, string> klynge)
    { _eier = eier; _refs = refs; _klynge = klynge; }

    /// <summary>[Kilde 5] Klyngen (<c>klynge_id</c> i eiere.json) for den første av handlingene som har en, ellers null. Regler kan treffe på den
    /// (<see cref="SkjemaRegel.Klynger"/>).</summary>
    public string? Klynge(IEnumerable<Guid> handlinger) =>
        handlinger.Select(h => _klynge.GetValueOrDefault(h)).FirstOrDefault(k => k is not null);

    /// <param name="medDokument">[Ny, kilde 3] Ta også med referansene som bare peker på dokumentet (eller ikke finnes i korpuset): ELI-en, eller
    /// teksten alene, som hint til KI. Av som standard.</param>
    public static Skjemaforarbeid? Les(string mappe, bool medDokument = false)
    {
        if (!Directory.Exists(mappe)) return null;
        var eier = new Dictionary<Guid, (Guid, string)>();
        var klynge = new Dictionary<Guid, string>();
        var eierFil = Path.Combine(mappe, "eiere.json");
        if (File.Exists(eierFil) && JsonNode.Parse(File.ReadAllText(eierFil))?["skjema"] is JsonArray sk)
            foreach (var x in sk)
            {
                if ((string?)x?["klynge_id"] is { } kl && Guid.TryParse((string?)x?["handling_id"], out var kh)) klynge[kh] = kl;
                if (Guid.TryParse((string?)x?["aktor_id"], out var a) && (string?)x?["koblingsregel"] is { } regel && regel != "ingen")
                    // Registrene kan ha flere handlinger per skjema (handling_ider); kommunene har bare handling_id.
                    foreach (var hid in ((x?["handling_ider"] as JsonArray)?.Select(n => (string?)n) ?? []).Append((string?)x?["handling_id"]))
                        if (Guid.TryParse(hid, out var h)) eier[h] = (a, regel);
            }
        var refs = new List<(Guid, string, string?)>();
        var refFil = Path.Combine(mappe, "lovreferanser.json");
        if (File.Exists(refFil))
        {
            var rot = JsonNode.Parse(File.ReadAllText(refFil));
            var liste = rot as JsonArray ?? rot?["referanser"] as JsonArray ?? rot?["lovreferanser"] as JsonArray;
            foreach (var x in liste ?? [])
            {
                if (!Guid.TryParse((string?)x?["ekstern_kilde_id"], out var e)) continue;
                if ((string?)x?["node_eid"] is { } n && (bool?)x?["i_korpus"] == true) refs.Add((e, n, (string?)x?["tekst"]));
                else if (medDokument && (string?)x?["tekst"] is { } t) refs.Add((e, (string?)x?["eli"] ?? "(ikke i korpus)", t));
            }
        }
        return new Skjemaforarbeid(eier, refs.ToLookup(r => r.Item1, r => (r.Item2, r.Item3)), klynge);
    }

    public (List<SkjemaInn> Skjema, int Byttet, int MedRefs) Bruk(List<SkjemaInn> skjema, IReadOnlyDictionary<Guid, (string Navn, string? Orgnr)> aktorer)
    {
        int byttet = 0, medRefs = 0;
        var ut = skjema.Select(s =>
        {
            var utgivere = s.Utgivere.Select(u =>
            {
                if (!_eier.TryGetValue(u.HandlingId, out var e) || e.AktorId == u.VirksomhetId || !aktorer.TryGetValue(e.AktorId, out var a)) return u;
                byttet++;
                return new SkjemaUtgiver(u.HandlingId, e.AktorId, a.Navn, a.Orgnr);
            }).ToList();
            var nye = _refs[s.EksternKildeId].Where(r => !s.Kildereferanser.Any(k => k.Eid == r.NodeEid))
                .Select(r => new SkjemaKildereferanse(Guid.Empty, r.NodeEid, r.Tekst)).ToList();
            if (nye.Count > 0) medRefs++;
            return s with { Utgivere = utgivere, Kildereferanser = [.. s.Kildereferanser, .. nye] };
        }).ToList();
        return (ut, byttet, medRefs);
    }
}

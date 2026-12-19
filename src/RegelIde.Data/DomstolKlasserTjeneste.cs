using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Ett medlem av en domstolsklasse i <see cref="DomstolKlasserRapport"/>. <see cref="Utfall"/>:
/// <c>skrives</c> | <c>finnes</c> | <c>avvist</c> (et menneske har avvist kanten) | <c>ikke_funnet</c> (navnet i kilden er ingen aktør hos oss).</summary>
public sealed record DomstolMedlem(string Navn, Guid? AktorId, string? Aktor, string HjemmelEid, string Utfall);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Én klasse: <see cref="Utfall"/> <c>opprettes</c> | <c>finnes</c>.</summary>
public sealed record DomstolKlasse(string Term, Guid? KlasseId, string Utfall, IReadOnlyList<DomstolMedlem> Medlemmer);

/// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Svaret på <c>POST /api/klasser/domstoler[?skriv=true]</c>. Tallene er de skrivingen gir, også i
/// tørrkjøringen (samme arbeid i en transaksjon som rulles tilbake).</summary>
public sealed record DomstolKlasserRapport(bool Skrevet, DomstolKlasse Tingretter, DomstolKlasse Lagmannsrettene, DomstolKlasse AlminneligeDomstoler,
    IReadOnlyList<StatsforvalterNavneform> Navneformer, IReadOnlyList<string> Skrivinger, IReadOnlyList<string> IkkeGjort);

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-18, docs/37 §14] Domstolene som klasser, slik at «tingretten», «lagmannsretten» og «retten» i en rettskilde
/// knyttes til gruppen og hver domstol arver det loven sier om gruppen (som «kommunen» og «statsforvalteren»).
/// <list type="bullet">
/// <item><b>Tingretter.</b> Klassen følger gruppen «Tingretter» (13611) i Forvaltningsdatabasen, under Domstoladministrasjonen. Tingrettene står ikke
/// enkeltvis i databasen (GX1 i <see cref="FdbGrupperRegler"/>), så medlemmene er tingrettene forskriften om inndelingen av rettskretser og lagdømmer
/// navngir (§§ 2–9): M <c>medlem_av</c> med hjemmel i noden (tekstfunn), og R <c>administrativt_underordnet</c> Domstoladministrasjonen etter
/// organiseringen i Forvaltningsdatabasen, med merknaden om domstolenes uavhengighet (<see cref="FdbSkriving.Domstolsmerknad"/>, §11.13 punkt 1).</item>
/// <item><b>Lagmannsrettene.</b> Klassen finnes fra #560 (<c>fdb-grupper</c>). Her kontrolleres bare at de seks lagmannsrettene forskriften
/// navngir (§§ 11–16), er medlemmer.</item>
/// <item><b>Alminnelige domstoler.</b> Klassen «retten» peker på, med hjemmel i domstolloven § 1 første ledd: Høyesterett (M fra aktøren) og
/// klassene Lagmannsrettene og Tingretter (M klasse i klasse). Særdomstolene i § 2 er ikke med.</item>
/// <item><b>Navneformene</b> «tingrett…», «lagmannsrett…» og «retten», «rettens» med standardreglene (<see cref="GeneriskStandardregelTjeneste"/>),
/// som forslag (<c>manuelt_foreslatt</c>: prosjekteierens avgjørelse), slik politidistriktene fikk sine.</item>
/// </list>
/// Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24): den gir bare organiseringen og navnet på gruppen. Alt annet er maskinelt forslag.
/// Tørrkjøring er standard, og operasjonen er idempotent. En avvist kant foreslås ikke på nytt.
/// </summary>
public sealed class DomstolKlasserTjeneste(RegelIdeDbContext db, ForvaltningsdatabaseKlient fdb, StrukturkantTjeneste strukturkanter)
{
    public const string OppdagelsesKilde = "monster:domstolklasser";
    public const int DomstoladministrasjonenFdbId = 13658;

    /// <summary>Forskrift om inndelingen av rettskretser og lagdømmer.</summary>
    public const string RettskretsforskriftEli = "https://lovdata.no/eli/forskrift/2021/01/22/163/nor";

    private const string Avgjorelse = "prosjekteierens avgjørelse 2026-12-18, docs/37 §14";

    /// <summary>Tingretten i et ledd eller punkt i §§ 2–9: «Vestre Finnmark tingrett, med rettssteder i …» eller «Agder fylke har rettskretsen Agder
    /// tingrett, med rettssteder i …».</summary>
    private static readonly Regex TingrettIForskriften = new(@"(?:har rettskretsen |^)(?<navn>(?:(?!har rettskretsen )[^,])+? tingrett), med rettssted", RegexOptions.Compiled);

    /// <summary>Lagmannsretten i §§ 11–16: «… utgjør Hålogaland lagdømme.» Lagmannsretten har lagdømmets navn.</summary>
    private static readonly Regex Lagdomme = new(@"utgjør (?<navn>[A-ZÆØÅ][\p{L}]+) lagdømme", RegexOptions.Compiled);

    /// <summary>Navnene på tingrettene i en tekst fra forskriften (rene funksjoner, for testene).</summary>
    public static IReadOnlyList<string> TingretterI(string tekst) => TingrettIForskriften.Matches(tekst).Select(m => m.Groups["navn"].Value.Trim()).ToList();

    public static IReadOnlyList<string> LagmannsretterI(string tekst) => Lagdomme.Matches(tekst).Select(m => $"{m.Groups["navn"].Value} lagmannsrett").ToList();

    /// <summary>Navnet uten mellomrom og med små bokstaver: «Sis- ja Nuorta-Finnmárkku diggegoddi/Indre og Østre Finnmark tingrett» i forskriften og
    /// «SIS-JA NUORTA-FINNMÁRKKU DIGGEGODDI /INDRE OG ØSTRE FINNMARK TINGRETT» i Enhetsregisteret er samme navn.</summary>
    public static string Navnenokkel(string navn) => Regex.Replace(navn, @"\s+", "").ToLowerInvariant();

    public async Task<DomstolKlasserRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        try
        {
            var rapport = await GjorAsync(bruker, ct) with { Skrevet = skriv };
            if (skriv && tx is not null) await tx.CommitAsync(ct);
            else if (tx is not null) await tx.RollbackAsync(ct);
            if (!skriv) db.ChangeTracker.Clear();
            return rapport;
        }
        catch
        {
            if (tx is not null) await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<DomstolKlasserRapport> GjorAsync(string bruker, CancellationToken ct)
    {
        List<string> skrivinger = [], ikkeGjort = [];
        var domstolloven = await KontrollerDomstollovenAsync(ct);
        var forskrift = await db.Rettskilder.Where(r => r.Eli == RettskretsforskriftEli && r.Entitetsstatus == "gjeldende")
            .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException($"Forskriften om inndelingen av rettskretser og lagdømmer ({RettskretsforskriftEli}) finnes ikke i korpuset. "
                + "Ingenting skrives.");
        var noder = await db.RettskildeNoder.Where(n => n.RettskildeId == forskrift && n.Entitetsstatus == "gjeldende" && n.Tekst != null && !n.ErMerknad)
            .OrderBy(n => n.Sorteringsrekkefolge).Select(n => new { n.Eid, Tekst = n.Tekst! }).ToListAsync(ct);
        var da = await FdbSkriving.KobletAktorAsync(db, DomstoladministrasjonenFdbId, ct);
        if (da is null) ikkeGjort.Add("Domstoladministrasjonen (13658) er ikke koblet til én aktør, så R administrativt_underordnet skrives ikke");

        var gruppe = await fdb.EnhetAsync(GeneriskStandardregelTjeneste.TingrettGruppeFdbId, ct)
            ?? throw new InvalidOperationException("Fant ikke gruppen «Tingretter» (13611) i Forvaltningsdatabasen. Ingenting skrives.");
        var katalog = await KatalogAsync(ct);

        // ---- Tingretter ----
        var regler = new GeneriskStandardregelTjeneste(db);
        var tingKlasse = await regler.KlasseForFdbGruppeAsync(GeneriskStandardregelTjeneste.TingrettGruppeFdbId, ct);
        var tingUtfall = tingKlasse is null ? "opprettes" : "finnes";
        if (tingKlasse is null)
        {
            skrivinger.Add($"klasse: «{gruppe.Data.Navn}» (Forvaltningsdatabasen {gruppe.Data.Id})");
            tingKlasse = await OpprettTingretterAsync(gruppe, bruker, ct);
        }
        var tingMedlemmer = new List<DomstolMedlem>();
        foreach (var n in noder.Where(n => n.Eid is not null))
        {
            foreach (var navn in TingretterI(n.Tekst))
            {
                var (aid, anavn) = katalog.GetValueOrDefault(Navnenokkel(navn));
                if (aid == Guid.Empty)
                {
                    tingMedlemmer.Add(new(navn, null, null, n.Eid!, "ikke_funnet"));
                    ikkeGjort.Add($"{navn}: ingen levende aktør med navnet (eller navneformen) i katalogen");
                    continue;
                }
                var utfall = await MedlemAsync(Kantnode.Virksomhet(aid), anavn, tingKlasse, forskrift, n.Eid!,
                    $"Maskinelt forslag ({Avgjorelse}). Forskriften navngir {navn} som tingretten i en rettskrets, så den er en av tingrettene "
                    + "(domstolloven § 1 første ledd nr. 3). Klassen er gruppen «Tingretter» i Forvaltningsdatabasen.", bruker, skrivinger, ct);
                tingMedlemmer.Add(new(navn, aid, anavn, n.Eid!, utfall));
                if (da is { } d)
                {
                    await FdbSkriving.KantAsync(db, strukturkanter, Strukturkanter.Relasjon, "administrativt_underordnet", aid, anavn, d.Id, d.Navn,
                        $"Forvaltningsdatabasen: gruppen {gruppe.Data.Id} «{gruppe.Data.Navn}» har nærmeste overordnede {gruppe.Data.Overordnet ?? "?"}. "
                            + $"Tingrettene står ikke enkeltvis i databasen; {anavn} er med fordi forskriften om rettskretser navngir den. {gruppe.Sitering}",
                        gruppe.Data.Id,
                        $"Maskinelt forslag ({Avgjorelse}; organiseringen i Forvaltningsdatabasen, prosjekteierens føring 2026-12-10). Det er ikke hjemmel.",
                        OppdagelsesKilde, skriv: true, bruker, skrivinger, ikkeGjort, ct, ettOverordnet: true, kommentar: FdbSkriving.Domstolsmerknad);
                }
            }
        }

        // ---- Lagmannsrettene (fra #560): bare kontroll ----
        var lagKlasse = await regler.KlasseForFdbGruppeAsync(GeneriskStandardregelTjeneste.LagmannsrettGruppeFdbId, ct);
        var lagMedlemmer = new List<DomstolMedlem>();
        foreach (var n in noder.Where(n => n.Eid is not null))
        {
            foreach (var navn in LagmannsretterI(n.Tekst))
            {
                var (aid, anavn) = katalog.GetValueOrDefault(Navnenokkel(navn));
                var er = lagKlasse is not null && aid != Guid.Empty && await strukturkanter.GjeldendeInklAvviste.AnyAsync(k => k.Kategori == Strukturkanter.Medlemskap
                    && k.FraVirksomhetId == aid && k.TilBegrepId == lagKlasse.Id && k.Status != Strukturkanter.Avvist, ct);
                lagMedlemmer.Add(new(navn, aid == Guid.Empty ? null : aid, anavn, n.Eid!, aid == Guid.Empty ? "ikke_funnet" : er ? "finnes" : "mangler"));
                if (!er) ikkeGjort.Add($"{navn}: ikke medlem av klassen «Lagmannsrettene». Den skrives av fdb-grupper (#560), ikke her.");
            }
        }
        if (lagKlasse is null) ikkeGjort.Add("Klassen «Lagmannsrettene» (Forvaltningsdatabasen 55330) finnes ikke. Kjør fdb-grupper først.");

        // ---- Alminnelige domstoler ----
        var almKlasse = await regler.AlminneligeDomstolerKlasseAsync(ct);
        var almUtfall = almKlasse is null ? "opprettes" : "finnes";
        if (almKlasse is null)
        {
            skrivinger.Add($"klasse: «{GeneriskStandardregelTjeneste.AlminneligeDomstolerTerm}» (domstolloven § 1 første ledd)");
            almKlasse = await OpprettAlminneligeDomstolerAsync(bruker, ct);
        }
        var almMedlemmer = new List<DomstolMedlem>();
        var hoyesterett = katalog.GetValueOrDefault(Navnenokkel("Norges Høyesterett"));
        if (hoyesterett.Id == Guid.Empty) hoyesterett = katalog.GetValueOrDefault(Navnenokkel("Høyesterett"));
        var almGrunn = $"Maskinelt forslag ({Avgjorelse}). Domstolloven § 1 første ledd: «De alminnelige domstoler er: Høyesterett, lagmannsrettene, "
            + "tingrettene».";
        if (hoyesterett.Id != Guid.Empty)
        {
            almMedlemmer.Add(new("Høyesterett", hoyesterett.Id, hoyesterett.Navn, GeneriskStandardregelTjeneste.HoyesterettEid,
                await MedlemAsync(Kantnode.Virksomhet(hoyesterett.Id), hoyesterett.Navn, almKlasse, domstolloven, GeneriskStandardregelTjeneste.HoyesterettEid,
                    almGrunn, bruker, skrivinger, ct)));
        }
        else
        {
            almMedlemmer.Add(new("Høyesterett", null, null, GeneriskStandardregelTjeneste.HoyesterettEid, "ikke_funnet"));
            ikkeGjort.Add("Høyesterett: ingen aktør med navnet i katalogen");
        }
        foreach (var (klasse, eid) in new[] { (lagKlasse, GeneriskStandardregelTjeneste.LagmannsretteneEid), (tingKlasse, GeneriskStandardregelTjeneste.TingretteneEid) })
        {
            if (klasse is null) continue;
            almMedlemmer.Add(new(klasse.Term, klasse.Id, klasse.Term, eid,
                await MedlemAsync(Kantnode.Begrep(klasse.Id), $"klassen «{klasse.Term}»", almKlasse, domstolloven, eid, almGrunn + " Klasse i klasse: hvert "
                    + "medlem av klassen er en alminnelig domstol.", bruker, skrivinger, ct)));
        }

        // ---- Navneformene ----
        var navneformer = new List<StatsforvalterNavneform>();
        foreach (var term in GeneriskStandardregelTjeneste.Tingrettformer.Concat(GeneriskStandardregelTjeneste.Lagmannsrettformer)
                     .Concat(GeneriskStandardregelTjeneste.Rettenformer))
        {
            navneformer.Add(await StatsforvalterNavneformerOppsettTjeneste.NavneformAsync(db, term, "2026-12-18", "docs/37 §14", bruker, ct));
        }
        skrivinger.AddRange(navneformer.Where(n => n.Utfall == "opprettet").Select(n => $"navneform: «{n.Term}» ({n.Regelkode})"));

        return new(false, new(tingKlasse.Term, tingKlasse.Id, tingUtfall, tingMedlemmer),
            new(lagKlasse?.Term ?? "Lagmannsrettene", lagKlasse?.Id, lagKlasse is null ? "mangler" : "finnes", lagMedlemmer),
            new(almKlasse.Term, almKlasse.Id, almUtfall, almMedlemmer), navneformer, skrivinger, ikkeGjort);
    }

    /// <summary>Domstolloven § 1 første ledd med de tre punktene skal stå i korpuset med ordlyden. Ellers skrives ingenting (CLAUDE.md §8).</summary>
    private async Task<Guid> KontrollerDomstollovenAsync(CancellationToken ct)
    {
        var lov = await db.Rettskilder.Where(r => r.Eli == GeneriskStandardregelTjeneste.DomstollovenEli && r.Entitetsstatus == "gjeldende")
            .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException("Domstolloven finnes ikke i korpuset. Ingenting skrives.");
        foreach (var (eid, sitat) in new[]
                 {
                     (GeneriskStandardregelTjeneste.AlminneligeDomstolerEid, GeneriskStandardregelTjeneste.AlminneligeDomstolerSitat),
                     (GeneriskStandardregelTjeneste.HoyesterettEid, "Høyesterett"),
                     (GeneriskStandardregelTjeneste.LagmannsretteneEid, "lagmannsrettene"),
                     (GeneriskStandardregelTjeneste.TingretteneEid, "tingrettene"),
                 })
        {
            var tekst = await db.RettskildeNoder.Where(n => n.RettskildeId == lov && n.Eid == eid && n.Entitetsstatus == "gjeldende")
                .Select(n => n.Tekst).ToListAsync(ct);
            if (tekst.Count != 1 || tekst[0] is null || !tekst[0]!.Contains(sitat, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Fant ikke nøyaktig én gjeldende node {eid} med «{sitat}» ({tekst.Count} treff). Ingenting skrives.");
            }
        }
        return lov;
    }

    /// <summary>De levende aktørene (ikke avvist, ikke erstattet, ikke nedlagt) på navnenøkkelen til registernavnet og navneformene. En nøkkel som
    /// to aktører deler, er ute: det gjettes ikke.</summary>
    private async Task<Dictionary<string, (Guid Id, string Navn)>> KatalogAsync(CancellationToken ct)
    {
        var aktorer = await db.Virksomheter.AsNoTracking()
            .Where(v => v.Godkjenning != Strukturkanter.Avvist && v.ErstattetAvId == null && v.Livsstatus == null)
            .Select(v => new { v.Id, v.Navn }).ToListAsync(ct);
        var ider = aktorer.Select(a => a.Id).ToHashSet();
        var former = await db.Begreper.AsNoTracking()
            .Where(b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId != null && b.Entitetsstatus == "gjeldende"
                && b.Godkjenning != Strukturkanter.Avvist && (b.Navneformgrunn == null || (b.Navneformgrunn != "utgatt" && b.Navneformgrunn != "generisk")))
            .Select(b => new { Id = b.VirksomhetReferanseId!.Value, b.Term }).ToListAsync(ct);
        var visning = await new VirksomhetVisningsnavnTjeneste(db).AlleAsync(ct);
        var par = aktorer.Select(a => (Nokkel: Navnenokkel(a.Navn), a.Id))
            .Concat(former.Where(f => ider.Contains(f.Id)).Select(f => (Nokkel: Navnenokkel(f.Term), f.Id)))
            .Distinct().ToList();
        return par.GroupBy(p => p.Nokkel).Where(g => g.Select(x => x.Id).Distinct().Count() == 1)
            .ToDictionary(g => g.Key, g => (g.First().Id, visning.GetValueOrDefault(g.First().Id) ?? aktorer.First(a => a.Id == g.First().Id).Navn));
    }

    private async Task<string> MedlemAsync(Kantnode fra, string fraNavn, BegrepEntitet klasse, Guid hjemmel, string eid, string begrunnelse, string bruker,
        List<string> skrivinger, CancellationToken ct)
    {
        var finnes = await strukturkanter.GjeldendeInklAvviste.Where(k => k.Kategori == Strukturkanter.Medlemskap && k.TilBegrepId == klasse.Id
                && k.FraVirksomhetId == fra.VirksomhetId && k.FraBegrepId == fra.BegrepId)
            .OrderBy(k => k.Status == Strukturkanter.Avvist ? 0 : 1).Select(k => k.Status).ToListAsync(ct);
        if (finnes.Contains(Strukturkanter.Avvist)) return "avvist";
        if (finnes.Count > 0) return "finnes";
        skrivinger.Add($"M medlem_av: {fraNavn} → «{klasse.Term}» ({eid})");
        await strukturkanter.OpprettAsync(new NyStrukturkant(Strukturkanter.Medlemskap, Strukturkanter.MedlemAv, fra, Kantnode.Begrep(klasse.Id),
            HjemmelRettskildeId: hjemmel, HjemmelEid: eid, Status: Strukturkanter.MaskineltForeslatt, OppdagelsesKilde: OppdagelsesKilde,
            Kunnskapsstatus: Strukturkanter.Tekstfunn, Begrunnelse: begrunnelse), bruker, ct);
        return "skrives";
    }

    private async Task<BegrepEntitet> OpprettTingretterAsync(FdbSvar<FdbEnhet> gruppe, string bruker, CancellationToken ct)
    {
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            Term = gruppe.Data.Navn,
            Definisjon = $"Tingrettene: enhetene i gruppen «{gruppe.Data.Navn}» i Forvaltningsdatabasen (Sikt), under {gruppe.Data.Overordnet ?? "?"}. "
                + "Medlemmene er tingrettene forskriften om inndelingen av rettskretser og lagdømmer navngir (§§ 2–9), fordi tingrettene ikke står "
                + "enkeltvis i Forvaltningsdatabasen. Lovens ord er «tingrettene» (domstolloven § 1 første ledd nr. 3).",
            Begrepskategori = Nodetyper.Klasse,
            Kunnskapsstatus = Strukturkanter.EksterntDokumentert,
            KildeUtenforKorpusType = Strukturkanter.Register,
            KildeUtenforKorpusDokumentasjon = Strukturkanter.Sekundaer,
            KildeUtenforKorpusTekst = $"Forvaltningsdatabasen: gruppe {gruppe.Data.Id} «{gruppe.Data.Navn}» ({gruppe.Data.Tilknytningsform ?? "?"}), aktiv, "
                + $"nærmeste overordnede {gruppe.Data.Overordnet ?? "?"}, ingen enheter i gruppen. {gruppe.Sitering}",
            KildeUtenforKorpusLenker = [ForvaltningsdatabaseKlient.Lenke(gruppe.Data.Id)],
            Begrunnelse = $"Maskinelt forslag ({Avgjorelse}), ikke vurdert av et menneske. Navnet er gruppens navn i Forvaltningsdatabasen, som ikke er "
                + "hjemmel (CLAUDE.md §24, docs/37 §11.9: termen på klassene er gruppens navn).",
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = OppdagelsesKilde,
            Status = "publisert",
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        return b;
    }

    private async Task<BegrepEntitet> OpprettAlminneligeDomstolerAsync(string bruker, CancellationToken ct)
    {
        var b = new BegrepEntitet
        {
            Id = Guid.NewGuid(),
            Term = GeneriskStandardregelTjeneste.AlminneligeDomstolerTerm,
            Definisjon = "De alminnelige domstolene: Høyesterett, lagmannsrettene og tingrettene (domstolloven § 1 første ledd). Særdomstolene "
                + "(§ 2: jordskifterettene og andre) er ikke med. «retten» i en rettskilde betyr den av dem som behandler saken.",
            Begrepskategori = Nodetyper.Klasse,
            LovkildeId = null, // fast, nasjonalt begrep (#298), som klassene statsforvalter og kommune
            LovreferanseEid = GeneriskStandardregelTjeneste.AlminneligeDomstolerEid,
            Kunnskapsstatus = Strukturkanter.Tekstfunn,
            Begrunnelse = $"Maskinelt forslag ({Avgjorelse}), ikke vurdert av et menneske. Termen og medlemmene står i domstolloven § 1 første ledd. "
                + "Organiseringen følger Forvaltningsdatabasen (Domstolsetaten), som ikke er hjemmel.",
            Godkjenning = Strukturkanter.MaskineltForeslatt,
            OppdagelsesKilde = OppdagelsesKilde,
            Status = "publisert",
            OpprettetAv = bruker,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begreper.Add(b);
        db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", b.Id, virksomhetId: null, "foreslatt", bruker));
        await db.SaveChangesAsync(ct);
        return b;
    }
}

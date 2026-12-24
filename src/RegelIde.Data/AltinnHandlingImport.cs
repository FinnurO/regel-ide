using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, oppdraget 2026-12-23 «skjema til aktør og hjemmel», kilde 4, docs/40 §10] En annen kildepost for samme reelle skjema som handlingen:
/// handlingen eies av én kildepost (<see cref="HandlingEntitet.EksternKildeId"/>), og de andre postene for det samme skjemaet står her. Typisk
/// er handlingen fra Oppgaveregisteret, og samme skjema står i ressursregisteret og skjemaoversikten i Altinn. Avledede rader: importen
/// skriver og rydder dem selv, ut fra importplanen.
/// </summary>
public sealed class HandlingKildereferanseEntitet
{
    public Guid Id { get; set; }
    public Guid HandlingId { get; set; }
    public Guid EksternKildeId { get; set; }
    public required string Kildetype { get; set; }
    public required string EksternId { get; set; }

    /// <summary>«duplikat»: posten er det samme skjemaet som handlingen. Fri streng, så andre roller kan komme uten migrasjon.</summary>
    public required string Rolle { get; set; }

    /// <summary>Hvordan duplikatet er funnet: metodene fra forarbeidets overlapp.json (url, kode, tittel), sammenslått med «+».</summary>
    public required string Metoder { get; set; }

    /// <summary>«hoy» eller «middels» fra overlapp.json.</summary>
    public required string Sikkerhet { get; set; }

    /// <summary>Posten er like godt koblet til flere handlinger (for eksempel én side i skjemaoversikten mot tre varianter i Oppgaveregisteret).</summary>
    public bool Flertydig { get; set; }

    public string? Grunnlag { get; set; }
    public required string OppdagelsesKilde { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>Modellen for <see cref="HandlingKildereferanseEntitet"/>, kalt fra <see cref="RegelIdeDbContext"/>.</summary>
public static class HandlingKildereferanser
{
    public const string Duplikat = "duplikat";

    public static void Konfigurer(ModelBuilder b, bool sqlite) => b.Entity<HandlingKildereferanseEntitet>(e =>
    {
        e.ToTable("handling_kildereferanser", t => t.HasCheckConstraint("ck_handling_kildereferanser_sikkerhet", "sikkerhet IN ('hoy', 'middels')"));
        e.HasKey(x => x.Id).HasName("handling_kildereferanser_pkey");
        e.Property(x => x.HandlingId).HasColumnName("handling_id");
        e.Property(x => x.EksternKildeId).HasColumnName("ekstern_kilde_id");
        e.Property(x => x.Kildetype).HasColumnName("kildetype");
        e.Property(x => x.EksternId).HasColumnName("ekstern_id");
        e.Property(x => x.Rolle).HasColumnName("rolle");
        e.Property(x => x.Metoder).HasColumnName("metoder");
        e.Property(x => x.Sikkerhet).HasColumnName("sikkerhet");
        e.Property(x => x.Flertydig).HasColumnName("flertydig");
        e.Property(x => x.Grunnlag).HasColumnName("grunnlag");
        e.Property(x => x.OppdagelsesKilde).HasColumnName("oppdagelses_kilde");
        e.Property(x => x.OpprettetAv).HasColumnName("opprettet_av");
        e.Property(x => x.OpprettetTidspunkt).HasColumnName("opprettet_tidspunkt").StandardNaa(sqlite);
        e.HasOne<HandlingEntitet>().WithMany().HasForeignKey(x => x.HandlingId).OnDelete(DeleteBehavior.Cascade);
        e.HasOne<EksternKildeEntitet>().WithMany().HasForeignKey(x => x.EksternKildeId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.HandlingId, x.EksternKildeId }).IsUnique().HasDatabaseName("ux_handling_kildereferanser");
        e.HasIndex(x => x.EksternKildeId).HasDatabaseName("ix_handling_kildereferanser_ekstern_kilde");
    });
}

/// <summary>
/// [Ny, oppdraget 2026-12-23, kilde 4, docs/40 §10] Gjør ressursregisteret (<c>altinn_ressurs</c>, 822 poster) og skjemaoversikten
/// (<c>altinn_skjemaoversikt</c>, 1 401) om til handlinger, slik <see cref="OppgaveregisterHandlingSeed"/> og
/// <see cref="EksternTjenestelisteHandlingSeed"/> gjør for de andre kildene. Hva som skal skje med hver post, står i importplanen
/// (<c>data/fasit/skjema/import/altinn/importplan.json</c>, laget av <c>lag_importplan.py</c> fra forarbeidet), som er lesbar og kan
/// diffes. Importen bruker planen:
/// <list type="bullet">
/// <item><b>Nye</b>: én handling per reelt skjema, eid av ressursen når den finnes, ellers av siden i skjemaoversikten. Handlingen ligger under en
/// plassholdertjeneste per eier («Altinn ressursregister — X»). Er eieren en klasse (statsforvalteren, kommunene, fylkeskommunene,
/// politidistriktene), ligger den under en mastertjeneste uten eier (docs/17 §5.3), med forvaltningsnivået. De andre Altinn-postene for
/// skjemaet blir <see cref="HandlingKildereferanseEntitet"/>. Kildens egne lovreferanser (forarbeidets lovreferanser.json, bare de som finnes
/// i korpuset) blir <see cref="HandlingRegelverksreferanseEntitet"/>, også fra referansene.</item>
/// <item><b>Sammenslått</b>: skjemaet finnes i en kilde som kom før (Oppgaveregisteret, statsforvalternes tjenester). Handlingen eies av
/// den kilden og røres ikke; Altinn-posten blir bare en referanse på den.</item>
/// <item><b>Utelatt</b>: Altinns testapper og poster der eieren mangler i katalogen (uklarhetslista). Ingen aktør opprettes.</item>
/// </list>
/// Tørrkjøring er standard: alt regnes ut i en transaksjon som rulles tilbake. Idempotent: handlingen finnes igjen på eierposten, referansene
/// på (handling, post), regelverksreferansene på (handling, rettskilde, eId). Referanser fra importen som ikke lenger står i planen, slettes.
/// </summary>
public sealed class AltinnHandlingImport(RegelIdeDbContext db)
{
    public const string Opprettet = "altinn-import";
    public const string Oppdagelse = "import:altinn:importplan.json";
    public static readonly string[] Kildetyper = [AltinnRessursHenter.Kildetype, "altinn_skjemaoversikt"];

    /// <summary>Tittelen på plassholdertjenesten per eierkilde, som i <see cref="EksternTjenestelisteHandlingSeed"/>.</summary>
    public static readonly IReadOnlyDictionary<string, string> TittelPrefiks = new Dictionary<string, string>
    {
        [AltinnRessursHenter.Kildetype] = "Altinn ressursregister — ",
        ["altinn_skjemaoversikt"] = "Altinn skjemaoversikt — ",
    };

    /// <summary>Forvaltningsnivået til mastertjenesten for en klasse (KL-FORVALTNINGSNIVA, som de andre masterne).</summary>
    public static readonly IReadOnlyDictionary<string, string> NivaaForKlasse = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["statsforvalter"] = "statsforvalter", ["kommune"] = "kommune", ["fylkeskommune"] = "fylkeskommune", ["Politi- og lensmannsdistrikter"] = "stat", ["Tingretter"] = "stat",
        // [Ny, aktørrunden 2026-12-24] De regionale komiteene oppnevnes av departementet (forskningsetikkloven § 10 første ledd): statlige organer.
        [RekKlasse] = "stat",
    };

    /// <summary>[Ny, aktørrunden 2026-12-24] Termen på klassen for REK: lovens ord i forskningsetikkloven § 10 første ledd. Klassen lages av
    /// veiviseren (navnekandidat → fast gruppebegrep), ikke her.</summary>
    public const string RekKlasse = "regionale komiteer for medisinsk og helsefaglig forskningsetikk";

    public async Task<AltinnImportRapport> KjorAsync(AltinnImportplan plan, AltinnLovreferanser lovref, bool skriv, CancellationToken ct = default)
    {
        var naa = DateTimeOffset.UtcNow;
        var hull = new List<string>();
        var kildetyper = plan.Nye.SelectMany(n => n.Referanser.Select(r => r.Kildetype).Append(n.EierKildetype))
            .Concat(plan.Sammenslatt.SelectMany(s => s.Til.Select(t => t.Kildetype).Append(s.Kildetype))).Distinct().ToList();
        var kilder = (await db.EksterneKilder.AsNoTracking().Where(k => kildetyper.Contains(k.Kildetype))
                .Select(k => new { k.Id, k.Kildetype, k.EksternId }).ToListAsync(ct))
            .ToDictionary(k => (k.Kildetype, k.EksternId), k => k.Id);
        var raa = (await db.EksterneKilder.AsNoTracking().Where(k => Kildetyper.Contains(k.Kildetype)).Select(k => new { k.Id, k.RaaJson }).ToListAsync(ct))
            .ToDictionary(k => k.Id, k => k.RaaJson);
        var kildeIder = kilder.Values.ToHashSet();
        var handlinger = await db.Handlinger.Where(h => h.EksternKildeId != null && h.Entitetsstatus == "gjeldende" && kildeIder.Contains(h.EksternKildeId.Value))
            .ToListAsync(ct);
        var perKilde = handlinger.ToLookup(h => h.EksternKildeId!.Value);
        var aktorIder = plan.Nye.Where(n => n.Eier.AktorId is not null).Select(n => n.Eier.AktorId!.Value).Distinct().ToList();
        var virksomheter = await db.Virksomheter.AsNoTracking().Where(v => aktorIder.Contains(v.Id)).ToDictionaryAsync(v => v.Id, v => v.Navn, ct);
        // [Ny, aktørrunden 2026-12-24] En eier uten aktør-id (aktøren ble opprettet etter forarbeidet, med ulik id i hver base) slås opp på
        // organisasjonsnummeret. Nøyaktig én aktør som ikke er avvist eller nedlagt, ellers ingen (CLAUDE.md §8).
        var orgnrIPlan = plan.Nye.Where(n => n.Eier.AktorId is null && n.Eier.Orgnr is not null).Select(n => n.Eier.Orgnr!).Distinct().ToList();
        var perOrgnr = (await db.Virksomheter.AsNoTracking()
                .Where(v => v.Organisasjonsnummer != null && orgnrIPlan.Contains(v.Organisasjonsnummer) && v.Godkjenning != Strukturkanter.Avvist
                            && v.Livsstatus == null)
                .Select(v => new { v.Id, v.Navn, v.Organisasjonsnummer }).ToListAsync(ct))
            .GroupBy(v => v.Organisasjonsnummer!).Where(g => g.Count() == 1).ToDictionary(g => g.Key, g => g.Single());
        foreach (var v in perOrgnr.Values) virksomheter.TryAdd(v.Id, v.Navn);
        var klasser = await KlasserAsync(db, ct);
        var prefikser = TittelPrefiks.Values.ToList();
        var plassholdere = (await db.Tjenester.Where(t => t.Entitetsstatus == "gjeldende" && (t.Tittel.StartsWith(prefikser[0]) || t.Tittel.StartsWith(prefikser[1])))
            .ToListAsync(ct)).GroupBy(t => t.Tittel).ToDictionary(g => g.Key, g => g.First());
        var eksRefs = await db.Set<HandlingKildereferanseEntitet>().Where(r => r.OppdagelsesKilde == Oppdagelse).ToListAsync(ct);
        var refPerNokkel = eksRefs.ToDictionary(r => (r.HandlingId, r.EksternKildeId));
        var onsketRef = new HashSet<(Guid, Guid)>();

        int nyeH = 0, oppdH = 0, uendretH = 0, nyeT = 0, nyeRef = 0, oppdRef = 0, nyeRv = 0, manglerKilde = 0, manglerAktor = 0, manglerTidligere = 0;
        var perEierkilde = new Dictionary<string, int>();
        var nyeHandlingIder = new List<Guid>();
        var rvOnsket = new List<(Guid Handling, Guid Rettskilde, string Eid, string? Tekst)>();

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var n in plan.Nye)
        {
            if (!kilder.TryGetValue((n.EierKildetype, n.EierEksternId), out var eierKilde)) { manglerKilde++; continue; }
            TjenesteEntitet? tjeneste;
            Guid? virksomhetId = null;
            if (n.Eier.Type == "klasse")
            {
                if (n.Eier.Klasse is null || !klasser.ContainsKey(n.Eier.Klasse) || !NivaaForKlasse.TryGetValue(n.Eier.Klasse, out var nivaa))
                {
                    manglerAktor++;
                    Hull(hull, $"Klassen «{n.Eier.Klasse}» finnes ikke i katalogen; skjemaene med den som eier er ikke importert.");
                    continue;
                }
                tjeneste = Plassholder(TittelPrefiks[n.EierKildetype] + "klassen " + n.Eier.Klasse, null, nivaa, n.EierKildetype);
            }
            else if ((n.Eier.AktorId ?? (n.Eier.Orgnr is { } on && perOrgnr.TryGetValue(on, out var vo) ? vo.Id : null)) is { } aid
                     && virksomheter.TryGetValue(aid, out var vnavn))
            {
                virksomhetId = aid;
                tjeneste = Plassholder(TittelPrefiks[n.EierKildetype] + vnavn, aid, null, n.EierKildetype);
            }
            else { manglerAktor++; Hull(hull, $"Aktøren {n.Eier.AktorId?.ToString() ?? "med orgnr " + n.Eier.Orgnr} for «{n.Navn}» finnes ikke i basen."); continue; }

            var merknad = AltinnSkjemakilde.Beskrivelse(raa.GetValueOrDefault(eierKilde));
            // Navnet fra forarbeidet; mangler det (tittelen finnes bare på engelsk), tittelen fra kilden på et av språkene.
            var navn = n.Navn ?? AltinnSkjemakilde.Tittel(raa.GetValueOrDefault(eierKilde)) ?? n.EierEksternId;
            var kanaler = n.Url is null ? "[]" : JsonSerializer.Serialize(new[] { new HandlingKanalInput("altinn", n.Url) }, JsonSerialiseringHjelper.Innstillinger);
            var h = perKilde[eierKilde].FirstOrDefault();
            if (h is null)
            {
                h = new HandlingEntitet
                {
                    Id = Guid.NewGuid(), TjenesteId = tjeneste.Id, Navn = navn, Handlingstype = "annet", UtfortAv = "soker", KanalerJson = kanaler,
                    Merknad = merknad, EksternKildeId = eierKilde, Status = "utkast", OpprettetAv = Opprettet, OpprettetTidspunkt = naa,
                };
                db.Handlinger.Add(h);
                db.Proveniens.Add(ProveniensHjelper.NyRad("handling", h.Id, virksomhetId, "opprettet", Opprettet));
                nyeH++;
                nyeHandlingIder.Add(h.Id);
            }
            // Kanalene sammenlignes som JSON: jsonb lagrer dem med annen formatering enn vi skriver.
            else if (h.Navn != navn || h.Merknad != merknad || h.TjenesteId != tjeneste.Id
                     || !JsonNode.DeepEquals(JsonNode.Parse(h.KanalerJson), JsonNode.Parse(kanaler)))
            {
                h.Navn = navn; h.Merknad = merknad; h.TjenesteId = tjeneste.Id; h.KanalerJson = kanaler;
                h.SistEndretAv = Opprettet; h.SistEndretTidspunkt = naa; h.Versjon++;
                oppdH++;
            }
            else uendretH++;
            perEierkilde[n.EierKildetype] = perEierkilde.GetValueOrDefault(n.EierKildetype) + 1;

            foreach (var r in n.Referanser)
            {
                if (!kilder.TryGetValue((r.Kildetype, r.EksternId), out var rk)) { manglerKilde++; continue; }
                Referanse(h.Id, rk, r, false, "Samme skjema som eierposten i importplanen.");
            }
            foreach (var (kt, eid) in n.Referanser.Select(r => (r.Kildetype, r.EksternId)).Prepend((n.EierKildetype, n.EierEksternId)))
                foreach (var l in lovref.For(kt, eid))
                    rvOnsket.Add((h.Id, l.RettskildeId, l.NodeEid, l.Tekst));
        }

        foreach (var s in plan.Sammenslatt)
        {
            if (!kilder.TryGetValue((s.Kildetype, s.EksternId), out var ak)) { manglerKilde++; continue; }
            var funnet = false;
            foreach (var t in s.Til)
            {
                if (!kilder.TryGetValue((t.Kildetype, t.EksternId), out var tk)) continue;
                foreach (var h in perKilde[tk])
                {
                    funnet = true;
                    Referanse(h.Id, ak, t, s.Flertydig, t.Via is null
                        ? $"Samme skjema som {t.Kildetype} {t.EksternId}, som kom først og eier handlingen."
                        : $"Samme skjema som {t.Kildetype} {t.EksternId}, via {t.Via}.");
                }
            }
            if (!funnet) manglerTidligere++;
            if (perKilde[ak].Any()) Hull(hull, $"{s.Kildetype} {s.EksternId} har en egen handling, men er slått sammen med en tidligere kilde i planen. Handlingen er ikke endret.");
        }

        var foreldet = eksRefs.Where(r => !onsketRef.Contains((r.HandlingId, r.EksternKildeId))).ToList();
        db.Set<HandlingKildereferanseEntitet>().RemoveRange(foreldet);

        // Regelverksreferansene: bare rettskilder som finnes, og bare én rad per (handling, rettskilde, eId).
        var rkIder = rvOnsket.Select(x => x.Rettskilde).Distinct().ToList();
        var finnes = (await db.Rettskilder.AsNoTracking().Where(r => rkIder.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct)).ToHashSet();
        var hIder = rvOnsket.Select(x => x.Handling).Distinct().ToList();
        var eksRv = (await db.HandlingRegelverksreferanser.AsNoTracking().Where(r => hIder.Contains(r.HandlingId))
            .Select(r => new { r.HandlingId, r.TilRettskildeId, r.TilEid }).ToListAsync(ct)).Select(r => (r.HandlingId, r.TilRettskildeId, r.TilEid)).ToHashSet();
        foreach (var x in rvOnsket.Where(x => finnes.Contains(x.Rettskilde)).DistinctBy(x => (x.Handling, x.Rettskilde, x.Eid)))
        {
            if (eksRv.Contains((x.Handling, x.Rettskilde, x.Eid))) continue;
            db.HandlingRegelverksreferanser.Add(new HandlingRegelverksreferanseEntitet
            {
                Id = Guid.NewGuid(), HandlingId = x.Handling, TilRettskildeId = x.Rettskilde, TilEid = x.Eid, KildeHenvisningFritekst = x.Tekst,
            });
            nyeRv++;
        }

        await db.SaveChangesAsync(ct);
        if (skriv) await tx.CommitAsync(ct);
        else
        {
            await tx.RollbackAsync(ct);
            db.ChangeTracker.Clear();
        }

        var foreldedeHandlinger = handlinger.Where(h => h.OpprettetAv == Opprettet && plan.Sammenslatt.Any(s => kilder.GetValueOrDefault((s.Kildetype, s.EksternId)) == h.EksternKildeId))
            .Select(h => h.Navn).ToList();
        return new AltinnImportRapport(skriv, plan.Nye.Count, nyeH, oppdH, uendretH, perEierkilde, nyeT, plan.Nye.Count(n => n.Eier.Type == "klasse"),
            plan.Sammenslatt.Count, plan.Sammenslatt.Count(s => s.Flertydig), nyeRef, oppdRef, foreldet.Count, nyeRv,
            plan.Utelatt.Count(u => u.Eier.Type == "test"), plan.Utelatt.Count(u => u.Eier.Type == "mangler"), manglerKilde, manglerAktor, manglerTidligere,
            foreldedeHandlinger, hull);

        TjenesteEntitet Plassholder(string tittel, Guid? virksomhet, string? nivaa, string eierkilde)
        {
            if (plassholdere.TryGetValue(tittel, out var t)) return t;
            t = new TjenesteEntitet
            {
                Id = Guid.NewGuid(), VirksomhetId = virksomhet, Tittel = tittel,
                Tjenestenivaa = virksomhet is null ? Tjenestenivaer.Master : Tjenestenivaer.Instans, GjelderForvaltningsniva = virksomhet is null ? nivaa : null,
                Beskrivelse = $"Samleside for skjema fra {(eierkilde == AltinnRessursHenter.Kildetype ? "ressursregisteret" : "skjemaoversikten")} i Altinn, " +
                              "importert automatisk (docs/40 §10). En grov plassholder: hver handling bør flyttes til sin egentlige tjeneste når en fagperson " +
                              "har vurdert den." + (virksomhet is null ? " Eieren er en klasse, så tjenesten er en master uten eier." : ""),
                Status = "utkast", OpprettetAv = Opprettet, OpprettetTidspunkt = naa, Godkjenning = Strukturkanter.MaskineltForeslatt, OppdagelsesKilde = Oppdagelse,
            };
            db.Tjenester.Add(t);
            db.Proveniens.Add(ProveniensHjelper.NyRad("tjeneste", t.Id, virksomhet, "opprettet", Opprettet));
            plassholdere[tittel] = t;
            nyeT++;
            return t;
        }

        void Referanse(Guid handling, Guid kilde, AltinnPlanReferanse r, bool flertydig, string grunnlag)
        {
            if (!onsketRef.Add((handling, kilde))) return;
            var metoder = string.Join("+", r.Metoder);
            if (refPerNokkel.TryGetValue((handling, kilde), out var g))
            {
                if (g.Metoder == metoder && g.Sikkerhet == r.Sikkerhet && g.Flertydig == flertydig && g.Grunnlag == grunnlag) return;
                g.Metoder = metoder; g.Sikkerhet = r.Sikkerhet; g.Flertydig = flertydig; g.Grunnlag = grunnlag;
                oppdRef++;
                return;
            }
            db.Set<HandlingKildereferanseEntitet>().Add(new HandlingKildereferanseEntitet
            {
                Id = Guid.NewGuid(), HandlingId = handling, EksternKildeId = kilde, Kildetype = r.Kildetype, EksternId = r.EksternId, Rolle = HandlingKildereferanser.Duplikat,
                Metoder = metoder, Sikkerhet = r.Sikkerhet, Flertydig = flertydig, Grunnlag = grunnlag, OppdagelsesKilde = Oppdagelse, OpprettetAv = Opprettet,
                OpprettetTidspunkt = naa,
            });
            nyeRef++;
        }
    }

    private static void Hull(List<string> hull, string m)
    {
        if (!hull.Contains(m)) hull.Add(m);
    }

    /// <summary>Klassene i katalogen (begreper med kategori klasse eller rolle, uten lovkilde, ikke avvist), på term.</summary>
    public static async Task<Dictionary<string, Guid>> KlasserAsync(RegelIdeDbContext db, CancellationToken ct)
    {
        var rader = await db.Begreper.AsNoTracking()
            .Where(b => (b.Begrepskategori == "klasse" || b.Begrepskategori == "rolle") && b.Entitetsstatus == "gjeldende"
                        && b.Godkjenning != Strukturkanter.Avvist && b.LovkildeId == null)
            .Select(b => new { b.Id, b.Term }).ToListAsync(ct);
        var ut = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rader) ut.TryAdd(r.Term, r.Id);
        return ut;
    }
}

public sealed record AltinnImportRapport(
    bool Skrevet, int PlanNye, int NyeHandlinger, int OppdaterteHandlinger, int UendredeHandlinger, IReadOnlyDictionary<string, int> HandlingerPerEierkilde,
    int NyePlassholdere, int MedKlasseSomEier, int SlattSammenMedTidligere, int SlattSammenFlertydig, int NyeReferanser, int OppdaterteReferanser,
    int SlettedeReferanser, int NyeRegelverksreferanser, int UtelattTest, int UtelattManglerEier, int ManglerKildepostIBasen, int ManglerAktorIBasen,
    int ManglerTidligereHandling, IReadOnlyList<string> HandlingerSomNaaErSlattSammen, IReadOnlyList<string> Hull)
{
    public string Bruk { get; init; } = "Importen av ressursregisteret (kilde 4, docs/40 §10): nye handlinger fra importplan.json, Altinn-poster som referanser " +
                                        "på handlinger fra tidligere kilder, og kildens lovreferanser. Tørrkjøring er standard, ?skriv=true skriver; idempotent.";
}

// ------------------------------------------------------------------------------------------------------------------------------------------
// Importplanen (data/fasit/skjema/import/altinn/importplan.json) og lovreferansene fra forarbeidet
// ------------------------------------------------------------------------------------------------------------------------------------------

public sealed record AltinnImportplan(
    [property: JsonPropertyName("nye")] IReadOnlyList<AltinnPlanNy> Nye,
    [property: JsonPropertyName("sammenslatt")] IReadOnlyList<AltinnPlanSammenslatt> Sammenslatt,
    [property: JsonPropertyName("utelatt")] IReadOnlyList<AltinnPlanUtelatt> Utelatt)
{
    public static AltinnImportplan Les(string sti) =>
        JsonSerializer.Deserialize<AltinnImportplan>(File.ReadAllText(sti)) ?? throw new InvalidOperationException($"{sti} er tom.");
}

public sealed record AltinnPlanEier(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("aktor_id")] Guid? AktorId = null,
    // [Ny, aktørrunden 2026-12-24] Brukes når aktor_id mangler: aktøren slås opp på organisasjonsnummeret (KjorAsync).
    [property: JsonPropertyName("orgnr")] string? Orgnr = null,
    [property: JsonPropertyName("klasse")] string? Klasse = null,
    [property: JsonPropertyName("navn")] string? Navn = null,
    [property: JsonPropertyName("grunn")] string? Grunn = null,
    [property: JsonPropertyName("kilde_eier")] string? KildeEier = null,
    [property: JsonPropertyName("grunn_eier")] string? GrunnEier = null);

public sealed record AltinnPlanReferanse(
    [property: JsonPropertyName("kildetype")] string Kildetype,
    [property: JsonPropertyName("ekstern_id")] string EksternId,
    [property: JsonPropertyName("tittel")] string? Tittel,
    [property: JsonPropertyName("metoder")] IReadOnlyList<string> Metoder,
    [property: JsonPropertyName("sikkerhet")] string Sikkerhet,
    [property: JsonPropertyName("via")] string? Via = null);

public sealed record AltinnPlanNy(
    [property: JsonPropertyName("eier_kildetype")] string EierKildetype,
    [property: JsonPropertyName("eier_ekstern_id")] string EierEksternId,
    [property: JsonPropertyName("navn")] string? Navn,
    [property: JsonPropertyName("url")] string? Url,
    [property: JsonPropertyName("eier")] AltinnPlanEier Eier,
    [property: JsonPropertyName("referanser")] IReadOnlyList<AltinnPlanReferanse> Referanser);

public sealed record AltinnPlanSammenslatt(
    [property: JsonPropertyName("kildetype")] string Kildetype,
    [property: JsonPropertyName("ekstern_id")] string EksternId,
    [property: JsonPropertyName("navn")] string Navn,
    [property: JsonPropertyName("til")] IReadOnlyList<AltinnPlanReferanse> Til,
    [property: JsonPropertyName("flertydig")] bool Flertydig);

public sealed record AltinnPlanUtelatt(
    [property: JsonPropertyName("kildetype")] string Kildetype,
    [property: JsonPropertyName("ekstern_id")] string EksternId,
    [property: JsonPropertyName("navn")] string Navn,
    [property: JsonPropertyName("eier")] AltinnPlanEier Eier,
    [property: JsonPropertyName("grunn")] string? Grunn);

/// <summary>Lovreferansene fra forarbeidet (<c>forarbeid/&lt;kildetype&gt;/lovreferanser.json</c>) som finnes i korpuset, per (kildetype, ekstern id).
/// Samme utvalg som <see cref="Skjemaforarbeid"/>: <c>i_korpus</c> og en <c>node_eid</c>.</summary>
public sealed class AltinnLovreferanser
{
    private readonly ILookup<(string, string), (Guid RettskildeId, string NodeEid, string? Tekst)> _refs;
    private AltinnLovreferanser(ILookup<(string, string), (Guid, string, string?)> refs) => _refs = refs;

    public IEnumerable<(Guid RettskildeId, string NodeEid, string? Tekst)> For(string kildetype, string eksternId) => _refs[(kildetype, eksternId)];

    public static AltinnLovreferanser Tom { get; } = new(Array.Empty<(string, string, Guid, string, string?)>().ToLookup(x => (x.Item1, x.Item2), x => (x.Item3, x.Item4, x.Item5)));

    public static AltinnLovreferanser Les(string forarbeidMappe)
    {
        var alle = new List<(string, string, Guid, string, string?)>();
        foreach (var kt in AltinnHandlingImport.Kildetyper)
        {
            var fil = Path.Combine(forarbeidMappe, kt, "lovreferanser.json");
            if (!File.Exists(fil)) continue;
            foreach (var x in JsonNode.Parse(File.ReadAllText(fil))?["referanser"] as JsonArray ?? [])
                if ((bool?)x?["i_korpus"] == true && (string?)x?["node_eid"] is { } n && Guid.TryParse((string?)x?["rettskilde_id"], out var rk)
                    && (string?)x?["ekstern_id"] is { } e)
                    alle.Add((kt, e, rk, n, (string?)x?["tekst"]));
        }
        return new AltinnLovreferanser(alle.ToLookup(x => (x.Item1, x.Item2), x => (x.Item3, x.Item4, x.Item5)));
    }
}

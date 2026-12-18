using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// Arbeidskø for godkjenning av begreps-FOREKOMSTER funnet ved deterministisk mønstersveip (docs/24
/// §1.2/§3 punkt 4) — selve KØEN (opprett/finn/liste/godkjenn/avvis/hardslett), nøyaktig samme
/// rolle-fordeling som <see cref="VirksomhetKandidatTjeneste"/> spiller for
/// <see cref="VirksomhetKandidatEntitet"/>. Selve SVEIPEFUNKSJONEN (M1/M11-mønstergjenkjenningen mot
/// <see cref="RettskildeNodeEntitet"/>-treet) ligger i <see cref="BegrepsoppdagelseSveipTjeneste"/>, en
/// egen klasse — sveipet trenger kun <see cref="OpprettEllerFinnAsync"/> herfra for å legge treff i
/// køen.
/// <para>
/// <b>Hvem eier den nye <see cref="BegrepEntitet"/>-raden ved godkjenning?</b>
/// <see cref="BegrepsforekomstEntitet"/> har (bevisst, docs/24 §2.1) INGEN <c>VirksomhetId</c> — en
/// forekomst er et objektivt, delt faktum om rettskildeteksten, ikke noens arbeidsprodukt ennå. Men
/// <see cref="BegrepEntitet"/> (for ordinære fakta-/handlingsbegrep, <c>Begrepskategori=null</c>) krever
/// en eiende virksomhet (§0.1), og <see cref="TekstTaggEntitet.VirksomhetId"/> er ikke-nullbar. Løsning,
/// konsistent med hvordan «Identifiser begrep» (<see cref="BegrepsforslagTjeneste.KjorForslagAsync"/>)
/// allerede løser NØYAKTIG samme spørsmål for KI-forslag mot delte rettskilder: den GODKJENNENDE
/// brukeren oppgir eksplisitt hvilken virksomhets register forekomsten skal landes i
/// (<paramref name="virksomhetId"/> på <see cref="GodkjennAsync"/>) — IKKE en automatisk utledning (som
/// <c>AnsvarligDepartement</c>-oppslaget <see cref="NavnekandidatOppdagelseTjeneste"/> bruker), siden
/// den mekanismen løser et annet spørsmål (hvem EIER en delt navneform) enn dette (hvilket register skal
/// et NYTT, ordinært fakta-/handlingsbegrep legges i). Dette er ikke eksplisitt besluttet av docs/24 selv
/// — et bevisst, dokumentert designvalg tatt i denne runden, ikke en stille antakelse.
/// </para>
/// </summary>
public sealed class BegrepsforekomstTjeneste(
    RegelIdeDbContext db, TekstTaggTjeneste tekstTaggTjeneste, BegrepsregisterTjeneste begrepsregister)
{
    /// <summary>Idempotent — samme (rettskilde, node, START-posisjon) gir samme rad tilbake i stedet for
    /// et duplikat, uansett status (docs/24 §4 siste punkt) — nøyaktig samme mønster som
    /// <see cref="VirksomhetKandidatTjeneste.OpprettEllerFinnAsync"/>/<see cref="NavnekandidatOppdagelseTjeneste.OpprettEllerFinnAsync"/>.</summary>
    public async Task<BegrepsforekomstEntitet> OpprettEllerFinnAsync(
        Guid rettskildeId, string nodeEid, string begrep, string begrepOriginal, string? definisjon,
        string kildetype, string monsterId, string konfidens, string scope, string? scopeRefEid,
        int startOffset, int endOffset, string opprettetAv, CancellationToken ct = default)
    {
        var eksisterende = await db.Begrepsforekomster.FirstOrDefaultAsync(
            k => k.RettskildeId == rettskildeId && k.NodeEid == nodeEid && k.StartOffset == startOffset, ct);
        if (eksisterende is not null) return eksisterende;

        var node = await db.RettskildeNoder.FirstOrDefaultAsync(n => n.RettskildeId == rettskildeId && n.Eid == nodeEid, ct);
        if (node is null)
        {
            throw new ArgumentException($"Fant ingen rettskilde-node med eId '{nodeEid}' i rettskilde '{rettskildeId}'. Ingen gjettet fallback.");
        }
        if (endOffset <= startOffset || startOffset < 0 || endOffset > (node.Tekst?.Length ?? 0))
        {
            throw new ArgumentException(
                $"Ugyldig tegnintervall [{startOffset}, {endOffset}) for node '{nodeEid}' (tekstlengde {node.Tekst?.Length ?? 0}).");
        }

        var forekomst = new BegrepsforekomstEntitet
        {
            Id = Guid.NewGuid(),
            RettskildeId = rettskildeId,
            NodeEid = nodeEid,
            StartOffset = startOffset,
            EndOffset = endOffset,
            Begrep = begrep,
            BegrepOriginal = begrepOriginal,
            Definisjon = definisjon,
            Kildetype = kildetype,
            MonsterId = monsterId,
            Konfidens = konfidens,
            Scope = scope,
            ScopeRefEid = scopeRefEid,
            Status = "Venter",
            OpprettetAv = opprettetAv,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        };
        db.Begrepsforekomster.Add(forekomst);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Samme racy-sveip-vern som NavnekandidatOppdagelseTjeneste.OpprettEllerFinnAsync — to
            // overlappende sveip kan begge passere FirstOrDefaultAsync-sjekken over før noen av dem
            // committer.
            db.Entry(forekomst).State = EntityState.Detached;
            var vantLopet = await db.Begrepsforekomster.FirstOrDefaultAsync(
                k => k.RettskildeId == rettskildeId && k.NodeEid == nodeEid && k.StartOffset == startOffset, ct);
            if (vantLopet is not null) return vantLopet;
            throw;
        }
        return forekomst;
    }

    /// <summary>Kun <c>'Venter'</c>-rader — se <see cref="ListerAsync"/> for full liste med status=<c>null</c>.</summary>
    public Task<List<BegrepsforekomstEntitet>> ListerVentendeAsync(
        Guid? rettskildeId = null, string? monsterId = null, CancellationToken ct = default) =>
        ListerAsync(rettskildeId, monsterId, "Venter", null, ct);

    /// <summary>Full liste, valgfritt filtrert på rettskilde/mønster/status/konfidens.
    /// <paramref name="status"/> = <c>null</c> betyr ALLE statuser (samme eksplisitte "ingen stille
    /// standard" -mønster som <see cref="VirksomhetKandidatTjeneste.ListerAsync"/>).
    /// <para>
    /// [Ny, definisjonsmønster-runden, 2026-09-09, issue #214 akseptansekriterium 3]
    /// <paramref name="konfidens"/> — samme filter-parameter <c>/api/navnekandidater</c> alt har etter
    /// konfidens-runden (docs/31 §9). Nødvendig her fordi konfidensen nå er DET som skiller M11s to
    /// markørklasser fra hverandre: <c>'hoy'</c> = «menes/forstås/regnes», <c>'lav'</c> =
    /// «beregnes/angir» (se <see cref="BegrepsoppdagelseSveipTjeneste"/> for hvorfor de deler
    /// <c>MonsterId</c>).
    /// </para></summary>
    public Task<List<BegrepsforekomstEntitet>> ListerAsync(
        Guid? rettskildeId = null, string? monsterId = null, string? status = null, string? konfidens = null,
        CancellationToken ct = default)
    {
        var spørring = db.Begrepsforekomster.AsQueryable();
        if (status is not null) spørring = spørring.Where(k => k.Status == status);
        if (rettskildeId is not null) spørring = spørring.Where(k => k.RettskildeId == rettskildeId);
        if (monsterId is not null) spørring = spørring.Where(k => k.MonsterId == monsterId);
        if (konfidens is not null) spørring = spørring.Where(k => k.Konfidens == konfidens);
        return spørring.OrderBy(k => k.RettskildeId).ThenBy(k => k.NodeEid).ThenBy(k => k.StartOffset).ToListAsync(ct);
    }

    /// <summary>
    /// Godkjenner forekomsten: revaliderer mot nodens DÅVÆRENDE tekst (samme "matcher ikke → kast"-vern
    /// som <see cref="VirksomhetKandidatTjeneste.GodkjennAsync"/> — kaster <see cref="ArgumentException"/>
    /// hvis rettskilden er endret siden sveipet i stedet for å stille lagre en tagg/et begrep som ikke
    /// faktisk stemmer med gjeldende tekst), oppretter en ekte <see cref="TekstTaggEntitet"/>
    /// (<c>Kind="begrep"</c>) OG en ny <see cref="BegrepEntitet"/>-rad i <paramref name="virksomhetId"/>
    /// sitt register via <see cref="BegrepsregisterTjeneste.OpprettFraForekomstAsync"/> — se klassekommentaren
    /// for hvorfor <paramref name="virksomhetId"/> er et eksplisitt parameter, ikke utledet.
    /// </summary>
    public async Task<BegrepsforekomstEntitet?> GodkjennAsync(
        Guid id, Guid virksomhetId, string behandletAv, CancellationToken ct = default)
    {
        var forekomst = await db.Begrepsforekomster.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (forekomst is null) return null;
        if (forekomst.Status != "Venter")
        {
            throw new ArgumentException(
                $"Forekomsten har status '{forekomst.Status}' — kan kun godkjenne forekomster med status 'Venter'.");
        }
        if (!await db.Virksomheter.AnyAsync(v => v.Id == virksomhetId, ct))
        {
            throw new ArgumentException($"Fant ingen virksomhet med id '{virksomhetId}'. Ingen gjettet fallback.");
        }
        if (string.IsNullOrWhiteSpace(forekomst.Definisjon))
        {
            throw new ArgumentException(
                "Forekomsten har ingen definisjonstekst — kan ikke opprette et begrep uten definisjon. Ingen gjettet fallback.");
        }

        var node = await db.RettskildeNoder.FirstOrDefaultAsync(
            n => n.RettskildeId == forekomst.RettskildeId && n.Eid == forekomst.NodeEid, ct);
        if (node is null)
        {
            throw new ArgumentException(
                $"Fant ikke noden '{forekomst.NodeEid}' i rettskilde '{forekomst.RettskildeId}' lenger. Ingen gjettet fallback.");
        }

        var tekst = node.Tekst ?? "";
        if (forekomst.StartOffset < 0 || forekomst.EndOffset > tekst.Length || forekomst.EndOffset <= forekomst.StartOffset)
        {
            throw new ArgumentException(
                $"Forekomstens tegn-intervall [{forekomst.StartOffset}, {forekomst.EndOffset}) er ikke lenger gyldig " +
                $"for noden (tekstlengde {tekst.Length}) — noden er trolig endret siden sveipet. Kjør sveipet på nytt.");
        }

        var faktiskUtdrag = tekst[forekomst.StartOffset..forekomst.EndOffset];
        if (faktiskUtdrag != forekomst.BegrepOriginal)
        {
            throw new ArgumentException(
                $"Teksten i det lagrede intervallet ('{faktiskUtdrag}') samsvarer ikke lenger med forekomstens " +
                $"opprinnelige ordlyd ('{forekomst.BegrepOriginal}') — noden er trolig endret siden sveipet. " +
                "Ingen gjettet fallback. Kjør sveipet på nytt.");
        }

        // Samme 30-tegns kontekstvindu som VirksomhetKandidatTjeneste.GodkjennAsync/klientens manuelle tagging.
        const int kontekstLengde = 30;
        var quotePrefix = tekst[Math.Max(0, forekomst.StartOffset - kontekstLengde)..forekomst.StartOffset];
        var quoteSuffix = tekst[forekomst.EndOffset..Math.Min(tekst.Length, forekomst.EndOffset + kontekstLengde)];

        // [ENDRET, docs/39 §4] Har taggingen av alle lag alt foreslått et begrep for forekomsten (BegrepId satt, status fortsatt Venter), er
        // godkjenningen en godkjenning av det forslaget: samme rad, ikke en ny. Taggene finnes da også, og hoppes over nedenfor.
        var foreslatt = forekomst.BegrepId is { } fid
            ? await db.Begreper.FirstOrDefaultAsync(b => b.Id == fid && b.Entitetsstatus == "gjeldende", ct)
            : null;
        BegrepEntitet begrep;
        if (foreslatt is not null)
        {
            begrep = foreslatt;
            // Bare et begrep taggingen selv foreslo, godkjennes her. En forekomst som er knyttet til en klasse, rolle eller et område i registeret,
            // endrer ikke godkjenningen av det.
            if (begrep.Godkjenning == Strukturkanter.MaskineltForeslatt && begrep.Begrepskategori is null
                && begrep.OppdagelsesKilde?.StartsWith(TaggingAlleLagTjeneste.ForekomstKildePrefiks, StringComparison.Ordinal) == true)
            {
                begrep.Godkjenning = Strukturkanter.Godkjent;
                begrep.SistEndretAv = behandletAv;
                begrep.SistEndretTidspunkt = DateTimeOffset.UtcNow;
                db.Proveniens.Add(ProveniensHjelper.NyRad("begrep", begrep.Id, begrep.VirksomhetId, "godkjent", behandletAv));
            }
        }
        else
        {
            begrep = await begrepsregister.OpprettFraForekomstAsync(
                virksomhetId, forekomst.Begrep, forekomst.Definisjon, forekomst.NodeEid, behandletAv, ct);
        }

        var finnes = await db.TekstTagger.FirstOrDefaultAsync(t => t.RettskildeId == forekomst.RettskildeId && t.NodeEid == forekomst.NodeEid
            && t.StartOffset == forekomst.StartOffset && t.EndOffset == forekomst.EndOffset && t.Entitetsstatus == "gjeldende"
            && t.RefId == begrep.Id, ct);
        if (finnes is null)
        {
            var tagg = await tekstTaggTjeneste.OpprettAsync(
                forekomst.RettskildeId, virksomhetId, behandletAv, forekomst.NodeEid,
                forekomst.StartOffset, forekomst.EndOffset, quotePrefix, faktiskUtdrag, quoteSuffix, "begrep", ct,
                TaggKilder.Forekomst, $"forekomst:{forekomst.Id}");
            if (tagg is null)
            {
                throw new ArgumentException(
                    $"Fant ikke noden '{forekomst.NodeEid}' ved oppretting av tagg (racy sletting?). Ingen gjettet fallback.");
            }
            await tekstTaggTjeneste.KobleTilEntitetAsync(tagg.Id, begrep.Id, behandletAv, ct);
        }
        await TaggAndreForekomsterISammeRettskildeAsync(forekomst, begrep, virksomhetId, behandletAv, ct);

        forekomst.BegrepId = begrep.Id;
        forekomst.Status = "Godkjent";
        forekomst.BehandletAv = behandletAv;
        forekomst.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return forekomst;
    }

    /// <summary>
    /// [Ny, 2026-09-02, Johann: "Ordet farlig last brukes 3 ganger utover definisjonen ... ser ikke at
    /// de andre stedene er markert med knytning til begrepet"] Etter at selve definisjonsforekomsten er
    /// tagget (over), søker denne gjennom RESTEN av SAMME rettskildes noder etter andre eksakte,
    /// ordgrense-avgrensede forekomster av <paramref name="forekomst"/>.Begrep og oppretter en
    /// <see cref="TekstTaggEntitet"/> (samme <c>Kind="begrep"</c>, koblet til samme
    /// <paramref name="begrep"/>) for hver av dem — nøyaktig samme ordgrense-regex
    /// (<c>\b...\b</c>, <see cref="RegexOptions.IgnoreCase"/>) som <c>BegrepBruktIRettskilderTjeneste</c>
    /// allerede bruker for det rå fulltekstsøket, IKKE en ny fuzzy-mekanisme.
    /// <para>
    /// <b>Bevisst KUN innenfor samme rettskilde som definisjonen</b> — å tagge andre dokumenter ville
    /// vært akkurat den sammenblandingen av "samme ord" og "samme begrep" Johann påpekte er feil (se
    /// klassekommentaren til <c>BegrepBruktIRettskilderTjeneste</c>, som bevisst er et upartisk
    /// KORPUS-søk og IKKE skal endres til å opprette tagger).
    /// </para>
    /// <para>
    /// <b>Idempotent</b>: hopper over ethvert tegnintervall som allerede har en gjeldende tagg (uansett
    /// hvilken entitet den peker på) — unngår dobbel-tagging av samme tekstbit hvis to uavhengige
    /// forekomster av samme term begge godkjennes, eller hvis noen allerede har tagget stedet manuelt.
    /// </para>
    /// </summary>
    private async Task TaggAndreForekomsterISammeRettskildeAsync(
        BegrepsforekomstEntitet forekomst, BegrepEntitet begrep, Guid virksomhetId, string behandletAv, CancellationToken ct)
    {
        const int kontekstLengde = 30; // samme kontekstvindu som selve definisjonstaggen over.
        // [ENDRET, Refs #486] Samme ordgrense som aktørtaggingen (AktoridentitetTjeneste.HeleOrd): bindestrek rett foran er ikke ordgrense
        // («EØS-staten»). Før: \b, som regnet bindestrek som ordgrense.
        var mønster = AktoridentitetTjeneste.HeleOrd(forekomst.Begrep, RegexOptions.IgnoreCase);

        var noder = await db.RettskildeNoder
            .Where(n => n.RettskildeId == forekomst.RettskildeId && n.Tekst != null
                        && !n.Opphevet && n.Entitetsstatus == "gjeldende")
            .ToListAsync(ct);
        // [Ny, Refs #486] Ordsperren: «statsråd» i «Kongen i statsråd» eller «vedtak i statsråd» er ikke rollen og tagges ikke mot begrepet.
        // Konvensjonstekst slås opp bare når termen har en sperre.
        var konvensjon = Ordsperrer.HarSperre(forekomst.Begrep)
            ? await Ordsperrer.KonvensjonsnoderAsync(db, noder.Select(n => n.Id).ToList(), ct) : [];

        foreach (var node in noder)
        {
            var tekst = node.Tekst!;
            foreach (Match m in mønster.Matches(tekst))
            {
                if (Ordsperrer.Vurder(forekomst.Begrep, tekst, m.Index, m.Index + m.Length, konvensjon.Contains(node.Id)) is not null) continue;
                // Selve definisjonsforekomsten er allerede tagget over — ikke dupliser den.
                if (node.Eid == forekomst.NodeEid && m.Index == forekomst.StartOffset && m.Index + m.Length == forekomst.EndOffset)
                {
                    continue;
                }

                var alleredeTagget = await db.TekstTagger.AnyAsync(
                    t => t.RettskildeId == forekomst.RettskildeId && t.NodeEid == node.Eid
                         && t.StartOffset == m.Index && t.EndOffset == m.Index + m.Length
                         && t.Entitetsstatus == "gjeldende", ct);
                if (alleredeTagget) continue;

                var quotePrefix = tekst[Math.Max(0, m.Index - kontekstLengde)..m.Index];
                var quoteSuffix = tekst[(m.Index + m.Length)..Math.Min(tekst.Length, m.Index + m.Length + kontekstLengde)];

                var nyTagg = await tekstTaggTjeneste.OpprettAsync(
                    forekomst.RettskildeId, virksomhetId, behandletAv, node.Eid,
                    m.Index, m.Index + m.Length, quotePrefix, m.Value, quoteSuffix, "begrep", ct,
                    TaggKilder.Forekomst, $"forekomst:{forekomst.Id}");
                if (nyTagg is null) continue; // noden ble fjernet mellom spørringen over og OpprettAsync — hopp over i stedet for å kaste.
                await tekstTaggTjeneste.KobleTilEntitetAsync(nyTagg.Id, begrep.Id, behandletAv, ct);
            }
        }
    }

    public async Task<BegrepsforekomstEntitet?> AvvisAsync(Guid id, string behandletAv, CancellationToken ct = default)
    {
        var forekomst = await db.Begrepsforekomster.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (forekomst is null) return null;
        if (forekomst.Status != "Venter")
        {
            throw new ArgumentException(
                $"Forekomsten har status '{forekomst.Status}' — kan kun avvise forekomster med status 'Venter'.");
        }
        forekomst.Status = "Avvist";
        forekomst.BehandletAv = behandletAv;
        forekomst.BehandletTidspunkt = DateTimeOffset.UtcNow;
        // [Ny, docs/39 §4] Et maskinelt forslag fra taggingen av alle lag avvises sammen med forekomsten, og taggene det la på (kilde forekomst,
        // samme forekomst) arkiveres. Et begrep et menneske har godkjent, eller som forekomsten bare er knyttet til (registeret), røres ikke.
        if (forekomst.BegrepId is { } bid
            && await db.Begreper.FirstOrDefaultAsync(b => b.Id == bid && b.Godkjenning == Strukturkanter.MaskineltForeslatt
                && b.OppdagelsesKilde != null && b.OppdagelsesKilde.StartsWith(TaggingAlleLagTjeneste.ForekomstKildePrefiks), ct) is { } forslag)
        {
            forslag.Godkjenning = Strukturkanter.Avvist;
            forslag.AvvisningBegrunnelse = "Forekomsten ble avvist.";
            forslag.SistEndretAv = behandletAv;
            forslag.SistEndretTidspunkt = DateTimeOffset.UtcNow;
            var detalj = $"forekomst:{forekomst.Id}";
            foreach (var t in await db.TekstTagger.Where(t => t.RefId == bid && t.Kilde == TaggKilder.Forekomst && t.KildeDetalj == detalj
                         && t.Entitetsstatus == "gjeldende").ToListAsync(ct))
            {
                t.Entitetsstatus = "arkivert";
                db.Proveniens.Add(ProveniensHjelper.NyRad("tekst_tagg", t.Id, t.VirksomhetId, "arkivert", behandletAv));
            }
        }
        await db.SaveChangesAsync(ct);
        return forekomst;
    }

    /// <summary>Hardsletting — kun for <c>'Avvist'</c>-rader, samme begrunnelse som
    /// <see cref="VirksomhetKandidatTjeneste.HardslettAvvistAsync"/>: en <c>'Godkjent'</c>-rad har en
    /// ekte tagg (og et ekte begrep) som ikke kan fjernes i etterkant (<see cref="TekstTaggTjeneste.SlettAsync"/>
    /// nekter å fjerne en tagg med <c>RefId</c> satt), og en <c>'Venter'</c>-rad skal behandles, ikke
    /// bare forsvinne.</summary>
    public async Task<bool> HardslettAvvistAsync(Guid id, CancellationToken ct = default)
    {
        var forekomst = await db.Begrepsforekomster.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (forekomst is null) return false;
        if (forekomst.Status != "Avvist")
        {
            throw new ArgumentException("Kun avviste forekomster kan hardslettes. Godkjenn eller avvis først.");
        }
        db.Begrepsforekomster.Remove(forekomst);
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>Massehardsletting — bulk-varianten av <see cref="HardslettAvvistAsync"/>, samme
    /// Avvist-only-restriksjon (se den metodens kommentar).</summary>
    public async Task<int> HardslettAlleAvvisteAsync(
        Guid? rettskildeId = null, string? status = null, CancellationToken ct = default)
    {
        if (status is not null && status != "Avvist")
        {
            throw new ArgumentException(
                $"Massehardsletting kan kun rettes mot 'Avvist'-rader (status='{status}' er ikke tillatt).");
        }

        var spørring = db.Begrepsforekomster.Where(k => k.Status == "Avvist");
        if (rettskildeId is not null) spørring = spørring.Where(k => k.RettskildeId == rettskildeId);
        var rader = await spørring.ToListAsync(ct);
        db.Begrepsforekomster.RemoveRange(rader);
        await db.SaveChangesAsync(ct);
        return rader.Count;
    }
}

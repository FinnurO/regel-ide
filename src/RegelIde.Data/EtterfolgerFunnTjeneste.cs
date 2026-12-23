using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>[Ny, oppdraget 2026-12-18 krav 3] Ett funn som ble (eller ville blitt) skrevet: den nedlagte aktøren, tittelen, om det fantes fra før,
/// og Forvaltningsdatabasens etterfølgere (ekstern merknad, aldri hjemmel).</summary>
public sealed record EtterfolgerFunnRad(Guid AktorId, string Navn, string Status, int Ansvar, int IkkeFulgt, string Tittel, bool Fantes,
    IReadOnlyList<string> FdbEtterfolgere);

/// <summary>[Ny, krav 3] Rapporten fra <see cref="EtterfolgerFunnTjeneste.KjorAsync"/>. <see cref="Koblet"/>: nedlagte aktører med ansvar der alt gikk
/// videre. <see cref="Funn"/>: nedlagte aktører med ansvar der noe ikke kunne følges.</summary>
public sealed record EtterfolgerFunnRapport(bool Skrevet, int Nedlagte, int MedAnsvar, int Koblet, int DelvisKoblet, int Nye, int Fantes,
    IReadOnlyList<EtterfolgerFunnRad> Funn, IReadOnlyList<string> Feil);

/// <summary>
/// [Ny, oppdraget 2026-12-18 «aktørlista, fire krav» krav 3] Funnene for nedlagte aktører der ansvaret ikke kan følges entydig til en aktør som lever
/// (<see cref="Etterfolgerkjeder"/>): ingen etterfølger, flere etterfølgere uten fordeling, eller en etterfølger som selv er nedlagt uten videre
/// kobling. Ett funn per nedlagt aktør som har ansvar (egne koblinger eller eierskap) som ikke gikk videre. Kategori <c>uklarhet_hull</c>, undertype
/// <c>hull</c>, oppdagelseskilde <see cref="OppdagelsesKilde"/>, ekstern nøkkel <c>aktorliste-etterfolger:&lt;aktør-id&gt;</c>, så en ny kjøring ikke
/// lager det samme funnet to ganger (<see cref="FunnTjeneste.OpprettAsync"/>).
/// <para>
/// <b>Forvaltningsdatabasen</b> (CLAUDE.md §24) slås opp på navnet når en klient er gitt: står den nedlagte aktøren der med «nedlagt til», står de
/// enhetene i funnet som ekstern merknad med Sikts sitering. De brukes ikke til å koble ansvaret: det avgjøres av etterfølgerkantene i modellen.
/// </para>
/// </summary>
public sealed class EtterfolgerFunnTjeneste(RegelIdeDbContext db, StrukturkantTjeneste kanttjeneste, ForvaltningsdatabaseKlient? fdb = null)
{
    public const string OppdagelsesKilde = "monster:aktorliste-etterfolger";
    public const string NokkelPrefiks = "aktorliste-etterfolger:";

    public async Task<EtterfolgerFunnRapport> KjorAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        var alle = await new AktorLovkoblingTjeneste(db, kanttjeneste).AlleAsync(ct);
        var medAnsvar = alle.Kjeder.Where(k => k.Kjede.Ansvar > 0).ToList();
        var mangler = medAnsvar.Where(k => k.Kjede.IkkeFulgt > 0).ToList();
        var nokler = mangler.Select(k => NokkelPrefiks + k.Id).ToList();
        var finnes = (await db.Funn.AsNoTracking().Where(f => f.EksternNokkel != null && nokler.Contains(f.EksternNokkel)).Select(f => f.EksternNokkel!)
            .ToListAsync(ct)).ToHashSet();
        var funnTjeneste = new FunnTjeneste(db);
        var rader = new List<EtterfolgerFunnRad>();
        var feil = new List<string>();
        int nye = 0, fantes = 0;
        foreach (var k in mangler)
        {
            var nokkel = NokkelPrefiks + k.Id;
            var dato = k.Nedlagt is { } d ? $" (nedlagt {d:dd.MM.yyyy})" : "";
            var tittel = $"Ansvaret etter {k.Navn}{dato} kan ikke følges til en aktør som lever";
            var hvorfor = k.Kjede.Status switch
            {
                Kjedestatus.Fordeling => $"{k.Kjede.Grunn} Kandidatene er {string.Join(", ", k.Kjede.Kandidater.Select(n => n.Navn))}. "
                    + $"{k.Kjede.IkkeFulgt} av {k.Kjede.Ansvar} koblinger og eierskap står i rettskilder som ingen eller flere av dem forvalter i dag, "
                    + "så de kan ikke fordeles uten å gjette.",
                _ => $"{k.Kjede.Grunn} {k.Kjede.IkkeFulgt} koblinger og eierskap går ikke videre.",
            };
            List<string> fdbEtterfolgere = [];
            string? fdbTekst = null;
            if (fdb is not null)
            {
                try
                {
                    var sok = await fdb.SokAsync(k.Navn, ct);
                    var treff = sok.Data.Where(t => t.Eksakt && !t.Aktiv).ToList();
                    if (treff.Count == 1 && await fdb.EnhetAsync(treff[0].Id, ct) is { } enhet)
                    {
                        fdbEtterfolgere = enhet.Data.NedlagtTil.Select(r => r.Navn).ToList();
                        fdbTekst = fdbEtterfolgere.Count == 0
                            ? $"Forvaltningsdatabasen har enheten ({enhet.Data.Lenke}), men ingen «nedlagt til». {enhet.Sitering}"
                            : $"Forvaltningsdatabasen oppgir «nedlagt til»: {string.Join(", ", fdbEtterfolgere)} ({enhet.Data.Lenke}). Ekstern merknad, ikke "
                              + $"hjemmel; etterfølgeren må finnes i vedtaket i korpuset før ansvaret kobles. {enhet.Sitering}";
                    }
                    else fdbTekst = treff.Count == 0 ? "Forvaltningsdatabasen har ingen nedlagt enhet med nøyaktig dette navnet." :
                        $"Forvaltningsdatabasen har {treff.Count} nedlagte enheter med dette navnet; ingen er valgt.";
                }
                catch (Exception e) when (e is FdbUtilgjengeligException or HttpRequestException or TaskCanceledException)
                {
                    feil.Add($"{k.Navn}: Forvaltningsdatabasen svarte ikke ({e.Message}).");
                }
            }
            rader.Add(new EtterfolgerFunnRad(k.Id, k.Navn, k.Kjede.Status, k.Kjede.Ansvar, k.Kjede.IkkeFulgt, tittel, finnes.Contains(nokkel), fdbEtterfolgere));
            if (finnes.Contains(nokkel)) { fantes++; continue; }
            if (!skriv) { nye++; continue; }
            List<NyKobling> koblinger = [new(Funn.BerortAktor, k.Navn, "Den nedlagte aktøren", VirksomhetId: k.Id)];
            koblinger.AddRange(k.Kjede.Kandidater.Select(n => new NyKobling(Funn.BerortAktor, n.Navn, "Kandidat i etterfølgerkjeden (modellen)", VirksomhetId: n.Id)));
            koblinger.AddRange(k.Kjede.Kanter.Select(id => new NyKobling(Funn.Etterfolger, "Etterfølgerkanten", "R etterfolger i modellen", StrukturkantId: id)));
            var (_, ny) = await funnTjeneste.OpprettAsync(new NyttFunn(Funn.UklarhetHull, "hull", tittel,
                $"{hvorfor} Ansvaret vises derfor ikke hos noen aktør som lever (aktørlista, docs/37 §14). Ingen etterfølger er gjettet." +
                (fdbTekst is null ? "" : " " + fdbTekst),
                OppdagelsesKilde, FunnetI: "Aktørlista: etterfølgerkjeder", EksternNokkel: nokkel, Koblinger: koblinger), bruker, ct);
            if (ny) nye++; else fantes++;
        }
        return new EtterfolgerFunnRapport(skriv, alle.Kjeder.Count, medAnsvar.Count, medAnsvar.Count(k => k.Kjede.IkkeFulgt == 0),
            mangler.Count(k => k.Kjede.Fulgt > 0), nye, fantes, rader, feil);
    }
}

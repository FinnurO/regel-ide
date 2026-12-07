using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>Resultatet av <see cref="KiSporRolleTjeneste.KommunensKlageorganAsync"/>.</summary>
/// <param name="Skrevet">Rollen ble opprettet i dette kallet.</param>
/// <param name="Finnes">En gjeldende rolle med navnet fantes alt; ingenting er endret.</param>
/// <param name="Hull">Hvorfor rollen ikke kan opprettes (hjemmelen finnes ikke i korpus, eller fila mangler posten). Null når alt er i orden.</param>
public sealed record KiSporRolleResultat(bool Skrevet, bool Finnes, Guid? BegrepId, string Term, string Godkjenning, string? Kunnskapsstatus,
    Guid? HjemmelRettskildeId, string? HjemmelEid, string? Hull, IReadOnlyList<string> NesteSteg);

/// <summary>
/// [Ny, Johanns svar 2026-12-07 (2)] Rollen «kommunens klageorgan» som et MASKINELT FORSLAG, synlig bare i KI-sporet. Kjeden for barnehageloven har
/// klagepremisser fra rollen (t01–t04), og organimporten fra Stavangers delegeringsreglement kobler kommunens særskilte klagenemnd til den (u3).
/// Uten rollen blir begge hull, også i KI-sporet.
/// <para>Regler (CLAUDE.md §4, §8):</para>
/// <list type="bullet">
/// <item>Bare denne ene rollen. Utdanningsdirektoratet og resten av aktørkøen venter på et menneske (avgjørelsen samme dag).</item>
/// <item>Navnet er «kommunens klageorgan», ordet tjenestefasiten og organimporten slår opp (uten store/små bokstaver). Forhåndsklassifiseringen
/// foreslo nodenavnet «klageinstans (kommunal)», men da ville importene ikke funnet rollen.</item>
/// <item>Hjemmel, kunnskapsstatus og tolkningsargumenter er forhåndsklassifiseringens (n127: forvaltningsloven § 28 andre ledd, fortolkning,
/// ordlyd og kontekst_system), aldri fritt valgt. Finnes ikke bestemmelsen i korpus, skrives ingenting.</item>
/// <item>Godkjenning <c>maskinelt_foreslatt</c> og oppdagelseskilde <c>forhandsklassifisering:n127</c>: «Kvalitetssikret» skjuler rollen og alt
/// som går til den (<see cref="Spor.ErNodeKvalitetssikret"/>), og presisjonsregisteret har ingen måling for den («ikke målt»).</item>
/// <item>Tørrkjøring er standard. Idempotent: finnes en gjeldende rolle med navnet, endres ingenting.</item>
/// <item>Forekomstene i aktørkøen tagges ikke; navnet blir stående i køen til et menneske har vurdert det.</item>
/// </list>
/// </summary>
public sealed class KiSporRolleTjeneste(RegelIdeDbContext db)
{
    public const string Term = "kommunens klageorgan";
    public const string Forhandsnokkel = "kommunens klageorgan";
    public const string Oppdagelseskilde = "forhandsklassifisering:n127";

    public static readonly IReadOnlyList<string> NesteSteg =
    [
        "POST /api/fasit/tjenester/import?fil=barnehageloven.json&torrkjoring=false (klagepremissene t01–t04 fra rollen)",
        "POST /api/fasit/kommunal/import?fil=stavanger-klagenemnd.json&torrkjoring=false (u3: klagenemnda innehar rollen)",
    ];

    public async Task<KiSporRolleResultat> KommunensKlageorganAsync(bool skriv, string bruker, CancellationToken ct = default)
    {
        var finnes = await db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Rolle && b.Entitetsstatus == "gjeldende")
            .Where(b => b.Term.ToLower() == Term).FirstOrDefaultAsync(ct);
        if (finnes is not null)
        {
            return new KiSporRolleResultat(false, true, finnes.Id, finnes.Term, finnes.Godkjenning ?? "ikke satt (før #385)", finnes.Kunnskapsstatus,
                finnes.LovkildeId, finnes.LovreferanseEid, null, NesteSteg);
        }

        var post = Forhandsklassifisering.Alle.FirstOrDefault(p => p.Nokkel == Forhandsnokkel);
        if (post?.Hjemmel is not { RettskildeId: { } rettskildeId } h || Forhandsklassifisering.Type(post) != Forhandstype.Rolle)
        {
            return Hull($"Forhåndsklassifiseringen har ingen rolle med hjemmel for «{Forhandsnokkel}». Ingenting er skrevet.");
        }
        if (!await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == rettskildeId && n.Eid == h.Eid && n.Entitetsstatus == "gjeldende", ct))
        {
            return Hull($"Bestemmelsen {h.Eid} finnes ikke som gjeldende node i rettskilden {rettskildeId}. Ingenting er skrevet.");
        }

        var grunnlag = new Utsagnsgrunnlag
        {
            Grunnlag = Utsagnsgrunnlag.Hjemmel, HjemmelRettskildeId = rettskildeId, HjemmelEid = h.Eid, Kunnskapsstatus = h.Kunnskapsstatus,
            Godkjenning = Strukturkanter.MaskineltForeslatt, Tolkningsargumenter = h.Tolkningsargumenter?.ToList(),
            Begrunnelse = $"Maskinelt forslag for KI-sporet (prosjekteierens avgjørelse 2026-12-07), ikke vurdert av et menneske. Hjemmel og "
                          + $"tolkning fra forhåndsklassifiseringen ({Forhandsklassifisering.Kilde}, n{post.Nr}; KI-agent og juristrunde, #440)."
                          + (h.Tolkningsbegrunnelse is { } tb ? $" {tb}" : ""),
        };
        grunnlag.Valider();
        if (!skriv)
        {
            return new KiSporRolleResultat(false, false, null, Term, grunnlag.Godkjenning, grunnlag.Kunnskapsstatus, rettskildeId, h.Eid, null, NesteSteg);
        }

        var begrep = await new VirksomhetsbegrepTjeneste(db).OpprettGruppebegrepAsync(Nodetyper.Rolle, rettskildeId, Term, bruker, h.Eid, ct);
        grunnlag.SkrivTil(begrep, Oppdagelseskilde);
        begrep.SistEndretAv = bruker;
        begrep.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return new KiSporRolleResultat(true, false, begrep.Id, begrep.Term, begrep.Godkjenning!, begrep.Kunnskapsstatus, rettskildeId, h.Eid, null, NesteSteg);

        KiSporRolleResultat Hull(string hvorfor) =>
            new(false, false, null, Term, Strukturkanter.MaskineltForeslatt, null, null, null, hvorfor, []);
    }
}

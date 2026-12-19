using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// [Ny, issue #394 AK 1, Johanns beslutning 2026-10-23] Én standardregel for en generisk navneform: hvordan referenten utledes når ingen
/// manuell binding dekker forekomsten. Reglene er kode, ikke data — det er tre, de er bestemt av Johann, og en ny regel er en ny
/// utledningsmåte (en ny kodevei), ikke en ny rad. Samme valg som <see cref="Klasseregler"/> for utledet medlemskap (#384).
/// </summary>
/// <param name="Term">Den generiske navneformens term (små bokstaver).</param>
/// <param name="Regelkode">Stabil kode for regelen; står i oppslagssvaret og i begrunnelser.</param>
/// <param name="Navn">Regelen i klart språk, slik den vises.</param>
/// <param name="Forklaring">Hva regelen gjør, med et eksempel — samme ord som profilsiden (avledet slutning, premiss, grunnlag).</param>
/// <param name="Grunnlag">Det rettslige grunnlaget regelen bygger på, i klart språk.</param>
/// <param name="Kunnskapsstatus">Kunnskapsstatusen et svar fra regelen får: alltid <c>avledet</c> (en slutning fra premissene).</param>
public sealed record GeneriskStandardregel(string Term, string Regelkode, string Navn, string Forklaring, string Grunnlag, string Kunnskapsstatus)
{
    /// <summary>[Ny, issue #470] Bestemmelsene i korpus grunnlaget bygger på, med eId og ordlyd. Tom for «departementet», der grunnlaget er
    /// ressortvedtakene (premissene i hvert svar). Sitatene kontrolleres mot korpuset før «fylkeskommunen» skrives
    /// (<see cref="FylkeskommunenOppsettTjeneste"/>).</summary>
    public IReadOnlyList<StandardregelHjemmel> Hjemler { get; init; } = [];
}

/// <summary>[Ny, issue #470] Én bestemmelse en standardregel bygger på: verksnivå-eId, henvisningen i klart språk og ordlyden.</summary>
public sealed record StandardregelHjemmel(string Eid, string Henvisning, string Sitat);

/// <summary>Hvordan et standardregelsvar ble funnet.</summary>
public static class StandardregelRute
{
    /// <summary>Ressortfordelingen fra organiseringsvedtakene (F forvaltning med lovens ELI, #395), vurdert av et menneske. Primær kilde.</summary>
    public const string Ressortfordeling = "ressortfordeling";
    /// <summary>Lovdatas felt «Ansvarlig departement». Sekundær kilde, brukt bare når ressortfordelingen ikke gir et vurdert svar.</summary>
    public const string Lovdata = "lovdata";
    /// <summary>[Ny, Johanns beslutning på PR #398 2026-10-26] Lovdatas felt bruker et UTGÅTT navn, og navnehistorikken fra
    /// organiseringsvedtakene (#395) fører det til nøyaktig ett levende departement. Sekundær kilde, utgått navn.</summary>
    public const string LovdataUtgattNavn = "lovdata_utgatt_navn";
    /// <summary>En fast referent (en klasse): «kommunen» → klassen kommune, «fylkeskommunen» → klassen fylkeskommune.</summary>
    public const string FastReferent = "fast_referent";
}

/// <summary>Utfallet av en standardregel for én rettskilde.</summary>
public static class StandardregelUtfall
{
    public const string Lost = "lost";
    public const string IkkeLost = "ikke_lost";
    public const string Flertydig = "flertydig";
}

/// <summary>Ett premiss et standardregelsvar bygger på. <see cref="Type"/>: <c>ressortkant</c> (F forvaltning; <see cref="KantId"/> og
/// <see cref="Status"/> er kantens), <c>lovdata_felt</c> (Lovdatas «Ansvarlig departement»), <c>navnehistorikk</c> (en navneform med samme navn, #395), <c>klasse</c> (den faste referenten, med
/// klassens hjemmel).</summary>
public sealed record StandardregelPremiss(
    string Type, string Tekst, Guid? KantId = null, string? Status = null, string? Kunnskapsstatus = null,
    Guid? HjemmelRettskildeId = null, string? HjemmelEid = null, string? Dokumentasjon = null);

/// <summary>
/// Svaret fra en standardregel for én rettskilde. <see cref="Dokumentasjon"/> er <c>primaer</c> når svaret bygger på vurderte
/// modellutsagn (ressortkant godkjent eller faglig vurdert, klassens hjemmel), <c>sekundaer</c> når det bygger på Lovdatas felt.
/// <see cref="Merknader"/> sier det en leser må vite: at et ressortforslag venter, at Lovdata avviker, at en del av loven er lagt til et
/// annet departement.
/// </summary>
public sealed record StandardregelSvar(
    string Term, string Regelkode, string Regelnavn, string Utfall, string? Rute, Kantnode? Referent, KantnodeVisning? ReferentVisning,
    string Kunnskapsstatus, string? Dokumentasjon, DateOnly Oppslagsdato, DateOnly? GyldigFra, DateOnly? GyldigTil, string Forklaring,
    IReadOnlyList<StandardregelPremiss> Premisser, IReadOnlyList<string> Merknader)
{
    /// <summary>[#395 M5] Satt når referenten er en nedlagt aktør (svaret gjelder en dato før nedleggelsen).</summary>
    public DateOnly? ReferentNedlagt { get; init; }
    /// <summary>[Ny, Johanns avgjørelse på #397 2026-10-26] Navnet er brukt av flere identiteter, og svaret er valgt etter dato: identiteten
    /// som SIST hadde navnet (gjeldende versjon), eller som hadde det på versjonens dato (eldre versjon). Merket «utgått navn, valgt etter
    /// dato».</summary>
    public bool ValgtEtterDato { get; init; }
}

/// <summary>Andelen rettskilder der ordet står, per utfall og rute — målingen i PR-en og på oversikten.</summary>
public sealed record StandardregelDekning(
    string Term, int Rettskilder, int Ressortfordeling, int Lovdata, int LovdataUtgattNavn, int FastReferent, int IkkeLost, int Flertydig,
    int RessortforslagVenter, IReadOnlyDictionary<string, int> IkkeLostGrunner, IReadOnlyList<StandardregelDekningRad> Eksempler);

public sealed record StandardregelDekningRad(Guid RettskildeId, string Tittel, string Utfall, string? Rute, string? Referent, string Forklaring);

/// <summary>
/// [Ny, issue #394 AK 1–3] Standardreglene for generiske navneformer og utledningen av referenten for én rettskilde.
/// <para>
/// <b>«departementet»</b> (<c>ansvarlig_departement</c>): det departementet som har forvaltningsansvaret for rettskilden på datoen.
/// [LÅST, Johanns beslutning 2026-10-23, kommentar på #394] Grunnlaget er <b>ressortfordelingen</b> fra #395 — F forvaltning-kantene med
/// lovens ELI (<see cref="StrukturkantEntitet.ObjektEli"/>) — og Lovdatas «Ansvarlig departement» er bare en fallback, merket sekundær
/// kilde. Rekkefølgen:
/// </para>
/// <list type="number">
/// <item>En ressortkant for HELE loven (<see cref="DepartementLivslopTjeneste.ErHeleLoven"/>) som gjelder på datoen og er <b>godkjent eller
/// faglig vurdert</b>. Én referent → svaret, primær kilde. Flere ulike → flertydig, ingen valgt.</item>
/// <item>Ellers Lovdatas felt, når det oppgir nøyaktig ett departement som finnes i katalogen i dag (<see cref="VirksomhetOppslagTjeneste"/>,
/// som aldri treffer et nedlagt departement). Sekundær kilde. Står det en ressortkant som FORSLAG (ikke vurdert), sier merknaden at den
/// venter og om den sier det samme — forslaget brukes ikke som svar (det er ikke vurdert av noen).</item>
/// <item>[Ny, Johanns beslutning på PR #398] Bruker Lovdatas felt et UTGÅTT navn, og navnehistorikken (navneformer «utgått» fra
/// livsløpet, #395) fører det til nøyaktig én levende aktør uten at andre identiteter har brukt navnet, er den aktøren svaret — merket
/// «sekundær kilde, utgått navn». Brukt av flere identiteter → flertydig.</item>
/// <item>Ellers ikke løst, med grunnen (ingen kilde, flere departementer i Lovdata, navnet finnes ikke i katalogen eller i historikken, eller
/// bare et nedlagt departement har hatt det).</item>
/// </list>
/// <para>
/// <b>Gyldighet over tid.</b> Datoen er oppslagsdatoen (standard: i dag) for den gjeldende versjonen, og versjonens egen dato
/// (konsolidert dato, ellers ikrafttredelse) for en eldre versjon — det departementet som hadde ansvaret da teksten gjaldt. En ressortkant
/// til et departement som senere er nedlagt, er svaret for datoer før nedleggelsen (kantens <c>gyldig_til</c> er nedleggelsen, #395), og
/// svaret sier at aktøren er nedlagt. Lovdatas felt sier bare hvem som har ansvaret i dag, og brukes for en eldre versjon med det i merknaden.
/// </para>
/// <para>
/// <b>Forskrifter.</b> Ressortvedtakene fordeler lover, ikke forskrifter, så for en forskrift finnes ingen ressortkant med dens egen ELI.
/// Departementet for hjemmelsloven brukes IKKE (det ville vært en gjetning: en forskrift kan ha flere hjemmelslover). Lovdatas felt er da
/// eneste kilde, merket sekundær.
/// </para>
/// <para>
/// <b>«statsforvalteren»</b> og <b>«kommunen»</b> har fast referent: klassen statsforvalter og klassen kommune (#384). Et svar herfra sier
/// hva slags aktør omtalen gjelder, ikke hvilken (hvilken kommune i den enkelte saken er #314). Sikkerhet og omfang er vurdert i
/// juristrunden på PR-en (CLAUDE.md §23).
/// </para>
/// <para>
/// [Ny, issue #470, Johanns ja 2026-11-17] <b>«fylkeskommunen»</b> har fast referent klassen fylkeskommune (#442: kommuneloven § 2-1 første ledd,
/// medlemmene etter § 3-1 første ledd andre punktum og fjerde ledd, Oslo unntatt). Hvilken fylkeskommune det er i en sak, avgjøres av saken: den
/// som har ansvar for fylket saken hører til (territoriekanten), eller den som er part. Det er #314, ikke regelen. Regelen gjetter ikke ut fra
/// teksten: navngir kilden en bestemt fylkeskommune («Troms fylkeskommune», «fylkeskommunen i Nordland»), gir den hull, og ordet bindes med den
/// vanlige bindingen (<see cref="FylkeskommunenOppsettTjeneste"/> foreslår bindingen der samme paragraf navngir nøyaktig én). Regelen gir aldri
/// Oslo: klassen har ikke Oslo som medlem, og der kilden legger fylkeskommunens oppgaver til Oslo kommune, står det i en merknad (Oslo kommune i
/// fylkeskommunens sted er #464).
/// </para>
/// <para>
/// Svarene lagres ikke (samme prinsipp som de avledede svarene i #345): de regnes ut ved oppslag, så en ressortkant som godkjennes i
/// forslagskøen, slår igjennom straks.
/// </para>
/// </summary>
public sealed class GeneriskStandardregelTjeneste(RegelIdeDbContext db)
{
    public const string AnsvarligDepartement = "ansvarlig_departement";
    public const string KlasseStatsforvalter = "klasse_statsforvalter";
    public const string KlasseKommune = "klasse_kommune";
    public const string KlasseFylkeskommune = "klasse_fylkeskommune";
    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] «fylkesmannens» → den historiske klassen fylkesmann (navnet til og med 2020).</summary>
    public const string KlasseFylkesmann = "klasse_fylkesmann";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] «politidistrikt» med bøyningsformene → klassen fra gruppen «Politi- og
    /// lensmannsdistrikter» i Forvaltningsdatabasen (docs/37 §11.13).</summary>
    public const string KlassePolitidistrikt = "klasse_politidistrikt";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Gruppen i Forvaltningsdatabasen klassen kommer fra. Klassen finnes på lenken til
    /// gruppen (<see cref="ForvaltningsdatabaseGrupperTjeneste"/>), ikke på termen, som er gruppens navn.</summary>
    public const int PolitidistriktGruppeFdbId = 13621;

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Politiloven § 16 første ledd: inndelingen i politidistrikter.</summary>
    public const string PolitidistriktEid = "https://lovdata.no/eli/lov/1995/08/04/53/nor/§16/ledd-1";
    public const string PolitidistriktSitat = "Riket inndeles i politidistrikter med en politimester som sjef for hvert distrikt.";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Lovens ord og bøyningsformene, bokmål og nynorsk.</summary>
    public static readonly string[] Politidistriktformer =
    [
        "politidistrikt", "politidistriktet", "politidistrikter", "politidistriktene", "politidistrikta",
        "politidistrikts", "politidistriktets", "politidistrikters", "politidistriktenes", "politidistriktas",
    ];

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «tingrett» med bøyningsformene → klassen fra gruppen «Tingretter» i Forvaltningsdatabasen
    /// (docs/37 §14). Som «politidistrikt»: klassen, ikke én bestemt tingrett.</summary>
    public const string KlasseTingrett = "klasse_tingrett";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «lagmannsrett» med bøyningsformene → klassen fra gruppen «Lagmannsrettene» (#560).</summary>
    public const string KlasseLagmannsrett = "klasse_lagmannsrett";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «retten» → klassen «alminnelige domstoler» (domstolloven § 1 første ledd): den domstolen
    /// som behandler saken, ikke én bestemt.</summary>
    public const string KlasseDomstol = "klasse_alminnelig_domstol";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Gruppene i Forvaltningsdatabasen klassene kommer fra. Begge står under
    /// Domstoladministrasjonen (13658). Tingrettene står ikke enkeltvis i databasen; medlemmene leses av forskriften om rettskretser.</summary>
    public const int TingrettGruppeFdbId = 13611;
    public const int LagmannsrettGruppeFdbId = 55330;

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Domstolloven § 1 første ledd: «De alminnelige domstoler er: Høyesterett,
    /// lagmannsrettene, tingrettene». Grunnlaget for klassen «alminnelige domstoler» og lovens ord for de to gruppene.</summary>
    public const string DomstollovenEli = "https://lovdata.no/eli/lov/1915/08/13/5/nor";
    public const string AlminneligeDomstolerEid = DomstollovenEli + "/§1/ledd-1";
    public const string AlminneligeDomstolerSitat = "De alminnelige domstoler er:";
    public const string HoyesterettEid = AlminneligeDomstolerEid + "/punkt-1";
    public const string LagmannsretteneEid = AlminneligeDomstolerEid + "/punkt-2";
    public const string TingretteneEid = AlminneligeDomstolerEid + "/punkt-3";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Termen for klassen «retten» peker på. Lovens ord (domstolloven § 1 første ledd).</summary>
    public const string AlminneligeDomstolerTerm = "alminnelige domstoler";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Lovens ord og bøyningsformene, bokmål og nynorsk. «Lagmannsrettene» er ikke med: det er
    /// termen til klassen selv, og lasteren treffer klassen direkte på den.</summary>
    public static readonly string[] Tingrettformer =
    [
        "tingrett", "tingretten", "tingretter", "tingrettene", "tingrettane",
        "tingretts", "tingrettens", "tingretters", "tingrettenes", "tingrettanes",
    ];

    public static readonly string[] Lagmannsrettformer =
    [
        "lagmannsrett", "lagmannsretten", "lagmannsretter", "lagmannsrettane",
        "lagmannsretts", "lagmannsrettens", "lagmannsretters", "lagmannsrettenes", "lagmannsrettanes",
    ];

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «retten» og genitiven. Ubestemt «rett» er ikke med: det er like ofte «rett til».</summary>
    public static readonly string[] Rettenformer = ["retten", "rettens"];

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] Den historiske klassen «fylkesmann» finnes på termen, som klassen statsforvalter.</summary>
    public const string FylkesmannKlasseTerm = "fylkesmann";

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] Kgl.res. 18. desember 2020 nr. 2867 punkt 1 og 4: navnebyttet fra fylkesmann til
    /// statsforvalter, med den nynorske formen, fra 1. januar 2021. Hjemmelen for de nye navneformene og for den historiske klassen.</summary>
    public const string NavnebytteEid = "https://lovdata.no/eli/forskrift/2020/12/18/2867/nor/punkt-1";
    public const string NavnebytteFraEid = "https://lovdata.no/eli/forskrift/2020/12/18/2867/nor/punkt-4";
    public const string NavnebytteSitat =
        "Navn på fylkesmannsembetene endres fra «Fylkesmannen» til «Statsforvalteren» på bokmål og «Statsforvaltaren» på nynorsk.";
    public const string NavnebytteFraSitat = "Navneendringene gjelder fra 1. januar 2021.";
    public static readonly DateOnly FylkesmannGyldigTil = new(2020, 12, 31);

    /// <summary>Klassen «statsforvalter» finnes på termen (fast term, unik indeks <c>ux_begreper_nodebegrep_fast_term</c>).</summary>
    public const string StatsforvalterKlasseTerm = "statsforvalter";

    /// <summary>[Ny, issue #470] Deklarert før <see cref="Alle"/>, fordi statiske felt initialiseres i tekstrekkefølge. Kommuneloven § 2-1 første ledd, hjemmelen for klassene kommune og fylkeskommune.</summary>
    private static readonly StandardregelHjemmel Inndeling = new(Klasseregler.KommunelovenInndelingEid, "kommuneloven § 2-1 første ledd",
        "Norge er inndelt i kommuner og fylkeskommuner med en egen folkevalgt ledelse.");

    private static readonly StandardregelHjemmel Navnebytte = new(NavnebytteEid, "kgl.res. 18. desember 2020 nr. 2867 punkt 1", NavnebytteSitat);
    private static readonly StandardregelHjemmel NavnebytteFra = new(NavnebytteFraEid, "kgl.res. 18. desember 2020 nr. 2867 punkt 4", NavnebytteFraSitat);

    private static readonly StandardregelHjemmel Politidistrikter = new(PolitidistriktEid, "politiloven § 16 første ledd", PolitidistriktSitat);

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] «politidistrikt» og bøyningsformene: klassen politidistrikt, som «statsforvalteren».</summary>
    private static GeneriskStandardregel Politidistriktform(string term) =>
        new(term, KlassePolitidistrikt, "Klassen politidistrikt",
            $"«{term}» betyr et politidistrikt — klassen, ikke ett bestemt. Hvilket politidistrikt det er i en sak, avgjøres av saken. Navngir kilden "
            + "et distrikt («Oslo politidistrikt»), gir regelen ikke svar, og ordet bindes.",
            "Klassen er gruppen «Politi- og lensmannsdistrikter» i Forvaltningsdatabasen (organiseringen, ikke hjemmel). Lovens ord står i politiloven "
            + "§ 16 første ledd: riket inndeles i politidistrikter, og Kongen fastsetter inndelingen.",
            Strukturkanter.Avledet) { Hjemler = [Politidistrikter] };

    private static readonly StandardregelHjemmel Tingrettene = new(TingretteneEid, "domstolloven § 1 første ledd nr. 3", "tingrettene");
    private static readonly StandardregelHjemmel Lagmannsrettene = new(LagmannsretteneEid, "domstolloven § 1 første ledd nr. 2", "lagmannsrettene");
    private static readonly StandardregelHjemmel AlminneligeDomstoler = new(AlminneligeDomstolerEid, "domstolloven § 1 første ledd",
        AlminneligeDomstolerSitat);

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «tingrett» og bøyningsformene: klassen fra gruppen «Tingretter», som «politidistrikt».</summary>
    private static GeneriskStandardregel Tingrettform(string term) =>
        new(term, KlasseTingrett, "Klassen tingrett",
            $"«{term}» betyr en tingrett — klassen, ikke én bestemt. Hvilken tingrett det er i en sak, avgjøres av saken (rettskretsen). Navngir kilden "
            + "en tingrett («Oslo tingrett»), gir regelen ikke svar, og ordet bindes.",
            "Klassen er gruppen «Tingretter» i Forvaltningsdatabasen (organiseringen, ikke hjemmel). Medlemmene er tingrettene forskriften om "
            + "inndelingen av rettskretser og lagdømmer navngir. Lovens ord står i domstolloven § 1 første ledd nr. 3.",
            Strukturkanter.Avledet) { Hjemler = [Tingrettene] };

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «lagmannsrett» og bøyningsformene: klassen fra gruppen «Lagmannsrettene».</summary>
    private static GeneriskStandardregel Lagmannsrettform(string term) =>
        new(term, KlasseLagmannsrett, "Klassen lagmannsrett",
            $"«{term}» betyr en lagmannsrett — klassen, ikke én bestemt. Hvilken lagmannsrett det er i en sak, avgjøres av saken (lagdømmet). "
            + "Navngir kilden en lagmannsrett («Borgarting lagmannsrett»), gir regelen ikke svar, og ordet bindes.",
            "Klassen er gruppen «Lagmannsrettene» i Forvaltningsdatabasen (organiseringen, ikke hjemmel). Lovens ord står i domstolloven § 1 første "
            + "ledd nr. 2.",
            Strukturkanter.Avledet) { Hjemler = [Lagmannsrettene] };

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] «retten»: klassen «alminnelige domstoler».</summary>
    private static GeneriskStandardregel Rettenform(string term) =>
        new(term, KlasseDomstol, "Klassen alminnelige domstoler",
            $"«{term}» betyr den domstolen som behandler saken — klassen «alminnelige domstoler» (Høyesterett, lagmannsrettene og tingrettene), ikke "
            + "én bestemt. Hvilken domstol det er, avgjøres av saken og instansen. Navngir kilden en særdomstol (Arbeidsretten, Trygderetten, "
            + "jordskifteretten og andre), gir regelen ikke svar, og ordet bindes. Regelen gjelder bare når ordet står som aktør: «retten til» er en rettighet.",
            "Domstolloven § 1 første ledd: de alminnelige domstoler er Høyesterett, lagmannsrettene og tingrettene. Organiseringen følger "
            + "Forvaltningsdatabasen (Domstolsetaten), som ikke er hjemmel.",
            Strukturkanter.Avledet) { Hjemler = [AlminneligeDomstoler] };

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-10] Nynorsk og genitiv av «statsforvalteren»: samme regel og samme klasse.</summary>
    private static GeneriskStandardregel Statsforvalterform(string term, string beskrivelse) =>
        new(term, KlasseStatsforvalter, "Klassen statsforvalter",
            $"«{term}» ({beskrivelse}) betyr en statsforvalter — klassen, ikke én bestemt, som «statsforvalteren». Hvilken statsforvalter det er i en "
            + "sak, avgjøres av saken. Navngir kilden et embete, gir regelen ikke svar, og ordet bindes.",
            "Klassen statsforvalter, med hjemmelen klassen har. Den nynorske formen står i kgl.res. 18. desember 2020 nr. 2867 punkt 1.",
            Strukturkanter.Avledet) { Hjemler = [Navnebytte] };

    public static readonly IReadOnlyList<GeneriskStandardregel> Alle =
    [
        new("departementet", AnsvarligDepartement, "Ansvarlig departement",
            "«departementet» i en lov betyr det departementet som har forvaltningsansvaret for loven. Eksempel: «departementet» i "
            + "reindriftsloven er Landbruks- og matdepartementet. Svaret er en avledet slutning fra ressortfordelingen (organiseringsvedtakene); "
            + "når den ikke er vurdert for loven, brukes Lovdatas felt «Ansvarlig departement», merket sekundær kilde.",
            "Ressortfordelingen ved kongelig resolusjon: Kongen i statsråd fordeler forvaltningsansvaret for lovene mellom departementene.",
            Strukturkanter.Avledet),
        new("statsforvalteren", KlasseStatsforvalter, "Klassen statsforvalter",
            "«statsforvalteren» betyr en statsforvalter — klassen, ikke én bestemt. Hvilken statsforvalter det er i en sak, avgjøres av "
            + "saken (stedlig tilhørighet), ikke av lovteksten. Eksempel: «statsforvalteren kan gi pålegg» gjelder den statsforvalteren saken hører under.",
            "Klassen statsforvalter, med hjemmelen klassen har.",
            Strukturkanter.Avledet),
        // [Ny, prosjekteierens avgjørelse 2026-12-10] Formene KI-sveipet på de prioriterte lovene ikke fikk løst (docs/37 §10.6).
        Statsforvalterform("statsforvaltaren", "nynorsk"),
        Statsforvalterform("statsforvalterens", "genitiv"),
        Statsforvalterform("statsforvaltarens", "nynorsk genitiv"),
        new("fylkesmannens", KlasseFylkesmann, "Den historiske klassen fylkesmann",
            "«fylkesmannens» betyr en fylkesmann — den historiske klassen, ikke ett bestemt embete. Embetene het fylkesmann til og med 31. desember "
            + "2020 og statsforvalter fra 1. januar 2021. I en gjeldende kilde som ikke er oppdatert, er det samme embete som i dag heter statsforvalter.",
            "Den historiske klassen fylkesmann. Navnebyttet: kgl.res. 18. desember 2020 nr. 2867 punkt 1 og 4.",
            Strukturkanter.Avledet) { Hjemler = [Navnebytte, NavnebytteFra] },
        // [Ny, prosjekteierens avgjørelse 2026-12-11] Lovens ord for klassen fra gruppen «Politi- og lensmannsdistrikter» (docs/37 §11.13).
        .. Politidistriktformer.Select(Politidistriktform),
        // [Ny, prosjekteierens avgjørelse 2026-12-18] Domstolene (docs/37 §14).
        .. Tingrettformer.Select(Tingrettform),
        .. Lagmannsrettformer.Select(Lagmannsrettform),
        .. Rettenformer.Select(Rettenform),
        new("kommunen", KlasseKommune, "Klassen kommune",
            "«kommunen» betyr en kommune — klassen, ikke én bestemt. Hvilken kommune det er i en sak, avgjøres av saken. Eksempel: "
            + "«kommunen skal sørge for» gjelder hver kommune; medlemmene er utledet av områderegisteret.",
            "Klassen kommune (kommuneloven § 2-1 første ledd).",
            Strukturkanter.Avledet) { Hjemler = [Inndeling] },
        // [Ny, issue #470, Johanns ja 2026-11-17] Samme mønster og samme rettskildegrunnlag som «kommunen». Grl. § 49 andre ledd er forankring,
        // ikke hjemmel (#442, juristrunden N7/N8), og står derfor bare i grunnlagsteksten.
        new("fylkeskommunen", KlasseFylkeskommune, "Klassen fylkeskommune",
            "«fylkeskommunen» betyr en fylkeskommune — klassen, ikke én bestemt. Hvilken fylkeskommune det er i en sak, avgjøres av saken: den som "
            + "har ansvar for fylket saken hører til, eller den som er part. Eksempel: «fylkeskommunen skal sørge for» gjelder hver fylkeskommune. "
            + "Navngir kilden en bestemt fylkeskommune, gir regelen ikke svar, og ordet bindes. Oslo er ikke medlem av klassen.",
            "Klassen fylkeskommune (kommuneloven § 2-1 første ledd). Medlemmene: hvert fylke unntatt Oslo utgjør en fylkeskommune med samme navn "
            + "som fylket (§ 3-1 første ledd andre punktum og fjerde ledd). Grunnloven § 49 andre ledd er forankring, ikke hjemmel.",
            Strukturkanter.Avledet)
        {
            Hjemler =
            [
                Inndeling,
                new(Klasseregler.KommunelovenFylkeskommuneEid, "kommuneloven § 3-1 første ledd andre punktum",
                    "Hvert fylke unntatt Oslo utgjør en fylkeskommune."),
                new(Klasseregler.KommunelovenNavneregelEid, "kommuneloven § 3-1 fjerde ledd", "Fylkeskommunen skal ha samme navn som fylket."),
            ],
        },
    ];

    public static GeneriskStandardregel? For(string term) =>
        Alle.FirstOrDefault(r => r.Term == GeneriskNavneformTjeneste.NormaliserTerm(term));

    private readonly Dictionary<(string, Guid, DateOnly?), StandardregelSvar?> _cache = [];

    /// <summary>
    /// Svaret fra standardregelen for <paramref name="term"/> i <paramref name="rettskildeId"/>, eller null når termen ikke har en regel.
    /// <paramref name="dato"/> null = oppslagsdatoen regnes ut fra versjonen (se klassekommentaren).
    /// </summary>
    public async Task<StandardregelSvar?> LosAsync(string term, Guid rettskildeId, DateOnly? dato = null, CancellationToken ct = default)
    {
        var regel = For(term);
        if (regel is null) return null;
        // [ENDRET 2026-12-10] Nøkkelen er termen: flere termer deler regelkoden (statsforvalteren/statsforvaltaren …), og svaret nevner termen.
        var nokkel = (regel.Term, rettskildeId, dato);
        if (_cache.TryGetValue(nokkel, out var svar)) return svar;
        svar = regel.Regelkode switch
        {
            AnsvarligDepartement => await DepartementAsync(regel, rettskildeId, dato, ct),
            KlasseKommune => await FastKlasseAsync(regel, await db.Begreper.FirstOrDefaultAsync(
                b => b.Medlemskapsregel == Klasseregler.OmraderegisterKommune && b.Entitetsstatus == "gjeldende", ct), rettskildeId, dato, ct),
            KlasseFylkeskommune => await FastKlasseAsync(regel, await db.Begreper.FirstOrDefaultAsync(
                b => b.Medlemskapsregel == Klasseregler.OmraderegisterFylkeskommune && b.Entitetsstatus == "gjeldende", ct), rettskildeId, dato, ct),
            KlasseStatsforvalter => await FastKlasseAsync(regel, await db.Begreper.FirstOrDefaultAsync(
                b => b.Begrepskategori == Nodetyper.Klasse && b.Term == StatsforvalterKlasseTerm && b.LovkildeId == null
                     && b.Omradetype == null && b.Entitetsstatus == "gjeldende", ct), rettskildeId, dato, ct),
            KlassePolitidistrikt => await FastKlasseAsync(regel, await PolitidistriktKlasseAsync(ct), rettskildeId, dato, ct),
            KlasseTingrett => await FastKlasseAsync(regel, await KlasseForFdbGruppeAsync(TingrettGruppeFdbId, ct), rettskildeId, dato, ct),
            KlasseLagmannsrett => await FastKlasseAsync(regel, await KlasseForFdbGruppeAsync(LagmannsrettGruppeFdbId, ct), rettskildeId, dato, ct),
            KlasseDomstol => await RettenAsync(regel, rettskildeId, dato, ct),
            KlasseFylkesmann => await FastKlasseAsync(regel, await db.Begreper.FirstOrDefaultAsync(
                b => b.Begrepskategori == Nodetyper.Klasse && b.Term == FylkesmannKlasseTerm && b.LovkildeId == null
                     && b.Omradetype == null && b.Entitetsstatus == "gjeldende", ct), rettskildeId, dato, ct),
            _ => null,
        };
        _cache[nokkel] = svar;
        return svar;
    }

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Klassen fra gruppen «Politi- og lensmannsdistrikter» (lenken til gruppen), eller null.</summary>
    public Task<BegrepEntitet?> PolitidistriktKlasseAsync(CancellationToken ct = default) => KlasseForFdbGruppeAsync(PolitidistriktGruppeFdbId, ct);

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18; skilt ut av <see cref="PolitidistriktKlasseAsync"/>] Klassen for en gruppe i
    /// Forvaltningsdatabasen, funnet på lenken til gruppen, eller null.</summary>
    public Task<BegrepEntitet?> KlasseForFdbGruppeAsync(int fdbId, CancellationToken ct = default)
    {
        var lenke = ForvaltningsdatabaseKlient.Lenke(fdbId);
        return db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Klasse && b.Entitetsstatus == "gjeldende" && b.Godkjenning != Strukturkanter.Avvist
                && b.KildeUtenforKorpusLenker != null && b.KildeUtenforKorpusLenker.Contains(lenke))
            .OrderBy(b => b.OpprettetTidspunkt).FirstOrDefaultAsync(ct);
    }

    /// <summary>[Ny, juristrunden 2026-12-18] En bestemmelse som legger behandlingen etter loven til tingretten («Det hører under tingretten å
    /// avgjøre:», konkursloven § 145 første ledd). Da er «retten» i loven tingretten (konkursretten), ikke hvilken som helst alminnelig domstol:
    /// Høyesterett og lagmannsrettene har bare ankekompetanse. Bokmål og nynorsk.</summary>
    private static readonly Regex HorerUnderTingretten = new(@"^(Det|Dette) høyrer? under (den )?tingrett|^(Det|Dette) hører under (den )?tingrett",
        RegexOptions.Compiled);

    public static bool LeggerTilTingretten(string tekst) => HorerUnderTingretten.IsMatch(tekst);

    /// <summary>[Ny, juristrunden 2026-12-18] «retten»: klassen «Tingretter» når loven selv legger behandlingen til tingretten (hjemmel i den
    /// bestemmelsen), ellers klassen «alminnelige domstoler». Sperrene gjelder i begge tilfeller.</summary>
    private async Task<StandardregelSvar> RettenAsync(GeneriskStandardregel r, Guid rettskildeId, DateOnly? dato, CancellationToken ct)
    {
        var egen = await TingrettPremissAsync(rettskildeId, ct);
        var premisser = new List<StandardregelPremiss>();
        string? grunn = null;
        if (egen is { } e)
        {
            premisser.Add(new StandardregelPremiss("lovbestemmelse", $"«{e.Sitat}»", HjemmelRettskildeId: rettskildeId, HjemmelEid: e.Eid));
            grunn = $"loven legger behandlingen til tingretten («{e.Sitat}», {e.Eid})";
        }
        else
        {
            // [Ny, prosjekteierens avgjørelse 2026-12-19] En forskrift arver premisset fra hjemmelsloven (forskrift om bostyrerens sikkerhetsstillelse
            // med hjemmel i konkursloven). Alle lovene forskriften har hjemmel i, må ha premisset; ellers er instansen ikke gitt.
            var hjemler = await db.RettskildeHjemler.Where(h => h.RettskildeId == rettskildeId)
                .Join(db.Rettskilder.Where(x => x.Kildetype == "Lov"), h => h.HjemmelRettskildeId, x => x.Id, (h, x) => new { h.HjemmelEid, x.Eli })
                .ToListAsync(ct);
            var lover = hjemler.Where(h => h.Eli != null).GroupBy(h => h.Eli!).ToList();
            var arvet = new List<(Guid LovId, string Eid, string Sitat, string HjemmelEid)>();
            foreach (var lov in lover)
            {
                var lovId = await db.Rettskilder.Where(x => x.Eli == lov.Key && x.Entitetsstatus == "gjeldende" && x.Importrolle == "primaer")
                    .Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
                if (lovId is null || await TingrettPremissAsync(lovId.Value, ct) is not { } p) { arvet.Clear(); break; }
                arvet.Add((lovId.Value, p.Eid, p.Sitat, lov.First().HjemmelEid));
            }
            if (arvet.Count > 0)
            {
                foreach (var a in arvet)
                {
                    premisser.Add(new StandardregelPremiss("hjemmel", $"Forskriften har hjemmel i {a.HjemmelEid}", HjemmelRettskildeId: a.LovId,
                        HjemmelEid: a.HjemmelEid));
                    premisser.Add(new StandardregelPremiss("lovbestemmelse", $"«{a.Sitat}»", HjemmelRettskildeId: a.LovId, HjemmelEid: a.Eid));
                }
                grunn = $"forskriften er gitt med hjemmel i en lov som legger behandlingen til tingretten ({string.Join(", ", arvet.Select(a => a.Eid))})";
            }
        }
        if (grunn is null) return await FastKlasseAsync(r, await AlminneligeDomstolerKlasseAsync(ct), rettskildeId, dato, ct);
        var svar = await FastKlasseAsync(r, await KlasseForFdbGruppeAsync(TingrettGruppeFdbId, ct), rettskildeId, dato, ct);
        if (svar.Utfall != StandardregelUtfall.Lost) return svar;
        return svar with
        {
            Forklaring = $"«{r.Term}» betyr klassen {svar.ReferentVisning!.Navn}: {grunn}. Høyesterett og lagmannsrettene har bare ankekompetanse "
                + "(standardregel).",
            Premisser = [.. svar.Premisser, .. premisser],
        };
    }

    /// <summary>Leddet i kilden som legger behandlingen til tingretten (<see cref="LeggerTilTingretten"/>), eller null.</summary>
    private async Task<(string Eid, string Sitat)?> TingrettPremissAsync(Guid rettskildeId, CancellationToken ct)
    {
        var kandidater = await db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && !n.ErMerknad
                && n.Tekst != null && (n.Tekst.StartsWith("Det hører under") || n.Tekst.StartsWith("Det høyrer under")
                    || n.Tekst.StartsWith("Dette hører under")))
            .OrderBy(n => n.Sorteringsrekkefolge).Select(n => new { n.Eid, Tekst = n.Tekst! }).ToListAsync(ct);
        var forste = kandidater.FirstOrDefault(n => n.Eid is not null && LeggerTilTingretten(n.Tekst));
        return forste is null ? null : (forste.Eid!, forste.Tekst.Length > 60 ? forste.Tekst[..60] + "…" : forste.Tekst);
    }

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Klassen «alminnelige domstoler»: termen og hjemmelen i domstolloven § 1 første ledd.</summary>
    public Task<BegrepEntitet?> AlminneligeDomstolerKlasseAsync(CancellationToken ct = default) =>
        db.Begreper.Where(b => b.Begrepskategori == Nodetyper.Klasse && b.Entitetsstatus == "gjeldende" && b.Godkjenning != Strukturkanter.Avvist
                && b.Term == AlminneligeDomstolerTerm && b.LovreferanseEid == AlminneligeDomstolerEid)
            .OrderBy(b => b.OpprettetTidspunkt).FirstOrDefaultAsync(ct);

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] En navngitt tingrett eller lagmannsrett: et ord med stor forbokstav foran ordet
    /// («Oslo tingrett», «Borgarting lagmannsretts»). Ord som ikke er navn («Hver tingrett», «Den lagmannsrett»), er utelatt (<see cref="IkkeNavn"/>,
    /// <see cref="IkkeNavnIntetkjonn"/>). Samme regel som for politidistriktene.</summary>
    public static IReadOnlyList<string> NavngitteDomstoler(string tekst, string ord) =>
        Regex.Matches(tekst, $@"(?<![\p{{L}}\-])(?<navn>[A-ZÆØÅ][\p{{L}}\-]*) {Regex.Escape(ord)}s?(?![\p{{L}}])")
            .Where(m => m.Groups["navn"].Value is var n && !IkkeNavn.Contains(n) && !IkkeNavnIntetkjonn.Contains(n))
            .Select(m => m.Value.TrimEnd('s')).Distinct().ToList();

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Særdomstoler og andre organer som kilden kan mene med «retten». Står ett av dem i kilden,
    /// gir «retten» ikke svar (bind manuelt). Lukket liste.</summary>
    public static IReadOnlyList<string> SardomstolerIKilden(string tekst) =>
        Sardomstol.Matches(tekst).Select(m => m.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    private static readonly Regex Sardomstol = new(
        @"(?<![\p{L}])(Arbeidsretten|Arbeidsrettens|Trygderetten|Trygderettens|[Jj]ordskifterett\p{L}*|Riksretten|Riksrettens|Utmarksdomstolen\p{L}*|"
        + @"[Kk]onsulrett\p{L}*|[Kk]rigsrett\p{L}*|overordentlige? domstol\p{L}*|[Vv]oldgiftsrett\p{L}*)(?![\p{L}])", RegexOptions.Compiled);

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Et navngitt politidistrikt: et ord med stor forbokstav foran «politidistrikt»
    /// («Oslo politidistrikt», «Sør-Øst politidistrikts»). Ord i <see cref="IkkeNavn"/> og <see cref="IkkeNavnIntetkjonn"/> («Hvert
    /// politidistrikt») er ikke navn.</summary>
    public static IReadOnlyList<string> NavngittePolitidistrikter(string tekst) =>
        NavngittPolitidistrikt.Matches(tekst).Where(m => m.Groups["navn"].Value is var n && !IkkeNavn.Contains(n) && !IkkeNavnIntetkjonn.Contains(n))
            .Select(m => m.Value.TrimEnd('s')).Distinct().ToList();

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-11] Intetkjønnsformene foran «politidistrikt» som ikke er navn. Lukket liste, som
    /// <see cref="IkkeNavn"/>; den er egen, så sperren for «fylkeskommunen» er urørt.</summary>
    public static readonly IReadOnlySet<string> IkkeNavnIntetkjonn = new HashSet<string>(StringComparer.Ordinal)
    {
        "Hvert", "Ethvert", "Kvart", "Eitt", "Ett", "Dette", "Eget", "Eige", "Annet", "Nytt", "Hvilket", "Sitt", "Sjølve", "Selve",
    };

    private static readonly Regex NavngittPolitidistrikt = new(
        @"(?<![\p{L}\-])(?<navn>[A-ZÆØÅ][\p{L}\-]*) politidistrikts?(?![\p{L}])", RegexOptions.Compiled);

    private static StandardregelSvar IkkeLost(GeneriskStandardregel r, DateOnly d, string forklaring, List<StandardregelPremiss> premisser,
        List<string> merknader, string utfall = StandardregelUtfall.IkkeLost) =>
        new(r.Term, r.Regelkode, r.Navn, utfall, null, null, null, r.Kunnskapsstatus, null, d, null, null, forklaring, premisser, merknader);

    /// <summary>
    /// [Ny, juristrunden på #394 (runde 1, 2026-10-24)] Når kilden selv sier hva ordet betyr, går kilden foran regelen: regelen gir da
    /// «ikke avklart» med grunnen, og en manuell binding avgjør. Fire sperrer, i rekkefølge:
    /// (a) kilden definerer ordet («Med «Statsforvalteren» forstås …», «med kommune forstås Longyearbyen lokalstyre»);
    /// (b) for «statsforvalteren»: kilden navngir ett embete («Statsforvalteren i Trøndelag avgjør …») — juristen målte 92 noder i 26 kilder;
    /// (c) kilden er et virksomhetsdokument (eid av én aktør, typisk en kommune): «kommunen» er da utstederen (Bergen kommunes retningslinjer);
    /// (d) kilden gjelder Svalbard, Jan Mayen eller Longyearbyen, som ikke er inndelt i kommuner og fylker (Longyearbyen lokalstyre er ikke en
    /// kommune; Jan Mayen ligger under Statsforvalteren i Nordland).
    /// </summary>
    private async Task<string?> SperreAsync(GeneriskStandardregel r, Guid rettskildeId, CancellationToken ct)
    {
        var rk = await db.Rettskilder.Where(x => x.Id == rettskildeId).Select(x => new { x.Tittel, x.Kortnavn, x.VirksomhetId }).FirstOrDefaultAsync(ct);
        if (rk is null) return "Fant ikke rettskilden.";
        var stamme = r.Regelkode switch
        {
            KlasseKommune => "kommun", KlasseFylkeskommune => "fylkeskommun", KlasseFylkesmann => "fylkesmann", KlassePolitidistrikt => "politidistrikt",
            KlasseTingrett => "tingrett", KlasseLagmannsrett => "lagmannsrett", KlasseDomstol => "retten",
            _ => "statsforvalt",
        };
        // [ENDRET, issue #470] For «fylkeskommunen» tillates noen ord mellom ordet og «menes»: forskrift om regionale kulturfond § 3 andre ledd
        // sier «Med fylkeskommune i denne forskriften menes også Longyearbyen lokalstyre» (målt i delt base 2026-11-17: 0 → 1 kilde). For
        // «kommunen» ville samme utvidelse gitt 1 → 4 kilder; det endrer en regel Johann har godtatt tallene for (#394), og er ikke gjort her.
        var mellom = r.Regelkode == KlasseFylkeskommune ? @"(?:[^.;:]{0,60}?\s)?" : "";
        var definisjon = $@"\m(med|ved)\s+«?{stamme}[a-zæøå]*»?\s+{mellom}(menes|meinast|forstås)";
        if (await db.RettskildeNoder.AnyAsync(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                && Regex.IsMatch(n.Tekst, definisjon, RegexOptions.IgnoreCase), ct))
        {
            return $"Kilden definerer selv hva «{r.Term}» betyr. Definisjonen går foran standardregelen — bind manuelt etter den.";
        }
        if (r.Regelkode is KlasseStatsforvalter or KlasseFylkesmann)
        {
            // [ENDRET 2026-12-10] Også nynorsk («Statsforvaltaren i Vestland») og, for «fylkesmannens», det gamle navnet («Fylkesmannen i Agder»).
            var embete = r.Regelkode == KlasseFylkesmann ? "Fylkesmannen" : "Statsforvalt[ae]ren";
            var forEmbete = embete + " i [A-ZÆØÅ]";
            var navngitt = await db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                    && Regex.IsMatch(n.Tekst, forEmbete))
                .Select(n => n.Tekst!).Take(20).ToListAsync(ct);
            if (navngitt.Count > 0)
            {
                var navn = navngitt.SelectMany(t => System.Text.RegularExpressions.Regex.Matches(t, embete + @" i [A-ZÆØÅ][\p{L}]+(?:(?:,| og) [A-ZÆØÅ][\p{L}]+)*")
                    .Select(m => m.Value)).Distinct().Take(3);
                return $"Kilden navngir et bestemt embete ({string.Join(", ", navn)}). «{r.Term}» kan vise tilbake til det — bind manuelt.";
            }
        }
        if (r.Regelkode == KlassePolitidistrikt)
        {
            // [Ny, prosjekteierens avgjørelse 2026-12-11] Sperren for navngitte enkeltdistrikter, som for embetene over.
            var tekster = await db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                    && n.Tekst.Contains(" politidistrikt"))
                .Select(n => n.Tekst!).Take(200).ToListAsync(ct);
            var distrikter = tekster.SelectMany(NavngittePolitidistrikter).Distinct().ToList();
            if (distrikter.Count > 0)
            {
                return $"Kilden navngir et bestemt politidistrikt ({string.Join(", ", distrikter.Take(3))}{(distrikter.Count > 3 ? " …" : "")}). "
                    + $"«{r.Term}» kan vise til det — bind manuelt.";
            }
        }
        if (r.Regelkode is KlasseTingrett or KlasseLagmannsrett or KlasseDomstol)
        {
            // [Ny, prosjekteierens avgjørelse 2026-12-18] Sperren for navngitte domstoler, som for politidistriktene. For «retten» også
            // særdomstolene: Arbeidsretten, Trygderetten, jordskifteretten og de andre i den lukkede lista.
            if (await NavngittDomstolSperreAsync(r, rettskildeId, ct) is { } domstolSperre) return domstolSperre;
        }
        if (r.Regelkode == KlasseFylkeskommune && (await NavngitteFylkeskommunerAsync(rettskildeId, ct)) is { Count: > 0 } fylkeskommuner)
        {
            var navnene = fylkeskommuner.Select(f => f.Navn).Distinct().ToList();
            return $"Kilden navngir en bestemt fylkeskommune ({string.Join(", ", navnene.Take(3))}{(navnene.Count > 3 ? " …" : "")}). "
                + $"«{r.Term}» kan vise til den — bind manuelt.";
        }
        if (rk.VirksomhetId is { } eier)
        {
            var navn = await db.Virksomheter.Where(v => v.Id == eier).Select(v => v.Navn).FirstOrDefaultAsync(ct);
            return $"Kilden er et virksomhetsdokument eid av {navn}. «{r.Term}» kan være utstederen selv — bind manuelt.";
        }
        var tittel = $"{rk.Tittel} {rk.Kortnavn}";
        if (System.Text.RegularExpressions.Regex.IsMatch(tittel, @"Svalbard|Jan Mayen|Longyearbyen", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        {
            return "Kilden gjelder Svalbard, Jan Mayen eller Longyearbyen, som ikke er inndelt i kommuner og fylker — bind manuelt.";
        }
        return null;
    }

    /// <summary>[Ny, prosjekteierens avgjørelse 2026-12-18] Grunnen til at en domstolsregel ikke gir svar i kilden, eller null. «tingrett…» sperres av en
    /// navngitt tingrett, «lagmannsrett…» av en navngitt lagmannsrett, og «retten» av begge og av en særdomstol.</summary>
    private async Task<string?> NavngittDomstolSperreAsync(GeneriskStandardregel r, Guid rettskildeId, CancellationToken ct)
    {
        var ord = r.Regelkode switch
        {
            KlasseTingrett => new[] { "tingrett" },
            KlasseLagmannsrett => ["lagmannsrett"],
            _ => ["tingrett", "lagmannsrett"],
        };
        var noder = db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && n.Tekst != null);
        var tekster = await noder.Where(n => n.Tekst!.Contains(" tingrett") || n.Tekst.Contains(" lagmannsrett")).Select(n => n.Tekst!).Take(400)
            .ToListAsync(ct);
        var navngitte = ord.SelectMany(o => tekster.SelectMany(t => NavngitteDomstoler(t, o))).Distinct().ToList();
        if (navngitte.Count > 0)
        {
            return $"Kilden navngir en bestemt domstol ({string.Join(", ", navngitte.Take(3))}{(navngitte.Count > 3 ? " …" : "")}). "
                + $"«{r.Term}» kan vise til den — bind manuelt.";
        }
        if (r.Regelkode != KlasseDomstol) return null;
        var sar = await noder.Where(n => Regex.IsMatch(n.Tekst!, SardomstolPostgres)).Select(n => n.Tekst!).Take(50).ToListAsync(ct);
        var treff = sar.SelectMany(SardomstolerIKilden).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return treff.Count == 0 ? null
            : $"Kilden nevner en særdomstol eller et annet dømmende organ ({string.Join(", ", treff.Take(3))}). «{r.Term}» kan bety det — bind manuelt.";
    }

    /// <summary>Forfilteret i databasen for <see cref="SardomstolerIKilden"/> (Postgres-regex, uten skille på store og små bokstaver ikke nødvendig).</summary>
    private const string SardomstolPostgres =
        "(Arbeidsrett|Trygderett|ordskifterett|Riksrett|Utmarksdomstol|onsulrett|rigsrett|overordentlige? domstol|oldgiftsrett)";

    /// <summary>
    /// [Ny, issue #470] En navngitt fylkeskommune i teksten: ett eller to ord med stor forbokstav foran «fylkeskommune» eller «fylkeskommuner»
    /// («Troms fylkeskommune», «Troms og Finnmark fylkeskommune», «Nordland og Finnmark fylkeskommuner»), eller «fylkeskommunen i» foran et
    /// slikt ord. Målt i delt base 2026-11-17 (gjeldende primærkilder med «fylkeskommunen»): 13 kilder med treff, og tre av dem var ord som
    /// innleder en setning («Den fylkeskommune hvor løyvesøker har …», «Enhver fylkeskommune plikter …», «Med fylkeskommune … menes …»), og
    /// i hele korpuset ett til («Flere fylkeskommuner»). De
    /// står i <see cref="IkkeNavn"/>, en lukket liste over ord som ikke er navn. Et ord som ikke er på listen og ikke er et navn, gir hull, ikke
    /// et gjettet svar (CLAUDE.md §8). <c>Flertall</c> er true for «… fylkeskommuner» (to eller flere er navngitt).
    /// </summary>
    public static IReadOnlyList<(string Navn, string Ledd, bool Flertall)> NavngitteFylkeskommuner(string tekst)
    {
        var svar = new List<(string, string, bool)>();
        foreach (Match m in NavngittFylkeskommune.Matches(tekst))
        {
            var ledd = m.Groups["ledd"].Value;
            if (!ledd.Contains(" og ", StringComparison.Ordinal) && IkkeNavn.Contains(ledd)) continue;
            svar.Add((m.Value, ledd, m.Groups["fl"].Success));
        }
        foreach (Match m in FylkeskommunenI.Matches(tekst))
        {
            svar.Add((m.Value, m.Groups["ledd"].Value, false));
        }
        return svar;
    }

    private static readonly Regex NavngittFylkeskommune = new(
        @"(?<![\p{L}\-])(?<ledd>(?:[A-ZÆØÅ][\p{L}\-]+ og )?[A-ZÆØÅ][\p{L}\-]+) fylkeskommune(?<fl>r)?(?![\p{L}])", RegexOptions.Compiled);

    private static readonly Regex FylkeskommunenI = new(
        @"(?<![\p{L}])[Ff]ylkeskommunen i (?<ledd>(?:[A-ZÆØÅ][\p{L}\-]+ og )?[A-ZÆØÅ][\p{L}\-]+)", RegexOptions.Compiled);

    /// <summary>[Ny, issue #470] Ord med stor forbokstav som står foran «fylkeskommune» uten å være et navn (setningsinnledning, determinativ).
    /// Lukket liste; et nytt slikt ord gir hull til det legges til her.</summary>
    public static readonly IReadOnlySet<string> IkkeNavn = new HashSet<string>(StringComparer.Ordinal)
    {
        "Den", "Denne", "Dei", "Det", "Ein", "Eit", "En", "Én", "Ei", "Enhver", "Einkvar", "Hver", "Kvar", "Annen", "Anna", "Annan", "Samme",
        "Same", "Vedkommende", "Vedkomande", "Berørt", "Berørte", "Aktuell", "Aktuelle", "Med", "Ved", "Ny", "Nye", "Gjeldende", "Hvilken",
        "Kva", "Eller", "Og", "Som", "Til", "Fra", "Frå", "For", "Av", "I", "At", "Om", "Hos", "Mot", "Under", "Etter", "Begge", "Alle", "Hele",
        "Heile", "Rett", "Rette", "Ansvarlig", "Ansvarleg", "Nærmeste", "Flere", "Fleire", "Andre", "Øvrige",
    };

    /// <summary>[Ny, issue #470] De navngitte fylkeskommunene i rettskildens gjeldende noder, med eId-en der de står. Databasen filtrerer på
    /// ordet; navneregelen kjøres her (.NET-regex, ikke Postgres).</summary>
    public async Task<IReadOnlyList<(string Navn, string Ledd, bool Flertall, string Eid)>> NavngitteFylkeskommunerAsync(Guid rettskildeId,
        CancellationToken ct = default)
    {
        var noder = await db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                && (n.Tekst.Contains("fylkeskommune") || n.Tekst.Contains("Fylkeskommunen i")))
            .OrderBy(n => n.Sorteringsrekkefolge).Select(n => new { n.Eid, Tekst = n.Tekst! }).ToListAsync(ct);
        return noder.SelectMany(n => NavngitteFylkeskommuner(n.Tekst).Select(f => (f.Navn, f.Ledd, f.Flertall, n.Eid))).ToList();
    }

    private async Task<StandardregelSvar> FastKlasseAsync(GeneriskStandardregel r, BegrepEntitet? klasse, Guid rettskildeId, DateOnly? dato,
        CancellationToken ct)
    {
        var d = dato ?? DateOnly.FromDateTime(DateTime.Today);
        if (await SperreAsync(r, rettskildeId, ct) is { } sperre) return IkkeLost(r, d, sperre, [], []);
        if (klasse is null)
        {
            return IkkeLost(r, d, $"Klassen regelen peker på, finnes ikke i modellen. Ingen gjettet fallback.", [], []);
        }
        var hjemmelId = klasse.LovkildeId;
        // Klassene har hjemmelen som verksnivå-eId (lovens ELI + bestemmelsen); rettskilden finnes da på ELI-en (gjeldende versjon).
        if (hjemmelId is null && klasse.LovreferanseEid is { } eid && eid.IndexOf("/nor/", StringComparison.Ordinal) is var i and > 0)
        {
            var eli = eid[..(i + 4)];
            hjemmelId = await db.Rettskilder.Where(x => x.Eli == eli && x.Entitetsstatus == "gjeldende").Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        }
        // [ENDRET etter juristrunden på #394, runde 2] Ingen gjettet status: en klasse uten godkjenning (registrert før #385) vises som
        // «ikke vurdert», ikke som godkjent (docs/33 §5.8), og hjemmelen til en klasse uten vurdert kunnskapsstatus vises som «hjemmel ikke
        // vurdert» — klassen statsforvalter har i dag reindriftsloven § 62 fjerde ledd, som ikke er grunnlaget for klassen.
        var vurdert = klasse.Kunnskapsstatus is not null;
        var merknader = new List<string>();
        // [Ny, juristrunden på #394] En slutning er ikke sterkere enn det svakeste premisset (profilsiden).
        if (klasse.Kunnskapsstatus is null)
        {
            merknader.Add($"Klassen «{klasse.Term}» har ingen vurdert kunnskapsstatus"
                + (klasse.LovreferanseEid is null ? " og ingen hjemmel." : $" (hjemmel: {klasse.LovreferanseEid}).") + " Svaret er ikke sterkere enn det.");
        }
        // [Ny, issue #470] Klassen fylkeskommune er skrevet som forslag (#442). Svaret brukes (som for de andre klassene), men det sies.
        if (klasse.Godkjenning is Strukturkanter.MaskineltForeslatt or Strukturkanter.ManueltForeslatt)
        {
            merknader.Add($"Klassen «{klasse.Term}» er et forslag som ikke er vurdert ennå.");
        }
        if (r.Regelkode == KlasseFylkeskommune)
        {
            merknader.AddRange(await FylkeskommuneMerknaderAsync(rettskildeId, ct));
        }
        if (r.Regelkode == KlasseFylkesmann)
        {
            merknader.Add($"Den historiske klassen fylkesmann gjaldt til og med {FylkesmannGyldigTil:dd.MM.yyyy}. Fra 1. januar 2021 heter embetene "
                + "statsforvalter (kgl.res. 18. desember 2020 nr. 2867 punkt 4); i en kilde som ikke er oppdatert, er det samme embete.");
        }
        var premiss = new StandardregelPremiss("klasse",
            $"Klassen «{klasse.Term}»" + (klasse.LovreferanseEid is null ? " (uten hjemmel i korpus)" : vurdert ? "" : " (hjemmel ikke vurdert)"),
            Status: klasse.Godkjenning, Kunnskapsstatus: klasse.Kunnskapsstatus, HjemmelRettskildeId: vurdert ? hjemmelId : null,
            HjemmelEid: vurdert ? klasse.LovreferanseEid : null);
        return new StandardregelSvar(r.Term, r.Regelkode, r.Navn, StandardregelUtfall.Lost, StandardregelRute.FastReferent,
            Kantnode.Begrep(klasse.Id), new KantnodeVisning("begrep", klasse.Id, klasse.Term, klasse.Begrepskategori), r.Kunnskapsstatus,
            "primaer", d, null, null, $"«{r.Term}» betyr klassen {klasse.Term} (standardregel).", [premiss], merknader);
    }

    /// <summary>
    /// [Ny, issue #470] Det en leser må vite om et svar for «fylkeskommunen»:
    /// <list type="bullet">
    /// <item><b>Oslo.</b> Klassen har ikke Oslo som medlem (kommuneloven § 3-1 første ledd: «Hvert fylke unntatt Oslo utgjør en fylkeskommune»).
    /// Der kilden legger fylkeskommunens oppgaver også til Oslo kommune («i Oslo kommunen», opplæringslova § 28-2), er ordet fortsatt klassen,
    /// og Oslo kommune er en egen adressat etter den bestemmelsen. Det står som merknad, ikke som hull, og Oslo legges ikke til (#464).</item>
    /// <item><b>Eldre versjon.</b> Medlemmene er utledet av dagens inndeling. Da versjonen gjaldt, kan inndelingen ha vært en annen (fylkene ble
    /// slått sammen i 2020 og delt igjen i 2024).</item>
    /// </list>
    /// </summary>
    private async Task<List<string>> FylkeskommuneMerknaderAsync(Guid rettskildeId, CancellationToken ct)
    {
        var merknader = new List<string>();
        var oslo = await db.RettskildeNoder.Where(n => n.RettskildeId == rettskildeId && n.Entitetsstatus == "gjeldende" && n.Tekst != null
                && n.Tekst.Contains("Oslo kommune") && n.Tekst.ToLower().Contains("fylkeskommun"))
            .OrderBy(n => n.Sorteringsrekkefolge).Select(n => n.Eid).Take(3).ToListAsync(ct);
        if (oslo.Count > 0)
        {
            merknader.Add($"Kilden legger fylkeskommunens oppgaver også til Oslo kommune ({string.Join(", ", oslo)}). Klassen fylkeskommune har ikke "
                + "Oslo som medlem (kommuneloven § 3-1 første ledd: «Hvert fylke unntatt Oslo utgjør en fylkeskommune.»). Oslo kommune i "
                + "fylkeskommunens sted er ikke modellert ennå (#464).");
        }
        var status = await db.Rettskilder.Where(x => x.Id == rettskildeId).Select(x => x.Entitetsstatus).FirstOrDefaultAsync(ct);
        if (status is not null && status != "gjeldende")
        {
            merknader.Add("Eldre versjon: klassens medlemmer er utledet av dagens inndeling. Da versjonen gjaldt, kan fylkene og fylkeskommunene ha "
                + "vært andre.");
        }
        return merknader;
    }

    private async Task<StandardregelSvar> DepartementAsync(GeneriskStandardregel r, Guid rettskildeId, DateOnly? dato, CancellationToken ct)
    {
        var rk = await db.Rettskilder.Where(x => x.Id == rettskildeId)
            .Select(x => new { x.Eli, x.Entitetsstatus, x.KonsolidertDato, x.Ikrafttredelse, x.AnsvarligDepartement, Tittel = x.Kortnavn ?? x.Tittel })
            .FirstOrDefaultAsync(ct) ?? throw new ArgumentException($"Fant ingen rettskilde med id '{rettskildeId}'. Ingen gjettet fallback.");
        var merknader = new List<string>();
        var premisser = new List<StandardregelPremiss>();
        var iDag = DateOnly.FromDateTime(DateTime.Today);
        var eldreVersjon = rk.Entitetsstatus != "gjeldende";
        var d = dato ?? (eldreVersjon ? rk.KonsolidertDato ?? rk.Ikrafttredelse ?? iDag : iDag);
        if (dato is null && eldreVersjon)
        {
            merknader.Add(rk.KonsolidertDato is not null || rk.Ikrafttredelse is not null
                ? $"Eldre versjon: oppslaget gjelder versjonens dato ({d:yyyy-MM-dd})."
                : "Eldre versjon uten dato: oppslaget gjelder i dag.");
        }

        // ---- 1. Ressortfordelingen (F forvaltning med lovens ELI) ----
        var kanter = rk.Eli is null ? [] : await db.Strukturkanter
            .Where(k => k.Kategori == Strukturkanter.Oppgave && k.Typekode == "forvaltning" && k.ObjektEli == rk.Eli && k.FraVirksomhetId != null)
            .Select(k => new { k.Id, k.FraVirksomhetId, k.Objekt, k.Status, k.Kunnskapsstatus, k.GyldigFra, k.GyldigTil, k.HjemmelRettskildeId, k.HjemmelEid })
            .ToListAsync(ct);
        bool Gjelder(DateOnly? fra, DateOnly? til) => (fra is null || fra <= d) && (til is null || til >= d);
        var hele = kanter.Where(k => k.Objekt is not null && DepartementLivslopTjeneste.ErHeleLoven(k.Objekt)).ToList();
        var paDato = hele.Where(k => Gjelder(k.GyldigFra, k.GyldigTil)).ToList();
        var vurderte = paDato.Where(k => k.Status is Strukturkanter.Godkjent or Strukturkanter.FagligVurdert).ToList();
        var forslag = paDato.Where(k => k.Status is Strukturkanter.MaskineltForeslatt or Strukturkanter.ManueltForeslatt).ToList();
        var deler = kanter.Where(k => k.Objekt is not null && !DepartementLivslopTjeneste.ErHeleLoven(k.Objekt) && Gjelder(k.GyldigFra, k.GyldigTil)).ToList();

        var navn = new Dictionary<Guid, (string Navn, string? Livsstatus, DateOnly? GyldigTil)>();
        async Task<(string Navn, string? Livsstatus, DateOnly? GyldigTil)> NavnAsync(Guid id)
        {
            if (navn.TryGetValue(id, out var n)) return n;
            var v = await db.Virksomheter.Where(x => x.Id == id).Select(x => new { x.Navn, x.Livsstatus, x.GyldigTil }).FirstAsync(ct);
            n = (await new VirksomhetVisningsnavnTjeneste(db).ForAsync(id, ct) ?? v.Navn, v.Livsstatus, v.GyldigTil);
            navn[id] = n;
            return n;
        }
        StandardregelPremiss Kantpremiss(Guid id, string dept, string? objekt, string status, string? ks, Guid? hId, string? hEid) =>
            new("ressortkant", $"{dept} har forvaltningsansvaret for {objekt ?? "loven"}", id, status, ks, hId, hEid);

        foreach (var k in deler.Where(k => k.Status != Strukturkanter.Avvist))
        {
            merknader.Add($"En del av loven er lagt til {(await NavnAsync(k.FraVirksomhetId!.Value)).Navn} («{Avkort(k.Objekt!)}», "
                + $"{GodkjenningTekst(k.Status)}). «departementet» i den delen kan bety det departementet — bind den delen manuelt.");
        }

        var lovdata = (rk.AnsvarligDepartement ?? []).Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).Distinct().ToList();
        var lovdataPremiss = lovdata.Count == 0 ? null : new StandardregelPremiss("lovdata_felt",
            $"Lovdata oppgir «Ansvarlig departement»: {string.Join(", ", lovdata)}", Dokumentasjon: "sekundaer");

        if (vurderte.Count > 0)
        {
            var referenter = vurderte.Select(k => k.FraVirksomhetId!.Value).Distinct().ToList();
            foreach (var k in vurderte)
            {
                premisser.Add(Kantpremiss(k.Id, (await NavnAsync(k.FraVirksomhetId!.Value)).Navn, k.Objekt, k.Status, k.Kunnskapsstatus,
                    k.HjemmelRettskildeId, k.HjemmelEid));
            }
            if (referenter.Count > 1)
            {
                return IkkeLost(r, d, "Ressortfordelingen gir flere departementer for hele loven på datoen. Ingen er valgt.", premisser, merknader,
                    StandardregelUtfall.Flertydig);
            }
            var vid = referenter[0];
            var dept = await NavnAsync(vid);
            var k0 = vurderte.First(k => k.FraVirksomhetId == vid);
            if (lovdata.Count > 0 && !lovdata.Contains(dept.Navn, StringComparer.OrdinalIgnoreCase) && !eldreVersjon)
            {
                merknader.Add($"Lovdata oppgir {string.Join(", ", lovdata)} (sekundær kilde) — avviker fra ressortfordelingen.");
            }
            return new StandardregelSvar(r.Term, r.Regelkode, r.Navn, StandardregelUtfall.Lost, StandardregelRute.Ressortfordeling,
                Kantnode.Virksomhet(vid), new KantnodeVisning("virksomhet", vid, dept.Navn, null), r.Kunnskapsstatus, "primaer", d,
                k0.GyldigFra, k0.GyldigTil,
                $"«departementet» betyr {dept.Navn}: ressortfordelingen gir departementet forvaltningsansvaret for loven "
                + $"({GodkjenningTekst(k0.Status)}).", premisser, merknader)
            { ReferentNedlagt = dept.Livsstatus == "nedlagt" ? dept.GyldigTil : null };
        }

        // Ingen vurdert ressortkant. Forslagene brukes ikke som svar, men sies.
        var forslagNavn = new List<string>();
        foreach (var k in forslag)
        {
            var n = (await NavnAsync(k.FraVirksomhetId!.Value)).Navn;
            forslagNavn.Add(n);
            premisser.Add(Kantpremiss(k.Id, n, k.Objekt, k.Status, k.Kunnskapsstatus, k.HjemmelRettskildeId, k.HjemmelEid) with
            {
                Tekst = $"Forslag (ikke vurdert): {n} har forvaltningsansvaret for {k.Objekt ?? "loven"}",
            });
        }
        if (forslagNavn.Count > 0)
        {
            merknader.Add($"Et ressortforslag venter på vurdering i forslagskøen: {string.Join(", ", forslagNavn.Distinct())}. Det brukes ikke før "
                + "det er faglig vurdert eller godkjent.");
        }
        else if (rk.Eli is not null && hele.Count > 0)
        {
            // Siste ressortvedtak for loven gjelder ikke på datoen — typisk et nedlagt departement uten lest etterfølger (#395).
            var siste = hele.Where(k => k.GyldigFra is null || k.GyldigFra <= d).OrderByDescending(k => k.GyldigFra).FirstOrDefault();
            if (siste is not null)
            {
                var n = await NavnAsync(siste.FraVirksomhetId!.Value);
                merknader.Add($"Siste ressortvedtak i korpuset for loven gjaldt {n.Navn}"
                    + (siste.GyldigTil is { } t ? $" til {t:yyyy-MM-dd}" : "")
                    + (n.Livsstatus == "nedlagt" ? " (nedlagt)" : "") + "; vedtaket etter det er ikke lest.");
            }
        }

        // ---- 2. Lovdatas felt, sekundær kilde ----
        if (lovdataPremiss is not null) premisser.Add(lovdataPremiss);
        if (lovdata.Count == 0)
        {
            return IkkeLost(r, d, "Ingen vurdert ressortfordeling for rettskilden, og Lovdata oppgir ikke ansvarlig departement.", premisser, merknader);
        }
        if (lovdata.Count > 1)
        {
            return IkkeLost(r, d, $"Ingen vurdert ressortfordeling, og Lovdata oppgir flere departementer ({string.Join(", ", lovdata)}). Ingen er valgt.",
                premisser, merknader, StandardregelUtfall.Flertydig);
        }
        var id = await new VirksomhetOppslagTjeneste(db).FinnVirksomhetIdForNavnAsync(lovdata[0]);
        if (id is null)
        {
            // [ENDRET, Johanns beslutning på PR #398 2026-10-26] Et gammelt navn i Lovdatas felt gir svar når navnehistorikken fra
            // organiseringsvedtakene (#395, navneformer «utgått») fører det til NØYAKTIG ÉN levende aktør, og ingen annen identitet har brukt
            // navnet. Navn gjenbrukes (Barne- og likestillingsdepartementet var et eget departement 2006–2019 OG et tidligere navn for Barne- og
            // familiedepartementet), så et navn som peker på flere identiteter er flertydig, ikke et svar. Et navn som bare fører til et nedlagt
            // departement, eller ikke finnes i historikken, gir fortsatt ikke svar. Før: bare en merknad.
            var lower = lovdata[0].ToLower();
            var historikk = await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.Entitetsstatus == "gjeldende"
                    && b.VirksomhetReferanseId != null && b.Godkjenning != Strukturkanter.Avvist && b.Term.ToLower() == lower)
                .Join(db.Virksomheter, b => b.VirksomhetReferanseId, v => v.Id,
                    (b, v) => new { Vid = v.Id, v.Livsstatus, v.GyldigTil, b.Navneformgrunn, b.Godkjenning, NfFra = b.GyldigFra, NfTil = b.GyldigTil, b.LovkildeId, b.LovreferanseEid })
                .ToListAsync(ct);
            var levendeUtgatt = historikk.Where(h => h.Livsstatus == null && h.Navneformgrunn == "utgatt").ToList();
            var identiteter = historikk.Select(h => h.Vid).Distinct().ToList();
            foreach (var h in historikk)
            {
                var n = await NavnAsync(h.Vid);
                premisser.Add(new StandardregelPremiss("navnehistorikk",
                    $"«{lovdata[0]}» er {(h.Navneformgrunn == "utgatt" ? "et utgått navn" : "navnet")} for {n.Navn}"
                    + (h.NfTil is { } gt ? $" (i bruk til {gt:yyyy-MM-dd})" : "") + (h.Livsstatus == "nedlagt" ? ", som er nedlagt" : ""),
                    Status: h.Godkjenning, HjemmelRettskildeId: h.LovkildeId, HjemmelEid: h.LovreferanseEid, Dokumentasjon: "sekundaer"));
            }
            if (levendeUtgatt.Count > 0 && identiteter.Count == 1)
            {
                var u = levendeUtgatt[0];
                var nv = await NavnAsync(u.Vid);
                if (u.Godkjenning is not null && u.Godkjenning != Strukturkanter.Godkjent)
                {
                    merknader.Add($"Navnehistorikken (det utgåtte navnet «{lovdata[0]}») er et forslag som ikke er vurdert ennå.");
                }
                if (forslagNavn.Count > 0 && !forslagNavn.Contains(nv.Navn, StringComparer.OrdinalIgnoreCase))
                {
                    merknader.Add($"Ressortforslaget ({string.Join(", ", forslagNavn.Distinct())}) avviker fra Lovdata.");
                }
                return new StandardregelSvar(r.Term, r.Regelkode, r.Navn, StandardregelUtfall.Lost, StandardregelRute.LovdataUtgattNavn,
                    Kantnode.Virksomhet(u.Vid), new KantnodeVisning("virksomhet", u.Vid, nv.Navn, null), r.Kunnskapsstatus, "sekundaer", d, null, null,
                    $"«departementet» betyr {nv.Navn}: Lovdatas felt «Ansvarlig departement» (sekundær kilde) oppgir det utgåtte navnet «{lovdata[0]}», "
                    + $"og navnehistorikken fra organiseringsvedtakene fører det til {nv.Navn}.", premisser, merknader);
            }
            if (levendeUtgatt.Count > 0)
            {
                // [Ny, Johanns avgjørelse på #397 2026-10-26] Datoskille: for gjeldende versjon identiteten som SIST hadde navnet (Olje- og
                // energidepartementet 1997–2023 → Energidepartementet, ikke det som ble nedlagt 1993); for en eldre versjon den som hadde navnet på
                // versjonens dato. Ingen entydig → flertydig som før. Navneformenes gyldighet er grunnlaget (premissene over).
                Guid? valgt = null;
                if (!eldreVersjon)
                {
                    var sisteTil = historikk.Max(h => h.NfTil ?? DateOnly.MaxValue);
                    var sist = historikk.Where(h => (h.NfTil ?? DateOnly.MaxValue) == sisteTil).Select(h => h.Vid).Distinct().ToList();
                    if (sist.Count == 1 && historikk.First(h => h.Vid == sist[0]).Livsstatus == null) valgt = sist[0];
                }
                else
                {
                    var paaDato = historikk.Where(h => (h.NfFra is null || h.NfFra <= d) && (h.NfTil is null || h.NfTil >= d)).Select(h => h.Vid).Distinct().ToList();
                    if (paaDato.Count == 1) valgt = paaDato[0];
                }
                if (valgt is { } vv)
                {
                    var nv = await NavnAsync(vv);
                    var rad = historikk.First(h => h.Vid == vv);
                    if (rad.Godkjenning is not null && rad.Godkjenning != Strukturkanter.Godkjent)
                    {
                        merknader.Add($"Navnehistorikken (navnet «{lovdata[0]}» hos {nv.Navn}) er et forslag som ikke er vurdert ennå.");
                    }
                    if (forslagNavn.Count > 0 && !forslagNavn.Contains(nv.Navn, StringComparer.OrdinalIgnoreCase))
                    {
                        merknader.Add($"Ressortforslaget ({string.Join(", ", forslagNavn.Distinct())}) avviker fra Lovdata.");
                    }
                    return new StandardregelSvar(r.Term, r.Regelkode, r.Navn, StandardregelUtfall.Lost, StandardregelRute.LovdataUtgattNavn,
                        Kantnode.Virksomhet(vv), new KantnodeVisning("virksomhet", vv, nv.Navn, null), r.Kunnskapsstatus, "sekundaer", d, null, null,
                        $"«departementet» betyr {nv.Navn}: Lovdatas felt «Ansvarlig departement» (sekundær kilde) oppgir «{lovdata[0]}», som er brukt av "
                        + $"{identiteter.Count} departementer over tid; valgt etter dato ({(eldreVersjon ? $"hadde navnet {d:yyyy-MM-dd}" : "hadde navnet sist")}).",
                        premisser, merknader)
                    { ValgtEtterDato = true, ReferentNedlagt = nv.Livsstatus == "nedlagt" ? nv.GyldigTil : null };
                }
                return IkkeLost(r, d, $"Lovdata oppgir «{lovdata[0]}», og navnet er brukt av flere departementer over tid ({identiteter.Count}). Ingen er valgt.",
                    premisser, merknader, StandardregelUtfall.Flertydig);
            }
            return IkkeLost(r, d, historikk.Count > 0
                    ? $"Lovdata oppgir «{lovdata[0]}», og navnehistorikken fører bare til et nedlagt departement. Ingen gjettet fallback."
                    : $"Lovdata oppgir «{lovdata[0]}», men det navnet finnes ikke som et departement i katalogen i dag eller i navnehistorikken. Ingen gjettet fallback.",
                premisser, merknader);
        }
        var lv = await NavnAsync(id.Value);
        if (forslagNavn.Count > 0 && !forslagNavn.Contains(lv.Navn, StringComparer.OrdinalIgnoreCase))
        {
            merknader.Add($"Ressortforslaget ({string.Join(", ", forslagNavn.Distinct())}) avviker fra Lovdata.");
        }
        if (eldreVersjon) merknader.Add("Lovdatas felt sier hvem som har ansvaret i dag, ikke på versjonens dato.");
        return new StandardregelSvar(r.Term, r.Regelkode, r.Navn, StandardregelUtfall.Lost, StandardregelRute.Lovdata,
            Kantnode.Virksomhet(id.Value), new KantnodeVisning("virksomhet", id.Value, lv.Navn, null), r.Kunnskapsstatus, "sekundaer", d,
            null, null,
            $"«departementet» betyr {lv.Navn} etter Lovdatas felt «Ansvarlig departement» (sekundær kilde): "
            + (forslagNavn.Count > 0 ? "ressortforslaget for loven er ikke vurdert ennå."
                : rk.Eli is not null && rk.Eli.Contains("/lov/", StringComparison.Ordinal) ? "ressortvedtakene i korpuset gir ikke loven til noe departement på datoen."
                : "ressortvedtakene fordeler lover, ikke forskrifter og andre kilder."), premisser, merknader);
    }

    /// <summary>
    /// Målingen: for hver gjeldende primærrettskilde der <paramref name="term"/> står som eget ord (uten skille på store og små bokstaver),
    /// hva regelen gir. Rettskilder med en manuell binding regnes også med regelen alene — tallet sier hva regelen klarer.
    /// </summary>
    public async Task<StandardregelDekning> DekningAsync(string term, int eksempler = 15, CancellationToken ct = default)
    {
        var t = GeneriskNavneformTjeneste.NormaliserTerm(term);
        if (For(t) is null) throw new ArgumentException($"«{t}» har ingen standardregel. Reglene: {string.Join(", ", Alle.Select(x => x.Term))}.");
        var monster = $@"\m{System.Text.RegularExpressions.Regex.Escape(t)}\M";
        var ider = await db.Database.SqlQueryRaw<Guid>(
            """
            SELECT DISTINCT r."Id" AS "Value" FROM rettskilder r JOIN rettskilde_noder n ON n.rettskilde_id = r."Id"
            WHERE r.entitetsstatus = 'gjeldende' AND r.importrolle = 'primaer' AND n.entitetsstatus = 'gjeldende' AND n.tekst ~* {0}
            """, monster).ToListAsync(ct);
        int ressort = 0, lovdata = 0, utgatt = 0, fast = 0, ikke = 0, fler = 0, venter = 0;
        var grunner = new Dictionary<string, int>();
        var rader = new List<StandardregelDekningRad>();
        var titler = await db.Rettskilder.Where(r => ider.Contains(r.Id)).Select(r => new { r.Id, T = r.Kortnavn ?? r.Tittel }).ToDictionaryAsync(r => r.Id, r => r.T, ct);
        foreach (var id in ider)
        {
            var s = (await LosAsync(t, id, null, ct))!;
            if (s.Merknader.Any(m => m.StartsWith("Et ressortforslag venter", StringComparison.Ordinal))) venter++;
            switch (s.Utfall, s.Rute)
            {
                case (StandardregelUtfall.Lost, StandardregelRute.Ressortfordeling): ressort++; break;
                case (StandardregelUtfall.Lost, StandardregelRute.Lovdata): lovdata++; break;
                case (StandardregelUtfall.Lost, StandardregelRute.LovdataUtgattNavn): utgatt++; break;
                case (StandardregelUtfall.Lost, _): fast++; break;
                case (StandardregelUtfall.Flertydig, _): fler++; break;
                default: ikke++; break;
            }
            if (s.Utfall != StandardregelUtfall.Lost)
            {
                var g = s.Forklaring.StartsWith("Ingen vurdert ressortfordeling for rettskilden, og Lovdata oppgir ikke", StringComparison.Ordinal) ? "ingen_kilde"
                    : s.Forklaring.Contains("finnes ikke som et departement", StringComparison.Ordinal) ? "navnet_finnes_ikke_i_katalogen"
                    : s.Forklaring.Contains("bare til et nedlagt departement", StringComparison.Ordinal) ? "navnet_tilhorer_nedlagt_departement"
                    : s.Forklaring.Contains("brukt av flere departementer over tid", StringComparison.Ordinal) ? "navnet_brukt_av_flere_identiteter"
                    : s.Forklaring.Contains("flere departementer", StringComparison.Ordinal) ? "flere_departementer"
                    : s.Forklaring.StartsWith("Kilden definerer", StringComparison.Ordinal) ? "kilden_definerer_ordet"
                    : s.Forklaring.StartsWith("Kilden navngir en bestemt fylkeskommune", StringComparison.Ordinal) ? "kilden_navngir_fylkeskommune"
                    : s.Forklaring.StartsWith("Kilden navngir", StringComparison.Ordinal) ? "kilden_navngir_embete"
                    : s.Forklaring.Contains("virksomhetsdokument", StringComparison.Ordinal) ? "virksomhetsdokument"
                    : s.Forklaring.Contains("Svalbard", StringComparison.Ordinal) ? "svalbard_jan_mayen_longyearbyen" : "annet";
                grunner[g] = grunner.GetValueOrDefault(g) + 1;
            }
            if (rader.Count < eksempler || s.Utfall != StandardregelUtfall.Lost && rader.Count < eksempler * 2)
            {
                rader.Add(new StandardregelDekningRad(id, titler.GetValueOrDefault(id) ?? "(ukjent)", s.Utfall, s.Rute, s.ReferentVisning?.Navn, s.Forklaring));
            }
        }
        return new StandardregelDekning(t, ider.Count, ressort, lovdata, utgatt, fast, ikke, fler, venter, grunner, rader);
    }

    private static string GodkjenningTekst(string status) => status switch
    {
        Strukturkanter.Godkjent => "godkjent",
        Strukturkanter.FagligVurdert => "faglig vurdert",
        Strukturkanter.ManueltForeslatt => "manuelt foreslått",
        Strukturkanter.MaskineltForeslatt => "maskinelt foreslått",
        _ => status,
    };

    private static string Avkort(string s) => s.Length <= 80 ? s : s[..77] + "…";
}

using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace RegelIde.Data;

/// <summary>
/// Oppdagelsesmekanismen (docs/13-backlog.md §9) — ren tekstanalyse (regex), ALDRI KI/LLM (eksplisitt
/// instruks fra Johann, ikke bare en foretrukket løsning). Komplementær til
/// <see cref="VirksomhetKandidatSveipTjeneste"/>, som er en BEKREFTELSES-mekanisme (krever en allerede
/// kjent navneform-<see cref="BegrepEntitet"/>-rad og leter etter FLERE forekomster av DEN kjente
/// strengen). Denne klassen foreslår derimot HELT NYE kandidatnavn — mønstre, ikke kjente strenger —
/// til <see cref="NavnekandidatEntitet"/>-køen (se den klassens kommentar for hvorfor en egen tabell).
/// <para>
/// Én klasse dekker både selve sveipet og selve køen (motsatt av virksomhet-kandidat-parets to klasser)
/// — denne køen har ingen separat gjenbruker av bare "opprett/lister"-delen (VirksomhetKandidatTjeneste
/// brukes bl.a. direkte av godkjennings-flyten i TekstTaggTjeneste-sammenheng), så en splitt ga ikke
/// samme gevinst her.
/// </para>
/// <para>
/// <b>[Restrukturert, 2026-09-03 — Johanns eksplisitte instruks etter tre patch-PR-er (#188/#189) på
/// den gamle arkitekturen]</b> Den gamle arkitekturen hadde TRE separate mønstre (suffiksmønster +
/// flerords-mønster + faste-gruppe-mønster), der suffiksmønsteret var en hånd-kuratert, stadig voksende
/// ordliste (<c>Suffikser</c>) som produserte gjentatte runder med falske positiver/negativer
/// ("regelverket" slapp gjennom, "beliggenheten"/"byggverket" ble nye falske positiver fra et suffiks
/// nettopp lagt til, "Nasjonalarkivet"/"merkenemnd" ble oversett til et nytt suffiks ble lagt til) — et
/// reelt whack-a-mole-mønster. Johanns instruks, verbatim: «Jeg vil at du tar alle ting som starter med
/// stor bokstav, unntatt som første ord, samler de opp og sjekker mot SSR og SNL. hvis treff i en tab
/// og hvis hva som ble avvist i en annen tab» — og videre, presisert: «kommer i tillegg til faste
/// mønstre/roller. men dropp suffiks, men behold flerords logikken, vi må sende over hele navnet.»
/// Konkret betyr dette:
/// <list type="number">
/// <item><see cref="FasteGruppeMønster"/>/<see cref="FasteRollesubstantiv"/> — UENDRET. Lukket,
/// hånd-kuratert liste (Kongen, Stortinget, bøyningsformer av kommune/fylkeskommune/departement/
/// statsforvalter) → ALLTID <c>"gruppe"</c>, aldri sendt til SNL/SSR.</item>
/// <item>Flerords-mønsteret (<see cref="InstitusjonsordMønster"/>/<see cref="FinnEgennavnForanInstitusjonsord"/>/
/// <see cref="ErFlerordsKontekstTillatt"/>) — UENDRET utløser-/fangelogikk (fanger allerede HELE navnet,
/// f.eks. "Statens vegvesen", "Møre og Romsdal fylkeskommune"). Det som ER nytt: <c>"virksomhet"</c>-
/// treffet herfra går nå gjennom SAMME samle-så-klassifiser-pipeline (se punkt 4-5 under) som resten av
/// <c>"virksomhet"</c>-treff, i stedet for å klassifiseres ETT ETT per posisjon slik det gamle
/// <c>SveipAsync</c> gjorde.</item>
/// <item><b>Suffiksmønsteret ER SLETTET</b> — <c>SuffiksMønster</c>, <c>Suffikser</c>,
/// <c>VerketDenyliste</c>, <c>ErSuffiksAvledetGruppe</c> finnes ikke lenger noe sted i denne klassen.
/// En STOR forbokstav midt i en setning (uansett suffiks) blir i stedet fanget av det brede
/// "stor bokstav"-mønsteret under (punkt 4) og strukturelt validert mot SNL/SSR i stedet for en
/// hånd-vedlikeholdt, evig ufullstendig ordliste — samme strukturelle løsning erstatter behovet for
/// <c>VerketDenyliste</c> også: "regelverket"/"lovverket" m.fl. (LITEN forbokstav) produserer nå INGEN
/// kandidat i det hele tatt (verken suffiksmønsteret som fanget dem, eller det brede mønsteret, som
/// KUN trigges på stor forbokstav) — strukturelt umulig å reprodusere, ikke lenger avhengig av en
/// denyliste å holde oppdatert.</item>
/// <item>Det tidligere separate, sjeldent-kjørte <see cref="SveipStorBokstavAsync"/>-endepunktet
/// (docs/31, opprinnelig scopet forsiktig til et lite delsett av korpuset — se historisk merknad ved
/// <see cref="SveipAsync"/>) er nå SLÅTT SAMMEN inn i <see cref="SveipAsync"/>, som primær-, standard-
/// og eneste sveipemetode. Ett sveip, én metode, som dekker faste mønstre/roller + flerords-mønsteret +
/// det brede "stor bokstav"-mønsteret sammen. docs/31 §6s opprinnelige forsiktighet (kjør først mot et
/// avgrenset delsett, siden ingen av de eksterne API-ene har dokumentert ratelimit) er ERSTATTET, ikke
/// fjernet stille: kostnaden er nå håndtert strukturelt via samle-så-klassifiser (punkt 5 under) —
/// ANTALL unike eksterne oppslag per sveip er nå <c>antall unike navn</c>, ikke <c>antall forekomster</c>.</item>
/// <item><b>Samle-så-klassifiser, ikke klassifiser-per-posisjon</b> — den egentlige arkitekturendringen.
/// <see cref="SveipAsync"/> er nå strukturert i tre faser: (a) en REN, rask fase uten nettverkskall som
/// skanner alle sveipbare noder og samler ALLE rå kandidatforekomster (både faste-gruppe-, flerords- og
/// stor-bokstav-mønster-treff), og anvender den EKSISTERENDE dedup-/idempotens-logikken (posisjonsbasert
/// per <c>(RettskildeId, NodeEid, StartOffset)</c>, termbasert for <c>"gruppe"</c>, allerede-dekket-av-
/// Begrep-filtrering) FØR noe sendes til klassifisering; (b) en fase som grupperer alt som trenger
/// klassifisering (<c>"virksomhet"</c>-treff, ALDRI <c>"gruppe"</c>) på NORMALISERT (case-insensitiv)
/// tekst og kaller <see cref="EksternNavneoppslagTjeneste"/> NØYAKTIG ÉN gang per unikt navn i DENNE
/// kjøringen (et internt <c>Dictionary&lt;string, bool&gt;</c> — i tillegg til den eksisterende
/// databasecachen, som forhindrer duplikate HTTP-kall på TVERS av kjøringer, forhindrer dette duplikate
/// CACHE-oppslag INNENFOR samme kjøring for et navn nevnt mange ganger); (c) en fase som materialiserer
/// én <see cref="NavnekandidatEntitet"/>-rad per samlet forekomst, med status avgjort av navnets
/// klassifiseringsresultat fra fase (b). Se selve <see cref="SveipAsync"/>s metodekommentar for detaljene.</item>
/// <item><b>To-utfalls klassifisering, ikke tre</b> — en reell, bevisst endring i selve
/// klassifiseringen (<see cref="KlassifiserAsync"/>, tidligere <c>BeholdSomKandidatAsync</c>). Den
/// gamle kjeden hadde en "ingen gjettet fallback"-standard der et navn UKJENT i BÅDE SNL og SSR ble
/// BEHOLDT som en lav-tillit <c>"Venter"</c>-kandidat — Johanns instruks beskriver eksplisitt KUN to
/// utfall («hvis treff i en tab og hvis hva som ble avvist i en annen tab»), ikke tre. SNL-bekreftet
/// institusjon ELLER SSR-bekreftet stedsnavn MED institusjonsord rett etter → <c>"Venter"</c> (en ekte
/// kandidat, klar for saksbehandler-vurdering, akkurat som før). ALT ANNET — SSR-bekreftet stedsnavn
/// UTEN institusjonsord rett etter, ELLER ukjent i begge kildene → <c>"Avvist"</c> DIREKTE ved
/// opprettelse. Avgjørende: raden opprettes FORTSATT (synlig, revisjonsbar, filtrerbar i UI-et via
/// eksisterende status-filter) — den forkastes ikke stille lenger slik den gamle SSR-uten-institusjonsord-
/// grenen gjorde (som ikke opprettet noen rad i det hele tatt).</item>
/// </list>
/// </para>
/// <para>
/// <b>[Ny, recall-runden, 2026-09-09, issue #150 del 2] Et FJERDE mønster: bindestrek-forkortelse +
/// institusjonsord i bestemt entall</b> — <see cref="ForkortelseBindestrekMønster"/>, "EOS-utvalget",
/// "PNR-enheten", "HK-direktoratets". Johann rapporterte at han «hadde også forventet vesentlig flere
/// forslag, f.eks EOS-utvalget, PNR-enheten etc.», og hullet var strukturelt: ingen av de tre mønstrene
/// over kan treffe denne formen (forkortelsen er utelukket fra det brede mønsteret, institusjonsordet står
/// i bestemt form og er sammensmeltet over en bindestrek — hele resonnementet, og korpusmålingen bak
/// avgrensningen, står ved selve regexen). Dette er IKKE en gjeninnføring av suffiksmønsteret: mønsteret
/// får sitt vokabular fra den ALLEREDE eksisterende <see cref="Institusjonsord"/>-listen (ingen ny
/// ordliste), presisjonsvernet er GRAMMATISK (bestemt entall — et navn er bestemt, en typebetegnelse
/// opptrer ubestemt/i flertall), og de falske positivene mønsteret gir får ingen denyliste, de går til
/// SNL/SSR-klassifisering og et menneske, slik docs/31 §9 nå krever.
/// </para>
/// <para>
/// <b>[Ny, kodegjennomgang 2026-08-30] Normalisering før lagring — KUN <c>"gruppe"</c>:</b> for
/// <c>"gruppe"</c>-treff er selve store/små bokstaver-formen IKKE del av identiteten (en gruppe er per
/// definisjon ikke et egennavn — "statsforvalteren" og "Statsforvalteren" er samme gruppe, kun ulik
/// forbokstav fordi den ene tilfeldigvis sto ved en setningsstart). Bekreftet i live data: 68
/// forekomster av "statsforvalteren" og 45 av "Statsforvalteren" ga tidligere separate kandidater, ren
/// posisjonell idempotens fanget aldri opp at det var samme term. Løsning: <see cref="SveipAsync"/>
/// folder <c>"gruppe"</c>-treffets tekst til små bokstaver (<see cref="string.ToLowerInvariant"/>) FØR
/// den brukes som dedup-nøkkel og FØR den lagres som <see cref="NavnekandidatEntitet.ForeslattTekst"/>.
/// <c>"virksomhet"</c>-treff (inkl. flerords- og stor-bokstav-mønsteret) er IKKE del av denne
/// normaliseringen — der ER store/små bokstaver et reelt signal (et egennavn skal beholde sin faktiske
/// stavemåte), så disse beholder rå tekst uendret.
/// </para>
/// <para>
/// <b>[Ny, kodegjennomgang 2026-08-30] Term-basert dedup, i tillegg til posisjonell (KUN <c>"gruppe"</c>):</b>
/// idempotens var tidligere REN posisjon (<c>RettskildeId</c>, <c>NodeEid</c>, <c>StartOffset</c>) — to
/// ulike posisjoner med (etter normalisering) SAMME tekst i SAMME rettskilde ga tidligere to separate
/// <see cref="NavnekandidatEntitet"/>-rader (nettopp "statsforvalteren"/"Statsforvalteren"-caset over).
/// Dette er en reell arkitekturendring, ikke bare en bugfiks: <see cref="SveipAsync"/> sjekker nå, FØR
/// <see cref="OpprettEllerFinnAsync"/> kalles, om det ALLEREDE finnes en <c>"gruppe"</c>-kandidatrad
/// (uansett status — Venter/Godkjent/Avvist — og uansett tekstposisjon) med samme normaliserte tekst
/// for samme <c>RettskildeId</c> — samme prinsipp som den eksisterende "alleredeDekket mot godkjent
/// Begrep"-filtreringen under, nå utvidet til Å OGSÅ dekke ikke-godkjente kandidater. Uten dette ville
/// normaliseringen over kun forhindret NYE duplikater fra ETT sveip (samme treff, samme kjøring), ikke
/// duplikater på TVERS av sveip/posisjoner — som var selve det bekreftede problemet. Kun <c>"gruppe"</c>,
/// av samme grunn som normaliseringen over er scopet dit (<c>"virksomhet"</c> har ingen normalisert
/// term å slå opp mot for BEGREP-dekning — case er signal, ikke støy — der gjelder fortsatt ren
/// posisjonell idempotens for selve RADENE, selv om selve KLASSIFISERINGEN nå er termbasert-memoisert
/// innenfor ett sveip, se punkt 5 over).
/// </para>
/// <para>
/// <b>Kjøres KUN mot allerede importerte rettskilde-noder</b> — samme datakilde som
/// <see cref="VirksomhetKandidatSveipTjeneste"/> (<c>Entitetsstatus == "gjeldende" &amp;&amp; !Opphevet</c>),
/// IKKE en ny, live skraping av Lovdata. Dekningen er derfor begrenset til det som faktisk ER importert
/// — en reell begrensning, ikke noe denne klassen later som er komplett.
/// </para>
/// <para>
/// <b>[Rettet, kodegjennomgang 2026-08-30]</b> Sveipet er scopet til KUN delt/nasjonal, gjeldende
/// rettskilde (<c>Rettskilde.VirksomhetId == null &amp;&amp; Entitetsstatus == "gjeldende"</c>) — en
/// tidligere versjon søkte uskjermet gjennom ALLE virksomheters rettskilder (inkl. private/lokale) og
/// eksponerte tekstutdrag derfra til enhver bruker, samme klasse kryssvirksomhet-lekkasje som allerede
/// ble funnet og fikset én gang i <see cref="VirksomhetKandidatSveipTjeneste"/> (Agder/Bergen,
/// 2026-08-22). Dette er ikke en per-virksomhet-scoping (ingen <c>virksomhetId</c>-parameter finnes her,
/// med vilje — «oppdag nye navn i lovkorpuset» er et generelt, ikke brukerspesifikt søk), men en
/// synlighetsgrense: kun det som uansett er delt/nasjonalt innhold sveipes. <paramref name="rettskildeId"/>
/// i <see cref="SveipAsync"/> er en valgfri innsnevring til ÉN slik delt rettskilde — å oppgi en
/// virksomhets private rettskilde der kaster nå en tydelig feil i stedet for å sveipe den.
/// </para>
/// <para>
/// <b>Filtrering av allerede DEKKEDE treff</b> (docs/13-backlog.md §9): et treff som samsvarer
/// case-insensitivt med <see cref="BegrepEntitet.Term"/> til en eksisterende, gjeldende
/// <see cref="BegrepEntitet"/>-rad skal IKKE gi en ny kandidat — poenget er å oppdage NYE navn, ikke
/// duplisere det <see cref="VirksomhetKandidatSveipTjeneste"/> allerede finner/kan finne. Scopet ulikt
/// per kategori, siden identiteten er ulik (docs/20 §2.3 vs. §2.4): et <c>"virksomhet"</c>-treff sjekkes
/// mot ALLE eksisterende virksomhet-navneformer (globalt delt, uansett rettskilde) — uansett hvilket av
/// de to mønstrene (flerords eller stor-bokstav) som fant det — et <c>"gruppe"</c>-treff sjekkes kun mot
/// gruppebegrep for NØYAKTIG DENNE rettskilden (gruppebegrepets identitet er <c>(Term, LovkildeId)</c>
/// sammen, samme gruppenavn i en annen lov er en annen rad og dekker ikke dette treffet).
/// </para>
/// </summary>
public sealed class NavnekandidatOppdagelseTjeneste(
    RegelIdeDbContext db, VirksomhetsbegrepTjeneste virksomhetsbegrep,
    TekstTaggTjeneste tekstTaggTjeneste, VirksomhetOppslagTjeneste virksomhetOppslag,
    EksternNavneoppslagTjeneste eksternOppslag,
    // [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283] De to nye mekanismene
    // (gruppe-av-gruppe, rolle/relasjon-tillegget) gjenbruker tjenestelaget — ingen duplisert
    // opprett-/valideringslogikk, se KoblTilMyndighetstildelingAsync/KoblTilRelasjonAsync/
    // KoblTilGruppeAvGruppeAsync under.
    // [ENDRET, issue #311] Var tre tjenester (myndighetstildeling, gruppemedlemskap, virksomhetsrelasjon) —
    // nå ÉN skrivevei for alle strukturkanter.
    StrukturkantTjeneste strukturkanter)
{
    /// <summary>
    /// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC2] Diskriminatorverdien for
    /// den NYE manuelle inngangsdøren («Behandle som organ/gruppe →» i `TagTekst`/`RettskildeDetalj`) —
    /// samme nullbare diskriminator-mønster som <see cref="StorBokstavOppdagelsesKilde"/>, ingen ny
    /// tabell/felt. Satt av <c>POST /api/navnekandidater/manuell</c>, ALDRI av et sveip.
    /// </summary>
    public const string ManuellOppdagelsesKilde = "manuell";

    /// <summary>
    /// [Ny, issue #285 AC4, KI-oppdagelse-runden] Diskriminatorverdien for kandidater opprettet av
    /// <see cref="VirksomhetOgGruppeKiOppdagelseTjeneste"/> — en KI som leser rettskildeteksten FRITT
    /// (strukturert JSON-svar fra <see cref="IKiAgentKlient"/>) og selv resonnerer seg fram til
    /// virksomhet-/gruppe-kandidater, TIL FORSKJELL FRA det deterministiske regex-sveipet
    /// (<see cref="SveipAsync"/>, <see cref="StorBokstavOppdagelsesKilde"/> m.fl.) — samme nullbare
    /// diskriminator-mønster, ingen ny tabell/felt. Kandidaten lander UENDRET i samme kø, med samme
    /// <c>Status = "Venter"</c>-startpunkt og samme godkjenn/avvis-flyt som ethvert annet treff — et
    /// menneske MÅ fortsatt bekrefte den (issue #285 sin eksplisitte «ingenting publiseres uten et
    /// menneske i loopen»). Satt av <see cref="VirksomhetOgGruppeKiOppdagelseTjeneste.KjorOppdagelseAsync"/>,
    /// ALDRI av et sveip.
    /// </summary>
    public const string KiFriSveipOppdagelsesKilde = "ki-fri-sveip";

    /// <summary>Diskriminatorverdien skrevet til <see cref="NavnekandidatEntitet.OppdagelsesKilde"/> for
    /// alle kandidater produsert av det brede "stor bokstav"-mønsteret (<see cref="FinnStorBokstavKandidaterITekst"/>,
    /// docs/31) — se den entitetsfeltets kommentar. <c>null</c> for kandidater fra de eldre, presise
    /// mønstrene (faste gruppe-/rollesubstantiv, flerords-institusjonsord — og, fra recall-runden
    /// 2026-09-09, <see cref="ForkortelseBindestrekMønster"/>, som er presist på samme måte og derfor
    /// bevisst ikke fikk en egen diskriminatorverdi, se <see cref="FinnKandidaterITekst"/>). Public (ikke internal): brukt
    /// av RegelIde.Api ved berikelse-oppslag på lesetidspunktet (se NavnekandidatDto/Program.cs).
    /// <para>
    /// [Restrukturert, 2026-09-03] Feltet levde tidligere ved siden av et eget <see cref="SveipStorBokstavAsync"/>-
    /// endepunkt — det endepunktet finnes ikke lenger (slått sammen inn i <see cref="SveipAsync"/>, se
    /// klassekommentaren), men selve diskriminatorverdien er fortsatt meningsfull og uendret: den skiller
    /// FORTSATT "hvilket mønster oppdaget denne raden" for UI-visning, uavhengig av at begge mønstrene nå
    /// kjøres av samme metode/kall.
    /// </para></summary>
    public const string StorBokstavOppdagelsesKilde = "stor-bokstav-snl-ssr";

    /// <summary>Faste juridisk-aktør-substantiv UTEN suffiks (docs/13-backlog.md §9) — ALLTID
    /// <c>"gruppe"</c>-kandidater, uansett store/små bokstaver. Lengst-først i alternasjonen, slik at
    /// "Kongen i statsråd" foretrekkes framfor et delvis treff på bare "Kongen".
    /// <para>
    /// <b>[Ny, kodegjennomgang 2026-08-30]</b> "statsforvalter"/"kommune"/"fylkeskommune"/"departement"
    /// er utvidet fra KUN bestemt entall (den opprinnelige, eneste dekkede formen) til ALLE fire
    /// bøyningsformer via <see cref="Bøyningsformer"/> — ubestemt entall, bestemt entall, ubestemt
    /// flertall, bestemt flertall. Bekreftet i live data: "kommuneloven" har 71 forekomster av
    /// "kommuner" og 71 av "fylkeskommuner" (ubestemt flertall) som IKKE ble fanget i det hele tatt før
    /// denne utvidelsen. Bevisst en LUKKET liste over kjente stammer + et lite, begrenset sett
    /// bøyningsendelser — IKKE en generell lemmatizer/språkmodell (eksplisitt forbudt, ren regex).
    /// </para>
    /// <para>
    /// [Restrukturert, 2026-09-03] Denne listen/mønsteret er UENDRET av dagens restrukturering (se
    /// klassekommentaren) — den er allerede en lukket, hånd-kuratert liste per design, ALDRI sendt til
    /// SNL/SSR, og var derfor aldri en del av «whack-a-mole»-problemet suffiksmønsteret ble slettet for.
    /// </para></summary>
    private static readonly string[] FasteRollesubstantiv =
    [
        "Kongen i statsråd", "Kongen", "Stortinget", "Regjeringen",
        .. Bøyningsformer("statsforvalter", "en", "e", "ne"), // statsforvalter/-en/-e/-ne
        .. Bøyningsformer("kommune", "n", "r", "ne"), // kommune/-n/-r/-ne
        .. Bøyningsformer("fylkeskommune", "n", "r", "ne"), // fylkeskommune/-n/-r/-ne
        .. Bøyningsformer("departement", "et", "er", "ene"), // departement/-et/-er/-ene
    ];

    /// <summary>Bygger de fire bøyningsformene (ubestemt entall = stammen selv, + de tre oppgitte
    /// endelsene i rekkefølgen bestemt entall/ubestemt flertall/bestemt flertall) av én kjent stamme —
    /// se <see cref="FasteRollesubstantiv"/>s kommentar for hvorfor dette er en lukket liste, ikke en
    /// generell bøyningsregel.</summary>
    private static string[] Bøyningsformer(string stamme, string bestemtEntallEndelse, string ubestemtFlertallEndelse, string bestemtFlertallEndelse) =>
        [stamme, stamme + bestemtEntallEndelse, stamme + ubestemtFlertallEndelse, stamme + bestemtFlertallEndelse];

    private static readonly Regex FasteGruppeMønster = new(
        @"\b(?:" + string.Join('|', FasteRollesubstantiv.OrderByDescending(s => s.Length).Select(Regex.Escape)) + @")\b",
        RegexOptions.IgnoreCase);

    /// <summary>
    /// Kjente institusjonsord i UBESTEMT FORM (docs/13-backlog.md §9, Johanns liste — ikke uttømmende)
    /// brukt av flerords-mønsteret (<see cref="FinnEgennavnForanInstitusjonsord"/>) — MÅ stå som eget,
    /// mellomromsdelt ord etter et egennavn (til forskjell fra det tidligere, nå slettede suffiksmønsteret,
    /// som var smeltet sammen med stammen — se klassekommentaren). "vegvesen" lagt til utover Johanns
    /// opprinnelige liste — "Statens vegvesen" skrives (til forskjell fra f.eks. "tilsyn"-institusjoner,
    /// som alltid er ETT sammensatt ord som "Datatilsynet") faktisk som to ord i virkelig bruk, og ordet
    /// har lav tvetydighetsrisiko alene (nesten utelukkende brukt om denne ene, spesifikke etaten).
    /// <para>
    /// <b>[Ny, kodegjennomgang 2026-08-30] Skole-relaterte ord</b> — bekreftet i live data (korpusomfattende
    /// sveip + direkte tekstsøk mot den kjørende dev-databasen, se PR-beskrivelsen) at korpuset inneholder
    /// MANGE navngitte fagskoler av nettopp formen "[Egennavn] fagskole" i selve rettskilde-TEKSTEN, ikke
    /// bare i titler — f.eks. "Nortrain fagskole", "Nordland fagskole", "Noroff fagskole", "TISIP fagskole".
    /// Lagt til: "fagskole", "høyskole", "høgskole", "høgskule" (BEGGE bokmål/nynorsk-stavemåter forekommer
    /// i ekte navn, f.eks. "Høgskulen på Vestlandet" — "høgskule" er derfor tatt med selv om den ikke sto i
    /// Johanns opprinnelige liste), "universitet", "barnehage".
    /// </para>
    /// <para>
    /// <b>Bevisst UTELATT: "skole" alene</b> (uten fag-/høy-/høg-prefiks). Et korpusomfattende testsveip
    /// med "skole" i lista ga et FLOM av falske positiver av formen "[Adjektiv/Stedsnavn] skole" der
    /// "skole" er en helt generisk fellesbetegnelse, ikke del av et spesifikt egennavn — f.eks. "Denne
    /// skole", "Norsk skole", "Samisk videregående skole". "skole" inngår produktivt i sammensetninger med
    /// ETHVERT stedsnavn/skoletype-adjektiv ("kunstskole", "sykepleierskole", "sommerskole", osv.), til
    /// forskjell fra "fagskole"/"høyskole"/"barnehage"/"universitet", som er LUKKEDE, spesifikke
    /// institusjonstyper. Løsning: utelatt helt, presisjon foran recall — de sammensatte institusjonsordene
    /// ("fagskole" m.fl.) dekker likevel det STORE flertallet av de bekreftede, navngitte skolene i korpuset.
    /// </para>
    /// <para>
    /// [Ny, issue #150 del 1] "utvalg"/"enhet" lagt til — Johann forventet vesentlig flere forslag i
    /// navnekandidat-køen enn den gamle arkitekturen ga, bl.a. eksemplifisert med "EOS-utvalget"/
    /// "PNR-enheten". Fanger et flerords egennavn+institusjonsord-par av nøyaktig samme form som "Statens
    /// vegvesen"/"Møre og Romsdal fylkeskommune", f.eks. et tenkt "Klageutvalget for X" ELLER "[Egennavn]
    /// utvalg"/"[Egennavn] enhet" der institusjonsordet står som eget, mellomromsdelt ord. Fanger IKKE
    /// bindestrek-forkortelsen "EOS-utvalget"/"PNR-enheten" selv (issue #150 del 2, ikke bygget her).
    /// </para>
    /// <para>
    /// [ENDRET, recall-runden, 2026-09-09] Setningen rett over gjelder fortsatt for DENNE listen og
    /// flerords-mønsteret, men "issue #150 del 2, ikke bygget her" er ikke lenger sant for KLASSEN:
    /// bindestrek-formen dekkes nå av <see cref="ForkortelseBindestrekMønster"/>, som gjenbruker
    /// NØYAKTIG denne listen som sitt vokabular (ingen ny ordliste — se den regexens kommentar).
    /// Verifisert samtidig, mot den kjørende dev-basen 2026-09-09, at issue #150 DEL 1 alt var landet
    /// (rapporten i issuet er skrevet mot koden FØR 2026-09-03 og lister både "utvalg"/"enhet" og et
    /// <c>Suffikser</c>-felt som ikke finnes lenger): "utvalg", "enhet" og "arkiv" står i listen over.
    /// </para>
    /// <para>
    /// [Ny, 2026-09-03] "arkiv" lagt til — samme klasse hull som "utvalg"/"enhet" over, bekreftet ved at
    /// "Nasjonalarkivet" (LOV-2025-06-20-96 § 4) manglet fra oppdagelsen. Under den GAMLE arkitekturen ble
    /// dette løst ved å legge "arkivet" til det (nå slettede) suffiksmønsteret — under DENNE arkitekturen
    /// fanges "Nasjonalarkivet" i stedet strukturelt av det brede "stor bokstav"-mønsteret (se
    /// <see cref="FinnStorBokstavKandidaterITekst"/>), og "arkiv" legges her KUN for å dekke det
    /// FLERORDS-formede tilfellet ("[Egennavn] arkiv" som to ord), samme begrunnelse som "utvalg"/"enhet".
    /// </para>
    /// </summary>
    private static readonly string[] Institusjonsord =
    [
        "fylkeskommune", "kommune", "direktorat", "tilsyn", "departement", "fylkesmannsembete", "vegvesen",
        "fagskole", "høyskole", "høgskole", "høgskule", "universitet", "barnehage", "utvalg", "enhet", "arkiv",
    ];

    private static readonly Regex InstitusjonsordMønster = new(
        @"\b(?:" + string.Join('|', Institusjonsord.OrderByDescending(s => s.Length).Select(Regex.Escape)) + @")\b");

    /// <summary>
    /// [Ny, recall-runden, 2026-09-09, issue #150 del 2] Endelsene for BESTEMT ENTALL av et
    /// <see cref="Institusjonsord"/>, brukt KUN av <see cref="ForkortelseBindestrekMønster"/>. En
    /// grammatisk, LUKKET endelsesmengde (norsk bestemt entall: nøytrum <c>-et</c>, maskulinum/femininum
    /// <c>-en</c>, femininum <c>-a</c>, og <c>-n</c>/<c>-t</c> for de stammene som alt ender på <c>-e</c>,
    /// f.eks. "kommune" → "kommunen", "fylkesmannsembete" → "fylkesmannsembetet") — IKKE en ordliste, og
    /// derfor ikke samme whack-a-mole-problem som det slettede suffiksmønsteret (se klassekommentaren):
    /// den vokser ikke med nye institusjoner, bare med norsk grammatikk, som ikke endrer seg.
    /// <para>
    /// Mengden er BEVISST over-generøs per stamme (den bryr seg ikke om kjønnet til den enkelte stammen,
    /// så den beskriver også former som "utvalgen"/"tilsynt" som ikke finnes i norsk). Vurdert og forkastet:
    /// å oppgi riktig endelse per stamme, slik <see cref="Bøyningsformer"/> gjør for
    /// <see cref="FasteRollesubstantiv"/>. Over-generering koster INGENTING her — en form som ikke finnes i
    /// norsk står heller ikke i lovteksten, så den kan ikke produsere et falskt positiv — mens per-stamme-
    /// tabellen ville vært én ny ting å holde korrekt hver gang <see cref="Institusjonsord"/> utvides.
    /// </para>
    /// <para>
    /// <b>UBESTEMT form og FLERTALL er bevisst utelatt</b> — det er hele presisjonsvernet i dette mønsteret,
    /// se <see cref="ForkortelseBindestrekMønster"/>.
    /// </para></summary>
    private static readonly string[] BestemtEntallEndelser = ["et", "en", "a", "n", "t"];

    /// <summary>
    /// [Ny, recall-runden, 2026-09-09, issue #150 del 2] Det FJERDE mønsteret: FORKORTELSE I STORE
    /// BOKSTAVER + bindestrek + et <see cref="Institusjonsord"/> i BESTEMT ENTALL — "EOS-utvalget",
    /// "PNR-enheten", "HK-direktoratet". Johann, verbatim (issue #150): «jeg hadde også forventet
    /// vesentlig flere forslag, f.eks EOS-utvalget, PNR-enheten etc.»
    /// <para>
    /// <b>Hvorfor ingen av de tre andre mønstrene fanget dette</b> (bekreftet ved lesing, og ved at
    /// dev-basen 2026-09-09 hadde <c>0</c> navnekandidatrader med bindestrek i <c>ForeslattTekst</c>):
    /// <see cref="StorBokstavOrdMønster"/> er <c>\b\p{Lu}\p{Ll}+\b</c> og treffer verken "EOS" (ingen
    /// små bokstaver — bevisst, se den regexens kommentar om "NKR"/"SFO") eller "utvalget" (liten
    /// forbokstav). <see cref="InstitusjonsordMønster"/> krever institusjonsordet i UBESTEMT form som
    /// eget ord, så "utvalget"/"enheten" treffer ikke i det hele tatt; og selv der den UBESTEMTE formen
    /// står etter en bindestrek ("KBO-enhet" — <c>\benhet\b</c> treffer, siden bindestreken er en
    /// ordgrense), stopper <see cref="FinnEgennavnForanInstitusjonsord"/> umiddelbart på bindestreken
    /// (den er ikke en bokstav) og returnerer <c>null</c>. Hullet var altså strukturelt, ikke et
    /// randtilfelle.
    /// </para>
    /// <para>
    /// <b>Presisjonsvernet er BESTEMT ENTALL, ikke en ordliste.</b> Et navn er i seg selv bestemt —
    /// organet HETER "EOS-utvalget" — mens den ubestemte formen og flertall betegner en TYPE, ikke ett
    /// organ. Målt over hele det importerte, delte, gjeldende korpuset (916 683 noder, direkte
    /// SQL-uttrekk mot dev-basen 2026-09-09):
    /// <list type="bullet">
    /// <item>Uten noe institusjonsord-krav i det hele tatt (<c>FORKORTELSE-[småbokstavord]</c>) er de
    /// hyppigste treffene "EØS-avtalen" (2258), "EØS-stat" (1000), "CE-merkingen" (197), "ID-kort" (119)
    /// — nesten utelukkende avtaler, merkeordninger, koder og dokumenttyper. Forkastet: helt uten
    /// institusjonsord-kravet er mønsteret ubrukelig.</item>
    /// <item>Med institusjonsord-kravet, men UANSETT bøyning (<c>FORKORTELSE-institusjonsord[a-zæøå]*</c>):
    /// 31 ulike former / ca. 176 forekomster, hvorav 3 ekte organer. Mest av alt måleenheter og generiske
    /// typebetegnelser — "SI-enheter" (Système international!), "ICUMSA-enheter", "KBO-enheter" (46, en
    /// TYPE medlem i Kraftforsyningens beredskapsorganisasjon, ikke ett organ), "AFIS-enhet",
    /// "MLC-tilsyn"/"HMS-tilsyn" (en tilsyns-HANDLING, ikke et tilsynsorgan) — pluss det rene
    /// regex-uhellet "EU-utvalgte" (adjektiv, fanget fordi "utvalg" er et prefiks av "utvalgte").
    /// Forkastet: ca. 10 % presisjon.</item>
    /// <item>Med bestemt entall (+ genitiv), altså mønsteret slik det står her: <b>10 ulike former / 73
    /// forekomster</b>, hvorav <b>4 former / 48 forekomster er ekte, navngitte organer</b> —
    /// "EOS-utvalget" (32), "EOS-utvalgets" (3), "PNR-enheten" (12), "HK-direktoratets" (1, altså
    /// Direktoratet for høyere utdanning og kompetanse, som IKKE var etterspurt og som ingen andre
    /// mønstre fanget). De 6 gjenværende formene / 25 forekomstene er falske positiver: "SI-enheten" (8,
    /// måleenhet), "STM-enheten" (7, «Specific Transmission Module», teknisk utstyr på tog),
    /// "KBO-enheten"/"KBO-enhetens" (8), "MLC-tilsynet" (1), "HMS-tilsynet" (1).</item>
    /// </list>
    /// Valgt linje: 66 % presisjon per forekomst, 40 % per unike form, og BEGGE navnene Johann etterspurte
    /// fanges. Konsistent med «presisjon foran uttømmende recall» ellers i klassen (jf. hvorfor "skole"
    /// alene er utelatt fra <see cref="Institusjonsord"/>).
    /// </para>
    /// <para>
    /// <b>De 6 falske positivene får IKKE en denyliste.</b> Det ville vært nøyaktig
    /// <c>VerketDenyliste</c>-mekanismen restruktureringen 2026-09-03 slettet. De blir kandidater, klassifiseres
    /// mot SNL/SSR som alt annet, og et menneske avgjør — som docs/31 §9 nå krever (ingen automatisk
    /// avvisning finnes).
    /// </para>
    /// <para>
    /// <b>GENITIV er tatt med</b> (<c>s?</c> til slutt) — "EOS-utvalgets", "HK-direktoratets". Konsistent
    /// med at <see cref="StorBokstavOrdMønster"/> alt fanger genitiver ("Energiklagenemndas", docs/31 §9),
    /// og nødvendig: "HK-direktoratets" er den ENESTE formen HK-dir opptrer i i korpuset, så uten genitiv
    /// forsvinner det ene ekte funnet vi ikke visste om. Kostnaden er én falsk positiv ("KBO-enhetens").
    /// Veiviseren retter en genitiv til grunnformen, og <see cref="ReankreTilNyTekstAsync"/>
    /// flytter posisjonene med.
    /// </para>
    /// <para>
    /// <b><see cref="ErSetningsstart"/> anvendes BEVISST IKKE på dette mønsteret</b> — se
    /// <see cref="FinnKandidaterITekst"/> der mønsteret kjøres, for begrunnelsen og målingen.
    /// </para>
    /// <para>
    /// Vurdert og forkastet, for å presse presisjonen høyere: «foreslå bare når forkortelsen ALDRI opptrer
    /// med ubestemt/flertallsform i korpuset» (et navn er unikt, en typebetegnelse opptrer i flertall).
    /// Den regelen ville tatt "KBO"/"SI"/"AFIS" — men også drept "PNR-enheten", som står ved siden av
    /// "PNR-enheter" (3) og "PNR-enhet" (1) i samme korpus, altså ett av Johanns to navngitte eksempler.
    /// Den ville dessuten krevd korpus-global tilstand inne i en ren, per-tekst funksjon.
    /// </para>
    /// <para>
    /// Forkortelsen er 2–8 store bokstaver. Nedre grense 2: én bokstav + bindestrek er en leddmarkør
    /// ("a-utvalget"), ikke en forkortelse. Øvre grense 8 er romslig satt over den lengste formen som
    /// finnes i korpuset ("ICUMSA", 6) — den er der bare for at et helt ALL-CAPS-satt ord i en overskrift
    /// ikke skal kunne bli en forkortelse. Ingen sifre (ingen "G20-utvalget"-form finnes i korpuset).
    /// </para></summary>
    private static readonly Regex ForkortelseBindestrekMønster = new(
        @"\b\p{Lu}{2,8}-(?:"
        + string.Join('|', Institusjonsord.OrderByDescending(s => s.Length).Select(Regex.Escape))
        + @")(?:" + string.Join('|', BestemtEntallEndelser.OrderByDescending(s => s.Length)) + @")s?\b");

    /// <summary>
    /// Det ENESTE bindeordet flerords-mønsteret tillater MELLOM to store-forbokstav-ord (f.eks. "Møre
    /// og Romsdal", "Troms og Finnmark", "Sogn og Fjordane" — alle bekreftet ekte, tidligere/nåværende
    /// fylkesnavn i live-data-sveipet under).
    /// <para>
    /// <b>[Ny, kodegjennomgang 2026-08-30]</b> Opprinnelig vurdert å også inkludere "i" (Johanns
    /// pseudo-eksempel "Sør i Nordland"), men et korpusomfattende testsveip mot den kjørende
    /// dev-databasen avdekket et konkret falskt positiv: "Inntaksnemnda i Finnmark fylkeskommune" —
    /// her er "i" en ekte PREPOSISJON ("Inntaksnemnda i [fylket] Finnmark fylkeskommune"), ikke et
    /// navneinternt bindeord, og fanget dermed feilaktig med et helt urelatert substantiv foran. "og"
    /// viste INGEN tilsvarende feil i samme sveip (kun ekte sammensatte fylkesnavn). Fjernet "i" på
    /// bakgrunn av dette funnet — presisjon foran Johanns opprinnelige eksempel, som viste seg ikke å
    /// holde mål mot ekte data.
    /// </para></summary>
    private static readonly HashSet<string> TillatteBindeord = new(StringComparer.Ordinal) { "og" };

    /// <summary>
    /// [Ny, kodegjennomgang 2026-08-30] Lukket liste over norske determinativer/kvantorer/pronomen som
    /// ALDRI skal telle som et egennavn-ord i flerords-mønsteret, SELV OM de er stor forbokstav (de er
    /// det typisk KUN fordi de tilfeldigvis åpner en node/setning — nøyaktig samme tvetydighet som
    /// begrunner <see cref="ErSetningsstart"/> for det brede stor-bokstav-mønsteret). Avdekket av samme
    /// korpusomfattende testsveip som begrunner <see cref="TillatteBindeord"/>-innstrammingen: uten denne
    /// lista ga mønsteret falske positiver som "Enhver fylkeskommune", "En kommune", "Hver kommune",
    /// "Det departement" — generiske funksjonsord, ikke navn. En LUKKET liste (determinativer/pronomen
    /// er en grammatisk lukket ordklasse i norsk, til forskjell fra f.eks. adjektiv) — IKKE et forsøk på
    /// å luke ut ALLE tenkelige falske positiver (et adjektiv som "Statlig tilsyn" ville fortsatt sluppet
    /// gjennom — se <see cref="ErFlerordsKontekstTillatt"/>s kommentar om denne gjenværende, dokumenterte
    /// begrensningen).
    /// </summary>
    private static readonly HashSet<string> AldriEgennavnOrd = new(StringComparer.Ordinal)
    {
        "En", "Et", "Ei", "Den", "Det", "Denne", "Dette", "Disse",
        "Enhver", "Ethvert", "Enkelte", "Hver", "Hvert", "Alle", "Ingen",
        "Flere", "Mange", "Noen", "Andre", "Annen", "Annet",
        "Hvilken", "Hvilket", "Hvilke", "Slik", "Slike", "Samme",
    };

    /// <summary>
    /// [Restrukturert, 2026-09-03 — nå den PRIMÆRE utløseren for <c>"virksomhet"</c>-treff som ikke
    /// allerede fanges av flerords-mønsteret, se klassekommentaren] Det brede "stor bokstav midt i en
    /// setning"-mønsteret (docs/31 §5 punkt 2) — se <see cref="FinnStorBokstavKandidaterITekst"/> for
    /// selve utløseren og <see cref="KlassifiserAsync"/> for klassifiseringskjeden (docs/31 §2) som
    /// skiller ekte institusjonsnavn fra stedsnavn/personnavn/utenlandske ord via SNL/SSR.
    /// <para>
    /// <b>KUN Title-case ord</b> (stor forbokstav + ETT ELLER FLERE små bokstaver, ALDRI en ordform der
    /// bokstav nummer to også er stor) — utelukker BEVISST forkortelser i store bokstaver ("NKR", "SFO",
    /// "NVE") fra selve rå-utløseren. Disse er en KJENT, allerede dokumentert falsk-positiv-kilde i
    /// denne klassen (se <see cref="FinnEgennavnForanInstitusjonsord"/>s "NKR og fagskole"/"SFO og
    /// skole"-funn) — ingen av dem er reelle egennavn i seg selv, og SNL/SSR-oppslag mot en bar
    /// forkortelse ville uansett aldri gitt et meningsfullt treff. Ren tegnbasert avgrensning, ikke en
    /// forkortelsesordliste.
    /// </para>
    /// </summary>
    private static readonly Regex StorBokstavOrdMønster = new(@"\b\p{Lu}\p{Ll}+\b");

    /// <summary>Flate, case-insensitive oppslagsmengder av <see cref="FasteRollesubstantiv"/>/
    /// <see cref="Institusjonsord"/> — brukt KUN av <see cref="FinnStorBokstavKandidaterITekst"/> til å
    /// UNNGÅ å sende en term de EKSISTERENDE, presise mønstrene allerede dekker med høyere presisjon
    /// videre til et kostbart eksternt SNL/SSR-oppslag (rent en ytelses-/høflighets-optimalisering mot
    /// de eksterne API-ene). <see cref="SveipAsync"/> anvender i tillegg sin egen, in-memory
    /// posisjonssjekk PER NODE (se den metodens kommentar) som en ekstra, komplementær beskyttelse mot
    /// at samme START-posisjon behandles av BEGGE mønstrene innenfor ETT sveip (f.eks. det første ordet
    /// i et flerords-treff, som også isolert er et Title-case-ord) — de to mekanismene dekker altså to
    /// litt ulike ting: denne sjekker TERM-identitet mot kjente, presise ordlister, posisjonssjekken i
    /// <see cref="SveipAsync"/> sjekker ren POSISJONS-identitet mot det andre mønsterets EGET treff.</summary>
    private static readonly HashSet<string> FasteRollesubstantivOrdSet = new(FasteRollesubstantiv, StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> InstitusjonsordSet = new(Institusjonsord, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Ren, testbar funksjon uten DB/HTTP-avhengighet — selve rå-utløseren for det brede
    /// stor-bokstav-mønsteret, separert fra <see cref="SveipAsync"/>s async DB-/SNL/SSR-orkestrering av
    /// samme grunn som <see cref="FinnKandidaterITekst"/> er separert fra <see cref="SveipAsync"/>.
    /// <para>
    /// Ekskluderer (i tillegg til <see cref="ErSetningsstart"/>, samme "midt i en setning"-vern som
    /// resten av klassen): <see cref="AldriEgennavnOrd"/> (determinativer/pronomen — grammatisk lukket
    /// klasse, aldri egennavn) og <see cref="FasteRollesubstantivOrdSet"/>/<see cref="InstitusjonsordSet"/>
    /// (allerede dekket av presise, eksisterende mønstre — se feltkommentaren).
    /// </para>
    /// <para>
    /// [Restrukturert, 2026-09-03] Ekskluderte TIDLIGERE også ord som endte på et kjent suffiks
    /// (<c>Suffikser</c>), for å unngå å sende en term det gamle, presise suffiksmønsteret allerede
    /// klassifiserte med høyere presisjon videre til et eksternt SNL-oppslag. Suffiksmønsteret (og
    /// dermed HELE denne sjekken) er slettet i denne restruktureringen — se klassekommentaren. Et ord som
    /// "Miljødirektoratet" fanges nå UTELUKKENDE av DETTE mønsteret og valideres strukturelt mot SNL/SSR
    /// i stedet for mot en hånd-vedlikeholdt suffiksliste.
    /// </para>
    /// </summary>
    internal static List<(int Start, int Lengde, string RaaTekst)> FinnStorBokstavKandidaterITekst(string tekst)
    {
        var funnet = new List<(int, int, string)>();
        foreach (Match m in StorBokstavOrdMønster.Matches(tekst))
        {
            if (ErSetningsstart(tekst, m.Index)) continue;
            var ord = m.Value;
            if (AldriEgennavnOrd.Contains(ord)) continue;
            if (FasteRollesubstantivOrdSet.Contains(ord)) continue;
            if (InstitusjonsordSet.Contains(ord)) continue;
            funnet.Add((m.Index, m.Length, ord));
        }
        return funnet;
    }

    /// <summary>Det første hele ordet (bokstaver) som starter etter evt. mellomrom/tab fra
    /// <paramref name="index"/> — brukt av <see cref="KlassifiserAsync"/> til å sjekke om et
    /// <see cref="Institusjonsord"/> står RETT ETTER et SSR-bekreftet stedsnavn (docs/31 §2 punkt 2).
    /// Samme "kun mellomrom/tab, stopp på ALT annet"-restriktivitet som
    /// <see cref="FinnEgennavnForanInstitusjonsord"/>s bakoverskanning (linjeskift/skilletegn teller
    /// IKKE som "rett etter").</summary>
    private static string? NesteOrdEtter(string tekst, int index)
    {
        var i = index;
        while (i < tekst.Length && (tekst[i] == ' ' || tekst[i] == '\t')) i++;
        if (i >= tekst.Length || !char.IsLetter(tekst[i])) return null;
        var start = i;
        while (i < tekst.Length && char.IsLetter(tekst[i])) i++;
        return tekst[start..i];
    }

    /// <summary>Projeksjon brukt av <see cref="SveipAsync"/> (se <see cref="HentSveipbareNoderAsync"/>) —
    /// <see cref="Tekst"/> er ALLTID non-null her (filtrert i spørringen), til forskjell fra
    /// <see cref="RettskildeNodeEntitet.Tekst"/> selv.</summary>
    private sealed record SveipbarNode(Guid RettskildeId, string Eid, string Tekst);

    /// <summary>
    /// Én kandidatforekomst av kategori <c>"virksomhet"</c> samlet i FASE 1 av <see cref="SveipAsync"/>
    /// (samle-så-klassifiser, se klassekommentaren) — venter på klassifisering i FASE 2, materialiseres
    /// i FASE 3. <see cref="NormalisertTerm"/> er nøkkelen fase 2 grupperer/memoiserer klassifiseringen
    /// på (case-insensitiv — <see cref="RaaTekst"/> beholder derimot den FAKTISKE stavemåten, brukt som
    /// selve <see cref="NavnekandidatEntitet.ForeslattTekst"/>-verdien ved opprettelse).
    /// </summary>
    private sealed record VentendeVirksomhetTreff(
        SveipbarNode Node, int Start, int Lengde, string RaaTekst, string NormalisertTerm, int MatchSlutt, string? OppdagelsesKilde);

    /// <summary>
    /// Node-spørring for <see cref="SveipAsync"/> — se de utfyllende kommentarene som fantes her FØR
    /// denne ble faktorert ut (git-historikk, kodegjennomgang 2026-08-30): (1) KUN <c>VirksomhetId == null</c>
    /// rettskilder — unngår kryssvirksomhet-lekkasje (samme reelt fikset bug som
    /// <see cref="VirksomhetKandidatSveipTjeneste"/> hadde, Agder/Bergen 2026-08-22), (2) KUN
    /// <c>Entitetsstatus == "gjeldende"</c> på BÅDE noden og selve <see cref="RettskildeEntitet"/> (en
    /// reimportert lovs gamle rettskilde-rad blir 'erstattet', men dens noder forblir for alltid
    /// 'gjeldende' på nodenivå — uten dette dobbeltfilteret ble kandidater fra utdaterte rettskilder
    /// tidligere opprettet, men kunne ALDRI godkjennes).
    /// <para>
    /// [Restrukturert, 2026-09-03] Het tidligere "delt for BEGGE sveipmetodene" (<c>SveipAsync</c> OG
    /// <c>SveipStorBokstavAsync</c>) — nå kun én caller, <see cref="SveipAsync"/>, etter at de to
    /// metodene ble slått sammen (se klassekommentaren). Selve spørringen/scopingen er UENDRET.
    /// </para>
    /// </summary>
    private async Task<List<SveipbarNode>> HentSveipbareNoderAsync(Guid? rettskildeId, CancellationToken ct, bool inkluderIkrafttredelseOgEndring = false)
    {
        // Krever delt/nasjonal OG gjeldende, se spørringen under — samme to vilkår, kontrollert her på
        // forhånd for en presis feilmelding når EN bestemt rettskilde etterspørres eksplisitt (i stedet
        // for at den bare gir 0 treff stille).
        if (rettskildeId is not null && !await db.Rettskilder.AnyAsync(
                r => r.Id == rettskildeId && r.VirksomhetId == null && r.Entitetsstatus == "gjeldende", ct))
        {
            throw new ArgumentException(
                $"Fant ingen gjeldende, delt/nasjonal rettskilde med id '{rettskildeId}'. Ingen gjettet fallback.");
        }

        // [Ny, issue #395] Ikrafttredelses- og rene endringsvedtak hoppes over som standard når hele korpuset sveipes (Sveipeutvalg).
        var utelatt = rettskildeId is null && !inkluderIkrafttredelseOgEndring
            ? await Sveipeutvalg.StandardUtelattAsync(db, ct)
            : [];
        var noder = await db.RettskildeNoder
            .Join(db.Rettskilder, n => n.RettskildeId, r => r.Id, (n, r) => new { Node = n, r.VirksomhetId, RettskildeStatus = r.Entitetsstatus })
            .Where(x => x.Node.Tekst != null && !x.Node.Opphevet && x.Node.Entitetsstatus == "gjeldende"
                        && x.VirksomhetId == null && x.RettskildeStatus == "gjeldende"
                        && (rettskildeId == null || x.Node.RettskildeId == rettskildeId))
            .Select(x => new SveipbarNode(x.Node.RettskildeId, x.Node.Eid, x.Node.Tekst!))
            .ToListAsync(ct);
        return utelatt.Count == 0 ? noder : noder.Where(n => !utelatt.Contains(n.RettskildeId)).ToList();
    }

    /// <summary>
    /// Kjører oppdagelsessveipet — enten mot ÉN rettskilde (<paramref name="rettskildeId"/> satt) eller
    /// mot HELE det importerte korpuset (<paramref name="rettskildeId"/> = <c>null</c>). Den ENESTE
    /// sveipemetoden i klassen — dekker faste gruppe-/rollesubstantiv, flerords-institusjonsord OG det
    /// brede "stor bokstav"-mønsteret sammen, se klassekommentarens restruktureringsavsnitt for
    /// bakgrunnen (tidligere to separate metoder/endepunkt).
    /// <para>
    /// <b>Tre faser — samle, klassifiser, materialiser (samle-så-klassifiser, ikke klassifiser-per-posisjon):</b>
    /// <list type="number">
    /// <item><b>Fase 1 (ren, rask, DB-dedup, INGEN nettverkskall):</b> for hver sveipbar node, kjør
    /// <see cref="FinnKandidaterITekst"/> (faste-gruppe- + flerords-mønster) og
    /// <see cref="FinnStorBokstavKandidaterITekst"/> (det brede mønsteret), og anvend umiddelbart:
    /// <c>"gruppe"</c>-treff opprettes DIREKTE her (ingen klassifisering trengs, se punkt 2 under) etter
    /// samme "allerede dekket av Begrep/eksisterende kandidat"-filtrering som før.
    /// <c>"virksomhet"</c>-treff (fra BEGGE de to gjenværende mønstrene) filtreres mot eksisterende
    /// <see cref="BegrepEntitet"/>-navneformer og mot allerede eksisterende kandidatposisjoner
    /// (<c>(RettskildeId, NodeEid, StartOffset)</c>), og samles i en <see cref="VentendeVirksomhetTreff"/>-
    /// liste for fase 2 — INGEN <see cref="EksternNavneoppslagTjeneste"/>-kall skjer i denne fasen.
    /// Én ekstra, NY beskyttelse her (mulig først nå som begge mønstrene kjøres i SAMME metode/kall): et
    /// <c>HashSet&lt;int&gt;</c> per node av allerede behandlede START-posisjoner hindrer at samme
    /// posisjon behandles av BEGGE mønstrene (f.eks. det første ordet i "Møre og Romsdal fylkeskommune" —
    /// "Møre" — som isolert også er et gyldig Title-case-ord for det brede mønsteret; flerords-mønsteret
    /// kjøres FØRST og "vinner" posisjonen, konsistent med at det er det mer PRESISE av de to).</item>
    /// <item><b>Fase 2 (klassifiser HVERT UNIKE navn nøyaktig ÉN gang):</b> grupperer ALT samlet i fase 1
    /// på normalisert (case-insensitiv) tekst, og kaller <see cref="KlassifiserAsync"/> (docs/31 §2) KUN
    /// for hvert UNIKE navn i DENNE kjøringen — resultatet memoiseres i et lokalt
    /// <c>Dictionary&lt;string, bool&gt;</c>. Den eksisterende <see cref="EksternNavneoppslagTjeneste"/>-
    /// cachen (databasetabell) forhindrer allerede duplikate HTTP-kall PÅ TVERS av sveip/kjøringer for
    /// samme term — dette dictionary-et forhindrer i tillegg duplikate CACHE-OPPSLAG INNENFOR samme
    /// kjøring for et navn nevnt mange ganger (f.eks. et institusjonsnavn nevnt 5 ganger i samme lov gir
    /// nå ÉN klassifisering, ikke 5, selv om alle 5 uansett ville truffet samme cache-rad).</item>
    /// <item><b>Fase 3 (materialiser):</b> for hver <see cref="VentendeVirksomhetTreff"/> fra fase 1,
    /// slå opp navnets klassifiseringsresultat fra fase 2 og opprett raden med riktig INITIAL status —
    /// se <see cref="KlassifiserAsync"/>s kommentar for selve to-utfalls-avgjørelsen (SNL-/kvalifisert-
    /// SSR-bekreftelse → <c>"Venter"</c>, alt annet → <c>"Avvist"</c> direkte, men ALLTID opprettet).</item>
    /// </list>
    /// </para>
    /// <para>
    /// <b>Scopet til KUN <c>"virksomhet"</c> for selve klassifiseringen — bevisst, ikke en stilltiende
    /// innsnevring:</b> <c>"gruppe"</c>-treff (<see cref="FasteGruppeMønster"/>/<see cref="FasteRollesubstantiv"/>)
    /// sendes ALDRI til SNL/SSR. Begrunnelse: <see cref="FasteRollesubstantiv"/>s klassekommentar sier
    /// eksplisitt at disse er en LUKKET liste over generiske, juridiske rollesubstantiv ("Kongen",
    /// "Stortinget", bøyningsformer av "kommune"/"departement" osv.) — ALLTID korrekte som "gruppe" per
    /// design, uansett kontekst, ikke kandidater for et institusjons-EGENNAVN-oppslag i utgangspunktet
    /// (SNL/SSR svarer på "er DETTE en kjent institusjon/et kjent stedsnavn", et spørsmål som ikke gir
    /// mening for et rent rollesubstantiv).
    /// </para>
    /// <para>
    /// <b>Nettverkskall unngås når mulig</b>: klassifiseringen kalles KUN for et navn hvis MINST ÉN av
    /// forekomstene har en posisjon som IKKE allerede har en eksisterende <see cref="NavnekandidatEntitet"/>-
    /// rad — et gjentatt sveip over samme tekst re-klassifiserer ikke allerede oppdagede kandidater.
    /// </para>
    /// <para>
    /// <b>[Ny, issue #203 pkt. 4] Korreksjonsoppslag i fase 1, FØR alt annet i hver løkke-iterasjon:</b>
    /// for hvert regex-treff (BÅDE de faste/flerords-mønstrene og det brede stor-bokstav-mønsteret)
    /// slås (RettskildeId, rå/normalisert treff-tekst) opp mot <see cref="NavnekandidatKorreksjonEntitet"/>
    /// FØR resten av fase 1 (dedup mot eksisterende Begrep/kandidater, materialisering for "gruppe",
    /// kø for klassifisering) kjører — ved treff brukes <c>KorrigertTekst</c> (med posisjonen
    /// re-forankret via <see cref="FinnKorrigertIntervall"/>) i stedet for den rå teksten resten av
    /// veien. Samme "ett oppslag forhåndslastet for HELE sveipet, ikke ett per treff"-ytelsesprinsipp
    /// som SNL/SSR-klassifiseringen (fase 2). Se <see cref="NavnekandidatKorreksjonEntitet"/> og
    /// <see cref="NavnekandidatOppdagelseTjeneste.OppdaterAsync"/> (der regelen læres) for resten av
    /// korreksjonsmekanismen.
    /// </para>
    /// </summary>
    /// <param name="inkluderIkrafttredelseOgEndring">[Ny, issue #395] Se <see cref="Sveipeutvalg"/>.</param>
    public async Task<NavnekandidatSveipResultat> SveipAsync(Guid? rettskildeId, string opprettetAv, CancellationToken ct = default,
        bool inkluderIkrafttredelseOgEndring = false)
    {
        var noder = await HentSveipbareNoderAsync(rettskildeId, ct, inkluderIkrafttredelseOgEndring);

        // Eksisterende Begrep-termer, forhåndslastet ÉN gang for hele sveipet (ikke ett spørring per
        // treff) — samme "unngå N+1" -hensyn som ellers i kodebasen. To separate mengder, se
        // klassekommentaren for HVORFOR scopingen er ulik per kategori.
        var virksomhetTermer = new HashSet<string>(
            await db.Begreper.Where(b => b.Begrepskategori == "virksomhet" && b.Entitetsstatus == "gjeldende")
                .Select(b => b.Term).ToListAsync(ct),
            StringComparer.OrdinalIgnoreCase);
        var gruppeTermerPerLovkilde = (await db.Begreper
                // [ENDRET, issue #310] alle kategorier med gruppefunksjon — en reklassifisert «kommunene»
                // (nå 'klasse') dekker fortsatt det samme treffet som da den het 'gruppe'.
                .Where(b => Nodetyper.MedGruppefunksjon.Contains(b.Begrepskategori!) && b.Entitetsstatus == "gjeldende" && b.LovkildeId != null)
                .Select(b => new { b.Term, b.LovkildeId }).ToListAsync(ct))
            .GroupBy(b => b.LovkildeId!.Value)
            .ToDictionary(g => g.Key, g => new HashSet<string>(g.Select(x => x.Term), StringComparer.OrdinalIgnoreCase));

        // [Ny, kodegjennomgang 2026-08-30] Forhåndslastet, ÉN gang for hele sveipet, samme "unngå N+1"
        // -hensyn som mengdene over — normaliserte (små bokstaver) "gruppe"-termer PER RettskildeId, fra
        // EKSISTERENDE Navnekandidat-rader, uansett status. Brukes til å utvide "alleredeDekket"-sjekket
        // under til Å OGSÅ dekke ikke-godkjente kandidater, ikke bare godkjente Begrep-rader — se
        // klassekommentarens "Term-basert dedup"-avsnitt for hvorfor. Oppdateres fortløpende i løkken
        // under (samme sveip kan treffe samme normaliserte term flere ganger på ulike posisjoner).
        var gruppeKandidatTermerPerRettskilde = (await db.Navnekandidater
                // [ENDRET, issue #310] også kandidater et menneske/KI-en alt har gitt en nodetype.
                .Where(k => Nodetyper.MedGruppefunksjon.Contains(k.Kategori))
                .Select(k => new { k.RettskildeId, k.ForeslattTekst }).ToListAsync(ct))
            .GroupBy(k => k.RettskildeId)
            .ToDictionary(g => g.Key, g => new HashSet<string>(g.Select(x => x.ForeslattTekst.ToLowerInvariant()), StringComparer.Ordinal));

        // [Ny, issue #203 pkt. 4] Korreksjonsregler, forhåndslastet ÉN gang for hele sveipet — samme
        // "unngå N+1"-hensyn som mengdene over. Nøklet på (RettskildeId, rå/opprinnelig tekst), anvendt
        // FØR materialisering i begge løkkene under — se NavnekandidatKorreksjonEntitet sin
        // klassekommentar og FinnKorrigertIntervall.
        var korreksjoner = (await db.NavnekandidatKorreksjoner.ToListAsync(ct))
            .ToDictionary(k => (k.RettskildeId, k.OpprinneligTekst), k => k.KorrigertTekst);

        var antallTreff = 0;
        var antallNyeKandidater = 0;

        // [Ny, issue #440, Johanns avgjørelse 2026-10-30] Samme ruting som aktørkøen: et treff som er et generisk ord, en kjent aktør, en
        // kjent klasse/rolle/område eller en bøyningsform av et av dem, blir ikke en ny navnekandidat. Det har et annet sted å bli behandlet,
        // og ville bare gjentatt det kjente i køen. Tellingen per rute står i svaret, så ingenting forsvinner stille.
        var rutingstabell = await AktorkoTjeneste.LastRutingstabellAsync(db, ct);
        var utenforKoen = new Dictionary<string, int>(StringComparer.Ordinal);
        // [Ny, Refs #486, prosjekteierens avgjørelse 2026-11-25] Ordsperren: en sperret forekomst («statsråd» i «vedtak i statsråd») betyr ikke
        // det kjente ordet (rollen), og rutes til aktørkøen, så et menneske avgjør. Konvensjonsteksten slås opp bare for noder med et sperreord.
        var sperrenoder = noder.Where(n => Ordsperrer.Termer.Any(t => n.Tekst.Contains(t, StringComparison.OrdinalIgnoreCase))).ToList();
        var sperreKilder = sperrenoder.Select(n => n.RettskildeId).Distinct().ToList();
        var sperreEids = sperrenoder.Select(n => n.Eid).Distinct().ToList();
        var sperreIder = await db.RettskildeNoder
            .Where(n => sperreKilder.Contains(n.RettskildeId) && sperreEids.Contains(n.Eid) && n.Entitetsstatus == "gjeldende")
            .Select(n => new { n.Id, n.RettskildeId, n.Eid }).ToListAsync(ct);
        var konvensjonsIder = await Ordsperrer.KonvensjonsnoderAsync(db, sperreIder.Select(n => n.Id).ToList(), ct);
        var konvensjonsnoder = sperreIder.Where(n => konvensjonsIder.Contains(n.Id)).Select(n => (n.RettskildeId, n.Eid)).ToHashSet();
        bool UtenforAktorkoen(string tekst, Guid rettskildeId, SveipbarNode node, int start, int slutt)
        {
            if (Ordsperrer.HarSperre(tekst)
                && Ordsperrer.Vurder(tekst, node.Tekst, start, slutt, konvensjonsnoder.Contains((node.RettskildeId, node.Eid))) is not null)
            {
                return false;
            }
            var rute = Aktorkoregler.Ruter(rutingstabell, tekst, rettskildeId).Rute;
            if (rute == Aktorkoruter.Aktorko) return false;
            utenforKoen[rute] = utenforKoen.GetValueOrDefault(rute) + 1;
            return true;
        }

        // ---------- Fase 1: samle, rent + DB-dedup, ingen nettverkskall ----------
        var trengerKlassifisering = new List<VentendeVirksomhetTreff>();

        foreach (var node in noder)
        {
            // Spenn (start, slutt) allerede behandlet i DENNE noden i DETTE sveipet — hindrer at det
            // brede stor-bokstav-mønsteret dobbeltbehandler en DEL AV et spenn flerords-/faste-mønsteret
            // allerede fanget (se metodekommentarens fase 1-avsnitt).
            // [ENDRET, issue #203 pkt. 4] Var tidligere en HashSet<int> av kun STARTPOSISJONER — det
            // fanget ikke tilfellet der flerords-fangsten starter på et ord det brede mønsteret ikke
            // selv treffer alene (f.eks. en enkeltbokstav-regex-artefakt limt foran et egennavn, «Ø
            // Suldal kommune»): flerords-fangsten starter på «Ø» (StorBokstavOrdMønster krever minst én
            // liten bokstav ETTER den store, så «Ø» alene gir ikke egen match), mens det brede mønsteret
            // uavhengig treffer «Suldal» midt inni SAMME spenn — ulik startposisjon, samme tekstbit,
            // dermed dobbelt klassifisert og dobbelt (og ukoordinert) sendt til SNL/SSR. Oppdaget ved at
            // korreksjonsregel-sveipet av nettopp dette eksemplet ga 3 kandidater der 1 var ventet — se
            // testene i NavnekandidatOppdagelseTjenesteTests.cs. Sjekker nå OVERLAPP mot hele spennet,
            // ikke likhet på startposisjonen alene.
            var behandledeSpenn = new List<(int Start, int Slutt)>();

            foreach (var (matchStart, matchLengde, kategori) in FinnKandidaterITekst(node.Tekst!))
            {
                behandledeSpenn.Add((matchStart, matchStart + matchLengde));
                var raaMatchTekst = node.Tekst![matchStart..(matchStart + matchLengde)];
                // [Ny, kodegjennomgang 2026-08-30] Normaliser KUN "gruppe" til små bokstaver — se
                // klassekommentarens "Normalisering før lagring"-avsnitt. "virksomhet" beholder rå tekst
                // (case er signal, ikke støy, for et egennavn).
                var matchTekst = kategori == "gruppe" ? raaMatchTekst.ToLowerInvariant() : raaMatchTekst;

                // [Ny, issue #203 pkt. 4] Korreksjonsoppslag FØR alt annet i denne løkken — se
                // NavnekandidatKorreksjonEntitet sin klassekommentar. Nøkkelen er nøyaktig det som VILLE
                // blitt lagret som ForeslattTekst (matchTekst — allerede normalisert for "gruppe"), siden
                // det er nøyaktig det en tidligere redigering husket som "opprinnelig tekst".
                int start; int lengde; string raaTekst;
                if (korreksjoner.TryGetValue((node.RettskildeId, matchTekst), out var korrigertTekst1))
                {
                    (start, lengde) = FinnKorrigertIntervall(node.Tekst!, matchStart, matchLengde, korrigertTekst1);
                    raaTekst = korrigertTekst1;
                }
                else
                {
                    (start, lengde, raaTekst) = (matchStart, matchLengde, raaMatchTekst);
                }
                var tekst = kategori == "gruppe" ? raaTekst.ToLowerInvariant() : raaTekst;

                var alleredeDekketAvBegrep = kategori == "virksomhet"
                    ? virksomhetTermer.Contains(tekst)
                    : gruppeTermerPerLovkilde.TryGetValue(node.RettskildeId, out var gruppeTermer) && gruppeTermer.Contains(tekst);
                var alleredeDekketAvEksisterendeKandidat = kategori == "gruppe"
                    && gruppeKandidatTermerPerRettskilde.TryGetValue(node.RettskildeId, out var eksisterendeTermer)
                    && eksisterendeTermer.Contains(tekst);
                if (alleredeDekketAvBegrep || alleredeDekketAvEksisterendeKandidat) continue;
                if (UtenforAktorkoen(tekst, node.RettskildeId, node, start, start + lengde)) continue; // [Ny, issue #440] [ENDRET, Refs #486] med ordsperren

                antallTreff++;
                var forAntall = await db.Navnekandidater.CountAsync(
                    k => k.RettskildeId == node.RettskildeId && k.NodeEid == node.Eid && k.StartOffset == start, ct);

                if (kategori == "gruppe")
                {
                    // Faste rollesubstantiv — en lukket, hånd-kuratert liste, ALLTID korrekt som
                    // "gruppe" per design (se klassekommentaren). Ingen klassifisering, opprett direkte.
                    // [ENDRET, issue #310] "gruppe" betyr her «generisk aktøromtale, nodetype ikke avgjort»:
                    // regexen kan ikke se om «kommunene» er en klasse eller «departementet» en rolle uten å
                    // gjette (CLAUDE.md §8) — mennesket velger klasse/rolle/område ved godkjenning.
                    await OpprettEllerFinnAsync(tekst, "gruppe", node.RettskildeId, node.Eid, start, start + lengde, opprettetAv, ct);
                    if (forAntall == 0)
                    {
                        antallNyeKandidater++;
                        // Registrer umiddelbart, slik at en SENERE posisjon i samme sveip (samme
                        // rettskilde, samme normaliserte term) også blir korrekt gjenkjent som dekket.
                        if (!gruppeKandidatTermerPerRettskilde.TryGetValue(node.RettskildeId, out var settForRettskilde))
                        {
                            settForRettskilde = new HashSet<string>(StringComparer.Ordinal);
                            gruppeKandidatTermerPerRettskilde[node.RettskildeId] = settForRettskilde;
                        }
                        settForRettskilde.Add(tekst);
                    }
                }
                else
                {
                    // "virksomhet" fra flerords-mønsteret — HELE det fangede navnet sendes til
                    // klassifisering i fase 2, se metodekommentaren.
                    if (forAntall > 0) continue; // allerede en kandidat her — trenger ikke reklassifiseres.
                    trengerKlassifisering.Add(new VentendeVirksomhetTreff(
                        node, start, lengde, raaTekst, raaTekst.ToLowerInvariant(), start + lengde, OppdagelsesKilde: null));
                }
            }

            foreach (var (matchStart, matchLengde, raaMatchTekst) in FinnStorBokstavKandidaterITekst(node.Tekst!))
            {
                // [ENDRET, issue #203 pkt. 4] Overlapp mot HELE spennet, ikke likhet på startposisjonen
                // alene — se behandledeSpenn sin kommentar over for hvorfor.
                var matchSlutt = matchStart + matchLengde;
                if (behandledeSpenn.Any(s => matchStart < s.Slutt && matchSlutt > s.Start)) continue; // overlapper et spenn allerede dekket over.
                behandledeSpenn.Add((matchStart, matchSlutt));

                // [Ny, issue #203 pkt. 4] Samme korreksjonsoppslag som i løkken over — se den løkkens
                // kommentar. "Gauldal" → "Midtre Gauldal" (issue #203s eget eksempel) går nettopp via
                // DETTE mønsteret (ett enkeltord uten institusjonsord rett etter).
                int start; int lengde; string raaTekst;
                if (korreksjoner.TryGetValue((node.RettskildeId, raaMatchTekst), out var korrigertTekst2))
                {
                    (start, lengde) = FinnKorrigertIntervall(node.Tekst!, matchStart, matchLengde, korrigertTekst2);
                    raaTekst = korrigertTekst2;
                }
                else
                {
                    (start, lengde, raaTekst) = (matchStart, matchLengde, raaMatchTekst);
                }

                if (virksomhetTermer.Contains(raaTekst)) continue; // allerede dekket av eksisterende Begrep.
                if (UtenforAktorkoen(raaTekst, node.RettskildeId, node, start, start + lengde)) continue; // [Ny, issue #440] [ENDRET, Refs #486] med ordsperren

                antallTreff++;
                var forAntall = await db.Navnekandidater.CountAsync(
                    k => k.RettskildeId == node.RettskildeId && k.NodeEid == node.Eid && k.StartOffset == start, ct);
                if (forAntall > 0) continue;

                trengerKlassifisering.Add(new VentendeVirksomhetTreff(
                    node, start, lengde, raaTekst, raaTekst.ToLowerInvariant(), start + lengde, StorBokstavOppdagelsesKilde));
            }
        }

        // ---------- Fase 2: klassifiser hvert unike navn nøyaktig én gang ----------
        var klassifiseringPerTerm = new Dictionary<string, Klassifisering>(StringComparer.OrdinalIgnoreCase);
        foreach (var treff in trengerKlassifisering)
        {
            if (klassifiseringPerTerm.ContainsKey(treff.NormalisertTerm)) continue;
            klassifiseringPerTerm[treff.NormalisertTerm] =
                await KlassifiserAsync(treff.RaaTekst, treff.Node.Tekst, treff.MatchSlutt, ct);
        }

        // ---------- Fase 3: materialiser ----------
        // [ENDRET, konfidens-runden, 2026-09-09] ALLE rader opprettes som "Venter". Klassifiseringen
        // setter KONFIDENS, ikke status — se NavnekandidatEntitet.Konfidens.
        foreach (var treff in trengerKlassifisering)
        {
            var klassifisering = klassifiseringPerTerm[treff.NormalisertTerm];
            // [ENDRET, issue #203 pkt. 3] klassifisering.Kategori i stedet for det tidligere hardkodede
            // "virksomhet" — se Klassifisering.Kategori sin kommentar.
            await OpprettEllerFinnAsync(
                treff.RaaTekst, klassifisering.Kategori, treff.Node.RettskildeId, treff.Node.Eid, treff.Start, treff.Start + treff.Lengde,
                opprettetAv, ct, treff.OppdagelsesKilde,
                konfidens: klassifisering.Konfidens, konfidensGrunn: klassifisering.Grunn);
            antallNyeKandidater++; // forAntall==0 ble allerede bekreftet for denne posisjonen i fase 1.
        }

        return new NavnekandidatSveipResultat(antallTreff, antallNyeKandidater) { UtenforAktorkoen = utenforKoen };
    }

    /// <summary>
    /// docs/31 §2 — selve klassifiseringskjeden for ETT unikt kandidatnavn (kalt fra fase 2 i
    /// <see cref="SveipAsync"/>, én gang per unikt navn i sveipet, se metodekommentaren der). Het
    /// tidligere <c>BeholdSomKandidatAsync</c> og returnerte <c>bool Behold</c> ("skal raden i det hele
    /// tatt opprettes"); heter nå <c>KlassifiserAsync</c> og returnerer <c>bool ErTreff</c> ("skal raden
    /// opprettes som <c>Venter</c> (<c>true</c>) eller <c>Avvist</c> (<c>false</c>) — raden opprettes NÅ
    /// ALLTID, se <see cref="SveipAsync"/>s fase 3).
    /// <para>
    /// <b>[Restrukturert, 2026-09-03] To-utfalls klassifisering, ikke tre</b> — Johanns instruks,
    /// verbatim: «sjekker mot SSR og SNL. hvis treff i en tab og hvis hva som ble avvist i en annen
    /// tab». Den gamle kjeden hadde en tredje, "ingen gjettet fallback"-gren (ukjent i BEGGE kildene →
    /// behold som lav-tillit <c>"Venter"</c>-kandidat) — denne grenen er fjernet. Selve MATCH-LOGIKKEN
    /// er ellers UENDRET fra før (se punktlisten under) — kun HVA hvert utfall BETYR er endret:
    /// </para>
    /// <list type="number">
    /// <item>SNL-bekreftet institusjon (<see cref="EksternNavneoppslagTjeneste.SlaOppSnlAsync"/> gir
    /// treff) → <c>true</c> ("Venter") — høy starttillit, positiv institusjonskandidat.</item>
    /// <item>Ingen SNL-treff, MEN SSR-bekreftet stedsnavn (<see cref="EksternNavneoppslagTjeneste.SlaOppSsrAsync"/>)
    /// MED et <see cref="Institusjonsord"/> RETT ETTER i løpeteksten (<see cref="NesteOrdEtter"/>) →
    /// <c>true</c> ("Venter") — samme positive bekreftelsesrolle som når <see cref="InstitusjonsordMønster"/>
    /// allerede finner "X kommune" et annet sted i klassen; SSR gir en EKSTRA bekreftelse på at "X" er et
    /// reelt stedsnavn. SSR-bekreftet stedsnavn UTEN institusjonsord rett etter → <c>false</c> ("Avvist")
    /// — en ren geografisk løpetekst-referanse, ikke et institusjonsnavn. [Restrukturert, 2026-09-03]
    /// Denne grenen opprettet TIDLIGERE ingen rad i det hele tatt (stille forkastet) — den oppretter nå
    /// en <c>"Avvist"</c>-rad, se klassekommentaren.</item>
    /// <item>Ukjent i BEGGE (ingen SNL-treff, ingen SSR-treff) → <c>false</c> ("Avvist").
    /// [Restrukturert, 2026-09-03] Ga TIDLIGERE <c>true</c> ("ingen gjettet fallback" — behold som
    /// lav-tillit) — gir nå <c>false</c>, se klassekommentaren for begrunnelsen (Johanns to-tabs-instruks
    /// tillater ikke en tredje, ubestemt bøtte).</item>
    /// </list>
    /// </summary>
    /// <summary>
    /// [Ny, issue #203 pkt. 3] De SSR <c>navneobjekttype</c>-verdiene som gjør et treff til
    /// <c>"administrativ_inndeling"</c> i stedet for <c>"virksomhet"</c> — Johanns eksplisitte,
    /// AVGRENSEDE liste ("Nasjon" ELLER en fylke/kommune-type), IKKE alle SSR-typer. EKSAKTE
    /// streng-verdiene er VERIFISERT LIVE mot <c>ws.geonorge.no/stedsnavn/v1/navn</c> under denne
    /// byggerunden (ikke antatt) — søk på "Norge" ga <c>"navneobjekttype":"Nasjon"</c>, søk på
    /// "Rogaland"/"Innlandet fylke" ga <c>"Fylke"</c>, søk på "Suldal kommune"/"Midtre Gauldal kommune"
    /// ga <c>"Kommune"</c> — alle med stor forbokstav, ingen av dem slik en naiv antagelse om engelsk-
    /// stil "kommune"/"fylke" (liten forbokstav) ville gjettet. De øvrige SSR-typene observert i live
    /// sveip (Tettsted/Bygdelag/Poststed/Bruk/Fjellområde m.fl.) er EKSPLISITT UTENFOR dette settet —
    /// Johanns egne ord: "de lokale tingene du fant er ikke reelle" — og forblir <c>"virksomhet"</c>,
    /// UENDRET.
    /// </summary>
    private static readonly HashSet<string> SsrAdministrativInndelingTyper =
        new(StringComparer.Ordinal) { "Nasjon", "Fylke", "Kommune" };

    /// <summary>
    /// [ENDRET, issue #203 pkt. 3] Returnerer nå ALLTID en <see cref="Klassifisering.Kategori"/> i
    /// tillegg til konfidens/grunn — se <see cref="SsrAdministrativInndelingTyper"/>. Et SSR-bekreftet
    /// treff av en av disse typene blir <c>"administrativ_inndeling"</c> UANSETT om institusjonsordet
    /// rett etter finnes (den sjekken avgjør fortsatt KUN konfidens, uendret) — "Norge"/"Rogaland
    /// fylke"/"Suldal kommune" er administrative inndelinger enten de står alene i løpeteksten eller
    /// ikke. Et SNL-bekreftet treff, eller et SSR-treff av en ANNEN type, forblir <c>"virksomhet"</c>
    /// (uendret oppførsel for alt annet enn de tre nye typene).
    /// </summary>
    private async Task<Klassifisering> KlassifiserAsync(string raaTekst, string tekst, int matchSlutt, CancellationToken ct)
    {
        var snl = await eksternOppslag.SlaOppSnlAsync(raaTekst, ct);
        if (snl.Treff) return new Klassifisering("hoy", "snl_treff", "virksomhet");

        var ssr = await eksternOppslag.SlaOppSsrAsync(raaTekst, ct);
        if (ssr.Treff)
        {
            // [ENDRET, issue #310] "administrativ_inndeling" → Nodetyper.Omrade: et SSR-bekreftet
            // nasjon/fylke/kommune-NAVN er et territorium, og kategorien er slått inn i 'omrade'.
            var kategori = ssr.TaksonomiKategori is not null && SsrAdministrativInndelingTyper.Contains(ssr.TaksonomiKategori)
                ? Nodetyper.Omrade
                : "virksomhet";
            var nesteOrd = NesteOrdEtter(tekst, matchSlutt);
            return nesteOrd is not null && InstitusjonsordMønster.IsMatch(nesteOrd)
                ? new Klassifisering("hoy", "ssr_med_institusjonsord", kategori)
                : new Klassifisering("lav", "ssr_uten_institusjonsord", kategori);
        }

        return new Klassifisering("lav", "ukjent_i_snl_og_ssr", "virksomhet");
    }

    /// <summary>
    /// [Ny, konfidens-runden, 2026-09-09] Utfallet av <see cref="KlassifiserAsync"/>: hvor godt
    /// bekreftet treffet er, og hvorfor. Erstatter <c>bool ErTreff</c>, som avgjorde STATUS
    /// (Venter/Avvist) — se <see cref="NavnekandidatEntitet.Konfidens"/> for hvorfor det var galt.
    /// <para>
    /// [Ny felt, issue #203 pkt. 3] <see cref="Kategori"/> — <c>"virksomhet"</c> eller
    /// <c>"administrativ_inndeling"</c> (ALDRI <c>"gruppe"</c>, som aldri klassifiseres her, se
    /// <see cref="SveipAsync"/> sin "scopet til virksomhet"-begrunnelse). Erstatter det tidligere
    /// hardkodede <c>"virksomhet"</c>-literalet i <see cref="SveipAsync"/>s fase 3 — se
    /// <see cref="SsrAdministrativInndelingTyper"/> for HVA som avgjør den.
    /// </para>
    /// </summary>
    private sealed record Klassifisering(string Konfidens, string Grunn, string Kategori);

    /// <summary>
    /// Ren, testbar funksjon uten DB-avhengighet — selve mønstergjenkjenningen for de TO gjenværende,
    /// presise mønstrene (docs/13-backlog.md §9: faste juridisk-aktør-substantiv + flerords-institusjonsord),
    /// separert fra sveipets DB-orkestrering slik at klassifiseringslogikken kan enhetstestes direkte
    /// mot en tekststreng, uten en hel rettskilde-node/embedded Postgres.
    /// <para>
    /// [Restrukturert, 2026-09-03] Kjørte TIDLIGERE ETT TREDJE mønster her også — et hånd-kuratert
    /// suffiksmønster (STOR forbokstav + kjent suffiks → <c>"virksomhet"</c>; LITEN forbokstav + kjent
    /// suffiks → <c>"gruppe"</c>) — se klassekommentarens restruktureringsavsnitt for HVORFOR dette er
    /// slettet (whack-a-mole-mønster fra en stadig voksende, aldri uttømmende ordliste). Konsekvensen:
    /// et STOR-forbokstav-navn som "Miljødirektoratet" fanges IKKE lenger her — det fanges i stedet av
    /// det brede stor-bokstav-mønsteret i <see cref="SveipAsync"/> (<see cref="FinnStorBokstavKandidaterITekst"/>)
    /// og valideres strukturelt mot SNL/SSR. Et LITEN-forbokstav-navn som tidligere fikk suffiksmønsterets
    /// "gruppe"-gren (f.eks. "havnetilsynet", "regelverket") gir nå <b>INGEN kandidat i det hele tatt</b>
    /// — verken denne funksjonen (som aldri hadde noe treff for det) eller det brede mønsteret (som KUN
    /// trigges på stor forbokstav) fanger det. Dette er en bevisst, dokumentert recall-reduksjon,
    /// eksplisitt akseptert som del av restruktureringen (samme "presisjon foran uttømmende recall"-linje
    /// klassen allerede fulgte for f.eks. "skole" alene) — IKKE noe som skal "fikses" ved å legge
    /// suffiksmønsteret til igjen.
    /// </para>
    /// <para>
    /// <b>"Midt i en setning"</b> (<see cref="ErSetningsstart"/>, videreført av <see cref="ErFlerordsKontekstTillatt"/>
    /// for flerords-mønsteret): se de respektive metodekommentarene for presisjonsbegrunnelsen.
    /// </para>
    /// <para>
    /// [Ny, recall-runden, 2026-09-09, issue #150 del 2] Kjører nå ETT MØNSTER MER — bindestrek-forkortelse
    /// + institusjonsord i bestemt entall (<see cref="ForkortelseBindestrekMønster"/>, "EOS-utvalget"/
    /// "PNR-enheten"). Lagt HER, sammen med de to andre presise mønstrene, og ikke som en egen funksjon ved
    /// siden av <see cref="FinnStorBokstavKandidaterITekst"/>: mønsteret er presist (det krever et kjent
    /// <see cref="Institusjonsord"/>), ikke bredt-og-så-validert, og skal derfor ha samme
    /// <see cref="NavnekandidatEntitet.OppdagelsesKilde"/> (<c>null</c>) som de to andre presise mønstrene.
    /// Konsekvensen av valget er at <see cref="SveipAsync"/> og <see cref="StorBokstavOppdagelsesKilde"/>
    /// ikke trengte å endres i det hele tatt. Merk den kjente UI-følgen, som IKKE er rettet her:
    /// <c>NavnekandidaterListe.tsx</c> viser berikelsesdetaljene (SNL-alias/URL/orgnr) kun for rader med
    /// <c>oppdagelsesKilde === 'stor-bokstav-snl-ssr'</c>, mens API-et etter issue #117 returnerer dem for
    /// ALLE 'virksomhet'-rader — konfidens-taggen vises uansett. Det gjelder like fullt for flerords-treff
    /// i dag, og er en egen frontend-sak, ikke en del av dette mønsteret.
    /// </para>
    /// </summary>
    internal static List<(int Start, int Lengde, string Kategori)> FinnKandidaterITekst(string tekst)
    {
        var funnet = new List<(int, int, string)>();

        foreach (Match m in FasteGruppeMønster.Matches(tekst))
        {
            funnet.Add((m.Index, m.Length, "gruppe"));
        }

        // [Ny, kodegjennomgang 2026-08-30] Flerords-mønster (klassekommentarens punkt 4) — se
        // FinnEgennavnForanInstitusjonsord/ErFlerordsKontekstTillatt for presisjonsvernet.
        foreach (Match m in InstitusjonsordMønster.Matches(tekst))
        {
            var egennavn = FinnEgennavnForanInstitusjonsord(tekst, m.Index);
            if (egennavn is null) continue; // ingen store-forbokstav-ord rett før — generisk forekomst
                                             // (f.eks. "en fylkeskommune", "et statlig tilsyn"), ikke et navn.
            var (navnStart, _) = egennavn.Value;
            if (!ErFlerordsKontekstTillatt(tekst, navnStart)) continue;

            funnet.Add((navnStart, m.Index + m.Length - navnStart, "virksomhet"));
        }

        // [Ny, recall-runden, 2026-09-09, issue #150 del 2] Bindestrek-forkortelse + institusjonsord i
        // bestemt entall ("EOS-utvalget", "PNR-enheten") — se ForkortelseBindestrekMønster for hele
        // begrunnelsen og korpusmålingen. Kjøres SIST av de tre mønstrene her, av samme grunn som
        // flerords-mønsteret kjøres før det brede i SveipAsync: den som er MEST presis om et gitt
        // tekstspenn skal "vinne" startposisjonen. I praksis kan de tre ikke kollidere — dette mønsteret
        // starter alltid på en ALL-CAPS-forkortelse, som verken FasteGruppeMønster (lukket ordliste, alle
        // med små bokstaver etter første) eller FinnEgennavnForanInstitusjonsord (stopper på bindestreken)
        // noen gang begynner et treff på — men rekkefølgen er skrevet ned her, ikke overlatt til tilfeldighet.
        //
        // ErSetningsstart anvendes BEVISST IKKE. Hele begrunnelsen for det vernet (se ErSetningsstart og
        // ErFlerordsKontekstTillatt) er at et VANLIG ord med stor forbokstav ved en setningsåpning er
        // tvetydig — "For tilsyn med at reglene overholdes …" gir "For tilsyn". Den tvetydigheten finnes
        // IKKE her: formen FORKORTELSE-institusjonsord er aldri et vanlig norsk ord som tilfeldigvis er
        // blitt stor forbokstav fordi det åpner en setning; forkortelsen er i store bokstaver UANSETT hvor
        // i setningen den står. Å arve vernet hit ville derfor ikke fjernet en tvetydighet, bare recall.
        // Målt over korpuset (SQL mot dev-basen 2026-09-09): 13 av de 73 forekomstene står ved
        // setningsstart (eller helt først i sin node) — 11 ekte ("EOS-utvalget" 9, "PNR-enheten" 2) og 2
        // falske ("STM-enheten"). Nettopp den setningen som DEFINERER et organ («EOS-utvalget skal …»)
        // begynner typisk med organets navn, som er selve hullet docs/31 §9 siste avsnitt beskriver for
        // "Energiklagenemnda". Dette mønsteret lukker det hullet for SIN form; det brede stor-bokstav-
        // mønsteret har det fortsatt (se rapporten for issue #150 — ikke løst her).
        foreach (Match m in ForkortelseBindestrekMønster.Matches(tekst))
        {
            funnet.Add((m.Index, m.Length, "virksomhet"));
        }

        return funnet;
    }

    /// <summary>
    /// Skanner BAKOVER fra <paramref name="institusjonsordStart"/> og samler inntil 3 STOR-forbokstav-ord,
    /// ev. med ETT av <see cref="TillatteBindeord"/> mellom to av dem (f.eks. "Møre og Romsdal" foran
    /// "fylkeskommune"). Stopper ved skilletegn (<c>. , : ; ( )</c>), linjeskift, tekststart, eller et
    /// ord som verken er stor forbokstav eller et tillatt bindeord. Returnerer <c>null</c> hvis INGEN
    /// store-forbokstav-ord ble funnet rett før (den generiske "en fylkeskommune"/"et statlig
    /// tilsyn"-casen — presisjonsvernet docs/13-backlog.md §9 krever) — et dinglende bindeord i hver
    /// ende av det innsamlede spennet fjernes (bindeordet skal kun stå MELLOM to store-forbokstav-ord,
    /// aldri innlede eller avslutte selve navnet), og et for langt spenn (mer enn 3 store-forbokstav-ord
    /// eller mer enn ett bindeord — bør ikke kunne skje gitt filtreringen under, men sjekket eksplisitt
    /// for lesbarhet/defensivt) forkastes HELT i stedet for å bli kappet vilkårlig — ingen gjettet
    /// fallback for hvor navnet "egentlig" starter.
    /// <para>
    /// [Restrukturert, 2026-09-03] Hadde TIDLIGERE i tillegg et snevert genitiv-vern her («Finanstilsynets
    /// tilsyn», «Oljedirektoratets tilsyn» — genitivsform AV en allerede navngitt institusjon, ikke et
    /// navn på en NY institusjon, forkastet HELE treffet når ordet rett før institusjonsordet var [et
    /// KJENT SUFFIKS-NAVN] + genitiv-"s"). Dette vernet avhang av det nå SLETTEDE suffiksmønsterets
    /// ordliste (<c>Suffikser</c>) for å avgjøre hva som var "et kjent institusjonsnavn" — uten den
    /// ordlisten finnes det ikke lenger noe strukturelt signal HER til å skille "Finanstilsynets" (ekte
    /// genitiv av en institusjon) fra "Statens"/"Akershus" (ekte navn som tilfeldigvis ender på "s") uten
    /// å gjeninnføre nøyaktig den typen hånd-kuraterte ordliste restruktureringen fjerner (se
    /// klassekommentaren). Løsning: vernet er fjernet HERFRA — en genitivfrase som "Finanstilsynets
    /// tilsyn" fanges nå som et <c>"virksomhet"</c>-treff av flerords-mønsteret, men blir i praksis
    /// <c>"Avvist"</c> nedstrøms av <see cref="KlassifiserAsync"/> (SNL har ingen artikkel med
    /// headword/alias "Finanstilsynets tilsyn") — presisjonen er FLYTTET til klassifiseringskjeden, ikke
    /// tapt, og raden er nå synlig/revisjonsbar i stedet for stille forkastet FØR den i det hele tatt ble
    /// et forslag.
    /// </para>
    /// </summary>
    private static (int Start, int Lengde)? FinnEgennavnForanInstitusjonsord(string tekst, int institusjonsordStart)
    {
        var tokens = new List<(int Start, int Lengde, bool StorForbokstav)>();
        var posisjon = institusjonsordStart;
        while (tokens.Count < 4) // maks 3 store-forbokstav-ord + ett bindeord
        {
            var j = posisjon - 1;
            while (j >= 0 && (tekst[j] == ' ' || tekst[j] == '\t')) j--;
            if (j < 0) break; // tekststart
            if (tekst[j] is '.' or ',' or ':' or ';' or '(' or ')' or '\n' or '\r') break; // skilletegn/linjeskift
            if (!char.IsLetter(tekst[j])) break; // ukjent tegn rett før (f.eks. et siffer) — stopp konservativt

            var ordSlutt = j + 1;
            var ordStart = j;
            while (ordStart > 0 && char.IsLetter(tekst[ordStart - 1])) ordStart--;
            var ord = tekst[ordStart..ordSlutt];

            var erBindeord = TillatteBindeord.Contains(ord);
            // [Ny, kodegjennomgang 2026-08-30] "AldriEgennavnOrd" — se den listens kommentar. Et
            // determinativ/pronomen (f.eks. "Enhver", "Det") teller IKKE som et egennavn-ord selv om
            // det er stor forbokstav (typisk kun fordi det tilfeldigvis åpner en node/setning).
            var erStorForbokstav = char.IsUpper(ord[0]) && !AldriEgennavnOrd.Contains(ord);
            if (!erStorForbokstav && !erBindeord) break; // hverken egennavn-ord eller tillatt bindeord

            tokens.Add((ordStart, ord.Length, erStorForbokstav));
            posisjon = ordStart;
        }

        tokens.Reverse(); // nå i lese-rekkefølge (venstre-til-høyre, nærmest institusjonsordet sist)

        // Fjern et evt. dinglende bindeord i STARTEN — bindeordet skal kun stå MELLOM to
        // store-forbokstav-ord, aldri innlede selve det fangede navnet. Trygt å bare fjerne og gå
        // videre her: forkastet Start blir ganske enkelt neste (ekte) token, uten noen konsekvens for
        // selve tekstspennet som caller (FinnKandidaterITekst) fanger, siden det spennet uansett
        // begynner nøyaktig ved <see cref="forste"/>.Start.
        while (tokens.Count > 0 && !tokens[0].StorForbokstav) tokens.RemoveAt(0);

        // [Rettet, kodegjennomgang 2026-08-30] Et dinglende bindeord UMIDDELBART FØR institusjonsordet
        // (dvs. det SISTE innsamlede tokenet, nærmest institusjonsordet) kan IKKE bare fjernes på samme
        // måte som i starten — det må forkaste HELE treffet. Årsak: til forskjell fra starten, strekker
        // callerens fangede tekstspenn (FinnKandidaterITekst) seg alltid fra <see cref="forste"/>.Start
        // og HELT TIL institusjonsordets slutt (ikke til denne metodens returnerte Lengde) — å bare
        // fjerne det dinglende bindeordet her og falle tilbake til et tidligere token ville derfor
        // uansett re-inkludert bindeordet (og mellomrommet) i den fangede teksten, siden det ligger
        // FYSISK MELLOM det gjenværende tokenet og institusjonsordet. Bekreftet i live data (dette
        // sveipets skole-relaterte testing): "nivå 5 i NKR og fagskole 1" ga tidligere den falske
        // kandidaten "NKR og fagskole" (der "NKR" er en forkortelse — nivåbetegnelse i det nasjonale
        // kvalifikasjonsrammeverket — og "og" her er en ekte, urelatert setningskonjunksjon, ikke et
        // navneinternt bindeord), og "SFO og skole" (samme mønster, "SFO" og "skole" er to separate
        // generiske substantiv koordinert med "og", ikke ett institusjonsnavn). Denne bug'en fantes
        // allerede før dagens skole-utvidelse (allerede i "Møre og Romsdal fylkeskommune"-mekanismen fra
        // forrige runde), men ble aldri utløst da — ingen tidligere institusjonsord hadde et vanlig
        // forkortelse+"og"-mønster rett foran seg i korpuset.
        if (tokens.Count > 0 && !tokens[^1].StorForbokstav) return null;

        if (tokens.Count == 0) return null;
        if (tokens.Count(t => t.StorForbokstav) > 3 || tokens.Count(t => !t.StorForbokstav) > 1) return null;

        var forste = tokens[0];
        var siste = tokens[^1];
        var sisteOrdSlutt = siste.Start + siste.Lengde;

        return (forste.Start, sisteOrdSlutt - forste.Start);
    }

    /// <summary>
    /// Presisjonsvernet for flerords-mønsteret (analogt <see cref="ErSetningsstart"/> for det brede
    /// stor-bokstav-mønsteret, men IKKE identisk — se hvorfor under). Tillatt kontekst:
    /// <list type="bullet">
    /// <item>Midt i en setning (samme sjekk som <see cref="ErSetningsstart"/> — ikke rett etter et
    /// setningsavsluttende tegn) — alltid tillatt.</item>
    /// <item>Rett etter et setningsavsluttende tegn, MEN kun hvis det tegnet faktisk er en
    /// liste-linje-markør (bokstav/tall + punktum, f.eks. "a." eller "1.") ved starten av GJELDENDE
    /// linje, ikke en ekte setningsslutt — se <see cref="ErListePrefiksVedLinjestart"/>. Uten dette
    /// unntaket ville f.eks. "… se listen. a. Østfold fylkeskommune: …" blitt avvist som "tvetydig
    /// setningsstart".</item>
    /// </list>
    /// <para>
    /// <b>[Rettet, issue #149] ABSOLUTT start av teksten er IKKE lenger tillatt her.</b> Tidligere (fra
    /// kodegjennomgang 2026-08-30 og fram til denne rettelsen) var <paramref name="tekst"/> som begynner
    /// selv med det fangede egennavnet BEVISST tillatt — begrunnet med at AKN-listepunkter importeres
    /// HVER som sin EGEN <c>RettskildeNode</c> uten noen tekstlig liste-markør i selve <c>Tekst</c>
    /// (bokstav-/tallmarkøren er strukturell metadata), slik at "Østfold fylkeskommune: …" står
    /// bokstavelig på posisjon 0 av SIN node (FOR-2019-09-30-1310 §2). Johann bekreftet (issue #149,
    /// full korpus-resveip, ETTER SNL/SSR-berikelsen i PR #97) at nøyaktig DENNE tillatelsen slapp
    /// gjennom et helt annet, uønsket mønster: et vanlig, ikke-egennavn ord som TILFELDIGVIS er første
    /// ord i SIN EGEN node/setning, RETT FØR et institusjonsord — "For tilsyn med at reglene
    /// overholdes, skal …" og "Konkret tilsyn kan gjennomføres når …" ga begge falske
    /// "virksomhet"-kandidater ("For tilsyn", "Konkret tilsyn"), av nøyaktig samme grunn som
    /// <see cref="ErSetningsstart"/>-vernet eksisterer i utgangspunktet: et institusjonsord
    /// rett etter er et sterkt signal på at INSTITUSJONSORDET er ekte, men sier INGENTING om hvorvidt
    /// ORDET FORAN det er et egennavn eller bare tilfeldigvis stor forbokstav ved en setningsåpning —
    /// nøyaktig den ambiguiteten <see cref="ErSetningsstart"/> allerede finnes for å luke ut andre steder
    /// i klassen. Ordet er her, til forskjell fra <see cref="AldriEgennavnOrd"/>s determinativer/pronomen
    /// (lukket ordklasse) OG docs/28s enumererte, men ufullstendige eksempelliste ("For tilsyn", "Ved
    /// tilsyn", "Konkret tilsyn" m.fl. — «Stedlig tilsyn», «Statlig tilsyn» er ÅPEN ordklasse, adjektiv),
    /// IKKE begrenset til en lukket, uttømmelig ordliste — se den forrige (nå fjernede) "GJENVÆRENDE
    /// begrensning"-kommentaren her, som eksplisitt flagget nettopp DENNE svakheten til Johann uten å
    /// fikse den. En ren posisjonsbasert sjekk (som her) løser BEGGE de konkrete, rapporterte eksemplene
    /// uten en ordliste i det hele tatt.
    /// </para>
    /// <para>
    /// <b>Dokumentert, akseptert recall-tap som følge av dette</b>: et EKTE flerords-institusjonsnavn
    /// som (som i FOR-2019-09-30-1310 §2) står bokstavelig som det ALLERFØRSTE i sin egen
    /// <c>RettskildeNode</c> — f.eks. "Østfold fylkeskommune: …" helt uten noen tekstlig liste-markør
    /// foran — fanges IKKE lenger av DETTE mønsteret (samme presisjon-foran-recall-avveining som resten
    /// av klassen). Bevisst, ikke stilltiende: flagget eksplisitt til Johann i PR-en for issue #149 — et
    /// slikt navn kan fortsatt fanges via en AKN-import som beholder selve liste-markøren i teksten (se
    /// <see cref="ErListePrefiksVedLinjestart"/>-grenen over, uendret), via det brede stor-bokstav-
    /// mønsteret hvis navnet også forekommer et annet, IKKE-setningsinnledende sted i korpuset, eller ved
    /// manuell gjennomgang.
    /// </para>
    /// </summary>
    private static bool ErFlerordsKontekstTillatt(string tekst, int index)
    {
        var i = index - 1;
        while (i >= 0 && char.IsWhiteSpace(tekst[i])) i--;
        if (i < 0) return false; // [Rettet, issue #149] absolutt tekststart — se metodekommentaren.
        if (tekst[i] is '.' or '!' or '?') return ErListePrefiksVedLinjestart(tekst, index);
        return true; // midt i en setning (ikke rett etter et setningsavsluttende tegn).
    }

    /// <summary>Er <paramref name="index"/> — etter at en evt. liste-markør er trukket fra — starten av
    /// SIN linje? Ser på teksten fra siste linjeskift (eller tekststart) og fram til <paramref name="index"/>,
    /// og krever at det ENTEN er tomt (rent linjeskift rett før) ELLER består av nøyaktig én kort
    /// bokstav-/tallmarkør + punktum + mellomrom (f.eks. "a. ", "12. ") — IKKE en vilkårlig lengre
    /// tekst som tilfeldigvis ender på et punktum (det ville vært en ekte setningsslutt, ikke en
    /// liste-markør).</summary>
    private static bool ErListePrefiksVedLinjestart(string tekst, int index)
    {
        var linjeStart = index;
        while (linjeStart > 0 && tekst[linjeStart - 1] != '\n') linjeStart--;
        var prefiks = tekst[linjeStart..index];
        return ListePrefiksMønster.IsMatch(prefiks);
    }

    private static readonly Regex ListePrefiksMønster = new(@"^\s*[\p{L}0-9]{1,3}\.\s+$");

    /// <summary>
    /// Skanner bakover fra <paramref name="index"/>, hopper over whitespace, og ser på det første
    /// ikke-whitespace-tegnet før det. Start av teksten ELLER et setningsavsluttende tegn (<c>. ! ?</c>)
    /// rett før → setningsstart. Ren tegnbasert heuristikk (ingen ekte språklig setningsparsing) —
    /// dokumentert begrensning: et paragraf-/leddnummer som "(1) " rett før treffet regnes IKKE som en
    /// setningsavslutning (parentesen er ikke i tegnlisten over), så "(1) Advokattilsynet utsteder …"
    /// telles som MIDT i en setning (ikke setningsstart) — et bevisst enkelt valg konsistent med at hele
    /// mekanismen er "ren tekstanalyse (regex)", ikke ekte NLP-setningsgrensededeksjon.
    /// </summary>
    private static bool ErSetningsstart(string tekst, int index)
    {
        var i = index - 1;
        while (i >= 0 && char.IsWhiteSpace(tekst[i])) i--;
        return i < 0 || tekst[i] is '.' or '!' or '?';
    }

    /// <summary>
    /// [Ny, konfidens-runden, 2026-09-09] Flytter kandidatens tegnposisjoner slik at de dekker den
    /// NYE teksten, når den nye teksten faktisk står i noden.
    ///
    /// <para>
    /// Hvorfor: sveipet fanget «Reguleringsmyndigheten» avkuttet — det fulle navnet i teksten er
    /// «Reguleringsmyndigheten for energi». Johann 2026-09-09: «At vi fanger "Reguleringsmyndigheten"
    /// og kan utvide det til "Reguleringsmyndigheten for energi" er jo nettopp et steg i veiviseren.»
    /// Uten denne flyttingen ville <see cref="OppdaterAsync"/> endret teksten men latt
    /// <see cref="NavnekandidatEntitet.StartOffset"/>/<see cref="NavnekandidatEntitet.EndOffset"/>
    /// stå igjen på de opprinnelige 22 tegnene — og taggen som lages ved godkjenning ville sitert
    /// «Reguleringsmyndigheten» mens navneformen het «Reguleringsmyndigheten for energi». En kjede
    /// som ikke stemmer med teksten den peker på er verre enn ingen kjede.
    /// </para>
    ///
    /// <para>
    /// <b>Hvilken forekomst?</b> Den som OVERLAPPER den gamle posisjonen, hvis noen gjør det — det er
    /// den saksbehandleren faktisk ser på i veiviseren. Ellers den NÆRMESTE, målt fra gammel
    /// startposisjon. Finnes den nye teksten ikke i noden i det hele tatt, står posisjonene urørt:
    /// da er dette ikke en utvidelse av et treff, men en retting av en skrivemåte som ikke står slik
    /// i loven (f.eks. «Matilsynet» → «Mattilsynet»), og for dem er navneformgrunn
    /// <c>'feilskriving'</c> mekanismen — ikke en flyttet posisjon. Ingen gjettet plassering.
    /// </para>
    /// </summary>
    private async Task ReankreTilNyTekstAsync(NavnekandidatEntitet kandidat, string nyTekst, CancellationToken ct)
    {
        var node = await db.RettskildeNoder.FirstOrDefaultAsync(
            n => n.RettskildeId == kandidat.RettskildeId && n.Eid == kandidat.NodeEid, ct);
        var tekst = node?.Tekst;
        if (string.IsNullOrEmpty(tekst)) return;

        var forekomster = new List<int>();
        for (var i = tekst.IndexOf(nyTekst, StringComparison.Ordinal); i >= 0;
             i = tekst.IndexOf(nyTekst, i + 1, StringComparison.Ordinal))
        {
            forekomster.Add(i);
        }
        if (forekomster.Count == 0) return;

        var overlappende = forekomster.FirstOrDefault(
            i => i < kandidat.EndOffset && i + nyTekst.Length > kandidat.StartOffset, -1);
        var valgt = overlappende >= 0
            ? overlappende
            : forekomster.OrderBy(i => Math.Abs(i - kandidat.StartOffset)).First();

        // [Rettet, orkestrator-verifisering, 2026-09-11] `ux_navnekandidater_rettskilde_node_start`
        // (RettskildeId, NodeEid, StartOffset) er unik — en utvidelse BAKOVER (f.eks. "Gauldal" →
        // "Midtre Gauldal") kan flytte StartOffset til NØYAKTIG posisjonen en ANNEN, separat kandidat
        // allerede står på (her: "Midtre" alene, fanget som eget stor-bokstav-treff av samme sveip).
        // Krasjet FØR denne rettingen med en rå 500 (DbUpdateException, ufanget) — bekreftet live med
        // nøyaktig dette eksempelet fra issuens egen «Gauldal»-illustrasjon.
        //
        // Den andre raden er nå strengt REDUNDANT (samme tekstforekomst, kun en kortere fangst av den)
        // — slett den i stedet for å la den henge igjen som en forvirrende dublett, MEN kun når den
        // fortsatt er "Venter" (ubehandlet, trygt å fjerne). En allerede "Godkjent"/"Avvist" rad har en
        // menneskelig beslutning bak seg som ikke skal viskes bort automatisk — da hopper vi i stedet
        // over selve flyttingen (kandidaten beholder sin gamle posisjon, samme "ingen gjettet
        // plassering"-holdning som når teksten ikke finnes i noden i det hele tatt).
        var kolliderende = await db.Navnekandidater.FirstOrDefaultAsync(
            k => k.Id != kandidat.Id && k.RettskildeId == kandidat.RettskildeId && k.NodeEid == kandidat.NodeEid
                 && k.StartOffset == valgt, ct);
        if (kolliderende is not null)
        {
            if (kolliderende.Status != "Venter") return; // ikke rør en behandlet rad — la posisjonen stå urørt.
            db.Navnekandidater.Remove(kolliderende);
        }

        kandidat.StartOffset = valgt;
        kandidat.EndOffset = valgt + nyTekst.Length;
    }

    /// <summary>
    /// [Ny, issue #203 pkt. 4] Upsert av korreksjonsregelen (<see cref="RettskildeId"/>,
    /// <paramref name="opprinneligTekst"/>) → <paramref name="korrigertTekst"/> — kalt fra
    /// <see cref="OppdaterAsync"/> HVER GANG en redigering faktisk endrer <c>ForeslattTekst</c>. Se
    /// <see cref="NavnekandidatKorreksjonEntitet"/> sin klassekommentar for HVORFOR (transparent,
    /// automatisk læring i stedet for manuell retting hver gang samme artefakt dukker opp igjen).
    /// <para>
    /// Kalles KUN her, aldri direkte fra API-laget — <see cref="OppdaterAsync"/> er den ENESTE veien
    /// <c>ForeslattTekst</c> kan endres på (utenom selve sveipets FØRSTEGANGS-opprettelse, som per
    /// definisjon ikke er en "endring"), så dette er det RETTE og eneste stedet en korreksjonsregel kan
    /// oppstå.
    /// </para>
    /// <para>
    /// <b>Upsert, ikke alltid-ny-rad</b>: retter en saksbehandler SAMME opprinnelige artefakt-tekst i
    /// SAMME rettskilde på nytt (f.eks. første gang til feil ny tekst, så korrigert igjen), oppdateres
    /// den EKSISTERENDE regelen i stedet for å opprette en duplikat som ville brutt den unike
    /// (RettskildeId, OpprinneligTekst)-indeksen.
    /// </para>
    /// <para>
    /// SaveChanges kalles IKKE her — <see cref="OppdaterAsync"/> gjør ett samlet
    /// <c>SaveChangesAsync</c> for hele redigeringen (tekst + evt. kategori + korreksjonsregel), samme
    /// "ett lagringskall per handling"-mønster som resten av tjenesten.
    /// </para>
    /// </summary>
    private async Task LagreKorreksjonAsync(
        Guid rettskildeId, string opprinneligTekst, string korrigertTekst, string endretAv, CancellationToken ct)
    {
        var eksisterende = await db.NavnekandidatKorreksjoner.FirstOrDefaultAsync(
            k => k.RettskildeId == rettskildeId && k.OpprinneligTekst == opprinneligTekst, ct);
        if (eksisterende is not null)
        {
            eksisterende.KorrigertTekst = korrigertTekst;
            eksisterende.SistEndretAv = endretAv;
            eksisterende.SistEndretTidspunkt = DateTimeOffset.UtcNow;
            return;
        }
        db.NavnekandidatKorreksjoner.Add(new NavnekandidatKorreksjonEntitet
        {
            Id = Guid.NewGuid(),
            RettskildeId = rettskildeId,
            OpprinneligTekst = opprinneligTekst,
            KorrigertTekst = korrigertTekst,
            OpprettetAv = endretAv,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
        });
    }

    /// <summary>
    /// [Ny, issue #203 pkt. 4] Finn hvor <paramref name="korrigertTekst"/> FAKTISK står i
    /// <paramref name="tekst"/>, nærmest/overlappende det opprinnelige regex-treffets posisjon — brukt
    /// av <see cref="SveipAsync"/>s fase 1 til å anvende en korreksjonsregel FØR materialisering. Samme
    /// "nærmeste/overlappende forekomst vinner, ellers uendret intervall"-logikk som
    /// <see cref="ReankreTilNyTekstAsync"/> (se den for hvorfor: en kort erstatningstekst som "Suldal
    /// kommune" kan forekomme flere steder i samme node-tekst, og treffet nærmest det RÅ regex-treffet
    /// er det treffet korreksjonen faktisk gjelder). Til forskjell fra <see cref="ReankreTilNyTekstAsync"/>
    /// er dette en REN funksjon (ingen DB/entitet) — <see cref="SveipAsync"/> har ikke opprettet noen
    /// <see cref="NavnekandidatEntitet"/> ennå på dette tidspunktet i fase 1.
    /// <para>
    /// Faller tilbake til det RÅ intervallet (<paramref name="raaStart"/>, <paramref name="raaLengde"/>)
    /// hvis korreksjonsteksten ikke finnes i noden i det hele tatt (f.eks. korreksjonen ble laget for en
    /// eldre versjon av teksten, siden reimportert) — ingen gjettet plassering.
    /// </para>
    /// </summary>
    private static (int Start, int Lengde) FinnKorrigertIntervall(
        string tekst, int raaStart, int raaLengde, string korrigertTekst)
    {
        var forekomster = new List<int>();
        for (var i = tekst.IndexOf(korrigertTekst, StringComparison.Ordinal); i >= 0;
             i = tekst.IndexOf(korrigertTekst, i + 1, StringComparison.Ordinal))
        {
            forekomster.Add(i);
        }
        if (forekomster.Count == 0) return (raaStart, raaLengde);

        var raaSlutt = raaStart + raaLengde;
        var overlappende = forekomster.FirstOrDefault(i => i < raaSlutt && i + korrigertTekst.Length > raaStart, -1);
        var valgt = overlappende >= 0 ? overlappende : forekomster.OrderBy(i => Math.Abs(i - raaStart)).First();
        return (valgt, korrigertTekst.Length);
    }

    /// <summary>Idempotent — samme (rettskilde, node, START-posisjon) gir samme rad tilbake i stedet
    /// for et duplikat, uansett status (samme mønster som <see cref="VirksomhetKandidatTjeneste.OpprettEllerFinnAsync"/>).
    /// <para>
    /// [ENDRET, konfidens-runden, 2026-09-09] Hadde tidligere en <c>initialStatus</c>-parameter som
    /// <see cref="SveipAsync"/> satte til <c>"Avvist"</c> når SNL/SSR ikke bekreftet navnet. Den er
    /// erstattet av <paramref name="konfidens"/>/<paramref name="konfidensGrunn"/>: raden opprettes
    /// ALLTID som <c>"Venter"</c>, og klassifiseringen uttrykkes som konfidens i stedet for som en
    /// avgjørelse. Se <see cref="NavnekandidatEntitet.Konfidens"/> for hvorfor — kort: automatisk
    /// avvisning skjulte reelle organer SNL ikke har artikler om.
    /// </para></summary>
    public async Task<NavnekandidatEntitet> OpprettEllerFinnAsync(
        string foreslattTekst, string kategori, Guid rettskildeId, string nodeEid, int startOffset, int endOffset,
        string opprettetAv, CancellationToken ct = default, string? oppdagelsesKilde = null,
        string? konfidens = null, string? konfidensGrunn = null)
    {
        var eksisterende = await db.Navnekandidater.FirstOrDefaultAsync(
            k => k.RettskildeId == rettskildeId && k.NodeEid == nodeEid && k.StartOffset == startOffset, ct);
        if (eksisterende is not null) return eksisterende;

        // [ENDRET, issue #310] Nodetyper.Kandidatkategorier (virksomhet, gruppe = uavklart, klasse, rolle, omrade).
        if (!Nodetyper.Kandidatkategorier.Contains(kategori))
        {
            throw new ArgumentException(
                $"Ukjent kategori '{kategori}'. Gyldige verdier: {string.Join(", ", Nodetyper.Kandidatkategorier)}.");
        }
        if (konfidens is not (null or "hoy" or "lav"))
        {
            throw new ArgumentException($"Ugyldig konfidens '{konfidens}'. Gyldige verdier: 'hoy', 'lav' (eller null). Ingen gjettet fallback.");
        }
        if (konfidensGrunn is not (null or "snl_treff" or "ssr_med_institusjonsord" or "ssr_uten_institusjonsord" or "ukjent_i_snl_og_ssr"))
        {
            throw new ArgumentException($"Ugyldig konfidensgrunn '{konfidensGrunn}'. Ingen gjettet fallback.");
        }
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

        var kandidat = new NavnekandidatEntitet
        {
            Id = Guid.NewGuid(),
            ForeslattTekst = foreslattTekst,
            Kategori = kategori,
            RettskildeId = rettskildeId,
            NodeEid = nodeEid,
            StartOffset = startOffset,
            EndOffset = endOffset,
            Status = "Venter",
            OpprettetAv = opprettetAv,
            OpprettetTidspunkt = DateTimeOffset.UtcNow,
            OppdagelsesKilde = oppdagelsesKilde,
            Konfidens = konfidens,
            KonfidensGrunn = konfidensGrunn,
        };
        db.Navnekandidater.Add(kandidat);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // [Rettet, kodegjennomgang 2026-08-30] Sjekk-så-sett mot en unik DB-indeks
            // (ux_navnekandidater_rettskilde_node_start) uten låsing — to overlappende sveip kan begge
            // passere FirstOrDefaultAsync-sjekken over før noen av dem committer. I stedet for en
            // ufanget 500 til klienten: den andre skriveren har allerede vunnet, hent OG returner DEN
            // raden — samme idempotente utfall som om sjekken over hadde funnet den først.
            db.Entry(kandidat).State = EntityState.Detached;
            var vantLopet = await db.Navnekandidater.FirstOrDefaultAsync(
                k => k.RettskildeId == rettskildeId && k.NodeEid == nodeEid && k.StartOffset == startOffset, ct);
            if (vantLopet is not null) return vantLopet;
            throw; // reelt uventet — verken vår rad eller en konkurrerende rad finnes, kast videre
        }
        return kandidat;
    }

    /// <summary>Full liste, valgfritt filtrert på status og/eller kategori. <paramref name="status"/> =
    /// <c>null</c> betyr ALLE statuser (samme eksplisitte "ingen stille standard"-mønster som
    /// <see cref="VirksomhetKandidatTjeneste.ListerAsync"/>).
    /// <paramref name="behandletAutomatisk"/> [Ny, 2026-09-04] — skiller "Avvist"-status i to reelt ulike
    /// ting (Johann: «Avvist er jo noe man aktivt gjør som person. Avvist (automatisk) er jo noe helt
    /// annet»): <c>true</c> = KUN rader ingen menneske har rørt (<see cref="NavnekandidatEntitet.BehandletAv"/>
    /// tom — SNL/SSR-klassifiseringen avviste den selv ved sveip, se <c>OpprettEllerFinnAsync</c>),
    /// <c>false</c> = KUN rader en saksbehandler faktisk avviste manuelt (BehandletAv satt), <c>null</c>
    /// (standard) = ingen filtrering på dette — uendret oppførsel. Meningsløs (men ufarlig, gir bare et
    /// tomt resultat) utenfor status="Avvist" — BehandletAv settes ALDRI ved Godkjenn (kun ved Avvis, se
    /// Godkjenn-/Avvis-handlerne), så en "Venter"/"Godkjent"-rad har uansett aldri BehandletAv=null vs.
    /// satt som et meningsfullt skille.</summary>
    /// <param name="konfidens">
    /// [Ny, konfidens-runden, 2026-09-09] <c>'hoy'</c>/<c>'lav'</c> filtrerer på
    /// <see cref="NavnekandidatEntitet.Konfidens"/>; <c>'ingen'</c> gir radene som ikke er klassifisert
    /// i det hele tatt (alle <c>'gruppe'</c>-kandidater, og rader fra før feltet fantes). <c>null</c> =
    /// ingen filtrering. Egen <c>'ingen'</c>-verdi fordi «ikke klassifisert» og «lav konfidens» er to
    /// forskjellige ting, og et NULL-filter ellers ikke kan uttrykkes i en spørrestreng.
    /// </param>
    /// <param name="oppdagelsesKilde">
    /// [Ny, issue #285 AC6, KI-oppdagelse-runden] Filtrerer på <see cref="NavnekandidatEntitet.OppdagelsesKilde"/>
    /// — <c>null</c> (default) = ingen filtrering. Lar UI-et vise en egen «KI-forslag»-fane for
    /// <see cref="KiFriSveipOppdagelsesKilde"/>, adskilt fra det deterministiske sveipets treff (issue
    /// #285: «vis disse i en egen fane/kø, IKKE blandet med menneske-opprettede rader uten markering»).
    /// </param>
    public Task<List<NavnekandidatEntitet>> ListerAsync(
        string? status = null, string? kategori = null, Guid? rettskildeId = null, bool? behandletAutomatisk = null,
        string? konfidens = null, CancellationToken ct = default, string? oppdagelsesKilde = null)
    {
        var spørring = db.Navnekandidater.AsQueryable();
        if (status is not null) spørring = spørring.Where(k => k.Status == status);
        if (kategori is not null) spørring = spørring.Where(k => k.Kategori == kategori);
        if (rettskildeId is not null) spørring = spørring.Where(k => k.RettskildeId == rettskildeId);
        if (oppdagelsesKilde is not null) spørring = spørring.Where(k => k.OppdagelsesKilde == oppdagelsesKilde);
        if (konfidens is not null)
        {
            spørring = konfidens == "ingen"
                ? spørring.Where(k => k.Konfidens == null)
                : spørring.Where(k => k.Konfidens == konfidens);
        }
        if (behandletAutomatisk is { } automatisk)
        {
            spørring = automatisk ? spørring.Where(k => k.BehandletAv == null) : spørring.Where(k => k.BehandletAv != null);
        }
        return spørring.OrderBy(k => k.RettskildeId).ThenBy(k => k.NodeEid).ThenBy(k => k.StartOffset).ToListAsync(ct);
    }

    /// <summary>
    /// Godkjenner kandidaten. Oppførsel avhenger av <see cref="NavnekandidatEntitet.Kategori"/> (se
    /// klassekommentaren på <see cref="NavnekandidatEntitet"/> for HVORFOR):
    /// <list type="bullet">
    /// <item><c>"gruppe"</c> — oppretter et EKTE gruppebegrep direkte
    /// (<see cref="VirksomhetsbegrepTjeneste.OpprettGruppebegrepAsync"/>, <c>Term</c>=<see cref="NavnekandidatEntitet.ForeslattTekst"/>,
    /// <c>LovkildeId</c>=kandidatens <see cref="NavnekandidatEntitet.RettskildeId"/>) — alt godkjenningen
    /// trenger er allerede kjent fra selve kandidaten. [Rettet, 2026-08-30] Sender også med
    /// <see cref="NavnekandidatEntitet.NodeEid"/> som gruppebegrepets <c>LovreferanseEid</c> — uten
    /// dette var det umulig å se, fra selve paragrafen, at gruppebegrepet stammer derfra (Johann
    /// observerte at «Statsforvalteren» ikke viste seg tagget i vergemålsforskriften § 19 ledd 1,
    /// der den faktisk ble funnet).</item>
    /// <item><c>"virksomhet"</c> — oppretter INGEN <see cref="BegrepEntitet"/>. Godkjenning her betyr
    /// kun "reelt navn, verdt å følge opp" — selve koblingen til en konkret <see cref="Virksomhet"/>
    /// (ny eller eksisterende) krever et menneske og skjer via den eksisterende
    /// navneform-tilleggsflyten i <c>VirksomhetDetalj.tsx</c>/<c>VirksomhetsbegrepTjeneste.OpprettVirksomhetsbegrepAsync</c>.</item>
    /// <item>[Ny, issue #203 pkt. 2] <c>"administrativ_inndeling"</c> — oppretter et EKTE begrep direkte,
    /// SAMME mønster som <c>"gruppe"</c> over (<see cref="VirksomhetsbegrepTjeneste.OpprettAdministrativInndelingAsync"/>,
    /// samme (Term, LovkildeId)-scoping, besluttet med Johann 2026-09-10).</item>
    /// </list>
    /// Hvis gruppebegrep-opprettelsen kaster (f.eks. en rad med samme (Term, LovkildeId) allerede finnes
    /// — <see cref="VirksomhetsbegrepTjeneste.OpprettGruppebegrepAsync"/> sitt eget "ingen gjettet
    /// fallback"-vern), forblir kandidatens status <c>"Venter"</c> og feilen forplantes uendret —
    /// samme "ikke sett status før den faktiske handlingen lyktes"-prinsipp som
    /// <see cref="VirksomhetKandidatTjeneste.GodkjennAsync"/>.
    /// <para>
    /// [Ny, 2026-09-03] Kun rader med <c>Status == "Venter"</c> kan godkjennes (uendret vern, se under)
    /// — en rad <see cref="SveipAsync"/> opprettet DIREKTE som <c>"Avvist"</c> (SNL/SSR bekreftet den
    /// ikke, se <see cref="KlassifiserAsync"/>) kan derfor IKKE godkjennes her uten videre. Dette er en
    /// reell, dokumentert begrensning (ingen "gjenåpne"-endepunkt finnes i denne runden) — en
    /// saksbehandler som er UENIG i en automatisk avvisning kan slette raden (<see cref="SlettAsync"/>,
    /// fungerer uansett status) og eventuelt legge navnet til manuelt via den eksisterende
    /// navneform-tilleggsflyten. Ikke løst her — utenfor denne restruktureringens scope.
    /// </para>
    /// <para>
    /// <b>[Ny, tekst-tagg-departement-eierskap, 2026-08-31] Ekte <see cref="TekstTaggEntitet"/> for
    /// BEGGE kategorier:</b> Johanns eksplisitte designvalg — et gruppebegrep/navneform funnet her er
    /// delt/nasjonalt (ingen eiende virksomhet på selve <see cref="BegrepEntitet"/>), men
    /// <see cref="TekstTaggEntitet.VirksomhetId"/> er ikke-nullbar ("en tagg er alltid en virksomhets
    /// eget arbeidsprodukt"). Løsningen: opprett taggen med <see cref="TekstTaggEntitet.VirksomhetId"/>
    /// = virksomheten til rettskildens <see cref="RettskildeEntitet.AnsvarligDepartement"/> ("det eies
    /// av ansvarlig departement [...] men det skal jo være mulig å se taggene allikevel — opprett
    /// disse med virksomheten til departementet"). <see cref="TekstTaggEntitet.RefId"/> settes til det
    /// NYE gruppebegrepets id for <c>"gruppe"</c> (samme <c>Kind="begrep"</c>-mønster som
    /// <see cref="VirksomhetKandidatTjeneste.GodkjennAsync"/> allerede bruker for navneform-treff), og
    /// forblir <c>null</c> for <c>"virksomhet"</c> (INGEN Begrep-rad opprettes for den kategorien i det
    /// hele tatt her — "ingen gjettet fallback": ingen fabrikert id å peke på). Se
    /// <see cref="OpprettDepartementTaggHvisMuligAsync"/> for selve implementasjonen, inkl. når INGEN
    /// tagg opprettes (ukjent/uoppløsbart departement — en reell, dokumentert begrensning, ikke noe å
    /// arbeide rundt). Denne siden-effekten kan ALDRI hindre selve godkjenningen: en stale
    /// node/tekstposisjon (rettskilden endret siden sveipet) degraderer til "ingen tagg", ikke en kastet
    /// feil — til forskjell fra <see cref="VirksomhetKandidatTjeneste.GodkjennAsync"/>, der taggen ER
    /// selve hovedformålet med godkjenningen.
    /// </para>
    /// </summary>
    /// <param name="nodetype">
    /// [Ny, issue #310 «nodetype-akse»] <c>klasse</c>/<c>rolle</c>/<c>omrade</c> — saksbehandlerens valg
    /// av hva slags begrep kandidaten blir. PÅKREVD for en <c>"gruppe"</c>-kandidat (= uavklart type);
    /// valgfri når kandidaten alt har en nodetype (KI-forslag, SSR-område, eller satt i listen), og
    /// overstyrer den da. <c>null</c> + <c>"virksomhet"</c> = uendret virksomhet-oppførsel.
    /// </param>
    public async Task<NavnekandidatEntitet?> GodkjennAsync(
        Guid id, string behandletAv, CancellationToken ct = default, string? nodetype = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        if (kandidat.Status != "Venter")
        {
            throw new ArgumentException(
                $"Kandidaten har status '{kandidat.Status}' — kan kun godkjenne kandidater med status 'Venter'.");
        }

        Guid? refIdForTagg = null;
        // [ENDRET, issue #310] Én gren for alle begrep med gruppefunksjon (var: "gruppe" og
        // "administrativ_inndeling" som to parallelle grener). Nodetypen avklares FØRST — en "gruppe"-
        // kandidat uten valgt nodetype kastes, kandidaten forblir "Venter" (ingen gjettet type).
        if (nodetype is not null || kandidat.Kategori != "virksomhet")
        {
            var type = await AvklarNodetypeAsync(kandidat, nodetype, behandletAv, ct);
            var begrep = await virksomhetsbegrep.OpprettGruppebegrepAsync(
                type, kandidat.RettskildeId, kandidat.ForeslattTekst, behandletAv, kandidat.NodeEid, ct);
            refIdForTagg = begrep.Id;
        }
        // "virksomhet": ingen Begrep-entitet opprettes her — se metodekommentaren.

        await OpprettDepartementTaggHvisMuligAsync(kandidat, refIdForTagg, behandletAv, ct);

        kandidat.Status = "Godkjent";
        kandidat.BehandletAv = behandletAv;
        kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return kandidat;
    }

    /// <summary>
    /// [Ny, issue #310 «nodetype-akse», 2026-10-07] Avgjør hvilken nodetype (klasse/rolle/omrade) en
    /// kandidat skal bli begrep som. En eksplisitt <paramref name="nodetype"/> (menneskets valg) vinner og
    /// skrives inn på kandidaten via <see cref="OmkategoriserVentendeAsync"/> — samme mekanisme som
    /// «Behandle gruppen» sin <c>tilKategori</c>, slik at kandidatraden viser hva den faktisk ble. Uten
    /// eksplisitt valg brukes kandidatens egen kategori, men BARE hvis den alt er en nodetype — en
    /// <c>"gruppe"</c>-kandidat er en generisk aktøromtale der sveipet ikke vet typen, og den gjettes ikke.
    /// </summary>
    private async Task<string> AvklarNodetypeAsync(
        NavnekandidatEntitet kandidat, string? nodetype, string behandletAv, CancellationToken ct)
    {
        if (nodetype is not null)
        {
            if (!Nodetyper.ErValgbar(nodetype))
            {
                throw new ArgumentException(
                    $"Ugyldig nodetype '{nodetype}'. Gyldige verdier: {string.Join(", ", Nodetyper.Valgbare)}. "
                    + "Ingen gjettet fallback.");
            }
            await OmkategoriserVentendeAsync(kandidat.Id, nodetype, behandletAv, ct);
        }
        if (!Nodetyper.ErValgbar(kandidat.Kategori))
        {
            throw new ArgumentException(kandidat.Kategori == Nodetyper.Gruppe
                ? "Kandidaten er en generisk aktøromtale uten avklart nodetype. Velg klasse, rolle eller "
                  + "område (issue #310) — typen gjettes ikke."
                : $"Kandidaten har kategori '{kandidat.Kategori}' — kun klasse, rolle og område kan bli et "
                  + "begrep her. Bruk virksomhet-veien for 'virksomhet'.");
        }
        return kandidat.Kategori;
    }

    /// <summary>
    /// Oppretter den faktiske <see cref="TekstTaggEntitet"/>-forekomsten for en godkjent kandidat, eid
    /// av virksomheten til rettskildens <see cref="RettskildeEntitet.AnsvarligDepartement"/> — se
    /// <see cref="GodkjennAsync"/> sin metodekommentar for designvalget. Oppretter INGEN tagg (returnerer
    /// stille) hvis:
    /// <list type="bullet">
    /// <item>rettskilden ikke har noe kjent <see cref="RettskildeEntitet.AnsvarligDepartement"/>, ELLER</item>
    /// <item>departementstrengen ikke løser til noen ekte <see cref="Virksomhet"/>-rad
    /// (<see cref="VirksomhetOppslagTjeneste.FinnVirksomhetIdForNavnAsync"/> — gjenbrukt, ikke duplisert,
    /// samme mekanisme som <c>RettskildeRepository</c> bruker for "Ansvarlig for"-visningen), ELLER</item>
    /// <item>noden/tekstintervallet ikke lenger er gyldig (rettskilden endret siden sveipet) — degraderer
    /// til "ingen tagg" i stedet for å kaste, se <see cref="GodkjennAsync"/>s kommentar for hvorfor.</item>
    /// </list>
    /// <paramref name="refId"/> kobles inn via <see cref="TekstTaggTjeneste.KobleTilEntitetAsync"/> KUN
    /// når den er satt (kun for <c>"gruppe"</c> — se <see cref="GodkjennAsync"/>); for <c>"virksomhet"</c>
    /// opprettes taggen med <c>RefId=null</c>, samme "ubundet inntil videre"-tilstand som
    /// <see cref="TekstTaggTjeneste.OpprettAsync"/> selv dokumenterer.
    /// </summary>
    /// <remarks>[ENDRET, #440 PR 2] <c>internal</c> og returnerer taggen (eller null), så aktørkøens godkjenning kan bruke samme vei og
    /// telle i kvitteringen.</remarks>
    internal async Task<TekstTaggEntitet?> OpprettDepartementTaggHvisMuligAsync(
        NavnekandidatEntitet kandidat, Guid? refId, string behandletAv, CancellationToken ct)
    {
        var ansvarligDepartementer = await db.Rettskilder
            .Where(r => r.Id == kandidat.RettskildeId)
            .Select(r => r.AnsvarligDepartement)
            .FirstOrDefaultAsync(ct);
        if (ansvarligDepartementer is null) return null; // ukjent departement — ingen gjettet fallback.

        // [ENDRET, fler-verdi-departement, 2026-09-04] En rettskilde kan ha FLERE ansvarlige
        // departementer (delt ansvar) — taggen kan bare eies av ÉN virksomhet (TekstTaggEntitet.VirksomhetId
        // er ikke-nullbar, ikke en liste), så det FØRSTE departementet i kildens egen rekkefølge som
        // faktisk løser til en ekte Virksomhet velges. Ikke "gjettet" i §3.3-forstand: dette er et bevisst,
        // dokumentert valg av "primær eier" for et allerede eksisterende én-eier-konsept, ikke en antagelse
        // om SELVE departementstilhørigheten. Se TekstTaggTjeneste.ListerForAsync for lese-siden, som i
        // stedet viser taggen for ALLE departementenes virksomheter (ikke bare denne ene).
        Guid? departementVirksomhetId = null;
        foreach (var departement in ansvarligDepartementer)
        {
            departementVirksomhetId = await virksomhetOppslag.FinnVirksomhetIdForNavnAsync(departement);
            if (departementVirksomhetId is not null) break;
        }
        if (departementVirksomhetId is null) return null; // uoppløsbart departement (ingen av dem) — ingen gjettet fallback.

        var node = await db.RettskildeNoder.FirstOrDefaultAsync(
            n => n.RettskildeId == kandidat.RettskildeId && n.Eid == kandidat.NodeEid, ct);
        var tekst = node?.Tekst;
        if (tekst is null
            || kandidat.StartOffset < 0 || kandidat.EndOffset > tekst.Length || kandidat.EndOffset <= kandidat.StartOffset)
        {
            // Noden finnes ikke lenger, eller intervallet er ikke lenger gyldig (rettskilden er
            // reimportert/endret siden sveipet) — degraderer til "ingen tagg" i stedet for å kaste, se
            // GodkjennAsync sin metodekommentar for hvorfor dette IKKE skal hindre selve godkjenningen.
            return null;
        }

        // Samme 30-tegns kontekstvindu som VirksomhetKandidatTjeneste.GodkjennAsync og klienten
        // (RettskildeDetalj.tsx sin manuelle tagging) bruker for QuotePrefix/QuoteSuffix.
        const int kontekstLengde = 30;
        var quoteExact = tekst[kandidat.StartOffset..kandidat.EndOffset];
        var quotePrefix = tekst[Math.Max(0, kandidat.StartOffset - kontekstLengde)..kandidat.StartOffset];
        var quoteSuffix = tekst[kandidat.EndOffset..Math.Min(tekst.Length, kandidat.EndOffset + kontekstLengde)];

        var tagg = await tekstTaggTjeneste.OpprettAsync(
            kandidat.RettskildeId, departementVirksomhetId.Value, behandletAv, kandidat.NodeEid,
            kandidat.StartOffset, kandidat.EndOffset, quotePrefix, quoteExact, quoteSuffix, "begrep", ct, TaggKilder.Manuell);
        if (tagg is null) return null; // racy sletting av node mellom sjekkene over — samme "degrader" som over.

        if (refId is not null)
        {
            await tekstTaggTjeneste.KobleTilEntitetAsync(tagg.Id, refId.Value, behandletAv, ct);
        }
        return tagg;
    }

    /// <summary>
    /// [Ny, issue #299 AC3/AC4] «Behandle gruppen» — for <c>NavnekandidaterListe.tsx</c> sin nye
    /// grupperte visning (issue #299): N kandidater med nøyaktig samme <c>ForeslattTekst</c> skal dele
    /// SAMME utfall, ikke behandles én og én. For <c>"gruppe"</c>/<c>"administrativ_inndeling"</c> betyr
    /// det «ett begrep-opprettelse/kobling, N tagger» (AC3) — stikk MOTSATT av å kalle
    /// <see cref="GodkjennAsync"/> N ganger (slik det eksisterende <c>/godkjenn-batch</c> gjør, se
    /// <c>Program.cs</c>): <see cref="VirksomhetsbegrepTjeneste.OpprettGruppebegrepAsync"/> KASTER på
    /// eksakt duplikat (samme <c>Term</c>+<c>LovkildeId</c>) — riktig vern mot et UTILSIKTET duplikat et
    /// annet sted, men feil her, der duplikatet er selve POENGET (gruppen er per definisjon samme tekst),
    /// og kandidat 2..N ville feilet.
    /// <para>
    /// Begrepet caches i <paramref name="ider"/>-løkken, PER DISTINKT <c>RettskildeId</c> når
    /// <paramref name="fast"/> er <c>false</c> (lovspesifikt — identiteten inkluderer loven, så en gruppe
    /// som strekker seg over FLERE lover får én delt rad PER lov, se
    /// <see cref="VirksomhetsbegrepTjeneste.OpprettEllerGjenbrukGruppebegrepAsync"/>), eller ÉN gang totalt
    /// når <paramref name="fast"/> er <c>true</c> (fast/nasjonalt, issue #298 — identiteten er kun Term,
    /// se <see cref="VirksomhetsbegrepTjeneste.OpprettEllerGjenbrukFastGruppebegrepAsync"/>).
    /// </para>
    /// <para>
    /// Samme "N kall, ett resultat med per-rad ok/feil"-form som <c>/godkjenn-batch</c>/<c>/avvis-batch</c>
    /// (se <see cref="NavnekandidatGruppeBatchRad"/>) — men hver rad gjør her det
    /// <see cref="GodkjennAsync"/> gjør for <c>"gruppe"</c>/<c>"administrativ_inndeling"</c>, MOT et
    /// forhåndsresolvert (ikke selv-opprettet) begrep. <c>"virksomhet"</c>-kandidater hører IKKE hjemme
    /// her — se <see cref="KoblTilVirksomhetAsync"/> og den tilsvarende
    /// <c>/kobl-til-virksomhet-batch</c>-endepunktet i stedet (samme valgte/opprettede virksomhet for ALLE
    /// radene, men ingen delt-opprettelse-cache trengs der: navneform-gjenbruket i
    /// <see cref="LukkKjedenMotVirksomhetAsync"/> er alt idempotent per (Term, VirksomhetId)).
    /// </para>
    /// </summary>
    /// <param name="tilKategori">
    /// [Ny, issue #299 etter Johanns nettlesertest] <c>null</c> = bruk hver rads EGEN kategori (som før).
    /// Satt (<c>"gruppe"</c>/<c>"administrativ_inndeling"</c>) = saksbehandleren har eksplisitt avgjort at
    /// HELE gruppen skal behandles som denne kategorien, og rader med en annen kategori omkategoriseres
    /// først via <see cref="OmkategoriserVentendeAsync"/> (KI-klassifiseringen er ustabil på samme tekst,
    /// så en gruppe er ofte blandet gruppe/virksomhet). Aldri en stille sammenslåing: kalleren (dialogen)
    /// viser antall per kategori og hvor mange som endres.
    /// </param>
    public async Task<IReadOnlyList<NavnekandidatGruppeBatchRad>> GodkjennGruppeBatchAsync(
        IReadOnlyList<Guid> ider, bool fast, string behandletAv, string? tilKategori = null,
        CancellationToken ct = default)
    {
        // [ENDRET, issue #310] tilKategori er nå en NODETYPE (klasse/rolle/omrade) — 'gruppe' og
        // 'administrativ_inndeling' er ikke lenger noe man kan godkjenne SOM.
        if (tilKategori is not null && !Nodetyper.ErValgbar(tilKategori))
        {
            throw new ArgumentException(
                $"Ugyldig tilKategori '{tilKategori}' — kun {string.Join(", ", Nodetyper.Valgbare)} "
                + "(bruk /kobl-til-virksomhet-batch for virksomhet).");
        }
        var rader = new List<NavnekandidatGruppeBatchRad>();
        // Nøkkel: fast ? Guid.Empty (ÉN delt rad totalt) : kandidatens egen RettskildeId (én delt rad PER lov).
        var begrepCache = new Dictionary<Guid, Guid>();

        foreach (var id in ider)
        {
            try
            {
                var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
                if (kandidat is null)
                {
                    rader.Add(new NavnekandidatGruppeBatchRad(id, false, $"Ingen kandidat med id '{id}'.", null));
                    continue;
                }
                if (tilKategori is not null && kandidat.Kategori != tilKategori)
                {
                    await OmkategoriserVentendeAsync(id, tilKategori, behandletAv, ct);
                }
                // [ENDRET, issue #310] Kun kandidater med avklart nodetype. En "gruppe"-kandidat (uavklart)
                // gir en feilrad med beskjed om å velge type — «Behandle gruppen» sender tilKategori for det.
                // Den gamle sperren «administrativ inndeling støtter ikke fast» er fjernet: issue #310 sier
                // at den faste og den lovspesifikke identiteten fra #298 gjelder alle tre typene.
                if (!Nodetyper.ErValgbar(kandidat.Kategori))
                {
                    rader.Add(new NavnekandidatGruppeBatchRad(id, false,
                        kandidat.Kategori == Nodetyper.Gruppe
                            ? "Kandidaten har uavklart nodetype ('gruppe') — velg klasse, rolle eller område for gruppen."
                            : $"Kandidaten har kategori '{kandidat.Kategori}' — kun klasse/rolle/område kan behandles "
                              + "med denne gruppehandlingen. Bruk /kobl-til-virksomhet-batch for 'virksomhet'.",
                        null));
                    continue;
                }
                if (kandidat.Status != "Venter")
                {
                    rader.Add(new NavnekandidatGruppeBatchRad(id, false,
                        $"Kandidaten har status '{kandidat.Status}' — kan kun godkjenne kandidater med status 'Venter'.",
                        null));
                    continue;
                }

                var cacheNokkel = fast ? Guid.Empty : kandidat.RettskildeId;
                if (!begrepCache.TryGetValue(cacheNokkel, out var begrepId))
                {
                    BegrepEntitet begrep;
                    if (fast)
                    {
                        (begrep, _) = await virksomhetsbegrep.OpprettEllerGjenbrukFastGruppebegrepAsync(
                            kandidat.Kategori, kandidat.ForeslattTekst, behandletAv, kandidat.NodeEid, ct);
                    }
                    else
                    {
                        (begrep, _) = await virksomhetsbegrep.OpprettEllerGjenbrukGruppebegrepAsync(
                            kandidat.Kategori, kandidat.RettskildeId, kandidat.ForeslattTekst, behandletAv, kandidat.NodeEid, ct);
                    }
                    begrepId = begrep.Id;
                    begrepCache[cacheNokkel] = begrepId;
                }

                // Samme to steg som GodkjennAsync sin hale (departement-tagg + status), MOT det delte,
                // forhåndsresolverte begrepet i stedet for et selv-opprettet ett.
                await OpprettDepartementTaggHvisMuligAsync(kandidat, begrepId, behandletAv, ct);
                kandidat.Status = "Godkjent";
                kandidat.BehandletAv = behandletAv;
                kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
                rader.Add(new NavnekandidatGruppeBatchRad(id, true, null, kandidat));
            }
            catch (ArgumentException ex)
            {
                rader.Add(new NavnekandidatGruppeBatchRad(id, false, ex.Message, null));
            }
        }
        return rader;
    }

    /// <summary>
    /// [Ny, issue #299 etter Johanns nettlesertest] Eksplisitt omkategorisering av en VENTENDE kandidat
    /// som del av «Behandle gruppen» — tynn innpakning av <see cref="OppdaterAsync"/>, som alt støtter
    /// kategoriendring (samme validering av gyldige kategorier). Nekter rader som ikke er <c>"Venter"</c>
    /// (en allerede behandlet rad har fått sine følge-entiteter, og kategorien skal ikke skrives om i
    /// ettertid), og rører ALDRI <c>ForeslattTekst</c>. Kastes som <see cref="ArgumentException"/> så
    /// batch-løkkene rapporterer en feilrad i stedet for å avbryte hele batchen.
    /// </summary>
    public async Task OmkategoriserVentendeAsync(Guid id, string kategori, string behandletAv, CancellationToken ct = default)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null || kandidat.Kategori == kategori) return;
        if (kandidat.Status != "Venter")
        {
            throw new ArgumentException(
                $"Kandidaten har status '{kandidat.Status}' — kan kun omkategorisere kandidater med status 'Venter'.");
        }
        await OppdaterAsync(id, null, kategori, behandletAv, ct);
    }

    public async Task<NavnekandidatEntitet?> AvvisAsync(Guid id, string behandletAv, CancellationToken ct = default, string? begrunnelse = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        if (kandidat.Status != "Venter")
        {
            throw new ArgumentException(
                $"Kandidaten har status '{kandidat.Status}' — kan kun avvise kandidater med status 'Venter'.");
        }
        kandidat.Status = "Avvist";
        // [Ny, issue #385 AC7] «Ikke en aktør» avvises med begrunnelse; raden slettes ikke.
        kandidat.AvvisningBegrunnelse = string.IsNullOrWhiteSpace(begrunnelse) ? null : begrunnelse.Trim();
        kandidat.BehandletAv = behandletAv;
        kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return kandidat;
    }

    /// <summary>
    /// [Ny, navnekandidat-wizard-runden, 2026-09-07] ÉN kandidatrad, uansett status. Wizarden er en
    /// egen, dypt lenkbar side (<c>/navnekandidater/:id/behandle</c>) — uten dette måtte den hentet
    /// HELE køen (~3990 rader) og lett etter én id klientside.
    /// </summary>
    public Task<NavnekandidatEntitet?> FinnAsync(Guid id, CancellationToken ct = default) =>
        db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);

    /// <summary>
    /// [Ny, navnekandidat-wizard-runden, 2026-09-07] Retter en kandidatrads <c>ForeslattTekst</c>
    /// og/eller <c>Kategori</c> — steg 1 i wizarden («Er teksten riktig?»).
    /// <para>
    /// Dette finnes UTELUKKENDE for REGEX-ARTEFAKTER: treff der sveipets mønster har limt med seg
    /// tegn som ikke hører til navnet, f.eks. «Ø Suldal kommune» der en ledende «Ø» kommer fra en
    /// koordinat i teksten rett foran. Da er teksten FEIL og skal rettes.
    /// </para>
    /// <para>
    /// Det er IKKE mekanismen for et LEGITIMT navn som faktisk står slik i lovteksten («Suldal»,
    /// «Matilsynet», «Arkivverket») — de skal beholdes ordrett som navneform og i stedet forklares
    /// med <see cref="BegrepEntitet.Navneformgrunn"/> (`'kortform'`/`'feilskriving'`/`'utgatt'`).
    /// To ulike problemer, to ulike mekanismer — ikke bland dem.
    /// </para>
    /// <para>
    /// Virker UANSETT status (til forskjell fra <see cref="GodkjennAsync"/>/<see cref="AvvisAsync"/>,
    /// som krever <c>"Venter"</c>), og setter status TILBAKE til <c>"Venter"</c> hvis raden var
    /// <c>"Avvist"</c> — Johanns eksplisitt avklarte valg (issue #203 punkt 1): en rad som ble
    /// (typisk automatisk) avvist fordi den forvanskede teksten ikke ga SNL/SSR-treff, skal kunne
    /// behandles på nytt når teksten er rettet. Dette er den ENESTE veien tilbake fra <c>"Avvist"</c>
    /// til <c>"Venter"</c> i systemet; <see cref="GodkjennAsync"/> sin metodekommentar dokumenterer at
    /// det tidligere ikke fantes noen.
    /// </para>
    /// <para>
    /// En <c>"Godkjent"</c> rad beholder BEVISST sin status ved en tekstretting — den har allerede
    /// fått sine følge-entiteter (gruppebegrep/navneform/tagg), og å stille sette den tilbake til
    /// <c>"Venter"</c> ville skjult at de fortsatt finnes. Ingen gjettet opprydding.
    /// </para>
    /// </summary>
    /// <param name="foreslattTekst">Ny tekst, eller <c>null</c> for å la den stå uendret.</param>
    /// <param name="kategori">Ny kategori (`'virksomhet'`/`'gruppe'`), eller <c>null</c> for uendret.</param>
    public async Task<NavnekandidatEntitet?> OppdaterAsync(
        Guid id, string? foreslattTekst, string? kategori, string behandletAv, CancellationToken ct = default)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;

        if (foreslattTekst is not null)
        {
            if (string.IsNullOrWhiteSpace(foreslattTekst))
            {
                throw new ArgumentException("Foreslått tekst kan ikke være tom. Ingen gjettet fallback.");
            }
            var ny = foreslattTekst.Trim();
            if (ny != kandidat.ForeslattTekst)
            {
                // [Ny, issue #203 pkt. 4] Lagre korreksjonsregelen FØR selve teksten skrives over — se
                // LagreKorreksjonAsync sin kommentar. kandidat.ForeslattTekst er her fortsatt den GAMLE
                // (rå, evt. artefakt-fylte) teksten, nøyaktig det vi vil huske "peker på" den nye.
                await LagreKorreksjonAsync(kandidat.RettskildeId, kandidat.ForeslattTekst, ny, behandletAv, ct);
                await ReankreTilNyTekstAsync(kandidat, ny, ct);
            }
            kandidat.ForeslattTekst = ny;
        }

        if (kategori is not null)
        {
            // [ENDRET, issue #310] Nodetyper.Kandidatkategorier.
            if (!Nodetyper.Kandidatkategorier.Contains(kategori))
            {
                throw new ArgumentException(
                    $"Ugyldig kategori '{kategori}'. Gyldige verdier: {string.Join(", ", Nodetyper.Kandidatkategorier)}. "
                    + "Ingen gjettet fallback.");
            }
            kandidat.Kategori = kategori;
        }

        // Avvist -> Venter (issue #203 pkt. 1). "Godkjent" beholder sin status, se metodekommentaren.
        if (kandidat.Status == "Avvist")
        {
            kandidat.Status = "Venter";
            kandidat.BehandletAv = null;
            kandidat.BehandletTidspunkt = null;
        }

        await db.SaveChangesAsync(ct);
        return kandidat;
    }

    /// <summary>
    /// [Ny, navnekandidat-wizard-runden, 2026-09-07] LUKKER KJEDEN for en <c>"virksomhet"</c>-kandidat:
    /// oppretter/gjenbruker navneformen, setter kandidaten til <c>"Godkjent"</c>, og sørger for at
    /// <see cref="TekstTaggEntitet"/>-en for forekomsten faktisk PEKER på virksomheten.
    /// <para>
    /// Før denne runden endte <see cref="GodkjennAsync"/> for <c>"virksomhet"</c> i en blindvei: en
    /// tagg ble opprettet med <see cref="TekstTaggEntitet.RefId"/> = <c>null</c> og ble ALDRI koblet,
    /// og «Finn/opprett virksomhet»-lenken forsvant så snart status ikke var <c>"Venter"</c> lenger.
    /// </para>
    /// <para>
    /// <b>Gjenbruker en eksisterende UBUNDET tagg</b> (<c>RefId == null</c>) på nøyaktig samme
    /// posisjon hvis en tidligere <see cref="GodkjennAsync"/> alt har laget en — den får da
    /// <c>Kind</c> endret til <c>"virksomhet"</c> og <c>RefId</c> satt, i stedet for at en ny,
    /// overlappende tagg opprettes ved siden av den gamle.
    /// </para>
    /// <para>
    /// <b>[ENDRET — navneform-kjede-runden, 2026-09-08] Taggen peker nå på NAVNEFORMEN.</b>
    /// Kommentaren her sa tidligere at taggen peker på VIRKSOMHETEN, og at kjeden
    /// tagg → navneform → grunn likevel var «gjenfinnbar» fordi <c>QuoteExact</c> er navneformens
    /// <c>Term</c>. Johann så resultatet live og avviste nettopp det: mellomleddet var ikke synlig, og
    /// det gjenfinnbare oppslaget er dessuten tvetydig ved SYNONYMER (flere navneformer på samme
    /// virksomhet). Nå settes <see cref="TekstTaggEntitet.RefId"/> til navneformens id — se det feltets
    /// kommentar for hele begrunnelsen, og for hvorfor <c>Kind</c> fortsatt heter <c>"virksomhet"</c>
    /// (det er tagg-LAGETS navn, ikke en påstand om referansemålets tabell).
    /// </para>
    /// <para>
    /// Dette er samtidig en tilbakevending til 2026-08-22-valget om å peke mot navneform-RADEN — men
    /// UTEN å gi opp det eget virksomhet-laget #204 innførte, som var hele grunnen til at det valget
    /// ble forlatt. Begge behovene er dekket samtidig: eget lag (<c>Kind</c>) og navneform som mål
    /// (<c>RefId</c>).
    /// </para>
    /// </summary>
    public async Task<NavnekandidatKoblingResultat?> KoblTilVirksomhetAsync(
        Guid id, Guid virksomhetId, string? navneformgrunn, string behandletAv, CancellationToken ct = default,
        Veivisergrunnlag? veiviser = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        if (kandidat.Kategori != "virksomhet")
        {
            throw new ArgumentException(
                $"Kandidaten har kategori '{kandidat.Kategori}' — kun 'virksomhet'-kandidater kan kobles til en virksomhet. "
                + "Bruk godkjenn-veien for 'gruppe'.");
        }
        // BEVISST ingen status-sperre her (til forskjell fra GodkjennAsync/AvvisAsync, som krever
        // "Venter"): en rad som ALLEREDE er "Godkjent" via den gamle veien er nettopp den som står
        // fast i blindveien med en ubundet tagg — å nekte den her ville gjort de eksisterende,
        // halvbehandlede radene umulige å redde, som er hele poenget med denne runden. Kallet er
        // idempotent (se OpprettEllerKobleVirksomhetTaggAsync), så en gjentakelse er ufarlig.
        await ValiderVeiviserAsync(veiviser, ct);
        return await LukkKjedenMotVirksomhetAsync(kandidat, virksomhetId, navneformgrunn, behandletAv, ct, veiviser);
    }

    /// <summary>
    /// [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] LUKKER KJEDEN for en
    /// <c>"virksomhet"</c>-kandidat som er navngitt som MEDLEM av et eksisterende gruppebegrep — den
    /// veien wizarden tidligere eksplisitt sa til saksbehandleren at ikke var bygget.
    /// <para>
    /// Gjør ALT <see cref="KoblTilVirksomhetAsync"/> gjør (navneform med grunn, status
    /// <c>"Godkjent"</c>, en <see cref="TekstTaggEntitet"/> med <c>Kind="virksomhet"</c> som peker på
    /// virksomheten) — det er nøyaktig samme private
    /// <see cref="LukkKjedenMotVirksomhetAsync"/> som kjøres, ikke en parallell kopi — OG i tillegg en
    /// tildelingskant (<see cref="StrukturkantTjeneste.OpprettTildelingAsync"/> — M, eller I hvis begrepet er en
    /// rolle; før #311 en myndighetstildeling) som knytter virksomheten til gruppebegrepet, hjemlet i
    /// KANDIDATENS EGEN rettskilde. At hjemmelen er kandidatens egen rettskilde er selve poenget:
    /// det er forskriften der navnet står som navngir medlemskapet, ikke loven som definerte gruppen
    /// (issue #164 sitt «gruppe av gruppe»-skille).
    /// </para>
    /// <para>
    /// <b>Rekkefølgen er bevisst:</b> myndighetstildelingen opprettes FØRST. Feiler den (ukjent
    /// gruppebegrep, en node-eId som ikke finnes), er INGENTING endret — kandidaten står fortsatt
    /// ubehandlet og kan forsøkes på nytt. Motsatt rekkefølge ville etterlatt en godkjent kandidat med
    /// navneform og tagg, men uten det medlemskapet som var hele hensikten, og saksbehandleren ville
    /// ikke lenger hatt en «Venter»-rad å gå tilbake til.
    /// </para>
    /// <para>
    /// <b>Idempotent</b> som <see cref="KoblTilVirksomhetAsync"/>: finnes tildelingen allerede for
    /// samme (gruppe, virksomhet, hjemmel), gjenbrukes den i stedet for at en duplikat legges inn —
    /// sjekken står her (og ikke bare i <see cref="StrukturkantTjeneste.OpprettAsync"/>s idempotens, som også
    /// sammenligner avgrensning) for å beholde den gamle regelen: samme par + hjemmel = samme tildeling.
    /// </para>
    /// </summary>
    public async Task<NavnekandidatGruppemedlemskapResultat?> KoblTilGruppemedlemskapAsync(
        Guid id, Guid virksomhetId, Guid gruppeBegrepId, string? navneformgrunn, string behandletAv,
        CancellationToken ct = default, Veivisergrunnlag? veiviser = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        if (kandidat.Kategori != "virksomhet")
        {
            throw new ArgumentException(
                $"Kandidaten har kategori '{kandidat.Kategori}' — kun 'virksomhet'-kandidater kan knyttes "
                + "som medlem av en gruppe. En 'gruppe'-kandidat er selv et gruppebegrep; bruk "
                + "godkjenn-veien for den, og registrer eventuelt gruppe-av-gruppe-medlemskap etterpå.");
        }
        ValiderNavneformgrunn(navneformgrunn);

        await ValiderVeiviserAsync(veiviser, ct);

        // Steg 1 (se metodekommentaren om rekkefølgen): medlemskapet.
        var fantes = await FinnTildelingAsync(virksomhetId, gruppeBegrepId, kandidat.RettskildeId, ct);
        var tildeling = fantes
            ?? (await strukturkanter.OpprettTildelingAsync(
                virksomhetId, gruppeBegrepId, kandidat.RettskildeId,
                // [ENDRET, issue #341] Kandidatens node er HVOR medlemskapet står (hjemmel-eId), ikke en avgrensning.
                kandidat.NodeEid, avgrensning: null, avgrensningTekst: null, behandletAv, ct: ct)).Kant;
        // [Ny, issue #385 AC10] Medlemskapet får veiviserens status. Hjemmelen er alltid kandidatens node (det er der navnet står), så
        // kunnskapsstatusen bæres med bare når den passer en hjemlet kant (ikke eksternt dokumentert, som krever kilde utenfor korpus).
        if (fantes is null && veiviser is not null) await SkrivStatusPaaKantAsync(tildeling, veiviser.Grunnlag, behandletAv, ct);

        // Steg 2: nøyaktig samme kjedelukking som virksomhet-veien.
        var kobling = await LukkKjedenMotVirksomhetAsync(kandidat, virksomhetId, navneformgrunn, behandletAv, ct, veiviser);
        return new NavnekandidatGruppemedlemskapResultat(
            kobling!.Kandidat, kobling.Navneform, kobling.TaggId, kobling.NodeEid, tildeling) { GjeldendeNavneform = kobling.GjeldendeNavneform };
    }

    /// <summary>
    /// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC5/AC6] Generalisert
    /// Myndighetstildeling — til forskjell fra <see cref="KoblTilGruppemedlemskapAsync"/> (som ALLTID
    /// bruker kandidatens EGEN node som paragrafspenn, og der gruppebegrepet ER selve "gruppemedlem"-
    /// sporets gruppe) tar denne et FRITT valgt rollebegrep + et fritt valgt paragrafspenn + valgfritt
    /// vilkår — mekanismen gjelder for et rent virksomhet-treff OGSÅ, ikke bare gruppemedlem-sporet
    /// (issue #283, Johanns bekreftede avgjørelse). De to metodene kan begge kjøres for SAMME kandidat
    /// (én gjør et gruppemedlemskap, denne gjør en UAVHENGIG rolletildeling) — begge kaller samme
    /// idempotente <see cref="LukkKjedenMotVirksomhetAsync"/>, så en gjentatt/kombinert kjede er
    /// ufarlig.
    /// </summary>
    /// <param name="hjemmelEid">[ENDRET, issue #341] HVOR i kandidatens rettskilde rollen tildeles — null = kandidatens egen
    /// node («Rolle tildelt her»). Før #341 kom dette inn som et paragrafspenn og ble lagret som avgrensning.</param>
    /// <param name="avgrensning">[Ny, issue #341] Valgfritt: hvilke paragrafer rollen gjelder for (#314 — «konsesjons-
    /// myndigheten etter energiloven § 3-1»). Tom = ikke angitt.</param>
    public async Task<NavnekandidatMyndighetstildelingResultat?> KoblTilMyndighetstildelingAsync(
        Guid id, Guid virksomhetId, Guid rolleBegrepId, string? hjemmelEid, IReadOnlyList<ParagrafspennPar>? avgrensning,
        string? vilkaar, string? navneformgrunn, string behandletAv, CancellationToken ct = default, Veivisergrunnlag? veiviser = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        if (kandidat.Kategori != "virksomhet")
        {
            throw new ArgumentException(
                $"Kandidaten har kategori '{kandidat.Kategori}' — kun 'virksomhet'-kandidater kan få en "
                + "rolletildeling her.");
        }
        ValiderNavneformgrunn(navneformgrunn);
        await ValiderVeiviserAsync(veiviser, ct);

        // Idempotent — samme (rolle, virksomhet, hjemmel) skal ikke gi en duplikat-rad ved gjentatt kall.
        // [ENDRET, issue #311] Vilkåret er kantens AvgrensningTekst.
        var tildeling = await FinnTildelingAsync(virksomhetId, rolleBegrepId, kandidat.RettskildeId, ct)
            ?? (await strukturkanter.OpprettTildelingAsync(
                virksomhetId, rolleBegrepId, kandidat.RettskildeId, string.IsNullOrWhiteSpace(hjemmelEid) ? kandidat.NodeEid : hjemmelEid.Trim(),
                avgrensning, vilkaar, behandletAv, ct: ct)).Kant;

        var kobling = await LukkKjedenMotVirksomhetAsync(kandidat, virksomhetId, navneformgrunn, behandletAv, ct, veiviser);
        return new NavnekandidatMyndighetstildelingResultat(
            kobling!.Kandidat, kobling.Navneform, kobling.TaggId, kobling.NodeEid, tildeling) { GjeldendeNavneform = kobling.GjeldendeNavneform };
    }

    /// <summary>
    /// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC7/AC8] «Relasjon til annen
    /// virksomhet» — knytter kandidatens virksomhet (som FRA-siden, samme konvensjon som
    /// <c>POST /api/virksomheter/{id}/relasjoner</c>) til en fritt valgt motpart via
    /// en R-kant (<see cref="StrukturkantTjeneste"/>; før #311 VirksomhetRelasjon). Løser issue #263 AC2/AC3 sitt «Minimalt»-nivå:
    /// en forhåndsutfylt snarvei fra navnekandidat-behandlingen til den ALLEREDE eksisterende
    /// relasjonsmekanismen — INGEN automatisk mønstergjenkjenning av selve relasjonen (det er #263 AC1,
    /// eksplisitt utenfor denne saken).
    /// <para>
    /// <paramref name="hjemletHer"/> avgjør hjemmelsfeltene (AC7): <c>true</c> → hjemmelen ER
    /// kandidatens egen rettskilde/node (det er DER relasjonen faktisk fremgår), <c>false</c> →
    /// ingen hjemmel, kun <paramref name="kommentar"/> som fritekst — [ENDRET, issue #311] lagret som kantens
    /// <see cref="StrukturkantEntitet.KildeUtenforKorpusTekst"/> (det var den bruken kommentaren hadde, jf.
    /// klagenemndssekretariat-eksemplet i docs/28). Uten kommentar finnes da ingen kilde, og kanten avvises
    /// (docs/33 §4.3: hjemmel ELLER kilde utenfor korpus). <paramref name="kildeUtenforKorpusType"/> er påkrevd
    /// sammen med kommentaren (Johanns beslutning 2026-10-07) — veiviseren lar saksbehandleren velge den.
    /// </para>
    /// </summary>
    public async Task<NavnekandidatRelasjonResultat?> KoblTilRelasjonAsync(
        Guid id, Guid virksomhetId, string? navneformgrunn, Guid motpartVirksomhetId, string relasjonsType,
        bool hjemletHer, string? kommentar, string behandletAv, CancellationToken ct = default,
        string? kildeUtenforKorpusType = null, string? kildeUtenforKorpusDokumentasjon = null, Veivisergrunnlag? veiviser = null)
    {
        await ValiderVeiviserAsync(veiviser, ct);
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        if (kandidat.Kategori != "virksomhet")
        {
            throw new ArgumentException(
                $"Kandidaten har kategori '{kandidat.Kategori}' — kun 'virksomhet'-kandidater kan få en "
                + "relasjon til en annen virksomhet her.");
        }
        ValiderNavneformgrunn(navneformgrunn);

        // [ENDRET, issue #341] Typen kan være en R-type (struktur) ELLER en K-type med motpart («har klagekompetanse overfor»):
        // myndighetsrelasjonene ble flyttet fra R til K (Johanns beslutning P1). Kategorien leses av konfigurasjonen — finnes
        // koden i ingen eller begge, brukes R, og OpprettAsync avviser en ukjent kode synlig.
        var kategorier = await db.RelasjonsTypeKonfigurasjoner
            .Where(t => (t.Kategori == Strukturkanter.Relasjon || t.Kategori == Strukturkanter.Kompetanse) && t.Kode == relasjonsType && t.Aktiv)
            .Select(t => t.Kategori).ToListAsync(ct);
        var kategori = kategorier.Count == 1 ? kategorier[0] : Strukturkanter.Relasjon;
        // Samme dublettregel som VirksomhetRelasjon hadde: (fra, til, type).
        var relasjon = await db.Strukturkanter.FirstOrDefaultAsync(
            r => r.Kategori == kategori && r.FraVirksomhetId == virksomhetId
                 && r.TilVirksomhetId == motpartVirksomhetId && r.Typekode == relasjonsType, ct);
        relasjon ??= (await strukturkanter.OpprettAsync(new NyStrukturkant(
            kategori, relasjonsType, Kantnode.Virksomhet(virksomhetId), Kantnode.Virksomhet(motpartVirksomhetId),
            HjemmelRettskildeId: hjemletHer ? kandidat.RettskildeId : null,
            HjemmelEid: hjemletHer ? kandidat.NodeEid : null,
            KildeUtenforKorpusTekst: hjemletHer ? null : kommentar,
            KildeUtenforKorpusType: hjemletHer ? null : kildeUtenforKorpusType,
            KildeUtenforKorpusDokumentasjon: hjemletHer ? null : kildeUtenforKorpusDokumentasjon), behandletAv, ct)).Kant;

        var kobling = await LukkKjedenMotVirksomhetAsync(kandidat, virksomhetId, navneformgrunn, behandletAv, ct, veiviser);
        return new NavnekandidatRelasjonResultat(
            kobling!.Kandidat, kobling.Navneform, kobling.TaggId, kobling.NodeEid, relasjon) { GjeldendeNavneform = kobling.GjeldendeNavneform };
    }

    /// <summary>
    /// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC9] «Gruppe av gruppe» fra
    /// veiviseren — utvider gruppe-sporet (<see cref="GodkjennAsync"/> sin <c>"gruppe"</c>-gren) med et
    /// valgfritt medlemskap i en ALLEREDE eksisterende, OVERORDNET gruppe, hjemlet i SAMME rettskilde
    /// som selve gruppebegrepet opprettes fra. Egen metode (ikke en utvidelse av
    /// <see cref="GodkjennAsync"/>): den vanlige «Opprett gruppebegrep og godkjenn»-knappen skal være
    /// UENDRET (AC5: «ingen regresjon») for det store flertallet av gruppe-kandidater som ikke har noe
    /// gruppe-av-gruppe-forhold å registrere.
    /// </summary>
    /// <param name="nodetype">[Ny, issue #310] Samme som i <see cref="GodkjennAsync"/>.</param>
    public async Task<NavnekandidatGruppeAvGruppeResultat?> KoblTilGruppeAvGruppeAsync(
        Guid id, Guid overordnetGruppeBegrepId, string behandletAv, CancellationToken ct = default,
        string? nodetype = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        // [ENDRET, issue #310] 'gruppe' (uavklart) ELLER en nodetype — ikke 'virksomhet'.
        if (!Nodetyper.MedGruppefunksjon.Contains(kandidat.Kategori))
        {
            throw new ArgumentException(
                $"Kandidaten har kategori '{kandidat.Kategori}' — kun gruppe-/klasse-/rolle-/områdekandidater "
                + "kan opprettes som medlem av en annen gruppe her.");
        }
        if (kandidat.Status != "Venter")
        {
            throw new ArgumentException(
                $"Kandidaten har status '{kandidat.Status}' — kan kun godkjenne kandidater med status 'Venter'.");
        }

        var type = await AvklarNodetypeAsync(kandidat, nodetype, behandletAv, ct);
        var gruppebegrep = await virksomhetsbegrep.OpprettGruppebegrepAsync(
            type, kandidat.RettskildeId, kandidat.ForeslattTekst, behandletAv, kandidat.NodeEid, ct);

        var medlemskap = (await strukturkanter.OpprettAsync(new NyStrukturkant(
            Strukturkanter.Medlemskap, Strukturkanter.MedlemAv,
            Kantnode.Begrep(gruppebegrep.Id), Kantnode.Begrep(overordnetGruppeBegrepId),
            HjemmelRettskildeId: kandidat.RettskildeId,
            HjemmelEid: kandidat.NodeEid), behandletAv, ct)).Kant; // [ENDRET, #341] hjemmelssted, ikke avgrensning

        await OpprettDepartementTaggHvisMuligAsync(kandidat, gruppebegrep.Id, behandletAv, ct);

        kandidat.Status = "Godkjent";
        kandidat.BehandletAv = behandletAv;
        kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return new NavnekandidatGruppeAvGruppeResultat(kandidat, gruppebegrep, medlemskap);
    }

    /// <summary>
    /// [Ny, issue #298 AC3] «Fast, nasjonalt begrep»-grenen av gruppe-sporet — saksbehandlerens
    /// EKSPLISITTE, sak-for-sak-avgjørelse at gruppebegrepet IKKE skal lovscopes (Johanns eksempel:
    /// «Kongen er vel et fast begrep, men koblingen Kongen til lov er egne relasjoner»). Egen metode,
    /// ikke en utvidelse av <see cref="GodkjennAsync"/> (som er den UENDREDE, fortsatt-default
    /// "lovspesifikt gruppebegrep for denne loven"-veien) — samme "vanlig vei urørt"-begrunnelse som
    /// <see cref="KoblTilGruppeAvGruppeAsync"/> allerede er en egen metode av.
    /// <para>
    /// Bruker <see cref="VirksomhetsbegrepTjeneste.OpprettEllerGjenbrukFastGruppebegrepAsync"/> — get-or-
    /// create, IKKE en ubetinget opprettelse: finnes det alt et fast gruppebegrep med samme Term
    /// (case-insensitiv), gjenbrukes DEN raden i stedet for å opprette en dublett (issue #298 AC3: "søk
    /// FØRST ... opprett kun hvis ingen finnes"). To "Kongen"-kandidater fra to ulike lover (eller to
    /// forekomster i SAMME lov) ender dermed opp på nøyaktig ÉN delt Begrep-rad, ikke to (AC6).
    /// </para>
    /// </summary>
    /// <param name="nodetype">[Ny, issue #310] Samme som i <see cref="GodkjennAsync"/>.</param>
    public async Task<NavnekandidatFastGruppebegrepResultat?> KoblTilFastGruppebegrepAsync(
        Guid id, string behandletAv, CancellationToken ct = default, string? nodetype = null)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        // [ENDRET, issue #310] 'gruppe' (uavklart) ELLER en nodetype — ikke 'virksomhet'.
        if (!Nodetyper.MedGruppefunksjon.Contains(kandidat.Kategori))
        {
            throw new ArgumentException(
                $"Kandidaten har kategori '{kandidat.Kategori}' — kun gruppe-/klasse-/rolle-/områdekandidater "
                + "kan godkjennes som fast, nasjonalt begrep.");
        }
        if (kandidat.Status != "Venter")
        {
            throw new ArgumentException(
                $"Kandidaten har status '{kandidat.Status}' — kan kun godkjenne kandidater med status 'Venter'.");
        }

        var type = await AvklarNodetypeAsync(kandidat, nodetype, behandletAv, ct);
        var (gruppebegrep, varNyttBegrep) = await virksomhetsbegrep.OpprettEllerGjenbrukFastGruppebegrepAsync(
            type, kandidat.ForeslattTekst, behandletAv, kandidat.NodeEid, ct);

        // Samme tagg-eierskap (ansvarlig departement for KANDIDATENS EGEN rettskilde) som den vanlige
        // gruppe-grenen i GodkjennAsync — at selve BEGREPET er nasjonalt/lovløst endrer ikke hvor
        // FOREKOMSTEN (teksten denne kandidaten ble funnet i) står, eller hvem som eier taggen der.
        await OpprettDepartementTaggHvisMuligAsync(kandidat, gruppebegrep.Id, behandletAv, ct);

        kandidat.Status = "Godkjent";
        kandidat.BehandletAv = behandletAv;
        kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return new NavnekandidatFastGruppebegrepResultat(kandidat, gruppebegrep, varNyttBegrep);
    }

    /// <summary>[Ny, issue #311] En eksisterende tildelingskant (M eller I) for (virksomhet, begrep, hjemmel)
    /// — samme dublettregel myndighetstildelingen hadde i veiviseren.</summary>
    private Task<StrukturkantEntitet?> FinnTildelingAsync(Guid virksomhetId, Guid begrepId, Guid hjemmelId, CancellationToken ct) =>
        db.Strukturkanter.FirstOrDefaultAsync(
            m => (m.Kategori == Strukturkanter.Medlemskap || m.Kategori == Strukturkanter.Rolleinnehav)
                 && m.TilBegrepId == begrepId && m.FraVirksomhetId == virksomhetId
                 && m.HjemmelRettskildeId == hjemmelId, ct);

    private static void ValiderNavneformgrunn(string? navneformgrunn)
    {
        if (!VirksomhetsbegrepTjeneste.ErGyldigNavneformgrunn(navneformgrunn))
        {
            throw new ArgumentException(
                $"Ugyldig navneformgrunn '{navneformgrunn}'. Gyldige verdier: "
                + $"{string.Join(", ", VirksomhetsbegrepTjeneste.Navneformgrunner)} (eller utelat feltet). "
                + "Ingen gjettet fallback.");
        }
    }

    /// <summary>[Ny, issue #385] Grunnlaget valideres FØR noe skrives, så en ugyldig verdi ikke etterlater en halvbehandlet kandidat.</summary>
    private async Task ValiderVeiviserAsync(Veivisergrunnlag? veiviser, CancellationToken ct)
    {
        if (veiviser is null) return;
        await new AktoridentitetTjeneste(db, tekstTaggTjeneste, virksomhetOppslag).ValiderAsync(veiviser.Grunnlag, ct);
        if (veiviser.Aktortype is not null && !Nodetyper.Aktortyper.Contains(veiviser.Aktortype))
        {
            throw new ArgumentException($"Ukjent aktørtype '{veiviser.Aktortype}'. Gyldige: {string.Join(", ", Nodetyper.Aktortyper)}.");
        }
        if (!Nodetyper.ErGyldigOrdningstype(veiviser.Aktortype, veiviser.Ordningstype))
        {
            throw new ArgumentException($"Ordningstype '{veiviser.Ordningstype}' er bare gyldig på en ordning.");
        }
    }

    /// <summary>[Ny, issue #385 AC10] Veiviserens godkjenning, og kunnskapsstatusen når den passer en kant hjemlet i kandidatens node.</summary>
    private async Task SkrivStatusPaaKantAsync(StrukturkantEntitet kant, Utsagnsgrunnlag g, string behandletAv, CancellationToken ct)
    {
        kant.Status = g.Godkjenning;
        if (g.Kunnskapsstatus is Strukturkanter.Tekstfunn or Strukturkanter.Normalisering or Strukturkanter.Fortolkning
            or Strukturkanter.Uavklart or Strukturkanter.Omstridt)
        {
            kant.Kunnskapsstatus = g.Kunnskapsstatus;
            kant.Begrunnelse = g.RenBegrunnelse;
            kant.Tolkningsargumenter = g.RenArgumenter;
            kant.Profilversjon = Strukturkanter.Profilversjon;
        }
        kant.SistEndretAv = behandletAv;
        kant.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// [Utskilt, gruppemedlemskap-runden, 2026-09-08] Den DELTE kjedelukkingen bak både
    /// <see cref="KoblTilVirksomhetAsync"/> og <see cref="KoblTilGruppemedlemskapAsync"/>: navneform
    /// (med grunn), tagg som peker på virksomheten, og status <c>"Godkjent"</c>. Skilt ut nettopp for
    /// at gruppemedlemskaps-veien IKKE skal bli en parallell kopi som kan komme i utakt — hele
    /// forskjellen mellom de to veiene er den ene ekstra tildelingskanten (<see cref="StrukturkantEntitet"/>).
    /// Innholdet er uendret fra <see cref="KoblTilVirksomhetAsync"/> før utskillingen.
    /// </summary>
    private async Task<NavnekandidatKoblingResultat?> LukkKjedenMotVirksomhetAsync(
        NavnekandidatEntitet kandidat, Guid virksomhetId, string? navneformgrunn, string behandletAv,
        CancellationToken ct, Veivisergrunnlag? veiviser = null)
    {
        ValiderNavneformgrunn(navneformgrunn);

        // Navneformen: gjenbruk en identisk, gjeldende rad hvis den alt finnes (samme term MOT SAMME
        // virksomhet) — å opprette en duplikat-navneform ved en ny forekomst av samme navn er ikke en
        // ny opplysning. Grunnen oppdateres da bare hvis den var uspesifisert (NULL), slik at et
        // menneskes tidligere, eksplisitte valg aldri overskrives stille.
        // [ENDRET, issue #299] CASE-INSENSITIVT (var `b.Term == ...`, case-sensitivt): samme identitet som
        // dubletten-vakten i VirksomhetsbegrepTjeneste.OpprettVirksomhetsbegrepAsync og #298s gruppebegrep.
        // En «Behandle gruppen»-batch kan inneholde «kommunen» og «Kommunen» i samme gruppe, og uten dette
        // ville rad 2 falt ned i Opprett-grenen og kastet «allerede navneformen».
        var termLower = kandidat.ForeslattTekst.Trim().ToLower();
        var navneform = await db.Begreper.FirstOrDefaultAsync(
            b => b.Begrepskategori == "virksomhet" && b.VirksomhetReferanseId == virksomhetId
                 && b.Term.ToLower() == termLower && b.Entitetsstatus == "gjeldende", ct);
        var varNy = navneform is null;
        if (navneform is null)
        {
            navneform = await virksomhetsbegrep.OpprettVirksomhetsbegrepAsync(
                virksomhetId, kandidat.ForeslattTekst, behandletAv, null, navneformgrunn, ct);
        }
        else if (navneform.Navneformgrunn is null && navneformgrunn is not null)
        {
            navneform.Navneformgrunn = navneformgrunn;
            navneform.SistEndretAv = behandletAv;
            navneform.SistEndretTidspunkt = DateTimeOffset.UtcNow;
        }

        // [ENDRET, navneform-kjede-runden, 2026-09-08] Taggen kobles til NAVNEFORMEN, ikke til
        // virksomheten — se TekstTaggEntitet.RefId. At navneformen opprettes/gjenbrukes FØR taggen
        // (rett over) er nettopp det som gjør dette mulig uten noen ny rekkefølge her: vi har alt
        // raden taggen skal peke på.
        var tagg = await OpprettEllerKobleVirksomhetTaggAsync(kandidat, navneform.Id, behandletAv, ct);

        NavnetSomGjeldende? gjeldendeNavn = null;
        // [Ny, issue #385 AC8–AC10] Veiviserens grunnlag og status på navneformen (ny, eller et forslag som nå er vurdert) og
        // aktørtypen som eget utsagn. En eldre eller alt godkjent navneform røres ikke (AktoridentitetTjeneste.SkrivGrunnlagPaaNavneformAsync).
        if (veiviser is not null)
        {
            var identitet = new AktoridentitetTjeneste(db, tekstTaggTjeneste, virksomhetOppslag);
            await identitet.SkrivGrunnlagPaaNavneformAsync(navneform, veiviser.Grunnlag, varNy, behandletAv, ct);
            if (veiviser.Aktortype is not null)
            {
                await identitet.RegistrerAktortypeAsync(virksomhetId, veiviser.Aktortype, veiviser.Ordningstype, veiviser.Grunnlag,
                    "veiviser", behandletAv, ct);
            }
            if (veiviser.NyAktorMedBareNavn)
            {
                gjeldendeNavn = await identitet.RegistrerNavnetSomGjeldendeAsync(virksomhetId, veiviser.Grunnlag, behandletAv, ct);
            }
        }

        kandidat.Status = "Godkjent";
        kandidat.BehandletAv = behandletAv;
        kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return new NavnekandidatKoblingResultat(kandidat, navneform, tagg?.Id, kandidat.NodeEid) { GjeldendeNavneform = gjeldendeNavn };
    }

    /// <summary>
    /// Taggsiden av <see cref="KoblTilVirksomhetAsync"/>. Returnerer <c>null</c> når ingen tagg kunne
    /// opprettes — nøyaktig samme dokumenterte degradering som
    /// <see cref="OpprettDepartementTaggHvisMuligAsync"/>: ukjent/uoppløsbart ansvarlig departement
    /// (taggens <see cref="TekstTaggEntitet.VirksomhetId"/> er ikke-nullbar og må eies av NOEN), eller
    /// en node/tekstposisjon som ikke lenger stemmer fordi rettskilden er endret siden sveipet. Dette
    /// skal ALDRI hindre selve koblingen av navneformen.
    /// </summary>
    /// <param name="navneformId">
    /// [ENDRET, navneform-kjede-runden, 2026-09-08] Var virksomhetens id; er nå NAVNEFORMENS id
    /// (<see cref="BegrepEntitet"/>, kategori <c>'virksomhet'</c>) — det taggens
    /// <see cref="TekstTaggEntitet.RefId"/> skal peke på. Se det feltets kommentar.
    /// </param>
    /// <remarks>[ENDRET, #440 PR 2] <c>internal</c>: aktørkøens godkjenning og kobling bruker samme vei.</remarks>
    internal async Task<TekstTaggEntitet?> OpprettEllerKobleVirksomhetTaggAsync(
        NavnekandidatEntitet kandidat, Guid navneformId, string behandletAv, CancellationToken ct)
    {
        // Steg 1: se på ALLE gjeldende tagger som alt står på nøyaktig denne posisjonen.
        var paaPosisjonen = await db.TekstTagger
            .Where(t => t.RettskildeId == kandidat.RettskildeId && t.NodeEid == kandidat.NodeEid
                        && t.StartOffset == kandidat.StartOffset && t.EndOffset == kandidat.EndOffset
                        && t.Entitetsstatus == "gjeldende")
            .ToListAsync(ct);

        // 1a: er kjeden ALLEREDE lukket mot nøyaktig denne virksomheten? Da er kallet en no-op.
        // Uten denne grenen ville et gjentatt kall falt ned i "opprett ny" under og brutt den unike
        // indeksen tekst_tagger_unik_tagg (VirksomhetId, RettskildeId, NodeEid, Start, End, Kind, RefId),
        // som ville gitt en ufanget DbUpdateException i stedet for et idempotent svar.
        var alleredeKoblet = paaPosisjonen.FirstOrDefault(
            t => t.Kind == "virksomhet" && t.RefId == navneformId);
        if (alleredeKoblet is not null) return alleredeKoblet;

        // 1b: finnes det en UBUNDET tagg her (typisk laget av en tidligere GodkjennAsync, som
        // etterlot Kind='begrep' med RefId=null)? Da skal DEN kobles, ikke dupliseres — bestillingens
        // eksplisitte krav, og nettopp radene som står fast i blindveien i dag.
        var ubundet = paaPosisjonen.FirstOrDefault(t => t.RefId is null);
        if (ubundet is not null)
        {
            ubundet.Kind = "virksomhet";
            ubundet.RefId = navneformId;
            db.Proveniens.Add(ProveniensHjelper.NyRad(
                "tekst_tagg", ubundet.Id, ubundet.VirksomhetId, "endret", behandletAv));
            return ubundet;
        }

        // Steg 2: ingen ubundet tagg — opprett en ny, eid av ansvarlig departement (samme
        // "en tagg må eies av noen"-løsning som OpprettDepartementTaggHvisMuligAsync).
        var ansvarligDepartementer = await db.Rettskilder
            .Where(r => r.Id == kandidat.RettskildeId)
            .Select(r => r.AnsvarligDepartement)
            .FirstOrDefaultAsync(ct);
        if (ansvarligDepartementer is null) return null;

        Guid? eierVirksomhetId = null;
        foreach (var departement in ansvarligDepartementer)
        {
            eierVirksomhetId = await virksomhetOppslag.FinnVirksomhetIdForNavnAsync(departement);
            if (eierVirksomhetId is not null) break;
        }
        if (eierVirksomhetId is null) return null;

        var node = await db.RettskildeNoder.FirstOrDefaultAsync(
            n => n.RettskildeId == kandidat.RettskildeId && n.Eid == kandidat.NodeEid, ct);
        var tekst = node?.Tekst;
        if (tekst is null
            || kandidat.StartOffset < 0 || kandidat.EndOffset > tekst.Length || kandidat.EndOffset <= kandidat.StartOffset)
        {
            return null;
        }

        const int kontekstLengde = 30; // samme vindu som OpprettDepartementTaggHvisMuligAsync og klienten.
        var quoteExact = tekst[kandidat.StartOffset..kandidat.EndOffset];
        var quotePrefix = tekst[Math.Max(0, kandidat.StartOffset - kontekstLengde)..kandidat.StartOffset];
        var quoteSuffix = tekst[kandidat.EndOffset..Math.Min(tekst.Length, kandidat.EndOffset + kontekstLengde)];

        var tagg = await tekstTaggTjeneste.OpprettAsync(
            kandidat.RettskildeId, eierVirksomhetId.Value, behandletAv, kandidat.NodeEid,
            kandidat.StartOffset, kandidat.EndOffset, quotePrefix, quoteExact, quoteSuffix, "virksomhet", ct, TaggKilder.Manuell);
        if (tagg is null) return null;

        await tekstTaggTjeneste.KobleTilEntitetAsync(tagg.Id, navneformId, behandletAv, ct);
        return tagg;
    }

    /// <summary>
    /// [Ny, issue #378 A2/B4, Johanns godkjenning 2026-10-15] «Marker som generisk» i veiviseren: kandidatens tekst er en generisk omtale
    /// («styret», «departementet»), ikke et navn på én aktør. Finner eller oppretter den generiske navneformen (én per term for hele
    /// korpuset), kobler taggen på kandidatens posisjon til den (laget «Virksomhet», samme kjede som en vanlig navneform) og godkjenner
    /// kandidaten. Med <paramref name="binding"/> bindes navneformen i tillegg for kandidatens rettskilde (B5) — bindingen opprettes FØRST,
    /// så en avvist binding ikke etterlater en halvbehandlet kandidat.
    /// </summary>
    /// <param name="binding">Valgfri binding; <see cref="NyNavneformBinding.NavneformId"/> og <see cref="NyNavneformBinding.RettskildeId"/>
    /// settes her (navneformen og kandidatens rettskilde), og verdiene som sendes inn ignoreres.</param>
    public async Task<NavnekandidatGeneriskResultat?> MarkerSomGeneriskAsync(
        Guid id, NyNavneformBinding? binding, string behandletAv, CancellationToken ct = default)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return null;
        var generiske = new GeneriskNavneformTjeneste(db);
        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        var (navneform, varNy) = await generiske.OpprettEllerFinnAsync(kandidat.ForeslattTekst, behandletAv, ct);
        NavneformBindingEntitet? lagret = null;
        if (binding is not null)
        {
            lagret = await generiske.OpprettBindingAsync(binding with { NavneformId = navneform.Id, RettskildeId = kandidat.RettskildeId }, behandletAv, ct);
        }
        var tagg = await OpprettEllerKobleVirksomhetTaggAsync(kandidat, navneform.Id, behandletAv, ct);
        kandidat.Status = "Godkjent";
        kandidat.BehandletAv = behandletAv;
        kandidat.BehandletTidspunkt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        if (tx is not null) await tx.CommitAsync(ct);
        return new NavnekandidatGeneriskResultat(kandidat, navneform, varNy, lagret, tagg?.Id, kandidat.NodeEid);
    }

    /// <summary>
    /// [Ny, 2026-08-30] Ekte sletting (<c>Remove</c>, IKKE soft-delete) av ÉN kandidatrad, uansett
    /// status. Til forskjell fra <see cref="VirksomhetKandidatTjeneste.HardslettAvvistAsync"/> (som KUN
    /// tillater hardsletting av <c>'Avvist'</c>-rader, docs/20 §2.6) er det HER ingen slik begrensning:
    /// <see cref="NavnekandidatEntitet"/> har ingen Entitetsstatus/proveniens-kobling (se klassekommentaren
    /// der) — den er en ren oppdagelseskø, ikke et revisjonsspor. Formålet med sletting (Johann, ytelsestest
    /// av sortering/filtrering-UI-en + de nye flerords-mønsterreglene) krever nettopp å kunne tømme
    /// KORPUSET, inkludert allerede godkjente/avviste rader — den posisjonsbaserte idempotensen i
    /// <see cref="OpprettEllerFinnAsync"/> (<c>RettskildeId</c>, <c>NodeEid</c>, <c>StartOffset</c>) gir
    /// ellers ALDRI en ny rad på en posisjon som allerede har en (selv avvist) kandidat, så et nytt sveip
    /// kan aldri re-evaluere allerede sveipet tekst mot de nye reglene uten ekte sletting her.
    /// </summary>
    public async Task<bool> SlettAsync(Guid id, CancellationToken ct = default)
    {
        var kandidat = await db.Navnekandidater.FirstOrDefaultAsync(k => k.Id == id, ct);
        if (kandidat is null) return false;
        db.Navnekandidater.Remove(kandidat);
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// [Ny, 2026-08-30] Massesletting — samme valgfrie filter-signatur som <see cref="ListerAsync"/>
    /// (status/kategori/rettskildeId, hver <c>null</c> betyr "ingen filtrering på DEN dimensjonen", samme
    /// eksplisitte "ingen stille standard"-mønster). Lar Johann slette f.eks. kun kandidatene for ÉN
    /// rettskilde (for et avgrenset ytelsestest-sveip på nytt), i stedet for kun "alt eller ingenting".
    /// Ekte sletting, samme begrunnelse som <see cref="SlettAsync"/>. Returnerer antall slettede rader,
    /// slik at klienten kan bekrefte at det faktiske antallet stemte med det som ble varslet før kallet.
    /// </summary>
    public async Task<int> SlettAlleAsync(
        string? status = null, string? kategori = null, Guid? rettskildeId = null, bool? behandletAutomatisk = null,
        CancellationToken ct = default)
    {
        var spørring = db.Navnekandidater.AsQueryable();
        if (status is not null) spørring = spørring.Where(k => k.Status == status);
        if (kategori is not null) spørring = spørring.Where(k => k.Kategori == kategori);
        if (rettskildeId is not null) spørring = spørring.Where(k => k.RettskildeId == rettskildeId);
        // Samme "Avvist automatisk vs. manuelt"-skille som ListerAsync (2026-09-04) — UTEN dette ville
        // "Slett alle" på f.eks. "Avvist automatisk"-fanen stille også slettet manuelt avviste rader den
        // ikke viser, siden begge deler samme underliggende Status="Avvist".
        if (behandletAutomatisk is { } automatisk)
        {
            spørring = automatisk ? spørring.Where(k => k.BehandletAv == null) : spørring.Where(k => k.BehandletAv != null);
        }
        var rader = await spørring.ToListAsync(ct);
        db.Navnekandidater.RemoveRange(rader);
        await db.SaveChangesAsync(ct);
        return rader.Count;
    }
}

/// <summary>Oppsummering av ett sveip — <see cref="AntallTreffFunnet"/> teller ALLE mønstertreff (også
/// de som allerede fantes som kandidat fra et tidligere sveip, eller som ble filtrert bort fordi de
/// allerede er dekket av et eksisterende Begrep — se <see cref="NavnekandidatOppdagelseTjeneste.SveipAsync"/>
/// for at "dekket"-filtreringen skjer FØR denne telles opp, altså telles et dekket treff IKKE med her),
/// <see cref="AntallNyeKandidater"/> kun de som faktisk ble en NY rad i køen denne kjøringen — uavhengig
/// av om den nye raden ble opprettet som <c>"Venter"</c> eller <c>"Avvist"</c> (se
/// <see cref="NavnekandidatOppdagelseTjeneste.KlassifiserAsync"/>).</summary>
public sealed record NavnekandidatSveipResultat(int AntallTreffFunnet, int AntallNyeKandidater)
{
    /// <summary>[Ny, issue #440] Treff som aktørkøens ruting sendte et annet sted (generisk ord, kjent aktør, kjent klasse/rolle/område,
    /// bøyningsform), per rute. De ble ikke navnekandidater og telles ikke i <see cref="AntallTreffFunnet"/>.</summary>
    public IReadOnlyDictionary<string, int> UtenforAktorkoen { get; init; } = new Dictionary<string, int>();
}

/// <summary>
/// [Ny, navnekandidat-wizard-runden, 2026-09-07] Utfallet av
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilVirksomhetAsync"/> — hele den lukkede kjeden i
/// ett returobjekt, slik at klienten kan bekrefte HVA som faktisk skjedde uten et nytt oppslag.
/// </summary>
/// <param name="Kandidat">Kandidatraden, nå <c>"Godkjent"</c>.</param>
/// <param name="Navneform">Navneformen som ble opprettet ELLER gjenbrukt (<c>Begrepskategori='virksomhet'</c>).</param>
/// <param name="TaggId">
/// Taggen som nå peker på virksomheten, eller <c>null</c> når ingen tagg kunne opprettes — ukjent/
/// uoppløsbart ansvarlig departement, eller en tekstposisjon som ikke lenger stemmer. En reell,
/// dokumentert begrensning som klienten skal VISE, ikke skjule (se
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilVirksomhetAsync"/>).
/// </param>
/// <param name="NodeEid">eId-en for noden taggen står i — klientens «Se i rettskilden ↗»-lenke.</param>
public sealed record NavnekandidatKoblingResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Navneform, Guid? TaggId, string NodeEid)
{
    /// <summary>[Ny, issue #386] Navnet som gjeldende navneform når aktøren ble opprettet med bare et navn; ellers null.</summary>
    public NavnetSomGjeldende? GjeldendeNavneform { get; init; }
}

/// <summary>
/// [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] Utfallet av
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilGruppemedlemskapAsync"/>. Identisk med
/// <see cref="NavnekandidatKoblingResultat"/> pluss selve medlemskapsraden — klienten trenger dens
/// felt (hjemmel + paragrafspenn) for å kunne SI hva som ble opprettet i sin
/// «dette skjedde»-oppsummering, uten et nytt oppslag (docs/09 §15).
/// </summary>
/// <param name="Tildeling">Tildelingskanten (M/I, før #311 myndighetstildeling) som ble opprettet ELLER gjenbrukt.</param>
public sealed record NavnekandidatGruppemedlemskapResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Navneform, Guid? TaggId, string NodeEid,
    StrukturkantEntitet Tildeling)
{
    /// <summary>[Ny, issue #386] Se <see cref="NavnekandidatKoblingResultat.GjeldendeNavneform"/>.</summary>
    public NavnetSomGjeldende? GjeldendeNavneform { get; init; }
}

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283] Utfallet av
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilMyndighetstildelingAsync"/> — samme kjede-form som
/// <see cref="NavnekandidatGruppemedlemskapResultat"/>, men <see cref="Tildeling"/> gjelder et FRITT
/// valgt rollebegrep, ikke gruppemedlem-sporets egen gruppe.
/// </summary>
public sealed record NavnekandidatMyndighetstildelingResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Navneform, Guid? TaggId, string NodeEid,
    StrukturkantEntitet Tildeling)
{
    /// <summary>[Ny, issue #386] Se <see cref="NavnekandidatKoblingResultat.GjeldendeNavneform"/>.</summary>
    public NavnetSomGjeldende? GjeldendeNavneform { get; init; }
}

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283] Utfallet av
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilRelasjonAsync"/>.
/// </summary>
public sealed record NavnekandidatRelasjonResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Navneform, Guid? TaggId, string NodeEid,
    StrukturkantEntitet Relasjon)
{
    /// <summary>[Ny, issue #386] Se <see cref="NavnekandidatKoblingResultat.GjeldendeNavneform"/>.</summary>
    public NavnetSomGjeldende? GjeldendeNavneform { get; init; }
}

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283] Utfallet av
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilGruppeAvGruppeAsync"/> — INGEN navneform/tagg-
/// kjede her (til forskjell fra de to over): en <c>"gruppe"</c>-kandidat er selv et gruppebegrep, ikke
/// en virksomhet-tagg.
/// </summary>
public sealed record NavnekandidatGruppeAvGruppeResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Gruppebegrep, StrukturkantEntitet Medlemskap);

/// <summary>[Ny, issue #378] Utfallet av <see cref="NavnekandidatOppdagelseTjeneste.MarkerSomGeneriskAsync"/>: den generiske navneformen
/// (ny eller gjenbrukt), bindingen (null når den ikke ble bedt om) og taggen (null ved samme dokumenterte degradering som
/// <see cref="NavnekandidatKoblingResultat.TaggId"/>).</summary>
public sealed record NavnekandidatGeneriskResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Navneform, bool VarNyNavneform, NavneformBindingEntitet? Binding, Guid? TaggId, string NodeEid);

/// <summary>
/// [Ny, issue #298 AC3] Utfallet av <see cref="NavnekandidatOppdagelseTjeneste.KoblTilFastGruppebegrepAsync"/>.
/// </summary>
/// <param name="VarNyttBegrep">
/// <c>true</c> hvis <see cref="Gruppebegrep"/> ble OPPRETTET nå, <c>false</c> hvis en eksisterende fast
/// rad med samme Term ble GJENBRUKT — klienten skal vise forskjellen (docs/09 §15), ikke late som det
/// alltid er en ny rad.
/// </param>
public sealed record NavnekandidatFastGruppebegrepResultat(
    NavnekandidatEntitet Kandidat, BegrepEntitet Gruppebegrep, bool VarNyttBegrep);

/// <summary>
/// [Ny, issue #299 AC3/AC4] ÉN rad i resultatet av <see cref="NavnekandidatOppdagelseTjeneste.GodkjennGruppeBatchAsync"/>
/// — samme "per-rad ok/feil"-form som de eksisterende batch-endepunktene (<c>/godkjenn-batch</c> m.fl.,
/// se <c>NavnekandidatBatchRadDto</c> i <c>RegelIde.Api</c>), men i Data-laget sin egen record-type
/// (samme "egen, parallell type fremfor en delt generisk" -linje som resten av filen).
/// </summary>
public sealed record NavnekandidatGruppeBatchRad(Guid Id, bool Ok, string? Feil, NavnekandidatEntitet? Resultat);

/// <summary>[Ny, issue #385 AC8–AC10] Veiviserens to nye steg — «Hva bygger dette på?» og «Hvor sikkert er det?» — og aktørtypen fra steg 2
/// («navngitt aktør, med valg av type»). Valgfri for bakoverkompatibilitet: uten den oppfører kobl-til-endepunktene seg som før.</summary>
/// <remarks>[ENDRET, issue #386] <c>NyAktorMedBareNavn</c>: aktøren ble opprettet med bare et navn i denne veiviserkjøringen. Da registreres
/// navnet som gjeldende navneform med samme grunnlag og status (<see cref="AktoridentitetTjeneste.RegistrerNavnetSomGjeldendeAsync"/>).</remarks>
public sealed record Veivisergrunnlag(Utsagnsgrunnlag Grunnlag, string? Aktortype = null, string? Ordningstype = null, bool NyAktorMedBareNavn = false);

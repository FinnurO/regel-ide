namespace RegelIde.Data;

/// <summary>
/// EF Core-entiteter som speiler docs/08-byggesteg1-teknisk-design.md §2 — feltnavn, typer og
/// constraints er låst der etter tre QA-runder. Avvik markert eksplisitt: multi-virksomhet-
/// refaktoreringen (docs/00-endringslogg-v0.3.md, 2026-07-24) la til <see cref="Virksomhet"/> og
/// virksomhet_id-feltene under, som ikke var del av det opprinnelige låste skjemaet.
/// </summary>
public sealed class Virksomhet
{
    public Guid Id { get; set; }
    public required string Navn { get; set; }
    public string? Organisasjonsnummer { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }

    /// <summary>
    /// [LÅST — avklaringsrunde 1, 2026-08-12, docs/15-handbok-dokumentgraf-notat.md §3.3/§11] Nullbart
    /// geografisk/statistisk attributt — statlige/regionale virksomheter (Digdir, et direktorat, en
    /// statsforvalter) har ingen. ALDRI i en AKN/ELI-URI: kommunenummer er ikke stabilt over tid
    /// (Bergen var 1201 før 2020, 4601 etter — samme organ, samme bystyre, nytt nummer).
    /// <see cref="Organisasjonsnummer"/> (allerede stabilt) bærer URI-nøkkelen i stedet.
    /// </summary>
    public string? Kommunenummer { get; set; }

    /// <summary>
    /// [ENDRET — virksomhetskatalog-runden, 2026-08-22, docs/20 §2.1] Var en grov, 3-verdis akse
    /// (`stat`|`fylke`|`kommune`); slått sammen med det som tidligere var en egen, planlagt
    /// `Organisasjonstype`-akse (docs/17 §3, `[LÅST]` der — bevisst OPPHEVET her, et instruert omvalg,
    /// ikke en feil). Verdisett nå: `stat`|`kommune`|`fylkeskommune`|`statsforvalter`|`tingrett`|
    /// `lagmannsrett`|`jordskifterett`. `kommune`/`fylkeskommune` settes automatisk ved seeding
    /// (entydig fra Brregs `orgForm`, se <see cref="OrganisasjonsregisterSeed"/>) — alt annet starter
    /// NULL og fylles inn manuelt (docs/20 §7.2, `[LÅST]`: "ikke gjett fra sektorkode/navn").
    /// </summary>
    public string? Forvaltningsniva { get; set; }

    /// <summary>[Ny, virksomhetskatalog-runden] Fra Brreg, ren referanseinformasjon — IKKE brukt for
    /// å utlede <see cref="Forvaltningsniva"/> automatisk utover den entydige kommune/fylkeskommune-
    /// seedingen (samme begrunnelse som statsforvalter-eksempelet i docs/20 §2.1: `ORGL` alene er for
    /// grovt, og selv der det ER entydig gjettbart skal det ikke gjettes, se §4).</summary>
    public string? OrganisasjonsformKode { get; set; }

    /// <summary>
    /// [Ny, issue #310 «nodetype-akse», 2026-10-07, docs/33 §4.1] Hva slags aktør dette er i juridisk
    /// forstand: <c>'rettssubjekt'</c> (Oslo kommune, Helse Nord RHF), <c>'organ'</c> (Stortinget,
    /// et departement, kommunestyret) eller <c>'organisatorisk_enhet'</c> (RME som enhet i NVE). NULL =
    /// UAVKLART, og er normaltilstanden — lukket vokabular, CHECK <c>ck_virksomheter_aktortype</c>,
    /// speilet av <see cref="Nodetyper.Aktortyper"/>.
    /// <para>
    /// Settes automatisk KUN der det er entydig (<see cref="Nodetyper.UtledAktortypeAutomatisk"/>):
    /// Brreg <c>KOMM</c>/<c>FYLK</c> → rettssubjekt, samme prinsipp som <see cref="Forvaltningsniva"/>
    /// (docs/20 §7.2). Alt annet setter et menneske (<c>PUT /api/virksomheter/{id}/aktortype</c>).
    /// </para>
    /// <para>
    /// <b>Premissavvik, målt 2026-10-07 (CLAUDE.md §16):</b> saken sier «KOMM/FYLK», men 0 av 501
    /// rader i lokal base har <see cref="OrganisasjonsformKode"/> KOMM/FYLK — <see cref="OrganisasjonsregisterSeed"/>
    /// leser orgForm fra JSON-fila og skriver den inn som <see cref="Forvaltningsniva"/>
    /// (<c>kommune</c>/<c>fylkeskommune</c>, 355 + 14 rader), ikke i dette feltet. Utledningen leser
    /// derfor begge: et forvaltningsnivå <c>kommune</c>/<c>fylkeskommune</c> er selv utledet entydig
    /// fra KOMM/FYLK (eller satt av et menneske), så det er samme signal ett ledd unna — ikke et gjett.
    /// </para>
    /// </summary>
    public string? Aktortype { get; set; }

    /// <summary>
    /// [Ny, issue #353, Johanns godkjenning 2026-10-08] Undertypen til en <see cref="Nodetyper.Ordning">ordning</see>:
    /// <c>trygdeordning</c> | <c>fond</c> | <c>tilskuddsordning</c> (<see cref="Nodetyper.Ordningstyper"/>, CHECK
    /// <c>ck_virksomheter_ordningstype</c>). Bare når <see cref="Aktortype"/> er <c>ordning</c>; NULL = ikke angitt. Navnet følger
    /// <see cref="BegrepEntitet.Omradetype"/> (undertypen til et område), ikke kantens <c>undertype</c>, så «typen av ordning» og
    /// «hvordan en kompetanse utøves» ikke deler felt.
    /// </summary>
    public string? Ordningstype { get; set; }

    /// <summary>[Ny, virksomhetskatalog-runden] Fra Brreg (institusjonell sektorkode, SSB) — ren
    /// referanseinformasjon, samme "ingen automatisk avledning"-begrunnelse som
    /// <see cref="OrganisasjonsformKode"/>.</summary>
    public string? Sektorkode { get; set; }

    /// <summary>[Ny, virksomhetskatalog-runden] Fra Brreg, for organisatorisk hierarki. Selvrefererende,
    /// nullbar — de fleste virksomheter i katalogen har ingen kjent overordnet enhet.</summary>
    public Guid? OverordnetEnhetId { get; set; }

    /// <summary>[Ny, virksomhetskatalog-runden] Tidspunkt for siste berikelses-oppslag mot Brreg
    /// (docs/20 §4) — NULL for rader som bare er seedet, aldri beriket.</summary>
    public DateOnly? SistBrregSynkronisert { get; set; }

    /// <summary>
    /// (2026-08-14, organisasjonsregister-seeding) Gater om virksomheten er brukbar for REELT arbeid i
    /// dag — synlig i virksomhet-VELGERE (opprett/tilordne bruker, legge til kommunal datasett-verdi
    /// osv.) — versus seedet-men-sovende: til stede i registeret for fremtidig aktivering, men ikke
    /// noe man skal kunne velge for nytt arbeid ennå. Styrer KUN UI-velgere, ikke lesetilgang: allerede
    /// eksisterende innhold (rettskilder, tjenester osv.) eid av en inaktiv virksomhet forblir fullt
    /// synlig og søkbart (se <c>useVirksomheter.ts</c>' <c>visEier</c>, som bevisst IKKE filtrerer på
    /// dette feltet). Default <c>true</c> i databasen (migrasjonen) — sikker fallback for eksisterende
    /// rader ingen seed rører, slik at ingenting existing forsvinner stille fra en velger.
    /// </summary>
    public bool Aktiv { get; set; } = true;

    /// <summary>
    /// [Ny, issue #395, Johanns avgjørelse M5 2026-10-23] <c>'nedlagt'</c> for en aktør som ikke finnes lenger, men som er identifisert av
    /// vedtakene som opprettet og nedla den (et nedlagt departement). NULL = ikke angitt (normaltilfellet: aktøren finnes, eller det er ikke
    /// vurdert). En nedlagt aktør har ingen registerkobling (<see cref="Organisasjonsnummer"/> er NULL), er ikke valgbar for nytt arbeid
    /// (<see cref="Aktiv"/> = false), og treffes ALDRI av navneoppslagene som svarer for i dag (<see cref="VirksomhetOppslagTjeneste"/>):
    /// navn gjenbrukes (Barne- og familiedepartementet fantes til 2006 og igjen fra 2019). CHECK <c>ck_virksomheter_livsstatus</c>.
    /// </summary>
    public string? Livsstatus { get; set; }

    /// <summary>[Ny, issue #395] Når aktøren fantes, etter vedtakene (opprettelsen og nedleggelsen; dagen før nedleggelsen er siste dag).
    /// NULL = ikke kjent fra vedtakene (en aktør som fantes før det eldste vedtaket i korpuset). Hjemmelen står på R oppretter/R avvikler.</summary>
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    /// <summary>[Ny, issue #397, 2026-10-27] Aktøren er en duplikat og ERSTATTET av denne (Industridepartementet med feil sluttdato). Ingenting
    /// slettes; raden står, men oppslag og lister bruker den erstattende. Settes tilbake til NULL for å angre.</summary>
    public Guid? ErstattetAvId { get; set; }

    /// <summary>
    /// [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Godkjenningen av at aktøren finnes, med samme ordliste som strukturkantene
    /// (<see cref="Strukturkanter.Statuser"/>, CHECK <c>ck_virksomheter_godkjenning</c>). Migrasjonen <c>VirksomhetGodkjenning</c> satte
    /// alle rader som fantes, til <c>godkjent</c>: de var i katalogen og i «Kvalitetssikret» før, og det endres ikke stille. Standardverdien er
    /// <c>godkjent</c>, fordi de andre skriveveiene (seedene, veiviseren, fra-brreg, aktørkøen) er et menneskes eller en kontrollert seeds valg.
    /// KI-aktørsveipet (<see cref="KiAktorsveipTjeneste"/>) skriver <c>maskinelt_foreslatt</c>. En aktør som bare er foreslått, vises i
    /// KI-sporet med merke og holdes ute av «Kvalitetssikret» (<see cref="Spor.ErNodeKvalitetssikret"/>).
    /// </summary>
    public string Godkjenning { get; set; } = Strukturkanter.Godkjent;

    /// <summary>
    /// [Ny, KI-aktørsveipet 2026-12-07] Hvor aktøren kom fra: <c>seed</c> (registrert før sveipet uten et menneske i proveniensen: seedene og
    /// eldre importer), <c>manuell</c> (proveniensen viser et menneske), <c>monster:livslop</c> (nedlagte departementer fra livsløpet, §5.9),
    /// <c>ki-aktorsveip:brreg</c> (sveipet, entydig treff i Enhetsregisteret). NULL = ikke registrert. Presisjonsregisteret slår opp regelen
    /// på dette feltet (<see cref="Presisjonsfelt.Virksomhet"/>).
    /// </summary>
    public string? OppdagelsesKilde { get; set; }
}

/// <summary>
/// [Ny, virksomhetskatalog-runden, docs/20 §2.2] Nettsteder for en <see cref="Virksomhet"/> i
/// katalogen — distinkt fra de eksisterende <c>NettsideSti</c>/<c>NettsideLenke</c>-tabellene (ulik
/// hensikt: dette er virksomhetens EGNE nettsted, ikke en lenke fra et datasett/en tjeneste til en
/// ekstern side). Én <c>Hovedside</c>-rad kan auto-seedes ved Brreg-berikelse; øvrige legges til manuelt.
/// </summary>
public sealed class VirksomhetNettsideEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }
    public required string Url { get; set; }
    public required string Type { get; set; } // 'Hovedside' | 'Ovrig'
    public string? Merknad { get; set; }
}

/// <summary>
/// Lagt til 2026-07-24 (samme runde som GUI-arbeidet) — en enkel testbruker-modell, IKKE ekte
/// autentisering. Erstattes av Ansattporten-innlogging senere uten at denne tabellen forsvinner:
/// en ekte innlogget bruker vil fortsatt trenge en rad her (navn, virksomhet, rolle), bare med
/// identiteten hentet fra et Ansattporten-claim i stedet for en GUI-nedtrekksliste.
/// </summary>
public sealed class Bruker
{
    public Guid Id { get; set; }
    public required string Navn { get; set; }
    public Guid VirksomhetId { get; set; }

    /// <summary>Se RBAC-matrisen i docs/03-domenemodell.md §2: 'Fagansvarlig' | 'Jurist' | 'Systemforvalter' | 'Saksbehandler'.</summary>
    public required string Rolle { get; set; }

    /// <summary>
    /// Altinn-bruker-id (claim <c>urn:altinn:userid</c>) for rader som er opprettet ved
    /// innlogging. NULL for de seedede testbrukerne, som ikke svarer til noen ekte identitet.
    /// Unik der den er satt, slik at gjentatte innlogginger treffer samme rad.
    /// </summary>
    public string? AltinnBrukerId { get; set; }
}

/// <summary>
/// [Ny, 2026-08-27, Tjenestedetalj-redesignrunden] Rene UI-visningspreferanser for Tjeneste-siden —
/// EN rad per <see cref="Bruker"/>, aldri per <see cref="TjenesteEntitet"/> (samme fanerekkefølge og
/// samme accordion-åpen-tilstand følger brukeren fra tjeneste til tjeneste, bevisst valgt fremfor
/// «per tjeneste» — se plan-notatet for begrunnelsen). Dekker KUN de faste 7 fane-nøklene og de 9
/// faste accordion-nøklene i Innhold-fanen — egendefinerte innholdselementer ("+ Legg til eget
/// innholdselement") har sin egen, tjeneste-spesifikke rekkefølge/åpen-tilstand lagret sammen med
/// selve innholdet (<see cref="TjenesteEntitet.EgneInnholdselementerJson"/>), ikke her, siden en
/// custom-nøkkel bare gir mening for DEN ene tjenesten den ble skrevet på.
/// </summary>
public sealed class BrukerVisningsinnstillingEntitet
{
    public Guid Id { get; set; }
    public required Guid BrukerId { get; set; }

    /// <summary>Ordnet liste med de 7 faste fane-nøklene (vilkarstre/innhold/status/regelverk/
    /// hendelser/handlinger/avhengigheter) — "oversikt" er alltid først og aldri med her, se
    /// klassekommentaren. JSON-array av strenger.</summary>
    public string SeksjonsrekkefolgeJson { get; set; } = "[]";

    /// <summary>Delmengde av de samme 7 nøklene — skjulte faner. JSON-array av strenger.</summary>
    public string SkjulteSeksjonerJson { get; set; } = "[]";

    /// <summary>Ordnet liste med de 9 faste accordion-nøklene i Innhold-fanen. JSON-array av strenger.</summary>
    public string AccordionRekkefolgeJson { get; set; } = "[]";

    /// <summary>Åpen/lukket per fast accordion-nøkkel. JSON-objekt, streng-nøkkel til bool.</summary>
    public string AccordionApneJson { get; set; } = "{}";
}

public sealed class RettskildeEntitet
{
    public Guid Id { get; set; }

    /// <summary>
    /// NULL = delt/nasjonal rettskilde (Lov/Forskrift fra Lovdata — importeres og vises likt for
    /// alle virksomheter, aldri duplisert per virksomhet). Satt = virksomhetens egen lokale kilde
    /// (lokal forskrift, virksomhetsdokument) — kun synlig for og eid av denne virksomheten.
    /// Se docs/00-endringslogg-v0.3.md for begrunnelsen (opptil 1000 offentlige virksomheter —
    /// duplisering av delte nasjonale kilder per virksomhet ville vært både kostbart og feilutsatt
    /// ved lovendringer, som da måtte vedlikeholdes N ganger i stedet for én).
    /// </summary>
    public Guid? VirksomhetId { get; set; }

    public required string Doctype { get; set; } // 'act' | 'doc' | 'judgment' | 'internal'
    public required string Kildetype { get; set; } // 'Lov' | 'Forskrift' | 'Rundskriv' | 'Presedens' | 'Virksomhetsdokument'
    public string Importrolle { get; set; } = "primaer"; // 'primaer' | 'referanse'
    public required string Tittel { get; set; }
    public string? Kortnavn { get; set; }
    public string? Eli { get; set; }
    public string? AknXml { get; set; } // NULL for referanse-stubber
    public DateOnly? Ikrafttredelse { get; set; }

    /// <summary>[Ny, 2026-09-02] Se <see cref="RegelIde.Kildekonvertering.RettskildeMetadata.IkrafttredelseRaa"/> —
    /// rå, utrunkert verdi av Lovdatas <c>dateInForce</c>-header-felt, ved siden av den trunkerte <see cref="Ikrafttredelse"/>.</summary>
    public string? IkrafttredelseRaa { get; set; }

    public DateOnly? KonsolidertDato { get; set; }

    /// <summary>[Ny, 2026-09-02] Se <see cref="RegelIde.Kildekonvertering.RettskildeMetadata.KonsolidertDatoRaa"/> —
    /// rå, utrunkert verdi av Lovdatas <c>lastChangeInForce</c>-header-felt.</summary>
    public string? KonsolidertDatoRaa { get; set; }

    /// <summary>[Ny, 2026-09-02] Lovdatas header-felt <c>lastChangedBy</c> ("Sist endret ved") — hvilken
    /// lov/forskrift (og dato) som sist endret DETTE dokumentet. Rå tekst, ikke fanget før nå. Se
    /// <see cref="RegelIde.Kildekonvertering.RettskildeMetadata.SistEndretVed"/> for hvorfor dette
    /// bevisst IKKE er en strukturert kobling (i motsetning til <see cref="RettskildeEndringEntitet"/>,
    /// som dekker den motsatte relasjonen).</summary>
    public string? SistEndretVed { get; set; }

    public string? Utgiver { get; set; }

    /// <summary>
    /// [Ny, kodegjennomgang 2026-08-30] "Kommunal- og distriktsdepartementet" e.l. — Lovdata oppgir
    /// dette allerede i sin egen metadata for Lov/Forskrift, og verdien ble FØR NÅ kun skrevet inn i
    /// <see cref="AknXml"/> (<c>regelIde:ansvarligDepartement</c>, se AknXmlSkriver.cs) og aldri parset
    /// ut til noe eget, spørrbart felt — 1711 "departementet"-navnekandidater i køen kunne dermed ikke
    /// vise HVILKET departement de faktisk gjaldt uten å åpne selve AKN-XML-blob-en. Additivt, nullable
    /// (samme mønster som <see cref="KildeReferanserJson"/>): NULL for alt som ikke er Lovdata-importert
    /// Lov/Forskrift (håndbøker, rundskriv, virksomhetsdokumenter, referanse-stubber) — fravær av data,
    /// ikke en feil.
    /// <para>
    /// [ENDRET, fler-verdi-departement, 2026-09-04] Ekte Postgres <c>text[]</c> (native array-kolonne,
    /// samme mønster som <see cref="TjenesteEntitet.Malgruppe"/>/<see cref="TjenesteEntitet.Kanaler"/>),
    /// IKKE lenger en kommaseparert streng — Lovdata har ekte rettskilder med FLERE ansvarlige
    /// departementer (delt ansvar), og en lov/forskrift med 2+ departementer skal havne under BEGGE/
    /// ALLE i departement→lov→forskrift-hierarkiet (issue #193, <c>RettskilderHierarki.tsx</c>), samt
    /// matches presist på ETT enkelt departement ved filtrering — ikke en delstreng-sammenligning mot
    /// en sammenlimt streng. <c>NULL</c> beholder samme betydning som før (ikke Lovdata-importert
    /// Lov/Forskrift); en ikke-NULL liste har alltid minst ett element for et faktisk importert
    /// Lov/Forskrift-dokument (se <see cref="RegelIde.Kildekonvertering.LovdataHtmlParser.ParseMetadata"/>).
    /// </para>
    /// <para>
    /// [Utvidet, departement-virksomhet-lenke, 2026-08-30] Hvert element kobles til en ekte
    /// <see cref="Virksomhet"/> KUN ved lesing, via et eksakt (case-insensitivt) navnematch mot
    /// <see cref="Virksomhet.Navn"/> (se <c>VirksomhetOppslagTjeneste.FinnVirksomhetIdForNavnAsync</c>/
    /// <c>RettskildeRepository.RettskilderAnsvarligForAsync</c>)
    /// — BEVISST ikke via Begrep/navnekandidat-mekanismen (den er for tekst-OPPDAGELSE av navn i
    /// løpende lovtekst; her har vi allerede en strukturert, eksakt streng direkte fra Lovdatas
    /// metadata, ingen oppdagelse trengs) og BEVISST ikke en lagret FK-kolonne her på selve feltet
    /// (en ren navne-join ved lesing kan aldri bli utdatert av at katalogen endres — se
    /// DepartementSeed.cs for hvilke Virksomhet-rader som faktisk finnes for departementene). Et element
    /// vises som ren tekst i UI når navnematchen ikke gir noe treff.
    /// </para>
    /// </summary>
    public List<string>? AnsvarligDepartement { get; set; }

    // ---------- [Ny, 2026-09-03, issue #127] De resterende 10 av 15 bekreftede Lovdata header-
    // metadatafelt — se RegelIde.Kildekonvertering.RettskildeMetadata sine likelydende felt for hva
    // hver enkelt betyr og hvor Lovdatas eget <dt class="…">-navn er bekreftet ekte. Samme "NULL for
    // alt som ikke er Lovdata-importert Lov/Forskrift, additivt"-mønster som AnsvarligDepartement over.

    public string? Kunngjort { get; set; }
    public string? Rettsomrade { get; set; }
    public string? EuEosHenvisning { get; set; }
    public string? DokumentId { get; set; }
    public string? RefId { get; set; }
    public string? GjelderFor { get; set; }

    /// <summary>
    /// Lovdatas «Etat»-felt, fri tekst. [Merknad, fastsatt-av-runden, 2026-09-10, issue #215]
    /// Feltet SER ut som organet som fastsatte forskriften, men er det ikke — og skal ikke kobles mot
    /// virksomhetskatalogen. Målt på 60 forskrifter: 56 hadde <c>Etat</c> satt, men bare 6 matchet en
    /// virksomhet. Resten er departementets egen AVDELING («Barnehageavd.», «Skattelovavd.»,
    /// «Klimaavdelingen», «Veg-, by- og trafikksikkerhetsavdelingen»). En kobling herfra ville gitt et
    /// galt svar i 50 av 56 tilfeller. Fastsetteren står i stedet i <see cref="FastsattAv"/>, hentet
    /// fra hjemmelslinja. Ikke prøv dette feltet på nytt.
    /// </summary>
    public string? Etat { get; set; }
    public string? PublisertI { get; set; }
    public string? AnnetOmDokumentet { get; set; }
    public string? SisteRettelse { get; set; }

    /// <summary>
    /// [Ny, issue #395, 2026-10-23] Kildeformen: <c>konsolidert</c> (Lovdatas gjeldende-uttrekk, «gjeldende lover» og
    /// «gjeldende sentrale forskrifter») eller <c>kunngjort</c> (vedtaket slik det ble kunngjort i Norsk Lovtidend avd. I).
    /// Avledet av Lovdatas eget <c>dokid</c>-prefiks i hodet (<see cref="RegelIde.Kildekonvertering.RettskildeMetadata.Kildeform"/>):
    /// <c>LTI/</c> er Lovtidend, <c>NL/</c>, <c>SF/</c>, <c>DEL/</c>, <c>INS/</c> og <c>STV/</c> er gjeldende-uttrekket (målt lokalt
    /// 2026-10-23). NULL = ukjent (ikke-Lovdata-kilder, og rader uten <c>dokid</c> til neste resynk fyller det) — ingen gjettet verdi.
    /// Sveipene bruker den sammen med disposisjonstypen som filter (<see cref="Sveipeutvalg"/>).
    /// </summary>
    public string? Kildeform { get; set; }

    /// <summary>
    /// [Ny, issue #395, Johanns avgjørelse 6 2026-10-23] Markøren for et RENT endringsvedtak: dokumentet endrer andre dokumenter og gjør
    /// ingenting annet. <c>true</c> = markert; NULL = ikke markert (vurdert og ikke rent endringsvedtak, eller ikke vurdert). Ikke en
    /// disposisjonstype: den lukkede listen er uendret. Settes av <see cref="DisposisjonstypeTjeneste"/> med regelen i
    /// <see cref="RentEndringsvedtakGrunnlag"/>, og sveipene (<see cref="Sveipeutvalg"/>) hopper over markerte dokumenter uten å lese tittelen.
    /// </summary>
    public bool? RentEndringsvedtak { get; set; }

    /// <summary>[Ny, issue #395] Regelen og signalene som satte markøren, f.eks. «endrer 3 dokumenter (changesToDocuments); tittelform
    /// «Forskrift om endring i …»; ingen organiseringstype».</summary>
    public string? RentEndringsvedtakGrunnlag { get; set; }

    /// <summary>
    /// [Ny, issue #446 PR 1, prosjekteierens avgjørelse 2026-11-25] Vedtaksformen: <c>rent_endringsvedtak</c>, <c>rent_ikrafttredelsesvedtak</c>,
    /// <c>rent_opphevingsvedtak</c>, <c>blandet</c>, <c>selvstendig</c> eller <c>ukjent</c>; NULL = ikke vurdert. Lest ledd for ledd av Lovdatas rå
    /// HTML (<see cref="Vedtaksform"/>), satt av <see cref="VedtaksformTjeneste"/>. Sier bare formen; om virkningen er uttømt, avhenger også av
    /// <see cref="IkraftStatus"/> (<see cref="Vedtaksform.UttomtVirkning"/>).
    /// </summary>
    public string? Vedtaksform { get; set; }

    /// <summary>[Ny, #446 PR 1] Regelversjonen, signalene og (for blandet og selvstendig) første ledd med eget innhold, med id og sitat.</summary>
    public string? VedtaksformGrunnlag { get; set; }

    /// <summary>[Ny, #446 PR 1] <c>normalisering</c> for de fem avgjorte klassene, <c>uavklart</c> for ukjent (docs/33 §4.6).</summary>
    public string? VedtaksformKunnskapsstatus { get; set; }

    /// <summary>[Ny, #446 PR 1] <see cref="Vedtaksform.Regelversjon"/> da formen ble satt.</summary>
    public string? VedtaksformRegelversjon { get; set; }

    /// <summary>
    /// [Ny, #446 PR 1, prosjekteierens avgjørelse 2026-11-25] <c>ja</c>, <c>delvis</c>, <c>ikke_i_kraft</c>, <c>utlopt</c> eller <c>ukjent</c>; NULL = ikke
    /// vurdert. Fra Lovdatas «I kraft fra» (<see cref="IkrafttredelseRaa"/>); når den sier «Kongen bestemmer», følges en ikraftsetting av hele loven i
    /// korpus (juristrunden D8). Grunnlaget står i <see cref="IkraftStatusGrunnlag"/>.
    /// </summary>
    public string? IkraftStatus { get; set; }

    /// <summary>[Ny, #446 PR 1] Feltet eller ikraftsettingen (dokument-id og sitat) som ga <see cref="IkraftStatus"/>.</summary>
    public string? IkraftStatusGrunnlag { get; set; }

    /// <summary>
    /// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Organet som FASTSATTE forskriften, slik det
    /// STÅR i hjemmelslinja — «styret ved Norges teknisk-naturvitenskapelige universitet (NTNU)»,
    /// «Mattilsynet», «kgl.res.».
    ///
    /// <para>
    /// Dette er <c>docs/32</c> §3 S1 sett fra dokumentsiden: hvem forvalter regelen, og i hvilken
    /// egenskap. En forskrift fastsatt av et organ — ikke av departementet — hadde ingen kobling til
    /// det organet, og var derfor usynlig fra organets egen virksomhetsside.
    /// </para>
    ///
    /// <para>
    /// Teksten lagres selv om den ikke kunne kobles: 138 av 331 målte fastsettere finnes ikke i
    /// katalogen, og flertallet av dem er organer som ikke lenger eksisterer
    /// («Sosialdepartementet», «Fiskeridepartementet», «Miljøverndepartementet»). At en forskrift ble
    /// fastsatt av et nedlagt departement er en SANN opplysning, og skal vises — ikke forkastes fordi
    /// katalogen ikke har rad for organet.
    /// </para>
    /// </summary>
    public string? FastsattAv { get; set; }

    /// <summary>
    /// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Navnet som skal slås opp i katalogen, skilt
    /// fra <see cref="FastsattAv"/>: for «styret ved NTNU» er dette «Norges teknisk-naturvitenskapelige
    /// universitet (NTNU)». Styret er organet INNAD, institusjonen er den som finnes i katalogen — og
    /// presiseringen skal bevares i teksten, ikke kastes fordi oppslaget bruker en annen streng.
    /// <c>null</c> for «kgl.res» (Kongen i statsråd er et gruppebegrep, ikke en virksomhet).
    ///
    /// <para>
    /// <b>Selve koblingen lagres ikke.</b> Den løses ved LESING, samme mønster som
    /// <see cref="AnsvarligDepartement"/> har brukt siden 2026-08-30 (se
    /// <c>Program.LosAnsvarligDepartementLenkerAsync</c>). Det gir to ting gratis: en virksomhet som
    /// legges inn i katalogen SENERE kobler seg umiddelbart, og det finnes ingen lagret kobling som
    /// kan bli foreldet.
    /// </para>
    ///
    /// <para>
    /// Merk at ingen av disse feltene er <see cref="VirksomhetId"/>, og de må ikke forveksles med
    /// den: <see cref="VirksomhetId"/> betyr «virksomhetens eget, private dokument», og å sette den
    /// for en nasjonal forskrift ville skjult forskriften for alle andre og for sveipene. En
    /// fastsetter sier bare hvem som fastsatte den; forskriften forblir delt/nasjonal. Besluttet med
    /// Johann 2026-09-09. Fastsettelsen er dessuten bevisst IKKE en
    /// <see cref="StrukturkantEntitet"/> (R) av sekretariat-/klageinstans-typen: det er
    /// dokumentmetadata, ikke en organrelasjon.
    /// </para>
    /// </summary>
    public string? FastsattAvOrgannavn { get; set; }

    public required string Status { get; set; } // 'Gjeldende' | 'Opphevet' | 'Utkast'
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }

    // ---------- Lag 1 (docs/15-handbok-dokumentgraf-notat.md §2/§8 Trinn 1) — hentet, bitidentisk
    // original + endringsdeteksjon. Opprinnelig bygget for kilder som KUN finnes på et kommunalt
    // nettsted, men fra og med 2026-09-02 (del B, lovdata-raa-metadata-runden) populeres disse feltene
    // OGSÅ for Lovdata-importerte Lov/Forskrift (RettskildeImportTjeneste) — den rå HTML-en flyter nå
    // helt gjennom KonverteringResultat.RaaHtml i stedet for å kastes rett etter parsing. Fortsatt
    // nullable: forblir NULL kun for referanse-stubber (FinnEllerOpprettReferanseStubAsync, som ikke
    // har noen ekte HTML å lagre — samme mønster som AknXml er NULL der).

    /// <summary>Eksakt URL kilden ble hentet fra — finnes ikke for Lovdata-import (annen henteflyt).</summary>
    public string? Url { get; set; }

    /// <summary>Bytea — uendret original (typisk PDF) for et hentet dokument. Distinkt fra
    /// <see cref="AknXml"/>, som er en AVLEDET serialisering, ikke originalen selv.</summary>
    public byte[]? Innhold { get; set; }

    /// <summary>SHA-256 over <see cref="Innhold"/> — den ENESTE versjoneringsmekanismen som finnes for
    /// et dokument som bare ligger på kommunens nettside (§2 Lag 1).</summary>
    public string? InnholdsHash { get; set; }

    public DateTimeOffset? Hentet { get; set; }
    public string? HttpEtag { get; set; }
    public string? HttpLastModified { get; set; }

    // ---------- RettsligStatus, splittet i to ortogonale akser (§3.3, [LÅST] avklaringsrunde 1
    // 2026-08-12) — ett felt kan ikke bære både normativ kraft OG funksjonell rolle.

    /// <summary>AKSE A — populeres denne runden: 'bindende_borger' | 'bindende_forvaltning' |
    /// 'vektbaerende' | 'faktisk_praksis'. [PÅ AVKLARING, §13] om 'bindende_forvaltning' er riktig
    /// snitt for retningslinjer/innbyggerveiledere generelt (Schartum-spørsmålet) — IKKE avgjort,
    /// derfor bevisst ikke gjort obligatorisk i skjemaet ennå, selv om §3.3 sier feltet "må være
    /// obligatorisk" når taksonomien er ferdig avklart.</summary>
    public string? NormativVirkning { get; set; }

    /// <summary>AKSE B — feltet finnes, forblir nullable til delegasjonsreglement-arbeidet starter (§3.3):
    /// 'materiell_norm' | 'kompetansenorm' | 'prosessnorm' | 'gebyr_okonomi' | 'tolkning'. IKKE
    /// populert av <see cref="HandbokTekstParser"/> denne runden (bevisst utsatt, se §13).</summary>
    public string? FunksjonellRolle { get; set; }

    /// <summary>"SD-24-113" — les fra dokumentet når det finnes.</summary>
    public string? InterntDokNr { get; set; }

    /// <summary>"01".</summary>
    public string? Revisjonsnr { get; set; }

    /// <summary>"Bystyret".</summary>
    public string? VedtattAv { get; set; }

    public DateOnly? Vedtaksdato { get; set; }

    /// <summary>Bystyresak, når den finnes.</summary>
    public string? Saksnummer { get; set; }

    /// <summary>"alkoholloven/§1-7d".</summary>
    public string? HjemmelEid { get; set; }

    /// <summary>
    /// [Ny, 2026-08-30] Manuell header-nivå markering — av 5113 forskrifter i korpuset har 1133 en
    /// tittel som starter med "Delegering"/"Meddelelse"/"Overgangsbestemmelser"/"Ikrafttredelse", rene
    /// administrative/prosedyremessige dokumenter uten reelt rettighetsinnhold av den typen regel-ide
    /// modellerer (tilsvarende har 108 av 758 lover "endring" i tittelen). Denne markeringen er BEVISST
    /// et menneskelig, eksplisitt valg per rettskilde — IKKE utledet fra tittelmønster ved import eller
    /// noe annet sted («ingen gjettet fallback», samme prinsipp brukt flere andre steder i denne
    /// klassen, f.eks. <see cref="AnsvarligDepartement"/>s virksomhet-kobling). Default <c>false</c>
    /// for alt eksisterende og alt nytt.
    /// <para>
    /// Ekskluderer BEVISST IKKE fra navnekandidat-/virksomhetskandidat-sveipet i denne runden (se
    /// <see cref="NavnekandidatOppdagelseTjeneste"/>) — det er en egen avveining (skal en irrelevant-
    /// markert rettskilde fortsatt bidra kandidater til den generelle sveipekøen?) som bevisst er utsatt
    /// til Johann tar den eksplisitt, ikke noe denne markeringen stille skal avgjøre som et sideeffekt.
    /// </para>
    /// </summary>
    public bool ErIrrelevant { get; set; } = false;

    /// <summary>
    /// Fritekst — hvorfor denne rettskilden er markert irrelevant. Kun meningsfullt når
    /// <see cref="ErIrrelevant"/> er <c>true</c>, men IKKE håndhevet strengt: fjernes markeringen
    /// igjen (satt tilbake til <c>false</c>), slettes IKKE kommentaren automatisk — den blir stående,
    /// urørt, til noen eksplisitt endrer den, i tilfelle markeringen settes på igjen senere og samme
    /// begrunnelse fortsatt er gyldig.
    /// </summary>
    public string? IrrelevantKommentar { get; set; }

    // §3.3s "GyldigTil" (2028-07-01) er BEVISST IKKE en ny kolonne — <see cref="GyldigTil"/> lenger
    // opp i denne klassen fantes allerede (nasjonale rettskilder) og gjenbrukes uendret, nøyaktig som
    // §3.3 selv ber om å sjekke ("Ikrafttredelse/KonsolidertDato finnes allerede ... sjekk om de kan
    // gjenbrukes/utvides"). Ingen duplikatkolonne.

    public List<RettskildeNodeEntitet> Noder { get; set; } = [];

    /// <summary>
    /// Kun ikke-tom for <c>Kildetype="Brukerveiledning"</c> (punkt 8, avklaringsrunde 2026-08-13) —
    /// §3.4s multi-sti-egenskap (en nettside kan opptre under FLERE navigasjonsstier samtidig, se
    /// <see cref="NettsideStiEntitet"/>s klassekommentar) er reell og nettside-spesifikk, ingen annen
    /// doctype har dette. Samme "egen tabell for en egenskap kun én doctype har"-mønster som
    /// <see cref="HandbokKommentarMetadataEntitet"/> og <see cref="RettskildeNodeEntitet.HandbokMetadata"/>.
    /// </summary>
    public List<NettsideStiEntitet> Stier { get; set; } = [];
}

public sealed class RettskildeNodeEntitet
{
    public Guid Id { get; set; }
    public Guid RettskildeId { get; set; }
    public required string Eid { get; set; } // canonical_id — endres aldri
    public string Kildesystem { get; set; } = "lovdata";
    public required string KildeId { get; set; } // source_id
    public string? OffisiellEli { get; set; } // nullable — §1.2, fylles ut hvis Lovdata publiserer seksjons-ELI
    public Guid? ParentNodeId { get; set; }
    public required string NodeType { get; set; } // 'kapittel' | 'underinndeling' | 'paragraf' | 'ledd' | 'punkt' | 'avslutning' (#361: tekst etter en punktliste; fri tekst, ingen CHECK)
    public string? Nummer { get; set; }
    public string? Overskrift { get; set; }
    public string? Tekst { get; set; } // kun ledd/punkt (bladtekst)
    public string? TekstHash { get; set; }

    /// <summary>
    /// Flyttet gjennom fra Lovdatas data-repealeddate (§3.2 i teknisk design) — fantes fra før i
    /// RegelIde.Kildekonvertering (Modeller.cs) og brukes til AKN-XML-en, men ble aldri lagret på
    /// noden selv før nå (2026-07-24). En opphevet paragraf produseres alltid som en node (aldri
    /// hoppet over), men skal ikke tagges (TekstTaggTjeneste avviser det) og kan etter hvert skjules.
    /// </summary>
    public bool Opphevet { get; set; }
    public DateOnly? OpphevetDato { get; set; }

    /// <summary>
    /// [Ny, issue #419, Johanns avgjørelser 2026-10-29/30] Noden er departementets merknader, veiledning eller kommentarer som Lovdata har
    /// tatt inn i forskriftsteksten — ikke normtekst. Settes ved import av <see cref="Merknadsnoder.Merk"/> (regel 1 + unntakslisten) og
    /// for eksisterende noder av migrasjonen <c>MerknadsnoderMerkes</c>. En slik node kan aldri være hjemmel for en strukturkant
    /// (<see cref="StrukturkantTjeneste"/>), konverteringen leser den ikke, og lasteren hopper over den; den kan siteres som
    /// tolkningsargument i en begrunnelse. Egenskap, ikke nodetype: se <see cref="Merknadsnoder"/> for hvorfor.
    /// </summary>
    public bool ErMerknad { get; set; }

    /// <summary>
    /// [Ny, issue #446 PR 1, prosjekteierens avgjørelse 2026-11-25, valg A] Rollen leddet har i et endringsvedtak, lest av <see cref="Vedtaksform"/>:
    /// <c>endringsinstruks</c>, <c>sitert_tekst</c> (ny tekst som settes inn i et annet dokument), <c>ikrafttredelse</c> eller <c>oppheving</c>.
    /// NULL = eget innhold, eller ikke vurdert (se <see cref="RettskildeEntitet.Vedtaksform"/> på kilden). Koblet til noden på Lovdatas id
    /// (<see cref="KildeId"/>). Sitert tekst er historisk når kilden er i kraft, så regelen for utgåtte aktører (#429) leser den ikke.
    /// </summary>
    public string? Endringsrolle { get; set; }

    public int Sorteringsrekkefolge { get; set; }

    /// <summary>
    /// Node-nivå versjonering (2026-07-26, se docs/03-domenemodell.md §1.1.1 og
    /// docs/08-byggesteg1-teknisk-design.md §2.1) — kun i bruk for håndbok/rundskriv-noder.
    /// Lov/Forskrift-noder regenereres fortsatt synkront ved reimport (Vedlegg A.5/A.6) og forblir
    /// alltid Versjon=1/Entitetsstatus="gjeldende"/ErstatterNodeId=null.
    /// </summary>
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterNodeId { get; set; }

    /// <summary>Navigasjonsegenskap til 1:1-metadataraden — kun satt (via Include) for håndbok-kommentarseksjoner.</summary>
    public HandbokKommentarMetadataEntitet? HandbokMetadata { get; set; }
}

/// <summary>
/// 1:1-utvidelse av <see cref="RettskildeNodeEntitet"/> for håndbok/rundskriv-kommentarseksjoner
/// (docs/03-domenemodell.md §1.1.1, "Presisert 2026-07-26"). Egen tabell fordi dokumenttype/bindende
/// er en egenskap PER KOMMENTAR-NODE, ikke per håndbok — og fordi Lov/Forskrift-noder ellers ville fått
/// en rekke alltid-NULL håndbok-spesifikke kolonner på den delte rettskilde_noder-tabellen.
/// </summary>
public sealed class HandbokKommentarMetadataEntitet
{
    public Guid NodeId { get; set; }

    /// <summary>'kommentar' | 'retningslinje' | 'instruks' | 'handbok'.</summary>
    public required string Dokumenttype { get; set; }

    /// <summary>
    /// Utledet av <see cref="Dokumenttype"/> (kommentar=false, de tre andre=true) — settes av
    /// HandbokForfatterTjeneste, aldri fritt av klienten (AK-3.3.11).
    /// </summary>
    public bool Bindende { get; set; }

    /// <summary>'kapittel' | 'bestemmelse' | 'ledd' | 'bokstav' — detaljnivå kommentaren er festet på.</summary>
    public required string FesteNiva { get; set; }

    /// <summary>'under_arbeid' | 'til_godkjenning' | 'publisert' | 'ma_revideres'.</summary>
    public required string Status { get; set; }

    /// <summary>Utfylt når Status='ma_revideres' — v1-forenkling: manuell merking, ikke automatisk påvirkningsanalyse (byggesteg 8).</summary>
    public string? Revisjonsgrunn { get; set; }

    public DateOnly? Publisert { get; set; }
    public DateOnly? SistFagligEndret { get; set; }

    /// <summary>Lokal innholdsliste for lange kommentarer. Tom i v1 (ikke i forfatter-UI-et ennå).</summary>
    public string UnderoverskrifterJson { get; set; } = "[]";

    /// <summary>Stikkordindeks (Skatteetaten-mønster).</summary>
    public List<string> Marginord { get; set; } = [];

    /// <summary>Presedensreferanser med rettskildevekt. Alltid tom — forutsetter Presedensregisteret (byggesteg 3), ikke bygget ennå.</summary>
    public string PraksisJson { get; set; } = "[]";
}

/// <summary>
/// 1:1-utvidelse av <see cref="RettskildeNodeEntitet"/> med et embedding-vektor for RAG-spiken
/// (byggesteg 5 runde 4, docs/14-byggesteg5-teknisk-design.md) — samme "egen tabell, ikke en alltid-
/// NULL-kolonne på den delte rettskilde_noder-tabellen"-begrunnelse som
/// <see cref="HandbokKommentarMetadataEntitet"/>, siden embeddings kun beregnes lazy for noder som
/// faktisk er brukt i en RAG-kontekstbygging. Bevisst en vanlig <c>double precision[]</c>-kolonne, IKKE
/// pgvector — se docs/14 §RAG-spike for begrunnelsen (ingen ny NuGet-avhengighet, embedded-test-
/// Postgres-en har ikke extension-en forhåndskompilert). Kosinelikhet beregnes i C# ved henting
/// (<see cref="RagKontekstHjelper"/>), ikke i databasen.
/// </summary>
public sealed class RettskildeNodeEmbeddingEntitet
{
    public Guid NodeId { get; set; }
    public required List<double> Embedding { get; set; }

    /// <summary>Hvilken embeddings-modell vektoren stammer fra — en fremtidig modellbytte gjør gamle
    /// rader ikke-sammenlignbare med nye, men v1 av spiken har ingen automatisk re-embedding/
    /// invalidering (se docs/13-backlog.md), kun dette feltet til manuell diagnose.</summary>
    public required string Modell { get; set; }

    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

public sealed class RettskildeReferanseEntitet
{
    public Guid Id { get; set; }
    public Guid FraNodeId { get; set; }
    public Guid TilRettskildeId { get; set; }
    public required string TilEid { get; set; }

    /// <summary>
    /// 'import' (auto-fanget fra Lovdatas egne kryssreferanse-lenker under import) eller 'manuell'
    /// (lagt til av en bruker via referanser-UI-et, 2026-07-30). Kilde-referanser er skrivebeskyttet —
    /// se <see cref="HandbokForfatterTjeneste.FjernLovreferanseAsync"/>.
    /// </summary>
    public string Opprinnelse { get; set; } = "import";

    /// <summary>
    /// Posisjon (tegn-offset/lengde) for referansens synlige tekst i FraNode sin <c>Tekst</c> —
    /// gjør referansen klikkbar INNI selve løpeteksten (2026-07-30), ikke bare i den separate
    /// referanse-lista. Null for manuelt lagte referanser (peker ikke på noe bestemt tekstutdrag) og
    /// for de fåtallige import-referansene der parseren ikke fant et entydig treff.
    /// </summary>
    public int? TekstStart { get; set; }
    public int? TekstLengde { get; set; }
}

/// <summary>
/// Hjemmel-referanse (2026-08-30) — header-metadatafeltet &lt;dt class="basedOn"&gt;Hjemmel&lt;/dt&gt;
/// i Lovdatas egen HTML: hvilken paragraf i hvilken lov <see cref="RettskildeId"/> (typisk en
/// forskrift) er hjemlet i. DOKUMENTNIVÅ-metadata — bevisst en EGEN tabell, IKKE gjenbruk av
/// <see cref="RettskildeReferanseEntitet"/>: den siste er per-NODE (FraNodeId er NOT NULL, en konkret
/// paragraf/ledd/punkt i løpeteksten som lenker videre), mens en Hjemmel-referanse ikke har noen
/// egen node å feste seg til — den gjelder DOKUMENTET som helhet (se
/// <see cref="RegelIde.Kildekonvertering.RettskildeHjemmel"/> sin klassekommentar for full
/// begrunnelse, inkl. hvorfor feltet bekreftet KUN forekommer på forskrifter i fixture-korpuset).
/// <para>
/// <see cref="HjemmelRettskildeId"/> løses/opprettes ved import med NØYAKTIG samme mekanisme som
/// <see cref="RettskildeReferanseEntitet.TilRettskildeId"/> (§3.1 steg 6 — se
/// RettskildeImportTjeneste.FinnEllerOpprettReferanseStubAsync): enten en allerede importert primær-
/// rettskilde, eller en referanse-stub (importrolle='referanse', Status='Utkast') som senere
/// forfremmes automatisk den dagen loven selv importeres. «Ingen gjettet fallback»: en stub er ALDRI
/// synlig i den vanlige rettskilde-lista (Status != 'Utkast'-filteret i HentAlleRettskilder), og gir
/// derfor ingen automatisk lenke/kobling i UI-et før loven faktisk er importert — <see cref="HjemmelEid"/>
/// (ren tekst, samme paragraf-eId-format som <see cref="RettskildeNodeEntitet.Eid"/>) er uansett alltid
/// lagret, uavhengig av om målet er importert ennå.
/// </para>
/// </summary>
public sealed class RettskildeHjemmelEntitet
{
    public Guid Id { get; set; }

    /// <summary>Dokumentet (typisk en forskrift) hvis header-metadata Hjemmel-feltet ble funnet i.</summary>
    public required Guid RettskildeId { get; set; }

    /// <summary>"{lov-eli}/§X-Y" — eller, fra 2026-09-10 (issue #217), "{lov-eli}/§X-Y/ledd-N" når
    /// kilden presiserer et ledd OG den ledd-noden finnes i den refererte loven. Se klassekommentaren
    /// og LovdataIdentifikatorer.ParagrafEid.</summary>
    public required string HjemmelEid { get; set; }

    /// <summary>Loven (primær ELLER referanse-stub) — se klassekommentaren.</summary>
    public required Guid HjemmelRettskildeId { get; set; }

    /// <summary>Bevarer header-feltets egen rekkefølge (§1-2, §1-3, … i kildeorden), kun for visning.</summary>
    public int Sorteringsrekkefolge { get; set; }

    /// <summary>
    /// [Ny, hjemmel-presisjon-runden, 2026-09-10, issue #217] Den delen av presiseringen kilden oppgav
    /// som IKKE kunne løses til en ekte node, i nodeform («ledd-4», «bokstav-a») — ellers <c>null</c>,
    /// fordi presisjonen da ligger i <see cref="HjemmelEid"/> selv.
    ///
    /// <para>
    /// Feltet finnes for at et tap skal være SYNLIG i stedet for stille (issue #217 kriterium 2). To
    /// grunner til at en presisering ikke løses, og begge er legitime: loven er ikke importert ennå
    /// (hjemmelen peker på en referanse-stub uten noder), eller kilden presiserer dypere enn
    /// nodetreet vårt går. Nodetreet har målt <c>paragraf</c>, <c>ledd</c>, <c>punkt</c> og
    /// <c>kapittel</c> — det finnes INGEN <c>bokstav</c>- eller <c>setning</c>-noder, så
    /// «ledd/3/bokstav/a» løses til ledd-noden og «bokstav/a» blir stående her. Det er en dokumentert
    /// avgrensning for denne runden, ikke en uavklart mangel.
    /// </para>
    /// </summary>
    public string? UlostPresisering { get; set; }
}

/// <summary>
/// Endring-referanse (2026-09-02) — header-metadatafeltet &lt;dt class="changesToDocuments"&gt;Endrer&lt;/dt&gt;
/// i Lovdatas egen HTML: hvilke(t) andre dokument(er) <see cref="RettskildeId"/> ENDRER.
/// DOKUMENTNIVÅ-metadata, strukturelt identisk med <see cref="RettskildeHjemmelEntitet"/> (samme
/// stub-mekanisme via RettskildeImportTjeneste.FinnEllerOpprettReferanseStubAsync), men en EGEN,
/// semantisk MOTSATT relasjon (Hjemmel = «hjemlet i», Endring = «endrer») — bevisst IKKE gjenbruk av
/// samme tabell, se <see cref="RegelIde.Kildekonvertering.RettskildeEndring"/> sin klassekommentar for
/// full begrunnelse, inkl. hvorfor <see cref="EndringEid"/> her ALLTID er en dokument-ELI, aldri en
/// paragraf-eId (til forskjell fra <see cref="RettskildeHjemmelEntitet.HjemmelEid"/>).
/// </summary>
public sealed class RettskildeEndringEntitet
{
    public Guid Id { get; set; }

    /// <summary>Dokumentet som ENDRER — header-metadata sitt "Endrer"-felt ble funnet i dette dokumentets header.</summary>
    public required Guid RettskildeId { get; set; }

    /// <summary>Dokument-ELI-en til dokumentet som blir endret — se klassekommentaren.</summary>
    public required string EndringEid { get; set; }

    /// <summary>Det endrede dokumentet (primær ELLER referanse-stub) — se klassekommentaren.</summary>
    public required Guid EndringRettskildeId { get; set; }

    /// <summary>Bevarer header-feltets egen rekkefølge i kildeorden, kun for visning.</summary>
    public int Sorteringsrekkefolge { get; set; }
}

/// <summary>
/// [Ny, issue #395, 2026-10-23] Del 1: én disposisjonstype for én rettskilde — HVA slags vedtak kilden er (oppretter den et organ,
/// gir den et nytt navn, overfører den ansvar, delegerer den myndighet, er den en instruks, setter den noe i kraft, eller er den en
/// vanlig regulering). En kilde kan ha flere typer (FOR-2004-10-01-1304 oppretter, nedlegger, gir nytt navn og overfører
/// lovansvar). Ingen rad = UKLASSIFISERT: klassifiseringen gjetter ikke (CLAUDE.md §8).
/// <para>
/// Lukket liste (<see cref="Disposisjonstyper.Alle"/>, CHECK <c>ck_rettskilde_disposisjonstyper_type</c>). Hver rad sier hvordan
/// den er kommet fram (<see cref="Kilde"/>: <c>tittel</c> | <c>monster</c> | <c>ki</c> | <c>manuell</c>), regelen som slo til, treffet i
/// teksten, og kunnskapsstatus i vokabularet fra docs/33 §4.6. Tittel- og mønsterregler gir <c>normalisering</c>: typen følger av
/// ordformen etter en navngitt regel, ikke av en tolkning.
/// </para>
/// </summary>
public sealed class RettskildeDisposisjonstypeEntitet
{
    public Guid Id { get; set; }
    public required Guid RettskildeId { get; set; }
    public required string Disposisjonstype { get; set; }
    public required string Kilde { get; set; }

    /// <summary>Regelen som slo til, f.eks. <c>tittel:delegering</c> eller <c>monster:navn-endres-til</c>.</summary>
    public required string Regel { get; set; }

    /// <summary>Teksten regelen traff (tittelen eller leddet, avkortet), slik at en kontrollør ser grunnlaget uten å slå opp.</summary>
    public string? Treff { get; set; }

    /// <summary>eId-en til noden mønsteret traff i. NULL for tittelregler.</summary>
    public string? NodeEid { get; set; }

    public required string Kunnskapsstatus { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Global (ikke virksomhets-scopet) konfigurasjon av hvilke tag-kinds som finnes — erstatter en
/// tidligere hardkodet liste (2026-07-25). Bevisst ikke en generisk nøkkel/verdi-Settings-ramme ennå,
/// kun denne ene konkrete tabellen — utvides til noe bredere når flere konfigurerbare ting faktisk
/// dukker opp.
/// </summary>
public sealed class TaggKindKonfigurasjonEntitet
{
    public Guid Id { get; set; }
    public required string Kode { get; set; } // 'begrep' | 'tjeneste' | 'vilkar' | 'regel' | ... (utvidbart)
    public required string Navn { get; set; } // "Begrep"
    public required string Farge { get; set; } // Designsystemet-fargerolle: accent/info/warning/success/...
    public int Sorteringsrekkefolge { get; set; }
    public bool Aktiv { get; set; } = true;
}

public sealed class TekstTaggEntitet
{
    public Guid Id { get; set; }

    /// <summary>
    /// Ikke nullable, i motsetning til RettskildeEntitet.VirksomhetId — en tagg er alltid en
    /// virksomhets eget arbeidsprodukt, selv når den peker på en delt/nasjonal rettskilde. To
    /// virksomheter kan tagge samme lovparagraf ulikt (forskjellige vilkår/begreper), så taggen
    /// arver ikke synlighet fra RettskildeId.
    /// </summary>
    public required Guid VirksomhetId { get; set; }

    public Guid RettskildeId { get; set; }
    public required string NodeEid { get; set; }
    public int StartOffset { get; set; }
    public int EndOffset { get; set; }
    public required string QuotePrefix { get; set; }
    public required string QuoteExact { get; set; }
    public required string QuoteSuffix { get; set; }
    public required string NodeTekstHash { get; set; }
    /// <summary>
    /// Tagg-LAGET markeringen hører til — brukerens lagvelger over lovteksten. Verdisettet er
    /// data-styrt via <see cref="TaggKindKonfigurasjonEntitet"/> (seedet i Program.cs), ikke hardkodet:
    /// <c>'begrep'</c> | <c>'tjeneste'</c> | <c>'vilkar'</c> | <c>'regel'</c> | <c>'virksomhet'</c>.
    /// </summary>
    public required string Kind { get; set; }

    /// <summary>
    /// Entiteten taggen peker på. NULL inntil noe faktisk er koblet (byggesteg 2/4 — se
    /// docs/06-veikart.md). Hvilken TABELL iden ligger i bestemmes av <see cref="Kind"/>, og
    /// <see cref="TekstTaggTjeneste.KobleTilEntitetAsync"/> er den ENE autoritative kilden for den
    /// avbildningen:
    /// <list type="bullet">
    ///   <item><c>'begrep'</c> → <see cref="BegrepEntitet"/></item>
    ///   <item><c>'tjeneste'</c> → <see cref="TjenesteEntitet"/></item>
    ///   <item><c>'vilkar'</c> → <see cref="VilkarEntitet"/></item>
    ///   <item><c>'regel'</c> → <see cref="RegelnodeEntitet"/></item>
    ///   <item><c>'virksomhet'</c> → <see cref="BegrepEntitet"/> med
    ///     <see cref="BegrepEntitet.Begrepskategori"/> = <c>'virksomhet'</c> — altså NAVNEFORMEN, se under</item>
    /// </list>
    ///
    /// <para>
    /// <b>[ENDRET — navneform-kjede-runden, 2026-09-08] <c>Kind='virksomhet'</c> peker nå på
    /// NAVNEFORMEN, ikke på <see cref="Virksomhet"/>.</b> Runden før (#204) lot RefId peke DIREKTE på
    /// <c>Virksomhet.Id</c>. Johann så resultatet live og pekte på at mellomleddet manglet: han
    /// «hadde forventet at navneform "Karasjok" vises som Tagg og refererer til navneform "Karasjok
    /// kommune" som igjen er koblet til virksomhet». Kjeden skal være
    /// <c>tagget tekst «Karasjok» → navneform → virksomhet</c>, fordi det er NAVNEFORMEN som bærer
    /// <see cref="BegrepEntitet.Navneformgrunn"/> (<c>'kortform'</c> her): at «Karasjok» er en kortform
    /// og ikke virksomhetens offisielle navn er en opplysning om selve navnet, ikke om virksomheten.
    /// </para>
    ///
    /// <para>
    /// Med RefId rett på virksomheten var mellomleddet ikke gjenfinnbart fra taggen uten et gjettet
    /// oppslag på <c>QuoteExact == navneform.Term</c> — og et slikt oppslag er tvetydig i nettopp det
    /// tilfellet navneformer finnes for: SYNONYMER. Flere navneformer kan peke på samme virksomhet
    /// («Fylkesmann»/«Statsforvalter»), og da kan man ikke lese ut av en virksomhet-peker HVILKEN
    /// navneform teksten faktisk brukte. Nå er det eksplisitt i raden.
    /// </para>
    ///
    /// <para>
    /// <b><see cref="Kind"/> heter fortsatt <c>'virksomhet'</c></b>, bevisst: det er navnet på
    /// tagg-LAGET i brukerens lagvelger (innført i #204, og det laget kjenner saksbehandleren igjen).
    /// Betydningen er nå «denne teksten er en NAVNEFORM FOR en virksomhet» i stedet for «denne teksten
    /// peker rett på en virksomhet». Dette følger samme prinsipp som docs/09 §16 låser for grupper —
    /// «ingen ny <c>kind</c>»: hva en tagg egentlig sikter til avgjøres av REFERANSEMÅLET, ikke ved å
    /// oppfinne et nytt lag. Virksomheten nås fortsatt i ett hopp videre, via navneformens
    /// <see cref="BegrepEntitet.VirksomhetReferanseId"/>.
    /// </para>
    ///
    /// <para>
    /// Eksisterende rader ble flyttet av <see cref="VirksomhetTaggNavneformBackfillTjeneste"/> (kjøres
    /// ved oppstart) — den dokumenterer også hva som skjer med en rad som ikke lar seg flytte.
    /// </para>
    /// </summary>
    public Guid? RefId { get; set; }
    public string Entitetsstatus { get; set; } = "gjeldende";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }

    /// <summary>
    /// quoteSelector-relokering ved reimport (2026-07-29, docs/05-arkitektur-og-nfk.md §3.1) — satt til
    /// true når <see cref="RettskildeImportTjeneste"/> ikke klarte å finne et entydig treff for
    /// <see cref="QuoteExact"/> i en ny rettskilde-versjon (verken samme eid+uendret tekst_hash, eller
    /// nøyaktig ett substring-treff). Taggen forblir da koblet til den nå 'erstattede' gamle raden —
    /// sitatkonteksten er fortsatt inspiserbar, men peker ikke lenger på gjeldende tekst.
    /// </summary>
    public bool KreverGjennomgang { get; set; }

    /// <summary>
    /// [Ny, oppdraget 2026-12-18 «tagg alt», docs/39 §3] Hvor taggen kommer fra: <see cref="TaggKilder"/> (<c>manuell</c> | <c>fasit</c> |
    /// <c>monster</c> | <c>ki</c> | <c>forekomst</c>). NULL = laget før kilden ble lagret, og ikke kjent. Ingen etterfylling med gjetting (CLAUDE.md
    /// §8): en tagg som er laget før migreringen, står som «ikke registrert».
    /// </summary>
    public string? Kilde { get; set; }

    /// <summary>[Ny, docs/39 §3] Detaljen bak <see cref="Kilde"/>: oppdagelseskilden (<c>monster:tagging-klasse</c>,
    /// <c>ki:&lt;modell&gt;:aktorer-uten-hjemmel</c>) eller forekomsten (<c>forekomst:&lt;id&gt;</c>). NULL for manuelle tagger.</summary>
    public string? KildeDetalj { get; set; }
}

/// <summary>[Ny, docs/39 §3] Verdiene i <see cref="TekstTaggEntitet.Kilde"/>, og hvordan en oppdagelseskilde på en kant eller navneform
/// oversettes til en taggkilde.</summary>
public static class TaggKilder
{
    public const string Manuell = "manuell";
    public const string Fasit = "fasit";
    public const string Monster = "monster";
    public const string Ki = "ki";
    public const string Forekomst = "forekomst";

    public static readonly string[] Alle = [Manuell, Fasit, Monster, Ki, Forekomst];

    /// <summary>Kilder fra en delt prosess. Taggene er nasjonale opplysninger om teksten og vises for alle brukere (docs/39 §3.3).</summary>
    public static bool ErDelt(string? kilde) => kilde is Fasit or Monster or Ki or Forekomst;

    /// <summary>Oppdagelseskilden (<c>monster:…</c>, <c>ki:…</c>, <c>fasit:…</c>, <c>manuell</c>) som taggkilde. Ukjent prefiks gir NULL, ikke en
    /// gjetning.</summary>
    public static string? FraOppdagelseskilde(string? oppdagelseskilde) => oppdagelseskilde switch
    {
        null => null,
        "manuell" => Manuell,
        _ when oppdagelseskilde.StartsWith("monster:", StringComparison.Ordinal) => Monster,
        _ when oppdagelseskilde.StartsWith("ki:", StringComparison.Ordinal) => Ki,
        _ when oppdagelseskilde.StartsWith("fasit:", StringComparison.Ordinal) => Fasit,
        _ when oppdagelseskilde.StartsWith("forekomst:", StringComparison.Ordinal) => Forekomst,
        _ => null,
    };
}

/// <summary>
/// Tjeneste (CPSV-AP-NO, docs/03-domenemodell.md §1.5) — byggesteg 2. Samme basemetadata-mønster som
/// <see cref="RettskildeEntitet"/> og samme 5-verdis statusløp (§3.1: utkast → under_revisjon →
/// validert → publisert → tilbaketrukket/arkivert), IKKE Rettskildes enklere 3-verdis status.
/// <see cref="Hendelser"/>/<see cref="Tjenesteavhengigheter"/> lagres som jsonb-lister (samme mønster
/// som <see cref="HandbokKommentarMetadataEntitet.UnderoverskrifterJson"/>) — verdiobjekter uten egen
/// queryable rad, siden ingen skjerm trenger inkrementell CRUD på enkeltelementer (i motsetning til
/// <see cref="KodelisteKodeEntitet"/>, der "Ny kode"-knappen krever nettopp det).
/// </summary>
public sealed class TjenesteEntitet
{
    public Guid Id { get; set; }

    /// <summary>
    /// Eieren. [ENDRET, barnehagedemoen PR 2, docs/17 §5.3 alternativ C og §12] NULL betyr samlenivå: en mastertjeneste uten eier
    /// (<see cref="Tjenestenivaa"/> = master). Påkrevd for instanser (CHECK ck_tjenester_nivaa_konsistens).
    /// </summary>
    public Guid? VirksomhetId { get; set; }

    /// <summary>[Ny, barnehagedemoen PR 2, docs/17 §5.3] «master» (samlenivå, eierløs) eller «instans» (en virksomhets egen tjeneste).
    /// Eksplisitt, ikke utledet av at VirksomhetId er NULL. Eksisterende rader er instanser.</summary>
    public string Tjenestenivaa { get; set; } = Tjenestenivaer.Instans;

    /// <summary>[Ny, barnehagedemoen PR 2, docs/17 §5.3 lest etter docs/20, se docs/17 §12] Bare på master: koden i KL-FORVALTNINGSNIVA
    /// masteren gjelder for (for eksempel «kommune»). En virksomhet med samme <see cref="Virksomhet.Forvaltningsniva"/> yter tjenesten.</summary>
    public string? GjelderForvaltningsniva { get; set; }

    /// <summary>[Ny, barnehagedemoen PR 2, docs/17 §5.3] Bare på instans: masteren instansen er knyttet til. Ren kobling, ingen feltarv (§5.1).</summary>
    public Guid? MasterTjenesteId { get; set; }

    /// <summary>[Ny, barnehagedemoen PR 2, Johanns avgjørelse 2026-12-02] Hvem som har godkjent raden, med samme ordliste som
    /// strukturkantene (godkjent, faglig_vurdert, maskinelt_foreslatt, manuelt_foreslatt, avvist). Egen akse, atskilt fra
    /// publiseringsløpet i <see cref="Status"/>. NULL = ikke vurdert (eldre rader).</summary>
    public string? Godkjenning { get; set; }

    /// <summary>[Ny, barnehagedemoen PR 2] Hvor raden kommer fra, for eksempel <c>fasit:tjenester/barnehageloven.json:t01</c>. Samme form som
    /// strukturkantenes oppdagelseskilde, slik at «Fra fasiten, faglig vurdert» kan vises (docs/09 §46).</summary>
    public string? OppdagelsesKilde { get; set; }

    /// <summary>[Ny, barnehagedemoen PR 2] Kjente hull fra fasiten, i klartekst (for eksempel «loven sier ikke hvem som tildeler plass i private
    /// barnehager»). Vises som hull, ikke som data (CLAUDE.md §8).</summary>
    public List<string> KjenteHull { get; set; } = [];

    /// <summary>[Ny, kommunale mastertjenester 2026-12-24, docs/41 §3] Er tjenesten lovpålagt? true for en plikt, false for en kompetanse
    /// eller en tilleggstype (kommunens eget tilbud). NULL = ikke vurdert (alle eldre rader).</summary>
    public bool? Lovpalagt { get; set; }

    /// <summary>[Ny, docs/41 §3] plikt | kompetanse | tillegg (CHECK). Skiller «loven pålegger kommunen» fra «loven lar kommunen» og «ikke i loven».</summary>
    public string? Pliktart { get; set; }

    /// <summary>[Ny, docs/41 §3] Bare på master: hvor mye tjenesten kan variere mellom kommunene. nasjonalt_lik | lokalt_skjonn |
    /// lokal_forskrift_mulig | lokal_forskrift_pakrevd (CHECK). Formål og resultat er de samme; det er vilkårene som varierer.</summary>
    public string? LokalVariasjonNiva { get; set; }

    /// <summary>[Ny, docs/41 §3] Bare på master: hjemmelen for en lokal forskrift, i klartekst («forurensningsloven § 30 og § 34»).</summary>
    public string? LokalForskriftHjemmel { get; set; }

    /// <summary>[Ny, juristrunden 2026-12-24, docs/41 §3] Bare på master: kommuneplanens arealdel og reguleringsplaner styrer utfallet. Planer er
    /// ikke forskrifter, men er rettslig bindende og varierer per kommune.</summary>
    public bool? StyresAvLokalPlan { get; set; }

    /// <summary>[Ny, juristrunden 2026-12-24, avgjørelse 4] Bare på master: hvor kommunens myndighet kommer fra. lov_direkte | forskrift_tillagt |
    /// delegert_statlig (CHECK).</summary>
    public string? Myndighetskilde { get; set; }

    /// <summary>[Ny, juristrunden 2026-12-24, avgjørelse 6] Bare på master: heimelen for lokal pris (gebyr eller egenbetaling), i egen fasett slik
    /// at prisen ikke trekker variasjonsnivået opp.</summary>
    public string? LokalPrisHjemmel { get; set; }

    /// <summary>[Ny, avgjørelse 6] Formen for den lokale prisen: forskrift, regulativ eller vedtak (fri tekst fra fasiten).</summary>
    public string? LokalPrisForm { get; set; }

    /// <summary>[Ny, docs/41 §3] De ytre listene tjenesten står i (KS, Digdir, FKB …), som koder fra fasiten. Bare til sammenligning.</summary>
    public List<string> YtreLister { get; set; } = [];

    /// <summary>[Ny, docs/41 §3] Merknader fra fasiten, for eksempel «gjelder ikke alle kommuner» (docs/17 §11: bare som merknad).</summary>
    public List<string> Merknader { get; set; } = [];

    public required string Tittel { get; set; }
    public string? Beskrivelse { get; set; }
    public string? KompetentMyndighet { get; set; }
    public string? Output { get; set; }
    public string? Tjenestetype { get; set; }

    /// <summary>Endret fra <c>string?</c> 2026-08-20 (Rettighet/Handling-modellrunden) — samme
    /// listeform som <see cref="Kanaler"/>/<see cref="Sprak"/> på denne entiteten, for å dekke flere
    /// målgrupper uten å presse dem inn i én fri tekststreng.</summary>
    public List<string> Malgruppe { get; set; } = [];
    public List<string> Kanaler { get; set; } = [];
    public string? Kostnad { get; set; }
    public string? Behandlingstid { get; set; }
    public string? Kontaktpunkt { get; set; }
    public string? KonsekvensVedBrudd { get; set; }
    public List<string> Sprak { get; set; } = [];

    /// <summary>Nytt 2026-08-20 — livshendelse(r) tjenesten hører til (f.eks. "Starte og drive en
    /// bedrift"), atskilt fra <see cref="Tjenesteomrade"/> (fagområdet). Ikke koblet mot noe eksternt
    /// LOS-vokabular ennå — fri tekst.</summary>
    public List<string> Livshendelser { get; set; } = [];

    /// <summary>Nytt 2026-08-20 — Digdirs LOS-klassifisering (felles vokabular for klassifisering av
    /// offentlige tjenester og ressurser). Ikke koblet mot det faktiske LOS-vokabularet ennå (LOS 4 er
    /// varslet, ikke lansert) — fri tekst i mellomtiden.</summary>
    public string? LosKlassifisering { get; set; }

    /// <summary>Nytt 2026-08-20 — innbyggervennlig tema/kategori (f.eks. "Næring, salg og servering").
    /// Egen, egen akse fra <see cref="LosKlassifisering"/> — de to kan gi ulike svar for samme rad.</summary>
    public string? Tjenesteomrade { get; set; }

    /// <summary>Nytt 2026-08-20 (Tjenestedetalj-runden) — rettighetstype (myndighetsutøvelse/ytelse/...),
    /// valideres mot <c>TjenesteregisterTjeneste.GyldigeRettighetstyper</c>. Fra
    /// serveringsbevilling-modell-forslag.json sitt "type"-felt.</summary>
    public string? Type { get; set; }

    /// <summary>Nytt 2026-08-20 — formålsteksten (typisk lovens eget "§1 Formål"-avsnitt), atskilt fra
    /// <see cref="Beskrivelse"/> som allerede har et annet, kortere, teknisk-notat-aktig innhold.</summary>
    public string? Formal { get; set; }

    /// <summary>Nytt 2026-08-20 — rettighetens rike, forfattede innholdsseksjoner (tidspunkt/frister,
    /// innsender, vedlegg, veiledning, hva rettigheten innebærer, osv.), fra
    /// serveringsbevilling-modell-forslag.json sin rettigheter[].innhold. Se
    /// <see cref="TjenesteInnholdInput"/> i TjenesteregisterTjeneste.cs for skjemaet. Nullable (ikke
    /// "{}"-default) — de fleste tjenester vil ikke ha dette utfylt, og en NOT NULL-kolonne uten
    /// defaultValueSql feiler mot en tabell som allerede har rader (samme feil som ble rettet på
    /// Livshendelser-migrasjonen).</summary>
    public string? InnholdJson { get; set; }

    /// <summary>Nytt 2026-08-27 (Tjenestedetalj-redesignrunden) — frie, egendefinerte
    /// innholdsseksjoner utover de faste <see cref="InnholdJson"/>-feltene ("+ Legg til eget
    /// innholdselement"). Samme JSON-strengmønster som <see cref="HandlingEntitet.VedleggJson"/> —
    /// en liste av <c>{id, tittel, tekst}</c>, deserialisert til
    /// <c>List&lt;EgetInnholdselementInput&gt;</c> (TjenesteregisterTjeneste.cs) i API-laget.
    /// Rekkefølgen i JSON-arrayet ER visningsrekkefølgen — ingen egen sorteringskolonne.
    /// <c>Id</c> genereres klientside og er stabil over lagringer, siden den kan være mål for en
    /// felt-nivå regelverksreferanse (<see cref="TjenesteRegelverksreferanseEntitet.Felt"/> =
    /// <c>"egneInnholdselementer.{id}"</c>).</summary>
    public string EgneInnholdselementerJson { get; set; } = "[]";

    public required string Status { get; set; } // 'utkast' | 'under_revisjon' | 'validert' | 'publisert' | 'tilbaketrukket' | 'arkivert'
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }

    /// <summary>
    /// Byggesteg 4 — lukker gapet fra byggesteg 2 ("vilkårskobling ... kommer i byggesteg 4",
    /// docs/06-veikart.md). Peker til rotnoden (alltid en Regelnode, INV-5) i tjenestens vilkårstre.
    /// </summary>
    public Guid? RotnodeId { get; set; }
}

/// <summary>
/// Nytt 2026-08-20 — en konkret handling tilknyttet en Rettighet (<see cref="TjenesteEntitet"/>):
/// søke, melde, klage, kontrolleres, osv. Vurdert mot <c>docs/18-vurdering-rettighet-samhandling-
/// modell.md</c> før bygging: en helt ny, parallell "Rettighet"-tabell ble avvist der (høy kostnad,
/// liten nytte mot bare 14 seedede Tjeneste-rader) — <see cref="TjenesteEntitet"/> ER Rettigheten,
/// utvidet. Handling er derimot genuint nytt, intet lignende fantes.
///
/// De rike underfeltene (kanaler/vedlegg/veiledningstekst/hjemmel/kostnad/behandlingstid/resultat/
/// arsaker) lagres som JSON-strenger, samme mønster som <see cref="VilkarEntitet.SkjonnsmomenterJson"/>
/// — verdiobjekter uten egen livssyklus, ingen "legg til én rad"-UI kreves i v1. Se
/// <see cref="JsonSerialiseringHjelper"/> for valideringen som allerede finnes for dette mønsteret.
///
/// <see cref="RotnodeId"/> er en EGEN, nullbar kobling til vilkårstreet — til forskjell fra
/// <see cref="TjenesteEntitet.RotnodeId"/> (som fortsatt gjelder Rettigheten som helhet). Tolkning:
/// en handling uten eget vilkårstre bruker Rettighetens; en handling MED eget vilkårstre overstyrer
/// det for sin egen saksbehandling (f.eks. en klage kan ha andre vilkår enn selve søknaden).
/// </summary>
/// <summary>[Ny, barnehagedemoen PR 2, docs/17 §12: tillegg] Nivåene til <see cref="TjenesteEntitet.Tjenestenivaa"/> og rollene til
/// <see cref="TjenestePremissEntitet.Rolle"/>.</summary>
public static class Tjenestenivaer
{
    public const string Master = "master";
    public const string Instans = "instans";

    public const string Ansvarlig = "ansvarlig";
    public const string Klageinstans = "klageinstans";
    public const string Deltaker = "deltaker";
    public static readonly string[] Roller = [Ansvarlig, Klageinstans, Deltaker];
}

/// <summary>
/// [Ny, barnehagedemoen PR 2, docs/17 §12: tillegg til docs/17, Johanns avgjørelse 2026-12-02] Et premiss for en tjeneste: en strukturkant
/// som sier hvem som er ansvarlig, klageinstans eller deltaker, med hjemmel og status fra kanten. Erstatter fritekst i
/// <see cref="TjenesteEntitet.KompetentMyndighet"/> for de tjenestene som har premisser. Tjenestens status er aldri sterkere enn det
/// svakeste premisset (docs/09 §47).
/// </summary>
public sealed class TjenestePremissEntitet
{
    public Guid Id { get; set; }
    public Guid TjenesteId { get; set; }
    public Guid StrukturkantId { get; set; }
    public required string Rolle { get; set; } // ansvarlig | klageinstans | deltaker
    public int Rekkefolge { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// [Ny, barnehagedemoen PR 3b, Johanns avgjørelse 2026-12-02] Et forslag om at et kommunalt skjema (en handling fra importen av kommunale
/// tjenester) hører til en mastertjeneste. Foreslått av en regel som leser navn og kategori (<c>data/fasit/tjenester/*-skjemaregler.json</c>),
/// med grunnlaget i klartekst. Når et menneske godkjenner, knyttes handlingen til kommunens instans av masteren (docs/17 §5.3: instans med
/// <see cref="TjenesteEntitet.MasterTjenesteId"/>), som opprettes ved behov. Et tvetydig skjema får ikke noe forslag (CLAUDE.md §8).
/// </summary>
public sealed class HandlingMasterforslagEntitet
{
    public Guid Id { get; set; }
    public Guid HandlingId { get; set; }
    public Guid MasterTjenesteId { get; set; }
    public required string Regel { get; set; }
    public required string Grunnlag { get; set; }
    public string Status { get; set; } = "Venter"; // Venter | Godkjent | Avvist | Erstattet (maskinen, docs/41 §5)
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }
}

public sealed class HandlingEntitet
{
    public Guid Id { get; set; }
    public required Guid TjenesteId { get; set; }
    public required string Navn { get; set; }

    /// <summary>Valideres mot <c>HandlingregisterTjeneste.GyldigeHandlingstyper</c> — ikke en
    /// DB-CHECK, samme "utvid med én kodelinje, ingen migrasjon"-holdning som
    /// <c>TjenesteavhengighetregisterTjeneste.GyldigeRel</c>.</summary>
    public required string Handlingstype { get; set; }

    /// <summary>Grov, ekte kategori hentet fra Oppgaveregisterets eget "bruksomraader[].navn"-felt
    /// (søknad_registrering/periodisk_rapportering/hendelsesrapportering) — Handlingstype er en finere
    /// underinndeling av denne. Valgfri: ikke alle handlinger er hentet fra en høstet kilde.</summary>
    public string? Bruksomraade { get; set; }

    /// <summary>'soker' | 'forvaltning' | 'tredjepart' — hvem som faktisk utfører handlingen.</summary>
    public string? UtfortAv { get; set; }

    /// <summary>Override av <see cref="TjenesteEntitet.RotnodeId"/> for denne ene handlingens
    /// saksbehandling — se klassekommentaren.</summary>
    public Guid? RotnodeId { get; set; }

    public string KanalerJson { get; set; } = "[]"; // [{kanal, adresse}]
    public string BehandlingstidJson { get; set; } = "{}"; // {frist, hjemmel}
    public string KostnadJson { get; set; } = "{}"; // {belop, hjemmel: [...]}
    public string VedleggJson { get; set; } = "[]"; // [{navn, kategori?, hjemmel}]
    public string VeiledningstekstJson { get; set; } = "[]"; // [{overskrift, innhold, hjemmel?}]
    public string ArsakerJson { get; set; } = "[]"; // [{arsak, hjemmel}] — kun for "bortfall"-type handlinger
    public string ResultatJson { get; set; } = "{}"; // {hva, bevisKanaler: [...]}

    public string? Merknad { get; set; }

    /// <summary>
    /// [Ny, 2026-08-22, <see cref="OppgaveregisterHandlingSeed"/>] Hvilken <see cref="EksternKildeEntitet"/>
    /// (Oppgaveregister-skjemaet) denne handlingen ble seedet fra — <c>null</c> for alle håndskrevne
    /// handlinger (de aller fleste i dag). Dette ER den idempotente re-kjørings-nøkkelen for seeden
    /// (matcher på denne, ikke på Navn — et skjemanavn kan endre seg mellom to høstinger av samme
    /// <see cref="EksternKildeEntitet.EksternId"/>), samme rolle som <see cref="EksternKildeEntitet.EksternId"/>
    /// spiller for høstelaget selv ett nivå ned.
    /// </summary>
    public Guid? EksternKildeId { get; set; }

    public required string Status { get; set; } // samme 7 verdier som TjenesteEntitet.Status (inkl. "foreslatt_av_ai")
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>Regelverksreferanse fra en Tjeneste til en rettskilde-node — samme form som <see cref="RettskildeReferanseEntitet"/>, egen tabell siden kilden er en Tjeneste, ikke en rettskilde-node.</summary>
public sealed class TjenesteRegelverksreferanseEntitet
{
    public Guid Id { get; set; }
    public Guid TjenesteId { get; set; }
    public Guid TilRettskildeId { get; set; }
    public required string TilEid { get; set; }

    /// <summary>
    /// Nytt 2026-08-27 (Tjenestedetalj-redesignrunden) — <c>null</c> = gjelder hele tjenesten (den
    /// flate listen i "Regelverksreferanser"-fanen, dagens/opprinnelige oppførsel). Satt = knyttet
    /// til ETT bestemt felt i "Innhold"-fanen — verdien er det ekte DTO-feltnavnet
    /// (<see cref="TjenesteEntitet"/>/<c>TjenesteInnholdInput</c> sine egne property-navn, med punktum
    /// for nestede felt, f.eks. <c>"innhold.hvaRettighetenInnebarer.kontrollOgTilsyn"</c>), eller
    /// <c>"egneInnholdselementer.{id}"</c> for et fritt innholdselement. Se den fulle,
    /// dokumenterte feltnøkkel-konvensjonen i TjenesteregisterTjeneste.cs. Bevisst IKKE en validert
    /// enum-liste her — egendefinerte innholdselementer har dynamiske id-er en fast liste ikke kan
    /// romme.
    /// </summary>
    public string? Felt { get; set; }
}

/// <summary>
/// [Ny, issue #286] Arbeidskø-rad: KI-foreslått kobling fra en EKSISTERENDE, gjeldende
/// <see cref="TjenesteEntitet"/> (som i dag har null <see cref="TjenesteRegelverksreferanseEntitet"/>-rader)
/// til en paragraf i en rettskilde. Samme "egen kandidatentitet med sitt eget Status/BehandletAv/
/// BehandletTidspunkt"-mønster som <see cref="BegrepDefinisjonRelasjonKandidatEntitet"/> (issue #212) —
/// BEVISST IKKE <see cref="ProveniensEntitet"/>/<c>TjenesteEntitet.Status</c>-mønsteret
/// <see cref="TjenesteforslagTjeneste"/> bruker for HELT NYE tjenester: her er tjenesten allerede en ekte,
/// gjeldende rad med sin egen, urelaterte statuslivssyklus — det er KUN selve KOBLINGEN som er til
/// vurdering, ikke tjenesten selv, akkurat som «definert likt som»-relasjonen i #212 er til vurdering
/// uavhengig av de to Begrep-radenes egne statuser.
/// <para>
/// Godkjenning oppretter en ekte <see cref="TjenesteRegelverksreferanseEntitet"/> via den allerede
/// eksisterende <see cref="TjenesteregisterTjeneste.KobleRegelverksreferanseAsync"/> — denne raden er
/// BARE arbeidskøen/revisjonssporet, aldri selve koblingen (samme todeling som kandidat- vs.
/// bekreftet-relasjon-tabellene i #212).
/// </para>
/// </summary>
public sealed class TjenesteRegelverksreferanseForslagEntitet
{
    public Guid Id { get; set; }
    public required Guid TjenesteId { get; set; }
    public required Guid TilRettskildeId { get; set; }
    public required string TilEid { get; set; }

    /// <summary>Alltid <c>null</c> i denne runden — forslaget gjelder kun den flate, hele-tjenesten-
    /// referansen (samme betydning som <see cref="TjenesteRegelverksreferanseEntitet.Felt"/> = <c>null</c>),
    /// aldri et enkeltfelt i "Innhold"-fanen. Feltet finnes likevel her (i stedet for å utelates helt) for
    /// å holde formen IDENTISK med <see cref="TjenesteRegelverksreferanseEntitet"/> — en fremtidig runde som
    /// ønsker felt-spesifikke forslag trenger da ingen skjemaendring, kun å faktisk sette verdien.</summary>
    public string? Felt { get; set; }

    /// <summary>KI-ens begrunnelse for hvorfor akkurat denne paragrafen er det rettslige grunnlaget —
    /// vist i køen slik at en saksbehandler kan vurdere forslaget uten selv å måtte lete opp og lese hele
    /// paragrafen først (samme «ingen ugjennomsiktig score alene»-prinsipp som #212 §AC3).</summary>
    public string? Begrunnelse { get; set; }

    public string Status { get; set; } = "Venter"; // 'Venter' | 'Godkjent' | 'Avvist'
    public string? AiForslagVersjon { get; set; }
    public string? KildeReferanserJson { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }
}

/// <summary>
/// [Ny, 2026-08-22, <see cref="OppgaveregisterHandlingSeed"/>] Regelverksreferanse fra en Handling til
/// en rettskilde — EKSAKT samme form/rolle som <see cref="TjenesteRegelverksreferanseEntitet"/>, egen
/// tabell siden kilden her er en Handling, ikke en Tjeneste (en handling kan ha en annen, mer spesifikk
/// hjemmel enn den overordnede rettighetens egen). <see cref="TilEid"/> er som HOVEDREGEL rettskildens
/// eget <see cref="RettskildeEntitet.Eli"/> (dokument-nivå — Oppgaveregisterets <c>henvisning</c>-fritekst
/// er for variert til å tolkes trygt i det generelle tilfellet, se <see cref="OppgaveregisterHandlingSeed"/>s
/// klassekommentar punkt (c)), men kan [ENDRET, issue #147, 2026-09-10] være en ekte paragraf-nodes
/// <see cref="RettskildeNodeEntitet.Eid"/> når <see cref="KildeHenvisningFritekst"/> lot seg trekke ut OG
/// bekrefte mot en faktisk importert node (punkt (c), tiltak 2) — samme "verifisert mot ekte struktur,
/// aldri gjettet"-prinsipp som resten av kodebasen. Frontend (<c>HandlingDetalj.tsx</c>) håndterer begge
/// formene allerede via <c>eidVisningstekst</c> (samme mekanisme som <see cref="TjenesteRegelverksreferanseEntitet"/>
/// alltid har brukt) — ingen frontend-endring var nødvendig for denne runden.
/// </summary>
public sealed class HandlingRegelverksreferanseEntitet
{
    public Guid Id { get; set; }
    public Guid HandlingId { get; set; }
    public Guid TilRettskildeId { get; set; }
    public required string TilEid { get; set; }

    /// <summary>
    /// [Ny, issue #147, 2026-09-10] Oppgaveregisterets rå <c>lovhjemler[].henvisning</c>- (eller nøstet
    /// <c>forskrifter[].henvisning</c>-)fritekst som ga opphav til denne referansen — f.eks. "§ 42",
    /// "§§ 21-4, 22-3", "Kapittel 5". Bevart VERBATIM (kun <c>Trim()</c>et) ved siden av <see cref="TilEid"/>
    /// selv når <see cref="TilEid"/> forble på dokument-nivå fordi fritekst ikke lot seg tolke trygt til
    /// én bestemt paragraf — se <see cref="OppgaveregisterHandlingSeed"/>s klassekommentar punkt (c),
    /// tiltak 1. Målt 2026-09-10 mot seedet dev-database: 838 av 1760 vellykkede dokument-koblinger
    /// hadde en slik fritekst som FØR denne runden ikke ble persistert noe sted i domenemodellen (kun
    /// i <see cref="EksternKildeEntitet.RaaJson"/>, ikke søkbar/visbar knyttet til selve raden). <c>null</c>
    /// når kildens <c>henvisning</c>-felt selv var <c>null</c> eller blank — IKKE en indikasjon på at
    /// noe gikk galt, kun at Oppgaveregisteret ikke oppga noen paragrafhenvisning for dette dokumentet.
    /// </summary>
    public string? KildeHenvisningFritekst { get; set; }
}

/// <summary>
/// [Ny, issue #290] Arbeidskø-rad: KI-foreslått OPPGRADERING av en <see cref="HandlingRegelverksreferanseEntitet"/>
/// fra dokumentnivå til paragrafnivå — samme kandidatkø-mønster/entitetsvalg som
/// <see cref="TjenesteRegelverksreferanseForslagEntitet"/> (issue #286), tilpasset Handling i stedet for
/// Tjeneste. Til forskjell fra Tjeneste-varianten (som foreslår en HELT NY kobling der det ikke fantes
/// noen) foreslår denne en OPPGRADERING av en referanse som ALLEREDE finnes på dokumentnivå (
/// <see cref="OppgaveregisterHandlingSeed"/> har allerede matchet rettskilden — se dens klassekommentar
/// punkt (c) — men fritekst-henvisningen var for kompleks for seedens egen enkle regex,
/// <see cref="HandlingRegelverksreferanseEntitet.KildeHenvisningFritekst"/> ELLER en spenn/liste-form som
/// "§§ 21-4, 22-3"). Kjøres derfor ALDRI for skjemaer der rettskilden selv ikke er importert
/// (<c>RettskildematcherIkkeFunnet</c> i seed-resultatet) — se
/// <see cref="HandlingRegelverksreferanseforslagTjeneste"/>s klassekommentar for kandidat-utvelgelsen.
/// <para>
/// Godkjenning OPPGRADERER den eksisterende <see cref="HandlingRegelverksreferanseEntitet"/>-radens
/// <see cref="HandlingRegelverksreferanseEntitet.TilEid"/> via den nye
/// <see cref="HandlingregisterTjeneste.OppgraderRegelverksreferanseTilParagrafAsync"/> — oppretter ALDRI
/// en søsterrad ved siden av (samme «unngå dobbel dokument-/paragrafnivå-rad»-prinsipp som seedens egen
/// oppgraderingslogikk, se <see cref="OppgaveregisterHandlingSeed"/>s dictionary-kommentar).
/// </para>
/// </summary>
public sealed class HandlingRegelverksreferanseForslagEntitet
{
    public Guid Id { get; set; }
    public required Guid HandlingId { get; set; }
    public required Guid TilRettskildeId { get; set; }

    /// <summary>Den FORESLÅTTE paragrafnivå-eId'en (kandidat, bekreftet mot en ekte
    /// <see cref="RettskildeNodeEntitet"/> FØR forslaget i det hele tatt opprettes — se
    /// <see cref="HandlingRegelverksreferanseforslagTjeneste"/>) — ALDRI dokumentnivå-Elien selv,
    /// til forskjell fra <see cref="HandlingRegelverksreferanseEntitet.TilEid"/> som kan være begge deler.</summary>
    public required string TilEid { get; set; }

    /// <summary>KI-ens begrunnelse for hvorfor akkurat denne paragrafen er det rettslige grunnlaget for
    /// handlingen (til forskjell fra f.eks. en ren "jf."-kryssreferanse nevnt i samme fritekst) — samme
    /// «ingen ugjennomsiktig score alene»-prinsipp som <see cref="TjenesteRegelverksreferanseForslagEntitet.Begrunnelse"/>.</summary>
    public string? Begrunnelse { get; set; }

    public string Status { get; set; } = "Venter"; // 'Venter' | 'Godkjent' | 'Avvist'
    public string? AiForslagVersjon { get; set; }
    public string? KildeReferanserJson { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }
}

/// <summary>
/// [Ny, 2026-08-27, Tjenestedetalj-redesignrunden] Sekundær "også brukt av"-kobling mellom en
/// <see cref="HandlingEntitet"/> og en ANNEN <see cref="TjenesteEntitet"/> enn den som eier den
/// ("Koble eksisterende handling" — søk blant ALLE tjenesters handlinger). IKKE eierskap:
/// <see cref="HandlingEntitet.TjenesteId"/> forblir uendret den ENE eier-referansen (forfatter,
/// sikkerhetsscoping i <c>HandlingregisterTjeneste</c>, tilbakelenken på <c>HandlingDetalj</c>-siden).
/// Denne tabellen er ren mange-til-mange, samme rolle for Handling som
/// <see cref="TjenesteHendelseEntitet"/> har for Hendelse — men her finnes ALLTID også en egen
/// eier utenfor koblingstabellen, siden en Handling (i motsetning til Hendelse) er forfattet
/// innhold, ikke et delt register fra dag én.
/// </summary>
public sealed class HandlingTjenesteEntitet
{
    public Guid Id { get; set; }
    public required Guid HandlingId { get; set; }
    public required Guid TjenesteId { get; set; }
}

/// <summary>
/// Hendelse (CPSV <c>cv:Event</c>/<c>cv:LifeEvent</c>/<c>cv:BusinessEvent</c>) — docs/03-domenemodell.md
/// §1.5, korrigert/avklart 2026-07-31 (docs/13-backlog.md §2.1). Et eget, DELT register — samme
/// nasjonal/lokal-mønster som <see cref="RettskildeEntitet.VirksomhetId"/>: <c>null</c> = nasjonal/delt
/// hendelse (f.eks. «Eierskifte»), satt = virksomhetens egen lokale hendelse. En Hendelse er alltid et
/// EKTE, eksternt fenomen som skjer MED en virksomhet (eierskifte, kontroll/tilsyn, brudd, avvikling)
/// — aldri en tjenestes eget resultat/utfall (f.eks. "Bestått Etablererprøve" hører IKKE hjemme her).
/// </summary>
public sealed class HendelseEntitet
{
    public Guid Id { get; set; }
    public Guid? VirksomhetId { get; set; }

    public required string Navn { get; set; }
    public required string Type { get; set; } // 'generell' (cv:Event) | 'livshendelse' (cv:LifeEvent) | 'virksomhetshendelse' (cv:BusinessEvent)
    public string? Beskrivelse { get; set; }

    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>
/// Klassifisering av en Tjeneste ved en Hendelse — ren, symmetrisk mange-til-mange-kobling
/// (<c>cpsv:isClassifiedBy</c>), INGEN lagret retning: to tjenester som deler samme Hendelse blir
/// dermed relaterte uten at én "forårsaker" den andre. Rettede, årsaksforklarte koblinger er
/// <see cref="TjenesteavhengighetEntitet"/>, et annet konsept.
/// </summary>
public sealed class TjenesteHendelseEntitet
{
    public Guid Id { get; set; }
    public required Guid TjenesteId { get; set; }
    public required Guid HendelseId { get; set; }
}

/// <summary>
/// Tjenesteavhengighet (docs/03-domenemodell.md §1.5) — én RETTET kant <c>FraTjenesteId → TilTjenesteId</c>
/// per relasjon (aldri to speilbilde-rader, se domenemodellens presisering 2026-07-31 tredje runde).
/// Bevisst løsere lagdeling enn regelgrafen — INGEN FK inn i Vilkårstreet (Vilkår/RegelnodeBarn/Datasett),
/// kun tjeneste-til-tjeneste. <see cref="HendelseId"/> er kun relevant (og valgfri der den er) når
/// <see cref="Rel"/> er <c>"utlost_av"</c> — den eneste rel-verdien som kobles til en konkret Hendelse.
/// <para>
/// (2026-08-19, `feature/tjenesteavhengighet-ekstern-referanse`) <see cref="FraTjenesteId"/> er ALLTID en
/// ekte tjeneste eid av kallerens egen virksomhet (kanten opprettes alltid FRA denne). Målet
/// («Til»-siden) er derimot ett av to: en ekte <see cref="TjenesteEntitet"/> (<see cref="TilTjenesteId"/>,
/// typisk en ANNEN virksomhets publiserte tjeneste — søkt opp via cross-tenant-søket), ELLER en
/// <see cref="EksternTjenestereferanseEntitet"/>-plassholder (<see cref="TilEksternReferanseId"/>) for en
/// tjeneste som ikke finnes som ekte rad i det hele tatt. NØYAKTIG ÉN av de to må være satt — håndhevet
/// BÅDE av <c>ck_tjenesteavhengigheter_ett_mal</c> (RegelIdeDbContext) OG defensivt i
/// <see cref="TjenesteavhengighetregisterTjeneste.OpprettAsync"/> (aldri stol på at CHECK-feilmeldingen
/// alene er lesbar for en bruker).
/// </para>
/// </summary>
public sealed class TjenesteavhengighetEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }

    public required Guid FraTjenesteId { get; set; }

    /// <summary>Nullable — nøyaktig én av denne og <see cref="TilEksternReferanseId"/> er satt, se klassekommentaren.</summary>
    public Guid? TilTjenesteId { get; set; }

    /// <summary>Nullable — nøyaktig én av denne og <see cref="TilTjenesteId"/> er satt, se klassekommentaren.</summary>
    public Guid? TilEksternReferanseId { get; set; }

    /// <summary>'forutsetning_for' | 'gir_mulighet_til' | 'utlost_av' | 'for' | 'avhengig_av' | 'input_til'.</summary>
    public required string Rel { get; set; }

    /// <summary>Kun satt (og kun meningsfullt) når <see cref="Rel"/> == "utlost_av".</summary>
    public Guid? HendelseId { get; set; }

    /// <summary>Fritekst-nyanse for kjente unntak/forbehold — ikke ment for egen betingelseslogikk (den hører hjemme i Til-tjenestens eget vilkårstre).</summary>
    public string? Beskrivelse { get; set; }

    public string Entitetsstatus { get; set; } = "gjeldende";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

// [FJERNET, issue #311 «Strukturmodell 6», 2026-10-07] VirksomhetRelasjonEntitet (tabellen
// virksomhet_relasjoner, docs/28/docs/29 §Del C) — navngitt relasjon mellom to bestemte virksomheter med
// Fra-/Til-visningsmaler. Erstattet av StrukturkantEntitet med Kategori = 'R' og SAMME typekode; alle
// rader er flyttet 1:1 (samme Id) av migrasjonen InnforStrukturkanttabell, og tabellen er droppet.
// Kommentar-feltet levde videre: uten hjemmel → StrukturkantEntitet.KildeUtenforKorpusTekst (det var
// nettopp det det ble brukt til — «bekreftet mot organisasjonskartet …»), med hjemmel →
// StrukturkantEntitet.Kommentar. Polaritet og avgrensning (#134), som denne tabellen manglet, finnes nå.

/// <summary>
/// Global konfigurasjon av gyldige typekoder for <see cref="StrukturkantEntitet.Typekode"/> (før #311:
/// <c>VirksomhetRelasjon.RelasjonsType</c>) og deres to retningsavhengige visningstekst-MALER (docs/29 §Del C).
/// [ENDRET, issue #311] Har nå <see cref="Kategori"/>: samme kode kan finnes i to kategorier
/// (<c>instruksjon</c> er både en R-relasjon og en K-kompetanse, docs/33 §4.3), så identiteten er
/// (Kategori, Kode). Startsettet står i <see cref="Strukturkanter.Startsett"/>. Samme, verifiserte driftsmønster som
/// <see cref="TaggKindKonfigurasjonEntitet"/>: seedes ved oppstart hvis tom, ÉN read-only GET-endepunkt,
/// INGEN admin-CRUD-UI i denne runden (verken tagg-kinds eller denne har det i dag — «admin-redigerbar»
/// betyr her «redigerbar med rå SQL av Johann uten kodeendring+redeploy», ikke en UI).
/// </summary>
public sealed class RelasjonsTypeKonfigurasjonEntitet
{
    public Guid Id { get; set; }
    /// <summary>[Ny, issue #311] R/K/P/M/O/A/G/I/T ([ENDRET, #353] + P) — se <see cref="Strukturkanter.Kategorier"/>. Rader som
    /// fantes før #311 fikk <c>'R'</c> i migrasjonen (de var alle relasjonstyper for VirksomhetRelasjon).</summary>
    public string Kategori { get; set; } = Strukturkanter.Relasjon;
    public required string Kode { get; set; } // 'klageinstans_for' | 'administrativt_underordnet' | 'forskrift' | 'medlem_av' | ... (utvidbart; [ENDRET #330] de gamle R-kodene underlagt/sekretariat/klageinstans/enhet_i/oppgaver_overfort_til er fjernet)
    public required string FraVisningsmal { get; set; } // "er underlagt {0}"
    public required string TilVisningsmal { get; set; } // "er eier/overordnet for {0}"
    public int Sorteringsrekkefolge { get; set; }
    public bool Aktiv { get; set; } = true;

    /// <summary>
    /// [Ny, issue #341, Johanns beslutning 2026-10-08 (hierarki med familier)] Kompetansefamilien til en K-type:
    /// struktur | oppnevning | styring | normgivning | kontroll | klage_overproving | vedtak | sanksjon
    /// (<see cref="Strukturkanter.Familier"/>, CHECK <c>ck_relasjonstype_konfigurasjon_familie</c>). Bare på K. NULL på
    /// <c>beslutning</c> (står øverst, over alle familiene) og på en type Johann ikke har plassert ennå.
    /// [ENDRET, issue #352, Johanns beslutning 2026-10-08] <c>personell</c> heter <c>oppnevning</c>.
    /// </summary>
    public string? Familie { get; set; }

    /// <summary>
    /// [Ny, issue #341, Johanns beslutning 2026-10-08] Forvaltningslovens perspektiv (§ 2: vedtak = forskrift +
    /// enkeltvedtak): <c>forskrift</c> | <c>enkeltvedtak</c> | <c>ikke_vedtak</c>. Hører til TYPEN, ikke kanten — se
    /// <see cref="Strukturkanter.FvlKategoriFor"/> for normgivning, der normformen avgjør. NULL = ikke avklart.
    /// </summary>
    public string? FvlKategori { get; set; }

    /// <summary>
    /// [Ny, issue #352-tillegg, Johanns beslutning 2026-10-08 (fasitkontrollen, domstolloven u17)] Gjelder kanten den
    /// ENKELTE SAKEN — hvordan organet settes i en sakstype — og ikke organet fast? Første bruk: G <c>settes_med</c>
    /// («I andre saker enn etter første ledd første punktum settes Høyesterett med fem dommere»), som ikke er organets faste
    /// medlemmer (<c>har_medlemmer</c>). En egenskap ved TYPEN (som familie og fvl-kategori), ikke ved kanten. false =
    /// organets faste struktur.
    /// </summary>
    public bool Saksavhengig { get; set; }

    /// <summary>
    /// [Ny, issue #367 AC6, docs/34 §5, docs/profil/03 §8] Kategorier bundet til en lov får gyldighetstid: <see cref="FvlKategori"/> følger
    /// definisjonene i <see cref="FvlKategoriHjemmel"/> (i dag forvaltningsloven 1967 § 2) fra <see cref="FvlKategoriGjelderFra"/> til
    /// <see cref="FvlKategoriGjelderTil"/>. Den nye forvaltningsloven (LOV-2025-06-20-81 § 7) er ikke i kraft («Kongen bestemmer»); når den
    /// trer i kraft, settes gjelder_til, og analyser som bygger på den gamle definisjonen, må vurderes på nytt. Migrasjonen satte
    /// gjelder_fra fra rettskildens ikrafttredelse i korpuset (1970-01-01), ellers NULL.
    /// </summary>
    public string? FvlKategoriHjemmel { get; set; }
    public DateOnly? FvlKategoriGjelderFra { get; set; }
    public DateOnly? FvlKategoriGjelderTil { get; set; }
}

/// <summary>
/// Plassholder-referanse til en tjeneste som IKKE finnes som en ekte <see cref="TjenesteEntitet"/>-rad
/// (2026-08-19, `feature/tjenesteavhengighet-ekstern-referanse`) — enten fordi den eiende organisasjonen
/// ikke er onboardet til Regel-IDE, eller fordi den ikke har modellert nettopp denne tjenesten ennå
/// (f.eks. "Registrer matbedriften din hos Mattilsynet", "Vandelskontroll fra Politiet/Skatteetaten" —
/// reelle offentlig-offentlig-avhengigheter en kommunes Serveringsbevilling har I DAG, der motparten
/// mest sannsynlig ALDRI blir en Regel-IDE-tenant).
/// <para>
/// <see cref="Organisasjonsnummer"/> er BEVISST bindingsnøkkelen (Johanns eksplisitte instruks: "gjerne
/// med org.nummer som binding slik at man kan se avhengighetene") — IKKE en <c>VirksomhetId</c>-FK, siden
/// den refererte organisasjonen kanskje aldri onboardes som en ekte <see cref="Virksomhet"/>. Nøkkelen er
/// likevel et EKTE organisasjonsnummer — ingen gjettet fallback for identifikatoren selv — nettopp slik at
/// en FREMTIDIG reell onboarding av samme organisasjon i prinsippet kunne gjenkjennes/forsones mot denne
/// raden. Den forsoningen er IKKE bygget nå (se docs/13-backlog.md) — kun nøkkelvalget som gjør den mulig
/// senere, uten at noe er gjettet i dag.
/// </para>
/// <para>
/// IKKE <see cref="EksternKildeEntitet"/> — det er det rå, bulk-høstede harvest-laget (Oppgaveregisteret
/// m.fl., hele JSON-blober per høstet post). Denne entiteten er et lett, formålsbygd plassholder-objekt,
/// opprettet ETT OM ETT fra en tjenesteavhengighet-kobling (idempotent match på
/// <see cref="Organisasjonsnummer"/>+<see cref="Navn"/>, se <see cref="TjenesteavhengighetregisterTjeneste.OpprettAsync"/>),
/// ikke noe høstet i bulk.
/// </para>
/// </summary>
public sealed class EksternTjenestereferanseEntitet
{
    public Guid Id { get; set; }
    /// <summary>
    /// [ENDRET, 2026-08-28, bulk-import-runden] Gjort nullbar — reell import-testdata (vielsesreisen,
    /// se data/eksempler/) avdekket eksterne motparter som er KONSEPTUELLE, ikke identifiserbare norske
    /// organisasjoner i det hele tatt («en utenlandsk vigselsmyndighet», «et allerede inngått
    /// registrert partnerskap») — de kan aldri få et ekte orgnummer, uansett hvor lenge man venter.
    /// Dette er BEVISST atskilt fra <see cref="Virksomhet.Organisasjonsnummer"/>, som fortsatt er
    /// `[LÅST]` som en EKTE, stabil BRREG-nøkkel (docs/17 §11) — denne endringen rører IKKE den
    /// beslutningen. Når orgnummer FAKTISK finnes, brukes det fortsatt som bindingsnøkkel akkurat som
    /// før (se <see cref="TjenesteavhengighetregisterTjeneste.OpprettAsync"/>); kun når det ikke
    /// finnes noe orgnummer i det hele tatt faller deduplisering tilbake til <see cref="Navn"/> alene.
    /// </summary>
    public string? Organisasjonsnummer { get; set; }
    public required string Navn { get; set; }
    public string? Url { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Håndbok-nivå rettskildeomfang (2026-07-31, docs/12-fasit-handbok-leveranse.md "Håndbok-nivå
/// rettskildeomfang") — hvilke rettskilder en håndbok som helhet omhandler (f.eks. alkoholloven +
/// alkoholforskriften + kommunens alkoholpolitiske retningslinje + forvaltningsloven), deklarert på
/// håndboken selv (<see cref="HandbokId"/> peker på håndbokens EGEN <see cref="RettskildeEntitet.Id"/>,
/// siden en håndbok IKKE har en egen tabell — den ER en RettskildeEntitet med
/// <c>Kildetype="Rundskriv"</c>, se <see cref="HandbokForfatterTjeneste.OpprettHandbokAsync"/>).
/// Distinkt fra <see cref="RettskildeReferanseEntitet"/>, som knytter et bestemt TEKSTUTDRAG
/// (<see cref="RettskildeReferanseEntitet.FraNodeId"/>) til en bestemt <c>eId</c> — dette feltet
/// deklarerer en hel rettskilde som relevant for håndboken, uten noen bestemt paragraf-presisjon.
/// </summary>
public sealed class HandbokRettskildeomfangEntitet
{
    public Guid Id { get; set; }
    public Guid HandbokId { get; set; }
    public Guid TilRettskildeId { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Begrep (SKOS, docs/03-domenemodell.md §1.3) — byggesteg 2. Samme basemetadata/statusløp-mønster
/// som <see cref="TjenesteEntitet"/>.
///
/// <para>
/// [ENDRET — virksomhetskatalog-runden, 2026-08-22, docs/20 §2.3/§2.4] <see cref="Begrepskategori"/>
/// er en ny, valgfri diskriminator: NULL betyr et ordinært fakta-/handlingsbegrep (opprinnelig, uendret
/// betydning — <see cref="VirksomhetId"/>/<see cref="Definisjon"/>/<see cref="Begrepstype"/> er da
/// fortsatt de facto påkrevd, validert i tjenestelaget, ikke en DB CHECK). `'virksomhet'` og `'gruppe'`
/// er de to opprinnelige nye kategoriene — DELT/nasjonal referansedata uten én eiende virksomhet, samme
/// mønster som <see cref="KodelisteEntitet"/>s `Type='ekstern-referanse'`. Derfor er
/// <see cref="VirksomhetId"/> nå NULLBAR (var påkrevd) — NULL for
/// `Begrepskategori IN ('virksomhet','gruppe','administrativ_inndeling')`, satt for alt annet.
/// [Ny, issue #203 pkt. 2] `'administrativ_inndeling'` er en TREDJE slik kategori, lagt til i denne
/// runden — se <see cref="Begrepskategori"/> sin egen kommentar for hva den betyr og hvordan den
/// scopes.
/// </para>
/// </summary>
public sealed class BegrepEntitet
{
    public Guid Id { get; set; }

    /// <summary>Påkrevd for ordinære fakta-/handlingsbegrep (§0.1 — et begrep er da virksomhetens eget
    /// arbeidsprodukt). NULL for <see cref="Begrepskategori"/> `'virksomhet'`/`'gruppe'` — delt,
    /// nasjonal referansedata uten én eiende virksomhet (docs/20 §2.3/§2.4).</summary>
    public Guid? VirksomhetId { get; set; }

    /// <summary>NULL = ordinært fakta-/handlingsbegrep (opprinnelig betydning, uendret). `'virksomhet'`
    /// = navneform brukt om en virksomhet i rettskildetekst (<see cref="Term"/> = navnet,
    /// <see cref="VirksomhetReferanseId"/> = hvilken). `'gruppe'` = et gruppebegrep tildelt konkrete
    /// virksomheter gjennom forskrift (<see cref="Term"/> = gruppenavnet, <see cref="LovkildeId"/> =
    /// hvilken lov — sammen utgjør de to gruppebegrepets identitet, docs/20 §2.4).
    /// <para>
    /// [Ny, issue #203 pkt. 2] `'administrativ_inndeling'` — et nasjonalt/fylkes-/kommunenivå
    /// (SSR-bekreftet, se <see cref="NavnekandidatOppdagelseTjeneste.KlassifiserAsync"/>), IKKE en
    /// institusjon/juridisk aktør. Samme scoping som `'gruppe'`: (<see cref="Term"/>,
    /// <see cref="LovkildeId"/>) sammen utgjør identiteten — besluttet med Johann 2026-09-10 (issue
    /// #203-kommentar), IKKE bare <see cref="Term"/> nasjonalt, fordi samme navn ("Østfold") kan opptre
    /// i flere ulike lover uavhengig av hverandre, akkurat som et gruppebegrep. Opprettes direkte ved
    /// godkjenning av en navnekandidat (<see cref="NavnekandidatOppdagelseTjeneste.GodkjennAsync"/>,
    /// gren parallell til `'gruppe'`), samme mekanisme som
    /// <see cref="VirksomhetsbegrepTjeneste.OpprettGruppebegrepAsync"/>.
    /// [FJERNET, issue #310] `'administrativ_inndeling'` er slått inn i `'omrade'` (0 rader lokalt
    /// 2026-10-07) — migrasjonen <c>InnforNodetypeakse</c> flytter eventuelle rader i andre miljøer.
    /// </para>
    /// <para>
    /// [Ny, issue #310 «nodetype-akse», 2026-10-07, docs/33 §4.1–4.2] `'gruppe'` var fire ting i én
    /// kasse — klasse, rolle, område og organ. De ekte begrepene er nå TYPENE: `'klasse'`, `'rolle'`,
    /// `'omrade'` og (mellomtilstand, fjernet igjen i #311 — organer er virksomheter) `'organ'`. Gruppefunksjonen
    /// (tildeling/medlemskap) er en EVNE alle disse har, ikke en egen type — se
    /// <see cref="Nodetyper.MedGruppefunksjon"/>. Den faste og den lovspesifikke identiteten fra #298
    /// gjelder alle. `'gruppe'` står fortsatt i CHECK-constrainten for rader i andre miljøer som ikke er
    /// reklassifisert, men ingen nye begrep får den verdien.
    /// </para></summary>
    public string? Begrepskategori { get; set; }

    /// <summary>Kun for <see cref="Begrepskategori"/> = `'virksomhet'` — hvilken virksomhet
    /// <see cref="Term"/> er en navneform for.</summary>
    public Guid? VirksomhetReferanseId { get; set; }

    /// <summary>
    /// [Ny, navneformgrunn-runden, 2026-09-07] BEGRUNNELSEN for at denne navneformen peker på
    /// <see cref="VirksomhetReferanseId"/> — kun meningsfull når <see cref="Begrepskategori"/> =
    /// `'virksomhet'`. Johanns bestilling ordrett: «når man kobler en navneform til en virksomhet så
    /// må det være mulig å angi grunnen til at det er der».
    /// <para>
    /// Lukket vokabular, håndhevet BÅDE av CHECK-constrainten `ck_begreper_navneformgrunn` (samme
    /// mønster som `ck_begreper_begrepskategori`) og av tjenestelaget
    /// (<see cref="VirksomhetsbegrepTjeneste.OpprettVirksomhetsbegrepAsync"/>):
    /// </para>
    /// <list type="bullet">
    /// <item><c>'gjeldende'</c> — gjeldende, offisielt navn (normaltilfellet).</item>
    /// <item><c>'utgatt'</c> — historisk/avløst navn som fortsatt STÅR i lovtekst (Arkivverket →
    /// Nasjonalarkivet, Vernepliktsverket → Forsvarets personell- og vernepliktssenter).</item>
    /// <item><c>'kortform'</c> — kontekstavhengig kortform («Suldal» betyr Suldal kommune her).</item>
    /// <item><c>'feilskriving'</c> — skrivefeil i KILDETEKSTEN («Matilsynet» med én t).</item>
    /// <item>[Ny, issue #378 B4] <c>'generisk'</c> — en generisk omtale («styret», «retten», «departementet»): én rad per term for
    /// hele korpuset, UTEN <see cref="VirksomhetReferanseId"/>. Hva den betyr, bindes per rettskilde i
    /// <see cref="NavneformBindingEntitet"/>. Settes bare av <see cref="GeneriskNavneformTjeneste"/>, aldri på en navneform for en
    /// bestemt virksomhet.</item>
    /// </list>
    /// <para>
    /// NULL = uspesifisert, og er en fullt gyldig verdi: alle rader som fantes før denne runden
    /// beholder NULL — ingen datamigrering, ingen gjettet verdi for historiske rader (samme «ikke
    /// funnet ≠ oppfunnet»-holdning som resten av kodebasen).
    /// </para>
    /// <para>
    /// VIKTIG SKILLE: dette feltet forklarer hvorfor en LEGITIM streng i lovteksten («Suldal»,
    /// «Matilsynet», «Arkivverket») peker der den peker — teksten skal IKKE skrives om. En
    /// regex-ARTEFAKT («Ø Suldal kommune», der en ledende Ø er limt inn fra en koordinat) er et helt
    /// annet problem, som løses ved å RETTE teksten via
    /// <c>PATCH /api/navnekandidater/{id}</c>. Ikke bland de to mekanismene.
    /// </para>
    /// </summary>
    public string? Navneformgrunn { get; set; }

    /// <summary>Kun for begrep med gruppefunksjon (<see cref="Nodetyper.MedGruppefunksjon"/> — før #310:
    /// `'gruppe'` ELLER `'administrativ_inndeling'`) — loven begrepet hører til. NULL = fast, nasjonalt
    /// begrep (#298). Del av begrepets IDENTITET sammen med
    /// <see cref="Term"/>, ikke bare metadata (docs/20 §2.4): samme navn i to ulike lover er to ulike
    /// rader.</summary>
    public Guid? LovkildeId { get; set; }

    /// <summary>
    /// [Ny, issue #312 «Strukturmodell 7: områderegister», 2026-10-08, docs/33 §4.1] Hva slags område et
    /// <see cref="Begrepskategori"/> = <c>'omrade'</c> er — <c>fylke</c>, <c>kommune</c>, <c>tettsted</c>,
    /// <c>lagsogn</c>, <c>lagdomme</c>, <c>helseregion</c> eller <c>annet</c> (<see cref="Omradetyper"/>, CHECK
    /// <c>ck_begreper_omradetype</c>). NULL for alle andre begrep, og for områder registrert for hånd før #312
    /// («forvaltningsområdet for samiske språk») — de er ikke del av registeret og har ingen kode.
    /// <para>
    /// Typen er nødvendig for oppslaget «gitt kommune X → fylke, lagsogn, lagdømme, helseregion»
    /// (<see cref="OmradeOppslagTjeneste"/>): alle disse er O-foreldre til kommunen, og uten typen kan ikke
    /// et fylke skilles fra et lagsogn med samme navn («Agder» er fylke, lagsogn og lagdømme, docs/33 §3 funn 3).
    /// </para>
    /// </summary>
    public string? Omradetype { get; set; }

    /// <summary>
    /// [Ny, issue #312] Koden i den autoritative inndelingen — kommunenummer/fylkesnummer fra Kartverket, eller
    /// SSR-stedsnummer for et tettsted. ATTRIBUTT, aldri identitet alene (docs/33 §4.1, docs/15 §3.3: Bergen var
    /// 1201 før 2020 og 4601 etter). Identiteten er (<see cref="Omradetype"/>, kode) blant GJELDENDE rader
    /// (<see cref="GyldigTil"/> IS NULL) — den delvise unike indeksen <c>ux_begreper_omrade_type_kode</c>. Navnet
    /// er bevisst ikke nøkkel: Herøy og Våler finnes to ganger hver, og Oslo er både fylke og kommune.
    /// NULL for områder teksten navngir uten kode (lagsogn, lagdømme, helseregion).
    /// </summary>
    public string? Omradekode { get; set; }

    /// <summary>
    /// [Ny, issue #384, Johanns beslutning 2026-10-16] Regelen medlemskapet i en KLASSE utledes etter, når det ikke registreres med
    /// M-kanter. Lukket vokabular (<see cref="Klasseregler.Alle"/>, CHECK <c>ck_begreper_medlemskapsregel</c>), og bare på
    /// <c>begrepskategori = 'klasse'</c>. Én gjeldende klasse per regel (<c>ux_begreper_medlemskapsregel</c>): klassen finnes på
    /// regelen, ikke på navnet. NULL = medlemskapet registreres for hånd (M-kanter), som før.
    /// <para>
    /// <c>omraderegister_kommune</c>: klassen «kommune» (kommuneloven § 2-1 første ledd). Medlemmene er kommunene i områderegisteret (Kartverkets
    /// inndeling, docs/33 §4.1) med sitt rettssubjekt — beregnet av <see cref="KlassemedlemskapTjeneste"/> hver gang, aldri lagret
    /// (samme prinsipp som den avledede domstolkjeden i #345). Hvert medlemskap har kunnskapsstatus <c>avledet</c> med territoriekanten
    /// som premiss.
    /// </para>
    /// </summary>
    public string? Medlemskapsregel { get; set; }

    /// <summary>
    /// [Ny, issue #384] Kunnskapsstatus (docs/profil/03 §5) for selve begrepet som modellutsagn — at klassen finnes og er hjemlet i
    /// <see cref="LovreferanseEid"/>. NULL = ikke vurdert (alle eksisterende rader). CHECK <c>ck_begreper_kunnskapsstatus</c>:
    /// <c>tekstfunn</c>/<c>normalisering</c> krever hjemmel (<see cref="LovreferanseEid"/>); <c>uavklart</c>/<c>omstridt</c> er lov uten.
    /// <c>fortolkning</c>, <c>eksternt_dokumentert</c>, <c>avledet</c> og <c>foreldet</c> avvises: begrepet har ingen felt for
    /// begrunnelse, tolkningsargumenter, kilde utenfor korpus eller premisser.
    /// </summary>
    public string? Kunnskapsstatus { get; set; }

    /// <summary>
    /// [Ny, issue #385 «aktøridentitet», 2026-10-16] Godkjenning av begrepet som modellutsagn — samme vokabular som strukturkantene
    /// (<see cref="Strukturkanter.Statuser"/>). Brukes i dag for NAVNEFORMER: en navneform kan være et forslag (fra lovteksten, aktørsveipet
    /// eller lasteren) som et menneske godkjenner. NULL = registrert før #385 (ingen godkjenningsakse fantes; raden var i bruk og regnes som
    /// gjeldende — ingen gjettet status, samme prinsipp som <see cref="Kunnskapsstatus"/>). Bare NULL og <c>godkjent</c> gir visningsnavn
    /// (<see cref="VirksomhetVisningsnavnTjeneste"/>). <c>avvist</c> settes sammen med <see cref="Entitetsstatus"/> = <c>arkivert</c>, så alle
    /// oppslag som ser på gjeldende rader, slipper den uten egen filter; raden slettes ikke.
    /// </summary>
    public string? Godkjenning { get; set; }

    /// <summary>[Ny, issue #385] Kilde utenfor korpus for begrepet (samme felt som strukturkantene, men med ÉN ELLER FLERE lenker i
    /// <see cref="KildeUtenforKorpusLenker"/>). Hjemmel i korpus er <see cref="LovkildeId"/> + <see cref="LovreferanseEid"/>. Ingen av dem
    /// og kunnskapsstatus <c>uavklart</c> = «hjemmel mangler», lagret som synlig hull.</summary>
    public string? KildeUtenforKorpusTekst { get; set; }
    /// <summary><see cref="Strukturkanter.KildeUtenforKorpusTyper"/>.</summary>
    public string? KildeUtenforKorpusType { get; set; }
    /// <summary><c>primaer</c> | <c>sekundaer</c>.</summary>
    public string? KildeUtenforKorpusDokumentasjon { get; set; }
    /// <summary>[Ny, issue #385 AC8] Én eller flere lenker til dokumentasjonen.</summary>
    public List<string>? KildeUtenforKorpusLenker { get; set; }
    /// <summary>[Ny, issue #385] Fritekst: hvorfor, hva som mangler (uavklart) eller regelen for normaliseringen.</summary>
    public string? Begrunnelse { get; set; }
    /// <summary>[Ny, issue #385] Påkrevd (minst ett) ved fortolkning — <see cref="Strukturkanter.Tolkningsargumenter"/>.</summary>
    public List<string>? Tolkningsargumenter { get; set; }
    /// <summary>[Ny, issue #385] Hvem/hva som foreslo raden: <c>veiviser</c>, <c>lovtekst:registernavn</c>, <c>aktorsveip:monster</c> …
    /// NULL på eldre rader.</summary>
    public string? OppdagelsesKilde { get; set; }
    /// <summary>[Ny, issue #385] Valgfri begrunnelse ved avvisning (bare når <see cref="Godkjenning"/> er <c>avvist</c>).</summary>
    public string? AvvisningBegrunnelse { get; set; }

    /// <summary>
    /// [Ny, issue #441 (Johanns avgjørelse 2026-10-30), bygget i #440 PR 2] Hva slags hjemmel navneformen har for at AKTØREN finnes:
    /// <c>oppretting</c> (bestemmelsen oppretter aktøren: «skal … ha et foreldreråd», «det skal være et forliksråd») eller <c>navnevedtak</c>
    /// (vedtaket gir aktøren navnet: departementenes navnevedtak fra livsløpet, docs/33 §5.9/§5.10). NULL = ikke vurdert eller ikke en slik
    /// hjemmel; en hjemmel der navnet bare står, er ikke en av dem. CHECK <c>ck_begreper_hjemmel_art</c> (og krever en hjemmel).
    /// Settes ved godkjenning i aktørkøen; de radene livsløpet skrev med hjemmel i navnevedtaket, er fylt inn i migrasjonen.
    /// </summary>
    public string? HjemmelArt { get; set; }

    public required string Term { get; set; } // skos:prefLabel
    public string? Definisjon { get; set; } // skos:definition — påkrevd for Begrepskategori=NULL, se klassekommentaren
    public string? LovreferanseEid { get; set; } // dct:source — validert mot RettskildeNoder ved lagring
    public List<string> GjelderFor { get; set; } = [];
    public Guid? KodelisteReferanseId { get; set; } // peker til verdiområde (§1.4)
    public string? SkosUrl { get; set; } // publisert URI i Felles datakatalog (data.norge.no)
    public string? Begrepstype { get; set; } // 'faktabegrep' | 'handlingsbegrep' (Schartum 2025 7.3.3-7.3.4) — påkrevd for Begrepskategori=NULL, se klassekommentaren
    public required string Status { get; set; } // 'utkast' | 'under_revisjon' | 'validert' | 'publisert' | 'tilbaketrukket' | 'arkivert'
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

// [FJERNET, issue #311 «Strukturmodell 6», 2026-10-07] MyndighetstildelingEntitet (tabellen
// myndighetstildelinger, docs/20 §2.5 — gruppebegrep → konkret virksomhet) og GruppeMedlemskapEntitet
// (tabellen gruppe_medlemskap, issue #164 — «gruppe av gruppe»). Koden sa selv at de var «to nivåer i det
// samme hierarkiet» med identiske felt (docs/33 §4.2), og begge er nå StrukturkantEntitet:
//   myndighetstildeling → Kategori 'M' (medlem_av) når målet er klasse/område/uavklart gruppe,
//                          Kategori 'I' (innehar) når målet er en rolle (nodetypen fra #310);
//                          Vilkaar → AvgrensningTekst, ParagrafspennJson → AvgrensningParagrafspennJson.
//   gruppemedlemskap    → Kategori 'M' (medlem_av), fra = underordnet gruppe, til = overordnet gruppe.
// Alle rader er flyttet 1:1 (samme Id) av migrasjonen InnforStrukturkanttabell, og tabellene er droppet.
// Sykelsjekken fra GruppeMedlemskapTjeneste lever videre i StrukturkantTjeneste (Strukturkanter.SykelfrieKategorier).

/// <summary>
/// [Ny, issue #311 «Strukturmodell 6: én typestyrt kanttabell», 2026-10-07, docs/33 §4.3] ALLE
/// strukturutsagn — «hvem er klageinstans for hvem», «hvem har forskriftskompetanse etter § X», «Karasjok
/// er medlem av språkutviklingskommunene», «Agder tingretts rettskrets består av …» — som ÉN kanttype med
/// lukket <see cref="Kategori"/> og konfigurerbar <see cref="Typekode"/>. Erstatter
/// <c>VirksomhetRelasjon</c>, <c>GruppeMedlemskap</c> og <c>Myndighetstildeling</c> (Johanns valg A på
/// #311: full konsolidering, én sannhet).
/// <para>
/// <b>Hvorfor én tabell</b> (docs/33 §4.3): alle kategoriene trenger de SAMME egenskapene — hjemmel eller
/// kilde utenfor korpus, avgrensning, polaritet, gyldighet, status og proveniens — og de var spredt på tre
/// tabeller med ulike felt. <c>VirksomhetRelasjon</c> manglet avgrensning og polaritet (#134), og
/// kompetanse, område, organtilhørighet og klassenivå hadde ingen tabell i det hele tatt.
/// </para>
/// <para>
/// <b>Polymorfe ender:</b> en node er enten en <see cref="Virksomhet"/> (aktør — rettssubjekt, organ,
/// organisatorisk enhet) eller et <see cref="BegrepEntitet"/> med gruppefunksjon (klasse, rolle, område).
/// Nøyaktig én av <see cref="FraVirksomhetId"/>/<see cref="FraBegrepId"/> er satt (CHECK
/// <c>ck_strukturkanter_fra_en</c>); høyst én av til-feltene (CHECK <c>ck_strukturkanter_til_hoyst_en</c>),
/// og til kan bare mangle der kategorien tillater det (K og T — <see cref="Strukturkanter.Noderegler"/>).
/// Hvilke nodetyper som er lov i hver ende per kategori håndheves i <c>StrukturkantTjeneste</c>, ikke i
/// databasen (det krever oppslag i begreper).
/// </para>
/// <para>
/// <b>Hjemmel ELLER kilde utenfor korpus</b> (docs/33 §3 funn 8, CHECK <c>ck_strukturkanter_kilde</c>):
/// helseregionene står i vedtekter, statsforvalternes embetsområder i kgl.res. — en kant uten
/// Lovdata-hjemmel må si HVOR den kommer fra, ikke stå uten kilde.
/// </para>
/// </summary>
public sealed class StrukturkantEntitet
{
    public Guid Id { get; set; }

    /// <summary>R/K/P/M/O/A/G/I/T — <see cref="Strukturkanter.Kategorier"/>, CHECK <c>ck_strukturkanter_kategori</c>. [ENDRET, issue #353] + P.</summary>
    public required string Kategori { get; set; }

    /// <summary>Logisk FK (ikke DB-håndhevet, samme som før #311) til
    /// (<see cref="RelasjonsTypeKonfigurasjonEntitet.Kategori"/>, <see cref="RelasjonsTypeKonfigurasjonEntitet.Kode"/>).
    /// Validert i tjenestelaget: koden må finnes og være aktiv FOR DENNE KATEGORIEN.</summary>
    public required string Typekode { get; set; }

    public Guid? FraVirksomhetId { get; set; }
    public Guid? FraBegrepId { get; set; }
    public Guid? TilVirksomhetId { get; set; }
    public Guid? TilBegrepId { get; set; }

    /// <summary>Sakstypen/gjenstanden når den ikke er en node — K «vedtak om konsesjon», T «kommunestyre».
    /// Fritekst ordrett fra kilden; aldri utledet. [ENDRET, issue #368] På F (oppgave/funksjon) ER objektet oppgaven
    /// («beredskapsarbeid») og påkrevd (CHECK <c>ck_strukturkanter_oppgave_objekt</c>).</summary>
    public string? Objekt { get; set; }

    /// <summary>[Ny, issue #395, 2026-10-23] Når objektet er en LOV eller forskrift (ressortfordelingen: «Arbeids- og sosialdepartementet
    /// får forvaltningsansvaret for … Lov 17. juli 1925 nr. 11 om Svalbard»), dens ELI — avledet deterministisk av dato og nummer i
    /// objektteksten (<see cref="RegelIde.Kildekonvertering.LovdataIdentifikatorer"/>), aldri av et navnetreff. ELI og ikke rettskilde-id: en ny konsolidert versjon
    /// får ny id, ELI-en er stabil, og loven trenger ikke være i korpuset. NULL = objektet er ikke en rettskilde, eller dato/nummer
    /// sto ikke i teksten. Grunnlaget for at #394 kan utlede «departementet» av ressortfordelingen.</summary>
    public string? ObjektEli { get; set; }

    /// <summary>Strukturert (docs/20 §7.1, <c>[LÅST]</c>) — JSON-liste av <c>{ FraEid, TilEid? }</c>, samme
    /// form som myndighetstildelingens <c>ParagrafspennJson</c> hadde. <c>"[]"</c> = ingen avgrensning.
    /// [ENDRET, issue #341] Betyr bare HVILKE PARAGRAFER kanten gjelder for («konsesjonsmyndigheten etter energiloven
    /// §§ 2-1, 2-2 …»). HVOR det står er <see cref="HjemmelEid"/> — se <see cref="Strukturkanter.KreverHjemmelsted"/> for
    /// sammenblandingen #311 innførte og #341 rettet.</summary>
    public string AvgrensningParagrafspennJson { get; set; } = "[]";

    /// <summary>Avgrensning som ikke er et paragrafspenn — sakstype, «bare ugyldige vedtak» (docs/33 §3
    /// funn 7). Migrerte myndighetstildelinger har sitt <c>Vilkaar</c> her.</summary>
    public string? AvgrensningTekst { get; set; }

    /// <summary><c>'positiv'</c> | <c>'negativ'</c> (docs/33 §3 funn 6 — «kan ikke instruere»,
    /// «kommunestyret selv»). Default positiv; ALLE migrerte rader er positive (ingen av de tre gamle
    /// tabellene kunne uttrykke noe annet).</summary>
    public string Polaritet { get; set; } = "positiv";

    public Guid? HjemmelRettskildeId { get; set; }
    public string? HjemmelEid { get; set; }

    /// <summary>Kilde når hjemmelen ikke er en Lovdata-node (kgl.res., vedtekter, instruks, org-kart).
    /// <see cref="KildeUtenforKorpusLenke"/> er valgfri; teksten er påkrevd når det ikke finnes hjemmel.</summary>
    public string? KildeUtenforKorpusTekst { get; set; }
    public string? KildeUtenforKorpusLenke { get; set; }
    /// <summary>[Ny, issue #385 AC8] Én eller flere lenker til dokumentasjonen. <see cref="KildeUtenforKorpusLenke"/> beholdes som den
    /// første (eldre kode og rader leser den); migrasjonen <c>Aktoridentitet</c> kopierte den hit.</summary>
    public List<string>? KildeUtenforKorpusLenker { get; set; }

    /// <summary>
    /// [Ny, issue #311, Johanns beslutning 2026-10-07] HVA slags kilde utenfor korpus: <c>kgl_res</c> |
    /// <c>instruks</c> | <c>tildelingsbrev</c> | <c>vedtekter</c> | <c>styrevedtak</c> | <c>forarbeider</c> (proposisjoner, innstillinger, NOU-er) | <c>nettside_annet</c>
    /// (<see cref="Strukturkanter.KildeUtenforKorpusTyper"/>, CHECK <c>ck_strukturkanter_kilde_type</c>).
    /// Påkrevd når <see cref="KildeUtenforKorpusTekst"/> er satt, NULL når kanten har hjemmel i korpus
    /// (CHECK <c>ck_strukturkanter_kilde</c>). Formålet er spørringen «hvilke koblinger er bare dokumentert på
    /// en nettside?» (<c>nettside_annet</c>) — en arbeidsliste over forvaltningsstruktur uten forankring i en
    /// rettskilde (<c>GET /api/strukturkanter/uten-korpusforankring</c>). Migrerte relasjoner uten hjemmel fikk
    /// <c>nettside_annet</c>; en bedre type gjettes ikke.
    /// </summary>
    public string? KildeUtenforKorpusType { get; set; }

    /// <summary>
    /// [Ny, issue #311, Johanns beslutning 2026-10-07] <c>primaer</c> | <c>sekundaer</c> — går lenken/teksten
    /// til SELVE kilden, eller til en tekst som refererer den? Eksempel (#311, 2026-10-07): en debattartikkel
    /// påsto at Tilsynsutvalget for dommere ble OPPRETTET ved kgl.res. 15. mai 2002 — primærkilden (Offisielt fra
    /// statsråd) viste at resolusjonen bare OPPNEVNTE de første medlemmene. En sekundærkilde kan altså ta feil om
    /// kildens art; markeringen gjør at kanten kan oppgraderes eller rettes når primærkilden er lest.
    /// Påkrevd når <see cref="KildeUtenforKorpusType"/> er satt (CHECK <c>ck_strukturkanter_kilde</c>).
    /// Migrerte relasjoner uten hjemmel fikk <c>sekundaer</c> — vi vet ikke om kilden er primær.
    /// </summary>
    public string? KildeUtenforKorpusDokumentasjon { get; set; }

    /// <summary>
    /// [Ny, issue #341, Johanns beslutning P2 2026-10-08] Formen på en NORMGIVNINGSKOMPETANSE: <c>forskrift</c> |
    /// <c>reglement</c> | <c>arbeidsordning</c> | <c>vedtekter</c> | <c>instruks</c> (<see cref="Strukturkanter.Normformer"/>,
    /// CHECK <c>ck_strukturkanter_normform</c>). Bare på K <c>normgivning</c>. NULL = ikke angitt — aldri utledet av
    /// typen alene. Migrerte K <c>forskrift</c>-kanter fikk <c>'forskrift'</c> (det var hva koden sa).
    /// </summary>
    public string? Normform { get; set; }

    /// <summary>
    /// [Ny, issue #352, Johanns beslutning 1 2026-10-08] HVORDAN kompetansen utøves etter teksten, der typen er den generelle
    /// formen: på K <c>oppnevning</c> <c>valg</c> | <c>ansettelse</c> | <c>utpeking</c> | <c>oppnevning</c>, på K
    /// <c>overproving</c> <c>anke</c> (<see cref="Strukturkanter.Undertyper"/>, CHECK <c>ck_strukturkanter_undertype</c>).
    /// NULL = ikke angitt. Migrerte R <c>velger</c>-, K <c>utpeking</c>-/<c>ansettelse</c>- og R <c>ankeinstans_for</c>-kanter
    /// fikk undertypen den gamle koden sa — opplysningen gikk ikke tapt i sammenslåingen.
    /// [ENDRET, issue #355, Johanns beslutninger 2026-10-09] Avslutning speiler innsetting: K <c>oppnevning</c> også
    /// <c>utnevning</c> | <c>konstitusjon</c>, K <c>avsetting</c> <c>avsetting</c> | <c>oppsigelse</c> | <c>avskjed</c>, K <c>vedtak</c>
    /// <c>tilbakekall</c>. Eksisterende kanter fikk ingen undertype i migrasjonen (basen har ikke sitatet).
    /// </summary>
    public string? Undertype { get; set; }

    /// <summary>
    /// [Ny, issue #353, jf. L14] Modaliteten i en PLIKT (P): <c>skal</c> | <c>kan</c> | <c>bor</c> (<see cref="Strukturkanter.Modaliteter"/>,
    /// CHECK <c>ck_strukturkanter_modalitet</c>). Bare på P [ENDRET, issue #368: og på F, der «skal» er plikten til å utføre oppgaven].
    /// NULL = ikke angitt — teksten har ikke et modalverb som avgjør det.
    /// </summary>
    public string? Modalitet { get; set; }

    /// <summary>
    /// [Ny, issue #341, Johanns beslutning 3 2026-10-08] Kompetansens grunnlag: <c>offentligrettslig</c> |
    /// <c>privatrettslig</c> (eierskap/selskapsrett — morselskapets instruksjon av et nettforetak). Bare på K. NULL = ikke
    /// angitt; ingen migrert rad har fått en verdi (det gjettes ikke).
    /// </summary>
    public string? Grunnlag { get; set; }

    /// <summary>
    /// [ENDRET, issue #367 AC5 / #335, Johanns beslutning 2026-10-09] Erstatter <c>delegerbar</c> (bool, #341). Delegeringsadgangen
    /// ETTER TEKSTEN: <c>uttrykkelig_tillatt</c> | <c>uttrykkelig_forbudt</c> | <c>ikke_regulert</c>
    /// (<see cref="Strukturkanter.Delegeringsadganger"/>, CHECK <c>ck_strukturkanter_delegeringsadgang</c>). Bare på K. NULL = ikke vurdert.
    /// Adgangen til å delegere (egenskap ved kompetansen) og den gjennomførte delegeringen (R <c>har_delegert_til</c>) er to ting.
    /// </summary>
    public string? Delegeringsadgang { get; set; }

    /// <summary>
    /// [Ny, issue #367 AC5 / #335] Antakelse etter alminnelige regler — ALLTID en slutning, aldri et tekstfunn: <c>trolig_delegerbar</c>
    /// («Kongen» uten «i statsråd») | <c>trolig_ikke_delegerbar</c> («Kongen i statsråd»). Bare når <see cref="Delegeringsadgang"/> er
    /// <c>ikke_regulert</c> (CHECK <c>ck_strukturkanter_delegering_slutning</c>). Vises «Kan trolig delegeres (slutning)».
    /// </summary>
    public string? DelegeringSlutning { get; set; }

    // ---------------- [Ny, issue #367 «utsagnsstatus», docs/34 §3–5] ----------------

    /// <summary>[Ny, issue #367 AC1] HVORDAN utsagnet er kommet fram (<see cref="Strukturkanter.Kunnskapsstatuser"/>, docs/profil/03 §5).
    /// NULL = ikke vurdert; eksisterende rader fikk ingen verdi (CLAUDE.md §8). CHECK-ene: <c>eksternt_dokumentert</c> krever kilde
    /// utenfor korpus, <c>tekstfunn</c>/<c>normalisering</c> hjemmel i korpus med eId, <c>fortolkning</c> begrunnelse og
    /// tolkningsargumenter, <c>foreldet</c> entitetsstatus foreldet; <c>avledet</c> minst én premiss (constraint-trigger).</summary>
    public string? Kunnskapsstatus { get; set; }

    /// <summary>[Ny, issue #367 AC3] Begrunnelsen for klassifiseringen (påkrevd ved <c>fortolkning</c>; for <c>normalisering</c> regelen).</summary>
    public string? Begrunnelse { get; set; }

    /// <summary>[Ny, issue #367 AC3] Tolkningsargumentene (<see cref="Strukturkanter.Tolkningsargumenter"/>), minst ett ved
    /// <c>fortolkning</c>. NULL = ingen.</summary>
    public List<string>? Tolkningsargumenter { get; set; }

    /// <summary>[Ny, issue #367 AC3] <c>gjeldende</c> | <c>foreldet</c>. En revisjon gir en ny rad (<see cref="ErstatterKantId"/>), og den
    /// gamle blir foreldet — den slettes ikke. Identitetsregelen og oppslagene gjelder bare gjeldende rader.</summary>
    public string Entitetsstatus { get; set; } = Strukturkanter.Gjeldende;

    /// <summary>[Ny, issue #367 AC3] Raden denne revisjonen erstatter (PROV-O <c>wasRevisionOf</c>).</summary>
    public Guid? ErstatterKantId { get; set; }

    /// <summary>[Ny, issue #367 AC3] Profilversjonen analysen er gjort under (<see cref="Strukturkanter.Profilversjon"/>). NULL på rader
    /// fra før #367 og på rader uten kunnskapsstatus.</summary>
    public string? Profilversjon { get; set; }

    /// <summary>
    /// [Ny, issue #367 AC4, docs/34 §5] Den VERSJONERTE noden hjemmelen peker på (FK til <c>rettskilde_noder</c>), satt når kanten opprettes.
    /// <see cref="HjemmelEid"/> beholdes som stabil, lesbar adresse (AKN <c>wId</c>). Migrerte rader fikk noden for eId-en i sin egen
    /// hjemmel-rettskilde; NULL med hjemmel-eId = «hjemmelversjon ukjent» (synlig merknad i visningen).
    /// </summary>
    public Guid? HjemmelNodeId { get; set; }

    /// <summary>[Ny, issue #367 AC4] Satt av Lovdata-resynken (eller håndbokrevisjonen) når teksten i hjemmelnoden er endret i en ny
    /// versjon: «hjemmel endret, vurder på nytt». Ingenting annet endres automatisk; kunnskapsstatus og godkjenning står.</summary>
    public DateTimeOffset? HjemmelEndretTidspunkt { get; set; }

    /// <summary>Kantens EGEN gyldighet, utover hjemmelens (docs/29 §Del B) — de fleste setter ingen.</summary>
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }

    /// <summary>[ENDRET, issue #367 AC2] GODKJENNING: <c>maskinelt_foreslatt</c> | <c>manuelt_foreslatt</c> | <c>faglig_vurdert</c> |
    /// <c>godkjent</c> | <c>avvist</c> (<see cref="Strukturkanter.Statuser"/>). Før #367 <c>foreslatt_av_ai</c> (→ maskinelt_foreslatt) og
    /// <c>validert</c> (→ godkjent). Et forslag regnes ikke som gjeldende før et menneske har godkjent det (docs/33 §5.3). Hvordan
    /// utsagnet er kommet fram, står i <see cref="Kunnskapsstatus"/>.</summary>
    public string Status { get; set; } = Strukturkanter.Godkjent;

    /// <summary><c>'manuell'</c> | <c>'monster:&lt;id&gt;'</c> | <c>'ki:&lt;modell&gt;'</c> (docs/33 §4.3) —
    /// hvilken mekanisme som fant utsagnet. Migrerte rader: <c>'ki:&lt;ai_forslag_versjon&gt;'</c> der
    /// proveniensen har en slik versjon, ellers <c>'manuell'</c> (alle andre skriveveier før #311 var
    /// menneskelige).</summary>
    public string OppdagelsesKilde { get; set; } = "manuell";

    /// <summary>Fri merknad. Migrerte relasjoner MED hjemmel har sin gamle kommentar her (f.eks. hvilken
    /// sakstype en etterfølgelse gjelder — som nå kan uttrykkes strukturert i <see cref="AvgrensningTekst"/>,
    /// men det er ikke gjort automatisk).</summary>
    public string? Kommentar { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    /// <summary>[ENDRET, issue #313 / #374] Ved <c>avvist</c>: HVEM som avviste (et menneske via API-et — maskinen avviser aldri en
    /// lagret kant; KI-valideringens kassasjoner lagres ikke) og når. CHECK <c>ck_strukturkanter_avvist_hvem</c>.</summary>
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }

    /// <summary>[Ny, issue #313 / #374] Valgfri begrunnelse for en avvisning. Bare på avviste rader (CHECK
    /// <c>ck_strukturkanter_avvisning_begrunnelse</c>). Raden slettes ikke: historikken bevares (docs/34 §4).</summary>
    public string? AvvisningBegrunnelse { get; set; }
}

/// <summary>
/// [Ny, issue #367 AC3, docs/34 §4] Premissene for et AVLEDET utsagn (PROV-O <c>wasDerivedFrom</c>): kanten <see cref="KantId"/> følger av
/// <see cref="PremissKantId"/>. En kant med kunnskapsstatus <c>avledet</c> må ha minst én (constraint-trigger
/// <c>tr_strukturkanter_avledet_premiss</c>).
/// </summary>
public sealed class StrukturkantPremissEntitet
{
    public Guid KantId { get; set; }
    public Guid PremissKantId { get; set; }
}

/// <summary>
/// [Ny, Johanns avgjørelse S1 på #397, 2026-10-27] Et senere vedtak som tildeler SAMME innehaver det samme på nytt (statsrådlistene «etter
/// endringene» 2018/2019) er en BEKREFTELSE av kanten, ikke en ny kant: vedtaket legges til her som et ekstra grunnlag. Kanten beholder
/// sin opprinnelige hjemmel og gyldighet. Raden er bare et grunnlag; den endrer ikke godkjenningen.
/// </summary>
public sealed class StrukturkantBekreftelseEntitet
{
    public Guid Id { get; set; }
    public Guid KantId { get; set; }
    public Guid HjemmelRettskildeId { get; set; }
    public required string HjemmelEid { get; set; }
    /// <summary>Datoen vedtaket gjelder fra.</summary>
    public DateOnly? Dato { get; set; }
    public string? Kommentar { get; set; }
    public required string OppdagelsesKilde { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// [Ny, issue #378 B5, Johanns godkjenning 2026-10-15] Hva en GENERISK navneform («styret», «retten», «departementet») betyr i én
/// rettskilde — eventuelt bare i et paragrafspenn av den. Kjeden er tagget tekst → navneform → referent (navneform-kjede-runden
/// 2026-09-08); for en generisk navneform er siste ledd ikke fast, men bundet per rettskilde her.
/// <para>
/// <b>Navneformen</b> er én rad per term for hele korpuset: <see cref="BegrepEntitet"/> med kategori <c>'virksomhet'</c>,
/// <see cref="BegrepEntitet.Navneformgrunn"/> = <c>'generisk'</c> og INGEN <see cref="BegrepEntitet.VirksomhetReferanseId"/>
/// (CHECK <c>ck_begreper_generisk_uten_referanse</c>). <b>Referenten</b> er nøyaktig én av en virksomhet (aktør) eller et begrep med
/// gruppefunksjon (klasse eller rolle) — CHECK <c>ck_navneform_bindinger_referent_en</c>.
/// </para>
/// <para>
/// <b>Et modellutsagn</b> med samme egenskaper som en strukturkant etter #367 (docs/profil/03 §5): hjemmel i korpus ELLER kilde utenfor
/// korpus, kunnskapsstatus (<c>tekstfunn</c> når loven selv definerer ordet, ellers typisk <c>fortolkning</c> med tolkningsargumenter, eller
/// <c>eksternt_dokumentert</c> når betydningen står i en kgl.res. om ansvarsfordeling), og GODKJENNING. Bare godkjente bindinger oppløser en
/// omtale (<see cref="GeneriskNavneformTjeneste"/>); et forslag vises, men brukes ikke.
/// </para>
/// <para>
/// <b>Oppløsning</b> (CLAUDE.md §8): eksakt navneform først; deretter en godkjent binding for rettskilden der omtalen står, og det SMALESTE
/// paragrafspennet som dekker noden vinner (tomt spenn = hele rettskilden). To like smale bindinger med ulik referent er flertydig; uten
/// binding er omtalen <c>generisk</c> — ingen kobling, ingen gjetting. Hva omtalen betyr i den enkelte SAKEN (hvilken kommune) er #314.
/// </para>
/// </summary>
public sealed class NavneformBindingEntitet
{
    public Guid Id { get; set; }

    /// <summary>Den generiske navneformen (begreper, kategori virksomhet, navneformgrunn generisk).</summary>
    public required Guid NavneformId { get; set; }

    /// <summary>Rettskilden bindingen gjelder i — omtalen står her.</summary>
    public required Guid RettskildeId { get; set; }

    /// <summary>Valgfri avgrensning innenfor rettskilden: JSON-liste av <c>{ FraEid, TilEid? }</c>, samme form som
    /// <see cref="StrukturkantEntitet.AvgrensningParagrafspennJson"/>. <c>"[]"</c> = hele rettskilden.</summary>
    public string ParagrafspennJson { get; set; } = "[]";

    public Guid? TilVirksomhetId { get; set; }
    public Guid? TilBegrepId { get; set; }

    public Guid? HjemmelRettskildeId { get; set; }
    public string? HjemmelEid { get; set; }
    /// <summary>Den versjonerte hjemmelnoden (som <see cref="StrukturkantEntitet.HjemmelNodeId"/>), satt ved opprettelse.</summary>
    public Guid? HjemmelNodeId { get; set; }
    /// <summary>[Ny, issue #385 AC12] Satt av resynken når teksten i hjemmelen eller i paragrafspennet bindingen gjelder, er endret i en ny
    /// versjon (<see cref="HjemmelEndretFlagg"/>). Ingenting annet endres: bindingen oppløser som før, men står i lista til faglig vurdering
    /// til et menneske har godkjent den på nytt.</summary>
    public DateTimeOffset? HjemmelEndretTidspunkt { get; set; }
    public string? KildeUtenforKorpusTekst { get; set; }
    public string? KildeUtenforKorpusLenke { get; set; }
    /// <summary>[Ny, issue #385 AC8] Én eller flere lenker. <see cref="KildeUtenforKorpusLenke"/> er den første.</summary>
    public List<string>? KildeUtenforKorpusLenker { get; set; }
    /// <summary><see cref="Strukturkanter.KildeUtenforKorpusTyper"/>.</summary>
    public string? KildeUtenforKorpusType { get; set; }
    /// <summary><c>primaer</c> | <c>sekundaer</c>.</summary>
    public string? KildeUtenforKorpusDokumentasjon { get; set; }

    /// <summary><see cref="Strukturkanter.Kunnskapsstatuser"/>. NULL = ikke vurdert.</summary>
    public string? Kunnskapsstatus { get; set; }
    public string? Begrunnelse { get; set; }
    public List<string>? Tolkningsargumenter { get; set; }
    public string? Profilversjon { get; set; }

    /// <summary>
    /// [Ny, issue #378, Johanns beslutning 2026-10-16 etter juristrunden B1] Bindingens EGEN gyldighet. «Departementet» betyr
    /// Kunnskapsdepartementet etter ressortfordelingen ved kgl.res., som kan endres uten at loven endres (docs/profil/03 §8). Oppslaget
    /// bruker bare bindinger som gjelder på datoen det spørres for (standard: i dag). NULL = åpen ende.
    /// </summary>
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }

    /// <summary>Godkjenning: <see cref="Strukturkanter.Statuser"/>. Bare <c>godkjent</c> oppløser.</summary>
    public string Status { get; set; } = Strukturkanter.ManueltForeslatt;
    public string Entitetsstatus { get; set; } = Strukturkanter.Gjeldende;
    public Guid? ErstatterBindingId { get; set; }
    /// <summary><c>manuell</c> | <c>ki:&lt;modell&gt;</c> — hvem/hva som foreslo bindingen.</summary>
    public string OppdagelsesKilde { get; set; } = "manuell";
    public string? Kommentar { get; set; }
    public string? AvvisningBegrunnelse { get; set; }

    /// <summary>
    /// [Ny, issue #486, juristens vilkår 1 fra runde 2 om «regjeringen», Johanns avgjørelse 2026-11-20] <b>Tagg per forekomst.</b> Satt når
    /// bindingen gjelder ÉN forekomst: taggen (<see cref="TekstTaggEntitet"/>) er spennet. Bindingen har da samme status som en binding for
    /// rettskilden eller paragrafen (godkjenning, gyldighet, hjemmel, kunnskapsstatus) og følger verket ved at taggen flyttes ved resynk
    /// (<see cref="RettskildeImportTjeneste"/>). Den går foran bindingen for noden (<see cref="GeneriskNavneformTjeneste.LosOppAsync"/>).
    /// <see cref="ParagrafspennJson"/> er <c>"[]"</c> for en slik binding: noden er taggens, og den kan flytte. Ingen ny bindingstype per
    /// tegnposisjon (modellererens svar på Q i runde 1, godtatt av juristen): spennet er en tagg som alt finnes. NULL = binding for rettskilden
    /// eller paragrafspennet, som før.
    /// </summary>
    public Guid? TekstTaggId { get; set; }

    /// <summary>
    /// [Ny, issue #486] Hva forekomsten er, når en ordlydsregel (eller et menneske) har lest den: <see cref="Forekomstlesninger"/>. Bare på
    /// en forekomstbinding (<see cref="TekstTaggId"/>). Uten referent for <c>fremmed_stat</c>, <c>generisk_konvensjonsstat</c>,
    /// <c>ikke_aktor</c>, <c>funksjon</c> og <c>slutning</c> (CHECK <c>ck_navneform_bindinger_referent_en</c>); med referent for
    /// <c>rolle_statsrad</c> (rollebegrepet «statsråd») og <c>regjeringens_resolusjon</c> (Kongen i statsråd). NULL = en vanlig binding til referenten.
    /// </summary>
    public string? Lesning { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>
/// [Ny, issue #486] Lesningene en forekomstbinding (<see cref="NavneformBindingEntitet.Lesning"/>) kan ha. Lukket liste (kode, ikke data, som
/// <see cref="Ordsperrer"/>): ordlydsreglene for «regjeringen» (<see cref="RegjeringenOrdlydsregler"/>) og juristrunden
/// (<c>data/fasit/strukturmodell/regjeringen/</c>).
/// </summary>
public static class Forekomstlesninger
{
    /// <summary>Ordet står om en annen stats regjering («regjeringen i Republikken Ungarn», «den syriske regjeringen»). Ingen aktør.</summary>
    public const string FremmedStat = "fremmed_stat";
    /// <summary>Mal eller definisjon i konvensjonstekst som gjelder alle statene, også Norge («regjeringen i den staten hvis flagg …»). Ingen
    /// kant, og ikke «fremmed» (juristens tverrgående funn).</summary>
    public const string GeneriskKonvensjonsstat = "generisk_konvensjonsstat";
    /// <summary>Ikke en aktør: nettstedet (regjeringen.no), en avtaletittel eller en navnedel («Regjeringens sikkerhetsutvalg»).</summary>
    public const string IkkeAktor = "ikke_aktor";
    /// <summary>Rollen statsråd: «medlem av regjeringen» (også i oppramsing) og «regjeringens medlemmer». [ENDRET, Johanns avgjørelse 2026-11-20
    /// på PR #489] Referenten er rollebegrepet «statsråd» (statsrådet G har_medlemmer rollen), ikke organet.</summary>
    public const string RolleStatsrad = "rolle_statsrad";
    /// <summary>Funksjonen, styret av riket («føre/forestå/ivareta regjeringen»). Ingen aktør.</summary>
    public const string Funksjon = "funksjon";
    /// <summary>«Regjeringens res.»: vedtaksformen er Kongen i statsråd (Grl. § 32, <c>FastsattAvTolker</c>). Referenten er Kongen i statsråd.</summary>
    public const string RegjeringensResolusjon = "regjeringens_resolusjon";
    /// <summary>Ordlyden avgjør ikke. Forslaget er en slutning som et menneske må ta; det har ingen referent og kan ikke godkjennes som det
    /// er (ingen gjetting, Johann 2026-11-20).</summary>
    public const string Slutning = "slutning";
    /// <summary>[Ny, Refs #486 PR 2, prosjekteierens avgjørelse 2026-11-25] «i statsråd» der ordlyden er entydig («vedtak i statsråd», «behandling i
    /// statsråd»): beslutningsformen Kongen i statsråd. Referenten er Kongen i statsråd.</summary>
    public const string KongenIStatsrad = "kongen_i_statsrad";
    /// <summary>[Ny, Refs #486 PR 2] Organet statsrådet («medlem av statsrådet», «sete i statsrådet», «det samlede statsråd»). Referenten er
    /// organet statsrådet.</summary>
    public const string Statsradet = "statsradet";

    public static readonly string[] Alle =
        [FremmedStat, GeneriskKonvensjonsstat, IkkeAktor, RolleStatsrad, Funksjon, RegjeringensResolusjon, Slutning, KongenIStatsrad, Statsradet];

    /// <summary>Lesningene som ikke har referent.</summary>
    public static readonly string[] UtenReferent = [FremmedStat, GeneriskKonvensjonsstat, IkkeAktor, Funksjon, Slutning];

    public static string Tekst(string? lesning) => lesning switch
    {
        FremmedStat => "fremmed stat",
        GeneriskKonvensjonsstat => "generisk konvensjonsstat",
        IkkeAktor => "ikke aktør",
        RolleStatsrad => "rollen statsråd",
        Funksjon => "funksjonen (styret av riket)",
        RegjeringensResolusjon => "«Regjeringens res.» (Kongen i statsråd)",
        Slutning => "slutning",
        KongenIStatsrad => "beslutningsformen Kongen i statsråd («i statsråd»)",
        Statsradet => "organet statsrådet",
        null => "",
        _ => lesning,
    };
}

/// <summary>
/// [Ny, begrepsoppdagelse-runden, docs/24 §2.1] Arbeidskø for begreps-FOREKOMSTER oppdaget ved
/// deterministisk (regex-basert) sveip av allerede importert rettskildetekst (M1 = eksplisitt
/// definisjonsliste, M11 = egen definisjonsparagraf uten punktliste — se
/// <see cref="RegelIde.Data.BegrepsoppdagelseSveipTjeneste"/>). Samme "egen tabell, egen kø" -avveining
/// som <see cref="VirksomhetKandidatEntitet"/> (docs/24 §1.1/§1.2), IKKE en utvidelse av
/// <see cref="BegrepEntitet"/>: samme term kan dukke opp som mange, delvis motstridende forekomster på
/// tvers av korpuset (selve poenget med en fremtidig <c>sveip_begrepskollisjoner</c>-visning, docs/24
/// §2.4), og de aller fleste forekomstene skal ALDRI bli en egen <see cref="BegrepEntitet"/>-rad uten
/// eksplisitt enkeltvis godkjenning.
/// <para>
/// <b>Bevisst UTEN full <c>Entitetsstatus</c>/<c>Versjon</c>-versjonering</b> — samme lette
/// arbeidskø-modell (<c>Status</c> = <c>'Venter'</c>/<c>'Godkjent'</c>/<c>'Avvist'</c>) som
/// <see cref="VirksomhetKandidatEntitet"/>, av samme grunn: dette er en arbeidskø, ikke autoritativt
/// rettskildeinnhold.
/// </para>
/// <para>
/// <b><see cref="StartOffset"/>/<see cref="EndOffset"/> — IKKE i spesifikasjonens opprinnelige
/// feltliste (docs/24 §2.1), lagt til her:</b> docs/24 §4 (siste punkt) flagger eksplisitt at
/// idempotens ved gjentatt sveip ("denne forekomsten er allerede sett" vs. "dette er en ny
/// forekomst") IKKE er adressert av spesifikasjonen selv, og at <see cref="BegrepsforekomstEntitet"/>
/// derfor bør få "en unik nøkkel ... inkludert en form for tegn-intervall" FØR første
/// sveip-implementasjon — nøyaktig samme mønster <see cref="VirksomhetKandidatEntitet.StartOffset"/>
/// allerede løser for et identisk problem. Feltene brukes til (1) idempotens (unik indeks på
/// <see cref="RettskildeId"/>/<see cref="NodeEid"/>/<see cref="StartOffset"/>, se
/// RegelIdeDbContext), og (2) revalidering ved godkjenning — <see cref="BegrepsforekomstTjeneste.GodkjennAsync"/>
/// leser noden på nytt og sjekker at <see cref="BegrepOriginal"/> fortsatt faktisk står i det lagrede
/// intervallet, samme "matcher ikke → kast" -vern som <see cref="VirksomhetKandidatTjeneste.GodkjennAsync"/>.
/// </para>
/// <para>
/// <b><see cref="Definisjon"/>-spennet er BEVISST IKKE en egen kolonne</b> (docs/24 §2.1, låst
/// beslutning) — ved godkjenning opprettes i stedet en ekte <see cref="TekstTaggEntitet"/>
/// (<c>Kind="begrep"</c>) pekende til <see cref="StartOffset"/>/<see cref="EndOffset"/>, samme
/// gjenbruk av tekst-tagg-mekanismen som docs/24 §1.4 konkluderer med for AKN-tagging generelt.
/// </para>
/// </summary>
public sealed class BegrepsforekomstEntitet
{
    public Guid Id { get; set; }
    public required Guid RettskildeId { get; set; }

    /// <summary>Presis node-referanse — for M1 punktet (term:forklaring), for M11 paragrafens
    /// FØRSTE ledd (der definisjonssetningen faktisk står — paragraf-noder har aldri egen
    /// <see cref="RettskildeNodeEntitet.Tekst"/>).</summary>
    public required string NodeEid { get; set; }

    /// <summary>Tegn-intervall for selve TERMEN (ikke hele forklaringen) i nodens <c>Tekst</c> på
    /// sveip-tidspunktet — se klassekommentaren for hvorfor disse feltene finnes.</summary>
    public int StartOffset { get; set; }
    public int EndOffset { get; set; }

    /// <summary>Normalisert grunnform, lowercase (spesifikasjonens <c>begrep</c>) — dedup-/gruppering-
    /// nøkkelen en fremtidig <c>sveip_begrepskollisjoner</c>-visning vil gruppere på.</summary>
    public required string Begrep { get; set; }

    /// <summary>Ordlyden slik den faktisk står i teksten (kan avvike i store/små bokstaver fra
    /// <see cref="Begrep"/>) — det <see cref="TekstTaggEntitet.QuoteExact"/> valideres mot ved godkjenning.</summary>
    public required string BegrepOriginal { get; set; }

    /// <summary>Rå definisjonstekst. Alltid satt for M1/M11 (begge er eksplisitte
    /// definisjonsmønstre) — <c>null</c> er reservert for fremtidige mønstre som <c>krever_oppslag</c>/
    /// rene bruksdefinisjoner (utenfor scope denne runden, docs/24 §4).</summary>
    public string? Definisjon { get; set; }

    /// <summary>
    /// 'eksplisitt_liste' (M1) | 'egen_paragraf' (M11) | 'inline_menes' | 'skal_forstas_som' | 'copula' |
    /// 'heretter_kalt' | 'ekstern_referanse' | 'eos_referanse' | 'vedleggstabell' | 'distribuert'.
    /// Kun de to FØRSTE produseres av koden denne runden (docs/24 byggerekkefølge steg 3/§3) — resten av
    /// verdisettet står i CHECK-constrainten for fremtidig mønsterkatalog-utvidelse (M2/M3/M9/M5/M6/M14/
    /// M4/M13/M17/M8, docs/24 §4 pkt. 5/6), ikke fordi koden i dag kan produsere dem.
    /// </summary>
    public required string Kildetype { get; set; }

    /// <summary>"M1"–"M17" — hvilket mønster som traff (sporbarhet/tuning). Kun "M1"/"M11" produseres
    /// denne runden.</summary>
    public required string MonsterId { get; set; }

    /// <summary>'hoy' | 'middels' | 'lav' | 'krever_oppslag'.</summary>
    public required string Konfidens { get; set; }

    /// <summary>'hele_dokumentet' | 'kapittel' | 'paragraf' — hvor bredt definisjonen gjelder.
    /// M1/M11 produserer i praksis alltid <c>'hele_dokumentet'</c> (begge mønstrene er, per sin egen
    /// tekst — "I forskriften/loven her/denne loven menes med" — eksplisitte heldokument-definisjoner;
    /// en finere paragraf-/kapittel-scopet gjenkjenning er utenfor denne rundens mønsterkatalog).</summary>
    public required string Scope { get; set; }

    /// <summary>eId til kapittel/paragraf hvis <see cref="Scope"/> er begrenset. Alltid <c>null</c> for
    /// M1/M11 denne runden, se <see cref="Scope"/>.</summary>
    public string? ScopeRefEid { get; set; }

    /// <summary>Kun ved <c>Kildetype</c> <c>'ekstern_referanse'</c>/<c>'eos_referanse'</c> — ikke brukt
    /// av M1/M11.</summary>
    public string? HenvisningsMaal { get; set; }

    public string Status { get; set; } = "Venter"; // 'Venter' | 'Godkjent' | 'Avvist'

    /// <summary>Satt når godkjent OG koblet til en (ny eller eksisterende) register-rad — se
    /// <see cref="BegrepsforekomstTjeneste.GodkjennAsync"/>.</summary>
    public Guid? BegrepId { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }
}

/// <summary>
/// [Ny, begrepsoppdagelse-runden, docs/24 §2.2] Typet, rettet kant mellom to begreps-FOREKOMSTER
/// (avhengighet/utelukkelse/unntak, docs/24 §1.5/§6) — samme entitetsFORM som
/// <see cref="TjenesteavhengighetEntitet"/> (typet <c>Rel</c>/<c>Relasjonstype</c> mellom to rader av
/// samme slag), men en EGEN tabell (annen domeneentitet: begreper, ikke tjenester).
/// <para>
/// <b>Peker på FOREKOMST, ikke på <see cref="BegrepEntitet"/></b> (docs/24 §1.5s eksplisitte
/// designvalg): mange <c>fra_term</c>/<c>til_term</c>-par oppdaget under sveip vil aldri ha noen
/// <see cref="BegrepEntitet"/>-rad ennå (uapprovert forekomst, eller et begrep definert i en lov
/// utenfor korpuset) — <see cref="TilForekomstId"/> er derfor nullable, med <see cref="TilTermFritekst"/>
/// som fritekst-fallback når målbegrepet ikke er funnet av sveipet i det hele tatt. Nøyaktig én av de
/// to skal være satt (samme "nøyaktig én av to referansefelt" -mønster som
/// <see cref="TjenesteavhengighetEntitet.TilTjenesteId"/>/<see cref="TjenesteavhengighetEntitet.TilEksternReferanseId"/>).
/// </para>
/// <para>
/// <b>Bygges KUN som skjema denne runden</b> (docs/24 byggerekkefølge §3 punkt 2) — M1/M11-
/// ekstraksjonen produserer ikke relasjoner (det krever M9/M15-gjenkjenning, eksplisitt utenfor scope,
/// docs/24 §1.5/§4), så denne tabellen står tom inntil et senere byggetrinn faktisk fyller den.
/// </para>
/// </summary>
public sealed class BegrepsrelasjonEntitet
{
    public Guid Id { get; set; }
    public required Guid FraForekomstId { get; set; }

    /// <summary>Nullable — nøyaktig én av denne og <see cref="TilTermFritekst"/> er satt, se klassekommentaren.</summary>
    public Guid? TilForekomstId { get; set; }

    /// <summary>Fallback når målbegrepet ikke er funnet av sveipet i det hele tatt, se klassekommentaren.</summary>
    public string? TilTermFritekst { get; set; }

    /// <summary>'avhenger_av' | 'utelukker' | 'unntak_fra'.</summary>
    public required string Relasjonstype { get; set; }

    /// <summary>Kildehenvisning (eId) relasjonen fremgår av.</summary>
    public required string TilReferanseEid { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// [Ny, #212, 2026-09-10] Arbeidskø for FORESLÅTTE «definert likt som»-koblinger mellom to
/// begreps-FOREKOMSTER (<see cref="BegrepsforekomstEntitet"/>) — issue #212 (16 uavhengige forekomster av
/// "fellesgrader" på tvers av forskrifter uten noen kobling mellom dem). Kjernebeslutningen (Johann
/// 2026-09-09): ETT begrep per forskrift, ALDRI slått sammen til én rad (NTNUs og MFs definisjon er to
/// ulike TEKSTER med ulik hjemmel og ulik fastsetter) — i stedet en eksplisitt, bekreftbar RELASJON, se
/// <see cref="BegrepDefinisjonRelasjonEntitet"/> for selve den bekreftede kanten.
/// <para>
/// <b>Deteksjonsregelen (Johann, kommentar på #212, 2026-09-10 — ERSTATTER en tidligere skissert
/// ord-for-ord-scoring):</b> «eksakt lik etter normalisering». To definisjoner er samme definisjon når
/// teksten er identisk etter at mellomrom, store/små bokstaver og tegnsetting er normalisert bort
/// (<see cref="BegrepDefinisjonRelasjonTjeneste.NormaliserDefinisjon"/>) — deterministisk, ingen terskel å
/// tune, ingen falske positive. To definisjoner som skiller seg med ETT ord (f.eks. «doktorgradsstudenter»
/// vs. «ph.d.-kandidat(er)») er ULIKE og foreslås IKKE automatisk.
/// </para>
/// <para>
/// Peker BEVISST på FOREKOMST, ikke direkte på <see cref="BegrepEntitet"/> — samme designvalg
/// <see cref="BegrepsrelasjonEntitet"/> gjør for M9/M15 (docs/24 §1.5/§2.2), og av samme grunn: på
/// deteksjonstidspunktet er de fleste M11/M1-treffene fortsatt uapproverte forekomster (målt 2026-09-10:
/// samtlige 170 M11-forekomster sto som 'Venter', null godkjent til noe Begrep ennå), ikke registerrader.
/// <see cref="BegrepDefinisjonRelasjonTjeneste.GodkjennAsync"/> krever likevel at BEGGE forekomstene ER
/// godkjent til et <see cref="BegrepEntitet"/> FØR selve relasjonen kan bekreftes — ingen gjettet
/// virksomhet/register å opprette den i (§8), og selve Kjernebeslutningen er eksplisitt om
/// <see cref="BegrepEntitet"/>-rader, ikke rå forekomster.
/// </para>
/// <para>
/// Samme lette Venter/Godkjent/Avvist-arbeidskømodell (ikke full <c>Entitetsstatus</c>/<c>Versjon</c>) som
/// <see cref="BegrepsforekomstEntitet"/> selv — maskinen foreslår, mennesket bekrefter (docs/32 §1,
/// samme forslag-og-bekreft-mønster som <see cref="NavnekandidatOppdagelseTjeneste"/> og
/// <c>TjenesteforslagKo.tsx</c> på frontend).
/// </para>
/// </summary>
public sealed class BegrepDefinisjonRelasjonKandidatEntitet
{
    public Guid Id { get; set; }

    /// <summary>Canonicalisert slik at <c>FraForekomstId &lt; TilForekomstId</c> (Guid-sammenligning) ved
    /// opprettelse — se <see cref="BegrepDefinisjonRelasjonTjeneste.OpprettEllerFinnKandidatAsync"/>. Gjør
    /// paret om til én kanonisk retning FØR lagring, slik at unik-indeksen fanger dubletter uansett hvilken
    /// rekkefølge sveipet fant de to forekomstene i.</summary>
    public required Guid FraForekomstId { get; set; }
    public required Guid TilForekomstId { get; set; }

    /// <summary>Definisjonsteksten normalisert til den formen som gjorde de to forekomstene like — LAGRET
    /// (ikke bare beregnet) for etterprøvbarhet: AC3 på #212 krever at saksbehandleren kan se HVA som
    /// faktisk ble sammenlignet, «ingen ugjennomsiktig score alene». Siden matchen per definisjon er
    /// EKSAKT (se klassekommentaren), er selve den normaliserte teksten identisk for begge sider — dette
    /// feltet ER derfor «diffen»: null forskjell er nettopp hvorfor paret ble foreslått.</summary>
    public required string NormalisertDefinisjon { get; set; }

    public string Status { get; set; } = "Venter";
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }
}

/// <summary>
/// [Ny, #212, 2026-09-10] BEKREFTET «definert likt som»-relasjon mellom to <see cref="BegrepEntitet"/>-rader
/// — svarer på S5/S6 (docs/32-formal-roller-og-sporsmal.md §3: «hvilke andre rettskilder definerer det
/// samme, og hvor avviker ordlyden?») uten å slå de to definisjonene sammen til én rad (Kjernebeslutningen,
/// se <see cref="BegrepDefinisjonRelasjonKandidatEntitet"/>).
/// <para>
/// <b>Symmetrisk, lagret som TO rader</b> (issue #212 akseptansekriterium 4 — «oppretter den for BEGGE
/// retninger og er idempotent») — én (Fra=A, Til=B) og én (Fra=B, Til=A) — fremfor én udirected rad en
/// spørring alltid må huske å lese begge veier fra. <c>GET /api/begreper/{id}/definisjonsrelasjoner</c>
/// forblir dermed et rent <c>WHERE fra_begrep_id = @id</c>-oppslag.
/// </para>
/// <para>
/// Opprettes UTELUKKENDE via <see cref="BegrepDefinisjonRelasjonTjeneste.GodkjennAsync"/> i denne runden
/// — <see cref="Kilde"/> er derfor alltid <c>'sveip'</c> i praksis i dag. Feltet finnes for å svare på
/// akseptansekriterium 1 («kilde for hvorfor koblingen finnes — automatisk foreslått vs.
/// menneskebekreftet»/rom for en FREMTIDIG manuell opprettelse uten forutgående deteksjon) — den manuelle
/// veien er ikke bygget nå, ingen UI/endepunkt oppretter <c>'manuell'</c> ennå.
/// </para>
/// </summary>
public sealed class BegrepDefinisjonRelasjonEntitet
{
    public Guid Id { get; set; }
    public required Guid FraBegrepId { get; set; }
    public required Guid TilBegrepId { get; set; }

    /// <summary>'sveip' (automatisk foreslått, deretter menneskebekreftet via kandidatkøen — eneste verdi
    /// denne runden produserer) | 'manuell' (reservert for en fremtidig direkte opprettelse, se
    /// klassekommentaren — ikke bygget).</summary>
    public required string Kilde { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// [Ny, virksomhetskatalog-runden, docs/20 §2.6] Arbeidskø for godkjenning av virksomhetsforekomster
/// funnet ved tekstsøk. Bevisst UTEN full <c>Entitetsstatus</c>/<c>Versjon</c>-versjonering som resten
/// av rettskildeinnholdet (docs/20 §2.6) — dette er en arbeidskø, ikke autoritativt rettskildeinnhold.
/// </summary>
public sealed class VirksomhetKandidatEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }
    public required Guid RettskildeId { get; set; }

    /// <summary>Presis node-referanse (samme eId-mønster som resten av rettskilde-modellen).</summary>
    public required string NodeEid { get; set; }

    /// <summary>
    /// [Ny, kandidatsøk-og-godkjenning-runden] Tegn-intervall [<see cref="StartOffset"/>,
    /// <see cref="EndOffset"/>) for TREFFET i nodens <c>Tekst</c> på sveip-tidspunktet — IKKE lagret på
    /// noden selv, siden en node kan re-importeres/endre tekst mellom sveip og godkjenning.
    /// Designvalg: kandidat-nøkkelen (unik indeks, se RegelIdeDbContext) er derfor utvidet fra
    /// (VirksomhetId, RettskildeId, NodeEid) til også inkludere <see cref="StartOffset"/> — ETT sveip kan
    /// gi FLERE treff i samme node (f.eks. "Advokattilsynet" nevnt to ganger i samme ledd), og disse må
    /// kunne godkjennes/avvises UAVHENGIG av hverandre siden de blir til separate tagger. Ved godkjenning
    /// re-kjøres matchingen mot nodens DÅVÆRENDE tekst (samme "matcher ikke → kast"-vern som
    /// <see cref="TekstTaggTjeneste.OpprettAsync"/> allerede har) — quoteSelector-feltene (prefiks/eksakt/
    /// suffiks) beregnes da på nytt fra frisk tekst i stedet for å lagres her, og trenger derfor ikke
    /// dupliseres på denne raden.
    /// </summary>
    public int StartOffset { get; set; }
    public int EndOffset { get; set; }

    public string Status { get; set; } = "Venter"; // 'Venter' | 'Godkjent' | 'Avvist'
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }
}

/// <summary>
/// Arbeidskø for OPPDAGEDE navnekandidater (docs/13-backlog.md §9) — komplementær til, og en
/// forbehandling FORAN, <see cref="VirksomhetKandidatEntitet"/>s kø. Den avgjørende forskjellen:
/// <see cref="VirksomhetKandidatSveipTjeneste"/> er en BEKREFTELSES-mekanisme (krever en allerede
/// kjent navneform-<see cref="BegrepEntitet"/>-rad, leter etter FLERE forekomster av DEN kjente
/// strengen). Denne tabellen er en OPPDAGELSES-mekanisme (<see cref="NavnekandidatOppdagelseTjeneste"/>)
/// — ren regex-mønstergjenkjenning i allerede importert rettskildetekst, som foreslår HELT NYE
/// kandidatnavn ingen <see cref="BegrepEntitet"/>-rad dekker ennå. Aldri KI/LLM (eksplisitt instruks).
/// <para>
/// <b>Designvalg — egen tabell, IKKE gjenbruk av <see cref="VirksomhetKandidatEntitet"/>:</b> den
/// tabellen har en påkrevd (NOT NULL) <see cref="VirksomhetKandidatEntitet.VirksomhetId"/>-FK, som
/// forutsetter at vi ALLEREDE vet hvilken <see cref="Virksomhet"/>-rad teksten omtaler — nettopp det
/// denne oppdagelsesmekanismen IKKE vet (det er selve poenget: et helt nytt navn, ingen kobling
/// finnes ennå). Å gjøre feltet nullbart der ville blandet to grunnleggende ulike radtyper
/// (bekreftet forekomst av kjent virksomhet vs. uidentifisert kandidatnavn) i én tabell med ulik
/// obligatorikk avhengig av rad — samme "ikke bland to uavhengige akser i ett felt"-lærdom som
/// docs/20s innledning selv nevner fra en tidligere forkastet runde.
/// </para>
/// <para>
/// <b>Kategori avgjør godkjenningsoppførsel</b> (se <see cref="NavnekandidatOppdagelseTjeneste.GodkjennAsync"/>):
/// <c>"gruppe"</c> kan opprettes DIREKTE som et ekte gruppebegrep ved godkjenning (alt som trengs — streng
/// + hvilken lov — er allerede kjent fra selve kandidaten). <c>"virksomhet"</c> kan IKKE det — hvilken
/// konkrete <see cref="Virksomhet"/>-rad et nytt egennavn faktisk viser til krever et menneske (kan være
/// en helt ny virksomhet). Godkjenning der betyr kun "verdt å følge opp", selve koblingen skjer via den
/// eksisterende navneform-tilleggsflyten i <c>VirksomhetDetalj.tsx</c>.
/// </para>
/// </summary>
public sealed class NavnekandidatEntitet
{
    public Guid Id { get; set; }

    /// <summary>Selve teksten funnet ved sveipet.
    /// <para>
    /// <b>[Rettet, kodegjennomgang 2026-08-30]</b> Store/små bokstaver bevares KUN for
    /// <c>Kategori == "virksomhet"</c> (avgjørende for selve klassifiseringsregelen — et egennavn skal
    /// beholde sin faktiske stavemåte). For <c>Kategori == "gruppe"</c> er teksten derimot NORMALISERT
    /// til små bokstaver FØR lagring (<see cref="NavnekandidatOppdagelseTjeneste.SveipAsync"/>) — en
    /// gruppe er per definisjon ikke et egennavn, så case er støy, ikke identitet (bekreftet i live data:
    /// "statsforvalteren"/"Statsforvalteren" ga tidligere separate kandidater for samme gruppe).
    /// </para></summary>
    public required string ForeslattTekst { get; set; }

    /// <summary>`'virksomhet'` (ekte egennavn, suffiksmønster + stor forbokstav MIDT i en setning),
    /// `'gruppe'` (juridisk aktør-substantiv uten egennavn-status — fast liste, ELLER suffiksmønster med
    /// liten forbokstav), eller `'administrativ_inndeling'` (nasjon/fylke/kommune — [Ny, issue #203 pkt.
    /// 2/3], SSR-bekreftet ved klassifisering, se <see cref="NavnekandidatOppdagelseTjeneste.KlassifiserAsync"/>).
    /// Se <see cref="NavnekandidatOppdagelseTjeneste"/> for selve klassifiseringslogikken.
    /// <para>
    /// [ENDRET, issue #310 «nodetype-akse», 2026-10-07] Verdisettet er nå
    /// <see cref="Nodetyper.Kandidatkategorier"/>: `'virksomhet'`, `'gruppe'` — som på en KANDIDAT nå
    /// betyr «generisk aktøromtale, nodetypen er ikke avgjort» (sveipet kan ikke skille
    /// klasse/rolle/område uten å gjette, CLAUDE.md §8) — og `'klasse'`/`'rolle'`/`'omrade'` når
    /// nodetypen er foreslått (KI-oppdagelsen, SSR) eller valgt av et menneske. En `'gruppe'`-kandidat
    /// kan ikke godkjennes før et menneske har valgt nodetype. `'administrativ_inndeling'` er slått inn i
    /// `'omrade'` (SSR-bekreftet nasjon/fylke/kommune er et territorium).
    /// </para></summary>
    public required string Kategori { get; set; }

    public required Guid RettskildeId { get; set; }

    /// <summary>Presis node-referanse — samme mønster som <see cref="VirksomhetKandidatEntitet.NodeEid"/>.</summary>
    public required string NodeEid { get; set; }

    /// <summary>Tegn-intervall [<see cref="StartOffset"/>, <see cref="EndOffset"/>) i nodens <c>Tekst</c>
    /// på sveip-tidspunktet — samme "ikke lagre på noden selv"-begrunnelse som
    /// <see cref="VirksomhetKandidatEntitet.StartOffset"/>. Del av den unike idempotens-nøkkelen
    /// (<c>RettskildeId</c>, <c>NodeEid</c>, <c>StartOffset</c>) — se RegelIdeDbContext.</summary>
    public int StartOffset { get; set; }
    public int EndOffset { get; set; }

    public string Status { get; set; } = "Venter"; // 'Venter' | 'Godkjent' | 'Avvist'
    /// <summary>[Ny, issue #385 AC7] Hvorfor raden ble avvist («ikke en aktør»). Raden slettes ikke.</summary>
    public string? AvvisningBegrunnelse { get; set; }
    /// <summary>
    /// [Ny, issue #440 PR 2] Navnet i aktørkøen et menneske har lagt forekomsten under («skill ut» / «ta med»): det normaliserte ordet til
    /// navnet (<see cref="Aktorkoregler.Normaliser"/>). NULL = beregnet av grupperingsregelen (<see cref="Aktorkoregler.Grupper"/>). En verdi
    /// overstyrer regelen for denne forekomsten, og en ventende forekomst uten verdi med samme ord havner i samme navn.
    /// </summary>
    public string? AktorkoGruppe { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? BehandletAv { get; set; }
    public DateTimeOffset? BehandletTidspunkt { get; set; }

    /// <summary>
    /// [Ny, docs/31-navneform-berikelse-snl-ssr-spesifikasjon.md] Diskriminator for HVILKET
    /// oppdagelsesmønster som produserte denne raden — <c>null</c> for de opprinnelige, presise
    /// mønstrene (suffiks/faste rollesubstantiv/flerords-institusjonsord, se
    /// <see cref="NavnekandidatOppdagelseTjeneste.FinnKandidaterITekst"/>), satt til den faste strengen
    /// <c>"stor-bokstav-snl-ssr"</c> for det NYE, brede "stor bokstav midt i en setning"-mønsteret
    /// klassifisert mot SNL/SSR (se <see cref="NavnekandidatOppdagelseTjeneste.SveipStorBokstavAsync"/>).
    /// Ingen slikt felt fantes her før — verifisert direkte i denne klassen/<c>NavnekandidatOppdagelseTjeneste.cs</c>
    /// før bygging, per spesifikasjonens §4 — lagt til NULLBART i stedet for en egen ny tabell, nettopp
    /// fordi radformen (arbeidskø, Venter/Godkjent/Avvist, samme GodkjennAsync-flyt) er strukturelt
    /// UENDRET; kun HVORDAN raden ble oppdaget er nytt. Eksisterende rader (alle <c>null</c>) krever
    /// derfor ingen datamigrering — kun et nytt, nullbart skjemafelt.
    /// </summary>
    public string? OppdagelsesKilde { get; set; }

    /// <summary>
    /// [Ny, konfidens-runden, 2026-09-09] <c>'hoy'</c> | <c>'lav'</c>, eller <c>null</c> for rader som
    /// aldri gikk gjennom SNL/SSR-klassifisering (alle <c>'gruppe'</c>-kandidater, og rader opprettet
    /// før dette feltet fantes).
    /// <para>
    /// <b>Erstatter automatisk avvisning.</b> Et <c>'virksomhet'</c>-treff som SNL/SSR ikke bekreftet
    /// fikk tidligere <c>Status = "Avvist"</c> direkte fra sveipet. Det skjulte reelle organer: både
    /// «Reguleringsmyndigheten» og «Energiklagenemndas» — to helt sentrale forvaltningsorganer — lå
    /// som automatisk avvist i køen fordi SNL ikke har artikler om dem. Johann 2026-09-09: «vi kan
    /// ikke automatisk avvise disse p.g.a. manglende SNL/SSR. Kan vi innføre Høy/Lav konfidens fremfor
    /// å avvise dem?»
    /// </para>
    /// <para>
    /// Konfidens er en påstand om HVOR GODT BEKREFTET treffet er, ikke om det er riktig. Alle treff
    /// får nå <c>Status = "Venter"</c>; det er mennesket som avviser. «Avvist (automatisk)»-fanen i
    /// UI-et beskriver derfor bare historiske rader.
    /// </para>
    /// </summary>
    public string? Konfidens { get; set; }

    /// <summary>
    /// [Ny, konfidens-runden, 2026-09-09] HVORFOR konfidensen ble som den ble — lukket kodesett, ikke
    /// fritekst: <c>'snl_treff'</c>, <c>'ssr_med_institusjonsord'</c>,
    /// <c>'ssr_uten_institusjonsord'</c>, <c>'ukjent_i_snl_og_ssr'</c>. <c>null</c> når konfidens er
    /// null, og for rader migrert fra den gamle auto-avvisningen (der grunnen ikke ble lagret og ikke
    /// kan utledes i ettertid — ingen gjettet verdi).
    /// <para>
    /// Finnes fordi «Lav» alene ikke er handlingsrettet. «Ukjent i SNL og SSR» betyr ofte et ekte,
    /// men lite omtalt organ; «SSR-bekreftet stedsnavn uten institusjonsord etter» betyr oftest en
    /// geografisk referanse i løpetekst. Samme rad, samme konfidens, to helt ulike vurderinger for
    /// saksbehandleren.
    /// </para>
    /// </summary>
    public string? KonfidensGrunn { get; set; }
}

/// <summary>
/// [Ny, issue #203 pkt. 4] Korreksjonsregel `(RettskildeId, opprinnelig tekst) → korrigert tekst` —
/// Johann: «endringer i foreslått tekst bør inngå som en transparent regel i søket slik at det ikke må
/// gjøres for hver gang» og «i kombinasjonen rettskilde pluss navn så peker man på et annet navn».
/// <para>
/// Læres AUTOMATISK: en redigering av <see cref="NavnekandidatEntitet.ForeslattTekst"/> via
/// <see cref="NavnekandidatOppdagelseTjeneste.OppdaterAsync"/> som endrer teksten BORT fra det sveipet
/// opprinnelig fant, lagrer (upsert) én rad her — se den metodens kommentar. Ingen egen admin-UI for å
/// redigere reglene direkte i denne runden (Johanns eksplisitte avgrensning) — kun automatisk
/// lagring+anvendelse.
/// </para>
/// <para>
/// Brukes av <see cref="NavnekandidatOppdagelseTjeneste.SveipAsync"/>s fase 1 (samle) — FØR
/// materialisering, altså FØR et regex-treff blir en <see cref="NavnekandidatEntitet"/>-rad: er det en
/// korreksjonsrad for (RettskildeId, rå-treffet), brukes <see cref="KorrigertTekst"/> i stedet for den
/// rå teksten. Samme "ett oppslag for alle unike par i sveipet"-ytelsesprinsipp som
/// SNL/SSR-klassifiseringen allerede bruker (klassekommentaren på <see cref="NavnekandidatOppdagelseTjeneste"/>).
/// </para>
/// <para>
/// EKSPLISITT scopet til (<see cref="RettskildeId"/>, <see cref="OpprinneligTekst"/>)-PARET, IKKE et
/// globalt tekstmønster — samme streng funnet i en ANNEN rettskilde skal IKKE automatisk rettes (Johann,
/// verbatim: «i kombinasjonen rettskilde pluss navn så peker man på et annet navn»). Unik på nettopp
/// dette paret (se <see cref="RegelIdeDbContext"/>).
/// </para>
/// <para>
/// <b>IKKE en «utgått»/«erstattet»-mekanisme</b> — «Hedmark» (slått sammen til Innlandet i 2020) er
/// bevisst IKKE en korreksjonsrad her: «Innlandet» er ikke samme sted som «Hedmark», så det ville vært
/// en faktisk feil retting, ikke en artefakt-fiks. Den saken er en egen, uavklart avgrensning (issue
/// #203s kommentarfelt) — ikke løst av denne tabellen.
/// </para>
/// </summary>
public sealed class NavnekandidatKorreksjonEntitet
{
    public Guid Id { get; set; }

    public required Guid RettskildeId { get; set; }

    /// <summary>Den rå teksten sveipet faktisk fant — regex-ARTEFAKTEN («Ø Suldal kommune»), ikke det
    /// rettede navnet. Sammen med <see cref="RettskildeId"/> selve oppslagsnøkkelen.</summary>
    public required string OpprinneligTekst { get; set; }

    /// <summary>Teksten en saksbehandler rettet den til — brukes av <see cref="NavnekandidatOppdagelseTjeneste.SveipAsync"/>
    /// i stedet for <see cref="OpprinneligTekst"/> ved et treff på et SENERE sveip.</summary>
    public required string KorrigertTekst { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }

    /// <summary>Satt ved en senere oppdatering av en eksisterende regel (samme
    /// <see cref="RettskildeId"/>/<see cref="OpprinneligTekst"/>-par rettet på nytt) — <c>null</c> hvis
    /// regelen aldri er endret siden opprettelsen.</summary>
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>
/// [Ny, docs/31-navneform-berikelse-snl-ssr-spesifikasjon.md §3] Lokal, per-term cache for de to
/// LEVENDE, eksterne søk-API-ene (Store norske leksikon og Kartverkets Sentralt stadnamnregister)
/// brukt til å klassifisere "stor bokstav midt i en setning"-treff
/// (<see cref="NavnekandidatOppdagelseTjeneste.SveipStorBokstavAsync"/>). Bevisst IKKE en bulk-import
/// av SSRs 1+ million rader eller et forsøk på å skrape hele SNL-taksonomien (§3: "begge API-ene
/// støtter presist per-term-søk") — denne tabellen fylles KUN opp etter hvert som faktiske termer
/// faktisk sveipes, aldri på forhånd.
/// <para>
/// Unik nøkkel <c>(Term, Kilde)</c> — se <see cref="RegelIdeDbContext"/>. <see cref="Term"/> er ALLTID
/// normalisert til små bokstaver før lagring/oppslag (case er ikke del av identiteten for et
/// institusjons-/stedsnavn-OPPSLAG, til forskjell fra <see cref="NavnekandidatEntitet.ForeslattTekst"/>
/// sin "virksomhet"-kategori, der case ER signal — de to normaliseringsreglene styrer to ulike
/// bekymringer og er ikke i konflikt: denne cachen normaliserer kun for treffsikkert OPPSLAG, den
/// FAKTISKE <see cref="NavnekandidatEntitet.ForeslattTekst"/>-verdien som lagres på selve kandidaten
/// beholder rå case uendret).
/// </para>
/// <para>
/// <b>Ingen TTL-utløp i første versjon</b> (§3) — institusjons-/stedsnavn endres sjelden. Et
/// NETTVERKSFEIL-oppslag (timeout, 5xx, DNS-feil osv.) skrives derimot ALDRI til denne tabellen som et
/// permanent "ingen treff" — se <see cref="EksternNavneoppslagTjeneste"/>s klassekommentar for hvorfor:
/// en forbigående feil ville ellers "forgiftet" cachen permanent (ingen utløp betyr ingen naturlig
/// retry), stikk i strid med spesifikasjonens eget prinsipp om at eksterne feil aldri skal ha en
/// varig, feilaktig konsekvens. Kun EKTE API-svar (enten et bekreftet treff eller et bekreftet
/// "ingen treff fra API-et selv") skrives hit.
/// </para>
/// </summary>
public sealed class EksternNavneoppslagCacheEntitet
{
    public Guid Id { get; set; }

    /// <summary>Normalisert (små bokstaver) søketerm — se klassekommentaren.</summary>
    public required string Term { get; set; }

    /// <summary>
    /// <c>"snl"</c>, <c>"ssr"</c> eller <c>"ssr-sted"</c> — hvilket eksternt oppslag denne raden gjelder.
    /// <para>
    /// [Ny verdi, registernavn-runden, 2026-09-08] <c>"ssr-sted"</c> er et ANNET spørsmål mot samme API
    /// som <c>"ssr"</c>, ikke en variant av det: <c>"ssr"</c> spør «finnes dette stedsnavnet?» (ja/nei,
    /// nøklet på en NAVNETERM), <c>"ssr-sted"</c> henter ALLE språkmerkede skrivemåter for ETT
    /// stedsobjekt (nøklet på <c>knr:&lt;kommunenummer&gt;</c>, se
    /// <see cref="EksternNavneoppslagTjeneste.SlaOppSsrStedAsync"/>). To ulike spørsmål må ha to
    /// cache-rader — med samme <see cref="Kilde"/> ville det ene svaret maskert det andre.
    /// </para>
    /// </summary>
    public required string Kilde { get; set; }

    /// <summary>Om det eksterne API-et faktisk fant noe for denne termen (ekte API-svar, se
    /// klassekommentaren — ALDRI satt fra et nettverksfeil-tilfelle).</summary>
    public bool Treff { get; set; }

    /// <summary>Kun ved <see cref="Treff"/>: for <c>"snl"</c> artikkelens taksonomititel (f.eks.
    /// "Offentlige etater og direktorater"); for <c>"ssr"</c> stedsnavnets <c>navneobjekttype</c>
    /// (f.eks. "Kommune", "Fylke").</summary>
    public string? TaksonomiKategori { get; set; }

    /// <summary>Kun <c>"snl"</c>, kun ved et BEKREFTET institusjonstreff (se
    /// <see cref="EksternNavneoppslagTjeneste"/>): JSON-serialisert liste over artikkelens "også kjent
    /// som"-alias (SNL-faktaboksens <c>alternative_form</c>-felt, HTML-tagger fjernet).</summary>
    public string? AliasJson { get; set; }

    /// <summary>Kun <c>"snl"</c>, kun når artikkelens faktaboks faktisk oppgir et organisasjonsnummer.</summary>
    public string? OrganisasjonsnummerFunnet { get; set; }

    /// <summary>Kun ved <see cref="Treff"/>: lenke til selve artikkelen/stedsnavn-oppslaget.</summary>
    public string? EksternUrl { get; set; }

    /// <summary>
    /// [Ny, #158] Kun <c>"snl"</c>, kun ved et bekreftet treff: artikkelens egen, normalt skrevne form
    /// av navnet — TIL FORSKJELL FRA <see cref="Term"/>, som er den normaliserte (lowercase)
    /// cache-nøkkelen, ikke en visningsform. Brukt til å foreslå en navneform ved Brreg-import
    /// (<c>POST /api/virksomheter/fra-brreg</c>) uten en ny, parallell SNL-oppslagsmekanisme.
    /// </summary>
    public string? BekreftetNavn { get; set; }

    /// <summary>
    /// [Ny, registernavn-runden, 2026-09-08] Kun <c>"ssr-sted"</c>: JSON-serialisert liste over stedets
    /// SPRÅKMERKEDE skrivemåter — <c>[{"skrivemate","sprak","skrivematestatus","navnestatus"}]</c>, se
    /// <see cref="SsrSkrivemate"/>. Bevisst et EGET felt og ikke <see cref="AliasJson"/>: den er
    /// de-facto låst til en flat <c>List&lt;string&gt;</c> av tre eksisterende (de)serialiseringspunkter
    /// (inkl. <c>NavnekandidatDto.SnlAlias</c>), og et språk/status-merket objekt der ville brukket dem.
    /// </summary>
    public string? SkrivemateJson { get; set; }

    public DateTimeOffset SlaOppTidspunkt { get; set; }
}

/// <summary>
/// Kodeliste / verdidomene (docs/03-domenemodell.md §1.4) — byggesteg 2. Tre typer (§0.1): juridisk og
/// teknisk krever <see cref="VirksomhetId"/> (virksomhetens eget arbeidsprodukt); ekstern-referanse er
/// delt/uten virksomhet (refererer en autoritativ kilde, dupliserer ikke). Ekstern-referanse har heller
/// ikke noe 'publisert'-steg (§3.1) — alltid 'gjeldende' så lenge kilden den refererer til er det.
/// </summary>
public sealed class KodelisteEntitet
{
    public Guid Id { get; set; }

    /// <summary>NULL kun for Type='ekstern-referanse' (§0.1) — juridisk/teknisk krever den (virksomhetens eget arbeidsprodukt).</summary>
    public Guid? VirksomhetId { get; set; }

    public required string Kode { get; set; } // f.eks. "KL-VANDELSOMRADE-ALKOHOLLOV"
    public required string Navn { get; set; }
    public required string Type { get; set; } // 'juridisk' | 'teknisk' | 'ekstern-referanse'
    public string? JuridiskGrunnlagEid { get; set; } // kun Type='juridisk'
    public string? EksternKildeUri { get; set; } // kun Type='ekstern-referanse'
    public string? EksternKildeVersjon { get; set; } // kun Type='ekstern-referanse'
    public required string Status { get; set; }
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }

    public List<KodelisteKodeEntitet> Koder { get; set; } = [];
}

/// <summary>
/// Én kode i en <see cref="KodelisteEntitet"/> — egen tabell (ikke jsonb), siden "Ny kode"
/// (produktkrav kap. 3.7) er en egen, inkrementell brukerhandling per kode.
/// </summary>
public sealed class KodelisteKodeEntitet
{
    public Guid Id { get; set; }
    public Guid KodelisteId { get; set; }
    public required string Kode { get; set; }
    public required string Term { get; set; }
    public string? Definisjon { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public Guid? ErstattesAvKodeId { get; set; }

    /// <summary>
    /// [Ny, barnehagedemoen PR 1, Johanns avgjørelse A 2026-12-02] Klassen (begrep med kategori klasse) som koden svarer til, for
    /// eksempel koden «kommune» i KL-FORVALTNINGSNIVA og klassen kommune (hjemmel kommuneloven § 2-1). Valgfri; brukes bare av
    /// KL-FORVALTNINGSNIVA. Om en virksomhet yter en mastertjeneste, avgjøres av <see cref="Virksomhet.Forvaltningsniva"/> (docs/17,
    /// lest etter docs/20 §0 punkt 2); klassen gir hjemmelen i kjeden. Sier koden og klassemedlemskapet ulikt, er det et hull.
    /// </summary>
    public Guid? KlasseBegrepId { get; set; }
}

/// <summary>
/// Datasett (docs/03-domenemodell.md §1.6) — byggesteg 4, minimal. Full Datasett-skjerm (produktkrav
/// kap. 3.5, filtrerbar tabell, "Nytt datapunkt") er byggesteg 6 — denne tabellen finnes nå kun fordi
/// Vilkår.input (§5.4 i referansemodellen: kardinalitet 1..N) trenger noe å peke på. Ingen egen
/// statuslivssyklus — §3 i domenemodellen spesifiserer ikke en for denne typen.
/// </summary>
public sealed class DatasettEntitet
{
    public Guid Id { get; set; }

    /// <summary>Påkrevd — ikke eksplisitt kategorisert i §0.1, behandlet som virksomhetens eget arbeidsprodukt (samme begrunnelse som Vilkår/Begrep).</summary>
    public required Guid VirksomhetId { get; set; }

    public required string Felt { get; set; } // visningsnavn
    public required string Prop { get; set; } // maskinnavn, f.eks. "styrer.fodselsdato"
    public required string Dtype { get; set; } // 'string' | 'integer' | 'boolean' | 'date' | 'object'
    public required string Type { get; set; } // 'oppslagbart' | 'brukeroppgitt' | 'utledet'
    public string? Kilde { get; set; }
    public Guid? KodelisteId { get; set; }
    public string? Grunnlag { get; set; } // rettslig grunnlag for behandling/oppslag
    public string? Lagring { get; set; } // lagringstid
    public List<string> Mottakere { get; set; } = [];
    public string? Bruk { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Faktisk parameterverdi for et Datasett-felt (2026-07-30, docs/12-fasit-handbok-leveranse.md
/// dimensjon C — "kommunale variasjoner som strukturert data, ikke fritekst"). <see cref="DatasettEntitet"/>
/// er kun en felt-DEFINISJON (Felt/Prop/Dtype) uten verdi — denne raden er selve verdien, én per
/// (Datasett, Virksomhet). <see cref="VirksomhetId"/> null betyr den nasjonale standardverdien
/// (speiler rundskriv-eksempelets §8.4-standardregel-rad for kommuner uten eget registrert regelsett)
/// — håndheves som maks én rad per Datasett via en egen filtrert unik-indeks, se RegelIdeDbContext.
/// </summary>
public sealed class DatasettVerdiEntitet
{
    public Guid Id { get; set; }
    public Guid DatasettId { get; set; }
    public Guid? VirksomhetId { get; set; }
    public required string VerdiJson { get; set; } // validert med JsonSerialiseringHjelper.ValiderJsonObjekt
    public string? Kilde { get; set; } // fritekst, f.eks. "Retningslinjer 2024–2028, vedtatt 12.06.2024"
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Vilkår (docs/03-domenemodell.md §1.8) — bladnode i vilkårstreet (INV-1, referansemodell §5.4:
/// <c>Vilkår.barn = ∅</c>, aldri barn). Samme basemetadata/statusløp-mønster som <see cref="TjenesteEntitet"/>.
/// </summary>
public sealed class VilkarEntitet
{
    public Guid Id { get; set; }

    /// <summary>[ENDRET, pilot sykt barn, prosjekteierens avgjørelse 2026-12-11] Nullbar. NULL betyr samlenivå: et vilkår på en
    /// mastertjeneste, skrevet av tjenestefasiten (<see cref="TjenestefasitImport"/>), samme betydning som NULL har på
    /// <see cref="TjenesteEntitet.VirksomhetId"/> (docs/17 §5.3). Vilkår en virksomhet lager selv, har alltid eier.</summary>
    public Guid? VirksomhetId { get; set; }

    /// <summary>[Ny, pilot sykt barn, 2026-12-11] Hvor vilkåret kommer fra, for eksempel
    /// <c>fasit:tjenester/sykt-barn.json:pleiepenger:v1</c>. Samme form som <see cref="TjenesteEntitet.OppdagelsesKilde"/>; nøkkelen i
    /// presisjonsregisteret (data/fasit/presisjon.json). NULL for vilkår et menneske har lagt inn.</summary>
    public string? OppdagelsesKilde { get; set; }

    /// <summary>
    /// Hvilken tjeneste dette vilkåret er identifisert for (2026-07-31, fasit-runde 5) — bevisst
    /// atskilt fra om vilkåret faktisk er koblet inn i tjenestens vilkårstre
    /// (<see cref="RegelnodeBarnEntitet"/>). Å identifisere et vilkår fra lovteksten er et lettere,
    /// tidligere steg enn å sette opp selve regelgrafen — se docs/12-fasit-handbok-leveranse.md.
    /// Nullable for eksisterende/generiske vilkår opprettet før dette feltet fantes.
    /// </summary>
    public Guid? TjenesteId { get; set; }

    public required string Tittel { get; set; }
    public string? Beskrivelse { get; set; }
    public string? GeneriskMal { get; set; } // fritekst-kode, f.eks. "GM-VANDEL-PERSON" — ingen egen registertabell i v1
    public required string Vilkarstype { get; set; } // 'formell' | 'materiell'
    public string? GjelderRolle { get; set; }
    public string JuridiskGrunnlagJson { get; set; } = "[]"; // liste {kilde, eId}
    public Guid? BegrepId { get; set; }
    public required string Vurderingstype { get; set; } // 'regelbasert' | 'skjonnsbasert' | 'hybrid'
    public string ParametreJson { get; set; } = "{}";

    /// <summary>Kun relevante når <see cref="Vurderingstype"/> ∈ {skjonnsbasert, hybrid} — håndhevet i VilkarregisterTjeneste, ikke DB-constraint.</summary>
    public Guid? SkjonnsgrunnlagBegrepId { get; set; }

    /// <summary>Liste {navn, beskrivelse, presedensreferanse?} — presedensreferanse er ubrukelig til byggesteg 3 finnes, samme utsettelsesmønster som HandbokKommentarMetadataEntitet.PraksisJson.</summary>
    public string SkjonnsmomenterJson { get; set; } = "[]";

    public bool KreverDokumentasjon { get; set; }
    public string? Eskaleringsrolle { get; set; }
    public string? VeiledningTilBruker { get; set; }
    public string? VeiledningTilSaksbehandler { get; set; }

    /// <summary>
    /// Lett annotering (2026-07-30, se docs/10-rules-as-code-landskap.md Trinn 1b) — markerer at denne
    /// "vilkår"-noden egentlig er en beregnet verdi/aggregert faktum (f.eks. bevillingsgebyr etter
    /// alkoholforskriften § 6-2), ikke en ekte testbar betingelse. Rent annoterende i v1 — ingen egen
    /// Formel-nodetype eller beregningsmotor; se referansemodellen §5.8 for hvorfor dette IKKE er en
    /// full ontologiendring.
    /// </summary>
    public bool ErFormel { get; set; }
    public string? FormelBeskrivelse { get; set; }

    public required string Status { get; set; }
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>Join-tabell for Vilkår.input (§5.4: kardinalitet 1..N mot Datasett). Ingen minimum håndheves ved opprettelse — bygges inkrementelt, en villet v1-forenkling.</summary>
public sealed class VilkarInputDatasettEntitet
{
    public Guid Id { get; set; }
    public Guid VilkarId { get; set; }
    public Guid DatasettId { get; set; }
}

/// <summary>
/// Regelnode (docs/03-domenemodell.md §1.9) — komposisjonsnode. Kalt "regelnode" i kode/API for å
/// unngå navnekollisjon med forklaringsmodell-apis "Regel" (referansemodell §5.6), som betyr noe helt
/// annet (det eksporterte, operasjonaliserte artefaktet).
/// </summary>
public sealed class RegelnodeEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }

    public required string Tittel { get; set; }
    public string? Beskrivelse { get; set; }
    public string? GeneriskMal { get; set; }
    public required string BarnOperator { get; set; } // 'OG' | 'ELLER' | 'IKKE'
    public required string UtdataNavn { get; set; }
    public required string UtdataType { get; set; }

    /// <summary>Kun rotnoden i et vilkårstre kjennetegnes slik (INV-5) — rotnodens utdata er selve vedtaksforslaget.</summary>
    public bool ErRotnode { get; set; }

    public string JuridiskGrunnlagJson { get; set; } = "[]";
    public string? InnvilgelseTekst { get; set; }
    public string? AvslagTekst { get; set; }

    public required string Status { get; set; }
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>Polymorf join-tabell for Regelnode.barn[] (1..N, INV-2) — et barn er enten et Vilkår eller en annen Regelnode (rekursivt).</summary>
public sealed class RegelnodeBarnEntitet
{
    public Guid Id { get; set; }
    public Guid RegelnodeId { get; set; }
    public required string BarnType { get; set; } // 'vilkar' | 'regelnode'
    public Guid BarnId { get; set; }

    /// <summary>
    /// Rekkefølge blant søsknene til samme RegelnodeId (2026-07-30) — settes av
    /// RegelnoderegisterTjeneste.KobleBarnAsync som "append til slutten". Fantes ikke før;
    /// nødvendig for en stabil beslutnings-ordnet traversering (veiledningsvisningen).
    /// </summary>
    public int Rekkefolge { get; set; }
}

/// <summary>
/// Unntak (docs/03-domenemodell.md §1.10). <see cref="GjelderRegelId"/> og <see cref="BetingelseId"/>
/// er begge påkrevd (INV-3/INV-4, referansemodell §5.4) — et Unntak kan ikke opprettes uten begge.
/// </summary>
public sealed class UnntakEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }

    public required string Tittel { get; set; }
    public string? Beskrivelse { get; set; }

    /// <summary>INV-3 — peker alltid på en Regelnode, aldri et Vilkår direkte.</summary>
    public required Guid GjelderRegelId { get; set; }

    /// <summary>INV-4 — selve "med mindre …"-testen. Vilkår eller Regelnode, samme rekursjon som Regelnode.barn.</summary>
    public required string BetingelseType { get; set; } // 'vilkar' | 'regelnode'
    public required Guid BetingelseId { get; set; }

    public string JuridiskGrunnlagJson { get; set; } = "[]";
    public required string Status { get; set; }
    public int Versjon { get; set; } = 1;
    public string Entitetsstatus { get; set; } = "gjeldende";
    public Guid? ErstatterId { get; set; }
    public DateOnly? GyldigFra { get; set; }
    public DateOnly? GyldigTil { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>
/// Veiledningskommentar på en vilkårstre-node (2026-07-30, docs/12-fasit-handbok-leveranse.md
/// "Hovedfunn" + dimensjon A). En lettere, polymorf parallell til håndbok-kommentarer — IKKE en
/// generalisering av <see cref="HandbokKommentarMetadataEntitet"/> (den er hard delt-primærnøkkel mot
/// RettskildeNodeEntitet, se RegelIdeDbContext). Samme polymorfe mønster som
/// <see cref="TekstTaggEntitet.Kind"/>/<c>RefId</c> og <see cref="RegelnodeBarnEntitet.BarnType"/>/
/// <c>BarnId</c> — <see cref="MalType"/>/<see cref="MalId"/> peker på et Vilkår, en Regelnode eller
/// et Unntak.
/// </summary>
public sealed class VilkarstreKommentarEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }
    public required string MalType { get; set; } // 'vilkar' | 'regelnode' | 'unntak'
    public required Guid MalId { get; set; }

    /// <summary>
    /// Proveniens-merking på selve avsnittet — fasit-dimensjon A: "hvor sikker/kildebasert er DETTE
    /// avsnittet", ikke "hvilken dokumenttype er dette" (derfor en egen enum, ikke en gjenbruk av
    /// HandbokForfatterTjeneste sin dokumenttype-liste).
    /// </summary>
    public required string Dokumenttype { get; set; } // 'kommentar' | 'hjemmel' | 'praktisk-rad' | 'sjekkliste'

    public required string TekstHtml { get; set; } // sanert med KommentarTekstSanering, samme allow-list som håndbok

    /// <summary>
    /// Intern sorteringsnøkkel blant flere kommentarer PÅ SAMME node — node-til-node-rekkefølgen
    /// dekkes av vilkårstre-traverseringen selv. Settes KUN av <see
    /// cref="VilkarstreKommentarTjeneste.OpprettAsync"/> (append) og <see
    /// cref="VilkarstreKommentarTjeneste.FlyttAsync"/> (swap med nabo) — aldri av en klient som en
    /// fritt valgt literal verdi (2026-07-31, docs/12-fasit-handbok-leveranse.md "Prinsipp: rekkefølge
    /// og nummerering er alltid beregnet, aldri en redigerbar literal"). Visningsnummerering (hvis
    /// noe fremtidig UI trenger å vise "1.", "2." osv.) skal alltid beregnes fra listeposisjon ved
    /// rendering, aldri leses direkte fra dette feltet som en streng.
    /// </summary>
    public int Rekkefolge { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

public sealed class ProveniensEntitet
{
    public Guid Id { get; set; }

    /// <summary>NULL når den underliggende hendelsen gjaldt en delt/nasjonal entitet (§ RettskildeEntitet.VirksomhetId).</summary>
    public Guid? VirksomhetId { get; set; }

    public required string EntitetType { get; set; } // 'rettskilde' | 'begrep' | 'vilkar' | 'regelnode' | 'unntak' | …
    public Guid EntitetId { get; set; }
    public required string EndretAv { get; set; }
    public DateTimeOffset Dato { get; set; }
    public required string Handling { get; set; } // 'opprettet' | 'endret' | 'foreslatt_av_ai' | 'foreslatt_av_annen_virksomhet' | 'validert' | 'publisert' | 'arkivert'
    public string? KildeReferanserJson { get; set; } // jsonb
    public string? AiForslagVersjon { get; set; }
    public string? GodkjentAv { get; set; }

    /// <summary>
    /// [Ny, 2026-08-28, import-wizard-runden] Kun satt når <see cref="Handling"/> er
    /// <c>'foreslatt_av_annen_virksomhet'</c> — hvilken virksomhet som faktisk KJØRTE importen og
    /// dermed foreslo denne raden til <see cref="VirksomhetId"/> (mål-/eier-virksomheten). Samme
    /// additive mønster som <see cref="AiForslagVersjon"/> — ingen eksisterende kallere av
    /// <see cref="ProveniensEntitet"/> påvirkes.
    /// </summary>
    public Guid? ForeslattAvVirksomhetId { get; set; }
}

/// <summary>
/// Kunnskapsbibliotek (byggesteg 5 runde 1, docs/06-veikart.md "Byggesteg 5 — AI-forslag") — en lenke
/// til virksomhetens nettside/andre kilder som beskriver hva den leverer. Brukes kun av
/// «Identifiser tjenester»-agenten (<see cref="TjenesteregisterTjeneste"/>) som ekstra kontekst utover
/// valgte rettskilder. Alltid virksomhetens eget arbeidsprodukt, aldri delt (samme begrunnelse som
/// <see cref="TjenesteEntitet.VirksomhetId"/>). Rått kildemateriale, ikke et forfattet arbeidsprodukt —
/// ingen Status/Versjon/Entitetsstatus, sletting er hard delete.
/// </summary>
public sealed class KunnskapsbibliotekLenkeEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }
    public required string Url { get; set; }
    public string? Beskrivelse { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Kunnskapsbibliotek — opplastet fil (byggesteg 5 runde 2), samme rolle som
/// <see cref="KunnskapsbibliotekLenkeEntitet"/> (rått kildemateriale til «Identifiser tjenester»,
/// ingen Status/Versjon, hard delete), men for faktiske dokumenter (PDF/Word) i stedet for lenker.
/// Egen tabell fremfor en <c>Type</c>-diskriminator på lenke-entiteten, siden formen er helt ulik
/// (binært innhold + utvunnet tekst vs. en ren URL) — samme begrunnelse som andre steder i kodebasen
/// der ulike kilde-typer får separate entitetsklasser. <see cref="Innhold"/> lagres som bytea i
/// Postgres (ikke ekstern blob-lagring — se docs/14-byggesteg5-teknisk-design.md). Tekstlaget i
/// <see cref="UtvunnetTekst"/> er allerede validert ikke-tomt av
/// <see cref="KunnskapsbibliotekTekstUtvinner"/> før raden opprettes — rene skann uten tekstlag
/// avvises der og når aldri hit.
/// </summary>
/// <summary>
/// Søkbar katalograd over Lovdatas bulk-datasett (byggesteg 5 runde 2) — KUN metadata (tittel/type),
/// aldri full strukturert tekst. <see cref="Datokode"/> er primærnøkkel og brukes direkte som input til
/// eksisterende <c>POST /api/rettskilder/lovdata</c> (uendret) når brukeren velger et treff. Hele
/// katalogen slettes og bygges på nytt ved hver <see cref="LovdataKatalogTjeneste.SikreOppdatertKatalogAsync"/>
/// (foreldet etter 24t, matcher Lovdatas nattlige oppdateringssyklus) — <see cref="SistOppdatert"/> er
/// derfor identisk på alle rader fra samme bygging.
/// </summary>
public sealed class LovdataKatalogOppforingEntitet
{
    public required string Datokode { get; set; }
    public required string Tittel { get; set; }
    public required string Type { get; set; } // 'lov' | 'forskrift'
    public DateTimeOffset SistOppdatert { get; set; }
}

/// <summary>
/// Ett resultat per KJENT Lovdata-dokument (fra bulk-arkivet) etter siste
/// <see cref="LovdataFullimportTjeneste"/>-forsøk på full AKN-import — uansett om forsøket lyktes.
/// Formålet (2026-08-20, oppfølging av full Lovdata-synkronisering) er å kunne SE, i databasen,
/// nøyaktig hvilke dokumenter parseren i dag IKKE takler (<see cref="Importert"/> = false), med nok
/// metadata til å prioritere/utvide parseren case-by-case i stedet for å gjette en generell løsning
/// — se docs/13-backlog.md §6. <see cref="Eli"/> er alltid satt, UANSETT utfall: den er avledet rent
/// fra datokoden (<c>LovdataIdentifikatorer.AvledEliFraDatokode</c>), ikke fra den strukturelle
/// AKN-parsingen som nettopp er det som kan feile — derfor alltid tilgjengelig som en direkte lenke
/// til Lovdata-ressursen selv når importen mislykkes. <see cref="Datokode"/> er primærnøkkel (samme
/// mønster som <see cref="LovdataKatalogOppforingEntitet"/>) — én rad per kjent dokument, overskrevet
/// ved hver ny kjøring (ikke historikk over tid — kun SISTE kjente status er interessant her).
/// </summary>
public sealed class LovdataImportstatusEntitet
{
    public required string Datokode { get; set; }
    public required string Type { get; set; } // 'lov' | 'forskrift'

    /// <summary>Beste-forsøk tittel (se <c>LovdataBulkHenter.LesTittelBesteForsok</c>) — null hvis
    /// selv det enkle tittel-uttrekket feilet (svært sjeldent, uavhengig av hovedparseren).</summary>
    public string? Tittel { get; set; }

    /// <summary>Lovdatas offisielle ELI, dobler som direkte URL (<c>https://lovdata.no/eli/...</c>).</summary>
    public required string Eli { get; set; }

    /// <summary>Flagget brukeren ba om: false = dette dokumentet er IKKE importert (parseren avviste det).</summary>
    public required bool Importert { get; set; }

    /// <summary>Satt når <see cref="Importert"/> er true — hvilken <see cref="RettskildeEntitet"/> dette ble.</summary>
    public Guid? RettskildeId { get; set; }

    /// <summary>Satt når <see cref="Importert"/> er false — den faktiske unntaksmeldingen, til triage.</summary>
    public string? Feilmelding { get; set; }

    public DateTimeOffset SistForsoktTidspunkt { get; set; }
}

/// <summary>
/// [Ny, feillogg-runden, 2026-09-10, GitHub-issue #201 del A, alternativ (b)] Én rad PER FEILET
/// importforsøk, knyttet til KJØRINGEN (<see cref="KjoringId"/>) forsøket skjedde i — motstykket til
/// <see cref="LovdataImportstatusEntitet"/>, som er en UPSERT (kun ÉTT siste forsøk per dokument, se
/// den klassens kommentar) og derfor ikke kan svare "hvilke dokumenter feilet i kjøring N" for en
/// kjøring N som senere er overskrevet av et nyere forsøk (kjøring N+5) på samme dokument.
/// <para>
/// Johann (issue #201, 2026-09-04): «Det er interessant om du kan lage en liste over de objektene
/// som feiler slik at vi er transparente. Altså en feillog pr.synk som kan klikke seg inn på.»
/// Alternativ (b) fra issuets undersøkelse ble valgt FRAMFOR en nullable FK-kolonne på
/// <see cref="LovdataImportstatusEntitet"/> selv (alternativ (a)) nettopp fordi (a) også kun ville
/// husket SISTE forsøk per dokument — samme begrensning som selve UPSERT-tabellen har i dag.
/// </para>
/// <para>
/// Skrevet KUN ved feil (<see cref="LovdataFullimportTjeneste.KjorAsync"/>s catch-gren, via
/// <see cref="LovdataImportstatusTjeneste.OppdaterAsync"/>s <c>kjoringId</c>-parameter) — ALDRI ved
/// suksess. Holder tabellen liten (~25 av 5871 dokumenter i kveldens kjøring, se issue #201) og
/// unngår å duplisere det <see cref="LovdataImportstatusEntitet"/> allerede dekker for vellykkede
/// forsøk. Skrives KUN når <c>kjoringId</c> er oppgitt — enkeltimport via
/// <c>POST /api/rettskilder/lovdata</c> (samme <see cref="LovdataImportstatusTjeneste"/>-metode, men
/// UTENFOR en Lovdata-resynk-kjøring) har ingen kjøring å knytte forsøket til, og skal derfor ikke
/// skrive hit.
/// </para>
/// </summary>
public sealed class LovdataImportstatusHistorikkEntitet
{
    public required Guid Id { get; set; }

    /// <summary>FK til <see cref="LovdataResynkKjoringEntitet.Id"/> — HVILKEN kjøring forsøket skjedde i.</summary>
    public required Guid KjoringId { get; set; }

    public required string Datokode { get; set; }
    public required string Type { get; set; } // 'lov' | 'forskrift'
    public string? Tittel { get; set; }
    public required string Eli { get; set; }

    /// <summary>Den faktiske, feilkjedede unntaksmeldingen (<c>BeskrivFeilKjede</c>) — samme innhold som
    /// hadde havnet i <see cref="LovdataImportstatusEntitet.Feilmelding"/> for dette forsøket.</summary>
    public string? Feilmelding { get; set; }

    public required DateTimeOffset ForsoktTidspunkt { get; set; }
}

/// <summary>Konstanter for <see cref="LovdataResynkKjoringEntitet.Utlost"/> — hvilken av de tre reelle
/// triggerveiene (oppstart / manuell / planlagt, GitHub-issue #104) som startet kjøringen.</summary>
public static class LovdataResynkUtlost
{
    public const string Oppstart = "Oppstart";
    public const string Manuell = "Manuell";
    public const string Planlagt = "Planlagt";
}

/// <summary>Konstanter for <see cref="LovdataResynkKjoringEntitet.Status"/>.</summary>
public static class LovdataResynkStatus
{
    public const string Pagar = "Pågår";
    public const string Fullfort = "Fullført";
    public const string Feilet = "Feilet";
}

/// <summary>
/// Kjøre-HISTORIKK for <see cref="LovdataFullimportTjeneste"/> (administrasjon-Lovdata-resynk, GitHub-
/// issue #104) — én rad per faktisk KJØRING (til forskjell fra <see cref="LovdataImportstatusEntitet"/>,
/// som er én rad per DOKUMENT og kun husker SISTE forsøk). Skrives av <see cref="LovdataResynkKjoringTjeneste"/>
/// fra alle tre reelle triggerveier (<see cref="LovdataResynkUtlost"/>): appoppstart
/// (<c>LovdataFullimportBakgrunnstjeneste</c>), en saksbehandler som trykker manuelt (administrasjonssiden),
/// og den planlagte sjekken (<c>LovdataResynkPlanleggerTjeneste</c>/<c>LovdataResynkPlanleggerBakgrunnstjeneste</c>)
/// basert på <see cref="LovdataResynkInnstillingEntitet"/>.
/// <para>
/// Raden opprettes med <see cref="Status"/>=<see cref="LovdataResynkStatus.Pagar"/> FØR selve
/// <see cref="LovdataFullimportTjeneste.KjorAsync"/>-kallet (som kan ta flere minutter), slik at
/// administrasjonssiden kan vise en pågående kjøring mens den fortsatt jobber — se
/// <see cref="LovdataResynkKjoringTjeneste.StartKjoringAsync"/>/<c>FullforKjoringAsync</c>.
/// </para>
/// <para>
/// Resultat-tellerne (<see cref="Nye"/> osv., speiler <see cref="LovdataFullimportResultat"/>) er
/// bevisst NULLABLE — de er ukjente mens kjøringen pågår, og forblir null hvis kjøringen feiler totalt
/// (f.eks. Lovdatas bulk-arkiv utilgjengelig) FØR noen dokumenter i det hele tatt ble behandlet.
/// <see cref="NyeVersjoner"/> er den ene telleren issue #104 ba om å synliggjøre EKSTRA tydelig i UI-et:
/// hvor mange dokumenter som faktisk fikk endret INNHOLD ved denne kjøringen (til forskjell fra
/// <see cref="Nye"/>, som bare er nyoppdagede dokumenter) — se docs/13-backlog.md §6. En eventuell
/// menneskelig godkjenningskø FØR slike <see cref="NyeVersjoner"/>-treff "gjelder" er en bevisst IKKE
/// besluttet avveining (flagget i PR-en for #104) — denne tabellen gjør kun endringsomfanget SYNLIG,
/// den bygger ingen godkjenningsflyt.
/// </para>
/// </summary>
public sealed class LovdataResynkKjoringEntitet
{
    public required Guid Id { get; set; }

    /// <summary>Én av <see cref="LovdataResynkUtlost"/>.</summary>
    public required string Utlost { get; set; }

    /// <summary>Navnet på brukeren som trykket manuelt — kun satt når <see cref="Utlost"/> er
    /// <see cref="LovdataResynkUtlost.Manuell"/>. Null for Oppstart/Planlagt (ingen menneske involvert).</summary>
    public string? UtlostAvBruker { get; set; }

    /// <summary>Én av <see cref="LovdataResynkStatus"/>.</summary>
    public required string Status { get; set; }

    public required DateTimeOffset StartetTidspunkt { get; set; }

    /// <summary>Satt når kjøringen er ferdig, uansett om den lyktes eller ikke (Status != Pågår).</summary>
    public DateTimeOffset? FullfortTidspunkt { get; set; }

    public int? Nye { get; set; }
    public int? NyeVersjoner { get; set; }
    public int? Uendret { get; set; }
    public int? Feilet { get; set; }
    public int? TotaltBehandlet { get; set; }

    /// <summary>Satt kun ved TOTAL feil (Status=Feilet) — f.eks. Lovdatas bulk-arkiv utilgjengelig.
    /// Feil på ENKELTDOKUMENTER innad i en ellers vellykket kjøring vises i stedet i <see cref="Feilet"/>
    /// (telleren) og i <c>lovdata_importstatus</c> (<see cref="LovdataImportstatusEntitet"/>) — de stopper
    /// aldri hele kjøringen, se <see cref="LovdataFullimportTjeneste.KjorAsync"/>.</summary>
    public string? Feilmelding { get; set; }

    /// <summary>
    /// [Ny, aksjonskrok-runden, 2026-09-10, GitHub-issue #201 del B] Rettskilde-ID-ene som fikk utfall
    /// <see cref="RettskildeImportUtfall.Ny"/> (STRENGT dette, IKKE <see cref="RettskildeImportUtfall.ForfremmetStub"/>
    /// — se <see cref="LovdataFullimportTjeneste.KjorAsync"/>s kommentar for hvorfor de to holdes atskilt
    /// her selv om de begge teller inn i <see cref="Nye"/>) i DENNE kjøringen — helt NYE rettskilder,
    /// aldri sett før. Grunnlaget for varslingsraden på administrasjonssiden ("N nye kilder oppdaget i
    /// kjøring X — kjør navnekandidat-sveip?") og for selve sveipet når noen trykker bekreft-knappen
    /// (<c>POST .../navnekandidat-sveip</c>) — se den klassens kommentar.
    /// <para>
    /// <b>[LÅST, Johann 2026-09-10, kommentar på issue #201]</b> Bevisst IKKE fullautomatisk sveip ved
    /// oppdagelse (motsatt av issuets EGEN opprinnelige anbefaling) — et menneske må trykke bekreft
    /// FØR selve sveipet kjøres. Denne listen er derfor mellomlagring mellom "kjøringen oppdaget noe
    /// nytt" og "noen bekreftet", ikke en kø som tømmes automatisk.
    /// </para>
    /// </summary>
    public List<Guid> NyeRettskildeIder { get; set; } = [];

    /// <summary>Satt når bekreft-knappen er trykket og navnekandidat-sveipet for <see cref="NyeRettskildeIder"/>
    /// er utført — null inntil da. Skjuler varslingsraden i UI-et etter at den er behandlet (uansett om
    /// sveipet faktisk fant noen kandidater eller ikke — poenget er at OPPFØLGINGEN er gjort).</summary>
    public DateTimeOffset? NyeKilderSveipUtfortTidspunkt { get; set; }

    /// <summary>Navnet på brukeren som trykket bekreft-knappen — ALDRI en systembruker-konstant, siden
    /// dette (til forskjell fra selve fullimporten) er en eksplisitt menneskelig handling (Johanns
    /// bekreftelsessteg-beslutning over). Samme <c>opprettetAv</c>-verdi sendes videre til
    /// <see cref="NavnekandidatOppdagelseTjeneste.SveipAsync"/>, så hver opprettet
    /// <see cref="NavnekandidatEntitet.OpprettetAv"/> viser den samme personen.</summary>
    public string? NyeKilderSveipUtfortAv { get; set; }
}

/// <summary>
/// DATABASE-lagret frekvensinnstilling for automatisk Lovdata-resynk (administrasjon-Lovdata-resynk,
/// GitHub-issue #104) — erstatter/utvider IKKE <c>RegelIde:LovdataFullimport:AktivVedOppstart</c>
/// (fortsatt appsettings, styrer KUN engangskjøringen ved appoppstart), men er den NYE, ekte
/// frekvensstyringen brukeren ba om: "hvor OFTE resynk skal kjøre automatisk", endrbar fra
/// administrasjonssiden UTEN redeploy. Singleton-rad (<see cref="Id"/> er alltid <c>1</c>, samme mønster
/// som andre ett-rad-per-system-innstillinger ville brukt) — det finnes kun ÉN global frekvens, ikke én
/// per virksomhet/bruker.
/// <para>
/// Enkel modell, bevisst IKKE cron: <see cref="IntervallTimer"/> null ELLER 0 betyr "aldri" (kun
/// oppstart/manuell), ellers et fritt antall timer mellom hver planlagte kjøring. UI-et tilbyr
/// "Daglig" (24) / "Ukentlig" (168) som snarveier over det samme feltet, pluss et fritt tall — se
/// <see cref="LovdataResynkPlanlegging.SkalKjoreNaa"/> for selve avgjørelsen (siste kjørings
/// <see cref="LovdataResynkKjoringEntitet.StartetTidspunkt"/> + dette intervallet, sjekket periodisk av
/// <c>LovdataResynkPlanleggerBakgrunnstjeneste</c> — IKKE et fullverdig cron-bibliotek).
/// </para>
/// </summary>
public sealed class LovdataResynkInnstillingEntitet
{
    /// <summary>Alltid <c>1</c> — singleton-rad, se klassekommentaren.</summary>
    public required int Id { get; set; }

    /// <summary>Null eller 0 = aldri automatisk (kun oppstart/manuell). Ellers antall timer mellom
    /// hver planlagte kjøring.</summary>
    public int? IntervallTimer { get; set; }

    public DateTimeOffset SistEndretTidspunkt { get; set; }

    /// <summary>Navnet på brukeren som sist endret innstillingen. Null hvis raden aldri er eksplisitt
    /// lagret av en bruker ennå (kun opprettet med standardverdier av <c>HentAsync</c>).</summary>
    public string? SistEndretAv { get; set; }
}

/// <summary>
/// <c>NettsideSti</c> (§3.1/§3.4) — én av potensielt FLERE navigasjonsstier en nettside opptrer
/// under. §3.4 er eksplisitt: "lagre ALLE stier en node opptrer under som separate rader. Å velge én
/// sti og kaste resten kaster informasjon." — derfor egen tabell (1:N), ikke et enkelt strengfelt.
/// <para>
/// **Punkt 8 (avklaringsrunde 2026-08-13) — full konvergens**: <c>NettsideDokumentEntitet</c> er
/// fjernet. En nettside ER nå en ordinær <see cref="RettskildeEntitet"/> med
/// <c>Kildetype="Brukerveiledning"</c> (se <see cref="RegelIde.Data.BrukerveiledningImportTjeneste"/>),
/// samme nodetre-maskineri som håndbok. <see cref="RettskildeId"/> peker derfor nå på
/// <c>rettskilder.Id</c>, ikke en egen <c>nettside_dokumenter</c>-tabell — formen (Id/FK/Sti/StiType)
/// er UENDRET, kun FK-målet er repekt (§3.4s multi-sti-egenskap ER reell og nettside-spesifikk, ingen
/// annen doctype trenger den, derfor fortsatt egen tabell — se <see cref="RettskildeEntitet.Stier"/>).
/// </para>
/// </summary>
public sealed class NettsideStiEntitet
{
    public Guid Id { get; set; }
    public Guid RettskildeId { get; set; }

    /// <summary>F.eks. "innbyggerhjelpen/naring-avgifter-og-anskaffelser/naring/bevilling-og-tillatelser"
    /// (tematisk) eller "omkommunen/avdelinger/kontor-for-skjenkesaker" (organisatorisk) — §3.4s egne
    /// eksempler, verifisert mot ekte data denne runden (se data/kilder/raw-nettside/README.md).</summary>
    public required string Sti { get; set; }

    /// <summary>'tematisk' | 'organisatorisk' (§3.4).</summary>
    public required string StiType { get; set; }
}

/// <summary>
/// Deterministiske kanter FRA en nettside (§3.2): <c>lenker_til</c> og <c>lovdatalenke</c>. EGEN
/// tabell — punkt 8s avklaring: vurdert MOT konvergens med <see cref="RettskildeReferanseEntitet"/>
/// (siden begge nå har en <see cref="RettskildeNodeEntitet"/>-FK som kilde etter denne rundens
/// endring), men IKKE konvergert, fordi feltene ikke passer uten friksjon:
/// <see cref="RettskildeReferanseEntitet.TilEid"/> er PÅKREVD der (en referanse peker alltid på en
/// presis paragraf), mens en nettside-lenke ofte IKKE har noe presist mål (ekstern lenke, eller en
/// hel rettskilde uten paragraf-presisjon); <see cref="RaaHref"/>/<see cref="AnkerTekst"/>/
/// <see cref="TilEidKandidat"/> har heller ingen mening for en Lovdata-kryssreferanse og ville blitt
/// alltid-NULL-kolonner der (samme antipattern <see cref="HandbokKommentarMetadataEntitet"/> og
/// <see cref="RettskildeNodeEmbeddingEntitet"/> allerede unngår ved å være egne tabeller). Ny, liten
/// tabell er derfor fortsatt riktigere enn gjenbruk — se <see cref="RegelIde.Kildekonvertering.NettsideTekstParser"/>
/// for den opprinnelige begrunnelsen (uendret i sak, kun FK-formen er ny).
/// </summary>
public sealed class NettsideLenkeEntitet
{
    public Guid Id { get; set; }

    /// <summary>
    /// Punkt 8: var <c>FraNettsideDokumentId</c> (FK mot den nå fjernede <c>NettsideDokumentEntitet</c>).
    /// Peker nå på SIDEN-NODEN (<see cref="RettskildeNodeEntitet"/> med <c>NodeType="side"</c>) en
    /// <see cref="RegelIde.Data.BrukerveiledningImportTjeneste"/>-import oppretter — samme FK-form som
    /// <see cref="RettskildeReferanseEntitet.FraNodeId"/> nå.
    /// </summary>
    public Guid FraNodeId { get; set; }

    /// <summary>'lenker_til' | 'lovdatalenke' (§3.2).</summary>
    public required string Type { get; set; }

    /// <summary>Den eksakte href-en/URL-en funnet i kildeteksten — ALDRI normalisert bort, selv
    /// etter at <see cref="TilRettskildeId"/> er løst, samme "vis kilden, ikke bare konklusjonen"-
    /// prinsipp som <see cref="RettskildeReferanseEntitet"/>.</summary>
    public required string RaaHref { get; set; }

    public string? AnkerTekst { get; set; }

    /// <summary>
    /// KUN for <see cref="Type"/> = 'lovdatalenke': ELI-formen parset deterministisk av
    /// <c>RegelIde.Kildekonvertering.LovdataUrlTolker</c> fra en moderne
    /// <c>lovdata.no/dokument/{NL|SF}/{lov|forskrift}/{dato}</c>-URL — f.eks.
    /// <c>"https://lovdata.no/eli/lov/1989/06/02/27/nor"</c>. Samme "ingen gjettet fallback, men
    /// heller ikke krasj"-prinsipp som <c>HjemmelMønster</c> i <c>HandbokTekstParser</c>: NULL når
    /// lenken er en lovdata.no-URL i et av de ELDRE, IKKE-håndterte formatene (se
    /// data/kilder/raw-nettside/README.md).
    /// </summary>
    public string? TilEidKandidat { get; set; }

    /// <summary>
    /// Punkt 8: kollapser den TIDLIGERE <c>TilNettsideDokumentId</c> (intern nettside-til-nettside-lenke)
    /// OG denne (lovdatalenke/PDF-omtale-lenke til en importert håndbok) til ÉN kolonne — siden ALLE
    /// lenkemål nå er <see cref="RettskildeEntitet"/>-rader (en nettside ER en rettskilde), finnes
    /// ikke lenger to ulike måltyper å skille mellom. Løst DB-avhengig av
    /// <see cref="RegelIde.Data.NettsideGrafKobler.LoosLenkerAsync"/>, ikke av parseren.
    /// </summary>
    public Guid? TilRettskildeId { get; set; }
}

public sealed class KunnskapsbibliotekFilEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }
    public required string Filnavn { get; set; }
    /// <summary>Valgfri, menneskelesbar tittel (byggesteg 5 runde 3) — samme rolle som Lenke.Beskrivelse. Vises i UI i stedet for Filnavn når satt.</summary>
    public string? Tittel { get; set; }
    public required string Filtype { get; set; } // 'pdf' | 'docx'
    public required byte[] Innhold { get; set; }
    public required string UtvunnetTekst { get; set; }
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

/// <summary>
/// Rå, uforandret kopi av én oppføring fra en ekstern skjema-/tjenestekatalog — et frittstående
/// HØSTELAG, ikke en del av domenemodellen. Første og eneste kilde denne runden er Oppgaveregisteret
/// (Brønnøysundregistrene), se <see cref="RegelIde.Data.OppgaveregisterHenter"/>. Formålet er å samle
/// inn strukturert kildemateriale FØR det tolkes inn i appens domenemodell, ikke å erstatte den
/// tolkningen — "høst struktur, ikke generer den".
/// <para>
/// (a) **Bevisst INGEN FK** til <see cref="TjenesteEntitet"/>, <see cref="VilkarEntitet"/>, eller noen
/// fremtidig Rettighet/Samhandling-entitet. docs/17-forvaltningsstruktur-master-tjeneste.md og
/// docs/18-vurdering-rettighet-samhandling-modell.md diskuterer fortsatt om/hvordan Tjeneste-modellen
/// bør revideres (en mulig Rettighet/Samhandling-splitt) — uavklart på flere punkter per 2026-08-14.
/// Denne tabellen skal verken vente på det svaret eller forutsette hvilket svar som vinner: mapping
/// til domenemodellen er en egen, senere beslutning, tatt av en annen komponent enn denne.
/// </para>
/// <para>
/// (b) <see cref="RaaJson"/> ER sannheten — den fullstendige, ufortolkede kildeposten, lagret verbatim
/// (byte-for-byte fra kildens respons). De øvrige kolonnene
/// (<see cref="Kildetype"/>/<see cref="EksternId"/>/<see cref="InnholdsHash"/>/<see cref="HentetTidspunkt"/>)
/// finnes KUN for å identifisere/deduplisere rader ved re-høsting — vi vet ennå ikke hvilke felter en
/// fremtidig domenemapping trenger, så ingenting tolkes ut av JSON-en her på forhånd.
/// </para>
/// <para>
/// (c) <see cref="Kildetype"/> er en fri streng, samme mønster som <see cref="RettskildeEntitet.Kildetype"/>
/// (ingen CHECK-constraint) — flere kildetyper (Altinn skjemakatalog, Norge.no, FDK/data.norge.no m.fl.)
/// kan legges til senere UTEN skjemaendring. Navngivningen er bevisst nøytral med hensyn til retning:
/// verken et navn som "EksternKildeType" (som ville antatt vi alltid bare LESER) eller noe som forbereder
/// publisering tilbake til kilderegistrene — denne runden bygger verken den ene eller den andre retningen,
/// kun selve høstingen.
/// </para>
/// </summary>
public sealed class EksternKildeEntitet
{
    public Guid Id { get; set; }

    /// <summary>F.eks. "oppgaveregister_skjema". Fri streng — se klassekommentaren punkt (c).</summary>
    public required string Kildetype { get; set; }

    /// <summary>
    /// Kildens egen stabile identifikator (Oppgaveregisterets <c>guid</c>-felt, f.eks. "2BD") —
    /// SAMMEN med <see cref="Kildetype"/> den idempotente nøkkelen re-høsting matcher på (unik indeks).
    /// </summary>
    public required string EksternId { get; set; }

    /// <summary>Hele kildeobjektet, verbatim, som mottatt — se klassekommentaren punkt (b). Postgres <c>jsonb</c>, <c>text</c> på SQLite.</summary>
    public required string RaaJson { get; set; }

    /// <summary>
    /// SHA-256 over <see cref="RaaJson"/> (<see cref="RegelIde.Kildekonvertering.LovdataIdentifikatorer.BeregnTekstHash"/>)
    /// — samme endringsdeteksjonsmønster som <see cref="RettskildeEntitet.InnholdsHash"/>. Uendret hash
    /// ved re-høsting ⇒ raden røres ikke i det hele tatt (heller ikke <see cref="HentetTidspunkt"/>).
    /// </summary>
    public required string InnholdsHash { get; set; }

    /// <summary>Tidspunktet raden sist faktisk ble opprettet/endret av en høsting — IKKE tidspunktet for siste kjøring hvis den kjøringen ikke endret noe.</summary>
    public DateTimeOffset HentetTidspunkt { get; set; }
}

/// <summary>
/// [Ny, issue #249, 2026-09-10] Synlig, VARIG register over feil vi finner i selve KILDEN (typisk
/// Lovdata) — ikke vår parsing, ikke vår import, men feil i kildens egen publiserte tekst. Johann:
/// «vi må ha tilgjengelige lister på feil vi finner i lovdata. dersom det er feil i referanser i
/// kilden så må vi vite om det.»
/// <para>
/// <b>Alternativ B, besluttet med Johann 2026-09-10</b> (issue #249, kommentar): en egen tabell, IKKE
/// en ren visning av <c>GET /api/administrasjon/hjemmel-validering</c> sitt spørreresultat. Begrunnelse
/// for hvorfor Alternativ A (ren visning) ble forkastet: ingen historikk (er dette et NYTT eller et
/// KJENT funn?), og hvert NYE funn-mønster (issue #249 nevner selv #147/#153 som beslektede, ikke
/// bygde eksempler) måtte bygge sin egen spørring/side fra bunnen — se akseptansekriterium 3.
/// </para>
/// <para>
/// <b>Generisk, ikke hardkodet mot hjemmel-validering</b> (akseptansekriterium 3): <see cref="Type"/>
/// og <see cref="FunnetAvMekanisme"/> er FRI TEKST, bevisst UTEN <c>CHECK</c>-lukket vokabular (til
/// forskjell fra <see cref="Status"/> under, og til forskjell fra f.eks.
/// <see cref="NavnekandidatEntitet.Kategori"/>) — et FREMTIDIG sveip/en fremtidig validering (som de
/// #249 selv nevner: #147 sin manglende paragraf-henvisning-persistering, #153 sin
/// <c>KAPITTEL_6-1-1</c>-mangel) skal kunne skrive en HELT NY <see cref="Type"/>/
/// <see cref="FunnetAvMekanisme"/>-verdi via <see cref="KildefeilTjeneste.OpprettEllerFinnAsync"/> UTEN
/// en migrasjon for å utvide et lukket sett. Verdiene <see cref="HjemmelValideringTjeneste"/> faktisk
/// produserer i denne runden er dokumentert på <see cref="KildefeilTjeneste"/>, ikke håndhevet av skjemaet.
/// </para>
/// <para>
/// <b>Status — DENNE sakens fire tilstander</b> (issue #249, ikke navnekandidat-/virksomhetkandidat-
/// mønsterets Venter/Godkjent/Avvist — de beskriver en GODKJENNINGSKØ, denne tabellen beskriver en
/// OPPFØLGINGSTILSTAND for en KILDEFEIL som uansett forblir en feil om den godkjennes eller ei):
/// <list type="bullet">
/// <item><c>Ny</c> — standardverdien ved opprettelse. Ingen har vurdert funnet ennå.</item>
/// <item><c>Kjent</c> — vurdert og akseptert som en varig, ikke-hastende kildefeil (typisk: for liten
/// til å følge opp, eller Lovdata forventes aldri å rette den).</item>
/// <item><c>Rettet-hos-oss</c> — vi har kompensert på vår side (f.eks. en lokal korreksjon som
/// <see cref="HjemmelValideringTjeneste.RettSetningstegnAsync"/>), selv om KILDEN fortsatt har feilen.</item>
/// <item><c>Venter-på-Lovdata</c> — meldt til Lovdata (utenfor denne appen — se #249 "Ikke i denne
/// saken": selve rapporteringsveien er IKKE bygget her), venter på at KILDEN rettes.</item>
/// </list>
/// [ENDRET, #429 PR 4, Johanns avgjørelse 2026-11-04 (4)] En femte tilstand, <c>Avvist</c>: et menneske har vurdert raden og funnet at den
/// IKKE er en kildefeil (maskinregelen for utgåtte aktører leste to delvise opphevinger som hele, 77f58173 og 43d70df4). Til forskjell fra de
/// fire over sier den at påstanden var feil, ikke hvordan feilen følges opp. Mekanismen som fant den, oppretter den ikke på nytt, og
/// maskinregelen for utgåtte aktører behandler kilden som ikke opphevet. Settes med <c>POST /api/kildefeil/{id}/avvis</c>.
/// Ingen egen endepunkt for å ENDRE status er bygget i denne runden (issue #249s akseptansekriterier
/// krever kun at feltet finnes og at lista kan FILTRERES på det) — feltet er likevel med fra start,
/// ikke lagt til som en senere migrasjon, nettopp fordi hele poenget med tabellen (i motsetning til
/// Alternativ A) er å skille et NYTT funn fra et allerede TRIAGERT ett.
/// </para>
/// <para>
/// <b>Idempotent, samme "opprett-eller-finn"-mønster som <see cref="VirksomhetKandidatTjeneste"/> og
/// <see cref="NavnekandidatOppdagelseTjeneste"/></b>: gjentatt kjøring av samme sveip/validering skal
/// IKKE duplisere raden for samme (<see cref="RettskildeId"/>, <see cref="RettskildeEid"/>,
/// <see cref="Type"/>, <see cref="FunnetAvMekanisme"/>) — se den unike indeksen i
/// <see cref="RegelIdeDbContext"/> og <see cref="KildefeilTjeneste.OpprettEllerFinnAsync"/>.
/// </para>
/// </summary>
public sealed class KildefeilEntitet
{
    public Guid Id { get; set; }

    /// <summary>Rettskilden feilen ble funnet i (f.eks. forskriften hjemmelen står i for
    /// hjemmel-valideringens <c>NodeFinnesIkke</c>-utfall).</summary>
    public required Guid RettskildeId { get; set; }

    /// <summary>Den presise node-/paragraf-referansen (eId) som mangler/er feil, når funnet PEKER på én
    /// bestemt bestemmelse (f.eks. hjemmel-eId-en som ikke treffer noen node). <c>null</c> når feilen
    /// er på DOKUMENT-nivå og ingen enkelt eId er meningsfull (ingen gjettet fallback).</summary>
    public string? RettskildeEid { get; set; }

    /// <summary>Fri tekst — hvilken KATEGORI kildefeil dette er, f.eks. <c>"hjemmel_node_mangler"</c>
    /// (se klassekommentaren for hvorfor dette IKKE er et <c>CHECK</c>-lukket sett).</summary>
    public required string Type { get; set; }

    /// <summary>Menneskelesbar beskrivelse av DETTE konkrete funnet, til triage uten flere oppslag —
    /// samme «les raden uten å måtte slå opp mer»-hensyn som <see cref="HjemmelValideringTjeneste.Rad.RettskildeTittel"/>.</summary>
    public required string Beskrivelse { get; set; }

    /// <summary>Fri tekst — hvilket sveip/hvilken validering som fant feilen, f.eks.
    /// <c>"hjemmel-validering"</c> (issue #233s endepunkt). Se klassekommentaren for hvorfor dette IKKE
    /// er et lukket sett.</summary>
    public required string FunnetAvMekanisme { get; set; }

    public string Status { get; set; } = "Ny"; // 'Ny' | 'Kjent' | 'Rettet-hos-oss' | 'Venter-på-Lovdata' | 'Avvist'
    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }

    /// <summary>[Ny, #429 PR 4, Johanns avgjørelse 2026-11-04 (4)] Hvem som satte statusen sist, når og hvorfor. Settes av
    /// <see cref="KildefeilTjeneste.AvvisAsync"/> (status <c>Avvist</c>: «dette er ikke en kildefeil»). NULL = ingen har endret statusen siden
    /// raden ble opprettet av mekanismen (CLAUDE.md §9: maskin eller menneske skal synes). CHECK <c>ck_kildefeil_avvist</c> krever alle tre
    /// når status er <c>Avvist</c>.</summary>
    public string? StatusEndretAv { get; set; }
    public DateTimeOffset? StatusEndretTidspunkt { get; set; }
    public string? Statusbegrunnelse { get; set; }
}

/// <summary>
/// [Ny, issue #385 «aktøridentitet», Johann 2026-10-16] Utsagnet «aktøren er et organ / rettssubjekt / en organisatorisk enhet / en ordning»,
/// med grunnlag og status som strukturkantene etter #367. Aktørens identitet kommer fra rettskildene; registeret (orgnr, registernavn)
/// er attributter. <see cref="Virksomhet.Aktortype"/> er den GODKJENTE verdien og settes bare når et slikt utsagn godkjennes (eller av den
/// entydige KOMM/FYLK-regelen fra #310, eller direkte av et menneske på aktørsiden). Et forslag endrer ingenting på aktøren.
/// <para>
/// Hvorfor egen tabell og ikke felt på <see cref="Virksomhet"/>: et forslag må kunne stå ved siden av en godkjent verdi, avvises uten å
/// slettes og ha sitt eget grunnlag. Det er et modellutsagn, ikke et attributt.
/// </para>
/// </summary>
public sealed class AktortypeUtsagnEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }
    /// <summary>rettssubjekt | organ | organisatorisk_enhet | ordning (CHECK <c>ck_virksomheter_aktortype</c>).</summary>
    public required string Aktortype { get; set; }
    /// <summary>Bare ved aktørtype <c>ordning</c>.</summary>
    public string? Ordningstype { get; set; }

    public Guid? HjemmelRettskildeId { get; set; }
    public string? HjemmelEid { get; set; }
    public string? KildeUtenforKorpusTekst { get; set; }
    public string? KildeUtenforKorpusType { get; set; }
    public string? KildeUtenforKorpusDokumentasjon { get; set; }
    public List<string>? KildeUtenforKorpusLenker { get; set; }

    /// <summary><see cref="Strukturkanter.Kunnskapsstatuser"/> (uten avledet/foreldet). NULL = ikke vurdert (maskinelle forslag).</summary>
    public string? Kunnskapsstatus { get; set; }
    public string? Begrunnelse { get; set; }
    public List<string>? Tolkningsargumenter { get; set; }

    /// <summary>Godkjenning: <see cref="Strukturkanter.Statuser"/>.</summary>
    public string Status { get; set; } = Strukturkanter.ManueltForeslatt;
    /// <summary><c>veiviser</c> | <c>aktorside</c> | <c>strukturforslag:ki:&lt;modell&gt;</c> …</summary>
    public string OppdagelsesKilde { get; set; } = "manuell";
    public string? AvvisningBegrunnelse { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
    public string? SistEndretAv { get; set; }
    public DateTimeOffset? SistEndretTidspunkt { get; set; }
}

/// <summary>
/// [Ny, prosjekteierens avgjørelse 2026-12-08] En aktør koblet til en enhet i et eksternt register som ekstern dokumentasjon, i dag bare
/// Forvaltningsdatabasen (Sikt). Raden sier «denne aktøren er enhet <see cref="EksternId"/> i registeret», med regelen som koblet dem, navnet
/// der og Sikts sitering. Den er aldri hjemmel (CLAUDE.md §24), og den endrer ikke aktørens navn, orgnr eller nivå. Se docs/37 §9.
/// <para>
/// Hvorfor egen tabell og ikke et felt på <see cref="Virksomhet"/>: én aktør kan være flere enheter (etaten og hovedkontoret), koblingen er et
/// maskinelt forslag med egen godkjenning, og den må kunne avvises uten at aktøren endres. <c>(kilde, ekstern_id)</c> er unik: én enhet kobles
/// til høyst én aktør.
/// </para>
/// </summary>
public sealed class VirksomhetEksternReferanseEntitet
{
    public Guid Id { get; set; }
    public required Guid VirksomhetId { get; set; }

    /// <summary><c>forvaltningsdatabasen</c> (CHECK <c>ck_virksomhet_eksterne_referanser_kilde</c>).</summary>
    public required string Kilde { get; set; }

    /// <summary>Enhetens id i registeret (Forvaltningsdatabasens <c>idnum</c>).</summary>
    public required string EksternId { get; set; }

    /// <summary>Navnet i registeret da koblingen ble laget. Bare til visning; aktørens navn endres ikke.</summary>
    public required string EksterntNavn { get; set; }

    public required string Lenke { get; set; }

    /// <summary>Hvordan koblingen ble funnet: <c>orgnr</c>, <c>navn</c> (eksakt navn, ingen orgnr hos oss) eller <c>ny</c> (aktøren ble opprettet
    /// fra registeret).</summary>
    public required string Koblingsregel { get; set; }

    /// <summary>Sikts faste sitering med hentedatoen, og hva enheten er der (grunnenhet, tilknytningsform, departement).</summary>
    public required string Sitering { get; set; }

    /// <summary><see cref="Strukturkanter.Statuser"/>.</summary>
    public string Godkjenning { get; set; } = Strukturkanter.MaskineltForeslatt;
    public string? OppdagelsesKilde { get; set; }

    public required string OpprettetAv { get; set; }
    public DateTimeOffset OpprettetTidspunkt { get; set; }
}

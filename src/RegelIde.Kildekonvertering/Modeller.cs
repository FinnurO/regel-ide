namespace RegelIde.Kildekonvertering;

/// <summary>
/// Node-typer per docs/08-byggesteg1-teknisk-design.md §2 (rettskilde_noder.node_type).
/// Enum-navnene (lowercased) matcher DB-verdiene direkte, se <see cref="NodeTypeExtensions.TilDbVerdi"/>.
/// </summary>
public enum NodeType
{
    Kapittel,
    Underinndeling,
    Paragraf,
    Ledd,
    Punkt,

    /// <summary>
    /// [Ny, avslutningsnode-runden, 2026-10-09, issue #361] Teksten som står ETTER en punktliste i et
    /// ledd eller punkt (AKN <c>&lt;wrapUp&gt;</c>, jf. <c>listIntroduction</c>/<c>item</c>/<c>wrapUp</c>).
    /// Før denne runden ble den limt inn i leddets egen tekst, slik at leddteksten ikke lenger var
    /// ordrett lovtekst og avslutningen ble vist FØR lista. Johanns beslutning 2026-10-09: egen node,
    /// eId <c>{ledd-eId}/avslutning</c> (<c>-2</c>, <c>-3</c> … ved flere lister), sortert etter punktene,
    /// ingen plassholder i leddteksten. Se <see cref="LovdataIdentifikatorer.AvslutningEid"/>.
    /// </summary>
    Avslutning,

    /// <summary>
    /// [Ny, issue #508, prosjekteierens avgjørelse 2026-11-25 og 2026-11-27] Et nestet <c>&lt;article class="legalP"&gt;</c> direkte i et
    /// nummerert ledd (<c>numberedLegalP</c>): forordningens «annet ledd» i art. 8 nr. 1 (13-årsgrensen), ferieloven § 5 «nr. 4 annet
    /// ledd». eId <c>{ledd-eId}/underledd-N</c> med N fra 2: første underledd er leddets egen tekst, så ingen eksisterende eId endres.
    /// Før #508 ble teksten limt inn i leddet (uten liste foran) eller ble en avslutning (etter en liste, #361). AKN <c>&lt;subparagraph&gt;</c>.
    /// Se docs/35 §3.3 og docs/08 §1.2.
    /// </summary>
    Underledd,
}

/// <summary>[Ny, issue #508] Lovlige verdier for <see cref="RettskildeNode.NummerKilde"/> (speilet i CHECK-en på rettskilde_noder).</summary>
public static class Nummerkilder
{
    public const string Bokstav = "bokstav";
    public const string Tall = "tall";
    public const string Romertall = "romertall";
    public const string Trykt = "trykt";
    public const string Strek = "strek";
    public const string Lopenummer = "lopenummer";
    public static readonly string[] Alle = [Bokstav, Tall, Romertall, Trykt, Strek, Lopenummer];

    /// <summary>Står nummeret trykt i kilden?</summary>
    public static bool ErTrykt(string? kilde) => kilde is Bokstav or Tall or Romertall or Trykt;
}

public static class NodeTypeExtensions
{
    public static string TilDbVerdi(this NodeType type) => type.ToString().ToLowerInvariant();
}

public enum Kildetype
{
    Lov,
    Forskrift,
    /// <summary>[Ny, barnehagedemoen PR 6] Et kommunalt reglement (for eksempel et delegeringsreglement etter kommuneloven § 5-3), ikke
    /// kunngjort i Lovdata. Brukes bare av <see cref="KommunaltReglementParser"/>; Lovdata-parseren gir aldri denne verdien.</summary>
    Reglement,
}

/// <summary>En fotnote knyttet til en paragraf, modellert som AKN &lt;authorialNote&gt; (§3.2 i teknisk design), atskilt fra hovedteksten.</summary>
public sealed record Fotnote(string Etikett, string Tekst);

/// <summary>
/// Én tekstflate innenfor et ledd/punkt: enten ren tekst, eller en intern/ekstern kryssreferanse
/// (fra &lt;a href="lov/…"&gt; i løpeteksten). Brukes til å bygge både ren søketekst (§ i tekst_hash)
/// og AKN-serialiseringens &lt;ref&gt;-elementer (§1.3) fra samme kilde, uten å hente ut teksten to ganger.
/// </summary>
public sealed record TekstSegment(string Tekst, string? ReferanseTilEid, bool ErInternReferanse);

/// <summary>
/// Rå kryssreferanse funnet i løpeteksten til en ledd/punkt-node (§3.1 steg 6).
/// <see cref="TilEid"/> er en best-effort-konstruksjon (§1.2s deterministiske utvidelse) —
/// hvorvidt målet allerede finnes i biblioteket eller må opprettes som referanse-stub er en
/// beslutning som krever databasetilgang, og er derfor bevisst utenfor denne rene pipelinens scope
/// (se docs/06-veikart.md byggesteg 1 og 08-byggesteg1-teknisk-design.md §3.1 steg 6).
/// </summary>
public sealed record RettskildeReferanse(
    string FraNodeEid,
    string TilEid,
    bool ErInternReferanse,
    Kildetype? TilKildetype,
    string? TilDatokode,
    int? TekstStart = null,
    int? TekstLengde = null
);

public sealed record RettskildeNode
{
    public required string Eid { get; init; }
    public string Kildesystem { get; init; } = "lovdata";
    public required string KildeId { get; init; }
    public string? ParentEid { get; init; }
    public required NodeType NodeType { get; init; }
    public string? Nummer { get; init; }

    /// <summary>
    /// [Ny, issue #508] Hvor <see cref="Nummer"/> kommer fra, for ledd, punkt og underledd (null ellers). En av
    /// <see cref="Nummerkilder"/>: <c>bokstav</c>, <c>tall</c>, <c>romertall</c> og <c>trykt</c> er en trykt etikett fra kilden
    /// (<c>&lt;li data-name&gt;</c>, <c>data-numerator</c>); <c>strek</c> og <c>lopenummer</c> betyr at <see cref="Nummer"/> er
    /// løpenummeret og ikke står trykt. Visningen skal aldri vise et løpenummer som «bokstav» eller «nr.» (juristrunden J4).
    /// </summary>
    public string? NummerKilde { get; init; }

    /// <summary>
    /// [Ny, issue #508, prosjekteierens avgjørelse 2026-11-27: alternativ B] Løpenummeret i forelderen. AKN <c>&lt;num&gt;</c> for ledd og
    /// punkt skrives fortsatt med det, slik at en kilde der bare <see cref="Nummer"/> endres, ikke får ny AKN og dermed ikke ny versjon
    /// (738 kilder får ny versjon i stedet for 3 275, docs/35 §8). Den trykte formen lages ved eksport, av <see cref="Nummer"/>.
    /// </summary>
    public string? Lopenummer { get; init; }
    public string? Overskrift { get; init; }

    /// <summary>Kun for ledd/punkt-noder (bladtekst) — ren tekst, tagger fjernet. Se §2 i teknisk design.</summary>
    public string? Tekst { get; init; }

    /// <summary>SHA-256 av normalisert tekst, §3.4. Null for noder uten Tekst.</summary>
    public string? TekstHash { get; init; }

    public required int SorteringsRekkefolge { get; init; }

    /// <summary>(Opphevet)-paragraf, §3.2 — noden produseres alltid, aldri hoppet over.</summary>
    public bool Opphevet { get; init; }
    public DateOnly? OpphevetDato { get; init; }

    /// <summary>Kun relevant for paragraf-noder — fotnoter tilhørende denne paragrafen.</summary>
    public IReadOnlyList<Fotnote> Fotnoter { get; init; } = [];

    /// <summary>
    /// Tekstsegmentene som Tekst/TekstHash er avledet fra. Bevares for AKN-serialisering
    /// slik at interne kryssreferanser kan gjenskapes som &lt;ref&gt; (§1.3) uten å re-parse HTML.
    /// Null for noder uten løpetekst (kapittel/underinndeling/opphevet paragraf).
    /// </summary>
    public IReadOnlyList<TekstSegment>? Segmenter { get; init; }
}

public sealed record RettskildeMetadata
{
    public required Kildetype Kildetype { get; init; }
    public string Doctype { get; init; } = "act";
    public required string Tittel { get; init; }
    public string? Kortnavn { get; init; }

    /// <summary>Verifisert, ekstern ELI-URI på lovnivå — kanonisk rot for eId, §1.2 (låst).</summary>
    public required string Eli { get; init; }

    public required string Datokode { get; init; }
    public DateOnly? Ikrafttredelse { get; init; }

    /// <summary>
    /// [Ny, 2026-09-02] Rå, UTRUNKERT verdi av header-feltet <c>&lt;dt class="dateInForce"&gt;</c>,
    /// ved siden av (ikke i stedet for) <see cref="Ikrafttredelse"/>. <see cref="Ikrafttredelse"/>
    /// beholder kun FØRSTE dato-treff (LovdataHtmlParser.FørsteDato) — kompound-verdier som
    /// "01.06.2026, Kongen bestemmer" eller "01.07.2026, 15.09.2026" trunkeres der stille til én dato.
    /// Dette feltet bevarer HELE den opprinnelige strengen uendret, slik at den tapte informasjonen
    /// (betingelse/andre datoer) ikke går tapt for godt.
    /// </summary>
    public string? IkrafttredelseRaa { get; init; }

    public DateOnly? KonsolidertDato { get; init; }

    /// <summary>[Ny, 2026-09-02] Rå, UTRUNKERT verdi av header-feltet <c>&lt;dt class="lastChangeInForce"&gt;</c> —
    /// samme begrunnelse som <see cref="IkrafttredelseRaa"/>, bare for <see cref="KonsolidertDato"/>.</summary>
    public string? KonsolidertDatoRaa { get; init; }

    /// <summary>
    /// [Ny, 2026-09-02] Header-feltet <c>&lt;dt class="lastChangedBy"&gt;Sist endret ved&lt;/dt&gt;</c> —
    /// hvilken lov/forskrift (og dato) som SIST endret DETTE dokumentet. Ikke fanget før nå. Rå tekst
    /// (typisk en lenkes synlige tekst, f.eks. "lov/2024-06-21-46") — ingen strukturert kobling til en
    /// annen rettskilde forsøkt her, i motsetning til <see cref="RettskildeEndring"/> (som ER
    /// strukturert, men dekker den MOTSATTE relasjonen — hva DETTE dokumentet endrer, ikke hva som sist
    /// endret det).
    /// </summary>
    public string? SistEndretVed { get; init; }

    public string Utgiver { get; init; } = "Lovdata";

    /// <summary>
    /// [ENDRET, fler-verdi-departement, 2026-09-04] Lovdatas "ministry"-metadatafelt kan ha FLERE
    /// verdier (delt departementsansvar) — se <see cref="LovdataHtmlParser.HentSammensattTekstListe"/>.
    /// Alltid minst ett element (feltet er påkrevd i header, § HentFelt/ParseMetadata) — aldri en
    /// kommaseparert streng lenger (den formen var kun et mellomsteg, issue #152/#127).
    /// </summary>
    public required IReadOnlyList<string> AnsvarligDepartement { get; init; }

    /// <summary>FRBRauthor-href: 'stortinget' for Lov, avledet fra departement for Forskrift (Vedlegg A.1).</summary>
    public required string FrbrAuthorHref { get; init; }
    public required string FrbrAuthorShowAs { get; init; }

    public string Status { get; init; } = "Gjeldende";

    // ---------- [Ny, 2026-09-03, issue #127] De resterende 10 av 15 bekreftede Lovdata header-
    // metadatafelt (<dt class="…">) som til nå ALDRI ble fanget — kun 4 av de gjenstående feltene
    // (IkrafttredelseRaa/KonsolidertDatoRaa/SistEndretVed/Endringer) ble bygget i forrige runde, i strid
    // med Johanns eksplisitte, gjentatte instruks om å lagre/vise ALLE metadata Lovdata oppgir. Alle
    // nullable: fravær er forventet for enhver kildetype/dokument uten det aktuelle feltet i kilde-HTML-
    // en («ingen gjettet fallback», §3.3) — se LovdataHtmlParser.ParseMetadata for hvordan de leses.

    /// <summary>Header-feltet <c>&lt;dt class="dateOfPublication"&gt;Kunngjort&lt;/dt&gt;</c> — rå tekst (typisk "åååå-MM-dd TT:mm").</summary>
    public string? Kunngjort { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="legalArea"&gt;Rettsområde&lt;/dt&gt;</c> — kan ha flere verdier (§ HentSammensattTekst).</summary>
    public string? Rettsomrade { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="eeaReferences"&gt;EU/EØS-henvisning&lt;/dt&gt;</c> — rik, flerlinjes tekst (§ HentSammensattTekst).</summary>
    public string? EuEosHenvisning { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="dokid"&gt;DokumentID&lt;/dt&gt;</c> — Lovdatas interne dokument-id (f.eks. "NL/lov/2013-06-21-63"), distinkt fra <see cref="Datokode"/>/<see cref="Eli"/>.</summary>
    public string? DokumentId { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="refid"&gt;RefID&lt;/dt&gt;</c>.</summary>
    public string? RefId { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="appliesTo"&gt;Gjelder for&lt;/dt&gt;</c> (typisk "Norge").</summary>
    public string? GjelderFor { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="subunit"&gt;Etat&lt;/dt&gt;</c> — kan ha flere verdier, samme struktur som <see cref="AnsvarligDepartement"/> (§ HentSammensattTekst).</summary>
    public string? Etat { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="publishedIn"&gt;Publisert i&lt;/dt&gt;</c> (typisk "I 2012 hefte 4").</summary>
    public string? PublisertI { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="miscInformation"&gt;Annet om dokumentet&lt;/dt&gt;</c> — rik, flerlinjes fritekst (§ HentSammensattTekst).</summary>
    public string? AnnetOmDokumentet { get; init; }

    /// <summary>Header-feltet <c>&lt;dt class="lastupdated"&gt;Siste rettelse&lt;/dt&gt;</c>.</summary>
    public string? SisteRettelse { get; init; }

    /// <summary>
    /// [Ny, issue #395, 2026-10-23] Kildeformen, avledet av <see cref="DokumentId"/>-prefikset (<see cref="AvledKildeform"/>):
    /// <c>kunngjort</c> for Lovtidend avd. I (<c>LTI/forskrift/2004-10-01-1304</c>), <c>konsolidert</c> for Lovdatas gjeldende-uttrekk
    /// (<c>NL/</c>, <c>SF/</c>, <c>DEL/</c>, <c>INS/</c>, <c>STV/</c>). NULL når prefikset mangler eller er ukjent — ingen gjettet verdi.
    /// </summary>
    public string? Kildeform { get; init; }

    /// <summary>[Ny, issue #395] Prefiksene er målt 2026-10-23: lokal base (NL 760, SF 3 395, DEL 1 424, INS 185, STV 84) og
    /// Lovtidend-arkivet 2001–2025 (bare LTI). Et nytt prefiks gir NULL til det er målt, ikke en antatt form.</summary>
    public static string? AvledKildeform(string? dokumentId)
    {
        if (string.IsNullOrWhiteSpace(dokumentId)) return null;
        var prefiks = dokumentId.Split('/')[0].Trim().ToUpperInvariant();
        return prefiks switch
        {
            "LTI" => "kunngjort",
            "NL" or "SF" or "DEL" or "INS" or "STV" => "konsolidert",
            _ => null,
        };
    }
}

/// <summary>
/// Én rad i header-metadatafeltet <c>&lt;dt class="basedOn"&gt;Hjemmel&lt;/dt&gt;</c> (bekreftet ekte,
/// data/kilder/raw-lovdata/alkoholforskriften-FOR-2005-06-08-538.html) — hvilken paragraf i hvilken
/// lov dokumentet (typisk en forskrift) er hjemlet i. DOKUMENTNIVÅ-metadata, bevisst atskilt fra
/// <see cref="RettskildeReferanse"/> (som er per-NODE løpetekst-kryssreferanser, §3.1 steg 6, en helt
/// annen kilde/mekanisme — se LovdataHtmlParser sin ParseMetadata-kommentar for full begrunnelse).
/// <para>
/// <see cref="Eid"/> er i NØYAKTIG samme paragraf-eId-format som <see cref="RettskildeNode.Eid"/> og
/// <see cref="RettskildeReferanse.TilEid"/> (<c>"{lov-eli}/§X-Y"</c>, se
/// <see cref="LovdataIdentifikatorer.ParagrafEid"/>) — bevisst gjenbrukt format, ikke oppfunnet på
/// nytt, slik at klientens allerede etablerte eId→lenke-oppslag (eidLenker.ts/rettskildeLenke)
/// fungerer uendret for hjemmel-referanser også.
/// </para>
/// <para>
/// UNNTAK (bekreftet ekte, full korpusgjennomgang 2026-09-02: 1711 av 5882 dokumenter, dominerende
/// blant delegeringsforskrifter): en Hjemmel-lenke kan mangle paragrafnummer helt — hjemmel til en
/// HEL lov/forskrift, ikke én bestemt paragraf (f.eks. href <c>"forskrift/1969-06-13-3"</c>). <see
/// cref="Eid"/> er da i stedet BARE dokument-ELI-en, samme form som <see cref="RettskildeEndring.Eid"/>
/// alltid har — <see cref="LovdataHtmlParser.HentHjemler"/> gjør ingen antagelse om at Eid alltid har
/// et paragraf-suffiks, og <c>RettskildeImportTjeneste.FinnEllerOpprettReferanseStubAsync</c> (via
/// <c>DokumentEliFra</c>) håndterer begge formene allerede uendret.
/// </para>
/// </summary>
public sealed record RettskildeHjemmel(string Eid, int Sorteringsrekkefolge, string? Presisering = null);

/// <summary>
/// Én rad i header-metadatafeltet <c>&lt;dt class="changesToDocuments"&gt;Endrer&lt;/dt&gt;</c> —
/// hvilke(t) andre dokument(er) DENNE rettskilden ENDRER (2026-09-02). Strukturelt identisk med
/// <see cref="RettskildeHjemmel"/> (samme href-tolkning, samme referanse-stub-mekanisme ved import),
/// men en semantisk MOTSATT relasjon («hjemlet i» vs. «endrer») — derfor en egen type/tabell, ikke
/// gjenbruk av <see cref="RettskildeHjemmel"/> selv.
/// <para>
/// <see cref="Eid"/> her er, TIL FORSKJELL FRA <see cref="RettskildeHjemmel.Eid"/>, ALLTID en
/// dokument-ELI (aldri en paragraf-eId): «Endrer»-feltet er bekreftet ekte i 5 av 8 fixturer
/// (alkoholforskriften/alkoholloven/personopplysningsloven/serveringsloven/tannhelsetjenesteloven,
/// gjennomgang 2026-09-02), og ALLE bekreftede forekomster peker på et HELT dokument
/// ("lov/1927-04-05", "forskrift/1997-12-11-1292"), aldri én bestemt paragraf i det — motsatt av
/// Hjemmel-feltets ene bekreftede forekomst, som alltid HAR et paragrafnummer. Se
/// LovdataHtmlParser.HentEndringer for hvorfor en (ubekreftet) Endrer-lenke MED paragrafnummer kaster
/// i stedet for å gjette betydningen («ingen gjettet fallback», §3.3).
/// </para>
/// </summary>
public sealed record RettskildeEndring(string Eid, int Sorteringsrekkefolge);

public sealed record KonverteringResultat
{
    public required RettskildeMetadata Metadata { get; init; }
    public required IReadOnlyList<RettskildeNode> Noder { get; init; }
    public required IReadOnlyList<RettskildeReferanse> Referanser { get; init; }
    public required IReadOnlyList<RettskildeHjemmel> Hjemler { get; init; }

    /// <summary>[Ny, 2026-09-02] Se <see cref="RettskildeEndring"/> — dokumenter DENNE rettskilden endrer.</summary>
    public required IReadOnlyList<RettskildeEndring> Endringer { get; init; }

    /// <summary>[Ny, issue #508] Steder parseren har avgjort etter en regel, men som et menneske bør se (overskriftsunntaket i underledd,
    /// punktlister i løpende tekst). Lagres ikke; samlekjøringen lister dem.</summary>
    public IReadOnlyList<Gjennomgangspunkt> Gjennomgang { get; init; } = [];

    public required string AknXml { get; init; }
    public required DateOnly ImportDato { get; init; }

    /// <summary>
    /// [Ny, 2026-09-02, del B av lovdata-raa-metadata-runden] Den rå, UTF-8-dekodede kilde-HTML-en
    /// <see cref="LovdataKonverterer.Konverter"/> selv mottok (samme streng som
    /// <c>kildeHtmlUtf8</c>-parameteren), bevart uendret gjennom hele pipelinen. FØR denne runden ble
    /// den rå HTML-en kastet umiddelbart etter parsing — ingen bit-identisk original ble noensinne
    /// lagret for en Lovdata-importert rettskilde (til forskjell fra kommunal-nettside-sporet, se
    /// RettskildeEntitet.Innhold). Konsumeres av RettskildeImportTjeneste til å populere
    /// Url/Innhold/InnholdsHash/Hentet — se den klassens kommentarer for hvorfor disse ALLEREDE
    /// eksisterende, men til nå Lovdata-bevisst-NULL-holdte feltene nå også fylles ut her.
    /// </summary>
    public required string RaaHtml { get; init; }
}

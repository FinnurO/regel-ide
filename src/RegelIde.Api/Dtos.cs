using RegelIde.Data;

namespace RegelIde.Api;

/// <summary>
/// Lett sammendrag for listeendepunktet. <see cref="Id"/> er databaseradens Guid — det låste
/// skjemaet (§2 i teknisk design) har ingen egen "datokode"-kolonne, kun (nullable) ELI, så Guid-en
/// er den naturlige, alltid-URL-sikre nøkkelen for enkeltoppslag.
/// </summary>
/// <summary>
/// <see cref="AnsvarligDepartement"/> lagt til (2026-08-30, navnekandidat-fiks 2) — NULL for alt som
/// ikke er Lovdata-importert Lov/Forskrift, se <see cref="RettskildeEntitet.AnsvarligDepartement"/>.
/// Med her (ikke bare på <see cref="RettskildeDetalj"/>) fordi Navnekandidater-listen slår opp
/// departement via akkurat DENNE DTO-en (samme "allerede hentet rettskilde-lookup"-mønster som
/// <c>visRettskilde</c> i NavnekandidaterListe.tsx allerede bruker for kortnavn/tittel).
/// </summary>
/// <summary>
/// <see cref="ErIrrelevant"/> lagt til (2026-08-30, irrelevant-markering) — kompakt badge-verdi for
/// listetabellen (RettskilderListe.tsx). <see cref="IrrelevantKommentar"/> lagt til (2026-09-02,
/// «utenfor korpuset»-fane, issue #114) — opprinnelig kun på <see cref="RettskildeDetalj"/> ("selve
/// kommentaren vises kun på detaljsiden"), men Johanns "hvis da merknad"-krav for den nye fanen
/// trenger den i listevisningen også, så feltet er flyttet hit uten noe annet endres.
/// </summary>
/// <summary>
/// <see cref="IkrafttredelseRaa"/> lagt til (2026-09-02, listevisning-fiks) — samme rå,
/// utrunkerte streng som <see cref="RettskildeEntitet.IkrafttredelseRaa"/>. Kun listetabellen
/// trenger den, til å avgjøre om kilden aldri har trådt i kraft (fravær av en gyldig
/// <c>åååå-MM-dd</c>-dato i strengen — se RettskilderListe.tsx). Populert KUN for Lovdata-importerte
/// Lov/Forskrift (se <see cref="RegelIde.Kildekonvertering.Kildetype"/>) — NULL for alle andre
/// kildetyper er forventet fravær av data, ikke "ikke i kraft".
/// </summary>
/// <summary>
/// [ENDRET, fler-verdi-departement, 2026-09-04] <see cref="AnsvarligDepartement"/> er nå en liste
/// (<c>string[]</c> i JSON) — Lovdata har ekte rettskilder med FLERE ansvarlige departementer (delt
/// ansvar), se <see cref="RegelIde.Data.RettskildeEntitet.AnsvarligDepartement"/>. Fortsatt NULL for
/// alt som ikke er Lovdata-importert Lov/Forskrift.
/// </summary>
public sealed record RettskildeSammendrag(
    Guid Id, Guid? VirksomhetId, string? Eli, string Tittel, string? Kortnavn, string Kildetype,
    IReadOnlyList<string>? AnsvarligDepartement, bool ErIrrelevant, string? IrrelevantKommentar, string? IkrafttredelseRaa,
    // [Ny, issue #395] Kildeformen (konsolidert | kunngjort | null) og disposisjonstypene (tom = uklassifisert) for filter og visning i
    // RettskilderListe.tsx. Null for Disposisjonstyper betyr at kalleren ikke hentet dem (batch-oppslagene), ikke «uklassifisert».
    string? Kildeform = null, IReadOnlyList<string>? Disposisjonstyper = null)
{
    public static RettskildeSammendrag FraEntitet(RettskildeEntitet r) =>
        new(r.Id, r.VirksomhetId, r.Eli, r.Tittel, r.Kortnavn, r.Kildetype, r.AnsvarligDepartement, r.ErIrrelevant,
            r.IrrelevantKommentar, r.IkrafttredelseRaa, r.Kildeform);

    /// <summary>[Ny, issue #395] Med disposisjonstypene fra <see cref="RegelIde.Data.DisposisjonstypeTjeneste.TyperPerRettskildeAsync"/>.</summary>
    public static RettskildeSammendrag FraEntitet(RettskildeEntitet r, IReadOnlyDictionary<Guid, List<string>> typer) =>
        FraEntitet(r) with { Disposisjonstyper = typer.TryGetValue(r.Id, out var t) ? t : [] };
}

/// <summary>[Ny, issue #256, 2026-09-10] Body for POST /api/rettskilder/oppslag — se endepunktkommentaren
/// for hvorfor dette er POST (body) og ikke GET (querystring).</summary>
public sealed record RettskildeIderRequest(IReadOnlyList<Guid> Ider);

/// <summary>Full rettskilde: metadata + kanonisk AKN-XML (§1 i teknisk design). ELI er ALLTID skrivebeskyttet
/// (§3.3, avklaringsrunde 2026-08-13) — vist her, men aldri en del av <see cref="OppdaterRettskildeMetadataRequest"/>.
/// De seks feltene fra <see cref="InterntDokNr"/> til <see cref="GyldigTil"/> fantes allerede på
/// <see cref="RettskildeEntitet"/> (håndbok-metadata, §3.3) men var før nå ikke UI-eksponert i det hele tatt.</summary>
/// <summary>
/// <paramref name="AnsvarligDepartement"/> er de rå strengene fra Lovdatas "ministry"-metadatafelt
/// (departement-virksomhet-lenke, 2026-08-30) — [ENDRET, fler-verdi-departement, 2026-09-04] nå en
/// LISTE (Lovdata kan oppgi flere ved delt ansvar), ikke lenger én enkelt streng.
/// <paramref name="AnsvarligDepartementLenker"/> er ETT EKSAKT (case-insensitivt) navnetreff mot
/// katalogen PER element i <paramref name="AnsvarligDepartement"/> (samme rekkefølge), løst server-side
/// ved lesing (se <see cref="RettskildeRepository.FinnVirksomhetIdForNavnAsync"/>) —
/// <see cref="AnsvarligDepartementLenkeDto.VirksomhetId"/> er null for et element som ikke matcher noen
/// <see cref="Virksomhet"/> eksakt («ingen gjettet fallback»); frontend viser da DET departementet som
/// ren tekst i stedet for en lenke, uavhengig av om andre departementer i samme liste matchet.
/// </summary>
/// <summary>
/// <paramref name="IkrafttredelseRaa"/>/<paramref name="KonsolidertDatoRaa"/>/<paramref name="SistEndretVed"/>
/// lagt til (rettskildedetalj-fikser, 2026-09-02, punkt 5) — se de likelydende XML-doc-kommentarene på
/// <see cref="RettskildeEntitet"/> for hva de er. Fantes på entiteten siden [Ny, 2026-09-02]-runden men var
/// ikke eksponert på denne DTO-en før nå.
/// </summary>
/// <summary>
/// <paramref name="Kunngjort"/> gjennom <paramref name="SisteRettelse"/> (2026-09-03, issue #127) — de
/// resterende 10 av 15 bekreftede Lovdata header-metadatafelt, se de likelydende feltene på
/// <see cref="RettskildeEntitet"/>/<see cref="RegelIde.Kildekonvertering.RettskildeMetadata"/> for hva
/// hver enkelt betyr. NULL for alt som ikke er Lovdata-importert Lov/Forskrift, samme mønster som
/// <see cref="AnsvarligDepartement"/>.
/// </summary>
public sealed record RettskildeDetalj(
    Guid Id, Guid? VirksomhetId, string Doctype, string Kildetype, string Tittel, string? Kortnavn, string? Eli,
    DateOnly? Ikrafttredelse, DateOnly? KonsolidertDato, string? Utgiver, IReadOnlyList<string>? AnsvarligDepartement, string Status,
    string? AknXml, string? InterntDokNr, string? Revisjonsnr, string? VedtattAv, DateOnly? Vedtaksdato,
    DateOnly? GyldigTil, string? Url, IReadOnlyList<AnsvarligDepartementLenkeDto> AnsvarligDepartementLenker, bool ErIrrelevant, string? IrrelevantKommentar,
    string? IkrafttredelseRaa, string? KonsolidertDatoRaa, string? SistEndretVed,
    string? Kunngjort, string? Rettsomrade, string? EuEosHenvisning, string? DokumentId, string? RefId,
    string? GjelderFor, string? Etat, string? PublisertI, string? AnnetOmDokumentet, string? SisteRettelse,
    bool HarKilde, FastsattAvDto? FastsattAv)
{
    public static RettskildeDetalj FraEntitet(
        RettskildeEntitet r,
        IReadOnlyList<AnsvarligDepartementLenkeDto>? ansvarligDepartementLenker = null,
        Guid? fastsattAvVirksomhetId = null) => new(
        r.Id, r.VirksomhetId, r.Doctype, r.Kildetype, r.Tittel, r.Kortnavn, r.Eli,
        r.Ikrafttredelse, r.KonsolidertDato, r.Utgiver, r.AnsvarligDepartement, r.Status, r.AknXml,
        r.InterntDokNr, r.Revisjonsnr, r.VedtattAv, r.Vedtaksdato, r.GyldigTil, r.Url, ansvarligDepartementLenker ?? [],
        r.ErIrrelevant, r.IrrelevantKommentar, r.IkrafttredelseRaa, r.KonsolidertDatoRaa, r.SistEndretVed,
        r.Kunngjort, r.Rettsomrade, r.EuEosHenvisning, r.DokumentId, r.RefId,
        r.GjelderFor, r.Etat, r.PublisertI, r.AnnetOmDokumentet, r.SisteRettelse,
        r.Innhold is not null,
        r.FastsattAv is null ? null : new FastsattAvDto(r.FastsattAv, r.FastsattAvOrgannavn, fastsattAvVirksomhetId));
}

/// <summary>
/// [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Organet som fastsatte forskriften.
///
/// <para>
/// <paramref name="Tekst"/> er frasen som den STÅR i kilden («styret ved Norges
/// teknisk-naturvitenskapelige universitet (NTNU)», «Mattilsynet», «kgl.res.») og er det som skal
/// VISES. <paramref name="Organnavn"/> er navnet som slås opp i katalogen — for «styret ved X» er det
/// X, siden styret er organet innad og institusjonen er den som finnes i katalogen. <c>null</c> for
/// kgl.res: Kongen i statsråd er et gruppebegrep, ikke en virksomhet.
/// </para>
///
/// <para>
/// <paramref name="VirksomhetId"/> løses ved LESING (samme mønster som
/// <see cref="AnsvarligDepartementLenkeDto"/>), og er <c>null</c> når navnet ikke gav ETT entydig
/// treff. Frontend viser da teksten uten lenke — den skal vises, ikke skjules: at en forskrift ble
/// fastsatt av et nedlagt departement er en sann opplysning.
/// </para>
///
/// <para>
/// Dette er IKKE <see cref="RettskildeDetalj.VirksomhetId"/>. Den betyr «virksomhetens eget, private
/// dokument»; denne sier bare hvem som fastsatte forskriften. Rettskilden forblir delt/nasjonal.
/// </para>
/// </summary>
public sealed record FastsattAvDto(string Tekst, string? Organnavn, Guid? VirksomhetId);

/// <summary>
/// [Ny, fler-verdi-departement, 2026-09-04] Ett departement fra <see cref="RettskildeDetalj.AnsvarligDepartement"/>
/// sammen med dets løste <see cref="Virksomhet"/>-id (eller null — «ingen gjettet fallback», se
/// <see cref="RettskildeDetalj"/> sin doc-kommentar). Erstatter den tidligere ENKELTSTÅENDE
/// <c>AnsvarligDepartementVirksomhetId</c> (som kun ga mening da feltet var én streng).
/// </summary>
public sealed record AnsvarligDepartementLenkeDto(string Departement, Guid? VirksomhetId);

/// <summary>Forespørsel for POST /api/rettskilder/lovdata.</summary>
public sealed record LovdataImportRequest(string Datokode);

/// <summary>
/// Forespørsel for PATCH /api/rettskilder/{id}/metadata — AK-3.3.6 (Kortnavn/Utgiver, opprinnelig
/// importbekreftelsen i Importer.tsx) UTVIDET 2026-08-13 (avklaringsrunde) med de håndbok-metadatafeltene
/// som allerede fantes på <see cref="RettskildeEntitet"/> men ikke var skrivbare noe sted:
/// InterntDokNr/Revisjonsnr/VedtattAv/Vedtaksdato/GyldigTil/KonsolidertDato. <see cref="RettskildeEntitet.Eli"/>
/// er BEVISST IKKE med her — permanent skrivebeskyttet, aldri brukerredigerbar eller gjettet.
/// </summary>
public sealed record OppdaterRettskildeMetadataRequest(
    string? Kortnavn, string? Utgiver, string? InterntDokNr, string? Revisjonsnr, string? VedtattAv,
    DateOnly? Vedtaksdato, DateOnly? GyldigTil, DateOnly? KonsolidertDato);

/// <summary>
/// Forespørsel for PATCH /api/rettskilder/{id}/irrelevant (2026-08-30) — setter BEGGE feltene samtidig,
/// ikke separate PATCH-er for flagg/kommentar (samme "ett skjema, én lagring"-mønster som
/// <see cref="OppdaterRettskildeMetadataRequest"/>). <see cref="IrrelevantKommentar"/> er ikke
/// obligatorisk selv når <see cref="ErIrrelevant"/> er <c>true</c> — håndheves ikke strengt server-side,
/// se <see cref="RettskildeEntitet.IrrelevantKommentar"/>.
/// </summary>
public sealed record OppdaterRettskildeIrrelevantRequest(bool ErIrrelevant, string? IrrelevantKommentar);

/// <summary>Én node i rettskildens tre (kapittel/underinndeling/paragraf/ledd/punkt), for tre-navigasjon.</summary>
public sealed record RettskildeNodeDto(
    Guid Id, string Eid, Guid? ParentNodeId, string NodeType, string? Nummer, string? Overskrift, string? Tekst,
    bool Opphevet, DateOnly? OpphevetDato, int Versjon, HandbokKommentarMetadataDto? HandbokMetadata)
{
    public static RettskildeNodeDto FraEntitet(RettskildeNodeEntitet n) => new(
        n.Id, n.Eid, n.ParentNodeId, n.NodeType, n.Nummer, n.Overskrift, n.Tekst, n.Opphevet, n.OpphevetDato,
        n.Versjon, n.HandbokMetadata is null ? null : HandbokKommentarMetadataDto.FraEntitet(n.HandbokMetadata));
}

/// <summary>Håndbok-kommentarseksjonens 1:1-metadata (docs/03-domenemodell.md §1.1.1). Kun satt for kommentar-noder.</summary>
public sealed record HandbokKommentarMetadataDto(
    string Dokumenttype, bool Bindende, string FesteNiva, string Status, string? Revisjonsgrunn,
    DateOnly? Publisert, DateOnly? SistFagligEndret, IReadOnlyList<string> Marginord)
{
    public static HandbokKommentarMetadataDto FraEntitet(HandbokKommentarMetadataEntitet m) => new(
        m.Dokumenttype, m.Bindende, m.FesteNiva, m.Status, m.Revisjonsgrunn, m.Publisert, m.SistFagligEndret, m.Marginord);
}

/// <summary>Forespørsel for POST /api/handboker.</summary>
public sealed record OpprettHandbokRequest(string Tittel);

/// <summary>Forespørsel for POST /api/handboker/{id}/kapitler.</summary>
public sealed record OpprettKapittelNodeRequest(Guid? ParentNodeId, string Nummer, string? Overskrift);

/// <summary>Forespørsel for POST /api/handboker/{id}/kommentarer.</summary>
public sealed record OpprettKommentarNodeRequest(
    Guid ParentNodeId, string Nummer, string? Overskrift, string TekstHtml,
    string Dokumenttype, string FesteNiva, IReadOnlyList<string>? Marginord);

/// <summary>Forespørsel for PUT /api/handboker/{id}/kommentarer/{nodeId} — oppretter alltid en ny versjon.</summary>
public sealed record RedigerKommentarNodeRequest(
    string TekstHtml, string? Overskrift, string Dokumenttype, string FesteNiva, IReadOnlyList<string>? Marginord);

/// <summary>Forespørsel for POST .../lovreferanser.</summary>
public sealed record KobleLovreferanseRequest(Guid TilRettskildeId, string TilEid);

/// <summary>Forespørsel for POST .../revisjonsmerke — AK-3.3.12.</summary>
public sealed record SettRevisjonsmerkeRequest(string Revisjonsgrunn);

/// <summary>Forespørsel for POST .../publiser — AK-3.3.11. GodkjentAv er påkrevd kun for bindende seksjoner.</summary>
public sealed record PubliserKommentarRequest(string? GodkjentAv);

/// <summary>Kryssreferanse funnet i løpeteksten (intern eller ekstern, §3.1 steg 6).</summary>
public sealed record RettskildeReferanseDto(Guid Id, Guid FraNodeId, Guid TilRettskildeId, string TilEid, string Opprinnelse, int? TekstStart, int? TekstLengde)
{
    public static RettskildeReferanseDto FraEntitet(RettskildeReferanseEntitet r) =>
        new(r.Id, r.FraNodeId, r.TilRettskildeId, r.TilEid, r.Opprinnelse, r.TekstStart, r.TekstLengde);
}

/// <summary>
/// Hjemmel-referanse (2026-08-30, se RettskildeHjemmelEntitet-kommentaren) — header-metadatafeltet
/// Hjemmel: hvilken paragraf i hvilken lov denne rettskilden (typisk en forskrift) er hjemlet i.
/// <see cref="HjemmelRettskildeId"/> peker ALLTID til en ekte rad (primær ELLER referanse-stub, samme
/// mekanisme som <see cref="RettskildeReferanseDto.TilRettskildeId"/>) — klienten slår denne opp mot
/// den allerede hentede rettskilde-lista (samme "ingen egen oppslags-endepunkt"-prinsipp som
/// eidLenker.ts sin <c>rettskildeLenke</c>) for å avgjøre om den er synlig/lenkbar ennå.
/// </summary>
public sealed record RettskildeHjemmelDto(
    Guid Id, string HjemmelEid, Guid HjemmelRettskildeId, int Sorteringsrekkefolge, string? UlostPresisering)
{
    public static RettskildeHjemmelDto FraEntitet(RettskildeHjemmelEntitet h) =>
        new(h.Id, h.HjemmelEid, h.HjemmelRettskildeId, h.Sorteringsrekkefolge, h.UlostPresisering);
}

/// <summary>
/// Motsatt retning av <see cref="RettskildeHjemmelDto"/> — én forskrift som er hjemlet i DENNE loven,
/// til visning i lovens "Hjemmel for"-seksjon (samme "reverse lookup"-mønster som
/// <see cref="DokumentReferanseDto"/> for de vanlige løpetekst-kryssreferansene).
/// </summary>
public sealed record RettskildeHjemletForDto(Guid ForskriftId, string ForskriftTittel, string HjemmelEid);

/// <summary>
/// [Ny, issue #193] Bulk-variant av <see cref="RettskildeHjemletForDto"/> — én rad per (forskrift, lov)-
/// hjemmelrelasjon for HELE korpuset i ett kall, i stedet for ett <c>/hjemmel-for</c>-kall per lov
/// (N+1). Brukes KUN til å bygge departement→lov→forskrift-hierarkiet i RettskilderListe.tsx sin
/// tredje fane — samme underliggende <see cref="RettskildeHjemmelEntitet"/>-tabell og relasjon som
/// <see cref="RettskildeHjemmelDto"/>/<see cref="RettskildeHjemletForDto"/> allerede dekker per
/// rettskilde, IKKE en ny relasjonsmodell. Bærer verken tittel (klienten har allerede
/// <see cref="RettskildeSammendrag"/> for alle involverte rettskilder) eller sorteringsrekkefølge
/// (hierarkiet grupperer, det viser ikke Hjemmel-feltets kildeorden).
/// </summary>
public sealed record RettskildeHjemmelRelasjonDto(Guid ForskriftId, Guid LovId, string HjemmelEid);

/// <summary>
/// Endring-referanse (rettskildedetalj-fikser, 2026-09-02, punkt 5) — DTO for <see cref="RettskildeEndringEntitet"/>,
/// samme minimale "ikke join, la klienten slå opp"-mønster som <see cref="RettskildeHjemmelDto"/>:
/// <see cref="EndringRettskildeId"/> peker ALLTID til en ekte rad (primær eller referanse-stub), og
/// klienten slår denne opp mot den allerede hentede rettskilde-lista i stedet for at serveren joiner inn
/// tittel her.
/// </summary>
public sealed record RettskildeEndringDto(Guid Id, string EndringEid, Guid EndringRettskildeId, int Sorteringsrekkefolge)
{
    public static RettskildeEndringDto FraEntitet(RettskildeEndringEntitet e) =>
        new(e.Id, e.EndringEid, e.EndringRettskildeId, e.Sorteringsrekkefolge);
}

/// <summary>Tekst-tag (§1.2 i domenemodellen, AK-3.3.1–3.3.4). `RefId` er alltid null i byggesteg 1.</summary>
public sealed record TekstTaggDto(
    Guid Id, Guid RettskildeId, string NodeEid, int StartOffset, int EndOffset,
    string QuotePrefix, string QuoteExact, string QuoteSuffix, string Kind, Guid? RefId, string OpprettetAv,
    bool KreverGjennomgang, string? Kilde = null, string? KildeDetalj = null, Guid? EierId = null)
{
    /// <summary>[ENDRET, docs/39 §3] Med kilden (NULL = ikke registrert) og eieren, så visningen kan si hvor taggen kom fra.</summary>
    public static TekstTaggDto FraEntitet(TekstTaggEntitet t) => new(
        t.Id, t.RettskildeId, t.NodeEid, t.StartOffset, t.EndOffset,
        t.QuotePrefix, t.QuoteExact, t.QuoteSuffix, t.Kind, t.RefId, t.OpprettetAv, t.KreverGjennomgang, t.Kilde, t.KildeDetalj, t.VirksomhetId);
}

/// <summary>Forespørsel for POST /api/rettskilder/{id}/tagger.</summary>
public sealed record OpprettTekstTaggRequest(
    string NodeEid, int StartOffset, int EndOffset, string QuotePrefix, string QuoteExact, string QuoteSuffix, string Kind);

/// <summary>Konfigurerbare tag-kinds (2026-07-25, erstatter en tidligere hardkodet liste).</summary>
public sealed record TaggKindKonfigurasjonDto(string Kode, string Navn, string Farge)
{
    public static TaggKindKonfigurasjonDto FraEntitet(TaggKindKonfigurasjonEntitet k) => new(k.Kode, k.Navn, k.Farge);
}

/// <summary>Forespørsel for POST .../koble — byggesteg 2, låser opp TekstTaggEntitet.RefId.</summary>
public sealed record KobleTaggTilEntitetRequest(Guid RefId);

/// <summary>
/// Felles statusendrings-forespørsel for Tjeneste/Begrep/Kodeliste (§3.1 i domenemodellen).
/// <see cref="GodkjentAv"/> er valgfri — brukt av byggesteg 5 runde 1 (AI-forslag, AK-3.10.2) når
/// status settes til "validert" etter et KI-forslag; øvrige kallere lar den stå null.
/// </summary>
public sealed record SettStatusRequest(string Status, string? GodkjentAv = null);

// ---------- Tjeneste (CPSV-AP-NO, docs/03-domenemodell.md §1.5) — byggesteg 2 ----------

/// <summary>Tjeneste ("Rettighet" i UI/modelltekst — samme rad, ikke en ny tabell, se
/// docs/18-vurdering-rettighet-samhandling-modell.md). <see cref="Kanaler"/>/<see cref="Sprak"/>/
/// <see cref="Malgruppe"/>/<see cref="Livshendelser"/> er postgres text[]; hendelser/tjenesteavhengigheter
/// (jsonb) er ikke eksponert i v1 (ingen forfatter-UI ennå).</summary>
// [ENDRET, barnehagedemoen PR 2, docs/17 §5.6 punkt 3] VirksomhetId er NULL for en mastertjeneste (samlenivå). De fem nye feltene står
// sist med standardverdi, så eksisterende positional-kall kompilerer uendret.
public sealed record TjenesteDto(
    Guid Id, Guid? VirksomhetId, string Tittel, string? Beskrivelse, string? KompetentMyndighet, string? Output,
    string? Tjenestetype, IReadOnlyList<string> Malgruppe, IReadOnlyList<string> Kanaler, string? Kostnad, string? Behandlingstid,
    string? Kontaktpunkt, string? KonsekvensVedBrudd, IReadOnlyList<string> Sprak, string Status, int Versjon,
    Guid? RotnodeId, IReadOnlyList<string> Livshendelser, string? LosKlassifisering, string? Tjenesteomrade,
    string? Type, string? Formal, TjenesteInnholdInput? Innhold, IReadOnlyList<EgetInnholdselementInput> EgneInnholdselementer,
    string Tjenestenivaa = Tjenestenivaer.Instans, string? GjelderForvaltningsniva = null, Guid? MasterTjenesteId = null,
    string? Godkjenning = null, string? OppdagelsesKilde = null, TjenesteUri? StabilUri = null, TjenesteUri? FellesUri = null)
{
    // [ENDRET, URI-en i appen 2027-01-02, docs/43 §7] StabilUri er masterens egen URI fra registeret (TjenesteUriRegister), null for en
    // instans og for en master uten URI. FellesUri er masterens URI på en instans («Felles tjeneste: …»); den krever et oppslag på masteren,
    // så bare lista (GET /api/tjenester) fyller den. Tjenestesiden henter den med GET /api/tjenester/{id}/uri, som også finner en master som
    // er flyttet (historisk).
    public static TjenesteDto FraEntitet(TjenesteEntitet t) => new(
        t.Id, t.VirksomhetId, t.Tittel, t.Beskrivelse, t.KompetentMyndighet, t.Output, t.Tjenestetype, t.Malgruppe,
        t.Kanaler, t.Kostnad, t.Behandlingstid, t.Kontaktpunkt, t.KonsekvensVedBrudd, t.Sprak, t.Status, t.Versjon,
        t.RotnodeId, t.Livshendelser, t.LosKlassifisering, t.Tjenesteomrade, t.Type, t.Formal,
        t.InnholdJson is null ? null : System.Text.Json.JsonSerializer.Deserialize<TjenesteInnholdInput>(t.InnholdJson),
        System.Text.Json.JsonSerializer.Deserialize<List<EgetInnholdselementInput>>(t.EgneInnholdselementerJson) ?? [],
        t.Tjenestenivaa, t.GjelderForvaltningsniva, t.MasterTjenesteId, t.Godkjenning, t.OppdagelsesKilde, TjenesteUriRegister.Standard.For(t));
}

/// <summary>[Ny, URI-en i appen 2027-01-02, docs/43 §7] GET /api/tjenester/{id}/uri: tjenestens egen URI (en master) og masterens (en
/// instans). Masteren hentes uansett entitetsstatus, så en instans av en flyttet master viser status «flyttet».</summary>
public sealed record TjenesteUriSvarDto(Guid TjenesteId, string Tjenestenivaa, TjenesteUri? StabilUri, FellesTjenesteDto? Felles);

/// <summary>Masteren en instans er knyttet til, med URI-en (null når masteren ikke har URI).</summary>
public sealed record FellesTjenesteDto(Guid MasterId, string Tittel, string Entitetsstatus, TjenesteUri? StabilUri);

/// <summary>[Ny, barnehagedemoen PR 2] POST /api/tjenester/{id}/godkjenning: «godkjent» eller «avvist».</summary>
public sealed record SettTjenestegodkjenningRequest(string Godkjenning);

/// <summary>Forespørsel for POST/PUT /api/tjenester. De tre feltene fra 2026-08-20-runden(e) har
/// defaultverdi (null) slik at eksisterende positional-kall fortsatt kompilerer uendret.</summary>
public sealed record TjenesteRequest(
    string Tittel, string? Beskrivelse, string? KompetentMyndighet, string? Output, string? Tjenestetype,
    IReadOnlyList<string>? Malgruppe, IReadOnlyList<string>? Kanaler, string? Kostnad, string? Behandlingstid,
    string? Kontaktpunkt, string? KonsekvensVedBrudd, IReadOnlyList<string>? Sprak,
    IReadOnlyList<string>? Livshendelser = null, string? LosKlassifisering = null, string? Tjenesteomrade = null,
    string? Type = null, string? Formal = null, TjenesteInnholdInput? Innhold = null,
    IReadOnlyList<EgetInnholdselementInput>? EgneInnholdselementer = null);

// ---------- Handling (2026-08-20) — se HandlingEntitet i RegelIde.Data for begrunnelse ----------
// Underliggende JSON-verdiobjekter (HandlingKanalInput/HandlingHjemmelInput/osv.) er definert i
// RegelIde.Data/HandlingregisterTjeneste.cs, ikke duplisert her — samme mønster som
// JuridiskGrunnlagInput/SkjonnsmomentInput brukt av VilkarDto.

/// <summary>En konkret handling tilknyttet en Rettighet (Tjeneste) — søke, melde, klage, kontrolleres.
/// Se <see cref="RegelIde.Data.HandlingEntitet"/> for full begrunnelse.</summary>
public sealed record HandlingDto(
    Guid Id, Guid TjenesteId, string Navn, string Handlingstype, string? Bruksomraade, string? UtfortAv,
    Guid? RotnodeId, Guid? EksternKildeId, IReadOnlyList<HandlingKanalInput> Kanaler, HandlingBehandlingstidInput Behandlingstid,
    HandlingKostnadInput Kostnad, IReadOnlyList<HandlingVedleggInput> Vedlegg,
    IReadOnlyList<HandlingVeiledningstekstInput> Veiledningstekst, IReadOnlyList<HandlingArsakInput> Arsaker,
    HandlingResultatInput Resultat, string? Merknad, string Status, int Versjon)
{
    public static HandlingDto FraEntitet(HandlingEntitet h) => new(
        h.Id, h.TjenesteId, h.Navn, h.Handlingstype, h.Bruksomraade, h.UtfortAv, h.RotnodeId, h.EksternKildeId,
        System.Text.Json.JsonSerializer.Deserialize<List<HandlingKanalInput>>(h.KanalerJson) ?? [],
        System.Text.Json.JsonSerializer.Deserialize<HandlingBehandlingstidInput>(h.BehandlingstidJson)
            ?? new HandlingBehandlingstidInput(null, null),
        System.Text.Json.JsonSerializer.Deserialize<HandlingKostnadInput>(h.KostnadJson)
            ?? new HandlingKostnadInput(null, []),
        System.Text.Json.JsonSerializer.Deserialize<List<HandlingVedleggInput>>(h.VedleggJson) ?? [],
        System.Text.Json.JsonSerializer.Deserialize<List<HandlingVeiledningstekstInput>>(h.VeiledningstekstJson) ?? [],
        System.Text.Json.JsonSerializer.Deserialize<List<HandlingArsakInput>>(h.ArsakerJson) ?? [],
        System.Text.Json.JsonSerializer.Deserialize<HandlingResultatInput>(h.ResultatJson)
            ?? new HandlingResultatInput(null, []),
        h.Merknad, h.Status, h.Versjon);
}

/// <summary>Forespørsel for POST /api/tjenester/{id}/handlinger/koble (2026-08-27, Tjenestedetalj-
/// redesignrunden) — kobler en EKSISTERENDE handling (som virksomheten selv eier) som en sekundær
/// "også brukt av"-kobling. Se <see cref="RegelIde.Data.HandlingTjenesteEntitet"/>.</summary>
public sealed record KobleHandlingRequest(Guid HandlingId);

/// <summary>Én sekundær handlings-kobling — samme rolle for <see cref="RegelIde.Data.HandlingTjenesteEntitet"/>
/// som andre kobling-DTO-er i denne filen.</summary>
public sealed record HandlingTjenesteDto(Guid Id, Guid HandlingId, Guid TjenesteId)
{
    public static HandlingTjenesteDto FraEntitet(HandlingTjenesteEntitet k) => new(k.Id, k.HandlingId, k.TjenesteId);
}

/// <summary>Forespørsel for POST/PUT /api/tjenester/{id}/handlinger og .../handlinger/{handlingId}.</summary>
public sealed record HandlingRequest(
    string Navn, string Handlingstype, string? Bruksomraade, string? UtfortAv,
    IReadOnlyList<HandlingKanalInput>? Kanaler, HandlingBehandlingstidInput? Behandlingstid,
    HandlingKostnadInput? Kostnad, IReadOnlyList<HandlingVedleggInput>? Vedlegg,
    IReadOnlyList<HandlingVeiledningstekstInput>? Veiledningstekst, IReadOnlyList<HandlingArsakInput>? Arsaker,
    HandlingResultatInput? Resultat, string? Merknad);

/// <summary>Én rad for GET /api/handlinger (toppnivå-siden, 2026-08-22) — samme "innpakket base-DTO
/// pluss ekstra visningsfelt"-mønster som <see cref="TjenesteforslagDto"/>, ikke en duplisert/flatet
/// kopi av HandlingDto sine felt.</summary>
public sealed record HandlingMedTjenesteDto(HandlingDto Handling, string TjenesteTittel, Guid VirksomhetId)
{
    public static HandlingMedTjenesteDto FraRad(HandlingMedTjeneste rad) =>
        new(HandlingDto.FraEntitet(rad.Handling), rad.TjenesteTittel, rad.VirksomhetId);
}

public sealed record TjenesteRegelverksreferanseDto(Guid Id, Guid TjenesteId, Guid TilRettskildeId, string TilEid, string? Felt)
{
    public static TjenesteRegelverksreferanseDto FraEntitet(TjenesteRegelverksreferanseEntitet r) =>
        new(r.Id, r.TjenesteId, r.TilRettskildeId, r.TilEid, r.Felt);
}

/// <summary>[Ny, issue #286] Kandidatkø-rad for GET /api/tjenester/regelverksreferanse-forslag — bærer
/// den eiende tjenestens tittel/virksomhetId join'et inn (se
/// <see cref="RegelIde.Data.TjenesteRegelverksreferanseforslagTjeneste.ListerMedTjenesteAsync"/>), samme
/// "klienten trenger ikke ett kall per rad"-mønster som <see cref="BegrepDefinisjonRelasjonKandidatDto"/>.</summary>
public sealed record TjenesteRegelverksreferanseForslagDto(
    Guid Id, Guid TjenesteId, string TjenesteTittel, Guid? VirksomhetId, Guid TilRettskildeId, string TilEid,
    string? Begrunnelse, string Status, string? AiForslagVersjon,
    string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? BehandletAv, DateTimeOffset? BehandletTidspunkt)
{
    public static TjenesteRegelverksreferanseForslagDto FraEntitet(RegelIde.Data.TjenesteRegelverksreferanseForslagEntitet f, TjenesteEntitet t) =>
        new(f.Id, f.TjenesteId, t.Tittel, t.VirksomhetId, f.TilRettskildeId, f.TilEid, f.Begrunnelse, f.Status, f.AiForslagVersjon,
            f.OpprettetAv, f.OpprettetTidspunkt, f.BehandletAv, f.BehandletTidspunkt);
}

public sealed record KjorRegelverksreferanseforslagRequest(IReadOnlyList<Guid> RettskildeIder);

public sealed record KjorRegelverksreferanseforslagResponsDto(
    int AntallTjenesterUtenReferanse, int AntallVurdert, int AntallNyeForslag, int? InputTokens, int? OutputTokens)
{
    public static KjorRegelverksreferanseforslagResponsDto FraResultat(RegelIde.Data.TjenesteRegelverksreferanseforslagResultat r) =>
        new(r.AntallTjenesterUtenReferanse, r.AntallVurdert, r.AntallNyeForslag, r.InputTokens, r.OutputTokens);
}

/// <summary>Samme rolle for en Handling som <see cref="TjenesteRegelverksreferanseDto"/> har for en
/// Tjeneste (2026-08-22, <see cref="RegelIde.Data.OppgaveregisterHandlingSeed"/>).</summary>
public sealed record HandlingRegelverksreferanseDto(Guid Id, Guid HandlingId, Guid TilRettskildeId, string TilEid)
{
    public static HandlingRegelverksreferanseDto FraEntitet(HandlingRegelverksreferanseEntitet r) =>
        new(r.Id, r.HandlingId, r.TilRettskildeId, r.TilEid);
}

/// <summary>[Ny, issue #290] Kandidatkø-rad for GET /api/tjenester/handlinger/regelverksreferanse-forslag
/// — KI-foreslått OPPGRADERING (dokumentnivå → paragrafnivå) for en Handling. Samme "bærer det
/// underliggende sitt visningsnavn"-mønster som <see cref="TjenesteRegelverksreferanseForslagDto"/>.</summary>
public sealed record HandlingRegelverksreferanseForslagDto(
    Guid Id, Guid HandlingId, string HandlingNavn, string TjenesteTittel, Guid TilRettskildeId, string TilEid,
    string? Begrunnelse, string Status, string? AiForslagVersjon,
    string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? BehandletAv, DateTimeOffset? BehandletTidspunkt)
{
    public static HandlingRegelverksreferanseForslagDto FraEntitet(
        RegelIde.Data.HandlingRegelverksreferanseForslagEntitet f, HandlingEntitet h, string tjenesteTittel) =>
        new(f.Id, f.HandlingId, h.Navn, tjenesteTittel, f.TilRettskildeId, f.TilEid, f.Begrunnelse, f.Status, f.AiForslagVersjon,
            f.OpprettetAv, f.OpprettetTidspunkt, f.BehandletAv, f.BehandletTidspunkt);
}

public sealed record KjorHandlingRegelverksreferanseforslagRequest(IReadOnlyList<Guid> RettskildeIder);

public sealed record KjorHandlingRegelverksreferanseforslagResponsDto(
    int AntallKandidatrader, int AntallVurdert, int AntallNyeForslag, int? InputTokens, int? OutputTokens)
{
    public static KjorHandlingRegelverksreferanseforslagResponsDto FraResultat(RegelIde.Data.HandlingRegelverksreferanseforslagResultat r) =>
        new(r.AntallKandidatrader, r.AntallVurdert, r.AntallNyeForslag, r.InputTokens, r.OutputTokens);
}

/// <summary>Sammendrag returnert av POST /api/eksterne-kilder/oppgaveregister/koble-til-handlinger —
/// se <see cref="RegelIde.Data.OppgaveregisterHandlingSeed"/>s klassekommentar for hva hvert felt teller
/// og hvorfor lave rettskilde-/virksomhet-treffrater er forventet.</summary>
public sealed record OppgaveregisterHandlingSeedResultatDto(
    int SkjemaTotalt, int NyeHandlinger, int OppdaterteHandlinger, int UendretHandlinger,
    int HoppetOverUsikkerVirksomhet, int NyeTjenester, int LovhjemlerTotalt,
    int RettskildematcherFunnet, int RettskildematcherIkkeFunnet,
    // [ENDRET, issue #147, 2026-09-10, rettet ved orkestrator-verifisering] Disse to fantes allerede på
    // RegelIde.Data.OppgaveregisterHandlingSeedResultat, men var ALDRI koblet gjennom til DTO-en/
    // FraResultat under — selve §16-målingen (§147 sitt akseptansekriterium) var altså usynlig for
    // enhver som faktisk kaller endepunktet, kun tilgjengelig ved å lese kildekoden.
    int HenvisningerFunnet, int ParagrafmatcherFunnet)
{
    public static OppgaveregisterHandlingSeedResultatDto FraResultat(RegelIde.Data.OppgaveregisterHandlingSeedResultat r) =>
        new(r.SkjemaTotalt, r.NyeHandlinger, r.OppdaterteHandlinger, r.UendretHandlinger, r.HoppetOverUsikkerVirksomhet,
            r.NyeTjenester, r.LovhjemlerTotalt, r.RettskildematcherFunnet, r.RettskildematcherIkkeFunnet,
            r.HenvisningerFunnet, r.ParagrafmatcherFunnet);
}

/// <summary>Håndbok-nivå rettskildeomfang (docs/12-fasit-handbok-leveranse.md, 2026-07-31).</summary>
public sealed record HandbokRettskildeomfangDto(Guid Id, Guid HandbokId, Guid TilRettskildeId)
{
    public static HandbokRettskildeomfangDto FraEntitet(HandbokRettskildeomfangEntitet o) =>
        new(o.Id, o.HandbokId, o.TilRettskildeId);
}

// ---------- Nettsider (docs/15-handbok-dokumentgraf-notat.md §3.1/§3.2/§3.4) ----------
// ---------- Punkt 8 (avklaringsrunde 2026-08-13): full konvergens — en nettside ER nå en    ----------
// ---------- ordinær RettskildeEntitet (Kildetype="Brukerveiledning"), vist via de vanlige   ----------
// ---------- /api/rettskilder-endepunktene. Disse to DTO-ene dekker det som IKKE allerede    ----------
// ---------- fanges av RettskildeDetalj/RettskildeNodeDto: §3.4s multi-sti og §3.2s lenker.  ----------

/// <summary>Én navigasjonssti (§3.4) — Sti+StiType, uten rettskilde-FK (allerede kjent fra konteksten).
/// Kun ikke-tom for Kildetype="Brukerveiledning" (se RettskildeEntitet.Stier).</summary>
public sealed record NettsideStiDto(string Sti, string StiType)
{
    public static NettsideStiDto FraEntitet(NettsideStiEntitet s) => new(s.Sti, s.StiType);
}

/// <summary>
/// Én utgående lenke (§3.2) fra en Brukerveilednings side-node, med oppløsningsstatus flatet ut som
/// nullbare felt (samme mønster som <see cref="RettskildeReferanseDto"/> ellers i denne filen — ingen
/// nestet "mål"-objekt). <see cref="TilRettskildeId"/>-familien er null når lenken er uløst (ekstern,
/// eller et av de eldre Lovdata-formatene <c>LovdataUrlTolker</c> bevisst ikke tolker). ÉN kolonne nå,
/// ikke to (se Entiteter.cs/NettsideLenkeEntitet-kommentaren) — punkt 8s konvergens gjorde "intern
/// nettside-lenke" og "PDF-omtale-lenke til håndbok" til nøyaktig samme oppløsning.
/// </summary>
public sealed record NettsideLenkeMedMalDto(
    Guid Id, string Type, string RaaHref, string? AnkerTekst,
    Guid? TilRettskildeId, string? TilRettskildeTittel, string? TilRettskildeEli)
{
    public static NettsideLenkeMedMalDto FraEntitet(NettsideLenkeEntitet l, RettskildeEntitet? tilRettskilde) => new(
        l.Id, l.Type, l.RaaHref, l.AnkerTekst, tilRettskilde?.Id, tilRettskilde?.Tittel, tilRettskilde?.Eli);
}

/// <summary>Hendelse (docs/03-domenemodell.md §1.5, docs/13-backlog.md §2.1).</summary>
public sealed record HendelseDto(Guid Id, Guid? VirksomhetId, string Navn, string Type, string? Beskrivelse)
{
    public static HendelseDto FraEntitet(HendelseEntitet h) => new(h.Id, h.VirksomhetId, h.Navn, h.Type, h.Beskrivelse);
}

/// <summary>Forespørsel for POST /api/hendelser.</summary>
public sealed record HendelseRequest(string Navn, string Type, string? Beskrivelse);

/// <summary>Forespørsel for POST /api/tjenester/{id}/hendelser.</summary>
public sealed record KobleHendelseRequest(Guid HendelseId);

/// <summary>
/// Én tjenesteavhengighet sett fra den spurte tjenestens ståsted — se <see cref="TjenesteavhengighetVisning"/>.
/// (2026-08-19) Motparten er ENTEN en ekte tjeneste (<see cref="MotpartTjenesteId"/> satt,
/// <see cref="MotpartOrganisasjonsnummer"/> null) ELLER en ekstern plassholder (omvendt) —
/// <see cref="MotpartNavn"/> er alltid populert uansett, slik at klienten kan rendre begge tilfeller med
/// kun én null-sjekk (på <see cref="MotpartTjenesteId"/>, for å avgjøre om en <c>/tjenester/:id</c>-lenke
/// gir mening).
/// </summary>
public sealed record TjenesteavhengighetDto(
    Guid Id, string Rel, string Retning, string Visningstekst,
    Guid? MotpartTjenesteId, string? MotpartOrganisasjonsnummer, string MotpartNavn, string? MotpartUrl,
    Guid? HendelseId, string? HendelseNavn, string? Beskrivelse)
{
    public static TjenesteavhengighetDto FraVisning(TjenesteavhengighetVisning v) => new(
        v.Id, v.Rel, v.Retning, v.Visningstekst, v.MotpartTjenesteId, v.MotpartOrganisasjonsnummer, v.MotpartNavn, v.MotpartUrl,
        v.HendelseId, v.HendelseNavn, v.Beskrivelse);
}

/// <summary>
/// Forespørsel for POST /api/tjenester/{id}/avhengigheter — {id} blir alltid FraTjenesteId.
/// (2026-08-19) <see cref="TilTjenesteId"/> ble nullable — mål er ENTEN denne (en ekte tjeneste, typisk
/// funnet via GET /api/tjenester/sok-tverr-tenant) ELLER den eksterne trioen
/// <see cref="TilOrganisasjonsnummer"/>/<see cref="TilNavn"/> (+valgfri <see cref="TilUrl"/>) — nøyaktig
/// ett av de to må oppgis, håndhevet i <see cref="TjenesteavhengighetregisterTjeneste.OpprettAsync"/>.
/// </summary>
public sealed record TjenesteavhengighetRequest(
    Guid? TilTjenesteId, string Rel, Guid? HendelseId, string? Beskrivelse,
    string? TilOrganisasjonsnummer = null, string? TilNavn = null, string? TilUrl = null);

/// <summary>Konfigurerbare typekoder for strukturkanter (docs/29 §Del C, samme mønster som
/// <see cref="TaggKindKonfigurasjonDto"/>). [ENDRET, issue #311] Har <see cref="Kategori"/> — samme kode kan
/// finnes i to kategorier.</summary>
/// <param name="Familie">[Ny, issue #341] Kompetansefamilien (bare K) — se <see cref="RelasjonsTypeKonfigurasjonEntitet.Familie"/>.</param>
/// <param name="FvlKategori">[Ny, issue #341] forskrift | enkeltvedtak | ikke_vedtak (bare K), NULL = ikke avklart.</param>
public sealed record RelasjonsTypeKonfigurasjonDto(string Kategori, string Kode, string FraVisningsmal, string TilVisningsmal,
    string? Familie = null, string? FvlKategori = null,
    // [Ny, issue #352-tillegg] Gjelder typen den enkelte saken (G settes_med), ikke organet fast?
    bool Saksavhengig = false)
{
    public static RelasjonsTypeKonfigurasjonDto FraEntitet(RelasjonsTypeKonfigurasjonEntitet k) =>
        new(k.Kategori, k.Kode, k.FraVisningsmal, k.TilVisningsmal, k.Familie, k.FvlKategori, k.Saksavhengig);
}

// [FJERNET, issue #311] VirksomhetRelasjonDto, VirksomhetRelasjonHjemletDto og VirksomhetRelasjonRequest —
// relasjoner er R-kanter, se StrukturkantDto/StrukturkantRequest under.

// ---------- Strukturkanter (issue #311, docs/33 §4.3) ----------

/// <summary>[Ny, issue #311] Én node i en kant — se <see cref="KantnodeVisning"/>.</summary>
public sealed record StrukturnodeDto(string Type, Guid Id, string Navn, string? Nodetype, string? Omradetype = null)
{
    // [ENDRET, issue #390 AK 3] + områdetypen, for grupperingen på områdesiden.
    public static StrukturnodeDto FraVisning(KantnodeVisning n) => new(n.Type, n.Id, n.Navn, n.Nodetype, n.Omradetype);
}

/// <summary>[Ny, issue #311] Én strukturkant med navn og visningstekst — se <see cref="StrukturkantVisning"/>.</summary>
public sealed record StrukturkantDto(
    Guid Id, string Kategori, string Typekode, string? Retning, string Visningstekst,
    StrukturnodeDto Fra, StrukturnodeDto? Til, string? Objekt,
    IReadOnlyList<ParagrafspennParDto> Paragrafspenn, string? AvgrensningTekst, string Polaritet,
    Guid? HjemmelRettskildeId, string? HjemmelRettskildeTittel, string? HjemmelEid,
    string? KildeUtenforKorpusTekst, string? KildeUtenforKorpusLenke, string? KildeUtenforKorpusType,
    string? KildeUtenforKorpusDokumentasjon,
    DateOnly? GyldigFra, DateOnly? GyldigTil, string Status, string OppdagelsesKilde, string? Kommentar,
    string OpprettetAv, DateTimeOffset OpprettetTidspunkt,
    // [Ny, issue #341] K-feltene, og familie/fvl-kategori fra typekonfigurasjonen.
    // [ENDRET, issue #367 / #335] delegerbar → delegeringsadgang (etter teksten) + delegeringSlutning (alltid en slutning).
    string? Normform, string? Grunnlag, string? Delegeringsadgang, string? DelegeringSlutning, bool Selvregulering, string? Familie, string? FvlKategori,
    // [Ny, issue #352] Undertypen på oppnevning (valg/ansettelse/utpeking/oppnevning) og overprøving (anke). Null = ikke angitt.
    // [ENDRET, issue #355] + oppnevning: utnevning/konstitusjon; avsetting: avsetting/oppsigelse/avskjed; vedtak: tilbakekall.
    string? Undertype,
    // [Ny, issue #353] Modaliteten på en plikt (skal/kan/bor). Null = ikke angitt. [ENDRET, #368] også på en oppgave (F).
    string? Modalitet = null,
    // [Ny, issue #367] Utsagnsstatus: status er GODKJENNING; kunnskapsstatus er metoden (null = ikke vurdert), med begrunnelse,
    // tolkningsargumenter, premisser (avledet), analysehistorikk og den versjonerte hjemmelen.
    string? Kunnskapsstatus = null, string? Begrunnelse = null, IReadOnlyList<string>? Tolkningsargumenter = null,
    IReadOnlyList<Guid>? PremissIder = null, string Entitetsstatus = "gjeldende", Guid? ErstatterKantId = null, string? Profilversjon = null,
    Guid? HjemmelNodeId = null, string? HjemmelVersjonMerknad = null, DateTimeOffset? HjemmelEndretTidspunkt = null,
    // [Ny, issue #313 / #374] Hvem som godkjente/avviste sist, når, og begrunnelsen for en avvisning.
    string? SistEndretAv = null, DateTimeOffset? SistEndretTidspunkt = null, string? AvvisningBegrunnelse = null,
    // [Ny, issue #397] Omfanget av en avledet R etterfolger: antall lovdeler som gikk over (fra premissene). Null for andre kanter.
    int? Omfang = null)
{
    public static StrukturkantDto FraVisning(StrukturkantVisning v) => new(
        v.Id, v.Kategori, v.Typekode, v.Retning, v.Visningstekst,
        StrukturnodeDto.FraVisning(v.Fra), v.Til is null ? null : StrukturnodeDto.FraVisning(v.Til), v.Objekt,
        v.Paragrafspenn.Select(p => new ParagrafspennParDto(p.FraEid, p.TilEid)).ToList(), v.AvgrensningTekst, v.Polaritet,
        v.HjemmelRettskildeId, v.HjemmelRettskildeTittel, v.HjemmelEid,
        v.KildeUtenforKorpusTekst, v.KildeUtenforKorpusLenke, v.KildeUtenforKorpusType, v.KildeUtenforKorpusDokumentasjon, v.GyldigFra, v.GyldigTil, v.Status, v.OppdagelsesKilde,
        v.Kommentar, v.OpprettetAv, v.OpprettetTidspunkt,
        v.Normform, v.Grunnlag, v.Delegeringsadgang, v.DelegeringSlutning, v.Selvregulering, v.Familie, v.FvlKategori, v.Undertype, v.Modalitet,
        v.Kunnskapsstatus, v.Begrunnelse, v.Tolkningsargumenter, v.PremissIder, v.Entitetsstatus, v.ErstatterKantId, v.Profilversjon,
        v.HjemmelNodeId, v.HjemmelVersjonMerknad, v.HjemmelEndretTidspunkt, v.SistEndretAv, v.SistEndretTidspunkt, v.AvvisningBegrunnelse, v.Omfang);
}

/// <summary>[Ny, issue #313 / #374] Kroppen til «avvis» (én eller alle per hjemmel): en valgfri begrunnelse.</summary>
public sealed record AvvisStrukturkantRequest(string? Begrunnelse);

/// <summary>[Ny, issue #397] Kroppen til «erstattet av»: den erstattende aktøren, eller null for å angre.</summary>
public sealed record ErstattetAvRequest(Guid? ErstattetAvId);

/// <summary>[Ny, issue #313 AC4] Forhåndsvisning av ett forslag: fra-nodens side, til-nodens side (null uten egen til-node) og rettskildesiden.</summary>
public sealed record StrukturkantForhandsvisningDto(StrukturkantDto FraSide, StrukturkantDto? TilSide, StrukturkantDto Rettskildeside)
{
    public static StrukturkantForhandsvisningDto Fra(StrukturkantForhandsvisning f) => new(
        StrukturkantDto.FraVisning(f.FraSide), f.TilSide is null ? null : StrukturkantDto.FraVisning(f.TilSide), StrukturkantDto.FraVisning(f.Rettskildeside));
}

/// <summary>[Ny, issue #311] Rå kantfelt uten navn/visningstekst — svaret fra veiviserens kobl-til-*-endepunkter,
/// der klienten alt kjenner nodene (den valgte dem nettopp) og bare trenger bekreftelse på hva som ble lagret.</summary>
public sealed record StrukturkantRadDto(
    Guid Id, string Kategori, string Typekode, Guid? FraVirksomhetId, Guid? FraBegrepId,
    Guid? TilVirksomhetId, Guid? TilBegrepId, Guid? HjemmelRettskildeId, string? HjemmelEid,
    string? KildeUtenforKorpusTekst, string? KildeUtenforKorpusType, string? KildeUtenforKorpusDokumentasjon,
    IReadOnlyList<ParagrafspennParDto> Paragrafspenn,
    string? AvgrensningTekst, string Polaritet, string Status)
{
    public static StrukturkantRadDto FraEntitet(StrukturkantEntitet k) => new(
        k.Id, k.Kategori, k.Typekode, k.FraVirksomhetId, k.FraBegrepId, k.TilVirksomhetId, k.TilBegrepId,
        k.HjemmelRettskildeId, k.HjemmelEid, k.KildeUtenforKorpusTekst, k.KildeUtenforKorpusType, k.KildeUtenforKorpusDokumentasjon,
        StrukturkantTjeneste.LesParagrafspenn(k).Select(p => new ParagrafspennParDto(p.FraEid, p.TilEid)).ToList(),
        k.AvgrensningTekst, k.Polaritet, k.Status);
}

/// <summary>[Ny, issue #311] Forespørsel for <c>POST /api/strukturkanter</c>. Nøyaktig én av
/// <c>FraVirksomhetId</c>/<c>FraBegrepId</c>; høyst én av til-feltene (begge null bare for K/T). Oppdagelseskilden settes ikke av
/// klienten (manuell). [ENDRET, issue #367] Godkjenningen kan oppgis som <c>manuelt_foreslatt</c>, <c>faglig_vurdert</c> eller
/// <c>godkjent</c> (standard: godkjent — et menneskes registrering); <c>maskinelt_foreslatt</c> kommer bare fra KI-/mønsterlaget.</summary>
public sealed record StrukturkantRequest(
    string Kategori, string Typekode,
    Guid? FraVirksomhetId, Guid? FraBegrepId, Guid? TilVirksomhetId, Guid? TilBegrepId,
    Guid? HjemmelRettskildeId = null, string? HjemmelEid = null,
    string? KildeUtenforKorpusTekst = null, string? KildeUtenforKorpusLenke = null,
    IReadOnlyList<ParagrafspennParDto>? Paragrafspenn = null, string? AvgrensningTekst = null,
    string? Objekt = null, string? Polaritet = null, DateOnly? GyldigFra = null, DateOnly? GyldigTil = null,
    string? Kommentar = null,
    // [Ny, Johanns beslutning 2026-10-07] Påkrevd sammen med KildeUtenforKorpusTekst — se
    // StrukturkantEntitet.KildeUtenforKorpusType. Dokumentasjon: primaer|sekundaer, påkrevd sammen med typen.
    string? KildeUtenforKorpusType = null, string? KildeUtenforKorpusDokumentasjon = null,
    // [Ny, issue #341] Bare på K: normform (bare normgivning) og grunnlag. Null = ikke angitt.
    // [ENDRET, issue #367 / #335] delegerbar → delegeringsadgang + delegeringSlutning.
    string? Normform = null, string? Grunnlag = null, string? Delegeringsadgang = null, string? DelegeringSlutning = null,
    // [Ny, issue #352] Bare på K oppnevning/overproving — se StrukturkantEntitet.Undertype. Null = ikke angitt. [ENDRET, #355] + avsetting og vedtak.
    string? Undertype = null,
    // [Ny, issue #353] Bare på P (og [#368] F): skal | kan | bor — se StrukturkantEntitet.Modalitet. Null = ikke angitt.
    string? Modalitet = null,
    // [Ny, issue #367] Godkjenning (se over) og kunnskapsstatus med grunnlag: begrunnelse, tolkningsargumenter, premisser (avledet).
    string? Status = null, string? Kunnskapsstatus = null, string? Begrunnelse = null, IReadOnlyList<string>? Tolkningsargumenter = null,
    IReadOnlyList<Guid>? Premisser = null);

/// <summary>[Ny, issue #330, 2026-10-08] PUT /api/strukturkanter/{id}/avgrensning — ERSTATTER kantens avgrensning
/// (begge feltene; tomt/utelatt spenn og blank tekst fjerner dem). Se <c>StrukturkantTjeneste.OppdaterAvgrensningAsync</c>.</summary>
public sealed record OppdaterStrukturkantAvgrensningRequest(
    IReadOnlyList<ParagrafspennParDto>? Paragrafspenn = null, string? AvgrensningTekst = null);

/// <summary>Ett cross-tenant søketreff for GET /api/tjenester/sok-tverr-tenant — se <see cref="TjenesteTverrTenantTreff"/>.</summary>
public sealed record TjenesteTverrTenantTreffDto(Guid Id, string Tittel, string? Beskrivelse, Guid VirksomhetId, string VirksomhetNavn)
{
    public static TjenesteTverrTenantTreffDto FraTreff(TjenesteTverrTenantTreff t) => new(t.Id, t.Tittel, t.Beskrivelse, t.VirksomhetId, t.VirksomhetNavn);
}

/// <summary>[Ny, 2026-08-28] Én node i en tjenestereise-graf (GET /api/tjenester/{id}/avhengighetsgraf) — se <see cref="TjenestereiseNode"/>.</summary>
public sealed record GrafNodeDto(
    Guid Id, string Navn, bool ErHandling, string? Type, string? KompetentMyndighet,
    IReadOnlyList<string> Livshendelser, string? Status)
{
    public static GrafNodeDto FraVisning(TjenestereiseNode n) => new(n.Id, n.Navn, n.ErHandling, n.Type, n.KompetentMyndighet, n.Livshendelser, n.Status);
}

/// <summary>Én kant — <see cref="ErHandlingTilhorighet"/> = ikke en ekte avhengighet, se <see cref="TjenestereiseKant"/>.</summary>
public sealed record GrafKantDto(Guid FraId, Guid TilId, string Rel, bool ErHandlingTilhorighet)
{
    public static GrafKantDto FraVisning(TjenestereiseKant k) => new(k.FraId, k.TilId, k.Rel, k.ErHandlingTilhorighet);
}

public sealed record AvhengighetsgrafDto(IReadOnlyList<GrafNodeDto> Noder, IReadOnlyList<GrafKantDto> Kanter)
{
    public static AvhengighetsgrafDto FraGraf(TjenestereiseGraf g) =>
        new(g.Noder.Select(GrafNodeDto.FraVisning).ToList(), g.Kanter.Select(GrafKantDto.FraVisning).ToList());
}

/// <summary>Forespørsel for POST /api/handboker/{id}/rettskilder.</summary>
public sealed record LeggTilRettskildeomfangRequest(Guid TilRettskildeId);

/// <summary>Forespørsel for POST /api/tjenester/{id}/regelverksreferanser. <see cref="Felt"/> valgfri —
/// se feltnøkkel-konvensjonen på <see cref="RegelIde.Data.TjenesteFeltnokler"/> (TjenesteregisterTjeneste.cs).</summary>
public sealed record KobleRegelverksreferanseRequest(Guid TilRettskildeId, string TilEid, string? Felt = null);

/// <summary>
/// [Ny, 2026-08-28, import-wizard-runden] Ett allerede menneske-bekreftet element fra en modelleksport-
/// JSON: <see cref="Tjeneste"/>/<see cref="Handlinger"/> gjenbruker EKSAKT samme request-DTO-er som
/// de vanlige skriveendepunktene (ingen duplisert felt-liste), <see cref="Regelverksreferanser"/>
/// peker allerede på ekte rettskilde-noder (wizarden har løst navn→FK FØR dette sendes). Avhengigheter
/// sendes IKKE her — de opprettes i et eget, senere kall (etter at ALLE rettigheter i importen har
/// fått ekte id-er), via det allerede eksisterende <c>POST /{id}/avhengigheter</c>.
/// </summary>
public sealed record ImportRettighetRequest(
    TjenesteRequest Tjeneste,
    IReadOnlyList<HandlingRequest> Handlinger,
    IReadOnlyList<KobleRegelverksreferanseRequest> Regelverksreferanser);

/// <summary>
/// Motsatt retning av <see cref="TjenesteRegelverksreferanseDto"/> — brukt av
/// GET /api/rettskilder/{id}/referert-av-tjenester (byggesteg 4, 2026-07-30).
/// </summary>
public sealed record TjenesteReferanseDto(Guid TjenesteId, string TjenesteTittel, string TilEid);

/// <summary>[Ny, issue #286] GET /api/rettskilder/{id}/statistikk — «Denne loven forvaltes av X
/// virksomheter, har Y begrep, har Z tjenester». Se <see cref="RettskildeRepository.StatistikkAsync"/>
/// sin doc-kommentar for den presise telledefinisjonen bak hvert tall.</summary>
public sealed record RettskildeStatistikkDto(Guid RettskildeId, int AntallVirksomheter, int AntallBegrep, int AntallTjenester);

/// <summary>
/// Motsatt retning av <see cref="RettskildeReferanseDto"/> — brukt av
/// GET /api/rettskilder/{id}/referert-av-dokumenter (punkt 6/9, avklaringsrunde 2026-08-13).
/// Samme rolle som <see cref="TjenesteReferanseDto"/> har for tjenester, men for referanser som
/// ORIGINERER i en ANNEN RettskildeEntitet (typisk håndbok/rundskriv) sitt nodetre, ikke fra en
/// Tjeneste. <see cref="FraNodeEid"/>/<see cref="FraNodeOverskrift"/> identifiserer PRESIST hvilken
/// seksjon i det eiende dokumentet som refererer — nødvendig for å vise koblingen RETT VED SIDEN AV
/// den refererte noden (punkt 9), ikke bare som en global sluttliste (jf. <see cref="TjenesteReferanseDto"/>,
/// som ikke har et per-node-presisjonsbehov siden en Tjeneste ikke selv har et nodetre).
/// </summary>
public sealed record DokumentReferanseDto(
    Guid DokumentId, string DokumentTittel, string FraNodeEid, string? FraNodeOverskrift, string TilEid);

// ---------- Begrep (SKOS, docs/03-domenemodell.md §1.3) — byggesteg 2 ----------

public sealed record BegrepDto(
    Guid Id, Guid? VirksomhetId, string? Begrepskategori, Guid? VirksomhetReferanseId, Guid? LovkildeId,
    string Term, string? Definisjon, string? LovreferanseEid, IReadOnlyList<string> GjelderFor,
    Guid? KodelisteReferanseId, string? SkosUrl, string? Begrepstype, string Status, int Versjon,
    string? Navneformgrunn, string? Omradetype = null, string? Omradekode = null,
    string? Medlemskapsregel = null, string? Kunnskapsstatus = null)
{
    // [Ny, issue #385] Navneformen som modellutsagn: godkjenning, kilde utenfor korpus med lenker, begrunnelse, oppdagelseskilde.
    public string? Godkjenning { get; init; }
    public string? KildeUtenforKorpusTekst { get; init; }
    public string? KildeUtenforKorpusType { get; init; }
    public string? KildeUtenforKorpusDokumentasjon { get; init; }
    public IReadOnlyList<string>? KildeUtenforKorpusLenker { get; init; }
    public string? Begrunnelse { get; init; }
    public IReadOnlyList<string>? Tolkningsargumenter { get; init; }
    public string? OppdagelsesKilde { get; init; }
    public string? AvvisningBegrunnelse { get; init; }
    public string? SistEndretAv { get; init; }
    /// <summary>[Ny, Johanns avgjørelse P4 på #397] Navnet har hjemmel i en konsolidert DEL-tekst fra før 2001: merket «ikke kontrollert mot
    /// kunngjort tekst» (Lovdata kan ha oppdatert departementsnavn i ettertid, og kunngjort tekst før 2001 finnes ikke i åpne data). Merket
    /// hindrer ikke godkjenning. Satt bare der endepunktet fyller det ut.</summary>
    public bool IkkeKontrollertMotKunngjort { get; init; }

    // [ENDRET, issue #312] Omradetype/Omradekode — BegrepDetalj viser sammensetning og tilhørighet for et registrert område.
    // [ENDRET, issue #384] Medlemskapsregel/Kunnskapsstatus — BegrepDetalj viser at medlemskapet i «kommune» er utledet.
    public static BegrepDto FraEntitet(BegrepEntitet b) => new(
        b.Id, b.VirksomhetId, b.Begrepskategori, b.VirksomhetReferanseId, b.LovkildeId, b.Term,
        b.Definisjon, b.LovreferanseEid, b.GjelderFor, b.KodelisteReferanseId, b.SkosUrl, b.Begrepstype,
        b.Status, b.Versjon, b.Navneformgrunn, b.Omradetype, b.Omradekode, b.Medlemskapsregel, b.Kunnskapsstatus)
    {
        Godkjenning = b.Godkjenning, KildeUtenforKorpusTekst = b.KildeUtenforKorpusTekst, KildeUtenforKorpusType = b.KildeUtenforKorpusType,
        KildeUtenforKorpusDokumentasjon = b.KildeUtenforKorpusDokumentasjon, KildeUtenforKorpusLenker = b.KildeUtenforKorpusLenker,
        Begrunnelse = b.Begrunnelse, Tolkningsargumenter = b.Tolkningsargumenter, OppdagelsesKilde = b.OppdagelsesKilde,
        AvvisningBegrunnelse = b.AvvisningBegrunnelse, SistEndretAv = b.SistEndretAv,
    };
}

/// <summary>[Ny, begrepsregisteret på nettsiden 2026-12-24] Én rad i <c>GET /api/begreper/register</c>: begrepet, statusen slik registeret viser
/// den (<c>publisert</c>, <c>maskinelt_foreslatt</c> eller statusen), eieren, rettskilden begrepet er definert i, antall delte tagger og
/// rettskilder, og merket med målt presisjon (docs/09 §62).</summary>
public sealed record BegrepsregisterRadDto(
    BegrepDto Begrep, string Visningsstatus, BegrepsregisterEier? Eier, BegrepsregisterRettskilde? Lovkilde, int AntallTagger,
    int AntallRettskilder, LeddMerkeDto Merke)
{
    public static BegrepsregisterRadDto Fra(BegrepsregisterRad r) => new(BegrepDto.FraEntitet(r.Begrep), r.Visningsstatus, r.Eier,
        r.Lovkilde, r.AntallTagger, r.AntallRettskilder, LeddMerkeDto.Fra(r.Merke));
}

/// <summary>[Ny, issue #312, AC5] Svaret på GET /api/omrader/kommuner/{kommunenummer}/tilhorighet.</summary>
public sealed record KommuneTilhorighetDto(
    OmradeVisning Kommune, IReadOnlyList<TilhorighetsrubrikkDto> Rubrikker, IReadOnlyList<OmradeVisning> Overordnede,
    IReadOnlyList<AnsvarligAktor> Ansvarlige)
{
    public static KommuneTilhorighetDto Fra(KommuneTilhorighet t) => new(
        t.Kommune, t.Rubrikker.Select(r => new TilhorighetsrubrikkDto(r.Rubrikk, r.Status,
            r.Kandidater.Select((navn, i) => new TilhorighetskandidatDto(r.Ider[i], navn, r.Forslag[i])).ToList())).ToList(),
        t.Overordnede, t.Ansvarlige);
}

/// <summary>[Ny, issue #390 AK 1] Svaret på GET /api/virksomheter/{id}/omrade-tilhorighet — se <see cref="OmradeTilhorighetTjeneste"/>.
/// <c>premisser</c> er kantene svarene bygger på (én gang hver); hvert svar viser til dem med id, i kjedens rekkefølge.</summary>
/// <summary>[Ny, barnehagedemoen PR 2] Svaret på GET /api/kjeden/{rettskildeId} — se <see cref="KjedeTjeneste"/>.</summary>
public sealed record KjedeDto(
    Guid RettskildeId, string RettskildeTittel, IReadOnlyList<KjedeForskriftDto> Forskrifter, KjedeVirksomhet? Virksomhet,
    IReadOnlyList<KjedeTjenesteDto> Tjenester, IReadOnlyList<StrukturkantDto> Kanter, IReadOnlyList<string> Hull,
    string Spor, IReadOnlyDictionary<Guid, LeddMerkeDto> Merker, IReadOnlyList<KjedeUtelattTjeneste> UtelatteTjenester)
{
    // [ENDRET, KI-sporet PR 1] + spor, merker (per kant-, tjeneste- og skjemaforslag-id) og tjenestene som ikke er i sporet.
    public static KjedeDto Fra(KjedeResultat r) => new(
        r.RettskildeId, r.RettskildeTittel, r.Forskrifter.Select(f => new KjedeForskriftDto(f.Id, f.Tittel)).ToList(), r.Virksomhet,
        r.Tjenester.Select(KjedeTjenesteDto.Fra).ToList(), r.Kanter.Select(StrukturkantDto.FraVisning).ToList(), r.Hull,
        r.Spor, r.Merker.ToDictionary(m => m.Key, m => LeddMerkeDto.Fra(m.Value)), r.UtelatteTjenester);
}

/// <summary>[Ny, KI-sporet PR 1] Målingen bak en regel (presisjonsregisteret, data/fasit/presisjon.json).</summary>
public sealed record PresisjonMalingDto(int Riktige, int N, double Presisjon, double? WilsonLav, double? WilsonHoy, string Dato, string Kilde,
    string? Utvalg, string? Sak, string MaltAv)
{
    public static PresisjonMalingDto Fra(PresisjonMaling m) => new(m.Riktige, m.N, m.Presisjon,
        m.Wilson95.Length == 2 ? m.Wilson95[0] : null, m.Wilson95.Length == 2 ? m.Wilson95[1] : null, m.Dato, m.Kilde, m.Utvalg, m.Sak, m.MaltAv);
}

/// <summary>[Ny, KI-sporet PR 1] En regel i presisjonsregisteret. <c>maling</c> er null når regelen ikke er målt.</summary>
public sealed record PresisjonRegelDto(string Id, string Navn, string Art, PresisjonMalingDto? Maling, string? Merknad)
{
    public static PresisjonRegelDto Fra(PresisjonRegel r) => new(r.Id, r.Navn, r.Art, r.Maling is null ? null : PresisjonMalingDto.Fra(r.Maling), r.Merknad);
}

/// <summary>[Ny, KI-sporet PR 1] Merket for ett ledd: godkjenning, om det er kvalitetssikret, kilden, om det er maskinelt, og regelen.</summary>
public sealed record LeddMerkeDto(string Art, string? Godkjenning, bool Kvalitetssikret, string? Kilde, bool Maskinelt, PresisjonRegelDto? Regel)
{
    public static LeddMerkeDto Fra(LeddMerke m) => new(m.Art, m.Godkjenning, m.Kvalitetssikret, m.Kilde, m.Maskinelt,
        m.Regel is null ? null : PresisjonRegelDto.Fra(m.Regel));
}

public sealed record KjedeForskriftDto(Guid Id, string Tittel);

public sealed record KjedeLostDto(string Rolle, Guid PremissKantId, StrukturnodeDto? Aktor, IReadOnlyList<Guid> Premisser, string? Kunnskapsstatus,
    bool Forslag, string? Hull)
{
    public static KjedeLostDto Fra(KjedeLost l) => new(l.Rolle, l.PremissKantId, l.Aktor is null ? null : StrukturnodeDto.FraVisning(l.Aktor),
        l.Premisser, l.Kunnskapsstatus, l.Forslag, l.Hull);
}

public sealed record KjedeTjenesteDto(
    Guid Id, string Tittel, string? Beskrivelse, string? Type, string? Tjenesteomrade, IReadOnlyList<string> Malgruppe, string? Godkjenning,
    string? OppdagelsesKilde, string? GjelderForvaltningsniva, IReadOnlyList<KjedeHjemmel> Hjemler, IReadOnlyList<KjedePremiss> Premisser,
    IReadOnlyList<string> KjenteHull, string Kunnskapsstatus, Guid? SvakestePremissId, bool Forslag, bool? Yter,
    IReadOnlyList<KjedeLostDto> Lost, IReadOnlyList<Guid> Instanser, IReadOnlyList<KjedeSkjema> LokaleSkjema, IReadOnlyList<KjedeUtelatt> Utelatt,
    TjenesteUri? StabilUri = null)
{
    // [ENDRET, URI-en i appen 2027-01-02, docs/43 §7] Tjenestene i kjeden er masterne; StabilUri er URI-en fra registeret, eller null.
    public static KjedeTjenesteDto Fra(KjedeTjenesteRad t) => new(
        t.Id, t.Tittel, t.Beskrivelse, t.Type, t.Tjenesteomrade, t.Malgruppe, t.Godkjenning, t.OppdagelsesKilde, t.GjelderForvaltningsniva,
        t.Hjemler, t.Premisser, t.KjenteHull, t.Kunnskapsstatus, t.SvakestePremissId, t.Forslag, t.Yter, t.Lost.Select(KjedeLostDto.Fra).ToList(),
        t.Instanser, t.LokaleSkjema, t.Utelatt, TjenesteUriRegister.Standard.ForKilde(t.OppdagelsesKilde));
}

public sealed record VirksomhetTilhorighetDto(
    StrukturnodeDto Aktor, OmradeVisning? Territorium, Guid? TerritoriekantId, string? Hull,
    IReadOnlyList<TilhorighetSvarDto> Svar, IReadOnlyList<TilhorighetKandidatDto> Klasser, IReadOnlyList<StrukturkantDto> Premisser)
{
    public static VirksomhetTilhorighetDto Fra(VirksomhetTilhorighet t) => new(
        StrukturnodeDto.FraVisning(t.Aktor), t.Territorium, t.TerritoriekantId, t.Hull,
        t.Svar.Select(s => new TilhorighetSvarDto(s.Rubrikk, s.Status, s.Kandidater.Select(TilhorighetKandidatDto.Fra).ToList(), s.Hull)).ToList(),
        t.Klasser.Select(TilhorighetKandidatDto.Fra).ToList(),
        t.Premisser.Select(StrukturkantDto.FraVisning).ToList());
}

/// <summary>[Ny, issue #418] Svaret på GET /api/virksomheter/{id}/kompetanse-via-klasse — se <see cref="KompetanseViaKlasseTjeneste"/>.</summary>
public sealed record KompetanseViaKlasseDto(
    StrukturnodeDto Aktor, IReadOnlyList<KompetanseViaKlasseTreffDto> Treff, IReadOnlyList<StrukturkantDto> Premisser, IReadOnlyList<string> Hull)
{
    public static KompetanseViaKlasseDto Fra(KompetanseViaKlasse k) => new(StrukturnodeDto.FraVisning(k.Aktor),
        k.Treff.Select(t => new KompetanseViaKlasseTreffDto(StrukturkantDto.FraVisning(t.Kant), t.Retning,
            t.Via.Select(StrukturnodeDto.FraVisning).ToList(), t.Kunnskapsstatus, t.Premisser, t.SvakestePremissId, t.SvakestePremissStatus,
            t.Forslag)).ToList(),
        k.Premisser.Select(StrukturkantDto.FraVisning).ToList(), k.Hull);
}

/// <summary>[Ny, issue #418] Ett treff: K-kanten, retningen (har | overfor), klassene/rollene i veien, og statusen etter svakeste premiss.</summary>
public sealed record KompetanseViaKlasseTreffDto(
    StrukturkantDto Kant, string Retning, IReadOnlyList<StrukturnodeDto> Via, string Kunnskapsstatus, IReadOnlyList<Guid> Premisser,
    Guid? SvakestePremissId, string? SvakestePremissStatus, bool Forslag);

/// <summary>[Ny, issue #390 AK 1] Én rubrikk: entydig | ikke_entydig | flere | mangler (med hull).</summary>
public sealed record TilhorighetSvarDto(string Rubrikk, string Status, IReadOnlyList<TilhorighetKandidatDto> Kandidater, string? Hull);

/// <summary>[Ny, issue #390 AK 1] Ett svar med premissene og det svakeste premisset (docs/33 §4.6).</summary>
public sealed record TilhorighetKandidatDto(
    StrukturnodeDto Node, bool Avledet, string? Kunnskapsstatus, IReadOnlyList<Guid> Premisser,
    Guid? SvakestePremissId, string? SvakestePremissStatus, bool Forslag)
{
    public static TilhorighetKandidatDto Fra(TilhorighetKandidat k) => new(StrukturnodeDto.FraVisning(k.Node), k.Avledet, k.Kunnskapsstatus,
        k.Premisser, k.SvakestePremissId, k.SvakestePremissStatus, k.Forslag);
}

/// <summary>[Ny, issue #353 AC5] Svaret på GET /api/omrader/kommuner/{kommunenummer}/plikter — se
/// <see cref="OmradeOppslagTjeneste.PlikterForKommunenummerAsync"/>. <c>hull</c> er det oppslaget ikke kan avgjøre, i klartekst.</summary>
public sealed record KommunePlikterDto(
    OmradeVisning Kommune, StrukturnodeDto? Kommunevirksomhet, string? Type, IReadOnlyList<PliktTreffDto> Plikter, IReadOnlyList<string> Hull)
{
    public static KommunePlikterDto Fra(KommunePlikter p) => new(
        p.Kommune, p.Kommunevirksomhet is null ? null : StrukturnodeDto.FraVisning(p.Kommunevirksomhet), p.Typekode,
        p.Plikter.Select(t => new PliktTreffDto(StrukturkantDto.FraVisning(t.Kant), t.Retning, t.Grunnlag, t.GrunnlagHull,
            new PliktMotpartDto(t.Motpart.Status,
                t.Motpart.Kandidater.Select((navn, i) => new TilhorighetskandidatDto(t.Motpart.Ider[i], navn, false)).ToList(),
                t.Motpart.Hull), t.Kunnskapsstatus, t.Premisser)).ToList(),
        p.Hull);
}

/// <summary>[Ny, issue #355 AC4] «Hvem er ankeinstans for X?» — avledet via område (se <c>OmradeOppslagTjeneste.AnkeinstansAsync</c>).
/// <c>status</c> = entydig | ikke_entydig | mangler (ved flere velges ingen); <c>kanter</c> = K overprøving/anke-kantene som gjelder
/// domstolen, med grunnlaget og instansen per kant; <c>omrader</c> = domstolens områder paret ble regnet ut fra.</summary>
public sealed record AnkeinstansDto(
    StrukturnodeDto Domstol, string Status, IReadOnlyList<TilhorighetskandidatDto> Kandidater, IReadOnlyList<AnkeinstansKantDto> Kanter,
    IReadOnlyList<OmradeVisning> Omrader, IReadOnlyList<string> Hull,
    // [Ny, issue #367 AC7] Svaret er alltid avledet (regnes ut, lagres ikke), med id-ene til kantene det bygger på.
    string Kunnskapsstatus, IReadOnlyList<Guid> Premisser)
{
    public static AnkeinstansDto Fra(AnkeinstansSvar s) => new(
        StrukturnodeDto.FraVisning(s.Domstol), s.Status,
        s.Kandidater.Select((navn, i) => new TilhorighetskandidatDto(s.Ider[i], navn, s.Forslag[i])).ToList(),
        s.Kanter.Select(t => new AnkeinstansKantDto(StrukturkantDto.FraVisning(t.Kant), t.Grunnlag, t.GrunnlagHull,
            new PliktMotpartDto(t.Instans.Status,
                t.Instans.Kandidater.Select((navn, i) => new TilhorighetskandidatDto(t.Instans.Ider[i], navn, t.Forslag)).ToList(),
                t.Instans.Hull), t.Premisser)).ToList(),
        s.Omrader, s.Hull, s.Kunnskapsstatus, s.Premisser);
}

/// <summary>[Ny, issue #355] Én anke-kant sett fra domstolen: <c>grunnlag</c> = direkte | medlem_av | klasse_uten_registrert_medlemskap.</summary>
public sealed record AnkeinstansKantDto(StrukturkantDto Kant, string Grunnlag, string? GrunnlagHull, PliktMotpartDto Instans,
    IReadOnlyList<Guid> Premisser); // [Ny, issue #367 AC7]

/// <summary>[Ny, issue #353] Én plikt sett fra kommunen: <c>grunnlag</c> = direkte | medlem_av | klasse_uten_registrert_medlemskap (for kommunens ende).</summary>
/// [ENDRET, #353-retting] <c>retning</c> = kommunen_skal | overfor_kommunen (kommunen er fra- eller til-siden).
/// [ENDRET, issue #367 AC7] <c>kunnskapsstatus</c> = avledet når svaret bygger på mer enn den lagrede plikten, med <c>premisser</c>.
public sealed record PliktTreffDto(StrukturkantDto Kant, string Retning, string Grunnlag, string? GrunnlagHull, PliktMotpartDto Motpart,
    string? Kunnskapsstatus, IReadOnlyList<Guid> Premisser);

/// <summary>[Ny, issue #353] <c>status</c> = konkret | entydig | ikke_entydig | mangler | ikke_angitt; <c>hull</c> sier hvorfor.</summary>
public sealed record PliktMotpartDto(string Status, IReadOnlyList<TilhorighetskandidatDto> Kandidater, string? Hull);

/// <summary>[Ny, issue #312] Én rubrikk: <c>status</c> = entydig | ikke_entydig | mangler (ved flere velges ingen).</summary>
public sealed record TilhorighetsrubrikkDto(string Rubrikk, string Status, IReadOnlyList<TilhorighetskandidatDto> Kandidater);

/// <summary>[Ny, issue #312] Id er virksomhetens id for aktør-rubrikker, områdets begrep-id for område-rubrikker.</summary>
public sealed record TilhorighetskandidatDto(Guid Id, string Navn, bool Forslag);

/// <summary>Forespørsel for POST/PUT /api/begreper.</summary>
public sealed record BegrepRequest(
    string Term, string Definisjon, string? LovreferanseEid, IReadOnlyList<string>? GjelderFor,
    Guid? KodelisteReferanseId, string? SkosUrl, string Begrepstype);

/// <summary>Ett treff for GET /api/begreper/{id}/brukt-i-rettskilder — se
/// <see cref="BegrepBruktIRettskilderTjeneste"/> for det ekte reverse-oppslaget dette speiler.</summary>
public sealed record BegrepBruktIRettskildeDto(Guid RettskildeId, string NodeEid, string RettskildeTittel, string Snippet)
{
    public static BegrepBruktIRettskildeDto FraTreff(BegrepBruktIRettskildeTreff t) =>
        new(t.RettskildeId, t.NodeEid, t.RettskildeTittel, t.Snippet);
}

/// <summary>Ett treff for GET /api/begreper/{id}/taggede-forekomster — EKTE, taggkoblede forekomster
/// (<see cref="TekstTaggEntitet.RefId"/> == begrepets id), til forskjell fra <see cref="BegrepBruktIRettskildeDto"/>
/// sitt rå fulltekstsøk. Se <see cref="TekstTaggTjeneste.ListerForRefIdAsync"/>.</summary>
public sealed record BegrepTaggetForekomstDto(
    Guid TaggId, Guid RettskildeId, string NodeEid, string RettskildeTittel,
    string QuotePrefix, string QuoteExact, string QuoteSuffix)
{
    public static BegrepTaggetForekomstDto FraTagg(TekstTaggMedRettskildeTittel t) => new(
        t.Tagg.Id, t.Tagg.RettskildeId, t.Tagg.NodeEid, t.RettskildeTittel,
        t.Tagg.QuotePrefix, t.Tagg.QuoteExact, t.Tagg.QuoteSuffix);
}

/// <summary>[Ny, #212, 2026-09-10] Ett foreslått («definert likt som»-kandidat-)par for kandidatkøen
/// GET /api/begrep-definisjon-relasjoner — bærer BEGGE de underliggende forekomstene join'et inn (se
/// <see cref="BegrepDefinisjonRelasjonTjeneste.ListerMedForekomsterAsync"/>) slik at klienten kan vise
/// ordlyden fra begge rettskilder uten et ekstra kall per rad (AC2/AC3: «ingen ugjennomsiktig score
/// alene»).</summary>
public sealed record BegrepDefinisjonRelasjonKandidatDto(
    Guid Id, string NormalisertDefinisjon, string Status,
    string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? BehandletAv, DateTimeOffset? BehandletTidspunkt,
    BegrepsforekomstDto Fra, BegrepsforekomstDto Til)
{
    public static BegrepDefinisjonRelasjonKandidatDto FraEntitet(
        BegrepDefinisjonRelasjonKandidatEntitet k, BegrepsforekomstEntitet fra, BegrepsforekomstEntitet til) => new(
        k.Id, k.NormalisertDefinisjon, k.Status, k.OpprettetAv, k.OpprettetTidspunkt, k.BehandletAv, k.BehandletTidspunkt,
        BegrepsforekomstDto.FraEntitet(fra), BegrepsforekomstDto.FraEntitet(til));
}

public sealed record BegrepDefinisjonRelasjonSveipResultatDto(int AntallGrupperFunnet, int AntallNyeKandidater);

/// <summary>[Ny, #212, 2026-09-10] Én bekreftet relasjon vist FRA et gitt begrep (BegrepDetalj, AC5 —
/// «også definert i N andre rettskilder»). Bærer det RELATERTE begrepets egne, allerede kjente felt
/// (Term/LovreferanseEid/VirksomhetId) — klienten lenker til paragrafen med samme
/// <c>finnRettskildeForEid</c>/<c>rettskildeLenke</c>-mekanisme siden alt allerede bruker for
/// <c>begrep.lovreferanseEid</c>, ikke en ny lenke-mekanisme.</summary>
public sealed record BegrepDefinisjonRelasjonDto(
    Guid RelatertBegrepId, string RelatertTerm, string? RelatertLovreferanseEid, Guid? RelatertVirksomhetId, string Kilde)
{
    public static BegrepDefinisjonRelasjonDto FraEntitet(BegrepDefinisjonRelasjonEntitet r, BegrepEntitet relatert) => new(
        relatert.Id, relatert.Term, relatert.LovreferanseEid, relatert.VirksomhetId, r.Kilde);
}

// ---------- Virksomhetskatalog og gruppemodell (docs/20) ----------

public sealed record SettForvaltningsnivaRequest(string? Forvaltningsniva);

/// <summary>
/// [Ny, 2026-08-29, docs/13-backlog.md §9] Ett Brreg-søketreff — nok til å vise i en velgerliste og
/// avgjøre om det allerede finnes i katalogen (frontend sjekker mot allerede lastet
/// <see cref="VirksomhetDto"/>-liste på <see cref="Organisasjonsnummer"/>).
/// </summary>
public sealed record BrregEnhetDto(
    string Organisasjonsnummer, string Navn, string? OrganisasjonsformKode, string? OrganisasjonsformBeskrivelse,
    string? Poststed, bool ErAktiv)
{
    public static BrregEnhetDto FraBrregEnhet(BrregEnhet e) => new(
        e.Organisasjonsnummer, e.Navn, e.Organisasjonsform?.Kode, e.Organisasjonsform?.Beskrivelse,
        e.Forretningsadresse?.Poststed, e.ErAktiv);
}

public sealed record OpprettVirksomhetFraBrregRequest(string Organisasjonsnummer);

/// <summary>
/// [Ny, 2026-08-30, brukertilbakemelding] Opprett en virksomhet med KUN navn — ingen org.nummer.
/// Dekker reelle juridiske aktører/underorganer som ikke har (eller ikke bør ha) sin egen Brreg-
/// registrering, f.eks. Kystvakten (del av Forsvaret) — <see cref="OverordnetEnhetId"/> lar en slik
/// virksomhet knyttes til en allerede eksisterende virksomhet i katalogen, samme felt som Brreg-
/// berikelse ellers fyller automatisk (docs/20 §2.1), her satt manuelt siden Brreg ikke har dataen.
/// </summary>
/// <param name="Grunnlag">[Ny, issue #386] Valgfritt: navnet registreres som gjeldende navneform med dette grunnlaget og denne statusen
/// (<see cref="AktoridentitetTjeneste.RegistrerNavnetSomGjeldendeAsync"/>). Uten: som før.</param>
/// <param name="NavnFraNavnekandidatId">[Ny, issue #386] Navnet kommer fra denne navnekandidaten: hjemmelen er da noden der navnet står
/// (kandidatens rettskilde og eId), ikke bestemmelsen i <c>Grunnlag</c>. Bare når grunnlaget er hjemmel.</param>
public sealed record OpprettVirksomhetRequest(string Navn, Guid? OverordnetEnhetId,
    UtsagnsgrunnlagRequest? Grunnlag = null, Guid? NavnFraNavnekandidatId = null);

/// <param name="Navneformgrunn">
/// [Ny, navneformgrunn-runden, 2026-09-07] Hvorfor navneformen peker på denne virksomheten —
/// `'gjeldende'`/`'utgatt'`/`'kortform'`/`'feilskriving'`, eller utelatt/null for uspesifisert. Se
/// <see cref="BegrepEntitet.Navneformgrunn"/>. Valgfri: eksisterende klienter som ikke sender feltet
/// får NULL, uendret oppførsel.
/// </param>
public sealed record VirksomhetsbegrepRequest(Guid VirksomhetId, string Term, string? SkosUrl, string? Navneformgrunn);

/// <summary>[Ny, 2026-09-09] Kropp for POST /api/virksomhetsbegrep/{id}/navneformgrunn. Null = uspesifisert.</summary>
public sealed record SettNavneformgrunnRequest(string? Navneformgrunn);
/// <param name="LovkildeId">
/// [ENDRET, issue #298] Nå nullbar: `null` oppretter et FAST, nasjonalt gruppebegrep (ingen lov å
/// scope mot — identiteten er da kun <paramref name="Term"/>, se
/// <see cref="VirksomhetsbegrepTjeneste.OpprettGruppebegrepAsync"/>). Satt gir uendret oppførsel
/// (lovspesifikt gruppebegrep).
/// </param>
/// <param name="Nodetype">[Ny, issue #310] klasse|rolle|omrade|organ — påkrevd (validert i endepunktet, så
/// en manglende verdi gir en lesbar 400 i stedet for en modellbindingsfeil).</param>
public sealed record GruppebegrepRequest(Guid? LovkildeId, string Term, string? Nodetype = null,
    // [Ny, issue #418] Valgfritt: hjemmelsstedet og utsagnsstatusen (kunnskapsstatus, begrunnelse, godkjenning = forslag, oppdagelseskilde).
    string? LovreferanseEid = null, string? Kunnskapsstatus = null, string? Begrunnelse = null, string? Godkjenning = null,
    string? OppdagelsesKilde = null);

/// <summary>[Ny, issue #310] <c>PUT /api/gruppebegrep/{id}/nodetype</c>.</summary>
public sealed record SettNodetypeRequest(string Nodetype);

/// <summary>[Ny, issue #310] <c>PUT /api/virksomheter/{id}/aktortype</c> — NULL = tilbake til uavklart.</summary>
/// [ENDRET, issue #353] + <c>Ordningstype</c> (trygdeordning|fond|tilskuddsordning) — bare sammen med aktørtypen <c>ordning</c>;
/// null = ikke angitt. Settes en annen aktørtype, nullstilles ordningstypen (den finnes bare på en ordning).
public sealed record SettAktortypeRequest(string? Aktortype, string? Ordningstype = null);

public sealed record ParagrafspennParDto(string FraEid, string? TilEid);

// [FJERNET, issue #311] MyndighetstildelingRequest — opprett via POST /api/strukturkanter (M/I).

/// <summary>
/// [ENDRET, issue #311] TYNN LESEFASADE: samme JSON-form som før #311, nå bygget fra en M-/I-kant
/// (virksomhet → begrep). Beholdt fordi nettside-eksporten (<c>nettside/tools/eksporter-data.ps1</c>, Johanns
/// domene) leser <c>/api/virksomheter/{id}/myndighetstildelinger</c> og <c>/api/gruppebegrep/{id}/tildelinger</c>
/// — skriptet skal fortsatt virke uendret. Ny kode skal lese <see cref="StrukturkantDto"/>. Kanter uten
/// korpus-hjemmel (kilde utenfor korpus) har ingen plass her og utelates av fasaden.
/// </summary>
public sealed record MyndighetstildelingDto(
    Guid Id, Guid GruppeBegrepId, Guid VirksomhetId, Guid HjemmelRettskildeId,
    IReadOnlyList<ParagrafspennParDto> Paragrafspenn, string? Vilkaar,
    DateOnly? GyldigFra, DateOnly? GyldigTil, string Status)
{
    public static MyndighetstildelingDto FraKant(StrukturkantEntitet k) => new(
        k.Id, k.TilBegrepId!.Value, k.FraVirksomhetId!.Value, k.HjemmelRettskildeId!.Value,
        FasadeSpenn(k), k.AvgrensningTekst, k.GyldigFra, k.GyldigTil, k.Status);

    /// <summary>
    /// [Ny, issue #341] Fasadens <c>paragrafspenn</c> er HJEMMELSSTEDET — det nettsiden leser den som
    /// (<c>nettside/grupper/index.html</c>, <c>hjemmelLabel(…, paragrafspenn)</c>), og det de 19 lokale radene hadde der før
    /// #341 flyttet det til <c>hjemmel_eid</c>. Har kanten ingen hjemmel-eId, gis avgrensningen som før. Ny kode leser
    /// <see cref="StrukturkantDto"/>, som har begge hver for seg.
    /// </summary>
    internal static List<ParagrafspennParDto> FasadeSpenn(StrukturkantEntitet k) => k.HjemmelEid is { } eid
        ? [new ParagrafspennParDto(eid, null)]
        : StrukturkantTjeneste.LesParagrafspenn(k).Select(p => new ParagrafspennParDto(p.FraEid, p.TilEid)).ToList();

    public static bool KanVises(StrukturkantEntitet k) =>
        (k.Kategori == Strukturkanter.Medlemskap || k.Kategori == Strukturkanter.Rolleinnehav)
        && k.FraVirksomhetId is not null && k.TilBegrepId is not null && k.HjemmelRettskildeId is not null;
}

// [Ny, navneform-kjede-runden, 2026-09-08] «Where used» for én virksomhet, se
// VirksomhetWhereUsedTjeneste. Flat form per forekomst (navneformens felt gjentas) etter samme
// minimalitetsprinsipp som RettskildeHjemmelRelasjonDto — klienten grupperer selv på navneformId.
// StartOffset/EndOffset er RADENS IDENTITET, ikke pynt: samme navneform kan være tagget to steder i
// samme ledd, og da er (navneform, rettskilde, node) ikke unikt — se «Én rad per FOREKOMST»-avsnittet
// i VirksomhetWhereUsedTjeneste.
public sealed record VirksomhetNavneformForekomstDto(
    Guid NavneformId, string Term, string? Navneformgrunn,
    Guid RettskildeId, string RettskildeTittel, string NodeEid, string QuoteExact,
    int StartOffset, int EndOffset);

/// <summary>Én myndighetstildeling med GRUPPEBEGREPET navngitt — nøklet på tildelingens egen id, slik
/// at klienten kan slå gruppenavnet inn i den myndighetstildelings-tabellen den allerede viser.</summary>
public sealed record VirksomhetGruppetildelingDto(Guid TildelingId, Guid GruppeBegrepId, string GruppeTerm, string? GruppeBegrepskategori);

public sealed record VirksomhetWhereUsedDto(
    IReadOnlyList<VirksomhetNavneformForekomstDto> NavneformForekomster,
    IReadOnlyList<VirksomhetGruppetildelingDto> Gruppetildelinger)
{
    public static VirksomhetWhereUsedDto FraResultat(VirksomhetWhereUsedTjeneste.Resultat r) => new(
        r.NavneformForekomster
            .Select(f => new VirksomhetNavneformForekomstDto(
                f.NavneformId, f.Term, f.Navneformgrunn, f.RettskildeId, f.RettskildeTittel, f.NodeEid, f.QuoteExact,
                f.StartOffset, f.EndOffset))
            .ToList(),
        r.Gruppetildelinger
            .Select(g => new VirksomhetGruppetildelingDto(g.TildelingId, g.GruppeBegrepId, g.GruppeTerm, g.GruppeBegrepskategori))
            .ToList());
}

// [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] «Gruppe av gruppe» — se
// GruppeMedlemskapEntitet. Formen speiler MyndighetstildelingRequest/-Dto over, som er den
// tilsvarende kanten ned til en konkret virksomhet.
// [FJERNET, issue #311] GruppeMedlemskapRequest — opprett via POST /api/strukturkanter (M, begrep → begrep).

/// <summary>[ENDRET, issue #311] TYNN LESEFASADE for nettside-eksporten — samme begrunnelse som
/// <see cref="MyndighetstildelingDto"/>. Bygget fra en M-kant begrep → begrep (fra = underordnet,
/// til = overordnet).</summary>
public sealed record GruppeMedlemskapDto(
    Guid Id, Guid OverordnetGruppeBegrepId, Guid UnderordnetGruppeBegrepId, Guid HjemmelRettskildeId,
    IReadOnlyList<ParagrafspennParDto> Paragrafspenn, DateOnly? GyldigFra, DateOnly? GyldigTil, string Status)
{
    public static GruppeMedlemskapDto FraKant(StrukturkantEntitet k) => new(
        k.Id, k.TilBegrepId!.Value, k.FraBegrepId!.Value, k.HjemmelRettskildeId!.Value,
        MyndighetstildelingDto.FasadeSpenn(k), // [ENDRET, #341] hjemmelsstedet, se MyndighetstildelingDto.FasadeSpenn
        k.GyldigFra, k.GyldigTil, k.Status);

    public static bool KanVises(StrukturkantEntitet k) =>
        k.Kategori == Strukturkanter.Medlemskap && k.FraBegrepId is not null && k.TilBegrepId is not null
        && k.HjemmelRettskildeId is not null;
}

public sealed record VirksomhetKandidatRequest(Guid VirksomhetId, Guid RettskildeId, string NodeEid, int StartOffset, int EndOffset);

public sealed record VirksomhetKandidatDto(
    Guid Id, Guid VirksomhetId, Guid RettskildeId, string NodeEid, int StartOffset, int EndOffset, string Status,
    string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? BehandletAv, DateTimeOffset? BehandletTidspunkt)
{
    public static VirksomhetKandidatDto FraEntitet(VirksomhetKandidatEntitet k) => new(
        k.Id, k.VirksomhetId, k.RettskildeId, k.NodeEid, k.StartOffset, k.EndOffset, k.Status,
        k.OpprettetAv, k.OpprettetTidspunkt, k.BehandletAv, k.BehandletTidspunkt);
}

/// <summary>Sveip-trigger (kravspek §4.2 pkt. 1) — søker gjennom alle rettskilder etter virksomhetens navneformer.</summary>
public sealed record SveipVirksomhetKandidaterRequest(Guid VirksomhetId);

public sealed record SveipVirksomhetKandidaterResultatDto(int AntallTreffFunnet, int AntallNyeKandidater);

/// <summary>Massegodkjenning/-avvisning (kravspek §4.2 pkt. 4) — server-side batch, ikke N separate kall.
/// Per-rad-feilhåndtering: én ugyldig id stopper ikke resten av batchen.</summary>
public sealed record VirksomhetKandidatBatchRequest(IReadOnlyList<Guid> Ider);

public sealed record VirksomhetKandidatBatchRadDto(Guid Id, bool Ok, string? Feil, VirksomhetKandidatDto? Resultat);

public sealed record VirksomhetKandidatBatchResultatDto(IReadOnlyList<VirksomhetKandidatBatchRadDto> Rader);

/// <summary>Resultat av <c>DELETE /api/virksomhet-kandidater</c> (massehardsletting) — kun 'Avvist'-rader
/// telles/slettes, se <see cref="VirksomhetKandidatTjeneste.HardslettAlleAvvisteAsync"/>. Lar klienten
/// bekrefte at det faktiske antallet stemte med det som ble varslet i bekreftelsesdialogen FØR kallet.</summary>
public sealed record HardslettVirksomhetKandidaterResultatDto(int AntallSlettet);

// ---------- Navnekandidater — oppdagelse av egennavn/juridiske aktører (docs/13-backlog.md §9) ----------

public sealed record NavnekandidatDto(
    Guid Id, string ForeslattTekst, string Kategori, Guid RettskildeId, string NodeEid, int StartOffset, int EndOffset,
    string Status, string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? BehandletAv, DateTimeOffset? BehandletTidspunkt,
    // [Ny, docs/31-navneform-berikelse-snl-ssr-spesifikasjon.md] OppdagelsesKilde = null for de
    // opprinnelige mønstrene. Berikelse-feltene (Snl*/Ssr*) er IKKE lagret på selve kandidatraden (se
    // NavnekandidatEntitet.OppdagelsesKilde sin kommentar for hvorfor — kun cache-tabellen er ny) —
    // NavnekandidaterEndepunktMapper.MedBerikelse under slår dem opp fra
    // EksternNavneoppslagCacheEntitet PÅ LESETIDSPUNKTET, ved ForeslattTekst som oppslagsterm.
    string? OppdagelsesKilde,
    string? SnlUrl, IReadOnlyList<string>? SnlAlias, string? SnlOrganisasjonsnummer,
    bool? SsrBekreftetStedsnavn, string? SsrObjektType,
    // [Ny, konfidens-runden, 2026-09-09] 'hoy'/'lav'/null — se NavnekandidatEntitet.Konfidens.
    // Erstatter automatisk avvisning: raden venter uansett, konfidensen sier hvor godt bekreftet
    // treffet er, og KonfidensGrunn sier hvorfor.
    string? Konfidens, string? KonfidensGrunn)
{
    public static NavnekandidatDto FraEntitet(NavnekandidatEntitet k) => new(
        k.Id, k.ForeslattTekst, k.Kategori, k.RettskildeId, k.NodeEid, k.StartOffset, k.EndOffset, k.Status,
        k.OpprettetAv, k.OpprettetTidspunkt, k.BehandletAv, k.BehandletTidspunkt, k.OppdagelsesKilde,
        null, null, null, null, null, k.Konfidens, k.KonfidensGrunn);
}

/// <summary>
/// [Ny, navnekandidat-wizard-runden, 2026-09-07] Forespørsel for PATCH /api/navnekandidater/{id}.
/// Begge felt er valgfrie — <c>null</c> betyr «la stå uendret», ikke «sett til null» (raden har ingen
/// nullbare varianter av disse to feltene, så det er ingen tvetydighet å løse).
/// </summary>
public sealed record OppdaterNavnekandidatRequest(string? ForeslattTekst, string? Kategori);

/// <summary>[Ny, navnekandidat-wizard-runden, 2026-09-07] Forespørsel for
/// POST /api/navnekandidater/{id}/kobl-til-virksomhet. <c>Navneformgrunn</c> er valgfri (null =
/// uspesifisert) — se <see cref="BegrepEntitet.Navneformgrunn"/>.</summary>
public sealed record KoblNavnekandidatTilVirksomhetRequest(Guid VirksomhetId, string? Navneformgrunn,
    // [Ny, issue #385 AC6–AC10] Veiviserens grunnlag og status, og aktørtypen fra steg 2. Valgfrie (uten dem: som før).
    UtsagnsgrunnlagRequest? Grunnlag = null, string? Aktortype = null, string? Ordningstype = null,
    bool NyAktorMedBareNavn = false)
{
    public Veivisergrunnlag? Veiviser() => UtsagnsgrunnlagRequest.Veiviser(Grunnlag, Aktortype, Ordningstype, NyAktorMedBareNavn);
}

/// <summary>
/// [Ny, issue #385 AC8–AC10] Veiviserens to nye steg som ett objekt: «Hva bygger dette på?» (<c>grunnlag</c> = hjemmel | kilde | mangler) og
/// «Hvor sikkert er det?» (kunnskapsstatus, godkjenning faglig_vurdert | godkjent, begrunnelse). Se <see cref="Utsagnsgrunnlag"/> for reglene.
/// </summary>
public sealed record UtsagnsgrunnlagRequest(
    string Grunnlag, Guid? HjemmelRettskildeId, string? HjemmelEid,
    string? KildeTekst, string? KildeType, string? KildeDokumentasjon, List<string>? KildeLenker,
    string? Kunnskapsstatus, string Godkjenning, string? Begrunnelse, List<string>? Tolkningsargumenter)
{
    public Utsagnsgrunnlag TilGrunnlag() => new()
    {
        Grunnlag = Grunnlag, HjemmelRettskildeId = HjemmelRettskildeId, HjemmelEid = HjemmelEid,
        KildeTekst = string.IsNullOrWhiteSpace(KildeTekst) ? null : KildeTekst, KildeType = KildeType, KildeDokumentasjon = KildeDokumentasjon,
        KildeLenker = KildeLenker, Kunnskapsstatus = Kunnskapsstatus, Godkjenning = Godkjenning, Begrunnelse = Begrunnelse,
        Tolkningsargumenter = Tolkningsargumenter,
    };

    /// <summary>Null når verken grunnlag eller aktørtype er sendt. En aktørtype krever et grunnlag (CLAUDE.md §8: ingen type uten kilde).</summary>
    public static Veivisergrunnlag? Veiviser(UtsagnsgrunnlagRequest? g, string? aktortype, string? ordningstype, bool nyAktorMedBareNavn = false)
    {
        if (g is null && aktortype is null) return null;
        if (g is null) throw new ArgumentException("En aktørtype må ha et grunnlag («Hva bygger dette på?») og en status («Hvor sikkert er det?»).");
        return new Veivisergrunnlag(g.TilGrunnlag(), aktortype, ordningstype, nyAktorMedBareNavn);
    }
}

/// <summary>[Ny, issue #385 AC7] «Ikke en aktør» — avvisning med begrunnelse.</summary>
public sealed record AvvisNavnekandidatRequest(string? Begrunnelse);

/// <summary>[Ny, issue #385] Avvisning av et forslag (navneform eller aktørtype) — valgfri begrunnelse.</summary>
public sealed record AvvisForslagRequest(string? Begrunnelse);

/// <summary>[Ny, issue #385 AC4] Et forslag til aktørtype fra aktørsiden, med grunnlag og status.</summary>
public sealed record AktortypeUtsagnRequest(string Aktortype, string? Ordningstype, UtsagnsgrunnlagRequest Grunnlag);

/// <summary>[Ny, issue #385 AC4] Aktørtype som modellutsagn.</summary>
public sealed record AktortypeUtsagnDto(
    Guid Id, Guid VirksomhetId, string Aktortype, string? Ordningstype, Guid? HjemmelRettskildeId, string? HjemmelEid,
    string? KildeUtenforKorpusTekst, string? KildeUtenforKorpusType, string? KildeUtenforKorpusDokumentasjon, IReadOnlyList<string>? KildeUtenforKorpusLenker,
    string? Kunnskapsstatus, string? Begrunnelse, IReadOnlyList<string>? Tolkningsargumenter, string Status, string OppdagelsesKilde,
    string? AvvisningBegrunnelse, string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? SistEndretAv, DateTimeOffset? SistEndretTidspunkt)
{
    public static AktortypeUtsagnDto FraEntitet(AktortypeUtsagnEntitet a) => new(
        a.Id, a.VirksomhetId, a.Aktortype, a.Ordningstype, a.HjemmelRettskildeId, a.HjemmelEid, a.KildeUtenforKorpusTekst,
        a.KildeUtenforKorpusType, a.KildeUtenforKorpusDokumentasjon, a.KildeUtenforKorpusLenker, a.Kunnskapsstatus, a.Begrunnelse,
        a.Tolkningsargumenter, a.Status, a.OppdagelsesKilde, a.AvvisningBegrunnelse, a.OpprettetAv, a.OpprettetTidspunkt, a.SistEndretAv,
        a.SistEndretTidspunkt);
}

/// <summary>
/// [Ny, navnekandidat-wizard-runden, 2026-09-07] Svaret fra
/// POST /api/navnekandidater/{id}/kobl-til-virksomhet — hele den lukkede kjeden, slik at wizardens
/// bekreftelsessteg kan vise HVA som faktisk skjedde uten et nytt oppslag.
/// </summary>
/// <param name="TaggId">
/// <c>null</c> når ingen tagg kunne opprettes (ukjent/uoppløsbart ansvarlig departement, eller en
/// tekstposisjon som ikke lenger stemmer). Klienten skal VISE dette som en begrensning, ikke skjule
/// det — navneformkoblingen lyktes uansett.
/// </param>
public sealed record NavnekandidatKoblingResultatDto(
    NavnekandidatDto Kandidat, BegrepDto Navneform, Guid? TaggId, Guid RettskildeId, string NodeEid,
    BegrepDto? GjeldendeNavneform = null, string? GjeldendeNavneformMerknad = null) // [Ny, issue #386]
{
    public static NavnekandidatKoblingResultatDto FraResultat(NavnekandidatKoblingResultat r) => new(
        NavnekandidatDto.FraEntitet(r.Kandidat), BegrepDto.FraEntitet(r.Navneform), r.TaggId,
        r.Kandidat.RettskildeId, r.NodeEid, r.GjeldendeNavneform?.Navneform is { } gn ? BegrepDto.FraEntitet(gn) : null, r.GjeldendeNavneform?.Merknad);
}

/// <summary>
/// [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] Wizardens nye vei: kandidaten peker på en
/// virksomhet SOM ER MEDLEM av et eksisterende gruppebegrep. Samme felt som
/// <see cref="KoblNavnekandidatTilVirksomhetRequest"/> pluss gruppen — hjemmelen sendes IKKE, den er
/// alltid kandidatens egen rettskilde (se
/// <see cref="NavnekandidatOppdagelseTjeneste.KoblTilGruppemedlemskapAsync"/>) og skal ikke kunne
/// settes til noe annet av en klient.
/// </summary>
public sealed record KoblNavnekandidatTilGruppemedlemskapRequest(
    Guid VirksomhetId, Guid GruppeBegrepId, string? Navneformgrunn,
    UtsagnsgrunnlagRequest? Grunnlag = null, string? Aktortype = null, string? Ordningstype = null,
    bool NyAktorMedBareNavn = false) // [Ny, issue #385]
{
    public Veivisergrunnlag? Veiviser() => UtsagnsgrunnlagRequest.Veiviser(Grunnlag, Aktortype, Ordningstype, NyAktorMedBareNavn);
}

/// <summary>
/// [Ny, gruppemedlemskap-runden, 2026-09-08] Som <see cref="NavnekandidatKoblingResultatDto"/>, pluss
/// medlemskapsraden — klienten trenger den for «dette skjedde»-oppsummeringen (docs/09 §15).
/// </summary>
/// <remarks>[ENDRET, issue #311] <c>Tildeling</c> er nå kanten (M, eller I for en rolle).</remarks>
public sealed record NavnekandidatGruppemedlemskapResultatDto(
    NavnekandidatDto Kandidat, BegrepDto Navneform, Guid? TaggId, Guid RettskildeId, string NodeEid,
    StrukturkantRadDto Tildeling,
    BegrepDto? GjeldendeNavneform = null, string? GjeldendeNavneformMerknad = null) // [Ny, issue #386]
{
    public static NavnekandidatGruppemedlemskapResultatDto FraResultat(NavnekandidatGruppemedlemskapResultat r) => new(
        NavnekandidatDto.FraEntitet(r.Kandidat), BegrepDto.FraEntitet(r.Navneform), r.TaggId,
        r.Kandidat.RettskildeId, r.NodeEid, StrukturkantRadDto.FraEntitet(r.Tildeling), r.GjeldendeNavneform?.Navneform is { } gn ? BegrepDto.FraEntitet(gn) : null, r.GjeldendeNavneform?.Merknad);
}

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC1-4] Forespørsel for den nye
/// manuelle inngangsdøren <c>POST /api/navnekandidater/manuell</c> — utløst av «Behandle som
/// organ/gruppe →» i <c>TagTekst</c>s tag-linje (<c>kind='begrep'</c>), IKKE av et sveip. Samme unike
/// nøkkel (RettskildeId, NodeEid, StartOffset) som sveipet bruker for GET-or-create, se
/// <see cref="NavnekandidatOppdagelseTjeneste.OpprettEllerFinnAsync"/>.
/// </summary>
public sealed record NavnekandidatManuellRequest(
    Guid RettskildeId, string NodeEid, int StartOffset, int EndOffset, string ForeslattTekst);

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC5/AC6] Forespørsel for
/// <c>POST /api/navnekandidater/{id}/kobl-til-myndighetstildeling</c>. <c>RolleBegrepId</c> er et
/// FRITT valgt gruppebegrep (en «rolle», f.eks. «forurensningsmyndighet») — til forskjell fra
/// <see cref="KoblNavnekandidatTilGruppemedlemskapRequest"/>s <c>GruppeBegrepId</c>, som er selve
/// gruppemedlem-sporets gruppe. Hjemmelen sendes IKKE — den er alltid kandidatens egen rettskilde,
/// samme konvensjon som gruppemedlemskaps-endepunktet.
/// </summary>
/// <param name="HjemmelEid">[Ny, issue #341] HVOR i kandidatens rettskilde rollen tildeles — null = kandidatens egen node.</param>
/// <param name="Paragrafspenn">[ENDRET, issue #341] Nå bare AVGRENSNINGEN: hvilke paragrafer rollen gjelder for (valgfri).
/// Før #341 var dette hjemmelsstedet, og det ble lagret som avgrensning (se Strukturkanter.KreverHjemmelsted).</param>
public sealed record KoblNavnekandidatTilMyndighetstildelingRequest(
    Guid VirksomhetId, Guid RolleBegrepId, string? HjemmelEid, IReadOnlyList<ParagrafspennParDto>? Paragrafspenn,
    string? Vilkaar, string? Navneformgrunn,
    UtsagnsgrunnlagRequest? Grunnlag = null, string? Aktortype = null, string? Ordningstype = null,
    bool NyAktorMedBareNavn = false) // [Ny, issue #385]
{
    public Veivisergrunnlag? Veiviser() => UtsagnsgrunnlagRequest.Veiviser(Grunnlag, Aktortype, Ordningstype, NyAktorMedBareNavn);
}

/// <summary>Som <see cref="NavnekandidatGruppemedlemskapResultatDto"/>, men <c>Tildeling</c> gjelder et
/// fritt valgt rollebegrep — se <see cref="NavnekandidatMyndighetstildelingResultat"/>.</summary>
public sealed record NavnekandidatMyndighetstildelingResultatDto(
    NavnekandidatDto Kandidat, BegrepDto Navneform, Guid? TaggId, Guid RettskildeId, string NodeEid,
    StrukturkantRadDto Tildeling,
    BegrepDto? GjeldendeNavneform = null, string? GjeldendeNavneformMerknad = null) // [Ny, issue #386]
{
    public static NavnekandidatMyndighetstildelingResultatDto FraResultat(NavnekandidatMyndighetstildelingResultat r) => new(
        NavnekandidatDto.FraEntitet(r.Kandidat), BegrepDto.FraEntitet(r.Navneform), r.TaggId,
        r.Kandidat.RettskildeId, r.NodeEid, StrukturkantRadDto.FraEntitet(r.Tildeling), r.GjeldendeNavneform?.Navneform is { } gn ? BegrepDto.FraEntitet(gn) : null, r.GjeldendeNavneform?.Merknad);
}

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC7/AC8] Forespørsel for
/// <c>POST /api/navnekandidater/{id}/kobl-til-relasjon</c>. <c>HjemletHer</c> = <c>true</c> betyr at
/// relasjonen faktisk fremgår av KANDIDATENS EGEN rettskilde/node (hjemmelen settes dit — sendes ikke
/// eksplisitt av klienten, samme «hjemmelen er ikke et valg»-konvensjon som gruppemedlemskap);
/// <c>false</c> betyr ingen formell hjemmel — kun <c>Kommentar</c> som fritekst, lagret som kantens kilde utenfor
/// korpus ([ENDRET, issue #311]; påkrevd når <c>HjemletHer</c> er false).
/// </summary>
public sealed record KoblNavnekandidatTilRelasjonRequest(
    Guid VirksomhetId, string? Navneformgrunn, Guid MotpartVirksomhetId, string RelasjonsType,
    bool HjemletHer, string? Kommentar,
    // [Ny, issue #311 / Johanns beslutning 2026-10-07] Begge påkrevd når HjemletHer er false.
    string? KildeUtenforKorpusType = null, string? KildeUtenforKorpusDokumentasjon = null,
    UtsagnsgrunnlagRequest? Grunnlag = null, string? Aktortype = null, string? Ordningstype = null,
    bool NyAktorMedBareNavn = false) // [Ny, issue #385]
{
    public Veivisergrunnlag? Veiviser() => UtsagnsgrunnlagRequest.Veiviser(Grunnlag, Aktortype, Ordningstype, NyAktorMedBareNavn);
}

// [FJERNET, issue #311] NavnekandidatRelasjonDto — erstattet av StrukturkantRadDto (R-kanten).

/// <summary>Som <see cref="NavnekandidatKoblingResultatDto"/>, pluss selve relasjonsraden.</summary>
public sealed record NavnekandidatRelasjonResultatDto(
    NavnekandidatDto Kandidat, BegrepDto Navneform, Guid? TaggId, Guid RettskildeId, string NodeEid,
    StrukturkantRadDto Relasjon,
    BegrepDto? GjeldendeNavneform = null, string? GjeldendeNavneformMerknad = null) // [Ny, issue #386]
{
    public static NavnekandidatRelasjonResultatDto FraResultat(NavnekandidatRelasjonResultat r) => new(
        NavnekandidatDto.FraEntitet(r.Kandidat), BegrepDto.FraEntitet(r.Navneform), r.TaggId,
        r.Kandidat.RettskildeId, r.NodeEid, StrukturkantRadDto.FraEntitet(r.Relasjon), r.GjeldendeNavneform?.Navneform is { } gn ? BegrepDto.FraEntitet(gn) : null, r.GjeldendeNavneform?.Merknad);
}

/// <summary>
/// [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC9] Forespørsel for
/// <c>POST /api/navnekandidater/{id}/kobl-til-gruppe-av-gruppe</c> — kun for <c>Kategori == "gruppe"</c>-
/// kandidater. Oppretter gruppebegrepet (samme mekanisme som <c>/godkjenn</c>) OG et
/// M-kant (<see cref="StrukturkantEntitet"/>; før #311 gruppemedlemskap) som gjør DET til medlem av <see cref="OverordnetGruppeBegrepId"/>,
/// hjemlet i kandidatens egen rettskilde — i én atomisk handling, fordi klienten ikke kjenner det nye
/// gruppebegrepets id før det er opprettet.
/// </summary>
/// <param name="Nodetype">[Ny, issue #310] klasse|rolle|omrade — påkrevd for en 'gruppe'-kandidat (uavklart type).</param>
public sealed record KoblNavnekandidatTilGruppeAvGruppeRequest(Guid OverordnetGruppeBegrepId, string? Nodetype = null);

public sealed record NavnekandidatGruppeAvGruppeResultatDto(
    NavnekandidatDto Kandidat, BegrepDto Gruppebegrep, StrukturkantRadDto Medlemskap)
{
    public static NavnekandidatGruppeAvGruppeResultatDto FraResultat(NavnekandidatGruppeAvGruppeResultat r) => new(
        NavnekandidatDto.FraEntitet(r.Kandidat), BegrepDto.FraEntitet(r.Gruppebegrep),
        StrukturkantRadDto.FraEntitet(r.Medlemskap));
}

/// <summary>
/// [Ny, issue #298 AC3] Resultat for <c>POST /api/navnekandidater/{id}/godkjenn-som-fast-gruppebegrep</c>.
/// </summary>
public sealed record NavnekandidatFastGruppebegrepResultatDto(
    NavnekandidatDto Kandidat, BegrepDto Gruppebegrep, bool VarNyttBegrep)
{
    public static NavnekandidatFastGruppebegrepResultatDto FraResultat(NavnekandidatFastGruppebegrepResultat r) => new(
        NavnekandidatDto.FraEntitet(r.Kandidat), BegrepDto.FraEntitet(r.Gruppebegrep), r.VarNyttBegrep);
}

public sealed record SveipNavnekandidaterRequest(Guid? RettskildeId);

/// <param name="UtenforAktorkoen">[Ny, issue #440] Treff aktørkøens ruting sendte et annet sted (per rute); de ble ikke navnekandidater.</param>
public sealed record SveipNavnekandidaterResultatDto(int AntallTreffFunnet, int AntallNyeKandidater, IReadOnlyDictionary<string, int> UtenforAktorkoen);

// ---------- KI-oppdagelse av virksomheter/grupper/roller/relasjoner (issue #285) ----------

/// <summary>Forespørsel for <c>POST /api/ki-oppdagelse/kjor</c> — kjøres én rettskilde om gangen internt
/// (se <see cref="VirksomhetOgGruppeKiOppdagelseTjeneste.KjorOppdagelseAsync"/>), men klienten kan sende
/// flere id-er i ett kall (samme «velg flere rettskilder»-UX som «Identifiser begrep»/«Identifiser
/// tjenester»).</summary>
public sealed record KiOppdagelseRequest(IReadOnlyList<Guid> RettskildeIder);

/// <summary>Ett behandlet KI-forslag — se <see cref="KiOppdagelseKandidatUtfall"/> for feltenes betydning.</summary>
/// <remarks>[ENDRET, issue #311] Id-feltene peker på strukturkanter — se <see cref="KiOppdagelseKandidatUtfall"/>.</remarks>
public sealed record KiOppdagelseKandidatUtfallDto(
    string Type, string Navn, string NodeEid,
    Guid? NavnekandidatId, string? NavnekandidatFeil,
    Guid? RolleKantId, string? RolleIkkeOpprettetGrunn,
    Guid? RelasjonKantId, string? RelasjonIkkeOpprettetGrunn,
    Guid? GruppeAvGruppeKantId, string? GruppeAvGruppeIkkeOpprettetGrunn, string? AktorkoRute)
{
    public static KiOppdagelseKandidatUtfallDto FraUtfall(KiOppdagelseKandidatUtfall u) => new(
        u.Type, u.Navn, u.NodeEid, u.NavnekandidatId, u.NavnekandidatFeil,
        u.RolleKantId, u.RolleIkkeOpprettetGrunn, u.RelasjonKantId, u.RelasjonIkkeOpprettetGrunn,
        u.GruppeAvGruppeKantId, u.GruppeAvGruppeIkkeOpprettetGrunn, u.AktorkoRute);
}

/// <summary>Samlet resultat for ALLE rettskilder oppgitt i én <see cref="KiOppdagelseRequest"/> — én
/// <see cref="KiOppdagelseResultat"/> per rettskilde-id, slått sammen til én kandidatliste + summerte
/// token-tall. Egen form (ikke <see cref="KjorForslagResponsDto{T}"/>): denne agenten kjøres flere
/// ganger internt (én gang per rettskilde-id, se <see cref="VirksomhetOgGruppeKiOppdagelseTjeneste.KjorOppdagelseAsync"/>),
/// så «tom-melding»-feltet kan ha flere verdier, ett per rettskilde, ikke bare ett.</summary>
public sealed record KiOppdagelseSamletResultatDto(
    IReadOnlyList<KiOppdagelseKandidatUtfallDto> Kandidater, int? InputTokens, int? OutputTokens, IReadOnlyList<string> Meldinger);

/// <summary>
/// Én rad i den samlede KI-forslag-køen for rolle-/relasjon-/gruppe-av-gruppe-forslag (issue #285 AC6 —
/// «vis disse i en egen fane/kø, IKKE blandet med menneske-opprettede rader uten markering»). Flat form
/// på tvers av de tre entitetstypene (<c>Type</c> skiller dem), slik at UI-et kan liste alle ventende
/// KI-forslag i ÉN tabell uten tre separate kall/seksjoner.
/// </summary>
/// <remarks>[ENDRET, issue #311] Alle rader er strukturkanter: <c>Type</c> er kategorien (R/K/M/O/A/G/I/T), og
/// godkjenn/avvis går til <c>/api/strukturkanter/{id}/godkjenn|avvis</c> uansett type.
/// <c>AiForslagVersjon</c> er kantens oppdagelseskilde (<c>ki:&lt;modell&gt;</c>/<c>monster:&lt;id&gt;</c>).</remarks>
public sealed record KiForslagKoRadDto(
    string Type, Guid Id, string Visningstekst, string? AiForslagVersjon);

/// <summary>
/// Massegodkjenning/-avvisning (samme testing-i-store-mengder-begrunnelse som
/// <see cref="VirksomhetKandidatBatchRequest"/> over — sveip kan legge svært mange kandidater i køen
/// samtidig). Egen, IKKE delt/generisk DTO-familie fremfor å gjenbruke VirksomhetKandidatBatch*-typene
/// på tvers av de to køene: formen er identisk, men <see cref="NavnekandidatBatchRadDto.Resultat"/> må
/// likevel være <see cref="NavnekandidatDto"/> (ikke <see cref="VirksomhetKandidatDto"/>) for at
/// klienten skal få riktig type tilbake — samme "egen, parallell type" -linje som NavnekandidatDto selv
/// allerede følger ved siden av VirksomhetKandidatDto, i stedet for å innføre en generisk
/// BatchRadDto&lt;T&gt; kun for disse to. <see cref="NavnekandidatBatchRequest"/> derimot ER strukturelt
/// identisk med VirksomhetKandidatBatchRequest (bare en id-liste) — holdt som egen type likevel, for at
/// navnet skal si hvilken kø den hører til i signaturer/generert klient-kode.
/// </summary>
public sealed record NavnekandidatBatchRequest(IReadOnlyList<Guid> Ider);

public sealed record NavnekandidatBatchRadDto(Guid Id, bool Ok, string? Feil, NavnekandidatDto? Resultat);

public sealed record NavnekandidatBatchResultatDto(IReadOnlyList<NavnekandidatBatchRadDto> Rader);

/// <summary>[Ny, 2026-08-30] Resultat av <c>DELETE /api/navnekandidater</c> (massesletting) —
/// <see cref="AntallSlettet"/> lar klienten bekrefte at det faktiske antallet stemte med det som ble
/// varslet i bekreftelsesdialogen FØR kallet (se NavnekandidaterListe.tsx).</summary>
public sealed record SlettNavnekandidaterResultatDto(int AntallSlettet);

/// <summary>
/// [Ny, «flytt Slett inn i massehandling-raden», 2026-09-02] Sletting av et PRESIST utvalg (avkryssede
/// rader), til forskjell fra <see cref="SlettNavnekandidaterResultatDto"/> sin filter-baserte
/// massesletting over. Samme "egen, parallell DTO-familie"-linje som
/// <see cref="TjenesteforslagSlettBatchRadDto"/>/<see cref="TjenesteforslagSlettBatchResultatDto"/>
/// (se den familiens kommentar) — enklere form enn <see cref="NavnekandidatBatchRadDto"/> (ingen
/// <c>Resultat</c>-felt, en slettet rad har ingen ny DTO å returnere). Gjenbruker
/// <see cref="NavnekandidatBatchRequest"/> for selve id-listen (strukturelt identisk behov).
/// </summary>
public sealed record NavnekandidatSlettBatchRadDto(Guid Id, bool Ok, string? Feil);

public sealed record NavnekandidatSlettBatchResultatDto(IReadOnlyList<NavnekandidatSlettBatchRadDto> Rader);

/// <summary>
/// [Ny, issue #299 AC3/AC4] «Behandle gruppen», virksomhet-sporet: SAMME valgte/opprettede
/// <paramref name="VirksomhetId"/> kobles til ALLE kandidatene i <paramref name="Ider"/> i ett kall —
/// speil av <see cref="KoblNavnekandidatTilVirksomhetRequest"/> (enkeltrad), men med en id-LISTE i
/// stedet for ett id i URL-en. Resultatet gjenbruker <see cref="NavnekandidatBatchResultatDto"/> (samme
/// per-rad ok/feil-form som de andre batch-endepunktene) — klienten trenger kun vite at raden lyktes,
/// ikke hele <see cref="NavnekandidatKoblingResultatDto"/> for hver av dem.
/// </summary>
/// <param name="Omkategoriser">
/// [Ny, etter Johanns nettlesertest] <c>true</c> = saksbehandleren har eksplisitt valgt «behandle alle som
/// virksomhet» for en gruppe med BLANDET kategori (KI-klassifiseringen er ustabil på samme tekst): rader
/// med en annen kategori omkategoriseres til <c>"virksomhet"</c> først. <c>false</c> (standard) = som før,
/// en rad med feil kategori gir en feilrad.
/// </param>
public sealed record KoblNavnekandidaterTilVirksomhetBatchRequest(
    IReadOnlyList<Guid> Ider, Guid VirksomhetId, string? Navneformgrunn, bool Omkategoriser = false);

/// <summary>
/// [Ny, issue #299 AC3/AC4] «Behandle gruppen», gruppe-/administrativ_inndeling-sporet: ETT delt
/// gruppebegrep/administrativ inndeling (opprettet eller gjenbrukt — se
/// <see cref="NavnekandidatOppdagelseTjeneste.GodkjennGruppeBatchAsync"/> for cache-nøkkelen) kobles til
/// ALLE kandidatene i <paramref name="Ider"/>. <paramref name="Fast"/> speiler steg 2-radioknappen i
/// enkeltrad-veiviseren (issue #298 AC3) — kun relevant/lovlig for <c>"gruppe"</c>-kandidater, se
/// metodekommentaren for hvorfor <c>"administrativ_inndeling"</c> + <c>Fast=true</c> gir en feilrad.
/// [ENDRET, issue #310] <c>TilKategori</c> er nå en NODETYPE (klasse|rolle|omrade), og påkrevd når gruppen
/// inneholder kandidater med uavklart type ('gruppe'); fast/nasjonalt gjelder alle tre typene.
/// </summary>
/// <param name="TilKategori">
/// [Ny, etter Johanns nettlesertest] <c>null</c> = hver rads egen kategori; <c>"gruppe"</c>/
/// <c>"administrativ_inndeling"</c> = eksplisitt valg om å behandle HELE gruppen som den kategorien,
/// med omkategorisering av avvikende rader først (se GodkjennGruppeBatchAsync).
/// </param>
public sealed record NavnekandidatGruppeBatchRequest(IReadOnlyList<Guid> Ider, bool Fast, string? TilKategori = null);

// ---------- Begrepsforekomster — begrepsoppdagelse (M1/M11), docs/24 ----------

public sealed record BegrepsforekomstDto(
    Guid Id, Guid RettskildeId, string NodeEid, int StartOffset, int EndOffset,
    string Begrep, string BegrepOriginal, string? Definisjon, string Kildetype, string MonsterId,
    string Konfidens, string Scope, string? ScopeRefEid, string? HenvisningsMaal, string Status, Guid? BegrepId,
    string OpprettetAv, DateTimeOffset OpprettetTidspunkt, string? BehandletAv, DateTimeOffset? BehandletTidspunkt)
{
    public static BegrepsforekomstDto FraEntitet(BegrepsforekomstEntitet f) => new(
        f.Id, f.RettskildeId, f.NodeEid, f.StartOffset, f.EndOffset, f.Begrep, f.BegrepOriginal, f.Definisjon,
        f.Kildetype, f.MonsterId, f.Konfidens, f.Scope, f.ScopeRefEid, f.HenvisningsMaal, f.Status, f.BegrepId,
        f.OpprettetAv, f.OpprettetTidspunkt, f.BehandletAv, f.BehandletTidspunkt);
}

/// <summary>Sveip-trigger (docs/24 §3 punkt 3) — <see cref="RettskildeId"/> = <c>null</c> sveiper HELE
/// det importerte (delte/nasjonale, gjeldende) korpuset, satt snevrer inn til én rettskilde.</summary>
public sealed record SveipBegrepsforekomsterRequest(Guid? RettskildeId);

public sealed record SveipBegrepsforekomsterResultatDto(int AntallTreffFunnet, int AntallNyeForekomster);

/// <summary>Godkjenning krever et eksplisitt valg av HVILKEN virksomhets register begrepet skal landes
/// i — se <see cref="BegrepsforekomstTjeneste"/> sin klassekommentar for hvorfor dette ikke utledes
/// automatisk.</summary>
public sealed record GodkjennBegrepsforekomstRequest(Guid VirksomhetId);

public sealed record HardslettBegrepsforekomsterResultatDto(int AntallSlettet);

/// <summary>[Ny, kandidatside-runden, 2026-09-09, issue #216] Massegodkjenning/-avvisning av
/// begrepsforekomster — samme server-side batch med per-rad-feilhåndtering som de to andre
/// kandidatkøene har hatt siden §4.2 pkt. 4. Begrepskandidatsiden var den eneste uten, og ÉN rad om
/// gangen er ikke en arbeidsflate når et M1-sveip på én forskrift gir tjue definisjoner i samme
/// definisjonsparagraf.
///
/// <para>Godkjenning bærer <c>VirksomhetId</c> for HELE utvalget, ikke per rad. Det er et bevisst
/// valg, ikke en forenkling: hvilken virksomhets register begrepet landes i kan ikke utledes
/// (se <see cref="BegrepsforekomstTjeneste"/>), og et utvalg fra samme definisjonsparagraf hører per
/// definisjon til samme register. Skal to begreper til ULIKE registre, er det to utvalg.</para></summary>
public sealed record GodkjennBegrepsforekomsterBatchRequest(IReadOnlyList<Guid> Ider, Guid VirksomhetId);

public sealed record BegrepsforekomstBatchRequest(IReadOnlyList<Guid> Ider);

public sealed record BegrepsforekomstBatchRadDto(Guid Id, bool Ok, string? Feil, BegrepsforekomstDto? Resultat);

public sealed record BegrepsforekomstBatchResultatDto(IReadOnlyList<BegrepsforekomstBatchRadDto> Rader);

// ---------- Kodeliste / verdidomene (docs/03-domenemodell.md §1.4) — byggesteg 2 ----------

public sealed record KodelisteKodeDto(
    Guid Id, string Kode, string Term, string? Definisjon, DateOnly? GyldigFra, DateOnly? GyldigTil, Guid? ErstattesAvKodeId,
    Guid? KlasseBegrepId = null)
{
    // [ENDRET, barnehagedemoen PR 1] KlasseBegrepId: klassen koden svarer til (bare KL-FORVALTNINGSNIVA), se KodelisteKodeEntitet.
    public static KodelisteKodeDto FraEntitet(KodelisteKodeEntitet k) =>
        new(k.Id, k.Kode, k.Term, k.Definisjon, k.GyldigFra, k.GyldigTil, k.ErstattesAvKodeId, k.KlasseBegrepId);
}

public sealed record KodelisteDto(
    Guid Id, Guid? VirksomhetId, string Kode, string Navn, string Type, string? JuridiskGrunnlagEid,
    string? EksternKildeUri, string? EksternKildeVersjon, string Status, int Versjon, IReadOnlyList<KodelisteKodeDto> Koder)
{
    public static KodelisteDto FraEntitet(KodelisteEntitet k) => new(
        k.Id, k.VirksomhetId, k.Kode, k.Navn, k.Type, k.JuridiskGrunnlagEid, k.EksternKildeUri, k.EksternKildeVersjon,
        k.Status, k.Versjon, k.Koder.Select(KodelisteKodeDto.FraEntitet).ToList());
}

/// <summary>Forespørsel for POST /api/kodelister. VirksomhetId påkrevd for juridisk/teknisk, må være null for ekstern-referanse (§0.1).</summary>
public sealed record KodelisteRequest(
    string Kode, string Navn, string Type, Guid? VirksomhetId, string? JuridiskGrunnlagEid,
    string? EksternKildeUri, string? EksternKildeVersjon);

/// <summary>Forespørsel for POST /api/kodelister/{id}/koder.</summary>
public sealed record LeggTilKodeRequest(string Kode, string Term, string? Definisjon, DateOnly? GyldigFra, DateOnly? GyldigTil);

// ---------- Vilkårstre (byggesteg 4 runde 1, docs/03-domenemodell.md §1.6/§1.8-1.10) ----------

/// <summary>Proveniens/endringslogg — brukt av .../historikk-endepunktene for Vilkår/Regelnode/Unntak.</summary>
public sealed record ProveniensDto(Guid Id, string EntitetType, Guid EntitetId, string EndretAv, DateTimeOffset Dato, string Handling, string? GodkjentAv)
{
    public static ProveniensDto FraEntitet(ProveniensEntitet p) => new(p.Id, p.EntitetType, p.EntitetId, p.EndretAv, p.Dato, p.Handling, p.GodkjentAv);
}

/// <summary>Datasett (§1.6), minimal — full skjerm er byggesteg 6. Kun lesing i denne runden, seedet.</summary>
public sealed record DatasettDto(
    Guid Id, Guid VirksomhetId, string Felt, string Prop, string Dtype, string Type, string? Kilde,
    Guid? KodelisteId, string? Grunnlag, string? Lagring, IReadOnlyList<string> Mottakere, string? Bruk)
{
    public static DatasettDto FraEntitet(DatasettEntitet d) => new(
        d.Id, d.VirksomhetId, d.Felt, d.Prop, d.Dtype, d.Type, d.Kilde, d.KodelisteId, d.Grunnlag, d.Lagring, d.Mottakere, d.Bruk);
}

/// <summary>Vilkår (§1.8) — bladnode i vilkårstreet. <c>ErFormel</c>/<c>FormelBeskrivelse</c>: se docs/10-rules-as-code-landskap.md.</summary>
public sealed record VilkarDto(
    Guid Id, Guid? VirksomhetId, Guid? TjenesteId, string Tittel, string? Beskrivelse, string? GeneriskMal, string Vilkarstype,
    string? GjelderRolle, IReadOnlyList<JuridiskGrunnlagInput> JuridiskGrunnlag, Guid? BegrepId, string Vurderingstype,
    string ParametreJson, Guid? SkjonnsgrunnlagBegrepId, IReadOnlyList<SkjonnsmomentInput> Skjonnsmomenter,
    bool KreverDokumentasjon, string? Eskaleringsrolle, string? VeiledningTilBruker, string? VeiledningTilSaksbehandler,
    bool ErFormel, string? FormelBeskrivelse, string Status, int Versjon)
{
    public static VilkarDto FraEntitet(VilkarEntitet v) => new(
        v.Id, v.VirksomhetId, v.TjenesteId, v.Tittel, v.Beskrivelse, v.GeneriskMal, v.Vilkarstype, v.GjelderRolle,
        System.Text.Json.JsonSerializer.Deserialize<List<JuridiskGrunnlagInput>>(v.JuridiskGrunnlagJson) ?? [],
        v.BegrepId, v.Vurderingstype, v.ParametreJson, v.SkjonnsgrunnlagBegrepId,
        System.Text.Json.JsonSerializer.Deserialize<List<SkjonnsmomentInput>>(v.SkjonnsmomenterJson) ?? [],
        v.KreverDokumentasjon, v.Eskaleringsrolle, v.VeiledningTilBruker, v.VeiledningTilSaksbehandler,
        v.ErFormel, v.FormelBeskrivelse, v.Status, v.Versjon);
}

/// <summary>Forespørsel for POST/PUT /api/vilkar.</summary>
public sealed record VilkarRequest(
    string Tittel, string? Beskrivelse, string? GeneriskMal, string Vilkarstype, string? GjelderRolle,
    IReadOnlyList<JuridiskGrunnlagInput>? JuridiskGrunnlag, Guid? BegrepId, string Vurderingstype, string? ParametreJson,
    Guid? SkjonnsgrunnlagBegrepId, IReadOnlyList<SkjonnsmomentInput>? Skjonnsmomenter, bool KreverDokumentasjon,
    string? Eskaleringsrolle, string? VeiledningTilBruker, string? VeiledningTilSaksbehandler, bool ErFormel,
    string? FormelBeskrivelse, Guid? TjenesteId);

/// <summary>Forespørsel for POST /api/vilkar/{id}/input.</summary>
public sealed record LeggTilVilkarInputRequest(Guid DatasettId);

/// <summary>Regelnode (§1.9) — komposisjonsnode.</summary>
public sealed record RegelnodeDto(
    Guid Id, Guid VirksomhetId, string Tittel, string? Beskrivelse, string? GeneriskMal, string BarnOperator,
    string UtdataNavn, string UtdataType, bool ErRotnode, IReadOnlyList<JuridiskGrunnlagInput> JuridiskGrunnlag,
    string? InnvilgelseTekst, string? AvslagTekst, string Status, int Versjon)
{
    public static RegelnodeDto FraEntitet(RegelnodeEntitet r) => new(
        r.Id, r.VirksomhetId, r.Tittel, r.Beskrivelse, r.GeneriskMal, r.BarnOperator, r.UtdataNavn, r.UtdataType,
        r.ErRotnode, System.Text.Json.JsonSerializer.Deserialize<List<JuridiskGrunnlagInput>>(r.JuridiskGrunnlagJson) ?? [],
        r.InnvilgelseTekst, r.AvslagTekst, r.Status, r.Versjon);
}

/// <summary>Forespørsel for POST/PUT /api/regelnoder.</summary>
public sealed record RegelnodeRequest(
    string Tittel, string? Beskrivelse, string? GeneriskMal, string BarnOperator, string UtdataNavn, string UtdataType,
    bool ErRotnode, IReadOnlyList<JuridiskGrunnlagInput>? JuridiskGrunnlag, string? InnvilgelseTekst, string? AvslagTekst);

public sealed record RegelnodeBarnDto(Guid Id, Guid RegelnodeId, string BarnType, Guid BarnId)
{
    public static RegelnodeBarnDto FraEntitet(RegelnodeBarnEntitet b) => new(b.Id, b.RegelnodeId, b.BarnType, b.BarnId);
}

/// <summary>Forespørsel for POST /api/regelnoder/{id}/barn.</summary>
public sealed record KobleBarnRequest(string BarnType, Guid BarnId);

/// <summary>Forespørsel for PUT /api/regelnoder/{id}/operator.</summary>
public sealed record SettOperatorRequest(string BarnOperator);

/// <summary>Unntak (§1.10).</summary>
public sealed record UnntakDto(
    Guid Id, Guid VirksomhetId, string Tittel, string? Beskrivelse, Guid GjelderRegelId, string BetingelseType,
    Guid BetingelseId, IReadOnlyList<JuridiskGrunnlagInput> JuridiskGrunnlag, string Status, int Versjon)
{
    public static UnntakDto FraEntitet(UnntakEntitet u) => new(
        u.Id, u.VirksomhetId, u.Tittel, u.Beskrivelse, u.GjelderRegelId, u.BetingelseType, u.BetingelseId,
        System.Text.Json.JsonSerializer.Deserialize<List<JuridiskGrunnlagInput>>(u.JuridiskGrunnlagJson) ?? [], u.Status, u.Versjon);
}

/// <summary>Forespørsel for POST /api/unntak.</summary>
public sealed record OpprettUnntakRequest(
    string Tittel, string? Beskrivelse, Guid GjelderRegelId, string BetingelseType, Guid BetingelseId,
    IReadOnlyList<JuridiskGrunnlagInput>? JuridiskGrunnlag);

/// <summary>Forespørsel for PUT /api/unntak/{id}.</summary>
public sealed record OppdaterUnntakRequest(string Tittel, string? Beskrivelse, IReadOnlyList<JuridiskGrunnlagInput>? JuridiskGrunnlag);

/// <summary>Forespørsel for POST /api/tjenester/{id}/rotnode.</summary>
public sealed record SettRotnodeRequest(Guid RegelnodeId);

/// <summary>Flytt-en-handling-til-en-annen-tjeneste (2026-08-22) — se HandlingregisterTjeneste.FlyttTilTjenesteAsync.</summary>
public sealed record FlyttHandlingRequest(Guid TjenesteId);

/// <summary>
/// Kommunal/nasjonal parameterverdi for et Datasett-felt (docs/12-fasit-handbok-leveranse.md
/// dimensjon C, 2026-07-30). <c>VirksomhetId</c> null = nasjonal standardverdi.
/// </summary>
public sealed record DatasettVerdiDto(Guid Id, Guid DatasettId, Guid? VirksomhetId, string VerdiJson, string? Kilde)
{
    public static DatasettVerdiDto FraEntitet(DatasettVerdiEntitet v) => new(v.Id, v.DatasettId, v.VirksomhetId, v.VerdiJson, v.Kilde);
}

/// <summary>Forespørsel for POST /api/datasett/{id}/verdier.</summary>
public sealed record SettDatasettVerdiRequest(Guid? VirksomhetId, string VerdiJson, string? Kilde);

/// <summary>Veiledningskommentar på en vilkårstre-node (docs/12-fasit-handbok-leveranse.md "Hovedfunn" + dimensjon A).</summary>
public sealed record VilkarstreKommentarDto(Guid Id, string MalType, Guid MalId, string Dokumenttype, string TekstHtml, int Rekkefolge)
{
    public static VilkarstreKommentarDto FraEntitet(VilkarstreKommentarEntitet k) =>
        new(k.Id, k.MalType, k.MalId, k.Dokumenttype, k.TekstHtml, k.Rekkefolge);
}

/// <summary>Forespørsel for POST /api/vilkarstre-kommentarer.</summary>
public sealed record OpprettVilkarstreKommentarRequest(string MalType, Guid MalId, string Dokumenttype, string TekstHtml);

/// <summary>Forespørsel for PUT /api/vilkarstre-kommentarer/{id}.</summary>
public sealed record OppdaterVilkarstreKommentarRequest(string Dokumenttype, string TekstHtml);

/// <summary>Forespørsel for POST /api/vilkarstre-kommentarer/{id}/flytt. Retning: 'opp' | 'ned'.</summary>
public sealed record FlyttVilkarstreKommentarRequest(string Retning);

/// <summary>
/// Én datasett-verdi slik den gjelder for den spurte virksomheten i veiledningsvisningen — allerede
/// falt tilbake til standardverdien der ingen kommune-spesifikk verdi finnes (§8.4-mønsteret).
/// </summary>
public sealed record VeiledningDatasettVerdiDto(Guid DatasettId, string Felt, string Prop, string VerdiJson, string? Kilde, bool ErStandardverdi);

/// <summary>Ett Unntak inline i veiledningstraverseringen, rett etter sin GjelderRegel sine egne barn.</summary>
public sealed record VeiledningUnntakDto(
    Guid Id, string Tittel, string? Beskrivelse, string BetingelseType, Guid BetingelseId, string BetingelseTittel,
    IReadOnlyList<VilkarstreKommentarDto> Kommentarer);

/// <summary>
/// Én node i veiledningstreet (docs/12-fasit-handbok-leveranse.md "Hovedfunn") — rekursiv, i
/// beslutningsorden (Rekkefolge). <c>Type</c> ('vilkar'|'regelnode') avgjør hvilke av de
/// type-spesifikke feltene som er satt, samme diskriminator-mønster som ellers i byggesteg 4.
/// </summary>
public sealed record VeiledningNodeDto(
    Guid Id, string Type, string Tittel, string? Beskrivelse,
    string? Vilkarstype, string? Vurderingstype, IReadOnlyList<SkjonnsmomentInput> Skjonnsmomenter,
    string? BarnOperator,
    IReadOnlyList<JuridiskGrunnlagInput> JuridiskGrunnlag,
    IReadOnlyList<VeiledningDatasettVerdiDto> InputDatasettVerdier,
    IReadOnlyList<VilkarstreKommentarDto> Kommentarer,
    IReadOnlyList<VeiledningNodeDto> Barn,
    IReadOnlyList<VeiledningUnntakDto> Unntak);

/// <summary>Rotobjektet for GET /api/tjenester/{id}/veiledning.</summary>
public sealed record VeiledningDto(Guid TjenesteId, string TjenesteTittel, Guid? VirksomhetId, VeiledningNodeDto Rot);

// ---------- Byggesteg 5 runde 1 — Kunnskapsbibliotek + AI-forslag (docs/06-veikart.md) ----------

/// <summary>Kunnskapsbibliotek-lenke — kun brukt av «Identifiser tjenester»-agenten.</summary>
public sealed record KunnskapsbibliotekLenkeDto(Guid Id, Guid VirksomhetId, string Url, string? Beskrivelse, string OpprettetAv, DateTimeOffset OpprettetTidspunkt)
{
    public static KunnskapsbibliotekLenkeDto FraEntitet(KunnskapsbibliotekLenkeEntitet l) => new(
        l.Id, l.VirksomhetId, l.Url, l.Beskrivelse, l.OpprettetAv, l.OpprettetTidspunkt);
}

/// <summary>Forespørsel for POST /api/kunnskapsbibliotek/lenker.</summary>
public sealed record LeggTilLenkeRequest(string Url, string? Beskrivelse);

/// <summary>Ett søketreff i Lovdata-katalogen (byggesteg 5 runde 2) — kun metadata, ingen full tekst.</summary>
public sealed record LovdataKatalogTreffDto(string Datokode, string Tittel, string Type)
{
    public static LovdataKatalogTreffDto FraEntitet(LovdataKatalogOppforingEntitet o) => new(o.Datokode, o.Tittel, o.Type);
}

/// <summary>Siste kjente importforsøk for ETT Lovdata-dokument — se <see cref="LovdataImportstatusEntitet"/>.</summary>
public sealed record LovdataImportstatusDto(
    string Datokode, string Type, string? Tittel, string Eli, bool Importert, Guid? RettskildeId,
    string? Feilmelding, DateTimeOffset SistForsoktTidspunkt)
{
    public static LovdataImportstatusDto FraEntitet(LovdataImportstatusEntitet e) => new(
        e.Datokode, e.Type, e.Tittel, e.Eli, e.Importert, e.RettskildeId, e.Feilmelding, e.SistForsoktTidspunkt);
}

/// <summary>[Ny, feillogg-runden, 2026-09-10, issue #201 del A] Ett FEILET importforsøk i historikken
/// for ÉN kjøring — se <see cref="LovdataImportstatusHistorikkEntitet"/>. Motstykket til
/// <see cref="LovdataImportstatusDto"/>, som kun viser SISTE kjente forsøk uansett kjøring.</summary>
public sealed record LovdataImportstatusHistorikkDto(
    Guid Id, string Datokode, string Type, string? Tittel, string Eli, string? Feilmelding, DateTimeOffset ForsoktTidspunkt)
{
    public static LovdataImportstatusHistorikkDto FraEntitet(LovdataImportstatusHistorikkEntitet e) => new(
        e.Id, e.Datokode, e.Type, e.Tittel, e.Eli, e.Feilmelding, e.ForsoktTidspunkt);
}

/// <summary>Én rad i kjøre-historikken for Lovdata-resynk (administrasjon-Lovdata-resynk, GitHub-issue
/// #104) — se <see cref="LovdataResynkKjoringEntitet"/>. <see cref="AntallNyeKilderOppdaget"/>/
/// <see cref="NyeKilderSveipUtfortTidspunkt"/> [Ny, aksjonskrok-runden, 2026-09-10, issue #201 del B] —
/// grunnlaget for varslingsraden på administrasjonssiden. Rettskilde-ID-ene selv
/// (<c>NyeRettskildeIder</c> på entiteten) sendes IKKE til klienten — den trenger kun TALLET for
/// varselteksten, selve sveipet skjer server-side (<c>POST .../navnekandidat-sveip</c>) uten at
/// klienten må sende noen id-er tilbake.</summary>
public sealed record LovdataResynkKjoringDto(
    Guid Id, string Utlost, string? UtlostAvBruker, string Status, DateTimeOffset StartetTidspunkt,
    DateTimeOffset? FullfortTidspunkt, int? Nye, int? NyeVersjoner, int? Uendret, int? Feilet,
    int? TotaltBehandlet, string? Feilmelding, int AntallNyeKilderOppdaget, DateTimeOffset? NyeKilderSveipUtfortTidspunkt)
{
    public static LovdataResynkKjoringDto FraEntitet(LovdataResynkKjoringEntitet e) => new(
        e.Id, e.Utlost, e.UtlostAvBruker, e.Status, e.StartetTidspunkt, e.FullfortTidspunkt,
        e.Nye, e.NyeVersjoner, e.Uendret, e.Feilet, e.TotaltBehandlet, e.Feilmelding,
        e.NyeRettskildeIder.Count, e.NyeKilderSveipUtfortTidspunkt);
}

/// <summary>[Ny, aksjonskrok-runden, 2026-09-10, issue #201 del B] Svar fra
/// <c>POST /api/administrasjon/lovdata-resynk/{kjoringId}/navnekandidat-sveip</c> — bekreftelsesknappens
/// resultat. <see cref="AntallRettskilderHoppetOver"/> teller rettskilder som var "Ny" DA kjøringen
/// oppdaget dem, men som en SENERE resynk (før noen trykket bekreft) erstattet med en ny versjon —
/// se selve endepunktets kommentar i Program.cs.</summary>
public sealed record KjorNyeKilderSveipResultatDto(
    int AntallRettskilderForsokt, int AntallRettskilderHoppetOver, int AntallTreffFunnet, int AntallNyeKandidater);

/// <summary>Database-lagret frekvensinnstilling for automatisk Lovdata-resynk — se
/// <see cref="LovdataResynkInnstillingEntitet"/>.</summary>
public sealed record LovdataResynkInnstillingDto(int? IntervallTimer, DateTimeOffset SistEndretTidspunkt, string? SistEndretAv)
{
    public static LovdataResynkInnstillingDto FraEntitet(LovdataResynkInnstillingEntitet e) =>
        new(e.IntervallTimer, e.SistEndretTidspunkt, e.SistEndretAv);
}

/// <summary>Forespørsel for PUT /api/administrasjon/lovdata-resynk/innstilling — null eller 0 = aldri automatisk.</summary>
public sealed record OppdaterLovdataResynkInnstillingRequest(int? IntervallTimer);

/// <summary>
/// Én høstet, rå kildepost (<see cref="EksternKildeEntitet"/>) — se den klassens kommentar for hvorfor
/// den bevisst IKKE er koblet til domenemodellen ennå. <see cref="RaaJson"/> er hele kildeobjektet,
/// verbatim.
/// </summary>
public sealed record EksternKildeDto(Guid Id, string Kildetype, string EksternId, string RaaJson, string InnholdsHash, DateTimeOffset HentetTidspunkt)
{
    public static EksternKildeDto FraEntitet(EksternKildeEntitet k) =>
        new(k.Id, k.Kildetype, k.EksternId, k.RaaJson, k.InnholdsHash, k.HentetTidspunkt);
}

/// <summary>Rotobjektet for GET /api/eksterne-kilder — paginert.</summary>
public sealed record EksternKildeListeDto(int Totalt, IReadOnlyList<EksternKildeDto> Kilder);

/// <summary>Én rad i det varige kildefeil-registeret (issue #249) — se <see cref="KildefeilEntitet"/>.</summary>
/// <remarks>[ENDRET, #429 PR 4] Hvem som endret statusen, når og hvorfor (status «Avvist»).</remarks>
public sealed record KildefeilDto(
    Guid Id, Guid RettskildeId, string? RettskildeEid, string Type, string Beskrivelse,
    string FunnetAvMekanisme, string Status, string OpprettetAv, DateTimeOffset OpprettetTidspunkt,
    string? StatusEndretAv = null, DateTimeOffset? StatusEndretTidspunkt = null, string? Statusbegrunnelse = null)
{
    public static KildefeilDto FraEntitet(KildefeilEntitet k) => new(
        k.Id, k.RettskildeId, k.RettskildeEid, k.Type, k.Beskrivelse, k.FunnetAvMekanisme, k.Status,
        k.OpprettetAv, k.OpprettetTidspunkt, k.StatusEndretAv, k.StatusEndretTidspunkt, k.Statusbegrunnelse);
}

/// <summary>Svaret fra POST /api/administrasjon/hjemmel-validering/registrer-kildefeil — se
/// <see cref="HjemmelValideringTjeneste.RegistrerKildefeilAsync"/>.</summary>
public sealed record KildefeilRegistreringDto(int TotaltFunnet, int NyeRegistrert, int TotaltRegistrertForMekanismen)
{
    public static KildefeilRegistreringDto FraResultat(HjemmelValideringTjeneste.KildefeilRegistrering r) =>
        new(r.TotaltFunnet, r.NyeRegistrert, r.TotaltRegistrertForMekanismen);
}

/// <summary>Sammendrag returnert av POST /api/eksterne-kilder/oppgaveregister/hent.</summary>
public sealed record EksternKildeHostingResultatDto(int Nye, int Oppdaterte, int Uendret);

/// <summary>
/// Sammendrag returnert av POST /api/eksterne-kilder/statsforvalter-tjenester/importer OG
/// POST /api/eksterne-kilder/fylkeskommune-tjenester/importer — de to fil-baserte kildene delt av
/// <see cref="RegelIde.Data.TjenestelisteImporter"/>. Utvider <see cref="EksternKildeHostingResultatDto"/>s
/// tre felt med <see cref="TilbydereMedManglendeOrgnummer"/>, siden begge kildene har en <c>tilbys_av</c>-
/// liste der et kjent oppstrøms-skjørhetstilfelle kan gi tom-streng-organisasjonsnummer — se
/// <see cref="RegelIde.Data.TjenestelisteImporter"/>s klassekommentar.
/// </summary>
public sealed record TjenestelisteHostingResultatDto(int Nye, int Oppdaterte, int Uendret, int TilbydereMedManglendeOrgnummer);

/// <summary>
/// Sammendrag returnert av POST /api/eksterne-kilder/kommune-tjenester/importer — den sjette,
/// fil-baserte kilden i høstelaget (<see cref="RegelIde.Data.KommuneTjenesteHenter"/>). Egen DTO, ikke
/// <see cref="TjenestelisteHostingResultatDto"/> gjenbrukt, siden det siste feltets betydning er reelt
/// forskjellig: her telles RECORDS hvis EIENDE KOMMUNE mangler <c>organisasjonsnummer</c> (og dermed ikke
/// kan få en trygg sammensatt identitetsnøkkel, se <see cref="RegelIde.Data.KommuneTjenesteHenter"/>s
/// klassekommentar), ikke enkeltoppføringer i en <c>tilbys_av</c>-liste.
/// </summary>
public sealed record KommuneTjenesteHostingResultatDto(int Nye, int Oppdaterte, int Uendret, int RecordsMedManglendeOrganisasjonsnummer);

/// <summary>
/// [Ny, issue #294] Sammendrag returnert av POST /api/eksterne-kilder/{kildetype}/koble-til-handlinger
/// for de tre kildetypene <see cref="RegelIde.Data.KommuneTjenesteHenter.Kildetype"/>/
/// <see cref="RegelIde.Data.TjenestelisteImporter.FylkeskommuneDialog"/>/
/// <see cref="RegelIde.Data.TjenestelisteImporter.Statsforvalter"/> — speil av
/// <see cref="OppgaveregisterHandlingSeedResultatDto"/>, se
/// <see cref="RegelIde.Data.EksternTjenestelisteHandlingSeed"/> for hva hvert felt teller og hvorfor
/// (ingen regelverksreferanse-felt her, til forskjell fra Oppgaveregisteret — se dens klassekommentar
/// punkt (a)).
/// </summary>
public sealed record EksternTjenestelisteHandlingSeedResultatDto(
    string Kildetype, int KildeRaderTotalt, int TilbydereTotalt, int NyeHandlinger, int OppdaterteHandlinger,
    int UendretHandlinger, int HoppetOverUsikkerVirksomhet, int NyeTjenester,
    // [Ny 2026-12-24, k5-08] Kommuner med samme navn, se EksternTjenestelisteHandlingSeed punkt (i).
    int HoppetOverNavnebrorsSkjema, int FlyttetTilNavnebror, int HoppetOverUavklartNavnebror)
{
    public static EksternTjenestelisteHandlingSeedResultatDto FraResultat(RegelIde.Data.EksternTjenestelisteHandlingSeedResultat r) =>
        new(r.Kildetype, r.KildeRaderTotalt, r.TilbydereTotalt, r.NyeHandlinger, r.OppdaterteHandlinger,
            r.UendretHandlinger, r.HoppetOverUsikkerVirksomhet, r.NyeTjenester,
            r.HoppetOverNavnebrorsSkjema, r.FlyttetTilNavnebror, r.HoppetOverUavklartNavnebror);
}

/// <summary>[Ny, issue #294] Sammendrag returnert av DELETE /api/eksterne-kilder/{kildetype}/konverterte-tjenester
/// — se <see cref="RegelIde.Data.EksternTjenestelisteHandlingSeed.SlettKonverterteAsync"/>.</summary>
public sealed record EksternTjenestelisteSlettResultatDto(string Kildetype, int SlettedeHandlinger, int SlettedeTjenester)
{
    public static EksternTjenestelisteSlettResultatDto FraResultat(RegelIde.Data.EksternTjenestelisteSlettResultat r) =>
        new(r.Kildetype, r.SlettedeHandlinger, r.SlettedeTjenester);
}

/// <summary>Kunnskapsbibliotek-fil (byggesteg 5 runde 2) — inneholder aldri de rå bytene, kun utvunnet tekst.</summary>
public sealed record KunnskapsbibliotekFilDto(Guid Id, Guid VirksomhetId, string Filnavn, string? Tittel, string Filtype, string UtvunnetTekst, string OpprettetAv, DateTimeOffset OpprettetTidspunkt)
{
    public static KunnskapsbibliotekFilDto FraEntitet(KunnskapsbibliotekFilEntitet f) => new(
        f.Id, f.VirksomhetId, f.Filnavn, f.Tittel, f.Filtype, f.UtvunnetTekst, f.OpprettetAv, f.OpprettetTidspunkt);
}

/// <summary>
/// Forespørsel for POST /api/begreper/forslag/kjor og /api/tjenester/forslag/kjor.
/// <see cref="Omfang"/> (handlingsforslag-ki-omfang-runden) brukes KUN av /api/tjenester/forslag/kjor
/// — "tjeneste" (default, uendret oppførsel — ingen regresjon for eksisterende kallere, inkl.
/// /api/begreper/forslag/kjor som ikke bryr seg om feltet) eller "full" (Tjeneste + Handlinger i
/// samme kall, se <see cref="RegelIde.Data.TjenesteforslagTjeneste.KjorFullForslagAsync"/>). Omfang
/// "handling" hører IKKE hjemme her — det krever en EKSISTERENDE tjeneste og har derfor sitt eget
/// endepunkt, POST /api/tjenester/{id}/handlinger/forslag/kjor (<see cref="KjorHandlingsforslagRequest"/>).
/// </summary>
public sealed record KjorForslagRequest(IReadOnlyList<Guid> RettskildeIder, string Omfang = "tjeneste");

/// <summary>Forespørsel for POST /api/tjenester/{id}/handlinger/forslag/kjor (omfang "handling",
/// handlingsforslag-ki-omfang-runden) — {id} i ruten ER tjenesten handlingene skal foreslås for,
/// ingen egen TjenesteId-felt trengs i body.</summary>
public sealed record KjorHandlingsforslagRequest(IReadOnlyList<Guid> RettskildeIder);

/// <summary>Ett element i svaret fra omfang "full" — tjenesten pluss handlingene KI-en foreslo under den.</summary>
public sealed record TjenesteMedHandlingerDto(TjenesteDto Tjeneste, IReadOnlyList<HandlingDto> Handlinger)
{
    public static TjenesteMedHandlingerDto FraResultat(RegelIde.Data.TjenesteMedHandlingerResultat r) =>
        new(TjenesteDto.FraEntitet(r.Tjeneste), r.Handlinger.Select(HandlingDto.FraEntitet).ToList());
}

/// <summary>Forespørsel for POST /api/tjenester/forslag/kjor-rag (byggesteg 5 runde 4, RAG-spike) —
/// <see cref="AntallNoder"/> er K i "de K mest like nodene", se <see cref="RegelIde.Data.RagKontekstHjelper"/>.</summary>
public sealed record KjorForslagMedRagRequest(IReadOnlyList<Guid> RettskildeIder, int AntallNoder);

/// <summary>
/// Svar fra POST .../forslag/kjor (byggesteg 5 runde 3) — token-forbruk fra KI-kallet
/// (<see cref="RegelIde.Data.KiSvar"/>, null hvis leverandøren ikke rapporterer det) og en eksplisitt
/// <see cref="Melding"/> når agenten svarte, men <see cref="Forslag"/> er tom — se
/// <see cref="RegelIde.Data.KiForslagResultat{T}"/> for begrunnelsen.
/// </summary>
public sealed record KjorForslagResponsDto<T>(IReadOnlyList<T> Forslag, int? InputTokens, int? OutputTokens, string? Melding);

/// <summary>Kø-visning for «Identifiser begrep» — beriker BegrepDto med proveniens fra AI-forslaget.</summary>
public sealed record BegrepsforslagDto(BegrepDto Begrep, string? AiForslagVersjon, DateTimeOffset ForeslattTidspunkt, string? KildeReferanserJson);

/// <summary>Massegodkjenning/-avvisning av begrepsforslag (store test-sveip-/import-mengder gjør
/// enkeltrad-behandling upraktisk) — samme per-rad-feilhåndterings-mønster som
/// <see cref="VirksomhetKandidatBatchRequest"/>/<see cref="NavnekandidatBatchRequest"/>, egen
/// ikke-generisk DTO-familie av samme begrunnelse som der (se NavnekandidatBatchRequest-kommentaren).</summary>
public sealed record BegrepsforslagBatchRequest(IReadOnlyList<Guid> Ider);

public sealed record BegrepsforslagBatchRadDto(Guid Id, bool Ok, string? Feil, BegrepDto? Resultat);

public sealed record BegrepsforslagBatchResultatDto(IReadOnlyList<BegrepsforslagBatchRadDto> Rader);

/// <summary>
/// Kø-visning for «Identifiser tjenester» — beriker TjenesteDto med proveniens fra forslaget.
/// <see cref="AiForslagVersjon"/> satt = KI-forslag; <see cref="ForeslattAvVirksomhetNavn"/> satt =
/// tverr-virksomhet-import-forslag (2026-08-28, import-wizard-runden). Nøyaktig én av de to er satt.
/// </summary>
public sealed record TjenesteforslagDto(
    TjenesteDto Tjeneste, string? AiForslagVersjon, DateTimeOffset ForeslattTidspunkt, string? KildeReferanserJson,
    string? ForeslattAvVirksomhetNavn = null);

/// <summary>
/// [Ny, 2026-08-29] Motstykket til <see cref="TjenesteforslagDto"/>, sett fra IMPORTØRENS side — den
/// vanlige forslagskøen (`GET /api/tjenester/forslag`) viser kun det EGEN virksomhet EIER (mål-
/// virksomheten), så et tverr-virksomhet-import-forslag man selv har foreslått til en ANNEN
/// virksomhet er usynlig der. Oppdaget som et reelt hull under opprydding etter en test-import: uten
/// denne var det ingen UI-vei til å bruke <see cref="TjenesteregisterTjeneste.SlettForslagAsync"/>s
/// allerede eksisterende "opprinnelig foreslagsstiller"-tilgang — kun rå API-kall.
/// </summary>
public sealed record MittForslagDto(TjenesteDto Tjeneste, DateTimeOffset ForeslattTidspunkt, string MalVirksomhetNavn);

/// <summary>Massegodkjenning/-avvisning av tjenesteforslag — samme begrunnelse/mønster som
/// BegrepsforslagBatch*/VirksomhetKandidatBatch*/NavnekandidatBatch* (se NavnekandidatBatchRequest-
/// kommentaren for hvorfor hver kø har sin egen, ikke-generiske DTO-familie).</summary>
public sealed record TjenesteforslagBatchRequest(IReadOnlyList<Guid> Ider);

public sealed record TjenesteforslagBatchRadDto(Guid Id, bool Ok, string? Feil, TjenesteDto? Resultat);

public sealed record TjenesteforslagBatchResultatDto(IReadOnlyList<TjenesteforslagBatchRadDto> Rader);

/// <summary>Massesletting av UBEHANDLEDE tjenesteforslag — dekker BÅDE «Ventende forslag»-tabellens
/// enkeltrad-Slett-knapp OG «Mine forslag til andre virksomheter»-seksjonens Slett-knapp
/// (TjenesteforslagKo.tsx), siden begge til syvende og sist kaller samme
/// <see cref="TjenesteregisterTjeneste.SlettForslagAsync"/> (eier ELLER opprinnelig
/// foreslagsstiller — se den metodens egen tilgangskommentar). Ingen <c>Resultat</c>-felt her (til
/// forskjell fra Godkjenn/Avvis-radene over) — en sletting har ingenting igjen å returnere.</summary>
public sealed record TjenesteforslagSlettBatchRadDto(Guid Id, bool Ok, string? Feil);

public sealed record TjenesteforslagSlettBatchResultatDto(IReadOnlyList<TjenesteforslagSlettBatchRadDto> Rader);

/// <summary>
/// (2026-08-20) Full eksport av ÉN tjeneste og alt den er koblet til på KJERNEMODELL-nivået —
/// egenskaper, regelverksreferanser, hendelser og tjenesteavhengigheter (i BEGGE retninger, inkludert
/// eksterne plassholder-referanser, <c>feature/tjenesteavhengighet-ekstern-referanse</c>). BEVISST
/// UTEN vilkårstre — se <see cref="RegelIde.Data.TjenesteEksportTjeneste"/>s klassekommentar for
/// hvorfor det er en egen, senere avklaring, ikke en del av dette. Rent sammensatt LESEENDEPUNKT —
/// ingen egen lagret representasjon, alltid friskt beregnet fra de samme radene de øvrige
/// <c>/api/tjenester/{id}/...</c>-endepunktene allerede viser. Formål: ett JSON-dokument som er
/// tilstrekkelig til å forstå kjernemodellen for én tjeneste uten å måtte slå opp flere endepunkter
/// selv — først brukt til å gi et eksternt UX-designverktøy (Johann, 2026-08-20) et ekte
/// datagrunnlag for et skjermbilde-forslag på Serverings-/skjenkebevilling-domenet.
/// </summary>
public sealed record TjenesteEksportDto(
    TjenesteDto Tjeneste, string VirksomhetNavn,
    IReadOnlyList<TjenesteRegelverksreferanseDto> Regelverksreferanser, IReadOnlyList<HendelseDto> Hendelser,
    IReadOnlyList<TjenesteavhengighetDto> Avhengigheter, DateTimeOffset EksportertTidspunkt);

/// <summary>[Ny, issue #378 B5] En binding av en generisk navneform: referenten (nøyaktig én av virksomhet og begrep — klasse eller
/// rolle), valgfritt paragrafspenn, hjemmel ELLER kilde utenfor korpus, kunnskapsstatus og godkjenning (standard
/// <c>manuelt_foreslatt</c>). <c>NavneformId</c>/<c>RettskildeId</c> brukes bare av <c>POST /api/navneform-bindinger</c>; i veiviseren er
/// de kandidatens.</summary>
public sealed record NavneformBindingRequest(
    Guid? NavneformId, Guid? RettskildeId, Guid? TilVirksomhetId, Guid? TilBegrepId, List<RegelIde.Data.ParagrafspennPar>? Paragrafspenn,
    Guid? HjemmelRettskildeId, string? HjemmelEid,
    string? KildeUtenforKorpusTekst, string? KildeUtenforKorpusLenke, string? KildeUtenforKorpusType, string? KildeUtenforKorpusDokumentasjon,
    string? Kunnskapsstatus, string? Begrunnelse, List<string>? Tolkningsargumenter, string? Status, string? OppdagelsesKilde, string? Kommentar,
    DateOnly? GyldigFra = null, DateOnly? GyldigTil = null,
    List<string>? KildeUtenforKorpusLenker = null, // [Ny, issue #385 AC8]
    Guid? TekstTaggId = null, string? Lesning = null) // [Ny, issue #486] Tagg per forekomst
{
    public RegelIde.Data.NyNavneformBinding TilNy(Guid navneformId, Guid rettskildeId) => new(
        navneformId, rettskildeId, new RegelIde.Data.Kantnode(TilVirksomhetId, TilBegrepId), Paragrafspenn,
        HjemmelRettskildeId, HjemmelEid, KildeUtenforKorpusTekst, KildeUtenforKorpusLenke, KildeUtenforKorpusType,
        KildeUtenforKorpusDokumentasjon, Kunnskapsstatus, Begrunnelse, Tolkningsargumenter,
        string.IsNullOrWhiteSpace(Status) ? RegelIde.Data.Strukturkanter.ManueltForeslatt : Status,
        string.IsNullOrWhiteSpace(OppdagelsesKilde) ? "manuell" : OppdagelsesKilde, Kommentar, GyldigFra, GyldigTil, KildeUtenforKorpusLenker,
        TekstTaggId, string.IsNullOrWhiteSpace(Lesning) ? null : Lesning);
}

/// <summary>[Ny, issue #378 A2] «Marker som generisk», valgfritt med binding for kandidatens rettskilde.</summary>
public sealed record MarkerGeneriskRequest(NavneformBindingRequest? Binding);

/// <summary>[Ny, issue #378] Avvisning av en binding — valgfri begrunnelse.</summary>
public sealed record AvvisNavneformBindingRequest(string? Begrunnelse);

/// <summary>[Ny, issue #378 B4] Opprett (eller finn) en generisk navneform for en term.</summary>
public sealed record GeneriskNavneformRequest(string Term);

/// <summary>[Ny, issue #386] Forespørsel for POST /api/begreper/{id}/omgjor-til-aktor. Se <see cref="OmgjoringTjeneste"/>.</summary>
public sealed record OmgjorTilAktorRequest(
    string Aktornavn, Guid? EksisterendeVirksomhetId, List<OmgjortNavneformRequest> Navneformer,
    string? Aktortype = null, UtsagnsgrunnlagRequest? AktortypeGrunnlag = null)
{
    public OmgjoringTilAktor TilSpesifikasjon() => new(Aktornavn, EksisterendeVirksomhetId,
        Navneformer.Select(n => new OmgjortNavneform(n.Term, n.Grunn, n.Grunnlag.TilGrunnlag(), n.ArverTaggene)).ToList(),
        Aktortype, AktortypeGrunnlag?.TilGrunnlag());
}

public sealed record OmgjortNavneformRequest(string Term, string Grunn, UtsagnsgrunnlagRequest Grunnlag, bool ArverTaggene = false);

public sealed record OmgjoringResultatDto(
    Guid BegrepId, VirksomhetDto Aktor, bool AktorVarNy, List<BegrepDto> Navneformer, int TaggerFlyttet, int TaggerUtvidet, int KanterFlyttet,
    Treffidentitet Navnetreff, Guid? AktortypeUtsagnId);

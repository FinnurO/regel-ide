import type {
  ApiFeil,
  BegrepBruktIRettskildeDto,
  Aktortype,
  BegrepDto,
  KommuneTilhorighetDto, VirksomhetTilhorighetDto,
  KompetanseViaKlasseDto,
  AktorHjemmelDto, AktorRettskilderDto, HjemmelArt, HjemmelGodkjentDto,
  KommunePlikterDto,
  Ordningstype,
  Plikttype,
  Begrepsnodetype,
  Kandidatnodetype,
  BegrepRequest,
  BegrepsforekomstDto,
  BegrepTaggetForekomstDto,
  BegrepDefinisjonRelasjonDto,
  BegrepDefinisjonRelasjonKandidatDto,
  BegrepDefinisjonRelasjonSveipResultatDto,
  SveipBegrepsforekomsterRequest,
  SveipBegrepsforekomsterResultatDto,
  GodkjennBegrepsforekomstRequest,
  GodkjennBegrepsforekomsterBatchRequest,
  BegrepsforekomstBatchRequest,
  BegrepsforekomstBatchResultatDto,
  HardslettBegrepsforekomsterResultatDto,
  BrukerDto,
  OppdaterBrukerRequest,
  OpprettBrukerRequest,
  DatasettDto,
  DatasettVerdiDto,
  BegrepsforslagDto,
  DokumentReferanseDto,
  HandlingDto,
  HandlingMedTjenesteDto,
  HandlingRegelverksreferanseDto,
  HandlingRegelverksreferanseForslagDto,
  KjorHandlingRegelverksreferanseforslagRequest,
  KjorHandlingRegelverksreferanseforslagResponsDto,
  HandlingRequest,
  HandlingTjenesteDto,
  KobleHandlingRequest,
  HendelseDto,
  HendelseRequest,
  KobleHendelseRequest,
  KobleBarnRequest,
  KobleLovreferanseRequest,
  KobleRegelverksreferanseRequest,
  KobleTaggTilEntitetRequest,
  KodelisteDto,
  KodelisteKodeDto,
  KjedeDto,
  Spor,
  BarnehagedemoSjekklisteDto,
  KjedeoversiktDto,
  KodelisteRequest,
  KjorForslagRequest,
  KjorForslagResponsDto,
  KjorHandlingsforslagRequest,
  TjenesteMedHandlingerDto,
  KunnskapsbibliotekFilDto,
  KunnskapsbibliotekLenkeDto,
  KildefeilDto,
  KildefeilRegistreringDto,
  LovdataImportstatusDto,
  LovdataImportstatusHistorikkDto,
  LovdataKatalogTreffDto,
  LovdataResynkKjoringDto,
  LovdataResynkInnstillingDto,
  KjorNyeKilderSveipResultatDto,
  OppdaterLovdataResynkInnstillingRequest,
  LeggTilKodeRequest,
  LeggTilLenkeRequest,
  LeggTilVilkarInputRequest,
  OppdaterRettskildeIrrelevantRequest,
  OppdaterRettskildeMetadataRequest,
  OppdaterUnntakRequest,
  OppdaterVilkarstreKommentarRequest,
  OpprettHandbokRequest,
  OpprettKapittelNodeRequest,
  OpprettKommentarNodeRequest,
  OpprettTekstTaggRequest,
  OpprettUnntakRequest,
  OpprettVilkarstreKommentarRequest,
  ProveniensDto,
  PubliserKommentarRequest,
  RedigerKommentarNodeRequest,
  RegelnodeBarnDto,
  RegelnodeDto,
  RegelnodeRequest,
  NettsideLenkeMedMalDto,
  NettsideStiDto,
  RettskildeDetalj,
  RettskildeEndringDto,
  RettskildeHjemletForDto,
  HjemmelsstatusDto,
  RettskildeHjemmelDto,
  RettskildeHjemmelRelasjonDto,
  RettskildeNodeDto,
  RettskildeReferanseDto,
  RettskildeSammendrag,
  ImportRettighetRequest,
  AvhengighetsgrafDto,
  SettDatasettVerdiRequest,
  SettOperatorRequest,
  SettRevisjonsmerkeRequest,
  SettRotnodeRequest,
  SettStatusRequest,
  TaggKindKonfigurasjonDto,
  Navneformgrunn,
  OppdaterNavnekandidatRequest,
  KoblNavnekandidatTilVirksomhetRequest,
  NavnekandidatKoblingResultatDto,
  NavnekandidatManuellRequest,
  KoblNavnekandidatTilMyndighetstildelingRequest,
  NavnekandidatMyndighetstildelingResultatDto,
  KoblNavnekandidatTilRelasjonRequest,
  NavnekandidatRelasjonResultatDto,
  KoblNavnekandidatTilGruppeAvGruppeRequest,
  NavnekandidatGruppeAvGruppeResultatDto,
  NavnekandidatFastGruppebegrepResultatDto,
  TekstTaggDto,
  TjenesteDto,
  TjenesteUriSvarDto,
  TjenesteReferanseDto,
  TjenesteRegelverksreferanseDto,
  TjenesteRegelverksreferanseForslagDto,
  KjorRegelverksreferanseforslagRequest,
  KjorRegelverksreferanseforslagResponsDto,
  RettskildeStatistikkDto,
  TjenesteavhengighetDto,
  TjenesteavhengighetRequest,
  RelasjonsTypeKonfigurasjonDto,
  StrukturkantDto,
  StrukturkantForhandsvisningDto,
  StrukturforslagRapport,
  StrukturkantRequest,
  Strukturkantkategori,
  TjenesteTverrTenantTreffDto,
  TjenesteforslagDto,
  TjenesteforslagBatchRequest,
  TjenesteforslagBatchResultatDto,
  TjenesteforslagSlettBatchResultatDto,
  MittForslagDto,
  BegrepsforslagBatchRequest,
  BegrepsforslagBatchResultatDto,
  HandbokRettskildeomfangDto,
  TjenesteRequest,
  UnntakDto,
  VeiledningDto,
  VilkarDto,
  VilkarRequest,
  VilkarstreKommentarDto,
  VirksomhetDto,
  OpprettVirksomhetRequest,
  VirksomhetSlettOversiktDto,
  BrregEnhetDto,
  VirksomhetsbegrepDto,
  NavneformforslagRapport, EtterfyllingRapport, AktortypeUtsagnDto,
  VirksomhetWhereUsedDto,
  KiOppdagelseRequest,
  KiOppdagelseSamletResultatDto,
  AktorkoListe,
  AktorkoFordeling,
  AktorkoDetalj,
  AktorkoGodkjenningRequest,
  AktorkoKoblingRequest,
  AktorkoKvittering,
  GeneriskOmtaleRapport,
  KiForslagKoRadDto,
  KoblNavnekandidatTilGruppemedlemskapRequest,
  NavnekandidatGruppemedlemskapResultatDto,
  VirksomhetKandidatDto,
  SveipVirksomhetKandidaterRequest,
  SveipVirksomhetKandidaterResultatDto,
  VirksomhetKandidatBatchRequest,
  VirksomhetKandidatBatchResultatDto,
  HardslettVirksomhetKandidaterResultatDto,
  NavnekandidatDto,
  SveipNavnekandidaterRequest,
  SveipNavnekandidaterResultatDto,
  NavnekandidatBatchRequest,
  NavnekandidatBatchResultatDto,
  NavnekandidatSlettBatchResultatDto,
  KoblNavnekandidaterTilVirksomhetBatchRequest,
  NavnekandidatGruppeBatchRequest,
  SlettNavnekandidaterResultatDto,
  VisningsinnstillingInput,
  AktorsveipRapport, GeneriskNavneformOversikt, GeneriskTaggOppslag, TaggOppslagDto, GeneriskKandidatkontekst, NavneformBindingRequest, UtledetMedlemskapDto, KlassegrunnlagDto,
  FunnDto,
  FunnTilgangDto,
  FunnVurderingspunktInn,
  FunnKoblingInn,
  NyttFunnInn,
  ForhandRelasjoner, ForhandRelasjonsforslag,
  TilVurderingDto,
  KommunemasterDekningDto,
  KommunensTjenesterDto,
} from './types';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5187';

/**
 * Bygger URL-en for et API-kall.
 *
 * Er API_BASE satt (vite dev mot et API på annen port) brukes den absolutt, som før. Er den tom
 * — altså API og SPA fra samme origin, som i containeren — gjøres stien relativ, slik at den
 * løses mot <base href> og treffer riktig også når appen står under et sti-prefiks. Med en
 * rot-absolutt "/api/..." ville kallet gått utenfor appen og gitt 404 i app-clusteret.
 */
export function apiUrl(path: string): string {
  return API_BASE ? `${API_BASE}${path}` : path.replace(/^\//, '');
}
const BRUKER_ID_LAGRINGSNOKKEL = 'regelide.brukerId';

export class ApiError extends Error {
  public status: number;
  constructor(message: string, status: number) {
    super(message);
    this.status = status;
  }
}

export function hentValgtBrukerId(): string | null {
  return localStorage.getItem(BRUKER_ID_LAGRINGSNOKKEL);
}

export function settValgtBrukerId(brukerId: string | null) {
  if (brukerId) localStorage.setItem(BRUKER_ID_LAGRINGSNOKKEL, brukerId);
  else localStorage.removeItem(BRUKER_ID_LAGRINGSNOKKEL);
}

/** [Ny, #440 PR 2] POST med JSON-kropp. */
function jsonPost(body: unknown): RequestInit {
  return { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) };
}

async function kall<T>(path: string, init?: RequestInit): Promise<T> {
  const brukerId = hentValgtBrukerId();
  const headers = new Headers(init?.headers);
  if (brukerId && !headers.has('X-Bruker-Id')) headers.set('X-Bruker-Id', brukerId);

  const svar = await fetch(apiUrl(path), { ...init, headers });
  if (!svar.ok) {
    let melding = `${svar.status} ${svar.statusText}`;
    try {
      const feil = (await svar.json()) as ApiFeil;
      if (feil?.feil) melding = feil.feil;
    } catch {
      // ikke JSON — behold statusteksten
    }
    throw new ApiError(melding, svar.status);
  }
  if (svar.status === 204) return undefined as T;
  return (await svar.json()) as T;
}

/**
 * [Ny, 2026-09-03, issue #131] «Vis kilde» — GET /api/rettskilder/{id}/kilde returnerer den rå
 * kilde-HTML-en som ren tekst (`text/html`), IKKE json — kan derfor ikke gå via `kall<T>` over, som
 * alltid `.json()`-parser svaret. Returnerer `null` (ikke en kastet ApiError) for en bekreftet
 * forventet 404 ("ingen rå kilde lagret ennå", se endepunktets doc-kommentar i Program.cs) — kalleren
 * skal vise "ingen kilde tilgjengelig", ikke en feilmelding, for dette tilfellet spesifikt.
 */
async function hentRettskildeKildeTekst(id: string): Promise<string | null> {
  const svar = await fetch(apiUrl(`/api/rettskilder/${id}/kilde`));
  if (svar.status === 404) return null;
  if (!svar.ok) {
    let melding = `${svar.status} ${svar.statusText}`;
    try {
      const feil = (await svar.json()) as ApiFeil;
      if (feil?.feil) melding = feil.feil;
    } catch {
      // ikke JSON — behold statusteksten
    }
    throw new ApiError(melding, svar.status);
  }
  return svar.text();
}

export const api = {
  // ?inkluderIrrelevante=true (2026-08-30) — utelatt/false ekskluderer ErIrrelevant-markerte kilder
  // stille fra standardvisningen, se RettskilderListe.tsx.
  hentRettskilder: (virksomhetId?: string, inkluderIrrelevante?: boolean) => {
    const params = new URLSearchParams();
    if (virksomhetId) params.set('virksomhetId', virksomhetId);
    if (inkluderIrrelevante) params.set('inkluderIrrelevante', 'true');
    const query = params.toString();
    return kall<RettskildeSammendrag[]>(`/api/rettskilder${query ? `?${query}` : ''}`);
  },

  // [Ny, issue #256, 2026-09-10] Batch-oppslag for et KONKRET sett IDer — i stedet for å hente hele
  // det synlige korpuset (5899 rader, 2,6 MB, 1,9 s målt live) bare for titler til et lite utvalg.
  // POST (ikke GET+querystring) — et forsøk med repeterte ?ider=-parametre feilet live når settet ble
  // stort (190+ distinkte rettskilder i én kandidatkø): Kestrel avviste den lange querystringen med
  // `net::ERR_FAILED`, ingen HTTP-statuskode i det hele tatt.
  hentRettskilderForIder: (ider: readonly string[]) =>
    kall<RettskildeSammendrag[]>('/api/rettskilder/oppslag', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ ider }),
    }),

  hentRettskilde: (id: string) => kall<RettskildeDetalj>(`/api/rettskilder/${id}`),

  hentRettskildeKilde: hentRettskildeKildeTekst,

  hentNoder: (id: string) => kall<RettskildeNodeDto[]>(`/api/rettskilder/${id}/noder`),

  hentReferanser: (id: string) => kall<RettskildeReferanseDto[]>(`/api/rettskilder/${id}/referanser`),

  hentHjemmel: (id: string) => kall<RettskildeHjemmelDto[]>(`/api/rettskilder/${id}/hjemmel`),

  hentHjemmelFor: (id: string) => kall<RettskildeHjemletForDto[]>(`/api/rettskilder/${id}/hjemmel-for`),
  // [Ny, issue #472 PR 1] Statusen per hjemmel og den samlede statusen (regnet ut, ikke lagret).
  hentHjemmelsstatus: (id: string) => kall<HjemmelsstatusDto>(`/api/rettskilder/${id}/hjemmelsstatus`),

  // [Ny, issue #193] Departement-filterets nedtrekksliste — avledet fra faktiske data server-side.
  hentDepartementer: () => kall<string[]>('/api/rettskilder/departementer'),

  // [Ny, issue #193] Bulk-hjemmelrelasjoner for departement→lov→forskrift-hierarkiet (tredje fane i
  // RettskilderListe.tsx) — ett kall for HELE korpuset i stedet for ett /hjemmel-for-kall per lov.
  hentHjemmelrelasjoner: () => kall<RettskildeHjemmelRelasjonDto[]>('/api/rettskilder/hjemmelrelasjoner'),

  hentRettskildeEndringer: (id: string) => kall<RettskildeEndringDto[]>(`/api/rettskilder/${id}/endringer`),

  opprettNodeReferanse: (rettskildeId: string, nodeId: string, request: KobleLovreferanseRequest) =>
    kall<RettskildeReferanseDto>(`/api/rettskilder/${rettskildeId}/noder/${nodeId}/referanser`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernNodeReferanse: (rettskildeId: string, referanseId: string) =>
    kall<void>(`/api/rettskilder/${rettskildeId}/referanser/${referanseId}`, { method: 'DELETE' }),

  hentReferertAvTjenester: (id: string) =>
    kall<TjenesteReferanseDto[]>(`/api/rettskilder/${id}/referert-av-tjenester`),

  hentReferertAvDokumenter: (id: string) =>
    kall<DokumentReferanseDto[]>(`/api/rettskilder/${id}/referert-av-dokumenter`),

  /** [Ny, issue #286] «Denne loven forvaltes av X virksomheter, har Y begrep, har Z tjenester». */
  hentRettskildeStatistikk: (id: string) =>
    kall<RettskildeStatistikkDto>(`/api/rettskilder/${id}/statistikk`),

  oppdaterRettskildeMetadata: (id: string, request: OppdaterRettskildeMetadataRequest) =>
    kall<RettskildeDetalj>(`/api/rettskilder/${id}/metadata`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterRettskildeIrrelevant: (id: string, request: OppdaterRettskildeIrrelevantRequest) =>
    kall<RettskildeDetalj>(`/api/rettskilder/${id}/irrelevant`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentTagger: (rettskildeId: string) => kall<TekstTaggDto[]>(`/api/rettskilder/${rettskildeId}/tagger`),

  opprettTagg: (rettskildeId: string, request: OpprettTekstTaggRequest) =>
    kall<TekstTaggDto>(`/api/rettskilder/${rettskildeId}/tagger`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  slettTagg: (rettskildeId: string, taggId: string) =>
    kall<void>(`/api/rettskilder/${rettskildeId}/tagger/${taggId}`, { method: 'DELETE' }),

  kobleTaggTilEntitet: (rettskildeId: string, taggId: string, request: KobleTaggTilEntitetRequest) =>
    kall<TekstTaggDto>(`/api/rettskilder/${rettskildeId}/tagger/${taggId}/koble`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentBrukere: () => kall<BrukerDto[]>('/api/brukere'),
  hentOppsett: () => kall<{ autentisering: 'testbruker' | 'altinn' }>('/api/oppsett'),
  hentMeg: () => kall<BrukerDto>('/api/meg'),

  opprettBruker: (request: OpprettBrukerRequest) =>
    kall<BrukerDto>('/api/brukere', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterBruker: (id: string, request: OppdaterBrukerRequest) =>
    kall<BrukerDto>(`/api/brukere/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // Innlogget brukers visningsinnstillinger for Tjeneste-siden (2026-08-27) — per bruker, se VisningsinnstillingInput.
  hentTjenesteVisningsinnstillinger: () => kall<VisningsinnstillingInput>('/api/brukere/meg/tjeneste-visning'),

  lagreTjenesteVisningsinnstillinger: (request: VisningsinnstillingInput) =>
    kall<VisningsinnstillingInput>('/api/brukere/meg/tjeneste-visning', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentVirksomheter: () => kall<VirksomhetDto[]>('/api/virksomheter'),

  // [ENDRET, issue #385] visAvviste tar med avviste navneforslag.
  hentVirksomhetsbegrep: (virksomhetId: string, visAvviste = false) =>
    kall<VirksomhetsbegrepDto[]>(`/api/virksomheter/${virksomhetId}/begrep${visAvviste ? '?visAvviste=true' : ''}`),

  // ---------- [Ny, issue #385] Aktøridentitet ----------
  /** AC1: forslag til gjeldende navneform fra lovteksten. `skriv` = lagre forslagene; ellers tørrkjøring. */
  foreslaNavneformer: (skriv: boolean) =>
    kall<NavneformforslagRapport>(`/api/aktorer/navneformforslag?skriv=${skriv}`, { method: 'POST' }),
  /** Johanns presisering: kilde og tagg for treff som alt finnes (strukturkanter). */
  etterfyllKildeOgTagger: (skriv: boolean) =>
    kall<EtterfyllingRapport>(`/api/aktorer/etterfyll-kilde-og-tagger?skriv=${skriv}`, { method: 'POST' }),
  godkjennNavneform: (id: string) => kall<VirksomhetsbegrepDto>(`/api/virksomhetsbegrep/${id}/godkjenn`, { method: 'POST' }),
  avvisNavneform: (id: string, begrunnelse: string | null) =>
    kall<{ antallTaggerSlettet: number }>(`/api/virksomhetsbegrep/${id}/avvis`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse }),
    }),
  hentAktortypeUtsagn: (virksomhetId: string, visAvviste = false) =>
    kall<AktortypeUtsagnDto[]>(`/api/virksomheter/${virksomhetId}/aktortype-utsagn${visAvviste ? '?visAvviste=true' : ''}`),
  godkjennAktortypeUtsagn: (id: string) => kall<AktortypeUtsagnDto>(`/api/aktortype-utsagn/${id}/godkjenn`, { method: 'POST' }),
  avvisAktortypeUtsagn: (id: string, begrunnelse: string | null) =>
    kall<AktortypeUtsagnDto>(`/api/aktortype-utsagn/${id}/avvis`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse }),
    }),

  /** [Ny, navneform-kjede-runden, 2026-09-08] «Where used» for én virksomhet i ETT kall — hvor
   * navneformene er tagget, og hvilket gruppebegrep hver myndighetstildeling gjelder. Bulk framfor ett
   * /api/begreper/{id}/taggede-forekomster-kall per navneform, samme prinsipp som
   * `hentHjemmelrelasjoner`. */
  hentVirksomhetWhereUsed: (virksomhetId: string) =>
    kall<VirksomhetWhereUsedDto>(`/api/virksomheter/${virksomhetId}/where-used`),

  /** `navneformgrunn` er valgfri (utelatt/null = uspesifisert) — se `Navneformgrunn` i types.ts. */
  opprettVirksomhetsbegrep: (request: {
    virksomhetId: string; term: string; skosUrl: string | null; navneformgrunn?: Navneformgrunn | null;
  }) =>
    kall<VirksomhetsbegrepDto>('/api/virksomhetsbegrep', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // [FJERNET, issue #311] hentMyndighetstildelingerForVirksomhet — se hentStrukturkanter.

  /** ALLE gruppebegrep på tvers av lover — søk/velg-grunnlag for LeggTilMyndighetstildelingForm. */
  hentGruppebegrep: () => kall<VirksomhetsbegrepDto[]>('/api/gruppebegrep'),

  // [FJERNET, issue #311] opprettMyndighetstildeling, hentMyndighetstildelingerForGruppebegrep,
  // hentMedlemsgrupper, hentOverordnedeGrupper og opprettGruppeMedlemskap. Alle tilhørigheter er
  // strukturkanter: hentStrukturkanter({ begrepId }) og opprettStrukturkant (kategori M/I).
  // (Lesefasadene /api/gruppebegrep/{id}/tildelinger m.fl. står igjen på serveren for nettside-eksporten.)

  /** Departement-virksomhet-lenke (2026-08-30) — gjeldende lover/forskrifter der AnsvarligDepartement eksakt matcher denne virksomhetens navn. */
  hentRettskilderAnsvarligFor: (virksomhetId: string) =>
    kall<RettskildeSammendrag[]>(`/api/virksomheter/${virksomhetId}/rettskilder-ansvarlig-for`),

  /** [Ny, issue #215] Motstykket til «ansvarlig for», og et ANNET spørsmål: KD har
   * departementsansvaret for NTNUs ph.d.-forskrift, NTNU har fastsatt den. */
  hentRettskilderFastsattAv: (virksomhetId: string) =>
    kall<RettskildeSammendrag[]>(`/api/virksomheter/${virksomhetId}/rettskilder-fastsatt-av`),

  hentVentendeKandidater: (virksomhetId: string) =>
    kall<VirksomhetKandidatDto[]>(`/api/virksomhet-kandidater?virksomhetId=${virksomhetId}`),

  /** Full kandidatliste-UI (kravspek §4.2 pkt. 3) — status='Alle' fjerner statusfiltreringen helt. */
  hentVirksomhetKandidater: (filter: { virksomhetId?: string; rettskildeId?: string; status?: string }) => {
    const parametre = new URLSearchParams();
    if (filter.virksomhetId) parametre.set('virksomhetId', filter.virksomhetId);
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    if (filter.status) parametre.set('status', filter.status);
    const sok = parametre.toString();
    return kall<VirksomhetKandidatDto[]>(`/api/virksomhet-kandidater${sok ? `?${sok}` : ''}`);
  },

  sveipVirksomhetKandidater: (request: SveipVirksomhetKandidaterRequest) =>
    kall<SveipVirksomhetKandidaterResultatDto>('/api/virksomhet-kandidater/sveip', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  godkjennVirksomhetKandidaterBatch: (request: VirksomhetKandidatBatchRequest) =>
    kall<VirksomhetKandidatBatchResultatDto>('/api/virksomhet-kandidater/godkjenn-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  avvisVirksomhetKandidaterBatch: (request: VirksomhetKandidatBatchRequest) =>
    kall<VirksomhetKandidatBatchResultatDto>('/api/virksomhet-kandidater/avvis-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hardslettVirksomhetKandidat: (id: string) =>
    kall<void>(`/api/virksomhet-kandidater/${id}`, { method: 'DELETE' }),

  /** [Ny] Massehardsletting — KUN 'Avvist'-rader rammes, uansett filter (backend tvinger dette, se
   * VirksomhetKandidatTjeneste.HardslettAlleAvvisteAsync) — til forskjell fra slettAlleNavnekandidater
   * under, som aksepterer et fritt statusfilter fordi den entiteten ikke har noen sidevirkning å
   * beskytte. Status sendes derfor bevisst IKKE med her — klienten har ingen gyldig verdi å tilby utover
   * det backend allerede tvinger. */
  hardslettAlleAvvisteVirksomhetKandidater: (filter: { virksomhetId?: string; rettskildeId?: string }) => {
    const parametre = new URLSearchParams();
    if (filter.virksomhetId) parametre.set('virksomhetId', filter.virksomhetId);
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    const sok = parametre.toString();
    return kall<HardslettVirksomhetKandidaterResultatDto>(`/api/virksomhet-kandidater${sok ? `?${sok}` : ''}`, { method: 'DELETE' });
  },

  /** [Ny, issue #310] Aktørtype — null = tilbake til uavklart.
   * [ENDRET, issue #353] + ordningstype: bare sammen med 'ordning' (ellers 400). Settes en annen aktørtype, sendes null —
   * serveren nullstiller den uansett (den finnes bare på en ordning). */
  settVirksomhetAktortype: (id: string, aktortype: Aktortype | null, ordningstype: Ordningstype | null = null) =>
    kall<VirksomhetDto>(`/api/virksomheter/${id}/aktortype`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ aktortype, ordningstype: aktortype === 'ordning' ? ordningstype : null }),
    }),

  /** [Ny, issue #310] Setter nodetypen på et begrep med gruppefunksjon (reklassifisering for hånd). */
  settNodetype: (begrepId: string, nodetype: Begrepsnodetype) =>
    kall<BegrepDto>(`/api/gruppebegrep/${begrepId}/nodetype`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ nodetype }),
    }),

  settVirksomhetForvaltningsniva: (id: string, forvaltningsniva: string | null) =>
    kall<VirksomhetDto>(`/api/virksomheter/${id}/forvaltningsniva`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ forvaltningsniva }),
    }),

  /** [Ny, 2026-08-30] Opprett en virksomhet med KUN navn — for aktører uten egen Brreg-registrering
   * (f.eks. Kystvakten, del av Forsvaret). */
  opprettVirksomhet: (request: OpprettVirksomhetRequest) =>
    kall<VirksomhetDto>('/api/virksomheter', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, 2026-08-29, docs/13-backlog.md §9] Fritekstsøk mot Brreg — for å finne og opprette
   * virksomheter som mangler i katalogen. */
  sokBrreg: (tekst: string) => kall<BrregEnhetDto[]>(`/api/virksomheter/brreg-sok?q=${encodeURIComponent(tekst)}`),

  opprettVirksomhetFraBrreg: (organisasjonsnummer: string) =>
    kall<VirksomhetDto>('/api/virksomheter/fra-brreg', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ organisasjonsnummer }),
    }),

  /** [Ny, issue #157] Oversikt over ALT som rammes av en kaskadesletting — hentes FØR bekreftelsesdialogen vises. */
  hentVirksomhetSlettOversikt: (id: string) =>
    kall<VirksomhetSlettOversiktDto>(`/api/virksomheter/${id}/slett-oversikt`),

  /** [Ny, issue #157] Kaskadesletter virksomheten og ALT tilknyttet. `bekreft` MÅ være `true` — uten
   * det (default) svarer backend 400 med oversikten i stedet for å slette noe ("ingen stille
   * destruksjon"), men frontend skal ALLTID ha vist `hentVirksomhetSlettOversikt` og fått et eksplisitt
   * klikk fra brukeren FØR dette kalles i det hele tatt. */
  slettVirksomhet: (id: string) =>
    kall<void>(`/api/virksomheter/${id}?bekreft=true`, { method: 'DELETE' }),

  godkjennVirksomhetKandidat: (id: string) =>
    kall<VirksomhetKandidatDto>(`/api/virksomhet-kandidater/${id}/godkjenn`, { method: 'POST' }),

  avvisVirksomhetKandidat: (id: string) =>
    kall<VirksomhetKandidatDto>(`/api/virksomhet-kandidater/${id}/avvis`, { method: 'POST' }),

  /** [Ny, docs/13-backlog.md §9] Oppdagelsesmekanismen — komplementær til virksomhet-kandidatene over. */
  hentNavnekandidater: (filter: {
    rettskildeId?: string; status?: string; kategori?: string; behandletAutomatisk?: boolean;
    /** [Ny, konfidens-runden, 2026-09-09] 'hoy' | 'lav' | 'ingen' (ikke klassifisert). */
    konfidens?: string;
    /** [Ny, issue #285] 'ki-fri-sveip' viser KUN KI-oppdagede kandidater — se KiOppdagelseKo.tsx. */
    oppdagelsesKilde?: string;
  }) => {
    const parametre = new URLSearchParams();
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    if (filter.status) parametre.set('status', filter.status);
    if (filter.kategori) parametre.set('kategori', filter.kategori);
    if (filter.konfidens) parametre.set('konfidens', filter.konfidens);
    if (filter.oppdagelsesKilde) parametre.set('oppdagelsesKilde', filter.oppdagelsesKilde);
    // [Ny, 2026-09-04] Skiller "Avvist automatisk" (SNL/SSR selv, BehandletAv tom) fra "Avvist manuelt"
    // (en saksbehandler, BehandletAv satt) — kun meningsfullt sammen med status='Avvist', se backend-
    // kommentaren (NavnekandidatOppdagelseTjeneste.ListerAsync).
    if (filter.behandletAutomatisk !== undefined) parametre.set('behandletAutomatisk', String(filter.behandletAutomatisk));
    const sok = parametre.toString();
    return kall<NavnekandidatDto[]>(`/api/navnekandidater${sok ? `?${sok}` : ''}`);
  },

  sveipNavnekandidater: (request: SveipNavnekandidaterRequest) =>
    kall<SveipNavnekandidaterResultatDto>('/api/navnekandidater/sveip', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, navnekandidat-wizard-runden, 2026-09-07] ÉN kandidatrad, uansett status — wizarden er en
   * dypt lenkbar egen side og skal ikke hente hele køen for å finne én rad. */
  hentNavnekandidat: (id: string) => kall<NavnekandidatDto>(`/api/navnekandidater/${id}`),

  /** [Ny, navnekandidat-wizard-runden, 2026-09-07] Retter teksten/kategorien. Virker UANSETT status,
   * og setter en 'Avvist' rad tilbake til 'Venter' (issue #203 pkt. 1). */
  oppdaterNavnekandidat: (id: string, request: OppdaterNavnekandidatRequest) =>
    kall<NavnekandidatDto>(`/api/navnekandidater/${id}`, {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, navnekandidat-wizard-runden, 2026-09-07] Lukker kjeden: navneform (med navneformgrunn) +
   * status 'Godkjent' + en TekstTagg som faktisk peker på virksomheten. */
  koblNavnekandidatTilVirksomhet: (id: string, request: KoblNavnekandidatTilVirksomhetRequest) =>
    kall<NavnekandidatKoblingResultatDto>(`/api/navnekandidater/${id}/kobl-til-virksomhet`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, gruppemedlemskap-runden, 2026-09-08, issue #164] Som `koblNavnekandidatTilVirksomhet`, pluss
   * en myndighetstildeling som gjør virksomheten medlem av gruppebegrepet — hjemlet i kandidatens
   * EGEN rettskilde. Idempotent. */
  koblNavnekandidatTilGruppemedlemskap: (id: string, request: KoblNavnekandidatTilGruppemedlemskapRequest) =>
    kall<NavnekandidatGruppemedlemskapResultatDto>(`/api/navnekandidater/${id}/kobl-til-gruppemedlemskap`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC1-4] Manuell inngangsdør —
   * GET-or-create på (RettskildeId, NodeEid, StartOffset), samme idempotens som sveipet. Kalt fra
   * TagTekst-tag-linjens «Behandle som organ/gruppe →»-knapp i RettskildeDetalj. */
  opprettManuellNavnekandidat: (request: NavnekandidatManuellRequest) =>
    kall<NavnekandidatDto>('/api/navnekandidater/manuell', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC5/AC6] Det valgfrie «Rolle
   * tildelt her»-steget — speil av koblNavnekandidatTilGruppemedlemskap, men for et fritt valgt
   * rollebegrep + eget paragrafspenn/vilkår, uten gruppekoblingen. Idempotent. */
  koblNavnekandidatTilMyndighetstildeling: (id: string, request: KoblNavnekandidatTilMyndighetstildelingRequest) =>
    kall<NavnekandidatMyndighetstildelingResultatDto>(`/api/navnekandidater/${id}/kobl-til-myndighetstildeling`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC7/AC8, #263 AC2/AC3] Det
   * valgfrie «Relasjon til annen virksomhet»-steget — «Minimalt»-nivå snarvei til den eksisterende
   * relasjonsmekanismen, ingen automatisk mønstergjenkjenning. Idempotent. */
  koblNavnekandidatTilRelasjon: (id: string, request: KoblNavnekandidatTilRelasjonRequest) =>
    kall<NavnekandidatRelasjonResultatDto>(`/api/navnekandidater/${id}/kobl-til-relasjon`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC9] Gruppe-av-gruppe fra
   * veiviserens gruppe-spor — oppretter gruppebegrepet OG medlemskapet i én atomisk handling. */
  koblNavnekandidatTilGruppeAvGruppe: (id: string, request: KoblNavnekandidatTilGruppeAvGruppeRequest) =>
    kall<NavnekandidatGruppeAvGruppeResultatDto>(`/api/navnekandidater/${id}/kobl-til-gruppe-av-gruppe`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [ENDRET, issue #310] `nodetype` er påkrevd for en 'gruppe'-kandidat (uavklart type), valgfri ellers. */
  godkjennNavnekandidat: (id: string, nodetype?: Kandidatnodetype) =>
    kall<NavnekandidatDto>(
      `/api/navnekandidater/${id}/godkjenn${nodetype ? `?nodetype=${nodetype}` : ''}`, { method: 'POST' }),

  /** [Ny, issue #298 AC3] Alternativet til godkjennNavnekandidat for 'gruppe'-kandidater: oppretter
   * (eller gjenbruker) et gruppebegrep UTEN lovkilde — fast, nasjonalt, delt på tvers av alle lover. */
  godkjennNavnekandidatSomFastGruppebegrep: (id: string, nodetype?: Kandidatnodetype) =>
    kall<NavnekandidatFastGruppebegrepResultatDto>(
      `/api/navnekandidater/${id}/godkjenn-som-fast-gruppebegrep${nodetype ? `?nodetype=${nodetype}` : ''}`,
      { method: 'POST' }),

  // [ENDRET, issue #385 AC7] Valgfri begrunnelse («ikke en aktør, fordi …»).
  avvisNavnekandidat: (id: string, begrunnelse?: string | null) =>
    kall<NavnekandidatDto>(`/api/navnekandidater/${id}/avvis`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse: begrunnelse ?? null }),
    }),

  godkjennNavnekandidaterBatch: (request: NavnekandidatBatchRequest) =>
    kall<NavnekandidatBatchResultatDto>('/api/navnekandidater/godkjenn-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  avvisNavnekandidaterBatch: (request: NavnekandidatBatchRequest) =>
    kall<NavnekandidatBatchResultatDto>('/api/navnekandidater/avvis-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, issue #299 AC3/AC4] «Behandle gruppen» for 'virksomhet'-kandidater (NavnekandidaterListe.tsx
   * sin grupperte visning) — SAMME valgte/opprettede virksomhet kobles til ALLE `ider` i ett kall. */
  koblNavnekandidaterTilVirksomhetBatch: (request: KoblNavnekandidaterTilVirksomhetBatchRequest) =>
    kall<NavnekandidatBatchResultatDto>('/api/navnekandidater/kobl-til-virksomhet-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, issue #299 AC3/AC4] «Behandle gruppen» for 'gruppe'/'administrativ_inndeling'-kandidater — ETT
   * delt begrep (opprettet/gjenbrukt per rettskilde, eller totalt når `fast`) kobles til ALLE `ider`. */
  godkjennNavnekandidaterGruppeBatch: (request: NavnekandidatGruppeBatchRequest) =>
    kall<NavnekandidatBatchResultatDto>('/api/navnekandidater/godkjenn-gruppe-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, 2026-08-30] Ekte sletting av ÉN rad, uansett status — se backend-kommentaren
   * (NavnekandidatOppdagelseTjeneste.SlettAsync) for hvorfor. */
  slettNavnekandidat: (id: string) =>
    kall<void>(`/api/navnekandidater/${id}`, { method: 'DELETE' }),

  /** [Ny, «flytt Slett inn i massehandling-raden», 2026-09-02] Sletting av et PRESIST avkrysset utvalg
   * — komplementær til slettAlleNavnekandidater under (filter-basert). Samme «ider»-request-form som
   * godkjenn-/avvisNavnekandidaterBatch over (NavnekandidatBatchRequest), men egen resultat-DTO uten
   * `resultat`-felt (en slettet rad har ingen ny DTO å returnere). */
  slettNavnekandidaterBatch: (request: NavnekandidatBatchRequest) =>
    kall<NavnekandidatSlettBatchResultatDto>('/api/navnekandidater/slett-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, 2026-08-30] Massesletting, valgfritt filtrert (samme filterparametre som hentNavnekandidater
   * over) — utelatt status betyr her "ingen statusfilter" (slett ALLE statuser), IKKE
   * hentNavnekandidater sin "utelatt = kun Venter"-standard. Server-side RemoveRange, ikke N separate
   * kall — nødvendig for ytelse ved tusenvis av kandidater (docs-kommentar i NavnekandidaterListe.tsx). */
  slettAlleNavnekandidater: (filter: {
    status?: string; kategori?: string; rettskildeId?: string; behandletAutomatisk?: boolean;
  }) => {
    const parametre = new URLSearchParams();
    if (filter.status) parametre.set('status', filter.status);
    if (filter.kategori) parametre.set('kategori', filter.kategori);
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    // Samme skille som hentNavnekandidater over — uten dette ville "Slett alle" på "Avvist automatisk"-
    // fanen stille også slettet manuelt avviste rader den ikke viser (begge deler Status="Avvist").
    if (filter.behandletAutomatisk !== undefined) parametre.set('behandletAutomatisk', String(filter.behandletAutomatisk));
    const sok = parametre.toString();
    return kall<SlettNavnekandidaterResultatDto>(`/api/navnekandidater${sok ? `?${sok}` : ''}`, { method: 'DELETE' });
  },

  // ---------- Begrepsforekomster — begrepsoppdagelse (M1/M11), docs/24 ----------

  /** Kandidatliste — utelatt status betyr her (som på serveren) "kun 'Venter'", 'Alle' fjerner statusfiltreringen helt. */
  hentBegrepsforekomster: (filter: { rettskildeId?: string; monsterId?: string; status?: string; konfidens?: string }) => {
    const parametre = new URLSearchParams();
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    if (filter.monsterId) parametre.set('monsterId', filter.monsterId);
    if (filter.status) parametre.set('status', filter.status);
    // [Ny, kandidatside-runden, 2026-09-09, issue #167] Serverfilteret har ligget i endepunktet siden
    // #222 uten at noen klient sendte parameteren — det er nettopp M11-radene med lav konfidens som
    // er en arbeidsliste i seg selv, se filterkommentaren i Begrepskandidater.tsx.
    if (filter.konfidens) parametre.set('konfidens', filter.konfidens);
    const sok = parametre.toString();
    return kall<BegrepsforekomstDto[]>(`/api/begrepsforekomster${sok ? `?${sok}` : ''}`);
  },

  /** rettskildeId=null sveiper hele det importerte korpuset, satt snevrer inn til én rettskilde. */
  sveipBegrepsforekomster: (rettskildeId: string | null) =>
    kall<SveipBegrepsforekomsterResultatDto>('/api/begrepsforekomster/sveip', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ rettskildeId } satisfies SveipBegrepsforekomsterRequest),
    }),

  /** Oppretter/kobler et Begrep i angitt virksomhets register OG en ekte TekstTagg — se
   * BegrepsforekomstTjeneste-kommentaren for hvorfor virksomheten må velges eksplisitt her. */
  godkjennBegrepsforekomst: (id: string, virksomhetId: string) =>
    kall<BegrepsforekomstDto>(`/api/begrepsforekomster/${id}/godkjenn`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ virksomhetId } satisfies GodkjennBegrepsforekomstRequest),
    }),

  avvisBegrepsforekomst: (id: string) =>
    kall<BegrepsforekomstDto>(`/api/begrepsforekomster/${id}/avvis`, { method: 'POST' }),

  /** [Ny, kandidatside-runden, 2026-09-09, issue #216] Massegodkjenning — server-side batch med
   * per-rad-feilhåndtering, ikke N separate kall. `virksomhetId` gjelder hele utvalget. */
  godkjennBegrepsforekomsterBatch: (request: GodkjennBegrepsforekomsterBatchRequest) =>
    kall<BegrepsforekomstBatchResultatDto>('/api/begrepsforekomster/godkjenn-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  avvisBegrepsforekomsterBatch: (request: BegrepsforekomstBatchRequest) =>
    kall<BegrepsforekomstBatchResultatDto>('/api/begrepsforekomster/avvis-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** Hardsletting av ÉN rad — kun 'Avvist'-rader kan slettes (se backend-kommentaren:
   * en 'Godkjent' rad har en ekte tekst-tagg/et ekte begrep som ikke kan fjernes i etterkant). */
  slettBegrepsforekomst: (id: string) =>
    kall<void>(`/api/begrepsforekomster/${id}`, { method: 'DELETE' }),

  /** Massehardsletting, valgfritt filtrert på rettskilde (samme filterparametre som GET /) — KUN
   * 'Avvist'-rader rammes uansett (backend tvinger dette), samme mønster som
   * hardslettAlleAvvisteVirksomhetKandidater over. */
  slettAlleAvvisteBegrepsforekomster: (filter: { rettskildeId?: string }) => {
    const parametre = new URLSearchParams();
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    const sok = parametre.toString();
    return kall<HardslettBegrepsforekomsterResultatDto>(`/api/begrepsforekomster${sok ? `?${sok}` : ''}`, { method: 'DELETE' });
  },

  hentTaggKinds: () => kall<TaggKindKonfigurasjonDto[]>('/api/konfigurasjon/tagg-kinds'),

  importerFraLovdata: (datokode: string) =>
    kall<{ id: string }>('/api/rettskilder/lovdata', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ datokode }),
    }),

  sokLovdataKatalog: (q: string) =>
    kall<LovdataKatalogTreffDto[]>(`/api/lovdata-katalog/sok?q=${encodeURIComponent(q)}`),

  hentLovdataImportstatus: (importert?: boolean) =>
    kall<LovdataImportstatusDto[]>(`/api/lovdata-importstatus${importert !== undefined ? `?importert=${importert}` : ''}`),

  // ---------- Administrasjon-Lovdata-resynk (GitHub-issue #104) ----------

  hentLovdataResynkHistorikk: () => kall<LovdataResynkKjoringDto[]>('/api/administrasjon/lovdata-resynk'),

  startLovdataResynk: () => kall<LovdataResynkKjoringDto>('/api/administrasjon/lovdata-resynk', { method: 'POST' }),

  // [Ny, feillogg-runden, 2026-09-10, issue #201 del A]
  hentLovdataResynkFeiledeDokumenter: (kjoringId: string) =>
    kall<LovdataImportstatusHistorikkDto[]>(`/api/administrasjon/lovdata-resynk/${kjoringId}/feilede-dokumenter`),

  // [Ny, aksjonskrok-runden, 2026-09-10, issue #201 del B] Bekreftelsesknappen -- kjører IKKE automatisk.
  kjorLovdataResynkNyeKilderSveip: (kjoringId: string) =>
    kall<KjorNyeKilderSveipResultatDto>(`/api/administrasjon/lovdata-resynk/${kjoringId}/navnekandidat-sveip`, { method: 'POST' }),

  hentLovdataResynkInnstilling: () =>
    kall<LovdataResynkInnstillingDto>('/api/administrasjon/lovdata-resynk/innstilling'),

  oppdaterLovdataResynkInnstilling: (request: OppdaterLovdataResynkInnstillingRequest) =>
    kall<LovdataResynkInnstillingDto>('/api/administrasjon/lovdata-resynk/innstilling', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // ---------- Kildefeil (issue #249) — varig register over feil funnet i selve kilden ----------

  /** Utelatt status = alle statuser (samme "utelatt = ingen filter"-form som hentNavnekandidater). */
  // [Ny, issue #429] Funn til vurdering.
  // [Ny, issue #440 PR 1] Aktørkøen — bare lesing.
  hentAktorko: () => kall<AktorkoListe>('/api/aktorko'),
  hentAktorkoFordeling: () => kall<AktorkoFordeling>('/api/aktorko/fordeling'),
  /** [Ny, issue #517] Tellingene til startsiden «Til vurdering». Bare lesing. */
  hentTilVurdering: () => kall<TilVurderingDto>('/api/til-vurdering'),
  /** [Ny, barnehagedemoen PR 7] Sjekklista før demoen. */
  hentBarnehagedemoSjekkliste: () => kall<BarnehagedemoSjekklisteDto>('/api/til-vurdering/barnehagedemoen'),
  hentAktorkoNavn: (nokkel: string) => kall<AktorkoDetalj>(`/api/aktorko/${encodeURIComponent(nokkel)}`),
  /** [Ny, issue #440 PR 2] Skrivingen i aktørkøen. Hver handling er én transaksjon; svaret er kvitteringen. */
  godkjennAktorkoNavn: (nokkel: string, body: AktorkoGodkjenningRequest) =>
    kall<AktorkoKvittering>(`/api/aktorko/${encodeURIComponent(nokkel)}/godkjenn`, jsonPost(body)),
  aktorkoIkkeAktor: (nokkel: string, begrunnelse: string, forventetForekomster: number) =>
    kall<AktorkoKvittering>(`/api/aktorko/${encodeURIComponent(nokkel)}/ikke-aktor`, jsonPost({ begrunnelse, forventetForekomster })),
  aktorkoKoble: (nokkel: string, body: AktorkoKoblingRequest) =>
    kall<AktorkoKvittering>(`/api/aktorko/${encodeURIComponent(nokkel)}/koble`, jsonPost(body)),
  aktorkoSkillUt: (nokkel: string, variant: string) =>
    kall<AktorkoKvittering>(`/api/aktorko/${encodeURIComponent(nokkel)}/skill-ut`, jsonPost({ variant })),
  aktorkoTaMed: (nokkel: string, variant: string) =>
    kall<AktorkoKvittering>(`/api/aktorko/${encodeURIComponent(nokkel)}/ta-med`, jsonPost({ variant })),
  aktorkoTilbakestillGruppering: (nokkel: string) =>
    kall<AktorkoKvittering>(`/api/aktorko/${encodeURIComponent(nokkel)}/tilbakestill-gruppering`, { method: 'POST' }),
  // [Ny, issue #469] Forhåndsklassifiseringens relasjoner som strukturkanter (nøkkelen er nummeret i fila).
  hentForhandRelasjoner: (nr: number) => kall<ForhandRelasjoner>(`/api/aktorko/forhand/${nr}/relasjoner`),
  hentForhandRelasjonerOpprettede: () => kall<ForhandRelasjoner[]>('/api/aktorko/forhand/relasjoner?bareOpprettede=true'),
  skrivForhandRelasjon: (nr: number, indeks: number, sett: { fraId: string | null; tilId: string | null }) =>
    kall<ForhandRelasjonsforslag>(`/api/aktorko/forhand/${nr}/relasjoner/${indeks}`, jsonPost(sett)),
  aktorkoGeneriskOmtale: (ord: string, skriv: boolean) =>
    kall<GeneriskOmtaleRapport>('/api/aktorko/generisk-omtale', jsonPost({ ord, skriv })),

  hentFunn: (filter: { kategori?: string; status?: string; rettskildeId?: string; virksomhetId?: string } = {}) => {
    const parametre = new URLSearchParams();
    for (const [n, v] of Object.entries(filter)) if (v) parametre.set(n, v);
    const sok = parametre.toString();
    return kall<FunnDto[]>(`/api/funn${sok ? `?${sok}` : ''}`);
  },
  hentEttFunn: (id: string) => kall<FunnDto>(`/api/funn/${id}`),
  hentFunnTilgang: () => kall<FunnTilgangDto>('/api/funn/tilgang'),
  opprettFunn: (body: NyttFunnInn) =>
    kall<FunnDto>('/api/funn', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }),
  oppdaterFunn: (id: string, body: { tittel: string; beskrivelse: string; undertype: string | null; vurdering: string | null;
    internMerknad: string | null; koblinger?: FunnKoblingInn[]; vurderingspunkter?: FunnVurderingspunktInn[] }) =>
    kall<FunnDto>(`/api/funn/${id}`, { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }),
  juristvurderFunn: (id: string, body: { vurdering: string; vurdertAvType: 'menneske' | 'ki_agent'; vurderingspunkter?: FunnVurderingspunktInn[] }) =>
    kall<FunnDto>(`/api/funn/${id}/juristvurdering`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) }),
  forklarBortFunn: (id: string, begrunnelse: string) =>
    kall<FunnDto>(`/api/funn/${id}/forklar-bort`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse }) }),
  godkjennFunnForPublisering: (id: string) => kall<FunnDto>(`/api/funn/${id}/godkjenn-for-publisering`, { method: 'POST' }),
  trekkFunnTilbake: (id: string) => kall<FunnDto>(`/api/funn/${id}/trekk-tilbake`, { method: 'POST' }),

  hentKildefeil: (filter: { status?: string; rettskildeId?: string }) => {
    const parametre = new URLSearchParams();
    if (filter.status) parametre.set('status', filter.status);
    if (filter.rettskildeId) parametre.set('rettskildeId', filter.rettskildeId);
    const sok = parametre.toString();
    return kall<KildefeilDto[]>(`/api/kildefeil${sok ? `?${sok}` : ''}`);
  },

  /** Kjører hjemmel-valideringen (issue #233) på nytt og skriver hvert nye funn inn i registeret —
   * idempotent, se HjemmelValideringTjeneste.RegistrerKildefeilAsync. */
  registrerKildefeilFraHjemmelValidering: () =>
    kall<KildefeilRegistreringDto>('/api/administrasjon/hjemmel-validering/registrer-kildefeil', { method: 'POST' }),

  importerFraFil: (fil: File, virksomhetId?: string) => {
    const skjema = new FormData();
    skjema.append('fil', fil);
    const query = virksomhetId ? `?virksomhetId=${virksomhetId}` : '';
    return kall<{ id: string }>(`/api/rettskilder/fil${query}`, { method: 'POST', body: skjema });
  },

  // ---------- Håndbok/rundskriv-forfatterflyt (2026-07-26, AK-3.3.8–3.3.12) ----------

  opprettHandbok: (request: OpprettHandbokRequest) =>
    kall<{ id: string }>('/api/handboker', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  opprettKapittelNode: (handbokId: string, request: OpprettKapittelNodeRequest) =>
    kall<RettskildeNodeDto>(`/api/handboker/${handbokId}/kapitler`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  opprettKommentarNode: (handbokId: string, request: OpprettKommentarNodeRequest) =>
    kall<RettskildeNodeDto>(`/api/handboker/${handbokId}/kommentarer`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  redigerKommentarNode: (handbokId: string, nodeId: string, request: RedigerKommentarNodeRequest) =>
    kall<RettskildeNodeDto>(`/api/handboker/${handbokId}/kommentarer/${nodeId}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentVersjonshistorikk: (handbokId: string, eid: string) =>
    kall<RettskildeNodeDto[]>(`/api/handboker/${handbokId}/kommentarer/versjoner?eid=${encodeURIComponent(eid)}`),

  kobleLovreferanse: (handbokId: string, nodeId: string, request: KobleLovreferanseRequest) =>
    kall<RettskildeReferanseDto>(`/api/handboker/${handbokId}/kommentarer/${nodeId}/lovreferanser`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernLovreferanse: (handbokId: string, nodeId: string, referanseId: string) =>
    kall<void>(`/api/handboker/${handbokId}/kommentarer/${nodeId}/lovreferanser/${referanseId}`, { method: 'DELETE' }),

  settRevisjonsmerke: (handbokId: string, nodeId: string, request: SettRevisjonsmerkeRequest) =>
    kall<void>(`/api/handboker/${handbokId}/kommentarer/${nodeId}/revisjonsmerke`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  publiserKommentar: (handbokId: string, nodeId: string, request: PubliserKommentarRequest) =>
    kall<void>(`/api/handboker/${handbokId}/kommentarer/${nodeId}/publiser`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentHandbokRettskildeomfang: (handbokId: string) =>
    kall<HandbokRettskildeomfangDto[]>(`/api/handboker/${handbokId}/rettskilder`),

  leggTilHandbokRettskildeomfang: (handbokId: string, tilRettskildeId: string) =>
    kall<HandbokRettskildeomfangDto>(`/api/handboker/${handbokId}/rettskilder`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ tilRettskildeId }),
    }),

  fjernHandbokRettskildeomfang: (handbokId: string, omfangId: string) =>
    kall<void>(`/api/handboker/${handbokId}/rettskilder/${omfangId}`, { method: 'DELETE' }),

  // ---------- Nettsider / Brukerveiledning (docs/15-handbok-dokumentgraf-notat.md §3.1/§3.2/§3.4) ----------
  // ---------- Punkt 8: nettsider vises nå via /api/rettskilder — disse to dekker kun §3.4/§3.2. ----------

  hentRettskildeStier: (id: string) => kall<NettsideStiDto[]>(`/api/rettskilder/${id}/stier`),

  hentRettskildeNettsideLenker: (id: string) => kall<NettsideLenkeMedMalDto[]>(`/api/rettskilder/${id}/nettside-lenker`),

  // ---------- Tjenesteregister (CPSV-AP-NO, docs/03-domenemodell.md §1.5) — byggesteg 2 ----------

  hentTjenester: () => kall<TjenesteDto[]>('/api/tjenester'),

  hentTjeneste: (id: string) => kall<TjenesteDto>(`/api/tjenester/${id}`),
  /** [Ny, URI-en i appen 2027-01-02, docs/43 §7] Den stabile URI-en: egen (master) og masterens (instans), også for en flyttet master. */
  hentTjenesteUri: (id: string) => kall<TjenesteUriSvarDto>(`/api/tjenester/${id}/uri`),

  opprettTjeneste: (request: TjenesteRequest) =>
    kall<TjenesteDto>('/api/tjenester', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterTjeneste: (id: string, request: TjenesteRequest) =>
    kall<TjenesteDto>(`/api/tjenester/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settTjenesteStatus: (id: string, request: SettStatusRequest) =>
    kall<TjenesteDto>(`/api/tjenester/${id}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, 2026-08-28] Hard-sletter et FORTSATT ubehandlet forslag (foreslatt_av_ai/
   * foreslatt_av_annen_virksomhet) — enten eieren eller virksomheten som faktisk kjørte importen kan
   * slette. IKKE en "Avvis"-erstatning (den beholder innholdet, se TjenesteforslagKo.tsx) — for
   * opprydding etter en import-test. */
  slettTjenesteforslag: (id: string) =>
    kall<void>(`/api/tjenester/${id}/forslag`, { method: 'DELETE' }),

  hentTjenesteRegelverksreferanser: (id: string) =>
    kall<TjenesteRegelverksreferanseDto[]>(`/api/tjenester/${id}/regelverksreferanser`),

  // Hele, sammensatte modelleksporten for én tjeneste (snake_case JSON, se
  // RettighetModellEksportTjeneste) — ingen egen DTO her, formen er bevisst fleksibel/under utvikling
  // og speiler ikke UI-ets egne camelCase-typer et-til-et.
  hentModelleksport: (id: string) => kall<Record<string, unknown>>(`/api/tjenester/${id}/modelleksport`),

  sokTjenesterTverrTenant: (q: string) =>
    kall<TjenesteTverrTenantTreffDto[]>(`/api/tjenester/sok-tverr-tenant?q=${encodeURIComponent(q)}`),

  // ---------- «Identifiser tjenester» (byggesteg 5 runde 1, docs/06-veikart.md) — stub-KI ----------

  hentTjenesteforslagKo: () => kall<TjenesteforslagDto[]>('/api/tjenester/forslag'),

  /** [Ny, 2026-08-29] Motstykket til hentTjenesteforslagKo — se MittForslagDto. */
  hentMineForslagTilAndreVirksomheter: () => kall<MittForslagDto[]>('/api/tjenester/foreslatt-av-meg'),

  kjorTjenesteforslag: (request: KjorForslagRequest) =>
    kall<KjorForslagResponsDto<TjenesteDto>>('/api/tjenester/forslag/kjor', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** Massegodkjenning/-avvisning/-sletting av tjenesteforslag (store test-import-/-sveip-mengder) —
   * server-side batch, per-rad-feilhåndtering, samme mønster som virksomhet-kandidater-batchen over.
   * `slettTjenesteforslagBatch` dekker BÅDE «Ventende forslag» sin Slett OG «Mine forslag til andre
   * virksomheter» sin Slett-alle-merkede — se backend-DTO-kommentaren for hvorfor ett endepunkt holder. */
  godkjennTjenesteforslagBatch: (request: TjenesteforslagBatchRequest) =>
    kall<TjenesteforslagBatchResultatDto>('/api/tjenester/forslag/godkjenn-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  avvisTjenesteforslagBatch: (request: TjenesteforslagBatchRequest) =>
    kall<TjenesteforslagBatchResultatDto>('/api/tjenester/forslag/avvis-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  slettTjenesteforslagBatch: (request: TjenesteforslagBatchRequest) =>
    kall<TjenesteforslagSlettBatchResultatDto>('/api/tjenester/forslag/slett-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // Omfang "full" (handlingsforslag-ki-omfang-runden) — samme endepunkt som over, men request.omfang
  // = 'full' gir en ANNEN responsform (Tjeneste + Handlinger per element) — egen typet klientmetode
  // i stedet for å overbelaste kjorTjenesteforslag sin returtype.
  kjorFullTjenesteforslag: (request: KjorForslagRequest) =>
    kall<KjorForslagResponsDto<TjenesteMedHandlingerDto>>('/api/tjenester/forslag/kjor', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // Omfang "handling" (handlingsforslag-ki-omfang-runden) — Handlinger for ÉN eksisterende tjeneste.
  kjorHandlingsforslag: (tjenesteId: string, request: KjorHandlingsforslagRequest) =>
    kall<KjorForslagResponsDto<HandlingDto>>(`/api/tjenester/${tjenesteId}/handlinger/forslag/kjor`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // ---------- Kunnskapsbibliotek (byggesteg 5 runde 1) — kun brukt av «Identifiser tjenester» ----------

  hentKunnskapsbibliotekLenker: () => kall<KunnskapsbibliotekLenkeDto[]>('/api/kunnskapsbibliotek/lenker'),

  leggTilKunnskapsbibliotekLenke: (request: LeggTilLenkeRequest) =>
    kall<KunnskapsbibliotekLenkeDto>('/api/kunnskapsbibliotek/lenker', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  slettKunnskapsbibliotekLenke: (id: string) =>
    kall<void>(`/api/kunnskapsbibliotek/lenker/${id}`, { method: 'DELETE' }),

  hentKunnskapsbibliotekFiler: () => kall<KunnskapsbibliotekFilDto[]>('/api/kunnskapsbibliotek/filer'),

  lastOppKunnskapsbibliotekFil: (fil: File, tittel?: string) => {
    const skjema = new FormData();
    skjema.append('fil', fil);
    if (tittel?.trim()) skjema.append('tittel', tittel.trim());
    return kall<KunnskapsbibliotekFilDto>('/api/kunnskapsbibliotek/filer', { method: 'POST', body: skjema });
  },

  slettKunnskapsbibliotekFil: (id: string) =>
    kall<void>(`/api/kunnskapsbibliotek/filer/${id}`, { method: 'DELETE' }),

  kobleTjenesteRegelverksreferanse: (id: string, request: KobleRegelverksreferanseRequest) =>
    kall<TjenesteRegelverksreferanseDto>(`/api/tjenester/${id}/regelverksreferanser`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernTjenesteRegelverksreferanse: (referanseId: string) =>
    kall<void>(`/api/tjenester/regelverksreferanser/${referanseId}`, { method: 'DELETE' }),

  // ---------- Regelverksreferanseforslag (issue #286) — KI-forslag-kø for EKSISTERENDE tjenester ----------
  // uten regelverksreferanser, egen kø fra hentTjenesteforslagKo (som gjelder HELT NYE tjenester).

  hentTjenesteRegelverksreferanseForslag: (status?: string) =>
    kall<TjenesteRegelverksreferanseForslagDto[]>(`/api/tjenester/regelverksreferanse-forslag${status ? `?status=${status}` : ''}`),

  kjorTjenesteRegelverksreferanseforslag: (request: KjorRegelverksreferanseforslagRequest) =>
    kall<KjorRegelverksreferanseforslagResponsDto>('/api/tjenester/regelverksreferanse-forslag/kjor', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  godkjennTjenesteRegelverksreferanseforslag: (id: string) =>
    kall<{ id: string; status: string }>(`/api/tjenester/regelverksreferanse-forslag/${id}/godkjenn`, { method: 'POST' }),

  avvisTjenesteRegelverksreferanseforslag: (id: string) =>
    kall<{ id: string; status: string }>(`/api/tjenester/regelverksreferanse-forslag/${id}/avvis`, { method: 'POST' }),

  // ---------- Hendelseregister (docs/03-domenemodell.md §1.5, docs/13-backlog.md §2.1) ----------

  hentHendelser: () => kall<HendelseDto[]>('/api/hendelser'),

  opprettHendelse: (request: HendelseRequest) =>
    kall<HendelseDto>('/api/hendelser', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentTjenesteHendelser: (id: string) => kall<HendelseDto[]>(`/api/tjenester/${id}/hendelser`),

  kobleTjenesteHendelse: (id: string, request: KobleHendelseRequest) =>
    kall<HendelseDto[]>(`/api/tjenester/${id}/hendelser`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernTjenesteHendelse: (id: string, hendelseId: string) =>
    kall<void>(`/api/tjenester/${id}/hendelser/${hendelseId}`, { method: 'DELETE' }),

  // ---------- Tjenesteavhengighetregister (docs/03-domenemodell.md §1.5, docs/13-backlog.md §2.1) ----------

  hentTjenesteavhengigheter: (id: string) => kall<TjenesteavhengighetDto[]>(`/api/tjenester/${id}/avhengigheter`),

  opprettTjenesteavhengighet: (id: string, request: TjenesteavhengighetRequest) =>
    kall<TjenesteavhengighetDto[]>(`/api/tjenester/${id}/avhengigheter`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  slettTjenesteavhengighet: (avhengighetId: string) =>
    kall<void>(`/api/tjenester/avhengigheter/${avhengighetId}`, { method: 'DELETE' }),

  // ---------- Strukturkanter (issue #311 «Strukturmodell 6», docs/33 §4.3) ----------
  // [ENDRET, issue #311] Erstatter VirksomhetRelasjon-, myndighetstildeling- og gruppemedlemskap-kallene.

  /** Typekodene, valgfritt for én kategori. */
  hentRelasjonstyper: (kategori?: Strukturkantkategori) =>
    kall<RelasjonsTypeKonfigurasjonDto[]>(`/api/konfigurasjon/relasjonstyper${kategori ? `?kategori=${kategori}` : ''}`),

  /** Kantene for ÉN node (virksomhet ELLER begrep), i begge retninger, med visningstekst fra nodens side. */
  hentStrukturkanter: (node: { virksomhetId?: string; begrepId?: string }, valg?: { kategori?: Strukturkantkategori; gjeldende?: boolean; familie?: string }) => {
    const sok = new URLSearchParams();
    if (node.virksomhetId) sok.set('virksomhetId', node.virksomhetId);
    if (node.begrepId) sok.set('begrepId', node.begrepId);
    if (valg?.kategori) sok.set('kategori', valg.kategori);
    if (valg?.gjeldende) sok.set('gjeldende', 'true');
    if (valg?.familie) sok.set('familie', valg.familie); // [Ny, issue #341]
    return kall<StrukturkantDto[]>(`/api/strukturkanter?${sok.toString()}`);
  },

  /** [Ny, nemnd/sekretariat-runden, 2026-09-09; ENDRET #311] Kantene HJEMLET i én rettskilde (alle kategorier). */
  hentStrukturkanterForRettskilde: (rettskildeId: string, visAvviste = false) =>
    kall<StrukturkantDto[]>(`/api/rettskilder/${rettskildeId}/strukturkanter${visAvviste ? '?visAvviste=true' : ''}`),

  /** [Ny, issue #313] Ventende forslag (alle, eller for én hjemmel). */
  hentStrukturkantForslag: (hjemmelRettskildeId?: string) =>
    kall<StrukturkantDto[]>(`/api/strukturkanter?status=forslag${hjemmelRettskildeId ? `&hjemmelRettskildeId=${hjemmelRettskildeId}` : ''}`),

  /** [Ny, issue #313 / #374] Avviste kanter («vis avviste»), valgfritt for én hjemmel. */
  hentAvvisteStrukturkanter: (hjemmelRettskildeId?: string) =>
    kall<StrukturkantDto[]>(`/api/strukturkanter?status=avvist${hjemmelRettskildeId ? `&hjemmelRettskildeId=${hjemmelRettskildeId}` : ''}`),

  /** [Ny, issue #313] Kjører konverteringen (mønster eller KI) på én rettskilde og laster utsagnene som forslag. */
  lastStrukturforslag: (rettskildeId: string, lag: 'monster' | 'ki') =>
    kall<StrukturforslagRapport>(`/api/rettskilder/${rettskildeId}/strukturforslag?lag=${lag}`, { method: 'POST' }),

  /** [Ny, issue #378 A1] Aktørsveipet: klassifiserer aktørene i konverteringen, skriver aldri forslag. `navnekandidater` = legg
   * aktørene som ikke er kjent i navnekandidatkøen. */
  aktorsveip: (rettskildeId: string, lag: 'monster' | 'ki', navnekandidater: boolean) =>
    kall<AktorsveipRapport>(`/api/rettskilder/${rettskildeId}/aktorsveip?lag=${lag}&navnekandidater=${navnekandidater}`, { method: 'POST' }),

  /** [Ny, issue #378 AC7] Generiske navneformer med bruk og bindinger per rettskilde (valgfritt én term). */
  hentGeneriskeNavneformer: (term?: string) =>
    kall<GeneriskNavneformOversikt[]>(`/api/navneformer/generiske${term ? `?term=${encodeURIComponent(term)}` : ''}`),

  /** [Ny, issue #378 A2] «Marker som generisk», valgfritt med binding for kandidatens rettskilde. */
  markerNavnekandidatSomGenerisk: (id: string, binding: NavneformBindingRequest | null) =>
    kall<{ kandidat: NavnekandidatDto; navneform: BegrepDto; varNyNavneform: boolean; binding: { id: string } | null; taggId: string | null; nodeEid: string }>(
      `/api/navnekandidater/${id}/marker-generisk`, {
        method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ binding }),
      }),

  /** [Ny, issue #378] Godkjenn / avvis en binding. */
  godkjennNavneformBinding: (id: string) => kall<unknown>(`/api/navneform-bindinger/${id}/godkjenn`, { method: 'POST' }),
  avvisNavneformBinding: (id: string, begrunnelse?: string) =>
    kall<unknown>(`/api/navneform-bindinger/${id}/avvis`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse: begrunnelse ?? null }),
    }),

  /** [Ny, issue #384] Medlemmene av en klasse med utledet medlemskap («kommune»), beregnet av områderegisteret. */
  hentUtledetMedlemskap: (begrepId: string) => kall<UtledetMedlemskapDto>(`/api/gruppebegrep/${begrepId}/utledet-medlemskap`),
  /** [Ny, issue #442] Klassens hjemmel og medlemsregel (minst én, kan ha begge). */
  hentKlassegrunnlag: (klasseId: string) => kall<KlassegrunnlagDto>(`/api/klasser/${klasseId}/grunnlag`),

  /** [Ny, issue #394 AK 4] Veiviserens én-skjerm: standardregelen, forslag til referent med grunnlag, og bindingene i rettskilden. */
  hentGeneriskKandidatkontekst: (kandidatId: string) =>
    kall<GeneriskKandidatkontekst>(`/api/navnekandidater/${kandidatId}/generisk-kontekst`),

  /** [Ny, issue #378 B6] Hva taggene mot generiske navneformer betyr i rettskilden. */
  hentGeneriskeTagger: (rettskildeId: string) => kall<GeneriskTaggOppslag[]>(`/api/rettskilder/${rettskildeId}/generiske-tagger`),
  /** [Ny, docs/39 §5] Referansen, kilden og den ansvarlige aktøren per tagg (etterfølgeren når aktøren er utgått). */
  hentTaggoppslag: (rettskildeId: string) => kall<TaggOppslagDto[]>(`/api/rettskilder/${rettskildeId}/tagger/oppslag`),

  /** [Ny, issue #313 AC4] Slik kanten blir seende ut på aktørsidene og rettskildesiden. */
  forhandsvisStrukturkant: (id: string) =>
    kall<StrukturkantForhandsvisningDto>(`/api/strukturkanter/${id}/forhandsvisning`),

  /** [Ny, issue #313] Avviser alle ventende maskinelle forslag hjemlet i én rettskilde (radene blir stående som avvist, #374). */
  avvisAlleStrukturkantForslag: (hjemmelRettskildeId: string, begrunnelse?: string, oppdagelseskildePrefiks?: string) =>
    kall<{ avvist: number }>(`/api/strukturkanter/avvis-alle?hjemmelRettskildeId=${hjemmelRettskildeId}`
      + (oppdagelseskildePrefiks ? `&oppdagelseskildePrefiks=${encodeURIComponent(oppdagelseskildePrefiks)}` : ''), {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse: begrunnelse || null }),
    }),

  opprettStrukturkant: (request: StrukturkantRequest) =>
    kall<StrukturkantDto>('/api/strukturkanter', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** [Ny, issue #312] Ventende forslag gruppert på hjemmelsrettskilde. */
  hentStrukturkantForslagPerHjemmel: () =>
    kall<{ hjemmelRettskildeId: string; tittel: string; antall: number }[]>('/api/strukturkanter/forslag-per-hjemmel'),

  /** [Ny, issue #312] Godkjenner alle ventende forslag hjemlet i én rettskilde (hver kant logges i Proveniens). */
  godkjennAlleStrukturkantForslag: (hjemmelRettskildeId: string, oppdagelseskildePrefiks?: string) =>
    kall<{ godkjent: number }>(`/api/strukturkanter/godkjenn-alle?hjemmelRettskildeId=${hjemmelRettskildeId}`
      + (oppdagelseskildePrefiks ? `&oppdagelseskildePrefiks=${encodeURIComponent(oppdagelseskildePrefiks)}` : ''), { method: 'POST' }),

  godkjennStrukturkant: (id: string) =>
    kall<StrukturkantDto>(`/api/strukturkanter/${id}/godkjenn`, { method: 'POST' }),

  /** Avviser et FORSLAG. [ENDRET, issue #313 / #374] Raden slettes ikke: status avvist med hvem, når og valgfri begrunnelse. En godkjent
   *  kant slettes med `slettStrukturkant`. */
  avvisStrukturkant: (id: string, begrunnelse?: string) =>
    kall<StrukturkantDto>(`/api/strukturkanter/${id}/avvis`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ begrunnelse: begrunnelse || null }),
    }),

  slettStrukturkant: (id: string) =>
    kall<void>(`/api/strukturkanter/${id}`, { method: 'DELETE' }),

  /** [Ny, 2026-09-09, issue #135] Sletter én navneform OG tekst-taggene som peker på den — ekte
   * sletting, ikke statusendring. Returnerer hvor mange tagger som forsvant, slik at UI-et kan si
   * hva som faktisk skjedde. Se VirksomhetsbegrepTjeneste.SlettVirksomhetsbegrepAsync. */
  slettVirksomhetsbegrep: (begrepId: string) =>
    kall<{ slettet: boolean; antallTaggerSlettet: number }>(`/api/virksomhetsbegrep/${begrepId}`, {
      method: 'DELETE',
    }),

  // ---------- Import-wizard (2026-08-28) — modelleksport-JSON → ekte tjenester/handlinger ----------

  importerRettighet: (malVirksomhetId: string, request: ImportRettighetRequest) =>
    kall<TjenesteDto>(`/api/import/${malVirksomhetId}/rettigheter`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // ---------- Tjenestereise-graf (2026-08-28) — multi-hop, interaktiv visualisering ----------

  hentTjenestereiseGraf: (id: string, valg: { dybde: number; inkluderHandlinger: boolean; livshendelse: string | null }) => {
    const sok = new URLSearchParams({ dybde: String(valg.dybde), inkluderHandlinger: String(valg.inkluderHandlinger) });
    if (valg.livshendelse) sok.set('livshendelse', valg.livshendelse);
    return kall<AvhengighetsgrafDto>(`/api/tjenester/${id}/avhengighetsgraf?${sok.toString()}`);
  },

  hentDistinkteLivshendelser: () => kall<string[]>('/api/tjenester/livshendelser'),

  // ---------- Begrepsregister (SKOS, docs/03-domenemodell.md §1.3) — byggesteg 2 ----------

  hentBegreper: () => kall<BegrepDto[]>('/api/begreper'),

  hentBegrep: (id: string) => kall<BegrepDto>(`/api/begreper/${id}`),
  /** [Ny, issue #312, AC5] Fylke, tingrett, lagsogn, lagdømme, lagmannsrett, statsforvalter, helseregion og RHF for
   * et kommuneområde (begrep-id), beregnet fra strukturkantene. */
  hentOmradeTilhorighet: (omradeId: string) => kall<KommuneTilhorighetDto>(`/api/omrader/${omradeId}/tilhorighet`),
  /** [Ny, issue #390 AK 1] «Område og tilhørighet» for en aktør med eget territorium, med premissene for hvert svar. */
  hentVirksomhetTilhorighet: (virksomhetId: string) =>
    kall<VirksomhetTilhorighetDto>(`/api/virksomheter/${virksomhetId}/omrade-tilhorighet`),
  /** [Ny, issue #418] Kompetanse aktøren har (eller andre har overfor den) via klasser den er medlem av og roller, avledet. */
  /** [Ny, barnehagedemoen PR 4] Lovene som har en kjede, og kjeden for én lov (eventuelt for én virksomhet). */
  hentKjedeoversikt: () => kall<KjedeoversiktDto[]>('/api/kjeden'),
  /** [Ny, PR 4] Godkjenn eller avvis en tjeneste (også en master) — det eneste et menneske skriver på en master. */
  settTjenestegodkjenning: (id: string, godkjenning: 'godkjent' | 'avvist') =>
    kall<TjenesteDto>(`/api/tjenester/${id}/godkjenning`, jsonPost({ godkjenning })),
  /** [Ny, kommunale mastertjenester, docs/41] Kommunene som har en instans av masteren (eller ventende forslag), med avvikene. */
  hentKommunemasterDekning: (masterId: string) =>
    kall<KommunemasterDekningDto>(`/api/kommunetjenester/mastere/${masterId}/dekning`),
  /** [Ny, docs/41] Kommunens lovpålagte tjenester og tilleggstjenester fra masterne. */
  /** [ENDRET, prosjekteierens avgjørelse 2026-12-25] `gruppe` velger gruppen når virksomheten er medlem av flere (Oslo kommune). */
  hentKommunensTjenester: (virksomhetId: string, gruppe?: string) =>
    kall<KommunensTjenesterDto>(`/api/kommunetjenester/kommuner/${virksomhetId}${gruppe ? `?gruppe=${encodeURIComponent(gruppe)}` : ''}`),
  /** [Ny, PR 4] Godkjenn (knytter skjemaet til kommunens instans av masteren) eller avvis et skjemaforslag. */
  behandleMasterforslag: (id: string, handling: 'godkjenn' | 'avvis') =>
    kall<{ id: string; status: string }>(`/api/tjenester-masterforslag/${id}/${handling}`, { method: 'POST' }),
  // [ENDRET, KI-sporet PR 2] + spor (standard ki i API-et; sendes alltid, så svaret aldri hviler på en standardverdi på serveren).
  hentKjeden: (rettskildeId: string, virksomhetId: string | undefined, spor: Spor) => {
    const q = new URLSearchParams({ spor });
    if (virksomhetId) q.set('virksomhet', virksomhetId);
    return kall<KjedeDto>(`/api/kjeden/${rettskildeId}?${q}`);
  },
  hentKompetanseViaKlasse: (virksomhetId: string) =>
    kall<KompetanseViaKlasseDto>(`/api/virksomheter/${virksomhetId}/kompetanse-via-klasse`),
  /** [Ny, issue #441] Hjemmelen for at aktøren finnes (eller hullet, med «mest omtalt i» og «det som finnes»). */
  hentAktorHjemmel: (virksomhetId: string) =>
    kall<AktorHjemmelDto>(`/api/virksomheter/${virksomhetId}/hjemmel`),
  /** [Ny, issue #441] «Godkjenn hjemmelen»: navneformen og R oppretter i én transaksjon; `hjemmelArt` bare når regelen ikke avgjør det. */
  godkjennAktorHjemmel: (virksomhetId: string, hjemmelArt: HjemmelArt | null) =>
    kall<HjemmelGodkjentDto>(`/api/virksomheter/${virksomhetId}/hjemmel/godkjenn`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ hjemmelArt }),
    }),
  /** [Ny, issue #441] Én rad per rettskilde aktøren står i (erstatter sju kall på aktørsiden). */
  hentAktorRettskilder: (virksomhetId: string) =>
    kall<AktorRettskilderDto>(`/api/virksomheter/${virksomhetId}/rettskilder`),
  /** [Ny, issue #441] «Godkjenn alle N» i én rad: bare aktørens egne ventende utsagn i rettskilden. */
  godkjennAlleAktorutsagn: (virksomhetId: string, rettskildeId: string) =>
    kall<{ godkjent: number; hoppetOver: number }>(`/api/virksomheter/${virksomhetId}/rettskilder/${rettskildeId}/godkjenn-alle`, { method: 'POST' }),
  /** [Ny, issue #353 AC5, docs/32 S6] Pliktene (P) som gjelder kommunen med dette kommunenummeret — direkte, via registrert
   * medlemskap eller fra en klasse uten registrert medlemskap — med motparten løst via område eller et synlig hull. 404 når
   * kommunenummeret ikke er et gjeldende kommuneområde. `type` = én P-typekode, utelatt = alle. */
  hentKommunePlikter: (kommunenummer: string, type?: Plikttype) =>
    kall<KommunePlikterDto>(
      `/api/omrader/kommuner/${encodeURIComponent(kommunenummer)}/plikter${type ? `?type=${encodeURIComponent(type)}` : ''}`),

  opprettBegrep: (request: BegrepRequest) =>
    kall<BegrepDto>('/api/begreper', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterBegrep: (id: string, request: BegrepRequest) =>
    kall<BegrepDto>(`/api/begreper/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settBegrepStatus: (id: string, request: SettStatusRequest) =>
    kall<BegrepDto>(`/api/begreper/${id}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** Ekte reverse-oppslag — rettskilde-noder som faktisk NEVNER begrepets Term i lovteksten (ikke det
   * samme som BegrepDto.lovreferanseEid, se BegrepBruktIRettskilderTjeneste på serveren). */
  hentBegrepBruktIRettskilder: (id: string) => kall<BegrepBruktIRettskildeDto[]>(`/api/begreper/${id}/brukt-i-rettskilder`),

  /** EKTE, taggkoblede forekomster (TekstTaggEntitet.RefId == id) — strukturelle koblinger, ikke et
   * fulltekstsøk. Se TekstTaggTjeneste.ListerForRefIdAsync på serveren. */
  hentBegrepTaggedeForekomster: (id: string) => kall<BegrepTaggetForekomstDto[]>(`/api/begreper/${id}/taggede-forekomster`),

  /** [Ny, #212] Bekreftede «definert likt som»-relasjoner FRA dette begrepet — andre BegrepEntitet-rader
   * med (nesten) samme ordlyd i en ANNEN rettskilde. Ett begrep per forskrift, aldri slått sammen. */
  hentBegrepDefinisjonsrelasjoner: (id: string) => kall<BegrepDefinisjonRelasjonDto[]>(`/api/begreper/${id}/definisjonsrelasjoner`),

  // ---------- Begrep-definisjon-relasjoner — kandidatkø (issue #212) ----------

  /** status utelatt = kun 'Venter'; status='Alle' = ingen statusfilter — samme mønster som begrepsforekomster. */
  hentBegrepDefinisjonRelasjonKandidater: (status?: string) =>
    kall<BegrepDefinisjonRelasjonKandidatDto[]>(`/api/begrep-definisjon-relasjoner${status ? `?status=${encodeURIComponent(status)}` : ''}`),

  sveipBegrepDefinisjonRelasjoner: () =>
    kall<BegrepDefinisjonRelasjonSveipResultatDto>('/api/begrep-definisjon-relasjoner/sveip', { method: 'POST' }),

  godkjennBegrepDefinisjonRelasjon: (id: string) =>
    kall<{ id: string; status: string }>(`/api/begrep-definisjon-relasjoner/${id}/godkjenn`, { method: 'POST' }),

  avvisBegrepDefinisjonRelasjon: (id: string) =>
    kall<{ id: string; status: string }>(`/api/begrep-definisjon-relasjoner/${id}/avvis`, { method: 'POST' }),

  // ---------- «Identifiser begrep» (byggesteg 5 runde 1, docs/06-veikart.md) — stub-KI ----------

  hentBegrepsforslagKo: () => kall<BegrepsforslagDto[]>('/api/begreper/forslag'),

  kjorBegrepsforslag: (request: KjorForslagRequest) =>
    kall<KjorForslagResponsDto<BegrepDto>>('/api/begreper/forslag/kjor', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  /** Massegodkjenning/-avvisning av begrepsforslag — samme mønster som tjenesteforslag-batchen over. */
  godkjennBegrepsforslagBatch: (request: BegrepsforslagBatchRequest) =>
    kall<BegrepsforslagBatchResultatDto>('/api/begreper/forslag/godkjenn-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  avvisBegrepsforslagBatch: (request: BegrepsforslagBatchRequest) =>
    kall<BegrepsforslagBatchResultatDto>('/api/begreper/forslag/avvis-batch', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // ---------- KI-oppdagelse av virksomheter/grupper/roller/relasjoner (issue #285) ----------

  kjorKiOppdagelse: (request: KiOppdagelseRequest) =>
    kall<KiOppdagelseSamletResultatDto>('/api/ki-oppdagelse/kjor', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentKiForslagKo: () => kall<KiForslagKoRadDto[]>('/api/ki-oppdagelse/ko'),

  // [FJERNET, issue #311] godkjenn/avvis per entitetstype — se godkjennStrukturkant/avvisStrukturkant.

  // ---------- Kodelisteregister / verdidomene (docs/03-domenemodell.md §1.4) — byggesteg 2 ----------

  hentKodelister: () => kall<KodelisteDto[]>('/api/kodelister'),

  hentKodeliste: (id: string) => kall<KodelisteDto>(`/api/kodelister/${id}`),

  opprettKodeliste: (request: KodelisteRequest) =>
    kall<KodelisteDto>('/api/kodelister', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  leggTilKodelisteKode: (id: string, request: LeggTilKodeRequest) =>
    kall<KodelisteKodeDto>(`/api/kodelister/${id}/koder`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernKodelisteKode: (kodeId: string) => kall<void>(`/api/kodelister/koder/${kodeId}`, { method: 'DELETE' }),

  settKodelisteStatus: (id: string, request: SettStatusRequest) =>
    kall<KodelisteDto>(`/api/kodelister/${id}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // ---------- Vilkårstre (byggesteg 4 runde 1, docs/03-domenemodell.md §1.6/§1.8-1.10) ----------

  hentDatasett: () => kall<DatasettDto[]>('/api/datasett'),

  hentDatasettVerdier: (id: string) => kall<DatasettVerdiDto[]>(`/api/datasett/${id}/verdier`),

  settDatasettVerdi: (id: string, request: SettDatasettVerdiRequest) =>
    kall<DatasettVerdiDto>(`/api/datasett/${id}/verdier`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernDatasettVerdi: (verdiId: string) => kall<void>(`/api/datasett/verdier/${verdiId}`, { method: 'DELETE' }),

  // ---------- Vilkårstre-kommentarer (docs/12-fasit-handbok-leveranse.md "Hovedfunn" + dimensjon A) ----------

  hentVilkarstreKommentarer: (malType: string, malId: string) =>
    kall<VilkarstreKommentarDto[]>(`/api/vilkarstre-kommentarer?malType=${malType}&malId=${malId}`),

  opprettVilkarstreKommentar: (request: OpprettVilkarstreKommentarRequest) =>
    kall<VilkarstreKommentarDto>('/api/vilkarstre-kommentarer', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterVilkarstreKommentar: (id: string, request: OppdaterVilkarstreKommentarRequest) =>
    kall<VilkarstreKommentarDto>(`/api/vilkarstre-kommentarer/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernVilkarstreKommentar: (id: string) => kall<void>(`/api/vilkarstre-kommentarer/${id}`, { method: 'DELETE' }),

  flyttVilkarstreKommentar: (id: string, retning: 'opp' | 'ned') =>
    kall<VilkarstreKommentarDto>(`/api/vilkarstre-kommentarer/${id}/flytt`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ retning }),
    }),

  hentVilkarListe: (tjenesteId?: string) =>
    kall<VilkarDto[]>(tjenesteId ? `/api/vilkar?tjenesteId=${tjenesteId}` : '/api/vilkar'),

  hentVilkar: (id: string) => kall<VilkarDto>(`/api/vilkar/${id}`),

  opprettVilkar: (request: VilkarRequest) =>
    kall<VilkarDto>('/api/vilkar', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterVilkar: (id: string, request: VilkarRequest) =>
    kall<VilkarDto>(`/api/vilkar/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settVilkarStatus: (id: string, request: SettStatusRequest) =>
    kall<VilkarDto>(`/api/vilkar/${id}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentVilkarInput: (id: string) => kall<DatasettDto[]>(`/api/vilkar/${id}/input`),

  leggTilVilkarInput: (id: string, request: LeggTilVilkarInputRequest) =>
    kall<DatasettDto>(`/api/vilkar/${id}/input`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernVilkarInput: (id: string, datasettId: string) =>
    kall<void>(`/api/vilkar/${id}/input/${datasettId}`, { method: 'DELETE' }),

  hentVilkarHistorikk: (id: string) => kall<ProveniensDto[]>(`/api/vilkar/${id}/historikk`),

  hentRegelnodeListe: () => kall<RegelnodeDto[]>('/api/regelnoder'),

  hentRegelnode: (id: string) => kall<RegelnodeDto>(`/api/regelnoder/${id}`),

  opprettRegelnode: (request: RegelnodeRequest) =>
    kall<RegelnodeDto>('/api/regelnoder', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterRegelnode: (id: string, request: RegelnodeRequest) =>
    kall<RegelnodeDto>(`/api/regelnoder/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settRegelnodeOperator: (id: string, request: SettOperatorRequest) =>
    kall<RegelnodeDto>(`/api/regelnoder/${id}/operator`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settRegelnodeStatus: (id: string, request: SettStatusRequest) =>
    kall<RegelnodeDto>(`/api/regelnoder/${id}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentRegelnodeBarn: (id: string) => kall<RegelnodeBarnDto[]>(`/api/regelnoder/${id}/barn`),

  kobleRegelnodeBarn: (id: string, request: KobleBarnRequest) =>
    kall<RegelnodeBarnDto>(`/api/regelnoder/${id}/barn`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernRegelnodeBarn: (id: string, barnType: string, barnId: string) =>
    kall<void>(`/api/regelnoder/${id}/barn/${barnType}/${barnId}`, { method: 'DELETE' }),

  hentRegelnodeHistorikk: (id: string) => kall<ProveniensDto[]>(`/api/regelnoder/${id}/historikk`),

  hentUnntakListe: () => kall<UnntakDto[]>('/api/unntak'),

  hentUnntak: (id: string) => kall<UnntakDto>(`/api/unntak/${id}`),

  opprettUnntak: (request: OpprettUnntakRequest) =>
    kall<UnntakDto>('/api/unntak', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterUnntak: (id: string, request: OppdaterUnntakRequest) =>
    kall<UnntakDto>(`/api/unntak/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settUnntakStatus: (id: string, request: SettStatusRequest) =>
    kall<UnntakDto>(`/api/unntak/${id}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  hentUnntakHistorikk: (id: string) => kall<ProveniensDto[]>(`/api/unntak/${id}/historikk`),

  settTjenesteRotnode: (id: string, request: SettRotnodeRequest) =>
    kall<TjenesteDto>(`/api/tjenester/${id}/rotnode`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernTjenesteRotnode: (id: string) =>
    kall<TjenesteDto>(`/api/tjenester/${id}/rotnode`, { method: 'DELETE' }),

  hentTjenesteVeiledning: (id: string, virksomhetId: string | null) =>
    kall<VeiledningDto>(`/api/tjenester/${id}/veiledning${virksomhetId ? `?virksomhetId=${virksomhetId}` : ''}`),

  // ---------- Handlinger (2026-08-20) — konkrete handlinger tilknyttet en Rettighet (Tjeneste) ----------

  /** Toppnivå-listen (2026-08-22) — ALLE handlinger tvers av ALLE tjenester, ett kall. */
  hentAlleHandlinger: () => kall<HandlingMedTjenesteDto[]>('/api/handlinger'),

  hentHandlinger: (tjenesteId: string) => kall<HandlingDto[]>(`/api/tjenester/${tjenesteId}/handlinger`),

  hentHandling: (handlingId: string) => kall<HandlingDto>(`/api/tjenester/handlinger/${handlingId}`),

  opprettHandling: (tjenesteId: string, request: HandlingRequest) =>
    kall<HandlingDto>(`/api/tjenester/${tjenesteId}/handlinger`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  oppdaterHandling: (handlingId: string, request: HandlingRequest) =>
    kall<HandlingDto>(`/api/tjenester/handlinger/${handlingId}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  slettHandling: (handlingId: string) =>
    kall<void>(`/api/tjenester/handlinger/${handlingId}`, { method: 'DELETE' }),

  settHandlingStatus: (handlingId: string, request: SettStatusRequest) =>
    kall<HandlingDto>(`/api/tjenester/handlinger/${handlingId}/status`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  settHandlingRotnode: (handlingId: string, request: SettRotnodeRequest) =>
    kall<HandlingDto>(`/api/tjenester/handlinger/${handlingId}/rotnode`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  // ---------- Delte handlings-koblinger (2026-08-27, Tjenestedetalj-redesignrunden) ----------
  // "Koble eksisterende handling" — se HandlingTjenesteEntitet på serveren.

  /** Søker blant EGEN virksomhets handlinger (kandidatlisten for «koble eksisterende handling») — IKKE åpen tvers av virksomheter. */
  sokHandlingRegister: (sok: string) =>
    kall<HandlingDto[]>(`/api/tjenester/handlinger/register?sok=${encodeURIComponent(sok)}`),

  kobleHandlingTilTjeneste: (tjenesteId: string, request: KobleHandlingRequest) =>
    kall<HandlingTjenesteDto>(`/api/tjenester/${tjenesteId}/handlinger/koble`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  fjernHandlingTjenesteKobling: (koblingId: string) =>
    kall<void>(`/api/tjenester/handlinger/koblinger/${koblingId}`, { method: 'DELETE' }),

  hentHandlingRegelverksreferanser: (handlingId: string) =>
    kall<HandlingRegelverksreferanseDto[]>(`/api/tjenester/handlinger/${handlingId}/regelverksreferanser`),

  // ---------- Handling-regelverksreferanseforslag (issue #290) — KI-assistert oppgradering av ----------
  // dokumentnivå-koblinger (OppgaveregisterHandlingSeed) til paragrafnivå, egen kø fra
  // hentTjenesteRegelverksreferanseForslag (som gjelder Tjeneste, ikke Handling).

  hentHandlingRegelverksreferanseForslag: (status?: string) =>
    kall<HandlingRegelverksreferanseForslagDto[]>(`/api/tjenester/handlinger/regelverksreferanse-forslag${status ? `?status=${status}` : ''}`),

  kjorHandlingRegelverksreferanseforslag: (request: KjorHandlingRegelverksreferanseforslagRequest) =>
    kall<KjorHandlingRegelverksreferanseforslagResponsDto>('/api/tjenester/handlinger/regelverksreferanse-forslag/kjor', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(request),
    }),

  godkjennHandlingRegelverksreferanseforslag: (id: string) =>
    kall<{ id: string; status: string }>(`/api/tjenester/handlinger/regelverksreferanse-forslag/${id}/godkjenn`, { method: 'POST' }),

  avvisHandlingRegelverksreferanseforslag: (id: string) =>
    kall<{ id: string; status: string }>(`/api/tjenester/handlinger/regelverksreferanse-forslag/${id}/avvis`, { method: 'POST' }),

  flyttHandlingTilTjeneste: (handlingId: string, tjenesteId: string) =>
    kall<HandlingDto>(`/api/tjenester/handlinger/${handlingId}/flytt-til-tjeneste`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ tjenesteId }),
    }),
};

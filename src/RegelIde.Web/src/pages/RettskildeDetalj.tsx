import { useEffect, useMemo, useState, type FormEvent, type ReactNode } from 'react';
import { Link as RouterLink, useNavigate, useParams, useSearchParams } from 'react-router';
import { Alert, Button, Field, Heading, Label, Link, Paragraph, Select, Spinner, Switch, Table, Tabs, Tag, Textarea, Textfield } from '@digdir/designsystemet-react';
import { ApiError, api } from '../api/client';
import { STRUKTURKANT_KATEGORI_VISNING, nodeHref } from '../strukturkant/StrukturkantTabell';
import type {
  BegrepDto,
  GeneriskTaggOppslag,
  DokumentReferanseDto,
  HandbokRettskildeomfangDto,
  NettsideLenkeMedMalDto,
  NettsideStiDto,
  RettskildeDetalj as RettskildeDetaljType,
  RettskildeEndringDto,
  RettskildeHjemletForDto,
  RettskildeHjemmelDto,
  RettskildeNodeDto,
  RettskildeReferanseDto,
  RettskildeSammendrag,
  TekstTaggDto,
  TaggOppslagDto,
  TjenesteReferanseDto, StrukturkantDto } from '../api/types';
import { TagTekst, type Registry, type TagKindId, type TextTag } from '../tagging/TagTekst';
import { RettskildeTre, type RettskildeNode as TreNodeVm } from '../tre/RettskildeTre';
import { KommentarRedigering } from '../handbok/KommentarRedigering';
import { RettskildeVelger } from '../rettskilde/RettskildeVelger';
import { useKonfigurasjon } from '../konfigurasjon/KonfigurasjonContext';
import { useVirksomheter } from '../virksomhet/useVirksomheter';
import { FOREKOMSTLESNING_TEKST, ForekomstforslagTagger, GeneriskKildeTagger, forekomstforslagTekst, generiskKildeTekst } from '../kandidater/GeneriskKilde';
import { utenforAktorkoenTekst } from '../kandidater/aktorkorute';
import { NavneformgrunnTag } from '../virksomhet/Navneformgrunn';
import { BegrepskategoriTag } from '../begrep/Nodetype';
import { TaggKildeTag, ansvarligTekst, taggKildeTekst } from '../tagging/taggKilde';
import { navneformgrunnEtikett } from '../virksomhet/nedlagtAktor';
import { finnHovedledd } from '../virksomhet/navneformKjede';
import { RaaTekstMedLenker } from '../rettskilde/RaaTekstMedLenker';
import { forsokFormaterXml } from '../rettskilde/formaterXml';
import { forsokFormaterHtml } from '../rettskilde/formaterHtml';
import { eidVisningstekst, finnRettskildeForEid, rettskildeLenke, rettskildeLenkeForId } from '../api/eidLenker';
import { paragrafEtikett } from '../rettskilde/paragrafEtikett';
import { KontekstPanel, type KontekstPanelGruppe } from '../entitet/KontekstPanel';
// [Ny, issue #429]
import type { FunnDto, HjemmelsstatusDto } from '../api/types';
import { PUNKTMERKE_FORKLARING, harTekstEtterListen, underordnetInnhold } from '../rettskilde/punktliste';
import type { PunktVisning, Underblokk } from '../rettskilde/punktliste';
import { Metatekst } from '../entitet/Metatekst';
import { Hjemmelsstatus } from '../rettskilde/Hjemmelsstatus';

const STITYPE_FARGE: Record<string, 'info' | 'success'> = { tematisk: 'info', organisatorisk: 'success' };

type Fane = 'metadata' | 'innhold' | 'relasjoner' | 'handbok';
const FANE_LABELER: Record<Fane, string> = {
  metadata: 'Metadata', innhold: 'Innhold & tagging', relasjoner: 'Relasjoner', handbok: 'Håndbok',
};

interface TreNode extends RettskildeNodeDto {
  barn: TreNode[];
}

/**
 * [Ny, punktliste-runden, 2026-09-09, issue #213] Punktlista under et ledd.
 *
 * <p>
 * Feilen dette retter: et definisjonsledd ble vist som BARE innledningen. «(1) Med personkjøretøy
 * menes» — og så ingenting. Punkt 1–8 lå i basen hele tiden, men visningen rendret kun den valgte
 * nodens egen `Tekst`. En avkuttet definisjon ser komplett ut, og det er verre enn en tom skjerm.
 * </p>
 *
 * <p>
 * Punktene er IKKE taggbare her. Hvert punkt er sin egen node med sin egen eId og sine egne
 * tegnposisjoner, og en tagg må lagres mot NODEN teksten står i — ikke mot leddet over. Derfor er
 * hvert punkt en knapp som VELGER punktnoden, slik at man tagger den der man alltid har gjort det.
 * Alternativet, å tagge inline mot punktets offsets fra leddvisningen, ville krevd at hele
 * tagg-flyten kjente to noder samtidig; det er en større endring enn denne buggen fortjener.
 * </p>
 */
function Punktliste({ punkter, onVelgNode }: { punkter: PunktVisning[]; onVelgNode: (eid: string) => void }) {
  if (punkter.length === 0) return null;
  return (
    <ol style={{ margin: '0.5rem 0 0', paddingLeft: '1.5rem', display: 'flex', flexDirection: 'column', gap: '0.35rem' }}>
      {punkter.map((punkt) => (
        <li key={punkt.eid} value={Number(punkt.merke) || undefined}>
          <button
            type="button"
            onClick={() => onVelgNode(punkt.eid)}
            title="Åpne punktet for å tagge det"
            style={{
              background: 'none', border: 'none', padding: 0, margin: 0, font: 'inherit', color: 'inherit',
              textAlign: 'left', cursor: 'pointer', textDecoration: 'underline', textDecorationStyle: 'dotted',
              textUnderlineOffset: '0.2em',
              // [Ny, #361-kaldsjekk 2026-10-09] En <button> er inline-block, og grunnlinjen dens er SISTE
              // linje. Uten dette havnet listemerket («2.») ved siste linje i et punkt som brytes over
              // flere linjer, og så ut som det hørte til teksten under (energiloven § 10-2 annet ledd).
              verticalAlign: 'top',
            }}
          >
            {punkt.tekst}
          </button>
          <Underinnhold blokker={punkt.innhold} onVelgNode={onVelgNode} />
        </li>
      ))}
    </ol>
  );
}

/**
 * [Ny, avslutningsnode-runden, 2026-10-09, issue #361] Det som står under et ledd eller punkt, i lovens
 * rekkefølge: punktlister og teksten etter dem (`avslutning`-noder), slik at leddet leses
 * innledning → punkter → avslutning. Før #361 lå avslutningen limt inn i leddets egen tekst og ble
 * derfor vist FØR punktene (energiloven § 10-2 annet ledd, forvaltningsloven § 18 d første ledd).
 *
 * <p>Avslutningen er sin egen node med egne tegnposisjoner, og av samme grunn som punktene (se
 * {@link Punktliste}) er den en knapp som VELGER noden, ikke taggbar inline her. Den står uten innrykk,
 * som vanlig tekst i leddet: den er fortsettelsen av leddet, ikke et nytt punkt.</p>
 */
function Underinnhold({ blokker, onVelgNode }: { blokker: Underblokk[]; onVelgNode: (eid: string) => void }) {
  if (blokker.length === 0) return null;
  return (
    <>
      {blokker.map((blokk) => blokk.type === 'punkter' ? (
        <Punktliste key={blokk.punkter[0].eid} punkter={blokk.punkter} onVelgNode={onVelgNode} />
      ) : (
        <p key={blokk.eid} style={{ margin: '0.5rem 0 0' }}>
          <button
            type="button"
            onClick={() => onVelgNode(blokk.eid)}
            title="Åpne teksten etter punktene for å tagge den"
            style={{
              background: 'none', border: 'none', padding: 0, margin: 0, font: 'inherit', color: 'inherit',
              textAlign: 'left', cursor: 'pointer', textDecoration: 'underline', textDecorationStyle: 'dotted',
              textUnderlineOffset: '0.2em',
            }}
          >
            {blokk.tekst}
          </button>
        </p>
      ))}
    </>
  );
}

function byggTre(noder: RettskildeNodeDto[]): TreNode[] {
  const perId = new Map<string, TreNode>(noder.map((n) => [n.id, { ...n, barn: [] }]));
  const rotnoder: TreNode[] = [];
  for (const node of perId.values()) {
    if (node.parentNodeId && perId.has(node.parentNodeId)) {
      perId.get(node.parentNodeId)!.barn.push(node);
    } else {
      rotnoder.push(node);
    }
  }
  return rotnoder;
}

/**
 * Bygger om vårt flate/nøstede nodetre til RettskildeTre sin form.
 * `antallKommentarer` gjenbrukes her som antall EGNE tekst-tagger på noden
 * (ikke håndbok-kommentarer, som ikke finnes ennå) — komponentens generiske
 * "tellemerke uten status"-visning passer fint til det inntil håndboken
 * finnes, siden `kommentarStatus` da alltid er undefined for oss.
 */
function tilTreVm(noder: TreNode[], taggAntallPerNode: Map<string, number>): TreNodeVm[] {
  return noder.map((n) => ({
    eId: n.eid,
    nodeType: n.nodeType as TreNodeVm['nodeType'],
    merke: n.nummer ?? '',
    tittel: n.overskrift ?? undefined,
    tekst: n.tekst ?? undefined,
    opphevet: n.opphevet,
    antallKommentarer: taggAntallPerNode.get(n.eid),
    children: n.barn.length > 0 ? tilTreVm(n.barn, taggAntallPerNode) : undefined,
  }));
}

function finnNode(noder: TreNode[], eid: string): TreNode | null {
  for (const n of noder) {
    if (n.eid === eid) return n;
    const funnet = finnNode(n.barn, eid);
    if (funnet) return funnet;
  }
  return null;
}

/**
 * Finner eId-ene til alle FORFEDRE av `eid` i treet (kapittel/underinndeling/paragraf-nivåene som må
 * være åpne for at `eid` skal være synlig) — punkt 2, rettskildedetalj-fikser 2026-09-02. Ekskluderer
 * selve `eid` (den trenger ikke være "åpen" for å være synlig, kun sine forfedre). Returnerer `null`
 * når `eid` ikke finnes i treet ennå (data ikke lastet, eller ukjent eId) — kalleren faller da tilbake
 * til en tom liste, «ingen gjettet fallback».
 */
function finnForfedrePath(noder: TreNode[], eid: string, sti: string[] = []): string[] | null {
  for (const n of noder) {
    if (n.eid === eid) return sti;
    const funnet = finnForfedrePath(n.barn, eid, [...sti, n.eid]);
    if (funnet) return funnet;
  }
  return null;
}

export default function RettskildeDetalj() {
  const { id } = useParams<{ id: string }>();
  const [searchParams] = useSearchParams();
  const navigate = useNavigate();
  const { taggKinds } = useKonfigurasjon();
  const [detalj, setDetalj] = useState<RettskildeDetaljType | null>(null);
  const [tre, setTre] = useState<TreNode[] | null>(null);
  const [tagger, setTagger] = useState<TekstTaggDto[]>([]);
  const [activeKind, setActiveKind] = useState<string>('');
  const [selectedEid, setSelectedEid] = useState<string | undefined>(undefined);
  const [referertAvTjenester, setReferertAvTjenester] = useState<TjenesteReferanseDto[]>([]);
  // Punkt 6/9 (avklaringsrunde 2026-08-13) — motsatt retning av Referanser under, men fra ANDRE
  // dokumenters (håndbok/rundskriv) noder, ikke fra en Tjeneste.
  const [referertAvDokumenter, setReferertAvDokumenter] = useState<DokumentReferanseDto[]>([]);

  // Hjemmel (2026-08-30) — header-metadatafeltet <dt class="basedOn">, DOKUMENTNIVÅ og bevisst
  // atskilt fra Referanser under (som er per-node løpetekst). Trygt å hente for ALLE doctyper/
  // kildetyper (serveren returnerer tom liste når feltet mangler, bekreftet KUN forskrifter har det i
  // dag) — samme "safe empty"-mønster som referertAvTjenester/-Dokumenter.
  const [hjemler, setHjemler] = useState<RettskildeHjemmelDto[]>([]);
  // Motsatt retning — kun ikke-tom for en LOV noe faktisk er hjemlet i.
  const [hjemletFor, setHjemletFor] = useState<RettskildeHjemletForDto[]>([]);
  // [Ny, issue #472 PR 1] Statusen per hjemmel og den samlede statusen (regnet ut av API-et, ikke lagret). Null = ikke hentet.
  const [hjemmelsstatus, setHjemmelsstatus] = useState<HjemmelsstatusDto | null>(null);
  // [Ny, nemnd/sekretariat-runden, 2026-09-09] Organrelasjonene denne rettskilden hjemler.
  // [ENDRET, issue #311] Alle strukturkanter hjemlet her (GET /api/rettskilder/{id}/strukturkanter) — ikke
  // bare relasjoner: tildelinger, medlemskap og kompetanse hjemlet i loven svarer på det samme spørsmålet.
  const [strukturkanter, setStrukturkanter] = useState<StrukturkantDto[]>([]);
  // [Ny, issue #429] Funn til vurdering som peker på denne rettskilden (også andre versjoner av samme verk, via ELI).
  const [funn, setFunn] = useState<FunnDto[]>([]);

  // «Endrer» (rettskildedetalj-fikser, 2026-09-02, punkt 5) — header-metadatafeltet <dt
  // class="changesToDocuments">Endrer</dt>, hvilke(t) andre dokument(er) DENNE rettskilden endrer.
  // DOKUMENTNIVÅ, samme "safe empty"-mønster som hjemler/hjemletFor over.
  const [endringer, setEndringer] = useState<RettskildeEndringDto[]>([]);

  // Punkt 8 — kun ikke-tomme for kildetype='Brukerveiledning' (§3.4/§3.2). Trygt å hente for ALLE
  // doctyper (serveren returnerer tom liste for enhver annen), samme "safe empty"-mønster som
  // referertAvTjenester/-Dokumenter over.
  const [nettsideStier, setNettsideStier] = useState<NettsideStiDto[]>([]);
  const [nettsideLenker, setNettsideLenker] = useState<NettsideLenkeMedMalDto[]>([]);
  const [filter, setFilter] = useState('');
  const [visAknXml, setVisAknXml] = useState(false);

  // «Vis kilde» (2026-09-03, issue #131) — original Lovdata-HTML-en (RettskildeEntitet.Innhold),
  // hentet lazy (kun ved klikk, ikke ved sidelast — samme "ikke tving frem en stor payload alle
  // besøk"-begrunnelse som visIkkeImportert i RettskilderListe.tsx) og kun for rettskildens levetid i
  // denne fanen (nullstilles ikke eksplisitt ved id-bytte siden komponenten remountes av React Router).
  const [visKilde, setVisKilde] = useState(false);
  const [kildeHtml, setKildeHtml] = useState<string | null>(null);
  const [kildeLaster, setKildeLaster] = useState(false);
  const [kildeFeil, setKildeFeil] = useState<string | null>(null);

  const [feil, setFeil] = useState<string | null>(null);
  const [taggFeil, setTaggFeil] = useState<string | null>(null);

  // Fanevalg (docs/30 §4 punkt 2 — saksbehandlertilpasningen 2026-09-02): Metadata / Innhold & tagging
  // / Relasjoner / Håndbok (sistnevnte kun for doctype='doc') — erstatter den tidligere endimensjonale
  // stabelen av <section>-er. INGEN endring i selve datainnhentingen/-logikken under, kun i hvordan den
  // vises.
  // Standard-fane «innhold» (rettskildedetalj-fikser, 2026-09-02, punkt 1) — de aller fleste brukere
  // vil se selve lovteksten først, ikke Metadata-fanen (Johanns live-testfunn 1).
  const [fane, setFane] = useState<Fane>('innhold');

  // Håndbok-forfatterflyt (2026-07-26) — kun relevant når kildetype='Rundskriv', se render under.
  const [alleRettskilder, setAlleRettskilder] = useState<RettskildeSammendrag[]>([]);
  const [visOpprettKapittel, setVisOpprettKapittel] = useState(false);
  const [nyKapittelNummer, setNyKapittelNummer] = useState('');
  const [nyKapittelOverskrift, setNyKapittelOverskrift] = useState('');
  const [kapittelFeil, setKapittelFeil] = useState<string | null>(null);
  const [kapittelLagrer, setKapittelLagrer] = useState(false);
  const [visOpprettKommentar, setVisOpprettKommentar] = useState(false);

  // «Opprett vilkår fra dette utdraget» (2026-07-31, docs/13-backlog.md §2.5) — tekst-først-
  // forfatterflyt: identifiser vilkåret i lovteksten via en umerket kind='vilkar'-tagg, opprett
  // vilkåret derfra (juridisk grunnlag forhåndsutfylt fra taggens node), koble taggen — UTEN å
  // samtidig plassere det i regelgrafen (det er et eget, senere steg, jf. Johanns egen presisering).
  const [opprettVilkarFraTaggId, setOpprettVilkarFraTaggId] = useState<string | null>(null);
  const [nyVilkarTittel, setNyVilkarTittel] = useState('');
  const [nyVilkarTjenesteId, setNyVilkarTjenesteId] = useState('');
  const [oppretterVilkarFraTag, setOppretterVilkarFraTag] = useState(false);

  // Referanser (2026-07-30) — kryssreferanser fra og til denne rettskilden, per node. Kilde-referanser
  // (Opprinnelse='import') er skrivebeskyttet; manuelle kan legges til/fjernes for enhver node.
  const [referanser, setReferanser] = useState<RettskildeReferanseDto[]>([]);
  const [nyReferanseRettskildeId, setNyReferanseRettskildeId] = useState('');
  const [nyReferanseEid, setNyReferanseEid] = useState('');
  const [leggerTilReferanse, setLeggerTilReferanse] = useState(false);
  const [referanseFeil, setReferanseFeil] = useState<string | null>(null);

  // Håndbok-nivå rettskildeomfang (2026-07-31) — hvilke rettskilder håndboken som HELHET omhandler,
  // distinkt fra Referanser over (som er per tekstavsnitt). Kun relevant når detalj.doctype === 'doc'.
  const [rettskildeomfang, setRettskildeomfang] = useState<HandbokRettskildeomfangDto[]>([]);
  const [nyOmfangRettskildeId, setNyOmfangRettskildeId] = useState('');
  const [leggerTilOmfang, setLeggerTilOmfang] = useState(false);
  const [omfangFeil, setOmfangFeil] = useState<string | null>(null);

  // [ENDRET, nedlagte aktører, 2026-12-03] + virksomheterPerId (hele DTO-en; `virksomhetPerId` under har bare navnet): aktøren en tagget
  // navneform peker på, så `gjeldende` på en nedlagt aktør vises som «Offisielt navn (fra–til)» i kjeden.
  const { visEier, virksomheterPerId: aktorPerId } = useVirksomheter();

  // Metadata-redigering (2026-08-13, avklaringsrunde punkt 3) — Eli forblir ALLTID skrivebeskyttet
  // (kun vist, aldri i dette skjemaet); de seks andre feltene fantes allerede på entiteten, men var
  // ikke skrivbare noe sted i UI-et før nå.
  const [redigererMetadata, setRedigererMetadata] = useState(false);
  const [metaKortnavn, setMetaKortnavn] = useState('');
  const [metaUtgiver, setMetaUtgiver] = useState('');
  const [metaInterntDokNr, setMetaInterntDokNr] = useState('');
  const [metaRevisjonsnr, setMetaRevisjonsnr] = useState('');
  const [metaVedtattAv, setMetaVedtattAv] = useState('');
  const [metaVedtaksdato, setMetaVedtaksdato] = useState('');
  const [metaGyldigTil, setMetaGyldigTil] = useState('');
  const [metaKonsolidertDato, setMetaKonsolidertDato] = useState('');
  const [lagrerMetadata, setLagrerMetadata] = useState(false);
  const [metadataFeil, setMetadataFeil] = useState<string | null>(null);

  // Irrelevant-markering (2026-08-30) — header-nivå «marker som irrelevant for regel-ide» +
  // fritekstkommentar. Toggelen er ALLTID synlig (ikke bak en «rediger»-knapp slik Metadata-
  // seksjonen over er) — dette er én enkeltstående handling (sett/fjern markeringen), ikke en
  // flerfelts skjemaredigering som trenger et eget redigeringsmodus.
  const [irrelevantMarkert, setIrrelevantMarkert] = useState(false);
  const [irrelevantKommentar, setIrrelevantKommentar] = useState('');
  const [lagrerIrrelevant, setLagrerIrrelevant] = useState(false);
  const [irrelevantFeil, setIrrelevantFeil] = useState<string | null>(null);

  async function lagreIrrelevant() {
    if (!id) return;
    setIrrelevantFeil(null);
    setLagrerIrrelevant(true);
    try {
      const oppdatert = await api.oppdaterRettskildeIrrelevant(id, {
        erIrrelevant: irrelevantMarkert,
        irrelevantKommentar: irrelevantKommentar.trim() || null,
      });
      setDetalj(oppdatert);
    } catch (err) {
      setIrrelevantFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved lagring av irrelevant-markering.');
    } finally {
      setLagrerIrrelevant(false);
    }
  }

  // Navnekandidat-fiks 3, del 2 (2026-08-30, docs/13-backlog.md §9) — manuell sveip-trigger for NØYAKTIG
  // denne rettskilden. Fantes ikke noe sted i UI-et før nå (kun via NavnekandidaterListe.tsx sitt
  // korpusomfattende/rettskilde-filtrerte sveip-panel, ikke herfra) — brukere som nettopp har
  // (re)importert ELLER lagt merke til at en kjent lov mangler kandidater hadde ingen synlig måte å
  // trigge det på uten å bytte side og lete opp riktig rettskilde i en nedtrekksliste der.
  const [sveiper, setSveiper] = useState(false);
  const [sveipFeil, setSveipFeil] = useState<string | null>(null);
  const [sveipResultat, setSveipResultat] = useState<{ funnet: number; nye: number; utenfor: string | null } | null>(null);

  async function kjorSveip() {
    if (!id) return;
    setSveiper(true);
    setSveipFeil(null);
    setSveipResultat(null);
    try {
      const resultat = await api.sveipNavnekandidater({ rettskildeId: id });
      setSveipResultat({
        funnet: resultat.antallTreffFunnet, nye: resultat.antallNyeKandidater, utenfor: utenforAktorkoenTekst(resultat.utenforAktorkoen),
      });
    } catch (err) {
      setSveipFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved sveip.');
    } finally {
      setSveiper(false);
    }
  }

  function startRedigerMetadata() {
    if (!detalj) return;
    setMetaKortnavn(detalj.kortnavn ?? '');
    setMetaUtgiver(detalj.utgiver ?? '');
    setMetaInterntDokNr(detalj.interntDokNr ?? '');
    setMetaRevisjonsnr(detalj.revisjonsnr ?? '');
    setMetaVedtattAv(detalj.vedtattAv ?? '');
    setMetaVedtaksdato(detalj.vedtaksdato ?? '');
    setMetaGyldigTil(detalj.gyldigTil ?? '');
    setMetaKonsolidertDato(detalj.konsolidertDato ?? '');
    setMetadataFeil(null);
    setRedigererMetadata(true);
  }

  async function lagreMetadata(e: FormEvent) {
    e.preventDefault();
    if (!id) return;
    setMetadataFeil(null);
    setLagrerMetadata(true);
    try {
      const oppdatert = await api.oppdaterRettskildeMetadata(id, {
        kortnavn: metaKortnavn.trim() || null,
        utgiver: metaUtgiver.trim() || null,
        interntDokNr: metaInterntDokNr.trim() || null,
        revisjonsnr: metaRevisjonsnr.trim() || null,
        vedtattAv: metaVedtattAv.trim() || null,
        vedtaksdato: metaVedtaksdato || null,
        gyldigTil: metaGyldigTil || null,
        konsolidertDato: metaKonsolidertDato || null,
      });
      setDetalj(oppdatert);
      setRedigererMetadata(false);
    } catch (err) {
      setMetadataFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved lagring av metadata.');
    } finally {
      setLagrerMetadata(false);
    }
  }

  // [FJERNET, tagg-synlig-runden, 2026-09-08] Her sto:
  //     if (!activeKind && taggKinds.length > 0) setActiveKind(taggKinds[0].id);
  // Det var DEN feilen Johann så: aktivt lag ble forhåndsvalgt til det første konfigurerte laget
  // («Begrep») uten å se på hvilke lag noden faktisk har tagger i. Åpner man forskrift
  // 2005-06-17-657 § 1 ledd-1, som kun har `virksomhet`-tagger, viste tagg-listen 14 rader mens
  // teksten sto helt umarkert — det ser ut som taggingen ikke virker.
  //
  // `activeKind` er nå TOM til brukeren faktisk velger et lag, og `TagTekst` deriverer visningen
  // fra nodens egne tagger så lenge den er tom (se `velgAktivtLag`). Defaulten må ligge DER og ikke
  // her, fordi den skal følge noden som vises: `activeKind` er sidenivå-tilstand, mens taggene
  // varierer per node. Setter brukeren et lag selv, står valget — også når han bytter node.

  useEffect(() => {
    if (!id) return;
    setFeil(null);
    setDetalj(null);
    setTre(null);
    setSelectedEid(undefined);
    Promise.all([api.hentRettskilde(id), api.hentNoder(id), api.hentTagger(id)])
      .then(([d, noder, egneTagger]) => {
        setDetalj(d);
        setTre(byggTre(noder));
        setTagger(egneTagger);
        setIrrelevantMarkert(d.erIrrelevant);
        setIrrelevantKommentar(d.irrelevantKommentar ?? '');
      })
      .catch((e) => setFeil(e instanceof ApiError ? e.message : 'Ukjent feil ved henting av rettskilden.'));
    api.hentReferertAvTjenester(id).then(setReferertAvTjenester).catch(() => setReferertAvTjenester([]));
    api.hentReferertAvDokumenter(id).then(setReferertAvDokumenter).catch(() => setReferertAvDokumenter([]));
    api.hentReferanser(id).then(setReferanser).catch(() => setReferanser([]));
    api.hentHjemmel(id).then(setHjemler).catch(() => setHjemler([]));
    api.hentHjemmelFor(id).then(setHjemletFor).catch(() => setHjemletFor([]));
    api.hentHjemmelsstatus(id).then(setHjemmelsstatus).catch(() => setHjemmelsstatus(null));
    api.hentStrukturkanterForRettskilde(id).then(setStrukturkanter).catch(() => setStrukturkanter([]));
    api.hentFunn({ rettskildeId: id }).then(setFunn).catch(() => setFunn([]));
    api.hentRettskildeEndringer(id).then(setEndringer).catch(() => setEndringer([]));
    api.hentRettskildeStier(id).then(setNettsideStier).catch(() => setNettsideStier([]));
    api.hentRettskildeNettsideLenker(id).then(setNettsideLenker).catch(() => setNettsideLenker([]));
    api.hentHandbokRettskildeomfang(id).then(setRettskildeomfang).catch(() => setRettskildeomfang([]));
  }, [id]);

  async function leggTilOmfang() {
    if (!id || !nyOmfangRettskildeId) return;
    setOmfangFeil(null);
    setLeggerTilOmfang(true);
    try {
      const nytt = await api.leggTilHandbokRettskildeomfang(id, nyOmfangRettskildeId);
      setRettskildeomfang((forrige) => [...forrige, nytt]);
      setNyOmfangRettskildeId('');
    } catch (err) {
      setOmfangFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved lagring av rettskildeomfang.');
    } finally {
      setLeggerTilOmfang(false);
    }
  }

  async function fjernOmfang(omfangId: string) {
    if (!id) return;
    await api.fjernHandbokRettskildeomfang(id, omfangId);
    setRettskildeomfang((forrige) => forrige.filter((o) => o.id !== omfangId));
  }

  // Egen effekt for ?eid= (i stedet for kun å lese den én gang inni data-lastingen over) — en lenke
  // KAN peke til en annen node i SAMME rettskilde (typisk: en intern kryssreferanse i løpeteksten,
  // 2026-07-30), og da endres kun søkeparameteren, ikke `id` — uten denne egne effekten ville
  // navigasjonen "henge fast" på forrige valgte node siden data-lastingseffekten over ikke kjører på nytt.
  useEffect(() => {
    const eidFraLenke = searchParams.get('eid');
    if (eidFraLenke) setSelectedEid(eidFraLenke);
  }, [searchParams]);

  // «alleRettskilder» dekker nå både håndbok-lovreferanser og den generelle Referanser-seksjonen —
  // derfor hentet uavhengig av kildetype (var tidligere kun for Rundskriv).
  useEffect(() => {
    api.hentRettskilder().then(setAlleRettskilder).catch(() => setAlleRettskilder([]));
  }, []);

  // [Ny, 2026-09-02, issue #115] Nodene til hver rettskilde faktisk referert fra «Referanser»-
  // seksjonen (kan peke til EN HVILKEN SOM HELST rettskilde, ikke bare denne — til forskjell fra
  // `detaljNoderPerRettskilde` under som er avgrenset til `detalj.id`) — slik at `eidVisningstekst`
  // kan vise målnodens tittel i stedet for den rå eId-en som lenketekst. Samme
  // henteregister-mønster som `noderPerRettskilde`/`sikreNoderFor` i TjenesteDetalj.tsx.
  const [referanseNoderPerRettskilde, setReferanseNoderPerRettskilde] = useState<Map<string, RettskildeNodeDto[]>>(new Map());
  useEffect(() => {
    // [ENDRET, hjemmel-presisjon-runden, 2026-09-10, issue #217] Hjemlenes MÅL-lover hentes med i
    // samme register. Fra og med #217 kan en hjemmel peke på en ledd-node («…/§13-1/ledd-4»), og en
    // etikett for den kan bare bygges fra nodene i den refererte loven — det er nettopp det
    // `paragrafEtikett` gjør når den klatrer opp til paragrafen.
    const maal = new Set([
      ...referanser.map((r) => r.tilRettskildeId),
      ...hjemler.map((h) => h.hjemmelRettskildeId),
    ]);
    for (const rettskildeId of maal) {
      if (referanseNoderPerRettskilde.has(rettskildeId)) continue;
      api.hentNoder(rettskildeId)
        .then((noder) => setReferanseNoderPerRettskilde((forrige) => new Map(forrige).set(rettskildeId, noder)))
        .catch(() => {
          // Ingen gjettet fallback — visningen faller tilbake til rå eId når nodene ikke lot seg hente.
        });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [referanser, hjemler]);
  function referanseVisningstekst(r: RettskildeReferanseDto): string {
    return eidVisningstekst(r.tilEid, alleRettskilder, referanseNoderPerRettskilde) ?? r.tilEid;
  }

  // Registry for «Koble til …»-handlingen i tagg-listen (byggesteg 2) — kandidater for kind='begrep'/'tjeneste'.
  const [registry, setRegistry] = useState<Registry>({});
  // Kobler-visning for allerede-koblede tagger («resolveRef») — 2026-07-30, se TagTekst.tsx.
  const [begrepPerId, setBegrepPerId] = useState<Map<string, string>>(new Map());
  const [tjenestePerId, setTjenestePerId] = useState<Map<string, string>>(new Map());
  const [vilkarPerId, setVilkarPerId] = useState<Map<string, string>>(new Map());
  const [regelnodePerId, setRegelnodePerId] = useState<Map<string, string>>(new Map());
  // [Ny, navnekandidat-wizard-runden, 2026-09-07] Navn per virksomhet, for det nye 'virksomhet'-
  // tagg-laget (se taggkind-seeden i Program.cs). Uten dette ville en koblet virksomhet-tagg vist
  // en rå GUID i tagg-listen i stedet for virksomhetens navn.
  const [virksomhetPerId, setVirksomhetPerId] = useState<Map<string, string>>(new Map());
  // [Ny, navneform-kjede-runden, 2026-09-08] Navneformene (Begrepskategori='virksomhet'), nøklet på
  // sin egen id — det ER en virksomhet-taggs `refId` etter denne runden. Brukes både til å resolve
  // kjeden (`resolveRef`) og som kandidatliste for «Koble til …» i virksomhet-laget.
  const [navneformPerId, setNavneformPerId] = useState<Map<string, BegrepDto>>(new Map());
  const [rotnodeId, setRotnodeId] = useState<string | undefined>(undefined);
  // [Ny, issue #378 B6] Hva taggene mot GENERISKE navneformer («styret», «departementet») betyr i denne rettskilden — bindingen avgjør,
  // per paragraf. Nøklet på taggens id. Tomt kart = ingen generiske tagger (eller ikke lastet ennå): taggen står da ukoblet.
  const [generiskPerTagg, setGeneriskPerTagg] = useState<Map<string, GeneriskTaggOppslag>>(new Map());
  useEffect(() => {
    if (!id) return;
    api.hentGeneriskeTagger(id).then((r) => setGeneriskPerTagg(new Map(r.map((o) => [o.taggId, o])))).catch(() => setGeneriskPerTagg(new Map()));
  }, [id, tagger]);
  // [Ny, docs/39 §5] Per tagg: referansen (også begreper i et annet registers eie, som de maskinelt foreslåtte fra begrepsforekomstene), kilden og
  // aktøren som har ansvaret nå. Tomt kart = ikke lastet ennå, og kjeden faller da tilbake på det som er lastet over.
  const [oppslagPerTagg, setOppslagPerTagg] = useState<Map<string, TaggOppslagDto>>(new Map());
  useEffect(() => {
    if (!id) return;
    api.hentTaggoppslag(id).then((r) => setOppslagPerTagg(new Map(r.map((o) => [o.taggId, o])))).catch(() => setOppslagPerTagg(new Map()));
  }, [id, tagger]);
  useEffect(() => {
    Promise.all([
      api.hentBegreper(), api.hentTjenester(), api.hentVilkarListe(), api.hentRegelnodeListe(),
      api.hentVirksomheter(),
    ])
      .then(([begreper, tjenester, vilkarListe, regelnoder, virksomheter]) => {
        // [Ny, navneform-kjede-runden, 2026-09-08] Navneformene, altså begrep med kategori
        // 'virksomhet'. Skilles ut her fordi de er referansemålet for virksomhet-tagger.
        const navneformer = begreper.filter((b) => b.begrepskategori === 'virksomhet');
        // [ENDRET, registernavn-runden, 2026-09-08] visningsnavn, ikke navn. Dette kartet mater BÅDE
        // kandidat-etiketten i taggvelgeren og selve taggetiketten i løpeteksten (resolveRef under) —
        // det var nettopp her Johann så «Gaivuona suohkan kåfjord kommune kaivuonon komuuni».
        const virksomhetNavnPerId = new Map(virksomheter.map((v) => [v.id, v.visningsnavn]));
        setRegistry({
          begrep: begreper.map((b) => ({ ref: b.id, label: b.term })),
          tjeneste: tjenester.map((t) => ({ ref: t.id, label: t.tittel })),
          // [ENDRET, navneform-kjede-runden, 2026-09-08] Kandidatene for virksomhet-laget er nå
          // NAVNEFORMER, ikke virksomheter — en virksomhet-taggs RefId må peke på en navneform, så en
          // virksomhet-id her ville blitt AVVIST av KobleTilEntitetAsync. Etiketten viser begge ledd
          // («Karasjok — Karasjoga gielda / Karasjok kommune»), siden en bar term ikke er nok til å
          // velge riktig når flere virksomheter har samme kortform.
          virksomhet: navneformer.map((b) => ({
            ref: b.id,
            label: b.virksomhetReferanseId && virksomhetNavnPerId.has(b.virksomhetReferanseId)
              ? `${b.term} — ${virksomhetNavnPerId.get(b.virksomhetReferanseId)}`
              : b.term,
          })),
        });
        setNavneformPerId(new Map(navneformer.map((b) => [b.id, b])));
        setVirksomhetPerId(virksomhetNavnPerId);
        setBegrepPerId(new Map(begreper.map((b) => [b.id, b.term])));
        setTjenestePerId(new Map(tjenester.map((t) => [t.id, t.tittel])));
        setVilkarPerId(new Map(vilkarListe.map((v) => [v.id, v.tittel])));
        setRegelnodePerId(new Map(regelnoder.map((r) => [r.id, r.tittel])));
        // Bevisst forenkling (kun ett vilkårstre finnes i dag) — se plan «Sammenhengende navigasjon».
        setRotnodeId(tjenester.find((t) => t.rotnodeId)?.rotnodeId ?? undefined);
      })
      .catch(() => setRegistry({})); // ingen bruker valgt ennå e.l. — «Koble til» skjules bare
  }, []);

  // Referanse-kandidater for håndbok-kommentarers MinimalEditor, ut over rettskilder (2026-07-31,
  // docs/13-backlog.md §2.4) — samme Vilkår/Tjeneste-registre som resolveRef under bruker, bare snudd
  // om til {id,label}-listeform. Kun en typet peker (kind+id), ingen tekst-fletting.
  const alleVilkarForReferanse = useMemo(
    () => [...vilkarPerId.entries()].map(([id, label]) => ({ id, label })),
    [vilkarPerId],
  );
  const alleTjenesterForReferanse = useMemo(
    () => [...tjenestePerId.entries()].map(([id, label]) => ({ id, label })),
    [tjenestePerId],
  );

  type Kjede = { label: string; href: string | null; mellomledd?: ReactNode; mellomleddTekst?: string; titleTillegg?: string };

  /**
   * [Ny, docs/39 §3 og §5] Kjeden med kilden til taggen og den ansvarlige aktøren. Kilden står som et merke i taggraden og i hover på markeringen
   * («Kilde: Mønster»). For et aktørnavn går lenken til aktøren som har ansvaret NÅ: en utgått aktør vises som «utgått: X», og lenken går til
   * etterfølgeren. Deler kjeden seg, eller er etterfølgeren ukjent, står det, uten lenke (ingen gjetting).
   */
  function resolveRef(kind: TagKindId, ref: string, taggId?: string): Kjede | undefined {
    const o = taggId ? oppslagPerTagg.get(taggId) : undefined;
    const tagg = taggId ? tagger.find((t) => t.id === taggId) : undefined;
    let kjede = resolveRefGrunn(kind, ref, taggId);
    if (!kjede && kind === 'begrep' && o?.term) {
      // Et begrep som ikke er i brukerens begrepsliste (eid av et departement, maskinelt foreslått fra en begrepsforekomst).
      kjede = {
        label: o.term,
        href: `/begreper/${ref}`,
        mellomledd: <BegrepskategoriTag kategori={o.kategori} />,
        mellomleddTekst: o.kategori ?? (o.godkjenning === 'maskinelt_foreslatt' ? 'begrep, maskinelt foreslått' : 'begrep'),
      };
    }
    if (kjede && kind === 'begrep' && o?.kategori && !kjede.mellomledd) {
      kjede = { ...kjede, mellomledd: <BegrepskategoriTag kategori={o.kategori} />, mellomleddTekst: o.kategori };
    }
    const a = o?.ansvarlig;
    if (kjede && a && (a.utgatt.length > 0 || a.etterfolgere.length > 0 || a.etterfolgerUkjent)) {
      const tekst = ansvarligTekst(a);
      kjede = {
        ...kjede,
        label: tekst.label,
        href: tekst.ansvarligId ? `/virksomheter/${tekst.ansvarligId}` : null,
        mellomledd: <>{kjede.mellomledd} <Tag data-size="sm" data-color="warning" title={tekst.forklaring}>{tekst.merke}</Tag></>,
        mellomleddTekst: `${kjede.mellomleddTekst ? `${kjede.mellomleddTekst}; ` : ''}${tekst.forklaring}`,
      };
    }
    if (!kjede) return undefined;
    const kilde = tagg?.kilde ?? o?.kilde ?? null;
    const kildeDetalj = tagg?.kildeDetalj ?? o?.kildeDetalj ?? null;
    return {
      ...kjede,
      mellomledd: <>{kjede.mellomledd} <TaggKildeTag kilde={kilde} detalj={kildeDetalj} /></>,
      titleTillegg: [kjede.titleTillegg, `Kilde: ${taggKildeTekst(kilde)}${kildeDetalj ? ` (${kildeDetalj})` : ''}`]
        .filter(Boolean).join('. '),
    };
  }

  function resolveRefGrunn(kind: TagKindId, ref: string, taggId?: string): Kjede | undefined {
    if (kind === 'begrep' && begrepPerId.has(ref)) return { label: begrepPerId.get(ref)!, href: `/begreper/${ref}` };
    if (kind === 'tjeneste' && tjenestePerId.has(ref)) return { label: tjenestePerId.get(ref)!, href: `/tjenester/${ref}` };
    if (kind === 'vilkar' && vilkarPerId.has(ref) && rotnodeId) {
      return { label: vilkarPerId.get(ref)!, href: `/vilkarstre/${rotnodeId}?fokusVilkar=${ref}` };
    }
    if (kind === 'regel' && regelnodePerId.has(ref) && rotnodeId) {
      return { label: regelnodePerId.get(ref)!, href: `/vilkarstre/${rotnodeId}?fokusVilkar=${ref}` };
    }
    // [ENDRET, navneform-kjede-runden, 2026-09-08] En virksomhet-taggs `ref` er NAVNEFORMENS id, ikke
    // virksomhetens — se TekstTaggEntitet.RefId. Vi resolver derfor hele kjeden:
    //   tagget tekst «Karasjok» → navneformen (som bærer navneformgrunnen) → virksomheten.
    // Lenken går fortsatt til VIRKSOMHETEN (det er destinasjonen saksbehandleren vil til), men
    // navneformgrunnen vises som et mellomledd, slik at det er synlig AT «Karasjok» bare er en
    // kortform og ikke virksomhetens offisielle navn.
    if (kind === 'virksomhet') {
      const navneform = navneformPerId.get(ref);
      // [Ny, issue #378 B6] Generisk navneform: kjeden er «styret» → [Generisk omtale] → det bindingen sier for denne rettskilden og
      // paragrafen. Uten godkjent binding står taggen ukoblet (ingen gjettet lenke).
      // [ENDRET, issue #394 AK 2] Kjeden vises ALLTID — aldri navneformens rå id. «departementet» → [Generisk omtale] [Binding/Standardregel
      // + status] → referenten, eller «generisk omtale, ikke avklart» uten lenke når verken en vurdert binding eller standardregelen gir svar.
      if (navneform?.navneformgrunn === 'generisk') {
        const o = taggId ? generiskPerTagg.get(taggId) : undefined;
        const kildeTekst = generiskKildeTekst(o?.kilde, o?.bindingStatus, o?.regel);
        // [Ny, issue #486] En vurdert tagg per forekomst sier at ordet ikke er en aktør her (fremmed stat, ikke aktør, funksjon …): lesningen er
        // svaret, uten lenke. Et forslag per forekomst som ikke er vurdert, vises ved siden av «ikke avklart» med sine egne merker (docs/09 §57).
        if (o?.status === 'ikke_aktor') {
          return {
            label: `ikke aktør her: ${o.lesning ? (FOREKOMSTLESNING_TEKST[o.lesning] ?? o.lesning) : 'ukjent lesning'}`,
            href: null,
            mellomledd: <><NavneformgrunnTag grunn="generisk" /> <GeneriskKildeTagger oppslag={o} /></>,
            mellomleddTekst: `${navneform.term} (generisk; tagg per forekomst)`,
          };
        }
        if (!o?.referent && o?.forekomstforslag) {
          const f = o.forekomstforslag;
          return {
            label: f.referent ? f.referent.navn : f.lesning === 'slutning' ? 'ikke avklart' : 'ingen aktør',
            href: f.referent ? (f.referent.type === 'virksomhet' ? `/virksomheter/${f.referent.id}` : `/begreper/${f.referent.id}`) : null,
            mellomledd: <><NavneformgrunnTag grunn="generisk" /> <ForekomstforslagTagger forslag={f} /></>,
            mellomleddTekst: `${navneform.term} (generisk; ${forekomstforslagTekst(f)})`,
            titleTillegg: f.begrunnelse ?? undefined,
          };
        }
        if (!o?.referent) {
          return {
            // [ENDRET, docs/39 §5] «binding mangler»: ingen vurdert binding og ingen standardregel sier hva omtalen betyr her. Ingen gjetning.
            label: o ? 'binding mangler (generisk omtale, ikke avklart)' : 'generisk omtale (laster …)',
            href: null,
            mellomledd: <><NavneformgrunnTag grunn="generisk" />{o && <> <GeneriskKildeTagger oppslag={o} /></>}</>,
            mellomleddTekst: `${navneform.term} (generisk)`,
            titleTillegg: o?.regel ? o.regel.forklaring : undefined,
          };
        }
        return {
          label: o.referent.navn,
          href: o.referent.type === 'virksomhet' ? `/virksomheter/${o.referent.id}` : `/begreper/${o.referent.id}`,
          mellomledd: <><NavneformgrunnTag grunn="generisk" /> <GeneriskKildeTagger oppslag={o} /></>,
          mellomleddTekst: `${navneform.term} (generisk; ${kildeTekst})`,
          titleTillegg: o.kilde === 'regel' && o.regel ? [o.regel.forklaring, ...o.regel.merknader].join(' ') : undefined,
        };
      }
      if (!navneform?.virksomhetReferanseId) return undefined;
      // [ENDRET, tagg-synlig-runden, 2026-09-08] Hovedleddet er den GJELDENDE NAVNEFORMEN («Karasjok
      // kommune»), ikke virksomhetens tospråklige registernavn («Karasjoga gielda / Karasjok
      // kommune») — kjeden blir `«Karasjok» → [Kortform] → «Karasjok kommune»`. Registernavnet er
      // fortsatt sant og nyttig, men er flyttet til hover (`titleTillegg`) framfor å være
      // hovedleddet. Se `finnHovedledd` for HVORFOR mellomleddet slås opp i visningen i stedet for å
      // være en navneform→navneform-kobling i datamodellen.
      const kjede = finnHovedledd(
        navneform.virksomhetReferanseId,
        [...navneformPerId.values()],
        virksomhetPerId.get(navneform.virksomhetReferanseId),
      );
      if (!kjede) return undefined;
      return {
        label: kjede.hovedledd,
        href: `/virksomheter/${navneform.virksomhetReferanseId}`,
        // NavneformgrunnTag er ÉN delt kilde for visning av navneformgrunn (docs/09 §15) — bygget her
        // i kalleren, siden TagTekst bevisst ikke kjenner navneform-domenet.
        mellomledd: <NavneformgrunnTag grunn={navneform.navneformgrunn} aktor={aktorPerId.get(navneform.virksomhetReferanseId)} />,
        // [ENDRET, nedlagte aktører, 2026-12-03] Tooltipet bruker samme etikett som merket (før den rå koden, f.eks. «gjeldende»).
        mellomleddTekst: navneform.navneformgrunn
          ? `${navneform.term} (${navneformgrunnEtikett(navneform.navneformgrunn, aktorPerId.get(navneform.virksomhetReferanseId))})`
          : navneform.term,
        titleTillegg: kjede.registernavn && `Registernavn: ${kjede.registernavn}`,
      };
    }
    return undefined;
  }

  async function handleKobleTag(taggId: string, ref: string) {
    if (!id) return;
    setTaggFeil(null);
    try {
      const oppdatert = await api.kobleTaggTilEntitet(id, taggId, { refId: ref });
      setTagger((forrige) => forrige.map((t) => (t.id === taggId ? oppdatert : t)));
    } catch (e) {
      setTaggFeil(e instanceof ApiError ? e.message : 'Ukjent feil ved kobling av tagg.');
    }
  }

  /** Åpner skjemaet for «opprett vilkår fra dette utdraget» — tittel forhåndsutfylt fra selve sitatet. */
  function startOpprettVilkarFraTag(taggId: string) {
    const tagg = tagger.find((t) => t.id === taggId);
    setOpprettVilkarFraTaggId(taggId);
    setNyVilkarTittel(tagg?.quoteExact.slice(0, 80) ?? '');
    setNyVilkarTjenesteId('');
    setTaggFeil(null);
  }

  /**
   * Oppretter Vilkåret (juridisk grunnlag forhåndsutfylt fra rettskilden + taggens node) og kobler
   * umiddelbart den umerkede taggen til det — bevisst UTEN å plassere det i regelgrafen (Johanns egen
   * presisering, docs/13-backlog.md §2.5: identifisere og bygge treet er to separate, senere steg).
   */
  async function opprettVilkarFraTag(e: FormEvent) {
    e.preventDefault();
    if (!id || !opprettVilkarFraTaggId || !nyVilkarTittel.trim() || !nyVilkarTjenesteId) return;
    const tagg = tagger.find((t) => t.id === opprettVilkarFraTaggId);
    if (!tagg) return;
    setTaggFeil(null);
    setOppretterVilkarFraTag(true);
    try {
      const nyttVilkar = await api.opprettVilkar({
        tittel: nyVilkarTittel.trim(), beskrivelse: null, generiskMal: null, vilkarstype: 'formell',
        gjelderRolle: null,
        juridiskGrunnlag: detalj ? [{ kilde: detalj.tittel, eId: tagg.nodeEid }] : null,
        begrepId: null, vurderingstype: 'regelbasert', parametreJson: null, skjonnsgrunnlagBegrepId: null,
        skjonnsmomenter: null, kreverDokumentasjon: false, eskaleringsrolle: null, veiledningTilBruker: null,
        veiledningTilSaksbehandler: null, erFormel: false, formelBeskrivelse: null,
        tjenesteId: nyVilkarTjenesteId,
      });
      const oppdatertTagg = await api.kobleTaggTilEntitet(id, opprettVilkarFraTaggId, { refId: nyttVilkar.id });
      setTagger((forrige) => forrige.map((t) => (t.id === oppdatertTagg.id ? oppdatertTagg : t)));
      setVilkarPerId((forrige) => new Map(forrige).set(nyttVilkar.id, nyttVilkar.tittel));
      setOpprettVilkarFraTaggId(null);
      setNyVilkarTittel('');
      setNyVilkarTjenesteId('');
    } catch (err) {
      setTaggFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved opprettelse av vilkår fra tagg.');
    } finally {
      setOppretterVilkarFraTag(false);
    }
  }

  async function refetchNoder(velgEid?: string) {
    if (!id) return;
    const noder = await api.hentNoder(id);
    setTre(byggTre(noder));
    if (velgEid) setSelectedEid(velgEid);
  }

  async function opprettKapittel(parentNodeId: string | null) {
    if (!id || !nyKapittelNummer.trim()) return;
    setKapittelFeil(null);
    setKapittelLagrer(true);
    try {
      const kapittel = await api.opprettKapittelNode(id, {
        parentNodeId,
        nummer: nyKapittelNummer.trim(),
        overskrift: nyKapittelOverskrift.trim() || null,
      });
      setNyKapittelNummer('');
      setNyKapittelOverskrift('');
      setVisOpprettKapittel(false);
      await refetchNoder(kapittel.eid);
    } catch (err) {
      setKapittelFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved opprettelse av kapittel.');
    } finally {
      setKapittelLagrer(false);
    }
  }

  const taggerPerNode = useMemo(() => {
    const kart = new Map<string, TextTag[]>();
    for (const t of tagger) {
      const liste = kart.get(t.nodeEid) ?? [];
      liste.push({ id: t.id, start: t.startOffset, end: t.endOffset, kind: t.kind, ref: t.refId, kreverGjennomgang: t.kreverGjennomgang });
      kart.set(t.nodeEid, liste);
    }
    return kart;
  }, [tagger]);

  const taggAntallPerNode = useMemo(() => {
    const kart = new Map<string, number>();
    for (const t of tagger) kart.set(t.nodeEid, (kart.get(t.nodeEid) ?? 0) + 1);
    return kart;
  }, [tagger]);

  const treVm = useMemo(() => (tre ? tilTreVm(tre, taggAntallPerNode) : []), [tre, taggAntallPerNode]);
  const valgtNode = useMemo(() => (tre && selectedEid ? finnNode(tre, selectedEid) : null), [tre, selectedEid]);
  // [Ny, punktliste-runden, 2026-09-09, issue #213] Underordnede punkt-noder til den valgte noden.
  // [ENDRET, avslutningsnode-runden, 2026-10-09, issue #361] Punktene OG avslutningene, i lovens rekkefølge.
  const innholdUnderValgt = useMemo(() => (valgtNode ? underordnetInnhold(valgtNode) : []), [valgtNode]);
  const antallPunkterUnderValgt = innholdUnderValgt.reduce((sum, b) => sum + (b.type === 'punkter' ? b.punkter.length : 0), 0);
  const harAvslutningUnderValgt = innholdUnderValgt.some((b) => b.type === 'avslutning');

  // Punkt 2 (rettskildedetalj-fikser, 2026-09-02) — dyplenke via ?eid= skal åpne strukturen rundt
  // treffet, ikke bare velge det. `eidFraUrl` (i motsetning til `selectedEid`) endres KUN ved reell
  // navigasjon (URL-en, ikke brukerens manuelle klikk i treet — onSelect kaller kun setSelectedEid,
  // aldri setSearchParams) — brukt som `key` på RettskildeTre under slik at treet kun remountes (og
  // dermed re-initialiserer sin expanded-tilstand fra defaultExpanded) ved en faktisk dyplenke-
  // navigasjon, ikke ved vanlig browsing i treet.
  const eidFraUrl = searchParams.get('eid') ?? undefined;
  const forfedrePath = useMemo(
    () => (tre && eidFraUrl ? (finnForfedrePath(tre, eidFraUrl) ?? []) : []),
    [tre, eidFraUrl],
  );

  // Lesbar visning av "Referert fra håndbøker/andre dokumenter"s TilEid (funn 2, avklaringsrunde
  // 2026-08-13) — TilEid peker alltid på en node i DENNE rettskilden (det er nettopp derfor raden
  // dukker opp her), så vi slår den opp mot vår egen, allerede lastede nodeliste (flatet ut fra
  // treet) og gjenbruker eidVisningstekst-mønsteret fra TjenesteDetalj.tsx i stedet for å vise den
  // rå eId-kjeden. Faller ALLTID tilbake til rå eId når noden ikke er funnet ennå — «ingen gjettet
  // fallback».
  const detaljNoderPerRettskilde = useMemo(() => {
    const kart = new Map<string, RettskildeNodeDto[]>();
    if (!detalj || !tre) return kart;
    const flate: RettskildeNodeDto[] = [];
    function samle(noder: TreNode[]) {
      for (const n of noder) {
        flate.push(n);
        samle(n.barn);
      }
    }
    samle(tre);
    kart.set(detalj.id, flate);
    return kart;
  }, [detalj, tre]);
  const detaljSomSammendrag = useMemo(
    () => (detalj ? [{
      id: detalj.id, virksomhetId: detalj.virksomhetId, eli: detalj.eli, tittel: detalj.tittel,
      kortnavn: detalj.kortnavn, kildetype: detalj.kildetype, ansvarligDepartement: detalj.ansvarligDepartement,
      erIrrelevant: detalj.erIrrelevant, irrelevantKommentar: detalj.irrelevantKommentar, ikrafttredelseRaa: null,
    }] : []),
    [detalj],
  );
  function tilEidVisning(tilEid: string): string {
    return eidVisningstekst(tilEid, detaljSomSammendrag, detaljNoderPerRettskilde) ?? tilEid;
  }

  // Innebygde referanse-lenker i selve løpeteksten (2026-07-30) — samme kilde som "Referanser"-
  // seksjonen under, men kun de med en kjent tekstposisjon (import-referanser der parseren fant et
  // entydig treff; manuelle referanser har ingen posisjon og vises kun i lista under).
  const inlineReferanser = useMemo(
    () =>
      valgtNode
        ? referanser
            .filter((r) => r.fraNodeId === valgtNode.id && r.tekstStart != null && r.tekstLengde != null)
            .map((r) => ({
              start: r.tekstStart!,
              end: r.tekstStart! + r.tekstLengde!,
              href: rettskildeLenkeForId(r.tilRettskildeId, r.tilEid),
            }))
        : [],
    [referanser, valgtNode],
  );

  /** eId-prefiksmatch — en referanse til f.eks. "…/§4-1/ledd-2" skal fortsatt vises på §4-1-noden. */
  function eidMatcherNode(tilEid: string, nodeEid: string): boolean {
    return tilEid === nodeEid || tilEid.startsWith(`${nodeEid}/`);
  }

  // Punkt 6/9 — samme "referert av"-koblinger som de globale listene lenger opp, men filtrert til
  // NØYAKTIG den valgte noden, slik at de vises rett ved siden av teksten de faktisk peker på.
  const referertAvTjenesterForNode = useMemo(
    () => (valgtNode ? referertAvTjenester.filter((r) => eidMatcherNode(r.tilEid, valgtNode.eid)) : []),
    [referertAvTjenester, valgtNode],
  );
  const referertAvDokumenterForNode = useMemo(
    () => (valgtNode ? referertAvDokumenter.filter((r) => eidMatcherNode(r.tilEid, valgtNode.eid)) : []),
    [referertAvDokumenter, valgtNode],
  );

  // «Vis kilde» (issue #131) — henter kun ved FØRSTE klikk (kildeHtml er null inntil da), etterfølgende
  // toggles gjenbruker det allerede hentede svaret uten et nytt kall (samme lazy-men-cachet mønster som
  // resten av siden allerede bruker for f.eks. Håndbok-fanens data).
  async function apneVisKilde() {
    const nyVerdi = !visKilde;
    setVisKilde(nyVerdi);
    if (!nyVerdi || kildeHtml !== null || !id) return;
    setKildeLaster(true);
    setKildeFeil(null);
    try {
      const tekst = await api.hentRettskildeKilde(id);
      setKildeHtml(tekst); // null er en gyldig, forventet verdi ("ingen kilde lagret ennå") — se client.ts.
    } catch (e) {
      setKildeFeil(e instanceof ApiError ? e.message : 'Ukjent feil ved henting av kilde.');
    } finally {
      setKildeLaster(false);
    }
  }

  async function handleTag(
    nodeEid: string,
    nodeTekst: string,
    t: { start: number; end: number; kind: string; ref: string | null },
  ) {
    if (!id) return;
    setTaggFeil(null);
    try {
      const nyTagg = await api.opprettTagg(id, {
        nodeEid,
        startOffset: t.start,
        endOffset: t.end,
        quotePrefix: nodeTekst.slice(Math.max(0, t.start - 30), t.start),
        quoteExact: nodeTekst.slice(t.start, t.end),
        quoteSuffix: nodeTekst.slice(t.end, t.end + 30),
        kind: t.kind as TekstTaggDto['kind'],
      });
      setTagger((forrige) => [...forrige, nyTagg]);
    } catch (e) {
      setTaggFeil(e instanceof ApiError ? e.message : 'Ukjent feil ved opprettelse av tagg.');
    }
  }

  /**
   * [Ny, navnekandidat-alle-mekanismer-runden, 2026-09-21, issue #283 AC1-4] «Behandle som
   * organ/gruppe →» i tag-linjen — den manuelle inngangsdøren til navnekandidat-veiviseren.
   * `underblokker` sendes ikke til `TagTekst` her (punktene er ikke taggbare, se filkommentaren
   * øverst), så `blokkNokkel` er alltid `null` og noden er alltid `valgtNode`.
   */
  async function startBehandleSomOrgan(params: { start: number; end: number; text: string }) {
    if (!id || !valgtNode) return;
    setTaggFeil(null);
    try {
      const kandidat = await api.opprettManuellNavnekandidat({
        rettskildeId: id,
        nodeEid: valgtNode.eid,
        startOffset: params.start,
        endOffset: params.end,
        foreslattTekst: params.text,
      });
      navigate(`/navnekandidater/${kandidat.id}/behandle`);
    } catch (e) {
      setTaggFeil(e instanceof ApiError ? e.message : 'Kunne ikke opprette navnekandidaten.');
    }
  }

  async function leggTilReferanse(e: FormEvent) {
    e.preventDefault();
    if (!id || !valgtNode || !nyReferanseRettskildeId || !nyReferanseEid.trim()) return;
    setReferanseFeil(null);
    setLeggerTilReferanse(true);
    try {
      const ny = await api.opprettNodeReferanse(id, valgtNode.id, {
        tilRettskildeId: nyReferanseRettskildeId, tilEid: nyReferanseEid.trim(),
      });
      setReferanser((forrige) => [...forrige, ny]);
      setNyReferanseEid('');
    } catch (err) {
      setReferanseFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved kobling av referanse.');
    } finally {
      setLeggerTilReferanse(false);
    }
  }

  async function fjernReferanse(referanseId: string) {
    if (!id) return;
    setReferanseFeil(null);
    try {
      await api.fjernNodeReferanse(id, referanseId);
      setReferanser((forrige) => forrige.filter((r) => r.id !== referanseId));
    } catch (err) {
      setReferanseFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved fjerning av referanse.');
    }
  }

  async function handleSlett(taggId: string) {
    if (!id) return;
    setTaggFeil(null);
    try {
      await api.slettTagg(id, taggId);
      setTagger((forrige) => forrige.filter((t) => t.id !== taggId));
    } catch (e) {
      setTaggFeil(e instanceof ApiError ? e.message : 'Ukjent feil ved fjerning av tagg.');
    }
  }

  // [ENDRET, issue #368] Raden for ett strukturutsagn, felles for «Strukturutsagn hjemlet her» og «Oppgaver hjemlet her».
  const strukturutsagnRad = (r: StrukturkantDto) => {
    const kategori = STRUKTURKANT_KATEGORI_VISNING[r.kategori]?.tekst ?? r.kategori;
    const negativ = r.polaritet === 'negativ' ? ' (negativ)' : '';
    const forslag = r.status !== 'godkjent' ? ' [forslag]' : '';
    // Paragrafen alene, ikke `tilEidVisning`: vi ER på denne lovens side, så lovtittelen er
    // støy — og `eidVisningstekst` ville dessuten gitt leddnummeret som paragrafnummer.
    const eid = r.hjemmelEid ?? r.paragrafspenn[0]?.fraEid ?? null;
    const paragraf = eid
      ? ` — ${paragrafEtikett(detaljNoderPerRettskilde.get(id ?? ''), eid)?.tekst ?? eid.split('/nor/').pop() ?? eid}`
      : '';
    return {
      key: r.id,
      label: `${kategori}: ${r.visningstekst}${negativ}${forslag}${paragraf}`,
      onClick: () => navigate(eid ? rettskildeLenkeForId(id!, eid) : nodeHref(r.fra)),
    };
  };

  // Konsolidert kontekstpanel (docs/30 §4 punkt 2) — Hjemmel/Hjemmel for/Brukt i tjenester/Referert fra
  // håndbøker var tidligere fem separate <section>-er nedover siden; samles nå i ÉN "Relasjoner"-fane
  // via samme delte KontekstPanel-komponent Tjeneste-siden bruker (her i variant="full", siden denne
  // siden ikke har et permanent sidepanel — se KontekstPanel.tsx). Et klikk på en rad NAVIGERER direkte
  // (samme mål som de opprinnelige <Link>-radene pekte på), det finnes ingen "Detaljer"-forhåndsvisning
  // å bytte til her.
  const kontekstGrupper: KontekstPanelGruppe[] = [
    {
      // [Ny, nemnd/sekretariat-runden, 2026-09-09] Øverst med vilje: dette er svaret på «hvem
      // forvalter loven, og i hvilken egenskap» (docs/32 §3 S1/S2), mens gruppene under er
      // dokument-til-dokument- og tjeneste-koblinger. Paragrafen står i etiketten fordi hjemmelen er
      // en BESTEMMELSE, ikke bare «denne loven et sted».
      // [ENDRET, issue #311] «Strukturutsagn hjemlet her» — alle kategorier, med kategori og polaritet i
      // etiketten (en negativ kant er et utsagn om at noe IKKE gjelder, og skal ikke leses som det motsatte).
      heading: 'Strukturutsagn hjemlet her',
      // [ENDRET, issue #368] Oppgavene (F) står i egen gruppe under — de er ikke myndighet eller plikt (docs/09 §37).
      items: strukturkanter.filter((r) => r.kategori !== 'F').map(strukturutsagnRad),
    },
    {
      // [Ny, issue #368] Oppgave/funksjon (F) for seg: «hvilke oppgaver gir denne bestemmelsen, og til hvem?» (docs/32 S2/S4).
      heading: 'Oppgaver hjemlet her',
      items: strukturkanter.filter((r) => r.kategori === 'F').map(strukturutsagnRad),
    },
    {
      heading: 'Hjemmel',
      items: hjemler.map((h) => {
        const lov = finnRettskildeForEid(h.hjemmelEid, alleRettskilder);
        // [ENDRET, hjemmel-presisjon-runden, 2026-09-10, issue #217] Går via paragrafEtikett i stedet
        // for `slice(lastIndexOf('/'))`. Den gamle formen tok siste segment, og etter #217 er det
        // segmentet «ledd-4» for en presis hjemmel — «universitets- og høyskoleloven ledd-4» sier
        // ingenting om hvilken paragraf. paragrafEtikett klatrer opp til paragrafnoden og gir
        // «§ 13-1 fjerde ledd», som er nøyaktig det kilden sa.
        const etikett = paragrafEtikett(referanseNoderPerRettskilde.get(h.hjemmelRettskildeId), h.hjemmelEid);
        const bestemmelse = etikett?.tekst ?? h.hjemmelEid.slice(h.hjemmelEid.lastIndexOf('/') + 1);
        // En uløst presisering vises, den skjules ikke: kilden sa «fjerde ledd», vi fant ikke noden,
        // og da skal det stå — ikke se ut som om paragrafnivået var alt kilden oppgav (issue #217
        // kriterium 2). Se RettskildeHjemmelEntitet.UlostPresisering for de to legitime grunnene.
        const uklart = h.ulostPresisering ? ` (kilden presiserer ${h.ulostPresisering}, ikke funnet)` : '';
        const tekst = lov ? `${lov.tittel} ${bestemmelse}${uklart}` : `${h.hjemmelEid}${uklart}`;
        const lenke = rettskildeLenke(h.hjemmelEid, alleRettskilder);
        return { key: h.id, label: tekst, onClick: () => { if (lenke) navigate(lenke); } };
      }),
    },
    {
      heading: 'Hjemmel for',
      items: hjemletFor.map((h) => ({
        key: `${h.forskriftId}-${h.hjemmelEid}`,
        label: `${h.forskriftTittel} — ${h.hjemmelEid.slice(h.hjemmelEid.lastIndexOf('/') + 1)}`,
        onClick: () => navigate(`/rettskilder/${h.forskriftId}`),
      })),
    },
    {
      heading: 'Brukt i tjenester',
      items: referertAvTjenester.map((r) => ({
        key: `${r.tjenesteId}-${r.tilEid}`,
        label: `${r.tjenesteTittel} (${r.tilEid.slice(r.tilEid.lastIndexOf('/') + 1)})`,
        onClick: () => navigate(`/tjenester/${r.tjenesteId}`),
      })),
    },
    {
      heading: 'Referert fra håndbøker/andre dokumenter',
      items: referertAvDokumenter.map((r) => ({
        key: `${r.dokumentId}-${r.fraNodeEid}-${r.tilEid}`,
        label: `${r.dokumentTittel}${r.fraNodeOverskrift ? ` — ${r.fraNodeOverskrift}` : ''} → ${tilEidVisning(r.tilEid)}`,
        onClick: () => navigate(rettskildeLenkeForId(r.dokumentId, r.fraNodeEid)),
      })),
    },
    {
      // [Ny, issue #429] «Hvilke funn finnes i rettskilde X?» (#429 AK1). Bare en gruppe i kontekstpanelet; detaljene står på funnsiden.
      heading: `Funn til vurdering (${funn.length})`,
      items: funn.map((f) => ({ key: f.id, label: f.tittel, onClick: () => navigate(`/funn/${f.id}`) })),
    },
  ];

  if (feil) return <Alert data-color="danger">{feil}</Alert>;
  if (!detalj) return <Spinner aria-label="Laster …" data-size="sm" />;

  // [ENDRET, avslutningsnode-runden, 2026-10-09, issue #361] + 'avslutning': teksten etter en punktliste er
  // lovtekst på linje med leddets innledning og punktene, og skal kunne tagges på sin egen node.
  const kanTagges = valgtNode && valgtNode.tekst
    && (valgtNode.nodeType === 'ledd' || valgtNode.nodeType === 'punkt' || valgtNode.nodeType === 'avslutning');
  // Håndbok-/nettside-importerte "kapittel"-noder (HandbokImportTjeneste) kan ha EGEN løpetekst
  // direkte på kapittel-nivå (se HandbokNode.Tekst-kommentaren: "Kapittel 6/7/9/10 har HELE sin
  // tekst direkte på kapittel-nivå") — uten dette ville teksten vært usynlig i UI-et, ikke bare
  // ikke-taggbar, siden `kanTagges` bevisst er begrenset til ledd/punkt (den eneste tidligere
  // observerte bladnode-formen). Vises derfor som ren, ikke-taggbar tekst i stedet for feilaktig
  // "ingen egen løpetekst".
  const harIkkeTaggbarTekst = valgtNode && valgtNode.tekst && !kanTagges;
  const visHandbokFane = detalj.doctype === 'doc';

  // Punkt 6 (rettskildedetalj-fikser, 2026-09-02) — ikke bland Lovdata- og egendefinerte metadata uten
  // skille. Gjenbruker RettskildeEntitet.VirksomhetIds eget nasjonal/lokal-skille (se doc-kommentaren
  // der): NULL = delt/nasjonal (Lovdata-importert Lov/Forskrift), satt = virksomhetens egen lokale kilde.
  // `Eli` satt tas med som et ekstra, uavhengig signal på Lovdata-opprinnelse (samme «to tegn på samme
  // ting»-mønster instruksjonen selv nevner) — ingen ny distinksjon oppfunnet.
  const erLovdataImportert = detalj.eli != null || detalj.virksomhetId == null;
  const erVirksomhetsEgen = detalj.virksomhetId != null;

  return (
    <>
      <Metatekst as="nav" aria-label="Brødsmulesti" style={{ display: 'flex', gap: '0.4rem', color: 'var(--ds-color-neutral-text-subtle)', marginBottom: '0.6rem', flexWrap: 'wrap' }}>
        <Link asChild><RouterLink to="/rettskilder">Rettskilder</RouterLink></Link>
        <span>/</span>
        <span style={{ color: 'var(--ds-color-neutral-text-default)' }}>{detalj.tittel}</span>
      </Metatekst>

      <div style={{ display: 'flex', alignItems: 'flex-start', justifyContent: 'space-between', gap: '1rem', marginBottom: '0.5rem', flexWrap: 'wrap' }}>
        <div>
          <Heading level={1} data-size="lg" style={{ margin: 0 }}>{detalj.tittel}</Heading>
          <Paragraph style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap', margin: '0.5rem 0 0' }}>
            <Tag data-color="info" data-size="sm">{detalj.kildetype}</Tag>
            <Tag data-color={detalj.status === 'Gjeldende' ? 'success' : 'warning'} data-size="sm">{detalj.status}</Tag>
            <Tag data-color={detalj.virksomhetId ? 'success' : 'info'} data-size="sm">{visEier(detalj.virksomhetId)}</Tag>
            {detalj.erIrrelevant && <Tag data-color="warning" data-size="sm">Irrelevant for regel-ide</Tag>}
          </Paragraph>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem', flex: '0 0 auto' }}>
          <Button data-size="sm" variant="secondary" onClick={kjorSveip} disabled={sveiper}>
            {sveiper ? 'Sveiper …' : 'Sveip etter navnekandidater'}
          </Button>
          <Button data-size="sm" variant="secondary" onClick={() => setVisAknXml((v) => !v)}>
            {visAknXml ? 'Skjul' : 'Vis'} AKN-XML
          </Button>
          {detalj.harKilde && (
            <Button data-size="sm" variant="secondary" onClick={apneVisKilde}>
              {visKilde ? 'Skjul' : 'Vis'} kilde
            </Button>
          )}
        </div>
      </div>

      {sveipFeil && <Alert data-color="danger" style={{ marginBottom: '1rem' }}>{sveipFeil}</Alert>}
      {sveipResultat && (
        <Alert data-color="info" style={{ marginBottom: '1rem' }}>
          Fant {sveipResultat.funnet} treff, {sveipResultat.nye} nye kandidater lagt i køen.{' '}
          {sveipResultat.utenfor && <>{sveipResultat.utenfor}{' '}</>}
          {/* [ENDRET, issue #440] Aktørkøen, filtrert på rettskilden (før: den flate navnekandidatlista). */}
          <Link asChild><RouterLink to={`/aktorko?rettskildeId=${id}`}>Se aktørkøen for rettskilden ↗</RouterLink></Link>
        </Alert>
      )}
      {visAknXml && (
        // Formatert klientside (issue #130) — den lagrede akn_xml-strengen er selv ÉN ubrutt linje
        // (AknXmlSkriver bruker ren strengsammenslåing uten innrykk), se formaterXml.ts sin
        // klassekommentar for hvorfor dette gjøres her og ikke server-/lagringssiden.
        <Metatekst as="pre" style={{ overflow: 'auto', maxHeight: '400px', background: 'var(--ds-color-neutral-surface-tinted)', padding: '1rem', marginBottom: '1rem' }}>
          {detalj.aknXml ? forsokFormaterXml(detalj.aknXml) : '—'}
        </Metatekst>
      )}
      {visKilde && (
        <div style={{ marginBottom: '1rem' }}>
          {kildeLaster && <Spinner aria-label="Laster kilde …" data-size="sm" />}
          {kildeFeil && <Alert data-color="danger">{kildeFeil}</Alert>}
          {!kildeLaster && !kildeFeil && kildeHtml === null && (
            <Alert data-color="info">
              Ingen rå kilde lagret for denne rettskilden ennå — kun dokumenter (re)importert siden en
              nyere Lovdata-resynk har dette. Kjør en resynk fra Administrasjon-siden for å bakfylle den.
            </Alert>
          )}
          {kildeHtml !== null && (
            // [Ny, 2026-09-03] Formatert på samme måte som "Vis AKN-XML" over (forsokFormaterXml) —
            // Johann påpekte at rå kilde-HTML uten struktur er nøyaktig samme problem issue #130 allerede
            // løste for AKN-XML, bare ufikset her. Egen HTML-variant (forsokFormaterHtml), ikke
            // forsokFormaterXml selv — ekte Lovdata-HTML er ikke nødvendigvis velformet XML.
            <Metatekst as="pre" style={{ overflow: 'auto', maxHeight: '400px', background: 'var(--ds-color-neutral-surface-tinted)', padding: '1rem' }}>
              {forsokFormaterHtml(kildeHtml)}
            </Metatekst>
          )}
        </div>
      )}

      <Tabs value={fane} onChange={(v) => setFane(v as Fane)} style={{ marginBottom: '1rem' }}>
        <Tabs.List>
          <Tabs.Tab value="metadata">{FANE_LABELER.metadata}</Tabs.Tab>
          <Tabs.Tab value="innhold">{FANE_LABELER.innhold}</Tabs.Tab>
          <Tabs.Tab value="relasjoner">{FANE_LABELER.relasjoner}</Tabs.Tab>
          {visHandbokFane && <Tabs.Tab value="handbok">{FANE_LABELER.handbok}</Tabs.Tab>}
        </Tabs.List>
      </Tabs>

      {fane === 'metadata' && (
        <>
          <div
            style={{
              marginBottom: '1.5rem', padding: '0.75rem', borderRadius: 'var(--ds-border-radius-default)',
              border: '1px solid var(--ds-color-neutral-border-subtle)',
            }}
          >
            {detalj.erIrrelevant && (
              <Alert data-color="warning" style={{ marginBottom: '0.75rem' }}>
                Markert som irrelevant for regel-ide.{detalj.irrelevantKommentar ? ` ${detalj.irrelevantKommentar}` : ''}
              </Alert>
            )}
            <Switch
              label="Marker som irrelevant for regel-ide"
              checked={irrelevantMarkert}
              onChange={(e) => setIrrelevantMarkert(e.target.checked)}
            />
            {irrelevantMarkert && (
              <Field style={{ marginTop: '0.5rem', maxWidth: '40rem' }}>
                <Label>Kommentar (hvorfor er denne irrelevant?)</Label>
                <Textarea value={irrelevantKommentar} onChange={(e) => setIrrelevantKommentar(e.target.value)} rows={2} />
              </Field>
            )}
            <div style={{ marginTop: '0.5rem' }}>
              <Button data-size="sm" onClick={lagreIrrelevant} disabled={lagrerIrrelevant}>
                {lagrerIrrelevant ? 'Lagrer …' : 'Lagre'}
              </Button>
            </div>
            {irrelevantFeil && <Alert data-color="danger" style={{ marginTop: '0.5rem' }}>{irrelevantFeil}</Alert>}
          </div>

          {detalj.kildetype === 'Brukerveiledning' && (
            <div style={{ marginBottom: '1.5rem' }}>
              <Heading level={2} data-size="sm" style={{ marginBottom: '0.5rem' }}>
                Navigasjonsstier
              </Heading>
              {detalj.url && (
                <Metatekst style={{ fontFamily: 'monospace', marginBottom: '0.5rem' }}>
                  <Link href={detalj.url} target="_blank" rel="noopener noreferrer">{detalj.url}</Link>
                </Metatekst>
              )}
              {nettsideStier.length === 0 ? (
                <Metatekst style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>
                  Ingen kjent navigasjonssti for denne siden.
                </Metatekst>
              ) : (
                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                  {nettsideStier.map((s, i) => (
                    <span key={i} style={{ display: 'flex', gap: '0.35rem', alignItems: 'center' }}>
                      <Tag data-color={STITYPE_FARGE[s.stiType] ?? 'neutral'} data-size="sm">{s.stiType}</Tag>
                      <Metatekst as="span" style={{ fontFamily: 'monospace' }}>{s.sti}</Metatekst>
                    </span>
                  ))}
                </div>
              )}
            </div>
          )}

          <div>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'baseline' }}>
              <Heading level={2} data-size="sm" style={{ marginBottom: '0.5rem' }}>
                Metadata
              </Heading>
              {!redigererMetadata && (
                <Button data-size="sm" variant="tertiary" onClick={startRedigerMetadata}>Rediger</Button>
              )}
            </div>

            {!redigererMetadata ? (
              <>
                {/* Funn 1 (avklaringsrunde 2026-08-13) — splittet i to grupper: «Fra Lovdata» (skrive-
                    beskyttet, kun populert for importerte Lov/Forskrift) og «Lokalt forvaltet» (redigerbar
                    via «Rediger», populert for lokalt forfattede/kunngjorte kilder som håndbøker). Punkt 6
                    (rettskildedetalj-fikser, 2026-09-02) — hver gruppe vises nå KUN når den faktisk er
                    relevant for DENNE rettskilden (erLovdataImportert/erVirksomhetsEgen), ikke begge
                    alltid — ikke bland Lovdata- og egendefinerte metadata uten skille. */}
                {erLovdataImportert && (
                  <>
                    <Heading level={3} data-size="2xs" style={{ margin: '0 0 0.25rem', color: 'var(--ds-color-neutral-text-subtle)' }}>
                      Fra Lovdata
                    </Heading>
                    <Table style={{ marginBottom: '1rem' }}>
                      <Table.Body>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>ELI</Table.Cell>
                          <Table.Cell>{detalj.eli ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Kortnavn</Table.Cell>
                          <Table.Cell>{detalj.kortnavn ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Ikrafttredelse (rå)</Table.Cell>
                          <Table.Cell>{detalj.ikrafttredelseRaa ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Konsolidert dato</Table.Cell>
                          <Table.Cell>{detalj.konsolidertDato ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Konsolidert dato (rå)</Table.Cell>
                          <Table.Cell>{detalj.konsolidertDatoRaa ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Sist endret ved</Table.Cell>
                          <Table.Cell>{detalj.sistEndretVed ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Utgiver</Table.Cell>
                          <Table.Cell>{detalj.utgiver ?? '—'}</Table.Cell>
                        </Table.Row>
                        {/* [Ny, 2026-09-03, issue #127] De resterende 10 av 15 bekreftede Lovdata
                            header-metadatafelt — samme "Fra Lovdata"-tabell, samme "—" for fravær-mønster
                            som feltene rundt. */}
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Kunngjort</Table.Cell>
                          <Table.Cell>{detalj.kunngjort ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Rettsområde</Table.Cell>
                          <Table.Cell>{detalj.rettsomrade ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>EU/EØS-henvisning</Table.Cell>
                          <Table.Cell style={{ whiteSpace: 'pre-line' }}>{detalj.euEosHenvisning ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>DokumentID</Table.Cell>
                          <Table.Cell>{detalj.dokumentId ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>RefID</Table.Cell>
                          <Table.Cell>{detalj.refId ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Gjelder for</Table.Cell>
                          <Table.Cell>{detalj.gjelderFor ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Etat</Table.Cell>
                          <Table.Cell>{detalj.etat ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Publisert i</Table.Cell>
                          <Table.Cell>{detalj.publisertI ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Annet om dokumentet</Table.Cell>
                          <Table.Cell style={{ whiteSpace: 'pre-line' }}>{detalj.annetOmDokumentet ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Siste rettelse</Table.Cell>
                          <Table.Cell>{detalj.sisteRettelse ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Ansvarlig departement</Table.Cell>
                          <Table.Cell>
                            {/* [ENDRET, fler-verdi-departement, 2026-09-04] Flere departementer ved delt
                                ansvar vises kommaseparert, hvert med sin EGEN lenke-oppløsning (se
                                ansvarligDepartementLenker — én rad kan ha noen departementer som matcher
                                en ekte Virksomhet og andre som ikke gjør det). */}
                            {detalj.ansvarligDepartement && detalj.ansvarligDepartement.length > 0 ? (
                              detalj.ansvarligDepartement.map((d, i) => {
                                const virksomhetId = detalj.ansvarligDepartementLenker.find((l) => l.departement === d)?.virksomhetId;
                                return (
                                  <span key={d}>
                                    {virksomhetId ? (
                                      <Link asChild>
                                        <RouterLink to={`/virksomheter/${virksomhetId}`}>{d}</RouterLink>
                                      </Link>
                                    ) : (
                                      d
                                    )}
                                    {i < detalj.ansvarligDepartement!.length - 1 ? ', ' : ''}
                                  </span>
                                );
                              })
                            ) : (
                              '—'
                            )}
                          </Table.Cell>
                        </Table.Row>
                        {/* [Ny, fastsatt-av-runden, 2026-09-10, issue #215] Fastsetteren står VED SIDEN
                            AV Ansvarlig departement, ikke i stedet for: Kunnskapsdepartementet har
                            departementsansvaret for NTNUs ph.d.-forskrift, NTNUs styre har fastsatt
                            den, og begge er sanne samtidig.

                            Teksten vises også når den ikke kunne kobles — flertallet av de ukoblede er
                            organer som ikke lenger eksisterer («Sosialdepartementet»,
                            «Miljøverndepartementet»), og at en forskrift ble fastsatt av et nedlagt
                            departement er en sann opplysning. */}
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Fastsatt av</Table.Cell>
                          <Table.Cell>
                            {detalj.fastsattAv === null || detalj.fastsattAv === undefined ? (
                              '—'
                            ) : detalj.fastsattAv.virksomhetId ? (
                              <Link asChild>
                                <RouterLink to={`/virksomheter/${detalj.fastsattAv.virksomhetId}`}>
                                  {detalj.fastsattAv.tekst}
                                </RouterLink>
                              </Link>
                            ) : (
                              detalj.fastsattAv.tekst
                            )}
                          </Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Endrer</Table.Cell>
                          <Table.Cell>
                            {endringer.length === 0 ? (
                              '—'
                            ) : (
                              <ul style={{ margin: 0, padding: 0, listStyle: 'none', display: 'flex', flexDirection: 'column', gap: '0.25rem' }}>
                                {endringer.map((e) => {
                                  const mal = alleRettskilder.find((r) => r.id === e.endringRettskildeId);
                                  return (
                                    <li key={e.id}>
                                      {mal ? (
                                        <Link asChild>
                                          <RouterLink to={`/rettskilder/${mal.id}`}>{mal.tittel}</RouterLink>
                                        </Link>
                                      ) : (
                                        e.endringEid
                                      )}
                                    </li>
                                  );
                                })}
                              </ul>
                            )}
                          </Table.Cell>
                        </Table.Row>
                      </Table.Body>
                    </Table>
                  </>
                )}

                {erVirksomhetsEgen && (
                  <>
                    <Heading level={3} data-size="2xs" style={{ margin: '0 0 0.25rem', color: 'var(--ds-color-neutral-text-subtle)' }}>
                      Lokalt forvaltet
                    </Heading>
                    <Table>
                      <Table.Body>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Internt dok.nr</Table.Cell>
                          <Table.Cell>{detalj.interntDokNr ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Revisjonsnr</Table.Cell>
                          <Table.Cell>{detalj.revisjonsnr ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Vedtatt av</Table.Cell>
                          <Table.Cell>{detalj.vedtattAv ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Vedtaksdato</Table.Cell>
                          <Table.Cell>{detalj.vedtaksdato ?? '—'}</Table.Cell>
                        </Table.Row>
                        <Table.Row>
                          <Table.Cell style={{ paddingRight: '1rem', color: 'var(--ds-color-neutral-text-subtle)' }}>Gyldig til</Table.Cell>
                          <Table.Cell>{detalj.gyldigTil ?? '—'}</Table.Cell>
                        </Table.Row>
                      </Table.Body>
                    </Table>
                  </>
                )}
              </>
            ) : (
              <form onSubmit={lagreMetadata} style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem', maxWidth: '40rem' }}>
                <Metatekst style={{ color: 'var(--ds-color-neutral-text-subtle)', margin: 0 }}>
                  ELI ({detalj.eli ?? '—'}) er permanent skrivebeskyttet og kan ikke redigeres her.
                </Metatekst>
                <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
                  <Textfield data-size="sm" label="Kortnavn" value={metaKortnavn} onChange={(e) => setMetaKortnavn(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                  <Textfield data-size="sm" label="Utgiver" value={metaUtgiver} onChange={(e) => setMetaUtgiver(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                </div>
                <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
                  <Textfield data-size="sm" label="Internt dok.nr" value={metaInterntDokNr} onChange={(e) => setMetaInterntDokNr(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                  <Textfield data-size="sm" label="Revisjonsnr" value={metaRevisjonsnr} onChange={(e) => setMetaRevisjonsnr(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                </div>
                <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
                  <Textfield data-size="sm" label="Vedtatt av" value={metaVedtattAv} onChange={(e) => setMetaVedtattAv(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                  <Textfield data-size="sm" type="date" label="Vedtaksdato" value={metaVedtaksdato} onChange={(e) => setMetaVedtaksdato(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                </div>
                <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
                  <Textfield data-size="sm" type="date" label="Gyldig til" value={metaGyldigTil} onChange={(e) => setMetaGyldigTil(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                  <Textfield data-size="sm" type="date" label="Konsolidert dato" value={metaKonsolidertDato} onChange={(e) => setMetaKonsolidertDato(e.target.value)} style={{ flex: 1, minWidth: '12rem' }} />
                </div>
                {metadataFeil && <Alert data-color="danger">{metadataFeil}</Alert>}
                <div style={{ display: 'flex', gap: '0.5rem' }}>
                  <Button data-size="sm" type="submit" disabled={lagrerMetadata}>{lagrerMetadata ? 'Lagrer …' : 'Lagre'}</Button>
                  <Button data-size="sm" variant="tertiary" onClick={() => setRedigererMetadata(false)}>Avbryt</Button>
                </div>
              </form>
            )}
          </div>
        </>
      )}

      {fane === 'innhold' && (
        <>
          {taggFeil && <Alert data-color="danger">{taggFeil}</Alert>}

          <div style={{ display: 'flex', gap: '1.5rem', alignItems: 'flex-start', marginTop: '0.25rem' }}>
            <div style={{ width: '360px', flexShrink: 0 }}>
              <Textfield
                label="Søk i strukturen"
                value={filter}
                onChange={(e) => setFilter(e.target.value)}
                style={{ marginBottom: '0.75rem' }}
              />
              {detalj.kildetype === 'Rundskriv' && (
                <div style={{ marginBottom: '0.75rem' }}>
                  {!visOpprettKapittel ? (
                    <Button data-size="sm" variant="secondary" onClick={() => setVisOpprettKapittel(true)}>
                      Nytt kapittel
                    </Button>
                  ) : (
                    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
                      <Textfield label="Nummer" data-size="sm" value={nyKapittelNummer} onChange={(e) => setNyKapittelNummer(e.target.value)} />
                      <Textfield label="Overskrift" data-size="sm" value={nyKapittelOverskrift} onChange={(e) => setNyKapittelOverskrift(e.target.value)} />
                      <div style={{ display: 'flex', gap: '0.5rem' }}>
                        <Button data-size="sm" disabled={kapittelLagrer || !nyKapittelNummer.trim()} onClick={() => opprettKapittel(null)}>
                          {kapittelLagrer ? 'Oppretter …' : 'Opprett'}
                        </Button>
                        <Button data-size="sm" variant="tertiary" onClick={() => setVisOpprettKapittel(false)}>
                          Avbryt
                        </Button>
                      </div>
                      {kapittelFeil && <Alert data-color="danger">{kapittelFeil}</Alert>}
                    </div>
                  )}
                </div>
              )}
              {treVm.length > 0 ? (
                <div style={{ border: '1px solid var(--ds-color-neutral-border-subtle)', borderRadius: 'var(--ds-border-radius-lg)', maxHeight: '70vh', overflowY: 'auto' }}>
                  <RettskildeTre
                    key={`${id ?? ''}:${eidFraUrl ?? ''}`}
                    nodes={treVm}
                    selectedEId={selectedEid}
                    onSelect={(eid) => setSelectedEid(eid)}
                    filter={filter}
                    defaultExpanded={forfedrePath}
                  />
                </div>
              ) : (
                <Paragraph>Ingen noder.</Paragraph>
              )}
            </div>

            <div style={{ flex: 1, minWidth: 0 }}>
              {!valgtNode && <Paragraph>Velg en node i treet for å se innholdet.</Paragraph>}

              {valgtNode && (
                <>
                  <Heading level={3} data-size="xs" style={{ marginBottom: '0.25rem' }}>
                    {valgtNode.nummer ?? valgtNode.nodeType}
                    {valgtNode.overskrift && ` — ${valgtNode.overskrift}`}
                  </Heading>
                  <Metatekst style={{ color: 'var(--ds-color-neutral-text-subtle)', marginBottom: '1rem' }}>
                    {valgtNode.eid}
                  </Metatekst>

                  {detalj.kildetype === 'Rundskriv' ? (
                    valgtNode.handbokMetadata ? (
                      <KommentarRedigering
                        handbokId={id!}
                        mode="rediger"
                        node={valgtNode}
                        alleRettskilder={alleRettskilder}
                        noderPerRettskilde={referanseNoderPerRettskilde}
                        alleVilkar={alleVilkarForReferanse}
                        alleTjenester={alleTjenesterForReferanse}
                        onLagret={(oppdatert) => refetchNoder(oppdatert.eid)}
                      />
                    ) : !visOpprettKommentar ? (
                      <Button data-size="sm" variant="secondary" onClick={() => setVisOpprettKommentar(true)}>
                        Ny kommentarseksjon her
                      </Button>
                    ) : (
                      <KommentarRedigering
                        handbokId={id!}
                        mode="ny"
                        parentNodeId={valgtNode.id}
                        alleRettskilder={alleRettskilder}
                        alleVilkar={alleVilkarForReferanse}
                        alleTjenester={alleTjenesterForReferanse}
                        onLagret={(opprettet) => {
                          setVisOpprettKommentar(false);
                          refetchNoder(opprettet.eid);
                        }}
                        onAvbryt={() => setVisOpprettKommentar(false)}
                      />
                    )
                  ) : detalj.kildetype === 'Brukerveiledning' ? (
                    valgtNode.tekst ? (
                      <div style={{ maxWidth: '60rem' }}>
                        <RaaTekstMedLenker raaTekst={valgtNode.tekst} lenker={nettsideLenker} />
                      </div>
                    ) : (
                      <Paragraph style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>Ingen tekst hentet for denne siden.</Paragraph>
                    )
                  ) : kanTagges ? (
                    <>
                      <TagTekst
                        text={valgtNode.tekst!}
                        tags={taggerPerNode.get(valgtNode.eid) ?? []}
                        kinds={taggKinds}
                        activeKind={activeKind}
                        onActiveKindChange={setActiveKind}
                        onTag={(t) => handleTag(valgtNode.eid, valgtNode.tekst!, t)}
                        onRemoveTag={handleSlett}
                        registry={registry}
                        onLinkTag={handleKobleTag}
                        onOpprettFraTag={(taggId) => startOpprettVilkarFraTag(taggId)}
                        opprettFraTagKinds={['vilkar']}
                        onBehandleSomOrgan={(p) => startBehandleSomOrgan(p)}
                        behandleSomOrganKinds={['begrep']}
                        resolveRef={resolveRef}
                        references={inlineReferanser}
                      />
                      {opprettVilkarFraTaggId && (
                        <form
                          onSubmit={opprettVilkarFraTag}
                          style={{
                            display: 'flex', gap: '0.5rem', alignItems: 'flex-end', flexWrap: 'wrap',
                            marginTop: '0.75rem', padding: '0.75rem', borderRadius: 'var(--ds-border-radius-default)',
                            background: 'var(--ds-color-warning-surface-tinted)',
                            border: '1px solid var(--ds-color-warning-border-subtle)',
                          }}
                        >
                          <Metatekst style={{ width: '100%', margin: 0, color: 'var(--ds-color-neutral-text-subtle)' }}>
                            Opprett vilkår fra utdraget «{tagger.find((t) => t.id === opprettVilkarFraTaggId)?.quoteExact}» —
                            juridisk grunnlag fylles automatisk ut fra denne rettskilden og noden. Vilkåret plasseres IKKE
                            automatisk i noe vilkårstre — det gjøres som et eget steg senere.
                          </Metatekst>
                          <Textfield
                            data-size="sm"
                            label="Tittel på vilkåret"
                            value={nyVilkarTittel}
                            onChange={(e) => setNyVilkarTittel(e.target.value)}
                            style={{ minWidth: '16rem' }}
                            required
                          />
                          <Field>
                            <Label>Tjeneste</Label>
                            <Select data-size="sm" value={nyVilkarTjenesteId} onChange={(e) => setNyVilkarTjenesteId(e.target.value)}>
                              <Select.Option value="">Velg …</Select.Option>
                              {alleTjenesterForReferanse.map((t) => (
                                <Select.Option key={t.id} value={t.id}>{t.label}</Select.Option>
                              ))}
                            </Select>
                          </Field>
                          <Button data-size="sm" type="submit" disabled={oppretterVilkarFraTag || !nyVilkarTittel.trim() || !nyVilkarTjenesteId}>
                            {oppretterVilkarFraTag ? 'Oppretter …' : 'Opprett vilkår'}
                          </Button>
                          <Button data-size="sm" variant="tertiary" onClick={() => setOpprettVilkarFraTaggId(null)}>
                            Avbryt
                          </Button>
                        </form>
                      )}
                    </>
                  ) : harIkkeTaggbarTekst ? (
                    <Paragraph style={{ whiteSpace: 'pre-wrap' }}>{valgtNode.tekst}</Paragraph>
                  ) : (
                    <Paragraph style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>
                      Denne noden har ingen egen løpetekst — velg et ledd eller punkt under den for å tagge.
                    </Paragraph>
                  )}

                  {/* [Ny, punktliste-runden, 2026-09-09, issue #213] Punktlista hører til leddet og
                    * må vises SAMMEN med det: uten den står «Med personkjøretøy menes» alene, og
                    * definisjonen mangler. Se Punktliste for hvorfor punktene ikke er taggbare her. */}
                  {innholdUnderValgt.length > 0 && (
                    <>
                      <Underinnhold blokker={innholdUnderValgt} onVelgNode={setSelectedEid} />
                      {/* Listen kan stå MIDT i en setning: merverdiavgiftsforskriften § 1-3-2 andre
                        * ledd fortsetter etter punktene, og leddteksten over leses da som én
                        * sammenhengende — og gal — setning. Vi kan ikke rekonstruere flyten (vi vet
                        * ikke hvor i teksten listen sto), men vi kan si at noe står imellom framfor
                        * å la leseren tro at setningen er hel. */}
                      {/* [ENDRET, #361] Bare for data importert før avslutningsnodene: har noden en
                        * avslutning, er teksten etter lista allerede vist der den hører hjemme. */}
                      {!harAvslutningUnderValgt && harTekstEtterListen(valgtNode.tekst, antallPunkterUnderValgt) && (
                        <Paragraph
                          data-size="sm"
                          style={{ marginTop: '0.5rem', color: 'var(--ds-color-neutral-text-subtle)' }}
                        >
                          Merk: leddets tekst over fortsetter etter punktlista. Rekkefølgen mellom
                          tekst og punkter er ikke bevart i importen, så les leddet i kilden hvis
                          setningen henger dårlig sammen.
                        </Paragraph>
                      )}
                      <Paragraph
                        data-size="sm"
                        style={{ marginTop: '0.35rem', color: 'var(--ds-color-neutral-text-subtle)' }}
                      >
                        {PUNKTMERKE_FORKLARING}
                      </Paragraph>
                    </>
                  )}

                  {(referertAvTjenesterForNode.length > 0 || referertAvDokumenterForNode.length > 0) && (
                    <div style={{ marginTop: '1rem', padding: '0.75rem', borderRadius: 'var(--ds-border-radius-default)', background: 'var(--ds-color-info-surface-tinted)' }}>
                      <Heading level={4} data-size="2xs" style={{ marginBottom: '0.4rem' }}>
                        Referert fra (punkt 6/9 — koblingen til denne noden, sett fra den andre siden)
                      </Heading>
                      <Metatekst as="ul" style={{ margin: 0, padding: 0, listStyle: 'none', display: 'flex', flexDirection: 'column', gap: '0.3rem' }}>
                        {referertAvTjenesterForNode.map((r, i) => (
                          <li key={`t-${r.tjenesteId}-${i}`}>
                            <Link asChild><RouterLink to={`/tjenester/${r.tjenesteId}`}>{r.tjenesteTittel}</RouterLink></Link>
                            <span style={{ color: 'var(--ds-color-neutral-text-subtle)' }}> (tjeneste, {r.tilEid})</span>
                          </li>
                        ))}
                        {referertAvDokumenterForNode.map((r, i) => (
                          <li key={`d-${r.dokumentId}-${i}`}>
                            <Link asChild>
                              <RouterLink to={rettskildeLenkeForId(r.dokumentId, r.fraNodeEid)}>
                                {r.dokumentTittel}{r.fraNodeOverskrift ? ` — ${r.fraNodeOverskrift}` : ''}
                              </RouterLink>
                            </Link>
                            <span style={{ color: 'var(--ds-color-neutral-text-subtle)' }}> ({tilEidVisning(r.tilEid)})</span>
                          </li>
                        ))}
                      </Metatekst>
                    </div>
                  )}

                  <div style={{ marginTop: '1.5rem', paddingTop: '1rem', borderTop: '1px solid var(--ds-color-neutral-border-subtle)' }}>
                    <Heading level={3} data-size="xs" style={{ marginBottom: '0.5rem' }}>
                      Referanser
                    </Heading>
                    {referanseFeil && <Alert data-color="danger" style={{ marginBottom: '0.5rem' }}>{referanseFeil}</Alert>}
                    {(() => {
                      const nodeReferanser = referanser.filter((r) => r.fraNodeId === valgtNode.id);
                      // Punkt 9/10 — for Brukerveiledning vises de AUTOMATISK utledede §3.2-lenkene i
                      // SAMME liste som de generelle referansene, i stedet for en egen, duplikat
                      // strukturert lenke-tabell ved siden av (NettsideDetalj.tsx sin gamle "LENKER:"-
                      // blokk finnes ikke mer — dette ER den ene erstatningsvisningen for ALLE doctyper).
                      const nettsideLenkerForNode = detalj.kildetype === 'Brukerveiledning' ? nettsideLenker : [];
                      if (nodeReferanser.length === 0 && nettsideLenkerForNode.length === 0) {
                        return <Metatekst style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>Ingen referanser fra denne noden.</Metatekst>;
                      }
                      return (
                        <ul style={{ margin: '0 0 0.75rem', padding: 0, listStyle: 'none', display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
                          {nodeReferanser.map((r) => {
                            const visningstekst = referanseVisningstekst(r);
                            return (
                              <Metatekst as="li" key={r.id} style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                                <Link asChild>
                                  <RouterLink to={rettskildeLenkeForId(r.tilRettskildeId, r.tilEid)}>{visningstekst}</RouterLink>
                                </Link>
                                {visningstekst !== r.tilEid && (
                                  <Metatekst as="span" style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>({r.tilEid})</Metatekst>
                                )}
                                {r.opprinnelse === 'import' ? (
                                  <Tag data-color="neutral" data-size="sm">fra kilden</Tag>
                                ) : (
                                  <Button variant="tertiary" data-color="danger" data-size="sm" onClick={() => fjernReferanse(r.id)}>Fjern</Button>
                                )}
                              </Metatekst>
                            );
                          })}
                          {nettsideLenkerForNode.map((l) => (
                            <Metatekst as="li" key={l.id} style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                              <Tag data-color={l.type === 'lovdatalenke' ? 'warning' : 'neutral'} data-size="sm">{l.type}</Tag>
                              {l.tilRettskildeId ? (
                                <Link asChild>
                                  <RouterLink to={`/rettskilder/${l.tilRettskildeId}`}>{l.tilRettskildeTittel ?? l.tilRettskildeEli}</RouterLink>
                                </Link>
                              ) : (
                                <Link href={l.raaHref} target="_blank" rel="noopener noreferrer">{l.ankerTekst ?? l.raaHref}</Link>
                              )}
                              <Tag data-color="neutral" data-size="sm">fra kilden</Tag>
                            </Metatekst>
                          ))}
                        </ul>
                      );
                    })()}
                    <form onSubmit={leggTilReferanse} style={{ display: 'flex', gap: '0.5rem', alignItems: 'flex-end', flexWrap: 'wrap' }}>
                      <RettskildeVelger rettskilder={alleRettskilder} value={nyReferanseRettskildeId} onChange={setNyReferanseRettskildeId} />
                      <Textfield data-size="sm" label="eId" value={nyReferanseEid} onChange={(e) => setNyReferanseEid(e.target.value)}
                        style={{ minWidth: '20rem', fontFamily: 'monospace' }} />
                      <Button data-size="sm" type="submit" disabled={leggerTilReferanse || !nyReferanseRettskildeId || !nyReferanseEid.trim()}>
                        {leggerTilReferanse ? 'Kobler …' : 'Koble referanse'}
                      </Button>
                    </form>
                  </div>
                </>
              )}
            </div>
          </div>
        </>
      )}

      {fane === 'relasjoner' && (
        <>
          {/* [Ny, issue #472 PR 1] Øverst i Relasjoner, over «Hjemmel»-gruppen: status og bevis per hjemmel (docs/09 §56). Bare når
              rettskilden har hjemler. */}
          {hjemler.length > 0 && <Hjemmelsstatus data={hjemmelsstatus} />}
          <KontekstPanel variant="full" grupper={kontekstGrupper} />
        </>
      )}

      {fane === 'handbok' && visHandbokFane && (
        <div>
          <Heading level={2} data-size="sm" style={{ marginBottom: '0.5rem' }}>
            Denne håndboken omhandler
          </Heading>
          {rettskildeomfang.length === 0 ? (
            <Metatekst style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>
              Ingen rettskilder deklarert ennå.
            </Metatekst>
          ) : (
            <Table border style={{ marginBottom: '0.75rem' }}>
              <Table.Head>
                <Table.Row>
                  <Table.HeaderCell>Tittel</Table.HeaderCell>
                  <Table.HeaderCell>Kildetype</Table.HeaderCell>
                  <Table.HeaderCell></Table.HeaderCell>
                </Table.Row>
              </Table.Head>
              <Table.Body>
                {rettskildeomfang.map((o) => {
                  const rk = alleRettskilder.find((r) => r.id === o.tilRettskildeId);
                  return (
                    <Table.Row key={o.id}>
                      <Table.Cell>
                        <Link asChild>
                          <RouterLink to={`/rettskilder/${o.tilRettskildeId}`}>{rk?.tittel ?? o.tilRettskildeId}</RouterLink>
                        </Link>
                      </Table.Cell>
                      <Table.Cell>{rk?.kildetype ?? '—'}</Table.Cell>
                      <Table.Cell>
                        <Button variant="tertiary" data-color="danger" data-size="sm" onClick={() => fjernOmfang(o.id)}>Fjern</Button>
                      </Table.Cell>
                    </Table.Row>
                  );
                })}
              </Table.Body>
            </Table>
          )}
          <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'flex-end', flexWrap: 'wrap' }}>
            <RettskildeVelger
              rettskilder={alleRettskilder.filter((r) => r.id !== id && !rettskildeomfang.some((o) => o.tilRettskildeId === r.id))}
              value={nyOmfangRettskildeId}
              onChange={setNyOmfangRettskildeId}
              label="Legg til rettskilde"
            />
            <Button data-size="sm" onClick={leggTilOmfang} disabled={leggerTilOmfang || !nyOmfangRettskildeId}>
              {leggerTilOmfang ? 'Legger til …' : 'Legg til'}
            </Button>
          </div>
          {omfangFeil && <Alert data-color="danger" style={{ marginTop: '0.3rem' }}>{omfangFeil}</Alert>}
        </div>
      )}
    </>
  );
}

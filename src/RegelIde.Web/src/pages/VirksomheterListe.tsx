import { useMemo, useState } from 'react';
import { HovedetterfolgerUkjentTag, NedlagtTag } from '../virksomhet/NedlagtTag';
import { Link as RouterLink, useSearchParams } from 'react-router';
import { Alert, Button, Card, Checkbox, Dialog, Heading, Link, Paragraph, Spinner, Table, Tabs, Tag, Textfield } from '@digdir/designsystemet-react';
import { ApiError, api } from '../api/client';
import type { BrregEnhetDto, Navneformgrunn, VirksomhetDto } from '../api/types';
import { Pagineringskontroll } from '../tabell/Pagineringskontroll';
import { usePaginering } from '../tabell/usePaginering';
import { VirksomhetVelger } from '../virksomhet/VirksomhetVelger';
import { NavneformgrunnVelger } from '../virksomhet/Navneformgrunn';
import { useVirksomheter } from '../virksomhet/useVirksomheter';
import { Metatekst } from '../entitet/Metatekst';
import { AktoridentitetVerktoy } from '../virksomhet/AktoridentitetVerktoy';
import { LeddMerkeTag, SporBanner, useSpor } from '../spor/SporVisning';
import { aktorISporet, visAktorMerke } from '../spor/spor';

type Sorteringskolonne = 'navn' | 'organisasjonsnummer' | 'forvaltningsniva' | 'aktiv';
type LeggTilFane = 'brreg' | 'navn' | 'koble';

/** Samme "ikke gjett, vis tomt tydelig"-holdning som resten av appen (docs/20 §4/§7.2) — de fleste
 * radene har ingen Forvaltningsniva satt ennå, og det skal se annerledes ut enn en reell verdi. */
function forvaltningsnivaVisning(verdi: string | null): { farge: 'neutral' | 'info'; tekst: string } {
  return verdi ? { farge: 'info', tekst: verdi } : { farge: 'neutral', tekst: 'Ikke satt' };
}

export default function VirksomheterListe() {
  const { virksomheter, laster, oppdater } = useVirksomheter();
  // [Ny, KI-aktørsveipet, docs/09 §62] Linsen: i «Kvalitetssikret» vises ikke aktører som bare er maskinelt foreslått.
  const [spor, settSpor] = useSpor();
  // [Ny, docs/13-backlog.md §9] ?forslagNavn=… (fra Navnekandidater-siden sin "virksomhet"-kategori,
  // "Finn/opprett virksomhet"-lenken) forhåndsutfyller BEGGE opprett-panelene under — et helt nytt
  // egennavn kan jo enten allerede finnes i Brreg (søk finner det) eller trenge "bare navn"-flyten
  // (aktør uten egen Brreg-registrering), og vi vet ikke hvilket UTEN at brukeren faktisk ser etter.
  const [søkeparametre] = useSearchParams();
  const forhaandsutfyltNavn = søkeparametre.get('forslagNavn') ?? '';
  // [Ny, 2026-08-30, docs/13-backlog.md §9 — "koble til eksisterende virksomhet"] Følger med samme
  // lenke som `forslagNavn` (NavnekandidaterListe.tsx) — lar tredje panelet under tilby å godkjenne
  // DENNE konkrete kandidatraden i samme handling som å koble navneformen. Kun til stede når
  // landingen faktisk kom fra en navnekandidatrad; `null` ellers (f.eks. direkte navigering hit).
  const navnekandidatId = søkeparametre.get('navnekandidatId');
  const [filterTekst, setFilterTekst] = useState('');
  const [sortKolonne, setSortKolonne] = useState<Sorteringskolonne>('navn');
  const [sortStigende, setSortStigende] = useState(true);

  // [ENDRET, issue #268, 2026-09-11] De tre opprett-veiene var tidligere tre permanente kort ØVER
  // katalogen — saksbehandleren måtte scrolle forbi alle tre bare for å FINNE en virksomhet, hver
  // gang. Nå bak "+ Legg til virksomhet", som faner i én dialog (docs/30 §3.1 pkt. 3: faner når
  // >~4 seksjoner konkurrerer om plassen — her var det 3 skjema + filter + tabell). Ingen av de tre
  // veiene er fjernet, kun ikke lenger alltid synlige. Se docs/design-canvas/VirksomheterListe.dc.html.
  const [leggTilApen, setLeggTilApen] = useState(!!forhaandsutfyltNavn);
  const [leggTilFane, setLeggTilFane] = useState<LeggTilFane>('brreg');

  function bytteSortering(kolonne: Sorteringskolonne) {
    if (sortKolonne === kolonne) setSortStigende((s) => !s);
    else {
      setSortKolonne(kolonne);
      setSortStigende(true);
    }
  }

  const viste = useMemo(() => {
    const tekst = filterTekst.trim().toLowerCase();
    // [Ny, issue #397] En duplikat som er erstattet av en annen aktør, vises ikke i lista (den finnes fortsatt, se aktørsiden).
    const utenDuplikater = virksomheter.filter((v) => !v.erstattetAvId && aktorISporet(v.merke, spor));
    const filtrert = tekst
      ? utenDuplikater.filter(
          (v) =>
            // [ENDRET, registernavn-runden, 2026-09-08] Søker i BEGGE navneformene, ikke bare den
            // viste: kolonnen viser «Kåfjord kommune», men noen kan lime inn registerstrengen fra
            // Brreg og forvente treff. Å søke i bare én av dem ville gjort den andre usynlig.
            v.visningsnavn.toLowerCase().includes(tekst) ||
            v.navn.toLowerCase().includes(tekst) ||
            (v.organisasjonsnummer?.includes(tekst) ?? false) ||
            (v.forvaltningsniva?.toLowerCase().includes(tekst) ?? false),
        )
      : utenDuplikater;

    const sortnokkel = (v: (typeof virksomheter)[number]) =>
      sortKolonne === 'navn'
        ? v.visningsnavn // sorter på det som VISES, ellers hopper radene i forhold til kolonnen

        : sortKolonne === 'organisasjonsnummer'
          ? (v.organisasjonsnummer ?? '')
          : sortKolonne === 'forvaltningsniva'
            ? (v.forvaltningsniva ?? '')
            : String(v.aktiv);

    return [...filtrert].sort((a, b) => {
      const cmp = sortnokkel(a).localeCompare(sortnokkel(b), 'nb');
      return sortStigende ? cmp : -cmp;
    });
  }, [virksomheter, filterTekst, sortKolonne, sortStigende, spor]);
  const bareIKiSporet = virksomheter.filter((v) => !v.erstattetAvId && aktorISporet(v.merke, 'ki') && !aktorISporet(v.merke, 'kvalitetssikret')).length;

  const paginering = usePaginering(viste);

  function sorteringsindikator(kolonne: Sorteringskolonne) {
    if (sortKolonne !== kolonne) return '';
    return sortStigende ? ' ▲' : ' ▼';
  }

  return (
    <>
      <Card style={{ padding: 0, overflow: 'hidden', marginBottom: '0.75rem' }}>
        <div
          style={{
            padding: '0.9rem 1rem', borderBottom: '1px solid var(--ds-color-neutral-border-subtle)',
            display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap',
          }}
        >
          <div>
            <Heading level={1} data-size="lg" style={{ margin: 0 }}>Virksomheter</Heading>
            <Metatekst style={{ marginTop: '0.15rem' }}>
              Katalog over virksomheter identifisert ved organisasjonsnummer (docs/20) — både aktive
              tenanter i Regel-IDE og virksomheter som bare forekommer i rettskildetekst.
            </Metatekst>
          </div>
          <Button data-size="sm" onClick={() => setLeggTilApen(true)}>+ Legg til virksomhet</Button>
        </div>

        <div style={{ padding: '0.5rem 1rem 0' }}>
          <SporBanner spor={spor} onChange={settSpor} />
          <Metatekst style={{ margin: '0 0 0.5rem' }}>
            {spor === 'ki'
              ? `${bareIKiSporet} aktører er bare maskinelt foreslått (KI-aktørsveipet) og vises ikke i «Kvalitetssikret».`
              : `${bareIKiSporet} aktører som bare er maskinelt foreslått, er skjult. Se KI-sporet.`}
          </Metatekst>
        </div>

        {/* [Ny, issue #385] Forslag til gjeldende navneform og kilde/tagger fra lovteksten. Lukket som standard. */}
        <div style={{ padding: '0.5rem 1rem', borderBottom: '1px solid var(--ds-color-neutral-border-subtle)' }}>
          <AktoridentitetVerktoy onEndret={oppdater} />
        </div>

        <div style={{ padding: '0.75rem 1rem', borderBottom: '1px solid var(--ds-color-neutral-border-subtle)' }}>
          <Textfield
            label="Filtrer"
            placeholder="Navn, organisasjonsnummer eller forvaltningsnivå"
            value={filterTekst}
            onChange={(e) => setFilterTekst(e.target.value)}
            style={{ maxWidth: '20rem' }}
          />
        </div>

        {laster && <div style={{ padding: '1rem' }}><Spinner aria-label="Laster …" data-size="sm" /></div>}
        {!laster && viste.length === 0 && <Paragraph style={{ padding: '1rem', margin: 0 }}>Ingen virksomheter funnet.</Paragraph>}

        {!laster && viste.length > 0 && (
          <Table data-density="compact">
            <Table.Head>
              <Table.Row>
                <Table.HeaderCell>
                  <button type="button" className="tabell-sorter-knapp" onClick={() => bytteSortering('navn')}>
                    Navn{sorteringsindikator('navn')}
                  </button>
                </Table.HeaderCell>
                <Table.HeaderCell>
                  <button type="button" className="tabell-sorter-knapp" onClick={() => bytteSortering('organisasjonsnummer')}>
                    Organisasjonsnummer{sorteringsindikator('organisasjonsnummer')}
                  </button>
                </Table.HeaderCell>
                <Table.HeaderCell>
                  <button type="button" className="tabell-sorter-knapp" onClick={() => bytteSortering('forvaltningsniva')}>
                    Forvaltningsnivå{sorteringsindikator('forvaltningsniva')}
                  </button>
                </Table.HeaderCell>
                <Table.HeaderCell>
                  <button type="button" className="tabell-sorter-knapp" onClick={() => bytteSortering('aktiv')}>
                    Aktiv{sorteringsindikator('aktiv')}
                  </button>
                </Table.HeaderCell>
              </Table.Row>
            </Table.Head>
            <Table.Body>
              {paginering.visteRader.map((v) => {
                const forvaltningsniva = forvaltningsnivaVisning(v.forvaltningsniva);
                return (
                  <Table.Row key={v.id}>
                    <Table.Cell>
                      <Link asChild>
                        <RouterLink to={`/virksomheter/${v.id}`}>{v.visningsnavn}</RouterLink>
                      </Link>
                      {/* [Ny, issue #385] Navnet er registernavnet til en gjeldende navneform er godkjent — det skal sies. */}
                      {v.navneformMangler && (
                        <Tag data-size="sm" data-color="neutral" variant="outline" style={{ marginLeft: '0.4rem' }}>Navneform mangler</Tag>
                      )}
                      {/* [Ny, KI-aktørsveipet] En aktør som bare er maskinelt foreslått, har merket med regelen og presisjonen (docs/09 §62). */}
                      {visAktorMerke(v.merke) && <span style={{ marginLeft: '0.4rem' }}><LeddMerkeTag merke={v.merke} /></span>}
                      {v.livsstatus === 'nedlagt' && (
                        <span style={{ marginLeft: '0.4rem' }}>
                          <NedlagtTag livsstatus={v.livsstatus} aktiv={v.aktiv} gyldigFra={v.gyldigFra} gyldigTil={v.gyldigTil} />
                          <HovedetterfolgerUkjentTag ukjent={v.hovedetterfolgerUkjent} />
                        </span>
                      )}
                    </Table.Cell>
                    <Table.Cell style={{ fontFamily: 'monospace' }}>{v.organisasjonsnummer ?? '—'}</Table.Cell>
                    <Table.Cell>
                      <Tag data-color={forvaltningsniva.farge} data-size="sm">{forvaltningsniva.tekst}</Tag>
                    </Table.Cell>
                    <Table.Cell>
                      <Tag data-color={v.aktiv ? 'success' : 'neutral'} data-size="sm">{v.aktiv ? 'Aktiv' : 'Sovende'}</Tag>
                    </Table.Cell>
                  </Table.Row>
                );
              })}
            </Table.Body>
          </Table>
        )}
      </Card>
      {!laster && viste.length > 0 && <Pagineringskontroll {...paginering} />}

      <Dialog open={leggTilApen} onClose={() => setLeggTilApen(false)} closeButton="Lukk" style={{ maxWidth: '40rem' }}>
        <Dialog.Block>
          <Heading level={2} data-size="sm" style={{ marginBottom: '0.75rem' }}>Legg til virksomhet</Heading>
          <Tabs value={leggTilFane} onChange={(v) => setLeggTilFane(v as LeggTilFane)} style={{ marginBottom: '1rem' }}>
            <Tabs.List>
              <Tabs.Tab value="brreg">Søk i Brreg</Tabs.Tab>
              <Tabs.Tab value="navn">Kun navn</Tabs.Tab>
              <Tabs.Tab value="koble">Koble til eksisterende</Tabs.Tab>
            </Tabs.List>
          </Tabs>
          {leggTilFane === 'brreg' && (
            <BrregSokPanel
              eksisterendeOrgnr={new Set(virksomheter.map((v) => v.organisasjonsnummer).filter((n): n is string => !!n))}
              onOpprettet={oppdater}
              forhaandsutfyltSok={forhaandsutfyltNavn}
            />
          )}
          {leggTilFane === 'navn' && (
            <NavnKunPanel virksomheter={virksomheter} onOpprettet={oppdater} forhaandsutfyltNavn={forhaandsutfyltNavn} />
          )}
          {leggTilFane === 'koble' && (
            <KoblEksisterendeVirksomhetPanel
              virksomheter={virksomheter}
              forhaandsutfyltNavn={forhaandsutfyltNavn}
              navnekandidatId={navnekandidatId}
            />
          )}
        </Dialog.Block>
      </Dialog>
    </>
  );
}

/**
 * [Ny, 2026-08-29, docs/13-backlog.md §9] Søk-og-opprett mot Brreg — for å tette reelle hull i
 * katalogen (Johann fant flere navngitte myndigheter/institusjoner i lovtekst som mangler helt,
 * f.eks. Bufetat/Statped/NPE) uten å måtte taste inn orgnr/navn manuelt. Portert fra
 * `github.com/FinnurO/kontaktlisteregisteret`s `BrregService`-mønster, se `BrregKlient.cs`.
 */
function BrregSokPanel({
  eksisterendeOrgnr, onOpprettet, forhaandsutfyltSok,
}: { eksisterendeOrgnr: Set<string>; onOpprettet: () => void; forhaandsutfyltSok?: string }) {
  const [sokTekst, setSokTekst] = useState(forhaandsutfyltSok ?? '');
  const [soker, setSoker] = useState(false);
  const [treff, setTreff] = useState<BrregEnhetDto[] | null>(null);
  const [feil, setFeil] = useState<string | null>(null);
  const [oppretterOrgnr, setOppretterOrgnr] = useState<string | null>(null);
  const [nettoppOpprettet, setNettoppOpprettet] = useState<Set<string>>(new Set());

  async function sok(e: React.FormEvent) {
    e.preventDefault();
    if (!sokTekst.trim()) return;
    setSoker(true);
    setFeil(null);
    try {
      setTreff(await api.sokBrreg(sokTekst.trim()));
    } catch (err) {
      setFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved søk mot Brreg.');
      setTreff(null);
    } finally {
      setSoker(false);
    }
  }

  async function opprett(orgnr: string) {
    setOppretterOrgnr(orgnr);
    setFeil(null);
    try {
      await api.opprettVirksomhetFraBrreg(orgnr);
      setNettoppOpprettet((s) => new Set(s).add(orgnr));
      onOpprettet();
    } catch (err) {
      setFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved opprettelse.');
    } finally {
      setOppretterOrgnr(null);
    }
  }

  return (
    <>
      <Metatekst style={{ marginBottom: '0.75rem' }}>
        For virksomheter som mangler i katalogen over — søk på navn eller organisasjonsnummer i
        Brønnøysundregisterets Enhetsregister, og opprett den direkte herfra.
      </Metatekst>
      <form onSubmit={sok} style={{ display: 'flex', gap: '0.5rem', alignItems: 'flex-end', marginBottom: '0.75rem' }}>
        <Textfield
          label="Navn eller organisasjonsnummer"
          placeholder="f.eks. Statped, eller 974761084"
          value={sokTekst}
          onChange={(e) => setSokTekst(e.target.value)}
          style={{ maxWidth: '20rem' }}
        />
        <Button data-size="sm" type="submit" disabled={soker || !sokTekst.trim()}>
          {soker ? 'Søker …' : 'Søk i Brreg'}
        </Button>
      </form>

      {feil && <Alert data-color="danger" style={{ marginBottom: '0.75rem' }}>{feil}</Alert>}

      {treff && treff.length === 0 && <Metatekst>Ingen treff i Brreg.</Metatekst>}

      {treff && treff.length > 0 && (
        <ul style={{ listStyle: 'none', padding: 0, margin: 0 }}>
          {treff.map((t) => {
            const alleredeICatalogen = eksisterendeOrgnr.has(t.organisasjonsnummer) || nettoppOpprettet.has(t.organisasjonsnummer);
            return (
              <li
                key={t.organisasjonsnummer}
                style={{ display: 'flex', gap: '0.75rem', alignItems: 'center', padding: '0.4rem 0', borderTop: '1px solid var(--ds-color-neutral-border-subtle)' }}
              >
                <span style={{ flex: 1 }}>
                  {t.navn}{' '}
                  <Metatekst as="span" style={{ fontFamily: 'monospace', color: 'var(--ds-color-neutral-text-subtle)' }}>
                    ({t.organisasjonsnummer})
                  </Metatekst>
                  {t.organisasjonsformBeskrivelse && (
                    <Metatekst as="span" style={{ color: 'var(--ds-color-neutral-text-subtle)' }}> — {t.organisasjonsformBeskrivelse}</Metatekst>
                  )}
                  {t.poststed && <Metatekst as="span" style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>, {t.poststed}</Metatekst>}
                  {!t.erAktiv && <Tag data-color="warning" data-size="sm" style={{ marginLeft: '0.4rem' }}>Slettet i Brreg</Tag>}
                </span>
                {alleredeICatalogen ? (
                  <Tag data-color="success" data-size="sm">Allerede i katalogen</Tag>
                ) : (
                  <Button data-size="sm" onClick={() => opprett(t.organisasjonsnummer)} disabled={oppretterOrgnr === t.organisasjonsnummer}>
                    {oppretterOrgnr === t.organisasjonsnummer ? 'Oppretter …' : 'Opprett virksomhet'}
                  </Button>
                )}
              </li>
            );
          })}
        </ul>
      )}
    </>
  );
}

/**
 * [Ny, 2026-08-30, brukertilbakemelding] Opprett en virksomhet med KUN navn — for aktører uten egen
 * Brreg-registrering, f.eks. Kystvakten (del av Forsvaret). «Del av virksomhet» er valgfri og setter
 * OverordnetEnhetId — samme felt Brreg-berikelse ellers fyller automatisk (docs/20 §2.1), her manuelt
 * siden Brreg ikke har denne relasjonen for aktører uten egen registrering.
 */
function NavnKunPanel({
  virksomheter, onOpprettet, forhaandsutfyltNavn,
}: { virksomheter: VirksomhetDto[]; onOpprettet: () => void; forhaandsutfyltNavn?: string }) {
  const [navn, setNavn] = useState(forhaandsutfyltNavn ?? '');
  const [overordnetEnhetId, setOverordnetEnhetId] = useState('');
  const [oppretter, setOppretter] = useState(false);
  const [feil, setFeil] = useState<string | null>(null);
  const [sistOpprettetNavn, setSistOpprettetNavn] = useState<string | null>(null);
  const [sistOpprettetId, setSistOpprettetId] = useState<string | null>(null);
  // [Ny, issue #194] SNL-lenken for navneformen som (eventuelt) ble auto-opprettet ved dette kallet —
  // `undefined` = ikke sjekket ennå, `null` = sjekket, ingen bekreftet SNL-treff.
  const [sistOpprettetSnlUrl, setSistOpprettetSnlUrl] = useState<string | null | undefined>(undefined);

  async function opprett(e: React.FormEvent) {
    e.preventDefault();
    if (!navn.trim()) return;
    setOppretter(true);
    setFeil(null);
    try {
      const opprettet = await api.opprettVirksomhet({ navn: navn.trim(), overordnetEnhetId: overordnetEnhetId || null });
      setSistOpprettetNavn(navn.trim());
      setSistOpprettetId(opprettet.id);
      setSistOpprettetSnlUrl(undefined);
      setNavn('');
      setOverordnetEnhetId('');
      onOpprettet();
      // Backend gjorde nettopp et synkront SNL-oppslag (#194, samme mekanisme som fra-brreg) — hent
      // navneformene på nytt for å vise en eventuell bekreftet SNL-lenke med én gang, til
      // verifisering, i stedet for å tvinge saksbehandler til å navigere til detaljsiden for å se den.
      try {
        const begrep = await api.hentVirksomhetsbegrep(opprettet.id);
        setSistOpprettetSnlUrl(begrep.find((b) => b.skosUrl)?.skosUrl ?? null);
      } catch {
        setSistOpprettetSnlUrl(null);
      }
    } catch (err) {
      setFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved opprettelse.');
    } finally {
      setOppretter(false);
    }
  }

  return (
    <>
      <Metatekst style={{ marginBottom: '0.75rem' }}>
        For aktører uten egen Brreg-registrering, f.eks. Kystvakten (del av Forsvaret) — «del av
        virksomhet» er valgfri. Navnet slås automatisk opp mot Store norske leksikon; en bekreftet
        artikkel gir en ferdig navneform du kan verifisere under.
      </Metatekst>
      <form onSubmit={opprett}>
        <Textfield
          label="Navn"
          value={navn}
          onChange={(e) => setNavn(e.target.value)}
          style={{ marginBottom: '0.5rem' }}
        />
        <VirksomhetVelger
          virksomheter={virksomheter}
          value={overordnetEnhetId}
          onChange={setOverordnetEnhetId}
          label="Del av virksomhet (valgfri)"
          tomValgTekst="Ingen — selvstendig virksomhet"
          style={{ marginBottom: '0.75rem' }}
        />
        {feil && <Alert data-color="danger" style={{ marginBottom: '0.5rem' }}>{feil}</Alert>}
        {sistOpprettetNavn && !feil && (
          <Alert data-color="success" style={{ marginBottom: '0.5rem' }}>
            <span style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
              «{sistOpprettetNavn}» opprettet.
              {sistOpprettetId && (
                <Link asChild data-size="sm">
                  <RouterLink to={`/virksomheter/${sistOpprettetId}`}>Åpne virksomheten</RouterLink>
                </Link>
              )}
              {sistOpprettetSnlUrl && (
                <Link href={sistOpprettetSnlUrl} target="_blank" rel="noopener noreferrer" data-size="sm">
                  <Tag data-color="success" data-size="sm">SNL-bekreftet navneform opprettet ↗</Tag>
                </Link>
              )}
              {sistOpprettetSnlUrl === null && (
                <Tag data-color="neutral" data-size="sm">Ingen SNL-treff — ingen navneform auto-opprettet</Tag>
              )}
            </span>
          </Alert>
        )}
        <Button data-size="sm" type="submit" disabled={oppretter || !navn.trim()}>
          {oppretter ? 'Oppretter …' : 'Opprett virksomhet'}
        </Button>
      </form>
    </>
  );
}

/**
 * [Ny, 2026-08-30, oppgavebeskrivelse "koble til eksisterende virksomhet"] Tredje vei inn i denne
 * landingen, VED SIDEN AV de to opprett-panelene over (ikke i stedet for — noen ganger ER det
 * faktisk en helt ny virksomhet). Dekker Johanns konkrete eksempel: "Kredittilsynet er nå
 * Finanstilsynet" — en navnekandidat av kategori `"virksomhet"` som IKKE er en ny aktør, men bare
 * et gammelt navn på en virksomhet som allerede finnes i katalogen. Før dette panelet fantes det
 * ingen vei hit fra godkjenningsflyten: brukeren måtte selv huske ekvivalensen, søke opp
 * Finanstilsynet i den generelle listen, åpne detaljsiden, og bruke "Legg til navneform"-skjemaet
 * der — helt frikoblet fra navnekandidat-raden som utløste det hele.
 *
 * Gjenbruker BEVISST eksisterende backend-kapasitet, ingen ny entitet/endepunkt:
 * - `VirksomhetVelger` (samme Combobox-mønster som "Del av virksomhet" i NavnKunPanel over — samme
 *   ~451-rader-"unngå render-alle-som-option"-begrunnelse gjelder identisk her, se den filens
 *   kommentar).
 * - `POST /api/virksomhetsbegrep` (samme endepunkt som "Legg til navneform"-skjemaet på
 *   VirksomhetDetalj.tsx bruker, `api.opprettVirksomhetsbegrep`) — INGEN egen "koble"-entitet, en
 *   navneform PEKENDE PÅ den valgte virksomheten er hele koblingen.
 *
 * Koblingen er ALDRI automatisk/gjettet — knappen er disabled til et menneske eksplisitt har valgt
 * én virksomhet i velgeren.
 *
 * Godkjenning av selve navnekandidat-raden (kun når landingen kom fra en kandidatrad, se
 * `navnekandidatId`) er en SEPARAT avkrysning, forhåndshuket men synlig og av-hukbar — bevisst ikke
 * stille/automatisk (oppgavebeskrivelsens eksplisitte krav): brukeren skal se at "koble navneform"
 * og "godkjenn kandidaten" er to ulike konsekvenser av samme trykk, ikke én skjult bivirkning.
 */
function KoblEksisterendeVirksomhetPanel({
  virksomheter, forhaandsutfyltNavn, navnekandidatId,
}: { virksomheter: VirksomhetDto[]; forhaandsutfyltNavn?: string; navnekandidatId?: string | null }) {
  const [navn, setNavn] = useState(forhaandsutfyltNavn ?? '');
  const [valgtVirksomhetId, setValgtVirksomhetId] = useState('');
  // [Ny, navneformgrunn-runden, 2026-09-07] Default er BEVISST null (uspesifisert), ikke 'gjeldende':
  // det vanligste tilfellet for nettopp DETTE panelet er «Kredittilsynet er nå Finanstilsynet», altså
  // et UTGÅTT navn — å forhåndsvelge 'gjeldende' ville gjettet feil, og gjettet i det hele tatt.
  const [navneformgrunn, setNavneformgrunn] = useState<Navneformgrunn | null>(null);
  const [godkjennKandidatOgsa, setGodkjennKandidatOgsa] = useState(true);
  const [kobler, setKobler] = useState(false);
  const [feil, setFeil] = useState<string | null>(null);
  const [kandidatFeil, setKandidatFeil] = useState<string | null>(null);
  const [suksess, setSuksess] = useState<{ navn: string; virksomhetId: string; virksomhetNavn: string; kandidatGodkjent: boolean } | null>(null);

  async function koble(e: React.FormEvent) {
    e.preventDefault();
    if (!navn.trim() || !valgtVirksomhetId) return;
    const virksomhet = virksomheter.find((v) => v.id === valgtVirksomhetId);
    if (!virksomhet) return; // Skal ikke kunne skje — velgeren viser kun rader fra `virksomheter`.

    setKobler(true);
    setFeil(null);
    setKandidatFeil(null);
    setSuksess(null);
    try {
      await api.opprettVirksomhetsbegrep({
        virksomhetId: valgtVirksomhetId, term: navn.trim(), skosUrl: null, navneformgrunn,
      });

      // Kandidatgodkjenningen er en SEPARAT handling mot et separat endepunkt — feiler den, skal
      // ikke navneform-koblingen (som allerede lyktes) fremstå som mislykket. Vises i stedet som en
      // egen feilmelding ved siden av suksessmeldingen for selve koblingen.
      let kandidatGodkjent = false;
      if (navnekandidatId && godkjennKandidatOgsa) {
        try {
          await api.godkjennNavnekandidat(navnekandidatId);
          kandidatGodkjent = true;
        } catch (err) {
          setKandidatFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved godkjenning av navnekandidaten.');
        }
      }

      setSuksess({ navn: navn.trim(), virksomhetId: valgtVirksomhetId, virksomhetNavn: virksomhet.visningsnavn, kandidatGodkjent });
      setValgtVirksomhetId('');
      setNavneformgrunn(null);
    } catch (err) {
      setFeil(err instanceof ApiError ? err.message : 'Ukjent feil ved kobling av navneform.');
    } finally {
      setKobler(false);
    }
  }

  return (
    <>
      <Metatekst style={{ marginBottom: '0.75rem' }}>
        For når det ikke er en ny virksomhet, men en ny navneform på én som allerede er i katalogen —
        f.eks. «Kredittilsynet» som en eldre betegnelse på Finanstilsynet. Velg virksomheten under;
        navnet legges til som navneform på DEN, ingen ny virksomhet opprettes.
      </Metatekst>
      <form onSubmit={koble}>
        <Textfield
          label="Navneform"
          value={navn}
          onChange={(e) => setNavn(e.target.value)}
          style={{ marginBottom: '0.5rem' }}
        />
        <VirksomhetVelger
          virksomheter={virksomheter}
          value={valgtVirksomhetId}
          onChange={setValgtVirksomhetId}
          label="Er egentlig virksomheten"
          tomValgTekst="Velg virksomhet …"
          style={{ marginBottom: '0.75rem' }}
        />
        <NavneformgrunnVelger
          value={navneformgrunn}
          onChange={setNavneformgrunn}
          style={{ marginBottom: '0.75rem' }}
        />
        {navnekandidatId && (
          <Checkbox
            label="Godkjenn også navnekandidaten (markeres som «Godkjent» i stedet for «Venter»)"
            checked={godkjennKandidatOgsa}
            onChange={(e) => setGodkjennKandidatOgsa(e.target.checked)}
            style={{ marginBottom: '0.75rem' }}
          />
        )}
        {feil && <Alert data-color="danger" style={{ marginBottom: '0.5rem' }}>{feil}</Alert>}
        {kandidatFeil && (
          <Alert data-color="warning" style={{ marginBottom: '0.5rem' }}>
            Navneformen ble koblet, men godkjenning av kandidaten feilet: {kandidatFeil}
          </Alert>
        )}
        {suksess && !feil && (
          <Alert data-color="success" style={{ marginBottom: '0.5rem' }}>
            «{suksess.navn}» er nå lagt til som navneform for {suksess.virksomhetNavn}.
            {suksess.kandidatGodkjent && ' Navnekandidaten er markert som godkjent.'}{' '}
            <Link asChild><RouterLink to={`/virksomheter/${suksess.virksomhetId}`}>Se {suksess.virksomhetNavn} ↗</RouterLink></Link>
          </Alert>
        )}
        <Button data-size="sm" type="submit" disabled={kobler || !navn.trim() || !valgtVirksomhetId}>
          {kobler ? 'Kobler …' : 'Legg til som navneform'}
        </Button>
      </form>
    </>
  );
}

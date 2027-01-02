import { useEffect, useMemo, useState } from 'react';
import { Link as RouterLink, useParams, useSearchParams } from 'react-router';
import {
  Alert, Breadcrumbs, Button, Card, Details, Heading, Link, Paragraph, Spinner, Table, Tabs, Tag,
} from '@digdir/designsystemet-react';
import { ApiError, api } from '../api/client';
import { rettskildeLenkeForId } from '../api/eidLenker';
import type {
  KjedeDto, KjedeHjemmelDto, KjedeLostDto, KjedeTjenesteDto, KjedeoversiktDto, LeddMerkeDto, StrukturkantDto, StrukturnodeDto,
} from '../api/types';
import { Metatekst } from '../entitet/Metatekst';
import { eidEtikett } from '../kjede/eidEtikett';
import { LeddMerkeTag, SporBanner, useSpor } from '../spor/SporVisning';
import { SPOR_NAVN, medSpor } from '../spor/spor';
import { StrukturkantTabell, nodeHref } from '../strukturkant/StrukturkantTabell';
import { KunnskapsstatusTag } from '../strukturkant/Utsagnsstatus';
import { VirksomhetVelger } from '../virksomhet/VirksomhetVelger';
import { useVirksomheter } from '../virksomhet/useVirksomheter';
import { TjenesteUriMeta } from '../tjeneste/StabilUri';

/**
 * [Ny, barnehagedemoen PR 4, docs/09 §60] «Kjeden» for en lov: rettskilde → virksomhet → tjeneste. Tjenestene er mastertjenestene med hjemmel
 * i loven eller forskriftene etter den (`GET /api/kjeden/{rettskildeId}`, docs/17 §12). Med en virksomhet valgt (`?virksomhet=`) viser siden om
 * den yter tjenesten og hvem som er klageinstans for den. Statusen er aldri sterkere enn det svakeste premisset (§47), og hull vises, ikke gjettes.
 */

const GRUPPER = ['Til barn og foreldre', 'Til barnehageeiere', 'Tilsyn'];

function Hjemmel({ h }: { h: KjedeHjemmelDto }) {
  return (
    <Link asChild>
      <RouterLink to={rettskildeLenkeForId(h.rettskildeId, h.eid)}>{eidEtikett(h.eid) ?? h.eid}</RouterLink>
    </Link>
  );
}

/** Hjemlene gruppert per rettskilde: «bhl. § 16 første ledd, § 10 andre ledd». */
function Hjemler({ hjemler, lov }: { hjemler: KjedeHjemmelDto[]; lov: string }) {
  // Loven først, så forskriftene; innenfor hver kilde i naturlig rekkefølge (§ 3 før § 3 a før § 10, første ledd før andre).
  const sortert = [...hjemler].sort((a, b) => (a.rettskildeId === lov ? 0 : 1) - (b.rettskildeId === lov ? 0 : 1)
    || a.rettskildeTittel.localeCompare(b.rettskildeTittel, 'nb') || a.eid.localeCompare(b.eid, 'nb', { numeric: true }));
  const perKilde = new Map<string, KjedeHjemmelDto[]>();
  for (const h of sortert) perKilde.set(h.rettskildeId, [...(perKilde.get(h.rettskildeId) ?? []), h]);
  return (
    <>
      {[...perKilde.values()].map((liste) => (
        <div key={liste[0].rettskildeId}>
          {liste[0].rettskildeId !== lov && <Metatekst as="span" style={{ marginRight: '0.25rem' }}>{liste[0].rettskildeTittel}:</Metatekst>}
          {liste.map((h, i) => <span key={h.eid}>{i > 0 && ', '}<Hjemmel h={h} /></span>)}
        </div>
      ))}
    </>
  );
}

/** Aktøren for en rolle: løst for virksomheten (navn, lenke), eller premissets aktør på samlenivå, eller hullet. */
/** [ENDRET, Johanns svar 2026-12-07] Hvorfor et premiss er utenfor sporet: grunnen kommer fra API-et (forslag, KI-laget fasit, eller en node
 * som bare er foreslått). Mangler den, står en generell tekst, ikke en gjettet grunn. */
const utelattTekst = (u: { grunn: string }) => u.grunn || 'Ikke kvalitetssikret.';
/** En tjeneste utenfor «Kvalitetssikret»: fra en KI-laget fasit eller bare foreslått. */
const utelattTjenesteTekst = (godkjenning: string | null) =>
  godkjenning === 'faglig_vurdert' ? 'fra en KI-laget fasit, ikke kvalitetssikret av et menneske' : `ikke kvalitetssikret (${godkjenning ?? 'ikke vurdert'})`;

function Aktorer({ t, rolle, kanter, navn, merker }: {
  t: KjedeTjenesteDto; rolle: 'ansvarlig' | 'klageinstans'; kanter: Map<string, StrukturkantDto>; navn: (n: StrukturnodeDto) => string;
  merker: Record<string, LeddMerkeDto>;
}) {
  // [Ny, KI-sporet PR 2, AK 2/3] Merket for premisset (status, regel, presisjon) under aktøren; i «Kvalitetssikret» er et premiss utenfor
  // sporet et hull med forklaringen, ikke en tom celle.
  const utelatt = t.utelatt.filter((u) => u.rolle === rolle);
  const lost = t.lost.filter((l) => l.rolle === rolle);
  const premisser = t.premisser.filter((p) => p.rolle === rolle).map((p) => kanter.get(p.strukturkantId)).filter((k): k is StrukturkantDto => !!k);
  const hull = t.kjenteHull.filter((h) => rolle === 'klageinstans' && h.startsWith('Premiss klageinstans'));
  // Én linje per aktør, med alle hjemlene for rollen under (to premisser for samme aktør gir ikke to linjer).
  const hjemmeltekst = (ks: (StrukturkantDto | undefined)[]) => ks.filter((k): k is StrukturkantDto => !!k?.hjemmelEid)
    .map((k) => `${k.hjemmelRettskildeTittel}, ${eidEtikett(k.hjemmelEid!) ?? k.hjemmelEid}`).join('; ');
  if (lost.length > 0) {
    const perAktor = new Map<string, KjedeLostDto[]>();
    for (const l of lost) { const n = l.aktor?.id ?? l.premissKantId; perAktor.set(n, [...(perAktor.get(n) ?? []), l]); }
    return (
      <>
        {[...perAktor.entries()].map(([nokkel, ls]) => {
          const l = ls[0];
          return (
            <div key={nokkel}>
              {l.aktor
                ? <Link asChild><RouterLink to={nodeHref(l.aktor)}>{navn(l.aktor)}</RouterLink></Link>
                : <Tag data-size="sm" data-color="warning" title={l.hull ?? undefined}>Hull</Tag>}
              <Metatekst as="span" style={{ display: 'block' }}>{hjemmeltekst(ls.map((x) => kanter.get(x.premissKantId)))}</Metatekst>
              <LeddMerkeTag merke={merker[l.premissKantId]} />
              {l.hull && <Metatekst as="span" style={{ display: 'block' }}>{l.hull}</Metatekst>}
            </div>
          );
        })}
      </>
    );
  }
  if (premisser.length > 0) {
    const perAktor = new Map<string, StrukturkantDto[]>();
    for (const k of premisser) perAktor.set(k.fra.id, [...(perAktor.get(k.fra.id) ?? []), k]);
    return (
      <>
        {[...perAktor.values()].map((ks) => (
          <div key={ks[0].fra.id}>
            <Link asChild><RouterLink to={nodeHref(ks[0].fra)}>{navn(ks[0].fra)}</RouterLink></Link>
            <Metatekst as="span" style={{ display: 'block' }}>{hjemmeltekst(ks)}</Metatekst>
            <LeddMerkeTag merke={merker[ks[0].id]} />
          </div>
        ))}
      </>
    );
  }
  if (utelatt.length > 0) {
    const tekst = [...new Set(utelatt.map(utelattTekst))].join(' ');
    return (
      <div>
        <Tag data-size="sm" data-color="warning" title={tekst}>Hull</Tag>
        <Metatekst as="span" style={{ display: 'block' }}>{tekst} Se KI-sporet.</Metatekst>
      </div>
    );
  }
  return hull.length > 0 || rolle === 'klageinstans'
    ? <Tag data-size="sm" data-color="warning" title={hull.join(' ') || 'Ingen klageinstans er registrert som premiss.'}>Hull</Tag>
    : <Metatekst as="span">—</Metatekst>;
}

function Tjenesterad({ t, kjede, kanter, navn, oppdater }: {
  t: KjedeTjenesteDto; kjede: KjedeDto; kanter: Map<string, StrukturkantDto>; navn: (n: StrukturnodeDto) => string; oppdater: () => void;
}) {
  const [feil, setFeil] = useState<string | null>(null);
  const utfor = (kall: Promise<unknown>) => kall.then(oppdater).catch((e) => setFeil(e instanceof ApiError ? e.message : 'Kunne ikke lagre.'));
  const premisskanter = [...new Set([...t.premisser.map((p) => p.strukturkantId), ...t.lost.flatMap((l) => l.premisser),
    ...(kjede.virksomhet?.klassePremissKantId ? [kjede.virksomhet.klassePremissKantId] : [])])]
    .map((id) => kanter.get(id)).filter((k): k is StrukturkantDto => !!k);
  return (
    <Table.Row>
      <Table.Cell>
        <Link asChild><RouterLink to={`/tjenester/${t.id}`}>{t.tittel}</RouterLink></Link>
        {/* [Ny, URI-en i appen 2027-01-02, docs/09 §72] Tjenestene i kjeden er masterne. */}
        {t.stabilUri && <TjenesteUriMeta uri={t.stabilUri} />}
        <div><LeddMerkeTag merke={kjede.merker[t.id]} /></div>
        {kjede.virksomhet && t.yter === false && <Metatekst style={{ display: 'block' }}>Ytes ikke av {navn({ type: 'virksomhet', id: kjede.virksomhet.id, navn: kjede.virksomhet.navn, nodetype: null })}.</Metatekst>}
        <Details data-size="sm">
          <Details.Summary>Kjeden ({premisskanter.length} {premisskanter.length === 1 ? 'premiss' : 'premisser'})</Details.Summary>
          <Details.Content>
            {t.beskrivelse && <Paragraph data-size="sm">{t.beskrivelse}</Paragraph>}
            <Metatekst style={{ display: 'block', marginBottom: '0.5rem' }}>
              CPSV-AP-NO: cv:hasCompetentAuthority = ansvarlig; cpsv:follows → cpsv:Rule (premisset) → cpsv:implements → ELI-en til leddet;
              klageinstans og deltaker som cv:hasParticipation (rollen «klageinstans» finnes ikke i role-type-vokabularet).
              {t.malgruppe.length > 0 && <> Mottaker: {t.malgruppe.join('; ')}.</>}
            </Metatekst>
            {/* [ENDRET, KI-sporet PR 2] Tjenestens merke står nå under tittelen (status, regel, presisjon), ikke her. */}
            {/* Godkjenningen gjelder tjenesten (tittel, hjemler, premissvalg). Premissene godkjennes hver for seg i forslagskøen (§36). */}
            {t.godkjenning !== 'godkjent' && t.godkjenning !== 'avvist' && (
              <div style={{ display: 'flex', gap: '0.5rem', marginBottom: '0.75rem' }}>
                <Button data-size="sm" variant="secondary" onClick={() => utfor(api.settTjenestegodkjenning(t.id, 'godkjent'))}>Godkjenn tjenesten</Button>
                <Button data-size="sm" variant="tertiary" onClick={() => utfor(api.settTjenestegodkjenning(t.id, 'avvist'))}>Avvis</Button>
              </div>
            )}
            {feil && <Alert data-color="danger" data-size="sm" style={{ marginBottom: '0.5rem' }}>{feil}</Alert>}
            <StrukturkantTabell kanter={premisskanter} tomTekst="Ingen premisser." merker={kjede.merker} />
            {t.utelatt.length > 0 && (
              <Metatekst style={{ display: 'block', marginBottom: '0.5rem' }}>
                {t.utelatt.length} {t.utelatt.length === 1 ? 'premiss er' : 'premisser er'} ikke kvalitetssikret og vises ikke i dette sporet
                ({t.utelatt.map((u) => `${u.rolle}: ${utelattTekst(u)}`).join(' ')}).
              </Metatekst>
            )}
            {t.lokaleSkjema.length > 0 && (
              <>
                <Heading level={4} data-size="2xs" style={{ margin: '0.75rem 0 0.35rem' }}>Lokale skjema</Heading>
                {t.lokaleSkjema.map((s) => (
                  <div key={s.forslagId}>
                    {s.url ? <Link href={s.url} target="_blank" rel="noopener noreferrer">{s.navn}</Link> : s.navn}{' '}
                    <LeddMerkeTag merke={kjede.merker[s.forslagId]} />{' '}
                    {s.status === 'Venter' && (
                      <>
                        <Button data-size="sm" variant="tertiary" onClick={() => utfor(api.behandleMasterforslag(s.forslagId, 'godkjenn'))}>Godkjenn</Button>
                        <Button data-size="sm" variant="tertiary" onClick={() => utfor(api.behandleMasterforslag(s.forslagId, 'avvis'))}>Avvis</Button>
                      </>
                    )}
                    <Metatekst as="span" style={{ display: 'block' }}>{s.grunnlag}</Metatekst>
                  </div>
                ))}
              </>
            )}
            {t.kjenteHull.length > 0 && (
              <>
                <Heading level={4} data-size="2xs" style={{ margin: '0.75rem 0 0.35rem' }}>Hull</Heading>
                {t.kjenteHull.map((h) => <Metatekst key={h} style={{ display: 'block' }}>{h}</Metatekst>)}
              </>
            )}
          </Details.Content>
        </Details>
      </Table.Cell>
      <Metatekst as={Table.Cell}><Hjemler hjemler={t.hjemler} lov={kjede.rettskildeId} /></Metatekst>
      <Table.Cell><Aktorer t={t} rolle="ansvarlig" kanter={kanter} navn={navn} merker={kjede.merker} /></Table.Cell>
      <Table.Cell><Aktorer t={t} rolle="klageinstans" kanter={kanter} navn={navn} merker={kjede.merker} /></Table.Cell>
      <Table.Cell>
        <span style={{ display: 'inline-flex', gap: '0.4rem', flexWrap: 'wrap' }}>
          <KunnskapsstatusTag status={t.kunnskapsstatus} />
          {t.forslag && <Tag data-size="sm" data-color="info" title="Tjenesten eller minst ett premiss er ikke godkjent ennå.">Forslag</Tag>}
          {t.kjenteHull.length > 0 && <Tag data-size="sm" data-color="warning" title={t.kjenteHull.join('\n')}>{t.kjenteHull.length} hull</Tag>}
        </span>
      </Table.Cell>
    </Table.Row>
  );
}

function Oversikt() {
  const [lover, setLover] = useState<KjedeoversiktDto[] | null>(null);
  const [feil, setFeil] = useState<string | null>(null);
  useEffect(() => {
    api.hentKjedeoversikt().then(setLover).catch((e) => setFeil(e instanceof ApiError ? e.message : 'Kunne ikke hente kjedene.'));
  }, []);
  return (
    <>
      <Heading level={1} data-size="lg" style={{ marginBottom: '0.2rem' }}>Kjeden</Heading>
      <Metatekst style={{ marginBottom: '1rem' }}>Lovene som har tjenester med hjemmel i loven eller forskriftene etter den.</Metatekst>
      {feil && <Alert data-color="danger" data-size="sm">{feil}</Alert>}
      {!lover && !feil && <Spinner aria-label="Henter kjedene …" data-size="sm" />}
      {lover && (
        <Card style={{ padding: lover.length > 0 ? 0 : '1rem', overflow: 'hidden' }}>
          {lover.length === 0 ? <Paragraph style={{ margin: 0 }}>Ingen tjenester er importert ennå.</Paragraph> : (
            <Table data-density="compact">
              <Table.Head><Table.Row><Table.HeaderCell>Lov</Table.HeaderCell><Table.HeaderCell>Tjenester</Table.HeaderCell></Table.Row></Table.Head>
              <Table.Body>
                {lover.map((l) => (
                  <Table.Row key={l.rettskildeId}>
                    <Table.Cell><Link asChild><RouterLink to={`/kjeden/${l.rettskildeId}`}>{l.tittel}</RouterLink></Link></Table.Cell>
                    <Table.Cell>{l.antallTjenester}</Table.Cell>
                  </Table.Row>
                ))}
              </Table.Body>
            </Table>
          )}
        </Card>
      )}
    </>
  );
}

export function Kjeden() {
  const { rettskildeId } = useParams();
  const [sok, setSok] = useSearchParams();
  const virksomhetId = sok.get('virksomhet') ?? '';
  // [Ny, KI-sporet PR 2, docs/09 §62] Sporet står i URL-en; uten parameter er det KI-sporet (avgjørelse 3).
  const [spor, settSpor] = useSpor();
  const { virksomheter, visEier } = useVirksomheter();
  // Visningsnavnet (navneformen), ikke registernavnet i versaler (CLAUDE.md §0: registernavnet er avledet).
  const navn = (n: StrukturnodeDto) => (n.type === 'virksomhet' ? visEier(n.id) : n.navn);
  const [kjede, setKjede] = useState<KjedeDto | null>(null);
  const [feil, setFeil] = useState<string | null>(null);
  const [fane, setFane] = useState('tjenester');
  const [teller, setTeller] = useState(0); // hentes på nytt etter en godkjenning

  useEffect(() => {
    if (!rettskildeId) return;
    let avbrutt = false;
    setKjede(null);
    setFeil(null);
    api.hentKjeden(rettskildeId, virksomhetId || undefined, spor)
      .then((k) => { if (!avbrutt) setKjede(k); })
      .catch((e) => { if (!avbrutt) setFeil(e instanceof ApiError ? e.message : 'Kunne ikke hente kjeden.'); });
    return () => { avbrutt = true; };
  }, [rettskildeId, virksomhetId, spor, teller]);

  const kanter = useMemo(() => new Map((kjede?.kanter ?? []).map((k) => [k.id, k])), [kjede]);
  if (!rettskildeId) return <Oversikt />;

  const grupper = [...new Set([...GRUPPER, ...(kjede?.tjenester ?? []).map((t) => t.tjenesteomrade ?? 'Andre')])];
  const antallForslag = kjede?.tjenester.filter((t) => t.forslag).length ?? 0;
  // [ENDRET, KI-sporet PR 2] + det som ikke er i sporet (i «Kvalitetssikret»): tjenester og premisser som bare er foreslått, er hull der.
  // To premisser for samme rolle gir samme tekst; hullet telles én gang (og nøkkelen i lista er unik).
  const alleHull = [...new Set([
    ...(kjede?.hull ?? []),
    ...(kjede?.utelatteTjenester ?? []).map((t) => `${t.tittel}: tjenesten er ${utelattTjenesteTekst(t.godkjenning)}.`),
    ...(kjede?.tjenester ?? []).flatMap((t) => t.kjenteHull.map((h) => `${t.tittel}: ${h}`)),
    ...(kjede?.tjenester ?? []).flatMap((t) => t.utelatt.map((u) => `${t.tittel}: premisset for ${u.rolle} er ikke kvalitetssikret. ${utelattTekst(u)}`)),
  ])];

  return (
    <>
      <Breadcrumbs data-size="sm" style={{ marginBottom: '0.75rem' }}>
        <Breadcrumbs.List>
          <Breadcrumbs.Item><Breadcrumbs.Link asChild><RouterLink to="/kjeden">Kjeden</RouterLink></Breadcrumbs.Link></Breadcrumbs.Item>
          <Breadcrumbs.Item>
            <Breadcrumbs.Link asChild><RouterLink to={`/rettskilder/${rettskildeId}`}>{kjede?.rettskildeTittel ?? 'Rettskilden'}</RouterLink></Breadcrumbs.Link>
          </Breadcrumbs.Item>
        </Breadcrumbs.List>
      </Breadcrumbs>
      <Heading level={1} data-size="lg" style={{ marginBottom: '0.2rem' }}>Kjeden for {kjede?.rettskildeTittel ?? '…'}</Heading>
      <SporBanner spor={spor} onChange={settSpor} />
      {kjede && (
        <Paragraph style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
          <Tag data-size="sm" data-color={kjede.spor === 'ki' ? 'warning' : 'info'} title="Sporet tallene og radene under gjelder.">{SPOR_NAVN[kjede.spor]}</Tag>
          <Tag data-size="sm" data-color="neutral">{kjede.forskrifter.length} forskrifter</Tag>
          <Tag data-size="sm" data-color="neutral">{kjede.tjenester.length} tjenester</Tag>
          {antallForslag > 0 && <Tag data-size="sm" data-color="info">{antallForslag} forslag</Tag>}
          {alleHull.length > 0 && <Tag data-size="sm" data-color="warning">{alleHull.length} hull</Tag>}
        </Paragraph>
      )}
      <Metatekst style={{ marginBottom: '1rem', maxWidth: '52rem' }}>
        Hvilke tjenester loven gir, hvem som yter dem og hvem som er klageinstans. Hvert ledd viser hjemmelen og hvem som har godkjent det.
        Statusen er aldri sterkere enn det svakeste premisset, og det vi ikke vet, står som hull.
      </Metatekst>

      <div style={{ maxWidth: '36rem', marginBottom: '0.5rem' }}>
        <VirksomhetVelger virksomheter={virksomheter} value={virksomhetId} label="Vis for" tomValgTekst="Alle (samlenivå)"
          onChange={(id) => setSok(medSpor(new URLSearchParams(id ? { virksomhet: id } : {}), spor))} />
      </div>
      {kjede?.virksomhet && (
        <Metatekst style={{ display: 'block', marginBottom: '1rem' }}>
          {navn({ type: 'virksomhet', id: kjede.virksomhet.id, navn: kjede.virksomhet.navn, nodetype: null })} har forvaltningsnivået «{kjede.virksomhet.forvaltningsniva ?? 'ikke satt'}»
          {kjede.virksomhet.klasseTerm && <> og er medlem av klassen <Link asChild><RouterLink to={`/begreper/${kjede.virksomhet.klasseId}`}>{kjede.virksomhet.klasseTerm}</RouterLink></Link></>}
          {kjede.virksomhet.klasseKunnskapsstatus && <> ({kjede.virksomhet.klasseKunnskapsstatus})</>}.
          {kjede.virksomhet.hull && <> {kjede.virksomhet.hull}</>}
        </Metatekst>
      )}

      {feil && <Alert data-color="danger" data-size="sm">{feil}</Alert>}
      {!kjede && !feil && <Spinner aria-label="Henter kjeden …" data-size="sm" />}
      {kjede && (
        <Tabs value={fane} onChange={setFane} data-size="sm">
          <Tabs.List>
            <Tabs.Tab value="tjenester">Tjenester ({kjede.tjenester.length})</Tabs.Tab>
            <Tabs.Tab value="hull">Hull ({alleHull.length})</Tabs.Tab>
          </Tabs.List>
          <Tabs.Panel value="tjenester">
            <Card style={{ padding: kjede.tjenester.length > 0 ? 0 : '1rem', overflow: 'hidden', marginTop: '0.75rem' }}>
              {/* [ENDRET, KI-sporet] Tomt i «Kvalitetssikret» betyr ikke at ingen tjenester finnes: de står i KI-sporet og er hull her. */}
              {kjede.tjenester.length === 0 ? (
                <Paragraph style={{ margin: 0 }}>
                  {kjede.utelatteTjenester.length > 0
                    ? `Ingen av de ${kjede.utelatteTjenester.length} tjenestene er kvalitetssikret ennå. De står i KI-sporet og som hull i fanen «Hull».`
                    : 'Ingen tjenester er importert for denne loven.'}
                </Paragraph>
              ) : (
                <Table data-density="compact">
                  <Table.Head>
                    <Table.Row>
                      <Table.HeaderCell style={{ width: '24%' }}>Tjeneste</Table.HeaderCell>
                      <Table.HeaderCell style={{ width: '22%' }}>Hjemmel</Table.HeaderCell>
                      <Table.HeaderCell style={{ width: '18%' }}>Ytes av</Table.HeaderCell>
                      <Table.HeaderCell style={{ width: '20%' }}>Klageinstans</Table.HeaderCell>
                      <Table.HeaderCell>Status</Table.HeaderCell>
                    </Table.Row>
                  </Table.Head>
                  <Table.Body>
                    {grupper.map((g) => {
                      const rader = kjede.tjenester.filter((t) => (t.tjenesteomrade ?? 'Andre') === g);
                      if (rader.length === 0) return null;
                      return [
                        <Table.Row key={`g-${g}`}>
                          <Table.HeaderCell colSpan={5} style={{ background: 'var(--ds-color-neutral-background-tinted)' }}>{g}</Table.HeaderCell>
                        </Table.Row>,
                        ...rader.map((t) => <Tjenesterad key={t.id} t={t} kjede={kjede} kanter={kanter} navn={navn} oppdater={() => setTeller((n) => n + 1)} />),
                      ];
                    })}
                  </Table.Body>
                </Table>
              )}
            </Card>
          </Tabs.Panel>
          <Tabs.Panel value="hull">
            <div style={{ marginTop: '0.75rem' }}>
              {alleHull.length === 0 ? <Paragraph>Ingen hull.</Paragraph>
                : alleHull.map((h) => <Alert key={h} data-color="warning" data-size="sm" style={{ marginBottom: '0.5rem' }}>{h}</Alert>)}
            </div>
          </Tabs.Panel>
        </Tabs>
      )}
    </>
  );
}

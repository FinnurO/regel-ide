import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router';
import { Alert, Card, Heading, Link, Spinner, Table, Tag } from '@digdir/designsystemet-react';
import { ApiError, api } from '../api/client';
import type { KommunensTjenesteDto, KommunensTjenesterDto } from '../api/types';
import { Metatekst } from '../entitet/Metatekst';
import { AvvikListe } from '../tjeneste/KommuneDekningKort';
import { GRUPPER, nivaTekst, pliktartTekst } from '../tjeneste/kommunetjenester';
import { TjenesteUriMeta } from '../tjeneste/StabilUri';

function Rader({ rader, niva }: { rader: KommunensTjenesteDto[]; niva: string }) {
  return (
    <Table data-size="sm" style={{ marginBottom: '0.75rem' }}>
      <Table.Head>
        <Table.Row>
          <Table.HeaderCell>Tjeneste</Table.HeaderCell>
          <Table.HeaderCell>Variasjon</Table.HeaderCell>
          <Table.HeaderCell>Skjema</Table.HeaderCell>
          <Table.HeaderCell>Avvik</Table.HeaderCell>
        </Table.Row>
      </Table.Head>
      <Table.Body>
        {rader.map((r) => (
          <Table.Row key={r.masterId}>
            <Table.Cell>
              <Link asChild><RouterLink to={`/tjenester/${r.tjenesteId ?? r.masterId}`}>{r.tittel}</RouterLink></Link>
              {r.omrade && <Metatekst style={{ margin: 0 }}>{r.omrade}</Metatekst>}
              {/* [Ny, URI-en i appen 2027-01-02, docs/09 §72] Raden er kommunens instans (eller forslag); URI-en er masterens. */}
              {r.stabilUri && <TjenesteUriMeta uri={r.stabilUri} felles />}
            </Table.Cell>
            <Table.Cell>{r.lokalVariasjonNiva ? nivaTekst(r.lokalVariasjonNiva, niva) : '—'}</Table.Cell>
            <Table.Cell>
              {r.tjenesteId ? r.skjema : (
                <>{r.foreslatteSkjema} <Tag data-size="sm" data-color="warning" title="Forslag som venter i køen, ikke godkjent">foreslått</Tag></>
              )}
            </Table.Cell>
            <Table.Cell><AvvikListe avvik={r.avvik} /></Table.Cell>
          </Table.Row>
        ))}
      </Table.Body>
    </Table>
  );
}

/**
 * [Ny, kommunale mastertjenester 2026-12-24, docs/41 §7] Kommunens tjenester fra de felles masterne: de lovpålagte (og kompetansene) og
 * tilleggstjenestene (kommunens egne tilbud, merket «ikke lovpålagt»). Bare der kommunen har en instans eller ventende skjemaforslag; de
 * øvrige lovpålagte masterne gjelder kommunen likevel, og antallet står i metateksten. Vises bare for kommuner. Ren lesing.
 */
export function KommunensTjenesterKort({ virksomhetId, gruppe }: { virksomhetId: string; gruppe?: string }) {
  const [d, setD] = useState<KommunensTjenesterDto | null>(null);
  const [feil, setFeil] = useState<string | null>(null);

  useEffect(() => {
    let aktiv = true;
    api.hentKommunensTjenester(virksomhetId, gruppe)
      .then((r) => { if (aktiv) setD(r); })
      .catch((e) => { if (aktiv) setFeil(e instanceof ApiError ? e.message : 'Kunne ikke hente tjenestene.'); });
    return () => { aktiv = false; };
  }, [virksomhetId, gruppe]);

  // [Endret, docs/42] Også fylkeskommunene og statsforvalterne (gruppe fra API-et).
  const niva = d?.gruppe ?? (d?.erKommune ? 'kommune' : null);
  if (d && !niva) return null;
  const g = GRUPPER[niva ?? 'kommune'] ?? GRUPPER.kommune;
  const lovpalagte = d?.tjenester.filter((t) => t.pliktart !== 'tillegg') ?? [];
  const tillegg = d?.tjenester.filter((t) => t.pliktart === 'tillegg') ?? [];
  // [Ny, prosjekteierens avgjørelse 2026-12-25, docs/09 §69] Er virksomheten medlem av flere grupper (Oslo kommune: kommunene og
  // fylkeskommunene), får hver av de andre gruppene sitt eget kort under dette. Bare det første kortet (uten `gruppe`) lager dem.
  const andre = !gruppe && d ? (d.grupper ?? []).filter((x) => x !== niva) : [];
  return (
    <>
    <Card style={{ padding: '1rem', marginBottom: '1rem' }}>
      <Heading level={2} data-size="sm" style={{ marginBottom: '0.35rem' }}>{g.egne}</Heading>
      {feil && <Alert data-color="danger" data-size="sm">{feil}</Alert>}
      {!d && !feil && <Spinner aria-label="Laster tjenestene …" data-size="sm" />}
      {d && (
        <>
          {d.medlemsgrunn && (
            <Metatekst style={{ marginBottom: '0.35rem' }}>
              <Tag data-size="sm" data-color="neutral">Også medlem av {g.flertall}</Tag> {d.medlemsgrunn}
            </Metatekst>
          )}
          <Metatekst style={{ marginBottom: '0.75rem' }}>
            {d.lovpalagteMastere} lovpålagte mastertjenester gjelder {niva === 'statsforvalter' ? 'embetet' : `alle ${g.flertall}`}. Her står de der
            {` ${g.myndighet}`} har skjema, et forslag eller et avvik; de andre {d.lovpalagteUtenInstans} gjelder {g.myndighet} likevel.
            {niva === 'statsforvalter' && ' Sentraliserte oppgaver telles bare hos embetet de er lagt til.'}
          </Metatekst>
          <Heading level={3} data-size="xs" style={{ marginBottom: '0.4rem' }}>Lovpålagte tjenester og kompetanser ({lovpalagte.length})</Heading>
          {lovpalagte.length === 0 ? <Metatekst style={{ marginBottom: '0.75rem' }}>Ingen med skjema eller avvik ennå.</Metatekst> : <Rader rader={lovpalagte} niva={niva ?? 'kommune'} />}
          <Heading level={3} data-size="xs" style={{ marginBottom: '0.4rem' }}>
            Tilleggstjenester ({tillegg.length}) <Tag data-size="sm" data-color="neutral">{pliktartTekst('tillegg', false)}</Tag>
          </Heading>
          {tillegg.length === 0 ? <Metatekst>Ingen registrert.</Metatekst> : <Rader rader={tillegg} niva={niva ?? 'kommune'} />}
        </>
      )}
    </Card>
    {andre.map((x) => <KommunensTjenesterKort key={x} virksomhetId={virksomhetId} gruppe={x} />)}
    </>
  );
}

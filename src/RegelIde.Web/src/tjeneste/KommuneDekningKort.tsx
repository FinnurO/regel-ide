import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router';
import { Alert, Card, Heading, Link, Spinner, Table, Tag } from '@digdir/designsystemet-react';
import { ApiError, api } from '../api/client';
import type { KommunemasterDekningDto, TjenesteAvvikDto } from '../api/types';
import { Metatekst } from '../entitet/Metatekst';
import { AVVIK_TEKST, GRUPPER, myndighetskildeTekst, nivaTekst, pliktartTekst } from './kommunetjenester';

/** Avvikene for én kommune, som merker med kilden i `title` og lenke når kilden har en adresse. */
export function AvvikListe({ avvik }: { avvik: TjenesteAvvikDto[] }) {
  if (avvik.length === 0) return <Metatekst as="span" style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>Ingen registrert</Metatekst>;
  return (
    <span style={{ display: 'inline-flex', flexWrap: 'wrap', gap: '0.3rem' }}>
      {avvik.map((a) => (
        <Tag key={a.id} data-size="sm" data-color={a.godkjenning === 'godkjent' ? 'neutral' : 'info'}
          title={[a.tittel, a.hjemmel && `Hjemmel: ${a.hjemmel}`, a.dato && `Dato: ${a.dato}`, a.merknad, `Kilde: ${a.oppdagelsesKilde}`,
            a.godkjenning === 'godkjent' ? 'Godkjent' : 'Maskinelt foreslått'].filter(Boolean).join('\n')}>
          {AVVIK_TEKST[a.type]}: {a.kildeUrl ? <a href={a.kildeUrl} target="_blank" rel="noreferrer">{a.tittel}</a> : a.tittel}
        </Tag>
      ))}
    </span>
  );
}

/**
 * [Ny, kommunale mastertjenester 2026-12-24, docs/41 §7] Dekningen for en kommunemaster: lokal variasjon, pris og myndighetskilde, og
 * kommunene som har en instans (med antall skjema og avvik) eller bare ventende skjemaforslag. Masteren gjelder hele gruppen «kommunene»;
 * en kommune uten instans er ikke et hull, den har bare ikke skjema eller avvik ennå. Ren lesing.
 */
export function KommuneDekningKort({ masterId, forvaltningsniva = 'kommune' }: { masterId: string; forvaltningsniva?: string }) {
  // [Endret, docs/42] Også fylkeskommunene og statsforvalterne: ordene følger gruppen masteren gjelder.
  const g = GRUPPER[forvaltningsniva] ?? GRUPPER.kommune;
  const [d, setD] = useState<KommunemasterDekningDto | null>(null);
  const [feil, setFeil] = useState<string | null>(null);

  useEffect(() => {
    let aktiv = true;
    api.hentKommunemasterDekning(masterId)
      .then((r) => { if (aktiv) setD(r); })
      .catch((e) => { if (aktiv) setFeil(e instanceof ApiError ? e.message : 'Kunne ikke hente dekningen.'); });
    return () => { aktiv = false; };
  }, [masterId]);

  return (
    <Card style={{ padding: '1rem 1.25rem' }}>
      <Heading level={2} data-size="xs" style={{ marginBottom: '0.4rem' }}>{g.overskrift}</Heading>
      {feil && <Alert data-color="danger" data-size="sm">{feil}</Alert>}
      {!d && !feil && <Spinner aria-label="Laster dekningen …" data-size="sm" />}
      {d && (
        <>
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.3rem', marginBottom: '0.5rem' }}>
            <Tag data-size="sm" data-color={d.lovpalagt ? 'accent' : 'neutral'}>{pliktartTekst(d.pliktart, d.lovpalagt, forvaltningsniva)}</Tag>
            {d.lokalVariasjonNiva && <Tag data-size="sm" data-color="neutral">{nivaTekst(d.lokalVariasjonNiva, forvaltningsniva)}</Tag>}
            {d.styresAvLokalPlan && <Tag data-size="sm" data-color="neutral">Styres av lokal plan</Tag>}
            {d.myndighetskilde && <Tag data-size="sm" data-color="neutral">{myndighetskildeTekst(d.myndighetskilde, forvaltningsniva)}</Tag>}
          </div>
          <Metatekst as="div" style={{ marginBottom: '0.5rem' }}>
            Masteren gjelder alle {d.kommunerIAlt} {g.flertall}. {d.instanser.length} har en egen instans
            {d.foreslatte.length > 0 || d.ventendeForslag > 0
              ? <>, og {d.foreslatte.length} har skjema som er foreslått koblet ({d.ventendeForslag} forslag venter i køen).</>
              : <>. Ingen skjema venter på en avgjørelse.</>}
            {d.lokalForskriftHjemmel && <> Hjemmel for {forvaltningsniva === 'kommune' ? 'lokal' : 'regional'} forskrift: {d.lokalForskriftHjemmel}.</>}
            {d.lokalPrisHjemmel && <> {forvaltningsniva === 'kommune' ? 'Lokal' : 'Regional'} pris: {d.lokalPrisHjemmel}{d.lokalPrisForm ? ` (${d.lokalPrisForm})` : ''}.</>}
          </Metatekst>
          {d.merknader.length > 0 && (
            <ul style={{ margin: '0 0 0.75rem 1.1rem', padding: 0 }}>
              {d.merknader.map((m) => <li key={m}><Metatekst as="span">{m}</Metatekst></li>)}
            </ul>
          )}
          {d.instanser.length === 0 && d.foreslatte.length === 0 ? (
            <Metatekst>Ingen av {g.flertall} har skjema eller avvik på denne masteren ennå.</Metatekst>
          ) : (
            <Table data-size="sm">
              <Table.Head>
                <Table.Row>
                  <Table.HeaderCell>{g.enhet}</Table.HeaderCell>
                  <Table.HeaderCell>Skjema</Table.HeaderCell>
                  <Table.HeaderCell>Avvik</Table.HeaderCell>
                </Table.Row>
              </Table.Head>
              <Table.Body>
                {d.instanser.map((i) => (
                  <Table.Row key={i.tjenesteId}>
                    <Table.Cell>
                      <Link asChild><RouterLink to={`/tjenester/${i.tjenesteId}`}>{i.kommune}</RouterLink></Link>
                    </Table.Cell>
                    <Table.Cell>{i.skjema}</Table.Cell>
                    <Table.Cell><AvvikListe avvik={i.avvik} /></Table.Cell>
                  </Table.Row>
                ))}
                {d.foreslatte.map((f) => (
                  <Table.Row key={`f-${f.virksomhetId}`}>
                    <Table.Cell>
                      <Link asChild><RouterLink to={`/virksomheter/${f.virksomhetId}`}>{f.kommune}</RouterLink></Link>
                    </Table.Cell>
                    <Table.Cell>
                      {f.skjema} <Tag data-size="sm" data-color="warning" title="Forslag i handling_masterforslag, ikke godkjent">foreslått</Tag>
                    </Table.Cell>
                    <Table.Cell><Metatekst as="span" style={{ color: 'var(--ds-color-neutral-text-subtle)' }}>Ingen instans ennå</Metatekst></Table.Cell>
                  </Table.Row>
                ))}
              </Table.Body>
            </Table>
          )}
        </>
      )}
    </Card>
  );
}

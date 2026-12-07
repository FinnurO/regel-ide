import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router';
import { Alert, Card, Heading, Link, Table, Tag } from '@digdir/designsystemet-react';
import { ApiError, api } from '../api/client';
import type { BarnehagedemoSjekklisteDto } from '../api/types';
import { Metatekst } from '../entitet/Metatekst';

/**
 * [Ny, barnehagedemoen PR 7, Johanns avgjørelse 2026-12-03, docs/09 §59] Sjekklistekortet «Barnehagedemoen» øverst på «Til vurdering»: de fem
 * stegene før demoen i rekkefølge, med direkte lenker og det som gjenstår (`GET /api/til-vurdering/barnehagedemoen`). Kortet skjules når alt er
 * ferdig. Feiler kallet, står et varsel og ingen tall (en gjettet 0 vises aldri, §59). Ingen knapper som skriver: lenkene går inn i køene.
 */
export function BarnehagedemoKort() {
  const [liste, setListe] = useState<BarnehagedemoSjekklisteDto | null>(null);
  const [feil, setFeil] = useState<string | null>(null);

  useEffect(() => {
    api.hentBarnehagedemoSjekkliste()
      .then(setListe)
      .catch((e) => setFeil(e instanceof ApiError ? e.message : 'Ukjent feil.'));
  }, []);

  if (feil) {
    return <Alert data-color="warning" data-size="sm" style={{ margin: '1rem 0' }}>Sjekklista for barnehagedemoen er ikke tilgjengelig: {feil}</Alert>;
  }
  if (!liste || liste.ferdig) return null;

  const igjen = liste.steg.filter((s) => s.gjenstar !== 0).length;
  return (
    <Card style={{ padding: 0, overflow: 'hidden', margin: '1rem 0' }}>
      <div style={{ padding: '1rem 1rem 0.5rem' }}>
        <Heading level={2} data-size="sm">Barnehagedemoen</Heading>
        <Metatekst>
          De fem stegene før demoen, i rekkefølge. {igjen} av {liste.steg.length} steg har noe igjen. Kortet forsvinner når alt er ferdig.
        </Metatekst>
        {/* [Ny, KI-sporet PR 2, docs/09 §62] Det som venter her, er KI-sporet. En godkjenning flytter leddet til «Kvalitetssikret» uten kopi. */}
        <Metatekst style={{ display: 'block' }}>
          Alt som venter her, vises allerede i <Link asChild><RouterLink to="/kjeden">kjeden</RouterLink></Link> i KI-sporet, merket «maskinelt laget, ikke
          kvalitetssikret». Det du godkjenner, flytter seg til sporet «Kvalitetssikret». Ingenting kopieres.
        </Metatekst>
      </div>
      <Table data-size="sm" data-density="compact" style={{ width: '100%' }}>
        <Table.Head>
          <Table.Row>
            <Table.HeaderCell style={{ width: '2rem' }} />
            <Table.HeaderCell style={{ width: '30%' }}>Steg</Table.HeaderCell>
            <Table.HeaderCell style={{ textAlign: 'right', width: '6rem' }}>Gjenstår</Table.HeaderCell>
            <Table.HeaderCell>Hva du gjør</Table.HeaderCell>
          </Table.Row>
        </Table.Head>
        <Table.Body>
          {liste.steg.map((s) => (
            <Table.Row key={s.id} style={{ verticalAlign: 'top' }}>
              <Table.Cell><Metatekst as="span">{s.nr}</Metatekst></Table.Cell>
              <Table.Cell>
                {s.lenke ? <Link asChild><RouterLink to={s.lenke}>{s.tittel}</RouterLink></Link> : s.tittel}
              </Table.Cell>
              <Table.Cell style={{ textAlign: 'right', fontVariantNumeric: 'tabular-nums' }}>
                {s.gjenstar === null ? <Metatekst as="span">ukjent</Metatekst>
                  : s.gjenstar === 0 ? <Tag data-size="sm" data-color="neutral">Ferdig</Tag>
                  : <strong>{s.gjenstar.toLocaleString('nb-NO')}</strong>}
              </Table.Cell>
              <Table.Cell>
                <Metatekst as="span">{s.forklaring}</Metatekst>
                {s.detaljer.length > 0 && (
                  <ul style={{ margin: '0.25rem 0 0', paddingLeft: '1.25rem' }}>
                    {s.detaljer.map((d) => <li key={d}><Metatekst as="span">{d}</Metatekst></li>)}
                  </ul>
                )}
              </Table.Cell>
            </Table.Row>
          ))}
        </Table.Body>
      </Table>
    </Card>
  );
}

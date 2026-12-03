import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router';
import { Link, Paragraph } from '@digdir/designsystemet-react';
import { api } from '../api/client';
import type { StrukturkantDto, VirksomhetDto } from '../api/types';
import { Metatekst } from '../entitet/Metatekst';
import { ETTERFOLGERFORSLAG_LENKE, erNedlagt, etterfolgerVisning } from './nedlagtAktor';

const aktorSti = (id: string) => `/virksomheter/${id}`;

/**
 * [Ny, nedlagte aktører, Johanns avgjørelse 2026-12-03] Linjen under merkene i toppen av aktørsiden for en nedlagt aktør: hvem som tok over.
 * Regelen står i `etterfolgerVisning` (`nedlagtAktor.ts`, vitest): «Erstattet av <aktør>» når `erstattetAvId` finnes, ellers «Etterfølger:
 * <aktør>» for en godkjent R etterfolger og «Etterfølger foreslått: <aktør> (forslag)» med lenke til forslagskøen, ellers «Etterfølger ikke
 * registrert» som `Metatekst`. Ingen etterfølger gjettes (CLAUDE.md §8). Mens kantene lastes, eller når kallet feiler, vises ingen påstand
 * om etterfølgeren: en feil er ikke det samme som «ikke registrert».
 *
 * Kantene hentes her, bare for en nedlagt aktør, med `GET /api/strukturkanter?virksomhetId=…&kategori=R` (avviste er ikke med). Det er
 * ett kall til på aktørsiden, og bare for de nedlagte.
 */
export function Etterfolgerlinje({ aktor, virksomheterPerId }: { aktor: VirksomhetDto; virksomheterPerId: Map<string, VirksomhetDto> }) {
  const nedlagt = erNedlagt(aktor);
  const [kanter, setKanter] = useState<StrukturkantDto[] | null>(null);
  const [feil, setFeil] = useState(false);

  useEffect(() => {
    setKanter(null);
    setFeil(false);
    if (!nedlagt || aktor.erstattetAvId) return;
    let aktiv = true;
    api.hentStrukturkanter({ virksomhetId: aktor.id }, { kategori: 'R' })
      .then((k) => { if (aktiv) setKanter(k); })
      .catch(() => { if (aktiv) setFeil(true); });
    return () => { aktiv = false; };
  }, [aktor.id, aktor.erstattetAvId, nedlagt]);

  if (!nedlagt) return null;
  if (aktor.erstattetAvId) {
    const ny = virksomheterPerId.get(aktor.erstattetAvId);
    return (
      <Paragraph data-size="sm" style={{ margin: '-0.4rem 0 0.75rem' }}>
        Erstattet av <Link asChild><RouterLink to={aktorSti(aktor.erstattetAvId)}>{ny?.visningsnavn ?? aktor.erstattetAvId}</RouterLink></Link>
      </Paragraph>
    );
  }
  if (feil) return <Metatekst style={{ margin: '-0.4rem 0 0.75rem' }}>Etterfølgeren kunne ikke hentes.</Metatekst>;
  if (kanter === null) return null;

  const v = etterfolgerVisning(aktor.id, aktor.erstattetAvId, kanter);
  if (v.art === 'ikke_registrert') return <Metatekst style={{ margin: '-0.4rem 0 0.75rem' }}>Etterfølger ikke registrert</Metatekst>;
  if (v.art !== 'kanter') return null;
  return (
    <div style={{ margin: '-0.4rem 0 0.75rem' }}>
      {v.godkjente.length > 0 && (
        <Paragraph data-size="sm" style={{ margin: 0 }}>
          Etterfølger:{' '}
          {v.godkjente.map((a, i) => (
            <span key={a.id}>{i > 0 && ', '}<Link asChild><RouterLink to={aktorSti(a.id)}>{a.navn}</RouterLink></Link></span>
          ))}
        </Paragraph>
      )}
      {v.forslag.length > 0 && (
        <Paragraph data-size="sm" style={{ margin: 0 }}>
          Etterfølger foreslått:{' '}
          {v.forslag.map((a, i) => (
            <span key={a.id}>
              {i > 0 && ', '}
              <Link asChild><RouterLink to={aktorSti(a.id)}>{a.navn}</RouterLink></Link>{' '}
              (<Link asChild><RouterLink to={ETTERFOLGERFORSLAG_LENKE}>{a.status === 'faglig_vurdert' ? 'faglig vurdert, ikke godkjent' : 'forslag'}</RouterLink></Link>)
            </span>
          ))}
        </Paragraph>
      )}
    </div>
  );
}

import { Alert, Heading, Paragraph, Tag, ToggleGroup } from '@digdir/designsystemet-react';
import { useSearchParams } from 'react-router';
import type { LeddMerkeDto, Spor } from '../api/types';
import { SPORENE, SPOR_BANNER, SPOR_NAVN, leddMerkeVisning, medSpor, tolkSpor } from './spor';

/**
 * [Ny, KI-sporet PR 2, prosjekteierens avgjørelser 2026-12-07, docs/09 §62] Bryteren, banneret og merket for de to sporene. Sporet står i URL-en
 * (`?spor=kvalitetssikret`; uten parameter er det KI-sporet), så en lenke viser samme spor og ingen side har sin egen tilstand.
 */

/** Sporet i URL-en, og en funksjon som bytter det uten å røre resten av spørringen. */
export function useSpor(): [Spor, (s: Spor) => void] {
  const [sok, setSok] = useSearchParams();
  return [tolkSpor(sok.get('spor')), (s: Spor) => setSok(medSpor(sok, s))];
}

/**
 * Banneret med bryteren. Det står klistret øverst i innholdspanelet (`position: sticky`), så det er synlig hele tiden mens siden rulles (AK 4).
 * KI-sporet er `warning`: innholdet er ikke kvalitetssikret. «Kvalitetssikret» er `info`: det er en avgrensning, ikke en advarsel.
 */
export function SporBanner({ spor, onChange }: { spor: Spor; onChange: (s: Spor) => void }) {
  const b = SPOR_BANNER[spor];
  return (
    <div style={{ position: 'sticky', top: 0, zIndex: 2, marginBottom: '0.75rem', background: 'var(--ds-color-neutral-background-default)', paddingBottom: '0.25rem' }}>
      <Alert data-color={spor === 'ki' ? 'warning' : 'info'} data-size="sm" role="status" aria-live="polite">
        <div style={{ display: 'flex', gap: '1rem', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap' }}>
          <div style={{ minWidth: '18rem', flex: 1 }}>
            <Heading level={2} data-size="2xs" style={{ margin: 0 }}>{b.tittel}</Heading>
            <Paragraph data-size="sm" style={{ margin: 0 }}>{b.tekst}</Paragraph>
          </div>
          <ToggleGroup value={spor} onChange={(v) => onChange(tolkSpor(v))} data-size="sm" data-toggle-group="Spor" aria-label="Velg spor">
            {SPORENE.map((s) => <ToggleGroup.Item key={s} value={s}>{SPOR_NAVN[s]}</ToggleGroup.Item>)}
          </ToggleGroup>
        </div>
      </Alert>
    </div>
  );
}

/** Merket for ett ledd: status, regelen (i `title`) og presisjonen eller «ikke målt» (AK 2). Uten merke vises ingenting (ingen gjettet status). */
export function LeddMerkeTag({ merke }: { merke: LeddMerkeDto | undefined }) {
  if (!merke) return null;
  const v = leddMerkeVisning(merke);
  return <Tag data-size="sm" data-color={v.farge} title={v.title}>{v.tekst}</Tag>;
}

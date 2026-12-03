import type { TjenesteDto } from '../api/types';

/**
 * Barnehagedemoen PR 2 (docs/17 §5.6 punkt 3): eierkolonnen for en tjeneste. En master har ingen eier; den gjelder et forvaltningsnivå i
 * KL-FORVALTNINGSNIVA. En tom celle ville blitt lest som manglende data, og «Delt / nasjonal» som en virksomhet.
 */
export function visTjenesteEier(
  t: Pick<TjenesteDto, 'tjenestenivaa' | 'gjelderForvaltningsniva' | 'virksomhetId'>,
  visEier: (virksomhetId: string | null | undefined) => string,
): string {
  return t.tjenestenivaa === 'master' ? `Samlenivå: ${t.gjelderForvaltningsniva ?? '—'}` : visEier(t.virksomhetId);
}

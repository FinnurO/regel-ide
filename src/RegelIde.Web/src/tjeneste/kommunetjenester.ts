import type { LokalVariasjonNiva, TjenesteAvvikDto } from '../api/types';

/**
 * [Ny, kommunale mastertjenester 2026-12-24, docs/41] Tekstene for kommunemasterne, felles for mastersiden og kommunesiden. Samme ord som
 * nettsiden (nettside/kommunetjenester/).
 */
export const NIVA_TEKST: Record<LokalVariasjonNiva, string> = {
  nasjonalt_lik: 'Lik i hele landet',
  lokalt_skjonn: 'Lokalt skjønn',
  lokal_forskrift_mulig: 'Kan ha lokal forskrift',
  lokal_forskrift_pakrevd: 'Skal ha lokal forskrift',
};

export const AVVIK_TEKST: Record<TjenesteAvvikDto['type'], string> = {
  lokal_forskrift: 'Lokal forskrift',
  egne_vilkar: 'Egne vilkår',
  egenbetaling: 'Egenbetaling',
  utfort_av_vertskommune: 'Utført av vertskommune',
  annet: 'Annet',
};

export const MYNDIGHETSKILDE_TEKST: Record<string, string> = {
  lov_direkte: 'Lagt til kommunen i loven',
  forskrift_tillagt: 'Lagt til kommunen i forskrift',
  delegert_statlig: 'Delegert fra staten',
};

/** Pliktart som merke: «Lovpålagt», «Kompetanse» (kommunen velger) eller «Ikke lovpålagt» (kommunens eget tilbud). */
export function pliktartTekst(pliktart: string | null, lovpalagt: boolean | null): string {
  if (pliktart === 'tillegg' || (lovpalagt === false && pliktart !== 'kompetanse')) return 'Ikke lovpålagt';
  if (pliktart === 'kompetanse') return 'Kompetanse (kommunen velger)';
  if (lovpalagt) return 'Lovpålagt';
  return 'Ikke vurdert';
}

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

/**
 * [Ny, byggesaken 2026-12-25, docs/42] Ordene per gruppe (kommunene, fylkeskommunene, statsforvalterne). For fylkeskommunene og statsforvalterne
 * er variasjonen regional, og nivåene heter «Regionalt skjønn», «Kan ha regional forskrift» og «Skal ha regional forskrift» (som nettsiden).
 */
export interface Gruppeord { flertall: string; overskrift: string; enhet: string; egne: string; myndighet: string }

export const GRUPPER: Record<string, Gruppeord> = {
  kommune: { flertall: 'kommunene', overskrift: 'Kommunene', enhet: 'Kommune', egne: 'Kommunens tjenester', myndighet: 'kommunen' },
  fylkeskommune: { flertall: 'fylkeskommunene', overskrift: 'Fylkeskommunene', enhet: 'Fylkeskommune', egne: 'Fylkeskommunens tjenester', myndighet: 'fylkeskommunen' },
  statsforvalter: { flertall: 'statsforvalterne', overskrift: 'Statsforvalterne', enhet: 'Embete', egne: 'Statsforvalterens tjenester', myndighet: 'statsforvalteren' },
};

/** Gruppen for et forvaltningsnivå, eller null når nivået ikke har felles mastere. */
export function gruppeFor(forvaltningsniva: string | null | undefined): Gruppeord | null {
  return (forvaltningsniva && GRUPPER[forvaltningsniva]) || null;
}

const NIVA_REGIONAL: Record<LokalVariasjonNiva, string> = {
  nasjonalt_lik: 'Lik i hele landet',
  lokalt_skjonn: 'Regionalt skjønn',
  lokal_forskrift_mulig: 'Kan ha regional forskrift',
  lokal_forskrift_pakrevd: 'Skal ha regional forskrift',
};

/** Variasjonsnivået med ordet for gruppen (lokalt for kommunene, regionalt for fylkeskommunene og statsforvalterne). */
export function nivaTekst(niva: LokalVariasjonNiva, forvaltningsniva?: string | null): string {
  return forvaltningsniva === 'fylkeskommune' || forvaltningsniva === 'statsforvalter' ? NIVA_REGIONAL[niva] : NIVA_TEKST[niva];
}

/** Myndighetskilden med myndigheten for gruppen («Lagt til fylkeskommunen i loven»). */
export function myndighetskildeTekst(kilde: string, forvaltningsniva?: string | null): string {
  const m = gruppeFor(forvaltningsniva)?.myndighet ?? 'kommunen';
  return { lov_direkte: `Lagt til ${m} i loven`, forskrift_tillagt: `Lagt til ${m} i forskrift`, delegert_statlig: 'Delegert fra staten' }[kilde] ?? kilde;
}

/** Pliktart som merke: «Lovpålagt», «Kompetanse» (myndigheten velger) eller «Ikke lovpålagt» (eget tilbud). */
export function pliktartTekst(pliktart: string | null, lovpalagt: boolean | null, forvaltningsniva?: string | null): string {
  if (pliktart === 'tillegg' || (lovpalagt === false && pliktart !== 'kompetanse')) return 'Ikke lovpålagt';
  if (pliktart === 'kompetanse') return `Kompetanse (${gruppeFor(forvaltningsniva)?.myndighet ?? 'kommunen'} velger)`;
  if (lovpalagt) return 'Lovpålagt';
  return 'Ikke vurdert';
}

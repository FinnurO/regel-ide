import type { LeddMerkeDto, PresisjonMalingDto, Spor } from '../api/types';

/**
 * [Ny, KI-sporet PR 2, prosjekteierens avgjørelser 2026-12-07, docs/09 §62] Én modell, to linser. Reglene og tekstene for sporene står her, i en
 * ren modul (vitest), så ingen side lager sin egen variant:
 * - KI-sporet er standard og viser også maskinelle forslag, tydelig merket «maskinelt laget, ikke kvalitetssikret», med målt presisjon per regel.
 * - «Kvalitetssikret» viser bare det et menneske har godkjent eller vurdert faglig (API-et filtrerer, docs/33 §4.6).
 * - Presisjonen kommer fra presisjonsregisteret (data/fasit/presisjon.json) via API-et. En regel uten måling er «ikke målt», aldri et tall.
 */

export const SPOR_STANDARD: Spor = 'ki';
export const SPORENE: Spor[] = ['ki', 'kvalitetssikret'];

/** `?spor=` i URL-en. Tomt eller ukjent gir standard (KI-sporet, avgjørelse 3); det er ikke en gjetning, men den avgjorte standarden. */
export function tolkSpor(verdi: string | null | undefined): Spor {
  return verdi === 'kvalitetssikret' ? 'kvalitetssikret' : SPOR_STANDARD;
}

export const SPOR_NAVN: Record<Spor, string> = { ki: 'KI-sporet', kvalitetssikret: 'Kvalitetssikret' };

/** Banneret som står øverst så lenge siden vises (AK 4). */
export const SPOR_BANNER: Record<Spor, { tittel: string; tekst: string }> = {
  ki: {
    tittel: 'KI-sporet: maskinelt laget, ikke kvalitetssikret',
    tekst: 'Du ser også forslag som ingen har godkjent. Hvert ledd viser regelen som laget det og den målte presisjonen, eller «ikke målt».',
  },
  kvalitetssikret: {
    tittel: 'Kvalitetssikret: bare det et menneske har godkjent eller vurdert faglig',
    tekst: 'Maskinelle forslag er tatt ut. Det som mangler, står som hull. Slå over til KI-sporet for å se forslagene.',
  },
};

const tall = (x: number, desimaler = 2) => x.toFixed(desimaler).replace('.', ',');

/** Er målingen gjort mot strukturfasiten (treff mot en KI-annotert fasit for andre lover), ikke av en jurist på et utvalg? */
export function erMaltMotFasit(m: PresisjonMalingDto): boolean {
  return /maling-(monster|ki)\.md$/.test(m.kilde) || (m.utvalg ?? '').includes('strukturfasiten');
}

/** «0,91 (0,80–0,97), n=46, 2026-12-03», med «, mot fasit» når målingen ikke er en juristmåling. */
export function formaterPresisjon(m: PresisjonMalingDto): string {
  const intervall = m.wilsonLav != null && m.wilsonHoy != null ? ` (${tall(m.wilsonLav)}–${tall(m.wilsonHoy)})` : '';
  return `${tall(m.presisjon)}${intervall}, n=${m.n}, ${m.dato}${erMaltMotFasit(m) ? ', mot fasit' : ''}`;
}

export interface MerkeVisning {
  tekst: string;
  farge: 'info' | 'warning' | 'neutral';
  title: string;
}

/** Statusdelen av merket. Teksten for fasiten er den låste fra docs/09 §46. */
function statusTekst(m: LeddMerkeDto): string {
  switch (m.godkjenning) {
    case 'godkjent': return 'Godkjent';
    case 'faglig_vurdert':
      return m.kilde?.startsWith('fasit:') ? 'Fra fasiten, faglig vurdert, ikke uavhengig kontrollert' : 'Faglig vurdert';
    case 'manuelt_foreslatt': return 'Manuelt forslag';
    case 'avvist': return 'Avvist';
    case 'maskinelt_foreslatt': return 'KI-forslag';
    default: return 'Ikke vurdert';
  }
}

/**
 * Merket for ett ledd (AK 2): status, regelen og presisjonen. Et godkjent ledd viser bare «Godkjent» (et menneske har kontrollert det; regelens
 * presisjon sier ikke noe mer). Et maskinelt ledd som ikke er godkjent, viser presisjonen eller «ikke målt». Et manuelt ledd har ingen regel.
 * Fargene følger docs/09 §35 (forslag og ventende `info`) og §59 (et synlig hull, her en manglende måling, `warning`). Godkjent er `neutral`.
 */
export function leddMerkeVisning(m: LeddMerkeDto): MerkeVisning {
  const status = statusTekst(m);
  const kilde = m.kilde ? `Kilde: ${m.kilde}.` : 'Kilden er ikke registrert.';
  if (m.godkjenning === 'godkjent') {
    return { tekst: status, farge: 'neutral', title: `Godkjent av et menneske. ${kilde}` };
  }
  if (!m.maskinelt) {
    return { tekst: status, farge: 'info', title: `Registrert av et menneske, ikke godkjent ennå. ${kilde}` };
  }
  const regel = m.regel;
  const maling = regel?.maling ?? null;
  const linjer = [
    regel ? `Regel: ${regel.navn} (${regel.id}).` : 'Regelen har ingen post i presisjonsregisteret.',
    maling
      ? `Målt: ${maling.riktige} av ${maling.n} riktige, ${formaterPresisjon(maling)} (Wilson 95 %). Utvalg: ${maling.utvalg ?? 'ikke oppgitt'}. Kilde: ${maling.kilde}${maling.sak ? `, ${maling.sak}` : ''}.`
      : 'Presisjonen er ikke målt. Det står ikke et anslag i stedet.',
    regel?.merknad ?? '',
    kilde,
  ].filter(Boolean);
  return {
    tekst: `${status}, ${maling ? formaterPresisjon(maling) : 'ikke målt'}`,
    farge: maling ? 'info' : 'warning',
    title: linjer.join('\n'),
  };
}

/** Lenken til samme side i det andre sporet: endrer bare `spor`, resten av spørringen står. */
export function medSpor(sok: URLSearchParams, spor: Spor): URLSearchParams {
  const ny = new URLSearchParams(sok);
  if (spor === SPOR_STANDARD) ny.delete('spor');
  else ny.set('spor', spor);
  return ny;
}

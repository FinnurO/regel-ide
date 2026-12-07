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
    // [ENDRET, Johanns svar 2026-12-07 (3)] Banneret sier også hvem som har målt: KI, ikke jurister.
    tekst: 'Du ser også forslag som ingen har godkjent. Hvert ledd viser regelen som laget det og den målte presisjonen, eller «ikke målt». '
      + 'Målingene er gjort av KI (en KI-jurist eller mot en KI-laget fasit), ikke av jurister.',
  },
  kvalitetssikret: {
    tittel: 'Kvalitetssikret: bare det et menneske har godkjent eller vurdert faglig',
    tekst: 'Maskinelle forslag og KI-laget fasit er tatt ut. Det som mangler, står som hull. Slå over til KI-sporet for å se forslagene.',
  },
};

const tall = (x: number, desimaler = 2) => x.toFixed(desimaler).replace('.', ',');

/**
 * [ENDRET, Johanns svar 2026-12-07 (3)] Hvem som har målt, etter `malt_av` i registeret: «målt av KI-jurist» (juristagenten på et utvalg) eller
 * «målt mot KI-fasit» (treff mot den KI-annoterte strukturfasiten). Feltet settes i registeret, ikke gjettes ut fra kilden her.
 */
export const MALT_AV_TEKST: Record<string, string> = { 'ki-jurist': 'målt av KI-jurist', 'ki-fasit': 'målt mot KI-fasit' };

/** «0,91 (0,80–0,97), n=46, målt av KI-jurist 2026-12-03». En ukjent `maltAv` gir bare «målt» (ingen gjettet måler). */
export function formaterPresisjon(m: PresisjonMalingDto): string {
  const intervall = m.wilsonLav != null && m.wilsonHoy != null ? ` (${tall(m.wilsonLav)}–${tall(m.wilsonHoy)})` : '';
  return `${tall(m.presisjon)}${intervall}, n=${m.n}, ${MALT_AV_TEKST[m.maltAv] ?? 'målt'} ${m.dato}`;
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
      ? `Målt: ${maling.riktige} av ${maling.n} riktige, ${formaterPresisjon(maling)} (Wilson 95 %). Ingen menneskelig jurist har målt. Utvalg: ${maling.utvalg ?? 'ikke oppgitt'}. Kilde: ${maling.kilde}${maling.sak ? `, ${maling.sak}` : ''}.`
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

/**
 * [Ny, KI-aktørsveipet, prosjekteierens avgjørelse 2026-12-07] Hører aktøren til sporet? I KI-sporet alltid. I «Kvalitetssikret» bare når merket ikke
 * sier at den er utenfor (en aktør uten merke er registrert før godkjenningen fantes og regnes som gjeldende, samme regel som noder i docs/33 §4.6).
 */
export function aktorISporet(merke: LeddMerkeDto | null | undefined, spor: Spor): boolean {
  // [ENDRET, avgjørelsen på #542] En avvist aktør (et maskinelt forslag sveipet har trukket tilbake, eller et menneske har avvist) vises aldri,
  // i noen av sporene (docs/33 §4.6: «Avvist vises aldri»).
  if (merke?.godkjenning === 'avvist') return false;
  return spor === 'ki' || merke?.kvalitetssikret !== false;
}

/** Skal aktørens merke vises? Bare når aktøren ikke er kvalitetssikret: 570 «Godkjent»-merker i lista ville vært støy uten opplysning. */
export function visAktorMerke(merke: LeddMerkeDto | null | undefined): merke is LeddMerkeDto {
  return !!merke && !merke.kvalitetssikret;
}

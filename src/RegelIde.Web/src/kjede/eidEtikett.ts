/**
 * [Ny, barnehagedemoen PR 4] «§ 16 første ledd» fra selve eId-en (ELI-stien «…/nor/§16/ledd-1/punkt-2»), for hjemlene i kjeden.
 *
 * Kjeden henter ikke nodene for 20 rettskilder bare for å vise etiketter, så {@link paragrafEtikett} (som klatrer i nodene) kan ikke brukes.
 * Feilen docs/09 §18 advarer mot — å lese leddets nummer som paragrafnummer — kan ikke skje her: paragrafen leses fra §-segmentet og leddet
 * fra «ledd-N»-segmentet, hver for seg. Gjenkjennes ikke stien, returneres `undefined`, og kalleren viser rå eId (ingen gjettet etikett).
 */
const ORDENSTALL = ['', 'første', 'andre', 'tredje', 'fjerde', 'femte', 'sjette', 'sjuende', 'åttende', 'niende', 'tiende'];

export function eidEtikett(eid: string): string | undefined {
  const m = /\/§([^/]+)(?:\/ledd-(\d+))?(?:\/punkt-(\d+))?$/.exec(eid);
  if (!m) return undefined;
  const [, paragraf, ledd, punkt] = m;
  const p = `§ ${paragraf.replace(/^(\d+(?:-\d+)?)([a-z])$/, '$1 $2')}`;
  const l = ledd ? ` ${ORDENSTALL[Number(ledd)] ? `${ORDENSTALL[Number(ledd)]} ledd` : `ledd ${ledd}`}` : '';
  const n = punkt ? ` nr. ${punkt}` : '';
  return `${p}${l}${n}`;
}

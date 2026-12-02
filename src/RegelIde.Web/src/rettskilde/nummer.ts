/**
 * [Ny, issue #508 AK5, juristrunden J4, prosjekteierens avgjørelse 2026-11-27] Hvordan et ledd, underledd og punkt vises: slik loven
 * siterer det, når det kan leses av teksten, og ellers bare den trykte etiketten. Ren modul (docs/09 §17), testet i `nummer.test.ts`.
 *
 * <p><b>Bakgrunnen.</b> Før #508 var `nummer` alltid løpenummeret: punkt f i GDPR art. 6 nr. 1 het «6», og visningen kunne bare si
 * «punkt 6» med en fotnote om at merket var vår posisjon. Nå er `nummer` den trykte etiketten, og `nummerKilde` sier hva den er
 * (`bokstav`, `tall`, `romertall`, `trykt`) eller at den ikke er trykt (`strek`, `lopenummer`). Et løpenummer vises aldri som «bokstav»
 * eller «nr.» (J4).</p>
 *
 * <p><b>Nummererte ledd.</b> Paragrafens `siteringsform` kommer fra API-et (RegelIde.Data.Siteringsform): «nr» (ferieloven § 5 siterer
 * seg selv «nr. 4 annet ledd»), «ledd» («sjette ledd»), eller null, og da vises bare etiketten «(6)». Dokumentets art avgjør ikke.</p>
 */

export type Nummerkilde = 'bokstav' | 'tall' | 'romertall' | 'trykt' | 'strek' | 'lopenummer';

/** Det minste en node må ha her. `nummerKilde` mangler (undefined) på eldre data og i noen tester: da vises det som før #508. */
export interface NummerNode {
  nodeType: string;
  nummer: string | null;
  nummerKilde?: string | null;
}

export function erTrykt(kilde: string | null | undefined): boolean {
  return kilde === 'bokstav' || kilde === 'tall' || kilde === 'romertall' || kilde === 'trykt';
}

const ORDENSTALL = ['', 'første', 'andre', 'tredje', 'fjerde', 'femte', 'sjette', 'sjuende', 'åttende', 'niende', 'tiende'];

/** «sjette» for 6; undefined over tiende (en bestemmelse med elleve ledd finnes knapt, og en lengre tabell er ikke verdt det). */
export function ordenstall(n: string | number | null | undefined): string | undefined {
  const tall = Number(n);
  return Number.isInteger(tall) && tall >= 1 && tall < ORDENSTALL.length ? ORDENSTALL[tall] : undefined;
}

/**
 * Listemerket i en punktliste. `trykt` er false når merket er vår posisjon og ikke lovens (strek, løpenummer, eldre data), så visningen
 * kan si det.
 */
export function punktmerke(node: NummerNode): { merke: string; trykt: boolean } {
  const nummer = node.nummer ?? '';
  switch (node.nummerKilde) {
    case 'bokstav':
    case 'romertall':
      return { merke: `${nummer})`, trykt: true };
    case 'tall':
      return { merke: `${nummer}.`, trykt: true };
    case 'trykt':
      return { merke: nummer, trykt: true };
    case 'strek':
      return { merke: '–', trykt: false };
    default:
      return { merke: nummer, trykt: false };
  }
}

/**
 * Leddets del av etiketten («sjette ledd», «nr. 6», «(6)»).
 * @param siteringsform paragrafens siteringsform fra API-et.
 * @param paragrafHarTrykteLedd om paragrafen har minst ett ledd med trykt nummer; da er et ledd uten trykt nummer ikke «N-te ledd».
 */
export function leddSitat(ledd: NummerNode, siteringsform: string | null | undefined, paragrafHarTrykteLedd: boolean): string {
  if (!ledd.nummer) return '';
  if (erTrykt(ledd.nummerKilde)) {
    if (siteringsform === 'ledd') {
      const ord = ordenstall(ledd.nummer);
      return ord ? `${ord} ledd` : `ledd ${ledd.nummer}`;
    }
    if (siteringsform === 'nr') return `nr. ${ledd.nummer}`;
    return `(${ledd.nummer})`;
  }
  if (paragrafHarTrykteLedd) return 'utrykt ledd';
  const ord = ordenstall(ledd.nummer);
  return ord ? `${ord} ledd` : `ledd ${ledd.nummer}`;
}

/** Underleddets del («annet ledd»): N er underleddets plass i det nummererte leddet, der første ledd er leddet selv. */
export function underleddSitat(underledd: NummerNode): string {
  const ord = ordenstall(underledd.nummer);
  return ord ? `${ord} ledd` : `ledd ${underledd.nummer ?? ''}`.trim();
}

/**
 * Punktets del («bokstav f», «nr. 1», «i)», «første strekpunkt», «punkt 3 (utrykt nummer)»).
 * @param forelder punktets forelder; romertall under en bokstav blir «bokstav a) i)» (290 forekomster i korpuset mot 27 for «bokstav a
 * punkt i», docs/35 §3.3), og da skriver kalleren forelderens del først.
 */
export function punktSitat(punkt: NummerNode): string {
  const nummer = punkt.nummer ?? '';
  switch (punkt.nummerKilde) {
    case 'bokstav':
      return `bokstav ${nummer}`;
    case 'tall':
      return `nr. ${nummer}`;
    case 'romertall':
      return `${nummer})`;
    case 'trykt':
      return nummer;
    case 'strek': {
      const ord = ordenstall(nummer);
      return ord ? `${ord} strekpunkt` : `strekpunkt ${nummer}`;
    }
    case 'lopenummer':
      return `punkt ${nummer} (utrykt nummer)`;
    default:
      return `punkt ${nummer}`;
  }
}

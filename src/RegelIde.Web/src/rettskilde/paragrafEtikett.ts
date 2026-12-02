import type { RettskildeNodeDto } from '../api/types';
import { erTrykt, leddSitat, punktSitat, underleddSitat } from './nummer';

/**
 * [Ny, nemnd/sekretariat-runden, 2026-09-09] «§ 36 sjette ledd» for en eId som peker på et LEDD
 * eller PUNKT.
 *
 * Hvorfor denne finnes ved siden av {@link eidVisningstekst}: den bruker nodens EGET `nummer`, og et
 * ledds nummer er leddnummeret. For konkurranseloven § 36 sjette ledd ga den derfor «§ 6» — feil
 * paragraf, og verre enn å vise rå eId, siden den ser riktig ut. Her klatres det opp til
 * paragrafnoden via `parentNodeId` før nummeret leses.
 *
 * Returnerer `undefined` når nodene ikke er hentet ennå, eller når det ikke finnes noen paragrafnode
 * over noden — ingen gjettet etikett. Kalleren viser da rå eId (samme mønster som resten av appen).
 */
export function paragrafEtikett(
  noder: RettskildeNodeDto[] | undefined,
  eid: string,
): { tekst: string; overskrift: string | null } | undefined {
  const node = noder?.find((n) => n.eid === eid);
  if (!noder || !node) return undefined;

  let paragraf = node;
  const besokt = new Set<string>();
  while (paragraf.nodeType !== 'paragraf' && paragraf.parentNodeId && !besokt.has(paragraf.id)) {
    besokt.add(paragraf.id);
    const forelder = noder.find((n) => n.id === paragraf.parentNodeId);
    if (!forelder) break;
    paragraf = forelder;
  }
  if (paragraf.nodeType !== 'paragraf' || !paragraf.nummer) return undefined;

  // Lovdata-importen legger «§» inn i paragrafnodens nummer («§ 36»), men ikke i leddets («6»).
  // [ENDRET, #508] Bare et nummer får «§» foran; en artikkel («Artikkel 6», GDPR-teksten) ga før «§ Artikkel 6».
  const paragrafnummer = /^\d/.test(paragraf.nummer) ? `§ ${paragraf.nummer}` : paragraf.nummer;
  return {
    tekst: `${paragrafnummer}${stiDel(noder, paragraf, node)}`,
    overskrift: paragraf.overskrift ?? null,
  };
}

/**
 * [ENDRET, issue #508 AK5, juristrunden J4] Etiketten bygges av hele stien fra paragrafen ned til noden, slik loven siterer den:
 * «§ 5 nr. 4 annet ledd» (ferieloven), «art. 6 (1) bokstav f», «§ 3 første ledd bokstav a) i)». Før #508 ble bare nodens egen del
 * skrevet («§ 36 punkt 2»), og punktets nummer var posisjonen. Reglene for hver del står i `nummer.ts`.
 */
function stiDel(noder: RettskildeNodeDto[], paragraf: RettskildeNodeDto, node: RettskildeNodeDto): string {
  const sti: RettskildeNodeDto[] = [];
  let n: RettskildeNodeDto | undefined = node;
  const besokt = new Set<string>();
  while (n && n.id !== paragraf.id && !besokt.has(n.id)) {
    besokt.add(n.id);
    sti.unshift(n);
    n = noder.find((x) => x.id === n!.parentNodeId);
  }
  const paragrafHarTrykteLedd = noder.some((x) => x.parentNodeId === paragraf.id && x.nodeType === 'ledd' && erTrykt(x.nummerKilde));
  let tekst = '';
  let forrige: RettskildeNodeDto | undefined;
  for (const del of sti) {
    if (del.nodeType === 'ledd') {
      const sitat = leddSitat(del, paragraf.siteringsform, paragrafHarTrykteLedd);
      if (sitat) tekst += ` ${sitat}`;
    } else if (del.nodeType === 'underledd') {
      tekst += ` ${underleddSitat(del)}`;
    } else if (del.nodeType === 'punkt') {
      // Romertall under en bokstav siteres «bokstav a) i)» (docs/35 §3.3).
      if (del.nummerKilde === 'romertall' && forrige?.nodeType === 'punkt' && forrige.nummerKilde === 'bokstav') tekst += ')';
      tekst += ` ${punktSitat(del)}`;
    } else if (del.nodeType === 'avslutning') {
      tekst += avslutningDel(del);
    }
    forrige = del;
  }
  return tekst;
}

/**
 * [Ny, avslutningsnode-runden, 2026-10-09, issue #361] En avslutningsnode (teksten etter en punktliste) har ikke noe eget nummer. Etiketten
 * er forelderens («§ 10-2 andre ledd») + «, tekst etter punktene», så den ikke kan forveksles med leddet selv. Ved flere avslutninger i
 * samme ledd nummereres de som i eId-en («avslutning-2» → «(2)»). [ENDRET, #508] Forelderens del skrives nå av stien over.
 */
function avslutningDel(node: RettskildeNodeDto): string {
  const lopenummer = /\/avslutning-(\d+)$/.exec(node.eid)?.[1];
  return `, tekst etter punktene${lopenummer ? ` (${lopenummer})` : ''}`;
}

/**
 * Tester for paragrafetiketten. Feilen som motiverte den (2026-09-09): en hjemmel som peker på
 * konkurranseloven § 36 SJETTE LEDD ble vist som «§ 6», fordi leddnodens eget `nummer` er
 * leddnummeret. En etikett som viser feil paragraf er verre enn en rå eId — den ser riktig ut.
 */
import { describe, expect, it } from 'vitest';
import type { RettskildeNodeDto } from '../api/types';
import { paragrafEtikett } from './paragrafEtikett';

const BASE = 'https://lovdata.no/eli/lov/2004/03/05/12/nor';

/** Bare feltene funksjonen leser — resten av DTO-en er irrelevant her. */
function node(p: Partial<RettskildeNodeDto>): RettskildeNodeDto {
  return {
    id: p.id!,
    eid: p.eid!,
    nodeType: p.nodeType!,
    nummer: p.nummer ?? null,
    overskrift: p.overskrift ?? null,
    parentNodeId: p.parentNodeId ?? null,
    nummerKilde: p.nummerKilde,
    siteringsform: p.siteringsform,
  } as RettskildeNodeDto;
}

const paragraf36 = node({
  id: 'p36', eid: `${BASE}/§36`, nodeType: 'paragraf', nummer: '§ 36',
  overskrift: 'Konkurranseklagenemndas organisasjon, avgjørelser og vedtak',
});
const ledd6 = node({ id: 'l6', eid: `${BASE}/§36/ledd-6`, nodeType: 'ledd', nummer: '6', parentNodeId: 'p36' });
const punkt2 = node({ id: 'pt2', eid: `${BASE}/§36/ledd-6/punkt-2`, nodeType: 'punkt', nummer: '2', parentNodeId: 'l6' });
const noder = [paragraf36, ledd6, punkt2];

// [Ny, #361] Avslutningsnoder (teksten etter en punktliste) under ledd 6 og direkte under paragrafen.
const avslutning = node({ id: 'a1', eid: `${BASE}/§36/ledd-6/avslutning`, nodeType: 'avslutning', parentNodeId: 'l6' });
const avslutning2 = node({ id: 'a2', eid: `${BASE}/§36/ledd-6/avslutning-2`, nodeType: 'avslutning', parentNodeId: 'l6' });
const paragrafAvslutning = node({ id: 'a3', eid: `${BASE}/§36/avslutning`, nodeType: 'avslutning', parentNodeId: 'p36' });

describe('paragrafEtikett', () => {
  it('[#361] viser forelderens ledd + «tekst etter punktene» for en avslutningsnode, aldri bare paragrafen', () => {
    const alle = [...noder, avslutning, avslutning2, paragrafAvslutning];
    expect(paragrafEtikett(alle, avslutning.eid)?.tekst).toBe('§ 36 sjette ledd, tekst etter punktene');
    expect(paragrafEtikett(alle, avslutning2.eid)?.tekst).toBe('§ 36 sjette ledd, tekst etter punktene (2)');
    expect(paragrafEtikett(alle, paragrafAvslutning.eid)?.tekst).toBe('§ 36, tekst etter punktene');
  });

  it('klatrer opp til paragrafen for et ledd, ikke leddets eget nummer', () => {
    expect(paragrafEtikett(noder, `${BASE}/§36/ledd-6`)?.tekst).toBe('§ 36 sjette ledd');
  });

  it('tar med paragrafens overskrift separat', () => {
    expect(paragrafEtikett(noder, `${BASE}/§36/ledd-6`)?.overskrift)
      .toBe('Konkurranseklagenemndas organisasjon, avgjørelser og vedtak');
  });

  it('klatrer to nivåer for et punkt, og tar med leddet (#508: hele stien, slik loven siterer)', () => {
    expect(paragrafEtikett(noder, `${BASE}/§36/ledd-6/punkt-2`)?.tekst).toBe('§ 36 sjette ledd punkt 2');
  });

  it('viser paragrafen alene når eId-en peker på paragrafnoden selv', () => {
    expect(paragrafEtikett(noder, `${BASE}/§36`)?.tekst).toBe('§ 36');
  });

  it('legger på § når importen ikke har gjort det', () => {
    const uten = [node({ id: 'p7', eid: `${BASE}/§7a`, nodeType: 'paragraf', nummer: '7a' })];
    expect(paragrafEtikett(uten, `${BASE}/§7a`)?.tekst).toBe('§ 7a');
  });

  it('skriver «ledd 11» i stedet for et ordenstall over tiende', () => {
    const l11 = node({ id: 'l11', eid: `${BASE}/§36/ledd-11`, nodeType: 'ledd', nummer: '11', parentNodeId: 'p36' });
    expect(paragrafEtikett([paragraf36, l11], `${BASE}/§36/ledd-11`)?.tekst).toBe('§ 36 ledd 11');
  });

  it('gir undefined når nodene ikke er hentet — ingen gjettet etikett', () => {
    expect(paragrafEtikett(undefined, `${BASE}/§36/ledd-6`)).toBeUndefined();
  });

  it('gir undefined for en ukjent eId', () => {
    expect(paragrafEtikett(noder, `${BASE}/§99/ledd-1`)).toBeUndefined();
  });

  it('gir undefined når det ikke finnes en paragrafnode over noden', () => {
    const løs = [node({ id: 'l1', eid: `${BASE}/§1/ledd-1`, nodeType: 'ledd', nummer: '1' })];
    expect(paragrafEtikett(løs, `${BASE}/§1/ledd-1`)).toBeUndefined();
  });

  it('stopper på en sirkulær forelderkjede i stedet for å henge', () => {
    const a = node({ id: 'a', eid: `${BASE}/§2/ledd-1`, nodeType: 'ledd', nummer: '1', parentNodeId: 'b' });
    const b = node({ id: 'b', eid: `${BASE}/§2/ledd-2`, nodeType: 'ledd', nummer: '2', parentNodeId: 'a' });
    expect(paragrafEtikett([a, b], `${BASE}/§2/ledd-1`)).toBeUndefined();
  });

  // ---------- [Ny, issue #508] Trykt nummer og siteringsform ----------
  const GDPR = 'https://lovdata.no/eli/lov/2018/06/15/38/nor';
  const a6 = node({ id: 'a6', eid: `${GDPR}/a6`, nodeType: 'paragraf', nummer: 'Artikkel 6' });
  const nr1 = node({ id: 'n1', eid: `${GDPR}/a6/ledd-1`, nodeType: 'ledd', nummer: '1', nummerKilde: 'tall', parentNodeId: 'a6' });
  const f = node({ id: 'f', eid: `${GDPR}/a6/ledd-1/punkt-6`, nodeType: 'punkt', nummer: 'f', nummerKilde: 'bokstav', parentNodeId: 'n1' });
  const u2 = node({ id: 'u2', eid: `${GDPR}/a6/ledd-1/underledd-2`, nodeType: 'underledd', nummer: '2', nummerKilde: 'lopenummer', parentNodeId: 'n1' });

  it('[#508] uten siteringsform vises bare etiketten (6), aldri et gjettet «sjette ledd»', () => {
    expect(paragrafEtikett([a6, nr1, f], f.eid)?.tekst).toBe('Artikkel 6 (1) bokstav f');
  });

  it('[#508] siteringsform nr gir «nr. 1 bokstav f», og underleddet «nr. 1 andre ledd»', () => {
    const a6nr = { ...a6, siteringsform: 'nr' };
    expect(paragrafEtikett([a6nr, nr1, f, u2], f.eid)?.tekst).toBe('Artikkel 6 nr. 1 bokstav f');
    expect(paragrafEtikett([a6nr, nr1, f, u2], u2.eid)?.tekst).toBe('Artikkel 6 nr. 1 andre ledd');
  });

  it('[#508] siteringsform ledd gir ordenstall, og et utrykt ledd i en paragraf med trykte ledd kalles utrykt', () => {
    const p = node({ id: 'p', eid: `${BASE}/§10-5`, nodeType: 'paragraf', nummer: '§ 10-5', siteringsform: 'ledd' });
    const l5 = node({ id: 'l5', eid: `${BASE}/§10-5/ledd-5`, nodeType: 'ledd', nummer: '5', nummerKilde: 'lopenummer', parentNodeId: 'p' });
    const l7 = node({ id: 'l7', eid: `${BASE}/§10-5/ledd-7`, nodeType: 'ledd', nummer: '6', nummerKilde: 'tall', parentNodeId: 'p' });
    expect(paragrafEtikett([p, l5, l7], l7.eid)?.tekst).toBe('§ 10-5 sjette ledd');
    expect(paragrafEtikett([p, l5, l7], l5.eid)?.tekst).toBe('§ 10-5 utrykt ledd');
  });

  it('[#508] romertall under bokstav og strekpunkt', () => {
    const p = node({ id: 'p', eid: `${BASE}/§3`, nodeType: 'paragraf', nummer: '§ 3' });
    const l1 = node({ id: 'l1', eid: `${BASE}/§3/ledd-1`, nodeType: 'ledd', nummer: '1', nummerKilde: 'lopenummer', parentNodeId: 'p' });
    const a = node({ id: 'a', eid: `${BASE}/§3/ledd-1/punkt-1`, nodeType: 'punkt', nummer: 'a', nummerKilde: 'bokstav', parentNodeId: 'l1' });
    const i = node({ id: 'i', eid: `${BASE}/§3/ledd-1/punkt-1/punkt-1`, nodeType: 'punkt', nummer: 'i', nummerKilde: 'romertall', parentNodeId: 'a' });
    const s = node({ id: 's', eid: `${BASE}/§3/ledd-1/punkt-2`, nodeType: 'punkt', nummer: '2', nummerKilde: 'strek', parentNodeId: 'l1' });
    expect(paragrafEtikett([p, l1, a, i, s], i.eid)?.tekst).toBe('§ 3 første ledd bokstav a) i)');
    expect(paragrafEtikett([p, l1, a, i, s], s.eid)?.tekst).toBe('§ 3 første ledd andre strekpunkt');
  });
});

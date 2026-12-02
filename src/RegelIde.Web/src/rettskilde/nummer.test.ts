/** [Ny, issue #508] Reglene for merke og sitat. Se nummer.ts. */
import { describe, expect, it } from 'vitest';
import { leddSitat, ordenstall, punktSitat, punktmerke, underleddSitat } from './nummer';

describe('punktmerke', () => {
  it('lovens merke når nummeret er trykt', () => {
    expect(punktmerke({ nodeType: 'punkt', nummer: 'f', nummerKilde: 'bokstav' })).toEqual({ merke: 'f)', trykt: true });
    expect(punktmerke({ nodeType: 'punkt', nummer: '21', nummerKilde: 'tall' })).toEqual({ merke: '21.', trykt: true });
    expect(punktmerke({ nodeType: 'punkt', nummer: 'ii', nummerKilde: 'romertall' })).toEqual({ merke: 'ii)', trykt: true });
    expect(punktmerke({ nodeType: 'punkt', nummer: '1.1', nummerKilde: 'trykt' })).toEqual({ merke: '1.1', trykt: true });
  });

  it('strek og løpenummer er ikke lovens merke', () => {
    expect(punktmerke({ nodeType: 'punkt', nummer: '2', nummerKilde: 'strek' })).toEqual({ merke: '–', trykt: false });
    expect(punktmerke({ nodeType: 'punkt', nummer: '3', nummerKilde: 'lopenummer' })).toEqual({ merke: '3', trykt: false });
    expect(punktmerke({ nodeType: 'punkt', nummer: '3' })).toEqual({ merke: '3', trykt: false });
  });
});

describe('sitat', () => {
  it('et løpenummer vises aldri som bokstav eller nr. (J4)', () => {
    expect(punktSitat({ nodeType: 'punkt', nummer: '3', nummerKilde: 'lopenummer' })).toBe('punkt 3 (utrykt nummer)');
    expect(punktSitat({ nodeType: 'punkt', nummer: 'f', nummerKilde: 'bokstav' })).toBe('bokstav f');
    expect(punktSitat({ nodeType: 'punkt', nummer: '1', nummerKilde: 'tall' })).toBe('nr. 1');
    expect(punktSitat({ nodeType: 'punkt', nummer: '1', nummerKilde: 'strek' })).toBe('første strekpunkt');
  });

  it('nummerert ledd etter siteringsform, ellers bare etiketten', () => {
    const ledd = { nodeType: 'ledd', nummer: '6', nummerKilde: 'tall' };
    expect(leddSitat(ledd, 'ledd', true)).toBe('sjette ledd');
    expect(leddSitat(ledd, 'nr', true)).toBe('nr. 6');
    expect(leddSitat(ledd, null, true)).toBe('(6)');
    expect(leddSitat({ ...ledd, nummer: '12' }, 'ledd', true)).toBe('ledd 12');
  });

  it('utrykt ledd: ordenstall som før, men «utrykt ledd» i en paragraf med trykte ledd', () => {
    expect(leddSitat({ nodeType: 'ledd', nummer: '2', nummerKilde: 'lopenummer' }, null, false)).toBe('andre ledd');
    expect(leddSitat({ nodeType: 'ledd', nummer: '5', nummerKilde: 'lopenummer' }, 'ledd', true)).toBe('utrykt ledd');
  });

  it('underledd og ordenstall', () => {
    expect(underleddSitat({ nodeType: 'underledd', nummer: '2' })).toBe('andre ledd');
    expect(ordenstall(11)).toBeUndefined();
  });
});

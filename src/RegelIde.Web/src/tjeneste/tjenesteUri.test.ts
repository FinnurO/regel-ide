import { describe, expect, it } from 'vitest';
import { uriEtikett, uriNokkel, uriStatuslinje, uriStatusTekst, visDato } from './tjenesteUri';

/** [Ny, URI-en i appen 2027-01-02, docs/43 §7] Verdiene er de to flyttede postene i registeret (nettside/data/mastertjenester/uri.json). */
const vegSkilt = {
  status: 'flyttet', statusEndret: null, erstattetAv: null,
  flyttetTil: { navn: 'Statens vegvesen', organisasjonsnummer: '971032081', uri: null },
};
const landbruk = {
  status: 'flyttet', statusEndret: null, erstattetAv: null,
  flyttetTil: {
    navn: 'kommunene (kommunemasterne i landbruket, for eksempel lb-avlosning)', organisasjonsnummer: null,
    uri: 'https://finnuro.github.io/regel-ide/id/tjeneste/lb-avlosning',
  },
};

describe('uriStatusTekst', () => {
  it('samme ord som URI-sidene, og en ukjent status vises rå', () => {
    expect(uriStatusTekst('gjeldende')).toBe('Gjeldende');
    expect(uriStatusTekst('flyttet')).toBe('Flyttet');
    expect(uriStatusTekst('avviklet')).toBe('Avviklet');
    expect(uriStatusTekst('noe-nytt')).toBe('noe-nytt');
  });
});

describe('uriStatuslinje', () => {
  it('ingen linje for en gjeldende tjeneste', () => {
    expect(uriStatuslinje({ status: 'gjeldende', statusEndret: null, flyttetTil: null, erstattetAv: null })).toBeNull();
  });
  it('flyttet: mottakeren med organisasjonsnummer når det finnes', () => {
    expect(uriStatuslinje(vegSkilt)).toBe('Flyttet til Statens vegvesen (org.nr. 971032081)');
    expect(uriStatuslinje(landbruk)).toBe('Flyttet til kommunene (kommunemasterne i landbruket, for eksempel lb-avlosning)');
    expect(uriStatuslinje({ ...vegSkilt, statusEndret: '2027-02-01' })).toBe('Flyttet 01.02.2027 til Statens vegvesen (org.nr. 971032081)');
  });
  it('avviklet: dato og «erstattet av» når registeret har dem', () => {
    expect(uriStatuslinje({ status: 'avviklet', statusEndret: '2027-03-04', flyttetTil: null, erstattetAv: null })).toBe('Avviklet 04.03.2027');
    expect(uriStatuslinje({
      status: 'avviklet', statusEndret: null, flyttetTil: null, erstattetAv: 'https://finnuro.github.io/regel-ide/id/tjeneste/bhg-plass',
    })).toBe('Avviklet, erstattet av bhg-plass');
  });
});

describe('hjelperne', () => {
  it('nøkkelen er siste ledd i URI-en', () => {
    expect(uriNokkel('https://finnuro.github.io/regel-ide/id/tjeneste/fk-vgo-inntak')).toBe('fk-vgo-inntak');
  });
  it('datoen som DD.MM.ÅÅÅÅ, annet uendret', () => {
    expect(visDato('2027-01-02')).toBe('02.01.2027');
    expect(visDato('ukjent')).toBe('ukjent');
  });
  it('etiketten skiller masterens egen URI fra en instans sin', () => {
    expect(uriEtikett(false)).toBe('Stabil URI');
    expect(uriEtikett(true)).toBe('Felles tjeneste');
  });
});

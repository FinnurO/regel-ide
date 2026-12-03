import { describe, expect, it } from 'vitest';
import {
  type Etterfolgerkant, erNedlagt, etterfolgerVisning, navneformgrunnEtikett, nedlagtEtikett, nedleggelsesdato, offisieltNavnEtikett,
} from './nedlagtAktor';

/** [Ny, nedlagte aktører, Johanns avgjørelse 2026-12-03] Aktørene er de seks fra bestillingen, med verdiene fra den delte basen 2026-12-03. */
const sosialdepartementet = { livsstatus: 'nedlagt', aktiv: false, gyldigFra: '2002-01-01', gyldigTil: '2004-09-30' };
const industridepartementet = { livsstatus: 'nedlagt', aktiv: false, gyldigFra: null, gyldigTil: '1987-12-31' };
/** Den levende Barne- og familiedepartementet: `aktiv = false` (sovende), ingen livsstatus og ingen siste dag. */
const sovende = { livsstatus: null, aktiv: false, gyldigFra: null, gyldigTil: null };
const levende = { livsstatus: null, aktiv: true, gyldigFra: null, gyldigTil: null };

describe('erNedlagt', () => {
  it('livsstatus nedlagt, eller aktiv = false med en siste dag', () => {
    expect(erNedlagt(sosialdepartementet)).toBe(true);
    expect(erNedlagt({ aktiv: false, gyldigTil: '2009-12-31' })).toBe(true);
    expect(erNedlagt({ livsstatus: 'nedlagt' })).toBe(true);
  });
  it('sovende (aktiv = false alene) og levende er ikke nedlagt', () => {
    expect(erNedlagt(sovende)).toBe(false);
    expect(erNedlagt(levende)).toBe(false);
    expect(erNedlagt({ aktiv: true, gyldigTil: '2009-12-31' })).toBe(false);
    expect(erNedlagt(null)).toBe(false);
  });
});

describe('nedleggelsesdato og «Nedlagt fra <dato>»', () => {
  it('er dagen etter siste dag, også over månedsskifte, årsskifte og skuddår', () => {
    expect(nedleggelsesdato('2004-09-30')).toBe('2004-10-01');
    expect(nedleggelsesdato('1987-12-31')).toBe('1988-01-01');
    expect(nedleggelsesdato('2004-02-28')).toBe('2004-02-29');
    expect(nedleggelsesdato('2005-02-28')).toBe('2005-03-01');
  });
  it('ingen gjettet dato', () => {
    expect(nedleggelsesdato(null)).toBeNull();
    expect(nedleggelsesdato('ukjent')).toBeNull();
  });
  it('merket', () => {
    expect(nedlagtEtikett(sosialdepartementet)).toBe('Nedlagt fra 01.10.2004');
    expect(nedlagtEtikett(industridepartementet)).toBe('Nedlagt fra 01.01.1988');
    expect(nedlagtEtikett({ livsstatus: 'nedlagt', gyldigTil: null })).toBe('Nedlagt');
    expect(nedlagtEtikett(sovende)).toBeNull();
    expect(nedlagtEtikett(levende)).toBeNull();
  });
});

describe('etiketten på navneformen (den felles funksjonen)', () => {
  it('«gjeldende» på en nedlagt aktør er «Offisielt navn» med perioden', () => {
    expect(navneformgrunnEtikett('gjeldende', sosialdepartementet)).toBe('Offisielt navn (01.01.2002–30.09.2004)');
    expect(navneformgrunnEtikett('gjeldende', industridepartementet)).toBe('Offisielt navn (til 31.12.1987)');
    expect(offisieltNavnEtikett({ gyldigFra: '2002-01-01' })).toBe('Offisielt navn (fra 01.01.2002)');
    expect(offisieltNavnEtikett({})).toBe('Offisielt navn');
  });
  it('aldri «Gjeldende navn» for en nedlagt aktør', () => {
    for (const a of [sosialdepartementet, industridepartementet, { livsstatus: 'nedlagt' }]) {
      expect(navneformgrunnEtikett('gjeldende', a)).not.toContain('Gjeldende');
    }
  });
  it('uendret for en levende eller sovende aktør, uten aktør, og for de andre grunnene', () => {
    expect(navneformgrunnEtikett('gjeldende', levende)).toBe('Gjeldende navn');
    expect(navneformgrunnEtikett('gjeldende', sovende)).toBe('Gjeldende navn');
    expect(navneformgrunnEtikett('gjeldende')).toBe('Gjeldende navn');
    expect(navneformgrunnEtikett('utgatt', sosialdepartementet)).toBe('Utgått navn');
    expect(navneformgrunnEtikett('kortform', sosialdepartementet)).toBe('Kortform');
    expect(navneformgrunnEtikett('generisk')).toBe('Generisk omtale');
  });
  it('en ukjent grunn gis tilbake rå', () => {
    expect(navneformgrunnEtikett('noe_nytt', sosialdepartementet)).toBe('noe_nytt');
  });
});

describe('etterfolgerVisning', () => {
  const SOS = 'sos';
  const kant = (fra: string, til: string, status: string, typekode = 'etterfolger', entitetsstatus = 'gjeldende'): Etterfolgerkant => ({
    typekode, status, entitetsstatus,
    fra: { type: 'virksomhet', id: fra, navn: fra.toUpperCase() }, til: { type: 'virksomhet', id: til, navn: til.toUpperCase() },
  });
  // Sosialdepartementet i den delte basen 2026-12-03: to etterfølgere TIL den (forslag), og én FRA den (den etterfølger Sosial- og
  // helsedepartementet), som ikke er en etterfølger for Sosialdepartementet.
  const sosialKanter = [kant('asd', SOS, 'maskinelt_foreslatt'), kant('hod', SOS, 'manuelt_foreslatt'), kant(SOS, 'shd', 'manuelt_foreslatt')];

  it('erstattet av går foran alt', () => {
    expect(etterfolgerVisning(SOS, 'ny', sosialKanter)).toEqual({ art: 'erstattet', erstattetAvId: 'ny' });
  });
  it('forslag: bare kanter fra etterfølgeren TIL aktøren', () => {
    const v = etterfolgerVisning(SOS, null, sosialKanter);
    expect(v).toEqual({
      art: 'kanter', godkjente: [],
      forslag: [{ id: 'asd', navn: 'ASD', status: 'maskinelt_foreslatt' }, { id: 'hod', navn: 'HOD', status: 'manuelt_foreslatt' }],
    });
  });
  it('en godkjent etterfølger er registrert, ikke et forslag', () => {
    const v = etterfolgerVisning(SOS, null, [kant('hod', SOS, 'godkjent'), kant('hod', SOS, 'maskinelt_foreslatt'), kant('asd', SOS, 'faglig_vurdert')]);
    expect(v).toEqual({ art: 'kanter', godkjente: [{ id: 'hod', navn: 'HOD' }], forslag: [{ id: 'asd', navn: 'ASD', status: 'faglig_vurdert' }] });
  });
  it('ikke registrert: ingen kant, bare avviste, foreldede, andre typer eller motsatt vei', () => {
    expect(etterfolgerVisning(SOS, null, [])).toEqual({ art: 'ikke_registrert' });
    expect(etterfolgerVisning(SOS, null, [
      kant('asd', SOS, 'avvist'), kant('asd', SOS, 'maskinelt_foreslatt', 'etterfolger', 'foreldet'), kant('kgl', SOS, 'godkjent', 'avvikler'),
      kant(SOS, 'shd', 'godkjent'),
    ])).toEqual({ art: 'ikke_registrert' });
  });
});

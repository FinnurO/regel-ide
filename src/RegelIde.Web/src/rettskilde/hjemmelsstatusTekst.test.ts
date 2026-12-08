import { describe, expect, it } from 'vitest';
import { kildetekst, norskDato, ROLLE, ROLLEREGEL, samletTekst, SAMLET_STATUS, STATUS } from './hjemmelsstatusTekst';

describe('hjemmelsstatus (#472)', () => {
  it('har tekst for alle statusene API-et kan gi', () => {
    for (const s of ['aktiv', 'opphevet', 'opphevet_bestemmelse', 'viderefort', 'videreforing_utlopt', 'erstattet', 'gjenstandslos', 'ukjent', 'opphevet_for_nye_tilfeller']) {
      expect(STATUS[s]).toBeTruthy();
    }
    for (const s of ['aktiv', 'viderefort', 'videreforing_utlopt', 'hjemmel_opphevet', 'blandede_hjemler', 'uavklart', 'ukjent', 'opphevet_for_nye_tilfeller']) {
      expect(SAMLET_STATUS[s]?.tekst).toBeTruthy();
    }
  });

  it('sier aldri at forskriften er bortfalt, bare at den mulig er det, og først når «Ny hjemmel» er vurdert (Johann 2026-11-18, #472 PR 2)', () => {
    expect(samletTekst('hjemmel_opphevet', true).tekst).toBe('Hjemmel opphevet, videreføring ikke funnet (mulig bortfalt)');
    expect(samletTekst('hjemmel_opphevet', false).tekst).toBe('Hjemmel opphevet, videreføring ikke funnet');
    expect(samletTekst('hjemmel_opphevet', undefined).forklaring).toMatch(/ny hjemmel/);
    expect(samletTekst('aktiv', true).tekst).toBe('Hjemlene er aktive');
    for (const v of Object.values(SAMLET_STATUS)) expect(v.tekst.toLowerCase()).not.toMatch(/sovende|ugyldig|er bortfalt/);
  });

  it('har tekst for alle rollene og rolleregelene (#504)', () => {
    for (const r of ['materiell', 'kompetanseledd', 'overgangsgrunnlag', 'gjenstand', 'ikke_nevnt']) expect(ROLLE[r]?.tekst).toBeTruthy();
    for (const r of ['med_hjemmel_i', 'jf_vedtak', 'delegeringsvedtak', 'overgangsparagraf', 'grl_12', 'ressortvedtak_gjenstand',
      'forskrift_som_hjemmel', 'ikke_nevnt_i_hjemmelsteksten']) {
      expect(ROLLEREGEL[r]).toBeTruthy();
    }
  });

  it('setter sammen kilden uten tomrom', () => {
    expect(kildetekst({ referanse: 'LOV-2004-03-05-12', bestemmelse: '§ 48 andre ledd' })).toBe('LOV-2004-03-05-12 § 48 andre ledd');
    expect(kildetekst({ referanse: null, bestemmelse: '§ 1', tittel: 'Lov om noe' })).toBe('Lov om noe § 1');
    expect(kildetekst(null)).toBe('');
  });

  it('viser datoen på norsk', () => {
    expect(norskDato('2019-12-31')).toBe('31.12.2019');
    expect(norskDato(null)).toBeNull();
  });
});

import { describe, expect, it } from 'vitest';
import type { LeddMerkeDto, PresisjonMalingDto } from '../api/types';
import { aktorISporet, formaterPresisjon, leddMerkeVisning, medSpor, tolkSpor, visAktorMerke } from './spor';

// [Ny, KI-sporet PR 2] Spørsmålene: står presisjonen som «0,91 (0,80–0,97), n=46, 2026-12-03»? Får et maskinelt ledd uten måling «ikke målt»
// og aldri et tall? Får et godkjent ledd bare «Godkjent»? Er KI-sporet standard?

const skjemamaling: PresisjonMalingDto = {
  riktige: 42, n: 46, presisjon: 0.913, wilsonLav: 0.8, wilsonHoy: 0.97, dato: '2026-12-03',
  kilde: 'data/fasit/tjenester/juristrunde/skjemakobling-jurist.json', utvalg: '47 av 393 forslag', sak: '#530', maltAv: 'ki-jurist',
};

const merke = (m: Partial<LeddMerkeDto>): LeddMerkeDto => ({
  art: 'kant', godkjenning: 'maskinelt_foreslatt', kvalitetssikret: false, kilde: 'monster:x', maskinelt: true, regel: null, ...m,
});

describe('formaterPresisjon', () => {
  it('skriver presisjon, intervall, n, hvem som har målt og dato', () => {
    expect(formaterPresisjon(skjemamaling)).toBe('0,91 (0,80–0,97), n=46, målt av KI-jurist 2026-12-03');
  });
  it('sier «målt mot KI-fasit» når registeret sier at målingen er mot fasiten', () => {
    expect(formaterPresisjon({ ...skjemamaling, maltAv: 'ki-fasit', dato: '2026-10-16' })).toBe('0,91 (0,80–0,97), n=46, målt mot KI-fasit 2026-10-16');
  });
  it('gjetter ikke hvem som har målt når feltet er ukjent', () => {
    expect(formaterPresisjon({ ...skjemamaling, maltAv: '' })).toBe('0,91 (0,80–0,97), n=46, målt 2026-12-03');
  });
  it('utelater intervallet når det mangler, uten å finne på et', () => {
    expect(formaterPresisjon({ ...skjemamaling, wilsonLav: null, wilsonHoy: null })).toBe('0,91, n=46, målt av KI-jurist 2026-12-03');
  });
});

describe('leddMerkeVisning', () => {
  it('KI-forslag med måling', () => {
    const v = leddMerkeVisning(merke({ art: 'skjema', regel: { id: 'skjemakobling', navn: 'Skjemakobling', art: 'monster', maling: skjemamaling, merknad: null } }));
    expect(v.tekst).toBe('KI-forslag, 0,91 (0,80–0,97), n=46, målt av KI-jurist 2026-12-03');
    expect(v.title).toContain('Ingen menneskelig jurist har målt');
    expect(v.farge).toBe('info');
    expect(v.title).toContain('42 av 46');
  });
  it('KI-forslag uten post i registeret er «ikke målt»', () => {
    const v = leddMerkeVisning(merke({}));
    expect(v.tekst).toBe('KI-forslag, ikke målt');
    expect(v.farge).toBe('warning');
  });
  it('regel med maling null er også «ikke målt»', () => {
    const v = leddMerkeVisning(merke({
      godkjenning: 'faglig_vurdert', kilde: 'fasit:tjenester/barnehageloven.json:t01', kvalitetssikret: true,
      regel: { id: 'tjenestefasit', navn: 'Tjenestefasiten', art: 'fasit', maling: null, merknad: 'Ikke målt.' },
    }));
    expect(v.tekst).toBe('Fra fasiten, faglig vurdert, ikke uavhengig kontrollert, ikke målt');
    expect(v.farge).toBe('warning');
  });
  it('godkjent er bare «Godkjent»', () => {
    expect(leddMerkeVisning(merke({ godkjenning: 'godkjent', kvalitetssikret: true })).tekst).toBe('Godkjent');
    expect(leddMerkeVisning(merke({ godkjenning: 'godkjent', kilde: 'manuell', maskinelt: false })).farge).toBe('neutral');
  });
  it('manuelt forslag har ingen presisjon', () => {
    expect(leddMerkeVisning(merke({ godkjenning: 'manuelt_foreslatt', kilde: 'manuell', maskinelt: false })).tekst).toBe('Manuelt forslag');
  });
});

describe('sporet i URL-en', () => {
  it('KI-sporet er standard', () => {
    expect(tolkSpor(null)).toBe('ki');
    expect(tolkSpor('tull')).toBe('ki');
    expect(tolkSpor('kvalitetssikret')).toBe('kvalitetssikret');
  });
  it('bytter bare sporet og beholder resten', () => {
    const sok = new URLSearchParams('virksomhet=abc');
    expect(medSpor(sok, 'kvalitetssikret').toString()).toBe('virksomhet=abc&spor=kvalitetssikret');
    expect(medSpor(new URLSearchParams('virksomhet=abc&spor=kvalitetssikret'), 'ki').toString()).toBe('virksomhet=abc');
  });
});

// [Ny, KI-aktørsveipet 2026-12-07] Vises en aktør som bare er maskinelt foreslått, i KI-sporet og ikke i «Kvalitetssikret»? Får den merket, og
// slipper en godkjent aktør det?
describe('aktør i sporet', () => {
  const foreslatt = merke({ art: 'virksomhet', godkjenning: 'maskinelt_foreslatt', kvalitetssikret: false, kilde: 'ki-aktorsveip:brreg', maskinelt: true });
  const godkjent = merke({ art: 'virksomhet', godkjenning: 'godkjent', kvalitetssikret: true, kilde: 'seed', maskinelt: false });
  it('KI-sporet viser alle, «Kvalitetssikret» skjuler den foreslåtte', () => {
    expect(aktorISporet(foreslatt, 'ki')).toBe(true);
    expect(aktorISporet(foreslatt, 'kvalitetssikret')).toBe(false);
    expect(aktorISporet(godkjent, 'kvalitetssikret')).toBe(true);
    expect(aktorISporet(undefined, 'kvalitetssikret')).toBe(true);
    // [Ny, #542] En avvist aktør vises ikke, heller ikke i KI-sporet.
    expect(aktorISporet(merke({ art: 'virksomhet', godkjenning: 'avvist', kvalitetssikret: false }), 'ki')).toBe(false);
  });
  it('merket vises bare for en aktør som ikke er kvalitetssikret, og sier «ikke målt» uten måling', () => {
    expect(visAktorMerke(foreslatt)).toBe(true);
    expect(visAktorMerke(godkjent)).toBe(false);
    expect(leddMerkeVisning(foreslatt).tekst).toBe('KI-forslag, ikke målt');
  });
});

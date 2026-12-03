import { describe, expect, it } from 'vitest';
import { eidEtikett } from './eidEtikett';

describe('eidEtikett', () => {
  it('gir paragraf og ledd fra hvert sitt segment', () => {
    expect(eidEtikett('https://lovdata.no/eli/lov/2005/06/17/64/nor/§16/ledd-1')).toBe('§ 16 første ledd');
    expect(eidEtikett('https://lovdata.no/eli/lov/2005/06/17/64/nor/§36/ledd-6')).toBe('§ 36 sjette ledd');
  });

  it('skiller bokstaven i en innskutt paragraf og tar med punktet', () => {
    expect(eidEtikett('https://lovdata.no/eli/lov/2005/06/17/64/nor/§14a/ledd-2')).toBe('§ 14 a andre ledd');
    expect(eidEtikett('https://lovdata.no/eli/forskrift/2005/12/16/1478/nor/§3c/ledd-1/punkt-1')).toBe('§ 3 c første ledd nr. 1');
  });

  it('håndterer kapittelparagrafer og ledd over tiende', () => {
    expect(eidEtikett('https://lovdata.no/eli/lov/2018/06/22/83/nor/§2-1/ledd-1')).toBe('§ 2-1 første ledd');
    expect(eidEtikett('https://test/x/§5/ledd-11')).toBe('§ 5 ledd 11');
  });

  it('gjetter ikke når stien ikke gjenkjennes', () => {
    expect(eidEtikett('https://lovdata.no/eli/forskrift/2017/06/21/837/nor/ledd-1')).toBeUndefined();
  });
});

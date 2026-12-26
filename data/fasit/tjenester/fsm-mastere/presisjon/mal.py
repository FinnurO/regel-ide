"""Regner ut presisjonen i den uavhengige målingen (docs/42 §7) fra svarene til de fire juristagentene.

  python data/fasit/tjenester/fsm-mastere/presisjon/mal.py [runde]

Et kort er riktig bare når begge agentene sier «riktig»; «usikker» og «feil» teller som feil. Wilson 95 %. Terskelen er presisjon ≥ 0,9 og
nedre grense ≥ 0,8. Runde 1 leser svar-*-a1/a2/b1/b2.json og skriver maling-1.json; runde 2 leser svar-*-c1/c2/d1/d2.json og skriver
maling-2.json (ny, uavhengig måling etter rettingsrunden, nye utvalg).
"""
import json, math, sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TERSKEL, NEDRE = 0.9, 0.8
RUNDER = {'1': dict(m=('a1', 'a2'), s=('b1', 'b2'), um='utvalg-mastere.json', us='utvalg-skjema.json'),
          '2': dict(m=('c1', 'c2'), s=('d1', 'd2'), um='utvalg-mastere-2.json', us='utvalg-skjema-2.json'),
          '3': dict(m=('e1', 'e2'), s=('f1', 'f2'), um='utvalg-mastere-3.json', us='utvalg-skjema-3.json'),
          # [Ny, oppfølgingen av #607 2026-12-25] Runde 4: kontrollmåling av de rettede masterne (ikke tilfeldig) og skjemakoblingen med nytt frø,
          # 60 per gruppe. Skjemaagentene er to per gruppe (h1 og h2 for hver gruppe), samlet i svar-skjema-h1/h2.json.
          '4': dict(m=('g1', 'g2'), s=('h1', 'h2'), um='utvalg-mastere-4.json', us='utvalg-skjema-4.json'),
          # [Ny, måling 5 2026-12-25] Fylkeskommunenes skjemakobling på nytt (frø 847263, 60 skjema, agentene I1 og I2) og en kontrollmåling (ikke
          # tilfeldig) av masterne som var usikre fordi de er rettet etter en måling (J1 og J2; kommunedelen måles i kommune-mastere/presisjon).
          '5': dict(m=('j1', 'j2'), s=('i1', 'i2'), um='utvalg-mastere-5.json', us='utvalg-skjema-5.json'),
          # [Ny, kontrollmåling 6 2026-12-26] Bare en kontrollmåling (ikke tilfeldig) av masterne rettet etter måling 5 (agentene K1 og K2;
          # kommunedelen i kommune-mastere/presisjon/mal_kontroll6.py). Ingen skjemamåling.
          '6': dict(m=('k1', 'k2'), s=None, um='utvalg-mastere-6.json', us=None)}


def wilson(k, n, z=1.96):
    if n == 0: return [0.0, 0.0]
    p = k / n; d = 1 + z * z / n; m = (p + z * z / (2 * n)) / d
    h = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / d
    return [round(m - h, 3), round(m + h, 3)]


def maal(k, n):
    w = wilson(k, n); p = round(k / n, 3)
    return {'riktige': k, 'n': n, 'presisjon': p, 'wilson95': w, 'over_terskel': p >= TERSKEL and w[0] >= NEDRE}


def les(navn):
    return {v['id']: v for v in json.loads((MAPPE / navn).read_text(encoding='utf-8'))['vurderinger']}


def main():
    r = sys.argv[1] if len(sys.argv) > 1 else '1'
    c = RUNDER[r]
    ut = {'runde': r, 'terskel': TERSKEL, 'nedre_grense': NEDRE, 'regel': 'Riktig = begge agentene sier riktig; usikker teller som feil.'}
    um = json.loads((MAPPE / c['um']).read_text(encoding='utf-8'))
    x, y = (les(f'svar-mastere-{a}.json') for a in c['m'])
    ider = [m['id'] for m in um['utvalg']]
    assert set(ider) == set(x) == set(y), 'svarene dekker ikke utvalget'
    ut['mastere'] = {'fro': um['fro'], 'populasjon': um['populasjon'], 'n': len(ider)}
    dimensjoner = [d for d in ('hjemmel', 'niva', 'formal_resultat') if d in next(iter(x.values()))]  # runde 3 måler bare nivå
    for dim in dimensjoner:
        ider = [i for i in [m['id'] for m in um['utvalg']] if dim in x[i]]  # [ENDRET, runde 4] den statlige tjenesten har bare hjemmel
        begge = [i for i in ider if x[i][dim]['svar'] == 'riktig' and y[i][dim]['svar'] == 'riktig']
        ut['mastere'][dim] = {'begge': maal(len(begge), len(ider)),
                              c['m'][0]: maal(sum(x[i][dim]['svar'] == 'riktig' for i in ider), len(ider)),
                              c['m'][1]: maal(sum(y[i][dim]['svar'] == 'riktig' for i in ider), len(ider)),
                              'enige_feil': sorted(i for i in ider if x[i][dim]['svar'] != 'riktig' and y[i][dim]['svar'] != 'riktig'),
                              'uenige': sorted(i for i in ider if (x[i][dim]['svar'] == 'riktig') != (y[i][dim]['svar'] == 'riktig'))}
    if not c['us']:  # [Ny, runde 6] ingen skjemamåling
        (MAPPE / f'maling-{r}.json').write_text(json.dumps(ut, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
        for dim in dimensjoner:
            d = ut['mastere'][dim]; print(dim, d['begge'], 'enige feil', d['enige_feil'], 'uenige', d['uenige'])
        return
    us = json.loads((MAPPE / c['us']).read_text(encoding='utf-8'))
    x, y = (les(f'svar-skjema-{a}.json') for a in c['s'])
    sider = [s['id'] for s in us['utvalg']]
    assert set(sider) == set(x) == set(y), 'svarene dekker ikke utvalget'
    begge = [i for i in sider if x[i]['svar'] == 'riktig' and y[i]['svar'] == 'riktig']
    ut['skjema'] = {'fro': us['fro'], 'populasjon': us['populasjon'], 'n': len(sider), 'begge': maal(len(begge), len(sider)),
                    c['s'][0]: maal(sum(x[i]['svar'] == 'riktig' for i in sider), len(sider)),
                    c['s'][1]: maal(sum(y[i]['svar'] == 'riktig' for i in sider), len(sider)),
                    'enige_feil': sorted(i for i in sider if x[i]['svar'] != 'riktig' and y[i]['svar'] != 'riktig'),
                    'uenige': sorted(i for i in sider if (x[i]['svar'] == 'riktig') != (y[i]['svar'] == 'riktig'))}
    if us.get('stratifisert'):  # [Ny, runde 4] én måling per gruppe
        g = {s['id']: s['gruppe'] for s in us['utvalg']}
        ut['skjema']['per_gruppe'] = {n: maal(sum(1 for i in begge if g[i] == n), sum(1 for i in sider if g[i] == n)) | {'populasjon': us['populasjon_per_gruppe'][n]}
                                      for n in us['populasjon_per_gruppe']}
    (MAPPE / f'maling-{r}.json').write_text(json.dumps(ut, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    for dim in dimensjoner:
        d = ut['mastere'][dim]; print(dim, d['begge'], 'enige feil', len(d['enige_feil']), 'uenige', len(d['uenige']))
    print('skjema', ut['skjema']['begge'], 'enige feil', len(ut['skjema']['enige_feil']), 'uenige', len(ut['skjema']['uenige']))


if __name__ == '__main__':
    main()

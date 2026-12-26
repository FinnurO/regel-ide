"""Samler målingene (maling-1/2/3.json) til fsm-mastere/maling.json og registrerer reglene i data/fasit/presisjon.json (docs/42 §7).

  python data/fasit/tjenester/fsm-mastere/presisjon/samle_maling.py [dato]      (dato fra `date +%Y-%m-%d`; standard er datoen i maling-3)
  python data/fasit/presisjon.py --skriv                                          (regner Wilson og sorterer etterpå)

Gjeldende måling per mål er den siste: hjemmel og formål/resultat fra runde 2, nivå fra runde 3, skjemakobling fra runde 4 (én per gruppe).
[Ny, oppfølgingen av #607 2026-12-25] Runde 4 er også en kontrollmåling av masterne som ble rettet etter runde 3. Den er ikke tilfeldig og
endrer ikke presisjonen for reglene; den avgjør bare statusen per master for de masterne som var med. En master er «sikker» for et mål
når målet er over terskelen og masteren ikke er rettet etter målingen (rettingsrunde/svar-maling-*.json); ellers «usikker». Mastere som er
med i utvalget, får også hva begge agentene sa.
[Ny, måling 5 2026-12-26] Runde 5: fylkeskommunenes skjemakobling på nytt (frø 847263) og en ny kontrollmåling av masterne som var usikre fordi
de var rettet etter en måling. Fylkeskommunenes skjemakobling tas fra runde 5, statsforvalternes fortsatt fra runde 4. En master i kontrollmåling 5
får statusen derfra; rettinger etter den (rettingsrunde/svar-maling-5.json) gjør dimensjonen usikker igjen.
[Ny, kontrollmåling 6 2026-12-26] Runde 6: bare en kontrollmåling (K1, K2) av de sju masterne som ble rettet etter kontrollmåling 5. En master i
runde 6 får statusen derfra (6 før 5 før 4): sikker bare når begge agentene sa riktig og dimensjonen ikke er rettet etter den
(rettingsrunde/svar-maling-6.json).
"""
import json, sys
from pathlib import Path

HER = Path(__file__).resolve().parent
FSM = HER.parent
REG = FSM.parents[1] / 'presisjon.json'
DATO = sys.argv[1] if len(sys.argv) > 1 else '2026-12-25'
M = {r: json.loads((HER / f'maling-{r}.json').read_text(encoding='utf-8')) for r in ('1', '2', '3', '4', '5', '6')}
KONTROLL = '4'
KONTROLLER = ('6', '5', '4')  # [Ny, måling 5] den nyeste kontrollmålingen en master er med i, gjelder
SKJEMA_RUNDE = {'fylkeskommune': '5', 'statsforvalter': '4'}  # [Ny, måling 5] siste skjemamåling per gruppe
GJELDENDE = {'hjemmel': '2', 'formal_resultat': '2', 'niva': '3'}
RETTET = {}
# [ENDRET, korpushull-runden 2026-12-25] svar-korpushull.json kom etter måling 3 og teller som en retting etter alle målingene.
# [ENDRET, oppfølgingen av #607] svar-oppfolging-607.json kom etter måling 3 (før kontrollmåling 4); svar-maling-4.json etter måling 4.
for r, f in ([(r, FSM / 'rettingsrunde' / f'svar-maling-{r}.json') for r in ('2', '3', '4', '5', '6')] + [('3', FSM / 'rettingsrunde' / 'svar-korpushull.json'),
                                                                                           ('3', FSM / 'rettingsrunde' / 'svar-oppfolging-607.json')]):
    if f.exists():
        for x in json.loads(f.read_text(encoding='utf-8'))['rettinger']:
            for k in x['endringer']:
                dim = ('niva' if k in ('niva', 'hjemmel_lokal_forskrift') else
                       'hjemmel' if k in ('hjemmel_tekst', 'kontroll', 'pliktart', 'hjemmel_usikker', 'uloste', 'maling_hjemmel') else 'formal_resultat')
                RETTET.setdefault(x['id'], set()).add((dim, r))

# [Ny, oppfølgingen av #607] En master som er lagt til etter målingene (rettelser.json «nye_mastere»), er ikke målt og aldri «sikker».
# [ENDRET, måling 5] Er masteren med i kontrollmåling 5, er den målt der, og bare rettingene etter den gjør den usikker.
_K5 = {u['id'] for u in json.loads((HER / 'utvalg-mastere-5.json').read_text(encoding='utf-8'))['utvalg']}
for mid in json.loads((FSM / 'rettelser.json').read_text(encoding='utf-8')).get('nye_mastere', {}):
    if mid != 'beskrivelse' and mid not in _K5:
        RETTET.setdefault(mid, set()).update({('hjemmel', '9'), ('niva', '9'), ('formal_resultat', '9')})


def utvalg(r, typ):
    return {u['id'] for u in json.loads((HER / f"utvalg-{typ}{'' if r == '1' else '-' + r}.json").read_text(encoding='utf-8'))['utvalg']}


def per_gruppe(r, niva):
    """Skjemamålingen for én gruppe: skjemaene i runde r sitt utvalg som gruppen publiserer, riktig når begge agentene sier riktig."""
    from mal import RUNDER, maal
    c = RUNDER[r]
    u = [x for x in json.loads((HER / c['us']).read_text(encoding='utf-8'))['utvalg'] if x['gruppe'] == niva]
    svar = [{v['id']: v['svar'] for v in json.loads((HER / f'svar-skjema-{a}.json').read_text(encoding='utf-8'))['vurderinger']} for a in c['s']]
    return maal(sum(all(s[x['id']] == 'riktig' for s in svar) for x in u), len(u))


def main():
    per = {}
    alle = set()
    for niva in ('fylkeskommune', 'statsforvalter'):
        alle |= {m['id'] for m in json.loads((FSM.parent / f'{niva}-mastere.json').read_text(encoding='utf-8'))['mastere']}
    for mid in sorted(alle):
        d = {}
        for dim, r in GJELDENDE.items():
            over = M[r]['mastere'][dim]['begge']['over_terskel']
            # [ENDRET, runde 4] En master i kontrollmålingen får statusen derfra (regelens presisjon er fortsatt fra runde r).
            # [ENDRET, måling 5] Den nyeste kontrollmålingen masteren er med i (5 før 4).
            for kr in KONTROLLER:
                if mid in utvalg(kr, 'mastere') and dim in M[kr]['mastere']:
                    r = kr
                    break
            mm = M[r]['mastere'][dim]
            rettet = any(x[0] == dim and x[1] >= r for x in RETTET.get(mid, set()))
            i_utvalg = mid in utvalg(r, 'mastere')
            feil = mid in mm['enige_feil'] or mid in mm['uenige']
            d[dim] = dict(status='sikker' if over and not rettet and not (i_utvalg and feil) else 'usikker', runde=r,
                          i_utvalget=i_utvalg, begge_riktig=(not feil) if i_utvalg else None, rettet_etter_malingen=rettet)
        per[mid] = d
    # [Ny, runde 4] Den statlige tjenesten (tidligere fk:veg-skilt, nå skiltforskriften.json) var med i kontrollmålingen.
    k4 = M[KONTROLL]['mastere']['hjemmel']
    statlige = {'svv-serviceskilt': dict(hjemmel=dict(status='usikker' if 'svv-serviceskilt' in k4['enige_feil'] + k4['uenige'] else 'begge_riktig', runde=KONTROLL,
                                                       merknad='Én statlig tjeneste; ingen regelpresisjon. Begge agentene sa riktig om hjemmelen (skiltforskriften § 29 nr. 1).'))}
    sk = M['4']['skjema']
    per_gr = {n: dict(runde=r, **per_gruppe(r, n)) for n, r in SKJEMA_RUNDE.items()}
    samlet = dict(skjemakobling_per_gruppe=per_gr, beskrivelse='Gjeldende måling per mål (docs/42 §7). Riktig = begge agentene sier riktig; usikker teller som feil. Wilson 95 %; '
                              'terskel 0,9 og nedre grense 0,8.',
                  mal={dim: dict(runde=r, **M[r]['mastere'][dim]['begge']) for dim, r in GJELDENDE.items()} | {'skjemakobling': dict(runde='4', **sk['begge'])},
                  kontrollmaling={'runde': KONTROLL, 'beskrivelse': 'Alle masterne rettet etter måling 3 (ikke tilfeldig); endrer ikke regelpresisjonen.',
                                  **{dim: dict(begge=v['begge'], enige_feil=v['enige_feil'], uenige=v['uenige']) for dim, v in M[KONTROLL]['mastere'].items() if isinstance(v, dict) and 'begge' in v}},
                  kontrollmaling_5={'runde': '5', 'beskrivelse': 'Masterne som var usikre fordi de var rettet etter en måling (ikke tilfeldig); endrer ikke regelpresisjonen. '
                                    'Kommunemasterne i samme kontrollmåling står i kommune-mastere/presisjon/maling-kontroll5.json.',
                                    **{dim: dict(begge=v['begge'], enige_feil=v['enige_feil'], uenige=v['uenige']) for dim, v in M['5']['mastere'].items() if isinstance(v, dict) and 'begge' in v}},
                  kontrollmaling_6={'runde': '6', 'beskrivelse': 'Masterne som var rettet etter kontrollmåling 5 (ikke tilfeldig); endrer ikke regelpresisjonen. '
                                    'Kommunemasterne i samme kontrollmåling står i kommune-mastere/presisjon/maling-kontroll6.json.',
                                    **{dim: dict(begge=v['begge'], enige_feil=v['enige_feil'], uenige=v['uenige']) for dim, v in M['6']['mastere'].items() if isinstance(v, dict) and 'begge' in v}},
                  statlige=statlige,
                  historikk={r: {k: (v['begge'] if k == 'skjema' else {d: v[d]['begge'] for d in v if isinstance(v[d], dict) and 'begge' in v[d]})
                                 for k, v in M[r].items() if k in ('mastere', 'skjema')} for r in M},
                  per_master=per)
    # [ENDRET, måling 5] Skjemakoblingen er per gruppe: fylkeskommunene fra runde 5, statsforvalterne fra runde 4.
    samlet['fk'] = {'mal': samlet['mal'] | {'skjemakobling': per_gr['fylkeskommune']}}
    samlet['sf'] = {'mal': samlet['mal'] | {'skjemakobling': per_gr['statsforvalter']}}
    (FSM / 'maling.json').write_text(json.dumps(samlet, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')

    reg = json.loads(REG.read_text(encoding='utf-8'))
    def rad(rid, navn, b, r, typ, merknad, tidligere, niva=None):
        u = json.loads((HER / f"utvalg-{typ}{'' if r == '1' else '-' + r}.json").read_text(encoding='utf-8'))
        utv = f"{u['n']} av {u['populasjon']}, tilfeldig med frø {u['fro']} (utvalg-{typ}{'' if r == '1' else '-' + r}.json)"
        if niva and u.get('stratifisert'):  # [Ny, runde 4]
            utv = f"{u['n_per_gruppe']} av {u['populasjon_per_gruppe'][niva]}, tilfeldig per gruppe med frø {u['fro']} (utvalg-{typ}-{r}.json)"
        return dict(id=rid, navn=navn, art='fasit', nokler=[], maling=dict(riktige=b['riktige'], n=b['n'], presisjon=b['presisjon'], wilson95=b['wilson95'],
                    dato=DATO, kilde=f'data/fasit/tjenester/fsm-mastere/presisjon/maling-{r}.json',
                    utvalg=utv, sak='docs/42', malt_av='ki-jurist'),
                    tidligere=[dict(riktige=t['riktige'], n=t['n'], presisjon=t['presisjon'], wilson95=t['wilson95'], dato=DATO,
                                    kilde=f'data/fasit/tjenester/fsm-mastere/presisjon/maling-{tr}.json', utvalg=f'runde {tr}', sak='docs/42', malt_av='ki-jurist')
                               for tr, t in tidligere], merknad=merknad)
    m1, m2, m3 = M['1']['mastere'], M['2']['mastere'], M['3']['mastere']
    nye = [
        rad('fsm-master-hjemmel', 'Mastertjenester for fylkeskommunene og statsforvalterne: hjemmel og pliktart', m2['hjemmel']['begge'], '2', 'mastere',
            '[Ny, byggesaken 2026-12-25, docs/42] Over terskelen etter rettingsrunden. To nye agenter (C1, C2), begge må si riktig. Felles utvalg for begge gruppene. Vurdert av KI, ikke av et menneske.',
            [('1', m1['hjemmel']['begge'])]),
        rad('fsm-master-formal-resultat', 'Mastertjenester for fylkeskommunene og statsforvalterne: formål, resultat og målgruppe', m2['formal_resultat']['begge'], '2', 'mastere',
            '[Ny, byggesaken 2026-12-25, docs/42] Over terskelen etter rettingsrunden. Tre mastere er rettet etter målingen og står som usikre. Vurdert av KI, ikke av et menneske.',
            [('1', m1['formal_resultat']['begge'])]),
        rad('fsm-master-niva', 'Mastertjenester for fylkeskommunene og statsforvalterne: variasjonsnivå', m3['niva']['begge'], '3', 'mastere',
            '[Ny, byggesaken 2026-12-25, docs/42] Over terskelen etter rettingsrunde 2 (bare nivå målt i runde 3, to nye agenter E1, E2). To mastere rettet etter målingen står som usikre. Vurdert av KI, ikke av et menneske.',
            [('1', m1['niva']['begge']), ('2', m2['niva']['begge'])]),
    ]
    # Skjemakoblingen er en regel per gruppe; tallet er delmengden av det felles utvalget for gruppen (bestemt av utvalget, ikke av resultatet).
    for rid, niva, gruppe in (('fylkeskommunemaster-skjemakobling', 'fylkeskommune', 'fylkeskommunene'),
                              ('statsforvaltermaster-skjemakobling', 'statsforvalter', 'statsforvalterne')):
        per_runde = [(r, per_gruppe(r, niva)) for r in ('1', '2', '3', '4', '5') if r <= SKJEMA_RUNDE[niva]]
        siste = per_runde[-1][1]
        konklusjon = ('Over terskelen, så /instanser lager direkte koblinger og instanser.' if siste['over_terskel'] else
                      'Under terskelen (nedre grense regnet eksakt; registeret viser to desimaler), så koblingene er fortsatt forslag i handling_masterforslag, '
                      'ikke direkte koblinger.')
        if SKJEMA_RUNDE[niva] == '5':
            merk = (f'[ENDRET, måling 5 2026-12-26, docs/42 §7] Måling 5 etter rettingene M6–M12: nytt frø 847263 (skrevet i repoet før trekningen), '
                    f'60 skjema for {gruppe}, to nye juristagenter (I1, I2) uten tilgang til rettingene, tidligere målinger eller hverandres svar, '
                    f'begge må si riktig, usikker teller som feil. {konklusjon} Måling 4 (54/60, nedre grense eksakt 0,7985) var rett under. '
                    'De to feilene i målingen er ikke rettet før neste måling. Vurdert av KI, ikke av et menneske.')
        else:
            merk = (f'[ENDRET, oppfølgingen av #607 2026-12-25, docs/42 §7] Måling 4 etter mønsterrettingene M1–M5: nytt frø, 60 skjema for {gruppe} '
                    f'(stratifisert), to nye agenter per gruppe, begge må si riktig. {konklusjon} Feilene i målingen er rettet etter den (mønster M6–M12), '
                    'og det teller ikke i målingen. Vurdert av KI, ikke av et menneske.')
        nye.append(rad(rid, f'Mastertjenester for {gruppe}: skjema koblet til master eller tilleggstype (tildelingen)', siste, SKJEMA_RUNDE[niva], 'skjema',
                       merk, per_runde[:-1], niva))
    ider = {n['id'] for n in nye}
    reg['regler'] = sorted([r for r in reg['regler'] if r['id'] not in ider] + nye, key=lambda r: r['id'])
    REG.write_text(json.dumps(reg, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    for n in nye:
        print(n['id'], n['maling']['riktige'], '/', n['maling']['n'], n['maling']['wilson95'])


if __name__ == '__main__':
    main()

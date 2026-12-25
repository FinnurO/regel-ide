"""Trekker utvalgene for den uavhengige målingen av mastertjenestene til fylkeskommunene og statsforvalterne (docs/42 §7), med faste frø.

  python data/fasit/tjenester/fsm-mastere/presisjon/lag_utvalg.py [runde]

A. 60 av alle masterne (lovpålagte og kompetanser) i fylkeskommune-mastere.json og statsforvalter-mastere.json (frø 734211): hjemmel,
   variasjonsnivå og formål/resultat.
B. 60 av skjemaene som tildelingen gir en master eller en tilleggstype (frø 518377): er tildelingen riktig?
Runde 2 (ny, uavhengig måling etter rettingsrunden) bruker frøene 902157 og 376640 og skriver utvalg-*-2.json. Runde 3 (etter
rettingsrunde 2, bare nivå og skjemakobling) bruker 418093 og 660251 og skriver utvalg-*-3.json. Frøene er faste tall, ikke datoer. Agentene får bare utvalget og korpuset (les.py), ikke forarbeidet, juristrunden eller rettelser.json.
Tildelingen er den samme som i C# (kommune-mastere/tildeling.py, speilet i KommunemasterTjeneste.Tildel).
"""
import json, random, sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TJ = MAPPE.parents[1]
sys.path.insert(0, str(TJ / 'kommune-mastere'))
from tildeling import bygg_indeks, tildel  # noqa: E402

FRO = {'1': (734211, 518377, ''), '2': (902157, 376640, '-2'), '3': (418093, 660251, '-3')}
N = 60
GRUPPER = [('fylkeskommune', 'fylkeskommune-mastere.json'), ('statsforvalter', 'statsforvalter-mastere.json')]


def main():
    FRO_A, FRO_B, SUFFIKS = FRO[sys.argv[1] if len(sys.argv) > 1 else '1']
    pop, skjema_pop = [], []
    for niva, fil in GRUPPER:
        fasit = json.loads((TJ / fil).read_text(encoding='utf-8'))
        for m in fasit['mastere']:
            pop.append((niva, fasit, m))
        indeks = bygg_indeks(fasit)
        navn = {m['id']: m for m in fasit['mastere']} | {t['id']: t for t in fasit['tilleggstyper']}
        sk = json.loads((MAPPE.parent / f'skjema-{niva}.json').read_text(encoding='utf-8'))
        for s in sk['skjema']:
            mal, regel, _ = tildel(indeks, s['handling_id'], s['navn'], s['klynge_id'])
            if mal:
                skjema_pop.append((niva, s, [navn[x] for x in mal], regel))
    pop.sort(key=lambda x: x[2]['id'])
    a = random.Random(FRO_A).sample(pop, N)
    ua = [{
        'id': m['id'], 'gruppe': niva, 'navn': m['tittel'], 'omrade': m['omrade'], 'pliktart': m['pliktart'], 'formal': m['formal'],
        'resultat': m['resultat'], 'malgruppe': m['malgruppe'], 'hjemmel': m['hjemmel_tekst'],
        'hjemler_i_korpuset': [f"{fasit['kilder'][h['kilde']].replace('https://lovdata.no/eli/', '').replace('/nor', '')} {h['eid']}" for h in m['hjemler']],
        'variasjonsniva': m['lokal_variasjon']['niva'], 'etikett': m['lokal_variasjon']['etikett'],
        'hjemmel_regional_forskrift': m['lokal_variasjon']['hjemmel_lokal_forskrift'], 'regional_pris': (m['lokal_pris'] or {}).get('hjemmel'),
        'myndighetskilde': m['myndighetskilde'],
    } for niva, fasit, m in a]
    (MAPPE / f'utvalg-mastere{SUFFIKS}.json').write_text(json.dumps({'fro': FRO_A, 'n': N, 'populasjon': len(pop),
        'populasjon_beskrivelse': 'Alle masterne (lovpålagte og kompetanser) for fylkeskommunene og statsforvalterne.', 'utvalg': ua},
        ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    skjema_pop.sort(key=lambda x: (x[1]['handling_id'], x[1]['aktor_id']))
    b = random.Random(FRO_B).sample(skjema_pop, N)
    ub = [{
        'id': s['handling_id'], 'gruppe': niva, 'skjemanavn': s['navn'], 'url': s.get('url'), 'regel': regel,
        'tildelt': [{'id': t['id'], 'tittel': t['tittel'], 'lovpalagt': t.get('lovpalagt', False), 'formal': t.get('formal'),
                     'hjemmel': t.get('hjemmel_tekst')} for t in mal],
    } for niva, s, mal, regel in b]
    (MAPPE / f'utvalg-skjema{SUFFIKS}.json').write_text(json.dumps({'fro': FRO_B, 'n': N, 'populasjon': len(skjema_pop), 'utvalg': ub},
                                                         ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(f'A: {N} av {len(pop)} mastere. B: {N} av {len(skjema_pop)} tildelte skjema.')


if __name__ == '__main__':
    main()

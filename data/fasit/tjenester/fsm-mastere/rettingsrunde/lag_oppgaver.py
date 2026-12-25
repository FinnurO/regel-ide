"""Rettingsrunden etter måling 1 (docs/42 §7): deler alle masterne og alle tildelte skjemaklynger mellom parallelle juristagenter.

  python lag_oppgaver.py   -> oppgave-mastere-<n>.json (4) og oppgave-klynger-<n>.json (4)

Agentene ser hele populasjonen (ikke bare utvalget), slik at rettingene er systematiske. Den nye målingen etterpå trekker nye utvalg med
nye frø og bruker nye agenter som ikke har sett denne runden.
"""
import collections, json, sys
from pathlib import Path

HER = Path(__file__).resolve().parent
TJ = HER.parents[1]
sys.path.insert(0, str(TJ / 'kommune-mastere'))
from tildeling import bygg_indeks, tildel  # noqa: E402

mastere, klynger = [], collections.OrderedDict()
for niva, fil in (('fylkeskommune', 'fylkeskommune-mastere.json'), ('statsforvalter', 'statsforvalter-mastere.json')):
    f = json.loads((TJ / fil).read_text(encoding='utf-8'))
    navn = {m['id']: m for m in f['mastere']} | {t['id']: t for t in f['tilleggstyper']}
    for m in f['mastere']:
        mastere.append({'gruppe': niva, **{k: m[k] for k in ('id', 'tittel', 'omrade', 'pliktart', 'rolle', 'formal', 'resultat', 'malgruppe', 'teller',
               'hjemmel_tekst', 'hjemler', 'hjemler_uloste', 'hjemmel_usikker', 'lokal_variasjon', 'lokal_pris', 'myndighetskilde', 'sentralisert', 'merknader')},
               'hjemler_eli': [f"{f['kilder'][h['kilde']].replace('https://lovdata.no/eli/', '').replace('/nor', '')} {h['eid']}" for h in m['hjemler']]})
    idx = bygg_indeks(f)
    sk = json.loads((HER.parent / f'skjema-{niva}.json').read_text(encoding='utf-8'))
    for s in sk['skjema']:
        mal, regel, _ = tildel(idx, s['handling_id'], s['navn'], s['klynge_id'])
        if not mal:
            continue
        k = klynger.setdefault((niva, s['klynge_id']), {'gruppe': niva, 'klynge': s['klynge_id'], 'eksempler': [], 'antall': 0,
                                                        'tildelt': [{'id': x, 'tittel': navn[x]['tittel'], 'lovpalagt': navn[x].get('lovpalagt', False)} for x in mal]})
        k['antall'] += 1
        if len(k['eksempler']) < 3 and s['navn'] not in [e['navn'] for e in k['eksempler']]:
            k['eksempler'].append({'navn': s['navn'], 'url': s.get('url')})
mal_liste = {}
for niva, fil in (('fylkeskommune', 'fylkeskommune-mastere.json'), ('statsforvalter', 'statsforvalter-mastere.json')):
    f = json.loads((TJ / fil).read_text(encoding='utf-8'))
    mal_liste[niva] = [{'id': m['id'], 'tittel': m['tittel'], 'pliktart': m['pliktart'], 'hjemmel': m['hjemmel_tekst']} for m in f['mastere']] + \
                      [{'id': t['id'], 'tittel': t['tittel'], 'pliktart': 'tillegg'} for t in f['tilleggstyper']] + \
                      [{'id': k['id'], 'tittel': k['tittel'], 'pliktart': 'klage (handling, ikke master)'} for k in f.get('klager', [])] + \
                      [{'id': k['id'], 'tittel': k['tittel'], 'pliktart': k['pliktart'] + ' (ikke master)'} for k in f.get('ikke_mastere', [])]
(HER / 'mal-liste.json').write_text(json.dumps(mal_liste, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
mastere.sort(key=lambda m: m['id'])
for i in range(4):
    (HER / f'oppgave-mastere-{i + 1}.json').write_text(json.dumps(mastere[i::4], ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
kl = list(klynger.values())
for i in range(4):
    (HER / f'oppgave-klynger-{i + 1}.json').write_text(json.dumps(kl[i::4], ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
print(len(mastere), 'mastere,', len(kl), 'klynger')

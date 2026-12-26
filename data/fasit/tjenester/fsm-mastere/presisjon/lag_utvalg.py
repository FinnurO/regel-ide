"""Trekker utvalgene for den uavhengige målingen av mastertjenestene til fylkeskommunene og statsforvalterne (docs/42 §7), med faste frø.

  python data/fasit/tjenester/fsm-mastere/presisjon/lag_utvalg.py [runde]

A. 60 av alle masterne (lovpålagte og kompetanser) i fylkeskommune-mastere.json og statsforvalter-mastere.json (frø 734211): hjemmel,
   variasjonsnivå og formål/resultat.
B. 60 av skjemaene som tildelingen gir en master eller en tilleggstype (frø 518377): er tildelingen riktig?
Runde 2 (ny, uavhengig måling etter rettingsrunden) bruker frøene 902157 og 376640 og skriver utvalg-*-2.json. Runde 3 (etter
rettingsrunde 2, bare nivå og skjemakobling) bruker 418093 og 660251 og skriver utvalg-*-3.json. Frøene er faste tall, ikke datoer. Agentene får bare utvalget og korpuset (les.py), ikke forarbeidet, juristrunden eller rettelser.json.
Tildelingen er den samme som i C# (kommune-mastere/tildeling.py, speilet i KommunemasterTjeneste.Tildel).
[Ny, oppfølgingen av #607 2026-12-25] Runde 4: skjemakoblingen etter mønsterrettingene, med nytt frø (583921) og 60 skjema PER GRUPPE (stratifisert,
to uavhengige trekk), og en kontrollmåling av hjemmelen for de masterne som er rettet etter måling 3 (ikke tilfeldig: alle som er rettet; se
KONTROLL nedenfor). Skriver utvalg-skjema-4.json og utvalg-mastere-4.json.
[Ny, måling 5 2026-12-25] Runde 5: ny uavhengig måling av fylkeskommunenes skjemakobling etter rettingene M6–M12, med nytt frø 847263 (valgt og
skrevet i repoet før trekningen, ikke brukt før) og 60 skjema bare for fylkeskommunene. I tillegg en kontrollmåling (ikke tilfeldig) av alle
masterne som står som usikre fordi de er rettet etter en måling (KONTROLL5). Skriver utvalg-skjema-5.json og utvalg-mastere-5.json.
"""
import json, random, sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TJ = MAPPE.parents[1]
sys.path.insert(0, str(TJ / 'kommune-mastere'))
from tildeling import bygg_indeks, tildel  # noqa: E402

FRO = {'1': (734211, 518377, ''), '2': (902157, 376640, '-2'), '3': (418093, 660251, '-3'), '4': (None, 583921, '-4'), '5': (None, 847263, '-5')}
# [Ny, runde 4] Masterne som er rettet etter måling 3: de ti fra #607 (ni hos statsforvalterne og fk:veg-skilt, som nå er Statens vegvesens tjeneste
# svv-serviceskilt i skiltforskriften.json) og to fra oppfølgingen (fk:dokumentasjon fikk § 9-49, sf:tvang-hol9 mistet klagedelen).
KONTROLL = ['sf:forurensning-tillatelse', 'sf:avfallsanlegg', 'sf:melding-bransje', 'sf:tilsyn-forurensning', 'sf:verneomrade', 'sf:lovlighetskontroll',
            'sf:kommunal-garanti', 'sf:grensejustering', 'sf:kantvegetasjon', 'fk:dokumentasjon', 'sf:tvang-hol9']
# [Ny, måling 5] Masterne som står som usikre i maling.json fordi de er rettet etter en måling (rettet_etter_malingen), lest før trekningen.
KONTROLL5 = ['fk:akvakultur-lokalitet', 'fk:skoleskyss', 'sf:digital-gravferdsmelding', 'sf:laksefiske', 'sf:melding-bransje', 'sf:privat-gravsted',
             'sf:teieplikt', 'sf:tvang-hol9', 'sf:utenlandske-treslag', 'sf:vergemal-voksen', 'sf:verneomrade']
# [Ny, kontrollmåling 6 2026-12-26] Masterne som står som usikre i maling.json fordi de er rettet etter kontrollmåling 5 (svar-maling-5.json), lest før
# målingen. Dimensjonene som gjaldt (rettet), står i KONTROLL6; agentene vurderer alle tre og vet ikke hvilken som er rettet.
KONTROLL6 = {'fk:skoleskyss': ['hjemmel', 'niva', 'formal_resultat'], 'fk:akvakultur-lokalitet': ['hjemmel'], 'sf:privat-gravsted': ['niva'],
             'sf:teieplikt': ['formal_resultat'], 'sf:digital-gravferdsmelding': ['formal_resultat'], 'sf:laksefiske': ['formal_resultat'],
             'sf:verneomrade': ['hjemmel']}
N = 60
GRUPPER = [('fylkeskommune', 'fylkeskommune-mastere.json'), ('statsforvalter', 'statsforvalter-mastere.json')]


def kort(niva, fasit, m):
    return {
        'id': m['id'], 'gruppe': niva, 'navn': m['tittel'], 'omrade': m['omrade'], 'pliktart': m['pliktart'], 'formal': m['formal'],
        'resultat': m['resultat'], 'malgruppe': m['malgruppe'], 'hjemmel': m['hjemmel_tekst'],
        'hjemler_i_korpuset': [f"{fasit['kilder'][h['kilde']].replace('https://lovdata.no/eli/', '').replace('/nor', '')} {h['eid']}" for h in m['hjemler']],
        'variasjonsniva': m['lokal_variasjon']['niva'], 'etikett': m['lokal_variasjon']['etikett'],
        'hjemmel_regional_forskrift': m['lokal_variasjon']['hjemmel_lokal_forskrift'], 'regional_pris': (m['lokal_pris'] or {}).get('hjemmel'),
        'myndighetskilde': m['myndighetskilde'],
    }


def runde4():
    """[Ny, oppfølgingen av #607] Stratifisert skjemautvalg (60 per gruppe) og kontrollutvalget av de rettede masterne."""
    _, FRO_B, SUFFIKS = FRO['4']
    ub, pop_per = [], {}
    rng = random.Random(FRO_B)
    for niva, fil in GRUPPER:
        fasit = json.loads((TJ / fil).read_text(encoding='utf-8'))
        indeks = bygg_indeks(fasit)
        navn = {m['id']: m for m in fasit['mastere']} | {t['id']: t for t in fasit['tilleggstyper']}
        pop = []
        for s_ in json.loads((MAPPE.parent / f'skjema-{niva}.json').read_text(encoding='utf-8'))['skjema']:
            mal, regel, _ = tildel(indeks, s_['handling_id'], s_['navn'], s_['klynge_id'])
            if mal:
                pop.append((s_, [navn[x] for x in mal], regel))
        pop.sort(key=lambda x: (x[0]['handling_id'], x[0]['aktor_id']))
        pop_per[niva] = len(pop)
        for s_, mal, regel in rng.sample(pop, min(N, len(pop))):
            ub.append({'id': s_['handling_id'], 'gruppe': niva, 'skjemanavn': s_['navn'], 'url': s_.get('url'), 'regel': regel,
                       'tildelt': [{'id': t['id'], 'tittel': t['tittel'], 'lovpalagt': t.get('lovpalagt', False), 'formal': t.get('formal'),
                                    'hjemmel': t.get('hjemmel_tekst')} for t in mal]})
    (MAPPE / f'utvalg-skjema{SUFFIKS}.json').write_text(json.dumps({'fro': FRO_B, 'n': len(ub), 'n_per_gruppe': N, 'populasjon': sum(pop_per.values()),
        'populasjon_per_gruppe': pop_per, 'stratifisert': True, 'utvalg': ub}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    ua = []
    for niva, fil in GRUPPER:
        fasit = json.loads((TJ / fil).read_text(encoding='utf-8'))
        ua += [kort(niva, fasit, m) for m in fasit['mastere'] if m['id'] in KONTROLL]
    svv = json.loads((TJ / 'skiltforskriften.json').read_text(encoding='utf-8'))
    t = svv['tjenester'][0]
    ua.append({'id': t['id'], 'gruppe': 'statlig (Statens vegvesen, tidligere fk:veg-skilt)', 'navn': t['tittel'], 'omrade': t['gruppe'], 'pliktart': 'kompetanse',
               'formal': None, 'resultat': t['resultat']['tittel'], 'malgruppe': t['malgruppe'], 'hjemmel': t['beskrivelse'],
               'hjemler_i_korpuset': [f"{svv['kilder'][h['kilde']].replace('https://lovdata.no/eli/', '').replace('/nor', '')} {h['eid']}" for h in t['hjemler']],
               'myndighetskilde': 'forskrift_tillagt', 'eier': 'Statens vegvesen (971032081)'})
    assert len(ua) == len(KONTROLL) + 1, 'en master i kontrollutvalget finnes ikke'
    (MAPPE / f'utvalg-mastere{SUFFIKS}.json').write_text(json.dumps({'fro': None, 'n': len(ua), 'populasjon': len(ua),
        'populasjon_beskrivelse': 'Kontrollmåling, ikke tilfeldig: alle masterne som er rettet etter måling 3 (#607 og oppfølgingen).', 'utvalg': ua},
        ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(f"Skjema: {len(ub)} ({pop_per}). Kontroll: {len(ua)} mastere.")


def runde5():
    """[Ny, måling 5] 60 skjema for fylkeskommunene (frø 847263) og kontrollutvalget KONTROLL5."""
    _, FRO_B, SUFFIKS = FRO['5']
    niva, fil = GRUPPER[0]
    fasit = json.loads((TJ / fil).read_text(encoding='utf-8'))
    indeks = bygg_indeks(fasit)
    navn = {m['id']: m for m in fasit['mastere']} | {t['id']: t for t in fasit['tilleggstyper']}
    pop = []
    for s_ in json.loads((MAPPE.parent / f'skjema-{niva}.json').read_text(encoding='utf-8'))['skjema']:
        mal, regel, _ = tildel(indeks, s_['handling_id'], s_['navn'], s_['klynge_id'])
        if mal:
            pop.append((s_, [navn[x] for x in mal], regel))
    pop.sort(key=lambda x: (x[0]['handling_id'], x[0]['aktor_id']))
    ub = [{'id': s_['handling_id'], 'gruppe': niva, 'skjemanavn': s_['navn'], 'url': s_.get('url'), 'regel': regel,
           'tildelt': [{'id': t['id'], 'tittel': t['tittel'], 'lovpalagt': t.get('lovpalagt', False), 'formal': t.get('formal'),
                        'hjemmel': t.get('hjemmel_tekst')} for t in mal]} for s_, mal, regel in random.Random(FRO_B).sample(pop, N)]
    (MAPPE / f'utvalg-skjema{SUFFIKS}.json').write_text(json.dumps({'fro': FRO_B, 'n': len(ub), 'n_per_gruppe': N, 'populasjon': len(pop),
        'populasjon_per_gruppe': {niva: len(pop)}, 'stratifisert': True, 'utvalg': ub}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    ua = []
    for niva_, fil_ in GRUPPER:
        f_ = json.loads((TJ / fil_).read_text(encoding='utf-8'))
        ua += [kort(niva_, f_, m) for m in f_['mastere'] if m['id'] in KONTROLL5]
    assert len(ua) == len(KONTROLL5), 'en master i kontrollutvalget finnes ikke'
    (MAPPE / f'utvalg-mastere{SUFFIKS}.json').write_text(json.dumps({'fro': None, 'n': len(ua), 'populasjon': len(ua),
        'populasjon_beskrivelse': 'Kontrollmåling, ikke tilfeldig: alle masterne som står som usikre fordi de er rettet etter en måling (maling.json).',
        'utvalg': ua}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(f"Skjema: {len(ub)} av {len(pop)} ({niva}). Kontroll: {len(ua)} mastere.")


def runde6():
    """[Ny, kontrollmåling 6 2026-12-26] Bare kontrollutvalget KONTROLL6 (ikke tilfeldig, ingen skjemamåling). Kommunedelen lages av
    kommune-mastere/presisjon/lag_utvalg_kontroll6.py."""
    ua = []
    for niva_, fil_ in GRUPPER:
        f_ = json.loads((TJ / fil_).read_text(encoding='utf-8'))
        ua += [kort(niva_, f_, m) for m in f_['mastere'] if m['id'] in KONTROLL6]
    assert len(ua) == len(KONTROLL6), 'en master i kontrollutvalget finnes ikke'
    (MAPPE / 'utvalg-mastere-6.json').write_text(json.dumps({'fro': None, 'n': len(ua), 'populasjon': len(ua),
        'populasjon_beskrivelse': 'Kontrollmåling, ikke tilfeldig: masterne som er rettet etter kontrollmåling 5 (maling.json).',
        'utvalg': ua}, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
    print(f"Kontroll: {len(ua)} mastere.")


def main():
    if len(sys.argv) > 1 and sys.argv[1] == '6':
        return runde6()
    if len(sys.argv) > 1 and sys.argv[1] == '5':
        return runde5()
    if len(sys.argv) > 1 and sys.argv[1] == '4':
        return runde4()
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

"""Bygger juristutvalget for KI-aktørsveipet: stratifisert per klasse, deterministisk (seed i md5-sorteringen), med tre forekomster per navn."""
import json, subprocess, sys, hashlib
rapport = json.load(open(sys.argv[1], encoding='utf-8'))
ut = sys.argv[2]
ANTALL = {'b': 999, 'c': 999, 'a': 12, 'd': 12, 'e': 16}
def hashsort(navn): return hashlib.md5(('aktorsveip-1207:' + navn).encode()).hexdigest()
def psql(sql):
    r = subprocess.run(['podman', 'exec', '-i', 'regel-ide-postgres-1', 'psql', '-U', 'postgres', '-d', 'regelide_aktorsveip', '-At', '-F', '\t', '-c', sql],
                       capture_output=True, text=True, encoding='utf-8')
    return [l.split('\t') for l in r.stdout.splitlines() if l]
kort = []
for klasse, liste in [('a', rapport['kjente']), ('b', rapport['nye']), ('c', rapport['utgatte']), ('d', rapport['ikkeAktorer']), ('e', rapport['tvetydige'])]:
    if klasse == 'a': liste = [r for r in liste if r['regel'] in ('A1', 'A2', 'A4', 'A5')]
    valgt = sorted(liste, key=lambda r: hashsort(r['navn']))[:ANTALL[klasse]]
    for r in valgt:
        navn = r['navn'].replace("'", "''")
        rader = psql(f"""select regexp_replace(coalesce(r.kortnavn, r.tittel), E'[\n\t\r]', ' ', 'g'), n.eid, regexp_replace(substring(n.tekst from greatest(1, strpos(n.tekst, '{navn}') - 250) for 600), E'[\n\t\r]', ' ', 'g')
            from rettskilde_noder n join rettskilder r on r."Id" = n.rettskilde_id
            where r.entitetsstatus = 'gjeldende' and r.virksomhet_id is null and n.entitetsstatus = 'gjeldende' and not n.opphevet
              and n.tekst ~ ('(^|[^[:alpha:]-])' || '{navn}' || 's?($|[^[:alpha:]])')
            order by md5(n."Id"::text || 'aktorsveip') limit 3""")
        aktor = None
        if r.get('virksomhetId'):
            a = psql(f"""select navn, coalesce(organisasjonsnummer,''), coalesce(livsstatus,'') from virksomheter where "Id" = '{r['virksomhetId']}'""")
            aktor = {'registernavn': a[0][0], 'orgnr': a[0][1] or None, 'livsstatus': a[0][2] or None} if a else None
        kort.append({
            'id': f"{klasse}{len([k for k in kort if k['klasse'] == klasse]) + 1:02d}", 'klasse': klasse, 'navn': r['navn'],
            'forekomster': r['forekomster'], 'rettskilder': r['rettskilder'],
            'forslag': {'regel': r['regel'], 'grunn': r['grunn'], 'orgnr': r.get('orgnr'), 'registernavn': r.get('registernavn'),
                        'kjent_aktor': aktor, 'generisk_navneform_finnes': bool(r.get('generiskNavneform'))},
            'eksempler': [{'rettskilde': t, 'eid': e, 'utdrag': x} for t, e, x in rader],
        })
json.dump({'beskrivelse': 'KI-aktørsveipet, juristutvalg 2026-12-07 (stratifisert per klasse a–e; b og c alle, a/d/e utvalg sortert på md5 med seed aktorsveip-1207)',
           'kort': kort}, open(ut, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(kort), {k: len([x for x in kort if x['klasse'] == k]) for k in 'abcde'})

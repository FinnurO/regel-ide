"""Juristutvalget for oppfølgeren til KI-aktørsveipet (prosjekteierens avgjørelse 2026-12-07): ALLE navn i de nye klassene B2, C2, E9 og E10 og de tre
rettingene G1, J1 og J2, med opptil tre forekomster per navn. Kjøres mot kopien etter tørrkjøringen:

  python utvalg2.py <tørrkjøringsrapport.json> <ut.json> <database>
"""
import hashlib, json, subprocess, sys

rapport = json.load(open(sys.argv[1], encoding='utf-8'))
ut, database = sys.argv[2], sys.argv[3]


def psql(sql):
    r = subprocess.run(['podman', 'exec', '-i', 'regel-ide-postgres-1', 'psql', '-U', 'postgres', '-d', database, '-At', '-F', '\t', '-c', sql],
                       capture_output=True, text=True, encoding='utf-8')
    return [l.split('\t') for l in r.stdout.splitlines() if l]


def eksempler(navn):
    n = navn.replace("'", "''")
    return [{'rettskilde': t, 'eid': e, 'utdrag': x} for t, e, x in psql(
        f"""select regexp_replace(coalesce(r.kortnavn, r.tittel), E'[\\\\n\\\\t\\\\r]', ' ', 'g'), n.eid,
                   regexp_replace(substring(n.tekst from greatest(1, strpos(n.tekst, '{n}') - 250) for 600), E'[\\\\n\\\\t\\\\r]', ' ', 'g')
            from rettskilde_noder n join rettskilder r on r."Id" = n.rettskilde_id
            where r.entitetsstatus = 'gjeldende' and r.virksomhet_id is null and n.entitetsstatus = 'gjeldende' and not n.opphevet
              and n.tekst ~ ('(^|[^[:alpha:]-])' || '{n}' || 's?($|[^[:alpha:]])')
            order by md5(n."Id"::text || 'aktorsveip2') limit 3""")]


kort = []
rader = rapport['nye'] + rapport['utgatte'] + rapport['tvetydige']
for regel, klasse in [('B2', 'b2'), ('C2', 'c2'), ('E9', 'e9'), ('E10', 'e10')]:
    for r in sorted([r for r in rader if r['regel'] == regel], key=lambda r: -r['forekomster']):
        kort.append({'id': f"{klasse}-{len([k for k in kort if k['klasse'] == klasse]) + 1:02d}", 'klasse': klasse, 'navn': r['navn'],
                     'forekomster': r['forekomster'], 'rettskilder': r['rettskilder'],
                     'forslag': {'regel': r['regel'], 'grunn': r['grunn']}, 'eksempler': eksempler(r['navn'])})
for i, linje in enumerate(rapport.get('rettinger', [])):
    kort.append({'id': f"r-{i + 1:02d}", 'klasse': 'retting', 'navn': linje.split(':')[0], 'forslag': {'regel': linje.split(':')[0], 'grunn': linje},
                 'eksempler': []})
json.dump({'beskrivelse': 'KI-aktørsveipet, oppfølgeren 2026-12-07: alle navn i B2, C2, E9 og E10 og rettingene (G1, J1, J2). Ikke et utvalg.',
           'kort': kort}, open(ut, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(len(kort), {k: len([x for x in kort if x['klasse'] == k]) for k in ['b2', 'c2', 'e9', 'e10', 'retting']})

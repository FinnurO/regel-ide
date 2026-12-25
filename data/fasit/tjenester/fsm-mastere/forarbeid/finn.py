import json,sys
sys.stdout.reconfigure(encoding='utf-8')
R=json.load(open('rettskilder.json',encoding='utf-8'))
for p in sys.argv[1:]:
    m=[x for x in R if p.lower() in (x['tittel'] or '').lower() or p.lower() in (x['kortnavn'] or '').lower()]
    m.sort(key=lambda x:len(x['tittel'] or ''))
    print('##',p,len(m))
    for x in m[:6]: print('   ',(x['tittel'] or '')[:85],'[',(x['eli'] or '-').replace('https://lovdata.no/eli/','').replace('/nor',''),'' if x['har'] else 'REF',']')

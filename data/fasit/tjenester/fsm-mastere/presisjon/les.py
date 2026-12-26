"""Leser paragrafer i korpuset for måleagentene (docs/42 §7). Bare SELECT mot den delte basen; ingen lovdata.no.

  python les.py finn <ord i tittel eller korttittel>          -> rettskildene som passer (eli-del, tittel)
  python les.py p <eli-del> <paragraf> [<paragraf> ...]        -> paragrafteksten, f.eks.  p lov/2023/06/09/30 29-1 18-3
  python les.py g <eli-del> <regex>                           -> setninger som passer, med paragrafnummer
  python les.py h <eli-del>                                   -> paragrafene med overskrift
  python les.py t <eli-del> [<fra-tegn>]                      -> hele teksten (20 000 tegn om gangen), også for vedtak uten paragrafer
                                                                 [Ny, kontrollmåling 6 2026-12-26]

<eli-del> er delen av ELI-en mellom «/eli/» og «/nor», for eksempel lov/2005/06/17/64 eller forskrift/2024/06/03/900.
"""
import json, os, pathlib, re, subprocess, sys
import xml.etree.ElementTree as ET
sys.stdout.reconfigure(encoding='utf-8')
NS = '{http://docs.oasis-open.org/legaldocml/ns/akn/3.0}'
C = pathlib.Path(__file__).parent / 'cache'; C.mkdir(exist_ok=True)


def q(sql):
    env = dict(os.environ, MSYS_NO_PATHCONV='1')
    w = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(['podman', 'exec', '-i', 'regel-ide-postgres-1', 'psql', '-U', 'postgres', '-d', 'regelide', '-At', '-v', 'ON_ERROR_STOP=1'],
                       input=w.encode('utf-8'), capture_output=True, env=env)
    if r.returncode: raise SystemExit(r.stderr.decode('utf-8', 'replace'))
    return json.loads('\n'.join(l for l in r.stdout.decode('utf-8').splitlines() if l.strip() not in ('SET', 'BEGIN', 'COMMIT')))


def last(e):
    f = C / (e.replace('/', '_') + '.xml')
    if not f.exists():
        x = q(f"select akn_xml from rettskilder where eli='https://lovdata.no/eli/{e}/nor' and entitetsstatus='gjeldende'")
        if not x or not x[0]['akn_xml']: raise SystemExit(f'Ikke i korpuset (eller uten tekst): {e}')
        f.write_text(x[0]['akn_xml'], encoding='utf-8')
    return ET.fromstring(f.read_text(encoding='utf-8'))


def txt(e): return re.sub(r'\s+', ' ', ''.join(e.itertext())).strip()


def nr(a):
    n = a.find(NS + 'num'); return (n.text or '').replace('§', '').strip() if n is not None else ''


m = sys.argv[1]
if m == 'finn':
    s = ' '.join(sys.argv[2:]).replace("'", "''")
    for r in q(f"select replace(replace(eli,'https://lovdata.no/eli/',''),'/nor','') e, tittel, kortnavn, ikraft_status from rettskilder where entitetsstatus='gjeldende' and (tittel ilike '%{s}%' or kortnavn ilike '%{s}%') order by length(tittel) limit 15"):
        print(r['e'], '|', r['tittel'], '|', r['kortnavn'] or '', '|', r['ikraft_status'] or '')
    sys.exit()
rot = last(sys.argv[2])
if m == 't':
    fra = int(sys.argv[3]) if len(sys.argv) > 3 else 0
    t = txt(rot); print(t[fra:fra + 20000]); print(f'\n[{fra}–{min(fra + 20000, len(t))} av {len(t)} tegn]'); sys.exit()
for a in rot.iter(NS + 'article'):
    n = nr(a); h = a.find(NS + 'heading'); h = txt(h) if h is not None else ''
    if m == 'h': print(n, h)
    elif m == 'p' and n.replace(' ', '') in [x.replace(' ', '') for x in sys.argv[3:]]: print(txt(a)[:6000]); print()
    elif m == 'g':
        for s in re.split(r'(?<=[.;])\s', txt(a)):
            if re.search(sys.argv[3], s, re.I): print(n, h, '|', s[:500])

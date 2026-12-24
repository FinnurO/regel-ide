import sys, re, json, pathlib, xml.etree.ElementTree as ET
from hent import q
NS='{http://docs.oasis-open.org/legaldocml/ns/akn/3.0}'
CACHE=pathlib.Path(__file__).parent/'cache'; CACHE.mkdir(exist_ok=True)
def doc(pat):
    rows=q(f"select tittel,eli,ikraft_status from rettskilder where (tittel ilike '{pat}' or kortnavn ilike '{pat}') and entitetsstatus='gjeldende' and akn_xml is not null order by length(tittel) limit 5")
    if not rows: return None,None
    r=rows[0]; key=re.sub(r'\W','_',r['eli'])
    f=CACHE/(key+'.xml')
    if not f.exists():
        x=q(f"select akn_xml from rettskilder where eli='{r['eli']}' and entitetsstatus='gjeldende'")[0]['akn_xml']; f.write_text(x,encoding='utf-8')
    return r, ET.fromstring(f.read_text(encoding='utf-8'))
def txt(e): return re.sub(r'\s+',' ',''.join(e.itertext())).strip()
def arts(root):
    for a in root.iter(NS+'article'):
        n=a.find(NS+'num'); yield (n.text if n is not None else ''), a
if __name__=='__main__':
    pat=sys.argv[1]; mode=sys.argv[2]
    r,root=doc(pat); print('##',r and r['tittel'], r and r['ikraft_status'])
    if root is None: sys.exit()
    if mode=='p':
        want=set(sys.argv[3:])
        for n,a in arts(root):
            if n.replace('§','').strip() in want: print(txt(a)[:int(__import__('os').environ.get('MAX','3000'))]); print()
    elif mode=='g':
        rx=re.compile(sys.argv[3],re.I)
        for n,a in arts(root):
            for p in a.iter(NS+'paragraph'):
                t=txt(p)
                if rx.search(t): print(n,'|',t[:600])
            if not list(a.iter(NS+'paragraph')):
                t=txt(a)
                if rx.search(t): print(n,'|',t[:600])
    elif mode=='h':
        for n,a in arts(root):
            h=a.find(NS+'heading'); print(n, h.text if h is not None else '')

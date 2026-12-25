import sys,re,pathlib,xml.etree.ElementTree as ET
sys.stdout.reconfigure(encoding='utf-8')
NS='{http://docs.oasis-open.org/legaldocml/ns/akn/3.0}'
C=pathlib.Path(__file__).parent/'cache'
def txt(e): return re.sub(r'\s+',' ',''.join(e.itertext())).strip()
_c={}
def arts(e):
    if e in _c: return _c[e]
    f=C/('https___lovdata_no_eli_'+e.replace('/','_')+'_nor.xml')
    if not f.exists(): _c[e]=None; return None
    r=ET.fromstring(f.read_text(encoding='utf-8')); d={}
    for a in r.iter(NS+'article'):
        n=a.find(NS+'num'); n=(n.text or '').replace('§','').strip() if n is not None else ''
        d[n]=txt(a)
    _c[e]=d; return d
def para(e,p):
    d=arts(e)
    if d is None: return None
    return d.get(p)
if __name__=='__main__':
    # args: eli:par:regex ...
    for s in sys.argv[1:]:
        e,p,rx=s.split("|",2)
        t=para(e,p)
        if t is None: print('##',e,p,'-> IKKE FUNNET' if arts(e) is not None else '-> IKKE I CACHE'); continue
        hits=[x for x in re.split(r'(?<=[.;])\s',t) if re.search(rx,x,re.I)] if rx else [t[:300]]
        print('##',e,p,'|',(' … '.join(h[:260] for h in hits[:3])) or ('(ingen treff på '+rx+') '+t[:200]))

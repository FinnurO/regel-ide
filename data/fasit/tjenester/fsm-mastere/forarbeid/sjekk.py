import hashlib,os,sys,re,pathlib,xml.etree.ElementTree as ET
sys.stdout.reconfigure(encoding='utf-8')
NS='{http://docs.oasis-open.org/legaldocml/ns/akn/3.0}'
# [ENDRET, fsg-generatoren 2026-12-26, docs/42 §3] Mappa kan settes med FSM_CACHE (kontrollen sjekk_reproduserbar.py bruker en tom mappe).
C=pathlib.Path(os.environ.get('FSM_CACHE') or pathlib.Path(__file__).parent/'cache')
def txt(e): return re.sub(r'\s+',' ',''.join(e.itertext())).strip()
_c={}
# ELI-er som ikke finnes som gjeldende rettskilde med tekst i korpuset (satt av sikre()).
IKKE_I_KORPUS=set()
def fil(e): return C/('https___lovdata_no_eli_'+e.replace('/','_')+'_nor.xml')
def sikre(elis):
    """[Ny, fsg-generatoren 2026-12-26, docs/42 §3] Gjør cachen lik korpuset for disse ELI-ene (eli-del, f.eks. lov/2023/06/09/30).

    Generatoren var ikke reproduserbar (#617): cachen er gitignorert og ble fylt for hånd med prefetch.py. En ELI som manglet i cachen, ga
    stille status «ikke_i_cache» og hjemmel_usikker = true, og en fil som var hentet før korpuset ble oppdatert, ble aldri hentet på nytt.
    Nå sammenlignes md5 av hver fil med md5(akn_xml) i basen (én SELECT), og det som mangler eller er ulikt, hentes. Det som ikke finnes i
    korpuset, havner i IKKE_I_KORPUS og får ingen fil. Resultatet avhenger da bare av repoet og korpuset, ikke av hva som ligger lokalt."""
    from hent import q
    elis=sorted(set(elis))
    if not elis: return
    C.mkdir(parents=True,exist_ok=True)
    lit=','.join("'https://lovdata.no/eli/"+e.replace("'","''")+"/nor'" for e in elis)
    rader={r['eli']:r['md5'] for r in q(f"select eli, md5(akn_xml) md5 from rettskilder where entitetsstatus='gjeldende' and akn_xml is not null and eli in ({lit})")}
    for e in elis:
        f=fil(e); m=rader.get('https://lovdata.no/eli/'+e+'/nor')
        if m is None:
            IKKE_I_KORPUS.add(e)
            if f.exists(): f.unlink()
            continue
        if f.exists() and hashlib.md5(f.read_bytes()).hexdigest()==m: continue
        x=q(f"select akn_xml from rettskilder where eli='https://lovdata.no/eli/{e}/nor' and entitetsstatus='gjeldende' and akn_xml is not null")
        b=x[0]['akn_xml'].encode('utf-8')
        assert hashlib.md5(b).hexdigest()==m, f'{e}: teksten endret seg under hentingen'
        f.write_bytes(b)  # bytes, ikke write_text: på Windows ville linjeskiftene blitt CRLF og md5 ulik
    _c.clear()
def arts(e):
    if e in _c: return _c[e]
    f=fil(e)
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

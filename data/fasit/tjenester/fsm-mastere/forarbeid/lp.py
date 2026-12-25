# Lokal paragrafleser fra cache: python lp.py <eli-del f.eks. lov/2023/06/09/30> h|p <nr..>|g <regex>
import sys,re,pathlib,xml.etree.ElementTree as ET
sys.stdout.reconfigure(encoding='utf-8')
NS='{http://docs.oasis-open.org/legaldocml/ns/akn/3.0}'
C=pathlib.Path(__file__).parent/'cache'
def load(e):
    f=C/('https___lovdata_no_eli_'+e.replace('/','_')+'_nor.xml')
    if not f.exists():
        from hent import q
        x=q(f"select akn_xml from rettskilder where eli='https://lovdata.no/eli/{e}/nor' and entitetsstatus='gjeldende'")
        if not x or not x[0]['akn_xml']: print('IKKE I KORPUS',e); sys.exit()
        f.write_text(x[0]['akn_xml'],encoding='utf-8')
    return ET.fromstring(f.read_text(encoding='utf-8'))
def txt(e): return re.sub(r'\s+',' ',''.join(e.itertext())).strip()
r=load(sys.argv[1]); m=sys.argv[2]
for a in r.iter(NS+'article'):
    n=(a.find(NS+'num').text or '') if a.find(NS+'num') is not None else ''
    h=a.find(NS+'heading'); h=txt(h) if h is not None else ''
    if m=='h': print(n,h)
    elif m=='p' and n.replace('§','').strip() in sys.argv[3:]: print(txt(a)[:int(sys.argv[-1]) if sys.argv[-1].startswith('max') is False and False else 2500]); print()
    elif m=='g':
        t=txt(a)
        if re.search(sys.argv[3],t,re.I):
            for s in re.split(r'(?<=[.;])\s',t):
                if re.search(sys.argv[3],s,re.I): print(n,h,'|',s[:400])

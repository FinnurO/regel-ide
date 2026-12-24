import pathlib,sys
from hent import q
C=pathlib.Path('cache')
L=sys.argv[1:]
for e in L:
    f=C/('https___lovdata_no_eli_'+e.replace('/','_')+'_nor.xml')
    if f.exists(): continue
    try:
        x=q(f"select akn_xml from rettskilder where eli='https://lovdata.no/eli/{e}/nor' and entitetsstatus='gjeldende'")
        if x and x[0]['akn_xml']: f.write_text(x[0]['akn_xml'],encoding='utf-8'); print('ok',e,flush=True)
        else: print('MANGLER',e,flush=True)
    except Exception as ex: print('FEIL',e,str(ex)[:100],flush=True)

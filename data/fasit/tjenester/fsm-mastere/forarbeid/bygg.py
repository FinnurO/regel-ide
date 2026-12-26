# Bygger fsm-*-kandidater.json fra kand_fk/kand_sf + rapportene (skjemaene) + korpus-cache. Ingen DB-skriving, ingen KI.
import json, re, sys, collections, importlib
sys.stdout.reconfigure(encoding='utf-8')
import sjekk
from sjekk import para, arts
import rett
# [ENDRET, byggesaken 2026-12-25] Stiene er relative til repoet (forarbeidet lå i scratchpaden).
import pathlib
S = str(pathlib.Path(__file__).parent) + '/'
R = str(pathlib.Path(__file__).resolve().parents[3] / 'skjema' / 'rapport') + '/'

TILLEGG = {
 'fk': [
  ('fk-t:kultur', 'Kulturtilskot, kulturfond og stipend til kunstnarar', r'kultur|kunst|festival|stipend for|husflid|tradisjon|spaserstokken|samproduksjon|figurteater|musikk|formidlingsturne|møremusikar|skaparverkstad|cowork|kystkultur|kulturarv|verneverdige kulturminner|ung kultur|bibliotek'),
  ('fk-t:idrett', 'Idrettstilskot og idrettsstipend', r'idrett|kunstgress'),
  ('fk-t:frivillig-folkehelse', 'Tilskot til frivilligheit, folkehelse og inkludering', r'frivillig|folkehelse|inkludering|utenforskap|lavterskel|livsmestring|rus|ulf|liv og røre|redningsplanken|ungdomskassa|sommerjobb|frisklivs|tilgjengelighet'),
  ('fk-t:naering', 'Næringstilskot og regionale utviklingsfond', r'nærings|kystutviklingsfond|rekrutterings- og kvotefond|melkekvotefond|lokal mat|interreg|fundament|mentor|etablereropplæring|tette tak|kreativ næring|troms holding|havbruksnæringen'),
  ('fk-t:trafikksikkerhet', 'Tilskot til trafikktryggleik', r'trafikksikker|gående og syklende|skolevegtiltak|valgfag trafikk|vegetasjonsrydding'),
  ('fk-t:kompetanse', 'Kompetanse- og utviklingsmidlar (fag- og yrkesopplæring, høgare utdanning)', r'dekomp|kompetanseutvikling|hospitering|masterstipend|tilretteleggingsmidler for oppl|driftstilskudd til høyere|fleire læreplasser|flerårige samarbeidsavtaler|videreutdanning|stimuleringsmidler'),
  ('fk-t:prisar', 'Prisar og nominasjonar', r'pris|nominasjon|årets lærling|årets lærebedrift|kandidat til|forslag (på|til) kandidat|forslag til mottaker'),
  ('fk-t:ombod', 'Ombod (mobbeombod, oppvekstombod, NAV-ombod)', r'ombud|ombod'),
  ('fk-t:fagskole-eigar', 'Studentvedtak og kurs ved fylkeskommunalt eigde fagskolar (eigarrolle)', r'(?!)'),
  ('fk-t:leige', 'Utleige av bustad og lokale', r'leie av fylkeskommunal bolig'),
 ],
 'sf': [
  ('sf-t:tilskudd-kommune', 'Statlege tilskot til kommunar og prosjekt (barnevern, helse, rus, kompetanse, skjønnsmidlar)', r'stimuleringsmid|kompetanse- og tenesteutvikling|prosjektskjønn|act|rusarbeid|videreutdanning|vidareutdanning|tilskotsordningar på landbruk'),
  ('sf-t:landbrukstilskudd', 'Landbrukstilskot der kommunen gjer vedtaket (statsforvaltaren informerer)', r'avløysing|avløsning|beitelag|spreieareal|regionalt miljøtilskot|skogskader|planting|utgreiings- og tilrettelegging|vilttiltak'),
 ]}

def norm(n):
    n = n.lower()
    n = re.sub(r'\((bokmål|nynorsk|bm|nn|papirskjema|pdf|word|vedlegg)\)', '', n)
    n = re.sub(r'\s*[-–]\s*(bokmål|nynorsk)\s*$', '', n)
    n = re.sub(r'\b(20\d\d(/20\d\d|-20\d\d)?)\b', '', n)
    return re.sub(r'\s+', ' ', n).strip(' -–:')

def bygg(gruppe, kilde, modul, ut, ut_mappe=None):
    # [ENDRET, fsg-generatoren 2026-12-26, docs/42 §3] ut_mappe: hvor kandidatfila skrives (sjekk_reproduserbar.py skriver i en midlertidig mappe).
    M = importlib.import_module(modul); K = M.K
    forst = rett.anvend(gruppe, K)
    # [Ny, fsg-generatoren 2026-12-26] Cachen gjøres lik korpuset før kontrollen, så resultatet ikke avhenger av hva som tilfeldigvis ligger i
    # forarbeid/cache (årsaken til at #617 måtte lappe fasitfilene for hånd).
    sjekk.sikre({eli for c in K for eli, _ in c['kontroll']})
    KM = sorted(K, key=lambda c: 0 if c['id'] in getattr(M, 'FORST', []) else 1)
    rap = json.load(open(R + kilde + '.json', encoding='utf-8'))['Resultater']
    tildelt = collections.defaultdict(list); tillegg = collections.defaultdict(list); intern = []; ikke = []; feil = []
    for r in rap:
        tekst = (r['Navn'] + ' | ' + (r.get('Tema') or '')).lower()
        akt = sorted({a.get('Id') or a.get('Navn') or a.get('Utfall') for a in r['Aktorer']})
        rec = dict(raa_aktorer=[(a.get('Id'), a.get('HandlingId')) for a in r['Aktorer'] if a.get('Utfall') == 'aktor' and a.get('Id') and a.get('HandlingId')],
                   navn=r['Navn'], tema=r.get('Tema'), art=r['Art'], aktorer=akt, aktor_navn=sorted({a.get('Navn') or a.get('Utfall') for a in r['Aktorer']}),
                   hjemmel_rapport='; '.join(f"{h.get('Kortnavn') or h.get('Rettskilde')} {h.get('Etikett')}" for h in r['Hjemler']), url=r.get('Url'))
        treff = None
        for mal, frx in forst:
            if re.search(frx, tekst, re.I):
                if mal == 'intern': intern.append(rec)
                elif mal == 'feil_gruppe': feil.append(rec)
                elif mal == 'ikke_plassert': ikke.append(rec)
                elif mal.startswith('tillegg:'): tillegg[mal[8:]].append(rec)
                else: tildelt[mal].append(rec)
                treff = mal; break
        if treff: continue
        if r['Art'] == 'tilskudd' or re.search(r'tilskudd|tilskot|stipend|fond|pris|ombud', tekst):
            for c in KM:
                if c['art'] in ('plikt','kompetanse','tillegg') and c['rx'] != r'(?!)' and re.search(c['rx'], tekst, re.I) and (c.get('rolle') == 'tilskudd' or c['id'] in ('fk:tt','fk:laerlingtilskudd','fk:fagskole','sf:partistotte','sf:trossamfunn','sf:rovvilt-ftt','sf:skogfond','sf:produksjonssvikt','sf:tilskudd-natur','sf:vergemal-voksen','sf:rovvilt-erstatning','fk:kml-tilskudd-freda','fk:friluftsliv','fk:tilretteleggingsmidler-landbruk','sf:representant-ema')):
                    treff = c['id']; break
            if not treff:
                for tid, tnavn, trx in TILLEGG[gruppe]:
                    if re.search(trx, tekst, re.I): tillegg[tid].append(rec); treff = tid; break
        if not treff and r['Art'] == 'intern' and not re.search(r'lærebedrift|læreplass|prøvenemn|fagbrev|fagskole|skolemiljø', tekst):
            intern.append(rec); continue
        if not treff:
            for c in KM:
                if c['rx'] != r'(?!)' and re.search(c['rx'], tekst, re.I): treff = c['id']; tildelt[c['id']].append(rec); break
            else:
                for tid, tnavn, trx in TILLEGG[gruppe]:
                    if re.search(trx, tekst, re.I): tillegg[tid].append(rec); treff = tid; break
        elif treff in [c['id'] for c in K]:
            tildelt[treff].append(rec)
        if not treff:
            if re.search(r'(^|\W)test|demo|testexcel|grunnerverv|dokumentasjonsskjema|uttalelse til dispensasjon|yrkesskadeforsikring|interpellasjon|skriftlige spørsmål|skade på (eiendom|kjøretøy)|portering|veiledninger forsvaret|foresatt|pårørende|kontaktinformasjon til foresatte|samtykke|dispensasjon fra streik|deling av informasjon|turnustjeneste|sensitive arter', tekst) or r['Art'] in ('annet',) and re.search(r'registrering|erklæring', tekst):
                intern.append(rec)
            else:
                ikke.append(rec)
    # [Ny, byggesaken 2026-12-25] Målet for hver rad, for lag_fsm_mastere.py (hver rad ligger i nøyaktig én bøtte).
    for k_, v_ in tildelt.items():
        for x in v_: x['mal'] = 'master:' + k_
    for k_, v_ in tillegg.items():
        for x in v_: x['mal'] = 'tillegg:' + k_
    for x in intern: x['mal'] = 'intern'
    for x in feil: x['mal'] = 'feil_gruppe'
    for x in ikke: x['mal'] = 'ikke_plassert'
    rader = [x for v_ in list(tildelt.values()) + list(tillegg.values()) + [intern, feil, ikke] for x in v_]
    out = []
    for c in K:
        recs = tildelt.get(c['id'], [])
        kl = collections.defaultdict(list)
        for x in recs: kl[norm(x['navn'])].append(x)
        klynger = sorted([dict(klynge=n, skjema=len(v), enheter=len({a for x in v for a in x['aktorer']}), eksempel=v[0]['navn'],
                               hjemmel_rapport=sorted({x['hjemmel_rapport'] for x in v if x['hjemmel_rapport']})[:3]) for n, v in kl.items()], key=lambda d: -d['skjema'])
        kontroll = []
        usikker = c['usikker'] if 'usikker' in c else ('hjemmel_usikker' in (c.get('merknad') or '') or not c['kontroll'])
        for eli, p in c['kontroll']:
            t = para(eli, p)
            # [ENDRET, fsg-generatoren 2026-12-26] «ikke_i_cache» kan ikke lenger skje: etter sjekk.sikre mangler fila bare når kilden ikke er i korpuset.
            st = 'funnet' if t else ('paragraf_ikke_funnet' if arts(eli) is not None else 'ikke_i_korpus')
            if not t: usikker = True
            kontroll.append(dict(eli='https://lovdata.no/eli/' + eli + '/nor', paragraf='§ ' + p, status=st, utdrag=(t or '')[:180]))
        d = {k: c.get(k) for k in ('id','navn','omrade','art','rolle','malgruppe','formal','resultat','hjemmel','sentralisert','merknad')}
        d['hjemmel_kontroll'] = kontroll
        d['hjemmel_usikker'] = usikker
        d['pliktart'] = c['art']
        d['jurist_funn'] = c.get('jurist', [])
        if c.get('id_opphavleg'): d['id_opphavleg'] = c['id_opphavleg']
        d['teller_som_kompetansetjeneste'] = c['art'] == 'kompetanse' and c.get('rolle') not in ('styring',) and c.get('malgruppe', 'innbygger') not in ('kommune', 'gravplassmyndighet', 'institusjon', 'folkevalde')
        d['teller_som_lovpalagt_tjeneste'] = c['art'] == 'plikt' and c.get('rolle') not in ('styring',) and c.get('malgruppe', 'innbygger') not in ('kommune', 'gravplassmyndighet', 'institusjon', 'folkevalde')
        d['lokal_variasjon'] = dict(niva=c['niva'], hjemmel_lokal_forskrift=c['lf'], lokal_pris=c['pris'])
        d['myndighetskilde'] = c['mk']
        d['skjemaklynger'] = klynger
        d['antall_skjema'] = len(recs)
        d['antall_enheter'] = len({a for x in recs for a in x['aktorer']})
        d['enheter'] = sorted({a for x in recs for a in x['aktor_navn']})
        d['ytre_lister'] = dict(kostra=c.get('kostra')) if gruppe == 'fk' else {}
        out.append(d)
    til = [dict(id=tid, navn=tn, ikke_lovpalagt=True, antall_skjema=len(tillegg[tid]), antall_enheter=len({a for x in tillegg[tid] for a in x['aktorer']}),
                eksempler=sorted({x['navn'] for x in tillegg[tid]})[:12]) for tid, tn, _ in TILLEGG[gruppe]]
    teller = collections.Counter(c['pliktart'] for c in out)
    sam = dict(kandidater=len(out), per_art=dict(teller), per_rolle_lovpalagt=dict(collections.Counter(c['rolle'] for c in out if c['teller_som_lovpalagt_tjeneste'])),
               sentralisert=sum(1 for c in out if c.get('sentralisert')), lovpalagte_tjenester=sum(1 for c in out if c['teller_som_lovpalagt_tjeneste']),
               kompetansetjenester=sum(1 for c in out if c['teller_som_kompetansetjeneste']),
               skjema_feil_gruppe=len(feil),
               per_niva=dict(collections.Counter(c['lokal_variasjon']['niva'] for c in out if c['pliktart'] in ('plikt','kompetanse'))),
               per_myndighetskilde=dict(collections.Counter(c['myndighetskilde'] for c in out if c['pliktart'] in ('plikt','kompetanse'))),
               hjemmel_usikker=sum(1 for c in out if c['hjemmel_usikker'] and c['pliktart'] in ('plikt','kompetanse')),
               skjema_i_kilden=len(rap), skjema_til_master=sum(c['antall_skjema'] for c in out if c['pliktart'] in ('plikt','kompetanse')),
               skjema_til_intern_eller_aktorplikt=sum(c['antall_skjema'] for c in out if c['pliktart'] not in ('plikt','kompetanse','tillegg')) + len(intern),
               skjema_til_tillegg=sum(len(v) for v in tillegg.values()) + sum(c['antall_skjema'] for c in out if c['pliktart']=='tillegg'),
               skjema_ikke_plassert=len(ikke),
               plikter_uten_skjema=sum(1 for c in out if c['pliktart'] in ('plikt','kompetanse') and c['antall_skjema']==0))
    doc = dict(beskrivelse=f'Forarbeid: mastertjenester for gruppen «{gruppe}». Maskinelt foreslått og kontrollert mot korpuset (bare lesing). Ikke godkjent.',
               kilde=kilde, dato='2026-12-25', sammendrag=sam, kandidater=out, tilleggstyper=til,
               ikke_tjeneste_skjema=sorted({x['navn'] for x in intern}), skjema_feil_gruppe=[dict(navn=x['navn'], aktorer=x['aktor_navn']) for x in feil], ikke_plassert=[dict(navn=x['navn'], tema=x['tema'], art=x['art']) for x in ikke])
    json.dump(doc, open(pathlib.Path(ut_mappe or S) / ut, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=1)
    print(gruppe, json.dumps(sam, ensure_ascii=False))
    print(' ikke plassert:', [x['navn'][:50] for x in ikke][:80])
    return doc, rader

if __name__ == '__main__':
    if 'fk' in sys.argv: bygg('fk', 'fylkeskommune_dialogtjeneste', 'kand_fk', 'fsm-fylkeskommune-kandidater.json')
    if 'sf' in sys.argv: bygg('sf', 'statsforvalter_tjeneste', 'kand_sf', 'fsm-statsforvalter-kandidater.json')

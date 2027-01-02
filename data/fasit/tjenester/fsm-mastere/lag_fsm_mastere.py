# [Ny, byggesaken 2026-12-25, docs/42] Lager fylkeskommune-mastere.json og statsforvalter-mastere.json (data/fasit/tjenester/), skjemalistene
# (skjema-<nivå>.json) og kantfila for de nye klagekantene (data/fasit/strukturmodell/fsm-klager/kanter.json) fra forarbeidet og rettelser.json.
# Formatet er det samme som kommune-mastere.json (KommunemasterFil i C#), slik at importen og tildelingen gjenbrukes, pluss felt for
# gjelder_forvaltningsniva, målgruppeteller, sentralisering og klager. Bare regler og lesing (SELECT) av korpuset; ingen KI, ikke lovdata.no.
#
# Kjør: python lag_fsm_mastere.py [--ut <mappe>]   (krever podman-containeren regel-ide-postgres-1; bare SELECT mot basen i REGELIDE_DB, standard regelide)
# [ENDRET, fsg-generatoren 2026-12-26, docs/42 §3] Reproduserbar: resultatet avhenger bare av repoet og korpuset. forarbeid/cache gjøres lik
# korpuset hver gang (sjekk.sikre), så en tom eller gammel cache gir samme filer. --ut skriver alle filene i en annen mappe (brukes av
# sjekk_reproduserbar.py, som kjører generatoren to ganger og sammenligner med filene i repoet).
# Rett i rettelser.json eller forarbeidet og kjør skriptet på nytt. Rediger aldri de genererte filene.
import argparse, collections, contextlib, io, json, pathlib, re, sys

sys.stdout.reconfigure(encoding='utf-8')
HER = pathlib.Path(__file__).resolve().parent
TJ = HER.parent
REPO = TJ.parents[2]
sys.path.insert(0, str(HER / 'forarbeid'))
# Hvor filene skrives. Standard er stedene i repoet; main() kan sette en annen mappe (--ut), der alle filene havner flatt.
UT = None


def utsti(standard):
    return pathlib.Path(UT) / standard.name if UT else standard
import bygg  # noqa: E402
from hent import q  # noqa: E402

R = json.load(open(HER / 'rettelser.json', encoding='utf-8'))
KOMMUNE = json.load(open(TJ / 'kommune-mastere.json', encoding='utf-8'))
KOMMUNE_IDER = {m['id']: m for m in KOMMUNE['mastere']}
MALING = json.load(open(HER / 'maling.json', encoding='utf-8')) if (HER / 'maling.json').exists() else {}
# [Ny, rettingsrunden 2026-12-25, docs/42 §7] Rettingene fra de parallelle juristagentene etter måling 1. Hver master er kontrollert mot korpuset;
# feltene her erstatter forarbeidets verdier. «kontroll» er hele den nye lista over bærende paragrafer. Klyngerettingene gir nye mål for skjema.
RR = HER / 'rettingsrunde'
# [Ny, rettingsrunde 2] Etter måling 2 (nivå og skjemakobling under terskelen): svar-niva-2-*.json og svar-klynger-2.json. Senere runder går foran.
RETT = {}
# [Ny, korpushull-runden 2026-12-25, docs/42 §9] svar-korpushull.json kommer etter målingene. [ENDRET, oppfølgingen av #607 2026-12-25]
# svar-oppfolging-607.json kommer etter dem, og svar-maling-4.json (rettinger etter kontrollmåling 4) og svar-maling-5.json (etter kontrollmåling 5) og svar-maling-6.json (etter kontrollmåling 6, 2026-12-26).
# [Ny, forurensningsrunden 2027-01-02] svar-forurensning.json (hjemmel i forurensningsforskriftens paragrafer, docs/42 §10) kommer sist. «uklarhet_erstatter» erstatter uklarheten fra tidligere runder.
for _f in [RR / f'svar-mastere-{i}.json' for i in range(1, 5)] + [RR / f'svar-niva-2-{i}.json' for i in range(1, 3)] + [RR / 'svar-maling-2.json', RR / 'svar-maling-3.json', RR / 'svar-korpushull.json',
                                                                                                                                 RR / 'svar-oppfolging-607.json',
                                                                                                                                 RR / 'svar-maling-4.json',
                                                                                                                                 RR / 'svar-maling-5.json',
                                                                                                                                 RR / 'svar-maling-6.json',
                                                                                                                                 RR / 'svar-forurensning.json']:
    if not _f.exists():
        continue
    for _r in json.load(open(_f, encoding='utf-8'))['rettinger']:
        _g = RETT.setdefault(_r['id'], {'id': _r['id'], 'endringer': {}, 'begrunnelse': '', 'uklarhet': None})
        _g['endringer'].update(_r['endringer'])
        _g['begrunnelse'] = (_g['begrunnelse'] + ' ' + _r['begrunnelse']).strip()
        _g['uklarhet'] = _r.get('uklarhet') if _r.get('uklarhet_erstatter') else ' '.join(x for x in (_g['uklarhet'], _r.get('uklarhet')) if x) or None
_K = {'rettinger': [], 'uklarheter': []}
for _f in (RR / 'svar-klynger.json', RR / 'svar-klynger-2.json', RR / 'svar-klynger-3.json'):
    if _f.exists():
        _d = json.load(open(_f, encoding='utf-8'))
        _K['rettinger'] += _d['rettinger']
        _K['uklarheter'] += _d.get('uklarheter', [])
RETT_KLYNGE = {(r['gruppe'], r['klynge']): r for r in _K['rettinger']}
# [Ny, oppfølgingen av #607 2026-12-25, docs/42 §7] Mønsterrettingene: en regel over alle klyngene i gruppen (regex i klyngenavnet, eventuelt
# bare klynger som alt er tildelt et av målene i «fra_mal»). Går foran klyngerettingene, fordi de retter hele feiltypen og ikke bare skjemaet som
# ble målt. Hvilke klynger et mønster traff, skrives i fasitfila (skjemaregler.monstre).
MONSTRE = json.load(open(RR / 'svar-monstre.json', encoding='utf-8'))['monstre'] if (RR / 'svar-monstre.json').exists() else []
# [Ny, prosjekteierens avgjørelse 2026-12-25] Mastere som er flyttet til en annen aktør (rettelser.json «flyttede», for eksempel fk:veg-skilt til
# Statens vegvesen). De tas ut av gruppen; klyngene får grunnen.
FLYTTEDE = {k: v for k, v in R.get('flyttede', {}).items() if k != 'beskrivelse'}
# [Ny, avgjørelsesrunden 2026-12-26] Tilleggstyper som er tatt ut av gruppen (rettelser.json «tatt_ut_tilleggstyper», for eksempel
# sf-t:landbrukstilskudd: kommunen treffer vedtaket). De skrives i «flyttede», så importen setter typen til historisk.
TATT_UT_TILLEGG = {k: v for k, v in R.get('tatt_ut_tilleggstyper', {}).items() if k != 'beskrivelse'}

GRUPPER = {
    'fk': dict(fil='fylkeskommune-mastere.json', niva='fylkeskommune', gruppe='fylkeskommunene', kilde='fylkeskommune_dialogtjeneste',
               modul='kand_fk', kand='fsm-fylkeskommune-kandidater.json', presisjon='fylkeskommunemaster-skjemakobling'),
    'sf': dict(fil='statsforvalter-mastere.json', niva='statsforvalter', gruppe='statsforvalterne', kilde='statsforvalter_tjeneste',
               modul='kand_sf', kand='fsm-statsforvalter-kandidater.json', presisjon='statsforvaltermaster-skjemakobling'),
}
MASTERARTER = ('plikt', 'kompetanse')
IKKE_MASTER_GRUNN = {
    'intern': 'Intern oppgave eller styring uten vedtak mot innbygger, virksomhet eller kommune.',
    'statlig': 'Statlig oppgave: et statlig organ treffer vedtaket.',
    'aktorplikt': 'Aktørplikt (innsyn, fullmakt, varsling, klage etter forvaltningsloven), ikke en tjeneste.',
}
ETIKETT = {'nasjonalt_lik': 'lik i hele landet', 'lokalt_skjonn': 'regionalt skjønn', 'lokal_forskrift_mulig': 'regional forskrift mulig',
           'lokal_forskrift_pakrevd': 'regional forskrift påkrevd'}


# [Ny, korpushull-runden 2026-12-25, docs/42 §9] Statlige dokumenter utenfor Lovdata (data/kilder/raw-statlig): identifikatoren er sidecarens
# «identifikator», nøkkelen er «<kildetype>-<dokumentnummer>», og nodene finnes fra tekstfila med de samme reglene som HandbokTekstParser
# (overskrift «N. STORE BOKSTAVER» -> kapN, punkt «N.M» -> kapN/pktN.M). De er ikke nødvendigvis importert i den delte basen ennå.
RAW_STATLIG = {}
for _s in sorted((REPO / 'data' / 'kilder' / 'raw-statlig').glob('*.json')):
    _d = json.load(open(_s, encoding='utf-8'))
    _eider = set()
    for _l in (_s.parent / _d['fil']).read_text(encoding='utf-8').splitlines():
        _l = _l.strip()
        if _m := re.match(r'^(\d{1,2})\.\s+([A-ZÆØÅ][A-ZÆØÅ0-9,.\-\s]*)$', _l):
            _eider.add(f'kap{_m[1]}')
        elif _m := re.match(r'^((\d{1,2})(?:\.\d{1,2}){1,2})\.?(?:\s+(.*))?$', _l):
            _eider.add(f'kap{_m[2]}/pkt{_m[1]}')
    RAW_STATLIG[_d['identifikator']] = dict(nokkel=f"{_d['kildetype'].lower()}-{_d['dokumentnummer'].replace('/', '-')}", eider=_eider)


def kildenokkel(eli):
    if eli in RAW_STATLIG:
        return RAW_STATLIG[eli]['nokkel']
    # https://lovdata.no/eli/lov/2023/06/09/30/nor -> lov-2023-06-09-30 (samme form som kommune-mastere.json)
    return re.sub(r'^https://lovdata\.no/eli/|/nor$', '', eli).replace('/', '-')


def eid_av(paragraf):
    # '§ 18 b' -> '§18b', '§ 9-22' -> '§9-22'
    return '§' + re.sub(r'\s+', '', paragraf.replace('§', ''))


def noder_finnes(par):
    """Hvilke (eli, eid) som finnes som gjeldende node i korpuset, som «eli/eid». Bare SELECT.
    [ENDRET, korpushull-runden 2026-12-25] Også noder med relativ eId (delegeringsvedtak med kapittel og ledd uten paragrafer), slik
    KommunemasterTjeneste løser dem, og nodene i statlige dokumenter fra data/kilder/raw-statlig (fra tekstfila)."""
    ut = {f'{eli}/{eid}' for eli, eid in par if eli in RAW_STATLIG and eid in RAW_STATLIG[eli]['eider']}
    par = {(eli, eid) for eli, eid in par if eli not in RAW_STATLIG}
    if not par:
        return ut
    full = sorted({f'{eli}/{eid}' for eli, eid in par})
    liste = ','.join("'" + f.replace("'", "''") + "'" for f in full)
    ut |= {r['eid'] for r in q(f"select distinct n.eid from rettskilde_noder n where n.entitetsstatus='gjeldende' and n.eid in ({liste})")}
    rel = sorted({(eli, eid) for eli, eid in par if f'{eli}/{eid}' not in ut})
    if rel:
        vilkar = ' or '.join("(r.eli='{}' and n.eid='{}')".format(e.replace("'", "''"), d.replace("'", "''")) for e, d in rel)
        ut |= {r['eli'] + '/' + r['eid'] for r in q("select distinct r.eli, n.eid from rettskilde_noder n join rettskilder r on r.\"Id\" = n.rettskilde_id "
                                                      f"where n.entitetsstatus='gjeldende' and r.entitetsstatus='gjeldende' and ({vilkar})")}
    return ut


def malgruppe(c):
    m = R['malgruppe'].get(c.get('malgruppe') or 'null') or R['malgruppe']['null']
    return m['malgruppe'], m['teller']


def maling_for(mid, hjemmel_usikker, overstyr=None):
    # [Ny, måling 3] Statusen per mål fra presisjon/samle_maling.py. En hjemmel som hviler på en kilde utenfor korpuset, er aldri sikker.
    m = json.loads(json.dumps(MALING.get('per_master', {}).get(mid) or dict(hjemmel=dict(status='ikke_malt'), niva=dict(status='ikke_malt'),
                                                                           formal_resultat=dict(status='ikke_malt'))))
    if hjemmel_usikker:
        m['hjemmel']['status'] = 'usikker'
        m['hjemmel']['grunn'] = 'En kilde mangler i korpuset (avgjørelse 7).'
    if overstyr:  # [Ny, korpushull-runden] F.eks. hjemmel «feil» når korpuset legger oppgaven til en annen myndighet.
        m['hjemmel'].update(overstyr)
    return m


def n_skjema(rader, mal):
    return sum(len(r['raa_aktorer']) for r in rader if mal in r['maler'])


def lag(gk):
    g = GRUPPER[gk]
    with contextlib.redirect_stdout(io.StringIO()):
        doc, rader = bygg.bygg(gk, g['kilde'], g['modul'], g['kand'], ut_mappe=UT)
    kand = doc['kandidater']
    # [Ny, oppfølgingen av #607 2026-12-25] Mastere som ikke finnes i forarbeidet (rettelser.json «nye_mastere»), for eksempel
    # sf:digital-gravferdsmelding etter spørsmål 3 i måling 4.
    kand = kand + [dict(c) for k, c in R.get('nye_mastere', {}).items() if k != 'beskrivelse' and k.startswith(gk + ':') and k not in {x['id'] for x in kand}]
    klager_r = R['klager'] if gk == 'sf' else {}

    # ---------------- Klassifisering ----------------
    mastere, tillegg_kand, klage_kand, ikke, flyttede = [], [], [], [], []
    # [Ny, oppfølgingen av #607 2026-12-25] En klage som ikke finnes i forarbeidet (rettelser.json «ny_kandidat»), for eksempel klagedelen av
    # sf:tvang-hol9 etter avgjørelse 1. Den har ingen skjemaklynger.
    kand_ider = {c['id'] for c in kand}
    for kid, spec in klager_r.items():
        if 'ny_kandidat' in spec and kid not in kand_ider:
            klage_kand.append(dict(id=kid, rolle='klageinstans', **spec['ny_kandidat']))
    for c in kand:
        if c['id'] in FLYTTEDE:
            flyttede.append(c)
            continue
        art = RETT.get(c['id'], {}).get('endringer', {}).get('pliktart') or R['overstyr'].get(c['id'], {}).get('pliktart', c['pliktart'])
        if c['id'] in klager_r:
            klage_kand.append(c)
        elif art in MASTERARTER:
            mastere.append(c)
        elif art == 'tillegg':
            tillegg_kand.append(c)
        else:
            ikke.append((c, art))
    ikke_ider = {c['id']: a for c, a in ikke}
    if gk == 'sf':
        rolle_klage = {c['id'] for c in kand if c['rolle'] == 'klageinstans'}
        assert rolle_klage == {k for k, v in klager_r.items() if 'ny_kandidat' not in v}, f'klageinstans-kandidater som ikke er håndtert: {rolle_klage ^ set(klager_r)}'

    # ---------------- Hjemler (kontroll mot korpuset) ----------------
    for c in mastere:
        e = RETT.get(c['id'], {}).get('endringer', {})
        if 'kontroll' in e:
            # [ENDRET, korpushull-runden] Et objekt {eli, eid} peker på en node uten paragraf eller i et dokument utenfor Lovdata.
            c['hjemmel_kontroll'] = [dict(eli=k['eli'], paragraf=k['eid'], eid=k['eid'], status='rettingsrunden') if isinstance(k, dict)
                                     else dict(eli=f'https://lovdata.no/eli/{k[0]}/nor', paragraf='§ ' + k[1], status='rettingsrunden') for k in e['kontroll']]
    finnes = noder_finnes({(h['eli'], h.get('eid') or eid_av(h['paragraf'])) for c in mastere for h in c['hjemmel_kontroll']})
    kilder = {}

    # ---------------- Klynger og mål per skjemarad ----------------
    km = collections.defaultdict(set)
    for r in rader:
        km[bygg.norm(r['navn'])].add(r['mal'])
    assert all(len(v) == 1 for v in km.values()), 'en klynge har flere mål'
    klynge_mal = {k: next(iter(v)) for k, v in km.items()}
    # [Ny, rettingsrunden] Klyngerettingene: et nytt mål (eller flere), eller ingen mål med grunnen. Et skjema kan nå ha flere mål.
    master_ider = {c['id'] for c in mastere} | {c['id'] for c in tillegg_kand}
    doc_tillegg = {t['id'] for t in doc['tilleggstyper']}
    gnavn = GRUPPER[gk]['niva']
    kmal, kgrunn = {k: [m] for k, m in klynge_mal.items()}, {}
    for k in kmal:
        r = RETT_KLYNGE.get((gnavn, k))
        if not r:
            continue
        if r['nytt_mal']:
            ny = []
            for i in r['nytt_mal']:
                assert i in master_ider or i in doc_tillegg, f'{gk}: ukjent mål {i} for klyngen {k}'
                ny.append(('master:' if i in master_ider else 'tillegg:') + i)
            kmal[k] = ny
        else:
            kmal[k] = [{'ikke_tjeneste': 'intern'}.get(r['ingen_mal'], r['ingen_mal'])]
        kgrunn[k] = 'Rettingsrunden: ' + r['begrunnelse']
    monster_treff = collections.defaultdict(list)
    for mo in MONSTRE:
        if mo['gruppe'] != gnavn:
            continue
        for k in sorted(kmal):
            if not re.search(mo['regex'], k) or (mo.get('fra_mal') and not set(kmal[k]) & set(mo['fra_mal'])):
                continue
            if mo.get('nytt_mal'):
                for i in mo['nytt_mal']:
                    assert i in master_ider or i in doc_tillegg, f"{gk}: ukjent mål {i} i mønster {mo['id']}"
                kmal[k] = [('master:' if i in master_ider else 'tillegg:') + i for i in mo['nytt_mal']]
            else:
                kmal[k] = [{'ikke_tjeneste': 'intern'}.get(mo['ingen_mal'], mo['ingen_mal'])]
            kgrunn[k] = mo['begrunnelse']
            monster_treff[mo['id']].append(k)
    # [Ny, prosjekteierens avgjørelse 2026-12-25] Klyngene til en flyttet master: ikke plassert i gruppen, med grunnen.
    for c in flyttede:
        for k in [k for k, ms in kmal.items() if ms == ['master:' + c['id']]]:
            kmal[k] = ['feil_gruppe']
            kgrunn[k] = FLYTTEDE[c['id']]['grunn']
    for r in rader:
        r['maler'] = kmal[bygg.norm(r['navn'])]
    klynger_per_mal = collections.defaultdict(list)
    for k, ms in sorted(kmal.items()):
        for mal in ms:
            klynger_per_mal[mal].append(k)
    delte = {k: dict(modus='alle', utelat=None, utelat_grunn=None,
                     regler=[dict(navn='', mastere=[m.split(':', 1)[1] for m in ms], grunn=kgrunn.get(k))]) for k, ms in sorted(kmal.items()) if len(ms) > 1}

    ikke_tjeneste_klynger, fjernede_klynger = {}, {}
    for k, ms in kmal.items():
        if len(ms) > 1:
            continue
        mal = ms[0]
        if mal == 'intern':
            ikke_tjeneste_klynger[k] = kgrunn.get(k, 'Ikke en tjeneste (intern, kontakt, rapportering eller prøvenemnd).')
        elif mal == 'feil_gruppe':
            fjernede_klynger[k] = kgrunn.get(k, 'Skjema hos feil gruppe: en annen aktør treffer vedtaket.')
        elif mal == 'ikke_plassert' and k in kgrunn:
            fjernede_klynger[k] = kgrunn[k] + ' Ikke plassert.'
        elif mal.startswith('master:'):
            cid = mal[7:]
            if cid in klager_r:
                fjernede_klynger[k] = f'Klage: handling under førsteinstansens master ({cid}); statsforvalteren er klageinstans (avgjørelse 1).'
            elif cid in ikke_ider:
                ikke_tjeneste_klynger[k] = f'{IKKE_MASTER_GRUNN.get(ikke_ider[cid], ikke_ider[cid])} ({cid})'

    # ---------------- Mastere ----------------
    sentral = R['sentralisert'] if gk == 'sf' else {}
    ut_mastere = []
    for c in mastere:
        o = R['overstyr'].get(c['id'], {})
        rett = RETT.get(c['id'], {})
        e = rett.get('endringer', {})
        hjemler, uloste = [], []
        for h in c['hjemmel_kontroll']:
            eid = h.get('eid') or eid_av(h['paragraf'])
            if f"{h['eli']}/{eid}" in finnes:
                key = kildenokkel(h['eli'])
                kilder[key] = h['eli']
                if {'kilde': key, 'eid': eid} not in hjemler:
                    hjemler.append({'kilde': key, 'eid': eid})
            else:
                uloste.append(f"{kildenokkel(h['eli'])} {h['paragraf']} ({h['status']})")
        uloste += e['uloste'] if 'uloste' in e else o.get('uloste', [])  # [ENDRET, korpushull-runden] rettingen erstatter overstyringen
        mg, teller = malgruppe(c)
        if 'malgruppe' in e:
            # Telleren følger avgjørelse 2 og forarbeidets målgruppe; rettingsrunden gjør målgruppen konkret, men flytter ikke mellom tellerne
            # (uenighet står som uklarhet).
            mg = e['malgruppe']
        lv = c['lokal_variasjon']
        niva = e.get('niva') or o.get('niva', lv['niva'])
        hlf = e.get('hjemmel_lokal_forskrift', lv.get('hjemmel_lokal_forskrift'))
        usikker = e.get('hjemmel_usikker', c['hjemmel_usikker'])
        # [ENDRET, forurensningsrunden 2027-01-02] En retting kan erstatte forarbeidets merknad («merknad», null fjerner den).
        merknader = [x for x in (e.get('merknad', c.get('merknad')), o.get('grunn')) if x]
        if rett:
            merknader.append('Rettingsrunden (juristagent, kontrollert mot korpuset): ' + rett['begrunnelse'])
        if usikker:
            merknader.append('Hjemmelen er usikker: en kilde mangler i korpuset, eller paragrafen er ikke funnet (avgjørelse 7).')
        sent = None
        if c['id'] in sentral:
            s = sentral[c['id']]
            sent = dict(embeter=[R['embeter'][e] for e in s['embeter']], kilde=s['kilde'], merknad=s.get('merknad'))
            navn = ', '.join(R['embeter'][e]['navn'] for e in s['embeter']) or 'et embete som ikke er fastslått i korpuset'
            merknader.append(f"Sentralisert (avgjørelse 6): lagt til {navn}. Kilde: {s['kilde']}." + (f" {s['merknad']}" if s.get('merknad') else ''))
        elif gk == 'sf' and c.get('sentralisert'):
            raise SystemExit(f"{c['id']} er sentralisert i forarbeidet, men mangler i rettelser.json")
        art = e.get('pliktart') or o.get('pliktart', c['pliktart'])
        if art == 'kompetanse':
            merknader.append('Kompetanse («kan»): myndigheten har fritt skjønn (avgjørelse 3). Telles for seg.')
        skj = [r for r in rader if 'master:' + c['id'] in r['maler']]
        ut_mastere.append(dict(
            id=c['id'], tittel=e.get('tittel', c['navn']), gjenbruk=None, omrade=c['omrade'], pliktart=art, lovpalagt=art == 'plikt',
            myndighetskilde=e.get('myndighetskilde', c['myndighetskilde']), rolle=c['rolle'], type=c['rolle'], formal=e.get('formal', c['formal']),
            resultat=e.get('resultat', c['resultat']), malgruppe=mg, teller=teller, hjemmel_tekst=e.get('hjemmel_tekst', c['hjemmel']), hjemler=hjemler,
            hjemler_uloste=uloste, hjemmel_usikker=usikker, uklarhet_rettingsrunden=rett.get('uklarhet'),
            lokal_variasjon=dict(niva=niva, etikett=o.get('etikett', ETIKETT.get(niva)) if niva == o.get('niva', lv['niva']) else ETIKETT.get(niva),
                                 hjemmel_lokal_forskrift=hlf,
                                 lokalt_skjonn=None, styres_av_lokal_plan=False),
            lokal_pris=dict(hjemmel=lv['lokal_pris'], form=None) if lv.get('lokal_pris') else None,
            betinget=None, vakter=[], sentralisert=sent, klynger=klynger_per_mal.get('master:' + c['id'], []),
            ytre_lister=[f"KOSTRA {c['ytre_lister']['kostra']}"] if (c.get('ytre_lister') or {}).get('kostra') else [],
            merknader=merknader, jurist_funn=c.get('jurist_funn', []),
            maling=maling_for(c['id'], usikker, e.get('maling_hjemmel')),
            skjema=sum(len(r['raa_aktorer']) for r in skj), enheter_med_skjema=len({a for r in skj for a, _ in r['raa_aktorer']})))

    # ---------------- Tilleggstyper ----------------
    tillegg = []
    for t in doc['tilleggstyper']:
        if t['id'] in TATT_UT_TILLEGG:
            continue
        merk = [R['fagskole']['merknad']] if gk == 'fk' and t['id'] == R['fagskole']['tilleggstype'] else []
        tillegg.append(dict(id=t['id'], tittel=t['navn'], lovpalagt=False, merke='ikke lovpålagt', navn=None,
                            hele_klynger=klynger_per_mal.get('tillegg:' + t['id'], []), merknader=merk, skjema=n_skjema(rader, 'tillegg:' + t['id'])))
    for c in tillegg_kand:  # TT (avgjørelse 4)
        tillegg.append(dict(id=c['id'], tittel=c['navn'], lovpalagt=False, merke='ikke lovpålagt', navn=None,
                            hele_klynger=klynger_per_mal.get('master:' + c['id'], []),
                            merknader=['Avgjørelse 4: TT er ikke lovfestet og er en tilleggstype.'] + ([c['merknad']] if c.get('merknad') else []),
                            skjema=n_skjema(rader, 'master:' + c['id'])))

    # ---------------- Klager (bare SF) ----------------
    klager = []
    fk_sti = utsti(TJ / GRUPPER['fk']['fil'])  # [ENDRET, fsg-generatoren] fila som nettopp ble laget, også med --ut
    fk_ider = {m['id']: m for m in json.load(open(fk_sti, encoding='utf-8'))['mastere']} if gk == 'sf' else {}
    for c in klage_kand:
        spec = klager_r[c['id']]
        deler = []
        for d in spec['deler']:
            mangler = [i for i in d.get('kommune', []) if i not in KOMMUNE_IDER] + [i for i in d.get('fk', []) if i not in fk_ider]
            assert not mangler, f'{c["id"]}: ukjente mastere {mangler}'
            fi = [dict(fasit='kommune-mastere.json', id=i, tittel=KOMMUNE_IDER[i]['tittel']) for i in d.get('kommune', [])]
            fi += [dict(fasit=GRUPPER['fk']['fil'], id=i, tittel=fk_ider[i]['tittel']) for i in d.get('fk', [])]
            # Kanten med begrepene, slik at importen kan slå den opp (kantfila fsm-klager for de nye, ellers hjemmel + begreper).
            kant = dict(d['kant'], fra_begrep=R['begreper']['statsforvalter'], til_begrep=R['begreper'].get(d['kant'].get('til') or ''),
                        kantfil_kilde=f"fasit:fsm-klager:{d['kant']['ny']}" if d['kant'].get('ny') else None) if d['kant'] else None
            deler.append(dict(kant=kant, grunn=d.get('grunn'), forsteinstans=fi))
        klager.append(dict(id=c['id'], tittel=c['navn'], formal=c['formal'], resultat=c['resultat'], hjemmel_tekst=c['hjemmel'],
                           hjemmel_usikker=c['hjemmel_usikker'], deler=deler, ekstern=spec.get('ekstern'), unntak=spec.get('unntak'),
                           klynger=klynger_per_mal.get('master:' + c['id'], []), skjema=n_skjema(rader, 'master:' + c['id'])))

    ikke_mastere = [dict(id=c['id'], tittel=c['navn'], pliktart=a, hjemmel_tekst=c['hjemmel'], grunn=IKKE_MASTER_GRUNN.get(a, a),
                         skjema=n_skjema(rader, 'master:' + c['id'])) for c, a in ikke]

    # ---------------- Skjemalista (rapporten fra skjemakoblingen: aktøren og handlingen per skjema) ----------------
    skjema = []
    for r in sorted(rader, key=lambda x: (x['navn'], x.get('url') or '')):
        for aktor, handling in r['raa_aktorer']:
            skjema.append(dict(handling_id=handling, navn=r['navn'], url=r.get('url'), aktor_id=aktor, klynge_id=bygg.norm(r['navn'])))

    # [Ny, prosjekteierens avgjørelse 2026-12-25, avgjørelse 8] Gruppens medlemmer: forvaltningsnivået i registeret (ikke nedlagt) og de ekstra
    # medlemmene på organisasjonsnummer (Oslo kommune i fylkeskommunene). Samme regel som Masteroppsett.Medlemmer i C#. Bare lesing.
    ekstra = R.get('gruppe_ekstra_medlemmer', {}).get(gk, [])
    reg = q(f"select navn, organisasjonsnummer, forvaltningsniva from virksomheter where (forvaltningsniva = '{g['niva']}' "
            f"or organisasjonsnummer in ({','.join(repr(e['organisasjonsnummer']) for e in ekstra) or 'null'})) "
            "and livsstatus is distinct from 'nedlagt' order by navn")
    assert all(any(r['organisasjonsnummer'] == e['organisasjonsnummer'] for r in reg) for e in ekstra), 'et ekstra medlem finnes ikke i registeret'
    medlemmer = [dict(navn=r['navn'], organisasjonsnummer=r['organisasjonsnummer'],
                      grunnlag='forvaltningsnivå' if r['forvaltningsniva'] == g['niva'] else 'ekstra medlem (avgjørelse 8)') for r in reg]

    lp = [m for m in ut_mastere if m['pliktart'] == 'plikt']
    ko = [m for m in ut_mastere if m['pliktart'] == 'kompetanse']
    teller = dict(
        lovpalagte=len(lp), lovpalagte_mot_innbyggere_virksomheter=sum(1 for m in lp if m['teller'] == 'innbyggere_virksomheter'),
        lovpalagte_mot_kommunene=sum(1 for m in lp if m['teller'] == 'kommuner'),
        kompetanser=len(ko), kompetanser_mot_kommunene=sum(1 for m in ko if m['teller'] == 'kommuner'),
        tilleggstyper=len(tillegg), klager_som_handling=len(klager), ikke_mastere=len(ikke_mastere),
        sentraliserte=sum(1 for m in ut_mastere if m['sentralisert']), hjemmel_usikker=sum(1 for m in ut_mastere if m['hjemmel_usikker']),
        mastere_uten_skjema=sum(1 for m in ut_mastere if m['skjema'] == 0),
        per_niva=dict(collections.Counter(m['lokal_variasjon']['niva'] for m in ut_mastere)),
        per_myndighetskilde=dict(collections.Counter(m['myndighetskilde'] for m in ut_mastere)),
        skjema_i_kilden=len(skjema), skjemarader_i_rapporten=len(rader),
        skjema_til_master=sum(m['skjema'] for m in ut_mastere), skjema_til_tillegg=sum(t['skjema'] for t in tillegg),
        skjema_til_klage=sum(k['skjema'] for k in klager),
        skjema_ikke_tjeneste=n_skjema(rader, 'intern') + sum(n_skjema(rader, 'master:' + i) for i in ikke_ider),
        skjema_feil_gruppe=n_skjema(rader, 'feil_gruppe'), skjema_ikke_plassert=n_skjema(rader, 'ikke_plassert'),
        skjema_med_flere_mal=sum(len(r['raa_aktorer']) for r in rader if len(r['maler']) > 1),
        enheter_med_skjema=len({s['aktor_id'] for s in skjema}), medlemmer=len(medlemmer), flyttede=len(flyttede))

    ut = dict(
        beskrivelse=f"Mastertjenester for gruppen «{g['gruppe']}» (docs/42). Masteren gjelder hele gruppen (gjelder_forvaltningsniva = {g['niva']}). "
                    "Maskinelt foreslått fra forarbeidet og kontrollert mot korpuset; ingenting er godkjent av et menneske.",
        generert_av='data/fasit/tjenester/fsm-mastere/lag_fsm_mastere.py (ikke rediger fila for hånd: rett forarbeidet eller rettelser.json og kjør skriptet)',
        annotert_av='KI-agent (Claude) 2026-12-25, fra forarbeidet (fsm-mastere/forarbeid/) og juristangrepet (forarbeid/fsm-jurist.md).',
        gjelder_forvaltningsniva=g['niva'], gruppe=g['gruppe'], skjemakilde=g['kilde'],
        gruppe_medlemmer=dict(regel=f"Forvaltningsnivå {g['niva']} i registeret (ikke nedlagt), og de ekstra medlemmene på organisasjonsnummer "
                                    "(avgjørelse 8). Lest fra den delte basen da fila ble laget.", ekstra=ekstra, medlemmer=medlemmer),
        kornethetsregel='Samme som for kommunene: én master per vedtakstype eller lovfestet tilbud med egen hjemmel, eget formål og resultat, og som kan oppstå '
                        'selvstendig. Endring, klage, vedlegg og rapportering i samme sak er handlinger under masteren. Statsforvalteren som klageinstans er en '
                        'handling under førsteinstansens master (avgjørelse 1).',
        presisjon=g['presisjon'], maling=MALING.get(gk, {}), kilder=dict(sorted(kilder.items())), mastere=ut_mastere, tilleggstyper=tillegg,
        skjemaregler=dict(delte_klynger=delte, tillegg_klynger=[], tillegg_til_master=[], tillegg_utelat=None, fjernede_klynger=dict(sorted(fjernede_klynger.items())),
                          tillegg_rest='', ikke_tjeneste_klynger=dict(sorted(ikke_tjeneste_klynger.items())), utelat_handlinger={},
                          monstre=[dict(id=mo['id'], beskrivelse=mo['beskrivelse'], funnet_i=mo['funnet_i'], klynger=monster_treff.get(mo['id'], []),
                                        skjema=sum(len(r['raa_aktorer']) for r in rader if bygg.norm(r['navn']) in monster_treff.get(mo['id'], [])))
                                   for mo in MONSTRE if mo['gruppe'] == gnavn]),
        flyttede=[dict(id=c['id'], tittel=c['navn'], hjemmel_tekst=RETT.get(c['id'], {}).get('endringer', {}).get('hjemmel_tekst', c['hjemmel']), **{k: v for k, v in FLYTTEDE[c['id']].items()},
                       klynger=sorted(k for k, ms in kmal.items() if ms == ['feil_gruppe'] and kgrunn.get(k) == FLYTTEDE[c['id']]['grunn']),
                       skjema=sum(len(r['raa_aktorer']) for r in rader if r['maler'] == ['feil_gruppe']
                                  and kgrunn.get(bygg.norm(r['navn'])) == FLYTTEDE[c['id']]['grunn'])) for c in flyttede]
                 + [dict(id=t['id'], tittel=t['navn'], hjemmel_tekst=None, **v, klynger=[], skjema=n_skjema(rader, 'tillegg:' + t['id']))
                    for t in doc['tilleggstyper'] for k, v in TATT_UT_TILLEGG.items() if t['id'] == k],
        klager=klager, ikke_mastere=ikke_mastere, uklarheter=avgjor(UKLARHETER[gk] + uklarheter_rettingsrunden(gk, ut_mastere)
                                                                  + [dict(tema=u['tema'], tekst=u['tekst'], kilde=u['kilde']) for u in R.get('uklarheter', {}).get('liste', []) if u['gruppe'] == gk]), teller=teller)
    json.dump(ut, open(utsti(TJ / g['fil']), 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=1)
    json.dump(dict(kilde=g['kilde'], beskrivelse='Skjemaene i kilden med eier (aktøren i skjemakoblinger, lag aktør) og klynge (normalisert navn). '
                   'Laget av lag_fsm_mastere.py fra data/fasit/skjema/rapport/' + g['kilde'] + '.json.', skjema=skjema),
              open(utsti(HER / f"skjema-{g['niva']}.json"), 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=1)
    print(gk, json.dumps(teller, ensure_ascii=False))
    return ut


def uklarheter_rettingsrunden(gk, ut_mastere):
    # [Ny, rettingsrunden] Uklarhetene som juristagentene skrev, per master og for skjemaklyngene. Ikke avgjort av et menneske.
    ut = [dict(tema=f"{m['tittel']} ({m['id']})", tekst=m['uklarhet_rettingsrunden'], kilde='rettingsrunden') for m in ut_mastere if m.get('uklarhet_rettingsrunden')]
    sf = re.compile(r'statsforvalt|reindrift|petroleum|kvalifiseringsprogram', re.I)
    ut += [dict(tema='Skjemakobling', tekst=u, kilde='rettingsrunden') for u in _K.get('uklarheter', []) if bool(sf.search(u)) == (gk == 'sf')]
    return ut


def avgjor(uklarheter):
    """[Ny, avgjørelsesrunden 2026-12-26] Legger avgjørelsen (rettelser.json «avgjorte_uklarheter») til teksten på uklarheten den gjelder."""
    regler = R.get('avgjorte_uklarheter', {}).get('liste', [])
    ut = []
    for u in uklarheter:
        for a in regler:
            if u.get(a.get('felt', 'tekst'), '').startswith(a['starter']) and a['avgjort'] not in u['tekst']:
                u = dict(u, tekst=u['tekst'] + ' ' + a['avgjort'])
        ut.append(u)
    return ut


def kantfil():
    kanter = []
    for kid, k in sorted(R['nye_klagekanter'].items()):
        kant = dict(id=kid, kategori='K', type='klage', fra='statsforvalter', hjemmel=k['hjemmel'], sitat=k['sitat'], objekt=k['objekt'],
                    kunnskapsstatus=k['kunnskapsstatus'])
        if k['til']:
            kant['til'] = k['til']
        if k.get('begrunnelse'):
            kant['begrunnelse'] = k['begrunnelse']
            kant['tolkningsargumenter'] = k['tolkningsargumenter']
        kanter.append(kant)
    doc = dict(id='fsm-klager', tittel='Statsforvalteren som klageinstans for vedtak under kommune- og fylkeskommunemasterne (docs/42, avgjørelse 1)',
               annotert_av='KI-agent (Claude), 2026-12-25. Sitatene kontrolleres mot korpuset av importen. Ikke menneskelig verifisert.',
               status='maskinelt_foreslatt', rettskilder=R['kantfil_rettskilder'],
               noder={n: dict(begrep=b, term=n) for n, b in R['begreper'].items()}, kanter=kanter, ikke_modellert=[])
    mappe = REPO / 'data' / 'fasit' / 'strukturmodell' / 'fsm-klager'
    mappe.mkdir(exist_ok=True)
    json.dump(doc, open(utsti(mappe / 'kanter.json'), 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=1)
    print('kantfil:', len(kanter), 'kanter')


UKLARHETER = {
    'fk': [
        dict(tema='Kulturminnemyndigheten', tekst='Forarbeidet bygde på delegeringen 1990/351, som ikke kunne kontrolleres. Rettingsrunden fant myndighetsforskriften (forskrift 15. februar 2019 nr. 127 § 3) i korpuset, så kulturminnemasterne har nå kontrollert hjemmel. Klageinstansen er Riksantikvaren (forskriften § 13), ikke departementet.', kilde='rettingsrunden'),
        dict(tema='Huller i kilden', tekst='Skjemaene mangler for Akershus, Rogaland, Vestland og Oslo. Antall fylkeskommuner med skjema er et nedre tall og ikke en dekningsgrad. Tannhelse, kollektivtransport og TT ligger ofte i egne selskaper og på egne domener.', kilde='forarbeidet, spørsmål 6'),
        dict(tema='Fagskoler og andre institusjoner', tekst='Avgjørelse 5: studentskjemaene fra sju fagskoler er registrert på fylkeskommunen, fordi fagskolene ikke finnes som egne virksomheter i registeret. Når de blir registrert, kan skjemaene flyttes.', kilde='avgjørelse 5'),
        dict(tema='Plikt eller kompetanse for vegløyver', tekst='Etter rettingsrunden er løyve etter byggegrensen, bruk av vegen, avkjørsel og skilt kompetanse, fordi veglova ikke gir søkeren rett til løyve (avgjørelse 3). Løyve til leidning er plikt, fordi ledningsforskriften §§ 4–5 sier «skal gi tillatelse». Avkjørsel er et grensetilfelle: i praksis avgjøres sakene etter fylkeskommunale rammeplaner, som ikke er forskrift.', kilde='måling 1 og rettingsrunden'),
        dict(tema='Viltfond', tekst='Viltfondet (viltressursloven § 9) er ikke tatt inn, fordi disponeringsreglene ikke er lest.', kilde='juristangrepet MANGEL-FK7'),
        dict(tema='Språk', tekst='Tittel, formål og resultat er skrevet på nynorsk i forarbeidet og er beholdt slik.', kilde='byggesaken'),
        # [Ny, prosjekteierens avgjørelse 2026-12-25] Oslo kommune i gruppen (avgjørelse 8).
        dict(tema='Oslo kommune', tekst='Oslo kommune er medlem av gruppen i tillegg til kommunene (avgjørelse 8), så gruppen har 15 medlemmer. '
             'Hjemmelen er kommuneloven § 3-1 første ledd, som sier at Oslo fylke ikke utgjør en fylkeskommune. At Oslo kommune har fylkeskommunens '
             'oppgaver, står i særlovene («Oslo kommune i fylkeskommunens sted», minst 23 noder i 9 kilder, #464), ikke i kommuneloven. Tilhørigheten '
             'gjelder bare mastergruppen; Oslo er ikke gjort til medlem av klassen fylkeskommune. Ingen av kildene har skjema fra Oslo kommune, så '
             'ingen skjema er tildelt.', kilde='avgjørelse 8'),
        # [Ny, oppfølgingen av #607 2026-12-25]
        dict(tema='Serviceskilt: hvem er myndighet på fylkesveg?', tekst='Serviceskilt og virksomhetsvisning ved fylkesveg er flyttet til Statens vegvesen (prosjekteierens avgjørelse; skiltforskriften § 29 nr. 1, kontrollert av begge juristagentene i måling 4). I praksis tar fylkeskommunen imot søknaden og forbereder saken etter en rutine fra 2020, og vegvesen.no sier «Gjelder det fylkesvei, må du kontakte fylkeskommunen». Egenandelen (skiltforskriften §§ 38–44) vedtas av vegmyndigheten, som for fylkesveg er fylkeskommunen; den er ikke modellert. Statens vegvesen sendte 5. mars 2026 på høring et forslag om å overføre skiltmyndigheten på fylkesveg til fylkeskommunene (høring 24-54309, frist 30. juni 2026; vegtrafikkloven § 5 andre ledd gir hjemmel). Forslaget er ikke vedtatt i korpuset. Blir det vedtatt, skal tjenesten for fylkesveg tilbake hit.', kilde='prosjekteierens avgjørelse, vegvesen.no, høringsnotat 24-54309'),
        dict(tema='Skjemakoblingen er fortsatt et forslag', tekst='Måling 4 (nytt frø, 60 skjema) ga 54 av 60 for fylkeskommunene, presisjon 0,90 med nedre grense 0,7985 (presisjonsregisteret viser 0,80 fordi det lagrer to desimaler). Det er rett under 0,8, så koblingene er fortsatt forslag; porten regner nå grensen eksakt. Feilene er rettet etter målingen (interne blanketter, Erasmus+, YFF for privatister, integreringstilskudd og fagskoleavtaler; mønster M6–M10). En ny måling må til før koblingene kan bli direkte.', kilde='måling 4'),
    ],
    'sf': [
        dict(tema='Klage som handling', tekst='Avgjørelse 1: de 20 klageinstansoppgavene er ikke mastere. Der loven sier at statsforvalteren er klageinstans for kommunens eller fylkeskommunens vedtak, er klageinstansen markert på førsteinstansens master (tjeneste_premisser via en klagekant). For opplæringslova, plan- og bygningsloven, matrikkellova og individuell vurdering er departementet klageinstans etter loven, og delegeringen er ikke i korpuset. Der står markeringen bare i fasitfila og på nettsiden.', kilde='avgjørelse 1'),
        dict(tema='Variasjonsnivå for verneområder', tekst='Juristen foreslo en egen verdi (omradeforskrift_kongen). Modellen har bare de fire nivåene (CHECK i basen), så masteren står som lokal_forskrift_pakrevd med etiketten «områdeforskrift fra Kongen». Uenig ut fra lovteksten: verneforskriften gis av Kongen (naturmangfoldloven § 62), ikke av statsforvalteren, så nivået betyr ikke det samme som for kommunene. En ny verdi krever en migrasjon.', kilde='byggesaken'),
        dict(tema='Målgruppe for tvang overfor utviklingshemmede', tekst='Overprøvingen etter helse- og omsorgstjenesteloven § 9-8 er lagt i telleren for tjenester mot kommunene, fordi statsforvalteren kontrollerer kommunens vedtak før det settes i verk. Den beskytter likevel enkeltpersonen og kan også leses som en innbyggertjeneste.', kilde='byggesaken'),
        dict(tema='Tilsyn med institusjoner', tekst='Tilsynet med barnevernsinstitusjoner og omsorgssentre har målgruppen «institusjoner» og telles sammen med tjenestene mot kommunene, fordi det er tilsyn og ikke en tjeneste til en innbygger. Mange institusjoner er statlige eller private.', kilde='byggesaken'),
        dict(tema='Gravplassmyndigheten', tekst='Godkjenning av gravplassvedtekter og anlegg retter seg mot gravplassmyndigheten, som normalt er kirkelig fellesråd og ikke kommunen. Masteren har målgruppen «kommuner» etter avgjørelse 2.', kilde='avgjørelse 2'),
        dict(tema='Sentralisering uten kilde i korpuset', tekst='Fordelingen av sentraliserte oppgaver bygger mest på hovedinstruksen 2024, som ikke er i korpuset. For godkjenning av ugyldig ekteskap og for ekteskap etter tidligere ekteskap står embetet ikke i korpuset, og det er ikke laget instans.', kilde='avgjørelse 6'),
        dict(tema='Huller i korpuset', tekst='Korpushull-runden (2026-12-25, bare åpne kilder): delegeringen etter forurensningsloven § 81 er hentet fra regjeringen.no som KLDs rundskriv T-3/12 (ikke kunngjøringsteksten), og delegeringsvedtakene uten paragrafer (2019 nr. 1096, 2022 nr. 1304, 2017 nr. 313, 2025 nr. 1739 og 2025 nr. 2429) er koblet til nodene sine. Disse mangler fortsatt: forurensningsforskriften (bare på Lovdata; meldeplikten i kap. 24–33, avløp i kap. 14 og mudring og dumping i kap. 22), hovedinstruksen for statsforvalteren 2026 (bare på Styringsportalen, som ikke tillater automatisk henting) og verneforskriftene for områder vernet etter naturmangfoldloven (det finnes ingen samlet delegering etter § 48). Masterne som hviler på dem, står med usikker hjemmel (avgjørelse 7).', kilde='forarbeidet, spørsmål 5, rettingsrunden og korpushull-runden'),
        dict(tema='Huller i kilden', tekst='Skjemaene mangler for Statsforvaltaren i Rogaland. Et skjema hos et embete beviser ikke at embetet utfører oppgaven: partistøtte og petroleumslege har skjema hos ni embeter.', kilde='forarbeidet, spørsmål 6'),
        dict(tema='Skjema hos feil gruppe', tekst='«Utgreiings- og tilretteleggingstiltak» publiseres av statsforvalteren, men ordningen forvaltes av fylkeskommunen. Regionalt miljøtilskudd publiseres av statsforvalteren, men kommunen treffer vedtaket. Skjemaene er lagt til tilleggstypen for landbrukstilskudd der kommunen treffer vedtaket.', kilde='forarbeidet, spørsmål 9'),
        # [Ny, oppfølgingen av #607 2026-12-25]
        dict(tema='Digital gravferdsmelding: én statsforvalter for hele landet', tekst='Den nye masteren sf:digital-gravferdsmelding er lagt til Statsforvalteren i Vestfold og Telemark etter digdir.no og statsforvalteren.no. Forskrift 2024/940 sier bare «Statsforvalteren» og legger ikke oppgaven til ett embete. Begge juristagentene sa at tjenesten bør være en egen master (kompetanse, gravplassloven § 25 første ledd og forskriften §§ 3–5); den er ikke målt ennå. Sentraliseringen av gravplassoppgavene (vedtekter og anlegg) til samme embete står på statsforvalteren.no («Oppgavene for hele landet er samlet hos Statsforvalteren i Vestfold og Telemark»), men heller ikke i korpuset.', kilde='måling 4, spørsmål 3'),
        dict(tema='Varsel om utslipp fra avløpsanlegg', tekst='Skjemaene «Forureining, akutt utslepp av avløpsvatn» og «planlagt utslepp av avløpsvatn» er tildelt masteren for løyve etter forurensningsloven § 11. Én måleagent mente det er rapportering i løyvesaken (forurensningsforskriften kap. 14), den andre at varselet hører til tilsynet. Forurensningsforskriften er ikke i korpuset med tekst, så tildelingen er ikke endret.', kilde='måling 4 (uenige)'),
        dict(tema='Meldepliktige bransjer og verneområder: kilder utenfor korpuset', tekst='Begge juristagentene i kontrollmåling 4 svarte «usikker» på hjemmelen for sf:melding-bransje (forurensningsforskriften kap. 24–33 ligger i korpuset uten tekst) og sf:verneomrade (myndigheten følger av hver verneforskrift, som ikke er i korpuset; for mange områder er et nasjonalpark- eller verneområdestyre myndighet). Hjemmelen står som usikker til kildene er i korpuset.', kilde='måling 4'),
        dict(tema='Delegeringsvedtak i hjemmellista', tekst='Hjemmellistene for fritak fra teieplikt og utsetting av utenlandske treslag har nå med delegeringsvedtakene (noder uten paragraf, for eksempel kap-I/ledd-1), fordi lovene legger avgjørelsen til departementet eller Miljødirektoratet. Begge juristagentene sa ja. Masterne er rettet etter målingen og ikke målt på nytt.', kilde='måling 4, spørsmål 1 og 2'),
    ],
}

if __name__ == '__main__':
    _a = argparse.ArgumentParser()
    _a.add_argument('--ut', help='skriv alle filene i denne mappa i stedet for i repoet')
    UT = _a.parse_args().ut
    lag('fk')
    lag('sf')
    kantfil()

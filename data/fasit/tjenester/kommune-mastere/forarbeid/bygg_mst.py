# -*- coding: utf-8 -*-
# Bygger mst-kandidater.json og mst-tilleggstjenester.json fra kandidater_data.py og skjemadataene.
import json, re, collections, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from kandidater_data import D, INTERN_KF

SP = 'C:/Users/jsf/AppData/Local/Temp/claude/s/100394638064/scratchpad/'
B = 'C:/Users/jsf/source/regel-ide/data/fasit/skjema/'
eiere = json.load(open(B + 'forarbeid/kommune_tjeneste/eiere.json', encoding='utf-8'))
skjema = eiere['skjema']
klynger = {k['klynge_id']: k for k in json.load(open(B + 'forarbeid/kommune_tjeneste/klynger.json', encoding='utf-8'))['klynger']}
tab = {t['id']: t for t in json.load(open(SP + 'mst-scripts/klyngetabell.json', encoding='utf-8'))}
raa = open(SP + 'mst-ytre-lister-raa.md', encoding='utf-8').read()
kf_seksjon = raa[raa.index('### A. KF'):raa.index('### B. NOU')]
ptv_seksjon = raa[raa.index('### F. Finland'):raa.index('### G. Helse')]

per_klynge_kommuner = collections.defaultdict(set)
per_klynge_skjema = collections.Counter()
for s in skjema:
    per_klynge_kommuner[s['klynge_id']].add(s['aktor_id'])
    per_klynge_skjema[s['klynge_id']] += 1

NOU = {'Barnehage': 'Barnehage', 'Grunnskole': 'Grunnskole', 'Helse og omsorg': 'Helse- og omsorgstjenester',
       'Sosiale tjenester': 'Sosialtjeneste', 'Bolig': 'Sosialtjeneste', 'Barnevern': 'Barnevern', 'Integrering': 'Sosialtjeneste',
       'Næring og bevilling': 'Næring / Helse og omsorg (alkohol)', 'Plan og bygg': 'Plan, byggesak og miljø',
       'Matrikkel og geodata': 'Plan, byggesak og miljø', 'Samferdsel': 'Samferdsel', 'Vann og avløp': 'Vann, avløp og renovasjon',
       'Miljø': 'Plan, byggesak og miljø', 'Miljørettet helsevern': 'Helse- og omsorgstjenester', 'Brann og redning': 'Brann- og ulykkesvern',
       'Landbruk': 'Landbruk', 'Vilt': 'Plan, byggesak og miljø', 'Natur og friluftsliv': 'Plan, byggesak og miljø', 'Kultur': 'Kultur',
       'Gravferd': 'Kirke', 'Sivile rettigheter': 'Annet', 'Demokrati': 'Annet', 'Eiendomsskatt': 'Annet',
       'Felles forvaltningsrett': None, 'Intern': 'Annet'}
IPLOS = {'ho-praktisk-bistand': '01/02', 'ho-bpa': '03', 'ho-dagaktivitet-demens': '04', 'ho-trygghetsalarm': '06/26/28',
         'ho-avlastning': '07/08', 'ho-stottekontakt': '09', 'ho-omsorgsstonad': '11', 'ho-hjemmesykepleie': '15',
         'ho-korttid': '18/19/20', 'ho-langtid': '21', 'ho-ohd': '25', 'ho-omsorgsbolig': '29'}
HDIR = {'ho-ergo': 'Ergoterapi', 'ho-fysio': 'Fysioterapi', 'ho-helsestasjon': 'Helsestasjons- og skolehelsetjeneste',
        'ho-skolehelse': 'Helsestasjons- og skolehelsetjeneste', 'ho-svangerskap': 'Jordmortjeneste', 'ho-legevakt': 'Legevakt',
        'ho-psykisk-rus': 'Psykisk helsetjeneste', 'ho-hjemmesykepleie': 'Sykepleietjeneste', 'ho-ohd': 'Øyeblikkelig hjelp døgntilbud (ØHD)',
        'ho-vaksine': 'Vaksinasjon (bør)'}

ADVARSEL = []
kand = []
brukt = collections.defaultdict(list)
for row in D:
    (cid, navn, omr, art, rolle, formal, resultat, hjemmel, malgruppe, lf, lfkrav, skjonn, niv, master, kl, kf, ptv, merknad) = row
    kf = list(kf) + INTERN_KF.get(cid, [])
    for k in kl:
        if k not in klynger:
            ADVARSEL.append(f'{cid}: ukjent klynge {k}')
        brukt[k].append(cid)
    for n in kf:
        if n not in kf_seksjon:
            ADVARSEL.append(f'{cid}: KF-navn ikke funnet: {n}')
    for n in ptv:
        if n not in ptv_seksjon:
            ADVARSEL.append(f'{cid}: PTV-navn ikke funnet: {n}')
    kom = set()
    for k in kl:
        kom |= per_klynge_kommuner.get(k, set())
    ytre = []
    if kf: ytre.append('KF/NTK (Stord-uttrekket)')
    if ptv: ytre.append('Suomi.fi PTV')
    if cid in IPLOS: ytre.append('IPLOS/KPR ' + IPLOS[cid])
    if cid in HDIR: ytre.append('Helsedirektoratet adresseregister: ' + HDIR[cid])
    if NOU.get(omr) and art in ('plikt', 'kompetanse'): ytre.append('NOU 2023: 9 vedlegg 3, område ' + NOU[omr])
    sikker = (niv in ('nasjonalt_lik', 'lokalt_skjonn') and not lf)
    kand.append({
        'id': 'mst:kommune:' + cid, 'navn': navn, 'omrade': omr, 'art': art, 'rolle': rolle,
        'formal': formal or None, 'resultat': resultat or None, 'hjemmel': hjemmel, 'malgruppe': malgruppe,
        'lokal_variasjon': {
            'niva': niv,
            'hjemmel_lokal_forskrift': lf or None,
            'lokal_forskrift': {'pakrevd': 'påkrevd', 'kan': 'kan'}.get(lfkrav, 'nei'),
            'lokalt_skjonn': skjonn or None,
            'sikkert_ingen_lokal_forskrift': sikker,
        },
        'eksisterende_master': master or None,
        'teller_som_lovpalagt_tjeneste': art == 'plikt',
        'skjemaklynger': [{'klynge': k, 'navn': klynger[k]['navn'] if k in klynger else None,
                           'kommuner': len(per_klynge_kommuner.get(k, ())), 'skjema': per_klynge_skjema.get(k, 0),
                           'jurist_art': tab.get(k, {}).get('art')} for k in kl],
        'kommuner_med_skjema': len(kom),
        'ytre_lister': ytre, 'ytre_navn': {'kf': kf, 'ptv': ptv},
        'merknad': merknad or None,
    })

# Klynger som deles av flere kandidater
delte = {k: v for k, v in brukt.items() if len(v) > 1}

# ---------------- Tilleggstjenester ----------------
TYPER = [
    ('legat', r'legat|minnefond|fond kraftkontrakten|musikkfond'),
    ('rekrutterings- og bosettingsstipend (studenter, lærlinger, helsepersonell)', r'student|innflytter|lærling|sykepleier|bachelor|helse og sosialfag|kompetansetillegg'),
    ('forebyggende og inkluderende tiltak for barn og unge', r'inkludering|sosiale entrepren|funksjonsnedsett|barne- og ungdom|barn og unge|rusforebygg|alkoholavgift|sommerjobb|ung jobb|ung i '),
    ('miljø-, fiske- og kalkingstilskudd', r'kalking|fisk og vilt|fiskefond|miljøtiltak i skog'),
    ('generelle tilskuddsportaler, prosjektmidler og rapportering', r'tilskuddsordning|tilskuddsportal|kommunalt tilskudd|tilskudd og erstatning|prosjekt|rapport|formannskapet|utviklingsfond|støtteregister'),
    ('beredskaps- og hjertestartertilskudd', r'hjertestarter|nødstraum|aggregat'),
    ('kulturstipend', r'kulturstipend|kunstnarstipend|kunstnerstipend|stipend til unge talent|utviklingsstipend|ungdomsstipend til kultur|artist in residence|kultur- og idrettsstipend'),
    ('idrettsstipend', r'idrettsstipend|idrettstipend|rekrutteringsstipend'),
    ('utdanningsstipend', r'utdanningsstipend|støtte til utdanning|utdanningstilskot|undervisningsformål|stipendordning'),
    ('fritidskasse og kontingentstøtte', r'fritidskort|fritidskass|kontingentkass|kontantkass|fritidsstøtte|fritidsstipend|fritidsfond|aktiv(e)? (opplevelse|på dagtid)'),
    ('arrangementstilskudd og underskuddsgaranti', r'arrangement|underskuddsgaranti|17\. mai|jubileet|event'),
    ('integreringstilskudd til frivillige', r'integrering|innvandrarorganisasjon'),
    ('ungdomsmidler', r'ungdomsmid|ungdomstiltak|ungdomsråd|ungdomsarrangement|ungdommen'),
    ('seniormidler', r'senior'),
    ('folkehelsemidler', r'folkehelse'),
    ('helse- og velferdstilskudd til frivillige', r'helse- og (sosial|velferd)|humanitær|bistandsbehov|stort hjelpebehov'),
    ('nærmiljø- og grendetilskudd', r'nærmiljø|grende|lokalsamfunn|bydelshus|velforening'),
    ('idrettstilskudd og anleggsstøtte', r'idrett|skiløyp|anlegg|spillemid'),
    ('kulturmidler og driftstilskudd til lag og foreninger', r'kultur|drifts?tilsk|driftstilskot|lag og (forening|organisasjon)|frivillig|aktivitetsmid|aktivitetstilsk|stimuleringstilsk|starttilsk|oppstart av nytt lag|spaserstokken'),
    ('næringsfond og næringstilskudd', r'næring|bedrift|etablerer|gründer|lån og tilskudd'),
    ('tilskudd til private veier og brøyting', r'private ve|privat veg|brøyting|vegbygging'),
    ('kulturpris og andre priser', r'pris|årets|kandidat'),
    ('digitaliserings- og kompetansemidler', r'digitalisering|kompetanse'),
    ('viltfond og skuddpremie (viltfond er lovhjemlet, se merknad)', r'viltfond|skuddpremie|gjerde'),
]
TILLEGG_KLYNGER = ['k:kultur-tilskudd', 'k:tilskudd-annet', 'k:naeringsfond', 'k:kulturpris-forslag', 'k:spillemidler']
ANDRE = {  # klynger som er frivillige tilbud, ikke lovpålagte, eller ikke kommunale
    'k:ledsagerbevis': ('Ledsagerbevis', 'frivillig nasjonal ordning (anbefalt av Helsedirektoratet), ingen lovplikt'),
    'k:tt-kort': ('TT-kort (tilrettelagt transport)', 'fylkeskommunal ordning; kommunen behandler ofte søknaden'),
    'k:leie-lokaler-anlegg': ('Leie av kommunale lokaler og anlegg', 'privatrettslig utleie'),
    'k:felling-traer-kommunal-grunn': ('Felling av trær på kommunal grunn', 'grunneierrolle, ikke myndighet'),
    'k:torg-salgsplass': ('Salgsplass og torgplass', 'grunneierrolle; ev. politivedtekt'),
    'k:pamelding-arrangement': ('Påmelding til kurs og arrangement', 'frivillige tilbud'),
    'k:frivillighet-registrering': ('Frivillighetsregister og frivilligsentral', 'frivillig'),
    'k:bosetting-flyktninger': ('Utleie av private boliger til bosetting', 'avtalebasert; bosetting skjer etter avtale med IMDi'),
    'k:fiske': ('Fiskekort og fiske', 'grunneierrolle'),
    'k:familie-henvendelse': ('Familietjenester og familiens hus', 'lavterskel; delvis dekket av helsestasjon/barnevern'),
    'k:skole-generell': ('Andre skoleskjema (samtykker, elevinformasjon)', 'administrative skjema'),
    'k:feilmelding-tips': ('Melding om feil og tips', 'drift og vedlikehold'),
    'k:kontaktskjema': ('Kontaktskjema', 'generell henvendelse'),
    'k:samleside-skjema': ('Samleside for skjema', 'informasjon'),
    'k:testskjema': ('Testskjema', 'ikke en tjeneste'),
    'k:tobakk-registrering': ('Salg av tobakk', 'registrering hos Helsedirektoratet; kommunen fører tilsyn'),
    'k:skatteattest': ('Skatteattest', 'statlig etter 2020 (Skatteetaten)'),
    'k:alkohol-bevilling-generell': ('Bevilling for alkohol (uspesifisert)', 'dekkes av bevillingsmasterne'),
    'k:sporsmal-politikere': None,
    't:solarie': ('Melding om solarium', 'meldeplikt til DSA, ikke kommunen'),
    't:solarievirksomhete': ('Melding om solarium (virksomhet)', 'meldeplikt til DSA, ikke kommunen'),
    't:skjote': ('Skjøte', 'privatrettslig dokument'), 't:skoyte': ('Skøyte', 'privatrettslig dokument'),
    't:jordleieavtale': ('Jordleieavtale', 'privatrettslig avtale (jordlova § 8 krever skriftlig avtale)'),
    't:avtale-jord-leie': ('Avtale om leie av jord', 'privatrettslig avtale'),
    't:tildeling-tomt': ('Tildeling av kommunal tomt', 'kommunen som grunneier'),
    't:treningstide': ('Treningstider i kommunale haller', 'utleie'),
    't:autorisasjon-helsepersonell-lisens-privat-virksomhet': ('Registrering av helsepersonell', 'rekruttering/beredskap'),
    't:helsepersonell': ('Registrering av helsepersonell', 'rekruttering/beredskap'),
    't:betalingsavtale': ('Betalingsavtale', 'administrativt'), 't:samtykkeerklaering': ('Samtykkeerklæring', 'vedlegg'),
    't:edialog': ('eDialog', 'kanal, ikke tjeneste'), 't:bestille-endre-tilgange': ('Tilganger', 'internt'),
    't:tilgjengelegheitserklaering': ('Tilgjengelighetserklæring', 'informasjon'),
}
def typ(navn):
    n = navn.lower()
    for t, rx in TYPER:
        if re.search(rx, n):
            return t
    return 'andre lokale tilskudd'

grupper = collections.defaultdict(lambda: {'kommuner': set(), 'skjema': 0, 'eksempler': collections.Counter(), 'klynger': set()})
for s in skjema:
    if s['klynge_id'] in TILLEGG_KLYNGER or (s['klynge_id'].startswith('t:') and s['klynge_id'] not in brukt and tab.get(s['klynge_id'], {}).get('art') in (['tilskudd'],)):
        t = typ(s['navn'])
        if s['klynge_id'] == 'k:kulturpris-forslag': t = 'kulturpris og andre priser'
        if s['klynge_id'] == 'k:spillemidler': t = 'spillemidler (statlig ordning, kommunen prioriterer)'
        if re.search(r'bustønad|husbanken|tilpassing, utgreiing|skogfond|beiteområd|skog', s['navn'].lower()):
            t = 'statlige ordninger formidlet av kommunen (ikke tilleggstjeneste)'
        g = grupper[t]
        g['kommuner'].add(s['aktor_id']); g['skjema'] += 1
        g['eksempler'][re.sub(r'\s*\(.*?\)', '', s['navn']).strip()] += 1
        g['klynger'].add(s['klynge_id'])

tillegg = []
for t, g in sorted(grupper.items(), key=lambda x: -len(x[1]['kommuner'])):
    spesial = 'statlige ordninger' in t or 'viltfond' in t
    tillegg.append({'type': t, 'lovpalagt': None if spesial else False,
                    'merke': 'feilplassert: lovhjemlet eller statlig ordning, skal flyttes til en master' if spesial else 'ikke lovpålagt',
                    'kommuner': len(g['kommuner']), 'skjema': g['skjema'],
                    'klynger': sorted(g['klynger']),
                    'eksempler': [n for n, _ in g['eksempler'].most_common(6)]})
andre = []
for k, v in ANDRE.items():
    if v is None or k not in klynger: continue
    andre.append({'type': v[0], 'lovpalagt': False, 'merke': 'ikke lovpålagt', 'grunn': v[1], 'klynge': k,
                  'kommuner': len(per_klynge_kommuner.get(k, ())), 'skjema': per_klynge_skjema.get(k, 0)})
andre.sort(key=lambda x: -x['kommuner'])

# Klynger i topp 300 med minst 3 kommuner som ikke er brukt noe sted
alle_brukt = set(brukt) | set(TILLEGG_KLYNGER) | set(ANDRE)
ubrukt = [{'klynge': k, 'navn': klynger[k]['navn'], 'kommuner': len(per_klynge_kommuner[k]), 'jurist_art': tab.get(k, {}).get('art'),
           'jurist_hjemler': tab.get(k, {}).get('hjemler', [])[:3]}
          for k in klynger if k not in alle_brukt and klynger[k]['rang'] <= 300 and len(per_klynge_kommuner[k]) >= 3]

# Dekning: skjema i kandidater
skjema_i_kand = sum(1 for s in skjema if s['klynge_id'] in brukt and not any(
    c.startswith(('int-', 'fv-')) for c in brukt[s['klynge_id']]))
skjema_i_tillegg = sum(g['skjema'] for g in grupper.values()) + sum(a['skjema'] for a in andre)

teller = collections.Counter(k['art'] for k in kand)
niv = collections.Counter(k['lokal_variasjon']['niva'] for k in kand if k['art'] == 'plikt')
sikre = sum(1 for k in kand if k['art'] == 'plikt' and k['lokal_variasjon']['sikkert_ingen_lokal_forskrift'])
eks = sum(1 for k in kand if k['eksisterende_master'])
ytre_kf = sum(1 for k in kand if k['ytre_navn']['kf'] and k['art'] in ('plikt', 'kompetanse'))
ytre_ptv = sum(1 for k in kand if k['ytre_navn']['ptv'] and k['art'] in ('plikt', 'kompetanse'))
utenfor_alle = [k['navn'] for k in kand if k['art'] == 'plikt' and not k['ytre_navn']['kf'] and not k['ytre_navn']['ptv']]
med_skjema = sum(1 for k in kand if k['art'] in ('plikt', 'kompetanse') and k['kommuner_med_skjema'] > 0)
kf_brukt = set(n for k in kand for n in k['ytre_navn']['kf'])

sammendrag = {
    'antall_kandidater': len(kand), 'per_art': dict(teller),
    'lovpalagte_tjenester (art=plikt)': teller['plikt'],
    'plikt_per_lokal_variasjon': dict(niv),
    'plikt_sikkert_ingen_lokal_forskrift': sikre,
    'eksisterende_mastere_gjenbrukt': eks,
    'plikt_eller_kompetanse_med_skjema': med_skjema,
    'plikt_eller_kompetanse_i_KF': ytre_kf, 'plikt_eller_kompetanse_i_PTV': ytre_ptv,
    'KF_navn_koblet': len(kf_brukt),
    'skjema_koblet_til_tjenestekandidater': skjema_i_kand, 'skjema_i_tillegg_eller_ikke_tjeneste': skjema_i_tillegg,
    'skjema_totalt': len(skjema),
}
ut = {
    'beskrivelse': 'Kandidatliste over lovpålagte kommunale mastertjenester (gjelder_forvaltningsniva = kommune). Forarbeid 2026-12-24, bare lesing. '
                   'Hjemler er lest i korpuset i den delte basen; «usikker» i hjemmelsteksten betyr at paragrafen ikke er kontrollert. '
                   'art: plikt = kommunen skal yte/avgjøre; kompetanse = kommunen kan velge å ha ordningen; intern = plikt uten innbyggertjeneste; '
                   'aktorplikt = plikt alle offentlige organer har. lokal_variasjon.niva: nasjonalt_lik / lokalt_skjonn / lokal_forskrift_mulig / lokal_forskrift_pakrevd.',
    'kornethetsregel': 'Én master per vedtakstype eller lovfestet tilbud mot innbygger eller virksomhet, med egen hjemmel. Endring, oppsigelse, klage, vedlegg og meldinger i samme sak er handlinger under masteren.',
    'sammendrag': sammendrag,
    'klynger_delt_mellom_kandidater': delte,
    'klynger_ikke_plassert (topp 300, minst 3 kommuner)': ubrukt,
    'advarsler': ADVARSEL,
    'kandidater': kand,
}
json.dump(ut, open(SP + 'mst-kandidater.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
json.dump({'beskrivelse': 'Kommunenes egne tilleggstjenester (ikke lovpålagte), gruppert på tvers av kommunene som felles typer merket «ikke lovpålagt». '
                          'Typene er laget med nøkkelord på skjemanavnet i tilskuddsklyngene. «kommuner» = antall kommuner med minst ett skjema av typen.',
           'tilskudd_og_stipend': tillegg, 'andre_ikke_lovpalagte_tilbud': andre},
          open(SP + 'mst-tilleggstjenester.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print(json.dumps(sammendrag, ensure_ascii=False, indent=1))
print('ADVARSLER', len(ADVARSEL)); [print(' ', a) for a in ADVARSEL]
print('UBRUKT', len(ubrukt)); [print(' ', u['klynge'], u['kommuner'], u['jurist_art'], u['navn'][:60]) for u in ubrukt]
print('PLIKT UTEN KF/PTV:', utenfor_alle)
print('TILLEGG'); [print(' ', t['kommuner'], t['skjema'], t['type']) for t in tillegg]
print('ANDRE'); [print(' ', t['kommuner'], t['type']) for t in andre]
kfalle = re.findall(r'^[A-ZØÆÅ] \(\d+\): (.*)$', kf_seksjon, re.M)
kfnavn = [x.strip() for l in kfalle for x in l.split(';')]
print('KF totalt', len(kfnavn), 'koblet', len(kf_brukt))
print('KF ikke koblet:', [n for n in kfnavn if n not in kf_brukt])

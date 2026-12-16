"""Validerer den åpne katalogen (nettside/katalog/tjenester/*.jsonld) mot Digdirs SHACL for CPSV-AP-NO 1.2.

[Ny, pilot sykt barn, 2026-12-11, docs/38 §5] Formene hentes fra
https://raw.githubusercontent.com/Informasjonsforvaltning/cpsv-ap-no/develop/shacl/CPSV-AP-NO_shacl_shapes_v1.ttl (versjon 1.2.000) og
committes ikke. Krever pyshacl og rdflib (pip install pyshacl), helst i et eget virtuelt miljø.

  python data/fasit/tjenester/valider-katalog.py nettside/katalog/tjenester <shapes.ttl> [stier å vise fokusnoder for, kommaseparert]
  python data/fasit/tjenester/valider-katalog.py nettside/katalog/tjenester/catalog-full.jsonld <shapes.ttl>

[Utvidet, #566, 2026-12-16] Første argument kan være mappa eller én fil (for eksempel den samlede catalog-full.jsonld alene). For mappa leses
*.jsonld og JSON-LD-en i HTML-sidene for livshendelsene og klassene (<script type="application/ld+json"> i undermappene).
"""
import sys, glob, os, re
from rdflib import Graph, Namespace, RDFS
from pyshacl import validate
mappe, shapes = sys.argv[1], sys.argv[2]
data = Graph()
if os.path.isfile(mappe):
    data.parse(mappe, format='json-ld')
else:
    for f in sorted(glob.glob(os.path.join(mappe, '*.jsonld'))):
        data.parse(f, format='json-ld')
    for f in sorted(glob.glob(os.path.join(mappe, '**', '*.html'), recursive=True)):
        for blokk in re.findall(r'<script type="application/ld\+json">(.*?)</script>', open(f, encoding='utf-8').read(), re.S):
            data.parse(data=blokk.replace('<\\/', '</'), format='json-ld')
print('tripler', len(data))
ont = Graph()
CPSV = Namespace('http://purl.org/vocab/cpsv#'); CPSVNO = Namespace('https://data.norge.no/vocabulary/cpsvno#'); CV = Namespace('http://data.europa.eu/m8g/')
# Underklassene SHACL-en forutsetter (cpsvno.ttl og CPSV-AP); uten dem treffer ikke sh:class på dcatno:containsService.
ont.add((CPSV.PublicService, RDFS.subClassOf, CPSVNO.Service))
ont.add((CV.LifeEvent, RDFS.subClassOf, CV.Event))
ok, rapport, tekst = validate(data, shacl_graph=shapes, ont_graph=ont, inference='rdfs', allow_warnings=True, advanced=True)
print('samsvarer:', ok)
from collections import Counter
SH = Namespace('http://www.w3.org/ns/shacl#')
c = Counter(); meldinger = Counter()
for r in rapport.subjects(SH.resultSeverity, None):
    sev = rapport.value(r, SH.resultSeverity).split('#')[-1]
    c[sev] += 1
    meldinger[(sev, str(rapport.value(r, SH.resultPath)), str(rapport.value(r, SH.resultMessage))[:140])] += 1
print(dict(c))
for (sev, sti, m), n in meldinger.most_common():
    print(f'{n:4} {sev:9} {sti} | {m}')
if len(sys.argv) > 3:
    for r in rapport.subjects(SH.resultSeverity, SH.Violation):
        sti = str(rapport.value(r, SH.resultPath))
        if any(x in sti for x in sys.argv[3].split(',')):
            print('FOKUS', rapport.value(r, SH.focusNode), sti, rapport.value(r, SH.value))

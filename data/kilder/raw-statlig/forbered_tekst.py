"""[Ny, korpushull-runden 2026-12-25, docs/42 §9] Lager tekstfila for et statlig dokument fra PDF-ens tekstlag.

Kjør (tekstlaget først med poppler, så dette skriptet med -I fordi PDF-en er hentet fra nettet):
  pdftotext -enc UTF-8 -layout <pdf> <tekstlag.txt>
  python -I forbered_tekst.py <tekstlag.txt> <ut.txt>

Teksten er tekstlaget ordrett. Skriptet gjør bare det som står i README.md, og stopper hvis dokumentet ikke ser ut som forventet:
1. Brevhodet og innholdsfortegnelsen før første del («1. GENERELT …») tas ut. Endringsloggen i brevhodet står i sidefila (revisjoner).
2. Sidetallene («Side N») tas ut.
3. Hilsenen og underskriften til slutt («Med hilsen» og alt etter) tas ut: repoet skal ikke ha personnavn, og underskriften er ikke en del
   av delegeringen.
4. Linjer som tekstlaget har brutt midt i en overskrift eller rett før et tall som ellers ville sett ut som et nytt punkt («4.3.»), slås sammen
   med linja før. Hver sammenslåing er oppgitt med den eksakte teksten og sjekkes.
Innrykk fjernes. Ingen ord endres.
"""
import re, sys

inn, ut = sys.argv[1], sys.argv[2]
linjer = [l.strip() for l in open(inn, encoding='utf-8').read().splitlines()]

start = next(i for i, l in enumerate(linjer) if l.startswith('1. GENERELT OM MYNDIGHETSFORDELINGEN'))
linjer = [l for l in linjer[start:] if not re.fullmatch(r'Side \d+', l)]
hilsen = [i for i, l in enumerate(linjer) if l == 'Med hilsen']
if len(hilsen) != 1:
    raise SystemExit(f'Fant {len(hilsen)} linjer «Med hilsen». Ingenting er skrevet.')
linjer = linjer[:hilsen[0]]

# (linja før, linja som slås inn i den). Begge må finnes nøyaktig én gang, ellers stopper skriptet.
SAMMENSLAING = [
    ('omfattes av forurensningsforskriften kapittel 36 vedlegg 1 punkt 3.1, 3.4, 3.5 og', '4.3.'),
    ('4. HJEMLER I FORURENSNINGSLOVEN SOM STATSFORVALTEREN KAN', 'ANVENDE'),
    ('7.3 Myndighet til å føre tilsyn i saker der statsforvalteren er', 'forurensningsmyndighet'),
    ('8. MILJØDIREKTORATETS INSTRUKSJONSMYNDIGHET OG MYNDIGHET TIL Å', 'BEHANDLE KLAGER PÅ STATSFORVALTERENS VEDTAK'),
]
for for_, etter in SAMMENSLAING:
    treff = [i for i in range(len(linjer) - 1) if linjer[i] == for_ and linjer[i + 1] == etter]
    if len(treff) != 1:
        raise SystemExit(f'Fant ikke nøyaktig én forekomst av «{for_}» + «{etter}» ({len(treff)}). Ingenting er skrevet.')
    i = treff[0]
    linjer[i:i + 2] = [f'{for_} {etter}']

# Kontroll: alle linjer som parseren leser som struktur (N. STORE BOKSTAVER eller N.N), skal være overskrifter i rundskrivet.
struktur = [l for l in linjer if re.match(r'^\d{1,2}\.\s+[A-ZÆØÅ][A-ZÆØÅ0-9,.\-\s]*$', l) or re.match(r'^\d{1,2}(?:\.\d{1,2}){1,2}\.?(?:\s|$)', l)]
forventet = ['1.', '2.', '2.1', '2.2', '2.3', '2.4', '2.5', '2.6', '3.', '3.1', '3.2', '4.', '5.', '6.', '7.', '7.1', '7.2', '7.3', '7.4', '8.']
funnet = [l.split()[0] if not l.split()[0].endswith('.') or l.split()[0].count('.') > 1 else l.split()[0] for l in struktur]
if funnet != forventet:
    raise SystemExit(f'Uventet struktur: {funnet}. Ingenting er skrevet.')
open(ut, 'w', encoding='utf-8', newline='\n').write('\n'.join(linjer).strip() + '\n')
print(f'{len(linjer)} linjer, {len(struktur)} overskrifter -> {ut}')

"""Henter et kommunalt reglement som HTML og lagrer innholdsdelen (<main>) som kildedokument.

Personvernfilter (fail-closed): mailto-/tel-lenker, bilder (fotokreditt) og skjulte skjemafelt fjernes; finnes det
etterpå noe som ligner en e-postadresse eller et norsk telefonnummer i teksten, stopper skriptet uten å lagre.
Bruk: python -I hent.py <url> <utfil>
"""
import re
import sys
import urllib.request

url, utfil = sys.argv[1], sys.argv[2]
req = urllib.request.Request(url, headers={"User-Agent": "regel-ide kildehenting"})
html = urllib.request.urlopen(req, timeout=60).read().decode("utf-8")
m = re.search(r"<main\b.*?</main\s*>", html, re.S | re.I)
if not m:
    sys.exit("Fant ikke <main> i siden. Ingenting er lagret.")
main = m.group(0)
# Store og små bokstaver, og sluttagger med mellomrom eller attributter («</SCRIPT >», «</script foo>»), fjernes også.
main = re.sub(r"<script\b.*?</script\b[^>]*>", "", main, flags=re.S | re.I)
main = re.sub(r"<input\b[^>]*type=\"hidden\"[^>]*>", "", main, flags=re.I)
# Bilder fjernes: alt- og title-tekst kan ha personnavn (fotografen), og bildet er ikke en del av reglementet.
main = re.sub(r"<img\b[^>]*>", "", main, flags=re.S | re.I)
main = re.sub(r"<a\b[^>]*href=\"(mailto|tel):[^\"]*\"[^>]*>(.*?)</a\s*>", r"\2", main, flags=re.S | re.I)
tekst = re.sub(r"<[^>]+>", " ", main)
if re.search(r"[\w.+-]+@[\w-]+\.[\w.]+", tekst) or re.search(r"(?<!\d)(\+47\s?)?\d{2}\s?\d{2}\s?\d{2}\s?\d{2}(?!\d)", tekst):
    sys.exit("Teksten inneholder noe som ligner en e-postadresse eller et telefonnummer. Ingenting er lagret (fail-closed).")
with open(utfil, "w", encoding="utf-8", newline="\n") as f:
    f.write(f"<!-- Kilde: {url} -->\n")
    f.write(main)
print(f"Lagret {len(main)} tegn til {utfil}")

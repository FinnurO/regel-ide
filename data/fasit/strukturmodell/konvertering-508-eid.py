#!/usr/bin/env python3
"""
[Ny, issue #508 PR 3] Retter eId-ene i strukturfasiten og KI-utdataene etter samlekjøringen (#361 avslutning, #397 vedlegg, #508
underledd). Ingen rad endres for hånd; regelen under kan leses og kjøres om igjen.

    python data/fasit/strukturmodell/konvertering-508-eid.py --db regelide_508b            # tørrkjøring: lister hva som ville endres
    python data/fasit/strukturmodell/konvertering-508-eid.py --db regelide_508b --skriv    # skriver filene

Regelen (samme som taggflyttingen i RettskildeImportTjeneste, docs/35 §2.2):
  1. En rad med `eid` og `sitat` der sitatet står i den gjeldende teksten til noden med samme eId: uendret.
  2. Ellers: noden under samme paragraf (samme eId-forelder opp til paragrafen) der sitatet står. Nøyaktig ett treff: eId-en byttes.
  3. Ingen eller flere treff: raden står og listes (med fil, id og sitat). Ingenting gjettes (CLAUDE.md §8).

Nodetekstene leses fra databasen (bare SELECT), fra gjeldende versjon av hver rettskilde fasiten viser til. Kjør den mot basen som er
konvertert. Idempotent: en andre kjøring finner bare regel 1.
"""
import argparse
import glob
import json
import os
import subprocess
import sys

ROT = os.path.dirname(os.path.abspath(__file__))


def les_noder(db, elier):
    """{(eli, eid): tekst} for gjeldende versjon av hver ELI. eId-er under kapitler er lokale («kap-I/ledd-1»)."""
    liste = ",".join("'" + e.replace("'", "''") + "'" for e in sorted(elier))
    sql = ("COPY (SELECT r.eli, n.eid, coalesce(n.tekst, '') FROM rettskilde_noder n JOIN rettskilder r ON r.\"Id\" = n.rettskilde_id "
           f"WHERE r.entitetsstatus = 'gjeldende' AND r.importrolle = 'primaer' AND r.eli IN ({liste})) TO STDOUT")
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db, "-At", "-c", sql],
                        capture_output=True, check=True, env=env).stdout.decode("utf-8")
    noder = {}
    for linje in ut.splitlines():
        eli, eid, tekst = linje.split("\t", 2)
        noder[(eli, eid)] = tekst.replace("\\n", "\n").replace("\\t", "\t").replace("\\\\", "\\")
    return noder


def rader(obj):
    if isinstance(obj, dict):
        if isinstance(obj.get("eid"), str) and isinstance(obj.get("sitat"), str) and obj["sitat"]:
            yield obj
        for v in obj.values():
            yield from rader(v)
    elif isinstance(obj, list):
        for v in obj:
            yield from rader(v)


def paragraf(eid):
    """Paragrafens eId: alt fram til første «/ledd-», «/punkt-», «/avslutning» eller «/underledd-»."""
    for skille in ("/ledd-", "/punkt-", "/avslutning", "/underledd-"):
        i = eid.find(skille)
        if i >= 0:
            eid = eid[:i]
    return eid


def skriv_tekstlig(fil, endringer):
    """Bytter eId-en i selve teksten, ved raden med samme id, så filens formatering står (json.dump ville formatert om hele filen)."""
    tekst = open(fil, encoding="utf-8", newline="").read()
    for _, rid, gammel, ny in endringer:
        if rid is None:
            continue
        idpos = tekst.find(f'"id": "{rid}"')
        gml = json.dumps(gammel, ensure_ascii=False)
        kandidater = [i for i in range(len(tekst)) if tekst.startswith(f'"eid": {gml}', i)]
        if idpos < 0 or not kandidater:
            continue
        i = min(kandidater, key=lambda k: abs(k - idpos))
        tekst = tekst[:i] + f'"eid": {json.dumps(ny, ensure_ascii=False)}' + tekst[i + len(f'"eid": {gml}'):]
    json.loads(tekst)
    open(fil, "w", encoding="utf-8", newline="").write(tekst)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", required=True)
    ap.add_argument("--skriv", action="store_true")
    a = ap.parse_args()

    filer = [f for f in glob.glob(os.path.join(ROT, "**", "*.json"), recursive=True)]
    innhold = {}
    elier = set()
    for f in filer:
        try:
            d = json.load(open(f, encoding="utf-8"))
        except (json.JSONDecodeError, UnicodeDecodeError):
            continue
        if not isinstance(d, dict) or not isinstance(d.get("eli"), str):
            continue
        innhold[f] = d
        elier.add(d["eli"])
    noder = les_noder(a.db, elier)

    endret, ulost, uendret = [], [], 0
    for f, d in innhold.items():
        eli = d["eli"]
        filendret = False
        for r in rader(d):
            eid, sitat = r["eid"], r["sitat"]
            if sitat in noder.get((eli, eid), ""):
                uendret += 1
                continue
            par = paragraf(eid)
            treff = [e for (el, e), t in noder.items() if el == eli and (e == par or e.startswith(par + "/")) and sitat in t]
            if len(treff) == 1:
                endret.append((os.path.relpath(f, ROT), r.get("id"), eid, treff[0]))
                r["eid"] = treff[0]
                filendret = True
            elif (eli, eid) in noder or treff:
                ulost.append((os.path.relpath(f, ROT), r.get("id"), eid, len(treff), sitat[:60]))
        if filendret and a.skriv:
            skriv_tekstlig(f, [e for e in endret if e[0] == os.path.relpath(f, ROT)])

    print(f"uendret: {uendret}, endret: {len(endret)}, ikke løst: {len(ulost)} ({'skrevet' if a.skriv else 'tørrkjøring'})")
    for e in endret:
        print("ENDRET", *e, sep="\t")
    for u in ulost:
        print("IKKE LØST", *u, sep="\t")


if __name__ == "__main__":
    sys.exit(main())

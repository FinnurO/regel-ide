"""Kjører handlingstypen for alle kildene mot et API (docs/40 §16) og lagrer rapportene.

  python -I data/fasit/skjema/handlingstype/kjor.py --base http://localhost:5394 --bruker <bruker-id> [--skriv] [--kiKall] [--steg <navn>]

Kaller POST /api/skjema/handlingstype for hver kilde i rekkefølgen under. Sammendraget (uten resultatene) lagres i kjoring-testkopi/<steg>.json.
Uten --skriv (tørrkjøring) lagres også resultatet per skjema i rapport/<kilde>.json, som utvalget og nettsiden leser. Bare standardbiblioteket.
"""
import argparse
import json
import urllib.request
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KILDER = ["statsforvalter_tjeneste", "fylkeskommune_dialogtjeneste", "altinn_ressurs", "altinn_skjemaoversikt", "kommune_tjeneste"]
FELT = [("eksternKildeId", "ekstern_kilde_id"), ("navn", "navn"), ("beskrivelse", "beskrivelse"), ("tema", "tema"), ("url", "url"),
        ("nokkel", "nokkel"), ("spor", "spor"), ("utfall", "utfall"), ("handlingstype", "handlingstype"), ("utfortAv", "utfort_av"),
        ("sikkerhet", "sikkerhet"), ("utfortAvSikkerhet", "utfort_av_sikkerhet"), ("konfidens", "konfidens")]
# Regelen, grunnen, begrunnelsen og oppdagelseskilden står ikke i rapporten: de følger av sporet og maling.json, og KI-begrunnelsen står i ki-utdata.


def kall(base, bruker, kilde, skriv, ki):
    url = f"{base.rstrip('/')}/api/skjema/handlingstype?kilde={kilde}&skriv={str(skriv).lower()}&kiKall={str(ki).lower()}&kiParallelle=6"
    req = urllib.request.Request(url, data=b"", method="POST", headers={"X-Bruker-Id": bruker})
    with urllib.request.urlopen(req, timeout=3600) as r:
        return json.loads(r.read().decode("utf-8"))


def main():
    a = argparse.ArgumentParser()
    a.add_argument("--base", required=True)
    a.add_argument("--bruker", required=True)
    a.add_argument("--skriv", action="store_true")
    a.add_argument("--kiKall", action="store_true")
    a.add_argument("--steg", default=None)
    a.add_argument("--kilde", action="append")
    arg = a.parse_args()
    steg = arg.steg or ("skriving" if arg.skriv else "torrkjoring")
    sammendrag = {}
    for k in arg.kilde or KILDER:
        r = kall(arg.base, arg.bruker, k, arg.skriv, arg.kiKall)
        res = r.pop("resultater")
        r["skjema_med_handlinger"] = sum(len(x["handlinger"]) for x in res)
        sammendrag[k] = r
        print(k, json.dumps({x: r[x] for x in ("skjema", "handlinger", "perSpor", "kallGjort", "kostnadEur", "skriving")}, ensure_ascii=False))
        if not arg.skriv:
            (MAPPE / "rapport").mkdir(exist_ok=True)
            ut = {"kilde": k, "malegruppe": r["malegruppe"], "versjon": r["versjon"], "promptversjon": r["promptversjon"],
                  "skjema": [dict({ny: x[gml] for gml, ny in FELT if x[gml] is not None}, handlinger=len(x["handlinger"])) for x in res]}
            with open(MAPPE / "rapport" / f"{k}.json", "w", encoding="utf-8", newline="\n") as f:
                f.write("{" + ",\n".join(f'"{n}": {json.dumps(v, ensure_ascii=False)}' for n, v in ut.items() if n != "skjema"))
                f.write(',\n"skjema": [\n' + ",\n".join(json.dumps(s, ensure_ascii=False) for s in ut["skjema"]) + "\n]}\n")
    (MAPPE / "kjoring-testkopi").mkdir(exist_ok=True)
    (MAPPE / "kjoring-testkopi" / f"{steg}.json").write_text(json.dumps(sammendrag, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

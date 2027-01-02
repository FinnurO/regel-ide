"""Felles for handlingstype-runden (docs/40 §16): mønstrene i monstre.json, klassifiseringen og hashen av et spor.

Samme regel som Handlingstyper i src/RegelIde.Data/SkjemaHandlingstype.cs. Endres den ene, endres den andre: testene
SkjemaHandlingstypeTests.Sporet_er_likt_i_csharp_og_python og Hashen_av_sporet_er_lik_i_csharp_og_python sjekker eksemplene i eksempler.json
(lag_eksempler.py). Bare standardbiblioteket. Bare SELECT mot den delte basen.
"""
import hashlib
import json
import re
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FLAGG = re.IGNORECASE


def monstre():
    return json.loads((MAPPE / "monstre.json").read_text(encoding="utf-8"))


def treff(m, navn, tema):
    """(id, utelat, handlingstype, utfort_av) for første treff, eller None (da går skjemaet til KI)."""
    for u in m["utelat"]:
        if u.get("tema") is not None:
            if tema is not None and re.search(u["tema"], tema, FLAGG):
                return (u["id"], True, None, None)
        elif u.get("navn") is not None and re.search(u["navn"], navn, FLAGG):
            return (u["id"], True, None, None)
    for x in m["monstre"]:
        if re.search(x["navn"], navn, FLAGG):
            return (x["id"], False, x["handlingstype"], x["utfort_av"])
    return None


def spor(t):
    return None if t is None else ("utelat" if t[1] else t[0])


def sporhash(m, s):
    if s == "utelat":
        tekst = "\x1f".join(f"{u['id']}\x1e{u.get('navn') or ''}\x1e{u.get('tema') or ''}" for u in m["utelat"])
    else:
        x = next((x for x in m["monstre"] if x["id"] == s), None)
        tekst = f"{x['id']}\x1e{x['handlingstype']}\x1e{x['utfort_av']}\x1e{x['navn']}" if x else s
    return hashlib.sha256(tekst.encode("utf-8")).hexdigest()[:16]


def sql(q):
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", "regelide", "-At"],
                        input=("begin read only;\n" + q + "\ncommit;").encode("utf-8"), capture_output=True, check=True).stdout.decode("utf-8")
    return [l for l in ut.splitlines() if l and l not in ("BEGIN", "COMMIT")]

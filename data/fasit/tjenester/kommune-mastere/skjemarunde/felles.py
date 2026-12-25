"""Felles for skjemarunden (docs/41 §7): tildelingen av alle skjema i forarbeidet, gruppert per juristgruppe.

Gruppene følger tjenesteområdet til målet (masteren eller tilleggstypen), slik at hver juristagent får ett fagfelt:
g1 barnehage og skole; g2 helse, omsorg, sosial, bolig, barnevern og integrering; g3 plan, bygg, matrikkel, veg, parkering, havn, vann, avløp,
avfall, miljørettet helsevern og brann; g4 bevilling, landbruk, vilt, motorferdsel og de øvrige; g5 tilleggstypene (ikke lovpålagt).
Et skjema med flere mål går til gruppen til det første målet.
"""
import json
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KM = MAPPE.parent
sys.path.insert(0, str(KM))
from tildeling import bygg_indeks, tildel  # noqa: E402

ROT = KM.parents[3]
FASIT = KM.parent / "kommune-mastere.json"
EIERE = ROT / "data" / "fasit" / "skjema" / "forarbeid" / "kommune_tjeneste" / "eiere.json"

PREFIKS_GRUPPE = [
    ("g1", ("bhg-", "skole-")),
    ("g2", ("ho-", "sos-", "bolig-", "bv-", "int-", "krisesenter")),
    ("g3", ("pbl-", "matr-", "seksjonering", "veg-", "park-", "havn-", "va-", "avl-", "renovasjon", "avfall-", "oljetank", "forurenset-",
            "mhv-", "brann-")),
    ("g5", ("tl-",)),
]


def gruppe(mal_id):
    for g, pre in PREFIKS_GRUPPE:
        if mal_id.startswith(pre):
            return g
    return "g4"


def last():
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    eiere = json.loads(EIERE.read_text(encoding="utf-8"))
    return fasit, eiere


def tildelinger(fasit, eiere):
    """Alle skjema med tildelingen: (skjema, mål, regel, grunn)."""
    ix = bygg_indeks(fasit)
    ut = []
    for s in eiere["skjema"]:
        mal, regel, grunn = tildel(ix, s["handling_id"], s["navn"], s["klynge_id"])
        ut.append((s, mal, regel, grunn))
    return ut


def maalkontekst(fasit):
    """Masterne og tilleggstypene som juristene ser: id, tittel, formål, resultat, hjemmel, pliktart."""
    ut = {}
    for m in fasit["mastere"]:
        ut[m["id"]] = {"tittel": m["tittel"], "omrade": m["omrade"], "pliktart": m["pliktart"], "formal": m["formal"], "resultat": m["resultat"],
                       "hjemmel": m["hjemmel_tekst"], "malgruppe": m.get("malgruppe")}
    for t in fasit["tilleggstyper"]:
        ut[t["id"]] = {"tittel": t["tittel"], "omrade": "Tilleggstype (ikke lovpålagt)", "pliktart": "tillegg",
                       "merknad": " ".join(t.get("merknader") or [])}
    return ut

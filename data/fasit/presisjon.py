"""Kontroll av presisjonsregisteret data/fasit/presisjon.json (formatet står i PRESISJON.md).

  python data/fasit/presisjon.py            kontroll: exit 1 hvis presisjon/wilson95 avviker fra k og n, eller formatet er brutt
  python data/fasit/presisjon.py --skriv    regner presisjon og wilson95 av riktige/n, sorterer på id og skriver fila
  python data/fasit/presisjon.py --tabell   skriver tabellen regel → presisjon (markdown)
  python data/fasit/presisjon.py --slaa-opp <felt> <nøkkel>   viser hvilken regel lengste prefiks gir

Bare standardbiblioteket. Presisjon rundes til 3 desimaler og Wilson-grensene til 2 (halv opp).
"""
import json
import math
import re
import sys
from decimal import ROUND_HALF_UP, Decimal
from pathlib import Path

FIL = Path(__file__).with_name("presisjon.json")
Z = 1.96
ARTER = {"monster", "ki", "fasit", "maskinregel"}
MALEFELT = {"riktige", "n", "presisjon", "wilson95", "dato", "kilde", "utvalg", "sak", "malt_av"}
# [Ny, KI-sporet, prosjekteierens avgjørelse 2026-12-07] Hvem som har målt: juristagenten (en KI) på et utvalg, eller treff mot den
# KI-annoterte strukturfasiten. Ingen måling i registeret er gjort av en menneskelig jurist.
MALT_AV = {"ki-jurist", "ki-fasit"}
DATO = re.compile(r"^\d{4}-\d{2}-\d{2}$")


def rund(x: float, desimaler: int) -> float:
    return float(Decimal(repr(x)).quantize(Decimal(1).scaleb(-desimaler), rounding=ROUND_HALF_UP))


def wilson(k: int, n: int) -> tuple[float, float]:
    p = k / n
    nevner = 1 + Z * Z / n
    midt = (p + Z * Z / (2 * n)) / nevner
    halv = Z * math.sqrt(p * (1 - p) / n + Z * Z / (4 * n * n)) / nevner
    return max(0.0, midt - halv), min(1.0, midt + halv)


def regn(maling: dict) -> tuple[float, list[float]]:
    k, n = maling["riktige"], maling["n"]
    lav, hoy = wilson(k, n)
    return rund(k / n, 3), [rund(lav, 2), rund(hoy, 2)]


def malinger(regel: dict):
    if regel.get("maling") is not None:
        yield "maling", regel["maling"]
    for i, t in enumerate(regel.get("tidligere", [])):
        yield f"tidligere[{i}]", t


def kontroller(data: dict) -> list[str]:
    feil = []
    for felt in ("versjon", "beskrivelse", "metode", "regler"):
        if felt not in data:
            feil.append(f"mangler toppfeltet «{felt}»")
    regler = data.get("regler", [])
    ider = [r.get("id") for r in regler]
    if ider != sorted(ider):
        feil.append("reglene er ikke sortert etter id")
    if len(set(ider)) != len(ider):
        feil.append("id er ikke unik")
    sett = {}
    for r in regler:
        rid = r.get("id", "?")
        if not re.fullmatch(r"[a-z0-9-]+", rid or ""):
            feil.append(f"{rid}: id skal være kort ascii (a-z, 0-9, -)")
        for felt in ("navn", "art", "nokler", "maling", "tidligere", "merknad"):
            if felt not in r:
                feil.append(f"{rid}: mangler «{felt}»")
        if r.get("art") not in ARTER:
            feil.append(f"{rid}: ukjent art «{r.get('art')}»")
        if not r.get("merknad"):
            feil.append(f"{rid}: merknad er tom")
        for nk in r.get("nokler", []):
            par = (nk.get("felt"), nk.get("prefiks"))
            if not par[0] or not par[1]:
                feil.append(f"{rid}: nøkkel uten felt eller prefiks")
            elif par in sett:
                feil.append(f"{rid}: nøkkelen {par} står også på {sett[par]}")
            else:
                sett[par] = rid
        for hvor, m in malinger(r):
            if set(m) != MALEFELT:
                feil.append(f"{rid} {hvor}: feltene skal være {sorted(MALEFELT)}, er {sorted(m)}")
                continue
            k, n = m["riktige"], m["n"]
            if not (isinstance(k, int) and isinstance(n, int) and 0 <= k <= n and n > 0):
                feil.append(f"{rid} {hvor}: ugyldig riktige/n {k}/{n}")
                continue
            p, w = regn(m)
            if m["presisjon"] != p:
                feil.append(f"{rid} {hvor}: presisjon {m['presisjon']} ≠ {p} ({k}/{n})")
            if m["wilson95"] != w:
                feil.append(f"{rid} {hvor}: wilson95 {m['wilson95']} ≠ {w} ({k}/{n})")
            if not DATO.match(str(m["dato"])):
                feil.append(f"{rid} {hvor}: dato «{m['dato']}» er ikke ÅÅÅÅ-MM-DD")
            for felt in ("kilde", "utvalg", "sak"):
                if not m[felt]:
                    feil.append(f"{rid} {hvor}: {felt} er tom")
            if m["malt_av"] not in MALT_AV:
                feil.append(f"{rid} {hvor}: malt_av «{m['malt_av']}» skal være en av {sorted(MALT_AV)}")
            elif (m["malt_av"] == "ki-fasit") != bool(re.search(r"maling-(monster|ki)\.md$", m["kilde"])):
                feil.append(f"{rid} {hvor}: malt_av «{m['malt_av']}» stemmer ikke med kilden {m['kilde']}")
    return feil


def skriv(data: dict) -> None:
    for r in data["regler"]:
        for _, m in malinger(r):
            p, w = regn(m)
            rekke = {"riktige": m["riktige"], "n": m["n"], "presisjon": p, "wilson95": w}
            rekke.update({f: m[f] for f in ("dato", "kilde", "utvalg", "sak", "malt_av")})
            m.clear()
            m.update(rekke)
    data["regler"].sort(key=lambda r: r["id"])
    FIL.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def tall(x: float) -> str:
    return f"{x:.2f}".replace(".", ",")


def tabell(data: dict) -> str:
    linjer = ["| Regel | Presisjon (Wilson 95 %) | k/n | Dato | Kilde |", "|---|---|---|---|---|"]
    for r in data["regler"]:
        m = r["maling"]
        if m is None:
            linjer.append(f"| {r['id']} | ikke målt | | | |")
        else:
            w = m["wilson95"]
            linjer.append(f"| {r['id']} | {tall(m['presisjon'])} ({tall(w[0])}–{tall(w[1])}) | {m['riktige']}/{m['n']} | "
                          f"{m['dato']} | {m['kilde']} |")
    return "\n".join(linjer)


def slaa_opp(data: dict, felt: str, nokkel: str):
    """Lengste prefiks blant nøklene med samme felt. None = ingen regel (vises «ikke målt»)."""
    beste = None
    for r in data["regler"]:
        for nk in r["nokler"]:
            if nk["felt"] == felt and nokkel.startswith(nk["prefiks"]):
                if beste is None or len(nk["prefiks"]) > len(beste[0]):
                    beste = (nk["prefiks"], r)
    return beste[1] if beste else None


def main(argv: list[str]) -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    data = json.loads(FIL.read_text(encoding="utf-8"))
    if argv[:1] == ["--skriv"]:
        skriv(data)
        data = json.loads(FIL.read_text(encoding="utf-8"))
    elif argv[:1] == ["--tabell"]:
        print(tabell(data))
        return 0
    elif argv[:1] == ["--slaa-opp"] and len(argv) == 3:
        r = slaa_opp(data, argv[1], argv[2])
        if r is None:
            print("ingen regel: ikke målt")
        else:
            m = r["maling"]
            print(f"{r['id']}: " + ("ikke målt" if m is None else
                  f"{tall(m['presisjon'])} ({tall(m['wilson95'][0])}–{tall(m['wilson95'][1])}), n={m['n']}, {m['dato']}"))
        return 0
    feil = kontroller(data)
    for f in feil:
        print("FEIL:", f)
    if feil:
        return 1
    antall = len(data["regler"])
    malte = sum(1 for r in data["regler"] if r["maling"] is not None)
    print(f"OK: {antall} regler, {malte} med måling, {antall - malte} ikke målt. Alle presisjoner og Wilson-intervaller stemmer med k og n.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))

"""Tolker hjemmelteksten i kandidatlista («bhl § 10 andre ledd, § 16; forskrift om … § 3b») til lov og eId-er.

Brukes av lag_kommune_mastere.py og slaa_opp_lover.py. Bare standardbiblioteket. Tolkningen er mekanisk og gjetter ikke: en del som ikke kan
tolkes (kapittelhenvisning, «usikker paragraf», en forskrift uten paragraf), blir stående som uløst med teksten, og importen viser den som hull.
"""
import re

ORDENSTALL = {
    "første": 1, "andre": 2, "annet": 2, "tredje": 3, "fjerde": 4, "femte": 5, "sjette": 6, "sjuende": 7, "sjuande": 7, "syvende": 7,
    "åttende": 8, "niende": 9, "tiende": 10,
}
PARAGRAF = re.compile(r"(\d+[A-Za-z]?(?:-\d+\s?[a-z]?)?)(?:\s?([a-z])(?![a-zæøå]))?")


def lovnavn(del_):
    """Lovnavnet foran første §, «kap.» eller parentes. Tom streng når delen starter med §."""
    m = re.match(r"\s*([^§(]*?)\s*(?:§|kap\.|\(|$)", del_)
    return (m.group(1) if m else "").strip(" ,")


def _normaliser_paragraf(p):
    return re.sub(r"\s+", "", p)


def _utvid(fra, til):
    """§ 41–43 eller § 5-1–5-4 (samme kapittel). Ellers bare endepunktene."""
    a, b = fra.split("-"), til.split("-")
    if len(a) == 1 and len(b) == 1 and a[0].isdigit() and b[0].isdigit():
        return [str(x) for x in range(int(a[0]), int(b[0]) + 1)]
    if len(a) == 2 and len(b) == 2 and a[0] == b[0] and a[1].isdigit() and b[1].isdigit():
        return [f"{a[0]}-{x}" for x in range(int(a[1]), int(b[1]) + 1)]
    return [fra, til]


def paragrafer(del_):
    """Paragrafene i én del, med ledd når leddet står rett etter paragrafen. Gir (eid, tekst)."""
    ut = []
    # Fjern parenteser (kommentarer) og alt etter «jf.».
    tekst = re.sub(r"\([^)]*\)", "", del_)
    tekst = re.split(r"\bjf\.", tekst)[0]
    # Paragrafnummer: 10, 14 a, 2-1, 2-1a, 15A-4, 7-2 a. Område bare med tankestrek (–), aldri bindestrek, som står i selve nummeret.
    # [ENDRET, mastere-hjemmel-runden 2026-12-24] Stor bokstav også etter kapittelnummeret (§ 2-10A i forskrift om håndtering av
    # eksplosjonsfarlig stoff), slik korpuset skriver eId-en.
    nummer_rx = r"(\d+[A-Z]?(?:-\d+[A-Z]?)?(?:\s?[a-z](?![a-zæøå]))?)"
    ordenstall = "|".join(ORDENSTALL)
    for m in re.finditer(r"§§?\s*" + nummer_rx + r"(?:\s*–\s*§?\s*" + nummer_rx + r")?(\s+(?:" + ordenstall + r")\s+ledd)?", tekst):
        fra = _normaliser_paragraf(m.group(1))
        til = _normaliser_paragraf(m.group(2)) if m.group(2) else None
        ledd = None
        if m.group(3):
            ledd = ORDENSTALL[m.group(3).split()[0]]
        nummer = _utvid(fra, til) if til else [fra]
        for n in nummer:
            if not re.fullmatch(r"\d+[A-Za-z]?(-\d+[A-Za-z]?)?", n):
                continue
            eid = f"§{n}" + (f"/ledd-{ledd}" if ledd and len(nummer) == 1 else "")
            ut.append((eid, m.group(0).strip()))
    return ut


def tolk(hjemmel):
    """Hele hjemmelteksten. Gir (deler, uloste): deler = [(lovnavn, eid)], uloste = tekstbiter som ikke ga noen eId."""
    deler, uloste = [], []
    forrige = ""
    if not hjemmel:
        return deler, uloste
    for del_ in re.split(r";", hjemmel):
        del_ = del_.strip()
        if not del_:
            continue
        navn = lovnavn(del_) or forrige
        forrige = navn
        p = paragrafer(del_)
        if not p:
            uloste.append(del_)
            continue
        for eid, _ in p:
            deler.append((navn, eid))
        if re.search(r"kap\.|usikker", del_):
            uloste.append(del_)
    return deler, uloste

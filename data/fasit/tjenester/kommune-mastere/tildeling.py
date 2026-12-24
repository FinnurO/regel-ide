"""Tildelingen av et kommunalt skjema til en mastertjeneste eller en tilleggstype, ut fra skjemareglene i kommune-mastere.json.

Samme regel som KommunemasterTjeneste.Tildel i src/RegelIde.Data/Kommunemastere.cs. Endres den ene, endres den andre (testen
KommunemastereTests.Tildeling_er_lik_python_for_eksemplene sjekker eksemplene i tildeling-eksempler.json). Bare standardbiblioteket.

Rekkefølgen:
1. Handlingen er utelatt (en lenke til en statlig tjeneste der juristagenten har funnet en annen ansvarlig enn kommunen).
2. Klyngen er delt mellom flere mastere: reglene per skjemanavn (modus «forste» eller «alle»), etter utelat-mønsteret.
3. Klyngen hører til én master.
4. Klyngen er en hel tilleggstype (for eksempel ledsagerbevis).
5. Klyngen er en tilskuddsklynge: navnet avgjør typen; statlige ordninger utelates; ellers «andre lokale tilskudd».
6. Ellers er skjemaet ikke tildelt.
"""
import re

FLAGG = re.IGNORECASE


def bygg_indeks(fasit):
    sr = fasit["skjemaregler"]
    klynge_til_master = {}
    for m in fasit["mastere"]:
        for k in m.get("klynger", []):
            if k in sr["delte_klynger"]:
                continue
            klynge_til_master.setdefault(k, []).append(m["id"])
    hele = {}
    for t in fasit["tilleggstyper"]:
        for k in t.get("hele_klynger", []):
            hele[k] = t["id"]
    return {
        "utelat_handlinger": sr.get("utelat_handlinger", {}),
        "delte": sr["delte_klynger"],
        "klynge_til_master": klynge_til_master,
        "hele": hele,
        "tillegg_klynger": set(sr["tillegg_klynger"]),
        "tillegg_utelat": sr.get("tillegg_utelat"),
        "tillegg_navn": [(t["id"], t["navn"]) for t in fasit["tilleggstyper"] if t.get("navn")],
        "tillegg_rest": sr["tillegg_rest"],
    }


def tildel(indeks, handling_id, navn, klynge):
    """Gir (mål, regel, grunn). mål er en liste med master- eller tilleggs-id-er (tom = ikke tildelt)."""
    if handling_id in indeks["utelat_handlinger"]:
        return [], "utelat-handling", indeks["utelat_handlinger"][handling_id]
    d = indeks["delte"].get(klynge)
    if d is not None:
        if d.get("utelat") and re.search(d["utelat"], navn, FLAGG):
            return [], f"delt:{klynge}:utelat", d.get("utelat_grunn")
        treff, regler = [], []
        for i, r in enumerate(d["regler"]):
            if re.search(r["navn"], navn, FLAGG):
                for m in r["mastere"]:
                    if m not in treff:
                        treff.append(m)
                regler.append(str(i))
                if d["modus"] == "forste":
                    if not r["mastere"]:
                        return [], f"delt:{klynge}:{i}", r.get("grunn")
                    break
        if not treff:
            return [], f"delt:{klynge}:ingen", "Delt klynge: navnet passer ingen regel."
        return treff, f"delt:{klynge}:{'+'.join(regler)}", None
    if klynge in indeks["klynge_til_master"]:
        m = indeks["klynge_til_master"][klynge]
        return list(m), f"klynge:{klynge}", None
    if klynge in indeks["hele"]:
        return [indeks["hele"][klynge]], f"tillegg-klynge:{klynge}", None
    if klynge in indeks["tillegg_klynger"]:
        u = indeks["tillegg_utelat"]
        if u and re.search(u["navn"], navn, FLAGG):
            return [], "tillegg:utelat", u["grunn"]
        for tid, rx in indeks["tillegg_navn"]:
            if re.search(rx, navn, FLAGG):
                return [tid], f"tillegg:{tid}", None
        return [indeks["tillegg_rest"]], f"tillegg:{indeks['tillegg_rest']}", None
    return [], None, None

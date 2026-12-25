"""Tildelingen av et kommunalt skjema til en mastertjeneste eller en tilleggstype, ut fra skjemareglene i kommune-mastere.json.

Samme regel som KommunemasterTjeneste.Tildel i src/RegelIde.Data/Kommunemastere.cs. Endres den ene, endres den andre (testen
KommunemastereTests.Tildeling_er_lik_python_for_eksemplene sjekker eksemplene i tildeling-eksempler.json). Bare standardbiblioteket.

Rekkefølgen:
1. Handlingen er utelatt (en lenke til en statlig tjeneste der juristagenten har funnet en annen ansvarlig enn kommunen).
1b. [Ny, skjemarunden] Navnet treffer et utelat-mønster som gjelder alle klynger (navn_utelat: rekruttering, interne skjema og
    lignende som ikke er en handling i tjenesten, uansett klynge).
2. Klyngen er delt mellom flere mastere: reglene per skjemanavn (modus «forste» eller «alle»), etter utelat-mønsteret.
3. Klyngen hører til én master (også klynger flyttet fra en kandidat som ble handling eller dublett i juristrunden).
4. Klyngen tilhørte en kandidat som er tatt ut uten en master å flytte til, eller en intern plikt: ikke tildelt, med grunnen.
5. Klyngen er en hel tilleggstype (for eksempel ledsagerbevis).
6. Klyngen er en tilskuddsklynge: [ny, skjemarunden] først tillegg_regler (første treff; tom liste = ikke tildelt), så et navn som hører til en lovpålagt master (viltfond), går dit; statlige ordninger utelates; ellers navnet
   avgjør typen, og resten blir «andre lokale tilskudd».
7. [Ny, skjemarunden] Klyngen er ikke plassert (og er ikke en «ikke tjeneste»-klynge): navnereglene for uplasserte skjema
   (uplassert_regler), første treff gjelder.
8. Ellers er skjemaet ikke tildelt.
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
        "fjernede": sr.get("fjernede_klynger", {}),
        "tillegg_til_master": sr.get("tillegg_til_master", []),
        "tillegg_utelat": sr.get("tillegg_utelat"),
        "tillegg_navn": [(t["id"], t["navn"]) for t in fasit["tilleggstyper"] if t.get("navn")],
        "tillegg_rest": sr["tillegg_rest"],
        "navn_utelat": sr.get("navn_utelat") or [],
        "tillegg_regler": sr.get("tillegg_regler") or [],
        "uplassert": sr.get("uplassert_regler") or [],
        "ikke_tjeneste": set(sr.get("ikke_tjeneste_klynger") or {}),
    }


def tildel(indeks, handling_id, navn, klynge):
    """Gir (mål, regel, grunn). mål er en liste med master- eller tilleggs-id-er (tom = ikke tildelt)."""
    if handling_id in indeks["utelat_handlinger"]:
        return [], "utelat-handling", indeks["utelat_handlinger"][handling_id]
    for i, u in enumerate(indeks["navn_utelat"]):
        if re.search(u["navn"], navn, FLAGG):
            return [], f"navn-utelat:{i}", u["grunn"]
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
    if klynge in indeks["fjernede"]:
        return [], f"fjernet:{klynge}", indeks["fjernede"][klynge]
    if klynge in indeks["hele"]:
        return [indeks["hele"][klynge]], f"tillegg-klynge:{klynge}", None
    if klynge in indeks["tillegg_klynger"]:
        for i, r in enumerate(indeks["tillegg_regler"]):
            if re.search(r["navn"], navn, FLAGG):
                if not r["mastere"]:
                    return [], f"tillegg-regel:{i}", r.get("grunn")
                return list(r["mastere"]), f"tillegg-regel:{i}", None
        for t in indeks["tillegg_til_master"]:
            if re.search(t["navn"], navn, FLAGG):
                return [t["master"]], f"tillegg-til-master:{t['master']}", None
        u = indeks["tillegg_utelat"]
        if u and re.search(u["navn"], navn, FLAGG):
            return [], "tillegg:utelat", u["grunn"]
        for tid, rx in indeks["tillegg_navn"]:
            if re.search(rx, navn, FLAGG):
                return [tid], f"tillegg:{tid}", None
        return [indeks["tillegg_rest"]], f"tillegg:{indeks['tillegg_rest']}", None
    if klynge not in indeks["ikke_tjeneste"]:
        for i, r in enumerate(indeks["uplassert"]):
            if re.search(r["navn"], navn, FLAGG):
                if not r["mastere"]:
                    return [], f"uplassert:{i}", r.get("grunn")
                return list(r["mastere"]), f"uplassert:{i}", None
    return [], None, None

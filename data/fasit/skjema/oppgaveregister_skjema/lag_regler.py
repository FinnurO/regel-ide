"""Regellaget for kilde 3, Oppgaveregisteret (docs/40 §8.1). Skriver data/fasit/skjema/oppgaveregister_skjema/regler.json.

  python -I data/fasit/skjema/oppgaveregister_skjema/lag_regler.py

To slags regler, i denne rekkefølgen (den første som treffer, gjelder):

1. **Juristreglene** (juristrunde/runde*.json, siste runde per kort gjelder): der juristagenten har sagt at aktøren eller hjemmelen ikke
   holder og gitt den riktige, blir svaret en regel for akkurat det skjemaet (handlinger). Hjemmelen slås opp i korpuset med samme tolker
   som for kildene 1–2 (data/fasit/skjema/juristrunde/lag_regler.py, funksjonen hjemmel). Der juristen sier at hjemmelen holder, blir den
   foreslåtte hjemmelen regelen. Svar som ikke kan tolkes sikkert, står i juristrunde/uloste-regler.json; har juristen rettet aktøren,
   blir regelen likevel laget, med hjemmelen som usikkert forslag.
2. **Registerreglene**: lovhjemlene etaten selv har registrert i Oppgaveregisteret (forarbeid/oppgaveregister_skjema/lovreferanser.json).
   Et skjema får en registerregel når minst én henvisning er løst til en paragraf eller et ledd i korpuset, og ingen henvisning som nevner
   en paragraf eller et kapittel står uløst (da kan den løste delen være den minst viktige). Hjemlene er de løste nodene i kildens
   rekkefølge, høyst tre, og bare for de lovene og forskriftene som ikke står i UTELATT_RETTSKILDER (målt i juristrunden, docs/40 §8.1).
   Hjemmelen er et usikkert forslag (HJEMMEL_USIKKER: målt 0,52). Aktøren er eieren (utgiveren), bortsett fra der juristrunden har
   avgjort myndigheten etter loven: Tolletaten (etaten, ikke hovedkontoret) og ANSVARLIG_ETTER_LOV. Arten er KI-ens art fra steg A
   (ki-steg.json), ellers «myndighetsutovelse». Unntaket er signalet «ki_forskrift_i_register» (regel-id registerki-…): der KI-kontrollen
   sa ja og valgte en forskriftsbestemmelse blant registerets egne, er KI-valget hjemmelen. Den så sikker ut (33 av 34 i utvalg 1 og 2),
   men delmengden var valgt i ettertid, og den uavhengige målingen (utvalg 3) ga 37 av 45. Den er derfor også usikker (HJEMMEL_USIKKER_KI).

Reglene gjelder bare handlingene til skjemaet (feltet handlinger; sju navn står to ganger i Oppgaveregisteret). Fila har også
konfigurasjonen for kilden (kilder). Bare SELECT mot basen (via
juristrunde/lag_regler.py, som leser lovregisteret når den importeres). Bare standardbiblioteket.
"""
import importlib.util
import json
import re
import sys
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
SKJEMA = MAPPE.parent
KILDE = "oppgaveregister_skjema"
FORARBEID = SKJEMA / "forarbeid" / KILDE
MAKS_HJEMLER = 3
TOLLETATEN = {"974761343", "880455702"}

# Rettskilder der registerets henvisning ikke gir hjemmelen for skjemaet. Tom: målingen fant ingen rettskilde som skiller seg ut.
UTELATT_RETTSKILDER = {}

# Målingen av registerets hjemler (juristrunde/maling.json): under terskelen, så hjemmelen er et usikkert forslag.
# Konfigurasjonen for kilden (SkjemaKildeKonfig), skrevet inn i regler.json.
KILDEKONFIG = {
    "navn": "Oppgaveregisteret (Brønnøysundregistrene), skjema med oppgaveplikt",
    "utgiver": "etaten som eier skjemaet i Oppgaveregisteret (for eksempel Statistisk sentralbyrå, Finanstilsynet, Mattilsynet eller Skatteetaten)",
    "utgiverformer": [],
    "klasse": None,
    "kontekst": "Oppgaveregisteret fører oversikt over oppgaveplikter som næringslivet og andre har overfor det offentlige: rapportering, "
                "meldinger, søknader og oppgaver. Hvert skjema har en eier (etaten som har oppgaveplikten registrert) og lovhjemler som etaten "
                "selv har registrert (feltet kildens_lovhenvisninger). Eieren er ikke alltid myndigheten etter loven: en etat kan drifte et skjema "
                "for et direktorat eller et departement, og Tolletaten finnes som både etaten og hovedkontoret (direktoratet). Hjemmelen er "
                "bestemmelsen som gir plikten til å gi opplysningene, kompetansen til vedtaket eller retten til å søke, ikke en generell "
                "formålsparagraf.",
    "dokumentreferanser": True,
}

# Utvalg 3 (juristrunde/runde1-g og -h, ny jurist, 45 skjema utenfor utvalg 1 og 2) målte KI-valget uavhengig: 37 av 45 (0,82, Wilson
# [0,69–0,91]). Under målet, så KI-valget er et usikkert forslag, men et bedre ett enn hele registerlista.
HJEMMEL_USIKKER_KI = ("KI-kontrollen mot lovteksten valgte en forskriftsbestemmelse blant lovhjemlene etaten har registrert i Oppgaveregisteret. "
                      "Juristagenten fant 37 av 45 (0,82) riktige i et uavhengig utvalg: noen ganger er den valgte bestemmelsen en "
                      "saksbehandlingsregel eller et beslektet ledd, mens plikten står i et annet ledd.")

HJEMMEL_USIKKER = ("Lovhjemmelen etaten har registrert i Oppgaveregisteret. Juristagenten fant bare 31 av 60 (0,52) riktige: ofte er den første "
                   "bestemmelsen forskriftshjemmelen, formålet eller en beslektet paragraf, mens plikten står i forskriften.")

# Ansvarlig etter loven når eieren ikke er myndigheten, avgjort i juristrunden (runde 1 og svaret i runde 2, juristrunde/svar-modellerer.json).
# Nøkkelen er ELI-en til en rettskilde blant registerets henvisninger; verdien er navnet eller «orgnr:<nummer>» regelen bruker.
ANSVARLIG_ETTER_LOV = {
    # Valutaregisterforskriften § 1: Skattedirektoratet er behandlingsansvarlig (op008, op077).
    "https://lovdata.no/eli/forskrift/2004/12/06/1573/nor": "Skattedirektoratet",
    "https://lovdata.no/eli/lov/2004/05/28/29/nor": "Skattedirektoratet",
    # Skogfondsforskriften §§ 12 og 17: kommunen tar imot og avgjør (op030, op044).
    "https://lovdata.no/eli/forskrift/2006/07/03/881/nor": "kommunen",
    # Landbruksveiforskriften § 2-1: kommunen behandler søknaden (op072).
    "https://lovdata.no/eli/forskrift/2015/05/28/550/nor": "kommunen",
    # Utvalg 2: egenerklæringsforskriften § 4 (ki034), produksjonstilskuddsforskriften § 9 (ki060): kommunen; forskrift om tilskudd til
    # landbruksvikar § 3 og § 5 (ki069): statsforvalteren; produktavgiftsforskriften § 3 (ki051): Arbeids- og velferdsdirektoratet.
    "https://lovdata.no/eli/forskrift/2003/12/08/1434/nor": "kommunen",
    "https://lovdata.no/eli/forskrift/2014/12/19/1817/nor": "kommunen",
    "https://lovdata.no/eli/forskrift/2007/10/22/1167/nor": "statsforvalteren",
    "https://lovdata.no/eli/forskrift/1998/12/11/1390/nor": "Arbeids- og velferdsdirektoratet",
}


def ki_forskrift_i_register(ki, noder):
    """Signalet som holder (juristrunde/maling.json, «ki_forskrift_i_register»): KI-kontrollen mot lovteksten sa «ja», hver bestemmelse den
    valgte er en av registerets egne (eller et ledd i en av dem), og den første er en forskriftsbestemmelse. Da er KI-valget, ikke hele
    registerlista, hjemmelen, og den er sikker."""
    return bool(ki and ki["kontroll"] == "ja" and ki["hjemler"] and "/forskrift/" in ki["hjemler"][0]["eli"]
                and all(any(h["eid"] == x or h["eid"].startswith(x + "/") for x in noder) for h in ki["hjemler"]))



def les(sti):
    return json.loads(Path(sti).read_text(encoding="utf-8"))


def ufullstendig(refs):
    """En henvisning som nevner paragraf eller kapittel, men ikke er løst til en node (helt eller delvis)."""
    perref = defaultdict(list)
    for x in refs:
        perref[x["referanse_id"]].append(x)
    for xs in perref.values():
        if any(x["uloste_deler"] for x in xs):
            return True
        if any(x["nivaa"] in ("dokument", "ikke_i_korpus", "kapittel") for x in xs) and re.search(r"§|[Kk]ap", xs[0].get("henvisning") or ""):
            return True
    return False


def registerregler(art, ki):
    eiere = les(FORARBEID / "eiere.json")["skjema"]
    per = defaultdict(list)
    for x in les(FORARBEID / "lovreferanser.json")["referanser"]:
        per[x["ekstern_kilde_id"]].append(x)
    regler, utenfor = [], defaultdict(int)
    for s in eiere:
        refs = per[s["ekstern_kilde_id"]]
        noder = [x for x in refs if x["i_korpus"] and x.get("node_nivaa") in ("paragraf", "ledd")]
        if not noder:
            utenfor["ingen paragraf i korpuset"] += 1
            continue
        if ufullstendig(refs):
            utenfor["en henvisning er ikke løst"] += 1
            continue
        hjemler, sett = [], set()
        for x in noder:
            if x["eli"] in UTELATT_RETTSKILDER or x["node_eid"] in sett:
                continue
            sett.add(x["node_eid"])
            hjemler.append({"eli": x["eli"], "eid": x["node_eid"]})
        if not hjemler:
            utenfor["bare utelatte rettskilder"] += 1
            continue
        orgnr = s["eier"]["organisasjonsnummer"]
        ansvarlig = "utgiver"
        if orgnr in TOLLETATEN:
            # Tolletaten: mottak og vedtak etter vareførselsloven ligger hos etaten, ikke hovedkontoret som eier skjemaet (alle 18 kort).
            ansvarlig = "orgnr:880455702"
        lover = {x["eli"] for x in refs if x["eli"]}
        etter_lov = {ANSVARLIG_ETTER_LOV[e] for e in lover if e in ANSVARLIG_ETTER_LOV}
        if len(etter_lov) == 1:
            ansvarlig = etter_lov.pop()
        tekster = list(dict.fromkeys(x["tekst"] for x in refs))
        if ki_forskrift_i_register(ki.get(s["ekstern_id"]), {x["node_eid"] for x in noder}):
            regler.append({
                "id": f"registerki-{s['ekstern_id']}", "kilder": [KILDE], "navn": "^" + re.escape(s["navn"]) + "$", "utelat": None,
                "art": art.get(s["ekstern_id"], "myndighetsutovelse"), "ansvarlig": ansvarlig, "hjemler": ki[s["ekstern_id"]]["hjemler"],
                "begrunnelse": "KI-kontrollen mot lovteksten valgte forskriftsbestemmelsen blant lovhjemlene "
                               f"{s['eier']['navn'].title()} har registrert i Oppgaveregisteret: " + "; ".join(tekster[:4])
                               + (" …" if len(tekster) > 4 else ""),
                "handlinger": s["handling_ider"],
                "hjemmel_sikkerhet": "usikker",
                "hjemmel_grunn": HJEMMEL_USIKKER_KI,
            })
            continue
        regler.append({
            "id": f"register-{s['ekstern_id']}",
            "kilder": [KILDE],
            "navn": "^" + re.escape(s["navn"]) + "$",
            "utelat": None,
            "art": art.get(s["ekstern_id"], "myndighetsutovelse"),
            "ansvarlig": ansvarlig,
            "hjemler": hjemler[:MAKS_HJEMLER],
            "begrunnelse": f"Oppgaveregisteret: lovhjemlene {s['eier']['navn'].title()} har registrert for skjemaet "
                           f"({len(hjemler)} bestemmelser i korpuset{', de tre første er brukt' if len(hjemler) > MAKS_HJEMLER else ''}): "
                           + "; ".join(tekster[:4]) + (" …" if len(tekster) > 4 else ""),
            "handlinger": s["handling_ider"],
            "hjemmel_sikkerhet": "usikker",
            "hjemmel_grunn": HJEMMEL_USIKKER,
        })
    return regler, dict(utenfor)


def juristregler():
    """Juristagentens svar som regler, når aktøren eller hjemmelen ikke holdt og juristen ga den riktige."""
    rundemappe = MAPPE / "juristrunde"
    if not (rundemappe / "utvalg.json").exists():
        return [], []
    spec = importlib.util.spec_from_file_location("lag_regler_felles", SKJEMA / "juristrunde" / "lag_regler.py")
    felles = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(felles)
    handlinger = {s["ekstern_id"]: s["handling_ider"] for s in les(FORARBEID / "eiere.json")["skjema"]}
    kort, nokkel = {}, {}
    for u, nk in (("utvalg.json", "nokkel.json"), ("utvalg2.json", "nokkel2.json")):
        if (rundemappe / u).exists():
            kort.update({k["id"]: k for k in les(rundemappe / u)["kort"]})
            nokkel.update({k["id"]: k for k in les(rundemappe / nk)["nokkel"]})
    vurd = {}
    for f in sorted(rundemappe.glob("runde*.json")):
        for v in les(f)["vurderinger"]:
            if v.get("id") in kort:
                vurd[v["id"]] = {**vurd.get(v["id"], {}), **{k: x for k, x in v.items() if x is not None}}
    regler, uloste = [], []
    for kid, v in sorted(vurd.items()):
        k, n = kort[kid], nokkel[kid]
        f = k["foreslatt"]
        if v.get("aktor") == "riktig":
            ansvarlig = n["ansvarlig_regel"]
        else:
            ansvarlig = (v.get("riktig_aktor_regel") or "").strip() or None
            navn = (v.get("riktig_aktor") or "").strip()
            if ansvarlig is None and navn.lower().startswith("kommunen"):
                ansvarlig = "kommunen"
            elif ansvarlig is None and navn:
                ansvarlig = re.split(r"[(;,]", navn)[0].strip()
        if ansvarlig is None:
            uloste.append({"id": kid, "skjema": k["skjema"], "grunn": "aktøren er feil eller uavklart, uten riktig aktør i katalogen"})
            continue
        usikker = None
        if v.get("hjemmel") == "riktig":
            hj, art = [{"eli": h["eli"], "eid": h["eid_full"]} for h in f["hjemler"]], f["art"]
        elif v.get("riktig_hjemmel") and re.match(r"\s*ingen\b", v["riktig_hjemmel"], re.IGNORECASE):
            hj, art = [], f["art"] if f["art"] in ("intern", "informasjon", "annet", "tilskudd") else "annet"
        elif v.get("riktig_hjemmel"):
            h, grunn = felles.hjemmel(v["riktig_hjemmel"])
            art = f["art"] if f["art"] not in ("intern", "informasjon") else "myndighetsutovelse"
            if h is None:
                uloste.append({"id": kid, "skjema": k["skjema"], "riktig_hjemmel": v["riktig_hjemmel"], "grunn": grunn})
                if v.get("aktor") == "riktig" or not f["hjemler"]:
                    continue
                # Aktøren er rettet av juristen; hjemmelen beholdes som usikkert forslag med juristens hjemmel i grunnen.
                hj = [{"eli": x["eli"], "eid": x["eid_full"]} for x in f["hjemler"]]
                usikker = f"Juristagenten: {v['riktig_hjemmel']} (ikke funnet entydig i korpuset)."
            else:
                hj = [h]
        else:
            uloste.append({"id": kid, "skjema": k["skjema"], "grunn": f"hjemmel «{v.get('hjemmel')}» uten riktig hjemmel"})
            continue
        regler.append({"id": f"jurist-{kid}", "kilder": [KILDE], "navn": "^" + re.escape(k["skjema"]) + "$", "utelat": None, "art": art,
                       "ansvarlig": ansvarlig, "hjemler": hj, "begrunnelse": f"Juristagenten ({kid}): {v.get('grunnlag')}",
                       "handlinger": handlinger[n["ekstern_id"]],
                       **({"hjemmel_sikkerhet": "usikker", "hjemmel_grunn": usikker} if usikker else {})})
    return regler, uloste


def main():
    steg = les(MAPPE / "ki-steg.json") if (MAPPE / "ki-steg.json").exists() else {"art": {}, "ki": {}}
    art, ki = steg["art"], steg["ki"]
    utenJurist = "--uten-jurist" in sys.argv
    jr, uloste = ([], []) if utenJurist else juristregler()
    rr, utenfor = registerregler(art, ki)
    (MAPPE / "regler.json").write_text(json.dumps({
        "beskrivelse": "Regellaget for Oppgaveregisteret (lag_regler.py i samme mappe, docs/40 §8.1): konfigurasjonen for kilden (kilder), så "
                       "juristreglene og registerreglene. Leses av SkjemakoblingKonfig.Les etter reglene i skjemakobling.json og regler-jurist.json.",
        "kilder": {KILDE: KILDEKONFIG},
        "registerregler_utenfor": utenfor,
        "regler": jr + rr}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    if not utenJurist:
        (MAPPE / "juristrunde" / "uloste-regler.json").write_text(json.dumps(uloste, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(jr), "juristregler,", len(rr), "registerregler, utenfor:", utenfor, ",", len(uloste), "uløste")
    for u in uloste:
        print(" ", u["id"], u["grunn"], (u.get("riktig_hjemmel") or "")[:80])


if __name__ == "__main__":
    main()

"""Lager importplanen for ressursregisteret (kilde 4: altinn_ressurs og altinn_skjemaoversikt), docs/40 §10.

  python -I data/fasit/skjema/import/altinn/lag_importplan.py

Leser bare forarbeidet (data/fasit/skjema/forarbeid/altinn_ressurs/ og altinn_skjemaoversikt/: eiere.json og overlapp.json). Ingen database,
ingen nettverk. Skriver importplan.json i samme mappe. Planen sier, for hver kildepost i de to kildene, ett av tre utfall:

- «ny»: posten blir en ny handling, eller er en referanse på en ny handling (én handling per reelt skjema, med alle Altinn-postene som
  referanser). Eieren er ressursen når den finnes, ellers skjemaoversikten.
- «sammenslatt»: skjemaet finnes alt i en kilde som kom før (Oppgaveregisteret eller statsforvalternes tjenester). Handlingen eies av den
  kilden; Altinn-posten legges til som referanse.
- «utelatt»: Altinns testapper (Testdepartementet), og skjema der eieren mangler i katalogen. De siste står på uklarhetslista; vi oppretter
  ikke aktører.

Duplikatene (reglene står også i README.md):
1. Et par fra overlapp.json teller når sikkerheten er «hoy» eller «middels». «lav» teller ikke.
2. Per post brukes bare de beste partnerne i hver annen kilde: høy før middels, så flest metoder (url, kode, tittel), så tittel. Et par som
   bare har skjemakoden felles, taper dermed mot et par med kode og tittel (Innførselsdeklarasjon mot Utførselsdeklarasjon, RD-0018).
3. En ressurs som bare deler lenke med flere sider i skjemaoversikten hos ulike eiere, er en felles innsendingsportal, ikke ett skjema
   (Brønnøysundregistrenes «lovregulerte yrker»: eiendomsmegler hos Finanstilsynet, taksidermist hos Miljødirektoratet). De slås ikke sammen.
4. Postene i de to Altinn-kildene som er beste partnere for hverandre, er samme skjema (sammenhengende komponent). Har én av dem en partner i
   en tidligere kilde, følger hele komponenten den.

Eieren: aktøren fra forarbeidet (orgnr, navn, navneform eller slug). Klasser og fellesnavn i skjemaoversikten («Statsforvalteren»,
«Kommunene», «Fylkeskommunene», «Politiet») blir klassen, ikke én aktør. Eier Statsforvalterens fellestjenester ressursen, er klassen
statsforvalter myndigheten (oppdraget 2026-12-23). Bare standardbiblioteket.
"""
import json
import re
from collections import defaultdict
from datetime import date
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FORARBEID = MAPPE.parents[1] / "forarbeid"
ALTINN = ["altinn_ressurs", "altinn_skjemaoversikt"]
TIDLIGERE = ["statsforvalter_tjeneste", "oppgaveregister_skjema"]  # kildene som kom før (docs/40), og som eier handlingen ved duplikat
SIKKERHET = {"hoy": 2, "middels": 1}
STAF = "921627009"  # Statsforvalterens fellestjenester

# Klassene og fellesnavnene i skjemaoversikten (etatsslugen) og eieren Statsforvalterens fellestjenester: klassens term i katalogen
# (begreper med kategori klasse) og grunnen. «Politiet» har ingen egen klasse; politidistriktene er klassen fra Forvaltningsdatabasens gruppe
# (k4-01 på uklarhetslista). A-ordningen er en fellesordning for tre etater, ikke en klasse; skjemaet finnes i Oppgaveregisteret.
KLASSER = {
    "orgnr:" + STAF: ("statsforvalter", "Eieren er Statsforvalterens fellestjenester. Fellestjenesten drifter løsningen, mens myndigheten ligger "
                                        "hos statsforvalteren (oppdraget 2026-12-23, u16)."),
    "slug:statsforvalteren": ("statsforvalter", "Skjemaoversikten fører skjemaet under «Statsforvalteren», fellesnavnet for embetene."),
    "slug:kommunene": ("kommune", "Skjemaoversikten fører skjemaet under «Kommunene»: skjemaet sendes til kommunen."),
    "slug:fylkeskommunene": ("fylkeskommune", "Skjemaoversikten fører skjemaet under «Fylkeskommunene»: skjemaet sendes til fylkeskommunen."),
    "slug:politiet": ("Politi- og lensmannsdistrikter", "Skjemaoversikten fører skjemaet under «Politiet». Katalogen har ingen klasse «politiet»; "
                                                       "klassen for politidistriktene er brukt (k4-01)."),
}

# Eiere som forarbeidet ikke fant i katalogen, men som Forvaltningsdatabasen (CLAUDE.md §24, oppslag 2026-12-24) knytter til en aktør
# katalogen har: navneendring (samme enhet) eller et navn katalogen fører i en annen form. Databasen er aldri hjemmel, bare navnehistorikk.
# Nøkkelen er eiernavnet eller etatsslugen i kilden.
FDB_AKTORER = {
    "Sysselmannen på Svalbard": ("96a44df5-1301-454c-89eb-bfee870c3a92", "SYSSELMESTEREN PÅ SVALBARD", "971456523",
                                 "Forvaltningsdatabasen enhet 2609: Sysselmannen fikk navnet Sysselmesteren på Svalbard; samme enhet."),
    "Pensjonstrygden for sjømenn": ("fbd69b93-6dd6-4127-be06-aab903c0711b", "MARITIM PENSJONSKASSE", "940415683",
                                    "Forvaltningsdatabasen enhet 7810: navneendring fra Pensjonstrygden for sjømenn til Maritim pensjonskasse 2023-01-01."),
    "Høyesterett": ("da59aa06-9f66-4b6e-a4cc-a9c0ca066929", "NORGES HØYESTERETT", "926721380",
                    "Katalogen fører Høyesterett som NORGES HØYESTERETT (Enhetsregisterets navn)."),
    "hogskolen-pa-vestlandet": ("cef9852a-5d05-4066-878c-b9eb918b69be", "HØGSKULEN PÅ VESTLANDET", "917641404",
                                "Etatsslugen i skjemaoversikten er Høgskulen på Vestlandet, som finnes i katalogen."),
}

# [Ny, aktørrunden 2026-12-24] Eiere som manglet i katalogen (k4-02) og nå er lagt inn: aktørene på organisasjonsnummer (id-en er ulik i hver base,
# så importen slår opp orgnr), REK som klassen loven bruker. Organisasjonsforholdet er sjekket i Forvaltningsdatabasen (CLAUDE.md §24); hjemmelen for
# navneformene er lov eller forskrift i korpuset (docs/40 §11). Nøkkelen er eiernavnet i kilden.
NYE_AKTORER = {
    "Norsk helsenett": ("NORSK HELSENETT SF", "994598759",
                        "Lagt inn i aktørrunden 2026-12-24 (Forvaltningsdatabasen enhet 39601, statsforetak under Helse- og omsorgsdepartementet)."),
    "Norges sjømatråd": ("NORGES SJØMATRÅD AS", "988597627",
                         "Lagt inn i aktørrunden 2026-12-24 (fiskeeksportloven § 2; Forvaltningsdatabasen enhet 6622, heleid statsaksjeselskap)."),
}
NYE_KLASSER = {
    "REK - Regionale komiteer for medisinsk og helsefaglig forskningsetikk":
        ("regionale komiteer for medisinsk og helsefaglig forskningsetikk",
         "REK er flere komiteer som departementet oppnevner (forskningsetikkloven § 10 første ledd), ikke én aktør: klassen er eieren "
         "(aktørrunden 2026-12-24)."),
}


# Testapper hos ordinære eiere (juristrunden for kilde 4, k4-06): identifikatoren eller tittelen har ordet test, dummy, demo eller mal.
TESTORD = re.compile(r"(^|[^a-zæøå])(test(?!ament)[a-zæøå]*|demo[a-zæøå]*|dummy|dev|mal)([^a-zæøå]|$)", re.IGNORECASE)

# Rettelser av eieren etter juristrunden for kilde 4 (runde 1 og 2, juristrunde/altinn_*/runde*.json og altinn-runde2-standpunkter.json).
# Mønsteret gjelder identifikatoren i kilden, så søsterskjemaene med samme feil rettes også. Appeieren er her en fellestjeneste,
# driftsleverandør eller et direktorat som lager skjemaet, mens saken behandles av en annen (k4-03).
LDIR, PATENT, POD, HDIR = ("0cf848ea-9fb8-413a-ad73-95e6d28ca109", "LANDBRUKSDIREKTORATET", "981544315"), \
    ("548dd129-7c5b-4cfd-9fb6-9b88b91dcbc1", "PATENTSTYRET", "971526157"), \
    ("6b38d6a7-19c1-4dc8-98e8-6ab2afd3f422", "POLITIDIREKTORATET", "982531950"), \
    ("bbabbed0-d4d4-4f02-a9b7-69ad0aab4c2c", "HELSEDIREKTORATET", "983544622")
RETTELSER = [
    ("altinn_ressurs", r"^app_dibk_(varselplanoppstart|uttalelse-varselplanoppstart|varselplanoppstartuttalelse|innsending-planforslag|uttalelse-hoffe)",
     ("klasse", "kommune"), "Kommunen er planmyndighet (plan- og bygningsloven § 3-3); Direktoratet for byggkvalitet eier bare fellestjenesten (al008)."),
    ("altinn_ressurs", r"^app_din_", ("klasse", "Tingretter"),
     "Saken behandles av den stedlig kompetente tingretten, ikke «Domstolene i Norge» som drifter innsendingen (al020)."),
    ("altinn_ressurs", r"^app_brg_jegerproveinstruktor", ("aktor", LDIR),
     "Landbruksdirektoratet autoriserer jegerprøveinstruktører (forskrift 2002/313 § 12a); Brønnøysundregistrene drifter appen (al033)."),
    ("altinn_skjemaoversikt", r"^/skjemaoversikt/bronnoysundregistrene/(autorisasjon-av|oppdatering-av-autorisasjon-for)-jegerproveinstruktorer/",
     ("aktor", LDIR), "Samme skjema som al033: Landbruksdirektoratet autoriserer."),
    ("altinn_skjemaoversikt", r"^/skjemaoversikt/landbruksdirektoratet/(egenerklaring-om-konsesjonsfrihet|soknad-om-konsesjon-pa-erverv)",
     ("klasse", "kommune"), "Erklæringen og konsesjonssøknaden sendes kommunen (konsesjonsloven, forskrift om konsesjonsfrihet § 4); "
                           "Landbruksdirektoratet fastsetter bare skjemaet (al016, runde 2)."),
    ("altinn_skjemaoversikt", r"^/skjemaoversikt/landbruksdirektoratet/kompensasjon-for-produksjonstap-ved-mrsa/", ("klasse", "statsforvalter"),
     "Statsforvalteren fatter vedtak (MRSA-forskriften §§ 5 og 6); Landbruksdirektoratet er klageinstans (al024)."),
    ("altinn_skjemaoversikt", r"^/skjemaoversikt/kultur-og-likestillingsdepartementet/godkjenning-av-organisasjoner-som-kan-innga-avtaler",
     ("aktor", PATENT), "Patentstyret godkjenner etter åndsverkloven § 63 tredje ledd (al029)."),
    ("altinn_skjemaoversikt", r"^/skjemaoversikt/politiet/(ordensvakt-i-egenvakthold|vekter)/", ("aktor", POD),
     "Politidirektoratet godkjenner (vaktvirksomhetsforskriften § 21 annet ledd); beskrivelsen sier at skjemaet sendes dit (al043, runde 2)."),
    ("altinn_skjemaoversikt", r"^/skjemaoversikt/direktoratet-for-e-helse/kjernejournal", ("aktor", HDIR),
     "Helsedirektoratet er dataansvarlig for kjernejournal (kjernejournalforskriften § 2, endret 2024) og etterfølgeren til Direktoratet "
     "for e-helse (Forvaltningsdatabasen enhet 57389); Norsk helsenett drifter bare løsningen (runde 2, 4d)."),
    ("altinn_ressurs", r"^app_ikta_", ("klasse", "kommune"),
     "IKT Agder IKS drifter appen for kommunene; bevillingen gis av kommunen (alkoholloven § 1-7; runde 2, 4c)."),
    ("altinn_ressurs", r"^app_ksdigi_", ("klasse", "kommune"),
     "KS Digitale fellestjenester drifter appen; ledsagerbevis utstedes av kommunen (runde 2, 4c)."),
    ("altinn_ressurs", r"^app_vigo_", ("klasse", "fylkeskommune"),
     "Novari IKS (Vigo) drifter appen for fylkeskommunene, som er løyvemyndighet for drosje (yrkestransportloven § 9; runde 2, 4c)."),
    ("altinn_ressurs", r"^app_staf_petroleum-dykker-lege", ("mangler", "Statsforvalteren i Rogaland"),
     "Statsforvalteren i Rogaland har landsdekkende ansvar for godkjenning av petroleums- og dykkerleger, ikke klassen; embetet finnes ikke i "
     "katalogen (runde 2, 4b)."),
]


def rettelse(kilde, ekstern_id):
    for k, mønster, (type_, verdi), grunn in RETTELSER:
        if k != kilde or not re.search(mønster, ekstern_id):
            continue
        if type_ == "klasse":
            return {"type": "klasse", "klasse": verdi, "grunn": grunn, "kilde_eier": None, "rettet": "juristrunden"}
        if type_ == "aktor":
            return {"type": "aktor", "aktor_id": verdi[0], "navn": verdi[1], "registernavn": verdi[1], "orgnr": verdi[2],
                    "koblingsregel": "juristrunden", "merknad": grunn}
        return {"type": "mangler", "grunn": f"Eieren «{verdi}» finnes ikke i aktørkatalogen. {grunn}", "kilde_eier": verdi, "orgnr": None}
    return None


def les(kilde, fil):
    return json.loads((FORARBEID / kilde / fil).read_text(encoding="utf-8"))


def eier(kilde, s, aktorer):
    """Eieren av én kildepost: {type: aktor|klasse|mangler|test, …}."""
    e = s.get("eier") or {}
    if s["koblingsregel"] == "ikke_aktor":
        return {"type": "test", "grunn": s.get("merknad") or "Altinns testorganisasjon"}
    if (r := rettelse(kilde, s["ekstern_id"])) is not None:
        return r
    if (TESTORD.search(re.sub(r"[_/-]", " ", s["ekstern_id"])) or TESTORD.search(s.get("navn") or "")):
        return {"type": "test", "grunn": "Testapp hos en ordinær eier: identifikatoren eller tittelen sier test, demo, dummy, dev eller mal (k4-06)."}
    if (e.get("organisasjonsnummer") or "") == STAF:
        k, g = KLASSER["orgnr:" + STAF]
        return {"type": "klasse", "klasse": k, "grunn": g, "kilde_eier": e.get("navn")}
    if s["koblingsregel"] == "klasse":
        hit = KLASSER.get("slug:" + (e.get("slug") or ""))
        if hit is None:
            return {"type": "mangler", "grunn": f"Kilden peker på «{e.get('navn')}», som ikke er én aktør eller en klasse i katalogen "
                                                f"({s.get('merknad')}).", "kilde_eier": e.get("navn")}
        return {"type": "klasse", "klasse": hit[0], "grunn": hit[1], "kilde_eier": e.get("navn")}
    if s.get("aktor_id"):
        a = aktorer.get(s["aktor_id"], {})
        return {"type": "aktor", "aktor_id": s["aktor_id"], "navn": e.get("navn") or a.get("navn"), "registernavn": a.get("navn"),
                "orgnr": a.get("organisasjonsnummer"), "koblingsregel": s["koblingsregel_detalj"], "merknad": s.get("merknad")}
    if (f := FDB_AKTORER.get(e.get("navn") or "") or FDB_AKTORER.get(e.get("slug") or "")) is not None:
        return {"type": "aktor", "aktor_id": f[0], "navn": e.get("navn") or e.get("slug"), "registernavn": f[1], "orgnr": f[2],
                "koblingsregel": "fdb_navnehistorikk", "merknad": f[3]}
    if (n := NYE_AKTORER.get(e.get("navn") or "")) is not None:
        return {"type": "aktor", "aktor_id": None, "navn": e.get("navn"), "registernavn": n[0], "orgnr": n[1], "koblingsregel": "orgnr",
                "merknad": n[2]}
    if (k := NYE_KLASSER.get(e.get("navn") or "")) is not None:
        return {"type": "klasse", "klasse": k[0], "grunn": k[1], "kilde_eier": e.get("navn")}
    return {"type": "mangler", "grunn": f"Eieren «{e.get('navn') or e.get('slug')}» finnes ikke i aktørkatalogen.", "kilde_eier": e.get("navn") or e.get("slug"),
            "orgnr": e.get("organisasjonsnummer") or None}


def score(p):
    m = p["metoder"]
    return (SIKKERHET[p["sikkerhet"]], len(m), "tittel" in m)


def main():
    poster, par = {}, defaultdict(list)
    for kilde in ALTINN:
        e = les(kilde, "eiere.json")
        for s in e["skjema"]:
            poster[(kilde, s["ekstern_id"])] = {"kildetype": kilde, "ekstern_id": s["ekstern_id"], "navn": s["navn"], "url": s["url"],
                                                "eier": eier(kilde, s, e["aktorer"])}
        for p in les(kilde, "overlapp.json")["par"]:
            if p["sikkerhet"] in SIKKERHET:
                par[(kilde, p["ekstern_id"])].append(p)

    # Regel 3: felles innsendingsportal.
    portal = set()
    for n, ps in par.items():
        if n[0] != "altinn_ressurs":
            continue
        kun_url = [p for p in ps if p["annen_kildetype"] == "altinn_skjemaoversikt" and p["metoder"] == ["url"]]
        eiere = {p["annen_aktor_id"] for p in kun_url}
        if len(kun_url) >= 2 and len(eiere) >= 2:
            portal |= {(n, ("altinn_skjemaoversikt", p["annen_ekstern_id"])) for p in kun_url}
            portal |= {(("altinn_skjemaoversikt", p["annen_ekstern_id"]), n) for p in kun_url}

    def beste(n, kilder):
        """Regel 2: de beste partnerne til posten n i hver av kildene."""
        ut = []
        for k in kilder:
            ps = [p for p in par.get(n, []) if p["annen_kildetype"] == k and (n, (k, p["annen_ekstern_id"])) not in portal]
            if ps:
                top = max(score(p) for p in ps)
                ut += [p for p in ps if score(p) == top]
        return ut

    aktive = {n for n, p in poster.items() if p["eier"]["type"] != "test"}
    tidligere = {n: beste(n, TIDLIGERE) for n in aktive}

    # Regel 4: komponentene i Altinn-kildene.
    forelder = {n: n for n in aktive}

    def finn(x):
        while forelder[x] != x:
            forelder[x] = forelder[forelder[x]]
            x = forelder[x]
        return x

    kanter = {}
    for n in aktive:
        andre = [k for k in ALTINN if k != n[0]]
        for p in beste(n, andre):
            m = (p["annen_kildetype"], p["annen_ekstern_id"])
            if m in aktive:
                forelder[finn(n)] = finn(m)
                kanter[(n, m)] = p
    komponenter = defaultdict(list)
    for n in aktive:
        komponenter[finn(n)].append(n)

    def ref(p, via=None):
        r = {"kildetype": p["annen_kildetype"], "ekstern_id": p["annen_ekstern_id"], "tittel": p["annen_tittel"], "metoder": p["metoder"],
             "sikkerhet": p["sikkerhet"], "samme_aktor": p["samme_aktor"]}
        if via:
            r["via"] = via
        return r

    nye, sammenslatt, utelatt = [], [], []
    for n, p in sorted(poster.items()):
        if p["eier"]["type"] == "test":
            utelatt.append({**p, "grunn": p["eier"]["grunn"]})
    for rot, medl in sorted(komponenter.items(), key=lambda x: sorted(x[1])[0]):
        medl = sorted(medl, key=lambda n: (ALTINN.index(n[0]), n[1]))
        direkte = {n: tidligere[n] for n in medl if tidligere[n]}
        if direkte:
            alle = {}
            for ps in direkte.values():
                for q in ps:
                    alle[(q["annen_kildetype"], q["annen_ekstern_id"])] = q
            for n in medl:
                til = [ref(q) for q in direkte[n]] if n in direkte else [ref(q, via=f"{m[0]}:{m[1]}") for m in direkte for q in direkte[m]]
                til = list({(t["kildetype"], t["ekstern_id"]): t for t in til}.values())
                sammenslatt.append({"kildetype": n[0], "ekstern_id": n[1], "navn": poster[n]["navn"], "url": poster[n]["url"],
                                    "eier_i_kilden": poster[n]["eier"], "til": til, "flertydig": len(til) > 1})
            continue
        losbare = [n for n in medl if poster[n]["eier"]["type"] in ("aktor", "klasse")]
        if not losbare:
            for n in medl:
                utelatt.append({**poster[n], "grunn": poster[n]["eier"]["grunn"],
                                "andre_poster": [f"{m[0]}:{m[1]}" for m in medl if m != n]})
            continue
        eier_n = losbare[0]
        ulike = {json.dumps({k: v for k, v in poster[m]["eier"].items() if k in ("type", "aktor_id", "klasse")}) for m in losbare}
        eierpost = poster[eier_n]
        e = dict(eierpost["eier"])
        # Ulike eiere i samme skjema: skjemaoversikten fører etaten skjemaet sendes til, ressursregisteret organisasjonen som eier appen
        # (for eksempel IT-leverandøren Hemit for Helse Møre og Romsdal). Eieren i skjemaoversikten går da foran.
        if len(ulike) > 1:
            so = [m for m in losbare if m[0] == "altinn_skjemaoversikt"]
            if so:
                e = dict(poster[so[0]]["eier"])
                e["grunn_eier"] = (f"Eierne er ulike i kildene; eieren i skjemaoversikten ({poster[so[0]]['eier'].get('navn') or poster[so[0]]['eier'].get('klasse')}) "
                                   f"går foran eieren av ressursen ({eierpost['eier'].get('navn') or eierpost['eier'].get('klasse')}).")
        referanser = []
        for m in medl:
            if m == eier_n:
                continue
            p = kanter.get((m, eier_n)) or kanter.get((eier_n, m))
            if p is None:  # i komponenten via en tredje post
                via = next(x for x in medl if (m, x) in kanter or (x, m) in kanter)
                p = kanter.get((m, via)) or kanter.get((via, m))
            referanser.append({"kildetype": m[0], "ekstern_id": m[1], "tittel": poster[m]["navn"], "metoder": p["metoder"],
                               "sikkerhet": p["sikkerhet"], "samme_aktor": p["samme_aktor"]})
        nye.append({"eier_kildetype": eier_n[0], "eier_ekstern_id": eier_n[1], "navn": eierpost["navn"], "url": eierpost["url"], "eier": e,
                    "referanser": referanser})

    sammendrag = {
        "poster": {k: sum(1 for n in poster if n[0] == k) for k in ALTINN},
        "nye_handlinger": len(nye),
        "nye_per_eierkilde": {k: sum(1 for x in nye if x["eier_kildetype"] == k) for k in ALTINN},
        "nye_med_klasse": sum(1 for x in nye if x["eier"]["type"] == "klasse"),
        "referanser_paa_nye": sum(len(x["referanser"]) for x in nye),
        "sammenslatt_med_tidligere": len(sammenslatt),
        "sammenslatt_per_kilde": {k: sum(1 for x in sammenslatt if x["kildetype"] == k) for k in ALTINN},
        "sammenslatt_til": {k: sum(1 for x in sammenslatt if any(t["kildetype"] == k for t in x["til"])) for k in TIDLIGERE},
        "sammenslatt_flertydig": sum(1 for x in sammenslatt if x["flertydig"]),
        "utelatt_test": sum(1 for x in utelatt if x["eier"]["type"] == "test"),
        "utelatt_mangler_eier": sum(1 for x in utelatt if x["eier"]["type"] == "mangler"),
        "felles_portal_par": len(portal) // 2,
        "reelle_skjema_med_flere_poster": sum(1 for x in nye if x["referanser"]) + len({tuple(sorted((t["kildetype"], t["ekstern_id"]) for t in x["til"]))
                                                                                        for x in sammenslatt}),
    }
    ut = {
        "kildetyper": ALTINN,
        "generert": date.today().isoformat(),
        "skript": "data/fasit/skjema/import/altinn/lag_importplan.py",
        "beskrivelse": "Importplanen for ressursregisteret: nye handlinger (én per reelt skjema, med Altinn-postene som referanser), poster som slås "
                       "sammen med en handling fra en tidligere kilde, og poster som utelates. Brukes av POST /api/eksterne-kilder/altinn/koble-til-handlinger.",
        "sammendrag": sammendrag,
        "nye": nye,
        "sammenslatt": sammenslatt,
        "utelatt": utelatt,
    }
    (MAPPE / "importplan.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(json.dumps(sammendrag, ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()

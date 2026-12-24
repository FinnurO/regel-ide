"""Lager regellaget for kommunenes skjema (kilde 5, docs/40 §8) fra juristrunden.

  python data/fasit/skjema/kommune_tjeneste/lag_regler.py

Leser juristrunde/kort.json, juristrunde/runde1-*.json og juristrunde/runde2.json (replikken går foran runde 1 for kortene den gjelder), og
forarbeidet (eiere.json). Skriver regler.json i denne mappa, som SkjemakoblingKonfig.Les leser sammen med data/fasit/skjema/skjemakobling.json:

1. kildens konfigurasjon (kommune_tjeneste) og aliasene for aktørene juristagenten har oppgitt med organisasjonsnummer;
2. regler per handling: skjema som lenker til en ekstern tjeneste der juristagenten har en annen ansvarlig enn kommunen, de eksterne lenkene
   i små klynger og skjemaene på en nabokommunes domene;
3. én regel per klynge blant de 300 største (treffer på klynge_id i eiere.json), med juristagentens art, ansvarlig og hjemmel;
4. en restregel for klyngene utenfor de 300 (én kommune hver): aktøren er kommunen, hjemmelen er ikke vurdert.

Hjemmelen blir usikker med grunn når juristagenten sier «usikker», når grunnlaget ligger utenfor korpuset, og når eId-en ikke finnes i
korpuset. Bare SELECT mot den delte basen. Bare standardbiblioteket.
"""
import collections
import json
import os
import re
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
JURIST = MAPPE / "juristrunde"
FORARBEID = MAPPE.parent / "forarbeid" / "kommune_tjeneste"
KILDE = "kommune_tjeneste"

# Statlige aktører juristagenten har nevnt uten organisasjonsnummer; numrene er slått opp i katalogen (virksomheter) 2026-12-24.
KJENTE = {
    "skatteetaten": "974761076", "kartverket": "971040238", "statens kartverk": "971040238", "husbanken": "942114184",
    "dsb": "974760983", "direktoratet for samfunnssikkerhet og beredskap": "974760983", "statens vegvesen": "971032081",
    "mattilsynet": "985399077", "miljødirektoratet": "999601391", "landbruksdirektoratet": "981544315",
}
# Klassene finnes som alias i skjemakobling.json («statsforvalteren», «fylkeskommunen»).
KLASSER = {"fylkeskommunen": "fylkeskommunen", "statsforvalteren": "statsforvalteren"}


def q(sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", "regelide", "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def kort_tekst(s, n=320):
    s = re.sub(r"\s+", " ", s or "").strip()
    return s if len(s) <= n else s[:n].rsplit(" ", 1)[0] + " …"


def les_vurderinger():
    """Runde 1 per kort; runde 2 (replikken) erstatter feltene i «endelig» for kortene den gjelder."""
    vurd = {}
    for f in sorted(JURIST.glob("runde1-*.json")):
        for v in json.loads(f.read_text(encoding="utf-8"))["vurderinger"]:
            vurd[v["id"]] = {**v, "_runde": 1}
    r2 = JURIST / "runde2.json"
    if r2.exists():
        for v in json.loads(r2.read_text(encoding="utf-8"))["vurderinger"]:
            vurd[v["id"]] = {**vurd[v["id"]], **v["endelig"], "_runde": 2, "_svar": v["svar"]}
    return vurd


def main():
    kort = {k["id"]: k for k in json.loads((JURIST / "kort.json").read_text(encoding="utf-8"))["kort"]}
    vurd = les_vurderinger()
    eiere = json.loads((FORARBEID / "eiere.json").read_text(encoding="utf-8"))
    aktorer = eiere["aktorer"]
    katalog = {r["organisasjonsnummer"]: r["navn"] for r in q(
        "select organisasjonsnummer, navn from virksomheter where organisasjonsnummer is not null and livsstatus is null and godkjenning <> 'avvist'")}

    alle_eider = {h["eid"] for v in vurd.values() for h in v.get("hjemler") or [] if h.get("eid")}
    funnet = {r["eid"]: r["eli"] for r in q(f"""select distinct n.eid, r.eli from rettskilde_noder n join rettskilder r on r."Id" = n.rettskilde_id
        where n.entitetsstatus = 'gjeldende' and r.entitetsstatus = 'gjeldende' and n.eid in ({",".join(lit(e) for e in sorted(alle_eider))})""")}

    alias, hull = {}, []

    def tolk_ansvarlig(tekst, utgiver_orgnr=None):
        """Juristens ansvarlig som (verdi til pipelinen, grunn til usikker aktør eller None)."""
        t = (tekst or "kommunen").strip()
        lav = t.lower()
        if lav in ("kommunen", "kommune", "utgiver"):
            return "utgiver", None
        if lav in KLASSER:
            return KLASSER[lav], None
        orgnr = list(dict.fromkeys("".join(x) for x in re.findall(r"(?<!\d)(\d{3}) ?(\d{3}) ?(\d{3})(?!\d)", t)))
        if not orgnr:
            orgnr = [nr for navn, nr in KJENTE.items() if lav == navn or re.match(re.escape(navn) + r"\b", lav)][:1]
        if not orgnr and lav.startswith("statsforvalteren"):
            return "statsforvalteren", None
        if not orgnr or len(orgnr) > 1 or ";" in t or re.search(r"\bmen\b", lav) or (orgnr[0] != "fylkeskommunen" and "fylkeskommunen" in lav):
            grunn = f"Juristagenten: den ansvarlige er «{kort_tekst(t, 200)}»."
            if utgiver_orgnr and utgiver_orgnr in orgnr:
                return "utgiver", grunn
            if len(orgnr) == 1 and orgnr[0] in katalog and not lav.startswith("kommunen"):
                alias.setdefault(orgnr[0], set()).add(t)
                return t, grunn
            return "utgiver", grunn
        nr = orgnr[0]
        if utgiver_orgnr and nr == utgiver_orgnr:
            return "utgiver", None
        if nr not in katalog:
            return "utgiver", f"Juristagenten: den ansvarlige er «{kort_tekst(t, 200)}», som ikke finnes i katalogen."
        alias.setdefault(nr, set()).add(t)
        return t, None

    def hjemmeldel(v):
        """(hjemler, uten_lovhjemmel, grunn til usikker hjemmel eller None) fra juristens svar."""
        hjemler, grunner = [], []
        for h in (v.get("hjemler") or [])[:2]:
            eid = h.get("eid") or ""
            if eid not in funnet:
                grunner.append(f"Bestemmelsen {h.get('etikett') or eid} finnes ikke i korpuset.")
                continue
            hjemler.append({"eli": funnet[eid], "eid": eid})
        uten = not hjemler and (bool(v.get("uten_lovhjemmel")) or v.get("art") == "informasjon")
        if v.get("utenfor_korpus"):
            u = v["utenfor_korpus"]
            grunner.append(f"Grunnlaget er {kort_tekst(u.get('lov'), 120)} {u.get('paragraf') or ''}".rstrip() + ", som ikke finnes med tekst i korpuset.")
        if not hjemler and not uten:
            grunner.append("Juristagenten har ikke gitt noen bestemmelse i korpuset.")
        if v.get("sikkerhet") != "sikker":
            grunner.insert(0, "Juristagenten: " + kort_tekst(v.get("uklarhet") or v.get("grunnlag")))
        return hjemler, uten, (" ".join(grunner) if grunner else None)

    def regel(rid, v, prefiks, utgiver_orgnr=None, **kriterier):
        hjemler, uten, hg = hjemmeldel(v)
        ansv, ag = tolk_ansvarlig(v.get("ansvarlig"), utgiver_orgnr)
        art = v.get("art") or ("myndighetsutovelse" if hjemler else "annet")
        r = {"id": rid, "kilder": [KILDE], "navn": None, "utelat": None, "art": art, "ansvarlig": ansv, "hjemler": hjemler,
             "begrunnelse": f"{prefiks}: {kort_tekst(v.get('grunnlag'), 700)}", **kriterier, "uten_lovhjemmel": uten}
        if ag:
            r["aktor_sikkerhet"], r["aktor_grunn"] = "usikker", ag
        if hg:
            r["hjemmel_sikkerhet"], r["hjemmel_grunn"] = "usikker", hg
        return r

    def runde(v):
        return "runde 2" if v["_runde"] == 2 else "runde 1"

    per_klynge = collections.defaultdict(list)
    for s in eiere["skjema"]:
        per_klynge[s["klynge_id"]].append(s)
    per_handling = {s["handling_id"]: s for s in eiere["skjema"]}

    # Innsnevringen etter presisjonsmålingen (presisjon/innsnevring.json): hjemmelen i disse klyngene er usikker.
    innsnevring = json.loads((MAPPE / "presisjon" / "innsnevring.json").read_text(encoding="utf-8"))["klynger"]

    klyngeregler, handlingsregler = [], []
    for kid, k in kort.items():
        if k["type"] != "klynge":
            continue
        v = vurd.get(kid)
        if v is None:
            hull.append(f"Ingen vurdering for klyngen {kid}.")
            continue
        kr = regel(f"kommune-{kid}", v, f"Juristagenten, {runde(v)} ({kid}, «{k['navn']}»)", klynger=[kid])
        if kid in innsnevring:
            kr["hjemmel_sikkerhet"] = "usikker"
            kr["hjemmel_grunn"] = (innsnevring[kid] + " " + (kr.get("hjemmel_grunn") or "")).strip()
        klyngeregler.append(kr)
        # Eksterne lenker i klyngen der juristagenten har en annen ansvarlig enn kommunen.
        klynge_ansv, _ = tolk_ansvarlig(v.get("ansvarlig"))
        for e in v.get("eksterne_lenker") or []:
            hs = sorted(s["handling_id"] for s in per_klynge[kid] if s.get("ekstern_lenke_til") == e.get("til"))
            ansv, _ = tolk_ansvarlig(e.get("ansvarlig"))
            if not hs or ansv in ("utgiver", klynge_ansv):
                continue
            # Hjemmelen er klyngens og er vurdert for kommunens skjema, ikke for etatens tjeneste: den blir usikker.
            ve = {**v, "ansvarlig": e.get("ansvarlig"), "grunnlag": e.get("grunnlag") or v.get("grunnlag")}
            r = regel(f"kommune-{kid}-lenke-{re.sub(r'[^a-z0-9]+', '-', e['til'].lower()).strip('-')}", ve,
                      f"Juristagenten, {runde(v)} ({kid}, lenke til {e['til']})", klynger=[kid], handlinger=hs)
            r["hjemmel_sikkerhet"] = "usikker"
            r["hjemmel_grunn"] = (f"Skjemaet lenker til {e['til']}; hjemmelen er klyngens og er ikke vurdert for tjenesten til "
                                  f"{e.get('ansvarlig')}. " + (r.get("hjemmel_grunn") or "")).strip()
            handlingsregler.append(r)

    for kid, k in kort.items():
        if k["type"] not in ("ekstern_lenke", "nabodomene"):
            continue
        v = vurd.get(kid)
        if v is None:
            hull.append(f"Ingen vurdering for {kid}.")
            continue
        hid = kid.split(":", 1)[1]
        utgiver = aktorer.get(per_handling[hid]["aktor_id"], {}).get("organisasjonsnummer")
        type_tekst = "ekstern lenke til " + k.get("til", "") if k["type"] == "ekstern_lenke" else "skjema på en nabokommunes domene"
        handlingsregler.append(regel(f"kommune-{k['type'].replace('_', '-')}-{hid[:8]}", v,
                                     f"Juristagenten, {runde(v)} ({type_tekst}: «{k['navn']}»)", utgiver_orgnr=utgiver, handlinger=[hid]))

    rest = {"id": "kommune-restklynger", "kilder": [KILDE], "navn": ".", "utelat": None, "art": "uavklart", "ansvarlig": "utgiver", "hjemler": [],
            "begrunnelse": "Restklynge utenfor de 300 største: skjemaet finnes hos én kommune, og navnet passer ingen av mønsterreglene i "
                           "forarbeidet. Aktøren er kommunen som har skjemaet på sin skjemaside (eiere.json). Hjemmelen er ikke vurdert (docs/40 §8).",
            "uten_lovhjemmel": False, "hjemmel_sikkerhet": "usikker",
            "hjemmel_grunn": "Restklynge hos én kommune: hjemmelen er ikke vurdert av juristagenten."}

    ut = {
        "beskrivelse": "Regellaget for kommunenes skjema (kilde 5, docs/40 §8), laget av lag_regler.py i denne mappa fra juristrunden "
                       "(juristrunde/). Leses av SkjemakoblingKonfig.Les sammen med skjemakobling.json. Den første regelen som treffer, gjelder.",
        "kilder": {KILDE: {
            "navn": "kommunenes skjemakataloger (kommune.no-skrapingen, 326 kommuner)",
            "utgiver": "kommunen (den kommunen som har skjemaet på sin skjemaside)",
            "utgiverformer": ["kommunen", "kommune", "kommunane", "kommunene"],
            "klasse": "kommune",
            "kontekst": "Kommunenes egne skjema: søknader, meldinger og klager i saker kommunen behandler, interne skjema, kontaktskjema og "
                        "lenker til statlige tjenester.",
        }},
        "aktoralias": [{"former": sorted(f), "orgnr": nr, "klasse": None} for nr, f in sorted(alias.items())],
        "regler": handlingsregler + klyngeregler + [rest],
    }
    (MAPPE / "regler.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    sikre = [r for r in klyngeregler if "hjemmel_sikkerhet" not in r and "aktor_sikkerhet" not in r]
    print(f"{len(klyngeregler)} klyngeregler, {len(sikre)} helt sikre ({sum(r['uten_lovhjemmel'] for r in sikre)} uten lovhjemmel); "
          f"{len(handlingsregler)} handlingsregler; {len(alias)} alias")
    for h in hull:
        print("  HULL:", h)


if __name__ == "__main__":
    main()

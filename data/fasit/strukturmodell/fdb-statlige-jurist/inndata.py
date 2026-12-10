"""Juristrunde på #557 (aktive statlige virksomheter fra Forvaltningsdatabasen, docs/37 §11): vurderingskort fra den delte basen `regelide`.
Kjør: python inndata.py inndata.json

Bare lesing: SELECT i en skrivebeskyttet transaksjon, GET mot API-et på 5187 (Forvaltningsdatabasen via appens klient, med cache) og GET mot
Enhetsregisterets åpne API. Ingenting skrives.

Tre deler:
- H01–H09: de nye aktørene (oppdagelseskilde monster:fdb-statlige) med et typet hjemmelsfunn (H1 instruks, H2 oppretting, H3 navnevedtak). Funnene
  lagres ikke i basen. De regnes ut på nytt her med samme søk og samme regel som FdbStatligeRegler.Sokenavn/Hjemmelstype og
  ForvaltningsdatabaseStatligeTjeneste.SokHjemmelAsync (gjeldende noder som ikke er merknader, i gjeldende rettskilder med status Gjeldende).
- C01–C10: de ti tvetydige (c) fra docs/37 §11.3, med enhetene i Forvaltningsdatabasen, aktørene hos oss og orgnr i Enhetsregisteret.
- S01–S15: 15 av de 54 nye aktørene uten typet funn, trukket med frøet under.
"""
import json, os, random, re, subprocess, sys, time, unicodedata, urllib.parse, urllib.request

DB = "regelide"
FRO = "fdb-statlige-jurist-2026-12-10"
API = "http://localhost:5187"
BRUKER = "7f28d1d7-b08e-4530-ad80-7a856ee4a42f"
KILDE = "monster:fdb-statlige"
SITERING = ("Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 10. desember 2026, fra "
            "https://forvaltningsdatabasen.sikt.no/")

# De ti c-ene i docs/37 §11.3: enheten i Forvaltningsdatabasen (id) og regelen.
C_ENHETER = [
    (7824, "C3"), (38602, "C3"), (7810, "C3"), (57043, "C3"), (13657, "C3"), (55340, "C3"), (55310, "C8"), (9631, "C7"), (21822, "C7"),
    (21765, "C7"),
]
# Hovedkontor (grunnenhet 11) som hører til en etat i utvalget (docs/37 §11.2 U3), slått opp i Forvaltningsdatabasen.
HOVEDKONTOR = {13657: [13658], 55340: [13655], 55310: [13618]}


def q(sql, forsok=3):
    for i in range(forsok):
        try:
            return _q(sql)
        except RuntimeError:
            if i == forsok - 1: raise
            time.sleep(1)


def _q(sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    wrapped = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", DB, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=wrapped.encode("utf-8"), capture_output=True, env=env)
    if r.returncode: raise RuntimeError(r.stderr.decode("utf-8", "replace"))
    lines = [l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")]
    return json.loads("\n".join(lines))


def lit(s): return "'" + s.replace("'", "''") + "'"


def get(url, headers=None):
    req = urllib.request.Request(url, headers={"User-Agent": "regel-ide-juristrunde", **(headers or {})})
    try:
        with urllib.request.urlopen(req, timeout=60) as r:
            return json.loads(r.read().decode("utf-8"))
    except urllib.error.HTTPError as e:
        if e.code in (404, 410): return None
        raise


_fdb = {}


def fdb(eid):
    if eid not in _fdb:
        d = get(f"{API}/api/eksterne/forvaltningsdatabasen/enheter/{eid}", {"X-Bruker-Id": BRUKER})["data"]
        t = lambda s: s.strip() if isinstance(s, str) else s
        _fdb[eid] = {
            "id": d["id"], "navn": t(d["navn"]), "kortnavn": t(d.get("kortnavn")), "tilknytningsform": d.get("tilknytningsform"),
            "overordnet": d.get("overordnet"), "etablert": d.get("etablert"), "etableringstype": d.get("etableringstype"),
            "aktiv": d.get("aktiv"), "orgnr": [str(o) for o in d.get("organisasjonsnumre") or []],
            "lenke": f"https://forvaltningsdatabasen.sikt.no/enheter/{d['id']}",
            "endringshistorie": [
                {k: v for k, v in {
                    "dato": h.get("dato"), "type": h.get("endringstype"), "navn": t(h.get("navn")), "overordnet": h.get("overordnet"),
                    "dokumentasjon": (re.sub(r"\s+", " ", h["dokumentasjon"]).strip()[:600] if h.get("dokumentasjon") else None),
                }.items() if v}
                for h in d.get("endringshistorie") or []],
        }
    return _fdb[eid]


_brreg = {}


def brreg(orgnr):
    """Enhetsregisteret: hovedenhet, ellers underenhet (med hovedenheten)."""
    if orgnr in _brreg: return _brreg[orgnr]
    time.sleep(0.2)
    e = get(f"https://data.brreg.no/enhetsregisteret/api/enheter/{orgnr}")
    if e is not None:
        ut = {"orgnr": orgnr, "art": "hovedenhet", "navn": e.get("navn"), "organisasjonsform": (e.get("organisasjonsform") or {}).get("kode"),
              "sektor": (e.get("institusjonellSektorkode") or {}).get("kode"), "overordnet_enhet": e.get("overordnetEnhet"),
              "registrert": e.get("registreringsdatoEnhetsregisteret"), "slettet": e.get("slettedato"),
              "slettet_merknad": "slettet" if e.get("slettedato") else None}
        if e.get("slettedato") is None and e.get("respons_klasse") == "SlettetEnhet": ut["slettet"] = "ja"
    else:
        u = get(f"https://data.brreg.no/enhetsregisteret/api/underenheter/{orgnr}")
        if u is not None:
            ut = {"orgnr": orgnr, "art": "underenhet", "navn": u.get("navn"), "organisasjonsform": (u.get("organisasjonsform") or {}).get("kode"),
                  "hovedenhet": u.get("overordnetEnhet"), "registrert": u.get("registreringsdatoEnhetsregisteret"), "slettet": u.get("slettedato")}
        else:
            ut = {"orgnr": orgnr, "art": "ikke funnet (verken hoved- eller underenhet)"}
    ut = {k: v for k, v in ut.items() if v is not None}
    _brreg[orgnr] = ut
    if ut.get("art") == "underenhet" and ut.get("hovedenhet"):
        ut["hovedenhet_data"] = brreg(ut["hovedenhet"])
    if ut.get("overordnet_enhet") and ut["overordnet_enhet"] != orgnr:
        o = brreg(ut["overordnet_enhet"])
        ut["overordnet_enhet_navn"] = o.get("navn")
    return ut


# --- Hjemmelsfunn: samme regel som FdbStatligeRegler.Sokenavn og Hjemmelstype (C#), oversatt til Python ---
L = r"[^\W\d_]"
ORGANORD = ("organ|forvaltningsorgan|etat|direktorat|tilsyn|nemnd|nemnda|utval|utvalg|råd|institutt|institusjon|universitet|"
            "høgskole|høyskole|høgskule|myndighet|ombud|kontor|senter|kommisjon|fond|statsbank|statsforetak|virksomhet|verk")


def sokenavn(navn_liste):
    ut = []
    for n in navn_liste:
        ut.append(n)
        m = re.match(r"^(.{5,}?)(?:\s+\(|\s+[-–]\s+|,\s+)", n)
        if m: ut.append(m.group(1).strip())
    sett = []
    for n in ut:
        if len(n) >= 5 and n not in sett: sett.append(n)
    return sett


def hjemmelstype(navn, tittel, tekst):
    if "instruks" in tittel.lower() and navn in tittel: return "H1 instruks"
    for setning in re.split(r"(?<=[.;:])\s+", tekst):
        i = setning.find(navn)
        if i < 0: continue
        if re.search(r"\boppre(?:tt|tter|ttes|tta|ttet|ttast)\b", setning, re.I) or re.match(
                re.escape(navn) + rf"\s+(?:er|skal\s+være|skal\s+vere)\s+(?:et|en|ei|eit)\s+(?:(?:{L}|-)+\s+){{0,5}}?(?:{L}|-)*(?:{ORGANORD})(?!{L})",
                setning[i:], re.I):
            return "H2 oppretting"
        if re.search(r"\b(?:endres|endrast|endret|endra)\s+til\b|\bskal\s+(?:hete|heite)\b|\bnytt\s+namn|\bnytt\s+navn", setning, re.I) or re.search(
                r"\b(?:endres|endrast|endret|endra)\b.*\btil\s+«?" + re.escape(navn), setning, re.I):
            return "H3 navnevedtak"
    return None


def hjemmelsfunn(navn_liste):
    funn, forekomster = [], 0
    for n in sokenavn(navn_liste):
        noder = q(f"""select n.rettskilde_id::text rk, n.eid, n.tekst, r.tittel, r.eli from rettskilde_noder n join rettskilder r on r."Id"=n.rettskilde_id
            where n.entitetsstatus='gjeldende' and not n.er_merknad and n.tekst is not null and strpos(n.tekst, {lit(n)})>0
              and r.entitetsstatus='gjeldende' and r.status='Gjeldende' order by r.tittel, n.eid limit 500""")
        titler = q(f"""select "Id"::text rk, tittel, eli from rettskilder where entitetsstatus='gjeldende' and status='Gjeldende'
            and strpos(tittel, {lit(n)})>0 and lower(tittel) like '%instruks%' order by tittel, eli limit 20""")
        for t in titler: funn.append({"type": "H1 instruks", "navn": n, "rettskilde": t["tittel"], "eid": t["eli"] or "", "utdrag": t["tittel"],
                                      "_rk": t["rk"], "rettskilde_eli": t["eli"]})
        forekomster += len(noder)
        for x in noder:
            ty = hjemmelstype(n, x["tittel"] or "", x["tekst"]) or "nevnt"
            i = x["tekst"].find(n)
            fra = max(0, i - 80)
            utdrag = re.sub(r"\s*\n\s*", " ", x["tekst"][fra:fra + len(n) + 280])
            funn.append({"type": ty, "navn": n, "rettskilde": x["tittel"], "eid": x["eid"], "utdrag": utdrag, "_rk": x["rk"], "rettskilde_eli": x["eli"]})
    sett, ut = set(), []
    for f in funn:
        k = (f["type"], f["_rk"], f["eid"])
        if k not in sett:
            sett.add(k)
            ut.append(f)
    ut.sort(key=lambda f: (0 if f["type"].startswith("H") else 1, f["type"], f["rettskilde"]))
    return ut, forekomster


def aktor(vid):
    a = q(f"""select v."Id"::text id, v.navn registernavn, v.organisasjonsnummer orgnr, v.organisasjonsform_kode orgform, v.sektorkode,
        v.godkjenning, v.livsstatus, v.oppdagelses_kilde, v.aktortype from virksomheter v where v."Id"={lit(vid)}""")[0]
    a["navneformer"] = q(f"""select term, navneformgrunn, kunnskapsstatus, lovreferanse_eid eid, godkjenning, oppdagelses_kilde
        from begreper where virksomhet_referanse_id={lit(vid)} and entitetsstatus='gjeldende' order by term""")
    a["r_kanter_ut"] = q(f"""select s."Id"::text kant_id, s.typekode type, d.navn til, d."Id"::text til_id, s.status, s.oppdagelses_kilde,
        s.kunnskapsstatus from strukturkanter s join virksomheter d on d."Id"=s.til_virksomhet_id
        where s.fra_virksomhet_id={lit(vid)} and s.kategori='R' and s.entitetsstatus='gjeldende'""")
    a["antall_kanter"] = q(f"""select count(*) n from strukturkanter where entitetsstatus='gjeldende'
        and (fra_virksomhet_id={lit(vid)} or til_virksomhet_id={lit(vid)})""")[0]["n"]
    a["fdb_koblinger"] = q(f"""select ekstern_id, eksternt_navn, koblingsregel from virksomhet_eksterne_referanser where virksomhet_id={lit(vid)}""")
    return a


def main(ut_fil):
    nye = q(f"""select v."Id"::text id from virksomheter v where v.oppdagelses_kilde={lit(KILDE)} order by v.navn""")
    kort_h, kandidater_s, tall = [], [], {"nye": len(nye)}
    for r in nye:
        a = aktor(r["id"])
        enheter = [fdb(int(k["ekstern_id"])) for k in a["fdb_koblinger"]]
        navn = []
        for e in enheter:
            for n in (e["navn"], e["kortnavn"]):
                if n and n not in navn: navn.append(n)
        funn, forekomster = hjemmelsfunn(navn)
        typede = [f for f in funn if f["type"] != "nevnt"]
        # Vurderingsenheten er gruppen (type, rettskilde): H1 gir ett funn per node i en instruks med navnet i tittelen. Gruppen skilles på
        # rettskildens id, ikke tittelen: to instrukser kan ha samme tittel (Norad 2013 og 2020; rettet etter runde 1).
        grupper = []
        for f in typede:
            g = next((g for g in grupper if g["type"] == f["type"] and g["_rk"] == f["_rk"]), None)
            if g is None:
                grupper.append({"g": len(grupper) + 1, "type": f["type"], "rettskilde": f["rettskilde"], "rettskilde_eli": f["rettskilde_eli"],
                                "navn": f["navn"], "eid": f["eid"], "utdrag": f["utdrag"], "antall_funn": 1, "_rk": f["_rk"]})
            else:
                g["antall_funn"] += 1
        for x in grupper + funn: x.pop("_rk", None)
        kort = {"aktor": a, "forvaltningsdatabasen": enheter, "brreg": brreg(a["orgnr"]),
                "funn_grupper": grupper, "hjemmelsfunn": typede, "nevnt_antall": len(funn) - len(typede), "nevnt_eksempler": [f for f in funn if f["type"] == "nevnt"][:3],
                "forekomster": forekomster}
        (kort_h if typede else kandidater_s).append(kort)
    tall["med typet funn"] = len(kort_h)
    tall["uten typet funn"] = len(kandidater_s)

    for i, k in enumerate(kort_h, 1): k["id"] = f"H{i:02d}"
    rng = random.Random(FRO)
    utvalg = sorted(rng.sample(sorted(kandidater_s, key=lambda k: k["aktor"]["id"]), 15), key=lambda k: k["aktor"]["registernavn"])
    for i, k in enumerate(utvalg, 1):
        k["id"] = f"S{i:02d}"
        k["hjemmelsfunn"] = []
        k["funn_grupper"] = []

    kort_c = []
    for i, (eid, regel) in enumerate(C_ENHETER, 1):
        e = fdb(eid)
        hk = [fdb(h) for h in HOVEDKONTOR.get(eid, [])]
        orgnr = []
        for x in [e] + hk:
            for o in x["orgnr"]:
                if o not in orgnr: orgnr.append(o)
        navn = [n for x in [e] + hk for n in (x["navn"], x["kortnavn"]) if n]
        sok = " or ".join(f"lower(b.term)=lower({lit(n)}) or lower(v.navn)=lower({lit(n)})" for n in navn)
        treff = q(f"""select distinct v."Id"::text id from virksomheter v left join begreper b on b.virksomhet_referanse_id=v."Id"
            and b.entitetsstatus='gjeldende' where ({sok}) or v.organisasjonsnummer in ({','.join(lit(o) for o in orgnr) or "''"})""")
        aktorer = [aktor(t["id"]) for t in treff]
        for a in aktorer:
            if a["orgnr"]: a["brreg"] = brreg(a["orgnr"])
        kort_c.append({"id": f"C{i:02d}", "regel": regel, "forvaltningsdatabasen": e, "hovedkontor": hk,
                       "brreg_fdb_orgnr": [brreg(o) for o in orgnr], "aktorer_hos_oss": aktorer})

    regler = {
        "C3": "samme navn hos oss med et annet orgnr", "C7": "ingen aktiv hovedenhet i Enhetsregisteret", "C8": "flere aktive hovedenheter",
    }
    data = {
        "beskrivelse": "Juristrunde på #557 (docs/37 §11), aktive statlige virksomheter fra Forvaltningsdatabasen, skrevet til den delte basen "
                       "2026-12-10. Bare lesing.",
        "base": DB, "fro": FRO, "tall": tall, "sitering": SITERING,
        "forbehold": "Forvaltningsdatabasen er ekstern kilde utenfor korpus og aldri hjemmel (CLAUDE.md §24). Identiteten avgjøres av vedtaket.",
        "hjemmelstyper": {
            "H1 instruks": "rettskildens tittel har «instruks» og navnet",
            "H2 oppretting": "setningen med navnet har «oppretter/opprettes …», eller «NAVN er/skal være et … <organord>»",
            "H3 navnevedtak": "setningen med navnet har «endres … til», «skal hete», «nytt navn»",
        },
        "c_regler": regler,
        "kort": kort_h + kort_c + utvalg,
    }
    with open(ut_fil, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)
    print(json.dumps(tall, ensure_ascii=False), file=sys.stderr)
    print("H:", [k["aktor"]["registernavn"] for k in kort_h], file=sys.stderr)
    print("S:", [k["aktor"]["registernavn"] for k in utvalg], file=sys.stderr)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "inndata.json")

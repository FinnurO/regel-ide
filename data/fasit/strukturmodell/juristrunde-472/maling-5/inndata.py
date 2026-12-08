"""Måling 5 (#503 og #504): vurderingskort fra kopien regelide_503 (bare lesing).
Kjør: python inndata.py inndata.json

Kopien er en klone av den delte basen 2026-12-08. Kaldkjøringen skrev først #503 (hjemmelsstatus, «Hjemmel opphevet» og «Utgått aktør»
med ?skriv=true&oppfrisk=true), så #503 og #504 sammen. Øyeblikkskopiene z503_hs0/z503_funn0 (før), z503_hs1/z503_funn1 (etter #503) og
tabellene slik de står nå (etter #504) er det kortene leses av.
- N01–N06 (#503): de forskriftene som har en hjemmelsrad med status «opphevet for nye tilfeller» (fem har samlet status «opphevet for nye
  tilfeller»), og LTI/forskrift/2007-12-19-1562 der påstanden ble oppfrisket med den nye linjen.
- I01–I17 (#504 a): alle #472-funn som endret seg med #504 (forklart bort, oppfrisket, nytt), med hjemmelsradene som fikk rollen «ikke nevnt».
- I18–I29 (#504 a): 12 andre rader med rollen «ikke nevnt», trukket med frø 20261208 og stratifisert etter status (aktiv 6, videreført 2, ukjent 2,
  opphevet 1, opphevet bestemmelse 1).
- Q01–Q06 (#504 b): 6 av de 25 nye kildefeilene (frø 20261208).
- K01–K06 (kontroll for a): lov-rader med rolle NULL der hjemmelsteksten ikke nevner loven med dato og nummer, men regelen ikke slo til
  (frø 20261208). Spørsmålet er om regelen burde slått til.
"""
import json, os, random, re, subprocess, sys

DB = "regelide_503"
FRO = 20261208


def q(sql, forsok=3):
    try:
        return _q(sql)
    except RuntimeError:
        # podman exec kan feile forbigående: prøv igjen.
        if forsok <= 1: raise
        return q(sql, forsok - 1)


def _q(sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    wrapped = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", DB, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=wrapped.encode("utf-8"), capture_output=True, env=env)
    if r.returncode: raise RuntimeError(r.stderr.decode("utf-8", "replace"))
    lines = [l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")]
    return json.loads(chr(10).join(lines))


def lit(s): return "'" + s.replace("'", "''") + "'"


def kort_eli(e):
    m = re.search(r"/eli/(.*?)/nor(/.*)?$", e or "")
    return (m.group(1) + (m.group(2) or "")) if m else e


# Alt som trengs, lest i få oppslag.
KILDER = {r["id"]: r for r in q("""select "Id"::text id, eli, dokument_id, tittel, annet_om_dokumentet hjemmelstekst, kildeform, rent_endringsvedtak
    from rettskilder where kildetype='Forskrift' and entitetsstatus='gjeldende' and importrolle='primaer'""")}
DOK = {r["id"]: r["dokument_id"] for r in q("""select "Id"::text id, dokument_id from rettskilder where dokument_id is not null""")}


def forskrift(rk):
    k = KILDER[rk]
    return {x: k[x] for x in ("dokument_id", "tittel", "hjemmelstekst", "kildeform", "rent_endringsvedtak")}


HS = {}
for h in q("""select rettskilde_hjemmel_id::text id, rettskilde_id::text rk, hjemmel_eid, hjemmel_eli, rolle, rolle_regel, status,
                   opphevet_av_rettskilde_id::text oa, opphevet_av_eid, opphevet_av_sitat, videreforing_rettskilde_id::text vk, videreforing_form,
                   videreforing_sitat, kunnskapsstatus from hjemmelsstatus"""):
    HS.setdefault(h["rk"], []).append(h)
FOR = {r["id"]: r for r in q("select rettskilde_hjemmel_id::text id, rolle, rolle_regel, status from z503_hs1")}


def hjemler(rk):
    ut = []
    for h in sorted(HS.get(rk, []), key=lambda h: h["hjemmel_eid"]):
        d = {"hjemmel": kort_eli(h["hjemmel_eid"]), "rolle": h["rolle"], "rolle_regel": h["rolle_regel"], "rolle_for_504": FOR.get(h["id"], {}).get("rolle"),
             "status": h["status"], "opphevet_av": DOK.get(h["oa"]), "opphevet_av_eid": kort_eli(h["opphevet_av_eid"]),
             "opphevet_av_sitat": h["opphevet_av_sitat"], "videreforing_kilde": DOK.get(h["vk"]), "videreforing_form": h["videreforing_form"],
             "videreforing_sitat": h["videreforing_sitat"], "kunnskapsstatus": h["kunnskapsstatus"]}
        ut.append({k: v for k, v in d.items() if v is not None})
    return ut


def funn(nokkel, tabell="funn"):
    kol = "status, undertype, tittel, beskrivelse" + (", forklart_bort_begrunnelse" if tabell == "funn" else "")
    r = q(f"select {kol} from {tabell} where ekstern_nokkel={lit(nokkel)}")
    return r[0] if r else None


def nokkel(rk): return "hjemmel-opphevet:" + kort_eli(KILDER[rk]["eli"]) + "/nor"


rnd = random.Random(FRO)
kort, brukt = [], set()

# ---- N: #503 ----
n_rk = sorted({h["rk"] for l in HS.values() for h in l if h["status"] == "opphevet_for_nye_tilfeller"}, key=lambda rk: KILDER[rk]["dokument_id"])
SAMLET_NYE = {"DEL/forskrift/1993-08-06-801", "DEL/forskrift/1997-06-23-629", "DEL/forskrift/2007-03-02-1264", "DEL/forskrift/2011-07-06-746",
              "DEL/forskrift/2011-07-06-747"}
n = 0
for rk in n_rk:
    d = KILDER[rk]["dokument_id"]
    if d not in SAMLET_NYE and d != "LTI/forskrift/2007-12-19-1562": continue
    n += 1
    brukt.add(d)
    nk = nokkel(rk)
    kort.append({
        "id": f"N{n:02d}", "sak": "#503", "forskrift": forskrift(rk),
        "foreslatt": {
            "pastand": "Hjemmelsraden(e) til arveavgiftsloven 1964 har status «opphevet for nye tilfeller»: lov 13. desember 2013 nr. 110 kap. I første "
                       "ledd opphever loven, men «Opphevelsen gis virkning for gaver som ytes 1. januar 2014 eller senere og arv etter dødsfall som "
                       "skjer 1. januar 2014 eller senere.» For de eldre tilfellene gjelder loven etter ordlyden fortsatt. Den samlede statusen følger "
                       "svakeste premiss: «opphevet for nye tilfeller» når ingenting annet faller; faller en annen hjemmel, teller den som en som bærer "
                       "de eldre tilfellene (blandede/uavklart).",
            "samlet_status_etter_503": "opphevet_for_nye_tilfeller" if d in SAMLET_NYE else "uavklart",
            "hjemmelsstatus": hjemler(rk),
            "funn_for": funn(nk, "z503_funn0"), "funn_etter_503": funn(nk, "z503_funn1"), "funn_etter_504": funn(nk),
            "funn_hvis_bryteren_er_paa": "Undertype «opphevet_for_nye_tilfeller», tittel «Hjemmel opphevet for nye tilfeller: …», påstand: «Minst én hjemmel "
                       "som teller, er opphevet bare for nye tilfeller: opphevingen gis virkning for tilfeller fra en viss dato, og for de eldre tilfellene "
                       "gjelder loven etter ordlyden fortsatt. Forskriften kan derfor ha virkning for de eldre tilfellene. Om det finnes slike tilfeller som "
                       "ikke er avsluttet, og om en annen hjemmel bærer de nye, er ikke kontrollert.» Aldri «mulig bortfalt», uten punktet «Ny hjemmel». "
                       "Bryteren er av: da lages ingen nye funn, og det lagrede funnet (undertype hjemmel_opphevet) røres ikke.",
        },
        "sporsmal": "Er markeringen «opphevet for nye tilfeller» riktig for hjemmelsradene og for den samlede statusen? Bør forskriften gi funn med egen "
                    "undertype (bryteren på), eller ikke gi funn (det lagrede funnet forklares bort)? Begrunn.",
    })

# ---- I: #504 (a) ----
endret = q("""select f.ekstern_nokkel, (select k.rettskilde_id::text from funn_koblinger k where k.funn_id=f."Id" and k.rolle='gjelder_bestemmelse' limit 1) rk
    from funn f left join z503_funn1 z on z.id=f."Id" where f.oppdagelses_kilde='monster:hjemmel-opphevet'
    and (z.id is null or (z.status,z.undertype,z.tittel,z.beskrivelse) is distinct from (f.status,f.undertype,f.tittel,f.beskrivelse))
    order by f.ekstern_nokkel""")
eli_til_rk = {kort_eli(k["eli"]): rk for rk, k in KILDER.items() if k["eli"]}
i = 0
for e in endret:
    rk = e["rk"] or eli_til_rk[e["ekstern_nokkel"].split(":", 1)[1][:-4]]
    if KILDER[rk]["dokument_id"] in brukt and KILDER[rk]["dokument_id"] != "LTI/forskrift/2007-12-19-1562": continue
    brukt.add(KILDER[rk]["dokument_id"])
    i += 1
    kort.append({"id": f"I{i:02d}", "sak": "#504 a", "forskrift": forskrift(rk),
                 "foreslatt": {"regel": "En lov i Lovdatas hjemmelsliste (basedOn) som hjemmelsteksten ikke nevner, får rollen «ikke_nevnt» og teller ikke "
                                        "som premiss i den samlede statusen. «rolle_for_504» er rollen før regelen.",
                               "hjemmelsstatus": hjemler(rk), "funn_for": funn(e["ekstern_nokkel"], "z503_funn1"), "funn_etter": funn(e["ekstern_nokkel"])},
                 "sporsmal": "Er det riktig at radene med rollen «ikke_nevnt» ikke nevnes i hjemmelsteksten og ikke er premisser for forskriften? Er "
                             "utfallet for funnet (forklart bort, ny undertype, nytt funn) riktig?"})
rader = sorted([h for l in HS.values() for h in l if h["rolle"] == "ikke_nevnt"], key=lambda h: h["id"])
for status, antall in {"aktiv": 6, "viderefort": 2, "ukjent": 2, "opphevet": 1, "opphevet_bestemmelse": 1}.items():
    kandidater = [r for r in rader if r["status"] == status and r["rk"] in KILDER]
    rnd.shuffle(kandidater)
    valgt = 0
    for r in kandidater:
        if KILDER[r["rk"]]["dokument_id"] in brukt: continue
        brukt.add(KILDER[r["rk"]]["dokument_id"])
        i += 1
        kort.append({"id": f"I{i:02d}", "sak": "#504 a", "forskrift": forskrift(r["rk"]),
                     "foreslatt": {"regel": "Rollen «ikke_nevnt» for hjemmelen under: hjemmelsteksten nevner den ikke, og den teller ikke som premiss.",
                                   "hjemmel": kort_eli(r["hjemmel_eid"]), "status": r["status"], "hjemmelsstatus": hjemler(r["rk"])},
                     "sporsmal": "Nevner hjemmelsteksten denne loven (med dato, kortnavn, tittel eller på annen måte)? Er den en premiss for forskriften?"})
        valgt += 1
        if valgt == antall: break

# ---- Q: #504 (b) ----
kf = q("""select k.rettskilde_id::text rk, k.beskrivelse from kildefeil k where k.funnet_av_mekanisme='monster:hjemmel-opphevet' order by k.rettskilde_id""")
rnd.shuffle(kf)
for j, k in enumerate(kf[:6], 1):
    kort.append({"id": f"Q{j:02d}", "sak": "#504 b", "forskrift": forskrift(k["rk"]),
                 "foreslatt": {"kildefeil": k["beskrivelse"], "type": "opphevet_av_annen_kilde"},
                 "sporsmal": "Er forskriften opphevet i sin helhet av kilden som nevnes, slik at det er en kildefeil at den står som gjeldende?"})

# ---- K: kontroll for (a) ----
MND = ["januar", "februar", "mars", "april", "mai", "juni", "juli", "august", "september", "oktober", "november", "desember"]


def nevnt(eli, t):
    m = re.search(r"/eli/lov/(\d{4})/(\d\d)/(\d\d)/(\d+)", eli or "")
    if not m: return True
    y, mo, d, nr = m.groups()
    return re.search(rf"\b{int(d)}\.?\s*{MND[int(mo) - 1]}\s+{y}\s*nr\.?\s*{nr}\b", t or "") is not None


null = sorted([h for l in HS.values() for h in l if h["rolle"] is None and h["rk"] in KILDER and "/eli/lov/" in (h["hjemmel_eli"] or "")
               and "/1814/05/17/" not in h["hjemmel_eli"] and (KILDER[h["rk"]]["hjemmelstekst"] or "")
               and not nevnt(h["hjemmel_eli"], KILDER[h["rk"]]["hjemmelstekst"])], key=lambda h: h["id"])
rnd.shuffle(null)
j = 0
for r in null:
    if KILDER[r["rk"]]["dokument_id"] in brukt: continue
    brukt.add(KILDER[r["rk"]]["dokument_id"])
    j += 1
    kort.append({"id": f"K{j:02d}", "sak": "#504 a, kontroll", "forskrift": forskrift(r["rk"]),
                 "foreslatt": {"regel": "Regelen slo IKKE til: hjemmelen under har fortsatt rolle NULL (ikke vurdert) og teller som premiss.",
                               "hjemmel": kort_eli(r["hjemmel_eid"]), "status": r["status"], "hjemmelsstatus": hjemler(r["rk"])},
                 "sporsmal": "Nevner hjemmelsteksten denne loven? Burde regelen slått til (rollen «ikke_nevnt»)?"})
    if j == 6: break

ut = {"sak": "#503, #504 (#472)", "dato": "2026-12-08", "database": DB, "antall": len(kort),
      "populasjon": {"ikke_nevnt_rader": len(rader), "kontroll_kandidater": len(null), "nye_kildefeil": len(kf)},
      "grunnlag": "Kaldkjøringen i kopien regelide_503: #503 først, så #503 og #504 sammen. Se docs/33.", "kort": kort}
json.dump(ut, open(sys.argv[1], "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(kort), "kort:", ", ".join(k["id"] for k in kort), ut["populasjon"])

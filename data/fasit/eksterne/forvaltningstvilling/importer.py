"""Kobler lista «Feil i lovverket» fra forvaltningstvilling.no til korpuset vårt, og skriver koblinger.json og korpustekst.json.

  python -I data/fasit/eksterne/forvaltningstvilling/importer.py [--db regelide]

Leser kilde/rule_faults.jsonl (hentet én gang, se README.md) og slår opp dokumentet og paragrafen i korpuset. Spørringene går i en
skrivebeskyttet transaksjon (bare SELECT) via podman, som slaa_opp_lover.py. lovdata.no kontaktes aldri: ELI-en er en identifikator
som står i korpuset, og lages av dokument-id-en i lista (law:ÅÅÅÅ-MM-DD-N → https://lovdata.no/eli/lov/ÅÅÅÅ/MM/DD/N/nor).

Koblingen per funn:
  paragraf         dokumentet og paragrafen finnes i korpuset (paragraf_eli er eid-en til noden)
  dokument         dokumentet finnes, men ikke paragrafen
  ikke_i_korpus    dokumentet finnes ikke som primærkilde med tekst (kan finnes som referanse, se importrolle)
  utenfor_korpus   funnet gjelder et rundskriv eller en annen kilde som ikke er i korpuset (sted med url)
sitat_i_korpus er true når sitatet står ordrett (mellomrom og anførselstegn normalisert) i paragrafens tekst i korpuset, false når det ikke
gjør det, og null når paragrafen ikke er funnet. Korpusteksten er konsolidert per 2026-09-03 for de fleste dokumentene, lista per 2027-01-01.
"""
import argparse
import hashlib
import json
import os
import re
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KILDE = MAPPE / "kilde" / "rule_faults.jsonl"
SHA256 = "0be8b178b5518618eca472e9069b2d1981fdbcf700b81a67574b2e938ab689df"
ID = re.compile(r"^(law|forskrift):(\d{4})-(\d{2})-(\d{2})-(\d+)$")


def q(db, sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def eli(dokument_id):
    m = ID.match(dokument_id or "")
    if not m:
        return None
    art, aar, mnd, dag, nr = m.groups()
    art = "lov" if art == "law" else "forskrift"
    return f"https://lovdata.no/eli/{art}/{aar}/{mnd}/{dag}/" + ("" if nr == "0" else f"{nr}/") + "nor"


def norm_nummer(s):
    return re.sub(r"\s+", "", s or "").lower()


def norm_tekst(s):
    s = (s or "").replace("«", '"').replace("»", '"').replace("“", '"').replace("”", '"').replace("’", "'").replace("–", "-").replace("\u00a0", " ")
    return re.sub(r"\s+", " ", s).strip().lower()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default="regelide")
    a = ap.parse_args()
    raa = KILDE.read_bytes()
    if hashlib.sha256(raa).hexdigest() != SHA256:
        raise SystemExit("kilde/rule_faults.jsonl har en annen sha256 enn README.md oppgir")
    funn = [json.loads(l) for l in raa.decode("utf-8").splitlines() if l.strip()]

    # Alle dokumentene lista nevner, både stedet og det funnet holdes mot.
    elier = set()
    for f in funn:
        for s in [f["where"]] + f.get("against", []):
            e = eli(s.get("document_id"))
            if e:
                elier.add(e)
    dok = {}
    rader = q(a.db, "select eli, ref_id, tittel, kortnavn, importrolle, entitetsstatus from rettskilder where eli in ("
              + ",".join(lit(e) for e in sorted(elier)) + ")")
    rang = {("primaer", "gjeldende"): 0, ("primaer", "erstattet"): 1, ("referanse", "gjeldende"): 2}
    for r in rader:
        k = rang.get((r["importrolle"], r["entitetsstatus"]), 9)
        if r["eli"] not in dok or k < dok[r["eli"]]["_rang"]:
            dok[r["eli"]] = dict(r, _rang=k)

    # Paragrafene: eid og teksten under (ledd, punkt), bare i gjeldende primærkilder.
    par = set()
    for f in funn:
        for s in [f["where"]] + f.get("against", []):
            e = eli(s.get("document_id"))
            if e and e in dok and dok[e]["_rang"] == 0 and (s.get("place") or "").startswith("§"):
                par.add((e, norm_nummer(s["place"])))
    noder = {}
    liste = list(sorted(par))
    for i in range(0, len(liste), 300):
        verdier = ",".join(f"({lit(e)},{lit(n)})" for e, n in liste[i:i + 300])
        sql = f"""
        with recursive v(eli, nr) as (values {verdier}),
        p as (select v.eli, v.nr, n."Id" id, n.eid, n.nummer
              from v join rettskilder r on r.eli = v.eli and r.importrolle = 'primaer' and r.entitetsstatus = 'gjeldende'
              join rettskilde_noder n on n.rettskilde_id = r."Id" and n.node_type = 'paragraf' and n.entitetsstatus = 'gjeldende'
                   and not coalesce(n.er_merknad, false) and lower(regexp_replace(n.nummer, '\\s', '', 'g')) = v.nr),
        d(rot, id, tekst, sti) as (
          select p.id, p.id, null::text, array[]::int[] from p
          union all
          select d.rot, c."Id", c.tekst, d.sti || coalesce(c.sorteringsrekkefolge, 0)
          from d join rettskilde_noder c on c.parent_node_id = d.id and c.entitetsstatus = 'gjeldende' and not coalesce(c.er_merknad, false))
        select p.eli, p.nr, p.eid, p.nummer,
               (select string_agg(d.tekst, E'\\n' order by d.sti) from d where d.rot = p.id and d.tekst is not null and d.tekst <> '') tekst
        from p"""
        for r in q(a.db, sql):
            noder.setdefault((r["eli"], r["nr"]), []).append(r)

    def slaa_opp(sted, sitat):
        e = eli(sted.get("document_id"))
        if not e:
            return {"kobling": "utenfor_korpus", "url": sted.get("url")}
        d = dok.get(e)
        ut = {"eli": e, "sted": sted.get("place")}
        if not d:
            return dict(ut, kobling="ikke_i_korpus", importrolle=None)
        ut.update(ref_id=d["ref_id"], tittel=d["tittel"], kortnavn=d["kortnavn"], importrolle=d["importrolle"], entitetsstatus=d["entitetsstatus"])
        if d["_rang"] != 0:
            return dict(ut, kobling="ikke_i_korpus")
        treff = noder.get((e, norm_nummer(sted.get("place"))), [])
        if not treff:
            return dict(ut, kobling="dokument", sitat_i_korpus=None)
        if sitat:
            med = [t for t in treff if norm_tekst(sitat) in norm_tekst(t["tekst"])]
            t = (med or treff)[0]
            return dict(ut, kobling="paragraf", paragraf_eli=t["eid"], paragrafer_med_nummeret=len(treff), sitat_i_korpus=bool(med))
        return dict(ut, kobling="paragraf", paragraf_eli=treff[0]["eid"], paragrafer_med_nummeret=len(treff), sitat_i_korpus=None)

    koblinger, tekst = [], {}
    for f in funn:
        k = {"id": f["id"], "type": f["type"], "status": "åpen" if not f.get("closed") else "lukket:" + f["closed"].get("how", "?"),
             "sted": slaa_opp(f["where"], f.get("quote")),
             "mot": [slaa_opp(m, m.get("quote")) for m in f.get("against", [])]}
        koblinger.append(k)
        for s in [f["where"]] + f.get("against", []):
            e = eli(s.get("document_id"))
            for t in noder.get((e, norm_nummer(s.get("place"))), []) if e else []:
                tekst.setdefault(t["eid"], t["tekst"])
    hode = json.dumps({"kilde": "kilde/rule_faults.jsonl", "sha256": SHA256, "db": a.db,
                       "merknad": "Kobling til korpuset (bare SELECT). Korpusteksten er stort sett konsolidert per 2026-09-03; lista er per "
                                  "2027-01-01."}, ensure_ascii=False)
    (MAPPE / "koblinger.json").write_text(hode[:-1] + ', "funn": [\n' + ",\n".join(json.dumps(k, ensure_ascii=False) for k in koblinger)
                                          + "\n]}\n", encoding="utf-8")
    # Paragrafteksten fra korpuset brukes av lag_utvalg.py til juristpakkene; fila sjekkes ikke inn (.gitignore), pakkene gjør det.
    (MAPPE / "korpustekst.json").write_text(json.dumps(dict(sorted(tekst.items())), ensure_ascii=False, indent=1) + "\n", encoding="utf-8")

    from collections import Counter
    print(len(funn), "funn")
    print(Counter(k["status"] for k in koblinger))
    print(Counter(k["sted"]["kobling"] for k in koblinger))
    print("sitat i korpus:", Counter(k["sted"].get("sitat_i_korpus") for k in koblinger if k["sted"]["kobling"] == "paragraf"))


if __name__ == "__main__":
    main()

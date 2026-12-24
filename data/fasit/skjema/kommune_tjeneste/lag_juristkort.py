"""Lager kortene til juristrunden for kommunenes skjema (kilde 5, docs/40 §8), én per klynge.

  python data/fasit/skjema/kommune_tjeneste/lag_juristkort.py

Leser forarbeidet (data/fasit/skjema/forarbeid/kommune_tjeneste/klynger.json og eiere.json) og skriver
juristrunde/kort.json: de 300 største klyngene med navnevariantene, forslagene fra de to linsene (mønsteret og KI) med lovteksten fra
korpuset, og de eksterne lenkene i klyngen. I tillegg ett kort per ekstern lenke i en klynge utenfor de 300, og ett per skjema som ligger
på en nabokommunes domene. Kortene har ikke grunnlagsteksten fra forarbeidet (runde 1 er uten modellererens begrunnelser, CLAUDE.md §23).
Lovteksten hentes fra den delte basen med bare SELECT i en read only-transaksjon. Bare standardbiblioteket.
"""
import collections
import json
import os
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FORARBEID = MAPPE.parent / "forarbeid" / "kommune_tjeneste"
UT = MAPPE / "juristrunde"
TOPP = 300
MAKS_VARIANTER = 25
MAKS_TEKST = 2400


def q(sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", "regelide", "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    linjer = [l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")]
    return json.loads("\n".join(linjer))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def lovtekst(eider):
    """Overskriften og teksten til hver eId: leddet selv, eller leddene (med punktene) under en paragraf."""
    if not eider:
        return {}
    rader = q(f"""select n.eid, n.overskrift, coalesce(nullif(n.tekst, ''), (
                    select string_agg(coalesce(b.tekst, '') || coalesce((select ' ' || string_agg(c.tekst, ' ' order by c.sorteringsrekkefolge)
                                       from rettskilde_noder c where c.parent_node_id = b."Id"), ''), E'\\n' order by b.sorteringsrekkefolge)
                    from rettskilde_noder b where b.parent_node_id = n."Id" and b.node_type in ('ledd', 'punkt'))) tekst
                  from rettskilde_noder n where n.entitetsstatus = 'gjeldende' and n.eid in ({",".join(lit(e) for e in sorted(eider))})""")
    ut = {}
    for r in rader:
        t = (r["tekst"] or "").strip()
        ut[r["eid"]] = {"overskrift": r["overskrift"], "tekst": t[:MAKS_TEKST] + (" …" if len(t) > MAKS_TEKST else "")}
    return ut


def tittel(elier):
    rader = q(f"""select distinct on (eli) eli, tittel, kortnavn, importrolle from rettskilder
                  where entitetsstatus = 'gjeldende' and eli in ({",".join(lit(e) for e in sorted(elier))})""") if elier else []
    return {r["eli"]: r for r in rader}


def main():
    klynger = json.loads((FORARBEID / "klynger.json").read_text(encoding="utf-8"))["klynger"]
    eiere = json.loads((FORARBEID / "eiere.json").read_text(encoding="utf-8"))
    mangler = json.loads((FORARBEID / "mangler-aktor.json").read_text(encoding="utf-8"))
    aktorer = eiere["aktorer"]
    perKlynge = collections.defaultdict(list)
    for s in eiere["skjema"]:
        perKlynge[s["klynge_id"]].append(s)
    rang = {k["klynge_id"]: k["rang"] for k in klynger}

    eider, elier = set(), set()
    for k in klynger[:TOPP]:
        for h in k["hjemmel"]:
            if h.get("i_korpus"):
                eider.add(h["node_eid"])
            elier.add(h["eli"])
        for h in (k.get("ki") or {}).get("hjemler") or []:
            if h.get("i_korpus"):
                eider.add(h["eli"] + "/" + h["eid"])
            elier.add(h["eli"])
    tekst = lovtekst(eider)
    titler = tittel(elier)

    def hjemmelkort(eli, eid, rolle):
        full = eid if eid.startswith("https://") else eli + "/" + eid
        t = titler.get(eli) or {}
        return {"rettskilde": t.get("tittel"), "kortnavn": t.get("kortnavn"), "eli": eli, "eid": full, "rolle": rolle,
                "i_korpus": full in tekst, "overskrift": (tekst.get(full) or {}).get("overskrift"), "tekst": (tekst.get(full) or {}).get("tekst")}

    kort = []
    for k in klynger[:TOPP]:
        skjema = perKlynge[k["klynge_id"]]
        eksterne = collections.defaultdict(list)
        for s in skjema:
            if s.get("ekstern_lenke_til"):
                eksterne[s["ekstern_lenke_til"]].append(s)
        monster = [hjemmelkort(h["eli"], h["eid"], h["rolle"]) for h in k["hjemmel"] if h.get("fra") != "ki"]
        ki = k.get("ki") or {}
        kort.append({
            "id": k["klynge_id"],
            "type": "klynge",
            "rang": k["rang"],
            "navn": k["navn"],
            "antall_kommuner": k["antall_aktorer"],
            "antall_skjema": k["antall_skjema"],
            "antall_varianter": k["antall_varianter"],
            "varianter": k["varianter"][:MAKS_VARIANTER],
            "forslag": {
                "ansvarlig": "kommunen (den kommunen som har skjemaet på sin skjemaside)",
                "monsterlinsen": {"myndighetsutovelse": k["myndighetsutovelse"] if k["hjemmel_kilde"] != "ki" else None,
                                  "hjemler": monster} if k["regel"].startswith("monster:") else None,
                "ki_linsen": {"myndighetsutovelse": ki.get("myndighetsutovelse"), "myndighet": ki.get("myndighet"),
                              "hjemler": [hjemmelkort(h["eli"], h["eid"], h.get("rolle", "hjemmel")) for h in ki.get("hjemler") or []]} if ki else None,
            },
            "eksterne_lenker": [{"til": til, "antall": len(xs), "eksempler": [{"navn": x["navn"], "url": x["url"]} for x in xs[:3]]}
                                for til, xs in sorted(eksterne.items(), key=lambda x: -len(x[1]))],
        })

    # Eksterne lenker i klynger utenfor de 300: ett kort per skjema, bare aktøren.
    for s in eiere["skjema"]:
        if s.get("ekstern_lenke_til") and rang[s["klynge_id"]] > TOPP:
            kort.append({"id": "e:" + s["handling_id"], "type": "ekstern_lenke", "navn": s["navn"], "url": s["url"], "til": s["ekstern_lenke_til"],
                         "kommune": aktorer[s["aktor_id"]]["navn"]})

    # Skjema på en nabokommunes domene: aktøren.
    for s in mangler["skjema"]:
        if s["arsak"] == "skjema på nabokommunens domene":
            kort.append({"id": "n:" + s["handling_id"], "type": "nabodomene", "navn": s["navn"], "url": s["url"],
                         "skjemasiden_til": s["oppgitt_navn"], "domenet_til": aktorer.get(s["forslag_aktor_id"], {}).get("navn")})

    UT.mkdir(parents=True, exist_ok=True)
    (UT / "kort.json").write_text(json.dumps({"kilde": "kommune_tjeneste", "kort": kort}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(kort), collections.Counter(k["type"] for k in kort), "lovtekster", len(tekst), "av", len(eider))


if __name__ == "__main__":
    main()

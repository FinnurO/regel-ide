"""Juristutvalget for KI-sveipet for aktører uten hjemmel (docs/37 §12). Bare lesing.

Trekker et tilfeldig utvalg av de nye kantene fra skrivingen i kopien, per lag (mønster og KI), med fast seed, og lager kortene i samme form
som ki-sveip-prioriterte/runde1/inndata.json. Kantene leses fra rapporten (medKanter=true), og feltene og leddet fra basen.

Bruk: python -X utf8 utvalg_jurist.py <rapport.json> <base> <ut.json> [n_monster] [n_ki] [seed]

[Ny, 2026-12-17] Seed som sjette argument, så samme skript lager utvalget for kommunene som er nevnt med navn (docs/37 §13,
seed ki-sveip-kommuner-2026-12-17). Uten er seeden den fra §12.
"""
import csv, hashlib, io, json, subprocess, sys

rapport, base, ut = sys.argv[1], sys.argv[2], sys.argv[3]
n_monster = int(sys.argv[4]) if len(sys.argv) > 4 else 35
n_ki = int(sys.argv[5]) if len(sys.argv) > 5 else 35
SEED = sys.argv[6] if len(sys.argv) > 6 else "ki-sveip-aktorer-2026-12-16"

d = json.load(open(rapport, encoding="utf-8"))
kanter = d["kanter"]


def nokkel(k):
    # Fast rekkefølge uten tilfeldighetsgenerator: md5 av seed og kant-id (samme metode som ki-aktorsveip-utvalget).
    return hashlib.md5((SEED + k["kantId"]).encode()).hexdigest()


utvalg = sorted([k for k in kanter if k["lag"] == "monster"], key=nokkel)[:n_monster] \
    + sorted([k for k in kanter if k["lag"] == "ki"], key=nokkel)[:n_ki]
ider = ",".join("'" + k["kantId"] + "'" for k in utvalg)
sql = f"""copy (select k."Id", k.kategori, k.typekode, k.objekt, k.polaritet, k.normform, k.undertype, k.modalitet, k.kunnskapsstatus,
 k.oppdagelses_kilde, k.hjemmel_eid, r.tittel, r.eli, n.tekst,
 coalesce(fv.navn, fb.term), case when fv."Id" is not null then 'virksomhet' when fb."Id" is not null then fb.begrepskategori end,
 coalesce(tv.navn, tb.term), case when tv."Id" is not null then 'virksomhet' when tb."Id" is not null then tb.begrepskategori end,
 k.avgrensning_tekst, k.delegeringsadgang, k.delegering_slutning
 from strukturkanter k join rettskilder r on r."Id"=k.hjemmel_rettskilde_id
 left join rettskilde_noder n on n.rettskilde_id=k.hjemmel_rettskilde_id and n.eid=k.hjemmel_eid and n.entitetsstatus='gjeldende'
 left join virksomheter fv on fv."Id"=k.fra_virksomhet_id left join begreper fb on fb."Id"=k.fra_begrep_id
 left join virksomheter tv on tv."Id"=k.til_virksomhet_id left join begreper tb on tb."Id"=k.til_begrep_id
 where k."Id" in ({ider})) to stdout with csv"""
res = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", base, "-c", sql],
                     capture_output=True, text=True, encoding="utf-8", check=True)
rader = {r[0]: r for r in csv.reader(io.StringIO(res.stdout))}

kort = []
for i, k in enumerate(utvalg, 1):
    r = rader[k["kantId"]]
    kort.append({
        "id": f"a{i}", "kant_id": k["kantId"], "lag": k["lag"], "aktor": ", ".join(k["aktorer"]),
        "rettskilde": r[11], "eli": r[12], "eid": r[10], "hele_leddet": r[13],
        "foreslatt": {
            "kategori": r[1], "type": r[2], "fra": r[14] or None, "fra_art": r[15] or None, "til": r[16] or None, "til_art": r[17] or None,
            "objekt": r[3] or None, "polaritet": r[4], "normform": r[5] or None, "undertype": r[6] or None, "modalitet": r[7] or None,
            "avgrensning": r[18] or None, "delegeringsadgang": r[19] or None, "delegering_slutning": r[20] or None,
            "kunnskapsstatus": r[8] or None, "oppdagelseskilde": r[9], "sitat": k["sitat"],
        },
    })

populasjon = {}
for k in kanter:
    populasjon.setdefault(k["lag"], {}).setdefault(k["kategori"], 0)
    populasjon[k["lag"]][k["kategori"]] += 1
json.dump({
    "beskrivelse": "Juristutvalget for KI-sveipet for aktører uten hjemmel (docs/37 §12). Tilfeldig utvalg per lag av de nye kantene fra "
                   "skrivingen i kopien, sortert på md5(seed + kant-id). Bare lesing.",
    "seed": SEED, "base": base, "n_monster": n_monster, "n_ki": n_ki, "populasjon": populasjon, "kort": kort,
}, open(ut, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(kort), "kort", populasjon)

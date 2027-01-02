"""Trekker utvalget for målingen av hendelsene og lager kortene til de to juristagentene (docs/44 §5).

  python -I data/fasit/tjenester/hendelser/lag_utvalg.py [--db regelide] [--runde 1]

Frøet står i FRO og ble skrevet inn i repoet før trekningen og før noen juristsvar fantes (data/fasit/PRESISJON.md). Per gruppe og
hendelsestype trekkes 60 hendelser, eller hele populasjonen når den er 60 eller færre. Kortene viser ikke modellererens begrunnelse. Lovteksten
til hjemlene hentes fra korpuset med bare SELECT. Skriver `runde<N>/utvalg.json` (fasiten for trekningen), `runde<N>/kort-NN.json` (til
juristene) og `runde<N>/nokkel.json` (hendelse per kort). Bare standardbiblioteket.
"""
import argparse
import json
import random
import sys
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
sys.path.insert(0, str(MAPPE))
from lag_hendelser import q, lit, eli  # noqa: E402

FRO = {"1": 20270102}
N = 60
PER_BATCH = 66


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default="regelide")
    ap.add_argument("--runde", default="1")
    a = ap.parse_args()
    ut = MAPPE / f"runde{a.runde}"
    ut.mkdir(exist_ok=True)

    fasit = json.loads((MAPPE.parent / "hendelser.json").read_text(encoding="utf-8"))
    kontroll = json.loads((MAPPE / "hjemmelkontroll.json").read_text(encoding="utf-8"))["noder"]
    kort_master = {}
    for f in sorted((MAPPE / "forarbeid").glob("kort-*.json")):
        for k in json.loads(f.read_text(encoding="utf-8"))["kort"]:
            kort_master[k["id"]] = k

    celler = defaultdict(list)
    for m in fasit["mastere"]:
        for h in m["hendelser"]:
            celler[f"{m['gruppe']}:{h['type']}"].append((m, h))
    rng = random.Random(FRO[a.runde])
    utvalg = {}
    valgt = []
    for celle in sorted(celler):
        pop = sorted(celler[celle], key=lambda x: x[1]["id"])
        trekk = pop if len(pop) <= N else sorted(rng.sample(pop, N), key=lambda x: x[1]["id"])
        utvalg[celle] = {"populasjon": len(pop), "n": len(trekk), "hele_populasjonen": len(trekk) == len(pop),
                         "hendelser": [h["id"] for _, h in trekk]}
        valgt.extend(trekk)

    # Lovteksten til hjemlene i utvalget.
    noder = sorted({kontroll[f"{x['kilde']}|{x['eid']}"] for _, h in valgt for x in h["hjemler"]})
    tekst = {}
    for i in range(0, len(noder), 200):
        del_ = noder[i:i + 200]
        sql = ("select n.eid, n.overskrift, concat_ws(' ', n.tekst, (select string_agg(concat_ws(' ', c.tekst, (select string_agg(g.tekst, ' ' "
               "order by g.sorteringsrekkefolge) from rettskilde_noder g where g.parent_node_id = c.\"Id\" and g.entitetsstatus='gjeldende')), ' ' "
               "order by c.sorteringsrekkefolge) from rettskilde_noder c where c.parent_node_id = n.\"Id\" and c.entitetsstatus='gjeldende')) tekst "
               f"from rettskilde_noder n where n.entitetsstatus='gjeldende' and n.eid in ({','.join(lit(e) for e in del_)})")
        for r in q(a.db, sql):
            tekst[r["eid"]] = ((r["overskrift"] + ": ") if r["overskrift"] else "") + (r["tekst"] or "")[:1500]

    # Kortene i en fast, blandet rekkefølge, så en batch ikke er én celle.
    rekkefolge = sorted(valgt, key=lambda x: x[1]["id"])
    random.Random(FRO[a.runde] + 1).shuffle(rekkefolge)
    kort, nokkel = [], []
    for i, (m, h) in enumerate(rekkefolge, 1):
        km = kort_master[m["id"]]
        kid = f"k{i:03d}"
        kort.append({
            "kort": kid,
            "tjeneste": {"tittel": m["tittel"], "gruppe": m["gruppe"], "art": m["art"], "pliktart": km.get("pliktart"),
                         "formal": km.get("formal"), "resultat": km.get("resultat"), "malgruppe": km.get("malgruppe"),
                         "hjemmel_tekst": km.get("hjemmel_tekst"),
                         "skjema_koblet": km["skjema_koblet"] if h["grunnlag"] == "praksis" else {"antall": km["skjema_koblet"]["antall"]}},
            "hendelse": {"tittel": h["tittel"], "type": h["type"], "utfort_av": h["utfort_av"], "beskrivelse": h["beskrivelse"],
                         "grunnlag": h["grunnlag"], "hjemmel_tekst": h["hjemmel_tekst"],
                         "hjemler": [{"kilde": x["kilde"], "eid": x["eid"], "tekst": tekst.get(kontroll[f"{x['kilde']}|{x['eid']}"], "")}
                                     for x in h["hjemler"]]},
        })
        nokkel.append({"kort": kid, "hendelse": h["id"], "celle": f"{m['gruppe']}:{h['type']}"})

    (ut / "utvalg.json").write_text(json.dumps({"fro": FRO[a.runde], "n_per_celle": N, "regel": "60 per gruppe og type, eller hele populasjonen",
                                                 "celler": utvalg}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (ut / "nokkel.json").write_text(json.dumps({"nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    for f in ut.glob("kort-*.json"):
        f.unlink()
    for b in range(0, len(kort), PER_BATCH):
        nr = b // PER_BATCH + 1
        (ut / f"kort-{nr:02d}.json").write_text(json.dumps({"batch": nr, "kort": kort[b:b + PER_BATCH]}, ensure_ascii=False, indent=1) + "\n",
                                                 encoding="utf-8")
    print(len(kort), "kort i", (len(kort) + PER_BATCH - 1) // PER_BATCH, "batcher")
    for c, u in utvalg.items():
        print(f"  {c}: {u['n']}/{u['populasjon']}")


if __name__ == "__main__":
    main()

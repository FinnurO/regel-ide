"""Trekker utvalget per feiltype og lager pakkene til juristagentene.

  python -I data/fasit/eksterne/forvaltningstvilling/presisjon/lag_utvalg.py

Frøene står i fro.json og ble sjekket inn før trekningen. Populasjonen er de åpne funnene (closed = null) per type. Trekk:
random.Random(frø).sample(sorterte id-er, min(maks, antall)). Skriver utvalg.json (id-ene per type) og pakke-<n>.json (funnene delt i pakker
på høyst 32, sortert på type og id), med sitatet, påstanden, rettingen og paragrafteksten fra korpuset (korpustekst.json fra importer.py).
Pakkene har ikke upstream-feltene weight, basis, generated_by, checked_by eller review_status, så juristene ikke forankres i dem.
"""
import json
import random
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
ROT = MAPPE.parent
PAKKE = 32
MAKS_TEGN = 6000


def klipp(tekst, sitat):
    """Hele paragrafen når den er kort; ellers et vindu rundt sitatet, merket med [...]"""
    if not tekst or len(tekst) <= MAKS_TEGN:
        return tekst
    i = tekst.lower().find((sitat or "")[:40].lower()) if sitat else -1
    start = max(0, (i if i >= 0 else 0) - MAKS_TEGN // 2)
    return ("[...] " if start else "") + tekst[start:start + MAKS_TEGN] + " [...]"


def main():
    fro = json.loads((MAPPE / "fro.json").read_text(encoding="utf-8"))
    funn = {f["id"]: f for f in (json.loads(l) for l in (ROT / "kilde" / "rule_faults.jsonl").read_text(encoding="utf-8").splitlines() if l.strip())}
    kob = {k["id"]: k for k in json.loads((ROT / "koblinger.json").read_text(encoding="utf-8"))["funn"]}
    tekst = json.loads((ROT / "korpustekst.json").read_text(encoding="utf-8"))

    utvalg = {"merknad": fro["merknad"], "typer": {}}
    valgt = []
    for typ, s in fro["fro"].items():
        pop = sorted(i for i, f in funn.items() if f["type"] == typ and not f.get("closed"))
        trekk = random.Random(s).sample(pop, min(fro["maks_per_type"], len(pop)))
        utvalg["typer"][typ] = {"fro": s, "populasjon": len(pop), "n": len(trekk), "id": sorted(trekk)}
        valgt += [(typ, i) for i in sorted(trekk)]
    (MAPPE / "utvalg.json").write_text(json.dumps(utvalg, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")

    def sted(s, k):
        ut = {"sted": s.get("place"), "sitat": s.get("quote")}
        if k.get("kobling") == "utenfor_korpus":
            ut.update(kilde=s.get("title"), utgiver=s.get("publisher"), ansvarlig=s.get("responsible"), url=s.get("url"),
                      lest=s.get("read_on"), korpus="ikke i korpuset (åpen kilde, les på url)")
            return ut
        ut.update(dokument=k.get("kortnavn") or k.get("tittel"), tittel=k.get("tittel"), eli=k.get("eli"), korpus=k.get("kobling"))
        if k.get("kobling") == "paragraf":
            ut.update(paragraf_eli=k.get("paragraf_eli"), sitat_ordrett_i_korpus=k.get("sitat_i_korpus"),
                      korpustekst=klipp(tekst.get(k["paragraf_eli"]), s.get("quote")))
        return ut

    pakker, gjeldende = [], []
    for typ, i in valgt:
        f, k = funn[i], kob[i]
        post = {"id": i, "type": typ, "funnsted": sted(f["where"], k["sted"]), "hva_er_feil": f.get("wrong_nb"),
                "hvorfor_det_betyr_noe": f.get("why_nb"), "holdes_mot": [sted(m, km) for m, km in zip(f.get("against", []), k["mot"])],
                "merknad_om_motkilden": f.get("against_note_nb"), "retting": f.get("fix"), "retting_forklart": f.get("fix_nb"),
                "vedtatt_ikke_i_kraft": f.get("coming_nb")}
        if gjeldende and (len(gjeldende) >= PAKKE or (gjeldende[-1]["type"] != typ and {gjeldende[-1]["type"], typ} & {"henvisning", "navn", "ordlyd"})):
            pakker.append(gjeldende)
            gjeldende = []
        gjeldende.append(post)
    pakker.append(gjeldende)
    for n, p in enumerate(pakker, 1):
        (MAPPE / f"pakke-{n}.json").write_text(json.dumps({"pakke": n, "funn": p}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print(n, len(p), sorted({x["type"] for x in p}))
    for typ, u in utvalg["typer"].items():
        print(typ, u["n"], "av", u["populasjon"])


if __name__ == "__main__":
    main()

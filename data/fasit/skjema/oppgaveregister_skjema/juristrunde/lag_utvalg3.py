"""Utvalg 3 for Oppgaveregisteret: uavhengig måling av den sikre hjemmeldelmengden (docs/40 §8.1, CLAUDE.md §23).

  python -I data/fasit/skjema/oppgaveregister_skjema/juristrunde/lag_utvalg3.py

Delmengden («ki_forskrift_i_register», regel-id registerki-…) ble valgt etter at utvalg 2 var vurdert. Dette utvalget måler den uavhengig:
45 skjema med fast frø blant de 60 som publiseres med en registerki-regel, og som ikke er med i utvalg 1 eller 2. Juristen som vurderer, har
ikke sett de tidligere rundene. Skriver utvalg3.json og nokkel3.json. Resten av dokumentasjonen gjelder lag_utvalg2.py, som skriptet bygger på.

Fra lag_utvalg2.py:

Runde 1 viste at registerets hjemler som helhet bare holder i 0,52 av tilfellene, men at KI-ens kontroll mot lovteksten traff grunnlaget i
27 av 30 når kontrollen sa «ja» og de valgte bestemmelsene var blant registerets egne henvisninger (signalet «ki_i_register»). Det er for få
til å nå nedre Wilson-grense 0,8. Dette utvalget måler signalet for seg: 70 skjema med fast frø blant dem som har signalet og ikke er
vurdert før. Forslaget på kortet er KI-ens valgte bestemmelser (ki-steg.json), aktøren som i registerregelen. Skriver utvalg2.json og
nokkel2.json. Lovteksten hentes med bare SELECT.
"""
import importlib.util
import json
import random
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
KMAPPE = MAPPE.parent
SKJEMA = KMAPPE.parent
KILDE = "oppgaveregister_skjema"
FRO = "20261224:oppgaveregister_skjema:uavhengig_forskrift"
N = 45

spec = importlib.util.spec_from_file_location("lag_utvalg_felles", SKJEMA / "juristrunde" / "lag_utvalg.py")
felles = importlib.util.module_from_spec(spec)
spec.loader.exec_module(felles)


def ki_i_register(ki, noder):
    """Kontrollen sa «ja», og hver valgte bestemmelse er en av registerets noder eller et ledd under en av dem."""
    return bool(ki and ki["kontroll"] == "ja" and ki["hjemler"]
                and all(any(h["eid"] == x or h["eid"].startswith(x + "/") for x in noder) for h in ki["hjemler"]))


def main():
    ki = json.loads((KMAPPE / "ki-steg.json").read_text(encoding="utf-8"))["ki"]
    eiere = {s["ekstern_id"]: s for s in json.loads((SKJEMA / "forarbeid" / KILDE / "eiere.json").read_text(encoding="utf-8"))["skjema"]}
    noder, refs = defaultdict(set), defaultdict(list)
    for x in json.loads((SKJEMA / "forarbeid" / KILDE / "lovreferanser.json").read_text(encoding="utf-8"))["referanser"]:
        if x.get("node_eid") and x["i_korpus"]:
            noder[x["ekstern_id"]].add(x["node_eid"])
        if x["tekst"] not in refs[x["ekstern_id"]]:
            refs[x["ekstern_id"]].append(x["tekst"])
    # Registerreglene (register- og registerki-, som før signalet ble valgt var én mengde), med ekstern_id etter bindestreken.
    regler = {r["id"].split("-", 1)[1]: r for r in json.loads((KMAPPE / "regler.json").read_text(encoding="utf-8"))["regler"]
              if r["id"].startswith(("register-", "registerki-"))}
    vurdert = {x["ekstern_id"] for f in ("nokkel.json", "nokkel2.json")
               for x in json.loads((MAPPE / f).read_text(encoding="utf-8"))["nokkel"]}
    rapport = {r["EksternId"]: r for r in json.loads((SKJEMA / "rapport" / f"{KILDE}.json").read_text(encoding="utf-8"))["Resultater"]}
    # Det som faktisk publiseres med en registerki-regel (rapporten), ikke bare reglene: to regler treffer ikke skjemaet sitt.
    kand = sorted(e for e, r in rapport.items() if e not in vurdert and (r["Regel"] or "").startswith("registerki-"))
    valgt = random.Random(FRO).sample(kand, min(N, len(kand)))
    tekst = felles.lovtekst({h["eid"] for e in valgt for h in ki[e]["hjemler"]})
    tittel = {r["Eli"]: r["Rettskilde"] for r in rapport.values() for r in r["Hjemler"]}
    kort, nokkel = [], []
    for i, e in enumerate(valgt, 1):
        r, s, regel = rapport[e], eiere[e], regler[e]
        kid = f"uf{i:03d}"
        kort.append({
            "id": kid, "skjema": r["Navn"], "beskrivelse": r["Beskrivelse"], "tema": r["Tema"], "url": r["Url"],
            "eier": f"{s['eier']['navn']} ({s['eier']['organisasjonsnummer']})",
            "registerets_lovhjemler": refs[e],
            "foreslatt": {
                "art": regel["art"],
                "ansvarlig": sorted({a["Navn"] for a in r["Aktorer"]})[0] if r["Aktorer"] else regel["ansvarlig"],
                "uten_lovhjemmel": False,
                "hjemler": [{"rettskilde": tittel.get(h["eli"], h["eli"]), "eli": h["eli"], "eid": h["eid"][len(h["eli"]) + 1:],
                             "eid_full": h["eid"], "tekst": tekst.get(h["eid"])} for h in ki[e]["hjemler"]],
            },
        })
        nokkel.append({"id": kid, "ekstern_kilde_id": r["EksternKildeId"], "ekstern_id": e, "stratum": "ki_forskrift_uavhengig",
                       "aktor": r["AktorSikkerhet"], "hjemmel": "sikker", "ansvarlig_regel": regel["ansvarlig"]})
    (MAPPE / "utvalg3.json").write_text(json.dumps({"kilde": KILDE, "kort": kort}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    (MAPPE / "nokkel3.json").write_text(json.dumps({"kilde": KILDE, "nokkel": nokkel}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(kand), "i delmengden utenfor utvalg 1 og 2,", len(kort), "trukket")


if __name__ == "__main__":
    main()

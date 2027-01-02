"""Mønsterregel for meldeskjemaene etter forurensningsforskriften hos statsforvalterne (docs/40 §15).

  REGELIDE_DB=regelide_test python -I data/fasit/skjema/forurensning-meldeplikt/lag_regler.py

[Ny, 2027-01-01] Forurensningsforskriften (FOR-2004-06-01-931) var bare en referanse i korpuset. 54 av de 136 skjemaene hos statsforvalterne med
sikker aktør og usikker hjemmel gjelder den (kh-02). Forskriften er nå importert fra Lovdatas åpne datasett. Mønsteret er laget før målingen,
ut fra juristrunden for statsforvalterne (docs/40 §5). Der svarte juristagenten med meldepliktparagrafen i kapitlet for fire meldeskjemaer:
§ 26-8, § 27-4, § 28-7 og § 33-16. Skjemaene som er vurdert i den juristrunden, er tatt ut av målingen (lag_utvalg.py).

Mønsteret «forurensningsforskriften-meldeplikt». Kildetype: skjemanavnet hos statsforvalteren og kapitteloverskriftene i forskriften.
- Kilden er statsforvalter_tjeneste. Aktøren er sikker, og hjemmelen er usikker.
- Navnet har «meld» (meldeskjema, melding).
- Navnet peker ut nøyaktig ett kapittel. Enten med nummer («kap. 24», «kapittel 30», «kapittel - 29»), eller, når det ikke står noe nummer,
  med ett bransjeord fra kapitteloverskriften (BRANSJE under). Står det et nummer, brukes ikke bransjeordene.
- Kapitlet har nøyaktig én paragraf med overskriften «Meldeplikt …» i korpuset. Den paragrafen er hjemmelen (hele paragrafen).

Skriver kandidater.json. Når maling.json finnes, skriver skriptet også regler.json med mønsteret, bare hvis det er over terskelen
(presisjon ≥ 0,9 og nedre Wilson ≥ 0,8), i formen SkjemakoblingKonfig.Les leser. Skjema i utvalget som ikke fikk «riktig» av begge
juristene, får ikke regelen. Bare SELECT (REGELIDE_DB, standard regelide). Bare standardbiblioteket.
"""
import json
import os
import re
import subprocess
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
SKJEMA = MAPPE.parent
KILDE = "statsforvalter_tjeneste"
MONSTER = "forurensningsforskriften-meldeplikt"
ELI = "https://lovdata.no/eli/forskrift/2004/06/01/931/nor"

# Bransjeord fra kapitteloverskriftene i forurensningsforskriften, bare for kapitlene 24–33 (én bransje per kapittel). Kapittel 31
# («forbrenningsanlegg … fra og med 50 MW») har ingen meldepliktparagraf; derfor er ordet for kapittel 27 «mellomstor», ikke «forbrenning».
# Skjemaer om forbrenning uten «mellomstor» og uten kapittelnummer peker derfor ikke ut et kapittel.
BRANSJE = {
    24: r"asfaltverk",
    25: r"oppdrettsnøt",
    26: r"fiskeforedling",
    27: r"mellomstor",
    28: r"kjemisk|elektrolytisk",
    29: r"mekanisk overflatebehandling|skipsverft",
    30: r"pukk|grus|singel",
    31: r"50 mw",
    32: r"titandioksid",
    33: r"betong",
}
KAPITTEL = re.compile(r"\bkap(?:ittel)?\.?\s*[-–—:]?\s*(\d{1,2})\b", re.I)
MELD = re.compile(r"meld", re.I)
BEGRUNNELSE = ("Mønsteret forurensningsforskriften-meldeplikt (docs/40 §15): meldeskjemaet hos statsforvalteren gjelder ett bransjekapittel i "
               "forurensningsforskriften, og meldeplikten står i kapitlets paragraf om meldeplikt. Kildetype: skjemanavnet og "
               "kapitteloverskriftene i forskriften (Lovdatas åpne datasett, NLOD 2.0, kilde: Lovdata).")


def sql(q):
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", os.environ.get("REGELIDE_DB", "regelide"),
                         "-At"], input=("begin read only;\n" + q + "\ncommit;").encode("utf-8"), capture_output=True, check=True).stdout.decode("utf-8")
    return [l for l in ut.splitlines() if l and l not in ("BEGIN", "COMMIT")]


def meldepliktparagrafer():
    """Kapittel → eId for paragrafen med overskriften «Meldeplikt …», når det er nøyaktig én i kapitlet."""
    rader = sql("select coalesce(json_agg(json_build_array(eid, overskrift)), '[]') from rettskilde_noder n join rettskilder r on r.\"Id\" = "
                f"n.rettskilde_id where r.eli = '{ELI}' and r.importrolle = 'primaer' and r.entitetsstatus = 'gjeldende' and "
                "n.node_type = 'paragraf' and n.entitetsstatus = 'gjeldende' and n.overskrift ilike 'meldeplikt%';")
    per = defaultdict(list)
    for eid, _ in json.loads(rader[0]):
        m = re.search(r"/§(\d+)-\d+[a-z]?$", eid)
        if m:
            per[int(m[1])].append(eid)
    return {k: v[0] for k, v in per.items() if len(v) == 1}


def kapittel(navn):
    nr = {int(m[1]) for m in KAPITTEL.finditer(navn)}
    if nr:
        return next(iter(nr)) if len(nr) == 1 else None
    treff = {k for k, ord_ in BRANSJE.items() if re.search(ord_, navn, re.I)}
    return next(iter(treff)) if len(treff) == 1 else None


def main():
    paragraf = meldepliktparagrafer()
    assert paragraf, f"Ingen meldepliktparagrafer i korpuset for {ELI} (REGELIDE_DB={os.environ.get('REGELIDE_DB', 'regelide')})"
    d = json.loads((SKJEMA / "rapport" / f"{KILDE}.json").read_text(encoding="utf-8"))
    pop = [r for r in sorted(d["Resultater"], key=lambda r: r["EksternKildeId"])
           if r["AktorSikkerhet"] == "sikker" and (r["HjemmelSikkerhet"] == "usikker" or (r["Regel"] or "").startswith(MONSTER))]
    kandidater = []
    for r in pop:
        navn = r["Navn"].strip()
        k = kapittel(navn) if MELD.search(navn) else None
        if k is None or k not in paragraf:
            continue
        kandidater.append({"monster": MONSTER, "kilde": KILDE, "ekstern_kilde_id": r["EksternKildeId"], "ekstern_id": r["EksternId"], "navn": navn,
                           "beskrivelse": r["Beskrivelse"], "url": r["Url"], "art": r["Art"],
                           "ansvarlig": "utgiver" if r["Lag1Kilde"] == "kilde:tilbys_av" else r["AnsvarligForslag"],
                           "aktor": sorted({a["Navn"] for a in r["Aktorer"]}), "handlinger": sorted({a["HandlingId"] for a in r["Aktorer"]}),
                           "kapittel": k, "hjemmel": paragraf[k]})
    per_kap = defaultdict(int)
    for k in kandidater:
        per_kap[k["kapittel"]] += 1
    (MAPPE / "kandidater.json").write_text(json.dumps({"populasjon": len(pop), "meldepliktparagrafer": dict(sorted(paragraf.items())),
                                                       "per_kapittel": dict(sorted(per_kap.items())), "kandidater": kandidater},
                                                      ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(pop), "i populasjonen,", len(kandidater), "kandidater", dict(sorted(per_kap.items())))
    maling = MAPPE / "maling.json"
    if not maling.exists():
        return
    malt = json.loads(maling.read_text(encoding="utf-8"))["monstre"]
    if not malt.get(MONSTER, {}).get("over_terskelen"):
        (MAPPE / "regler.json").write_text(json.dumps({"regler": []}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print("under terskelen: ingen regler")
        return
    nokkel = {x["id"]: x["ekstern_kilde_id"] for x in json.loads((MAPPE / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    ute = {nokkel[x["id"]] for x in malt[MONSTER]["ikke_riktige"]}
    grupper = defaultdict(list)
    for k in kandidater:
        if k["ekstern_kilde_id"] not in ute:
            grupper[(k["art"], k["ansvarlig"], k["hjemmel"])].append(k)
    regler = []
    for i, ((art, ans, h), ks) in enumerate(sorted(grupper.items()), 1):
        navn = r"^\s*(?:" + "|".join(sorted({re.escape(k["navn"]) for k in ks})) + r")\s*$"
        regler.append({"id": f"{MONSTER}-{i:03d}", "kilder": [KILDE], "navn": navn, "utelat": None, "art": art, "ansvarlig": ans,
                       "hjemler": [{"eli": ELI, "eid": h}], "begrunnelse": BEGRUNNELSE,
                       "handlinger": sorted({x for k in ks for x in k["handlinger"]})})
    (MAPPE / "regler.json").write_text(json.dumps({"regler": regler}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(regler), "regler,", sum(len(r["handlinger"]) for r in regler), "handlinger")


if __name__ == "__main__":
    main()

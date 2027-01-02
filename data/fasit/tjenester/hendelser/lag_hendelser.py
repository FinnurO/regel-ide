"""Lager fasitfila for hendelsene per mastertjeneste: data/fasit/tjenester/hendelser.json (docs/44).

  python -I data/fasit/tjenester/hendelser/lag_hendelser.py [--sjekk] [--db regelide]

Leser utkastene (`forarbeid/utkast-NN.json`), rettingene (`rettelser.json`), målingen (`maling.json`, fra mal.py) og de tre fasitfilene for
masterne. `--sjekk` slår opp hver hjemmel i korpuset (bare SELECT) og skriver `hjemmelkontroll.json`; uten flagget brukes den fila, så
generatoren gir samme resultat uten database. En hjemmel som ikke finnes i korpuset, tas ut av hendelsen og står i `uloste` (ingen gjetting).

Statusen per hendelse: «sikker» når regelen for gruppen og typen er målt over terskelen (presisjon ≥ 0,9 og nedre Wilson-grense ≥ 0,8) og
hendelsen ikke er rettet etter målingen; ellers «usikker». Dommene fra juristene følger med for hendelsene i utvalget. Bare standardbiblioteket.
"""
import argparse
import json
import os
import re
import subprocess
from collections import Counter, defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TJENESTER = MAPPE.parent
UT = TJENESTER / "hendelser.json"
FILER = {"kommune": "kommune-mastere.json", "fylkeskommune": "fylkeskommune-mastere.json", "statsforvalter": "statsforvalter-mastere.json"}
TYPER = ["soke", "endre", "si_opp", "melde", "registrere", "rapportere", "ettersende_dokumentasjon", "klage", "gi_samtykke", "trekke_samtykke",
         "be_om_innsyn", "bestille", "kontrolleres", "avslutte", "annet"]
UTFORT_AV = ["soker", "forvaltning", "tredjepart"]
URI_TJENESTE = "https://finnuro.github.io/regel-ide/id/tjeneste/"
URI_HENDELSE = "https://finnuro.github.io/regel-ide/id/hendelse/"


def eli(kilde):
    art, rest = kilde.split("-", 1)
    return f"https://lovdata.no/eli/{art}/" + rest.replace("-", "/") + "/nor"


def nokkel_for(fasit_id):
    """Samme nøkkelregel som tjeneste-URI-ene (docs/43 §2): «:» blir «-»."""
    return fasit_id.replace(":", "-")


def q(db, sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def les(p, standard=None):
    return json.loads(p.read_text(encoding="utf-8")) if p.exists() else standard


def sjekk_hjemler(db, par):
    """(kilde, eid) → nodens eId i korpuset eller None. Full form (ELI + eId) først, så relativ eId i samme rettskilde (docs/42 §9)."""
    ut = {}
    par = sorted(par)
    for i in range(0, len(par), 200):
        del_ = par[i:i + 200]
        verdier = ",".join(f"({lit(k)},{lit(e)},{lit(eli(k))})" for k, e in del_)
        sql = (f"select v.k kilde, v.e eid, (select n.eid from rettskilder r join rettskilde_noder n on n.rettskilde_id = r.\"Id\" "
               f"and n.entitetsstatus = 'gjeldende' where r.eli = v.l and r.entitetsstatus = 'gjeldende' and (n.eid = v.l || '/' || v.e or n.eid = v.e) "
               f"order by (n.eid = v.l || '/' || v.e) desc limit 1) node from (values {verdier}) v(k, e, l)")
        for r in q(db, sql):
            ut[f"{r['kilde']}|{r['eid']}"] = r["node"]
    return ut


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--sjekk", action="store_true", help="slå opp hjemlene i korpuset på nytt (bare SELECT)")
    ap.add_argument("--db", default="regelide")
    a = ap.parse_args()

    # Masterne og klagene til statsforvalteren.
    master = {}
    sf_klager = defaultdict(list)
    for gruppe, fil in FILER.items():
        d = les(TJENESTER / fil)
        for art, liste in (("master", d["mastere"]), ("tilleggstype", d["tilleggstyper"])):
            for m in liste:
                kilde = f"fasit:tjenester/{m['gjenbruk']}" if m.get("gjenbruk") else f"fasit:tjenester/{fil}:{m['id']}"
                master[m["id"]] = {"gruppe": gruppe, "fasitfil": fil, "art": art, "tittel": m["tittel"], "kilde": kilde}
        for k in d.get("klager", []):
            for del_ in k["deler"]:
                for f in del_["forsteinstans"]:
                    sf_klager[f["id"]].append(k["id"])

    utkast = []
    for f in sorted((MAPPE / "forarbeid").glob("utkast-*.json")):
        utkast.extend(les(f)["mastere"])
    rettelser = les(MAPPE / "rettelser.json", {"rettelser": []})["rettelser"]
    maling = les(MAPPE / "maling.json")

    # Rettingene etter målingen: fjern, endre felt eller legg til en hendelse. Hver retting har grunn og kilde.
    rettet = set()
    per_master = {m["id"]: m for m in utkast}
    for r in rettelser:
        m = per_master[r["master"]]
        hid = f"{r['master']}/{r['nokkel']}"
        if r["handling"] == "fjern":
            m["hendelser"] = [h for h in m["hendelser"] if h["nokkel"] != r["nokkel"]]
            m.setdefault("fjernet", []).append({"nokkel": r["nokkel"], "grunn": r["grunn"]})
        elif r["handling"] == "endre":
            h = next(h for h in m["hendelser"] if h["nokkel"] == r["nokkel"])
            for felt, verdi in r["felt"].items():
                h[felt] = verdi
            rettet.add(hid)
        elif r["handling"] == "legg_til":
            assert all(h["nokkel"] != r["nokkel"] for h in m["hendelser"]), hid
            m["hendelser"].append(dict(r["hendelse"], nokkel=r["nokkel"]))
            rettet.add(hid)
        else:
            raise ValueError(r["handling"])

    par = {(x["kilde"], x["eid"]) for m in utkast for h in m["hendelser"] for x in h["hjemler"]}
    kontrollfil = MAPPE / "hjemmelkontroll.json"
    if a.sjekk:
        kontroll = sjekk_hjemler(a.db, par)
        kontrollfil.write_text(json.dumps({"beskrivelse": "Hjemlene i hendelsene slått opp i korpuset (bare SELECT). null = finnes ikke.",
                                           "db": a.db, "noder": dict(sorted(kontroll.items()))}, ensure_ascii=False, indent=1) + "\n",
                               encoding="utf-8")
    kontroll = les(kontrollfil, {"noder": {}})["noder"]
    mangler = sorted(f"{k}|{e}" for k, e in par if f"{k}|{e}" not in kontroll)
    assert not mangler, f"hjemler som ikke er kontrollert (kjør med --sjekk): {mangler[:5]}"

    regler = (maling or {}).get("regler", {})
    dommer = (maling or {}).get("dommer", {})
    teller = Counter()
    ut_mastere, uklarheter = [], []
    for m in utkast:
        info = master[m["id"]]
        assert info["gruppe"] == m["gruppe"], m["id"]
        hendelser = []
        nokler = set()
        for h in m["hendelser"]:
            assert h["type"] in TYPER, (m["id"], h["type"])
            assert h["utfort_av"] in UTFORT_AV, (m["id"], h["utfort_av"])
            assert re.fullmatch(r"[a-z0-9]+(-[a-z0-9]+)*", h["nokkel"]) and h["nokkel"] not in nokler, (m["id"], h["nokkel"])
            nokler.add(h["nokkel"])
            hid = f"{m['id']}/{h['nokkel']}"
            hjemler, uloste = [], []
            for x in h["hjemler"]:
                node = kontroll[f"{x['kilde']}|{x['eid']}"]
                (hjemler if node else uloste).append({"kilde": x["kilde"], "eid": x["eid"]} if node else f"{x['kilde']} {x['eid']}")
            regel_id = f"{m['gruppe']}:{h['type']}"
            regel = regler.get(regel_id)
            over = bool(regel and regel["over_terskelen"])
            status = "sikker" if over and hid not in rettet else "usikker"
            teller[(m["gruppe"], h["type"], status)] += 1
            hendelser.append({
                "id": hid, "nokkel": h["nokkel"], "uri": URI_HENDELSE + nokkel_for(m["id"]) + "/" + h["nokkel"],
                "type": h["type"], "utfort_av": h["utfort_av"], "tittel": h["tittel"], "beskrivelse": h["beskrivelse"],
                "hjemler": hjemler, "hjemler_uloste": uloste, "hjemmel_tekst": h.get("hjemmel_tekst"), "grunnlag": h["grunnlag"],
                "begrunnelse": h.get("begrunnelse"),
                "klage_til_statsforvalteren": sorted(set(sf_klager.get(m["id"], []))) if h["type"] == "klage" else [],
                "status": status, "regel": regel_id, "rettet_etter_maling": hid in rettet,
                "maling": dommer.get(hid),
            })
            if uloste:
                uklarheter.append({"hendelse": hid, "sporsmal": "Hjemmel som ikke finnes i korpuset: " + ", ".join(uloste)})
        ut_mastere.append({
            "id": m["id"], "nokkel": nokkel_for(m["id"]), "uri": URI_TJENESTE + nokkel_for(m["id"]), "gruppe": m["gruppe"],
            "fasitfil": info["fasitfil"], "art": info["art"], "tittel": info["tittel"], "kilde": info["kilde"], "merknad": m.get("merknad"),
            "fjernet": m.get("fjernet", []), "hendelser": hendelser})
        if not hendelser:
            uklarheter.append({"hendelse": None, "master": m["id"], "sporsmal": "Ingen hendelse med hjemmel eller tydelig praksis: "
                                                                                 + (m.get("merknad") or "")})
    mangler_master = sorted(set(master) - {m["id"] for m in utkast})
    assert not mangler_master, f"mastere uten utkast: {mangler_master}"

    uklarheter.extend((maling or {}).get("uklarheter", []))
    tell = {}
    for (g, t, s), n in sorted(teller.items()):
        tell.setdefault(g, {}).setdefault(t, {"sikker": 0, "usikker": 0})[s] = n
    kilder = {k: eli(k) for k in sorted({x["kilde"] for m in ut_mastere for h in m["hendelser"] for x in h["hjemler"]})}
    fasit = {
        "beskrivelse": "Hendelsene i mastertjenestene for kommunene, fylkeskommunene og statsforvalterne: søke, melde, rapportere, endre, si "
                       "opp, klage, be om innsyn og lignende, med type, hvem som utfører dem, hjemmel og URI (docs/44). Maskinelt foreslått av "
                       "en KI-modellerer og målt av to uavhengige juristagenter per gruppe og type.",
        "generert_av": "data/fasit/tjenester/hendelser/lag_hendelser.py",
        "uri_monster": URI_HENDELSE + "<tjenestenøkkel>/<hendelsesnøkkel>",
        "typer": TYPER, "utfort_av": UTFORT_AV,
        "terskel": "presisjon ≥ 0,9 og nedre Wilson 95 % ≥ 0,8 per gruppe og type; riktig bare når begge juristene sier riktig",
        "maling": {"dato": (maling or {}).get("dato"), "regler": regler},
        "kilder": kilder,
        "teller": {"mastere": len(ut_mastere), "hendelser": sum(len(m["hendelser"]) for m in ut_mastere),
                   "sikre": sum(1 for m in ut_mastere for h in m["hendelser"] if h["status"] == "sikker"), "per_gruppe_og_type": tell},
        "mastere": ut_mastere,
        "uklarheter": uklarheter,
    }
    UT.write_text(json.dumps(fasit, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(f"{fasit['teller']['mastere']} mastere, {fasit['teller']['hendelser']} hendelser, {fasit['teller']['sikre']} sikre, "
          f"{len(uklarheter)} uklarheter")


if __name__ == "__main__":
    main()

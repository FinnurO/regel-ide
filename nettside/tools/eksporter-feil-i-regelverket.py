"""Eksporterer lista «Feil i lovverket» fra forvaltningstvilling.no, med målingen per feiltype, til nettsiden.

  python -I nettside/tools/eksporter-feil-i-regelverket.py

Leser bare filer i repoet (data/fasit/eksterne/forvaltningstvilling/): kilde/rule_faults.jsonl, koblinger.json og presisjon/maling.json.
Ingen database og ingen API. Skriver nettside/data/feil-i-regelverket/oversikt.json.

Status per funn (README.md i importmappa):
  sikker            åpent funn av en type som holder terskelen (presisjon ≥ 0,9 og Wilson 95 % nedre grense ≥ 0,8), og ikke et av funnene i
                    utvalget som juristagentene ikke begge kalte reell feil
  usikker           åpent funn av en type som ikke holder terskelen, eller et funn i utvalget som ikke fikk «reell feil» fra begge
  utelatt           lukket hos forvaltningstvilling.no (rettet eller ikke en feil), eller begge juristagentene sa «ikke feil»
For funnene i utvalget følger dommene til de to juristagentene med. Ingen personnavn (samme sperre som de andre eksportene).
"""
import collections
import json
import re
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
MAPPE = ROT / "data" / "fasit" / "eksterne" / "forvaltningstvilling"
UT = ROT / "nettside" / "data" / "feil-i-regelverket"
SPERRET = re.compile(r"johann|olafsson|finnur|danielsen|jan eivind|yazzamanz", re.IGNORECASE)

TYPER = {
    "henvisning": ("Henvisning", "Teksten viser til en lov, forskrift, paragraf eller EU-rettsakt som er opphevet, flyttet eller har fått nytt nummer."),
    "navn": ("Navn", "Teksten bruker et navn på et organ, et departement, en stilling eller en lov som ikke finnes lenger."),
    "ordlyd": ("Ordlyd", "Skrivefeil, doble ord, feil bøying eller nummerering. Meningen er som regel klar."),
    "tall": ("Tall", "Feil dato, lovnummer, beløp, frist eller aldersgrense, eller tall som ikke stemmer med hverandre."),
    "instruks": ("Instruks", "Et rundskriv, en veileder eller et skjema sier noe annet enn loven eller forskriften det bygger på."),
    "logikk": ("Logikk", "Regler som motsier hverandre, eller en regel som ikke kan ha den virkningen den beskriver."),
}
VEKT = {1: "Kan gi feil svar eller feil handling", 2: "Sender leseren feil eller skaper tvil", 3: "Rydding, meningen er klar"}


def les(p):
    return json.loads(p.read_text(encoding="utf-8"))


def main():
    funn = [json.loads(l) for l in (MAPPE / "kilde" / "rule_faults.jsonl").read_text(encoding="utf-8").splitlines() if l.strip()]
    kob = {k["id"]: k for k in les(MAPPE / "koblinger.json")["funn"]}
    maling = les(MAPPE / "presisjon" / "maling.json")
    svar = {}
    for p in sorted((MAPPE / "presisjon").glob("svar-*-?.json")):
        j = p.stem[-1]
        for v in les(p)["vurderinger"]:
            svar.setdefault(v["id"], {})[j] = v["dom"]
    holder = {t: r["holder_terskelen"] for t, r in maling["typer"].items()}

    ut_funn, telling = [], collections.Counter()
    for f in funn:
        k, t = kob[f["id"]], f["type"]
        dommer = svar.get(f["id"])
        if f.get("closed"):
            status, grunn = "utelatt", {"fixed": "rettet i kilden", "not_a_fault": "ikke en feil likevel"}.get(f["closed"].get("how"), "lukket") \
                + " (forvaltningstvilling.no)"
        elif dommer and dommer.get("a") == "ikke_feil" and dommer.get("b") == "ikke_feil":
            status, grunn = "utelatt", "begge juristagentene sa «ikke feil»"
        elif dommer and not (dommer.get("a") == "reell_feil" and dommer.get("b") == "reell_feil"):
            status, grunn = "usikker", "ikke «reell feil» fra begge juristagentene i utvalget"
        elif holder[t]:
            status, grunn = "sikker", "typen holder terskelen"
        else:
            status, grunn = "usikker", "typen holder ikke terskelen"
        telling[(t, "lukket" if f.get("closed") else status)] += 1
        if f.get("closed"):
            continue  # lukket hos dem: bare tellet
        w, s = f["where"], k["sted"]
        post = {"id": f["id"].replace("rule-fault-", ""), "type": t, "status": status, "grunn": grunn, "vekt": f.get("weight"),
                "dokument": s.get("kortnavn") or s.get("tittel") or w.get("title"), "sted": w.get("place"),
                "eli": s.get("paragraf_eli") or s.get("eli"), "url": w.get("url"), "i_korpus": s.get("kobling"),
                "sitat": f.get("quote"), "feil": f.get("wrong_nb"), "retting": f.get("fix_nb"), "kommende": f.get("coming_nb"),
                "ansvarlig": w.get("responsible")}
        if dommer:
            post["juristene"] = [dommer.get("a"), dommer.get("b")]
        tekst = json.dumps(post, ensure_ascii=False)
        if SPERRET.search(tekst):
            raise SystemExit(f"personnavn eller sperret ord i {f['id']}")
        ut_funn.append(post)

    typer = []
    for t, (navn, beskr) in TYPER.items():
        r = maling["typer"][t]
        typer.append({"type": t, "navn": navn, "beskrivelse": beskr, "populasjon": r["populasjon"], "n": r["n"], "riktige": r["riktige"],
                      "presisjon": r["presisjon"], "wilson95": r["wilson95"], "per_jurist": r["per_jurist"], "holder": r["holder_terskelen"],
                      "hele_populasjonen": r["hele_populasjonen"],
                      "sikre": telling[(t, "sikker")], "usikre": telling[(t, "usikker")], "utelatt": telling[(t, "utelatt")],
                      "lukket": telling[(t, "lukket")]})
    oversikt = {
        "kilde": {"navn": "forvaltningstvilling.no", "url": "https://forvaltningstvilling.no/", "liste": "Feil i lovverket",
                  "versjon": "commit b9796abb (2027-01-01)", "hentet": "2027-01-01", "lisens": "Apache-2.0",
                  "merknad": "Lista er laget med KI og er merket «ikke validert» av kilden. Sitater fra lover og forskrifter og Lovdatas fotnoter "
                             "er data under NLOD 2.0 tilgjengeliggjort av Stiftelsen Lovdata."},
        "maling": {"dato": maling["dato"], "terskel": maling["terskel"], "metode": maling["metode"],
                   "beskrivelse": maling["beskrivelse"]},
        "typer": typer, "vekt": VEKT,
        "tall": {"i_lista": len(funn), "apne": sum(1 for f in funn if not f.get("closed")),
                 "lukket": sum(1 for f in funn if f.get("closed")),
                 "sikre": sum(v for (t, s), v in telling.items() if s == "sikker"),
                 "usikre": sum(v for (t, s), v in telling.items() if s == "usikker"),
                 "utelatt_av_juristene": sum(1 for p in ut_funn if p["status"] == "utelatt"),
                 "i_korpus": sum(1 for p in ut_funn if p["i_korpus"] == "paragraf")},
        "funn": ut_funn}
    UT.mkdir(parents=True, exist_ok=True)
    (UT / "oversikt.json").write_text(json.dumps(oversikt, ensure_ascii=False, separators=(",", ":")) + "\n", encoding="utf-8")
    print(json.dumps(oversikt["tall"], ensure_ascii=False))
    for t in typer:
        print(t["type"], t["sikre"], t["usikre"], t["utelatt"], t["lukket"])


if __name__ == "__main__":
    main()

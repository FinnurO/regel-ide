"""Gjør juristens vurderinger til regler i regellaget (docs/40 §6.3).

  python data/fasit/skjema/juristrunde/lag_regler.py

For hvert vurdert kort i <kilde>/runde*.json: holder hjemmelen, blir forslaget en regel; har juristen gitt riktig hjemmel, slås den opp i
korpuset (Lovdata-id, «Lov/Forskrift <dato> nr. <n>» eller kortnavnet, så første paragraf og første ledd) og blir regelen. «Ingen hjemmel
nødvendig» blir en regel uten hjemler. Hjemler som ikke finnes i korpuset (for eksempel forurensningsforskriften, som bare er en referanse),
gir ingen regel; de står i uloste-regler.json. Regelen gjelder skjema med nøyaktig samme navn i samme kilde, så et nasjonalt skjema som
flere embeter publiserer, får samme hjemmel. Aktøren: utgiveren når juristen sier at aktøren holder, ellers juristens aktør (slås opp i
katalogen av tjenesten; finnes den ikke, blir aktørlaget usikkert). Skriver data/fasit/skjema/regler-jurist.json. Bare SELECT mot basen.
"""
import json
import os
import re
import subprocess
from pathlib import Path

MAPPE = Path(__file__).parent
SKJEMA = MAPPE.parent
MANED = {m: i for i, m in enumerate(["januar", "februar", "mars", "april", "mai", "juni", "juli", "august", "september", "oktober",
                                     "november", "desember"], 1)}
ORDEN = {"første": 1, "annet": 2, "andre": 2, "tredje": 3, "fjerde": 4, "femte": 5, "sjette": 6, "sjuende": 7, "syvende": 7}


def sql(q):
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", os.environ.get("REGELIDE_DB", "regelide"), "-At", "-F", "\t"],
                        input=("begin read only;\n" + q + "\ncommit;").encode("utf-8"), capture_output=True, check=True).stdout.decode("utf-8")
    return [l.split("\t") for l in ut.splitlines() if l and l not in ("BEGIN", "COMMIT")]


KILDER = sql("select eli, coalesce(kortnavn,''), tittel from rettskilder where entitetsstatus='gjeldende' and importrolle='primaer' "
             "and virksomhet_id is null and kildetype in ('Lov','Forskrift') and eli is not null;")
PRIMAER = {r[0] for r in KILDER}
NAVN = {}
for eli, kort, tittel in KILDER:
    for n in [kort.split(" – ")[0]] + re.findall(r"\(([^()]+)\)\s*$", tittel):
        n = n.strip().lower()
        if n and not n.startswith("endr"):
            NAVN.setdefault(n, set()).add(eli)


PARAGRAF = re.compile(r"§§?\s*(\d+(?:[A-Za-z]|\s[a-z](?![a-zæøå]))?(?:-\d+(?:[a-z]|\s[a-z](?![a-zæøå]))?)?)")


def omtaler(tekst):
    """Alle omtaler av en lov eller forskrift i teksten: (start, slutt, elier, lang), der lang = Lovdata-id eller «<dato> nr.»-form."""
    kand = []
    for m in re.finditer(r"\b(LOV|FOR)-(\d{4})-(\d{2})-(\d{2})(?:-(\d+))?", tekst):
        t = "lov" if m[1] == "LOV" else "forskrift"
        kand.append((m.start(), m.end(), [f"https://lovdata.no/eli/{t}/{m[2]}/{m[3]}/{m[4]}" + (f"/{int(m[5])}" if m[5] else "") + "/nor"], True))
    for m in re.finditer(r"\b([Ll]ov|[Ff]orskrift)\s+(\d{1,2})\.\s+(\w+)\s+(\d{4})\s+nr\.\s+(\d+)", tekst):
        if m[3].lower() in MANED:
            t = "lov" if m[1].lower() == "lov" else "forskrift"
            kand.append((m.start(), m.end(), [f"https://lovdata.no/eli/{t}/{m[4]}/{MANED[m[3].lower()]:02d}/{int(m[2]):02d}/{m[5]}/nor"], True))
    lav = tekst.lower()
    for n in NAVN:
        if n in lav:
            for mm in re.finditer(r"(?<![\wæøå])" + re.escape(n) + r"(?![\wæøå])", lav):
                kand.append((mm.start(), mm.end(), sorted(NAVN[n]), False))
    return sorted(kand, key=lambda x: (x[0], -x[1]))


def hjemmel(tekst):
    """Bare den første omtalen gjelder: det er hjemmelen juristen nevner først. Et navn inne i «forskrift til/om …» er ikke en omtale av
    loven. En Lovdata-id i parentes rett etter et navn er samme omtale, og id-en avgjør hvilken rettskilde det er."""
    tekst = tekst.split(";")[0]
    alle = omtaler(tekst)
    kand = [k for k in alle if k[3] or not re.search(r"(forskrift(en)? (til|om)|forskrifta til)\s+$", tekst[:k[0]].lower())]
    if not kand:
        return None, "fant ikke loven"
    if any(k[0] < kand[0][0] for k in alle if k not in kand):
        return None, "hjemmelen er en forskrift som ikke er identifisert («forskrift til …» uten Lovdata-id)"
    start, slutt, elier, lang = kand[0]
    for s2, e2, el2, lang2 in kand[1:]:
        if lang2 and s2 <= slutt + 3:
            elier, slutt, lang = el2, e2 + (1 if tekst[e2:e2 + 1] == ")" else 0), True
            break
    m = PARAGRAF.search(tekst, slutt)
    if not m:
        return None, "fant ingen paragraf etter lovnavnet"
    mellom = tekst[slutt:m.start()]
    if "jf." in mellom or len(mellom) > (200 if lang else 40) or any(slutt < x[0] < m.start() for x in kand):
        return None, "paragrafen står ikke rett etter lovnavnet"
    if not any(e in PRIMAER for e in elier):
        return None, f"{elier[0]} er ikke importert"
    elier = [e for e in elier if e in PRIMAER]
    nr = re.sub(r"\s+", "", m[1])
    lm = re.match(r"\s*(første|annet|andre|tredje|fjerde|femte|sjette|sjuende|syvende) ledd", tekst[m.end():])
    kandidater = [(e, f"{e}/§{nr}" + (f"/ledd-{ORDEN[lm[1]]}" if lm else "")) for e in elier] + ([(e, f"{e}/§{nr}") for e in elier] if lm else [])
    finnes = {r[0] for r in sql("select eid from rettskilde_noder where eid in (" + ",".join("'" + k.replace("'", "''") + "'" for _, k in kandidater) + ");")}
    treff = [(e, k) for e, k in kandidater if k in finnes]
    if treff and len({e for e, _ in treff}) == 1:
        return {"eli": treff[0][0], "eid": treff[0][1]}, None
    if treff:
        return None, f"flertydig: {', '.join(sorted({e for e, _ in treff}))}"
    return None, f"{kandidater[-1][1]} finnes ikke i korpuset"


def main():
    regler, uloste = [], []
    for kildemappe in sorted(p for p in MAPPE.iterdir() if (p / "nokkel.json").exists()):
        kilde = kildemappe.name
        kort = {k["id"]: k for k in json.loads((kildemappe / "utvalg.json").read_text(encoding="utf-8"))["kort"]}
        vurd = {}
        for f in sorted(kildemappe.glob("runde*.json")):
            for v in json.loads(f.read_text(encoding="utf-8"))["vurderinger"]:
                vurd[v["id"]] = v
        sett = set()
        for kid, v in sorted(vurd.items()):
            k = kort[kid]
            f = k["foreslatt"]
            if k["skjema"] in sett:
                continue
            if v["aktor"] == "riktig":
                ansvarlig = "utgiver" if (k["utgiver"] and f["ansvarlig"] in k["utgiver"]) or f["ansvarlig"] == "utgiver" \
                    or (f["ansvarlig"] or "").startswith(tuple(k["utgiver"] or ["\0"])) else f["ansvarlig"]
            else:
                ansvarlig = re.split(r"[(;,]", v.get("riktig_aktor") or "")[0].strip() or None
            if ansvarlig is None:
                uloste.append({"id": kid, "skjema": k["skjema"], "grunn": "aktøren er feil eller uavklart, uten riktig aktør"})
                continue
            if v["hjemmel"] == "riktig":
                hj = [{"eli": h["eli"], "eid": h["eid"]} for h in f["hjemler"]]
                art = f["art"]
            elif v.get("riktig_hjemmel") and re.match(r"\s*ingen\b", v["riktig_hjemmel"], re.IGNORECASE):
                hj, art = [], f["art"] if f["art"] in ("intern", "informasjon", "annet") else "annet"
            elif v.get("riktig_hjemmel"):
                h, grunn = hjemmel(v["riktig_hjemmel"])
                if h is None:
                    uloste.append({"id": kid, "skjema": k["skjema"], "riktig_hjemmel": v["riktig_hjemmel"], "grunn": grunn})
                    continue
                hj = [h]
                art = f["art"] if f["art"] not in ("intern", "informasjon") else "myndighetsutovelse"
            else:
                uloste.append({"id": kid, "skjema": k["skjema"], "grunn": f"hjemmel «{v['hjemmel']}» uten riktig hjemmel"})
                continue
            sett.add(k["skjema"])
            regler.append({"id": f"jurist-{kid}", "kilder": [kilde], "navn": "^" + re.escape(k["skjema"]) + "$", "utelat": None, "art": art,
                           "ansvarlig": ansvarlig, "hjemler": hj,
                           "begrunnelse": f"Juristagenten, runde 1 ({kid}): {v['grunnlag']}"})
    (SKJEMA / "regler-jurist.json").write_text(json.dumps({"beskrivelse": "Regler fra juristrunden (juristrunde/lag_regler.py). Leses sammen "
        "med reglene i skjemakobling.json.", "regler": regler}, ensure_ascii=False, indent=1), encoding="utf-8")
    (MAPPE / "uloste-regler.json").write_text(json.dumps(uloste, ensure_ascii=False, indent=1), encoding="utf-8")
    print(len(regler), "regler,", len(uloste), "uløste")
    for u in uloste:
        print(" ", u["id"], u["grunn"], (u.get("riktig_hjemmel") or "")[:80])


if __name__ == "__main__":
    main()

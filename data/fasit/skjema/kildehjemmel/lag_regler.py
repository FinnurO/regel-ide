"""Hjemmel fra åpne kilder: mønsterregler for skjema med sikker aktør og usikker hjemmel (docs/40 §13).

  python -I data/fasit/skjema/kildehjemmel/lag_regler.py            (kandidater.json, og regler.json for de målte reglene over terskelen)

[Ny, kildehjemmel-runden 2026-12-25] Populasjonen er skjemaene i rapportene (data/fasit/skjema/rapport/<kilde>.json) for Oppgaveregisteret og
de to Altinn-kildene der aktøren er sikker og hjemmelen usikker. Tre mønstre, hvert med kildetype. Hjemmelen er alltid en node i korpuset
(paragraf eller ledd); teksten fra nettet er bare grunnlaget for mønsteret, aldri hjemmelen.

1. ssb-statistikkloven-10 (kildetype: etatens skjemaside, ssb.no/innrapportering, og kildens egen lovhenvisning). Eieren er Statistisk
   sentralbyrå, og kilden viser ikke til annen lov eller forskrift enn statistikkloven (2019 og 1989), statistikkforskriftene (2020 og 1990),
   delegeringsvedtakene etter statistikkloven og EØS-statistikkforskriften. Navn med KOSTRA, samtykke eller «Meldinger fra SSB» er tatt ut
   (kommunerapportering har egen hjemmel, et samtykke er ikke en opplysningsplikt). Hjemmelen er statistikkloven § 10 første ledd.
2. helsepersonell-autorisasjon-48a (kildetype: tjenestesiden i Altinns skjemaoversikt, «Lovhjemler for det aktuelle yrket:
   helsepersonelloven»). Eieren er Helsedirektoratet (godkjenning av utenlandske yrkeskvalifikasjoner), siden gjelder ett yrke, og yrket er
   ikke en spesialitet (allmennlege er spesialistgodkjenning). Hjemmelen er helsepersonelloven § 48 a første ledd.
3. kilde-pliktparagraf (kildetype: kildens egen lovhenvisning, Oppgaveregisterets lovhjemler eller lenkene på tjenestesiden). Blant
   bestemmelsene kilden selv viser til (paragraf eller ledd i korpuset) er det nøyaktig én der paragrafens overskrift sier at den er en plikt
   eller en søknad (opplysningsplikt, meldeplikt, rapporteringsplikt, innsending, «Melding om», «Søknad», skattemelding, registrering og
   lignende, se PLIKT). Er det et ledd, må det være første ledd. Den bestemmelsen er hjemmelen.

Reglene er laget før målingen, ut fra juristrundene i Oppgaveregisteret (docs/40 §8.1). De skjemaene er tatt ut av målingen.
Et mønster gir sikker hjemmel bare når målingen i maling.json er over terskelen (presisjon ≥ 0,9 og nedre Wilson ≥ 0,8). regler.json
har da én regel per (mønster, kilde, art, ansvarlig, hjemmel) med handlingene, i formen SkjemakoblingKonfig.Les leser.
Bare SELECT mot den delte basen (overskriftene). Bare standardbiblioteket.
"""
import json
import re
import subprocess
from collections import defaultdict
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
SKJEMA = MAPPE.parent
KILDER = ["oppgaveregister_skjema", "altinn_ressurs", "altinn_skjemaoversikt"]

SSB_LOV = {"https://lovdata.no/eli/lov/2019/06/21/32/nor", "https://lovdata.no/eli/lov/1989/06/16/54/nor",
           "https://lovdata.no/eli/forskrift/2020/12/11/2731/nor", "https://lovdata.no/eli/forskrift/1990/02/13/105/nor",
           "https://lovdata.no/eli/forskrift/1990/02/13/1228/nor"}
SSB_TITTEL = re.compile(r"^(Delegering av myndighet (til Statistisk sentralbyrå )?etter (sta|lov av 16\. juni 1989)"
                        r"|Forskrift om gjennomføring av EØS-rettsakter om europeisk statistikk)")
SSB_UT = re.compile(r"kostra|samtykke|meldinger fra ssb", re.I)
SSB_HJEMMEL = "https://lovdata.no/eli/lov/2019/06/21/32/nor/§10/ledd-1"
HELSE_EIER = "Helsedirektoratet (godkjenning av utenlandske yrkeskvalifikasjoner)"
HELSE_UT = re.compile(r"^allmennlege$", re.I)
HELSE_HJEMMEL = "https://lovdata.no/eli/lov/1999/07/02/64/nor/§48a/ledd-1"
PLIKT = re.compile(r"opplysningsplikt|meldeplikt|rapporteringsplikt|oppgaveplikt|varslingsplikt|deklarasjonsplikt|innberetning|innsending"
                   r"|^melding (om|til)|^rapportering|varsling og rapportering|rapportering og melding|plikt til å søke|^søknad|skattemelding"
                   r"|^registrering|hvem som har opplysningsplikt", re.I)

MONSTRE = {
    "ssb-statistikkloven-10": {
        "kildetype": "etatens skjemaside (ssb.no/innrapportering: «opplysningsplikt … statistikkloven § 10») og kildens egen lovhenvisning",
        "begrunnelse": "Mønsteret ssb-statistikkloven-10 (docs/40 §13): Statistisk sentralbyrå pålegger opplysningsplikten for offisiell "
                       "statistikk etter statistikkloven § 10 første ledd, og kilden viser ikke til noe annet regelverk."},
    "helsepersonell-autorisasjon-48a": {
        "kildetype": "tjenestesiden i Altinns skjemaoversikt («Lovhjemler for det aktuelle yrket: helsepersonelloven»)",
        "begrunnelse": "Mønsteret helsepersonell-autorisasjon-48a (docs/40 §13): søknad om autorisasjon for et helsepersonellyrke med "
                       "utenlandske yrkeskvalifikasjoner; retten til autorisasjon står i helsepersonelloven § 48 a første ledd."},
    "kilde-pliktparagraf": {
        "kildetype": "kildens egen lovhenvisning (Oppgaveregisterets lovhjemler eller lenkene på tjenestesiden i Altinn)",
        "begrunnelse": "Mønsteret kilde-pliktparagraf (docs/40 §13): kilden viser selv til nøyaktig én bestemmelse der paragrafens "
                       "overskrift sier at den er plikten eller søknaden skjemaet gjelder."},
}


def sql(q):
    ut = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", "regelide", "-At"],
                        input=("begin read only;\n" + q + "\ncommit;").encode("utf-8"), capture_output=True, check=True).stdout.decode("utf-8")
    return [l for l in ut.splitlines() if l and l not in ("BEGIN", "COMMIT")]


def overskrifter(paragrafer):
    if not paragrafer:
        return {}
    liste = ",".join("'" + e.replace("'", "''") + "'" for e in sorted(paragrafer))
    rad = sql(f"select coalesce(json_object_agg(eid, coalesce(overskrift, '')), '{{}}') from (select distinct eid, overskrift from "
              f"rettskilde_noder where node_type = 'paragraf' and entitetsstatus = 'gjeldende' and eid in ({liste})) x;")
    return json.loads(rad[0])


def populasjon():
    ut = []
    for kilde in KILDER:
        refs = defaultdict(list)
        for x in json.loads((SKJEMA / "forarbeid" / kilde / "lovreferanser.json").read_text(encoding="utf-8"))["referanser"]:
            refs[x["ekstern_kilde_id"]].append(x)
        d = json.loads((SKJEMA / "rapport" / f"{kilde}.json").read_text(encoding="utf-8"))
        for r in sorted(d["Resultater"], key=lambda r: r["EksternKildeId"]):
            # Etter kjøringen har skjemaene med en regel fra denne runden sikker hjemmel; de hører fortsatt til populasjonen.
            if r["AktorSikkerhet"] == "sikker" and (r["HjemmelSikkerhet"] == "usikker" or (r["Regel"] or "").startswith("kildehjemmel-")):
                ut.append((kilde, r, refs.get(r["EksternKildeId"], [])))
    return ut


def ssb(r, refs, _ov):
    if not any("statistisk sentralbyr" in a["Navn"].lower() for a in r["Aktorer"]) or SSB_UT.search(r["Navn"]):
        return None
    for x in refs:
        if x.get("eli") not in SSB_LOV and not SSB_TITTEL.search(x.get("rettskilde_tittel") or ""):
            return None
    return SSB_HJEMMEL


def helse(r, _refs, _ov):
    if r["Aktorer"][0]["Navn"] != HELSE_EIER or HELSE_UT.search(r["Navn"].strip()):
        return None
    return HELSE_HJEMMEL


def plikt(r, refs, ov):
    noder = []
    for x in refs:
        e = x.get("node_eid")
        if x.get("i_korpus") and e and x.get("node_nivaa") in ("paragraf", "ledd") and e not in noder:
            noder.append(e)
    treff = [e for e in noder if PLIKT.search(ov.get(e.split("/ledd-")[0], ""))]
    if len(treff) != 1 or ("/ledd-" in treff[0] and not treff[0].endswith("/ledd-1")):
        return None
    return treff[0]


def ansvarlig(r):
    """Den ansvarlige som regelen skal gi: utgiveren når aktøren i dag er utgiveren, ellers forslaget som ga aktøren."""
    return "utgiver" if r["Lag1Kilde"] == "kilde:tilbys_av" else r["AnsvarligForslag"]


def main():
    pop = populasjon()
    ov = overskrifter({x["node_eid"].split("/ledd-")[0] for _, _, refs in pop for x in refs if x.get("node_eid")})
    kandidater = []
    for kilde, r, refs in pop:
        for navn, f in (("ssb-statistikkloven-10", ssb), ("helsepersonell-autorisasjon-48a", helse), ("kilde-pliktparagraf", plikt)):
            h = f(r, refs, ov)
            if h:
                kandidater.append({"monster": navn, "kilde": kilde, "ekstern_kilde_id": r["EksternKildeId"], "ekstern_id": r["EksternId"],
                                   "navn": r["Navn"].strip(), "beskrivelse": r["Beskrivelse"], "url": r["Url"], "art": r["Art"], "ansvarlig": ansvarlig(r),
                                   "aktor": sorted({a["Navn"] for a in r["Aktorer"]}), "handlinger": sorted({a["HandlingId"] for a in r["Aktorer"]}),
                                   "hjemmel": h, "overskrift": ov.get(h.split("/ledd-")[0])})
                break
    tall = defaultdict(int)
    for k in kandidater:
        tall[f"{k['monster']}/{k['kilde']}"] += 1
    (MAPPE / "kandidater.json").write_text(json.dumps({"populasjon": {k: sum(1 for x in pop if x[0] == k) for k in KILDER},
                                                       "per_monster": dict(sorted(tall.items())), "kandidater": kandidater},
                                                      ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(dict(sorted(tall.items())))
    maling = MAPPE / "maling.json"
    if not maling.exists():
        return
    malt = json.loads(maling.read_text(encoding="utf-8"))["monstre"]
    godkjent = {m for m, v in malt.items() if v["over_terskelen"]}
    # Innsnevringen: skjema i utvalget som ikke fikk «riktig» av begge juristene, får ikke regelen (hjemmelen forblir usikker). Presisjonen
    # som er oppgitt, gjelder mønsteret slik det ble målt, med dem.
    nokkel = {x["id"]: x["ekstern_kilde_id"] for x in json.loads((MAPPE / "nokkel.json").read_text(encoding="utf-8"))["nokkel"]}
    ute = {nokkel[x["id"]] for v in malt.values() for x in v["ikke_riktige"]}
    grupper = defaultdict(list)
    for k in kandidater:
        if k["monster"] in godkjent and k["ekstern_kilde_id"] not in ute:
            grupper[(k["monster"], k["kilde"], k["art"], k["ansvarlig"], k["hjemmel"])].append(k)
    regler = []
    for i, ((m, kilde, art, ans, h), ks) in enumerate(sorted(grupper.items()), 1):
        eli = h.split("/§")[0]
        hs = [x for k in ks for x in k["handlinger"]]
        # Navnet må også treffe (samme vakt som registerreglene: noen navn står to ganger i Oppgaveregisteret, SkjemakoblingOppgaveregisterTests).
        navn = r"^\s*(?:" + "|".join(sorted({re.escape(k["navn"]) for k in ks})) + r")\s*$"
        regler.append({"id": f"kildehjemmel-{m}-{i:03d}", "kilder": [kilde], "navn": navn, "utelat": None, "art": art, "ansvarlig": ans,
                       "hjemler": [{"eli": eli, "eid": h}], "begrunnelse": MONSTRE[m]["begrunnelse"] + " Kildetype: " + MONSTRE[m]["kildetype"] + ".",
                       "handlinger": sorted(set(hs))})
    (MAPPE / "regler.json").write_text(json.dumps({"regler": regler}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(regler), "regler,", sum(len(r["handlinger"]) for r in regler), "handlinger")


if __name__ == "__main__":
    main()

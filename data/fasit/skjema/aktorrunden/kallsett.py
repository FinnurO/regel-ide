"""Aktørrunden 2026-12-24 (docs/40 §11): kallsettet som legger inn aktørene som manglet, i fast rekkefølge.

Uten --skriv er alt en tørrkjøring som bare viser kallene. Alt er idempotent, så settet kan kjøres på nytt:
- fra-brreg gir 409 når orgnr finnes; da slås aktøren opp på orgnr (id-en er ulik i hver base).
- POST /api/navnekandidater/manuell er GET-or-create på (rettskilde, node, offset), og kobl-til-virksomhet gjenbruker navneformen og taggen.
- Klassen for REK lages bare mens kandidaten venter; fast gruppebegrep er get-or-create på termen.
- Strukturkanten er idempotent i StrukturkantTjeneste.OpprettAsync (et identisk utsagn gir 200).

Organisasjonsforholdene er sjekket i Forvaltningsdatabasen, som aldri er hjemmel (CLAUDE.md §24). Hjemmelen er lov eller forskrift i korpuset.

Bruk: python -I kallsett.py --base http://localhost:5399 --bruker <bruker-id> [--skriv]
"""
import argparse
import json
import sys
import urllib.error
import urllib.request

FULLMAKT = "ceb2e313-b144-45a6-9bae-866d553bd3e9"  # Fullmakt til å inngå og forvalte felles innkjøpsavtaler (statlige innkjøp)
FULLMAKT_KAP = "kap-vedlegg-til-fullmaktenvirksomheter-som-er-omfattet-av-den-obligatoriske-ordningen-per-1-juli-2021"
HELSEKRAV_HAV = "92fac005-9b57-41a3-99da-78073003637b"  # forskrift 2010-12-20-1780
PJL = "003c2fb4-09b8-46ae-abe3-061113e80b20"  # pasientjournalloven
FISKEEKSPORT = "cfcbfb49-78b9-4adf-a56e-5d86f0c007de"  # fiskeeksportloven
MVA_FRITAK_EFF = "161e1cb1-426f-47d5-b290-56ce4c98aa50"  # forskrift 2010-03-10-362 (fritak for Eksportutvalget for fisk AS)
FORSKNINGSETIKK = "3c6f5fd5-744d-46a0-b2d5-63719ede0623"  # forskningsetikkloven
STATEN = "53746174-656e-4463-9001-000000000463"

SIKT = ("Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 24. desember 2026, fra "
        "https://forvaltningsdatabasen.sikt.no/")


def grunnlag(rid, eid, tekst, kunnskap, godkjenning, begrunnelse):
    return {"grunnlag": "hjemmel", "hjemmelRettskildeId": rid, "hjemmelEid": eid, "kildeTekst": tekst, "kunnskapsstatus": kunnskap,
            "godkjenning": godkjenning, "begrunnelse": begrunnelse}


# (navn, orgnr eller None for et seedet embete, rettskilde, node, start, slutt, tekst, navneformgrunn, kunnskapsstatus, begrunnelse)
NAVNEFORMER = [
    ("Statsforvalteren i Rogaland", "974763230", HELSEKRAV_HAV, "https://lovdata.no/eli/forskrift/2010/12/20/1780/nor/§17/ledd-4", 0, 27,
     "Statsforvalteren i Rogaland", "parallellnavn", "tekstfunn",
     "Bokmålsformen av embetets navn. Registernavnet og den seedede navneformen er nynorsk («Statsforvaltaren i Rogaland»), som korpuset ikke bruker."),
    ("Statsforvalteren i Vestland", "974760665", FULLMAKT, f"{FULLMAKT_KAP}/punkt-166", 0, 27,
     "Statsforvalteren i Vestland", "parallellnavn", "tekstfunn",
     "Bokmålsformen av embetets navn. Registernavnet og den seedede navneformen er nynorsk («Statsforvaltaren i Vestland»)."),
    ("Statsforvalteren i Møre og Romsdal", "974764067", FULLMAKT, f"{FULLMAKT_KAP}/punkt-159", 0, 34,
     "Statsforvalteren i Møre og Romsdal", "parallellnavn", "tekstfunn",
     "Bokmålsformen av embetets navn. Registernavnet og den seedede navneformen er nynorsk («Statsforvaltaren i Møre og Romsdal»)."),
    ("Norsk helsenett SF", "994598759", PJL, "https://lovdata.no/eli/lov/2014/06/20/42/nor/§21/ledd-2", 142, 160,
     "Norsk helsenett SF", "gjeldende", "tekstfunn",
     "Pasientjournalloven § 21 andre ledd nevner statsforetaket ved navn. Forvaltningsdatabasen (enhet 39601) bekrefter at det er et "
     "statsforetak under Helse- og omsorgsdepartementet, opprettet 2009 og ikke nedlagt. " + SIKT),
    ("Norges sjømatråd AS", "988597627", FISKEEKSPORT, "https://lovdata.no/eli/lov/1990/04/27/9/nor/§2/ledd-1", 0, 19,
     "Norges sjømatråd AS", "gjeldende", "tekstfunn",
     "Fiskeeksportloven § 2 første ledd: «Norges sjømatråd AS (Sjømatrådet) er et aksjeselskap.» Forvaltningsdatabasen (enhet 6622) "
     "bekrefter heleid statsaksjeselskap under Nærings- og fiskeridepartementet. " + SIKT),
    ("Sjømatrådet", "988597627", FISKEEKSPORT, "https://lovdata.no/eli/lov/1990/04/27/9/nor/§2/ledd-1", 21, 32,
     "Sjømatrådet", "kortform", "tekstfunn", "Loven innfører kortformen i parentes i samme setning: «Norges sjømatråd AS (Sjømatrådet)»."),
    ("Eksportutvalget for fisk AS", "988597627", MVA_FRITAK_EFF, "https://lovdata.no/eli/forskrift/2010/03/10/362/nor/ledd-1", 67, 94,
     "Eksportutvalget for fisk AS", "utgatt", "normalisering",
     "Det tidligere navnet. Forvaltningsdatabasen (enhet 6622) har navneendringen 2012-01-01 fra «Eksportutvalget for fisk AS» til "
     "«Norges sjømatråd AS», samme enhet og samme orgnr. " + SIKT),
]


class Api:
    def __init__(self, base, bruker, skriv):
        self.base, self.bruker, self.skriv = base.rstrip("/"), bruker, skriv

    def kall(self, metode, sti, kropp=None, les=False):
        if not self.skriv and not les:
            print(f"[tørrkjøring] {metode} {sti}\n  {json.dumps(kropp, ensure_ascii=False)[:400]}")
            return None, None
        data = None if kropp is None else json.dumps(kropp, ensure_ascii=False).encode("utf-8")
        req = urllib.request.Request(self.base + sti, data=data, method=metode,
                                     headers={"Content-Type": "application/json; charset=utf-8", "X-Bruker-Id": self.bruker})
        try:
            with urllib.request.urlopen(req, timeout=600) as r:
                return r.status, json.loads(r.read() or b"null")
        except urllib.error.HTTPError as e:
            return e.code, json.loads(e.read() or b"null")


def main():
    a = argparse.ArgumentParser()
    a.add_argument("--base", required=True)
    a.add_argument("--bruker", required=True)
    a.add_argument("--skriv", action="store_true")
    arg = a.parse_args()
    api = Api(arg.base, arg.bruker, arg.skriv)

    # 1. De to nye aktørene fra Enhetsregisteret.
    for orgnr in ("994598759", "988597627"):
        s, svar = api.kall("POST", "/api/virksomheter/fra-brreg", {"organisasjonsnummer": orgnr})
        print(f"fra-brreg {orgnr} -> {s} {(svar or {}).get('id') if isinstance(svar, dict) else ''}")

    _, alle = api.kall("GET", "/api/virksomheter", les=True)
    per_orgnr = {v["organisasjonsnummer"]: v["id"] for v in alle or [] if v.get("organisasjonsnummer")}

    # 2. Navneformene: manuell kandidat, så kobl-til-virksomhet.
    for navn, orgnr, rid, eid, start, slutt, tekst, grunn, kunnskap, begrunnelse in NAVNEFORMER:
        vid = per_orgnr.get(orgnr)
        if vid is None and arg.skriv:
            sys.exit(f"Fant ikke aktøren med orgnr {orgnr}; stopper.")
        s, k = api.kall("POST", "/api/navnekandidater/manuell",
                        {"rettskildeId": rid, "nodeEid": eid, "startOffset": start, "endOffset": slutt, "foreslattTekst": tekst})
        kid = (k or {}).get("id", "<kandidat>")
        kropp = {"virksomhetId": vid, "navneformgrunn": grunn,
                 "grunnlag": grunnlag(rid, eid, tekst, kunnskap, "faglig_vurdert", begrunnelse)}
        if grunn == "gjeldende":
            kropp["aktortype"] = "rettssubjekt"
        s2, r2 = api.kall("POST", f"/api/navnekandidater/{kid}/kobl-til-virksomhet", kropp)
        print(f"{navn}: kandidat {s} {kid}, kobling {s2} {json.dumps(r2, ensure_ascii=False)[:200] if s2 and s2 >= 300 else ''}")

    # 3. Eierskapet til Sjømatrådet står i loven: «Staten skal eie alle aksjer i Sjømatrådet.»
    sj = per_orgnr.get("988597627")
    s, r = api.kall("POST", "/api/strukturkanter", {
        "kategori": "R", "typekode": "eies_av", "fraVirksomhetId": sj, "tilVirksomhetId": STATEN, "polaritet": "positiv",
        "hjemmelRettskildeId": FISKEEKSPORT, "hjemmelEid": "https://lovdata.no/eli/lov/1990/04/27/9/nor/§2/ledd-1",
        "status": "faglig_vurdert", "kunnskapsstatus": "tekstfunn", "kommentar": "«Staten skal eie alle aksjer i Sjømatrådet.»",
        "begrunnelse": "Fiskeeksportloven § 2 første ledd, tredje punktum."})
    print(f"eies_av Sjømatrådet -> staten: {s} {json.dumps(r, ensure_ascii=False)[:200] if s and s >= 300 else ''}")

    # 4. REK som klasse: lovens ord i forskningsetikkloven § 10 første ledd.
    eid = "https://lovdata.no/eli/lov/2017/04/28/23/nor/§10/ledd-1"
    term = "regionale komiteer for medisinsk og helsefaglig forskningsetikk"
    s, k = api.kall("POST", "/api/navnekandidater/manuell",
                    {"rettskildeId": FORSKNINGSETIKK, "nodeEid": eid, "startOffset": 24, "endOffset": 87, "foreslattTekst": term})
    if k is None:
        print("[tørrkjøring] PATCH /api/navnekandidater/<id> {kategori: klasse}; POST .../godkjenn-som-fast-gruppebegrep?nodetype=klasse")
    elif k.get("status") == "Venter":
        s2, _ = api.kall("PATCH", f"/api/navnekandidater/{k['id']}", {"foreslattTekst": term, "kategori": "klasse"})
        s3, r3 = api.kall("POST", f"/api/navnekandidater/{k['id']}/godkjenn-som-fast-gruppebegrep?nodetype=klasse")
        print(f"REK: kandidat {k['id']}, kategori {s2}, klasse {s3} {json.dumps(r3, ensure_ascii=False)[:300]}")
    else:
        print(f"REK: kandidaten {k['id']} er alt behandlet ({k.get('status')}, {k.get('kategori')}); ingenting å gjøre.")


if __name__ == "__main__":
    main()

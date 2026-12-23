#!/usr/bin/env python3
"""Lager forarbeidet for skjemakoblingen på nytt: eiere, manglende aktører, lovreferanser og overlapp.

Leser bare fra den delte basen `regelide` (SELECT via `podman exec ... psql`). Skriver aldri til basen.
Skriver filene under data/fasit/skjema/forarbeid/<kildetype>/ i det felles formatet (README.md i samme mappe),
med tilleggene som står i README.md i hver undermappe.

Kilder: oppgaveregister_skjema, altinn_ressurs og altinn_skjemaoversikt. statsforvalter_tjeneste leses
bare som sammenligningskilde i overlappet (den har sitt eget forarbeid i skjemakoblingen).

Eksterne oppslag (kan slås av med --uten-eksterne):
- Altinns skjemaoversikt (indekssiden) og Altinns organisasjonsliste (altinncdn.no/orgs/altinn-orgs.json):
  gir etatsnavn og Altinn-organisasjonskode for hver slug i skjemaoversikten, og organisasjonsnummer for koden.
- Enhetsregisteret (data.brreg.no) og Forvaltningsdatabasen (via appens /api/eksterne/forvaltningsdatabasen,
  som har Sikts sitering) for eiere som mangler i aktørkatalogen. 300 ms pause mellom kallene.
  Forvaltningsdatabasen er aldri hjemmel (CLAUDE.md §24): funnene er forslag til vurdering.

Bruk:
  python -I data/fasit/skjema/forarbeid/lag_forarbeid_registre.py [--uten-eksterne] [--app http://localhost:5187]
"""
from __future__ import annotations

import argparse
import html
import json
import re
import subprocess
import sys
import time
import unicodedata
import urllib.parse
import urllib.request
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path

KILDER = ["oppgaveregister_skjema", "altinn_ressurs", "altinn_skjemaoversikt"]
SAMMENLIGNINGSKILDER = ["statsforvalter_tjeneste"]
FORMATVERSJON = "1"
BRUKER_ID = "7f28d1d7-b08e-4530-ad80-7a856ee4a42f"
PAUSE_S = 0.3
USER_AGENT = "regel-ide-forarbeid/1 (skrivebeskyttet oppslag)"


# ---------------------------------------------------------------------------------------------------------
# Database (bare SELECT)
# ---------------------------------------------------------------------------------------------------------

def sql_json(sql: str):
    """Kjører én SELECT og returnerer resultatet som JSON-liste. Avviser alt som ikke er en SELECT/WITH."""
    if not re.match(r"^\s*(select|with)\b", sql, re.I):
        raise ValueError("Bare SELECT er tillatt")
    innpakket = f"select coalesce(json_agg(t), '[]'::json) from ({sql}) t"
    res = subprocess.run(
        ["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", "regelide",
         "-At", "-v", "ON_ERROR_STOP=1", "-c", "set default_transaction_read_only = on;", "-c", innpakket],
        capture_output=True)
    if res.returncode != 0:
        raise RuntimeError(res.stderr.decode("utf-8", "replace"))
    ut = res.stdout.decode("utf-8").strip()
    if ut.startswith("SET"):
        ut = ut[3:]
    return json.loads(ut)


# ---------------------------------------------------------------------------------------------------------
# HTTP (eksterne oppslag, med pause)
# ---------------------------------------------------------------------------------------------------------

_siste_kall = [0.0]


def hent(url: str, headers: dict | None = None, som_json: bool = True):
    vent = PAUSE_S - (time.monotonic() - _siste_kall[0])
    if vent > 0:
        time.sleep(vent)
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, **(headers or {})})
    try:
        with urllib.request.urlopen(req, timeout=30) as r:
            data = r.read()
            status = r.status
    except urllib.error.HTTPError as e:
        _siste_kall[0] = time.monotonic()
        return e.code, None
    except Exception as e:  # nettverksfeil: rapporteres, stopper ikke kjøringen
        _siste_kall[0] = time.monotonic()
        print(f"  ! {url}: {e}", file=sys.stderr)
        return None, None
    _siste_kall[0] = time.monotonic()
    tekst = data.decode("utf-8", "replace")
    return status, (json.loads(tekst) if som_json else tekst)


# ---------------------------------------------------------------------------------------------------------
# Normalisering
# ---------------------------------------------------------------------------------------------------------

def navnenokkel(s: str | None) -> str:
    """Navn til sammenligningsnøkkel: små bokstaver, æøå forenklet, bare bokstaver og tall."""
    if not s:
        return ""
    s = s.lower().replace("æ", "a").replace("ø", "o").replace("å", "a")
    s = unicodedata.normalize("NFKD", s)
    s = "".join(c for c in s if not unicodedata.combining(c))
    s = re.sub(r"[^a-z0-9]", "", s)
    return s.replace("aa", "a").replace("ae", "a").replace("oe", "o")


def tekstnokkel(s: str | None) -> str:
    if not s:
        return ""
    s = s.lower().replace("–", "-").replace("\u00a0", " ")
    s = re.sub(r"\s+", " ", s)
    return s.strip(" .,;:")


# ---------------------------------------------------------------------------------------------------------
# Aktørkatalogen
# ---------------------------------------------------------------------------------------------------------

class Katalog:
    def __init__(self):
        self.aktorer = {a["id"]: a for a in sql_json(
            'select "Id" as id, navn, organisasjonsnummer as orgnr, livsstatus, godkjenning, aktortype, '
            "erstattet_av_id, gyldig_til, kommunenummer, forvaltningsniva from virksomheter")}
        self.paa_orgnr = defaultdict(set)
        for a in self.aktorer.values():
            if a["orgnr"]:
                self.paa_orgnr[a["orgnr"]].add(a["id"])
        # navn -> {aktør-id: metode}
        self.paa_navn: dict[str, dict[str, str]] = defaultdict(dict)
        for a in self.aktorer.values():
            self.paa_navn[navnenokkel(a["navn"])].setdefault(a["id"], "navn")
        for r in sql_json("select term, virksomhet_referanse_id as id from begreper where begrepskategori = 'virksomhet' "
                          "and virksomhet_referanse_id is not null and coalesce(status,'') <> 'avvist' "
                          "and coalesce(godkjenning,'') <> 'avvist' and entitetsstatus = 'gjeldende'"):
            self.paa_navn[navnenokkel(r["term"])].setdefault(r["id"], "navneform")
        for r in sql_json("select eksternt_navn as navn, virksomhet_id as id from virksomhet_eksterne_referanser "
                          "where kilde = 'forvaltningsdatabasen' and eksternt_navn is not null "
                          "and coalesce(godkjenning,'') <> 'avvist'"):
            self.paa_navn[navnenokkel(r["navn"])].setdefault(r["id"], "fdb_navn")
        # Etterfølgerkanter: fra = etterfølgeren, til = forgjengeren (se AktorlisteFireKravTests).
        self.etterfolgere = defaultdict(set)
        for k in sql_json("select fra_virksomhet_id as fra, til_virksomhet_id as til, status from strukturkanter "
                          "where typekode = 'etterfolger' and fra_virksomhet_id is not null "
                          "and til_virksomhet_id is not null and status <> 'avvist'"):
            self.etterfolgere[k["til"]].add((k["fra"], k["status"]))

    def er_nedlagt(self, aid: str) -> bool:
        a = self.aktorer[aid]
        return a["livsstatus"] == "nedlagt" or a["erstattet_av_id"] is not None or (
            a["gyldig_til"] is not None and a["gyldig_til"] < date.today().isoformat())

    def gjeldende(self, aid: str):
        """Følger erstattet_av_id og etterfølgerkanter fra en nedlagt aktør. Returnerer (aktør-id|None, kjede, merknad)."""
        kjede = [aid]
        naa = aid
        for _ in range(10):
            if not self.er_nedlagt(naa):
                return naa, kjede, None
            a = self.aktorer[naa]
            neste = None
            if a["erstattet_av_id"]:
                neste = a["erstattet_av_id"]
            else:
                kandidater = sorted({f for f, _s in self.etterfolgere.get(naa, set()) if f != naa})
                if len(kandidater) == 1:
                    neste = kandidater[0]
                elif len(kandidater) > 1:
                    return None, kjede, "flere_etterfolgere:" + ",".join(kandidater)
            if not neste:
                return None, kjede, "nedlagt_uten_etterfolger"
            if neste in kjede:
                return None, kjede + [neste], "syklus_i_etterfolgerkjeden"
            kjede.append(neste)
            naa = neste
        return None, kjede, "for_lang_kjede"

    def finn(self, orgnr: str | None, navn_kandidater: list[str], slug: str | None = None, bare_orgnr: bool = False):
        """Kobler en eier til katalogen: orgnr først, deretter navn og navneformer, til sist slug (bare når kilden
        ikke har et navn). Returnerer et eier-felt."""
        treff, metode, merknader = set(), None, []
        if orgnr and orgnr in self.paa_orgnr:
            treff, metode = set(self.paa_orgnr[orgnr]), "orgnr"
            navnetreff = set().union(*(self.paa_navn.get(navnenokkel(n), {}).keys() for n in navn_kandidater)) \
                if navn_kandidater else set()
            if navn_kandidater and not (navnetreff & treff):
                merknader.append(f"navneavvik: kilden sier «{navn_kandidater[0]}»")
        if not treff and not bare_orgnr:
            kandidater = [(n, None) for n in navn_kandidater] + ([(slug, "slug")] if slug and not navn_kandidater else [])
            for n, egen_metode in kandidater:
                hit = self.paa_navn.get(navnenokkel(n))
                if hit:
                    treff = set(hit)
                    metoder = sorted(set(hit.values()))
                    metode = egen_metode or (metoder[0] if len(metoder) == 1 else "+".join(metoder))
                    break
            if treff and orgnr:
                andre = {self.aktorer[t]["orgnr"] for t in treff} - {None}
                merknader.append(f"orgnr {orgnr} fra kilden er ikke i katalogen" +
                                 (f" (aktøren har {', '.join(sorted(andre))})" if andre else " (aktøren mangler orgnr)"))
        if not treff:
            return {"aktor_id": None, "aktor_navn": None, "metode": "ingen", "gjeldende_aktor_id": None,
                    "gjeldende_aktor_navn": None, "etterfolgerkjede": [], "merknad": None, "kandidater": []}
        if len(treff) > 1:
            # Velg en ikke-nedlagt aktør hvis det er nøyaktig én; ellers er koblingen tvetydig.
            levende = [t for t in treff if not self.er_nedlagt(t)]
            if len(levende) != 1:
                return {"aktor_id": None, "aktor_navn": None, "metode": metode + ":tvetydig", "gjeldende_aktor_id": None,
                        "gjeldende_aktor_navn": None, "etterfolgerkjede": [], "merknad": "flere_aktorer",
                        "kandidater": sorted(treff)}
            treff = set(levende)
        aid = next(iter(treff))
        gj, kjede, merknad = self.gjeldende(aid)
        if gj and gj != aid:
            metode += "+etterfolger"
        if merknad:
            merknader.append(merknad)
        return {"aktor_id": aid, "aktor_navn": self.aktorer[aid]["navn"], "metode": metode,
                "gjeldende_aktor_id": gj, "gjeldende_aktor_navn": self.aktorer[gj]["navn"] if gj else None,
                "etterfolgerkjede": kjede if len(kjede) > 1 else [], "merknad": "; ".join(merknader) or None,
                "kandidater": []}


# ---------------------------------------------------------------------------------------------------------
# Eiere per kilde
# ---------------------------------------------------------------------------------------------------------

def les_kilde(kildetype: str):
    return sql_json(f"select e.\"Id\" as id, e.ekstern_id, e.raa_json as raa, "
                    f"(select coalesce(json_agg(h.\"Id\" order by h.\"Id\"), '[]') from handlinger h "
                    f"  where h.ekstern_kilde_id = e.\"Id\") as handling_ider "
                    f"from eksterne_kilder e where e.kildetype = '{kildetype}' order by e.ekstern_id")


def altinn_etater(eksterne: bool):
    """slug -> {navn, orgkode, orgnr} fra Altinns skjemaoversikt og organisasjonsliste."""
    if not eksterne:
        return {}, {}
    _, orgs = hent("https://altinncdn.no/orgs/altinn-orgs.json")
    orgs = (orgs or {}).get("orgs", {})
    _, side = hent("https://info.altinn.no/skjemaoversikt/", som_json=False)
    etater = {}
    if side:
        side = html.unescape(side)
        for navn, url, bilde in re.findall(
                r'\{"name":\[0,"([^"]*)"\],"url":\[0,"(/skjemaoversikt/[^"]*)"\],"imageUrl":\[0,"([^"]*)"\]', side):
            slug = url.strip("/").split("/")[-1]
            m = re.search(r"/orgs/([a-z0-9-]+)/", bilde)
            kode = m.group(1) if m else None
            etater[slug] = {"navn": navn.strip(), "orgkode": kode,
                            "orgnr": (orgs.get(kode) or {}).get("orgnr") if kode else None}
    return etater, orgs


# Slugger i skjemaoversikten som ikke er én aktør, men en klasse eller et fellesnavn. De kobles ikke til én
# aktør her; pipelinen må avgjøre aktøren per skjema (f.eks. per statsforvalterembete).
KLASSESLUGGER = {
    "kommunene": "klasse: kommune",
    "fylkeskommunene": "klasse: fylkeskommune",
    "statsforvalteren": "klasse: statsforvalter (embetene); se statsforvalter_tjeneste",
    "politiet": "fellesnavn: politiet (Politidirektoratet og politidistriktene)",
    "domstolene": "fellesnavn: domstolene (Domstoladministrasjonen og domstolene)",
    "a-ordningen": "fellesordning: a-ordningen (Skatteetaten, Nav og SSB)",
}


# Altinn-organisasjonskoder som ikke er en aktør. «ttd» har Digitaliseringsdirektoratets orgnr, men er Altinns
# testorganisasjon, og ressursene der er testapper.
IKKE_AKTOR_ORGKODER = {"ttd": "Altinns testorganisasjon (Testdepartementet); orgnr er Digitaliseringsdirektoratets"}
# Kjente forhold som pipelinen bør se når den bruker eieren som aktør.
ORGKODE_MERKNADER = {
    "staf": "fellestjeneste for statsforvalterne: eier av tjenesten, men myndigheten ligger normalt hos embetet "
            "(klassen statsforvalter); må avgjøres per skjema",
    "dihe": "Digitale Helgeland er et interkommunalt samarbeid; orgnr er vertskommunens, og tjenesten kan gjelde "
            "flere kommuner",
}


def eiere_for(kildetype: str, rader, katalog: Katalog, etater: dict):
    ut = []
    for r in rader:
        raa = r["raa"]
        orgnr, navn, ekstra = None, None, {}
        if kildetype == "oppgaveregister_skjema":
            eier = raa.get("eier") or {}
            orgnr = str(eier.get("organisasjonsnummer")).zfill(9) if eier.get("organisasjonsnummer") else None
            navn = eier.get("etatsnavn")
            ekstra = {"kildefelt": "eier.organisasjonsnummer / eier.etatsnavn"}
        elif kildetype == "altinn_ressurs":
            ca = raa.get("hasCompetentAuthority") or {}
            orgnr = ca.get("organization")
            navn = ((ca.get("name") or {}).get("nb")) or ((ca.get("name") or {}).get("nn"))
            ekstra = {"orgkode": ca.get("orgcode"),
                      "kildefelt": "hasCompetentAuthority.organization / .name.nb / .orgcode"}
        elif kildetype == "altinn_skjemaoversikt":
            slug = r["ekstern_id"].strip("/").split("/")[1]
            et = etater.get(slug) or {}
            orgnr, navn = et.get("orgnr"), et.get("navn")
            ekstra = {"slug": slug, "orgkode": et.get("orgkode"),
                      "kildefelt": "ekstern_id (etatsslug) -> Altinns indeksside (navn, orgkode) -> altinn-orgs.json (orgnr)"}
        navn = navn.replace("\u00ad", "") if navn else navn  # myk bindestrek i Altinns navn
        navn_kand = [n for n in [navn] if n]
        if navn and "(" in navn:
            navn_kand.append(re.sub(r"\s*\(.*?\)", "", navn))
        slug = ekstra.get("slug")
        orgkode = ekstra.get("orgkode")
        if orgkode in IKKE_AKTOR_ORGKODER:
            treff = {"aktor_id": None, "aktor_navn": None, "metode": "ikke_aktor", "gjeldende_aktor_id": None,
                     "gjeldende_aktor_navn": None, "etterfolgerkjede": [], "merknad": IKKE_AKTOR_ORGKODER[orgkode],
                     "kandidater": []}
        elif slug in KLASSESLUGGER:
            treff = katalog.finn(orgnr, navn_kand, bare_orgnr=True)
            if treff["aktor_id"]:
                treff["merknad"] = "; ".join(x for x in [treff["merknad"], KLASSESLUGGER[slug]] if x)
            else:
                treff = {"aktor_id": None, "aktor_navn": None, "metode": "klasse", "gjeldende_aktor_id": None,
                         "gjeldende_aktor_navn": None, "etterfolgerkjede": [], "merknad": KLASSESLUGGER[slug],
                         "kandidater": []}
        else:
            treff = katalog.finn(orgnr, navn_kand, slug=slug)
            if orgkode in ORGKODE_MERKNADER:
                treff["merknad"] = "; ".join(x for x in [treff["merknad"], ORGKODE_MERKNADER[orgkode]] if x)
        ut.append({"ekstern_id": r["ekstern_id"], "ekstern_kilde_id": r["id"], "handling_ider": r["handling_ider"],
                   "organisasjonsnummer": orgnr, "navn": navn, **ekstra, **treff})
    return ut


def mangler_for(kildetype: str, eiere, katalog: Katalog, eksterne: bool, app: str):
    grupper = defaultdict(list)
    for e in eiere:
        if e["aktor_id"] is None:
            nokkel = (e.get("organisasjonsnummer"), e.get("navn"), e.get("orgkode"), e.get("slug"), e["metode"], e["merknad"])
            grupper[nokkel].append(e["ekstern_id"])
    ut = []
    for (orgnr, navn, orgkode, slug, metode, merknad), ider in sorted(grupper.items(), key=lambda x: (-len(x[1]), str(x[0]))):
        post = {"organisasjonsnummer": orgnr, "navn": navn, "orgkode": orgkode, "slug": slug,
                "metode": metode, "merknad": merknad, "antall_skjema": len(ider), "eksempler": ider[:5], "skjema": ider,
                "enhetsregisteret": None, "forvaltningsdatabasen": None, "forslag": None}
        sokenavn = navn or (slug.replace("-", " ") if slug else None)
        if eksterne and metode not in ("klasse", "ikke_aktor"):
            post["enhetsregisteret"] = slaa_opp_brreg(orgnr, sokenavn)
            post["forvaltningsdatabasen"] = slaa_opp_fdb(app, (post["enhetsregisteret"] or {}).get("navn") or sokenavn)
        post["forslag"] = foreslaa(post, katalog)
        ut.append(post)
    return ut


def slaa_opp_brreg(orgnr: str | None, navn: str | None):
    if orgnr:
        for type_ in ("enheter", "underenheter"):
            status, d = hent(f"https://data.brreg.no/enhetsregisteret/api/{type_}/{orgnr}")
            if status == 200 and d:
                return {"type": type_, "orgnr": d.get("organisasjonsnummer"), "navn": d.get("navn"),
                        "organisasjonsform": (d.get("organisasjonsform") or {}).get("kode"),
                        "overordnet_enhet": d.get("overordnetEnhet") or d.get("overordnetEnhetOrganisasjonsnummer"),
                        "slettet": d.get("slettedato"), "hjemmeside": d.get("hjemmeside"),
                        "lenke": f"https://data.brreg.no/enhetsregisteret/oppslag/{type_}/{orgnr}"}
        return {"type": None, "orgnr": orgnr, "navn": None, "merknad": "ikke funnet i Enhetsregisteret"}
    if navn:
        status, d = hent("https://data.brreg.no/enhetsregisteret/api/enheter?" +
                         urllib.parse.urlencode({"navn": navn, "size": 3}))
        enh = ((d or {}).get("_embedded") or {}).get("enheter") or []
        return {"type": "navnesok", "treff": [{"orgnr": x.get("organisasjonsnummer"), "navn": x.get("navn"),
                                                "organisasjonsform": (x.get("organisasjonsform") or {}).get("kode"),
                                                "overordnet_enhet": x.get("overordnetEnhet")} for x in enh]}
    return None


def slaa_opp_fdb(app: str, navn: str | None):
    if not navn:
        return None
    status, d = hent(f"{app}/api/eksterne/forvaltningsdatabasen/sok?" + urllib.parse.urlencode({"navn": navn}),
                     headers={"X-Bruker-Id": BRUKER_ID})
    if status != 200 or not d:
        return {"feil": status}
    return {"sokt_navn": navn, "treff": [{k: x.get(k) for k in ("id", "navn", "etablert", "nedlagt", "aktiv", "eksakt", "lenke")}
                                          for x in (d.get("data") or [])[:5]],
            "sitering": d.get("sitering")}


# Johann-/juristavgjørelser er ikke tatt her. Forslagene er maskinelle og skal vurderes.
def foreslaa(post: dict, katalog: Katalog):
    if post["metode"] in ("klasse", "ikke_aktor"):
        return {"type": post["metode"], "begrunnelse": post["merknad"]}
    br = post.get("enhetsregisteret") or {}
    fdb = post.get("forvaltningsdatabasen") or {}
    # Et treff i Enhetsregisteret eller Forvaltningsdatabasen som finnes i katalogen, tyder på at aktøren finnes under
    # et annet navn (omdøping, fusjon). Identiteten avgjøres av vedtaket (CLAUDE.md §24), så dette er et forslag.
    for t in fdb.get("treff") or []:
        hit = katalog.paa_navn.get(navnenokkel(t.get("navn")))
        if hit:
            ids = sorted(hit)
            return {"type": "trolig_eksisterende_aktor", "aktor_ider": ids,
                    "aktor_navn": [katalog.aktorer[i]["navn"] for i in ids],
                    "begrunnelse": f"Forvaltningsdatabasen ga «{t.get('navn')}» (enhet {t.get('id')}, "
                                   f"{'aktiv' if t.get('aktiv') else 'ikke aktiv'}), som er i katalogen. "
                                   "Identiteten avgjøres av vedtaket (CLAUDE.md §24)"}
    # Navnesøket i Enhetsregisteret er løst; et treff teller bare når det ene navnet inneholder det andre.
    sokt = navnenokkel(post["navn"] or (post["slug"] or "").replace("-", " "))
    for t in [br] + (br.get("treff") or []):
        tn = navnenokkel(t.get("navn"))
        if (t.get("orgnr") and t["orgnr"] in katalog.paa_orgnr and t["orgnr"] != post["organisasjonsnummer"]
                and sokt and tn and (sokt in tn or tn in sokt)):
            ids = sorted(katalog.paa_orgnr[t["orgnr"]])
            return {"type": "trolig_eksisterende_aktor", "aktor_ider": ids,
                    "aktor_navn": [katalog.aktorer[i]["navn"] for i in ids],
                    "begrunnelse": f"Navnesøk i Enhetsregisteret ga {t.get('navn')} ({t['orgnr']}), som er i katalogen"}
    if br.get("overordnet_enhet") and br["overordnet_enhet"] in katalog.paa_orgnr:
        ids = sorted(katalog.paa_orgnr[br["overordnet_enhet"]])
        return {"type": "del_av_eksisterende_aktor", "aktor_ider": ids,
                "aktor_navn": [katalog.aktorer[i]["navn"] for i in ids],
                "begrunnelse": f"Overordnet enhet i Enhetsregisteret ({br['overordnet_enhet']}) er i katalogen"}
    form = br.get("organisasjonsform")
    if form in ("IKS", "SF", "AS", "ASA", "KF", "FKF", "STI", "FLI", "SA"):
        return {"type": "ny_aktor_vurderes", "begrunnelse": f"Egen juridisk person ({form}); må vurderes om den er en "
                                                           "offentlig aktør i katalogens forstand"}
    if any(t.get("aktiv") for t in fdb.get("treff") or []):
        return {"type": "ny_aktor_vurderes", "begrunnelse": "Finnes som aktiv enhet i Forvaltningsdatabasen"}
    return {"type": "uavklart", "begrunnelse": "Ingen sikker kobling; må vurderes manuelt"}


# ---------------------------------------------------------------------------------------------------------
# Rettskildekorpuset
# ---------------------------------------------------------------------------------------------------------

class Korpus:
    def __init__(self):
        rader = sql_json('select "Id" as id, eli, kildetype, tittel, kortnavn, status, entitetsstatus, ikraft_status from rettskilder '
                         "where eli is not null and doctype = 'act' and entitetsstatus in ('gjeldende', 'erstattet')")
        self.paa_eli = {}
        for r in sorted(rader, key=lambda r: r["entitetsstatus"] != "gjeldende"):
            self.paa_eli.setdefault(r["eli"], r)
        self.kortnavn = defaultdict(set)
        self.titler = defaultdict(set)
        for r in self.paa_eli.values():
            for del_ in (r["kortnavn"] or "").split(" – "):
                k = tekstnokkel(del_)
                if k:
                    self.kortnavn[k].add(r["eli"])
            for parentes in re.findall(r"\(([^()]*)\)\s*$", r["tittel"] or ""):
                for del_ in re.split(r"\s+[-–]\s+|\s*,\s*|\s+og\s+", parentes):
                    k = tekstnokkel(del_)
                    if len(k) > 3:
                        self.kortnavn[k].add(r["eli"])
            t = tekstnokkel(re.sub(r"\s*\([^()]*\)\s*$", "", r["tittel"] or ""))
            if len(t) >= 15:
                self.titler[t].add(r["eli"])
        self.tittel_etter_start = defaultdict(list)
        for t in self.titler:
            self.tittel_etter_start[" ".join(t.split()[:3])].append(t)
        for v in self.tittel_etter_start.values():
            v.sort(key=len, reverse=True)
        self._noder = {}

    def velg(self, elier: set[str]):
        """Velger én ELI blant flere: foretrekk gjeldende og ikke opphevet. Returnerer (eli|None, kandidater)."""
        if len(elier) == 1:
            return next(iter(elier)), []
        # Snevres inn trinnvis, og bare når trinnet lar minst én stå igjen: gjeldende versjon, ikke opphevet,
        # i kraft (ikraft_status ja/delvis), lov framfor forskrift. Står flere igjen, er referansen tvetydig.
        gjenv = sorted(elier)
        for filter_ in (lambda e: self.paa_eli[e]["entitetsstatus"] == "gjeldende",
                        lambda e: self.paa_eli[e]["status"] == "Gjeldende",
                        lambda e: self.paa_eli[e]["ikraft_status"] in ("ja", "delvis"),
                        lambda e: "/eli/lov/" in e):
            smalere = [e for e in gjenv if filter_(e)]
            if smalere:
                gjenv = smalere
            if len(gjenv) == 1:
                return gjenv[0], sorted(elier)
        return None, sorted(elier)

    def last_noder(self, elier):
        mangler = [self.paa_eli[e]["id"] for e in elier if e in self.paa_eli and self.paa_eli[e]["id"] not in self._noder]
        for i in range(0, len(mangler), 200):
            bit = mangler[i:i + 200]
            liste = ",".join(f"'{x}'" for x in bit)
            for x in bit:
                self._noder[x] = {"paragraf": {}, "kapittel": {}, "ledd": {}, "rekke": []}
            for n in sql_json('select "Id" as id, rettskilde_id as rid, parent_node_id as forelder, node_type as type, '
                              "nummer, eid, sorteringsrekkefolge as sort from rettskilde_noder "
                              f"where rettskilde_id in ({liste}) and node_type in ('paragraf','kapittel','underinndeling','ledd') "
                              "and entitetsstatus = 'gjeldende' order by sorteringsrekkefolge"):
                d = self._noder[n["rid"]]
                if n["type"] == "paragraf":
                    k = paragrafnokkel(n["nummer"] or n["eid"].rsplit("/", 1)[-1])
                    d["paragraf"].setdefault(k, n)
                    d["rekke"].append(n)
                elif n["type"] == "ledd":
                    d["ledd"][(n["forelder"], (n["nummer"] or "").strip())] = n
                else:
                    k = (n["nummer"] or "").replace(" ", "").lower()
                    gammel = d["kapittel"].get(k)
                    if gammel is None or (gammel["type"] != "kapittel" and (n["type"] == "kapittel" or
                                                                             n["eid"].count("/") < gammel["eid"].count("/"))):
                        d["kapittel"][k] = n

    def noder(self, eli):
        return self._noder.get(self.paa_eli[eli]["id"]) if eli in self.paa_eli else None


def paragrafnokkel(s: str) -> str:
    return re.sub(r"[\s§]", "", s or "").lower().rstrip(".")


DATOKODE = re.compile(r"\b(LOV|FOR)-(\d{4})-(\d{2})-(\d{2})(?:-(\d+))?(?:-§\s*([0-9a-zA-Z-]+))?")
LOVDATA_URL = re.compile(r"https?://(?:www\.)?lovdata\.no/[^\s\"'<>]*", re.I)
ORDENSTALL = {"første": "1", "annen": "2", "annet": "2", "andre": "2", "tredje": "3", "fjerde": "4", "femte": "5",
              "sjette": "6", "sjuende": "7", "syvende": "7", "åttende": "8", "niende": "9", "tiende": "10"}


def eli_fra_datokode(m) -> str:
    seg = "lov" if m.group(1) == "LOV" else "forskrift"
    lop = f"/{m.group(5)}" if m.group(5) else ""
    return f"https://lovdata.no/eli/{seg}/{m.group(2)}/{m.group(3)}/{m.group(4)}{lop}/nor"


def eli_fra_url(url: str):
    """Lovdata-URL -> (eli|None, henvisning fra stien eller fragmentet)."""
    u = urllib.parse.unquote(url)
    m = re.search(r"/(lov|forskrift|LTI/lov|LTI/forskrift|NL/lov|SF/forskrift|eli/lov|eli/forskrift)[/-]"
                  r"(\d{4})[-/](\d{2})[-/](\d{2})(?:[-/](\d+))?(?![\d])", u, re.I)
    if not m:
        return None, None
    seg = "lov" if m.group(1).lower().endswith("lov") else "forskrift"
    lop = f"/{m.group(5)}" if m.group(5) else ""
    eli = f"https://lovdata.no/eli/{seg}/{m.group(2)}/{m.group(3)}/{m.group(4)}{lop}/nor"
    rest = u[m.end():]
    henv = None
    # Lovdatas ankre «#KAPITTEL_n» er løpenumre i dokumentet, ikke kapittelnumre, og tolkes derfor ikke.
    mp = re.search(r"§\s*([0-9]+[a-zA-Z]?(?:-[0-9]+[a-zA-Z]?)*)", rest)
    if mp:
        henv = "§ " + mp.group(1)
    return eli, henv


def tolk_henvisning(tekst: str | None):
    """Fritekst-henvisning -> liste med mål: ("paragraf", nr, [ledd]) | ("spenn", fra, til) | ("kapittel", nr).

    Tolker bare §-tegn, kapittel og ledd. Stopper ved «jf.», forordninger og direktiver (de viser til andre kilder).
    """
    if not tekst:
        return []
    t = tekst.lower().replace("–", "-").replace("\u00a0", " ")
    t = re.split(r"\bjf\.?|\bjfr\.?|\bforordning|\bdirektiv|\bartikkel", t)[0]
    maal = []
    for m in re.finditer(r"\bkap(?:ittel|\.|\b)\s*([0-9]+\s?[a-z]?\b|[ivxlc]+\b)", t):
        maal.append(("kapittel", m.group(1).replace(" ", "")))
    t = re.sub(r"\bdel\s+[ivxlc]+\b", " ", t)
    t = re.sub(r"\bkap(?:ittel|\.|\b)\s*([0-9]+\s?[a-z]?\b|[ivxlc]+\b)", " ", t)
    bare_tall = re.fullmatch(r"\s*\d+[a-z]?(?:-\d+[a-z]?)*(?:\s*(?:,|og)\s*\d+[a-z]?(?:-\d+[a-z]?)*)*\s*", t)
    if "§" not in t and not bare_tall:
        return maal
    start = t.index("§") if "§" in t else 0
    t = t[start:]
    ORD = "|".join(ORDENSTALL)
    token = re.compile(
        r"(?P<ledd_ord>(?:" + ORD + r")(?:\s*(?:,|og|eller)\s*(?:" + ORD + r"))*\s+ledd)"
        r"|(?P<ledd_num>(\d+)\s*\.?\s*-?\s*ledd)"
        r"|(?P<ledd_par>\((\d+)\))"
        r"|(?P<hopp>(?:nr\.?|bokstav|punkt|pkt\.?|setning)\s*[0-9a-z]+|(?:første|annen|andre|tredje|fjerde|femte)\s+(?:setning|punktum))"
        r"|(?P<til>\btil(?:\s+og\s+med)?\b|\s-\s)"
        r"|(?P<num>\d+[a-z]?(?:[-.]\d+[a-z]?)*)")
    siste = None
    spenn_venter = False
    for m in token.finditer(t):
        if m.group("ledd_ord") or m.group("ledd_num") or m.group("ledd_par"):
            if siste is not None and maal and maal[-1][0] == "paragraf":
                if m.group("ledd_ord"):
                    maal[-1][2].extend(ORDENSTALL[o] for o in re.findall(ORD, m.group("ledd_ord")))
                else:
                    maal[-1][2].append(m.group(3) or m.group(5))
            continue
        if m.group("hopp"):
            continue
        if m.group("til"):
            spenn_venter = siste is not None
            continue
        nr = m.group("num")
        if spenn_venter and siste is not None:
            if maal and maal[-1][0] == "paragraf" and maal[-1][1] == siste:
                maal.pop()
            maal.append(("spenn", siste, nr))
            spenn_venter = False
            siste = None
            continue
        maal.append(("paragraf", nr, []))
        siste = nr
    return maal


def los(korpus: Korpus, eli: str | None, henvisning_maal):
    """Bekrefter mål mot noder i korpuset. Returnerer (noder, uløste)."""
    if not eli or eli not in korpus.paa_eli:
        return [], [m for m in henvisning_maal]
    d = korpus.noder(eli)
    noder, ulost = [], []
    for maal in henvisning_maal:
        if maal[0] == "kapittel":
            n = d["kapittel"].get(maal[1])
            if n:
                noder.append(("kapittel", n))
            else:
                ulost.append(maal)
        elif maal[0] == "paragraf":
            nr = paragrafnokkel(maal[1])
            n = d["paragraf"].get(nr)
            if n is None:
                # «1-6» kan være et spenn i en lov uten kapittelnummererte paragrafer.
                deler = nr.split("-")
                if len(deler) == 2 and deler[0] in d["paragraf"] and deler[1] in d["paragraf"]:
                    noder.extend(spenn(d, deler[0], deler[1]))
                else:
                    ulost.append(maal)
                continue
            if maal[2]:
                for ledd in maal[2]:
                    ln = d["ledd"].get((n["id"], ledd))
                    if ln:
                        noder.append(("ledd", ln))
                    else:
                        noder.append(("paragraf", n))
                        ulost.append(("ledd", maal[1], ledd))
            else:
                noder.append(("paragraf", n))
        elif maal[0] == "spenn":
            a, b = paragrafnokkel(maal[1]), paragrafnokkel(maal[2])
            if a in d["paragraf"] and b in d["paragraf"]:
                noder.extend(spenn(d, a, b))
            else:
                ulost.append(maal)
    sett, unike = set(), []
    for niv, n in noder:
        if n["id"] not in sett:
            sett.add(n["id"])
            unike.append((niv, n))
    return unike, ulost


def spenn(d, a, b):
    rekke = d["rekke"]
    ia = next(i for i, n in enumerate(rekke) if paragrafnokkel(n["nummer"] or "") == a)
    ib = next(i for i, n in enumerate(rekke) if paragrafnokkel(n["nummer"] or "") == b)
    if ib < ia or ib - ia > 60:
        return []
    return [("paragraf", n) for n in rekke[ia:ib + 1]]


NIVAAER = ["ledd", "paragraf", "kapittel", "dokument", "ikke_i_korpus", "ikke_tolket"]


def lag_ref(korpus, ekstern_id, felt, raatekst, eli, metode, maal, kandidater=None, henvisning=None):
    noder, ulost = los(korpus, eli, maal) if eli else ([], maal)
    struktur = None
    if eli and eli in korpus.paa_eli:
        rk = korpus.paa_eli[eli]
        d = korpus.noder(eli)
        struktur = bool(d and (d["paragraf"] or d["kapittel"]))
        nivaa = "ledd" if any(n[0] == "ledd" for n in noder) else "paragraf" if any(n[0] == "paragraf" for n in noder) \
            else "kapittel" if noder else "dokument"
    elif eli:
        rk, nivaa = None, "ikke_i_korpus"
    else:
        rk, nivaa = None, "ikke_tolket"
    return {"ekstern_id": ekstern_id, "kildefelt": felt, "raatekst": raatekst, "henvisning": henvisning,
            "eli": eli, "rettskilde_id": rk["id"] if rk else None, "rettskilde_tittel": rk["tittel"] if rk else None,
            "rettskilde_status": rk["status"] if rk else None,
            "rettskilde_entitetsstatus": rk["entitetsstatus"] if rk else None,
            "rettskilde_har_struktur": struktur,
            "noder": [{"eid": n["eid"], "node_id": n["id"], "nivaa": niv} for niv, n in noder],
            "nivaa": nivaa, "metode": metode, "uloste_deler": [list(u) for u in ulost],
            "kandidater": kandidater or []}


# ---------------------------------------------------------------------------------------------------------
# Lovreferanser per kilde
# ---------------------------------------------------------------------------------------------------------

def refs_oppgaveregister(rader, korpus: Korpus):
    raa_refs = []
    for r in rader:
        for i, lh in enumerate(r["raa"].get("lovhjemler") or []):
            raa_refs.append((r["ekstern_id"], f"lovhjemler[{i}]", lh))
            for j, f in enumerate(lh.get("forskrifter") or []):
                raa_refs.append((r["ekstern_id"], f"lovhjemler[{i}].forskrifter[{j}]", f))
    elier = set()
    tolket = []
    for eid, felt, x in raa_refs:
        henv = x.get("henvisning")
        dato = x.get("dato")
        m = DATOKODE.match(dato or "")
        eli = eli_fra_datokode(m) if m else None
        metode = "datokode" if eli else None
        maal = []
        ekstra = []
        if henv:
            # URL-er og datokoder i henvisningen peker til et eget dokument.
            rest = henv
            for u in LOVDATA_URL.findall(henv):
                ueli, uhenv = eli_fra_url(u)
                rest = rest.replace(u, " ")
                if ueli and ueli != eli:
                    ekstra.append((ueli, "lovdata_url_i_henvisning", tolk_henvisning(uhenv), u))
                elif ueli:
                    maal += tolk_henvisning(uhenv)
            for dm in DATOKODE.finditer(henv):
                rest = rest.replace(dm.group(0), " ")
                deli = eli_fra_datokode(dm)
                dmaal = [("paragraf", dm.group(6), [])] if dm.group(6) else []
                if deli != eli:
                    ekstra.append((deli, "datokode_i_henvisning", dmaal, dm.group(0)))
                else:
                    maal += dmaal
            maal += tolk_henvisning(rest)
        if not eli and x.get("tittel"):
            eli, kand = finn_paa_tittel(korpus, x["tittel"])
            metode = "tittel" if eli else None
        tolket.append((eid, felt, f"{x.get('dato') or ''} {x.get('tittel') or ''} | {henv or ''}".strip(), eli, metode, maal, henv))
        for ueli, umetode, umaal, utekst in ekstra:
            tolket.append((eid, felt + ".henvisning", utekst, ueli, umetode, umaal, henv))
        elier.update(e for e in [eli] + [e[0] for e in ekstra] if e)
    korpus.last_noder(elier)
    return [lag_ref(korpus, eid, felt, raa, eli, metode or "ingen", maal, henvisning=henv)
            for eid, felt, raa, eli, metode, maal, henv in tolket]


def finn_paa_tittel(korpus: Korpus, tittel: str):
    k = tekstnokkel(re.sub(r"\s*\([^()]*\)\s*$", "", tittel))
    if k in korpus.titler:
        return korpus.velg(korpus.titler[k])
    return None, []


KORTTITTEL = re.compile(
    r"(?<![\wæøå-])((?:[a-zæøå]+-\s+(?:og|eller)\s+)?[a-zæøå][a-zæøå-]*?(?:loven|lova|lovens|lovas|forskriften|forskrifta|forskriftens))(?![\wæøå])",
    re.I)
GENERISKE = {"loven", "lova", "forskriften", "forskrifta", "særloven", "særlova", "kongeloven"}
HENVISNING_ETTER = re.compile(r"^\s*,?\s*((?:§§?\s*[0-9][^.;:()\n]*?|kap(?:ittel|\.)\s*[0-9a-z]+[^.;:()\n]*?))(?=$|[.;:()\n]|\s+(?:og|eller)\s+[a-zæøå]+(?:loven|lova)|\s+(?:som|der|når|for|om)\b)", re.I)
HENVISNING_FOER = re.compile(r"((?:§§?\s*[0-9][^.;:()\n]{0,40}?|kap(?:ittel|\.)\s*[0-9a-z]+))\s+(?:i|etter|jf\.?)\s*$", re.I)


def korttittel_til_eli(korpus: Korpus, ord_: str):
    k = ord_.lower()
    k = re.sub(r"lovens$", "loven", k)
    k = re.sub(r"lovas$", "lova", k)
    k = re.sub(r"forskriftens$", "forskriften", k)
    kandidater = [k]
    if k.endswith("lova"):
        kandidater.append(k[:-4] + "loven")
    elif k.endswith("loven"):
        kandidater.append(k[:-5] + "lova")
    if k.endswith("forskrifta"):
        kandidater.append(k[:-10] + "forskriften")
    elif k.endswith("forskriften"):
        kandidater.append(k[:-11] + "forskrifta")
    for kk in kandidater:
        kk = re.sub(r"\s+", " ", kk)
        if kk in korpus.kortnavn:
            return korpus.velg(korpus.kortnavn[kk])
    return None, []


def finn_fritekst(korpus: Korpus, tekst: str, lenker=()):
    """Finner kandidater til lovreferanser i fritekst og lenker: liste med (eli|None, metode, mål, råtekst, kandidater)."""
    # Skrapet tekst mangler ofte mellomrom mellom avsnitt («forsikringsdistribusjonFinanstilsynsloven»).
    tekst = re.sub(r"([a-zæøå.)])([A-ZÆØÅ][a-zæøå])", r"\1 \2", tekst)
    funn = []
    for tekst_, url in lenker:
        for u in LOVDATA_URL.findall(url or ""):
            eli, henv = eli_fra_url(u)
            if eli:
                funn.append((eli, "lovdata_url", tolk_henvisning(henv), f"{tekst_} <{u}>", []))
            else:
                funn.append((None, "lovdata_url_ukjent_form", [], f"{tekst_} <{u}>", []))
    for m in DATOKODE.finditer(tekst):
        maal = [("paragraf", m.group(6), [])] if m.group(6) else []
        funn.append((eli_fra_datokode(m), "datokode", maal, m.group(0), []))
    lav = tekst.lower().replace("\u00a0", " ")
    for m in re.finditer(r"\b(lov|forskrift)\s+(om|til|for|med)\b", lav):
        start = " ".join(re.sub(r"\s+", " ", lav[m.start():m.start() + 200]).split()[:3])
        for t in korpus.tittel_etter_start.get(start, []):
            seg = re.sub(r"\s+", " ", lav[m.start():m.start() + len(t) + 40])
            if seg.startswith(t) and (len(seg) == len(t) or not seg[len(t)].isalnum()):
                eli, kand = korpus.velg(korpus.titler[t])
                funn.append((eli, "tittel" if eli else "tittel_tvetydig", [], tekst[m.start():m.start() + len(t)], kand))
                break
    for m in KORTTITTEL.finditer(tekst):
        ord_ = re.sub(r"\s+", " ", m.group(1))
        if ord_.lower() in GENERISKE:
            continue
        eli, kand = korttittel_til_eli(korpus, ord_)
        if not eli and not kand:
            # Flerordstitler som «psykisk helsevernloven»: prøv med ordet foran.
            mf = re.search(r"([a-zæøåA-ZÆØÅ]+)\s+$", tekst[max(0, m.start() - 40):m.start()])
            if mf:
                eli, kand = korttittel_til_eli(korpus, f"{mf.group(1)} {ord_}")
        etter = HENVISNING_ETTER.match(tekst[m.end():m.end() + 120])
        foer = HENVISNING_FOER.search(tekst[max(0, m.start() - 80):m.start()])
        henv = (etter.group(1) if etter else None) or (foer.group(1) if foer else None)
        raa = (foer.group(0) if foer and not etter else "") + tekst[m.start():m.end()] + (etter.group(0) if etter else "")
        funn.append((eli, "korttittel" if eli else ("korttittel_tvetydig" if kand else "korttittel_ukjent"),
                     tolk_henvisning(henv), raa.strip(), kand))
    return funn


def bygg_fritekst(korpus: Korpus, ekstern_id: str, felt: str, funn):
    """Én post per (skjema, dokument); mål og råtekst slås sammen. Uløste funn blir egne poster."""
    per_eli = {}
    ut = []
    for eli, metode, maal, raa, kand in funn:
        if eli is None:
            ut.append(lag_ref(korpus, ekstern_id, felt, raa, None, metode, maal, kand))
            continue
        p = per_eli.setdefault(eli, {"metoder": [], "maal": [], "raa": [], "kand": []})
        if metode not in p["metoder"]:
            p["metoder"].append(metode)
        p["maal"] += maal
        if raa not in p["raa"]:
            p["raa"].append(raa)
        p["kand"] += [k for k in kand if k not in p["kand"]]
    for eli, p in per_eli.items():
        ut.append(lag_ref(korpus, ekstern_id, felt, " ¦ ".join(p["raa"]), eli, "+".join(p["metoder"]), p["maal"], p["kand"]))
    return ut


def refs_fritekst_alle(korpus: Korpus, poster):
    """poster: liste med (ekstern_id, felt, tekst, lenker). Laster noder én gang for alle dokumentene."""
    funn = [(eid, felt, finn_fritekst(korpus, tekst, lenker)) for eid, felt, tekst, lenker in poster]
    korpus.last_noder({f[0] for _, _, ff in funn for f in ff if f[0]})
    ut = []
    for eid, felt, ff in funn:
        ut += bygg_fritekst(korpus, eid, felt, ff)
    return ut


def refs_ressurs(rader, korpus):
    ut = []
    for r in rader:
        raa = r["raa"]
        deler = []
        for felt in ("title", "description", "rightDescription"):
            v = raa.get(felt) or {}
            tekst = v.get("nb") or v.get("nn") if isinstance(v, dict) else None
            if tekst:
                deler.append((felt + ".nb", tekst))
        felt = "+".join(f for f, _ in deler)
        ut.append((r["ekstern_id"], felt or "title.nb", "\n".join(t for _, t in deler), ()))
    return refs_fritekst_alle(korpus, ut)


def refs_skjemaoversikt(rader, korpus):
    ut = []
    for r in rader:
        raa = r["raa"]
        tekst = "\n".join([raa.get("tjeneste") or ""] + [f"{s.get('overskrift')}\n{s.get('innhold')}" for s in raa.get("seksjoner") or []])
        lenker = [(lk.get("tekst"), lk.get("url")) for lk in raa.get("lenker") or []]
        ut.append((r["ekstern_id"], "tjeneste+seksjoner[].innhold+lenker[].url", tekst, lenker))
    return refs_fritekst_alle(korpus, ut)


# ---------------------------------------------------------------------------------------------------------
# Overlapp mellom kildene
# ---------------------------------------------------------------------------------------------------------

# Skjemakoder: store bokstaver + bindestrek + tall (RF-1234, KRT-1119, NF-1051, SLF-910), og noen etaters egne former
# med mellomrom eller blandede bokstaver (Helfo 05-10.09, NAV 10-07.12, Mdir-009).
SKJEMAKODE = re.compile(r"(?<![\w-])([A-ZÆØÅ]{2,5}|Helfo|Mdir|Ldir|Sdir)(?:-| (?=\d{2}-\d{2}))(\d{2,5}(?:[.-]\d{2,3})*[A-Z]?)(?![\w])")
IKKE_SKJEMAKODE = {"EU", "EØS", "EF", "EØF", "ISO", "NS", "LOV", "FOR", "EN", "IEC", "CSR", "EASA", "CRR", "CRD", "IFRS", "COVID"}


def skjemakoder(tekst: str | None):
    if not tekst:
        return set()
    return {f"{m.group(1).upper()}-{m.group(2).upper()}" for m in SKJEMAKODE.finditer(tekst)
            if m.group(1).upper() not in IKKE_SKJEMAKODE}


def urlnokkel(u: str | None):
    if not u:
        return None
    u = urllib.parse.unquote(u.strip()).lower()
    m = re.match(r"https?://([a-z0-9-]+)\.apps\.altinn\.no/([a-z0-9-]+)/([a-z0-9-]+)", u)
    if m:
        return f"app:{m.group(2)}/{m.group(3)}"
    m = re.search(r"altinn\.no/(?:(?:nb|nn|no|en)/)?skjemaoversikt/([a-z0-9-]+)/([a-z0-9-]+)", u)
    if m:
        return f"skjemaoversikt:{m.group(1)}/{m.group(2)}"
    return None


def tittelnokkel(s: str | None):
    if not s:
        return None
    s = SKJEMAKODE.sub(" ", s)  # parentesene beholdes: «(søker)» og «(ektefelle)» er ulike skjema
    k = navnenokkel(s)
    return k if len(k) >= 12 else None


def nokler_for(kildetype, r):
    raa = r["raa"]
    koder, urler, tittel = set(), set(), None
    if kildetype == "oppgaveregister_skjema":
        koder = skjemakoder(raa.get("nummer"))
        urler = {urlnokkel(u) for u in raa.get("nettadresser") or []}
        tittel = raa.get("navn")
    elif kildetype == "altinn_ressurs":
        tittel = (raa.get("title") or {}).get("nb")
        koder = skjemakoder(tittel)
        for ref in raa.get("resourceReferences") or []:
            if ref.get("referenceType") == "ApplicationId" and ref.get("reference"):
                urler.add("app:" + ref["reference"].lower())
    elif kildetype == "altinn_skjemaoversikt":
        tittel = raa.get("tjeneste")
        koder = skjemakoder(tittel)
        urler = {urlnokkel("https://info.altinn.no" + r["ekstern_id"])} | {urlnokkel(lk.get("url")) for lk in raa.get("lenker") or []}
    elif kildetype == "statsforvalter_tjeneste":
        tittel = raa.get("tjenestenavn")
        koder = skjemakoder(tittel)
        urler = {urlnokkel(raa.get("url")), urlnokkel(r["ekstern_id"])}
    urler.discard(None)
    return koder, urler, tittel


def overlapp(alle_rader: dict, eiere_per_kilde: dict):
    """Finner skjema som finnes i flere kilder. Returnerer kildetype -> liste med par."""
    indeks = {"kode": defaultdict(set), "url": defaultdict(set), "tittel": defaultdict(set)}
    titler, koder_per = {}, {}
    for kt, rader in alle_rader.items():
        for r in rader:
            koder, urler, tittel = nokler_for(kt, r)
            titler[(kt, r["ekstern_id"])] = tittel
            koder_per[(kt, r["ekstern_id"])] = koder
            for k in koder:
                indeks["kode"][k].add((kt, r["ekstern_id"]))
            for u in urler:
                indeks["url"][u].add((kt, r["ekstern_id"]))
            tk = tittelnokkel(tittel)
            if tk:
                indeks["tittel"][tk].add((kt, r["ekstern_id"]))
    aktor = {}
    for kt, eiere in eiere_per_kilde.items():
        for e in eiere:
            aktor[(kt, e["ekstern_id"])] = e["gjeldende_aktor_id"] or e["aktor_id"]
    par = defaultdict(lambda: {"metoder": set(), "nokler": set()})
    for metode, idx in indeks.items():
        for nokkel, medlemmer in idx.items():
            kilder = {m[0] for m in medlemmer}
            if len(kilder) < 2:
                continue
            # En kode eller tittel som går igjen mange ganger i samme kilde er ikke et skjemaidentitetsmerke.
            per_kilde = Counter(m[0] for m in medlemmer)
            if metode != "url" and max(per_kilde.values()) > 3:
                continue
            ml = sorted(medlemmer)
            for i, a in enumerate(ml):
                for b in ml[i + 1:]:
                    if a[0] == b[0]:
                        continue
                    p = par[(a, b)]
                    p["metoder"].add(metode)
                    p["nokler"].add(nokkel)
    ut = defaultdict(list)
    for (a, b), p in par.items():
        aa, ab = aktor.get(a), aktor.get(b)
        samme = None if (aa is None or ab is None) else aa == ab
        if p["metoder"] == {"tittel"} and samme is False:
            continue  # lik tittel hos ulike eiere er ikke samme skjema
        if p["metoder"] == {"tittel"} and koder_per[a] and koder_per[b] and not (koder_per[a] & koder_per[b]):
            continue  # lik tittel, men ulike skjemakoder (f.eks. RA-0335 og RA-0840): ulike varianter
        m = p["metoder"]
        if "url" in m or {"kode", "tittel"} <= m or ("kode" in m and samme is not False):
            sikkerhet = "hoy"
        elif "kode" in m or samme:
            sikkerhet = "middels"
        else:
            sikkerhet = "lav"
        for denne, annen in ((a, b), (b, a)):
            if denne[0] not in KILDER:
                continue
            ut[denne[0]].append({
                "ekstern_id": denne[1], "tittel": titler.get(denne),
                "annen_kildetype": annen[0], "annen_ekstern_id": annen[1], "annen_tittel": titler.get(annen),
                "metoder": sorted(p["metoder"]), "nokler": sorted(p["nokler"]),
                "samme_aktor": samme, "aktor_id": aktor.get(denne), "annen_aktor_id": aktor.get(annen),
                "sikkerhet": sikkerhet})
    for v in ut.values():
        v.sort(key=lambda x: (x["ekstern_id"], x["annen_kildetype"], x["annen_ekstern_id"]))
    return ut


# ---------------------------------------------------------------------------------------------------------
# Hovedløp
# ---------------------------------------------------------------------------------------------------------

SKRIPT = "data/fasit/skjema/forarbeid/lag_forarbeid_registre.py"

BESKRIVELSER = {
    "eiere.json": "Eieren av hvert skjema (én post per ekstern kilde), koblet til aktørkatalogen (virksomheter).",
    "mangler-aktor.json": "Eiere som ikke ble koblet til én aktør, med oppslag i Enhetsregisteret og Forvaltningsdatabasen og et "
                          "maskinelt forslag. Ingenting er opprettet.",
    "lovreferanser.json": "Lovreferansene som står i kilden, normalisert til ELI og eId i korpuset. Én post per bekreftet node, "
                          "eller én post uten node når bare dokumentet (eller ingenting) ble funnet.",
    "overlapp.json": "Skjema i denne kilden som også finnes i en annen kilde (Oppgaveregisteret, ressursregisteret, "
                     "skjemaoversikten eller statsforvalternes tjenester).",
}


def skriv(sti: Path, data: dict):
    """JSON med én post per linje i de store listene, slik at diffen blir lesbar."""
    sti.parent.mkdir(parents=True, exist_ok=True)
    deler = []
    for k, v in data.items():
        if isinstance(v, list) and v and isinstance(v[0], dict):
            linjer = ",\n".join("  " + json.dumps(x, ensure_ascii=False, default=str) for x in v)
            deler.append(f" {json.dumps(k)}: [\n{linjer}\n ]")
        elif isinstance(v, dict) and len(v) > 20 and all(isinstance(x, dict) for x in v.values()):
            linjer = ",\n".join(f"  {json.dumps(kk)}: " + json.dumps(x, ensure_ascii=False, default=str) for kk, x in v.items())
            deler.append(f" {json.dumps(k)}: {{\n{linjer}\n }}")
        else:
            deler.append(f" {json.dumps(k)}: " + json.dumps(v, ensure_ascii=False, default=str))
    sti.write_text("{\n" + ",\n".join(deler) + "\n}\n", encoding="utf-8", newline="\n")


def hode(kt: str, fil: str, eksterne: bool):
    return {"kildetype": kt, "generert": date.today().isoformat(), "skript": SKRIPT, "beskrivelse": BESKRIVELSER[fil],
            "formatversjon": FORMATVERSJON, "eksterne_oppslag": eksterne}


def koblingsregel(metode: str) -> str:
    """Felles koblingsregel (README i forarbeid/) ut fra den detaljerte metoden."""
    if metode.endswith(":tvetydig"):
        return "tvetydig"
    if "+etterfolger" in metode:
        return "etterfolger"
    return metode.split("+")[0]


def skjemainfo(kt: str, r: dict):
    raa = r["raa"]
    if kt == "oppgaveregister_skjema":
        url = next(iter(raa.get("nettadresser") or []), None) or \
            next((l.get("href") for l in raa.get("links") or [] if l.get("rel") == "self"), None)
        return raa.get("navn"), url, "oppgaveregisteret:" + ((raa.get("medium") or {}).get("kode") or "ukjent").lower()
    if kt == "altinn_ressurs":
        ref = next((x.get("reference") for x in raa.get("resourceReferences") or [] if x.get("referenceType") == "ApplicationId"), None)
        url = f"https://{ref.split('/')[0]}.apps.altinn.no/{ref}/" if ref and "/" in ref else None
        return (raa.get("title") or {}).get("nb") or (raa.get("title") or {}).get("nn"), url, "altinn3"
    return raa.get("tjeneste"), raa.get("url"), "altinn_skjemaoversikt"


def kortform_eid(eid: str | None, eli: str | None):
    if not eid:
        return None
    if eli and eid.startswith(eli + "/"):
        return eid[len(eli) + 1:]
    m = re.match(r"https://lovdata\.no/eli/.+?/nor/(.+)$", eid)
    return m.group(1) if m else eid


def flate_ut(refs, kilde_id: dict):
    """Én post per bekreftet node, eller én post uten node. `referanse_id` binder postene fra samme referanse."""
    teller = Counter()
    ut = []
    for r in refs:
        teller[r["ekstern_id"]] += 1
        felles = {"referanse_id": f"{r['ekstern_id']}#{teller[r['ekstern_id']]}",
                  "ekstern_kilde_id": kilde_id[r["ekstern_id"]], "ekstern_id": r["ekstern_id"], "kildefelt": r["kildefelt"],
                  "tekst": r["raatekst"], "henvisning": r["henvisning"], "eli": r["eli"]}
        etter = {"regel": r["metode"], "nivaa": r["nivaa"], "rettskilde_id": r["rettskilde_id"],
                 "rettskilde_tittel": r["rettskilde_tittel"], "rettskilde_status": r["rettskilde_status"],
                 "rettskilde_entitetsstatus": r["rettskilde_entitetsstatus"],
                 "rettskilde_har_struktur": r["rettskilde_har_struktur"], "uloste_deler": r["uloste_deler"],
                 "kandidater": r["kandidater"]}
        if r["noder"]:
            for n in r["noder"]:
                ut.append({**felles, "eid": kortform_eid(n["eid"], r["eli"]), "node_eid": n["eid"], "node_id": n["node_id"],
                           "node_nivaa": n["nivaa"], "i_korpus": True, **etter})
        else:
            ut.append({**felles, "eid": None, "node_eid": None, "node_id": None, "node_nivaa": None,
                       "i_korpus": r["rettskilde_id"] is not None, **etter})
    return ut


ARSAK = {"ingen": "ingen treff i aktørkatalogen", "tvetydig": "flere aktører passet", "klasse": "kilden peker på en klasse",
         "ikke_aktor": "ikke en aktør"}


def lag_readme(kt: str, s: dict, mangler: list, eksterne: bool) -> str:
    e, lr, ov = s["eier"], s["lovreferanser"], s["overlapp"]
    kilde = {
        "oppgaveregister_skjema": "Oppgaveregisteret (Brønnøysundregistrene), `data.brreg.no/oppgaveregisteret/api/skjema`. "
                                  "Eier: `eier.organisasjonsnummer` og `eier.etatsnavn`. Lovreferanser: `lovhjemler[]` "
                                  "(`dato` som LOV-/FOR-kode, `tittel`, fritekst i `henvisning`) og `lovhjemler[].forskrifter[]`.",
        "altinn_ressurs": "Altinns ressursregister (alle 822 er Altinn 3-apper). Eier: `hasCompetentAuthority.organization` "
                          "(orgnr), `.name.nb` og `.orgcode`. Lovreferanser: ingen egne felt, bare fritekst i `title`, "
                          "`description` og `rightDescription` (nb, ellers nn).",
        "altinn_skjemaoversikt": "Altinns skjemaoversikt (`info.altinn.no/skjemaoversikt`), skrapet. Eier: etatsslugen i "
                                 "`ekstern_id`, som slås opp på Altinns indeksside (navn og orgkode) og i `altinn-orgs.json` "
                                 "(orgnr). Lovreferanser: Lovdata-lenker i `lenker[]`, og fritekst i `tjeneste` og "
                                 "`seksjoner[].innhold` (datokoder, titler og korttitler).",
    }[kt]
    linjer = [
        f"# Forarbeid: `{kt}`", "",
        f"Formatet følger `../README.md`. Filene lages av `{SKRIPT}` med bare SELECT mot `regelide`"
        + ("." if eksterne else " (denne kjøringen var uten eksterne oppslag)."), "",
        "## Kilden", "", kilde, "",
        "## Tallene", "",
        f"- **Skjema:** {s['skjema']}.",
        f"- **Eier koblet til en aktør:** {e['koblet']} (til en gjeldende aktør etter etterfølgerkjeden: {e['koblet_gjeldende']}).",
        "  Koblingsregler: " + ", ".join(f"{k} {v}" for k, v in e["koblingsregler"].items()) + ".",
        f"- **Eiere som ikke ble koblet:** {e['manglende_eiere']} ({sum(m['antall_skjema'] for m in mangler)} skjema), "
        "se `mangler-aktor.json`.",
        f"- **Lovreferanser:** {lr['referanser']}, fordelt på nivå: " + ", ".join(f"{k} {v}" for k, v in lr["per_nivaa"].items()) + ".",
        f"  - Paragraf eller ledd: {lr['per_nivaa']['ledd'] + lr['per_nivaa']['paragraf']}.",
        f"  - Bare kapittel eller dokument: {lr['per_nivaa']['kapittel'] + lr['per_nivaa']['dokument']}.",
        f"  - Ikke treff: {lr['per_nivaa']['ikke_i_korpus'] + lr['per_nivaa']['ikke_tolket']}.",
        f"  - Henvisninger på dokumentnivå med uløste deler: {lr['dokument_med_uloste_deler']}. Av dem har "
        f"{lr['dokument_med_uloste_deler_uten_struktur']} et dokument uten struktur i korpuset (`Utkast`).",
        f"- **Skjema med minst én lovreferanse:** {lr['skjema_med_referanse']}. Beste nivå per skjema: "
        + ", ".join(f"{k} {v}" for k, v in lr["skjema_per_beste_nivaa"].items()) + ".",
        f"- **Overlapp:** {ov['par']} par, {ov['skjema_med_overlapp']} skjema. Per kilde: "
        + ", ".join(f"{k} {v}" for k, v in ov["per_annen_kilde"].items()) + ". Per sikkerhet: "
        + ", ".join(f"{k} {v}" for k, v in ov["per_sikkerhet"].items()) + ".", "",
        "## Tillegg til det felles formatet", "",
        "Disse feltene kommer i tillegg til feltene i `../README.md`:", "",
        "- `eiere.json` → `skjema[]`:",
        "  - `ekstern_id` og `handling_ider` (alle handlinger som peker på kilden);",
        "  - `eier` (`organisasjonsnummer`, `navn`, `orgkode`, `slug`, `kildefelt`) slik kilden oppgir den;",
        "  - `direkte_aktor_id` (før etterfølgerkjeden), `etterfolgerkjede` og `kandidater` (ved tvetydighet);",
        "  - `koblingsregel_detalj`, for eksempel `orgnr+etterfolger`.",
        "  - `aktor_id` er den gjeldende aktøren etter kjeden. Den er `null` hvis kjeden deler seg (fisjon).",
        "- `koblingsregel` har også disse verdiene:",
        "  - `navneform`: lik en navneform for aktøren, det vil si et `begreper`-oppslag med `virksomhet_referanse_id`;",
        "  - `fdb_navn`: likt et navn i Forvaltningsdatabasen-referansene i `virksomhet_eksterne_referanser`;",
        "  - `slug`: bare etatsslugen, når Altinn ikke lenger har navnet;",
        "  - `tvetydig`;",
        "  - `klasse`: «kommunene», «statsforvalteren», «politiet» og lignende;",
        "  - `ikke_aktor`: Altinns testorganisasjon.",
        "- `mangler-aktor.json`:",
        "  - `eiere[]` er én post per manglende eier, med `enhetsregisteret`, `forvaltningsdatabasen` (med Sikts `sitering`) og `forslag`.",
        "  - `forslag.type` er én av `trolig_eksisterende_aktor` (med `aktor_ider`), `del_av_eksisterende_aktor`, "
        "`ny_aktor_vurderes`, `klasse`, `ikke_aktor` og `uavklart`.",
        "  - `skjema[]` er én post per skjema, med `arsak` og `forslag`.",
        "- `lovreferanser.json` → `referanser[]`:",
        "  - `referanse_id` binder sammen postene fra samme referanse;",
        "  - `nivaa` er referansens beste nivå: `ledd`, `paragraf`, `kapittel`, `dokument`, `ikke_i_korpus` eller `ikke_tolket`;",
        "  - `node_nivaa` er nivået til posten;",
        "  - `uloste_deler` er deler av henvisningen som ikke ble bekreftet mot en node;",
        "  - `kandidater` er ELI-ene når en tittel passet flere dokumenter;",
        "  - `rettskilde_*` gir rettskildens id, tittel, status og om den har struktur.",
        "  - `regel` er én av `datokode`, `lovdata_url`, `tittel`, `korttittel` og `…_tvetydig`/`…_ukjent`, "
        "eventuelt flere slått sammen med `+`.",
        "- `overlapp.json` (ny fil): `par[]` sett fra denne kilden.",
        "  - Feltene er `ekstern_id`, `tittel`, `annen_kildetype`, `annen_ekstern_id`, `annen_tittel`, "
        "`metoder` (`url`, `kode`, `tittel`), `nokler`, `samme_aktor`, `aktor_id`, `annen_aktor_id` og `sikkerhet`.",
        "  - `sikkerhet` er `hoy` (url, kode og tittel, eller kode uten motstridende aktør), `middels` eller `lav`.",
        "  - Lik tittel hos ulike aktører, eller lik tittel med ulike skjemakoder, regnes ikke som overlapp.", "",
        "## Usikkert", "",
        "- **Henvisningene:**",
        "  - Henvisninger i fritekst tolkes bare for §, kapittel og ledd. Alt etter «jf.», «forordning», «direktiv» og «artikkel» hoppes over.",
        "  - Et mål teller bare når noden finnes i dokumentet.",
        "  - Lovdatas ankre `#KAPITTEL_n` er løpenumre, ikke kapittelnumre, og tolkes ikke.",
        "- **Flere dokumenter med samme korttittel:** gjeldende versjon velges, så i kraft, så lov framfor forskrift. "
        "Står flere igjen, er referansen tvetydig.",
        "- **Navnetreff i Enhetsregisteret og Forvaltningsdatabasen:** de er forslag. Identiteten avgjøres av vedtaket "
        "(CLAUDE.md §24), og Forvaltningsdatabasen er aldri hjemmel.",
        "- **Eier er ikke det samme som myndighet:** eieren i kilden er den som eier skjemaet. Den er ikke nødvendigvis "
        "myndigheten etter loven (for eksempel Statsforvalterens fellestjenester eller vertskommunen for et "
        "interkommunalt samarbeid). Se `merknad`.", "",
        "## Lage filene på nytt", "",
        f"`python -I {SKRIPT}` (legg til `--uten-eksterne` for å hoppe over Altinn, Enhetsregisteret og Forvaltningsdatabasen). "
        "Appen må kjøre på port 5187 for oppslagene i Forvaltningsdatabasen.", "",
    ]
    return "\n".join(linjer)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--uten-eksterne", action="store_true", help="hopp over Altinn-, Brreg- og FDB-oppslag")
    ap.add_argument("--app", default="http://localhost:5187", help="regel-ide-API for FDB-oppslag")
    ap.add_argument("--ut", default=str(Path(__file__).resolve().parent), help="utmappe")
    a = ap.parse_args()
    eksterne = not a.uten_eksterne
    ut = Path(a.ut)

    print("Leser aktørkatalogen og korpuset …", file=sys.stderr)
    katalog = Katalog()
    korpus = Korpus()
    etater, _orgs = altinn_etater(eksterne)

    alle_rader = {kt: les_kilde(kt) for kt in KILDER + SAMMENLIGNINGSKILDER}
    eiere_per_kilde = {}
    for kt in KILDER:
        print(f"{kt}: eiere …", file=sys.stderr)
        eiere_per_kilde[kt] = eiere_for(kt, alle_rader[kt], katalog, etater)
    # statsforvalter_tjeneste: bare for samme_aktor i overlappet. Første tilbyder som ikke er STAF-fellestjenesten.
    eiere_per_kilde["statsforvalter_tjeneste"] = []
    for r in alle_rader["statsforvalter_tjeneste"]:
        tilb = r["raa"].get("tilbys_av") or []
        org = next((t.get("organisasjonsnummer") for t in tilb if (t.get("organisasjon") or "").upper() != "STAF"), None)
        f = katalog.finn(org, [])
        eiere_per_kilde["statsforvalter_tjeneste"].append({"ekstern_id": r["ekstern_id"], **f})

    ovl = overlapp(alle_rader, eiere_per_kilde)

    for kt in KILDER:
        print(f"{kt}: lovreferanser …", file=sys.stderr)
        rader = alle_rader[kt]
        kilde_id = {r["ekstern_id"]: r["id"] for r in rader}
        refs = {"oppgaveregister_skjema": refs_oppgaveregister, "altinn_ressurs": refs_ressurs,
                "altinn_skjemaoversikt": refs_skjemaoversikt}[kt](rader, korpus)
        refs.sort(key=lambda x: (x["ekstern_id"], x["kildefelt"], x["eli"] or "", x["raatekst"]))
        print(f"{kt}: manglende aktører …", file=sys.stderr)
        eiere = eiere_per_kilde[kt]
        mangler = mangler_for(kt, eiere, katalog, eksterne, a.app)

        beste = {}
        for r in refs:
            beste[r["ekstern_id"]] = min(beste.get(r["ekstern_id"], 99), NIVAAER.index(r["nivaa"]))
        s = {
            "skjema": len(rader),
            "eier": {
                "koblet": sum(1 for e in eiere if e["aktor_id"]),
                "koblet_gjeldende": sum(1 for e in eiere if e["gjeldende_aktor_id"]),
                "koblingsregler": dict(Counter(koblingsregel(e["metode"]) for e in eiere).most_common()),
                "koblingsregel_detalj": dict(Counter(e["metode"] for e in eiere).most_common()),
                "ulike_eiere": len({(e.get("organisasjonsnummer"), e.get("navn"), e.get("slug")) for e in eiere}),
                "aktorer_med_skjema": len({e["gjeldende_aktor_id"] for e in eiere if e["gjeldende_aktor_id"]}),
                "manglende_eiere": len(mangler),
                "via_etterfolger": sum(1 for e in eiere if e["etterfolgerkjede"]),
                "nedlagt_uten_gjeldende": sum(1 for e in eiere if e["aktor_id"] and not e["gjeldende_aktor_id"]),
            },
            "lovreferanser": {
                "referanser": len(refs),
                "per_nivaa": {n: sum(1 for r in refs if r["nivaa"] == n) for n in NIVAAER},
                "dokument_med_uloste_deler": sum(1 for r in refs if r["nivaa"] == "dokument" and r["uloste_deler"]),
                "dokument_med_uloste_deler_uten_struktur": sum(
                    1 for r in refs if r["nivaa"] == "dokument" and r["uloste_deler"] and not r["rettskilde_har_struktur"]),
                "skjema_med_referanse": len(beste),
                "skjema_per_beste_nivaa": {n: sum(1 for v in beste.values() if v == i) for i, n in enumerate(NIVAAER)},
                "regler": dict(Counter(r["metode"] for r in refs).most_common()),
            },
            "overlapp": {
                "par": len(ovl.get(kt, [])),
                "skjema_med_overlapp": len({p["ekstern_id"] for p in ovl.get(kt, [])}),
                "per_annen_kilde": dict(Counter(p["annen_kildetype"] for p in ovl.get(kt, [])).most_common()),
                "per_sikkerhet": dict(Counter(p["sikkerhet"] for p in ovl.get(kt, [])).most_common()),
            },
        }

        rad_per_id = {r["ekstern_id"]: r for r in rader}
        skjema = []
        for e in eiere:
            navn, url, plattform = skjemainfo(kt, rad_per_id[e["ekstern_id"]])
            skjema.append({
                "handling_id": e["handling_ider"][0] if len(e["handling_ider"]) == 1 else None,
                "handling_ider": e["handling_ider"], "ekstern_kilde_id": e["ekstern_kilde_id"], "ekstern_id": e["ekstern_id"],
                "navn": navn, "url": url, "plattform": plattform,
                "aktor_id": e["gjeldende_aktor_id"], "koblingsregel": koblingsregel(e["metode"]),
                "koblingsregel_detalj": e["metode"], "merknad": e["merknad"],
                "eier": {"organisasjonsnummer": e["organisasjonsnummer"], "navn": e["navn"], "orgkode": e.get("orgkode"),
                         "slug": e.get("slug"), "kildefelt": e["kildefelt"]},
                "direkte_aktor_id": e["aktor_id"], "etterfolgerkjede": e["etterfolgerkjede"], "kandidater": e["kandidater"]})
        brukte = sorted({x for e in eiere for x in (e["aktor_id"], e["gjeldende_aktor_id"], *e["kandidater"],
                                                    *e["etterfolgerkjede"]) if x})
        aktorer = {i: {"navn": katalog.aktorer[i]["navn"], "organisasjonsnummer": katalog.aktorer[i]["orgnr"],
                       "kommunenummer": katalog.aktorer[i]["kommunenummer"],
                       "forvaltningsniva": katalog.aktorer[i]["forvaltningsniva"],
                       "livsstatus": katalog.aktorer[i]["livsstatus"]} for i in brukte}

        mangler_skjema = []
        for m in mangler:
            for eid in m["skjema"]:
                mangler_skjema.append({"ekstern_kilde_id": kilde_id[eid], "ekstern_id": eid,
                                       "arsak": ARSAK.get(koblingsregel(m["metode"]), m["metode"]),
                                       "merknad": m["merknad"], "forslag": m["forslag"]})
        for m in mangler:
            m["arsak"] = ARSAK.get(koblingsregel(m["metode"]), m["metode"])
            del m["skjema"]

        mappe = ut / kt
        skriv(mappe / "eiere.json", {**hode(kt, "eiere.json", eksterne), "aktorer": aktorer, "skjema": skjema,
                                     "sammendrag": {"skjema": s["skjema"], **s["eier"]}})
        skriv(mappe / "mangler-aktor.json", {**hode(kt, "mangler-aktor.json", eksterne), "eiere": mangler,
                                             "skjema": sorted(mangler_skjema, key=lambda x: x["ekstern_id"]),
                                             "sammendrag": {"eiere": len(mangler), "skjema": len(mangler_skjema),
                                                            "per_forslag": dict(Counter(m["forslag"]["type"] for m in mangler))}})
        skriv(mappe / "lovreferanser.json", {**hode(kt, "lovreferanser.json", eksterne),
                                             "referanser": flate_ut(refs, kilde_id), "sammendrag": s["lovreferanser"]})
        skriv(mappe / "overlapp.json", {**hode(kt, "overlapp.json", eksterne), "par": ovl.get(kt, []),
                                        "sammendrag": s["overlapp"]})
        (mappe / "README.md").write_text(lag_readme(kt, s, mangler, eksterne), encoding="utf-8", newline="\n")
        print(kt, json.dumps(s, ensure_ascii=False), file=sys.stderr)


if __name__ == "__main__":
    main()

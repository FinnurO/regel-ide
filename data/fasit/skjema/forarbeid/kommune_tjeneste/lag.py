"""Lager forarbeidet for kommune_tjeneste på nytt fra den delte basen (bare SELECT).

  python data/fasit/skjema/forarbeid/kommune_tjeneste/lag.py            lager alle filene; KI kalles bare for klynger som mangler i ki-svar.json
  python data/fasit/skjema/forarbeid/kommune_tjeneste/lag.py --uten-ki  lager filene uten nye KI-kall (bruker det som står i ki-svar.json)
  python data/fasit/skjema/forarbeid/kommune_tjeneste/lag.py --dekning  skriver bare dekningen til mønstrene og de største restklyngene

Formatet står i ../README.md. Alt leses i en `begin read only`-transaksjon mot `regelide` via podman (mønsteret fra
data/fasit/strukturmodell/juristrunde-472/maling-5/inndata.py). Ingenting skrives til basen.

Bare standardbiblioteket. KI-nøkkelen leses fra user-secrets til RegelIde.Api (RegelIde:KiAgent:*) og skrives aldri ut.
"""
import collections
import datetime
import json
import os
import re
import subprocess
import sys
import unicodedata
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
sys.path.insert(0, str(MAPPE))
from klyngeregler import ALIAS, R as REGLER  # noqa: E402

KILDETYPE = "kommune_tjeneste"
DB = os.environ.get("REGELIDE_DB", "regelide")
SKRIPT = "data/fasit/skjema/forarbeid/kommune_tjeneste/lag.py"
DATO = os.environ.get("FORARBEID_DATO") or datetime.date.today().isoformat()
TOPP = 300

# [Funn 2026-12-23] Domener som deles av to kommuner i kilden. Skrapeskriptet slo opp kommunene på navn, og Herøy finnes to ganger
# (data/kilder/kommune-skraping/README.md). Hvem som eier domenet, står i Enhetsregisteret (feltet hjemmeside), lest 2026-12-23:
# 964978840 HERØY KOMMUNE (1515, Møre og Romsdal) har www.heroy.kommune.no, 872417982 HERØY KOMMUNE (1818, Nordland) har
# www.heroy-no.kommune.no. Skjemanavnene er på nynorsk, som stemmer med Møre og Romsdal. Enhetsregisteret er ikke hjemmel, bare kilde
# til hvem som eier domenet.
DOMENEFASIT = {
    "heroy.kommune.no": ("964978840", "Enhetsregisteret, feltet hjemmeside, lest 2026-12-23: www.heroy.kommune.no tilhører 964978840 "
                                      "(Herøy i Møre og Romsdal); 872417982 (Herøy i Nordland) har www.heroy-no.kommune.no. Navnene er på nynorsk."),
}

# Statlige og andre ikke-kommunale verter som kommunene lenker til fra skjemasiden.
EKSTERNE_VERTER = [
    (r"(^|\.)husbanken\.no$", "Husbanken"), (r"(^|\.)dibk\.no$", "Direktoratet for byggkvalitet"),
    (r"(^|\.)kartverket\.no$", "Kartverket"), (r"(^|\.)landbruksdirektoratet\.no$", "Landbruksdirektoratet"),
    (r"(^|\.)vegvesen\.no$", "Statens vegvesen"), (r"(^|\.)altinn\.no$", "Altinn"), (r"(^|\.)nav\.no$", "Nav"),
    (r"(^|\.)helsenorge\.no$", "Helsenorge"), (r"(^|\.)skatteetaten\.no$", "Skatteetaten"), (r"(^|\.)udir\.no$", "Utdanningsdirektoratet"),
    (r"(^|\.)fiks\.ks\.no$", "KS Fiks"), (r"(^|\.)visma\.no$", "Visma"), (r"(^|\.)statsforvalteren\.no$", "Statsforvalteren"),
    (r"(^|\.)regjeringen\.no$", "Regjeringen"), (r"(^|\.)lovdata\.no$", "Lovdata"), (r"(^|\.)brreg\.no$", "Brønnøysundregistrene"),
    (r"(^|\.)miljodirektoratet\.no$", "Miljødirektoratet"), (r"(^|\.)imdi\.no$", "IMDi"), (r"(^|\.)bufdir\.no$", "Bufdir"),
    (r"(^|\.)helsedirektoratet\.no$", "Helsedirektoratet"), (r"(^|\.)hkdir\.no$", "HK-dir"), (r"(^|\.)politiet\.no$", "Politiet"),
    (r"(^|\.)dsb\.no$", "DSB"), (r"(^|\.)mattilsynet\.no$", "Mattilsynet"), (r"(^|\.)nve\.no$", "NVE"),
]


# ------------------------------------------------------------------------------------------------ database
def q(sql, forsok=3):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", DB, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env)
    if r.returncode:
        if forsok > 1:
            return q(sql, forsok - 1)
        raise RuntimeError(r.stderr.decode("utf-8", "replace"))
    linjer = [l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")]
    return json.loads("\n".join(linjer))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def les_kilden():
    rader = q(f"""select e."Id" kilde_id, e.ekstern_id, e.raa_json, h."Id" handling_id, t.tittel samletjeneste,
                     v."Id" eier_id, v.organisasjonsnummer eier_orgnr
              from eksterne_kilder e left join handlinger h on h.ekstern_kilde_id = e."Id"
              left join tjenester t on t."Id" = h.tjeneste_id left join virksomheter v on v."Id" = t.virksomhet_id
              where e.kildetype = {lit(KILDETYPE)} order by e.ekstern_id""")
    aktorer = q("""select "Id" id, navn, organisasjonsnummer, kommunenummer, forvaltningsniva, livsstatus, erstattet_av_id, gyldig_til
                   from virksomheter where forvaltningsniva in ('kommune', 'fylkeskommune') or organisasjonsform_kode in ('KOMM', 'FYLK')""")
    return rader, aktorer


# ------------------------------------------------------------------------------------------------ normalisering
def normaliser(navn):
    s = unicodedata.normalize("NFC", navn or "").lower()
    s = s.replace("&", " og ").replace("–", "-").replace("—", "-")
    s = re.sub(r"lenke til et annet nettsted|lenke til ein annan nettstad|\(?ekstern lenke\)?|doc, \d+ kb|pdf, \d+ kb", " ", s)
    s = re.sub(r"\(?\bkf[-\s]?\d+[a-z]?\b\)?", " ", s)                      # KF-skjemakoder
    s = re.sub(r"\b[a-zæøå]{2,5}[-\s]?\d{2,5}[a-z]?\b", " ", s)            # Acos-koder som HER046, BK654, MOSS235
    s = re.sub(r"^\s*\d{2,4}[a-z]?\s*[-:.)]?\s+", " ", s)                  # løpenummer først i navnet
    s = re.sub(r"\b(19|20)\d\d(\s*[-/]\s*((19|20)?\d\d))?\b", " ", s)       # år og skoleår
    s = re.sub(r"[^\w§ ]+", " ", s)
    return " ".join(s.split())


STOPP = set("""søknad søknader soknad søk om for til av og i på pa fra frå skjema eskjema elektronisk eller med ved nb nn ny nytt e en et ein eit
the a melding meldeskjema bestilling registrering kommune kommunen kommunal kommunale knr""".split())


def tokennokkel(norm):
    ord_ = [w for w in norm.split() if w not in STOPP and not w.isdigit() and len(w) > 1]
    ord_ = [w[:-1] if w.endswith("r") and len(w) > 6 else w for w in ord_]   # enkel flertallsavkapping
    return " ".join(sorted(set(ord_))) or "(tomt)"


def klassifiser(norm):
    for r in REGLER:
        if re.search(r["m"], norm) and not (r.get("u") and re.search(r["u"], norm)):
            return r
    return None


def slug(s):
    s = unicodedata.normalize("NFKD", s.lower().replace("æ", "ae").replace("ø", "o").replace("å", "a"))
    s = "".join(c for c in s if not unicodedata.combining(c))
    return re.sub(r"[^a-z0-9]+", "-", s).strip("-")[:60]


# ------------------------------------------------------------------------------------------------ plattform
def vert(url):
    m = re.match(r"^https?://([^/:?#]+)", url or "")
    return (m.group(1).lower() if m else "").removeprefix("www.")


def plattform(raa):
    url = raa.get("url") or ""
    h = vert(url)
    metode = ((raa.get("kilder") or [{}])[0] or {}).get("metode")
    for mnst, etat in EKSTERNE_VERTER:
        if re.search(mnst, h):
            return f"ekstern lenke: {etat}", None, etat
    if re.search(r"\.(pdf|docx?|xlsx?|rtf|odt)(\?|$)", url, re.I) or re.search(r"getfile|/download/|/globalassets/|/contentassets/", url, re.I):
        return "dokument (PDF/Word)", None, None
    if h == "skjema.no":
        return "skjema.no", None, None
    if h.endswith("kf.no"):
        return f"Kommuneforlaget ({h})", "Kommuneforlaget", None
    if metode == "ACOS_API":
        return "Acos (dialog/skjema-API)", "Acos", None
    if metode == "HTML_INNEBYGD_JSON" and "/skjema/" in url:
        return "skjema.<kommune>.kommune.no/skjema/<kode> (innebygd JSON)", None, None
    if h.endswith(".kommune.no") or h.endswith(".no"):
        return "kommunens nettside (HTML)", None, None
    return "annet", None, None


def domeneslug(navn):
    """«BJØRNAFJORDEN KOMMUNE» → «bjornafjorden», slik kommunene skriver navnet i domenet."""
    n = re.sub(r"\s+kommune$", "", (navn or "").strip().lower())
    for x, y in (("æ", "ae"), ("ø", "o"), ("å", "a"), ("á", "a"), (" ", "-")):
        n = n.replace(x, y)
    return n


def basisdomene(h):
    m = re.search(r"([a-z0-9-]+\.kommune\.no)$", h)
    return m.group(1) if m else None


# ------------------------------------------------------------------------------------------------ lovreferanser i kilden
LOVNAVN = [
    (r"plan[- ]og[- ]bygningslov\w*|\bpbl\b", "pbl"), (r"barnehagelov\w*|lov om barnehage\w*", "bhl"), (r"alkohollov\w*", "alkl"),
    (r"serveringslov\w*", "servl"), (r"jordlov\w*", "jordl"), (r"konsesjonslov\w*", "konsl"),
    (r"motorferdsellov\w*|lov om motori\w* ferdsel|lov om motorferdsel", "mfl"), (r"eiendomsskattelov\w*|eigedomsskattelov\w*", "eskl"),
    (r"personopplysningslov\w*", "popl"), (r"offentleglov\w*|offentlighetslov\w*", "offl"), (r"forvaltningslov\w*", "fvl"),
    (r"brann[- ]og[- ]eksplosjonsvernlov\w*", "bel"), (r"forskrift om brannforebygging", "bff"),
    (r"forskrift om miljør\w* helsevern", "mhvf"), (r"forskrift om helse og miljø i barnehage\w*", "hmbsf"),
    (r"forurens\w*forskrift\w*", "forurf"), (r"forurensningslov\w*|forurensingslov\w*", "forurl"),
    (r"vass[- ]og[- ]avløpsanleggslov\w*", "val"), (r"matrikkellov\w*", "matrl"), (r"eierseksjonslov\w*", "eiersl"),
    (r"opplæringslov\w*", "oppl"), (r"havne[- ]og[- ]farvannslov\w*|lov om havner og farvann", "hfl"), (r"veglov\w*|vegloven", "vegl"),
    (r"vegtrafikklov\w*", "vtl"), (r"helse[- ]og[- ]omsorgstjenestelov\w*", "hol"), (r"pasient[- ]og[- ]brukerrettighetslov\w*", "pbrl"),
    (r"sosialtjenestelov\w*", "sotjl"), (r"integreringslov\w*", "intl"), (r"skogbrukslov\w*", "skogl"), (r"naturmangfoldlov\w*", "nml"),
    (r"kulturminnelov\w*", "kulml"), (r"friluftslov\w*", "fril"), (r"folkehelselov\w*", "fhl"), (r"smittevernlov\w*", "smvl"),
    (r"gravplasslov\w*", "gravl"), (r"ekteskapslov\w*", "el"), (r"tobakksskadelov\w*", "tobl"), (r"kommunelov\w*", "kl"),
    (r"valglov\w*", "valgl"), (r"domstollov\w*", "dl"), (r"husleielov\w*", "husleiel"), (r"hundelov\w*", "hundl"),
    (r"dyrevelferdslov\w*", "dyrevl"), (r"vannressurslov\w*", "vannrl"), (r"byggesaksforskrift\w*|\bsak ?10\b", "sak10"),
]


def finn_lovreferanser(tekst):
    """Lovreferanser i et skjemanavn: lovnavn og eventuelt paragraf (§ 12, «jfr. 28 i barnehageloven», «barnehageloven 25»)."""
    t = unicodedata.normalize("NFC", tekst or "")
    lav = t.lower()
    funn = []
    for mnst, alias in LOVNAVN:
        for m in re.finditer(mnst, lav):
            # Paragraf rett før («§ 7a i eiendomsskatteloven», «jfr. 28 i barnehageloven») eller rett etter («barnehageloven 25», «§12»).
            foran = lav[max(0, m.start() - 30):m.start()]
            etter = lav[m.end():m.end() + 20]
            par = None
            f = re.search(r"(?:§+\s*|jfr?\.?\s*|jf\.\s*)(\d+[a-z]?(?:-\d+[a-z]?)?)\s*(?:i|etter|jf\.?)?\s*$", foran)
            e = re.match(r"\s*(?:§+\s*)?(\d+[a-z]?(?:-\d+[a-z]?)?)\b", etter)
            if f:
                par = f.group(1)
            elif e:
                par = e.group(1)
            kap = re.match(r"\s*kap(?:ittel|\.)?\s*(\d+)", etter)
            funn.append({"tekst": t[max(0, m.start() - (len(foran) if f else 0)):m.end() + (e.end() if (e and not f) else 0)].strip(),
                         "alias": alias, "paragraf": par, "kapittel": kap.group(1) if kap else None})
    if not funn and re.search(r"§\s*\d", lav):
        funn.append({"tekst": t, "alias": None, "paragraf": re.search(r"§\s*(\d+[a-z]?(?:-\d+[a-z]?)?)", lav).group(1), "kapittel": None})
    return funn


# ------------------------------------------------------------------------------------------------ korpus
def les_korpusnoder(elier):
    """Alle paragraf- og leddnoder for ELI-ene, med overskrift og tittel på dokumentet."""
    if not elier:
        return {}, {}
    liste = ",".join(lit(f"https://lovdata.no/eli/{e}/nor") for e in sorted(elier))
    noder = q(f"""select distinct on (n.eid) regexp_replace(r.eli, '^https://lovdata.no/eli/|/nor$', '', 'g') eli, n.eid, n.overskrift, n.node_type, n.opphevet
                  from rettskilde_noder n join rettskilder r on r."Id" = n.rettskilde_id
                  where r.eli in ({liste}) and r.entitetsstatus = 'gjeldende' and n.er_merknad = false
                  order by n.eid, (r.ikraft_status = 'ja') desc, r.konsolidert_dato desc nulls last""")
    dok = q(f"""select distinct on (eli) regexp_replace(eli, '^https://lovdata.no/eli/|/nor$', '', 'g') eli, tittel, kortnavn, importrolle, ikraft_status
                from rettskilder where eli in ({liste}) and entitetsstatus = 'gjeldende'
                order by eli, (importrolle = 'primaer') desc, (ikraft_status = 'ja') desc""")
    return {n["eid"]: n for n in noder}, {d["eli"]: d for d in dok}


def hjemmel_post(eli, eid, rolle, noder, dok):
    node_eid = f"https://lovdata.no/eli/{eli}/nor/{eid}" if eid else None
    node = noder.get(node_eid) if node_eid else None
    # En paragraf uten egen overskrift: bruk overskriften på paragrafen når eid peker på et ledd.
    par = noder.get(f"https://lovdata.no/eli/{eli}/nor/{eid.split('/')[0]}") if eid else None
    d = dok.get(eli) or {}
    return {"eli": f"https://lovdata.no/eli/{eli}/nor", "eid": eid, "node_eid": node_eid,
            "tittel": " – ".join(x for x in [(d.get("kortnavn") or d.get("tittel") or "").strip() or None,
                                              ((par or node or {}).get("overskrift") or "").strip() or None] if x) or None,
            "i_korpus": bool(node) and not node.get("opphevet"), "rolle": rolle}


def utvid(hj):
    """«alias §x/ledd-y» eller «k:alias §x» → (eli, eid, rolle)."""
    rolle = "kontekst" if hj.startswith("k:") else "hjemmel"
    alias, _, eid = hj.removeprefix("k:").partition(" ")
    return ALIAS[alias], eid or None, rolle


# ------------------------------------------------------------------------------------------------ KI-linsen
KI_FIL = MAPPE / "ki-svar.json"
# [ENDRET 2026-12-24] Listeprisen for DeepSeek-V4-Flash (0,29/0,35 €/M, lest 2026-10-07) er fjernet: modellen er nå DeepSeek-V4.1-Flash-1017 med
# reasoning_effort (#590). Kostnaden er usage.cost fra HostYourAI (euro) når svaret har den, ellers prisen i user-secrets
# (RegelIde:KiAgent:PrisInnPerMTokens/PrisUtPerMTokens), ellers ukjent (None). Samme regel som KiKostnadssum i C#.
KI_TAK_EUR = 5.0


def ki_oppsett():
    sti = Path(os.environ.get("APPDATA", "")) / "Microsoft" / "UserSecrets" / "3fd1c918-27b2-48d3-99c3-db1e1de95c28" / "secrets.json"
    h = json.loads(sti.read_text(encoding="utf-8-sig"))
    return h["RegelIde:KiAgent:BaseUrl"], h["RegelIde:KiAgent:Modell"], h["RegelIde:KiAgent:ApiKey"]


def ki_pris():
    """(inn, ut) i € per million tokens fra user-secrets, eller None når ikke begge er satt."""
    sti = Path(os.environ.get("APPDATA", "")) / "Microsoft" / "UserSecrets" / "3fd1c918-27b2-48d3-99c3-db1e1de95c28" / "secrets.json"
    h = json.loads(sti.read_text(encoding="utf-8-sig")) if sti.exists() else {}
    try:
        return float(h["RegelIde:KiAgent:PrisInnPerMTokens"]), float(h["RegelIde:KiAgent:PrisUtPerMTokens"])
    except (KeyError, TypeError, ValueError):
        return None


class Kostnad:
    """Summen for en serie kall: usage.cost når den finnes, ellers prisen, ellers ukjent (da er eur None)."""
    def __init__(self, pris):
        self.pris, self.sum, self.ukjente = pris, 0.0, 0

    def legg(self, inn, ut, cost):
        if cost is not None:
            self.sum += cost
        elif self.pris:
            self.sum += (inn * self.pris[0] + ut * self.pris[1]) / 1e6
        else:
            self.ukjente += 1

    @property
    def eur(self):
        return None if self.ukjente else self.sum

    def tekst(self):
        return "ukjent" if self.eur is None else f"{self.eur:.3f} €"


def ki_kall(oppsett, system, bruker, maks_ut=1500):
    import urllib.request
    url, modell, nokkel = oppsett
    kropp = {"model": modell, "temperature": 0, "max_tokens": maks_ut, "response_format": {"type": "json_object"},
             "messages": [{"role": "system", "content": system}, {"role": "user", "content": bruker}]}
    for forsok in range(3):
        try:
            req = urllib.request.Request(url, data=json.dumps(kropp).encode("utf-8"),
                                         headers={"Content-Type": "application/json", "Authorization": f"Bearer {nokkel}"})
            with urllib.request.urlopen(req, timeout=180) as svar:
                d = json.loads(svar.read().decode("utf-8"))
            tekst = d["choices"][0]["message"]["content"]
            bruk = d.get("usage") or {}
            m = re.search(r"\{.*\}", tekst, re.S)
            cost = bruk.get("cost")
            try:
                cost = float(cost) if cost is not None else None
            except (TypeError, ValueError):
                cost = None
            return json.loads(m.group(0)) if m else None, bruk.get("prompt_tokens", 0), bruk.get("completion_tokens", 0), cost
        except Exception as feil:  # noqa: BLE001 — nettverk og ugyldig JSON: prøv igjen, ellers registrer feilen
            siste = feil
    return {"feil": str(siste)[:300]}, 0, 0, 0.0


KI_SYSTEM_A = """Du er jurist med kommunal forvaltningsrett som fagfelt. Du får navnet på en type skjema som norske kommuner har på nettsidene
sine, med de vanligste navnevariantene. Avgjør
1) myndighetsutovelse: "ja" hvis skjemaet starter eller inngår i en sak der kommunen (eller en annen offentlig myndighet) treffer vedtak
   eller utøver myndighet med hjemmel i lov eller forskrift; "nei" for kontaktskjema, tips, påmelding til kurs og aktiviteter, intern bruk,
   arbeidsgiverskjema, høringsinnspill og privatrettslig leie; "uavklart" hvis det ikke kan avgjøres ut fra navnet.
2) lover: hvilke lover eller forskrifter i katalogen som sannsynlig gir hjemmelen. Bruk bare nøklene i katalogen. Høyst tre. Tom liste
   hvis ingen passer eller skjemaet ikke er myndighetsutøvelse.
3) myndighet: hvem som treffer vedtaket ("kommunen", "fylkeskommunen", "statlig etat: <navn>", "ingen").
Gjett ikke. Svar bare med JSON: {"svar": [{"id": "...", "myndighetsutovelse": "...", "lover": ["..."], "myndighet": "...", "begrunnelse": "én setning"}]}"""

KI_SYSTEM_B = """Du er jurist med kommunal forvaltningsrett som fagfelt. Du får en type skjema som norske kommuner bruker, og paragrafene
(med overskrift) i noen lover og forskrifter. Velg de paragrafene som gir hjemmelen for kommunens vedtak eller den retten søkeren gjør
gjeldende, høyst tre, og eventuelt én paragraf som bare er kontekst. Bruk bare nøklene og paragrafene i listen, nøyaktig som de står.
Gjett ikke: hvis ingen paragraf passer, svar med tom liste.
Svar bare med JSON: {"hjemler": [{"lov": "<nøkkel>", "paragraf": "§x", "rolle": "hjemmel|kontekst"}], "begrunnelse": "én eller to setninger"}"""


def ki_katalog(dok):
    linjer = []
    for alias, eli in sorted(ALIAS.items()):
        d = dok.get(eli) or {}
        if d.get("importrolle") == "primaer":
            linjer.append(f"{alias}: {(d.get('tittel') or '')[:110]}")
    return "\n".join(linjer)


def ki_linse(klynger, noder, dok, nye_kall=True):
    lagret = json.loads(KI_FIL.read_text(encoding="utf-8")) if KI_FIL.exists() else {"svar": {}, "kjoringer": []}
    svar = lagret["svar"]
    mangler = [k for k in klynger if k["klynge_id"] not in svar]
    if not mangler or not nye_kall:
        return lagret
    oppsett = ki_oppsett()
    katalog = ki_katalog(dok)
    inn = ut = kall = 0
    kost = Kostnad(ki_pris())
    # Steg A: myndighetsutøvelse og lover, ti klynger per kall.
    a_svar = {}
    for i in range(0, len(mangler), 10):
        bit = mangler[i:i + 10]
        tekst = "Katalog (nøkkel: tittel):\n" + katalog + "\n\nSkjematyper:\n" + "\n".join(
            json.dumps({"id": k["klynge_id"], "navn": k["navn"], "varianter": [v["navn"] for v in k["varianter"][:6]]}, ensure_ascii=False) for k in bit)
        res, i_, u_, c_ = ki_kall(oppsett, KI_SYSTEM_A, tekst, maks_ut=2500)
        inn += i_; ut += u_; kall += 1; kost.legg(i_, u_, c_)
        for s in (res or {}).get("svar", []) if isinstance(res, dict) else []:
            if isinstance(s, dict) and s.get("id"):
                a_svar[s["id"]] = s
        print(f"  KI steg A {i + len(bit)}/{len(mangler)}, {kost.tekst()}", file=sys.stderr)
    if kost.eur is None:
        raise SystemExit("KI-kostnaden er ukjent (ingen usage.cost og ingen pris i user-secrets), så taket kan ikke holdes; avbryter før steg B.")
    if kost.eur > KI_TAK_EUR / 2:
        raise SystemExit("KI-kostnaden i steg A er over halve taket; avbryter før steg B.")
    # Steg B: paragraf, ett kall per klynge, med overskriftene i lovene steg A valgte. Seks kall om gangen.
    def steg_b(k):
        a = a_svar.get(k["klynge_id"]) or {}
        lover = [l for l in (a.get("lover") or []) if l in ALIAS][:3]
        post = {"modell": oppsett[1], "dato": DATO, "myndighetsutovelse": a.get("myndighetsutovelse"), "myndighet": a.get("myndighet"),
                "lover": lover, "begrunnelse_a": a.get("begrunnelse"), "hjemler": [], "begrunnelse_b": None}
        i_ = u_ = 0
        c_ = 0.0
        if lover:
            blokker = []
            for l in lover:
                eli = ALIAS[l]
                par = [n for n in noder.values() if n["eli"] == eli and n["node_type"] == "paragraf" and not n.get("opphevet")]
                par.sort(key=lambda n: [int(x) if x.isdigit() else x for x in re.split(r"(\d+)", n["eid"].rsplit("/", 1)[-1])])
                blokker.append(f"[{l}] {(dok.get(eli) or {}).get('tittel', '')}\n" + "\n".join(
                    f"{n['eid'].rsplit('/', 1)[-1]} {(n.get('overskrift') or '').strip()}" for n in par))
            tekst = (f"Skjematype: {k['navn']}\nVarianter: " + "; ".join(v["navn"] for v in k["varianter"][:6]) + "\n\n" + "\n\n".join(blokker))
            res, i_, u_, c_ = ki_kall(oppsett, KI_SYSTEM_B, tekst, maks_ut=800)
            if isinstance(res, dict):
                post["hjemler"] = [h for h in res.get("hjemler", []) if isinstance(h, dict)]
                post["begrunnelse_b"] = res.get("begrunnelse")
                if res.get("feil"):
                    post["feil"] = res["feil"]
        return k["klynge_id"], post, i_, u_, c_, bool(lover)

    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(max_workers=6) as pool:
        for kid, post, i_, u_, c_, kalt in pool.map(steg_b, mangler):
            inn += i_; ut += u_; kall += kalt
            if kalt:
                kost.legg(i_, u_, c_)
            svar[kid] = post
            if kall % 25 == 0:
                print(f"  KI steg B, {kall} kall, {kost.tekst()}", file=sys.stderr)
    lagret["kjoringer"].append({"dato": DATO, "modell": oppsett[1], "kall": kall, "tokens_inn": inn, "tokens_ut": ut,
                                "kostnad_eur": None if kost.eur is None else round(kost.eur, 4),
                                "pris": "usage.cost fra leverandøren, ellers RegelIde:KiAgent:PrisInnPerMTokens/PrisUtPerMTokens"
                                        + (f" ({kost.pris[0]}/{kost.pris[1]} €/M)" if kost.pris else " (ikke satt)") + "; None = ukjent",
                                "instruks_a": KI_SYSTEM_A, "instruks_b": KI_SYSTEM_B})
    lagret["svar"] = dict(sorted(svar.items()))
    KI_FIL.write_text(json.dumps(lagret, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    return lagret


# ------------------------------------------------------------------------------------------------ hovedløp
def skriv(navn, hode, kropp, linjelister=()):
    """JSON med én post per linje i de store listene, slik at diffen blir lesbar."""
    data = {**hode, **kropp}
    tekst = json.dumps(data, ensure_ascii=False, indent=1)
    for felt in linjelister:
        if data.get(felt):
            gammel = json.dumps(data[felt], ensure_ascii=False, indent=1)
            ny = "[\n" + ",\n".join("  " + json.dumps(x, ensure_ascii=False) for x in data[felt]) + "\n ]"
            tekst = tekst.replace(gammel.replace("\n", "\n "), ny, 1)
    (MAPPE / navn).write_text(tekst + "\n", encoding="utf-8")


def hode(beskrivelse):
    return {"kildetype": KILDETYPE, "generert": DATO, "skript": SKRIPT, "beskrivelse": beskrivelse}


def main():
    bare_dekning = "--dekning" in sys.argv
    uten_ki = "--uten-ki" in sys.argv
    rader, aktorliste = les_kilden()
    aktorer = {a["id"]: a for a in aktorliste}
    per_orgnr = {a["organisasjonsnummer"]: a for a in aktorliste if a.get("organisasjonsnummer")}

    # --- eiere
    domene_orgnr = collections.defaultdict(set)
    for r in rader:
        b = basisdomene(vert(r["raa_json"].get("url")))
        if b:
            domene_orgnr[b].add(r["ekstern_id"].split("::", 1)[0])
    delte_domener = {b: sorted(o) for b, o in domene_orgnr.items() if len(o) > 1}

    skjema, mangler, kilder_uten_handling = [], [], []
    metoder = collections.Counter()
    for r in rader:
        raa = r["raa_json"]
        oppgitt = r["ekstern_id"].split("::", 1)[0]
        tilbys = (raa.get("tilbys_av") or [{}])[0] or {}
        b = basisdomene(vert(raa.get("url")))
        pl, lev, ekstern = plattform(raa)
        aktor, regel, merknad = None, "ingen", None
        if b in delte_domener and b in DOMENEFASIT:
            eier_orgnr, grunnlag = DOMENEFASIT[b]
            aktor = per_orgnr.get(eier_orgnr)
            regel = "domene" if oppgitt != eier_orgnr else "orgnr"
            if oppgitt != eier_orgnr:
                merknad = f"Kilden oppgir {oppgitt}, men domenet {b} tilhører {eier_orgnr}. {grunnlag}"
        elif b in delte_domener:
            aktor = per_orgnr.get(oppgitt)
            regel = "orgnr" if aktor else "ingen"
            eiere_etter_navn = [o for o in delte_domener[b] if per_orgnr.get(o) and domeneslug(per_orgnr[o]["navn"]) == b.split(".")[0]]
            if len(eiere_etter_navn) != 1:
                merknad = f"Domenet {b} er oppgitt for flere organisasjonsnumre ({', '.join(delte_domener[b])}), og eieren er ikke avklart."
            elif eiere_etter_navn[0] != oppgitt:
                eier = per_orgnr[eiere_etter_navn[0]]
                merknad = (f"Skjemaet ligger på domenet til {eier['navn']} ({eier['organisasjonsnummer']}), men står på skjemasiden til "
                           f"{tilbys.get('organisasjon')} ({oppgitt}). Trolig en felles tjeneste eller lenke til nabokommunen; koblet til kommunen som tilbyr lenken.")
        else:
            aktor = per_orgnr.get(oppgitt)
            regel = "orgnr" if aktor else "ingen"
        if aktor and aktor.get("livsstatus") == "nedlagt":
            # Følg etterfølgerkjeden (erstattet_av_id) til en aktør som ikke er nedlagt.
            sett, a = set(), aktor
            while a and a.get("livsstatus") == "nedlagt" and a.get("erstattet_av_id") and a["id"] not in sett:
                sett.add(a["id"]); a = aktorer.get(a["erstattet_av_id"])
            aktor, regel = a, "etterfolger"
        post = {"handling_id": r["handling_id"], "ekstern_kilde_id": r["kilde_id"], "navn": raa.get("tjenestenavn"), "url": raa.get("url"),
                "plattform": pl, "aktor_id": aktor["id"] if aktor else None, "koblingsregel": regel}
        if lev:
            post["leverandor"] = lev
        if r["handling_id"]:
            metoder[((raa.get("kilder") or [{}])[0] or {}).get("metode")] += 1
        if ekstern:
            post["ekstern_lenke_til"] = ekstern
        if merknad:
            post["merknad"] = merknad
        if r["handling_id"] is None:
            kilder_uten_handling.append({"ekstern_kilde_id": r["kilde_id"], "ekstern_id": r["ekstern_id"], "navn": raa.get("tjenestenavn"),
                                         "url": raa.get("url"), "oppgitt_orgnr": oppgitt, "oppgitt_navn": tilbys.get("organisasjon"),
                                         "forslag_aktor_id": aktor["id"] if aktor else None, "merknad": merknad})
            continue
        if r["eier_orgnr"] and aktor and r["eier_orgnr"] != aktor["organisasjonsnummer"]:
            post["handlingen_henger_under"] = r["samletjeneste"]
        if not aktor or regel == "domene" or (b in delte_domener and merknad):
            mangler.append({"handling_id": r["handling_id"], "ekstern_kilde_id": r["kilde_id"], "navn": raa.get("tjenestenavn"), "url": raa.get("url"),
                            "oppgitt_orgnr": oppgitt, "oppgitt_navn": tilbys.get("organisasjon"), "henger_under": r["samletjeneste"],
                            "arsak": "domenet tilhører en annen kommune enn den handlingen henger under" if regel == "domene"
                            else ("organisasjonsnummeret finnes ikke i aktørkatalogen" if not aktor
                                  else ("delt domene, eier uavklart" if "ikke avklart" in merknad else "skjema på nabokommunens domene")),
                            "forslag_aktor_id": aktor["id"] if aktor else None, "grunnlag": merknad})
        skjema.append(post)

    # --- klynger
    grupper = collections.defaultdict(list)
    for s in skjema:
        norm = normaliser(s["navn"])
        regel = klassifiser(norm)
        kid = f"k:{regel['id']}" if regel else f"t:{slug(tokennokkel(norm))}"
        s["klynge_id"] = kid
        grupper[kid].append((s, norm, regel))
    klynger = []
    for kid, medl in grupper.items():
        regel = medl[0][2]
        navneteller = collections.Counter(m[0]["navn"].strip() for m in medl)
        kommuner = {m[0]["aktor_id"] for m in medl if m[0]["aktor_id"]}
        klynger.append({"klynge_id": kid, "navn": regel["navn"] if regel else navneteller.most_common(1)[0][0],
                        "regel": f"monster:{regel['id']}" if regel else "tokennokkel",
                        "antall_skjema": len(medl), "antall_aktorer": len(kommuner),
                        "varianter": [{"navn": n, "antall": c} for n, c in navneteller.most_common(25)], "antall_varianter": len(navneteller),
                        "_regel": regel})
    klynger.sort(key=lambda k: (-k["antall_aktorer"], -k["antall_skjema"], k["klynge_id"]))
    for i, k in enumerate(klynger, 1):
        k["rang"] = i

    totalt = len(skjema)
    monster = sum(k["antall_skjema"] for k in klynger if k["_regel"])
    topp = klynger[:TOPP]
    dekning_topp = sum(k["antall_skjema"] for k in topp)
    print(f"{totalt} skjema, {len(klynger)} klynger; mønstrene dekker {monster} ({monster / totalt:.1%}); de {TOPP} største dekker "
          f"{dekning_topp} ({dekning_topp / totalt:.1%}); {sum(1 for k in topp if k['_regel'])} av dem er mønsterklynger", file=sys.stderr)
    if bare_dekning:
        rest = [k for k in klynger if not k["_regel"]][:120]
        for k in rest:
            print(f"{k['antall_aktorer']:4} {k['antall_skjema']:4}  {k['navn'][:90]}")
        return

    # --- korpusnoder for alt som kan bli brukt
    elier = set(ALIAS.values())
    noder, dok = les_korpusnoder(elier)

    # --- KI-linsen for de største klyngene
    ki = ki_linse([dict(k, varianter=k["varianter"]) for k in topp], noder, dok, nye_kall=not uten_ki) if TOPP else {"svar": {}}

    def ki_hjemler(post):
        ut = []
        for h in post.get("hjemler") or []:
            alias, par = h.get("lov"), (h.get("paragraf") or "").replace(" ", "")
            if alias in ALIAS and par:
                ut.append(hjemmel_post(ALIAS[alias], par if par.startswith("§") else "§" + par,
                                       "kontekst" if h.get("rolle") == "kontekst" else "hjemmel", noder, dok))
        return ut

    def par_nokkel(h):
        return (h["eli"], (h["eid"] or "").split("/")[0])

    uklart = []
    for k in klynger:
        regel = k.pop("_regel")
        m_hj = [hjemmel_post(*utvid(h), noder, dok) for h in (regel["hj"] if regel else [])]
        m_myn = regel["myn"] if regel else None
        kp = ki["svar"].get(k["klynge_id"]) if k["rang"] <= TOPP else None
        k_hj = ki_hjemler(kp) if kp else []
        k_myn = (kp or {}).get("myndighetsutovelse")
        m_set = {par_nokkel(h) for h in m_hj if h["rolle"] == "hjemmel"}
        k_set = {par_nokkel(h) for h in k_hj if h["rolle"] == "hjemmel"}
        enige = m_set & k_set
        samme_lov = {e for e, _ in m_set} & {e for e, _ in k_set}
        if m_hj and k_hj:
            kilde = "monster+ki" if enige else "monster"
        elif m_hj:
            kilde = "monster"
        elif k_hj:
            kilde = "ki"
        else:
            kilde = "ingen"
        myn = m_myn or k_myn or "uavklart"
        if not m_hj and myn == "nei":
            k_hj, k_set, kilde = [], set(), "ingen"   # KI-forslaget står i k["ki"], men en hjemmel for noe som ikke er myndighetsutøvelse føres ikke opp
        hjemler = list(m_hj)
        if not m_hj:
            hjemler = k_hj
        else:
            for h in k_hj:
                if par_nokkel(h) not in {par_nokkel(x) for x in hjemler}:
                    hjemler.append(dict(h, rolle=h["rolle"], fra="ki"))
        alle_i_korpus = all(h["i_korpus"] for h in hjemler if h["rolle"] == "hjemmel" and h.get("fra") != "ki")
        if enige and alle_i_korpus:
            tillit = "hoy"
        elif (m_set or k_set) and (samme_lov or not (m_set and k_set)) and (alle_i_korpus or not m_set):
            tillit = "middels"
        elif m_set or k_set:
            tillit = "lav"
        else:
            tillit = None
        if not kp and m_set and alle_i_korpus:
            tillit = "middels"   # utenfor KI-utvalget: én linse
        if k_set and not m_set:
            tillit = "lav"       # bare KI-linsen: ikke kontrollert mot et håndskrevet mønster
        grunnlag = []
        if regel:
            grunnlag.append(f"Mønster: {regel['gr']}")
        else:
            grunnlag.append("Restklynge (samme ord i navnet etter normalisering); ingen mønsterregel.")
        if kp:
            ki_tekst = " ".join(x for x in [kp.get("begrunnelse_a"), kp.get("begrunnelse_b")] if x)
            grunnlag.append(f"KI ({kp.get('modell')}): myndighetsutøvelse «{k_myn}», myndighet «{kp.get('myndighet')}». {ki_tekst}".strip())
            if m_set and k_set and not enige:
                grunnlag.append("Linsene er uenige om paragrafen" + (" (samme lov)." if samme_lov else " og om loven."))
            if m_myn and k_myn and m_myn != k_myn:
                grunnlag.append(f"Linsene er uenige om myndighetsutøvelse: mønster «{m_myn}», KI «{k_myn}».")
        k.update({"myndighetsutovelse": myn, "hjemmel": hjemler, "hjemmel_kilde": kilde, "grunnlag": " ".join(grunnlag), "tillit": tillit})
        if kp:
            k["ki"] = {"myndighetsutovelse": k_myn, "myndighet": kp.get("myndighet"), "lover": kp.get("lover"),
                       "hjemler": [{"eli": h["eli"], "eid": h["eid"], "rolle": h["rolle"], "i_korpus": h["i_korpus"]} for h in ki_hjemler(kp)]}
        if k["rang"] <= TOPP and (tillit in ("lav", None) and myn != "nei" or myn == "uavklart"
                                  or (m_myn and k_myn and m_myn != k_myn) or any(not h["i_korpus"] for h in hjemler if h["rolle"] == "hjemmel")):
            uklart.append({"klynge_id": k["klynge_id"], "navn": k["navn"], "rang": k["rang"], "antall_aktorer": k["antall_aktorer"],
                           "hvorfor": "; ".join(x for x in [
                               "myndighetsutøvelse uavklart" if myn == "uavklart" else None,
                               "ingen hjemmel" if not hjemler and myn != "nei" else None,
                               "bare KI-linsen foreslår hjemmel" if (k_set and not m_set) else None,
                               "linsene er uenige om hjemmelen" if (m_set and k_set and not enige) else None,
                               "linsene er uenige om myndighetsutøvelse" if (m_myn and k_myn and m_myn != k_myn) else None,
                               "hjemmelen mangler i korpuset" if any(not h["i_korpus"] for h in hjemler if h["rolle"] == "hjemmel") else None,
                           ] if x)})

    rekkefolge = ["klynge_id", "rang", "navn", "antall_aktorer", "antall_skjema", "myndighetsutovelse", "hjemmel", "hjemmel_kilde", "tillit",
                  "grunnlag", "regel", "antall_varianter", "varianter", "ki"]
    klynger = [{f: k[f] for f in rekkefolge if f in k} for k in klynger]

    # --- lovreferanser i kilden
    lovref = []
    for s in skjema:
        for f in finn_lovreferanser(s["navn"]):
            eli = ALIAS.get(f["alias"]) if f["alias"] else None
            eid = f"§{f['paragraf']}" if f["paragraf"] else (f"kap-{f['kapittel']}" if f["kapittel"] else None)
            post = {"handling_id": s["handling_id"], "ekstern_kilde_id": s["ekstern_kilde_id"], "felt": "tjenestenavn", "tekst": f["tekst"],
                    "eli": f"https://lovdata.no/eli/{eli}/nor" if eli else None, "eid": eid if eli else None,
                    "node_eid": f"https://lovdata.no/eli/{eli}/nor/{eid}" if (eli and eid) else None,
                    "i_korpus": bool(eli and eid and f"https://lovdata.no/eli/{eli}/nor/{eid}" in noder) if eid else (bool(eli) and (dok.get(eli) or {}).get("importrolle") == "primaer"),
                    "regel": "lovnavn+paragraf" if (eli and f["paragraf"]) else ("lovnavn+kapittel" if (eli and f["kapittel"]) else ("lovnavn" if eli else "paragraf-uten-lov"))}
            lovref.append(post)

    # --- skriv
    brukte = {s["aktor_id"] for s in skjema if s["aktor_id"]} | {k["forslag_aktor_id"] for k in kilder_uten_handling if k["forslag_aktor_id"]}
    regeltelling = collections.Counter(s["koblingsregel"] for s in skjema)
    uten_skjema = sorted((a for a in aktorliste if a["id"] not in {s["aktor_id"] for s in skjema}), key=lambda a: (a["forvaltningsniva"], a["navn"]))
    skjema.sort(key=lambda s: (s["aktor_id"] or "", s["navn"] or "", s["handling_id"]))
    skriv("eiere.json", hode("Hvem som eier hvert kommunale skjema (handling under «Kommunale skjema — X»). Aktøren finnes via organisasjonsnummeret "
                             "i kilden; der domenet viser at orgnr er feil, via domenet (koblingsregel «domene»)."),
          {"sammendrag": {"antall_skjema": totalt, "koblet": sum(1 for s in skjema if s["aktor_id"]), "per_koblingsregel": dict(regeltelling),
                          "aktorer_med_skjema": len({s["aktor_id"] for s in skjema if s["aktor_id"]}),
                          "kommuner_i_katalogen": sum(1 for a in aktorliste if a["forvaltningsniva"] == "kommune"),
                          "fylkeskommuner_i_katalogen": sum(1 for a in aktorliste if a["forvaltningsniva"] == "fylkeskommune"),
                          "kilder_uten_handling": len(kilder_uten_handling),
                          "per_plattform": dict(collections.Counter(s["plattform"] for s in skjema).most_common()),
                          "per_metode": dict(metoder.most_common()),
                          "per_aktor": {aktorer[a]["navn"] + " (" + aktorer[a]["organisasjonsnummer"] + ")": n
                                        for a, n in collections.Counter(s["aktor_id"] for s in skjema if s["aktor_id"]).most_common()}},
           "aktorer": {a: {f: aktorer[a][f] for f in ("navn", "organisasjonsnummer", "kommunenummer", "forvaltningsniva")} for a in sorted(brukte)},
           "skjema": skjema}, linjelister=("skjema",))
    skriv("mangler-aktor.json", hode("Skjema uten sikker aktør, kildeposter uten handling, delte domener og aktører i katalogen uten skjema."),
          {"skjema": mangler, "kilder_uten_handling": kilder_uten_handling,
           "delte_domener": [{"domene": b, "orgnr": o, "eier": (DOMENEFASIT[b][0] if b in DOMENEFASIT else next(iter([x for x in o if per_orgnr.get(x) and domeneslug(per_orgnr[x]["navn"]) == b.split(".")[0]][:1]), None)),
                              "grunnlag": DOMENEFASIT[b][1] if b in DOMENEFASIT else "Domenet bærer kommunenavnet til eieren."} for b, o in sorted(delte_domener.items())],
           "aktorer_uten_skjema": [{"aktor_id": a["id"], "navn": a["navn"], "organisasjonsnummer": a["organisasjonsnummer"], "kommunenummer": a["kommunenummer"],
                                    "forvaltningsniva": a["forvaltningsniva"]} for a in uten_skjema]},
          linjelister=("skjema", "kilder_uten_handling", "aktorer_uten_skjema"))
    skriv("lovreferanser.json", hode("Lovreferanser som står i kilden. raa_json har ingen egne lovfelt; referansene er lest ut av skjemanavnet."),
          {"sammendrag": {"antall": len(lovref), "skjema_med_referanse": len({l["handling_id"] for l in lovref}),
                          "per_regel": dict(collections.Counter(l["regel"] for l in lovref)), "i_korpus": sum(1 for l in lovref if l["i_korpus"])},
           "referanser": lovref}, linjelister=("referanser",))
    # Kjøringer med ukjent kostnad (None) teller ikke med; de gamle kjøringene har kostnaden etter listeprisen da de ble gjort.
    ki_kost = sum(k.get("kostnad_eur") or 0 for k in ki.get("kjoringer", []))
    skriv("klynger.json", hode("Skjemanavnene gruppert i klynger av samme skjematype på tvers av kommunene, rangert etter antall kommuner. "
                               f"Hjemmelsforslag fra mønsterlinsen (klyngeregler.py) for alle mønsterklynger, og fra KI-linsen for de {TOPP} største."),
          {"sammendrag": {"antall_skjema": totalt, "antall_klynger": len(klynger), "monsterklynger": sum(1 for k in klynger if k["regel"] != "tokennokkel"),
                          "skjema_i_monsterklynger": monster, f"skjema_i_topp_{TOPP}": dekning_topp,
                          f"andel_i_topp_{TOPP}": round(dekning_topp / totalt, 4),
                          f"topp_{TOPP}_med_hjemmelsforslag": sum(1 for k in klynger[:TOPP] if any(h["rolle"] == "hjemmel" for h in k["hjemmel"])),
                          f"topp_{TOPP}_per_tillit": dict(collections.Counter(str(k["tillit"]) for k in klynger[:TOPP])),
                          f"topp_{TOPP}_per_myndighetsutovelse": dict(collections.Counter(k["myndighetsutovelse"] for k in klynger[:TOPP])),
                          f"topp_{TOPP}_per_hjemmel_kilde": dict(collections.Counter(k["hjemmel_kilde"] for k in klynger[:TOPP])),
                          "ki_kostnad_eur": round(ki_kost, 4)},
           "uklart": uklart, "klynger": klynger}, linjelister=("uklart", "klynger"))
    print("Skrevet eiere.json, mangler-aktor.json, lovreferanser.json, klynger.json", file=sys.stderr)


if __name__ == "__main__":
    main()

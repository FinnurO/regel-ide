"""Stabile URI-er for mastertjenestene til kommunene, fylkeskommunene og statsforvalterne (docs/43).

  python nettside/tools/eksporter-tjeneste-uri.py [--dato ÅÅÅÅ-MM-DD]

[Ny, oppdraget 2027-01-02, docs/43] forvaltningstvilling.no ba om stabile URI-er for hver mastertjeneste, så andre prosjekter kan lenke til
dem. Mønsteret er

  https://finnuro.github.io/regel-ide/id/tjeneste/<nøkkel>

der nøkkelen er id-en i fasitfila med «:» byttet til «-» (`bhg-plass`, `fk:vgo-inntak` -> `fk-vgo-inntak`, `sf:separasjon` →
`sf-separasjon`). Nøkkelen lages én gang og lagres i registeret. Den følger ikke tittelen, og den har verken aktør eller gruppe i stien, så
en tjeneste som flyttes til en annen aktør (flyttede-mekanismen fra #612), beholder URI-en sin med status «flyttet».

[LÅST, docs/43 §3] En URI gjenbrukes aldri. Registeret (`nettside/data/mastertjenester/uri.json`) er bare til å legge til: skriptet leser det
først, beholder hver post og stopper uten å skrive hvis en ny id ville fått en nøkkel som er brukt før. En tjeneste som forsvinner fra
fasiten, blir «avviklet» med dato og grunn, og beholder URI-en og siden sin.

Leser bare filer i repoet, ingen database og ingen API. Kjør det ETTER eksporter-kommunetjenester.py og eksporter-gruppetjenester.py,
fordi titler, formål, resultat og hjemler hentes fra oversiktene deres:
- nettside/data/kommunetjenester/oversikt.json og nettside/data/gruppetjenester/<nivå>/oversikt.json (mastere, tilleggstyper, flyttede,
  kandidater som er tatt ut);
- data/fasit/tjenester/kommune-mastere.json (bare `gjenbruk`: masterne som er samme rad som en tjeneste i en annen fasitfil).

Skriver:
- nettside/data/mastertjenester/uri.json: registeret, alle URI-er med status;
- nettside/id/tjeneste/<nøkkel>.html og <nøkkel>.jsonld: én side og én CPSV-AP-NO-node per URI. Pages svarer på adressen uten .html med
  sida, slik nettside/ns/rettighet.html og katalogens livshendelser gjør (kontrollert 2027-01-02: 200 text/html);
- nettside/id/tjeneste/index.html: lista over alle URI-ene;
- nettside/id/gruppe/<gruppe>.html og .jsonld: de tre gruppene, som er ansvarlig myndighet (cv:hasCompetentAuthority) for masterne.

Ingen personnavn (samme sperre som de andre eksportene). Bare standardbiblioteket.
"""
import argparse
import datetime
import html
import json
import re
import sys
from pathlib import Path
from urllib.parse import quote

ROT = Path(__file__).resolve().parents[2]
NETTSIDE = ROT / "nettside"
REGISTER = NETTSIDE / "data" / "mastertjenester" / "uri.json"
SIDER_TJ = NETTSIDE / "id" / "tjeneste"
SIDER_GR = NETTSIDE / "id" / "gruppe"
KATALOG = NETTSIDE / "katalog" / "tjenester"
FASIT = ROT / "data" / "fasit" / "tjenester"

BASE = "https://finnuro.github.io/regel-ide/"
TJ_BASE = BASE + "id/tjeneste/"
GR_BASE = BASE + "id/gruppe/"
DOCS = "https://github.com/FinnurO/regel-ide/blob/master/docs/43-stabile-uri-mastertjenester.md"
LISENS = "NLOD 2.0 (https://data.norge.no/nlod/no/2.0)"
LISENS_IRI = "http://publications.europa.eu/resource/authority/licence/NLOD_2_0"
NOB = "http://publications.europa.eu/resource/authority/language/NOB"
NOR = "http://publications.europa.eu/resource/authority/country/NOR"
ORGKATALOG = "https://organization-catalog.fellesdatakatalog.digdir.no/organizations/"
SPERRET = re.compile(r"johann|olafsson|finnur", re.IGNORECASE)
# Repoets og nettstedets adresser inneholder kontonavnet. De tas ut før sperren sjekkes, ellers ville hver side stoppet.
ADRESSER = re.compile(r"FinnurO/regel-ide|finnuro\.github\.io", re.IGNORECASE)
NOKKEL = re.compile(r"^[a-z0-9]+(?:-[a-z0-9]+)*$")
STATUSER = ("gjeldende", "flyttet", "avviklet")

# Gruppene i fast rekkefølge. Rekkefølgen avgjør løpenummeret første gang, og er deretter uten betydning.
GRUPPER = [
    {"gruppe": "kommune", "oversikt": "kommunetjenester/oversikt.json", "side": "kommunetjenester/#m-{id}",
     "tittel": "Kommunene", "etikett": "Kommunene (hver kommune for sitt område)", "entall": "kommunene",
     "type": "http://purl.org/adms/publishertype/LocalAuthority", "se_ogsa": BASE + "katalog/tjenester/aktorer/klasse/kommune"},
    {"gruppe": "fylkeskommune", "oversikt": "gruppetjenester/fylkeskommune/oversikt.json",
     "side": "gruppetjenester/?gruppe=fylkeskommune#m-{id}", "tittel": "Fylkeskommunene",
     "etikett": "Fylkeskommunene (hver fylkeskommune for sitt område)", "entall": "fylkeskommunene",
     "type": "http://purl.org/adms/publishertype/RegionalAuthority", "se_ogsa": None},
    {"gruppe": "statsforvalter", "oversikt": "gruppetjenester/statsforvalter/oversikt.json",
     "side": "gruppetjenester/?gruppe=statsforvalter#m-{id}", "tittel": "Statsforvalterne",
     "etikett": "Statsforvalterne (hvert embete for sitt område)", "entall": "statsforvalterne",
     "type": "http://purl.org/adms/publishertype/RegionalAuthority", "se_ogsa": BASE + "katalog/tjenester/aktorer/klasse/statsforvalter"},
]
PER_GRUPPE = {g["gruppe"]: g for g in GRUPPER}

KONTEKST = {
    "cpsv": "http://purl.org/vocab/cpsv#",
    "cpsvno": "https://data.norge.no/vocabulary/cpsvno#",
    "cv": "http://data.europa.eu/m8g/",
    "dct": "http://purl.org/dc/terms/",
    "eli": "http://data.europa.eu/eli/ontology#",
    "owl": "http://www.w3.org/2002/07/owl#",
    "rdfs": "http://www.w3.org/2000/01/rdf-schema#",
    "skos": "http://www.w3.org/2004/02/skos/core#",
    "xsd": "http://www.w3.org/2001/XMLSchema#",
}
PLIKTART = {"plikt": "Lovpålagt", "kompetanse": "Kompetanse (myndigheten velger)", "tillegg": "Ikke lovpålagt"}
STATUSTEKST = {"gjeldende": "Gjeldende", "flyttet": "Flyttet", "avviklet": "Avviklet"}


class Stopp(Exception):
    """Registeret ville blitt brutt. Ingenting er skrevet."""


def nokkel_for(fasit_id):
    """Nøkkelen i URI-en. Brukes bare når en id får URI for første gang; deretter leses nøkkelen fra registeret."""
    n = fasit_id.replace(":", "-")
    if not NOKKEL.match(n):
        raise Stopp(f"Id-en «{fasit_id}» gir nøkkelen «{n}», som ikke er en slug (a–z, 0–9 og bindestrek).")
    return n


def som_uri(iri):
    """Prosentkoder en IRI (RFC 3986, UTF-8, store heksadesimaler), som ApenTjenestekatalogJsonLd.SomUri. «%» kodes ikke på nytt."""
    return quote(iri, safe=":/?#[]@!$&'()*+,;=%-._~")


def les(sti):
    return json.loads(Path(sti).read_text(encoding="utf-8"))


def tekst(verdi):
    return {"@language": "nb", "@value": verdi}


def gjeldende_tjenester():
    """Alt som skal ha URI nå, og kandidatene som er tatt ut (for grunnen når en tjeneste med URI forsvinner)."""
    gjenbruk = {m["id"]: m["gjenbruk"] for m in les(FASIT / "kommune-mastere.json")["mastere"] if m.get("gjenbruk")}
    naa, tatt_ut = [], {}
    for g in GRUPPER:
        o = les(NETTSIDE / "data" / g["oversikt"])
        # Mottakeren av en flyttet master (navn, organisasjonsnummer, fasitfil og id) står bare i fasitfila; oversikten har navnet.
        til = {f["id"]: f.get("til") for f in les(FASIT / f"{g['gruppe']}-mastere.json").get("flyttede") or []}
        for art, liste in (("master", o["mastere"]), ("tilleggstype", o["tilleggstyper"])):
            for m in liste:
                naa.append({"gruppe": g["gruppe"], "art": art, "status": "gjeldende", "kilde": m, "gjenbruk": gjenbruk.get(m["id"])})
        for f in o.get("flyttede") or []:
            f = dict(f, til=til.get(f["id"]) or f.get("til"))
            naa.append({"gruppe": g["gruppe"], "art": "master" if not re.match(r"^[a-z]+-t:", f["id"]) else "tilleggstype",
                        "status": "flyttet", "kilde": f, "gjenbruk": None})
        for x in o.get("ikke_mastere") or []:
            tatt_ut[x["id"]] = x
    ider = [t["kilde"]["id"] for t in naa]
    dubletter = sorted({i for i in ider if ider.count(i) > 1})
    if dubletter:
        raise Stopp(f"Samme id i flere lister: {', '.join(dubletter)}.")
    return naa, tatt_ut


def pliktart(t):
    k = t["kilde"]
    if t["art"] == "tilleggstype":
        return "tillegg"
    return k.get("pliktart")


def oppdater_register(gammelt, naa, tatt_ut, dato):
    """Slår sammen registeret med fasiten. Returnerer de nye postene og en liste over endringene."""
    poster = [dict(p) for p in gammelt.get("tjenester", [])]
    per_id = {p["fasit_id"]: p for p in poster}
    per_nokkel = {p["nokkel"]: p for p in poster}
    neste = gammelt.get("neste_lopenummer", 1)
    endringer = []
    sett = set()
    for t in naa:
        k = t["kilde"]
        fid = k["id"]
        sett.add(fid)
        p = per_id.get(fid)
        if p is None:
            n = nokkel_for(fid)
            if n in per_nokkel:
                raise Stopp(f"Nøkkelen «{n}» for «{fid}» er brukt før av «{per_nokkel[n]['fasit_id']}». En URI gjenbrukes aldri (docs/43 §3).")
            p = {"lopenummer": neste, "uri": TJ_BASE + n, "nokkel": n, "fasit_id": fid, "opprettet": dato, "status": t["status"],
                 "status_endret": None, "tidligere_titler": []}
            neste += 1
            poster.append(p)
            per_id[fid] = p
            per_nokkel[n] = p
            endringer.append(f"ny: {n}")
        if p.get("gruppe") and p["gruppe"] != t["gruppe"]:
            # Id-ene har gruppeprefiks (fk:, sf:), så dette skal ikke skje. Skjer det, er det en ny tjeneste med gammel id.
            raise Stopp(f"«{fid}» har byttet gruppe fra {p['gruppe']} til {t['gruppe']}. Gi den nye tjenesten en ny id.")
        if p.get("tittel") and p["tittel"] != k["tittel"]:
            p["tidligere_titler"] = p.get("tidligere_titler", []) + [p["tittel"]]
            endringer.append(f"ny tittel: {p['nokkel']}")
        if p["status"] != t["status"]:
            endringer.append(f"status {p['status']} -> {t['status']}: {p['nokkel']}")
            p["status"] = t["status"]
            p["status_endret"] = dato
        p.update({"gruppe": t["gruppe"], "art": t["art"], "pliktart": pliktart(t), "tittel": k["tittel"]})
        p["side"] = BASE + PER_GRUPPE[t["gruppe"]]["side"].format(id=fid)
        p["merknad"] = k.get("grunn") if t["status"] == "flyttet" else None
        p["flyttet_til"] = dict(k["til"]) if t["status"] == "flyttet" and isinstance(k.get("til"), dict) else (
            {"navn": k.get("til")} if t["status"] == "flyttet" and k.get("til") else None)
        p["erstattet_av"] = None
        p["gjenbruk"] = t["gjenbruk"]
    for p in poster:
        til = p.get("flyttet_til")
        if til and til.get("id") in per_id:
            # Mottakeren er selv en master med URI (for eksempel en kommunemaster).
            til["uri"] = per_id[til["id"]]["uri"]
    for p in poster:
        if p["fasit_id"] in sett:
            continue
        # Borte fra fasiten: avviklet, aldri slettet. Grunnen hentes fra kandidatene som er tatt ut, når den står der.
        x = tatt_ut.get(p["fasit_id"])
        if p["status"] != "avviklet":
            endringer.append(f"status {p['status']} -> avviklet: {p['nokkel']}")
            p["status"] = "avviklet"
            p["status_endret"] = dato
        if x:
            p["merknad"] = x.get("grunn")
            under = per_id.get(x.get("under") or "")
            p["erstattet_av"] = under["uri"] if under else None
        elif not p.get("merknad"):
            p["merknad"] = "Ikke lenger i fasitfila, og ikke blant kandidatene som er tatt ut."
    poster.sort(key=lambda p: p["lopenummer"])
    return poster, neste, endringer


def sjekk_register(poster, neste):
    """Det testen TjenesteUriRegisterTests også sjekker. Brytes en av dem, skrives ingenting."""
    if [p["lopenummer"] for p in poster] != list(range(1, len(poster) + 1)) or neste != len(poster) + 1:
        raise Stopp("Løpenumrene har hull. En post er slettet fra registeret, og det er ikke lov (docs/43 §3).")
    for felt in ("uri", "nokkel", "fasit_id"):
        verdier = [p[felt] for p in poster]
        if len(set(verdier)) != len(verdier):
            raise Stopp(f"Feltet «{felt}» er ikke unikt i registeret.")
    for p in poster:
        if p["uri"] != TJ_BASE + p["nokkel"] or not NOKKEL.match(p["nokkel"]) or p["status"] not in STATUSER:
            raise Stopp(f"Posten «{p['fasit_id']}» bryter mønsteret.")


def hjemmelnoder(kilde):
    noder = []
    for h in kilde.get("hjemler") or []:
        if not h.get("eli"):
            continue
        iri = som_uri(h["eli"])
        node = {"@id": iri, "@type": "eli:LegalResource", "dct:identifier": iri, "dct:title": tekst(h["etikett"])}
        if "/§" in h["eli"] or "/%C2%A7" in iri:
            node["eli:is_part_of"] = {"@id": som_uri(h["eli"].split("/§")[0])}
        noder.append(node)
    return noder


def gruppenode(g):
    node = {"@id": GR_BASE + g["gruppe"], "@type": "cv:PublicOrganisation", "dct:identifier": g["gruppe"],
            "skos:prefLabel": tekst(g["etikett"]), "dct:type": {"@id": g["type"]}, "dct:spatial": {"@id": NOR}}
    if g["se_ogsa"]:
        node["rdfs:seeAlso"] = {"@id": g["se_ogsa"]}
    return node


def myndighet(p, kilde):
    """Sentraliserte oppgaver (docs/42 avgjørelse 6) har embetene som myndighet. Ellers er det gruppen."""
    embeter = [e for e in ((kilde.get("sentralisert") or {}).get("embeter") or []) if e.get("orgnr")]
    if embeter:
        return [{"@id": ORGKATALOG + e["orgnr"], "@type": "cv:PublicOrganisation", "dct:identifier": e["orgnr"],
                 "skos:prefLabel": tekst(e["navn"]), "dct:spatial": {"@id": NOR}} for e in embeter]
    return [gruppenode(PER_GRUPPE[p["gruppe"]])]


def katalog_lenke(gjenbruk):
    """En master som er samme rad som en tjeneste i den åpne katalogen (docs/38), peker dit med rdfs:seeAlso."""
    if not gjenbruk or not gjenbruk.startswith("sykt-barn.json:"):
        return None
    tid = gjenbruk.split(":", 1)[1]
    return BASE + f"katalog/tjenester/{tid}.jsonld" if (KATALOG / f"{tid}.jsonld").exists() else None


def tjenestenode(p, kilde):
    o = {"@context": KONTEKST, "@id": p["uri"], "@type": "cpsv:PublicService", "dct:identifier": p["nokkel"],
         "dct:title": tekst(p["tittel"])}
    if kilde.get("formal"):
        o["dct:description"] = tekst(kilde["formal"])
    o["dct:issued"] = {"@type": "xsd:date", "@value": p["opprettet"]}
    o["dct:license"] = {"@id": LISENS_IRI}
    o["dct:language"] = [{"@id": NOB}]
    o["dct:spatial"] = [{"@id": NOR}]
    if p["status"] == "gjeldende":
        # En flyttet eller avviklet tjeneste har ingen myndighet i gruppen lenger; mottakeren står i rdfs:seeAlso og i historyNote.
        aut = myndighet(p, kilde)
        o["cv:hasCompetentAuthority"] = aut
        o["cv:ownedBy"] = [{"@id": a["@id"]} for a in aut]
    hj = hjemmelnoder(kilde)
    if hj:
        o["cv:hasLegalResource"] = hj
    if kilde.get("resultat"):
        o["cpsvno:hasPossibleOutput"] = [{"@type": "cpsvno:PossibleOutput", "dct:title": tekst(kilde["resultat"]),
                                          "dct:description": tekst(kilde["resultat"])}]
    if p["tidligere_titler"]:
        o["skos:hiddenLabel"] = [tekst(t) for t in p["tidligere_titler"]]
    se = [{"@id": p["side"]}]
    if katalog_lenke(p.get("gjenbruk")):
        se.append({"@id": katalog_lenke(p["gjenbruk"])})
    if p["status"] != "gjeldende":
        o["owl:deprecated"] = True
        # Uten status_endret hadde tjenesten alt denne statusen da URI-en ble laget; datoen for flyttingen står da i merknaden.
        naar = f" {p['status_endret']}" if p["status_endret"] else ""
        o["skos:historyNote"] = tekst(f"{STATUSTEKST[p['status']]}{naar}. {p.get('merknad') or ''}".strip())
        if p.get("erstattet_av"):
            o["dct:isReplacedBy"] = {"@id": p["erstattet_av"]}
        til = p.get("flyttet_til") or {}
        if til.get("uri"):
            se.append({"@id": til["uri"]})
        if til.get("organisasjonsnummer"):
            se.append({"@id": ORGKATALOG + til["organisasjonsnummer"]})
    o["rdfs:seeAlso"] = se
    return o


# ---------------------------------------------------------------------------------------------------------------------------------------
# HTML. Samme hode, meny og fot som de andre sidene; ingen skript, så sida virker uten JavaScript.

def e(s):
    return html.escape(str(s), quote=True)


MENY = [("", "Forside"), ("rettskilder/", "Rettskilder"), ("virksomheter/", "Virksomheter"), ("aktorer/", "Aktører"), ("grupper/", "Grupper"),
        ("koblinger/", "Koblinger"), ("kjeden/", "Kjeden"), ("strukturmodell/", "Strukturmodellen"), ("funn/", "Funn til vurdering"),
        ("profil/", "Profilforslag"), ("pilot-barnehageloven/", "Pilot"), ("begreper/", "Begreper"), ("om/", "Om")]


def side(tittel, beskrivelse, kanonisk, innhold, jsonld=None, alternativ=None, rot="../../"):
    meny = "\n".join(f'      <a href="{rot}{h}">{e(t)}</a>' for h, t in MENY)
    fotmeny = "\n".join(f'        <li><a href="{rot}{h}">{e(t)}</a></li>' for h, t in MENY)
    ld = ""
    if jsonld is not None:
        # «</» kan ikke stå i et skript-element; JSON tåler «<\/».
        ld = '<script type="application/ld+json">\n' + json.dumps(jsonld, ensure_ascii=False, indent=2).replace("</", "<\\/") + "\n</script>\n"
    alt = f'<link rel="alternate" type="application/ld+json" href="{e(alternativ)}">\n' if alternativ else ""
    return f"""<!DOCTYPE html>
<html lang="nb">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{e(tittel)} — DigRett showcase</title>
<meta name="description" content="{e(beskrivelse)}">
<link rel="canonical" href="{e(kanonisk)}">
{alt}<link rel="icon" href="{rot}assets/favicon.svg" type="image/svg+xml">
<link rel="stylesheet" href="{rot}assets/css/fonts.css">
<link rel="stylesheet" href="{rot}assets/css/vendor/designsystemet.css">
<link rel="stylesheet" href="{rot}assets/css/vendor/designsystemet-theme.css">
<link rel="stylesheet" href="{rot}assets/css/site.css">
{ld}<style>
  .uri-tabell th{{ width: 14rem; }}
  .uri-tabell .meta, .data-table .meta{{ display:block; }}
  .uri-tabell code, .data-table code{{ overflow-wrap:anywhere; }}
  .spor-banner{{ display:flex; flex-direction:column; gap: var(--ds-size-1); padding: var(--ds-size-3) var(--ds-size-4); margin-block: var(--ds-size-4);
    border-radius: var(--ds-border-radius-md); background: var(--ds-color-warning-surface-tinted); border:1px solid var(--ds-color-warning-border-default); }}
</style>
</head>
<body>
<!-- Generert av nettside/tools/eksporter-tjeneste-uri.py (docs/43). Ikke rediger for hånd. -->
<a class="ds-link skip-to-content" href="#main">Hopp til innhold</a>

<header class="site-header">
  <div class="wrap">
    <a class="brand plain" href="{rot}">
      <span class="brand__mark" aria-hidden="true">DR</span>
      <span class="brand__text">
        <span class="brand__title">DigRett</span>
        <span class="brand__subtitle">Digital rettsstat — showcase</span>
      </span>
    </a>
    <nav class="main-nav" aria-label="Hovedmeny">
{meny}
    </nav>
  </div>
</header>

<main id="main">
{innhold}
</main>

<footer class="site-footer">
  <div class="wrap">
    <div>
      <h3>Om nettstedet</h3>
      <p style="font-size:var(--ds-body-sm-font-size); color:var(--ds-color-text-subtle); max-width:32ch; margin:0;">Midlertidig showcase av <strong>DigRett</strong>, ikke selve produktet. Kildekode: <a href="https://github.com/FinnurO/regel-ide" target="_blank" rel="noopener">regel-ide</a>.</p>
    </div>
    <div>
      <h3>Sider</h3>
      <ul>
{fotmeny}
      </ul>
    </div>
    <div>
      <h3>Kildekode</h3>
      <ul>
        <li><a href="https://github.com/FinnurO/regel-ide" target="_blank" rel="noopener">FinnurO/regel-ide</a></li>
        <li><a href="https://github.com/FinnurO/regel-ide/blob/HEAD/nettside/data/README.md" target="_blank" rel="noopener">Datakontrakt</a></li>
      </ul>
    </div>
    <p class="fine">Lisens NLOD 2.0. Generert fra fasitfilene i repoet, ikke sanntid.</p>
  </div>
</footer>
</body>
</html>
"""


def pill(tekst_, tone="neutral", title=None):
    t = f' title="{e(title)}"' if title else ""
    return f'<span class="pill" data-tone="{tone}"{t}>{e(tekst_)}</span>'


LOVDATA_ELI = re.compile(r"^https://lovdata\.no/eli/(lov|forskrift)/(\d{4})/(\d{2})/(\d{2})(?:/(\d+))?/nor(/§[^/]+)?")


def lovdata_lenke(eli):
    """Samme regel som DigRettSite.lovdataLenke i assets/js/common.js (lenken de andre sidene viser). Ukjent form: adressen uendret."""
    m = LOVDATA_ELI.match(eli)
    if not m:
        return eli
    type_, aar, mnd, dag, lopenr, paragraf = m.groups()
    dato = f"{aar}-{mnd}-{dag}" + (f"-{lopenr}" if lopenr else "")
    return f"https://lovdata.no/dokument/{'NL' if type_ == 'lov' else 'SF'}/{type_}/{dato}{paragraf or ''}"


def tjenesteside(p, kilde):
    g = PER_GRUPPE[p["gruppe"]]
    node = tjenestenode(p, kilde)
    art = "Tilleggstjeneste" if p["art"] == "tilleggstype" else "Mastertjeneste"
    rader = [("URI", f"<code>{e(p['uri'])}</code>"),
             ("Nøkkel", f"<code>{e(p['nokkel'])}</code><span class=\"meta\">Id i fasitfila: <code>{e(p['fasit_id'])}</code></span>"),
             ("Status", pill(STATUSTEKST[p["status"]]) + (f"<span class=\"meta\">Siden {e(p['status_endret'])}</span>" if p["status_endret"] else "")),
             ("Gruppe", f'<a href="../gruppe/{e(g["gruppe"])}">{e(g["tittel"])}</a><span class="meta"><code>{e(GR_BASE + g["gruppe"])}</code></span>'),
             ("Pliktart", e(PLIKTART.get(p["pliktart"], p["pliktart"] or "Ikke oppgitt i fasitfila")))]
    if kilde.get("formal"):
        rader.append(("Formål", e(kilde["formal"])))
    if kilde.get("resultat"):
        rader.append(("Resultat", e(kilde["resultat"])))
    hjemmel = kilde.get("hjemmel") or kilde.get("hjemmel_tekst")
    if hjemmel:
        lenker = " · ".join(f'<a href="{e(lovdata_lenke(h["eli"]))}" target="_blank" rel="noopener">{e(h["etikett"])}</a>'
                            for h in kilde.get("hjemler") or [] if h.get("eli"))
        rader.append(("Hjemmel", e(hjemmel) + (f'<span class="meta">Lovdata: {lenker}</span>' if lenker else "")))
    embeter = [x for x in ((kilde.get("sentralisert") or {}).get("embeter") or [])]
    if embeter:
        rader.append(("Sentralisert til", e(", ".join(x["navn"] for x in embeter))))
    if p["status"] != "gjeldende":
        til = p.get("flyttet_til") or {}
        if til.get("navn"):
            lenke = f'<span class="meta">Se <a href="{e(til["uri"].rsplit("/", 1)[1])}">{e(til["uri"])}</a></span>' if til.get("uri") else ""
            orgnr = f'<span class="meta">Org.nr. {e(til["organisasjonsnummer"])}</span>' if til.get("organisasjonsnummer") else ""
            rader.append(("Flyttet til", e(til["navn"]) + orgnr + lenke))
        if p.get("merknad"):
            rader.append(("Grunn", e(p["merknad"])))
        if p.get("erstattet_av"):
            n = p["erstattet_av"].rsplit("/", 1)[1]
            rader.append(("Erstattet av", f'<a href="{e(n)}"><code>{e(p["erstattet_av"])}</code></a>'))
    if p["tidligere_titler"]:
        rader.append(("Tidligere titler", e("; ".join(p["tidligere_titler"]))))
    rader.append(("URI-en laget", e(p["opprettet"])))
    kl = katalog_lenke(p.get("gjenbruk"))
    if kl:
        rader.append(("Også i", f'<a href="../../katalog/tjenester/{e(kl.rsplit("/", 1)[1])}">den åpne tjenestekatalogen</a> (samme tjeneste)'))
    tabell = "\n".join(f"      <tr><th scope=\"row\">{t}</th><td>{v}</td></tr>" for t, v in rader)
    oversikt = "../../" + g["side"].format(id=p["fasit_id"])
    if p["status"] == "gjeldende":
        statuslinje = f'Tjenesten er gjeldende. Se den i <a href="{e(oversikt)}">oversikten over {e(g["entall"])}s tjenester</a>.'
    elif p["status"] == "flyttet":
        statuslinje = "Tjenesten er flyttet til en annen aktør og er ikke lenger en master for gruppen. URI-en gjelder fortsatt og peker hit."
    else:
        statuslinje = "Tjenesten er avviklet som master. URI-en gjelder fortsatt og peker hit. Den blir aldri brukt om noe annet."
    innhold = f"""  <div class="wrap page-head">
    <span class="eyebrow">{e(art)} for {e(g["entall"])}</span>
    <h1>{e(p["tittel"])}</h1>
    <p class="lead">{statuslinje}</p>
  </div>
  <div class="wrap">
    <div class="spor-banner" data-spor="ki" role="status">
      <strong>KI-sporet: maskinelt laget, ikke kvalitetssikret.</strong>
      <span class="meta">Masterne er maskinelle forslag, og ingenting er godkjent av et menneske. Målingene står i oversikten.</span>
    </div>
    <table class="ds-table data-table uri-tabell">
      <tbody>
{tabell}
      </tbody>
    </table>
    <p class="fine">Maskinlesbar: <a href="{e(p['nokkel'])}.jsonld">{e(p['nokkel'])}.jsonld</a> (CPSV-AP-NO, JSON-LD). Alle URI-ene: <a href="./">lista</a> og
      <a href="../../data/mastertjenester/uri.json">uri.json</a>. URI-en gjenbrukes aldri: <a href="{DOCS}">regelen</a>.</p>
  </div>"""
    return side(f"{p['tittel']} (stabil URI)", kilde.get("formal") or p["tittel"], p["uri"], innhold, jsonld=node,
                alternativ=f"{p['nokkel']}.jsonld"), node


def indeksside(poster):
    rader = []
    for p in poster:
        g = PER_GRUPPE[p["gruppe"]]
        rader.append(f'      <tr id="{e(p["nokkel"])}"><td><a href="{e(p["nokkel"])}">{e(p["tittel"])}</a><span class="meta"><code>{e(p["uri"])}</code></span></td>'
                     f'<td>{e(g["tittel"])}</td><td>{e(PLIKTART.get(p["pliktart"], p["pliktart"] or ""))}</td><td>{pill(STATUSTEKST[p["status"]])}</td></tr>')
    teller = {g["gruppe"]: sum(1 for p in poster if p["gruppe"] == g["gruppe"]) for g in GRUPPER}
    tekst_teller = ", ".join(f'{teller[g["gruppe"]]} for {g["entall"]}' for g in GRUPPER)
    innhold = f"""  <div class="wrap page-head">
    <span class="eyebrow">Stabile URI-er</span>
    <h1>Mastertjenestene med stabile URI-er</h1>
    <p class="lead">Hver felles tjeneste for kommunene, fylkeskommunene og statsforvalterne har en URI som andre kan lenke til. URI-en endres ikke når
      navnet endres, og den gjenbrukes aldri. En tjeneste som flyttes eller avvikles, beholder URI-en sin med status.</p>
  </div>
  <div class="wrap">
    <p>Mønsteret er <code>{TJ_BASE}&lt;nøkkel&gt;</code>. Adressen gir en side, og <code>&lt;nøkkel&gt;.jsonld</code> gir tjenesten som CPSV-AP-NO.
      Hele lista er i <a href="../../data/mastertjenester/uri.json">uri.json</a>. Det er {len(poster)} URI-er: {tekst_teller}.
      <a href="{DOCS}">Regelen og mønsteret</a> står i docs/43.</p>
    <p>Appen viser URI-en på tjenestesiden og i listene over mastere og instanser, som lenke med en knapp som kopierer den. En kommunes egen
      tjeneste (instansen) viser masterens URI som «Felles tjeneste». En flyttet eller avviklet tjeneste har status og grunn også der.</p>
    <table class="ds-table data-table">
      <thead><tr><th>Tjeneste og URI</th><th>Gruppe</th><th>Pliktart</th><th>Status</th></tr></thead>
      <tbody>
{chr(10).join(rader)}
      </tbody>
    </table>
  </div>"""
    return side("Stabile URI-er for mastertjenestene", "Stabile URI-er for de felles tjenestene til kommunene, fylkeskommunene og statsforvalterne.",
                TJ_BASE, innhold)


def gruppeside(g, poster):
    node = dict(gruppenode(g))
    node = {"@context": KONTEKST, **node}
    mine = [p for p in poster if p["gruppe"] == g["gruppe"]]
    rader = "\n".join(f'      <li><a href="../tjeneste/{e(p["nokkel"])}">{e(p["tittel"])}</a> {pill(STATUSTEKST[p["status"]]) if p["status"] != "gjeldende" else ""}</li>'
                      for p in mine)
    oversikt = "../../" + g["side"].split("#")[0]
    innhold = f"""  <div class="wrap page-head">
    <span class="eyebrow">Gruppe</span>
    <h1>{e(g["tittel"])}</h1>
    <p class="lead">{e(g["etikett"])}. Gruppen er ansvarlig myndighet for mastertjenestene under, med mindre en oppgave er lagt til bestemte embeter.</p>
  </div>
  <div class="wrap">
    <p class="fine">URI: <code>{e(GR_BASE + g["gruppe"])}</code>. Maskinlesbar: <a href="{e(g["gruppe"])}.jsonld">{e(g["gruppe"])}.jsonld</a>.
      Se også <a href="{e(oversikt)}">oversikten over {e(g["entall"])}s tjenester</a> og <a href="../tjeneste/">alle URI-ene</a>.</p>
    <h2>{len(mine)} tjenester</h2>
    <ul>
{rader}
    </ul>
  </div>"""
    return side(g["tittel"] + " (gruppe)", g["etikett"], GR_BASE + g["gruppe"], innhold, jsonld=node, alternativ=f"{g['gruppe']}.jsonld"), node


def sjekk_navn(tekst_, hvor):
    if SPERRET.search(ADRESSER.sub("", tekst_)):
        raise Stopp(f"Personnavn i {hvor}. Ingenting er skrevet.")


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--dato", default=datetime.date.today().isoformat(), help="Dato for nye URI-er og statusendringer (ÅÅÅÅ-MM-DD).")
    a = ap.parse_args()
    gammelt = les(REGISTER) if REGISTER.exists() else {}
    naa, tatt_ut = gjeldende_tjenester()
    poster, neste, endringer = oppdater_register(gammelt, naa, tatt_ut, a.dato)
    sjekk_register(poster, neste)
    kilde_per_id = {t["kilde"]["id"]: t["kilde"] for t in naa}

    filer = {}
    for p in poster:
        kilde = kilde_per_id.get(p["fasit_id"], {"tittel": p["tittel"]})
        htm, node = tjenesteside(p, kilde)
        filer[SIDER_TJ / f"{p['nokkel']}.html"] = htm
        filer[SIDER_TJ / f"{p['nokkel']}.jsonld"] = json.dumps(node, ensure_ascii=False, indent=2) + "\n"
    filer[SIDER_TJ / "index.html"] = indeksside(poster)
    for g in GRUPPER:
        htm, node = gruppeside(g, poster)
        filer[SIDER_GR / f"{g['gruppe']}.html"] = htm
        filer[SIDER_GR / f"{g['gruppe']}.jsonld"] = json.dumps(node, ensure_ascii=False, indent=2) + "\n"

    teller = {g["gruppe"]: {s: sum(1 for p in poster if p["gruppe"] == g["gruppe"] and p["status"] == s) for s in STATUSER} for g in GRUPPER}
    register = {
        "lisens": LISENS,
        "beskrivelse": "Stabile URI-er for de felles mastertjenestene til kommunene, fylkeskommunene og statsforvalterne, og tilleggstypene "
                       "deres (docs/43). Hver URI gir en side; <uri>.jsonld gir tjenesten som CPSV-AP-NO.",
        "monster": TJ_BASE + "{nokkel}",
        "nokkelregel": "Id-en i fasitfila med «:» byttet til «-», laget én gang når tjenesten får URI. Nøkkelen følger ikke tittelen og har "
                       "verken aktør eller gruppe i seg.",
        "regel": "En URI gjenbrukes aldri. Registeret er bare til å legge til. En tjeneste som flyttes eller avvikles, beholder URI-en sin med "
                 "status «flyttet» eller «avviklet», dato og grunn.",
        "statuser": {"gjeldende": "Master eller tilleggstype i fasitfila.",
                     "flyttet": "Tatt ut av gruppen fordi en annen aktør har oppgaven (fasitfilas «flyttede»).",
                     "avviklet": "Ikke lenger i fasitfila (tatt ut, slått sammen eller fjernet). «erstattet_av» peker på masteren den er slått "
                                 "sammen med, når det står i fasitfila."},
        "generert_av": "nettside/tools/eksporter-tjeneste-uri.py",
        "neste_lopenummer": neste,
        "teller": teller,
        "grupper": [{"gruppe": g["gruppe"], "uri": GR_BASE + g["gruppe"], "tittel": g["tittel"]} for g in GRUPPER],
        "tjenester": [{k: p.get(k) for k in ("lopenummer", "uri", "nokkel", "fasit_id", "gruppe", "art", "pliktart", "tittel", "status",
                                             "opprettet", "status_endret", "merknad", "flyttet_til", "erstattet_av", "tidligere_titler",
                                             "side", "gjenbruk")}
                      | {"jsonld": p["uri"] + ".jsonld"} for p in poster],
    }
    filer[REGISTER] = json.dumps(register, ensure_ascii=False, indent=1) + "\n"
    for sti, innhold in filer.items():
        sjekk_navn(innhold, sti.relative_to(ROT).as_posix())

    # Filer i id/tjeneste som ikke hører til en post, er laget for hånd eller av en eldre versjon. De slettes ikke; de meldes.
    ukjente = sorted(f.name for f in SIDER_TJ.glob("*") if SIDER_TJ.exists() and (SIDER_TJ / f.name) not in filer)
    for sti, innhold in filer.items():
        sti.parent.mkdir(parents=True, exist_ok=True)
        with open(sti, "w", encoding="utf-8", newline="\n") as f:
            f.write(innhold)
    print(f"{len(poster)} URI-er ({', '.join(f'{g}: {sum(t.values())}' for g, t in teller.items())}); "
          f"status: {', '.join(f'{s} {sum(t[s] for t in teller.values())}' for s in STATUSER)}.")
    print(f"{len(endringer)} endringer mot forrige register" + (": " + "; ".join(endringer[:10]) + (" …" if len(endringer) > 10 else "") if endringer else "."))
    if ukjente:
        print("Ukjente filer i nettside/id/tjeneste (ikke slettet): " + ", ".join(ukjente))


if __name__ == "__main__":
    try:
        main()
    except Stopp as feil:
        print(f"Stopp: {feil}", file=sys.stderr)
        sys.exit(1)

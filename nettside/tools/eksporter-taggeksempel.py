#!/usr/bin/env python3
"""
Eksporterer nettside/data/rettskilder/tagg-eksempler.json: lovteksten til noen få utvalgte rettskilder med taggene for aktører og
begreper, koblingene (strukturkantene) i samme ledd og tallene for hvor godt taggingen dekker korpuset.

Brukes av nettside/rettskilder/eksempel/. Oppdraget 2026-12-18 («finn et eksempel der flere aktører er tagget og med begreper»).

Hvorfor SQL og ikke API-et som resten av eksporten (eksporter-data.ps1)?
  GET /api/rettskilder/{id}/tagger gir bare taggene til den innloggede brukerens egen virksomhet (taggene er en virksomhets arbeidsprodukt),
  og det finnes ingen endepunkt som gir taggene sammen med koblingene i leddet. Scriptet leser derfor basen direkte, og BARE med SELECT.
  Det skriver aldri til basen.

Kjøring (fra repo-roten, Postgres i podman-containeren regel-ide-postgres-1):
  python -I nettside/tools/eksporter-taggeksempel.py
  python -I nettside/tools/eksporter-taggeksempel.py --container regel-ide-postgres-1 --database regelide

[ENDRET, oppdraget 2026-12-18 «tagg alt», docs/39 §6] Med --api (og --bruker-id) leses i tillegg tre ting fra API-et, så nettsiden viser det samme
som appen: hva en generisk omtale betyr i leddet (GET /api/rettskilder/{id}/generiske-tagger: bindingen eller standardregelen, ellers «binding
mangler»), hvem som har ansvaret for et aktørnavn nå (GET /api/rettskilder/{id}/tagger/oppslag: etterfølgeren når aktøren er utgått) og medlemmene
av en klasse med utledet medlemskap (GET /api/gruppebegrep/{id}/utledet-medlemskap, klassen «kommune»). Hver klasse, rolle, gruppe og hvert område
som er tagget i eksemplene, får en fil under data/klasser/ med medlemmene, som siden klasser/ viser. Taggens kilde (manuell, fasit, mønster, KI eller
forekomst) leses fra tekst_tagger.kilde.

  python -I nettside/tools/eksporter-taggeksempel.py --database regelide --api http://localhost:5187 --bruker-id <id>

Eksemplene velges med ELI, ikke database-id, så de virker mot en annen base. Personvern: hvem som opprettet en tagg eller en kant, er ikke
med (feltene opprettet_av/sist_endret_av inneholder personnavn i dev-miljøet). Eieren av taggen er en virksomhet, og den er med.
"""
import argparse
import datetime
import json
import os
import subprocess
import sys

EKSEMPLER = [
    {
        "nokkel": "samisk-forvaltningsomrade",
        "eli": "https://lovdata.no/eli/forskrift/2005/06/17/657/nor",
        "kortnavn": "Forskrift om forvaltningsområdet for samiske språk",
        "hvorfor": "Kommunene og fylkeskommunene er nevnt med navn, og de tre klassene og forvaltningsområdet er tagget som begreper. "
                   "Her ser du hvordan en tagg binder et navn i teksten til en bestemt aktør, og hvordan aktøren blir medlem av en klasse.",
    },
    {
        "nokkel": "sameloven",
        "eli": "https://lovdata.no/eli/lov/1987/06/12/56/nor",
        "kortnavn": "Sameloven",
        "hvorfor": "Loven viser flest typer tagger og flest kilder: begreper i § 3-1, Kongen fra fasiten, Sametinget fra mønstrene i KI-sveipet, "
                   "Husleietvistutvalget fra Forvaltningsdatabasen-sveipet og «regjeringen» som generisk omtale. Den viser også hullene: "
                   "ord som ikke er tagget ennå, og tagger uten kobling.",
    },
    {
        "nokkel": "barnehageloven",
        "eli": "https://lovdata.no/eli/lov/2005/06/17/64/nor",
        "kortnavn": "Barnehageloven",
        "hvorfor": "Loven viser klassene og de generiske omtalene: «kommunen» og «kommunene», «departementet» og «statsforvalteren». "
                   "Klikk på «kommune» for å komme til klassen med alle kommunene, og på «departementet» for å se hvilket departement som menes, "
                   "eller at bindingen mangler. Ordene loven definerer i § 2 a og § 6, er tagget som begreper fra begrepsforekomstene.",
    },
]

# Kildene til korpustallene for sveipet (docs/37 §12.2) står i dokumentet; her telles det som faktisk er i basen.
SQL_DEKNING = r"""
with g as (select t.* from tekst_tagger t where t.entitetsstatus = 'gjeldende'),
p as (select "Id" from rettskilder where entitetsstatus = 'gjeldende' and importrolle = 'primaer' and kildetype in ('Lov','Forskrift'))
select json_build_object(
  'primaereLoverOgForskrifter', (select count(*) from p),
  'primaereLedd', (select count(*) from rettskilde_noder n join p on p."Id" = n.rettskilde_id
                   where n.entitetsstatus = 'gjeldende' and n.node_type in ('ledd','punkt') and not n.opphevet and not n.er_merknad),
  'taggerAktor', (select count(*) from g where kind = 'virksomhet'),
  'taggerAktorGenerisk', (select count(*) from g join begreper b on b."Id" = g.ref_id where g.kind = 'virksomhet' and b.navneformgrunn = 'generisk'),
  'aktorerTagget', (select count(distinct b.virksomhet_referanse_id) from g join begreper b on b."Id" = g.ref_id where g.kind = 'virksomhet'),
  'taggerBegrep', (select count(*) from g where kind = 'begrep'),
  'begreperTagget', (select count(distinct ref_id) from g where kind = 'begrep'),
  'taggerAndre', (select count(*) from g where kind not in ('virksomhet','begrep')),
  'taggerPerKilde', (select json_object_agg(coalesce(kilde, 'null'), n) from (select kilde, count(*) n from g group by 1) x),
  'rettskilderMedAktor', (select count(distinct rettskilde_id) from g where kind = 'virksomhet'),
  'leddMedAktor', (select count(*) from (select distinct rettskilde_id, node_eid from g where kind = 'virksomhet') x),
  'rettskilderMedBegrep', (select count(distinct rettskilde_id) from g where kind = 'begrep'),
  'leddMedBegrep', (select count(*) from (select distinct rettskilde_id, node_eid from g where kind = 'begrep') x),
  'rettskilderMedBegge', (select count(*) from (select rettskilde_id from g group by 1
                          having bool_or(kind = 'virksomhet') and bool_or(kind = 'begrep')) x),
  'leddMedBegge', (select count(*) from (select rettskilde_id, node_eid from g group by 1, 2
                   having bool_or(kind = 'virksomhet') and bool_or(kind = 'begrep')) x),
  'taggerOverlapper', (select count(*) from g a join g b on a.rettskilde_id = b.rettskilde_id and a.node_eid = b.node_eid and a."Id" < b."Id"
                       and a.start_offset < b.end_offset and b.start_offset < a.end_offset),
  'taggerMedFeilSitat', (select count(*) from g join rettskilde_noder n on n.rettskilde_id = g.rettskilde_id and n.eid = g.node_eid
                         and n.entitetsstatus = 'gjeldende' where substr(n.tekst, g.start_offset + 1, g.end_offset - g.start_offset) <> g.quote_exact)
)
"""

SQL_KILDE = r"""
select json_build_object('id', r."Id", 'tittel', r.tittel, 'kortnavn', r.kortnavn, 'eli', r.eli, 'kildetype', r.kildetype,
  'konsolidertDato', r.konsolidert_dato, 'ikrafttredelse', r.ikrafttredelse, 'departement', r.ansvarlig_departement, 'url', r.url)
from rettskilder r where r.eli = :'eli' and r.entitetsstatus = 'gjeldende' and r.importrolle = 'primaer'
"""

SQL_NODER = r"""
select coalesce(json_agg(json_build_object('eid', n.eid, 'type', n.node_type, 'nummer', n.nummer, 'overskrift', n.overskrift,
  'tekst', n.tekst, 'opphevet', n.opphevet, 'merknad', n.er_merknad) order by n.sorteringsrekkefolge), '[]'::json)
from rettskilde_noder n where n.rettskilde_id = :'id' and n.entitetsstatus = 'gjeldende'
"""

SQL_TAGGER = r"""
select coalesce(json_agg(json_build_object(
  'id', t."Id", 'eid', t.node_eid, 'start', t.start_offset, 'slutt', t.end_offset, 'sitat', t.quote_exact, 'kind', t.kind,
  'opprettet', t.opprettet_tidspunkt::date, 'eier', e.navn, 'kilde', t.kilde, 'kildeDetalj', t.kilde_detalj,
  'ref', case when b."Id" is null then null else json_build_object('id', b."Id", 'term', b.term, 'kategori', b.begrepskategori,
         'navneformgrunn', b.navneformgrunn, 'godkjenning', b.godkjenning, 'oppdagelsesKilde', b.oppdagelses_kilde, 'omradetype', b.omradetype,
         'aktorId', b.virksomhet_referanse_id) end,
  'aktor', case when v."Id" is null then null else json_build_object('id', v."Id", 'registernavn', v.navn, 'orgnr', v.organisasjonsnummer,
         'godkjenning', v.godkjenning, 'livsstatus', v.livsstatus, 'erstattetAvId', v.erstattet_av_id) end,
  'binding', (select json_build_object('status', nb.status, 'lesning', nb.lesning, 'tilAktorId', nb.til_virksomhet_id, 'tilBegrepId', nb.til_begrep_id,
         'tilBegrep', tb.term, 'kunnskapsstatus', nb.kunnskapsstatus, 'oppdagelsesKilde', nb.oppdagelses_kilde)
         from navneform_bindinger nb left join begreper tb on tb."Id" = nb.til_begrep_id
         where nb.tekst_tagg_id = t."Id" and nb.entitetsstatus = 'gjeldende' and nb.status <> 'avvist'
         order by nb.opprettet_tidspunkt desc limit 1)
) order by t.node_eid, t.start_offset), '[]'::json)
from tekst_tagger t
left join begreper b on b."Id" = t.ref_id
left join virksomheter v on v."Id" = b.virksomhet_referanse_id
left join virksomheter e on e."Id" = t.virksomhet_id
where t.rettskilde_id = :'id' and t.entitetsstatus = 'gjeldende'
"""

SQL_KANTER = r"""
select coalesce(json_agg(json_build_object(
  'id', k."Id", 'eid', k.hjemmel_eid, 'kategori', k.kategori, 'typekode', k.typekode, 'status', k.status,
  'oppdagelsesKilde', k.oppdagelses_kilde, 'kunnskapsstatus', k.kunnskapsstatus, 'objekt', k.objekt,
  'fra', json_build_object('aktorId', k.fra_virksomhet_id, 'begrepId', k.fra_begrep_id, 'navn', coalesce(fv.navn, fb.term), 'kategori', fb.begrepskategori),
  'til', case when k.til_virksomhet_id is null and k.til_begrep_id is null then null else
         json_build_object('aktorId', k.til_virksomhet_id, 'begrepId', k.til_begrep_id, 'navn', coalesce(tv.navn, tb.term), 'kategori', tb.begrepskategori) end
) order by k.hjemmel_eid), '[]'::json)
from strukturkanter k
left join virksomheter fv on fv."Id" = k.fra_virksomhet_id left join begreper fb on fb."Id" = k.fra_begrep_id
left join virksomheter tv on tv."Id" = k.til_virksomhet_id left join begreper tb on tb."Id" = k.til_begrep_id
where k.hjemmel_rettskilde_id = :'id' and k.entitetsstatus = 'gjeldende' and k.status <> 'avvist'
"""

SQL_KINDS = r"""
select json_agg(json_build_object('kode', kode, 'navn', navn, 'farge', farge) order by sorteringsrekkefolge)
from taggkind_konfigurasjon where aktiv
"""


# [Ny, docs/39 §6] Medlemmene av en klasse, rolle, gruppe eller et område, fra strukturkantene (ikke avviste, gjeldende).
SQL_NODEBEGREP = r"""
select json_build_object('id', b."Id", 'term', b.term, 'kategori', b.begrepskategori, 'omradetype', b.omradetype, 'omradekode', b.omradekode,
  'godkjenning', b.godkjenning, 'medlemskapsregel', b.medlemskapsregel, 'lovreferanseEid', b.lovreferanse_eid,
  'kanter', (select coalesce(json_agg(json_build_object('kategori', k.kategori, 'typekode', k.typekode, 'status', k.status,
      'retning', case when k.til_begrep_id = b."Id" then 'inn' else 'ut' end,
      'annen', case when k.til_begrep_id = b."Id"
        then json_build_object('aktorId', k.fra_virksomhet_id, 'begrepId', k.fra_begrep_id, 'navn', coalesce(fv.navn, fb.term), 'kategori', fb.begrepskategori,
             'omradetype', fb.omradetype)
        else json_build_object('aktorId', k.til_virksomhet_id, 'begrepId', k.til_begrep_id, 'navn', coalesce(tv.navn, tb.term), 'kategori', tb.begrepskategori,
             'omradetype', tb.omradetype) end,
      'hjemmelEid', k.hjemmel_eid, 'oppdagelsesKilde', k.oppdagelses_kilde) order by k.kategori, coalesce(fv.navn, fb.term, tv.navn, tb.term)), '[]'::json)
    from strukturkanter k
    left join virksomheter fv on fv."Id" = k.fra_virksomhet_id left join begreper fb on fb."Id" = k.fra_begrep_id
    left join virksomheter tv on tv."Id" = k.til_virksomhet_id left join begreper tb on tb."Id" = k.til_begrep_id
    where (k.til_begrep_id = b."Id" or k.fra_begrep_id = b."Id") and k.kategori in ('M', 'I', 'O', 'A') and k.entitetsstatus = 'gjeldende'
      and k.status <> 'avvist'))
from begreper b where b."Id" = :'id'
"""


def api_hent(args, sti):
    """GET mot API-et med X-Bruker-Id. Ingen API = None (siden viser da bare det basen sier)."""
    if not args.api:
        return None
    import urllib.request
    req = urllib.request.Request(args.api.rstrip("/") + sti, headers={"X-Bruker-Id": args.bruker_id or ""})
    with urllib.request.urlopen(req, timeout=300) as r:
        return json.loads(r.read().decode("utf-8"))


def psql(args, sql, variabler=None):
    cmd = ["podman", "exec", "-i", args.container, "psql", "-U", args.bruker, "-d", args.database, "-At", "-v", "ON_ERROR_STOP=1"]
    for k, v in (variabler or {}).items():
        cmd += ["-v", f"{k}={v}"]
    # Bare lesing: transaksjonen er skrivebeskyttet, så en feil i en spørring kan aldri skrive.
    tekst = "begin transaction read only;\n" + sql.strip() + ";\nrollback;\n"
    ut = subprocess.run(cmd, input=tekst.encode("utf-8"), capture_output=True, check=False)
    if ut.returncode != 0:
        sys.exit("psql feilet: " + ut.stderr.decode("utf-8", "replace"))
    linjer = [l for l in ut.stdout.decode("utf-8").splitlines() if l.strip() and l.strip() not in ("BEGIN", "ROLLBACK")]
    if not linjer:
        return None
    return json.loads(linjer[0])


def kildelag(oppdagelses_kilde):
    """Laget en kobling kom fra, etter oppdagelseskilden på kanten (samme navn som i registeret, docs/37 §12)."""
    k = oppdagelses_kilde or ""
    if k.startswith("monster:"):
        return "monster"
    if k.startswith("ki:"):
        return "ki"
    if k.startswith("fasit:"):
        return "fasit"
    if k == "manuell":
        return "manuell"
    return "annet"


def eid_treffer(tagg_eid, kant_eid):
    """En kant på ledd-nivå gjelder også et punkt i leddet, og omvendt."""
    if not kant_eid:
        return False
    return tagg_eid == kant_eid or tagg_eid.startswith(kant_eid + "/") or kant_eid.startswith(tagg_eid + "/")


def skriv_klasser(args, ider, aktorside):
    """[Ny, docs/39 §6] Én fil per klasse, rolle, gruppe eller område som er tagget i eksemplene: medlemmene og delene, til siden klasser/."""
    mappe = os.path.join(os.path.dirname(__file__), "..", "data", "klasser")
    os.makedirs(mappe, exist_ok=True)
    register = []
    for bid in sorted(ider):
        b = psql(args, SQL_NODEBEGREP, {"id": bid})
        if b is None:
            continue
        utledet = None
        if b.get("medlemskapsregel"):
            try:
                u = api_hent(args, f"/api/gruppebegrep/{bid}/utledet-medlemskap")
            except Exception as feil:  # noqa: BLE001 — et API som ikke svarer, gir ingen utledede medlemmer, ikke en gjetning
                print(f"Utledet medlemskap for {b['term']} feilet: {feil}")
                u = None
            if u:
                utledet = {"regel": u.get("regel"), "hjemmel": u.get("hjemmel"), "kunnskapsstatus": u.get("kunnskapsstatus"),
                           "hull": len(u.get("hull") or []),
                           "medlemmer": [{"id": m["virksomhetId"], "navn": m["navn"], "omradekode": m.get("omradekode"),
                                          "omrade": m.get("omradenavn"), "kunnskapsstatus": m.get("kunnskapsstatus"),
                                          "aktorside": m["virksomhetId"] in aktorside} for m in u.get("medlemmer") or []]}
        for k in b["kanter"]:
            a = k.get("annen") or {}
            if a.get("aktorId"):
                a["aktorside"] = a["aktorId"] in aktorside
                if a["aktorId"] in aktorside:
                    a["navn"] = aktorside[a["aktorId"]]["navn"]
            if a.get("begrepId") and a["begrepId"] in ider:
                a["klasseside"] = True
        b["utledet"] = utledet
        b["_kilde"] = ("SELECT mot basen (begreper, strukturkanter) og GET /api/gruppebegrep/{id}/utledet-medlemskap med "
                       "nettside/tools/eksporter-taggeksempel.py")
        with open(os.path.join(mappe, bid + ".json"), "w", encoding="utf-8", newline="\n") as f:
            json.dump(b, f, ensure_ascii=False, indent=1)
            f.write("\n")
        antall = len(utledet["medlemmer"]) if utledet else sum(1 for k in b["kanter"] if k["retning"] == "inn" and k["kategori"] in ("M", "I", "A"))
        register.append({"id": bid, "term": b["term"], "kategori": b["kategori"], "omradetype": b.get("omradetype"), "medlemmer": antall})
    with open(os.path.join(mappe, "register.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump({"_kilde": "nettside/tools/eksporter-taggeksempel.py", "klasser": register}, f, ensure_ascii=False, indent=1)
        f.write("\n")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--container", default="regel-ide-postgres-1")
    ap.add_argument("--database", default="regelide")
    ap.add_argument("--bruker", default="postgres")
    ap.add_argument("--api", default=None, help="API-et (for generiske omtaler, ansvarlig aktør og utledet medlemskap)")
    ap.add_argument("--bruker-id", default=None)
    ap.add_argument("--ut", default=os.path.join(os.path.dirname(__file__), "..", "data", "rettskilder", "tagg-eksempler.json"))
    args = ap.parse_args()

    register_sti = os.path.join(os.path.dirname(__file__), "..", "data", "aktorer", "register.json")
    with open(register_sti, encoding="utf-8") as f:
        register = json.load(f)
    aktorside = {a["id"]: a for a in register.get("aktorer", [])}
    klasseside = {k["id"]: k for k in register.get("klasser", [])}

    kinds = psql(args, SQL_KINDS)
    dekning = psql(args, SQL_DEKNING)
    eksempler = []
    nodebegreper = set()
    for e in EKSEMPLER:
        kilde = psql(args, SQL_KILDE, {"eli": e["eli"]})
        if kilde is None:
            sys.exit(f"Fant ikke rettskilden {e['eli']}")
        noder = psql(args, SQL_NODER, {"id": kilde["id"]})
        tagger = psql(args, SQL_TAGGER, {"id": kilde["id"]})
        kanter = psql(args, SQL_KANTER, {"id": kilde["id"]})
        generiske = {g["taggId"]: g for g in (api_hent(args, f"/api/rettskilder/{kilde['id']}/generiske-tagger") or [])}
        oppslag = {o["taggId"]: o for o in (api_hent(args, f"/api/rettskilder/{kilde['id']}/tagger/oppslag") or [])}
        for k in kanter:
            k["lag"] = kildelag(k["oppdagelsesKilde"])
            for ende in ("fra", "til"):
                n = k.get(ende)
                if n and n.get("aktorId") in aktorside:
                    n["navn"] = aktorside[n["aktorId"]]["navn"]
                    n["aktorside"] = True
        for t in tagger:
            ref = t.get("ref") or {}
            aktor = t.get("aktor")
            if aktor:
                rad = aktorside.get(aktor["id"])
                aktor["navn"] = rad["navn"] if rad else aktor["registernavn"]
                aktor["aktorside"] = rad is not None
            if t["kind"] == "begrep" and ref.get("id"):
                # Gruppesiden har detaljfiler bare for et utvalg grupper (data/grupper/<id>.json); lenke bare når fila finnes.
                ref["gruppeside"] = os.path.exists(os.path.join(os.path.dirname(__file__), "..", "data", "grupper", ref["id"] + ".json"))
                ref["klasseIAktorlista"] = ref["id"] in klasseside
            # Koblingene i samme ledd der referenten er avsender eller motpart. Taggen selv lagrer ikke hvor den kom fra,
            # så kilden er kildene til koblingene den støtter. Uten kobling står det «ingen kobling i leddet».
            mal_aktor = aktor["id"] if aktor else None
            mal_begrep = ref.get("id") if t["kind"] == "begrep" else None
            treff = []
            for k in kanter:
                if not eid_treffer(t["eid"], k["eid"]):
                    continue
                ender = [k["fra"], k.get("til") or {}]
                if any((mal_aktor and n.get("aktorId") == mal_aktor) or (mal_begrep and n.get("begrepId") == mal_begrep) for n in ender):
                    treff.append(k["id"])
            t["koblinger"] = treff
            # [Ny, docs/39 §6] Hva en generisk omtale betyr her (som i appen), og hvem som har ansvaret for et aktørnavn nå.
            g = generiske.get(t["id"])
            if g is not None:
                regel = g.get("regel") or {}
                t["generisk"] = {"status": g.get("status"), "kilde": g.get("kilde"), "bindingStatus": g.get("bindingStatus"),
                                 "referent": g.get("referent"), "regel": regel.get("regelnavn"), "forklaring": regel.get("forklaring")}
                if g.get("referent") and g["referent"].get("type") == "virksomhet":
                    g["referent"]["aktorside"] = g["referent"].get("id") in aktorside
                if g.get("referent") and g["referent"].get("type") == "begrep":
                    nodebegreper.add(g["referent"]["id"])
            o = oppslag.get(t["id"])
            if o is not None and o.get("ansvarlig"):
                a = o["ansvarlig"]
                a["aktorside"] = a["id"] in aktorside
                t["ansvarlig"] = a
            if t["kind"] == "begrep" and ref.get("kategori") in ("klasse", "rolle", "omrade", "gruppe"):
                nodebegreper.add(ref["id"])
                ref["klasseside"] = True
        eksempler.append({
            "nokkel": e["nokkel"], "kortnavn": e["kortnavn"], "hvorfor": e["hvorfor"],
            "rettskilde": kilde, "noder": noder, "tagger": tagger, "kanter": kanter,
        })

    ut = {
        "_kilde": "SELECT mot den delte basen (tekst_tagger, rettskilde_noder, strukturkanter, begreper, virksomheter, navneform_bindinger, "
                  "taggkind_konfigurasjon) med nettside/tools/eksporter-taggeksempel.py — eksportert "
                  + datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "_merk": "Lovteksten med taggene for aktører og begreper i to utvalgte rettskilder, koblingene med hjemmel i dem, og tallene for hvor "
                 "godt taggingen dekker korpuset. Også maskinelle forslag. Hvem som opprettet en tagg, er ikke med (personvern).",
        "lisens": "NLOD 2.0 (https://data.norge.no/nlod/no/2.0). Lovteksten er fra Lovdata (lovdata.no), som gjør lover og sentrale forskrifter "
                  "fritt tilgjengelig under NLOD.",
        "generert": datetime.datetime.now(datetime.timezone.utc).isoformat(timespec="seconds"),
        "taggtyper": kinds,
        "dekning": dekning,
        "eksempler": eksempler,
    }
    skriv_klasser(args, nodebegreper, aktorside)
    os.makedirs(os.path.dirname(os.path.abspath(args.ut)), exist_ok=True)
    with open(args.ut, "w", encoding="utf-8", newline="\n") as f:
        json.dump(ut, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"Skrev {os.path.abspath(args.ut)}: {sum(len(e['tagger']) for e in eksempler)} tagger, "
          f"{sum(len(e['kanter']) for e in eksempler)} koblinger, {sum(len(e['noder']) for e in eksempler)} noder.")


if __name__ == "__main__":
    main()

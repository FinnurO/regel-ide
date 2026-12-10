"""Juristutvalget for KI-sveipet på de prioriterte lovene (prosjekteierens avgjørelse 2026-12-08, docs/37 §10). Bare lesing.

  MSYS_NO_PATHCONV=1 python data/fasit/strukturmodell/ki-sveip-prioriterte/utvalg_jurist.py <base> > inndata.json

Utvalget er stratifisert per lov og kategori, og innenfor kategorien per lag (mønster og KI), blant kantene sveipet skrev
(maskinelt_foreslatt, oppdagelseskilde monster:* eller ki:*:prioriterte-lover, hjemmel i loven eller en forskrift med loven som eneste
hjemmelslov). Hver lov får KVOTE kort: minst ett per kategori (to når kategorien har minst fire kanter), resten fordelt etter
størrelse. Rekkefølgen innenfor et stratum er md5(seed + kant-id), så utvalget kan trekkes på nytt med samme resultat.

Kortet har ikke modellererens begrunnelser (CLAUDE.md §23): bare forslaget, sitatet, hele leddet og hvordan aktørene ble løst.
"""
import hashlib
import json
import subprocess
import sys

SEED = "ki-sveip-prioriterte-2026-12-08"
KVOTE = 14
LOVER = {
    "smittevernloven": "https://lovdata.no/eli/lov/1994/08/05/55/nor",
    "serveringsloven": "https://lovdata.no/eli/lov/1997/06/13/55/nor",
    "konkursloven": "https://lovdata.no/eli/lov/1984/06/08/58/nor",
    "ekteskapsloven": "https://lovdata.no/eli/lov/1991/07/04/47/nor",
    "barnelova": "https://lovdata.no/eli/lov/1981/04/08/7/nor",
}

SQL = """
with lov(k, eli) as (select * from json_each_text('%s'::json)),
l as (select lov.k, r."Id" from lov join rettskilder r on r.eli = lov.eli and r.kildetype = 'Lov' and r.importrolle = 'primaer' and r.entitetsstatus = 'gjeldende'),
f as (select l.k, fr."Id" from l join rettskilde_hjemler h on h.hjemmel_rettskilde_id = l."Id"
      join rettskilder fr on fr."Id" = h.rettskilde_id and fr.kildetype = 'Forskrift' and fr.importrolle = 'primaer' and fr.entitetsstatus = 'gjeldende'
      where (select count(distinct h2.hjemmel_rettskilde_id) from rettskilde_hjemler h2 join rettskilder hr on hr."Id" = h2.hjemmel_rettskilde_id
             and hr.kildetype = 'Lov' where h2.rettskilde_id = fr."Id") = 1),
kilde as (select * from l union select * from f)
select coalesce(json_agg(t), '[]') from (
  select kilde.k as lov, s."Id" as kant_id, s.kategori, s.typekode, s.oppdagelses_kilde, s.objekt, s.polaritet, s.normform, s.undertype, s.modalitet,
         s.kunnskapsstatus, s.kommentar, s.hjemmel_eid, coalesce(r.kortnavn, r.tittel) as rettskilde,
         fv.navn as fra_aktor, fb.term as fra_begrep, fb.begrepskategori as fra_begrepskategori,
         tv.navn as til_aktor, tb.term as til_begrep, tb.begrepskategori as til_begrepskategori,
         (select n.tekst from rettskilde_noder n where n.rettskilde_id = s.hjemmel_rettskilde_id and n.eid = s.hjemmel_eid and n.entitetsstatus = 'gjeldende' limit 1) as hele_leddet
  from strukturkanter s join kilde on kilde."Id" = s.hjemmel_rettskilde_id join rettskilder r on r."Id" = s.hjemmel_rettskilde_id
  left join virksomheter fv on fv."Id" = s.fra_virksomhet_id left join begreper fb on fb."Id" = s.fra_begrep_id
  left join virksomheter tv on tv."Id" = s.til_virksomhet_id left join begreper tb on tb."Id" = s.til_begrep_id
  where s.entitetsstatus = 'gjeldende' and s.status = 'maskinelt_foreslatt'
    and (s.oppdagelses_kilde like 'monster:%%' or s.oppdagelses_kilde like 'ki:%%:prioriterte-lover')
  order by 1, 2) t
"""


def hent(base: str) -> list[dict]:
    sql = SQL % json.dumps(LOVER).replace("'", "''")
    p = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", base, "-At"],
                       input=sql, capture_output=True, text=True, encoding="utf-8", check=True)
    return json.loads(p.stdout.strip())


def lag(k: dict) -> str:
    return "ki" if k["oppdagelses_kilde"].startswith("ki:") else "monster"


def orden(k: dict) -> str:
    return hashlib.md5((SEED + k["kant_id"]).encode()).hexdigest()


def kvoter(antall: dict[str, int], kvote: int) -> dict[str, int]:
    ut = {k: min(n, 2 if n >= 4 else 1) for k, n in antall.items()}
    rest = kvote - sum(ut.values())
    while rest > 0:
        kandidater = [k for k, n in antall.items() if ut[k] < n]
        if not kandidater:
            break
        k = max(kandidater, key=lambda x: (antall[x] - ut[x], x))  # flest kanter igjen i stratumet
        ut[k] += 1
        rest -= 1
    return ut


def sitat(kommentar: str | None) -> str | None:
    if not kommentar or not kommentar.startswith("«"):
        return None
    slutt = kommentar.find("» — ")
    if slutt < 0:
        slutt = len(kommentar) - 1 if kommentar.endswith("»") else -1
    return kommentar[1:slutt] if slutt > 1 else None


def kort(i: int, k: dict) -> dict:
    def ende(aktor, begrep, kat):
        if aktor:
            return aktor, "aktør"
        if begrep:
            return begrep, kat
        return None, None
    fra, fra_art = ende(k["fra_aktor"], k["fra_begrep"], k["fra_begrepskategori"])
    til, til_art = ende(k["til_aktor"], k["til_begrep"], k["til_begrepskategori"])
    return {
        "id": f"p{i}", "kant_id": k["kant_id"], "lov": k["lov"], "lag": lag(k), "rettskilde": k["rettskilde"], "eid": k["hjemmel_eid"],
        "hele_leddet": k["hele_leddet"],
        "foreslatt": {"kategori": k["kategori"], "type": k["typekode"], "fra": fra, "fra_art": fra_art, "til": til, "til_art": til_art,
                      "objekt": k["objekt"], "polaritet": k["polaritet"], "normform": k["normform"], "undertype": k["undertype"],
                      "modalitet": k["modalitet"], "kunnskapsstatus": k["kunnskapsstatus"], "oppdagelseskilde": k["oppdagelses_kilde"],
                      "sitat": sitat(k["kommentar"])},
    }


def main() -> None:
    base = sys.argv[1] if len(sys.argv) > 1 else "regelide"
    kanter = hent(base)
    utvalg, i = [], 0
    populasjon = {}
    for lov in LOVER:
        egne = [k for k in kanter if k["lov"] == lov]
        strata: dict[str, list[dict]] = {}
        for k in egne:
            strata.setdefault(k["kategori"], []).append(k)
        populasjon[lov] = {kat: {"monster": sum(lag(x) == "monster" for x in l), "ki": sum(lag(x) == "ki" for x in l)} for kat, l in strata.items()}
        for kat, n in sorted(kvoter({kat: len(l) for kat, l in strata.items()}, KVOTE).items()):
            l = strata[kat]
            per_lag = {g: sorted([x for x in l if lag(x) == g], key=orden) for g in ("monster", "ki")}
            # Innenfor kategorien: annenhver fra hvert lag, så begge lagene er med når begge finnes.
            valgt, a, b = [], per_lag["monster"], per_lag["ki"]
            while len(valgt) < n and (a or b):
                for kilde in (a, b):
                    if kilde and len(valgt) < n:
                        valgt.append(kilde.pop(0))
            for k in valgt:
                i += 1
                utvalg.append(kort(i, k))
    json.dump({"beskrivelse": __doc__.strip().splitlines()[0], "seed": SEED, "kvote_per_lov": KVOTE, "base": base, "populasjon": populasjon,
               "kort": utvalg}, sys.stdout, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()

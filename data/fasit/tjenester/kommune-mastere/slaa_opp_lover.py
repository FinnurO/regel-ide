"""Slår opp lovene og forskriftene som hjemmeltekstene i kandidatlista nevner, og skriver forarbeid/lover.json (navn → ELI).

  python data/fasit/tjenester/kommune-mastere/slaa_opp_lover.py [--db regelide_test]

Leser bare (SELECT i en skrivebeskyttet transaksjon) i en kopi av basen via podman. Hvert navn har et søk (kortnavn eller tittel, ILIKE) i SOK.
Bare primærkilder med tekst og entitetsstatus «gjeldende» telles. Gir søket null eller flere treff, står navnet som uløst med treffene, og
ingenting velges (CLAUDE.md §8). ELI-en er Lovdatas identifikator slik den står i korpuset; lovdata.no kontaktes ikke.
"""
import argparse
import json
import os
import subprocess
from pathlib import Path

MAPPE = Path(__file__).resolve().parent

# Navnet slik det står i hjemmelteksten → (felt, mønster). Mønsteret er en ILIKE-streng mot kortnavn eller tittel.
SOK = {
    "bhl": ("kortnavn", "Barnehageloven – bhl"),
    "hol": ("kortnavn", "Helse- og omsorgstjenesteloven – hol"),
    "pbrl": ("kortnavn", "Pasient- og brukerrettighetsloven%"),
    "sotjl": ("kortnavn", "Sosialtjenesteloven – sotjl"),
    "bvl": ("kortnavn", "Barnevernsloven – bvl"),
    "pbl": ("kortnavn", "Plan- og bygningsloven – pbl"),
    "opplæringslova": ("kortnavn", "Opplæringslova"),
    "opplæringsforskrifta": ("kortnavn", "Opplæringsforskrifta"),
    "alkoholloven": ("kortnavn", "Alkoholloven%"),
    "alkoholforskriften": ("kortnavn", "Alkoholforskriften"),
    "matrikkellova": ("kortnavn", "Matrikkellova"),
    "matrikkelforskriften": ("kortnavn", "Matrikkelforskriften"),
    "forurensningsloven": ("kortnavn", "Forurensningsloven%"),
    # Juristrunden (2026-12-24) viser til forskrift om kommunens myndighet etter forurensningsloven (2024), som har de lokale
    # forskriftsheimlene (§ 6 og § 7). [ENDRET, forurensningsrunden 2027-01-02] Forurensningsforskriften er importert fra Lovdatas åpne
    # datasett (#626, docs/40 §15) og har nå noder; masterne viser til paragrafene (docs/41 §10).
    "forurensningsforskriften": ("eli", "https://lovdata.no/eli/forskrift/2004/06/01/931/nor"),
    # [Ny, juristrunden 2026-12-24] Motorferdselloven 2026 er ikke i kraft; 1977-loven gjelder. Finansieringsforskriften (2026) avløser
    # forskriften fra 2015 fra tilskuddsåret 2027.
    "motorferdselloven": ("eli", "https://lovdata.no/eli/lov/1977/06/10/82/nor"),
    "tuberkuloseforskriften": ("eli", "https://lovdata.no/eli/forskrift/2009/02/13/205/nor"),
    "finansieringsforskriften": ("eli", "https://lovdata.no/eli/forskrift/2026/03/23/454/nor"),
    "forskrift om tildeling av tilskudd til private barnehager": ("eli", "https://lovdata.no/eli/forskrift/2015/10/09/1166/nor"),
    "forskrift om individuell plan": ("eli", "https://lovdata.no/eli/forskrift/2022/06/22/1110/nor"),
    "forskrift om habilitering, rehabilitering og koordinator": ("eli", "https://lovdata.no/eli/forskrift/2011/12/16/1256/nor"),
    "kommuneloven": ("kortnavn", "Kommuneloven"),
    "brann- og eksplosjonsvernloven": ("kortnavn", "Brann- og eksplosjonsvernloven%"),
    "forskrift om foreldrebetaling i barnehager": ("tittel", "Forskrift om foreldrebetaling i barnehager"),
    "forskrift om egenandel": ("tittel", "Forskrift om egenandel for kommunale helse- og omsorgstjenester"),
    "integreringsloven": ("kortnavn", "Integreringsloven"),
    "serveringsloven": ("kortnavn", "Serveringsloven"),
    "veglova": ("kortnavn", "Veglova%"),
    "vass- og avløpsanleggslova": ("tittel", "%vass- og avløpsanlegg%(vass- og avløpsanleggslova)%"),
    "forskrift om miljørettet helsevern": ("tittel", "Forskrift om miljørettet helsevern"),
    # [Ny, kontrollmåling 6 2026-12-26] skolehelsetjenesten med paragrafer (forskrift 19. oktober 2018 nr. 1584)
    "forskrift om helsestasjons- og skolehelsetjenesten": ("kortnavn", "Forskrift om helsestasjons- og skolehelsetjenesten"),
    "folkehelseloven": ("kortnavn", "Folkehelseloven%"),
    "jordlova": ("kortnavn", "Jordlova%"),
    "gravplassloven": ("kortnavn", "Gravplassloven"),
    "eigedomsskattelova": ("kortnavn", "Eigedomsskattelova%"),
    "forskrift om pedagogisk bemanning og dispensasjon i barnehager": ("tittel", "Forskrift om pedagogisk bemanning og dispensasjon i barnehager"),
    "smittevernloven": ("kortnavn", "Smittevernloven%"),
    "boligsosialloven": ("kortnavn", "Boligsosialloven"),
    "byggesaksforskriften": ("kortnavn", "Byggesaksforskriften%"),
    "parkeringsforskriften": ("kortnavn", "Parkeringsforskriften"),
    "forskrift om kommunens myndighet": ("tittel", "Forskrift om kommunens myndighet etter forurensningsloven%"),
    "forskrift om kommunens myndighet etter forurensningsloven": ("tittel", "Forskrift om kommunens myndighet etter forurensningsloven%"),
    "forskrift om brannforebygging": ("tittel", "Forskrift om brannforebygging"),
    "skogbrukslova": ("kortnavn", "Skogbrukslova"),
    "forskrift om forvaltning av hjortevilt": ("tittel", "Forskrift om forvaltning av hjortevilt"),
    "forskrift om lån fra Husbanken": ("tittel", "Forskrift om lån fra Husbanken"),
    "bustøttelova": ("kortnavn", "Bustøttelova"),
    "krisesenterlova": ("kortnavn", "Krisesenterlova"),
    "fosterhjemsforskriften": ("tittel", "Forskrift om fosterhjem"),
    "forskrift om etablererprøve": ("tittel", "Forskrift om etablererprøve%"),
    "film- og videogramlova": ("kortnavn", "Film- og videogramlova%"),
    "eierseksjonsloven": ("kortnavn", "Eierseksjonsloven%"),
    "forskrift om parkering for forflytningshemmede": ("tittel", "Forskrift om parkeringstillatelse for forflytningshemmede"),
    "vegtrafikkloven": ("kortnavn", "Vegtrafikkloven%"),
    "forskrift om offentlig parkeringsgebyr": ("tittel", "Forskrift om offentlig parkeringsgebyr"),
    "havne- og farvannsloven": ("kortnavn", "Havne- og farvannsloven"),
    "forskrift om lagring og bruk av gjødsel": ("tittel", "Forskrift om lagring og bruk av gjødsel%"),
    "forskrift om helse og miljø i barnehager, skoler og SFO": ("tittel", "Forskrift om helse og miljø i barnehager, skoler og skolefritidsordninger"),
    "forskrift om hygienekrav for frisørvirksomhet m.v.": ("tittel", "Forskrift om hygienekrav for frisør%"),
    "forskrift for badeanlegg, bassengbad og badstu": ("tittel", "Forskrift for badeanlegg, bassengbad og badstu%"),
    "forskrift for badeanlegg": ("tittel", "Forskrift for badeanlegg, bassengbad og badstu%"),
    "forskrift om fyrverkeri og pyrotekniske varer": ("tittel", "Forskrift om pyrotekniske artikler%"),
    "forskrift om fyrverkeri": ("tittel", "Forskrift om pyrotekniske artikler%"),
    "konsesjonsloven": ("kortnavn", "Konsesjonsloven%"),
    "forskrift om nydyrking": ("tittel", "Forskrift om nydyrking"),
    "forskrift om planlegging og godkjenning av landbruksveier": ("tittel", "Forskrift om planlegging og godkjenning av landbruksveier"),
    "forskrift om spesielle miljøtiltak i jordbruket": ("tittel", "Forskrift om tilskudd til spesielle miljøtiltak i jordbruket"),
    "forskrift om tilskudd til drenering av jordbruksjord": ("tittel", "Forskrift om tilskudd til drenering av jordbruksjord"),
    "viltressursloven": ("kortnavn", "Viltressursloven%"),
    "viltforskriften": ("kortnavn", "Viltforskriften"),
    "forskrift for bruk av motorkjøretøyer i utmark": ("tittel", "Forskrift for bruk av motorkjøretøyer i utmark og på islagte vassdrag"),
    "folkebibliotekloven": ("kortnavn", "Folkebibliotekloven%"),
    "ekteskapsloven": ("kortnavn", "Ekteskapsloven%"),
    "forskrift om kommunale vigsler": ("tittel", "Forskrift om kommunale vigsler"),
    "valgloven": ("kortnavn", "Valgloven%"),
    "forvaltningsloven": ("eli", "https://lovdata.no/eli/lov/1967/02/10/nor"),
    "offentleglova": ("kortnavn", "Offentleglova%"),
    "personopplysningsloven": ("kortnavn", "Personopplysningsloven%"),
    "sivilbeskyttelsesloven": ("kortnavn", "Sivilbeskyttelsesloven"),
    "helseberedskapsloven": ("kortnavn", "Helseberedskapsloven%"),
    "domstolloven": ("kortnavn", "Domstolloven%"),
    "politiloven": ("kortnavn", "Politiloven%"),
    "hundeloven": ("kortnavn", "Hundeloven%"),
    # [Ny, mastere-hjemmel-runden 2026-12-24] Forskrifter juristene i rettingsrunden pekte på (ELI lest i korpuset med mjr-korpus.py).
    "akuttmedisinforskriften": ("eli", "https://lovdata.no/eli/forskrift/2015/03/20/231/nor"),
    "forskrift om nasjonalt vaksinasjonsprogram": ("eli", "https://lovdata.no/eli/forskrift/2009/10/02/1229/nor"),
    "avfallsforskriften": ("eli", "https://lovdata.no/eli/forskrift/2004/06/01/930/nor"),
    "forskrift om håndtering av eksplosjonsfarlig stoff": ("eli", "https://lovdata.no/eli/forskrift/2002/06/26/922/nor"),
    "forskrift om konsesjonsfrihet": ("eli", "https://lovdata.no/eli/forskrift/2003/12/08/1434/nor"),
    "forskrift om tilskudd til nærings- og miljøtiltak i skogbruket": ("eli", "https://lovdata.no/eli/forskrift/2004/02/04/447/nor"),
    "forskrift om skogfond o.a.": ("eli", "https://lovdata.no/eli/forskrift/2006/07/03/881/nor"),
    "forskrift om produksjonstilskudd og avløsertilskudd i jordbruket": ("eli", "https://lovdata.no/eli/forskrift/2014/12/19/1817/nor"),
    "forskrift om tilskot til avløysing ved sjukdom og fødsel mv.": ("eli", "https://lovdata.no/eli/forskrift/2014/12/19/1821/nor"),
    "forskrift om kommunale og fylkeskommunale viltfond": ("eli", "https://lovdata.no/eli/forskrift/2011/05/15/537/nor"),
    "ledningsforskriften": ("eli", "https://lovdata.no/eli/forskrift/2013/10/08/1212/nor"),
    # [Ny, måling 5 2026-12-25] Tildelingen til kommunen etter konsesjonsloven og jordlova (begge juristagentene i kontrollmåling 5).
    "forskrift 8. desember 2003 nr. 1479": ("eli", "https://lovdata.no/eli/forskrift/2003/12/08/1479/nor"),
}


def q(db, sql):
    env = dict(os.environ, MSYS_NO_PATHCONV="1")
    innpakket = f"set default_transaction_read_only=on; begin read only; select coalesce(json_agg(t),'[]'::json) from ({sql}) t; commit;"
    r = subprocess.run(["podman", "exec", "-i", "regel-ide-postgres-1", "psql", "-U", "postgres", "-d", db, "-At", "-v", "ON_ERROR_STOP=1"],
                       input=innpakket.encode("utf-8"), capture_output=True, env=env, check=True)
    return json.loads("\n".join(l for l in r.stdout.decode("utf-8").splitlines() if l.strip() not in ("SET", "BEGIN", "COMMIT")))


def lit(s):
    return "'" + s.replace("'", "''") + "'"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default="regelide_test")
    a = ap.parse_args()
    ut, uloste = {}, {}
    for navn, (felt, monster) in sorted(SOK.items()):
        rader = q(a.db, f"select eli, kortnavn, tittel from rettskilder where entitetsstatus='gjeldende' and importrolle='primaer' "
                        f"and eli is not null and {felt} ilike {lit(monster)} and tittel not ilike 'Forskrift om endring%' "
                        f"and tittel not ilike 'Lov om endring%'")
        elier = sorted({r["eli"] for r in rader})
        if len(elier) == 1:
            ut[navn] = {"eli": elier[0], "tittel": rader[0]["tittel"]}
        else:
            uloste[navn] = {"sok": f"{felt} ILIKE {monster}", "treff": [f"{r['eli']} {r['tittel'][:80]}" for r in rader][:6]}
    (MAPPE / "forarbeid" / "lover.json").write_text(json.dumps(
        {"beskrivelse": "Navnet i hjemmelteksten → ELI i korpuset, slått opp av slaa_opp_lover.py (bare SELECT). Uløste navn har null eller flere treff.",
         "db": a.db, "lover": ut, "uloste": uloste}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(ut), "løst,", len(uloste), "uløst")
    for n, v in uloste.items():
        print(" ", n, v)


if __name__ == "__main__":
    main()

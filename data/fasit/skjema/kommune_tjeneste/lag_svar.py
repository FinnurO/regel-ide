"""Modellererens svar på juristrunde 1 for kommunenes skjema (CLAUDE.md §23). Skriver juristrunde/svar.json.

  python data/fasit/skjema/kommune_tjeneste/lag_svar.py

Standard er «aksepter»: regellaget bygges av juristagentens svar, også der det avviker fra mønsterlinsen og KI-linsen. «delvis» brukes der
delene av runde 1 (sju agenter med hvert sitt utsnitt) har svart ulikt på samme skjematype; da foreslår modellereren én felles løsning, og
juristagenten svarer i runde 2 (runde2.json).
"""
import json
from pathlib import Path

J = Path(__file__).resolve().parent / "juristrunde"

DELVIS = {
    ("t:skjote", "t:eiendom-skjote", "e:a40df298-7069-464d-a44a-d56bf1afa0d5", "e:4a46b2f7-2450-4430-84f0-3ad31f83808b",
     "e:792813ef-abf7-4ef3-a4d1-5af3356195c2", "e:2de334b2-b290-4181-b5a5-6b7ce37e84fa"):
        "Delene har svart ulikt om skjøte og erklæringer om rett i fast eiendom: art «myndighetsutovelse» med tinglysingsloven § 12 og usikker "
        "(del d og e), mot art «annet» med tinglysingsloven § 6 og sikker (del g). Forslag: art «annet» (dokumentet er en privatrettslig "
        "avtale eller erklæring), ansvarlig Statens kartverk (971040238) som tinglysingsmyndighet, hjemmel tinglysingsloven § 12 første ledd "
        "(kravene til dokumentet som skal tinglyses), sikker.",
    ("t:forfall-moter-politiske", "t:forfall-mote-politisk", "t:arbeidsfortjeneste-tapt", "t:motegodtgjering-politisk",
     "k:folkevalgte-opplysninger"):
        "Delene har svart ulikt om skjema for folkevalgte: forfall er «uten lovhjemmel» i del d, men kommuneloven § 8-1 og § 7-10 i del e; "
        "tapt arbeidsfortjeneste og møtegodtgjøring har koml. § 8-3 og § 8-4 (art intern og myndighetsutovelse), mens klyngen "
        "k:folkevalgte-opplysninger er uten lovhjemmel. Forslag: art «intern», hjemmel den bestemmelsen som gir plikten eller retten "
        "(forfall: koml. § 8-1 første ledd; arbeidsfortjeneste og godtgjøring: koml. § 8-3 og § 8-4), sikker når skjemaet bare gjelder "
        "dette. Klyngen beholdes usikker hvis den blander registrering av verv med godtgjøring.",
    ("t:tilgjengelegheitserklaering", "t:tilgjengelighetserklaering", "t:nynorsk-tilgjengelegheitserklaering"):
        "Tre klynger med tilgjengelighetserklæring har fått ulike svar: to er «uten lovhjemmel», én har uu-forskriften § 4e. Forslag: art "
        "«informasjon», hjemmel uu-forskriften § 4e første ledd for alle tre (erklæringen er pålagt), sikker.",
    ("t:samtykkeerklaering", "t:opplysninge-overforing-samtykke", "t:samarbeid-samtykke-tverrfaglig", "t:samtykkeskjema"):
        "Samtykkeskjemaene er usikre med fvl. § 13 a nr. 1. Etter u13 (kilde 1–2) brukes juristagentens bestemmelse som hjemmel for "
        "samtykke. Forslag: art «annet», hjemmel fvl. § 13 a første ledd nr. 1, sikker, når skjemaet gjelder samtykke til å dele "
        "opplysninger; usikker bare der formålet ikke kan leses (t:samtykkeerklaering).",
    ("t:ansatte-bilder-bruk-film-samtykke", "t:ansatte-bilder-bruk-samtykke-video", "t:bilder-bruk-bruker-innbygge-samtykke-video",
     "t:bruk-publikumsbilete-samtykke"):
        "Samtykke til bilder er sikkert for innbyggere (art annet), men usikkert for ansatte (art intern), med samme hjemmel (åndsverkloven "
        "§ 104). Forslag: samme hjemmel og sikkerhet for begge; art «intern» for ansatte og «annet» for innbyggere.",
    ("t:valg-verneombud",):
        "Valg av verneombud: aml. § 6-1 er plikten. Forslag: art «intern», hjemmel aml. § 6-1 første ledd, sikker (samme løsning som for "
        "forfall og godtgjøring for folkevalgte).",
}


def main():
    vurd = {}
    for f in sorted(J.glob("runde1-*.json")):
        for v in json.loads(f.read_text(encoding="utf-8"))["vurderinger"]:
            vurd[v["id"]] = v
    delvis = {i: tekst for ids, tekst in DELVIS.items() for i in ids}
    mangler = [i for i in delvis if i not in vurd]
    assert not mangler, mangler
    svar = [{"id": i, "svar": "delvis" if i in delvis else "aksepter",
             "begrunnelse": delvis.get(i, "Akseptert: juristagentens svar blir regelen.")} for i in vurd]
    ut = {"kilde": "kommune_tjeneste", "runde": "modellererens svar", "svart_av": "modellerer (KI)",
          "beskrivelse": __doc__.strip().splitlines()[0], "svar": svar}
    (J / "svar.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(len(svar), "svar,", len(delvis), "delvis")


if __name__ == "__main__":
    main()

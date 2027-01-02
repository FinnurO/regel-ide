"""Eksemplene testen bruker for å sjekke at C# og Python gir samme spor (docs/40 §16).

  python -I data/fasit/skjema/handlingstype/lag_eksempler.py

Leser navn og tema for skjema-handlingene fra den delte basen (bare SELECT). Per spor de 12 første unike (navn, tema) etter sortering, og 60 uten
treff. Skriver eksempler.json med sporet Python gir, og hashen av hvert spor. Bare standardbiblioteket.
"""
import json
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import handlingstype as ht  # noqa: E402


def main():
    m = ht.monstre()
    rader = json.loads(ht.sql(
        "select coalesce(json_agg(distinct jsonb_build_array(h.navn, coalesce(nullif(ek.raa_json->>'tema',''), nullif(ek.raa_json->>'kategori','')))), '[]') "
        "from handlinger h join eksterne_kilder ek on ek.\"Id\" = h.ekstern_kilde_id where h.entitetsstatus = 'gjeldende' "
        "and ek.kildetype in ('statsforvalter_tjeneste','fylkeskommune_dialogtjeneste','altinn_ressurs','altinn_skjemaoversikt','kommune_tjeneste');")[0])
    per = {}
    for navn, tema in sorted(rader, key=lambda r: (r[0], r[1] or "")):
        s = ht.spor(ht.treff(m, navn, tema))
        per.setdefault(s, [])
        if len(per[s]) < (60 if s is None else 12):
            per[s].append({"navn": navn, "tema": tema, "spor": s})
    eks = [e for s in sorted(per, key=lambda s: s or "") for e in per[s]]
    hasher = {s: ht.sporhash(m, s) for s in ["utelat"] + [x["id"] for x in m["monstre"]]}
    (ht.MAPPE / "eksempler.json").write_text(json.dumps({"versjon": m["versjon"], "eksempler": eks, "hasher": hasher}, ensure_ascii=False, indent=1) + "\n",
                                           encoding="utf-8")
    print(len(eks), "eksempler")


if __name__ == "__main__":
    main()

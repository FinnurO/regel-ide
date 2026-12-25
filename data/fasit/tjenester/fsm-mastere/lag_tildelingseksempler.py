"""Skriver tildeling-eksempler.json: tildelingen (tildeling.py) av alle skjemaene i skjema-fylkeskommune.json og skjema-statsforvalter.json.

  python data/fasit/tjenester/fsm-mastere/lag_tildelingseksempler.py

[Ny, byggesaken 2026-12-25, docs/42] Testen GruppemasterTests.Tildelingen_er_lik_i_csharp_og_python sjekker at KommunemasterTjeneste.Tildel gir
det samme for fasitfilene til fylkeskommunene og statsforvalterne. Kjør på nytt etter lag_fsm_mastere.py.
"""
import json, sys
from pathlib import Path

HER = Path(__file__).resolve().parent
sys.path.insert(0, str(HER.parent / 'kommune-mastere'))
from tildeling import bygg_indeks, tildel  # noqa: E402

ut = {}
for niva in ('fylkeskommune', 'statsforvalter'):
    fasit = json.loads((HER.parent / f'{niva}-mastere.json').read_text(encoding='utf-8'))
    idx = bygg_indeks(fasit)
    sk = json.loads((HER / f'skjema-{niva}.json').read_text(encoding='utf-8'))['skjema']
    ut[niva] = [dict(handling_id=s['handling_id'], navn=s['navn'], klynge=s['klynge_id'], mal=m, regel=r)
                for s in sk for m, r, _ in [tildel(idx, s['handling_id'], s['navn'], s['klynge_id'])]]
(HER / 'tildeling-eksempler.json').write_text(json.dumps(ut, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')
print({k: len(v) for k, v in ut.items()})

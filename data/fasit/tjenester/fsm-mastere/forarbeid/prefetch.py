# [ENDRET, fsg-generatoren 2026-12-26] Henter og fornyer cachen med sjekk.sikre (md5 mot korpuset). bygg.py gjør det selv for ELI-ene
# kandidatene bruker, så skriptet trengs bare for andre ELI-er (for eksempel til sjekk.py fra kommandolinja).
import sys
import sjekk
sjekk.sikre(sys.argv[1:])
for e in sys.argv[1:]:
    print('MANGLER' if e in sjekk.IKKE_I_KORPUS else 'ok', e, flush=True)

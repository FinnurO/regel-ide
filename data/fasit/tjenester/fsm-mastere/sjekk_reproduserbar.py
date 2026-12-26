"""[Ny, fsg-generatoren 2026-12-26, docs/42 §3] Kontroll av at lag_fsm_mastere.py er reproduserbar.

  python data/fasit/tjenester/fsm-mastere/sjekk_reproduserbar.py        (krever podman-containeren; bare SELECT mot REGELIDE_DB, standard regelide)

Kjører generatoren to ganger i hver sin prosess og hver sin midlertidige mappe (--ut):
  1. med en tom cache (FSM_CACHE peker på en ny, tom mappe) og PYTHONHASHSEED=0;
  2. med den vanlige cachen i forarbeid/cache, uansett hva som ligger der, og PYTHONHASHSEED=4711.
Begge kjøringene skal gi byte for byte like filer, og de skal være like filene i repoet (linjeskift normalisert, fordi git kan sjekke ut med
CRLF). Avvik skrives ut med de første linjene som er ulike, og skriptet avslutter med kode 1. Ingenting i repoet endres.

Bakgrunn: i #617 ga generatoren et annet resultat enn fasitfilene, som da ble lappet for hånd. Årsaken var at forarbeid/cache (gitignorert)
manglet filer, og en manglende fil ga stille hjemmel_usikker = true (sjekk.sikre i forarbeid/sjekk.py retter det).

Resultatet avhenger fortsatt av korpuset og registeret i basen (nodene som finnes, og gruppemedlemmene). Endrer basen seg, er en ny diff
ventet; kjør da generatoren og se på diffen. Kontrollen sier bare om generatoren er deterministisk for samme base.
"""
import difflib, os, pathlib, subprocess, sys, tempfile

sys.stdout.reconfigure(encoding='utf-8')
HER = pathlib.Path(__file__).resolve().parent
REPO = HER.parents[3]
FILER = {
    'fylkeskommune-mastere.json': HER.parent / 'fylkeskommune-mastere.json',
    'statsforvalter-mastere.json': HER.parent / 'statsforvalter-mastere.json',
    'skjema-fylkeskommune.json': HER / 'skjema-fylkeskommune.json',
    'skjema-statsforvalter.json': HER / 'skjema-statsforvalter.json',
    'kanter.json': REPO / 'data' / 'fasit' / 'strukturmodell' / 'fsm-klager' / 'kanter.json',
    'fsm-fylkeskommune-kandidater.json': HER / 'forarbeid' / 'fsm-fylkeskommune-kandidater.json',
    'fsm-statsforvalter-kandidater.json': HER / 'forarbeid' / 'fsm-statsforvalter-kandidater.json',
}


def kjor(ut, cache, seed):
    env = dict(os.environ, PYTHONHASHSEED=str(seed), PYTHONIOENCODING='utf-8')
    if cache:
        env['FSM_CACHE'] = str(cache)
    else:
        env.pop('FSM_CACHE', None)
    r = subprocess.run([sys.executable, str(HER / 'lag_fsm_mastere.py'), '--ut', str(ut)], env=env, capture_output=True, text=True, encoding='utf-8')
    if r.returncode:
        raise SystemExit(f'Generatoren feilet:\n{r.stdout}\n{r.stderr}')


def les(p):
    return p.read_bytes().replace(b'\r\n', b'\n')


def diff(navn, a, b, merke_a, merke_b):
    linjer = list(difflib.unified_diff(a.decode('utf-8').splitlines(), b.decode('utf-8').splitlines(), merke_a, merke_b, n=1, lineterm=''))
    print(f'  {navn}: {sum(1 for l in linjer if l[:1] in "+-" and l[:3] not in ("+++", "---"))} ulike linjer')
    for l in linjer[:20]:
        print('    ' + l[:200])


def main():
    feil = 0
    with tempfile.TemporaryDirectory() as t:
        t = pathlib.Path(t)
        for d in ('a', 'b', 'tom-cache'):
            (t / d).mkdir()
        kjor(t / 'a', t / 'tom-cache', 0)
        kjor(t / 'b', None, 4711)
        for navn, repo in FILER.items():
            a, b = les(t / 'a' / navn), les(t / 'b' / navn)
            if a != b:
                feil += 1
                print(f'IKKE DETERMINISTISK: {navn} er ulik mellom to kjøringer')
                diff(navn, a, b, 'kjøring 1 (tom cache)', 'kjøring 2 (forarbeid/cache)')
            elif a != les(repo):
                feil += 1
                print(f'ULIK REPOET: {navn} (kjør lag_fsm_mastere.py og se på diffen)')
                diff(navn, les(repo), a, 'repoet', 'generert')
            else:
                print(f'lik: {navn}')
    if feil:
        raise SystemExit(1)
    print('Reproduserbar: to kjøringer (tom og vanlig cache, ulik PYTHONHASHSEED) er like hverandre og repoet.')


if __name__ == '__main__':
    main()

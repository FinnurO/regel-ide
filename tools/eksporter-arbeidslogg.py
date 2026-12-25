"""Bygger loggen på arbeidssiden (nettside/arbeid/) fra GitHub og de håndskrevne filene.

  python -I nettside/tools/eksporter-arbeidslogg.py            # henter de flettede PR-ene med gh
  python -I nettside/tools/eksporter-arbeidslogg.py --pr-fil prs.json   # uten nett: en lagret `gh pr list --json`

[Ny, arbeidssiden 2026-12-25] Prosjekteieren vil at «alle kan se hva vi gjør». Siden har fire deler: hva som er gjort (denne loggen),
beslutningene, de åpne spørsmålene og det som pågår. Bare loggen bygges; de tre andre er håndskrevne filer i nettside/data/arbeid/ som
skriptet kontrollerer.

Leser:
- GitHub: `gh pr list --state merged --repo FinnurO/regel-ide --json number,title,mergedAt,url` (nummer, tittel, flettetidspunkt og lenke).
  Ingen PR-tekst, ingen forfatter og ingen kommentarer tas med.
- nettside/data/arbeid/pr-merknader.json (håndskrevet): om PR-en endrer data eller metode (`med`), én setning om hva den gjør, og målt
  presisjon som k av n. Setningen skrives av et menneske eller en agent som har lest PR-en; skriptet lager den aldri selv.
- data/fasit/presisjon.json: en måling med `regel` må finnes der med samme k av n (gjeldende eller under `tidligere`), ellers stopper
  skriptet. Presisjonen og Wilson 95 % regnes her fra k av n, så tallet på siden kan ikke skrives inn feil for hånd.
- nettside/data/arbeid/beslutninger.json, sporsmal.json og pagar.json (håndskrevne): bare kontroll av feltene.

Skriver nettside/data/arbeid/logg.json:
- `logg`: PR-ene som endrer data eller metode, nyeste først, med dato (norsk tid), tittel, lenke, setningen, området og målingene;
- `andre`: de andre flettede PR-ene (verktøy, tester, ny eksport) med grunnen til at de ikke er i loggen;
- `ikke_beskrevet`: flettede PR-er uten merknad ennå. De vises med tittel og lenke og «ikke beskrevet ennå», ikke med en gjettet setning.

Sperrer (skriptet stopper uten å skrive): personnavn (samme liste som de andre eksportene), e-postadresser og UUID-er i de fire filene.
Ingen database, ingen API mot den delte basen og ingen KI. Bare standardbiblioteket og `gh`.
"""
import argparse
import datetime as dt
import json
import math
import re
import subprocess
import sys
from pathlib import Path

ROT = Path(__file__).resolve().parents[2]
ARB = ROT / "nettside" / "data" / "arbeid"
PRESISJON = ROT / "data" / "fasit" / "presisjon.json"
REPO = "FinnurO/regel-ide"
FRA_PR = 583  # oppdraget 2026-12-23: loggen starter med skjemakoblingen (#583)
LISENS = "NLOD 2.0 (https://data.norge.no/nlod/no/2.0)"
TERSKEL = {"presisjon": 0.9, "nedre_wilson95": 0.8}
TATT_AV = {"prosjekteieren", "modelleringen (KI-agent og juristagent)"}

SPERRET = re.compile(r"johann|olafsson|finnur(?!o/)", re.IGNORECASE)  # «FinnurO/regel-ide» er reponavnet, ikke en person
EPOST = re.compile(r"[\w.+-]+@[\w-]+\.[\w.-]+")
UUID = re.compile(r"\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b", re.IGNORECASE)

sys.dont_write_bytecode = True


def feil(melding):
    print("FEIL: " + melding, file=sys.stderr)
    sys.exit(1)


def les(sti):
    return json.loads(sti.read_text(encoding="utf-8"))


# --- Tid: flettetidspunktet fra GitHub er UTC; datoen på siden er norsk tid. ---
def _siste_sondag(aar, maaned):
    d = dt.date(aar, maaned + 1, 1) - dt.timedelta(days=1) if maaned < 12 else dt.date(aar, 12, 31)
    return d - dt.timedelta(days=(d.weekday() + 1) % 7)


def oslo_dato(utc_tekst):
    """Dato i Europe/Oslo. zoneinfo brukes når tidssonedataene finnes; ellers EUs regel for sommertid (siste søndag i mars og oktober,
    kl. 01 UTC), som er den som gjelder i Norge. Ingen gjetning: regelen er fast."""
    t = dt.datetime.strptime(utc_tekst, "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=dt.timezone.utc)
    try:
        from zoneinfo import ZoneInfo
        return t.astimezone(ZoneInfo("Europe/Oslo")).date().isoformat()
    except Exception:
        start = dt.datetime.combine(_siste_sondag(t.year, 3), dt.time(1), dt.timezone.utc)
        slutt = dt.datetime.combine(_siste_sondag(t.year, 10), dt.time(1), dt.timezone.utc)
        return (t + dt.timedelta(hours=2 if start <= t < slutt else 1)).date().isoformat()


# --- Målingene ---
def wilson95(k, n):
    z = 1.959964
    p = k / n
    nevner = 1 + z * z / n
    midt = (p + z * z / (2 * n)) / nevner
    margin = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / nevner
    return max(0.0, midt - margin), min(1.0, midt + margin)


def register():
    reg = {}
    for r in les(PRESISJON)["regler"]:
        reg[r["id"]] = [m for m in [r.get("maling")] + (r.get("tidligere") or []) if m]
    return reg


def maling(nr, m, reg):
    for felt in ("hva", "riktige", "n"):
        if felt not in m:
            feil(f"#{nr}: målingen mangler «{felt}»")
    k, n = m["riktige"], m["n"]
    if not (isinstance(k, int) and isinstance(n, int) and 0 <= k <= n and n > 0):
        feil(f"#{nr}: ugyldig k av n ({k} av {n})")
    lav, hoy = wilson95(k, n)
    ut = {
        "hva": m["hva"], "riktige": k, "n": n, "presisjon": round(k / n, 3), "wilson95": [round(lav, 3), round(hoy, 3)],
        "over_terskel": k / n >= TERSKEL["presisjon"] and lav >= TERSKEL["nedre_wilson95"],
        "regel": m.get("regel"), "dato": None, "malt_av": None, "kilde": "PR-beskrivelsen",
    }
    if m.get("regel"):
        if m["regel"] not in reg:
            feil(f"#{nr}: regelen «{m['regel']}» finnes ikke i data/fasit/presisjon.json")
        treff = [x for x in reg[m["regel"]] if x.get("riktige") == k and x.get("n") == n]
        if not treff:
            feil(f"#{nr}: {k} av {n} finnes ikke i målingene for «{m['regel']}» i presisjonsregisteret")
        x = treff[0]
        w = x.get("wilson95")
        if w and (abs(w[0] - lav) > 0.011 or abs(w[1] - hoy) > 0.011):
            print(f"Merk: #{nr} {m['regel']}: Wilson i registeret {w} avviker fra utregnet [{lav:.3f}, {hoy:.3f}]", file=sys.stderr)
        ut.update({"dato": x.get("dato"), "malt_av": x.get("malt_av"), "kilde": "presisjonsregisteret (data/fasit/presisjon.json)"})
    return ut


# --- GitHub ---
def hent_prs(pr_fil):
    if pr_fil:
        return json.loads(Path(pr_fil).read_text(encoding="utf-8"))
    kommando = ["gh", "pr", "list", "--state", "merged", "--repo", REPO, "--limit", "1000", "--json", "number,title,mergedAt,url"]
    try:
        svar = subprocess.run(kommando, capture_output=True, text=True, encoding="utf-8", check=True)
    except (OSError, subprocess.CalledProcessError) as e:
        feil(f"gh pr list feilet: {getattr(e, 'stderr', '') or e}. Bruk --pr-fil med en lagret liste.")
    return json.loads(svar.stdout)


# --- Kontroll av de håndskrevne filene ---
def kontroller_handskrevne(flettet):
    b = les(ARB / "beslutninger.json")
    s = les(ARB / "sporsmal.json")
    p = les(ARB / "pagar.json")
    ider = set()
    for x in b["beslutninger"]:
        for felt in ("id", "dato", "tema", "tatt_av", "beslutning", "begrunnelse", "kilder", "pr"):
            if felt not in x:
                feil(f"beslutning {x.get('id')}: mangler «{felt}»")
        if x["tatt_av"] not in TATT_AV:
            feil(f"beslutning {x['id']}: tatt_av må være én av {sorted(TATT_AV)}")
        dt.date.fromisoformat(x["dato"])
        if x["id"] in ider:
            feil(f"id {x['id']} står to ganger")
        ider.add(x["id"])
        for nr in x["pr"]:
            if nr not in flettet:
                print(f"Merk: beslutning {x['id']} viser til #{nr}, som ikke er flettet", file=sys.stderr)
    for x in s["sporsmal"]:
        for felt in ("id", "tema", "tittel", "bakgrunn", "sporsmal", "pr"):
            if felt not in x:
                feil(f"spørsmål {x.get('id')}: mangler «{felt}»")
        if x["id"] in ider:
            feil(f"id {x['id']} står to ganger")
        ider.add(x["id"])
    for x in p["arbeid"]:
        for felt in ("id", "tema", "tittel", "beskrivelse", "startet"):
            if felt not in x:
                feil(f"arbeid {x.get('id')}: mangler «{felt}»")
        if x["id"] in ider:
            feil(f"id {x['id']} står to ganger")
        ider.add(x["id"])
    return len(b["beslutninger"]), len(s["sporsmal"]), len(p["arbeid"])


def sperr(navn, tekst):
    for regex, hva in ((SPERRET, "personnavn"), (EPOST, "e-postadresse"), (UUID, "UUID")):
        m = regex.search(tekst)
        if m:
            feil(f"{navn}: {hva} funnet («{m.group(0)}»). Fila skrives ikke.")


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--pr-fil", help="lagret utdata fra gh pr list --json number,title,mergedAt,url")
    ap.add_argument("--fra", type=int, default=FRA_PR, help=f"første PR i loggen (standard {FRA_PR})")
    a = ap.parse_args()

    prs = [x for x in hent_prs(a.pr_fil) if x["number"] >= a.fra and x.get("mergedAt")]
    prs.sort(key=lambda x: (x["mergedAt"], x["number"]), reverse=True)
    flettet = {x["number"] for x in prs}
    merknader = {m["nr"]: m for m in les(ARB / "pr-merknader.json")["merknader"]}
    for nr in merknader:
        if nr not in flettet:
            print(f"Merk: merknaden for #{nr} gjelder en PR som ikke er flettet (eller er før #{a.fra})", file=sys.stderr)
    reg = register()

    logg, andre, ikke = [], [], []
    for pr in prs:
        nr = pr["number"]
        rad = {"nr": nr, "dato": oslo_dato(pr["mergedAt"]), "flettet": pr["mergedAt"], "tittel": pr["title"], "url": pr["url"]}
        m = merknader.get(nr)
        if m is None:
            ikke.append(rad)
        elif m.get("med"):
            if not m.get("sammendrag"):
                feil(f"#{nr}: «sammendrag» mangler")
            rad.update({"kategori": m.get("kategori"), "omrade": m.get("omrade"), "sammendrag": m["sammendrag"],
                        "presisjon": [maling(nr, x, reg) for x in m.get("presisjon") or []], "ikke_malt": m.get("ikke_malt")})
            if not rad["presisjon"] and not rad["ikke_malt"]:
                feil(f"#{nr}: uten målinger må merknaden si hvorfor («ikke_malt»)")
            logg.append(rad)
        else:
            rad.update({"kategori": m.get("kategori"), "grunn": m.get("grunn")})
            andre.append(rad)

    nb, ns, np_ = kontroller_handskrevne(flettet)
    ut = {
        "_kilde": f"nettside/tools/eksporter-arbeidslogg.py: gh pr list --state merged --repo {REPO} (nummer, tittel, flettetidspunkt, lenke) "
                  "og de håndskrevne merknadene i arbeid/pr-merknader.json. Målingene er regnet fra k av n og kontrollert mot "
                  "data/fasit/presisjon.json.",
        "_lisens": LISENS,
        "eksportert": dt.datetime.now(dt.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "repo": REPO,
        "fra_pr": a.fra,
        "terskel": dict(TERSKEL, tekst="Sikker betyr presisjon minst 0,9 og nedre grense i Wilson-intervallet (95 %) minst 0,8, målt av to "
                                         "uavhengige juristagenter (KI). Et svar er riktig bare når begge sier riktig, og usikker teller som feil."),
        "teller": {"logg": len(logg), "andre": len(andre), "ikke_beskrevet": len(ikke), "beslutninger": nb, "sporsmal": ns, "pagar": np_},
        "logg": logg,
        "andre": andre,
        "ikke_beskrevet": ikke,
    }
    tekst = json.dumps(ut, ensure_ascii=False, indent=1) + "\n"
    sperr("logg.json", tekst)
    for navn in ("pr-merknader.json", "beslutninger.json", "sporsmal.json", "pagar.json"):
        sperr(navn, (ARB / navn).read_text(encoding="utf-8"))
    (ARB / "logg.json").write_text(tekst, encoding="utf-8", newline="\n")
    print(f"{len(logg)} i loggen, {len(andre)} andre, {len(ikke)} ikke beskrevet; {nb} beslutninger, {ns} spørsmål, {np_} pågår")
    if ikke:
        print("Ikke beskrevet ennå (legg til i pr-merknader.json): " + ", ".join(f"#{x['nr']}" for x in ikke))


if __name__ == "__main__":
    main()

"""Regner ut målingen per feiltype av lista «Feil i lovverket» fra forvaltningstvilling.no.

  python -I data/fasit/eksterne/forvaltningstvilling/presisjon/mal.py

Leser utvalg.json, pakke-<n>.json og svar-<n>-a.json / svar-<n>-b.json (to uavhengige juristagenter, instruks-jurist.md). Et funn er riktig
bare når begge sier «reell_feil»; «usikker» teller som feil. Wilson 95 % (z = 1,96). Terskel: presisjon ≥ 0,9 og nedre grense ≥ 0,8.
Alle typene regnes ut og publiseres, uansett resultat; ingen delmengde velges etter svarene. Skriver maling.json.
"""
import json
import math
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
TERSKEL, NEDRE, Z = 0.9, 0.8, 1.96


def wilson(k, n):
    p = k / n
    nevner = 1 + Z * Z / n
    midt = (p + Z * Z / (2 * n)) / nevner
    halv = Z * math.sqrt(p * (1 - p) / n + Z * Z / (4 * n * n)) / nevner
    return max(0.0, midt - halv), min(1.0, midt + halv)


def les(navn):
    return json.loads((MAPPE / navn).read_text(encoding="utf-8"))


def main():
    utvalg = les("utvalg.json")
    svar = {"a": {}, "b": {}}
    n_pakker = len(list(MAPPE.glob("pakke-*.json")))
    for n in range(1, n_pakker + 1):
        ider = [f["id"] for f in les(f"pakke-{n}.json")["funn"]]
        for j in ("a", "b"):
            v = {x["id"]: x for x in les(f"svar-{n}-{j}.json")["vurderinger"]}
            if sorted(v) != sorted(ider):
                raise SystemExit(f"svar-{n}-{j}.json har ikke de samme id-ene som pakke-{n}.json")
            svar[j].update(v)
    ut = {"beskrivelse": "Måling av lista «Feil i lovverket» fra forvaltningstvilling.no (commit b9796abb, 2027-01-01) per feiltype. Frøene "
                         "ble skrevet inn før trekningen (fro.json). To uavhengige juristagenter (KI) per funn, mot korpuset (bare SELECT) og "
                         "åpne kilder, aldri lovdata.no. Riktig = begge sier reell_feil; usikker teller som feil.",
          "dato": "2027-01-01", "terskel": {"presisjon": TERSKEL, "nedre_wilson95": NEDRE},
          "metode": "to juristagenter (KI), Agent-verktøyet; usikker = feil", "typer": {}}
    for typ, u in utvalg["typer"].items():
        ider = u["id"]
        k = sum(1 for i in ider if svar["a"][i]["dom"] == "reell_feil" and svar["b"][i]["dom"] == "reell_feil")
        n = len(ider)
        lav, hoy = wilson(k, n)
        ikke = [{"id": i, "a": svar["a"][i]["dom"], "b": svar["b"][i]["dom"], "begrunnelse_a": svar["a"][i]["begrunnelse"],
                 "begrunnelse_b": svar["b"][i]["begrunnelse"]} for i in ider
                if not (svar["a"][i]["dom"] == "reell_feil" and svar["b"][i]["dom"] == "reell_feil")]
        ut["typer"][typ] = {
            "populasjon": u["populasjon"], "n": n, "hele_populasjonen": n == u["populasjon"], "fro": u["fro"], "riktige": k,
            "presisjon": round(k / n, 3), "wilson95": [round(lav, 3), round(hoy, 3)],
            "per_jurist": {j: sum(1 for i in ider if svar[j][i]["dom"] == "reell_feil") for j in ("a", "b")},
            "enige": sum(1 for i in ider if svar["a"][i]["dom"] == svar["b"][i]["dom"]),
            "holder_terskelen": k / n >= TERSKEL and lav >= NEDRE,
            "ikke_riktige": ikke}
        r = ut["typer"][typ]
        print(f"{typ:11} {k}/{n} av {u['populasjon']}  {r['presisjon']:.3f} ({lav:.3f}–{hoy:.3f})  a={r['per_jurist']['a']} "
              f"b={r['per_jurist']['b']}  {'HOLDER' if r['holder_terskelen'] else 'holder ikke'}")
    (MAPPE / "maling.json").write_text(json.dumps(ut, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

"""Kobler biblioteket over lokale regler fra kommunenes egne nettsider til kommunemasterne og skriver avviksfila (docs/41 §6).

  python lag_avvik.py <sti til lf-lokale-forskrifter.json>

Biblioteket er laget av en skrapeagent fra kommunenes egne sider, uten lovdata.no (forarbeid 2026-12-24). Bare metadata brukes og skrives:
tittel, dato, kildetype, hjemmel, tjenesteområde og kilde-URL. Tekstene publiseres ikke.

Skriver:
- avvik/lokale-regler.json: avvikene i formatet POST /api/kommunetjenester/avvik leser (KommuneAvvikFil), ett per post og master;
- avvik/lokale-regler-oversikt.json: alle postene (også de uten master) med koblingen og grunnen, for nettsiden.

Koblingen er bare regler, ingen KI (prosjekteierens bindende rammer 2026-12-24):
1. Hjemmelen i posten mot masterens hjemmel for lokal forskrift (gebyrregulativ: mot hjemmelen for lokal pris). Treffer hjemmelen flere
   mastere, avgjør tittelregelen; ellers kobles posten ikke. Hjemler merket «[utledet]» er utledet fra tittelen og er svakere, og regelen
   sier det.
2. Ellers tjenesteområdet og tittelen (TITTELREGLER under).
3. Gebyrregulativ går bare til mastere med fasetten lokal_pris, aldri til variasjonsnivået. Andre poster går ikke til en master som er
   «nasjonalt lik»; de telles som mulig nivåfeil i uklarhetene.
Alle avvik er «maskinelt foreslått» og vises som «mulig lokal regel». Skriptet ser ikke om regelen er opphevet («gyldighet ikke kontrollert»).
"""
import collections
import json
import re
import sys
from pathlib import Path

MAPPE = Path(__file__).resolve().parent
FASIT = MAPPE.parent / "kommune-mastere.json"
UT = MAPPE / "avvik"
KILDE = "lokale-regler-2026-12-24"

TYPE = {"forskrift": "lokal_forskrift", "gebyrregulativ": "egenbetaling", "vedtekt": "egne_vilkar", "retningslinje": "egne_vilkar",
        "tjenestebeskrivelse med hjemmel": "egne_vilkar"}

# Lovene slik kommunene skriver dem (kortnavn eller «lov <dato> nr. <n>»), til kilden i fasitfila.
LOVER = [
    (r"opplærings?lova|opplæringslov|lov (av )?9\. juni 2023 nr\.? ?30", "lov-2023-06-09-30"),
    (r"barnehagelov|lov (av )?17\. juni 2005 nr\.? ?64", "lov-2005-06-17-64"),
    (r"forurensningslov|forureiningslov|lov (av )?13\. mars 1981 nr\.? ?6\b", "lov-1981-03-13-6"),
    (r"vass- og avløpsanleggslov|vann- og avløpsanleggslov|kommunale vass- og avløpsanlegg|kommunale vann- og avløpsanlegg", "lov-2025-06-06-26"),
    (r"forurensningsforskrift|forureiningsforskrift", "forskrift-2024-12-20-3400"),
    (r"brann- og eksplosjonsvernlov|vern mot brann, eksplosjon", "lov-2002-06-14-20"),
    (r"plan- og bygningslov|plan- og bygningslova|planlegging og byggesaksbehandling", "lov-2008-06-27-71"),
    (r"matrikkellov|matrikkellova|eigedomsregistrering|eiendomsregistrering", "lov-2005-06-17-101"),
    (r"eierseksjonslov|eigarseksjonslov", "lov-2017-06-16-65"),
    (r"havne- og farvannslov|hamne- og farvasslov", "lov-2019-06-21-70"),
    (r"motorferdsellov|motorferdsel i utmark", "lov-1977-06-10-82"),
    (r"alkohollov", "lov-1989-06-02-27"),
    (r"serveringslov", "lov-1997-06-13-55"),
    (r"eigedomsskattelov|eiendomsskattelov", "lov-1975-06-06-29"),
    (r"(?<!industri)konsesjonslov", "lov-2003-11-28-98"),
    (r"helse- og omsorgstjenestelov|kommunale helse- og omsorgstjenester", "lov-2011-06-24-30"),
    (r"vegtrafikklov", "lov-1965-06-18-4"),
    (r"viltlov|jakt, fangst og felling", "lov-2025-06-20-102"),
]
PARAGRAF = re.compile(r"§+\s*(\d+(?:-\d+)?\s?[a-z]?)\b", re.IGNORECASE)

# Tittelregler: (kildetyper, regex på tittelen, mastere). Første treff vinner. Bare klare ord; et vagt ord gir ingen kobling.
ALLE = set(TYPE)
IKKE_GEBYR = ALLE - {"gebyrregulativ"}
GEBYR = {"gebyrregulativ"}
TITTELREGLER = [
    (ALLE, r"\bbål|brenning|brenne", ["brann-bal"]),
    (ALLE, r"fyrverkeri", ["brann-fyrverkeri-avfyring"]),
    (IKKE_GEBYR, r"ordensreglement|ordensreglar|ordensregler for (grunn)?sk", ["skole-bortvising"]),
    (IKKE_GEBYR, r"skolekrets|skulekrins|skolekrins|skoletilhørighet|skuletilhøyrsle|opptaksområde|skolegrense", ["skole-plass"]),
    (IKKE_GEBYR, r"skolefritidsordning|\bsfo\b|\baks\b|aktivitetsskolen", ["skole-sfo"]),
    (IKKE_GEBYR, r"kulturskole|kulturskule", ["skole-kulturskole"]),
    (IKKE_GEBYR, r"permisjon.*(skole|skule|elev|opplæring)|(elev|skole|skule).*permisjon", ["skole-permisjon"]),
    (IKKE_GEBYR, r"skoleskyss|skuleskyss|farlig skoleveg|farleg skuleveg", ["skole-skyss"]),
    (IKKE_GEBYR, r"barnehage", ["bhg-plass"]),
    (IKKE_GEBYR, r"langtidsopphold|sjukeheim|sykehjem|venteliste", ["ho-langtid"]),
    (IKKE_GEBYR, r"salgs- og skjenke|sals- og skjenke|alkoholpolitisk|salgstid|salstid", ["alk-salg", "alk-skjenk"]),
    (IKKE_GEBYR, r"skjenk", ["alk-skjenk"]),
    (IKKE_GEBYR, r"åpningstid.*servering|serveringsstad|serveringssted", ["serv-bevilling"]),
    (IKKE_GEBYR, r"motorferdsel|snøskuter|snøscooter|scooterløyp|skuterløyp", ["motorferdsel"]),
    (IKKE_GEBYR, r"beboerparkering|bebuarparkering", ["park-beboer"]),
    (IKKE_GEBYR, r"adressering|adresse|vegnavn|vegnamn|gatenavn", ["matr-adresse"]),
    (IKKE_GEBYR, r"konsesjonsfrihet|konsesjonsgrense|nedsatt konsesjon|boplikt|buplikt", ["lb-konsesjon"]),
    (IKKE_GEBYR, r"viltfond", ["vilt-fond"]),
    (IKKE_GEBYR, r"hjortevilt|elg|hjort|minsteareal|fellingskvote|beverjakt", ["vilt-fellingstillatelse"]),
    (IKKE_GEBYR, r"spesielle miljøtiltak|\bsmil\b", ["lb-smil"]),
    (IKKE_GEBYR, r"nærings- og miljøtiltak i skog|\bnmsk\b", ["lb-nmsk"]),
    (IKKE_GEBYR, r"eiendomsskatt|eigedomsskatt", ["eskatt-klage"]),
    (IKKE_GEBYR, r"slam|septik", ["avl-slam"]),
    (IKKE_GEBYR, r"utslipp|separat|mindre avløp|private avløp|spredt avløp", ["avl-utslipp"]),
    (IKKE_GEBYR, r"oljetank|nedgravde (olje|tank)", ["oljetank"]),
    (IKKE_GEBYR, r"renovasjon|avfall|husholdningsavfall|hushaldsavfall", ["renovasjon"]),
    (IKKE_GEBYR, r"vann og avløp|vatn og avløp|vass- og avløp|vann- og avløp|abonnementsvilkår|sanitærreglement|\bva-", ["va-tilknytning"]),
    (IKKE_GEBYR, r"feiing|feie|tilsyn med fyring", ["brann-feiing"]),
    (IKKE_GEBYR, r"\bhavn|\bhamn|småbåthavn|kai\b", ["havn-tiltak"]),
    # Gebyrregulativ: bare til mastere med lokal_pris. En samletittel kan gi flere.
    (GEBYR, r"byggesak|plan- og bygg|plan, bygg|bygge", ["pbl-tillatelse"]),
    (GEBYR, r"oppmåling|matrikkel|delesak|kart- og oppmåling", ["matr-deling"]),
    (GEBYR, r"seksjonering|eierseksjon|eigarseksjon", ["seksjonering"]),
    (GEBYR, r"reguleringsplan|private plan|planforslag|plansak", ["pbl-privat-plan"]),
    # [Ny, målingen 2026-12-24] Gebyr for saksbehandling, kontroll og tilsyn med private (mindre) avløpsanlegg er prisen for utslippstillatelsen,
    # ikke for tilknytning til kommunalt vann og avløp (Gol og Stange i utvalget). Står foran slam og vann.
    (GEBYR, r"(saksbehandling|kontroll|tilsyn).*avløpsanlegg|utslippstillatelse|utsleppsløyve|private? avløp|mindre avløp|separate? avløp", ["avl-utslipp"]),
    (GEBYR, r"slam|septik", ["avl-slam"]),
    (GEBYR, r"renovasjon|avfall", ["renovasjon"]),
    (GEBYR, r"feiing|feie|tilsyn med fyring", ["brann-feiing"]),
    (GEBYR, r"\bvann|\bvatn|avløp|\bva\b|vass", ["va-tilknytning"]),
    (GEBYR, r"\bhavn|\bhamn|kaiavgift|anløpsavgift", ["havn-tiltak"]),
]
# Samletitler for kommunale avgifter gir flere mastere (vann, avløp, renovasjon, feiing).
SAMLEGEBYR = re.compile(r"kommunale avgifter|kommunale gebyr", re.IGNORECASE)
ANNET_OMRADE = re.compile(r"kultursk|barnehage|\bsfo\b|skole|skule|bygg|plan|oppmåling|matrikkel|helse|omsorg", re.IGNORECASE)


# En forskrift eller retningslinje om gebyr eller betaling er et prisregulativ og går til fasetten lokal_pris.
GEBYRORD = re.compile(r"gebyr|avgift|betalingssats|prisliste|priser\b|egenbetaling|eigenbetaling", re.IGNORECASE)


PRISHJEMLER = set()  # (kilde, paragraf) for lokal pris på en master; fylles i main()


def lov_og_paragrafer(tekst):
    lover = {k for mønster, k in LOVER if re.search(mønster, tekst or "", re.IGNORECASE)}
    return lover, paragrafer(tekst)


def er_gebyr(post):
    """Et gebyrregulativ, en tittel om gebyr eller betaling, eller en hjemmel som er hjemmelen for lokal pris (pbl. § 33-1 o.l.)."""
    if post["kildetype"] == "gebyrregulativ" or GEBYRORD.search(post["tittel"]):
        return True
    lover, par = lov_og_paragrafer(post.get("hjemmel"))
    return any((l, p) in PRISHJEMLER for l in lover for p in par)


def paragrafer(tekst):
    return {re.sub(r"\s+", "", p).lower() for p in PARAGRAF.findall(tekst or "")}


def eid_paragraf(eid):
    return eid.split("/")[0].lstrip("§").lower()


def hjemmeltreff(post, mastere):
    """Masterne der postens hjemmel treffer masterens hjemmel for lokal forskrift (eller lokal pris for gebyrregulativ)."""
    tekst = post.get("hjemmel") or ""
    if not tekst:
        return [], None
    lover, par = lov_og_paragrafer(tekst)
    if not lover:
        return [], None
    gebyr = er_gebyr(post)
    treff = []
    for m in mastere:
        hj = (m["lokal_pris"] or {}).get("hjemler", []) if gebyr else m["lokal_variasjon"]["hjemler_lokal_forskrift"]
        for h in hj:
            if h["kilde"] in lover and (not par or eid_paragraf(h["eid"]) in par):
                treff.append(m["id"])
                break
    regel = "hjemmel-utledet" if "[utledet" in tekst else "hjemmel"
    return treff, regel


def tittelregel(post):
    t = post["tittel"]
    gebyr = er_gebyr(post)
    if gebyr and SAMLEGEBYR.search(t) and not ANNET_OMRADE.search(t):
        return ["va-tilknytning", "renovasjon", "brann-feiing"], "tittel:samlegebyr"
    for typer, mønster, mal in TITTELREGLER:
        if (typer is GEBYR) == gebyr and re.search(mønster, t, re.IGNORECASE):
            return mal, "tittel:" + "+".join(mal)
    return [], None


def koble(post, mastere, per_id):
    h, hregel = hjemmeltreff(post, mastere)
    t, tregel = tittelregel(post)
    if h and not t and post["kildetype"] == "retningslinje" and not er_gebyr(post):
        return [], f"hjemmel alene for en retningslinje ({', '.join(h)}), ingen tittelregel"
    # [Ny, hjemmelsrunden 2026-12-24] Et hjemmeltreff på loven alene (posten nevner ingen paragraf) som tittelregelen ikke støtter, viker
    # for tittelregelen. Før rettingen av hjemlene for lokal forskrift traff postene om bålbrenning riktig master via et galt ledd
    # (brann- og eksplosjonsvernloven § 7); nå avgjør tittelen. Et treff med paragraf beholdes (også et utledet), ellers ga regelen nye
    # feil (tømming av avløp til vann og avløp, «brannforebyggende» til byggesak).
    svak = not paragrafer(post.get("hjemmel"))
    if h and t and svak and not set(h) & set(t):
        h = []
    if len(h) == 1:
        mal, regel = h, hregel + (f"+{tregel}" if tregel and h[0] in t else "")
    elif len(h) > 1:
        snitt = [m for m in h if m in t]
        if not snitt:
            return [], f"{hregel}: flere mulige mastere ({', '.join(h)}) og ingen tittelregel avgjør"
        mal, regel = snitt, f"{hregel}+{tregel}"
    elif t:
        mal, regel = t, tregel
    else:
        return [], "ingen regel traff (tjenesteområde «" + post["tjenesteomrade"] + "»)"
    gebyr = er_gebyr(post)
    ok, grunner = [], []
    for m in mal:
        rad = per_id.get(m)
        if rad is None:
            grunner.append(f"masteren {m} finnes ikke")
        elif gebyr and not rad["lokal_pris"]:
            grunner.append(f"{m} har ikke fasetten lokal pris")
        elif not gebyr and rad["lokal_variasjon"]["niva"] == "nasjonalt_lik":
            grunner.append(f"{m} er nasjonalt lik (mulig nivåfeil)")
        else:
            ok.append(m)
    return ok, regel if ok else "; ".join(grunner)


def kort_hjemmel(h):
    if not h:
        return None
    h = re.sub(r"\s+", " ", h).strip()
    return h if len(h) <= 240 else h[:237] + "…"


def main():
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    bibliotek = json.loads(Path(sys.argv[1]).read_text(encoding="utf-8"))
    fasit = json.loads(FASIT.read_text(encoding="utf-8"))
    mastere = fasit["mastere"]
    per_id = {m["id"]: m for m in mastere}
    for m in mastere:
        for h in (m["lokal_pris"] or {}).get("hjemler", []):
            PRISHJEMLER.add((h["kilde"], eid_paragraf(h["eid"])))
    avvik, oversikt = [], []
    teller = collections.Counter()
    nivafeil = collections.Counter()
    # [Ny, målingen 2026-12-24] Skrapefeil funnet i målingen av de lokale forskriftene. www.valer.kommune.no er Våler i Østfold (3114); de samme
    # postene ble også lagt på Våler i Innlandet (3419), og de dublettene tas ut. Kragerø-posten 76473e3975a5 har tittelen fra ordensreglementet
    # for skolene, men id og dato fra politivedtekten (to lenker slått sammen), og kobles ikke.
    vaaler_ostfold = {q["url"] for q in bibliotek["poster"] if q["kommunenummer"] == "3114"}
    poster = [q for q in bibliotek["poster"] if not (q["kommunenummer"] == "3419" and q["url"] in vaaler_ostfold)]
    teller["skrapefeil_vaaler_dublett"] = len(bibliotek["poster"]) - len(poster)
    ikke_koble = {"76473e3975a5": "tittel og Lovdata-id hører til to ulike dokumenter på kommunens side (målingen 2026-12-24)"}
    maling_lokale = json.loads((MAPPE / "presisjon" / "maling-lokale.json").read_text(encoding="utf-8")) \
        if (MAPPE / "presisjon" / "maling-lokale.json").exists() else None
    lokale_sikre = bool(maling_lokale and maling_lokale["sikker"])

    def komma(x):
        return f"{x:.2f}".replace(".", ",")
    for p in poster:
        mal, regel = koble(p, mastere, per_id)
        if p["id"] in ikke_koble:
            mal, regel = [], ikke_koble[p["id"]]
        teller["koblet" if mal else "ikke_koblet"] += 1
        # [Ny, målingen 2026-12-24] Delmengden «forskrift med lokal Lovdata-id lest fra kommunens egen lenke, koblet til en master» er målt
        # (presisjon/maling-lokale.json): reell lokal forskrift og koblingen holder terskelen, så den er sikker. Hjemmelen i biblioteket er
        # ikke målt sikker, og gyldigheten er ikke kontrollert.
        sikker = lokale_sikre and bool(p.get("lovdata_id_fra_lenke")) and bool(mal)
        teller["sikker"] += 1 if sikker else 0
        if "nasjonalt lik" in (regel or ""):
            for m in re.findall(r"([a-z0-9-]+) er nasjonalt lik", regel):
                nivafeil[m] += 1
        dato = p.get("dato") if p.get("dato") and re.fullmatch(r"\d{4}-\d{2}-\d{2}", p["dato"]) else None
        oversikt.append({
            "id": p["id"], "kommunenummer": p["kommunenummer"], "kommune": p["kommune"], "tittel": p["tittel"], "kildetype": p["kildetype"],
            "tjenesteomrade": p["tjenesteomrade"], "hjemmel": kort_hjemmel(p.get("hjemmel")), "dato": dato, "kilde_url": p["url"],
            "lovdata_id": p.get("lovdata_id_fra_lenke"), "mastere": mal, "regel": regel, "sikker": sikker,
        })
        for m in mal:
            teller["avvik"] += 1
            avvik.append({
                "id": f"{p['id']}:{m}", "kommunenummer": p["kommunenummer"], "organisasjonsnummer": None, "master": m,
                "type": "egenbetaling" if er_gebyr(p) else TYPE[p["kildetype"]], "tittel": p["tittel"][:300], "kilde_url": p["url"], "dato": dato,
                "hjemmel": kort_hjemmel(p.get("hjemmel")), "utfort_av": None,
                "merknad": (f"Lokal forskrift ({p['tjenesteomrade']}) med lokal Lovdata-id fra kommunens egen lenke. Målt sikker: reell lokal "
                            f"forskrift {komma(maling_lokale['a_reell']['presisjon'])} og kobling {komma(maling_lokale['b_kobling']['presisjon'])} "
                            f"(n={maling_lokale['n']}, frø {maling_lokale['fro']}, {maling_lokale['dato']}). Hjemmelen er ikke målt sikker. "
                            f"Gyldighet ikke kontrollert. Koblet med regelen {regel}.") if sikker else
                           f"Mulig lokal regel ({p['kildetype']}, {p['tjenesteomrade']}). Gyldighet ikke kontrollert. Koblet med regelen {regel}.",
            })
    UT.mkdir(exist_ok=True)
    (UT / "lokale-regler.json").write_text(json.dumps({"kilde": KILDE, "avvik": avvik}, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    per_master = collections.Counter(a["master"] for a in avvik)
    (UT / "lokale-regler-oversikt.json").write_text(json.dumps({
        "beskrivelse": "Biblioteket over lokale regler fra kommunenes egne nettsider (uten lovdata.no), bare metadata, koblet til kommunemasterne "
                       "med regler i lag_avvik.py. Alt er maskinelt foreslått og «mulig lokal regel», unntatt forskriftene med lokal Lovdata-id "
                       "fra kommunens egen lenke som er koblet til en master (sikker = true): den delmengden er målt sikker 2026-12-24 "
                       "(presisjon/maling-lokale.json). Gyldigheten er ikke kontrollert.",
        "maling": maling_lokale and {k: maling_lokale[k] for k in ("dato", "fro", "populasjon", "n", "a_reell", "b_kobling", "a_og_b", "c_hjemmel", "sikker")},
        "kilde": KILDE, "generert": bibliotek.get("generert"), "antall_poster": len(oversikt),
        "teller": dict(teller), "per_master": dict(per_master.most_common()),
        "mulige_nivafeil": dict(nivafeil.most_common()),
        "ikke_koblet_per_grunn": dict(collections.Counter(re.sub(r"\(.*", "", o["regel"]).strip() for o in oversikt if not o["mastere"]).most_common(15)),
        "kontroll": {"utvalg": 40, "fro": 20261224, "reell_lokal_regel": [32, 40], "tjenesteomrade": [34, 40], "hjemmel": [11, 15],
                     "merknad": "Kontrollen er gjort av skrapeagenten selv på et utvalg den så etterpå (filteret ble strammet mot det); ikke en "
                                "uavhengig måling. Koblingen til master er ikke målt."},
        "poster": oversikt,
    }, ensure_ascii=False, separators=(",", ":")).replace("},{", "},\n{") + "\n", encoding="utf-8")
    print(json.dumps({"teller": dict(teller), "per_master": dict(per_master.most_common(25)), "nivafeil": dict(nivafeil.most_common())},
                     ensure_ascii=False, indent=1))


if __name__ == "__main__":
    main()

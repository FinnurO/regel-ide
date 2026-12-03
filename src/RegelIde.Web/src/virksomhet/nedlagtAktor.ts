import type { Navneformgrunn } from '../api/types';
import { norskDato } from '../rettskilde/hjemmelsstatusTekst';

/**
 * [Ny, nedlagte aktører, Johanns avgjørelse 2026-12-03] Visningen av en nedlagt aktør, som en ren modul (docs/09 §17, §61) med vitest
 * (`nedlagtAktor.test.ts`). Én kilde for «Nedlagt fra <dato>» og for etiketten på navneformen av typen `gjeldende`, brukt av startsiden
 * «Til vurdering», aktørsiden (toppen, Identitet, hjemmelkortet, fanen Navneformer), aktørlisten, aktørkøen, begrepssiden og taggene i
 * lovteksten.
 *
 * Problemet som ble meldt: «Sosialdepartementet | Sosialdepartementet – Gjeldende navn | 29 funn». Dataene er riktige. Navneformtypen
 * `gjeldende` betyr navnet aktøren hadde mens den fantes (docs/33 §5.9: «Det siste navnet er navneform `gjeldende` (gyldig til
 * nedleggelsen)»), men «Gjeldende navn» leses som at departementet finnes i dag. Rettelsen er i visningen, ikke i data: ingen
 * datamigrering, og `navneformgrunn` er fortsatt `gjeldende`.
 */

/** Feltene på aktøren som avgjør om den er nedlagt. `VirksomhetDto` og radene i `TilVurderingDto` har dem. */
export interface AktorLivslop {
  livsstatus?: string | null;
  aktiv?: boolean | null;
  gyldigFra?: string | null;
  gyldigTil?: string | null;
}

/**
 * Nedlagt: `livsstatus = 'nedlagt'`, eller `aktiv = false` MED en siste dag (`gyldigTil`). `aktiv = false` alene er «sovende» (seedet,
 * ikke valgbar for nytt arbeid) og sier ikke at noe er nedlagt (CLAUDE.md §9). Den levende Barne- og familiedepartementet har i dag
 * `aktiv = false` uten `gyldigTil` (målt mot den delte basen 2026-12-03), og skal ikke merkes.
 */
export function erNedlagt(a: AktorLivslop | null | undefined): boolean {
  if (!a) return false;
  return a.livsstatus === 'nedlagt' || (a.aktiv === false && !!a.gyldigTil);
}

/**
 * Nedleggelsesdatoen (ÅÅÅÅ-MM-DD): dagen etter siste dag. `gyldigTil` er SISTE dag aktøren fantes (`Virksomhet.GyldigTil`, satt til
 * «nedlagt − 1 dag» i `DepartementLivslopTjeneste`), så Sosialdepartementet med `gyldigTil` 2004-09-30 ble nedlagt 2004-10-01. Null når
 * `gyldigTil` mangler eller ikke er en dato (ingen gjettet dato, CLAUDE.md §8).
 */
export function nedleggelsesdato(gyldigTil: string | null | undefined): string | null {
  if (!gyldigTil) return null;
  const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(gyldigTil);
  if (!m) return null;
  const d = new Date(Date.UTC(Number(m[1]), Number(m[2]) - 1, Number(m[3]) + 1));
  return d.toISOString().slice(0, 10);
}

/** «Nedlagt fra 01.10.2004», eller bare «Nedlagt» når datoen mangler. Null for en aktør som ikke er nedlagt.
 * [ENDRET, Johanns avgjørelse 2026-12-03] «fra»: datoen er første dag aktøren ikke fantes (dagen etter `gyldigTil`), ikke siste dag. */
export function nedlagtEtikett(a: AktorLivslop | null | undefined): string | null {
  if (!erNedlagt(a)) return null;
  const dato = nedleggelsesdato(a!.gyldigTil);
  return dato ? `Nedlagt fra ${norskDato(dato)}` : 'Nedlagt';
}

/** Forklaringen i `title` på merket: perioden etter vedtakene, med siste dag. */
export function nedlagtForklaring(a: AktorLivslop): string {
  const fra = norskDato(a.gyldigFra ?? null);
  const til = norskDato(a.gyldigTil ?? null);
  const periode = fra && til ? `Fantes ${fra}–${til} etter vedtakene.` : til ? `Siste dag ${til} etter vedtakene.` : 'Datoen for nedleggelsen er ikke registrert.';
  return `Nedlagt. ${periode} Ingen kobling til Enhetsregisteret.`;
}

/**
 * «Offisielt navn (01.01.2002–30.09.2004)», «Offisielt navn (til 30.09.2004)» når fra-datoen mangler, «Offisielt navn (fra …)» når
 * til-datoen mangler, og «Offisielt navn» uten datoer. Perioden er aktørens (`gyldigFra`/`gyldigTil`), som er perioden navnet var gjeldende i.
 */
export function offisieltNavnEtikett(a: AktorLivslop): string {
  const fra = norskDato(a.gyldigFra ?? null);
  const til = norskDato(a.gyldigTil ?? null);
  if (fra && til) return `Offisielt navn (${fra}–${til})`;
  if (til) return `Offisielt navn (til ${til})`;
  if (fra) return `Offisielt navn (fra ${fra})`;
  return 'Offisielt navn';
}

/** Etikettene for navneformgrunnene. Speilet av `NAVNEFORMGRUNN_VALG` i `Navneformgrunn.tsx`, som henter tekstene herfra. */
export const NAVNEFORMGRUNN_ETIKETT: Readonly<Record<Navneformgrunn, string>> = {
  gjeldende: 'Gjeldende navn',
  utgatt: 'Utgått navn',
  kortform: 'Kortform',
  feilskriving: 'Feilskriving',
  parallellnavn: 'Parallellnavn',
  generisk: 'Generisk omtale',
};

/**
 * DEN felles funksjonen for etiketten på en navneformgrunn. `gjeldende` på en nedlagt aktør blir «Offisielt navn (fra–til)»; alt annet er
 * uendret. Uten `aktor` (kalleren vet ikke hvilken aktør navneformen hører til) er etiketten den vanlige. En ukjent grunn gis tilbake rå
 * (samme regel som `NavneformgrunnTag`: «ikke funnet ≠ oppfunnet»).
 */
export function navneformgrunnEtikett(grunn: string, aktor?: AktorLivslop | null): string {
  if (grunn === 'gjeldende' && aktor && erNedlagt(aktor)) return offisieltNavnEtikett(aktor);
  return (NAVNEFORMGRUNN_ETIKETT as Record<string, string>)[grunn] ?? grunn;
}

/** En aktør i etterfølgerlinjen: id-en (lenken) og navnet slik kanten viser det. */
export interface Etterfolgeraktor { id: string; navn: string }

/**
 * Det etterfølgerlinjen på aktørsiden viser for en nedlagt aktør (Johanns avgjørelse 2026-12-03):
 * - `erstattet`: `erstattetAvId` finnes → «Erstattet av <aktør>».
 * - `kanter`: R etterfolger TIL aktøren som ikke er avvist. `godkjente` → «Etterfølger: <aktør>»; `forslag` (maskinelt eller manuelt
 *   foreslått, eller faglig vurdert, altså det forslagskøen viser med `?type=etterfolger`) → «Etterfølger foreslått: <aktør> (forslag)».
 * - `ikke_registrert`: ingen av delene → «Etterfølger ikke registrert».
 *
 * Modellen (docs/33 §5.9, «Fra = etterfølgeren»; `EtterfolgerHull`): kanten går FRA etterfølgeren TIL den nedlagte. Sosialdepartementet har
 * i den delte basen to slike (Arbeids- og sosialdepartementet, maskinelt foreslått; Helse- og omsorgsdepartementet, manuelt foreslått) og én
 * motsatt vei (Sosialdepartementet etterfølger Sosial- og helsedepartementet), som IKKE er en etterfølger for Sosialdepartementet. Målt
 * 2026-12-03 med `GET /api/strukturkanter?virksomhetId=…&kategori=R`. En godkjent kant er tatt med selv om bestillingen bare nevnte
 * forslag: uten den ville en registrert etterfølger blitt vist som «ikke registrert».
 */
export type Etterfolgervisning =
  | { art: 'erstattet'; erstattetAvId: string }
  | { art: 'kanter'; godkjente: Etterfolgeraktor[]; forslag: (Etterfolgeraktor & { status: string })[] }
  | { art: 'ikke_registrert' };

/** Det minste av `StrukturkantDto` som trengs. */
export interface Etterfolgerkant {
  typekode: string;
  status: string;
  entitetsstatus?: string | null;
  fra: { type: string; id: string; navn: string };
  til: { type: string; id: string; navn: string } | null;
}

const FORSLAG_STATUSER = new Set(['maskinelt_foreslatt', 'manuelt_foreslatt', 'faglig_vurdert']);

export function etterfolgerVisning(aktorId: string, erstattetAvId: string | null | undefined, kanter: Etterfolgerkant[]): Etterfolgervisning {
  if (erstattetAvId) return { art: 'erstattet', erstattetAvId };
  const relevante = kanter.filter((k) => k.typekode === 'etterfolger' && k.til?.id === aktorId && k.fra.type === 'virksomhet'
    && k.fra.id !== aktorId && k.entitetsstatus !== 'foreldet');
  const sett = new Set<string>();
  const godkjente: Etterfolgeraktor[] = [];
  for (const k of relevante) {
    if (k.status !== 'godkjent' || sett.has(k.fra.id)) continue;
    sett.add(k.fra.id);
    godkjente.push({ id: k.fra.id, navn: k.fra.navn });
  }
  const forslag: (Etterfolgeraktor & { status: string })[] = [];
  for (const k of relevante) {
    if (!FORSLAG_STATUSER.has(k.status) || sett.has(k.fra.id)) continue;
    sett.add(k.fra.id);
    forslag.push({ id: k.fra.id, navn: k.fra.navn, status: k.status });
  }
  if (godkjente.length === 0 && forslag.length === 0) return { art: 'ikke_registrert' };
  const etterNavn = (a: Etterfolgeraktor, b: Etterfolgeraktor) => a.navn.localeCompare(b.navn, 'nb');
  return { art: 'kanter', godkjente: godkjente.sort(etterNavn), forslag: forslag.sort(etterNavn) };
}

/** Lenken til forslagskøen filtrert på etterfølgere (docs/09 §59, `filtrerForslag` i `strukturkant/forslagsko.ts`). */
export const ETTERFOLGERFORSLAG_LENKE = '/ki-oppdagelse?type=etterfolger';

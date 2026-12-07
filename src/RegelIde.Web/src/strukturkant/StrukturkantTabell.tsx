import { useEffect, useState, type ReactNode } from 'react';
import { Link as RouterLink } from 'react-router';
import { Card, Link, Paragraph, Spinner, Table, Tag } from '@digdir/designsystemet-react';
import { api } from '../api/client';
import { rettskildeLenkeForId } from '../api/eidLenker';
import type { Kompetansefamilie, LeddMerkeDto, RettskildeNodeDto, StrukturkantDto, Strukturkantkategori, StrukturnodeDto } from '../api/types';
import { paragrafEtikett } from '../rettskilde/paragrafEtikett';
import { Metatekst } from '../entitet/Metatekst';
import { KILDETYPE_VISNING } from './KildeUtenforKorpus';
import { DelegeringTag, GodkjenningTag, KunnskapsstatusTag } from './Utsagnsstatus';
import { LeddMerkeTag } from '../spor/SporVisning';

/**
 * [Ny, issue #311 «Strukturmodell 6», 2026-10-07] ÉN delt visning av strukturkanter (docs/33 §4.3) — brukt av
 * `VirksomhetDetalj`, `GruppeMedlemmer` (BegrepDetalj) og `RettskildeDetalj`. Før #311 hadde hver av de tre
 * kanttypene sin egen tabell på hver side; nå er det samme felt på alle kategorier (hjemmel ELLER kilde
 * utenfor korpus, avgrensning, polaritet, gyldighet, status), og de skal leses likt overalt.
 *
 * <h3>Fargerollene (docs/09 §15, oppdatert i samme runde)</h3>
 * <ul>
 *   <li>Kategorien er en KLASSIFISERING, ikke en status — `neutral`, aldri statusfarger.</li>
 *   <li>Negativ polaritet er `warning`: «kan IKKE instruere» skal ikke kunne leses som at relasjonen gjelder.</li>
 *   <li>Et forslag (`maskinelt_foreslatt`, før #367 `foreslatt_av_ai`) er `info` med oppdagelseskilden i teksten — det er en
 *       ubekreftet påstand, og skal ikke se ut som en godkjent.</li>
 *   <li>[Ny, issue #367] Kunnskapsstatus og godkjenning er EGNE merker (`Utsagnsstatus.tsx`, docs/09 §35).</li>
 *   <li>«Ingen hjemmel» er `warning` pluss kilden (docs/09 §18) — et forhold bekreftet mot et org-kart
 *       skal ikke kunne forveksles med et som står i en bestemmelse.</li>
 * </ul>
 */
export const STRUKTURKANT_KATEGORI_VISNING: Record<Strukturkantkategori, { tekst: string; forklaring: string }> = {
  // [ENDRET, #330] «underlagt» var en av de gamle kodene — nå administrativt underordnet.
  // [ENDRET, issue #341] R er struktur UTEN myndighet; myndigheten er K med motpart (Johanns beslutning P1).
  R: { tekst: 'Relasjon', forklaring: 'Aktør → aktør, struktur uten myndighet (eies av, ledes av, sekretariat for, etterfølger, har delegert til …).' },
  // [ENDRET, issue #418] Også en klasse, lest distributivt: hvert medlem har kompetansen.
  K: { tekst: 'Kompetanse', forklaring: 'Aktør, rolle eller klasse har kompetanse, eventuelt overfor en motpart (klage, instruksjon, tilsyn, normgivning, vedtak …). En klasse leses distributivt: hvert medlem har kompetansen.' },
  // [Ny, issue #353] Plikt overfor motpart — modaliteten («skal»/«kan»/«bør») står i utsagnsteksten, ingen egen tag (docs/09 §34).
  P: { tekst: 'Plikt', forklaring: 'Aktør (også en ordning), rolle eller klasse har en plikt, eventuelt overfor en motpart (samarbeid, avtale, betaling, bistand, informasjon, konsultasjon).' },
  // [Ny, issue #368] Oppgave/funksjon — en oppgave gir aldri kompetanse eller plikt overfor noen i seg selv (docs/09 §37).
  F: { tekst: 'Oppgave', forklaring: 'Aktør, rolle eller klasse har en oppgave eller funksjon (forvaltning, samordning, sørge for, oversikt, bistand, sekretariat, rådgivning, veiledning, kontroll). Gir ikke myndighet eller plikt overfor noen i seg selv.' },
  M: { tekst: 'Medlemskap', forklaring: 'Aktør/klasse/område → klasse eller område. Det som gjelder klassen, gjelder medlemmet.' },
  O: { tekst: 'Områdesammensetning', forklaring: 'Område → område (består av).' },
  A: { tekst: 'Ansvarsområde', forklaring: 'Aktør → område (ansvarsområde, jurisdiksjon, sete).' },
  G: { tekst: 'Organtilhørighet', forklaring: 'Organ/enhet/rolle → rettssubjekt (organ for, del av).' },
  // [ENDRET, issue #418] Også en klasse som innehaver (rollen «lokal barnehagemyndighet» som klassen kommune har).
  I: { tekst: 'Rolleinnehav', forklaring: 'Aktør eller klasse → rolle (innehar). Arves ikke; en klasse som innehaver leses likevel distributivt: hvert medlem har rollen.' },
  T: { tekst: 'Klassenivå', forklaring: 'Klasse → rolle/organtype: hvert medlem av klassen skal ha …' },
};

/**
 * [Ny, issue #341, Johanns hierarkibeslutning 2026-10-08] Kompetansefamiliene i fast rekkefølge, med visningsnavn. En
 * familie er en klassifisering (`neutral`, docs/09 §31), ikke en status. «Beslutning» står over alle familiene og har ingen.
 */
export const FAMILIE_VISNING: Record<Kompetansefamilie, string> = {
  struktur: 'Struktur',
  oppnevning: 'Oppnevning', // [ENDRET, issue #352] het «Personell»
  styring: 'Styring',
  normgivning: 'Normgivning',
  kontroll: 'Kontroll',
  klage_overproving: 'Klage og overprøving',
  vedtak: 'Vedtak',
  sanksjon: 'Sanksjon',
};
export const FAMILIE_REKKEFOLGE = Object.keys(FAMILIE_VISNING) as Kompetansefamilie[];

export function StrukturkantKategoriTag({ kategori }: { kategori: Strukturkantkategori }) {
  const v = STRUKTURKANT_KATEGORI_VISNING[kategori];
  return <Tag data-size="sm" data-color="neutral" title={v?.forklaring}>{v?.tekst ?? kategori}</Tag>;
}

/** Lenken til en node: virksomhetssiden eller begrepssiden. */
export function nodeHref(node: StrukturnodeDto): string {
  return node.type === 'virksomhet' ? `/virksomheter/${node.id}` : `/begreper/${node.id}`;
}

/**
 * Visningsteksten med nodenavnene lenket der de ALT står (erstatter `RelasjonstekstMedLenke` — [FJERNET, #311] — og av samme grunn, docs/09
 * §18: malen inneholder navnet, så en påhengt lenke ga dobbelt navn). Hvert navn lenkes én gang, fra venstre;
 * finnes et navn ikke i teksten (en mal uten {0}), legges en egen lenke til etter — aldri en rad uten vei videre.
 */
export function KanttekstMedLenker({ tekst, noder }: { tekst: string; noder: StrukturnodeDto[] }) {
  const deler: ReactNode[] = [];
  const mangler: StrukturnodeDto[] = [];
  let rest = tekst;
  let nokkel = 0;
  for (const node of noder) {
    const i = rest.indexOf(node.navn);
    if (i < 0) { mangler.push(node); continue; }
    deler.push(rest.slice(0, i));
    deler.push(
      <Link asChild key={`l${nokkel++}`}>
        <RouterLink to={nodeHref(node)}>{node.navn}</RouterLink>
      </Link>,
    );
    rest = rest.slice(i + node.navn.length);
  }
  deler.push(rest);
  return (
    <>
      {deler}
      {mangler.map((node) => (
        <span key={node.id}>
          {' '}(<Link asChild><RouterLink to={nodeHref(node)}>{node.navn}</RouterLink></Link>)
        </span>
      ))}
    </>
  );
}

export interface StrukturkantTabellProps {
  /** `null` = laster (Spinner, docs/09 §15). */
  kanter: StrukturkantDto[] | null;
  tomTekst: string;
  /** Vis kategori-tag i hver rad — når tabellen blander kategorier. */
  visKategori?: boolean;
  /** Vis hjemmelens rettskildenavn — utelates på rettskildens egen side (docs/09 §18). */
  visHjemmelKilde?: boolean;
  /** Ekstra kolonne med handlinger per rad (godkjenn/avvis/slett). */
  handlinger?: (kant: StrukturkantDto) => ReactNode;
  /** [Ny, issue #341] Vis kompetansefamilien som tag — når tabellen blander familier. */
  visFamilie?: boolean;
  /** [Ny, issue #390 AK 3] Erstatter utsagnsteksten i første kolonne (merkene står som før). Brukes når overskriften over tabellen
   * alt sier hva relasjonen er («Ligger i fylke»), og raden bare trenger den andre noden. */
  utsagn?: (kant: StrukturkantDto) => ReactNode;
  /** [Ny, issue #390 AK 3] Overskriften på første kolonne (standard «Utsagn»). */
  utsagnOverskrift?: string;
  /** [Ny, KI-sporet PR 2, docs/09 §62] Merkene per kant fra kjeden: erstatter godkjenningsmerket med status, regel og målt presisjon. */
  merker?: Record<string, LeddMerkeDto>;
}

/**
 * Tabellen. Kolonner: utsagnet (med lenker og tagger), avgrensningen (paragrafspenn + tekst + egen gyldighet)
 * og hjemmelen/kilden. `Card` ALLTID rendret med tom-tilstand inni (docs/09 §14/§28).
 */
export function StrukturkantTabell({ kanter, tomTekst, visKategori = false, visHjemmelKilde = true, handlinger, visFamilie = false, utsagn,
  utsagnOverskrift = 'Utsagn', merker }: StrukturkantTabellProps) {
  // Nodene per rettskilde, for «§ 36 sjette ledd» i stedet for rå eId (docs/09 §18) — lazy, samme mønster
  // som VirksomhetDetalj hadde for tildelingene.
  const [noder, setNoder] = useState<Map<string, RettskildeNodeDto[]>>(new Map());
  useEffect(() => {
    const ider = new Set((kanter ?? []).map((k) => k.hjemmelRettskildeId).filter((x): x is string => !!x));
    for (const id of ider) {
      if (noder.has(id)) continue;
      api.hentNoder(id)
        .then((n) => setNoder((forrige) => new Map(forrige).set(id, n)))
        .catch(() => { /* ingen gjettet etikett — rå eId vises */ });
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [kanter]);

  function paragraf(rettskildeId: string | null, eid: string): string {
    const etikett = rettskildeId ? paragrafEtikett(noder.get(rettskildeId), eid) : undefined;
    if (etikett) return etikett.tekst;
    return eid.split('/nor/').pop() ?? eid;
  }

  return (
    <Card style={{ padding: kanter && kanter.length > 0 ? 0 : '1rem', overflow: 'hidden', marginBottom: '0.75rem' }}>
      {!kanter && <Spinner aria-label="Laster …" data-size="sm" />}
      {kanter && kanter.length === 0 && <Paragraph style={{ margin: 0 }}>{tomTekst}</Paragraph>}
      {kanter && kanter.length > 0 && (
        <Table data-density="compact">
          <Table.Head>
            <Table.Row>
              <Table.HeaderCell>{utsagnOverskrift}</Table.HeaderCell>
              <Table.HeaderCell>Avgrensning</Table.HeaderCell>
              <Table.HeaderCell>Hjemmel / kilde</Table.HeaderCell>
              {handlinger && <Table.HeaderCell>Handlinger</Table.HeaderCell>}
            </Table.Row>
          </Table.Head>
          <Table.Body>
            {kanter.map((k) => {
              // Motparten er den ANDRE noden sett fra listens node; uten node (per hjemmel) lenkes begge.
              // [ENDRET, issue #341] Selvregulering (til = fra): ingen lenke til noden selv.
              const lenkenoder = k.retning === 'fra' ? (k.til && k.til.id !== k.fra.id ? [k.til] : [])
                : k.retning === 'til' ? [k.fra]
                : [k.fra, ...(k.til ? [k.til] : [])];
              return (
                <Table.Row key={k.id}>
                  <Table.Cell>
                    <span style={{ display: 'inline-flex', gap: '0.4rem', alignItems: 'center', flexWrap: 'wrap' }}>
                      {visKategori && <StrukturkantKategoriTag kategori={k.kategori} />}
                      <span>{utsagn ? utsagn(k) : <KanttekstMedLenker tekst={k.visningstekst} noder={lenkenoder} />}</span>
                      {/* [Ny, issue #397, Johann 2026-10-24 på #134] Omfanget av en etterfølger: antall lovdeler som gikk over. Ikke hoved/del. */}
                      {k.omfang != null && (
                        <Tag data-size="sm" data-color="neutral" title="Antall lovdeler som gikk over i vedtaket, talt fra premissene (forvaltningskantene).">
                          Omfang: {k.omfang} {k.omfang === 1 ? 'lovdel' : 'lovdeler'}
                        </Tag>
                      )}
                      {k.polaritet === 'negativ' && (
                        <Tag data-size="sm" data-color="warning" title="Teksten sier at dette IKKE gjelder.">Negativ</Tag>
                      )}
                      {/* [Ny, issue #341] Kompetansens egenskaper — klassifiseringer (`neutral`), ikke statuser (docs/09 §31).
                        * Normform, undertype (#352) og motpart står alt i utsagnsteksten. NULL vises ikke: «ikke angitt» er ikke en påstand. */}
                      {/* [ENDRET, issue #367 / #335] Tekstfunn og slutning ser aldri like ut. */}
                      {k.kategori === 'K' && <DelegeringTag adgang={k.delegeringsadgang} slutning={k.delegeringSlutning} />}
                      {k.kategori === 'K' && k.grunnlag && (
                        <Tag data-size="sm" data-color="neutral" title="Kompetansens grunnlag (issue #341).">
                          {k.grunnlag === 'privatrettslig' ? 'Privatrettslig (eierskap)' : 'Offentligrettslig'}
                        </Tag>
                      )}
                      {visFamilie && k.kategori === 'K' && k.familie && (
                        <Tag data-size="sm" data-color="neutral" title="Kompetansefamilie (issue #341).">{FAMILIE_VISNING[k.familie]}</Tag>
                      )}
                      {/* [Ny, issue #367] Kunnskapsstatus (metoden) og godkjenning (hvem) — to egne merker. */}
                      <KunnskapsstatusTag status={k.kunnskapsstatus} premisser={k.premissIder} />
                      {merker?.[k.id]
                        ? <LeddMerkeTag merke={merker[k.id]} />
                        : <GodkjenningTag status={k.status} oppdagelsesKilde={k.oppdagelsesKilde} />}
                      {k.hjemmelEndretTidspunkt && (
                        <Tag data-size="sm" data-color="warning"
                          title={`Hjemmelens tekst er endret i en ny versjon (${k.hjemmelEndretTidspunkt.slice(0, 10)}). Ingenting annet er endret.`}>
                          Hjemmel endret – vurder på nytt
                        </Tag>
                      )}
                    </span>
                  </Table.Cell>
                  <Metatekst as={Table.Cell}>
                    {k.paragrafspenn.length > 0 && (
                      <span style={{ display: 'block' }}>
                        {k.paragrafspenn
                          .map((p) => (p.tilEid
                            ? `${paragraf(k.hjemmelRettskildeId, p.fraEid)} – ${paragraf(k.hjemmelRettskildeId, p.tilEid)}`
                            : paragraf(k.hjemmelRettskildeId, p.fraEid)))
                          .join(', ')}
                      </span>
                    )}
                    {k.avgrensningTekst && <span style={{ display: 'block' }}>{k.avgrensningTekst}</span>}
                    {(k.gyldigFra || k.gyldigTil) && (
                      <span style={{ display: 'block' }}>Gyldig {k.gyldigFra ?? '…'}–{k.gyldigTil ?? '…'}</span>
                    )}
                    {k.paragrafspenn.length === 0 && !k.avgrensningTekst && !k.gyldigFra && !k.gyldigTil && '—'}
                  </Metatekst>
                  <Metatekst as={Table.Cell}>
                    {k.hjemmelRettskildeId ? (
                      <Link asChild>
                        <RouterLink
                          to={(k.hjemmelEid ?? k.paragrafspenn[0]?.fraEid)
                            ? rettskildeLenkeForId(k.hjemmelRettskildeId, (k.hjemmelEid ?? k.paragrafspenn[0]?.fraEid)!)
                            : `/rettskilder/${k.hjemmelRettskildeId}`}
                        >
                          {[visHjemmelKilde ? (k.hjemmelRettskildeTittel ?? 'Rettskilde') : null,
                            k.hjemmelEid ? paragraf(k.hjemmelRettskildeId, k.hjemmelEid) : null]
                            .filter(Boolean).join(' ') || 'Se hjemmelen'}
                        </RouterLink>
                      </Link>
                    ) : (
                      <>
                        {/* [ENDRET, issue #312, Johanns beslutning 2026-10-08] «Ingen hjemmel» bare når kanten heller ikke
                          * har en kildetype. Med kildetype vises TYPEN i stedet (`warning` som før, docs/09 §31): en kant
                          * fra Kartverket eller fra vedtektene er ikke uten kilde, den har en kilde utenfor korpus. */}
                        {k.kildeUtenforKorpusType ? (
                          <Tag data-size="sm" data-color="warning" title="Kilde utenfor korpus — ikke en hjemmel i lovteksten.">
                            {KILDETYPE_VISNING[k.kildeUtenforKorpusType] ?? k.kildeUtenforKorpusType}
                            {k.kildeUtenforKorpusDokumentasjon === 'sekundaer' ? ' (sekundær)' : ''}
                          </Tag>
                        ) : (
                          <Tag data-size="sm" data-color="warning">Ingen hjemmel</Tag>
                        )}{' '}
                        {k.kildeUtenforKorpusLenke ? (
                          <Link href={k.kildeUtenforKorpusLenke} target="_blank" rel="noopener noreferrer">
                            {k.kildeUtenforKorpusTekst}
                          </Link>
                        ) : k.kildeUtenforKorpusTekst}
                      </>
                    )}
                    {k.kommentar && <span style={{ display: 'block' }}>{k.kommentar}</span>}
                  </Metatekst>
                  {handlinger && <Table.Cell>{handlinger(k)}</Table.Cell>}
                </Table.Row>
              );
            })}
          </Table.Body>
        </Table>
      )}
    </Card>
  );
}

import { useEffect, useState } from 'react';
import { NavLink } from 'react-router';
import { Badge, Dropdown, Label } from '@digdir/designsystemet-react';
import { api } from '../api/client';
import { useBruker } from '../bruker/BrukerContext';
import { GlobaltSok } from '../sok/GlobaltSok';
import { byggTilVurdering } from '../tilvurdering/tilVurdering';

/**
 * Gruppert sidemeny (2026-08-20, "Startside Alternativ 1c"; regruppert til seks seksjoner
 * 2026-08-30 — menyen vokste til 17 lenker under de opprinnelige tre gruppene, som ikke lenger
 * ga et tydelig nok informasjonsarkitektur-hierarki). De seks gruppene (Kilder / Registre /
 * Tjenestemodellering / Forslag og kandidater / Virksomhetskatalog / Administrasjon) speiler den
 * faktiske hierarkiske strukturen i domenet, i stedet for en alfabetisk/kronologisk flat liste.
 *
 * "Kommende" rader (i dag: kun Importer katalog) har ingen side bygget ennå — vist som en
 * ikke-klikkbar rad med et "Kommer"-merke, samme "ingen gjettet fallback"-holdning som resten av
 * appen: vi later ikke som funksjonaliteten finnes før den faktisk gjør det. Handlinger fikk sin
 * egen toppnivå-side 2026-08-22 (HandlingerListe.tsx) og er derfor en ekte lenke igjen.
 */
interface NavRad {
  kind: 'lenke';
  to: string;
  label: string;
  /** [Ny, issue #440] Et tall ved lenken: antall navn i aktørkøen. */
  teller?: 'aktorko';
}
interface KommendeRad {
  kind: 'kommende';
  label: string;
}
type GruppeRad = NavRad | KommendeRad;

interface Gruppe {
  heading: string;
  rader: GruppeRad[];
}

const GRUPPER: Gruppe[] = [
  {
    heading: 'Kilder',
    rader: [
      { kind: 'lenke', to: '/rettskilder', label: 'Rettskilder' },
      { kind: 'lenke', to: '/importer', label: 'Importer rettskilder' },
      { kind: 'kommende', label: 'Importer katalog' },
    ],
  },
  {
    heading: 'Registre',
    rader: [
      { kind: 'lenke', to: '/begreper', label: 'Begreper' },
      { kind: 'lenke', to: '/kodelister', label: 'Kodelister' },
      { kind: 'lenke', to: '/datasett', label: 'Datasett' },
    ],
  },
  {
    heading: 'Tjenestemodellering',
    rader: [
      // [Ny, barnehagedemoen PR 4] Kjeden rettskilde → virksomhet → tjeneste (docs/09 §60).
      { kind: 'lenke', to: '/kjeden', label: 'Kjeden' },
      { kind: 'lenke', to: '/tjenester', label: 'Tjenester' },
      { kind: 'lenke', to: '/handlinger', label: 'Handlinger' },
      { kind: 'lenke', to: '/vilkarstre', label: 'Vilkårstre' },
      { kind: 'lenke', to: '/tjenestereise', label: 'Tjenestereise (graf)' },
      { kind: 'lenke', to: '/handboker/ny', label: 'Håndbøker' },
      { kind: 'lenke', to: '/importer/rettighetsmodell', label: 'Importer rettighetsmodell' },
    ],
  },
  {
    heading: 'Forslag og kandidater',
    rader: [
      { kind: 'lenke', to: '/tjenester/forslag', label: 'KI-forslag tjenester' },
      { kind: 'lenke', to: '/tjenester/regelverksreferanse-forslag', label: 'Regelverksreferanseforslag' },
      { kind: 'lenke', to: '/tjenester/handlinger/regelverksreferanse-forslag', label: 'Handling-regelverksreferanseforslag' },
      { kind: 'lenke', to: '/begreper/forslag', label: 'KI-forslag begrep' },
      // [FJERNET, issue #440] «Virksomhetskandidater» og «Navnekandidater»: aktørkøen under «Aktører» er godkjenningsstedet.
      // /virksomhet-kandidater står som rute; /navnekandidater omdirigeres til køen, og den flate lista står som historikk.
      { kind: 'lenke', to: '/ki-oppdagelse', label: 'Forslagskø: struktur og KI-oppdagelse' },
      { kind: 'lenke', to: '/begrepskandidater', label: 'Begrepskandidater' },
      { kind: 'lenke', to: '/begrep-definisjon-relasjoner', label: 'Relaterte definisjoner' },
    ],
  },
  {
    // [ENDRET, issue #440] «Virksomhetskatalog» heter «Aktører», slik veiviseren alt sier (docs/09 §40). Aktørkøen har telleren.
    heading: 'Aktører',
    rader: [
      { kind: 'lenke', to: '/virksomheter', label: 'Aktører' },
      { kind: 'lenke', to: '/aktorko', label: 'Aktørkø', teller: 'aktorko' },
    ],
  },
  {
    heading: 'Administrasjon',
    rader: [
      { kind: 'lenke', to: '/brukere', label: 'Brukere' },
      { kind: 'lenke', to: '/administrasjon/lovdata-resynk', label: 'Lovdata full-resynk' },
      { kind: 'lenke', to: '/kildefeil', label: 'Kildefeil' },
      // [Ny, issue #429] Ved Kildefeil: begge er registre over det kildene sier feil eller uklart, men funn er observasjoner om
      // innholdet (motstrid, hull, utgåtte aktører), kildefeil er tekniske feil i Lovdata-kopien.
      { kind: 'lenke', to: '/funn', label: 'Funn til vurdering' },
    ],
  },
];

/** Forbokstav fra første og siste ord — «Tone Karlsen» → «TK». Ingen fallback-gjetting: ett ord gir kun én bokstav. */
function initialer(navn: string): string {
  const deler = navn.trim().split(/\s+/).filter(Boolean);
  if (deler.length === 0) return '';
  const forste = deler[0][0];
  const siste = deler.length > 1 ? deler[deler.length - 1][0] : '';
  return (forste + siste).toUpperCase();
}

function BrukerChip({ navn, meta }: { navn: string; meta: string }) {
  return (
    <span className="sidebar__bruker-chip">
      <span className="sidebar__bruker-avatar" aria-hidden="true">
        {initialer(navn)}
      </span>
      <span className="identitet-brikke__tekst">
        <span className="identitet-brikke__navn">{navn}</span>
        <span className="identitet-brikke__meta">{meta}</span>
      </span>
    </span>
  );
}

/** [Ny, issue #440] Antall navn i aktørkøen, hentet én gang når menyen lastes. Null mens det lastes eller når kallet feiler: da vises
 * ingen teller (ikke en gjettet 0). */
function useAktorkoTeller(): number | null {
  const [antall, setAntall] = useState<number | null>(null);
  useEffect(() => {
    api.hentAktorkoFordeling().then((f) => setAntall(f.antallNavn)).catch(() => setAntall(null));
  }, []);
  return antall;
}

/** [Ny, issue #517, Johanns avgjørelse 2026-11-27] Elementene i de klare køene på «Til vurdering». Null mens det lastes eller når kallet
 * feiler: da vises ingen teller (ikke en gjettet 0), som telleren for aktørkøen. */
function useTilVurderingTeller(): number | null {
  const [antall, setAntall] = useState<number | null>(null);
  useEffect(() => {
    api.hentTilVurdering().then((t) => setAntall(byggTilVurdering(t).klarTeller)).catch(() => setAntall(null));
  }, []);
  return antall;
}

export function Sidebar() {
  const { brukere, gjeldendeBruker, velgBruker, laster, ekteInnlogging, innloggingsfeil } = useBruker();
  const aktorkoTeller = useAktorkoTeller();
  const tilVurderingTeller = useTilVurderingTeller();

  return (
    <aside className="sidebar">
      <div className="sidebar__brand">
        <span className="sidebar__brand-merke" aria-hidden="true">R</span>
        <span className="sidebar__brand-tekst">
          <span className="sidebar__brand-navn">Forvaltningsverktøy</span>
          <span className="sidebar__brand-undertekst">for digitale tjenester</span>
        </span>
      </div>

      <div style={{ padding: '0 var(--ds-size-4) var(--ds-size-2)' }}>
        <GlobaltSok />
      </div>

      <nav className="sidebar__nav">
        {/* [Ny, issue #517] Startsiden står først, over gruppene: den er ingen del av domenet, men stedet å begynne. `end`, så den bare er
            aktiv på «/». */}
        <NavLink to="/" end className={({ isActive }) => `sidebar__item${isActive ? ' aktiv' : ''}`}>
          Til vurdering
          {tilVurderingTeller !== null && (
            <Badge count={tilVurderingTeller} maxCount={9999} variant="tinted" data-color="neutral" data-size="sm"
              aria-label={`${tilVurderingTeller} elementer klare til vurdering`} style={{ marginLeft: 'auto' }} />
          )}
        </NavLink>
        {GRUPPER.map((gruppe) => (
          <div key={gruppe.heading}>
            <div className="sidebar__gruppe-heading">{gruppe.heading}</div>
            {gruppe.rader.map((rad) =>
              rad.kind === 'kommende' ? (
                <span key={rad.label} className="sidebar__item sidebar__item--kommende">
                  {rad.label}
                  <span className="sidebar__badge sidebar__badge--kommer">Kommer</span>
                </span>
              ) : (
                <NavLink key={rad.to} to={rad.to} className={({ isActive }) => `sidebar__item${isActive ? ' aktiv' : ''}`}>
                  {rad.label}
                  {rad.teller === 'aktorko' && aktorkoTeller !== null && (
                    <Badge count={aktorkoTeller} maxCount={999} variant="tinted" data-color="neutral" data-size="sm"
                      aria-label={`${aktorkoTeller} navn i aktørkøen`} style={{ marginLeft: 'auto' }} />
                  )}
                </NavLink>
              ),
            )}
          </div>
        ))}
      </nav>

      <div className="sidebar__bruker">
        {laster ? null : innloggingsfeil ? (
          <div className="identitet-brikke identitet-brikke--feil" role="status">
            <Label data-size="sm">{innloggingsfeil}</Label>
          </div>
        ) : gjeldendeBruker ? (
          ekteInnlogging ? (
            <BrukerChip navn={gjeldendeBruker.navn} meta={`${gjeldendeBruker.virksomhetNavn} · ${gjeldendeBruker.rolle}`} />
          ) : (
            <Dropdown.TriggerContext>
              <Dropdown.Trigger variant="tertiary" className="sidebar__bruker-knapp">
                <BrukerChip navn={gjeldendeBruker.navn} meta={`${gjeldendeBruker.virksomhetNavn} · ${gjeldendeBruker.rolle}`} />
              </Dropdown.Trigger>
              <Dropdown placement="top-start">
                <Dropdown.Heading>Bytt testbruker</Dropdown.Heading>
                <Dropdown.List>
                  {brukere.map((b) => (
                    <Dropdown.Item key={b.id}>
                      <Dropdown.Button
                        aria-current={b.id === gjeldendeBruker.id}
                        data-valgt={b.id === gjeldendeBruker.id || undefined}
                        onClick={() => velgBruker(b.id)}
                      >
                        {b.navn} ({b.rolle}) — {b.virksomhetNavn}
                      </Dropdown.Button>
                    </Dropdown.Item>
                  ))}
                </Dropdown.List>
              </Dropdown>
            </Dropdown.TriggerContext>
          )
        ) : null}
      </div>
    </aside>
  );
}

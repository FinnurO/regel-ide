import { useEffect, useState } from 'react';
import { Link as RouterLink } from 'react-router';
import { Button, Card, Heading, Link, Tag } from '@digdir/designsystemet-react';
import type { TjenesteUriDto, TjenesteUriSvarDto } from '../api/types';
import { Metatekst } from '../entitet/Metatekst';
import { uriEtikett, uriNokkel, uriStatuslinje, uriStatusTekst } from './tjenesteUri';

/**
 * [Ny, URI-en i appen 2027-01-02, docs/43 §7, docs/09 §72] Den stabile URI-en til en mastertjeneste: som kort på tjenestesiden og som
 * metatekst i listene. URI-en er en ekstern lenke (GitHub Pages, `id/tjeneste/<nøkkel>`) og har en kopier-knapp. En instans viser masterens
 * URI som «Felles tjeneste». Status står som `neutral`-merke bare når den ikke er «Gjeldende» (docs/09 §71); teksten skiller dem.
 */

function kopierMedTekstfelt(tekst: string): boolean {
  const felt = document.createElement('textarea');
  felt.value = tekst;
  felt.setAttribute('readonly', '');
  felt.style.position = 'fixed';
  felt.style.top = '-1000px';
  document.body.appendChild(felt);
  felt.select();
  try {
    return document.execCommand('copy');
  } catch {
    return false;
  } finally {
    document.body.removeChild(felt);
  }
}

/** Kopierer teksten til utklippstavlen. Sier «Kopiert» i to sekunder, eller «Kunne ikke kopiere» når nettleseren nekter. */
export function KopierKnapp({ tekst, hva }: { tekst: string; hva: string }) {
  const [tilstand, setTilstand] = useState<'klar' | 'kopiert' | 'feil'>('klar');
  useEffect(() => {
    if (tilstand === 'klar') return undefined;
    const t = setTimeout(() => setTilstand('klar'), 2000);
    return () => clearTimeout(t);
  }, [tilstand]);
  async function kopier() {
    try {
      await navigator.clipboard.writeText(tekst);
      setTilstand('kopiert');
    } catch {
      // Clipboard-API-et kan være sperret (manglende tillatelse i en innebygd nettleser, eller ikke sikker kontekst). Da prøves den eldre
      // veien med et skjult tekstfelt; sier den også nei, står «Kunne ikke kopiere», aldri «Kopiert».
      setTilstand(kopierMedTekstfelt(tekst) ? 'kopiert' : 'feil');
    }
  }
  return (
    <Button type="button" variant="tertiary" data-size="sm" onClick={kopier} title={`Kopier ${tekst}`}
      aria-label={tilstand === 'klar' ? `Kopier ${hva}` : undefined} aria-live="polite">
      {tilstand === 'kopiert' ? 'Kopiert' : tilstand === 'feil' ? 'Kunne ikke kopiere' : 'Kopier'}
    </Button>
  );
}

function StatusMerke({ uri }: { uri: TjenesteUriDto }) {
  if (uri.status === 'gjeldende') return null;
  return <Tag data-color="neutral" data-size="sm" title={uriStatuslinje(uri) ?? undefined}>{uriStatusTekst(uri.status)}</Tag>;
}

/**
 * Metatekst i en listerad: «URI: <nøkkel>» for en master, «Felles tjeneste: <nøkkel>» for en instans. Lenketeksten er nøkkelen, hele URI-en
 * står i `title` og kopieres. Samme form som radene på nettsiden (docs/09 §71).
 */
export function TjenesteUriMeta({ uri, felles = false }: { uri: TjenesteUriDto; felles?: boolean }) {
  return (
    <Metatekst as="div" style={{ display: 'flex', alignItems: 'center', gap: '0.35rem', flexWrap: 'wrap', marginTop: '0.15rem' }}>
      <span>{felles ? 'Felles tjeneste' : 'URI'}:</span>
      <Link href={uri.uri} target="_blank" rel="noopener noreferrer" title={uri.uri}>{uri.nokkel}</Link>
      <KopierKnapp tekst={uri.uri} hva={`URI-en ${uri.uri}`} />
      <StatusMerke uri={uri} />
    </Metatekst>
  );
}

/** Lenken, kopier-knappen og status på én linje, og grunnen, mottakeren og JSON-LD under. */
function UriDetalj({ uri }: { uri: TjenesteUriDto }) {
  const linje = uriStatuslinje(uri);
  return (
    <>
      <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
        <Link href={uri.uri} target="_blank" rel="noopener noreferrer"><code>{uri.uri}</code></Link>
        <KopierKnapp tekst={uri.uri} hva="URI-en" />
        <StatusMerke uri={uri} />
      </div>
      {linje && <Metatekst style={{ margin: '0.35rem 0 0' }}>{linje}.</Metatekst>}
      {uri.merknad && <Metatekst style={{ margin: '0.25rem 0 0' }}>Grunn: {uri.merknad}</Metatekst>}
      {uri.flyttetTil?.uri && (
        <Metatekst style={{ margin: '0.25rem 0 0' }}>
          Mottakerens URI: <Link href={uri.flyttetTil.uri} target="_blank" rel="noopener noreferrer">{uriNokkel(uri.flyttetTil.uri)}</Link>
        </Metatekst>
      )}
      {uri.erstattetAv && (
        <Metatekst style={{ margin: '0.25rem 0 0' }}>
          Erstattet av: <Link href={uri.erstattetAv} target="_blank" rel="noopener noreferrer">{uriNokkel(uri.erstattetAv)}</Link>
        </Metatekst>
      )}
      <Metatekst style={{ margin: '0.35rem 0 0' }}>
        Nøkkel <code>{uri.nokkel}</code> (id i fasitfila: <code>{uri.fasitId}</code>).{' '}
        <Link href={uri.jsonld} target="_blank" rel="noopener noreferrer">Som JSON-LD (CPSV-AP-NO)</Link>. URI-en gjenbrukes aldri.
      </Metatekst>
    </>
  );
}

/**
 * Kortet øverst i oversikten på tjenestesiden. `svar` er null mens det lastes (da vises ingenting, ingen påstand før data er der, docs/09
 * §15). En master uten post i registeret sier det; en instans uten master har ikke kortet.
 */
export function TjenesteUriKort({ svar }: { svar: TjenesteUriSvarDto | null }) {
  if (!svar) return null;
  const felles = svar.tjenestenivaa === 'instans';
  if (felles && !svar.felles) return null;
  const uri = felles ? svar.felles!.stabilUri : svar.stabilUri;
  return (
    <Card style={{ padding: '1rem 1.25rem' }}>
      <Heading level={2} data-size="xs" style={{ marginBottom: '0.4rem' }}>{uriEtikett(felles)}</Heading>
      {felles && svar.felles && (
        <Metatekst style={{ margin: '0 0 0.4rem' }}>
          Instansen hører til mastertjenesten{' '}
          {svar.felles.entitetsstatus === 'gjeldende'
            ? <Link asChild><RouterLink to={`/tjenester/${svar.felles.masterId}`}>{svar.felles.tittel}</RouterLink></Link>
            : <>{svar.felles.tittel} (ikke lenger gjeldende i appen)</>}
          .
        </Metatekst>
      )}
      {uri ? <UriDetalj uri={uri} /> : (
        <Metatekst style={{ margin: 0 }}>
          {felles ? 'Masteren har' : 'Tjenesten har'} ingen stabil URI. Bare mastertjenestene for kommunene, fylkeskommunene og statsforvalterne,
          og tilleggstypene deres, har URI (docs/43).
        </Metatekst>
      )}
    </Card>
  );
}

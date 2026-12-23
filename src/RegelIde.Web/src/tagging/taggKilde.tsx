import { Tag } from '@digdir/designsystemet-react';
import type { TaggAnsvarligDto, TaggKilde } from '../api/types';

/**
 * [Ny, oppdraget 2026-12-18 «tagg alt», docs/39 §3] Kilden til en tagg i klartekst. null = taggen ble laget før kilden ble lagret, og kilden er
 * ikke kjent. Den gjettes ikke.
 */
export const TAGGKILDE_TEKST: Record<TaggKilde, string> = {
  manuell: 'Manuell',
  fasit: 'Fasit',
  monster: 'Mønster',
  ki: 'KI',
  forekomst: 'Begrepsforekomst',
};

export function taggKildeTekst(kilde: TaggKilde | null | undefined): string {
  return kilde ? TAGGKILDE_TEKST[kilde] ?? kilde : 'ikke registrert';
}

/** Merket for kilden i taggraden. Maskinelle kilder (mønster, KI, forekomst) er `info`; manuell og fasit er nøytrale; ukjent er stiplet tekst. */
export function TaggKildeTag({ kilde, detalj }: { kilde: TaggKilde | null | undefined; detalj?: string | null }) {
  const farge = kilde === 'monster' || kilde === 'ki' || kilde === 'forekomst' ? 'info' : 'neutral';
  return (
    <Tag data-size="sm" data-color={farge} title={`Kilde til taggen: ${taggKildeTekst(kilde)}${detalj ? ` (${detalj})` : ''}`}
      style={kilde ? undefined : { borderStyle: 'dashed' }}>
      {kilde ? taggKildeTekst(kilde) : 'Kilde ikke registrert'}
    </Tag>
  );
}

/**
 * [Ny, docs/39 §5] Hvordan den ansvarlige aktøren vises når aktøren i teksten er utgått: etiketten (hvem som har ansvaret), merket og forklaringen.
 * `ansvarligId` er null når kjeden deler seg eller etterfølgeren er ukjent — da er det ingen lenke.
 */
export function ansvarligTekst(a: TaggAnsvarligDto): { label: string; merke: string; forklaring: string; ansvarligId: string | null } {
  const vei = a.utgatt.map((l) => l.navn);
  if (a.etterfolgere.length > 1) {
    const navn = a.etterfolgere.map((e) => e.navn).join(', ');
    return {
      label: `delt mellom ${navn}`,
      merke: 'Utgått, delt',
      forklaring: `Utgått: ${[...vei, a.navn].join(' → ')}. Kjeden deler seg på ${a.etterfolgere.length} etterfølgere (${navn}); ingen er valgt.`,
      ansvarligId: null,
    };
  }
  if (a.etterfolgerUkjent) {
    return {
      label: `${a.navn} (etterfølger ukjent)`,
      merke: 'Utgått, etterfølger ukjent',
      forklaring: `Utgått: ${[...vei, a.navn].join(' → ')}. Ingen etterfølger tok over hovedansvaret.`,
      ansvarligId: a.id,
    };
  }
  return {
    label: a.navn,
    merke: `Utgått: ${vei.join(' → ')}`,
    forklaring: `Utgått: ${vei.join(' → ')}. Ansvaret ligger nå hos ${a.navn}.`,
    ansvarligId: a.id,
  };
}

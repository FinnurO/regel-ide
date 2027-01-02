import type { TjenesteUriDto } from '../api/types';

/**
 * [Ny, URI-en i appen 2027-01-02, docs/43 §7, docs/09 §71] Tekstene for den stabile URI-en til en mastertjeneste, felles for tjenestesiden og
 * listene. Samme ord som URI-sidene på nettsiden (`nettside/tools/eksporter-tjeneste-uri.py`): «Gjeldende», «Flyttet», «Avviklet». Status er
 * systemtilstand, ikke en måling, så merket er alltid `neutral` (docs/09 §71); teksten skiller dem.
 */
export const URI_STATUS_TEKST: Record<string, string> = {
  gjeldende: 'Gjeldende',
  flyttet: 'Flyttet',
  avviklet: 'Avviklet',
};

/** Statusordet. En ukjent status vises rå, aldri som «Gjeldende» (ingen gjettet verdi, CLAUDE.md §8). */
export function uriStatusTekst(status: string): string {
  return URI_STATUS_TEKST[status] ?? status;
}

/** ISO-dato (ÅÅÅÅ-MM-DD) som DD.MM.ÅÅÅÅ, som ellers i appen (docs/09 §61). Annet vises uendret. */
export function visDato(iso: string): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso);
  return m ? `${m[3]}.${m[2]}.${m[1]}` : iso;
}

/** Nøkkelen i en URI under `id/tjeneste/` (siste ledd), for en kort lenketekst. */
export function uriNokkel(uri: string): string {
  return uri.slice(uri.lastIndexOf('/') + 1);
}

/**
 * Én linje om statusen for en flyttet eller avviklet tjeneste, eller null for en gjeldende. Grunnen står i `merknad` og vises for seg.
 * - flyttet: «Flyttet til Statens vegvesen (org.nr. 971032081)», med datoen når registeret har den;
 * - avviklet: «Avviklet 02.01.2027, erstattet av bhg-plass», med det som finnes.
 */
export function uriStatuslinje(u: Pick<TjenesteUriDto, 'status' | 'statusEndret' | 'flyttetTil' | 'erstattetAv'>): string | null {
  if (u.status === 'gjeldende') return null;
  const dato = u.statusEndret ? ` ${visDato(u.statusEndret)}` : '';
  if (u.status === 'flyttet') {
    const til = u.flyttetTil;
    if (!til) return `Flyttet${dato}`;
    const org = til.organisasjonsnummer ? ` (org.nr. ${til.organisasjonsnummer})` : '';
    return `Flyttet${dato} til ${til.navn}${org}`;
  }
  if (u.status === 'avviklet') {
    return `Avviklet${dato}${u.erstattetAv ? `, erstattet av ${uriNokkel(u.erstattetAv)}` : ''}`;
  }
  return `${uriStatusTekst(u.status)}${dato}`;
}

/** Etiketten foran URI-en: «Stabil URI» for masteren selv, «Felles tjeneste» for en instans (masterens URI). */
export function uriEtikett(felles: boolean): string {
  return felles ? 'Felles tjeneste' : 'Stabil URI';
}

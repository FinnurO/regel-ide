import { Tag } from '@digdir/designsystemet-react';
import { nedlagtEtikett, nedlagtForklaring, type AktorLivslop } from './nedlagtAktor';

/**
 * [Ny, issue #395, Johanns avgjørelse M5] Merket for en aktør med status `nedlagt` (et nedlagt departement): finnes ikke lenger, er
 * identifisert av vedtakene som opprettet og nedla den, og har ingen registerkobling. `warning`, samme rolle som en utgått navneform
 * (docs/09 §15): den skal aldri kunne leses som en aktør som finnes i dag. Datoen er dagen etter siste gyldighetsdag (nedleggelsen).
 * Vises ikke for andre statuser.
 *
 * [ENDRET, nedlagte aktører, Johanns avgjørelse 2026-12-03] «Nedlagt fra 01.10.2004» (før «Nedlagt (til 2004-09-30)», som viste siste dag og
 * ikke nedleggelsen, i strid med kommentaren over). Bare «Nedlagt» når datoen mangler. Regelen og teksten står i `nedlagtAktor.ts`
 * (`erNedlagt`, `nedlagtEtikett`): også `aktiv = false` MED en siste dag regnes som nedlagt; `aktiv = false` alene er «sovende». Brukt på
 * aktørsiden, i aktørlisten og på startsiden «Til vurdering» (docs/09 §61).
 */
export function NedlagtTag(aktor: AktorLivslop) {
  const etikett = nedlagtEtikett(aktor);
  if (!etikett) return null;
  return (
    <Tag data-size="sm" data-color="warning" title={nedlagtForklaring(aktor)}>
      {etikett}
    </Tag>
  );
}

/**
 * [Ny, Johanns avgjørelse S3 på #397, docs/09 §45] «Hovedetterfølger ukjent» for et nedlagt departement uten en etterfølger som tok over
 * hovedansvaret (bare delvise eller ingen). Et synlig hull, `warning`; ingen etterfølger gjettes. Fylles av en avledet etterfølger, en som
 * overtok alle (de resterende) oppgavene, eller en faglig vurdert/godkjent etterfølger registrert manuelt.
 */
export function HovedetterfolgerUkjentTag({ ukjent }: { ukjent?: boolean | null }) {
  if (!ukjent) return null;
  return (
    <Tag data-size="sm" data-color="warning"
      title="Vedtakene sier ikke hvem som overtok hovedansvaret (bare delvise etterfølgere, eller ingen). Hullet kan fylles med en faglig vurdert etterfølger.">
      Hovedetterfølger ukjent
    </Tag>
  );
}

/** [Ny, issue #397, docs/09 §45] En duplikat som er erstattet av en annen aktør (reversibelt; ingenting er slettet). `neutral`. */
export function ErstattetTag({ erstattetAvId }: { erstattetAvId?: string | null }) {
  if (!erstattetAvId) return null;
  return (
    <Tag data-size="sm" data-color="neutral" title="Duplikat: aktøren er erstattet av en annen. Ingenting er slettet, og det kan angres.">
      Erstattet (duplikat)
    </Tag>
  );
}

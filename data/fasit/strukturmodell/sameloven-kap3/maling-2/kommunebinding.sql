select json_agg(x order by x.gruppe, x.medlem) from (
select tb.term as gruppe, fv.navn as medlem, fv.kommunenummer, fv.organisasjonsnummer, fv.forvaltningsniva, k.status, k.oppdagelses_kilde, k.hjemmel_eid
from strukturkanter k join begreper tb on tb."Id"=k.til_begrep_id join virksomheter fv on fv."Id"=k.fra_virksomhet_id
where k.kategori='M' and k.entitetsstatus='gjeldende' and k.status<>'avvist'
and tb.term in ('språkutviklingskommuner','språkvitaliseringskommuner','språkstimuleringskommuner','forvaltningsområdet for samiske språk',
 'fylkeskommune i forvaltningsområdet for samiske språk','offentlig organ i forvaltningsområdet for samiske språk')) x;

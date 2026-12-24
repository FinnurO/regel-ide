select json_agg(r order by r.kid) from (
select substring(k.oppdagelses_kilde from 'fasit:sameloven-kap3:(.*)$') as kid,
 k."Id" as id, k.kategori, k.typekode, k.status, k.kunnskapsstatus,
 coalesce(fv.navn, fb.term) as fra, case when fv.navn is not null then 'aktør' else 'begrep' end as fra_art,
 coalesce(tv.navn, tb.term) as til, case when tv.navn is not null then 'aktør' when tb.term is not null then 'begrep' end as til_art,
 k.objekt, k.objekt_eli, k.modalitet, k.polaritet, k.avgrensning_tekst, k.normform, k.undertype, k.delegeringsadgang, k.delegering_slutning,
 k.gyldig_fra, k.gyldig_til, rk.tittel as hjemmel_rettskilde, rk.eli as hjemmel_eli, k.hjemmel_eid, rn.tekst as hjemmel_nodetekst,
 k.kommentar, k.begrunnelse, k.tolkningsargumenter
from strukturkanter k
left join virksomheter fv on fv."Id"=k.fra_virksomhet_id
left join begreper fb on fb."Id"=k.fra_begrep_id
left join virksomheter tv on tv."Id"=k.til_virksomhet_id
left join begreper tb on tb."Id"=k.til_begrep_id
left join rettskilder rk on rk."Id"=k.hjemmel_rettskilde_id
left join rettskilde_noder rn on rn."Id"=k.hjemmel_node_id
where k.oppdagelses_kilde like 'fasit:sameloven-kap3:%' and k.entitetsstatus='gjeldende') r;

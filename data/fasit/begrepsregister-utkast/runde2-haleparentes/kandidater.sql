select json_agg(x order by x.id) from (
select b."Id" as id, b.term, p.kilde_referanser->>'term_for' as term_for, p.kilde_referanser->'fjernet' as fjernet,
  b.definisjon, b.lovreferanse_eid, v.navn as eier, r.tittel as rettskilde, r.eli, r.ansvarlig_departement,
  n.tekst as node_tekst, fo.overskrift as forelder_overskrift, fo.tekst as forelder_tekst, bf.overskrift as besteforelder_overskrift,
  left(bf.tekst, 600) as besteforelder_tekst,
  (select json_agg(json_build_object('original', f.begrep_original, 'start', f.start_offset, 'slutt', f.end_offset)) from begrepsforekomster f where f.begrep_id=b."Id") as forekomster,
  (select count(*) from tekst_tagger t where t.ref_id=b."Id" and t.entitetsstatus='gjeldende') as tagger
from begreper b
join proveniens p on p.entitet_id=b."Id" and p.entitet_type='begrep' and p.handling='endret' and p.kilde_referanser->>'retting'='m1-haleparentes'
left join virksomheter v on v."Id"=b.virksomhet_id
left join rettskilder r on r."Id"=b.lovkilde_id
left join rettskilde_noder n on n.rettskilde_id=b.lovkilde_id and n.eid=b.lovreferanse_eid and n.entitetsstatus='gjeldende'
left join rettskilde_noder fo on fo."Id"=n.parent_node_id
left join rettskilde_noder bf on bf."Id"=fo.parent_node_id
) x;

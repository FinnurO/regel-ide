-- KI-sveip på de prioriterte lovene (prosjekteierens avgjørelse 2026-12-08, docs/37 §10): måltallene per lov. Bare lesing.
-- Aktørlista er generert fra utvalg.json (aktørene som er koblet til en enhet i Forvaltningsdatabasen og har loven i lovlisten).
-- Sitering: Sikt – Kunnskapssektorens tjenesteleverandør. (u.å.). Forvaltningsdatabasen. Hentet 8. desember 2026, fra https://forvaltningsdatabasen.sikt.no
--
--   export MSYS_NO_PATHCONV=1
--   podman exec -i regel-ide-postgres-1 psql -U postgres -d <base> < data/fasit/strukturmodell/ki-sveip-prioriterte/maling.sql
--
-- «Kildene» til en lov er loven og de gjeldende primære forskriftene med hjemmel i den (alle, også med flere hjemmelslover), som i docs/37 §2.
-- En aktør er koblet til loven etter docs/37 §2: kant (fra eller til, hjemmel i en av kildene), ressort (F med loven som objekt), klasse
-- (forvaltningsnivået via kodelista eller en M-kant, og en kant på klassen med hjemmel i en av kildene), tagg (på aktøren eller en navneform for den)
-- eller navneform-binding. Gjeldende og ikke avvist. Maskinelle forslag teller (KI-sporet); kolonnen kvalitetssikret teller bare godkjent og
-- faglig vurdert uten fasitkilde (Spor.ErKvalitetssikret).

-- Temptabeller krever en skrivbar transaksjon; den rulles tilbake, så ingenting i basen endres.
begin;
\pset footer off

create temp table ks_lov(k text, eli text);
insert into ks_lov values
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor'),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor'),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor'),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor'),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor');
create temp table ks_aktor(k text, eli text, vid uuid);
insert into ks_aktor values
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','5d8b36bd-7ea3-4147-b89c-22e25c0326ef'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','d00656bb-26a6-4c0d-a583-d19701450b20'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','7c2eb74d-3471-4965-9391-1e2e5c6eeecc'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','703898da-06b6-4ac0-a1aa-09e98c07f819'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','9dbe5174-2cb4-4446-938d-fade987f424d'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','ef5b3359-189c-485e-8fea-6c2ccbb1d896'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','96d9bb64-17ea-4bdd-b2a4-bd79e197ee62'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','bb6f8bbf-c377-4751-8bde-caa8ef80291c'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','bbabbed0-d4d4-4f02-a9b7-69ad0aab4c2c'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','9cab8a09-b1b5-4103-9c73-201691d6922c'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','d1aabe5f-3e6d-4016-b6e9-244d5b00fd64'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','69142938-aa4a-4e55-82f1-15007b8f73d6'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','51c1c616-ed91-41f0-a84d-eecacaf6f491'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','4382fac5-8780-4961-8190-c3fe129684d3'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','13c4590d-15f6-4d43-b917-662c6cbde6f4'::uuid),
  ('smittevernloven','https://lovdata.no/eli/lov/1994/08/05/55/nor','56af167f-2fa3-4097-9514-e6f885d2518f'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','3fc379e1-a4cc-4a39-8bdf-5ee38e505733'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','5e69bca7-fd4a-4c6c-9d2e-3dcaf9cca1bb'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','5d8b36bd-7ea3-4147-b89c-22e25c0326ef'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','d00656bb-26a6-4c0d-a583-d19701450b20'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','7c2eb74d-3471-4965-9391-1e2e5c6eeecc'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','703898da-06b6-4ac0-a1aa-09e98c07f819'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','9dbe5174-2cb4-4446-938d-fade987f424d'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','ef5b3359-189c-485e-8fea-6c2ccbb1d896'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','8e81cad6-c897-4a04-ae12-8282cdfa91d4'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','69142938-aa4a-4e55-82f1-15007b8f73d6'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','51c1c616-ed91-41f0-a84d-eecacaf6f491'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','4382fac5-8780-4961-8190-c3fe129684d3'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','13c4590d-15f6-4d43-b917-662c6cbde6f4'::uuid),
  ('serveringsloven','https://lovdata.no/eli/lov/1997/06/13/55/nor','56af167f-2fa3-4097-9514-e6f885d2518f'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','5e69bca7-fd4a-4c6c-9d2e-3dcaf9cca1bb'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','d00656bb-26a6-4c0d-a583-d19701450b20'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','7c2eb74d-3471-4965-9391-1e2e5c6eeecc'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','703898da-06b6-4ac0-a1aa-09e98c07f819'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','9dbe5174-2cb4-4446-938d-fade987f424d'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','ef5b3359-189c-485e-8fea-6c2ccbb1d896'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','414ab527-3703-4b6c-acdf-75a443aa58a3'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','e8d3c02c-ac3b-4806-bda4-8d8f0939b8eb'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','69142938-aa4a-4e55-82f1-15007b8f73d6'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','51c1c616-ed91-41f0-a84d-eecacaf6f491'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','4382fac5-8780-4961-8190-c3fe129684d3'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','13c4590d-15f6-4d43-b917-662c6cbde6f4'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','56af167f-2fa3-4097-9514-e6f885d2518f'::uuid),
  ('konkursloven','https://lovdata.no/eli/lov/1984/06/08/58/nor','a182eea8-b18e-4cd7-97ee-9cb4384e9240'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','d00656bb-26a6-4c0d-a583-d19701450b20'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','7c2eb74d-3471-4965-9391-1e2e5c6eeecc'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','703898da-06b6-4ac0-a1aa-09e98c07f819'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','9dbe5174-2cb4-4446-938d-fade987f424d'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','ef5b3359-189c-485e-8fea-6c2ccbb1d896'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','b3bdec90-3c3a-4f8a-8f3c-519e47e93054'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','e8d3c02c-ac3b-4806-bda4-8d8f0939b8eb'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','69142938-aa4a-4e55-82f1-15007b8f73d6'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','51c1c616-ed91-41f0-a84d-eecacaf6f491'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','4382fac5-8780-4961-8190-c3fe129684d3'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','13c4590d-15f6-4d43-b917-662c6cbde6f4'::uuid),
  ('ekteskapsloven','https://lovdata.no/eli/lov/1991/07/04/47/nor','56af167f-2fa3-4097-9514-e6f885d2518f'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','d00656bb-26a6-4c0d-a583-d19701450b20'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','7c2eb74d-3471-4965-9391-1e2e5c6eeecc'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','703898da-06b6-4ac0-a1aa-09e98c07f819'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','9dbe5174-2cb4-4446-938d-fade987f424d'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','ef5b3359-189c-485e-8fea-6c2ccbb1d896'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','96d9bb64-17ea-4bdd-b2a4-bd79e197ee62'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','aaf4157f-99d1-42f3-9e6c-d53e553db090'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','b3bdec90-3c3a-4f8a-8f3c-519e47e93054'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','69142938-aa4a-4e55-82f1-15007b8f73d6'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','51c1c616-ed91-41f0-a84d-eecacaf6f491'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','4382fac5-8780-4961-8190-c3fe129684d3'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','13c4590d-15f6-4d43-b917-662c6cbde6f4'::uuid),
  ('barnelova','https://lovdata.no/eli/lov/1981/04/08/7/nor','56af167f-2fa3-4097-9514-e6f885d2518f'::uuid);

create temp table ks_kilde as
select l.k, r."Id" as rid, 'lov' as art from ks_lov l join rettskilder r on r.eli = l.eli and r.kildetype = 'Lov' and r.importrolle = 'primaer' and r.entitetsstatus = 'gjeldende'
union
select l.k, f."Id", 'forskrift' from ks_lov l join rettskilder r on r.eli = l.eli and r.kildetype = 'Lov' and r.importrolle = 'primaer' and r.entitetsstatus = 'gjeldende'
  join rettskilde_hjemler h on h.hjemmel_rettskilde_id = r."Id"
  join rettskilder f on f."Id" = h.rettskilde_id and f.kildetype = 'Forskrift' and f.importrolle = 'primaer' and f.entitetsstatus = 'gjeldende';

create temp table ks_kant as
select c.k, s.* from ks_kilde c join strukturkanter s on s.hjemmel_rettskilde_id = c.rid
where s.entitetsstatus = 'gjeldende' and s.status <> 'avvist';

\echo '1. Kanter per lov og kategori (alle / maskinelle forslag fra mønster / fra KI)'
select k, kategori, count(*) as alle,
       count(*) filter (where oppdagelses_kilde like 'monster:%' and status = 'maskinelt_foreslatt') as monster,
       count(*) filter (where oppdagelses_kilde like 'ki:%' and status = 'maskinelt_foreslatt') as ki
from ks_kant group by rollup (k, kategori) order by k nulls last, kategori nulls last;

\echo '2. Tagger og navnekandidater per lov'
select l.k,
  (select count(*) from tekst_tagger t join ks_kilde c on c.rid = t.rettskilde_id and c.k = l.k where t.entitetsstatus = 'gjeldende') as tagger,
  (select count(*) from navnekandidater n join ks_kilde c on c.rid = n.rettskilde_id and c.k = l.k where n.status = 'Venter') as navnekandidater_venter
from ks_lov l order by 1;

create temp table ks_klasse as
select v."Id" as vid, kk.klasse_begrep_id as bid from virksomheter v
  join kodeliste_koder kk on kk.kode = v.forvaltningsniva and kk.klasse_begrep_id is not null
  join kodelister kl on kl."Id" = kk.kodeliste_id and kl.kode = 'KL-FORVALTNINGSNIVA'
union
select s.fra_virksomhet_id, s.til_begrep_id from strukturkanter s
where s.kategori = 'M' and s.entitetsstatus = 'gjeldende' and s.status <> 'avvist' and s.fra_virksomhet_id is not null and s.til_begrep_id is not null;

create temp table ks_kobling as
select a.k, a.vid,
  exists (select 1 from ks_kant s where s.k = a.k and a.vid in (s.fra_virksomhet_id, s.til_virksomhet_id)) as kant,
  exists (select 1 from strukturkanter s where s.fra_virksomhet_id = a.vid and s.objekt_eli = a.eli and s.entitetsstatus = 'gjeldende' and s.status <> 'avvist') as ressort,
  exists (select 1 from ks_klasse kl join ks_kant s on s.k = a.k and kl.bid in (s.fra_begrep_id, s.til_begrep_id) where kl.vid = a.vid and s.kategori <> 'M') as klasse,
  exists (select 1 from tekst_tagger t join ks_kilde c on c.rid = t.rettskilde_id and c.k = a.k
          where t.entitetsstatus = 'gjeldende' and (t.ref_id = a.vid or t.ref_id in (select b."Id" from begreper b where b.virksomhet_referanse_id = a.vid))) as tagg,
  exists (select 1 from navneform_bindinger b join ks_kilde c on c.rid = b.rettskilde_id and c.k = a.k
          where b.til_virksomhet_id = a.vid and b.entitetsstatus = 'gjeldende' and b.status <> 'avvist') as binding,
  exists (select 1 from ks_kant s where s.k = a.k and a.vid in (s.fra_virksomhet_id, s.til_virksomhet_id)
          and (s.status = 'godkjent' or (s.status = 'faglig_vurdert' and coalesce(s.oppdagelses_kilde, '') not like 'fasit:%'))) as kant_kvalitetssikret
from ks_aktor a;

\echo '3. Forvaltningsdatabasens aktører for loven med en kobling i DigRett (andel), per kanal'
select k, count(*) as fdb_aktorer,
  count(*) filter (where kant or ressort or klasse or tagg or binding) as koblet,
  round(count(*) filter (where kant or ressort or klasse or tagg or binding)::numeric / count(*), 2) as andel,
  count(*) filter (where kant) as kant, count(*) filter (where klasse) as klasse, count(*) filter (where tagg) as tagg,
  count(*) filter (where binding) as binding, count(*) filter (where ressort) as ressort, count(*) filter (where kant_kvalitetssikret) as kant_kvalitetssikret
from ks_kobling group by rollup (k) order by k nulls last;

\echo '4. Aktørene per lov'
select o.k, v.navn, o.kant, o.klasse, o.tagg, o.binding, o.ressort from ks_kobling o join virksomheter v on v."Id" = o.vid order by 1, 2;

rollback;

-- Premium e-jeepneys: 3 verified rewarded ads per jeepney (kind 'jeepunlock', ref = catalog id), or No Ads
-- unlocks all six. Never sold for coins or gems, never imported from a legacy save.
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
\set u 'b0b0b0b0-0000-0000-0000-0000000000b1'
\set v 'b0b0b0b0-0000-0000-0000-0000000000b2'
insert into auth.users (id) values (:'u'), (:'v');
create function pg_temp.as_user(u uuid) returns void language sql as $$ select set_config('request.jwt.claim.sub', u::text, false) $$;
grant execute on all functions in schema pg_temp to authenticated;
update jr_server_settings set value = 'true' where key = 'allow_test_rewards';
do $$ begin
  assert (select count(*) from public.jr_catalog_jeepneys where premium) = 6, 'six premium e-jeepneys';
  assert not exists (select 1 from public.jr_catalog_jeepneys where premium and gem_price <> 0), 'premium jeepneys have no gem price';
  assert not exists (select 1 from public.jr_catalog_jeepneys where premium and id in ('pilipinas', 'sanjuan', 'ejeep')), 'the free and coin jeepneys stay as they were';
  raise notice 'ok  catalog: six premium e-jeepneys, no gem price';
end $$;
select pg_temp.as_user(:'u') \g /dev/null
set role authenticated;
do $$ declare r jsonb; c0 int; begin
  r := public.jr_get_state();
  assert jsonb_array_length(r->'jeep_ads') = 6 and r->'jeep_ads'->>0 = 'ebarangay:0', 'a count for every premium jeepney: ' || (r->'jeep_ads')::text;
  c0 := (r->>'coins')::int;
  r := public.jr_claim_ad_reward('test-j1:jeepunlock:eloop');
  assert (r->>'ok')::boolean and (r->'snapshot'->'jeep_ads') ? 'eloop:1', 'one ad counted: ' || r::text;
  assert not (r->'snapshot'->'owned') ? 'eloop', 'not yet owned';
  r := public.jr_claim_ad_reward('test-j1:jeepunlock:eloop');
  assert r->>'reason' = 'claimed', 'a nonce counts once';
  perform public.jr_claim_ad_reward('test-j2:jeepunlock:eloop');
  r := public.jr_claim_ad_reward('test-j3:jeepunlock:eloop');
  assert (r->'snapshot'->'jeep_ads') ? 'eloop:3' and (r->'snapshot'->'owned') ? 'eloop', 'three ads: owned ' || r::text;
  r := public.jr_claim_ad_reward('test-j4:jeepunlock:eloop');
  assert r->>'reason' = 'claimed' and (r->'snapshot'->'jeep_ads') ? 'eloop:3', 'never more than 3';
  assert (r->'snapshot'->'jeep_ads') ? 'ebus:0' and not (r->'snapshot'->'owned') ? 'ebus', 'other jeepneys unaffected';
  r := public.jr_claim_ad_reward('test-j5:jeepunlock:gold');
  assert r->>'reason' = 'unknown_item', 'coin jeepneys need no ads';
  r := public.jr_claim_ad_reward('test-j6:jeepunlock:nope');
  assert r->>'reason' = 'unknown_item', 'bad ref';
  assert (public.jr_get_state()->>'coins')::int = c0, 'jeepney ads pay no coins';
  r := public.jr_buy_jeepney('ebus');
  assert r->>'reason' = 'premium' and not (r->'snapshot'->'owned') ? 'ebus', 'premium jeepneys are not sold for coins: ' || r::text;
  r := public.jr_buy_jeepney_gems('ebus');
  assert not (r->>'ok')::boolean and not (r->'snapshot'->'owned') ? 'ebus', 'nor for gems: ' || r::text;
  raise notice 'ok  jeepney pass: 3 verified ads per e-jeepney, counted once, no coins or gems';
end $$;
reset role;
-- No Ads (a verified Play purchase sets ad_free) unlocks all six on the next snapshot;
-- a legacy save can't bring a premium jeepney along
select pg_temp.as_user(:'v') \g /dev/null
set role authenticated;
do $$ declare r jsonb; begin
  r := public.jr_import_legacy('{"coins": 10, "owned": ["pilipinas", "eloop", "ebus"]}');
  assert (r->>'ok')::boolean and not (r->'snapshot'->'owned') ?| array['eloop', 'ebus'], 'legacy import skips premium: ' || r::text;
  raise notice 'ok  legacy import never grants a premium e-jeepney';
end $$;
reset role;
update public.jr_profiles set ad_free = true where user_id = :'v';
select pg_temp.as_user(:'v') \g /dev/null
set role authenticated;
do $$ declare r jsonb; begin
  r := public.jr_get_state();
  assert (r->'owned') ?& array['eloop', 'edilaw', 'ekalikasan', 'ebus', 'ebarangay', 'eheritage'], 'No Ads owns all six: ' || (r->'owned')::text;
  r := public.jr_buy_jeepney('edilaw');
  assert r->>'reason' = 'premium', 'still not for sale';
  raise notice 'ok  No Ads unlocks every premium e-jeepney';
end $$;
reset role;
update jr_server_settings set value = 'false' where key = 'allow_test_rewards';

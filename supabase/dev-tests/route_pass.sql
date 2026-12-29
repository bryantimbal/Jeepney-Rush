-- Premium routes: 3 verified rewarded ads per route (kind 'routeunlock', ref = env 8..11 and 13..14), counted in the snapshot.
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
\set u 'b0b0b0b0-0000-0000-0000-0000000000a1'
insert into auth.users (id) values (:'u');
create function pg_temp.as_user(u uuid) returns void language sql as $$ select set_config('request.jwt.claim.sub', u::text, false) $$;
grant execute on all functions in schema pg_temp to authenticated;
update jr_server_settings set value = 'true' where key = 'allow_test_rewards';
select pg_temp.as_user(:'u') \g /dev/null
set role authenticated;
do $$ declare r jsonb; c0 int; begin
  r := public.jr_get_state();
  assert jsonb_array_length(r->'route_ads') = 15 and (r->'route_ads'->>9)::int = 0, 'counts for every route: ' || (r->'route_ads')::text;
  c0 := (r->>'coins')::int;
  r := public.jr_claim_ad_reward('test-r1:routeunlock:9');
  assert (r->>'ok')::boolean and (r->'snapshot'->'route_ads'->>9)::int = 1, 'one ad counted: ' || r::text;
  r := public.jr_claim_ad_reward('test-r1:routeunlock:9');
  assert r->>'reason' = 'claimed', 'a nonce counts once';
  perform public.jr_claim_ad_reward('test-r2:routeunlock:9');
  r := public.jr_claim_ad_reward('test-r3:routeunlock:9');
  assert (r->'snapshot'->'route_ads'->>9)::int = 3, 'three ads: unlocked';
  r := public.jr_claim_ad_reward('test-r4:routeunlock:9');
  assert r->>'reason' = 'claimed' and (r->'snapshot'->'route_ads'->>9)::int = 3, 'never more than 3';
  assert (r->'snapshot'->'route_ads'->>8)::int = 0, 'other routes unaffected';
  r := public.jr_claim_ad_reward('test-r5:routeunlock:3');
  assert r->>'reason' = 'unknown_item', 'free routes need no ads';
  -- Samar-Leyte (13) and Davao City (14) are premium too; Sa Aming Nayon (12) stays free
  r := public.jr_claim_ad_reward('test-r7:routeunlock:13');
  assert (r->>'ok')::boolean and (r->'snapshot'->'route_ads'->>13)::int = 1, 'Samar-Leyte ad counted: ' || r::text;
  r := public.jr_claim_ad_reward('test-r8:routeunlock:14');
  assert (r->>'ok')::boolean and (r->'snapshot'->'route_ads'->>14)::int = 1 and (r->'snapshot'->'route_ads'->>13)::int = 1, 'Davao ad counted: ' || r::text;
  r := public.jr_claim_ad_reward('test-r9:routeunlock:12');
  assert r->>'reason' = 'unknown_item', 'Nayon is free';
  r := public.jr_claim_ad_reward('test-r10:routeunlock:15');
  assert r->>'reason' = 'unknown_item', 'no route 15';
  r := public.jr_claim_ad_reward('test-r6:routeunlock:x');
  assert r->>'reason' = 'unknown_item', 'bad ref';
  assert (public.jr_get_state()->>'coins')::int = c0, 'route ads pay no coins';
  raise notice 'ok  route pass: 3 verified ads per premium route, counted once, kept in the snapshot';
end $$;
reset role;
update jr_server_settings set value = 'false' where key = 'allow_test_rewards';

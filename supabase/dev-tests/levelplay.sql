-- LevelPlay callbacks: each event id is recorded once, then the normal claim works once.
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
\set u 'abcdabcd-0000-0000-0000-00000000006a'
insert into auth.users (id) values (:'u');
create function pg_temp.as_user(u uuid) returns void language sql as $$ select set_config('request.jwt.claim.sub', u::text, false) $$;
grant execute on all functions in schema pg_temp to authenticated;
do $$ declare r jsonb; begin
  r := public.jr_srv_record_levelplay_reward('ev-1', 'abcdabcd-0000-0000-0000-00000000006a', 'LP-N1', 'dailybonus', null);
  assert (r->>'ok')::boolean and r->>'duplicate' is null, 'recorded: ' || r::text;
  r := public.jr_srv_record_levelplay_reward('ev-1', 'abcdabcd-0000-0000-0000-00000000006a', 'LP-N2', 'dailybonus', null);
  assert (r->>'duplicate')::boolean, 'a replayed event id is ignored (even with other custom params)';
  assert not exists (select 1 from public.jr_ad_rewards where nonce = 'LP-N2'), 'nothing recorded for the replay';
  r := public.jr_srv_record_levelplay_reward('', 'abcdabcd-0000-0000-0000-00000000006a', 'LP-N3', 'dailybonus', null);
  assert r->>'reason' = 'bad_request', 'event id required';
end $$;
select pg_temp.as_user(:'u') \g /dev/null
set role authenticated;
do $$ declare r jsonb; begin
  begin perform public.jr_srv_record_levelplay_reward('ev-x', auth.uid(), 'LP-X', 'dailybonus', null); assert false, 'players must not record';
  exception when insufficient_privilege then null; end;
  r := public.jr_claim_ad_reward('LP-N1');
  assert (r->>'ok')::boolean, 'the player claims the verified reward: ' || r::text;
  r := public.jr_claim_ad_reward('LP-N1');
  assert not (r->>'ok')::boolean, 'only once';
  raise notice 'ok  levelplay: one reward per event id, claimed once';
end $$;

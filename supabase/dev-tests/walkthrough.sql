-- Guided first ride: 200 coins once per account (finished or skipped).
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
\set u 'abcdabcd-0000-0000-0000-00000000005a'
insert into auth.users (id) values (:'u');
create function pg_temp.as_user(u uuid) returns void language sql as $$ select set_config('request.jwt.claim.sub', u::text, false) $$;
grant execute on all functions in schema pg_temp to authenticated;
select pg_temp.as_user(:'u') \g /dev/null
set role authenticated;
do $$ declare r jsonb; c0 int; begin
  c0 := (public.jr_get_state()->>'coins')::int;
  r := public.jr_walkthrough_claim(true);
  assert (r->>'ok')::boolean and (r->'snapshot'->>'coins')::int = c0 + 200, 'skip still pays 200: ' || r::text;
  r := public.jr_walkthrough_claim(false);
  assert r->>'reason' = 'already_claimed' and (r->'snapshot'->>'coins')::int = c0 + 200, 'only once: ' || r::text;
  raise notice 'walkthrough reward ok';
end $$;
reset role;
do $$ begin
  assert (select count(*) from public.jr_transactions where kind = 'walkthrough') = 1, 'one transaction';
  begin set local role anon; perform public.jr_walkthrough_claim(false); assert false, 'anon must not call';
  exception when insufficient_privilege then null; end;
end $$;

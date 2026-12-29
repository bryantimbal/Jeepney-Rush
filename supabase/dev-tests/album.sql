-- Sticker album: one postcard per run of the run's route after 800 m, duplicates pay, sets once.
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
\set u 'a1b0a1b0-0000-0000-0000-00000000000a'
insert into auth.users (id) values (:'u');
create function pg_temp.as_user(u uuid) returns void language sql as $$ select set_config('request.jwt.claim.sub', u::text, false) $$;
create function pg_temp.run(id text, env int, dist real, card int) returns jsonb language sql as $$
  select public.jr_submit_run(jsonb_build_object('run_id', id, 'seed', 5, 'env', env, 'duration', dist / 10, 'distance', dist, 'coins', 5, 'score', 50,
    'passengers', 1, 'deliveries', 1, 'power_ups', 0, 'smooth_humps', 0, 'wet_distance', 0, 'refuels', 0, 'hits', 0, 'clean_distance', 0, 'best_streak', 0,
    'daily', false, 'day_key', 0, 'jeepney', 'pilipinas', 'gems', 0, 'mode', '', 'postcard', card)) $$;
grant execute on all functions in schema pg_temp to authenticated;
select pg_temp.as_user(:'u') \g /dev/null
set role authenticated;
do $$ declare r jsonb; c0 int; begin
  perform pg_temp.run('al-1', 0, 1000, 2);
  r := public.jr_album_claim_run('al-1');
  assert (r->>'ok')::boolean and (r->>'new')::boolean and (r->>'card')::int = 2, 'Rizal Park on Manila: ' || r::text;
  r := public.jr_album_claim_run('al-1');
  assert (r->>'duplicate')::boolean, 'once per run';
  perform pg_temp.run('al-2', 0, 1000, 22);
  r := public.jr_album_claim_run('al-2');
  assert r->>'reason' = 'card', 'a Cebu card from a Manila run is refused';
  perform pg_temp.run('al-3', 0, 500, 1);
  r := public.jr_album_claim_run('al-3');
  assert r->>'reason' = 'card', 'too short';
  c0 := (public.jr_get_state()->>'coins')::int;
  perform pg_temp.run('al-4', 0, 1000, 2);
  r := public.jr_album_claim_run('al-4');
  assert not (r->>'new')::boolean and (public.jr_get_state()->>'coins')::int >= c0 + 20, 'duplicate pays 20';
  r := public.jr_album_claim_set(0);
  assert r->>'reason' = 'not_done', 'set needs all four';
  perform pg_temp.run('al-5', 0, 1000, 0); perform public.jr_album_claim_run('al-5');
  perform pg_temp.run('al-6', 0, 1000, 1); perform public.jr_album_claim_run('al-6');
  perform pg_temp.run('al-7', 0, 1000, 3); perform public.jr_album_claim_run('al-7');
  r := public.jr_album_claim_set(0);
  assert (r->>'ok')::boolean, 'Manila set: ' || r::text;
  r := public.jr_album_claim_set(0);
  assert r->>'reason' = 'claimed', 'once';
  r := public.jr_album_status();
  assert jsonb_array_length(r->'cards') = 4 and (r->'sets') @> '[0]', 'status: ' || r::text;
  r := public.jr_album_claim_set(8);
  assert r->>'reason' = 'not_done', 'set 8 is now the Intramuros set';
  r := public.jr_album_claim_set(100);
  assert r->>'reason' = 'not_done', 'whole album (52 cards)';
  r := public.jr_album_claim_set(15);
  assert r->>'reason' = 'unknown_item', 'no route 15';
  -- the new routes: Intramuros cards 32..35, Bicol up to 47
  perform pg_temp.run('al-8', 8, 1000, 33);
  r := public.jr_album_claim_run('al-8');
  assert (r->>'ok')::boolean and (r->>'card')::int = 33, 'Kalesa on Intramuros: ' || r::text;
  perform pg_temp.run('al-9', 11, 1000, 47);
  r := public.jr_album_claim_run('al-9');
  assert (r->>'ok')::boolean and (r->>'card')::int = 47, 'Bicol Express on Bicol: ' || r::text;
  perform pg_temp.run('al-10', 11, 1000, 48); -- a Nayon card on a Bicol run
  r := public.jr_album_claim_run('al-10');
  assert r->>'reason' = 'card', 'card 48 is Nayon''s, not Bicol''s';
  perform pg_temp.run('al-11', 9, 1000, 33);
  r := public.jr_album_claim_run('al-11');
  assert r->>'reason' = 'card', 'an Intramuros card from an Ilocos run is refused';
  begin perform * from public.jr_album; assert false, 'no direct reads';
  exception when insufficient_privilege then null; end;
  -- Sa Aming Nayon (env 12): cards 48..51; nothing past 51
  perform pg_temp.run('al-12', 12, 1000, 51);
  r := public.jr_album_claim_run('al-12');
  assert (r->>'ok')::boolean and (r->>'card')::int = 51, 'Kubong Hintayan on Nayon: ' || r::text;
  perform pg_temp.run('al-13', 12, 1000, 52);
  r := public.jr_album_claim_run('al-13');
  assert r->>'reason' = 'card', 'no card 52';
  r := public.jr_album_claim_set(12);
  assert r->>'reason' = 'not_done', 'the Nayon set is a real set (1 of 4 cards)';
  -- Samar-Leyte (env 13): cards 52..55; Davao City (env 14): 56..59; nothing past 59
  perform pg_temp.run('al-14', 13, 1000, 52);
  r := public.jr_album_claim_run('al-14');
  assert (r->>'ok')::boolean and (r->>'card')::int = 52, 'San Juanico Bridge on Samar-Leyte: ' || r::text;
  perform pg_temp.run('al-15', 14, 1000, 59);
  r := public.jr_album_claim_run('al-15');
  assert (r->>'ok')::boolean and (r->>'card')::int = 59, 'Kadayawan on Davao: ' || r::text;
  perform pg_temp.run('al-16', 14, 1000, 55);
  r := public.jr_album_claim_run('al-16');
  assert r->>'reason' = 'card', 'a Samar-Leyte card from a Davao run is refused';
  perform pg_temp.run('al-17', 14, 1000, 60);
  r := public.jr_album_claim_run('al-17');
  assert r->>'reason' = 'card', 'no card 60';
  r := public.jr_album_claim_set(14);
  assert r->>'reason' = 'not_done', 'the Davao set is a real set';
  raise notice 'ok  album: route-checked postcards (15 routes), duplicates pay, sets once, whole album = set 100';
end $$;
reset role;
-- the whole album (set 100) still needs exactly the 52 postcards of routes 0..12, as in older app versions
\set w 'a1b0a1b0-0000-0000-0000-00000000000b'
insert into auth.users (id) values (:'w');
select pg_temp.as_user(:'w') \g /dev/null
set role authenticated;
select public.jr_get_state() \g /dev/null
reset role;
insert into public.jr_album (user_id, card) select :'w', g from generate_series(4, 59) g;
set role authenticated;
do $$ declare r jsonb; begin
  r := public.jr_album_claim_set(100);
  assert r->>'reason' = 'not_done', 'the new postcards do not stand in for missing old ones';
end $$;
reset role;
insert into public.jr_album (user_id, card) select :'w', g from generate_series(0, 3) g;
delete from public.jr_album where user_id = :'w' and card >= 52;
set role authenticated;
do $$ declare r jsonb; begin
  r := public.jr_album_claim_set(100);
  assert (r->>'ok')::boolean, 'whole album with the 52 postcards of routes 0..12: ' || r::text;
  raise notice 'ok  album: whole album unchanged for older app versions (52 postcards)';
end $$;
reset role;

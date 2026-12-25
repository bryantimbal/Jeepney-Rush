-- Four new routes (Intramuros & Binondo, Ilocos, Quiapo & Divisoria, Bicol): env 8..11.
-- The route rows themselves come with the generated catalog migration.
--
-- 1) Sticker album: 48 postcards now (4 per route, card / 4 = route). The whole-album reward used
--    to be set 8 (one past the eight route sets); 8 is now the Intramuros set, so the whole album
--    moved to set 100. Rows already claimed as set 8 are moved to 100 exactly once (a marker row
--    keeps a re-run from touching Intramuros sets claimed later).
-- 2) Daily challenge: picks from the ORIGINAL eight routes only (C# Environments.DailyRoutes), so
--    players on older app versions, which don't have the new routes, can still play every daily.
-- Safe to re-run.

create table if not exists jr_private.jr_once (key text primary key, done_at timestamptz not null default now());
alter table jr_private.jr_once enable row level security;
revoke all on jr_private.jr_once from public, anon, authenticated;

do $$ begin
  if not exists (select 1 from jr_private.jr_once where key = 'album_whole_set_100') then
    update public.jr_album_sets set set_id = 100 where set_id = 8;
    insert into jr_private.jr_once (key) values ('album_whole_set_100');
  end if;
end $$;

alter table public.jr_album drop constraint if exists jr_album_card_check;
alter table public.jr_album add constraint jr_album_card_check check (card between 0 and 47);

create or replace function public.jr_album_claim_run(p_run_id text) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); run public.jr_runs; v_card int; dup boolean;
begin
  select * into run from public.jr_runs where run_id = p_run_id and user_id = uid;
  if not found or not run.accepted or run.created_at < now() - interval '6 hours' then return jsonb_build_object('ok', false, 'reason', 'run'); end if;
  if exists (select 1 from public.jr_album_runs where run_id = p_run_id) then return jsonb_build_object('ok', true, 'duplicate', true); end if;
  v_card := coalesce((run.report->>'postcard')::int, -1);
  if v_card < 0 or v_card > 47 or v_card / 4 <> coalesce((run.report->>'env')::int, -1) or coalesce((run.report->>'distance')::real, 0) < 800 then
    return jsonb_build_object('ok', false, 'reason', 'card'); end if;
  insert into public.jr_album_runs (run_id, user_id) values (p_run_id, uid);
  dup := exists (select 1 from public.jr_album a where a.user_id = uid and a.card = v_card);
  insert into public.jr_album (user_id, card) values (uid, v_card) on conflict (user_id, card) do update set count = jr_album.count + 1;
  if dup then
    update public.jr_profiles set coins = coins + 20, updated_at = now() where user_id = uid;
    insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (uid, 'album_dup', 20, 'card' || v_card, 'coins');
  end if;
  return jsonb_build_object('ok', true, 'card', v_card, 'new', not dup);
end $$;

-- p_set: a route's set (0..11) or 100 = the whole album (48 cards)
create or replace function public.jr_album_claim_set(p_set int) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); have int; whole boolean := p_set = 100;
begin
  if not whole and (p_set < 0 or p_set > 11) then return jsonb_build_object('ok', false, 'reason', 'unknown_item', 'snapshot', jr_private.snapshot(uid)); end if;
  if exists (select 1 from public.jr_album_sets where user_id = uid and set_id = p_set) then return jsonb_build_object('ok', false, 'reason', 'claimed', 'snapshot', jr_private.snapshot(uid)); end if;
  select count(*) into have from public.jr_album where user_id = uid and (whole or card / 4 = p_set);
  if have < (case when whole then 48 else 4 end) then return jsonb_build_object('ok', false, 'reason', 'not_done', 'snapshot', jr_private.snapshot(uid)); end if;
  insert into public.jr_album_sets (user_id, set_id) values (uid, p_set);
  if whole then
    update public.jr_profiles set gems = gems + 100, updated_at = now() where user_id = uid;
    insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (uid, 'album', 100, 'album', 'gems');
  else
    update public.jr_profiles set coins = coins + 300, gems = gems + 10, updated_at = now() where user_id = uid;
    insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (uid, 'album', 300, 'set' || p_set, 'coins'), (uid, 'album', 10, 'set' || p_set, 'gems');
  end if;
  return jsonb_build_object('ok', true, 'snapshot', jr_private.snapshot(uid));
end $$;

revoke all on function public.jr_album_claim_run(text), public.jr_album_claim_set(int) from public, anon;
grant execute on function public.jr_album_claim_run(text), public.jr_album_claim_set(int) to authenticated;

-- Daily challenge (identical to C# DailyChallenge.For): the original eight routes only
create or replace function jr_private.daily_challenge(p_day int, out seed int, out env int)
language plpgsql stable as $$
declare s bigint := jr_private.rng_seed(p_day::bigint * 31 + 7); d double precision; n int := 8;
begin
  select x.s, x.v into s, d from jr_private.rng_next(s) x;
  seed := 1 + floor(d * 2147483000.0)::int;
  select x.s, x.v into s, env from jr_private.rng_int(s, 0, n - 1) x;
end $$;

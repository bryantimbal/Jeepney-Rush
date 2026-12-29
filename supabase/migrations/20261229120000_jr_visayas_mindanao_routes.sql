-- Samar-Leyte (env 13) and Davao City (env 14): two new PREMIUM routes. Like env 8..11 they need
-- the best distance and either "No Ads" (jr.adfree) or 3 rewarded ads watched for that route
-- (C# RoutePass): 'routeunlock' ads now count for ref 13 and 14 too, and the snapshot's 'route_ads'
-- has 15 entries (older apps merge only the entries they know). The route rows and the two career
-- shifts come with the generated catalog migration.
--
-- Sticker album: 60 postcards (4 per route, card / 4 = route): cards 52..55 Samar-Leyte, 56..59 Davao,
-- route sets 0..14. The whole-album reward (set 100) still needs the 52 postcards of routes 0..12, so
-- it works exactly as before in every app version (the newer app also asks for the new ones before
-- showing the button). Nothing else changes for older app versions. Safe to re-run.

alter table public.jr_album drop constraint if exists jr_album_card_check;
alter table public.jr_album add constraint jr_album_card_check check (card between 0 and 59);

create or replace function public.jr_album_claim_run(p_run_id text) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); run public.jr_runs; v_card int; dup boolean;
begin
  select * into run from public.jr_runs where run_id = p_run_id and user_id = uid;
  if not found or not run.accepted or run.created_at < now() - interval '6 hours' then return jsonb_build_object('ok', false, 'reason', 'run'); end if;
  if exists (select 1 from public.jr_album_runs where run_id = p_run_id) then return jsonb_build_object('ok', true, 'duplicate', true); end if;
  v_card := coalesce((run.report->>'postcard')::int, -1);
  if v_card < 0 or v_card > 59 or v_card / 4 <> coalesce((run.report->>'env')::int, -1) or coalesce((run.report->>'distance')::real, 0) < 800 then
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

-- p_set: a route's set (0..14) or 100 = the whole album (the 52 postcards of routes 0..12)
create or replace function public.jr_album_claim_set(p_set int) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); have int; whole boolean := p_set = 100;
begin
  if not whole and (p_set < 0 or p_set > 14) then return jsonb_build_object('ok', false, 'reason', 'unknown_item', 'snapshot', jr_private.snapshot(uid)); end if;
  if exists (select 1 from public.jr_album_sets where user_id = uid and set_id = p_set) then return jsonb_build_object('ok', false, 'reason', 'claimed', 'snapshot', jr_private.snapshot(uid)); end if;
  select count(*) into have from public.jr_album where user_id = uid and (case when whole then card < 52 else card / 4 = p_set end);
  if have < (case when whole then 52 else 4 end) then return jsonb_build_object('ok', false, 'reason', 'not_done', 'snapshot', jr_private.snapshot(uid)); end if;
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

create or replace function public.jr_claim_ad_reward(p_nonce text) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare
  uid uuid := auth.uid(); r public.jr_ad_rewards; amount int := 0; gems_extra int := 0; run public.jr_runs;
  today date := jr_private.ph_date();
begin
  perform jr_private.ensure_profile(uid);
  select * into r from public.jr_ad_rewards where nonce = p_nonce for update;
  if not found then
    -- development: simulated ads (no SSV callback) only when explicitly allowed
    if p_nonce like 'test-%' and coalesce(jr_private.setting('allow_test_rewards'), 'false') = 'true' and split_part(p_nonce, ':', 2) <> '' then
      insert into public.jr_ad_rewards (nonce, user_id, kind, ref, test)
      values (p_nonce, uid, split_part(p_nonce, ':', 2), nullif(split_part(p_nonce, ':', 3), ''), true) returning * into r;
    else
      return jsonb_build_object('ok', false, 'reason', 'not_verified');
    end if;
  end if;
  if r.user_id <> uid then return jsonb_build_object('ok', false, 'reason', 'not_verified'); end if;
  if r.claimed_at is not null then return jsonb_build_object('ok', false, 'reason', 'claimed', 'snapshot', jr_private.snapshot(uid)); end if;
  if r.kind = 'dailybonus' then
    if exists (select 1 from public.jr_ad_rewards x where x.user_id = uid and x.kind = 'dailybonus' and x.claimed_at is not null
               and (x.claimed_at at time zone 'Asia/Manila')::date = today) then
      return jsonb_build_object('ok', false, 'reason', 'already_today', 'snapshot', jr_private.snapshot(uid)); end if;
    amount := jr_private.const('ad_daily_bonus_coins')::int;
  elsif r.kind = 'doublecoins' then
    select * into run from public.jr_runs where run_id = r.ref and user_id = uid and accepted;
    if not found or run.created_at < now() - interval '2 hours' then
      return jsonb_build_object('ok', false, 'reason', 'run_not_found', 'snapshot', jr_private.snapshot(uid)); end if;
    if exists (select 1 from public.jr_ad_rewards x where x.user_id = uid and x.kind = 'doublecoins' and x.ref = r.ref and x.claimed_at is not null) then
      return jsonb_build_object('ok', false, 'reason', 'claimed', 'snapshot', jr_private.snapshot(uid)); end if;
    amount := least(run.credited_coins, jr_private.const('ad_max_double_coins')::int);
  elsif r.kind = 'streakdouble' then
    -- login streak: today's reward once more
    select o_coins, o_gems into amount, gems_extra from jr_private.streak_double(uid);
    if amount is null then return jsonb_build_object('ok', false, 'reason', 'streak_not_claimed', 'snapshot', jr_private.snapshot(uid)); end if;
    update public.jr_ad_rewards set claimed_at = now() where nonce = r.nonce;
    return jsonb_build_object('ok', true, 'reward', amount, 'gems', gems_extra, 'snapshot', jr_private.snapshot(uid));
  elsif r.kind = 'routeunlock' then
    -- premium routes (env 8..11, 13..14): each verified ad counts once, up to 3 per route; no coins
    if r.ref is null or r.ref !~ '^[0-9]{1,3}$' or not (r.ref::int between 8 and 11 or r.ref::int between 13 and 14) then
      return jsonb_build_object('ok', false, 'reason', 'unknown_item', 'snapshot', jr_private.snapshot(uid)); end if;
    if (select count(*) from public.jr_ad_rewards x where x.user_id = uid and x.kind = 'routeunlock' and x.ref = r.ref and x.claimed_at is not null) >= 3 then
      return jsonb_build_object('ok', false, 'reason', 'claimed', 'snapshot', jr_private.snapshot(uid)); end if;
  elsif r.kind = 'streaksave' then
    if not jr_private.streak_save(uid) then return jsonb_build_object('ok', false, 'reason', 'streak_cant_save', 'snapshot', jr_private.snapshot(uid)); end if;
  end if;
  update public.jr_ad_rewards set claimed_at = now() where nonce = r.nonce;
  if amount > 0 then
    update public.jr_profiles set coins = coins + amount, updated_at = now() where user_id = uid;
    insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (uid, 'ad_' || r.kind, amount, r.ref, 'coins');
  end if;
  return jsonb_build_object('ok', true, 'reward', amount, 'snapshot', jr_private.snapshot(uid));
end $$;

create or replace function jr_private.snapshot(p_uid uuid) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare
  p public.jr_profiles; dk int := jr_private.day_key(jr_private.ph_date()); wk int := jr_private.week_key(jr_private.ph_date());
  anon boolean;
begin
  perform jr_private.ensure_missions(p_uid, 'daily', dk);
  perform jr_private.ensure_missions(p_uid, 'weekly', wk);
  select * into p from public.jr_profiles where user_id = p_uid;
  select coalesce(u.is_anonymous, false) into anon from auth.users u where u.id = p_uid;
  return jsonb_build_object(
    'user_id', p.user_id, 'display_name', p.display_name, 'friend_code', p.friend_code, 'is_anonymous', coalesce(anon, false),
    'coins', p.coins, 'xp', p.xp, 'level', jr_private.level_for(p.xp),
    'best_score', p.best_score, 'best_distance', p.best_distance, 'best_clean', p.best_clean, 'runs', p.runs,
    'total_distance', p.total_distance, 'total_coins', p.total_coins, 'total_passengers', p.total_passengers,
    'total_deliveries', p.total_deliveries, 'total_power_ups', p.total_power_ups, 'total_smooth_humps', p.total_smooth_humps,
    'total_wet_distance', p.total_wet_distance, 'total_refuels', p.total_refuels,
    'owned', coalesce((select jsonb_agg(item_id order by acquired_at, item_id) from public.jr_inventory where user_id = p_uid and item_kind = 'jeepney'), '[]'::jsonb),
    'upgrades', (select jsonb_agg(coalesce(i.level, 0) order by u.kind)
                 from (select distinct kind from public.jr_catalog_upgrades) u
                 left join public.jr_inventory i on i.user_id = p_uid and i.item_kind = 'upgrade' and i.item_id = u.kind::text),
    'day_key', dk,
    'daily_progress', (select jsonb_agg(progress order by slot) from public.jr_mission_progress where user_id = p_uid and period = 'daily' and period_key = dk),
    'daily_claimed', (select jsonb_agg(claimed order by slot) from public.jr_mission_progress where user_id = p_uid and period = 'daily' and period_key = dk),
    'week_key', wk,
    'weekly_progress', (select jsonb_agg(progress order by slot) from public.jr_mission_progress where user_id = p_uid and period = 'weekly' and period_key = wk),
    'weekly_claimed', (select jsonb_agg(claimed order by slot) from public.jr_mission_progress where user_id = p_uid and period = 'weekly' and period_key = wk),
    'achievements_unlocked', coalesce((select jsonb_agg(a.id order by a.id) from public.jr_catalog_achievements a where jr_private.stat_value(p, a.stat_key) >= a.target), '[]'::jsonb),
    'achievements_claimed', coalesce((select jsonb_agg(achievement_id order by achievement_id) from public.jr_achievements_claimed where user_id = p_uid), '[]'::jsonb),
    'gems', p.gems, 'ad_free', p.ad_free,
    'owned_products', coalesce((select jsonb_agg(distinct product_id) from public.jr_purchases pu join public.jr_catalog_products cp on cp.id = pu.product_id
                                where pu.user_id = p_uid and pu.state = 'granted' and cp.kind = 'non_consumable'), '[]'::jsonb),
    'missions', (select jsonb_agg(jsonb_build_object('period', x.period, 'slot', x.slot, 'type', x.type, 'target', x.target, 'reward', x.reward, 'text', x.text))
                 from (select 'daily' as period, m.* from jr_private.missions('daily', dk) m
                       union all select 'weekly', m.* from jr_private.missions('weekly', wk) m) x),
    'career', coalesce((select jsonb_agg(coalesce(c.mask, 0) order by s.idx) from public.jr_catalog_career s
                        left join public.jr_career c on c.user_id = p_uid and c.shift_id = s.id), '[]'::jsonb),
    'career_rank', p.career_rank,
    'cosmetics', coalesce((select jsonb_agg(item_id order by item_id) from public.jr_cosmetics where user_id = p_uid), '[]'::jsonb),
    -- verified rewarded ads per route (index = env, premium routes 8..11 and 13..14 count up to 3;
    -- older apps read only the first entries they know)
    'route_ads', (select jsonb_agg(least(3, (select count(*) from public.jr_ad_rewards x
                    where x.user_id = p_uid and x.kind = 'routeunlock' and x.ref = g::text and x.claimed_at is not null))::int order by g)
                  from generate_series(0, 14) g));
end $$;

revoke all on function public.jr_claim_ad_reward(text) from public, anon;
grant execute on function public.jr_claim_ad_reward(text) to authenticated;

-- Premium E-Jeepneys: six electric jeepneys (catalog rows with premium = true, written by the
-- generated catalog migration) are not sold for coins or gems. Each needs "No Ads" (jr.adfree) or
-- 3 rewarded ads watched for that jeepney (C# JeepneyPass): ads arrive through the normal SSV
-- callback as kind 'jeepunlock' with ref = jeepney id; the 3rd verified ad puts the jeepney in the
-- inventory for good. No Ads players get every premium jeepney in their inventory the next time
-- their snapshot is read. Ownership stays in jr_inventory, so runs, stat classes and older apps
-- work unchanged. The snapshot carries 'jeep_ads' ("id:count" strings). Safe to re-run.

alter table public.jr_catalog_jeepneys add column if not exists premium boolean not null default false;

create or replace function jr_private.grant_premium_jeepneys(p_uid uuid) returns void
language sql security definer set search_path = public as $$
  insert into public.jr_inventory (user_id, item_kind, item_id, level)
  select p_uid, 'jeepney', j.id, 1 from public.jr_catalog_jeepneys j
  where j.premium and exists (select 1 from public.jr_profiles p where p.user_id = p_uid and p.ad_free)
  on conflict do nothing
$$;
revoke all on function jr_private.grant_premium_jeepneys(uuid) from public, anon, authenticated;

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
  elsif r.kind = 'jeepunlock' then
    -- premium e-jeepneys: each verified ad counts once, up to 3 per jeepney; the 3rd one gives the jeepney for good
    if r.ref is null or not exists (select 1 from public.jr_catalog_jeepneys j where j.id = r.ref and j.premium) then
      return jsonb_build_object('ok', false, 'reason', 'unknown_item', 'snapshot', jr_private.snapshot(uid)); end if;
    if (select count(*) from public.jr_ad_rewards x where x.user_id = uid and x.kind = 'jeepunlock' and x.ref = r.ref and x.claimed_at is not null) >= 3 then
      return jsonb_build_object('ok', false, 'reason', 'claimed', 'snapshot', jr_private.snapshot(uid)); end if;
    update public.jr_ad_rewards set claimed_at = now() where nonce = r.nonce;
    if (select count(*) from public.jr_ad_rewards x where x.user_id = uid and x.kind = 'jeepunlock' and x.ref = r.ref and x.claimed_at is not null) >= 3 then
      insert into public.jr_inventory (user_id, item_kind, item_id, level) values (uid, 'jeepney', r.ref, 1) on conflict do nothing;
    end if;
    return jsonb_build_object('ok', true, 'reward', 0, 'snapshot', jr_private.snapshot(uid));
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
  perform jr_private.grant_premium_jeepneys(p_uid);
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
                  from generate_series(0, 14) g),
    -- verified rewarded ads per premium jeepney as "id:count" (count 0..3); older apps ignore it
    'jeep_ads', coalesce((select jsonb_agg(j.id || ':' || least(3, (select count(*) from public.jr_ad_rewards x
                    where x.user_id = p_uid and x.kind = 'jeepunlock' and x.ref = j.id and x.claimed_at is not null)) order by j.id)
                  from public.jr_catalog_jeepneys j where j.premium), '[]'::jsonb));
end $$;

revoke all on function public.jr_claim_ad_reward(text) from public, anon;
grant execute on function public.jr_claim_ad_reward(text) to authenticated;

create or replace function public.jr_buy_jeepney(p_id text) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); price int; c int;
begin
  perform jr_private.ensure_profile(uid);
  select j.price into price from public.jr_catalog_jeepneys j where j.id = p_id;
  if not found then return jsonb_build_object('ok', false, 'reason', 'unknown_item', 'snapshot', jr_private.snapshot(uid)); end if;
  -- premium e-jeepneys are never sold for coins (3 ads or No Ads)
  if exists (select 1 from public.jr_catalog_jeepneys j where j.id = p_id and j.premium) then
    return jsonb_build_object('ok', false, 'reason', 'premium', 'snapshot', jr_private.snapshot(uid)); end if;
  if exists (select 1 from public.jr_inventory where user_id = uid and item_kind = 'jeepney' and item_id = p_id) then
    return jsonb_build_object('ok', false, 'reason', 'owned', 'snapshot', jr_private.snapshot(uid)); end if;
  select coins into c from public.jr_profiles where user_id = uid for update;
  if c < price then return jsonb_build_object('ok', false, 'reason', 'coins', 'snapshot', jr_private.snapshot(uid)); end if;
  update public.jr_profiles set coins = coins - price, updated_at = now() where user_id = uid;
  insert into public.jr_inventory (user_id, item_kind, item_id, level) values (uid, 'jeepney', p_id, 1);
  insert into public.jr_transactions (user_id, kind, amount, ref) values (uid, 'buy_jeepney', -price, p_id);
  return jsonb_build_object('ok', true, 'snapshot', jr_private.snapshot(uid));
end $$;

revoke all on function public.jr_buy_jeepney(text) from public, anon;
grant execute on function public.jr_buy_jeepney(text) to authenticated;

-- the one-time import of offline progress never brings premium e-jeepneys along
create or replace function public.jr_import_legacy(p_data jsonb) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); p public.jr_profiles; j text; k int; lvl int;
begin
  perform jr_private.ensure_profile(uid);
  select * into p from public.jr_profiles where user_id = uid for update;
  if p.legacy_imported or p.runs > 0 then return jsonb_build_object('ok', false, 'reason', 'already_has_progress', 'snapshot', jr_private.snapshot(uid)); end if;
  update public.jr_profiles set
    coins = least(greatest(coalesce((p_data->>'coins')::int, 0), 0), 20000),
    xp = least(greatest(coalesce((p_data->>'xp')::int, 0), 0), 200000),
    best_score = least(greatest(coalesce((p_data->>'best_score')::int, 0), 0), 2000000),
    best_distance = least(greatest(coalesce((p_data->>'best_distance')::real, 0), 0), 200000),
    legacy_imported = true, updated_at = now()
  where user_id = uid;
  for j in select jsonb_array_elements_text(coalesce(p_data->'owned', '[]'::jsonb)) loop
    if exists (select 1 from public.jr_catalog_jeepneys where id = j and not premium) then -- premium e-jeepneys come only from ads / No Ads
      insert into public.jr_inventory (user_id, item_kind, item_id, level) values (uid, 'jeepney', j, 1) on conflict do nothing;
    end if;
  end loop;
  k := 0;
  for lvl in select coalesce(x::int, 0) from jsonb_array_elements_text(coalesce(p_data->'upgrades', '[]'::jsonb)) x loop
    if k < (select count(distinct kind) from public.jr_catalog_upgrades) and lvl > 0 then
      insert into public.jr_inventory (user_id, item_kind, item_id, level) values (uid, 'upgrade', k::text, least(lvl, jr_private.const('max_upgrade_level')::int))
      on conflict (user_id, item_kind, item_id) do update set level = excluded.level;
    end if;
    k := k + 1;
  end loop;
  -- note: imported progress never reaches the leaderboards (a local save can be edited);
  -- only runs uploaded and checked by jr_submit_run are ranked.
  insert into public.jr_transactions (user_id, kind, amount, ref) values (uid, 'legacy_import', least(greatest(coalesce((p_data->>'coins')::int, 0), 0), 20000), null);
  return jsonb_build_object('ok', true, 'snapshot', jr_private.snapshot(uid));
end $$;

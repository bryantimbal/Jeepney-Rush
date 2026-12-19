-- Career grace rule for the longer shifts (Dec 2026 spacing update).
-- Shifts became ~35% longer. Players still on the previous app finish a shift at the OLD length,
-- so for a transition period the terminal counts at either length (whichever is shorter).
-- The old lengths were valid before, so nothing new can be exploited.
-- To end the grace period later (once most players have updated), run:
--   update jr_private.career_legacy_length set length = 1000000;
-- (the current, longer length then always wins; the rows stay so re-running this file never re-opens the grace)
-- Safe to re-run.

create table if not exists jr_private.career_legacy_length (
  shift_id text primary key,
  length int not null
);
alter table jr_private.career_legacy_length enable row level security; -- no policies: only server functions read it
revoke all on jr_private.career_legacy_length from public, anon, authenticated;

-- only seeds an empty table, so ending the grace period sticks when migrations re-run
insert into jr_private.career_legacy_length (shift_id, length)
select v.shift_id, v.length
from (values
  ('c1s1', 800), ('c1s2', 1000), ('c1s3', 1200), ('c1s4', 1400),
  ('c2s1', 1300), ('c2s2', 1500), ('c2s3', 1700), ('c2s4', 1900),
  ('c3s1', 2000), ('c3s2', 2100), ('c3s3', 2400), ('c3s4', 2600),
  ('c4s1', 2600), ('c4s2', 2800), ('c4s3', 3000), ('c4s4', 3200),
  ('c5s1', 3000), ('c5s2', 3300), ('c5s3', 3600), ('c5s4', 4000)
) as v(shift_id, length)
where not exists (select 1 from jr_private.career_legacy_length);

-- metres a run must reach to count as arriving at the terminal: the shorter of the current and the legacy length
create or replace function jr_private.career_terminal_length(s public.jr_catalog_career) returns int
language sql stable security definer set search_path = public, jr_private as $$
  select least(s.length, coalesce((select l.length from jr_private.career_legacy_length l where l.shift_id = s.id), s.length));
$$;
revoke all on function jr_private.career_terminal_length(public.jr_catalog_career) from public, anon, authenticated;

create or replace function jr_private.career_apply(p_uid uuid, r jsonb) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare
  s public.jr_catalog_career; prev public.jr_catalog_career;
  old_mask int; m int := 0; new_mask int; val int; met boolean;
  star_coins int := 0; rank_before int; rank_after int; rank_coins int := 0; rank_gems int := 0;
  fares int := coalesce((r->>'fares')::int, 0); gas int := coalesce((r->>'gas')::int, 0); paid int;
begin
  select * into s from public.jr_catalog_career where id = coalesce(r->>'career', '');
  if not found then return jsonb_build_object('shift', ''); end if;
  -- unlocked? the license for this chapter, and a star on the shift before it in the same chapter
  if jr_private.career_rank_for(jr_private.career_stars(p_uid)) < s.chapter then
    return jsonb_build_object('shift', s.id, 'mask', 0, 'new_mask', 0, 'locked', true);
  end if;
  select * into prev from public.jr_catalog_career where idx = s.idx - 1 and chapter = s.chapter;
  if found and coalesce((select c.mask from public.jr_career c where c.user_id = p_uid and c.shift_id = prev.id), 0) = 0 then
    return jsonb_build_object('shift', s.id, 'mask', 0, 'new_mask', 0, 'locked', true);
  end if;

  -- grace rule: the terminal counts at the old (shorter) length too, for players on the previous app
  if (r->>'env')::int = s.env and (r->>'distance')::real >= jr_private.career_terminal_length(s) - 0.5 then
    m := 1;
    if fares >= s.boundary then m := m | 2; end if; -- the boundary is collected in FARES, not road coins
    val := case s.goal
      when 'Deliveries' then (r->>'deliveries')::int
      when 'MaxHits' then coalesce((r->>'hits')::int, 0)
      when 'NearMisses' then coalesce((r->>'near_misses')::int, 0)
      when 'Overtakes' then coalesce((r->>'overtakes')::int, 0)
      when 'Streak' then coalesce((r->>'best_streak')::int, 0)
      when 'CleanDistance' then trunc(coalesce((r->>'clean_distance')::real, 0))::int
      when 'Passengers' then (r->>'passengers')::int
      else (r->>'smooth_humps')::int end;
    met := case when s.goal = 'MaxHits' then val <= s.target else val >= s.target end;
    if met then m := m | 4; end if;
  end if;

  -- the operator takes the boundary out of the fares left after the diesel (no debt: never more than the run's coins)
  paid := greatest(0, least(s.boundary, fares - gas, (r->>'coins')::int));
  if paid > 0 then
    update public.jr_profiles set coins = greatest(0, coins - paid) where user_id = p_uid;
    insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (p_uid, 'boundary', -paid, s.id, 'coins');
  end if;

  select coalesce(c.mask, 0) into old_mask from public.jr_career c where c.user_id = p_uid and c.shift_id = s.id;
  old_mask := coalesce(old_mask, 0);
  new_mask := m & ~old_mask;
  if m <> 0 then
    insert into public.jr_career (user_id, shift_id, mask) values (p_uid, s.id, m)
    on conflict (user_id, shift_id) do update set mask = public.jr_career.mask | excluded.mask, updated_at = now();
  end if;
  star_coins := ((new_mask & 1) + ((new_mask >> 1) & 1) + ((new_mask >> 2) & 1))
                * (jr_private.const('career_star_base')::int + jr_private.const('career_star_per_chapter')::int * s.chapter);
  if star_coins > 0 then
    update public.jr_profiles set coins = coins + star_coins where user_id = p_uid;
    insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (p_uid, 'career_star', star_coins, s.id, 'coins');
  end if;

  select career_rank into rank_before from public.jr_profiles where user_id = p_uid;
  rank_after := jr_private.career_rank_for(jr_private.career_stars(p_uid));
  if rank_after > rank_before then
    select coalesce(sum(coins), 0), coalesce(sum(gems), 0) into rank_coins, rank_gems
      from public.jr_catalog_licenses where rank > rank_before and rank <= rank_after;
    update public.jr_profiles set career_rank = rank_after, coins = coins + rank_coins, gems = gems + rank_gems where user_id = p_uid;
    if rank_coins > 0 then insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (p_uid, 'career_license', rank_coins, rank_after::text, 'coins'); end if;
    if rank_gems > 0 then insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (p_uid, 'career_license', rank_gems, rank_after::text, 'gems'); end if;
  end if;
  return jsonb_build_object('shift', s.id, 'mask', m, 'new_mask', new_mask, 'star_coins', star_coins,
    'fares', fares, 'gas', gas, 'boundary_paid', paid,
    'new_rank', case when rank_after > rank_before then rank_after else -1 end, 'rank_coins', rank_coins, 'rank_gems', rank_gems);
end $$;

revoke all on function jr_private.career_apply(uuid, jsonb) from public, anon, authenticated;

-- Barangay board rows carry the barangay's join code, so a player can tap a barangay on the
-- weekly board and join it (jr_barangay_join still enforces one barangay each, the 3-day switch
-- cooldown and the 200-member cap). Codes were already meant to be shared (I-INVITE).
create or replace function public.jr_barangay_board(p_limit int default 50) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); wk int := jr_private.week_key(jr_private.ph_date()); lim int := least(greatest(coalesce(p_limit, 50), 1), 100);
  mine uuid; rows jsonb; me jsonb; champ jsonb;
begin
  perform jr_private.ensure_profile(uid);
  select barangay_id into mine from public.jr_barangay_members where user_id = uid;
  with t as (select x.*, rank() over (order by x.score desc, b.created_at) as r, b.name, b.city, b.code
             from jr_private.barangay_scores(wk) x join public.jr_barangays b on b.id = x.barangay_id)
  select coalesce(jsonb_agg(jsonb_build_object('rank', t.r, 'name', t.name, 'city', t.city, 'code', t.code, 'score', t.score, 'members', t.members, 'is_mine', t.barangay_id = mine) order by t.r) filter (where t.r <= lim), '[]'::jsonb),
         (array_agg(jsonb_build_object('rank', t.r, 'name', t.name, 'city', t.city, 'code', t.code, 'score', t.score, 'members', t.members, 'is_mine', true)) filter (where t.barangay_id = mine))[1]
    into rows, me from t;
  select jsonb_build_object('name', b.name, 'city', b.city, 'score', x.score) into champ
    from jr_private.barangay_scores(wk - 1) x join public.jr_barangays b on b.id = x.barangay_id
    where x.score > 0 order by x.score desc, b.created_at limit 1;
  return jsonb_build_object('rows', rows, 'me', me, 'champion', champ);
end $$;

revoke all on function public.jr_barangay_board(int) from public, anon;
grant execute on function public.jr_barangay_board(int) to authenticated;

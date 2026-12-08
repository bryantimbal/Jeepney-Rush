-- Guided first ride (C# Logic/Walkthrough.cs): finishing or skipping it pays 200 coins, once per account.

create table if not exists public.jr_walkthrough (
  user_id uuid primary key references public.jr_profiles (user_id) on delete cascade,
  skipped boolean not null default false,
  claimed_at timestamptz not null default now());
alter table public.jr_walkthrough enable row level security;
revoke all on public.jr_walkthrough from anon, authenticated;

create or replace function public.jr_walkthrough_claim(p_skipped boolean default false) returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare uid uuid := auth.uid(); n int;
begin
  if uid is null then return jsonb_build_object('ok', false, 'reason', 'not_signed_in'); end if;
  perform jr_private.ensure_profile(uid);
  insert into public.jr_walkthrough (user_id, skipped) values (uid, coalesce(p_skipped, false)) on conflict do nothing;
  get diagnostics n = row_count;
  if n = 0 then return jsonb_build_object('ok', false, 'reason', 'already_claimed', 'snapshot', jr_private.snapshot(uid)); end if;
  update public.jr_profiles set coins = coins + 200, updated_at = now() where user_id = uid;
  insert into public.jr_transactions (user_id, kind, amount, ref, currency) values (uid, 'walkthrough', 200, case when p_skipped then 'skip' else 'done' end, 'coins');
  return jsonb_build_object('ok', true, 'reward', 200, 'snapshot', jr_private.snapshot(uid));
end $$;

revoke all on function public.jr_walkthrough_claim(boolean) from public, anon;
grant execute on function public.jr_walkthrough_claim(boolean) to authenticated;

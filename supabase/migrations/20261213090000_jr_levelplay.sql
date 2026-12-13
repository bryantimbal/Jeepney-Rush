-- Unity LevelPlay (Unity Ads) rewarded-ad server-to-server callbacks (Edge Function levelplay-ssv).
-- LevelPlay signs only timestamp + event id + user id + rewards, so each event id is accepted ONCE:
-- a callback replayed with changed custom parameters is ignored.

create table if not exists public.jr_levelplay_events (
  event_id text primary key,            -- no user id kept here (account deletion has nothing to clean up)
  nonce text,
  created_at timestamptz not null default now());
alter table public.jr_levelplay_events enable row level security;
revoke all on public.jr_levelplay_events from anon, authenticated;

create or replace function public.jr_srv_record_levelplay_reward(p_event text, p_user uuid, p_nonce text, p_kind text, p_ref text)
returns jsonb
language plpgsql security definer set search_path = public, jr_private as $$
declare n int;
begin
  if coalesce(p_event, '') = '' then return jsonb_build_object('ok', false, 'reason', 'bad_request'); end if;
  insert into public.jr_levelplay_events (event_id, nonce) values (p_event, p_nonce) on conflict do nothing;
  get diagnostics n = row_count;
  if n = 0 then return jsonb_build_object('ok', true, 'duplicate', true); end if;   -- LevelPlay retries: already handled
  return public.jr_srv_record_ad_reward(p_user, p_nonce, p_kind, p_ref, false);
end $$;

revoke all on function public.jr_srv_record_levelplay_reward(text, uuid, text, text, text) from public, anon, authenticated;
grant execute on function public.jr_srv_record_levelplay_reward(text, uuid, text, text, text) to service_role;

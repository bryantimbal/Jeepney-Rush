-- Bicol ashfall: ABO SURVIVOR (+500 per ash bank) raises the score bound; the count is capped by distance.
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
do $$ declare base jsonb; c jsonb; plain int; begin
  base := jsonb_build_object('run_id', 'x', 'duration', 300, 'distance', 3000, 'coins', 0, 'score', 999999999,
    'passengers', 0, 'deliveries', 0, 'power_ups', 0, 'smooth_humps', 0, 'refuels', 0);
  plain := trunc(3000 * 1.5)::int + trunc(150 * (3000 / 300.0 + 1))::int + 1000;
  c := jr_private.run_clamp(base);
  assert (c->>'score')::int = plain and (c->>'ash_survived')::int = 0, 'unchanged without the field: ' || c::text;
  c := jr_private.run_clamp(base || '{"ash_survived": 1}');
  assert (c->>'score')::int = plain + 500, 'one survivor bonus allowed: ' || c::text;
  c := jr_private.run_clamp(base || '{"ash_survived": 50}');
  assert (c->>'ash_survived')::int = 1 and (c->>'score')::int = plain + 500, 'capped at one per 1,700 m: ' || c::text;
  c := jr_private.run_clamp(base || '{"ash_survived": -3}');
  assert (c->>'ash_survived')::int = 0 and (c->>'score')::int = plain, 'negative counts as none: ' || c::text;
  raise notice 'ok  ash survivor: score bound includes ABO SURVIVOR, count capped by distance';
end $$;

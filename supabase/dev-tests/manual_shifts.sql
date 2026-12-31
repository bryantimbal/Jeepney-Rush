-- Manual transmission: SAKTONG KAMBYO (+50 per perfect upshift) raises the score bound; the count is capped by distance.
\set ON_ERROR_STOP on
\pset tuples_only on
\pset format unaligned
do $$ declare base jsonb; c jsonb; plain int; begin
  base := jsonb_build_object('run_id', 'x', 'duration', 300, 'distance', 3000, 'coins', 0, 'score', 999999999,
    'passengers', 0, 'deliveries', 0, 'power_ups', 0, 'smooth_humps', 0, 'refuels', 0);
  plain := trunc(3000 * 1.5)::int + trunc(150 * (3000 / 300.0 + 1))::int + 1000;
  c := jr_private.run_clamp(base);
  assert (c->>'score')::int = plain and (c->>'perfect_shifts')::int = 0, 'unchanged without the field: ' || c::text;
  c := jr_private.run_clamp(base || '{"perfect_shifts": 10}');
  assert (c->>'score')::int = plain + 500, 'ten perfect shifts allowed: ' || c::text;
  c := jr_private.run_clamp(base || '{"perfect_shifts": 9999}');
  assert (c->>'perfect_shifts')::int = 54 and (c->>'score')::int = plain + 54 * 50, 'capped at one per 60 m + 4: ' || c::text;
  c := jr_private.run_clamp(base || '{"perfect_shifts": -3}');
  assert (c->>'perfect_shifts')::int = 0 and (c->>'score')::int = plain, 'negative counts as none: ' || c::text;
  c := jr_private.run_clamp(base || '{"perfect_shifts": 2, "ash_survived": 1}');
  assert (c->>'score')::int = plain + 100 + 500, 'adds up with ABO SURVIVOR: ' || c::text;
  raise notice 'ok  manual shifts: score bound includes SAKTONG KAMBYO, count capped by distance';
end $$;

-- Manual transmission (classic jeepneys): the run score bound allows the SAKTONG KAMBYO bonus, mirroring C#
-- RunBounds.MaxScore(..., perfectShifts) with ManualRules.PerfectShiftScore / MaxPerfectShifts. Runs without
-- the field clamp exactly as before.

create or replace function jr_private.run_clamp(r jsonb) returns jsonb
language plpgsql immutable as $$
declare
  d real := (r->>'distance')::real;
  pas int := least(coalesce((r->>'passengers')::int, 0), trunc((d / 200::real + 2::real) * 15::real)::int);
  del int := least(coalesce((r->>'deliveries')::int, 0), pas);
  pu int := least(coalesce((r->>'power_ups')::int, 0), trunc(d / 250::real)::int + 3);
  hu int := least(coalesce((r->>'smooth_humps')::int, 0), trunc(d / 150::real)::int + 2);
  rf int := least(coalesce((r->>'refuels')::int, 0), trunc(d / 700::real)::int + 1);
  co int := least(coalesce((r->>'coins')::int, 0), trunc(d * 1.0::real)::int + del * 42 + 50);
  ot int := least(greatest(coalesce((r->>'overtakes')::int, 0), 0), trunc(d / 6::real)::int + 5);
  nm int := least(greatest(coalesce((r->>'near_misses')::int, 0), 0), trunc(d / 10::real)::int + 5);
  -- Bicol ashfall: "ABO SURVIVOR" (+500 per ash bank cleared without a hit), at most one per 1,700 m
  ash int := least(greatest(coalesce((r->>'ash_survived')::int, 0), 0), greatest(0, trunc(d / 1700::real)::int));
  -- manual transmission: "SAKTONG KAMBYO!" (+50 per perfect upshift), at most one per 60 m + 4
  pfs int := least(greatest(coalesce((r->>'perfect_shifts')::int, 0), 0), trunc(greatest(d, 0::real) / 60::real)::int + 4);
  sc int := least(coalesce((r->>'score')::int, 0),
                  least(2147483647::bigint, trunc(d * 1.5::real)::bigint + co * 10 + pas * 50 + del * 600 + hu * 50 + trunc(150::real * (d / 300::real + 1::real))::bigint + 1000
                        + nm::bigint * 150 * 5 * 2 + ot::bigint * 40 * 5 * 2 + ash::bigint * 500 + pfs::bigint * 50)::int);
begin
  return r || jsonb_build_object('passengers', pas, 'deliveries', del, 'power_ups', pu, 'smooth_humps', hu, 'refuels', rf, 'coins', co, 'score', sc, 'overtakes', ot, 'near_misses', nm, 'ash_survived', ash, 'perfect_shifts', pfs,
    -- passenger personalities (C# RunBounds.Clamp): tips ≤ 25 per delivery, the counts ≤ deliveries
    'tips', greatest(0, least(coalesce((r->>'tips')::int, 0), del * 25)),
    'dodgers_caught', greatest(0, least(coalesce((r->>'dodgers_caught')::int, 0), del)),
    'smooth_lolas', greatest(0, least(coalesce((r->>'smooth_lolas')::int, 0), del)),
    'on_time', greatest(0, least(coalesce((r->>'on_time')::int, 0), del)),
    -- money (C# RunBounds.Clamp): diesel ≤ 60 per refuel; fares ≤ coins + diesel (coins are after the diesel)
    'gas', greatest(0, least(coalesce((r->>'gas')::int, 0), rf * 60)),
    'fares', greatest(0, least(coalesce((r->>'fares')::int, 0), co + greatest(0, least(coalesce((r->>'gas')::int, 0), rf * 60)))));
end $$;

# Home screen, road markings, PARA assist and radio update

## PARA assist (`StopRules.AssistDecel`, `GameplaySession`)

If the jeepney is touching a Sakayan box (or the gas pad) and BRAKE is held, it brakes just hard enough for the front bumper to stop before the box's far line:

> decel = max(normal brakes, v² / 2d)

If the front bumper is already at the line, the jeepney stops at once.

When the box is roomy, normal braking is unchanged.

**Very hard stops** are anything above 1.6× the normal brakes. They:
- make the brakes squeal
- shake the camera a little
- make the riders shout "DAHAN-DAHAN PO!"
- cost ★0.05, only with riders aboard

While on a box, the BRAKE button turns yellow, reads **PARA!**, and pulses (no pulse with Reduce motion).

## Markings

- **Root cause of the fading:** `RoadBender` bends each roadside object rigidly. A flat 16 m box sank under the road on hills and drifted on bends.
- **Fix:** `RoadDecal` moves every vertex onto the bent road after `RoadBender` runs. The paint is built in 1 m rows.
- **Sakayan texture:**
  - 50% fill
  - solid border
  - SAKAYAN and PARA words
  - red-white HINTO line at the far end
- **Self-lit additions:** road studs along both edges, and three chevrons before the box.
- **Gas pad:** its paint is now a separate road-following mesh (`PropBuilder.GasPad`).
- **Texture filtering:** road-paint textures use trilinear and anisotropic filtering, with ASTC 4x4 compression.

## Home screen (`UIManager.Home.cs`, `Logic/HomeScreen.cs`)

**Look**
- Banderitas over the street.
- A turning sunburst behind the logo.
- The street lighting follows Philippine time: morning, day, golden hour (from 15:30) and night (from 19:00).

**Route and jeepney**
- Route signboard such as "QUIAPO · DIVISORIA". Tap it to change the route.
- A barker speech bubble calls riders, with lines that change by time of day.
- ◀ ▶ jeepney picker. It cycles through the jeepneys you own.

**Buttons**
- The **BIYAHE NA!** play button has a chrome trim and a subtitle: route · jeep · best.
- Three feature cards:
  - CAREER (stars)
  - MODES (a NEW badge until you open it that day)
  - GARAGE (jeepneys owned)
- A dock with SHOP, MISSIONS (with its dot), RANKINGS, ROUTES, ACCOUNT and SETTINGS.

**Info**
- The login streak shows as a chip.
- A BALITA news ticker covers: today's daily-challenge route, unclaimed missions, streak, best, the Christmas event, the new radio, and tips.

**Accessibility:** Reduce motion stops the bunting, sunburst, PLAY breathing and ticker scrolling. The ticker then changes one line every 6 s.

## Radio

- **KATUTUBO FM 88.8:** folk remixes. See `MUSIC_LICENSES.md`.
- **SARILING TUGTOG:** the game music is off and other music apps keep playing. It is also in Settings.

## Longer stop and gas spacing + SAKAYAN countdown

- Passenger stops: 300–420 m apart (was 220–320). Mountain ×1.5 (was ×1.75), so ~450–630 m there.
- Gas stations: 1400–1900 m apart (was 900–1300). The first one still comes at ~650–800 m.
- Tank lasts longer: `fuelPerMetre` 0.031 (was 0.045), so a full tank ≈ 3.2 km. Gas station costs are unchanged.
- The first-ride walkthrough keeps the old 220–320 m stop spacing so each lesson comes quickly.
- Career shift lengths +35% (rounded to 100 m) so each shift has about the same number of stops, fares and boundary.
- Passenger/delivery mission targets ~20% lower (daily 6–16 / 4–12, weekly 100–240 / 60–160).
- HUD: a yellow "SAKAYAN 180 m" line under the gas gauge counts down to the next stop (hidden inside the zone, once past, or beyond 999 m). The "GAS STATION … m" line was already there.
- Fares unchanged (flat 5 coins, student ×0.8).

### Release order
1. In the Supabase SQL editor, run these FIRST, in this order:
   - `supabase/migrations/20261219192148_jr_catalog.sql` (new career lengths and mission pools)
   - `supabase/migrations/20261219193000_jr_career_grace.sql` (grace rule: players still on the previous app finish career shifts at the old, shorter length and still get their stars)
2. Then build and release the client.

To end the grace period later (once most players have updated), run in the SQL editor:
`update jr_private.career_legacy_length set length = 1000000;`
Optionally raise `min_code` in `jr_app_release` at the same time so the remaining old apps are asked to update.

Your local `Resources/GameBalance.asset` upgrades itself (balance v5) if it still has the old default spacing/fuel values; values you changed by hand are left alone.
Daily ghosts recorded before the update may not line up with the new road on release day.

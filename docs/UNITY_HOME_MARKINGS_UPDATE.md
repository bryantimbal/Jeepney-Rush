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

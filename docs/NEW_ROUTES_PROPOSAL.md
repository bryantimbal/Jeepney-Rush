# Proposed routes: Samar–Leyte and Davao City, plus Bisaya passenger lines

Status: built in v1.8.0 (premium routes: distance + 3 ads or No Ads). Device testing pending. The bridge stop is a warning only (no rating hit), so traffic that blocks you never costs rating.
Mockups: `scripts/store-assets/mockups/new-routes.mjs`. Boards: `BOARD=samar` / `BOARD=davao python3 scripts/store-assets/mockups/manual-board.py`.

House rules that apply to everything below:
- Steering is never changed (Wheel, Buttons, Tilt). Hazards and events affect speed, braking, visuals and rating only.
- Each route gets its own terminal intro, the same way the current 13 routes do.

## 1. Samar–Leyte: San Juanico

A Tacloban-to-Samar run across the San Juanico Bridge (2.16 km), the longest bridge in the Philippines.

| Section | What happens |
|---|---|
| Tacloban | City streets and the terminal. Normal stops. |
| Bridge approach | A sign: SAN JUANICO BRIDGE, no overtaking. The road narrows to one lane each way. |
| The bridge | About 2 km, with an S-curve. Concrete spans on tall piers, then the steel arch truss over the main span. No stops on the span. Crossing without a bump gives a bonus and raises your rating. |
| Wind on the arch | An occasional sea gust lowers the top speed for a few seconds. Steering is not affected. |
| Samar side | A two-way coastal road through coconut groves. PABILI stalls sell binagol, moron, banig and tinapa, plus a WELCOME TO SAMAR sign. |

The bridge isn't built from flat 40 m chunks. It needs its own long deck model, piers and truss, plus a curved-road section like Baguio's bends. The sunset crossing would be a career shift and an Album photo spot.

## 2. Davao City

The big city of Mindanao, under Mount Apo.

| Feature | What happens |
|---|---|
| Speed-limit zones | Davao is known for strict speed limits. Signs show the limit, and an enforcer with a speed gun stands at the zone. Over the limit: a fine and a lower rating. Braking down to the limit in time earns a small bonus. |
| Fruit capital | Fruit stands sell durian, pomelo, mangosteen, lanzones and marang. PABILI: durian for a passenger. NO DURIAN INSIDE signs trigger a rating check. |
| Kadayawan | An August festival event (like Fiesta Mode). Street dancers and a flower float take up the road. Follow slowly to earn a patience bonus. |
| People's Park | The durian-shaped dome and the I-love-Davao letters. A landmark stop and an Album photo spot. |
| Skyline | Mount Apo is always in the distance. The existing Davao livery fits this route. |

## 3. Bisaya passenger lines (plan, not built)

### What the riders speak
- **Cebu**: Cebuano (Sinugbuanong Binisaya).
- **Davao City**: Davao Bisaya, which is Cebuano mixed with Tagalog words. People really talk this way in Davao.
- **Samar–Leyte**: Tacloban and Samar mostly speak **Waray-Waray**, not Cebuano. Waray is a Bisayan language too, but its words differ (*diri* "here", *la* "only", *ak* "I", *maupay* "good", *alayon* "please"). Western and southern Leyte (Ormoc, Maasin) speak Cebuano. **Decision:** this route uses Waray, with a small share of Cebuano lines for riders from Ormoc.

### How it would work
- Each route gets a dialect: `Tagalog` (default), `Cebuano`, `DavaoBisaya` or `Waray`.
- `Lines.Pick(pool, rng)` becomes route-aware. For a Bisaya route it picks from the matching dialect pool about 70% of the time and from the Tagalog pool otherwise, because riders are mixed and most players read Tagalog. If a pool has no dialect version yet, it falls back to Tagalog, so nothing ever shows blank.
- Bubbles in scope: boarding and paying, alighting (Cebu's *"Lugar lang!"* instead of *"Para po!"*), bumps, humps, late braking, smooth driving, flooding, traffic, late-for-work and going-home lines, panic and jump-off, barker calls, and honk replies.
- Out of scope for the first pass: radio DJ lines, the HUD and the menus. The menus stay in English and Filipino.
- Every line stays uppercase and short so it fits the current bubble. Only letters the bubble font already draws are used (no ñ needed).

### Sample lines (to be checked by native speakers)
| Moment | Cebuano (Cebu) | Davao Bisaya | Waray (Tacloban/Samar) |
|---|---|---|---|
| Boarding | BAYAD, PALIHUG! | BAYAD, KUYA! | BAYAD, ALAYON! |
| Alighting | LUGAR LANG! | LUGAR LANG, KUYA! | DIRI LA, MANOY! |
| Bump | AGAY! HINAY-HINAY LANG! | AGAY! AYAW KUSOG, BAI! | AGUY! HINAY-HINAY LA! |
| Smooth | NINDOT KAAYO MAG-DRIVE! | LAMI KAAYO ANG BIYAHE! | MAUPAY NGA BIYAHE! |
| Going home | GIGUTOM NA KO! | KAPOY NA KAAYO KO! | GUTOM NA AK! |
| Traffic | TRAFFIC KAAYO! | GRABE KAAYO ANG TRAFFIC! | GRABE AN TRAFFIC! |

### Before shipping
- Native Cebuano, Davaoeño and Waray speakers check every line for meaning, tone and spelling. This is the main risk: a wrong or rude line is worse than a Tagalog one.
- About 8–12 lines per pool per dialect, roughly 300–400 lines in all.
- Tests: every Bisaya pool falls back cleanly, every line fits the bubble width, and every character is one the font draws.
- Optional setting: *Rider dialect: Local / Tagalog only*.

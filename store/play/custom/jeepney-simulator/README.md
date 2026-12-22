# Custom store listing – "jeepney simulator philippines"

Play Console flagged this search term: lots of traffic, but 11 % conversion vs 15 % average.
People searching "simulator" want to *drive a jeepney like a real driver*, so this listing leads
with the driver's seat view, picking up passengers and collecting fares, and the real routes. The
main listing leads with arcade dodging and pick-ups.

## Files
| Play Console field | File |
|---|---|
| App name (30) | `name.txt` – Jeepney Rush: PH Jeepney Sim (28) |
| Short description (80) | `short.txt` (78) |
| Full description (4000) | `full.txt` (~2,500) |
| App icon | same as main listing: `../../icon-512.png` |
| Feature graphic | `feature-graphic-1024x500.png` (tagline "Jeepney Driving Simulator PH") |
| Phone screenshots | `phone/01…08` (1080×1920) |
| 7-inch tablet | `tablet-7in/01…08` |
| 10-inch tablet | `tablet-10in/01…08` |

Screenshot order: 01 driver's seat · 02 pick up & fares · 03 real PH routes (EDSA) · 04 Baguio hairpins ·
05 night & typhoons · 06 refuel / charge · 07 two-lane overtaking · 08 20 jeepneys & licenses.

## Set it up
1. Play Console ▸ Jeepney Rush ▸ **Grow users ▸ Store presence ▸ Custom store listings ▸ Create listing**
   (or click **Create listing** on the "jeepney simulator philippines" recommendation itself; that pre-fills the targeting).
2. Listing name (internal): `Jeepney simulator search`.
3. Audience: **Search keywords** → `jeepney simulator philippines` (also add `jeepney simulator` and `jeepney driving` if the list offers them).
4. Paste `name.txt`, `short.txt`, `full.txt`; upload the icon, feature graphic and the three screenshot sets in number order.
5. Save → send for review. Check the term's conversion in **Store analysis / Store listing conversion** after 2–4 weeks.

## Regenerate
```
node scripts/store-assets/render.mjs                       # raw renders (if missing)
python3 scripts/store-assets/compose.py --listing simulator
```
Captions and order live in `LISTINGS['simulator']` in `scripts/store-assets/compose.py`.

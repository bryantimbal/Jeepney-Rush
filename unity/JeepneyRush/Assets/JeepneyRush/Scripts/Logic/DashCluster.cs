using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>Which dashboard the driver's view shows.</summary>
    public enum DashKind
    {
        /// <summary>Classic diesel jeepneys: the old round needle speedometer.</summary>
        Needle,
        /// <summary>E-jeepneys: digital cluster (battery ring, power / regen, P R N D) and a centre screen.</summary>
        Electric,
        /// <summary>Modern diesel PUVs: digital cluster (rpm arc, gear, fuel) and a centre screen.</summary>
        Diesel,
    }

    /// <summary>
    /// One live element of a digital dashboard face: a row of digits or one frame of an atlas
    /// (rings, bars, P R N D). Positions are in pixels of the face texture (x right as the driver
    /// sees it, y down), the same numbers scripts/unity-textures.mjs draws the face with.
    /// </summary>
    public sealed class DashSlot
    {
        public string Id;
        public float X, Y, W, H;
        /// <summary>Digits in the row (0 = an atlas frame).</summary>
        public int Digits;
        /// <summary>Atlas texture (frames left-to-right, top-to-bottom).</summary>
        public string Atlas;
        public int Cols = 1, Rows = 1;
        /// <summary>Material key of digit i (or of the frame when Digits = 0). Its own material, so its offset / tint are its own.</summary>
        public string Key(int i = 0) => "utexa:" + Atlas + "#" + Id + (Digits > 0 ? i.ToString() : "");
    }

    /// <summary>Everything the dashboard shows, filled in by the session every frame.</summary>
    public struct DashReadout
    {
        /// <summary>Road speed (m/s) and the same in km/h.</summary>
        public float Speed, Kmh;
        /// <summary>Battery / tank 0..1.</summary>
        public float Energy;
        public float RangeKm;
        /// <summary>Motor power in kW (negative = regen braking).</summary>
        public float PowerKw;
        public float Rpm;
        public int Gear;
        public bool Reverse, Parked;
        public float OdoKm, TripKm;
        public int Riders, Seats;
        /// <summary>Metres to the next charging bay / gas station and the next stop (negative = none ahead).</summary>
        public float StationM, StopM;
        /// <summary>Game clock, hours 0..24.</summary>
        public float Hour;
    }

    /// <summary>
    /// Digital dashboards for the e-jeepneys and the modern PUVs (engine-free: layout, frames, colours).
    /// The cluster sits behind the steering wheel where the classic needle gauge is; the centre screen
    /// hangs from the roof left of the mirror. Classic jeepneys keep the round gauge.
    /// </summary>
    public static class DashCluster
    {
        public const string Digits = "dash_digits";
        /// <summary>Cells in the digit atlas: 0-9, then blank and a dash.</summary>
        public const int DigitCells = 16, Blank = 10, Dash = 11;
        /// <summary>Frames in each ring / bar atlas (5 × 5): 0 = nothing lit … 24 = all lit.</summary>
        public const int Frames = 25, FrameGrid = 5;
        public const float LowEnergy = 0.25f, CriticalEnergy = 0.10f;
        /// <summary>Power ring / bar full scale (kW).</summary>
        public const float MaxKw = 80f, MaxRegenKw = 40f;

        /// <summary>Face sizes in pixels and metres.</summary>
        public const int FaceW = 1024, FaceH = 416, ScreenW = 512, ScreenH = 320;
        public const float FaceMetres = 0.22f, ScreenMetres = 0.14f;

        public static DashKind For(JeepneyLivery j)
        {
            if (JeepneyPerks.IsElectric(j)) return DashKind.Electric;
            return j != null && j.Style == JeepneyStyle.Modern ? DashKind.Diesel : DashKind.Needle;
        }

        public static string FaceTexture(DashKind k) => k == DashKind.Electric ? "dash_ev_face" : "dash_puv_face";
        public static string ScreenTexture(DashKind k) => k == DashKind.Electric ? "dash_ev_screen" : "dash_puv_screen";

        private static DashSlot D(string id, float x, float y, float w, float h, int digits) => new DashSlot { Id = id, X = x, Y = y, W = w, H = h, Digits = digits, Atlas = Digits, Cols = DigitCells };
        private static DashSlot F(string id, string atlas, float x, float y, float w, float h, int cols = FrameGrid, int rows = FrameGrid) => new DashSlot { Id = id, X = x, Y = y, W = w, H = h, Atlas = atlas, Cols = cols, Rows = rows };

        // ---- cluster faces (1024 × 416). Rings: left 45..305, right 719..979; the centre column between.
        public static readonly DashSlot[] ElectricFace =
        {
            F("ring_l", "dash_ring", 175, 200, 260, 260),        // battery ring
            D("batt", 175, 182, 40, 70, 3),                      // battery %
            D("range", 175, 262, 24, 40, 3),                     // km left
            F("ring_r", "dash_ring", 849, 200, 260, 260),        // motor power ring
            D("kw", 849, 190, 40, 70, 3),
            F("bar", "dash_bar", 512, 34, 380, 30),              // POWER / REGEN bar
            D("speed", 512, 145, 84, 146, 3),
            F("gear", "dash_prnd", 512, 290, 220, 44, 1, 4),     // P R N D
            D("odo", 438, 362, 22, 36, 6),
            D("trip", 642, 362, 22, 36, 4),                      // tenths of a km (the dot is printed)
        };

        public static readonly DashSlot[] DieselFace =
        {
            F("ring_l", "dash_rpm", 175, 200, 260, 260),         // rpm arc with the amber / red zone
            D("gear", 175, 190, 56, 96, 1),
            F("ring_r", "dash_ring", 849, 200, 260, 260),        // fuel ring
            D("fuel", 849, 190, 40, 70, 3),
            F("bar", "dash_temp", 512, 34, 380, 30),             // coolant temperature
            D("speed", 512, 145, 84, 146, 3),
            D("odo", 438, 362, 22, 36, 6),
            D("trip", 642, 362, 22, 36, 4),
        };

        // ---- centre screen (512 × 320)
        public static readonly DashSlot[] Screen =
        {
            D("clock", 430, 34, 22, 36, 4),                      // HH MM (the colon is printed)
            D("stop", 330, 112, 34, 58, 4),                      // metres to the next stop
            D("riders", 168, 200, 30, 50, 2),
            D("seats", 262, 200, 30, 50, 2),
            D("station", 400, 200, 30, 50, 4),                   // metres to the charging bay / gas station
            F("level", "dash_level", 256, 282, 440, 28),         // battery / fuel bar
        };

        public static DashSlot[] FaceSlots(DashKind k) => k == DashKind.Electric ? ElectricFace : DieselFace;

        /// <summary>Atlas cell of a digit row: right-aligned value, leading blanks (or zeros), dashes when unknown.</summary>
        public static void DigitsOf(int value, int[] cells, bool leadingZeros = false, bool unknown = false)
        {
            int n = cells.Length;
            if (unknown || value < 0) { for (int i = 0; i < n; i++) cells[i] = Dash; return; }
            int max = 1; for (int i = 0; i < n; i++) max *= 10;
            if (value >= max) value = max - 1;
            for (int i = n - 1; i >= 0; i--)
            {
                bool lead = value == 0 && i < n - 1;
                cells[i] = lead && !leadingZeros ? Blank : value % 10;
                value /= 10;
            }
        }

        /// <summary>Frame 0..24 for a 0..1 level (rounded, never lit when it is 0).</summary>
        public static int Frame(float level01)
        {
            if (float.IsNaN(level01) || level01 <= 0f) return 0;
            return Math.Max(1, Math.Min(Frames - 1, (int)Math.Round(level01 * (Frames - 1))));
        }

        /// <summary>POWER / REGEN bar: frame 12 is the centre, below = regen (green, left), above = power (blue, right).</summary>
        public static int PowerBarFrame(float kw)
        {
            const int mid = (Frames - 1) / 2;
            if (kw >= 0f) return mid + (int)Math.Round(Math.Min(1f, kw / MaxKw) * mid);
            return mid - (int)Math.Round(Math.Min(1f, -kw / MaxRegenKw) * mid);
        }

        /// <summary>P R N D frame: 0 P, 1 R, 2 N, 3 D.</summary>
        public static int GearFrame(DashReadout r) => r.Reverse ? 1 : r.Parked ? 0 : 3;

        /// <summary>Battery / fuel colour state: 0 normal, 1 low (amber), 2 critical (red).</summary>
        public static int EnergyState(float energy01) => energy01 < CriticalEnergy ? 2 : energy01 < LowEnergy ? 1 : 0;

        public static string EnergyColour(int state, bool battery) => state == 2 ? "#FF3B30" : state == 1 ? "#FFB000" : battery ? "#5CFF7A" : "#4FC3F7";

        /// <summary>Clock cells (HH MM) from game hours.</summary>
        public static void ClockOf(float hour, int[] cells)
        {
            if (float.IsNaN(hour)) hour = 0f;
            hour = ((hour % 24f) + 24f) % 24f;
            int mins = (int)(hour * 60f) % (24 * 60);
            int h = mins / 60, m = mins % 60;
            cells[0] = h / 10; cells[1] = h % 10; cells[2] = m / 10; cells[3] = m % 10;
        }

        /// <summary>
        /// Motor power shown on the e-jeepney cluster (kW, negative = regen): pulling hard on GAS,
        /// a little to hold speed, regen when braking at speed.
        /// </summary>
        public static float PowerKw(float speed, bool gas, bool brake, bool accelerating)
        {
            float v = Math.Abs(speed);
            if (brake && v > 1f) return -Math.Min(MaxRegenKw, 8f + v * 1.4f);
            if (gas) return Math.Min(MaxKw, (accelerating ? 30f : 12f) + v * (accelerating ? 1.8f : 0.6f));
            return v > 0.5f ? 1.5f + v * 0.15f : 0f;
        }

        /// <summary>Range left (km) on the energy left, at the worst case (always on GAS).</summary>
        public static float RangeKm(float fuelLeft, BalanceConfig cfg, float efficiency = 1f)
        {
            if (cfg == null || cfg.fuelPerMetre <= 0f) return 0f;
            return Math.Max(0f, fuelLeft) * Math.Max(0.5f, efficiency) / (cfg.fuelPerMetre * cfg.fuelGasFactor) / 1000f;
        }

        /// <summary>What one slot material shows: texture offset (atlas cell / frame) and tint.</summary>
        public struct Cell
        {
            public string Key;
            public float U, V;
            public string Tint;
        }

        private static readonly int[] _d1 = new int[1], _d2 = new int[2], _d3 = new int[3], _d4 = new int[4], _d6 = new int[6];
        private static int[] Buf(int n) => n == 1 ? _d1 : n == 2 ? _d2 : n == 3 ? _d3 : n == 4 ? _d4 : _d6;

        /// <summary>
        /// The whole dashboard for one readout: every slot's offset and tint (cluster and centre screen).
        /// Reuses its buffers: call from one thread (the main thread) only.
        /// </summary>
        public static void Compute(DashKind kind, DashReadout r, List<Cell> into)
        {
            into.Clear();
            bool battery = kind == DashKind.Electric;
            int state = EnergyState(r.Energy);
            string energyTint = EnergyColour(state, battery), white = "#EAF6FF";
            foreach (var s in FaceSlots(kind)) Slot(s, r, battery, energyTint, white, into);
            foreach (var s in Screen) Slot(s, r, battery, energyTint, white, into);
        }

        private static void Slot(DashSlot s, DashReadout r, bool battery, string energyTint, string white, List<Cell> into)
        {
            if (s.Digits > 0)
            {
                var cells = Buf(s.Digits);
                string tint = white;
                switch (s.Id)
                {
                    case "speed": DigitsOf((int)Math.Round(Math.Max(0f, r.Kmh)), cells); break;
                    case "batt": case "fuel": DigitsOf((int)Math.Round(Clamp01(r.Energy) * 100f), cells); tint = energyTint; break;
                    case "range": DigitsOf((int)Math.Round(Math.Max(0f, r.RangeKm)), cells); tint = energyTint; break;
                    case "kw": DigitsOf((int)Math.Round(Math.Abs(r.PowerKw)), cells); tint = r.PowerKw < -0.5f ? "#5CFF7A" : "#4FC3F7"; break;
                    case "gear": cells[0] = r.Reverse ? Dash : Math.Max(1, Math.Min(5, r.Gear)); tint = "#FFD60A"; break;
                    case "odo": DigitsOf((int)Math.Max(0f, r.OdoKm) % 1000000, cells, true); break;
                    case "trip": DigitsOf((int)(Math.Max(0f, r.TripKm) * 10f) % 10000, cells, true); break;
                    case "clock": ClockOf(r.Hour, cells); break;
                    case "stop": DigitsOf((int)Math.Round(r.StopM), cells, false, r.StopM < 0f); tint = "#FFD60A"; break;
                    case "riders": DigitsOf(Math.Max(0, r.Riders), cells); tint = r.Seats > 0 && r.Riders >= r.Seats ? "#FFB000" : white; break;
                    case "seats": DigitsOf(Math.Max(0, r.Seats), cells); break;
                    case "station": DigitsOf((int)Math.Round(r.StationM), cells, false, r.StationM < 0f); tint = energyTint; break;
                    default: for (int i = 0; i < cells.Length; i++) cells[i] = Blank; break;
                }
                for (int i = 0; i < cells.Length; i++) into.Add(new Cell { Key = s.Key(i), U = cells[i] / (float)DigitCells, V = 0f, Tint = tint });
                return;
            }
            int f; string t = "#FFFFFF";
            switch (s.Id)
            {
                case "ring_l": f = battery ? Frame(r.Energy) : Frame(r.Rpm / Audio.JeepneyDrivetrain.RedLine); t = battery ? energyTint : "#FFFFFF"; break;
                case "ring_r": f = battery ? Frame(Math.Abs(r.PowerKw) / (r.PowerKw < 0f ? MaxRegenKw : MaxKw)) : Frame(r.Energy); t = battery ? (r.PowerKw < -0.5f ? "#5CFF7A" : "#4FC3F7") : energyTint; break;
                case "bar": f = battery ? PowerBarFrame(r.PowerKw) : Frame(0.25f + 0.25f * Clamp01(r.Rpm / Audio.JeepneyDrivetrain.RedLine)); break; // coolant settles mid-scale
                case "gear": f = GearFrame(r); break;
                case "level": f = Frame(r.Energy); t = energyTint; break;
                default: f = 0; break;
            }
            int col = f % s.Cols, row = f / s.Cols;
            into.Add(new Cell { Key = s.Key(), U = col / (float)s.Cols, V = -row / (float)s.Rows, Tint = t });
        }

        private static float Clamp01(float v) => v < 0f || float.IsNaN(v) ? 0f : v > 1f ? 1f : v;

        /// <summary>Material keys the session updates (for tests / warm-up).</summary>
        public static IEnumerable<string> Keys(DashKind k)
        {
            foreach (var s in FaceSlots(k)) for (int i = 0; i < Math.Max(1, s.Digits); i++) yield return s.Key(i);
            foreach (var s in Screen) for (int i = 0; i < Math.Max(1, s.Digits); i++) yield return s.Key(i);
        }
    }
}

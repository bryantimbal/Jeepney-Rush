using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// The H-pattern shifter of the 2.0 manual layout, in gate coordinates (0..1 across and down the
    /// panel; matches the ui_gate_panel texture). The knob only moves along the slots: the three
    /// columns (1|2, 3|4, 5|R) and the neutral bar. Dragging follows the finger along the slots;
    /// a gear change glides the knob through neutral in about <see cref="GlideTime"/> seconds.
    /// </summary>
    public sealed class ShiftGate
    {
        public static readonly float[] Cols = { 0.2f, 0.5f, 0.8f };
        public const float Top = 0.24f, Bottom = 0.78f, Bar = 0.5f;
        public const int None = -2;
        /// <summary>How long a shift takes to glide (through neutral).</summary>
        public const float GlideTime = 0.2f;
        private const float Eps = 0.004f;

        public float X { get; private set; } = Cols[1];
        public float Y { get; private set; } = Bar;
        public bool Gliding => _path.Count > 0;
        private readonly List<(float x, float y)> _path = new List<(float, float)>();
        private float _speed;

        /// <summary>Slot end of a gear (1..5, 0 = N in the middle of the bar, ManualRules.ReverseGear = R).</summary>
        public static (float x, float y) SlotPos(int gear)
        {
            switch (gear)
            {
                case 1: return (Cols[0], Top);
                case 2: return (Cols[0], Bottom);
                case 3: return (Cols[1], Top);
                case 4: return (Cols[1], Bottom);
                case 5: return (Cols[2], Top);
                case ManualRules.ReverseGear: return (Cols[2], Bottom);
                default: return (Cols[1], Bar);
            }
        }

        /// <summary>Puts the knob straight into a gear (no glide).</summary>
        public void Place(int gear) { _path.Clear(); (X, Y) = SlotPos(gear); }

        /// <summary>How far into a slot (from the bar) the knob must be pushed to take that gear.</summary>
        public const float Engage = 0.12f;
        /// <summary>A finger this far above / below the bar is aiming for a gear (not for neutral).</summary>
        public const float Aim = 0.09f;

        /// <summary>
        /// The gear the knob is in: a column pushed at least <see cref="Engage"/> from the bar, N on the bar,
        /// None half-way (between the bar and a gear).
        /// </summary>
        public int Slot
        {
            get
            {
                int c = NearestCol(X);
                if (Math.Abs(X - Cols[c]) < Eps * 2)
                {
                    if (Y <= Bar - Engage) return c == 0 ? 1 : c == 1 ? 3 : 5;
                    if (Y >= Bar + Engage) return c == 0 ? 2 : c == 1 ? 4 : ManualRules.ReverseGear;
                }
                return Math.Abs(Y - Bar) < Eps * 2 ? 0 : None;
            }
        }

        private static int NearestCol(float x)
        {
            int best = 0;
            for (int i = 1; i < 3; i++) if (Math.Abs(Cols[i] - x) < Math.Abs(Cols[best] - x)) best = i;
            return best;
        }

        private bool OnBar => Math.Abs(Y - Bar) < Eps;
        private bool AtCol(out int c) { c = NearestCol(X); return Math.Abs(X - Cols[c]) < Eps; }

        /// <summary>
        /// The finger is at (tx, ty): the knob follows it as far as the slots allow. At a crossing it turns
        /// into a column when the finger is over that column, otherwise it runs along the bar.
        /// </summary>
        public void DragTo(float tx, float ty)
        {
            _path.Clear();
            for (int i = 0; i < 200; i++)
            {
                float dx = tx - X, dy = ty - Y;
                if (Math.Abs(dx) < Eps && Math.Abs(dy) < Eps) break;
                bool atCol = AtCol(out int c);
                float step = 0.01f;
                // a finger away from the bar aims for the nearest column's gear (a loose diagonal 2 -> 3 still lands in 3)
                bool aiming = Math.Abs(ty - Bar) > Aim * 0.5f;
                int aimCol = NearestCol(tx);
                if (OnBar && atCol)
                {
                    bool fingerInColumn = aiming ? aimCol == c : Math.Abs(tx - Cols[c]) < 0.1f;
                    if (fingerInColumn && Math.Abs(dy) > Eps) Y = Clamp(Y + Math.Sign(dy) * Math.Min(step, Math.Abs(dy)), Top, Bottom);
                    else if (aiming && aimCol != c) X = Clamp(X + Math.Sign(Cols[aimCol] - X) * step, Cols[0], Cols[2]);
                    else if (Math.Abs(dx) > Eps) X = Clamp(X + Math.Sign(dx) * Math.Min(step, Math.Abs(dx)), Cols[0], Cols[2]);
                    else break;
                }
                else if (OnBar)
                {
                    // along the bar (toward the aimed column), stopping exactly at a column on the way
                    float goal = aiming ? Cols[aimCol] : Clamp(tx, Cols[0], Cols[2]);
                    int dir = Math.Sign(goal - X);
                    float nx = X + dir * Math.Min(step, Math.Abs(goal - X));
                    foreach (float cc in Cols) if ((X - cc) * (nx - cc) < 0f) { nx = cc; break; } // never skip past a column
                    if (Math.Abs(nx - X) < 1e-6f) break;
                    X = nx;
                }
                else if (atCol)
                {
                    // in a column: up/down; toward the bar first when the finger wants another column
                    bool otherCol = aiming ? aimCol != c : Math.Abs(tx - Cols[c]) >= 0.1f;
                    float goal = otherCol ? Bar : Clamp(ty, Top, Bottom);
                    if (Math.Abs(goal - Y) < Eps) break;
                    float ny = Y + Math.Sign(goal - Y) * Math.Min(step, Math.Abs(goal - Y));
                    if ((Y - Bar) * (ny - Bar) < 0f) ny = Bar; // stop on the bar when crossing it
                    Y = ny;
                }
                else { X = Cols[NearestCol(X)]; } // off the slots: snap back onto the nearest column
                if (Math.Abs(Y - Bar) < Eps) Y = Bar;
                int cc2 = NearestCol(X); if (Math.Abs(X - Cols[cc2]) < Eps) X = Cols[cc2];
            }
        }

        /// <summary>Glides the knob along the slots (through neutral) into a gear.</summary>
        public void GlideTo(int gear)
        {
            _path.Clear();
            var (gx, gy) = SlotPos(gear);
            int fromCol = NearestCol(X);
            X = Cols[fromCol] + (X - Cols[fromCol]) * (OnBar ? 1f : 0f); // in a column the knob is always on its line
            bool sameSide = !OnBar && Math.Abs(X - gx) < Eps && Math.Abs(gy - Bar) > Eps && Math.Sign(gy - Bar) == Math.Sign(Y - Bar);
            if (sameSide) _path.Add((gx, gy)); // already in that slot: just slide to its end
            else
            {
                if (!OnBar) _path.Add((X, Bar)); // out through neutral
                if (Math.Abs(X - gx) > Eps) _path.Add((gx, Bar));
                if (Math.Abs(gy - Bar) > Eps) _path.Add((gx, gy));
            }
            float len = 0f, px = X, py = Y;
            foreach (var (wx, wy) in _path) { len += Math.Abs(wx - px) + Math.Abs(wy - py); px = wx; py = wy; }
            _speed = Math.Max(len / GlideTime, 0.5f);
        }

        /// <summary>Every frame: moves a glide along. Returns true while still moving.</summary>
        public bool Tick(float dt)
        {
            float d = _speed * Math.Max(0f, dt);
            while (d > 0f && _path.Count > 0)
            {
                var (wx, wy) = _path[0];
                float dist = Math.Abs(wx - X) + Math.Abs(wy - Y);
                if (dist <= d) { X = wx; Y = wy; d -= dist; _path.RemoveAt(0); continue; }
                float k = d / dist;
                X += (wx - X) * k; Y += (wy - Y) * k;
                d = 0f;
            }
            return _path.Count > 0;
        }

        /// <summary>
        /// The gear a finger at (tx, ty) is aiming for when it lets go: the nearest column, above or below
        /// the bar. None near the bar (that is neutral).
        /// </summary>
        public static int Intended(float tx, float ty)
        {
            if (Math.Abs(ty - Bar) < Aim) return None;
            int c = NearestCol(tx);
            return ty < Bar ? (c == 0 ? 1 : c == 1 ? 3 : 5) : (c == 0 ? 2 : c == 1 ? 4 : ManualRules.ReverseGear);
        }

        /// <summary>A tap on the gate: the gear whose label / slot is nearest (N on the middle of the bar), or None.</summary>
        public static int Nearest(float tx, float ty)
        {
            int best = None; float bd = 0.22f;
            foreach (int g in new[] { 1, 2, 3, 4, 5, ManualRules.ReverseGear, 0 })
            {
                var (sx, sy) = SlotPos(g);
                float dd = (float)Math.Sqrt((tx - sx) * (tx - sx) * 2.8f + (ty - sy) * (ty - sy)); // the panel is wider than tall
                if (dd < bd) { bd = dd; best = g; }
            }
            return best;
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}

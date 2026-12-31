using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// The on-screen H-pattern gate (1-3-5 on top, 2-4-R below, neutral is the middle bar).
    /// Positions are normalised: x 0..1 across the three columns, y 0 (top) .. 1 (bottom).
    /// The knob can only travel inside the gate: along the neutral bar, and up or down a column
    /// once it is lined up with it. Engine-free so the drag can be unit tested.
    /// </summary>
    public sealed class HGate
    {
        public const float Bar = 0.5f;
        /// <summary>The knob drops into a slot this close to the end of a column.</summary>
        public const float SlotDepth = 0.16f;
        private const float Step = 0.02f, Lane = 0.001f;
        public const int Reverse = -1, None = -2;

        public float X { get; private set; } = 0f;
        public float Y { get; private set; } = 0f;

        public static float ColumnX(int col) => col * 0.5f;

        /// <summary>Slot position of a gear (0 = neutral, the middle of the bar; -1 = R).</summary>
        public static (float x, float y) SlotOf(int gear)
        {
            switch (gear)
            {
                case 1: return (0f, 0f);
                case 2: return (0f, 1f);
                case 3: return (0.5f, 0f);
                case 4: return (0.5f, 1f);
                case 5: return (1f, 0f);
                case Reverse: return (1f, 1f);
                default: return (0.5f, Bar);
            }
        }

        /// <summary>Puts the knob in a gear's slot (the gearbox changed it: buttons, START, reversing).</summary>
        public void Place(int gear) { var (x, y) = SlotOf(gear); X = x; Y = y; }

        /// <summary>Gear whose slot the knob is in (None while it is between slots).</summary>
        public int Slot
        {
            get
            {
                int col = (int)Math.Round(X * 2f);
                if (Math.Abs(X - ColumnX(col)) > 0.05f) return None;
                if (Y <= SlotDepth) return col == 0 ? 1 : col == 1 ? 3 : 5;
                if (Y >= 1f - SlotDepth) return col == 0 ? 2 : col == 1 ? 4 : Reverse;
                return None;
            }
        }

        /// <summary>Moves the knob toward a finger position, following the gate's channels.</summary>
        public void DragTo(float tx, float ty)
        {
            tx = Clamp(tx, 0f, 1f); ty = Clamp(ty, 0f, 1f);
            for (int i = 0; i < 200; i++)
            {
                float dx = tx - X, dy = ty - Y;
                if (Math.Abs(dx) < 1e-4f && Math.Abs(dy) < 1e-4f) break;
                bool onBar = Math.Abs(Y - Bar) <= Lane;
                int col = (int)Math.Round(X * 2f);
                bool inColumn = Math.Abs(X - ColumnX(col)) <= Lane;
                float nx = X, ny = Y;
                if (onBar && inColumn)
                {
                    // at a crossing: sideways while the finger is over another column, else up or down this one
                    if (Math.Abs(dx) > 0.12f) nx = X + Clamp(dx, -Step, Step);
                    else ny = Y + Clamp(dy, -Step, Step);
                }
                else if (onBar)
                {
                    // sliding along the neutral bar; snap onto a column when passing it and the finger wants up/down
                    nx = X + Clamp(dx, -Step, Step);
                    int c2 = (int)Math.Round(nx * 2f);
                    if (Math.Abs(nx - ColumnX(c2)) < Step && Math.Abs(dy) > 0.06f) nx = ColumnX(c2);
                }
                else if (inColumn)
                {
                    // in a column: only up and down, back to the bar before going sideways
                    float toBar = Bar - Y;
                    bool wantsSide = Math.Abs(dx) > 0.12f;
                    float wantY = wantsSide ? toBar : dy;
                    ny = Y + Clamp(wantY, -Step, Step);
                    if ((Y - Bar) * (ny - Bar) < 0f) ny = Bar; // stop on the bar when crossing it
                }
                else { var s = SlotOf(0); nx = s.x; ny = s.y; }
                nx = Clamp(nx, 0f, 1f); ny = Clamp(ny, 0f, 1f);
                if (Math.Abs(nx - X) < 1e-6f && Math.Abs(ny - Y) < 1e-6f) break;
                X = nx; Y = ny;
                if (Math.Abs(Y - Bar) < Lane) Y = Bar;
                int c3 = (int)Math.Round(X * 2f);
                if (Math.Abs(X - ColumnX(c3)) < Lane) X = ColumnX(c3);
            }
        }

        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}

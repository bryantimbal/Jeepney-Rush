using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>Where things sit in the driver's-seat view for one jeepney style (body coordinates, +Z forward).</summary>
    public struct CockpitLayout
    {
        public V3 Eye, WheelPos, GaugePos, MirrorPos;
        /// <summary>Digital dashboards: the cluster behind the wheel and the centre screen on the dash.</summary>
        public V3 ClusterPos, ScreenPos;
        /// <summary>Z of the windshield.</summary>
        public float Windshield;
        public bool Modern;
    }

    /// <summary>
    /// The driver's-seat view. Instead of looking out from inside the full jeepney model (walls, signs and
    /// roof boxes everywhere), the view uses its own clean, open cab shell: the hood with its chrome horses
    /// (classic) or the short nose (modern), thin windshield pillars, a slim roof edge and a low dashboard,
    /// so the road reads clearly and wide. Moving parts are built separately (wheel, gauge needle, rosary).
    /// </summary>
    public static class CockpitBuilder
    {
        /// <summary>Camera pitch (degrees down) and the vertical field-of-view cap for tall phone screens.</summary>
        public const float PitchDeg = 11f, MaxVerticalFov = 108f;
        public const float WheelTiltDeg = 30f;
        public const float GaugeSize = 0.12f;
        public const float GaugeTiltDeg = 18f;
        /// <summary>Digital dashboards: cluster tilt, centre-screen tilt and its turn toward the driver.</summary>
        public const float ClusterTiltDeg = 16f, ScreenTiltDeg = -16f, ScreenYawDeg = -16f; // (the overhead screen leans down and turns toward the driver on its right)
        /// <summary>The modern PUV's windshield is this much further forward than the classic one.</summary>
        public const float ModernShift = 1.73f;

        public static CockpitLayout Layout(JeepneyLivery L)
        {
            bool modern = L != null && L.Style == JeepneyStyle.Modern;
            float dz = modern ? ModernShift : 0f;
            return new CockpitLayout
            {
                Modern = modern,
                Windshield = 1.2f + dz,
                Eye = new V3(-0.45f, 1.93f, 0.72f + dz),
                WheelPos = new V3(-0.5f, 1.5f, 0.9f + dz),
                GaugePos = new V3(-0.34f, 1.69f, 1.0f + dz),
                MirrorPos = new V3(-0.36f, 2.02f, 1.14f + dz),
                // digital dashboards: the cluster just above the wheel rim; the info screen hangs from the roof
                // left of the mirror, like the monitors in modern PUVs (portrait phones see only ~±35° around
                // the eye, so there is no room for it on the dash beside the wheel)
                ClusterPos = new V3(-0.38f, 1.735f, 1.02f + dz),
                ScreenPos = new V3(-0.555f, 2.0f, 1.08f + dz),
            };
        }

        // kept for older callers/tests: the classic layout
        public static V3 Eye => Layout(null).Eye;
        public static V3 WheelPos => Layout(null).WheelPos;
        public static V3 GaugePos => Layout(null).GaugePos;
        public static V3 MirrorPos => Layout(null).MirrorPos;

        /// <summary>The open cab shell seen from the driver's seat, in the jeepney's own colours.</summary>
        public static MeshData Shell(JeepneyLivery L)
        {
            var b = new MeshBuilder();
            var lay = Layout(L);
            string C = L.Chrome;
            float ws = lay.Windshield, belt = JeepneyBuilder.BeltY, roof = JeepneyBuilder.RoofY;
            if (!lay.Modern)
            {
                // long hood with chrome centre strip, fender tops, ornamental headlights and the horses
                var hoodProfile = new System.Collections.Generic.List<V2> { new V2(1.2f, 0.62f), new V2(3.05f, 0.62f), new V2(3.05f, 1.12f), new V2(2.95f, 1.2f), new V2(1.2f, 1.34f) };
                b.ExtrudeX("paint", L.Hood, hoodProfile, -0.74f, 0.74f);
                b.Box("chrome", C, 0.08f, 0.04f, 1.8f, 0, 1.3f, 2.12f, new Rot(-0.075f, 0, 0));
                foreach (float sx in new[] { -1f, 1f })
                {
                    b.Box(L.ChromeLowerBody ? "chrome" : "paint", L.ChromeLowerBody ? C : L.Body, 0.36f, 0.08f, 1.78f, sx * 0.9f, 1.0f, 2.11f); // starts 2 cm ahead of the hood's back face
                    b.Lathe("chrome", C, new[] { new V2(0.0f, -0.12f), new V2(0.14f, -0.1f), new V2(0.19f, 0f), new V2(0.2f, 0.06f) }, 14, sx * 0.86f, 1.22f, 2.75f, new Rot((float)(Math.PI / 2), 0, 0));
                    b.Cylinder("glow", "#FFF6D0", 0.17f, 0.17f, 0.04f, 14, sx * 0.86f, 1.22f, 2.82f, new Rot((float)(Math.PI / 2), 0, 0));
                }
                JeepneyBuilder.Horse(b, -0.4f, 1.2f, 2.86f, 1.2f, C);
                JeepneyBuilder.Horse(b, 0.4f, 1.2f, 2.86f, 1.2f, C);
                JeepneyBuilder.Horse(b, 0f, 1.28f, 2.25f, 0.9f, C);
                // cowl between the hood and the windshield, in the body colour
                b.Box("paint", L.Body, 2.0f, 0.12f, 0.2f, 0, belt - 0.02f, ws + 0.02f);
            }
            else
            {
                // modern PUV: short flat nose just below the big windshield
                b.Box("paint", L.Body, 2.04f, 0.16f, 0.35f, 0, belt - 0.05f, ws + 0.12f);
                b.Box("paint", L.Accent1, 2.06f, 0.06f, 0.36f, 0, belt - 0.13f, ws + 0.12f);
            }
            // thin windshield frame: two corner pillars, a centre post (classic split screen) and a slim header
            foreach (float sx in new[] { -1f, 1f }) b.Box(lay.Modern ? "paint" : "chrome", lay.Modern ? L.Body : C, 0.05f, roof - belt, 0.05f, sx * 0.97f, (roof + belt) / 2, ws);
            if (!lay.Modern) b.Box("chrome", C, 0.025f, roof - belt, 0.03f, 0, (roof + belt) / 2, ws);
            b.Box("paint", L.Roof, 2.04f, 0.05f, 0.5f, 0, roof + 0.05f, ws - 0.2f);          // roof (outside)
            b.Box("paint", "#E8E1D0", 1.98f, 0.02f, 0.48f, 0, roof + 0.015f, ws - 0.2f);     // light interior ceiling
            b.Box("paint", L.Trim, 2.04f, 0.035f, 0.04f, 0, roof - 0.02f, ws + 0.04f);
            // low dashboard with a chrome edge (keeps the road visible)
            b.Box("paint", "#2B2226", 1.84f, 0.12f, 0.24f, 0, 1.52f, ws - 0.14f);
            b.Box("chrome", C, 1.8f, 0.02f, 0.025f, 0, 1.585f, ws - 0.26f);
            return b.Data;
        }

        public static MeshData Extras(JeepneyLivery L)
        {
            var b = new MeshBuilder();
            var lay = Layout(L);
            float ws = lay.Windshield;
            // "GOD BLESS OUR TRIP" sign standing on the dash, facing the driver (-Z)
            float sx = -0.58f, sy = 1.62f, sz = ws - 0.06f, hw = 0.13f, hh = 0.024f;
            b.Quad("utex:dash_sign", new V3(sx - hw, sy - hh, sz), new V3(sx + hw, sy - hh, sz), new V3(sx + hw, sy + hh, sz), new V3(sx - hw, sy + hh, sz), new V3(0, 0, -1),
                new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            // Santo Niño on the dash (red robe, gold crown)
            float nx = -0.12f, ny = 1.59f, nz = ws - 0.08f;
            b.Cylinder("paint", "#C8102E", 0.02f, 0.04f, 0.1f, 10, nx, ny + 0.05f, nz);
            b.Sphere("paint", "#C68642", 0.022f, nx, ny + 0.125f, nz, 8);
            b.Cylinder("gold", "#D4AF37", 0.02f, 0.016f, 0.024f, 8, nx, ny + 0.152f, nz);
            b.Box("gold", "#D4AF37", 0.08f, 0.01f, 0.016f, nx, ny + 0.08f, nz - 0.025f);
            // rear-view mirror: chrome stalk, dark housing with a chrome rim, slightly turned toward the driver
            var m = lay.MirrorPos;
            b.Box("chrome", L.Chrome, 0.016f, JeepneyBuilder.RoofY - m.Y + 0.02f, 0.016f, m.X, (JeepneyBuilder.RoofY + m.Y) / 2f + 0.03f, m.Z + 0.02f);
            b.Push(m, new Rot(0, -0.14f, 0));
            b.Box("chrome", "#C9CED6", 0.214f, 0.078f, 0.026f, 0, 0, 0.004f);
            b.Box("paint", "#151515", 0.204f, 0.068f, 0.03f, 0, 0, 0.012f);
            b.Quad("utex:mirror_view_0", new V3(-0.096f, -0.03f, -0.012f), new V3(0.096f, -0.03f, -0.012f), new V3(0.096f, 0.03f, -0.012f), new V3(-0.096f, 0.03f, -0.012f), new V3(0, 0, -1),
                new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            b.Pop();
            // Patok: LED strip across the top of the windshield, inside
            if (L.SoundSystem)
                for (int i = 0; i < 12; i++)
                    b.Box("glow", i % 2 == 0 ? L.Accent1 : L.Accent2, 0.13f, 0.025f, 0.025f, -0.83f + i * 0.15f, JeepneyBuilder.RoofY - 0.06f, ws - 0.06f);
            return b.Data;
        }

        /// <summary>Wiper pivots at the bottom of the windshield (left = driver's side, right = passenger side).</summary>
        public static V3 WiperPivot(CockpitLayout lay, bool left) =>
            new V3(left ? -0.62f : 0.28f, JeepneyBuilder.BeltY + 0.04f, lay.Windshield + 0.03f); // outside the glass
        public const float WiperLength = 0.56f;
        /// <summary>Wiper sweep: 0° = parked flat along the bottom (pointing right), up to this angle.</summary>
        public const float WiperSweepDeg = 112f;

        /// <summary>Wiped sectors per wiper: each is one fan slice of the blade's sweep with its own drop material.</summary>
        public const int WipeSectors = 10;
        /// <summary>The blade runs from this far along the arm to <see cref="BladeOuter"/> (fractions of <see cref="WiperLength"/>).</summary>
        public const float BladeInner = 0.31f, BladeOuter = 0.95f;

        /// <summary>Material key for the drops on one windshield half (0 = driver's side) in one wiped sector, or the never-wiped rest (sector = <see cref="WipeSectors"/>).</summary>
        public static string DropKey(int half, int sector) => (half == 0 ? "utexa:windshield_drops_a#" : "utexa:windshield_drops_b#") + sector;

        /// <summary>
        /// Which part of the glass a point belongs to: the wiper sector whose blade sweeps over it (0..WipeSectors-1),
        /// or <see cref="WipeSectors"/> where no blade reaches (near the pivot, the far corners, the top).
        /// </summary>
        public static int WipeSector(CockpitLayout lay, bool left, float x, float y)
        {
            var p = WiperPivot(lay, left);
            float dx = x - p.X, dy = y - p.Y;
            float r = (float)Math.Sqrt(dx * dx + dy * dy);
            if (r < WiperLength * BladeInner || r > WiperLength * BladeOuter) return WipeSectors;
            float ang = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
            if (ang < -2f || ang > WiperSweepDeg + 2f) return WipeSectors;
            int i = (int)Math.Floor(Math.Max(0f, ang) / WiperSweepDeg * WipeSectors);
            return Math.Min(WipeSectors - 1, i);
        }

        /// <summary>Centre angle (degrees) of a wiped sector: the blade clears it when it passes this angle.</summary>
        public static float SectorAngle(int sector) => (sector + 0.5f) * WiperSweepDeg / WipeSectors;

        /// <summary>
        /// Raindrops on the inside view of the windshield. Each half (split screen) is a grid of small cells, each
        /// cell drawn with the drop material of the wiper sector it lies in, so the blades clear the glass slice by
        /// slice as they sweep and the drops gather again behind them; the corners no blade reaches stay wet.
        /// Material alpha is driven at runtime (rain, wipers).
        /// </summary>
        public static MeshData WindshieldDrops(JeepneyLivery L)
        {
            var b = new MeshBuilder();
            var lay = Layout(L);
            float z = lay.Windshield - 0.03f, y0 = JeepneyBuilder.BeltY + 0.02f, y1 = JeepneyBuilder.RoofY - 0.03f;
            float tile = 0.55f; // metres per texture repeat (the same on every cell, so the drops line up across cells)
            const int cols = 22, rows = 16;
            void Half(int half, float x0, float x1)
            {
                float cw = (x1 - x0) / cols, ch = (y1 - y0) / rows;
                for (int i = 0; i < cols; i++)
                    for (int j = 0; j < rows; j++)
                    {
                        float ax = x0 + i * cw, bx = ax + cw, ay = y0 + j * ch, by = ay + ch;
                        int sector = WipeSector(lay, half == 0, (ax + bx) / 2f, (ay + by) / 2f);
                        V2 Uv(float x, float y) => new V2((x - x0) / tile, (y - y0) / tile);
                        b.Quad(DropKey(half, sector), new V3(ax, ay, z), new V3(bx, ay, z), new V3(bx, by, z), new V3(ax, by, z), new V3(0, 0, -1),
                            Uv(ax, ay), Uv(bx, ay), Uv(bx, by), Uv(ax, by));
                    }
            }
            Half(0, -0.95f, -0.015f);
            Half(1, 0.015f, 0.95f);
            return b.Data;
        }

        /// <summary>One wiper (arm + rubber blade) lying along +X from its pivot at the origin; rotate around Z to sweep.</summary>
        public static MeshData Wiper()
        {
            var b = new MeshBuilder();
            b.Cylinder("paint", "#1A1A1A", 0.022f, 0.022f, 0.02f, 10, 0, 0, 0, new Rot((float)(Math.PI / 2), 0, 0)); // pivot cap
            b.Box("paint", "#222222", WiperLength * 0.78f, 0.014f, 0.012f, WiperLength * 0.39f, 0, -0.006f);       // arm
            b.Box("paint", "#2E2E2E", WiperLength * 0.62f, 0.012f, 0.02f, WiperLength * 0.62f, 0.012f, -0.014f);  // blade holder
            b.Box("paint", "#0E0E0E", WiperLength * 0.6f, 0.006f, 0.008f, WiperLength * 0.62f, 0.003f, -0.026f);  // rubber
            return b.Data;
        }

        /// <summary>Big thin steering wheel, axis along +Z, centred at the origin (rotate around Z to steer).</summary>
        /// <summary>Classic jeepney gear stick: floor pivot to the knob along +Y.</summary>
        public const float StickLength = 0.965f;
        /// <summary>Where the long stick rises from the floor between the seats (classic cockpit, body coordinates).</summary>
        public static V3 StickBase(CockpitLayout l) => new V3(l.WheelPos.X + 0.28f, 0.78f, l.WheelPos.Z + 0.15f);
        /// <summary>Resting lean (degrees about X then Z): the knob just above and right of the speedometer, inside even a narrow portrait view (±32°).</summary>
        public const float StickLeanX = 5.4f, StickLeanZ = 1.8f;

        /// <summary>
        /// The long gear stick of a classic jeepney, pivot at the floor: chrome rod, rubber boot, and a
        /// red knob with a gold ring (a favourite jeepney accessory).
        /// </summary>
        public static MeshData GearStick()
        {
            var b = new MeshBuilder();
            b.Cylinder("paint", "#1C1C22", 0.02f, 0.075f, 0.16f, 14, 0, 0.08f, 0);                  // rubber boot
            b.Cylinder("chrome", "#D9DDE3", 0.008f, 0.012f, StickLength - 0.06f, 12, 0, (StickLength + 0.06f) / 2f, 0, default, true);
            b.Cylinder("gold", "#F4C430", 0.024f, 0.024f, 0.012f, 16, 0, StickLength - 0.02f, 0);       // ring under the knob
            b.Sphere("paint", "#E63946", 0.032f, 0, StickLength + 0.012f, 0, 14);                         // the knob
            return b.Data;
        }

        /// <summary>
        /// Stick angle for a gear (degrees about X and Z, added to the resting lean): 1-3-5 forward,
        /// 2-4-R back; 1|2 left, 3|4 centre, 5|R right. 0 = neutral (upright in the middle).
        /// </summary>
        public static (float x, float z) StickTilt(int gear)
        {
            const float fwd = 5f, side = 3f; // small throws keep every gear in view
            switch (gear)
            {
                case 1: return (fwd, side);
                case 2: return (-fwd, side);
                case 3: return (fwd, 0f);
                case 4: return (-fwd, 0f);
                case 5: return (fwd, -side);
                case -1: return (-fwd, -side); // R
                default: return (0f, 0f);
            }
        }

        public static MeshData SteeringWheel()
        {
            var b = new MeshBuilder();
            b.Push(V3.Zero, new Rot((float)(Math.PI / 2), 0, 0)); // lathe axis Y -> Z
            var rim = new[] { new V2(0.205f, -0.018f), new V2(0.225f, -0.02f), new V2(0.24f, 0f), new V2(0.225f, 0.02f), new V2(0.205f, 0.018f), new V2(0.2f, 0f), new V2(0.205f, -0.018f) };
            b.Lathe("paint", "#151515", rim, 24, 0, 0, 0, default, true);
            b.Pop();
            foreach (float a in new[] { -0.5f, (float)Math.PI + 0.5f, (float)(Math.PI * 1.5) })
                b.Box("chrome", "#D9DDE3", 0.2f, 0.018f, 0.012f, (float)Math.Cos(a) * 0.1f, (float)Math.Sin(a) * 0.1f, 0, new Rot(0, 0, a));
            b.Cylinder("chrome", "#C9CED6", 0.05f, 0.05f, 0.04f, 14, 0, 0, -0.01f, new Rot((float)(Math.PI / 2), 0, 0));
            b.Cylinder("paint", "#C8102E", 0.022f, 0.022f, 0.01f, 10, 0, 0, -0.035f, new Rot((float)(Math.PI / 2), 0, 0)); // horn button
            return b.Data;
        }

        /// <summary>
        /// Digital cluster (e-jeepneys, modern PUVs) facing the driver (−Z), centred at the origin: the printed
        /// face and, on top, one quad per digit / ring / bar with its own material (the session slides each
        /// one's texture offset to the digit or frame to show, see <see cref="DashCluster"/>).
        /// </summary>
        public static MeshData DigitalCluster(DashKind kind) =>
            DashPanel(DashCluster.FaceTexture(kind), DashCluster.FaceSlots(kind), DashCluster.FaceW, DashCluster.FaceH, DashCluster.FaceMetres);

        /// <summary>The info screen hanging from the roof (next stop, riders, charging bay / gas station, clock).</summary>
        public static MeshData CentreScreen(DashKind kind) =>
            DashPanel(DashCluster.ScreenTexture(kind), DashCluster.Screen, DashCluster.ScreenW, DashCluster.ScreenH, DashCluster.ScreenMetres, 0.13f);

        private static MeshData DashPanel(string face, DashSlot[] slots, int pw, int ph, float widthM, float mount = 0f)
        {
            var b = new MeshBuilder();
            float k = widthM / pw, hw = pw * k / 2f, hh = ph * k / 2f;
            // overhead screen: a short bracket up into the roof
            if (mount > 0f) b.Box("paint", "#1A1C20", 0.03f, mount, 0.03f, 0, hh + mount / 2f, 0.02f);
            // housing: a dark bezel a little bigger than the screen, behind it
            b.Box("paint", "#0E1013", hw * 2f + 0.016f, hh * 2f + 0.016f, 0.02f, 0, 0, 0.011f);
            b.Quad("utex:" + face, new V3(-hw, -hh, 0), new V3(hw, -hh, 0), new V3(hw, hh, 0), new V3(-hw, hh, 0), new V3(0, 0, -1),
                new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            foreach (var s in slots)
            {
                int n = Math.Max(1, s.Digits);
                float cw = s.Digits > 0 ? s.W : s.W, ch = s.H;
                float x0 = (s.X - (s.Digits > 0 ? n * cw / 2f : cw / 2f)) * k - hw, yTop = hh - (s.Y - ch / 2f) * k;
                float u1 = 1f / s.Cols, v0 = 1f - 1f / s.Rows;
                for (int i = 0; i < n; i++)
                {
                    float xa = x0 + i * cw * k, xb = xa + cw * k, ya = yTop - ch * k;
                    // frame 0 / digit cell 0; the session moves the material's offset
                    b.Quad(s.Key(i), new V3(xa, ya, -0.0015f), new V3(xb, ya, -0.0015f), new V3(xb, yTop, -0.0015f), new V3(xa, yTop, -0.0015f), new V3(0, 0, -1),
                        new V2(0, v0), new V2(u1, v0), new V2(u1, 1), new V2(0, 1));
                }
            }
            return b.Data;
        }

        /// <summary>Speedometer dial facing the driver (−Z), centred at the origin.</summary>
        public static MeshData GaugeFace()
        {
            var b = new MeshBuilder();
            float h = GaugeSize / 2f;
            b.Quad("utexa:gauge_face", new V3(-h, -h, 0), new V3(h, -h, 0), new V3(h, h, 0), new V3(-h, h, 0), new V3(0, 0, -1),
                new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            b.Push(new V3(0, 0, 0.012f), new Rot((float)(Math.PI / 2), 0, 0));
            b.Cylinder("paint", "#1A1A1A", h * 0.98f, h * 0.98f, 0.01f, 20, 0, 0, 0);
            b.Pop();
            return b.Data;
        }

        /// <summary>The needle, pointing up; rotate around Z (positive = counter-clockwise as the driver sees it).</summary>
        public static MeshData GaugeNeedle()
        {
            var b = new MeshBuilder();
            float h = GaugeSize / 2f;
            b.Quad("utexa:gauge_needle", new V3(-h, -h, -0.004f), new V3(h, -h, -0.004f), new V3(h, h, -0.004f), new V3(-h, h, -0.004f), new V3(0, 0, -1),
                new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            return b.Data;
        }

        /// <summary>Rosary hanging from the mirror (pivot at the top): a loop of beads and a small cross.</summary>
        public static MeshData Rosary()
        {
            var b = new MeshBuilder();
            const int n = 18;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                float x = (t < 0.5f ? -1f : 1f) * 0.025f * (float)Math.Sin(t * Math.PI) + (t - 0.5f) * 0.02f;
                float y = -0.16f * (float)Math.Sin(t * Math.PI);
                b.Sphere("paint", "#6B4226", 0.0042f, x * 0.7f, y * 0.7f, 0, 6);
            }
            b.Box("gold", "#D4AF37", 0.006f, 0.035f, 0.005f, 0, -0.135f, 0);
            b.Box("gold", "#D4AF37", 0.02f, 0.006f, 0.005f, 0, -0.128f, 0);
            return b.Data;
        }
    }
}

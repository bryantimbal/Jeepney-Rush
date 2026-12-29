using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Scenery slices for the Samar-Leyte route (Tacloban, the San Juanico Bridge over the strait, the
    /// Samar coast at Basey) and Davao City (downtown with its speed-limit zone and People's Park, and the
    /// fruit stalls of Bankerohan). Nothing stands on the lanes (|x| &lt; road half width). The bridge's
    /// deck carries the road and its walkways; the ground under it drops below the strait's water
    /// (<c>RoadManager</c>), so its slices hold the deck, parapets, lamps, piers, the abutments and the arch.
    /// </summary>
    public static class SceneryVisayas
    {
        private const float L = SceneryBuilder.ChunkLength;
        private const float R = SceneryBuilder.RoadHalfWidth;
        private const float SY = SceneryBuilder.SidewalkHeight;
        private const float BL = SceneryBuilder.SidewalkOuter;
        private static readonly float[] Sides = { -1f, 1f };
        private static readonly string[] Leaves = { "#3F7A34", "#4F8F3A", "#2F6A2C" };
        private const float D = RouteSections.StraitDepth;
        private const string Concrete = "#D3CFC6", ConcreteDark = "#B9B4A8", Steel = "#F2F4F6", SteelDark = "#D5DADF";

        // ------------------------------------------------------------------ shared
        private static void Tree(MeshBuilder b, GameRandom rng, float x, float z, float s)
        {
            b.Cylinder("paint", "#5C4632", 0.25f * s, 0.36f * s, 3f * s, 6, x, SY + 1.5f * s, z);
            for (int k = 0; k < 4; k++)
                b.Sphere("paint", Leaves[k % 3], 1.5f * s, x + rng.Range(-1.2f, 1.2f) * s, SY + (3.6f + rng.Range(0f, 1.2f)) * s, z + rng.Range(-1.2f, 1.2f) * s, 6, 1.2f, 0.85f, 1.1f);
        }

        private static void Greenery(MeshBuilder b, GameRandom rng, float side, float xMin, float xMax, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = side * rng.Range(xMin, xMax), z = rng.Range(-L / 2 + 1, L / 2 - 1);
                if (rng.Chance(0.55)) SceneryProvinces.CoconutTree(b, rng, x, SY, z, rng.Range(6.5f, 9.5f));
                else Tree(b, rng, x + side * 1.5f, z, rng.Range(0.9f, 1.25f));
            }
        }

        /// <summary>
        /// A row of city buildings along one side, from z0 to z1. <paramref name="city"/> (Davao): a city that
        /// shines at night: more windows lit, neon blade signs, fairy lights along the awnings and red lights on the roofs.
        /// </summary>
        private static void Blocks(MeshBuilder b, GameRandom rng, float side, float z0, float z1, float[] heights, bool city = false)
        {
            float z = z0;
            while (z < z1 - 2f)
            {
                float w = Math.Min(rng.Range(8f, 12f), z1 - z);
                float h = rng.Pick(heights), d = rng.Range(9f, 13f), cx = side * (BL + 0.6f + d / 2);
                SceneryBuilder.FacadeBox(b, "tex:facade|" + rng.Pick(SceneryBuilder.Walls), d, h, w - 0.3f, cx, SY + h / 2, z + w / 2, 6f);
                NightKit.Windows(b, rng, side * (BL + 0.6f), side < 0, z + w / 2, w - 1.2f, SY + 4.5f, h - 5f, city ? 0.8f : 0.55f);
                // ground-floor awning
                b.Box("paint", rng.Pick(new[] { "#2A9D8F", "#E76F51", "#457B9D", "#F4A261", "#8D99AE" }), 1.4f, 0.08f, w - 1f, side * (BL - 0.1f), SY + 3.1f, z + w / 2, new Rot(0, 0, side * 0.12f));
                if (city) CityLights(b, rng, side, z, w, h, d, cx);
                z += w;
            }
        }

        private static readonly string[] Neon = { "#FF4FA3", "#3FE0FF", "#FFE45C", "#7CFF6B", "#FF7A3D", "#B57BFF" };

        /// <summary>Davao at night, on one building: a neon blade sign, fairy lights on the awning's edge, red roof lights.</summary>
        private static void CityLights(MeshBuilder b, GameRandom rng, float side, float z, float w, float h, float d, float cx)
        {
            float face = side * (BL + 0.6f);
            // a neon blade sign sticking out over the walkway (a coloured panel by day, glowing at night)
            if (rng.Chance(0.6))
            {
                string c = rng.Pick(Neon);
                float sz = z + rng.Range(1.2f, w - 1.2f), sh = rng.Range(2.2f, 3.4f), sy = SY + 4.2f + sh / 2;
                b.Box("paint", "#2B2B2B", 0.9f, 0.08f, 0.08f, face - side * 0.45f, sy + sh / 2 - 0.1f, sz);                 // bracket
                b.Box("paint", Palette.Shade(c, 0.55f), 0.1f, sh, 0.7f, face - side * 0.75f, sy, sz);
                b.Box("nightglow", c, 0.14f, sh + 0.06f, 0.76f, face - side * 0.75f, sy, sz);
            }
            // fairy lights along the awning's front edge
            string bulb = rng.Chance(0.5) ? "#FFE4A3" : rng.Pick(Neon);
            for (float bz = z + 0.6f; bz < z + w - 0.6f; bz += 0.9f)
                b.Box("nightglow", bulb, 0.09f, 0.09f, 0.09f, side * (BL - 0.78f), SY + 2.98f, bz);
            // a lit band under the roof line, and red lights on the taller roofs
            if (h >= 11f) b.Box("nightglow", rng.Chance(0.5) ? "#CFE8FF" : "#FFD98A", 0.06f, 0.25f, w - 0.6f, face - side * 0.04f, SY + h - 0.6f, z + w / 2);
            if (h >= 14f) foreach (float e in Sides) b.Box("nightglow", "#FF3B30", 0.22f, 0.22f, 0.22f, cx + side * (d / 2 - 0.5f), SY + h + 0.15f, z + w / 2 + e * (w / 2 - 0.8f));
        }

        /// <summary>
        /// Davao's skyline behind the street: taller towers further back, a dark mass by day under the haze and
        /// a wall of lit windows at night, so the city glows beyond the first row of buildings.
        /// </summary>
        private static void Skyline(MeshBuilder b, GameRandom rng, float side)
        {
            float z = -L / 2 + rng.Range(0f, 6f);
            while (z < L / 2 - 6f)
            {
                float w = rng.Range(10f, 15f), h = rng.Range(26f, 44f), x = side * (BL + rng.Range(20f, 23f)), dd = 12f; // just behind the street's first row
                b.Box("paint", rng.Pick(new[] { "#9AA3B2", "#B9B4A8", "#8D99AE", "#A39A8C" }), dd, h, w, x, SY + h / 2, z + w / 2);
                NightKit.WindowGrid(b, rng, x - side * dd / 2, side < 0, z + w / 2, w - 1f, SY + 4f, SY + h - 1.5f, 2.8f, 0.62f);
                b.Box("nightglow", "#FF3B30", 0.4f, 0.4f, 0.4f, x, SY + h + 0.3f, z + w / 2);                                   // aviation light
                z += w + rng.Range(6f, 14f);
            }
        }

        private static void StreetLamp(MeshBuilder b, float side, float z, float x)
        {
            b.Cylinder("paint", "#5E636E", 0.07f, 0.11f, 6.5f, 6, side * x, SY + 3.25f, z);
            b.Box("paint", "#5E636E", 1.4f, 0.08f, 0.1f, side * (x - 0.7f), SY + 6.5f, z);
            b.Box("glow", "#FFF1C1", 0.5f, 0.1f, 0.24f, side * (x - 1.3f), SY + 6.42f, z);
            NightKit.Pool(b, side * (x - 1.3f), SY + 0.02f, z, 3f);
        }

        /// <summary>A painted sign on two posts facing oncoming traffic (−z), standing at x.</summary>
        private static void PostSign(MeshBuilder b, string tex, float x, float z, float w, float h, float bottom)
        {
            foreach (float s in Sides) b.Box("paint", "#5E636E", 0.08f, bottom + h, 0.08f, x + s * (w / 2 - 0.15f), SY + (bottom + h) / 2, z + 0.06f);
            b.Quad("tex:" + tex, new V3(x - w / 2, SY + bottom, z), new V3(x + w / 2, SY + bottom, z), new V3(x + w / 2, SY + bottom + h, z), new V3(x - w / 2, SY + bottom + h, z),
                new V3(0, 0, -1), new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            b.Box("paint", "#E5E5E5", w + 0.06f, h + 0.06f, 0.04f, x, SY + bottom + h / 2, z + 0.03f);
        }

        // ------------------------------------------------------------------ Tacloban
        /// <summary>
        /// Tacloban: two- and three-storey shophouses, coconut palms, kakanin stalls selling binagol and moron.
        /// Landmark: the Santo Niño church's white twin-tower facade.
        /// </summary>
        public static void Tacloban(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float side in Sides)
            {
                bool church = landmark && side > 0;
                if (church)
                {
                    Blocks(b, rng, side, -L / 2, -9f, new[] { 8f, 10f });
                    Blocks(b, rng, side, 11f, L / 2, new[] { 8f, 10f });
                }
                else if (design % 2 == 0) Blocks(b, rng, side, -L / 2, L / 2, new[] { 7f, 9f, 11f });
                else
                {
                    Blocks(b, rng, side, -L / 2, 0f, new[] { 7f, 9f });
                    Greenery(b, rng, side, BL + 3f, BL + 9f, 2);
                }
                SceneryCities.Pedestrians(b, rng, side, R + 0.8f, BL - 0.6f, rng.Int(1, 3));
                StreetLamp(b, side, side < 0 ? -10f : 10f, R + 0.6f);
                Greenery(b, rng, side, BL + 16f, BL + 30f, 2);
            }
            if (rng.Chance(0.6)) VendorBuilder.Random(b, rng, EnvironmentKind.SamarLeyte, rng.Chance(0.5) ? -1f : 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            SceneryProvinces.PowerPole(b, rng, rng.Chance(0.5) ? -1f : 1f);
            if (landmark)
            {
                // Santo Niño church: a white facade with two short bell towers and a small plaza
                float cx = BL + 8f;
                b.Box("paint", "#F4F1E8", 9f, 11f, 16f, cx + 3f, SY + 5.5f, 1f);
                b.Box("paint", "#E9E4D4", 0.4f, 3f, 6f, cx - 1.7f, SY + 12.3f, 1f);                                  // gable
                foreach (float s in Sides)
                {
                    b.Box("paint", "#F4F1E8", 3.4f, 15f, 3.4f, cx - 0.2f, SY + 7.5f, 1f + s * 7.2f);
                    b.Cylinder("paint", "#B5482A", 0f, 2.3f, 2.6f, 4, cx - 0.2f, SY + 16.3f, 1f + s * 7.2f, new Rot(0, (float)(Math.PI / 4), 0));
                    b.Box("glass", "#2B3440", 0.05f, 1.6f, 1f, cx - 1.92f, SY + 12f, 1f + s * 7.2f);
                }
                b.Box("paint", "#5A3A22", 0.06f, 3.6f, 2.4f, cx - 1.72f, SY + 1.8f, 1f);                             // door
                b.Box("glass", "#2B3440", 0.05f, 1.8f, 1.8f, cx - 1.72f, SY + 7f, 1f);                               // rose window
                b.Box("nightglow", "#FFD58A", 0.06f, 1.5f, 1.5f, cx - 1.73f, SY + 7f, 1f);
                b.Box("paint", "#C9A227", 0.14f, 1.4f, 0.16f, cx - 1.7f, SY + 14.6f, 1f);                             // cross
                b.Box("paint", "#C9A227", 0.14f, 0.16f, 0.8f, cx - 1.7f, SY + 14.8f, 1f);
                b.Box("paint", "#CFC6B4", 5f, 0.04f, 18f, BL + 3f, SY + 0.02f, 1f);                                   // the plaza
                SceneryCities.Pedestrians(b, rng, 1f, BL + 1f, BL + 4.5f, 4);
            }
        }

        // ------------------------------------------------------------------ the San Juanico Bridge
        /// <summary>
        /// One 40 m slice of the San Juanico Bridge. Designs (see <see cref="RouteSections.Slot"/>):
        /// 0 the Leyte abutment, 1 the Samar abutment, 2..5 the four slices of the steel arch, 6..7 ordinary
        /// approach spans. Slice-local z runs −20..20. Like the real bridge: a white deck with white pipe railings
        /// on a low curb and curved-arm lamps, slender piers, and the white through-arch truss that springs from
        /// its piers below the deck, rises through it and arches high over the road, lit at night in changing colours
        /// (<see cref="BridgeShow"/>). The deck climbs <see cref="RouteSections.DeckRiseMax"/> m from the abutments
        /// to the arch (<see cref="RouteSections.DeckRise"/>), so the water is <see cref="RouteSections.StraitDepth"/> m
        /// down at the ends and <see cref="RouteSections.StraitDeepest"/> m down under the arch; the approach spans'
        /// piers reach the deepest water (the sea hides the rest of them).
        /// </summary>
        public static void SanJuanico(MeshBuilder b, GameRandom rng, int design)
        {
            float z0 = -L / 2, z1 = L / 2;
            bool arch = design >= RouteSections.SjArch && design < RouteSections.SjSlotted, end = design == RouteSections.SjLeyteEnd || design == RouteSections.SjSamarEnd;
            float water = arch ? -RouteSections.StraitDeepest : -D; // the sea's level in this slice (unique slices only)
            const float W = BL + 0.5f; // the deck's half width: the lanes and the two walkways

            // ---- the deck: a concrete slab under the road and walkways with a white fascia, girders beneath
            b.Box("paint", Concrete, W * 2, 1.2f, z1 - z0, 0, DeckTop - 0.6f, 0);                                     // top 35 cm under the road: never fights it on the climb
            foreach (float gx in new[] { -4.2f, 0f, 4.2f }) b.Box("paint", ConcreteDark, 1f, 1.4f, z1 - z0, gx, DeckTop - 1.2f - 0.7f, 0);
            foreach (float s in Sides) b.Box("paint", White, 0.08f, 0.9f, z1 - z0 - 0.1f, s * (W + 0.04f), DeckTop - 0.45f, 0);

            // ---- white pipe railings on a low curb, a small light on every other post
            foreach (float s in Sides)
            {
                float cx = s * (BL + 0.2f);
                b.Box("paint", "#DED5CB", 0.4f, 0.75f, z1 - z0 - 0.1f, cx, SY - 0.02f, 0);                                // curb (reaches under the walkway on the climb)
                b.Box("paint", White, 0.08f, 0.08f, z1 - z0 - 0.1f, cx, SY + 0.85f, 0);                                   // mid rail
                b.Box("paint", White, 0.1f, 0.1f, z1 - z0 - 0.1f, cx, SY + 1.22f, 0);                                     // top rail
                for (int k = 0; k < 16; k++)
                {
                    float pz = z0 + 1.25f + k * 2.5f;
                    b.Box("paint", White, 0.08f, 0.92f, 0.08f, cx, SY + 0.8f, pz);
                    if ((k & 1) == 0)
                    {
                        b.Box("paint", "#C9C2B2", 0.14f, 0.1f, 0.14f, cx, SY + 1.32f, pz);
                        b.Box("nightglow", "#FFF6E0", 0.18f, 0.14f, 0.18f, cx, SY + 1.35f, pz);
                    }
                }
            }
            // curved-arm lamps on alternate sides
            foreach (float s in Sides) CurvedLamp(b, s, s < 0 ? -10f : 10f, BL + 0.2f);

            // ---- approach spans: a hammerhead cap on two slender columns that go down into the strait
            if (design >= RouteSections.SjSlotted)
            {
                float capY = DeckTop - 2.6f - 0.65f, colTop = capY - 0.65f, colBot = -RouteSections.StraitDeepest - 3f;
                b.Box("paint", ConcreteDark, W * 2 - 2f, 1.3f, 2.4f, 0, capY, 0);
                foreach (float cx in new[] { -3.4f, 3.4f }) b.Cylinder("paint", Concrete, 0.85f, 0.85f, colTop - colBot, 8, cx, (colTop + colBot) / 2f, 0);
            }

            // ---- the main span's steel arch
            if (arch) ArchSlice(b, design - RouteSections.SjArch, W, water);

            // ---- the abutments: the deck ends on a concrete wall, the shore slopes down into the strait
            if (end)
            {
                float e = design == RouteSections.SjLeyteEnd ? -1f : 1f;              // −1: land is behind (−z)
                float edge = e < 0 ? z0 + RouteSections.SpanFrom : z1 - RouteSections.SpanFrom;
                const float wide = 120f, run = 20f;
                float drop = D + 3f;
                float ang = (float)Math.Atan2(drop, run), len = (float)Math.Sqrt(drop * drop + run * run), th = 4f;
                float mz = edge - e * run / 2, my = -drop / 2 - 0.05f;
                float a = e < 0 ? ang : -ang;
                var n = new Rot(a, 0, 0).Apply(new V3(0, 1, 0));
                b.Box("paint", "#6E8F5E", wide * 2, th, len, 0, my - n.Y * th / 2, mz - n.Z * th / 2, new Rot(a, 0, 0));        // the grassy shore
                b.Box("paint", "#A59A86", wide * 2, 0.4f, 6f, 0, -D + 0.15f, edge - e * (run * (D - 1f) / drop));               // rocks at the waterline
                b.Box("paint", Concrete, W * 2 + 2f, D + 2f, 1.6f, 0, DeckTop - (D + 2f) / 2, edge - e * 0.4f);                 // abutment wall
                for (int i = 0; i < 10; i++)
                {
                    float x = (i % 2 == 0 ? -1f : 1f) * rng.Range(W + 6f, 60f), t = rng.Range(0.05f, 0.4f);
                    float tz = edge - e * run * t, ty = -drop * t;
                    if (rng.Chance(0.6)) SceneryProvinces.CoconutTree(b, rng, x, ty - SY, tz, rng.Range(6f, 9f));
                    else b.Sphere("paint", Leaves[rng.Int(0, 2)], rng.Range(1f, 1.8f), x, ty + 0.4f, tz, 6, 1.3f, 0.8f, 1.2f);
                }
                if (e < 0)
                {
                    PostSign(b, "sanjuanico_sign", R + 1.6f, z0 + 6f, 2.6f, 1.6f, 1.6f);
                    PostSign(b, "sanjuanico_sign", -(R + 1.6f), z0 + 6f, 2.6f, 1.6f, 1.6f);
                }
            }

            // ---- out on the strait (where the sea's level is known): palm islets, fishing bangkas, green hills far off
            if (end || arch)
            {
                foreach (float s in Sides)
                {
                    if (rng.Chance(0.6))
                    {
                        float ix = s * rng.Range(45f, 110f), iz = rng.Range(-L / 2, L / 2), ir = rng.Range(7f, 15f);
                        b.Sphere("paint", "#4E7D3A", ir, ix, water - ir * 0.25f, iz, 7, 1.3f, 0.6f, 1.1f);
                        for (int k = 0; k < 3; k++) SceneryProvinces.CoconutTree(b, rng, ix + rng.Range(-ir * 0.5f, ir * 0.5f), water + ir * 0.2f, iz + rng.Range(-ir * 0.4f, ir * 0.4f), rng.Range(5f, 7f));
                    }
                    if (rng.Chance(0.4))
                    {
                        b.Push(new V3(0, water, 0), Rot.None);
                        SceneryProvinces.Bangka(b, rng, s * rng.Range(18f, 45f), rng.Range(-L / 2 + 4f, L / 2 - 4f), rng.Range(0f, 6.28f));
                        b.Pop();
                    }
                    // the green hills of Leyte and Samar across the water
                    float hr = rng.Range(38f, 60f);
                    b.Sphere("paint", rng.Chance(0.5) ? "#4E7D3A" : "#5B8C45", hr, s * rng.Range(170f, 230f), water - hr * 0.15f, rng.Range(-L / 2, L / 2), 8, 1.4f, 0.5f, 1f);
                }
            }
        }

        private const float DeckTop = -0.35f;
        private const string White = "#EEF1F3";

        /// <summary>A tall lamp post with a curved arm reaching over the road.</summary>
        private static void CurvedLamp(MeshBuilder b, float side, float z, float x)
        {
            float px = side * x, top = SY + 8.2f;
            b.Cylinder("paint", "#AEB4BB", 0.08f, 0.13f, 8.2f, 6, px, SY + 4.1f, z);
            var p0 = new V3(px, top, z);
            var p1 = new V3(px - side * 0.7f, top + 0.55f, z);
            var p2 = new V3(px - side * 1.7f, top + 0.6f, z);
            var p3 = new V3(px - side * 2.4f, top + 0.35f, z);
            Member(b, "#AEB4BB", 0.1f, p0, p1); Member(b, "#AEB4BB", 0.1f, p1, p2); Member(b, "#AEB4BB", 0.1f, p2, p3);
            b.Box("glow", "#FFF1C1", 0.6f, 0.12f, 0.28f, px - side * 2.5f, top + 0.27f, z);
            NightKit.Pool(b, px - side * 2.5f, SY + 0.02f, z, 3.4f);
        }

        // the arch, in metres above the road (the deck's top) along the 160 m main span, t = 0..1
        public const float ArchSpring = -14f, ArchTopPeak = 22f, ArchBottomPeak = 14f;
        /// <summary>Height of the arch's upper chord at t: from its pier 11 m below the deck to 22 m above the road.</summary>
        public static float ArchTop(float t) => ArchSpring + 3f + (ArchTopPeak - ArchSpring - 3f) * 4f * t * (1f - t);
        /// <summary>Height of the arch's lower chord at t: from its pier 14 m below the deck to 14 m above the road.</summary>
        public static float ArchBottom(float t) => ArchSpring + (ArchBottomPeak - ArchSpring) * 4f * t * (1f - t);
        /// <summary>Overhead bracing only where the lower chord is this high over the road (well above any truck).</summary>
        public const float ArchClear = 6.5f;
        /// <summary>The number of light groups along the arch (each changes colour on its own: <see cref="BridgeShow"/>).</summary>
        public const int ShowGroups = 3;

        private static void ArchSlice(MeshBuilder b, int a, float w, float water)
        {
            float span = RouteSections.ArchLength;
            float X = w + 0.7f; // the ribs stand just outside the deck
            const float step = 4f;
            for (int k = 0; k < 10; k++)
            {
                float z = -L / 2 + k * step;
                float u0 = a * L + k * step, u1 = u0 + step;
                float t0 = u0 / span, t1 = u1 / span;
                float T0 = ArchTop(t0), T1 = ArchTop(t1), B0 = ArchBottom(t0), B1 = ArchBottom(t1);
                int panel = a * 10 + k;
                string glow = "archglow" + (panel / 2 % ShowGroups);
                foreach (float s in Sides)
                {
                    float x = s * X;
                    var pT0 = new V3(x, T0, z); var pT1 = new V3(x, T1, z + step);
                    var pB0 = new V3(x, B0, z); var pB1 = new V3(x, B1, z + step);
                    bool up = (panel & 1) == 0;
                    Member(b, Steel, 0.75f, pT0, pT1);                                                                          // upper chord
                    Member(b, Steel, 0.65f, pB0, pB1);                                                                          // lower chord
                    Member(b, SteelDark, 0.3f, pB0, pT0);                                                                       // vertical
                    Member(b, Steel, 0.28f, up ? pB0 : pT0, up ? pT1 : pB1);                                                    // zigzag diagonal
                    // the lights: a skin a little bigger than the steel, see-through by day, glowing at night
                    Member(b, "#FFFFFF", 0.85f, pT0, pT1, glow);
                    Member(b, "#FFFFFF", 0.75f, pB0, pB1, glow);
                    Member(b, "#FFFFFF", 0.36f, up ? pB0 : pT0, up ? pT1 : pB1, glow);
                    // hangers down to the deck where the arch is above it, posts up to the deck where it is below
                    if ((k & 1) == 0)
                    {
                        if (B0 > 0.8f) Member(b, SteelDark, 0.14f, new V3(x, B0, z), new V3(s * (w + 0.1f), DeckTop - 0.3f, z));
                        else if (T0 < DeckTop - 1.8f) Member(b, SteelDark, 0.4f, new V3(x, T0, z), new V3(x, DeckTop - 0.6f, z));
                    }
                }
                // overhead bracing between the ribs, only where it is well above the traffic
                float bm = Math.Min(B0, B1);
                if (bm > ArchClear)
                {
                    Member(b, SteelDark, 0.4f, new V3(-X, T0, z), new V3(X, T0, z));
                    Member(b, SteelDark, 0.32f, new V3(-X, B0, z), new V3(X, B0, z));
                    bool l = (panel & 1) == 0;
                    Member(b, Steel, 0.24f, new V3(l ? -X : X, T0, z), new V3(l ? X : -X, T1, z + step));
                }
                // where the ribs pass the deck: a cross beam under the deck ties them together
                if (B0 < DeckTop - 1.5f && T0 > DeckTop - 1.5f) Member(b, SteelDark, 0.5f, new V3(-X, DeckTop - 1.6f, z), new V3(X, DeckTop - 1.6f, z));
            }
            // the two main piers the arch springs from, standing in the strait
            if (a == 0 || a == 3)
            {
                float pz = a == 0 ? -L / 2 + 1.8f : L / 2 - 1.8f, top = ArchSpring - 0.2f, bot = water - 4f;
                b.Box("paint", Concrete, X * 2 + 3f, top - bot, 3.6f, 0, (top + bot) / 2f, pz);
                b.Box("paint", ConcreteDark, X * 2 + 4f, 1f, 4.6f, 0, top - 0.5f, pz);
                b.Box("paint", ConcreteDark, X * 2 + 5f, 1.2f, 5.6f, 0, water + 0.4f, pz);                              // the footing at the waterline
            }
        }

        /// <summary>
        /// The San Juanico Bridge's night lights: the arch changes colour, like the real bridge's light show.
        /// A 60 s programme of three looks that cross-fade: the whole arch slowly through the rainbow, colours
        /// chasing along the arch, and a soft blue-violet-white pulse. RGB 0..1 for light group 0..<see cref="ShowGroups"/>−1.
        /// </summary>
        public static void BridgeShow(int group, double time, out float r, out float g, out float bl)
        {
            double cycle = 60.0, phase = (time % cycle + cycle) % cycle, part = cycle / 3.0;
            int look = (int)(phase / part);
            double into = phase - look * part, fade = 2.5;
            Look(look, group, time, out float r0, out float g0, out float b0);
            Look((look + 1) % 3, group, time, out float r1, out float g1, out float b1);
            float f = (float)Math.Max(0.0, Math.Min(1.0, (into - (part - fade)) / fade));
            f = f * f * (3f - 2f * f);
            r = r0 + (r1 - r0) * f; g = g0 + (g1 - g0) * f; bl = b0 + (b1 - b0) * f;
        }

        private static void Look(int look, int group, double time, out float r, out float g, out float b)
        {
            switch (look)
            {
                case 0: Hsv(time / 20.0, 0.85, 1.0, out r, out g, out b); break;                                       // the whole arch through the rainbow
                case 1: Hsv(time / 6.0 + (double)group / ShowGroups, 0.9, 1.0, out r, out g, out b); break;            // colours chasing along it
                default:
                    double p = Math.Sin(time * 1.6 + group * 2.1) * 0.5 + 0.5;
                    Hsv(0.6 + 0.12 * Math.Sin(time * 0.5 + group), 0.25 + 0.6 * p, 1.0, out r, out g, out b); break;  // blue, violet and white
            }
        }

        private static void Hsv(double h, double s, double v, out float r, out float g, out float b)
        {
            h = (h % 1.0 + 1.0) % 1.0 * 6.0;
            int i = (int)Math.Floor(h) % 6; double f = h - Math.Floor(h);
            double p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
            double rr, gg, bb;
            switch (i)
            {
                case 0: rr = v; gg = t; bb = p; break;
                case 1: rr = q; gg = v; bb = p; break;
                case 2: rr = p; gg = v; bb = t; break;
                case 3: rr = p; gg = q; bb = v; break;
                case 4: rr = t; gg = p; bb = v; break;
                default: rr = v; gg = p; bb = q; break;
            }
            r = (float)rr; g = (float)gg; b = (float)bb;
        }

        /// <summary>A square member from p to q (material key "paint" unless given).</summary>
        private static void Member(MeshBuilder b, string color, float t, V3 p, V3 q, string key = null)
        {
            float dx = q.X - p.X, dy = q.Y - p.Y, dz = q.Z - p.Z;
            float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 0.01f) return;
            float yaw = (float)Math.Atan2(dx, dz), pitch = -(float)Math.Asin(dy / len);
            b.Box(key ?? "paint", color, t, t, len, (p.X + q.X) / 2, (p.Y + q.Y) / 2, (p.Z + q.Z) / 2, new Rot(pitch, yaw, 0));
        }

        // ------------------------------------------------------------------ Samar: the coast at Basey
        /// <summary>
        /// The Samar coast: the sea and a sandy beach on the left, nipa houses, coconut palms, banig mats
        /// drying and tinapa smoking racks on the right. Landmark: Basey's old stone church.
        /// </summary>
        public static void Samar(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            // the sea (left): sand, then water to the horizon
            b.Box("paint", "#E6D7B5", 14f, 0.06f, L, -(BL + 7f), 0.05f, 0);
            b.Box("paint", "#2E8FA8", 110f, 0.05f, L, -(BL + 14f + 55f), 0.02f, 0);
            for (int i = 0; i < 3; i++) SceneryProvinces.CoconutTree(b, rng, -rng.Range(BL + 1.5f, BL + 9f), SY - 0.1f, rng.Range(-L / 2 + 2, L / 2 - 2), rng.Range(6.5f, 9.5f));
            if (rng.Chance(0.7))
            {
                b.Push(new V3(0, -0.1f, 0), Rot.None);
                SceneryProvinces.Bangka(b, rng, -rng.Range(BL + 16f, BL + 34f), rng.Range(-L / 2 + 4, L / 2 - 4), rng.Range(0f, 6.28f));
                b.Pop();
            }
            if (rng.Chance(0.5)) SceneryProvinces.Bangka(b, rng, -(BL + 9f), rng.Range(-12f, 12f), (float)(Math.PI / 2)); // pulled up on the sand
            // the village side (right)
            float z = -L / 2 + rng.Range(2f, 5f);
            while (z < L / 2 - 6f)
            {
                if (landmark && Math.Abs(z) < 13f) { z += 10f; continue; }
                SceneryProvinces.BahayKubo(b, BL + rng.Range(3f, 6f), z + 2f, (float)Math.PI + rng.Range(-0.3f, 0.3f));
                z += rng.Range(11f, 15f);
            }
            if (design == 0 || design == 2)
            {
                // banig: woven mats drying on the grass, in Basey's bright stripes
                string[] mats = { "#C0392B", "#2E86AB", "#F4D35E", "#6A4C93", "#2A9D8F" };
                for (int i = 0; i < 4; i++)
                {
                    float mz = -12f + i * 6.5f + rng.Range(-0.6f, 0.6f);
                    b.Box("paint", "#D4B483", 2.2f, 0.03f, 3.2f, BL + 2.2f, SY + 0.03f, mz);
                    for (int k = 0; k < 3; k++) b.Box("paint", mats[(i + k) % mats.Length], 2.22f, 0.035f, 0.35f, BL + 2.2f, SY + 0.04f, mz - 1f + k);
                }
            }
            if (design == 1 || design == 3)
            {
                // tinapa: fish smoking on a rack over a low smoky shed
                float tx = BL + 3f, tz = rng.Range(-8f, 8f);
                foreach (float s in Sides) foreach (float e in Sides) b.Box("paint", "#6B5034", 0.1f, 1.6f, 0.1f, tx + s * 1.2f, SY + 0.8f, tz + e * 1.8f);
                b.Box("paint", "#8A6A44", 2.6f, 0.06f, 3.8f, tx, SY + 1.5f, tz);
                for (int i = 0; i < 12; i++) b.Box("paint", "#B9743A", 0.12f, 0.04f, 0.4f, tx - 1f + (i % 4) * 0.66f, SY + 1.56f, tz - 1.4f + (i / 4) * 1.2f);
                b.Sphere("paint", "#C9C9C4", 0.9f, tx, SY + 2.6f, tz, 6, 1.4f, 0.8f, 1.2f);                      // smoke
            }
            Greenery(b, rng, 1f, BL + 9f, BL + 24f, 3);
            SceneryCities.Pedestrians(b, rng, 1f, R + 0.8f, BL - 0.6f, rng.Int(0, 2));
            SceneryProvinces.PowerPole(b, rng, 1f);
            if (rng.Chance(0.45)) VendorBuilder.Random(b, rng, EnvironmentKind.SamarLeyte, 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            foreach (float s in Sides) SceneryProvinces.Mountain(b, s < 0 ? -rng.Range(140f, 180f) : rng.Range(60f, 95f), rng.Range(-L / 2, L / 2), rng.Range(18f, 30f), rng.Range(18f, 26f), "#5F8F5A");
            if (landmark)
            {
                // Basey church: an old coral-stone church with a square bell tower
                float cx = BL + 9f;
                b.Box("paint", "#B8A98A", 10f, 8f, 18f, cx + 3f, SY + 4f, 0);
                b.Box("paint", "#A59A86", 0.5f, 2.6f, 7f, cx - 2.1f, SY + 9.2f, 0);
                b.Box("paint", "#B8A98A", 4.2f, 14f, 4.2f, cx - 0.2f, SY + 7f, -7.4f);
                b.Box("paint", "#8D7B68", 4.6f, 0.4f, 4.6f, cx - 0.2f, SY + 14.2f, -7.4f);
                b.Box("glass", "#2B3440", 0.05f, 1.6f, 1.2f, cx - 2.32f, SY + 11.6f, -7.4f);
                b.Box("paint", "#5A3A22", 0.06f, 3.4f, 2.4f, cx - 2.12f, SY + 1.7f, 0);
                b.Box("paint", "#C9A227", 0.14f, 1.3f, 0.16f, cx - 2.1f, SY + 11.2f, 0);
                b.Box("paint", "#C9A227", 0.14f, 0.16f, 0.8f, cx - 2.1f, SY + 11.4f, 0);
            }
        }

        // ------------------------------------------------------------------ Davao City: downtown
        /// <summary>
        /// Downtown Davao: clean, orderly mid-rise blocks, street trees and lamps. Designs 0..3 city blocks,
        /// 4 People's Park (the landmark: its dome and sculpture garden behind a low fence), 5 the SPEED
        /// LIMIT 40 sign where the zone begins, 6 the END sign.
        /// </summary>
        public static void Poblacion(MeshBuilder b, GameRandom rng, int design)
        {
            bool park = design == RouteSections.DvParkDesign;
            foreach (float side in Sides)
            {
                if (park && side < 0) PeoplesPark(b, rng);
                else { Blocks(b, rng, side, -L / 2, L / 2, design % 2 == 0 ? new[] { 9f, 12f, 16f, 20f } : new[] { 8f, 11f, 14f }, city: true); Skyline(b, rng, side); }
                for (int k = 0; k < 2; k++) Tree(b, rng, side * (R + 1.5f), -12f + k * 24f + rng.Range(-2f, 2f), 0.8f);
                StreetLamp(b, side, -10f, R + 0.6f);                                                                            // well-lit streets: a lamp every 20 m each side
                StreetLamp(b, side, 10f, R + 0.6f);
                SceneryCities.Pedestrians(b, rng, side, R + 0.8f, BL - 0.6f, rng.Int(1, 3));
            }
            if (design == RouteSections.DvZoneStart) { PostSign(b, "speed_limit_sign", R + 1.4f, -4f, 1.5f, 1.9f, 1.4f); PostSign(b, "speed_limit_sign", -(R + 1.4f), -4f, 1.5f, 1.9f, 1.4f); }
            if (design == RouteSections.DvZoneEnd) { PostSign(b, "speed_end_sign", R + 1.4f, -4f, 1.5f, 1.9f, 1.4f); PostSign(b, "speed_end_sign", -(R + 1.4f), -4f, 1.5f, 1.9f, 1.4f); }
            if (design == 1) PostSign(b, "durian_sign", R + 1.4f, 9f, 2.2f, 1.2f, 1.6f);
            if (rng.Chance(0.4)) VendorBuilder.Random(b, rng, EnvironmentKind.Davao, rng.Chance(0.5) ? -1f : 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            // (Mount Apo stands on the horizon: MayonBackdrop with Apo set)
        }

        /// <summary>People's Park: a low fence, trees, the big white dome and the sculptures of its garden.</summary>
        private static void PeoplesPark(MeshBuilder b, GameRandom rng)
        {
            float fx = -(BL + 0.4f);
            b.Box("paint", "#E9E4D4", 0.3f, 0.6f, L - 0.2f, fx, SY + 0.3f, 0);
            for (float z = -L / 2 + 1f; z < L / 2; z += 2.5f) b.Box("paint", "#33353A", 0.05f, 0.9f, 0.05f, fx, SY + 1.05f, z);
            b.Box("paint", "#33353A", 0.05f, 0.05f, L - 0.2f, fx, SY + 1.45f, 0);
            b.Box("paint", "#6A994E", 30f, 0.04f, L, -(BL + 15.5f), SY + 0.01f, 0);                                    // the lawn
            b.Sphere("paint", "#F4F1E8", 9f, -(BL + 20f), SY, 2f, 10, 1f, 0.75f, 1f);                                  // the dome
            b.Box("paint", "#D9D2C0", 3f, 3f, 3f, -(BL + 11.6f), SY + 1.5f, 2f);                                        // its entrance
            for (int i = 0; i < 4; i++)
            {
                // sculptures of the park's garden: tall abstract figures on plinths
                float sx = -(BL + 4f + i % 2 * 3f), sz = -15f + i * 9f;
                b.Box("paint", "#BDB6A8", 1f, 0.8f, 1f, sx, SY + 0.4f, sz);
                b.Cylinder("paint", rng.Pick(new[] { "#8A6A44", "#4F7731", "#CA7F3F" }), 0.2f, 0.4f, 2.6f, 6, sx, SY + 2.1f, sz);
                b.Sphere("paint", rng.Pick(new[] { "#8A6A44", "#4F7731", "#CA7F3F" }), 0.5f, sx, SY + 3.6f, sz, 6, 1f, 1.2f, 1f);
            }
            for (int i = 0; i < 4; i++) Tree(b, rng, -(BL + rng.Range(6f, 26f)), rng.Range(-L / 2 + 2, L / 2 - 2), rng.Range(1f, 1.3f));
            // the park at night: globe lamps along the paths, the dome lit from below, fairy lights in the trees
            for (int i = 0; i < 4; i++)
            {
                float lx = -(BL + 3f + (i % 2) * 9f), lz = -16f + i * 10f;
                b.Cylinder("paint", "#33353A", 0.06f, 0.08f, 3.2f, 6, lx, SY + 1.6f, lz);
                b.Sphere("paint", "#E8E4DA", 0.28f, lx, SY + 3.35f, lz, 6);
                b.Sphere("nightglow", "#FFF0C8", 0.31f, lx, SY + 3.35f, lz, 6);
                NightKit.Pool(b, lx, SY + 0.03f, lz, 3.2f);
            }
            for (int k = 0; k < 16; k++)
            {
                double a = k * Math.PI * 2 / 16;
                b.Box("nightglow", k % 2 == 0 ? "#FFE4A3" : "#3FE0FF", 0.5f, 0.3f, 0.5f, -(BL + 20f) + (float)Math.Cos(a) * 9.2f, SY + 0.2f, 2f + (float)Math.Sin(a) * 9.2f);
            }
            for (int t = 0; t < 3; t++)
            {
                float tx = -(BL + 7f + t * 7f), tz = rng.Range(-14f, 14f);
                Tree(b, rng, tx, tz, 1.1f);
                for (int k = 0; k < 10; k++)
                    b.Box("nightglow", Neon[(k + t) % Neon.Length], 0.12f, 0.12f, 0.12f, tx + rng.Range(-1.6f, 1.6f), SY + rng.Range(3.2f, 5.4f), tz + rng.Range(-1.6f, 1.6f));
            }
            b.Box("paint", "#1F4D3A", 0.1f, 0.9f, 5f, fx - 0.2f, SY + 2.2f, -8f);                                       // PEOPLE'S PARK board
            b.Box("glow", "#FFD166", 0.11f, 0.15f, 4.6f, fx - 0.21f, SY + 2.5f, -8f);
        }

        // ------------------------------------------------------------------ Davao City: Bankerohan's fruit stalls
        /// <summary>
        /// Bankerohan: a row of fruit stalls under tarps with heaps of durian, pomelo, marang and lanzones,
        /// low houses behind. Landmark: a giant durian on a plinth.
        /// </summary>
        public static void Prutasan(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float side in Sides)
            {
                bool statue = landmark && side > 0;
                float z = -L / 2 + 2f;
                while (z < L / 2 - 4f)
                {
                    if (statue && Math.Abs(z) < 8f) { z += 6f; continue; }
                    FruitStall(b, rng, side, z + 2.4f);
                    z += rng.Range(5.6f, 7.5f);
                }
                Blocks(b, rng, side, -L / 2, L / 2, new[] { 6f, 8f }, city: true);
                SceneryCities.Pedestrians(b, rng, side, R + 0.8f, BL - 2.4f, rng.Int(1, 3));
                StreetLamp(b, side, side < 0 ? -10f : 10f, R + 0.6f);
            }
            if (rng.Chance(0.4)) b.Append(RouteProps.Kariton(rng.Int(0, 2)), new V3(-(BL - 1.4f), SY, rng.Range(-10f, 10f)), Rot.None, 1f);
            if (landmark)
            {
                // the durian monument: a giant spiky durian on a round plinth
                float cx = BL + 4.5f;
                b.Cylinder("paint", "#D9D2C0", 2.2f, 2.4f, 1.2f, 10, cx, SY + 0.6f, 0);
                Durian(b, cx, SY + 3.6f, 0, 2.4f, 14);
            }
        }

        /// <summary>A durian (spikes as small cones); r is its radius.</summary>
        private static void Durian(MeshBuilder b, float x, float y, float z, float r, int spikes)
        {
            b.Sphere("paint", "#7D8A4A", r, x, y, z, 7, 1f, 1.1f, 1f);
            for (int k = 0; k < spikes; k++)
            {
                double phi = Math.Acos(1 - 2 * (k + 0.5) / spikes), th = Math.PI * (1 + Math.Sqrt(5)) * k;
                float nx = (float)(Math.Sin(phi) * Math.Cos(th)), ny = (float)Math.Cos(phi), nz = (float)(Math.Sin(phi) * Math.Sin(th));
                float pitch = (float)Math.Acos(ny), yaw = (float)Math.Atan2(nx, nz);
                b.Cylinder("paint", "#4F7731", 0f, r * 0.22f, r * 0.4f, 4, x + nx * r * 1.02f, y + ny * r * 1.1f, z + nz * r * 1.02f, new Rot(pitch, yaw, 0));
            }
        }

        private static void FruitStall(MeshBuilder b, GameRandom rng, float side, float z)
        {
            float x = side * (BL - 1.2f);
            b.Box("paint", "#8A6A44", 1.6f, 0.8f, 3.6f, x, SY + 0.4f, z);                                               // table
            foreach (float e in Sides) foreach (float f in Sides) b.Box("paint", "#6B5034", 0.07f, 2.6f, 0.07f, x + f * 0.8f, SY + 1.3f, z + e * 1.8f);
            b.Box("paint", rng.Pick(new[] { "#2E86AB", "#E76F51", "#F4D35E", "#2A9D8F" }), 2.1f, 0.05f, 4.2f, x, SY + 2.65f, z, new Rot(0, 0, side * 0.12f)); // tarp
            // a bare bulb hanging under the tarp: the stalls stay open into the night
            b.Box("paint", "#2B2B2B", 0.02f, 0.5f, 0.02f, x, SY + 2.35f, z);
            b.Sphere("paint", "#E8E4DA", 0.1f, x, SY + 2.05f, z, 5);
            b.Sphere("nightglow", "#FFD98A", 0.13f, x, SY + 2.05f, z, 5);
            NightKit.Pool(b, x, SY + 0.9f, z, 1.7f);
            for (int i = 0; i < 4; i++)
            {
                float fz = z - 1.3f + i * 0.85f, fy = SY + 0.95f;
                switch ((i + rng.Int(0, 3)) % 4)
                {
                    case 0: Durian(b, x, fy, fz, 0.22f, 6); break;
                    case 1: b.Sphere("paint", "#C5D86D", 0.25f, x, fy, fz, 6, 1f, 0.9f, 1f); break;          // pomelo
                    case 2: b.Sphere("paint", "#9C7A3C", 0.2f, x, fy, fz, 6, 1f, 1.2f, 1f); break;           // marang
                    default: for (int k = 0; k < 4; k++) b.Sphere("paint", "#D4B483", 0.08f, x + (k % 2) * 0.12f - 0.06f, fy + (k / 2) * 0.1f, fz, 4, 1f, 1f, 1f); break; // lanzones
                }
            }
        }
    }
}

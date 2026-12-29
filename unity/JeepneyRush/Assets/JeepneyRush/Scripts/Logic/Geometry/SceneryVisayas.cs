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
        private const string Concrete = "#B9B4A8", ConcreteDark = "#A39A8C", Steel = "#9AA3B2", SteelDark = "#7D8590";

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

        /// <summary>A row of city buildings along one side, from z0 to z1.</summary>
        private static void Blocks(MeshBuilder b, GameRandom rng, float side, float z0, float z1, float[] heights)
        {
            float z = z0;
            while (z < z1 - 2f)
            {
                float w = Math.Min(rng.Range(8f, 12f), z1 - z);
                float h = rng.Pick(heights), d = rng.Range(9f, 13f), cx = side * (BL + 0.6f + d / 2);
                SceneryBuilder.FacadeBox(b, "tex:facade|" + rng.Pick(SceneryBuilder.Walls), d, h, w - 0.3f, cx, SY + h / 2, z + w / 2, 6f);
                NightKit.Windows(b, rng, side * (BL + 0.6f), side < 0, z + w / 2, w - 1.2f, SY + 4.5f, h - 5f);
                // ground-floor awning
                b.Box("paint", rng.Pick(new[] { "#2A9D8F", "#E76F51", "#457B9D", "#F4A261", "#8D99AE" }), 1.4f, 0.08f, w - 1f, side * (BL - 0.1f), SY + 3.1f, z + w / 2, new Rot(0, 0, side * 0.12f));
                z += w;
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
        /// 0 the Leyte abutment, 1 the Samar abutment, 2..5 the four slices of the steel arch truss,
        /// 6..7 ordinary concrete spans. Slice-local z runs −20..20 (u − 20 into the slice).
        /// </summary>
        public static void SanJuanico(MeshBuilder b, GameRandom rng, int design)
        {
            float z0 = -L / 2, z1 = L / 2;
            float wet0 = z0, wet1 = z1; // the part of the slice over the water
            if (design == RouteSections.SjLeyteEnd) wet0 = z0 + RouteSections.SpanFrom;
            if (design == RouteSections.SjSamarEnd) wet1 = z1 - RouteSections.SpanFrom;
            const float W = BL + 0.5f; // the deck's half width: the lanes and the two walkways

            // ---- the deck: a concrete slab under the road and walkways, girders beneath, parapets on top
            b.Box("paint", Concrete, W * 2, 1.2f, z1 - z0, 0, -0.14f - 0.6f, 0);                                      // top 14 cm under the road: never fights it
            foreach (float gx in new[] { -4.2f, 0f, 4.2f }) b.Box("paint", ConcreteDark, 1f, 1.6f, z1 - z0, gx, -1.34f - 0.8f, 0);
            foreach (float s in Sides)
            {
                float px = s * (W - 0.12f);
                b.Box("paint", "#DED5CB", 0.24f, 1.05f, z1 - z0 - 0.1f, px, SY + 0.52f, 0);                            // parapet (39.9 m: no seam fighting the next slice)
                b.Box("paint", "#C9C2B2", 0.32f, 0.1f, z1 - z0 - 0.1f, px, SY + 1.08f, 0);                              // its cap
                b.Box("paint", "#E6E1D3", 0.06f, 0.5f, z1 - z0 - 0.1f, s * (W + 0.03f), -0.6f, 0);                     // fascia on the slab's edge
            }
            // lamp posts on alternate sides
            foreach (float s in Sides)
            {
                float lz = s < 0 ? -10f : 10f, lx = s * (W - 0.4f);
                b.Cylinder("paint", "#7D8590", 0.07f, 0.1f, 7f, 6, lx, SY + 3.5f, lz);
                b.Box("paint", "#7D8590", 1.6f, 0.08f, 0.1f, lx - s * 0.8f, SY + 7f, lz);
                b.Box("glow", "#FFF1C1", 0.55f, 0.1f, 0.26f, lx - s * 1.5f, SY + 6.92f, lz);
                NightKit.Pool(b, lx - s * 1.5f, SY + 0.02f, lz, 3.2f);
            }

            // ---- piers: two round columns on a footing, a cap under the girders (none on the abutment's land)
            const float pz = 0f;
            if (design >= RouteSections.SjSlotted)
            {
                b.Box("paint", ConcreteDark, W * 2 - 1f, 1f, 2.2f, 0, -2.95f, pz);                                       // pier cap
                foreach (float cx in new[] { -3.6f, 3.6f }) b.Cylinder("paint", Concrete, 0.9f, 0.9f, D - 2f, 8, cx, -3.4f - (D - 2f) / 2f + 0.5f, pz);
                b.Box("paint", ConcreteDark, W * 2 - 2f, 1.2f, 3.4f, 0, -D + 0.3f, pz);                                    // footing at the waterline
            }

            // ---- the steel arch truss of the main span: through-arch, the deck passes between its ribs
            if (design >= RouteSections.SjArch && design < RouteSections.SjSlotted) ArchSlice(b, design - RouteSections.SjArch, W);

            // ---- the abutments: the deck ends on a concrete wall, the shore slopes down into the strait
            if (design == RouteSections.SjLeyteEnd || design == RouteSections.SjSamarEnd)
            {
                float e = design == RouteSections.SjLeyteEnd ? -1f : 1f;              // −1: land is behind (−z)
                float edge = e < 0 ? wet0 : wet1;
                const float wide = 120f, run = 26f;
                float ang = (float)Math.Atan2(D + 3f, run), len = (float)Math.Sqrt((D + 3f) * (D + 3f) + run * run), th = 4f;
                float mz = edge - e * run / 2, my = -(D + 3f) / 2 - 0.05f;
                float a = e < 0 ? ang : -ang;
                var n = new Rot(a, 0, 0).Apply(new V3(0, 1, 0));
                b.Box("paint", "#6E8F5E", wide * 2, th, len, 0, my - n.Y * th / 2, mz - n.Z * th / 2, new Rot(a, 0, 0));        // the grassy shore
                b.Box("paint", "#A59A86", wide * 2, 0.4f, 7f, 0, -D + 0.15f, edge - e * (run * (D - 1f) / (D + 3f)));         // rocks at the waterline
                b.Box("paint", Concrete, W * 2 + 2f, D + 2f, 1.6f, 0, -0.16f - (D + 2f) / 2, edge - e * 0.4f);                  // abutment wall
                // trees on the shore beside the bridge, and the welcome sign on the land end
                for (int i = 0; i < 8; i++)
                {
                    float x = (i % 2 == 0 ? -1f : 1f) * rng.Range(W + 6f, 50f), t = rng.Range(0.05f, 0.35f);
                    float tz = edge - e * run * t, ty = -(D + 3f) * t;
                    if (rng.Chance(0.5)) SceneryProvinces.CoconutTree(b, rng, x, ty - SY, tz, rng.Range(6f, 9f));
                    else b.Sphere("paint", Leaves[rng.Int(0, 2)], rng.Range(1f, 1.8f), x, ty + 0.4f, tz, 6, 1.3f, 0.8f, 1.2f);
                }
                if (e < 0)
                {
                    PostSign(b, "sanjuanico_sign", R + 1.6f, z0 + 6f, 2.6f, 1.6f, 1.6f);
                    PostSign(b, "sanjuanico_sign", -(R + 1.6f), z0 + 6f, 2.6f, 1.6f, 1.6f);
                }
            }

            // ---- out on the strait: islets and a fishing bangka or two (on the water, away from the bridge)
            if (design >= RouteSections.SjSlotted || design == RouteSections.SjSamarEnd)
            {
                foreach (float s in Sides)
                {
                    if (rng.Chance(0.5))
                    {
                        float ix = s * rng.Range(55f, 110f), iz = rng.Range(-L / 2, L / 2), ir = rng.Range(6f, 14f);
                        b.Sphere("paint", "#4E7D3A", ir, ix, -D - ir * 0.25f, iz, 7, 1.3f, 0.6f, 1.1f);
                        for (int k = 0; k < 2; k++) SceneryProvinces.CoconutTree(b, rng, ix + rng.Range(-ir * 0.5f, ir * 0.5f), -D + ir * 0.2f, iz + rng.Range(-ir * 0.4f, ir * 0.4f), rng.Range(5f, 7f));
                    }
                    if (rng.Chance(0.35))
                    {
                        b.Push(new V3(0, -D, 0), Rot.None);
                        SceneryProvinces.Bangka(b, rng, s * rng.Range(18f, 45f), rng.Range(-L / 2 + 4f, L / 2 - 4f), rng.Range(0f, 6.28f));
                        b.Pop();
                    }
                }
            }
        }

        /// <summary>Height of the arch's top chord above the deck, t = 0..1 along the 160 m main span.</summary>
        public static float ArchHeight(float t) => 4f * ArchRise * t * (1f - t);
        public const float ArchRise = 21f;

        private static void ArchSlice(MeshBuilder b, int a, float w)
        {
            float span = RouteSections.ArchLength;
            float X = w + 0.45f; // the ribs stand just outside the parapets
            const float step = 5f;
            for (float z = -L / 2; z < L / 2 - 0.01f; z += step)
            {
                float u0 = a * L + z + L / 2, u1 = u0 + step;
                float h0 = ArchHeight(u0 / span), h1 = ArchHeight(u1 / span);
                foreach (float s in Sides)
                {
                    float x = s * X;
                    Member(b, Steel, 0.55f, new V3(x, SY + h0, z), new V3(x, SY + h1, z + step));                         // top chord
                    Member(b, SteelDark, 0.45f, new V3(x, SY + 0.2f, z), new V3(x, SY + 0.2f, z + step));                  // bottom chord at deck level
                    if (h0 > 0.8f) Member(b, Steel, 0.22f, new V3(x, SY + 0.2f, z), new V3(x, SY + h0, z));                // vertical
                    if (h1 > 0.8f) Member(b, Steel, 0.16f, new V3(x, SY + 0.2f, z), new V3(x, SY + h1, z + step));         // diagonal
                }
                // overhead bracing across the road, only where it is well above the traffic
                float hm = Math.Min(h0, h1);
                if (hm > 8f)
                {
                    Member(b, SteelDark, 0.3f, new V3(-X, SY + hm, z), new V3(X, SY + hm, z));
                    if (((int)(z / step) & 1) == 0) Member(b, SteelDark, 0.18f, new V3(-X, SY + hm, z), new V3(X, SY + Math.Min(h1, hm), z + step));
                }
            }
        }

        /// <summary>A square steel member from p to q.</summary>
        private static void Member(MeshBuilder b, string color, float t, V3 p, V3 q)
        {
            float dx = q.X - p.X, dy = q.Y - p.Y, dz = q.Z - p.Z;
            float len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (len < 0.01f) return;
            float yaw = (float)Math.Atan2(dx, dz), pitch = -(float)Math.Asin(dy / len);
            b.Box("paint", color, t, t, len, (p.X + q.X) / 2, (p.Y + q.Y) / 2, (p.Z + q.Z) / 2, new Rot(pitch, yaw, 0));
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
                else Blocks(b, rng, side, -L / 2, L / 2, design % 2 == 0 ? new[] { 9f, 12f, 16f, 20f } : new[] { 8f, 11f, 14f });
                for (int k = 0; k < 2; k++) Tree(b, rng, side * (R + 1.5f), -12f + k * 24f + rng.Range(-2f, 2f), 0.8f);
                StreetLamp(b, side, 0f, R + 0.6f);
                SceneryCities.Pedestrians(b, rng, side, R + 0.8f, BL - 0.6f, rng.Int(1, 3));
            }
            if (design == RouteSections.DvZoneStart) { PostSign(b, "speed_limit_sign", R + 1.4f, -4f, 1.5f, 1.9f, 1.4f); PostSign(b, "speed_limit_sign", -(R + 1.4f), -4f, 1.5f, 1.9f, 1.4f); }
            if (design == RouteSections.DvZoneEnd) { PostSign(b, "speed_end_sign", R + 1.4f, -4f, 1.5f, 1.9f, 1.4f); PostSign(b, "speed_end_sign", -(R + 1.4f), -4f, 1.5f, 1.9f, 1.4f); }
            if (design == 1) PostSign(b, "durian_sign", R + 1.4f, 9f, 2.2f, 1.2f, 1.6f);
            if (rng.Chance(0.4)) VendorBuilder.Random(b, rng, EnvironmentKind.Davao, rng.Chance(0.5) ? -1f : 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            // Mount Apo behind the city now and then
            if (design == 0 || design == 3) SceneryProvinces.Mountain(b, -rng.Range(150f, 190f), rng.Range(-L / 2, L / 2), 70f, 60f, "#6E8FB5");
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
                Blocks(b, rng, side, -L / 2, L / 2, new[] { 6f, 8f });
                SceneryCities.Pedestrians(b, rng, side, R + 0.8f, BL - 2.4f, rng.Int(1, 3));
            }
            if (design == 0) SceneryProvinces.Mountain(b, rng.Range(150f, 190f), rng.Range(-L / 2, L / 2), 70f, 60f, "#6E8FB5"); // Mount Apo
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

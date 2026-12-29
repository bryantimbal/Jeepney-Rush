using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Sa Aming Nayon road events: the videoke party (the singer and the dancers in the curb lane, and
    /// their tent beside the road), the bayanihan (neighbours carrying an aparador, or a whole bahay
    /// kubo, across the road), street basketball (a kid running after the ball, and the hoop nailed to a
    /// post at the roadside) and palay drying on nets over the curb lane and the shoulder. Each model is
    /// centred on the curb lane (x = 0 there, +x toward the roadside), feet on the ground, +Z ahead.
    /// </summary>
    public static class NayonEvents
    {
        private const float HalfPi = (float)(Math.PI / 2);
        private static readonly float[] Sides = { -1f, 1f };
        private const string Bamboo = "#B8A05A", BambooDark = "#8F7A3E";
        private const string Salakot = "#C9A45C";

        private static void Person(MeshBuilder b, int i, float x, float z, float yaw, bool armUp = true, float scale = 1f, float y = 0f)
        {
            b.Push(new V3(x, y, z), new Rot(0, yaw, 0), scale);
            PropBuilder.AddPerson(b, ((i % PropBuilder.PersonVariants) + PropBuilder.PersonVariants) % PropBuilder.PersonVariants, false, armUp);
            b.Pop();
        }

        /// <summary>A farmer under a wide salakot.</summary>
        private static void Farmer(MeshBuilder b, int i, float x, float z, float yaw, bool rake)
        {
            b.Push(new V3(x, 0, z), new Rot(0, yaw, 0));
            PropBuilder.AddPerson(b, i, false, false);
            b.Cylinder("paint", Salakot, 0f, 0.4f, 0.17f, 12, 0, 1.63f, 0);
            if (rake)
            {
                // kalaykay: a long wooden rake held out in front, its head on the grain
                b.Box("paint", "#8D6E4F", 0.05f, 0.05f, 1.9f, 0.2f, 0.75f, 0.85f, new Rot(0.55f, 0, 0));
                b.Box("paint", "#6B4F35", 0.7f, 0.08f, 0.08f, 0.2f, 0.05f, 1.65f);
                b.Box("paint", "#C68642", 0.11f, 0.4f, 0.12f, 0.27f, 1.05f, 0.18f, new Rot(-0.9f, 0, 0)); // arm on the handle
            }
            b.Pop();
        }

        // ------------------------------------------------------------------ videoke party
        public const int VideokeVariants = 2;

        /// <summary>
        /// The singer (mic in hand, a bit tipsy) and the dancers, spilling from the tent into the curb
        /// lane. About 2 m by 2.8 m.
        /// </summary>
        public static MeshData Videoke(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(1300 + v);
            // the singer at the roadside edge of the lane, leaning, the microphone up at the mouth
            b.Push(new V3(0.65f, 0, 0.2f), new Rot(0, -HalfPi + 0.5f, 0.08f));
            PropBuilder.AddPerson(b, 3 + v, false, true);
            b.Cylinder("paint", "#1B1B1B", 0.03f, 0.02f, 0.22f, 6, 0.27f, 1.6f, 0.12f, new Rot(0.6f, 0, 0));
            b.Sphere("paint", "#3D3D3D", 0.045f, 0.27f, 1.72f, 0.2f, 6);
            b.Pop();
            // the dancers: arms up, swaying
            for (int i = 0; i < 3 + v; i++)
            {
                float x = rng.Range(-0.8f, 0.3f), z = -1.1f + i * 0.75f + rng.Range(-0.15f, 0.15f);
                Person(b, 5 + i * 2 + v, x, z, rng.Range(-1.2f, 1.2f) + HalfPi, true);
            }
            // a towel swung over the head, a bottle of gin, a kid dancing too
            b.Box("paint", "#F4F1E8", 0.08f, 0.04f, 0.6f, -0.5f, 1.95f, -0.4f, new Rot(0.3f, 0, 0.4f));
            b.Cylinder("paint", "#2E7D4F", 0.04f, 0.04f, 0.22f, 6, 0.85f, 0.11f, -0.9f);
            Person(b, 6 + v, 0.15f, 1.1f, -HalfPi, true, 0.62f);
            return b.Data;
        }

        /// <summary>
        /// The party's tent beside the road: a tarp on bamboo poles, the videoke machine with its glowing
        /// screen and two speakers facing the road, a table of bottles and pulutan, monobloc chairs, a
        /// cooler, a string of bulbs and banderitas strung across the road high above the lanes.
        /// Decoration: from 2.9 m right of the curb lane's centre (off the lanes) and high overhead.
        /// </summary>
        public static MeshData VideokeTent(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(1350 + v);
            const float x0 = 3.1f, x1 = 6.9f, zh = 2.2f;
            string tarp = v == 0 ? "#1F6FB2" : "#E63946";
            foreach (float x in new[] { x0, x1 }) foreach (float z in new[] { -zh, zh }) b.Cylinder("paint", Bamboo, 0.06f, 0.07f, 2.5f, 6, x, 1.25f, z);
            b.Box("paint", tarp, x1 - x0 + 0.5f, 0.06f, zh * 2 + 0.5f, (x0 + x1) / 2, 2.55f, 0, new Rot(0, 0, -0.06f));
            b.Box("paint", Palette.Shade(tarp, 0.8f), 0.04f, 0.35f, zh * 2 + 0.5f, x0 - 0.22f, 2.4f, 0); // valance toward the road
            // the videoke machine: cabinet, screen (glows), song book, two big speakers
            float mx = x1 - 0.5f;
            b.Box("paint", "#1B1B1B", 0.55f, 1.15f, 0.7f, mx, 0.58f, 0);
            b.Box("glow", "#4FC3F7", 0.03f, 0.42f, 0.55f, mx - 0.29f, 0.92f, 0);
            b.Box("glow", "#FFD166", 0.035f, 0.06f, 0.4f, mx - 0.3f, 0.78f, 0);
            b.Box("paint", "#E63946", 0.04f, 0.12f, 0.5f, mx - 0.29f, 0.5f, 0);
            foreach (float s in Sides)
            {
                b.Box("paint", "#2B2B2B", 0.5f, 0.95f, 0.5f, mx, 0.48f, s * 1.2f);
                b.Sphere("paint", "#111111", 0.16f, mx - 0.26f, 0.62f, s * 1.2f, 8, 0.3f, 1f, 1f);
                b.Sphere("paint", "#111111", 0.08f, mx - 0.26f, 0.3f, s * 1.2f, 8, 0.3f, 1f, 1f);
            }
            // the table: bottles, a plate of pulutan, ice in a bucket
            float tx = (x0 + x1) / 2 - 0.3f;
            b.Box("paint", "#8D6E4F", 1.0f, 0.06f, 1.6f, tx, 0.75f, -0.6f);
            foreach (float s in Sides) b.Box("paint", "#6B4F35", 0.05f, 0.75f, 0.05f, tx + s * 0.42f, 0.37f, -0.6f);
            for (int i = 0; i < 6; i++) b.Cylinder("paint", i % 2 == 0 ? "#2E7D4F" : "#6B3A1F", 0.04f, 0.04f, 0.24f, 6, tx + rng.Range(-0.35f, 0.35f), 0.9f, -0.6f + rng.Range(-0.6f, 0.6f));
            b.Cylinder("paint", "#E8742A", 0.16f, 0.13f, 0.05f, 10, tx, 0.8f, -1.1f);
            b.Cylinder("paint", "#9EA1A6", 0.14f, 0.12f, 0.22f, 8, tx + 0.25f, 0.89f, -0.1f);
            // monobloc chairs, an audience, the cooler
            for (int i = 0; i < 4; i++)
            {
                float cx = x0 + 0.6f + (i % 2) * 2.1f, cz = -1.6f + (i / 2) * 2.4f;
                string pc = i % 2 == 0 ? "#F8F9FA" : "#E63946";
                b.Box("paint", pc, 0.45f, 0.05f, 0.45f, cx, 0.45f, cz);
                b.Box("paint", pc, 0.45f, 0.45f, 0.05f, cx, 0.7f, cz + 0.22f);
                foreach (float sx in Sides) foreach (float sz in Sides) b.Box("paint", pc, 0.04f, 0.45f, 0.04f, cx + sx * 0.2f, 0.22f, cz + sz * 0.2f);
                if (i < 3) { b.Push(new V3(cx, 0.45f, cz), new Rot(0, (float)Math.PI + (i == 1 ? 0.6f : 0f), 0)); PropBuilder.AddPerson(b, 1 + i * 2 + v, true, i == 2); b.Pop(); }
            }
            b.Box("paint", "#1D4ED8", 0.6f, 0.45f, 0.4f, x0 + 0.4f, 0.23f, 1.3f);
            b.Box("paint", "#F8F9FA", 0.62f, 0.06f, 0.42f, x0 + 0.4f, 0.48f, 1.3f);
            // a string of bulbs along the front of the tent (lit at night)
            for (int i = 0; i < 7; i++) b.Sphere("nightglow", "#FFE8A3", 0.06f, x0 - 0.2f, 2.28f - (float)Math.Abs(Math.Sin(i * 0.9f)) * 0.08f, -zh + i * (zh * 2 / 6f), 6);
            NightKit.Pool(b, (x0 + x1) / 2 + 0.3f, 0.02f, 0, 2.4f);
            // banderitas strung across the road, high above both lanes, to a bamboo pole on the far side
            const float far = -9.2f, hy = 5.4f;
            b.Cylinder("paint", Bamboo, 0.07f, 0.09f, hy + 0.3f, 6, far, (hy + 0.3f) / 2, 0.4f);
            b.Cylinder("paint", Bamboo, 0.07f, 0.09f, hy + 0.3f, 6, x0 - 0.1f, (hy + 0.3f) / 2, 0.4f);
            string[] flags = { "#E63946", "#FFD166", "#1D4ED8", "#06D6A0", "#F8F9FA", "#F15BB5" };
            foreach (float zz in new[] { -0.4f, 1.2f })
            {
                b.Box("paint", "#F4F1E8", x0 - far, 0.015f, 0.015f, (x0 + far) / 2, hy - 0.35f + (zz > 0 ? 0.2f : 0f), zz);
                int n = 0;
                for (float x = far + 0.4f; x < x0 - 0.2f; x += 0.42f, n++)
                {
                    float sag = 0.35f * (float)Math.Sin((x - far) / (x0 - far) * Math.PI);
                    float y = hy - 0.35f + (zz > 0 ? 0.2f : 0f) - sag;
                    var tri = new[] { new V3(x - 0.15f, y, zz), new V3(x + 0.15f, y, zz), new V3(x, y - 0.32f, zz) };
                    string c = flags[(n + (zz > 0 ? 3 : 0)) % flags.Length];
                    b.QuadColor("paint", c, tri[0], tri[1], tri[2], tri[2], new V3(0, 0, -1));
                    b.QuadColor("paint", c, tri[1], tri[0], tri[2], tri[2], new V3(0, 0, 1));
                }
            }
            return b.Data;
        }

        // ------------------------------------------------------------------ bayanihan
        public const int BayanihanVariants = 3;

        /// <summary>
        /// Bayanihan: neighbours carrying a load across the road on bamboo poles, walking toward the
        /// roadside (+x). v 0/1: a tall narra aparador with a mirror and a carved crown; v 2: a whole
        /// bahay kubo on its stilts (the classic bayanihan). The barangay tanod walks ahead with a red
        /// flag. About 3.4 m wide, 2.6 m deep.
        /// </summary>
        public static MeshData Bayanihan(int v)
        {
            var b = new MeshBuilder();
            bool kubo = v == 2;
            const float poleY = 1.36f;
            float half = kubo ? 1.7f : 1.55f;
            float[] poles = kubo ? new[] { -1.1f, -0.37f, 0.37f, 1.1f } : new[] { -0.36f, 0.36f };
            foreach (float pz in poles) b.Box("paint", Bamboo, half * 2f + 0.3f, 0.09f, 0.09f, 0, poleY, pz);
            if (kubo)
            {
                b.Push(new V3(0, poleY - 0.02f, 0), new Rot(0, 0.05f, 0), 0.62f);
                SceneryProvinces.BahayKubo(b, 0, 0, -HalfPi);
                b.Pop();
            }
            else
            {
                string wood = v == 0 ? "#7A4A2A" : "#5E3A22";
                b.Box("paint", wood, 1.05f, 1.75f, 0.6f, 0, poleY + 0.92f, 0);                       // the aparador
                b.Box("paint", Palette.Shade(wood, 0.8f), 1.15f, 0.14f, 0.68f, 0, poleY + 1.86f, 0);   // carved crown
                b.Box("paint", Palette.Shade(wood, 0.8f), 0.5f, 0.12f, 0.06f, 0, poleY + 2.0f, -0.28f);
                b.Box("glass", "#BFD7E6", 0.42f, 1.15f, 0.03f, -0.24f, poleY + 1.0f, -0.31f);          // the mirror door
                b.Box("paint", Palette.Shade(wood, 1.15f), 0.42f, 1.15f, 0.03f, 0.25f, poleY + 1.0f, -0.31f);
                b.Box("paint", "#C9A227", 0.04f, 0.1f, 0.03f, 0.02f, poleY + 1.0f, -0.33f);
                b.Box("paint", Palette.Shade(wood, 0.8f), 1.1f, 0.2f, 0.64f, 0, poleY + 0.1f, 0);       // drawer base
            }
            // the carriers under the pole ends (arms up on the poles), all walking toward +x
            int k = 0;
            foreach (float px in kubo ? new[] { -1.45f, -0.55f, 0.55f, 1.45f } : new[] { -1.3f, 1.3f })
                foreach (float pz in poles)
                    Person(b, k++ * 3 + v, px, pz + (pz < 0 ? -0.12f : 0.12f), HalfPi + (k % 2 == 0 ? 0.1f : -0.1f), true);
            // the tanod ahead with a red flag, a kid running alongside
            Person(b, 2, half + 0.7f, -0.8f, HalfPi, true);
            b.Box("paint", "#5C4632", 0.03f, 1.1f, 0.03f, half + 0.98f, 2.0f, -0.8f);
            b.Box("paint", "#C8102E", 0.02f, 0.35f, 0.5f, half + 0.98f, 2.35f, -0.55f);
            Person(b, 7, -half - 0.4f, 0.9f, HalfPi, true, 0.6f);
            return b.Data;
        }

        // ------------------------------------------------------------------ street basketball
        public const int BallKidVariants = 3;
        private static readonly string[] Jerseys = { "#C8102E", "#1D4ED8", "#FFD166" };

        /// <summary>
        /// A kid in a basketball jersey sprinting after the ball, which bounces ahead of him into the
        /// lane (toward −x). The runtime slides him in from the roadside as the jeepney approaches.
        /// </summary>
        public static MeshData BallKid(int v)
        {
            var b = new MeshBuilder();
            b.Push(new V3(0.25f, 0, 0), new Rot(0.2f, -HalfPi, 0), 0.66f);
            PropBuilder.AddPerson(b, 2 + v, false, true);
            b.Box("paint", Jerseys[v % Jerseys.Length], 0.46f, 0.5f, 0.28f, 0, 1.05f, 0);              // jersey over the shirt
            b.Box("paint", "#F8F9FA", 0.16f, 0.16f, 0.01f, 0, 1.12f, 0.145f);                         // his number
            b.Box("paint", "#F8F9FA", 0.16f, 0.16f, 0.01f, 0, 1.12f, -0.145f);
            b.Pop();
            b.Append(EventBuilder.Basketball(), new V3(-0.55f, 0.12f, 0.1f), Rot.None, 1.3f);
            b.Box("paint", "#B79A6E", 0.6f, 0.01f, 0.06f, -0.15f, 0.005f, 0.1f, new Rot(0, 0.2f, 0)); // a scuff in the dust
            return b.Data;
        }

        /// <summary>
        /// The street court: a hoop and a plywood backboard nailed to a post on the shoulder, facing the
        /// road, the other players waiting on the shoulder, slippers set down as the goal line.
        /// Decoration: from 2.3 m right of the curb lane's centre (off the lanes).
        /// </summary>
        public static MeshData StreetHoop(int v)
        {
            var b = new MeshBuilder();
            const float px = 3.6f;
            b.Box("paint", "#6B4F35", 0.16f, 3.3f, 0.16f, px, 1.65f, 0);                                    // coconut-lumber post
            b.Box("paint", "#C9B48A", 0.05f, 0.85f, 1.2f, px - 0.12f, 3.0f, 0);                              // plywood backboard
            b.Box("paint", "#E63946", 0.055f, 0.32f, 0.45f, px - 0.13f, 2.92f, 0);                           // painted square
            var ring = new[] { new V2(0.2f, -0.02f), new V2(0.24f, -0.02f), new V2(0.24f, 0.02f), new V2(0.2f, 0.02f), new V2(0.2f, -0.02f) };
            b.Lathe("paint", "#FF7F11", ring, 12, px - 0.42f, 2.75f, 0, default, false);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * (float)(Math.PI * 2);
                b.Box("paint", "#F4F1E8", 0.015f, 0.32f, 0.015f, px - 0.42f + (float)Math.Cos(a) * 0.19f, 2.58f, (float)Math.Sin(a) * 0.19f); // net
            }
            // teammates on the shoulder waiting for the ball (kids), one waving at the jeepney
            Person(b, 4 + v, 2.4f, -1.4f, -HalfPi, true, 0.66f);
            Person(b, 1 + v, 2.9f, 1.3f, -HalfPi + 0.4f, false, 0.7f);
            Person(b, 6 + v, 3.1f, -2.6f, -HalfPi - 0.3f, v % 2 == 0, 0.62f);
            // tsinelas set down on the dirt as the goal line
            foreach (float z in new[] { -0.9f, 0.9f })
                foreach (float dz in new[] { -0.08f, 0.08f }) b.Box("paint", "#1D4ED8", 0.24f, 0.02f, 0.09f, 2.3f, 0.01f, z + dz);
            return b.Data;
        }

        // ------------------------------------------------------------------ palay drying on the road
        public const int PalayVariants = 2;

        /// <summary>
        /// Palay drying on the road: golden grain spread thin on nylon nets over the curb lane and the
        /// shoulder (from 1.5 m left of the lane's centre to 3.6 m right of it), raked into furrows, the
        /// corners held down with stones, a branch laid at the edge as a warning, farmers under salakot
        /// raking it on the shoulder, sacks waiting. 18 m long.
        /// </summary>
        /// <summary>Where the palay's farmers stand (in the palay's frame) and which way they face (radians): two raking, one carrying a sack.</summary>
        public static readonly (float X, float Z, float Yaw, bool Rake)[] PalayFarmers =
        {
            (3.6f - 0.7f, -3.5f, -HalfPi + 0.3f, true),
            (3.6f + 0.9f, 4.5f, -HalfPi - 0.2f, true),
            (3.6f + 1.6f, -6.8f, (float)Math.PI, false),
        };

        /// <summary>
        /// One of the palay's farmers, standing at the origin facing +z: with a kalaykay (rake) held out
        /// in front, or with a sack of grain on the shoulder.
        /// </summary>
        public static MeshData PalayFarmer(int v, int i)
        {
            var b = new MeshBuilder();
            var f = PalayFarmers[i];
            Farmer(b, i == 0 ? 2 + v : i == 1 ? 5 + v : 7, 0, 0, 0, f.Rake);
            if (!f.Rake) b.Box("paint", "#F4F1E8", 0.42f, 0.6f, 0.3f, 0.05f, 1.55f, -0.15f, new Rot(0, 0, 0.3f)); // the sack on the shoulder
            return b.Data;
        }

        public static MeshData Palay(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(1500 + v);
            const float xl = -1.5f, xr = 3.6f, zl = 9f;
            string net = v == 0 ? "#2B6CB0" : "#2E7D4F";
            b.Box("paint", net, xr - xl + 0.3f, 0.01f, zl * 2 + 0.4f, (xl + xr) / 2, 0.006f, 0);              // the nets, edges showing
            b.Box("paint", "#D9B44A", xr - xl - 0.1f, 0.02f, zl * 2 - 0.3f, (xl + xr) / 2, 0.02f, 0);          // the grain
            // raked furrows and darker damp patches
            for (float x = xl + 0.3f; x < xr - 0.2f; x += 0.42f)
                b.Box("paint", "#B8923A", 0.07f, 0.012f, zl * 2 - 0.6f, x + rng.Range(-0.05f, 0.05f), 0.034f, rng.Range(-0.2f, 0.2f));
            for (int i = 0; i < 6; i++) b.FlatEllipse("paint", "#E6C463", rng.Range(xl + 0.6f, xr - 0.6f), 0.036f, rng.Range(-zl + 1, zl - 1), rng.Range(0.4f, 0.8f), rng.Range(0.8f, 1.6f), 10, 0.2f, 1510 + i + v * 7);
            // stones holding the net corners and seams, a leafy branch at the lane-side edge
            for (int i = 0; i < 10; i++) b.Sphere("paint", i % 2 == 0 ? "#8C8378" : "#6E675E", rng.Range(0.12f, 0.2f), i < 5 ? xl + 0.18f : xr + 0.05f, 0.06f, -zl + (i % 5) * (zl / 2f), 6, 1.3f, 0.7f, 1f);
            b.Box("paint", "#5C4632", 0.08f, 0.08f, 2.6f, xl + 0.15f, 0.06f, -zl + 1.6f, new Rot(0, 0.2f, 0));
            for (int i = 0; i < 4; i++) b.Sphere("paint", "#4F8F3A", 0.28f, xl + 0.2f + rng.Range(-0.05f, 0.05f), 0.15f, -zl + 0.8f + i * 0.6f, 6, 1.2f, 0.6f, 1f);
            // the farmers are separate models (PalayFarmers), so they can rake and walk
            for (int i = 0; i < 4; i++) b.Box("paint", i % 2 == 0 ? "#F4F1E8" : "#E8DFC8", 0.45f, 0.65f, 0.32f, xr + 1.2f + (i % 2) * 0.5f, 0.32f, 1.2f + (i / 2) * 0.4f); // filled sacks
            return b.Data;
        }
    }
}

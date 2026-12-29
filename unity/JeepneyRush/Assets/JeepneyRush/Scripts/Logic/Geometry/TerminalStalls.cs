using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// The food stalls and pasalubong shops along the terminal's walls (<see cref="TerminalIntro.StallsFor"/>).
    /// A separate model from the terminal itself so each stays well inside a phone's mesh limits.
    /// </summary>
    public static partial class TerminalBuilder
    {
        public static MeshData BuildStalls(EnvironmentKind env)
        {
            var s = TerminalIntro.For(env);
            var b = new MeshBuilder();
            var rng = new GameRandom(7300 + (int)env * 17);
            foreach (var st in TerminalIntro.StallsFor(s))
            {
                b.Push(new V3(st.X, 0f, st.Z), new Rot(0, st.Yaw * (float)Math.PI / 180f, 0));
                Stall(b, s, st, rng);
                b.Pop();
            }
            return b.Data;
        }

        private static readonly string[][] Awnings =
        {
            new[] { "#C8102E", "#FFFFFF" }, new[] { "#1D4ED8", "#FFFFFF" }, new[] { "#1F7A43", "#FFD23F" },
            new[] { "#FFC928", "#C8102E" }, new[] { "#E76F51", "#FFF0C8" }, new[] { "#6A4C93", "#FFFFFF" },
        };
        private static readonly string[] Goods = { "#C8102E", "#FFC928", "#1F7A43", "#1D4ED8", "#E76F51", "#FFFFFF", "#8B5A2B", "#6A4C93" };

        /// <summary>One stall in its own frame: 3.2 m wide, 2.3 m deep, the counter facing +z.</summary>
        private static void Stall(MeshBuilder b, TerminalSpec s, Stall st, GameRandom rng)
        {
            const float W = TerminalIntro.StallWidth, D = TerminalIntro.StallDepth, H = 2.5f;
            float hw = W / 2f, back = -D / 2f, front = D / 2f;
            bool barrio = s.Style == TerminalStyle.Barrio;
            string wall = barrio ? "#D4A373" : st.Kind == StallKind.Food ? "#E9E4D4" : "#F1E3C3";
            string frame = barrio ? "#8C6A2E" : "#5E636E";
            string counter = barrio ? "#B08455" : st.Kind == StallKind.Food ? "#2A86B8" : "#8B5A2B";
            string top = barrio ? "#9C7A3C" : "#D9D9D9";

            // floor slab (8 cm up: never level with the lot), walls, posts and the roof
            b.Box("paint", barrio ? "#9C7A3C" : "#B5B7BA", W, 0.08f, D, 0, 0.04f, 0);
            b.Box("paint", wall, W, H, 0.1f, 0, H / 2f, back + 0.05f);
            foreach (float sx in new[] { -1f, 1f }) b.Box("paint", wall, 0.1f, H, D, sx * (hw - 0.05f), H / 2f, 0);
            foreach (float sx in new[] { -1f, 1f }) b.Box("paint", frame, 0.1f, H, 0.1f, sx * (hw - 0.1f), H / 2f, front - 0.1f);
            b.Box("paint", barrio ? "#9C7A3C" : "#9A9A9A", W + 0.2f, 0.1f, D + 0.1f, 0, H + 0.05f, 0);

            // the striped awning out over the counter
            var aw = barrio ? new[] { "#9C7A3C", "#B08455" } : rng.Pick(Awnings);
            const int strips = 6;
            const float tilt = 0.38f, len = 1.0f;
            float sw = (W + 0.2f) / strips;
            float ay = H - (float)Math.Sin(tilt) * len / 2f, az = front + (float)Math.Cos(tilt) * len / 2f;
            for (int i = 0; i < strips; i++)
                b.Box("paint", aw[i % 2], sw, 0.04f, len, -(W + 0.2f) / 2f + sw * (i + 0.5f), ay, az, new Rot(tilt, 0, 0));
            // scalloped edge
            for (int i = 0; i < strips; i++)
                b.Box("paint", aw[i % 2], sw, 0.18f, 0.04f, -(W + 0.2f) / 2f + sw * (i + 0.5f), H - (float)Math.Sin(tilt) * len - 0.09f, front + (float)Math.Cos(tilt) * len);
            // a bulb under the awning
            b.Box("glow", "#FFF0C8", 0.14f, 0.14f, 0.14f, 0, H - 0.25f, front + 0.2f);

            // the sign over the front
            float sy = H + 0.38f;
            b.Box("paint", barrio ? "#8C6A2E" : "#111111", W - 0.1f, 0.56f, 0.08f, 0, sy, front - 0.06f);
            Letter(b, st.Name, new V3(0, sy, front - 0.02f), new V3(-1, 0, 0), new V3(0, 0, 1), 0.3f, W - 0.4f,
                st.Kind == StallKind.Food ? "#FFD23F" : "#FFFFFF", "#1B1033");

            // the counter
            b.Box("paint", counter, W - 0.3f, 0.92f, 0.5f, 0, 0.46f + 0.08f, front - 0.45f);
            b.Box("paint", top, W - 0.2f, 0.05f, 0.62f, 0, 1.025f, front - 0.45f);
            float cy = 1.05f, cz = front - 0.45f;

            if (st.Kind == StallKind.Food)
            {
                FoodOnCounter(b, st.Name, cy, cz, rng);
                // a pair of stools in front
                foreach (float x in new[] { -0.7f, 0.7f })
                {
                    b.Cylinder("paint", "#5E636E", 0.04f, 0.04f, 0.55f, 6, x, 0.36f, front + 0.55f);
                    b.Cylinder("paint", rng.Pick(Goods), 0.2f, 0.2f, 0.06f, 10, x, 0.66f, front + 0.55f);
                }
            }
            else
            {
                // shelves of jars and boxes on the back wall, packs on the counter
                for (int r = 0; r < 3; r++)
                {
                    float y = 1.0f + r * 0.45f;
                    b.Box("paint", "#8B5A2B", W - 0.4f, 0.04f, 0.35f, 0, y, back + 0.28f);
                    for (int i = 0; i < 7; i++)
                    {
                        float h = rng.Range(0.16f, 0.3f);
                        b.Box("paint", rng.Pick(Goods), 0.22f, h, 0.2f, -1.15f + i * 0.38f, y + 0.02f + h / 2f, back + 0.28f);
                    }
                }
                for (int i = 0; i < 6; i++)
                {
                    float h = rng.Range(0.08f, 0.16f);
                    b.Box("paint", rng.Pick(Goods), 0.3f, h, 0.24f, -1.1f + i * 0.44f, cy + h / 2f, cz);
                }
                // a bunch of hanging bags or snacks under the awning
                for (int i = 0; i < 5; i++)
                    b.Box("paint", rng.Pick(Goods), 0.18f, 0.32f, 0.06f, -1.0f + i * 0.5f, H - 0.45f, front - 0.02f);
            }
        }

        private static void FoodOnCounter(MeshBuilder b, string name, float cy, float cz, GameRandom rng)
        {
            if (name.Contains("BBQ") || name.Contains("MAIS"))
            {
                // a charcoal grill with sticks on it
                b.Box("paint", "#222222", 1.4f, 0.16f, 0.42f, -0.5f, cy + 0.08f, cz);
                b.Box("glow", "#E76F51", 1.3f, 0.02f, 0.34f, -0.5f, cy + 0.17f, cz);
                for (int i = 0; i < 7; i++) b.Box("paint", name.Contains("MAIS") ? "#FFC928" : "#8B5A2B", 0.06f, 0.05f, 0.36f, -1.05f + i * 0.18f, cy + 0.21f, cz);
                b.Box("paint", "#FFFFFF", 0.6f, 0.05f, 0.36f, 0.75f, cy + 0.03f, cz);
            }
            else if (name.Contains("FISHBALL") || name.Contains("TURON") || name.Contains("SIOMAI"))
            {
                // a wok (or steamer) and a tray
                b.Cylinder("paint", "#9A9A9A", 0.3f, 0.2f, 0.16f, 12, -0.6f, cy + 0.08f, cz);
                if (name.Contains("SIOMAI")) b.Cylinder("paint", "#D4A373", 0.26f, 0.26f, 0.22f, 12, -0.6f, cy + 0.27f, cz);
                b.Box("paint", "#FFFFFF", 0.7f, 0.04f, 0.4f, 0.55f, cy + 0.02f, cz);
                for (int i = 0; i < 4; i++) b.Box("paint", name.Contains("TURON") ? "#C68642" : "#E9D8A6", 0.12f, 0.06f, 0.08f, 0.32f + i * 0.15f, cy + 0.07f, cz);
                b.Cylinder("paint", "#C8102E", 0.06f, 0.06f, 0.2f, 8, 1.1f, cy + 0.1f, cz);   // the sauce
            }
            else if (name.Contains("BUKO") || name.Contains("HALO"))
            {
                // a big plastic jug or ice shaver, cups and green coconuts
                b.Cylinder("paint", name.Contains("BUKO") ? "#E8F4FF" : "#C8102E", 0.22f, 0.22f, 0.5f, 12, -0.7f, cy + 0.25f, cz);
                for (int i = 0; i < 4; i++) b.Cylinder("paint", "#E8F4FF", 0.06f, 0.05f, 0.14f, 8, 0.0f + i * 0.17f, cy + 0.07f, cz);
                for (int i = 0; i < 2; i++) b.Cylinder("paint", "#1F7A43", 0.13f, 0.13f, 0.22f, 8, 0.85f + i * 0.3f, cy + 0.11f, cz);
                b.Box("paint", "#1F7A43", 0.5f, 0.24f, 0.5f, 1.0f, 0.12f + 0.08f, cz + 0.65f);  // a crate of buko on the floor
            }
            else
            {
                // big pots (taho, lugaw, balut) with lids
                for (int i = 0; i < 2; i++)
                {
                    float x = -0.75f + i * 0.85f;
                    b.Cylinder("paint", "#9A9A9A", 0.24f, 0.24f, 0.4f, 12, x, cy + 0.2f, cz);
                    b.Cylinder("paint", "#B5B7BA", 0.26f, 0.26f, 0.04f, 12, x, cy + 0.42f, cz);
                }
                for (int i = 0; i < 3; i++) b.Cylinder("paint", "#FFFFFF", 0.07f, 0.05f, 0.08f, 8, 0.75f + i * 0.18f, cy + 0.04f, cz);
            }
        }
    }
}

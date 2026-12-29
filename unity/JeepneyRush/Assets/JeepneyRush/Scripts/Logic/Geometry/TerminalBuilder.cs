using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// The jeepney terminal of the intro (<see cref="TerminalIntro"/>), one per route: the lot with
    /// its bays, the shed over the waiting line, the dispatcher's booth, the gate arch with the
    /// terminal's name, the main road outside and the town around it (city blocks, a provincial
    /// town, pines in the mountains, a barrio among the fields). Static scenery only: the jeepneys,
    /// the people and the barker are placed by the runtime. Terminal space, see <see cref="TerminalIntro"/>.
    /// </summary>
    public static partial class TerminalBuilder
    {
        private const float LotZ0 = -35f, LotZ1 = 37f;
        /// <summary>
        /// The land around sits 10 cm under the lot and the road, and everything painted on a surface
        /// stands at least 3 cm off it: surfaces closer than that flicker on phones when seen from afar.
        /// </summary>
        private const float Land = -0.1f, Mark = 0.03f;
        /// <summary>Sign lettering is lifted this many times further off its board than on a jeepney.</summary>
        private const float SignLift = 3f;

        /// <summary>Paints sign lettering on a board face (<paramref name="face"/> = a point on the face).</summary>
        private static void Letter(MeshBuilder b, string text, V3 face, V3 right, V3 normal, float height, float maxWidth, string fill, string outline) =>
            StrokeFont.Draw(b, text, face + normal * 0.01f, right, new V3(0, 1, 0), normal, height, maxWidth, fill, outline, "paint", SignLift);

        public static MeshData Build(EnvironmentKind env)
        {
            var s = TerminalIntro.For(env);
            var b = new MeshBuilder();
            var rng = new GameRandom(7100 + (int)env * 31);
            Ground(b, s);
            Bays(b, s, rng);
            Shed(b, s);
            Booth(b, s);
            BaySign(b, s);
            Gate(b, s);
            Walls(b, s);
            MainRoad(b, s);
            Surroundings(b, s, rng);
            return b.Data;
        }

        // ------------------------------------------------------------------ ground, bays
        private static void Ground(MeshBuilder b, TerminalSpec s)
        {
            string outside = s.Style == TerminalStyle.City ? "#8C8A84" : s.Style == TerminalStyle.Barrio ? "#779748" : s.Style == TerminalStyle.Mountain ? "#5D8A4E" : "#779748";
            b.Box("paint", outside, 420f, 0.1f, 420f, 0, Land - 0.05f, 0);                                       // the land around (below the lot)
            b.Box("paint", s.Lot, TerminalIntro.WallHalfWidth * 2f, 0.1f, LotZ1 - LotZ0, 0, -0.05f, (LotZ0 + LotZ1) / 2f); // the lot, top at y 0
        }

        private static void Bays(MeshBuilder b, TerminalSpec s, GameRandom rng)
        {
            bool dirt = s.Style == TerminalStyle.Barrio;
            string line = dirt ? "#E6D7B5" : "#FFC928";
            float half = TerminalIntro.BayWidth / 2f;
            // bay 1 (the player's) and the bays of the jeepneys waiting their turn, to its left
            b.Box("paint", line, 0.14f, Mark * 2f, 12f, half, 0f, -1f);
            b.Box("paint", line, 0.14f, Mark * 2f, 12f, -half, 0f, -1f);
            foreach (float x in TerminalIntro.OtherBaysX) b.Box("paint", line, 0.14f, Mark * 2f, 12f, x - half, 0f, -1f);
            // oil stains where the jeepneys idle (a darker patch of the lot; tyre ruts in the barrio)
            string stain = "#7D7A73";
            b.FlatEllipse("paint", stain, 0.2f, Mark, 1.2f, 0.9f, 2.0f, 14, 0.15f, 11);
            foreach (float x in TerminalIntro.OtherBaysX) b.FlatEllipse("paint", stain, x + rng.Range(-0.3f, 0.3f), Mark, rng.Range(-1f, 1.5f), 0.8f, 1.7f, 14, 0.2f, (int)(x * 10));
            // "BAY 1" painted on the lot in front of the bumper
            StrokeFont.Draw(b, "BAY 1", new V3(0, Mark, 4.6f), new V3(-1, 0, 0), new V3(0, 0, -1), new V3(0, 1, 0), 0.9f, 3.6f, dirt ? "#F1E3C3" : "#F4F1E8", "#5B5A57", "paint", SignLift);
        }

        // ------------------------------------------------------------------ shed over the waiting line
        private static void Shed(MeshBuilder b, TerminalSpec s)
        {
            float x0 = TerminalIntro.ShedX0, x1 = TerminalIntro.ShedX1, z0 = TerminalIntro.ShedZ0, z1 = TerminalIntro.ShedZ1, h = TerminalIntro.ShedHeight;
            float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f, len = z0 - z1, w = x1 - x0 + 0.7f;
            bool bamboo = s.Style == TerminalStyle.Barrio;
            string post = bamboo ? "#9C7A3C" : "#5E636E";
            for (float z = z0; z >= z1 - 0.01f; z -= len / 5f)
                foreach (float x in new[] { x0, x1 })
                    b.Cylinder("paint", post, bamboo ? 0.09f : 0.07f, bamboo ? 0.1f : 0.07f, h, 8, x, h / 2f, z);
            if (bamboo)
            {
                // nipa roof: a thick thatch slab with a ragged fringe, bamboo rafters under it
                b.Box("paint", s.Roof, w, 0.32f, len + 0.8f, cx, h + 0.16f, cz);
                b.Box("paint", "#9C7A3C", w + 0.2f, 0.14f, len + 1.0f, cx, h - 0.02f, cz);
                for (float z = z0; z >= z1; z -= 1.6f) b.Box("paint", "#8C6A2E", w - 0.3f, 0.07f, 0.07f, cx, h - 0.12f, z);
            }
            else
            {
                // corrugated roof: ridges in two shades along its length
                int ridges = 14;
                for (int i = 0; i < ridges; i++)
                {
                    float rx = x0 - 0.35f + (i + 0.5f) * w / ridges;
                    b.Box("paint", i % 2 == 0 ? s.Roof : s.RoofDark, w / ridges, i % 2 == 0 ? 0.1f : 0.07f, len + 0.8f, rx, h + 0.05f, cz);
                }
                b.Box("paint", "#4A4A4F", w, 0.05f, len + 0.8f, cx, h - 0.02f, cz); // underside
            }
            // lamps under the roof (lit at night)
            for (float z = z0 - 2f; z > z1; z -= 5f) { b.Box("paint", "#E8E8E8", 0.5f, 0.06f, 0.16f, cx - 0.9f, h - 0.1f, z); b.Box("glow", "#FFF4C2", 0.44f, 0.03f, 0.1f, cx - 0.9f, h - 0.145f, z); }
            // the line's railings (the head of the line is at the rear of the jeepney)
            string rail = bamboo ? "#B08455" : "#E0B23A";
            float r0 = TerminalIntro.QueueHead.Z + 0.6f, r1 = z1 + 1f;
            foreach (float x in new[] { TerminalIntro.QueueHead.X - 0.95f, TerminalIntro.QueueHead.X + 0.95f })
            {
                for (float z = r0; z >= r1; z -= 1.95f) b.Cylinder("paint", rail, 0.035f, 0.035f, 1.0f, 6, x, 0.5f, z);
                b.Box("paint", rail, 0.06f, 0.06f, r0 - r1, x, 0.97f, (r0 + r1) / 2f);
                b.Box("paint", rail, 0.04f, 0.04f, r0 - r1, x, 0.55f, (r0 + r1) / 2f);
            }
            // a long bench along the back of the shed
            b.Box("paint", bamboo ? "#A47148" : "#6C757D", 0.45f, 0.06f, len - 4f, x1 - 0.5f, 0.46f, cz - 1f);
            for (float z = z0 - 2.5f; z > z1 + 2f; z -= 3f) b.Box("paint", "#4A4A4F", 0.4f, 0.44f, 0.06f, x1 - 0.5f, 0.22f, z);
            // "PILA DITO" over the head of the line, facing the line (and the barker shot)
            float pz = TerminalIntro.QueueHead.Z - 0.3f;
            b.Box("paint", "#1D3C8F", 1.9f, 0.55f, 0.05f, TerminalIntro.QueueHead.X, h - 0.55f, pz);
            Letter(b, "PILA DITO", new V3(TerminalIntro.QueueHead.X, h - 0.55f, pz - 0.025f), new V3(1, 0, 0), new V3(0, 0, -1), 0.3f, 1.7f, "#FFFFFF", "#0B2545");
        }

        // ------------------------------------------------------------------ dispatcher's booth
        private static void Booth(MeshBuilder b, TerminalSpec s)
        {
            const float x = 9.6f, z = 9f;
            bool bamboo = s.Style == TerminalStyle.Barrio;
            b.Box("paint", bamboo ? "#D4A373" : "#E9E4D4", 2.4f, 2.5f, 2.4f, x, 1.25f, z);
            b.Box("paint", bamboo ? "#9C7A3C" : s.Arch, 2.8f, 0.18f, 2.8f, x, 2.59f, z);
            b.Box("glass", "#A0C4FF", 0.1f, 0.9f, 1.6f, x - 1.22f, 1.55f, z);                // window to the bays
            b.Box("paint", "#6B4F2C", 0.1f, 1.9f, 0.9f, x - 1.22f, 0.97f, z - 1.6f + 0.6f);   // door
            b.Box("paint", "#1D3C8F", 2.0f, 0.42f, 0.06f, x, 3.0f, z - 1.3f);
            Letter(b, "DISPATCHER", new V3(x, 3.0f, z - 1.33f), new V3(1, 0, 0), new V3(0, 0, -1), 0.26f, 1.85f, "#FFFFFF", "#0B2545");
        }

        // ------------------------------------------------------------------ the bay sign by the jeepney
        private static void BaySign(MeshBuilder b, TerminalSpec s)
        {
            const float x = 2.2f, z = 1.6f, y = 2.35f;
            b.Cylinder("paint", "#5E636E", 0.05f, 0.05f, 1.95f, 8, x, 0.97f, z);
            b.Box("paint", "#1D3C8F", 1.7f, 0.95f, 0.06f, x, y, z);
            b.Box("paint", "#FFD23F", 1.76f, 0.06f, 0.16f, x, y + 0.48f, z);   // trims stand well proud of the board
            b.Box("paint", "#FFD23F", 1.76f, 0.06f, 0.16f, x, y - 0.48f, z);
            // front (seen from the gate side): the destination; back (seen from the line): the route
            Letter(b, "BAY 1", new V3(x, y + 0.2f, z + 0.03f), new V3(-1, 0, 0), new V3(0, 0, 1), 0.3f, 1.5f, "#FFD23F", "#0B2545");
            Letter(b, s.Destination, new V3(x, y - 0.18f, z + 0.03f), new V3(-1, 0, 0), new V3(0, 0, 1), 0.28f, 1.55f, "#FFFFFF", "#0B2545");
            Letter(b, s.Name, new V3(x, y + 0.2f, z - 0.03f), new V3(1, 0, 0), new V3(0, 0, -1), 0.24f, 1.55f, "#FFFFFF", "#0B2545");
            Letter(b, "- " + s.Destination, new V3(x, y - 0.18f, z - 0.03f), new V3(1, 0, 0), new V3(0, 0, -1), 0.24f, 1.55f, "#FFD23F", "#0B2545");
        }

        // ------------------------------------------------------------------ gate arch
        private static void Gate(MeshBuilder b, TerminalSpec s)
        {
            float gz = TerminalIntro.GateZ, gx = TerminalIntro.GateHalfWidth, bottom = TerminalIntro.ArchBottom;
            bool bamboo = s.Style == TerminalStyle.Barrio;
            string pillar = bamboo ? "#8C6A2E" : s.Style == TerminalStyle.City ? "#D9D2C0" : s.Wall;
            foreach (float x in new[] { -gx, gx })
            {
                b.Box("paint", pillar, 0.8f, bottom + 1.6f, 0.8f, x, (bottom + 1.6f) / 2f, gz);
                b.Box("paint", "#B9B3A3", 1.0f, 0.3f, 1.0f, x, 0.15f, gz);
            }
            b.Box("paint", s.Arch, gx * 2f + 1f, 1.5f, 0.6f, 0, bottom + 0.75f, gz);
            b.Box("paint", "#5B5A57", gx * 2f + 1.2f, 0.12f, 0.7f, 0, bottom + 1.56f, gz);
            string text = TerminalIntro.ArchText(s);
            Letter(b, text, new V3(0, bottom + 0.75f, gz - 0.3f), new V3(1, 0, 0), new V3(0, 0, -1), 0.8f, gx * 2f - 0.2f, s.ArchText, "#1B1033");
            Letter(b, text, new V3(0, bottom + 0.75f, gz + 0.3f), new V3(-1, 0, 0), new V3(0, 0, 1), 0.8f, gx * 2f - 0.2f, s.ArchText, "#1B1033");
            // LABASAN (exit) on the right pillar, facing the bays
            b.Box("paint", "#1F7A43", 1.5f, 0.45f, 0.05f, gx - 1.3f, 2.9f, gz - 0.45f);
            Letter(b, "LABASAN", new V3(gx - 1.3f, 2.9f, gz - 0.475f), new V3(1, 0, 0), new V3(0, 0, -1), 0.26f, 1.35f, "#FFFFFF", "#1B4332");
        }

        // ------------------------------------------------------------------ walls
        private static void Walls(MeshBuilder b, TerminalSpec s)
        {
            float hw = TerminalIntro.WallHalfWidth, back = TerminalIntro.WallBackZ, gz = TerminalIntro.GateZ, gx = TerminalIntro.GateHalfWidth + 0.4f;
            if (s.Style == TerminalStyle.Barrio)
            {
                // a low bamboo fence instead of a wall
                void Fence(float xa, float za, float xb, float zb)
                {
                    float len = (float)Math.Sqrt((xb - xa) * (xb - xa) + (zb - za) * (zb - za));
                    int n = (int)(len / 1.6f);
                    for (int i = 0; i <= n; i++) { float k = i / (float)Math.Max(1, n); b.Cylinder("paint", "#8C6A2E", 0.06f, 0.06f, 1.1f, 6, xa + (xb - xa) * k, 0.55f, za + (zb - za) * k); }
                    float yaw = (float)Math.Atan2(xb - xa, zb - za);
                    foreach (float y in new[] { 0.45f, 0.9f }) b.Box("paint", "#B08455", 0.05f, 0.05f, len, (xa + xb) / 2f, y, (za + zb) / 2f, new Rot(0, yaw, 0));
                }
                Fence(-hw, back, hw, back); Fence(-hw, back, -hw, gz); Fence(hw, back, hw, gz); Fence(-hw, gz, -gx, gz); Fence(gx, gz, hw, gz);
                return;
            }
            float h = 2.6f;
            string cap = "#9A9A9A";
            b.Box("paint", s.Wall, hw * 2f, h, 0.4f, 0, h / 2f, back);
            foreach (float x in new[] { -hw, hw }) b.Box("paint", s.Wall, 0.4f, h, gz - back, x, h / 2f, (gz + back) / 2f);
            foreach (float sx in new[] { -1f, 1f }) b.Box("paint", s.Wall, hw - gx, h, 0.4f, sx * (gx + hw) / 2f, h / 2f, gz);
            b.Box("paint", cap, hw * 2f + 0.2f, 0.12f, 0.55f, 0, h + 0.06f, back);
            foreach (float x in new[] { -hw, hw }) b.Box("paint", cap, 0.55f, 0.12f, gz - back, x, h + 0.06f, (gz + back) / 2f);
            foreach (float sx in new[] { -1f, 1f }) b.Box("paint", cap, hw - gx, 0.12f, 0.55f, sx * (gx + hw) / 2f, h + 0.06f, gz);
        }

        // ------------------------------------------------------------------ the main road outside the gate
        private static void MainRoad(MeshBuilder b, TerminalSpec s)
        {
            float rz = TerminalIntro.MainRoadZ, rw = TerminalIntro.MainRoadWidth;
            b.Box("paint", s.Road, 300f, -Land, rw, 0, Land / 2f, rz);
            if (s.Style == TerminalStyle.Barrio)
            {
                // dirt road: grass down the middle between the tyre tracks, a few stones
                b.Box("paint", "#779748", 300f, Mark * 2f, 0.7f, 0, 0f, rz);
                b.Box("paint", "#779748", 300f, Mark * 2f, 0.5f, 0, 0f, rz - rw / 2f + 0.25f);
                b.Box("paint", "#779748", 300f, Mark * 2f, 0.5f, 0, 0f, rz + rw / 2f - 0.25f);
            }
            else
            {
                for (float x = -148f; x < 150f; x += 8f) b.Box("paint", s.RoadLine, 3.2f, Mark * 2f, 0.15f, x, 0f, rz);
                // sidewalks: across the road, and on this side either side of the gate apron
                string walk = s.Style == TerminalStyle.City ? "#B9B4A8" : "#C0B8B0";
                b.Box("paint", walk, 300f, 0.2f - Land, 3.4f, 0, (0.2f + Land) / 2f, rz + rw / 2f + 1.7f);
                foreach (float sx in new[] { -1f, 1f }) b.Box("paint", walk, 150f - TerminalIntro.GateHalfWidth - 0.4f, 0.2f - Land, 3.4f, sx * (150f + TerminalIntro.GateHalfWidth + 0.4f) / 2f, (0.2f + Land) / 2f, rz - rw / 2f - 1.7f);
            }
        }

        // ------------------------------------------------------------------ the town around the terminal
        private static void Surroundings(MeshBuilder b, TerminalSpec s, GameRandom rng)
        {
            float acrossZ = TerminalIntro.MainRoadZ + TerminalIntro.MainRoadWidth / 2f + 3.4f + 5f;
            b.Push(new V3(0, Land, 0), Rot.None); // everything out here stands on the land, 10 cm under the lot
            switch (s.Style)
            {
                case TerminalStyle.City: CityBlocks(b, s, rng, acrossZ); break;
                case TerminalStyle.Mountain: MountainTown(b, s, rng, acrossZ); break;
                case TerminalStyle.Barrio: Barrio(b, s, rng, acrossZ); break;
                default: Town(b, s, rng, acrossZ); break;
            }
            if (s.Hills)
                for (int i = 0; i < 7; i++)
                    SceneryProvinces.Mountain(b, -150f + i * 50f + rng.Range(-10f, 10f), -150f - rng.Range(0f, 40f), rng.Range(40f, 75f), rng.Range(45f, 70f), s.Style == TerminalStyle.Mountain ? "#4E7A44" : "#5F8F5A");
            if (s.Volcano) b.Append(RouteProps.Mayon(), new V3(60f, -1f, -140f), Rot.None, 0.75f);
            if (s.Sea)
            {
                b.Box("paint", "#E9D8A6", 420f, 0.1f, 14f, 0, 0.05f, -62f);    // sand, 10 cm over the land
                b.Box("paint", "#2A86B8", 420f, 0.1f, 200f, 0, 0.01f, -169f);  // the sea behind the terminal, 6 cm over the land
                for (int i = 0; i < 3; i++) SceneryProvinces.Bangka(b, rng, -30f + i * 22f, -63f + rng.Range(-2f, 2f), rng.Range(-0.5f, 0.5f));
            }
            if (s.Banderitas)
            {
                b.Push(new V3(0, 0.6f, 0), Rot.None);
                for (float z = -14f; z <= 26f; z += 10f) SceneryCities.Banderitas(b, rng, z, 5.8f);
                b.Pop();
            }
            b.Pop();
        }

        private static readonly string[] CityShops = { "SARI-SARI STORE", "CARINDERIA", "VULCANIZING", "BOTIKA", "LOAD & GCASH", "BAKERY", "PAWNSHOP", "LUGAWAN" };
        private static readonly string[] TownShops = { "SARI-SARI STORE", "CARINDERIA", "PANADERIA", "BOTIKA", "HARDWARE", "VULCANIZING", "BIGASAN", "LUGAWAN" };

        private static void ShopSign(MeshBuilder b, GameRandom rng, string text, float x, float y, float z, float w, float faceZ)
        {
            string[] bgs = { "#1D4ED8", "#C8102E", "#111111", "#FFFFFF", "#1F7A43", "#FFC928" };
            string bg = rng.Pick(bgs);
            string fg = bg == "#FFFFFF" || bg == "#FFC928" ? "#C8102E" : bg == "#111111" ? "#FFD23F" : "#FFFFFF";
            b.Box("paint", bg, w, 0.9f, 0.08f, x, y, z + faceZ * 0.05f);
            Letter(b, text, new V3(x, y, z + faceZ * 0.09f), new V3(-faceZ, 0, 0), new V3(0, 0, faceZ), 0.5f, w - 0.3f, fg, "#1B1033");
        }

        private static void Windows(MeshBuilder b, float x, float w, float h, float z, float faceZ, float from = 3.2f)
        {
            for (float fy = from; fy < h - 0.9f; fy += 3f)
                for (float fx = -w / 2f + 1.3f; fx < w / 2f - 0.9f; fx += 2.4f)
                    b.Box("glass", "#3F5F69", 1.2f, 1.3f, 0.06f, x + fx, fy, z + faceZ * 0.03f);
        }

        private static void CityBlocks(MeshBuilder b, TerminalSpec s, GameRandom rng, float acrossZ)
        {
            string[] walls = { "#D9B26F", "#D9D2C0", "#AEC495", "#E8A0A0", "#A9C7CE", "#D8C69D", "#C3BB9D" };
            float x = -60f; int i = 0;
            while (x < 60f)
            {
                float w = rng.Range(9f, 13f), h = rng.Range(7f, 15f), d = 8f;
                b.Box("paint", walls[i % walls.Length], w - 0.4f, h, d, x + w / 2f, h / 2f, acrossZ + d / 2f);
                Windows(b, x + w / 2f, w - 0.4f, h, acrossZ, -1f);
                ShopSign(b, rng, CityShops[i % CityShops.Length], x + w / 2f, 2.6f, acrossZ, Math.Min(w - 1.2f, 7f), -1f);
                b.Box("paint", "#5B5A57", w - 0.4f, 0.12f, 1.4f, x + w / 2f, 3.4f, acrossZ - 0.7f);   // awning
                x += w; i++;
            }
            // blocks around the lot and behind it
            foreach (float sx in new[] { -1f, 1f })
                for (float z = -28f; z < 30f; z += 16f)
                {
                    float h = rng.Range(9f, 18f);
                    b.Box("paint", rng.Pick(walls), 12f, h, 14f, sx * (TerminalIntro.WallHalfWidth + 9f), h / 2f, z);
                    Windows(b, sx * (TerminalIntro.WallHalfWidth + 9f), 12f, h, z - 7f, -1f);
                }
            for (float bx = -40f; bx < 41f; bx += 20f)
            {
                float h = rng.Range(12f, 24f);
                b.Box("paint", rng.Pick(walls), 18f, h, 12f, bx, h / 2f, TerminalIntro.WallBackZ - 10f);
                Windows(b, bx, 18f, h, TerminalIntro.WallBackZ - 4f, 1f);
            }
            if (s.Palms) for (float z = -20f; z < 30f; z += 12f) SceneryProvinces.CoconutTree(b, rng, TerminalIntro.WallHalfWidth + 2f, 0, z, rng.Range(6f, 8f));
            // power poles with the tangle of wires along the main road
            for (float px = -50f; px <= 50f; px += 25f) b.Cylinder("paint", "#6E6E72", 0.12f, 0.15f, 8f, 8, px, 4f, acrossZ - 1.2f);
            for (int w = 0; w < 4; w++) b.Box("paint", "#222222", 100f, 0.025f, 0.025f, 0, 7.2f - w * 0.3f, acrossZ - 1.2f);
        }

        private static void Town(MeshBuilder b, TerminalSpec s, GameRandom rng, float acrossZ)
        {
            string[] walls = { "#E9D8A6", "#D8E2C6", "#FFB4A2", "#DDE5ED", "#FFE08A", "#D9D9D9" };
            float x = -55f; int i = 0;
            while (x < 55f)
            {
                float w = rng.Range(8f, 11f);
                // two-storey town house: concrete below, painted wood above with a balcony
                b.Box("paint", "#D9D2C0", w - 0.6f, 3f, 7f, x + w / 2f, 1.5f, acrossZ + 3.5f);
                b.Box("paint", walls[i % walls.Length], w - 0.4f, 2.8f, 7.4f, x + w / 2f, 4.4f, acrossZ + 3.4f);
                b.Box("paint", "#6B4F2C", w, 0.12f, 1.2f, x + w / 2f, 3.05f, acrossZ - 0.5f);
                b.Cylinder("paint", s.Env == EnvironmentKind.Ilocos ? "#8B3A2B" : "#C0392B", 0f, (w + 1f) * 0.72f, 2.2f, 4, x + w / 2f, 6.9f, acrossZ + 3.4f, new Rot(0, (float)(Math.PI / 4), 0));
                Windows(b, x + w / 2f, w - 0.4f, 6f, acrossZ - 0.32f, -1f, 4.3f);
                ShopSign(b, rng, TownShops[i % TownShops.Length], x + w / 2f, 2.3f, acrossZ, Math.Min(w - 1.4f, 6f), -1f);
                x += w; i++;
            }
            if (s.Palms)
            {
                foreach (float sx in new[] { -1f, 1f }) for (float z = -30f; z < 32f; z += 9f) SceneryProvinces.CoconutTree(b, rng, sx * (TerminalIntro.WallHalfWidth + rng.Range(2f, 8f)), 0, z, rng.Range(6f, 9f));
                for (float px = -60f; px < 61f; px += 14f) SceneryProvinces.CoconutTree(b, rng, px + rng.Range(-3f, 3f), 0, TerminalIntro.WallBackZ - rng.Range(4f, 14f), rng.Range(7f, 10f));
            }
            for (int k = 0; k < 4; k++) { b.Push(new V3(0, -0.2f, 0), Rot.None); SceneryProvinces.BahayKubo(b, -(TerminalIntro.WallHalfWidth + 10f), -20f + k * 12f, 0.3f * k); b.Pop(); }
        }

        private static void MountainTown(MeshBuilder b, TerminalSpec s, GameRandom rng, float acrossZ)
        {
            string[] walls = { "#E8E1D0", "#BFD7E6", "#D9C9A3", "#D8E2C6", "#F1E3D3" };
            float x = -50f; int i = 0;
            while (x < 50f)
            {
                float w = rng.Range(8f, 11f), h = rng.Range(6f, 10f);
                b.Box("paint", walls[i % walls.Length], w - 0.5f, h, 8f, x + w / 2f, h / 2f, acrossZ + 4f);
                b.Box("paint", i % 2 == 0 ? "#3A7D44" : "#C0392B", w + 0.2f, 0.25f, 8.6f, x + w / 2f, h + 0.12f, acrossZ + 4f); // painted GI roofs
                Windows(b, x + w / 2f, w - 0.5f, h, acrossZ, -1f);
                ShopSign(b, rng, TownShops[i % TownShops.Length], x + w / 2f, 2.4f, acrossZ, Math.Min(w - 1.4f, 6f), -1f);
                x += w; i++;
            }
            foreach (float sx in new[] { -1f, 1f }) for (float z = -32f; z < 32f; z += 5.5f) SceneryProvinces.PineTree(b, rng, sx * (TerminalIntro.WallHalfWidth + rng.Range(2f, 12f)), 0, z, rng.Range(8f, 13f));
            for (float px = -70f; px < 71f; px += 6f) SceneryProvinces.PineTree(b, rng, px, rng.Range(0f, 3f), TerminalIntro.WallBackZ - rng.Range(3f, 25f), rng.Range(9f, 15f));
        }

        private static void Barrio(MeshBuilder b, TerminalSpec s, GameRandom rng, float acrossZ)
        {
            // across the road: rice fields with paddy dikes, a sari-sari store and huts
            b.Box("paint", "#8FBF5A", 300f, 0.1f, 80f, 0, 0.05f, acrossZ + 40f);   // paddies, 10 cm over the land
            for (float z = acrossZ + 4f; z < acrossZ + 80f; z += 9f) b.Box("paint", "#729848", 300f, 0.1f, 0.4f, 0, 0.15f, z);
            b.Push(new V3(0, -0.2f, 0), Rot.None);
            SceneryProvinces.SariSari(b, rng, 9f, acrossZ + 1.5f, 1f);
            for (int k = 0; k < 4; k++) SceneryProvinces.BahayKubo(b, -40f + k * 22f + rng.Range(-3f, 3f), acrossZ + 6f + rng.Range(0f, 6f), rng.Range(-0.4f, 0.4f));
            for (int k = 0; k < 3; k++) SceneryProvinces.BahayKubo(b, -(TerminalIntro.WallHalfWidth + 8f), -18f + k * 13f, 0.5f * k);
            b.Pop();
            foreach (float sx in new[] { -1f, 1f }) for (float z = -30f; z < 32f; z += 7f) SceneryProvinces.CoconutTree(b, rng, sx * (TerminalIntro.WallHalfWidth + rng.Range(3f, 12f)), 0, z, rng.Range(6f, 10f));
            for (float px = -70f; px < 71f; px += 9f) SceneryProvinces.CoconutTree(b, rng, px + rng.Range(-3f, 3f), 0, TerminalIntro.WallBackZ - rng.Range(4f, 18f), rng.Range(7f, 11f));
            for (float px = -60f; px < 61f; px += 15f) SceneryProvinces.CoconutTree(b, rng, px + rng.Range(-4f, 4f), 0, acrossZ + rng.Range(14f, 30f), rng.Range(7f, 11f));
        }
    }
}

using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Scenery slices of the newer routes, one builder per <see cref="RouteSection"/>: Intramuros
    /// walls and bahay na bato, Binondo shophouses and lanterns, Vigan's Calle Crisologo, the Paoay
    /// dunes, Bangui's windmills by the sea, Quiapo's church plaza, Divisoria's tiangge, the Albay
    /// countryside and the lahar channel. The landmark slice of each section carries its sight.
    /// Nothing here stands on the lanes (|x| &gt; road half width) except signs and strings high above.
    /// </summary>
    public static class SceneryRoutes
    {
        private const float L = SceneryBuilder.ChunkLength;
        private const float R = SceneryBuilder.RoadHalfWidth;
        private const float SY = SceneryBuilder.SidewalkHeight;
        private const float BL = SceneryBuilder.SidewalkOuter;
        private const float HalfPi = (float)(Math.PI / 2);
        private static readonly float[] Sides = { -1f, 1f };

        public static MeshData Build(EnvironmentKind env, RouteSection section, int design, int seed, bool landmark)
        {
            var rng = new GameRandom(seed * 31 + design * 7 + (int)section * 1013);
            var b = new MeshBuilder();
            switch (section)
            {
                case RouteSection.Intramuros: Intramuros(b, rng, design, landmark); break;
                case RouteSection.Binondo: Binondo(b, rng, design, landmark); break;
                case RouteSection.Vigan: Vigan(b, rng, design, landmark); break;
                case RouteSection.Paoay: Paoay(b, rng, design, landmark); break;
                case RouteSection.Bangui: Bangui(b, rng, design, landmark); break;
                case RouteSection.Quiapo: Quiapo(b, rng, design, landmark); break;
                case RouteSection.Divisoria: Divisoria(b, rng, design, landmark); break;
                case RouteSection.Albay: Albay(b, rng, design, landmark); break;
                case RouteSection.Lahar: Lahar(b, rng); break;
                case RouteSection.Barrio: SceneryNayon.Barrio(b, rng, design, landmark); break;
                case RouteSection.Bukid: SceneryNayon.Bukid(b, rng, design, landmark); break;
                case RouteSection.Spillway: SceneryNayon.Spillway(b, rng); break;
                case RouteSection.Bridge: SceneryNayon.Bridge(b, rng, design == 1); break;
                case RouteSection.Tacloban: SceneryVisayas.Tacloban(b, rng, design, landmark); break;
                case RouteSection.SanJuanico: SceneryVisayas.SanJuanico(b, rng, design); break;
                case RouteSection.Samar: SceneryVisayas.Samar(b, rng, design, landmark); break;
                case RouteSection.Poblacion: SceneryVisayas.Poblacion(b, rng, design); break;
                case RouteSection.Prutasan: SceneryVisayas.Prutasan(b, rng, design, landmark); break;
            }
            return b.Data;
        }

        // ------------------------------------------------------------------ shared
        /// <summary>Old cast-iron street lamp (calle lamp) on the curb.</summary>
        private static void GasLamp(MeshBuilder b, float side, float z)
        {
            float x = side * (R + 0.7f);
            b.Cylinder("paint", "#1B1B1B", 0.08f, 0.14f, 3.6f, 8, x, SY + 1.8f, z);
            b.Box("paint", "#1B1B1B", 0.5f, 0.08f, 0.08f, x - side * 0.2f, SY + 3.6f, z);
            b.Box("glass", "#FFF1C4", 0.36f, 0.5f, 0.36f, x - side * 0.4f, SY + 3.3f, z);
            b.Box("nightglow", "#FFD27A", 0.3f, 0.44f, 0.3f, x - side * 0.4f, SY + 3.3f, z);
            b.Cylinder("paint", "#1B1B1B", 0f, 0.3f, 0.25f, 4, x - side * 0.4f, SY + 3.7f, z, new Rot(0, (float)(Math.PI / 4), 0));
            NightKit.Pool(b, x - side * 0.4f, SY + 0.02f, z, 2.6f);
        }

        /// <summary>A kalesa parked at the curb, horse facing along the road (decoration, off the lanes).</summary>
        private static void ParkedKalesa(MeshBuilder b, GameRandom rng, float side, float z)
        {
            var k = RouteProps.Kalesa(rng.Int(0, 2));
            b.Append(k, new V3(side * (R + 1.6f), SY, z), new Rot(0, rng.Chance(0.5) ? 0 : (float)Math.PI, 0), 0.92f);
        }

        /// <summary>A sagging string of glowing red Chinese lanterns across the street (above the camera).</summary>
        private static void LanternString(MeshBuilder b, float z, float top)
        {
            float x0 = -BL + 0.4f, x1 = BL - 0.4f;
            const int n = 9;
            b.Box("paint", "#333333", x1 - x0, 0.03f, 0.03f, 0, SY + top - 0.45f, z);
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n, x = x0 + (x1 - x0) * t, y = top - (float)Math.Sin(t * Math.PI) * 0.9f;
                b.Sphere("glow", "#E0262B", 0.32f, x, SY + y - 0.3f, z, 8, 1f, 0.85f, 1f);
                b.Cylinder("paint", "#F2B705", 0.18f, 0.18f, 0.08f, 8, x, SY + y - 0.02f, z);
                b.Cylinder("paint", "#F2B705", 0.18f, 0.18f, 0.08f, 8, x, SY + y - 0.58f, z);
                b.Box("paint", "#F2B705", 0.03f, 0.25f, 0.03f, x, SY + y - 0.78f, z);                   // tassel
            }
        }

        /// <summary>Distant low hills on one side for depth.</summary>
        private static void Hills(MeshBuilder b, GameRandom rng, float side, string[] greens)
        {
            for (int i = 0; i < 2; i++)
                b.Sphere("paint", rng.Pick(greens), rng.Range(9, 14), side * rng.Range(48, 70), 0, rng.Range(-L / 2, L / 2), 7, 1.4f, 0.7f, 1.2f);
        }

        // ------------------------------------------------------------------ Intramuros
        /// <summary>
        /// Intramuros: the adobe walls with their battlements on one side, bahay na bato and Spanish
        /// stone facades on the other, calle lamps and parked kalesas. Landmark: a city gate
        /// (Puerta) arch over the street and Manila Cathedral's dome behind the walls.
        /// </summary>
        private static void Intramuros(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            float wallSide = design % 2 == 0 ? -1f : 1f;
            const string adobe = "#8E7A5E", adobeDark = "#6F5E47";
            // the walls: thick, sloping, crenellated, moss along the foot
            b.Box("paint", adobe, 6f, 7.5f, L, wallSide * (BL + 3f), SY + 3.75f, 0);
            b.Box("paint", "#5C6B3A", 6.2f, 0.4f, L, wallSide * (BL + 3f), SY + 0.2f, 0);
            for (float cz = -L / 2 + 1f; cz < L / 2; cz += 2.2f)
                b.Box("paint", adobeDark, 0.9f, 1.0f, 1.1f, wallSide * (BL + 0.45f), SY + 8f, cz);         // merlons
            b.Box("paint", "#3B5323", 6f, 0.2f, L, wallSide * (BL + 3.2f), SY + 7.6f, 0);                // grass on the rampart walk
            if (design == 1 || design == 3)
            {
                // a bastion corner: a round sentry box (garita)
                float gz = rng.Range(-8f, 8f);
                b.Cylinder("paint", adobeDark, 0.9f, 0.9f, 2.2f, 10, wallSide * (BL + 0.2f), SY + 9.1f, gz);
                b.Cylinder("paint", adobe, 0f, 1.1f, 1.2f, 10, wallSide * (BL + 0.2f), SY + 10.8f, gz);
            }
            if (rng.Chance(0.6)) for (int i = 0; i < 2; i++) b.Cylinder("paint", "#2B2B2B", 0.22f, 0.26f, 1.8f, 8, wallSide * (BL - 0.4f), SY + 0.4f, rng.Range(-L / 2 + 3, L / 2 - 3), new Rot(0, 0, wallSide * 1.45f)); // old cannons
            // the other side: bahay na bato and stone facades
            float other = -wallSide;
            float z = -L / 2;
            while (z < L / 2 - 3)
            {
                float w = Math.Min(rng.Range(8f, 12f), L / 2 - z);
                if (rng.Chance(0.7)) SceneryCities.BahayNaBato(b, rng, other, z + w / 2, w, false);
                else
                {
                    // Spanish-era stone facade (a convent or school), arched windows
                    float cx = other * (BL + 5f);
                    b.Box("paint", "#D9CBB0", 10f, 9f, w - 0.3f, cx, SY + 4.5f, z + w / 2);
                    for (float wz = z + 1.5f; wz < z + w - 1f; wz += 2.4f)
                        foreach (float wy in new[] { 2.4f, 6.2f })
                        {
                            b.Box("glass", "#3B3024", 0.08f, 1.8f, 1.0f, other * (BL - 0.02f), SY + wy, wz);
                            b.Box("nightglow", "#FFD58A", 0.09f, 1.5f, 0.8f, other * (BL - 0.03f), SY + wy, wz);
                            b.CylinderX("paint", "#D9CBB0", 0.5f, 0.1f, 10, other * (BL - 0.02f), SY + wy + 0.9f, wz);
                        }
                    b.Box("paint", "#A4442B", 10.5f, 0.4f, w, cx, SY + 9.2f, z + w / 2);
                }
                z += w;
            }
            foreach (float s in Sides) for (float lz = -L / 2 + 8; lz < L / 2; lz += 16f) GasLamp(b, s, lz + (s > 0 ? 4 : 0));
            if (rng.Chance(0.55)) ParkedKalesa(b, rng, other, rng.Range(-L / 2 + 5, L / 2 - 5));
            SceneryCities.Pedestrians(b, rng, other, R + 0.8f, BL - 0.6f, 3);
            SceneryCities.Pedestrians(b, rng, wallSide, R + 0.8f, BL - 0.6f, 2);
            if (rng.Chance(0.4)) VendorBuilder.Random(b, rng, EnvironmentKind.Manila, other, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            if (landmark)
            {
                // Puerta: a stone gate arch spanning the street (top above every vehicle and the camera)
                float gz = 4f, top = SceneryCities.BanderitasY + 1.2f;
                foreach (float s in Sides)
                {
                    b.Box("paint", adobe, 2.4f, top + 1.6f, 3.2f, s * (R + 1.5f), SY + (top + 1.6f) / 2, gz);
                    b.Box("paint", adobeDark, 2.8f, 0.6f, 3.6f, s * (R + 1.5f), SY + top + 1.9f, gz);
                    b.Cylinder("paint", adobeDark, 0.5f, 0.6f, 1.2f, 4, s * (R + 1.5f), SY + top + 2.8f, gz);   // finials
                }
                b.Box("paint", adobe, 2 * R + 5.4f, 2.2f, 3.2f, 0, SY + top + 0.6f, gz);
                b.Box("paint", "#C9A227", 3.2f, 1.2f, 0.12f, 0, SY + top + 0.7f, gz - 1.66f);              // royal crest
                b.Box("paint", adobeDark, 2 * R + 6f, 0.5f, 3.6f, 0, SY + top + 1.9f, gz);
                // Manila Cathedral's dome and bell tower over the walls
                float cx = wallSide * (BL + 24f), cz = -6f;
                b.Box("paint", "#D9CBB0", 16f, 14f, 20f, cx, SY + 7f, cz);
                b.Cylinder("paint", "#D9CBB0", 4.6f, 4.6f, 4f, 12, cx, SY + 16f, cz);
                b.Sphere("paint", "#7FA37A", 4.6f, cx, SY + 18f, cz, 12, 1f, 1.1f, 1f);                       // the green-patina dome
                b.Cylinder("paint", "#D9CBB0", 0.6f, 0.6f, 2f, 8, cx, SY + 24f, cz);
                b.Box("gold", "#C9A227", 0.2f, 1.6f, 0.2f, cx, SY + 25.8f, cz);
                b.Box("gold", "#C9A227", 0.9f, 0.2f, 0.2f, cx, SY + 26f, cz);
                b.Box("paint", "#CFC1A4", 5f, 22f, 5f, cx, SY + 11f, cz + 14f);                             // bell tower
                b.Box("paint", "#2B2D42", 5.1f, 2.2f, 1.6f, cx, SY + 18f, cz + 14f);
            }
        }

        // ------------------------------------------------------------------ Binondo
        private static readonly string[] Shophouse = { "#E9C46A", "#F4A261", "#E76F51", "#A8DADC", "#F1FAEE", "#90BE6D", "#CDB4DB", "#D4A373" };
        private static readonly string[] SignColors = { "#C8102E", "#F2B705", "#0F4C81", "#1B1B1B" };

        /// <summary>Narrow 3-4 storey Chinatown shophouse: shop at street level, balconies, vertical signs.</summary>
        private static void ShopHouse(MeshBuilder b, GameRandom rng, float side, float z, float w)
        {
            float d = rng.Range(8f, 11f), h = rng.Pick(new[] { 9f, 11f, 12f, 14f }), cx = side * (BL + d / 2);
            string wall = rng.Pick(Shophouse);
            b.Box("paint", wall, d, h, w - 0.2f, cx, SY + h / 2, z);
            NightKit.Windows(b, rng, side * BL, side < 0, z, w - 1f, SY + 4f, h - 4.5f);
            b.Box("paint", "#2B2D42", 0.1f, 2.6f, w - 1.2f, side * (BL - 0.02f), SY + 1.4f, z);            // roll-up shutter / shop front
            b.Box("nightglow", "#FFE8B0", 0.11f, 2.2f, w - 1.6f, side * (BL - 0.03f), SY + 1.4f, z);
            b.Box("paint", rng.Pick(SignColors), 0.3f, 0.7f, w - 0.6f, side * (BL - 0.2f), SY + 3.2f, z);   // shop sign band
            for (float fy = 4.5f; fy < h - 1f; fy += 3f) b.Box("paint", "#3A3A3A", 0.9f, 0.08f, w - 0.8f, side * (BL - 0.45f), SY + fy, z); // balcony slabs
            if (rng.Chance(0.6))
            {
                // vertical sign hung off the facade, lit
                float sz = z + rng.Range(-w / 3, w / 3);
                string c = rng.Pick(SignColors);
                b.Box("paint", c, 0.15f, 3.6f, 0.9f, side * (BL - 0.9f), SY + 6.5f, sz);
                b.Box("glow", c == "#F2B705" ? "#C8102E" : "#F2B705", 0.16f, 3.2f, 0.12f, side * (BL - 0.98f), SY + 6.5f, sz);
            }
            b.Box("paint", "#5A5A5A", d + 0.2f, 0.3f, w, cx, SY + h + 0.15f, z);
            if (rng.Chance(0.3)) b.Box("paint", "#2F80ED", 1.2f, 1.2f, 1.2f, cx, SY + h + 0.9f, z);         // water tank on the roof
        }

        /// <summary>
        /// Binondo (Chinatown): rows of shophouses with Chinese signs, red lanterns strung across
        /// Ongpin, hopia and tikoy shops. Landmark: the Filipino-Chinese Friendship Arch across the
        /// street and Binondo Church's octagonal tower.
        /// </summary>
        private static void Binondo(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float s in Sides)
            {
                float z = -L / 2;
                while (z < L / 2 - 2)
                {
                    float w = Math.Min(rng.Range(5.5f, 8f), L / 2 - z);
                    ShopHouse(b, rng, s, z + w / 2, w);
                    z += w;
                }
                SceneryCities.Pedestrians(b, rng, s, R + 0.8f, BL - 0.6f, 4);
            }
            int strings = design % 2 == 0 ? 3 : 2;
            for (int i = 0; i < strings; i++) LanternString(b, -L / 2 + (i + 0.5f) * L / strings, SceneryCities.BanderitasY + 1f + rng.Range(0f, 0.6f));
            if (rng.Chance(0.5)) VendorBuilder.Random(b, rng, EnvironmentKind.Manila, rng.Chance(0.5) ? -1f : 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            if (design == 2) ParkedKalesa(b, rng, 1f, rng.Range(-10f, 10f));
            if (landmark)
            {
                // the Chinatown arch: red pillars, a green tiled roof with upturned eaves, the sign facing the jeepney
                float gz = -6f, top = SceneryCities.BanderitasY + 1.6f;
                foreach (float s in Sides)
                {
                    b.Box("paint", "#B5121B", 1.0f, top + 0.6f, 1.0f, s * (R + 0.9f), SY + (top + 0.6f) / 2, gz);
                    b.Box("paint", "#F2B705", 1.3f, 0.6f, 1.3f, s * (R + 0.9f), SY + 0.3f, gz);
                    b.Sphere("paint", "#D9D2C0", 0.6f, s * (R + 2.2f), SY + 0.9f, gz - 0.6f, 8, 1f, 1.4f, 1.2f);   // stone guardian lions
                }
                b.Box("paint", "#B5121B", 2 * R + 2.8f, 0.6f, 1.2f, 0, SY + top + 0.3f, gz);
                float y0 = SY + top + 0.6f, y1 = SY + top + 2.2f, x0 = -3.8f, x1 = 3.8f, zf = gz - 0.62f;
                b.Box("paint", "#B5121B", 8f, 1.8f, 1.1f, 0, (y0 + y1) / 2, gz);
                b.Quad("tex:binondo_arch", new V3(x0, y0, zf), new V3(x1, y0, zf), new V3(x1, y1, zf), new V3(x0, y1, zf), new V3(0, 0, -1), new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
                b.Box("paint", "#2E7D4F", 2 * R + 4.4f, 0.5f, 2.4f, 0, SY + top + 2.5f, gz);
                foreach (float s in Sides) b.Box("paint", "#2E7D4F", 1.2f, 0.3f, 2.2f, s * (R + 2.6f), SY + top + 2.9f, gz, new Rot(0, 0, s * 0.35f)); // upturned eaves
                b.Box("glow", "#FFD27A", 2 * R + 2.8f, 0.1f, 0.1f, 0, SY + top - 0.05f, gz - 0.62f);
                // Binondo Church's octagonal bell tower over the rooftops
                float cx = -(BL + 20f), cz = 8f;
                for (int i = 0; i < 4; i++)
                    b.Cylinder("paint", i % 2 == 0 ? "#E8E2D4" : "#D9CBB0", 3.2f - i * 0.5f, 3.4f - i * 0.5f, 5f, 8, cx, SY + 2.5f + i * 5f, cz);
                b.Cylinder("paint", "#A4442B", 0f, 1.8f, 3f, 8, cx, SY + 21.5f, cz);
                b.Box("gold", "#C9A227", 0.2f, 1.4f, 0.2f, cx, SY + 23.6f, cz);
            }
        }

        // ------------------------------------------------------------------ Vigan
        /// <summary>Burnay jars (Vigan's earthen pots) stacked by a shop.</summary>
        private static void Burnay(MeshBuilder b, GameRandom rng, float x, float z)
        {
            for (int i = 0; i < 3; i++)
            {
                float px = x + (i - 1) * 0.7f, h = rng.Range(0.7f, 1.0f);
                b.Lathe("paint", "#4A3328", new[] { new V2(0.2f, 0), new V2(0.38f, h * 0.35f), new V2(0.34f, h * 0.8f), new V2(0.16f, h), new V2(0.18f, h + 0.06f) }, 10, px, SY, z + (i % 2) * 0.5f);
            }
        }

        /// <summary>
        /// Vigan (Calle Crisologo): unbroken rows of bahay na bato either side, burnay jars, calle
        /// lamps and kalesas waiting for tourists. Landmark: the "HERITAGE ZONE · BAWAL BUSINA" sign
        /// and the St. Paul Cathedral's white bell tower.
        /// </summary>
        private static void Vigan(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float s in Sides)
            {
                float z = -L / 2;
                while (z < L / 2 - 3)
                {
                    float w = Math.Min(rng.Range(8f, 11f), L / 2 - z);
                    SceneryCities.BahayNaBato(b, rng, s, z + w / 2, w, false);
                    z += w;
                }
                for (float lz = -L / 2 + 6; lz < L / 2; lz += 12f) GasLamp(b, s, lz + (s > 0 ? 6 : 0));
                SceneryCities.Pedestrians(b, rng, s, R + 0.8f, BL - 0.6f, 3);
            }
            if (rng.Chance(0.7)) ParkedKalesa(b, rng, rng.Chance(0.5) ? -1f : 1f, rng.Range(-L / 2 + 5, L / 2 - 5));
            if (design == 1 || design == 3) ParkedKalesa(b, rng, 1f, rng.Range(-L / 2 + 5, 0));
            if (rng.Chance(0.6)) Burnay(b, rng, (rng.Chance(0.5) ? -1f : 1f) * (BL - 1.2f), rng.Range(-L / 2 + 4, L / 2 - 4));
            if (rng.Chance(0.4)) VendorBuilder.Random(b, rng, EnvironmentKind.Ilocos, 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            if (landmark)
            {
                // heritage zone sign over the right sidewalk, facing the jeepney
                float x = R + 1.4f, sz = -L / 2 + 6f;
                foreach (float e in new[] { -0.9f, 0.9f }) b.Box("paint", "#2B2B2B", 0.1f, 4.2f, 0.1f, x + e, SY + 2.1f, sz);
                b.Box("paint", "#5A3A22", 2.2f, 1.3f, 0.1f, x, SY + 3.8f, sz + 0.06f);
                b.Quad("tex:vigan_heritage", new V3(x - 1.05f, SY + 3.2f, sz), new V3(x + 1.05f, SY + 3.2f, sz), new V3(x + 1.05f, SY + 4.4f, sz), new V3(x - 1.05f, SY + 4.4f, sz), new V3(0, 0, -1), new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
                // the cathedral's separate white bell tower (Bantay style) behind the houses
                float cx = -(BL + 22f), cz = 6f;
                for (int i = 0; i < 4; i++) b.Box("paint", i % 2 == 0 ? "#F1EDE4" : "#E3DCCD", 6f - i * 0.9f, 5f, 6f - i * 0.9f, cx, SY + 2.5f + i * 5f, cz);
                b.Box("paint", "#2B2D42", 3.4f, 2f, 3.5f, cx, SY + 16.5f, cz);
                b.Cylinder("paint", "#A4442B", 0f, 2f, 2.6f, 4, cx, SY + 21.2f, cz, new Rot(0, (float)(Math.PI / 4), 0));
            }
        }

        // ------------------------------------------------------------------ Paoay
        /// <summary>
        /// Paoay: the sand dunes rolling away on the sea side, ipil-ipil and tobacco fields inland,
        /// sand drifting onto the shoulders. Landmark: Paoay Church (San Agustin), its massive
        /// buttresses and the coral-stone bell tower.
        /// </summary>
        private static void Paoay(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            string[] sands = { "#E3C993", "#D8B97A", "#EBD6A6" };
            // dunes (left)
            b.Box("paint", "#E3C993", 70f, 0.1f, L, -(BL + 35f), 0.08f, 0);
            for (int i = 0; i < 5; i++)
                b.Sphere("paint", rng.Pick(sands), rng.Range(6f, 12f), -rng.Range(BL + 6f, BL + 60f), -rng.Range(1f, 3f), rng.Range(-L / 2, L / 2), 8, 1.6f, 0.45f, 1.1f);
            for (int i = 0; i < 4; i++)                                                                         // sand spilling over the shoulder
                b.FlatEllipse("paint", "#E3C993", -rng.Range(R + 0.5f, BL - 0.5f), SY + 0.02f, rng.Range(-L / 2, L / 2), rng.Range(0.8f, 1.6f), rng.Range(2f, 4f), 12, 0.25f, rng.Int(0, 9999));
            if (design == 1) for (int i = 0; i < 3; i++) b.Box("paint", "#2E7D4F", 0.6f, 1.4f, 2.5f, -(BL + rng.Range(10f, 24f)), 0.6f, rng.Range(-L / 2, L / 2)); // 4x4 tracks' marker shrubs
            if (design == 2)
            {
                // a dune buggy (4x4) parked on the sand
                float x = -(BL + 9f), z = rng.Range(-10f, 10f);
                b.Box("paint", "#E63946", 1.8f, 0.8f, 3.2f, x, 1.0f, z);
                b.Box("paint", "#1B1B1B", 1.7f, 0.08f, 1.6f, x, 2.2f, z - 0.3f);
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1.1f, 1.1f }) b.CylinderX("paint", "#1A1A1A", 0.5f, 0.4f, 10, x + sx * 1f, 0.5f, z + sz, true);
            }
            // fields and ipil-ipil (right)
            b.Box("paint", "#9BAA5E", 40f, 0.06f, L, BL + 20f, 0.05f, 0);
            for (int i = 0; i < 6; i++) b.Box("paint", "#6A994E", 0.6f, 0.9f, L - 2f, BL + 4f + i * 2.2f, 0.45f, 0);  // tobacco rows
            for (int i = 0; i < rng.Int(2, 4); i++)
            {
                float x = rng.Range(BL + 1, BL + 18), z = rng.Range(-L / 2, L / 2), h = rng.Range(3f, 5f);
                b.Cylinder("paint", "#6B4F35", 0.1f, 0.14f, h, 6, x, SY + h / 2, z);
                b.Sphere("paint", rng.Pick(new[] { "#52796F", "#40916C" }), 1.4f, x, SY + h + 0.6f, z, 7, 1.3f, 0.6f, 1.3f);
            }
            SceneryProvinces.PowerPole(b, rng, 1f);
            if (landmark)
            {
                // Paoay Church: earthquake baroque — huge stepped buttresses, coral-stone, a separate bell tower
                float cx = BL + 18f, cz = 2f;
                const string coral = "#B9895B", coralDark = "#9A6F47";
                b.Box("paint", coral, 14f, 12f, 26f, cx, SY + 6f, cz);
                b.Box("paint", coral, 1.6f, 18f, 14f, cx - 7.6f, SY + 9f, cz);                                        // facade
                b.Cylinder("paint", coralDark, 0f, 7.4f, 4.6f, 3, cx - 7.6f, SY + 20.3f, cz, new Rot((float)(Math.PI / 2), 0, (float)(Math.PI / 2)));
                for (int i = 0; i < 4; i++)                                                                           // the famous buttresses
                {
                    float bz = cz - 11f + i * 7.3f;
                    b.Box("paint", coralDark, 4f, 8f, 2f, cx - 7f + 0.6f, SY + 4f, bz, new Rot(0, 0, 0.25f));
                    b.Box("paint", coralDark, 2.6f, 4f, 1.8f, cx - 8.4f, SY + 2f, bz, new Rot(0, 0, 0.35f));
                }
                for (int i = 0; i < 5; i++) b.Box("paint", coralDark, 0.3f, 2.4f, 0.4f, cx - 8.45f, SY + 13f + (i % 2) * 2f, cz - 5f + i * 2.5f); // facade volutes
                b.Box("paint", "#3B2A1E", 0.2f, 5f, 3.2f, cx - 8.45f, SY + 2.5f, cz);
                float tx = cx - 4f, tz = cz - 20f;                                                                    // bell tower
                for (int i = 0; i < 3; i++) b.Box("paint", i % 2 == 0 ? coral : coralDark, 6f - i * 0.8f, 6f, 6f - i * 0.8f, tx, SY + 3f + i * 6f, tz);
                b.Cylinder("paint", coralDark, 0f, 2.4f, 2.4f, 4, tx, SY + 19.2f, tz, new Rot(0, (float)(Math.PI / 4), 0));
                b.Box("paint", "#6E8B3D", 18f, 0.05f, 30f, cx - 2f, SY + 0.03f, cz);                                  // church grounds
            }
        }

        // ------------------------------------------------------------------ Bangui
        /// <summary>
        /// Bangui: the coastal road along the West Philippine Sea, the line of wind turbines on the
        /// shore, grass and rock inland. Landmark: Kapurpurawan's white limestone formations.
        /// </summary>
        private static void Bangui(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            // sea side (left): pebbly shore, surf, deep water
            b.Box("paint", "#BDB6A6", 10f, 0.1f, L, -(BL + 5f), 0.12f, 0);
            b.Box("paint", "#4FB3C9", 12f, 0.05f, L, -(BL + 16f), 0.06f, 0);
            b.Box("paint", "#1C6E8C", 200f, 0.04f, L, -(BL + 122f), 0.02f, 0);
            for (int i = 0; i < 7; i++)
                b.Box("glow", "#E8FBFF", rng.Range(2f, 6f), 0.03f, 0.15f, -(BL + rng.Range(9.5f, 26f)), 0.1f, rng.Range(-L / 2, L / 2), new Rot(0, HalfPi + rng.Range(-0.2f, 0.2f), 0));
            // the turbines: one every slice on the shore, sometimes a second further out
            float spin = design * 0.7f + rng.Range(0, 1f);
            RouteProps.Windmill(b, -(BL + 9f), 0.1f, rng.Range(-8f, 8f), 22f, spin);                   // blade tips stay off the road
            if (design % 2 == 0) RouteProps.Windmill(b, -(BL + 30f), 0.06f, rng.Range(-14f, 14f), 24f, spin + 0.9f);
            for (int i = 0; i < 2; i++) RouteProps.Windmill(b, -(BL + rng.Range(55f, 80f)), 0.02f, rng.Range(-L / 2, L / 2), 26f, spin + i);
            // inland (right): grass slopes, rocks, a few houses
            b.Box("paint", "#86A55A", 40f, 0.06f, L, BL + 20f, 0.05f, 0);
            for (int i = 0; i < 3; i++) b.Sphere("paint", "#8A8A80", rng.Range(0.6f, 1.4f), rng.Range(BL + 1, BL + 15), 0.3f, rng.Range(-L / 2, L / 2), 6, 1.2f, 0.7f, 1f);
            if (rng.Chance(0.4)) SceneryProvinces.SariSari(b, rng, R + 3.2f, rng.Range(-10f, 10f), 1f);
            Hills(b, rng, 1f, new[] { "#6A994E", "#7FA65B", "#5C8D3E" });
            SceneryProvinces.PowerPole(b, rng, 1f);
            if (landmark)
            {
                // Kapurpurawan: wind-carved white rock on the shore
                float x = -(BL + 14f);
                for (int i = 0; i < 6; i++)
                    b.Sphere("paint", i % 2 == 0 ? "#F4F1EA" : "#E6E1D6", rng.Range(2f, 3.6f), x - rng.Range(0, 8f), rng.Range(1.2f, 2.8f), -6f + i * 2.4f, 8, rng.Range(0.6f, 1.1f), rng.Range(1.2f, 1.8f), 0.9f);
                b.Box("paint", "#F4F1EA", 3f, 0.8f, 6f, x - 2f, 4.6f, 1f, new Rot(0.2f, 0.4f, 0.15f));                  // the "hooked" overhang
            }
        }

        // ------------------------------------------------------------------ Quiapo
        private static readonly string[] Umbrellas = { "#E63946", "#457B9D", "#F4A261", "#2A9D8F", "#FFB703", "#8338EC" };

        /// <summary>Curb-side vendor under a beach umbrella: candles, sampaguita, amulets, herbs.</summary>
        private static void UmbrellaVendor(MeshBuilder b, GameRandom rng, float side, float z)
        {
            float x = side * (R + 1.7f);
            b.Box("paint", "#6B4F35", 1.0f, 0.75f, 1.4f, x, SY + 0.38f, z);
            b.Cylinder("paint", "#444444", 0.03f, 0.03f, 2.3f, 6, x, SY + 1.15f, z);
            b.Cylinder("paint", rng.Pick(Umbrellas), 0.05f, 1.25f, 0.5f, 8, x, SY + 2.4f, z);
            string[] wares = { "#F94144", "#F9C74F", "#FFFFFF", "#90BE6D", "#7A1F2B" };
            for (int i = 0; i < 6; i++) b.Box("paint", wares[(i + rng.Int(0, 4)) % wares.Length], 0.06f, rng.Range(0.25f, 0.5f), 0.06f, x + rng.Range(-0.35f, 0.35f), SY + 0.95f, z + rng.Range(-0.55f, 0.55f));
            b.Push(new V3(x + side * 0.7f, SY, z), new Rot(0, -side * HalfPi, 0));
            PropBuilder.AddPerson(b, rng.Int(0, 7), false);
            b.Pop();
        }

        /// <summary>
        /// Quiapo: tight old buildings with signs and wires, the umbrella vendors and the crowds of
        /// Plaza Miranda. Landmark: Quiapo Church (the Black Nazarene's basilica) with its cream
        /// baroque facade, twin towers and dome, the plaza in front.
        /// </summary>
        private static void Quiapo(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float s in Sides)
            {
                bool plaza = landmark && s > 0;
                if (!plaza)
                {
                    float z = -L / 2;
                    while (z < L / 2 - 2)
                    {
                        float w = Math.Min(rng.Range(6f, 9f), L / 2 - z);
                        float h = rng.Pick(new[] { 8f, 10f, 12f, 15f }), d = rng.Range(8f, 11f), cx = s * (BL + d / 2);
                        SceneryBuilder.FacadeBox(b, "tex:facade|" + rng.Pick(SceneryBuilder.Walls), d, h, w - 0.2f, cx, SY + h / 2, z + w / 2, 6f);
                        NightKit.Windows(b, rng, s * BL, s < 0, z + w / 2, w - 1f, SY + 3.5f, h - 4f);
                        b.Box("paint", rng.Pick(SignColors), 0.3f, 1.0f, w - 0.6f, s * (BL - 0.2f), SY + 3.0f, z + w / 2);
                        b.Box("paint", "#5A5A5A", 2.0f, 0.12f, w - 0.4f, s * (BL - 1f), SY + 2.4f, z + w / 2);   // awning
                        z += w;
                    }
                }
                int vendors = rng.Int(1, 3);
                for (int i = 0; i < vendors; i++) UmbrellaVendor(b, rng, s, rng.Range(-L / 2 + 3, L / 2 - 3));
                SceneryCities.Pedestrians(b, rng, s, R + 0.8f, BL - 0.4f, 6);
            }
            // tangled overhead wires
            for (int i = 0; i < 3; i++) b.Box("paint", "#222222", 2 * BL, 0.04f, 0.04f, 0, SY + 9.6f + i * 0.35f, rng.Range(-L / 2, L / 2), new Rot(0, rng.Range(-0.2f, 0.2f), 0));
            NightKit.StreetLamp(b, -1f, R, rng.Range(-L / 2 + 6, L / 2 - 6), 6.5f, "#3D3D3D");
            if (landmark)
            {
                float cx = BL + 14f, cz = 2f;
                const string cream = "#EDE3C8", trim = "#D8C69D";
                b.Box("paint", "#CFC6B4", 12f, 0.06f, 30f, BL + 6f, SY + 0.03f, cz);                                       // Plaza Miranda
                SceneryCities.Pedestrians(b, rng, 1f, BL + 1f, BL + 11f, 8);
                b.Box("paint", cream, 16f, 14f, 18f, cx + 4f, SY + 7f, cz);                                                // nave
                b.Box("paint", cream, 1.4f, 17f, 15f, cx - 4.6f, SY + 8.5f, cz);                                           // facade
                b.Cylinder("paint", trim, 0f, 7.6f, 3.6f, 3, cx - 4.6f, SY + 18.8f, cz, new Rot((float)(Math.PI / 2), 0, (float)(Math.PI / 2)));
                b.Box("paint", "#5A3A22", 0.2f, 5f, 3.4f, cx - 5.35f, SY + 2.5f, cz);
                b.Cylinder("glass", "#3A6EA5", 1.1f, 1.1f, 0.15f, 12, cx - 5.35f, SY + 10f, cz, new Rot(0, 0, HalfPi));
                b.Cylinder("nightglow", "#FFD58A", 1.0f, 1.0f, 0.16f, 12, cx - 5.4f, SY + 10f, cz, new Rot(0, 0, HalfPi));
                foreach (float e in new[] { -9f, 9f })                                                                     // twin towers
                {
                    b.Box("paint", cream, 4.6f, 20f, 4.6f, cx - 3.4f, SY + 10f, cz + e);
                    b.Box("paint", "#2B2D42", 4.7f, 2.2f, 1.6f, cx - 3.4f, SY + 16f, cz + e);
                    b.Cylinder("paint", trim, 0f, 2.6f, 3.4f, 8, cx - 3.4f, SY + 21.7f, cz + e);
                    b.Box("gold", "#C9A227", 0.15f, 1.2f, 0.15f, cx - 3.4f, SY + 24f, cz + e);
                }
                b.Cylinder("paint", cream, 4f, 4f, 3f, 12, cx + 8f, SY + 15.5f, cz);
                b.Sphere("paint", "#C9C2B0", 4f, cx + 8f, SY + 17f, cz, 12, 1f, 1.1f, 1f);                                    // dome
                for (float lz = cz - 12; lz <= cz + 12; lz += 1.6f) b.Box("glow", "#FFE8B0", 0.14f, 0.14f, 0.14f, BL + 0.2f, SY + 2.4f, lz); // candle-lit fence
            }
        }

        // ------------------------------------------------------------------ Divisoria
        /// <summary>A row of tarp-roofed tiangge stalls on the sidewalk (off the road).</summary>
        private static void TianggeRow(MeshBuilder b, GameRandom rng, float side, float z0, float z1)
        {
            string[] tarps = { "#1F6FB2", "#E63946", "#F4A261", "#2A9D8F", "#FFB703" };
            string[] goods = { "#FF006E", "#FFBE0B", "#3A86FF", "#8338EC", "#06D6A0", "#FB5607", "#FFFFFF" };
            for (float z = z0; z < z1 - 2.5f; z += 3f)
            {
                float x = side * (R + 2.0f);
                b.Box("paint", rng.Pick(tarps), 2.6f, 0.05f, 2.9f, x, SY + 2.5f, z + 1.5f, new Rot(0, 0, side * 0.1f));
                b.Box("paint", "#8D6E4F", 1.6f, 0.08f, 2.6f, x, SY + 0.85f, z + 1.5f);
                for (int i = 0; i < 5; i++) b.Box("paint", rng.Pick(goods), 0.4f, 0.16f, 0.45f, x + rng.Range(-0.5f, 0.5f), SY + 0.98f, z + 0.4f + i * 0.5f);
                for (int i = 0; i < 3; i++) b.Box("paint", rng.Pick(goods), 0.04f, 0.7f, 0.5f, x + side * 1.1f, SY + 1.85f, z + 0.6f + i * 0.8f);
            }
        }

        /// <summary>
        /// Divisoria: wholesale buildings plastered with banners, tiangge stalls crowding the
        /// sidewalks, karitons and shoppers with big bags. Landmark: the 168 Mall block.
        /// </summary>
        private static void Divisoria(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float s in Sides)
            {
                bool mall = landmark && s < 0;
                if (!mall)
                {
                    float z = -L / 2;
                    while (z < L / 2 - 2)
                    {
                        float w = Math.Min(rng.Range(7f, 11f), L / 2 - z);
                        float h = rng.Pick(new[] { 9f, 12f, 15f }), d = rng.Range(9f, 12f), cx = s * (BL + d / 2);
                        SceneryBuilder.FacadeBox(b, "tex:facade|" + rng.Pick(SceneryBuilder.Walls), d, h, w - 0.2f, cx, SY + h / 2, z + w / 2, 6f);
                        NightKit.Windows(b, rng, s * BL, s < 0, z + w / 2, w - 1f, SY + 5f, h - 5.5f);
                        b.Box("paint", rng.Pick(Umbrellas), 0.12f, 1.6f, w - 1f, s * (BL - 0.08f), SY + 4f, z + w / 2);   // banner
                        z += w;
                    }
                }
                TianggeRow(b, rng, s, -L / 2, L / 2);
                SceneryCities.Pedestrians(b, rng, s, BL - 2.2f, BL - 0.3f, 5);
            }
            // banners and wires across the street
            for (int i = 0; i < 2; i++)
            {
                float z = -L / 2 + (i + 0.5f) * L / 2;
                b.Box("paint", "#222222", 2 * BL, 0.04f, 0.04f, 0, SY + 9.8f, z);
                b.Box("paint", rng.Pick(Umbrellas), 6f, 1.1f, 0.05f, rng.Range(-2f, 2f), SY + 9.1f, z);
            }
            if (design == 1) b.Append(RouteProps.Kariton(rng.Int(0, 2)), new V3(BL - 1.4f, SY, rng.Range(-10f, 10f)), new Rot(0, (float)Math.PI, 0), 1f);
            if (landmark)
            {
                // 168 Mall: a big boxy mall with a lit sign band and crowds at the doors
                float cx = -(BL + 14f);
                SceneryBuilder.FacadeBox(b, "tex:facade|#F7EDE2", 26f, 18f, L - 2f, cx, SY + 9f, 0, 7f);
                b.Box("paint", "#C8102E", 0.4f, 3f, 22f, -(BL + 1.1f), SY + 13f, 0);
                b.Box("glow", "#FFD166", 0.42f, 0.4f, 22f, -(BL + 1.12f), SY + 11.4f, 0);
                b.Box("glass", "#22344A", 0.1f, 4f, 16f, -(BL + 1.05f), SY + 2.2f, 0);
                b.Box("nightglow", "#FFE8B0", 0.11f, 3.6f, 15f, -(BL + 1.06f), SY + 2.2f, 0);
                SceneryCities.Pedestrians(b, rng, -1f, R + 0.8f, BL - 0.3f, 6);
            }
        }

        // ------------------------------------------------------------------ Albay
        /// <summary>Nipa hut on stilts with a thatched roof.</summary>
        private static void NipaHut(MeshBuilder b, GameRandom rng, float x, float z)
        {
            foreach (float e in new[] { -1.3f, 1.3f }) foreach (float f in new[] { -1.3f, 1.3f }) b.Box("paint", "#6B4F35", 0.15f, 1.3f, 0.15f, x + e, SY + 0.65f, z + f);
            b.Box("paint", "#C9A66B", 3f, 2f, 3f, x, SY + 2.3f, z);
            b.Box("paint", "#3B2A1E", 0.05f, 0.9f, 0.9f, x - Math.Sign(x) * 1.52f, SY + 2.4f, z);
            b.Cylinder("paint", "#9C7A3C", 0f, 2.9f, 2.2f, 4, x, SY + 4.4f, z, new Rot(0, (float)(Math.PI / 4), 0));
        }

        /// <summary>
        /// Albay: green rice paddies and coconut groves under Mayon (drawn by the backdrop), nipa huts
        /// and pili trees, roadside pasalubong stands. Landmark: the Cagsawa Ruins' belfry.
        /// </summary>
        private static void Albay(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float s in Sides)
            {
                // paddies: flooded squares with dikes, young rice
                for (int i = 0; i < 3; i++)
                {
                    float px = s * (BL + 6f + i * 10f), pz = rng.Range(-4f, 4f);
                    b.Box("water", "#6E9E8C", 9f, 0.06f, L - 4f, px, 0.06f, pz * 0.2f);
                    b.Box("paint", "#7A6A4A", 0.6f, 0.25f, L - 2f, px + s * 4.8f, 0.12f, 0);
                    for (int r = 0; r < 6; r++) b.Box("paint", "#8DC46A", 7f, 0.2f, 0.4f, px, 0.16f, -L / 2 + 4 + r * 6.4f);
                }
                for (int i = 0; i < rng.Int(1, 3); i++) SceneryProvinces.CoconutTree(b, rng, s * rng.Range(R + 1.4f, BL + 2f), SY, rng.Range(-L / 2, L / 2), rng.Range(6f, 9.5f));
            }
            float hutSide = design % 2 == 0 ? 1f : -1f;
            if (!landmark || hutSide < 0) NipaHut(b, rng, hutSide * (BL + 5f), rng.Range(-10f, 10f));
            if (design == 1 || design == 3)
            {
                // a pili-and-Bicol-Express pasalubong stand
                float x = R + 2.2f, z = rng.Range(-10f, 10f);
                b.Box("paint", "#8D6E4F", 1.4f, 0.9f, 2.4f, x, SY + 0.45f, z);
                b.Box("paint", "#2E7D4F", 1.8f, 0.06f, 2.8f, x, SY + 2.3f, z, new Rot(0, 0, 0.15f));
                foreach (float e in new[] { -1.1f, 1.1f }) b.Box("paint", "#6B4F35", 0.06f, 2.2f, 0.06f, x - 0.6f, SY + 1.1f, z + e);
                for (int i = 0; i < 6; i++) b.Box("paint", i % 2 == 0 ? "#8C5A2B" : "#B3261E", 0.25f, 0.15f, 0.25f, x - 0.2f, SY + 1.0f, z - 0.8f + i * 0.32f);
            }
            if (rng.Chance(0.5)) VendorBuilder.Random(b, rng, EnvironmentKind.Bicol, rng.Chance(0.5) ? -1f : 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            if (design == 0) b.Append(EventBuilder.Carabao(0), new V3(-(BL + 12f), 0.1f, rng.Range(-8f, 8f)), new Rot(0, 0.6f, 0), 1f);  // a carabao in the paddy
            SceneryProvinces.PowerPole(b, rng, rng.Chance(0.5) ? -1f : 1f);
            if (landmark)
            {
                // Cagsawa Ruins: the lone belfry and broken walls left by the 1814 eruption
                float cx = BL + 14f, cz = 0f;
                const string stone = "#7D6E5D", dark = "#5E5245";
                for (int i = 0; i < 4; i++) b.Box("paint", i % 2 == 0 ? stone : dark, 5f - i * 0.6f, 4.2f, 5f - i * 0.6f, cx, SY + 2.1f + i * 4.2f, cz);
                b.Box("paint", "#2B2D42", 2.4f, 2f, 2.6f, cx, SY + 13.6f, cz);                                     // belfry opening
                b.Box("paint", "#5C8D3E", 2f, 1.2f, 2f, cx, SY + 17.4f, cz);                                       // ferns growing on top
                foreach (float e in new[] { 8f, 14f, 20f }) b.Box("paint", dark, 1.2f, rng.Range(2f, 5f), rng.Range(3f, 6f), cx + rng.Range(-2f, 4f), SY + 1.5f, cz + e); // broken church walls
                b.Box("paint", "#6E9E5A", 20f, 0.05f, 34f, cx + 2f, SY + 0.03f, cz + 6f);
            }
        }

        // ------------------------------------------------------------------ Lahar channel
        /// <summary>
        /// The lahar channel the road crosses: a wide grey riverbed of volcanic sand and boulders
        /// between dikes, "BAWAL HUMINTO" signs. 2 slices long (see RouteSections.LaharLength).
        /// </summary>
        private static void Lahar(MeshBuilder b, GameRandom rng)
        {
            foreach (float s in Sides)
            {
                b.Box("paint", "#8A847B", 80f, 0.12f, L + 0.2f, s * (R + 40f), 0.1f, 0);                          // sediment covering the ground
                for (int i = 0; i < 6; i++)
                    b.Sphere("paint", rng.Pick(new[] { "#5E5A55", "#6F6A63", "#4F4B47" }), rng.Range(0.5f, 1.8f), s * rng.Range(R + 1.5f, R + 40f), 0.3f, rng.Range(-L / 2, L / 2), 7, 1.2f, 0.75f, 1f);
                for (int i = 0; i < 3; i++) b.Box("paint", "#7A746B", rng.Range(6f, 14f), 0.3f, 1.2f, s * rng.Range(R + 6f, R + 30f), 0.2f, rng.Range(-L / 2, L / 2), new Rot(0, rng.Range(-0.4f, 0.4f), 0)); // flow ridges
                // a thin stream in the channel
                b.Box("water", "#7C8C8E", 3f, 0.06f, L + 0.2f, s * (R + rng.Range(10f, 20f)), 0.18f, 0);
                // guard posts with red-white bands along the crossing
                for (float pz = -L / 2 + 2; pz < L / 2; pz += 5f)
                {
                    b.Box("paint", "#F1F1F1", 0.18f, 0.9f, 0.18f, s * (R + 0.5f), 0.45f, pz);
                    b.Box("paint", "#D62828", 0.19f, 0.2f, 0.19f, s * (R + 0.5f), 0.7f, pz);
                }
            }
            // "LAHAR CHANNEL · BAWAL HUMINTO" sign on the right, facing the jeepney
            float x = R + 1.6f, sz = -L / 2 + 3f;
            foreach (float e in new[] { -1.0f, 1.0f }) b.Box("paint", "#9EA1A6", 0.1f, 4.2f, 0.1f, x + e, 2.1f, sz);
            b.Box("paint", "#2B2B2B", 2.4f, 1.5f, 0.08f, x, 3.6f, sz + 0.05f);
            b.Quad("tex:lahar_sign", new V3(x - 1.15f, 2.9f, sz), new V3(x + 1.15f, 2.9f, sz), new V3(x + 1.15f, 4.3f, sz), new V3(x - 1.15f, 4.3f, sz), new V3(0, 0, -1), new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
        }
    }
}

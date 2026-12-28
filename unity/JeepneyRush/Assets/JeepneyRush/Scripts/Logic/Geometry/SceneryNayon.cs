using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Sa Aming Nayon (far-flung barrio, farm-to-market road): scenery slices for the barrio, the
    /// farmland and the river spillway, plus the route's own stop and fuel props: a bamboo waiting
    /// shed instead of the steel shed, a rustic stop marking instead of the painted box, and a
    /// sari-sari store selling bottled gasoline instead of a gas station. No modern station, no
    /// painted lines. Nothing stands on the lanes (|x| &gt; road half width) except the spillway's
    /// slab and the water running over it, which lie flat on the road.
    /// </summary>
    public static class SceneryNayon
    {
        private const float L = SceneryBuilder.ChunkLength;
        private const float R = SceneryBuilder.RoadHalfWidth;
        private const float SY = SceneryBuilder.SidewalkHeight;
        private const float BL = SceneryBuilder.SidewalkOuter;
        private static readonly float[] Sides = { -1f, 1f };
        private static readonly string[] Leaves = { "#3F7A34", "#4F8F3A", "#2F6A2C" };
        private const string Bamboo = "#B8A05A", BambooDark = "#8F7A3E", Thatch = "#9C7A44";

        // ------------------------------------------------------------------ vegetation
        private static void Mango(MeshBuilder b, GameRandom rng, float x, float z, float s)
        {
            b.Cylinder("paint", "#5C4632", 0.28f * s, 0.4f * s, 3f * s, 7, x, 1.5f * s, z);
            for (int k = 0; k < 6; k++)
                b.Sphere("paint", Leaves[k % 3], 1.6f * s, x + rng.Range(-1.4f, 1.4f) * s, (3.8f + rng.Range(0f, 1.5f)) * s, z + rng.Range(-1.4f, 1.4f) * s, 7, 1.2f, 0.85f, 1.1f);
        }

        private static void Banana(MeshBuilder b, GameRandom rng, float x, float z)
        {
            b.Cylinder("paint", "#7D8A4A", 0.14f, 0.2f, 2.2f, 6, x, SY + 1.1f, z);
            for (int k = 0; k < 6; k++)
            {
                float a = k / 6f * (float)(Math.PI * 2) + rng.Range(0f, 0.6f);
                b.Push(new V3(x, SY + 2.2f, z), new Rot(0, a, 0));
                b.Box("paint", k % 2 == 0 ? "#79B24A" : "#5C8A3A", 0.7f, 0.04f, 2.1f, 0, 0.1f, 0.95f, new Rot(-0.25f, 0, 0));
                b.Pop();
            }
        }

        private static void BambooClump(MeshBuilder b, GameRandom rng, float x, float z)
        {
            for (int k = 0; k < 8; k++)
            {
                float h = rng.Range(7f, 10.5f), lean = rng.Range(-0.25f, 0.25f);
                float bx = x + rng.Range(-0.7f, 0.7f), bz = z + rng.Range(-0.7f, 0.7f);
                b.Cylinder("paint", "#8FAE4A", 0.06f, 0.09f, h, 5, bx, h / 2, bz, new Rot(rng.Range(-0.15f, 0.15f), 0, lean));
                b.Sphere("paint", "#7FB54A", 0.9f, bx - (float)Math.Sin(lean) * h * 0.5f, h * 0.95f, bz, 6, 1.1f, 1.8f, 1.1f);
            }
        }

        private static void Shrub(MeshBuilder b, GameRandom rng, float x, float z) =>
            b.Sphere("paint", Leaves[rng.Int(0, 2)], rng.Range(0.6f, 1.1f), x, SY + 0.3f, z, 6, 1.3f, 0.8f, 1.2f);

        /// <summary>A tree, palm, banana or bamboo clump somewhere along a side.</summary>
        private static void Greenery(MeshBuilder b, GameRandom rng, float side, float xMin, float xMax, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = side * rng.Range(xMin, xMax), z = rng.Range(-L / 2 + 1, L / 2 - 1), pick = (float)rng.Next();
                if (pick < 0.3f) Mango(b, rng, x + side * 2f, z, rng.Range(0.9f, 1.3f));
                else if (pick < 0.55f) SceneryProvinces.CoconutTree(b, rng, x, SY, z, rng.Range(6.5f, 9.5f));
                else if (pick < 0.78f) Banana(b, rng, x, z);
                else BambooClump(b, rng, x + side * 1.5f, z);
            }
        }

        // ------------------------------------------------------------------ barrio houses
        /// <summary>A small hollow-block house with a rusty GI roof, a clothes line in front.</summary>
        private static void HollowBlockHouse(MeshBuilder b, GameRandom rng, float x, float z, float side)
        {
            string wall = rng.Pick(new[] { "#E9D8A6", "#A8DADC", "#F1C6B8", "#D8E2C6" });
            b.Box("paint", wall, 3.6f, 2.8f, 4.4f, x, SY + 1.4f, z);
            b.Box("glass", "#2B3440", 0.05f, 1.0f, 1.0f, x - side * 1.81f, SY + 1.6f, z - 1.1f);
            b.Box("nightglow", "#FFD58A", 0.06f, 0.8f, 0.8f, x - side * 1.82f, SY + 1.6f, z - 1.1f);
            b.Box("paint", "#7A4A2A", 0.05f, 2.0f, 0.9f, x - side * 1.81f, SY + 1.0f, z + 1.0f);
            string roof = rng.Pick(new[] { "#8A8F95", "#9C5B33", "#7D8590" });
            foreach (float s in Sides) b.Box("paint", roof, 2.3f, 0.06f, 4.9f, x + s * 1.0f, SY + 3.3f, z, new Rot(0, 0, -s * 0.38f));
            if (rng.Chance(0.6))
            {
                // sampayan: a clothes line with laundry between two posts
                float cx = x - side * 2.6f;
                foreach (float e in new[] { -2f, 2f }) b.Box("paint", "#6B5034", 0.08f, 2f, 0.08f, cx, SY + 1f, z + e);
                string[] cols = { "#E63946", "#F4F1DE", "#457B9D", "#FFB703", "#2A9D8F" };
                for (int i = 0; i < 5; i++) b.Box("paint", cols[i], 0.04f, 0.6f, 0.55f, cx, SY + 1.6f, z - 1.4f + i * 0.7f);
            }
        }

        private static void BambooFence(MeshBuilder b, float x, float z0, float z1)
        {
            for (float z = z0; z < z1; z += 1.2f) b.Cylinder("paint", "#A9C46A", 0.04f, 0.04f, 1f, 5, x, SY + 0.5f, z);
            foreach (float y in new[] { 0.4f, 0.8f }) b.Box("paint", "#A9C46A", 0.05f, 0.05f, z1 - z0, x, SY + y, (z0 + z1) / 2);
        }

        /// <summary>
        /// Barrio: nipa huts on stilts and hollow-block houses among mango, banana, bamboo and coconut,
        /// bamboo fences, chickens, a basketball hoop. Landmark: the barrio chapel (kapilya) with its bell.
        /// </summary>
        public static void Barrio(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float side in Sides)
            {
                bool chapelHere = landmark && side > 0;
                float z = -L / 2 + rng.Range(2f, 6f);
                while (z < L / 2 - 6f)
                {
                    if (chapelHere && Math.Abs(z) < 12f) { z += 8f; continue; }
                    if (rng.Chance(0.55)) SceneryProvinces.BahayKubo(b, side * rng.Range(BL + 2.5f, BL + 6f), z + 2f, rng.Range(-0.3f, 0.3f) + (side > 0 ? (float)Math.PI : 0f));
                    else HollowBlockHouse(b, rng, side * rng.Range(BL + 3f, BL + 6f), z + 2.2f, side);
                    z += rng.Range(11f, 16f);
                }
                Greenery(b, rng, side, BL + 9f, BL + 20f, 3);
                Greenery(b, rng, side, R + 1.2f, BL - 0.5f, 1);
                if (rng.Chance(0.5)) BambooFence(b, side * (BL - 0.4f), rng.Range(-L / 2, -4f), rng.Range(4f, L / 2));
                if (rng.Chance(0.6)) Shrub(b, rng, side * rng.Range(R + 0.6f, R + 2f), rng.Range(-L / 2, L / 2));
                SceneryCities.Pedestrians(b, rng, side, R + 0.8f, BL - 0.8f, rng.Int(0, 2));
            }
            if (design == 1 || design == 3)
            {
                // the barrio's dirt basketball court
                float cs = design == 1 ? -1f : 1f;
                b.Box("paint", "#B79A6E", 8f, 0.04f, 12f, cs * (BL + 6f), SY + 0.02f, 4f);
                SceneryProvinces.BasketballHoop(b, cs * (BL + 6f), 9.5f, cs);
            }
            if (design == 2) SceneryProvinces.SariSari(b, rng, -(R + 3.4f), rng.Range(-10f, 10f), -1f);
            if (rng.Chance(0.3)) { float ks = rng.Chance(0.5) ? -1f : 1f; NayonTraffic.KiteKids(b, rng, ks * (BL + 1.5f), rng.Range(-12f, 12f), ks, SY); } // kids flying saranggola
            SceneryProvinces.PowerPole(b, rng, rng.Chance(0.5) ? -1f : 1f);
            if (rng.Chance(0.45)) VendorBuilder.Random(b, rng, EnvironmentKind.Nayon, rng.Chance(0.5) ? -1f : 1f, SY, rng.Range(-L / 2 + 4, L / 2 - 4));
            Hills(b, rng);
            if (landmark)
            {
                // kapilya: a small whitewashed chapel with a GI roof, a cross and a bell on a frame
                float cx = BL + 6f, cz = 0f;
                b.Box("paint", "#F4F1E8", 6f, 4.2f, 9f, cx, SY + 2.1f, cz);
                foreach (float s in Sides) b.Box("paint", "#8A8F95", 3.6f, 0.07f, 9.6f, cx + s * 1.6f, SY + 4.9f, cz, new Rot(0, 0, -s * 0.5f));
                b.Box("paint", "#F4F1E8", 0.3f, 1.6f, 4f, cx - 3f, SY + 4.7f, cz);                                     // gable front
                b.Box("paint", "#5A3A22", 0.06f, 2.4f, 1.6f, cx - 3.02f, SY + 1.2f, cz);                               // door
                b.Box("paint", "#C9A227", 0.12f, 1.2f, 0.14f, cx - 3.05f, SY + 6.1f, cz);                              // cross
                b.Box("paint", "#C9A227", 0.12f, 0.14f, 0.7f, cx - 3.05f, SY + 6.3f, cz);
                foreach (float e in new[] { -0.8f, 0.8f }) b.Box("paint", "#6B5034", 0.14f, 3.4f, 0.14f, cx - 4.6f, SY + 1.7f, cz + 6f + e);
                b.Box("paint", "#6B5034", 0.14f, 0.14f, 1.8f, cx - 4.6f, SY + 3.4f, cz + 6f);
                b.Cylinder("paint", "#8C6A2E", 0.15f, 0.35f, 0.5f, 10, cx - 4.6f, SY + 2.95f, cz + 6f);           // the bell
            }
        }

        // ------------------------------------------------------------------ farmland
        /// <summary>
        /// Bukid: rice paddies and corn on both sides with dikes, a carabao and a farmer, nipa huts
        /// far apart, a cut bank with loose stones. Landmark: palay drying on mats and a kiskisan (rice mill).
        /// </summary>
        public static void Bukid(MeshBuilder b, GameRandom rng, int design, bool landmark)
        {
            foreach (float side in Sides)
            {
                bool corn = (design + (side > 0 ? 1 : 0)) % 3 == 0;
                for (float pz = -L / 2; pz < L / 2; pz += 10f)
                    for (float px = BL + 1f; px < BL + 40f; px += 9.5f)
                    {
                        if (corn)
                        {
                            b.Box("paint", "#8C6B45", 9f, 0.1f, 9.6f, side * (px + 4.5f), 0.06f, pz + 5f);
                            for (int r = 0; r < 4; r++) for (int c = 0; c < 3; c++)
                                b.Box("paint", r % 2 == 0 ? "#7FA83A" : "#6E9630", 0.25f, 1.6f, 0.25f, side * (px + 1.5f + c * 2.9f), 0.85f, pz + 1.2f + r * 2.4f);
                        }
                        else
                        {
                            string col = rng.Pick(new[] { "#7CB518", "#5C9E1F", "#9ACD32", "#6FA8A0" });
                            b.Box(col == "#6FA8A0" ? "water" : "paint", col, 9f, 0.1f, 9.6f, side * (px + 4.5f), 0.06f, pz + 5f);
                            if (col != "#6FA8A0") for (int r = 0; r < 6; r++) b.Box("paint", Palette.Shade(col, 0.8f), 8.4f, 0.18f, 0.12f, side * (px + 4.5f), 0.18f, pz + 1f + r * 1.5f);
                        }
                        b.Box("paint", "#7A6A4A", 0.4f, 0.25f, 9.8f, side * (px + 9.2f), 0.13f, pz + 5f); // dike
                    }
                Greenery(b, rng, side, R + 1.2f, BL - 0.5f, rng.Int(0, 2));
                if (rng.Chance(0.5)) Greenery(b, rng, side, BL + 30f, BL + 45f, 2);
                // loose stones on the shoulder
                for (int i = 0; i < 5; i++) b.Sphere("paint", rng.Pick(new[] { "#8C8378", "#6E675E", "#A39A8C" }), rng.Range(0.15f, 0.4f), side * rng.Range(R + 0.4f, BL - 0.4f), SY + 0.05f, rng.Range(-L / 2, L / 2), 5, 1.2f, 0.6f, 1f);
            }
            // children flying saranggola from the dikes (the wind over the open fields)
            if (rng.Chance(0.55)) { float ks = rng.Chance(0.5) ? -1f : 1f; NayonTraffic.KiteKids(b, rng, ks * (BL + rng.Range(3f, 12f)), rng.Range(-12f, 12f), ks, 0.25f); }
            float hutSide = design % 2 == 0 ? 1f : -1f;
            if (!landmark) SceneryProvinces.BahayKubo(b, hutSide * (BL + rng.Range(8f, 14f)), rng.Range(-10f, 10f), rng.Range(0f, 6.28f));
            if (design != 2) SceneryProvinces.Carabao(b, -hutSide * (BL + rng.Range(6f, 16f)), rng.Range(-12f, 12f), rng.Range(0f, 6.28f));
            if (design == 1)
            {
                // a farmer under a salakot with a plough behind the carabao
                b.Push(new V3(-hutSide * (BL + 9f), SY, 4f), new Rot(0, rng.Range(0f, 6.28f), 0));
                PropBuilder.AddPerson(b, 3, false);
                b.Cylinder("paint", "#C9A66B", 0f, 0.42f, 0.25f, 10, 0, 1.95f, 0);
                b.Pop();
            }
            if (design == 3)
            {
                // a cut bank on one side: a low earth wall with roots and stones
                float cs = -hutSide;
                b.Box("paint", "#8A6A44", 2f, 2.4f, L, cs * (BL + 1f), SY + 1.2f, 0);
                b.Box("paint", "#5E8C3A", 2.2f, 0.4f, L, cs * (BL + 1.1f), SY + 2.5f, 0);
            }
            Hills(b, rng);
            if (landmark)
            {
                // palay drying on mats by the road, sacks of rice and the barrio's kiskisan (rice mill)
                float s = 1f;
                for (int i = 0; i < 3; i++) b.Box("paint", "#E3C46A", 3f, 0.04f, 4f, s * (R + 2.2f), SY + 0.03f, -12f + i * 4.6f);
                for (int i = 0; i < 4; i++) b.Sphere("paint", "#D9CFB4", 0.3f, s * (R + 4.2f), SY + 0.3f, -2f + i * 0.7f, 6, 1f, 1.2f, 0.9f);
                float mx = BL + 7f;
                b.Box("paint", "#9AA0A6", 6f, 4.2f, 8f, mx, SY + 2.1f, 6f);
                foreach (float side in Sides) b.Box("paint", "#7D8590", 3.5f, 0.07f, 8.6f, mx + side * 1.6f, SY + 4.8f, 6f, new Rot(0, 0, -side * 0.42f));
                b.Box("paint", "#2B2B2B", 0.06f, 2.6f, 2.6f, mx - 3.02f, SY + 1.3f, 6f);
                b.Cylinder("paint", "#6E6E72", 0.22f, 0.22f, 3.4f, 8, mx + 1.5f, SY + 6f, 8f);                      // the mill's chimney
                b.Box("paint", "#C8102E", 0.06f, 0.6f, 3.4f, mx - 3.04f, SY + 3.4f, 6f);                          // KISKISAN board
            }
        }

        // ------------------------------------------------------------------ river spillway
        /// <summary>Tile size (m) of the running-water textures: 40 m slices hold whole tiles, so the water is seamless.</summary>
        private const float FlowTile = 8f;

        /// <summary>Flat water surface scrolled by the session (<c>tex:river_flow</c> / <c>tex:spillway_flow</c>): u runs across the road, downstream to +x.</summary>
        private static void Flow(MeshBuilder b, string tex, float x0, float x1, float y, float z0, float z1)
        {
            V2 Uv(float x, float z) => new V2(x / FlowTile, (z + L / 2) / FlowTile);
            b.Quad("tex:" + tex, new V3(x0, y, z0), new V3(x0, y, z1), new V3(x1, y, z1), new V3(x1, y, z0), new V3(0, 1, 0), Uv(x0, z0), Uv(x0, z1), Uv(x1, z1), Uv(x1, z0));
        }

        private static readonly string[] Stones = { "#8C8378", "#6E675E", "#A39A8C", "#7D766B" };

        /// <summary>
        /// The river spillway, down in the river valley (the road dips <see cref="RouteSections.SpillwayDepth"/> m
        /// to reach it): a wide river running left to right under and over a rough concrete slab. Upstream the
        /// water piles against the slab, runs across it in a shallow sheet over loose rocks, and tumbles off the
        /// downstream lip onto boulders. Red-white depth posts mark both edges; earth banks rise to the fields on
        /// both sides of the valley. 2 slices long (RouteSections.SpillwayLength). Only the flat slab, the
        /// water sheet and flat stones lie on the lanes.
        /// </summary>
        public static void Spillway(MeshBuilder b, GameRandom rng)
        {
            const float zA = -L / 2 - 0.1f, zB = L / 2 + 0.1f;
            foreach (float side in Sides)
            {
                bool down = side > 0; // downstream (right): the water has dropped off the slab
                float wy = down ? -0.85f : -0.28f;
                const float RW = 22f; // river width beside the slab, out to the steep bank
                b.Box("paint", "#857A66", RW + 2f, 0.1f, L + 0.2f, side * (R + RW / 2f), wy - 0.55f, 0);           // river bed
                Flow(b, "river_flow", down ? R + 0.3f : -R - RW - 1f, down ? R + RW + 1f : -R - 0.3f, wy, zA, zB);  // the running river
                // boulders and gravel bars sticking out of the current
                for (int i = 0; i < 12; i++)
                {
                    float r = rng.Range(0.35f, 1.2f);
                    b.Sphere("paint", rng.Pick(Stones), r, side * rng.Range(R + 2.5f, R + RW - 2f), wy - r * 0.25f, rng.Range(-L / 2, L / 2), 6, 1.2f, 0.55f, 1f);
                }
                b.Box("paint", "#B2A68E", rng.Range(4f, 7f), 0.25f, rng.Range(6f, 12f), side * rng.Range(R + 8f, R + 16f), wy + 0.05f, rng.Range(-L / 2 + 6, L / 2 - 6)); // gravel bar
                // the river cut: steep earth banks rising well above the road to the fields on top (the road
                // came down to the river), roots and stones in the bank, bamboo and trees along the top
                float top = RouteSections.SpillwayDepth + 1.4f, bx = R + RW + 1.2f;
                b.Box("paint", "#8A6A44", 3.2f, top - wy, L + 0.2f, side * bx, (top + wy) / 2f, 0, new Rot(0, 0, side * 0.28f));
                b.Box("paint", "#6E5234", 3.3f, 0.35f, L + 0.2f, side * (bx - 0.35f), wy + 0.6f, 0, new Rot(0, 0, side * 0.28f)); // wet line
                for (int i = 0; i < 8; i++) b.Sphere("paint", rng.Pick(Stones), rng.Range(0.3f, 0.7f), side * (bx - rng.Range(0.6f, 1.3f)), rng.Range(wy, top - 0.6f), rng.Range(-L / 2, L / 2), 5, 1.2f, 0.8f, 1f);
                b.Box("paint", "#5E8C3A", 40f, 0.4f, L + 0.2f, side * (bx + 21.5f), top, 0);                                     // the fields up on top
                for (int i = 0; i < 3; i++) BambooClump(b, rng, side * rng.Range(bx + 2f, bx + 5f), rng.Range(-L / 2 + 3, L / 2 - 3));
                b.Push(new V3(0, top, 0), Rot.None); Greenery(b, rng, side, bx + 6f, bx + 30f, 3); b.Pop();
                for (int i = 0; i < 4; i++)
                {
                    float fx = side * (bx + 8f + i * 7f);
                    b.Box("paint", i % 2 == 0 ? "#7CB518" : "#5C9E1F", 6.5f, 0.12f, L - 2f, fx, top + 0.25f, 0);              // paddies on the terrace
                }
                // the slab's concrete sides, with rip-rap on the downstream face
                b.Box("paint", "#A9A398", 0.5f, down ? 1.1f : 0.5f, L + 0.2f, side * (R + 0.25f), down ? -0.5f : -0.2f, 0);
                if (down)
                    for (int i = 0; i < 26; i++)
                        b.Sphere("paint", rng.Pick(Stones), rng.Range(0.25f, 0.5f), R + rng.Range(0.5f, 2.2f), -0.75f, rng.Range(-L / 2, L / 2), 5, 1.2f, 0.7f, 1f);
                // depth posts along both edges
                for (float pz = -L / 2 + 2f; pz < L / 2; pz += 4.5f)
                {
                    b.Cylinder("paint", "#FFFFFF", 0.09f, 0.09f, 1.1f, 6, side * (R - 0.25f), 0.55f, pz);
                    b.Cylinder("paint", "#E63946", 0.095f, 0.095f, 0.3f, 6, side * (R - 0.25f), 0.85f, pz);
                }
            }
            // upstream: the river piles up against the slab in a band of white water
            for (int i = 0; i < 16; i++) b.Box("glow", "#E8F6F4", rng.Range(0.3f, 0.8f), 0.04f, rng.Range(1.2f, 3f), -R - rng.Range(0.4f, 1.6f), -0.24f, rng.Range(-L / 2, L / 2));
            // the slab: rough worn concrete with loose rocks, and the sheet of water running across it
            b.Box("paint", "#B0AA9E", R * 2f, 0.03f, L + 0.2f, 0, 0.015f, 0);
            for (int i = 0; i < 40; i++)
                b.Box("paint", rng.Pick(Stones), rng.Range(0.18f, 0.5f), 0.06f, rng.Range(0.15f, 0.45f), rng.Range(-R + 0.3f, R - 0.3f), 0.07f, rng.Range(-L / 2 + 0.3f, L / 2 - 0.3f), new Rot(0, rng.Range(0f, 3f), 0)); // loose rocks (flat: drivable)
            Flow(b, "spillway_flow", -R, R, 0.065f, zA, zB);
            // downstream: the water tumbles off the lip onto the rocks
            for (int i = 0; i < 22; i++) b.Box("glow", "#F2FBFA", rng.Range(0.3f, 0.7f), rng.Range(0.3f, 0.7f), rng.Range(1.2f, 3.5f), R + rng.Range(0.4f, 1.8f), rng.Range(-0.7f, -0.2f), rng.Range(-L / 2, L / 2), new Rot(0, 0, 0.6f));
            if (rng.Chance(0.6)) SceneryProvinces.Carabao(b, -(R + rng.Range(9f, 16f)), rng.Range(-10f, 10f), rng.Range(0f, 6.28f)); // a carabao bathing upstream
            if (rng.Chance(0.5))
            {
                // women washing clothes on the rocks downstream
                for (int i = 0; i < 2; i++)
                {
                    float wx = R + rng.Range(6f, 12f), wz = rng.Range(-12f, 12f);
                    b.Sphere("paint", "#8C8378", 0.8f, wx, -1.0f, wz, 6, 1.4f, 0.6f, 1.2f);
                    b.Push(new V3(wx, -0.65f, wz), new Rot(0, -HalfPiF, 0)); PropBuilder.AddPerson(b, 2 + i, true); b.Pop();
                    b.Box("paint", rng.Pick(new[] { "#E63946", "#FFD166", "#F4F1E8" }), 0.5f, 0.05f, 0.4f, wx - 0.7f, -0.55f, wz);
                }
            }
            // "SPILLWAY · DAHAN-DAHAN" sign on the right, facing the jeepney
            float x = R + 1.6f, sz = -L / 2 + 3f;
            foreach (float e in new[] { -1.0f, 1.0f }) b.Box("paint", "#9EA1A6", 0.1f, 4.2f, 0.1f, x + e, 1.6f, sz);
            b.Box("paint", "#2B2B2B", 2.4f, 1.5f, 0.08f, x, 3.1f, sz + 0.05f);
            b.Quad("tex:spillway_sign", new V3(x - 1.15f, 2.4f, sz), new V3(x + 1.15f, 2.4f, sz), new V3(x + 1.15f, 3.8f, sz), new V3(x - 1.15f, 3.8f, sz), new V3(0, 0, -1), new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
        }

        // ------------------------------------------------------------------ the one-lane wooden bridge
        private static readonly string[] Planks = { "#8F8574", "#9C9180", "#7D7364", "#A59A86" };
        private const string Timber = "#4A3A2A", Rust = "#8B3A2B", RustDark = "#6E2E22";

        /// <summary>
        /// The one-lane wooden bridge over a ravine (one slice; see <see cref="RouteSections.BridgeFirst"/>):
        /// a deck of weathered crosswise planks with gaps, long planks laid lengthwise as wheel tracks for
        /// both lanes, a loose plank and a log patch, on timber stringers and timber piers going down into
        /// the ravine. Rails: grey timber posts and rails, or (<paramref name="steel"/>) old rusty red steel
        /// truss rails with X bracing. Concrete abutments, steep vegetated banks down to a rocky creek
        /// (RavineDepth below the road; the ground drops away there, RouteSections.RavineCut), muddy
        /// approaches between red-white posts, the ISA-ISA LANG sign, coconut palms and bananas on the rims.
        /// Only the flat deck lies on the lanes.
        /// </summary>
        public static void Bridge(MeshBuilder b, GameRandom rng, bool steel)
        {
            float z0 = -L / 2 + RouteSections.DeckFrom, z1 = -L / 2 + RouteSections.DeckTo; // the deck, slice-local
            const float D = RouteSections.RavineDepth, W = RouteSections.DeckHalfWidth;
            const float wide = 70f; // the ravine runs out of sight on both sides
            // ---- the ravine: banks from the deck ends down to the floor, the floor, the creek (the road's ground
            // strips drop away exactly at the deck ends: RouteSections.RavineSnap; nothing sits just under them)
            foreach (float e in Sides)
            {
                float edge = e < 0 ? z0 : z1;              // top of this bank, at the deck end
                float outer = e < 0 ? -L / 2 : L / 2;
                float run = 6f, ang = (float)Math.Atan2(D, run), len = (float)Math.Sqrt(D * D + run * run), th = 5f;
                float mz = edge - e * run / 2, my = -D / 2 - 0.05f; // top edge meets the ground (-0.05) at the deck end
                float a = e < 0 ? ang : -ang;
                var n = new Rot(a, 0, 0).Apply(new V3(0, 1, 0));
                b.Box("paint", "#4F7F4A", wide * 2, th, len, 0, my - n.Y * th / 2, mz - n.Z * th / 2, new Rot(a, 0, 0)); // the bank, overgrown
                // bushes, ferns and young trees clinging to the bank, roots and stones
                for (int i = 0; i < 17; i++)
                {
                    float t = rng.Range(0.1f, 0.95f), x = (i % 2 == 0 ? -1f : 1f) * rng.Range(0f, i < 12 ? 22f : wide - 4f); // most of them near the bridge, where you see them
                    if (Math.Abs(x) < W + 2f) x = (x < 0 ? -1f : 1f) * (W + 2f + Math.Abs(x)); // never under the deck
                    float bz = edge - e * run * t, by = -D * t;
                    b.Sphere("paint", Leaves[rng.Int(0, 2)], rng.Range(0.7f, 1.5f), x, by + 0.2f, bz, 6, 1.3f, 0.8f, 1.2f);
                }
                for (int i = 0; i < 4; i++) b.Sphere("paint", rng.Pick(Stones), rng.Range(0.3f, 0.6f), rng.Range(-wide, wide), -D * rng.Range(0.2f, 0.8f), edge - e * run * rng.Range(0.2f, 0.8f), 5, 1.2f, 0.8f, 1f);
                // concrete abutment at the deck end, down to the ravine floor
                b.Box("paint", "#A9A398", W * 2 + 1.6f, D + 0.2f, 1.0f, 0, -0.12f - (D + 0.2f) / 2, edge - e * 0.2f); // top 12 cm under the road: never fights it
                b.Box("paint", "#8F897E", W * 2 + 1.8f, 0.25f, 1.1f, 0, -0.245f, edge - e * 0.2f);
            }
            float floorW = (z1 - z0) - 12f;
            b.Box("paint", "#7D8A4A", wide * 2, 0.1f, floorW + 0.4f, 0, -D + 0.02f, 0);                          // the ravine floor
            Flow(b, "river_flow", -wide, wide, -D + 0.12f, -1.6f, 1.6f);                                              // the creek running through it
            b.Box("paint", "#857A66", wide * 2, 0.06f, 4.4f, 0, -D + 0.08f, 0);                                     // its gravel bed
            for (int i = 0; i < 16; i++)
            {
                float r = rng.Range(0.3f, 1.1f);
                b.Sphere("paint", rng.Pick(Stones), r, rng.Range(-wide + 3, wide - 3), -D + r * 0.3f, rng.Range(-3.2f, 3.2f), 6, 1.2f, 0.6f, 1f);
            }
            for (int i = 0; i < 10; i++)
            {
                float x = rng.Range(-wide + 6f, wide - 6f), z = rng.Range(-floorW / 2 + 1f, floorW / 2 - 1f);
                if (Math.Abs(z) < 2.2f || Math.Abs(x) < W + 2f) continue;
                b.Push(new V3(0, -D, 0), Rot.None);
                if (i % 3 == 0) Banana(b, rng, x, z); else Shrub(b, rng, x, z);
                b.Pop();
            }
            // ---- under the deck: timber stringers, cross beams and piers into the ravine
            b.Box("paint", "#2E241A", W * 2, 0.1f, z1 - z0, 0, -0.03f, (z0 + z1) / 2);                               // dark sub-deck (shows between the planks; the road drops away under it)
            foreach (float sx in new[] { -2.9f, -1.45f, 0f, 1.45f, 2.9f }) b.Box("paint", Timber, 0.24f, 0.4f, z1 - z0 + 1.6f, sx, -0.24f, (z0 + z1) / 2);
            for (float z = z0; z <= z1 + 0.01f; z += 2f) b.Box("paint", Timber, W * 2 + 0.6f, 0.2f, 0.2f, 0, -0.52f, z);
            foreach (float pz in new[] { z0 + (z1 - z0) / 3f, z0 + 2f * (z1 - z0) / 3f })
            {
                b.Box("paint", "#3B2E22", W * 2 + 0.8f, 0.35f, 0.4f, 0, -0.8f, pz);                                  // pier cap
                foreach (float px in new[] { -2.6f, -0.85f, 0.85f, 2.6f })
                {
                    if (steel) b.Box("paint", "#8F897E", 0.42f, D - 0.8f, 0.42f, px, -0.8f - (D - 0.8f) / 2, pz);    // concrete column
                    else b.Box("paint", Timber, 0.28f, D - 0.8f, 0.28f, px, -0.8f - (D - 0.8f) / 2, pz);             // timber post
                }
                if (!steel)
                    foreach (float sgn in Sides)
                        b.Box("paint", Timber, 6.6f, 0.12f, 0.12f, 0, -0.6f - D / 2, pz, new Rot(0, 0, sgn * 0.75f)); // X bracing between the posts
                b.Box("paint", "#A9A398", W * 2 + 1f, 0.5f, 1f, 0, -D + 0.2f, pz);                                    // footing in the creek bed
            }
            // ---- the deck: crosswise planks with gaps (one missing), then the lengthwise wheel tracks
            int k = 0;
            for (float z = z0 + 0.15f; z < z1 - 0.1f; z += 0.35f, k++)
            {
                if (k % 19 == 11) continue; // a missing slat: you can see the beams below
                b.Box("paint", Planks[k % Planks.Length], W * 2 + rng.Range(-0.15f, 0.15f), 0.07f, 0.23f, rng.Range(-0.06f, 0.06f), 0.05f, z, new Rot(0, rng.Range(-0.025f, 0.025f), 0));
            }
            foreach (float lane in new[] { -1.8f, 1.8f })
                foreach (float off in new[] { -0.75f, 0.75f })
                {
                    // two planks side by side per wheel, in uneven lengths, a little out of line
                    foreach (float side in new[] { -0.16f, 0.16f })
                    {
                        float z = z0 + (side > 0 ? 1.1f : 0f);
                        int j = 0;
                        while (z < z1 - 0.3f)
                        {
                            float len = Math.Min(rng.Range(2.8f, 4.2f), z1 - z);
                            b.Box("paint", Planks[(j++ + (side > 0 ? 2 : 0)) % Planks.Length], 0.3f, 0.06f, len - 0.06f, lane + off + side + rng.Range(-0.03f, 0.03f), 0.115f, z + len / 2, new Rot(rng.Range(-0.02f, 0.02f), rng.Range(-0.015f, 0.015f), 0));
                            z += len;
                        }
                    }
                }
            b.Box("paint", Planks[3], 0.28f, 0.06f, 1.7f, 0.2f, 0.17f, z0 + 9.6f, new Rot(0, 0.45f, 0));                // a loose plank lying crooked
            b.CylinderZ("paint", "#6B5A45", 0.1f, 1.5f, 8, -2.35f, 0.12f, z0 + 17.5f);                                   // a log laid in as a patch
            // ---- the rails
            foreach (float sx in Sides)
            {
                float x = sx * (W + 0.1f);
                if (steel)
                {
                    // old rusty steel truss rails: bottom chord, top rail, verticals with X bracing, taller end posts
                    b.Box("paint", RustDark, 0.16f, 0.24f, z1 - z0 + 0.4f, x, 0.2f, (z0 + z1) / 2);
                    b.Box("paint", Rust, 0.14f, 0.12f, z1 - z0 + 0.4f, x, 1.12f, (z0 + z1) / 2);
                    for (float z = z0; z <= z1 + 0.01f; z += 1.9f)
                    {
                        b.Box("paint", Rust, 0.1f, 0.95f, 0.1f, x, 0.66f, z);
                        if (z + 1.9f <= z1 + 0.01f)
                            foreach (float sg in Sides) b.Box("paint", RustDark, 0.06f, 2.05f, 0.06f, x, 0.66f, z + 0.95f, new Rot(sg * 1.1f, 0, 0));
                    }
                    foreach (float ez in new[] { z0 - 0.2f, z1 + 0.2f }) b.Box("paint", Rust, 0.22f, 1.6f, 0.22f, x, 0.8f, ez);
                }
                else
                {
                    // weathered timber: a curb log, square posts, a top rail plank, a mid rail and the odd diagonal brace
                    b.Box("paint", "#776E61", 0.22f, 0.22f, z1 - z0 + 0.4f, x, 0.15f, (z0 + z1) / 2);
                    int pk = 0;
                    for (float z = z0; z <= z1 + 0.01f; z += 1.8f, pk++)
                    {
                        b.Box("paint", pk % 2 == 0 ? "#8A8173" : "#776E61", 0.15f, 1.15f, 0.15f, x, 0.62f, z, new Rot(0, 0, ((pk % 3) - 1) * 0.03f));
                        if (pk % 2 == 0 && z + 1.8f <= z1 + 0.01f) b.Box("paint", "#776E61", 0.07f, 1.9f, 0.07f, x, 0.66f, z + 0.9f, new Rot(0.95f, 0, 0));
                    }
                    b.Box("paint", "#8A8173", 0.11f, 0.15f, z1 - z0 + 0.5f, x, 1.16f, (z0 + z1) / 2, new Rot(0, 0, sx * 0.02f));
                    b.Box("paint", "#776E61", 0.07f, 0.1f, z1 - z0 + 0.5f, x, 0.72f, (z0 + z1) / 2);
                }
            }
            // ---- the approaches: mud, red-white posts narrowing the road, the sign, palms on the rims
            foreach (float e in Sides)
            {
                float from = e < 0 ? -L / 2 : z1, to = e < 0 ? z0 : L / 2;
                b.FlatEllipse("paint", "#6E5234", rng.Range(-1.5f, 1.5f), 0.012f, (from + to) / 2 + rng.Range(-1f, 1f), 0.9f, 1.3f, 10, 0.3f, 1602 + (e < 0 ? 0 : 1)); // a muddy rut
                for (float z = from + 0.8f; z < to - 0.3f; z += 1.6f)
                    foreach (float sx in Sides)
                    {
                        float px = sx * (W + 0.5f + (Math.Abs(z - (e < 0 ? z0 : z1)) * 0.25f));
                        b.Cylinder("paint", "#F8F9FA", 0.09f, 0.09f, 1.0f, 6, px, 0.5f, z);
                        b.Cylinder("paint", "#E63946", 0.095f, 0.095f, 0.25f, 6, px, 0.78f, z);
                    }
                foreach (float sx in Sides)
                {
                    SceneryProvinces.CoconutTree(b, rng, sx * rng.Range(8f, 13f), 0f, e * rng.Range(L / 2 - 4f, L / 2 - 1.5f), rng.Range(6.5f, 9f));
                    Banana(b, rng, sx * rng.Range(14f, 20f), e * rng.Range(L / 2 - 4.5f, L / 2 - 1.5f));
                }
            }
            // ISA-ISA LANG · ONE LANE BRIDGE · MAX 20 km/h, on the right facing the jeepney
            float gx = W + 2.2f, gz = -L / 2 + 1.6f;
            foreach (float o in new[] { -0.9f, 0.9f }) b.Box("paint", "#9EA1A6", 0.1f, 3.6f, 0.1f, gx + o, 1.8f, gz);
            b.Box("paint", "#2B2B2B", 2.2f, 1.45f, 0.08f, gx, 2.75f, gz + 0.05f);
            b.Quad("tex:bridge_sign", new V3(gx - 1.05f, 2.08f, gz), new V3(gx + 1.05f, 2.08f, gz), new V3(gx + 1.05f, 3.42f, gz), new V3(gx - 1.05f, 3.42f, gz), new V3(0, 0, -1), new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            Hills(b, rng);
        }

        private const float HalfPiF = (float)(Math.PI / 2);

        private static void Hills(MeshBuilder b, GameRandom rng)
        {
            foreach (float side in Sides)
                for (int i = 0; i < 2; i++)
                    SceneryProvinces.Mountain(b, side * rng.Range(60, 95), rng.Range(-L / 2, L / 2), rng.Range(18, 34), rng.Range(18, 28), rng.Pick(new[] { "#5F8F5A", "#6C9A6B", "#4F7F4A" }));
        }

        // ------------------------------------------------------------------ the route's stop and fuel props
        /// <summary>
        /// Bamboo waiting shed with a nipa roof and a hand-painted SAKAYAN board (replaces the steel
        /// shed). Same footprint and orientation as <see cref="PropBuilder.WaitingShed"/>: local +x faces the road.
        /// </summary>
        public static MeshData BambooShed()
        {
            var b = new MeshBuilder();
            foreach (float z in new[] { -2.1f, 2.1f }) foreach (float x in new[] { -1.0f, 1.0f }) b.Cylinder("paint", Bamboo, 0.07f, 0.08f, 2.6f, 6, x, 1.3f, z);
            b.Box("paint", BambooDark, 0.55f, 0.07f, 4f, -0.55f, 0.5f, 0);                                    // bench
            b.Box("paint", BambooDark, 0.06f, 0.4f, 4f, -0.9f, 0.85f, 0);                                     // backrest
            foreach (float s in new[] { -1f, 1f }) b.Box("paint", Thatch, 1.5f, 0.2f, 5.2f, s * 0.68f, 2.95f, 0, new Rot(0, 0, -s * 0.55f)); // nipa roof
            b.Box("paint", "#7A5C30", 0.2f, 0.16f, 5.3f, 0, 3.38f, 0);                                         // ridge
            b.Box("paint", "#B8A98A", 2.2f, 0.06f, 4.6f, 0, 0.03f, 0);                                        // packed earth floor
            // the board under the eaves, facing the road (+x)
            b.Box("paint", "#5A3E22", 0.06f, 0.7f, 2.2f, 1.08f, 2.3f, 0);
            b.Quad("tex:nayon_sakayan", new V3(1.12f, 1.98f, 1.05f), new V3(1.12f, 1.98f, -1.05f), new V3(1.12f, 2.62f, -1.05f), new V3(1.12f, 2.62f, 1.05f), new V3(1, 0, 0),
                new V2(0, 0), new V2(1, 0), new V2(1, 1), new V2(0, 1));
            // sacks of rice and a lantern for the night
            for (int i = 0; i < 2; i++) b.Sphere("paint", "#D9CFB4", 0.28f, 0.4f, 0.28f, -1.5f + i * 0.6f, 6, 1f, 1.2f, 0.9f);
            b.Box("nightglow", "#FFD27A", 0.18f, 0.24f, 0.18f, 0.6f, 2.45f, 1.9f);
            return b.Data;
        }

        /// <summary>
        /// The pickup spot on the dirt road (instead of the painted SAKAYAN box): a faint packed-earth
        /// patch you can still read from far away, white stones along both edges, and bamboo poles with
        /// red cloth and a small lantern at its four corners. Centred at the origin like PropBuilder.ParaZone.
        /// </summary>
        public static MeshData StopSpot(float width, float length)
        {
            var b = new MeshBuilder();
            float hw = width / 2, hl = length / 2;
            int rows = Math.Max(1, (int)Math.Ceiling(length));
            for (int i = 0; i < rows; i++)
            {
                float z0 = -hl + length * i / rows, z1 = -hl + length * (i + 1) / rows;
                b.QuadColor("bubble", "#FFD100", new V3(-hw, 0.004f, z0), new V3(hw, 0.004f, z0), new V3(hw, 0.004f, z1), new V3(-hw, 0.004f, z1), V3.Up);
            }
            for (float z = -hl + 0.4f; z <= hl - 0.3f; z += 1.1f)
                foreach (float sx in new[] { -1f, 1f }) b.Sphere("paint", "#F2EFE6", 0.13f, sx * (hw + 0.1f), 0.04f, z, 5, 1.2f, 0.55f, 1f);
            foreach (float sz in new[] { -1f, 1f })
                foreach (float sx in new[] { -1f, 1f })
                {
                    float px = sx * (hw + 0.22f), pz = sz * (hl + 0.1f);
                    b.Cylinder("paint", Bamboo, 0.05f, 0.06f, 1.6f, 6, px, 0.8f, pz);
                    b.Box("paint", "#E63946", 0.03f, 0.35f, 0.5f, px, 1.45f, pz - 0.28f);
                    b.Box("glow", "#FFC94A", 0.12f, 0.16f, 0.12f, px, 1.7f, pz);
                }
            return b.Data;
        }

        /// <summary>
        /// The fuel stop in the barrio: a sari-sari store selling gasoline in bottles from a wooden
        /// rack at the roadside (instead of the gas station). Same frame as PropBuilder.GasStation.
        /// </summary>
        public static MeshData BottleGasStore(float laneX, float padLength)
        {
            var b = new MeshBuilder();
            float hz = padLength / 2f;
            // the store, set back on the right
            float sx = R + 4.6f;
            b.Box("paint", "#F1E3C3", 3.4f, 2.7f, 4.6f, sx, SY + 1.35f, 0);
            b.Box("paint", "#2B2B2B", 0.06f, 0.9f, 2.6f, sx - 1.72f, SY + 1.55f, 0);                          // the store's window grille
            for (int i = 0; i < 3; i++) b.Box("paint", new[] { "#FFD166", "#EF476F", "#06D6A0" }[i], 0.08f, 0.16f, 2.2f, sx - 1.76f, SY + 1.25f + i * 0.3f, 0); // goods
            foreach (float s in new[] { -1f, 1f }) b.Box("paint", "#9AA0A6", 2f, 0.06f, 5.2f, sx + s * 0.9f, SY + 3.05f, 0, new Rot(0, 0, -s * 0.35f));
            b.Box("paint", "#6B5034", 1.6f, 0.07f, 5f, sx - 2.4f, SY + 2.45f, 0, new Rot(0, 0, 0.2f));           // awning over the front
            b.Box("paint", "#1B1B1B", 0.05f, 0.7f, 3.4f, sx - 1.74f, SY + 2.55f, 0);
            b.Quad("tex:nayon_store", new V3(sx - 1.78f, 2.25f + SY, 1.65f), new V3(sx - 1.78f, 2.25f + SY, -1.65f), new V3(sx - 1.78f, 2.85f + SY, -1.65f), new V3(sx - 1.78f, 2.85f + SY, 1.65f), new V3(-1, 0, 0),
                new V2(1, 0), new V2(0, 0), new V2(0, 1), new V2(1, 1));
            b.Box("nightglow", "#FFE3A0", 0.2f, 0.25f, 0.2f, sx - 2.4f, SY + 2.2f, 1.6f);                     // bulb
            // the bottle rack at the roadside, facing the jeepney
            float rx = R + 1.3f;
            b.Box("paint", "#7A5230", 0.6f, 0.9f, 1.8f, rx, SY + 0.45f, -1.2f);
            for (int i = 0; i < 7; i++)
            {
                float bz = -1.95f + i * 0.25f;
                b.Cylinder("glass", i % 2 == 0 ? "#E0A01C" : "#D98A10", 0.07f, 0.09f, 0.42f, 8, rx, SY + 1.12f, bz);
                b.Cylinder("paint", "#E63946", 0.03f, 0.04f, 0.1f, 6, rx, SY + 1.38f, bz);
            }
            b.Cylinder("paint", "#6B5034", 0.04f, 0.04f, 2.2f, 6, rx + 0.2f, SY + 1.1f, -2.4f);
            b.Box("paint", "#3A2A1A", 1.0f, 0.52f, 0.05f, rx + 0.2f, SY + 2.0f, -2.43f);
            b.Quad("tex:nayon_gasolina", new V3(rx + 0.68f, SY + 1.76f, -2.46f), new V3(rx - 0.28f, SY + 1.76f, -2.46f), new V3(rx - 0.28f, SY + 2.24f, -2.46f), new V3(rx + 0.68f, SY + 2.24f, -2.46f), new V3(0, 0, -1),
                new V2(1, 0), new V2(0, 0), new V2(0, 1), new V2(1, 1));
            // a drum of gasoline and a funnel, a bench where the vendor sits
            b.Cylinder("paint", "#2E5E8C", 0.32f, 0.32f, 0.9f, 10, rx + 0.5f, SY + 0.45f, 1.4f);
            b.Box("paint", "#8F7A3E", 0.4f, 0.06f, 1.8f, rx + 1.6f, SY + 0.45f, 2.6f);
            // bamboo fence along the curb before and after the store
            BambooFence(b, R + 0.5f, -hz, -3f);
            BambooFence(b, R + 0.5f, 3.5f, hz);
            return b.Data;
        }

        /// <summary>
        /// The fuel stop's spot in the curb lane (instead of the painted orange pad): an amber patch
        /// that reads from far away, white stones on both edges and bamboo poles with orange flags at
        /// both ends. Same frame as PropBuilder.GasPad.
        /// </summary>
        public static MeshData BottleGasSpot(float laneX, float laneWidth, float padLength)
        {
            var b = new MeshBuilder();
            float hw = (laneWidth - 0.3f) / 2f, hz = padLength / 2f;
            int rows = Math.Max(1, (int)Math.Ceiling(padLength - 0.3f));
            float fl = padLength - 0.3f;
            for (int i = 0; i < rows; i++)
            {
                float z0 = -fl / 2f + fl * i / rows, z1 = -fl / 2f + fl * (i + 1) / rows;
                b.QuadColor("bubble", "#FF8C1A", new V3(laneX - hw, 0.005f, z0), new V3(laneX + hw, 0.005f, z0), new V3(laneX + hw, 0.005f, z1), new V3(laneX - hw, 0.005f, z1), V3.Up);
            }
            for (float z = -hz + 0.4f; z <= hz - 0.3f; z += 1.2f)
                foreach (float sx in new[] { -1f, 1f }) b.Sphere("paint", "#F2EFE6", 0.13f, laneX + sx * (hw + 0.1f), 0.04f, z, 5, 1.2f, 0.55f, 1f);
            foreach (float sz in new[] { -1f, 1f })
            {
                float px = laneX + hw + 0.25f, pz = sz * (hz + 0.1f);
                b.Cylinder("paint", Bamboo, 0.05f, 0.06f, 1.8f, 6, px, 0.9f, pz);
                b.Box("paint", "#FF8C1A", 0.03f, 0.4f, 0.6f, px, 1.6f, pz - 0.33f);
                b.Box("glow", "#FFC94A", 0.12f, 0.16f, 0.12f, px, 1.9f, pz);
            }
            return b.Data;
        }
    }
}

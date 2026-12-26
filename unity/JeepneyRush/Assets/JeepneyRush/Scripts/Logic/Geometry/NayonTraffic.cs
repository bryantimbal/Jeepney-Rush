using System;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Sa Aming Nayon road life: the carabao cart bringing produce to the bayan, a flock of chickens
    /// crossing, farm trucks (fruit and vegetables, cattle, pigs, coconuts) in place of the box
    /// trucks, and children flying kites by the road. Vehicles face +Z, origin on the ground.
    /// </summary>
    public static class NayonTraffic
    {
        private const float HalfPi = (float)(Math.PI / 2);
        private static readonly float[] Sides = { -1f, 1f };

        /// <summary>A carabao (facing +Z) with its harness: body, head, horns, legs.</summary>
        private static void CarabaoFacing(MeshBuilder b, string hide, float z)
        {
            b.Box("paint", hide, 0.95f, 0.85f, 1.9f, 0, 1.05f, z);
            b.Box("paint", Palette.Shade(hide, 0.85f), 0.6f, 0.6f, 0.65f, 0, 1.12f, z + 1.2f);
            b.Box("paint", "#2E2E30", 0.5f, 0.3f, 0.25f, 0, 0.92f, z + 1.5f); // muzzle
            foreach (float sx in Sides)
            {
                b.Box("paint", "#D9D2C0", 0.75f, 0.09f, 0.11f, sx * 0.55f, 1.48f, z + 1.1f, new Rot(0, -sx * 0.25f, sx * 0.55f)); // swept-back horns
                foreach (float sz in new[] { -0.65f, 0.65f }) b.Box("paint", Palette.Shade(hide, 0.9f), 0.2f, 0.7f, 0.2f, sx * 0.32f, 0.35f, z + sz);
            }
            b.Box("paint", hide, 0.06f, 0.06f, 0.5f, 0, 1.1f, z - 1.1f, new Rot(0.9f, 0, 0)); // tail
            b.Box("paint", "#6B4F35", 1.1f, 0.12f, 0.14f, 0, 1.55f, z + 0.75f);              // yoke over the neck
        }

        /// <summary>
        /// Kariton ng kalabaw: a carabao pulling a two-wheeled wooden cart piled with fresh produce
        /// (v 0: bananas and squash, 1: sacks of palay and coconuts, 2: cabbages, eggplant and pineapples),
        /// the farmer under a salakot on the front of the cart. ~5.3 m long.
        /// </summary>
        public static MeshData CarabaoCart(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(710 + v);
            string hide = v % 2 == 0 ? "#4A4A4F" : "#5A4E46";
            CarabaoFacing(b, hide, 1.45f);
            foreach (float sx in new[] { -0.5f, 0.5f })
                b.Box("paint", "#6B4F35", 0.07f, 0.07f, 2.0f, sx, 1.25f, 0.2f, new Rot(0.18f, 0, 0)); // shafts to the yoke
            // the cart: plank bed with low sides
            b.Box("paint", "#7A5A3A", 1.5f, 0.12f, 2.3f, 0, 1.0f, -1.55f);
            foreach (float sx in Sides) b.Box("paint", "#5E4329", 0.07f, 0.4f, 2.3f, sx * 0.72f, 1.25f, -1.55f);
            b.Box("paint", "#5E4329", 1.5f, 0.4f, 0.07f, 0, 1.25f, -2.68f);
            foreach (float sx in Sides)
            {
                b.CylinderX("paint", "#4A3020", 0.62f, 0.09f, 16, sx * 0.86f, 0.62f, -1.6f, true); // big wooden wheels
                b.CylinderX("paint", "#2B2B2B", 0.12f, 0.12f, 8, sx * 0.86f, 0.62f, -1.6f);
                for (int k = 0; k < 6; k++) b.Box("paint", "#6B4F35", 0.04f, 1.1f, 0.05f, sx * 0.86f, 0.62f, -1.6f, new Rot(k * (float)Math.PI / 6, 0, 0));
            }
            // the load
            for (int i = 0; i < 14; i++)
            {
                float x = rng.Range(-0.55f, 0.55f), z = rng.Range(-2.5f, -0.6f), y = 1.18f + rng.Range(0f, 0.35f);
                switch (v % 3)
                {
                    case 0:
                        if (i % 2 == 0) // bunches of saba bananas
                        {
                            b.Box("paint", "#7FA83A", 0.36f, 0.22f, 0.5f, x, y + 0.1f, z, new Rot(0, rng.Range(0f, 3f), 0.2f));
                            b.Box("paint", "#A8C34A", 0.3f, 0.06f, 0.46f, x, y + 0.23f, z, new Rot(0, rng.Range(0f, 3f), 0.2f));
                        }
                        else b.Sphere("paint", rng.Chance(0.5) ? "#E07A1F" : "#3F6B2A", 0.22f, x, y + 0.12f, z, 7, 1.1f, 0.85f, 1f); // kalabasa
                        break;
                    case 1:
                        if (i % 3 == 2) b.Sphere("paint", "#6B4F2A", 0.17f, x, y + 0.1f, z, 6); // coconuts
                        else b.Sphere("paint", rng.Chance(0.5) ? "#D9C9A3" : "#C9B68A", 0.27f, x, y + 0.14f, z, 7, 1f, 0.75f, 1.3f); // sacks of palay
                        break;
                    default:
                        if (i % 3 == 0) b.Sphere("paint", "#8FBF5A", 0.2f, x, y + 0.1f, z, 7);                       // cabbage
                        else if (i % 3 == 1) b.Box("paint", "#4B2E5C", 0.12f, 0.12f, 0.32f, x, y + 0.06f, z, new Rot(0, rng.Range(0f, 3f), 0)); // eggplant
                        else
                        {
                            b.Sphere("paint", "#D9A21B", 0.13f, x, y + 0.14f, z, 7, 1f, 1.4f, 1f);                    // pineapple
                            b.Box("paint", "#3F7A34", 0.1f, 0.14f, 0.1f, x, y + 0.36f, z);
                        }
                        break;
                }
            }
            // the farmer sitting on the front of the cart, reins in hand
            b.Push(new V3(0, 0.62f, -0.62f), Rot.None);
            PropBuilder.AddPerson(b, 3 + v, true);
            b.Pop();
            b.Cylinder("paint", "#D4B483", 0f, 0.34f, 0.18f, 12, 0, 2.1f, -0.6f); // salakot
            foreach (float sx in new[] { -0.15f, 0.15f }) b.Box("paint", "#8B6B3D", 0.02f, 0.02f, 1.7f, sx, 1.42f, 0.4f, new Rot(-0.08f, 0, 0)); // reins
            b.Box("glow", "#FF2121", 0.18f, 0.1f, 0.03f, 0.55f, 1.0f, -2.72f); // a reflector on the tailboard
            return b.Data;
        }

        private static readonly string[] Hens = { "#F2EBDD", "#8B4513", "#2F2A26", "#C9772E", "#E8D9B5" };

        /// <summary>A flock of chickens (one rooster) spread across a lane, mid-scurry.</summary>
        public static MeshData Chickens(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(820 + v);
            int n = 4 + v % 2;
            for (int i = 0; i < n; i++)
            {
                float x = -0.7f + 1.4f * i / Math.Max(1, n - 1) + rng.Range(-0.12f, 0.12f), z = rng.Range(-0.45f, 0.45f);
                bool rooster = i == 1;
                float s = rooster ? 1.3f : 1f;
                var c = LifeBuilder.Chicken(rooster ? "#B5482A" : Hens[rng.Int(0, Hens.Length - 1)]);
                // running across the road
                b.Append(c, new V3(x, rng.Range(0f, 0.08f), z), new Rot(0, (rng.Chance(0.5) ? 1 : -1) * HalfPi + rng.Range(-0.5f, 0.5f), 0), s);
            }
            // a few loose feathers on the dirt
            for (int i = 0; i < 4; i++) b.Box("paint", "#F2EBDD", 0.08f, 0.01f, 0.03f, rng.Range(-0.8f, 0.8f), 0.01f, rng.Range(-0.6f, 0.6f), new Rot(0, rng.Range(0f, 3f), 0));
            return b.Data;
        }

        public const int FarmTruckVariants = 4;
        private static readonly string[] Cabs = { "#2F6DB5", "#E8E2D0", "#C0392B", "#3A7D44" };

        /// <summary>
        /// Farm truck (same footprint as the box truck): an old cab-over with a wooden-slat cargo bed
        /// carrying v 0: fruit and vegetables in crates and sacks, 1: cattle, 2: pigs, 3: coconuts and bananas.
        /// </summary>
        public static MeshData FarmTruck(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(900 + v);
            string cab = Cabs[v % Cabs.Length];
            // cab
            b.Box("paint", cab, 2.24f, 1.9f, 1.9f, 0, 1.55f, 2.65f);
            b.Box("glass", "#8FB8D8", 2.1f, 0.75f, 0.06f, 0, 1.95f, 3.62f);
            b.Box("paint", "#E6E1D3", 2.26f, 0.18f, 1.92f, 0, 2.52f, 2.65f);                 // sun-faded roof
            b.Box("paint", "#26262B", 2.0f, 0.4f, 7.2f, 0, 0.75f, 0);                        // chassis
            // wooden cargo bed with slatted sides
            b.Box("paint", "#7A5A3A", 2.3f, 0.14f, 5.0f, 0, 1.05f, -1.0f);
            foreach (float sx in Sides)
            {
                for (int k = 0; k < 3; k++) b.Box("paint", k % 2 == 0 ? "#8C6A44" : "#6B4F35", 0.06f, 0.16f, 5.0f, sx * 1.12f, 1.35f + k * 0.42f, -1.0f);
                for (int k = 0; k < 6; k++) b.Box("paint", "#5E4329", 0.08f, 1.3f, 0.08f, sx * 1.13f, 1.7f, -3.4f + k * 0.96f);
            }
            for (int k = 0; k < 3; k++) b.Box("paint", "#8C6A44", 2.3f, 0.16f, 0.06f, 0, 1.35f + k * 0.42f, -3.48f);   // tailgate
            b.Box("paint", "#8C6A44", 2.3f, 1.3f, 0.08f, 0, 1.7f, 1.52f);                                                 // headboard
            switch (v % 4)
            {
                case 0: // fruit and vegetables: crates of tomatoes, cabbages, sacks of onions and squash
                    for (int i = 0; i < 6; i++)
                    {
                        float z = -3.0f + (i / 2) * 1.5f, x = (i % 2 == 0 ? -0.5f : 0.5f);
                        b.Box("paint", "#B08A5A", 0.95f, 0.5f, 1.2f, x, 1.37f, z);
                        string fill = i % 3 == 0 ? "#D62828" : i % 3 == 1 ? "#8FBF5A" : "#E07A1F";
                        for (int k = 0; k < 4; k++) b.Sphere("paint", fill, 0.17f, x + (k % 2 == 0 ? -0.22f : 0.22f), 1.68f, z + (k < 2 ? -0.28f : 0.28f), 6);
                    }
                    for (int i = 0; i < 5; i++) b.Sphere("paint", "#D9C9A3", 0.3f, rng.Range(-0.6f, 0.6f), 2.0f, rng.Range(-3f, 0.8f), 7, 1f, 0.7f, 1.3f);
                    break;
                case 1: // cattle: two cows standing in the bed, heads over the side
                    for (int i = 0; i < 2; i++)
                    {
                        float z = -2.4f + i * 2.2f, x = i == 0 ? -0.35f : 0.35f;
                        string hide = i == 0 ? "#8B5A2B" : "#E8E1D3";
                        b.Box("paint", hide, 0.8f, 0.8f, 1.7f, x, 1.75f, z);
                        b.Box("paint", Palette.Shade(hide, 0.85f), 0.45f, 0.48f, 0.55f, x, 2.0f, z + 1.05f);
                        foreach (float sx in Sides) foreach (float sz in new[] { -0.6f, 0.6f }) b.Box("paint", Palette.Shade(hide, 0.8f), 0.16f, 0.6f, 0.16f, x + sx * 0.26f, 1.35f, z + sz);
                        foreach (float sx in Sides) b.Box("paint", "#D9D2C0", 0.08f, 0.18f, 0.06f, x + sx * 0.18f, 2.3f, z + 1.05f);
                    }
                    break;
                case 2: // pigs: pink and black pigs packed in, snouts at the slats
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -0.6f + (i % 3) * 0.6f + rng.Range(-0.08f, 0.08f), z = -3.0f + (i / 3) * 1.4f + rng.Range(-0.15f, 0.15f);
                        string hide = i % 3 == 1 ? "#2F2A26" : "#E8A0A0";
                        float yaw = rng.Range(-0.6f, 0.6f) + (i % 2 == 0 ? 0f : (float)Math.PI);
                        b.Push(new V3(x, 1.12f, z), new Rot(0, yaw, 0));
                        b.Sphere("paint", hide, 0.3f, 0, 0.32f, 0, 8, 1f, 0.9f, 1.6f);
                        b.Sphere("paint", hide, 0.2f, 0, 0.36f, 0.48f, 7);
                        b.Box("paint", Palette.Shade(hide, 0.85f), 0.14f, 0.1f, 0.06f, 0, 0.33f, 0.68f);     // snout
                        foreach (float sx in Sides) b.Box("paint", hide, 0.08f, 0.1f, 0.03f, sx * 0.1f, 0.54f, 0.5f, new Rot(0.4f, 0, sx * 0.3f)); // ears
                        b.Pop();
                    }
                    break;
                default: // a mountain of coconuts and bunches of bananas
                    for (int i = 0; i < 24; i++) b.Sphere("paint", i % 4 == 0 ? "#4E7D3A" : "#6B4F2A", 0.2f, rng.Range(-0.85f, 0.85f), rng.Range(1.3f, 2.1f), rng.Range(-3.2f, 1.2f), 6);
                    for (int i = 0; i < 4; i++) b.Box("paint", "#7FA83A", 0.45f, 0.3f, 0.6f, rng.Range(-0.6f, 0.6f), 2.25f, rng.Range(-2.8f, 0.8f), new Rot(0, rng.Range(0f, 3f), 0.2f));
                    break;
            }
            // a farmhand riding on top / at the back (cattle and pig trucks have a boy holding the slats)
            if (v % 4 != 2) { b.Push(new V3(0.6f, 1.1f, -3.0f), new Rot(0, (float)Math.PI, 0)); PropBuilder.AddPerson(b, 6 + v, true); b.Pop(); }
            b.Box("paint", "#F4F1E8", 2.0f, 0.3f, 0.04f, 0, 2.95f, 1.56f);                    // destination board on the headboard
            b.Box("paint", "#C0392B", 1.9f, 0.08f, 0.045f, 0, 2.9f, 1.57f);
            for (int i = 0; i < 4; i++) b.Box("glow", i % 2 == 1 ? "#FF2121" : "#FFD23F", 0.16f, 0.12f, 0.03f, -0.6f + i * 0.4f, 0.72f, -3.55f);
            foreach (float sx in Sides)
            {
                b.Box("glow", "#FF2121", 0.2f, 0.14f, 0.04f, sx * 1.0f, 0.75f, -3.56f);              // tail lights
                b.Box("glow", "#FFF8DC", 0.26f, 0.2f, 0.04f, sx * 0.85f, 1.0f, 3.62f);               // head lights
                foreach (float wz in new[] { 2.6f, -1.4f, -2.6f })
                {
                    b.CylinderX("paint", "#1C1C1E", 0.5f, 0.34f, 14, sx * 1.0f, 0.5f, wz, true);
                    b.CylinderX("paint", "#9AA0A6", 0.22f, 0.36f, 8, sx * 1.0f, 0.5f, wz);
                }
            }
            b.Box("paint", "#7A5A3A", 2.24f, 0.06f, 0.06f, 0, 0.6f, -3.6f); // mud on the bumper
            return b.Data;
        }

        /// <summary>
        /// Children flying saranggola (paper kites) by the road: two or three kids on the shoulder or a
        /// dike, strings rising to diamond kites with paper tails high above. <paramref name="side"/>: -1 left, +1 right.
        /// </summary>
        public static void KiteKids(MeshBuilder b, GameRandom rng, float x, float z, float side, float ground)
        {
            string[] papers = { "#E63946", "#FFD166", "#2A9D8F", "#F4A261", "#9B5DE5", "#06D6A0" };
            int kids = rng.Int(2, 3);
            for (int i = 0; i < kids; i++)
            {
                float kx = x + side * i * 1.1f, kz = z + rng.Range(-1.5f, 1.5f);
                b.Push(new V3(kx, ground, kz), new Rot(0, side > 0 ? -HalfPi : HalfPi, 0)); // facing the road and the wind
                PropBuilder.AddPerson(b, 8 + i, false);
                b.Box("paint", "#A86B3C", 0.08f, 0.42f, 0.08f, 0.18f, 1.45f, 0.1f, new Rot(-1.1f, 0, 0)); // arm up holding the string
                b.Pop();
                if (i == kids - 1 && rng.Chance(0.5)) continue; // the youngest only watches
                // the kite up in the wind, drifting over the field away from the road
                float hx = kx, hy = ground + 1.7f, hz = kz;
                float tx = kx + side * rng.Range(6f, 12f), ty = ground + rng.Range(11f, 17f), tz = kz + rng.Range(-6f, 6f);
                float dx = tx - hx, dy = ty - hy, dz = tz - hz, len = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                float pitch = (float)Math.Atan2(Math.Sqrt(dx * dx + dz * dz), dy), yaw = (float)Math.Atan2(dx, dz);
                b.Push(new V3(hx, hy, hz), new Rot(pitch, yaw, 0));
                b.Box("paint", "#F4F1E8", 0.015f, len, 0.015f, 0, len / 2f, 0); // string
                b.Pop();
                string paper = papers[rng.Int(0, papers.Length - 1)];
                b.Push(new V3(tx, ty, tz), new Rot(0.35f, yaw + (float)Math.PI, 0.6f));
                b.Box("paint", paper, 0.9f, 0.9f, 0.03f, 0, 0, 0);                                         // the diamond
                b.Box("paint", "#5E4329", 0.03f, 1.26f, 0.04f, 0, 0, 0, new Rot(0, 0, (float)Math.PI / 4)); // bamboo spine
                b.Box("paint", papers[(Array.IndexOf(papers, paper) + 2) % papers.Length], 0.45f, 0.45f, 0.035f, 0, 0, 0);
                for (int k = 0; k < 4; k++) b.Box("paint", k % 2 == 0 ? "#F4F1E8" : paper, 0.12f, 0.5f, 0.02f, (float)Math.Sin(k) * 0.2f, -0.9f - k * 0.5f, 0, new Rot(0, 0, (float)Math.Sin(k * 1.7f) * 0.35f)); // paper tail
                b.Pop();
            }
        }
    }
}

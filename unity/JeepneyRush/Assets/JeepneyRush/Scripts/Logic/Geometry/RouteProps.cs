using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Models for the newer routes: kalesa, kariton, crowds, market stalls, drifted sand, typhoon
    /// debris, the dragon dance, PABILI stalls and Mayon on the horizon. Origin on the ground at
    /// the centre, facing +Z (the direction of travel). Sizes match <see cref="HazardCatalog"/>.
    /// </summary>
    public static class RouteProps
    {
        private const float HalfPi = (float)(Math.PI / 2);

        private static void Person(MeshBuilder b, int i, float x, float y, float z, float yaw = 0)
        {
            b.Push(new V3(x, y, z), new Rot(0, yaw, 0));
            PropBuilder.AddPerson(b, ((i % PropBuilder.PersonVariants) + PropBuilder.PersonVariants) % PropBuilder.PersonVariants, false);
            b.Pop();
        }

        /// <summary>A horse, standing, facing +Z (about 2.4 m long with the head).</summary>
        private static void Horse(MeshBuilder b, string coat, float x, float z)
        {
            string dark = Palette.Shade(coat, 0.7f);
            b.Box("paint", coat, 0.62f, 0.75f, 1.55f, x, 1.25f, z);                                   // barrel
            b.Box("paint", coat, 0.42f, 0.8f, 0.42f, x, 1.72f, z + 0.85f, new Rot(-0.55f, 0, 0));     // neck
            b.Box("paint", coat, 0.32f, 0.34f, 0.7f, x, 2.02f, z + 1.25f, new Rot(0.35f, 0, 0));      // head
            b.Box("paint", dark, 0.1f, 0.55f, 0.6f, x, 1.95f, z + 0.72f, new Rot(-0.55f, 0, 0));      // mane
            foreach (float sx in new[] { -0.2f, 0.2f })
            {
                b.Box("paint", dark, 0.07f, 0.14f, 0.07f, x + sx * 0.6f, 2.26f, z + 1.05f);            // ears
                foreach (float sz in new[] { -0.6f, 0.62f })
                {
                    b.Box("paint", coat, 0.14f, 0.85f, 0.16f, x + sx, 0.48f, z + sz);                  // legs
                    b.Box("paint", "#2B2B2B", 0.16f, 0.1f, 0.18f, x + sx, 0.05f, z + sz);              // hooves
                }
            }
            b.Box("paint", dark, 0.1f, 0.6f, 0.12f, x, 1.05f, z - 0.85f, new Rot(0.35f, 0, 0));      // tail
            b.Box("paint", "#B22222", 0.66f, 0.1f, 0.5f, x, 1.66f, z + 0.2f);                         // saddle pad
            b.Box("paint", "#C9A227", 0.08f, 0.08f, 0.08f, x, 2.18f, z + 1.48f);                      // bridle brass
        }

        /// <summary>Kalesa: horse-drawn two-wheeled carriage with a canopy and the kutsero, sometimes tourists.</summary>
        public static MeshData Kalesa(int v)
        {
            var b = new MeshBuilder();
            string[] coats = { "#7B4A2A", "#E8E2D4", "#3A2A22" };
            string[] bodies = { "#1E3A5F", "#7A1F2B", "#2F5D3A" };
            string body = bodies[v % bodies.Length];
            Horse(b, coats[v % coats.Length], 0, 1.05f);
            foreach (float sx in new[] { -0.45f, 0.45f })
                b.Box("paint", "#6B4F35", 0.06f, 0.06f, 1.7f, sx, 1.05f, 0.1f, new Rot(0.12f, 0, 0)); // shafts
            // carriage box
            b.Box("paint", body, 1.4f, 0.75f, 1.6f, 0, 1.0f, -1.3f);
            b.Box("paint", "#C9A227", 1.44f, 0.08f, 1.64f, 0, 1.4f, -1.3f);                           // brass trim
            b.Box("paint", "#5A3A22", 1.3f, 0.12f, 0.6f, 0, 1.35f, -0.55f);                           // driver's bench
            // canopy on brass posts
            foreach (float sx in new[] { -0.64f, 0.64f }) foreach (float sz in new[] { -2.0f, -0.6f })
                b.Box("paint", "#C9A227", 0.05f, 1.25f, 0.05f, sx, 2.0f, sz);
            b.Box("paint", "#1B1B1B", 1.5f, 0.1f, 1.7f, 0, 2.66f, -1.3f);
            b.Box("paint", body, 1.52f, 0.25f, 0.06f, 0, 2.5f, -0.45f);                               // valance
            // big wooden spoked wheels
            foreach (float sx in new[] { -0.82f, 0.82f })
            {
                b.CylinderX("paint", "#4A3020", 0.68f, 0.08f, 16, sx, 0.68f, -1.3f, true);
                b.CylinderX("paint", "#C9A227", 0.12f, 0.12f, 8, sx, 0.68f, -1.3f);
                for (int k = 0; k < 6; k++) b.Box("paint", "#6B4F35", 0.04f, 1.2f, 0.05f, sx, 0.68f, -1.3f, new Rot(k * (float)Math.PI / 6, 0, 0));
            }
            Person(b, 3 + v, 0, 1.2f, -0.55f);                                                       // kutsero on the bench
            b.Cylinder("paint", "#D4B483", 0f, 0.3f, 0.16f, 12, 0, 2.95f, -0.55f);                   // buri hat
            if (v != 1) { Person(b, 6 + v, -0.3f, 1.05f, -1.6f); Person(b, 1 + v, 0.32f, 1.05f, -1.7f); } // tourists
            return b.Data;
        }

        /// <summary>Kariton: a porter pushing a loaded market cart (sacks, crates, bundles of goods).</summary>
        public static MeshData Kariton(int v)
        {
            var b = new MeshBuilder();
            b.Box("paint", "#6B4F35", 1.2f, 0.12f, 2.0f, 0, 0.65f, 0.25f);                            // bed
            foreach (float sx in new[] { -0.62f, 0.62f }) b.Box("paint", "#5A3A22", 0.06f, 0.35f, 2.0f, sx, 0.85f, 0.25f);
            foreach (float sx in new[] { -0.7f, 0.7f }) b.CylinderX("paint", "#2B2B2B", 0.32f, 0.12f, 12, sx, 0.32f, 0.3f, true);
            foreach (float sx in new[] { -0.45f, 0.45f }) b.Box("paint", "#5A3A22", 0.05f, 0.05f, 0.9f, sx, 0.85f, -1.05f, new Rot(-0.3f, 0, 0)); // handles
            string[] sacks = { "#D9C9A3", "#B5A47A", "#F2E8CF" };
            string[] crates = { "#FF6B35", "#2A9D8F", "#E63946", "#FFD166" };
            for (int i = 0; i < 5; i++)
            {
                float x = -0.3f + (i % 2) * 0.6f, z = -0.4f + (i / 2) * 0.62f;
                if ((i + v) % 2 == 0) b.Sphere("paint", sacks[(i + v) % 3], 0.32f, x, 1.05f, z, 8, 1f, 0.8f, 1.2f);
                else b.Box("paint", crates[(i + v) % 4], 0.5f, 0.45f, 0.5f, x, 0.98f, z);
            }
            if (v == 2) b.Box("paint", "#5BC0EB", 1.1f, 0.5f, 1.4f, 0, 1.55f, 0.3f);                 // a tarp bundle on top
            Person(b, 2 + v, 0, 0, -1.55f);                                                         // the porter, pushing
            return b.Data;
        }

        /// <summary>A knot of people crossing the street (Quiapo devotees, shoppers with bags, a vendor).</summary>
        public static MeshData Crowd(int v)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(700 + v);
            int n = 5 + v;
            for (int i = 0; i < n; i++)
            {
                float x = -0.95f + (i % 4) * 0.62f + rng.Range(-0.12f, 0.12f), z = -0.45f + (i / 4) * 0.55f + rng.Range(-0.1f, 0.1f);
                Person(b, i + v * 3, x, 0, z, i % 2 == 0 ? -HalfPi : HalfPi);
            }
            if (v == 0) b.Cylinder("paint", "#7A1F2B", 0.02f, 0.02f, 1.2f, 6, 0.6f, 1.7f, 0f);        // a devotee's candle bundle
            if (v == 1) b.Box("paint", "#F4A261", 0.4f, 0.35f, 0.25f, -0.6f, 0.75f, 0.3f);              // shopping bags
            if (v == 2) { b.Cylinder("paint", "#1D3557", 0.8f, 0.02f, 0.3f, 8, 0.3f, 2.2f, 0.1f); b.Box("paint", "#444444", 0.03f, 0.9f, 0.03f, 0.3f, 1.8f, 0.1f); } // umbrella
            return b.Data;
        }

        /// <summary>Divisoria stall spilling into the curb lane: a tarp roof, tables of goods, hanging clothes.</summary>
        public static MeshData MarketStall(int v)
        {
            var b = new MeshBuilder();
            string[] tarps = { "#1F6FB2", "#E63946", "#F4A261" };
            string tarp = tarps[v % tarps.Length];
            foreach (float sx in new[] { -1.05f, 1.05f }) foreach (float sz in new[] { -1.45f, 1.45f })
                b.Box("paint", "#9EA1A6", 0.06f, 2.4f, 0.06f, sx, 1.2f, sz);
            b.Box("paint", tarp, 2.4f, 0.06f, 3.3f, 0, 2.45f, 0, new Rot(0, 0, 0.08f));
            b.Box("paint", "#8D6E4F", 1.9f, 0.08f, 2.8f, 0, 0.85f, 0);                                 // table
            foreach (float sx in new[] { -0.9f, 0.9f }) b.Box("paint", "#6B4F35", 0.05f, 0.85f, 0.05f, sx, 0.42f, 0);
            string[] goods = { "#FF006E", "#FFBE0B", "#3A86FF", "#8338EC", "#06D6A0", "#FB5607" };
            for (int i = 0; i < 9; i++) b.Box("paint", goods[(i + v) % goods.Length], 0.5f, 0.18f, 0.7f, -0.6f + (i % 3) * 0.6f, 0.98f, -0.9f + (i / 3) * 0.9f);
            for (int i = 0; i < 5; i++) b.Box("paint", goods[(i * 2 + v) % goods.Length], 0.04f, 0.75f, 0.5f, -1.0f, 1.9f, -1.2f + i * 0.6f); // clothes hanging
            Person(b, 4 + v, 0.6f, 0, 0.9f, -HalfPi);                                               // the tindera
            Person(b, 1 + v, -1.5f, 0, -0.4f, HalfPi);                                              // a haggling shopper
            return b.Data;
        }

        /// <summary>Drifted sand across a lane (Paoay): low dune ripples.</summary>
        public static MeshData SandPatch(int v)
        {
            var b = new MeshBuilder();
            b.FlatEllipse("paint", "#E3C993", 0, 0.015f, 0, 1.4f, 3.4f, 16, 0.18f, 50 + v);
            b.FlatEllipse("paint", "#D8B97A", 0.2f, 0.03f, -0.4f, 1.0f, 2.3f, 12, 0.2f, 60 + v);
            for (int i = 0; i < 4; i++) b.Box("paint", "#C9A866", 2.0f - i * 0.25f, 0.05f, 0.18f, (v - 0.5f) * 0.2f, 0.045f, -1.6f + i * 1.05f, new Rot(0, 0.15f * (i % 2 == 0 ? 1 : -1), 0));
            return b.Data;
        }

        /// <summary>A drift of volcanic ash across a lane (Mayon ashfall): a soft grey mound with ripples and a darker crust.</summary>
        public static MeshData AshDrift(int v)
        {
            var b = new MeshBuilder();
            b.FlatEllipse("paint", "#9A958E", 0, 0.015f, 0, 1.45f, 2.5f, 16, 0.16f, 70 + v);
            b.FlatEllipse("paint", "#7E7A74", (v - 0.5f) * 0.3f, 0.03f, 0.2f, 1.05f, 1.8f, 14, 0.2f, 80 + v);
            b.Sphere("paint", "#8C8780", 0.9f, (v - 0.5f) * 0.4f, 0.02f, -0.1f, 10, 1.25f, 0.28f, 1.7f); // the mound
            b.Sphere("paint", "#6A665F", 0.5f, (0.5f - v) * 0.5f, 0.06f, 0.9f, 8, 1.2f, 0.3f, 1.1f);
            for (int i = 0; i < 4; i++) b.Box("paint", i % 2 == 0 ? "#5E5A55" : "#ADA89F", 1.9f - i * 0.25f, 0.04f, 0.14f, (v - 0.5f) * 0.25f, 0.2f + (i % 2) * 0.03f, -1.6f + i * 1.05f, new Rot(0, 0.18f * (i % 2 == 0 ? 1 : -1), 0));
            return b.Data;
        }

        /// <summary>A tree blown down across a lane: trunk, root plate and a mass of leaves.</summary>
        public static MeshData FallenTree(int v)
        {
            var b = new MeshBuilder();
            float dir = v == 0 ? 1f : -1f;
            b.CylinderX("paint", "#6B4F35", 0.32f, 2.8f, 10, 0, 0.36f, 0, true);
            b.Cylinder("paint", "#5A4030", 0.9f, 0.9f, 0.3f, 10, dir * 1.45f, 0.75f, 0, new Rot(0, 0, HalfPi));   // root plate
            b.Box("paint", "#4A3628", 0.2f, 0.4f, 1.3f, dir * 1.5f, 0.3f, 0.1f);
            string[] greens = { "#2D6A4F", "#40916C", "#52B788" };
            for (int i = 0; i < 6; i++) b.Sphere("paint", greens[i % 3], 0.7f, -dir * (0.6f + i * 0.18f), 0.75f + (i % 2) * 0.3f, (i % 3 - 1) * 0.45f, 7, 1.2f, 0.8f, 1f);
            b.Box("paint", "#FFC400", 0.06f, 0.6f, 0.4f, dir * 1.35f, 1.05f, -0.5f);                // a warning sign someone propped up
            return b.Data;
        }

        /// <summary>A corrugated roofing sheet (yero) torn loose, lying twisted on the road.</summary>
        public static MeshData Yero(int v)
        {
            var b = new MeshBuilder();
            string metal = v == 0 ? "#AEB4BA" : "#B5653F";
            for (int i = 0; i < 7; i++)
                b.Box(v == 0 ? "chrome" : "paint", i % 2 == 0 ? metal : Palette.Shade(metal, 0.85f), 0.26f, 0.04f, 1.3f, -0.78f + i * 0.26f, 0.12f + (i % 2) * 0.03f + i * 0.02f, 0, new Rot(0.1f, 0.25f, 0.12f));
            b.Box("paint", "#5A3A22", 0.1f, 0.1f, 1.2f, 0.9f, 0.08f, 0.15f, new Rot(0, 0.4f, 0));  // a broken purlin
            return b.Data;
        }

        /// <summary>Chinese New Year dragon dance: a long red-and-gold dragon on poles held by dancers, a drummer cart.</summary>
        public static MeshData DragonDance()
        {
            var b = new MeshBuilder();
            const int segs = 8;
            for (int i = 0; i < segs; i++)
            {
                float z = 3.4f - i * 0.95f, y = 2.0f + (float)Math.Sin(i * 0.9f) * 0.35f, x = (float)Math.Sin(i * 0.6f) * 0.25f;
                b.Sphere("paint", i % 2 == 0 ? "#D62828" : "#F2B705", 0.42f, x, y, z, 8, 1f, 0.9f, 1.3f);
                for (int k = 0; k < 3; k++) b.Box("paint", "#F2B705", 0.06f, 0.18f, 0.18f, x, y + 0.42f, z - 0.2f + k * 0.2f, new Rot((float)Math.PI / 4, 0, 0)); // spines
                b.Box("paint", "#8B5A2B", 0.04f, y - 0.4f, 0.04f, x, (y - 0.4f) / 2, z);                    // pole
                Person(b, i, x + (i % 2 == 0 ? 0.25f : -0.25f), 0, z, (float)Math.PI);
            }
            // the head: snout, horns, eyes, beard
            b.Box("paint", "#D62828", 0.85f, 0.7f, 1.0f, 0, 2.3f, 4.2f);
            b.Box("paint", "#F2B705", 0.9f, 0.18f, 0.5f, 0, 1.95f, 4.55f);
            foreach (float sx in new[] { -0.3f, 0.3f })
            {
                b.Box("glow", "#FFFFFF", 0.16f, 0.16f, 0.06f, sx, 2.5f, 4.72f);
                b.Box("paint", "#F2B705", 0.08f, 0.5f, 0.08f, sx, 2.85f, 4.0f, new Rot(-0.5f, 0, sx));
            }
            b.Box("paint", "#FFFFFF", 0.6f, 0.3f, 0.1f, 0, 1.8f, 4.7f);
            return b.Data;
        }

        // ------------------------------------------------------------------ PABILI stall
        public static string StallKey(string item) => (item ?? "").ToLowerInvariant().Replace(' ', '_');

        /// <summary>Roadside stall on the right sidewalk with the item's sign facing the jeepney and the vendor.</summary>
        public static MeshData PabiliStall(string item)
        {
            var b = new MeshBuilder();
            float x = SceneryBuilder.RoadHalfWidth + 1.6f, y = SceneryBuilder.SidewalkHeight;
            string col = PabiliRules.Color(item);
            b.Box("paint", "#8D6E4F", 1.3f, 1.0f, 2.6f, x, y + 0.5f, 0);                               // counter
            b.Box("paint", "#F2E8CF", 1.32f, 0.12f, 2.62f, x, y + 1.02f, 0);
            foreach (float e in new[] { -1.2f, 1.2f }) foreach (float f in new[] { -0.55f, 0.55f }) b.Box("paint", "#6B4F35", 0.07f, 2.4f, 0.07f, x + f, y + 1.2f, e);
            for (int i = 0; i < 4; i++) b.Box("paint", i % 2 == 0 ? col : "#FFFFFF", 1.8f, 0.07f, 0.72f, x - 0.1f, y + 2.45f, -1.08f + i * 0.72f, new Rot(0, 0, 0.18f)); // striped awning
            // goods on the counter
            string key = StallKey(item);
            for (int i = 0; i < 6; i++)
            {
                float gz = -0.9f + i * 0.36f;
                switch (key)
                {
                    case "hopia": b.Cylinder("paint", i % 2 == 0 ? "#E9C46A" : "#D4A373", 0.14f, 0.14f, 0.1f, 10, x - 0.2f, y + 1.14f, gz); break;
                    case "empanada": b.Sphere("paint", "#E07A1F", 0.17f, x - 0.2f, y + 1.15f, gz, 8, 1.3f, 0.5f, 0.8f); break;
                    case "sampaguita": b.Sphere("paint", "#FFFFFF", 0.1f, x - 0.2f, y + 1.16f, gz, 6); b.Box("paint", "#2E7D4F", 0.04f, 0.3f, 0.04f, x - 0.2f, y + 1.3f, gz); break;
                    case "bicol_express": b.Cylinder("paint", "#B3261E", 0.16f, 0.13f, 0.12f, 10, x - 0.2f, y + 1.15f, gz); break;
                    case "turon": b.Box("paint", "#C8892B", 0.1f, 0.08f, 0.28f, x - 0.2f, y + 1.13f, gz); break;
                    case "face_mask": b.Box("paint", i % 2 == 0 ? "#BFE3F7" : "#FFFFFF", 0.26f, 0.05f, 0.16f, x - 0.2f, y + 1.11f, gz); b.Box("paint", "#2B6CB0", 0.27f, 0.02f, 0.02f, x - 0.2f, y + 1.14f, gz); break;
                    case "bagnet": b.Box("paint", i % 2 == 0 ? "#B5651D" : "#E9C46A", 0.24f, 0.12f, 0.2f, x - 0.2f, y + 1.14f, gz); break;
                    case "chichacorn": b.Box("paint", "#F4C430", 0.18f, 0.24f, 0.12f, x - 0.2f, y + 1.2f, gz); break;
                    case "suman": b.Box("paint", "#5E8C3A", 0.09f, 0.09f, 0.3f, x - 0.2f, y + 1.12f, gz, new Rot(0, 0.2f * i, 0)); break; // in banana leaf
                    case "binagol": b.Sphere("paint", "#6B4423", 0.15f, x - 0.2f, y + 1.15f, gz, 8, 1f, 0.7f, 1f); b.Cylinder("paint", "#6A3D8F", 0.13f, 0.13f, 0.02f, 8, x - 0.2f, y + 1.25f, gz); break; // taro sweet in its coconut shell
                    case "banig": b.Cylinder("paint", i % 2 == 0 ? "#C8102E" : "#E9C46A", 0.08f, 0.08f, 0.42f, 8, x - 0.2f, y + 1.13f, gz, new Rot(0, 0, (float)Math.PI / 2f)); break; // rolled woven mats
                    case "tinapa": b.Box("paint", i % 2 == 0 ? "#B8792E" : "#8C5A2B", 0.08f, 0.04f, 0.26f, x - 0.2f, y + 1.11f, gz, new Rot(0, 0.15f * i, 0)); break; // smoked fish
                    case "pomelo": b.Sphere("paint", "#B5C74A", 0.16f, x - 0.2f, y + 1.17f, gz, 8, 1f, 0.95f, 1f); break;
                    case "durian": b.Sphere("paint", "#7D8C3A", 0.17f, x - 0.2f, y + 1.18f, gz, 8, 1f, 1.15f, 1f); b.Cylinder("paint", "#5E6B2A", 0.02f, 0.03f, 0.08f, 5, x - 0.2f, y + 1.39f, gz); break;
                    case "buko": b.Sphere("paint", "#6B8E23", 0.17f, x - 0.2f, y + 1.18f, gz, 8, 1f, 1.1f, 1f); b.Cylinder("paint", "#F4F1DE", 0.08f, 0.08f, 0.03f, 8, x - 0.2f, y + 1.36f, gz); break;
                    default: b.Box("paint", "#8C5A2B", 0.22f, 0.14f, 0.18f, x - 0.2f, y + 1.15f, gz); break; // pili packs
                }
            }
            // the sign board faces the oncoming jeepney (towards -Z), lit at night
            float sx0 = x - 0.95f, sx1 = x + 0.95f, sy0 = y + 2.7f, sy1 = y + 3.4f, sz = -1.3f;
            b.Box("paint", "#3B2A1E", 2.0f, 0.8f, 0.08f, x, (sy0 + sy1) / 2, sz + 0.05f);
            b.Quad("utex:pabili_" + key, new V3(sx1, sy0, sz), new V3(sx0, sy0, sz), new V3(sx0, sy1, sz), new V3(sx1, sy1, sz), new V3(0, 0, -1), new V2(1, 0), new V2(0, 0), new V2(0, 1), new V2(1, 1));
            b.Box("nightglow", "#FFE2A8", 1.2f, 0.05f, 2.2f, x, y + 2.3f, 0);
            Person(b, 4, x + 0.5f, y, 0.2f, -HalfPi);                                               // vendor facing the road
            return b.Data;
        }

        /// <summary>
        /// Floating "PABILI!" marker over the stall's stop box: a teal board with a bayong (market
        /// bag) and a little 3D bayong on top, so it never looks like the yellow SAKAYAN / PARA arrows.
        /// </summary>
        public static MeshData PabiliMarker()
        {
            var b = new MeshBuilder();
            const string teal = "#0F9D8A", rim = "#FFD166";
            b.Box("glow", rim, 2.42f, 1.12f, 0.1f, 0, 0, 0.02f);                                   // a lit rim, readable at night
            b.Box("paint", "#FFFFFF", 2.3f, 1.0f, 0.12f, 0, 0, 0);
            b.Quad("utex:pabili_marker", new V3(1.12f, -0.48f, -0.07f), new V3(-1.12f, -0.48f, -0.07f), new V3(-1.12f, 0.48f, -0.07f), new V3(1.12f, 0.48f, -0.07f), new V3(0, 0, -1), new V2(1, 0), new V2(0, 0), new V2(0, 1), new V2(1, 1));
            // a small woven bayong sitting on the board
            b.Cylinder("paint", "#F4A261", 0.34f, 0.27f, 0.5f, 8, 0, 0.82f, 0);
            b.Cylinder("paint", "#E63946", 0.335f, 0.32f, 0.09f, 8, 0, 0.86f, 0);
            foreach (float hx in new[] { -0.13f, 0.13f }) b.Box("paint", "#1B1033", 0.05f, 0.3f, 0.05f, hx, 1.2f, 0);
            b.Box("paint", "#1B1033", 0.31f, 0.05f, 0.05f, 0, 1.34f, 0);
            // a teal drop pointing at the stop box (the PARA arrow is a yellow cone)
            b.Sphere("glow", teal, 0.26f, 0, -0.82f, 0, 8, 1f, 1.25f, 1f);
            return b.Data;
        }

        /// <summary>
        /// The PABILI stop box painted on the road: teal with a bayong and orange-white dashes
        /// (the SAKAYAN / PARA box is yellow and hatched). Built in ~1 m rows so it follows hills and
        /// bends (RoadDecal), with teal studs along the edges and a row of dots leading in.
        /// </summary>
        public static MeshData PabiliZone(float width, float length)
        {
            var b = new MeshBuilder();
            float hw = width / 2, hl = length / 2;
            int rows = Math.Max(1, (int)Math.Ceiling(length));
            for (int i = 0; i < rows; i++)
            {
                float v0 = i / (float)rows, v1 = (i + 1) / (float)rows;
                float z0 = -hl + length * v0, z1 = -hl + length * v1;
                b.Quad("tex:pabili_zone", new V3(-hw, 0, z0), new V3(hw, 0, z0), new V3(hw, 0, z1), new V3(-hw, 0, z1), V3.Up,
                    new V2(0, v0), new V2(1, v0), new V2(1, v1), new V2(0, v1));
            }
            const string teal = "#2EC4B6", orange = "#FF9F1C";
            for (float z = -hl + 0.5f; z <= hl - 0.4f; z += 2f)
                foreach (float sx in new[] { -1f, 1f })
                    b.Box("glow", teal, 0.22f, 0.05f, 0.22f, sx * (hw + 0.12f), 0.02f, z, new Rot(0, 0.785f, 0));
            // three orange dots in the lane before the box: "a stall ahead"
            for (int i = 0; i < 3; i++) b.Cylinder("glow", orange, 0.28f, 0.28f, 0.012f, 10, 0, 0.006f, -hl - 4f - i * 4f);
            return b.Data;
        }

        // ------------------------------------------------------------------ Mayon (Bicol backdrop)
        /// <summary>
        /// Mayon Volcano for the horizon: the near-perfect concave cone (green apron, olive slopes,
        /// grey-brown summit) with a wisp of cloud. Drawn as a background layer (see Backdrop).
        /// </summary>
        public static MeshData Mayon(float height = 80f, float radius = 120f)
        {
            var b = new MeshBuilder();
            float R(float t) => radius * (float)Math.Pow(1 - t, 1.55) + radius * 0.02f;
            var bands = new (float from, float to, string col)[] { (0f, 0.3f, "#5F8A45"), (0.3f, 0.55f, "#7D8A5A"), (0.55f, 0.98f, "#8D8073") };
            foreach (var (from, to, col) in bands)
            {
                var prof = new List<V2>();
                for (int i = 0; i <= 8; i++) { float t = from + (to - from) * i / 8f; prof.Add(new V2(R(t), t * height)); }
                b.Lathe("paint", col, prof, 40, 0, -2f, 0, default, true, false, to > 0.9f);
            }
            for (int k = 0; k < 14; k++)                                                                // gullies down the slopes
            {
                double a = k * Math.PI * 2 / 14 + 0.2;
                float t0 = 0.35f, t1 = 0.92f, r0 = R(t0) + 0.3f, r1 = R(t1) + 0.3f;
                float x0 = (float)Math.Cos(a) * r0, z0 = (float)Math.Sin(a) * r0, x1 = (float)Math.Cos(a) * r1, z1 = (float)Math.Sin(a) * r1;
                float y0 = t0 * height - 2f, y1 = t1 * height - 2f, len = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0) + (z1 - z0) * (z1 - z0));
                float yaw = (float)Math.Atan2(x1 - x0, z1 - z0), pitch = -(float)Math.Asin((y1 - y0) / len);
                b.Box("paint", "#6E6458", 1.2f, 0.3f, len, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, new Rot(pitch, yaw, 0));
            }
            for (int i = 0; i < 6; i++)                                                                 // summit cloud
                b.Sphere("paint", "#F4F6F8", height * 0.05f, height * (0.02f + i * 0.05f), height * (0.99f + (i % 2) * 0.02f), height * 0.02f * (i % 3), 8, 1.8f, 0.55f, 1f);
            return b.Data;
        }

        /// <summary>
        /// Mount Apo, the Philippines' highest peak, above Davao City: not a lone cone like Mayon but a broad,
        /// forested massif with a rugged twin summit and shoulders either side, the top often in cloud.
        /// Built at backdrop scale (see MayonBackdrop with Apo set).
        /// </summary>
        public static MeshData MountApo(float height = 92f, float radius = 70f)
        {
            var b = new MeshBuilder();
            // the main massif: broad and gently sloped, darker forest low down, grey-green rock near the top
            float R(float t) => radius * (float)Math.Pow(1 - t, 1.15) + radius * 0.04f;
            var bands = new (float from, float to, string col)[] { (0f, 0.45f, "#3F6B2A"), (0.45f, 0.75f, "#4E7A44"), (0.75f, 0.97f, "#77736A") };
            foreach (var (from, to, col) in bands)
            {
                var prof = new List<V2>();
                for (int i = 0; i <= 8; i++) { float t = from + (to - from) * i / 8f; prof.Add(new V2(R(t), t * height)); }
                b.Lathe("paint", col, prof, 32, 0, -2f, 0, default, true, false, to > 0.9f);
            }
            // the twin summit and the long shoulders (Mount Talomo's ridge on one side)
            b.Sphere("paint", "#77736A", height * 0.12f, -height * 0.12f, height * 0.93f, 0, 8, 1.3f, 0.7f, 1f);
            b.Sphere("paint", "#6B6860", height * 0.1f, height * 0.14f, height * 0.9f, height * 0.04f, 8, 1.2f, 0.65f, 1f);
            b.Sphere("paint", "#4E7A44", height * 0.5f, -height * 1.05f, height * 0.05f, 0, 10, 1.7f, 0.62f, 0.8f);
            b.Sphere("paint", "#4A7343", height * 0.42f, height * 1.1f, 0f, -height * 0.05f, 10, 1.8f, 0.6f, 0.8f);
            // ridges down the face
            for (int k = 0; k < 10; k++)
            {
                double a = k * Math.PI * 2 / 10 + 0.15;
                float t0 = 0.2f, t1 = 0.8f, r0 = R(t0) + 0.4f, r1 = R(t1) + 0.4f;
                float x0 = (float)Math.Cos(a) * r0, z0 = (float)Math.Sin(a) * r0, x1 = (float)Math.Cos(a) * r1, z1 = (float)Math.Sin(a) * r1;
                float y0 = t0 * height - 2f, y1 = t1 * height - 2f, len = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0) + (z1 - z0) * (z1 - z0));
                float yaw = (float)Math.Atan2(x1 - x0, z1 - z0), pitch = -(float)Math.Asin((y1 - y0) / len);
                b.Box("paint", "#4A7343", 2.2f, 0.4f, len, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, new Rot(pitch, yaw, 0));
            }
            // a cloud cap across the summit
            for (int i = 0; i < 7; i++)
                b.Sphere("paint", "#F4F6F8", height * 0.07f, height * (-0.2f + i * 0.07f), height * (0.98f + (i % 2) * 0.03f), height * 0.03f * (i % 3), 8, 1.9f, 0.5f, 1f);
            return b.Data;
        }

        /// <summary>Ash plume rising from Mayon's crater during an ashfall (dark, drifting downwind).</summary>
        public static MeshData AshPlume(float height = 80f)
        {
            var b = new MeshBuilder();
            string[] greys = { "#4A423E", "#57504B", "#6A625C" };
            for (int i = 0; i < 12; i++)
                b.Sphere("paint", greys[i % 3], height * (0.06f + i * 0.006f), height * (0.03f + i * 0.045f), height * (1.02f + i * 0.04f), 0, 8, 1.6f, 0.7f, 1f);
            b.Sphere("glow", "#FF8A3D", height * 0.025f, 0, height * 0.975f, 0, 8);                   // the crater's glow
            return b.Data;
        }

        /// <summary>
        /// Glowing lava streams down Mayon's face towards the road (shown during an ashfall): ribbons
        /// that hug the cone's profile, wide at the crater and thinning down the slope.
        /// </summary>
        public static MeshData MayonLava(float height = 80f, float radius = 120f)
        {
            var b = new MeshBuilder();
            float R(float t) => radius * (float)Math.Pow(1 - t, 1.55) + radius * 0.02f;
            // the face that looks at the road: Mayon stands a little left of the road and far ahead (MayonBackdrop.Offset)
            double face = Math.Atan2(-235.0, 38.0);
            float lift = radius * 0.012f; // off the slope (no z-fighting 200 m away)
            var streams = new (double ang, float end, string col)[] { (-0.32, 0.52f, "#FF6A1F"), (0.0, 0.42f, "#FF8A3D"), (0.27, 0.6f, "#FF5A14"), (0.5, 0.7f, "#FF7A2A") };
            foreach (var (ang, end, col) in streams)
            {
                const int steps = 10;
                for (int i = 0; i < steps; i++)
                {
                    float t0 = 0.97f - (0.97f - end) * i / steps, t1 = 0.97f - (0.97f - end) * (i + 1) / steps;
                    double a0 = face + ang + Math.Sin(i * 1.3 + ang * 7) * 0.035, a1 = face + ang + Math.Sin((i + 1) * 1.3 + ang * 7) * 0.035;
                    float w0 = radius * 0.03f * (1f - 0.6f * i / steps), w1 = radius * 0.03f * (1f - 0.6f * (i + 1) / steps);
                    V3 P(double ang2, float t, float off) { float r = R(t) + off; return new V3((float)Math.Cos(ang2) * r, t * height - 2f, (float)Math.Sin(ang2) * r); }
                    double s0 = w0 / Math.Max(1f, R(t0)), s1 = w1 / Math.Max(1f, R(t1));
                    var n = new V3((float)Math.Cos(a0), 0.5f, (float)Math.Sin(a0));
                    b.QuadColor("glow", col, P(a0 - s0, t0, lift), P(a0 + s0, t0, lift), P(a1 + s1, t1, lift), P(a1 - s1, t1, lift), n);
                }
            }
            return b.Data;
        }

        /// <summary>A forked lightning bolt inside the ash plume (volcanic lightning), facing the road.</summary>
        public static MeshData MayonBolt(int v, float height = 80f)
        {
            var b = new MeshBuilder();
            var rng = new GameRandom(900 + v);
            void Bolt(float x, float y, float len, int segs, float w)
            {
                float cx = x, cy = y;
                for (int i = 0; i < segs; i++)
                {
                    float nx = cx + rng.Range(-0.09f, 0.09f) * height, ny = cy - len / segs;
                    var n = new V3(0.16f, 0, -0.99f); // towards the camera
                    // a thin ribbon from (cx,cy) to (nx,ny), in the plane facing the road
                    b.QuadColor("glow", "#FFFFFF", new V3(cx - w, cy, 0), new V3(cx + w, cy, 0), new V3(nx + w, ny, 0), new V3(nx - w, ny, 0), n);
                    if (i == segs / 2 && w > height * 0.003f) { float bx = nx, by = ny; Bolt(bx, by, len * 0.4f, segs / 2, w * 0.6f); }
                    cx = nx; cy = ny;
                }
            }
            Bolt(height * (0.15f + 0.12f * v), height * 1.45f, height * 0.42f, 7, height * 0.006f);
            return b.Data;
        }

        // ------------------------------------------------------------------ Bangui windmill
        public const string RotorAnchor = "rotor";

        /// <summary>
        /// A Bangui wind turbine: white tower, nacelle and nose. The three blades are a separate
        /// model (<see cref="WindmillRotor"/>) attached at the hub anchor and turned at runtime.
        /// </summary>
        public static void Windmill(MeshBuilder b, float x, float y, float z, float h, float spin)
        {
            b.Cylinder("paint", "#F4F6F8", 0.6f, 1.1f, h, 10, x, y + h / 2, z, default, true);
            b.Box("paint", "#E9ECEF", 1.2f, 1.2f, 3.0f, x, y + h + 0.4f, z + 0.3f);
            b.Sphere("paint", "#FFFFFF", 0.6f, x, y + h + 0.4f, z - 1.3f, 8);
            b.Anchor(RotorAnchor, new V3(x, y + h + 0.4f, z - 1.45f), h * 0.55f, spin);
        }

        /// <summary>
        /// The three blades around the hub at the origin, blade length 1 (scaled by the anchor's size),
        /// facing -Z (the oncoming jeepney); they turn about Z.
        /// </summary>
        public static MeshData WindmillRotor()
        {
            var b = new MeshBuilder();
            for (int k = 0; k < 3; k++)
            {
                float a = k * (float)(Math.PI * 2 / 3);
                // tapered blade: wide root, slim tip
                b.Box("paint", "#FFFFFF", 0.085f, 0.45f, 0.018f, (float)Math.Sin(a) * 0.25f, (float)Math.Cos(a) * 0.25f, 0, new Rot(0, 0, -a));
                b.Box("paint", "#F7F8FA", 0.05f, 0.55f, 0.014f, (float)Math.Sin(a) * 0.72f, (float)Math.Cos(a) * 0.72f, 0, new Rot(0, 0, -a));
            }
            b.Sphere("paint", "#FFFFFF", 0.05f, 0, 0, -0.01f, 8);
            return b.Data;
        }
    }
}

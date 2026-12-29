using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>
    /// Sign-painter block lettering built from strokes (no textures), for text the player types: the
    /// operator's name on the jeepney's sides and the plate number. Glyphs live on a 4 × 6 grid; each
    /// stroke is a polyline. Drawn as flat quads on a surface, a dark outline behind a coloured fill.
    /// </summary>
    public static class StrokeFont
    {
        // "x,y x,y …" polylines separated by '|'; y grows upwards, the glyph box is 0..4 × 0..6
        private static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['A'] = "0,0 0,4 2,6 4,4 4,0|0,3 4,3",
            ['B'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3|3,3 4,2 4,1 3,0 0,0",
            ['C'] = "4,5 3,6 1,6 0,5 0,1 1,0 3,0 4,1",
            ['D'] = "0,0 0,6 2.5,6 4,4.5 4,1.5 2.5,0 0,0",
            ['E'] = "4,6 0,6 0,0 4,0|0,3 3,3",
            ['F'] = "4,6 0,6 0,0|0,3 3,3",
            ['G'] = "4,5 3,6 1,6 0,5 0,1 1,0 3,0 4,1 4,3 2,3",
            ['H'] = "0,0 0,6|4,0 4,6|0,3 4,3",
            ['I'] = "1,6 3,6|2,6 2,0|1,0 3,0",
            ['J'] = "1,6 4,6|3,6 3,1 2,0 1,0 0,1",
            ['K'] = "0,0 0,6|4,6 0,2.5|1.3,3.6 4,0",
            ['L'] = "0,6 0,0 4,0",
            ['M'] = "0,0 0,6 2,3.5 4,6 4,0",
            ['N'] = "0,0 0,6 4,0 4,6",
            ['O'] = "1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 1,0",
            ['P'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3",
            ['Q'] = "1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 1,0|2.5,1.5 4,-0.3",
            ['R'] = "0,0 0,6 3,6 4,5 4,4 3,3 0,3|2,3 4,0",
            ['S'] = "4,5 3,6 1,6 0,5 0,4 1,3 3,3 4,2 4,1 3,0 1,0 0,1",
            ['T'] = "0,6 4,6|2,6 2,0",
            ['U'] = "0,6 0,1 1,0 3,0 4,1 4,6",
            ['V'] = "0,6 2,0 4,6",
            ['W'] = "0,6 1,0 2,3 3,0 4,6",
            ['X'] = "0,0 4,6|0,6 4,0",
            ['Y'] = "0,6 2,3 4,6|2,3 2,0",
            ['Z'] = "0,6 4,6 0,0 4,0",
            ['0'] = "1,0 0,1 0,5 1,6 3,6 4,5 4,1 3,0 1,0|0.6,1 3.4,5",
            ['1'] = "1,5 2,6 2,0|1,0 3,0",
            ['2'] = "0,5 1,6 3,6 4,5 4,4 0,0 4,0",
            ['3'] = "0,5 1,6 3,6 4,5 4,4 3,3 1.5,3|3,3 4,2 4,1 3,0 1,0 0,1",
            ['4'] = "3,0 3,6 0,2 4,2",
            ['5'] = "4,6 0,6 0,3.5 3,3.5 4,2.5 4,1 3,0 0,0",
            ['6'] = "3.5,6 1.5,6 0,4 0,1 1,0 3,0 4,1 4,2.5 3,3.5 0,3.5",
            ['7'] = "0,6 4,6 1.5,0",
            ['8'] = "1,3 0,4 0,5 1,6 3,6 4,5 4,4 3,3 1,3 0,2 0,1 1,0 3,0 4,1 4,2 3,3",
            ['9'] = "4,2.5 1,2.5 0,3.5 0,5 1,6 3,6 4,5 4,2 2.5,0 0.5,0",
            ['-'] = "0.8,3 3.2,3",
            ['.'] = "1.7,0 2.3,0 2.3,0.6 1.7,0.6 1.7,0",
            ['\''] = "2,6 2,4.6",
            ['!'] = "2,6 2,1.8|2,0.6 2,0",
            ['&'] = "4,0 1,4.5 1,5.5 1.8,6 2.6,6 3.2,5.4 3.2,4.6 0,2 0,1 1,0 2.5,0 4,2",
        };

        /// <summary>Glyph width + spacing, in grid units (the glyph is 4 wide, 1.6 between letters).</summary>
        public const float Advance = 5.6f;
        public const float GridHeight = 6f;

        public static bool CanDraw(char c) => c == ' ' || Glyphs.ContainsKey(c);

        /// <summary>Width of <paramref name="text"/> in metres at letter height <paramref name="height"/>.</summary>
        public static float Width(string text, float height)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return (text.Length * Advance - 1.6f) * height / GridHeight;
        }

        /// <summary>The strokes of one character (grid units), empty for a space or anything unknown.</summary>
        public static List<(V2 a, V2 b)> Strokes(char c)
        {
            var list = new List<(V2, V2)>();
            if (!Glyphs.TryGetValue(c, out var def)) return list;
            foreach (var line in def.Split('|'))
            {
                var pts = line.Split(' ');
                V2 prev = default;
                for (int i = 0; i < pts.Length; i++)
                {
                    var xy = pts[i].Split(',');
                    var p = new V2(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
                    if (i > 0) list.Add((prev, p));
                    prev = p;
                }
            }
            return list;
        }

        /// <summary>
        /// Paints <paramref name="text"/> centred at <paramref name="centre"/> on a surface: <paramref name="right"/> is the
        /// reading direction, <paramref name="up"/> the letters' up, <paramref name="normal"/> faces the viewer (unit vectors).
        /// Letters are <paramref name="height"/> m tall (shrunk to fit <paramref name="maxWidth"/>), with a
        /// dark <paramref name="outline"/> behind the <paramref name="fill"/> strokes. Flat quads, slightly off the surface
        /// (<paramref name="liftScale"/> raises them further, for signs seen from tens of metres away).
        /// </summary>
        public static void Draw(MeshBuilder b, string text, V3 centre, V3 right, V3 up, V3 normal, float height, float maxWidth,
            string fill, string outline, string fillKey = "paint", float liftScale = 1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            float w = Width(text, height);
            if (w > maxWidth) { height *= maxWidth / w; w = maxWidth; }
            float u = height / GridHeight;                // metres per grid unit
            float stroke = height * 0.15f;                // stroke width
            V3 origin = centre - right * (w / 2f) - up * (height / 2f);
            for (int pass = 0; pass < 2; pass++)
            {
                bool back = pass == 0;
                float half = (back ? stroke * 1.9f : stroke) / 2f;
                float lift = (back ? 0.008f : 0.014f) * liftScale; // scenery seen from afar: lift more so the layers never fight
                string key = back ? "paint" : fillKey, col = back ? outline : fill;
                for (int i = 0; i < text.Length; i++)
                {
                    V3 o = origin + right * (i * Advance * u) + normal * lift;
                    foreach (var (a, c) in Strokes(text[i]))
                    {
                        V3 pa = o + right * (a.X * u) + up * (a.Y * u), pc = o + right * (c.X * u) + up * (c.Y * u);
                        V3 dir = pc - pa;
                        float len = (float)Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y + dir.Z * dir.Z);
                        if (len < 1e-5f) continue;
                        dir = dir * (1f / len);
                        V3 side = Cross(normal, dir) * half;
                        V3 ext = dir * half;              // square caps that close the joints
                        V3 s0 = pa - ext, s1 = pc + ext;
                        b.QuadColor(key, col, s0 - side, s1 - side, s1 + side, s0 + side, normal);
                    }
                }
            }
        }

        private static V3 Cross(V3 a, V3 b) => new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    }
}

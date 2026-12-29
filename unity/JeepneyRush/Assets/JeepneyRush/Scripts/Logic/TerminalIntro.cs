using System;
using JeepneyRush.Logic.Geometry;

namespace JeepneyRush.Logic
{
    /// <summary>Look of a route's jeepney terminal.</summary>
    public enum TerminalStyle { City, Town, Mountain, Barrio }

    /// <summary>One route's terminal: its name on the gate, where the jeepneys go, and how it looks.</summary>
    public sealed class TerminalSpec
    {
        public EnvironmentKind Env;
        /// <summary>The terminal (painted on the gate arch).</summary>
        public string Name;
        /// <summary>Where the jeepneys go (the bay sign and the barker's call).</summary>
        public string Destination;
        public TerminalStyle Style;
        /// <summary>Lot surface, the main road outside the gate and its centre line, the shed roof, the perimeter wall.</summary>
        public string Lot, Road, RoadLine, Roof, RoofDark, Wall, Arch, ArchText;
        /// <summary>Backdrop and accents.</summary>
        public bool Palms, Pines, Sea, Volcano, Banderitas, Hills, Buildings;
    }

    /// <summary>What a stall inside the terminal sells.</summary>
    public enum StallKind { Food, Pasalubong }

    /// <summary>A stall along the terminal's walls: its centre, which way its counter faces (degrees, 0 = +z) and its sign.</summary>
    public struct Stall
    {
        public float X, Z, Yaw;
        public StallKind Kind;
        public string Name;
    }

    /// <summary>The camera shots of the terminal intro, in order.</summary>
    public enum IntroShot { Aerial, Flyby, Barker, Front, Exit }

    /// <summary>A camera pose in terminal space (x right, y up, z toward the gate).</summary>
    public struct IntroCam
    {
        public V3 Pos, Look;
        public float Fov;
    }

    /// <summary>
    /// The terminal intro played before a run: a flyby over the route's jeepney terminal, the
    /// player's jeepney in bay 1 (livery, name and plate), passengers lining up and boarding while
    /// the barker calls the destination, "PUNO NA!", then the jeepney pulls out through the gate
    /// onto the main road and the run starts. Pure timing and geometry; the runtime plays it.
    ///
    /// Terminal space: the player's jeepney stands in bay 1 at the origin facing +z (the gate at
    /// <see cref="GateZ"/>); the queue lines up under the shed on its right (+x) behind the rear step;
    /// the main road runs along x outside the gate. Boarding is only for show: the run starts empty.
    /// </summary>
    public static class TerminalIntro
    {
        /// <summary>The full intro plays before every run (for now, so it can be tried out). LAKTAW skips it.</summary>
        public const bool EveryRun = true;

        // ---- timeline (seconds)
        public const float AerialEnd = 2.8f, FlybyEnd = 6.0f, BarkerEnd = 9.2f, FrontEnd = 11.2f, Duration = 14.2f;
        /// <summary>The screen dips to black over this long at the end (and comes back on the road).</summary>
        public const float FadeOut = 0.45f, FadeIn = 0.4f;
        /// <summary>The barker calls at these times; the roof slap ("tapik") and the horn come in the front shot.</summary>
        public const float CallAt = 6.3f, FullAt = 9.4f, TapikAt = 9.8f, HornAt = 10.6f;
        /// <summary>Boarding: the first rider climbs on at this time, the last one by <see cref="BoardingEnd"/>.</summary>
        public const float BoardingStart = 2.9f, BoardingEnd = 9.2f, ClimbTime = 0.5f;

        public static readonly IntroShot[] Shots = { IntroShot.Aerial, IntroShot.Flyby, IntroShot.Barker, IntroShot.Front, IntroShot.Exit };

        public static float ShotStart(IntroShot s) =>
            s == IntroShot.Aerial ? 0f : s == IntroShot.Flyby ? AerialEnd : s == IntroShot.Barker ? FlybyEnd : s == IntroShot.Front ? BarkerEnd : FrontEnd;

        public static float ShotEnd(IntroShot s) =>
            s == IntroShot.Aerial ? AerialEnd : s == IntroShot.Flyby ? FlybyEnd : s == IntroShot.Barker ? BarkerEnd : s == IntroShot.Front ? FrontEnd : Duration;

        public static IntroShot ShotAt(float t) =>
            t < AerialEnd ? IntroShot.Aerial : t < FlybyEnd ? IntroShot.Flyby : t < BarkerEnd ? IntroShot.Barker : t < FrontEnd ? IntroShot.Front : IntroShot.Exit;

        /// <summary>0..1 through the shot that is on at <paramref name="t"/>.</summary>
        public static float ShotProgress(float t)
        {
            var s = ShotAt(t);
            float a = ShotStart(s), b = ShotEnd(s);
            return Clamp01((t - a) / (b - a));
        }

        // ---- the terminal's layout (terminal space, metres)
        public const float GateZ = 33.6f, GateHalfWidth = 6.2f, ArchBottom = 5.2f;
        /// <summary>Centre of the main road outside the gate (it runs along x) and its width.</summary>
        public const float MainRoadZ = 42.6f, MainRoadWidth = 11.2f;
        /// <summary>The far lane of the main road the jeepney turns into (driving on the right, heading +x).</summary>
        public const float ExitLaneZ = MainRoadZ - 2.8f;
        /// <summary>Other jeepneys wait in the bays to the left of bay 1.</summary>
        public static readonly float[] OtherBaysX = { -7.5f, -13f, -18.5f };
        public const float BayWidth = 5.5f;
        /// <summary>The queue under the shed: the head of the line, the spacing, and the rear step riders climb.</summary>
        public static readonly V3 QueueHead = new V3(3.5f, 0f, -4.4f);
        public const float QueueSpacing = 0.95f;
        public static readonly V3 RearStep = new V3(0.15f, 0.32f, JeepneyBuilder.BodyRearZ - 0.45f);
        /// <summary>The barker stands behind the jeepney, between the rear step and the line.</summary>
        public static readonly V3 BarkerSpot = new V3(1.5f, 0f, -5.8f);
        public const float ShedX0 = 1.9f, ShedX1 = 7.5f, ShedZ0 = 1.0f, ShedZ1 = -22.5f, ShedHeight = 3.5f;
        public const float WallHalfWidth = 24f, WallBackZ = -33f;

        // ---- stalls: food stalls and pasalubong shops along the walls only (the middle is the bays and the way out)
        public const float StallWidth = 3.2f, StallDepth = 2.3f, StallStep = 3.6f;
        /// <summary>Stall centres sit this far in from the wall they back onto.</summary>
        public const float StallInset = 1.6f;

        private static readonly string[] Food = { "TAHO", "BALUT & PENOY", "BBQ INIHAW", "TURON", "BUKO JUICE", "LUGAW & GOTO", "SIOMAI", "FISHBALL", "HALO-HALO", "MAIS" };

        /// <summary>The route's own pasalubong (what travellers bring home from there).</summary>
        public static string[] PasalubongOf(EnvironmentKind env)
        {
            switch (env)
            {
                case EnvironmentKind.Cebu: return new[] { "DRIED MANGO", "OTAP", "LECHON CEBU", "PASALUBONG" };
                case EnvironmentKind.Baguio: return new[] { "UBE JAM", "STRAWBERRY", "PEANUT BRITTLE", "PASALUBONG" };
                case EnvironmentKind.Mountain: return new[] { "SAGADA COFFEE", "WOVEN BAGS", "LEMON PIE", "PASALUBONG" };
                case EnvironmentKind.Bicol: return new[] { "PILI NUTS", "SILI", "ABACA BAGS", "PASALUBONG" };
                case EnvironmentKind.Ilocos: return new[] { "BAGNET", "CHICHACORN", "EMPANADA", "PASALUBONG" };
                case EnvironmentKind.Beach: return new[] { "DAING", "DRIED PUSIT", "SHELL CRAFTS", "PASALUBONG" };
                case EnvironmentKind.Intramuros: return new[] { "HOPIA", "TIKOY", "CASTANAS", "PASALUBONG" };
                case EnvironmentKind.Provincial: return new[] { "BUKO PIE", "KESONG PUTI", "PASTILLAS", "PASALUBONG" };
                case EnvironmentKind.Fiesta: return new[] { "KAKANIN", "PASTILLAS", "LECHE FLAN", "PASALUBONG" };
                case EnvironmentKind.Nayon: return new[] { "KAKANIN", "SUMAN", "PANUTSA", "BIGAS" };
                case EnvironmentKind.SamarLeyte: return new[] { "BINAGOL", "MORON", "BANIG", "PASALUBONG" };
                case EnvironmentKind.Davao: return new[] { "DURIAN CANDY", "POMELO", "MARANG", "PASALUBONG" };
                default: return new[] { "HOPIA", "CHICHARON", "POLVORON", "PASALUBONG" };
            }
        }

        /// <summary>
        /// The stalls of a terminal: a food row along the right-hand wall behind the shed, pasalubong
        /// shops along the back wall and either side of the gate, and a few more stalls on the left wall
        /// past the bays. Never in the middle: the bays, the line and the way out stay clear.
        /// </summary>
        public static Stall[] StallsFor(TerminalSpec s)
        {
            var list = new System.Collections.Generic.List<Stall>();
            var pas = PasalubongOf(s.Env);
            int f = (int)s.Env, p = 0;
            float hw = WallHalfWidth - StallInset, back = WallBackZ + StallInset, front = GateZ - StallInset;
            // right wall, facing in (-x): the food court
            for (int i = 0; i < 6; i++) list.Add(new Stall { X = hw, Z = -28.6f + i * StallStep, Yaw = -90f, Kind = StallKind.Food, Name = Food[(f + i) % Food.Length] });
            // back wall, facing the gate (+z): pasalubong row behind the waiting jeepneys
            for (int i = 0; i < 5; i++) list.Add(new Stall { X = -20.6f + i * StallStep, Z = back, Yaw = 0f, Kind = StallKind.Pasalubong, Name = pas[p++ % pas.Length] });
            // left wall past the bays, facing in (+x)
            for (int i = 0; i < 4; i++) list.Add(new Stall { X = -hw, Z = 12f + i * StallStep, Yaw = 90f, Kind = i % 2 == 0 ? StallKind.Food : StallKind.Pasalubong, Name = i % 2 == 0 ? Food[(f + 6 + i) % Food.Length] : pas[p++ % pas.Length] });
            // front wall, right of the gate, facing the bays (-z)
            for (int i = 0; i < 3; i++) list.Add(new Stall { X = 11.2f + i * StallStep, Z = front, Yaw = 180f, Kind = StallKind.Pasalubong, Name = pas[p++ % pas.Length] });
            return list.ToArray();
        }

        /// <summary>A point given in a stall's own frame (x across the counter, z out of the front) in terminal space.</summary>
        public static V3 StallPoint(Stall st, float x, float z)
        {
            double r = st.Yaw * Math.PI / 180.0, c = Math.Cos(r), sn = Math.Sin(r);
            return new V3(st.X + (float)(x * c + z * sn), 0f, st.Z + (float)(-x * sn + z * c));
        }

        /// <summary>Place in the line of the k-th person waiting (a little wobble so it isn't a parade).</summary>
        public static V3 QueueSlot(int k) =>
            new V3(QueueHead.X + (float)Math.Sin(k * 2.3) * 0.16f, 0f, QueueHead.Z - k * QueueSpacing);

        /// <summary>How many riders wait in line at the start (the seats fill, a few wait for the next jeep).</summary>
        public static int QueueLength(int seats) => Math.Max(0, seats) + 5;

        /// <summary>Time the i-th rider (0-based) starts walking from the head of the line to the step.</summary>
        public static float BoardTime(int i, int seats)
        {
            if (seats <= 0) return float.MaxValue;
            float step = (BoardingEnd - ClimbTime - BoardingStart) / Math.Max(1, seats);
            return BoardingStart + i * step;
        }

        /// <summary>Riders sitting inside at <paramref name="t"/> (for show; the run itself starts empty).</summary>
        public static int SeatedAt(float t, int seats)
        {
            int n = 0;
            for (int i = 0; i < seats; i++) if (t >= BoardTime(i, seats) + ClimbTime) n++;
            return n;
        }

        // ---- the jeepney's way out (exit shot): it rolls toward the gate, turns right onto the main road
        public const float ExitStartZ = 22f, ExitSpeed = 5f, ExitAccel = 2.4f, TurnRadius = 5.8f;
        private static float TurnZ => ExitLaneZ - TurnRadius;   // where the turn begins

        /// <summary>Distance driven since the exit shot started.</summary>
        public static float ExitDistance(float t)
        {
            float u = Math.Max(0f, t - FrontEnd);
            return ExitSpeed * u + 0.5f * ExitAccel * u * u;
        }

        /// <summary>The jeepney's position and heading (degrees, 0 = +z, 90 = +x) <paramref name="s"/> metres along the way out.</summary>
        public static (V3 Pos, float Yaw) ExitPose(float s)
        {
            float straight = TurnZ - ExitStartZ;
            if (s <= straight) return (new V3(0, 0, ExitStartZ + s), 0f);
            float arc = (float)Math.PI / 2f * TurnRadius;
            if (s <= straight + arc)
            {
                float a = (s - straight) / TurnRadius;   // radians turned (right, toward +x)
                return (new V3(TurnRadius - TurnRadius * (float)Math.Cos(a), 0, TurnZ + TurnRadius * (float)Math.Sin(a)), a * 180f / (float)Math.PI);
            }
            return (new V3(TurnRadius + (s - straight - arc), 0, ExitLaneZ), 90f);
        }

        /// <summary>The jeepney's pose at time <paramref name="t"/>: parked in bay 1 until the exit shot.</summary>
        public static (V3 Pos, float Yaw) JeepneyAt(float t) => t < FrontEnd ? (new V3(0, 0, 0), 0f) : ExitPose(ExitDistance(t));

        /// <summary>Speed (m/s) at time <paramref name="t"/> (the wheels turn with it).</summary>
        public static float SpeedAt(float t) => t < FrontEnd ? 0f : ExitSpeed + ExitAccel * (t - FrontEnd);

        // ---- the camera
        /// <summary>Chase camera of the exit shot: behind and above the jeepney, low enough to pass under the gate arch.</summary>
        public const float ChaseBack = 8.5f, ChaseUp = 4.0f, ChaseAhead = 10f;

        public static IntroCam CameraAt(float t)
        {
            var shot = ShotAt(t);
            float k = Smooth(ShotProgress(t));
            switch (shot)
            {
                case IntroShot.Aerial:   // establishing: swoop down over the terminal toward bay 1
                    return Cam(Lerp(new V3(-19f, 19f, 33f), new V3(-14f, 12.5f, 25f), k), Lerp(new V3(1.5f, 0f, -5f), new V3(1f, 0.5f, -4f), k), 50f);
                case IntroShot.Flyby:    // low along the left side, nose to tail: the livery, the name, the plate
                {
                    var p = Lerp(new V3(-4.3f, 1.45f, 6.2f), new V3(-4.3f, 1.6f, -4.6f), k);
                    return Cam(p, new V3(0.3f, 1.3f, p.Z - 1.2f), 48f);
                }
                case IntroShot.Barker:   // from beside the line, outside the railing: the barker calling, riders climbing on the step
                    return Cam(Lerp(new V3(5.6f, 1.8f, -12.4f), new V3(5.2f, 1.75f, -11f), k), new V3(1.2f, 1.4f, -4.2f), 50f);
                case IntroShot.Front:    // the face of the jeepney: PUNO NA!
                    return Cam(Lerp(new V3(-4.6f, 1.3f, 9.6f), new V3(-3.2f, 1.25f, 9.9f), k), new V3(0.3f, 1.6f, 0.4f), 40f);
                default:                 // out through the gate onto the main road, like the game's chase camera
                {
                    var (pos, yaw) = JeepneyAt(t);
                    float r = yaw * (float)Math.PI / 180f;
                    var fwd = new V3((float)Math.Sin(r), 0, (float)Math.Cos(r));
                    return Cam(pos - fwd * ChaseBack + new V3(0, ChaseUp, 0), pos + fwd * ChaseAhead + new V3(0, 1f, 0), 56f);
                }
            }
        }

        // ---- per-route terminals
        public static TerminalStyle StyleOf(EnvironmentKind env)
        {
            switch (env)
            {
                case EnvironmentKind.Manila: case EnvironmentKind.Edsa: case EnvironmentKind.Cebu:
                case EnvironmentKind.Quiapo: case EnvironmentKind.Intramuros: case EnvironmentKind.Davao: return TerminalStyle.City;
                case EnvironmentKind.Mountain: case EnvironmentKind.Baguio: return TerminalStyle.Mountain;
                case EnvironmentKind.Nayon: return TerminalStyle.Barrio;
                default: return TerminalStyle.Town;
            }
        }

        /// <summary>The terminal and the destination, both stops of the route itself.</summary>
        public static (string Name, string Destination) NamesOf(EnvironmentKind env)
        {
            switch (env)
            {
                case EnvironmentKind.Provincial: return ("BAYAN", "SAN ISIDRO");
                case EnvironmentKind.Beach: return ("PUERTO", "WHITE BEACH");
                case EnvironmentKind.Mountain: return ("BONTOC", "SAGADA");
                case EnvironmentKind.Edsa: return ("MONUMENTO", "AYALA");
                case EnvironmentKind.Cebu: return ("CARBON", "IT PARK");
                case EnvironmentKind.Baguio: return ("BURNHAM PARK", "MINES VIEW");
                case EnvironmentKind.Fiesta: return ("PLAZUELA", "PERYAHAN");
                case EnvironmentKind.Intramuros: return ("PLAZA ROMA", "ONGPIN");
                case EnvironmentKind.Ilocos: return ("PLAZA SALCEDO", "LAOAG");
                case EnvironmentKind.Quiapo: return ("PLAZA MIRANDA", "TUTUBAN");
                case EnvironmentKind.Bicol: return ("LEGAZPI", "DARAGA");
                case EnvironmentKind.Nayon: return ("BRGY. HALL", "SITIO BATO");
                case EnvironmentKind.SamarLeyte: return ("TACLOBAN", "STA. RITA");
                case EnvironmentKind.Davao: return ("SAN PEDRO", "BANKEROHAN");
                default: return ("CUBAO", "QUIAPO");
            }
        }

        public static TerminalSpec For(EnvironmentKind env)
        {
            var (name, dest) = NamesOf(env);
            var s = new TerminalSpec { Env = env, Name = name, Destination = dest, Style = StyleOf(env) };
            switch (s.Style)
            {
                case TerminalStyle.City:
                    s.Lot = "#A39A8C"; s.Road = "#4A4A4F"; s.RoadLine = "#F2F2F2"; s.Roof = "#2A9D8F"; s.Wall = "#CFC6B4"; s.Arch = "#C8102E"; s.ArchText = "#FFD23F";
                    s.Buildings = true;
                    break;
                case TerminalStyle.Mountain:
                    s.Lot = "#9A9A9A"; s.Road = "#55575C"; s.RoadLine = "#FFC928"; s.Roof = "#386641"; s.Wall = "#B9B3A3"; s.Arch = "#24573F"; s.ArchText = "#FFFFFF";
                    s.Pines = s.Hills = true;
                    break;
                case TerminalStyle.Barrio:
                    s.Lot = "#B08A5A"; s.Road = "#9C7A44"; s.RoadLine = "#B08A5A"; s.Roof = "#C9A45C"; s.Wall = "#8B6B3D"; s.Arch = "#7A5230"; s.ArchText = "#FFE8A3";
                    s.Palms = s.Hills = true;
                    break;
                default:
                    s.Lot = "#A9A398"; s.Road = "#4B4F56"; s.RoadLine = "#F2F2F2"; s.Roof = "#C0392B"; s.Wall = "#D9D2C0"; s.Arch = "#0038A8"; s.ArchText = "#FCD116";
                    s.Palms = true;
                    break;
            }
            s.RoofDark = s.Roof;
            if (env == EnvironmentKind.Beach) s.Sea = true;
            if (env == EnvironmentKind.Bicol) s.Volcano = true;
            if (env == EnvironmentKind.Fiesta) s.Banderitas = true;
            if (env == EnvironmentKind.Intramuros) { s.Wall = "#9C8455"; s.Arch = "#6B4E30"; s.ArchText = "#FFE8B0"; }   // adobe stone
            if (env == EnvironmentKind.Ilocos) { s.Arch = "#8B3A2B"; s.ArchText = "#FFE8B0"; s.Roof = "#8B3A2B"; }       // Vigan brick
            if (env == EnvironmentKind.Edsa) s.Roof = "#2B6CB0";
            if (env == EnvironmentKind.Cebu) { s.Palms = true; s.Roof = "#D98A10"; }
            return s;
        }

        /// <summary>What is painted on the gate arch.</summary>
        public static string ArchText(TerminalSpec s) => s.Style == TerminalStyle.Barrio ? "PARADAHAN NG JEEP - " + s.Name : "JEEPNEY TERMINAL - " + s.Name;

        /// <summary>Title card of the aerial shot.</summary>
        public static string RouteLine(TerminalSpec s) => s.Name + "  -  " + s.Destination;

        /// <summary>The barker's call down the line (the destination, three times, like at any terminal).</summary>
        public static string BarkerCall(TerminalSpec s) => $"{s.Destination}! {s.Destination}! {s.Destination}!\nSAKAY NA, MGA SUKI!";

        public const string FullCall = "PUNO NA! ARANGKADA!";

        // ---- the name card of the flyby
        /// <summary>The jeepney's name: the operator name painted in the talyer, or the jeepney's own name.</summary>
        public static string CardTitle(JeepneyLook look, string displayName)
        {
            var name = look != null && !string.IsNullOrWhiteSpace(look.name) ? look.name.Trim() : displayName ?? "";
            return name.ToUpperInvariant();
        }

        /// <summary>Second line: the jeepney model (when the title is the operator name), the livery and the plate.</summary>
        public static string CardDetails(JeepneyLook look, string displayName, string liveryName, int seats)
        {
            var parts = new System.Collections.Generic.List<string>();
            bool named = look != null && !string.IsNullOrWhiteSpace(look.name);
            if (named && !string.IsNullOrEmpty(displayName)) parts.Add(displayName.ToUpperInvariant());
            if (!string.IsNullOrEmpty(liveryName)) parts.Add("LIVERY: " + liveryName.ToUpperInvariant());
            if (look != null && !string.IsNullOrWhiteSpace(look.plate)) parts.Add("PLAKA: " + look.plate.Trim().ToUpperInvariant());
            parts.Add(seats + " UPUAN");
            return string.Join("  ·  ", parts);
        }

        // ---- helpers
        private static IntroCam Cam(V3 p, V3 l, float fov) => new IntroCam { Pos = p, Look = l, Fov = fov };
        private static V3 Lerp(V3 a, V3 b, float k) => a + (b - a) * k;
        private static float Clamp01(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        private static float Smooth(float k) => k * k * (3 - 2 * k);
    }
}

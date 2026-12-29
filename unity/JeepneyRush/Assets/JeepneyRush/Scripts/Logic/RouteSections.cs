using System;

namespace JeepneyRush.Logic
{
    /// <summary>The part of a multi-part route the jeepney is on (the newer routes change along the way).</summary>
    public enum RouteSection { None, Intramuros, Binondo, Vigan, Paoay, Bangui, Quiapo, Divisoria, Albay, Lahar,
        /// <summary>Sa Aming Nayon: the barrio, the farmland between barrios, the river spillway.</summary>
        Barrio, Bukid, Spillway,
        /// <summary>Sa Aming Nayon: the one-lane wooden bridge over a ravine.</summary>
        Bridge,
        /// <summary>Samar-Leyte: Tacloban, the San Juanico Bridge over the strait, the Samar coast.</summary>
        Tacloban, SanJuanico, Samar,
        /// <summary>Davao City: downtown (with its speed-limit zone), the Bankerohan fruit market.</summary>
        Poblacion, Prutasan }

    /// <summary>
    /// Sections of the newer routes, as a repeating pattern of world distance:
    ///   Intramuros &amp; Binondo: the walled city (cobblestones, kalesas), then Chinatown.
    ///   Ilocos: Vigan's heritage streets, the Paoay sand dunes, the Bangui windmill coast.
    ///   Quiapo &amp; Divisoria: the church plaza crowds, then the market streets.
    ///   Bicol: Albay farmland under Mayon, crossed every so often by a lahar channel.
    ///   Sa Aming Nayon: barrio houses, then farmland (mud after rain), crossed now and then by a
    ///   low concrete spillway with the river running over it, and (between two spillways) by a
    ///   one-lane wooden bridge over a ravine.
    /// Borders sit exactly on the edges of the 40 m scenery slices: a run lays its first slice
    /// centred 10 m behind the start, so slice edges are at w = 40k − 30. The scenery of a slice
    /// therefore always matches the rules of the road under it.
    /// </summary>
    public static class RouteSections
    {
        /// <summary>Slice edges are at w = 40k − <see cref="GridShift"/> (RoadManager.RoadNear).</summary>
        public const float GridShift = 30f;

        public static bool Has(EnvironmentKind env) =>
            env == EnvironmentKind.Intramuros || env == EnvironmentKind.Ilocos || env == EnvironmentKind.Quiapo || env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon
            || env == EnvironmentKind.SamarLeyte || env == EnvironmentKind.Davao;

        private static readonly (RouteSection s, float len)[] IntramurosParts = { (RouteSection.Intramuros, 800f), (RouteSection.Binondo, 800f) };
        private static readonly (RouteSection s, float len)[] IlocosParts = { (RouteSection.Vigan, 1000f), (RouteSection.Paoay, 1200f), (RouteSection.Bangui, 1120f) };
        private static readonly (RouteSection s, float len)[] QuiapoParts = { (RouteSection.Quiapo, 640f), (RouteSection.Divisoria, 760f) };
        private static readonly (RouteSection s, float len)[] NayonParts = { (RouteSection.Barrio, 640f), (RouteSection.Bukid, 800f) };
        private static readonly (RouteSection s, float len)[] SamarLeyteParts = { (RouteSection.Tacloban, SjFrom), (RouteSection.SanJuanico, SjLength), (RouteSection.Samar, SjPeriod - SjFrom - SjLength) };
        private static readonly (RouteSection s, float len)[] DavaoParts = { (RouteSection.Poblacion, PoblacionLength), (RouteSection.Prutasan, DavaoPeriod - PoblacionLength) };

        private static (RouteSection s, float len)[] Parts(EnvironmentKind env) =>
            env == EnvironmentKind.Intramuros ? IntramurosParts : env == EnvironmentKind.Ilocos ? IlocosParts : env == EnvironmentKind.Quiapo ? QuiapoParts
            : env == EnvironmentKind.Nayon ? NayonParts : env == EnvironmentKind.SamarLeyte ? SamarLeyteParts : env == EnvironmentKind.Davao ? DavaoParts : null;

        private static float Mod(float a, float m) { float r = a % m; return r < 0 ? r + m : r; }

        /// <summary>The section at world distance <paramref name="w"/> (None on the older routes).</summary>
        public static RouteSection At(EnvironmentKind env, float w)
        {
            if (env == EnvironmentKind.Bicol) return IsLahar(env, w) ? RouteSection.Lahar : RouteSection.Albay;
            if (IsSpillway(env, w)) return RouteSection.Spillway;
            if (IsBridge(env, w)) return RouteSection.Bridge;
            var parts = Parts(env);
            if (parts == null) return RouteSection.None;
            float period = 0; foreach (var p in parts) period += p.len;
            float u = Mod(Math.Max(0f, w) + GridShift, period);
            foreach (var p in parts) { if (u < p.len) return p.s; u -= p.len; }
            return parts[parts.Length - 1].s;
        }

        /// <summary>Start (world distance) of the section after the one at <paramref name="w"/>.</summary>
        public static float NextBorder(EnvironmentKind env, float w)
        {
            var here = At(env, w);
            if (here == RouteSection.None) return float.MaxValue;
            for (float x = (float)Math.Floor((w + GridShift) / 40f) * 40f - GridShift + 40f; x < w + 4000f; x += 40f)
                if (At(env, x + 1f) != here) return x;
            return float.MaxValue;
        }

        public static string Title(RouteSection s)
        {
            switch (s)
            {
                case RouteSection.Intramuros: return "INTRAMUROS";
                case RouteSection.Binondo: return "BINONDO";
                case RouteSection.Vigan: return "VIGAN";
                case RouteSection.Paoay: return "PAOAY DUNES";
                case RouteSection.Bangui: return "BANGUI";
                case RouteSection.Quiapo: return "QUIAPO";
                case RouteSection.Divisoria: return "DIVISORIA";
                case RouteSection.Albay: return "ALBAY";
                case RouteSection.Lahar: return "LAHAR CHANNEL";
                case RouteSection.Barrio: return "BARYO";
                case RouteSection.Bukid: return "BUKID";
                case RouteSection.Spillway: return "SPILLWAY";
                case RouteSection.Bridge: return "TULAY NA KAHOY";
                case RouteSection.Tacloban: return "TACLOBAN";
                case RouteSection.SanJuanico: return "SAN JUANICO BRIDGE";
                case RouteSection.Samar: return "SAMAR";
                case RouteSection.Poblacion: return "DOWNTOWN DAVAO";
                case RouteSection.Prutasan: return "BANKEROHAN";
                default: return "";
            }
        }

        /// <summary>The HUD line under the section title: what this stretch asks of the driver.</summary>
        public static string Hint(RouteSection s)
        {
            switch (s)
            {
                case RouteSection.Intramuros: return "BATO-BATO · DAHAN-DAHAN SA KALESA";
                case RouteSection.Binondo: return "CHINATOWN · PABILI NG HOPIA";
                case RouteSection.Vigan: return "HERITAGE ZONE · BAWAL BUSINA";
                case RouteSection.Paoay: return "BUHANGIN · HUWAG MAG-PRENO SA BUHANGIN";
                case RouteSection.Bangui: return "MALAKAS ANG HANGIN";
                case RouteSection.Quiapo: return "MARAMING TUMATAWID · HINTO, HUWAG BUSINA";
                case RouteSection.Divisoria: return "MAKIPOT · KARITON SA UNAHAN";
                case RouteSection.Albay: return "TANAW ANG MAYON";
                case RouteSection.Lahar: return "TULOY-TULOY · BAWAL HUMINTO";
                case RouteSection.Barrio: return "MAY MANOK AT ASO · DAHAN-DAHAN";
                case RouteSection.Bukid: return "LUBAK AT PUTIK · INGAT SA KALABAW";
                case RouteSection.Spillway: return "TAWID-ILOG · DAHAN-DAHAN";
                case RouteSection.Bridge: return "ISA-ISA LANG · MAX 20 KM/H";
                case RouteSection.Tacloban: return "LEYTE · PABILI NG BINAGOL";
                case RouteSection.SanJuanico: return "2.16 KM · BAWAL MAG-OVERTAKE · BAWAL HUMINTO";
                case RouteSection.Samar: return "BAYBAYIN NG BASEY · BANIG AT TINAPA";
                case RouteSection.Poblacion: return "MAHIGPIT ANG SPEED LIMIT";
                case RouteSection.Prutasan: return "PRUTASAN · PABILI NG DURIAN";
                default: return "";
            }
        }

        // ------------------------------------------------------------------ lahar channels (Bicol)
        /// <summary>The first channel starts here; then one every <see cref="LaharPeriod"/> m, each <see cref="LaharLength"/> m long (two slices).</summary>
        public const float LaharFirst = 1250f, LaharPeriod = 800f, LaharLength = 80f;
        /// <summary>The no-stopping zone keeps this far inside the riverbed at both ends.</summary>
        public const float ChannelMargin = 10f;

        public static bool IsLahar(EnvironmentKind env, float w) =>
            env == EnvironmentKind.Bicol && w >= LaharFirst && Mod(w - LaharFirst, LaharPeriod) < LaharLength;

        /// <summary>Inside the riverbed proper: no stopping here.</summary>
        public static bool InChannel(EnvironmentKind env, float w) =>
            env == EnvironmentKind.Bicol && w >= LaharFirst + ChannelMargin && Mod(w - LaharFirst, LaharPeriod) >= ChannelMargin && Mod(w - LaharFirst, LaharPeriod) < LaharLength - ChannelMargin;

        /// <summary>Start of the next lahar channel at or after <paramref name="w"/>.</summary>
        public static float NextLahar(float w)
        {
            if (w <= LaharFirst) return LaharFirst;
            float k = (float)Math.Ceiling((w - LaharFirst) / LaharPeriod);
            return LaharFirst + k * LaharPeriod;
        }

        // ------------------------------------------------------------------ river spillways (Sa Aming Nayon)
        /// <summary>
        /// The first spillway starts here; then one every <see cref="SpillwayPeriod"/> m, each
        /// <see cref="SpillwayLength"/> m long (two slices, on the slice grid like the lahar channels).
        /// </summary>
        public const float SpillwayFirst = 930f, SpillwayPeriod = 1040f, SpillwayLength = 80f;
        /// <summary>The slab with water over it (drive slowly across) keeps this far inside the river at both ends.</summary>
        public const float SpillwayMargin = 14f;

        public static bool IsSpillway(EnvironmentKind env, float w) =>
            env == EnvironmentKind.Nayon && w >= SpillwayFirst && Mod(w - SpillwayFirst, SpillwayPeriod) < SpillwayLength;

        /// <summary>On the wet slab itself (the water runs over the road here).</summary>
        public static bool OnSpillway(EnvironmentKind env, float w) =>
            IsSpillway(env, w) && Mod(w - SpillwayFirst, SpillwayPeriod) >= SpillwayMargin && Mod(w - SpillwayFirst, SpillwayPeriod) < SpillwayLength - SpillwayMargin;

        /// <summary>The river runs this far below the farm road: the road dips down to the crossing (m).</summary>
        public const float SpillwayDepth = 2.0f;
        /// <summary>Length of the descent to (and the climb back from) the spillway (m).</summary>
        public const float SpillwayRamp = 60f; // worst case with the hills: 3 m hills (≤ 6.5%) + this ramp (5%) stays under the 12% grade limit

        /// <summary>
        /// How far the road is sunk below its normal height at <paramref name="w"/>: the full
        /// <see cref="SpillwayDepth"/> across the whole crossing (flat, so the river lies level), easing
        /// down over <see cref="SpillwayRamp"/> m before it and back up after. 0 elsewhere and on other routes.
        /// Rendering only (lanes and gameplay stay flat).
        /// </summary>
        public static float SpillwayDip(EnvironmentKind env, float w)
        {
            if (env != EnvironmentKind.Nayon || w < SpillwayFirst - SpillwayRamp) return 0f;
            float k = Math.Max(0f, (float)Math.Round((w - SpillwayFirst - SpillwayLength / 2f) / SpillwayPeriod));
            float s0 = SpillwayFirst + k * SpillwayPeriod, s1 = s0 + SpillwayLength;
            float t = w < s0 ? (w - (s0 - SpillwayRamp)) / SpillwayRamp : w > s1 ? (s1 + SpillwayRamp - w) / SpillwayRamp : 1f;
            t = Math.Max(0f, Math.Min(1f, t));
            return SpillwayDepth * t * t * (3f - 2f * t);
        }

        /// <summary>
        /// How far the road's grass shoulders and the ground are lowered at <paramref name="w"/> so the river
        /// shows beside the slab: <see cref="RiverCutDepth"/> across the spillway, easing in over a couple of metres.
        /// </summary>
        public static float RiverCut(float w)
        {
            if (w < SpillwayFirst - 3f) return 0f;
            float k = Math.Max(0f, (float)Math.Round((w - SpillwayFirst - SpillwayLength / 2f) / SpillwayPeriod));
            float s0 = SpillwayFirst + k * SpillwayPeriod, s1 = s0 + SpillwayLength;
            float t = w < s0 ? 1f - (s0 - w) / 2.5f : w > s1 ? 1f - (w - s1) / 2.5f : 1f;
            return RiverCutDepth * Math.Max(0f, Math.Min(1f, t));
        }
        public const float RiverCutDepth = 2.6f;

        /// <summary>Start of the next spillway at or after <paramref name="w"/>.</summary>
        public static float NextSpillway(float w)
        {
            if (w <= SpillwayFirst) return SpillwayFirst;
            float k = (float)Math.Ceiling((w - SpillwayFirst) / SpillwayPeriod);
            return SpillwayFirst + k * SpillwayPeriod;
        }

        // ------------------------------------------------------------------ the wooden bridge (Sa Aming Nayon)
        /// <summary>
        /// A one-lane wooden bridge over a ravine, one slice (<see cref="BridgeLength"/> m) on the slice
        /// grid, halfway between two spillways: the first at <see cref="BridgeFirst"/>, then one every
        /// <see cref="BridgePeriod"/> m. So every Nayon run that gets past 1.45 km crosses one.
        /// </summary>
        public const float BridgeFirst = 1450f, BridgePeriod = 1040f, BridgeLength = 40f;
        /// <summary>The plank deck runs from this far into the bridge slice to <see cref="DeckTo"/> (muddy approaches either side).</summary>
        public const float DeckFrom = 6f, DeckTo = 34f;
        /// <summary>The ravine floor lies this far below the road.</summary>
        public const float RavineDepth = 7f;
        /// <summary>Rails, plank ends: the deck is this wide (both lanes fit; it is still one at a time).</summary>
        public const float DeckHalfWidth = 3.3f;
        /// <summary>The stretch before the deck where you wait for an oncoming vehicle to get off the bridge (m).</summary>
        public const float BridgeWaitZone = 32f;

        public static bool IsBridge(EnvironmentKind env, float w) =>
            env == EnvironmentKind.Nayon && w >= BridgeFirst && Mod(w - BridgeFirst, BridgePeriod) < BridgeLength;

        /// <summary>On the plank deck itself (the speed limit and the one-at-a-time rule apply here).</summary>
        public static bool OnDeck(EnvironmentKind env, float w)
        {
            if (!IsBridge(env, w)) return false;
            float u = Mod(w - BridgeFirst, BridgePeriod);
            return u >= DeckFrom && u < DeckTo;
        }

        /// <summary>Start of the bridge slice at or after <paramref name="w"/>.</summary>
        public static float NextBridge(float w)
        {
            if (w <= BridgeFirst) return BridgeFirst;
            float k = (float)Math.Ceiling((w - BridgeFirst) / BridgePeriod);
            return BridgeFirst + k * BridgePeriod;
        }

        /// <summary>Start of the bridge whose deck is at or ahead of <paramref name="w"/> (the one you are on, or the next).</summary>
        public static float CurrentOrNextBridge(float w) => NextBridge(w - DeckTo);

        /// <summary>
        /// Is [<paramref name="w"/> − <paramref name="margin"/>, <paramref name="w"/> + <paramref name="margin"/>]
        /// near a bridge: on it, or on the approach where you may have to wait? Nothing static is placed there.
        /// </summary>
        public static bool NearBridge(EnvironmentKind env, float w, float margin)
        {
            if (env != EnvironmentKind.Nayon) return false;
            float k = Math.Max(0f, (float)Math.Round((w - BridgeFirst - BridgeLength / 2f) / BridgePeriod));
            float b = BridgeFirst + k * BridgePeriod;
            return w + margin > b + DeckFrom - BridgeWaitZone - 4f && w - margin < b + BridgeLength + 8f;
        }

        /// <summary>
        /// How far the ground, the grass shoulders and the road's outer edges drop at <paramref name="w"/>
        /// so the ravine opens under the deck: the full <see cref="RavineDepth"/> a metre and a half in from
        /// each end of the deck (the banks and abutments of the scenery cover the edge). 0 elsewhere.
        /// </summary>
        public static float RavineCut(float w)
        {
            if (w < BridgeFirst) return 0f;
            float u = Mod(w - BridgeFirst, BridgePeriod);
            if (u <= DeckFrom || u >= DeckTo) return 0f;
            float t = Math.Min(1f, Math.Min((u - DeckFrom) / RavineRamp, (DeckTo - u) / RavineRamp));
            return RavineDepth * t;
        }

        /// <summary>The ground drops to the full ravine depth this far in from each deck end (hidden in the abutment).</summary>
        public const float RavineRamp = 0.4f;

        /// <summary>
        /// The road's ground strips have a row of vertices every <paramref name="row"/> metres, fixed to
        /// the jeepney, so the sharp drop at a deck end would slide between rows and change shape as you
        /// drive. This moves the row nearest each deck end onto the deck end, and the next row inward to
        /// where the drop reaches full depth, so the drop always sits exactly at the abutment.
        /// Returns the row's new world position (unchanged away from the bridge).
        /// </summary>
        public static float RavineSnap(float w, float row)
        {
            if (w < BridgeFirst - row) return w;
            float b = w - Mod(w - BridgeFirst, BridgePeriod), h = row / 2f;
            float e0 = b + DeckFrom, e1 = b + DeckTo;
            if (w >= e0 - h && w < e0 + h) return e0;
            if (w >= e0 + h && w < e0 + 3f * h) return e0 + RavineRamp;
            if (w > e1 - h && w <= e1 + h) return e1;
            if (w > e1 - 3f * h && w <= e1 - h) return e1 - RavineRamp;
            return w;
        }

        /// <summary>
        /// Does [<paramref name="from"/>, <paramref name="to"/>] touch a river crossing (a lahar channel,
        /// a spillway or the wooden bridge)? No PARA stop or gas stop is planned there: you may not stop in
        /// a lahar channel, the water would cover the stop box on a spillway, and there is no room on a bridge.
        /// </summary>
        public static bool TouchesCrossing(EnvironmentKind env, float from, float to)
        {
            if (env != EnvironmentKind.Bicol && env != EnvironmentKind.Nayon && env != EnvironmentKind.SamarLeyte) return false;
            for (float w = from; ; w += 5f)
            {
                float x = Math.Min(w, to);
                if (IsLahar(env, x) || IsSpillway(env, x) || IsBridge(env, x) || SanJuanicoU(env, x) >= 0f) return true;
                if (x >= to) return false;
            }
        }

        /// <summary>
        /// Sa Aming Nayon: is [<paramref name="w"/> − <paramref name="margin"/>, <paramref name="w"/> + <paramref name="margin"/>]
        /// on or by a river crossing (a spillway with its river banks, or the wooden bridge with its ravine and the
        /// approach where you wait)? Nobody walks, stands or sets up there: no walkers, dogs or chickens on the
        /// shoulders (the ground falls away to the water), no checkpoint, no road event.
        /// </summary>
        public static bool NoStanding(EnvironmentKind env, float w, float margin)
        {
            if (env == EnvironmentKind.SamarLeyte) return NearSanJuanico(env, w, margin + 6f); // nobody stands on the bridge or its abutments
            if (env != EnvironmentKind.Nayon) return false;
            const float bank = 6f; // the river banks and abutments either side of the crossing
            float ks = Math.Max(0f, (float)Math.Round((w - SpillwayFirst - SpillwayLength / 2f) / SpillwayPeriod));
            float s0 = SpillwayFirst + ks * SpillwayPeriod;
            if (w + margin > s0 - bank && w - margin < s0 + SpillwayLength + bank) return true;
            return NearBridge(env, w, margin);
        }

        /// <summary>Is any point of [<paramref name="from"/>, <paramref name="to"/>] within <see cref="NoStanding"/>?</summary>
        public static bool NoStandingSpan(EnvironmentKind env, float from, float to, float margin)
        {
            if (env != EnvironmentKind.Nayon && env != EnvironmentKind.SamarLeyte) return false;
            if (to < from) { var t = from; from = to; to = t; }
            for (float w = from; ; w += 4f)
            {
                float x = Math.Min(w, to);
                if (NoStanding(env, x, margin)) return true;
                if (x >= to) return false;
            }
        }

        // ------------------------------------------------------------------ the San Juanico Bridge (Samar-Leyte)
        /// <summary>
        /// Samar-Leyte repeats Tacloban (<see cref="SjFrom"/> m), the San Juanico Bridge (<see cref="SjLength"/> m,
        /// the real bridge's 2.16 km) and the Samar coast, every <see cref="SjPeriod"/> m. The deck is over the
        /// water from <see cref="SpanFrom"/> m into the first slice to as far before the end of the last one
        /// (the abutments); the steel arch is the four slices from <see cref="ArchFrom"/>.
        /// </summary>
        public const float SjFrom = 640f, SjLength = 2160f, SjPeriod = 3800f, SpanFrom = 16f, ArchFrom = 1600f, ArchLength = 160f;
        /// <summary>
        /// The water of the strait lies this far below the deck at the abutments. Like the real bridge, the long
        /// approach spans are low over the water and the deck climbs <see cref="DeckRiseMax"/> m to the steel arch.
        /// </summary>
        public const float StraitDepth = 9f;
        public const float DeckRiseMax = 12f;
        /// <summary>The deepest the water ever lies below the deck (under the arch).</summary>
        public const float StraitDeepest = StraitDepth + DeckRiseMax;
        // the climb (bridge metres): up over the middle of the approach, level over the arch, down before Samar
        private const float RiseUpFrom = 300f, RiseUpTo = 1300f, RiseDownFrom = 1800f, RiseDownTo = 2110f;

        private static float Smooth(float t) { t = Math.Max(0f, Math.Min(1f, t)); return t * t * (3f - 2f * t); }

        /// <summary>
        /// How far the deck has climbed above the abutments at <paramref name="w"/> (0 on land and in the two
        /// abutment slices, <see cref="DeckRiseMax"/> over the arch). Added to the road's height; the water and
        /// the ground under the bridge stay level.
        /// </summary>
        public static float DeckRise(EnvironmentKind env, float w)
        {
            float u = SanJuanicoU(env, w);
            if (u < 0f) return 0f;
            return DeckRiseMax * (u < RiseDownFrom ? Smooth((u - RiseUpFrom) / (RiseUpTo - RiseUpFrom)) : 1f - Smooth((u - RiseDownFrom) / (RiseDownTo - RiseDownFrom)));
        }

        // The bridge's big S: a sweeping curve over the water on the Leyte approach, and the curve back on the
        // Samar coast. The heading turns between −ThetaLand and +ThetaBridge, so the road's sideways offset over
        // a whole period comes back to 0 (it never drifts off over a long run). Period metres (bridge at SjFrom).
        private const float SweepA0 = SjFrom + 30f, SweepA1 = SweepA0 + 950f, SweepB0 = SjFrom + SjLength + 30f, SweepB1 = SweepB0 + 950f;
        private const float SweepSwing = 0.7f; // radians each curve turns (40°)
        public const float ThetaBridge = SweepSwing * (SweepA0 + (SweepA1 - SweepA0) / 2f + (SweepB1 - SweepB0) / 2f + SjPeriod - SweepB1) / SjPeriod;
        public const float ThetaLand = SweepSwing - ThetaBridge;

        /// <summary>The road's heading (radians, relative) at period metre p of Samar-Leyte.</summary>
        private static double SweepHeading(double p)
        {
            if (p < SweepA0 || p >= SweepB1) return -ThetaLand;
            if (p < SweepA1) return -ThetaLand + SweepSwing * SmoothD((p - SweepA0) / (SweepA1 - SweepA0));
            if (p < SweepB0) return ThetaBridge;
            return ThetaBridge - SweepSwing * SmoothD((p - SweepB0) / (SweepB1 - SweepB0));
        }
        private static double SmoothD(double t) => t * t * (3 - 2 * t);
        /// <summary>∫ smoothstep from 0 to t.</summary>
        private static double SmoothInt(double t) => t * t * t - t * t * t * t / 2;

        /// <summary>
        /// Sideways offset (m) of the Samar-Leyte road from the big S of the San Juanico Bridge: the integral of
        /// <see cref="SweepHeading"/> over the period, 0 at the start of every period. Rendering only (lanes stay straight).
        /// </summary>
        public static float SanJuanicoSweep(EnvironmentKind env, float w)
        {
            if (env != EnvironmentKind.SamarLeyte) return 0f;
            double p = Mod(w + GridShift, SjPeriod); // periodic and smooth everywhere, also behind the start
            double la = SweepA1 - SweepA0, lb = SweepB1 - SweepB0;
            double y = -ThetaLand * Math.Min(p, SweepA0);
            if (p <= SweepA0) return (float)y;
            double t = Math.Min(1.0, (p - SweepA0) / la);
            y += la * (-ThetaLand * t + SweepSwing * SmoothInt(t));
            if (p <= SweepA1) return (float)y;
            y += ThetaBridge * (Math.Min(p, SweepB0) - SweepA1);
            if (p <= SweepB0) return (float)y;
            t = Math.Min(1.0, (p - SweepB0) / lb);
            y += lb * (ThetaBridge * t - SweepSwing * SmoothInt(t));
            if (p <= SweepB1) return (float)y;
            return (float)(y - ThetaLand * (p - SweepB1));
        }

        /// <summary>The heading of the S at w (radians), for tests.</summary>
        public static float SanJuanicoHeading(float w) => (float)SweepHeading(Mod(w + GridShift, SjPeriod));

        /// <summary>How far into the San Juanico section <paramref name="w"/> is (−1 when not on it).</summary>
        public static float SanJuanicoU(EnvironmentKind env, float w)
        {
            if (env != EnvironmentKind.SamarLeyte) return -1f;
            float u = Mod(Math.Max(0f, w) + GridShift, SjPeriod) - SjFrom;
            return u >= 0f && u < SjLength ? u : -1f;
        }

        /// <summary>Over the water (between the abutments).</summary>
        public static bool OnSanJuanico(EnvironmentKind env, float w)
        {
            float u = SanJuanicoU(env, w);
            return u >= SpanFrom && u < SjLength - SpanFrom;
        }

        /// <summary>Under the steel arch truss (the main span, where the sea wind blows hardest).</summary>
        public static bool OnArch(EnvironmentKind env, float w)
        {
            float u = SanJuanicoU(env, w);
            return u >= ArchFrom && u < ArchFrom + ArchLength;
        }

        /// <summary>World distance where the next bridge section starts (at or after <paramref name="w"/>).</summary>
        public static float NextSanJuanico(float w)
        {
            float b0 = SjFrom - GridShift;
            if (w <= b0) return b0;
            return b0 + (float)Math.Ceiling((w - b0) / SjPeriod) * SjPeriod;
        }

        /// <summary>Start of the bridge section you are on, or the next one.</summary>
        public static float CurrentOrNextSanJuanico(float w) => NextSanJuanico(w - SjLength);

        /// <summary>Is [w − margin, w + margin] on or by the bridge section?</summary>
        public static bool NearSanJuanico(EnvironmentKind env, float w, float margin)
        {
            if (env != EnvironmentKind.SamarLeyte) return false;
            float b = CurrentOrNextSanJuanico(w - margin);
            return w + margin > b && w - margin < b + SjLength;
        }

        /// <summary>
        /// How far the ground under the bridge drops (below the water, which <c>RoadManager</c> lays flat at
        /// <see cref="StraitDepth"/>): full depth a little inside each abutment, 0 on land.
        /// </summary>
        public static float StraitCut(float w)
        {
            float u = SanJuanicoU(EnvironmentKind.SamarLeyte, w);
            if (u < 0f) return 0f;
            float t = Math.Min((u - SpanFrom) / RavineRamp, (SjLength - SpanFrom - u) / RavineRamp);
            return (StraitDepth + 3f) * Math.Max(0f, Math.Min(1f, t));
        }

        /// <summary>Moves the ground rows nearest each abutment onto it (as <see cref="RavineSnap"/> does for the wooden bridge).</summary>
        public static float StraitSnap(float w, float row)
        {
            float b = CurrentOrNextSanJuanico(w - row * 2f), h = row / 2f;
            float e0 = b + SpanFrom, e1 = b + SjLength - SpanFrom;
            if (w >= e0 - h && w < e0 + h) return e0;
            if (w >= e0 + h && w < e0 + 3f * h) return e0 + RavineRamp;
            if (w > e1 - h && w <= e1 + h) return e1;
            if (w > e1 - 3f * h && w <= e1 - h) return e1 - RavineRamp;
            return w;
        }

        /// <summary>
        /// The hills fade out toward the bridge (1 = full hills, 0 = flat): the deck is level, so the water
        /// under it stays flat, easing in over <see cref="FlatRamp"/> m on each side.
        /// </summary>
        public static float HillScale(EnvironmentKind env, float w)
        {
            if (env != EnvironmentKind.SamarLeyte) return 1f;
            float b = CurrentOrNextSanJuanico(w - FlatRamp - 40f);
            float d = w < b ? b - w : w > b + SjLength ? w - b - SjLength : 0f;
            float t = Math.Max(0f, Math.Min(1f, (d - 40f) / FlatRamp));
            return t * t * (3f - 2f * t);
        }
        public const float FlatRamp = 160f;

        /// <summary>
        /// The route's own bends fade out toward the bridge (1 = full bends, 0 = none) over <see cref="BendRamp"/> m,
        /// longer than the hills' fade since the bends are wider: the bridge has its designed big S instead.
        /// </summary>
        public static float BendScale(EnvironmentKind env, float w)
        {
            if (env != EnvironmentKind.SamarLeyte) return 1f;
            float b = CurrentOrNextSanJuanico(w - BendRamp - 40f);
            float d = w < b ? b - w : w > b + SjLength ? w - b - SjLength : 0f;
            float t = Math.Max(0f, Math.Min(1f, (d - 40f) / BendRamp));
            return t * t * (3f - 2f * t);
        }
        public const float BendRamp = 420f;

        // ------------------------------------------------------------------ Davao City: the downtown speed-limit zone
        public const float PoblacionLength = 880f, DavaoPeriod = 1520f;
        /// <summary>The SPEED LIMIT sign stands in this slice of downtown Davao, the END sign in <see cref="ZoneEndSlice"/>.</summary>
        public const int ZoneStartSlice = 4, ZoneEndSlice = 16;

        /// <summary>Inside the speed-limit zone (from the SPEED LIMIT sign to the END sign).</summary>
        public static bool SpeedZone(EnvironmentKind env, float w)
        {
            if (env != EnvironmentKind.Davao) return false;
            float u = Mod(Math.Max(0f, w) + GridShift, DavaoPeriod);
            return u >= ZoneStartSlice * 40f + 20f && u < ZoneEndSlice * 40f + 20f;
        }

        // ------------------------------------------------------------------ scenery variants
        /// <summary>The route's sections in scenery-pool order.</summary>
        public static RouteSection[] Sections(EnvironmentKind env)
        {
            switch (env)
            {
                case EnvironmentKind.Intramuros: return new[] { RouteSection.Intramuros, RouteSection.Binondo };
                case EnvironmentKind.Ilocos: return new[] { RouteSection.Vigan, RouteSection.Paoay, RouteSection.Bangui };
                case EnvironmentKind.Quiapo: return new[] { RouteSection.Quiapo, RouteSection.Divisoria };
                case EnvironmentKind.Bicol: return new[] { RouteSection.Albay, RouteSection.Lahar };
                case EnvironmentKind.Nayon: return new[] { RouteSection.Barrio, RouteSection.Bukid, RouteSection.Spillway, RouteSection.Bridge };
                case EnvironmentKind.SamarLeyte: return new[] { RouteSection.Tacloban, RouteSection.SanJuanico, RouteSection.Samar };
                case EnvironmentKind.Davao: return new[] { RouteSection.Poblacion, RouteSection.Prutasan };
                default: return new RouteSection[0];
            }
        }

        /// <summary>
        /// Scenery segments kept per section: enough to fill the whole view (8 slices are active
        /// at once) without ever borrowing a slice of another section. A lahar channel is 2 slices.
        /// The bridge is a single slice: one segment with timber rails and one with old rusty steel rails
        /// (each bridge on the road gets one of them at random).
        /// </summary>
        /// San Juanico: the two abutments and the four slices of the steel arch (each exactly once, in its
        /// place: see <see cref="Slot"/>) and eight concrete spans. Downtown Davao: the SPEED LIMIT and END
        /// signs (in their place) and eight city slices.
        public static int Pool(RouteSection s) => s == RouteSection.Bridge ? 2 : s == RouteSection.Lahar || s == RouteSection.Spillway ? 3
            : s == RouteSection.SanJuanico ? 14 : s == RouteSection.Poblacion ? 10 : 8;
        /// <summary>Distinct scenery meshes per section (the pool repeats them).</summary>
        public static int Unique(RouteSection s) => s == RouteSection.Bridge ? 2 : s == RouteSection.Lahar || s == RouteSection.Spillway ? 1
            : s == RouteSection.SanJuanico ? 8 : s == RouteSection.Poblacion ? 7
            : s == RouteSection.Paoay || s == RouteSection.Bangui || s == RouteSection.Bukid || s == RouteSection.Samar || s == RouteSection.Prutasan ? 4 : 5;

        /// <summary>The design of pool entry <paramref name="k"/> of section <paramref name="s"/>.</summary>
        private static int DesignOf(RouteSection s, int k)
        {
            if (s == RouteSection.SanJuanico) return k < SjSlotted ? k : SjSlotted + (k - SjSlotted) % 2;      // ends, arch, then spans
            if (s == RouteSection.Poblacion) return k < 2 ? DvZoneStart + k : (k - 2) % DvZoneStart;          // the two signs, then the city
            return k % Math.Max(1, Unique(s));
        }

        // San Juanico designs: 0 Leyte abutment, 1 Samar abutment, 2..5 the steel arch, 6..7 concrete spans
        public const int SjLeyteEnd = 0, SjSamarEnd = 1, SjArch = 2, SjSlotted = 6;
        // Downtown Davao designs: 0..3 city blocks, 4 People's Park (landmark), 5 SPEED LIMIT sign, 6 END of the zone
        public const int DvParkDesign = 4, DvZoneStart = 5, DvZoneEnd = 6;

        /// <summary>
        /// The design the slice starting at world distance <paramref name="w"/> must show (−1: any of the
        /// section's ordinary ones). The bridge's abutments and arch, and Davao's zone signs, have their place.
        /// </summary>
        public static int Slot(EnvironmentKind env, float w)
        {
            float u = SanJuanicoU(env, w);
            if (u >= 0f)
            {
                int j = (int)Math.Floor(u / 40f);
                if (j == 0) return SjLeyteEnd;
                if (j == (int)(SjLength / 40f) - 1) return SjSamarEnd;
                int a = (int)Math.Floor((u - ArchFrom) / 40f);
                return a >= 0 && a < 4 ? SjArch + a : -1;
            }
            if (env == EnvironmentKind.Davao && At(env, w) == RouteSection.Poblacion)
            {
                int j = (int)Math.Floor(Mod(Math.Max(0f, w) + GridShift, DavaoPeriod) / 40f);
                return j == ZoneStartSlice ? DvZoneStart : j == ZoneEndSlice ? DvZoneEnd : -1;
            }
            return -1;
        }

        /// <summary>Pool entries that only go where <see cref="Slot"/> asks for them.</summary>
        public static bool Slotted(EnvironmentKind env, int v)
        {
            var s = VariantSection(env, v);
            int d = Design(env, v);
            return s == RouteSection.SanJuanico ? d < SjSlotted : s == RouteSection.Poblacion && d >= DvZoneStart;
        }

        public static int Variants(EnvironmentKind env)
        {
            int n = 0;
            foreach (var s in Sections(env)) n += Pool(s);
            return n;
        }

        /// <summary>Section of pool entry <paramref name="v"/>, and its index within that section.</summary>
        public static RouteSection VariantSection(EnvironmentKind env, int v, out int k)
        {
            k = v;
            foreach (var s in Sections(env))
            {
                if (k < Pool(s)) return s;
                k -= Pool(s);
            }
            k = 0;
            return RouteSection.None;
        }

        public static RouteSection VariantSection(EnvironmentKind env, int v) => VariantSection(env, v, out _);

        /// <summary>The distinct scenery a pool entry shows: 0 .. Unique-1 within its section.</summary>
        public static int Design(EnvironmentKind env, int v) { var s = VariantSection(env, v, out int k); return DesignOf(s, k); }

        /// <summary>Canonical pool index of a design (pool entries with the same design share one mesh).</summary>
        public static int Canonical(EnvironmentKind env, int v)
        {
            var s = VariantSection(env, v, out int k);
            int d = DesignOf(s, k), first = 0;
            while (first < k && DesignOf(s, first) != d) first++;
            return v - k + first;
        }

        /// <summary>The section's landmark slice (Intramuros gate, Chinatown arch, Paoay Church, Quiapo Church, Cagsawa ruins…).</summary>
        public static bool Landmark(EnvironmentKind env, int v)
        {
            var s = VariantSection(env, v, out _);
            if (s == RouteSection.SanJuanico) return false;
            if (s == RouteSection.Poblacion) return Design(env, v) == DvParkDesign;
            return s != RouteSection.Lahar && s != RouteSection.Spillway && s != RouteSection.Bridge && Design(env, v) == Unique(s) - 1;
        }
    }
}

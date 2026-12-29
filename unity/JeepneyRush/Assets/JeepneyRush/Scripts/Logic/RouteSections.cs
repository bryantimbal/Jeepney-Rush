using System;

namespace JeepneyRush.Logic
{
    /// <summary>The part of a multi-part route the jeepney is on (the newer routes change along the way).</summary>
    public enum RouteSection { None, Intramuros, Binondo, Vigan, Paoay, Bangui, Quiapo, Divisoria, Albay, Lahar,
        /// <summary>Sa Aming Nayon: the barrio, the farmland between barrios, the river spillway.</summary>
        Barrio, Bukid, Spillway,
        /// <summary>Sa Aming Nayon: the one-lane wooden bridge over a ravine.</summary>
        Bridge }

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
            env == EnvironmentKind.Intramuros || env == EnvironmentKind.Ilocos || env == EnvironmentKind.Quiapo || env == EnvironmentKind.Bicol || env == EnvironmentKind.Nayon;

        private static readonly (RouteSection s, float len)[] IntramurosParts = { (RouteSection.Intramuros, 800f), (RouteSection.Binondo, 800f) };
        private static readonly (RouteSection s, float len)[] IlocosParts = { (RouteSection.Vigan, 1000f), (RouteSection.Paoay, 1200f), (RouteSection.Bangui, 1120f) };
        private static readonly (RouteSection s, float len)[] QuiapoParts = { (RouteSection.Quiapo, 640f), (RouteSection.Divisoria, 760f) };
        private static readonly (RouteSection s, float len)[] NayonParts = { (RouteSection.Barrio, 640f), (RouteSection.Bukid, 800f) };

        private static (RouteSection s, float len)[] Parts(EnvironmentKind env) =>
            env == EnvironmentKind.Intramuros ? IntramurosParts : env == EnvironmentKind.Ilocos ? IlocosParts : env == EnvironmentKind.Quiapo ? QuiapoParts
            : env == EnvironmentKind.Nayon ? NayonParts : null;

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
            if (env != EnvironmentKind.Bicol && env != EnvironmentKind.Nayon) return false;
            for (float w = from; ; w += 5f)
            {
                float x = Math.Min(w, to);
                if (IsLahar(env, x) || IsSpillway(env, x) || IsBridge(env, x)) return true;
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
            if (env != EnvironmentKind.Nayon) return false;
            if (to < from) { var t = from; from = to; to = t; }
            for (float w = from; ; w += 4f)
            {
                float x = Math.Min(w, to);
                if (NoStanding(env, x, margin)) return true;
                if (x >= to) return false;
            }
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
                default: return new RouteSection[0];
            }
        }

        /// <summary>
        /// Scenery segments kept per section: enough to fill the whole view (8 slices are active
        /// at once) without ever borrowing a slice of another section. A lahar channel is 2 slices.
        /// The bridge is a single slice: one segment with timber rails and one with old rusty steel rails
        /// (each bridge on the road gets one of them at random).
        /// </summary>
        public static int Pool(RouteSection s) => s == RouteSection.Bridge ? 2 : s == RouteSection.Lahar || s == RouteSection.Spillway ? 3 : 8;
        /// <summary>Distinct scenery meshes per section (the pool repeats them).</summary>
        public static int Unique(RouteSection s) => s == RouteSection.Bridge ? 2 : s == RouteSection.Lahar || s == RouteSection.Spillway ? 1 : s == RouteSection.Paoay || s == RouteSection.Bangui || s == RouteSection.Bukid ? 4 : 5;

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
        public static int Design(EnvironmentKind env, int v) { var s = VariantSection(env, v, out int k); return k % Math.Max(1, Unique(s)); }

        /// <summary>Canonical pool index of a design (pool entries with the same design share one mesh).</summary>
        public static int Canonical(EnvironmentKind env, int v)
        {
            var s = VariantSection(env, v, out int k);
            return v - k + k % Math.Max(1, Unique(s));
        }

        /// <summary>The section's landmark slice (Intramuros gate, Chinatown arch, Paoay Church, Quiapo Church, Cagsawa ruins…).</summary>
        public static bool Landmark(EnvironmentKind env, int v)
        {
            var s = VariantSection(env, v, out _);
            return s != RouteSection.Lahar && s != RouteSection.Spillway && s != RouteSection.Bridge && Design(env, v) == Unique(s) - 1;
        }
    }
}

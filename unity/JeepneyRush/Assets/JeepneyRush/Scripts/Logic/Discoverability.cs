using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Helping players find what they'd otherwise miss (players kept asking for features that were already in
    /// the game): the one-time DRIVER VIEW tip during an early run, the TALYER badge on the home screen when
    /// something new is affordable, and rotating home-screen tips for features not tried yet.
    /// </summary>
    public static class Discoverability
    {
        /// <summary>The in-run DRIVER VIEW tip shows this many seconds into a run (never on the guided first ride).</summary>
        public const float ViewTipAfter = 20f;
        /// <summary>The "you can afford something in the TALYER" pointer shows once, after this many runs.</summary>
        public const int TalyerPointRuns = 3;
        public const string ViewTipId = "view", TalyerPointId = "talyer_point";

        /// <summary>Talyer items the player could buy right now with coins (not owned, not earned-only, affordable).</summary>
        public static int AffordableTalyer(SaveData d)
        {
            if (d == null) return 0;
            int n = 0;
            foreach (var c in Customization.All)
                if (!c.IsStock && !c.Earned && c.Price > 0 && c.Price <= d.coins && !Customization.Owns(d, c)) n++;
            return n;
        }

        /// <summary>The GARAGE card wears a "TALYER" badge while there is something new to buy there (after the first run).</summary>
        public static bool TalyerBadge(SaveData d) => d != null && d.runs >= 1 && AffordableTalyer(d) > 0;

        /// <summary>The one-time pointer at the TALYER badge (after a few runs, once per device).</summary>
        public static bool PointToTalyer(SaveData d) =>
            TalyerBadge(d) && d.runs >= TalyerPointRuns && (d.seenTips == null || !d.seenTips.Contains(TalyerPointId));

        /// <summary>Show the DRIVER VIEW tip now? Once per device, not on the guided first ride, only while in the chase view.</summary>
        public static bool ShowViewTip(SaveData d, float runTime, bool driverView, bool guidedRide) =>
            d != null && !driverView && !guidedRide && !d.triedDriverView && runTime >= ViewTipAfter
            && (d.seenTips == null || !d.seenTips.Contains(ViewTipId));

        public enum TipAction { None, DriverView, Talyer, Routes, Barangay, Career }

        /// <summary>Home-screen tips for features this player hasn't tried yet (most useful first). Empty when they've seen it all.</summary>
        public static List<(string text, TipAction action)> HomeTips(SaveData d)
        {
            var list = new List<(string, TipAction)>();
            if (d == null || d.runs < 1) return list; // the guided first ride teaches the basics first
            bool seen(string id) => d.seenTips != null && d.seenTips.Contains(id);
            if (AffordableTalyer(d) > 0) list.Add(("May mabibili ka na sa TALYER: bagong livery, pintura at busina!", TipAction.Talyer));
            if (!d.triedDriverView) list.Add(("Subukan ang DRIVER VIEW: pindutin ang camera button habang nagmamaneho.", TipAction.DriverView));
            bool named = false;
            if (d.looks != null) foreach (var l in d.looks) if (l != null && (!string.IsNullOrEmpty(l.name) || !string.IsNullOrEmpty(l.plate))) named = true;
            if (!named) list.Add(("Ipinta ang PANGALAN mo sa jeep at sariling PLAKA – libre sa TALYER ▸ LIVERY!", TipAction.Talyer));
            bool lockedPremium = false;
            foreach (var env in Environments.All) if (RoutePass.Premium(env.Kind) && !RoutePass.HasPass(d, env.Kind)) lockedPremium = true;
            if (lockedPremium) list.Add(("May bagong ruta! Manood ng ad para ma-unlock FOREVER ang premium na ruta.", TipAction.Routes));
            if (!seen("barangay")) list.Add(("Sumali sa isang BARANGAY at mag-ambag ng distansya kasama ang team!", TipAction.Barangay));
            if (!seen("career")) list.Add(("Kumita ng bituin at bagong LISENSYA sa CAREER mode.", TipAction.Career));
            return list;
        }

        /// <summary>Which home tip to show for the nth rotation (cycles through the list).</summary>
        public static (string text, TipAction action) Pick(List<(string text, TipAction action)> tips, int n) =>
            tips == null || tips.Count == 0 ? ("", TipAction.None) : tips[((n % tips.Count) + tips.Count) % tips.Count];
    }
}

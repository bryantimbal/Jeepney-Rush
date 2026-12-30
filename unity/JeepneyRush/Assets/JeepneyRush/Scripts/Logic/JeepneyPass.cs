using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Premium e-jeepneys (<see cref="JeepneyLivery.Premium"/>): never sold for coins or gems.
    /// Each is unlocked for good with "No Ads", or with <see cref="AdsNeeded"/> rewarded ads
    /// watched for that jeepney. The server keeps the count (kind 'jeepunlock', ref = id) and puts
    /// the jeepney in the inventory on the last ad, or right away for No Ads players.
    /// Counts are saved as "id:count" strings (the same form the server's snapshot sends).
    /// </summary>
    public static class JeepneyPass
    {
        public const int AdsNeeded = 3;

        public static bool Premium(JeepneyLivery j) => j != null && j.Premium;

        public static int Watched(SaveData d, string id)
        {
            if (d?.jeepAds == null || string.IsNullOrEmpty(id)) return 0;
            foreach (var e in d.jeepAds)
                if (Parse(e, out var k, out int n) && k == id) return n;
            return 0;
        }

        /// <summary>Ads still to watch for this jeepney (0 once it is unlocked).</summary>
        public static int AdsLeft(SaveData d, JeepneyLivery j) => !Premium(j) || Unlocked(d, j) ? 0 : Math.Max(0, AdsNeeded - Watched(d, j.Id));

        /// <summary>No Ads, or enough ads watched for it (owned once <see cref="Sync"/> has run).</summary>
        public static bool Unlocked(SaveData d, JeepneyLivery j) =>
            d != null && j != null && (!j.Premium || d.Owns(j.Id) || d.adFree || Watched(d, j.Id) >= AdsNeeded);

        /// <summary>Counts one finished ad for the jeepney on this phone. Returns true when that unlocked it.</summary>
        public static bool AddLocal(SaveData d, JeepneyLivery j)
        {
            if (d == null || !Premium(j)) return false;
            bool before = Unlocked(d, j);
            Set(d, j.Id, Math.Min(AdsNeeded, Watched(d, j.Id) + 1));
            Sync(d);
            return !before && d.Owns(j.Id);
        }

        /// <summary>Puts every premium jeepney the player has a pass for (No Ads or enough ads) in the owned list.</summary>
        public static void Sync(SaveData d)
        {
            if (d == null) return;
            d.ownedJeepneys ??= new List<string>();
            foreach (var j in JeepneyCatalog.All)
                if (j.Premium && !d.ownedJeepneys.Contains(j.Id) && (d.adFree || Watched(d, j.Id) >= AdsNeeded))
                    d.ownedJeepneys.Add(j.Id);
        }

        /// <summary>Merges the server's counts in: a count never goes down; unknown ids are dropped.</summary>
        public static void Merge(SaveData d, string[] server)
        {
            if (d == null) return;
            if (server != null)
                foreach (var e in server)
                    if (Parse(e, out var id, out int n) && JeepneyCatalog.Exists(id) && JeepneyCatalog.Get(id).Premium && n > Watched(d, id))
                        Set(d, id, n);
            Sync(d);
        }

        /// <summary>Cleans saved counts: known premium ids only, one entry each, 0..AdsNeeded.</summary>
        public static void Normalize(SaveData d)
        {
            if (d == null) return;
            var clean = new List<string>();
            var seen = new HashSet<string>();
            if (d.jeepAds != null)
                foreach (var e in d.jeepAds)
                {
                    if (!Parse(e, out var id, out int n) || !JeepneyCatalog.Exists(id) || !JeepneyCatalog.Get(id).Premium || !seen.Add(id)) continue;
                    if (n > 0) clean.Add(id + ":" + n);
                }
            d.jeepAds = clean;
            Sync(d);
        }

        private static void Set(SaveData d, string id, int n)
        {
            d.jeepAds ??= new List<string>();
            d.jeepAds.RemoveAll(e => Parse(e, out var k, out _) && k == id);
            d.jeepAds.Add(id + ":" + Math.Max(0, Math.Min(AdsNeeded, n)));
        }

        private static bool Parse(string e, out string id, out int n)
        {
            id = null; n = 0;
            if (string.IsNullOrEmpty(e)) return false;
            int c = e.LastIndexOf(':');
            if (c <= 0 || !int.TryParse(e.Substring(c + 1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out n)) return false;
            id = e.Substring(0, c);
            n = Math.Max(0, Math.Min(AdsNeeded, n));
            return true;
        }
    }
}

using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// The newer routes (Intramuros &amp; Binondo, Ilocos, Quiapo &amp; Divisoria, Bicol) are premium:
    /// besides the best-distance requirement every route has, each needs either "No Ads" or
    /// <see cref="AdsNeeded"/> rewarded ads watched for that route. Ads count up and the unlock is
    /// for good (the server keeps the count, so it survives reinstalls and new phones).
    /// Samar-Leyte and Davao City (added after Sa Aming Nayon) are premium the same way.
    /// The original eight routes and Sa Aming Nayon stay free.
    /// </summary>
    public static class RoutePass
    {
        public const int AdsNeeded = 3;

        /// <summary>Premium routes: the four after the original eight (Intramuros .. Bicol). The server checks the same range.</summary>
        public const int PremiumFrom = Environments.DailyRoutes, PremiumTo = (int)EnvironmentKind.Bicol;
        /// <summary>Later premium routes (Samar-Leyte, Davao City): env 13..14, checked the same way by the server.</summary>
        public const int LaterPremiumFrom = (int)EnvironmentKind.SamarLeyte, LaterPremiumTo = (int)EnvironmentKind.Davao;
        public static bool Premium(EnvironmentKind env) =>
            ((int)env >= PremiumFrom && (int)env <= PremiumTo) || ((int)env >= LaterPremiumFrom && (int)env <= LaterPremiumTo);

        public static int Watched(SaveData d, EnvironmentKind env)
        {
            int i = (int)env;
            return d?.routeAds != null && i >= 0 && i < d.routeAds.Length ? d.routeAds[i] : 0;
        }

        /// <summary>The pass part only (No Ads, or enough ads). Free routes always have it.</summary>
        public static bool HasPass(SaveData d, EnvironmentKind env) =>
            DevUnlock.All || !Premium(env) || (d != null && (d.adFree || Watched(d, env) >= AdsNeeded));

        /// <summary>Can this route be driven now: its distance reached AND (free route, No Ads or enough ads).</summary>
        public static bool Playable(SaveData d, EnvironmentKind env) =>
            d != null && (DevUnlock.All || Environments.IsUnlocked(env, d.bestDistance)) && HasPass(d, env);

        /// <summary>Ads still to watch (0 with No Ads or on a free route).</summary>
        public static int AdsLeft(SaveData d, EnvironmentKind env) => HasPass(d, env) ? 0 : Math.Max(0, AdsNeeded - Watched(d, env));

        /// <summary>Counts one finished ad (offline / development; online the server's count is applied instead).</summary>
        public static void AddLocal(SaveData d, EnvironmentKind env)
        {
            if (d == null || !Premium(env)) return;
            Resize(d);
            d.routeAds[(int)env] = Math.Min(AdsNeeded, d.routeAds[(int)env] + 1);
        }

        public static void Resize(SaveData d)
        {
            if (d.routeAds == null) d.routeAds = new int[Environments.All.Length];
            if (d.routeAds.Length != Environments.All.Length) Array.Resize(ref d.routeAds, Environments.All.Length);
            for (int i = 0; i < d.routeAds.Length; i++) d.routeAds[i] = Math.Max(0, Math.Min(AdsNeeded, d.routeAds[i]));
        }

        /// <summary>Merges the server's counts (per route) in: a count never goes down.</summary>
        public static void Merge(SaveData d, int[] server)
        {
            if (d == null || server == null) return;
            Resize(d);
            for (int i = 0; i < server.Length && i < d.routeAds.Length; i++) d.routeAds[i] = Math.Max(d.routeAds[i], Math.Max(0, Math.Min(AdsNeeded, server[i])));
        }
    }
}

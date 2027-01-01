namespace JeepneyRush.Logic
{
    /// <summary>
    /// Test switch: while on, every route and every jeepney can be driven. Nothing is written to the
    /// save or sent to the server (the owned list, the route passes and the best distance stay as
    /// they are). OFF in every build and in the Editor (Bootstrap), so premium routes and jeepneys
    /// are locked exactly as on Google Play; only the unit tests turn it on.
    /// </summary>
    public static class DevUnlock
    {
        public static bool All;
    }
}

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Development builds (and the editor): every route and every jeepney can be driven, for testing.
    /// Nothing is written to the save or sent to the server: the owned list, the route passes and
    /// the best distance stay as they are, so a release build (where this is always off) shows the
    /// player's real progress. Set once at start-up by Bootstrap (Debug.isDebugBuild).
    /// </summary>
    public static class DevUnlock
    {
        public static bool All;
    }
}

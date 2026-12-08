using System.Collections;
using JeepneyRush.Logic;
using UnityEngine;
#if JR_PLAY_REVIEW && UNITY_ANDROID && !UNITY_EDITOR
using Google.Play.Review;
#endif

namespace JeepneyRush
{
    /// <summary>
    /// Asking for a Play Store review (Logic/ReviewPolicy): only at happy moments (new best, beat a ghost,
    /// new career star), at most once every 30 days, never in the session after the app crashed.
    /// With the scripting define JR_PLAY_REVIEW (Google's "Play In-App Review" plugin, com.google.play.review,
    /// see docs/APP_UPDATES.md) Google's own review card shows inside the game; without it a small
    /// "rate us" card opens the Play Store page. Settings ▸ RATE always opens the store page.
    /// </summary>
    public static class ReviewPrompt
    {
        private const string RunningKey = "jr_app_running";
        private static bool _crashedLastSession, _started;

        /// <summary>Called once at start-up: was the previous session left without a clean pause (a crash)?</summary>
        public static void OnAppStart()
        {
            if (_started) return;
            _started = true;
            _crashedLastSession = PlayerPrefs.GetInt(RunningKey, 0) == 1;
            MarkRunning(true);
        }

        /// <summary>Paused / closed cleanly (Android may kill a paused app: that is not a crash).</summary>
        public static void MarkRunning(bool running)
        {
            PlayerPrefs.SetInt(RunningKey, running ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static int Today => LoginStreak.DayNumber(PhilippineTime.Now);

        /// <summary>After a run: asks if this was a happy moment and the rules allow it.</summary>
        public static void MaybeAsk(bool happyMoment)
        {
            var d = Services.Save?.Data;
            if (d == null || !ReviewPolicy.ShouldAsk(happyMoment, d.runs, Today, d.reviewAskDay, _crashedLastSession)) return;
            d.reviewAskDay = Today;
            Services.Save.Save();
#if JR_PLAY_REVIEW && UNITY_ANDROID && !UNITY_EDITOR
            Services.Game.StartCoroutine(PlayFlow());
#else
            Services.UI?.ShowRateCard();
#endif
        }

        /// <summary>Settings ▸ RATE: the Play Store page.</summary>
        public static void OpenStore() => UpdateChecker.OpenStore();

#if JR_PLAY_REVIEW && UNITY_ANDROID && !UNITY_EDITOR
        private static ReviewManager _mgr;

        private static IEnumerator PlayFlow()
        {
            yield return new WaitForSecondsRealtime(1.2f); // let the results screen settle
            _mgr ??= new ReviewManager();
            var req = _mgr.RequestReviewFlow();
            yield return req;
            if (req.Error != ReviewErrorCode.NoError) { Debug.Log("[Review] request: " + req.Error); Services.UI?.ShowRateCard(); yield break; }
            var launch = _mgr.LaunchReviewFlow(req.GetResult());
            yield return launch;
            if (launch.Error != ReviewErrorCode.NoError) Debug.Log("[Review] launch: " + launch.Error);
        }
#else
        private static IEnumerator PlayFlow() { yield break; }
#endif
    }
}

#if JR_LEVELPLAY
using System;
using System.Threading;
using System.Threading.Tasks;
using JeepneyRush.Logic;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Unity Ads through Unity LevelPlay ("Ads Mediation" package, com.unity.services.levelplay).
    /// Compiled only with the scripting define JR_LEVELPLAY and used when MonetizationConfig ▸ Ad Network
    /// is LevelPlay (see docs/MONETIZATION_SETUP.md). Rewarded ads send "jr=kind:ref:nonce:userId" as a
    /// LevelPlay server parameter, so the levelplay-ssv Edge Function can record the reward the game
    /// then claims – exactly like AdMob's server-side verification.
    /// Callbacks are only subscribed with discarded arguments, so small differences between LevelPlay
    /// SDK versions in the event argument types don't matter.
    /// </summary>
    public sealed class LevelPlayProvider : IAdsProvider
    {
        private const string ServerParamsKey = "LevelPlay_Rewarded_Server_Params";

        private MonetizationConfig _cfg;
        private SynchronizationContext _main;
        private LevelPlayBannerAd _banner;
        private LevelPlayInterstitialAd _inter;
        private LevelPlayRewardedAd _rewarded;
        private bool _ready, _bannerVisible, _bannerLoaded, _showing;
        private int _interFails, _rewardedFails, _bannerFails;
        private Action _onDisplayed, _onRewarded, _onClosed;

        public string Name => "LevelPlay";

        private static int RetrySeconds(int fails) => Math.Min(300, 30 * (1 << Math.Min(4, Math.Max(0, fails - 1))));

        private static async void Later(float seconds, Action again)
        {
            await Task.Delay((int)(seconds * 1000));
            again();
        }

        /// <summary>LevelPlay may call back on another thread: everything runs on Unity's main thread.</summary>
        private void Main(Action a)
        {
            if (_main != null && SynchronizationContext.Current != _main) _main.Post(_ => a(), null);
            else a();
        }

        public void Init(MonetizationConfig cfg, Action ready)
        {
            _cfg = cfg;
            _main = SynchronizationContext.Current;
            if (string.IsNullOrWhiteSpace(cfg.levelPlayAppKey)) { Debug.LogWarning("[Ads] LevelPlay app key is empty (MonetizationConfig)"); return; }
            _whenReady = ready;
            if (!_subscribed) Subscribe();
            StartInit();
        }

        private bool _subscribed;
        private Action _whenReady;

        private void StartInit()
        {
            string user = Services.Online != null ? Services.Online.UserId : null;
            LevelPlay.Init(_cfg.levelPlayAppKey.Trim(), string.IsNullOrEmpty(user) ? null : user);
        }

        private void Subscribe()
        {
            _subscribed = true;
            LevelPlay.OnInitSuccess += _ => Main(() =>
            {
                if (_ready) return;
                _ready = true;
                CreateAds();
                _whenReady?.Invoke();
            });
            LevelPlay.OnInitFailed += e => Main(() =>
            {
                Debug.LogWarning("[Ads] LevelPlay init failed: " + e);
                Later(60, StartInit); // no network yet: try again in a minute
            });
        }

        private void CreateAds()
        {
            if (_rewarded != null) return;
            _inter = new LevelPlayInterstitialAd(_cfg.levelPlayInterstitialId.Trim());
            _inter.OnAdLoaded += _ => Main(() => _interFails = 0);
            _inter.OnAdLoadFailed += e => Main(() =>
            {
                Debug.LogWarning("[Ads] interstitial failed to load: " + e);
                Later(RetrySeconds(++_interFails), () => _inter?.LoadAd());
            });
            _inter.OnAdDisplayed += _ => Main(() => _onDisplayed?.Invoke());
            _inter.OnAdClosed += _ => Main(() => _onClosed?.Invoke());
            _inter.LoadAd();

            _rewarded = new LevelPlayRewardedAd(_cfg.levelPlayRewardedId.Trim());
            _rewarded.OnAdLoaded += _ => Main(() => _rewardedFails = 0);
            _rewarded.OnAdLoadFailed += e => Main(() =>
            {
                Debug.LogWarning("[Ads] rewarded failed to load: " + e);
                Later(RetrySeconds(++_rewardedFails), () => _rewarded?.LoadAd());
            });
            _rewarded.OnAdDisplayed += _ => Main(() => _onDisplayed?.Invoke());
            _rewarded.OnAdRewarded += (_, __) => Main(() => _onRewarded?.Invoke());
            _rewarded.OnAdClosed += _ => Main(() => _onClosed?.Invoke());
            _rewarded.LoadAd();
            if (_bannerVisible) SetBanner(true);
        }

        // ---------------------------------------------------------------- banner
        public void SetBanner(bool visible)
        {
            _bannerVisible = visible;
            if (!_ready) return;
            if (visible)
            {
                if (_banner == null)
                {
                    _banner = new LevelPlayBannerAd(_cfg.levelPlayBannerId.Trim());
                    _banner.OnAdLoaded += _ => Main(() =>
                    {
                        _bannerFails = 0;
                        _bannerLoaded = true;
                        if (_bannerVisible) _banner?.ShowAd(); else _banner?.HideAd();
                    });
                    _banner.OnAdLoadFailed += e => Main(() =>
                    {
                        Debug.LogWarning("[Ads] banner failed to load: " + e);
                        var failed = _banner;
                        _banner = null;
                        _bannerLoaded = false;
                        failed?.DestroyAd();
                        Later(RetrySeconds(++_bannerFails), () => { if (_banner == null && _bannerVisible) SetBanner(true); });
                    });
                    _banner.LoadAd();
                }
                else if (_bannerLoaded) _banner.ShowAd();
            }
            else if (_banner != null) _banner.HideAd();
        }

        public bool BannerShowing => _ready && _bannerVisible && _bannerLoaded && _banner != null && !_showing;

        // ---------------------------------------------------------------- interstitial
        public bool InterstitialReady => _ready && !_showing && _inter != null && _inter.IsAdReady();

        public void ShowInterstitial(Action closed)
        {
            if (!InterstitialReady) { closed?.Invoke(); return; }
            ShowFullScreen(_inter, null, (shown, _) => closed?.Invoke());
        }

        // ---------------------------------------------------------------- rewarded
        public bool RewardedReady => _ready && !_showing && _rewarded != null && _rewarded.IsAdReady();

        public void ShowRewarded(string userId, string customData, Action<bool> earned)
        {
            if (!RewardedReady) { earned?.Invoke(false); return; }
            // the levelplay-ssv function reads this as custom_jr (kind, claim id and the player)
            LevelPlay.SetMetaData(ServerParamsKey, AdPolicy.LevelPlayParam(customData, userId));
            ShowFullScreen(null, _rewarded, (shown, got) =>
            {
                LevelPlay.SetMetaData(ServerParamsKey, ""); // no parameters left over for the next ad
                earned?.Invoke(shown && got);
            });
        }

        /// <summary>
        /// Shows an interstitial or rewarded ad and reports once: (shown, rewarded). If the ad doesn't
        /// open within a few seconds (display failed), it reports "not shown" so the game never waits forever.
        /// </summary>
        private void ShowFullScreen(LevelPlayInterstitialAd inter, LevelPlayRewardedAd rew, Action<bool, bool> done)
        {
            _showing = true;
            bool displayed = false, got = false, finished = false;
            void Finish(bool shown)
            {
                if (finished) return;
                finished = true;
                _showing = false;
                _onDisplayed = _onRewarded = _onClosed = null;
                if (inter != null) inter.LoadAd(); else rew.LoadAd(); // the next one
                if (_bannerVisible && _bannerLoaded) _banner?.ShowAd();
                done(shown, got);
            }
            // the ad objects are reused: their events (subscribed once) call the current show's handlers
            _onDisplayed = () => displayed = true;
            _onRewarded = () => got = true;
            _onClosed = () => Finish(true);
            _banner?.HideAd();
            Later(10f, () => { if (!displayed) { Debug.LogWarning("[Ads] full-screen ad did not open"); Finish(false); } });
            if (inter != null) inter.ShowAd(); else rew.ShowAd();
        }
    }
}
#endif

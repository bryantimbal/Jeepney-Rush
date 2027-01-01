using System.Collections;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JeepneyRush
{
    /// <summary>
    /// Creates the persistent managers exactly once (even when Play is pressed in the
    /// MainMenu or Gameplay scene in the editor) and runs the splash/loading sequence
    /// in the Bootstrap scene.
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        private static GameObject _systems;
        private static bool _servicesStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _systems = null; _servicesStarted = false; } // fast enter-play-mode support

        /// <summary>
        /// Starts sign-in, ads and the store exactly once. Normally called at the end of the splash;
        /// also called when Play is pressed directly in the MainMenu or Gameplay scene (no splash),
        /// so the shop and online features work however the game was started.
        /// </summary>
        public static void StartServices()
        {
            if (_servicesStarted) return;
            _servicesStarted = true;
            try { Services.Online?.Connect(); } catch (System.Exception e) { Debug.LogException(e); }
            try { Services.Store?.Init(); } catch (System.Exception e) { Debug.LogException(e); }
            try { Services.Ads?.Init(); } catch (System.Exception e) { Debug.LogException(e); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateSystems()
        {
            if (_systems != null) return;
            Application.targetFrameRate = 60;
            // release builds: only warnings and errors reach the log (formatting every Debug.Log costs time on phones)
            if (!Debug.isDebugBuild && !Application.isEditor) Debug.unityLogger.filterLogType = LogType.Warning;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.Portrait;

            // development builds: every route and jeepney open for testing (never saved or sent to the server)
            Logic.DevUnlock.All = Debug.isDebugBuild || Application.isEditor;
            if (Logic.DevUnlock.All) Debug.Log("[Dev] development build: all routes and jeepneys unlocked");

            _systems = new GameObject("[Systems]");
            DontDestroyOnLoad(_systems);
            Services.Save = _systems.AddComponent<SaveManager>();
            Services.Save.Load();
            ReviewPrompt.OnAppStart();
            GraphicsQuality.ApplyFrameRate(); // battery saver: 30 FPS
            ScreenOrientationControl.Apply((Logic.OrientationMode)Services.Save.Data.orientation);
            Services.Pools = _systems.AddComponent<PoolManager>();
            Services.Scenes = _systems.AddComponent<SceneLoader>();
            Services.Audio = _systems.AddComponent<AudioManager>();
            Services.Game = _systems.AddComponent<GameManager>();
            // OnlineService before UIManager: the UI hooks into it while building its screens
            Services.Online = _systems.AddComponent<OnlineService>();
            Services.Ads = _systems.AddComponent<AdsService>();
            Services.Store = _systems.AddComponent<StoreService>();
            Services.Updates = _systems.AddComponent<UpdateChecker>();
            Services.UI = _systems.AddComponent<UIManager>();
            _systems.AddComponent<Haptics>();
            _systems.AddComponent<NotificationService>();
            _systems.AddComponent<Screenshots>();
            _systems.AddComponent<BackButtonListener>();
            _systems.AddComponent<ServicesWatchdog>();
            GraphicsQuality.Apply(Services.Save.Data.graphicsQuality);
        }

        /// <summary>
        /// If Play is pressed in a scene that is not part of the game (e.g. the template's
        /// SampleScene), run the normal splash → main menu flow anyway.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartFromAnyScene()
        {
            if (FindAnyObjectByType<Bootstrap>() != null) return;
            if (FindAnyObjectByType<GameplaySession>() != null || FindAnyObjectByType<MainMenuController>() != null)
            {
                StartServices(); // started without the splash: still bring up online, ads and store
                return;
            }
            Debug.Log("[Jeepney Rush] No game scene open – starting the normal flow. (Tip: open Assets/JeepneyRush/Scenes/Bootstrap.unity.)");
            _systems.AddComponent<Bootstrap>();
        }

        private IEnumerator Start()
        {
            // try/finally: sign-in, ads and the store start even if a splash step throws (that used to
            // skip them, and ads then only came up once the Shop was opened)
            try
            {
                yield return Safe(Splash());
                // whatever happened above, end on the home screen
                if (Services.Game != null && Services.Game.State != GameState.MainMenu)
                {
                    if (SceneManager.GetActiveScene().name == SceneLoader.MainMenuScene) Services.Game.SetState(GameState.MainMenu);
                    else if (Services.Scenes != null && !Services.Scenes.IsLoading)
                    {
                        Services.Scenes.Load(SceneLoader.MainMenuScene, null, () => Services.Game.SetState(GameState.MainMenu));
                    }
                }
            }
            finally { StartServices(); }
        }

        /// <summary>Runs a coroutine (and the coroutines it waits on) step by step; an error is logged and ends it, never the caller.</summary>
        private static IEnumerator Safe(IEnumerator e)
        {
            while (true)
            {
                object cur;
                try { if (!e.MoveNext()) yield break; cur = e.Current; }
                catch (System.Exception ex) { Debug.LogException(ex); yield break; }
                if (cur is IEnumerator nested) yield return Safe(nested);
                else yield return cur;
            }
        }

        private IEnumerator Splash()
        {
            var ui = Services.UI;
            ui.ShowSplash();
            yield return null;
            ui.SetSplashProgress(0.05f, "Starting engine…");
            yield return null;

            // Generate audio (synthesised in code) a piece per frame so the bar animates.
            ui.SetSplashProgress(0.15f, "Tuning the horn…");
            yield return Services.Audio.LoadRoutine((p) => ui.SetSplashProgress(0.15f + p * 0.35f, "Tuning the horn…"));

            ui.SetSplashProgress(0.5f, "Painting the jeepney…");
            yield return null;
            ModelLibrary.Jeepney(JeepneyCatalog.Get(Services.Save.Data.selectedJeepney).Id);
            ui.SetSplashProgress(0.6f, "Calling the traffic…");
            yield return null;
            ModelLibrary.WarmUpTraffic(true); // + the farm trucks (Sa Aming Nayon)
            ui.SetSplashProgress(0.75f, "Building Manila streets…");
            yield return null;
            ModelLibrary.WarmUpScenery((EnvironmentKind)Services.Save.Data.selectedEnvironment);
            ui.SetSplashProgress(0.85f, "Opening the terminal…");
            yield return null;

            bool done = false;
            Services.Scenes.Load(SceneLoader.MainMenuScene, p => ui.SetSplashProgress(0.85f + p * 0.15f, "Opening the terminal…"), () => done = true);
            while (!done && Services.Scenes.IsLoading) yield return null;
            ui.SetSplashProgress(1f, "Ready!");
            // keep the studio logo up long enough to be seen, and let the bar visibly reach 100 %
            while ((ui.SplashSeconds < 2.4f || !ui.SplashBarFull) && ui.SplashSeconds < 8f) yield return null;
            yield return ui.FadeOutSplash();
            if (SceneManager.GetActiveScene().name == SceneLoader.MainMenuScene) Services.Game.SetState(GameState.MainMenu);
            // Phase 3/4: sign-in, ads and the store start right after (Start's finally): never blocking
            // the menu and never skipped. Each one is isolated from the others.
        }
    }

    /// <summary>Last safety net: if startup never brought up sign-in, ads and the store, start them after 15 s.</summary>
    public sealed class ServicesWatchdog : MonoBehaviour
    {
        private void Update()
        {
            if (Time.realtimeSinceStartup < 15f) return;
            Bootstrap.StartServices(); // does nothing if they already started
            enabled = false;
        }
    }

    /// <summary>Polls the Android back button / Escape key.</summary>
    public sealed class BackButtonListener : MonoBehaviour
    {
        private void Update()
        {
            if (InputCompat.BackPressedThisFrame()) Services.Game?.HandleBack();
        }
    }
}

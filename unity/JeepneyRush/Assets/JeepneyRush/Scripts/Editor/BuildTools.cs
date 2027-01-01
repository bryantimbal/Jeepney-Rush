using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JeepneyRush.EditorTools
{
    /// <summary>
    /// Android builds from the menu or the command line:
    ///   Unity -batchmode -quit -projectPath unity/JeepneyRush -executeMethod JeepneyRush.EditorTools.BuildTools.BuildApk
    ///   Unity -batchmode -quit -projectPath unity/JeepneyRush -executeMethod JeepneyRush.EditorTools.BuildTools.BuildAab
    /// Release signing: set the keystore in Project Settings ▸ Player ▸ Publishing Settings, or pass
    /// environment variables JR_KEYSTORE, JR_KEYSTORE_PASS, JR_KEY_ALIAS, JR_KEY_PASS (never commit them).
    /// </summary>
    public static class BuildTools
    {
        private static string[] EnabledScenes() => EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        /// <summary>A test APK built like the Play release (no development build, everything locked as on Google Play).</summary>
        [MenuItem("Jeepney Rush/Build/Android APK (test install)", priority = 20)]
        public static void BuildApk() => Build(false, false);

        [MenuItem("Jeepney Rush/Build/Android AAB (release, Google Play)", priority = 21)]
        public static void BuildAab() => Build(true, false);

        private static void Build(bool aab, bool development)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                // the editor running this has no Android Build Support module (e.g. a newly installed or
                // updated editor version): Unity would only say "build target was unsupported"
                const string msg = "This Unity editor has no Android Build Support. In Unity Hub ▸ Installs ▸ this editor (" + "{0}" + ") ▸ Add Modules, " +
                                   "tick Android Build Support (with OpenJDK and Android SDK & NDK Tools), install, restart Unity, then build again.";
                Debug.LogError("[Jeepney Rush] " + string.Format(msg, Application.unityVersion));
                if (Application.isBatchMode) EditorApplication.Exit(3);
                else EditorUtility.DisplayDialog("Android Build Support missing", string.Format(msg, Application.unityVersion), "OK");
                return;
            }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android); // build from the Android platform
            if (EnabledScenes().Length == 0) ProjectSetup.CreateScenes();
            ApplySigningFromEnvironment();
            AppIcons.Apply(); // also for development builds, so test installs show the real icon
            EditorUserBuildSettings.development = development;
            // the Play upload runs the full preflight; a test APK gets the same release player settings
            // (IL2CPP, ARM64, not a development build) without the upload checks (version code, ad ids)
            if (!aab) ReleaseTools.ApplyReleaseSettings();
            if (aab && !development && !ReleaseTools.PreflightForBuild())
            {
                if (Application.isBatchMode) EditorApplication.Exit(2);
                else EditorUtility.DisplayDialog("Release build stopped", "The preflight found errors – see the Console (Jeepney Rush ▸ Release ▸ Run Preflight Check).", "OK");
                return;
            }
            EditorUserBuildSettings.buildAppBundle = aab;
            Directory.CreateDirectory("Builds");
            string version = PlayerSettings.bundleVersion;
            string path = $"Builds/JeepneyRush-{version}{(development ? "-dev" : "")}.{(aab ? "aab" : "apk")}";
            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenes(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            Debug.Log($"[Jeepney Rush] Build {s.result}: {path} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, {s.totalTime})");
            if (!development && s.result == BuildResult.Succeeded)
                Debug.Log($"[Jeepney Rush] Upload {path} (and the symbols .zip next to it) to Play Console. After uploading, run Jeepney Rush ▸ Release ▸ Mark Current Version As Uploaded.");
            if (s.result != BuildResult.Succeeded) LogBuildErrors(report);
            if (Application.isBatchMode && s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>
        /// A failed or cancelled build: repeat its errors at the very end of the Console (the first one is usually
        /// the cause; the rest follow from it), with a hint for the common Android causes.
        /// </summary>
        private static void LogBuildErrors(UnityEditor.Build.Reporting.BuildReport report)
        {
            int n = 0;
            foreach (var step in report.steps)
                foreach (var m in step.messages)
                {
                    if (m.type != LogType.Error && m.type != LogType.Exception) continue;
                    if (++n > 5) break;
                    Debug.LogError($"[Jeepney Rush] Build error {n} (step: {step.name}):\n{m.content}");
                }
            if (report.summary.result == BuildResult.Cancelled)
                Debug.LogWarning("[Jeepney Rush] The build was CANCELLED. If you didn't press Cancel: keep Unity in the foreground while it builds, " +
                    "close Android Studio / other Gradle builds, check there are several GB free on drive C:, then build again. " +
                    "If it stops at the same step, send the 'Build error 1' message above.");
        }

        private static void ApplySigningFromEnvironment()
        {
            string ks = Environment.GetEnvironmentVariable("JR_KEYSTORE");
            if (string.IsNullOrEmpty(ks)) return;
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks;
            PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("JR_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("JR_KEY_ALIAS");
            PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("JR_KEY_PASS");
        }
    }
}

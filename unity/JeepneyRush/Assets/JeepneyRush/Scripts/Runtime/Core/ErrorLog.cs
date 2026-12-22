using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace JeepneyRush
{
    /// <summary>
    /// Keeps the game's errors on the device so a problem seen on a phone can be traced to the
    /// exact file and line: every exception / error is recorded once with its stack trace and a
    /// repeat count (the same error every frame is one entry, not thousands), the newest 40 are
    /// kept in a small file across restarts, and Settings → COPY ERROR REPORT puts them on the
    /// clipboard. Logging never throws and costs nothing while there are no errors.
    /// </summary>
    public static class ErrorLog
    {
        private const int MaxEntries = 40, MaxStackChars = 1800;
        private sealed class Entry { public string Key, Text; public int Count; public string First, Last; }

        private static readonly object Gate = new object();
        private static readonly List<Entry> Entries = new List<Entry>();
        private static bool _dirty, _loaded;
        private static string _path;

        /// <summary>Errors recorded since the log was last cleared (each distinct error counts once).</summary>
        public static int Count { get { lock (Gate) return Entries.Count; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            try
            {
                _path = Path.Combine(Application.persistentDataPath, "jr_errors.txt");
                Load();
                Application.logMessageReceivedThreaded -= OnLog;
                Application.logMessageReceivedThreaded += OnLog;
                var go = new GameObject("JR_ErrorLog") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                go.AddComponent<Flusher>();
            }
            catch { /* never let diagnostics break the game */ }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            try
            {
                message = message ?? "";
                stack = stack ?? "";
                if (stack.Length > MaxStackChars) stack = stack.Substring(0, MaxStackChars) + "…";
                string firstFrame = stack.Split('\n')[0];
                string key = message + "|" + firstFrame;
                string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                lock (Gate)
                {
                    var e = Entries.Find(x => x.Key == key);
                    if (e != null) { e.Count++; e.Last = now; }
                    else
                    {
                        Entries.Add(new Entry { Key = key, Text = $"[{type}] {message}\n{stack}".TrimEnd(), Count = 1, First = now, Last = now });
                        if (Entries.Count > MaxEntries) Entries.RemoveAt(0);
                    }
                    _dirty = true;
                }
            }
            catch { }
        }

        /// <summary>The report: device, build and every recorded error with its stack trace.</summary>
        public static string Report()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"JEEPNEY RUSH error report · v{Application.version} · {(Debug.isDebugBuild ? "development" : "release")} build");
            sb.AppendLine($"{SystemInfo.deviceModel} · {SystemInfo.operatingSystem} · {SystemInfo.systemMemorySize} MB RAM · {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceType}");
            lock (Gate)
            {
                if (Entries.Count == 0) sb.AppendLine("No errors recorded.");
                for (int i = Entries.Count - 1; i >= 0; i--)
                {
                    var e = Entries[i];
                    sb.AppendLine();
                    sb.AppendLine($"x{e.Count} · first {e.First} · last {e.Last}");
                    sb.AppendLine(e.Text);
                }
            }
            return sb.ToString();
        }

        public static void Clear()
        {
            lock (Gate) { Entries.Clear(); _dirty = true; }
            Save();
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            if (!File.Exists(_path)) return;
            var parts = File.ReadAllText(_path).Split(new[] { "\n\u241E\n" }, StringSplitOptions.RemoveEmptyEntries);
            lock (Gate)
                foreach (var p in parts)
                {
                    var lines = p.Split(new[] { '\n' }, 2);
                    if (lines.Length < 2) continue;
                    var head = lines[0].Split('\u241F');
                    if (head.Length < 3 || !int.TryParse(head[0], out int n)) continue;
                    string text = lines[1];
                    Entries.Add(new Entry { Key = text, Text = text, Count = n, First = head[1], Last = head[2] });
                }
        }

        private static void Save()
        {
            try
            {
                if (string.IsNullOrEmpty(_path)) return;
                var sb = new StringBuilder();
                lock (Gate)
                {
                    _dirty = false;
                    foreach (var e in Entries) sb.Append(e.Count).Append('\u241F').Append(e.First).Append('\u241F').Append(e.Last).Append('\n').Append(e.Text).Append("\n\u241E\n");
                }
                File.WriteAllText(_path, sb.ToString());
            }
            catch { }
        }

        /// <summary>Writes new errors to disk every few seconds and when the app goes to the background.</summary>
        private sealed class Flusher : MonoBehaviour
        {
            private float _t;
            private void Update()
            {
                _t += Time.unscaledDeltaTime;
                if (_t < 3f) return;
                _t = 0;
                bool dirty; lock (Gate) dirty = _dirty;
                if (dirty) Save();
            }
            private void OnApplicationPause(bool paused) { if (paused) Save(); }
            private void OnApplicationQuit() => Save();
        }
    }
}

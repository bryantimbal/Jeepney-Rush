using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Accessibility and display options (Settings ▸ ACCESSIBILITY &amp; DISPLAY): colour-blind mode,
    /// larger text, bigger menu buttons, reduce motion, battery saver (30 FPS) and the menu theme
    /// (System / Light / Dark). Steering controls are never touched.
    /// Text, button and theme changes are applied by walking a screen's elements when it opens,
    /// remembering each element's original look so switching an option off restores it.
    /// </summary>
    public sealed partial class UIManager
    {
        /// <summary>Reduce motion: no camera shake, flashes, pop-in or pulsing.</summary>
        public static bool ReduceMotion => Services.Save != null && Services.Save.Data.reduceMotion;
        public static bool ColourBlind => Services.Save != null && Services.Save.Data.colourBlind;
        public static bool DarkTheme => Services.Save != null && Accessibility.Dark((ThemeMode)Services.Save.Data.theme, SystemTheme.IsDark);

        private VisualElement _access;

        private void BuildAccess()
        {
            _access = ModalShell("access", "ACCESSIBILITY", out var card);
            var d = (System.Func<SaveData>)(() => Services.Save.Data);
            card.Add(Toggle("Colour-blind mode", () => d().colourBlind, v => d().colourBlind = v));
            card.Add(Note("SAKAY = orange square · BABA = blue diamond · marks on messages"));
            card.Add(Toggle("Larger text", () => d().largeText, v => { d().largeText = v; RefreshAccessAll(); }));
            card.Add(Toggle("Bigger menu buttons", () => d().bigButtons, v => { d().bigButtons = v; RefreshAccessAll(); }));
            card.Add(Toggle("Reduce motion", () => d().reduceMotion, v => d().reduceMotion = v));
            card.Add(Note("No camera shake, screen flashes or bouncing"));
            card.Add(Toggle("Battery saver (30 FPS)", () => d().batterySaver, v => { d().batterySaver = v; GraphicsQuality.ApplyFrameRate(); }));
            card.Add(Segmented("Theme (menus)", new[] { "System", "Light", "Dark" }, () => d().theme, i => { d().theme = i; RefreshAccessAll(); }));
            card.Add(UiKit.Button("BACK", CloseModal, Color.white, UiKit.Ink, 46, 120));
        }

        private static Label Note(string text)
        {
            var l = UiKit.Text(text, 28, UiKit.Grey, false);
            l.style.unityTextAlign = TextAnchor.MiddleLeft;
            l.style.marginTop = -6;
            l.style.marginBottom = 14;
            return l;
        }

        private void OpenAccess()
        {
            SyncToggles();
            OpenModal(_access);
        }

        // ------------------------------------------------------------ applying text / button / theme
        private struct Orig
        {
            public float Font, Height;
            public bool HasFont, HasHeight;
            public StyleColor Bg, Fg;             // the screen's own colours (what light mode shows)
            public StyleColor AppliedBg, AppliedFg; // what our last pass left on the element
            public int Version;
        }

        private readonly Dictionary<VisualElement, Orig> _orig = new Dictionary<VisualElement, Orig>();
        private int _accessVersion = 1;
        private IVisualElementScheduledItem _accessTick;

        private static readonly Color DarkSurface = UiKit.Hex("#2A2140");
        private static readonly Color DarkRow = UiKit.Hex("#3A3054");
        private static readonly Color LightInk = UiKit.Hex("#F4EEDD");

        private static bool AnyAccessLook
        {
            get
            {
                var d = Services.Save?.Data;
                return d != null && (d.largeText || d.bigButtons || DarkTheme);
            }
        }

        /// <summary>An option changed: re-apply to every screen built so far.</summary>
        private void RefreshAccessAll()
        {
            _accessVersion++;
            SyncToggles(); // switches and tabs repaint their on / off colours first, then everything is themed once
            foreach (var m in _modals) ApplyAccess(m);
            if (_menu != null) ApplyAccess(_menu);
            if (_settings != null) ApplyAccess(_settings);
            if (_access != null) ApplyAccess(_access);
        }

        /// <summary>Applies the options to a screen (called when it opens, then every half second while open: rows load later).</summary>
        private void ApplyAccess(VisualElement screen)
        {
            if (screen == null) return;
            if (_accessTick == null && _root != null)
            {
                _accessTick = _root.schedule.Execute(() => { if (_modals.Count > 0 && AnyAccessLook) ApplyAccess(_modals.Peek()); }).Every(500);
                // a tap may repaint a tab or row in its light colours: re-theme right away, not up to half a second later
                _root.RegisterCallback<ClickEvent>(_ =>
                {
                    if (_modals.Count > 0 && AnyAccessLook) _root.schedule.Execute(() => { if (_modals.Count > 0) ApplyAccess(_modals.Peek()); });
                });
            }
            if (!AnyAccessLook && _orig.Count == 0) return;
            var d = Services.Save.Data;
            Walk(screen, Accessibility.TextScale(d.largeText), Accessibility.ButtonScale(d.bigButtons), DarkTheme && screen != _hud && screen != _menu, false);
        }

        private readonly HashSet<VisualElement> _themeKeep = new HashSet<VisualElement>();
        /// <summary>Class for elements rebuilt often that must keep their colours in the dark theme (stat pips).</summary>
        public const string KeepColours = "jr-keep-colours";

        private void Walk(VisualElement e, float text, float button, bool dark, bool onDark)
        {
            if (e == _hud) return; // the driving HUD (steering!) is never changed
            // paper receipt and the bright loot tiles keep their own colours in the dark theme: their
            // lines are filled in after the screen is themed, so darkening only the paper behind
            // them left dark text on a dark receipt
            if (dark && (_themeKeep.Contains(e) || e.ClassListContains(KeepColours))) dark = false;
            bool known = _orig.TryGetValue(e, out var o);
            if (!known)
            {
                o.HasFont = e.style.fontSize.keyword == StyleKeyword.Undefined && e is TextElement;
                o.Font = o.HasFont ? e.style.fontSize.value.value : 0;
                o.HasHeight = e is Button && e.style.height.keyword == StyleKeyword.Undefined;
                o.Height = o.HasHeight ? e.style.height.value.value : 0;
                o.Bg = e.style.backgroundColor;
                o.Fg = e.style.color;
            }
            else
            {
                // the screen's own code repainted it since our last pass (a pressed tab, a switch, a
                // refreshed row): that is its colour now. Painting the old one back made buttons flicker.
                if (!Same(e.style.backgroundColor, o.AppliedBg)) o.Bg = e.style.backgroundColor;
                if (!Same(e.style.color, o.AppliedFg)) o.Fg = e.style.color;
            }
            if (!known || o.Version != _accessVersion)
            {
                o.Version = _accessVersion;
                if (o.HasFont && o.Font > 0) e.style.fontSize = o.Font * text;
                if (o.HasHeight && o.Height > 0) e.style.height = o.Height * button;
            }
            // theme: light cards / rows become dark, dark ink text on them becomes light
            var bgNow = ThemedBg(o.Bg, dark);
            // what this element sits on decides its text colour
            if (dark && o.Bg.keyword == StyleKeyword.Undefined && o.Bg.value.a > 0.5f) onDark = Lum(o.Bg.value) > 0.8f;
            var fgNow = dark && onDark && o.Fg.keyword == StyleKeyword.Undefined && Lum(o.Fg.value) < 0.25f ? new StyleColor(LightInk) : o.Fg;
            // write only real changes: re-setting a style every half second is wasted work
            if (!Same(e.style.backgroundColor, bgNow)) e.style.backgroundColor = bgNow;
            if (!Same(e.style.color, fgNow)) e.style.color = fgNow;
            o.AppliedBg = e.style.backgroundColor;
            o.AppliedFg = e.style.color;
            _orig[e] = o;
            for (int i = 0; i < e.hierarchy.childCount; i++) Walk(e.hierarchy[i], text, button, dark, onDark);
        }

        /// <summary>The dark-theme background for an element's own colour (light cards and rows turn dark).</summary>
        private static StyleColor ThemedBg(StyleColor orig, bool dark)
        {
            if (!dark || orig.keyword != StyleKeyword.Undefined) return orig;
            var bg = orig.value;
            if (bg.a <= 0.5f || Lum(bg) <= 0.8f) return orig;
            var c = Lum(bg) > 0.97f ? DarkRow : DarkSurface;
            return new StyleColor(new Color(c.r, c.g, c.b, bg.a));
        }

        private static bool Same(StyleColor a, StyleColor b) =>
            a.keyword == b.keyword && (a.keyword != StyleKeyword.Undefined || a.value == b.value);

        private static float Lum(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;

        /// <summary>Colour-blind mode: a check / cross mark in front of good and bad messages.</summary>
        private static VisualElement MarkFor(UIManager.FloatKind kind, Label label)
        {
            if (!ColourBlind || kind != FloatKind.Good && kind != FloatKind.Bad) return label;
            var row = UiKit.Box();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.Center;
            var icon = UiKit.Icon(Accessibility.MarkIcon(kind == FloatKind.Good), 64);
            icon.style.marginRight = 12;
            row.Add(icon);
            row.Add(label);
            return row;
        }
    }

    /// <summary>The phone's light / dark mode (Android night mode).</summary>
    public static class SystemTheme
    {
        private static bool? _dark;
        private static float _checked = -999f;

        public static bool IsDark
        {
            get
            {
                if (_dark.HasValue && Time.unscaledTime - _checked < 5f) return _dark.Value;
                _checked = Time.unscaledTime;
                _dark = Read();
                return _dark.Value;
            }
        }

        private static bool Read()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var res = activity.Call<AndroidJavaObject>("getResources");
                using var cfg = res.Call<AndroidJavaObject>("getConfiguration");
                int mode = cfg.Get<int>("uiMode");
                return (mode & 0x30) == 0x20; // UI_MODE_NIGHT_YES
            }
            catch (System.Exception e) { Debug.LogWarning("[Theme] " + e.Message); return false; }
#else
            return false;
#endif
        }
    }
}

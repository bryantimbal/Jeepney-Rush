using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// The home screen's lively parts: banderitas over the street, a sunburst behind the logo,
    /// the route signboard (tap to change route), the barker calling riders by Philippine time,
    /// the ◀ ▶ jeepney picker, feature cards (Career / Modes / Garage), the round dock, the
    /// login-streak chip and the BALITA news ticker. Reduce motion stops every animation.
    /// </summary>
    public sealed partial class UIManager
    {
        private Label _signboard, _barkerText, _jeepName, _careerSub, _modesSub, _garageSub, _streakText, _ticker;
        private VisualElement _barker, _sunburst, _modesBadge, _streakChip, _tickerClip;
        private int _barkerIndex;
        private List<string> _news;
        private int _newsIndex;
        private float _tickerX;

        // ------------------------------------------------------------------ pieces
        private VisualElement Banderitas()
        {
            var b = UiKit.Icon("ui_banderitas", 100);
            b.scaleMode = ScaleMode.StretchToFill;
            b.style.position = Position.Absolute;
            b.style.left = -20; b.style.right = -20; b.style.top = 0;
            b.style.width = StyleKeyword.Auto;
            b.style.height = 110;
            float t0 = Time.realtimeSinceStartup;
            b.schedule.Execute(() =>
            {
                if (ReduceMotion) { b.style.rotate = new Rotate(0); return; }
                b.style.rotate = new Rotate(0.6f * Mathf.Sin((Time.realtimeSinceStartup - t0) * 1.3f)); // a breeze
            }).Every(50);
            return b;
        }

        /// <summary>The logo on a slowly turning sunburst (the wrapper is what the landscape layout moves).</summary>
        private VisualElement LogoWithSunburst()
        {
            var wrap = UiKit.Box();
            wrap.style.width = 780;
            wrap.style.height = 400;
            wrap.style.alignItems = Align.Center;
            wrap.style.justifyContent = Justify.Center;
            _sunburst = UiKit.Icon("ui_sunburst", 640);
            _sunburst.style.position = Position.Absolute;
            _sunburst.style.opacity = 0.9f;
            wrap.Add(_sunburst);
            var logo = UiKit.Icon("logo", 780);
            logo.style.width = Length.Percent(100);
            logo.style.height = Length.Percent(100);
            wrap.Add(logo);
            float t0 = Time.realtimeSinceStartup;
            _sunburst.schedule.Execute(() =>
            {
                if (ReduceMotion) return;
                _sunburst.style.rotate = new Rotate((Time.realtimeSinceStartup - t0) * 6f);
            }).Every(50);
            return wrap;
        }

        /// <summary>White signboard plate like the one on the jeepney's roof: tap to pick another route.</summary>
        private VisualElement RouteSignboard()
        {
            var plate = new Button(() => { Services.Audio.Click(); OpenRoutes(); });
            plate.AddToClassList(InteractiveClass);
            plate.style.backgroundColor = new Color(0.98f, 0.97f, 0.92f);
            UiKit.Border(plate.style, 6, UiKit.Red, 18);
            plate.style.borderBottomWidth = 10;
            UiKit.Pad(plate.style, 8, 34);
            plate.style.marginTop = -10;
            plate.style.alignItems = Align.Center;
            _signboard = UiKit.Text("QUIAPO · DIVISORIA", 44, UiKit.Ink);
            _signboard.style.whiteSpace = WhiteSpace.NoWrap;
            plate.Add(_signboard);
            var hint = UiKit.Text("TAP PARA PALITAN ANG RUTA", 22, new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.6f), false);
            plate.Add(hint);
            return plate;
        }

        /// <summary>The barker's speech bubble next to the jeepney on the street.</summary>
        private VisualElement BarkerBubble()
        {
            _barker = UiKit.Box();
            _barker.style.position = Position.Absolute;
            _barker.style.left = Length.Percent(6);
            _barker.style.top = Length.Percent(47);
            _barker.style.maxWidth = 420;
            _barker.style.backgroundColor = Color.white;
            UiKit.Border(_barker.style, 5, UiKit.Ink, 30);
            UiKit.Pad(_barker.style, 14, 24);
            _barkerText = UiKit.Text("", 32, UiKit.Ink);
            _barker.Add(_barkerText);
            var tail = UiKit.Box(); // little tail pointing at the jeepney
            tail.style.position = Position.Absolute;
            tail.style.right = -16; tail.style.bottom = 14;
            tail.style.width = tail.style.height = 26;
            tail.style.backgroundColor = Color.white;
            tail.style.rotate = new Rotate(45);
            tail.style.borderRightWidth = tail.style.borderTopWidth = 5;
            tail.style.borderRightColor = tail.style.borderTopColor = UiKit.Ink;
            _barker.Add(tail);
            _barker.schedule.Execute(NextBarkerLine).Every(5200);
            return _barker;
        }

        private void NextBarkerLine()
        {
            if (_barkerText == null || Services.Save == null) return;
            var env = (EnvironmentKind)Services.Save.Data.selectedEnvironment;
            _barkerText.text = HomeScreen.Barker(env, (float)PhilippineTime.Now.TimeOfDay.TotalHours, _barkerIndex++);
            UiKit.PopIn(_barker, 200);
        }

        /// <summary>◀ jeepney name ▶: cycles through the jeepneys you own; the street model changes with it.</summary>
        private VisualElement JeepPicker()
        {
            var row = UiKit.Box();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.justifyContent = Justify.Center;
            row.style.marginBottom = 12;
            Button Arrow(string icon, int step)
            {
                var b = new Button(() => { Services.Audio.Click(); PickJeep(step); });
                b.AddToClassList(InteractiveClass);
                b.style.width = b.style.height = 92;
                b.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.82f);
                UiKit.Border(b.style, 4, new Color(1, 1, 1, 0.35f), 46);
                b.style.alignItems = Align.Center;
                b.style.justifyContent = Justify.Center;
                UiKit.Pad(b.style, 0, 0);
                b.Add(UiKit.Icon(icon, 54));
                return b;
            }
            row.Add(Arrow("ui_arrow_left", -1));
            _jeepName = UiKit.Text("", 36, Color.white, true, 3f);
            _jeepName.style.whiteSpace = WhiteSpace.NoWrap;
            _jeepName.style.minWidth = 420;
            _jeepName.style.marginLeft = _jeepName.style.marginRight = 16;
            row.Add(_jeepName);
            row.Add(Arrow("ui_arrow_right", 1));
            return row;
        }

        private void PickJeep(int step)
        {
            var d = Services.Save.Data;
            string next = HomeScreen.Cycle(d.ownedJeepneys, d.selectedJeepney, step);
            if (next == d.selectedJeepney) { Float("BUMILI NG IBA PANG JEEP SA GARAGE!", FloatKind.Info); return; }
            d.selectedJeepney = next;
            Services.Save.Save();
            Services.Game.Menu?.ShowLivery(next);
            RefreshMenuTop();
        }

        /// <summary>A big card with an icon, a title and a live subtitle (stars, NEW badge, jeepneys owned).</summary>
        private Button FeatureCard(string title, string icon, Color bg, System.Action onClick, out Label sub, bool last = false)
        {
            var b = UiKit.MenuButton(title, icon, bg, onClick, 170, true, 36);
            b.style.flexGrow = 1;
            b.style.flexBasis = 0;
            if (!last) b.style.marginRight = 14;
            sub = UiKit.Text("", 24, Color.white, false, 2f);
            sub.style.whiteSpace = WhiteSpace.NoWrap;
            b.Add(sub);
            return b;
        }

        /// <summary>A round dock button with its name underneath.</summary>
        private VisualElement DockButton(string label, string icon, Color bg, System.Action onClick)
        {
            var col = UiKit.Box();
            col.style.alignItems = Align.Center;
            col.style.flexGrow = 1;
            col.style.flexBasis = 0;
            var b = new Button(() => { Services.Audio.Click(); onClick(); });
            b.name = label.ToLowerInvariant();
            b.AddToClassList(InteractiveClass);
            b.style.width = b.style.height = 116;
            b.style.backgroundColor = bg;
            UiKit.Border(b.style, 5, UiKit.Ink, 58);
            b.style.borderBottomWidth = 10;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            UiKit.Pad(b.style, 0, 0);
            b.Add(UiKit.Icon(icon, 64));
            col.Add(b);
            var l = UiKit.Text(label, 24, Color.white, true, 2.5f);
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.marginTop = 4;
            col.Add(l);
            return col;
        }

        private VisualElement StreakChip()
        {
            _streakText = UiKit.Text("", 30, Color.white);
            _streakChip = UiKit.Pill(UiKit.Icon("ui_star", 44), _streakText);
            _streakChip.style.marginTop = 8;
            return _streakChip;
        }

        /// <summary>BALITA: a scrolling news strip at the bottom (one line at a time with Reduce motion).</summary>
        private VisualElement NewsTicker()
        {
            var bar = UiKit.Box();
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.alignItems = Align.Center;
            bar.style.alignSelf = Align.Stretch;
            bar.style.height = 58;
            bar.style.marginBottom = 6;
            bar.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.85f);
            var tag = UiKit.Box();
            tag.style.backgroundColor = UiKit.Red;
            tag.style.height = Length.Percent(100);
            tag.style.justifyContent = Justify.Center;
            UiKit.Pad(tag.style, 0, 18);
            tag.Add(UiKit.Text("BALITA", 30, Color.white));
            bar.Add(tag);
            _tickerClip = UiKit.Box();
            _tickerClip.style.flexGrow = 1;
            _tickerClip.style.height = Length.Percent(100);
            _tickerClip.style.overflow = Overflow.Hidden;
            _ticker = UiKit.Text("", 28, Color.white, false);
            _ticker.style.whiteSpace = WhiteSpace.NoWrap;
            _ticker.style.position = Position.Absolute;
            _ticker.style.top = 12;
            _tickerClip.Add(_ticker);
            bar.Add(_tickerClip);
            bar.schedule.Execute(TickNews).Every(33);
            return bar;
        }

        private void TickNews()
        {
            if (_ticker == null || _menu == null || _menu.resolvedStyle.display == DisplayStyle.None) return;
            if (_news == null || _news.Count == 0) return;
            float w = _tickerClip.resolvedStyle.width, tw = _ticker.resolvedStyle.width;
            if (float.IsNaN(w) || w <= 0) return;
            if (ReduceMotion)
            {   // no scrolling: a new line every few seconds
                _ticker.style.left = 16;
                if (Time.unscaledTime - _tickerX > 6f || string.IsNullOrEmpty(_ticker.text)) { _tickerX = Time.unscaledTime; _ticker.text = _news[_newsIndex++ % _news.Count]; }
                return;
            }
            if (string.IsNullOrEmpty(_ticker.text) || (_tickerX < -tw && !float.IsNaN(tw)))
            {
                _ticker.text = _news[_newsIndex++ % _news.Count];
                _tickerX = w;
            }
            _tickerX -= 3.2f; // ~100 px per second
            _ticker.style.left = _tickerX;
        }

        // ------------------------------------------------------------------ refresh
        /// <summary>Updates everything on the home screen that depends on the save, the route or the time.</summary>
        private void RefreshHome()
        {
            if (_signboard == null || Services.Save == null) return;
            var d = Services.Save.Data;
            var env = (EnvironmentKind)d.selectedEnvironment;
            _signboard.text = HomeScreen.Signboard(env);
            var jeep = JeepneyCatalog.Get(d.selectedJeepney);
            _jeepName.text = jeep.DisplayName.ToUpperInvariant();
            int stars = Career.TotalStars(d.careerMasks);
            _careerSub.text = $"{stars} / {Career.Shifts.Length * 3} STARS";
            bool newToday = d.modesSeenDay != PhilippineTime.DayKey;
            _modesSub.text = "DAILY CHALLENGE";
            Show(_modesBadge, newToday);
            int owned = d.ownedJeepneys != null ? d.ownedJeepneys.Count : 1;
            _garageSub.text = $"{owned} / {JeepneyCatalog.All.Length} JEEP";
            int today = LoginStreak.DayNumber(PhilippineTime.Now);
            bool streakLive = d.streakCount > 0 && d.streakLast >= today - 1;
            _streakText.text = streakLive ? $"PASADA STREAK · {d.streakCount} ARAW" : "";
            Show(_streakChip, streakLive);
            _news = HomeScreen.News(DailyChallenge.Today.Environment, streakLive ? d.streakCount : 0, d.bestDistance,
                ChristmasEvent.Active(PhilippineTime.Now), HasClaimable());
            if (_barkerText != null && string.IsNullOrEmpty(_barkerText.text)) NextBarkerLine();
        }

        /// <summary>A small red NEW tag in the corner of a card.</summary>
        private static VisualElement Badge(string text)
        {
            var b = UiKit.Box();
            b.style.position = Position.Absolute;
            b.style.right = 8; b.style.top = 8;
            b.style.backgroundColor = UiKit.Red;
            UiKit.Border(b.style, 3, Color.white, 14);
            UiKit.Pad(b.style, 2, 10);
            b.style.rotate = new Rotate(8);
            b.Add(UiKit.Text(text, 22, Color.white));
            return b;
        }
    }
}

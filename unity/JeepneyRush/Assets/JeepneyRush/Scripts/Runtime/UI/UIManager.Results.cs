using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Results after a run ("BIYAHE REPORT"): a jeepney sign-board title, the score counting up
    /// with a NEW BEST! stamp, rating stars, reward tiles (barya / gems / parol), a printed
    /// "resibo" of the money, highlight badges with RECORD! tags, the XP bar and the buttons.
    /// Everything reveals one by one; a tap anywhere skips to the end.
    /// </summary>
    public sealed partial class UIManager
    {
        private Label _goScore, _goBadge, _goReason, _goRating, _goTitle, _goRoute, _goLevel, _goXpText;
        private VisualElement _goRewards, _goStars, _goLoot, _goResibo, _goHighlights, _goXp, _goXpFill, _goButtons, _goExtras, _goStamp;
        private Button _pauseEndShift;

        // reveal timeline
        private readonly List<(float at, Action run)> _goSteps = new List<(float, Action)>();
        private readonly List<Action> _goFinish = new List<Action>();
        private float _goClock;
        private int _goNextStep;
        private IVisualElementScheduledItem _goTimer;

        private static readonly Color GoPanel = new Color(0.106f, 0.063f, 0.2f, 0.9f);

        private void BuildGameOver()
        {
            _gameOver = MakeScreen("gameover");
            var overlay = UiKit.Overlay(new Color(0.04f, 0.02f, 0.1f, 0.72f));
            overlay.style.justifyContent = Justify.FlexStart;
            _gameOver.Add(overlay);
            overlay.RegisterCallback<PointerDownEvent>(_ => SkipResults(), TrickleDown.TrickleDown);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1;
            scroll.style.alignSelf = Align.Stretch;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            overlay.Add(scroll);
            var col = scroll.contentContainer;
            col.style.alignItems = Align.Center;
            col.style.flexShrink = 0;
            UiKit.Pad(col.style, 26, 36);
            _goOverlay = overlay;
            _goCol = col;
            // nothing in the report is ever squashed: if it is taller than the screen it scrolls
            col.RegisterCallback<GeometryChangedEvent>(_ => UiKit.KeepHeights(col));

            // ---- sign-board title
            var board = UiKit.Box("board");
            board.style.alignSelf = Align.Stretch;
            board.style.alignItems = Align.Center;
            board.style.backgroundColor = UiKit.Hex("#FFD23F");
            UiKit.Border(board.style, 8, UiKit.Hex("#C9CCD6"), 26);
            board.style.borderBottomWidth = 14;
            board.style.borderBottomColor = UiKit.Hex("#6D7183");
            UiKit.Pad(board.style, 10, 20);
            _goTitle = UiKit.Text("GAME OVER", 86, UiKit.Red, true, 2f);
            board.Add(_goTitle);
            _goRoute = UiKit.Text("", 28, UiKit.Ink, false);
            board.Add(_goRoute);
            col.Add(board);

            _goReason = UiKit.Text("", 32, Color.white, false, 1f);
            _goReason.style.marginTop = 10;
            col.Add(_goReason);

            // ---- score with the NEW BEST! stamp
            var scoreBox = UiKit.Box();
            scoreBox.style.alignSelf = Align.Stretch;
            scoreBox.style.alignItems = Align.Center;
            scoreBox.style.marginTop = 6;
            scoreBox.Add(UiKit.Text("SCORE", 34, UiKit.Hex("#BFE3FF"), true, 1f));
            _goScore = UiKit.Text("0", 150, Color.white, true, 5f);
            _goScore.style.unityTextOutlineColor = UiKit.Hex("#12306B");
            _goScore.style.textShadow = new TextShadow { offset = new Vector2(0, 10), blurRadius = 0, color = UiKit.Hex("#12306B") };
            scoreBox.Add(_goScore);
            _goBadge = UiKit.Text("NEW BEST!", 40, UiKit.Red, true, 0);
            _goBadge.style.position = Position.Absolute;
            _goBadge.style.right = 0;
            _goBadge.style.top = 4;
            UiKit.Border(_goBadge.style, 6, UiKit.Red, 14);
            UiKit.Pad(_goBadge.style, 2, 14);
            _goBadge.style.backgroundColor = new Color(1, 1, 1, 0.85f);
            _goBadge.style.rotate = new Rotate(12);
            scoreBox.Add(_goBadge);
            col.Add(scoreBox);

            _goStars = UiKit.Box("stars");
            _goStars.style.flexDirection = FlexDirection.Row;
            _goStars.style.justifyContent = Justify.Center;
            _goStars.style.marginTop = 4;
            col.Add(_goStars);
            _goRating = UiKit.Text("", 30, Color.white, false, 1f);
            col.Add(_goRating);

            // ---- reward tiles
            _goLoot = UiKit.Box("loot");
            _themeKeep.Add(_goLoot); // bright reward tiles keep their own colours in every theme
            _goLoot.style.flexDirection = FlexDirection.Row;
            _goLoot.style.alignSelf = Align.Stretch;
            _goLoot.style.marginTop = 16;
            col.Add(_goLoot);

            // ---- resibo
            _goResibo = UiKit.Box("resibo");
            _goResibo.style.width = Length.Percent(78);
            _goResibo.style.marginTop = 22;
            _goResibo.style.backgroundColor = UiKit.Hex("#FFFDF4");
            _themeKeep.Add(_goResibo); // stays a cream paper receipt with dark ink in every theme
            UiKit.Pad(_goResibo.style, 18, 30);
            UiKit.Border(_goResibo.style, 0, Color.clear, 6);
            _goResibo.style.borderBottomWidth = 8;
            _goResibo.style.borderBottomColor = UiKit.Hex("#D9D2BC");
            col.Add(_goResibo);

            // ---- highlight badges
            _goHighlights = UiKit.Box("highlights");
            _goHighlights.style.flexDirection = FlexDirection.Row;
            _goHighlights.style.flexWrap = Wrap.Wrap;
            _goHighlights.style.justifyContent = Justify.SpaceBetween;
            _goHighlights.style.alignSelf = Align.Stretch;
            _goHighlights.style.marginTop = 24;
            col.Add(_goHighlights);

            // ---- XP
            _goLevel = UiKit.Text("", 36, UiKit.Hex("#FFE56B"), true, 2f);
            _goLevel.style.marginTop = 6;
            col.Add(_goLevel);
            _goXp = UiKit.Box("xp");
            _goXp.style.alignSelf = Align.Stretch;
            _goXp.style.height = 54;
            _goXp.style.marginTop = 6;
            _goXp.style.backgroundColor = new Color(0.04f, 0.07f, 0.19f, 0.85f);
            UiKit.Border(_goXp.style, 4, new Color(1, 1, 1, 0.25f), 27);
            _goXp.style.overflow = Overflow.Hidden;
            _goXpFill = UiKit.Box();
            _goXpFill.style.position = Position.Absolute;
            _goXpFill.style.left = _goXpFill.style.top = _goXpFill.style.bottom = 0;
            _goXpFill.style.backgroundColor = UiKit.Hex("#2F8CFF");
            _goXp.Add(_goXpFill);
            _goXpText = UiKit.Text("", 30, Color.white, true, 1.5f);
            _goXpText.style.position = Position.Absolute;
            _goXpText.style.left = _goXpText.style.right = _goXpText.style.top = _goXpText.style.bottom = 0;
            _goXp.Add(_goXpText);
            col.Add(_goXp);

            // ---- career result, other news (missions, ghost race…), online rank: on a cream card
            _goExtras = UiKit.Box("extras");
            _goExtras.style.alignSelf = Align.Stretch;
            _goExtras.style.marginTop = 18;
            _goExtras.style.backgroundColor = UiKit.Cream;
            UiKit.Border(_goExtras.style, 6, UiKit.Ink, 30);
            UiKit.Pad(_goExtras.style, 16, 22);
            BuildCareerGameOver(_goExtras);
            _goRewards = UiKit.Box("rewards");
            _goExtras.Add(_goRewards);
            _goOnline = UiKit.Text("", 30, UiKit.Blue, false);
            _goOnline.style.whiteSpace = WhiteSpace.Normal;
            _goExtras.Add(_goOnline);
            col.Add(_goExtras);

            // ---- buttons
            _goButtons = UiKit.Box("buttons");
            _goButtons.style.alignSelf = Align.Stretch;
            _goButtons.style.marginTop = 18;
            BuildDoubleCoins(_goButtons);
            // an interstitial may play here – between runs, never during one (capped by AdPolicy)
            float LastRunSeconds() => Services.Game.Session != null ? Services.Game.Session.LastRunSeconds : 0f;
            BuildNextShiftButton(_goButtons);
            var row = UiKit.Box();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            var again = UiKit.Button("BIYAHE ULIT!", () => Services.Ads.BetweenRuns(LastRunSeconds(), () => { Show(_gameOver, false); Services.Game.Restart(); }), UiKit.Yellow, UiKit.Ink, 60, 150);
            again.style.flexGrow = 1;
            row.Add(again);
            var home = UiKit.Button("HOME", () => Services.Ads.BetweenRuns(LastRunSeconds(), () => { Show(_gameOver, false); Services.Game.GoToMainMenu(); }), Color.white, UiKit.Ink, 40, 150);
            home.style.width = 190; home.style.marginLeft = 14;
            row.Add(home);
            var share = UiKit.Button("SHARE", ShareResult, UiKit.Hex("#1877F2"), Color.white, 40, 150);
            share.style.width = 190; share.style.marginLeft = 14;
            row.Add(share);
            _goButtons.Add(row);
            col.Add(_goButtons);
        }

        // ------------------------------------------------------------------ show
        public void ShowGameOver(RunResult r)
        {
            _lastResult = r;
            ClearJuice();
            Show(_hud, false);
            Show(_gameOver, true);
            ApplyAccess(_gameOver);
            var cr = r.Rewards != null ? r.Rewards.Career : null;
            var rw = r.Rewards;
            ReviewPrompt.MaybeAsk(r.NewBestScore || r.BeatGhost || cr != null && cr.NewMask != 0); // happy moments only
            var sess = Services.Game.Session;

            // title + route + the driver's sign-off
            ShowCareerResult(cr, _goTitle);
            if (cr == null)
            {
                bool crashed = !r.Finished;
                _goTitle.text = crashed ? "GAME OVER" : "UWI NA!";
                _goTitle.style.color = crashed ? UiKit.Red : UiKit.Hex("#1E7B45");
            }
            if (r.Mode != GameMode.FreeRide && cr == null)
            {
                bool good = r.Finished || r.BeatGhost;
                _goTitle.text = r.Mode == GameMode.RushHour ? (r.Finished ? "ORAS NA!" : "RUSH HOUR") : r.Mode == GameMode.NightShift ? (r.Finished ? "UWI NA!" : "NIGHT SHIFT")
                    : r.Mode == GameMode.Ghost && r.GhostName != null ? (r.BeatGhost ? "PANALO!" : "TALO!") : GameModes.Name(r.Mode);
                _goTitle.style.color = good ? UiKit.Hex("#1E7B45") : UiKit.Red;
            }
            _goRoute.text = "BIYAHE REPORT · " + Environments.Get(r.Environment).Name.ToUpperInvariant();
            string reason = sess != null ? sess.LastEndReason : null;
            string signOff = sess != null ? sess.GameOverLine : null;
            _goReason.text = string.IsNullOrEmpty(reason) ? (signOff != null ? $"“{signOff}”" : "") : string.IsNullOrEmpty(signOff) ? reason : $"{reason}\n“{signOff}”";
            Show(_goReason, !string.IsNullOrEmpty(_goReason.text));

            // rating stars
            _goStars.Clear();
            string rating = sess != null ? sess.LastRating : null;
            int stars = RatingStars(rating);
            var starIcons = new List<Image>();
            for (int i = 0; i < 5 && stars >= 0; i++)
            {
                var st = UiKit.Icon("ui_star", 74);
                st.tintColor = i < stars ? Color.white : new Color(0.35f, 0.38f, 0.5f, 1f);
                st.style.marginLeft = st.style.marginRight = 6;
                st.style.opacity = 0;
                _goStars.Add(st);
                starIcons.Add(st);
            }
            Show(_goStars, stars >= 0);
            _goRating.text = string.IsNullOrEmpty(rating) ? "" : $"Driver rating {rating} / 5 · “{RatingLine(stars)}”";
            Show(_goRating, !string.IsNullOrEmpty(rating));

            // reward tiles
            _goLoot.Clear();
            var tiles = new List<(VisualElement tile, Label value, int amount, Color c)>();
            void Tile(VisualElement icon, string name, int amount, Color c, Color dark)
            {
                var t = UiKit.Box("tile");
                t.style.flexGrow = 1; t.style.flexBasis = 0;
                t.style.height = 250;
                t.style.marginLeft = t.style.marginRight = 8;
                t.style.alignItems = Align.Center;
                t.style.justifyContent = Justify.Center;
                t.style.overflow = Overflow.Hidden;
                t.style.backgroundColor = UiKit.Hex("#FFF9EC");
                UiKit.Border(t.style, 6, UiKit.Ink, 30);
                t.style.borderBottomWidth = 14;
                var rays = UiKit.Icon("ui_sunburst", 460);
                rays.tintColor = new Color(c.r, c.g, c.b, 0.3f);
                rays.style.position = Position.Absolute;
                rays.style.left = rays.style.top = Length.Percent(50);
                rays.style.marginLeft = rays.style.marginTop = -230;
                if (!ReduceMotion)
                {
                    float a = 0;
                    rays.schedule.Execute(() => { a += 0.6f; rays.style.rotate = new Rotate(a); }).Every(16).Until(() => _gameOver.style.display == DisplayStyle.None);
                }
                t.Add(rays);
                t.Add(icon);
                var v = UiKit.Text("+0", 66, dark, true, 0);
                t.Add(v);
                t.Add(UiKit.Text(name, 26, UiKit.Hex("#59607A"), false));
                t.style.opacity = 0;
                _goLoot.Add(t);
                tiles.Add((t, v, amount, c));
            }
            Tile(UiKit.Icon("ui_coin", 100), "BARYA", r.Coins, UiKit.Hex("#FFB300"), UiKit.Hex("#B26B00"));
            int gems = rw != null ? rw.Gems : 0;
            if (gems > 0) Tile(GemIcon(100), "GEMS", gems, UiKit.Hex("#B565F2"), UiKit.Hex("#5B21B6"));
            int parols = Mathf.Max(r.Parols, r.EventTokens);
            if (parols > 0) { var p = UiKit.Icon("ui_star", 100); p.tintColor = UiKit.Hex("#E2231A"); Tile(p, "PAROL", parols, UiKit.Hex("#E2231A"), UiKit.Hex("#B3121B")); }

            // resibo (career shows its own money breakdown)
            _goResibo.Clear();
            bool resibo = cr == null && (r.Fares > 0 || r.Gas > 0);
            Show(_goResibo, resibo);
            var resiboLines = new List<VisualElement>();
            if (resibo)
            {
                var h = UiKit.Text("RESIBO NG BIYAHE", 34, UiKit.Ink, true);
                h.style.marginBottom = 6;
                _goResibo.Add(h);
                VisualElement Line(string a, string b, bool total = false)
                {
                    var l = UiKit.Box();
                    l.style.flexDirection = FlexDirection.Row;
                    l.style.justifyContent = Justify.SpaceBetween;
                    if (total)
                    {
                        l.style.borderTopWidth = 3;
                        l.style.borderTopColor = UiKit.Hex("#2A2A2A");
                        l.style.marginTop = 8; l.style.paddingTop = 6;
                    }
                    l.Add(UiKit.Text(a, total ? 38 : 30, UiKit.Hex("#2A2A2A"), total));
                    l.Add(UiKit.Text(b, total ? 38 : 30, UiKit.Hex("#2A2A2A"), total));
                    l.style.opacity = 0;
                    _goResibo.Add(l);
                    resiboLines.Add(l);
                    return l;
                }
                Line(r.Deliveries > 0 ? $"Pamasahe ×{r.Deliveries}" : "Pamasahe", $"₱{r.Fares:N0}");
                Line(_energy.ReceiptLine, $"−₱{r.Gas:N0}");
                int kita = r.Fares - r.Gas;
                var tot = Line("KITA", $"₱{kita:N0}", true);
                if (r.Tips > 0) Line("Tips (barya)", $"+{r.Tips:N0}");
                if (r.RoadCoins > 0) Line("Barya sa daan", $"+{r.RoadCoins:N0}");
                _goStamp = UiKit.Text(kita > 0 ? "KUMITA! ✓" : "LUGI…", 38, kita > 0 ? UiKit.Hex("#1E9B4B") : UiKit.Red, true);
                UiKit.Border(_goStamp.style, 6, kita > 0 ? UiKit.Hex("#1E9B4B") : UiKit.Red, 12);
                UiKit.Pad(_goStamp.style, 0, 12);
                _goStamp.style.position = Position.Absolute;
                _goStamp.style.left = Length.Percent(30);
                _goStamp.style.bottom = 14;
                _goStamp.style.rotate = new Rotate(-12);
                _goStamp.style.opacity = 0;
                _goResibo.Add(_goStamp);
            }

            // highlight badges
            _goHighlights.Clear();
            var chips = new List<VisualElement>();
            void Chip(string icon, string value, string name, bool record)
            {
                var c = UiKit.Box("chip");
                c.style.width = Length.Percent(31.5f);
                c.style.marginBottom = 14;
                c.style.alignItems = Align.Center;
                c.style.backgroundColor = GoPanel;
                UiKit.Border(c.style, 4, new Color(1, 1, 1, 0.2f), 22);
                UiKit.Pad(c.style, 10, 6);
                c.Add(UiKit.Icon(icon, 54));
                c.Add(UiKit.Text(value, 44, Color.white, true, 1f));
                var n = UiKit.Text(name, 20, UiKit.Hex("#B9C3E6"), false);
                n.style.whiteSpace = WhiteSpace.Normal;
                c.Add(n);
                if (record)
                {
                    var rec = UiKit.Text("RECORD!", 22, Color.white, true);
                    rec.style.position = Position.Absolute;
                    rec.style.right = -8; rec.style.top = -14;
                    rec.style.backgroundColor = UiKit.Hex("#FF2D6F");
                    UiKit.Border(rec.style, 3, Color.white, 12);
                    UiKit.Pad(rec.style, 2, 10);
                    rec.style.rotate = new Rotate(8);
                    c.Add(rec);
                }
                c.style.opacity = 0;
                _goHighlights.Add(c);
                chips.Add(c);
            }
            Chip("ui_m_routes", $"{Mathf.FloorToInt(r.Distance):N0} m", "LAYO", r.NewBestDistance);
            Chip("ui_person", r.Passengers.ToString("N0"), r.Deliveries > 0 ? $"PASAHERO · {r.Deliveries} HATID" : "PASAHERO", rw != null && rw.NewBestPassengers);
            Chip("ui_pu_Turbo", r.BestChain > 0 ? $"x{ComboMeter.MultiplierFor(r.BestChain)} · {r.BestChain}" : "–", "BEST COMBO", rw != null && rw.NewBestChain);
            Chip("ui_horn", r.NearMisses.ToString("N0"), "MUNTIK NA", rw != null && rw.NewBestNearMisses);
            Chip("ui_jeepney", r.Overtakes.ToString("N0"), "OVERTAKE", false);
            int dodgers = r.DodgersCaught + r.DodgersEscaped;
            Chip("ui_mark_bad", dodgers.ToString("N0"), dodgers > 0 ? $"NAG-1-2-3 · {r.DodgersCaught} HULI" : "NAG-1-2-3", false);

            // XP bar
            var d = Services.Save.Data;
            int xpAfter = d.xp, xpGain = rw != null ? rw.XpGained : 0, xpBefore = Mathf.Max(0, xpAfter - xpGain);
            int lvBefore = PlayerLevel.LevelFor(xpBefore), lvAfter = PlayerLevel.LevelFor(xpAfter);
            float FracOf(int xp, int lv) { int a = PlayerLevel.XpForLevel(lv), b = PlayerLevel.XpForLevel(lv + 1); return b > a ? Mathf.Clamp01((xp - a) / (float)(b - a)) : 1f; }
            float f0 = FracOf(xpBefore, lvBefore), f1 = FracOf(xpAfter, lvAfter);
            _goLevel.text = $"LEVEL {lvBefore}";
            _goXpText.text = xpGain > 0 ? $"+{xpGain:N0} XP" : "";
            _goXpFill.style.width = Length.Percent(f0 * 100f);
            Show(_goXp, rw != null);
            Show(_goLevel, rw != null);

            // other news on the cream card
            PrepareOnlineGameOver();
            PrepareDoubleCoins(r);
            _goRewards.Clear();
            void News(string text, Color c)
            {
                if (_goRewards.childCount >= (cr != null ? 3 : 5)) return;
                var l = UiKit.Text(text, 32, c, false);
                l.style.whiteSpace = WhiteSpace.Normal;
                l.style.backgroundColor = Color.white;
                UiKit.Border(l.style, 3, UiKit.Hex("#E2DBC6"), 18);
                UiKit.Pad(l.style, 8, 14);
                l.style.marginTop = 8;
                _goRewards.Add(l);
            }
            if (r.GhostName != null) News($"vs {r.GhostName}: {r.Score:N0} – {r.GhostScore:N0}" + (r.BeatGhost ? " · TINALO MO!" : ""), r.BeatGhost ? UiKit.Green : UiKit.Red);
            if (r.SimbangGabiNight > 0) News($"SIMBANG GABI · GABI {r.SimbangGabiNight} COMPLETE!", UiKit.Hex("#1F3FBF"));
            if (rw != null)
            {
                if (rw.LevelsGained > 0) News($"LEVEL UP! Level {d.level} · +{rw.LevelReward} coins", UiKit.Green);
                foreach (var m in rw.MissionsCompleted) News($"Mission complete: {m.Text} (claim +{m.Reward})", UiKit.Green);
                foreach (var a in rw.AchievementsUnlocked) News($"Achievement: {a.Name} (claim +{a.Reward})", UiKit.Hex("#B8860B"));
                foreach (var e in rw.RoutesUnlocked) News($"New route unlocked: {Environments.Get(e).Name}!", UiKit.Red);
                if (rw.CoinBonus > 0) News($"Coin Bonus upgrade: +{rw.CoinBonus} coins", UiKit.Ink);
            }
            bool extras = cr != null || _goRewards.childCount > 0 || !string.IsNullOrEmpty(_goOnline.text);
            Show(_goExtras, extras);

            // ---- reveal timeline
            _goSteps.Clear();
            _goFinish.Clear();
            _goNextStep = 0;
            _goClock = 0;
            float t = 0.15f;
            void At(float dt, Action a) { t += dt; _goSteps.Add((t, a)); }

            _goScore.text = "0";
            _goBadge.style.opacity = 0;
            _goButtons.style.opacity = 0;
            _goButtons.SetEnabled(false);
            _goExtras.style.opacity = 0;
            At(0f, () => { UiKit.PopIn(_goTitle.parent, 300); Services.Audio.Play(Logic.Audio.Sfx.ComboUp, 0.6f); });
            At(0.25f, () => CountTo(_goScore, r.Score, 0.9f, v => v.ToString("N0"), false));
            _goFinish.Add(() => _goScore.text = r.Score.ToString("N0"));
            if (r.NewBestScore)
            {
                At(1.0f, () => { Stamp(_goBadge); Services.Audio.Play(Logic.Audio.Sfx.LevelUp, 0.8f); });
                _goFinish.Add(() => { _goBadge.style.opacity = 1; _goBadge.style.scale = new Scale(Vector3.one); });
            }
            else t += 0.9f;
            Show(_goBadge, r.NewBestScore);
            foreach (var st in starIcons) { var s = st; At(0.13f, () => { Stamp(s, 1.8f); }); _goFinish.Add(() => { s.style.opacity = 1; s.style.scale = new Scale(Vector3.one); }); }
            foreach (var tile in tiles)
            {
                var x = tile;
                At(0.3f, () =>
                {
                    UiKit.PopIn(x.tile, 280);
                    CountTo(x.value, x.amount, Mathf.Clamp(x.amount * 0.12f, 0.3f, 0.9f), v => "+" + v.ToString("N0"), true);
                    Sparkle(x.tile, x.c);
                    Services.Audio.Play(Logic.Audio.Sfx.CoinRush, 0.5f);
                });
                _goFinish.Add(() => { x.tile.style.opacity = 1; x.tile.style.scale = new Scale(Vector3.one); x.value.text = "+" + x.amount.ToString("N0"); });
            }
            foreach (var line in resiboLines) { var l = line; At(0.14f, () => Animate(l, 0.15f, k => l.style.opacity = k)); _goFinish.Add(() => l.style.opacity = 1); }
            if (resibo)
            {
                var stamp = _goStamp;
                At(0.25f, () => Stamp(stamp, 3f));
                _goFinish.Add(() => { stamp.style.opacity = 0.92f; stamp.style.scale = new Scale(Vector3.one); });
            }
            foreach (var chip in chips) { var c = chip; At(0.1f, () => UiKit.PopIn(c, 240)); _goFinish.Add(() => { c.style.opacity = 1; c.style.scale = new Scale(Vector3.one); }); }
            if (rw != null)
            {
                At(0.3f, () =>
                {
                    float from = f0, to = lvAfter > lvBefore ? 1f : f1;
                    Animate(_goXpFill, 0.8f, k => _goXpFill.style.width = Length.Percent(Mathf.Lerp(from, to, 1 - (1 - k) * (1 - k)) * 100f), () =>
                    {
                        if (lvAfter <= lvBefore) return;
                        LevelUpBurst(lvBefore, lvAfter, rw.LevelReward, f1);
                    });
                });
                _goFinish.Add(() =>
                {
                    _goXpFill.style.width = Length.Percent(f1 * 100f);
                    if (lvAfter > lvBefore) _goLevel.text = $"LEVEL UP! {lvBefore} → {lvAfter}  +{rw.LevelReward} BARYA";
                });
                t += 0.8f;
            }
            At(0.2f, () => { Animate(_goExtras, 0.25f, k => _goExtras.style.opacity = k); });
            At(0.1f, RevealButtons);
            _goFinish.Add(() => _goExtras.style.opacity = 1);
            _goFinish.Add(RevealButtons);

            _goTimer?.Pause();
            _goTimer = _gameOver.schedule.Execute(() =>
            {
                _goClock += 0.016f;
                while (_goNextStep < _goSteps.Count && _goSteps[_goNextStep].at <= _goClock)
                {
                    try { _goSteps[_goNextStep].run(); } catch (Exception e) { Debug.LogException(e); }
                    _goNextStep++;
                }
            }).Every(16).Until(() => _goNextStep >= _goSteps.Count);
            if (ReduceMotion) SkipResults();
        }

        /// <summary>Tap on the results: everything appears at once (buttons too).</summary>
        private void SkipResults()
        {
            if (_goNextStep >= _goSteps.Count) return;
            _goNextStep = _goSteps.Count;
            _goTimer?.Pause();
            foreach (var f in _goFinish) { try { f(); } catch (Exception e) { Debug.LogException(e); } }
        }

        private void RevealButtons()
        {
            if (_goButtons.enabledSelf) return;
            _goButtons.SetEnabled(true);
            Animate(_goButtons, 0.25f, k => _goButtons.style.opacity = k);
        }

        private static int RatingStars(string rating)
        {
            if (string.IsNullOrEmpty(rating)) return -1;
            return float.TryParse(rating, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
                ? Mathf.Clamp(Mathf.RoundToInt(v), 0, 5) : -1;
        }

        private static string RatingLine(int stars) =>
            stars >= 5 ? "Lodi ka, boss!" : stars == 4 ? "Ang galing mag-drive!" : stars == 3 ? "Pwede na, boss." : stars == 2 ? "Medyo magaspang…" : "Ingat naman, boss!";

        private static void CountTo(Label label, int to, float seconds, Func<int, string> fmt, bool bounce)
        {
            int last = -1;
            Animate(label, seconds, k =>
            {
                int v = Mathf.RoundToInt(to * (1 - Mathf.Pow(1 - k, 3)));
                if (v == last) return;
                last = v;
                label.text = fmt(v);
                if (bounce && !ReduceMotion) { float s = 1f + 0.12f * (1 - k); label.style.scale = new Scale(new Vector3(s, s, 1)); }
            }, () => { label.text = fmt(to); label.style.scale = new Scale(Vector3.one); });
        }

        /// <summary>A rubber stamp landing: big and see-through → small and solid.</summary>
        private static void Stamp(VisualElement e, float from = 2.6f)
        {
            if (ReduceMotion) { e.style.opacity = 1; return; }
            Animate(e, 0.28f, k =>
            {
                float back = 1 + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2);
                float s = Mathf.LerpUnclamped(from, 1f, back);
                e.style.scale = new Scale(new Vector3(s, s, 1));
                e.style.opacity = Mathf.Clamp01(k * 2f) * 0.95f + 0.05f * k;
            });
        }

        /// <summary>Little stars that pop out of a tile.</summary>
        private void Sparkle(VisualElement tile, Color c)
        {
            if (ReduceMotion) return;
            for (int i = 0; i < 10; i++)
            {
                var s = UiKit.Icon("ui_star", UnityEngine.Random.Range(20f, 34f));
                s.tintColor = i % 2 == 0 ? c : Color.white;
                s.style.position = Position.Absolute;
                tile.Add(s);
                float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f), sp = UnityEngine.Random.Range(90f, 170f);
                var star = s;
                Animate(star, 0.6f, k =>
                {
                    star.style.left = Length.Percent(50); star.style.top = Length.Percent(40);
                    star.style.translate = new Translate(Mathf.Cos(ang) * sp * k, Mathf.Sin(ang) * sp * k, 0);
                    star.style.opacity = 1 - k;
                    star.style.rotate = new Rotate(k * 220f);
                }, star.RemoveFromHierarchy);
            }
        }

        private void LevelUpBurst(int from, int to, int reward, float frac)
        {
            _goLevel.text = $"LEVEL UP! {from} → {to}  +{reward} BARYA";
            UiKit.PopIn(_goLevel, 300);
            Services.Audio.Play(Logic.Audio.Sfx.LevelUp);
            Sparkle(_goXp, UiKit.Hex("#7EE2FF"));
            _goXpFill.style.width = 0;
            Animate(_goXpFill, 0.5f, k => _goXpFill.style.width = Length.Percent(frac * 100f * k));
        }
    }
}

using System;
using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Guided first ride (Logic/Walkthrough): Mang Kanor's coach panel at the top of the HUD with the
    /// step, a line of seven dots and SKIP, plus a pulsing ring around the control to use.
    /// First-time feature tips (Logic/FeatureTips) live here too.
    /// </summary>
    public sealed partial class UIManager
    {
        /// <summary>The player tapped SKIP on the coach panel (GameplaySession listens).</summary>
        public event Action WalkthroughSkipRequested;

        private VisualElement _coach, _coachRing, _coachDots;
        private Label _coachStep, _coachText;
        private VisualElement _coachTarget;
        private IVisualElementScheduledItem _coachPulse;
        private float _coachT;

        private void BuildCoach(VisualElement hud)
        {
            _coach = UiKit.Box("coach");
            _coach.style.position = Position.Absolute;
            _coach.style.left = 30;
            _coach.style.right = 30;
            _coach.style.top = Length.Percent(17);
            _coach.style.flexDirection = FlexDirection.Row;
            _coach.style.alignItems = Align.Center;
            _coach.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.92f);
            UiKit.Border(_coach.style, 6, UiKit.Yellow, 40);
            UiKit.Pad(_coach.style, 22, 26);

            var face = UiKit.Icon("ui_kanor", 170);
            face.style.marginRight = 22;
            _coach.Add(face);

            var col = UiKit.Box();
            col.style.flexGrow = 1;
            col.style.flexShrink = 1;
            var head = UiKit.Box();
            head.style.flexDirection = FlexDirection.Row;
            head.style.alignItems = Align.Center;
            var who = UiKit.Text("MANG KANOR", 34, UiKit.Yellow);
            who.style.unityTextAlign = TextAnchor.MiddleLeft;
            head.Add(who);
            _coachStep = UiKit.Text("", 34, Color.white);
            _coachStep.style.marginLeft = 16;
            _coachStep.style.flexGrow = 1;
            _coachStep.style.unityTextAlign = TextAnchor.MiddleLeft;
            head.Add(_coachStep);
            var skip = UiKit.Button("SKIP", () => WalkthroughSkipRequested?.Invoke(), UiKit.Grey, Color.white, 34, 84);
            skip.style.width = 170;
            skip.style.marginTop = skip.style.marginBottom = 0;
            head.Add(skip);
            col.Add(head);

            _coachText = UiKit.Text("", 40, Color.white, false);
            _coachText.style.unityTextAlign = TextAnchor.MiddleLeft;
            _coachText.style.marginTop = 10;
            _coachText.style.marginBottom = 12;
            col.Add(_coachText);

            _coachDots = UiKit.Box();
            _coachDots.style.flexDirection = FlexDirection.Row;
            for (int i = 0; i < Walkthrough.Steps; i++)
            {
                var d = UiKit.Box();
                d.style.width = d.style.height = 26;
                d.style.marginRight = 12;
                UiKit.Border(d.style, 4, Color.white, 13);
                _coachDots.Add(d);
            }
            col.Add(_coachDots);
            _coach.Add(col);
            hud.Add(_coach);

            // pulsing ring drawn over the control to press
            _coachRing = UiKit.Box("coachRing");
            _coachRing.style.position = Position.Absolute;
            UiKit.Border(_coachRing.style, 10, UiKit.Yellow, 999);
            hud.Add(_coachRing);
            Show(_coach, false);
            Show(_coachRing, false);
        }

        /// <summary>Shows (or updates) the coach panel for a step.</summary>
        public void ShowWalkthrough(Walkthrough w, SteerMode mode, bool welcome = false)
        {
            if (_coach == null) return;
            Show(_tutorial, false);
            Show(_coach, true);
            var step = w.Step;
            _coachStep.text = $"{w.Current + 1}/{Walkthrough.Steps} · {Walkthrough.Title(step)}";
            _coachText.text = welcome ? Walkthrough.Welcome + "\n" + Walkthrough.Coach(step, mode) : Walkthrough.Coach(step, mode);
            for (int i = 0; i < _coachDots.childCount; i++)
            {
                var d = _coachDots[i];
                bool done = w.IsDone((WalkStep)i);
                d.style.backgroundColor = done ? UiKit.Green : i == w.Current ? UiKit.Yellow : Color.clear;
            }
            UiKit.PopIn(_coach, 220);
            _coachTarget = TargetFor(Walkthrough.Control(step));
            Show(_coachRing, _coachTarget != null);
            if (_coachPulse == null) _coachPulse = _coach.schedule.Execute(PulseRing).Every(33);
            else _coachPulse.Resume();
        }

        public void HideWalkthrough()
        {
            if (_coach == null) return;
            Show(_coach, false);
            Show(_coachRing, false);
            _coachTarget = null;
            _coachPulse?.Pause();
        }

        /// <summary>Last words: the ride is over (or skipped) and the coins are paid.</summary>
        public void WalkthroughFinished(bool skipped)
        {
            if (_coach == null) return;
            _coachTarget = null;
            Show(_coachRing, false);
            _coachPulse?.Pause();
            Show(_coach, true);
            _coachStep.text = skipped ? "" : "TAPOS!";
            _coachText.text = skipped ? "Sige, kaya mo na 'yan! Heto ang +200 coins pang-gas mo." : Walkthrough.Finale;
            for (int i = 0; i < _coachDots.childCount; i++) _coachDots[i].style.backgroundColor = UiKit.Green;
            UiKit.PopIn(_coach, 220);
            Float("+200 COINS", FloatKind.Big);
            _coach.schedule.Execute(() => Show(_coach, false)).StartingIn(4000);
        }

        private VisualElement TargetFor(string control)
        {
            switch (control)
            {
                case "gas": return _gasBtn;
                case "brake": return _brakeBtn;
                case "horn": return _hornBtn;
                case "steer":
                    if (_wheelEl != null && _wheelEl.resolvedStyle.display != DisplayStyle.None) return _wheelEl;
                    if (_steerRow != null && _steerRow.resolvedStyle.display != DisplayStyle.None) return _steerRow;
                    return null; // tilt: nothing to point at
                default: return null;
            }
        }

        private void PulseRing()
        {
            var t = _coachTarget;
            if (t == null || _coachRing.parent == null || t.panel == null) { Show(_coachRing, false); return; }
            var r = t.worldBound;
            var origin = _coachRing.parent.worldBound;
            if (r.width < 1 || t.resolvedStyle.display == DisplayStyle.None) { Show(_coachRing, false); return; }
            Show(_coachRing, true);
            _coachT += 0.033f;
            float grow = ReduceMotion ? 14f : 14f + 12f * Mathf.Sin(_coachT * 6f);
            _coachRing.style.left = r.x - origin.x - grow;
            _coachRing.style.top = r.y - origin.y - grow;
            _coachRing.style.width = r.width + grow * 2;
            _coachRing.style.height = r.height + grow * 2;
            float a = ReduceMotion ? 1f : 0.6f + 0.4f * Mathf.Sin(_coachT * 6f);
            var c = new Color(UiKit.Yellow.r, UiKit.Yellow.g, UiKit.Yellow.b, a);
            _coachRing.style.borderTopColor = _coachRing.style.borderBottomColor = _coachRing.style.borderLeftColor = _coachRing.style.borderRightColor = c;
        }

        // ------------------------------------------------------------ first-time feature tips
        private VisualElement _tip;
        private Label _tipTitle, _tipText;

        private void BuildTip()
        {
            _tip = UiKit.Box("tip");
            _tip.style.position = Position.Absolute;
            _tip.style.left = _tip.style.right = 40;
            _tip.style.bottom = 60;
            _tip.style.flexDirection = FlexDirection.Row;
            _tip.style.alignItems = Align.Center;
            _tip.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.95f);
            UiKit.Border(_tip.style, 6, UiKit.Yellow, 36);
            UiKit.Pad(_tip.style, 22, 24);
            _tip.pickingMode = PickingMode.Position;
            var face = UiKit.Icon("ui_kanor", 130);
            face.style.marginRight = 18;
            _tip.Add(face);
            var col = UiKit.Box();
            col.style.flexGrow = 1;
            col.style.flexShrink = 1;
            _tipTitle = UiKit.Text("", 40, UiKit.Yellow);
            _tipTitle.style.unityTextAlign = TextAnchor.MiddleLeft;
            col.Add(_tipTitle);
            _tipText = UiKit.Text("", 36, Color.white, false);
            _tipText.style.unityTextAlign = TextAnchor.MiddleLeft;
            _tipText.style.marginTop = 6;
            col.Add(_tipText);
            _tip.Add(col);
            var ok = UiKit.Button("OK", () => Show(_tip, false), UiKit.Yellow, UiKit.Ink, 40, 100);
            ok.style.width = 150;
            ok.style.marginLeft = 16;
            _tip.Add(ok);
            _root.Add(_tip);
            Show(_tip, false);
        }

        /// <summary>Shows a feature's tip the first time its screen opens (once per device).</summary>
        public void ShowTipOnce(string id)
        {
            var d = Services.Save?.Data;
            if (d == null || _tip == null || d.seenTips.Contains(id)) return;
            int i = FeatureTips.IndexOf(id);
            if (i < 0) return;
            d.seenTips.Add(id);
            Services.Save.Save();
            _tipTitle.text = FeatureTips.All[i].title;
            _tipText.text = FeatureTips.All[i].text;
            _tip.BringToFront();
            Show(_tip, true);
            UiKit.PopIn(_tip, 250);
            _tip.schedule.Execute(() => Show(_tip, false)).StartingIn(9000);
        }

        /// <summary>Settings ▸ How to play: the guided ride runs again on the next ride, and the tips show again.</summary>
        public void ReplayTutorial()
        {
            var d = Services.Save.Data;
            d.walkthroughDone = false;
            d.walkthroughReplay = true;
            d.seenTips.Clear();
            Services.Save.Save();
            Toast("Sa susunod na pasada, sasamahan ka ulit ni Mang Kanor!");
        }
    }
}

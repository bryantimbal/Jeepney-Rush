using System;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Terminal intro overlay: cinema bars, the LAKTAW (skip) button, the terminal's title card,
    /// the name card of the player's jeepney during the flyby, and the dip to black into the run.
    /// </summary>
    public sealed partial class UIManager
    {
        private VisualElement _intro, _introTitle, _introCard, _introFade;
        private Label _introName, _introRoute, _introCardTitle, _introCardDetails;
        private Action _introSkip;
        private IntroShot _introShot = (IntroShot)(-1);

        /// <summary>Texts of the intro: terminal, route line, the jeepney's name and details.</summary>
        public struct IntroTexts { public string Terminal, Route, CardTitle, CardDetails; }

        private void EnsureIntro()
        {
            if (_intro != null || _root == null) return;
            _intro = UiKit.Box("intro");
            _intro.style.position = Position.Absolute;
            _intro.style.left = _intro.style.right = _intro.style.top = _intro.style.bottom = 0;
            _intro.style.display = DisplayStyle.None;

            foreach (bool top in new[] { true, false })
            {
                var bar = UiKit.Box(top ? "intro-bar-top" : "intro-bar-bottom");
                bar.style.position = Position.Absolute;
                bar.style.left = bar.style.right = 0;
                bar.style.height = 150;
                if (top) bar.style.top = 0; else bar.style.bottom = 0;
                bar.style.backgroundColor = Color.black;
                _intro.Add(bar);
            }

            // title card (aerial shot)
            _introTitle = UiKit.Box("intro-title");
            _introTitle.style.position = Position.Absolute;
            _introTitle.style.left = _introTitle.style.right = 0;
            _introTitle.style.top = 300;
            _introTitle.style.alignItems = Align.Center;
            _introTitle.Add(UiKit.Text("TERMINAL", 56, UiKit.Yellow, true, 3f));
            _introName = UiKit.Text("", 112, Color.white, true, 5f);
            _introName.style.marginLeft = _introName.style.marginRight = 30;
            _introTitle.Add(_introName);
            _introRoute = UiKit.Text("", 38, Color.white, false, 3f);
            _introTitle.Add(_introRoute);
            _intro.Add(_introTitle);

            // name card (flyby)
            _introCard = UiKit.Box("intro-card");
            _introCard.style.position = Position.Absolute;
            _introCard.style.left = 40; _introCard.style.right = 40;
            _introCard.style.bottom = 200;
            _introCard.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.92f);
            UiKit.Border(_introCard.style, 4, new Color(1, 1, 1, 0.2f), 36);
            UiKit.Pad(_introCard.style, 26, 40);
            var tag = UiKit.Text("ANG IYONG JEEP", 34, UiKit.Yellow, true);
            tag.style.unityTextAlign = TextAnchor.MiddleLeft;
            _introCard.Add(tag);
            _introCardTitle = UiKit.Text("", 72, Color.white, true, 2f);
            _introCardTitle.style.unityTextAlign = TextAnchor.MiddleLeft;
            _introCard.Add(_introCardTitle);
            _introCardDetails = UiKit.Text("", 32, UiKit.Hex("#CFD8FF"), false);
            _introCardDetails.style.unityTextAlign = TextAnchor.MiddleLeft;
            _introCard.Add(_introCardDetails);
            _intro.Add(_introCard);

            // LAKTAW (skip), under the top bar
            var skip = UiKit.Button("LAKTAW  >>", () => _introSkip?.Invoke(), new Color(1, 1, 1, 0.9f), UiKit.Ink, 38, 96);
            skip.name = "intro-skip";
            skip.style.position = Position.Absolute;
            skip.style.top = 170; skip.style.right = 36;
            skip.style.width = 300;
            _intro.Add(skip);

            // dip to black (on top of everything, never catches touches)
            _introFade = UiKit.Box("intro-fade");
            _introFade.style.position = Position.Absolute;
            _introFade.style.left = _introFade.style.right = _introFade.style.top = _introFade.style.bottom = 0;
            _introFade.style.backgroundColor = Color.black;
            _introFade.style.opacity = 0;
            _root.Add(_intro);
            _root.Add(_introFade);
        }

        /// <summary>Shows the intro overlay over a clean screen (menus, results, loading, HUD hidden).</summary>
        public void ShowIntro(IntroTexts texts, Action onSkip)
        {
            EnsureIntro();
            if (_intro == null) return;
            HideAll();
            ClearCallouts();
            ClearJuice();
            _introSkip = onSkip;
            _introName.text = texts.Terminal ?? "";
            _introRoute.text = texts.Route ?? "";
            _introCardTitle.text = texts.CardTitle ?? "";
            _introCardDetails.text = texts.CardDetails ?? "";
            _introShot = (IntroShot)(-1);
            Show(_introTitle, false);
            Show(_introCard, false);
            _intro.style.display = DisplayStyle.Flex;
            _intro.BringToFront();
            _introFade.BringToFront();
            _introFade.style.opacity = 0;
        }

        /// <summary>Shows what belongs to the shot that is on (the title on the aerial, the card on the flyby).</summary>
        public void SetIntroShot(IntroShot shot)
        {
            if (_intro == null || shot == _introShot) return;
            _introShot = shot;
            Show(_introTitle, shot == IntroShot.Aerial);
            Show(_introCard, shot == IntroShot.Flyby);
            if (shot == IntroShot.Aerial) UiKit.PopIn(_introTitle);
            if (shot == IntroShot.Flyby) UiKit.PopIn(_introCard);
        }

        public void SetIntroFade(float alpha)
        {
            if (_introFade != null) _introFade.style.opacity = Mathf.Clamp01(alpha);
        }

        /// <summary>Removes the overlay; the black fades away over <paramref name="fadeIn"/> seconds onto the road.</summary>
        public void HideIntro(float fadeIn)
        {
            if (_intro == null) return;
            _intro.style.display = DisplayStyle.None;
            _introSkip = null;
            if (fadeIn <= 0f) { _introFade.style.opacity = 0; return; }
            _introFade.style.opacity = 1;
            _introFade.BringToFront();
            Animate(_introFade, fadeIn, k => _introFade.style.opacity = 1f - k, () => _introFade.style.opacity = 0);
        }

        /// <summary>The intro overlay is up (Android back skips it).</summary>
        public bool IntroShowing => _intro != null && _intro.style.display == DisplayStyle.Flex;
    }
}

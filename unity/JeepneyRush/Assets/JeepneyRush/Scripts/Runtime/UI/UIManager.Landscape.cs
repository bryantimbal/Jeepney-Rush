using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Landscape layouts (portrait stays exactly as designed):
    /// • main menu: the logo, the route signboard and the event banner down the left edge, the
    ///   middle left open for the jeepney, PLAY and the menu buttons on the right edge (nothing overlaps)
    /// • cards (settings, garage, pause, ...): shrink only as much as needed to fit the height
    /// • garage: the card on the right, the jeepney turning on the left
    /// </summary>
    public partial class UIManager
    {
        private bool _landscapeUi;
        private VisualElement _menuLogo, _menuSpacer, _menuButtons, _menuRow, _garageOverlay, _menuSign, _menuLeft, _menuGap;
        /// <summary>Landscape home: width of the left column (logo, signboard, event banner) and the side margin.</summary>
        public const float MenuLeftWidth = 620f, MenuSideMargin = 40f;
        private readonly List<VisualElement> _fitWraps = new List<VisualElement>();

        /// <summary>Called when the screen turns (and once at start).</summary>
        private void ApplyOrientationLayouts(bool landscape)
        {
            if (landscape == _landscapeUi) { RefitCards(); return; } // (the UI is built for portrait)
            _landscapeUi = landscape;
            ApplyMenuLayout(landscape);
            ApplyGarageLayout(landscape);
            ApplySettingsLayout(landscape);
            ApplyGameOverLayout(landscape);
            WrapCards(landscape);
            // the manual console has its own portrait and landscape arrangement
            if (_manualOn && Services.Save != null)
                ApplyControlLayout((int)ControlLayout >= 0 ? ControlLayout : GameplaySession.EffectiveSteerMode(Services.Save.Data));
        }

        // ---- settings: one scrolling column in portrait; two columns in landscape (readable, BACK always visible)
        private VisualElement _settingsCard;
        private ScrollView _settingsScroll;

        private void ApplySettingsLayout(bool landscape)
        {
            if (_settingsCard == null || _settingsScroll == null) return;
            var c = _settingsScroll.contentContainer;
            _settingsCard.style.width = landscape ? 1760f : 940f;
            _settingsScroll.style.maxHeight = landscape ? 700f : 1420f;
            c.style.flexDirection = landscape ? FlexDirection.Row : FlexDirection.Column;
            c.style.flexWrap = landscape ? Wrap.Wrap : Wrap.NoWrap;
            c.style.justifyContent = landscape ? Justify.SpaceBetween : Justify.FlexStart;
            c.style.alignItems = landscape ? Align.FlexStart : Align.Stretch;
            foreach (var row in c.Children())
                row.style.width = landscape ? new StyleLength(Length.Percent(49.2f)) : new StyleLength(StyleKeyword.Null);
        }

        // ---- results: in landscape the column is kept to a readable width and the buttons stay on screen
        private VisualElement _goOverlay, _goCol;

        private void ApplyGameOverLayout(bool landscape)
        {
            if (_goOverlay == null || _goCol == null || _goButtons == null) return;
            _goCol.style.maxWidth = landscape ? 1500f : StyleKeyword.None;
            _goCol.style.width = Length.Percent(100);
            _goCol.style.alignSelf = Align.Center;
            _goButtons.RemoveFromHierarchy();
            if (landscape)
            {
                _goButtons.style.alignSelf = Align.Center;
                _goButtons.style.width = Length.Percent(100);
                _goButtons.style.maxWidth = 1500f;
                _goButtons.style.paddingLeft = _goButtons.style.paddingRight = 36;
                _goButtons.style.paddingBottom = 14;
                _goButtons.style.marginTop = 6;
                _goButtons.style.flexShrink = 0;
                _goOverlay.Add(_goButtons);
            }
            else
            {
                _goButtons.style.alignSelf = Align.Stretch;
                _goButtons.style.width = StyleKeyword.Null;
                _goButtons.style.maxWidth = StyleKeyword.None;
                _goButtons.style.paddingLeft = _goButtons.style.paddingRight = _goButtons.style.paddingBottom = 0;
                _goButtons.style.marginTop = 18;
                _goCol.Add(_goButtons);
            }
        }

        private void ApplyMenuLayout(bool landscape)
        {
            if (_menu == null || _menuLogo == null || _menuButtons == null) return;
            if (_menuRow == null)
            {
                _menuRow = UiKit.Box("menuRow");
                _menuRow.style.flexDirection = FlexDirection.Row;
                _menuRow.style.alignItems = Align.Center;
                _menuRow.style.justifyContent = Justify.Center;
                _menuRow.style.flexGrow = 1;
                _menuRow.style.alignSelf = Align.Stretch;
            }
            if (_menuLeft == null)
            {
                _menuLeft = UiKit.Box("menuLeft");
                _menuLeft.style.width = MenuLeftWidth;
                _menuLeft.style.flexShrink = 0;
                _menuLeft.style.alignItems = Align.Center;
                _menuGap = UiKit.Box("menuGap"); // the jeepney shows here
                _menuGap.style.flexGrow = 1;
            }
            if (landscape)
            {
                if (_menuRow.parent == null) _menu.Insert(_menu.IndexOf(_menuLogo), _menuRow);
                _menuRow.style.justifyContent = Justify.SpaceBetween;
                _menuRow.style.alignItems = Align.Center;
                _menuRow.style.paddingLeft = _menuRow.style.paddingRight = MenuSideMargin;
                _menuLeft.Add(_menuLogo);
                if (_menuSign != null) _menuLeft.Add(_menuSign);
                if (_eventBanner != null) { _menuLeft.Add(_eventBanner); _eventBanner.style.width = MenuLeftWidth; }
                _menuRow.Add(_menuLeft);
                _menuRow.Add(_menuGap);
                _menuRow.Add(_menuButtons);
                _menuLogo.style.width = 560;
                _menuLogo.style.height = 285;
                _menuLogo.style.marginRight = 0;
                _menuButtons.style.marginBottom = 0;
                _menuButtons.style.flexShrink = 0;
                if (_menuSpacer != null) _menuSpacer.style.display = DisplayStyle.None;
                // the barker stands over the jeepney in the open middle, clear of the left column
                if (_barker != null) { _barker.style.left = Length.Percent(31); _barker.style.top = Length.Percent(20); }
            }
            else
            {
                if (_menuRow.parent != null)
                {
                    int i = _menu.IndexOf(_menuRow);
                    _menuRow.RemoveFromHierarchy();
                    // back in the portrait order: logo, signboard, event banner
                    _menu.Insert(i, _menuLogo);
                    if (_menuSign != null) _menu.Insert(i + 1, _menuSign);
                    if (_eventBanner != null) _menu.Insert(i + 2, _eventBanner);
                }
                if (_eventBanner != null) _eventBanner.style.width = 900;
                if (_barker != null) { _barker.style.left = Length.Percent(6); _barker.style.top = Length.Percent(47); }
                _menuLogo.style.width = 780;
                _menuLogo.style.height = 400;
                _menuLogo.style.marginRight = 0;
                _menuButtons.style.marginBottom = 24;
                if (_menuSpacer != null)
                {
                    _menuSpacer.style.display = DisplayStyle.Flex;
                    _menu.Insert(_menu.IndexOf(_menuSpacer) + 1, _menuButtons);
                }
            }
        }

        private void ApplyGarageLayout(bool landscape)
        {
            if (_garageOverlay == null) return;
            var s = _garageOverlay.style;
            if (landscape)
            {
                s.alignItems = Align.FlexEnd;            // card on the right, the jeepney turns on the left
                s.justifyContent = Justify.Center;
                s.paddingBottom = 0;
                s.paddingRight = 50;
            }
            else
            {
                s.alignItems = Align.Center;
                s.justifyContent = Justify.FlexEnd;
                s.paddingBottom = 40;
                s.paddingRight = 0;
            }
        }

        // ---- cards: in landscape each card sits in a wrapper that is scaled down only if the card is taller than the screen
        private void WrapCards(bool landscape)
        {
            if (!landscape)
            {
                foreach (var w in _fitWraps)
                {
                    if (w.childCount == 0 || w.parent == null) continue;
                    var card = w[0];
                    var parent = w.parent;
                    int i = parent.IndexOf(w);
                    w.RemoveFromHierarchy();
                    parent.Insert(i, card);
                    card.style.maxHeight = Length.Percent(94);
                }
                _fitWraps.Clear();
                return;
            }
            var cards = new List<VisualElement>();
            _root.Query<VisualElement>("card").ForEach(cards.Add);
            foreach (var card in cards)
            {
                var parent = card.parent;
                if (parent == null || parent.name == "cardFit") continue;
                var w = new VisualElement { name = "cardFit" };
                w.pickingMode = PickingMode.Ignore;
                w.style.alignItems = Align.Center;
                w.style.flexShrink = 0;
                int i = parent.IndexOf(card);
                parent.Insert(i, w);
                w.Add(card);
                card.style.maxHeight = StyleKeyword.None;
                w.RegisterCallback<GeometryChangedEvent>(_ => FitWrap(w));
                _fitWraps.Add(w);
            }
        }

        private void RefitCards() { foreach (var w in _fitWraps) FitWrap(w); }

        private static void FitWrap(VisualElement w)
        {
            var area = w.parent;
            if (area == null) return;
            float avail = area.resolvedStyle.height - area.resolvedStyle.paddingTop - area.resolvedStyle.paddingBottom;
            float h = w.resolvedStyle.height;
            if (float.IsNaN(avail) || float.IsNaN(h)) return;
            float s = Logic.ScreenLayout.FitScale(h, avail * 0.97f);
            w.style.scale = new Scale(new Vector3(s, s, 1));
        }
    }
}

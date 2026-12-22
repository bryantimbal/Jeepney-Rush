using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Baguio hairpins: a yellow curve-warning sign on the left edge of the screen (away from the
    /// road ahead) with the safe speed under it. The plate turns red while you're too fast.
    /// </summary>
    public sealed partial class UIManager
    {
        private VisualElement _bend, _bendDiamond;
        private Label _bendArrow, _bendPlate, _bendCaption;
        private int _bendDir;

        private static readonly Color SignYellow = UiKit.Hex("#FFC400"), SignInk = UiKit.Hex("#1A1A1A"), TooFastRed = UiKit.Hex("#E2231A");

        /// <summary>Shows (or updates) the hairpin sign: dir +1 = turns right, -1 = left.</summary>
        public void SetBendSign(int dir, int safeKmh, bool tooFast)
        {
            if (_hud == null) return;
            if (_bend == null) BuildBendSign();
            if (_bend.parent == null) _hud.Add(_bend);
            bool fresh = _bend.style.display == DisplayStyle.None;
            _bend.style.display = DisplayStyle.Flex;
            PlaceBendSign();
            if (fresh || dir != _bendDir)
            {
                _bendDir = dir;
                _bendArrow.text = dir > 0 ? ">>" : "<<";
                if (fresh) UiKit.PopIn(_bend, 220);
            }
            _bendPlate.text = safeKmh + " km/h";
            _bendPlate.style.backgroundColor = tooFast ? TooFastRed : SignYellow;
            _bendPlate.style.color = tooFast ? Color.white : SignInk;
            _bendCaption.text = tooFast ? "BAGAL! MATALIM NA LIKO" : "MATALIM NA LIKO";
            _bendCaption.style.color = tooFast ? UiKit.Hex("#FF8A80") : Color.white;
        }

        /// <summary>
        /// Keeps the sign under everything in the left HUD column (score, rating, next-stop card,
        /// PAMASAHE · KITA, rider type, jam line) and under the active power-up icons, so it never
        /// covers any of them however tall the column is right now.
        /// </summary>
        private void PlaceBendSign()
        {
            if (_bend == null || _hudTopBox == null) return;
            var hud = _hud.worldBound;
            float bottom = _hudTopBox.worldBound.yMax;
            if (float.IsNaN(bottom) || float.IsNaN(hud.yMin) || hud.height <= 0) return; // not laid out yet: keep the default
            if (_powerRow != null && _powerRow.resolvedStyle.display == DisplayStyle.Flex)
                foreach (var c in _powerRow.Children())
                    if (c.resolvedStyle.display == DisplayStyle.Flex) { bottom = Mathf.Max(bottom, _powerRow.worldBound.yMax); break; }
            float top = bottom - hud.yMin + 14f;
            top = Mathf.Min(top, hud.height * 0.5f); // never down onto the steering wheel
            if (Mathf.Abs(_bend.resolvedStyle.top - top) > 1f) _bend.style.top = top;
        }

        public void HideBendSign()
        {
            if (_bend != null) _bend.style.display = DisplayStyle.None;
        }

        private void BuildBendSign()
        {
            _bend = UiKit.Box("bend-sign");
            _bend.pickingMode = PickingMode.Ignore;
            _bend.style.position = Position.Absolute;
            _bend.style.left = 26;
            _bend.style.top = Length.Percent(22);
            _bend.style.alignItems = Align.Center;
            _bend.style.width = 230;

            _bendDiamond = UiKit.Box();
            _bendDiamond.style.width = _bendDiamond.style.height = 120;
            _bendDiamond.style.backgroundColor = SignYellow;
            UiKit.Border(_bendDiamond.style, 7, SignInk, 14);
            _bendDiamond.style.rotate = new Rotate(45);
            _bendDiamond.style.alignItems = Align.Center;
            _bendDiamond.style.justifyContent = Justify.Center;
            _bendDiamond.style.marginTop = 26;
            _bendArrow = UiKit.Text(">>", 64, SignInk, true, 0);
            _bendArrow.style.rotate = new Rotate(-45);
            _bendDiamond.Add(_bendArrow);
            _bend.Add(_bendDiamond);

            _bendPlate = UiKit.Text("20 km/h", 34, SignInk, true, 0);
            _bendPlate.style.backgroundColor = SignYellow;
            UiKit.Border(_bendPlate.style, 5, SignInk, 10);
            UiKit.Pad(_bendPlate.style, 2, 14);
            _bendPlate.style.marginTop = 36;
            _bend.Add(_bendPlate);

            _bendCaption = UiKit.Text("MATALIM NA LIKO", 26, Color.white, true, 2.5f);
            _bendCaption.style.marginTop = 8;
            _bendCaption.style.whiteSpace = WhiteSpace.Normal;
            _bendCaption.style.unityTextAlign = TextAnchor.MiddleCenter;
            _bend.Add(_bendCaption);
            _bend.style.display = DisplayStyle.None;
        }
    }
}

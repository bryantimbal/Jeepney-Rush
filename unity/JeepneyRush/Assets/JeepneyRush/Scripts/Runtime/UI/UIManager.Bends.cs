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

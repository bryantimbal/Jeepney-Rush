using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>Mayon ashfall: a grey haze closing in from the screen edges as the ash thickens.</summary>
    public sealed partial class UIManager
    {
        private VisualElement _ashHaze;
        private VisualElement[] _ashEdges;
        private float _ashShown = -1f;
        private static readonly Color AshEdge = new Color(0.36f, 0.34f, 0.32f);

        private void EnsureAshHaze()
        {
            if (_ashHaze != null || _root == null) return;
            // full screen, behind every screen (under the HUD), never catches touches
            _ashHaze = UiKit.Box("ash-haze");
            _ashHaze.pickingMode = PickingMode.Ignore;
            _ashHaze.style.position = Position.Absolute;
            _ashHaze.style.left = _ashHaze.style.right = _ashHaze.style.top = _ashHaze.style.bottom = 0;
            _ashHaze.style.display = DisplayStyle.None;
            _ashEdges = new VisualElement[4];
            for (int i = 0; i < 4; i++)
            {
                var e = new VisualElement { pickingMode = PickingMode.Ignore };
                e.style.position = Position.Absolute;
                e.style.backgroundImage = new StyleBackground(EdgeTex(i));
                if (i < 2) { e.style.top = e.style.bottom = 0; e.style.width = 260; if (i == 0) e.style.left = 0; else e.style.right = 0; }
                else { e.style.left = e.style.right = 0; e.style.height = i == 2 ? 360 : 240; if (i == 2) e.style.top = 0; else e.style.bottom = 0; }
                _ashEdges[i] = e;
                _ashHaze.Add(e);
            }
            _root.Insert(0, _ashHaze);
        }

        /// <summary>Ash density 0..1 at the jeepney (0 hides the haze).</summary>
        public void SetAshHaze(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Abs(amount - _ashShown) < 0.01f && !(amount == 0f && _ashShown != 0f)) return;
            _ashShown = amount;
            if (amount <= 0.01f)
            {
                if (_ashHaze != null) _ashHaze.style.display = DisplayStyle.None;
                return;
            }
            EnsureAshHaze();
            if (_ashHaze == null) return;
            _ashHaze.style.display = DisplayStyle.Flex;
            var c = AshEdge;
            c.a = 0.85f * amount;
            foreach (var e in _ashEdges) e.style.unityBackgroundImageTintColor = c;
        }
    }
}

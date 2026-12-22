using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Pasada Fever on the HUD: a slim meter under the distance (orange → red → gold as it fills),
    /// and while the fever runs a pulsing gold / magenta glow around the screen edge with the
    /// seconds left on the meter.
    /// </summary>
    public sealed partial class UIManager
    {
        private VisualElement _feverBar, _feverFill, _feverGlow;
        private Label _feverLabel;
        private bool _feverOn;
        private float _feverShown = -1f;

        private static readonly Color FeverOrange = UiKit.Hex("#FF8C1A"), FeverRed = UiKit.Hex("#FF4040"), FeverGold = UiKit.Hex("#FFD640"),
            FeverPink = UiKit.Hex("#FF5AC8"), FeverTrack = new Color(0.1f, 0.06f, 0.2f, 0.75f);

        private VisualElement BuildFeverMeter()
        {
            _feverBar = UiKit.Box("fever-meter");
            _feverBar.pickingMode = PickingMode.Ignore;
            _feverBar.style.width = 330;
            _feverBar.style.height = 34;
            _feverBar.style.marginTop = 8;
            _feverBar.style.backgroundColor = FeverTrack;
            UiKit.Border(_feverBar.style, 4, Color.white, 17);
            _feverBar.style.overflow = Overflow.Hidden;
            _feverFill = UiKit.Box();
            _feverFill.pickingMode = PickingMode.Ignore;
            _feverFill.style.position = Position.Absolute;
            _feverFill.style.left = _feverFill.style.top = _feverFill.style.bottom = 0;
            _feverFill.style.width = Length.Percent(0);
            _feverFill.style.backgroundColor = FeverOrange;
            _feverBar.Add(_feverFill);
            _feverLabel = UiKit.Text("FEVER", 22, Color.white, true, 2f);
            _feverLabel.pickingMode = PickingMode.Ignore;
            _feverLabel.style.position = Position.Absolute;
            _feverLabel.style.left = _feverLabel.style.right = _feverLabel.style.top = _feverLabel.style.bottom = 0;
            _feverLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _feverBar.Add(_feverLabel);
            return _feverBar;
        }

        private void EnsureFeverGlow()
        {
            if (_feverGlow != null || _hud == null) return;
            _feverGlow = UiKit.Box("fever-glow");
            _feverGlow.pickingMode = PickingMode.Ignore;
            _feverGlow.style.position = Position.Absolute;
            _feverGlow.style.left = _feverGlow.style.right = _feverGlow.style.top = _feverGlow.style.bottom = 0;
            _feverGlow.style.display = DisplayStyle.None;
            _hud.Insert(0, _feverGlow); // behind the rest of the HUD
        }

        /// <summary>Meter 0..1; while <paramref name="active"/> it shows the seconds left and the screen glows.</summary>
        public void SetFever(float value, bool active, float secondsLeft)
        {
            if (_feverBar == null) return;
            EnsureFeverGlow();
            float t = Time.unscaledTime;
            if (active != _feverOn)
            {
                _feverOn = active;
                if (_feverGlow != null) _feverGlow.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
                if (active) UiKit.PopIn(_feverBar, 260);
            }
            if (Mathf.Abs(value - _feverShown) > 0.002f || active)
            {
                _feverShown = value;
                _feverFill.style.width = Length.Percent(Mathf.Clamp01(value) * 100f);
                Color c = active ? Color.Lerp(FeverGold, FeverPink, 0.5f + 0.5f * Mathf.Sin(t * 10f))
                    : value < 0.5f ? Color.Lerp(FeverOrange, FeverRed, value * 2f) : Color.Lerp(FeverRed, FeverGold, (value - 0.5f) * 2f);
                _feverFill.style.backgroundColor = c;
                _feverLabel.text = active ? $"FEVER x2 · {Mathf.CeilToInt(secondsLeft)}s" : value >= 0.8f ? "FEVER · MALAPIT NA!" : "FEVER";
            }
            if (active && _feverGlow != null)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(t * 7f);
                var edge = Color.Lerp(FeverGold, FeverPink, 0.5f + 0.5f * Mathf.Sin(t * 3f));
                edge.a = 0.55f * pulse + 0.2f;
                _feverGlow.style.borderTopColor = _feverGlow.style.borderBottomColor = _feverGlow.style.borderLeftColor = _feverGlow.style.borderRightColor = edge;
                float w = 16f + 10f * pulse;
                _feverGlow.style.borderTopWidth = _feverGlow.style.borderBottomWidth = _feverGlow.style.borderLeftWidth = _feverGlow.style.borderRightWidth = w;
            }
        }

        public void HideFever()
        {
            _feverOn = false;
            _feverShown = -1f;
            if (_feverGlow != null) _feverGlow.style.display = DisplayStyle.None;
            if (_feverFill != null) _feverFill.style.width = Length.Percent(0);
            if (_feverLabel != null) _feverLabel.text = "FEVER";
        }
    }
}

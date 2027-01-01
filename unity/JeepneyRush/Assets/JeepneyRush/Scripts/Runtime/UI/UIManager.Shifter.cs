using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Version 2.0 controls:
    ///   • the H-pattern shifter (Settings ▸ Manual style ▸ H-pattern): a leather panel with the slots,
    ///     a knob that is dragged along them (or tap a gear number), gliding through neutral in about
    ///     0.2 s, with the current gear shown beside the knob;
    ///   • the A | M switch under the camera button: automatic or manual during a ride (classic jeepneys).
    /// Steering is not touched.
    /// </summary>
    public partial class UIManager
    {
        private VisualElement _gatePanel, _knob, _gateBadge, _transSwitch, _transA, _transM, _litBar, _litSlot;
        private Label _gateBadgeText;
        private readonly Label[] _gateLabels = new Label[6]; // 1..5, R at the slot ends
        private static readonly int[] GateGears = { 1, 2, 3, 4, 5, ManualRules.ReverseGear };
        private readonly ShiftGate _gate = new ShiftGate();
        private int _gatePointer = -1;
        private float _gateFx, _gateFy; // where the finger is
        private bool _gateDragging;
        private float _gateW = 560f, _gateH = 332f;
        private bool HPattern => Services.Save != null && Services.Save.Data.manualStyle == 1;

        // ------------------------------------------------------------------ H-pattern shifter
        private VisualElement BuildGate()
        {
            var p = new VisualElement { name = "shiftGate" };
            p.pickingMode = PickingMode.Position;
            p.AddToClassList(InteractiveClass);
            p.style.backgroundImage = new StyleBackground(UiKit.Tex("ui_gate_panel"));
            p.style.overflow = Overflow.Hidden; // the knob's stem never pokes out over the pedals
            for (int i = 0; i < 6; i++)
            {
                int g = GateGears[i];
                var l = UiKit.Text(g < 0 ? "R" : g.ToString(), 40, g < 0 ? UiKit.Hex("#FF5A5A") : Color.white, true, 2f);
                l.pickingMode = PickingMode.Ignore;
                l.style.position = Position.Absolute;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                _gateLabels[i] = l;
                p.Add(l);
            }
            // the lit path: from neutral along the bar and up / down the slot of the current gear
            VisualElement LitStrip()
            {
                var e = UiKit.Box();
                e.pickingMode = PickingMode.Ignore;
                e.style.position = Position.Absolute;
                e.style.backgroundColor = new Color(0.24f, 0.88f, 0.48f, 0.55f);
                return e;
            }
            _litBar = LitStrip();
            _litSlot = LitStrip();
            p.Add(_litBar);
            p.Add(_litSlot);
            _knob = UiKit.Icon("ui_gear_knob", 100);
            _knob.pickingMode = PickingMode.Ignore;
            _knob.style.position = Position.Absolute;
            p.Add(_knob);
            _gateBadge = UiKit.Box("gateBadge");
            _gateBadge.pickingMode = PickingMode.Ignore;
            _gateBadge.style.position = Position.Absolute;
            _gateBadge.style.backgroundColor = UiKit.Hex("#123A22");
            _gateBadge.style.alignItems = Align.Center;
            _gateBadge.style.justifyContent = Justify.Center;
            UiKit.Border(_gateBadge.style, 5, Lit, 40);
            _gateBadgeText = UiKit.Text("1", 32, Color.white, true, 2f);
            _gateBadgeText.style.unityTextAlign = TextAnchor.MiddleCenter;
            _gateBadge.Add(_gateBadgeText);
            p.Add(_gateBadge);

            p.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                if (_gatePointer >= 0) return;
                _gatePointer = e.pointerId;
                p.CapturePointer(e.pointerId);
                var (tx, ty) = GatePoint(e.localPosition);
                // near the knob: drag it along the slots; elsewhere: a tap picks the nearest gear
                _gateFx = tx; _gateFy = ty;
                _gateDragging = Mathf.Abs(tx - _gate.X) < 0.2f && Mathf.Abs(ty - _gate.Y) < 0.26f;
                if (_gateDragging) _gate.DragTo(tx, ty);
                else TryGateGear(ShiftGate.Nearest(tx, ty));
                PlaceKnob();
            });
            p.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != _gatePointer || !_gateDragging) return;
                var (tx, ty) = GatePoint(e.localPosition);
                _gateFx = tx; _gateFy = ty;
                _gate.DragTo(tx, ty);
                PlaceKnob();
            });
            void Release(int id)
            {
                if (id != _gatePointer) return;
                _gatePointer = -1;
                bool dragged = _gateDragging;
                _gateDragging = false;
                if (p.HasPointerCapture(id)) p.ReleasePointer(id);
                if (!dragged) return;
                // the gear the knob is in, or (if it stopped short) the gear the finger was aiming for
                int slot = _gate.Slot, aim = ShiftGate.Intended(_gateFx, _gateFy);
                if ((slot == ShiftGate.None || slot == 0) && aim != ShiftGate.None) slot = aim;
                if (slot == ShiftGate.None || !TryGateGear(slot)) _gate.GlideTo(_manualGear); // refused: back to the gear
                else _gate.GlideTo(slot); // glide the rest of the way into the slot
            }
            p.RegisterCallback<PointerUpEvent>(e => Release(e.pointerId));
            p.RegisterCallback<PointerCancelEvent>(e => Release(e.pointerId));
            p.RegisterCallback<PointerCaptureOutEvent>(e => Release(e.pointerId));
            return p;
        }

        private (float, float) GatePoint(Vector3 local) =>
            (Mathf.Clamp01(local.x / Mathf.Max(1f, _gateW)), Mathf.Clamp01(local.y / Mathf.Max(1f, _gateH)));

        /// <summary>Asks the gearbox for a gear from the shifter; the knob glides there when it is taken.</summary>
        private bool TryGateGear(int gear)
        {
            if (gear == ShiftGate.None) return false;
            var s = Services.Game.Session;
            bool ok = s != null && s.SelectGear(gear);
            if (ok) { if (!_gateDragging) _gate.GlideTo(gear); }
            else { _refusedGear = gear; _refusedT = 0.45f; }
            StyleGears();
            return ok;
        }

        /// <summary>Sizes the shifter panel (keeps the picture's shape).</summary>
        private void LayoutGate(float w, float h)
        {
            _gateW = w; _gateH = h;
            _gatePanel.style.width = w;
            _gatePanel.style.height = h;
            bool wide = w > h * 2f; // the slim console's wide panel (same slot fractions, see ShiftGate)
            _gatePanel.style.backgroundImage = new StyleBackground(UiKit.Tex(wide ? "ui_gate_panel_wide" : "ui_gate_panel"));
            float fs = h * (wide ? 0.15f : 0.115f);
            for (int i = 0; i < 6; i++)
            {
                var (sx, sy) = ShiftGate.SlotPos(GateGears[i]);
                var l = _gateLabels[i];
                l.style.fontSize = fs;
                l.style.width = fs * 1.6f;
                l.style.height = fs * 1.4f;
                l.style.left = sx * w + w * 0.056f;
                l.style.top = sy * h - fs * 0.7f;
            }
            float kw = KnobW;
            _knob.style.width = kw;
            _knob.style.height = kw * 380f / 256f;
            float bd = fs * 1.5f; // the circle round the current gear's number
            _gateBadge.style.width = _gateBadge.style.height = bd;
            UiKit.Border(_gateBadge.style, Mathf.Max(3f, h * 0.014f), Lit, bd / 2f);
            _gateBadgeText.style.fontSize = fs;
            float t = h * 0.045f; // lit path thickness
            foreach (var e in new[] { _litBar, _litSlot }) UiKit.Border(e.style, 0, Color.clear, t / 2f);
            PlaceKnob();
        }

        private void PlaceKnob()
        {
            if (_knob == null) return;
            float kw = KnobW;
            // the knob's ball (centre at 128,128 of 256 x 380) sits on the gate point
            _knob.style.left = _gate.X * _gateW - kw / 2f;
            _knob.style.top = _gate.Y * _gateH - kw / 2f;
        }

        private float KnobW => _gateH * 0.38f;

        /// <summary>
        /// The current gear's number circled (in place of its number beside the slot; N beside the middle
        /// of the bar) and the lit path from neutral to that gear.
        /// </summary>
        private void PlaceBadge()
        {
            var (sx, sy) = ShiftGate.SlotPos(_manualGear);
            float fs = _gateH * 0.115f, bd = fs * 1.5f;
            float cx = sx * _gateW + _gateW * 0.056f + fs * 0.8f, cy = sy * _gateH;
            _gateBadge.style.left = cx - bd / 2f;
            _gateBadge.style.top = cy - bd / 2f;
            float t = _gateH * 0.045f, bx = ShiftGate.Cols[1] * _gateW, by = ShiftGate.Bar * _gateH, gx = sx * _gateW, gy = sy * _gateH;
            bool lit = _manualGear != 0 && !_stalledShown;
            Show(_litBar, lit && Mathf.Abs(gx - bx) > 1f);
            Show(_litSlot, lit);
            _litBar.style.left = Mathf.Min(bx, gx) - t / 2f;
            _litBar.style.width = Mathf.Abs(gx - bx) + t;
            _litBar.style.top = by - t / 2f;
            _litBar.style.height = t;
            _litSlot.style.left = gx - t / 2f;
            _litSlot.style.width = t;
            _litSlot.style.top = Mathf.Min(by, gy) - t / 2f;
            _litSlot.style.height = Mathf.Abs(gy - by) + t;
        }

        /// <summary>The gearbox changed gear (START, reversing, switching to manual): the knob glides there.</summary>
        private void GateFollow(int gear, bool snap)
        {
            if (_gatePanel == null || _gateDragging) return;
            if (snap) _gate.Place(gear); else if (_gate.Slot != gear || _gate.Gliding) _gate.GlideTo(gear);
            PlaceKnob();
        }

        private void StyleGate()
        {
            if (_gatePanel == null) return;
            bool blinkOff = _stalledShown && Time.unscaledTime % 0.5f < 0.25f;
            for (int i = 0; i < 6; i++)
            {
                int g = GateGears[i];
                bool cur = g == _manualGear, hint = !cur && ShiftHints && g == _hintGear, refused = g == _refusedGear && _refusedT > 0f;
                _gateLabels[i].style.color = refused ? UiKit.Hex("#FF3B3B") : cur ? (_stalledShown ? UiKit.Hex("#FF3B3B") : Lit)
                                           : hint ? Hint : g < 0 ? UiKit.Hex("#FF5A5A") : Color.white;
                _gateLabels[i].style.scale = new Scale(hint ? new Vector3(1.15f, 1.15f, 1f) : Vector3.one);
                _gateLabels[i].style.visibility = cur ? Visibility.Hidden : Visibility.Visible; // the badge stands there
            }
            PlaceBadge();
            string name = _manualGear < 0 ? "R" : _manualGear == 0 ? "N" : _manualGear.ToString();
            if (_gateBadgeText.text != name) _gateBadgeText.text = name;
            Color ring = _stalledShown ? (blinkOff ? Dim : UiKit.Hex("#FF3B3B")) : _manualGear < 0 ? UiKit.Hex("#FF5A5A") : _manualGear == 0 ? Color.white : Lit;
            _gateBadge.style.borderTopColor = _gateBadge.style.borderBottomColor = _gateBadge.style.borderLeftColor = _gateBadge.style.borderRightColor = ring;
            _gateBadge.style.backgroundColor = _stalledShown ? UiKit.Hex("#3A1216") : _manualGear < 0 ? UiKit.Hex("#3A1418") : UiKit.Hex("#123A22");
        }

        private void TickGate(float dt)
        {
            if (_gatePanel == null || _gateDragging || !_gate.Gliding) return;
            _gate.Tick(dt);
            PlaceKnob();
        }

        // ------------------------------------------------------------------ A | M switch
        private VisualElement BuildTransmissionSwitch()
        {
            var sw = UiKit.Box("transSwitch");
            sw.style.flexDirection = FlexDirection.Row;
            sw.style.alignSelf = Align.FlexEnd;
            sw.style.marginTop = 10;
            sw.style.width = 150;
            sw.style.height = 64;
            sw.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.85f);
            UiKit.Border(sw.style, 4, new Color(1f, 1f, 1f, 0.25f), 32);
            UiKit.Pad(sw.style, 4, 4);
            VisualElement Half(string t, bool manual)
            {
                var h = new VisualElement { name = "trans_" + t };
                h.pickingMode = PickingMode.Position;
                h.AddToClassList(InteractiveClass);
                h.style.flexGrow = 1;
                h.style.alignItems = Align.Center;
                h.style.justifyContent = Justify.Center;
                UiKit.Border(h.style, 0, Color.clear, 26);
                var l = UiKit.Text(t, 30, Color.white, true, 2f);
                l.pickingMode = PickingMode.Ignore;
                h.Add(l);
                h.RegisterCallback<PointerDownEvent>(e =>
                {
                    e.StopPropagation();
                    Services.Game.Session?.SetTransmission(manual);
                });
                return h;
            }
            _transA = Half("A", false);
            _transM = Half("M", true);
            sw.Add(_transA);
            sw.Add(_transM);
            _pedalButtons.Add(sw);
            _transSwitch = sw;
            Show(sw, false);
            return sw;
        }

        /// <summary>Shows the A | M switch (classic jeepneys) and lights the active side.</summary>
        public void SetTransmissionSwitch(bool show, bool manual)
        {
            if (_transSwitch == null) return;
            Show(_transSwitch, show);
            _transA.style.backgroundColor = manual ? Color.clear : UiKit.Hex("#1F7BFF");
            _transM.style.backgroundColor = manual ? UiKit.Hex("#22D065") : Color.clear;
            _transA.Q<Label>().style.color = manual ? new Color(1f, 1f, 1f, 0.5f) : Color.white;
            _transM.Q<Label>().style.color = manual ? Color.white : new Color(1f, 1f, 1f, 0.5f);
        }
    }
}

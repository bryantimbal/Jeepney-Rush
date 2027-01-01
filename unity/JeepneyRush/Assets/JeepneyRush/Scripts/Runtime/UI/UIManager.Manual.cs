using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Manual transmission HUD (classic jeepneys with Manual chosen in Settings ▸ Controls):
    /// SHIFT UP / SHIFT DOWN buttons or the H-pattern gate beside GAS and BRAKE, a rev gauge with
    /// the gear number and a 5-lamp shift light, and the START button after a stall.
    /// </summary>
    public partial class UIManager
    {
        private VisualElement _shiftUpBtn, _shiftDownBtn, _shiftCol, _gateEl, _gateKnob, _manualRow, _revBox, _revNeedle, _startBtn;
        private readonly VisualElement[] _gateSlots = new VisualElement[6]; // gears 1..5, then R
        private readonly VisualElement[] _leds = new VisualElement[5];
        private readonly VisualElement[] _gatePath = new VisualElement[3];
        private Label _revGear;
        private readonly HGate _gate = new HGate();
        private bool _manualOn;
        private int _manualGear = 1, _gatePointer = -1;
        private float _gateW = 220f, _gateH = 330f;
        private const float RevMin = 0f, RevMax = 3500f, RevSweep = 240f;
        private static readonly Color LedOff = new Color(1f, 1f, 1f, 0.18f);

        private int ShifterStyle => Services.Save != null ? Services.Save.Data.shifterStyle : 0;
        private bool ShiftHints => Services.Save == null || Services.Save.Data.shiftHints;

        // ------------------------------------------------------------------ build
        private void BuildManual()
        {
            _shiftUpBtn = TapButton("SHIFT UP", -90f, UiKit.Hex("#FFE27A"), () => Services.Game.Session?.ShiftUp());
            _shiftDownBtn = TapButton("SHIFT DOWN", 90f, UiKit.Hex("#3A4256"), () => Services.Game.Session?.ShiftDown());
            _shiftDownBtn.Q<Label>().style.color = Color.white;
            _shiftCol = UiKit.Box("shiftCol");
            _shiftCol.style.justifyContent = Justify.SpaceBetween;
            _shiftCol.Add(_shiftUpBtn);
            _shiftCol.Add(_shiftDownBtn);
            _pedalButtons.Add(_shiftUpBtn);
            _pedalButtons.Add(_shiftDownBtn);
            _gateEl = BuildGate();
            _pedalButtons.Add(_gateEl);
            _manualRow = UiKit.Box("manualRow");
            _manualRow.style.flexDirection = FlexDirection.Row;
            _manualRow.style.alignItems = Align.FlexEnd;
            _hud.Add(BuildRevGauge());
            _ctlBottom?.RegisterCallback<GeometryChangedEvent>(_ => PlaceRevGauge()); // rotation / layout changes move the gate
            _hud.Add(BuildStartButton());
            Show(_revBox, false);
            Show(_startBtn, false);
        }

        /// <summary>A tap button (one press = one shift), with the arrow icon turned up or down.</summary>
        private VisualElement TapButton(string label, float arrowDeg, Color color, System.Action act)
        {
            var b = new VisualElement { name = label.Replace(' ', '_').ToLowerInvariant() };
            b.pickingMode = PickingMode.Position;
            b.AddToClassList(InteractiveClass);
            b.style.backgroundColor = color;
            UiKit.Border(b.style, 7, UiKit.Ink, 30);
            b.style.borderBottomWidth = 14;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            var ic = UiKit.Icon("ui_steer_left", 64);
            ic.style.rotate = new Rotate(arrowDeg + 180f); // the arrow points left: turned to point up / down
            ic.tintColor = arrowDeg < 0 ? UiKit.Ink : Color.white;
            ic.pickingMode = PickingMode.Ignore;
            b.Add(ic);
            var l = UiKit.Text(label, 24, UiKit.Ink);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.pickingMode = PickingMode.Ignore;
            b.Add(l);
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                b.style.translate = new Translate(0, 6, 0);
                b.style.borderBottomWidth = 8;
                act();
            });
            void Up() { b.style.translate = new Translate(0, 0, 0); b.style.borderBottomWidth = 14; }
            b.RegisterCallback<PointerUpEvent>(_ => Up());
            b.RegisterCallback<PointerLeaveEvent>(_ => Up());
            return b;
        }

        private VisualElement BuildGate()
        {
            var g = new VisualElement { name = "hgate" };
            g.pickingMode = PickingMode.Position;
            g.AddToClassList(InteractiveClass);
            g.style.backgroundColor = new Color(0.1f, 0.1f, 0.14f, 0.92f);
            UiKit.Border(g.style, 7, UiKit.Ink, 34);
            // hint path (dotted green) under the channels' labels
            for (int i = 0; i < _gatePath.Length; i++)
            {
                var p = UiKit.Box();
                p.style.position = Position.Absolute;
                p.style.backgroundColor = UiKit.Hex("#3EE07A");
                p.style.opacity = 0.8f;
                g.Add(p);
                _gatePath[i] = p;
            }
            // the H channels
            for (int c = 0; c < 3; c++) g.Add(Channel());
            g.Add(Channel());
            // slot labels
            string[] names = { "1", "2", "3", "4", "5", "R" };
            for (int i = 0; i < 6; i++)
            {
                var l = UiKit.Text(names[i], 40, i == 5 ? UiKit.Hex("#FF6B6B") : Color.white, true, 1.5f);
                l.style.position = Position.Absolute;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                UiKit.Border(l.style, 0, Color.clear, 40);
                l.pickingMode = PickingMode.Ignore;
                g.Add(l);
                _gateSlots[i] = l;
            }
            // the knob: red ball with a gold ring (a jeepney favourite)
            _gateKnob = UiKit.Box("knob");
            _gateKnob.style.position = Position.Absolute;
            _gateKnob.style.backgroundColor = UiKit.Hex("#E63946");
            UiKit.Border(_gateKnob.style, 6, UiKit.Hex("#F4C430"), 60);
            g.Add(_gateKnob);

            g.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_gatePointer >= 0) return;
                _gatePointer = e.pointerId;
                g.CapturePointer(e.pointerId);
                e.StopPropagation();
                GateDrag(e.localPosition);
            });
            g.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == _gatePointer) GateDrag(e.localPosition); });
            void Release()
            {
                _gatePointer = -1;
                // let go between slots: the knob springs back to the gear you are in
                if (_gate.Slot == HGate.None || _gate.Slot != _manualGear) _gate.Place(_manualGear);
                LayoutGate();
            }
            g.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == _gatePointer) { g.ReleasePointer(e.pointerId); Release(); } });
            g.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == _gatePointer) Release(); });
            g.RegisterCallback<PointerCaptureOutEvent>(_ => { if (_gatePointer >= 0) Release(); });
            _holdReleases.Add(() => { if (_gatePointer >= 0) { if (g.HasPointerCapture(_gatePointer)) g.ReleasePointer(_gatePointer); Release(); } });
            g.RegisterCallback<GeometryChangedEvent>(_ => LayoutGate());
            _gate.Place(1);
            return g;
        }

        private static VisualElement Channel()
        {
            var ch = UiKit.Box();
            ch.style.position = Position.Absolute;
            ch.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            UiKit.Border(ch.style, 3, new Color(1f, 1f, 1f, 0.25f), 16);
            return ch;
        }

        // inner area of the gate where the knob travels (margins leave room for the labels)
        private Rect GateArea()
        {
            float w = _gateEl.resolvedStyle.width, h = _gateEl.resolvedStyle.height;
            if (float.IsNaN(w) || w <= 0) { w = _gateW; h = _gateH; }
            float ls = GateLabelSize(w);
            float mx = w * 0.13f, my = Mathf.Max(h * 0.16f, ls * 1.32f);
            return new Rect(mx, my, w - 2 * mx, h - 2 * my);
        }

        private static float GateLabelSize(float gateW) => Mathf.Clamp(gateW * 0.14f, 34f, 56f);

        private void GateDrag(Vector2 local)
        {
            var a = GateArea();
            _gate.DragTo((local.x - a.x) / Mathf.Max(1f, a.width), (local.y - a.y) / Mathf.Max(1f, a.height));
            int slot = _gate.Slot;
            if (slot != HGate.None && slot != _manualGear)
            {
                // dropped into a slot: the gear engages (click + vibration) – or grinds and bounces back
                var s = Services.Game?.Session;
                bool ok = s != null && s.SelectGear(slot);
                if (!ok)
                {
                    _gate.Place(0); // pushed back out to neutral
                    _gate.DragTo(HGate.SlotOf(slot).x, HGate.Bar);
                }
            }
            LayoutGate();
        }

        private void LayoutGate()
        {
            if (_gateEl == null) return;
            var a = GateArea();
            float cw = Mathf.Max(18f, a.width * 0.13f);
            Vector2 P(float x, float y) => new Vector2(a.x + x * a.width, a.y + y * a.height);
            // channels: 3 columns + the neutral bar
            int ci = 0;
            foreach (var child in _gateEl.Children())
            {
                if (child == _gateKnob || System.Array.IndexOf(_gateSlots, child) >= 0 || System.Array.IndexOf(_gatePath, child) >= 0) continue;
                if (ci < 3)
                {
                    var p = P(ci * 0.5f, 0f);
                    Place(child, p.x - cw / 2, p.y - cw / 2, cw, a.height + cw);
                }
                else
                {
                    var p = P(0f, HGate.Bar);
                    Place(child, p.x - cw / 2, p.y - cw / 2, a.width + cw, cw);
                }
                ci++;
            }
            // labels at the slot ends (outside the channel)
            float gw = _gateEl.resolvedStyle.width; if (float.IsNaN(gw) || gw <= 0) gw = _gateW;
            float ls = GateLabelSize(gw);
            int[] gears = { 1, 2, 3, 4, 5, HGate.Reverse };
            for (int i = 0; i < 6; i++)
            {
                var (sx, sy) = HGate.SlotOf(gears[i]);
                var p = P(sx, sy);
                float dy = sy < 0.5f ? -ls * 0.78f : ls * 0.78f;
                Place(_gateSlots[i], p.x - ls / 2, p.y + dy - ls / 2, ls, ls);
            }
            float ks = Mathf.Clamp(a.width * 0.27f, 44f, 84f);
            var kp = P(_gate.X, _gate.Y);
            Place(_gateKnob, kp.x - ks / 2, kp.y - ks / 2, ks, ks);
            RefreshGateHints();
            PlaceRevGauge();
        }

        private static void Place(VisualElement e, float x, float y, float w, float h)
        {
            e.style.left = x; e.style.top = y; e.style.width = w; e.style.height = h;
        }

        private int _hintGear = -99;

        private void RefreshGateHints()
        {
            int sug = _hintGear;
            int[] gears = { 1, 2, 3, 4, 5, HGate.Reverse };
            for (int i = 0; i < 6; i++)
            {
                bool cur = gears[i] == _manualGear, next = ShiftHints && gears[i] == sug;
                _gateSlots[i].style.backgroundColor = next ? UiKit.Hex("#3EE07A") : cur ? new Color(1f, 1f, 1f, 0.18f) : Color.clear;
                _gateSlots[i].style.color = next ? UiKit.Ink : i == 5 ? UiKit.Hex("#FF6B6B") : Color.white;
            }
            // dotted path from the current gear through neutral to the suggested one
            bool show = ShiftHints && sug >= 1 && _manualGear != HGate.Reverse && _gateEl != null;
            foreach (var p in _gatePath) Show(p, show);
            if (!show) return;
            var a = GateArea();
            Vector2 P(float x, float y) => new Vector2(a.x + x * a.width, a.y + y * a.height);
            var (x0, y0) = HGate.SlotOf(_manualGear < 1 ? 0 : _manualGear);
            var (x1, y1) = HGate.SlotOf(sug);
            float t = 8f;
            var p0 = P(x0, y0); var pb0 = P(x0, HGate.Bar); var pb1 = P(x1, HGate.Bar); var p1 = P(x1, y1);
            Place(_gatePath[0], p0.x - t / 2, Mathf.Min(p0.y, pb0.y), t, Mathf.Abs(pb0.y - p0.y));
            Place(_gatePath[1], Mathf.Min(pb0.x, pb1.x), pb0.y - t / 2, Mathf.Abs(pb1.x - pb0.x) + t, t);
            Place(_gatePath[2], p1.x - t / 2, Mathf.Min(p1.y, pb1.y), t, Mathf.Abs(pb1.y - p1.y));
        }

        private VisualElement BuildRevGauge()
        {
            const float S = 210f;
            _revBox = UiKit.Box("revGauge");
            _revBox.style.position = Position.Absolute;
            _revBox.style.left = _revBox.style.right = 0;
            _revBox.style.bottom = Length.Percent(25);
            _revBox.style.alignItems = Align.Center;
            // shift light: 5 lamps that fill as the revs climb (green, green, yellow, yellow, red)
            var leds = UiKit.Box();
            leds.style.flexDirection = FlexDirection.Row;
            leds.style.marginBottom = 8;
            string[] cols = { "#3EE07A", "#3EE07A", "#FFD60A", "#FFD60A", "#FF3B3B" };
            for (int i = 0; i < 5; i++)
            {
                var l = UiKit.Box();
                l.style.width = l.style.height = 26;
                l.style.marginLeft = l.style.marginRight = 5;
                UiKit.Border(l.style, 3, UiKit.Ink, 13);
                l.style.backgroundColor = LedOff;
                l.userData = UiKit.Hex(cols[i]);
                leds.Add(l);
                _leds[i] = l;
            }
            _revBox.Add(leds);
            var dial = UiKit.Box("dial");
            dial.style.width = dial.style.height = S;
            dial.style.backgroundColor = new Color(0.07f, 0.07f, 0.1f, 0.88f);
            UiKit.Border(dial.style, 7, new Color(0.85f, 0.87f, 0.9f), S / 2);
            _revBox.Add(dial);
            // ticks every 500 rpm; green zone and red zone coloured
            for (int r = 0; r <= 35; r += 5)
            {
                float rpm = r * 100f;
                Color c = rpm >= JeepneyDrivetrain.RedLine ? UiKit.Hex("#FF3B3B") : rpm >= ManualRules.PerfectLow ? UiKit.Hex("#3EE07A") : Color.white;
                dial.Add(Spoke(S, AngleOf(rpm), r % 10 == 0 ? 22f : 14f, r % 10 == 0 ? 6f : 4f, c));
                if (r % 10 == 0)
                {
                    var holder = Spoke(S, AngleOf(rpm), 0f, 0f, Color.clear);
                    var n = UiKit.Text((r / 10).ToString(), 22, Color.white, false);
                    n.style.position = Position.Absolute;
                    n.style.top = 30; n.style.left = S / 2 - 15; n.style.width = 30;
                    n.style.unityTextAlign = TextAnchor.MiddleCenter;
                    n.style.rotate = new Rotate(-AngleOf(rpm));
                    holder.Add(n);
                    dial.Add(holder);
                }
            }
            // green and red bands as short arc segments
            for (float rpm = ManualRules.PerfectLow; rpm < RevMax; rpm += 100f)
                dial.Add(Spoke(S, AngleOf(rpm + 50f), 8f, 10f, rpm >= JeepneyDrivetrain.RedLine ? UiKit.Hex("#FF3B3B") : UiKit.Hex("#3EE07A"), 4f));
            _revGear = UiKit.Text("1", 64, Color.white, true, 2f);
            _revGear.style.position = Position.Absolute;
            _revGear.style.left = 0; _revGear.style.right = 0; _revGear.style.top = S * 0.5f - 6;
            _revGear.style.unityTextAlign = TextAnchor.MiddleCenter;
            dial.Add(_revGear);
            var x100 = UiKit.Text("x1000 rpm", 16, new Color(1, 1, 1, 0.6f), false);
            x100.style.position = Position.Absolute;
            x100.style.left = 0; x100.style.right = 0; x100.style.top = S * 0.3f;
            x100.style.unityTextAlign = TextAnchor.MiddleCenter;
            dial.Add(x100);
            _revNeedle = Spoke(S, AngleOf(JeepneyDrivetrain.IdleRpm), 10f, 6f, UiKit.Hex("#FF8A00"), 0f, S / 2 - 14f);
            dial.Add(_revNeedle);
            var hub = UiKit.Box();
            hub.style.position = Position.Absolute;
            hub.style.width = hub.style.height = 22;
            hub.style.left = hub.style.top = S / 2 - 11;
            hub.style.backgroundColor = UiKit.Hex("#FF8A00");
            UiKit.Border(hub.style, 3, UiKit.Ink, 11);
            dial.Add(hub);
            return _revBox;
        }

        private static float AngleOf(float rpm) => -RevSweep / 2f + RevSweep * Mathf.Clamp01((rpm - RevMin) / (RevMax - RevMin));

        /// <summary>A full-size layer turned to an angle, with a mark at its top edge (ticks, bands, the needle).</summary>
        private static VisualElement Spoke(float size, float deg, float inset, float width, Color color, float length = -1f, float needle = 0f)
        {
            var layer = UiKit.Box();
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.top = 0;
            layer.style.width = layer.style.height = size;
            layer.style.rotate = new Rotate(deg);
            if (width > 0f)
            {
                var m = UiKit.Box();
                m.style.position = Position.Absolute;
                m.style.width = width;
                float len = needle > 0f ? needle : length > 0f ? length : 16f;
                m.style.height = len;
                m.style.left = size / 2 - width / 2;
                m.style.top = needle > 0f ? size / 2 - needle : inset;
                m.style.backgroundColor = color;
                UiKit.Border(m.style, 0, Color.clear, width / 2);
                layer.Add(m);
            }
            return layer;
        }

        private VisualElement BuildStartButton()
        {
            var wrap = UiKit.Box("stallStart");
            wrap.style.position = Position.Absolute;
            wrap.style.left = wrap.style.right = 0;
            wrap.style.top = Length.Percent(38);
            wrap.style.alignItems = Align.Center;
            var b = new VisualElement { name = "start" };
            b.pickingMode = PickingMode.Position;
            b.AddToClassList(InteractiveClass);
            b.style.width = b.style.height = 230;
            b.style.backgroundColor = UiKit.Hex("#FF8A00");
            UiKit.Border(b.style, 9, UiKit.Ink, 115);
            b.style.borderBottomWidth = 18;
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            b.Add(UiKit.Text("START", 56, Color.white, true, 2.5f));
            var tap = UiKit.Text("TAP", 26, UiKit.Ink, false);
            tap.pickingMode = PickingMode.Ignore;
            b.Add(tap);
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                b.style.translate = new Translate(0, 8, 0);
                Services.Game.Session?.RestartEngine();
            });
            b.RegisterCallback<PointerUpEvent>(_ => b.style.translate = new Translate(0, 0, 0));
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.translate = new Translate(0, 0, 0));
            wrap.Add(b);
            _startBtn = wrap;
            return wrap;
        }

        // ------------------------------------------------------------------ session → HUD
        /// <summary>Manual on/off for this run (rebuilds the controls: shifter beside GAS and BRAKE).</summary>
        public void SetManual(bool on)
        {
            _manualOn = on;
            _manualGear = 1;
            _hintGear = -99;
            _gate.Place(1);
            if (_revBox != null) Show(_revBox, on);
            if (_startBtn != null) Show(_startBtn, false);
            ApplyControlLayout(ControlLayout >= 0 ? ControlLayout : GameplaySession.EffectiveSteerMode(Services.Save.Data));
            PlaceRevGauge();
        }

        /// <summary>The gearbox changed gear (shift, START, reversing): the knob and the gauge follow.</summary>
        public void SetManualGear(int gear)
        {
            _manualGear = gear;
            if (_gatePointer < 0) _gate.Place(gear);
            LayoutGate();
        }

        public void ShowStallStart(bool on) { if (_startBtn != null) Show(_startBtn, on && _manualOn); }

        /// <summary>Per-frame manual HUD: needle, shift light, gear number, hints.</summary>
        private void UpdateManualHud(GameplaySession s)
        {
            if (!_manualOn || _revBox == null || s == null) return;
            var g = s.Gearbox;
            float rpm = g.Stalled ? 0f : s.Rpm;
            _revNeedle.style.rotate = new Rotate(AngleOf(rpm));
            float fill = ManualRules.ShiftLight(rpm);
            bool blink = fill >= 1f && Time.unscaledTime % 0.2f < 0.1f; // at the red line the lamps flash
            for (int i = 0; i < 5; i++)
                _leds[i].style.backgroundColor = !blink && fill * 5f > i + 0.01f ? (Color)_leds[i].userData : LedOff;
            string label = s.ReverseGear ? "R" : g.Gear == 0 ? "N" : g.Gear.ToString();
            if (_revGear.text != label) _revGear.text = label;
            _revGear.style.color = g.Stalled ? (Time.unscaledTime % 0.5f < 0.25f ? UiKit.Hex("#FF3B3B") : Color.white) : s.ReverseGear ? UiKit.Hex("#FF6B6B") : Color.white;
            // SHIFT UP glows gold when it is time; SHIFT DOWN lights when the engine labours
            bool hints = ShiftHints;
            if (_shiftUpBtn != null)
            {
                bool up = hints && s.UpshiftHint;
                float k = up && !ReduceMotion ? 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 10f) : 1f;
                _shiftUpBtn.style.scale = new Scale(new Vector3(k, k, 1f));
                _shiftUpBtn.style.backgroundColor = up ? UiKit.Hex("#FFD100") : UiKit.Hex("#FFE27A");
                _shiftDownBtn.style.backgroundColor = hints && s.DownshiftHint ? UiKit.Hex("#5B8CFF") : UiKit.Hex("#3A4256");
            }
            int sug = s.SuggestedGear;
            if (sug != _hintGear) { _hintGear = sug; RefreshGateHints(); }
        }

        /// <summary>Puts the shifter beside the pedals (buttons or the H-pattern gate), or the pedals alone with the automatic.</summary>
        private VisualElement WithShifter(VisualElement pedals, float k, bool lefty, float height, float leftW, float pedalsW)
        {
            if (!_manualOn || _shiftCol == null) return pedals;
            _manualRow.Clear();
            _manualRow.style.flexDirection = lefty ? FlexDirection.RowReverse : FlexDirection.Row;
            VisualElement shifter;
            if (ShifterStyle == 1)
            {
                // as wide as the room between the steering control and the (smaller) pedals allows, up to 380
                float hudW = _hud != null && _hud.resolvedStyle.width > 0 && !float.IsNaN(_hud.resolvedStyle.width) ? _hud.resolvedStyle.width : 1080f;
                float room = hudW - 2 * 30f - leftW - pedalsW - 16f * k - 16f;
                _gateW = Mathf.Clamp(room, 180f * k, 380f * k); // Buttons steering + Large size: ~207, still fits 1080
                _gateH = Mathf.Max(height, 380f * k);
                _gateEl.style.width = _gateW;
                _gateEl.style.height = _gateH;
                _gateEl.style.marginBottom = 56f * k; // raised a little off the bottom edge
                shifter = _gateEl;
            }
            else
            {
                float bw = 150f * k, bh = (height - 16f * k) / 2f;
                foreach (var b in new[] { _shiftUpBtn, _shiftDownBtn }) { b.style.width = bw; b.style.height = bh; }
                _shiftCol.style.height = height;
                shifter = _shiftCol;
            }
            shifter.style.marginRight = lefty ? 0 : 16 * k;
            shifter.style.marginLeft = lefty ? 16 * k : 0;
            _manualRow.Add(shifter);
            _manualRow.Add(pedals);
            return _manualRow;
        }

        /// <summary>Manual with the H-pattern: smaller GAS/BRAKE and the big gate.</summary>
        private bool BigGate => _manualOn && ShifterStyle == 1 && _gateEl != null;

        /// <summary>With the big gate the rev gauge sits just above it (else at a quarter of the screen height).</summary>
        private void PlaceRevGauge()
        {
            if (_revBox == null) return;
            var parent = _revBox.parent;
            if (!BigGate || parent == null || _gateEl.panel == null) { _revBox.style.bottom = Length.Percent(25); return; }
            var gb = _gateEl.worldBound; var pb = parent.worldBound;
            if (float.IsNaN(gb.yMin) || gb.height <= 0 || pb.height <= 0) return;
            float top = gb.yMin - pb.yMin;                       // gate top, in the gauge's parent
            float gaugeH = _revBox.layout.height > 0 && !float.IsNaN(_revBox.layout.height) ? _revBox.layout.height : 260f;
            float bottom = pb.height - top + 12f;
            bottom = Mathf.Min(bottom, pb.height - gaugeH - 240f); // never up into the score
            _revBox.style.bottom = Mathf.Max(bottom, 0f);
        }
    }
}

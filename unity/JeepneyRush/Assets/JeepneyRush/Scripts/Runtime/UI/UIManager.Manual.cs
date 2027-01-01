using JeepneyRush.Logic;
using JeepneyRush.Logic.Audio;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Manual transmission controls (classic jeepneys with Manual chosen in Settings ▸ Controls),
    /// laid out as a driver's console (see ManualConsole):
    ///   • a slim gauge strip: the gear ("2nd GEAR"), a small half-dial rev gauge, the speed and the
    ///     engine lamp (green running, red stalled), TURBO and BUSINA at its ends (portrait);
    ///   • the gear selector: large 1 2 3 4 5 N R buttons, the current gear lit green, the gear to
    ///     shift to next outlined yellow (Shift hints);
    ///   • three pedals: CLUTCH (left thumb side), BRAKE and GAS.
    /// Manual style H-pattern (2.0): the gear selector is replaced by the shifter panel with the knob
    /// (UIManager.Shifter.cs) and the pedals are wide, side by side under it.
    /// Assisted: tap a gear, the clutch works itself. Expert: hold CLUTCH, tap the gear, release.
    /// The START button appears after a stall. Steering is not touched.
    /// </summary>
    public partial class UIManager
    {
        private VisualElement _manualPanel, _clusterRow, _clusterBox, _gearRow, _pedalRow, _clutchBtn, _startBtn;
        private Image _engineLamp;
        private Label _gearName, _clusterSpeed;
        private readonly VisualElement[] _gearBtns = new VisualElement[7];   // 1..5, N, R
        private readonly VisualElement[] _gearGlow = new VisualElement[7];
        private static readonly int[] GearOf = { 1, 2, 3, 4, 5, 0, ManualRules.ReverseGear };
        private bool _manualOn;
        private int _manualGear = 1, _hintGear = -99, _refusedGear = -99;
        private float _refusedT;
        private static readonly Color Lit = new Color(0.24f, 0.88f, 0.48f), Hint = new Color(1f, 0.84f, 0.04f), Dim = new Color(0.23f, 0.26f, 0.34f);

        private bool ShiftHints => Services.Save == null || Services.Save.Data.shiftHints;

        /// <summary>Pedal art for a HoldButton: swaps to the pressed picture instead of the border dip.</summary>
        private sealed class PedalSkin { public Texture2D Up, Down; public bool On; public Color Tint; public string Name; }

        // ------------------------------------------------------------------ build
        private void BuildManual()
        {
            _manualPanel = UiKit.Box("manualPanel");
            _manualPanel.pickingMode = PickingMode.Ignore;
            _manualPanel.style.alignItems = Align.Stretch;

            // cluster row: gauge cluster + BUSINA
            _clusterRow = UiKit.Box("clusterRow");
            _clusterRow.style.flexDirection = FlexDirection.Row;
            _clusterRow.style.alignItems = Align.FlexEnd;
            _clusterBox = BuildCluster();
            _clusterRow.Add(_clusterBox);
            _manualPanel.Add(_clusterRow);
            _midRow = UiKit.Box("consoleMid");
            _midRow.style.alignItems = Align.Center;
            _midRow.style.justifyContent = Justify.SpaceBetween;
            _leftSlot = UiKit.Box("consoleSteer");
            _leftSlot.style.alignItems = Align.Center;
            _rightSlot = UiKit.Box("consoleShifter");
            _rightSlot.style.alignItems = Align.Center;
            _rightSlot.style.justifyContent = Justify.Center;
            _turboSlot = UiKit.Box("consoleTurbo");
            _turboSlot.style.justifyContent = Justify.FlexEnd;
            _wheelClutchRow = UiKit.Box("wheelClutch");

            // gear selector
            _gearRow = UiKit.Box("gearRow");
            _gearRow.style.flexDirection = FlexDirection.Row;
            _gearRow.style.justifyContent = Justify.SpaceBetween;
            _gearRow.style.alignItems = Align.Center;
            _gearRow.style.backgroundColor = new Color(0.08f, 0.09f, 0.13f, 0.92f);
            UiKit.Border(_gearRow.style, 5, UiKit.Ink, 60);
            for (int i = 0; i < 7; i++) _gearRow.Add(GearButton(i));
            _manualPanel.Add(_gearRow);
            _pedalButtons.Add(_gearRow);

            // H-pattern shifter (Manual style ▸ H-pattern)
            _gatePanel = BuildGate();
            _gatePanel.style.alignSelf = Align.Center;
            _manualPanel.Add(_gatePanel);
            _pedalButtons.Add(_gatePanel);

            // pedals
            _clutchBtn = HoldButton("CLUTCH", "ui_pedal_clutch", UiKit.Hex("#1F7BFF"), v => Services.Game.Session?.SetClutch(v));
            _pedalButtons.Add(_clutchBtn);
            _pedalRow = UiKit.Box("pedalRow");
            _pedalRow.style.flexDirection = FlexDirection.Row;
            _pedalRow.style.justifyContent = Justify.SpaceBetween;
            _pedalRow.style.alignItems = Align.FlexEnd;
            _manualPanel.Add(_pedalRow);

            _hud.Add(BuildStartButton());
            Show(_startBtn, false);
        }

        private VisualElement GearButton(int i)
        {
            int gear = GearOf[i];
            var b = new VisualElement { name = "gear_" + (gear == 0 ? "n" : gear < 0 ? "r" : gear.ToString()) };
            b.pickingMode = PickingMode.Position;
            b.AddToClassList(InteractiveClass);
            b.style.alignItems = Align.Center;
            b.style.justifyContent = Justify.Center;
            // soft green halo behind the ring of the current gear
            var glow = UiKit.Box();
            glow.pickingMode = PickingMode.Ignore;
            glow.style.position = Position.Absolute;
            glow.style.left = glow.style.right = glow.style.top = glow.style.bottom = -9;
            UiKit.Border(glow.style, 6, new Color(Lit.r, Lit.g, Lit.b, 0.45f), 80);
            glow.style.display = DisplayStyle.None;
            b.Add(glow);
            _gearGlow[i] = glow;
            var l = UiKit.Text(gear == 0 ? "N" : gear < 0 ? "R" : gear.ToString(), 50, gear < 0 ? UiKit.Hex("#FF5A5A") : Color.white, true, 2f);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            b.Add(l);
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                e.StopPropagation();
                b.style.scale = new Scale(new Vector3(0.9f, 0.9f, 1f));
                var s = Services.Game.Session;
                if (s != null && !s.SelectGear(gear)) { _refusedGear = gear; _refusedT = 0.45f; }
                StyleGears();
            });
            void Up() => b.style.scale = new Scale(Vector3.one);
            b.RegisterCallback<PointerUpEvent>(_ => Up());
            b.RegisterCallback<PointerLeaveEvent>(_ => Up());
            b.RegisterCallback<PointerCancelEvent>(_ => Up());
            _gearBtns[i] = b;
            return b;
        }

        /// <summary>
        /// The slim gauge strip: the gear ("2nd GEAR"), a small half-dial rev gauge (green → yellow →
        /// red at the red line) in the middle, the speed and the engine lamp.
        /// </summary>
        private VisualElement BuildCluster()
        {
            var box = UiKit.Box("cluster");
            box.pickingMode = PickingMode.Ignore;
            box.style.flexGrow = 1;
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            box.style.justifyContent = Justify.SpaceBetween;
            box.style.backgroundColor = new Color(0.03f, 0.04f, 0.06f, 0.92f);
            UiKit.Border(box.style, 4, UiKit.Hex("#2E3446"), 30);
            box.style.paddingLeft = box.style.paddingRight = 14;
            box.style.overflow = Overflow.Visible;

            // left: the gear ("GEAR" turns into STALL or CLUTCH)
            _gearCol = UiKit.Box();
            _gearCol.style.alignItems = Align.Center;
            _gearCol.style.width = 118;
            _gearName = UiKit.Text("1st", 44, Lit, true, 2f);
            _gearWord = UiKit.Text("GEAR", 18, Color.white, true, 1f);
            _gearCol.Add(_gearName);
            _gearCol.Add(_gearWord);
            box.Add(_gearCol);

            // middle: the half dial, its centre near the strip's bottom edge
            _gauge = UiKit.Box("clusterGauge");
            _gauge.pickingMode = PickingMode.Ignore;
            _gauge.style.width = 2 * DialR;
            _gauge.style.alignSelf = Align.Stretch;
            _gauge.style.overflow = Overflow.Visible;
            var dial = UiKit.Box();
            _dial = dial;
            dial.style.position = Position.Absolute;
            dial.style.left = 0;
            dial.style.width = dial.style.height = 2 * DialR;
            float S = 2 * DialR;
            const int Segs = 40;
            for (int i = 0; i < Segs; i++)
            {
                float rpm = (i + 0.5f) / Segs * RevMax;
                dial.Add(Spoke(S, AngleOf(rpm), 2f, 9f, ArcColor(rpm), DialR * 0.13f));
            }
            for (int r = 0; r <= 3; r++)
            {
                var holder = Spoke(S, AngleOf(r * 1000f), 0f, 0f, Color.clear);
                var n = UiKit.Text(r.ToString(), 17, new Color(1f, 1f, 1f, 0.8f), true, 1f);
                n.style.position = Position.Absolute;
                n.style.top = DialR * 0.28f - 10f; n.style.left = DialR - 12f; n.style.width = 24;
                n.style.unityTextAlign = TextAnchor.MiddleCenter;
                n.style.rotate = new Rotate(-AngleOf(r * 1000f));
                holder.Add(n);
                dial.Add(holder);
            }
            _revNeedle = Spoke(S, AngleOf(JeepneyDrivetrain.IdleRpm), 0f, 5f, UiKit.Hex("#FF4D2E"), 0f, DialR * 0.9f);
            dial.Add(_revNeedle);
            var hub = UiKit.Box();
            hub.style.position = Position.Absolute;
            hub.style.width = hub.style.height = 16;
            hub.style.left = hub.style.top = DialR - 8;
            hub.style.backgroundColor = UiKit.Hex("#FF4D2E");
            UiKit.Border(hub.style, 0, Color.clear, 8);
            dial.Add(hub);
            _gauge.Add(dial);
            box.Add(_gauge);

            // right: the speed and the engine lamp
            var right = UiKit.Box();
            right.style.flexDirection = FlexDirection.Row;
            right.style.alignItems = Align.Center;
            var speed = UiKit.Box();
            speed.style.alignItems = Align.Center;
            speed.style.width = 118;
            _clusterSpeed = UiKit.Text("0", 46, Color.white, true, 2f);
            _speedUnit = UiKit.Text("km/h", 18, UiKit.Hex("#CFD5E6"), true, 1f);
            speed.Add(_clusterSpeed);
            speed.Add(_speedUnit);
            right.Add(speed);
            var eng = UiKit.Icon("ui_engine", 44);
            eng.tintColor = Lit;
            eng.style.marginLeft = 10;
            _engineLamp = eng;
            right.Add(eng);
            box.Add(right);
            _pedalButtons.Add(box);
            return box;
        }

        private VisualElement _gearCol, _gauge, _dial, _revNeedle;
        private Label _gearWord, _speedUnit;
        private float _needleDeg = -90f;
        private bool _wordShown;
        private const float RevMax = 3500f, DialR = 86f;

        /// <summary>Strip sizes for its height (the dial is drawn for a 92 high strip and scaled).</summary>
        private void LayoutCluster(float h, float k)
        {
            _clusterBox.style.height = h;
            float z = h / 92f;
            // dial centre 10 above the bottom edge; the arc's top just meets the strip's top
            _dial.style.top = h - 10f * z - DialR;
            _dial.style.scale = new Scale(new Vector3(z, z, 1f));
            _dial.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(50), 0);
            _gauge.style.width = 2 * DialR * z;
            _dial.style.left = (2 * DialR * z - 2 * DialR) / 2f;
            _gearCol.style.width = 118f * k;
            _gearName.style.fontSize = Mathf.Min(44f * k, h * 0.5f);
            _gearWord.style.fontSize = 18f * k;
            _clusterSpeed.style.fontSize = Mathf.Min(46f * k, h * 0.5f);
            _speedUnit.style.fontSize = 18f * k;
            _engineLamp.style.width = _engineLamp.style.height = 44f * k;
        }

        private static Color ArcColor(float rpm)
        {
            if (rpm >= JeepneyDrivetrain.RedLine) return UiKit.Hex("#FF3B3B");
            float t = rpm / JeepneyDrivetrain.RedLine;
            return t < 0.6f ? Color.Lerp(UiKit.Hex("#2BD66B"), UiKit.Hex("#B8E62E"), t / 0.6f)
                            : Color.Lerp(UiKit.Hex("#FFD60A"), UiKit.Hex("#FF8A00"), (t - 0.6f) / 0.4f);
        }

        /// <summary>Half dial: 0 rpm at the left, the top at the middle, 3500 at the right.</summary>
        private static float AngleOf(float rpm) => -90f + 180f * Mathf.Clamp01(rpm / RevMax);

        /// <summary>A full-size layer turned to an angle, with a mark at its top edge (ticks, the arc, the needle).</summary>
        private static VisualElement Spoke(float size, float deg, float inset, float width, Color color, float length = -1f, float needle = 0f)
        {
            var layer = UiKit.Box();
            layer.pickingMode = PickingMode.Ignore;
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
                UiKit.Border(m.style, 0, Color.clear, needle > 0f ? width / 2 : 2f);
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

        // ------------------------------------------------------------------ layout
        private VisualElement _midRow, _leftSlot, _rightSlot, _turboSlot, _wheelClutchRow;

        private bool LandscapeNow => Logic.ScreenLayout.IsLandscape(Screen.width, Screen.height);

        /// <summary>HUD width in UI units (the resolved width once laid out for this orientation).</summary>
        private float HudWidth(bool land)
        {
            float expect = land ? Logic.ScreenLayout.LandscapeHudHeight * Screen.width / (float)Mathf.Max(1, Screen.height) : 1080f;
            float rw = _hud != null ? _hud.resolvedStyle.width : float.NaN, rh = _hud != null ? _hud.resolvedStyle.height : float.NaN;
            // right after the screen turns the HUD still has the old screen's size (the new one is laid
            // out next frame): only a width that fits this screen counts; HudResized lays out again
            _ctlLaidW = Logic.ScreenLayout.UsableHudWidth(rw, rh, land, expect);
            return _ctlLaidW;
        }

        private float _ctlLaidW = -1f;

        /// <summary>The HUD got its size for this screen: lay the controls out again if they were fitted to another width.</summary>
        private void HudResized()
        {
            if (_ctlLeft == null || Services.Save == null || (int)ControlLayout < 0) return;
            float rw = _hud.resolvedStyle.width, rh = _hud.resolvedStyle.height;
            if (float.IsNaN(rw) || float.IsNaN(rh) || rw <= 0 || rh <= 0) return;
            bool land = LandscapeNow;
            if ((rw > rh) != land) return; // not laid out for this screen yet
            if (Mathf.Abs(rw - _ctlLaidW) <= 1f) return;
            ApplyControlLayout(ControlLayout);
        }

        /// <summary>
        /// The manual driver's console.
        /// Portrait (one panel across the screen): TURBO · gauge cluster · BUSINA on top; the steering
        /// control with the shifter (H-pattern or gear buttons) beside it; CLUTCH · BRAKE · GAS along the
        /// bottom, CLUTCH right under the steering control.
        /// Landscape: the steering control with CLUTCH right beside it on the left; cluster + BUSINA,
        /// the shifter and BRAKE · GAS on the right. Left-handed mirrors both. Steering input is untouched.
        /// </summary>
        private void ManualConsole(SteerMode mode, SaveData d, float k, bool lefty, float gap)
        {
            bool land = LandscapeNow, hp = HPattern;
            float hudW = HudWidth(land);
            Show(_gearRow, !hp);
            Show(_gatePanel, hp);
            VisualElement steer = null;
            float steerW = 0f;
            if (mode == SteerMode.Wheel)
            {
                ApplyWheelSettings(d);
                steer = _wheelEl;
                steerW = WheelSize(d);
                if (!land)
                {
                    // portrait console: the wheel a little smaller so the jeepney stays in view (Wheel size still applies)
                    steerW *= ConsoleWheel;
                    _wheelEl.style.width = _wheelEl.style.height = steerW;
                    _wheelImg.style.width = _wheelImg.style.height = steerW;
                }
            }
            else if (mode != SteerMode.Tilt) { steer = SteerRow(k, gap); steerW = 205 * k * 2 + gap; }
            float horn = (land ? 130f : 100f) * k; // portrait: fits the icon + label at their smallest (Shape)
            Shape(_hornBtn, horn, horn, horn / 2, 14);
            Shape(_boostBtn, horn, horn, 36 * k, 14);
            LayoutCluster((land ? 100f : 92f) * k, k);
            foreach (var e in new[] { _manualPanel, _clusterRow, _midRow, _pedalRow, _leftSlot, _rightSlot, _turboSlot, _wheelClutchRow }) e.Clear();
            var row = lefty ? FlexDirection.RowReverse : FlexDirection.Row;
            foreach (var e in new[] { _clusterRow, _midRow, _pedalRow, _wheelClutchRow }) e.style.flexDirection = row;

            if (!land)
            {
                float pad = 12f * k, inner = hudW - 2 * 30f - 2 * pad;
                gap = 12f * k;
                _manualPanel.style.width = StyleKeyword.Auto;
                _manualPanel.style.alignSelf = Align.Stretch;
                _manualPanel.style.backgroundColor = new Color(0.06f, 0.07f, 0.1f, 0.82f);
                UiKit.Border(_manualPanel.style, 5, new Color(1f, 1f, 1f, 0.12f), 44);
                UiKit.Pad(_manualPanel.style, pad, pad);

                // top: TURBO · cluster · BUSINA (the TURBO slot keeps its place when no booster is stored)
                _turboSlot.style.width = horn;
                _turboSlot.style.height = horn;
                _turboSlot.Add(_boostBtn);
                _clusterBox.style.marginLeft = _clusterBox.style.marginRight = gap;
                _clusterRow.Add(_turboSlot);
                _clusterRow.Add(_clusterBox);
                _clusterRow.Add(_hornBtn);
                _hornBtn.style.marginLeft = _hornBtn.style.marginRight = 0;
                _manualPanel.Add(_clusterRow);

                // middle: steering control + shifter
                _midRow.style.marginTop = gap;
                float rightW = steer != null ? inner - steerW - gap : inner;
                if (steer != null)
                {
                    _leftSlot.Add(steer);
                    _midRow.Add(_leftSlot);
                }
                _rightSlot.style.width = rightW;
                _midRow.Add(_rightSlot);
                // the wide shifter panel: as tall as the wheel, the columns far apart (easy to aim 2 → 3)
                if (hp) { float gh = Mathf.Min(rightW / WideGate, 250f * k); LayoutGate(gh * WideGate, gh); _rightSlot.Add(_gatePanel); }
                else { LayoutGearRow(rightW, k); _rightSlot.Add(_gearRow); }
                _manualPanel.Add(_midRow);

                // bottom: CLUTCH (under the steering control) · BRAKE · GAS
                // slim pedals (the icon beside the name) keep the console low
                float pw = Mathf.Min((inner - 2 * gap) / (2f + GasScale), 300f * k);
                _pedalRow.style.marginTop = gap;
                _pedalRow.style.justifyContent = Justify.SpaceBetween;
                _pedalRow.style.alignItems = Align.FlexEnd;
                _pedalRow.Add(SlimPedal(_clutchBtn, "ui_pedals_clutch", pw));
                _pedalRow.Add(SlimPedal(_brakeBtn, "ui_pedals_brake", pw));
                _pedalRow.Add(SlimPedal(_gasBtn, "ui_pedals_gas", pw * GasScale)); // GAS a little bigger: it is held most of the ride
                _manualPanel.Add(_pedalRow);

                _ctlLeft.style.flexGrow = 1;
                _ctlLeft.style.alignItems = Align.Stretch;
                _ctlLeft.Add(_manualPanel);
            }
            else
            {
                // left: TURBO, then the steering control with CLUTCH right beside it
                float cw = 220f * k;
                _boostBtn.style.marginBottom = gap;
                _ctlLeft.Add(_boostBtn);
                _wheelClutchRow.style.alignItems = Align.FlexEnd;
                if (steer != null) _wheelClutchRow.Add(steer);
                _wheelClutchRow.Add(WidePedal(_clutchBtn, "ui_pedalw_clutch", cw));
                _clutchBtn.style.marginLeft = steer != null && !lefty ? gap : 0;
                _clutchBtn.style.marginRight = steer != null && lefty ? gap : 0;
                _ctlLeft.Add(_wheelClutchRow);

                // right: cluster + BUSINA, shifter, BRAKE · GAS
                float room = Mathf.Clamp(hudW - 2 * 30f - (steerW + gap + cw) - 40f * k, 420f, 820f * k);
                _manualPanel.style.width = room;
                _manualPanel.style.alignSelf = lefty ? Align.FlexStart : Align.FlexEnd;
                _manualPanel.style.backgroundColor = Color.clear;
                UiKit.Border(_manualPanel.style, 0, Color.clear, 0);
                UiKit.Pad(_manualPanel.style, 0, 0);
                _clusterBox.style.marginLeft = _clusterBox.style.marginRight = 0;
                _clusterRow.Add(_clusterBox);
                _hornBtn.style.marginLeft = lefty ? 0 : gap;
                _hornBtn.style.marginRight = lefty ? gap : 0;
                _clusterRow.Add(_hornBtn);
                _manualPanel.Add(_clusterRow);
                _rightSlot.style.width = room;
                _rightSlot.style.marginTop = gap;
                if (hp) { float gh = Mathf.Min(room * 700f / 1180f, 240f * k); LayoutGate(gh * 1180f / 700f, gh); _rightSlot.Add(_gatePanel); }
                else { LayoutGearRow(room, k); _rightSlot.Add(_gearRow); }
                _manualPanel.Add(_rightSlot);
                // BRAKE right next to GAS (one thumb rocks between them), the pair on the outer side
                float pw = Mathf.Min((room - gap) / (1f + GasScale), 240f * k);
                _pedalRow.style.marginTop = gap;
                _pedalRow.style.justifyContent = lefty ? Justify.FlexStart : Justify.FlexEnd;
                _pedalRow.style.alignItems = Align.FlexEnd;
                _pedalRow.Add(WidePedal(_brakeBtn, "ui_pedalw_brake", pw));
                _pedalRow.Add(WidePedal(_gasBtn, "ui_pedalw_gas", pw * GasScale));
                _gasBtn.style.marginLeft = lefty ? 0 : gap;
                _gasBtn.style.marginRight = lefty ? gap : 0;
                _manualPanel.Add(_pedalRow);
                _ctlRight.Add(_manualPanel);
            }
            _rightSlot.style.marginTop = land ? gap : 0;
            StyleGears();
        }

        /// <summary>
        /// Portrait console wheel size (of the Wheel size setting), how much bigger GAS is than BRAKE and
        /// the width : height of the wide shifter panel (ui_gate_panel_wide is 1400 x 500).
        /// </summary>
        private const float ConsoleWheel = 0.72f, GasScale = 1.15f, WideGate = 2.8f;

        /// <summary>A slim pedal picture (600 x 230, icon beside the name) at a width.</summary>
        private VisualElement SlimPedal(VisualElement b, string tex, float width)
        {
            WidePedal(b, tex, width);
            b.style.height = width * 230f / 600f;
            return b;
        }

        /// <summary>A wide pedal picture (600 x 420) at a width.</summary>
        private VisualElement WidePedal(VisualElement b, string tex, float width)
        {
            SkinPedal(b, tex, true);
            b.style.width = width;
            b.style.height = width * 420f / 600f;
            b.style.marginTop = b.style.marginBottom = b.style.marginLeft = b.style.marginRight = 0;
            return b;
        }

        /// <summary>Gear buttons style: 1 2 3 4 5 N R in one row at most this wide.</summary>
        private void LayoutGearRow(float width, float k)
        {
            float pad = 10f * k, sp = 8f * k;
            float bs = Mathf.Min(100f * k, (width - 2 * pad - 10f - 6 * sp) / 7f);
            _gearRow.style.width = 7 * bs + 6 * sp + 2 * pad + 10f;
            _gearRow.style.alignSelf = Align.Center;
            _gearRow.style.paddingLeft = _gearRow.style.paddingRight = pad;
            _gearRow.style.paddingTop = _gearRow.style.paddingBottom = pad;
            _gearRow.style.marginBottom = 0;
            for (int i = 0; i < 7; i++)
            {
                var b = _gearBtns[i];
                b.style.width = b.style.height = bs;
                UiKit.Border(b.style, 5, Dim, bs / 2);
                var l = b.Q<Label>();
                if (l != null) l.style.fontSize = bs * 0.5f;
            }
        }

        /// <summary>Pedal art on (manual) or the normal coloured button (automatic).</summary>
        private void SkinPedal(VisualElement b, string tex, bool on)
        {
            if (b == null) return;
            var skin = b.userData as PedalSkin;
            if (skin == null)
            {
                if (!on) return;
                skin = new PedalSkin();
                b.userData = skin;
            }
            if (on && skin.Name != tex)
            {
                // another pedal picture (automatic / gear buttons / H-pattern)
                skin.Name = tex;
                skin.Up = UiKit.Tex(tex);
                skin.Down = UiKit.Tex(tex + "_down");
                if (skin.On) b.style.backgroundImage = new StyleBackground(skin.Up);
            }
            if (skin.On == on) return;
            skin.On = on;
            foreach (var c in b.Children()) c.style.display = on ? DisplayStyle.None : DisplayStyle.Flex;
            if (on)
            {
                skin.Tint = b.style.backgroundColor.value;
                b.style.backgroundColor = Color.clear;
                b.style.backgroundImage = new StyleBackground(skin.Up);
                UiKit.Border(b.style, 0, Color.clear, 0);
                b.style.translate = new Translate(0, 0, 0);
            }
            else
            {
                b.style.backgroundImage = StyleKeyword.None;
                b.style.unityBackgroundImageTintColor = Color.white;
                b.style.backgroundColor = skin.Tint;
                UiKit.Border(b.style, 7, UiKit.Ink, 46);
                b.style.borderBottomWidth = 16;
            }
        }

        private static bool PedalSkinned(VisualElement b) => b != null && b.userData is PedalSkin skin && skin.On;

        /// <summary>HoldButton press / release for pedal art (true = handled here).</summary>
        private static bool PedalPress(VisualElement b, bool down)
        {
            if (!(b.userData is PedalSkin skin) || !skin.On) return false;
            b.style.backgroundImage = new StyleBackground(down ? skin.Down : skin.Up);
            return true;
        }

        // ------------------------------------------------------------------ session → HUD
        /// <summary>Manual on/off for this run (rebuilds the controls).</summary>
        public void SetManual(bool on)
        {
            _manualOn = on;
            _manualGear = 1;
            _hintGear = -99;
            _gateDragging = false;
            _gate.Place(1);
            if (_startBtn != null) Show(_startBtn, false);
            ApplyControlLayout(ControlLayout >= 0 ? ControlLayout : GameplaySession.EffectiveSteerMode(Services.Save.Data));
        }

        /// <summary>The gearbox changed gear (tap, START, reversing): the selector follows.</summary>
        public void SetManualGear(int gear)
        {
            _manualGear = gear;
            GateFollow(gear, false);
            StyleGears();
        }

        public void ShowStallStart(bool on) { if (_startBtn != null) Show(_startBtn, on && _manualOn); }

        private bool _stalledShown;

        /// <summary>Lights the current gear green, the suggested one yellow, a refused one red for a moment.</summary>
        private void StyleGears()
        {
            if (_gearBtns[0] == null) return;
            StyleGate();
            bool blinkOff = _stalledShown && Time.unscaledTime % 0.5f < 0.25f;
            for (int i = 0; i < 7; i++)
            {
                int g = GearOf[i];
                var b = _gearBtns[i];
                bool cur = g == _manualGear, hint = !cur && ShiftHints && g == _hintGear, refused = g == _refusedGear && _refusedT > 0f;
                Color ring = refused ? UiKit.Hex("#FF3B3B") : cur ? (_stalledShown ? (blinkOff ? Dim : UiKit.Hex("#FF3B3B")) : Lit) : hint ? Hint : Dim;
                b.style.borderTopColor = b.style.borderBottomColor = b.style.borderLeftColor = b.style.borderRightColor = ring;
                float w = cur || hint || refused ? 7f : 5f;
                b.style.borderTopWidth = b.style.borderBottomWidth = b.style.borderLeftWidth = b.style.borderRightWidth = w;
                b.style.backgroundColor = cur ? (_stalledShown ? UiKit.Hex("#3A1216") : UiKit.Hex("#123A22"))
                                        : g < 0 ? UiKit.Hex("#3A1418") : g == 0 ? UiKit.Hex("#2E3442") : UiKit.Hex("#1C2130");
                _gearGlow[i].style.display = cur && !_stalledShown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>Per-frame manual HUD: needle, speed, gear name, lamps and gear hints.</summary>
        private void UpdateManualHud(GameplaySession s)
        {
            if (!_manualOn || _manualPanel == null || s == null) return;
            var g = s.Gearbox;
            float rpm = g.Stalled ? 0f : s.Rpm;
            // the needle swings smoothly (no jumps when the gear changes)
            _needleDeg = Mathf.Lerp(_needleDeg, AngleOf(rpm), 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            _revNeedle.style.rotate = new Rotate(_needleDeg);
            TickGate(Time.unscaledDeltaTime);
            string kmh = Mathf.RoundToInt(Mathf.Abs(s.Speed) * 3.6f).ToString();
            if (_clusterSpeed.text != kmh) _clusterSpeed.text = kmh;
            int gear = s.ReverseGear ? ManualRules.ReverseGear : g.Gear;
            string name = ManualRules.GearName(gear);
            if (_gearName.text != name) _gearName.text = name;
            bool blink = Time.unscaledTime % 0.5f < 0.25f;
            Color gc = g.Stalled ? (blink ? UiKit.Hex("#FF3B3B") : Color.white)
                     : gear < 0 ? UiKit.Hex("#FF6B6B") : gear == 0 ? Color.white : Lit;
            _gearName.style.color = gc;
            // GEAR below the number: STALL after a stall, CLUTCH (blue) while the pedal is held
            bool clutch = s.ClutchHeld && !g.Stalled;
            string word = g.Stalled ? "STALL" : clutch ? "CLUTCH" : "GEAR";
            if (_gearWord.text != word) _gearWord.text = word;
            if (clutch != _wordShown) { _wordShown = clutch; _gearWord.style.color = clutch ? UiKit.Hex("#5AB6FF") : Color.white; }
            _engineLamp.tintColor = g.Stalled ? UiKit.Hex("#FF3B3B") : Lit;
            bool restyle = false;
            int sug = s.SuggestedGear;
            if (sug != _hintGear) { _hintGear = sug; restyle = true; }
            if (g.Stalled != _stalledShown || g.Stalled) { _stalledShown = g.Stalled; restyle = true; }
            if (_refusedT > 0f) { _refusedT -= Time.unscaledDeltaTime; restyle = true; }
            if (restyle) StyleGears();
        }
    }
}

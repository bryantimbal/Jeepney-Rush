using System.Collections.Generic;
using JeepneyRush.Logic;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Pop-up words during a run (COIN RUSH, MUNTIK NA, x3 COMBO, ARAY!…). Everything lives in
    /// one lane that starts under the HUD and stops at the horizon, so neither the HUD nor the
    /// road ahead is covered:
    ///   chain chip → info pill → one big callout (slam-in, sunburst, confetti).
    /// Only the big callout fades (to half) when something is close ahead (Callouts.DangerAhead);
    /// the chain chip and info pills stay solid so they are always readable. The lane is shown
    /// only with the driving HUD (never on the home screen or other menus).
    /// Passenger / driver speech bubbles are separate (Say / DriverSay).
    /// </summary>
    public sealed partial class UIManager
    {
        private VisualElement _lane, _laneChip, _pillRow, _hypeArea, _hudTopBox;
        private float _laneY = -1f, _laneAlpha = 1f;
        private bool _laneDim;

        // the big callout on screen (one at a time)
        private VisualElement _hypeEl;
        private Callout _hypeData;
        private Label _hypeCount;
        private int _hypeShown, _hypeTarget, _hypeMerges;
        private long _hypeUntil;

        // info pill (one at a time, short queue)
        private VisualElement _pillEl;
        private string _pillText;
        private long _pillSince;
        private readonly Queue<Callout> _pillQueue = new Queue<Callout>();

        private const float LaneGap = 4f, ChipRowHeight = 56f, PillRowHeight = 50f;
        private const float HypeMaxHeight = 150f, HypeMinHeight = 90f, HypeDesign = 170f;
        /// <summary>The big callout stops this far above the horizon, so the road far ahead stays in view.</summary>
        private const float HorizonClear = 70f;
        private const long HypeHoldMs = 1500, PillHoldMs = 1900, PillMinMs = 800;

        private static long NowMs => (long)(Time.realtimeSinceStartupAsDouble * 1000.0);

        private void BuildCalloutLane()
        {
            _lane = UiKit.Box("callouts");
            _lane.style.position = Position.Absolute;
            _lane.style.left = _lane.style.right = 0;
            _lane.style.top = Length.Percent(24f); // moved under the HUD on the first tick
            _lane.style.alignItems = Align.Center;
            _lane.pickingMode = PickingMode.Ignore;

            _laneChip = UiKit.Box("chainRow");
            _laneChip.style.height = ChipRowHeight;
            _laneChip.style.alignSelf = Align.Stretch;
            _laneChip.style.alignItems = Align.Center;
            _laneChip.style.justifyContent = Justify.Center;
            _lane.Add(_laneChip);

            _pillRow = UiKit.Box("pillRow");
            _pillRow.style.height = PillRowHeight;
            _pillRow.style.alignSelf = Align.Stretch;
            _pillRow.style.alignItems = Align.Center;
            _pillRow.style.justifyContent = Justify.Center;
            _lane.Add(_pillRow);

            _hypeArea = UiKit.Box("hype");
            _hypeArea.style.height = HypeDesign;
            _hypeArea.style.alignSelf = Align.Stretch;
            _hypeArea.style.overflow = Overflow.Hidden; // confetti and rays never spill onto the road
            _lane.Add(_hypeArea);

            _root.Add(_lane);
        }

        // ------------------------------------------------------------------ entry point
        public void Float(string text, FloatKind kind)
        {
            if (_lane == null || string.IsNullOrEmpty(text)) return;
            if (PopupFilter.Muted(text)) return; // small play-by-play the HUD / sounds / scene already show
            var c = Callouts.For(text, (PopKind)(int)kind);
            if (c.Shape == CalloutShape.Pill) { QueuePill(c); return; }
            ShowHype(c);
        }

        /// <summary>See-through lane while traffic or an obstacle is close ahead.</summary>
        public void SetCalloutDim(bool dim) => _laneDim = dim;

        private void ClearCallouts()
        {
            if (_lane == null) return;
            _hypeArea.Clear();
            _pillRow.Clear();
            _pillQueue.Clear();
            _hypeEl = _pillEl = null;
            _hypeCount = null;
            _counting = false;
            _pillText = null;
            _laneDim = false;
            _laneAlpha = 1f;
            _lane.style.opacity = 1f;
            _hypeArea.style.opacity = 1f;
            SetArcade(0, 0, 0f); // the chain chip never outlives the run
        }

        /// <summary>Called from UpdateHud: keeps the lane under the HUD and above the horizon.</summary>
        private void TickCallouts()
        {
            if (_lane == null) return;
            PlaceLane();
            _laneAlpha = Mathf.MoveTowards(_laneAlpha, _laneDim ? 0.5f : 1f, Time.unscaledDeltaTime * 4f);
            _hypeArea.style.opacity = _laneAlpha;
            long now = NowMs;
            if (_pillQueue.Count > 0 && (_pillEl == null || now - _pillSince >= PillMinMs)) ShowPill(_pillQueue.Dequeue());
            if (_hypeEl != null && _hypeUntil > 0 && now >= _hypeUntil) DismissHype();
        }

        private void PlaceLane()
        {
            var parent = _lane.parent;
            if (parent == null || _hudTopBox == null) return;
            var pb = parent.worldBound;
            float hudBottom = _hudTopBox.worldBound.yMax;
            if (float.IsNaN(hudBottom) || hudBottom <= 0) return;
            // active power-up icons sit under the HUD on the left: stay below them too
            if (_powerRow != null && _powerRow.resolvedStyle.display == DisplayStyle.Flex)
                foreach (var c in _powerRow.Children())
                    if (c.resolvedStyle.display == DisplayStyle.Flex) { hudBottom = Mathf.Max(hudBottom, _powerRow.worldBound.yMax - ChipRowHeight * 0.5f); break; }
            float target = hudBottom + LaneGap - pb.yMin;
            _laneY = _laneY < 0 ? target : Mathf.Lerp(_laneY, target, Mathf.Clamp01(Time.unscaledDeltaTime * 8f));
            _lane.style.top = _laneY;

            // the big callout ends at the horizon
            float horizon = HorizonY(pb);
            float avail = horizon - (_laneY + ChipRowHeight + PillRowHeight + (_banner != null && _banner.resolvedStyle.display == DisplayStyle.Flex ? _banner.layout.height : 0));
            float h = Mathf.Clamp(avail - HorizonClear, HypeMinHeight, HypeMaxHeight);
            if (Mathf.Abs(_hypeArea.resolvedStyle.height - h) > 1f) _hypeArea.style.height = h;
        }

        /// <summary>Screen height (panel units, relative to the lane's parent) of the far end of the road.</summary>
        private float HorizonY(Rect parentBound)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var fwd = cam.transform.forward; fwd.y = 0;
                if (fwd.sqrMagnitude > 1e-4f)
                {
                    var p = WorldToPanel(cam.transform.position + fwd.normalized * 160f - Vector3.up * cam.transform.position.y);
                    if (p != null && !float.IsNaN(p.Value.y)) return p.Value.y - parentBound.yMin;
                }
            }
            return parentBound.height * 0.4f;
        }

        // ------------------------------------------------------------------ colours
        private static (Color light, Color dark, Color ray) LookColors(CalloutLook look)
        {
            switch (look)
            {
                case CalloutLook.Blue: return (UiKit.Hex("#E8FBFF"), UiKit.Hex("#0A2F66"), UiKit.Hex("#4DD0FF"));
                case CalloutLook.Green: return (UiKit.Hex("#E9FFE0"), UiKit.Hex("#0B4A17"), UiKit.Hex("#7CFF6B"));
                case CalloutLook.Orange: return (UiKit.Hex("#FFF0C4"), UiKit.Hex("#6A2A00"), UiKit.Hex("#FFB300"));
                case CalloutLook.Pink: return (UiKit.Hex("#FFE6F0"), UiKit.Hex("#5A0020"), UiKit.Hex("#FF4D6D"));
                case CalloutLook.Purple: return (UiKit.Hex("#F3E8FF"), UiKit.Hex("#3B0F7A"), UiKit.Hex("#B565F2"));
                case CalloutLook.Red: return (Color.white, UiKit.Hex("#7A0B06"), UiKit.Hex("#E2231A"));
                case CalloutLook.Grey: return (UiKit.Hex("#C9CFDC"), UiKit.Hex("#3A3F52"), UiKit.Hex("#9AA3B5"));
                default: return (UiKit.Hex("#FFF6B0"), UiKit.Hex("#7A3D00"), UiKit.Hex("#FFD640"));
            }
        }

        private static float TextScale => Services.Save != null ? Accessibility.TextScale(Services.Save.Data.largeText) : 1f;

        private static Label CalloutText(string text, float size, Color fill, Color outline)
        {
            var l = UiKit.Text(text, size, fill, true, 0);
            l.style.whiteSpace = WhiteSpace.NoWrap;
            l.style.unityTextOutlineWidth = 6f;
            l.style.unityTextOutlineColor = outline;
            l.style.textShadow = new TextShadow { offset = new Vector2(0, 6), blurRadius = 2, color = outline };
            return l;
        }

        private static Label Board(string text, bool hit)
        {
            var b = UiKit.Text(text, 34 * TextScale, hit ? Color.white : UiKit.Hex("#D7261E"), true, 0);
            b.style.whiteSpace = WhiteSpace.NoWrap;
            b.style.backgroundColor = hit ? UiKit.Hex("#E2231A") : UiKit.Hex("#FFD640");
            UiKit.Border(b.style, 4, hit ? Color.white : UiKit.Hex("#D7261E"), 12);
            UiKit.Pad(b.style, 2, 18);
            b.style.marginTop = 6;
            b.style.rotate = new Rotate(4);
            return b;
        }

        // ------------------------------------------------------------------ big callouts
        private void ShowHype(Callout c)
        {
            // a second COIN RUSH while one is showing keeps counting instead of replacing it
            if (_hypeEl != null && _hypeData.Key == c.Key && c.Count > 0 && _hypeCount != null)
            {
                _hypeTarget += c.Count;
                _hypeMerges++;
                _hypeUntil = 0; // re-armed when the count finishes
                AddMergeBadge(_hypeEl, _hypeMerges + 1);
                CountUp();
                return;
            }
            if (_hypeEl != null && _hypeData.Key == c.Key && c.Count < 0) { _hypeUntil = NowMs + HypeHoldMs; return; } // same words again: just stay longer
            if (_hypeEl != null) DismissHype(true);
            _counting = false;

            var (light, dark, ray) = LookColors(c.Look);
            float scale = Mathf.Clamp01(_hypeArea.resolvedStyle.height / HypeDesign);
            if (float.IsNaN(scale) || scale <= 0.1f) scale = 1f;
            float ts = TextScale;

            var el = UiKit.Box("callout");
            el.style.position = Position.Absolute;
            el.style.left = el.style.right = el.style.top = el.style.bottom = 0;
            el.style.alignItems = Align.Center;
            el.style.justifyContent = Justify.Center;

            if (c.Shape == CalloutShape.Shatter) { BuildShatter(el, c, ts); }
            else
            {
                VisualElement back = c.Shape == CalloutShape.Hit ? PowBurst(ray, _hypeArea.resolvedStyle.width, _hypeArea.resolvedStyle.height) : Shockwave(c.Tier);
                el.Add(back);
                var body = UiKit.Box();
                body.style.alignItems = Align.Center;
                body.style.scale = new Scale(new Vector3(scale, scale, 1));
                var row = UiKit.Box();
                row.style.flexDirection = FlexDirection.Row;
                row.style.alignItems = Align.Center;
                var title = CalloutText(c.Title, Callouts.TitleSize(c.Title, 74f) * ts, Color.white, dark);
                row.Add(title);
                _hypeCount = null;
                if (c.Count >= 0)
                {
                    _hypeCount = CalloutText("+0", 84f * ts, light, dark);
                    _hypeCount.style.marginLeft = 16;
                    row.Add(_hypeCount);
                }
                body.Add(row);
                Label tag = null;
                if (!string.IsNullOrEmpty(c.Board)) body.Add(tag = Board(c.Board, c.Shape == CalloutShape.Hit));
                body.Add(FireRow(c));
                el.Add(body);
                // "shine": the title starts white and settles into its colour
                Animate(title, 0.45f, k => title.style.color = Color.Lerp(Color.white, light, k));
                if (c.Shape == CalloutShape.Hit) HitIn(body); else { SlamIn(body, c.Tier); if (tag != null) StampIn(tag); }
            }

            _hypeArea.Add(el);
            _hypeEl = el;
            _hypeData = c;
            _hypeMerges = 0;
            _hypeShown = 0;
            _hypeTarget = Mathf.Max(0, c.Count);
            _hypeUntil = c.Count > 0 ? 0 : NowMs + (c.Shape == CalloutShape.Shatter ? 1300 : HypeHoldMs);

            if (!ReduceMotion)
            {
                if (c.Shape == CalloutShape.Hype) Confetti(c.Tier >= 4 ? 30 : 20, ray, c.Tier >= 4);
                if (c.Tier >= 5) _hypeArea.schedule.Execute(() => { if (_hypeEl == el) Confetti(26, light, true); }).StartingIn(260);
                if (c.Key == "MUNTIK NA!") SpeedLines();
            }
            if (c.Count > 0) CountUp();
        }

        private void DismissHype(bool fast = false)
        {
            var el = _hypeEl;
            _hypeEl = null;
            _hypeCount = null;
            if (el == null) return;
            if (ReduceMotion) { Animate(el, 0.2f, k => el.style.opacity = 1 - k, el.RemoveFromHierarchy); return; }
            Animate(el, fast ? 0.15f : 0.3f, k =>
            {
                el.style.opacity = 1 - k;
                el.style.scale = new Scale(new Vector3(1 - 0.45f * k, 1 - 0.45f * k, 1));
                el.style.translate = new Translate(0, -50 * k, 0);
            }, el.RemoveFromHierarchy);
        }

        /// <summary>COIN RUSH: +1, +2, +3… each tick sends a coin up into the coin counter.</summary>
        private bool _counting;

        private void CountUp()
        {
            var label = _hypeCount;
            var el = _hypeEl;
            if (label == null || el == null || _counting) return;
            _counting = true;
            label.schedule.Execute(() =>
            {
                if (_hypeEl != el || _hypeCount != label) { _counting = false; return; }
                if (_hypeShown >= _hypeTarget)
                {
                    _counting = false;
                    if (_hypeUntil == 0) _hypeUntil = NowMs + 900;
                    return;
                }
                _hypeShown++;
                label.text = "+" + _hypeShown;
                if (!ReduceMotion) Animate(label, 0.14f, k => { float s = 1f + Mathf.Sin(k * Mathf.PI) * 0.22f; label.style.scale = new Scale(new Vector3(s, s, 1)); });
                var from = label.worldBound.center;
                if (!float.IsNaN(from.x)) CoinFlyFromPanel(from, 0.42f);
            }).Every(130).Until(() => !_counting);
        }

        private static void AddMergeBadge(VisualElement el, int n)
        {
            var old = el.Q("merge");
            old?.RemoveFromHierarchy();
            var b = UiKit.Text("x" + n, 32, Color.white, true, 0);
            b.name = "merge";
            b.style.position = Position.Absolute;
            b.style.right = Length.Percent(8);
            b.style.top = 6;
            b.style.backgroundColor = UiKit.Hex("#FF2D6F");
            UiKit.Border(b.style, 4, Color.white, 20);
            UiKit.Pad(b.style, 0, 14);
            b.style.rotate = new Rotate(12);
            el.Add(b);
            UiKit.PopIn(b, 220);
        }

        // Slam + shockwave timing (seconds): the words drop in from big, hit at Impact, then
        // squash and stretch: 0.86/1.12 -> 1.1/0.92 -> 0.97/1.03 -> 1 (x/y)
        private const float SlamDrop = 0.16f, SlamSettle = 0.34f;

        private void SlamIn(VisualElement body, int tier)
        {
            float s0 = body.style.scale.value.value.x;
            body.style.rotate = new Rotate(-4);
            if (ReduceMotion) { Animate(body, 0.2f, k => body.style.opacity = k); return; }
            body.style.opacity = 0;
            Animate(body, SlamDrop + SlamSettle, k =>
            {
                float t = k * (SlamDrop + SlamSettle);
                float sx, sy;
                if (t < SlamDrop)
                {
                    float e = t / SlamDrop; e *= e; // accelerate into the road
                    sx = sy = Mathf.Lerp(2.6f, 1f, e);
                    body.style.opacity = Mathf.Clamp01(t / SlamDrop * 3f);
                }
                else
                {
                    float u = (t - SlamDrop) / SlamSettle;
                    (sx, sy) = Squash(u);
                    body.style.opacity = 1;
                }
                body.style.scale = new Scale(new Vector3(sx * s0, sy * s0, 1));
            });
            // tiny shake on impact (bigger for the top tiers)
            Shake(body, tier >= 4 ? 8f : 3.5f, tier >= 4 ? 0.3f : 0.18f, SlamDrop);
        }

        private static (float x, float y) Squash(float u)
        {
            // keyframes at 0, 0.3, 0.65, 1 with smooth steps between them
            var xs = new[] { 0.86f, 1.10f, 0.97f, 1f };
            var ys = new[] { 1.12f, 0.92f, 1.03f, 1f };
            var at = new[] { 0f, 0.3f, 0.65f, 1f };
            for (int i = 0; i < 3; i++)
                if (u <= at[i + 1])
                {
                    float f = Mathf.SmoothStep(0, 1, (u - at[i]) / (at[i + 1] - at[i]));
                    return (Mathf.Lerp(xs[i], xs[i + 1], f), Mathf.Lerp(ys[i], ys[i + 1], f));
                }
            return (1f, 1f);
        }

        /// <summary>The little tag under the words ("AYOS!") stamps down just after the slam.</summary>
        private static void StampIn(VisualElement tag)
        {
            if (ReduceMotion) return;
            tag.style.opacity = 0;
            tag.schedule.Execute(() => Animate(tag, 0.2f, k =>
            {
                float s = k < 0.6f ? Mathf.Lerp(1.9f, 0.92f, k / 0.6f) : Mathf.Lerp(0.92f, 1f, (k - 0.6f) / 0.4f);
                tag.style.scale = new Scale(new Vector3(s, s, 1));
                tag.style.opacity = Mathf.Clamp01(k * 3f);
            })).StartingIn((long)((SlamDrop + 0.1f) * 1000));
        }

        private void HitIn(VisualElement body)
        {
            float s0 = body.style.scale.value.value.x;
            if (ReduceMotion) { Animate(body, 0.2f, k => body.style.opacity = k); return; }
            Animate(body, 0.3f, k =>
            {
                float s = (k < 0.6f ? Mathf.Lerp(0.2f, 1.15f, k / 0.6f) : Mathf.Lerp(1.15f, 1f, (k - 0.6f) / 0.4f)) * s0;
                body.style.scale = new Scale(new Vector3(s, s, 1));
            });
            Shake(body, 14f, 0.45f, 0.3f);
        }

        private static void Shake(VisualElement e, float px, float seconds, float delay)
        {
            e.schedule.Execute(() => Animate(e, seconds, k =>
            {
                float a = px * (1 - k);
                e.style.translate = new Translate(Mathf.Sin(k * 70f) * a, Mathf.Cos(k * 53f) * a * 0.35f, 0);
            }, () => e.style.translate = new Translate(0, 0, 0))).StartingIn((long)(delay * 1000));
        }

        /// <summary>COMBO BROKEN: grey letters that crack and fly apart upward.</summary>
        private void BuildShatter(VisualElement el, Callout c, float ts)
        {
            var (light, dark, _) = LookColors(c.Look);
            var row = UiKit.Box();
            row.style.flexDirection = FlexDirection.Row;
            var letters = new List<Label>();
            foreach (char ch in c.Title)
            {
                var l = CalloutText(ch == ' ' ? "\u00A0" : ch.ToString(), 62f * ts, light, dark);
                row.Add(l);
                letters.Add(l);
            }
            el.Add(row);
            UiKit.PopIn(row, 200);
            if (ReduceMotion) return;
            el.schedule.Execute(() =>
            {
                foreach (var l in letters)
                {
                    var lab = l;
                    float dx = Random.Range(-130f, 130f), dy = Random.Range(-110f, -30f), rot = Random.Range(-160f, 160f);
                    Animate(lab, 0.7f, k =>
                    {
                        float e = 1 - (1 - k) * (1 - k);
                        lab.style.translate = new Translate(dx * e, dy * e, 0);
                        lab.style.rotate = new Rotate(rot * e);
                        lab.style.opacity = 1 - k;
                        lab.style.scale = new Scale(new Vector3(1 - 0.5f * k, 1 - 0.5f * k, 1));
                    });
                }
            }).StartingIn(500);
        }

        private static VisualElement FireRow(Callout c)
        {
            var row = UiKit.Box();
            if (c.Tier < 5 || ReduceMotion) return row;
            // x5: little flames dancing above the words
            row.style.position = Position.Absolute;
            row.style.left = row.style.right = 0;
            row.style.top = -34;
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = Justify.SpaceAround;
            for (int i = 0; i < 7; i++)
            {
                var f = new Image { image = FlameTex, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                f.style.width = 30; f.style.height = 52;
                float phase = i * 0.9f;
                f.schedule.Execute(t =>
                {
                    float s = 0.85f + 0.3f * Mathf.Abs(Mathf.Sin(t.now * 0.012f + phase));
                    f.style.scale = new Scale(new Vector3(1, s, 1));
                }).Every(40);
                row.Add(f);
            }
            return row;
        }

        private static readonly Color ShockBlue = UiKit.Hex("#9FE6FF"), ShockGold = UiKit.Hex("#FFD640");

        /// <summary>
        /// Slam + shockwave: when the words hit, a white flash, two rings (light blue and gold) and a
        /// burst of spark streaks shoot out once and are gone. Nothing keeps spinning behind the text.
        /// </summary>
        private static VisualElement Shockwave(int tier)
        {
            var wrap = UiKit.Box();
            wrap.pickingMode = PickingMode.Ignore;
            wrap.style.position = Position.Absolute;
            wrap.style.left = wrap.style.right = wrap.style.top = wrap.style.bottom = 0;
            if (ReduceMotion) return wrap; // no flashes or bursts
            long hit = (long)(SlamDrop * 1000);

            Image Circle(Texture2D tex, Color col, float size)
            {
                var img = new Image { image = tex, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
                img.tintColor = col;
                img.style.position = Position.Absolute;
                img.style.width = img.style.height = size;
                img.style.left = img.style.top = Length.Percent(50);
                img.style.marginLeft = img.style.marginTop = -size / 2;
                img.style.opacity = 0;
                wrap.Add(img);
                return img;
            }

            // white flash
            var flash = Circle(DiscTex, Color.white, 360);
            wrap.schedule.Execute(() => Animate(flash, 0.22f, k =>
            {
                float s = Mathf.Lerp(0.5f, 1.25f, 1 - (1 - k) * (1 - k));
                flash.style.scale = new Scale(new Vector3(s * 1.3f, s * 0.75f, 1));
                flash.style.opacity = 0.85f * (1 - k);
            })).StartingIn(hit);

            // two rings shooting out once (the gold one just behind the blue one)
            foreach (var (col, delay, reach) in new[] { (ShockBlue, 0L, 2.3f), (ShockGold, 70L, 1.9f) })
            {
                var ring = Circle(RingTex, col, 220);
                wrap.schedule.Execute(() => Animate(ring, 0.42f, k =>
                {
                    float e = 1 - (1 - k) * (1 - k) * (1 - k);
                    float s = Mathf.Lerp(0.35f, reach, e);
                    ring.style.scale = new Scale(new Vector3(s * 1.35f, s, 1));
                    ring.style.opacity = k < 0.15f ? k / 0.15f : 1 - (k - 0.15f) / 0.85f;
                }, ring.RemoveFromHierarchy)).StartingIn(hit + delay);
            }

            // spark streaks flying outward
            int n = tier >= 4 ? 16 : 12;
            for (int i = 0; i < n; i++)
            {
                float ang = (i + Random.Range(-0.3f, 0.3f)) / n * 360f;
                float dist = Random.Range(190f, 280f) * (Mathf.Abs(Mathf.Cos(ang * Mathf.Deg2Rad)) * 0.35f + 0.75f);
                var spark = UiKit.Box();
                spark.pickingMode = PickingMode.Ignore;
                spark.style.position = Position.Absolute;
                spark.style.width = Random.Range(30f, 48f); spark.style.height = 6;
                spark.style.left = spark.style.top = Length.Percent(50);
                spark.style.marginTop = -3;
                spark.style.backgroundColor = i % 3 == 0 ? Color.white : i % 3 == 1 ? ShockGold : ShockBlue;
                UiKit.Border(spark.style, 0, Color.clear, 3);
                spark.style.transformOrigin = new TransformOrigin(0, Length.Percent(50));
                spark.style.rotate = new Rotate(ang);
                spark.style.opacity = 0;
                wrap.Add(spark);
                float rad = ang * Mathf.Deg2Rad, start = 70f;
                wrap.schedule.Execute(() => Animate(spark, 0.36f, k =>
                {
                    float e = 1 - (1 - k) * (1 - k);
                    float d = Mathf.Lerp(start, dist, e);
                    spark.style.translate = new Translate(Mathf.Cos(rad) * d, Mathf.Sin(rad) * d, 0);
                    spark.style.scale = new Scale(new Vector3(Mathf.Lerp(1.2f, 0.3f, k), 1, 1));
                    spark.style.opacity = 1 - k * k;
                }, spark.RemoveFromHierarchy)).StartingIn(hit);
            }
            return wrap;
        }

        /// <summary>
        /// BANGGA! / LAGPAS! comic impact: an ink-outlined red and yellow starburst sized to the
        /// callout area it is given (it used to be a fixed 400×176 and lost its top and bottom spikes
        /// whenever the area was short, e.g. under a checkpoint banner), with a white impact flash,
        /// sparks flying out and a short throb. Everything stays inside the area.
        /// </summary>
        private static VisualElement PowBurst(Color red, float areaW, float areaH)
        {
            if (float.IsNaN(areaH) || areaH < 40f) areaH = HypeDesign;
            if (float.IsNaN(areaW) || areaW < 200f) areaW = 1000f;
            float h = areaH / 1.1f;                               // room for the 1.08× slam overshoot and the throb
            float w = Mathf.Min(areaW * 0.92f, h * 3.1f);         // wide enough for the words
            var wrap = UiKit.Box();
            wrap.pickingMode = PickingMode.Ignore;
            wrap.style.position = Position.Absolute;
            wrap.style.left = wrap.style.right = wrap.style.top = wrap.style.bottom = 0;
            wrap.style.alignItems = Align.Center;
            wrap.style.justifyContent = Justify.Center;

            var burst = UiKit.Box();
            burst.pickingMode = PickingMode.Ignore;
            burst.style.width = w; burst.style.height = h;
            burst.style.alignItems = Align.Center;
            burst.style.justifyContent = Justify.Center;
            wrap.Add(burst);
            // ink outline, red, yellow core, and a soft white highlight in the middle
            foreach (var (col, k) in new[] { (UiKit.Hex("#3A0603"), 1f), (red, 0.9f), (UiKit.Hex("#FFE14D"), 0.74f), (new Color(1f, 1f, 0.86f, 0.75f), 0.42f) })
            {
                var img = new Image { image = PowTex, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
                img.tintColor = col;
                img.style.position = Position.Absolute;
                img.style.width = w * k; img.style.height = h * k;
                burst.Add(img);
            }
            burst.style.rotate = new Rotate(-4);

            if (ReduceMotion) { UiKit.PopIn(wrap, 160); return wrap; }

            // impact: a white flash pops out of the centre and fades
            var flash = new Image { image = PowTex, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore, tintColor = Color.white };
            flash.style.position = Position.Absolute;
            flash.style.width = w * 0.6f; flash.style.height = h * 0.6f;
            wrap.Add(flash);
            Animate(flash, 0.28f, k =>
            {
                float s = Mathf.Lerp(0.3f, 1.35f, k);
                flash.style.scale = new Scale(new Vector3(s, s, 1));
                flash.style.opacity = 1f - k;
            }, () => flash.RemoveFromHierarchy());

            // the burst slams in (overshoot), then throbs and wobbles a little while it holds
            Animate(burst, 0.26f, k =>
            {
                float s = k < 0.65f ? Mathf.Lerp(0.25f, 1.08f, k / 0.65f) : Mathf.Lerp(1.08f, 1f, (k - 0.65f) / 0.35f);
                burst.style.scale = new Scale(new Vector3(s, s, 1));
            }, () => burst.schedule.Execute(t =>
            {
                float ph = t.now * 0.011f;
                float s = 1f + 0.035f * Mathf.Sin(ph);
                burst.style.scale = new Scale(new Vector3(s, s, 1));
                burst.style.rotate = new Rotate(-4f + 1.5f * Mathf.Sin(ph * 0.7f));
            }).Every(33));

            // sparks: short streaks shooting out along the burst's oval, never past the area edge
            for (int i = 0; i < 10; i++)
            {
                float ang = (i / 10f) * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
                var sp = UiKit.Box();
                sp.pickingMode = PickingMode.Ignore;
                sp.style.position = Position.Absolute;
                sp.style.width = Random.Range(18f, 30f);
                sp.style.height = 6f;
                sp.style.backgroundColor = i % 2 == 0 ? Color.white : UiKit.Hex("#FFE14D");
                UiKit.Border(sp.style, 0, Color.clear, 3);
                sp.style.rotate = new Rotate(ang * Mathf.Rad2Deg);
                sp.style.opacity = 0;
                wrap.Add(sp);
                float rx0 = w * 0.3f, ry0 = h * 0.28f, rx1 = w * 0.5f, ry1 = h * 0.46f;
                Animate(sp, 0.42f, k =>
                {
                    float e = 1 - (1 - k) * (1 - k);
                    sp.style.translate = new Translate(dx * Mathf.Lerp(rx0, rx1, e), dy * Mathf.Lerp(ry0, ry1, e), 0);
                    sp.style.opacity = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
                }, () => sp.RemoveFromHierarchy());
            }
            return wrap;
        }

        // ------------------------------------------------------------------ particles
        private static readonly Color[] ConfettiColors =
            { UiKit.Hex("#FFD640"), UiKit.Hex("#FF4D6D"), UiKit.Hex("#4DD0FF"), UiKit.Hex("#7CFF6B"), Color.white };

        /// <summary>Confetti that bursts upward and stays inside the callout area.</summary>
        private void Confetti(int n, Color tint, bool stars)
        {
            var area = _hypeArea;
            float w = area.resolvedStyle.width, h = area.resolvedStyle.height;
            if (float.IsNaN(w) || w <= 0) return;
            for (int i = 0; i < n; i++)
            {
                VisualElement p;
                if (stars && i % 2 == 0)
                {
                    p = UiKit.Icon("ui_star", Random.Range(22f, 34f));
                }
                else
                {
                    p = UiKit.Box();
                    p.style.width = Random.Range(10f, 18f);
                    p.style.height = Random.Range(5f, 8f);
                    p.style.backgroundColor = i % 3 == 0 ? tint : ConfettiColors[i % ConfettiColors.Length];
                }
                p.style.position = Position.Absolute;
                area.Add(p);
                float x0 = w * 0.5f + Random.Range(-60f, 60f), y0 = h * 0.6f;
                float ang = Random.Range(200f, 340f) * Mathf.Deg2Rad, sp = Random.Range(260f, 620f);
                float vx = Mathf.Cos(ang) * sp, vy = Mathf.Sin(ang) * sp, spin = Random.Range(-720f, 720f);
                var part = p;
                Animate(part, 1.1f, k =>
                {
                    float t = k * 1.1f;
                    part.style.left = x0 + vx * t;
                    part.style.top = y0 + vy * t + 700f * t * t;
                    part.style.rotate = new Rotate(spin * t);
                    part.style.opacity = 1 - k * k;
                }, part.RemoveFromHierarchy);
            }
        }

        /// <summary>MUNTIK NA!: white speed streaks whoosh across the callout area.</summary>
        private void SpeedLines()
        {
            var area = _hypeArea;
            float w = area.resolvedStyle.width, h = area.resolvedStyle.height;
            if (float.IsNaN(w) || w <= 0) return;
            for (int i = 0; i < 12; i++)
            {
                var s = UiKit.Box();
                s.style.position = Position.Absolute;
                s.style.height = 4;
                s.style.width = Random.Range(80f, 200f);
                s.style.backgroundColor = new Color(1, 1, 1, 0.75f);
                float y = Random.Range(8f, h - 8f), delay = Random.Range(0f, 0.15f);
                area.Add(s);
                var line = s;
                Animate(line, 0.35f + delay, k =>
                {
                    float kk = Mathf.Clamp01((k * (0.35f + delay) - delay) / 0.35f);
                    line.style.left = Mathf.Lerp(-220f, w + 20f, kk);
                    line.style.top = y;
                }, line.RemoveFromHierarchy);
            }
        }

        // ------------------------------------------------------------------ info pill
        private void QueuePill(Callout c)
        {
            if (c.Title == _pillText && _pillEl != null) { _pillSince = NowMs; return; } // the same message never stacks
            foreach (var q in _pillQueue) if (q.Title == c.Title) return;
            if (_pillEl == null || NowMs - _pillSince >= PillMinMs) { ShowPill(c); return; }
            if (_pillQueue.Count >= 2) _pillQueue.Dequeue();
            _pillQueue.Enqueue(c);
        }

        private void ShowPill(Callout c)
        {
            var old = _pillEl;
            if (old != null) Animate(old, 0.15f, k => old.style.opacity = 1 - k, old.RemoveFromHierarchy);
            var (_, _, ray) = LookColors(c.Look);
            var fg = c.Look == CalloutLook.Red ? UiKit.Hex("#FF8A8A") : c.Look == CalloutLook.Green ? UiKit.Hex("#7EF0A0") : UiKit.Hex("#FFE27A");
            var label = UiKit.Text(c.Title, 28 * TextScale, fg, true, 1.5f);
            label.style.whiteSpace = WhiteSpace.Normal;
            var inner = MarkFor(c.Kind == PopKind.Good ? FloatKind.Good : c.Kind == PopKind.Bad ? FloatKind.Bad : FloatKind.Info, label);
            var pill = UiKit.Box("pill");
            pill.style.position = Position.Absolute;
            pill.style.maxWidth = Length.Percent(86);
            pill.style.flexDirection = FlexDirection.Row;
            pill.style.alignItems = Align.Center;
            pill.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.88f);
            UiKit.Border(pill.style, 4, ray, 28);
            UiKit.Pad(pill.style, 4, 20);
            pill.Add(inner);
            _pillRow.Add(pill);
            _pillEl = pill;
            _pillText = c.Title;
            _pillSince = NowMs;
            var me = pill;
            if (ReduceMotion) pill.style.opacity = 1;
            else Animate(pill, 0.25f, k =>
            {
                float back = 1 + 2.2f * Mathf.Pow(k - 1, 3) + 1.2f * Mathf.Pow(k - 1, 2);
                me.style.translate = new Translate(0, Mathf.LerpUnclamped(-26f, 0f, back), 0);
                me.style.opacity = Mathf.Clamp01(k * 2f);
            });
            if (c.Kind == PopKind.Bad && !ReduceMotion) Shake(pill, 8f, 0.3f, 0.2f);
            me.schedule.Execute(() =>
            {
                if (_pillEl != me) return;
                if (NowMs - _pillSince < PillHoldMs) return;
                _pillEl = null; _pillText = null;
                Animate(me, 0.3f, k => me.style.opacity = 1 - k, me.RemoveFromHierarchy);
            }).Every(100).Until(() => _pillEl != me);
        }

        // ------------------------------------------------------------------ textures (made once, no art files)
        private static Texture2D _disc, _ring, _pow, _flame;

        private static Texture2D DiscTex => _disc != null ? _disc : (_disc = MakeTex(64, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return new Color(1, 1, 1, Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r) * 1.6f); // soft glow
        }));

        private static Texture2D RingTex => _ring != null ? _ring : (_ring = MakeTex(128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return new Color(1, 1, 1, Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.08f)); // thin bright ring
        }));

        // 12 uneven comic spikes whose tips all stay inside the texture (radius ≤ 0.97), so no
        // spike is ever sliced flat at the image edge
        private static Texture2D PowTex => _pow != null ? _pow : (_pow = MakeTex(256, (x, y) =>
        {
            float a = Mathf.Atan2(y, x), r = Mathf.Sqrt(x * x + y * y);
            float uneven = 0.8f + 0.2f * Mathf.Sin(a * 6f + 1.3f) * Mathf.Cos(a * 3f);
            float spikes = 0.6f + 0.34f * uneven * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 6f)), 2.4f);
            return new Color(1, 1, 1, Mathf.Clamp01((spikes - r) * 90f));
        }));

        private static Texture2D FlameTex => _flame != null ? _flame : (_flame = MakeTex(64, (x, y) =>
        {
            // teardrop: round at the bottom, pointed at the top (texture row 0 is the bottom)
            float t = Mathf.Clamp01((y + 1f) / 2f), w = Mathf.Lerp(0.85f, 0.05f, t);
            float d = Mathf.Abs(x) / Mathf.Max(0.01f, w) + Mathf.Max(0, -y - 0.6f) * 2f;
            if (d > 1f) return Color.clear;
            var c = Color.Lerp(UiKit.Hex("#FFF6A8"), UiKit.Hex("#FF3D00"), Mathf.Clamp01(d * 0.7f + t * 0.3f));
            c.a = Mathf.Clamp01((1f - d) * 6f);
            return c;
        }));

        private static Texture2D MakeTex(int size, System.Func<float, float, Color> f)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                    px[j * size + i] = f(i / (size - 1f) * 2f - 1f, j / (size - 1f) * 2f - 1f);
            t.SetPixels(px);
            t.Apply(false, true);
            return t;
        }
    }
}

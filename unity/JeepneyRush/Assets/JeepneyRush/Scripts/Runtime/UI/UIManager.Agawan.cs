using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Agawan ng pasahero on the HUD: a slim race strip in the right HUD column (under VIEW), so
    /// it never covers the road or pushes the pop-ups down: "AGAWAN · RIVAL", a mini track with you
    /// and the rival, metres to the PARA and who's ahead. Plus a small see-through tag over the rival.
    /// </summary>
    public sealed partial class UIManager
    {
        private VisualElement _race, _raceMe, _raceRival, _racePlate;
        private Label _raceTitle, _raceLeft, _raceLead, _racePlateText;
        private static readonly Color RaceBlue = UiKit.Hex("#3D7BFF"), RaceRed = UiKit.Hex("#FF3B30"), RaceGreen = UiKit.Hex("#22D065");

        private VisualElement RaceDot(Color c)
        {
            var j = UiKit.Box();
            j.pickingMode = PickingMode.Ignore;
            j.style.position = Position.Absolute;
            j.style.width = 30; j.style.height = 18; j.style.top = -6; j.style.marginLeft = -15;
            j.style.backgroundColor = c;
            UiKit.Border(j.style, 3, Color.white, 6);
            return j;
        }

        /// <summary>Built into the right HUD column (BuildHud), hidden until a race starts.</summary>
        private VisualElement BuildRace()
        {
            _race = UiKit.Box("agawan");
            _race.pickingMode = PickingMode.Ignore;
            _race.style.width = 400;
            _race.style.marginTop = 10;
            _race.style.backgroundColor = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.82f);
            UiKit.Border(_race.style, 4, RaceRed, 18);
            UiKit.Pad(_race.style, 6, 14);
            var top = UiKit.Box();
            top.style.flexDirection = FlexDirection.Row;
            top.style.justifyContent = Justify.SpaceBetween;
            _raceTitle = UiKit.Text("AGAWAN · RIVAL", 22, RaceRed, true, 0f);
            _raceLead = UiKit.Text("", 22, Color.white, true, 0f);
            top.Add(_raceTitle);
            top.Add(_raceLead);
            _race.Add(top);
            var row = UiKit.Box();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginTop = 6;
            var track = UiKit.Box();
            track.style.flexGrow = 1;
            track.style.height = 8;
            track.style.backgroundColor = new Color(1, 1, 1, 0.3f);
            UiKit.Border(track.style, 0, Color.clear, 4);
            var flag = UiKit.Box(); // the PARA at the end of the track
            flag.style.position = Position.Absolute;
            flag.style.right = -4; flag.style.top = -8; flag.style.width = 8; flag.style.height = 24;
            flag.style.backgroundColor = RaceGreen;
            track.Add(flag);
            _raceRival = RaceDot(RaceRed);
            _raceMe = RaceDot(RaceBlue);
            track.Add(_raceRival);
            track.Add(_raceMe);
            row.Add(track);
            _raceLeft = UiKit.Text("", 22, Color.white, false);
            _raceLeft.style.marginLeft = 14;
            _raceLeft.style.minWidth = 118;
            _raceLeft.style.unityTextAlign = TextAnchor.MiddleRight;
            row.Add(_raceLeft);
            _race.Add(row);
            _race.style.display = DisplayStyle.None;

            _racePlate = UiKit.Box("rival-plate");
            _racePlate.pickingMode = PickingMode.Ignore;
            _racePlate.style.position = Position.Absolute;
            _racePlate.style.backgroundColor = new Color(RaceRed.r, RaceRed.g, RaceRed.b, 0.7f);
            UiKit.Border(_racePlate.style, 0, Color.clear, 10);
            UiKit.Pad(_racePlate.style, 1, 8);
            _racePlateText = UiKit.Text("RIVAL", 18, Color.white, false);
            _racePlate.Add(_racePlateText);
            _racePlate.style.display = DisplayStyle.None;
            return _race;
        }

        /// <summary>Updates the race strip (call every frame while racing). Fractions: 0 = race start, 1 = the stop.</summary>
        public void SetRace(string rival, string stop, int waiting, float metresLeft, float me, float them, bool ahead, Func<Vector3> rivalHead)
        {
            if (_race == null || _hud == null) return;
            if (_racePlate.parent == null) _fxLayer.Add(_racePlate);
            if (_race.style.display == DisplayStyle.None) { _race.style.display = DisplayStyle.Flex; UiKit.PopIn(_race, 200); }
            _raceMe.style.left = Length.Percent(Mathf.Clamp01(me) * 100f);
            _raceRival.style.left = Length.Percent(Mathf.Clamp01(them) * 100f);
            _raceTitle.text = $"AGAWAN · {rival}";
            _raceLead.text = ahead ? "NAUUNA KA!" : "HABOL!";
            _raceLead.style.color = ahead ? RaceGreen : UiKit.Yellow;
            _raceLeft.text = $"PARA x{waiting} · {Mathf.Max(0, Mathf.RoundToInt(metresLeft))}m";
            // small see-through tag just above the rival's roof
            var p = rivalHead != null ? WorldToPanel(rivalHead()) : null;
            if (p.HasValue && !float.IsNaN(p.Value.x))
            {
                _racePlateText.text = rival;
                _racePlate.style.display = DisplayStyle.Flex;
                float w = _racePlate.resolvedStyle.width;
                _racePlate.style.left = p.Value.x - (float.IsNaN(w) ? 60f : w / 2f);
                _racePlate.style.top = p.Value.y - 30f;
            }
            else _racePlate.style.display = DisplayStyle.None;
        }

        public void HideRace()
        {
            if (_race != null) _race.style.display = DisplayStyle.None;
            if (_racePlate != null) _racePlate.style.display = DisplayStyle.None;
        }
    }
}

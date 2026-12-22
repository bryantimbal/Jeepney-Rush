using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>
    /// Agawan ng pasahero on the HUD: a race card under the HUD (right side, clear of the power-up
    /// icons): banner, a track with you and the rival heading for the PARA, how many are waiting,
    /// metres left and who's ahead; plus the rival's nameplate floating over its jeepney.
    /// </summary>
    public sealed partial class UIManager
    {
        private VisualElement _race, _raceTrack, _raceMe, _raceRival, _racePlate;
        private Label _raceStop, _raceLeft, _raceLead, _raceRivalTag, _racePlateText, _raceCount;
        private Func<Vector3> _racePlateAnchor;
        private static readonly Color RaceBlue = UiKit.Hex("#1F63E6"), RaceRed = UiKit.Hex("#E2231A"), RaceGreen = UiKit.Hex("#22D065");

        private VisualElement RaceJeep(Color c)
        {
            var j = UiKit.Box();
            j.pickingMode = PickingMode.Ignore;
            j.style.position = Position.Absolute;
            j.style.width = 50; j.style.height = 30; j.style.top = -9; j.style.marginLeft = -25;
            j.style.backgroundColor = c;
            UiKit.Border(j.style, 4, UiKit.Ink, 9);
            return j;
        }

        private void BuildRace()
        {
            _race = UiKit.Box("agawan");
            _race.pickingMode = PickingMode.Ignore;
            _race.style.position = Position.Absolute;
            _race.style.right = 24;
            _race.style.width = Length.Percent(64);
            var banner = UiKit.Text("AGAWAN NG PASAHERO!", 30, Color.white, true, 3f);
            banner.style.backgroundColor = RaceRed;
            UiKit.Border(banner.style, 4, UiKit.Ink, 22);
            UiKit.Pad(banner.style, 4, 16);
            banner.style.unityTextAlign = TextAnchor.MiddleCenter;
            _race.Add(banner);
            var card = UiKit.Box();
            card.style.marginTop = 6;
            card.style.backgroundColor = new Color(1f, 0.97f, 0.9f, 0.96f);
            UiKit.Border(card.style, 4, UiKit.Ink, 22);
            UiKit.Pad(card.style, 10, 14);
            var row = UiKit.Box();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            var trackWrap = UiKit.Box();
            trackWrap.style.flexGrow = 1;
            trackWrap.style.height = 64;
            trackWrap.style.justifyContent = Justify.FlexEnd;
            _raceRivalTag = UiKit.Text("RIVAL", 20, RaceRed, true, 0f);
            _raceRivalTag.style.position = Position.Absolute;
            _raceRivalTag.style.top = 0;
            trackWrap.Add(_raceRivalTag);
            _raceTrack = UiKit.Box();
            _raceTrack.style.height = 14;
            _raceTrack.style.marginBottom = 12;
            _raceTrack.style.backgroundColor = UiKit.Hex("#D6CEBE");
            UiKit.Border(_raceTrack.style, 3, UiKit.Ink, 7);
            _raceMe = RaceJeep(RaceBlue);
            _raceRival = RaceJeep(RaceRed);
            _raceTrack.Add(_raceRival);
            _raceTrack.Add(_raceMe);
            trackWrap.Add(_raceTrack);
            row.Add(trackWrap);
            var para = UiKit.Box();
            para.style.width = 84; para.style.height = 72; para.style.marginLeft = 14;
            para.style.backgroundColor = RaceGreen;
            UiKit.Border(para.style, 4, UiKit.Ink, 16);
            para.style.alignItems = Align.Center; para.style.justifyContent = Justify.Center;
            para.Add(UiKit.Text("PARA", 22, Color.white, true, 2f));
            _raceCount = UiKit.Text("x4", 30, UiKit.Yellow, true, 2.5f);
            para.Add(_raceCount);
            row.Add(para);
            card.Add(row);
            var bottom = UiKit.Box();
            bottom.style.flexDirection = FlexDirection.Row;
            bottom.style.justifyContent = Justify.SpaceBetween;
            _raceStop = UiKit.Text("QUIAPO", 22, UiKit.Ink, false);
            _raceLeft = UiKit.Text("", 22, UiKit.Ink, false);
            _raceLead = UiKit.Text("", 22, RaceRed, true, 0f);
            bottom.Add(_raceStop);
            bottom.Add(_raceLead);
            card.Add(bottom);
            _race.Add(card);
            _race.style.display = DisplayStyle.None;

            _racePlate = UiKit.Box("rival-plate");
            _racePlate.pickingMode = PickingMode.Ignore;
            _racePlate.style.position = Position.Absolute;
            _racePlate.style.backgroundColor = RaceRed;
            UiKit.Border(_racePlate.style, 4, UiKit.Ink, 18);
            UiKit.Pad(_racePlate.style, 2, 14);
            _racePlateText = UiKit.Text("RIVAL", 24, Color.white, false);
            _racePlate.Add(_racePlateText);
            _racePlate.style.display = DisplayStyle.None;
        }

        /// <summary>Shows the race card (call every frame while racing). Fractions are 0 = race start, 1 = the stop.</summary>
        public void SetRace(string rival, string stop, int waiting, float metresLeft, float me, float them, bool ahead, Func<Vector3> rivalHead)
        {
            if (_hud == null) return;
            if (_race == null) BuildRace();
            if (_race.parent == null) _hud.Add(_race);
            if (_racePlate.parent == null) _hud.Add(_racePlate);
            if (_race.style.display == DisplayStyle.None) { _race.style.display = DisplayStyle.Flex; UiKit.PopIn(_race, 240); }
            float top = _hudTopBox != null && _hudTopBox.worldBound.yMax > 0 && _hud.worldBound.height > 0 ? _hudTopBox.worldBound.yMax - _hud.worldBound.yMin + 6 : 260;
            _race.style.top = top;
            _raceMe.style.left = Length.Percent(Mathf.Clamp01(me) * 100f);
            _raceRival.style.left = Length.Percent(Mathf.Clamp01(them) * 100f);
            _raceRivalTag.text = rival;
            _raceRivalTag.style.left = Length.Percent(Mathf.Clamp(them * 100f - 12f, 0f, 70f));
            _raceCount.text = "x" + waiting;
            _raceStop.text = $"{stop} · {Mathf.Max(0, Mathf.RoundToInt(metresLeft))} m";
            _raceLead.text = ahead ? "NAUUNA KA!" : "NAUUNA SIYA!";
            _raceLead.style.color = ahead ? RaceBlue : RaceRed;
            // nameplate over the rival jeepney
            _racePlateAnchor = rivalHead;
            _racePlateText.text = "RIVAL · " + rival;
            var p = rivalHead != null ? WorldToPanel(rivalHead()) : null;
            if (p.HasValue && !float.IsNaN(p.Value.x))
            {
                _racePlate.style.display = DisplayStyle.Flex;
                float w = _racePlate.resolvedStyle.width;
                _racePlate.style.left = p.Value.x - (float.IsNaN(w) ? 120f : w / 2f);
                _racePlate.style.top = p.Value.y - 54f;
            }
            else _racePlate.style.display = DisplayStyle.None;
        }

        /// <summary>Bottom of the race card in panel space (the pop-up lane stays under it), or 0.</summary>
        private float RaceBottom => _race != null && _race.resolvedStyle.display == DisplayStyle.Flex ? _race.worldBound.yMax : 0f;

        public void HideRace()
        {
            if (_race != null) _race.style.display = DisplayStyle.None;
            if (_racePlate != null) _racePlate.style.display = DisplayStyle.None;
            _racePlateAnchor = null;
        }
    }
}

using UnityEngine;
using UnityEngine.UIElements;

namespace JeepneyRush
{
    /// <summary>"Rate us" card (when Google's in-app review is not available) – see ReviewPrompt.</summary>
    public partial class UIManager
    {
        private VisualElement _rate;

        private void BuildRate()
        {
            _rate = ModalShell("rate", "SALAMAT, TSUPER!", out var card);
            var face = UiKit.Icon("ui_kanor", 200);
            face.style.alignSelf = Align.Center;
            face.style.marginBottom = 16;
            card.Add(face);
            var t = UiKit.Text("Nag-eenjoy ka ba sa Jeepney Rush? Isang review sa Google Play ay malaking tulong sa amin!", 40, UiKit.Ink, false);
            t.style.marginBottom = 20;
            card.Add(t);
            card.Add(UiKit.Button("I-RATE SA GOOGLE PLAY", () => { CloseModal(); ReviewPrompt.OpenStore(); }, UiKit.Yellow, UiKit.Ink, 44, 130));
            card.Add(UiKit.Button("MAMAYA NA", CloseModal, Color.white, UiKit.Ink, 40, 110));
        }

        /// <summary>Shown over the results screen at a happy moment (at most once every 30 days).</summary>
        public void ShowRateCard()
        {
            if (_rate == null) return;
            _rate.schedule.Execute(() =>
            {
                if (_gameOver != null && _gameOver.resolvedStyle.display != DisplayStyle.None) OpenModal(_rate);
            }).StartingIn(1500);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace JeepneyRush.Logic
{
    /// <summary>Same order as UIManager.FloatKind.</summary>
    public enum PopKind { Good, Bad, Info, Big }

    /// <summary>How a pop-up word is drawn.</summary>
    public enum CalloutShape
    {
        /// <summary>Small pill in the info row (most messages).</summary>
        Pill,
        /// <summary>Big slam-in word with a spinning sunburst and confetti.</summary>
        Hype,
        /// <summary>Red comic "POW" burst that shakes (bumps, crashes).</summary>
        Hit,
        /// <summary>Grey letters that break apart (COMBO BROKEN).</summary>
        Shatter,
    }

    public enum CalloutLook { Gold, Blue, Green, Orange, Pink, Purple, Red, Grey }

    public struct Callout
    {
        public CalloutShape Shape;
        public CalloutLook Look;
        public string Title;
        /// <summary>Small jeepney sign-board under the title (null = none).</summary>
        public string Board;
        /// <summary>COIN RUSH: the number counts up to this (-1 = no count-up).</summary>
        public int Count;
        /// <summary>Combo multiplier (0 = not a combo).</summary>
        public int Tier;
        /// <summary>Callouts with the same key merge instead of replacing each other.</summary>
        public string Key;
        public PopKind Kind;
    }

    /// <summary>
    /// Pop-up words during a run. They live in one lane between the HUD and the horizon, so the
    /// road ahead is never covered: one big callout at a time, plus a single info pill.
    /// </summary>
    public static class Callouts
    {
        public const int MaxTitleChars = 16;

        private static readonly Regex Rush = new Regex(@"^COIN RUSH! \+(\d+)$");
        private static readonly Regex Combo = new Regex(@"^x(\d+) COMBO!$");
        private static readonly Regex NearMiss = new Regex(@"^MUNTIK NA! \+(\d+)$");
        private static readonly Regex Ouch = new Regex(@"^(HUMP|LUBAK)! ARAY!$");
        private static readonly Regex Amount = new Regex(@"^(.+?)\s+([+\-]\d[\d,]*)$");

        /// <summary>Filipino hype word for a combo multiplier.</summary>
        public static string TierWord(int multiplier) =>
            multiplier >= 5 ? "SOLID!" : multiplier == 4 ? "LODI!" : multiplier == 3 ? "PETMALU!" : "AYOS!";

        public static CalloutLook TierLook(int multiplier) =>
            multiplier >= 5 ? CalloutLook.Pink : multiplier == 4 ? CalloutLook.Orange : multiplier == 3 ? CalloutLook.Green : CalloutLook.Blue;

        public static Callout For(string text, PopKind kind)
        {
            text = (text ?? "").Trim();
            var c = new Callout { Shape = CalloutShape.Pill, Look = Pill(kind), Title = text, Count = -1, Key = text, Kind = kind };
            Match m;
            switch (kind)
            {
                case PopKind.Big:
                    c.Shape = CalloutShape.Hype;
                    c.Look = CalloutLook.Gold;
                    if ((m = Rush.Match(text)).Success)
                    {
                        c.Title = "COIN RUSH!";
                        c.Count = int.Parse(m.Groups[1].Value);
                        c.Key = "rush";
                        return c;
                    }
                    if ((m = Combo.Match(text)).Success)
                    {
                        int tier = int.Parse(m.Groups[1].Value);
                        c.Tier = tier;
                        c.Board = TierWord(tier);
                        c.Look = TierLook(tier);
                        return c;
                    }
                    if ((m = NearMiss.Match(text)).Success)
                    {
                        c.Title = "MUNTIK NA!";
                        c.Board = "+" + m.Groups[1].Value + " · ASTIG!";
                        c.Look = CalloutLook.Blue;
                        return c;
                    }
                    SplitBoard(ref c);
                    if (text.Contains("GEM")) c.Look = CalloutLook.Purple;
                    else if (text.StartsWith("TURBO")) c.Look = CalloutLook.Orange;
                    else if (text.StartsWith("TERMINAL") || text.StartsWith("BUHAY PA") || text.StartsWith("CONTRACT DONE")) c.Look = CalloutLook.Green;
                    else if (text.Contains("GAS") || text.Contains("LOWBAT") || text.Contains("BATT") || text.Contains("KURYENTE") || text.Contains("PULIS") || text.Contains("BUSTED")) c.Look = CalloutLook.Red;
                    return c;
                case PopKind.Bad:
                    if (text == "COMBO BROKEN") { c.Shape = CalloutShape.Shatter; c.Look = CalloutLook.Grey; return c; }
                    if ((m = Ouch.Match(text)).Success)
                    {
                        c.Shape = CalloutShape.Hit; c.Look = CalloutLook.Red;
                        c.Title = "ARAY!"; c.Board = m.Groups[1].Value + "!";
                        return c;
                    }
                    if (text == "BANGGA!" || text.StartsWith("LAGPAS!"))
                    {
                        c.Shape = CalloutShape.Hit; c.Look = CalloutLook.Red;
                        SplitBoard(ref c);
                        return c;
                    }
                    return c;
                default:
                    return c;
            }
        }

        private static CalloutLook Pill(PopKind kind) =>
            kind == PopKind.Good ? CalloutLook.Green : kind == PopKind.Bad ? CalloutLook.Red : CalloutLook.Gold;

        /// <summary>"CONTRACT DONE! +50 · +200" → title + board; "LAGPAS! -3" → "LAGPAS!" + "-3".</summary>
        private static void SplitBoard(ref Callout c)
        {
            string t = c.Title;
            int dot = t.IndexOf(" · ", StringComparison.Ordinal);
            if (dot > 0) { c.Board = t.Substring(dot + 3); c.Title = t.Substring(0, dot); return; }
            var m = Amount.Match(t);
            if (m.Success && m.Groups[1].Value.Length >= 3) { c.Title = m.Groups[1].Value; c.Board = m.Groups[2].Value; }
        }

        /// <summary>Title font size: long titles shrink so they stay on one line.</summary>
        public static float TitleSize(string title, float baseSize)
        {
            int n = string.IsNullOrEmpty(title) ? 1 : title.Length;
            return n <= 11 ? baseSize : Math.Max(baseSize * 0.55f, baseSize * 11f / n);
        }

        /// <summary>
        /// True when something solid is close ahead in or next to the jeepney's lane: the
        /// pop-up lane then goes see-through so it never hides what you are about to hit.
        /// </summary>
        public static bool DangerAhead(IReadOnlyList<PassCandidate> items, float halfWidth, float speed)
        {
            if (items == null) return false;
            float reach = Math.Max(20f, speed * 3f); // the pop-ups cover the far road: look 3 s ahead
            for (int i = 0; i < items.Count; i++)
            {
                var p = items[i];
                if (!p.Eligible) continue;
                float front = p.Z - p.HalfLength;
                if (front <= 0f || front > reach) continue;
                if (Math.Abs(p.X) < halfWidth + p.HalfWidth + 1.2f) return true; // also cars half in your lane
            }
            return false;
        }
    }
}

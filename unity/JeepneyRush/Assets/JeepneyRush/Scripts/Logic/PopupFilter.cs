using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Which pop-up words are worth a spot on screen. Kept: the exciting ones (COMBO bursts, COIN
    /// RUSH, MUNTIK NA, power-ups, FEVER, agawan wins and losses, postcards, gems) and the ones
    /// you need to act on (hazard and stop warnings, weather alerts, tickets, crashes, losing riders,
    /// low fuel). Muted: small play-by-play that the HUD, the sounds, the speech bubbles or the
    /// scene already show (ARAY on a hump, RATING −0.3, +2 SAKAY, tips, "it stopped raining",
    /// day/night announcements, gear changes…), which crowded the road.
    /// </summary>
    public static class PopupFilter
    {
        /// <summary>Exact texts that are never shown.</summary>
        private static readonly string[] MutedExact =
        {
            "PUTIK!", "BAHA!", "BAHA! LUSONG!", "PARA!", "ARANGKADA! (GAS)", "R · ATRAS", "D · ARANGKADA",
            "DING-DING! MAY BABABA", "KUMALMA NA ANG MGA PASAHERO", "FEVER x2 PAMASAHE!", "TUMILA NA ANG ULAN!",
            "PALUBOG NA ANG ARAW...", "MAGUUMAGA NA...", "GABI NA! · BUKAS ANG ILAW", "UMAGA NA!",
            "LUMUWAG NA ANG DAAN!", "PAAKYAT! MABIGAT ANG ARANGKADA", "REGEN · NAG-CHA-CHARGE",
            "TAPOS ANG FEVER · ULIT TAYO!", "NAKA-TURBO NA!", "HINDI NAKIKINIG ANG KALABAW", "+1 PAROL!",
            "SUMABIT SA LIKOD!", "TINDERA + BAYONG (2 UPUAN)", "NAGMAMADALI · BILISAN!",
        };

        /// <summary>Texts starting with these are never shown.</summary>
        private static readonly string[] MutedPrefix =
        {
            "RATING ",        // the rating on the HUD already moves
            "TIP +",          // the coin counter goes up
            "SUNOD-SUNOD x",  // streak multiplier
            "DAHAN-DAHAN! +", // smooth hump bonus
            "SMOOTH NA LIKO +",
            "TALO SI ",       // NAUNA KA! already says it
            "TALSIK SI ",
        };

        public static bool Muted(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            text = text.Trim();
            foreach (var m in MutedExact) if (text == m) return true;
            foreach (var p in MutedPrefix) if (text.StartsWith(p, StringComparison.Ordinal)) return true;
            if (text.EndsWith("ARAY!", StringComparison.Ordinal)) return true;               // HUMP! ARAY! / LUBAK! ARAY!
            if (text.EndsWith(" NAKASABIT!", StringComparison.Ordinal)) return true;          // 2 NAKASABIT!
            if (text.StartsWith("+", StringComparison.Ordinal) && text.EndsWith(" SAKAY!", StringComparison.Ordinal)) return true; // +2 SAKAY!
            if (text.EndsWith(" SUMAKAY", StringComparison.Ordinal) && !text.StartsWith("LOLA", StringComparison.Ordinal)) return true; // ESTUDYANTE SUMAKAY…
            return false;
        }
    }
}

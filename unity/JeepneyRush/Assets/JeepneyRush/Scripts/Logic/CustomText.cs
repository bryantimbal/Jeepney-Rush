using System;
using System.Text;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// The talyer's custom text: the operator's name painted along both sides of the jeepney and its
    /// plate number. Only letters the painted lettering can draw (<see cref="Geometry.StrokeFont"/>)
    /// survive; rude words are refused (the text shows in screenshots and store-style shares).
    /// </summary>
    public static class CustomText
    {
        public const int NameMax = 16, PlateMax = 8;
        /// <summary>Characters the lettering can paint (besides A–Z and 0–9).</summary>
        public const string NamePunctuation = " -.&'!";

        /// <summary>Upper-cases, keeps A–Z, 0–9 and <see cref="NamePunctuation"/> (Ñ → N), collapses spaces, max <see cref="NameMax"/>. Rude words → "".</summary>
        public static string CleanName(string s) => Clean(s, NameMax, NamePunctuation);

        /// <summary>Plate: A–Z, 0–9 and one space between groups, max <see cref="PlateMax"/>. Rude words → "".</summary>
        public static string CleanPlate(string s) => Clean(s?.Replace('-', ' ').Replace('.', ' '), PlateMax, " ");

        private static string Clean(string s, int max, string punct)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char raw in s.ToUpperInvariant())
            {
                char ch = raw == 'Ñ' ? 'N' : raw == '’' || raw == '`' ? '\'' : raw;
                bool ok = (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || punct.IndexOf(ch) >= 0;
                if (!ok) continue;
                if (ch == ' ' && (sb.Length == 0 || sb[sb.Length - 1] == ' ')) continue;
                sb.Append(ch);
            }
            string r = sb.ToString().Trim();
            if (r.Length > max) r = r.Substring(0, max).TrimEnd();
            return IsRude(r) ? "" : r;
        }

        // common English / Filipino profanity and slurs. Long ones are caught anywhere (letters only, so
        // "P.U.T.A.N.G" and l33t spellings are caught too); short ones only as a whole word ("BOBOY",
        // "HANCOCK", "ESSEX" are fine)
        private static readonly string[] RudeAnywhere =
        {
            "PUTANG", "TANGINA", "TARANTADO", "PEKPEK", "KANTOT", "HINDOT", "PAKYU", "PAKSHET",
            "FUCK", "SHIT", "BITCH", "CUNT", "PUSSY", "ASSHOLE", "NIGG", "FAGG", "WHORE", "SLUT", "PORN", "HITLER",
        };
        private static readonly string[] RudeWord =
        {
            "PUTA", "GAGO", "ULOL", "BOBO", "TITE", "PUKE", "BURAT", "IYOT", "LECHE", "FUK", "DICK", "COCK", "SEX", "RAPE", "NAZI", "GAGA",
        };

        private static char Unleet(char c) => c == '0' ? 'O' : c == '1' ? 'I' : c == '3' ? 'E' : c == '4' ? 'A' : c == '5' ? 'S' : c == '7' ? 'T' : c;

        public static bool IsRude(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            var letters = new StringBuilder();
            var word = new StringBuilder();
            var words = new System.Collections.Generic.List<string>();
            foreach (char c in s.ToUpperInvariant())
            {
                char ch = Unleet(c);
                if (ch >= 'A' && ch <= 'Z') { letters.Append(ch); word.Append(ch); }
                else if (ch == ' ' || ch == '-' || ch == '&' || ch == '!') { if (word.Length > 0) words.Add(word.ToString()); word.Clear(); }
            }
            if (word.Length > 0) words.Add(word.ToString());
            // within a word only ("MITSUBISHI TRANS" is fine); dots and apostrophes don't split ("P.U.T.A")
            foreach (var w in words)
            {
                foreach (var r in RudeAnywhere) if (w.IndexOf(r, StringComparison.Ordinal) >= 0) return true;
                foreach (var r in RudeWord) if (w == r || w == r + "S") return true;
            }
            // spaced-out spellings ("TANG INA", "F U C K"): the long words and a few short ones over the whole text
            string all = letters.ToString();
            foreach (var r in RudeAnywhere) if ((r.Length >= 5 || r == "FUCK" || r == "CUNT" || r == "NIGG") && all.IndexOf(r, StringComparison.Ordinal) >= 0) return true;
            return false;
        }
    }
}

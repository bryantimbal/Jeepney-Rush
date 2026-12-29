using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Words and moods for the home screen: the route signboard, the barker calling riders,
    /// the greeting by Philippine time and the news lines (the BALITA ticker that showed them is retired; kept for reuse).
    /// </summary>
    public static class HomeScreen
    {
        public enum Mood { Morning, Day, GoldenHour, Night }

        /// <summary>The look of the home street from the real hour in the Philippines.</summary>
        public static Mood MoodAt(float hour)
        {
            hour = ((hour % 24f) + 24f) % 24f;
            if (hour >= 19f || hour < 5f) return Mood.Night;
            if (hour >= 15.5f) return Mood.GoldenHour;
            if (hour < 9f) return Mood.Morning;
            return Mood.Day;
        }

        public static string Greeting(float hour)
        {
            hour = ((hour % 24f) + 24f) % 24f;
            return hour >= 18f || hour < 4f ? "MAGANDANG GABI" : hour >= 12f ? "MAGANDANG HAPON" : "MAGANDANG UMAGA";
        }

        /// <summary>Both ends of the route, as painted on the jeepney's signboard.</summary>
        public static (string from, string to) Ends(EnvironmentKind env)
        {
            switch (env)
            {
                case EnvironmentKind.Manila: return ("QUIAPO", "DIVISORIA");
                case EnvironmentKind.Provincial: return ("BAYAN", "PALENGKE");
                case EnvironmentKind.Beach: return ("DAUNGAN", "RESORT");
                case EnvironmentKind.Mountain: return ("BONTOC", "SAGADA");
                case EnvironmentKind.Edsa: return ("MONUMENTO", "BACLARAN");
                case EnvironmentKind.Cebu: return ("COLON", "IT PARK");
                case EnvironmentKind.Baguio: return ("SESSION RD", "MINES VIEW");
                case EnvironmentKind.Fiesta: return ("SIMBAHAN", "PLAZA");
                case EnvironmentKind.Intramuros: return ("INTRAMUROS", "BINONDO");
                case EnvironmentKind.Ilocos: return ("VIGAN", "BANGUI");
                case EnvironmentKind.Quiapo: return ("QUIAPO", "DIVISORIA");
                case EnvironmentKind.Bicol: return ("LEGAZPI", "DARAGA");
                case EnvironmentKind.Nayon: return ("SITIO MALIGAYA", "BAYAN");
                case EnvironmentKind.SamarLeyte: return ("TACLOBAN", "STA. RITA");
                case EnvironmentKind.Davao: return ("SAN PEDRO", "BANKEROHAN");
                default: return ("TERMINAL", "BAYAN");
            }
        }

        public static string Signboard(EnvironmentKind env)
        {
            var (a, b) = Ends(env);
            return a + " · " + b; // the game fonts have no arrow glyphs
        }

        /// <summary>What the barker shouts next to the jeepney (index cycles through the lines).</summary>
        public static string Barker(EnvironmentKind env, float hour, int index)
        {
            var (a, b) = Ends(env);
            string a2 = Cap(a), b2 = Cap(b);
            var mood = MoodAt(hour);
            string[] lines =
            {
                $"{a2}! {a2}! Biyahe na!",
                $"{b2}, {b2}! Isa na lang, aalis na!",
                mood == Mood.Night ? "Huling biyahe na po, sakay na!" : mood == Mood.Morning ? "Pasok na sa trabaho, sakay na!" : mood == Mood.GoldenHour ? "Uwian na! Sakay na po!" : "Maluwag pa sa likod, sakay na!",
                "Bayad po, bayad! Ipasa-pasa lang!",
            };
            return lines[((index % lines.Length) + lines.Length) % lines.Length];
        }

        private static string Cap(string s)
        {
            var words = s.ToLowerInvariant().Split(' ');
            for (int i = 0; i < words.Length; i++)
                if (words[i].Length > 0) words[i] = words[i].Length <= 2 ? words[i].ToUpperInvariant() : char.ToUpperInvariant(words[i][0]) + words[i].Substring(1);
            return string.Join(" ", words);
        }

        /// <summary>
        /// BALITA ticker: today's news for the player (daily challenge route, streak, best, event)
        /// plus a few driving tips. Never empty.
        /// </summary>
        public static List<string> News(EnvironmentKind dailyRoute, int streakDays, float bestDistance, bool christmas, bool missionReady)
        {
            var list = new List<string>
            {
                $"DAILY CHALLENGE NGAYON: {Environments.Get(dailyRoute).Name.ToUpperInvariant()}. PAREHONG KALSADA PARA SA LAHAT!",
            };
            if (missionReady) list.Add("MAY MISSION REWARD KANG HINDI PA NAKUKUHA! SILIPIN ANG MISSIONS.");
            if (streakDays > 1) list.Add($"{streakDays} ARAW NA ANG PASADA STREAK MO. TULOY LANG!");
            if (bestDistance > 0) list.Add($"PINAKAMALAYONG BIYAHE MO: {Math.Floor(bestDistance):N0} M. KAYA MO PANG LAMPASAN!");
            if (christmas) list.Add("PASKONG PASADA: MANGOLEKTA NG PAROL SA KALSADA AT SUMAMA SA SIMBANG GABI!");
            list.Add("BAGO SA RADYO: KATUTUBO FM 88.8, BAHAY KUBO BUDOTS AT LERON LERON ACOUSTIC!");
            list.Add("TIP: SA LOOB NG SAKAYAN, PINDUTIN ANG PRENO. HIHINTO KA SA LOOB NG KAHON.");
            list.Add("TIP: BUSINA SA MGA NAG-AABANG PARA MAY DAGDAG NA PASAHERO.");
            return list;
        }

        /// <summary>The next / previous owned jeepney for the ◀ ▶ picker (wraps; stays put when only one).</summary>
        public static string Cycle(IList<string> owned, string current, int step)
        {
            if (owned == null || owned.Count == 0) return current;
            int i = owned.IndexOf(current);
            if (i < 0) return owned[0];
            int n = owned.Count;
            return owned[((i + step) % n + n) % n];
        }
    }
}

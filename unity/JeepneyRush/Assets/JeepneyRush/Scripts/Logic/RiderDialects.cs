using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>The language the riders, barkers and traffic enforcers speak on a route.</summary>
    public enum RiderDialect { Tagalog, Cebuano, DavaoBisaya, Waray }

    /// <summary>
    /// Local speech bubbles on the Visayas and Mindanao routes: Cebuano in Cebu City, Davao Bisaya
    /// (Cebuano with Tagalog words, the way Davao talks) in Davao City and Waray-Waray on the
    /// Samar-Leyte route (with a few Cebuano lines for riders from Ormoc).
    /// <list type="bullet">
    /// <item>Only polite, everyday lines: no swearing, no insults (tests check every line).</item>
    /// <item>About <see cref="LocalShare"/> of the bubbles are local, the rest stay in Tagalog (riders
    /// are mixed, and every player can read Tagalog). A pool without a local version stays Tagalog.</item>
    /// <item>The choice uses its own random stream: the game's random streams (traffic, ghosts, daily
    /// challenges) draw exactly as before, on every route.</item>
    /// <item>The other routes, and the driver's own lines, are unchanged.</item>
    /// </list>
    /// </summary>
    public static class RiderDialects
    {
        /// <summary>Share of bubbles spoken in the local language on a Bisaya route.</summary>
        public const float LocalShare = 0.7f;
        /// <summary>Samar-Leyte: share of the local lines in Cebuano (riders from Ormoc and western Leyte).</summary>
        public const float WarayCebuanoShare = 0.15f;

        /// <summary>The dialect of the current run (set by the session when a run starts).</summary>
        public static RiderDialect Current = RiderDialect.Tagalog;

        public static RiderDialect For(EnvironmentKind env) =>
            env == EnvironmentKind.Cebu ? RiderDialect.Cebuano : env == EnvironmentKind.Davao ? RiderDialect.DavaoBisaya
            : env == EnvironmentKind.SamarLeyte ? RiderDialect.Waray : RiderDialect.Tagalog;

        private static readonly Random Rng = new Random();
        private static readonly Dictionary<string[], int> Last = new Dictionary<string[], int>();

        /// <summary>
        /// The local version of a line picked from <paramref name="pool"/> (or <paramref name="tagalog"/>
        /// itself: off the Bisaya routes, for about a third of the bubbles, and for pools with no local lines).
        /// </summary>
        public static string Localize(string[] pool, string tagalog)
        {
            if (Current == RiderDialect.Tagalog || pool == null) return tagalog;
            if (Rng.NextDouble() >= LocalShare) return tagalog;
            var dialect = Current == RiderDialect.Waray && Rng.NextDouble() < WarayCebuanoShare ? RiderDialect.Cebuano : Current;
            var local = Lines(dialect, pool);
            if (local == null || local.Length == 0) return tagalog;
            return PickNoRepeat(local);
        }

        /// <summary>"ISANG ___ PO!" in the local language (the stop's name stays as it is).</summary>
        public static string Board(string stop, string tagalog)
        {
            if (Current == RiderDialect.Tagalog || Rng.NextDouble() >= LocalShare) return tagalog;
            switch (Current)
            {
                case RiderDialect.Cebuano: return $"{stop} LANG, PALIHUG!";
                case RiderDialect.DavaoBisaya: return $"{stop} LANG, KUYA! PALIHUG!";
                case RiderDialect.Waray: return $"{stop} LA, ALAYON!";
                default: return tagalog;
            }
        }

        private static string PickNoRepeat(string[] lines)
        {
            if (lines.Length == 1) return lines[0];
            Last.TryGetValue(lines, out int last);
            int pick = Rng.Next(lines.Length);
            if (pick == last - 1) pick = (pick + 1 + Rng.Next(lines.Length - 1)) % lines.Length;
            Last[lines] = pick + 1;
            return lines[pick];
        }

        /// <summary>The local lines for a Tagalog pool (null: that pool stays in Tagalog).</summary>
        public static string[] Lines(RiderDialect d, string[] pool)
        {
            var map = d == RiderDialect.Cebuano ? Cebuano : d == RiderDialect.DavaoBisaya ? Davao : d == RiderDialect.Waray ? Waray : null;
            return map != null && map.TryGetValue(pool, out var l) ? l : null;
        }

        /// <summary>Every local pool (for tests).</summary>
        public static IEnumerable<(RiderDialect dialect, string[] pool, string[] lines)> All()
        {
            foreach (var kv in Cebuano) yield return (RiderDialect.Cebuano, kv.Key, kv.Value);
            foreach (var kv in Davao) yield return (RiderDialect.DavaoBisaya, kv.Key, kv.Value);
            foreach (var kv in Waray) yield return (RiderDialect.Waray, kv.Key, kv.Value);
        }

        // ------------------------------------------------------------------ Cebuano (Cebu City)
        private static readonly Dictionary<string[], string[]> Cebuano = new Dictionary<string[], string[]>
        {
            [Logic.Lines.Bump] = new[] { "AGAY!", "HINAY-HINAY LANG, NONG!", "AMPING, NONG!", "NAKURATAN KO!", "NABUBO ANG AKONG KAPE!", "AGAY, HINAY LANG PO!" },
            [Logic.Lines.Leave] = new[] { "MONAOG NA LANG KO!", "MOLAKAW NA LANG KO!", "LAIN NA LANG NGA JEEP!", "MO-TRICYCLE NA LANG KO!" },
            [Logic.Lines.Landing] = new[] { "HALA!", "AGAY, NILUPAD TA!", "WAAA!" },
            [Logic.Lines.Hump] = new[] { "AGAY, ANG HUMP!", "NONG, NAAY HUMP!", "HINAY SA HUMP, NONG!", "SAKIT SA LAWAS!" },
            [Logic.Lines.BendFast] = new[] { "HINAY SA LIKO, NONG!", "NALIPONG KO!", "DILI NI KARERA, NONG!", "AMPING SA LIKO!" },
            [Logic.Lines.BendSmooth] = new[] { "NINDOT KAAYO ANG LIKO!", "WALA KO NALIPONG, SALAMAT!", "SMOOTH KAAYO, NONG!" },
            [Logic.Lines.LateBrake] = new[] { "AGAY, KALIT NGA PRENO!", "NONG, ANG PRENO!", "HINAY SA PRENO, NONG!" },
            [Logic.Lines.Climb] = new[] { "KAYA PA, NONG?", "SAKA NA PUD!", "SIGE, KAYA NA!" },
            [Logic.Lines.Downhill] = new[] { "KUSOG KAAYO!", "NONG, PRENO!", "AMPING SA LUSONG!" },
            [Logic.Lines.Fever] = new[] { "WOOO! KUSOG ANG SOUNDS!", "LINGAW KAAYO!", "PASADA PA, NONG!" },
            [Logic.Lines.Smooth] = new[] { "NINDOT KA MO-DRIVE, NONG!", "SMOOTH KAAYO!", "LAMI KAAYO ANG BIYAHE!", "MAAYO KAAYO KA, NONG!", "SALAMAT SA HINAY NGA DRIVE!" },
            [Logic.Lines.Flood] = new[] { "BAHA! BAHA!", "NABASA AKONG SAPATOS!", "ISAKA ANG TIIL!", "TAAS NA ANG TUBIG!" },
            [Logic.Lines.Board] = new[] { "BAYAD, PALIHUG!", "PALIHUG PASA SA BAYAD!", "SAKAY, NONG!", "USA KA ESTUDYANTE, PALIHUG!", "DUHA KA BAYAD, NONG!", "NAA KOY SUKLI HA, NONG!" },
            [Logic.Lines.Alight] = new[] { "LUGAR LANG, NONG!", "SA KILID LANG, PALIHUG!", "DIRI LANG KO, SALAMAT!", "LUGAR LANG SA KANTO!", "NONG, ANG SUKLI NAKO!", "LUGAR LANG PO!" },
            [Logic.Lines.Ticket] = new[] { "NONG, ANG LISENSYA!", "OVERSPEEDING NA, NONG!", "TAN-AWA ANG KARATULA!" },
            [Logic.Lines.Polite] = new[] { "AMPING, NONG!", "SALAMAT SA PAGSUNOD!", "MAAYO KAAYO, DRIVER!" },
            [Logic.Lines.LateForWork] = new[] { "MA-LATE NA KO SA TRABAHO!", "NAA KOY MEETING, NONG!", "NAA PA KOY EXAM!", "LATE NA PUD KO!", "DALI-DALI LANG, NONG!" },
            [Logic.Lines.GoingHome] = new[] { "GIKAPOY NA KO!", "GIGUTOM NA KO, NONG!", "GUSTO NA KO MOULI!", "NAGHULAT ANG AKONG MGA ANAK!", "SUGA NA ANG BALAY!" },
            [Logic.Lines.Traffic] = new[] { "TRAFFIC KAAYO!", "WALAY LIHOK!", "DUGAY NA KAAYO TA DIRI!", "MAKATULOG NA KO DIRI!" },
            [Logic.Lines.JamClear] = new[] { "SA KATAPUSAN!", "NILUAG NA!", "DALI NA, NONG!", "SALAMAT SA GINOO!" },
            [Logic.Lines.PullCord] = new[] { "*HILA* DING-DING!", "DING! LUGAR LANG!" },
            [Logic.Lines.Panic] = new[] { "NONG, LAPAS NA KO!", "LUGAR! LUGAR! LUGAR!", "NONG, MONAOG NA MI!", "ASA MAN MI NIMO DAD-ON?" },
            [Logic.Lines.JumpOff] = new[] { "MONAOG NA MI DIRI!", "SALAMAT NA LANG, NONG!", "MOLAKAW NA LANG MI!" },
            [Logic.Lines.Police] = new[] { "TABI SA, NONG!", "HUNONG SA!", "LISENSYA, NONG!" },
            [Logic.Lines.HornTricycle] = new[] { "SIGE, MOTABI KO!", "OO NA, OO NA!", "HINAY LANG, BAI!", "PASENSYA, NONG!" },
            [Logic.Lines.HornBus] = new[] { "HULAT LANG, BAI!", "UNA NA KA!", "HINAY LANG, BAI!" },
            [Logic.Lines.HornCallRider] = new[] { "SAKAY KO! SAKAY!", "NONG, HULAT!", "NONG! MOSAKAY KO!" },
            [Logic.Lines.HornEnforcer] = new[] { "BAWAL ANG BUSINA DIRI!", "HILOM LANG, DRIVER!" },
            [Logic.Lines.BarkerFill] = new[] { "USA NA LANG, LARGA NA!", "KASYA PA SA TUO!", "DUHA PA SA WALA!", "SAKAY NA, MOLARGA NA!", "NAA PAY BAKANTE!" },
            [Logic.Lines.BarkerThanks] = new[] { "SIGE, LARGA!", "SALAMAT, BOSS!", "AMPING, BAI!" },
            [Logic.Lines.BarkerFull] = new[] { "PUNO NA!", "PUNO NA, SUNOD NA LANG!", "WALA NAY LINGKURANAN!" },
            [Logic.Lines.BarkerSkipped] = new[] { "NONG, NAA PAY MOSAKAY!", "SAYANG, NAA PAY PASAHERO!", "SIGE, SA SUNOD NA LANG!" },
        };

        // ------------------------------------------------------------------ Davao Bisaya (Davao City)
        private static readonly Dictionary<string[], string[]> Davao = new Dictionary<string[], string[]>
        {
            [Logic.Lines.Bump] = new[] { "AGAY!", "HINAY LANG BA, KUYA!", "AMPING, KUYA!", "NAKURATAN JUD KO!", "AGAY, HINAY LANG PO!" },
            [Logic.Lines.Leave] = new[] { "MONAOG NA LANG KO, KUYA!", "MOLAKAW NA LANG KO!", "LAIN NA LANG NGA JEEP!" },
            [Logic.Lines.Landing] = new[] { "HALA!", "AGAY, NILUPAD TA!", "WAAA!" },
            [Logic.Lines.Hump] = new[] { "AGAY, ANG HUMP!", "KUYA, NAAY HUMP!", "HINAY SA HUMP, KUYA!" },
            [Logic.Lines.BendFast] = new[] { "HINAY SA LIKO, KUYA!", "NALIPONG JUD KO!", "DILI NI KARERA, KUYA!" },
            [Logic.Lines.BendSmooth] = new[] { "NINDOT JUD ANG LIKO!", "SMOOTH KAAYO, KUYA!" },
            [Logic.Lines.LateBrake] = new[] { "AGAY, KALIT NGA PRENO!", "KUYA, ANG PRENO!", "HINAY SA PRENO, KUYA!" },
            [Logic.Lines.Fever] = new[] { "WOOO! LINGAW KAAYO!", "KUSOG ANG SOUNDS, KUYA!" },
            [Logic.Lines.Smooth] = new[] { "LAMI KAAYO ANG BIYAHE!", "NINDOT JUD KA MO-DRIVE, KUYA!", "SAKTO LANG ANG KUSOG, KUYA!", "SALAMAT KAAYO, KUYA!", "DISIPLINADO JUD SI KUYA!" },
            [Logic.Lines.Flood] = new[] { "BAHA! BAHA!", "NABASA AKONG SAPATOS!", "ISAKA ANG TIIL!" },
            [Logic.Lines.Board] = new[] { "BAYAD, KUYA! PALIHUG!", "PALIHUG PASA SA BAYAD!", "SAKAY, KUYA!", "USA KA ESTUDYANTE, KUYA!", "NAA KOY SUKLI HA, KUYA!" },
            [Logic.Lines.Alight] = new[] { "LUGAR LANG, KUYA!", "SA KILID LANG, PALIHUG!", "DIRI LANG KO, SALAMAT!", "LUGAR LANG PO!", "KUYA, ANG SUKLI NAKO!" },
            [Logic.Lines.Ticket] = new[] { "OVERSPEEDING KA, KUYA!", "STRIKTO MI DIRI SA DAVAO!", "LISENSYA, KUYA!", "TAN-AWA ANG SPEED LIMIT!" },
            [Logic.Lines.Polite] = new[] { "AMPING, KUYA!", "SALAMAT SA PAGSUNOD!", "DISIPLINADO! SIGE, LARGA!" },
            [Logic.Lines.LateForWork] = new[] { "MA-LATE NA KO SA TRABAHO!", "NAA KOY MEETING, KUYA!", "DALI-DALI LANG BA, KUYA!", "LATE NA PUD KO!" },
            [Logic.Lines.GoingHome] = new[] { "KAPOY NA KAAYO KO!", "GUTOM NA KO, KUYA!", "MOULI NA KO!", "NAGHULAT ANG AKONG MGA ANAK!" },
            [Logic.Lines.Traffic] = new[] { "GRABE JUD ANG TRAFFIC!", "WALAY LIHOK!", "DUGAY NA KAAYO TA DIRI!" },
            [Logic.Lines.JamClear] = new[] { "SA KATAPUSAN!", "NILUAG NA, KUYA!", "SALAMAT SA GINOO!" },
            [Logic.Lines.PullCord] = new[] { "*HILA* DING-DING!", "DING! LUGAR LANG, KUYA!" },
            [Logic.Lines.Panic] = new[] { "KUYA, LAPAS NA KO!", "LUGAR! LUGAR!", "KUYA, MONAOG NA MI!" },
            [Logic.Lines.JumpOff] = new[] { "MONAOG NA MI DIRI!", "SALAMAT NA LANG, KUYA!" },
            [Logic.Lines.Police] = new[] { "TABI SA, KUYA!", "HUNONG SA!", "LISENSYA, KUYA!" },
            [Logic.Lines.HornTricycle] = new[] { "SIGE, MOTABI KO!", "HINAY LANG, BAI!", "PASENSYA, KUYA!" },
            [Logic.Lines.HornBus] = new[] { "HULAT LANG, BAI!", "UNA NA KA!" },
            [Logic.Lines.HornCallRider] = new[] { "SAKAY KO! SAKAY!", "KUYA, HULAT!", "KUYA! MOSAKAY KO!" },
            [Logic.Lines.HornEnforcer] = new[] { "BAWAL ANG BUSINA DIRI, KUYA!", "HILOM LANG, DRIVER!" },
            [Logic.Lines.BarkerFill] = new[] { "USA NA LANG, LARGA NA!", "KASYA PA SA TUO!", "SAKAY NA, MOLARGA NA!", "NAA PAY BAKANTE!" },
            [Logic.Lines.BarkerThanks] = new[] { "SIGE, LARGA!", "SALAMAT, BOSS!", "AMPING, BAI!" },
            [Logic.Lines.BarkerFull] = new[] { "PUNO NA!", "PUNO NA, SUNOD NA LANG!" },
            [Logic.Lines.BarkerSkipped] = new[] { "KUYA, NAA PAY MOSAKAY!", "SIGE, SA SUNOD NA LANG!" },
            [Logic.Lines.ZoneTicket] = new[] { "KUYA, NAAY SPEED GUN DIRI!", "HINAY RA BA, KUYA! STRIKTO DIRI!", "NA-TICKET HINUON TA, KUYA!" },
        };

        // ------------------------------------------------------------------ Waray-Waray (Tacloban, Samar)
        private static readonly Dictionary<string[], string[]> Waray = new Dictionary<string[], string[]>
        {
            [Logic.Lines.Bump] = new[] { "AGUY!", "HINAY-HINAY LA, MANOY!", "PAG-AYAD, MANOY!", "AGUY, HINAY LA ALAYON!", "AYAW KUSOG, MANOY!" },
            [Logic.Lines.Leave] = new[] { "MALUSAD NA LA AK!", "MALAKAT NA LA AK!", "IBA NGA JEEP NA LA!" },
            [Logic.Lines.Landing] = new[] { "HALA!", "AGUY!", "WAAA!" },
            [Logic.Lines.Hump] = new[] { "AGUY, AN HUMP!", "MANOY, MAYDA HUMP!", "HINAY LA HA HUMP, MANOY!" },
            [Logic.Lines.BendFast] = new[] { "HINAY LA HA LIKO, MANOY!", "NALIPONG AK!", "PAG-AYAD HA LIKO!" },
            [Logic.Lines.BendSmooth] = new[] { "MAUPAY AN LIKO!", "SALAMAT, MANOY!" },
            [Logic.Lines.LateBrake] = new[] { "AGUY, AN PRENO!", "MANOY, AN PRENO!", "HINAY LA HA PRENO!" },
            [Logic.Lines.Fever] = new[] { "WOOO! MALIPAYON!", "KUSOG AN SOUNDS, MANOY!" },
            [Logic.Lines.Smooth] = new[] { "MAUPAY NGA BIYAHE!", "MAUPAY KA MAG-DRIVE, MANOY!", "DAMU NGA SALAMAT, MANOY!", "SMOOTH GUD, MANOY!" },
            [Logic.Lines.Flood] = new[] { "BAHA! BAHA!", "NABASA AN AKON SAPATOS!", "TAAS NA AN TUBIG!" },
            [Logic.Lines.Board] = new[] { "BAYAD, ALAYON!", "ALAYON PASA HAN BAYAD!", "SAKAY, MANOY!", "USA KA ESTUDYANTE, ALAYON!", "MAYDA AK SUKLI, MANOY!" },
            [Logic.Lines.Alight] = new[] { "DIRI LA, MANOY!", "DIRI LA AK, SALAMAT!", "HA KANTO LA, ALAYON!", "MANOY, AN AKON SUKLI!", "DIRI LA PO!" },
            [Logic.Lines.Ticket] = new[] { "MANOY, AN LISENSYA!", "OVERSPEEDING KA, MANOY!", "KITA-A AN KARATULA!" },
            [Logic.Lines.Polite] = new[] { "PAG-AYAD, MANOY!", "SALAMAT HA PAGSUNOD!", "MAUPAY, DRIVER!" },
            [Logic.Lines.LateForWork] = new[] { "MA-LATE NA AK HA TRABAHO!", "MAYDA AK MEETING, MANOY!", "MAYDA PA AK EXAM!", "LATE NA LIWAT AK!" },
            [Logic.Lines.GoingHome] = new[] { "KAPOY NA AK!", "GUTOM NA AK, MANOY!", "UULI NA AK!", "NAGHUHULAT AN AKON MGA ANAK!" },
            [Logic.Lines.Traffic] = new[] { "GRABE AN TRAFFIC!", "DUGAY NA KITA DIRI!", "TRAFFIC HIN DURO!" },
            [Logic.Lines.JamClear] = new[] { "SALAMAT HA DIOS!", "SIGE NA, MANOY!", "NALUWAG NA!" },
            [Logic.Lines.PullCord] = new[] { "*HILA* DING-DING!", "DING! DIRI LA!" },
            [Logic.Lines.Panic] = new[] { "MANOY, LAPAS NA AK!", "DIRI LA! DIRI LA!", "MANOY, MALUSAD NA KAMI!" },
            [Logic.Lines.JumpOff] = new[] { "MALUSAD NA KAMI DIRI!", "SALAMAT NA LA, MANOY!" },
            [Logic.Lines.Police] = new[] { "TABI ANAY, MANOY!", "HULAT ANAY!", "LISENSYA, MANOY!" },
            [Logic.Lines.HornTricycle] = new[] { "SIGE, MATABI AK!", "HINAY LA, MANOY!", "PASENSYA NA!" },
            [Logic.Lines.HornBus] = new[] { "HULAT ANAY, MANOY!", "UNA NA KAMO!" },
            [Logic.Lines.HornCallRider] = new[] { "SASAKAY AK! SAKAY!", "MANOY, HULAT ANAY!", "MANOY! SASAKAY AK!" },
            [Logic.Lines.HornEnforcer] = new[] { "BAWAL AN BUSINA DIRI!", "HINAY LA, DRIVER!" },
            [Logic.Lines.BarkerFill] = new[] { "USA NA LA, LARGA NA!", "KASYA PA HA TUO!", "SAKAY NA, MALARGA NA!", "MAYDA PA BAKANTE!" },
            [Logic.Lines.BarkerThanks] = new[] { "SIGE, LARGA!", "SALAMAT, BOSS!", "PAG-AYAD, MANOY!" },
            [Logic.Lines.BarkerFull] = new[] { "PUNO NA!", "PUNO NA, HA SUNOD NA LA!" },
            [Logic.Lines.BarkerSkipped] = new[] { "MANOY, MAYDA PA SASAKAY!", "SIGE, HA SUNOD NA LA!" },
            [Logic.Lines.BridgeOvertake] = new[] { "MANOY, BAWAL MAG-OVERTAKE DIRI!", "BALIK HA IMO LANE, MANOY!", "PAG-AYAD HA TULAY, MANOY!" },
            [Logic.Lines.BridgeDone] = new[] { "MAANYAG AN SAN JUANICO!", "SALAMAT, MANOY! NAKATABOK NA KITA!", "MAUPAY NGA PAGTABOK!" },
        };
    }
}

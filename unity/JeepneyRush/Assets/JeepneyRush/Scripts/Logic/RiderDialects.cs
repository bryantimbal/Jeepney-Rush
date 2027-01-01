using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>The language the riders, barkers and traffic enforcers speak on a route.</summary>
    public enum RiderDialect { Tagalog, Cebuano, DavaoBisaya, Waray, Ilocano, Bicolano,
        /// <summary>Baguio City: Tagalog and Ilocano at home, a lot of English, a Cordilleran word now and then.</summary>
        Baguio }

    /// <summary>
    /// Local speech bubbles, each only on its own route: Cebuano in Cebu City, Davao Bisaya (Cebuano
    /// with Tagalog words, the way Davao talks) in Davao City, Waray-Waray on the Samar-Leyte route
    /// (with a few Cebuano lines for riders from Ormoc), Ilocano on the Ilocos Road Trip and Bicolano
    /// (Central Bikol, as spoken around Albay) on the Bicol Mayon Loop. Baguio is a mix, the way the
    /// city talks: about <see cref="BaguioIlocano"/> Ilocano, <see cref="BaguioEnglish"/> English
    /// (with "GAWIS!", Kankanaey / Ibaloi for "good") and the rest Tagalog.
    /// <list type="bullet">
    /// <item>Only polite, everyday lines: no swearing, no insults (tests check every line).</item>
    /// <item>About <see cref="LocalShare"/> of the bubbles are local (pooled lines, the stop call and the
    /// one-off <see cref="Phrase"/> bubbles), the rest stay in Tagalog (riders
    /// are mixed, and every player can read Tagalog). A pool without a local version stays Tagalog.</item>
    /// <item>The choice uses its own random stream: the game's random streams (traffic, ghosts, daily
    /// challenges) draw exactly as before, on every route.</item>
    /// <item>The other routes, and the driver's own lines, are unchanged.</item>
    /// </list>
    /// </summary>
    public static class RiderDialects
    {
        /// <summary>Share of bubbles spoken in the local language on a local-language route.</summary>
        public const float LocalShare = 0.85f;
        /// <summary>Samar-Leyte: share of the local lines in Cebuano (riders from Ormoc and western Leyte).</summary>
        public const float WarayCebuanoShare = 0.15f;
        /// <summary>Baguio: share of the bubbles in Ilocano and in English (the rest stay in Tagalog).</summary>
        public const float BaguioIlocano = 0.45f, BaguioEnglish = 0.15f;

        /// <summary>The dialect of the current run (set by the session when a run starts).</summary>
        public static RiderDialect Current = RiderDialect.Tagalog;

        public static RiderDialect For(EnvironmentKind env) =>
            env == EnvironmentKind.Cebu ? RiderDialect.Cebuano : env == EnvironmentKind.Davao ? RiderDialect.DavaoBisaya
            : env == EnvironmentKind.SamarLeyte ? RiderDialect.Waray : env == EnvironmentKind.Ilocos ? RiderDialect.Ilocano
            : env == EnvironmentKind.Bicol ? RiderDialect.Bicolano : env == EnvironmentKind.Baguio ? RiderDialect.Baguio
            : RiderDialect.Tagalog;

        private static readonly Random Rng = new Random();
        private static readonly Dictionary<string[], int> Last = new Dictionary<string[], int>();

        /// <summary>
        /// The local version of a line picked from <paramref name="pool"/> (or <paramref name="tagalog"/>
        /// itself: off the Bisaya routes, for about a third of the bubbles, and for pools with no local lines).
        /// </summary>
        public static string Localize(string[] pool, string tagalog)
        {
            if (Current == RiderDialect.Tagalog || pool == null) return tagalog;
            if (Current == RiderDialect.Baguio)
            {
                double roll = Rng.NextDouble();
                var mix = roll < BaguioIlocano ? Lines(RiderDialect.Ilocano, pool)
                        : roll < BaguioIlocano + BaguioEnglish ? Lines(RiderDialect.Baguio, pool) : null;
                return mix == null || mix.Length == 0 ? tagalog : PickNoRepeat(mix);
            }
            if (Rng.NextDouble() >= LocalShare) return tagalog;
            var dialect = Current == RiderDialect.Waray && Rng.NextDouble() < WarayCebuanoShare ? RiderDialect.Cebuano : Current;
            var local = Lines(dialect, pool);
            if (local == null || local.Length == 0) return tagalog;
            return PickNoRepeat(local);
        }

        /// <summary>"ISANG ___ PO!" in the local language (the stop's name stays as it is).</summary>
        public static string Board(string stop, string tagalog)
        {
            if (Current == RiderDialect.Tagalog || Rng.NextDouble() >= (Current == RiderDialect.Baguio ? BaguioIlocano : LocalShare)) return tagalog;
            switch (Current)
            {
                case RiderDialect.Cebuano: return $"{stop} LANG, PALIHUG!";
                case RiderDialect.DavaoBisaya: return $"{stop} LANG, KUYA! PALIHUG!";
                case RiderDialect.Waray: return $"{stop} LA, ALAYON!";
                case RiderDialect.Ilocano:
                case RiderDialect.Baguio: return $"MAYSA NGA {stop}, MANONG!";
                case RiderDialect.Bicolano: return $"SARO SA {stop}, MANOY!";
                default: return tagalog;
            }
        }

        /// <summary>
        /// A one-off bubble (the enforcer, a red light, a late fare, the Mayon ash …) in the local
        /// language: <paramref name="tagalog"/> itself off the local routes, for some of the bubbles,
        /// and when the route's language has no version of that line.
        /// </summary>
        public static string Phrase(string tagalog)
        {
            if (Current == RiderDialect.Tagalog || string.IsNullOrEmpty(tagalog)) return tagalog;
            if (Current == RiderDialect.Baguio)
                return Rng.NextDouble() < BaguioIlocano ? PhraseIn(RiderDialect.Ilocano, tagalog) ?? tagalog : tagalog;
            if (Rng.NextDouble() >= LocalShare) return tagalog;
            return PhraseIn(Current, tagalog) ?? tagalog;
        }

        /// <summary>The local version of a one-off bubble (null: none, it stays in Tagalog).</summary>
        public static string PhraseIn(RiderDialect d, string tagalog) =>
            Phrases.TryGetValue(d, out var map) && map.TryGetValue(tagalog, out var l) ? l : null;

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
            var map = d == RiderDialect.Cebuano ? Cebuano : d == RiderDialect.DavaoBisaya ? Davao : d == RiderDialect.Waray ? Waray
                    : d == RiderDialect.Ilocano ? Ilocano : d == RiderDialect.Bicolano ? Bicolano : d == RiderDialect.Baguio ? BaguioEnglishLines : null;
            return map != null && map.TryGetValue(pool, out var l) ? l : null;
        }

        /// <summary>Every local pool (for tests).</summary>
        public static IEnumerable<(RiderDialect dialect, string[] pool, string[] lines)> All()
        {
            foreach (var kv in Cebuano) yield return (RiderDialect.Cebuano, kv.Key, kv.Value);
            foreach (var kv in Davao) yield return (RiderDialect.DavaoBisaya, kv.Key, kv.Value);
            foreach (var kv in Waray) yield return (RiderDialect.Waray, kv.Key, kv.Value);
            foreach (var kv in Ilocano) yield return (RiderDialect.Ilocano, kv.Key, kv.Value);
            foreach (var kv in Bicolano) yield return (RiderDialect.Bicolano, kv.Key, kv.Value);
            foreach (var kv in BaguioEnglishLines) yield return (RiderDialect.Baguio, kv.Key, kv.Value);
        }

        /// <summary>Every one-off phrase (for tests).</summary>
        public static IEnumerable<(RiderDialect dialect, string tagalog, string local)> AllPhrases()
        {
            foreach (var d in Phrases) foreach (var kv in d.Value) yield return (d.Key, kv.Key, kv.Value);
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
            [Logic.Lines.Climb] = new[] { "KAYA PA, KUYA?", "SAKA NA PUD!", "SIGE, KAYA NA!" },
            [Logic.Lines.Downhill] = new[] { "KUSOG KAAYO!", "KUYA, PRENO!", "AMPING SA LUSONG!" },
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
            [Logic.Lines.Climb] = new[] { "KAYA PA, MANOY?", "SAKA NA LIWAT!", "SIGE, MANOY, KAYA!" },
            [Logic.Lines.Downhill] = new[] { "KUSOG HIN DURO!", "MANOY, PRENO!", "PAG-AYAD HA PAUBOS!" },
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

        // ------------------------------------------------------------------ Ilocano (Ilocos Road Trip)
        private static readonly Dictionary<string[], string[]> Ilocano = new Dictionary<string[], string[]>
        {
            [Logic.Lines.Bump] = new[] { "ADDAY!", "INNAYAD LATTA, MANONG!", "AGANNAD, MANONG!", "NAKIGTOTAK!", "NAIBUKBOK TI KAPEK!", "INNAYAD, APO!" },
            [Logic.Lines.Leave] = new[] { "AGBABAAK LATTAN!", "AGPAGNAAK LATTAN!", "SABALI NGA JEEP LATTAN!", "AG-TRICYCLE AK LATTAN!" },
            [Logic.Lines.Landing] = new[] { "APO!", "NAGTAYAB TAYO!", "WAAA!" },
            [Logic.Lines.Hump] = new[] { "ADDAY, TI HUMP!", "MANONG, ADDA HUMP!", "INNAYAD ITI HUMP, MANONG!" },
            [Logic.Lines.BendFast] = new[] { "INNAYAD ITI LIKO, MANONG!", "NAULAWAK!", "SAAN NGA KARERA DAYTOY!", "AGANNAD ITI LIKO!" },
            [Logic.Lines.BendSmooth] = new[] { "NAPINTAS TI LIKO!", "AGYAMANAK, MANONG!", "SMOOTH UNAY, MANONG!" },
            [Logic.Lines.LateBrake] = new[] { "ADDAY, TI PRENO!", "MANONG, TI PRENO!", "INNAYAD TI PRENO, MANONG!" },
            [Logic.Lines.Climb] = new[] { "KABAEL PAY, MANONG?", "AGSANG-AT MANEN!", "SIGE, KABAEL DAYTA!" },
            [Logic.Lines.Downhill] = new[] { "NAPARDAS UNAY!", "MANONG, PRENO!", "AGANNAD ITI PABABA!" },
            [Logic.Lines.Viewpoint] = new[] { "PICTURE PAY, MANONG!", "NAPINTAS TI VIEW!", "AGSELFIE TAYO PAY!" },
            [Logic.Lines.Fever] = new[] { "WOOO! NARAGSAK!", "PASADA PAY, MANONG!", "NARAGSAK UNAY TI SOUNDS!" },
            [Logic.Lines.Smooth] = new[] { "NAPINTAS TI PANAGMANEHOM!", "SMOOTH UNAY!", "NAIMAS TI BIAHE!", "AGYAMANAK UNAY, MANONG!", "NASAYAAT KA UNAY, MANONG!" },
            [Logic.Lines.Flood] = new[] { "LAYUS! LAYUS!", "NABASA TI SAPATOSKO!", "ITAG-AY TI SAKA!", "NANGATO TI DANUM!" },
            [Logic.Lines.Board] = new[] { "BAYAD, MANONG!", "PAKIPASA TI BAYAD, APO!", "AGLUGANAK, MANONG!", "MAYSA NGA ESTUDYANTE, MANONG!", "DUA NGA BAYAD, MANONG!", "ADDA PAY SUKLIK, MANONG!" },
            [Logic.Lines.Alight] = new[] { "PARA, MANONG!", "DITOY LATTA, MANONG!", "DITOY LATTA AK, AGYAMANAK!", "ITI KANTO LATTA, MANONG!", "MANONG, TI SUKLIK!", "PARA PO, MANONG!" },
            [Logic.Lines.Ticket] = new[] { "MANONG, TI LISENSYAM!", "OVERSPEEDING, MANONG!", "KITAEM TI KARATULA!" },
            [Logic.Lines.Polite] = new[] { "AGANNAD, MANONG!", "AGYAMANAK, DRIVER!", "NASAYAAT, MANONG!" },
            [Logic.Lines.LateForWork] = new[] { "MA-LATE AKON ITI TRABAHO!", "ADDA MEETING-KO, MANONG!", "ADDA PAY EXAM-KO!", "LATE AK MANEN!", "DARASEM BASSIT, MANONG!" },
            [Logic.Lines.GoingHome] = new[] { "NABANNOGAK UNAY!", "MABISINAK, MANONG!", "AGAWIDAK NAKON!", "AGUR-URAY DAGITI ANAKKO!" },
            [Logic.Lines.Traffic] = new[] { "GRABE TI TRAFFIC!", "SAAN A GUMARGARAW!", "NABAYAG TAYON DITOY!" },
            [Logic.Lines.JamClear] = new[] { "KAMAUDIANANNA!", "DIOS TI AGNGINA!", "SIGE, MANONG, DARASEM!" },
            [Logic.Lines.PullCord] = new[] { "*HILA* DING-DING!", "DING! DITOY LATTA!" },
            [Logic.Lines.Panic] = new[] { "MANONG, NALABSANKON!", "PARA! PARA! PARA!", "MANONG, AGBABA KAMIN!" },
            [Logic.Lines.JumpOff] = new[] { "AGBABA KAMIN DITOY!", "AGYAMANAK LATTAN, MANONG!" },
            [Logic.Lines.Police] = new[] { "AGSARDENGKA PAY, MANONG!", "IGIDAM, MANONG!", "LISENSYA, MANONG!" },
            [Logic.Lines.HornTricycle] = new[] { "WEN, WEN!", "INNAYAD LATTA, BOSS!", "PASENSIAN, MANONG!" },
            [Logic.Lines.HornBus] = new[] { "URAYEM PAY, BOSS!", "UMUNA KAN!" },
            [Logic.Lines.HornCallRider] = new[] { "AGLUGANAK! LUGAN!", "MANONG, URAYEM!", "MANONG! AGLUGANAK!" },
            [Logic.Lines.HornEnforcer] = new[] { "MAIPARIT TI BUSINA DITOY!", "INNAYAD LATTA, DRIVER!" },
            [Logic.Lines.BarkerFill] = new[] { "MAYSA LATTAN, LARGA!", "ADDA PAY BAKANTE!", "LUMUGAN KAYON, AGLARGA TAYON!", "ADDA PAY LUGAR ITI KANNAWAN!" },
            [Logic.Lines.BarkerThanks] = new[] { "SIGE, LARGA!", "AGYAMANAK, BOSS!", "AGANNAD, MANONG!" },
            [Logic.Lines.BarkerFull] = new[] { "NAPNOEN!", "NAPNOEN, ITI SUMARUNO LATTAN!" },
            [Logic.Lines.BarkerSkipped] = new[] { "MANONG, ADDA PAY LUMUGAN!", "SIGE, ITI SUMARUNO LATTAN!" },
        };

        // ------------------------------------------------------------------ Bicolano (Bicol Mayon Loop)
        private static readonly Dictionary<string[], string[]> Bicolano = new Dictionary<string[], string[]>
        {
            [Logic.Lines.Bump] = new[] { "ARAY KO!", "HINAY-HINAY SANA, MANOY!", "MAG-INGAT KA, MANOY!", "NABUBO AN KAPE KO!", "ARAY, HINAY SANA PO!" },
            [Logic.Lines.Leave] = new[] { "MABABA NA SANA AKO!", "MAGLAKAW NA SANA AKO!", "IBANG JEEP NA SANA!", "MAG-TRICYCLE NA SANA AKO!" },
            [Logic.Lines.Landing] = new[] { "HALA!", "NAGLUPAD KITA!", "WAAA!" },
            [Logic.Lines.Hump] = new[] { "ARAY, AN HUMP!", "MANOY, MAY HUMP!", "HINAY SANA SA HUMP, MANOY!" },
            [Logic.Lines.BendFast] = new[] { "HINAY SANA SA LIKO, MANOY!", "NALIPONG AKO!", "BAKO INI KARERA, MANOY!" },
            [Logic.Lines.BendSmooth] = new[] { "MAGAYON AN LIKO!", "DIOS MABALOS, MANOY!" },
            [Logic.Lines.LateBrake] = new[] { "ARAY, AN PRENO!", "MANOY, AN PRENO!", "HINAY SANA SA PRENO!" },
            [Logic.Lines.Climb] = new[] { "KAYA PA, MANOY?", "PASAKAT NA MAN!", "SIGE, KAYA IYAN!" },
            [Logic.Lines.Downhill] = new[] { "KAPASPAS!", "MANOY, PRENO!", "MAG-INGAT SA PABABA!" },
            [Logic.Lines.Fever] = new[] { "WOOO! MAOGMA KITA!", "PASADA PA, MANOY!" },
            [Logic.Lines.Smooth] = new[] { "MAGAYON KA MAG-DRIVE, MANOY!", "SMOOTH MAN!", "MAGAYON AN BIYAHE!", "DIOS MABALOS, MANOY!", "MARAY KA, MANOY!" },
            [Logic.Lines.Flood] = new[] { "BAHA! BAHA!", "NABASA AN SAPATOS KO!", "ITAAS AN BITIS!", "HALANGKAW NA AN TUBIG!" },
            [Logic.Lines.Board] = new[] { "BAYAD, MANOY!", "PAKIPASA AN BAYAD, PO!", "SAKAY, MANOY!", "SARO KAN ESTUDYANTE, MANOY!", "DUWA AN BAYAD, MANOY!", "MAY SUKLI AKO, MANOY!" },
            [Logic.Lines.Alight] = new[] { "PARA, MANOY!", "DIGDI SANA, MANOY!", "DIGDI SANA AKO, DIOS MABALOS!", "SA KANTO SANA, MANOY!", "MANOY, AN SUKLI KO!", "PARA PO!" },
            [Logic.Lines.Ticket] = new[] { "MANOY, AN LISENSYA MO!", "OVERSPEEDING KA, MANOY!", "HILINGA AN KARATULA!" },
            [Logic.Lines.Polite] = new[] { "MAG-INGAT, MANOY!", "DIOS MABALOS SA PAGSUNOD!", "MARAY, DRIVER!" },
            [Logic.Lines.LateForWork] = new[] { "MA-LATE NA AKO SA TRABAHO!", "MAY MEETING AKO, MANOY!", "MAY EXAM PA AKO!", "LATE NA MAN AKO!", "DALI-DALI SANA, MANOY!" },
            [Logic.Lines.GoingHome] = new[] { "PAGAL NA AKO!", "GUTOM NA AKO, MANOY!", "MAULI NA AKO!", "NAGHAHALAT AN MGA AKI KO!" },
            [Logic.Lines.Traffic] = new[] { "GRABE AN TRAFFIC!", "DAI NAGGAGALAW!", "HALOY NA KITA DIGDI!" },
            [Logic.Lines.JamClear] = new[] { "SA WAKAS!", "DIOS MABALOS!", "SIGE NA, MANOY!" },
            [Logic.Lines.PullCord] = new[] { "*HILA* DING-DING!", "DING! DIGDI SANA!" },
            [Logic.Lines.Panic] = new[] { "MANOY, NALAGPASAN NA AKO!", "PARA! PARA! PARA!", "MANOY, MABABA NA KAMI!" },
            [Logic.Lines.JumpOff] = new[] { "MABABA NA KAMI DIGDI!", "DIOS MABALOS NA SANA, MANOY!" },
            [Logic.Lines.Police] = new[] { "TABI MUNA, MANOY!", "PUNDO MUNA!", "LISENSYA, MANOY!" },
            [Logic.Lines.HornTricycle] = new[] { "SIGE, MATABI AKO!", "HINAY SANA, BOSS!", "PASENSYA NA, MANOY!" },
            [Logic.Lines.HornBus] = new[] { "HALAT MUNA, BOSS!", "MAUNA KA NA!" },
            [Logic.Lines.HornCallRider] = new[] { "MASAKAY AKO! SAKAY!", "MANOY, HALAT MUNA!", "MANOY! MASAKAY AKO!" },
            [Logic.Lines.HornEnforcer] = new[] { "BAWAL AN BUSINA DIGDI!", "HINAY SANA, DRIVER!" },
            [Logic.Lines.BarkerFill] = new[] { "SARO NA SANA, LARGA NA!", "KASYA PA SA WALA!", "SAKAY NA, MALARGA NA!", "MAY BAKANTE PA!" },
            [Logic.Lines.BarkerThanks] = new[] { "SIGE, LARGA!", "DIOS MABALOS, BOSS!", "MAG-INGAT, MANOY!" },
            [Logic.Lines.BarkerFull] = new[] { "PUNO NA!", "PUNO NA, SA SUNOD NA SANA!" },
            [Logic.Lines.BarkerSkipped] = new[] { "MANOY, MAY MASAKAY PA!", "SIGE, SA SUNOD NA SANA!" },
        };

        // ------------------------------------------------------------------ Baguio: the English share
        // (Baguio riders switch to English a lot; "GAWIS" is Kankanaey / Ibaloi for "good")
        private static readonly Dictionary<string[], string[]> BaguioEnglishLines = new Dictionary<string[], string[]>
        {
            [Logic.Lines.Bump] = new[] { "OUCH! EASY LANG, MANONG!", "CAREFUL PO, MANONG!", "WHOA, MY COFFEE!" },
            [Logic.Lines.Hump] = new[] { "HUMP PO, MANONG!", "EASY ON THE HUMP PO!" },
            [Logic.Lines.BendFast] = new[] { "SLOW DOWN PO SA CURVE!", "I'M GETTING DIZZY, MANONG!" },
            [Logic.Lines.BendSmooth] = new[] { "NICE CURVE, MANONG!", "GAWIS! THANK YOU PO!" },
            [Logic.Lines.Climb] = new[] { "KAYA PA PO, MANONG?", "UPHILL AGAIN!", "GO, MANONG, KAYA 'YAN!" },
            [Logic.Lines.Downhill] = new[] { "BRAKE PO, MANONG!", "SO STEEP!", "CAREFUL SA DOWNHILL PO!" },
            [Logic.Lines.Viewpoint] = new[] { "WOW, NICE VIEW!", "PHOTO MUNA PO!", "SO COLD AND SO PRETTY!" },
            [Logic.Lines.Smooth] = new[] { "GAWIS, MANONG!", "SMOOTH RIDE, THANK YOU PO!", "GREAT DRIVING, MANONG!", "GAWIS! VERY SMOOTH!" },
            [Logic.Lines.Board] = new[] { "BAYAD PO, MANONG! THANKS!", "ONE STUDENT PO, MANONG!", "PAKI-ABOT PO, THANK YOU!" },
            [Logic.Lines.Alight] = new[] { "PARA PO! THANK YOU!", "HERE LANG PO, MANONG!", "SA TABI LANG PO, THANKS!" },
            [Logic.Lines.Polite] = new[] { "THANK YOU, MANONG!", "GAWIS! INGAT PO!" },
            [Logic.Lines.LateForWork] = new[] { "I'M LATE FOR CLASS!", "MALE-LATE NA PO AKO, MANONG!" },
            [Logic.Lines.GoingHome] = new[] { "SO TIRED NA PO!", "HOME NA, FINALLY!" },
            [Logic.Lines.Traffic] = new[] { "SESSION ROAD TRAFFIC NA NAMAN!", "SO MUCH TRAFFIC!" },
            [Logic.Lines.JamClear] = new[] { "FINALLY!", "LET'S GO, MANONG!" },
        };

        // ------------------------------------------------------------------ one-off bubbles (Phrase)
        private static Dictionary<string, string> P(params string[] kv)
        {
            var d = new Dictionary<string, string>();
            for (int i = 0; i + 1 < kv.Length; i += 2) d[kv[i]] = kv[i + 1];
            return d;
        }

        private static readonly Dictionary<RiderDialect, Dictionary<string, string>> Phrases = new Dictionary<RiderDialect, Dictionary<string, string>>
        {
            [RiderDialect.Cebuano] = P(
                "PRRRT! TABI, KUYA!", "PRRRT! TABI SA, NONG!",
                "KUYA NAMAN!", "NONG, AYAW NA OY!",
                "KUYA, PULA NA!", "NONG, PULA NA!",
                "NAKU, NAUBUSAN!", "AGAY, NAHUTDAN!",
                "O, SAAN KA PUPUNTA? BAYAD MUNA!", "OY, ASA KA PADULONG? BAYAD SA!",
                "LATE NA 'KO DAHIL SA'YO, KUYA!", "NA-LATE KO TUNGOD NIMO, NONG!",
                "ABOT AKO! SALAMAT, KUYA!", "NAKAABOT KO! SALAMAT, NONG!",
                "SORRY PO, ETO NA BAYAD!", "SORRY, NONG, ANI ANG BAYAD!",
                "KUYA, HUMINTO KA NAMAN!", "NONG, HUNONG SA, PALIHUG!",
                "SIGE, WARNING MUNA. AYUSIN MO!", "SIGE, WARNING SA. AYUHA NA!",
                "HULI KA!", "NA-TICKET KA, NONG!",
                "SALAMAT SA PASAHERO, BOSS!", "SALAMAT SA PASAHERO, BAI!",
                "SALAMAT PO, KUYA!", "SALAMAT, NONG!",
                "WAAAH! DUMUDULAS!", "WAAAH! NADAHILIG!",
                "KAWAWA NAMAN ANG MAGSASAKA, KUYA!", "KALOOY SA MAG-UUMA, NONG!"),
            [RiderDialect.DavaoBisaya] = P(
                "PRRRT! TABI, KUYA!", "PRRRT! TABI SA, KUYA!",
                "KUYA NAMAN!", "KUYA, AYAW NA BA!",
                "KUYA, PULA NA!", "KUYA, PULA NA BA!",
                "NAKU, NAUBUSAN!", "HALA, NAHUTDAN TA!",
                "O, SAAN KA PUPUNTA? BAYAD MUNA!", "OY, ASA KA? BAYAD SA, BA!",
                "LATE NA 'KO DAHIL SA'YO, KUYA!", "NA-LATE KO TUNGOD NIMO, KUYA!",
                "ABOT AKO! SALAMAT, KUYA!", "NAKAABOT KO! SALAMAT, KUYA!",
                "SORRY PO, ETO NA BAYAD!", "SORRY, KUYA, MAO NI ANG BAYAD!",
                "KUYA, HUMINTO KA NAMAN!", "KUYA, HUNONG SA BA!",
                "SIGE, WARNING MUNA. AYUSIN MO!", "SIGE, WARNING SA. AYUHA, HA!",
                "HULI KA!", "NA-TICKET KA, KUYA!",
                "SALAMAT SA PASAHERO, BOSS!", "SALAMAT SA PASAHERO, BAI!",
                "SALAMAT PO, KUYA!", "SALAMAT KAAYO, KUYA!",
                "WAAAH! DUMUDULAS!", "WAAAH! NADAHILIG!"),
            [RiderDialect.Waray] = P(
                "PRRRT! TABI, KUYA!", "PRRRT! TABI ANAY, MANOY!",
                "KUYA NAMAN!", "MANOY, AYAW LA!",
                "KUYA, PULA NA!", "MANOY, PULA NA!",
                "NAKU, NAUBUSAN!", "AGUY, WARA NA GAS!",
                "O, SAAN KA PUPUNTA? BAYAD MUNA!", "OY, DIIN KA MAKADTO? BAYAD ANAY!",
                "LATE NA 'KO DAHIL SA'YO, KUYA!", "NA-LATE AK TUNGOD HA IM, MANOY!",
                "ABOT AKO! SALAMAT, KUYA!", "NAKAABOT AK! SALAMAT, MANOY!",
                "SORRY PO, ETO NA BAYAD!", "SORRY, MANOY, INI AN BAYAD!",
                "KUYA, HUMINTO KA NAMAN!", "MANOY, HUNONG ANAY, ALAYON!",
                "SIGE, WARNING MUNA. AYUSIN MO!", "SIGE, WARNING ANAY. PAG-AYAD!",
                "HULI KA!", "NA-TICKET KA, MANOY!",
                "SALAMAT SA PASAHERO, BOSS!", "SALAMAT HA PASAHERO, BOSS!",
                "SALAMAT PO, KUYA!", "DAMU NGA SALAMAT, MANOY!"),
            [RiderDialect.Ilocano] = P(
                "PRRRT! TABI, KUYA!", "PRRRT! AGIGIDKA, MANONG!",
                "KUYA NAMAN!", "MANONG, ANIA DAYTA!",
                "PRRRT! PULA NA, BOSS!", "PRRRT! NALABAGA NAN, BOSS!",
                "KUYA, PULA NA!", "MANONG, NALABAGA NAN!",
                "NAKU, NAUBUSAN!", "AY, NAIBUS TI GAS!",
                "O, SAAN KA PUPUNTA? BAYAD MUNA!", "SADINO TI PAPANAM? BAYAD PAY!",
                "LATE NA 'KO DAHIL SA'YO, KUYA!", "NA-LATE AK GAPU KENKA, MANONG!",
                "ABOT AKO! SALAMAT, KUYA!", "NAKADANONAK! AGYAMANAK, MANONG!",
                "SORRY PO, ETO NA BAYAD!", "PASENSIA, MANONG, DAYTOY TI BAYAD!",
                "KUYA, HUMINTO KA NAMAN!", "MANONG, AGSARDENGKA KADI!",
                "SIGE, WARNING MUNA. AYUSIN MO!", "SIGE, WARNING PAY. SAYAATEM!",
                "HULI KA!", "NA-TICKET KA, MANONG!",
                "SALAMAT SA PASAHERO, BOSS!", "AGYAMANAK ITI PASAHERO, BOSS!",
                "SALAMAT PO, KUYA!", "AGYAMANAK, MANONG!",
                "WAAAH! DUMUDULAS!", "WAAAH! AGGALIS!",
                "KAWAWA NAMAN ANG MAGSASAKA, KUYA!", "KAASI MET TI MANNALON, MANONG!"),
            [RiderDialect.Bicolano] = P(
                "PRRRT! TABI, KUYA!", "PRRRT! TABI MUNA, MANOY!",
                "KUYA NAMAN!", "MANOY, ANO MAN IYAN!",
                "KUYA, PULA NA!", "MANOY, PULA NA!",
                "NAKU, NAUBUSAN!", "NAKU, NAUBOS AN GAS!",
                "O, SAAN KA PUPUNTA? BAYAD MUNA!", "SAIN KA MADUMAN? BAYAD MUNA!",
                "LATE NA 'KO DAHIL SA'YO, KUYA!", "NA-LATE AKO HULI SA SAIMO, MANOY!",
                "ABOT AKO! SALAMAT, KUYA!", "NAKAABOT AKO! DIOS MABALOS!",
                "SORRY PO, ETO NA BAYAD!", "PASENSYA, MANOY, INI AN BAYAD!",
                "KUYA, HUMINTO KA NAMAN!", "MANOY, PUNDO MUNA TABI!",
                "SIGE, WARNING MUNA. AYUSIN MO!", "SIGE, WARNING MUNA. AYUSON MO!",
                "HULI KA!", "NA-TICKET KA, MANOY!",
                "SALAMAT SA PASAHERO, BOSS!", "DIOS MABALOS SA PASAHERO, BOSS!",
                "SALAMAT PO, KUYA!", "DIOS MABALOS, MANOY!",
                "KAWAWA NAMAN ANG MAGSASAKA, KUYA!", "KAHEREHERAK AN PARAUMA, MANOY!",
                "TAKPAN ANG ILONG, KUYA! ABO NG MAYON!", "TAHOBI AN DUNGO, MANOY! ABO KAN MAYON!",
                "SALAMAT, KUYA! NAKALABAS TAYO!", "DIOS MABALOS! NAKALUWAS KITA!",
                "*UBO* *UBO* ANG KAPAL NG ABO!", "*UBO* *UBO* KADAKOL NA ABO!"),
        };
    }
}

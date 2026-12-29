using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// The jeepney radio: station 0 is the route's own music (or the Patok sound trip), then three
    /// original stations. While a station plays, the DJ's lines (jokes, shout-outs and traffic reports
    /// made from the route, time and weather) scroll on the HUD every <see cref="TalkEvery"/> seconds.
    /// All music is original; the DJ speaks in text (no recorded voices).
    /// Station 4 plays our own remixes of public-domain Filipino folk songs (new arrangements made
    /// for the game). Station 5, "Sariling tugtog", turns the game music off so the player's own
    /// music app (Spotify, YouTube Music...) keeps playing underneath the sound effects.
    /// </summary>
    public static class Radio
    {
        public const int Stations = 6;
        public const int Folk = 4, OwnMusic = 5;
        public const float TalkEvery = 24f;

        public static readonly string[] Names = { "MUSIKA NG RUTA", "DZJR 99.1 · OPM", "JEEP FM 101.5", "RADYO PASADA 1020 AM",
                                                  "KATUTUBO FM 88.8 · FOLK REMIX", "SARILING TUGTOG" };

        /// <summary>A folk remix: the clip in Resources/Music, its title and the style of our arrangement.</summary>
        public readonly struct Track
        {
            public readonly string Resource, Title, Style;
            public Track(string resource, string title, string style) { Resource = resource; Title = title; Style = style; }
        }

        /// <summary>The melodies are traditional (public domain); the arrangements and recordings are the game's own.</summary>
        public static readonly Track[] FolkTracks =
        {
            new Track("folk_bahay_kubo_budots", "Bahay Kubo", "Budots Remix"),
            new Track("folk_leron_leron_acoustic", "Leron Leron Sinta", "Acoustic"),
        };

        public const string Credit = "Traditional · arr. Jeepney Rush";

        public static string NowPlaying(Track t) => $"NOW PLAYING: {t.Title} ({t.Style}) · {Credit}";

        /// <summary>Next track of the folk playlist (wraps around; 0 when there are none).</summary>
        public static int NextTrack(int current, int count) => count <= 0 ? 0 : (current + 1 + count) % count;

        /// <summary>True for stations that play no game music at all.</summary>
        public static bool Silent(int station) => station == OwnMusic;

        public static int Next(int station) => (station + 1) % Stations;

        private static readonly string[] Opm =
        {
            "Para sa lahat ng tsuper diyan sa kalsada, ito ang kanta para sa inyo!",
            "Request mula kay Aling Nena ng Tondo: \"Para sa asawa kong driver, ingat lagi!\"",
            "Kung may hugot ka ngayong gabi, nasa tamang istasyon ka. Pakinggan natin.",
            "Shout-out sa mga estudyante: kaya n'yo 'yan, malapit na ang Christmas break!",
            "Kung mahal mo siya, ihatid mo... pero bayad muna sa pamasahe!",
        };
        private static readonly string[] Jams =
        {
            "JEEP FM! Ang istasyon na umaandar kahit traffic!",
            "Taas ang kamay ng mga naka-sabit diyan! Ingat lang, ha!",
            "Bagong tugtog, bagong biyahe! Lakasan ang volume, kuya!",
            "Ang tunay na budol? Yung \"isang sakay na lang\" pero apat pa ang sumakay!",
            "Paalala: ang busina ay para sa pag-iingat, hindi para sa pagkanta. Pero sige, isa pa!",
        };
        private static readonly string[] FolkLines =
        {
            "KATUTUBO FM! Mga awit ng lolo't lola, bagong tunog para sa kalsada!",
            "Sino'ng kumanta nito noong elementarya? Taas ang kamay... pero hawak pa rin ang manibela!",
            "Lumang kanta, bagong indak! Budots man o acoustic, Pinoy na Pinoy!",
            "Paalala mula sa Bahay Kubo: kumain ng gulay para malakas sa biyahe!",
            "Shout-out sa mga guro ng MAPEH! Ito ang mga kantang itinuro n'yo, ni-remix namin!",
        };
        private static readonly string[] Jokes =
        {
            "Bakit malungkot ang jeep? Kasi lagi siyang iniiwan sa terminal.",
            "Anong sabi ng gulong sa kalsada? \"Ikaw ang daan ko.\"",
            "Kuya, bayad po! ... Saan po ito? ... Sa puso mo po.",
            "Bakit hindi nagre-retire ang mga tsuper? Kasi hindi sila marunong huminto... maliban sa PARA!",
        };

        /// <summary>A DJ line for the station (traffic reports on the AM station use the route, time and weather).</summary>
        public static string Line(int station, EnvironmentKind env, float hour, bool raining, float jam, GameRandom rng)
        {
            switch (station)
            {
                case 1: return Lines.Pick(Opm, rng);
                case 2: return rng.Next() < 0.35 ? Lines.Pick(Jokes, rng) : Lines.Pick(Jams, rng);
                case 3: return rng.Next() < 0.6 ? Traffic(env, hour, raining, jam, rng) : Lines.Pick(Jokes, rng);
                case Folk: return rng.Next() < 0.25 ? Lines.Pick(Jokes, rng) : Lines.Pick(FolkLines, rng);
                default: return null;
            }
        }

        public static string Traffic(EnvironmentKind env, float hour, bool raining, float jam, GameRandom rng)
        {
            string place = env == EnvironmentKind.Edsa ? (rng.Next() < 0.5 ? "EDSA southbound sa Guadalupe" : "EDSA northbound sa Cubao")
                : env == EnvironmentKind.Manila ? "Taft Avenue at España" : env == EnvironmentKind.Cebu ? "Colon at Osmeña Boulevard"
                : env == EnvironmentKind.Baguio ? "Session Road at Marcos Highway" : env == EnvironmentKind.Mountain ? "Halsema Highway"
                : env == EnvironmentKind.Beach ? "coastal road" : env == EnvironmentKind.Fiesta ? "plaza dahil sa prusisyon"
                : env == EnvironmentKind.Intramuros ? "Jones Bridge papuntang Binondo" : env == EnvironmentKind.Quiapo ? "Recto at Divisoria"
                : env == EnvironmentKind.Ilocos ? "Manila North Road sa Laoag" : env == EnvironmentKind.Bicol ? "Daang Maharlika sa Daraga"
                : env == EnvironmentKind.Nayon ? "farm-to-market road papuntang bayan"
                : env == EnvironmentKind.SamarLeyte ? "San Juanico Bridge papuntang Samar" : env == EnvironmentKind.Davao ? "C.M. Recto at San Pedro Street" : "national highway";
            string flow = jam > 0.5f ? "mabigat at halos hindi gumagalaw" : jam > 0.1f ? "mabagal" : (hour >= 7 && hour <= 9) || (hour >= 17 && hour <= 19) ? "medyo mabigat, rush hour na" : "maluwag";
            string weather = raining ? " May ulan, kaya dahan-dahan at buksan ang ilaw." : hour >= 18 || hour < 5 ? " Gabi na, ingat sa mga tumatawid." : " Maaraw, mainit, kaya uminom ng tubig, mga tsuper!";
            return $"TRAFFIC UPDATE: ang daloy sa {place} ay {flow}.{weather}";
        }
    }
}

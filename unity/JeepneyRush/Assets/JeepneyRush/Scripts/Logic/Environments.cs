using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>Routes. Saved games, the server and ghosts store these numbers: only ever append.</summary>
    public enum EnvironmentKind { Manila, Provincial, Beach, Mountain, Edsa, Cebu, Baguio, Fiesta, Intramuros, Ilocos, Quiapo, Bicol, Nayon,
        // appended (never renumber: saves, the server and older app versions use these numbers)
        SamarLeyte, Davao }

    /// <summary>Route definitions: unlock rules, stop names and traffic mix per environment.</summary>
    public static class Environments
    {
        public sealed class Def
        {
            public EnvironmentKind Kind;
            public string Name;
            public string Tagline;
            /// <summary>Best single-run distance needed to unlock (0 = free).</summary>
            public float UnlockDistance;
        }

        public static readonly Def[] All =
        {
            new Def { Kind = EnvironmentKind.Manila, Name = "Manila Streets", Tagline = "Sari-sari stores, tangled wires and heavy traffic.", UnlockDistance = 0 },
            new Def { Kind = EnvironmentKind.Provincial, Name = "Provincial Road", Tagline = "Rice fields, coconut trees and tricycles.", UnlockDistance = 1000 },
            new Def { Kind = EnvironmentKind.Beach, Name = "Beach Highway", Tagline = "Ocean views, palm trees and bangkas.", UnlockDistance = 2500 },
            new Def { Kind = EnvironmentKind.Mountain, Name = "Mountain Province", Tagline = "Steep zigzag roads on the cliffside, mud patches, pine forests and rice terraces.", UnlockDistance = 4000 },
            new Def { Kind = EnvironmentKind.Edsa, Name = "EDSA", Tagline = "MRT overhead, buses, malls and the worst rush-hour traffic in the country.", UnlockDistance = 1800 },
            new Def { Kind = EnvironmentKind.Cebu, Name = "Cebu City", Tagline = "Downtown Colon, IT Park towers, the sea and the mountains.", UnlockDistance = 3200 },
            new Def { Kind = EnvironmentKind.Baguio, Name = "Baguio", Tagline = "Pine trees, fog, steep hills and Session Road.", UnlockDistance = 5000 },
            new Def { Kind = EnvironmentKind.Fiesta, Name = "Fiesta Town", Tagline = "Banderitas, parade floats, brass bands and crowded streets.", UnlockDistance = 2200 },
            new Def { Kind = EnvironmentKind.Intramuros, Name = "Intramuros & Binondo", Tagline = "Cobblestones, kalesas, the old walled city and Chinatown.", UnlockDistance = 2800 },
            new Def { Kind = EnvironmentKind.Ilocos, Name = "Ilocos Road Trip", Tagline = "Vigan's heritage streets, the Paoay dunes and the Bangui windmills.", UnlockDistance = 5600 },
            new Def { Kind = EnvironmentKind.Quiapo, Name = "Quiapo & Divisoria", Tagline = "The busiest market streets: crowds, karitons and rival jeepneys.", UnlockDistance = 1500 },
            new Def { Kind = EnvironmentKind.Bicol, Name = "Bicol Mayon Loop", Tagline = "Mayon Volcano, lahar channels, pili and Bicol Express.", UnlockDistance = 3600 },
            new Def { Kind = EnvironmentKind.Nayon, Name = "Sa Aming Nayon", Tagline = "Farm-to-market roads in the far provinces: dirt and rocks, river spillways, carabaos and bamboo waiting sheds.", UnlockDistance = 3000 },
            new Def { Kind = EnvironmentKind.SamarLeyte, Name = "Samar-Leyte", Tagline = "Tacloban to Samar over the San Juanico Bridge, the longest bridge in the Philippines.", UnlockDistance = 4400 },
            new Def { Kind = EnvironmentKind.Davao, Name = "Davao City", Tagline = "Mount Apo, durian stands, strict speed limits and the Kadayawan festival.", UnlockDistance = 3800 },
        };

        /// <summary>
        /// Routes the daily challenge picks from. Fixed at the original eight: older app versions
        /// (which don't have the newer routes) must still be able to play every daily challenge,
        /// and the server picks the same way (jr_private.daily_challenge).
        /// </summary>
        public const int DailyRoutes = 8;

        public static Def Get(EnvironmentKind k) => All[(int)k];

        public static bool IsUnlocked(EnvironmentKind k, float bestDistance) => bestDistance >= Get(k).UnlockDistance;

        /// <summary>How much traffic the route has (multiplies the vehicle patterns).</summary>
        public static float TrafficDensity(EnvironmentKind k) =>
            k == EnvironmentKind.Mountain ? 0.3f : k == EnvironmentKind.Edsa ? 1.9f : k == EnvironmentKind.Cebu ? 1.15f : k == EnvironmentKind.Baguio ? 0.8f
            : k == EnvironmentKind.Fiesta ? 1.2f : k == EnvironmentKind.Manila ? 1.3f : k == EnvironmentKind.Quiapo ? 1.25f
            : k == EnvironmentKind.Intramuros ? 0.75f : k == EnvironmentKind.Ilocos ? 0.7f : k == EnvironmentKind.Bicol ? 0.85f : k == EnvironmentKind.Nayon ? 0.5f
            : k == EnvironmentKind.SamarLeyte ? 1.15f : k == EnvironmentKind.Davao ? 1.1f : 1f; // Samar-Leyte: the busy Maharlika Highway // Nayon: a quiet barrio road
        /// <summary>Chance of an extra vehicle between two rows (busy city roads: Manila streets, EDSA).</summary>
        public static float ExtraTrafficChance(EnvironmentKind k) => k == EnvironmentKind.Edsa ? 0.6f : k == EnvironmentKind.Manila ? 0.55f : 0f;
        /// <summary>Rows come closer together on the busiest city roads (never below the reaction-time gap).</summary>
        public static float RowGapScale(EnvironmentKind k) => k == EnvironmentKind.Edsa ? 0.8f : k == EnvironmentKind.Manila ? 0.85f : 1f;
        /// <summary>How bad the traffic jams get (0 = none). EDSA is the real deal; Cebu has lighter jams.</summary>
        public static float JamIntensity(EnvironmentKind k) => k == EnvironmentKind.Edsa ? 1f : k == EnvironmentKind.Cebu ? 0.55f : 0f;
        /// <summary>
        /// Two-way roads: the left lane (0) carries oncoming traffic (provincial and coastal highways,
        /// and the mountain road, where it is the only other lane).
        /// </summary>
        public static bool TwoWay(EnvironmentKind k) => k == EnvironmentKind.Provincial || k == EnvironmentKind.Beach || k == EnvironmentKind.Mountain || k == EnvironmentKind.Baguio
            || k == EnvironmentKind.Ilocos || k == EnvironmentKind.Bicol || k == EnvironmentKind.Nayon || k == EnvironmentKind.SamarLeyte;
        /// <summary>
        /// Lanes on the route. The mountain zigzag is a true two-lane road (one lane each way, like the
        /// Halsema): passing a slow truck means pulling into the oncoming lane.
        /// </summary>
        public static int LaneCount(EnvironmentKind k, int normal = 3) => TwoLane(k) ? 2 : normal; // Baguio: narrow two-way mountain city road
        /// <summary>
        /// Two-lane routes: the mountain roads, the provincial road, the Ilocos highway and the Bicol
        /// loop (one lane each way: overtaking means pulling into the oncoming lane), and the narrow
        /// old streets of Intramuros and Binondo (two lanes, both going your way).
        /// </summary>
        public static bool TwoLane(EnvironmentKind k) => k == EnvironmentKind.Mountain || k == EnvironmentKind.Baguio || k == EnvironmentKind.Ilocos || k == EnvironmentKind.Intramuros
            || k == EnvironmentKind.Provincial || k == EnvironmentKind.Bicol || k == EnvironmentKind.Nayon
            || k == EnvironmentKind.SamarLeyte; // the Maharlika Highway and the San Juanico Bridge: one lane each way
        /// <summary>Lane width (m): the two lanes are wider, with paved shoulders outside them.</summary>
        public static float LaneSpacing(EnvironmentKind k, float normal) => TwoLane(k) ? 3.6f : normal;
        /// <summary>Road surface texture (Resources/Textures) for a paved route.</summary>
        public static string RoadTexture(EnvironmentKind k) =>
            k == EnvironmentKind.Nayon ? "road_nayon" : Concrete(k) ? "road_concrete" : k == EnvironmentKind.Intramuros ? "road_cobble" : k == EnvironmentKind.Baguio || k == EnvironmentKind.Ilocos ? "road_baguio"
            : k == EnvironmentKind.Provincial || k == EnvironmentKind.Bicol || k == EnvironmentKind.SamarLeyte ? "road_highway"
            : TwoWay(k) ? "road_twoway" : "road";
        /// <summary>Applies the route's lane layout to a run's balance (lane count and width).</summary>
        public static BalanceConfig ApplyLanes(BalanceConfig c, EnvironmentKind k)
        {
            c.laneCount = LaneCount(k, c.laneCount);
            c.laneSpacing = LaneSpacing(k, c.laneSpacing);
            return c;
        }
        /// <summary>The lane the jeepney starts in: the middle one, or your own lane on a two-lane road.</summary>
        public static int StartLane(int laneCount) => laneCount / 2;
        public const int OncomingLane = 0;

        /// <summary>Tricycles are banned on EDSA and in Baguio.</summary>
        public static bool Tricycles(EnvironmentKind k) => k != EnvironmentKind.Edsa && k != EnvironmentKind.Baguio && k != EnvironmentKind.Intramuros;
        /// <summary>PARA stops are this much farther apart (remote mountain barangays).</summary>
        public static float StopSpacingScale(EnvironmentKind k) => k == EnvironmentKind.Mountain ? 1.5f : k == EnvironmentKind.Nayon ? 1.2f : k == EnvironmentKind.Quiapo ? 0.8f : k == EnvironmentKind.Ilocos ? 1.15f : k == EnvironmentKind.SamarLeyte ? 1.1f : 1f;
        /// <summary>Gas stations farther apart (still within one tank – checked by tests).</summary>
        public static float StationSpacingScale(EnvironmentKind k) => k == EnvironmentKind.Mountain ? 1.12f : k == EnvironmentKind.Baguio ? 0.9f : 1f; // Baguio: climbs burn more
        /// <summary>Signalised intersections are rare on mountain roads.</summary>
        /// <summary>Signalised crossroads (none on the mountain cliff road: a wall on one side, a drop on the other).</summary>
        /// <summary>
        /// Big-city routes where traffic going your way stops at red lights and queues at the line (Manila,
        /// EDSA, Cebu, Quiapo). Elsewhere the crossings stay clear of traffic as before.
        /// </summary>
        public static bool RedLightTraffic(EnvironmentKind k) => k == EnvironmentKind.Manila || k == EnvironmentKind.Edsa || k == EnvironmentKind.Cebu || k == EnvironmentKind.Quiapo;
        public static bool Intersections(EnvironmentKind k) => k != EnvironmentKind.Mountain && k != EnvironmentKind.Nayon; // Nayon: no traffic lights in the barrio
        public static float IntersectionSpacingScale(EnvironmentKind k) => k == EnvironmentKind.Mountain ? 3.2f : k == EnvironmentKind.Edsa ? 1.8f : k == EnvironmentKind.Baguio ? 1.4f
            : k == EnvironmentKind.Ilocos ? 1.3f : k == EnvironmentKind.Bicol ? 1.15f : 1f;
        /// <summary>Road texture shake: the mountain road's concrete slabs give small jolts (mud patches do the rest). 0 = smooth.</summary>
        public static float Roughness(EnvironmentKind k) => k == EnvironmentKind.Nayon ? 0.34f : k == EnvironmentKind.Mountain ? 0.3f : k == EnvironmentKind.Intramuros ? 0.22f : 0f;
        /// <summary>Sa Aming Nayon is unpaved: packed earth and gravel (dirt curbs, no road paint).</summary>
        public static bool Paved(EnvironmentKind k) => k != EnvironmentKind.Nayon;
        /// <summary>Concrete slabs instead of asphalt (Halsema-style mountain highway).</summary>
        public static bool Concrete(EnvironmentKind k) => k == EnvironmentKind.Mountain;
        /// <summary>Painted speed humps (none on the zigzag mountain road).</summary>
        public static bool Humps(EnvironmentKind k) => k != EnvironmentKind.Mountain && k != EnvironmentKind.Nayon;
        /// <summary>
        /// Cliff road: a rock wall on the right, a guardrail and a drop to the valley on the
        /// left. Its scenery is cut into short slices so it can follow the tight bends.
        /// </summary>
        public static bool CliffRoad(EnvironmentKind k) => k == EnvironmentKind.Mountain;
        /// <summary>How much an uphill grade slows the jeepney (0 = slopes don't matter).</summary>
        public static float UphillDrag(EnvironmentKind k) => k == EnvironmentKind.Mountain ? 2.2f : k == EnvironmentKind.Baguio ? 2.6f : 0f;
        /// <summary>How much a descent speeds the jeepney up by itself (0 = not at all): Baguio's steep hills.</summary>
        public static float DownhillBoost(EnvironmentKind k) => k == EnvironmentKind.Baguio ? 2.8f : 0f;
        /// <summary>Scenery cut into short slices so it follows tight bends (mountain zigzag, Baguio hairpins).</summary>
        public static bool SlicedScenery(EnvironmentKind k) => k == EnvironmentKind.Mountain || k == EnvironmentKind.Baguio;

        /// <summary>Relative traffic weights (sedan, suv, tricycle, motorcycle, bus, truck) per environment.</summary>
        public static float[] TrafficWeights(EnvironmentKind k)
        {
            switch (k)
            {
                case EnvironmentKind.Provincial: return new[] { 1.2f, 0.8f, 3.2f, 2.4f, 0.5f, 1.0f };
                case EnvironmentKind.Beach: return new[] { 2.2f, 2.6f, 1.6f, 1.4f, 0.8f, 0.5f };
                case EnvironmentKind.Mountain: return new[] { 0.4f, 1.0f, 0.3f, 2.4f, 0.15f, 2.2f }; // vegetable trucks and motorbikes
                case EnvironmentKind.Edsa: return new[] { 3.2f, 2.2f, 0f, 2.0f, 2.4f, 0.6f };    // cars, SUVs, motorbikes and lots of buses
                case EnvironmentKind.Cebu: return new[] { 2.6f, 1.6f, 1.0f, 2.6f, 0.9f, 0.7f };  // motorbikes everywhere ("habal-habal")
                case EnvironmentKind.Baguio: return new[] { 3.0f, 2.0f, 0f, 1.0f, 0.4f, 0.6f };  // taxis and SUVs up the hills
                case EnvironmentKind.Fiesta: return new[] { 1.4f, 0.8f, 3.4f, 2.6f, 0.2f, 0.3f }; // town streets: tricycles and motorbikes
                case EnvironmentKind.Intramuros: return new[] { 2.6f, 1.4f, 0f, 1.6f, 0.1f, 0.3f };  // taxis and cars in the old streets (kalesas come on their own)
                case EnvironmentKind.Ilocos: return new[] { 1.2f, 1.2f, 2.6f, 2.4f, 0.9f, 0.8f };    // tricycles in town, buses and trucks on the highway
                case EnvironmentKind.Quiapo: return new[] { 1.6f, 0.8f, 2.4f, 2.6f, 0.2f, 0.9f };    // delivery trucks, tricycles and motorbikes
                case EnvironmentKind.Bicol: return new[] { 1.1f, 1.0f, 3.0f, 2.4f, 0.8f, 0.9f };     // provincial mix
                case EnvironmentKind.Nayon: return new[] { 0f, 0.25f, 2.6f, 3.4f, 0f, 1.1f };        // motorbikes, tricycles, cargo trucks; no buses, no cars
                case EnvironmentKind.SamarLeyte: return new[] { 1.3f, 1.2f, 2.0f, 2.4f, 1.0f, 1.1f }; // buses and trucks on the Maharlika Highway, tricycles in town
                case EnvironmentKind.Davao: return new[] { 2.6f, 1.8f, 1.4f, 2.4f, 0.7f, 0.6f };      // taxis, cars and motorbikes in the city
                default: return new[] { 3f, 1.6f, 1.5f, 1.1f, 1f, 0.8f };
            }
        }
    }

    /// <summary>All stop names. The stop-sign texture atlas is drawn in this exact order (4 x 11 cells).</summary>
    public static class StopNames
    {
        public static readonly string[] All =
        {
            // Manila (0..19)
            "QUIAPO", "CUBAO", "DIVISORIA", "RECTO", "LAWTON", "ESPANA", "TAFT", "MONUMENTO", "BACLARAN",
            "BLUMENTRITT", "KALAW", "PACO", "STA. MESA", "PEDRO GIL", "VITO CRUZ", "LIBERTAD", "SAMPALOC",
            "ERMITA", "MALATE", "TONDO",
            // Provincial (20..31) – town and barangay landmarks, no Metro Manila names
            "POBLACION", "SAN ISIDRO", "PALENGKE", "SIMBAHAN", "MUNISIPYO", "BRGY. MALIGAYA",
            "BAYAN", "PLAZA", "CROSSING", "SAN ROQUE", "KAPITOLYO", "TERMINAL",
            // Beach (32..43) – coastal stops
            "WHITE BEACH", "PUERTO", "BAYBAYIN", "PIER", "LIGHTHOUSE", "RESORT",
            "DAUNGAN", "FISHPORT", "BOULEVARD", "COVE", "LAGUNDI", "DIVE SHOP",
            // Mountain Province (44..55) – Cordillera towns and landmarks
            "BONTOC", "SAGADA", "BESAO", "SABANGAN", "TADIAN", "BAUKO",
            "SADANGA", "BARLIG", "NATONIN", "ECHO VALLEY", "RICE TERRACES", "VIEWDECK",
            // EDSA (56..67) – stations and landmarks from Monumento to Taft
            "MONUMENTO", "BALINTAWAK", "NORTH AVE", "QUEZON AVE", "KAMUNING", "CUBAO",
            "ORTIGAS", "SHAW", "GUADALUPE", "BUENDIA", "AYALA", "TAFT AVE",
            // Cebu City (68..79)
            "COLON", "CARBON", "FUENTE OSMENA", "IT PARK", "AYALA CEBU", "SM CEBU",
            "MANDAUE", "MABOLO", "LAHUG", "TALAMBAN", "PIER 1", "CAPITOL",
            // Baguio (80..91)
            "SESSION RD", "BURNHAM PARK", "MINES VIEW", "CAMP JOHN HAY", "WRIGHT PARK", "TEACHERS CAMP",
            "LA TRINIDAD", "PUBLIC MARKET", "CATHEDRAL", "LOURDES GROTTO", "BOTANICAL", "MARCOS HWY",
            // Fiesta Town (92..103) – the town fiesta: church, plaza, perya
            "PLAZUELA", "SIMBAHAN", "PATIO", "PERYAHAN", "KUMBENTO", "MUNISIPYO",
            "COVERED COURT", "PALENGKE", "STA. CRUZ", "SAN JOSE", "BRGY. HALL", "KAPILYA",
            // Intramuros & Binondo (104..115)
            "FORT SANTIAGO", "CATHEDRAL", "SAN AGUSTIN", "PLAZA ROMA", "PUERTA REAL", "LETRAN",
            "BINONDO CHURCH", "ONGPIN", "ESCOLTA", "JONES BRIDGE", "CHINATOWN", "SALAZAR",
            // Ilocos (116..127)
            "CRISOLOGO", "PLAZA SALCEDO", "BANTAY", "SAN JUAN", "LAOAG", "PAOAY CHURCH",
            "SAND DUNES", "BATAC", "BURGOS", "BANGUI", "PAGUDPUD", "KAPURPURAWAN",
            // Quiapo & Divisoria (128..139)
            "QUIAPO CHURCH", "PLAZA MIRANDA", "CARRIEDO", "HIDALGO", "ARLEGUI", "QUINTA",
            "TUTUBAN", "168 MALL", "ILAYA", "TABORA", "RECTO AVE", "SOLER",
            // Bicol (140..151)
            "LEGAZPI", "DARAGA", "CAGSAWA", "CAMALIG", "GUINOBATAN", "LIGAO",
            "TABACO", "STO. DOMINGO", "SAN ROQUE", "LIGNON HILL", "EMBARCADERO", "BICOL UNIV",
            // Sa Aming Nayon (152..163) – sitios and barrio landmarks
            "SITIO MALIGAYA", "KAPILYA", "BRGY. HALL", "PUROK 3", "BUKID", "SPILLWAY",
            "TINDAHAN", "ESKWELAHAN", "KISKISAN", "HEALTH CENTER", "SITIO BATO", "CROSSING",
            // Samar-Leyte (164..175) – Tacloban, the San Juanico Bridge, Santa Rita and Basey
            "TACLOBAN", "STO. NINO", "ASTRODOME", "MAGSAYSAY BLVD", "MARASBARAS", "ABUCAY",
            "DIIT", "CABALAWAN", "STA. RITA", "BASEY", "SOHOTON", "STA. RITA PLAZA",
            // Davao City (176..187)
            "SAN PEDRO", "PEOPLES PARK", "BANKEROHAN", "AGDAO", "BAJADA", "LANANG",
            "MATINA", "ECOLAND", "TORIL", "BUHANGIN", "CITY HALL", "ROXAS AVE",
        };

        public const int AtlasColumns = 4, AtlasRows = 47;

        /// <summary>
        /// Each stop has its own sign picture named after the stop ("stop_sadanga"), so a sign can
        /// only ever show its own name – no atlas index that could drift out of sync.
        /// </summary>
        public static string SignTexture(int index)
        {
            index = Math.Max(0, Math.Min(All.Length - 1, index));
            var n = All[index].ToLowerInvariant();
            // the route goes in the name too: CUBAO and MONUMENTO exist on both Manila streets and EDSA (different sign colours)
            string route = index <= ManilaTo ? "mnl" : index <= ProvincialTo ? "prov" : index <= BeachTo ? "beach" : index <= MountainTo ? "mtn" : index <= EdsaTo ? "edsa" : index <= CebuTo ? "cebu" : index <= BaguioTo ? "bgo"
                : index <= FiestaTo ? "fiesta" : index <= IntramurosTo ? "intra" : index <= IlocosTo ? "ilocos" : index <= QuiapoTo ? "quiapo" : index <= BicolTo ? "bicol" : index <= NayonTo ? "nayon" : index <= SamarLeyteTo ? "samar" : "davao";
            var sb = new System.Text.StringBuilder("stop_" + route + "_");
            foreach (char ch in n) sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            return sb.ToString().Replace("__", "_").TrimEnd('_');
        }
        public const int ManilaFrom = 0, ManilaTo = 19, ProvincialFrom = 20, ProvincialTo = 31, BeachFrom = 32, BeachTo = 43, MountainFrom = 44, MountainTo = 55;
        public const int EdsaFrom = 56, EdsaTo = 67, CebuFrom = 68, CebuTo = 79, BaguioFrom = 80, BaguioTo = 91, FiestaFrom = 92, FiestaTo = 103;
        public const int IntramurosFrom = 104, IntramurosTo = 115, IlocosFrom = 116, IlocosTo = 127, QuiapoFrom = 128, QuiapoTo = 139, BicolFrom = 140, BicolTo = 151, NayonFrom = 152, NayonTo = 163;
        public const int SamarLeyteFrom = 164, SamarLeyteTo = 175, DavaoFrom = 176, DavaoTo = 187;

        public static IReadOnlyList<int> ForEnvironment(EnvironmentKind k)
        {
            var l = new List<int>();
            int from, to;
            switch (k)
            {
                case EnvironmentKind.Provincial: from = ProvincialFrom; to = ProvincialTo; break;
                case EnvironmentKind.Beach: from = BeachFrom; to = BeachTo; break;
                case EnvironmentKind.Mountain: from = MountainFrom; to = MountainTo; break;
                case EnvironmentKind.Edsa: from = EdsaFrom; to = EdsaTo; break;
                case EnvironmentKind.Cebu: from = CebuFrom; to = CebuTo; break;
                case EnvironmentKind.Baguio: from = BaguioFrom; to = BaguioTo; break;
                case EnvironmentKind.Fiesta: from = FiestaFrom; to = FiestaTo; break;
                case EnvironmentKind.Intramuros: from = IntramurosFrom; to = IntramurosTo; break;
                case EnvironmentKind.Ilocos: from = IlocosFrom; to = IlocosTo; break;
                case EnvironmentKind.Quiapo: from = QuiapoFrom; to = QuiapoTo; break;
                case EnvironmentKind.Bicol: from = BicolFrom; to = BicolTo; break;
                case EnvironmentKind.Nayon: from = NayonFrom; to = NayonTo; break;
                case EnvironmentKind.SamarLeyte: from = SamarLeyteFrom; to = SamarLeyteTo; break;
                case EnvironmentKind.Davao: from = DavaoFrom; to = DavaoTo; break;
                default: from = ManilaFrom; to = ManilaTo; break;
            }
            for (int i = from; i <= to; i++) l.Add(i);
            return l;
        }
    }
}

using System;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Coin combo: coins collected in quick succession build a combo. Every
    /// <see cref="MilestoneEvery"/> coins in one combo pays a "COIN RUSH" bonus that grows
    /// with the combo, which makes chasing coin trails feel rewarding.
    /// </summary>
    public sealed class CoinCombo
    {
        public const float Window = 0.6f;     // seconds between coins to keep the combo
        public const int MilestoneEvery = 10;

        private float _sinceLast = float.MaxValue;
        public int Count { get; private set; }
        public int Best { get; private set; }

        /// <summary>Registers a coin. Returns bonus coins if a milestone was reached (else 0).</summary>
        public int Add()
        {
            Count = _sinceLast <= Window ? Count + 1 : 1;
            _sinceLast = 0;
            Best = Math.Max(Best, Count);
            return Count % MilestoneEvery == 0 ? MilestoneBonus(Count) : 0;
        }

        public static int MilestoneBonus(int combo) => 5 * (combo / MilestoneEvery);

        public void Tick(float dt)
        {
            if (_sinceLast < float.MaxValue) _sinceLast += dt;
            if (_sinceLast > Window) Count = 0;
        }

        public void Reset()
        {
            Count = 0;
            Best = 0;
            _sinceLast = float.MaxValue;
        }

        /// <summary>Pitch for the coin sound: rises a semitone per combo step, capped.</summary>
        public float Pitch => (float)Math.Pow(2, Math.Min(Count - 1, 12) / 12.0);
    }

    /// <summary>
    /// MMDA checkpoint: after reckless driving (a crash) a traffic enforcer sets up ahead.
    /// Slow down (hold BRAKE) when passing to be waved through with a small bonus;
    /// speed past and you get a ticket (coins deducted from the run).
    /// </summary>
    /// <summary>Who runs the checkpoints: the MMDA only in Metro Manila (Manila streets, EDSA).</summary>
    public enum EnforcerKind { Mmda, Police, CityTraffic, Tanod }

    public static class Enforcers
    {
        public static EnforcerKind For(EnvironmentKind env) =>
            env == EnvironmentKind.Manila || env == EnvironmentKind.Edsa ? EnforcerKind.Mmda
            : env == EnvironmentKind.Cebu || env == EnvironmentKind.Baguio || env == EnvironmentKind.Davao ? EnforcerKind.CityTraffic
            : env == EnvironmentKind.Fiesta || env == EnvironmentKind.Nayon ? EnforcerKind.Tanod // barangay tanods: the fiesta, and the barrio road (no police out there)
            : env == EnvironmentKind.Intramuros || env == EnvironmentKind.Quiapo ? EnforcerKind.Mmda // still Metro Manila
            : EnforcerKind.Police; // provincial, beach and mountain roads: police checkpoints

        public static string Checkpoint(EnforcerKind k) => k == EnforcerKind.Mmda ? "MMDA CHECKPOINT" : k == EnforcerKind.Police ? "POLICE CHECKPOINT" : k == EnforcerKind.Tanod ? "BARANGAY CHECKPOINT" : "TRAFFIC CHECKPOINT";
        public static string SignTexture(EnforcerKind k) => k == EnforcerKind.Mmda ? "mmda_sign" : k == EnforcerKind.Police ? "police_sign" : k == EnforcerKind.Tanod ? "tanod_sign" : "enforcer_sign";
    }

    public static class EnforcerRules
    {
        /// <summary>Passing speed must be at or below this fraction of the current base speed.</summary>
        public const float SlowFraction = 0.62f;
        public const float SpawnAhead = 140f;
        public const float Cooldown = 25f;      // seconds between checkpoints
        public const int PoliteBonusScore = 150;

        public static bool PassedSafely(float passingSpeed, float baseSpeed) => passingSpeed <= baseSpeed * SlowFraction + 0.01f;

        /// <summary>Fine: 15% of the coins earned this run, at least 10, never more than you have.</summary>
        public static int Fine(int runCoins) => Math.Min(runCoins, Math.Max(10, (int)Math.Round(runCoins * 0.15)));
    }

    /// <summary>Lines spoken by passengers and enforcers (Filipino / Taglish flavour).</summary>
    /// <summary>Stop barkers: who has one and how often they call.</summary>
    public static class Barkers
    {
        /// <summary>Busy city stops nearly always have a barker; quiet mountain stops rarely.</summary>
        public static float Chance(EnvironmentKind env) =>
            env == EnvironmentKind.Mountain || env == EnvironmentKind.Nayon ? 0.3f : env == EnvironmentKind.Provincial || env == EnvironmentKind.Beach ? 0.5f : 0.8f;
        /// <summary>Starts calling when the stop is this close ahead (m).</summary>
        public const float CallRange = 55f;
        public const float CallEvery = 2.4f;
        public const int MaxCalls = 3;
        /// <summary>Delay after boarding before the slap on the side and the send-off.</summary>
        public const float SendOffDelay = 0.7f;
    }

    public static class Lines
    {
        public static readonly string[] Bump = { "ARAY KO!", "DAHAN-DAHAN PO!", "KUYA, INGAT!", "ANO BA 'YAN?!", "NAKU PO!", "SAN KA NATUTONG MAGMANEHO?!", "BUHAY PA BA KAMI, KUYA?!", "ANG KAPE KO, NATAPON!", "MAY NAHULOG NA CELLPHONE!", "SUMMER RIDE BA 'TO?!", "KUYA, HINDI 'TO BUMP CAR!", "LUMIPAD ANG WIG NI ALING NENA!", "NAKAGAT KO DILA KO!" };
        public static readonly string[] Leave = { "BABABA NA AKO!", "LALAKAD NA LANG AKO!", "IBANG JEEP NA LANG!", "MAG-GRAB NA LANG AKO!", "MAS MABILIS PA AKONG MAGLAKAD!", "BAHALA KA NA, KUYA!", "MAG-TRICYCLE NA LANG AKO!" };
        public static readonly string[] Landing = { "WHOA!", "SUSMARYOSEP!", "PARANG RIDE!" };
        public static readonly string[] Hump = { "ARAY! ANG HUMP!", "KUYA, MAY HUMP!", "TUMALBOG AKO!", "ANG SAKIT NG PWET KO!", "NASAAN ANG SEATBELT NITO?!", "UMAKYAT ANG SIKMURA KO!", "KUYA, MAY ITLOG AKONG DALA!", "ANG BALAKANG KO, KUYA!", "ROLLER COASTER BA 'TO?!" };
        // Baguio hairpins and hills
        public static readonly string[] BendFast = { "DAHAN-DAHAN PO SA LIKO!", "KUYA, BABANGIN MO KAMI!", "NAHILO AKO SA LIKO!", "MUNTIK NA SA BANGIN!", "HINDI 'TO KARERA, KUYA!", "ANG KAPE KO, TUMAPON!" };
        public static readonly string[] BendSmooth = { "ANG SMOOTH MO, MANONG!", "GALING SA LIKO!", "PRO SA KENNON 'TO!", "SARAP NG BIYAHE!", "HINDI AKO NAHILO, SALAMAT!" };
        public static readonly string[] LateBrake = { "ARAY KO! BIGLANG PRENO!", "KUYA, ANG PRENO!", "NAUNTOG AKO!", "DAHAN-DAHAN SA PRENO, KUYA!" };
        public static readonly string[] Climb = { "KAYA PA BA, MANONG?", "SIGE, KAYA 'YAN!", "PAAKYAT NA NAMAN!", "BABA NA BA KAMI PARA GUMAAN?" };
        public static readonly string[] Downhill = { "ANG BILIS!", "KUYA, PRENO!", "PABABA, INGAT!", "PARANG ROLLER COASTER!" };
        public static readonly string[] Viewpoint = { "PICTURE MUNA!", "ANG GANDA NG VIEW!", "SELFIE SA MINES VIEW!", "STRAWBERRY TAYO!" };
        public static readonly string[] Fever = { "WOOO! FEVER NA!", "LAKASAN MO ANG SOUNDS!", "PASADA PA MORE!", "ANG SAYA NITO, KUYA!" };
        public static readonly string[] Smooth = { "AYOS, KUYA!", "SMOOTH!", "GALING MAG-DRIVE!", "PARANG NAKA-AIRCON SA SARAP!", "PANALO KA, KUYA!", "NAKATULOG AKO SA SARAP!", "TSUPER OF THE YEAR!", "ANG SMOOTH, PARANG BAGONG ASPALTO!", "MAY TIP KA SA'KIN, KUYA!" };
        public static readonly string[] Flood = { "BAHA! BAHA!", "BASA PAA KO!", "LUSONG NA, KUYA!", "LUBOG NA TAYO!", "MAY ISDA NA SA KALSADA!", "BANGKA NA ANG KAILANGAN NATIN!", "ANG SAPATOS KO, BAGO PA 'YAN!", "VENICE NG PILIPINAS!", "ITAAS ANG MGA PAA!" };
        public static readonly string[] Board = { "BAYAD PO!", "PAKIABOT PO!", "SAKAY PO!", "BAYAD PO, ISA LANG!", "ISANG ESTUDYANTE PO!", "BAYAD PO, GALING KANTO!", "DALAWA PO, ISANG BUO, ISANG STUDENT!", "PAKIABOT NAMAN PO, SALAMAT!", "KUYA, MAY SUKLI PA AKO HA!", "BARYA LANG PO SA UMAGA!", "ISANDAAN LANG PO, PASENSYA NA!" };

        /// <summary>Boarding line; "ISANG ___ PO!" always names a stop on the current route (no Quiapo on the beach).</summary>
        public static string BoardFor(EnvironmentKind env, GameRandom rng)
        {
            if (rng.Chance(0.5)) return Pick(Board, rng);
            var names = StopNames.ForEnvironment(env);
            string stop = StopNames.All[names[rng.Int(0, names.Count - 1)]];
            return RiderDialects.Board(stop, $"ISANG {stop} PO!");
        }
        public static readonly string[] Alight = { "PARA PO!", "SA TABI LANG PO!", "DITO NA LANG PO, SALAMAT!", "PARA PO, SA KANTO LANG!", "KUYA, SA TABI-TABI LANG!", "PARA PO SA MAY ALFAMART!", "DIYAN SA MAY PULANG GATE!", "PARA PO, LAGPAS NA AKO!", "KUYA, YUNG SUKLI KO PO!", "SA HARAP NG SIMBAHAN PO!", "PARA! ...AY, DITO NA NGA PALA!" };
        public static readonly string[] Ticket = { "HULI KA, BOSS!", "LISENSYA, KUYA!", "OVERSPEEDING YAN!", "ANONG PANGALAN MO, BOSS?", "KITA MO 'YUNG KARATULA?", "SEMINAR KA NA NAMAN, BOSS!" };
        public static readonly string[] Polite = { "INGAT PO!", "SALAMAT SA PAGSUNOD!", "GOOD JOB, DRIVER!", "GANYAN DAPAT, TSUPER!", "MODEL DRIVER KA, BOSS!", "SIGE, LARGA NA!" };

        // stuck in traffic -------------------------------------------------------------
        public static readonly string[] LateForWork = { "MALE-LATE NA AKO SA TRABAHO!", "KUYA, MAY MEETING AKO!", "PAPAGALITAN AKO NG BOSS KO!", "LATE NA NAMAN AKO!", "MAKAKALTASAN NA NAMAN AKO!", "MAY EXAM PA AKO, KUYA!", "BUNDY CLOCK KO, KUYA!", "NAKA-ON NA ANG CAMERA SA ZOOM!", "SABI KO SA BOSS NASA BAHAY NA AKO!", "TATLONG BESES NA AKONG LATE NGAYONG LINGGO!", "DI PA AKO NAKAKAPAG-ALMUSAL!" };
        public static readonly string[] GoingHome = { "GUSTO KO NANG UMUWI!", "GUTOM NA AKO, KUYA!", "NAGHIHINTAY ANG MGA ANAK KO!", "ANONG ORAS NA KAMI MAKAKAUWI?", "PAGOD NA AKO SA TRABAHO!", "LUMALAMIG NA ANG ULAM SA BAHAY!", "MAY TELESERYE PA AKONG HINAHABOL!", "SINIGANG ANG ULAM NAMIN MAMAYA!", "NAGLALABA PA AKO MAMAYA!", "SAHOD NA BUKAS, KAPIT LANG!", "TULOG NA LANG ANG PAHINGA KO!" };
        public static readonly string[] Traffic = { "GRABE ANG TRAFFIC!", "WALANG GALAWAN!", "PARKING LOT NA 'TO!", "KUYA, SINGIT KA DOON!", "LALAKARIN KO NA LANG KAYA?", "BUONG ARAW NA TAYO DITO!", "NAKA-DALAWANG KANTA NA SA RADYO, DI PA TAYO GUMAGALAW!", "TUMUBO NA BALBAS KO DITO!", "SANA MAY JEEP NA LUMILIPAD!", "MAY NAGTITINDA NA NG MANI SA GITNA!", "PWEDE NA AKONG MAG-NAP!", "BAKA SA PASKO PA TAYO MAKARATING!" };
        public static readonly string[] Edsa = { "GRABE ANG EDSA!", "EDSA NA NAMAN!", "SANA NAG-MRT NA LANG AKO!", "ISANG ORAS NA TAYO SA CUBAO!", "GUADALUPE PA LANG TAYO?!", "SI EDSA, HINDI NAGBABAGO!", "NAKA-THREE ROSARIES NA AKO DITO!", "MAY BUS LANE PERO WALANG BUS!", "NAKITA KO NA NAMAN 'YUNG BILLBOARD NA 'YAN!" };
        public static readonly string[] JamClear = { "SA WAKAS!", "LUMUWAG NA!", "BILIS NA, KUYA!", "SALAMAT, UMANDAR NA!", "HALLELUJAH! UMANDAR!", "LIPAD, KUYA!", "PARANG NANALO SA LOTTO!", "SALAMAT SA DIYOS!", "ARANGKADA NA!" };

        /// <summary>A commuter's complaint while stuck: late for work in the morning, tired and hungry going home at night.</summary>
        public static string Stuck(float hour, EnvironmentKind env, GameRandom rng)
        {
            double r = rng.Next();
            if (env == EnvironmentKind.Edsa && r < 0.22) return Pick(Edsa, rng);
            if (r < 0.62) return Pick(DayNight.GoingToWork(hour) ? LateForWork : GoingHome, rng);
            return Pick(Traffic, rng);
        }

        // the driver at the gas station
        public static readonly string[] GasPrice = { "ANG MAHAL NG GAS!", "TUMAAS NA NAMAN ANG DIESEL!", "WALA NANG KITA SA BOUNDARY!", "KAILAN BA ANG ROLLBACK?!", "PUHUNAN LANG 'TO, WALANG TUBO!", "PANG-ULAM KO NA SANA 'YAN!" };
        /// <summary>The driver after paying for gas out of the day's fares ({0} = what's left of his kita).</summary>
        public static readonly string[] PowerPrice = { "ANG MAHAL NG KURYENTE!", "TUMAAS NA NAMAN ANG SINGIL SA KURYENTE!", "BUTI NA LANG WALANG DIESEL!", "KALAHATI LANG, PERO SAKIT PA RIN!", "TIPID SA KURYENTE, BOSS!" };
        public static readonly string[] PowerKita = { "HAY, {0} NA LANG ANG KITA KO!", "NAPUNTA SA KURYENTE ANG PAMASAHE!", "PAGOD KA NA, WALA KA PANG KITA...", "PAANO NA ANG BOUNDARY NITO?!" };
        public static readonly string[] GasKita = { "HAY, {0} NA LANG ANG KITA KO!", "NAPUNTA LAHAT SA GASOLINA ANG PAMASAHE!", "PAGOD KA NA, WALA KA PANG KITA...", "PAANO NA ANG BOUNDARY NITO?!", "SA GAS LANG NAPUPUNTA ANG PINAGPAGURAN KO!" };

        // Patok jeepney: the music is too loud to hear "PARA!", so riders pull the cord to ring the bell
        public static readonly string[] PullCord = { "*HILA* DING-DING!", "*HILA* BABABA PO!", "DING! DITO LANG PO!" };

        // riders after 3 skipped stops in a row
        public static readonly string[] Panic = { "KUYA, LAMPAS NA AKO!", "SAAN MO KAMI DADALHIN?!", "PARA! PARA! PARA!", "BABABA NA KAMI!", "TULONG! AYAW HUMINTO!", "HINDI KA BA MARUNONG HUMINTO?!", "KUYA, ISESEND KO 'TO SA TIKTOK!", "DI KO NA MAHAHABOL ANG SERVICE KO!", "IPAPA-TULFO KITA!", "NAG-SIGN OF THE CROSS NA AKO!" };
        public static readonly string[] JumpOff = { "BABABA NA KAMI DITO!", "DI NA AKO MAGBABAYAD!", "BAHALA KA SA BUHAY MO!", "IREREPORT KITA SA LTFRB!", "MAG-JOGGING NA LANG AKO!", "BABALIKAN KITA SA REVIEWS!" };
        public static readonly string[] Police = { "PULL OVER! TABI!", "HOY! HUMINTO KA!", "LISENSYA MO, BOSS!", "DOKUMENTO, BOSS!", "OR CR, BOSS!", "SAAN TAYO PUPUNTA, BOSS?" };

        // ---- horn interactions
        public static readonly string[] HornTricycle = { "SIGE, TABI AKO!", "ETO NA, BOSS!", "DAHAN-DAHAN LANG!", "OO NA, OO NA!", "PATAWAD, PO!", "SINGIT LANG AKO, BOSS!", "KALMA LANG, PRE!" };
        public static readonly string[] HornBus = { "MAS MALAKI AKO, PRE!", "HINTAY KA LANG!", "MAUNA KA NA, MAY HINIHINTAY AKO!", "PRESYO NG GAS, PRE, KALMA!" };
        public static readonly string[] HornCallRider = { "SAKAY AKO! SAKAY!", "PARA! PARA! SASAKAY AKO!", "KUYA, HINTAY!", "KUYAAAA! SAKAY AKO!", "HINTAY! NADAPA LANG AKO!", "UY, KUYA, PARA!" };
        public static readonly string[] HornEnforcer = { "BAWAL BUMUSINA DITO, BOSS!", "ANONG BUSINA 'YAN?!", "TAHIMIK LANG, TSUPER!" };

        // ---- jeepney barkers ("barker" / "dispatcher") calling riders at the stops
        public static readonly string[] BarkerFill = { "ISA NA LANG, LARGA NA!", "KASYA PA SA KANAN!", "DALAWA PA SA KALIWA!", "USOG-USOG PO, KASYA PA!", "SAKAY NA, ALIS NA!", "MAY BAKANTE PA, SAKAY NA!", "KASYA PA ANG ISA, PAYAT 'YAN!", "SABIT NA LANG KUNG MAPILIT!", "PUNO NA? DI PA! TATLO PA!", "SA KANDUNGAN NA LANG, SIR!", "UPO NA, USOG KONTI!" };
        public static readonly string[] BarkerThanks = { "SIGE, LARGA!", "O, ANDAR NA!", "SALAMAT, BOSS!", "PANG-KAPE LANG, BOSS!", "INGAT, PARE!", "SA SUSUNOD ULIT, BOSS!", "PAMBILI KO NG YOSI, SALAMAT!", "SALAMAT, ARANGKADA!" };
        // Samar-Leyte: the San Juanico Bridge; Davao City: the speed gun
        public static readonly string[] BridgeOvertake = { "KUYA, BAWAL MAG-OVERTAKE SA TULAY!", "BALIK SA LANE MO, KUYA!", "INGAT SA TULAY, KUYA!" };
        public static readonly string[] BridgeDone = { "ANG GANDA NG SAN JUANICO!", "SALAMAT, KUYA! NAKATAWID NA TAYO!", "ANG HABA NG TULAY!" };
        public static readonly string[] ZoneTicket = { "KUYA, MAY SPEED GUN DITO!", "DAHAN-DAHAN, KUYA! STRIKTO DITO!", "NA-TICKETAN TULOY TAYO, KUYA!" };
        public static readonly string[] BarkerFull = { "PUNO NA 'YAN! SUSUNOD NA LANG!", "WALA NANG UPUAN, NEXT JEEP!", "PUNO NA, BOSS!", "SABIT NA LANG KUNG GUSTO!", "SA BUBONG NA LANG!", "TIIS-TIIS MUNA!" };
        public static readonly string[] BarkerSkipped = { "HOY! MAY SASAKAY DITO!", "BOSS! BAKIT DI KA HUMINTO?!", "SAYANG! MAY PASAHERO DITO!", "SAYANG ANG BARYA, BOSS!", "HOY! ANG ARTE MO NAMAN!", "SIGE, SA IBANG JEEP NA SILA!" };

        /// <summary>
        /// What a barker shouts while the jeepney approaches: a destination further down this
        /// route said twice ("CUBAO! CUBAO!"), or a hurry-up line about the seats left.
        /// </summary>
        public static string BarkerCall(EnvironmentKind env, string here, int seatsLeft, GameRandom rng)
        {
            if (seatsLeft <= 0) return Pick(BarkerFull, rng);
            if (seatsLeft == 1 && rng.Chance(0.5)) return "ISA NA LANG! ISA NA LANG!";
            if (rng.Chance(0.35)) return Pick(BarkerFill, rng);
            var names = StopNames.ForEnvironment(env);
            string dest = StopNames.All[names[rng.Int(0, names.Count - 1)]];
            for (int i = 0; i < 4 && dest == here; i++) dest = StopNames.All[names[rng.Int(0, names.Count - 1)]];
            switch (rng.Int(0, 3))
            {
                case 0: return $"{dest}! {dest}! SAKAY NA!";
                case 1: return $"O, {dest}! {dest}!";
                case 2: return $"{dest}, LARGA NA!";
                default: return $"{dest}! MAY BAKANTE PA!";
            }
        }

        private static readonly System.Collections.Generic.Dictionary<string[], int[]> Recent = new System.Collections.Generic.Dictionary<string[], int[]>();

        /// <summary>
        /// A random line from the list that isn't one of the last few picked from it (no "doubles":
        /// with 6+ lines the last 3 are skipped, with fewer the last one).
        /// </summary>
        public static string Pick(string[] lines, GameRandom rng)
        {
            if (lines == null || lines.Length == 0) return "";
            if (lines.Length == 1) return lines[0];
            int keep = lines.Length >= 6 ? 3 : 1;
            if (!Recent.TryGetValue(lines, out var recent)) { recent = new[] { -1, -1, -1 }; Recent[lines] = recent; }
            int pick = rng.Int(0, lines.Length - 1);
            for (int guard = 0; guard < 12 && Array.IndexOf(recent, pick, 0, keep) >= 0; guard++) pick = rng.Int(0, lines.Length - 1);
            for (int i = recent.Length - 1; i > 0; i--) recent[i] = recent[i - 1];
            recent[0] = pick;
            return RiderDialects.Localize(lines, lines[pick]); // Bisaya routes: often the local version (own random stream)
        }
    }
}

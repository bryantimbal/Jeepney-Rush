using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>A reminder to schedule (local notification).</summary>
    public struct PlannedNotification
    {
        public int Id;
        public string Title, Text;
        /// <summary>When it fires (PH local time).</summary>
        public DateTime At;
    }

    /// <summary>
    /// The reminders scheduled when the game goes to the background (all cancelled when it comes back):
    /// Daily Challenge ready (next morning, a different text each day), streak at risk (this evening, if
    /// today's reward is unclaimed), fleet boundary full, Simbang Gabi tonight (16–24 Dec), the barangay's
    /// last day of the week (Sunday evening), a premium route one or two ads from unlocked (tomorrow
    /// noon), Kadayawan in Davao (August mornings) and "come back" nudges 2, 4 and 7 days after the last
    /// ride (one names the player's record). Never in the quiet hours (10 PM – 8 AM: moved to 8 AM) and
    /// never two in the same hour.
    /// </summary>
    public static class NotificationPlan
    {
        public const int DailyId = 1, StreakId = 2, FleetId = 3, SimbangGabiId = 4, BarangayId = 5;
        public const int RouteAdsId = 6, KadayawanId = 7, Comeback2Id = 8, Comeback4Id = 9, Comeback7Id = 10;
        public const int MorningHour = 9, EveningHour = 19, NightHour = 18;
        /// <summary>Quiet hours: nothing fires from QuietFrom (22:00) until QuietTo (08:00).</summary>
        public const int QuietFrom = 22, QuietTo = 8;

        private static readonly string[][] DailyTexts =
        {
            new[] { "BAGONG DAILY CHALLENGE!", "Iba na ang ruta ngayon. Sino ang mangunguna? Pasada na!" },
            new[] { "MAGANDANG UMAGA, TSUPER!", "May bagong Daily Challenge. Unahan na sa leaderboard!" },
            new[] { "PUNO NA ANG TERMINAL!", "Naghihintay na ang mga pasahero. Bagong Daily Challenge na!" },
            new[] { "PASADA NA, BOSS!", "Bagong ruta, bagong hamon. Kaya mo bang maging Top 1 ngayon?" },
            new[] { "ARAW NG PASADA!", "Bagong Daily Challenge: ilang pasahero ang maisasakay mo ngayon?" },
            new[] { "BUSINA! BUSINA!", "Handa na ang jeep mo at ang bagong Daily Challenge. Tara na!" },
        };

        public sealed class State
        {
            public DateTime Now;                  // PH local
            public bool StreakClaimedToday;
            public int Streak;
            public DateTime? FleetFullAt;         // PH local; null = no fleet
            public bool EventActive;
            public bool InBarangay;
            /// <summary>Best distance (m), named in a come-back reminder; 0 = none yet.</summary>
            public float BestDistance;
            /// <summary>A premium route the player can reach and has started unlocking with ads (null = none).</summary>
            public string AlmostRoute;
            public int AlmostAdsLeft;
        }

        private static int DayIndex(DateTime day) => (int)(day.Date - new DateTime(2020, 1, 1)).TotalDays;

        /// <summary>Moves a time in the quiet hours to the next 8 AM.</summary>
        public static DateTime OutOfQuietHours(DateTime t)
        {
            if (t.Hour >= QuietFrom) return t.Date.AddDays(1).AddHours(QuietTo);
            if (t.Hour < QuietTo) return t.Date.AddHours(QuietTo);
            return t;
        }

        public static List<PlannedNotification> Plan(State s)
        {
            var list = new List<PlannedNotification>();
            var today = s.Now.Date;
            // tomorrow morning: a new Daily Challenge
            var daily = DailyTexts[DayIndex(today.AddDays(1)) % DailyTexts.Length];
            list.Add(new PlannedNotification { Id = DailyId, Title = daily[0], Text = daily[1], At = today.AddDays(1).AddHours(MorningHour) });
            // this evening: the streak is at risk (only if there's a streak worth saving)
            var evening = today.AddHours(EveningHour);
            if (!s.StreakClaimedToday && s.Streak >= 2 && s.Now < evening)
                list.Add(new PlannedNotification { Id = StreakId, Title = $"{s.Streak} ARAW NA STREAK MO!", Text = "Huwag sayangin! Kunin ang reward bago mag-hatinggabi.", At = evening });
            // the fleet's boundary is full
            if (s.FleetFullAt.HasValue && s.FleetFullAt.Value > s.Now)
                list.Add(new PlannedNotification { Id = FleetId, Title = "PUNO NA ANG BOUNDARY!", Text = "Naghihintay na ang mga driver mo. I-collect na, boss!", At = s.FleetFullAt.Value });
            // Simbang Gabi tonight
            if (s.EventActive)
                for (int d = 0; d <= 1; d++)
                {
                    var day = today.AddDays(d);
                    int night = ChristmasEvent.SimbangGabiNight(day);
                    var at = day.AddHours(NightHour);
                    if (night > 0 && at > s.Now)
                    {
                        list.Add(new PlannedNotification { Id = SimbangGabiId, Title = $"SIMBANG GABI · GABI {night}", Text = "Mag-Night Shift ngayong gabi para sa Golden Parol!", At = at });
                        break;
                    }
                }
            // Sunday evening: the barangay's last chance this week
            if (s.InBarangay)
            {
                int toSunday = ((int)DayOfWeek.Sunday - (int)s.Now.DayOfWeek + 7) % 7;
                var sunday = today.AddDays(toSunday).AddHours(NightHour + 1);
                if (sunday <= s.Now) sunday = sunday.AddDays(7);
                list.Add(new PlannedNotification { Id = BarangayId, Title = "HULING ARAW NG LINGGO!", Text = "Tulungan ang barangay mo bago mag-reset ang ranking!", At = sunday });
            }
            // a premium route almost unlocked: tomorrow at lunch
            if (!string.IsNullOrEmpty(s.AlmostRoute) && s.AlmostAdsLeft > 0 && s.AlmostAdsLeft < RoutePass.AdsNeeded)
                list.Add(new PlannedNotification
                {
                    Id = RouteAdsId,
                    Title = s.AlmostAdsLeft == 1 ? "ISANG AD NA LANG!" : $"{s.AlmostAdsLeft} ADS NA LANG!",
                    Text = $"Malapit mo nang ma-unlock ang {s.AlmostRoute}. Pasada na!",
                    At = today.AddDays(1).AddHours(12).AddMinutes(30),
                });
            // Kadayawan (August): tomorrow morning, after the Daily Challenge
            var tomorrow = today.AddDays(1);
            if (RouteRules.Kadayawan(EnvironmentKind.Davao, tomorrow))
                list.Add(new PlannedNotification { Id = KadayawanId, Title = "KADAYAWAN NA SA DAVAO!", Text = "Dumaraan ang mga parada ng prutas at bulaklak. Pasada na sa Davao City!", At = tomorrow.AddHours(MorningHour + 1).AddMinutes(30) });
            // come back: 2, 4 and 7 days after this ride (all cancelled as soon as the game is opened)
            list.Add(new PlannedNotification { Id = Comeback2Id, Title = "MISS KA NA NG MGA PASAHERO!", Text = "Walang sumasakay sa jeep mo. Tara, pasada ulit!", At = today.AddDays(2).AddHours(NightHour) });
            float km = s.BestDistance / 1000f;
            list.Add(km >= 0.1f
                ? new PlannedNotification { Id = Comeback4Id, Title = $"RECORD MO: {km:0.0} KM", Text = "Kaya mo pa 'yang lagpasan. Isang pasada lang, tsuper!", At = today.AddDays(4).AddHours(NightHour) }
                : new PlannedNotification { Id = Comeback4Id, Title = "NAGHIHINTAY ANG MANIBELA", Text = "Puno ang kanto ng pasahero. Ikaw na lang ang kulang!", At = today.AddDays(4).AddHours(NightHour) });
            list.Add(new PlannedNotification { Id = Comeback7Id, Title = "BALIK-PASADA NA!", Text = "Isang linggo ka nang wala. Marami nang naghihintay sa terminal!", At = today.AddDays(7).AddHours(12).AddMinutes(30) });
            // nothing in the quiet hours, nothing already past
            for (int i = 0; i < list.Count; i++) { var n = list[i]; n.At = OutOfQuietHours(n.At); list[i] = n; }
            list.RemoveAll(n => n.At <= s.Now);
            // never two in the same hour (the earlier one wins)
            list.Sort((a, b) => a.At.CompareTo(b.At));
            for (int i = list.Count - 1; i > 0; i--) if ((list[i].At - list[i - 1].At).TotalMinutes < 60) list.RemoveAt(i);
            return list;
        }
    }
}

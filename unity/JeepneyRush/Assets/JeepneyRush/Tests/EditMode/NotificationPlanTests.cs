using System;
using System.Linq;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class NotificationPlanTests
    {
        [Test]
        public void FewAndUseful()
        {
            var s = new NotificationPlan.State { Now = new DateTime(2026, 12, 18, 14, 0, 0), Streak = 5, StreakClaimedToday = false, FleetFullAt = new DateTime(2026, 12, 18, 21, 30, 0), EventActive = true, InBarangay = true };
            var p = NotificationPlan.Plan(s);
            Assert.IsTrue(p.Any(n => n.Id == NotificationPlan.DailyId && n.At == new DateTime(2026, 12, 19, 9, 0, 0)));
            Assert.IsTrue(p.Any(n => n.Id == NotificationPlan.StreakId && n.At.Hour == 19));
            Assert.IsTrue(p.Any(n => n.Id == NotificationPlan.FleetId));
            Assert.IsTrue(p.Any(n => n.Id == NotificationPlan.SimbangGabiId && n.Text.Contains("Golden Parol")));
            Assert.IsTrue(p.Any(n => n.Id == NotificationPlan.BarangayId && n.At.DayOfWeek == DayOfWeek.Sunday));
            for (int i = 1; i < p.Count; i++) Assert.GreaterOrEqual((p[i].At - p[i - 1].At).TotalMinutes, 60, "spaced out");
        }

        [Test]
        public void NothingNeedlessly()
        {
            var s = new NotificationPlan.State { Now = new DateTime(2026, 11, 10, 22, 0, 0), Streak = 1, StreakClaimedToday = false };
            var p = NotificationPlan.Plan(s);
            CollectionAssert.AreEquivalent(new[] { NotificationPlan.DailyId, NotificationPlan.Comeback2Id, NotificationPlan.Comeback4Id, NotificationPlan.Comeback7Id },
                p.Select(n => n.Id).ToArray(), "only tomorrow's daily challenge and the come-back nudges");
        }

        [Test]
        public void ComeBackNudgesNameTheRecordAndRespectQuietHours()
        {
            var now = new DateTime(2026, 11, 10, 21, 0, 0);
            var p = NotificationPlan.Plan(new NotificationPlan.State { Now = now, BestDistance = 3240f, FleetFullAt = now.AddHours(2) });
            var four = p.Single(n => n.Id == NotificationPlan.Comeback4Id);
            StringAssert.Contains("3.2 KM", four.Title);
            Assert.AreEqual(now.Date.AddDays(4), four.At.Date);
            Assert.AreEqual(now.Date.AddDays(2), p.Single(n => n.Id == NotificationPlan.Comeback2Id).At.Date);
            Assert.AreEqual(now.Date.AddDays(7), p.Single(n => n.Id == NotificationPlan.Comeback7Id).At.Date);
            foreach (var n in p)
            {
                Assert.That(n.At.Hour >= NotificationPlan.QuietTo && n.At.Hour < NotificationPlan.QuietFrom, $"{n.Title} at {n.At} is in the quiet hours");
                Assert.Greater(n.At, now);
            }
            // the fleet filled at 23:00: told at 8 AM, not in the night
            Assert.AreEqual(now.Date.AddDays(1).AddHours(8), p.Single(n => n.Id == NotificationPlan.FleetId).At);
        }

        [Test]
        public void DailyTextChangesFromDayToDay()
        {
            var titles = Enumerable.Range(0, 6).Select(d => NotificationPlan.Plan(new NotificationPlan.State { Now = new DateTime(2026, 11, 1, 12, 0, 0).AddDays(d) })
                .Single(n => n.Id == NotificationPlan.DailyId).Title).ToList();
            Assert.Greater(titles.Distinct().Count(), 4, "the morning reminder doesn't read the same every day");
            for (int i = 1; i < titles.Count; i++) Assert.AreNotEqual(titles[i - 1], titles[i]);
        }

        [Test]
        public void PremiumRouteAlmostUnlockedAndKadayawan()
        {
            var aug = new NotificationPlan.State { Now = new DateTime(2026, 8, 10, 15, 0, 0), AlmostRoute = "Davao City", AlmostAdsLeft = 1 };
            var p = NotificationPlan.Plan(aug);
            var ads = p.Single(n => n.Id == NotificationPlan.RouteAdsId);
            StringAssert.Contains("Davao City", ads.Text);
            StringAssert.Contains("ISANG AD", ads.Title);
            Assert.IsTrue(p.Any(n => n.Id == NotificationPlan.KadayawanId), "August: Kadayawan in Davao");
            var nov = NotificationPlan.Plan(new NotificationPlan.State { Now = new DateTime(2026, 11, 10, 15, 0, 0), AlmostRoute = "Davao City", AlmostAdsLeft = 0 });
            Assert.IsFalse(nov.Any(n => n.Id == NotificationPlan.KadayawanId || n.Id == NotificationPlan.RouteAdsId), "no festival out of August, no ad nudge once unlocked");
        }

        [Test]
        public void IdsAreUnique()
        {
            var now = new DateTime(2026, 12, 18, 14, 0, 0);
            var p = NotificationPlan.Plan(new NotificationPlan.State { Now = now, Streak = 5, FleetFullAt = now.AddHours(3), EventActive = true, InBarangay = true, AlmostRoute = "Bicol", AlmostAdsLeft = 2, BestDistance = 900 });
            Assert.AreEqual(p.Count, p.Select(n => n.Id).Distinct().Count());
            for (int i = 1; i < p.Count; i++) Assert.GreaterOrEqual((p[i].At - p[i - 1].At).TotalMinutes, 60, "spaced out");
        }
    }
}

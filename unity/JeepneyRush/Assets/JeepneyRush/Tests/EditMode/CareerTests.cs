using System.Collections.Generic;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class CareerTests
    {
        private static RunSummary Run(CareerShift s, float dist, int coins, int goalValue = 0)
        {
            var r = new RunSummary { Career = s.Id, Environment = s.Env, Distance = dist, Coins = coins, Fares = coins, Score = 100 };
            switch (s.Goal)
            {
                case ShiftGoal.Deliveries: r.Deliveries = goalValue; r.Passengers = goalValue; break;
                case ShiftGoal.MaxHits: r.Hits = goalValue; break;
                case ShiftGoal.NearMisses: r.NearMisses = goalValue; break;
                case ShiftGoal.Overtakes: r.Overtakes = goalValue; break;
                case ShiftGoal.Streak: r.BestStreak = goalValue; break;
                case ShiftGoal.CleanDistance: r.CleanDistance = goalValue; break;
                case ShiftGoal.Passengers: r.Passengers = goalValue; break;
                default: r.SmoothHumps = goalValue; break;
            }
            return r;
        }

        private const int LegacyShifts = 20;

        [Test]
        public void LaterShiftsUnlockByLicenseAlone()
        {
            var masks = new int[Career.Shifts.Length];
            for (int i = LegacyShifts; i < Career.Shifts.Length; i++)
            {
                int stars = Career.Licenses[Career.Shifts[i].Chapter].StarsNeeded;
                // give exactly the license's stars on other shifts: the new shift must open with no star on idx i-1
                var m = new int[Career.Shifts.Length];
                int left = stars;
                for (int k = 0; k < LegacyShifts && left > 0; k++) { m[k] = 7; left -= 3; }
                Assert.IsTrue(Career.IsUnlocked(i, m) || Career.RankFor(Career.TotalStars(m)) < Career.Shifts[i].Chapter, Career.Shifts[i].Id);
            }
        }

        [Test]
        public void ShiftsAreWellFormed()
        {
            var ids = new HashSet<string>();
            int prevChapter = 0, maxChapter = 0;
            for (int i = 0; i < Career.Shifts.Length; i++)
            {
                var s = Career.Shifts[i];
                Assert.IsTrue(ids.Add(s.Id), "unique id " + s.Id);
                Assert.That(s.Id.Length, Is.LessThanOrEqualTo(16));
                // the first 20 shifts go chapter by chapter; shifts added later sit at the end (indexes never
                // move) and each opens with its license alone (its chapter differs from the shift before it)
                if (i < LegacyShifts) Assert.That(s.Chapter, Is.InRange(prevChapter, prevChapter + 1), "chapters in order");
                else Assert.AreNotEqual(Career.Shifts[i - 1].Chapter, s.Chapter, s.Id + ": a later shift must not chain onto the one before it");
                Assert.That(s.Chapter, Is.InRange(0, Career.Licenses.Length - 1));
                prevChapter = s.Chapter;
                maxChapter = System.Math.Max(maxChapter, s.Chapter);
                Assert.Greater(s.Length, 0);
                Assert.Greater(s.Boundary, 0);
                // the boundary must be collectable on that distance (the server clamps coins to this bound)
                Assert.Less(s.Boundary, RunBounds.MaxCoins(s.Length, 0), s.Id);
            }
            Assert.AreEqual(Career.Licenses.Length - 1, maxChapter, "one chapter per license");
            for (int i = 1; i < Career.Licenses.Length; i++)
            {
                Assert.Greater(Career.Licenses[i].StarsNeeded, Career.Licenses[i - 1].StarsNeeded);
                // stars of the chapters before must be enough to unlock it
                int before = 0;
                foreach (var s in Career.Shifts) if (s.Chapter < i) before += 3;
                Assert.LessOrEqual(Career.Licenses[i].StarsNeeded, before, Career.Licenses[i].Name);
            }
        }

        [Test]
        public void ShiftEndsAreStopsOnTheirOwnRoute()
        {
            foreach (var s in Career.Shifts)
            {
                var names = new List<string>();
                foreach (int k in StopNames.ForEnvironment(s.Env)) names.Add(StopNames.All[k]);
                CollectionAssert.Contains(names, s.From, $"{s.Id}: {s.From} is not a stop on {s.Env}");
                CollectionAssert.Contains(names, s.To, $"{s.Id}: {s.To} is not a stop on {s.Env}");
                Assert.AreNotEqual(s.From, s.To, s.Id);
            }
        }

        [Test]
        public void StopListsHaveNoDuplicatesWithinARoute()
        {
            foreach (EnvironmentKind env in System.Enum.GetValues(typeof(EnvironmentKind)))
            {
                var seen = new HashSet<string>();
                foreach (int k in StopNames.ForEnvironment(env)) Assert.IsTrue(seen.Add(StopNames.All[k]), $"{env}: {StopNames.All[k]} twice");
                Assert.GreaterOrEqual(seen.Count, 12, $"{env} has too few stops");
            }
        }

        [Test]
        public void StarsNeedTheTerminal()
        {
            var s = Career.Shifts[0];
            Assert.AreEqual(0, Career.Evaluate(s, Run(s, s.Length - 10, 9999, 99)), "crashed before the terminal");
            Assert.AreEqual(1, Career.Evaluate(s, Run(s, s.Length, 0, 0)));
            Assert.AreEqual(3, Career.Evaluate(s, Run(s, s.Length, s.Boundary, 0)));
            Assert.AreEqual(7, Career.Evaluate(s, Run(s, s.Length, s.Boundary, s.Target)));
            var wrongRoute = Run(s, s.Length, s.Boundary, s.Target);
            wrongRoute.Environment = s.Env == EnvironmentKind.Manila ? EnvironmentKind.Beach : EnvironmentKind.Manila;
            Assert.AreEqual(0, Career.Evaluate(s, wrongRoute));
        }

        [Test]
        public void MaxHitsGoalIsAnUpperBound()
        {
            var s = Career.Get("c1s2");
            Assert.AreEqual(ShiftGoal.MaxHits, s.Goal);
            Assert.AreEqual(7, Career.Evaluate(s, Run(s, s.Length, s.Boundary, s.Target)));
            Assert.AreEqual(3, Career.Evaluate(s, Run(s, s.Length, s.Boundary, s.Target + 1)));
        }

        [Test]
        public void UnlockOrderAndLicenses()
        {
            var d = SaveValidation.Sanitize(new SaveData());
            Assert.IsTrue(Career.IsUnlocked(0, d.careerMasks));
            Assert.IsFalse(Career.IsUnlocked(1, d.careerMasks), "needs a star on the shift before");
            Assert.IsFalse(Career.IsUnlocked(4, d.careerMasks), "next chapter needs the license");
            var s0 = Career.Shifts[0];
            var res = Career.Apply(d, Run(s0, s0.Length, 0));
            Assert.AreEqual(1, res.Stars);
            Assert.AreEqual(Career.StarReward(0), res.StarCoins);
            Assert.IsTrue(Career.IsUnlocked(1, d.careerMasks));
            // replaying with the same result pays nothing more
            int coins = d.coins;
            res = Career.Apply(d, Run(s0, s0.Length, 0));
            Assert.AreEqual(0, res.NewMask);
            Assert.AreEqual(coins, d.coins);
            // three stars on the first two shifts = 6 stars = non-pro license
            res = Career.Apply(d, Run(s0, s0.Length, s0.Boundary, s0.Target));
            Assert.AreEqual(6, res.NewMask, "only the two new stars");
            var s1 = Career.Shifts[1];
            res = Career.Apply(d, Run(s1, s1.Length, s1.Boundary, s1.Target));
            Assert.AreEqual(1, res.NewRank);
            Assert.AreEqual(Career.Licenses[1].RewardCoins, res.RankCoins);
            Assert.AreEqual(Career.Licenses[1].RewardGems, d.gems);
            Assert.AreEqual(1, d.careerRank);
            Assert.IsTrue(Career.IsUnlocked(4, d.careerMasks), "chapter 2 opens with the license");
        }

        [Test]
        public void LockedShiftRecordsNothing()
        {
            var d = SaveValidation.Sanitize(new SaveData());
            var s = Career.Shifts[5];
            var res = Career.Apply(d, Run(s, s.Length, s.Boundary, s.Target));
            Assert.AreEqual(0, res.Mask);
            Assert.AreEqual(0, d.coins);
        }

        [Test]
        public void FreeRideIsNotCareer()
        {
            var d = SaveValidation.Sanitize(new SaveData());
            var rewards = Progress.Apply(d, new RunSummary { Distance = 500, Coins = 10 });
            Assert.IsNull(rewards.Career);
        }

        [Test]
        public void ReportCarriesTheShift()
        {
            var s = Career.Shifts[0];
            var rep = RunReport.From(Run(s, s.Length, 10), 60, 1, false, 0, "pilipinas");
            Assert.AreEqual("c1s1", rep.career);
            Assert.AreEqual("", RunReport.From(new RunSummary(), 60, 1, false, 0, "pilipinas").career);
        }

        [Test]
        public void BoundaryComesFromFaresNotRoadCoins()
        {
            var s = Career.Shifts[0];
            var r = Run(s, s.Length, 0);
            r.Coins = 500; r.Fares = 0; // all road coins
            Assert.AreEqual(1, Career.Evaluate(s, r), "no boundary star from road coins");
            r.Fares = s.Boundary; r.Coins = 500 + s.Boundary;
            Assert.AreEqual(3, Career.Evaluate(s, r));
        }

        [Test]
        public void OperatorGetsTheBoundaryAfterDieselNoDebt()
        {
            Assert.AreEqual(25, Career.BoundaryPaid(25, 100, 30, 500));
            Assert.AreEqual(10, Career.BoundaryPaid(25, 40, 30, 500), "only what's left after diesel");
            Assert.AreEqual(0, Career.BoundaryPaid(25, 20, 30, 500), "gas ate the fares: nothing left");
            Assert.AreEqual(5, Career.BoundaryPaid(25, 100, 0, 5), "never more than the run's coins");
            var d = SaveValidation.Sanitize(new SaveData());
            var sh = Career.Shifts[0];
            var run = Run(sh, sh.Length, 0);
            run.Coins = 200; run.Fares = 60; run.Gas = 20;
            Progress.Apply(d, run);
            var res = Career.Apply(SaveValidation.Sanitize(new SaveData { coins = 200 }), run);
            Assert.AreEqual(sh.Boundary, res.BoundaryPaid);
            Assert.AreEqual(60 - 20 - sh.Boundary, res.TakeHome);
        }
    }
}

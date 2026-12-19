using System.Collections.Generic;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class HomeScreenTests
    {
        [Test]
        public void MoodFollowsPhilippineTime()
        {
            Assert.AreEqual(HomeScreen.Mood.Morning, HomeScreen.MoodAt(7));
            Assert.AreEqual(HomeScreen.Mood.Day, HomeScreen.MoodAt(12));
            Assert.AreEqual(HomeScreen.Mood.GoldenHour, HomeScreen.MoodAt(17));
            Assert.AreEqual(HomeScreen.Mood.Night, HomeScreen.MoodAt(21));
            Assert.AreEqual(HomeScreen.Mood.Night, HomeScreen.MoodAt(2));
            Assert.AreEqual(HomeScreen.Mood.Night, HomeScreen.MoodAt(-3), "wraps");
            StringAssert.Contains("UMAGA", HomeScreen.Greeting(8));
            StringAssert.Contains("HAPON", HomeScreen.Greeting(15));
            StringAssert.Contains("GABI", HomeScreen.Greeting(22));
        }

        [Test]
        public void EveryRouteHasASignboardAndABarker()
        {
            foreach (var env in Environments.All)
            {
                var (a, b) = HomeScreen.Ends(env.Kind);
                Assert.IsNotEmpty(a); Assert.IsNotEmpty(b); Assert.AreNotEqual(a, b);
                StringAssert.Contains(" · ", HomeScreen.Signboard(env.Kind));
                for (int i = -1; i < 6; i++) Assert.IsNotEmpty(HomeScreen.Barker(env.Kind, 18, i));
            }
            StringAssert.StartsWith("Quiapo! Quiapo!", HomeScreen.Barker(EnvironmentKind.Manila, 10, 0));
            StringAssert.Contains("IT Park", HomeScreen.Barker(EnvironmentKind.Cebu, 10, 1));
        }

        [Test]
        public void NewsAndPicker()
        {
            var news = HomeScreen.News(EnvironmentKind.Edsa, 5, 1234, true, true);
            Assert.IsTrue(news[0].Contains("EDSA"));
            Assert.IsTrue(news.Exists(s => s.Contains("5 ARAW")));
            Assert.IsTrue(news.Exists(s => s.Contains("PAROL")));
            Assert.Greater(HomeScreen.News(EnvironmentKind.Manila, 0, 0, false, false).Count, 2);
            var owned = new List<string> { "a", "b", "c" };
            Assert.AreEqual("b", HomeScreen.Cycle(owned, "a", 1));
            Assert.AreEqual("c", HomeScreen.Cycle(owned, "a", -1));
            Assert.AreEqual("a", HomeScreen.Cycle(owned, "zzz", 1), "unknown: first owned");
            Assert.AreEqual("a", HomeScreen.Cycle(new List<string> { "a" }, "a", 1));
        }
    }
}

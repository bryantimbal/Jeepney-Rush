using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class DevUnlockTests
    {
        [TearDown] public void Off() => DevUnlock.All = false;

        [Test]
        public void DevelopmentBuildsOpenEveryRouteAndJeepneyWithoutTouchingTheSave()
        {
            var d = new SaveData();
            SaveValidation.Sanitize(d);
            int ownedBefore = d.ownedJeepneys.Count;
            Assert.IsFalse(RoutePass.Playable(d, EnvironmentKind.Davao), "release: locked");
            Assert.IsFalse(d.Owns("ebus"));

            DevUnlock.All = true;
            foreach (var e in Environments.All) Assert.IsTrue(RoutePass.Playable(d, e.Kind), e.Name);
            foreach (var j in JeepneyCatalog.All)
            {
                Assert.IsTrue(d.Owns(j.Id), j.Id);
                Assert.IsTrue(JeepneyPass.Unlocked(d, j), j.Id);
            }
            Assert.IsFalse(d.Owns("no_such_jeepney"));
            // choosing a locked route / jeepney survives the save check while the switch is on
            d.selectedEnvironment = (int)EnvironmentKind.Davao;
            d.selectedJeepney = "ebus";
            SaveValidation.Sanitize(d);
            Assert.AreEqual((int)EnvironmentKind.Davao, d.selectedEnvironment);
            Assert.AreEqual("ebus", d.selectedJeepney);
            Assert.AreEqual(ownedBefore, d.ownedJeepneys.Count, "nothing is added to the owned list");
            Assert.IsFalse(Environments.IsUnlocked(EnvironmentKind.Davao, d.bestDistance), "real progress (achievements, unlock banners) unchanged");

            // a release build falls back to the real progress
            DevUnlock.All = false;
            SaveValidation.Sanitize(d);
            Assert.AreEqual(JeepneyCatalog.DefaultId, d.selectedJeepney);
            Assert.AreNotEqual((int)EnvironmentKind.Davao, d.selectedEnvironment);
        }
    }
}

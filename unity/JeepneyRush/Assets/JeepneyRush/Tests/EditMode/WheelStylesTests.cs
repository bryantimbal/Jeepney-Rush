using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class WheelStylesTests
    {
        [Test]
        public void ClassicIsTheDefaultAndKeepsTheOriginalWheel()
        {
            var d = new SaveData();
            SaveValidation.Sanitize(d);
            Assert.AreEqual(WheelStyles.Classic, d.wheelStyle, "existing players keep the wheel they know");
            foreach (int turn in new[] { -1, 0, 1 }) Assert.AreEqual("ui_wheel", WheelStyles.Texture(WheelStyles.Classic, turn));
        }

        [Test]
        public void NewStylesLightTheLampOnTheSideYouTurn()
        {
            Assert.AreEqual(0, WheelStyles.Turn(0f));
            Assert.AreEqual(0, WheelStyles.Turn(WheelStyles.LampAngle - 0.1f));
            Assert.AreEqual(-1, WheelStyles.Turn(-30f));
            Assert.AreEqual(1, WheelStyles.Turn(30f));
            Assert.AreEqual("ui_wheel_pods", WheelStyles.Texture(WheelStyles.Pods, 0));
            Assert.AreEqual("ui_wheel_pods_l", WheelStyles.Texture(WheelStyles.Pods, -1));
            Assert.AreEqual("ui_wheel_jeepney_r", WheelStyles.Texture(WheelStyles.Jeepney, 1));
            Assert.AreEqual("ui_wheel_sport_l", WheelStyles.Texture(WheelStyles.Sport, -1));
            Assert.AreEqual(WheelStyles.Count, WheelStyles.Names.Length);
        }

        [Test]
        public void BadSavedValuesFallBackToClassic()
        {
            var d = new SaveData { wheelStyle = 9 };
            SaveValidation.Sanitize(d);
            Assert.AreEqual(WheelStyles.Classic, d.wheelStyle);
            d.wheelStyle = -2;
            SaveValidation.Sanitize(d);
            Assert.AreEqual(WheelStyles.Classic, d.wheelStyle);
            Assert.AreEqual("ui_wheel", WheelStyles.Texture(42, 1));
        }

        [Test]
        public void EveryStyleTextureExists()
        {
            // walk up from the test folder to the folder that holds Assets/JeepneyRush/Resources/Textures
            string dir = null;
            for (var at = new System.IO.DirectoryInfo(TestContext.CurrentContext.TestDirectory); at != null && dir == null; at = at.Parent)
                foreach (var c in new[] { System.IO.Path.Combine(at.FullName, "Assets", "JeepneyRush", "Resources", "Textures"),
                                          System.IO.Path.Combine(at.FullName, "unity", "JeepneyRush", "Assets", "JeepneyRush", "Resources", "Textures") })
                    if (System.IO.Directory.Exists(c)) { dir = c; break; }
            if (dir == null) Assert.Ignore("texture folder not reachable from this test host");
            for (int s = 0; s < WheelStyles.Count; s++)
                foreach (int turn in new[] { -1, 0, 1 })
                    FileAssert.Exists(System.IO.Path.Combine(dir, WheelStyles.Texture(s, turn) + ".png"));
        }
    }
}

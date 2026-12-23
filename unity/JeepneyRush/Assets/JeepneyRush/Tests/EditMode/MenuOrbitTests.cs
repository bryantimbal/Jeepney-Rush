using System;
using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>The home-screen camera keeps the whole jeepney on screen on narrow portrait phones.</summary>
    public class MenuOrbitTests
    {
        // vertical FOV 60°, tall phones (9:19.5 ≈ 0.46) and a classic 9:16 (0.5625)
        [TestCase(0.46f)] [TestCase(0.5625f)]
        public void WholeJeepneyFitsAcrossTheScreenAtEveryOrbitAngle(float aspect)
        {
            for (float t = 0; t < 30f; t += 0.1f)
            {
                float a = (float)Math.Sin(t * 0.25f) * 0.75f + 0.55f; // the same swing as CameraController.Orbit
                float r = ScreenLayout.MenuOrbitRadius(60f, aspect, a);
                double tanH = Math.Tan(Math.PI / 6) * aspect;
                double s = Math.Abs(Math.Sin(a)), c = Math.Abs(Math.Cos(a));
                double across = ScreenLayout.MenuJeepHalfLength * s + ScreenLayout.MenuJeepHalfWidth * c;
                double nearest = r - (ScreenLayout.MenuJeepHalfLength * c + ScreenLayout.MenuJeepHalfWidth * s);
                Assert.LessOrEqual(across / nearest, tanH * 1.0001, $"angle {a:0.00}: the jeepney runs off the screen edge (r = {r:0.0})");
            }
        }

        [Test]
        public void LandscapeKeepsTheClassicCloseShot()
        {
            Assert.AreEqual(ScreenLayout.MenuOrbitMinRadius, ScreenLayout.MenuOrbitRadius(40f, 2.1f, 1.2f), 1e-4);
        }

        [Test]
        public void NeverFliesFurtherThanTheCap()
        {
            Assert.LessOrEqual(ScreenLayout.MenuOrbitRadius(45f, 0.3f, 1.57f), ScreenLayout.MenuOrbitMaxRadius);
        }
    }
}

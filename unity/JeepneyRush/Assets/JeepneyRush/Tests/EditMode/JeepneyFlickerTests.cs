using System.Linq;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>
    /// Faces of different colours lying on the same plane flicker on a phone (z-fighting) as the
    /// camera moves. The jeepney's nose is seen up close in the terminal intro, the talyer and on
    /// every oncoming rival, so it must have none.
    /// </summary>
    public class JeepneyFlickerTests
    {
        [Test]
        public void JeepneyFrontsHaveNoFacesFightingForTheSameSpot()
        {
            var bad = ModelCatalog.Preview()
                .Where(x => x.Item1.StartsWith("livery_") || x.Item1.StartsWith("custom_") || x.Item1.StartsWith("cockpit"))
                .SelectMany(x => ZFight.Find(x.Item2, 0.0015f)
                    .Where(h => h.Gap < 0.0015f && h.At.Z > 1.1f && h.At.Y > 0.3f)
                    .Select(h => x.Item1 + " " + h))
                .ToList();
            Assert.IsEmpty(bad, string.Join("\n", bad.Take(20)));
        }

        [Test]
        public void TheDetectorFindsTwoBoxesOnTheSamePlane()
        {
            var b = new MeshBuilder();
            b.Box("glow", "#FFFFFF", 0.5f, 0.1f, 0.04f, 0.68f, 1f, 3f);
            b.Box("glow", "#FFB000", 0.14f, 0.1f, 0.04f, 0.92f, 1f, 3f);   // overlaps the first, same depth: the old modern headlight
            Assert.IsNotEmpty(ZFight.Find(b.Data));
            var c = new MeshBuilder();
            c.Box("glow", "#FFFFFF", 0.42f, 0.085f, 0.05f, 0.62f, 1f, 3f);
            c.Box("glow", "#FFB000", 0.13f, 0.085f, 0.05f, 0.915f, 1f, 3f); // side by side: fine
            Assert.IsEmpty(ZFight.Find(c.Data));
        }
    }
}

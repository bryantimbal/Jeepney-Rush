using JeepneyRush.Logic;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class RadioTests
    {
        [Test]
        public void StationsAndLines()
        {
            Assert.AreEqual(0, Radio.Next(Radio.Stations - 1), "cycles back to the route's music");
            var rng = new GameRandom(4);
            Assert.IsNull(Radio.Line(0, EnvironmentKind.Manila, 12, false, 0, rng), "the route's music has no DJ");
            for (int st = 1; st < Radio.Stations; st++)
            {
                if (Radio.Silent(st)) Assert.IsNull(Radio.Line(st, EnvironmentKind.Edsa, 8, true, 0.7f, rng), "own music: no DJ");
                else Assert.IsNotEmpty(Radio.Line(st, EnvironmentKind.Edsa, 8, true, 0.7f, rng));
            }
            string t = Radio.Traffic(EnvironmentKind.Edsa, 8, true, 0.8f, rng);
            StringAssert.Contains("EDSA", t);
            StringAssert.Contains("mabigat", t);
            StringAssert.Contains("ulan", t);
        }

        [Test]
        public void FolkStationAndOwnMusic()
        {
            Assert.AreEqual(Radio.Stations, Radio.Names.Length);
            Assert.IsTrue(Radio.Silent(Radio.OwnMusic));
            Assert.IsFalse(Radio.Silent(Radio.Folk));
            Assert.IsFalse(Radio.Silent(0));
            Assert.GreaterOrEqual(Radio.FolkTracks.Length, 2);
            foreach (var t in Radio.FolkTracks)
            {
                StringAssert.StartsWith("folk_", t.Resource);
                StringAssert.Contains("Traditional", Radio.NowPlaying(t), "every remix credits the traditional song");
            }
            Assert.AreEqual(1, Radio.NextTrack(0, 2));
            Assert.AreEqual(0, Radio.NextTrack(1, 2), "the playlist wraps");
            Assert.AreEqual(0, Radio.NextTrack(5, 0), "no tracks: stays at 0");
        }

        [Test]
        public void TracksRender()
        {
            Assert.Greater(Logic.Audio.MusicComposer.RenderOpm().Length, 1000);
            Assert.Greater(Logic.Audio.MusicComposer.RenderJams().Length, 1000);
            Assert.Greater(Logic.Audio.MusicComposer.RenderNewsBed().Length, 1000);
        }
    }
}

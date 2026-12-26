using System.Collections.Generic;
using System.IO;
using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    /// <summary>Talyer LIVERY slot, the operator name / plate lettering, windshield wiping and discoverability.</summary>
    public class LiveryTests
    {
        // ------------------------------------------------------------------ custom text
        [Test]
        public void NamesAreCleanedToWhatTheLetteringCanPaint()
        {
            Assert.AreEqual("MANG KANOR", CustomText.CleanName("  mang   kanor 🚌 "));
            Assert.AreEqual("PENA & SONS", CustomText.CleanName("Peña & Sons"));
            Assert.AreEqual("ALING NENA'S", CustomText.CleanName("Aling Nena’s"));
            Assert.AreEqual(CustomText.NameMax, CustomText.CleanName("ABCDEFGHIJKLMNOPQRSTUVWXYZ").Length);
            Assert.AreEqual("", CustomText.CleanName(null));
            Assert.AreEqual("ABC 1234", CustomText.CleanPlate("abc-1234"));
            Assert.AreEqual(CustomText.PlateMax, CustomText.CleanPlate("ABCDEFGHIJK").Length);
            foreach (char c in CustomText.CleanName("AZ09 -.&'!" + "QWERTYUIOP")) Assert.IsTrue(StrokeFont.CanDraw(c), "drawable " + c);
            for (char c = 'A'; c <= 'Z'; c++) Assert.IsTrue(StrokeFont.CanDraw(c), "drawable " + c);
            for (char c = '0'; c <= '9'; c++) Assert.IsTrue(StrokeFont.CanDraw(c), "drawable " + c);
            foreach (char c in CustomText.NamePunctuation) Assert.IsTrue(StrokeFont.CanDraw(c), "drawable " + c);
        }

        [Test]
        public void RudeWordsAreRefusedButOrdinaryNamesPass()
        {
            foreach (var bad in new[] { "PUTANG INA", "tang ina mo", "P.U.T.A", "GAGO KA", "F U C K", "SH1T HAPPENS", "BOBO" })
                Assert.AreEqual("", CustomText.CleanName(bad), bad);
            foreach (var ok in new[] { "BOBOY EXPRESS", "HANCOCK TRANS", "ESSEX", "MITSUBISHI TRANS", "SAN PEDRO", "DIVISORIA", "KANTO BOYS", "PUTAT" })
                Assert.AreNotEqual("", CustomText.CleanName(ok), ok);
        }

        // ------------------------------------------------------------------ livery slot
        [Test]
        public void LiverySlotHasStockCoinAndEarnedDesigns()
        {
            var items = Customization.ForSlot(CustomSlot.Livery);
            int coin = 0, earned = 0;
            foreach (var c in items)
            {
                if (c.IsStock) { Assert.IsNull(c.Texture); continue; }
                Assert.IsNotNull(c.Texture, c.Id);
#if !UNITY_5_3_OR_NEWER
                var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
                while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "unity", "JeepneyRush"))) dir = dir.Parent;
                if (dir != null)
                    Assert.IsTrue(File.Exists(Path.Combine(dir.FullName, "unity", "JeepneyRush", "Assets", "JeepneyRush", "Resources", "Textures", c.Texture + ".png")), "texture for " + c.Id);
#endif
                if (c.Earned) earned++; else { coin++; Assert.That(c.Price, Is.InRange(300, 2000), c.Id); }
            }
            Assert.GreaterOrEqual(coin, 6);
            Assert.GreaterOrEqual(earned, 1);
        }

        [Test]
        public void LiveryReplacesTheSideArtOnly()
        {
            var stock = JeepneyCatalog.Get("pilipinas");
            var look = new JeepneyLook { jeepney = "pilipinas", livery = "liv_kabayo" };
            var l = Customization.Apply(stock, look);
            Assert.AreEqual("liv_kabayo", l.SideTexture);
            Assert.AreEqual(stock.RearTexture, l.RearTexture);
            Assert.AreEqual("jeepney_side_pilipinas", stock.SideTexture, "catalog entry untouched");
            var mesh = JeepneyBuilder.Build(l);
            CollectionAssert.Contains(mesh.SubmeshKeys, "tex:liv_kabayo");
            CollectionAssert.DoesNotContain(mesh.SubmeshKeys, "tex:jeepney_side_pilipinas");
        }

        [Test]
        public void ModelKeyFollowsLiveryAndText()
        {
            var a = new JeepneyLook();
            Assert.IsTrue(a.IsStockModel);
            var b = a.Copy(); b.livery = "liv_apoy";
            var c = a.Copy(); c.name = "KANOR";
            var d = a.Copy(); d.plate = "ABC 123";
            Assert.IsFalse(b.IsStockModel); Assert.IsFalse(c.IsStockModel); Assert.IsFalse(d.IsStockModel);
            Assert.AreNotEqual(b.ModelKey, c.ModelKey);
            Assert.AreNotEqual(c.ModelKey, d.ModelKey);
            var rude = a.Copy(); rude.name = "PUTANG INA";
            Assert.IsTrue(rude.IsStockModel, "refused text never reaches the model");
        }

        [Test]
        public void TextIsSavedPerJeepneyAndSurvivesEffective()
        {
            var save = new SaveData();
            Customization.SetText(save, "pilipinas", "  kanor & co ", "jrp-2026");
            var e = Customization.Effective(save, "pilipinas");
            Assert.AreEqual("KANOR & CO", e.name);
            Assert.AreEqual("JRP 2026", e.plate);
            Assert.AreEqual("", Customization.Effective(save, "sanjuan").name);
            Customization.SetText(save, "pilipinas", "", "");
            Assert.IsTrue(Customization.Effective(save, "pilipinas").IsStockModel);
        }

        [Test]
        public void NameLetteringStaysOnTheSidePanels()
        {
            foreach (var id in new[] { "pilipinas", "modern" })
            {
                var L = JeepneyCatalog.Get(id);
                var plain = JeepneyBuilder.Build(Customization.Apply(L, new JeepneyLook { jeepney = id }));
                var named = JeepneyBuilder.Build(Customization.Apply(L, new JeepneyLook { jeepney = id, name = "WWWWWWWWWWWWWWWW", plate = "MMMM 888" }));
                Assert.Greater(named.Positions.Count, plain.Positions.Count, id);
                // every new vertex: on a side (|x| ≈ 1) between the sill and the belt, or on a plate (front/rear, low)
                for (int i = plain.Positions.Count; i < named.Positions.Count; i++)
                {
                    var v = named.Positions[i];
                    bool side = System.Math.Abs(System.Math.Abs(v.X) - 1f) < 0.03f && v.Y > JeepneyBuilder.SillY && v.Y < JeepneyBuilder.BeltY
                                && v.Z > JeepneyBuilder.BodyRearZ && v.Z < JeepneyBuilder.BodyFrontZ + (L.Style == JeepneyStyle.Modern ? CockpitBuilder.ModernShift : 0f);
                    bool plate = v.Y > 0.4f && v.Y < 1.1f && System.Math.Abs(v.X) < 0.95f && (v.Z < JeepneyBuilder.BodyRearZ + 0.02f || v.Z > 3.3f);
                    Assert.IsTrue(side || plate, $"{id}: lettering vertex {v.X:F2},{v.Y:F2},{v.Z:F2} off the panels");
                }
            }
        }

        [Test]
        public void StrokeWidthFitsTheMaxWidth()
        {
            Assert.AreEqual(0f, StrokeFont.Width("", 1f));
            float w = StrokeFont.Width("ABC", 0.6f);
            Assert.AreEqual((3 * StrokeFont.Advance - 1.6f) * 0.1f, w, 1e-4f);
            var b = new MeshBuilder();
            StrokeFont.Draw(b, "WWWWWWWWWWWWWWWW", new V3(0, 0, 0), new V3(1, 0, 0), new V3(0, 1, 0), new V3(0, 0, 1), 0.5f, 2f, "#FFFFFF", "#000000");
            foreach (var v in b.Data.Positions) Assert.That(v.X, Is.InRange(-1.1f, 1.1f));
        }

        // ------------------------------------------------------------------ windshield wiping
        [Test]
        public void WipersClearTheGlassSliceBySlice()
        {
            var lay = CockpitBuilder.Layout(JeepneyCatalog.Get("pilipinas"));
            var p = CockpitBuilder.WiperPivot(lay, true);
            float r = CockpitBuilder.WiperLength * 0.7f;
            Assert.AreEqual(0, CockpitBuilder.WipeSector(lay, true, p.X + r, p.Y + 0.01f));
            Assert.AreEqual(CockpitBuilder.WipeSectors - 1, CockpitBuilder.WipeSector(lay, true, p.X + r * (float)System.Math.Cos(1.9), p.Y + r * (float)System.Math.Sin(1.9)));
            Assert.AreEqual(CockpitBuilder.WipeSectors, CockpitBuilder.WipeSector(lay, true, p.X + 0.05f, p.Y + 0.05f), "next to the pivot: never wiped");
            Assert.AreEqual(CockpitBuilder.WipeSectors, CockpitBuilder.WipeSector(lay, true, p.X + 0.9f, p.Y + 0.6f), "beyond the blade");
            for (int i = 1; i < CockpitBuilder.WipeSectors; i++) Assert.Greater(CockpitBuilder.SectorAngle(i), CockpitBuilder.SectorAngle(i - 1));
            foreach (var id in new[] { "pilipinas", "modern" })
            {
                var keys = new HashSet<string>(CockpitBuilder.WindshieldDrops(JeepneyCatalog.Get(id)).SubmeshKeys);
                for (int h = 0; h < 2; h++)
                    for (int s = 0; s <= CockpitBuilder.WipeSectors; s++)
                        Assert.IsTrue(keys.Contains(CockpitBuilder.DropKey(h, s)), $"{id} half {h} sector {s} has glass");
            }
        }

        // ------------------------------------------------------------------ discoverability
        [Test]
        public void DriverViewTipShowsOnceAfterTheGuidedRide()
        {
            var d = new SaveData { runs = 1 };
            Assert.IsFalse(Discoverability.ShowViewTip(d, 5f, false, false), "too early in the run");
            Assert.IsTrue(Discoverability.ShowViewTip(d, Discoverability.ViewTipAfter + 1f, false, false));
            Assert.IsFalse(Discoverability.ShowViewTip(d, 60f, true, false), "already in driver view");
            Assert.IsFalse(Discoverability.ShowViewTip(d, 60f, false, true), "never on the guided ride");
            d.seenTips.Add(Discoverability.ViewTipId);
            Assert.IsFalse(Discoverability.ShowViewTip(d, 60f, false, false), "once");
            var tried = new SaveData { runs = 3, triedDriverView = true };
            Assert.IsFalse(Discoverability.ShowViewTip(tried, 60f, false, false));
            Assert.IsTrue(SaveValidation.Sanitize(new SaveData { driverView = true }).triedDriverView, "players already in driver view never see it");
        }

        [Test]
        public void TalyerBadgeOnlyWhenSomethingNewIsAffordable()
        {
            var d = new SaveData { runs = 1, coins = 0 };
            Assert.IsFalse(Discoverability.TalyerBadge(d));
            d.coins = 100000;
            Assert.IsTrue(Discoverability.TalyerBadge(d));
            Assert.IsFalse(Discoverability.PointToTalyer(d), "pointer waits a few runs");
            d.runs = Discoverability.TalyerPointRuns;
            Assert.IsTrue(Discoverability.PointToTalyer(d));
            d.seenTips.Add(Discoverability.TalyerPointId);
            Assert.IsFalse(Discoverability.PointToTalyer(d), "pointer once");
            foreach (var c in Customization.All) if (!c.Earned && !c.IsStock) d.ownedCosmetics.Add(c.Id);
            Assert.AreEqual(0, Discoverability.AffordableTalyer(d));
            Assert.IsFalse(Discoverability.TalyerBadge(d), "everything owned: no badge");
            Assert.IsFalse(Discoverability.TalyerBadge(new SaveData { runs = 0, coins = 100000 }), "not before the first run");
        }

        [Test]
        public void HomeTipsCoverMissedFeaturesAndRotate()
        {
            Assert.IsEmpty(Discoverability.HomeTips(new SaveData { runs = 0 }));
            var d = new SaveData { runs = 2, coins = 0 };
            var tips = Discoverability.HomeTips(d);
            var actions = new HashSet<Discoverability.TipAction>();
            foreach (var t in tips) { actions.Add(t.action); Assert.IsNotEmpty(t.text); }
            Assert.Contains(Discoverability.TipAction.DriverView, new List<Discoverability.TipAction>(actions));
            Assert.Contains(Discoverability.TipAction.Talyer, new List<Discoverability.TipAction>(actions));
            Assert.AreEqual(tips[0].text, Discoverability.Pick(tips, tips.Count).text, "rotation wraps");
            d.triedDriverView = true;
            foreach (var t in Discoverability.HomeTips(d)) Assert.AreNotEqual(Discoverability.TipAction.DriverView, t.action);
            Assert.AreEqual(Discoverability.TipAction.None, Discoverability.Pick(new List<(string, Discoverability.TipAction)>(), 3).action);
        }
    }
}

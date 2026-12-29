using JeepneyRush.Logic;
using JeepneyRush.Logic.Geometry;
using NUnit.Framework;

namespace JeepneyRush.Tests
{
    public class CockpitTests
    {
        [Test]
        public void SpeedometerSweepsFromBottomLeftToBottomRight()
        {
            Assert.AreEqual(-135f, Speedometer.NeedleAngle(0), 1e-3);
            Assert.AreEqual(0f, Speedometer.NeedleAngle(60), 1e-3);     // straight up at 60 km/h
            Assert.AreEqual(135f, Speedometer.NeedleAngle(120), 1e-3);
            Assert.AreEqual(135f, Speedometer.NeedleAngle(180), 1e-3);  // pinned in the red
            Assert.AreEqual(72f, Speedometer.Kmh(20f), 1e-3);
            Assert.AreEqual(72f, Speedometer.Kmh(-20f), 1e-3);
            Assert.AreEqual("000000", Speedometer.Odometer(0));
            Assert.AreEqual("012345", Speedometer.Odometer(1234.5 * 1000));   // 1,234.5 km
            Assert.AreEqual("000000", Speedometer.Odometer(100000.0 * 1000)); // rolls over
        }

        [Test]
        public void SabitOnlyOnProvincialRoads()
        {
            Assert.IsTrue(Sabit.Allowed(EnvironmentKind.Provincial));
            Assert.IsTrue(Sabit.Allowed(EnvironmentKind.Beach));
            Assert.IsTrue(Sabit.Allowed(EnvironmentKind.Mountain));
            Assert.IsTrue(Sabit.Allowed(EnvironmentKind.Nayon));
            foreach (var env in new[] { EnvironmentKind.Manila, EnvironmentKind.Edsa, EnvironmentKind.Cebu, EnvironmentKind.Baguio })
                Assert.AreEqual(0, Sabit.ExtraFor(env), env.ToString());
        }

        [Test]
        public void SabitRidersBoardOnceTheSeatsAreFull()
        {
            var cfg = new BalanceConfig { passengerCapacity = 5 };
            var route = new PassengerRoute(cfg, new GameRandom(3), StopNames.ForEnvironment(EnvironmentKind.Provincial));
            route.AllowSabit(Sabit.ExtraFor(EnvironmentKind.Provincial));
            Assert.AreEqual(8, route.Capacity);
            Assert.AreEqual(5, route.SeatCapacity);
            var a = route.Plan(100, 1, 2, 9);     // a crowd at the PARA
            route.Plan(300, 1, 2, 1);
            route.Plan(600, 1, 2, 1);
            var r = route.Serve(a);
            Assert.AreEqual(8, r.Boarded);
            Assert.AreEqual(8, route.Count);      // 5 seated + 3 hanging on the back
            Assert.AreEqual(3, route.Hanging);
            Assert.AreEqual(5, route.Inside);
            Assert.AreEqual(1, route.EjectHanging());
            Assert.AreEqual(2, route.Hanging);
            Assert.AreEqual(5, route.Inside);
            // city routes: no sabit
            var city = new PassengerRoute(cfg, new GameRandom(3), StopNames.ForEnvironment(EnvironmentKind.Manila));
            city.AllowSabit(Sabit.ExtraFor(EnvironmentKind.Manila));
            Assert.AreEqual(5, city.Capacity);
            Assert.AreEqual(0, city.Hanging);
        }

        [Test]
        public void SabitRidersShowEvenWithAnUpgradedJeepney()
        {
            // a fully upgraded jeepney (15 seats) is rarely full, but riders still hop on the step by choice
            var cfg = new BalanceConfig { passengerCapacity = 15 };
            var route = new PassengerRoute(cfg, new GameRandom(7), StopNames.ForEnvironment(EnvironmentKind.Nayon), new GameRandom(8)) { Env = EnvironmentKind.Nayon };
            route.AllowSabit(Sabit.ExtraFor(EnvironmentKind.Nayon));
            var rng = new GameRandom(9);
            int stopsWithSabit = 0, stops = 0;
            float at = 100;
            for (int i = 0; i < 8; i++) route.Plan(at += 120, 1, 1, rng.Int(1, 3));
            for (int i = 0; i < 60; i++)
            {
                route.Serve(route.NextStop(0));
                route.Plan(at += 120, 1, 1, rng.Int(1, 3));
                stops++;
                if (route.Hanging > 0) stopsWithSabit++;
                Assert.LessOrEqual(route.Hanging, Sabit.ProvinceExtra);
                Assert.LessOrEqual(route.Count - route.Hanging, route.SeatCapacity);
                foreach (var r in route.Aboard) if (r.OnBack) Assert.AreNotEqual(RiderKind.Vendor, r.Kind, "a tindera with her bayong sits inside");
                Assert.AreEqual(route.Inside, route.Count - route.Hanging);
            }
            Assert.Greater(stopsWithSabit, stops / 3, "riders on the step should be a common sight on provincial roads");
            // city routes never have anyone on the step
            var city = new PassengerRoute(cfg, new GameRandom(7), StopNames.ForEnvironment(EnvironmentKind.Manila), new GameRandom(8));
            city.AllowSabit(Sabit.ExtraFor(EnvironmentKind.Manila));
            at = 100; for (int i = 0; i < 8; i++) city.Plan(at += 120, 1, 1, 3);
            for (int i = 0; i < 30; i++) { city.Serve(city.NextStop(0)); city.Plan(at += 120, 1, 1, 3); Assert.AreEqual(0, city.Hanging); }
        }

        [Test]
        public void CockpitPartsBuildForEveryJeepney()
        {
            foreach (var l in JeepneyCatalog.All)
            {
                var m = CockpitBuilder.Extras(l);
                Assert.IsTrue(m.SubmeshKeys.Contains("utex:dash_sign"), l.Id);
                Assert.IsTrue(m.SubmeshKeys.Contains("utex:mirror_view_0"), l.Id);
                Assert.AreEqual(l.SoundSystem, m.SubmeshKeys.Contains("glow"), $"{l.Id}: Patok LED strip");
            }
            Assert.Greater(CockpitBuilder.SteeringWheel().TriangleCount, 50);
            Assert.IsTrue(CockpitBuilder.GaugeFace().SubmeshKeys.Contains("utexa:gauge_face"));
            Assert.IsTrue(CockpitBuilder.GaugeNeedle().SubmeshKeys.Contains("utexa:gauge_needle"));
            Assert.Greater(CockpitBuilder.Rosary().TriangleCount, 20);
            // the eye sits behind the steering wheel and under the roof
            Assert.Less(CockpitBuilder.Eye.Z, CockpitBuilder.WheelPos.Z);
            Assert.Less(CockpitBuilder.Eye.Y, JeepneyBuilder.RoofY);
        }
    }
}

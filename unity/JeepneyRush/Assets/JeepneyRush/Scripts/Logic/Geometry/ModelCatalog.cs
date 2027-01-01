using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic.Geometry
{
    /// <summary>Registry of every procedural model (used by the previewer and tests).</summary>
    public static class ModelCatalog
    {
        private static MeshData CustomJeepney(string id, string paint, string ws, string rear, string sign, string mud, string orn, string lights,
            string livery = "", string name = "", string plate = "")
        {
            var look = new JeepneyLook { jeepney = id, paint = paint, windshield = ws, rear = rear, sign = sign, mudflap = mud, ornament = orn, lights = lights, livery = livery, name = name, plate = plate };
            var full = JeepneyBuilder.Build(Customization.Apply(JeepneyCatalog.Get(id), look));
            foreach (var wp in JeepneyBuilder.WheelPositions) MeshOps.Append(full, JeepneyBuilder.BuildWheel(), wp);
            return full;
        }

        /// <summary>
        /// Extra scenery for promo videos only (scripts/store-assets/reel): every distinct slice of the four section
        /// routes and Mayon. Kept out of <see cref="Preview"/> so the shared palette check stays about the game.
        /// </summary>
        public static IEnumerable<(string name, MeshData mesh)> Promo()
        {
            foreach (var env in new[] { EnvironmentKind.Intramuros, EnvironmentKind.Ilocos, EnvironmentKind.Quiapo, EnvironmentKind.Bicol })
                for (int v = 0; v < RouteSections.Variants(env); v++)
                    if (RouteSections.Canonical(env, v) == v) yield return ("chunk_" + env.ToString().ToLowerInvariant() + "_" + v + "_" + RouteSections.VariantSection(env, v, out _).ToString().ToLowerInvariant(), SceneryProvinces.ChunkVariant(env, v));
            yield return ("mayon", RouteProps.Mayon());
            for (int i = 0; i < LifeBuilder.MrtLiveries; i++)
            {
                yield return ("mrt_train_" + i, LifeBuilder.MrtTrain(i));
                yield return ("mrt_door_" + i, LifeBuilder.MrtDoorLeaf(i));
            }
        }

        public static IEnumerable<(string name, MeshData mesh)> Preview()
        {
            yield return ("sedan", VehicleBuilder.Sedan("#1D4ED8"));
            yield return ("taxi", VehicleBuilder.Sedan("#F8F9FA", true));
            yield return ("suv", VehicleBuilder.Suv("#2A9D8F"));
            yield return ("bus", VehicleBuilder.Bus("#F8F9FA", "#E63946"));
            yield return ("truck", VehicleBuilder.Truck("#E63946"));
            yield return ("motorcycle", VehicleBuilder.Motorcycle("#C1121F", "#FFD166"));
            yield return ("tricycle", VehicleBuilder.Tricycle("#1D4ED8", "#E63946", "#FFD166"));
            yield return ("parked_jeepney", VehicleBuilder.SimpleJeepney("#06D6A0", "#EF476F", "#073B4C"));
            yield return ("cone", VehicleBuilder.Cone());
            yield return ("barrier", VehicleBuilder.Barrier());
            yield return ("pothole", VehicleBuilder.Pothole());
            yield return ("speed_hump", VehicleBuilder.SpeedHump());
            yield return ("flood_puddle", VehicleBuilder.Flood(1.35f, 3.2f, 1));
            yield return ("flood_wide", VehicleBuilder.Flood(5.3f, 5.5f, 2));
            yield return ("construction_sign", VehicleBuilder.ConstructionSign());
            yield return ("roadblock", VehicleBuilder.Roadblock());
            yield return ("person", PropBuilder.Person(1));
            yield return ("person_seated", PropBuilder.Person(2, true));
            // talyer customization: every item at least once, on a classic and a modern jeepney
            // liveries + custom text (operator name on both sides, plate front and rear)
            foreach (var liv in new[] { "sunburst", "alon", "bulaklak", "apoy", "pinoy", "kabayo", "karera", "mural", "ginto" })
                yield return ("livery_" + liv, CustomJeepney("pilipinas", "", "", "", "", "", "", "", "liv_" + liv, "MANG KANOR & CO", "JRP 2026"));
            yield return ("livery_modern", CustomJeepney("modern", "", "", "", "", "", "", "", "liv_pinoy", "TODA NI ALING NENA", "MPUJ 77"));
            yield return ("custom_classic", CustomJeepney("pilipinas", "paint_asul", "ws_godbless", "rear_santonino", "sign_quiapo", "mud_mahal", "orn_eagle", "lights_fog"));
            yield return ("custom_classic2", CustomJeepney("sanjuan", "paint_ginto", "ws_hari", "rear_bayad", "sign_especial", "mud_chrome", "orn_gold", "lights_neon_pink"));
            yield return ("custom_classic3", CustomJeepney("manila", "paint_itim", "ws_sakayna", "rear_howsmy", "sign_cebu", "mud_red", "orn_five", "lights_markers"));
            yield return ("custom_classic4", CustomJeepney("cebu", "paint_rosas", "ws_bahalana", "rear_araw", "sign_baguio", "mud_red", "orn_carabao", "lights_neon_blue"));
            yield return ("custom_modern", CustomJeepney("modern", "paint_pulaputi", "ws_bahalana", "rear_lisensyado", "sign_baclaran", "mud_red", "orn_none", "lights_markers"));
            foreach (RiderKind k in Enum.GetValues(typeof(RiderKind)))
            {
                if (k == RiderKind.Regular) continue;
                yield return ("rider_" + k.ToString().ToLowerInvariant(), RiderBuilder.Rider(k, false));
                yield return ("rider_" + k.ToString().ToLowerInvariant() + "_seated", RiderBuilder.Rider(k, true));
            }
            yield return ("coin", PropBuilder.Coin());
            yield return ("shed", PropBuilder.WaitingShed());
            yield return ("intersection", PropBuilder.Intersection());
            yield return ("gas_station", PropBuilder.GasStation(3.2f, 2.7f, 14f));
            yield return ("gas_pad", PropBuilder.GasPad(3.2f, 2.7f, 14f));
            yield return ("vendor_row", VendorRow());
            yield return ("gem", PropBuilder.Gem());
            yield return ("ev_taho", EventBuilder.TahoVendor(0));
            yield return ("ev_balut", EventBuilder.BalutVendor(0));
            yield return ("ev_pedicab", EventBuilder.Pedicab(0));
            yield return ("ev_float", EventBuilder.ParadeFloat(0));
            yield return ("ev_float_kadayawan", EventBuilder.ParadeFloat(EventBuilder.KadayawanFloat));
            yield return ("mount_apo", RouteProps.MountApo()); // Davao City's backdrop (in the game, so in the palette check)
            yield return ("ev_carabao", EventBuilder.Carabao(0));
            yield return ("ev_flagman", EventBuilder.Flagman());
            yield return ("ev_stalled", EventBuilder.StalledJeepney(1));
            yield return ("ev_dog", EventBuilder.StrayDog(0));
            yield return ("ev_ball", EventBuilder.Basketball());
            yield return ("barker", PropBuilder.Barker(1));
            // the terminal intro: one terminal per route
            foreach (EnvironmentKind env in Enum.GetValues(typeof(EnvironmentKind))) { yield return ("terminal_" + env.ToString().ToLowerInvariant(), TerminalBuilder.Build(env)); yield return ("terminal_stalls_" + env.ToString().ToLowerInvariant(), TerminalBuilder.BuildStalls(env)); }
            yield return ("barker_arm", PropBuilder.BarkerArm(1));
            yield return ("stop_sign", PropBuilder.StopSign(0));
            yield return ("chunk", SceneryBuilder.ManilaChunk(1000, true));
            yield return ("enforcer", PropBuilder.Enforcer());
            yield return ("enforcer_police", PropBuilder.Enforcer(EnforcerKind.Police));
            yield return ("enforcer_city", PropBuilder.Enforcer(EnforcerKind.CityTraffic));
            yield return ("gas_marker", PropBuilder.GasMarker());
            yield return ("cockpit_pilipinas", CockpitBuilder.Extras(JeepneyCatalog.Get("pilipinas")));
            yield return ("cockpit_cogeo", CockpitBuilder.Extras(JeepneyCatalog.Get("cogeo")));
            yield return ("cockpit_modern", CockpitBuilder.Extras(JeepneyCatalog.Get("modern")));
            yield return ("cockpit_shell_pilipinas", CockpitBuilder.Shell(JeepneyCatalog.Get("pilipinas")));
            yield return ("cockpit_shell_cogeo", CockpitBuilder.Shell(JeepneyCatalog.Get("cogeo")));
            yield return ("cockpit_shell_modern", CockpitBuilder.Shell(JeepneyCatalog.Get("modern")));
            yield return ("steering_wheel", CockpitBuilder.SteeringWheel());
            yield return ("windshield_drops_classic", CockpitBuilder.WindshieldDrops(JeepneyCatalog.Get("pilipinas")));
            yield return ("windshield_drops_modern", CockpitBuilder.WindshieldDrops(JeepneyCatalog.Get("modern")));
            yield return ("wiper", CockpitBuilder.Wiper());
            yield return ("headlight_haze", LifeBuilder.HeadlightHaze());
            yield return ("bird_body", LifeBuilder.BirdBody("#5E636E", 1.4f));
            yield return ("bird_wing", LifeBuilder.BirdWing("#5E636E", 1.4f));
            yield return ("umbrella", LifeBuilder.Umbrella("#E63946"));
            yield return ("dog", LifeBuilder.Dog("#B08455"));
            yield return ("chicken", LifeBuilder.Chicken("#8B3A1E"));
            yield return ("dash_gauge", CockpitBuilder.GaugeFace());
            yield return ("dash_needle", CockpitBuilder.GaugeNeedle());
            yield return ("rosary", CockpitBuilder.Rosary());
            yield return ("siren_red", PropBuilder.Siren(true));
            yield return ("chunk_provincial", SceneryProvinces.Provincial(2000, true));
            yield return ("chunk_beach", SceneryProvinces.Beach(3000, true));
            yield return ("chunk_mountain", SceneryProvinces.MountainProvince(4000, false));
            yield return ("chunk_mountain_falls", SceneryProvinces.MountainProvince(4001, true));
            yield return ("chunk_edsa", SceneryCities.Edsa(5000, false));
            yield return ("chunk_edsa_station", SceneryCities.Edsa(5001, true));
            yield return ("chunk_edsa_flyover", SceneryCities.Edsa(5002, false, true));
            yield return ("chunk_beach_bridge", SceneryProvinces.CoastalBridge(3001));
            yield return ("chunk_cebu", SceneryCities.Cebu(6001, false));
            yield return ("chunk_cebu_sea", SceneryCities.Cebu(6000, true));
            yield return ("chunk_baguio", SceneryCities.Baguio(7000, false));
            yield return ("chunk_baguio_lake", SceneryCities.Baguio(7001, true));
            yield return ("chunk_fiesta", SceneryCities.Fiesta(8000, false, false));
            yield return ("garage", GarageBuilder.Build());
            yield return ("chunk_fiesta_church", SceneryCities.Fiesta(8001, true, false));
            yield return ("chunk_fiesta_perya", SceneryCities.Fiesta(8002, false, true));
            // Baguio two-lane mountain city (store screenshots)
            yield return ("chunk_baguio_town", SceneryCities.BaguioTown(7100, false));
            yield return ("chunk_baguio_hwy", SceneryCities.BaguioHighway(7200, 1, false));
            yield return ("chunk_baguio_hwy_chev", SceneryCities.BaguioHighway(7201, 1, true));
            yield return ("chunk_baguio_hwy_l", SceneryCities.BaguioHighway(7202, -1, false));
            yield return ("viewpoint_deck", PropBuilder.ViewpointDeck(1));
            // two-lane gas station with the EV charger, and the E-Jeepney's charging pad
            yield return ("gas_station_2lane", PropBuilder.GasStation(1.8f, 3.6f, 14f));
            yield return ("ev_pad_2lane", PropBuilder.GasPad(1.8f, 3.6f, 14f, true));
            yield return ("ev_marker", PropBuilder.GasMarker(true));
            // Sa Aming Nayon: every scenery design, the bamboo shed, the pickup spot and the bottled-gas store
            for (int v = 0; v < RouteSections.Variants(EnvironmentKind.Nayon); v++)
                if (RouteSections.Canonical(EnvironmentKind.Nayon, v) == v) yield return ("chunk_nayon_" + v, SceneryProvinces.ChunkVariant(EnvironmentKind.Nayon, v));
            // Samar-Leyte (the San Juanico Bridge) and Davao City: every scenery design
            foreach (var env in new[] { EnvironmentKind.SamarLeyte, EnvironmentKind.Davao })
                for (int v = 0; v < RouteSections.Variants(env); v++)
                    if (RouteSections.Canonical(env, v) == v) yield return ("chunk_" + env.ToString().ToLowerInvariant() + "_" + v, SceneryProvinces.ChunkVariant(env, v));
            yield return ("shed_bamboo", SceneryNayon.BambooShed());
            yield return ("stopspot_2lane", SceneryNayon.StopSpot(3.1f, 16f));
            yield return ("bottlegas_store", SceneryNayon.BottleGasStore(1.8f, 14f));
            yield return ("bottlegas_spot", SceneryNayon.BottleGasSpot(1.8f, 3.1f, 14f));
            for (int v = 0; v < 3; v++) yield return ("carabao_cart" + v, NayonTraffic.CarabaoCart(v));
            yield return ("chickens", NayonTraffic.Chickens(0));
            // the village events: videoke party and its tent, the bayanihan, the kid after the ball and his court, palay drying
            for (int v = 0; v < NayonEvents.VideokeVariants; v++) { yield return ("ev_videoke" + v, NayonEvents.Videoke(v)); yield return ("ev_videoketent" + v, NayonEvents.VideokeTent(v)); }
            for (int v = 0; v < NayonEvents.BayanihanVariants; v++) yield return ("ev_bayanihan" + v, NayonEvents.Bayanihan(v));
            for (int v = 0; v < NayonEvents.BallKidVariants; v++) yield return ("ev_ballkid" + v, NayonEvents.BallKid(v));
            yield return ("ev_streethoop", NayonEvents.StreetHoop(0));
            for (int v = 0; v < NayonEvents.PalayVariants; v++) yield return ("ev_palay" + v, NayonEvents.Palay(v));
            for (int v = 0; v < NayonEvents.PalayVariants; v++) for (int i = 0; i < NayonEvents.PalayFarmers.Length; i++) yield return ($"ev_palayfarmer{v}_{i}", NayonEvents.PalayFarmer(v, i));
            for (int v = 0; v < NayonTraffic.FarmTruckVariants; v++) yield return ("farm_truck" + v, NayonTraffic.FarmTruck(v));
            yield return ("tanod", PropBuilder.Enforcer(EnforcerKind.Tanod));
            yield return ("mud_patch", VehicleBuilder.MudPatch(1));
            yield return ("rocks", VehicleBuilder.Rocks(2));
            foreach (PowerUpKind k in System.Enum.GetValues(typeof(PowerUpKind))) yield return ("pu_" + k, PropBuilder.PowerUp(k));
        }
    
        /// <summary>Preview only: every vendor kind in a row on the right sidewalk.</summary>
        private static MeshData VendorRow()
        {
            var b = new MeshBuilder();
            int n = 0;
            foreach (VendorKind k in Enum.GetValues(typeof(VendorKind)))
                VendorBuilder.Vendor(b, k, VendorBuilder.VendorX, SceneryBuilder.SidewalkHeight, -n++ * 3.2f, 1f, n);
            return b.Data;
        }
}
}

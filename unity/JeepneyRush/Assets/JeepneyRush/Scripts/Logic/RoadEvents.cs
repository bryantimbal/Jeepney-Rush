using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    public enum RoadEventKind { Taho, Pedicab, Carabao, Construction, StalledJeepney, StrayDog, Basketball, ParadeFloat, Balut,
        // newer routes and typhoons (appended): announced like events, placed by the route rules
        DragonDance, Kalesa, Kariton, Crowd, MarketStall, Sand, FallenTree, Yero, AshDrift,
        CarabaoCart, Chickens,
        // Sa Aming Nayon (appended): a videoke party, bayanihan, street basketball, palay drying on the road
        Videoke, Bayanihan, StreetBasketball, Palay }

    /// <summary>
    /// Filipino road events: occasional extra rows between the normal traffic rows. Each event is
    /// built from hazards and validated exactly like a normal row (a lane is always open, stop and
    /// station zones stay clear), drawn from its own random stream, and announced on the HUD before
    /// the player reaches it.
    /// </summary>
    public static class RoadEvents
    {
        public const float FirstAt = 260f;
        public const float SpacingMin = 170f, SpacingMax = 340f;
        /// <summary>Crowded fiesta streets have events more often.</summary>
        public static float SpacingScale(EnvironmentKind env) => env == EnvironmentKind.Fiesta || env == EnvironmentKind.Quiapo ? 0.75f : 1f;
        /// <summary>Announced at most once per this many seconds (kalesas and crowds are common on their routes).</summary>
        public static float WarnCooldown(RoadEventKind e) => e >= RoadEventKind.DragonDance && e != RoadEventKind.DragonDance && e != RoadEventKind.FallenTree ? 22f : 0f;
        /// <summary>Dragon dances join Binondo's events during Chinese New Year (share of event rows).</summary>
        public const float DragonDanceShare = 0.45f;
        /// <summary>Kadayawan floats join Davao's daytime events in August (share of event rows).</summary>
        public const float KadayawanShare = 0.4f;
        /// <summary>The rest of the year Davao still has the odd Kadayawan parade float on the road (share of daytime event rows).</summary>
        public const float KadayawanOffSeasonShare = 0.2f;
        /// <summary>Distance ahead at which the HUD announces an event.</summary>
        public const float WarnAt = 95f;

        /// <summary>Events that only make sense in daylight (the magtataho sells in the morning, carabaos are back in the barn at night).</summary>
        public static bool DaytimeOnly(RoadEventKind e) => e == RoadEventKind.Taho || e == RoadEventKind.Carabao
            || e == RoadEventKind.Bayanihan || e == RoadEventKind.StreetBasketball || e == RoadEventKind.Palay;
        /// <summary>
        /// Events that only happen in dry, sunny weather: palay is never spread on the road when it rains
        /// (or in a typhoon), and the videoke party and the bayanihan don't go out on the road in the rain.
        /// </summary>
        /// <summary>Does the event fit here and now (time of day, weather, section)?</summary>
        public static bool Fits(RoadEventKind e, bool night, bool dry, RouteSection section) =>
            !(night ? DaytimeOnly(e) : NightOnly(e)) && (dry || !DryOnly(e)) && FitsSection(e, section);
        public static bool DryOnly(RoadEventKind e) => e == RoadEventKind.Palay || e == RoadEventKind.Videoke || e == RoadEventKind.Bayanihan;
        /// <summary>The videoke party is in full swing after dark (twice as likely at night).</summary>
        public const float VideokeNightBoost = 2f;
        /// <summary>
        /// Sa Aming Nayon: where on the route an event can happen (None = anywhere). The village events
        /// happen in the barrio and along the rice fields (farmhouses, a court by the fields, palay by the
        /// paddies), never on the spillway or the bridge.
        /// </summary>
        public static bool FitsSection(RoadEventKind e, RouteSection s)
        {
            if (s == RouteSection.None) return true;
            switch (e)
            {
                case RoadEventKind.Videoke: case RoadEventKind.Bayanihan: case RoadEventKind.StreetBasketball:
                case RoadEventKind.Palay: return s == RouteSection.Barrio || s == RouteSection.Bukid;
                default: return true;
            }
        }

        /// <summary>
        /// The route's events for the time of day, the weather where they would be (<paramref name="dry"/>:
        /// no rain anywhere near) and the section of the route (<see cref="FitsSection"/>).
        /// </summary>
        /// <summary>Sa Aming Nayon's own village events (the ones each run should show you early).</summary>
        public static bool Village(RoadEventKind e) => e == RoadEventKind.Videoke || e == RoadEventKind.Bayanihan || e == RoadEventKind.StreetBasketball || e == RoadEventKind.Palay;
        /// <summary>A village event not yet met this run weighs this much more, so each one shows up within the first few kilometres.</summary>
        public const float VillageFreshBoost = 3f;

        /// <summary>As <see cref="For(EnvironmentKind, bool, bool, RouteSection)"/>, boosting the village events not yet met this run (<paramref name="met"/>).</summary>
        /// <remarks>The event just placed (<paramref name="last"/>) is left out (unless it is the only one), so the same one never comes twice in a row.</remarks>
        public static (RoadEventKind, float)[] For(EnvironmentKind env, bool night, bool dry, RouteSection section, ICollection<RoadEventKind> met, RoadEventKind? last = null)
        {
            var list = For(env, night, dry, section);
            for (int i = 0; i < list.Length; i++)
            {
                if (met != null && Village(list[i].Item1) && !met.Contains(list[i].Item1)) list[i].Item2 *= VillageFreshBoost;
                if (last == list[i].Item1 && list.Length > 1) list[i].Item2 = 0f;
            }
            return list;
        }

        public static (RoadEventKind, float)[] For(EnvironmentKind env, bool night, bool dry, RouteSection section)
        {
            var all = For(env, night);
            var list = new List<(RoadEventKind, float)>(all.Length);
            foreach (var (k, w) in all)
            {
                if (!dry && DryOnly(k)) continue;
                if (!FitsSection(k, section)) continue;
                list.Add((k, night && k == RoadEventKind.Videoke ? w * VideokeNightBoost : w));
            }
            return list.Count > 0 ? list.ToArray() : all;
        }
        /// <summary>Events that only happen after dark ("Baluuut! Penoy!").</summary>
        public static bool NightOnly(RoadEventKind e) => e == RoadEventKind.Balut;

        /// <summary>
        /// The route's events for the time of day. At night the daytime-only events drop out and the
        /// balut vendor takes the taho vendor's place (same weight), so events stay as frequent.
        /// </summary>
        public static (RoadEventKind, float)[] For(EnvironmentKind env, bool night)
        {
            var all = For(env);
            var list = new List<(RoadEventKind, float)>(all.Length + 1);
            float taho = 0;
            foreach (var (k, w) in all)
            {
                if (k == RoadEventKind.Taho) taho = w;
                if (night ? DaytimeOnly(k) : NightOnly(k)) continue;
                list.Add((k, w));
            }
            if (night && env != EnvironmentKind.Edsa && env != EnvironmentKind.Mountain) list.Add((RoadEventKind.Balut, taho > 0 ? taho : 0.9f));
            return list.ToArray();
        }

        /// <summary>Which events happen on a route in daylight, and how often (weights).</summary>
        public static (RoadEventKind, float)[] For(EnvironmentKind env)
        {
            switch (env)
            {
                case EnvironmentKind.Edsa:
                    return new[] { (RoadEventKind.Construction, 2f), (RoadEventKind.StalledJeepney, 1.6f) };
                case EnvironmentKind.Cebu:
                    return new[] { (RoadEventKind.ParadeFloat, 1.4f), (RoadEventKind.Taho, 1f), (RoadEventKind.Pedicab, 1.2f), (RoadEventKind.StrayDog, 0.8f),
                                   (RoadEventKind.Construction, 0.9f), (RoadEventKind.StalledJeepney, 0.7f) };
                case EnvironmentKind.Fiesta: // the parade is the main event
                    return new[] { (RoadEventKind.ParadeFloat, 2.4f), (RoadEventKind.Pedicab, 1.2f), (RoadEventKind.Taho, 1f), (RoadEventKind.StrayDog, 0.8f),
                                   (RoadEventKind.Basketball, 0.6f), (RoadEventKind.StalledJeepney, 0.5f) };
                case EnvironmentKind.Baguio:
                    return new[] { (RoadEventKind.Taho, 1.4f), (RoadEventKind.Construction, 1f), (RoadEventKind.StalledJeepney, 0.8f), (RoadEventKind.StrayDog, 0.8f) };
                case EnvironmentKind.Provincial:
                    return new[] { (RoadEventKind.Carabao, 1.8f), (RoadEventKind.Pedicab, 1.1f), (RoadEventKind.Taho, 0.8f), (RoadEventKind.StrayDog, 1f),
                                   (RoadEventKind.Basketball, 0.7f), (RoadEventKind.Construction, 0.6f), (RoadEventKind.ParadeFloat, 0.5f) };
                case EnvironmentKind.Beach:
                    return new[] { (RoadEventKind.Pedicab, 1.4f), (RoadEventKind.StrayDog, 1.2f), (RoadEventKind.Basketball, 1f), (RoadEventKind.Carabao, 0.4f) };
                case EnvironmentKind.Mountain:
                    return new[] { (RoadEventKind.Carabao, 1.6f), (RoadEventKind.Construction, 1.2f), (RoadEventKind.StrayDog, 0.7f) };
                case EnvironmentKind.Intramuros:
                    return new[] { (RoadEventKind.Taho, 1.2f), (RoadEventKind.Pedicab, 1.6f), (RoadEventKind.StrayDog, 0.8f), (RoadEventKind.StalledJeepney, 0.6f), (RoadEventKind.Construction, 0.6f) };
                case EnvironmentKind.Ilocos:
                    return new[] { (RoadEventKind.Carabao, 1.2f), (RoadEventKind.Pedicab, 0.8f), (RoadEventKind.StrayDog, 1f), (RoadEventKind.Construction, 0.7f), (RoadEventKind.Taho, 0.6f) };
                case EnvironmentKind.Quiapo:
                    return new[] { (RoadEventKind.Pedicab, 1.6f), (RoadEventKind.Taho, 1.2f), (RoadEventKind.StalledJeepney, 1.1f), (RoadEventKind.StrayDog, 0.8f), (RoadEventKind.Construction, 0.6f) };
                case EnvironmentKind.Bicol:
                    return new[] { (RoadEventKind.Carabao, 1.8f), (RoadEventKind.Pedicab, 0.9f), (RoadEventKind.StrayDog, 1f), (RoadEventKind.Basketball, 0.6f), (RoadEventKind.Taho, 0.7f), (RoadEventKind.Construction, 0.5f) };
                case EnvironmentKind.Nayon: // carabaos on the farm road, dogs and chickens in the barrio
                    // the barrio road: chickens and dogs on the road, a carabao, kids' ball, a broken-down jeep
                    // ...and the barrio's own: a videoke party, bayanihan, a kid chasing the ball off the street court, palay drying
                    // (chickens also cross now and then on ordinary rows, so the village events carry most of the weight here)
                    return new[] { (RoadEventKind.Chickens, 0.4f), (RoadEventKind.Carabao, 1.1f), (RoadEventKind.StrayDog, 0.8f), (RoadEventKind.StalledJeepney, 0.3f),
                                   (RoadEventKind.Videoke, 1.5f), (RoadEventKind.Bayanihan, 1.4f), (RoadEventKind.StreetBasketball, 1.5f), (RoadEventKind.Palay, 1.6f) };
                case EnvironmentKind.SamarLeyte: // Tacloban's tricycles and pedicabs, the coastal barrios of Samar
                    return new[] { (RoadEventKind.Pedicab, 1.2f), (RoadEventKind.StrayDog, 0.9f), (RoadEventKind.Taho, 0.8f), (RoadEventKind.Carabao, 0.5f),
                                   (RoadEventKind.StalledJeepney, 0.6f), (RoadEventKind.Construction, 0.5f) };
                case EnvironmentKind.Davao: // a disciplined city: road works and the odd stalled jeep (Kadayawan floats in August)
                    return new[] { (RoadEventKind.Taho, 1.2f), (RoadEventKind.Construction, 1f), (RoadEventKind.StalledJeepney, 0.7f), (RoadEventKind.Pedicab, 0.6f),
                                   (RoadEventKind.StrayDog, 0.5f) };
                default: // Manila streets
                    return new[] { (RoadEventKind.Taho, 1.3f), (RoadEventKind.Pedicab, 1.2f), (RoadEventKind.StalledJeepney, 1f), (RoadEventKind.StrayDog, 0.9f),
                                   (RoadEventKind.Basketball, 0.8f), (RoadEventKind.Construction, 1f) };
            }
        }

        /// <summary>One hazard of an event: lane offset from the event lane (-1 = curb lane) and distance offset.</summary>
        /// <summary>One hazard of an event: lane offset from the event lane (-1 = curb lane) and distance offset. Solid: a soft hazard planned as lane-blocking (palay).</summary>
        public struct Piece { public HazardKind Kind; public int Lane; public float Dz; public bool Solid; }

        /// <summary>The hazards making up an event in <paramref name="lane"/> (curb events ignore it).</summary>
        public static void Build(RoadEventKind e, int lane, int laneCount, List<Piece> output)
        {
            output.Clear();
            int curb = laneCount - 1;
            switch (e)
            {
                case RoadEventKind.Taho: output.Add(new Piece { Kind = HazardKind.TahoVendor, Lane = curb }); break;
                case RoadEventKind.Balut: output.Add(new Piece { Kind = HazardKind.BalutVendor, Lane = curb }); break;
                case RoadEventKind.Pedicab: output.Add(new Piece { Kind = HazardKind.Pedicab, Lane = curb }); break;
                case RoadEventKind.Carabao: output.Add(new Piece { Kind = HazardKind.Carabao, Lane = lane }); break;
                case RoadEventKind.StalledJeepney: output.Add(new Piece { Kind = HazardKind.StalledJeepney, Lane = curb }); break;
                case RoadEventKind.StrayDog: output.Add(new Piece { Kind = HazardKind.StrayDog, Lane = lane }); break;
                case RoadEventKind.Basketball: output.Add(new Piece { Kind = HazardKind.Basketball, Lane = lane }); break;
                case RoadEventKind.ParadeFloat: output.Add(new Piece { Kind = HazardKind.ParadeFloat, Lane = lane }); break;
                case RoadEventKind.DragonDance: output.Add(new Piece { Kind = HazardKind.DragonDance, Lane = lane }); break;
                case RoadEventKind.Kalesa: output.Add(new Piece { Kind = HazardKind.Kalesa, Lane = lane }); break;
                case RoadEventKind.Kariton: output.Add(new Piece { Kind = HazardKind.Kariton, Lane = curb }); break;
                case RoadEventKind.Crowd: output.Add(new Piece { Kind = HazardKind.Crowd, Lane = lane }); break;
                case RoadEventKind.MarketStall: output.Add(new Piece { Kind = HazardKind.MarketStall, Lane = curb }); break;
                case RoadEventKind.Sand: output.Add(new Piece { Kind = HazardKind.SandPatch, Lane = lane }); break;
                case RoadEventKind.FallenTree: output.Add(new Piece { Kind = HazardKind.FallenTree, Lane = lane }); break;
                case RoadEventKind.Yero: output.Add(new Piece { Kind = HazardKind.Yero, Lane = lane }); break;
                case RoadEventKind.AshDrift: output.Add(new Piece { Kind = HazardKind.AshDrift, Lane = lane }); break;
                case RoadEventKind.CarabaoCart: output.Add(new Piece { Kind = HazardKind.CarabaoCart, Lane = curb }); break;
                case RoadEventKind.Chickens: output.Add(new Piece { Kind = HazardKind.Chickens, Lane = lane }); break;
                // Sa Aming Nayon: all of them on your side of the road (the curb lane), with their roadside scenery
                case RoadEventKind.Videoke:
                    output.Add(new Piece { Kind = HazardKind.Videoke, Lane = curb });
                    output.Add(new Piece { Kind = HazardKind.VideokeTent, Lane = curb });
                    break;
                case RoadEventKind.Bayanihan: output.Add(new Piece { Kind = HazardKind.Bayanihan, Lane = curb }); break;
                case RoadEventKind.StreetBasketball:
                    output.Add(new Piece { Kind = HazardKind.BallKid, Lane = curb });
                    output.Add(new Piece { Kind = HazardKind.StreetHoop, Lane = curb, Dz = -3f });
                    break;
                case RoadEventKind.Palay: output.Add(new Piece { Kind = HazardKind.Palay, Lane = curb, Solid = true }); break;
                case RoadEventKind.Construction:
                    // lane closure: roadblock, a flagman just behind it and cones tapering toward the driver
                    output.Add(new Piece { Kind = HazardKind.Roadblock, Lane = lane });
                    output.Add(new Piece { Kind = HazardKind.Flagman, Lane = lane, Dz = -2.5f });
                    output.Add(new Piece { Kind = HazardKind.Cone, Lane = lane, Dz = 4.5f });
                    output.Add(new Piece { Kind = HazardKind.Cone, Lane = lane, Dz = 9f });
                    break;
            }
        }

        public static string Warning(RoadEventKind e)
        {
            switch (e)
            {
                case RoadEventKind.Taho: return "TAHOOO! MAY MAGTATAHO SA GILID";
                case RoadEventKind.Pedicab: return "MAY PEDICAB SA UNAHAN";
                case RoadEventKind.Carabao: return "KALABAW SA DAAN!";
                case RoadEventKind.Construction: return "MAY GINAGAWA SA DAAN · ISANG LANE SARADO";
                case RoadEventKind.StalledJeepney: return "TIRIK NA JEEP SA GILID!";
                case RoadEventKind.StrayDog: return "ASO SA KALSADA!";
                case RoadEventKind.Basketball: return "BOLA! MAY NAGLALARO NG BASKETBALL";
                case RoadEventKind.Balut: return "BALUUUT! PENOY! MAY MAGBABALUT SA GILID";
                case RoadEventKind.DragonDance: return "DRAGON DANCE! SUNDAN, BAWAL SINGITAN";
                case RoadEventKind.Kalesa: return "KALESA SA UNAHAN!";
                case RoadEventKind.Kariton: return "KARITON SA UNAHAN!";
                case RoadEventKind.Crowd: return "TUMATAWID! HINTO, HUWAG BUSINA";
                case RoadEventKind.MarketStall: return "MAKIPOT! MAY PUWESTO SA DAAN";
                case RoadEventKind.Sand: return "BUHANGIN! HUWAG MAG-PRENO";
                case RoadEventKind.FallenTree: return "NATUMBANG PUNO! ILAG!";
                case RoadEventKind.Yero: return "YERO! ILAG!";
                case RoadEventKind.AshDrift: return "ASH DRIFT! BAGAL SA ABO";
                case RoadEventKind.CarabaoCart: return "KALABAW NA MAY KARITON! BUSINA NANG MAHINAHON";
                case RoadEventKind.Chickens: return "MGA MANOK SA DAAN! DAHAN-DAHAN";
                case RoadEventKind.Videoke: return "VIDEOKE PARTY! BAGAL O BUSINA";
                case RoadEventKind.Bayanihan: return "BAYANIHAN! HINTO, HUWAG BUSINA";
                case RoadEventKind.StreetBasketball: return "BOLA! MAY BATANG HUMAHABOL · PRENO!";
                case RoadEventKind.Palay: return "PALAY SA DAAN! UMIWAS SA BINIBILAD";
                default: return "FIESTA! MAY PARADA SA UNAHAN";
            }
        }

        /// <summary>The event a hazard belongs to (for the HUD warning), or null for ordinary hazards.</summary>
        public static RoadEventKind? EventOf(HazardKind k)
        {
            switch (k)
            {
                case HazardKind.TahoVendor: return RoadEventKind.Taho;
                case HazardKind.BalutVendor: return RoadEventKind.Balut;
                case HazardKind.Pedicab: return RoadEventKind.Pedicab;
                case HazardKind.Carabao: return RoadEventKind.Carabao;
                case HazardKind.Flagman: return RoadEventKind.Construction;
                case HazardKind.StalledJeepney: return RoadEventKind.StalledJeepney;
                case HazardKind.StrayDog: return RoadEventKind.StrayDog;
                case HazardKind.Basketball: return RoadEventKind.Basketball;
                case HazardKind.ParadeFloat: return RoadEventKind.ParadeFloat;
                case HazardKind.DragonDance: return RoadEventKind.DragonDance;
                case HazardKind.Kalesa: return RoadEventKind.Kalesa;
                case HazardKind.Kariton: return RoadEventKind.Kariton;
                case HazardKind.Crowd: return RoadEventKind.Crowd;
                case HazardKind.MarketStall: return RoadEventKind.MarketStall;
                case HazardKind.SandPatch: return RoadEventKind.Sand;
                case HazardKind.FallenTree: return RoadEventKind.FallenTree;
                case HazardKind.Yero: return RoadEventKind.Yero;
                case HazardKind.AshDrift: return RoadEventKind.AshDrift;
                case HazardKind.CarabaoCart: return RoadEventKind.CarabaoCart;
                case HazardKind.Chickens: return RoadEventKind.Chickens;
                case HazardKind.Videoke: case HazardKind.VideokeTent: return RoadEventKind.Videoke;
                case HazardKind.Bayanihan: return RoadEventKind.Bayanihan;
                case HazardKind.BallKid: case HazardKind.StreetHoop: return RoadEventKind.StreetBasketball;
                case HazardKind.Palay: return RoadEventKind.Palay;
                default: return null;
            }
        }
    }
}

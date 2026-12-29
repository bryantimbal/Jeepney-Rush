using System;
using System.Collections.Generic;

namespace JeepneyRush.Logic
{
    /// <summary>
    /// Bot vehicles never drive into each other or into an obstacle: each one keeps a gap to whatever is
    /// ahead of it in its lane (slowing to its pace, or stopping behind it), and the spawner never places
    /// two things in one lane that would meet where the player can see them. Speeds here are magnitudes
    /// along the follower's own direction of travel.
    /// </summary>
    public static class TrafficFlow
    {
        /// <summary>Bumper-to-bumper gap kept when stopped (m), plus this many seconds of the leader's speed.</summary>
        public const float MinGap = 2.5f, Headway = 0.6f;
        /// <summary>How hard the gap error turns into a speed cap (1/s), braking and pulling-away rates (m/s²).</summary>
        public const float Gain = 1.2f, Brake = 9f, Accel = 3f;
        /// <summary>Leaders further than this (m) don't matter yet.</summary>
        public const float LookAhead = 60f;

        /// <summary>
        /// The speed a vehicle may drive at given what is ahead of it in its lane.
        /// <paramref name="leader"/> is the leader's speed along the follower's direction (0 = standing, negative = coming
        /// toward it); <paramref name="gap"/> is bumper to bumper. Never faster than the vehicle's own speed, never backwards.
        /// </summary>
        public static float FollowSpeed(float own, float leader, float gap)
        {
            float lead = Math.Max(0f, leader);
            float cap = lead + (gap - (MinGap + Headway * lead)) * Gain;
            return Math.Max(0f, Math.Min(Math.Abs(own), cap));
        }

        /// <summary>Eases the driven speed toward its target (brakes firmly, pulls away gently).</summary>
        public static float Approach(float current, float target, float dt) =>
            Math.Abs(target) < Math.Abs(current) || Math.Sign(target) != Math.Sign(current)
                ? MoveTowards(current, target, Brake * dt)
                : MoveTowards(current, target, Accel * dt);

        private static float MoveTowards(float a, float b, float step) => Math.Abs(b - a) <= step ? b : a + Math.Sign(b - a) * step;

        /// <summary>One road user as the per-frame step sees it. <see cref="Pos"/> grows in the jeepney's direction of travel.</summary>
        public struct Car
        {
            public int Lane, Lane2;
            public float Pos, HalfLength, Speed, Drive;
            /// <summary>Others must not drive into it (false: humps, potholes, decor, knocked or stepped aside).</summary>
            public bool Blocks;
            /// <summary>Drives on its own (moving and not knocked); false: <see cref="Drive"/> just follows <see cref="Speed"/>.</summary>
            public bool Moves;
            /// <summary>Waiting at the wooden bridge for the jeepney.</summary>
            public bool Hold;
            /// <summary>Stopping (or stopped) at a red or yellow light.</summary>
            public bool AtLight;
        }

        /// <summary>A traffic light's stop line for traffic going the jeepney's way (<see cref="Line"/> is a <see cref="Car.Pos"/>).</summary>
        public struct Light
        {
            public float Line;
            /// <summary>Yellow or red: vehicles that can still stop before the line do.</summary>
            public bool Stop;
        }

        /// <summary>A vehicle waiting at a red light stops this far (m) before the line, clear of the zebra crossing.</summary>
        public const float LineGap = 0.8f;
        /// <summary>How far ahead (m) a driver looks for a light.</summary>
        public const float LightLookAhead = 90f;

        /// <summary>
        /// Red and yellow lights for traffic going the jeepney's way: true if a vehicle (its front
        /// <paramref name="gap"/> m before the line, driving <paramref name="drive"/>) stops for it. Once it has
        /// decided to stop (<paramref name="stopping"/>) it keeps stopping; a vehicle too close to stop when the
        /// light turns yellow drives on through (yellow lasts long enough for it to clear the line).
        /// </summary>
        public static bool StopsFor(bool stopLight, bool stopping, float drive, float gap) =>
            stopLight && gap > -0.3f && (stopping || CanStopBefore(Math.Abs(drive), gap - LineGap));

        private static bool Overlap(in Car a, in Car b) =>
            a.Lane == b.Lane || a.Lane == b.Lane2 || (a.Lane2 >= 0 && (a.Lane2 == b.Lane || a.Lane2 == b.Lane2));

        /// <summary>
        /// One frame: every moving road user keeps its gap to whatever blocks its lane ahead of it, slowing to its
        /// pace or stopping behind it. <paramref name="holdLine"/> (a <see cref="Car.Pos"/>, or NaN): the wooden bridge
        /// is the jeepney's, so vehicles coming the other way that haven't reached this line stop before it and wait.
        /// Returns a vehicle waiting at that line, or -1.
        /// </summary>
        public static int Step(Car[] cars, int count, float dt, float holdLine) => Step(cars, count, dt, holdLine, null, 0);

        /// <summary>
        /// As above, with traffic lights (<paramref name="lights"/>, <paramref name="lightCount"/> of them): vehicles going
        /// the jeepney's way stop at the first line ahead of them while it shows yellow or red (if they can), queue
        /// behind one another, and pull away on green.
        /// </summary>
        public static int Step(Car[] cars, int count, float dt, float holdLine, Light[] lights, int lightCount)
        {
            int waiting = -1;
            bool hold = !float.IsNaN(holdLine);
            for (int i = 0; i < count; i++)
            {
                ref var f = ref cars[i];
                if (!hold) f.Hold = false;
                if (!f.Moves || Math.Abs(f.Speed) < 0.01f) { f.Drive = f.Speed; continue; }
                float dir = f.Speed > 0 ? 1f : -1f;
                float cap = Math.Abs(f.Speed);
                for (int j = 0; j < count; j++)
                {
                    if (j == i) continue;
                    ref var o = ref cars[j];
                    if (!o.Blocks || !Overlap(f, o)) continue;
                    float dz = (o.Pos - f.Pos) * dir;
                    if (dz <= 0f) continue; // behind it
                    float gap = dz - f.HalfLength - o.HalfLength;
                    if (gap > LookAhead || gap < -0.3f) continue; // far away, or already alongside (lets them part)
                    cap = Math.Min(cap, FollowSpeed(f.Speed, o.Drive * dir, gap));
                }
                if (hold && dir < 0f)
                {
                    float g = f.Pos - f.HalfLength - holdLine; // its front to the line
                    if (g > -0.3f && (f.Hold || CanStopBefore(Math.Abs(f.Drive), g)))
                    {
                        f.Hold = true;
                        cap = Math.Min(cap, FollowSpeed(f.Speed, 0f, g + MinGap));
                        if (g < 8f && Math.Abs(f.Drive) < 0.6f && waiting < 0) waiting = i;
                    }
                }
                if (dir > 0f && lightCount > 0)
                {
                    // the first stop line ahead of its front bumper
                    float front = f.Pos + f.HalfLength, best = float.MaxValue;
                    bool stop = false;
                    for (int k = 0; k < lightCount; k++)
                    {
                        float g = lights[k].Line - front;
                        if (g > -0.3f && g < best) { best = g; stop = lights[k].Stop; }
                    }
                    f.AtLight = best < LightLookAhead && StopsFor(stop, f.AtLight, f.Drive, best);
                    if (f.AtLight) cap = Math.Min(cap, FollowSpeed(f.Speed, 0f, best - LineGap + MinGap));
                }
                else f.AtLight = false;
                f.Drive = Approach(f.Drive, dir * cap, dt);
            }
            return waiting;
        }

        private static readonly List<int> Order = new List<int>();

        /// <summary>
        /// Tells the fairness planner where traffic will queue (<see cref="PredictBlocker.Stops"/>), in the player's frame
        /// (z negative ahead, player driving <paramref name="playerSpeed"/>):
        /// behind an obstacle in its lane (an event, road works, a parked car), where it stops and stays;
        /// and, on the red-light routes, at the stop lines <paramref name="lightLinesZ"/>, where it may wait for any time.
        /// Only traffic that gets there before the player does counts; each lane's queue stacks back from the front.
        /// </summary>
        public static void PredictQueues(List<PredictBlocker> blockers, float playerSpeed, float playerHalfLength, IReadOnlyList<float> lightLinesZ)
        {
            float v = Math.Max(1f, playerSpeed);
            int n = blockers.Count;
            // behind obstacles (either direction of travel)
            for (int k = 0; k < n; k++)
            {
                var o = blockers[k];
                if (o.Soft || o.Stops || Math.Abs(o.Speed) > 0.01f || Math.Abs(o.Free) > 0.01f || o.Z > 0f) continue;
                float tp = -o.Z / v; // the player gets there
                for (int side = -1; side <= 1; side += 2) // +1: traffic going your way, behind it; -1: oncoming, beyond it
                {
                    Order.Clear();
                    for (int i = 0; i < n; i++)
                    {
                        if (i == k) continue;
                        var m = blockers[i];
                        if (m.Soft || m.Lane != o.Lane || (m.Z - o.Z) * side <= 0f) continue;
                        Order.Add(i);
                    }
                    Order.Sort((a, c) => Math.Abs(blockers[a].Z - o.Z).CompareTo(Math.Abs(blockers[c].Z - o.Z)));
                    float acc = o.HalfLength + MinGap;
                    foreach (int i in Order)
                    {
                        var m = blockers[i];
                        float d = Math.Abs(m.Z - o.Z);
                        float u = side > 0 ? Math.Max(m.Free, m.Speed) : -Math.Min(m.Free, m.Speed); // towards the obstacle
                        bool moving = u > 0.01f && !m.Stops;
                        if (!moving)
                        {
                            if (Math.Abs(m.Speed) > 0.01f || Math.Abs(m.Free) > 0.01f && !m.Stops) break; // going away from it: no queue past here
                            acc = Math.Max(acc, d + m.HalfLength + MinGap);                             // something standing: the queue goes on behind it
                            continue;
                        }
                        float slot = acc + m.HalfLength;
                        if (Math.Max(0f, d - slot) / u > tp + 1f) break; // you're past before it gets there
                        m.Stops = true; m.ForGood = true;
                        m.StopZ = o.Z + side * slot;
                        blockers[i] = m;
                        acc = slot + m.HalfLength + MinGap;
                    }
                }
            }
            // at red lights (traffic going your way)
            if (lightLinesZ == null) return;
            foreach (float line in lightLinesZ)
            {
                float playerAt = (-line - playerHalfLength) / v; // when your front reaches the line
                if (playerAt < 0f) continue;
                Order.Clear();
                for (int i = 0; i < n; i++)
                {
                    var b = blockers[i];
                    if (b.Soft || b.Stops || Math.Max(b.Free, b.Speed) <= 0.01f) continue;
                    float front = b.Z - b.HalfLength; // its front bumper (z, negative ahead)
                    if (front < line - 0.3f || front > playerHalfLength) continue; // through already, or behind you
                    if ((front - line) / Math.Max(b.Free, b.Speed) > playerAt + 1f) continue; // you're over the line first
                    Order.Add(i);
                }
                // per lane: whoever is nearest the line stops at it, the rest behind
                Order.Sort((a, c) => blockers[a].Z.CompareTo(blockers[c].Z));
                for (int lane = 0; lane < 8; lane++)
                {
                    float stopFront = line + LineGap;
                    foreach (int i in Order)
                    {
                        var b = blockers[i];
                        if (b.Lane != lane) continue;
                        b.Stops = true;
                        b.StopZ = stopFront + b.HalfLength;
                        blockers[i] = b;
                        stopFront += 2f * b.HalfLength + MinGap;
                    }
                }
            }
        }

        /// <summary>Can a vehicle at <paramref name="speed"/> still stop before a line <paramref name="gap"/> m ahead?</summary>
        public static bool CanStopBefore(float speed, float gap) => gap > speed * speed / (2f * Brake) + 0.5f;

        /// <summary>
        /// Two things in the same lane, <paramref name="x1"/> and <paramref name="x2"/> metres ahead of the player
        /// (forward speeds <paramref name="u1"/>, <paramref name="u2"/>): would they run into each other while still
        /// in front of the player (who drives at <paramref name="playerSpeed"/>) within <paramref name="horizon"/> s?
        /// </summary>
        public static bool MeetsAhead(float x1, float hl1, float u1, float x2, float hl2, float u2, float playerSpeed, float horizon = 40f)
        {
            if (x1 > x2) { (x1, x2) = (x2, x1); (hl1, hl2) = (hl2, hl1); (u1, u2) = (u2, u1); }
            float gap = x2 - x1 - hl1 - hl2 - MinGap;
            float closing = u1 - u2; // the nearer one catching the farther one, or the farther one coming at the nearer one
            bool moving = Math.Abs(u1) > 0.01f || Math.Abs(u2) > 0.01f;
            if (moving && x2 - x1 < hl1 + hl2 + 0.5f) return true; // placed on top of (or touching) a vehicle
            if (closing <= 0.05f) return false; // standing still together (an event's props) or drifting apart
            if (gap <= 0f) return true;
            float t = gap / closing;
            if (t > horizon) return false;
            return x1 - (playerSpeed - u1) * t > -5f; // where it happens, relative to the player
        }
    }
}

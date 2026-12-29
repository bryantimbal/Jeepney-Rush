using System;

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
        }

        private static bool Overlap(in Car a, in Car b) =>
            a.Lane == b.Lane || a.Lane == b.Lane2 || (a.Lane2 >= 0 && (a.Lane2 == b.Lane || a.Lane2 == b.Lane2));

        /// <summary>
        /// One frame: every moving road user keeps its gap to whatever blocks its lane ahead of it, slowing to its
        /// pace or stopping behind it. <paramref name="holdLine"/> (a <see cref="Car.Pos"/>, or NaN): the wooden bridge
        /// is the jeepney's, so vehicles coming the other way that haven't reached this line stop before it and wait.
        /// Returns a vehicle waiting at that line, or -1.
        /// </summary>
        public static int Step(Car[] cars, int count, float dt, float holdLine)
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
                f.Drive = Approach(f.Drive, dir * cap, dt);
            }
            return waiting;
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

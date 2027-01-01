using System;

namespace Phasmo.Core
{
    /// <summary>
    /// Crickets, katydids and frogs round the outside of the house, each in its own place. The ones the ghost is near stop
    /// dead, all of them stop when it hunts, and they only start again once it has been gone a while. None when it snows.
    /// </summary>
    public sealed class NightChorus
    {
        public struct Singer { public float X, Z, Volume, Range; public string Clip; }
        /// <summary>Insects this close to the ghost go quiet, and so do all of them when it is this close to you.</summary>
        public const float HushSpot = 11, HushEar = 9, FallTime = .6f, RiseTime = 7;

        public readonly Singer[] Singers; public readonly float[] Level;
        readonly float[] wait; readonly Random rng;
        /// <summary>The wide background chorus, 0 to 1: it answers only to the ghost being near you, hunts and the weather.</summary>
        public float Bed { get; private set; } float bedWait;

        public NightChorus(House h, int seed)
        {
            rng = new Random(seed);
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var r in h.rooms) { if (r.below) continue; x0 = Math.Min(x0, r.x0); z0 = Math.Min(z0, r.z0); x1 = Math.Max(x1, r.x1); z1 = Math.Max(z1, r.z1); }
            Singer S(float x, float z, string clip, float volume, float range) => new Singer { X = x, Z = z, Clip = clip, Volume = volume, Range = range };
            Singers = new[]
            {
                S(x0 - 3, z0 - 4, "insect_cricket", .35f, 9), S(x1 + 3.5f, z0 - 2, "insect_katydid", .3f, 11), S(x1 + 4, z1 - 1, "insect_cricket", .3f, 9),
                S(x0 - 3.5f, z1 + 2, "insect_katydid", .3f, 11), S((x0 + x1) / 2, z1 + 5, "insect_cricket", .3f, 9), S(x1 + 14, z0 - 16, "insect_frogs", .5f, 28),
                S((x0 + x1) / 2 - 6, z0 - 14, "insect_cricket", .35f, 9),
            };
            Level = new float[Singers.Length]; wait = new float[Singers.Length]; for (int i = 0; i < Level.Length; i++) Level[i] = 1; Bed = 1;
        }

        /// <param name="chirp">0 to 1: how much the weather lets them sing (none in snow, little in rain).</param>
        public void Tick(float dt, bool hunting, float earX, float earZ, bool ghost, float ghostX, float ghostZ, float chirp)
        {
            if (!(dt >= 0) || float.IsInfinity(dt)) return;
            bool atEar = ghost && Square(earX - ghostX, earZ - ghostZ) < HushEar * HushEar;
            for (int i = 0; i < Singers.Length; i++)
            {
                var s = Singers[i]; bool hush = hunting || atEar || ghost && Square(s.X - ghostX, s.Z - ghostZ) < HushSpot * HushSpot;
                Level[i] = Step(Level[i], ref wait[i], hush, chirp, dt);
            }
            Bed = Step(Bed, ref bedWait, hunting || atEar, chirp, dt);
        }
        float Step(float level, ref float pause, bool hush, float chirp, float dt)
        {
            if (hush) { pause = 2 + (float)rng.NextDouble() * 5; return Math.Max(0, level - dt / FallTime); }
            if (pause > 0) { pause -= dt; return level; }
            float goal = Math.Max(0, Math.Min(1, chirp));
            return level < goal ? Math.Min(goal, level + dt / RiseTime) : Math.Max(goal, level - dt / FallTime);
        }
        static float Square(float a, float b) => a * a + b * b;

        /// <summary>How much the weather lets them sing. Nothing chirps in falling snow or a hard freeze.</summary>
        public static float Chirp(float rain, float fog, float outdoorC) => Footing.Snowing(outdoorC) || outdoorC < 2 ? 0 : Math.Max(0, Math.Min(1, 1 - rain * 1.6f - fog * .4f));
    }
}

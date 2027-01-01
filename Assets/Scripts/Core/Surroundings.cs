using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    public enum Surface { Wood, Tile, Concrete, Porch, Gravel, Grass, Dirt, /* later additions */ Snow, Rug, Straw, Mud, Metal, Water }

    /// <summary>What your boots are on, so you can hear where someone is walking.</summary>
    public static class Footing
    {
        public const int Variants = 5;

        public static Surface At(House h, float x, float z, float y = -99)
        {
            var r = y < -90 ? h.RoomAt(x, z) : h.RoomAt(x, y, z);
            if (r != null) return r.floor.Contains("tile") ? Surface.Tile : r.floor == "concrete" ? Surface.Concrete : r.floor == "cellar_earth" ? Surface.Dirt : Surface.Wood;
            if (h.MapGround(x, z, out var laid)) return laid;
            // The porch deck and its steps, the barn floor, the road and the path up from it (same shapes Blender built).
            if (x >= 3.3f && x < 10.3f && z >= -2.58f && z < 0 || x >= 6.2f && x < 7.8f && z >= -3.52f && z < -2.58f) return Surface.Porch;
            if (x > -20 && x < -11 && z > -3 && z < 10) return Surface.Dirt;
            if (z >= -31.5f && z <= -27.2f) return Surface.Gravel;
            float v = (-3.1f - z) / 22;
            if (v >= 0 && v <= 1 && Math.Abs(x - (7 + (float)Math.Sin(v * 4) * .4f)) <= 1 + v * 2) return Surface.Gravel;
            return Surface.Grass;
        }

        /// <summary>
        /// What your boots are really on tonight: <see cref="At"/> with the things that lie over it. Rugs and runners indoors, a
        /// flooded hydrotherapy room, straw in the barn, and outdoors under the open sky snow or soaked ground.
        /// </summary>
        public static Surface Underfoot(House h, float x, float z, float y = -99, bool snow = false, float rain = 0)
        {
            var under = At(h, x, z, y);
            var r = y < -90 ? h.RoomAt(x, z) : h.RoomAt(x, y, z);
            if (r != null)
            {
                if (r.name == "Hydrotherapy") return Surface.Water;
                if (r.floor == "cellar_planks") return Surface.Porch;       // open stairs: hollow boards
                return Rug(h, x, z) ? Surface.Rug : under;
            }
            if (under == Surface.Porch) return under;
            if (h.Farm && Acoustics.Barn(x, z)) return Surface.Straw;
            if (JobSetup.Roofed(h, x, z)) return under;
            if (snow) return Surface.Snow;
            if (rain > Soaked && (under == Surface.Grass || under == Surface.Dirt)) return Surface.Mud;
            return under;
        }
        /// <summary>Rain heavier than this turns earth and grass to mud underfoot.</summary>
        public const float Soaked = .5f;
        /// <summary>Snow lies once it is cold enough to be falling.</summary>
        public static bool Snowing(float outdoorC) => outdoorC < 1;

        static bool Rug(House h, float x, float z)
        {
            foreach (var f in h.furniture)
            {
                bool runner = f.kind == "runner"; if (!runner && f.kind != "rug") continue;
                // The shapes Blender draws (Tools/blender/props.py), turned the way the layout turns them.
                double a = f.rot * Math.PI / 180; float dx = x - f.x, dz = z - f.z, lx = (float)(dx * Math.Cos(a) - dz * Math.Sin(a)), lz = (float)(dx * Math.Sin(a) + dz * Math.Cos(a));
                if (Math.Abs(lx) <= (runner ? .42f : 1.25f) && Math.Abs(lz) <= (runner ? 4 : .9f)) return true;
            }
            return false;
        }

        /// <summary>Indoor boards are step0 to step4; the rest are named after the surface.</summary>
        public static string Clip(Surface s, int variant) => s == Surface.Wood ? "step" + variant : "step_" + s.ToString().ToLowerInvariant() + variant;
    }

    /// <summary>A sound that never stops, fixed to the thing that makes it.</summary>
    public sealed class Hum
    {
        public readonly string Clip; public readonly float X, Y, Z, Volume, Range; public readonly bool Mains;
        public Hum(string clip, float x, float y, float z, float volume, float range, bool mains = false) { Clip = clip; X = x; Y = y; Z = z; Volume = volume; Range = range; Mains = mains; }
    }

    /// <summary>A sound that happens now and then in one spot.</summary>
    public sealed class Stir
    {
        public readonly string[] Clips; public readonly float X, Y, Z, Volume, Range, Reach, Min, Max;
        public Stir(float x, float y, float z, float min, float max, float volume, float range, float reach, params string[] clips) { X = x; Y = y; Z = z; Min = min; Max = max; Volume = volume; Range = range; Reach = reach; Clips = clips; }
    }

    public struct Stirred { public Stir From; public string Clip; public float Pitch; }

    /// <summary>
    /// The noises of an old farm at night. None of them is a sound the ghost makes (no doors, knocks, steps or voices),
    /// they stay quiet while something is happening, and they never come in a bunch.
    /// </summary>
    public sealed class Nightlife
    {
        public const float Gap = 12, Hold = 10;

        public static readonly Hum[] Hums =
        {
            new Hum("amb_fridge", .4f, 1.55f, 10.55f, .45f, 6, true),       // the only thing in the kitchen still working
            new Hum("amb_drip", 9.0f, .95f, 4.8f, .7f, 6),                 // bathroom sink
            new Hum("amb_buzz", 11.3f, 1.5f, 5.8f, .3f, 4, true),        // fuse box
            new Hum("amb_embers", .75f, .35f, 4.05f, .35f, 5),             // fireplace
        };

        public static readonly Stir[] Stirs =
        {
            // the house settling
            new Stir(2, 2.6f, 3, 95, 228, .4f, 9, 9, "amb_settle0", "amb_settle1"),
            new Stir(7, 2.9f, 6, 86, 209, .4f, 9, 10, "amb_settle0", "amb_settle1"),
            new Stir(3, 2.75f, 8, 104, 247, .35f, 9, 9, "amb_settle1", "amb_settle0"),
            new Stir(11, 2.8f, 9, 104, 247, .35f, 9, 9, "amb_settle0", "amb_settle1"),
            // things living in the walls
            new Stir(13.2f, .1f, 6.6f, 76, 190, .3f, 6, 7, "amb_rat0", "amb_rat1"),
            new Stir(.75f, .1f, 8.4f, 95, 228, .3f, 6, 7, "amb_rat1", "amb_rat0"),
            new Stir(-19, .1f, 9, 66, 171, .35f, 7, 9, "amb_rat0", "amb_rat1"),
            // the barn
            new Stir(-14, 3.6f, 6, 57, 162, .3f, 8, 12, "amb_bat0", "amb_bat1"),
            new Stir(-16, 3, 1, 34, 104, .45f, 10, 14, "amb_creak0", "amb_creak1"),
            new Stir(-13.9f, 1.5f, -3.1f, 27, 76, .4f, 12, 18, "amb_rattle0", "amb_rattle1", "amb_creak1"),
            new Stir(-18.6f, 2.2f, -.5f, 42, 114, .3f, 7, 10, "amb_chain0", "amb_chain1"),
            // outside
            new Stir(-4, 4, -18, 66, 180, .55f, 24, 40, "amb_crow", "amb_crow", "amb_crows"),
            new Stir(20, 5, 14, 114, 285, .45f, 24, 40, "amb_crows", "amb_crow"),
            new Stir(48, 1, -40, 133, 380, .8f, 60, 100, "amb_dog"),
            new Stir(-7.4f, 5, 14.6f, 17, 46, .5f, 14, 26, "amb_rattle0", "amb_rattle1", "amb_chain1"),     // wind pump
            new Stir(-2.6f, 2.6f, -8.25f, 23, 57, .3f, 8, 12, "amb_creak0", "amb_creak1"),                  // tyre swing
            new Stir(9.3f, 1.4f, -1.2f, 19, 53, .25f, 7, 10, "amb_creak1", "amb_creak0"),                   // porch swing
            new Stir(18.4f, 1.2f, -2.3f, 57, 171, .3f, 7, 11, "amb_chain0", "amb_rattle1"),                   // well
        };

        readonly Random rng; readonly float[] due; float gap; readonly Stir[] stirs;

        /// <summary>The farm's noises, unless a map brings its own.</summary>
        public Nightlife(int seed, Stir[] own = null)
        {
            rng = new Random(seed); stirs = own != null && own.Length > 0 ? own : Stirs; due = new float[stirs.Length];
            for (int i = 0; i < due.Length; i++) due[i] = 4 + (float)rng.NextDouble() * stirs[i].Max;
        }

        float Between(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// <summary>Call every frame with where the listener is. calm is false during hunts and ghost events.</summary>
        public bool Tick(float dt, float x, float z, bool calm, out Stirred s)
        {
            s = default;
            if (!calm) { gap = Math.Max(gap, Hold); return false; }
            gap -= dt;
            int pick = -1;
            for (int i = 0; i < due.Length; i++)
            {
                due[i] -= dt;
                if (due[i] > 0) continue;
                var c = stirs[i]; float dx = c.X - x, dz = c.Z - z;
                if (dx * dx + dz * dz > c.Reach * c.Reach) due[i] = Between(c.Min, c.Max) * .5f;         // nobody there to hear it
                else if (pick < 0 || due[i] < due[pick]) pick = i;
            }
            if (pick < 0 || gap > 0) return false;
            var from = stirs[pick]; due[pick] = Between(from.Min, from.Max); gap = Gap;
            s.From = from; s.Clip = from.Clips[rng.Next(from.Clips.Length)]; s.Pitch = Between(.9f, 1.08f);
            return true;
        }
    }
}

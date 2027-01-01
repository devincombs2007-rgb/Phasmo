using System;
using System.Collections.Generic;
namespace Phasmo.Core
{
    /// <summary>Things only one player catches: a figure at the edge of the eye, and somebody in the mirror.</summary>
    public sealed class Glimpse
    {
        /// <summary>How long you have to be looking into a mirror before anybody else is in it.</summary>
        public const float LookFor = .6f;
        readonly Random rng; float edgeIn, mirrorIn = 20, looked, owed;
        public Glimpse(int seed) { rng = new Random(seed); edgeIn = 45 + rng.Next(40); }

        /// <summary>It was just at your ear: the next mirror you look into soon will have it.</summary>
        public void Owe(float seconds) => owed = seconds;

        /// <summary>Once a frame. True when a figure should be standing just inside your side vision.</summary>
        public bool Edge(float dt, float sanity, bool allowed)
        {
            if (sanity > 82) return false;
            edgeIn -= dt * (1 + (82 - sanity) / 60); if (!allowed || edgeIn > 0) return false;
            edgeIn = 70 + rng.Next(60); return true;
        }

        /// <summary>Once a frame, saying whether you are looking into a mirror. True once, a moment into a look,
        /// when somebody should be standing behind you in it.</summary>
        public bool Mirror(float dt, float sanity, bool looking, bool allowed)
        {
            mirrorIn -= dt; owed -= dt; if (!looking) { looked = 0; return false; }
            float before = looked; looked += dt; if (before >= LookFor || looked < LookFor || !allowed) return false;   // one chance to a look
            if (owed > 0) { owed = 0; mirrorIn = 60; return true; }
            if (mirrorIn > 0 || sanity > 90) return false;
            if (rng.NextDouble() > .3 + (90 - sanity) / 100) { mirrorIn = 12; return false; }
            mirrorIn = 100 + rng.Next(80); return true;
        }

        /// <summary>Degrees off the middle of the screen that are still just on it, for a 16:9 picture with this upright field of view.</summary>
        public static float SideEdge(float fieldOfView) => (float)(Math.Atan(Math.Tan(fieldOfView * Math.PI / 360) * 16 / 9) * 180 / Math.PI);
    }

    /// <summary>The house's mirrors, and where something shows in one to a particular pair of eyes. The glass itself
    /// only reflects the still room, so the game draws whoever is in it.</summary>
    public static class LookingGlass
    {
        /// <summary>A flat mirror: the middle of its face, the way it faces, half its width and its height range.</summary>
        public struct Pane { public float X, Z, Nx, Nz, Half, Bottom, Top; public float Middle => (Bottom + Top) / 2; }

        public static List<Pane> In(House h)
        {
            var list = new List<Pane>();
            foreach (var f in h.furniture)
            {
                // Where the glass sits on the model, measured from the middle of the furniture (see Tools/blender).
                float back, half, bottom, top;
                if (f.kind == "dresser") { back = .15f; half = .37f; bottom = 1.04f; top = 1.86f; }
                else if (f.kind == "sink") { back = .13f; half = .22f; bottom = 1.31f; top = 1.93f; }
                else continue;
                double a = f.rot * Math.PI / 180; float nx = (float)Math.Sin(a), nz = (float)Math.Cos(a);
                list.Add(new Pane { X = f.x - nx * back, Z = f.z - nz * back, Nx = nx, Nz = nz, Half = half, Bottom = bottom, Top = top });
            }
            return list;
        }

        /// <summary>How far out in front of the glass a spot is.</summary>
        public static float Out(Pane m, P p) => (p.x - m.X) * m.Nx + (p.z - m.Z) * m.Nz;

        /// <summary>Where on the glass to draw somebody standing at <paramref name="figure"/>, and how small.
        /// False if these eyes couldn't see them in it.</summary>
        public static bool Reflect(Pane m, P eye, float eyeHeight, P figure, out P at, out float feet, out float scale)
        {
            at = default; feet = scale = 0; float de = Out(m, eye), dg = Out(m, figure); if (de < .25f || dg < .25f) return false;
            float t = de / (de + dg), tx = m.Nz, tz = -m.Nx;
            float ue = (eye.x - m.X) * tx + (eye.z - m.Z) * tz, ug = (figure.x - m.X) * tx + (figure.z - m.Z) * tz, u = ue + (ug - ue) * t;
            scale = Math.Min(t, (m.Top - m.Bottom) / 1.95f); if (Math.Abs(u) + .2f * scale > m.Half) return false;
            feet = Math.Max(m.Bottom, Math.Min(m.Top - 1.9f * scale, eyeHeight * (1 - t)));
            at = new P(m.X + tx * u + m.Nx * .02f, m.Z + tz * u + m.Nz * .02f); return true;
        }
    }
}

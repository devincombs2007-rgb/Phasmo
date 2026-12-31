using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    public enum Scare { None, FarFigure, BehindYou, WrongFriend, EarWhisper, Breath, LightsDie, Silence, SoftSteps, DoorAjar, WindowFace, FakeHunt, Knocks, Running, Scratching, Peek, TorchDies }

    /// <summary>Private fear for one player. Lets you calm down, then picks something you haven't seen lately. Nobody else sees any of it.</summary>
    public class Dread
    {
        readonly Random rng; float calm = 40, tension; readonly List<Scare> recent = new List<Scare>(); public float Tension => tension;
        static readonly (Scare k, float below, float weight, float shock)[] Table = {
            (Scare.SoftSteps, 100, 3, .15f), (Scare.DoorAjar, 100, 2, .1f), (Scare.Silence, 90, 2, .25f), (Scare.Breath, 75, 2.2f, .35f), (Scare.EarWhisper, 70, 2.4f, .45f), (Scare.WindowFace, 70, 1.6f, .6f),
            (Scare.Knocks, 92, 1.8f, .2f), (Scare.Running, 80, 1.6f, .35f), (Scare.Scratching, 75, 1.5f, .3f), (Scare.Peek, 72, 2.2f, .5f), (Scare.TorchDies, 55, 1.5f, .75f),
            (Scare.FarFigure, 65, 2.6f, .6f), (Scare.LightsDie, 60, 1.4f, .55f), (Scare.WrongFriend, 50, 1.8f, .5f), (Scare.BehindYou, 38, 1.8f, .9f), (Scare.FakeHunt, 25, .8f, 1f) };
        public Dread(int seed) { rng = new Random(seed); }
        /// <param name="alone">Metres to the nearest living teammate.</param>
        public Scare Tick(float dt, float sanity, float alone, bool inside, bool danger, bool lit, bool team)
        {
            tension = Math.Max(0, tension - dt / 40); if (danger) { tension = Math.Min(1, tension + dt); calm = Math.Max(calm, 25); return Scare.None; } if (!inside) return Scare.None;
            float fear = (1 - sanity / 100) * .75f + Math.Min(1, alone / 10) * .3f + (lit ? 0 : .15f); calm -= dt * (.45f + fear * 1.3f); if (calm > 0 || tension > .35f + fear * .35f) return Scare.None;
            var can = Table.Where(t => sanity <= t.below && !recent.Contains(t.k) && (team || t.k != Scare.WrongFriend)).ToList(); if (can.Count == 0) { recent.Clear(); return Scare.None; }
            double roll = rng.NextDouble() * can.Sum(c => c.weight); var pick = can[can.Count - 1]; foreach (var c in can) { roll -= c.weight; if (roll <= 0) { pick = c; break; } }
            recent.Add(pick.k); if (recent.Count > 4) recent.RemoveAt(0); tension = Math.Min(1, tension + pick.shock); calm = 48 + (float)rng.NextDouble() * 70 + pick.shock * 25; return pick.k;
        }
    }
}

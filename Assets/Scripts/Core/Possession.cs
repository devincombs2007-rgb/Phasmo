using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    // Both are sent over the network by number: only ever add to the end.
    /// <summary>How a possession ended.</summary>
    public enum Freed { None, Hands, Smoke, Water, Cross, Faded, Alone, Hunt, Died, Left }
    /// <summary>What it wants done while it is wearing someone.</summary>
    public enum Errand { Light, Door, Power, Dark }

    public enum PossessAct { Took, Shown, Surface, Released, Errand }
    public struct PossessEvent { public PossessAct Act; public int Who; public Freed Why; public float Value; }

    /// <summary>What trying to pull it out of someone came to.</summary>
    public enum PullOut { Nothing, Wrong, Freed }

    /// <summary>
    /// A ghost wearing one of the living. Rare (most jobs it cannot happen at all, and never twice), never in the first
    /// minutes, and only while at least two people in the job are alive, so there is always someone to get you back; if
    /// the last of them goes, or a hunt starts, or it simply gets bored, it lets go by itself. While it holds someone it
    /// comes to the surface every few seconds, and that is when it can be seen and heard. Only the host keeps one.
    /// </summary>
    public sealed class Possession
    {
        public const float Earliest = 240, AfterGrace = 90, Nerve = 60, Near = 3.5f, Lasts = 150, TellsAfter = 12,
            SurfaceFor = 3, SurfaceMin = 8, SurfaceMax = 13, FightEvery = 25, FightCost = 4, WrongCost = 12, AgainAfter = 45, FadeCost = 25,
            PullReach = 2.2f, PullHold = 3, CrossReach = 2.2f, CrossHold = 4, SmokeReach = 2.5f, DarkFor = 8, Lonely = 4;
        public const int Wants = 3;

        public int Who { get; private set; } = -1;
        /// <summary>The crew have been told that one of them is not alone.</summary>
        public bool Known { get; private set; }
        /// <summary>It can happen on this job. Rolled once, when the job starts.</summary>
        public bool Possible;
        public bool Used { get; private set; }
        public float Age { get; private set; }
        public bool Surfacing => surfaceLeft > 0;
        public Errand[] Errands { get; private set; } = new Errand[0];
        /// <summary>A bit for each errand finished, in the order of <see cref="Errands"/>.</summary>
        public int Done { get; private set; }
        public readonly List<PossessEvent> Events = new List<PossessEvent>();

        readonly Random rng; float surfaceIn, surfaceLeft, fightAt, cross, dark;
        readonly Dictionary<int, float> again = new Dictionary<int, float>(); float clock;

        public Possession(int seed, int difficulty)
        {
            rng = new Random(seed ^ 0x90553); double roll = rng.NextDouble();
            Possible = roll < (difficulty >= 2 ? .45 : difficulty == 1 ? .3 : 0);   // never on a first night
        }

        void Say(PossessAct a, Freed why = Freed.None, float value = 0) => Events.Add(new PossessEvent { Act = a, Who = Who, Why = why, Value = value });

        /// <summary>Take this one. False if there is nobody else alive to get them back.</summary>
        public bool Take(int id, ICollection<int> fit)
        {
            if (Who >= 0 || !fit.Contains(id) || fit.Count < 2) return false;
            Who = id; Used = true; Known = false; Age = 0; Done = 0; cross = dark = 0; surfaceLeft = 0; surfaceIn = 4;
            Errands = Enum.GetValues(typeof(Errand)).Cast<Errand>().OrderBy(_ => rng.Next()).Take(Wants).ToArray();
            Say(PossessAct.Took); return true;
        }

        public void Release(Freed why)
        {
            if (Who < 0) return; Say(PossessAct.Released, why, Bits(Done)); Who = -1; Known = false; surfaceLeft = 0;
        }
        static int Bits(int m) { int n = 0; for (; m != 0; m >>= 1) n += m & 1; return n; }

        /// <param name="fit">Ids of the living players who are actually in the job.</param>
        /// <param name="calm">False while it is hunting, warning or something worse is up: it has other things to do.</param>
        /// <param name="warded">Players holding a raised cross.</param>
        public void Tick(float dt, float now, float grace, Senses s, P ghost, bool calm, ICollection<int> fit, ICollection<int> warded)
        {
            clock = now;
            if (Who < 0) { Look(dt, now, grace, s, ghost, calm, fit, warded); return; }
            var me = s.Souls.FirstOrDefault(q => q.Id == Who);
            if (me == null) { Release(Freed.Left); return; }
            if (!me.Alive) { Release(Freed.Died); return; }
            if (!fit.Any(i => i != Who)) { Release(Freed.Alone); return; }
            if (!calm) { Release(Freed.Hunt); return; }
            Age += dt; if (Age >= Lasts) { me.Sanity = Math.Max(0, me.Sanity - FadeCost); Release(Freed.Faded); return; }
            if (!Known && Age >= TellsAfter) { Known = true; Say(PossessAct.Shown); }
            if (surfaceLeft > 0) surfaceLeft -= dt; else if ((surfaceIn -= dt) <= 0) Surface();
            bool iron = s.Souls.Any(q => q.Id != Who && q.Alive && warded.Contains(q.Id) && P.Dist(q.At, me.At) < CrossReach);
            cross = iron ? cross + dt : Math.Max(0, cross - dt); if (cross >= CrossHold) { Release(Freed.Cross); return; }
            bool hid = me.Inside && !me.RoomLit && !me.Torch && !s.Souls.Any(q => q.Id != Who && q.Alive && P.Dist(q.At, me.At) < Lonely);
            dark = hid ? dark + dt : 0; if (dark >= DarkFor) { dark = 0; Did(Errand.Dark); }
        }

        void Look(float dt, float now, float grace, Senses s, P ghost, bool calm, ICollection<int> fit, ICollection<int> warded)
        {
            if (!Possible || Used || !calm || fit.Count < 2 || now < Math.Max(Earliest, grace + AfterGrace)) return;
            foreach (var q in s.Souls)
            {
                if (!fit.Contains(q.Id) || !q.Alive || !q.Inside || q.Hidden || q.Sanity >= Nerve || P.Dist(q.At, ghost) > Near) continue;
                if (s.Souls.Any(w => w.Alive && warded.Contains(w.Id) && P.Dist(w.At, q.At) < CrossReach)) continue;
                if (rng.NextDouble() < dt / 8) { Take(q.Id, fit); return; }
            }
        }

        void Surface() { surfaceLeft = SurfaceFor; surfaceIn = SurfaceMin + (float)rng.NextDouble() * (SurfaceMax - SurfaceMin); Say(PossessAct.Surface, Freed.None, SurfaceFor); }

        /// <summary>The one it is wearing pushes up on purpose, so the others can see. It costs them nerve.</summary>
        public bool Fight(int from, Senses s, float now)
        {
            var me = s.Souls.FirstOrDefault(q => q.Id == from); if (from != Who || me == null || now < fightAt || Surfacing) return false;
            fightAt = now + FightEvery; me.Sanity = Math.Max(0, me.Sanity - FightCost); Surface(); return true;
        }

        /// <summary>Someone has held on to a crewmate and pulled. Getting the wrong one shakes you both, and you can't try again for a while.</summary>
        public PullOut Pull(int from, int target, Senses s, float now)
        {
            var a = s.Souls.FirstOrDefault(q => q.Id == from); var b = s.Souls.FirstOrDefault(q => q.Id == target);
            if (!Known || from == Who || from == target || a == null || b == null || !a.Alive || !b.Alive || P.Dist(a.At, b.At) > PullReach + .4f) return PullOut.Nothing;
            if (again.TryGetValue(from, out var t) && now < t) return PullOut.Nothing;
            if (target == Who) { Release(Freed.Hands); return PullOut.Freed; }
            again[from] = now + AgainAfter; a.Sanity = Math.Max(0, a.Sanity - WrongCost); b.Sanity = Math.Max(0, b.Sanity - WrongCost); return PullOut.Wrong;
        }

        /// <summary>It got one of the things it wanted.</summary>
        public void Did(Errand e)
        {
            if (Who < 0) return; int i = Array.IndexOf(Errands, e); if (i < 0 || (Done & 1 << i) != 0) return;
            Done |= 1 << i; Say(PossessAct.Errand, Freed.None, i);
        }
    }

    /// <summary>What is wrong with a possessed player's voice while it surfaces: their own words, dragged low, with something under them.</summary>
    public static class VoiceWarp
    {
        public static void Apply(float[] pcm, int rate = 16000)
        {
            if (pcm == null || pcm.Length < 4) return; var was = (float[])pcm.Clone(); double w = 2 * Math.PI * 75 / rate;   // three whole turns to a frame, so the hum doesn't click
            for (int i = 0; i < pcm.Length; i++)
            {
                // Read at two thirds speed (the pitch drops), and beat it against a low hum.
                float at = i * 2f / 3; int k = (int)at; float f = at - k, low = was[k] + (was[Math.Min(was.Length - 1, k + 1)] - was[k]) * f;
                low += (was[i] - low) * Math.Max(0, 1 - (pcm.Length - 1 - i) / 64f);   // and back on their own words by the end of the frame
                float x = low * .85f + was[i] * (float)Math.Sin(w * i) * .6f;
                pcm[i] = Math.Max(-1, Math.Min(1, x));
            }
        }
    }
}

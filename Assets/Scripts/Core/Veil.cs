using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    // Sent over the network by number: only ever add to the end.
    /// <summary>The little a dead player can still do to the house.</summary>
    public enum DeadStir { Move, Breath, Blink }

    /// <summary>Why nothing happened.</summary>
    public enum Still { Yes, Resting, Spent, Crowded, Loud }

    /// <summary>One thing the dead have asked for and the house has not yet done.</summary>
    public struct Stirring { public int Player; public string Name; public DeadStir What; public float At; public int Target; }

    /// <summary>
    /// The rules for what the dead can still do. It is deliberately a very thin line back to the living: three charges
    /// that come back one a minute, a rest for each player and another for all of them together, a wait of a few seconds
    /// that nobody can time, and nothing at all while the ghost is hunting or has just left a real clue. Only the host keeps one.
    /// Players are known by name, so leaving and coming back refills nothing.
    /// </summary>
    public sealed class Veil
    {
        public const int Charges = 3;
        public const float Settle = 10, Recharge = 60, Rest = 20, Gap = 10, AfterSign = 12, MinDelay = 1.5f, MaxDelay = 5;

        sealed class Shade { public int Left = Charges; public float Ready, Next; }
        readonly Dictionary<string, Shade> dead = new Dictionary<string, Shade>();
        readonly List<Stirring> waiting = new List<Stirring>();
        readonly Random rng;
        float crowd, sign;

        public Veil(int seed) => rng = new Random(seed ^ 0x5E11);

        /// <summary>Someone has just died. Their first stir comes after they have had a moment.</summary>
        public void Died(string name, float now) { if (!dead.ContainsKey(name)) dead[name] = new Shade { Ready = now + Settle }; }

        /// <summary>The ghost left something real. The dead stay out of the way of it.</summary>
        public void Sign(float now) => sign = now + AfterSign;

        void Fill(Shade s, float now) { while (s.Left < Charges && now >= s.Next) { s.Left++; s.Next += Recharge; } }

        /// <summary>Charges left, and how long until this player may try again.</summary>
        public (int left, float wait) State(string name, float now)
        {
            if (!dead.TryGetValue(name, out var s)) return (0, 0); Fill(s, now);
            float wait = Math.Max(0, s.Ready - now); if (s.Left == 0) wait = Math.Max(wait, s.Next - now);
            return (s.Left, wait);
        }

        /// <summary>Ask for something. <paramref name="loud"/>: a hunt, a warning or the demon, when the dead can do nothing.</summary>
        public Still Ask(int player, string name, DeadStir what, int target, float now, bool loud)
        {
            Died(name, now); var s = dead[name]; Fill(s, now);
            if (loud || now < sign) return Still.Loud;
            if (waiting.Any(w => w.Name == name) || now < s.Ready) return Still.Resting;
            if (s.Left <= 0) return Still.Spent;
            if (now < crowd || waiting.Count > 0) return Still.Crowded;
            if (s.Left == Charges) s.Next = now + Recharge;
            s.Left--; s.Ready = now + Rest; float delay = MinDelay + (float)rng.NextDouble() * (MaxDelay - MinDelay); crowd = now + delay + Gap;
            waiting.Add(new Stirring { Player = player, Name = name, What = what, At = now + delay, Target = target });
            return Still.Yes;
        }

        /// <summary>What happens now. Anything that has become unsafe since it was asked for is dropped, and the charge given back.</summary>
        public List<Stirring> Due(float now, bool loud)
        {
            var due = new List<Stirring>();
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var w = waiting[i];
                if (loud || now < sign) { Back(w); waiting.RemoveAt(i); }
                else if (now >= w.At) { due.Add(w); waiting.RemoveAt(i); }
            }
            return due;
        }

        /// <summary>It came to nothing: the charge was not used.</summary>
        public void Back(Stirring w) { if (dead.TryGetValue(w.Name, out var s)) s.Left = Math.Min(Charges, s.Left + 1); }
    }
}

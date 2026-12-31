using System;

namespace Phasmo.Core
{
    /// <summary>Farm keepsakes, each usable once by the whole crew per contract.</summary>
    public enum CursedItem { SinkholePlumb, AshSifter, SupperSpike, GraveBobbin, HushGourd }

    /// <summary>Orders for the host. Visual and sound effects belong to the game.</summary>
    public enum CurseEffect
    {
        None,
        PointToLair,    // The plumb line pulls the user toward the lair.
        FollowUser,     // Instead the ghost follows the moving user.
        AshTrail,       // Mark each step the ghost takes in stove ash.
        SmotherLights,  // All carried lights go dark.
        CallToSpot,     // The ghost walks to the spike and waits there.
        SendHome,       // The ghost goes back to its lair and stays there.
        HoldSanity,     // Stop passive sanity drain for the crew.
        DoubleDrain,    // Double passive drain for the crew.
        HushCrew,       // The ghost cannot hear anyone. It can still see.
        CarryBreath,    // The ghost can hear the user anywhere, even in hiding.
        StartHunt       // Force a hunt after the indicated warning.
    }

    /// <summary>Cost and percentage chances when the user can pay in full.</summary>
    public sealed class CurseRule
    {
        public readonly string Name;
        public readonly int Cost;
        public readonly (CurseEffect Effect, int Seconds, int Percent) Gift, Twist;
        public int HuntPercent => 100 - Gift.Percent - Twist.Percent;

        internal CurseRule(string name, int cost, (CurseEffect, int, int) gift, (CurseEffect, int, int) twist)
        {
            Name = name;
            Cost = cost;
            Gift = gift;
            Twist = twist;
        }
    }

    /// <summary>One host result. Deduct SanityCost once and apply Effect for Seconds.</summary>
    public readonly struct CurseEvent
    {
        public readonly CursedItem Item;
        public readonly int User;
        public readonly P At;
        public readonly float SanityCost, Seconds;
        public readonly CurseEffect Effect;

        internal CurseEvent(CursedItem item, Soul user, float cost, CurseEffect effect, float seconds)
        {
            Item = item;
            User = user.Id;
            At = user.At;
            SanityCost = cost;
            Effect = effect;
            Seconds = seconds;
        }
    }

    /// <summary>Host rolls and tracks the crew's keepsakes for one contract.</summary>
    public sealed class Cursed
    {
        // In CursedItem order. Each outcome gives its effect, duration in seconds and percent.
        static readonly CurseRule[] rules =
        {
            new CurseRule("Sinkhole Plumb", 16, (CurseEffect.PointToLair, 15, 65), (CurseEffect.FollowUser, 20, 20)),
            new CurseRule("Ash Sifter", 12, (CurseEffect.AshTrail, 30, 60), (CurseEffect.SmotherLights, 12, 22)),
            new CurseRule("Supper Spike", 20, (CurseEffect.CallToSpot, 25, 55), (CurseEffect.SendHome, 30, 20)),
            new CurseRule("Grave Bobbin", 9, (CurseEffect.HoldSanity, 120, 60), (CurseEffect.DoubleDrain, 45, 20)),
            new CurseRule("Hush Gourd", 18, (CurseEffect.HushCrew, 45, 50), (CurseEffect.CarryBreath, 45, 20))
        };

        readonly Random rng;
        readonly bool[] spent = new bool[rules.Length];

        public Cursed(Random rng) { this.rng = rng; }

        public static CurseRule Rule(CursedItem item) =>
            (uint)item < rules.Length ? rules[(int)item] : null;

        public bool Available(CursedItem item) => Rule(item) != null && !spent[(int)item];

        /// <summary>Use after host checks reach and hunt state. A short payment guarantees a hunt.</summary>
        public CurseEvent Use(CursedItem item, Soul user)
        {
            if (!Available(item) || rng == null || user == null || !user.Alive || !user.Inside ||
                user.Id < 0 || !(user.Sanity >= 0 && user.Sanity <= 100))
                return default;

            spent[(int)item] = true;
            var rule = Rule(item);
            if (user.Sanity >= rule.Cost)
            {
                int roll = rng.Next(100);
                if (roll < rule.Gift.Percent)
                    return new CurseEvent(item, user, rule.Cost, rule.Gift.Effect, rule.Gift.Seconds);
                if (roll < rule.Gift.Percent + rule.Twist.Percent)
                    return new CurseEvent(item, user, rule.Cost, rule.Twist.Effect, rule.Twist.Seconds);
            }
            return new CurseEvent(item, user, Math.Min(user.Sanity, rule.Cost), CurseEffect.StartHunt, 1.5f);
        }
    }
}

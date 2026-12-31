using System;
namespace Phasmo.Core
{
    /// <summary>How the hand readers turn distance into a number.</summary>
    public static class Gauges
    {
        /// <summary>A surge reads in full out to half the reader's range, then falls away, so standing where it happened is enough.</summary>
        public static int Emf(int level, float distance, float range) =>
            level <= 0 || distance > range ? 0 : distance <= range * .5f ? level : Math.Max(1, (int)Math.Ceiling(level * 2 * (1 - distance / range)));
    }
}

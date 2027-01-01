using System;
namespace Phasmo.Core
{
    public partial class GhostBrain
    {
        /// <summary>It is busy inside one of the crew: no new hunt for at least this long.</summary>
        public void Occupy(float seconds) => cooldown = Math.Max(cooldown, seconds);
        /// <summary>Pulled out of someone by force, or let out when they got tired of it.</summary>
        public void Stirred(float anger) => Anger = Math.Max(0, Math.Min(100, Anger + anger));
    }
}

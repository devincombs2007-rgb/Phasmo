using System;
namespace Phasmo.Core
{
    public partial class GhostBrain
    {
        /// <summary>
        /// Something worse than it is coming up through the floor. It breaks off any hunt, keeps still and is not heard from
        /// for as long as this is called instead of Tick.
        /// </summary>
        public void Cower(float dt, Senses s)
        {
            if (Mood == Mood.Hunting || Mood == Mood.Warning) EndHunt(s);
            Mood = Mood.Resting; modeTime = Math.Max(modeTime, 8); cooldown = Math.Max(cooldown, 30); Clock += dt; surge -= dt;
            Moving = 0; Chasing = -1; humAt = -1; held = null; lureLife = 0; later.Clear(); path.Clear(); step = 0;
        }
    }
}

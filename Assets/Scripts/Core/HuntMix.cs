using System;

namespace Phasmo.Core
{
    /// <summary>What the hunt music and your heart are told about this moment.</summary>
    public struct HuntFacts
    {
        public bool Hunting, Alive, Inside, Hidden;
        /// <summary>It has stopped to listen or to check a hiding place, or it is creeping back. The hush is the warning.</summary>
        public bool Listening;
        /// <summary>Something the music must stay under right now: its footsteps, a voice, a clue.</summary>
        public bool Stepping, Speaking, Clue;
        /// <summary>Metres from you to it, and seconds since the hunt began.</summary>
        public float Distance, Since;
    }

    /// <summary>
    /// The sound of being hunted: a low bed that is there from the first second, driving music that comes up as it closes,
    /// a shriek of strings when it is nearly on you, and your heart, faster and louder the nearer it gets. The music
    /// drops out of the way of its footsteps, so you can still tell where it is.
    /// </summary>
    public static class HuntMix
    {
        public struct Levels { public float Bed, Rush, Peak, Beat, Gap; }
        /// <summary>Metres: at Near or less it is as loud as it gets, from Far on as quiet.</summary>
        public const float Near = 2, Far = 15, Opening = 2.5f, StepDuckFar = .35f, StepDuckNear = .7f;

        public static float Closeness(float distance) => float.IsNaN(distance) ? 0 : Math.Max(0, Math.Min(1, (Far - distance) / (Far - Near)));

        public static Levels At(HuntFacts f)
        {
            var o = new Levels();
            if (!f.Hunting || !f.Alive) return o;
            float c = Closeness(f.Distance);
            o.Bed = .22f + .18f * c;
            o.Rush = .12f + .46f * c;
            float t = Math.Max(0, Math.Min(1, (c - .55f) / .4f)); o.Peak = .5f * t * t * (3 - 2 * t);
            o.Beat = .3f + .6f * c; o.Gap = 1.0f - .64f * c;
            if (f.Since < Opening) o.Rush = Math.Max(o.Rush, .5f);            // the first rush, however far off it is
            if (!f.Inside) { o.Bed *= .5f; o.Rush *= .35f; o.Peak = 0; o.Beat *= .4f; }
            if (f.Listening) { o.Bed = Math.Min(o.Bed, .08f); o.Rush = Math.Min(o.Rush, .05f); o.Peak = 0; }
            if (f.Hidden)
            {
                o.Rush *= .7f; o.Peak *= .7f;
                if (f.Distance < 2.5f) { o.Beat = 1; o.Gap = .4f; o.Bed *= .5f; o.Rush *= .5f; o.Peak *= .5f; }
            }
            float under = f.Clue ? .4f : f.Speaking ? .6f : 1;
            // Far off, its steps are faint and need the room; on top of you they carry by themselves and the music can stay big.
            if (f.Stepping) under = Math.Min(under, StepDuckFar + (StepDuckNear - StepDuckFar) * c);
            o.Bed *= under; o.Rush *= under; o.Peak *= under;
            if (f.Stepping) o.Beat *= .75f;
            return o;
        }
    }
}

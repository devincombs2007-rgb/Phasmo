using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>
    /// The clock of a cutscene: shots one after another, and cues that each go off once, in order, however long a
    /// frame takes. Cutting it short drops the cues that haven't happened yet.
    /// </summary>
    public sealed class Reel
    {
        readonly float[] ends; readonly List<(float at, Action go)> cues = new List<(float, Action)>(); int next;
        public float Time { get; private set; }
        public float Length => ends[ends.Length - 1];
        public bool Done => Time >= Length;

        public Reel(params float[] shots)
        {
            if (shots == null || shots.Length == 0) throw new ArgumentException("a reel needs a shot");
            ends = new float[shots.Length]; float t = 0;
            for (int i = 0; i < shots.Length; i++) { if (!(shots[i] > 0)) throw new ArgumentException("a shot needs some time"); ends[i] = t += shots[i]; }
        }

        /// <summary>Do something when the clock passes this moment. Cues at the same moment run in the order given.</summary>
        public Reel At(float time, Action go)
        {
            int i = cues.Count; while (i > next && cues[i - 1].at > time) i--;
            cues.Insert(i, (time, go)); return this;
        }

        public int Shot { get { int i = 0; while (i < ends.Length - 1 && Time >= ends[i]) i++; return i; } }
        float Start(int shot) => shot == 0 ? 0 : ends[shot - 1];
        /// <summary>Seconds into the current shot, and how far through it from 0 to 1.</summary>
        public float Into => Time - Start(Shot);
        public float U { get { int s = Shot; return Clamp((Time - Start(s)) / (ends[s] - Start(s))); } }

        public void Advance(float dt)
        {
            if (!(dt > 0) || Done) return;
            Time = Math.Min(Length, Time + dt);
            while (next < cues.Count && cues[next].at <= Time + .0001f) cues[next++].go();
        }
        public void Cut() { Time = Length; next = cues.Count; }

        static float Clamp(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        /// <summary>Slow out of one place and slow into the next.</summary>
        public static float Ease(float u) { u = Clamp(u); return u * u * (3 - 2 * u); }
        /// <summary>0 before "from", 1 after "to", straight between.</summary>
        public static float Ramp(float t, float from, float to) => to <= from ? (t >= to ? 1 : 0) : Clamp((t - from) / (to - from));
    }

    /// <summary>
    /// Hold a button to skip. It only counts once the button has been seen up, so the press that got you here, or one
    /// you were already mashing when it caught you, doesn't throw the scene away.
    /// </summary>
    public sealed class SkipHold
    {
        public const float Need = .45f;
        bool released; float held;
        public float Progress => Math.Min(1, held / Need);
        /// <summary>Call every frame. True once it has been held long enough.</summary>
        public bool Tick(bool down, float dt)
        {
            if (!(dt > 0)) return false;
            if (!down) { released = true; held = Math.Max(0, held - dt * 3); return false; }
            if (!released) return false;
            held += dt; if (held < Need - .0001f) return false;
            released = false; return true;
        }
    }
}

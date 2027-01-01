using System;

namespace Phasmo.Core
{
    /// <summary>Mix categories for the farmhouse, investigators and ghost.</summary>
    public enum Cue
    {
        Ambience, Music, OwnSteps, House, Tool, GhostNear, GhostSteps, HuntWarning,
        Voice, Radio, Evidence, PrivateScare
    }

    /// <summary>Prioritizes warning sounds, communication and clues over the background.</summary>
    public sealed class SoundRules
    {
        const int Count = (int)Cue.PrivateScare + 1;
        const float Duck = .24f;
        readonly float[] gains = new float[Count];
        float speech, clue, scare, quiet, still, stride;
        bool hunt;

        public SoundRules()
        {
            for (int i = 0; i < Count; i++) gains[i] = 1;
        }

        static bool Protected(Cue cue) => cue == Cue.GhostSteps || cue == Cue.HuntWarning ||
            cue == Cue.Voice || cue == Cue.Evidence;

        // Refresh these holds while a clip or voice is still playing.
        public void Heard(Cue cue, float loudness)
        {
            if (!(loudness > 0) || float.IsInfinity(loudness)) return;
            switch (cue)
            {
                case Cue.GhostSteps: stride = .55f; break;
                case Cue.Evidence: clue = 1.25f; break;
                case Cue.Voice:
                case Cue.Radio: speech = .4f; break;
                case Cue.PrivateScare:
                    if (loudness >= .7f && !hunt && clue <= 0 && speech <= 0 && (scare > 0 || quiet <= 0))
                    {
                        scare = .15f;
                        quiet = 2.15f;
                    }
                    break;
            }
        }

        /// <summary>The house holds its breath: background and music drop to nothing. Clues, voices and warnings don't.</summary>
        public void Still(float seconds) { if (seconds > 0 && !float.IsInfinity(seconds)) still = Math.Max(still, Math.Min(seconds, 12)); }
        /// <summary>Whatever the silence was waiting for has happened.</summary>
        public void Break() => still = 0;

        /// <summary>Something that has to be heard is going on: a clue, a hunt, a scare or a held silence. Small talk waits.</summary>
        public bool Busy => hunt || clue > 0 || quiet > 0 || still > 0;

        public bool Allow(Cue cue)
        {
            if ((uint)cue >= Count) return false;
            if (Protected(cue)) return true;
            if (cue == Cue.PrivateScare) return !hunt && clue <= 0 && speech <= 0 && quiet <= 0 && still <= 0;
            if (cue == Cue.Radio) return true;
            return quiet <= 0 && (clue <= 0 || cue == Cue.Tool);
        }

        /// <summary>For what isn't turned down by category, such as the hunt music: what it should be getting under.</summary>
        public bool Stepping => stride > 0;
        public bool Speaking => speech > 0;
        public bool Clue => clue > 0;

        public float Gain(Cue cue) => (uint)cue < Count ? gains[(int)cue] : 0;

        public void Tick(float dt, bool hunting, bool hiding, float ghostDistance)
        {
            if (!(dt >= 0) || float.IsInfinity(dt)) dt = 0;
            hunt = hunting;
            speech = Math.Max(0, speech - dt);
            clue = Math.Max(0, clue - dt);
            scare = Math.Max(0, scare - dt);
            quiet = Math.Max(0, quiet - dt);
            still = Math.Max(0, still - dt);
            stride = Math.Max(0, stride - dt);
            bool close = ghostDistance >= 0 && ghostDistance < 4;
            float down = (float)(1 - Math.Exp(-dt / .025));
            float up = (float)(1 - Math.Exp(-dt / .32));
            for (int i = 0; i < Count; i++)
            {
                var cue = (Cue)i;
                if (Protected(cue)) continue;
                float goal = 1;
                if (cue == Cue.PrivateScare)
                {
                    if (hunt || speech > 0 || clue > 0 || (quiet > 0 && scare <= 0)) goal = 0;
                }
                else if (cue != Cue.Radio)
                {
                    if (quiet > 0) goal = 0;
                    else if (clue > 0) goal = .1f;
                    else if (speech > 0) goal = .35f;
                    else if (hiding || close) goal = .55f;
                }
                else if (clue > 0) goal = .35f;

                if (still > 0 && (cue == Cue.Ambience || cue == Cue.Music)) goal = 0;
                if (hunt) goal = Math.Min(goal, Duck);
                float value = gains[i] + (goal - gains[i]) * (goal < gains[i] ? down : up);
                // The hunt ceiling applies even on its first tick, before the release ramp.
                if (hunt) value = Math.Min(value, Duck);
                gains[i] = value < .0001f ? 0 : value;
            }
        }
    }
}

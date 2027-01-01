using System;

namespace Phasmo.Core
{
    /// <summary>
    /// What a mouth does with the voice coming out of it: open on each syllable, shut in the gaps, rounder for "oo"
    /// and wider for "ee". It goes by how loud this voice usually gets, so a quiet headset still moves its mouth.
    /// </summary>
    public sealed class LipSync
    {
        const float Silence = .015f;   // under this is the room, not a word
        const float Usual = .07f;      // the least that counts as somebody's loudest, so hiss never becomes it
        float peak = Usual, aim;

        /// <summary>0 shut, 1 as wide as it goes.</summary>
        public float Open { get; private set; }
        /// <summary>-1 rounded, as in "oo"; 1 stretched, as in "ee".</summary>
        public float Spread { get; private set; }

        public void Shut() { aim = 0; Open = 0; Spread = 0; }

        /// <summary>Call once a frame with the voice's loudness and brightness as they are now (see VoiceTap).</summary>
        public void Step(float dt, float loud, float bright)
        {
            if (!(dt > 0)) return;
            loud = loud > 0 ? Math.Min(loud, 1) : 0;                       // NaN counts as silence
            peak = loud > peak ? peak + (loud - peak) * Ease(dt, .05f) : Math.Max(Usual, peak - peak * Ease(dt, 5));
            float gate = Math.Max(Silence, peak * .14f), want = 0, shape = 0;
            if (loud > gate)
            {
                want = (float)Math.Pow(Math.Min(1, (loud - gate) / (peak * .9f - gate)), .8);
                if (bright > .8f) { want *= .35f; shape = .5f; }           // "s", "sh", "f": teeth nearly together
                else if (bright > 0) shape = Math.Max(-1, Math.Min(1, (float)Math.Log(bright / .09f) / 1.25f));
            }
            // Quick to open, a little slower to close, and eased twice so it never starts or stops dead.
            aim += (want - aim) * Ease(dt, want > aim ? .025f : .045f);
            Open += (aim - Open) * Ease(dt, .02f);
            Spread += (shape - Spread) * Ease(dt, .07f);
            if (want == 0 && Open < .02f) { aim = 0; Open = 0; }
        }

        static float Ease(float dt, float seconds) => 1 - (float)Math.Exp(-dt / seconds);
    }
}

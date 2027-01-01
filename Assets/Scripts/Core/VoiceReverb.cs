using System;

namespace Phasmo.Core
{
    /// <summary>
    /// The room around a teammate's voice. Unity's reverb zones can't be trusted with a sound made in code (the voice
    /// is multiplied in at the last moment), so each voice gets a small echo of its own: four combs and two all-passes.
    /// Nothing is allocated after it is built, because it runs on the sound card's thread.
    /// </summary>
    public sealed class VoiceReverb
    {
        static readonly float[] CombTimes = { .0297f, .0371f, .0411f, .0437f }, PassTimes = { .0050f, .0017f };
        readonly float[][] combs, passes; readonly int[] combAt = new int[4], passAt = new int[2]; readonly float[] low = new float[4], feed = new float[4];
        readonly int rate; float wet, wantWet, decay = .5f; float quiet = 1e9f;

        public VoiceReverb(int outRate)
        {
            rate = Math.Max(8000, outRate);
            combs = new float[4][]; for (int i = 0; i < 4; i++) combs[i] = new float[Math.Max(1, (int)(CombTimes[i] * rate))];
            passes = new float[2][]; for (int i = 0; i < 2; i++) passes[i] = new float[Math.Max(1, (int)(PassTimes[i] * rate))];
            Set(0, decay);
        }

        /// <summary>From the game's thread: how much echo (0 to 1) and how long it takes to die away, in seconds.</summary>
        public void Set(float amount, float seconds)
        {
            wantWet = float.IsNaN(amount) ? 0 : Math.Max(0, Math.Min(1, amount));
            decay = float.IsNaN(seconds) ? .5f : Math.Max(.1f, Math.Min(6, seconds));
            for (int i = 0; i < 4; i++) feed[i] = (float)Math.Pow(10, -3.0 * combs[i].Length / rate / decay);
        }

        /// <summary>Adds the echo to what is about to be played, in place.</summary>
        public void Process(float[] data, int channels)
        {
            if (data == null || channels < 1) return;
            float loud = 0; for (int i = 0; i < data.Length; i++) { float a = data[i] < 0 ? -data[i] : data[i]; if (a > loud) loud = a; }
            if (loud > 1e-5f) quiet = 0; else quiet += data.Length / (float)(channels * rate);
            // Nothing said for longer than the tail lasts, or no echo wanted: leave the buffers alone.
            if (quiet > decay * 1.5f || wantWet <= 0 && wet < .001f) { wet = wantWet; return; }
            int frames = data.Length / channels; float step = (wantWet - wet) / Math.Max(1, frames);
            for (int f = 0; f < frames; f++)
            {
                int at = f * channels; float dry = 0; for (int c = 0; c < channels; c++) dry += data[at + c]; dry /= channels;
                float sum = 0;
                for (int i = 0; i < 4; i++)
                {
                    var line = combs[i]; float v = line[combAt[i]]; sum += v;
                    low[i] = v + (low[i] - v) * .35f;                           // each bounce loses some top
                    line[combAt[i]] = dry + low[i] * feed[i]; if (++combAt[i] >= line.Length) combAt[i] = 0;
                }
                float o = sum * .25f;
                for (int i = 0; i < 2; i++)
                {
                    var line = passes[i]; float v = line[passAt[i]]; float into = o + v * .5f; line[passAt[i]] = into; o = v - into * .5f; if (++passAt[i] >= line.Length) passAt[i] = 0;
                }
                wet += step; for (int c = 0; c < channels; c++) data[at + c] += o * wet;
            }
        }
    }
}

using System;

namespace Phasmo.Core
{
    /// <summary>
    /// The last thing in the chain: whatever all the sounds add up to, nothing leaves above the ceiling. It turns the whole
    /// mix down the instant a peak would cross it and lets go gently, so a scream over thunder is loud and never crackles.
    /// </summary>
    public sealed class Limiter
    {
        public const float Ceiling = .94f, Release = .25f;
        float gain = 1;
        /// <summary>The gain now applied, 1 when idle.</summary>
        public float Gain => gain;

        public void Process(float[] data, int channels, int rate)
        {
            if (data == null || channels < 1 || rate < 1000) return;
            float back = (float)(1 - Math.Exp(-1.0 / (Release * rate)));
            for (int i = 0; i + channels <= data.Length; i += channels)
            {
                float peak = 0;
                for (int c = 0; c < channels; c++)
                {
                    float v = data[i + c]; if (float.IsNaN(v) || float.IsInfinity(v)) data[i + c] = v = 0;
                    float a = v < 0 ? -v : v; if (a > peak) peak = a;
                }
                gain += (1 - gain) * back;
                if (peak * gain > Ceiling) gain = Ceiling / peak;
                for (int c = 0; c < channels; c++) data[i + c] *= gain;
            }
        }
    }
}

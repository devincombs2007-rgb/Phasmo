using System;

namespace Phasmo.Core
{
    /// <summary>Streaming mono headset conversion and speech level before automatic gain.</summary>
    public sealed class MicFilter
    {
        const int Radius = 64, Taps = 2 * Radius + 1, Phases = 256;
        readonly float[] history = new float[2 * Taps];
        readonly float[] kernel;
        readonly int source, target, window;
        readonly float slew;
        readonly double b, a1, a2;
        double z1, z2;
        int head, samples, attack, hold;
        long phase;
        float last, energy, detail, floor, hiss, gain, desired;
        public float Level { get; private set; }
        public bool Talking => hold > 0;

        public MicFilter(int inRate, int outRate = 16000)
        {
            if (inRate < 1000 || outRate < 1000) throw new ArgumentOutOfRangeException();
            source = inRate;
            target = outRate;
            window = (int)(((long)target + 50) / 100);
            // Second-order Butterworth high-pass before estimating gain.
            double k = Math.Tan(Math.PI * 80 / target);
            b = 1 / (1 + Math.Sqrt(2) * k + k * k);
            a1 = 2 * (k * k - 1) * b;
            a2 = (1 - Math.Sqrt(2) * k + k * k) * b;
            slew = (float)(1 - Math.Exp(-1.0 / (.06 * target)));
            if (source != target) kernel = MakeKernel(.45 * Math.Min(1, (double)target / source));
            Reset();
        }

        // Blackman-windowed sinc. Each row delays the sampling instant by a fraction
        // of one input sample. A fixed 64-sample latency keeps the filter causal.
        static float[] MakeKernel(double cutoff)
        {
            var bank = new float[(Phases + 1) * Taps];
            for (int p = 0; p <= Phases; p++)
            {
                double sum = 0;
                int row = p * Taps;
                for (int i = 0; i < Taps; i++)
                {
                    double x = i - Radius - (double)p / Phases;
                    double a = Math.PI * x / Radius;
                    double w = Math.Abs(x) >= Radius ? 0 : .42 + .5 * Math.Cos(a) + .08 * Math.Cos(2 * a);
                    double v = x == 0 ? 2 * cutoff : Math.Sin(2 * Math.PI * cutoff * x) / (Math.PI * x);
                    bank[row + i] = (float)(w * v);
                    sum += w * v;
                }
                for (int i = 0; i < Taps; i++) bank[row + i] /= (float)sum;
            }
            return bank;
        }

        public void Reset()
        {
            Array.Clear(history, 0, history.Length);
            head = samples = attack = hold = 0;
            phase = 0;
            z1 = z2 = 0;
            Level = last = energy = detail = 0;
            floor = hiss = .00025f;
            gain = desired = 1;
        }

        /// <summary>The player's own sensitivity setting. Peaks are rounded off, so turning it up never squares them.</summary>
        public static float Boost(float v, float gain) => Limit(v * gain);
        static float Limit(float x)
        {
            float excess = Math.Abs(x) - .8f;
            if (excess <= 0) return x;
            float soft = .8f + excess / (1 + 5 * excess);
            return x < 0 ? -soft : soft;
        }

        public int MaxOutput(int inputCount) => inputCount <= 0 ? 0 :
            (int)Math.Min(int.MaxValue, ((long)inputCount * target + source - 1) / source);

        // Reject a short destination before consuming any input, so the block can be retried.
        public int Process(float[] input, int offset, int count, float[] output)
        {
            if (input == null || output == null || offset < 0 || count <= 0 ||
                offset > input.Length - count || (phase + (long)count * target) / source > output.Length ||
                (input == output && target > source)) return 0;
            int written = 0;
            for (int i = offset; i < offset + count; i++)
            {
                float v = input[i];
                if (float.IsNaN(v) || float.IsInfinity(v)) v = 0;
                v = Math.Max(-1, Math.Min(1, v));
                if (kernel == null) { output[written++] = Clean(v); continue; }

                if (--head < 0) head = Taps - 1;
                history[head] = history[head + Taps] = v;
                phase += target;
                while (phase >= source)
                {
                    phase -= source;
                    int row = (int)((phase * Phases + target / 2) / target) * Taps;
                    float value = 0;
                    for (int k = 0; k < Taps; k++) value += history[head + k] * kernel[row + k];
                    output[written++] = Clean(value);
                }
            }
            return written;
        }

        float Clean(float v)
        {
            double y = b * v + z1;
            z1 = z2 - 2 * b * v - a1 * y;
            z2 = b * v - a2 * y;
            float high = (float)y;
            energy += high * high;
            float diff = high - last;
            detail += diff * diff;
            last = high;
            if (++samples == window) Measure();

            gain += (desired - gain) * slew;
            return Limit(high * gain);
        }

        // Track both total power and bright consonants above low fan rumble.
        // The slower upward path still catches up to a sustained new background.
        static float Track(float noise, float rms)
        {
            float rate = rms < noise ? .25f : rms > noise * 1.5f ? .014f : .09f;
            return Math.Max(.00025f, noise + (rms - noise) * rate);
        }

        void Measure()
        {
            float rms = (float)Math.Sqrt(energy / samples);
            float bright = (float)Math.Sqrt(detail / samples);
            samples = 0;
            energy = detail = 0;
            bool above = rms > floor * 1.55f + .00055f || bright > hiss * 1.7f + .00055f;
            floor = Track(floor, rms);
            hiss = Track(hiss, bright);
            attack = above ? Math.Min(2, attack + 1) : 0;
            if (attack == 2) hold = 40;
            else if (hold > 0) hold--;
            float speech = above ? Math.Min(1, Math.Max(rms - floor, (bright - hiss) * .5f) * 8) : 0;
            Level += (speech - Level) * (speech > Level ? .55f : .1f);
            if (Level < .00001f) Level = 0;
            if (above) desired = Math.Max(.45f, Math.Min(4, .14f / Math.Max(.001f, rms)));
            else if (!Talking) desired = 1;
        }
    }
}

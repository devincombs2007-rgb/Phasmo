using System;
using Phasmo.Core;

static class MicFilterTests
{
    static float Tone(int i, int hz, int rate) => (float)Math.Sin(2 * Math.PI * hz * i / rate);

    static double Power(int rate, int hz)
    {
        var f = new MicFilter(rate);
        var x = new float[rate];
        var y = new float[f.MaxOutput(x.Length)];
        for (int i = 0; i < x.Length; i++) x[i] = .2f * Tone(i, hz, rate);
        int n = f.Process(x, 0, x.Length, y);
        double sum = 0;
        for (int i = n / 2; i < n; i++) sum += y[i] * y[i];
        return Math.Sqrt(2 * sum / n);
    }

    public static void Run(Action<bool, string> ok)
    {
        foreach (int rate in new[] { 16000, 24000, 44100, 48000 })
        {
            var f = new MicFilter(rate);
            var x = new float[1001];
            var y = new float[f.MaxOutput(997)];
            long total = 0;
            for (int i = 0; i < rate * 60;)
            {
                int count = Math.Min(rate * 60 - i, i % 2 == 0 ? 997 : 317);
                total += f.Process(x, 3, count, y);
                i += count;
            }
            ok(total == 960000, rate + " exact minute");
            double rms = Power(rate, 1000);
            ok(rms > .1 && rms < .18, rate + " 1 kHz survives");
        }
        ok(Power(48000, 10000) < .0003, "10 kHz rejected before decimation");
        ok(Power(16000, 10) < .03, "subsonic rumble attenuated");

        var mic = new MicFilter(16000);
        var block = new float[160];
        var output = new float[160];
        var rng = new Random(31);
        void Frame(bool whisper)
        {
            for (int i = 0; i < block.Length; i++)
                block[i] = .024f * Tone(i, 200, 16000) + .002f * (float)(rng.NextDouble() - .5)
                    + (whisper ? .009f * Tone(i, 1800, 16000) : 0);
            mic.Process(block, 0, block.Length, output);
        }
        for (int i = 0; i < 200; i++) Frame(false);
        ok(!mic.Talking && mic.Level < .001f, "learned the fan");
        for (int i = 0; i < 4; i++) Frame(true);
        ok(mic.Talking && mic.Level > 0, "quiet consonant over fan by 40 ms");
        for (int i = 0; i < 35; i++) Frame(false);
        ok(mic.Talking, "holds between words");
        for (int i = 0; i < 10; i++) Frame(false);
        ok(!mic.Talking, "releases over fan");
        for (int i = 0; i < 220; i++) Frame(true);
        ok(!mic.Talking, "new steady background cannot latch gate");
        mic.Reset();
        ok(!mic.Talking && mic.Level == 0, "mic restart");
        Array.Fill(block, 1f);
        block[0] = float.NaN;
        block[1] = float.NegativeInfinity;
        block[2] = float.MaxValue;
        mic.Process(block, 0, 160, output);
        ok(Array.TrueForAll(output, v => Math.Abs(v) < 1), "bounded and finite");
        ok(mic.Process(null, 0, 1, output) == 0 && mic.Process(block, 1, 160, output) == 0,
            "bad capture block ignored");

        var split = new MicFilter(44100);
        var whole = new MicFilter(44100);
        var input = new float[4410];
        for (int i = 0; i < input.Length; i++) input[i] = Tone(i, 1000, 44100);
        var reference = new float[1600];
        whole.Process(input, 0, input.Length, reference);
        int pos = 0;
        bool same = true;
        for (int i = 0; i < input.Length; i++)
            if (split.Process(input, i, 1, output) == 1) same &= output[0] == reference[pos++];
        ok(same && pos == reference.Length, "one-sample calls preserve phase and history");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) split.Process(block, 0, 160, output);
        ok(GC.GetAllocatedBytesForCurrentThread() == before, "no streaming allocations");
    }
}

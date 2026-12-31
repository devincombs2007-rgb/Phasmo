using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;

/// <summary>Voice from microphone frame to sound card over a bad link: loss, reorder, stalls.</summary>
static class VoiceLinkTests
{
    const int Out = 48000, Block = 1024;                       // a typical sound card
    static byte[] Tone(int frame)
    {
        var pcm = new float[VoiceCodec.Frame];
        for (int i = 0; i < pcm.Length; i++) pcm[i] = .4f * MathF.Sin((frame * VoiceCodec.Frame + i) * .12f);
        return VoiceCodec.Encode(pcm, 0, pcm.Length);
    }

    // Plays seconds of output, delivering each packet when its time comes. Returns the left channel.
    static List<float> Play(JitterBuffer buffer, List<(double at, ushort seq, byte[] data)> packets, double seconds, Action<double> watch = null)
    {
        var tap = new VoiceTap(buffer); var heard = new List<float>(); var queue = packets.OrderBy(p => p.at).ToList(); int next = 0;
        var block = new float[Block * 2];
        for (double now = 0; now < seconds; now += (double)Block / Out)
        {
            while (next < queue.Count && queue[next].at <= now) { buffer.Push(queue[next].seq, VoiceCodec.Decode(queue[next].data)); next++; }
            for (int i = 0; i < block.Length; i += 2) { block[i] = 1; block[i + 1] = .25f; }      // panned left by the engine
            tap.Apply(block, 2, Out);
            for (int i = 0; i < block.Length; i += 2) heard.Add(block[i]);
            watch?.Invoke(now);
            if (block.Where((v, i) => i % 2 == 1).Zip(block.Where((v, i) => i % 2 == 0), (r, l) => Math.Abs(r - l * .25f)).Max() > 1e-6f) throw new Exception("panning lost");
        }
        return heard;
    }

    static double Loud(List<float> a, double from, double to) => Math.Sqrt(a.Skip((int)(from * Out)).Take((int)((to - from) * Out)).Select(v => (double)v * v).DefaultIfEmpty().Average());

    public static void Run(Action<bool, string> ok)
    {
        // clean link: sound starts quickly and lasts as long as it was spoken
        var clean = Enumerable.Range(0, 50).Select(n => (n * .04, (ushort)n, Tone(n))).ToList();
        var b = new JitterBuffer(); var heard = Play(b, clean, 3);
        int first = heard.FindIndex(v => Math.Abs(v) > .05f), last = heard.FindLastIndex(v => Math.Abs(v) > .05f);
        ok(first > 0 && first < .15 * Out, $"voice starts within 150 ms ({first * 1000 / Out} ms)");
        ok(Math.Abs((last - first) / (double)Out - 2) < .2 && b.Lost <= 3, $"two seconds in, two seconds out ({(last - first) / (double)Out:0.00})");
        ok(Math.Abs(Loud(heard, .5, 1.5) - .4 / Math.Sqrt(2)) < .05, "level survives the trip");

        // 15% loss, up to 90 ms of jitter, sequence numbers rolling over
        var rng = new Random(4); var rough = new List<(double, ushort, byte[])>();
        for (int n = 0; n < 250; n++) if (rng.Next(100) >= 15) rough.Add((n * .04 + rng.NextDouble() * .09, unchecked((ushort)(65500 + n)), Tone(n)));
        b = new JitterBuffer(); int worst = 0; heard = Play(b, rough, 10.6, _ => worst = Math.Max(worst, b.Delay));
        ok(b.Lost > 0 && b.Lost < 75 && worst <= 6, $"lossy link: {b.Lost} of 250 concealed, delay {worst} frames");
        int quiet = 0; for (double t = .5; t < 9.5; t += .04) if (Loud(heard, t, t + .04) < .03) quiet++;
        ok(quiet < 45, $"lossy link stays intelligible: {quiet} of 225 frames near silent");

        // the link freezes for 800 ms then dumps everything at once, while the speaker keeps talking
        var stall = new List<(double, ushort, byte[])>();
        for (int n = 0; n < 150; n++) stall.Add((n * .04 >= 1 && n * .04 < 1.8 ? 1.8 : n * .04, (ushort)n, Tone(n)));
        b = new JitterBuffer(); heard = Play(b, stall, 8);
        last = heard.FindLastIndex(v => Math.Abs(v) > .05f);
        ok(last / (double)Out < 6.35, $"delay from a stall is shed, not carried (ended at {last / (double)Out:0.00}s, spoken until 6.00s)");

        // a stolen voice is forgotten when its owner leaves
        var mem = new VoiceMemory(); for (int c = 0; c < 3; c++) { for (int i = 0; i < 20; i++) mem.Add(2, Tone(i), .2f); for (int i = 0; i < 12; i++) mem.Add(2, new byte[4], 0); }
        ok(mem.Known.Contains(2), "voice kept"); mem.Forget(2); ok(mem.Known.Count == 0 && mem.Steal(2) == null, "voice forgotten on leaving");
    }
}

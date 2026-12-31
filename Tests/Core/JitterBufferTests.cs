using System;
using Phasmo.Core;

static class JitterBufferTests
{
    static float[] Pcm(float x)
    {
        var a = new float[64];
        Array.Fill(a, x);
        return a;
    }

    public static void Run(Action<bool, string> ok)
    {
        var b = new JitterBuffer(64, 2, 4);
        var a = Pcm(1);
        b.Read(a);
        ok(!b.Active && Array.TrueForAll(a, x => x == 0), "empty read clears destination");
        b.Push(0, Pcm(.2f));
        b.Push(65535, Pcm(.1f));
        b.Push(0, Pcm(.9f));
        var x = new float[91];
        b.Read(x);
        ok(x[63] == .1f && x[90] == .2f, "reorder across wrap and ignore duplicate");
        b.Push(65535, Pcm(-1));
        b.Push(2, Pcm(-.5f));
        b.Read(new float[37]);
        b.Read(a);
        ok(b.Lost == 1 && b.Delay == 3 && a[0] > .19f && a[63] > 0 && a[63] < .15f,
            "one missing packet fades and raises delay");
        b.Push(3, Pcm(.3f));
        b.Read(a);
        ok(b.Lost == 1 && a[63] < .1f, "extra buffering does not charge another loss");
        b.Push(4, Pcm(.4f));
        b.Read(a);
        ok(Math.Abs(a[0]) < .1f && a[63] == -.5f, "soft recovery at expected sequence");
        for (ushort i = 5; i < 140; i++)
        {
            b.Push(i, Pcm(.1f));
            b.Read(a);
        }
        ok(b.Delay == 2 && b.Lost == 1, "stable stream sheds excess latency");
        b.Read(new float[1024]);
        ok(!b.Active, "idle after tail");
        b.Push(32000, Pcm(.7f));
        b.Read(a);
        ok(a[63] == 0, "prefill after idle");
        b.Read(a);
        ok(a[63] == .7f, "single packet utterance not stranded");
        b.Reset();
        b.Push(2, null);
        b.Push(3, new float[7]);
        b.Read(null);
        ok(!b.Active && b.Delay == 2 && b.Lost == 0, "reset and malformed input");

        var c = new JitterBuffer(64, 1, 1);
        var input = Pcm(.6f);
        c.Push(41, input);
        input[63] = -.3f;
        c.Read(a);
        ok(a[63] == .6f, "copies producer memory");
        c.Push(42, input);
        c.Read(new float[15]);
        c.Reset();
        c.Read(a);
        ok(Array.TrueForAll(a, v => v == 0), "reset discards partial playout");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (ushort i = 0; i < 400; i++) { c.Push(i, input); c.Read(a); }
        ok(GC.GetAllocatedBytesForCurrentThread() == before, "steady push/read allocation");
    }
}

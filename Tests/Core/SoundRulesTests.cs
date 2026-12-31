using System;
using Phasmo.Core;

static class SoundRulesTests
{
    public static void Run(Action<bool, string> ok)
    {
        var mix = new SoundRules();
        mix.Heard(Cue.Voice, .001f);
        ok(!mix.Allow(Cue.PrivateScare), "even a quiet voice blocks a scare immediately");
        mix.Tick(.41f, false, false, 7);
        ok(mix.Allow(Cue.PrivateScare), "voice hold expires");
        mix.Heard(Cue.Radio, .8f);
        ok(!mix.Allow(Cue.PrivateScare), "walkie speech blocks scare");
        mix.Tick(.5f, false, true, 1);
        mix.Heard(Cue.Evidence, .2f);
        mix.Tick(.16f, false, true, 1);
        ok(!mix.Allow(Cue.PrivateScare) && mix.Gain(Cue.Evidence) == 1 &&
            mix.Gain(Cue.Music) < .12f && !mix.Allow(Cue.House), "clue gets room");
        mix.Tick(2, false, false, 10);
        mix.Heard(Cue.PrivateScare, .8f);
        mix.Tick(.1f, false, false, 10);
        mix.Heard(Cue.PrivateScare, 1);
        mix.Tick(.5f, false, false, 10);
        ok(mix.Gain(Cue.Ambience) == 0 && mix.Gain(Cue.Music) == 0 && mix.Gain(Cue.PrivateScare) == 0 &&
            !mix.Allow(Cue.PrivateScare) && !mix.Allow(Cue.House), "quiet after a loud scare");
        ok(mix.Allow(Cue.Evidence) && mix.Allow(Cue.Voice), "quiet preserves clues and chat");
        mix.Tick(1.6f, false, false, 10);
        ok(!mix.Allow(Cue.PrivateScare), "last loud sample extends quiet");
        mix.Tick(.1f, false, false, 10);
        ok(mix.Allow(Cue.PrivateScare) && mix.Gain(Cue.Ambience) > 0 &&
            mix.Gain(Cue.Ambience) < .5f, "gradual return");

        mix = new SoundRules();
        bool safe = true;
        foreach (float dt in new[] { 0, .001f, .016f, .5f, float.NaN, float.PositiveInfinity })
        {
            mix.Tick(dt, true, true, 2);
            safe &= !mix.Allow(Cue.PrivateScare);
            foreach (Cue cue in Enum.GetValues(typeof(Cue)))
            {
                float g = mix.Gain(cue);
                bool key = cue == Cue.Voice || cue == Cue.HuntWarning || cue == Cue.GhostSteps || cue == Cue.Evidence;
                safe &= g >= 0 && g <= 1 && (key ? g >= .8f && mix.Allow(cue) : g <= .8 * Math.Pow(10, -.5));
                mix.Heard(cue, 1);
            }
        }
        ok(safe, "first and subsequent hunt ticks protect information by at least 10 dB");
        ok(!mix.Allow((Cue)99) && mix.Gain((Cue)99) == 0, "invalid cue");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            mix.Heard(Cue.Voice, .1f);
            mix.Tick(.016f, i % 2 == 0, true, 1);
            mix.Allow(Cue.House);
            mix.Gain(Cue.Music);
        }
        ok(before == GC.GetAllocatedBytesForCurrentThread(), "allocation-free mix");
    }
}

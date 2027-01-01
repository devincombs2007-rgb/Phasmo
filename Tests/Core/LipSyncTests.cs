using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;

/// <summary>Mouths: open on syllables and shut in silence, and fed by what is really being played.</summary>
static class LipSyncTests
{
    const float Frame = 1 / 120f;

    static List<float> Play(LipSync lips, float seconds, Func<float, float> loud, float bright = .09f, float dt = Frame)
    {
        var open = new List<float>();
        for (float t = 0; t < seconds; t += dt) { lips.Step(dt, loud(t), bright); open.Add(lips.Open); }
        return open;
    }

    public static void Run(Action<bool, string> ok)
    {
        var lips = new LipSync();
        ok(Play(lips, 1, t => 0).All(o => o == 0), "shut with nothing said");
        ok(Play(lips, 2, t => .012f).All(o => o == 0), "the noise of a room doesn't move it");

        var word = Play(lips, .3f, t => .14f);
        ok(word[(int)(.1f / Frame)] > .6f, "open within a tenth of a second: " + word[(int)(.1f / Frame)]);
        ok(Enumerable.Range(1, word.Count - 1).All(i => Math.Abs(word[i] - word[i - 1]) < .25f), "never jumps");
        var after = Play(lips, .4f, t => 0);
        ok(after[(int)(.2f / Frame)] < .05f && after.Last() == 0, "shut again just after the voice stops: " + after[(int)(.2f / Frame)]);

        // Talking: five syllables a second with a dip between each.
        var talk = Play(new LipSync(), 2, t => t % .2f < .12f ? .13f : .01f);
        var late = talk.Skip(talk.Count / 2).ToList();
        ok(late.Max() > .6f && late.Min() < .3f, $"opens on each syllable and closes between: {late.Min():0.00} to {late.Max():0.00}");
        int opens = 0; for (int i = 1; i < late.Count; i++) if (late[i - 1] < .4f && late[i] >= .4f) opens++;
        ok(opens == 5, "once a syllable, no fluttering: " + opens);

        ok(Play(new LipSync(), .4f, t => .045f).Max() > .4f, "a quiet headset still moves its mouth");
        var shouted = new LipSync(); Play(shouted, 1, t => .4f);
        ok(Play(shouted, .3f, t => .1f).Last() < .45f, "after shouting, ordinary talk opens less");
        Play(shouted, 15, t => 0); ok(Play(shouted, .3f, t => .1f).Last() > .8f, "until the shout is forgotten");

        var slow = Play(new LipSync(), .4f, t => .14f, .09f, 1 / 20f);
        ok(Math.Abs(slow.Last() - Play(new LipSync(), .4f, t => .14f).Last()) < .05f, "the same at 20 frames a second");
        var odd = new LipSync(); odd.Step(0, 1, 1); odd.Step(Frame, float.NaN, float.NaN); ok(odd.Open == 0, "nonsense in, shut");
        odd.Step(.1f, .2f, float.NaN); ok(odd.Open > 0 && odd.Spread == 0, "no brightness, no shape");

        float Shape(float bright) { var l = new LipSync(); Play(l, .5f, t => .14f, bright); return l.Spread; }
        ok(Shape(.02f) < -.6f && Math.Abs(Shape(.09f)) < .1f && Shape(.4f) > .6f, $"oo rounds, ah rests, ee stretches: {Shape(.02f):0.00} {Shape(.09f):0.00} {Shape(.4f):0.00}");
        var hiss = new LipSync(); ok(Play(hiss, .5f, t => .14f, 1.5f).Max() < .45f, "a hiss hardly opens it");
        lips.Step(.2f, .2f, .3f); lips.Shut(); ok(lips.Open == 0 && lips.Spread == 0, "shut at once when told");

        Tap(ok);
    }

    /// <summary>What the sound card is given is what gets measured.</summary>
    static void Tap(Action<bool, string> ok)
    {
        var buffer = new JitterBuffer(); var tap = new VoiceTap(buffer); ushort seq = 0;
        float[] Tone(float amp, float hz) => Enumerable.Range(0, VoiceCodec.Frame).Select(i => amp * (float)Math.Sin(i * 2 * Math.PI * hz / VoiceCodec.Rate)).ToArray();
        // 40 ms packets arriving as the card asks in its own sizes.
        (float loud, float bright) Hear(float[] frame, int samples)
        {
            var data = new float[samples * 2]; double due = 0;
            for (int n = 0; n < 40; n++)
            {
                due -= samples / 48000.0; if (due <= 0) { due += .04; if (frame != null) buffer.Push(seq++, frame); }
                Array.Fill(data, 1f); tap.Apply(data, 2, 48000);
            }
            return (tap.Loudness, tap.Brightness);
        }
        ok(tap.Loudness == 0 && tap.Beats == 0, "nothing before anything plays");
        var low = Hear(Tone(.2f, 300), 1024);
        ok(Math.Abs(low.loud - .141f) < .03f, "loudness of a tone: " + low.loud);
        int beats = tap.Beats; ok(beats == 40, "counts each time the card asks");
        var high = Hear(Tone(.2f, 2000), 1024);
        ok(high.bright > low.bright * 5 && low.bright < .05f && high.bright > .3f, $"tells a hum from an edge: {low.bright:0.000} {high.bright:0.000}");
        var small = Hear(Tone(.2f, 300), 128);
        ok(Math.Abs(small.loud - .141f) < .03f, "the same with a card that asks for little: " + small.loud);
        var gone = Hear(null, 1024);
        ok(gone.loud == 0 && gone.bright == 0, "silence once the packets stop");
    }
}

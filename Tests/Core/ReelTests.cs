using System;
using System.Collections.Generic;
using Phasmo.Core;
static class ReelTests
{
    public static void Run(Action<bool, string> ok)
    {
        var order = new List<string>(); var r = new Reel(2, 1, 3);
        r.At(2.5f, () => order.Add("c")).At(0, () => order.Add("a")).At(.5f, () => order.Add("b")).At(2.5f, () => order.Add("d")).At(6, () => order.Add("end"));
        ok(r.Length == 6 && r.Shot == 0 && r.U == 0 && !r.Done, "starts at the first shot");
        r.Advance(0); r.Advance(-1); r.Advance(float.NaN); ok(r.Time == 0 && order.Count == 0, "no time, nothing happens");
        r.Advance(.25f); ok(string.Join("", order) == "a", "a cue at the start goes on the first tick");
        r.Advance(.25f); r.Advance(.25f); ok(string.Join("", order) == "ab", "once each");
        for (int i = 0; i < 27; i++) r.Advance(.05f); ok(r.Shot == 1 && r.Into > 0 && r.Into < .2f && r.U > 0 && r.U < .2f, "moved on to the second shot " + r.Time);
        r.Advance(100); ok(r.Done && r.Time == 6 && r.Shot == 2 && r.U == 1, "a long hitch stops at the end");
        ok(string.Join(",", order) == "a,b,c,d,end", "and still runs every cue, in order: " + string.Join(",", order));
        r.Advance(1); ok(order.Count == 5, "nothing after the end");

        int shots = 0; var cut = new Reel(4); cut.At(1, () => shots++).At(3, () => shots++); cut.Advance(1.5f); cut.Cut(); cut.Advance(5);
        ok(cut.Done && shots == 1, "cutting it drops what hadn't happened");
        bool threw = false; try { new Reel(); } catch (ArgumentException) { threw = true; } ok(threw, "an empty reel is refused");
        threw = false; try { new Reel(1, 0); } catch (ArgumentException) { threw = true; } ok(threw, "so is a shot with no time");

        ok(Reel.Ease(-1) == 0 && Reel.Ease(2) == 1 && Math.Abs(Reel.Ease(.5f) - .5f) < .001f, "easing");
        ok(Reel.Ramp(1, 2, 3) == 0 && Reel.Ramp(4, 2, 3) == 1 && Math.Abs(Reel.Ramp(2.5f, 2, 3) - .5f) < .001f && Reel.Ramp(2, 2, 2) == 1, "ramps");

        var s = new SkipHold(); bool skipped = false;
        for (int i = 0; i < 60; i++) skipped |= s.Tick(true, .05f); ok(!skipped && s.Progress == 0, "a button already down does nothing");
        s.Tick(false, .05f); for (int i = 0; i < 5; i++) skipped |= s.Tick(true, .05f); ok(!skipped && s.Progress > .3f, "a tap is not enough");
        for (int i = 0; i < 20; i++) s.Tick(false, .05f); ok(s.Progress == 0, "letting go drains it");
        int frames = 0; while (!s.Tick(true, .05f) && frames < 100) frames++; ok(frames >= 7 && frames <= 10, "held long enough, it skips " + frames);
        ok(!s.Tick(true, .05f), "and only says so once");
        ok(!s.Tick(true, 0), "a frozen frame counts for nothing");
    }
}

using System;
using Phasmo.Core;
static class TutorialTests
{
    public static void Run(Action<bool, string> ok)
    {
        var t = new Tutorial(); var f = new TutorialFacts();
        void Run1(float seconds) { for (float s = 0; s < seconds; s += .05f) t.Update(f, .05f); }
        Run1(30); ok(t.Step == 0 && !t.Done, "waits for the player");
        f.Turned = 100; t.Update(f, .05f); ok(t.Ticked && t.Step == 0, "ticks a step off"); Run1(1.5f); ok(t.Step == 1 && !t.Ticked, "then moves on");
        f.Hunting = true; t.Update(f, .05f); ok(t.Text == Tutorial.HuntText, "hunt advice takes over"); f.Walked = 9; Run1(20); ok(t.Step == 1, "lessons wait out a hunt");
        f.Hunting = false; Run1(3);
        ok(t.Step == 2, "carries on after the hunt");
        f.Holding = f.Used = f.Torch = true; Run1(5); ok(t.Step == 5, "skips what was already done " + t.Step);
        f.Inside = f.Asked = f.Journal = f.Marked = true; Run1(60); ok(t.Done && t.Text == null, "finishes " + t.Step);
        var u = new Tutorial(); u.Update(f, 0); ok(u.Step == 0, "paused time does nothing"); u.Skip(); ok(u.Done, "can be skipped");
        var all = new TutorialFacts { Turned = 999, Walked = 99, Holding = true, Used = true, Torch = true, Inside = true, Journal = true, Marked = true, Asked = true };
        var v = new Tutorial(); float took = 0; while (!v.Done && took < 60) { v.Update(all, .05f); took += .05f; }
        ok(v.Done && took < 25, "a player who knows it all is left alone quickly " + took);
    }
}

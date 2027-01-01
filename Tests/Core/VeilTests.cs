using System;
using System.Linq;
using Phasmo.Core;

/// <summary>What the dead can do, and how little of it.</summary>
static class VeilTests
{
    public static void Run(Action<bool, string> ok)
    {
        var v = new Veil(5); v.Died("Ben", 100);
        ok(v.State("Ben", 100).left == Veil.Charges && v.State("Ben", 100).wait > 0, "a moment before the first stir");
        ok(v.Ask(1, "Ben", DeadStir.Move, 3, 101, false) == Still.Resting, "nothing straight after dying");
        float t = 100 + Veil.Settle;
        ok(v.Ask(1, "Ben", DeadStir.Move, 3, t, true) == Still.Loud, "nothing during a hunt");
        ok(v.Ask(1, "Ben", DeadStir.Move, 3, t, false) == Still.Yes, "the first stir");
        ok(v.State("Ben", t).left == Veil.Charges - 1, "it cost a charge");
        ok(v.Due(t + Veil.MinDelay - .1f, false).Count == 0, "never at once, so it can't be timed");
        var due = v.Due(t + Veil.MaxDelay, false);
        ok(due.Count == 1 && due[0].What == DeadStir.Move && due[0].Target == 3 && due[0].Player == 1, "then it happens");
        ok(v.Ask(1, "Ben", DeadStir.Blink, 0, t + 1, false) == Still.Resting, "a rest between two");
        v.Died("Cat", 0);
        ok(v.Ask(2, "Cat", DeadStir.Breath, 0, t + 6, false) == Still.Crowded, "the dead share one thin line: two of them are no faster than one");

        // No more than the three charges and then one a minute, however hard a crew of dead try.
        var w = new Veil(9); var who = new[] { "A", "B", "C" }; foreach (var n in who) w.Died(n, 0); int made = 0, tries = 0; float last = -99, closest = 999;
        for (float now = 0; now < 600; now += .25f)
        {
            foreach (var n in who) { tries++; w.Ask(0, n, DeadStir.Blink, 0, now, false); }
            foreach (var d in w.Due(now, false)) { made++; if (last >= 0) closest = Math.Min(closest, now - last); last = now; }
        }
        ok(made <= who.Length * (Veil.Charges + 10), $"{made} stirs in ten minutes from three of the dead");
        ok(closest >= Veil.Gap - .5f, "never two close together: " + closest);
        var one = new Veil(9); one.Died("A", 0); int alone = 0; for (float now = 0; now < 600; now += .25f) { one.Ask(0, "A", DeadStir.Blink, 0, now, false); alone += one.Due(now, false).Count; }
        ok(alone >= 8 && alone <= 13, "one a minute after the first three: " + alone);

        // A clue silences them, and what was on its way is dropped and handed back.
        var x = new Veil(2); x.Died("A", 0); ok(x.Ask(0, "A", DeadStir.Move, 1, 20, false) == Still.Yes, "asked");
        x.Sign(20.5f); ok(x.Due(30, false).Count == 0 && x.State("A", 30).left == Veil.Charges, "dropped by a clue, charge back");
        ok(x.Ask(0, "A", DeadStir.Move, 1, 45, false) == Still.Yes, "and fine once it has passed");
        x.Sign(46); x.Due(46, false); ok(x.Ask(0, "A", DeadStir.Move, 1, 70, false) == Still.Yes, "asked again");
        ok(x.Due(80, true).Count == 0 && x.State("A", 80).left == Veil.Charges, "a hunt drops it too");
        var y = new Veil(2); y.Died("A", 0); y.Ask(0, "A", DeadStir.Move, 1, 20, false); y.Sign(21); ok(y.Ask(0, "A", DeadStir.Move, 1, 25, false) == Still.Loud, "nothing right after a clue");
        // Leaving and coming back refills nothing.
        y.Due(40, false); var left = y.State("A", 40).left; y.Died("A", 41); ok(y.State("A", 41).left == left, "coming back keeps what was left");
    }
}

using System;
using Phasmo.Core;
static class TroubleLogTests
{
    public static void Run(Action<bool, string> ok)
    {
        ok(TroubleLog.RunningAsApp(1L << 30) && !TroubleLog.RunningAsApp(5L << 30) && !TroubleLog.RunningAsApp(0), "1 GB is an app, 5 GB a game, unknown is let through");
        ok(TroubleLog.Line("one\r\ntwo") == "one" && TroubleLog.Line(null) == "" && TroubleLog.Line(new string('x', 500)).Length == 180, "errors are cut to one line");

        var t = new TroubleLog();
        t.Add("Missing sound", false, 1); ok(!t.BootFailed(60), "a complaint while loading is not a failure");
        t.Add("NullReferenceException", true, 61); ok(!t.BootFailed(63), "a crash gets a moment to prove harmless");
        ok(t.BootFailed(61 + TroubleLog.BootGrace + 1), "a crash and no title screen is a failure");
        t.Woke = t.Ready = true; ok(!t.BootFailed(999), "loading that finished after all is not a failure");
        ok(t.Note(62) == null, "nothing from loading is noted once in");

        var half = new TroubleLog { Ready = true }; ok(half.BootFailed(1), "the second half ran but the first never finished");
        var hung = new TroubleLog(); ok(!hung.BootFailed(TroubleLog.BootPatience - 1) && hung.BootFailed(TroubleLog.BootPatience + 1), "loading that never ends is a failure");

        var p = new TroubleLog { Woke = true, Ready = true };
        p.Add("once", true, 10); ok(p.Note(11) != null && p.Note(10 + TroubleLog.NoteTime + 1) == null && p.Repeating(10.1) == null, "a single crash is noted briefly");
        for (int i = 0; i < TroubleLog.Burst; i++) p.Add("every frame", true, 30 + i * .016);
        ok(p.Repeating(30.4) != null && p.Repeating(30.4).Text == "every frame", "a crash every frame is reported");
        ok(p.Repeating(40) == null, "and drops away once it stops");
        for (int i = 0; i < 60; i++) p.Add("now and then", true, 100 + i * 5); ok(p.Repeating(100 + 59 * 5) == null, "a rare repeat is not a storm");
        int noted = 0; for (int i = 0; i < 10; i++) { double at = 1000 + i * 20; p.Add("new " + i, true, at); var n = p.Note(at + 1); if (n != null && n.Text == "new " + i) noted++; }
        ok(noted == 0, "after a few notes it stops nagging");

        var full = new TroubleLog();
        for (int i = 0; i < TroubleLog.Keep; i++) full.Add("crash " + i, true, i);
        full.Add("complaint", false, 20); ok(full.Entries.Count == TroubleLog.Keep && full.Entries[0].Text == "crash 0", "complaints don't push crashes out");
        full.Add("late crash", true, 21); ok(full.Entries.Count == TroubleLog.Keep && full.Entries[TroubleLog.Keep - 1].Text == "late crash", "a new crash still gets in");
    }
}

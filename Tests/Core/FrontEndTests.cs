using System;
using System.Linq;
using Phasmo.Core;
static class FrontEndTests
{
    public static void Run(Action<bool, string> ok)
    {
        var a = new Settings { InvertX = true, MicOn = false, ColourSafe = true, LeftDead = .3f, RightDead = .05f, SubSize = 2, SubBack = 0 };
        var b = Settings.Parse(a.ToText());
        ok(b.ToText() == a.ToText() && b.InvertX && !b.MicOn && b.ColourSafe && b.LeftDead == .3f && b.RightDead == .05f && b.SubSize == 2 && b.SubBack == 0, "new settings round trip");
        var old = Settings.Parse("lookx=1.5;subtitles=2;");
        ok(old.MicOn && old.SubBack == 1 && old.LeftDead == Settings.DeadDefault && !old.ColourSafe, "a save from before these settings keeps their defaults");
        var c = Settings.Parse("leftdead=9;rightdead=-1;subsize=7;subback=-3");
        ok(c.LeftDead == Settings.DeadMax && c.RightDead == Settings.DeadMin && c.SubSize == 2 && c.SubBack == 0, "new settings clamp");
        float d = Settings.DeadDefault;
        for (int i = 0; i < 30; i++) d = Settings.Step(d, 1, Settings.DeadStep, Settings.DeadMin, Settings.DeadMax);
        for (int i = 0; i < 11; i++) d = Settings.Step(d, -1, Settings.DeadStep, Settings.DeadMin, Settings.DeadMax);
        ok(Math.Abs(d - Settings.DeadDefault) < .0001f, "dead zone steps come back to the default");

        float x, y;
        Stick.Shape(.1f, -.05f, .125f, out x, out y); ok(x == 0 && y == 0, "drift inside the dead zone is ignored");
        Stick.Shape(1, 0, .2f, out x, out y); ok(Math.Abs(x - 1) < .0001f && y == 0, "full tilt is still full");
        Stick.Shape(0, -.2001f, .2f, out x, out y); ok(y < 0 && y > -.01f, "movement starts from nothing at the edge of the dead zone");
        Stick.Shape(.6f, .6f, .2f, out x, out y); ok(Math.Abs(x - y) < .0001f && x > 0, "direction is kept");
        Stick.Shape(float.NaN, 1, .2f, out x, out y); ok(x == 0 && y == 0, "a broken reading does nothing");
        Stick.Shape(3, 4, .2f, out x, out y); ok(Math.Abs(Math.Sqrt(x * x + y * y) - 1) < .0001f, "never past full");

        var keys = new[] { "a", "b", "c" };
        ok(ListFocus.Keep(keys, null, 1) == 1 && ListFocus.Keep(keys, "b", 1) == 1, "focus stays put");
        ok(ListFocus.Keep(new[] { "new", "a", "b" }, "b", 1) == 2, "focus follows its row when a game appears above it");
        ok(ListFocus.Keep(new[] { "a" }, "c", 2) == 0 && ListFocus.Keep(new string[0], "a", 5) == 0 && ListFocus.Keep(keys, "gone", -4) == 0, "focus is never outside the list");

        // The case page: everything can be reached, nothing goes out of range.
        foreach (int names in new[] { 1, 2, 10, 11, 12 })
        {
            const int clues = 6; var seen = new System.Collections.Generic.HashSet<int> { 0 }; var todo = new System.Collections.Generic.Queue<int>(); todo.Enqueue(0); bool inside = true;
            while (todo.Count > 0)
            {
                int at = todo.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int to = CaseGrid.Move(at, dx, dy, clues, names); if (to < 0 || to >= clues + names) { inside = false; continue; }
                    if (seen.Add(to)) todo.Enqueue(to);
                }
            }
            ok(inside && seen.Count == clues + names, "every entry on the case page can be reached with " + names + " ghosts");
        }
        ok(CaseGrid.Move(2, 1, 0, 6, 11) == 8 && CaseGrid.Move(8, 1, 0, 6, 11) == 14 && CaseGrid.Move(14, -1, 0, 6, 11) == 8 && CaseGrid.Move(8, -1, 0, 6, 11) == 2, "left and right keep the same height on the page");
    }
}

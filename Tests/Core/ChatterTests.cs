using System;
using System.IO;
using System.Linq;
using Phasmo.Core;
static class ChatterTests
{
    public static void Run(Action<bool, string> ok)
    {
        var dir = AppContext.BaseDirectory; while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets", "Resources"))) dir = Path.GetDirectoryName(dir);
        var missing = Chatter.Lines.Where(l => !File.Exists(Path.Combine(dir, "Assets", "Resources", "Audio", "vo_" + l.id + ".wav"))).Select(l => l.id).ToList();
        ok(missing.Count == 0, "every line has a recording: " + string.Join(",", missing));
        var others = Enumerable.Range(1, Cast.Models.Length - 1).SelectMany(n => Chatter.Lines.Select(l => Cast.Clip(n, l.id))).Where(c => !File.Exists(Path.Combine(dir, "Assets", "Resources", "Audio", c + ".wav"))).ToList();
        ok(others.Count == 0, "and everyone else has said it too: " + string.Join(",", others));
        ok(Chatter.Lines.Select(l => l.id).Distinct().Count() == Chatter.Lines.Length, "no line is listed twice");

        var c = new Chatter();
        foreach (Moment m in Enum.GetValues(typeof(Moment))) ok(new Chatter().Pick(m, 0) != null, "there is something to say for " + m);
        ok(c.Pick(Moment.Enter, 0) == "enter1" && c.Pick(Moment.Enter, 500) == null, "he says he's in once a job");
        ok(c.Pick(Moment.Seen, 4) == null && c.Pick(Moment.Seen, 11) == "seen1", "he doesn't talk over himself");
        ok(c.Pick(Moment.Hunt, 12) == "hunt1", "but a hunt can't wait");
        ok(c.Pick(Moment.Hunt, 20) == null && c.Pick(Moment.Hunt, 50) == "hunt2", "and he varies it");
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;

static class GearTests
{
    public static void Run(Action<bool, string> ok)
    {
        var all = (Gear[])Enum.GetValues(typeof(Gear));
        ok(all.All(g => GearBook.Name(g).Length > 0 && GearBook.Verb(g).Length > 0), "every piece of gear has a name and a verb");
        { var l = GearBook.Loadout(); ok(all.Where(g => !GearBook.IsKeepsake(g) && !GearBook.IsHoly(g)).All(l.Contains) && !l.Any(GearBook.IsKeepsake) && !l.Any(GearBook.IsHoly) && all.Count(GearBook.IsKeepsake) == Enum.GetValues(typeof(CursedItem)).Length && l.Length <= 28 && l.Count(g => g == Gear.Pills) == 4, "the van carries one of everything, pills for four, and fits the two tables"); }
        ok(GearBook.NeedsFloor(Gear.Salt) && !GearBook.Placed(Gear.Salt) && GearBook.Placed(Gear.Tripod) && !GearBook.Placed(Gear.Photo), "what gets set down");
        ok(GearBook.NeedsFlame(Gear.Candle) && GearBook.NeedsFlame(Gear.Smoke) && !GearBook.NeedsFlame(Gear.Lighter), "what needs the lighter");

        // photographs
        ok(PhotoBook.Stars(2, 5) == 3 && PhotoBook.Stars(5, 5) == 2 && PhotoBook.Stars(2, 30) == 1 && PhotoBook.Stars(20, 0) == 0 && PhotoBook.Stars(2, 60) == 0 && PhotoBook.Stars(float.NaN, 0) == 0, "closer and better centred is worth more stars");
        var best = PhotoBook.Best(new[] { new Sighting(Subject.Salt, 1, 2), new Sighting(Subject.Ghost, 9, 25), new Sighting(Subject.Writing, 50, 0) });
        ok(best.What == Subject.Ghost, "the ghost beats a pile of salt");
        ok(PhotoBook.Best(new Sighting[0]).What == Subject.Nothing, "an empty picture is nothing");
        var book = new PhotoBook();
        book.Add(Subject.Ghost, 3, 0, out var a); book.Add(Subject.Ghost, 3, 1, out var b); book.Add(Subject.Ghost, 3, 2, out var c);
        ok(a.Pay > 0 && b.Pay == a.Pay / 2 && c.Pay == 0 && book.Total == a.Pay + b.Pay, "repeat pictures pay less and then nothing");
        for (int i = 0; i < 20; i++) book.Add(Subject.Salt, 1, 0, out _);
        ok(book.Left == 0 && book.Shots.Count == PhotoBook.Film && !book.Add(Subject.Ghost, 3, 0, out _), "the film runs out");
        var junk = new PhotoBook(); junk.Add(Subject.Ghost, 0, 0, out var d); junk.Add(Subject.Nothing, 3, 0, out var e);
        ok(d.What == Subject.Nothing && d.Pay == 0 && e.Stars == 0 && junk.Total == 0 && !junk.Add((Subject)99, 3, 0, out _), "bad claims pay nothing");

        // motion sensor and listening post
        var at = new P(5, 5);
        ok(Sensors.InBeam(at, 0, new P(5, 7)) && !Sensors.InBeam(at, 0, new P(5, 3)) && !Sensors.InBeam(at, 0, new P(8, 5)) && Sensors.InBeam(at, 90, new P(8, 5)) && !Sensors.InBeam(at, 0, new P(5, 11)), "a motion sensor only sees in front of itself");
        ok(Sensors.Loudness(Act.Knock, 1, true) > Sensors.Loudness(Act.Knock, 1, false) && Sensors.Loudness(Act.Knock, 1, true) > Sensors.Loudness(Act.Knock, 6, true) && Sensors.Loudness(Act.Knock, 20, true) == 0 && Sensors.Loudness(Act.Show, 0, true) == 0 && Sensors.Loudness(Act.StartHunt, 0, true) <= 1, "a listening post hears near things best");
        var m = new ActivityMeter(); ok(m.Level == 0, "quiet house"); m.Add(Act.Knock); ok(m.Level >= 3, "a knock moves the needle"); m.Add(Act.StartHunt); ok(m.Level == 10, "a hunt pins it");
        for (int i = 0; i < 600; i++) m.Tick(.1f);
        ok(m.History.Max() >= 9, "the trace remembers the hunt"); for (int i = 0; i < 900; i++) m.Tick(.1f);
        ok(m.Level == 0 && m.History.Last() == 0, "it settles again");

        // procedural gear faces outward
        foreach (var (s, name) in new[] { (Shape.Box(.13f, .085f, .05f, .01f), "box"), (Shape.Box(.05f, .05f, .05f, 0), "sharp box"), (Shape.Box(.04f, .2f, .02f, .05f), "over-rounded box"), (Shape.Turned(16, 0, 0, .03f, 0, .03f, .07f, .02f, .08f, 0, .08f), "turned part") })
        {
            int wrong = 0;
            for (int i = 0; i < s.Tris.Count; i += 3)
            {
                int p = s.Tris[i], q = s.Tris[i + 1], r = s.Tris[i + 2];
                float ax = s.Pos[q * 3] - s.Pos[p * 3], ay = s.Pos[q * 3 + 1] - s.Pos[p * 3 + 1], az = s.Pos[q * 3 + 2] - s.Pos[p * 3 + 2], bx = s.Pos[r * 3] - s.Pos[p * 3], by = s.Pos[r * 3 + 1] - s.Pos[p * 3 + 1], bz = s.Pos[r * 3 + 2] - s.Pos[p * 3 + 2];
                // For these convex shapes the face must point away from the middle.
                float cx = s.Pos[p * 3] + s.Pos[q * 3] + s.Pos[r * 3], cy = s.Pos[p * 3 + 1] + s.Pos[q * 3 + 1] + s.Pos[r * 3 + 1], cz = s.Pos[p * 3 + 2] + s.Pos[q * 3 + 2] + s.Pos[r * 3 + 2];
                if (name == "turned part") cy -= .12f;
                if ((ay * bz - az * by) * cx + (az * bx - ax * bz) * cy + (ax * by - ay * bx) * cz < -1e-12f) wrong++;
            }
            ok(s.Tris.Count > 30 && wrong == 0 && s.Pos.Concat(s.Nor).Concat(s.Uv).All(v => !float.IsNaN(v)), name + " faces outward (" + wrong + " wrong)");
        }
    }
}

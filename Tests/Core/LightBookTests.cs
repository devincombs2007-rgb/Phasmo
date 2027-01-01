using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class LightBookTests
{
    public static void Run(Action<bool, string> ok)
    {
        // The reader's glow follows its highest lamp, and gets brighter the worse it is.
        ok(LightBook.Emf(0).G > LightBook.Emf(0).R && LightBook.Emf(2).G > LightBook.Emf(2).R, "quiet EMF is green");
        ok(LightBook.Emf(3).R > LightBook.Emf(3).B && LightBook.Emf(3).G > .5f, "EMF three is amber");
        ok(LightBook.Emf(5).R > LightBook.Emf(5).G * 4, "EMF five is red");
        for (int e = 1; e <= 5; e++) ok(LightBook.Emf(e).Power >= LightBook.Emf(e - 1).Power, "EMF brightness rises at " + e);
        ok(LightBook.UvSpill.B > LightBook.UvSpill.R && LightBook.UvSpill.R > LightBook.UvSpill.G, "UV is purple");
        // Nothing small is bright enough to light the way, so the dark stays dark.
        var small = new List<Lum> { LightBook.Thermometer(true), LightBook.Thermometer(false), LightBook.Radio(true), LightBook.Radio(false), LightBook.Camcorder, LightBook.Photo, LightBook.UvSpill, LightBook.MotionTrip, LightBook.SensorIdle, LightBook.Listener, LightBook.Record, LightBook.Ember(0) };
        for (int e = 0; e <= 5; e++) small.Add(LightBook.Emf(e));
        foreach (var l in small) ok(l.Power > 0 && l.Power <= .25f && l.Range <= 2.5f, "small light stays small: " + l.Power + " " + l.Range);
        ok(LightBook.Ember(0).Power > LightBook.Ember(20).Power && LightBook.Ember(31).Power == 0, "the coal dies");

        // Only so many flames cast shadows, and they are the nearest ones.
        var d = new List<float> { 8, 2, 30, 4, 9.5f, 1 }; var got = new bool[d.Count];
        LightBook.Nearest(d, got, 2, 9); ok(got.SequenceEqual(new[] { false, true, false, false, false, true }), "two nearest flames");
        LightBook.Nearest(d, got, 10, 9); ok(got.Count(x => x) == 4, "only those within reach");
        LightBook.Nearest(new List<float>(), new bool[0], 2, 9); ok(true, "no flames");

        // Bounced light: weaker from dark surfaces and from far off, never negative, never a floodlight.
        ok(LightBook.Bounce(34, .3f, 2, true) > LightBook.Bounce(34, .03f, 2, true), "dark walls throw less back");
        ok(LightBook.Bounce(34, .3f, 2, true) < LightBook.Bounce(34, .3f, 2, false), "less when the screen bounce is running");
        ok(LightBook.Bounce(34, .3f, 12, false) == 0 && LightBook.Bounce(0, .3f, 2, false) == 0, "none from far or from nothing");
        ok(LightBook.Bounce(34, .3f, 8, false) < LightBook.Bounce(34, .3f, 3, false), "fades with distance");
        ok(LightBook.Bounce(1000, 1, 1, false) <= 1.1f, "capped");
        ok(LightBook.RoomFill(4.3f, .09f) > 0 && LightBook.RoomFill(4.3f, .3f) <= 4.3f * .16f, "room fill is a share of the lamp");
        var t = LightBook.Tinted((1, 1, 1), LightBook.Albedo("wallpaper_red")); ok(t.r == 1 && t.g < t.r && t.b < t.r, "red paper bounces red");
        t = LightBook.Tinted((1, 1, 1), LightBook.Albedo("nothing like this")); ok(t.r <= 1 && t.g <= 1 && t.b <= 1 && t.r > 0, "unknown surface is safe");

        // Every floor and wall on both maps has a colour on file.
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        foreach (var file in new[] { "house.json", "Maps/ward.json" })
        {
            var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/" + file), new JsonSerializerOptions { IncludeFields = true });
            foreach (var r in h.rooms) ok(LightBook.Knows(r.wall) && LightBook.Knows(r.floor), file + " " + r.name + ": " + r.wall + " / " + r.floor);
        }
    }
}

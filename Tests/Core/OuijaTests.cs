using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class OuijaTests
{
    public static void Run(Action<bool, string> ok)
    {
        var who = new GhostIdentity(new Random(4));
        var b = new Ouija(9);
        ok(b.Ask("is anyone there", 0, who, "Cellar") == null, "nothing moves with no hand on it");
        ok(b.Sit(0) && !b.Sit(0) && b.Sit(1), "fingers on");
        var a = b.Ask("what is your name", 0, who, "Kitchen").Value;
        ok(a.Ask == BoardAsk.Name && a.Word == who.First.ToUpperInvariant() && b.Open > 15, "it tells its name and the door opens");
        ok(b.Ask("where are you", 1, who, "Root Cellar").Value.Word == "ROOT CELLAR", "and where it is");
        ok(!b.Lift(1) && b.Open < 60, "one of two can leave");
        float before = b.Open; ok(b.Lift(0) && b.Open == Math.Min(100, before + Ouija.Unsaid), "the last one to leave without goodbye pays for it");

        var c = new Ouija(3); c.Sit(0); c.Ask("how old are you", 0, who, "Hallway");
        float open = c.Open; var bye = c.Ask("goodbye", 0, who, null).Value;
        ok(bye.Closed && bye.Word == "GOODBYE" && c.Open < open && !c.Lift(0), "goodbye closes it");

        var d = new Ouija(5); d.Sit(0); int n = 0; var words = new List<string>();
        while (d.Open < Ouija.Full && n++ < 30) words.Add(d.Ask("are you a demon", 0, who, "Cellar").Value.Word);
        ok(n >= 3 && n <= 4, "asking after demons opens it fast: " + n);
        ok(words.Any(w => w == "BELOW" || w == "ASHMAW"), "and it says so: " + string.Join(",", words));
        var e = new Ouija(6); e.Sit(0); int m = 0; while (e.Open < Ouija.Full && m++ < 30) e.Ask("is anyone there", 0, who, "Cellar");
        ok(m >= 6, "gentle questions take a long while: " + m);
        var f = new Ouija(7); f.Sit(0); while (f.Open < Ouija.Refuses) f.Ask("show yourself", 0, who, "Cellar");
        var no = f.Ask("goodbye", 0, who, null).Value; var yes = f.Ask("good bye", 0, who, null).Value;
        ok(no.Refused && no.Word == "NO" && yes.Closed, "wide open it refuses once");
        ok(Ouija.Stage(0) == 0 && Ouija.Stage(35) == 1 && Ouija.Stage(70) == 2 && Ouija.Stage(90) == 3 && Ouija.Stage(100) == 4, "three warnings before the top");

        foreach (var q in Ouija.Questions) ok(Ouija.Read(q, who) != BoardAsk.Other, "the board understands '" + q + "'");
        foreach (var say in Ouija.Spoken) { ok(Ouija.Read(say, who) != BoardAsk.Other, "heard " + say); ok(Speech.Phrases.Contains(say), "recognizer listens for " + say); }
        var marks = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789".Select(ch => ch.ToString()).Concat(new[] { "YES", "NO", "GOODBYE" }).Select(Ouija.Mark).ToList();
        bool apart = true; for (int i = 0; i < marks.Count; i++) for (int j = i + 1; j < marks.Count; j++) apart &= Math.Abs(marks[i].x - marks[j].x) + Math.Abs(marks[i].y - marks[j].y) > .11f;
        ok(apart && marks.All(p => Math.Abs(p.x) <= .9f && Math.Abs(p.y) <= .9f), "every mark has its own place on the board");
        ok(string.Join("", Ouija.Stops("LET ME IN")) == "LETMEIN" && Ouija.Stops("YES").Count == 1, "spelling");

        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        for (int seed = 0; seed < 40; seed++)
        {
            var (cross, water) = JobSetup.Wards(seed, h); var keeps = JobSetup.Keepsakes(seed, h);
            ok((cross.X != water.X || cross.Z != water.Z) && keeps.All(k => k.X != cross.X || k.Z != cross.Z) && keeps.All(k => k.X != water.X || k.Z != water.Z), "wards get their own shelves, seed " + seed);
            var spot = JobSetup.BoardSpot(seed, h, nav); ok(nav.Walkable(spot) && h.RoomAt(spot.x, spot.z) != null && nav.Path(new P(7, .6f), spot).Count > 0, "board can be reached, seed " + seed);
        }
    }
}

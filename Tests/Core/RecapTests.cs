using System;
using System.Linq;
using Phasmo.Core;

static class RecapTests
{
    public static void Run(Action<bool, string> ok)
    {
        var r = new Recap(); string Name(int i) => "P" + i;
        r.Add(65, RecapKind.Hunt); r.Add(70, RecapKind.Hid, 1); r.Add(71, RecapKind.Death, 0); r.Add(72, RecapKind.Death, 0); r.Add(80, RecapKind.HuntOver);
        r.Add(90, RecapKind.Sign, 1, (int)Evidence.KillingCold); r.Add(95, RecapKind.Sign, 1, (int)Evidence.KillingCold);
        r.Add(99, RecapKind.Keepsake, 1, (int)CursedItem.HushGourd); r.Add(100, RecapKind.Photo, 1, (int)Subject.Ghost); r.Add(101, RecapKind.Photo, 1, (int)Subject.Salt); r.Add(102, RecapKind.PowerCut);
        r.Sample(0, 4, 1.5f, true, true); r.Sample(1, 9, 6, true, true); r.Sample(1, 5, .1f, true, false);
        var lines = r.Lines(Name);
        ok(r.Count == 9 && lines.Count == 9 && lines[0] == "01:05   It started hunting" && lines[2] == "01:11   P0 died", "a readable night, each death and sign once");
        ok(lines.Any(l => l.Contains("used the hush gourd")) && lines.Any(l => l.Contains("Killing Cold")) && lines.Any(l => l.Contains("picture: the ghost")), "keepsakes, signs and pictures are named");
        var awards = r.Awards();
        ok(awards.Any(a => a.Title == "Closest call" && a.Player == 0) && awards.Any(a => a.Title == "Ran the most" && a.Player == 1), "awards go to who earned them, and the dead earn nothing after");
        ok(awards.Any(a => a.Title == "Last one standing" && a.Player == 1) && awards.Any(a => a.Title == "Shutterbug" && a.Player == 1), "survivor and photographer");

        var back = Recap.FromText(r.ToText());
        ok(back.Lines(Name).SequenceEqual(lines) && back.Awards().SequenceEqual(awards), "the crew gets the same story");
        bool safe = true; var rng = new Random(5); var good = r.Pack();
        for (int n = 0; n < 2000; n++)
        {
            var bad = n % 2 == 0 ? (byte[])good.Clone() : new byte[rng.Next(300)];
            if (n % 2 == 0) for (int k = 0; k < 4; k++) bad[rng.Next(bad.Length)] = (byte)rng.Next(256); else rng.NextBytes(bad);
            try { var x = Recap.Unpack(bad); x.Lines(Name); x.Awards(); } catch (Exception) { safe = false; }
        }
        ok(safe && Recap.Unpack(null).Count == 0 && Recap.FromText("%%%").Count == 0 && Recap.FromText(null).Count == 0, "bad bytes never throw");

        var full = new Recap();
        for (int i = 0; i < 400; i++) full.Add(i, RecapKind.Hid, i % 4);
        full.Add(401, RecapKind.Death, 2); full.Add(402, RecapKind.Hunt);
        ok(full.Count == Recap.Capacity && full.Lines(Name).Any(l => l.EndsWith("P2 died")) && full.Lines(Name).Last().EndsWith("It started hunting"), "a full book keeps what matters");
        var quiet = new Recap(); long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 300; i++) { quiet.Add(i, RecapKind.Hid, 0); quiet.Sample(0, .01f, 2, false, true); }
        ok(GC.GetAllocatedBytesForCurrentThread() == before, "recording allocates nothing");
    }
}

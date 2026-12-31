using System;
using Phasmo.Core;

/// <summary>Things asked every frame at 120 a second must not feed the garbage collector.</summary>
static class AllocTests
{
    public static void Run(Action<bool, string> ok)
    {
        var s = new Senses(); ok(GhostBrain.TeamSanity(s) == 0, "no crew, no team nerves");
        s.Souls.Add(new Soul { Id = 0, Sanity = 80 }); s.Souls.Add(new Soul { Id = 1, Sanity = 41 }); s.Souls.Add(new Soul { Id = 2, Sanity = 5, Alive = false });
        ok(GhostBrain.TeamSanity(s) == 60.5f, "team nerves are the average of the living");
        ok(PerCall(() => GhostBrain.TeamSanity(s)) < 1, "asking for team nerves makes nothing new");

        var court = new HideoutCourt(); var crew = new[] { 0, 1 }; Func<int, H3> at = _ => default; court.Keep(crew, at); court.Start(0, HoopMode.Shootout);
        ok(PerCall(() => court.Keep(crew, at)) < 64, "keeping the court in step with the crew makes next to nothing");
    }
    static double PerCall(Action a)
    {
        for (int i = 0; i < 100; i++) a();
        long from = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) a();
        return (GC.GetAllocatedBytesForCurrentThread() - from) / 1000.0;
    }
}

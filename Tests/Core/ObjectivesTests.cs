using System;
using System.Collections.Generic;
using Phasmo.Core;

static class ObjectivesTests
{
    public static void Run(Action<bool, string> ok)
    {
        var rng = new Random(25);
        var found = new HashSet<string>();
        bool valid = true, complete = true, sync = true;
        foreach (var ghost in GhostBook.All)
        for (int players = 1; players <= 4; players++)
        for (int seed = 0; seed < 100; seed++)
        {
            var o = new Objectives(rng, ghost, players);
            var copy = new Objectives(rng, null, players);
            copy.Unpack(o.Pack());
            var texts = new HashSet<string>();
            int clues = 0;
            valid &= o.List.Count == 3;
            for (int i = 0; i < 3; i++)
            {
                var g = o.List[i];
                valid &= texts.Add(g.Text) && !g.Done && g.Reward > 0;
                found.Add(g.Text);
                sync &= copy.List[i].Text == g.Text && copy.List[i].Reward == g.Reward;
                if (g.Text.Contains("two different")) valid &= players >= 2;
                int e = o.Pack()[i + 1] - 'L';
                if (e >= 0) valid &= Array.IndexOf(ghost.Clues, (Evidence)e) >= 0 && ++clues <= 1;
            }
            o.Tick(.1f, 60);
            foreach (string action in new[] { "film", "emf5", "freezing", "uv", "lights", "question", "photo", "motion" })
                o.Did(action, 0);
            if (players > 1) o.Did("question", 3);
            foreach (var act in new[] { Act.Knock, Act.Speak, Act.Writing, Act.CandleOut, Act.StartHunt,
                Act.Repelled, Act.SaltStep, Act.EndHunt }) o.See(new Happening { Act = act, Clue = true });
            o.See(new Happening { Act = Act.Repelled, Word = "ward" });
            o.Did("finish", 0);
            copy.Unpack(o.Pack());
            for (int i = 0; i < 3; i++) complete &= o.List[i].Done && copy.List[i].Done;
        }
        ok(valid && found.Count == 17, "eligible distinct picks across all ghosts and team sizes");
        ok(complete && sync, "texts, payouts and completed goals round-trip");

        var host = new Objectives(rng, GhostBook.All[0], 2);
        host.Unpack("1CDE");
        host.See(new Happening { Act = Act.EndHunt });
        host.See(new Happening { Act = Act.Repelled });
        host.Tick(1, 25);
        host.Tick(1, 90);
        host.Did("finish", 0);
        ok(host.Pack() == "1CDE", "no unmatched hunt, calm smoke or recovered sanity credit");
        host.See(new Happening { Act = Act.StartHunt });
        host.See(new Happening { Act = Act.Repelled, Word = "ward" });
        host.See(new Happening { Act = Act.Kill });
        host.See(new Happening { Act = Act.EndHunt });
        ok(host.Pack() == "1CDE", "ward is not smoke and casualty spoils survival");
        host.See(new Happening { Act = Act.StartHunt });
        host.See(new Happening { Act = Act.Repelled });
        host.See(new Happening { Act = Act.EndHunt });
        ok(host.Pack() == "1cdE", "later clean hunt restores eligibility");
        foreach (var bad in new[] { null, "", "2CDE", "1AAa", "1BC?", "1LMN", "1ABQ", "1ABCD" })
            host.Unpack(bad);
        ok(host.Pack() == "1cdE", "invalid snapshots leave all three intact");

        host.Unpack("1ABI");
        host.Did("question", 0);
        host.Did("question", 0);
        host.Did("question", -1);
        ok(!host.List[2].Done, "one speaker twice is not a team");
        host.Did("question", 3);
        ok(host.List[2].Done, "distinct sparse player ids");
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 500; i++)
        {
            host.Tick(.01f, 50);
            host.See(new Happening { Act = Act.Knock });
            host.Did("question", 3);
        }
        ok(before == GC.GetAllocatedBytesForCurrentThread(), "no per-frame allocations");
    }
}

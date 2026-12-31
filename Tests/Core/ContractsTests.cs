using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;

static class ContractsTests
{
    public static void Run(Action<bool, string> ok)
    {
        var board = new ContractBoard();
        bool same = true, sensible = true, brief = true; var hard = new HashSet<int>(); var rules = new HashSet<BonusRule>();
        for (int seed = 1; seed <= 300; seed++)
        {
            var a = board.For(seed); var b = new ContractBoard().For(seed);
            same &= a.Count == 3 && a.Zip(b, (p, q) => p.Client == q.Client && p.Place == q.Place && p.Call == q.Call && p.NightSeed == q.NightSeed && p.Difficulty == q.Difficulty && p.Bonus == q.Bonus && p.BonusPay == q.BonusPay).All(x => x);
            sensible &= a.Select(p => p.Client).Distinct().Count() == 3 && a.Select(p => p.Call).Distinct().Count() == 3 && a.Select(p => p.Place).Distinct().Count() == 3
                && a.Select(p => p.Bonus).Distinct().Count() == 3 && a.All(p => p.NightSeed > 0 && p.BonusPay > 0 && p.BonusText.Length > 0)
                && a[0].Difficulty <= 1 && a[1].Difficulty >= 1 && a[1].Difficulty <= 2 && a[2].Difficulty >= 2 && a[2].Difficulty < Difficulty.Presets.Count;
            brief &= a.All(p => p.Call.Length <= 80 && p.Place.Length <= 34 && p.Client.Length <= 32);
            foreach (var p in a) { hard.Add(p.Difficulty); rules.Add(p.Bonus); }
        }
        ok(same, "the same seed pins up the same three sheets");
        ok(sensible, "three different contracts, one soft, one ordinary, one hard");
        ok(brief, "every sheet fits on the board");
        ok(hard.Count == 4 && rules.Count == 3, "every difficulty and bonus gets posted");
        ok(board.For(1).Select(p => p.NightSeed).Intersect(board.For(2).Select(p => p.NightSeed)).Count() == 0, "a finished contract rerolls the board");
    }
}

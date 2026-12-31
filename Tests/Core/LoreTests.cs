using System;
using System.Collections.Generic;
using Phasmo.Core;

static class LoreTests
{
    public static void Run(Action<bool, string> ok)
    {
        var kinds = (LoreKind[])Enum.GetValues(typeof(LoreKind));
        var fallback = new Lore(null, new Random(7));
        var unknown = new Lore(new GhostType { Name = "Unknown" }, new Random(7));
        var neutral = new HashSet<string>();
        bool safe = true;
        foreach (var kind in kinds)
        {
            string line = fallback.Next(kind);
            safe &= line.Length > 0;
            for (int i = 0; i < 32; i++)
            {
                safe &= line == unknown.Next(kind);
                if (line.Length == 0) break;
                safe &= neutral.Add(line);
                line = fallback.Next(kind);
            }
        }
        ok(safe, "missing and unfamiliar types draw the same neutral case");

        var lines = new HashSet<string>(neutral);
        foreach (var ghost in GhostBook.All)
        {
            var firsts = new HashSet<string>[kinds.Length];
            for (int i = 0; i < kinds.Length; i++) firsts[i] = new HashSet<string>();
            bool unique = true, enough = true, seeded = true, specific = true;
            for (int seed = 0; seed < 24; seed++)
            {
                var a = new Lore(ghost, new Random(seed));
                var b = new Lore(new GhostType { Name = ghost.Name }, new Random(seed));
                var seen = new HashSet<string>();
                var draws = new List<string>[kinds.Length];
                unique &= a.Next((LoreKind)(-1)) == "" && a.Next((LoreKind)kinds.Length) == "";
                foreach (var kind in kinds)
                {
                    var deck = draws[(int)kind] = new List<string>();
                    for (int i = 0; i < 32; i++)
                    {
                        string line = a.Next(kind);
                        if (line == "") break;
                        if (i == 0) firsts[(int)kind].Add(line);
                        deck.Add(line);
                        lines.Add(line);
                        unique &= seen.Add(line);
                        if (kind <= LoreKind.Clipping) specific &= !neutral.Contains(line);
                    }
                    enough &= deck.Count >= (kind == LoreKind.DeathReport ? 4 : 3);
                    unique &= deck.Count < 32 && a.Next(kind) == "";
                }
                // Discover the same pages in reverse category order on a second client.
                for (int i = kinds.Length - 1; i >= 0; i--)
                {
                    foreach (string line in draws[i]) seeded &= b.Next(kinds[i]) == line;
                    seeded &= b.Next(kinds[i]) == "";
                }
            }
            ok(enough && unique, ghost.Name + " has enough distinct pieces and stops at exhaustion");
            ok(specific, ghost.Name + " has its own calls, history, pages and clippings");
            ok(seeded && Array.TrueForAll(firsts, set => set.Count > 1),
                ghost.Name + " replays by seed across different draw orders and varies by seed");
        }

        bool brief = true, anonymous = true;
        foreach (var line in lines)
        {
            brief &= !string.IsNullOrWhiteSpace(line) && line.Length <= 96 && line.Split(' ').Length <= 20;
            foreach (var ghost in GhostBook.All)
                anonymous &= line.IndexOf(ghost.Name, StringComparison.OrdinalIgnoreCase) < 0;
        }
        ok(brief, "every piece fits a short TV caption");
        ok(anonymous, "no piece spells out any ghost type");

        var match = new Lore(GhostBook.All[0], new Random(1));
        long before = GC.GetAllocatedBytesForCurrentThread();
        foreach (var kind in kinds)
            for (int i = 0; i < 32; i++) match.Next(kind);
        ok(before == GC.GetAllocatedBytesForCurrentThread(), "drawing and exhausting all categories allocates nothing");
    }
}

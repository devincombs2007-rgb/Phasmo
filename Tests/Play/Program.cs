using System; using System.Collections.Generic; using System.IO; using System.Linq;
using UnityEngine;
namespace Harness
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            var dir = AppContext.BaseDirectory; while (dir != null && !Directory.Exists(Path.Combine(dir, "Assets", "Resources"))) dir = Path.GetDirectoryName(dir);
            if (dir == null) { Console.WriteLine("Can't find Assets/Resources"); return 2; }
            UnityEngine.Resources.Root = Path.Combine(dir, "Assets", "Resources");
            var only = args.Length > 0 ? args[0] : null; int failed = 0, ran = 0;
            foreach (var (name, run) in Rig.All)
            {
                if (only != null && !name.Contains(only)) continue;
                ran++; var watch = System.Diagnostics.Stopwatch.StartNew(); Rig.Reset(); Rig.Crew.Clear(); Rig.Failures.Clear(); Rig.Stage = name;
                try { run(); } catch (Exception e) { Rig.Fail("harness stopped: " + e); }
                var problems = Rig.Boxes.SelectMany(b => b.Sim.Problems).ToList();
                var seen = new Dictionary<string, (int n, string first)>(); foreach (var p in problems) { var key = p.Substring(p.IndexOf(']') + 1); key = key.Length > 400 ? key.Substring(0, 400) : key; seen[key] = seen.TryGetValue(key, out var v) ? (v.n + 1, v.first) : (1, p); }
                bool ok = Rig.Failures.Count == 0 && problems.Count == 0; if (!ok) failed++;
                Console.WriteLine((ok ? "ok    " : "FAIL  ") + name + "  (" + watch.Elapsed.TotalSeconds.ToString("0.0") + "s)");
                foreach (var f in Rig.Failures.Take(25)) Console.WriteLine("   " + f);
                foreach (var p in seen.Values.Take(12)) Console.WriteLine("   " + p.n + "x " + p.first.Replace("\n", "\n      "));
            }
            Console.WriteLine(ran + " scenarios, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
}

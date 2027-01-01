using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Phasmo.Core;

// The edge of each map: everything you need is inside it, there is ground under all of it, and the fence is drawn where it stands.
static class BoundsTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var builder = File.ReadAllText(root + "/Tools/blender/horizon.py");
        // The ground you can stand on: the yard's own grid on the farm, the big sheet at the ward.
        foreach (var (file, name, fence, x0, z0, x1, z1) in new[] { ("house.json", "FARM", "farm_fence", -22f, -26f, 36f, 30f), ("Maps/ward.json", "WARD", "ward_fence", -34f, -44f, 58f, 48f) })
        {
            var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/" + file), new JsonSerializerOptions { IncludeFields = true });
            ok(h.Bounded, name + " has no edge"); if (!h.Bounded) continue; var b = h.bounds;
            ok(b.x0 >= x0 && b.z0 >= z0 && b.x1 <= x1 && b.z1 <= z1, name + " lets you walk off the ground");
            bool In(float x, float z, float margin) => x > b.x0 + margin && x < b.x1 - margin && z > b.z0 + margin && z < b.z1 - margin;
            ok(In(h.spawnX, h.spawnZ, 2) && In(h.truckX, h.truckZ, 4.5f), name + " spawn or truck against the fence");
            foreach (var r in h.rooms) ok(In(r.x0, r.z0, 1) && In(r.x1, r.z1, 1), name + " " + r.name + " outside the fence");
            foreach (var f in h.furniture) ok(In(f.x, f.z, .5f), name + " " + f.kind + " outside the fence");
            foreach (var s in (h.keeps ?? new Spot[0]).Concat(h.notes ?? new Spot[0])) ok(In(s.x, s.z, .5f), name + " something to find outside the fence");

            // The fence is built from the same numbers...
            var m = Regex.Match(builder, name + @"_BOUNDS=\(([-\d.]+),([-\d.]+),([-\d.]+),([-\d.]+)\)");
            ok(m.Success && new[] { b.x0, b.z0, b.x1, b.z1 }.Select((v, i) => Math.Abs(v - float.Parse(m.Groups[i + 1].Value, System.Globalization.CultureInfo.InvariantCulture)) < .001f).All(q => q), name + " fence model built for a different edge");
            // ...and none of it stands where you would walk through it (the ward's side runs start at its gate line).
            var d = Dam.Read(File.ReadAllBytes(root + "/Assets/Resources/Models/" + fence + ".bytes")); int deep = 0;
            for (int i = 0; i < d.Pos.Length; i += 3) if (In(d.Pos[i], d.Pos[i + 2], 1.1f)) deep++;
            ok(deep == 0, fence + ": " + deep + " points well inside the fence line");

            // Walk the whole map from where you arrive: no way past the edge, and no pocket you can't get out of.
            const float cell = .25f, radius = .2f;
            bool Free(float x, float z) => x >= b.x0 + radius && x <= b.x1 - radius && z >= b.z0 + radius && z <= b.z1 - radius;
            var seen = new HashSet<(int, int)>(); var todo = new Queue<(int, int)>(); var start = ((int)Math.Round(h.spawnX / cell), (int)Math.Round(h.spawnZ / cell)); seen.Add(start); todo.Enqueue(start);
            while (todo.Count > 0)
            {
                var (i, k) = todo.Dequeue();
                foreach (var (di, dk) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var n = (i + di, k + dk); if (Free(n.Item1 * cell, n.Item2 * cell) && seen.Add(n)) todo.Enqueue(n); }
            }
            ok(seen.All(q => In(q.Item1 * cell, q.Item2 * cell, 0)) && seen.Count > 1000, name + " walk");
            float px = 999, pz = -999; h.Keep(ref px, ref pz, .35f); ok(In(px, pz, .3f), name + " a spot thrown over the fence isn't brought back");
            px = h.spawnX; pz = h.spawnZ; h.Keep(ref px, ref pz, .35f); ok(px == h.spawnX && pz == h.spawnZ, name + " a spot inside is moved");
        }
    }
}

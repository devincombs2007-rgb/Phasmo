using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class SurroundingsTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true });
        string res = root + "/Assets/Resources/";

        // what you're standing on
        foreach (var (x, z, want) in new[] { (7f, 2f, Surface.Wood), (3f, 8f, Surface.Tile), (9.5f, 5.5f, Surface.Tile), (12.5f, 5.5f, Surface.Concrete), (5f, -1.5f, Surface.Porch), (7f, -3.2f, Surface.Porch),
            (7f, -6f, Surface.Gravel), (0f, -29f, Surface.Gravel), (-15f, 3f, Surface.Dirt), (0f, -8f, Surface.Grass), (18f, 8f, Surface.Grass) })
            ok(Footing.At(h, x, z) == want, $"({x},{z}) is {Footing.At(h, x, z)}, wanted {want}");
        foreach (Surface s in Enum.GetValues(typeof(Surface))) for (int i = 0; i < Footing.Variants; i++) { var c = Footing.Clip(s, i); ok(c.StartsWith("step") && File.Exists(res + "Audio/" + c + ".wav"), "footstep " + c); }

        // everything placed has a model, every fixed sound has a recording
        foreach (var k in h.props.Select(p => p.kind).Concat(h.furniture.Select(f => f.kind)).Concat(new[] { "curtain", "rat", "geartable", "vanrig" }).Distinct()) ok(File.Exists(res + "Models/" + k + ".bytes"), "model " + k);
        foreach (var c in Nightlife.Hums.Select(x => x.Clip).Concat(Nightlife.Stirs.SelectMany(x => x.Clips)).Append("amb_draught").Distinct())
            ok(c.StartsWith("amb_") && File.Exists(res + "Audio/" + c + ".wav"), "ambient recording " + c);   // amb_ is what ducks it, and the ghost never plays one

        // the way from the spawn point to the front door stays clear
        for (float z = h.spawnZ; z <= 0; z += .1f) ok(!h.blocks.Any(b => Math.Abs(h.spawnX - b.x) < b.sx / 2 + .2f && Math.Abs(z - b.z) < b.sz / 2 + .2f), "path to the door blocked at z " + z);

        // the noises of the place: quiet while something is happening, never in a bunch
        var night = new Nightlife(3); float t = 0, last = -99; int heard = 0; var spots = new HashSet<Stir>();
        for (; t < 1800; t += .1f)
        {
            float x = t % 600 < 300 ? 7 : -15, z = t % 600 < 300 ? 3 : 2;            // five minutes in the house, five in the barn
            if (!night.Tick(.1f, x, z, true, out var s)) continue;
            heard++; spots.Add(s.From); ok(t - last > Nightlife.Gap - .05f, "two noises " + (t - last) + "s apart"); last = t;
            float dx = s.From.X - x, dz = s.From.Z - z; ok(dx * dx + dz * dz <= s.From.Reach * s.From.Reach + .01f, "a noise nobody could hear");
        }
        ok(heard > 40 && heard < 200 && spots.Count > 6, $"{heard} noises from {spots.Count} places in half an hour");
        var hush = new Nightlife(4); bool any = false; for (int i = 0; i < 6000; i++) any |= hush.Tick(.1f, 7, 3, false, out _); ok(!any, "nothing stirs during a hunt");
        float first = -1; for (int i = 0; i < 600 && first < 0; i++) if (hush.Tick(.1f, 7, 3, true, out _)) first = i * .1f; ok(first < 0 || first > Nightlife.Hold - .2f, "a noise " + first + "s after a hunt");
    }
}

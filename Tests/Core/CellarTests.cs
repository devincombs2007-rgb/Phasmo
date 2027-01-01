using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

/// <summary>The farmhouse has a floor below the ground: these are the ways that can go wrong.</summary>
static class CellarTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        var ground = h.rooms.Where(r => !r.below).ToList(); var lower = h.rooms.Where(r => r.below).ToList(); var cellar = h.RoomNamed("Cellar");
        ok(lower.Count == 4 && cellar != null, "the cellar, its stairs, the coal room and the root cellar");
        ok(lower.All(b => ground.All(g => b.x1 <= g.x0 + .01f || b.x0 >= g.x1 - .01f || b.z1 <= g.z0 + .01f || b.z0 >= g.z1 - .01f)), "nothing below lies under a ground room, so every spot on the map has one floor");
        ok(h.FloorAt(7, 5) == 0 && h.FloorAt(7, 11.2f) == 0 && h.FloorAt(7, 13.4f) < -1.4f && h.FloorAt(7, 13.4f) > -1.8f && h.FloorAt(7.2f, 19.7f) == -3.2f, "the floor goes down the stairs");
        float steep = 0; for (float z = 11; z < 16; z += .1f) steep = Math.Max(steep, (h.FloorAt(7, z) - h.FloorAt(7, z + .1f)) / .1f);
        ok(steep > 0 && steep < 1, "the stairs are shallow enough to walk");
        ok(h.RoomAt(7.2f, -3.2f, 19.7f) == cellar && h.RoomAt(7.2f, -.4f, 19.7f) == null && h.RoomAt(3, 0, 2.5f)?.name == "Living Room", "somebody in the yard is not in the cellar under it");
        ok(h.Above(7.2f, -.4f, 19.7f) && !h.Above(7.2f, -3.2f, 19.7f) && !h.Above(7, -.4f, -8), "the yard over the cellar is above it");
        ok(!nav.Sees(new P(7, 10), new P(7, 20), null), "nobody sees from the hallway into the cellar floor");
        ok(nav.Sees(new P(6, 19.7f), new P(8.5f, 19.7f), null), "you can see across the circle");
        var down = nav.Path(new P(7, 2), new P(h.ritualX, h.ritualZ)); ok(down.Count > 0 && down.All(nav.Walkable), "the ghost can walk from the front of the house to the circle");
        // Two ways round, so a chase down there can be shaken off.
        var shut = h.doors.First(d => d.name == "Coal Room Door");
        ok(nav.Path(new P(7.2f, 17), new P(13, 17.5f)).Count > 0 && h.doors.Count(d => d.a == "Cellar" || d.b == "Cellar") >= 3 && h.doors.Any(d => d.name == "Crawlway" && d.arch) && shut != null, "the side rooms make a loop");
        ok(h.furniture.Count(f => f.hide && h.FloorAt(f.x, f.z) < -2) == 2, "two places to hide below");
        ok(h.flames.Length >= 10 && h.flames.All(c => c.y > h.FloorAt(c.x, c.z) && c.y < h.FloorAt(c.x, c.z) + 1.6f && h.RoomAt(c.x, c.z) == cellar), "the candles stand on the cellar floor or the altar");
        int lairs = 0; bool onStairs = false; var names = new HashSet<string>();
        for (int seed = 0; seed < 300; seed++) { var b = new GhostBrain(h, nav, Rules.All[1], seed, GhostBook.All[seed % GhostBook.All.Length]); names.Add(b.Lair.name); if (b.Lair.below) lairs++; onStairs |= b.Lair.passage; }
        ok(lairs > 30 && lairs < 220 && names.Contains("Cellar") && !onStairs, $"the ghost sometimes makes the cellar its own, never the stairs ({lairs} of 300)");
        ok(Footing.At(h, 7.2f, 19.7f, -3.2f) == Surface.Dirt && Footing.At(h, 7, 13.4f, -1.6f) == Surface.Wood && Footing.At(h, 7.2f, 19.7f, -.4f) != Surface.Dirt, "feet sound right below and above");
    }
}

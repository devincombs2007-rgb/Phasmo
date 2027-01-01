using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

// Every map in the book: the layout loads, a person and a ghost can get everywhere, and everything it names is there.
static class MapsTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var res = root + "/Assets/Resources/";
        ok(MapBook.All.Select((m, i) => m.Id == i).All(q => q) && MapBook.At(99) == MapBook.At(0) && MapBook.At(-1) == MapBook.At(0), "maps are numbered in order and a stray number is the farm");
        foreach (var map in MapBook.All) Layout(ok, res, map);
        Board(ok);
    }

    static House Read(string res, MapInfo map) => JsonSerializer.Deserialize<House>(File.ReadAllText(res + map.Layout + ".json"), new JsonSerializerOptions { IncludeFields = true });

    static void Layout(Action<bool, string> ok, string res, MapInfo map)
    {
        var h = Read(res, map); var nav = new NavGrid(h); string at = map.Name + ": ";
        Action<bool, string> Ok = (c, n) => ok(c, at + n);
        Ok(h.rooms.Select(r => r.name).Distinct().Count() == h.rooms.Length && h.rooms.All(r => r.x0 >= 0 && r.z0 >= 0 && r.x1 > r.x0 && r.z1 > r.z0), "rooms are named once and sit where the grid can reach");
        Ok(!h.rooms.Any(a => h.rooms.Any(b => a != b && a.x0 < b.x1 - .01f && b.x0 < a.x1 - .01f && a.z0 < b.z1 - .01f && b.z0 < a.z1 - .01f)), "no two rooms share floor");
        Ok(h.doors.Select(d => d.name).Distinct().Count() == h.doors.Length && h.doors.All(d => h.RoomNamed(d.a) != null && (d.b == "Outside" || h.RoomNamed(d.b) != null)), "every door joins two real places");
        var front = h.FrontDoor; Ok(front != null && h.doors.Count(d => d.b == "Outside") == 1, "there is one way in"); if (front == null) return;
        var inside = new P(front.x, front.z + .6f);
        foreach (var r in h.rooms)
        {
            var path = nav.Path(inside, new P(r.CX, r.CZ));
            Ok(path.Count > 0 && path.All(nav.Walkable) && r.Has(path[path.Count - 1].x, path[path.Count - 1].z), "the ghost can walk to the " + r.name);
        }
        var hides = h.furniture.Where(f => f.hide).ToList();
        Ok(hides.Count >= 3 && hides.All(f => File.Exists(res + "Models/" + f.kind + "_door.bytes")), "somewhere to hide, with doors on it");
        foreach (var f in hides)
        {
            float a = f.rot * MathF.PI / 180, d = .85f; var out_ = new P(f.x + MathF.Sin(a) * d, f.z + MathF.Cos(a) * d);
            var path = nav.Path(inside, out_); Ok(nav.Walkable(out_) && path.Count > 0 && h.RoomAt(out_.x, out_.z) == h.RoomAt(f.x, f.z), "the " + f.kind + " opens into its room");
        }
        Ok(h.rooms.All(r => r.below || h.lights.Any(l => l.room == r.name)) && h.lights.All(l => h.RoomNamed(l.room) is Room r && r.Has(l.x, l.z) && (r.below && r.passage || l.sx > r.x0 && l.sx < r.x1 && l.sz > r.z0 && l.sz < r.z1)), "a lamp and a switch in every room");
        Ok(h.furniture.Select(f => f.kind).Distinct().All(k => File.Exists(res + "Models/" + k + ".bytes")), "every piece of furniture has its model");
        Ok(h.RoomAt(h.spawnX, h.spawnZ) == null && h.RoomAt(h.truckX, h.truckZ) == null && !JobSetup.Roofed(h, h.spawnX, h.spawnZ) && !JobSetup.Roofed(h, h.truckX, h.truckZ), "the van and the arrivals are out in the weather");
        Ok(h.rooms.All(r => r.below || JobSetup.Roofed(h, r.CX, r.CZ)), "no rain indoors");
        Ok(h.RoomAt(h.fuseX, h.fuseZ) != null, "the fuse box is indoors");
        Ok(h.windows.All(w => h.rooms.Any(r => w.axis == "x" ? (Math.Abs(w.z - r.z0) < .01f || Math.Abs(w.z - r.z1) < .01f) && w.x > r.x0 && w.x < r.x1 : (Math.Abs(w.x - r.x0) < .01f || Math.Abs(w.x - r.x1) < .01f) && w.z > r.z0 && w.z < r.z1)), "every window is in a wall");

        if (h.Farm) return;     // the farm's own details live in code and are checked where they are used
        Ok(h.shell.Concat(h.scenery).All(n => File.Exists(res + "Models/" + n + ".bytes")), "its building and grounds are modelled");
        Ok(h.notes != null && h.notes.Length >= 4 && h.notes.All(n => h.RoomAt(n.x, n.z) != null && nav.Path(inside, new P(n.x, n.z)).Count > 0), "four scraps to find");
        Ok(h.keeps != null && h.keeps.Length >= 5 && h.keeps.All(k => h.RoomAt(k.x, k.z) != null && k.y > .3f && k.y < 1.2f && nav.Path(inside, new P(k.x, k.z)).Count > 0), "places for the keepsakes you can walk to");
        Ok(Enumerable.Range(1, 60).All(s => JobSetup.Keepsakes(s, h).All(k => h.keeps.Any(q => q.x == k.X && q.z == k.Z))), "keepsakes are put down on this map, not the farm's tables");
        // furniture is a solid box to hands and eyes: nothing small may be put down inside one
        Func<Spot, bool> clear = q => h.furniture.Where(f => f.sx > 0 && Math.Abs(q.x - f.x) < f.sx / 2 && Math.Abs(q.z - f.z) < f.sz / 2).All(f => f.tall > 0 && q.y >= f.tall - .011f);
        foreach (var q in h.notes.Concat(h.keeps)) Ok(clear(q), $"the thing at {q.x},{q.y},{q.z} can be reached");
        Ok(h.creep == null || h.creep.All(c => nav.Walkable(new P(c.x, c.z))), "the wheelchair only stands on open floor");
        Ok(h.RoomNamed(h.hallRoom) != null && h.hallCam > 2 && h.fuseRoom != null, "the ending has somewhere to walk and the fuse box has a name");
        Ok(h.passages.All(p => h.RoomNamed(p) != null), "its passages are rooms");
        Ok(h.hums.All(x => File.Exists(res + "Audio/" + x.clip + ".wav") || File.Exists(res + "Audio/" + x.clip + ".ogg")) && h.stirs.SelectMany(x => x.clips).All(c => File.Exists(res + "Audio/" + c + ".wav") || File.Exists(res + "Audio/" + c + ".ogg")), "every sound it asks for exists");
        Ghosts(Ok, h, nav, inside);
    }

    /// <summary>Every ghost lives a while on the map with three people wandering it.</summary>
    static void Ghosts(Action<bool, string> ok, House h, NavGrid nav, P inside)
    {
        int hunts = 0, kills = 0; var visited = new HashSet<string>(); var lairs = new HashSet<string>(); bool stuck = false, lost = false, passage = false;
        for (int g = 0; g < GhostBook.All.Length; g++)
        {
            var b = new GhostBrain(h, nav, Rules.All[1], 100 + g, GhostBook.All[g]); var s = new Senses { Voices = new List<int> { 0, 1, 2 }, Closed = d => false, Lit = r => false };
            var rnd = new Random(g); var path = new List<P>[3]; var at = new int[3]; lairs.Add(b.Lair.name); passage |= h.Passage(b.Lair);
            for (int i = 0; i < 3; i++) { s.Souls.Add(new Soul { Id = i, At = new P(inside.x - .4f + .4f * i, inside.z), Inside = true }); path[i] = new List<P>(); }
            for (float t = 0; t < 600; t += .1f)
            {
                for (int i = 0; i < 3; i++)
                {
                    var me = s.Souls[i]; if (!me.Alive) continue; me.Noise = rnd.Next(100) < 4 ? .7f : .05f;
                    if (at[i] >= path[i].Count) { var r = i == 0 && rnd.Next(2) == 0 ? b.Lair : h.rooms[rnd.Next(h.rooms.Length)]; path[i] = nav.Path(me.At, new P(r.CX, r.CZ)); at[i] = 0; lost |= path[i].Count == 0; }
                    else if (rnd.Next(100) < 70) me.At = path[i][at[i]++];
                }
                b.Tick(.1f, s); stuck |= !nav.Walkable(b.Pos); var room = h.RoomAt(b.Pos.x, b.Pos.z); if (room != null) visited.Add(room.name);
                foreach (var e in b.Events) { if (e.Act == Act.StartHunt) hunts++; if (e.Act == Act.Kill) kills++; } b.Events.Clear();
            }
        }
        ok(!stuck && !lost, "no ghost or person gets stuck in it");
        ok(!passage && lairs.Count >= 3, "lairs vary and are never a corridor");
        ok(visited.Count >= h.rooms.Length * 3 / 4, "ghosts get about the place (" + visited.Count + " of " + h.rooms.Length + " rooms)");
        ok(hunts > GhostBook.All.Length, "hunts happen here (" + hunts + ")");
        Console.WriteLine($"  {h.fuseRoom} map: {hunts} hunts, {kills} kills, {visited.Count}/{h.rooms.Length} rooms over {GhostBook.All.Length} ghosts");
    }

    static void Board(Action<bool, string> ok)
    {
        var board = new ContractBoard(); var seen = new HashSet<int>(); bool first = true, own = true;
        for (int seed = 1; seed <= 200; seed++)
        {
            var sheets = board.For(seed); first &= sheets[0].Map == MapBook.Farm;
            foreach (var p in sheets) { seen.Add(p.Map); if (p.Map != MapBook.Farm) { var m = MapBook.At(p.Map); own &= m.Places.Contains(p.Place) && m.Calls.Contains(p.Call); } }
            ok(sheets.Any(p => p.Map != MapBook.Farm), "every board offers somewhere besides the farm, seed " + seed);
        }
        ok(first, "the softest sheet is always the farmhouse");
        ok(seen.Count == MapBook.All.Count, "every map gets posted");
        ok(own, "a sheet's address and story belong to its map");
        ok(MapBook.All.All(m => m.Places.All(p => p.Length <= 34) && m.Calls.All(c => c.Length <= 80)), "every map's words fit on a sheet");
        var who = new GhostIdentity(new Random(4));
        var farm = new CaseFile(who, GhostBook.All[0], new Random(8)); var ward = new CaseFile(who, GhostBook.All[0], new Random(8), MapBook.EastWard);
        ok(farm.Briefing != ward.Briefing, "the ward has its own story");
    }
}

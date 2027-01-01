using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class PoltergeistTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        const float Dt = .05f;
        GhostBrain Make(string kind, int seed) => new GhostBrain(h, nav, Rules.All[1], seed, GhostBook.All.First(g => g.Name == kind));
        Senses With(params Soul[] q) { var s = new Senses { Closed = d => false, Lit = r => false }; s.Souls.AddRange(q); return s; }

        // ---- the book: everything can still be told apart, and everything has somewhere to hide its true self ----
        var sets = GhostBook.All.Select(g => string.Join(",", g.Clues.Select(c => (int)c).OrderBy(c => c))).ToList();
        ok(sets.Distinct().Count() == sets.Count && GhostBook.All.All(g => g.Clues.Distinct().Count() == 3), "no two kinds leave the same three clues");
        ok(GhostBook.All.Count(g => g.Kind == GhostKind.Poltergeist) >= 2 && GhostBook.All.Any(g => g.Kind == GhostKind.Demon) && GhostBook.All.Any(g => g.Kind == GhostKind.Ghost), "there are ghosts, poltergeists and demons");
        ok(GhostBook.All.Select(g => g.Body).Distinct().Count() == GhostBook.All.Length && GhostBook.All.All(g => g.Body.StartsWith("true_") && !g.Body.Contains(' ')), "each has its own body name");

        // ---- and every one of those true selves is really there to be shown ----
        var res = root + "/Assets/Resources/"; var mats = JsonDocument.Parse(File.ReadAllText(res + "materials.json")).RootElement;
        bool Texture(string n) => File.Exists(res + "Textures/" + n + ".png") || File.Exists(res + "Textures/" + n + ".jpg");
        foreach (var g in GhostBook.All)
        {
            var file = res + "Models/" + g.Body + ".bytes"; ok(File.Exists(file), "the " + g.Name + " has a true body"); if (!File.Exists(file)) continue;
            var d = Dam.Read(File.ReadAllBytes(file));
            ok(new[] { "stand", "kill" }.All(c => d.Clips.Any(x => x.Name == c)), g.Body + " can stand there and lunge");
            var bad = d.Subs.Select(s => s.Material).Where(m => !mats.TryGetProperty(m, out var def) || def.GetProperty("tex").GetString() is string t && t.Length > 0 && !Texture(t)).ToList();
            ok(bad.Count == 0, g.Body + " has all its materials and textures: " + string.Join(",", bad));
        }

        // ---- a long quiet job with one person standing in one room: what each of them gets up to ----
        List<(float t, Happening e, string room, P me)> Watch(string kind, int seed, float time, out GhostBrain brain)
        {
            var b = brain = Make(kind, seed); var me = new Soul { Id = 0, At = new P(7, 4), Inside = true }; var s = With(me); var saw = new List<(float, Happening, string, P)>();
            for (float t = 0; t < time; t += Dt) { me.Sanity = 100; b.Tick(Dt, s); foreach (var e in b.Events) saw.Add((t, e, h.RoomAt(e.At.x, e.At.z)?.name, me.At)); b.Events.Clear(); }
            return saw;
        }
        {
            int fits = 0, throws = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var saw = Watch("Hurler", seed, 500, out _);
                foreach (var first in saw.Where(x => x.e.Act == Act.Throw && x.e.Word == "gear")) { var burst = saw.Count(x => x.e.Act == Act.Throw && x.t >= first.t && x.t <= first.t + 1.6f); if (burst >= 3) fits++; }
                throws += saw.Count(x => x.e.Act == Act.Throw);
            }
            ok(fits > 12 && throws > fits * 2, $"the Hurler throws in threes ({fits} fits, {throws} throws)");
        }
        {
            int carried = 0, seen = 0;
            for (int seed = 0; seed < 12; seed++) foreach (var x in Watch("Magpie", seed, 500, out _).Where(x => x.e.Act == Act.Carry)) { carried++; if (x.room == null || P.Dist(x.e.At, x.me) < 4 || x.room == h.RoomAt(x.me.x, x.me.z).name) seen++; }
            ok(carried > 12 && seen == 0, $"the Magpie puts things in rooms with nobody in them ({carried} carried, {seen} in plain view)");
        }
        {
            int moved = 0, watched = 0, bad = 0; bool sets_ = true;
            for (int seed = 0; seed < 12; seed++)
            {
                var saw = Watch("Landlady", seed, 500, out var b); var turned = new HashSet<int>();
                foreach (var x in saw.Where(x => x.e.Act == Act.Rearrange))
                {
                    var q = x.e.Word.Split(':'); int piece = int.Parse(q[0]); var f = h.furniture[piece]; moved++;
                    if (f.hide || Array.IndexOf(GhostBrain.Turnable, f.kind) < 0) bad++;
                    if (P.Dist(x.e.At, x.me) < 5 || h.RoomAt(f.x, f.z) == h.RoomAt(x.me.x, x.me.z)) watched++;
                    if (q[1] == "1") turned.Add(piece); else turned.Remove(piece);
                }
                sets_ &= turned.SetEquals(b.Shifted);
            }
            ok(moved > 12 && watched == 0 && bad == 0, $"the Landlady rearranges only what nobody can see ({moved} moved, {watched} watched, {bad} wrong pieces)");
            ok(sets_, "what everyone was told matches how the furniture stands");
        }
        {
            float Lost(bool still, bool lit, string kind)
            {
                var b = Make(kind, 5); var me = new Soul { Id = 0, At = new P(7, 4), Inside = true, RoomLit = lit }; var s = With(me);
                for (float t = 0; t < 60; t += Dt) { if (!still) me.At = new P(7 + (float)Math.Sin(t * 2), 4); b.Tick(Dt, s); b.Events.Clear(); }
                return 100 - me.Sanity;
            }
            ok(Lost(true, false, "Night Hag") > Lost(false, false, "Night Hag") * 2, "the Night Hag has whoever stands still in the dark");
            ok(Lost(true, true, "Night Hag") < Lost(true, false, "Night Hag") / 2, "a light keeps her off");
        }
    }
}

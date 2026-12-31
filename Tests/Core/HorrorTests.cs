using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class HorrorTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        var spots = GhostBrain.HideSpots(h); const float Dt = .05f;
        GhostBrain Make(string kind, int seed) => new GhostBrain(h, nav, Rules.All[1], seed, GhostBook.All.First(g => g.Name == kind));
        Soul At(P p, int id = 0, float sanity = 100) => new Soul { Id = id, At = p, Inside = true, Sanity = sanity };
        Senses With(params Soul[] q) { var s = new Senses { Closed = d => false, Lit = r => false }; s.Souls.AddRange(q); return s; }
        void Play(GhostBrain b, Senses s, float time, List<Happening> saw) { for (float t = 0; t < time; t += Dt) { b.Tick(Dt, s); saw.AddRange(b.Events); b.Events.Clear(); } }
        bool ToHunt(GhostBrain b, Senses s) { for (float t = 0; t < 500; t += Dt) { foreach (var q in s.Souls) q.Sanity = 5; b.Tick(Dt, s); b.Events.Clear(); if (b.Mood == Mood.Hunting) return true; } return false; }

        // ---- the radio answers after a beat, not the instant you ask ----
        {
            int answered = 0; float soonest = 99, latest = 0; bool early = false;
            for (int seed = 0; seed < 20; seed++)
            {
                var b = Make("Wailer", seed); var me = At(new P(7, 4)); me.Radio = true; b.Pos = me.At; var s = With(me); b.Events.Clear();
                var word = b.Hear("where are you", 0, s); if (word == null) continue; early |= b.Events.Any(e => e.Act == Act.Speak);
                ok(b.Hear("where are you", 0, s) == null, "one answer at a time");
                for (float t = 0; t < 3; t += Dt) { me.At = b.Pos; b.Tick(Dt, s); var said = b.Events.FirstOrDefault(e => e.Act == Act.Speak); if (said.Word != null) { answered++; soonest = Math.Min(soonest, t); latest = Math.Max(latest, t); ok(said.Clue && said.Word == word && b.SurgeLevel > 0, "it is evidence, and the reading jumps with it"); break; } b.Events.Clear(); }
                b.Events.Clear();
            }
            ok(answered >= 15 && !early && soonest > .9f && latest < 1.8f, $"the answer comes a beat later ({answered}, {soonest:0.0} to {latest:0.0}s)");
        }
        // ---- knocks: as many as you ask, except the Haint ----
        foreach (var (kind, said, want) in new[] { ("Wailer", "knock twice", 2), ("Wailer", "knock three times", 3), ("Wailer", "knock once", 1), ("Haint", "knock twice", 3), ("Haint", "knock once", 3) })
        {
            int heard = 0, wrong = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var b = Make(kind, seed); var me = At(new P(7, 4)); b.Pos = me.At; var s = With(me); b.Hear(said, 0, s); var saw = new List<Happening>(); Play(b, s, 2.5f, saw);
                foreach (var e in saw) { if (e.Act == Act.Knock) { heard++; if (want != 1) wrong++; } if (e.Act == Act.Rap) { heard++; if ((e.Word ?? "3") != want.ToString()) wrong++; } }
            }
            ok(heard > 8 && wrong <= heard / 10, $"{kind}, \"{said}\": {want} knocks ({heard} answers, {wrong} other)");
        }
        // ---- the Coal Man never turns a light on ----
        {
            int flips = 0, outs = 0;
            for (int seed = 0; seed < 30; seed++) { var b = Make("Coal Man", seed); var me = At(new P(7, 4)); b.Pos = me.At; var s = With(me); var saw = new List<Happening>(); b.Hear("turn on the lights", 0, s); saw.AddRange(b.Events); b.Events.Clear(); Play(b, s, 200, saw); flips += saw.Count(e => e.Act == Act.LightFlip); outs += saw.Count(e => e.Act == Act.LightOut); }
            ok(flips == 0 && outs > 30, $"his lights only go out ({outs} out, {flips} flipped)");
        }
        // ---- what you do to the house comes back ----
        {
            int lights = 0, doors = 0, flashes = 0, elsewhere = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var me = At(new P(7, 4)); var saw = new List<Happening>(); var b = Make("Haint", seed); var s = With(me);
                Play(b, s, 40, saw); saw.Clear(); var lair = new P(b.Lair.CX, b.Lair.CZ); b.Noticed(Deed.LightOn, lair); Play(b, s, 8, saw); if (saw.Any(e => e.Act == Act.LightOut && P.Dist(e.At, lair) < .1f)) lights++;
                b = Make("Haint", seed); Play(b, s, 40, saw); saw.Clear(); var near = b.Pos; b.Noticed(Deed.DoorShut, near, "Living Door"); Play(b, s, 4, saw); if (saw.Any(e => (e.Act == Act.Rap && e.Word == "2") || (e.Act == Act.DoorOpen && e.Word == "Living Door"))) doors++;
                b = Make("Haint", seed); Play(b, s, 40, saw); saw.Clear(); b.Noticed(Deed.Flash, b.Pos); Play(b, s, 2, saw); if (saw.Any(e => e.Act == Act.SlamAll)) flashes++;
                b = Make("Haint", seed); Play(b, s, 40, saw); saw.Clear(); var away = h.rooms.First(r => r != b.Lair && r.name != b.Lair.name); b.Noticed(Deed.LightOn, new P(away.CX, away.CZ)); Play(b, s, 8, saw); if (saw.Any(e => e.Act == Act.LightOut && P.Dist(e.At, new P(away.CX, away.CZ)) < .1f)) elsewhere++;
            }
            ok(lights > 8 && doors > 8 && flashes > 6 && elsewhere == 0, $"it takes things personally (lights {lights}, doors {doors}, flashes {flashes}, elsewhere {elsewhere})");
        }
        // ---- mocking it mid-hunt brings it; staying hidden and quiet afterwards still saves you ----
        {
            int snarls = 0, came = 0, died = 0, hunts = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var b = Make("Wailer", seed); var me = At(spots[seed % 3].At); me.Hidden = true; var s = With(me); if (!ToHunt(b, s)) continue; hunts++;
                var saw = new List<Happening>(); Play(b, s, GhostBrain.RiseTime + .2f, saw); b.Pos = nav.Nearest(spots[seed % 3].Front); b.Pos = new P(b.Pos.x, b.Pos.z); saw.Clear();
                b.Hear("i am not scared of you", 0, s); saw.AddRange(b.Events); b.Events.Clear(); if (saw.Any(e => e.Act == Act.Snarl)) { snarls++; if (b.Stalking == Stalk.Checking) came++; }
                Play(b, s, 40, saw); if (!me.Alive) died++;
            }
            ok(snarls > 15 && came == snarls && died == 0, $"taunting a hunt brings it to your door, silence still saves you (hunts {hunts}, snarls {snarls}, came {came}, died {died})");
        }
        // ---- at an occupied hiding place it sometimes waits for you to breathe out ----
        {
            int waits = 0, caught = 0, tries = 0;
            for (int seed = 0; seed < 80; seed++)
            {
                var b = Make("Hollow Child", seed); var me = At(spots[0].At); me.Hidden = true; var s = With(me); if (!ToHunt(b, s)) continue; bool checkedMine = false, listening = false; var saw = new List<Happening>();
                for (float t = 0; t < 34 && b.Mood == Mood.Hunting && me.Alive; t += Dt)
                {
                    saw.Clear(); Play(b, s, Dt, saw);
                    foreach (var e in saw) { if (e.Act == Act.Check && e.Word == "0") checkedMine = true; if (e.Act == Act.Listen && checkedMine && !listening && P.Dist(e.At, spots[0].Front) < .7f) { listening = true; waits++; me.Noise = .16f; } }
                }
                if (checkedMine) tries++; if (listening && !me.Alive) caught++;
            }
            ok(waits > 5 && caught >= waits * .8f, $"it waits at the door, and a sigh gives you away ({waits} waits of {tries}, {caught} caught)");
        }
        // ---- a hunt still ends when it has taken everybody ----
        {
            var b = Make("Haint", 4); var me = At(new P(7, 4)); var s = With(me); ok(ToHunt(b, s), "hunt"); var saw = new List<Happening>(); for (float t = 0; t < 40 && me.Alive; t += Dt) { me.At = b.Pos; Play(b, s, Dt, saw); }
            saw.Clear(); Play(b, s, 8, saw); ok(!me.Alive && saw.Any(e => e.Act == Act.EndHunt) && b.Mood != Mood.Hunting, "the hunt is over for the dead too");
        }
        // ---- the Borrower keeps the voices it takes ----
        foreach (var kind in new[] { "Borrower", "Haint" })
        {
            var b = Make(kind, 5); var me = At(new P(7, 4)); var s = With(me); s.Voices = new List<int> { 0 }; ok(ToHunt(b, s), "hunt"); var saw = new List<Happening>(); for (float t = 0; t < 40 && me.Alive; t += Dt) { me.At = b.Pos; Play(b, s, Dt, saw); }
            saw.Clear(); Play(b, s, 6, saw); var last = saw.Count(e => e.Act == Act.Lure && e.Word == "last" && e.Voice == 0 && e.Target != 0);
            ok(last == (kind == "Borrower" ? 1 : 0), $"{kind}: the dead speak once more ({last})");
        }
        {
            int mimics = 0; bool behind = true;
            for (int seed = 0; seed < 30; seed++)
            {
                var b = Make("Borrower", seed); var me = At(new P(7, 5)); me.Yaw = 0; var s = With(me); s.Voices = new List<int> { 0, 1 }; var saw = new List<Happening>(); Play(b, s, 40, saw); saw.Clear(); b.Pos = me.At; b.Hear("where are you", 0, s); saw.AddRange(b.Events); b.Events.Clear(); Play(b, s, 1, saw);
                foreach (var e in saw) if (e.Act == Act.Lure && e.Voice == 1 && e.Target == 0 && e.Word == null) { mimics++; behind &= e.At.z < me.At.z; }
            }
            ok(mimics > 5 && behind, $"ask a Borrower where it is and a friend answers from behind you ({mimics})");
        }
        {
            int boots = 0;
            for (int seed = 0; seed < 10; seed++) { var b = Make("Borrower", seed); var s = With(At(new P(7, 5))); var saw = new List<Happening>(); Play(b, s, 300, saw); boots += saw.Count(e => e.Act == Act.Footsteps && e.Word == "boots"); }
            ok(boots > 5, "with no voices to use it walks like a friend: " + boots);
        }
        // ---- things get worse as the job goes on ----
        {
            var b = Make("Haint", 1); var early = b.Escalation(100); b.Clock = 900; var late = b.Escalation(45);
            ok(early == 0 && late > .8f && b.Escalation(45) <= 1, $"escalation {early} to {late}");
            int hard = 0;
            for (int seed = 0; seed < 20; seed++) { b = Make("Haint", seed); var me = At(new P(7, 3)); var s = With(me); var saw = new List<Happening>(); for (float t = 0; t < Rules.All[1].Grace + 60; t += Dt) { me.Sanity = 66; Play(b, s, Dt, saw); } hard += saw.Count(e => e.Act == Act.Show && (e.Word == "rush" || e.Word == "crawl")); }
            ok(hard == 0, "no charges in the opening minutes: " + hard);
        }
        // ---- speech ----
        {
            var mem = new VoiceMemory(); byte[] f = { 1 }; double now = 0;
            for (int said = 0; said < 2; said++) { for (int i = 0; i < 20; i++) mem.Add(3, f, .1f, now += .04); now += 3; mem.Tick(now); }
            ok(mem.Known.Contains(3) && mem.Steal(3).Length == 20, "two short remarks are two clips, though silence is never sent");
            for (int i = 0; i < 5; i++) mem.Add(4, f, .1f, now += .04); now += 1; mem.Tick(now); ok(!mem.Known.Contains(4), "a cough isn't worth keeping");
            ok(ReferenceEquals(mem.Known, mem.Known), "asking every frame costs nothing"); mem.Forget(3); ok(!mem.Known.Contains(3), "forgotten");
        }
    }
}

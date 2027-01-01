using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class OmenTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        var spots = GhostBrain.HideSpots(h); const float Dt = .05f;
        GhostBrain Make(string kind, int seed, int diff = 1) => new GhostBrain(h, nav, Rules.All[diff], seed, GhostBook.All.First(g => g.Name == kind));
        Soul At(P p, int id = 0, float sanity = 100) => new Soul { Id = id, At = p, Inside = true, Sanity = sanity };
        Senses With(params Soul[] q) { var s = new Senses { Closed = d => false, Lit = r => false }; s.Souls.AddRange(q); return s; }
        List<(float at, Happening e)> Play(GhostBrain b, Senses s, float time, float sanity = -1)
        {
            var saw = new List<(float, Happening)>(); for (float t = 0; t < time; t += Dt) { if (sanity >= 0) foreach (var q in s.Souls) q.Sanity = sanity; b.Tick(Dt, s); foreach (var e in b.Events) saw.Add((b.Clock, e)); b.Events.Clear(); } return saw;
        }

        // ---- ask it whether it's behind you: silence first, then it does something about it ----
        {
            int took = 0, shown = 0, breaths = 0, early = 0, twice = 0, hunted = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var b = Make("Wailer", seed); var me = At(new P(7, 4)); var s = With(me); Play(b, s, 45); me.At = b.Pos; me.Yaw = 0;
                b.Hear("are you behind me", 0, s); var still = b.Events.FirstOrDefault(e => e.Act == Act.Still); if (still.Word == null) continue; took++;
                if (still.Target != 0) early += 100; float asked = b.Clock; b.Events.Clear(); me.At = new P(7, 4);
                var saw = Play(b, s, 9); var first = saw.FirstOrDefault(x => x.e.Act == Act.Show || x.e.Act == Act.Ear);
                if (first.e.Act == Act.Show && first.e.Target == 0) shown++; if (first.e.Act == Act.Ear) breaths++; if (first.at - asked < 3.9f) early++; if (saw.Any(x => x.e.Act == Act.WarnHunt && x.at < first.at)) hunted++;
                b.Hear("are you behind me", 0, s); if (b.Events.Any(e => e.Act == Act.Still)) twice++;
            }
            ok(took > 18 && shown > 8 && breaths > 4 && shown + breaths == took && early == 0 && twice == 0 && hunted == 0, $"'are you behind me' is answered after a silence (took {took}/40, shown {shown}, breaths {breaths}, early {early}, again {twice}, hunts {hunted})");
        }
        // ---- it only takes you at your word when you are there to see ----
        {
            int wrong = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var b = Make("Wailer", seed); var me = At(new P(7, 4)); var s = With(me); Play(b, s, 45);
                me.At = b.Pos; b.Hear("is anyone here", 0, s); if (b.Events.Any(e => e.Act == Act.Still)) wrong++; b.Events.Clear();
                me.At = new P(-20, -20); me.Inside = false; b.Hear("are you behind me", 0, s); if (b.Events.Any(e => e.Act == Act.Still)) wrong++; b.Events.Clear();
                me.At = b.Pos; me.Inside = true; me.Hidden = true; b.Hear("are you behind me", 0, s); if (b.Events.Any(e => e.Act == Act.Still)) wrong++; b.Events.Clear();
            }
            ok(wrong == 0, "no silence for other questions, from outside or from a hiding place (" + wrong + ")");
        }
        // ---- over long jobs: silences come before set pieces, footsteps go overhead ----
        {
            int stills = 0, followed = 0, over = 0, shows = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var b = Make("Haint", seed, 0); var me = At(new P(7, 4)); var s = With(me); var saw = Play(b, s, 140, 100);   // the first night's grace: no hunting
                stills += saw.Count(x => x.e.Act == Act.Still);
                var more = Play(b, s, 600, 70);
                var all = saw.Concat(more).ToList();   // one that falls silent right at the end of the first stretch is answered in the next
                for (int i = 0; i < saw.Count; i++) if (saw[i].e.Act == Act.Still && all.Skip(i + 1).Any(x => (x.e.Act == Act.Show || x.e.Act == Act.Ear) && x.at - saw[i].at > 3 && x.at - saw[i].at < 6.5f)) followed++;
                over += saw.Concat(more).Count(x => x.e.Act == Act.Overhead); shows += saw.Concat(more).Count(x => x.e.Act == Act.Show);
            }
            ok(followed >= stills * .9f && over > 15 && shows > 60, $"silence is followed by what it was waiting for ({followed}/{stills}), steps overhead {over}, apparitions {shows}");
        }
        // ---- the house turns twice as the night goes on, not before ----
        {
            int early = 0, first = 0, second = 0, more = 0, doors = 0, lamps = 0; float soonest = 999;
            for (int seed = 0; seed < 20; seed++)
            {
                var b = Make("Haint", seed); var me = At(new P(7, 4)); var s = With(me); var calm = Play(b, s, Rules.All[1].Grace, 100); early += calm.Count(x => x.e.Act == Act.Turn);
                b.MoveLair(h.RoomNamed(b.Lair.name)); var saw = new List<(float at, Happening e)>();
                for (float t = 0; t < 1400; t += 1) { me.Alive = true; var got = Play(b, s, 1, 55); saw.AddRange(got); }
                var turns = saw.Where(x => x.e.Act == Act.Turn).ToList(); if (turns.Count > 0 && turns[0].e.Word == "1") first++; if (turns.Count > 1 && turns[1].e.Word == "2") { second++; soonest = Math.Min(soonest, turns[1].at - turns[0].at); } if (turns.Count > 2) more++;
                if (saw.Any(x => x.e.Act == Act.Still && x.e.Target == GhostBrain.Everyone)) lamps++; if (saw.Any(x => x.e.Act == Act.DoorEase && x.e.Target == 0)) doors++;
            }
            ok(early == 0 && first >= 19 && second >= 18 && more == 0 && soonest >= 90 && doors >= 16 && lamps >= 19, $"the house turns twice (early {early}, first {first}, second {second}, extra {more}, gap {soonest:0}s, doors {doors}, silences {lamps})");
        }
        bool ToHunt(GhostBrain b, Senses s) { for (float t = 0; t < 500; t += Dt) { foreach (var q in s.Souls) q.Sanity = 5; b.Tick(Dt, s); b.Events.Clear(); if (b.Mood == Mood.Hunting) return true; } return false; }
        // ---- it pretends to give up on your hiding place; holding still and quiet still saves you, a word doesn't ----
        {
            int backs = 0, listened = 0, died = 0, spoke = 0, caught = 0;
            for (int seed = 0; seed < 120; seed++)
            {
                for (int talk = 0; talk < 2; talk++)
                {
                    var b = Make("Wailer", seed); var me = At(spots[seed % spots.Length].At); me.Hidden = true; var s = With(me); if (!ToHunt(b, s)) continue;
                    Play(b, s, GhostBrain.RiseTime + .1f); b.Pos = nav.Nearest(spots[seed % spots.Length].Front);
                    var check = typeof(GhostBrain).GetMethod("Check", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); check.Invoke(b, new object[] { spots[seed % spots.Length].Index });
                    bool back = false, heard = false, stood = false;
                    for (float t = 0; t < 30 && b.Mood == Mood.Hunting && me.Alive; t += Dt)
                    {
                        b.Tick(Dt, s); foreach (var e in b.Events) { if (e.Act == Act.Prowl && e.Word == "1") back = true; if (back && e.Act == Act.Listen) stood = true; } b.Events.Clear();
                        if (talk == 1 && stood && !heard) { me.Noise = .5f; heard = true; spoke++; }
                    }
                    if (talk == 0) { if (back) { backs++; if (stood) listened++; if (!me.Alive) died++; } } else if (heard && !me.Alive) caught++;
                }
            }
            ok(backs > 15 && listened > backs * .8f && died == 0, $"the double back: comes back quiet and listens, silence survives it (backs {backs}, listened {listened}, died {died})");
            ok(spoke > 10 && caught >= spoke * .8f, $"speaking while it listens gets you found ({caught}/{spoke})");
        }
        // ---- searching, it sometimes tries the handle; chasing, it beats the door ----
        {
            int tried = 0, banged = 0, eased = 0, quick = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var b = Make("Wailer", seed); var me = At(new P(7, 4)); var s = With(me); if (!ToHunt(b, s)) continue;
                // Everything is shut and there is nobody to find: it can only search.
                me.Inside = false; s.Closed = d => !d.arch; float latchAt = -1; int before = eased;
                for (float t = 0; t < 25 && b.Mood == Mood.Hunting; t += Dt)
                {
                    b.Tick(Dt, s); foreach (var e in b.Events) { if (e.Act == Act.Latch) { tried++; latchAt = b.Clock; } if (e.Act == Act.DoorBang) banged++; if (e.Act == Act.DoorEase) { eased++; if (latchAt < 0 || b.Clock - latchAt < b.Type.DoorTime - .1f) quick++; } } b.Events.Clear();
                }
            }
            ok(tried > 15 && banged > 15 && eased >= tried * .7f && quick == 0, $"handles and fists (tried {tried}, beaten {banged}, swung {eased}, too soon {quick})");
        }
    }
}

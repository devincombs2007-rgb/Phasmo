using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class GhostAITests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        var spots = GhostBrain.HideSpots(h);
        ok(spots.Length == 5, "five hiding places, two of them in the cellar");
        foreach (var s in spots) ok(nav.Walkable(s.Front) && s.Room != null && nav.Path(new P(7, 1), s.Front).Count > 0, "can walk up to hiding place " + s.Index);
        GhostType Kind(string n) => GhostBook.All.First(g => g.Name == n);
        const float Dt = .05f;

        GhostBrain Make(string kind, int seed) => new GhostBrain(h, nav, Rules.All[1], seed, Kind(kind));
        Soul At(P p, int id = 0, float sanity = 5) => new Soul { Id = id, At = p, Inside = true, Sanity = sanity };
        Senses With(params Soul[] q) { var s = new Senses(); s.Souls.AddRange(q); return s; }
        // Runs until a hunt has started (events are handed to `saw`), false if none came.
        bool ToHunt(GhostBrain b, Senses s, List<Happening> saw)
        {
            for (float t = 0; t < 400; t += Dt) { b.Tick(Dt, s); saw.AddRange(b.Events); b.Events.Clear(); if (b.Mood == Mood.Hunting) return true; }
            return false;
        }
        void Play(GhostBrain b, Senses s, float time, List<Happening> saw, Action each = null)
        {
            for (float t = 0; t < time; t += Dt) { each?.Invoke(); b.Tick(Dt, s); saw.AddRange(b.Events); b.Events.Clear(); }
        }

        // ---- a hunt gives you a moment ----
        {
            var b = Make("Haint", 4); var me = At(new P(7, 4)); var s = With(me); var saw = new List<Happening>(); ok(ToHunt(b, s, saw), "hunt starts");
            me.At = b.Pos; var from = b.Pos; Play(b, s, GhostBrain.RiseTime - .2f, saw); ok(me.Alive && P.Dist(from, b.Pos) < .01f, "it stands still when a hunt starts");
            Play(b, s, 1, saw); ok(!me.Alive, "then it takes you if you're still standing there");
        }
        // ---- silent hiding, every kind that doesn't have a memory of you ----
        foreach (var g in GhostBook.All)
        {
            int deaths = 0, checks = 0;
            for (int seed = 0; seed < 12; seed++)
            {
                var b = new GhostBrain(h, nav, Rules.All[1], seed, g); var me = At(spots[seed % 3].At); me.Hidden = true; var s = With(me); var saw = new List<Happening>(); if (!ToHunt(b, s, saw)) continue; saw.Clear();
                for (float t = 0; t < 34 && b.Mood == Mood.Hunting; t += Dt) Play(b, s, Dt, saw);
                deaths += me.Alive ? 0 : 1; checks += saw.Count(e => e.Act == Act.Check);
            }
            ok(deaths == 0, $"{g.Name}: quiet in a hiding place you weren't seen entering is safe ({deaths} died, {checks} checks)");
        }
        // ---- talking while it stands at the door does not end well ----
        {
            int deaths = 0, checks = 0, rips = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var b = Make("Hollow Child", seed); var me = At(spots[0].At); me.Hidden = true; var s = With(me); var saw = new List<Happening>(); if (!ToHunt(b, s, saw)) continue; bool checkedMine = false;
                for (float t = 0; t < 34 && b.Mood == Mood.Hunting && me.Alive; t += Dt)
                {
                    saw.Clear(); Play(b, s, Dt, saw);
                    foreach (var e in saw) { if (e.Act == Act.Check && e.Word == "0") { checkedMine = true; me.Noise = .16f; } if (e.Act == Act.Rip && e.Word == "0") rips++; }
                }
                if (checkedMine) { checks++; if (!me.Alive) deaths++; }
            }
            ok(checks > 8 && deaths >= checks * .9f, $"a whisper at the door gives you away: {deaths} of {checks}"); ok(rips >= deaths, "the door is torn open first");
        }
        // ---- gear left on doesn't betray you in there (you can't reach the switch) ----
        {
            int deaths = 0; for (int seed = 0; seed < 12; seed++) { var b = Make("Haint", seed); var me = At(spots[seed % 3].At); me.Hidden = me.Gear = true; var s = With(me); var saw = new List<Happening>(); if (ToHunt(b, s, saw)) Play(b, s, 34, saw); if (!me.Alive) deaths++; }
            ok(deaths == 0, "a tool left on in a closet is not a death sentence: " + deaths);
        }
        // ---- it watched you climb in ----
        {
            var wardrobe = spots.First(x => x.Room.name == "Bedroom");
            int deaths = 0, tries = 0;
            for (int seed = 0; seed < 20; seed++)
            {
                var b = Make("Haint", seed); var me = At(new P(7, 4)); var s = With(me); var saw = new List<Happening>(); if (!ToHunt(b, s, saw)) continue;
                b.Pos = nav.Nearest(new P(9.3f, 1.5f)); me.At = wardrobe.Front; me.Torch = true; Play(b, s, GhostBrain.RiseTime + .1f, saw); if (!me.Alive) continue; tries++;
                me.Hidden = true; me.Torch = false; saw.Clear(); Play(b, s, .15f, saw); me.At = wardrobe.At; Play(b, s, 12, saw); if (!me.Alive) deaths++;   // flagged hidden before you are all the way in
            }
            ok(tries > 10 && deaths >= tries - 2, $"hiding while it looks at you fails: {deaths} of {tries}");
        }
        // ---- the Hollow Child remembers ----
        {
            var b = Make("Hollow Child", 3); var me = At(spots[0].At); me.Hidden = true; var s = With(me); var saw = new List<Happening>(); ToHunt(b, s, saw); int hunts = 0; bool died = false;
            for (int i = 0; i < 40 && !died; i++) { while (b.Mood == Mood.Hunting && me.Alive) Play(b, s, Dt, saw); hunts++; died = !me.Alive; if (!died) ToHunt(b, s, saw); }
            ok(died && hunts >= 2, $"the Hollow Child finds a reused hiding place, but never on the first hunt (after {hunts})");
        }
        // ---- closed doors ----
        foreach (var g in GhostBook.All)
        {
            var open = new HashSet<string>(); int bangs = 0, opened = 0, through = 0; bool early = false;
            for (int seed = 0; seed < 6; seed++)
            {
                var b = new GhostBrain(h, nav, Rules.All[2], seed, g); var me = At(new P(9.3f, 4.15f)); me.Hidden = true; var s = With(me); s.Closed = d => !open.Contains(d.name); var saw = new List<Happening>(); if (!ToHunt(b, s, saw)) continue; open.Clear();
                var banged = new Dictionary<string, float>(); float clock = 0; var was = b.Pos;
                for (float t = 0; t < 45 && b.Mood == Mood.Hunting; t += Dt)
                {
                    saw.Clear(); b.Tick(Dt, s); clock += Dt; saw.AddRange(b.Events); b.Events.Clear();
                    foreach (var e in saw) { if (e.Act == Act.DoorBang || e.Act == Act.Latch) { bangs++; banged[e.Word] = clock; } if (e.Act == Act.DoorOpen || e.Act == Act.DoorEase) { opened++; open.Add(e.Word); early |= !banged.ContainsKey(e.Word) || clock - banged[e.Word] < g.DoorTime - .2f; } }
                    if (b.Mood == Mood.Hunting && P.Dist(was, b.Pos) < .5f) foreach (var d in h.doors) if (!d.arch && d.b != "Outside" && !open.Contains(d.name)) { bool x = d.axis == "x"; float a = x ? was.z - d.z : was.x - d.x, c = x ? b.Pos.z - d.z : b.Pos.x - d.x, along = x ? b.Pos.x - d.x : b.Pos.z - d.z; if (a * c < 0 && Math.Abs(along) < d.width / 2 && g.Name != "Visitor") through++; }
                    was = b.Pos;
                }
            }
            ok(bangs > 0 && opened > 0 && !early && through == 0, $"{g.Name}: closed doors are beaten open before it passes (bangs {bangs}, opened {opened}, early {early}, through {through})");
        }
        // ---- salt and smoke still work ----
        {
            var b = Make("Haint", 9); var me = At(new P(7, 4)); var s = With(me); var saw = new List<Happening>(); ToHunt(b, s, saw); me.At = b.Pos; ok(b.Repel(b.Pos), "smoke reaches it"); Play(b, s, 3, saw); ok(me.Alive, "it can't hurt you while blinded");
        }
        // ---- it listens ----
        {
            int listens = 0; for (int seed = 0; seed < 8; seed++) { var b = Make("Listener", seed); var me = At(new P(9.3f, 4.15f)); me.Hidden = true; var s = With(me); var saw = new List<Happening>(); if (ToHunt(b, s, saw)) Play(b, s, 34, saw); listens += saw.Count(e => e.Act == Act.Listen); }
            ok(listens > 5, "the Listener stops to listen: " + listens);
        }
        // ---- pacing: quiet, then payoff, never constant ----
        foreach (var g in GhostBook.All)
        {
            var kinds = new HashSet<string>(); int big = 0, small = 0; float closest = 999, longestQuiet = 0, lastBig = -999, last = 0; int vanished = 0, shown = 0, offMap = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                var b = new GhostBrain(h, nav, Rules.All[1], seed, g); var me = At(new P(7, 3), 0, 100); var s = With(me); s.Lit = r => true; s.Closed = d => d.name == "Bathroom Door" || d.name == "Kitchen Door"; lastBig = -999; last = 0; var beat = Beat.Quiet; float clock = 0;
                for (float t = 0; t < 900; t += Dt)
                {
                    me.Sanity = g.HuntAt + 8; if ((int)t % 40 == 0) { me.At = nav.Nearest(new P(7, 1 + (int)(t / 40) % 9)); me.Yaw = (t * 7) % 360; }
                    b.Tick(Dt, s); clock += Dt;
                    if (b.Mood == Mood.Showing && b.Apparition != "cross" && h.RoomAt(b.Pos.x, b.Pos.z) == null) offMap++;
                    if (b.Pacing == Beat.Payoff && beat != Beat.Payoff) { big++; closest = Math.Min(closest, clock - lastBig); lastBig = clock; }
                    beat = b.Pacing;
                    foreach (var e in b.Events) { if (e.Act == Act.Show) { shown++; kinds.Add(e.Word); } else if (e.Act == Act.Vanish) vanished++; else if (e.Act == Act.Approach || e.Act == Act.SlamAll || e.Act == Act.BulbPop || e.Act == Act.DoorCreep || e.Act == Act.LightOut) kinds.Add(e.Act.ToString()); else small++; if (e.Act != Act.WarnHunt && e.Act != Act.StartHunt && e.Act != Act.EndHunt) { longestQuiet = Math.Max(longestQuiet, clock - last); last = clock; } }
                    b.Events.Clear(); if (!me.Alive) me.Alive = true;
                }
            }
            ok(big >= 40 && closest > 30, $"{g.Name}: set pieces are spaced out ({big}, closest {closest:0}s)"); ok(kinds.Count >= 7, $"{g.Name}: varied events ({string.Join(",", kinds)})"); ok(longestQuiet < 150, $"{g.Name}: never dead for long ({longestQuiet:0}s)"); ok(shown - vanished <= 8 && shown >= 20 && offMap == 0, $"{g.Name}: apparitions come and go ({shown}/{vanished}, off map {offMap})");
        }
        // ---- the Visitor changes rooms, and a player's machine can follow it ----
        {
            bool moved = false;
            for (int seed = 0; seed < 30 && !moved; seed++)
            {
                var host = Make("Visitor", seed); var client = Make("Visitor", seed); ok(host.Lair.name == client.Lair.name && host.Who.Full == client.Who.Full, "same seed, same ghost"); var first = host.Lair;
                var me = At(new P(7, 3), 0, 100); var s = With(me);
                for (float t = 0; t < 900 && host.Lair == first; t += .1f) { me.Sanity = 100; host.Tick(.1f, s); host.Events.Clear(); }
                if (host.Lair == first) continue; moved = true;
                client.MoveLair(h.rooms[Array.IndexOf(h.rooms, host.Lair)]); client.Clock = host.Clock; client.Pos = host.Pos; var mid = new P(host.Lair.CX, host.Lair.CZ);
                ok(client.Lair == host.Lair && Math.Abs(client.Temperature(mid, true) - host.Temperature(mid, true)) < .01f, "the player reads the right cold room");
            }
            ok(moved, "the Visitor does move");
        }
        // ---- the Wailer's cry ----
        {
            int measured = 0; float worst = 99, most = 0;
            for (int seed = 0; seed < 600 && measured < 4; seed++)
            {
                var b = Make("Wailer", seed); var me = At(new P(7, 3), 0, 100); var s = With(me); var sanity = new List<float>(); int cry = -1;
                for (int i = 0; i < 4000; i++)
                {
                    me.At = b.Pos; b.Tick(Dt, s); sanity.Add(me.Sanity); bool cried = b.Events.Any(e => e.Act == Act.Cry); b.Events.Clear();
                    if (cry < 0 && cried) { if (i < 600) break; cry = i; }
                    if (cry >= 0 && i >= cry + 599) break;
                }
                if (cry < 0 || sanity.Count < cry + 600) continue; bool calm = true; for (int i = cry - 599; i < cry + 600; i++) calm &= sanity[i - 1] - sanity[i] < .02f; if (!calm) continue;
                float before = sanity[cry - 600] - sanity[cry - 1], after = sanity[cry] - sanity[cry + 599], ratio = after / before; measured++; worst = Math.Min(worst, ratio); most = Math.Max(most, ratio);
            }
            ok(measured >= 3 && worst > 1.9f && most < 2.1f, $"after her cry sanity drains twice as fast ({measured} measured, {worst:0.00} to {most:0.00} times)");
        }
        // ---- the Borrower ----
        {
            int calls = 0, lures = 0; bool own = false;
            for (int seed = 0; seed < 20; seed++)
            {
                var b = Make("Borrower", seed); var a = At(new P(9.3f, 4.15f), 0); a.Hidden = true; var c = At(new P(3, 8), 1); c.Hidden = true; var s = With(a, c); s.Voices = new List<int> { 0, 1 }; var saw = new List<Happening>(); ToHunt(b, s, saw); Play(b, s, 34, saw);
                foreach (var e in saw) if (e.Act == Act.Lure && e.Word != "trap") { if (e.Word == "call") calls++; else lures++; own |= e.Voice == e.Target; }
            }
            ok(calls > 0 && lures > 0 && !own, $"it calls in a friend's voice ({lures} lures, {calls} calls mid-hunt)");
        }
        // ---- words matter ----
        {
            var b = Make("Haint", 2); var me = At(new P(7, 3), 0, 100); var s = With(me); b.Pos = me.At; b.Hear("i am not scared of you", 0, s); ok(b.Pacing == Beat.Build, "taunting brings the next scare on");
            b.Hear("rest in peace", 0, s); ok(b.Pacing == Beat.Quiet, "kindness buys quiet");
        }
    }
}

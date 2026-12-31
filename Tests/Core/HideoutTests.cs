using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading;
using Phasmo.Core;

/// <summary>The balls, the darts, the board, the trophies, and four players sharing one court over a real connection.</summary>
static class HideoutTests
{
    public static void Run(Action<bool, string> ok)
    {
        Shots(ok); Meter(ok); Counting(ok); Chaos(ok); DartBoard(ok); Board(ok); Trophies(ok); Bytes(ok); Crew(ok);
    }

    static H3 Feet(float x, float z) => new H3(x, 0, z);

    // Puts a ball in a player's hands, shoots it and waits for it to come down. True for a basket.
    static bool Shoot(HideoutCourt c, H3 feet, float yawOff, float meter, out bool clean)
    {
        var b = c.Ball[0]; b.State = BallState.Held; b.Holder = 0; b.Shooter = -1; b.Pos = feet + new H3(0, 1, 0);
        for (int i = 1; i < HideoutCourt.Balls; i++) { c.Ball[i].State = BallState.Held; c.Ball[i].Holder = 9; }
        float yaw = Shooting.HoopYaw(feet) + yawOff; var from = Shooting.Release(feet, yaw); clean = false;
        c.Events.Clear(); if (!c.Shoot(0, from, Shooting.Velocity(from, yaw, meter), feet)) return false;
        for (int i = 0; i < 600; i++)
        {
            c.Tick(1f / 120);
            foreach (var e in c.Events) { if (e.Cue == CourtCue.Make) { clean = e.Clean; return true; } if (e.Cue == CourtCue.Miss) return false; }
            c.Events.Clear();
        }
        return false;
    }

    static void Shots(Action<bool, string> ok)
    {
        int made = 0, tried = 0, swished = 0; var missed = new List<string>();
        for (float d = 1.2f; d <= 9.5f; d += .35f)
            for (int a = -55; a <= 55; a += 11)
            {
                float r = a * MathF.PI / 180; var feet = Feet(HideoutLayout.Rim.X - d * MathF.Cos(r), HideoutLayout.HoopZ + d * MathF.Sin(r));
                if (Math.Abs(feet.X) > 7.6f || Math.Abs(feet.Z) > 5.6f || HideoutLayout.Solids.Any(s => feet.X > s.Min.X - .2f && feet.X < s.Max.X + .2f && feet.Z > s.Min.Z - .2f && feet.Z < s.Max.Z + .2f && s.Min.Y < 1.5f)) continue;
                tried++; if (Shoot(new HideoutCourt(), feet, 0, Shooting.Sweet, out bool clean)) { made++; if (clean) swished++; } else missed.Add($"{d:0.0}m@{a}");
            }
        Console.WriteLine($"  hideout: green shots {made}/{tried} in, {swished} clean");
        ok(tried > 120 && made >= tried * .97f, $"a perfectly timed shot goes in: {made}/{tried} {string.Join(" ", missed.Take(8))}");
        ok(swished >= made * .85f, "most perfect shots are clean: " + swished + "/" + made);

        foreach (float d in new[] { 2.5f, 4.5f, 6.5f })
        {
            var feet = Feet(HideoutLayout.Rim.X - d, HideoutLayout.HoopZ);
            ok(!Shoot(new HideoutCourt(), feet, 0, .2f, out _), "way early misses from " + d);
            ok(!Shoot(new HideoutCourt(), feet, 40, Shooting.Sweet, out _), "looking well wide misses from " + d);
            ok(Shoot(new HideoutCourt(), feet, 4, Shooting.Sweet, out _), "a slightly crooked aim is forgiven from " + d);
        }
    }

    static void Meter(Action<bool, string> ok)
    {
        ok(Shooting.Meter(0) == 0 && Math.Abs(Shooting.Meter(Shooting.Rise) - 1) < 1e-4 && Shooting.Meter(Shooting.Rise * 1.5f) < .8f, "meter fills then drains");
        ok(Shooting.Window(2) > Shooting.Window(7), "long shots have a smaller green");
        ok(Shooting.Verdict(Shooting.Sweet, 4) == "Green" && Shooting.Verdict(.4f, 4) == "Early" && Shooting.Verdict(.98f, 4) == "Late", "release verdicts");
    }

    static void Counting(Action<bool, string> ok)
    {
        var c = new HideoutCourt(); var at = Feet(2.5f, -2.3f);
        ok(!c.Pick(0, 0, Feet(-6, 4)), "can't pick a ball up from across the room");
        ok(!c.Pick(0, 7, at) && !c.Pick(0, -1, at), "no such ball");
        ok(c.Pick(0, 0, at) && c.HeldBy(0) == c.Ball[0], "picked up");
        ok(!c.Pick(0, 1, at), "one ball at a time");
        ok(!c.Pick(1, 0, at), "can't take a ball out of a hand");
        ok(c.Pick(1, 1, at), "a second player gets their own");
        ok(!c.Shoot(2, new H3(2, 2, -2), new H3(1, 5, 1), at), "can't shoot without a ball");
        ok(!c.Shoot(0, new H3(-7, 2, 5), new H3(1, 5, 1), at), "can't shoot from somewhere you aren't");
        ok(!c.Shoot(0, new H3(2.5f, 2, -2.3f), new H3(80, 5, 1), at), "no impossible throws");
        ok(!c.Shoot(0, new H3(float.NaN, 2, -2), new H3(1, 5, 1), at), "no nonsense numbers");
        ok(c.Drop(0, at) && c.HeldBy(0) == null && c.Ball[0].State == BallState.Loose, "dropped");
        for (int i = 0; i < 600; i++) c.Tick(.02f);
        ok(c.Ball[0].Pos.Y >= HideoutCourt.Radius - .001f && c.Ball[0].Pos.Y < .7f, "a dropped ball settles");
        for (int i = 0; i < 3000; i++) c.Tick(.02f);
        ok(c.Ball[0].State == BallState.Racked, "a forgotten ball goes back on the rack");
        ok(c.Ball[2].State == BallState.Racked && (c.Ball[2].Pos - HideoutLayout.Rack(2)).Length < .001f, "an untouched ball stays put");

        // counting: makes, streak, points
        c = new HideoutCourt(); var near = Feet(HideoutLayout.Rim.X - 3, HideoutLayout.HoopZ); var deep = Feet(HideoutLayout.Rim.X - 7, HideoutLayout.HoopZ);
        for (int i = 0; i < 3; i++) Shoot(c, near, 0, Shooting.Sweet, out _);
        Shoot(c, deep, 0, Shooting.Sweet, out _);
        var l = c.Of(0); ok(l.Makes == 4 && l.Tries == 4 && l.Streak == 4 && l.Points == 9 && l.Longest > 6.9f, $"the board counts: {l.Makes}/{l.Tries} streak {l.Streak} points {l.Points}");
        Shoot(c, near, 0, .15f, out _); ok(l.Tries == 5 && l.Streak == 0 && l.BestStreak == 4, "a miss ends the streak but not the best");

        // leaving
        c = new HideoutCourt(); c.Pick(2, 0, at); c.Of(2).Makes = 3; c.Keep(new[] { 0 }, id => at);
        ok(c.HeldBy(2) == null && c.Ball[0].State == BallState.Loose && !c.Lines.ContainsKey(2), "a leaver drops the ball and leaves the board");
    }

    static void Chaos(Action<bool, string> ok)
    {
        var rng = new Random(5); var c = new HideoutCourt(); bool inside = true, finite = true; int events = 0;
        for (int step = 0; step < 12000; step++)
        {
            int who = rng.Next(4); var b = c.Ball[rng.Next(4)];
            var feet = Feet(b.Pos.X, b.Pos.Z);
            if (c.HeldBy(who) == null) c.Pick(who, b.Id, feet);
            else if (rng.Next(20) == 0) { var from = new H3(feet.X, 2, feet.Z); c.Shoot(who, from, new H3(rng.Next(-90, 91) / 10f, rng.Next(-60, 101) / 10f, rng.Next(-90, 91) / 10f), feet); }
            c.Tick(.025f);
            foreach (var q in c.Ball)
            {
                finite &= q.Pos.Finite && q.Vel.Finite;
                if (q.State == BallState.Loose) inside &= Math.Abs(q.Pos.X) <= HideoutLayout.HalfX && Math.Abs(q.Pos.Z) <= HideoutLayout.HalfZ && q.Pos.Y > 0 && q.Pos.Y <= HideoutLayout.Height;
            }
            events += c.Events.Count; c.Events.Clear();
        }
        ok(finite && inside, "five minutes of wild throwing never loses a ball");
        ok(events > 500, "and they make noise: " + events);
    }

    static void DartBoard(Action<bool, string> ok)
    {
        const float s = HideoutLayout.DartScale;
        ok(Darts.Score(0, 0, out _) == 50 && Darts.Score(0, .012f * s, out _) == 25, "bull and outer bull");
        ok(Darts.Score(0, .06f * s, out _) == 20 && Darts.Score(.06f * s, 0, out _) == 6 && Darts.Score(0, -.06f * s, out _) == 3 && Darts.Score(-.06f * s, 0, out _) == 11, "the numbers are where they belong");
        ok(Darts.Score(0, .103f * s, out int ring) == 60 && ring == 3 && Darts.Score(0, .166f * s, out ring) == 40 && ring == 2 && Darts.Score(0, .2f * s, out ring) == 0 && ring == 0, "triple, double, off the board");
        var feet = Feet(HideoutLayout.Dart.X, HideoutLayout.DartLine); var from = new H3(feet.X + .15f, 1.55f, feet.Z + .3f);
        var c = new HideoutCourt(); ok(c.Throw(0, from, Darts.Velocity(from, 0, .103f * s), feet) && c.Darts[0].Points == 60, "a throw lands where it was aimed: " + c.Darts.FirstOrDefault().Points);
        c.Throw(0, from, Darts.Velocity(from, 0, 0), feet); c.Throw(0, from, Darts.Velocity(from, 0, .06f * s), feet);
        ok(c.Of(0).LastRound == 130 && c.Of(0).BestRound == 130 && c.Darts.Count == 3, "three darts make a round");
        c.Throw(0, from, Darts.Velocity(from, 0, 0), feet); ok(c.Darts.Count == 1 && c.Of(0).DartSum == 50 && c.Of(0).BestRound == 130, "a new round pulls your darts out");
        ok(!c.Throw(0, new H3(-6, 1.5f, 5.6f), new H3(0, 0, 9), Feet(-6, 5.6f)), "no dunking darts from past the line");
        var (x0, y0) = Darts.Sway(3, 0); var (x1, y1) = Darts.Sway(3, Darts.Steady);
        ok(MathF.Abs(x0) + MathF.Abs(y0) > MathF.Abs(x1) + MathF.Abs(y1), "waiting steadies your hand");
    }

    static void Board(Action<bool, string> ok)
    {
        var a = new HousePostings().For(1234); var b = new HousePostings().For(1234); var z = new HousePostings().For(99);
        ok(a.Count == 3 && a.Zip(b, (p, q) => p.Client == q.Client && p.Call == q.Call && p.NightSeed == q.NightSeed && p.BonusPay == q.BonusPay).All(x => x), "the same seed pins up the same sheets");
        ok(a.Select(p => p.NightSeed).Intersect(z.Select(p => p.NightSeed)).Count() == 0, "another seed, other nights");
        ok(a.Select(p => p.Client).Distinct().Count() == 3 && a.All(p => p.NightSeed > 0 && p.Difficulty >= 0 && p.Difficulty < Rules.All.Length && p.BonusPay > 0), "three different, sensible sheets");
        var p0 = new Posting { Bonus = BonusRule.EveryoneOut, BonusPay = 40 };
        ok(p0.Earned(false, true, false) == 40 && p0.Earned(true, false, true) == 0, "bonus only for its own condition");
    }

    static void Trophies(Action<bool, string> ok)
    {
        var t = new TrophyBook(); t.Job("Wailer", true, false, 180); t.Job("Haint", false, true, 25); t.Job("Wailer", true, true, 90);
        ok(t.Jobs == 3 && t.Right == 2 && t.CameHome == 1 && t.Named("Wailer") == 2 && t.Named("Haint") == 0 && t.BestHaul == 180, "jobs recorded");
        ok(t.AddPhoto("Handprint", 1, 5, "Dev") && t.AddPhoto("Handprint", 3, 13, "Brex") && !t.AddPhoto("Handprint", 2, 8, "Dev") && t.Photos.Count == 1 && t.Photos[0].By == "Brex", "the best of each thing");
        foreach (var n in new[] { "Salt", "Writing", "Ward", "Remains", "The ghost", "Footprint" }) t.AddPhoto(n, 2, n.Length, "x|~;=y");
        ok(t.Photos.Count == TrophyBook.Frames && t.Photos[0].Stars == 3 && t.Photos.All(p => p.By == "xy" || p.By == "Brex"), "five frames, names made safe");
        t.Shot(true, 6, 6.4f); t.Shot(false, 0, 9); t.Round(140);
        var u = TrophyBook.Load(t.Save());
        ok(u.Save() == t.Save() && u.Named("Wailer") == 2 && u.BestStreak == 6 && Math.Abs(u.Longest - 6.4f) < .02f && u.Makes == 1 && u.Tries == 2 && u.BestRound == 140, "saves and loads");
        var m = u.Milestones(); ok(m.Single(x => x.Name == "Hot Hand").Done && m.Single(x => x.Name == "Barn Burner").Done && m.Single(x => x.Name == "Ton Up").Done && !m.Single(x => x.Name == "Field Guide").Done && m.Single(x => x.Name == "First Call").Done, "milestones");
        foreach (var bad in new[] { null, "", "T1", "T1|1,2|a|b", "T2|0,0,0,0,0,0,0,0,0||", "T1|0,0,0,0,0,0,0,0,x||", "T1|-1,0,0,0,0,0,0,0,0||", new string('|', 9000), "T1|1,0,0,0,0,0,0,0,0|Nobody=3;Haint=;=2|a~b~c~d;~~~" })
            ok(TrophyBook.Load(bad).Kinds == 0 && TrophyBook.Load(bad).Photos.Count == 0, "a damaged save is a fresh one");
    }

    static void Bytes(Action<bool, string> ok)
    {
        var c = new HideoutCourt(); c.Pick(2, 1, Feet(2.6f, -2.3f)); c.Of(2).Makes = 7; c.Of(2).Tries = 11; c.Darts.Add(new Stuck { Player = 3, Points = 60, Ring = 3, X = .01f, Y = .16f });
        var d = HideoutWire.Snapshot(c, 4321, 2); var got = new HideoutCourt { Authority = false };
        ok(HideoutWire.ReadSnapshot(got, d, 0, out int seed, out int pick) && seed == 4321 && pick == 2 && got.HeldBy(2)?.Id == 1 && got.Of(2).Makes == 7 && got.Darts.Count == 1 && got.Darts[0].Points == 60, "snapshot round trip");
        ok(d.Length < 1100, "a snapshot fits in one packet: " + d.Length);
        var full = new HideoutCourt(); for (int i = 0; i < 4; i++) full.Of(i); for (int i = 0; i < 12; i++) full.Darts.Add(new Stuck()); ok(HideoutWire.Snapshot(full, 1, 0).Length < 1100, "even a full one: " + HideoutWire.Snapshot(full, 1, 0).Length);
        var e = new CourtEvent { Cue = CourtCue.Make, Player = 3, Ball = 2, Points = 3, Strength = 6.5f, At = HideoutLayout.Rim, Clean = true };
        ok(HideoutWire.ReadEvent(HideoutWire.Event(e), out var f) && f.Cue == e.Cue && f.Player == 3 && f.Points == 3 && f.Clean && f.Strength == 6.5f, "event round trip");
        var rng = new Random(1); bool threw = false; var host = new HideoutCourt();
        for (int i = 0; i < 6000; i++)
        {
            var junk = new byte[rng.Next(0, 300)]; rng.NextBytes(junk); if (junk.Length > 0) junk[0] = (byte)(HideoutWire.Ask + i % 3);
            if (i % 2 == 0 && junk.Length > 0) junk = d.Take(rng.Next(1, d.Length)).ToArray();
            try { HideoutWire.Serve(host, junk, 1, default); HideoutWire.ReadSnapshot(got, junk, 0, out _, out _); HideoutWire.ReadEvent(junk, out _); } catch { threw = true; }
        }
        ok(!threw, "junk packets are ignored");
        ok(HideoutWire.Mine(d) && !HideoutWire.Mine(new byte[] { 40, 1 }) && !HideoutWire.Mine(new byte[] { 4, 1 }), "doesn't claim other people's packets");
    }

    static bool Spin(int ms, Func<bool> until, Action pump)
    {
        var w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { pump(); if (until()) return true; Thread.Sleep(2); }
        return until();
    }

    // A host and three joiners on real sockets: each takes a ball and shoots; everyone must see the same balls and the same score.
    static void Crew(Action<bool, string> ok)
    {
        using var host = Net.Host("Dev", 0); var at = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        var court = new HideoutCourt(); var feet = new Dictionary<int, H3> { { 0, Feet(2.3f, -2.3f) } };
        for (int i = 1; i < 4; i++) feet[i] = Feet(2.3f + i * .34f, -2.3f);
        var joiners = new List<(Net net, HideoutCourt court, List<CourtEvent> news)>(); int seenSeed = 0, seenPick = -1;
        host.Got += (id, d) => { if (HideoutWire.Mine(d)) HideoutWire.Serve(court, d, id, feet[id]); };
        for (int i = 0; i < 3; i++)
        {
            var n = Net.Client("P" + i); var mine = new HideoutCourt { Authority = false }; var news = new List<CourtEvent>();
            n.Got += (id, d) => { if (d[0] == HideoutWire.State) { if (HideoutWire.ReadSnapshot(mine, d, n.Me, out int s, out int p)) { seenSeed = s; seenPick = p; } } else if (HideoutWire.ReadEvent(d, out var e)) news.Add(e); };
            joiners.Add((n, mine, news));
        }
        var tick = Stopwatch.StartNew(); double sent = 0, last = 0; int hostMakes = 0;
        void Pump()
        {
            double now = tick.Elapsed.TotalSeconds; float dt = (float)Math.Min(.05, now - last); last = now;
            host.Poll(); court.Tick(dt); foreach (var e in court.Events) { if (e.Cue == CourtCue.Make) { hostMakes++; host.Send(HideoutWire.Event(e), true); } } court.Events.Clear();
            if (now - sent > .05) { sent = now; host.SendLatest(HideoutWire.Channel, HideoutWire.Snapshot(court, 777, 1)); }
            foreach (var j in joiners) { j.net.Poll(); j.court.Tick(dt); j.court.Events.Clear(); }
        }
        foreach (var j in joiners) { j.net.Join(at); ok(Spin(1500, () => j.net.Connected, Pump), "joins the hideout"); }
        foreach (var j in joiners) j.net.Send(HideoutWire.Request(HideoutWire.Do.Pick, j.net.Me), true);
        ok(Spin(1500, () => joiners.All(j => j.court.Ball.Count(b => b.State == BallState.Held) == 3), Pump), "everyone sees who holds which ball");
        // a ball someone else holds can't be taken
        joiners[0].net.Send(HideoutWire.Request(HideoutWire.Do.Drop), true); joiners[0].net.Send(HideoutWire.Request(HideoutWire.Do.Pick, joiners[1].net.Me), true);
        Spin(300, () => false, Pump); ok(court.Ball[joiners[1].net.Me].Holder == joiners[1].net.Me, "the host doesn't let a ball be snatched");
        foreach (var j in joiners.Skip(1))
        {
            var me = feet[j.net.Me]; float yaw = Shooting.HoopYaw(me); var from = Shooting.Release(me, yaw); var v = Shooting.Velocity(from, yaw, Shooting.Sweet);
            j.court.Shoot(j.net.Me, from, v, me); j.court.Ball[j.net.Me].Pending = .6f;     // the joiner sees it leave at once
            j.net.Send(HideoutWire.Request(HideoutWire.Do.Shoot, 0, from, v), true);
            ok(j.court.Ball[j.net.Me].State == BallState.Loose, "a joiner's ball leaves straight away");
            Spin(2600, () => false, Pump);
        }
        ok(hostMakes == 2, "both joiners' shots go in on the host: " + hostMakes);
        ok(joiners.All(j => j.news.Count(e => e.Cue == CourtCue.Make) == 2), "everyone hears about both baskets");
        ok(joiners.All(j => j.court.Lines.Values.Sum(l => l.Makes) == 2 && j.court.Lines.Values.Sum(l => l.Tries) == 2), "everyone's scoreboard agrees");
        ok(seenSeed == 777 && seenPick == 1, "the job board choice reaches the crew");
        Spin(500, () => false, Pump);
        ok(joiners.All(j => j.court.Ball.All(b => (b.Pos - court.Ball[b.Id].Pos).Length < .5f && b.State == court.Ball[b.Id].State)), "and the balls are where the host says");
        foreach (var j in joiners) j.net.Dispose();
    }
}

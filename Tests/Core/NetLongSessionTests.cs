using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using Phasmo.Core;

/// <summary>
/// A whole evening over a bad link, on a pretend clock: a host and three friends, in the hideout and then on a job, with
/// people leaving, crashing, dropping out and coming back. Every packet can be lost, doubled or overtaken. The network,
/// lobby, court and hideout messages are the game's own. The job itself lives in Unity, so it is stood in for here by a
/// table of values that changes by reliable events and is caught up the way Match does it.
/// </summary>
static class NetLongSessionTests
{
    const double Frame = 1.0 / 30;

    // ---------- the pretend wire ----------
    sealed class Air
    {
        public double Now; public int Loss = 10, Copy = 4; public double MinDelay = .004, MaxDelay = .09; public int Lost, Doubled, Carried, Blocked;
        readonly Random rng; readonly List<Link> links = new List<Link>(); readonly PriorityQueue<(Link to, byte[] d, IPEndPoint from), double> flying = new PriorityQueue<(Link, byte[], IPEndPoint), double>();
        public Air(int seed) => rng = new Random(seed);
        public Link Open(string ip, int port) { var l = new Link(this, new IPEndPoint(IPAddress.Parse(ip), port)); links.Add(l); return l; }
        public void Close(Link l) => links.Remove(l);
        public void Carry(Link from, byte[] d, IPEndPoint to)
        {
            if (from.Cut) return;
            bool everyone = to.Address.ToString().EndsWith(".255");
            foreach (var l in links)
            {
                if (l == from || l.At.Port != to.Port || !everyone && !l.At.Address.Equals(to.Address)) continue;
                Carried++;
                if (rng.Next(100) < Loss) { Lost++; continue; }
                int copies = rng.Next(100) < Copy ? 2 : 1; if (copies == 2) Doubled++;
                for (int i = 0; i < copies; i++) flying.Enqueue((l, (byte[])d.Clone(), from.At), Now + MinDelay + rng.NextDouble() * (MaxDelay - MinDelay));
            }
        }
        public void Step(double dt)
        {
            Now += dt;
            while (flying.TryPeek(out var p, out double due) && due <= Now) { flying.Dequeue(); if (!p.to.Cut && !p.to.Closed) p.to.In.Enqueue((p.d, p.from)); else Blocked++; }
        }
    }
    sealed class Link : ILink
    {
        readonly Air air; public readonly IPEndPoint At; public readonly Queue<(byte[] d, IPEndPoint from)> In = new Queue<(byte[], IPEndPoint)>(); public bool Cut, Closed;
        public Link(Air air, IPEndPoint at) { this.air = air; At = at; }
        public int Port => At.Port;
        public void Send(byte[] d, IPEndPoint to) { if (!Closed) air.Carry(this, d, to); }
        public int Receive(byte[] into, out IPEndPoint from) { from = null; if (In.Count == 0) return -1; var p = In.Dequeue(); p.d.CopyTo(into, 0); from = p.from; return p.d.Length; }
        public void Dispose() { Closed = true; air.Close(this); }
    }

    // ---------- the job, stood in for ----------
    const byte Event = 1, Ready = 2, Start = 3, Tick = 4, Where = 5, Talk = 6, LobbyByte = 40;
    const int Values = 40;
    static byte[] Pack(byte type, Action<BinaryWriter> f) { using var s = new MemoryStream(); using var w = new BinaryWriter(s); w.Write(type); f(w); w.Flush(); return s.ToArray(); }

    class Seat
    {
        public Net Net; public Link Link; public HideoutCourt Court = new HideoutCourt { Authority = false }; public LobbyState Lobby = new LobbyState();
        public H3 Feet; public readonly int[] World = new int[Values]; public bool Started, Ready, Gone = true, Crashed;
        public int BoardSeed, Posting, TicksIn = -1, TicksOut, Backwards, OutOfOrder, LastWhere = -1, VoiceIn; public double NextReady, NextAct, NextLobby, NextWhere; public int LeftCount; public bool SawTimeout;
        public readonly Dictionary<int, JitterBuffer> Ears = new Dictionary<int, JitterBuffer>();
    }
    class Guest { public int Id; public H3 Feet; public int TicksIn, TicksOut; public bool Started; }

    sealed class Session
    {
        public readonly Air Air = new Air(20261231); readonly Random rng = new Random(7); readonly Action<bool, string> ok;
        public Net Host; public readonly HideoutCourt Court = new HideoutCourt(); public readonly LobbyState Lobby = new LobbyState();
        public readonly Seat[] Seats = { new Seat(), new Seat(), new Seat() };
        readonly Dictionary<int, Guest> guests = new Dictionary<int, Guest>(); public readonly int[] World = new int[Values];
        public bool Job, Acting = true; int boardSeed = 12345, posting = 1, where, makes, voiceSent, voiceExpected, port = 50000;
        double nextSnap, nextHost, nextVoice, talkUntil; int talker = -1; ushort voiceSeq;
        public readonly List<string> Log = new List<string>(); public Exception Threw;

        public Session(Action<bool, string> ok)
        {
            this.ok = ok; Host = Net.Host("Dev", Air.Open("10.0.0.1", Net.Port), () => Air.Now);
            Host.Error += e => Threw ??= e;
            Host.Joined += (id, name) => { guests[id] = new Guest { Id = id }; Log.Add($"{Air.Now:0} join {id} {name}"); };
            Host.Left += id => { guests.Remove(id); Log.Add($"{Air.Now:0} left {id}{(Host.TimedOut ? " (lost)" : "")}"); };
            Host.Got += HostGot;
        }

        // ---------- joining ----------
        public void Join(int i)
        {
            var s = Seats[i]; var fresh = new Seat();
            fresh.Link = Air.Open("10.0.0." + (i + 2), ++port); fresh.Net = Net.Client("P" + i, fresh.Link, () => Air.Now); fresh.Gone = false; fresh.LeftCount = s.LeftCount; Seats[i] = fresh;
            fresh.Net.Error += e => Threw ??= e;
            fresh.Net.Got += (from, d) => ClientGot(fresh, d);
            fresh.Net.Left += _ => { fresh.LeftCount++; fresh.SawTimeout = fresh.Net.TimedOut; fresh.Gone = true; };
        }
        public void Leave(int i) { var s = Seats[i]; s.Net.Dispose(); s.Gone = true; }
        public void Crash(int i) { var s = Seats[i]; s.Crashed = true; s.Gone = true; s.Link.Cut = true; s.Link.Dispose(); }

        void HostGot(int from, byte[] d)
        {
            if (!guests.TryGetValue(from, out var g)) return;
            if (HideoutWire.Mine(d)) { if (!Job && d[0] == HideoutWire.Ask) HideoutWire.Serve(Court, d, from, g.Feet); return; }
            if (d[0] == LobbyByte) { Lobby.Read(d, true, from, 3); return; }
            var r = new BinaryReader(new MemoryStream(d)); switch (r.ReadByte())
            {
                case Ready: if (Job && !g.Started) { g.Started = true; CatchUp(from); } break;
                case Tick: int n = r.ReadInt32(); if (n != g.TicksIn) Seats[0].OutOfOrder++; g.TicksIn = n + 1; break;
                case Where: int m = r.ReadInt32(); g.Feet = new H3(r.ReadSingle(), 0, r.ReadSingle()); break;
                case Talk:
                    var rest = d.Skip(1).ToArray(); foreach (var other in guests.Keys) if (other != from) Host.Send(Pack(Talk, w => { w.Write((byte)from); w.Write(rest); }), false, other); break;
            }
        }
        void CatchUp(int to)
        {
            Host.Send(Pack(Start, w => { foreach (var v in World) w.Write(v); }), true, to);
        }
        void ClientGot(Seat s, byte[] d)
        {
            if (HideoutWire.Mine(d))
            {
                if (s.Started) return;
                if (d[0] == HideoutWire.State) { if (HideoutWire.ReadSnapshot(s.Court, d, s.Net.Me, out int seed, out int pick)) { s.BoardSeed = seed; s.Posting = pick; } }
                else if (d[0] == HideoutWire.News && HideoutWire.ReadEvent(d, out var e) && e.Cue == CourtCue.Make) heard++;
                return;
            }
            if (d[0] == LobbyByte) { s.Lobby.Read(d, false, 0, 3); return; }
            var r = new BinaryReader(new MemoryStream(d)); switch (r.ReadByte())
            {
                case Start: if (!s.Started) { s.Started = true; for (int i = 0; i < Values; i++) s.World[i] = r.ReadInt32(); } break;
                case Event: if (s.Started) { int k = r.ReadByte(); s.World[k] = r.ReadInt32(); } break;
                case Tick: int n = r.ReadInt32(); if (s.TicksIn >= 0 && n != s.TicksIn) s.OutOfOrder++; s.TicksIn = n + 1; break;
                case Where: int m = r.ReadInt32(); if (m <= s.LastWhere) s.Backwards++; s.LastWhere = m; break;
                case Talk:
                    int who = r.ReadByte(); ushort seq = r.ReadUInt16(); var frame = r.ReadBytes(r.ReadUInt16()); s.VoiceIn++;
                    if (!s.Ears.TryGetValue(who, out var ear)) s.Ears[who] = ear = new JitterBuffer(); ear.Push(seq, VoiceCodec.Decode(frame)); break;
            }
        }
        public int Games, GameShots; public int Heard => heard; public int Makes => makes; int heard; public int VoiceSent => voiceSent; public int VoiceExpected => voiceExpected; public double Loudest;

        // ---------- what people do ----------
        void Request(Seat s, HideoutWire.Do what, int ball, H3 from = default, H3 v = default)
        {
            s.Net.Send(HideoutWire.Request(what, ball, from, v), true);
            if (what == HideoutWire.Do.Throw || what >= HideoutWire.Do.Start) return;       // the host alone decides these
            var mine = s.Court.HeldBy(s.Net.Me);
            bool did = what == HideoutWire.Do.Pick ? s.Court.Pick(s.Net.Me, ball, s.Feet) : what == HideoutWire.Do.Drop ? s.Court.Drop(s.Net.Me, s.Feet) : s.Court.Shoot(s.Net.Me, from, v, s.Feet);
            if (did) { var b = what == HideoutWire.Do.Pick ? s.Court.Ball[ball] : mine; if (b != null) b.Pending = .6f; }
        }
        void Play(Seat s)
        {
            var held = s.Court.HeldBy(s.Net.Me);
            if (rng.Next(150) == 0) { Request(s, HideoutWire.Do.Start, 1 + rng.Next(3)); return; }
            // in a game, go and stand on the ring before shooting
            if (held != null && s.Court.Game.Target(s.Net.Me, out var ring) && (ring - s.Feet).Flat > .3f) { s.Feet = ring; return; }
            if (held != null)
            {
                int roll = rng.Next(100);
                if (roll < 75)
                {
                    var from = Shooting.Release(s.Feet, Shooting.HoopYaw(s.Feet));
                    float meter = rng.Next(2) == 0 ? Shooting.Sweet : (float)rng.NextDouble();
                    Request(s, HideoutWire.Do.Shoot, 0, from, Shooting.Velocity(from, Shooting.HoopYaw(from), meter));
                }
                else if (roll < 90) Request(s, HideoutWire.Do.Drop, 0);
                else s.Feet = new H3((float)rng.NextDouble() * 6 - 3, 0, (float)rng.NextDouble() * 5 - 2.5f);       // walk about with it
                return;
            }
            if (rng.Next(100) < 20)
            {
                var from = new H3(HideoutLayout.Dart.X, 1.6f, HideoutLayout.DartLine); s.Feet = new H3(from.X, 0, from.Z);
                Request(s, HideoutWire.Do.Throw, 0, from, Darts.Velocity(from, (float)rng.NextDouble() * .2f - .1f, (float)rng.NextDouble() * .2f - .1f)); return;
            }
            var ball = s.Court.Ball[rng.Next(HideoutCourt.Balls)]; if (ball.State == BallState.Held) return;
            var near = new H3(ball.Pos.X, 0, ball.Pos.Z);
            if ((near - s.Feet).Flat > 1) s.Feet = near;          // walk up to it first; ask for it next time, once the host knows where I am
            else Request(s, HideoutWire.Do.Pick, ball.Id);
        }

        // ---------- one frame of everyone ----------
        public void Step()
        {
            Air.Step(Frame); double now = Air.Now;
            Host.Poll();
            if (Acting) { var mine = Court.HeldBy(0); if (mine == null && rng.Next(200) == 0) Court.Pick(0, rng.Next(4), HideoutLayout.Rack(0)); else if (mine != null && rng.Next(40) == 0) { var from = Shooting.Release(new H3(0, 0, 0), Shooting.HoopYaw(new H3(0, 0, 0))); Court.Shoot(0, from, Shooting.Velocity(from, Shooting.HoopYaw(from), Shooting.Sweet), new H3(0, 0, 0)); } }
            if (!Job)
            {
                Court.Keep(guests.Keys.Append(0).ToList(), id => guests.TryGetValue(id, out var g) ? g.Feet : default);
                if (Acting && !Court.Game.Running && rng.Next(400) == 0 && Court.Start(0, (HoopMode)(1 + rng.Next(3)))) Games++;
                if (Acting && Court.Game.Running && rng.Next(1500) == 0) Court.StopGame(0);
                Court.Tick((float)Frame);
                foreach (var e in Court.Events) if (e.Cue >= CourtCue.Make) { if (e.Cue == CourtCue.Make) makes++; Host.Send(HideoutWire.Event(e), true); }
                Court.Events.Clear();
                if (now >= nextSnap) { nextSnap = now + .05; Host.SendLatest(HideoutWire.Channel, HideoutWire.Snapshot(Court, boardSeed, posting)); }
            }
            else
            {
                foreach (var g in guests.Values.Where(g => g.Started))
                {
                    Host.Send(Pack(Tick, w => w.Write(g.TicksOut)), true, g.Id); g.TicksOut++;
                }
                if (Acting && rng.Next(3) == 0) { int k = rng.Next(Values), v = rng.Next(1000000); World[k] = v; Host.Send(Pack(Event, w => { w.Write((byte)k); w.Write(v); }), true); }
            }
            if (now >= nextHost)
            {
                nextHost = now + .05; where++; Host.SendLatest(1, Pack(Where, w => w.Write(where)));
                Lobby.Set(0, true, true); Lobby.Keep(guests.Keys.Append(0)); if (!Job) Host.Send(Lobby.Pack(LobbyByte), false);
            }

            // one person at a time is talking, in bursts
            if (now >= talkUntil) { talker = rng.Next(3); talkUntil = now + 1 + rng.NextDouble() * 3; }
            if (now >= nextVoice)
            {
                nextVoice = now + .04; var t = Seats[talker];
                if (!t.Gone && t.Net.Connected)
                {
                    var pcm = new float[VoiceCodec.Frame]; for (int i = 0; i < pcm.Length; i++) pcm[i] = .3f * MathF.Sin(i * .12f);
                    var frame = VoiceCodec.Encode(pcm, 0, pcm.Length); voiceSeq++; voiceSent++; voiceExpected += Seats.Count(o => o != t && !o.Gone && o.Net.Connected);
                    t.Net.Send(Pack(Talk, w => { w.Write(voiceSeq); w.Write((ushort)frame.Length); w.Write(frame); }), false);
                }
            }

            foreach (var s in Seats)
            {
                if (s.Net == null || s.Crashed) continue;
                s.Net.Poll();
                foreach (var ear in s.Ears.Values) { var block = new float[533]; ear.Read(block); foreach (var v in block) Loudest = Math.Max(Loudest, Math.Abs(v)); }
                if (s.Gone || !s.Net.Connected) continue;
                if (!s.Started) s.Court.Tick((float)Frame);
                if (now >= s.NextWhere) { s.NextWhere = now + .05; s.Net.SendLatest(0, Pack(Where, w => { w.Write(0); w.Write(s.Feet.X); w.Write(s.Feet.Z); })); }
                if (!Job)
                {
                    if (Acting && now >= s.NextAct) { s.NextAct = now + .4 + rng.NextDouble(); Play(s); }
                    if (Acting && rng.Next(600) == 0) s.Ready = !s.Ready;
                    if (now >= s.NextLobby) { s.NextLobby = now + .3; s.Net.Send(LobbyState.PackOwn(LobbyByte, s.Ready, true), false); }
                }
                else
                {
                    if (!s.Started && now >= s.NextReady) { s.NextReady = now + 1; s.Net.Send(new[] { Ready }, true); }
                    if (s.Started) { s.Net.Send(Pack(Tick, w => w.Write(s.TicksOut)), true); s.TicksOut++; }
                }
            }
        }

        public void Run(double seconds) { var end = Air.Now + seconds; while (Air.Now < end) Step(); }
        /// <summary>Hands off for a while, so everything in the air can land, then carry on.</summary>
        public void Settle(string when, double seconds = 9)
        {
            Acting = false; Run(seconds); Compare(when); Acting = true;
        }

        public void Compare(string when)
        {
            var live = Seats.Where(s => !s.Gone && s.Net.Connected).ToList();
            ok(live.Count == guests.Count && live.Select(s => s.Net.Me).OrderBy(x => x).SequenceEqual(guests.Keys.OrderBy(x => x)), $"{when}: host and players agree who is here ({guests.Count} on the host, {live.Count} connected)");
            foreach (var s in live)
            {
                string who = $"{when}, seat {s.Net.Me}";
                if (Job)
                {
                    ok(s.Started && s.World.SequenceEqual(World), who + ": job state matches");
                    continue;
                }
                for (int i = 0; i < HideoutCourt.Balls; i++)
                {
                    var a = Court.Ball[i]; var b = s.Court.Ball[i];
                    ok(a.State == b.State && a.Holder == b.Holder, $"{who}: ball {i} is {b.State}/{b.Holder}, host says {a.State}/{a.Holder}");
                    if (a.State != BallState.Held) ok((a.Pos - b.Pos).Length < .15f, $"{who}: ball {i} is {(a.Pos - b.Pos).Length:0.00} m out");
                }
                var lines = Court.Lines.All(p => s.Court.Lines.TryGetValue(p.Key, out var l) && l.Makes == p.Value.Makes && l.Tries == p.Value.Tries && l.Streak == p.Value.Streak && l.Points == p.Value.Points && l.DartSum == p.Value.DartSum && l.BestRound == p.Value.BestRound);
                ok(lines && s.Court.Lines.Count == Court.Lines.Count, who + ": scoreboard matches");
                ok(s.Court.Darts.Count == Court.Darts.Count && s.Court.Darts.Zip(Court.Darts, (a, b) => a.Player == b.Player && a.Points == b.Points && a.X == b.X && a.Y == b.Y).All(v => v), who + ": darts match");
                var hg = Court.Game; var cg = s.Court.Game;
                ok(cg.Mode == hg.Mode && cg.Running == hg.Running && cg.Round == hg.Round && cg.Turn == hg.Turn && cg.Winner == hg.Winner && cg.Seats.Count == hg.Seats.Count && cg.Seats.Zip(hg.Seats, (a, b) => a.Player == b.Player && a.Score == b.Score && a.Shots == b.Shots && a.Spot == b.Spot && a.Letters == b.Letters && a.Done == b.Done).All(v => v), who + ": the game matches");
                GameShots = Math.Max(GameShots, cg.Seats.Sum(seat => seat.Shots));
                ok(s.BoardSeed == boardSeed && s.Posting == posting, who + ": job board matches");
                ok(guests.Keys.All(id => s.Lobby.Ready(id) == Lobby.Ready(id)) && Seats.All(o => o.Gone || Lobby.Ready(o.Net.Me) == o.Ready), who + ": who's ready matches");
            }
            ok(Seats.All(s => s.OutOfOrder == 0), when + ": reliable messages arrived once each and in order");
            ok(Seats.All(s => s.Backwards == 0), when + ": movement never went backwards");
            ok(Threw == null, when + ": nothing threw " + Threw);
        }
        public void Board(int seed, int pick) { boardSeed = seed; posting = pick; }
        public void Begin()
        {
            Job = true; var rnd = new Random(3); for (int i = 0; i < Values; i++) World[i] = rnd.Next(100);
            foreach (var g in guests.Values) { g.Started = true; CatchUp(g.Id); }
        }
        public int Count => guests.Count;
    }

    public static void Run(Action<bool, string> ok)
    {
        var x = new Session(ok);
        Joining(ok, x); Hideout(ok, x); OnTheJob(ok, x);
        Console.WriteLine($"  long session: {x.Air.Now / 60:0} simulated minutes, {x.Air.Carried} packets, {x.Air.Lost} lost, {x.Air.Doubled} doubled, {x.Makes} baskets");
    }

    static void Joining(Action<bool, string> ok, Session x)
    {
        // Found by broadcast, joined from the list, the way the Join screen does it.
        for (int i = 0; i < 3; i++)
        {
            x.Join(i); var c = x.Seats[i].Net;
            for (int tries = 0; tries < 20 && c.Games.Count == 0; tries++) { c.Search(); x.Run(.3); }
            ok(c.Games.Count == 1 && c.Games[0].Host == "Dev", "player " + i + " finds the game");
            if (c.Games.Count == 0) return;
            c.Join(c.Games[0].At); x.Run(3);
            ok(c.Connected && c.Me == i + 1, "player " + i + " joins as " + c.Me);
        }
        var fifth = x.Air.Open("10.0.0.9", 51999); using var late = Net.Client("Late", fifth, () => x.Air.Now);
        late.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port));
        for (int i = 0; i < 90 && !late.WasFull; i++) { x.Step(); late.Poll(); }
        ok(late.WasFull && !late.Connected, "a fifth player is told it is full");
    }

    static void Hideout(Action<bool, string> ok, Session x)
    {
        for (int round = 0; round < 6; round++) { x.Board(1000 + round, round % 3); x.Run(60); x.Settle("hideout, minute " + (round + 1)); }
        ok(x.Games > 0 && x.GameShots > 0, $"court games were played ({x.Games} started by the host, {x.GameShots} counted shots seen)");
        ok(x.Makes > 20 && x.Heard > x.Makes * 2, $"the hideout was busy: {x.Makes} baskets, {x.Heard} heard");

        // says goodbye and comes back
        x.Leave(1); x.Run(12); ok(x.Count == 2, "a player who leaves is gone"); x.Settle("hideout, one short");
        x.Join(1); x.Seats[1].Net.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port)); x.Run(30);
        ok(x.Seats[1].Net.Me == 2, "and gets the free seat back"); x.Settle("hideout, after rejoining");

        // crashes with no goodbye and restarts before the host has noticed
        x.Crash(2); x.Run(3); ok(x.Count == 3, "the host hasn't noticed the crash yet");
        x.Join(2); x.Seats[2].Net.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port)); x.Run(20);
        ok(x.Count == 3 && x.Seats[2].Net.Me == 3, "a restarted game takes its own seat back"); x.Settle("hideout, after a crash");

        // the link goes dead for a while, then returns
        x.Seats[0].Link.Cut = true; x.Run(6); x.Seats[0].Link.Cut = false; x.Run(5);
        ok(x.Seats[0].Net.Connected && x.Count == 3, "six seconds of nothing is survived"); x.Settle("hideout, after a stall");

        // and for too long: both ends give up
        x.Seats[0].Link.Cut = true; x.Run(14);
        ok(x.Count == 2 && !x.Seats[0].Net.Connected && x.Seats[0].SawTimeout, "fourteen seconds is a lost connection, on both ends");
        x.Seats[0].Link.Cut = false; x.Join(0); x.Seats[0].Net.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port)); x.Run(20); x.Settle("hideout, after being lost");

        // only the way there is broken: the host gives up and says so when it can
        x.Seats[1].Link.Cut = true; x.Run(10.5); x.Seats[1].Link.Cut = false; x.Run(3);
        ok(!x.Seats[1].Net.Connected && x.Seats[1].SawTimeout, "a player the host gave up on reads it as a lost connection");
        x.Join(1); x.Seats[1].Net.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port)); x.Run(20); x.Settle("hideout, last check");
    }

    static void OnTheJob(Action<bool, string> ok, Session x)
    {
        x.Begin(); x.Run(5);
        for (int round = 0; round < 5; round++) { x.Run(300); x.Settle("job, part " + (round + 1), 6); }

        // leaving and crashing half way through: the newcomer is told everything that happened
        x.Leave(0); x.Run(60); x.Join(0); x.Seats[0].Net.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port)); x.Run(45); x.Settle("job, rejoined");
        x.Crash(1); x.Run(20); ok(x.Count == 2, "a crash is noticed within twenty seconds"); x.Join(1); x.Seats[1].Net.Join(new IPEndPoint(IPAddress.Parse("10.0.0.1"), Net.Port)); x.Run(45); x.Settle("job, back after a crash");

        // a much worse link than a home network
        x.Air.Loss = 25; x.Air.Copy = 10; x.Air.MaxDelay = .25; x.Run(240); x.Settle("job, bad link", 12);
        x.Air.Loss = 10; x.Air.Copy = 4; x.Air.MaxDelay = .09; x.Run(300); x.Settle("job, end");

        // the reliable numbering is 16 bits and has to go round at least once
        ok(x.Seats[2].TicksOut > 66000 && x.Seats[2].TicksIn > 66000, $"reliable numbering wrapped ({x.Seats[2].TicksOut} out, {x.Seats[2].TicksIn} in)");
        ok(x.VoiceSent > 20000 && x.Seats.Sum(s => s.VoiceIn) > x.VoiceExpected / 3 && x.Loudest > .15 && x.Loudest <= 1, $"voice kept flowing ({x.Seats.Sum(s => s.VoiceIn)} heard, loudest {x.Loudest:0.00})");

        // the host goes: everyone finds out
        x.Host.Dispose(); x.Acting = false; for (int i = 0; i < 30 * 13; i++) { x.Air.Step(Frame); foreach (var s in x.Seats) s.Net.Poll(); }
        ok(x.Seats.All(s => !s.Net.Connected && s.LeftCount > 0), "the host leaving ends it for everyone");
    }
}

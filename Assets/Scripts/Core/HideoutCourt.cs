using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>The shot meter and the arc a release makes. Green timing and a fair aim go in; the rest is physics.</summary>
    public static class Shooting
    {
        public const float Sweet = .74f, Rise = .9f, ForceAt = 2.2f, ReleaseHeight = 2.05f, MaxSpeed = 14;
        /// <summary>The meter fills, then drains, so holding too long is its own mistake.</summary>
        public static float Meter(float held) => held <= 0 ? 0 : held < Rise ? held / Rise : Math.Max(0, 1 - (held - Rise) / Rise * .75f);
        /// <summary>How much of the meter is green. Longer shots ask for better timing.</summary>
        public static float Window(float distance) => Mix(.15f, .08f, (distance - 2) / 6);
        public static float Error(float meter, float distance)
        {
            float e = meter - Sweet, spare = Math.Abs(e) - Window(distance) / 2;
            return spare <= 0 ? 0 : Math.Sign(e) * spare;
        }
        public static string Verdict(float meter, float distance) { float e = Error(meter, distance); return e == 0 ? "Green" : e < 0 ? "Early" : "Late"; }
        public static float Angle(float distance) => distance < 3.8f ? Mix(80, 52, (distance - .7f) / 3.1f) : Mix(52, 45, (distance - 3.8f) / 7);
        public static H3 Release(H3 feet, float yaw) { float r = yaw * MathF.PI / 180; return new H3(feet.X + MathF.Sin(r) * .33f + MathF.Cos(r) * .13f, ReleaseHeight, feet.Z + MathF.Cos(r) * .33f - MathF.Sin(r) * .13f); }
        /// <summary>Degrees you have to turn from due +Z to face the rim.</summary>
        public static float HoopYaw(H3 from) => MathF.Atan2(HideoutLayout.Rim.X - from.X, HideoutLayout.Rim.Z - from.Z) * 180 / MathF.PI;
        static float Wrap(float a) { a %= 360; return a > 180 ? a - 360 : a < -180 ? a + 360 : a; }
        /// <summary>A little help near the rim, none when you're looking somewhere else.</summary>
        public static float Aim(float off) { float a = Math.Abs(off); return Math.Sign(off) * (a < 9 ? a * .12f : a - 7.92f); }
        public static H3 Velocity(H3 from, float lookYaw, float meter)
        {
            var to = HideoutLayout.Rim - from; float d = Math.Max(.45f, to.Flat), angle = Angle(d) * MathF.PI / 180;
            float fall = d * MathF.Tan(angle) - to.Y, cos = MathF.Cos(angle);
            float speed = MathF.Sqrt(9.81f * d * d / (2 * cos * cos * Math.Max(.2f, fall)));
            speed *= 1 + .006f;                                   // makes up for the drag of the air
            speed *= 1 + Error(meter, d) * .42f;
            speed = Math.Min(speed, MaxSpeed);
            float yaw = (HoopYaw(from) + Aim(Wrap(lookYaw - HoopYaw(from)))) * MathF.PI / 180;
            return new H3(MathF.Sin(yaw) * cos * speed, MathF.Sin(angle) * speed, MathF.Cos(yaw) * cos * speed);
        }
        static float Mix(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);
    }

    /// <summary>A dartboard with the usual numbers and rings.</summary>
    public static class Darts
    {
        public static readonly int[] Order = { 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5 };
        // Ring edges of a real board, in metres.
        public const float Bull = .0064f, OuterBull = .016f, TripleIn = .099f, TripleOut = .107f, DoubleIn = .162f, DoubleOut = .170f;
        public const float Speed = 9, Steady = 1.1f;
        /// <summary>Points for a hit at (x right, y up) from the middle of the board.</summary>
        public static int Score(float x, float y, out int ring)
        {
            float r = MathF.Sqrt(x * x + y * y) / HideoutLayout.DartScale; ring = 1;
            if (r <= Bull) { ring = 2; return 50; }
            if (r <= OuterBull) return 25;
            if (r > DoubleOut) { ring = 0; return 0; }
            float turn = MathF.Atan2(x, y) / (2 * MathF.PI); if (turn < 0) turn += 1;
            int n = Order[(int)MathF.Floor(turn * 20 + .5f) % 20];
            if (r >= TripleIn && r <= TripleOut) ring = 3; else if (r >= DoubleIn) ring = 2;
            return n * ring;
        }
        /// <summary>How far the throwing hand has drifted. It settles if you wait a moment, then tires.</summary>
        public static (float x, float y) Sway(float time, float held)
        {
            float size = held < Steady ? .075f - .06f * Math.Max(0, held) / Steady : Math.Min(.12f, .015f + (held - Steady) * .05f);
            return (MathF.Sin(time * 2.3f) * size + MathF.Sin(time * 5.1f) * size * .25f, MathF.Cos(time * 1.7f) * size + MathF.Sin(time * 4.3f) * size * .25f);
        }
        /// <summary>The throw that lands on a point of the board, gravity allowed for.</summary>
        public static H3 Velocity(H3 from, float x, float y)
        {
            var to = new H3(HideoutLayout.Dart.X + x, HideoutLayout.Dart.Y + y, HideoutLayout.Dart.Z) - from;
            float t = Math.Max(.05f, to.Length / Speed);
            return new H3(to.X / t, to.Y / t + 4.905f * t, to.Z / t);
        }
    }

    public enum BallState : byte { Racked, Held, Loose }
    public class Ball
    {
        public int Id, Holder = -1, Shooter = -1;
        public BallState State;
        public H3 Pos, Vel;
        public bool Scored, Touched; public float Distance, Idle, Age, Pending;
        /// <summary>Shot and not yet picked up again: a rebound you can catch.</summary>
        public bool Live;
        /// <summary>The game is waiting to see this one come down; taken from the gold ring.</summary>
        public bool Counts, Money; public int Round;
    }
    public class Line { public int Makes, Tries, Streak, BestStreak, Points, DartSum, DartCount, LastRound, BestRound; public float Longest; }
    public struct Stuck { public int Player, Points, Ring; public float X, Y; }

    public enum CourtCue : byte { Bounce, Rim, Board, Make, Miss, Dart }
    public struct CourtEvent { public CourtCue Cue; public int Player, Ball, Points; public float Strength; public H3 At; public bool Clean; }

    /// <summary>
    /// The balls, the darts and the score. The host's copy is the true one: players ask, it decides, and it sends the lot round.
    /// Joiners run the same physics between snapshots so a ball never stutters.
    /// </summary>
    public sealed class HideoutCourt
    {
        public const int Balls = 4, MaxStuck = 12;
        public const float Radius = .12f, Reach = 2.3f;
        const float Step = 1f / 240;
        public readonly Ball[] Ball = new Ball[Balls];
        public readonly Dictionary<int, Line> Lines = new Dictionary<int, Line>();
        public readonly List<Stuck> Darts = new List<Stuck>();
        public readonly List<CourtEvent> Events = new List<CourtEvent>();
        public readonly HoopGame Game = new HoopGame();
        /// <summary>Who is in the barn, as last told to Keep.</summary>
        readonly HashSet<int> here = new HashSet<int>(); readonly List<int> left = new List<int>();
        /// <summary>Balls owed to players in a game, and the seconds until they're handed over.</summary>
        readonly Dictionary<int, float> due = new Dictionary<int, float>();
        public bool Authority = true;
        float spare;

        public HideoutCourt() { for (int i = 0; i < Balls; i++) Ball[i] = new Ball { Id = i, Pos = HideoutLayout.Rack(i) }; }

        public Line Of(int player) { if (!Lines.TryGetValue(player, out var l)) Lines[player] = l = new Line(); return l; }
        public Ball HeldBy(int player) { foreach (var b in Ball) if (b.State == BallState.Held && b.Holder == player) return b; return null; }

        /// <summary>The ball you would pick up: close by, and the one you're looking closest to.</summary>
        public Ball Nearest(H3 eye, H3 look, float reach = Reach)
        {
            Ball best = null; float top = float.MaxValue;
            foreach (var b in Ball)
            {
                if (b.State == BallState.Held) continue; var d = b.Pos - eye; if (d.Flat > reach) continue;
                float len = Math.Max(.01f, d.Length), off = 1 - H3.Dot(d, look) / len;
                if (off > .35f && d.Flat > .8f) continue;          // at your feet you needn't look straight at it
                float cost = off * 3 + len; if (cost < top) { top = cost; best = b; }
            }
            return best;
        }

        public bool Pick(int player, int ball, H3 feet)
        {
            if ((uint)ball >= Balls || HeldBy(player) != null) return false; var b = Ball[ball];
            if (b.State == BallState.Held || (b.Pos - feet).Flat > Reach + .6f) return false;
            if (b.Shooter >= 0 && !b.Scored) Missed(b);             // caught before it came down
            b.State = BallState.Held; b.Holder = player; b.Shooter = -1; b.Vel = default; b.Idle = 0; b.Live = false; return true;
        }
        public bool Drop(int player, H3 feet)
        {
            var b = HeldBy(player); if (b == null) return false;
            b.State = BallState.Loose; b.Holder = -1; b.Shooter = -1; b.Pos = Inside(new H3(feet.X, 1.0f, feet.Z)); b.Vel = default; b.Idle = 0; b.Live = false; return true;
        }
        public bool Shoot(int player, H3 from, H3 velocity, H3 feet)
        {
            var b = HeldBy(player); if (b == null || !from.Finite || !velocity.Finite || velocity.Length > Shooting.MaxSpeed + .5f) return false;
            if ((from - feet).Flat > 1.5f || from.Y < .3f || from.Y > 2.6f) return false;
            if (Game.Refuses(player, feet) != null) return false;
            b.State = BallState.Loose; b.Holder = -1; b.Shooter = player; b.Pos = Inside(from); b.Vel = velocity; b.Scored = b.Touched = false; b.Idle = b.Age = 0;
            b.Distance = (HideoutLayout.Rim - new H3(feet.X, 0, feet.Z)).Flat; b.Live = true; b.Counts = false;
            if (Authority)
            {
                Of(player).Tries++;
                b.Money = Game.Mode == HoopMode.Shootout && (new H3(feet.X, 0, feet.Z) - HoopGame.Spot(Game.Money)).Flat <= HoopGame.Ring;
                b.Counts = Game.Released(player, feet); b.Round = Game.Round;
            }
            return true;
        }
        /// <summary>A dart leaves a hand. Returns where it ends up, if it reaches the board.</summary>
        public bool Throw(int player, H3 from, H3 velocity, H3 feet)
        {
            if (!from.Finite || !velocity.Finite || (from - feet).Flat > 1.5f || from.Z > HideoutLayout.DartLine + .45f) return false;
            if (velocity.Z < 1 || velocity.Length > 25) return false;
            float t = (HideoutLayout.Dart.Z - from.Z) / velocity.Z; if (t > 2) return false;
            float x = from.X + velocity.X * t - HideoutLayout.Dart.X, y = from.Y + velocity.Y * t - 4.905f * t * t - HideoutLayout.Dart.Y;
            if (Math.Abs(x) > .75f || Math.Abs(y) > .75f) return false;
            int points = Core.Darts.Score(x, y, out int ring); var line = Of(player);
            if (Darts.Count(d => d.Player == player) >= 3) Darts.RemoveAll(d => d.Player == player);    // a fresh visit: pull your three out
            if (Darts.Count >= MaxStuck) Darts.RemoveAt(0);
            Darts.Add(new Stuck { Player = player, X = x, Y = y, Points = points, Ring = ring });
            if (line.DartCount >= 3) { line.DartCount = 0; line.DartSum = 0; }
            line.DartSum += points; line.DartCount++;
            if (line.DartCount == 3) { line.LastRound = line.DartSum; line.BestRound = Math.Max(line.BestRound, line.DartSum); }
            Events.Add(new CourtEvent { Cue = CourtCue.Dart, Player = player, Points = points, At = new H3(HideoutLayout.Dart.X + x, HideoutLayout.Dart.Y + y, HideoutLayout.Dart.Z), Strength = t });
            return true;
        }
        /// <summary>Someone left: their ball drops where they stood and their lines come off the board.</summary>
        public void Forget(int player, H3 feet)
        {
            Drop(player, feet); foreach (var b in Ball) if (b.Shooter == player) { if (b.Counts) Game.InAir = Math.Max(0, Game.InAir - 1); b.Shooter = -1; b.Counts = false; }
            Game.Forget(player); due.Remove(player);
            Lines.Remove(player); Darts.RemoveAll(d => d.Player == player);
        }
        public void Keep(ICollection<int> present, Func<int, H3> where)
        {
            here.Clear(); here.UnionWith(present);
            // Asked every frame, so it makes nothing: who has gone is written down first, then dealt with in seat order.
            foreach (var seat in Game.Seats) if (!here.Contains(seat.Player)) left.Add(seat.Player);
            foreach (var id in left) Game.Forget(id); left.Clear();
            foreach (var id in Lines.Keys) if (!here.Contains(id)) left.Add(id);
            foreach (var id in left) Forget(id, where(id));
            left.Clear();
            foreach (var b in Ball) if (b.State == BallState.Held && !present.Contains(b.Holder)) { b.State = BallState.Loose; b.Holder = -1; b.Vel = default; }
        }

        // ---------- games ----------
        /// <summary>Host: a player asks for a game. Everyone in the barn is in it.</summary>
        public bool Start(int player, HoopMode mode)
        {
            if (!Authority) return false;
            if (!Game.Start(mode, here.Concat(new[] { player }))) return false;
            due.Clear(); foreach (var b in Ball) b.Counts = false;
            if (mode == HoopMode.Horse) Owe(Game.Turn, 0); else foreach (var s in Game.Seats) Owe(s.Player, 0);
            return true;
        }
        /// <summary>Host: end it. Anyone playing may, and the host always.</summary>
        public bool StopGame(int player)
        {
            if (!Authority || Game.Mode == HoopMode.Free || Game.Running && player != 0 && Game.Of(player) == null) return false;
            Game.Stop(); due.Clear(); foreach (var b in Ball) b.Counts = false; return true;
        }
        void Owe(int player, float after) { if (player >= 0 && Game.Running) due[player] = after; }
        void Judged(Ball b, bool made)
        {
            int shooter = b.Shooter; bool counted = b.Counts && b.Round == Game.Round; b.Counts = false;
            if (!Game.Running) return;
            if (counted) Game.Judge(shooter, made, b.Distance, made && !b.Touched, b.Money);
            // in HORSE only a counted shot moves the ball on; otherwise your ball finds its way back to you
            else if (Game.Mode == HoopMode.Horse || Game.Of(shooter) == null) return;
            if (!Game.Running) due.Clear();
            else Owe(Game.Mode == HoopMode.Horse ? Game.Turn : shooter, made ? .9f : .35f);
        }
        void Rebound(float dt)
        {
            if (!Authority) { if (Game.Running && Game.Wait > 0) Game.Wait = Math.Max(0, Game.Wait - dt); else if (Game.Running) { Game.Played += dt; Game.TurnLeft = Math.Max(0, Game.TurnLeft - dt); } return; }
            int slow = Game.Tick(dt);
            if (slow >= 0) Owe(Game.Turn, .2f);
            if (!Game.Running) { due.Clear(); return; }
            // nobody is left standing about in a game without a ball: if theirs never came down, another is found
            if (Game.Wait <= 0 && Game.InAir == 0 && Game.Mode == HoopMode.Horse && HeldBy(Game.Turn) == null && !due.ContainsKey(Game.Turn)) Owe(Game.Turn, .6f);
            if (due.Count == 0) return;
            foreach (var player in due.Keys.ToList())
            {
                if ((due[player] -= dt) > 0) continue;
                if (HeldBy(player) != null) { due.Remove(player); continue; }
                var ball = Spare(player); if (ball == null) continue;
                ball.State = BallState.Held; ball.Holder = player; ball.Shooter = -1; ball.Vel = default; ball.Idle = 0; ball.Live = false; due.Remove(player);
            }
        }
        /// <summary>A ball to hand this player: their own last shot, else one off the rack, else any that's been judged.</summary>
        Ball Spare(int player)
        {
            foreach (var b in Ball) if (b.State == BallState.Loose && b.Shooter == player && !b.Counts) return b;
            foreach (var b in Ball) if (b.State == BallState.Racked) return b;
            foreach (var b in Ball) if (b.State == BallState.Loose && !b.Counts) return b;
            return null;
        }

        // ---------- physics ----------
        public void Tick(float dt)
        {
            if (!(dt > 0)) return; spare = Math.Min(spare + dt, .25f);
            while (spare >= Step) { spare -= Step; Sim(Step); }
            foreach (var b in Ball) if (b.Pending > 0) b.Pending -= dt;
            Rebound(Math.Min(dt, .25f));
        }
        void Sim(float dt)
        {
            foreach (var b in Ball)
            {
                if (b.State != BallState.Loose) continue;
                float was = b.Pos.Y; b.Age += dt;
                b.Vel.Y -= 9.81f * dt; b.Vel = b.Vel * (1 - .012f * dt); b.Pos += b.Vel * dt;
                Hoop(b, was); Walls(b);
                foreach (var s in HideoutLayout.Solids) Box(b, s);
                // A ball nobody wants goes back on the rack, so none is ever lost behind the furniture.
                bool still = b.Vel.Length < .12f; b.Idle = still ? b.Idle + dt : 0;
                if (Authority && (b.Idle > (b.Pos.Y > .4f ? 3 : 40) || b.Age > 90)) Home(b);
            }
            for (int i = 0; i < Balls; i++) for (int j = i + 1; j < Balls; j++) Knock(Ball[i], Ball[j]);
        }
        void Home(Ball b)
        {
            if (b.Shooter >= 0 && !b.Scored) Missed(b);
            b.State = BallState.Racked; b.Pos = HideoutLayout.Rack(b.Id); b.Vel = default; b.Holder = b.Shooter = -1; b.Idle = b.Age = 0; b.Live = false;
        }
        void Hoop(Ball b, float was)
        {
            var rim = HideoutLayout.Rim; var flat = new H3(b.Pos.X - rim.X, 0, b.Pos.Z - rim.Z); float r = flat.Flat;
            // The iron: push out from the nearest point of the ring.
            var near = r > .0001f ? rim + flat * (HideoutLayout.RimRadius / r) : rim + new H3(HideoutLayout.RimRadius, 0, 0);
            var d = b.Pos - near; float len = d.Length, min = Radius + HideoutLayout.RimTube;
            if (len < min && len > .0001f)
            {
                var n = d * (1 / len); b.Pos = near + n * min; float into = H3.Dot(b.Vel, n);
                if (into < 0) { b.Vel = (b.Vel - n * (into * 1.6f)) * .93f; b.Touched = true; if (into < -.5f) Events.Add(new CourtEvent { Cue = CourtCue.Rim, Ball = b.Id, At = near, Strength = -into }); }
            }
            if (r >= HideoutLayout.RimRadius) return;
            // Through from above is a basket.
            if (was > rim.Y && b.Pos.Y <= rim.Y && b.Vel.Y < 0 && !b.Scored && b.Shooter >= 0)
            {
                b.Scored = true; if (!Authority) return;
                var line = Of(b.Shooter); int points = b.Distance >= HideoutLayout.ThreeRadius ? 3 : 2;
                line.Makes++; line.Streak++; line.BestStreak = Math.Max(line.BestStreak, line.Streak); line.Points += points; line.Longest = Math.Max(line.Longest, b.Distance);
                Events.Add(new CourtEvent { Cue = CourtCue.Make, Player = b.Shooter, Ball = b.Id, Points = points, At = rim, Strength = b.Distance, Clean = !b.Touched });
                Judged(b, true);
            }
            // The net takes the pace off.
            if (b.Pos.Y < rim.Y && b.Pos.Y > rim.Y - .42f) { b.Vel.X *= .985f; b.Vel.Z *= .985f; if (b.Vel.Y < -2.2f) b.Vel.Y *= .99f; }
        }
        void Walls(Ball b)
        {
            const float x = HideoutLayout.HalfX - Radius, z = HideoutLayout.HalfZ - Radius;
            if (b.Pos.X > x) { b.Pos.X = x; Hit(b, ref b.Vel.X, .68f); } else if (b.Pos.X < -x) { b.Pos.X = -x; Hit(b, ref b.Vel.X, .68f); }
            if (b.Pos.Z > z) { b.Pos.Z = z; Hit(b, ref b.Vel.Z, .68f); } else if (b.Pos.Z < -z) { b.Pos.Z = -z; Hit(b, ref b.Vel.Z, .68f); }
            if (b.Pos.Y > HideoutLayout.Height - Radius) { b.Pos.Y = HideoutLayout.Height - Radius; Hit(b, ref b.Vel.Y, .5f); }
            if (b.Pos.Y >= Radius) return;
            b.Pos.Y = Radius;
            if (b.Vel.Y < -.45f) { Events.Add(new CourtEvent { Cue = CourtCue.Bounce, Ball = b.Id, At = b.Pos, Strength = -b.Vel.Y }); b.Vel.Y *= -.76f; b.Vel.X *= .9f; b.Vel.Z *= .9f; }
            else { b.Vel.Y = 0; b.Vel.X *= .9965f; b.Vel.Z *= .9965f; if (b.Vel.Flat < .06f) b.Vel = default; }
            if (b.Shooter >= 0 && !b.Scored) Missed(b);
            b.Shooter = -1;
        }
        void Missed(Ball b)
        {
            if (Authority) { Of(b.Shooter).Streak = 0; Events.Add(new CourtEvent { Cue = CourtCue.Miss, Player = b.Shooter, Ball = b.Id, At = b.Pos, Clean = !b.Touched }); Judged(b, false); }
            b.Shooter = -1;
        }
        void Hit(Ball b, ref float v, float bounce)
        {
            if (Math.Abs(v) > .6f) Events.Add(new CourtEvent { Cue = CourtCue.Bounce, Ball = b.Id, At = b.Pos, Strength = Math.Abs(v) * .7f });
            v *= -bounce;
        }
        void Box(Ball b, Solid s)
        {
            var c = new H3(Math.Clamp(b.Pos.X, s.Min.X, s.Max.X), Math.Clamp(b.Pos.Y, s.Min.Y, s.Max.Y), Math.Clamp(b.Pos.Z, s.Min.Z, s.Max.Z));
            var d = b.Pos - c; float len = d.Length; if (len >= Radius) return;
            H3 n;
            if (len > .0001f) n = d * (1 / len);
            else
            {   // the middle is inside: leave by the nearest face
                float[] depth = { b.Pos.X - s.Min.X, s.Max.X - b.Pos.X, b.Pos.Y - s.Min.Y, s.Max.Y - b.Pos.Y, b.Pos.Z - s.Min.Z, s.Max.Z - b.Pos.Z };
                int best = 0; for (int i = 1; i < 6; i++) if (depth[i] < depth[best]) best = i;
                n = best == 0 ? new H3(-1, 0, 0) : best == 1 ? new H3(1, 0, 0) : best == 2 ? new H3(0, -1, 0) : best == 3 ? new H3(0, 1, 0) : best == 4 ? new H3(0, 0, -1) : new H3(0, 0, 1);
                c = b.Pos + n * depth[best];
            }
            b.Pos = c + n * Radius; float into = H3.Dot(b.Vel, n); if (into >= 0) return;
            b.Vel -= n * (into * (1 + s.Bounce));
            if (n.Y > .9f && b.Vel.Y < .4f) { b.Vel.Y = 0; b.Vel.X += (b.Pos.X < (s.Min.X + s.Max.X) / 2 ? -1 : 1) * .02f; }   // roll off the top
            if (into < -.6f) { b.Touched = true; Events.Add(new CourtEvent { Cue = s.Min.X >= HideoutLayout.BoardFace - .01f ? CourtCue.Board : CourtCue.Bounce, Ball = b.Id, At = c, Strength = -into }); }
        }
        void Knock(Ball a, Ball b)
        {
            if (a.State == BallState.Held || b.State == BallState.Held || a.State == BallState.Racked && b.State == BallState.Racked) return;
            var d = b.Pos - a.Pos; float len = d.Length; if (len >= Radius * 2 || len < .0001f) return;
            var n = d * (1 / len); float push = Radius * 2 - len;
            if (a.State == BallState.Racked) a.State = BallState.Loose; if (b.State == BallState.Racked) b.State = BallState.Loose;
            a.Pos -= n * (push / 2); b.Pos += n * (push / 2);
            float closing = H3.Dot(a.Vel - b.Vel, n); if (closing <= 0) return;
            a.Vel -= n * (closing * .92f); b.Vel += n * (closing * .92f); a.Touched = b.Touched = true;
            if (closing > .6f) Events.Add(new CourtEvent { Cue = CourtCue.Bounce, Ball = a.Id, At = a.Pos, Strength = closing });
        }
        static H3 Inside(H3 p) => new H3(Math.Clamp(p.X, -HideoutLayout.HalfX + Radius, HideoutLayout.HalfX - Radius), Math.Clamp(p.Y, Radius, HideoutLayout.Height - Radius), Math.Clamp(p.Z, -HideoutLayout.HalfZ + Radius, HideoutLayout.HalfZ - Radius));

        // ---------- the snapshot ----------
        static void Write(BinaryWriter w, H3 p) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
        static H3 Read(BinaryReader r) => new H3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        static byte Cap(int n) => (byte)Math.Clamp(n, 0, 255);
        static ushort Big(int n) => (ushort)Math.Clamp(n, 0, 65535);

        public void Save(BinaryWriter w)
        {
            foreach (var b in Ball) { w.Write((byte)b.State); w.Write((sbyte)b.Holder); w.Write((sbyte)b.Shooter); w.Write(b.Scored); Write(w, b.Pos); Write(w, b.Vel); w.Write(b.Distance); w.Write(b.Live); }
            w.Write(Cap(Lines.Count));
            foreach (var p in Lines.Take(255)) { var l = p.Value; w.Write((byte)p.Key); w.Write(Big(l.Makes)); w.Write(Big(l.Tries)); w.Write(Big(l.Streak)); w.Write(Big(l.BestStreak)); w.Write(Big(l.Points)); w.Write(Big(l.DartSum)); w.Write(Cap(l.DartCount)); w.Write(Big(l.LastRound)); w.Write(Big(l.BestRound)); w.Write(l.Longest); }
            w.Write(Cap(Darts.Count));
            foreach (var d in Darts) { w.Write((byte)d.Player); w.Write(Cap(d.Points)); w.Write((byte)d.Ring); w.Write(d.X); w.Write(d.Y); }
            Game.Save(w);
        }

        /// <summary>A joiner takes the host's word. Returns false, changing nothing, if the bytes don't add up.</summary>
        public bool Load(BinaryReader r, int me)
        {
            try
            {
                var balls = new Ball[Balls];
                for (int i = 0; i < Balls; i++)
                {
                    var b = balls[i] = new Ball { State = (BallState)r.ReadByte(), Holder = r.ReadSByte(), Shooter = r.ReadSByte(), Scored = r.ReadBoolean(), Pos = Read(r), Vel = Read(r), Distance = r.ReadSingle(), Live = r.ReadBoolean() };
                    if (b.State > BallState.Loose || !b.Pos.Finite || !b.Vel.Finite) return false;
                }
                var lines = new Dictionary<int, Line>(); int n = r.ReadByte();
                for (int i = 0; i < n; i++) lines[r.ReadByte()] = new Line { Makes = r.ReadUInt16(), Tries = r.ReadUInt16(), Streak = r.ReadUInt16(), BestStreak = r.ReadUInt16(), Points = r.ReadUInt16(), DartSum = r.ReadUInt16(), DartCount = r.ReadByte(), LastRound = r.ReadUInt16(), BestRound = r.ReadUInt16(), Longest = r.ReadSingle() };
                var darts = new List<Stuck>(); n = r.ReadByte(); if (n > MaxStuck) return false;
                for (int i = 0; i < n; i++) darts.Add(new Stuck { Player = r.ReadByte(), Points = r.ReadByte(), Ring = r.ReadByte(), X = r.ReadSingle(), Y = r.ReadSingle() });
                var game = HoopGame.Read(r); if (game == null) return false;

                for (int i = 0; i < Balls; i++)
                {
                    var mine = Ball[i]; var theirs = balls[i];
                    // Just after I pick up or let go, the host's news is older than mine.
                    if (mine.Pending > 0 && (theirs.State != mine.State || theirs.Holder != mine.Holder)) continue;
                    mine.Pending = 0;
                    bool near = mine.State == BallState.Loose && theirs.State == BallState.Loose && (mine.Pos - theirs.Pos).Length < .4f;
                    mine.State = theirs.State; mine.Holder = theirs.Holder; mine.Shooter = theirs.Shooter; mine.Scored = theirs.Scored; mine.Distance = theirs.Distance; mine.Vel = theirs.Vel;
                    mine.Pos = near ? mine.Pos + (theirs.Pos - mine.Pos) * .35f : theirs.Pos; mine.Live = theirs.Live;
                }
                Lines.Clear(); foreach (var p in lines) Lines[p.Key] = p.Value; Darts.Clear(); Darts.AddRange(darts); Game.Take(game);
                return true;
            }
            catch (EndOfStreamException) { return false; }
        }
    }
}

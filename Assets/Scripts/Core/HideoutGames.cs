using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Phasmo.Core
{
    public enum HoopMode : byte { Free, World, Shootout, Horse }

    /// <summary>One player's place in a game.</summary>
    public sealed class Seat
    {
        public int Player, Score, Shots, Spot, Letters, Streak;
        public bool Done;
    }

    /// <summary>
    /// The games played on the barn's court. The host runs the clock and judges; everyone else is told.
    /// Around the world: make it from each ring in turn, first one round wins. Shootout: a minute, as many points as you can,
    /// double from the gold ring. HORSE: match the last make from the same spot or take a letter.
    /// </summary>
    public sealed class HoopGame
    {
        public const float Countdown = 3, ShootoutTime = 60, WorldTime = 300, TurnTime = 20, MoneyEvery = 12, Ring = .75f;
        public const string Word = "HORSE";

        public HoopMode Mode;
        /// <summary>A game is on, from the countdown until somebody has won.</summary>
        public bool Running;
        /// <summary>Seconds of countdown left, then seconds played.</summary>
        public float Wait, Played;
        /// <summary>HORSE: whose go it is, who set the shot, and how long they have.</summary>
        public int Turn = -1, Setter = -1; public float TurnLeft;
        /// <summary>HORSE: there is a made shot to match, from here.</summary>
        public bool Matching; public float MarkX, MarkZ;
        public int Winner = -1;
        /// <summary>Goes up with each game, so a shot from the last one can't count in this one.</summary>
        public int Round;
        public readonly List<Seat> Seats = new List<Seat>();
        /// <summary>A shot is in the air and has not been judged: the clock and the turn wait for it.</summary>
        public int InAir;
        float overdue;

        /// <summary>The rings on the floor: degrees round from straight out, and metres from the rim.</summary>
        static readonly (float angle, float far)[] spots = { (76, 3.8f), (50, 4.2f), (25, 4.4f), (0, 4.2f), (-25, 4.4f), (-50, 4.2f), (-76, 3.8f), (-14, 6.4f) };
        public static int Spots => spots.Length;
        public static H3 Spot(int i)
        {
            var (angle, far) = spots[((i % spots.Length) + spots.Length) % spots.Length]; float a = angle * MathF.PI / 180;
            return new H3(HideoutLayout.Rim.X - MathF.Cos(a) * far, 0, HideoutLayout.HoopZ + MathF.Sin(a) * far);
        }

        public Seat Of(int player) { foreach (var s in Seats) if (s.Player == player) return s; return null; }
        public float Left => Math.Max(0, (Mode == HoopMode.Shootout ? ShootoutTime : WorldTime) - Played);
        /// <summary>Shootout: which ring is gold just now.</summary>
        public int Money => (int)(Played / MoneyEvery) * 3 % Spots;
        public H3 Mark => new H3(MarkX, 0, MarkZ);

        /// <summary>The ring this player should be looking for, if there is one.</summary>
        public bool Target(int player, out H3 at)
        {
            at = default; var s = Of(player); if (!Running || s == null) return false;
            if (Mode == HoopMode.World && !s.Done) { at = Spot(s.Spot); return true; }
            if (Mode == HoopMode.Shootout) { at = Spot(Money); return true; }
            if (Mode == HoopMode.Horse && Matching) { at = Mark; return true; }
            return false;
        }

        public bool Start(HoopMode mode, IEnumerable<int> players)
        {
            var ids = players.Distinct().OrderBy(i => i).ToList();
            if (Running || mode == HoopMode.Free || mode > HoopMode.Horse || ids.Count == 0 || mode == HoopMode.Horse && ids.Count < 2) return false;
            Mode = mode; Running = true; Round = (Round + 1) & 255; Wait = Countdown; Played = 0; Winner = -1; InAir = 0; overdue = 0; Matching = false; MarkX = MarkZ = 0;
            Seats.Clear(); foreach (var id in ids) Seats.Add(new Seat { Player = id });
            Turn = Setter = mode == HoopMode.Horse ? ids[0] : -1; TurnLeft = TurnTime;
            return true;
        }
        public void Stop() { Running = false; Mode = HoopMode.Free; Seats.Clear(); Turn = Setter = Winner = -1; Matching = false; InAir = 0; }

        /// <summary>Why this player can't shoot right now, or null if they may.</summary>
        public string Refuses(int player, H3 feet)
        {
            var s = Of(player); if (!Running || s == null) return null;
            if (Wait > 0) return "Wait for the whistle";
            if (Mode != HoopMode.Horse || s.Letters >= Word.Length) return null;
            if (Turn != player) return "Not your turn";
            if (InAir > 0) return "Let it come down";
            if (Matching && (new H3(feet.X, 0, feet.Z) - Mark).Flat > Ring) return "Shoot from the ring";
            return null;
        }

        /// <summary>A shot has left a hand. True if the game is waiting to see whether it goes in.</summary>
        public bool Released(int player, H3 feet)
        {
            var s = Of(player); if (!Running || Wait > 0 || s == null) return false;
            var at = new H3(feet.X, 0, feet.Z);
            switch (Mode)
            {
                case HoopMode.World: if (s.Done || (at - Spot(s.Spot)).Flat > Ring) return false; break;
                case HoopMode.Shootout: if (Left <= 0) return false; break;
                case HoopMode.Horse:
                    if (Refuses(player, feet) != null || s.Letters >= Word.Length) return false;
                    if (!Matching) { MarkX = at.X; MarkZ = at.Z; }
                    break;
            }
            s.Shots++; InAir++; return true;
        }

        /// <summary>A counted shot came down. Money is whether it was taken from the gold ring.</summary>
        public void Judge(int player, bool made, float distance, bool clean, bool money)
        {
            if (InAir > 0) InAir--;
            var s = Of(player); if (!Running || s == null) return;
            s.Streak = made ? s.Streak + 1 : 0;
            switch (Mode)
            {
                case HoopMode.World:
                    if (!made || s.Done) break;
                    s.Score++; s.Spot++; if (s.Spot >= Spots) { s.Spot = Spots - 1; s.Done = true; Finish(player); }
                    break;
                case HoopMode.Shootout:
                    if (!made) break;
                    int points = (distance >= HideoutLayout.ThreeRadius ? 3 : 2) + (clean ? 1 : 0) + (s.Streak >= 3 ? 1 : 0);
                    s.Score += money ? points * 2 : points;
                    break;
                case HoopMode.Horse:
                    if (player != Turn) break;
                    if (Turn == Setter)
                    {
                        if (made) { Matching = true; Pass(); }
                        else { Matching = false; Pass(); Setter = Turn; }
                    }
                    else
                    {
                        if (!made) s.Letters++;
                        Pass();
                    }
                    break;
            }
        }

        bool Alive(Seat s) => s.Letters < Word.Length;
        /// <summary>HORSE: on to the next player still in it. Coming back round to whoever set the shot clears it.</summary>
        void Pass()
        {
            var alive = Seats.Where(Alive).ToList();
            if (alive.Count < 2) { Finish(alive.Count == 1 ? alive[0].Player : -1); return; }
            var next = alive.FirstOrDefault(s => s.Player > Turn) ?? alive[0];
            Turn = next.Player; TurnLeft = TurnTime;
            if (Turn == Setter) Matching = false;
            if (Of(Setter) == null || !Alive(Of(Setter))) { Setter = Turn; Matching = false; }
        }

        void Finish(int winner) { Winner = winner; Running = false; InAir = 0; Turn = -1; Matching = false; }

        /// <summary>Returns the player whose turn ran out, or -1.</summary>
        public int Tick(float dt)
        {
            if (!Running || !(dt > 0)) return -1;
            if (Wait > 0) { Wait = Math.Max(0, Wait - dt); return -1; }
            Played += dt;
            if (Mode == HoopMode.Horse)
            {
                if (InAir > 0 || (TurnLeft -= dt) > 0) return -1;
                int slow = Turn; InAir = 1; Judge(slow, false, 0, false, false); return slow;
            }
            if (Left > 0) return -1;
            // a shot already in the air at the buzzer still counts
            if (InAir > 0 && (overdue += dt) < 4) return -1;
            if (Mode == HoopMode.Shootout)
            {
                var best = Seats.OrderByDescending(s => s.Score).ToList();
                Finish(best.Count == 1 || best.Count > 1 && best[0].Score > best[1].Score ? best[0].Player : -1);
            }
            else Finish(-1);
            return -1;
        }

        /// <summary>Someone left the barn.</summary>
        public void Forget(int player)
        {
            var s = Of(player); if (s == null) return;
            if (Running && Mode == HoopMode.Horse && player == Turn) { Pass(); InAir = 0; }
            Seats.Remove(s);
            if (!Running) return;
            if (Seats.Count == 0) Stop();
            else if (Mode == HoopMode.Horse && Seats.Count(Alive) < 2) Finish(Seats.FirstOrDefault(Alive)?.Player ?? -1);
            else if (Mode == HoopMode.Horse && Of(Setter) == null) { Setter = Turn; Matching = false; }
        }

        static ushort Big(int n) => (ushort)Math.Clamp(n, 0, 65535);
        static byte Cap(int n) => (byte)Math.Clamp(n, 0, 255);

        public void Save(BinaryWriter w)
        {
            w.Write((byte)Mode); w.Write(Running); w.Write(Wait); w.Write(Played); w.Write((sbyte)Turn); w.Write((sbyte)Setter); w.Write(TurnLeft);
            w.Write(Matching); w.Write(MarkX); w.Write(MarkZ); w.Write((sbyte)Winner); w.Write((byte)Round); w.Write(Cap(InAir)); w.Write(Cap(Math.Min(Seats.Count, 8)));
            foreach (var s in Seats.Take(8)) { w.Write((byte)s.Player); w.Write(Big(s.Score)); w.Write(Big(s.Shots)); w.Write(Cap(s.Spot)); w.Write(Cap(s.Letters)); w.Write(Cap(s.Streak)); w.Write(s.Done); }
        }

        /// <summary>Returns null if the bytes don't add up.</summary>
        public static HoopGame Read(BinaryReader r)
        {
            var g = new HoopGame { Mode = (HoopMode)r.ReadByte(), Running = r.ReadBoolean(), Wait = r.ReadSingle(), Played = r.ReadSingle(), Turn = r.ReadSByte(), Setter = r.ReadSByte(), TurnLeft = r.ReadSingle(), Matching = r.ReadBoolean(), MarkX = r.ReadSingle(), MarkZ = r.ReadSingle(), Winner = r.ReadSByte(), Round = r.ReadByte(), InAir = r.ReadByte() };
            int n = r.ReadByte(); if (g.Mode > HoopMode.Horse || n > 8 || !float.IsFinite(g.Wait) || !float.IsFinite(g.Played) || !float.IsFinite(g.MarkX) || !float.IsFinite(g.MarkZ) || g.Played < 0 || g.Played > 1e6f) return null;
            for (int i = 0; i < n; i++) g.Seats.Add(new Seat { Player = r.ReadByte(), Score = r.ReadUInt16(), Shots = r.ReadUInt16(), Spot = r.ReadByte(), Letters = Math.Min((int)r.ReadByte(), Word.Length), Streak = r.ReadByte(), Done = r.ReadBoolean() });
            return g;
        }

        public void Take(HoopGame o)
        {
            Mode = o.Mode; Running = o.Running; Wait = o.Wait; Played = o.Played; Turn = o.Turn; Setter = o.Setter; TurnLeft = o.TurnLeft; Matching = o.Matching; MarkX = o.MarkX; MarkZ = o.MarkZ; Winner = o.Winner; Round = o.Round; InAir = o.InAir;
            Seats.Clear(); Seats.AddRange(o.Seats);
        }
    }
}

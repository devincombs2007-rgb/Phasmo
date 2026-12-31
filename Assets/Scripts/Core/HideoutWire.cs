using System;
using System.IO;

namespace Phasmo.Core
{
    /// <summary>What the host and joiners say to each other in the hideout. The first byte keeps it apart from everything else on the line.</summary>
    public static class HideoutWire
    {
        /// <summary>Joiner asks (reliable), host's whole picture (latest wins), host's news (reliable).</summary>
        public const byte Ask = 60, State = 61, News = 62;
        /// <summary>The unreliable channel the snapshot travels on. The job itself uses 0 and 1.</summary>
        public const int Channel = 3;
        public enum Do : byte { Pick, Drop, Shoot, Throw, Start, Stop }
        public static bool Mine(byte[] d) => d != null && d.Length > 1 && d[0] >= Ask && d[0] <= News;

        static byte[] Pack(byte type, Action<BinaryWriter> f) { using (var s = new MemoryStream()) using (var w = new BinaryWriter(s)) { w.Write(type); f(w); w.Flush(); return s.ToArray(); } }
        static void Write(BinaryWriter w, H3 p) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
        static H3 Read(BinaryReader r) => new H3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

        public static byte[] Request(Do what, int ball = 0, H3 from = default, H3 velocity = default) =>
            Pack(Ask, w => { w.Write((byte)what); w.Write((byte)ball); Write(w, from); Write(w, velocity); });

        /// <summary>Host: carry out what a player asked, if it's allowed. Their own say-so never moves anyone else's ball.</summary>
        public static bool Serve(HideoutCourt court, byte[] d, int player, H3 feet)
        {
            if (d == null || d.Length != 27 || d[0] != Ask) return false;
            var r = new BinaryReader(new MemoryStream(d, 1, d.Length - 1)); var what = (Do)r.ReadByte(); int ball = r.ReadByte(); var from = Read(r); var velocity = Read(r);
            switch (what)
            {
                case Do.Pick: return court.Pick(player, ball, feet);
                case Do.Drop: return court.Drop(player, feet);
                case Do.Shoot: return court.Shoot(player, from, velocity, feet);
                case Do.Throw: return court.Throw(player, from, velocity, feet);
                case Do.Start: return court.Start(player, (HoopMode)ball);
                case Do.Stop: return court.StopGame(player);
                default: return false;
            }
        }

        public static byte[] Snapshot(HideoutCourt court, int boardSeed, int posting) =>
            Pack(State, w => { w.Write(boardSeed); w.Write((byte)posting); court.Save(w); });

        public static bool ReadSnapshot(HideoutCourt court, byte[] d, int me, out int boardSeed, out int posting)
        {
            boardSeed = posting = 0; if (d == null || d.Length < 7 || d[0] != State) return false;
            var r = new BinaryReader(new MemoryStream(d, 1, d.Length - 1)); int seed = r.ReadInt32(), pick = r.ReadByte();
            if (!court.Load(r, me)) return false;
            boardSeed = seed; posting = pick; return true;
        }

        public static byte[] Event(CourtEvent e) =>
            Pack(News, w => { w.Write((byte)e.Cue); w.Write((sbyte)e.Player); w.Write((byte)e.Ball); w.Write((byte)Math.Clamp(e.Points, 0, 255)); w.Write(e.Strength); Write(w, e.At); w.Write(e.Clean); });

        public static bool ReadEvent(byte[] d, out CourtEvent e)
        {
            e = default; if (d == null || d.Length != 22 || d[0] != News) return false;
            var r = new BinaryReader(new MemoryStream(d, 1, d.Length - 1));
            e = new CourtEvent { Cue = (CourtCue)r.ReadByte(), Player = r.ReadSByte(), Ball = r.ReadByte(), Points = r.ReadByte(), Strength = r.ReadSingle(), At = Read(r), Clean = r.ReadBoolean() };
            return e.Cue <= CourtCue.Dart && e.At.Finite;
        }
    }
}

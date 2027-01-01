using System;
using System.IO;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>What it takes to call Ashmaw, and what it takes to send it back.</summary>
    public static class Summoning
    {
        /// <summary>Lit candles that must stand on the chalk before the name means anything.</summary>
        public const int Candles = 3;
        /// <summary>Throws in one flask.</summary>
        public const int Splashes = 3;
        public const float CallReach = 3.2f, QuenchReach = 3.4f, KneelReach = 1.3f, SplashEvery = 1.2f;
        /// <summary>The row on the ask list, for a crew with no microphone.</summary>
        public const string CallRow = "Call what is below";

        /// <summary>Only a house with a circle in its cellar has anything under it.</summary>
        public static bool HasCircle(House h) => h != null && h.Farm && h.rooms.Any(r => r.below && h.ritualX > r.x0 && h.ritualX < r.x1 && h.ritualZ > r.z0 && h.ritualZ < r.z1);
        public static P Circle(House h) => new P(h.ritualX, h.ritualZ);

        /// <summary>A candle counts when it is burning where somebody stood it, on or just outside the chalk.</summary>
        public static bool CandleCounts(House h, P at, bool below, bool lit, bool standing) => lit && standing && below && P.Dist(at, Circle(h)) <= Rite.CircleRadius + .3f;
        /// <summary>Did they say it? Only the name, or the words on the ask list.</summary>
        public static bool Calls(string said)
        {
            var s = " " + Speech.Clean(said ?? "") + " ";
            return s.Contains(" ashmaw ") || s.Contains(" " + Speech.Clean(CallRow) + " ");
        }
        /// <summary>Near enough, down in the cellar with it.</summary>
        public static bool CanCall(House h, P at, bool below) => below && P.Dist(at, Circle(h)) <= CallReach;
        /// <summary>Kneeling in the break in the chalk.</summary>
        public static bool Kneels(House h, P at, bool below, bool crouched) => crouched && below && P.Dist(at, Rite.Gap(h)) < KneelReach;
        /// <summary>A spot pushed out of the open hole to its rim, so nothing is ever left hanging over it.</summary>
        public static P Rim(House h, P at, float clear = Rite.HoleRadius + .2f)
        {
            var c = Circle(h); float dx = at.x - c.x, dz = at.z - c.z, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d >= clear) return at;
            if (d < .001f) { dx = 0; dz = -1; d = 1; }
            return new P(c.x + dx / d * clear, c.z + dz / d * clear);
        }
    }

    /// <summary>
    /// Where Ashmaw is and what it is doing, as the host sends it many times a second. The first byte keeps it apart from
    /// everything else on the line.
    /// </summary>
    public struct DemonSight
    {
        public const byte Type = 5;
        /// <summary>The unreliable channel it travels on. The job uses 0 and 1, the hideout 3.</summary>
        public const int Channel = 2;
        public float X, Z, Yaw, Moving, T, Closed;
        public RitePhase Phase; public DemonState State; public int Holder, Chasing;

        public byte[] Write()
        {
            using var s = new MemoryStream(); using var w = new BinaryWriter(s);
            w.Write(Type); w.Write(X); w.Write(Z); w.Write(Yaw); w.Write(Moving); w.Write(T); w.Write(Closed); w.Write((byte)Phase); w.Write((byte)State); w.Write((sbyte)Holder); w.Write((sbyte)Chasing);
            w.Flush(); return s.ToArray();
        }
        public static bool Read(byte[] d, out DemonSight sight)
        {
            sight = default; if (d == null || d.Length != 29 || d[0] != Type) return false;
            using var r = new BinaryReader(new MemoryStream(d, 1, d.Length - 1));
            sight.X = r.ReadSingle(); sight.Z = r.ReadSingle(); sight.Yaw = r.ReadSingle(); sight.Moving = r.ReadSingle(); sight.T = r.ReadSingle(); sight.Closed = r.ReadSingle();
            sight.Phase = (RitePhase)r.ReadByte(); sight.State = (DemonState)r.ReadByte(); sight.Holder = r.ReadSByte(); sight.Chasing = r.ReadSByte();
            bool finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
            return finite(sight.X) && finite(sight.Z) && finite(sight.Yaw) && finite(sight.Moving) && finite(sight.T) && finite(sight.Closed) && sight.Phase <= RitePhase.Closed && sight.State <= DemonState.Gone;
        }
    }
}

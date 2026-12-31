using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>IMA ADPCM: shrinks voice 4 to 1 so chat stays light. Each frame carries its own start state, so a lost packet is just a tiny gap.</summary>
    public static class VoiceCodec
    {
        public const int Rate = 16000, Frame = 640; // 40 ms
        static readonly int[] Move = { -1, -1, -1, -1, 2, 4, 6, 8 };
        static readonly int[] Steps = MakeSteps();
        static int[] MakeSteps() { var s = new int[89]; double v = 7; for (int i = 0; i < 89; i++) { s[i] = (int)Math.Min(32767, Math.Round(v)); v = Math.Max(v * 1.1, v + 1); } return s; }
        public static byte[] Encode(float[] pcm, int at, int n)
        {
            var o = new byte[3 + (n + 1) / 2]; int pred = Short(pcm[at]), idx = 0; float peak = 0; for (int i = 1; i < Math.Min(n, 40); i++) peak = Math.Max(peak, Math.Abs(pcm[at + i] - pcm[at + i - 1]) * 32767);
            while (idx < 88 && Steps[idx] < peak) idx++; o[0] = (byte)pred; o[1] = (byte)(pred >> 8); o[2] = (byte)idx;
            for (int i = 0; i < n; i++)
            {
                int diff = Short(pcm[at + i]) - pred, code = 0; if (diff < 0) { code = 8; diff = -diff; } int st = Steps[idx], d = st >> 3;
                if (diff >= st) { code |= 4; diff -= st; d += st; } if (diff >= st >> 1) { code |= 2; diff -= st >> 1; d += st >> 1; } if (diff >= st >> 2) { code |= 1; d += st >> 2; }
                pred = Clamp((code & 8) != 0 ? pred - d : pred + d); idx = Math.Max(0, Math.Min(88, idx + Move[code & 7])); o[3 + i / 2] |= (byte)(i % 2 == 0 ? code : code << 4);
            }
            return o;
        }
        public static float[] Decode(byte[] b)
        {
            if (b == null || b.Length < 4) return new float[0]; int n = (b.Length - 3) * 2, pred = (short)(b[0] | b[1] << 8), idx = Math.Min(88, (int)b[2]); var o = new float[n];
            for (int i = 0; i < n; i++) { int code = i % 2 == 0 ? b[3 + i / 2] & 15 : b[3 + i / 2] >> 4, st = Steps[idx], d = st >> 3; if ((code & 4) != 0) d += st; if ((code & 2) != 0) d += st >> 1; if ((code & 1) != 0) d += st >> 2; pred = Clamp((code & 8) != 0 ? pred - d : pred + d); idx = Math.Max(0, Math.Min(88, idx + Move[code & 7])); o[i] = pred / 32768f; }
            return o;
        }
        static int Short(float f) => Clamp((int)(f * 32767)); static int Clamp(int v) => Math.Max(-32768, Math.Min(32767, v));
        public static float Loudness(float[] a, int at, int n) { double s = 0; for (int i = 0; i < n; i++) s += a[at + i] * a[at + i]; return (float)Math.Sqrt(s / Math.Max(1, n)); }
    }

    /// <summary>What the Borrower steals: short bits of real speech from this match only. Lives in memory on the host, is never saved, and is wiped when the match ends.</summary>
    public class VoiceMemory
    {
        const int MaxPerPlayer = 14, MinFrames = 12, MaxFrames = 90, Quiet = 9;          // half a second to 3.6 seconds, ended by a pause
        class Take { public List<byte[]> F = new List<byte[]>(); public int Silent; public double Last; }
        /// <summary>Silence isn't sent over the network, so a gap this long in the frames is the pause that ends a take.</summary>
        public const double Pause = .45;
        List<int> known;
        readonly Dictionary<int, Take> live = new Dictionary<int, Take>(); readonly Dictionary<int, List<byte[][]>> kept = new Dictionary<int, List<byte[][]>>(); readonly Random rng = new Random();
        /// <param name="now">Seconds on any steady clock.</param>
        public void Add(int player, byte[] frame, float loud, double now = 0)
        {
            if (live.TryGetValue(player, out var t) && now - t.Last > Pause) { Close(player, t); t = null; }
            if (t == null) live[player] = t = new Take(); bool talking = loud > .012f; t.Last = now; if (t.F.Count == 0 && !talking) return;
            t.F.Add(frame); t.Silent = talking ? 0 : t.Silent + 1; if (t.Silent >= Quiet || t.F.Count >= MaxFrames) Close(player, t);
        }
        /// <summary>Keeps what somebody said once they have stopped. Call now and then.</summary>
        public void Tick(double now)
        {
            int done = -1; Take t = null; foreach (var kv in live) if (now - kv.Value.Last > Pause) { done = kv.Key; t = kv.Value; break; }
            if (t != null) Close(done, t);
        }
        void Close(int player, Take t)
        {
            int n = t.F.Count - Math.Max(0, t.Silent - 2); if (n >= MinFrames) { if (!kept.TryGetValue(player, out var l)) kept[player] = l = new List<byte[][]>(); l.Add(t.F.Take(n).ToArray()); if (l.Count > MaxPerPlayer) l.RemoveAt(rng.Next(l.Count)); known = null; }
            live.Remove(player);
        }
        /// <summary>Whose voice it can use. Cached: the ghost asks every frame.</summary>
        public List<int> Known => known ?? (known = kept.Where(k => k.Value.Count >= 2).Select(k => k.Key).ToList());
        public byte[][] Steal(int player) => kept.TryGetValue(player, out var l) && l.Count > 0 ? l[rng.Next(l.Count)] : null;
        /// <summary>Someone left: their voice goes with them.</summary>
        public void Forget(int player) { live.Remove(player); kept.Remove(player); known = null; }
        public void Wipe() { live.Clear(); kept.Clear(); known = null; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>Who is ready before a job. The host keeps the list and sends it round; joiners send only their own line.</summary>
    public sealed class LobbyState
    {
        const byte Whole = 0, Own = 1;
        readonly Dictionary<int, byte> crew = new Dictionary<int, byte>();
        public int Difficulty = 1; public bool Starting;

        static byte Flags(bool ready, bool mic) => (byte)((ready ? 1 : 0) | (mic ? 2 : 0));
        public void Set(int id, bool ready, bool mic) => crew[id] = Flags(ready, mic);
        public bool Ready(int id) => crew.TryGetValue(id, out var f) && (f & 1) != 0;
        public bool Mic(int id) => crew.TryGetValue(id, out var f) && (f & 2) != 0;
        public bool Heard(int id) => crew.ContainsKey(id);
        public void Keep(IEnumerable<int> ids)
        {
            var keep = new HashSet<int>(ids);
            foreach (var id in crew.Keys.Where(k => !keep.Contains(k)).ToList()) crew.Remove(id);
        }
        /// <summary>Joiners who haven't said they're ready. The host is ready by pressing start.</summary>
        public List<int> Waiting(IEnumerable<int> ids, int host = 0) => ids.Where(i => i != host && !Ready(i)).OrderBy(i => i).ToList();

        public byte[] Pack(byte type)
        {
            var d = new byte[5 + crew.Count * 2];
            d[0] = type; d[1] = Whole; d[2] = (byte)Difficulty; d[3] = (byte)(Starting ? 1 : 0); d[4] = (byte)crew.Count;
            int at = 5; foreach (var c in crew) { d[at++] = (byte)c.Key; d[at++] = c.Value; }
            return d;
        }
        public static byte[] PackOwn(byte type, bool ready, bool mic) => new[] { type, Own, Flags(ready, mic) };

        /// <summary>Takes a packet. The host only believes a joiner about themself, and ignores anything malformed.</summary>
        public bool Read(byte[] d, bool hosting, int from, int difficulties)
        {
            if (d == null || d.Length < 3) return false;
            if (hosting)
            {
                if (d[1] != Own || d.Length != 3 || from <= 0) return false;
                crew[from] = (byte)(d[2] & 3); return true;
            }
            if (d[1] != Whole || d.Length < 5 || d.Length != 5 + d[4] * 2 || d[2] >= difficulties) return false;
            Difficulty = d[2]; Starting = d[3] != 0; crew.Clear();
            for (int i = 0; i < d[4]; i++) crew[d[5 + i * 2]] = (byte)(d[6 + i * 2] & 3);
            return true;
        }
    }
}

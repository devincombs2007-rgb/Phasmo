using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
namespace Phasmo.Core
{
    /// <summary>Small UDP layer: one player hosts, up to three join. Reliable messages arrive in order; voice and movement are fire and forget.</summary>
    public class Net : IDisposable
    {
        public const int Port = 47777, MaxPlayers = 4, Version = 2, MaxReliable = 60000; const uint Magic = 0x50534D31;
        enum K : byte { Find, Found, Join, Welcome, Full, Raw, Rel, Ack, Bye, Ping }
        class Peer { public int Id; public uint Session; public IPEndPoint At; public string Name; public ushort Out, In; public double Seen; public readonly SortedDictionary<ushort, (byte[] d, double t)> Wait = new SortedDictionary<ushort, (byte[], double)>(); public readonly Dictionary<ushort, byte[]> Early = new Dictionary<ushort, byte[]>(); }
        public class Game { public IPEndPoint At; public string Host; public int Players; public double Seen; }

        readonly Socket sock; readonly List<Peer> peers = new List<Peer>(); readonly System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew(); readonly byte[] buf = new byte[65536]; double lastPing, lastJoin; IPEndPoint target; uint session; bool closed;
        public bool Hosting { get; private set; } public int Me { get; private set; } = -1; public string Name; public bool Open = true, WasFull; public bool Connected => Me >= 0; public readonly List<Game> Games = new List<Game>();
        public event Action<int, byte[]> Got; public event Action<int, string> Joined; public event Action<int> Left;
        double Now => sw.Elapsed.TotalSeconds;

        Net(int port) { sock = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true }; sock.Bind(new IPEndPoint(IPAddress.Any, port)); }
        public static Net Host(string name, int port = Port) => new Net(port) { Hosting = true, Me = 0, Name = string.IsNullOrEmpty(name) ? "Player" : name };
        public static Net Client(string name) => new Net(0) { Name = name };
        public void Search() { Blast(new IPEndPoint(IPAddress.Broadcast, Port), W(K.Find)); }
        public void Join(IPEndPoint ep) { target = ep; WasFull = false; lastJoin = -9; session = (uint)Guid.NewGuid().GetHashCode() | 1; }
        public static IPEndPoint Address(string text) { var p = (text ?? "").Trim().Split(':'); if (!IPAddress.TryParse(p[0], out var ip)) return null; if (p.Length < 2) return new IPEndPoint(ip, Port); return int.TryParse(p[1], out int q) && q > 0 && q < 65536 ? new IPEndPoint(ip, q) : null; }
        public static string LocalAddress() { try { using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0)) { s.Connect("192.0.2.1", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } } catch { return "?"; } }

        static byte[] W(K k, Action<BinaryWriter> f = null) { using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) { w.Write(Magic); w.Write((byte)k); f?.Invoke(w); w.Flush(); return m.ToArray(); } }
        void Blast(IPEndPoint to, byte[] d) { if (closed) return; try { sock.SendTo(d, to); } catch (SocketException) { } }
        void SendTo(Peer p, byte[] d, bool reliable)
        {
            if (!reliable) { Blast(p.At, W(K.Raw, w => w.Write(d))); return; }
            if (d.Length > MaxReliable) throw new ArgumentException("message is too big"); ushort q = p.Out++; var pk = W(K.Rel, w => { w.Write(q); w.Write(d); }); p.Wait[q] = (pk, Now); Blast(p.At, pk);
        }
        /// <summary>Host: to everyone, or to one player. Client: always to the host.</summary>
        public void Send(byte[] d, bool reliable, int to = -1, int except = -1) { foreach (var p in peers.ToArray()) if ((to < 0 || p.Id == to) && p.Id != except) SendTo(p, d, reliable); }

        public void Poll()
        {
            for (int guard = 0; guard < 400 && !closed; guard++)
            {
                EndPoint from = new IPEndPoint(IPAddress.Any, 0); int n; try { if (sock.Available == 0) break; n = sock.ReceiveFrom(buf, ref from); } catch (SocketException) { continue; }
                if (n < 5 || BitConverter.ToUInt32(buf, 0) != Magic) continue; try { Take((K)buf[4], new BinaryReader(new MemoryStream(buf, 5, n - 5, false)), n - 5, (IPEndPoint)from); } catch (EndOfStreamException) { }
            }
            if (closed) return;
            if (!Hosting && target != null && Me < 0 && Now - lastJoin > .5) { lastJoin = Now; Blast(target, W(K.Join, w => { w.Write(Version); w.Write(Name ?? "Player"); w.Write(session); })); }
            foreach (var p in peers.ToArray())
            {
                foreach (var q in p.Wait.Keys.ToArray()) if (Now - p.Wait[q].t > .15) { Blast(p.At, p.Wait[q].d); p.Wait[q] = (p.Wait[q].d, Now); }
                if (Now - p.Seen > 10) { Drop(p); if (closed) return; }
            }
            if (Now - lastPing > 1) { lastPing = Now; foreach (var p in peers) Blast(p.At, W(K.Ping)); }
            Games.RemoveAll(g => Now - g.Seen > 5);
        }
        void Drop(Peer p) { if (!peers.Remove(p)) return; if (!Hosting) { Me = -1; target = null; } Left?.Invoke(p.Id); }
        Peer Of(IPEndPoint e) => peers.FirstOrDefault(p => p.At.Equals(e));

        void Take(K k, BinaryReader r, int len, IPEndPoint from)
        {
            var p = Of(from); if (p != null) p.Seen = Now;
            switch (k)
            {
                case K.Find: if (Hosting && Open && peers.Count < MaxPlayers - 1) Blast(from, W(K.Found, w => { w.Write(Name); w.Write(peers.Count + 1); })); break;
                case K.Found: { string h = r.ReadString(); int c = r.ReadInt32(); var g = Games.FirstOrDefault(x => x.At.Equals(from)); if (g == null) Games.Add(g = new Game { At = from }); g.Host = h; g.Players = c; g.Seen = Now; break; }
                case K.Join:
                    if (!Hosting) break; int ver = r.ReadInt32(); string name = r.ReadString(); uint ses = r.ReadUInt32(); if (name.Length > 16) name = name.Substring(0, 16); if (p != null && p.Session != ses) { Drop(p); p = null; if (closed) return; }
                    if (p == null) { if (ver != Version || !Open || peers.Count >= MaxPlayers - 1) { Blast(from, W(K.Full)); break; } int id = 1; while (peers.Any(x => x.Id == id)) id++; p = new Peer { Id = id, At = from, Name = name, Seen = Now, Session = ses }; peers.Add(p); Blast(from, W(K.Welcome, w => { w.Write(id); w.Write(ses); })); Joined?.Invoke(id, name); }
                    else Blast(from, W(K.Welcome, w => { w.Write(p.Id); w.Write(p.Session); })); break;
                case K.Welcome: if (!Hosting && Me < 0 && from.Equals(target)) { int mine = r.ReadInt32(); if (r.ReadUInt32() != session) break; peers.Clear(); peers.Add(new Peer { Id = 0, At = from, Seen = Now, Session = session }); Me = mine; Joined?.Invoke(0, "Host"); } break;
                case K.Full: if (!Hosting && Me < 0 && from.Equals(target)) { target = null; WasFull = true; } break;
                case K.Raw: if (p != null) Got?.Invoke(p.Id, r.ReadBytes(len)); break;
                case K.Rel:
                    if (p == null) break; ushort q = r.ReadUInt16(); var body = r.ReadBytes(len - 2); short ahead = (short)(q - p.In); if (ahead > 2000) break; Blast(from, W(K.Ack, w => w.Write(q))); if (ahead < 0) break; p.Early[q] = body;
                    while (p.Early.TryGetValue(p.In, out var next)) { p.Early.Remove(p.In); p.In++; Got?.Invoke(p.Id, next); if (closed) return; } break;
                case K.Ack: if (p != null) p.Wait.Remove(r.ReadUInt16()); break;
                case K.Bye: if (p != null && r.ReadUInt32() == p.Session) Drop(p); break;
            }
        }
        public void Dispose() { if (closed) return; foreach (var p in peers) Blast(p.At, W(K.Bye, w => w.Write(p.Session))); closed = true; peers.Clear(); Me = -1; sock.Close(); }
    }
}

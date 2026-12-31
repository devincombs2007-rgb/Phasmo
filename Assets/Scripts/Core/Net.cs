using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
namespace Phasmo.Core
{
    /// <summary>The wire under Net. Play uses a UDP socket; the tests put a pretend one here that loses and delays things.</summary>
    public interface ILink : IDisposable
    {
        int Port { get; }
        void Send(byte[] d, IPEndPoint to);
        /// <summary>Puts the next waiting packet in the buffer and returns its length, or -1 when there is nothing to read.</summary>
        int Receive(byte[] into, out IPEndPoint from);
    }

    public sealed class UdpLink : ILink
    {
        /// <summary>Xbox lets an app bind these ports and then silently drops what is sent to them.</summary>
        public const int Blocked = 57344;
        readonly Socket sock;
        public int Port => ((IPEndPoint)sock.LocalEndPoint).Port;

        public UdpLink(int port)
        {
            sock = Open(port);
            if (port != 0 || Port < Blocked) return;
            // The system picked a port in the blocked range, so pick one ourselves.
            for (int p = 47800; p < 47900; p++)
                try { var other = Open(p); sock.Close(); sock = other; return; } catch (SocketException) { }
        }
        static Socket Open(int port)
        {
            var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp) { Blocking = false, EnableBroadcast = true };
            try { s.ReceiveBufferSize = 1 << 20; s.SendBufferSize = 1 << 19; } catch (SocketException) { }   // ride out a loading hitch without losing packets
            try { s.Bind(new IPEndPoint(IPAddress.Any, port)); } catch { s.Close(); throw; }
            return s;
        }
        public void Send(byte[] d, IPEndPoint to) { try { sock.SendTo(d, to); } catch (SocketException) { } }
        public int Receive(byte[] into, out IPEndPoint from)
        {
            from = null;
            // A peer that has gone shows up here as an error (Windows does that for UDP). Skip a few, never spin on a dead socket.
            for (int errors = 0; errors < 8; errors++)
                try { if (sock.Available == 0) return -1; EndPoint e = new IPEndPoint(IPAddress.Any, 0); int n = sock.ReceiveFrom(into, ref e); from = (IPEndPoint)e; return n; }
                catch (SocketException) { }
            return -1;
        }
        public void Dispose() => sock.Close();
    }

    /// <summary>Small UDP layer: one player hosts, up to three join. Reliable messages arrive in order; "latest" messages drop anything older than what already came; voice is fire and forget.</summary>
    public class Net : IDisposable
    {
        public const int Port = 47777, MaxPlayers = 4, Version = 5, MaxReliable = 60000, Channels = 4, MaxName = 16; const uint Magic = 0x50534D31; const double Silence = 10, Resend = .15;
        // Everything after the handshake carries the session number, so leftovers from an earlier connection can't touch the new one.
        enum K : byte { Find, Found, Join, Welcome, Refuse, Raw, Rel, Ack, Bye, Ping, Latest }
        enum Why : byte { Full, Closed, Version }
        class Peer
        {
            public int Id; public uint Session; public IPEndPoint At; public string Name, Asked; public ushort Out, In; public double Seen;
            public readonly SortedDictionary<ushort, (byte[] d, double t)> Wait = new SortedDictionary<ushort, (byte[], double)>(); public readonly Dictionary<ushort, byte[]> Early = new Dictionary<ushort, byte[]>();
            public readonly ushort[] LatestOut = new ushort[Channels], LatestIn = new ushort[Channels]; public readonly bool[] LatestSeen = new bool[Channels];
        }
        public class Game { public IPEndPoint At; public string Host; public int Players; public double Seen; }

        readonly ILink link; readonly List<Peer> peers = new List<Peer>(); readonly Func<double> clock; readonly Queue<(IPEndPoint, uint)> departed = new Queue<(IPEndPoint, uint)>(); readonly byte[] buf = new byte[65536]; double lastPing, lastJoin; IPEndPoint target; uint session; bool closed;
        public bool Hosting { get; private set; } public int Me { get; private set; } = -1; public string Name; public bool Open = true, WasFull; public bool Connected => Me >= 0; public readonly List<Game> Games = new List<Game>();
        /// <summary>Why the host turned us away, ready to show.</summary>
        public string Refused { get; private set; } = "";
        /// <summary>True when the last connection was lost rather than ended with a goodbye.</summary>
        public bool TimedOut { get; private set; }
        public event Action<int, byte[]> Got; public event Action<int, string> Joined; public event Action<int> Left;
        /// <summary>A bad packet, or a handler that threw on one. Polling carries on.</summary>
        public event Action<Exception> Error;
        double Now => clock();
        public int ListenPort => link.Port;

        Net(ILink link, Func<double> clock)
        {
            this.link = link;
            if (clock == null) { var sw = System.Diagnostics.Stopwatch.StartNew(); clock = () => sw.Elapsed.TotalSeconds; }
            this.clock = clock;
        }
        public static Net Host(string name, int port = Port) => Host(name, new UdpLink(port));
        public static Net Host(string name, ILink link, Func<double> clock = null) => new Net(link, clock) { Hosting = true, Me = 0, Name = Tidy(name) };
        public static Net Client(string name) => Client(name, new UdpLink(0));
        public static Net Client(string name, ILink link, Func<double> clock = null) => new Net(link, clock) { Name = Tidy(name) };

        /// <summary>A name that is safe to put in lists and on screen.</summary>
        public static string Tidy(string name)
        {
            var s = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim(); if (s.Length > MaxName) s = s.Substring(0, MaxName).Trim();
            return s.Length == 0 ? "Player" : s;
        }
        string Unique(string name) { var n = name; for (int i = 2; n == Name || peers.Any(x => x.Name == n); i++) n = name.Substring(0, Math.Min(name.Length, MaxName - 2)) + " " + i; return n; }

        public void Search()
        {
            var d = W(K.Find); Blast(new IPEndPoint(IPAddress.Broadcast, Port), d);
            // Some routers only pass the subnet's own broadcast address.
            if (IPAddress.TryParse(LocalAddress(), out var ip)) { var b = ip.GetAddressBytes(); if (b.Length == 4) { b[3] = 255; Blast(new IPEndPoint(new IPAddress(b), Port), d); } }
        }
        public void Join(IPEndPoint ep) { target = ep; WasFull = false; Refused = ""; lastJoin = -9; session = (uint)Guid.NewGuid().GetHashCode() | 1; }
        public static IPEndPoint Address(string text) { var p = (text ?? "").Trim().Split(':'); if (!IPAddress.TryParse(p[0], out var ip)) return null; if (p.Length < 2) return new IPEndPoint(ip, Port); return int.TryParse(p[1], out int q) && q > 0 && q < 65536 ? new IPEndPoint(ip, q) : null; }

        static string local; static readonly System.Diagnostics.Stopwatch localAge = new System.Diagnostics.Stopwatch();
        /// <summary>This machine's address on the home network. Cached, because the lobby asks every frame.</summary>
        public static string LocalAddress()
        {
            if (local != null && localAge.Elapsed.TotalSeconds < 5) return local;
            local = FindAddress(); localAge.Restart(); return local;
        }
        static string FindAddress()
        {
            try { using (var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0)) { s.Connect("192.0.2.1", 9); return ((IPEndPoint)s.LocalEndPoint).Address.ToString(); } } catch (Exception) { }
            // A network with no way out (a lone switch) has no route, but the machine still has an address.
            try { foreach (var a in Dns.GetHostAddresses(Dns.GetHostName())) if (a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a)) return a.ToString(); } catch (Exception) { }
            return "?";
        }

        static byte[] W(K k, Action<BinaryWriter> f = null) { using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) { w.Write(Magic); w.Write((byte)k); f?.Invoke(w); w.Flush(); return m.ToArray(); } }
        static byte[] S(K k, uint ses, Action<BinaryWriter> f = null) => W(k, w => { w.Write(ses); f?.Invoke(w); });
        void Blast(IPEndPoint to, byte[] d) { if (!closed) link.Send(d, to); }
        void SendTo(Peer p, byte[] d, bool reliable)
        {
            if (!reliable) { Blast(p.At, S(K.Raw, p.Session, w => w.Write(d))); return; }
            if (d.Length > MaxReliable) throw new ArgumentException("message is too big"); ushort q = p.Out++; var pk = S(K.Rel, p.Session, w => { w.Write(q); w.Write(d); }); p.Wait[q] = (pk, Now); Blast(p.At, pk);
        }
        /// <summary>Host: to everyone, or to one player. Client: always to the host.</summary>
        public void Send(byte[] d, bool reliable, int to = -1, int except = -1) { foreach (var p in peers.ToArray()) if ((to < 0 || p.Id == to) && p.Id != except) SendTo(p, d, reliable); }
        /// <summary>For things that are only worth having fresh, like where everyone is standing. Never resent; a late one is thrown away.</summary>
        public void SendLatest(int channel, byte[] d, int to = -1)
        {
            if ((uint)channel >= Channels) throw new ArgumentOutOfRangeException(nameof(channel));
            foreach (var p in peers) if (to < 0 || p.Id == to) { ushort q = p.LatestOut[channel]++; Blast(p.At, S(K.Latest, p.Session, w => { w.Write((byte)channel); w.Write(q); w.Write(d); })); }
        }

        public void Poll()
        {
            for (int guard = 0; guard < 600 && !closed; guard++)
            {
                int n = link.Receive(buf, out var from); if (n < 0) break;
                if (n < 5 || BitConverter.ToUInt32(buf, 0) != Magic) continue;
                try { Take((K)buf[4], new BinaryReader(new MemoryStream(buf, 5, n - 5, false)), n - 5, from); } catch (Exception e) { Error?.Invoke(e); }
            }
            if (closed) return;
            if (!Hosting && target != null && Me < 0 && Now - lastJoin > .5) { lastJoin = Now; Blast(target, W(K.Join, w => { w.Write(Version); w.Write(Name); w.Write(session); })); }
            foreach (var p in peers.ToArray())
            {
                if (p.Wait.Count > 0) foreach (var q in p.Wait.Keys.ToArray()) if (Now - p.Wait[q].t > Resend) { Blast(p.At, p.Wait[q].d); p.Wait[q] = (p.Wait[q].d, Now); }
                if (Now - p.Seen > Silence) { Drop(p, true); if (closed) return; }
            }
            if (Now - lastPing > 1) { lastPing = Now; foreach (var p in peers) Blast(p.At, S(K.Ping, p.Session)); }
            Games.RemoveAll(g => Now - g.Seen > 5);
        }
        void Drop(Peer p, bool silent) { if (!peers.Remove(p)) return; TimedOut = silent; if (Hosting) Departed(p.At, p.Session); else { Me = -1; target = null; } Left?.Invoke(p.Id); }
        // A join that was delayed on the way must not bring back someone who has already gone.
        void Departed(IPEndPoint at, uint ses) { departed.Enqueue((at, ses)); if (departed.Count > 32) departed.Dequeue(); }
        Peer Of(IPEndPoint e) => peers.FirstOrDefault(p => p.At.Equals(e));
        void Deliver(Peer p, byte[] d) { try { Got?.Invoke(p.Id, d); } catch (Exception e) { Error?.Invoke(e); } }
        void Refuse(IPEndPoint to, Why why) => Blast(to, W(K.Refuse, w => w.Write((byte)why)));

        void Take(K k, BinaryReader r, int len, IPEndPoint from)
        {
            var p = Of(from);
            switch (k)
            {
                case K.Find: if (Hosting && Open && peers.Count < MaxPlayers - 1) Blast(from, W(K.Found, w => { w.Write(Name); w.Write(peers.Count + 1); w.Write(Version); })); return;
                case K.Found: { if (Hosting) return; string h = r.ReadString(); int c = r.ReadInt32(); if (r.ReadInt32() != Version) return; var g = Games.FirstOrDefault(x => x.At.Equals(from)); if (g == null) Games.Add(g = new Game { At = from }); g.Host = h; g.Players = c; g.Seen = Now; return; }
                case K.Join:
                {
                    if (!Hosting) return; int ver = r.ReadInt32(); if (ver != Version) { Refuse(from, Why.Version); return; }
                    string name = Tidy(r.ReadString()); uint ses = r.ReadUInt32();
                    if (p != null && p.Session != ses) { Drop(p, false); p = null; if (closed) return; }
                    if (p == null)
                    {
                        if (departed.Contains((from, ses))) return;
                        // Someone restarting on the same machine before we noticed they were gone.
                        var ghost = peers.FirstOrDefault(x => x.Asked == name && x.At.Address.Equals(from.Address) && Now - x.Seen > 2.5); if (ghost != null) { Drop(ghost, true); if (closed) return; }
                        if (!Open) { Refuse(from, Why.Closed); return; }
                        if (peers.Count >= MaxPlayers - 1) { Refuse(from, Why.Full); return; }
                        int id = 1; while (peers.Any(x => x.Id == id)) id++; p = new Peer { Id = id, At = from, Name = Unique(name), Asked = name, Seen = Now, Session = ses }; peers.Add(p); Blast(from, S(K.Welcome, ses, w => w.Write(id))); Joined?.Invoke(id, p.Name);
                    }
                    else { p.Seen = Now; Blast(from, S(K.Welcome, p.Session, w => w.Write(p.Id))); }
                    return;
                }
                case K.Welcome: { if (Hosting || Me >= 0 || !from.Equals(target)) return; if (r.ReadUInt32() != session) return; int mine = r.ReadInt32(); peers.Clear(); peers.Add(new Peer { Id = 0, At = from, Seen = Now, Session = session }); Me = mine; TimedOut = false; Joined?.Invoke(0, "Host"); return; }
                case K.Refuse:
                {
                    if (Hosting || Me >= 0 || !from.Equals(target)) return; var why = (Why)r.ReadByte(); target = null; WasFull = true;
                    Refused = why == Why.Version ? "That game is running a different version." : why == Why.Full ? "That game is full." : "That game isn't letting anyone in.";
                    return;
                }
            }
            uint s = r.ReadUInt32(); len -= 4;
            // A player we no longer know (we gave up on them, or restarted) is told so at once instead of waiting out the timeout.
            if (p == null || p.Session != s)
            {
                if (Hosting && (k == K.Ping || k == K.Rel)) Blast(from, S(K.Bye, s, w => w.Write((byte)1)));      // 1: you were lost, not sent away
                if (Hosting && p == null && k == K.Bye) Departed(from, s);
                return;
            }
            p.Seen = Now;
            switch (k)
            {
                case K.Raw: Deliver(p, r.ReadBytes(len)); break;
                case K.Latest:
                {
                    int ch = r.ReadByte(); ushort q = r.ReadUInt16(); if (ch >= Channels || p.LatestSeen[ch] && (short)(q - p.LatestIn[ch]) <= 0) break;
                    p.LatestSeen[ch] = true; p.LatestIn[ch] = q; Deliver(p, r.ReadBytes(len - 3)); break;
                }
                case K.Rel:
                {
                    ushort q = r.ReadUInt16(); var body = r.ReadBytes(len - 2); short ahead = (short)(q - p.In); if (ahead > 2000) break; Blast(from, S(K.Ack, p.Session, w => w.Write(q))); if (ahead < 0) break; p.Early[q] = body;
                    while (p.Early.TryGetValue(p.In, out var next)) { p.Early.Remove(p.In); p.In++; Deliver(p, next); if (closed || !peers.Contains(p)) return; }
                    break;
                }
                case K.Ack: p.Wait.Remove(r.ReadUInt16()); break;
                case K.Bye: Drop(p, !Hosting && len > 0); break;
            }
        }
        // Goodbye goes three times: there is no time to wait for an answer, and one lost packet would leave friends staring at a frozen house.
        public void Dispose()
        {
            if (closed) return;
            for (int i = 0; i < 3; i++)
            {
                foreach (var p in peers) Blast(p.At, S(K.Bye, p.Session));
                if (!Hosting && Me < 0 && target != null) Blast(target, S(K.Bye, session));      // giving up on a join the host may already have taken
            }
            closed = true; peers.Clear(); Me = -1; link.Dispose();
        }
    }
}

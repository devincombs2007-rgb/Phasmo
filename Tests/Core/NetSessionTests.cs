using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Phasmo.Core;

/// <summary>Leaving, coming back, a host that vanishes, and movement packets that arrive late or out of order.</summary>
static class NetSessionTests
{
    // Stands between one client and the host. Fate decides per packet: null drops it, otherwise how long to hold it.
    sealed class Wire : IDisposable
    {
        readonly UdpClient udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        readonly List<(long due, byte[] data, IPEndPoint to)> held = new();
        readonly IPEndPoint host; IPEndPoint player; readonly Stopwatch clock = Stopwatch.StartNew();
        public Func<byte[], bool, int?> Fate = (d, toHost) => 0;
        public IPEndPoint Address => (IPEndPoint)udp.Client.LocalEndPoint;
        public Wire(IPEndPoint host) => this.host = host;
        public void Pump()
        {
            while (udp.Available > 0)
            {
                IPEndPoint from = null; var data = udp.Receive(ref from); bool down = from.Equals(host); if (!down) player = from;
                var wait = Fate(data, !down); if (wait != null) held.Add((clock.ElapsedMilliseconds + wait.Value, data, down ? player : host));
            }
            foreach (var p in held.Where(p => p.due <= clock.ElapsedMilliseconds).OrderBy(p => p.due).ToList()) { udp.Send(p.data, p.data.Length, p.to); held.Remove(p); }
        }
        public void Dispose() => udp.Dispose();
    }

    static bool Spin(int ms, Func<bool> until, params Action[] pumps)
    {
        var w = Stopwatch.StartNew();
        while (w.ElapsedMilliseconds < ms) { foreach (var p in pumps) p(); if (until()) return true; Thread.Sleep(2); }
        return until();
    }

    public static void Run(Action<bool, string> ok)
    {
        Names(ok); Latest(ok); Leaving(ok); Forgotten(ok); Restart(ok);
    }

    static void Names(Action<bool, string> ok)
    {
        ok(Net.Tidy(null) == "Player" && Net.Tidy("  \t\n ") == "Player" && Net.Tidy("a\tb\nc") == "abc" && Net.Tidy(new string('x', 40)).Length == Net.MaxName, "names are made safe");
        using var host = Net.Host("Dev", 0); var at = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        var names = new List<string>(); host.Joined += (id, n) => names.Add(n);
        using var a = Net.Client("Dev"); using var b = Net.Client("Dev"); a.Join(at); Spin(1500, () => a.Connected, host.Poll, a.Poll); b.Join(at); Spin(1500, () => b.Connected, host.Poll, b.Poll);
        ok(names.SequenceEqual(new[] { "Dev 2", "Dev 3" }), "two players can't share a name: " + string.Join(",", names));
        host.Open = false; using var late = Net.Client("Late"); late.Join(at); Spin(1500, () => late.WasFull, host.Poll, late.Poll);
        ok(!late.Connected && late.WasFull && late.Refused.Contains("isn't letting"), "a closed game says why");
        Exception seen = null; host.Error += e => seen = e; int got = 0; host.Got += (id, d) => { got++; if (d[0] == 9) throw new InvalidOperationException("bad message"); };
        a.Send(new byte[] { 9 }, true); a.Send(new byte[] { 1 }, true); Spin(1000, () => got == 2, host.Poll, a.Poll);
        ok(got == 2 && seen != null, "a handler that throws doesn't stall the messages behind it");
    }

    // The game crashed and was reopened before the host noticed: the old seat is given back, under the old name.
    static void Restart(Action<bool, string> ok)
    {
        using var host = Net.Host("Dev", 0); var at = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        var joins = new List<string>(); int left = 0; host.Joined += (id, n) => joins.Add(id + " " + n); host.Left += id => left++;
        using var first = Net.Client("Dev"); first.Join(at); Spin(2000, () => first.Connected, host.Poll, first.Poll);
        Spin(2700, () => false, host.Poll);                          // the first one has stopped answering
        using var second = Net.Client("Dev"); second.Join(at); Spin(2000, () => second.Connected, host.Poll, second.Poll);
        ok(left == 1 && joins.SequenceEqual(new[] { "1 Dev 2", "1 Dev 2" }), "a restarted game takes its old seat back: " + string.Join(", ", joins));
    }

    static void Latest(Action<bool, string> ok)
    {
        using var host = Net.Host("Dev", 0); var at = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        using var wire = new Wire(at); using var c = Net.Client("P");
        var rng = new Random(9); int dropped = 0; bool rough = false;
        wire.Fate = (d, toHost) => { if (!rough) return 0; if (rng.Next(100) < 25) { dropped++; return null; } return rng.Next(120); };
        var seen = new List<int>(); c.Got += (id, d) => { if (d.Length == 2) seen.Add(d[0] | d[1] << 8); };
        c.Join(wire.Address); ok(Spin(2000, () => c.Connected, host.Poll, c.Poll, wire.Pump), "joined through the wire");
        rough = true; int sent = 0;
        Spin(1500, () => sent >= 150, () => { host.SendLatest(0, new[] { (byte)sent, (byte)(sent >> 8) }); sent++; Thread.Sleep(4); }, host.Poll, c.Poll, wire.Pump);
        Spin(300, () => false, host.Poll, c.Poll, wire.Pump);
        ok(dropped > 10 && seen.Count > 10 && seen.Count < 150, $"loss and reorder happened: {seen.Count} of {sent} arrived, {dropped} dropped");
        ok(seen.Zip(seen.Skip(1), (x, y) => y > x).All(v => v), "movement never goes backwards");
    }

    static void Leaving(Action<bool, string> ok)
    {
        var host = Net.Host("Dev", 0); var at = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        using var wire = new Wire(at); using var c = Net.Client("P");
        int byes = 0; int left = -1; bool quiet = true; c.Left += id => left = id;
        // Lose the first goodbye. Byte 4 is the packet kind; 8 is Bye.
        wire.Fate = (d, toHost) => !toHost && d.Length > 4 && d[4] == 8 && byes++ == 0 ? null : (int?)0;
        c.Join(wire.Address); ok(Spin(2000, () => c.Connected, host.Poll, c.Poll, wire.Pump), "joined before host leaves");
        host.Dispose(); quiet = Spin(1000, () => left == 0, c.Poll, wire.Pump);
        ok(quiet && !c.Connected && !c.TimedOut && byes >= 2, "host leaving is noticed at once, even with a lost goodbye");
    }

    static void Forgotten(Action<bool, string> ok)
    {
        var host = Net.Host("Dev", 0); var at = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        using var c = Net.Client("P"); bool left = false; c.Left += id => left = true;
        c.Join(at); ok(Spin(2000, () => c.Connected, host.Poll, c.Poll), "joined before the host forgets");
        // The host comes back on the same address with no memory of this player: its goodbye never got out.
        var link = typeof(Net).GetField("link", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        ((ILink)link.GetValue(host)).Dispose();
        using var again = Net.Host("Dev", at.Port);
        ok(Spin(2500, () => left, again.Poll, c.Poll) && !c.Connected, "a forgotten player is told straight away, not after ten seconds");
    }
}

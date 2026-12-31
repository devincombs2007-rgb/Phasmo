using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Phasmo.Core;

/// <summary>Turning people down, the mic's own level, and two ways a join can leave a ghost of a player behind.</summary>
static class VoiceMixTests
{
    // Two ends of a wire with nothing in between but a list, so a test can hold, lose or replay what was sent.
    sealed class Pipe : ILink
    {
        public readonly IPEndPoint At; public Pipe Other; public bool Deaf; public readonly Queue<byte[]> In = new Queue<byte[]>(); public readonly List<byte[]> Sent = new List<byte[]>();
        public Pipe(int port) => At = new IPEndPoint(IPAddress.Loopback, port);
        public int Port => At.Port;
        public void Send(byte[] d, IPEndPoint to) { Sent.Add(d); if (to.Equals(Other.At) && !Other.Deaf) Other.In.Enqueue(d); }
        public int Receive(byte[] into, out IPEndPoint from) { from = Other.At; if (In.Count == 0) return -1; var d = In.Dequeue(); d.CopyTo(into, 0); return d.Length; }
        public void Dispose() { }
    }

    public static void Run(Action<bool, string> ok)
    {
        Mix(ok); Boost(ok); Joins(ok);
        using var link = new UdpLink(0);
        ok(link.Port > 0 && link.Port < UdpLink.Blocked, "a client's port is one the Xbox will deliver to: " + link.Port);
    }

    static void Mix(Action<bool, string> ok)
    {
        var mix = new VoiceMix();
        ok(mix.Level("Sam") == 1 && mix.Label("Sam") == "Full" && mix.ToText() == "", "everyone starts at full");
        mix.Turn("Sam", 1); ok(mix.Level("Sam") == 0 && mix.Label("Sam") == "Muted" && mix.Level("Jo") == 1, "one press mutes one person");
        mix.Turn("Sam", 1); var quiet = mix.Level("Sam"); mix.Turn("Sam", 1); ok(quiet > 0 && mix.Level("Sam") > quiet && mix.Level("Sam") < 1, "then steps back up");
        mix.Turn("Sam", 1); ok(mix.Level("Sam") == 1 && mix.ToText() == "", "and round to full, which isn't stored");
        mix.Turn("Sam", -1); mix.Turn("Sam", -1); mix.Turn("A = B; C", 1);
        var back = VoiceMix.Parse(mix.ToText());
        ok(back.Label("Sam") == mix.Label("Sam") && back.Label("A = B; C") == "Muted", "saved and loaded by name");
        ok(VoiceMix.Parse(null).ToText() == "" && VoiceMix.Parse("junk\n9\tSam\n-1\tJo\n0\t\n\n0\tAl\n").ToText() == "0\tAl\n", "a damaged save keeps what still makes sense");
        for (int i = 0; i < VoiceMix.Most + 5; i++) mix.Turn("p" + i, 1);
        ok(mix.ToText().Count(c => c == '\n') == VoiceMix.Most && mix.Level("p" + (VoiceMix.Most + 4)) == 0 && mix.Level("Sam") == 1, "the list stays a sensible size, newest kept");
        ok(VoiceMix.Owner(VoiceMix.Borrowed + 2) == 2 && VoiceMix.Owner(3) == 3 && VoiceMix.Owner(249) == 249, "a borrowed voice is still that player's");
    }

    static void Boost(Action<bool, string> ok)
    {
        ok(MicFilter.Boost(.2f, 1) == .2f && MicFilter.Boost(-.1f, 2) == -.2f, "quiet sound is only scaled");
        float last = 0; bool rising = true, inside = true, both = true;
        for (float v = 0; v <= 1; v += .001f) { float x = MicFilter.Boost(v, 4); if (x < last) rising = false; if (x >= 1) inside = false; if (MicFilter.Boost(-v, 4) != -x) both = false; last = x; }
        ok(rising && inside && both && last > .9f, "turned right up it rounds off and never squares: " + last);
    }

    static void Joins(Action<bool, string> ok)
    {
        double now = 0;
        var h = new Pipe(Net.Port); var c = new Pipe(50001); h.Other = c; c.Other = h;
        var host = Net.Host("Dev", h, () => now); int here = 0; host.Joined += (id, n) => here++; host.Left += id => here--;
        var client = Net.Client("P", c, () => now);
        void Spin(int frames) { for (int i = 0; i < frames; i++) { now += .05; host.Poll(); client.Poll(); } }

        // The welcome never arrives and the player presses Cancel: the host must not keep an empty seat for them.
        c.Deaf = true; client.Join(h.At); Spin(30); ok(here == 1 && !client.Connected, "the host has them, they don't know it");
        client.Dispose(); Spin(2); ok(here == 0, "cancelling gives the seat back at once");

        var c2 = new Pipe(50002); h.Other = c2; c2.Other = h; client = Net.Client("P", c2, () => now);
        client.Join(h.At); Spin(10); ok(client.Connected && here == 1, "joined");
        var join = c2.Sent[0]; client.Dispose(); Spin(2); ok(here == 0, "left");
        h.In.Enqueue(join); Spin(2); ok(here == 0, "a join that turns up late doesn't bring them back");
        host.Dispose();
    }
}

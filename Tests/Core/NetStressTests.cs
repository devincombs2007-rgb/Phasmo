using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using Phasmo.Core;

static class NetStressTests
{
    // One loopback endpoint per player keeps the host's peer identities distinct.
    sealed class Relay : IDisposable
    {
        readonly UdpClient udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        readonly PriorityQueue<(long serial, byte[] data, IPEndPoint to), long> queue = new();
        readonly IPEndPoint host;
        readonly Random rng;
        IPEndPoint player;
        long serial, latest;
        public int Drops, Copies, Reorders;
        public IPEndPoint Address => (IPEndPoint)udp.Client.LocalEndPoint;

        public Relay(IPEndPoint host, int seed)
        {
            this.host = host;
            rng = new Random(seed);
        }

        public void Pump(long now)
        {
            while (udp.Available > 0)
            {
                IPEndPoint from = null;
                byte[] data = udp.Receive(ref from);
                bool inbound = from.Equals(host);
                if (!inbound) player = from;
                IPEndPoint dest = inbound ? player : host;
                int roll = rng.Next(100);
                if (roll < 20) { Drops++; continue; }
                if (roll < 25) Copies++;
                long id = ++serial;
                for (int i = 0; i < (roll < 25 ? 2 : 1); i++)
                    queue.Enqueue((id, data, dest), now + rng.Next(251));
            }
            while (queue.TryPeek(out var packet, out long due) && due <= now)
            {
                queue.Dequeue();
                if (packet.serial < latest) Reorders++;
                latest = Math.Max(latest, packet.serial);
                udp.Send(packet.data, packet.data.Length, packet.to);
            }
        }

        public void Noise()
        {
            foreach (var dest in new[] { host, player })
            {
                udp.Send(new byte[] { 1, 2 }, 2, dest);
                udp.Send(new byte[] { 9, 8, 7, 6, 5, 4 }, 6, dest);
            }
        }

        public void Dispose() => udp.Dispose();
    }

    public static void Run(Action<bool, string> ok)
    {
        var clock = Stopwatch.StartNew();
        using var host = Net.Host("Porch", 0);                  // any free port, so two test runs can share a machine
        var address = new IPEndPoint(IPAddress.Loopback, host.ListenPort);
        using var a = new Relay(address, 801);
        using var b = new Relay(address, 802);
        using var c = new Relay(address, 803);
        var links = new[] { a, b, c };
        var clients = new Net[3];
        var joined = new List<int>();
        var left = new List<int>();
        var up = new int[3];
        var down = new int[3];
        var ids = new int[3];
        bool ordered = true, silent = false;
        const int count = 48;
        host.Joined += (id, name) => joined.Add(id);
        host.Left += id => left.Add(id);
        host.Got += (id, bytes) =>
        {
            int i = Array.IndexOf(ids, id);
            if (i < 0 || bytes.Length != 2 || bytes[0] != i || bytes[1] != up[i]) ordered = false;
            if (i >= 0) up[i]++;
        };

        void Join(int i)
        {
            var client = clients[i] = Net.Client("P" + i);
            client.Got += (id, bytes) =>
            {
                if (id != 0 || bytes.Length != 2 || bytes[0] != i || bytes[1] != down[i]) ordered = false;
                down[i]++;
            };
            client.Join(links[i].Address);
        }

        bool Wait(Func<bool> ready, long deadline)
        {
            while (clock.ElapsedMilliseconds < deadline)
            {
                host.Poll();
                for (int i = 0; i < 3; i++)
                {
                    if (i != 1 || !silent) clients[i]?.Poll();
                    links[i].Pump(clock.ElapsedMilliseconds);
                }
                if (ready()) return true;
                Thread.Sleep(2);
            }
            return false;
        }

        void Send(int i, int number)
        {
            var data = new byte[] { (byte)i, (byte)number };
            clients[i].Send(data, true);
            host.Send(data, true, ids[i]);
        }

        bool Complete() => Array.TrueForAll(up, n => n == count) && Array.TrueForAll(down, n => n == count);

        try
        {
            for (int i = 0; i < 3; i++) Join(i);
            bool connected = Wait(() => Array.TrueForAll(clients, x => x.Connected), 4300);
            for (int i = 0; i < 3; i++) ids[i] = clients[i].Me;
            ok(connected && joined.Count == 3 && new HashSet<int>(ids).SetEquals(new[] { 1, 2, 3 }),
                "three independent joins");
            if (!connected) return;
            for (int i = 0; i < 3; i++)
            {
                links[i].Noise();
                for (int j = 0; j < count; j++) Send(i, j);
            }
            bool delivered = Wait(Complete, 6900);
            Wait(() => false, clock.ElapsedMilliseconds + 550);
            ok(delivered && ordered && Complete(), "both directions, once and in order including late copies");
            ok(joined.Count == 3 && left.Count == 0 && Array.TrueForAll(clients, x => x.Connected),
                "short and wrong-header packets did not change connections");
            ok(a.Drops + b.Drops + c.Drops > 0 && a.Copies + b.Copies + c.Copies > 0 &&
                a.Reorders + b.Reorders + c.Reorders > 0, "relay exercised all impairments");
            if (!delivered) return;

            // Run both ten-second timeout possibilities concurrently (Bye can be lost).
            silent = true;
            clients[0].Dispose();
            clients[0] = null;
            bool departed = Wait(() => left.Contains(ids[0]), 18000);
            ok(departed, "first player left or timed out");
            if (!departed) return;
            Wait(() => false, clock.ElapsedMilliseconds + 300);
            up[0] = down[0] = 0;
            Join(0);
            bool back = Wait(() => clients[0].Connected, 18800);
            ok(back && joined.Count == 4, "same relay rejoins");
            if (!back) return;
            ids[0] = clients[0].Me;
            for (int j = 0; j < count; j++) Send(0, j);
            bool done = Wait(() => Complete() && left.Contains(ids[1]), 19400);
            ok(done && left.Count == 2 && !left.Contains(ids[2]), "silent peer timed out, live peer stayed");
            ok(ordered && Complete(), "new sequence starts at zero in both directions");
        }
        finally
        {
            foreach (var client in clients) client?.Dispose();
        }
    }
}

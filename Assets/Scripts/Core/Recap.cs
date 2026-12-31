using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Phasmo.Core
{
    /// <summary>What went into the night's story. Sent over the network by number: only ever add to the end.</summary>
    public enum RecapKind : byte { Hunt, HuntOver, Death, Sign, Photo, Keepsake, Hid, PowerCut }

    public struct RecapEvent { public float Time; public RecapKind Kind; public byte Player, Detail; }

    /// <summary>
    /// The story of one night. The host records as it happens, into arrays made up front, and sends the whole thing to the
    /// crew at the end as bytes.
    /// </summary>
    public sealed class Recap
    {
        public const int Capacity = 96, Seats = 4;
        /// <summary>Nobody in particular.</summary>
        public const byte Nobody = 255;
        const float Near = 3;

        readonly RecapEvent[] events = new RecapEvent[Capacity];
        public int Count { get; private set; }
        readonly float[] ran = new float[Seats], close = new float[Seats];
        readonly float[] closest = { 99, 99, 99, 99 };
        readonly bool[] seated = new bool[Seats], dead = new bool[Seats];
        float[] diedAt = new float[Seats];

        public RecapEvent this[int i] => events[i];

        public void Add(float time, RecapKind kind, int player = Nobody, int detail = 0)
        {
            if (!(time >= 0)) time = 0;
            byte who = player >= 0 && player < Seats ? (byte)player : Nobody;
            if (kind == RecapKind.Death && who != Nobody) { if (dead[who]) return; dead[who] = seated[who] = true; diedAt[who] = time; }
            // Only the first of each sign is news.
            if (kind == RecapKind.Sign) for (int i = 0; i < Count; i++) if (events[i].Kind == kind && events[i].Detail == (byte)detail) return;
            if (Count == Capacity && !MakeRoom(kind)) return;
            events[Count++] = new RecapEvent { Time = time, Kind = kind, Player = who, Detail = (byte)detail };
        }
        static int Weight(RecapKind k) => k == RecapKind.Death ? 4 : k == RecapKind.Sign || k == RecapKind.Keepsake ? 3 : k == RecapKind.Hunt ? 2 : k == RecapKind.HuntOver || k == RecapKind.PowerCut ? 1 : 0;
        /// <summary>A full book drops its oldest smallest entry for anything that matters as much.</summary>
        bool MakeRoom(RecapKind incoming)
        {
            int victim = 0;
            for (int i = 1; i < Count; i++) if (Weight(events[i].Kind) < Weight(events[victim].Kind)) victim = i;
            if (Weight(events[victim].Kind) > Weight(incoming)) return false;
            Array.Copy(events, victim + 1, events, victim, Count - victim - 1); Count--; return true;
        }

        /// <summary>Host, every frame, for each player: how near it is to them and whether they're running.</summary>
        public void Sample(int player, float dt, float distance, bool running, bool alive)
        {
            if ((uint)player >= Seats || !(dt > 0)) return;
            seated[player] = true;
            if (!alive) return;
            if (running) ran[player] += dt;
            if (distance >= 0) { closest[player] = Math.Min(closest[player], distance); if (distance < Near) close[player] += dt; }
        }

        public static string Clock(float seconds) { int s = (int)Math.Max(0, Math.Min(seconds, 359999)); return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

        /// <summary>The night in order, one line each.</summary>
        public List<string> Lines(Func<int, string> name)
        {
            var lines = new List<string>(Count);
            for (int i = 0; i < Count; i++)
            {
                var e = events[i]; string who = e.Player == Nobody ? "Someone" : name(e.Player);
                string said = e.Kind switch
                {
                    RecapKind.Hunt => "It started hunting",
                    RecapKind.HuntOver => "The hunt ended",
                    RecapKind.Death => who + " died",
                    RecapKind.Sign => e.Detail < GhostBook.EvidenceNames.Length ? GhostBook.EvidenceNames[e.Detail] + " showed itself" : "Something showed itself",
                    RecapKind.Photo => who + " got a picture: " + PhotoBook.Title((Subject)e.Detail).ToLowerInvariant(),
                    RecapKind.Keepsake => who + " used the " + (Cursed.Rule((CursedItem)e.Detail)?.Name.ToLowerInvariant() ?? "keepsake"),
                    RecapKind.Hid => who + " hid",
                    RecapKind.PowerCut => "The power went out",
                    _ => ""
                };
                if (said.Length > 0) lines.Add(Clock(e.Time) + "   " + said);
            }
            return lines;
        }

        /// <summary>One honour per line: what it's for, who won it and why.</summary>
        public List<(string Title, int Player, string Why)> Awards()
        {
            var list = new List<(string, int, string)>();
            var crew = Enumerable.Range(0, Seats).Where(i => seated[i]).ToList();
            if (crew.Count == 0) return list;
            int near = crew.OrderBy(i => closest[i]).First();
            if (closest[near] < 8) list.Add(("Closest call", near, closest[near].ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " m from it"));
            int brave = crew.OrderByDescending(i => close[i]).First();
            if (close[brave] >= 3) list.Add(("Kept it company", brave, (int)close[brave] + " seconds within reach"));
            int runner = crew.OrderByDescending(i => ran[i]).First();
            if (ran[runner] >= 3) list.Add(("Ran the most", runner, (int)ran[runner] + " seconds flat out"));
            if (crew.Count > 1)
            {
                var alive = crew.Where(i => !dead[i]).ToList();
                if (alive.Count == 1) list.Add(("Last one standing", alive[0], "the only one to walk out"));
                else if (alive.Count == 0) { int last = crew.OrderByDescending(i => diedAt[i]).First(); list.Add(("Last one standing", last, "until " + Clock(diedAt[last]))); }
            }
            Most(RecapKind.Photo, "Shutterbug", " pictures");
            Most(RecapKind.Hid, "Closet expert", " times hidden");
            return list;

            void Most(RecapKind kind, string title, string unit)
            {
                var count = new int[Seats];
                for (int i = 0; i < Count; i++) if (events[i].Kind == kind && events[i].Player < Seats) count[events[i].Player]++;
                int best = 0; for (int i = 1; i < Seats; i++) if (count[i] > count[best]) best = i;
                if (count[best] >= 2) list.Add((title, best, count[best] + unit));
            }
        }

        // ---------- over the wire ----------
        public byte[] Pack()
        {
            using (var s = new MemoryStream())
            using (var w = new BinaryWriter(s))
            {
                w.Write((byte)1); w.Write((byte)Count);
                for (int i = 0; i < Count; i++) { var e = events[i]; w.Write(e.Time); w.Write((byte)e.Kind); w.Write(e.Player); w.Write(e.Detail); }
                for (int i = 0; i < Seats; i++) { w.Write((byte)((seated[i] ? 1 : 0) | (dead[i] ? 2 : 0))); w.Write(ran[i]); w.Write(close[i]); w.Write(closest[i]); w.Write(diedAt[i]); }
                w.Flush(); return s.ToArray();
            }
        }
        const int Head = 2, PerEvent = 7, PerSeat = 17;
        /// <summary>Bad bytes give an empty story, never an error.</summary>
        public static Recap Unpack(byte[] d)
        {
            var recap = new Recap();
            if (d == null || d.Length < Head || d[0] != 1 || d[1] > Capacity || d.Length != Head + d[1] * PerEvent + Seats * PerSeat) return recap;
            var r = new BinaryReader(new MemoryStream(d, Head, d.Length - Head));
            static float Sane(float v) => v >= 0 && v < 1e7f ? v : 0;
            for (int i = 0; i < d[1]; i++)
            {
                var e = new RecapEvent { Time = Sane(r.ReadSingle()), Kind = (RecapKind)r.ReadByte(), Player = r.ReadByte(), Detail = r.ReadByte() };
                if (e.Kind > RecapKind.PowerCut || e.Player >= Seats && e.Player != Nobody) continue;
                recap.events[recap.Count++] = e;
            }
            for (int i = 0; i < Seats; i++)
            {
                byte f = r.ReadByte(); recap.seated[i] = (f & 1) != 0; recap.dead[i] = (f & 2) != 0;
                recap.ran[i] = Sane(r.ReadSingle()); recap.close[i] = Sane(r.ReadSingle()); recap.closest[i] = Sane(r.ReadSingle()); recap.diedAt[i] = Sane(r.ReadSingle());
            }
            return recap;
        }
        public string ToText() => Convert.ToBase64String(Pack());
        public static Recap FromText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length > 2000) return new Recap();
            try { return Unpack(Convert.FromBase64String(text)); } catch (FormatException) { return new Recap(); }
        }
    }
}

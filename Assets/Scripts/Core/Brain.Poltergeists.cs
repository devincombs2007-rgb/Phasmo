using System;
using System.Collections.Generic;
using System.Linq;

namespace Phasmo.Core
{
    /// <summary>The habits of the ones that move things, and of the one that sits on you.</summary>
    public partial class GhostBrain
    {
        /// <summary>Furniture that can be found turned round. Each stands on the same patch of floor either way, so nobody's path changes.</summary>
        public static readonly string[] Turnable = { "chair", "armchair", "sofa", "bed", "tv", "dresser", "nightstand", "coffee_table", "crib", "toy_chest", "dollhouse", "coat_rack", "spinwheel", "ironbed", "bench", "gurney", "filing", "desk", "medcab", "screenfold", "covered" };
        /// <summary>Which pieces of the house's furniture are the wrong way round just now.</summary>
        public readonly HashSet<int> Shifted = new HashSet<int>();
        /// <summary>How long the ghost needs to spend itself after a fit of throwing before it can hunt.</summary>
        public const float FitRest = 25;
        /// <summary>How long without moving before the Night Hag has you.</summary>
        public const float SitAfter = 3;
        readonly Dictionary<int, (P at, float since)> rest = new Dictionary<int, (P, float)>();

        /// <summary>Three things in a second and a half, and then it has nothing left for a while.</summary>
        void Fit()
        {
            Disturb(Pos); Emit(Act.Throw, Pos, "gear"); Soon(.6f, Act.Throw, Pos); Soon(1.4f, Act.Throw, Pos, "gear"); cooldown = Math.Max(cooldown, FitRest);
        }

        /// <summary>Something you left lying goes to a room with nobody in it. The host picks what.</summary>
        bool CarryOff(Senses s)
        {
            var empty = house.rooms.Where(r => r.name != "Hallway" && !r.passage && !house.Passage(r) && !s.Living.Any(q => r.Has(q.At.x, q.At.z))).ToList(); if (empty.Count == 0) return false;
            var to = InRoom(empty[rng.Next(empty.Count)]); if (s.Living.Any(q => P.Dist(q.At, to) < 4)) return false;
            Disturb(Pos); Emit(Act.Carry, to); return true;
        }

        /// <summary>Furniture turns round, but never while anybody is there to see it.</summary>
        bool Rearrange(Senses s)
        {
            var free = new List<(int i, Room r)>();
            for (int i = 0; i < house.furniture.Length; i++)
            {
                var f = house.furniture[i]; if (f.hide || Array.IndexOf(Turnable, f.kind) < 0) continue;
                var at = new P(f.x, f.z); var r = house.RoomAt(f.x, f.z); if (r == null || Watched(s, at, r)) continue;
                free.Add((i, r));
            }
            if (free.Count == 0) return false;
            var here = house.RoomAt(Pos.x, Pos.z); var room = free.Any(f => f.r == here) ? here : free[rng.Next(free.Count)].r;
            foreach (var (i, _) in free.Where(f => f.r == room).OrderBy(_ => rng.Next()).Take(3).ToList())
            {
                if (!Shifted.Remove(i)) Shifted.Add(i);
                Emit(Act.Rearrange, new P(house.furniture[i].x, house.furniture[i].z), i + ":" + (Shifted.Contains(i) ? 1 : 0));
            }
            Disturb(new P(room.CX, room.CZ)); return true;
        }
        bool Watched(Senses s, P at, Room r) => s.Living.Any(q => r.Has(q.At.x, q.At.z) || P.Dist(q.At, at) < 5 || P.Dist(q.At, at) < 14 && Nav.Sees(q.At, at, s.Closed));

        /// <summary>Has this one stood in the same spot long enough?</summary>
        bool Still(Soul q)
        {
            if (!rest.TryGetValue(q.Id, out var was) || P.Dist(was.at, q.At) > .35f) { rest[q.Id] = (q.At, Clock); return false; }
            return Clock - was.since > SitAfter;
        }
        /// <summary>A breath at the ear of whoever is standing still in the dark.</summary>
        bool Sit(Senses s)
        {
            var t = s.Living.Where(q => q.Inside && !q.RoomLit && Still(q)).OrderBy(q => q.Sanity).FirstOrDefault(); if (t == null) return false;
            Emit(Act.Ear, t.At, null, false, t.Id); return true;
        }
    }
}

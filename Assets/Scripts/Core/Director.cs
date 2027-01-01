using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>The haunting comes in waves: a long quiet, small things closing in, one payoff, quiet again.</summary>
    public enum Beat { Quiet, Build, Payoff }

    public partial class GhostBrain
    {
        public Beat Pacing { get; private set; }
        /// <summary>Which apparition is on stage: stand, cross, rush, crawl, behind or doorway.</summary>
        public string Apparition { get; private set; }
        float beatT, nextAct, watchedFor; int shownTo = -1; P backTo;
        readonly List<string> recentBig = new List<string>(); readonly List<(float at, Happening e)> later = new List<(float, Happening)>();

        void StartPacing() { Pacing = Beat.Quiet; beatT = Rnd(20, 34); nextAct = Rnd(10, 16); }
        void Soon(float delay, Act a, P at, string word = null, int target = -1, bool clue = false, int voice = -1) => later.Add((Clock + delay, new Happening { Act = a, At = at, Word = word, Target = target, Clue = clue, Voice = voice }));
        void Later(float dt)
        {
            for (int i = 0; i < later.Count; i++) if (Clock >= later[i].at)
            {
                var e = later[i].e; later.RemoveAt(i--);
                if (e.Act == Act.Speak) { Disturb(Pos); e.At = Pos; }   // the reading spikes as it speaks, not as you ask
                Events.Add(e);
            }
        }

        void Pace(float dt, Senses s, float team)
        {
            float heat = Math.Max(.4f, Type.Activity * Stir * (1 + Anger / 80) * (1.4f - team / 200)), rush = (float)Math.Sqrt(heat) * (1 + .2f * Escalation(team));
            beatT -= dt; nextAct -= dt;
            if (beatT <= 0)
            {
                if (Pacing == Beat.Quiet) { Pacing = Beat.Build; beatT = Rnd(26, 44) / rush; nextAct = Rnd(1, 4); }
                else if (Pacing == Beat.Build) { Pacing = Beat.Payoff; beatT = Rnd(5, 8); Payoff(s, team); }
                else { Pacing = Beat.Quiet; beatT = Rnd(28, 50) / rush; nextAct = Rnd(12, 20); }
            }
            if (nextAct > 0 || Pacing == Beat.Payoff || Mood != Mood.Haunting) return;
            if (Pacing == Beat.Quiet) { nextAct = Rnd(12, 24) / heat; Interact(s); return; }
            nextAct = Rnd(6, 12) / heat; var t = Victim(s);
            if (t != null && Clock > Rules.Grace * .4f && Chance(16)) { Emit(Act.Approach, t.At, null, false, t.Id); return; }
            Interact(s);
        }

        /// <summary>It likes the frightened and the ones who wandered off.</summary>
        Soul Victim(Senses s)
        {
            var l = s.Living.Where(q => q.Inside).ToList(); if (l.Count == 0) return null;
            var w = l.Select(q => 20 + (100 - q.Sanity) + Math.Min(8, Alone(s, q)) * 6).ToList(); double roll = rng.NextDouble() * w.Sum();
            for (int i = 0; i < l.Count; i++) { roll -= w[i]; if (roll <= 0) return l[i]; }
            return l[l.Count - 1];
        }

        void Payoff(Senses s, float team)
        {
            var t = Victim(s); if (t == null || Clock < Rules.Grace * .5f) return;
            float show = Is("Visitor") ? 1.6f : 1; bool lit = s.PowerOn && s.Lit != null && house.rooms.Any(s.Lit);
            var can = new List<(string k, float w)> { ("stand", 3 * show), ("cross", 2.5f * show), ("approach", 2), ("doorway", 1.6f * show), ("slam", Is("Mourner") || Is("Crooked Man") ? .5f : 1.4f), ("creep", 1.5f), ("overhead", 1.5f) };
            if (t.Sanity < 85) can.Add(("behind", 2 * show));
            if (t.Sanity < 68) can.Add(("rush", 1.6f * show));
            if (t.Sanity < 60) can.Add(("crawl", 1.4f * show));
            if (lit) { can.Add(("bulb", 1)); if (team < 80) can.Add(("blackout", Is("Coal Man") ? 3 : 1.3f)); }
            // Early on it only hints. The charges and the dark come once the job has turned against you.
            if (Clock < Rules.Grace + 75 && Escalation(team) < .35f) can.RemoveAll(c => c.k == "rush" || c.k == "crawl" || c.k == "blackout");
            can.RemoveAll(c => recentBig.Contains(c.k));
            // Try them in a random weighted order until one fits where the player is standing.
            while (can.Count > 0)
            {
                double roll = rng.NextDouble() * can.Sum(c => c.w); int i = 0; while (i < can.Count - 1 && (roll -= can[i].w) > 0) i++;
                var k = can[i].k; can.RemoveAt(i); if (!Holds(k, t) && !Stage(k, t, s)) continue;
                recentBig.Add(k); if (recentBig.Count > 2) recentBig.RemoveAt(0); return;
            }
        }

        /// <summary>Puts one set piece on. False if there is no room for it.</summary>
        bool Stage(string what, Soul t, Senses s)
        {
            switch (what)
            {
                case "stand": { if (!InView(s, t, 3.5f, 8, 40, out var p)) return false; Manifest("stand", p, t, Rnd(2.4f, 4)); return true; }
                case "behind": { if (!InView(s, t, 1, 1.7f, 35, out var p, 180)) return false; Manifest("behind", p, t, 9); return true; }
                case "rush": { if (!InView(s, t, 4.5f, 8, 35, out var p)) return false; Manifest("rush", p, t, 2.5f); return true; }
                case "crawl": { if (!InView(s, t, 3, 5.5f, 45, out var p)) return false; Manifest("crawl", p, t, 3.5f); return true; }
                case "cross":
                {
                    for (int i = 0; i < 12; i++)
                    {
                        if (!InView(s, t, 3, 7, 30, out var mid)) continue; double a = (t.Yaw + 90) * Math.PI / 180; float dx = (float)Math.Sin(a) * 1.6f, dz = (float)Math.Cos(a) * 1.6f;
                        P from = new P(mid.x - dx, mid.z - dz), to = new P(mid.x + dx, mid.z + dz); if (Chance(50)) (from, to) = (to, from);
                        if (!Nav.Walkable(from) || !Nav.Walkable(to) || !Nav.Sees(from, to, s.Closed)) continue;
                        Manifest("cross", from, t, 2.2f); Go(to); Face(to); return true;
                    }
                    return false;
                }
                case "doorway":
                {
                    foreach (var d in NearDoors(t.At, 7))
                    {
                        var p = new P(d.x, d.z); if (P.Dist(p, t.At) < 2.5f || s.Closed != null && s.Closed(d) || !Nav.Walkable(p) || !Nav.Sees(t.At, p, s.Closed)) continue;
                        Manifest("doorway", p, t, 2.6f); Soon(2.2f, Act.DoorShut, p, d.name); return true;
                    }
                    return false;
                }
                case "overhead": return Overhead(t);
                case "approach": Emit(Act.Approach, t.At, null, false, t.Id); return true;
                case "slam": if (!house.doors.Any(d => !d.arch && d.b != "Outside" && (s.Closed == null || !s.Closed(d)))) return false; Disturb(Pos); Emit(Act.SlamAll, Pos); return true;
                case "creep":
                {
                    var d = NearDoors(t.At, 6).FirstOrDefault(q => s.Closed != null && s.Closed(q)); if (d == null) return false;
                    var p = new P(d.x, d.z); Disturb(p); Emit(Act.DoorCreep, p, d.name, false, t.Id); if (Has(Evidence.Handprints) && Chance(60)) Emit(Act.Handprint, p, d.name, true); return true;
                }
                case "bulb": { var r = house.RoomAt(t.At.x, t.At.z); if (r == null || s.Lit == null || !s.Lit(r)) return false; Emit(Act.BulbPop, LampOf(r)); return true; }
                case "blackout":
                {
                    var lit = house.rooms.Where(r => s.Lit != null && s.Lit(r)).Select(LampOf).OrderByDescending(p => P.Dist(p, t.At)).ToList(); if (lit.Count == 0) return false;
                    for (int i = 0; i < lit.Count; i++) Soon(i * .8f, Act.LightOut, lit[i]);
                    Soon(lit.Count * .8f + 2.2f, Act.Approach, t.At, "close", t.Id); return true;
                }
            }
            return false;
        }
        P LampOf(Room r) { foreach (var l in house.lights) if (l.room == r.name) return new P(l.x, l.z); return new P(r.CX, r.CZ); }
        IEnumerable<DoorDef> NearDoors(P at, float range) => house.doors.Where(d => !d.arch && d.b != "Outside" && P.Dist(at, new P(d.x, d.z)) < range).OrderBy(d => P.Dist(at, new P(d.x, d.z)));

        /// <summary>A spot the player has a clear line to, roughly the way they face (plus a turn).</summary>
        bool InView(Senses s, Soul t, float min, float max, float cone, out P p, float turn = 0)
        {
            for (int i = 0; i < 24; i++)
            {
                double a = (t.Yaw + turn + Rnd(-cone, cone)) * Math.PI / 180; float d = Rnd(min, max); p = new P(t.At.x + (float)Math.Sin(a) * d, t.At.z + (float)Math.Cos(a) * d);
                if (house.RoomAt(p.x, p.z) != null && Nav.Walkable(p) && Nav.Sees(t.At, p, s.Closed)) return true;
            }
            p = default; return false;
        }

        void Show() { Manifest("stand", Pos, null, Rnd(2.5f, 4.5f)); }
        void Manifest(string kind, P at, Soul t, float time)
        {
            held = null; backTo = Pos; Pos = at; Mood = Mood.Showing; modeTime = time; Apparition = kind; shownTo = t == null ? -1 : t.Id; watchedFor = 0; repath = 0; path.Clear(); step = 0; if (t != null) Face(t.At);
            Emit(Act.Show, at, kind, false, shownTo);
        }
        void Showing(float dt, Senses s)
        {
            modeTime -= dt; var t = s.Living.FirstOrDefault(q => q.Id == shownTo) ?? Closest(s, Pos);
            if (t != null)
                switch (Apparition)
                {
                    case "cross": Follow(dt, 2.6f); if (step >= path.Count) modeTime = 0; break;
                    case "rush": if (P.Dist(Pos, t.At) < .9f) modeTime = 0; else Run(t.At, 5.2f, dt); break;
                    case "crawl": if (P.Dist(Pos, t.At) < 1.1f) modeTime = 0; else Run(t.At, 1.3f, dt); break;
                    case "behind":   // it waits for you to turn round
                        Face(t.At); double a = Math.Atan2(Pos.x - t.At.x, Pos.z - t.At.z) * 180 / Math.PI, off = Math.Abs(((a - t.Yaw) % 360 + 540) % 360 - 180);
                        if (off < 50) watchedFor += dt; if (watchedFor > .45f) modeTime = Math.Min(modeTime, 0); break;
                    default: Face(t.At); break;
                }
            if (modeTime > 0) return;
            Emit(Act.Vanish, Pos, Apparition, false, shownTo); Pos = backTo; path.Clear(); step = 0; Mood = Mood.Haunting; Apparition = null; nextAct = Math.Max(nextAct, Rnd(8, 16));
        }
        /// <summary>Straight at you, round the furniture.</summary>
        void Run(P to, float speed, float dt) { if (step >= path.Count || (repath -= dt) <= 0) { repath = .3f; Go(to); } Follow(dt, speed); }

        /// <summary>What you say to it changes what happens next.</summary>
        void Answer(Heard h, Soul me, Senses s)
        {
            if (h.Intent == Intent.Taunt) { if (Pacing != Beat.Payoff) { Pacing = Beat.Build; beatT = Math.Min(beatT, Rnd(3, 8)); } if (Chance(45)) { Disturb(Pos); Emit(Act.SlamAll, Pos); } }
            else if (h.Intent == Intent.Kind) { Pacing = Beat.Quiet; beatT = Math.Max(beatT, 45); nextAct = Math.Max(nextAct, 20); cooldown = Math.Max(cooldown, 20); }
            else if (h.Intent == Intent.Scared && Chance(40)) { beatT = Math.Min(beatT, 10); Emit(Act.Whisper, me.At); }
            else if (h.Named && Is("Mourner")) Emit(Act.SlamAll, Pos);
            else if (Is("Listener") && h.Intent != Intent.Knock && Chance(35)) Soon(1.4f, Act.Rap, Pos);   // it answers your voice
        }
    }
}

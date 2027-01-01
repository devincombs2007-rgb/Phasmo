using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    // Sent over the network by number: only ever add to the end of these.
    public enum RitePhase { Quiet, Stirring, Boiling, Rupture, Crawling, Loose, Bound, Banishing, Closed }
    public enum RiteCause { Ritual, Board }
    public enum RiteEnd { None, Quenched, Banished, Sated, Tired }
    public enum DemonState { Rising, Walking, Chasing, Listening, Smashing, Checking, Ripping, Feeding, Staggered, Held, Returning, Gone }
    public enum DemonAct { Emerged, Roar, Smash, Check, Rip, Kill, Stagger, Recoil, Held, Broke, CrossBurns, Banished, Leaving, Sniff }
    public struct DemonEvent { public DemonAct Act; public P At; public int Target; public string Word; }

    /// <summary>
    /// The night's demon from the first warning to the circle closing over it. Nothing here happens by itself: somebody has
    /// to call it, through the ritual or the spirit board. The host runs the clock and everyone else is told the phase.
    /// It comes at most once a job.
    /// </summary>
    public class Rite
    {
        public const string Name = "Ashmaw";
        public const float StirTime = 18, BoilTime = 20, RuptureTime = 5, CrawlTime = 13, DragTime = 6, Lasts = 180, DoorShutFor = 45;
        public const float CircleRadius = 1.75f, HoleRadius = 1.2f, GapOut = 1.62f;

        public RitePhase Phase; public RiteCause Cause; public RiteEnd End; public float T, LooseFor;

        /// <summary>The signs are showing and there is still time to stop it.</summary>
        public bool Warning => Phase == RitePhase.Stirring || Phase == RitePhase.Boiling;
        /// <summary>It is out of the circle and in the house.</summary>
        public bool Abroad => Phase == RitePhase.Loose || Phase == RitePhase.Bound;
        /// <summary>Anything from the first sign to the portal shutting. The haunting ghost keeps out of the way.</summary>
        public bool Active => Phase != RitePhase.Quiet && Phase != RitePhase.Closed;

        public bool Begin(RiteCause cause) { if (Phase != RitePhase.Quiet) return false; Cause = cause; End = RiteEnd.None; Go(RitePhase.Stirring); return true; }
        /// <summary>Holy water on the chalk before it breaks through. It can be called again.</summary>
        public bool Quench() { if (!Warning) return false; End = RiteEnd.Quenched; Go(RitePhase.Quiet); return true; }
        public void Bind() { if (Phase == RitePhase.Loose) Go(RitePhase.Bound); }
        public void Break() { if (Phase == RitePhase.Bound) Go(RitePhase.Loose); }
        /// <summary>Back down the hole, whether it was sent or it had enough.</summary>
        public void Drag(RiteEnd why) { if (!Abroad) return; End = why; Go(RitePhase.Banishing); }
        public void Go(RitePhase p) { Phase = p; T = 0; }

        /// <summary>Runs the timed phases. True when the phase changed.</summary>
        public bool Tick(float dt)
        {
            T += dt; if (Abroad) LooseFor += dt;
            float lasts = Length(Phase); if (lasts <= 0 || T < lasts) return false;
            Go(Phase + 1); return true;
        }
        public static float Length(RitePhase p) => p switch { RitePhase.Stirring => StirTime, RitePhase.Boiling => BoilTime, RitePhase.Rupture => RuptureTime, RitePhase.Crawling => CrawlTime, RitePhase.Banishing => DragTime, _ => 0 };

        static float Part(float t, float of) => Math.Max(0, Math.Min(1, t / of));
        /// <summary>How hot it has become, 0 to 1. The first sign a thermometer gets.</summary>
        public static float Heat(RitePhase p, float t) => p switch
        {
            RitePhase.Stirring => .08f + .37f * Part(t, StirTime), RitePhase.Boiling => .45f + .4f * Part(t, BoilTime), RitePhase.Rupture => .85f + .15f * Part(t, RuptureTime),
            RitePhase.Crawling => 1, RitePhase.Loose => 1, RitePhase.Bound => 1, RitePhase.Banishing => 1 - .4f * Part(t, DragTime), RitePhase.Closed => .6f * (1 - Part(t, 45)), _ => 0
        };
        /// <summary>Degrees C added at this distance from the circle. Upstairs or outside counts as further away.</summary>
        public static float Degrees(float heat, float distance) => heat <= 0 ? 0 : heat * (12 + 40 * (float)Math.Exp(-distance / 4));
        /// <summary>How far the hole has torn open, 0 to 1.</summary>
        public static float Openness(RitePhase p, float t)
        {
            if (p == RitePhase.Rupture) { float u = Part(t, RuptureTime * .8f); return u * u * (3 - 2 * u); }
            if (p == RitePhase.Closed) return 1 - Part(t, 2);
            return p == RitePhase.Crawling || p == RitePhase.Loose || p == RitePhase.Bound || p == RitePhase.Banishing ? 1 : 0;
        }

        /// <summary>The break left in the chalk, toward the stairs: kneel here to close the circle.</summary>
        public static P Gap(House h) => new P(h.ritualX, h.ritualZ - GapOut);
    }

    /// <summary>
    /// Ashmaw in the house. Deadlier than a ghost, but it can be lived through: it is slower than a running player, a closed
    /// door costs it a moment, and somebody hidden who makes no sound is usually left alone. Holy water staggers it and
    /// leaves it weak, the iron cross then holds it, and while it is held near its circle someone closes the chalk.
    /// </summary>
    public class DemonBrain
    {
        public const float Walk = 1.7f, Chase = 2.85f, RiseTime = 2.5f, WeakFor = 20, StaggerFor = 2.5f, CrossTime = 12, CloseTime = 4, KillReach = .9f,
            SplashReach = 5, CrossReach = 6, CircleReach = 5.5f, RecoilReach = 3.2f, RecoilStop = 2.1f, Linger = 2, LingerAlone = 14, Whisper = .12f, Talk = .22f, SmashTime = 1.3f;

        readonly House house; readonly Random rng; public readonly NavGrid Nav; readonly HideSpot[] spots; readonly float scale;
        public P Pos; public float Yaw, Moving, Weak, Closed, Enraged; public int Kills, Limit, Holder = -1, Chasing = -1; public DemonState State = DemonState.Rising;
        public readonly List<DemonEvent> Events = new List<DemonEvent>();
        List<P> path = new List<P>(); int step, checking = -1, watched = -1; float stateT = RiseTime, repath, lostFor = 9, roarT, huntT, loose, sniffT = 5; P lastSeen; bool checkStarted, lingered;
        DoorDef smashing; DemonState resume;
        readonly Queue<int> toCheck = new Queue<int>(); readonly Dictionary<int, float> iron = new Dictionary<int, float>(), seenAt = new Dictionary<int, float>(); readonly HashSet<int> wasHidden = new HashSet<int>(), burnt = new HashSet<int>(); readonly Dictionary<DoorDef, float> smashed = new Dictionary<DoorDef, float>(); float clock;

        public DemonBrain(House h, int seed, int players, float speedScale = 1)
        {
            house = h; rng = new Random(seed ^ 0x6A5); Nav = new NavGrid(h); Nav.Block(new P(h.ritualX, h.ritualZ), Rite.HoleRadius + .1f);
            spots = GhostBrain.HideSpots(h); Limit = players <= 2 ? 1 : 2; scale = speedScale;
            Pos = Nav.Nearest(Rite.Gap(h)); Yaw = 180; lastSeen = Pos;
        }

        float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Chance(int percent) => rng.Next(100) < percent;
        void Emit(DemonAct a, int target = -1, string word = null, P? at = null) => Events.Add(new DemonEvent { Act = a, At = at ?? Pos, Target = target, Word = word });
        /// <summary>How hot someone's iron cross has become, 0 cold to 1 too hot to hold.</summary>
        public float IronHeat(int id) => iron.TryGetValue(id, out var h) ? Math.Min(1, h / CrossTime) : 0;
        int SpotOf(Soul q) { if (!q.Hidden) return -1; foreach (var h in spots) if (P.Dist(q.At, h.At) < .7f) return h.Index; return -1; }
        Soul Who(Senses s, int id) => s.Living.FirstOrDefault(q => q.Id == id);
        static float Bearing(P from, P to) => (float)(Math.Atan2(to.x - from.x, to.z - from.z) * 180 / Math.PI);
        static bool Facing(Soul q, P to, float within) { float a = Bearing(q.At, to) - q.Yaw; while (a > 180) a -= 360; while (a < -180) a += 360; return Math.Abs(a) < within; }
        bool Sees(P a, P b, Senses s) => Nav.Sees(a, b, s.Closed);

        /// <summary>Close enough to the hole that closing the circle will take it back down.</summary>
        public bool NearCircle => P.Dist(Pos, new P(house.ritualX, house.ritualZ)) < CircleReach;
        /// <summary>A flask of holy water thrown from where this player stands, the way they face.</summary>
        public bool Splash(Soul from, Senses s)
        {
            if (from == null || State == DemonState.Gone || State == DemonState.Returning) return false;
            float d = P.Dist(from.At, Pos); if (d > SplashReach || d > 1.2f && !Facing(from, Pos, 35) || !Sees(from.At, Pos, s)) return false;
            Weak = WeakFor; Enraged = 0; if (State != DemonState.Held) { State = DemonState.Staggered; stateT = StaggerFor; } path.Clear(); step = 0; checking = watched = -1; toCheck.Clear();
            Emit(DemonAct.Stagger, from.Id); return true;
        }

        /// <summary>
        /// One frame. warding: who is holding a cross up. closing: who is kneeling at the gap in the chalk.
        /// looseFor: how long it has been out. Returns how it ended this frame, if it did.
        /// </summary>
        public RiteEnd Tick(float dt, Senses s, ICollection<int> warding, ICollection<int> closing, float looseFor)
        {
            clock += dt; Moving = 0; Weak = State == DemonState.Held ? Weak : Math.Max(0, Weak - dt); Enraged -= dt; roarT -= dt; stateT -= dt; repath -= dt;
            if (State == DemonState.Gone) return RiteEnd.None;
            foreach (var q in s.Souls) if (warding == null || !warding.Contains(q.Id) || !q.Alive || burnt.Contains(q.Id)) { if (iron.TryGetValue(q.Id, out var h)) { iron[q.Id] = Math.Max(0, h - dt * .5f); if (iron[q.Id] < CrossTime * .35f) burnt.Remove(q.Id); } }
            var holding = s.Living.Where(q => warding != null && warding.Contains(q.Id) && !burnt.Contains(q.Id)).ToList();

            if (State == DemonState.Held) return Held(dt, s, holding, closing);
            Closed = Math.Max(0, Closed - dt);
            if (State == DemonState.Rising) { var n = Nearest(s); if (n != null) Face(n.At); if (stateT <= 0) { State = DemonState.Walking; Emit(DemonAct.Roar); roarT = 8; } return RiteEnd.None; }
            if (State == DemonState.Returning) return Returning(dt, s);
            if (looseFor >= Rite.Lasts || Kills >= Limit && State != DemonState.Feeding) { State = DemonState.Returning; stateT = 25; path.Clear(); step = 0; repath = 0; Chasing = -1; Emit(DemonAct.Leaving, -1, Kills >= Limit ? "sated" : "tired"); return RiteEnd.None; }

            // The cross. Weak, it is caught; whole, it only cannot bear to come close.
            if (Weak > 0) foreach (var q in holding)
                if (P.Dist(q.At, Pos) < CrossReach && Facing(q, Pos, 35) && Sees(q.At, Pos, s)) { State = DemonState.Held; Holder = q.Id; loose = 0; Closed = 0; Chasing = -1; Face(q.At); path.Clear(); step = 0; Emit(DemonAct.Held, q.Id); return RiteEnd.None; }
            if (State == DemonState.Staggered) { if (stateT <= 0) { State = DemonState.Walking; repath = 0; } return RiteEnd.None; }
            if (State == DemonState.Feeding) { if (stateT <= 0) { State = DemonState.Walking; repath = 0; huntT = 0; } return RiteEnd.None; }

            var prey = Perceive(s, out bool view, out bool heard);
            WatchHiding(s);
            if (prey != null)
            {
                if (roarT <= 0 && lostFor > 6) { Emit(DemonAct.Roar, prey.Id); roarT = 12; }
                Chasing = prey.Id; lastSeen = prey.At; lostFor = 0;
            }
            else { lostFor += dt; if (lostFor > 4) Chasing = -1; }

            if (prey != null && State != DemonState.Smashing && State != DemonState.Ripping)
            {
                int hid = SpotOf(prey);
                if (hid >= 0 && heard) { if (State != DemonState.Checking || checking != hid) Check(hid); }
                else if (hid < 0 && State != DemonState.Chasing && !(State == DemonState.Checking && watched >= 0)) { State = DemonState.Chasing; checking = -1; toCheck.Clear(); repath = 0; }
            }

            switch (State)
            {
                case DemonState.Chasing:
                    if (lostFor >= 4) { SearchAround(lastSeen); break; }
                    if (repath <= 0) { repath = view ? .25f : .7f; Go(lastSeen); }
                    if (!view && step >= path.Count) SearchAround(lastSeen);
                    break;
                case DemonState.Walking:
                    if (step >= path.Count && repath <= 0) Next(s);
                    break;
                case DemonState.Listening:
                    if (stateT <= 0) { State = DemonState.Walking; repath = 0; }
                    break;
                case DemonState.Smashing:
                    if (smashing != null) Face(new P(smashing.x, smashing.z));
                    if (stateT <= 0) { if (smashing != null) { smashed[smashing] = clock + 3; Emit(DemonAct.Smash, -1, smashing.name, new P(smashing.x, smashing.z)); } smashing = null; State = resume; }
                    Contact(s, prey, heard); return RiteEnd.None;
                case DemonState.Checking:
                    if (Checking(s)) { Contact(s, prey, heard); return RiteEnd.None; }
                    break;
                case DemonState.Ripping:
                    if (stateT > 0) return RiteEnd.None;
                    var caught = s.Living.FirstOrDefault(q => q.Inside && checking >= 0 && SpotOf(q) == checking); checking = watched = -1; State = DemonState.Walking;
                    if (caught != null) Kill(caught);
                    return RiteEnd.None;
            }

            if ((sniffT -= dt) <= 0) { sniffT = Rnd(6, 11); Emit(DemonAct.Sniff); }
            if (State != DemonState.Listening && !Blocked(s))
            {
                float sp = (State == DemonState.Chasing ? Chase : Walk) * scale; if (Weak > 0) sp *= .65f; if (Enraged > 0) sp *= 1.12f;
                var was = Pos; int at = step; Follow(dt, Math.Min(3.05f, sp));   // never faster than someone running flat out
                foreach (var q in holding)
                {
                    float d = P.Dist(q.At, Pos);
                    if (Weak > 0 || d > RecoilReach || d >= P.Dist(q.At, was) && d > RecoilStop || !Facing(q, was, 45) || !Sees(q.At, was, s)) continue;
                    iron.TryGetValue(q.Id, out var h);
                    if (h <= 0 || rng.NextDouble() < dt * .5f) Emit(DemonAct.Recoil, q.Id);
                    iron[q.Id] = h + dt * 2; Burns(q);
                    if (d < RecoilStop) { Pos = was; step = at; Moving = 0; Face(q.At); }
                }
            }
            Contact(s, prey, heard);
            return RiteEnd.None;
        }

        RiteEnd Held(float dt, Senses s, List<Soul> holding, ICollection<int> closing)
        {
            var holder = holding.FirstOrDefault(q => q.Id == Holder && P.Dist(q.At, Pos) < CrossReach + 1 && Facing(q, Pos, 50) && Sees(q.At, Pos, s))
                ?? holding.FirstOrDefault(q => P.Dist(q.At, Pos) < CrossReach && Facing(q, Pos, 35) && Sees(q.At, Pos, s));
            if (holder != null) { Holder = holder.Id; loose = 0; Face(holder.At); iron.TryGetValue(holder.Id, out var h); iron[holder.Id] = h + dt; Burns(holder); }
            else loose += dt;
            var gap = Rite.Gap(house); bool kneeling = NearCircle && closing != null && s.Living.Any(q => closing.Contains(q.Id) && !holding.Contains(q) && P.Dist(q.At, gap) < 1.3f);
            Closed = kneeling ? Closed + dt : Math.Max(0, Closed - dt);
            if (Closed >= CloseTime) { State = DemonState.Gone; Emit(DemonAct.Banished); return RiteEnd.Banished; }
            if (loose > (s.Living.Count() <= 1 ? LingerAlone : Linger)) { State = DemonState.Walking; Holder = -1; Weak = 0; Enraged = 15; Closed = 0; repath = 0; Emit(DemonAct.Broke); Emit(DemonAct.Roar); roarT = 10; }
            return RiteEnd.None;
        }
        void Burns(Soul q) { if (iron[q.Id] < CrossTime) return; iron[q.Id] = CrossTime; if (burnt.Add(q.Id)) Emit(DemonAct.CrossBurns, q.Id); }

        RiteEnd Returning(float dt, Senses s)
        {
            var home = Nav.Nearest(Rite.Gap(house));
            if (P.Dist(Pos, home) < .4f || stateT <= 0) { State = DemonState.Gone; return Kills >= Limit ? RiteEnd.Sated : RiteEnd.Tired; }
            if (step >= path.Count && repath <= 0) { repath = 1; Go(home); }
            if (!Blocked(s)) Follow(dt, Walk * scale * 1.2f);
            return RiteEnd.None;
        }

        Soul Nearest(Senses s) => s.Living.Where(q => q.Inside).OrderBy(q => P.Dist(q.At, Pos)).FirstOrDefault();

        Soul Perceive(Senses s, out bool view, out bool heard)
        {
            Soul prey = null; view = heard = false; float best = 1e9f; bool hark = State == DemonState.Listening || State == DemonState.Checking;
            foreach (var q in s.Living)
            {
                if (!q.Inside) continue; float d = P.Dist(q.At, Pos); bool clear = d < 18 && Sees(Pos, q.At, s);
                // It sees in the dark. A light only means it sees you from further off.
                bool v = !q.Hidden && clear && d < (q.Torch || q.RoomLit ? 18 : q.Low ? 6 : 11);
                bool h = q.Noise > (hark ? Whisper : Talk) && d < 10 * (.6f + q.Noise) * (clear ? 1 : .7f) || q.Gear && SpotOf(q) < 0 && d < (clear ? 6 : 4);
                if (v) seenAt[q.Id] = clock;
                if (!v && !h) continue; float score = d + (v ? 0 : 4) + (q.Id == Chasing ? -2 : 0); if (score < best) { best = score; prey = q; view = v; heard = h; }
            }
            return prey;
        }
        void WatchHiding(Senses s)
        {
            foreach (var q in s.Living)
            {
                if (!q.Hidden) { wasHidden.Remove(q.Id); continue; }
                int h = SpotOf(q); if (h < 0 || !wasHidden.Add(q.Id) || !seenAt.TryGetValue(q.Id, out var t) || clock - t > .8f) continue;
                if (State == DemonState.Ripping || State == DemonState.Feeding || !Sees(Pos, spots[h].Front, s)) continue; watched = h; Check(h);
            }
        }
        void Check(int spot) { if (State == DemonState.Smashing) return; State = DemonState.Checking; checking = spot; stateT = -1; checkStarted = false; lingered = false; Go(spots[spot].Front); }
        /// <summary>Walks up to a hiding place and stands there smelling. True while it is standing still.</summary>
        bool Checking(Senses s)
        {
            if (checking < 0) { State = DemonState.Walking; return false; }
            var h = spots[checking];
            if (!checkStarted)
            {
                if (P.Dist(Pos, h.Front) > .45f) { if (step >= path.Count) { if (repath <= 0) { repath = .8f; Go(h.Front); } if (step >= path.Count) { checking = watched = -1; State = DemonState.Walking; } } return false; }
                checkStarted = true; Face(h.At); stateT = watched == checking ? .6f : Rnd(2.5f, 3.8f); path.Clear(); step = 0; Emit(DemonAct.Check, -1, checking.ToString(), h.At);
                return true;
            }
            Face(h.At); var q = s.Living.FirstOrDefault(o => o.Inside && SpotOf(o) == checking);
            if (q != null && (watched == checking || q.Noise > Whisper || q.Gear && stateT <= 0)) { Rip(); return true; }
            if (stateT > 0) return true;
            if (q == null && Chance(25)) { Rip(); return true; }
            if (q != null && !lingered && Chance(35)) { lingered = true; stateT = Rnd(2, 3); Emit(DemonAct.Sniff); return true; }
            checking = watched = -1; State = DemonState.Walking; repath = 0; return true;
        }
        void Rip() { State = DemonState.Ripping; stateT = .7f; Emit(DemonAct.Rip, -1, checking.ToString(), spots[checking].At); }

        void SearchAround(P where)
        {
            State = DemonState.Walking; checking = -1; Chasing = -1; toCheck.Clear(); var r = house.RoomAt(where.x, where.z);
            foreach (var h in spots) if (h.Room == r && Chance(75)) toCheck.Enqueue(h.Index);
            Go(where);
        }
        /// <summary>It can smell you: however well you hide, sooner or later it comes to your room.</summary>
        void Next(Senses s)
        {
            repath = .6f;
            if (toCheck.Count > 0) { Check(toCheck.Dequeue()); return; }
            if (Chance(18)) { State = DemonState.Listening; stateT = Rnd(1.8f, 3); Emit(DemonAct.Sniff); return; }
            var inside = s.Living.Where(q => q.Inside).ToList(); huntT -= 1; Room next = null;
            if (inside.Count > 0 && (huntT <= 0 || Chance(45))) { var prey = inside.OrderBy(q => P.Dist(q.At, Pos) + rng.Next(6)).First(); next = house.RoomAt(prey.At.x, prey.At.z); huntT = 3; }
            var here = house.RoomAt(Pos.x, Pos.z);
            for (int i = 0; next == null || next == here && i < 8; i++) next = house.rooms[rng.Next(house.rooms.Length)];
            foreach (var h in spots) if (h.Room == next && Chance(65)) toCheck.Enqueue(h.Index);
            P to = default; for (int i = 0; i < 20; i++) { to = new P(next.x0 + .4f + Rnd(0, 1) * Math.Max(0, next.x1 - next.x0 - .8f), next.z0 + .4f + Rnd(0, 1) * Math.Max(0, next.z1 - next.z0 - .8f)); if (Nav.Walkable(to)) break; }
            Go(to);
        }

        bool Blocked(Senses s)
        {
            if (s.Closed == null || step >= path.Count) return false;
            foreach (var d in house.doors)
            {
                if (d.arch || d.b == "Outside") continue; bool x = d.axis == "x"; float here = x ? Pos.z - d.z : Pos.x - d.x, along = x ? Pos.x - d.x : Pos.z - d.z;
                if (Math.Abs(here) > .5f || Math.Abs(along) > d.width / 2 + .25f) continue;
                bool through = false; for (int k = step; k < path.Count && k < step + 5 && !through; k++) { float there = x ? path[k].z - d.z : path[k].x - d.x, a = x ? path[k].x - d.x : path[k].z - d.z; through = there * here < 0 && Math.Abs(a) < d.width / 2; }
                if (!through || !s.Closed(d) || smashed.TryGetValue(d, out var until) && clock < until) continue;
                smashing = d; resume = State; State = DemonState.Smashing; stateT = SmashTime; return true;
            }
            return false;
        }
        void Go(P to) { path = Nav.Path(Pos, to); step = Math.Min(1, path.Count); }
        void Face(P t) => Yaw = Bearing(Pos, t);
        void Follow(float dt, float speed)
        {
            float left = speed * dt;
            while (left > 0 && step < path.Count) { var t = path[step]; float d = P.Dist(Pos, t); if (d < .001f) { step++; continue; } Face(t); float m = Math.Min(left, d); Pos = new P(Pos.x + (t.x - Pos.x) / d * m, Pos.z + (t.z - Pos.z) / d * m); left -= m; Moving = speed; if (m >= d) step++; }
        }
        void Contact(Senses s, Soul prey, bool heard)
        {
            if (State == DemonState.Feeding || Kills >= Limit) return;
            foreach (var q in s.Living) if (q.Inside && P.Dist(q.At, Pos) < KillReach && (!q.Hidden || q == prey && heard && SpotOf(q) < 0) && Sees(Pos, q.At, s)) { Face(q.At); Kill(q); break; }
        }
        void Kill(Soul q) { q.Alive = false; Kills++; State = DemonState.Feeding; stateT = 3; path.Clear(); step = 0; toCheck.Clear(); checking = watched = -1; Chasing = -1; Emit(DemonAct.Kill, q.Id); }
    }

    /// <summary>The rite and, once it is through, the demon: what the host ticks.</summary>
    public class DemonNight
    {
        public readonly Rite Rite = new Rite(); public DemonBrain Brain; readonly House house; readonly int seed; readonly float scale;
        public DemonNight(House h, int seed, float speedScale = 1) { house = h; this.seed = seed; scale = speedScale; }

        /// <summary>True when the phase changed this frame.</summary>
        public bool Tick(float dt, Senses s, ICollection<int> warding = null, ICollection<int> closing = null)
        {
            var was = Rite.Phase;
            if (Rite.Tick(dt) && Rite.Phase == RitePhase.Loose) { Brain = new DemonBrain(house, seed, s.Living.Count(), scale); Brain.Events.Add(new DemonEvent { Act = DemonAct.Emerged, At = Brain.Pos, Target = -1 }); }
            if (Rite.Abroad && Brain != null)
            {
                var end = Brain.Tick(dt, s, warding, closing, Rite.LooseFor);
                if (end != RiteEnd.None) Rite.Drag(end);
                else if (Brain.State == DemonState.Held) Rite.Bind(); else Rite.Break();
            }
            return Rite.Phase != was;
        }
    }
}

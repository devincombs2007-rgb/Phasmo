using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>What the ghost is doing inside a hunt.</summary>
    public enum Stalk { Rising, Chasing, Searching, Listening, Forcing, Checking, Ripping, Feeding, Leaving, Creeping }

    /// <summary>A hiding place: where you sit, and where it stands to open it. Numbered like the game numbers them.</summary>
    public struct HideSpot { public int Index; public P At, Front; public Room Room; }

    public partial class GhostBrain
    {
        // The rules of the hunt, so it stays fair:
        //  - it stands still for a moment when a hunt starts;
        //  - a closed door stops it until it has beaten it open;
        //  - in a hiding place, silent and not watched going in, you live. (The Hollow Child also
        //    remembers hiding places that were used in an earlier hunt, so never use one twice.)
        public const float RiseTime = 2f, Whisper = .12f, Talk = .22f;
        public Stalk Stalking { get; private set; }
        HideSpot[] spots; float stateT, shriekT, blinkT, callT, trail, saltCalm; int checking = -1, watched = -1; Stalk resume; DoorDef forcing;
        readonly Queue<int> toCheck = new Queue<int>(); readonly HashSet<int> remembered = new HashSet<int>(); readonly Dictionary<int, float> seenAt = new Dictionary<int, float>(); readonly HashSet<int> wasHidden = new HashSet<int>(); readonly Dictionary<DoorDef, float> forced = new Dictionary<DoorDef, float>();

        public static HideSpot[] HideSpots(House h)
        {
            var list = new List<HideSpot>();
            foreach (var f in h.furniture)
            {
                if (!f.hide) continue; float d = (f.kind == "wardrobe" ? .325f : .3f) + .55f; double a = f.rot * Math.PI / 180;
                list.Add(new HideSpot { Index = list.Count, At = new P(f.x, f.z), Front = new P(f.x + (float)Math.Sin(a) * d, f.z + (float)Math.Cos(a) * d), Room = h.RoomAt(f.x, f.z) });
            }
            return list.ToArray();
        }
        /// <summary>Which hiding place this player is sitting in, or -1.</summary>
        public int SpotOf(Soul q) { if (!q.Hidden) return -1; foreach (var h in spots) if (P.Dist(q.At, h.At) < .7f) return h.Index; return -1; }
        Soul Inside(Senses s, int spot) => spot < 0 ? null : s.Living.FirstOrDefault(q => q.Inside && SpotOf(q) == spot);

        void BeginHunt(Senses s)
        {
            Mood = Mood.Hunting; modeTime = Rules.HuntLength; repath = seenFor = 0; lostFor = 9; path.Clear(); step = 0; salted.Clear(); toCheck.Clear(); forced.Clear(); seenAt.Clear(); wasHidden.Clear(); lureLife = 0; checking = watched = -1; Chasing = -1;
            Stalking = Stalk.Rising; stateT = RiseTime; lingered = provoked = doubled = prowling = easing = false; held = null; shriekT = Rnd(4, 7); blinkT = Rnd(7, 12); callT = Rnd(6, 10);
            var c = Closest(s, Pos); lastSeen = c != null && P.Dist(c.At, Pos) < 7 ? c.At : InRoom(Lair); if (c != null && P.Dist(c.At, Pos) < 7) lostFor = 0;
            foreach (var q in s.Living) if (q.Hidden) wasHidden.Add(q.Id);
            Emit(Act.StartHunt, Pos);
        }
        void EndHunt(Senses s)
        {
            if (prowling) { prowling = false; Emit(Act.Prowl, Pos, "0"); }
            foreach (var q in s.Living) { int h = SpotOf(q); if (h >= 0) remembered.Add(h); }   // it will remember where you were
            Mood = Mood.Resting; modeTime = 12; cooldown = 28; Chasing = -1; Anger *= .5f; Pos = InRoom(Lair); path.Clear(); step = 0; Emit(Act.EndHunt, Pos); Aftermath();
        }
        /// <summary>Smoke or salt: it can't see, hear or hurt for a while.</summary>
        void Blind(float time) { repel = Math.Max(repel, time); path.Clear(); step = 0; toCheck.Clear(); checking = -1; if (Stalking != Stalk.Rising && Stalking != Stalk.Feeding) Stalking = Stalk.Searching; }

        void Hunt(float dt, Senses s)
        {
            modeTime -= dt; repel -= dt; repath -= dt; stateT -= dt; Prowl();
            if (modeTime <= 0) { EndHunt(s); return; }
            if (Stalking == Stalk.Feeding) return;
            if (Stalking == Stalk.Rising) { var n = Closest(s, Pos); if (n != null) Face(n.At); if (stateT <= 0) Stalking = lostFor < 3.5f ? Stalk.Chasing : Stalk.Searching; return; }

            bool view = false, heard = false; var prey = repel <= 0 ? Perceive(dt, s, out view, out heard) : null;
            if (repel <= 0) { WatchHiding(s); CarryToHiding(prey); }
            if (prey != null) { Chasing = prey.Id; lastSeen = prey.At; lostFor = 0; } else { lostFor += dt; if (lostFor > 3.5f) Chasing = -1; }
            seenFor = view ? Math.Min(13, seenFor + dt) : Math.Max(0, seenFor - dt * 2);
            Habits(dt, s, view);

            // It saw you, or heard you: drop what it was doing and come.
            if (prey != null && Stalking != Stalk.Forcing && Stalking != Stalk.Ripping)
            {
                int hid = SpotOf(prey);
                if (hid >= 0 && heard) { if (Stalking != Stalk.Checking || checking != hid) Check(hid); }
                else if (Stalking != Stalk.Chasing && !(Stalking == Stalk.Checking && watched >= 0)) { Stalking = Stalk.Chasing; checking = -1; toCheck.Clear(); repath = 0; }
            }

            switch (Stalking)
            {
                case Stalk.Chasing:
                    if (lostFor >= 3.5f) { SearchAround(lastSeen); break; }
                    if (repath <= 0) { repath = view ? .25f : .8f; Go(lastSeen); }
                    if (!view && step >= path.Count) SearchAround(lastSeen);       // gone from where it expected you
                    break;
                case Stalk.Searching:
                    if (step >= path.Count) NextSearch(s);
                    break;
                case Stalk.Listening:
                    if (stateT <= 0) { Stalking = Stalk.Searching; repath = 0; }
                    return;
                case Stalk.Forcing:
                    if (forcing != null) Face(new P(forcing.x, forcing.z));
                    if (easing && !eased && stateT <= EaseExtra && forcing != null) { eased = true; forced[forcing] = Clock + 4.5f; Emit(Act.DoorEase, new P(forcing.x, forcing.z), forcing.name, false, 1); }   // it swings while it still stands there
                    if (stateT <= 0) { if (forcing != null && !easing) { forced[forcing] = Clock + 2.5f; Emit(Act.DoorOpen, new P(forcing.x, forcing.z), forcing.name); } forcing = null; easing = false; Stalking = resume; }
                    Contact(s, prey, heard);
                    return;
                case Stalk.Checking:
                    if (Checking(dt, s)) return;
                    break;
                case Stalk.Leaving:
                    Leaving(dt);
                    break;
                case Stalk.Creeping:
                    if (Creeping(dt)) return;
                    break;
                case Stalk.Ripping:
                    if (stateT > 0) return;
                    var caught = Inside(s, checking); checking = watched = -1; Stalking = Stalk.Searching;
                    if (caught != null && repel <= 0) Kill(caught);
                    return;
            }

            float sp = view ? Type.SightSpeed + (Is("Crooked Man") ? 0 : seenFor * .05f) : Type.Speed; if (Is("Coal Man") && !s.PowerOn) sp *= 1.4f; if (Is("Winter Widow") && s.PowerOn) sp *= .85f;
            if (Is("Drowned")) { var r = house.RoomAt(Pos.x, Pos.z)?.name; if (r != null && wet.Contains(r)) sp *= 1.5f; }
            if (Stalking == Stalk.Creeping) sp *= .6f;
            if (Blocked(s)) return;
            var was = Pos; Follow(dt, sp * SpeedScale * (repel > 0 ? .6f : 1)); if (Is("Drowned")) Trail(P.Dist(was, Pos), .7f);
            Salt(s);
            Contact(s, prey, heard);
        }

        Soul Perceive(float dt, Senses s, out bool view, out bool heard)
        {
            Soul prey = null; view = heard = false; float best = 1e9f; bool hark = Stalking == Stalk.Listening || Stalking == Stalk.Checking || Stalking == Stalk.Creeping;
            foreach (var q in s.Living)
            {
                if (!q.Inside) continue; float d = P.Dist(q.At, Pos);
                // A light gives you away. In the dark with your torch off it has to be much closer.
                float eyes = Is("Listener") ? 3 : q.Torch || q.RoomLit ? 20 : q.Low ? 5 : 8;
                bool clear = d < 20 && Nav.Sees(Pos, q.At, s.Closed);
                bool v = !q.Hidden && d < eyes && clear;
                bool h = !Hushed && (q.Noise > (hark ? Whisper : Talk) && d < Type.Hear * (.6f + q.Noise) * (clear ? 1 : .7f) || q.Gear && SpotOf(q) < 0 && d < (clear ? 6 : 4) ||   // climbing in puts your gear away: you can't switch it off in there
                     q.Hidden && Is("Hollow Child") && SpotOf(q) < 0 && d < 2.2f && rng.NextDouble() < dt * .3f || Carried(q));
                if (v) seenAt[q.Id] = Clock;
                if (!v && !h) continue; float score = d + (v ? 0 : 4) + (q.Id == Chasing ? -2 : 0); if (score < best) { best = score; prey = q; view = v; heard = h; }
            }
            return prey;
        }
        /// <summary>Climbing into a closet right in front of it does not work.</summary>
        void WatchHiding(Senses s)
        {
            foreach (var q in s.Living)
            {
                if (!q.Hidden) { wasHidden.Remove(q.Id); continue; }
                // Only once they are actually inside: the game calls you hidden a moment before you finish climbing in.
                int h = SpotOf(q); if (h < 0 || !wasHidden.Add(q.Id) || !seenAt.TryGetValue(q.Id, out var t) || Clock - t > .8f) continue;
                if (!Nav.Sees(Pos, spots[h].Front, s.Closed) || Stalking == Stalk.Ripping) continue; watched = h; Check(h);
            }
        }
        void Check(int spot) { if (Stalking == Stalk.Forcing) return; Stalking = Stalk.Checking; checking = spot; stateT = -1; checkStarted = false; Go(spots[spot].Front); }
        bool checkStarted;
        /// <summary>Walks up to a hiding place, stands there and listens. True while it is standing still.</summary>
        bool Checking(float dt, Senses s)
        {
            if (checking < 0) { Stalking = Stalk.Searching; return false; }
            var h = spots[checking];
            if (!checkStarted)
            {
                if (P.Dist(Pos, h.Front) > .45f) { if (step >= path.Count) { if (repath <= 0) { repath = .8f; Go(h.Front); } if (step >= path.Count) { checking = watched = -1; Stalking = Stalk.Searching; } } return false; }
                checkStarted = true; Face(h.At); stateT = watched == checking ? .5f : Rnd(2.6f, 4.2f) * (Is("Listener") ? 1.35f : 1); path.Clear(); step = 0; Emit(Act.Check, h.At, checking.ToString());
                return true;
            }
            Face(h.At); var q = Inside(s, checking);
            bool given = q != null && repel <= 0 && (watched == checking || Carried(q) || !Hushed && q.Noise > Whisper || Is("Hollow Child") && remembered.Contains(checking));
            if (given) { Rip(); return true; }
            if (stateT > 0) return true;
            // Sometimes it wrenches an empty one open out of spite, so the sound alone tells you nothing.
            if (q == null && Chance(30)) { Rip(); return true; }
            // Somebody is in there holding still. Sometimes it doesn't leave: it stands and waits for you to let your breath out.
            if (q != null && !lingered && Chance(40)) { lingered = true; checking = watched = -1; ListenFor(Rnd(2, 3.4f)); return true; }
            if (q != null && DoubleBack(checking)) return true;
            checking = watched = -1; Stalking = Stalk.Searching; repath = 0; return true;
        }
        void Rip() { Stalking = Stalk.Ripping; stateT = .75f; Emit(Act.Rip, spots[checking].At, checking.ToString()); }

        /// <summary>Lost you: check the room you were last in, hiding places first if this kind bothers.</summary>
        void SearchAround(P where)
        {
            Stalking = Stalk.Searching; checking = -1; toCheck.Clear(); Chasing = -1; var r = house.RoomAt(where.x, where.z);
            foreach (var h in spots) if (h.Room == r && rng.NextDouble() < Type.Search + (remembered.Contains(h.Index) ? .3f : 0)) toCheck.Enqueue(h.Index);
            Go(where);
        }
        void NextSearch(Senses s)
        {
            if (repath > 0) return; repath = .6f;
            if (repel > 0) { Go(InRoom(Lair)); return; }
            if (toCheck.Count > 0) { Check(toCheck.Dequeue()); return; }
            if (Chance((int)(22 * Type.Listens))) { ListenFor(Rnd(2.2f, 3.6f)); return; }
            // Mostly it works outward from where it last had you; sometimes it goes anywhere.
            var here = house.RoomAt(Pos.x, Pos.z); Room next; int tries = 0;
            do next = house.rooms[rng.Next(house.rooms.Length)]; while (++tries < 8 && (next == here || Chance(60) && P.Dist(new P(next.CX, next.CZ), lastSeen) > 7));
            foreach (var h in spots) if (h.Room == next && rng.NextDouble() < Type.Search * .6f) toCheck.Enqueue(h.Index);
            Go(InRoom(next));
        }

        /// <summary>A closed door stops it. It beats on the door, then throws it open: that noise is your head start.</summary>
        bool Blocked(Senses s)
        {
            if (s.Closed == null || step >= path.Count) return false;
            foreach (var d in house.doors)
            {
                if (d.arch || d.b == "Outside") continue; bool x = d.axis == "x"; float here = x ? Pos.z - d.z : Pos.x - d.x, along = x ? Pos.x - d.x : Pos.z - d.z;
                if (Math.Abs(here) > .5f || Math.Abs(along) > d.width / 2 + .25f) continue;
                bool through = false; for (int k = step; k < path.Count && k < step + 5 && !through; k++) { float there = x ? path[k].z - d.z : path[k].x - d.x, a = x ? path[k].x - d.x : path[k].z - d.z; through = there * here < 0 && Math.Abs(a) < d.width / 2; }
                if (!through || !s.Closed(d) || forced.TryGetValue(d, out var until) && Clock < until) continue;
                forcing = d; resume = Stalking; Stalking = Stalk.Forcing; easing = resume == Stalk.Searching && Omen(45); eased = false;   // while it's only looking, it sometimes tries the handle
                stateT = Type.DoorTime + (easing ? EaseExtra : 0); Emit(easing ? Act.Latch : Act.DoorBang, new P(d.x, d.z), d.name); return true;
            }
            return false;
        }

        void Salt(Senses s)
        {
            for (int i = 0; i < s.Salt.Count; i++) if (P.Dist(s.Salt[i], Pos) < Reach(CareerTool.Salt) && salted.Add(i)) { Emit(Act.SaltStep, s.Salt[i], null, Has(Evidence.Handprints)); if (Is("Haint")) { modeTime -= 12; Blind(3); } }
        }
        /// <summary>Outside a hunt it still walks through salt, now and then.</summary>
        void SaltWhileCalm(Senses s)
        {
            if (Is("Haint") || Clock < saltCalm) return;
            for (int i = 0; i < s.Salt.Count; i++) if (P.Dist(s.Salt[i], Pos) < Reach(CareerTool.Salt) - .05f) { saltCalm = Clock + 20; Emit(Act.SaltStep, s.Salt[i], null, Has(Evidence.Handprints)); return; }
        }

        void Contact(Senses s, Soul prey, bool heard)
        {
            if (repel > 0) return;
            foreach (var q in s.Living) if (q.Inside && P.Dist(q.At, Pos) < .8f && (!q.Hidden || q == prey && heard && SpotOf(q) < 0) && Nav.Sees(Pos, q.At, s.Closed)) { Face(q.At); Kill(q); break; }
        }
        /// <summary>One death ends the hunt: it stays a moment over what it did.</summary>
        void Kill(Soul q) { q.Alive = false; Emit(Act.Kill, Pos, null, false, q.Id); Stalking = Stalk.Feeding; Fell(q); modeTime = Math.Min(modeTime, 3f); path.Clear(); step = 0; toCheck.Clear(); }

        /// <summary>What each kind does during a hunt that gives it away.</summary>
        void Habits(float dt, Senses s, bool view)
        {
            if (Is("Wailer") && (shriekT -= dt) <= 0) { shriekT = Rnd(7, 11); Emit(Act.Shriek, Pos); Cried(s); }
            if (Is("Burned")) foreach (var c in s.Candles) if (P.Dist(c, Pos) < 1.4f) { Emit(Act.CandleOut, c); break; }
            // The Visitor is somewhere else all of a sudden, but never on top of you and never in front of your eyes.
            if (Is("Visitor") && !view && Stalking != Stalk.Forcing && Stalking != Stalk.Ripping && (blinkT -= dt) <= 0)
            {
                blinkT = Rnd(9, 15); var to = InRoom(house.rooms[rng.Next(house.rooms.Length)]);
                if (s.Living.All(q => !q.Inside || P.Dist(q.At, to) > 5 && !Nav.Sees(to, q.At, s.Closed) && !Nav.Sees(Pos, q.At, s.Closed))) { Pos = to; path.Clear(); step = 0; checking = -1; Stalking = Stalk.Searching; Emit(Act.Blink, Pos); }
            }
            // The Echo calls for you in a friend's voice. Answer and it knows where you are.
            if (Is("Echo") && !view && s.Voices.Count > 0 && (callT -= dt) <= 0)
            {
                callT = Rnd(8, 13); var near = s.Living.Where(q => q.Inside && P.Dist(q.At, Pos) < 9).OrderBy(q => P.Dist(q.At, Pos)).FirstOrDefault();
                if (near != null) Emit(Act.Lure, Pos, "call", false, near.Id, VoiceFor(s, near));
            }
        }
        /// <summary>The Drowned leaves wet footprints.</summary>
        void Trail(float moved, float every) { trail += moved; if (trail < every) return; trail = 0; Emit(Act.WetStep, Pos, ((int)Yaw).ToString()); }
    }
}

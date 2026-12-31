using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    public enum Mood { Haunting, Showing, Warning, Hunting, Resting }
    public enum Act { Knock, Whisper, DoorMove, LightFlip, TapOn, Throw, Footsteps, Handprint, Writing, PowerCut, CandleOut, Cry, Hum, Show, WarnHunt, StartHunt, EndHunt, Kill, Repelled, SaltStep, Speak, Lure }
    public struct Happening { public Act Act; public P At; public string Word; public bool Clue; public int Target, Voice; }

    /// <summary>One living (or dead) player as the ghost knows them.</summary>
    public class Soul { public int Id; public P At; public bool Inside, Hidden, RoomLit, Radio, Gear, Alive = true; public float Noise, Sanity = 100; }

    /// <summary>Everything the ghost can know this frame.</summary>
    public class Senses
    {
        public List<Soul> Souls = new List<Soul>(); public bool PowerOn = true, BookNear; public P Book; public List<int> Voices = new List<int>();
        public List<P> Candles = new List<P>(), Salt = new List<P>(), Wards = new List<P>(); public Func<DoorDef, bool> Closed; public Func<Room, bool> Lit;
        public IEnumerable<Soul> Living => Souls.Where(s => s.Alive);
    }

    public class Rules
    {
        public string Name; public float Grace, DrainRate, Pay, HuntLength, StartSanity = 100;
        public static readonly Rules[] All = {
            new Rules { Name = "First Night", Grace = 150, DrainRate = .7f, Pay = 1, HuntLength = 22 },
            new Rules { Name = "Regular Job", Grace = 75, DrainRate = 1.05f, Pay = 2, HuntLength = 34 },
            new Rules { Name = "Nightmare", Grace = 0, DrainRate = 1.6f, Pay = 4, HuntLength = 48, StartSanity = 75 } };
    }

    public class GhostBrain
    {
        public readonly GhostType Type; public readonly GhostIdentity Who; public readonly Rules Rules; public readonly NavGrid Nav; readonly House house; readonly Random rng;
        public Room Lair { get; private set; } public int LairIndex => Array.IndexOf(house.rooms, Lair); public void LairIs(int room) { if (room >= 0 && room < house.rooms.Length) Lair = house.rooms[room]; } public P Pos; public float Yaw, Anger, Clock, Moving; public Mood Mood = Mood.Haunting; public bool Named; public int Chasing = -1;
        readonly HashSet<string> wet = new HashSet<string>(); public int SurgeLevel => surge > 17.5f ? surgeLevel : 0; float modeTime, nextAct = 12, nextWander, cooldown, repath, lostFor, repel, surge, humAt = -1, seenFor, nextLure = 45, lureLife; int step, surgeLevel; P lastSeen, surgeAt, lureAt; int lureFor = -1;
        List<P> path = new List<P>(); readonly HashSet<int> salted = new HashSet<int>(); readonly HashSet<P> usedWards = new HashSet<P>();
        public readonly List<Happening> Events = new List<Happening>();

        public GhostBrain(House h, NavGrid nav, Rules rules, int seed, GhostType type = null)
        {
            house = h; Nav = nav; Rules = rules; rng = new Random(seed); Type = type ?? GhostBook.All[rng.Next(GhostBook.All.Length)]; Who = new GhostIdentity(rng); Lair = PickRoom(null); Pos = InRoom(Lair);
        }
        bool Is(string n) => Type.Name == n;
        public bool Has(Evidence e) => Type.Clues.Contains(e);
        Room PickRoom(Room not) { Room r; do r = house.rooms[rng.Next(house.rooms.Length)]; while (r == not || r.name == "Hallway"); return r; }
        P InRoom(Room r) { for (int i = 0; i < 60; i++) { var p = new P(r.x0 + .4f + Rnd(0, 1) * (r.x1 - r.x0 - .8f), r.z0 + .4f + Rnd(0, 1) * (r.z1 - r.z0 - .8f)); if (Nav.Walkable(p)) return p; } return Nav.Nearest(new P(r.CX, r.CZ)); }
        float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Chance(int percent) => rng.Next(100) < percent;
        void Emit(Act a, P at, string word = null, bool clue = false, int target = -1, int voice = -1) => Events.Add(new Happening { Act = a, At = at, Word = word, Clue = clue, Target = target, Voice = voice });

        /// <summary>Degrees C at a spot. Only a ghost with Killing Cold takes its room below zero.</summary>
        public float Temperature(P p, bool power)
        {
            var r = house.RoomAt(p.x, p.z); if (r == null) return 3; float warm = power ? 17 : 9; if (r != Lair) return warm - (P.Dist(p, Pos) < 2 ? 3 : 0);
            return warm + ((Has(Evidence.KillingCold) ? -6f : 3f) - warm) * Math.Min(1, Clock / 70);
        }
        /// <summary>EMF 0..5. Five only ever shows for a ghost with Magnetic Surge.</summary>
        public int Emf(P p)
        {
            if (surge > 0) { float d = P.Dist(p, surgeAt); if (d <= 3.2f) return Math.Min(surgeLevel, Math.Max(1, (int)(surgeLevel * (1.25f - d / 3.2f)))); }
            return P.Dist(p, Pos) < 1.3f ? 1 : 0;
        }
        void Wet() { Disturb(Pos); var r = house.RoomAt(Pos.x, Pos.z); if (r != null) wet.Add(r.name); }
        void Disturb(P at) { surge = 18; surgeAt = at; surgeLevel = Has(Evidence.Surge) && Chance(45) ? 5 : 2 + rng.Next(3); }

        public string Hear(string said, int speaker, Senses s) => Hear(Speech.Understand(said, Who), speaker, s);
        /// <summary>A player spoke. Returns the radio's answer, or null.</summary>
        public string Hear(Heard h, int speaker, Senses s)
        {
            var me = s.Souls.FirstOrDefault(q => q.Id == speaker); if (h.Intent == Intent.None || me == null || !me.Alive || !me.Inside) return null;
            float d = P.Dist(me.At, Pos); if (d > 9 && !Is("Listener")) return null;
            Anger = Math.Max(0, Math.Min(100, Anger + h.Anger * (Is("Listener") ? 1.5f : 1) + (Is("Visitor") ? 2 : 0))); if (h.Named) Named = true;
            if (Mood == Mood.Haunting) switch (h.Intent)
            {
                case Intent.Knock: if (Chance(60)) Emit(Act.Knock, Pos); break;
                case Intent.GiveSign: if (Chance(65)) Interact(s); break;
                case Intent.Lights: if (Chance(55)) { Disturb(Pos); Emit(Act.LightFlip, Pos); } break;
                case Intent.Door: if (Chance(55)) TouchDoor(); break;
                case Intent.Write: if (s.BookNear && P.Dist(s.Book, Pos) < 4 && Has(Evidence.GraveScript) && Chance(60)) { Disturb(s.Book); Emit(Act.Writing, s.Book, null, true); } break;
                case Intent.ShowYourself: if (Chance(Is("Visitor") ? 60 : 30)) Show(); break;
            }
            if (!me.Radio || !Has(Evidence.SpiritVoice) || Mood == Mood.Hunting) return null;
            bool same = house.RoomAt(me.At.x, me.At.z) == house.RoomAt(Pos.x, Pos.z); if (!same && d > 4 || me.RoomLit && Chance(75)) return null;   // it likes the dark
            string w = Speech.Reply(h.Intent, Who, d, same, Is("Visitor") && Chance(50), rng); if (w != null) { Disturb(Pos); Emit(Act.Speak, Pos, w, true, speaker); }
            return w;
        }

        void TouchDoor()
        {
            var best = house.doors.Where(d => !d.arch && d.b != "Outside").OrderBy(d => P.Dist(Pos, new P(d.x, d.z))).First(); var at = new P(best.x, best.z);
            Disturb(at); Emit(Act.DoorMove, at, best.name); if (Has(Evidence.Handprints) && Chance(70)) Emit(Act.Handprint, at, best.name, true);
        }
        void Show() { Mood = Mood.Showing; modeTime = Rnd(2.5f, 5); Emit(Act.Show, Pos); }

        void Interact(Senses s)
        {
            if (s.PowerOn && Chance(Is("Coal Man") ? 22 : 3)) { Emit(Act.PowerCut, new P(house.fuseX, house.fuseZ)); return; }
            if (Is("Wailer") && Chance(35)) { Emit(Act.Cry, Pos); return; }
            if (Is("Drowned") && Chance(35)) { Wet(); Emit(Act.TapOn, Pos); return; }
            var c = s.Candles.Where(q => P.Dist(q, Pos) < 3).ToList();
            if (c.Count > 0 && Chance(45)) { Emit(Act.CandleOut, c[0]); if (Is("Burned")) Anger = Math.Min(100, Anger + 18); return; }
            if (s.BookNear && P.Dist(s.Book, Pos) < 3.5f && Has(Evidence.GraveScript) && Chance(45)) { Disturb(s.Book); Emit(Act.Writing, s.Book, null, true); return; }
            int roll = rng.Next(100);
            if (roll < 25) TouchDoor(); else if (roll < 42) { Disturb(Pos); Emit(Act.LightFlip, Pos); } else if (roll < 60) { Disturb(Pos); Emit(Act.Throw, Pos); }
            else if (roll < 74) Emit(Act.Knock, Pos); else if (roll < 84) Emit(Act.Whisper, Pos); else if (roll < 94) Emit(Act.Footsteps, Pos); else { Wet(); Emit(Act.TapOn, Pos); }
        }

        /// <summary>Smoke from the bundle: blinds a hunting ghost, or keeps a calm one quiet for 90 seconds.</summary>
        public bool Repel(P at) { if (P.Dist(at, Pos) > 6) return false; if (Mood == Mood.Hunting) { repel = 6; path.Clear(); } else cooldown = Math.Max(cooldown, 90); Anger = Math.Max(0, Anger - 15); Emit(Act.Repelled, Pos); return true; }
        public float HuntThreshold => Named && Is("Mourner") ? 100 : Math.Min(90, Type.HuntAt + Anger * .25f);
        public static float TeamSanity(Senses s) { var l = s.Living.ToList(); return l.Count == 0 ? 0 : l.Average(q => q.Sanity); }

        public void Tick(float dt, Senses s)
        {
            Clock += dt; surge -= dt; cooldown -= dt; Anger = Math.Max(0, Anger - dt * .06f); Moving = 0; if (!s.Living.Any()) return;
            foreach (var q in s.Living) if (q.Inside)
            {
                float rate = (q.RoomLit ? .02f : .11f) * Rules.DrainRate; if (s.Candles.Any(c => P.Dist(c, q.At) < 2.5f)) rate *= .4f;
                if (Mood == Mood.Showing && P.Dist(q.At, Pos) < 7) rate += 1.6f * Type.Drain; if (Mood == Mood.Hunting) rate += .3f; q.Sanity = Math.Max(0, q.Sanity - rate * dt);
            }
            switch (Mood)
            {
                case Mood.Haunting: Haunt(dt, s); break;
                case Mood.Showing: modeTime -= dt; var n = Closest(s, Pos); if (n != null) Face(n.At); if (modeTime <= 0) { Mood = Mood.Haunting; nextAct = Rnd(12, 30); } break;
                case Mood.Warning: modeTime -= dt; if (modeTime <= 0) BeginHunt(s); break;
                case Mood.Hunting: Hunt(dt, s); break;
                case Mood.Resting: modeTime -= dt; if (modeTime <= 0) Mood = Mood.Haunting; break;
            }
        }
        Soul Closest(Senses s, P to) => s.Living.Where(q => q.Inside).OrderBy(q => P.Dist(q.At, to)).FirstOrDefault();
        void Warn(float time) { humAt = -1; Mood = Mood.Warning; modeTime = time; Emit(Act.WarnHunt, Pos); }
        void BeginHunt(Senses s) { Mood = Mood.Hunting; modeTime = Rules.HuntLength; repath = seenFor = 0; lostFor = 9; path.Clear(); step = 0; salted.Clear(); var c = Closest(s, Pos); if (c != null && P.Dist(c.At, Pos) < 6) { lastSeen = c.At; lostFor = 0; } Emit(Act.StartHunt, Pos); }

        void Haunt(float dt, Senses s)
        {
            nextAct -= dt; nextWander -= dt; var team = TeamSanity(s); bool anyIn = s.Living.Any(q => q.Inside);
            if (Is("Borrower") && Lure(dt, s)) return;
            if (nextWander <= 0) { nextWander = Rnd(8, 22); Go(Chance(78) ? InRoom(Lair) : InRoom(house.rooms[rng.Next(house.rooms.Length)])); if (Is("Visitor") && Clock > 240 && Chance(4)) Lair = PickRoom(Lair); }
            Follow(dt, .7f);
            if (nextAct <= 0) { nextAct = Rnd(9, 26) / (Type.Activity * (1 + Anger / 80) * (1.4f - team / 200)); Interact(s); if (anyIn && team < 80 && Chance(9)) Show(); }
            if (humAt > 0) { humAt -= dt; if (humAt <= 0) Warn(4); return; }
            if (!anyIn || Clock < Rules.Grace || cooldown > 0 || team > HuntThreshold || Mood != Mood.Haunting) return;
            if (rng.NextDouble() > dt / 14) return;                                // on average every 14 seconds once it is able
            if (Is("Burned") && s.Candles.Any(c => P.Dist(c, Pos) < 4)) { cooldown = 10; return; }
            foreach (var w in s.Wards) if (P.Dist(w, Pos) < 3.2f && usedWards.Add(w)) { cooldown = 25; Emit(Act.Repelled, w, "ward"); return; }
            if (Is("Hollow Child")) { humAt = 6; Emit(Act.Hum, Pos); return; }
            Warn(4);
        }

        /// <summary>The Borrower waits in a dark room and calls out with a teammate's stolen voice. Walk up to it alone and it strikes.</summary>
        bool Lure(float dt, Senses s)
        {
            nextLure -= dt;
            if (lureLife > 0)
            {
                lureLife -= dt; Follow(dt, 1.6f); var v = s.Souls.FirstOrDefault(q => q.Id == lureFor); if (v == null || !v.Alive || !v.Inside) { lureLife = 0; return false; }
                if (Clock > Rules.Grace && cooldown <= 0 && P.Dist(v.At, lureAt) < 2.4f && Alone(s, v) > 3.5f) { lureLife = 0; Pos = Nav.Nearest(lureAt); Emit(Act.Lure, Pos, "trap", false, v.Id, -1); Warn(1.3f); }
                return true;
            }
            if (nextLure > 0 || s.Voices.Count == 0) return false; nextLure = Rnd(35, 80);
            var prey = s.Living.Where(q => q.Inside && Alone(s, q) > 5).OrderBy(q => q.Sanity).FirstOrDefault(); if (prey == null) return false;
            // Best voice: a friend who is nowhere near the victim. The dead are fair game. Alone on the job, it uses your own.
            var voices = s.Voices.Where(i => i != prey.Id).ToList(); int voice = voices.Count > 0 ? voices[rng.Next(voices.Count)] : prey.Id;
            var spots = house.rooms.Where(r => !r.Has(prey.At.x, prey.At.z) && (s.Lit == null || !s.Lit(r))).Select(InRoom).Where(p => { float d = P.Dist(p, prey.At); return d > 2.5f && d < 10; }).ToList(); if (spots.Count == 0) return false;
            lureAt = spots[rng.Next(spots.Count)]; lureFor = prey.Id; lureLife = 22; Go(lureAt); Emit(Act.Lure, lureAt, null, false, prey.Id, voice); return true;
        }
        static float Alone(Senses s, Soul me) { float m = 99; foreach (var q in s.Living) if (q != me) m = Math.Min(m, P.Dist(q.At, me.At)); return m; }

        void Hunt(float dt, Senses s)
        {
            modeTime -= dt; repel -= dt; repath -= dt; Soul prey = null; bool view = false, heard = false; float bd = 1e9f;
            if (repel <= 0) foreach (var q in s.Living)
            {
                if (!q.Inside) continue; float d = P.Dist(q.At, Pos);
                bool v = !q.Hidden && d < (Is("Listener") ? 3 : 20) && Nav.Sees(Pos, q.At, s.Closed);
                bool h = q.Noise > .22f && d < Type.Hear * (.6f + q.Noise) || q.Gear && d < 6 || q.Hidden && Is("Hollow Child") && d < 2.2f && rng.NextDouble() < dt * .3f;
                if (!v && !h) continue; float score = d + (v ? 0 : 4) + (q.Id == Chasing ? -2 : 0); if (score < bd) { bd = score; prey = q; view = v; heard = h; }
            }
            if (prey != null) { Chasing = prey.Id; lastSeen = prey.At; lostFor = 0; } else { lostFor += dt; if (lostFor > 3.5f) Chasing = -1; }
            seenFor = view ? Math.Min(13, seenFor + dt) : Math.Max(0, seenFor - dt * 2);
            if (repath <= 0)
            {
                repath = view ? .25f : .8f;
                if (repel > 0) { if (step >= path.Count) Go(InRoom(Lair)); } else if (lostFor < 3.5f) Go(lastSeen); else if (step >= path.Count) Go(InRoom(house.rooms[rng.Next(house.rooms.Length)]));
            }
            float sp = view ? Type.SightSpeed + (Is("Crooked Man") ? 0 : seenFor * .05f) : Type.Speed; if (Is("Coal Man") && !s.PowerOn) sp *= 1.4f;
            if (Is("Drowned")) { var r = house.RoomAt(Pos.x, Pos.z)?.name; if (r != null && wet.Contains(r)) sp *= 1.5f; }
            for (int i = 0; i < s.Salt.Count; i++) if (P.Dist(s.Salt[i], Pos) < .5f && salted.Add(i)) { Emit(Act.SaltStep, s.Salt[i], null, Has(Evidence.Handprints)); if (Is("Haint")) { modeTime -= 12; repel = Math.Max(repel, 3); } }
            Follow(dt, sp * (repel > 0 ? .6f : 1));
            foreach (var q in s.Living) if (q.Inside && repel <= 0 && P.Dist(q.At, Pos) < .8f && (!q.Hidden || q == prey && heard) && Nav.Sees(Pos, q.At, s.Closed)) { q.Alive = false; Emit(Act.Kill, Pos, null, false, q.Id); modeTime = Math.Min(modeTime, 1.5f); break; }
            if (modeTime <= 0) { Mood = Mood.Resting; modeTime = 12; cooldown = 28; Chasing = -1; Anger *= .5f; Pos = InRoom(Lair); path.Clear(); step = 0; Emit(Act.EndHunt, Pos); }
        }

        void Go(P to) { path = Nav.Path(Pos, to); step = Math.Min(1, path.Count); }
        void Face(P t) => Yaw = (float)(Math.Atan2(t.x - Pos.x, t.z - Pos.z) * 180 / Math.PI);
        void Follow(float dt, float speed)
        {
            float left = speed * dt;
            while (left > 0 && step < path.Count) { var t = path[step]; float d = P.Dist(Pos, t); if (d < .001f) { step++; continue; } Face(t); float m = Math.Min(left, d); Pos = new P(Pos.x + (t.x - Pos.x) / d * m, Pos.z + (t.z - Pos.z) / d * m); left -= m; Moving = speed; if (m >= d) step++; }
        }
    }
}

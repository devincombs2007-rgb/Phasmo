using System;
using System.Collections.Generic;
using System.Linq;
namespace Phasmo.Core
{
    public enum Mood { Haunting, Showing, Warning, Hunting, Resting }
    // Sent over the network by number: only ever add to the end.
    public enum Act { Knock, Whisper, DoorMove, LightFlip, TapOn, Throw, Footsteps, Handprint, Writing, PowerCut, CandleOut, Cry, Hum, Show, WarnHunt, StartHunt, EndHunt, Kill, Repelled, SaltStep, Speak, Lure,
        Vanish, Rap, Approach, DoorCreep, DoorShut, SlamAll, LightOut, BulbPop, Scratch, WetStep, DoorBang, DoorOpen, Listen, Check, Rip, Shriek, Blink, Snarl, Still, Ear, Overhead, Latch, DoorEase, Prowl, Coax, Turn, Giggle, Carry, Rearrange }
    public struct Happening { public Act Act; public P At; public string Word; public bool Clue; public int Target, Voice; }

    /// <summary>One living (or dead) player as the ghost knows them.</summary>
    public class Soul { public int Id; public P At; public bool Inside, Hidden, RoomLit, Radio, Gear, Torch, Low, Alive = true; public float Noise, Yaw, Sanity = 100; }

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

    public partial class GhostBrain
    {
        public readonly GhostType Type; public readonly GhostIdentity Who; public readonly Rules Rules; public readonly NavGrid Nav; readonly House house; readonly Random rng;
        public Room Lair { get; private set; } public P Pos; public float Yaw, Anger, Clock, Moving; public Mood Mood = Mood.Haunting; public bool Named; public int Chasing = -1;
        readonly HashSet<string> wet = new HashSet<string>(); public int SurgeLevel => surge > 17.5f ? surgeLevel : 0; float modeTime, nextWander, cooldown, repath, lostFor, repel, surge, humAt = -1, seenFor, nextLure = 45, lureLife; int step, surgeLevel; float recall; P lastSeen, surgeAt, lureAt; int lureFor = -1, lureVoice;
        List<P> path = new List<P>(); readonly HashSet<int> salted = new HashSet<int>(); readonly HashSet<P> usedWards = new HashSet<P>();
        public readonly List<Happening> Events = new List<Happening>();

        public GhostBrain(House h, NavGrid nav, Rules rules, int seed, GhostType type = null)
        {
            // Players' machines rebuild the ghost from the seed, so these three draws stay in this order.
            house = h; Nav = nav; Rules = rules; rng = new Random(seed); Type = type ?? GhostBook.All[rng.Next(GhostBook.All.Length)]; Who = new GhostIdentity(rng); Lair = PickRoom(null); Pos = InRoom(Lair); spots = HideSpots(h); omens = new Random(seed ^ 0x2E11); StartPacing();
        }
        bool Is(string n) => Type.Name == n;
        public bool Has(Evidence e) => Type.Clues.Contains(e) && !withheld.Contains(e);
        /// <summary>The ghost changed rooms (the host says so).</summary>
        public void MoveLair(Room r) => Lair = r;
        Room PickRoom(Room not) { Room r; do r = house.rooms[rng.Next(house.rooms.Length)]; while (r == not || r.name == "Hallway" || house.Passage(r) || r.passage); return r; }
        P InRoom(Room r) { for (int i = 0; i < 60; i++) { var p = new P(r.x0 + .4f + Rnd(0, 1) * (r.x1 - r.x0 - .8f), r.z0 + .4f + Rnd(0, 1) * (r.z1 - r.z0 - .8f)); if (Nav.Walkable(p)) return p; } return Nav.Nearest(new P(r.CX, r.CZ)); }
        float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        bool Chance(int percent) => rng.Next(100) < percent;
        void Emit(Act a, P at, string word = null, bool clue = false, int target = -1, int voice = -1) => Events.Add(new Happening { Act = a, At = at, Word = word, Clue = clue, Target = target, Voice = voice });

        /// <summary>Degrees C at a spot. Only a ghost with Killing Cold takes its room below zero.</summary>
        public float Temperature(P p, bool power)
        {
            var r = house.RoomAt(p.x, p.z); if (r == null) return OutdoorC; float warm = Warmth(power);
            if (Is("Winter Widow"))
            {
                // She takes the heat with her: the room she is standing in goes cold, and slowly so does everywhere else.
                if (r != Lair && r == house.RoomAt(Pos.x, Pos.z)) return Has(Evidence.KillingCold) ? -4 : Math.Min(warm, 1);
                if (r != Lair) return Math.Max(1, warm - 8 * Math.Min(1, Clock / 300));
            }
            if (r != Lair) return warm - (P.Dist(p, Pos) < 2 ? 3 : 0);
            return warm + ((Has(Evidence.KillingCold) ? -6f : 3f) - warm) * Math.Min(1, Clock / 70);
        }
        /// <summary>EMF 0..5. Five only ever shows for a ghost with Magnetic Surge.</summary>
        public int Emf(P p)
        {
            if (surge > 0) { float d = P.Dist(p, surgeAt), range = Reach(CareerTool.Emf); if (d <= range) return Gauges.Emf(surgeLevel, d, range); }
            return P.Dist(p, Pos) < 1.3f ? 1 : 0;
        }
        void Wet() { Disturb(Pos); var r = house.RoomAt(Pos.x, Pos.z); if (r != null) wet.Add(r.name); }
        void Disturb(P at) { surge = 18; surgeAt = at; surgeLevel = Has(Evidence.Surge) && Chance(45) ? 5 : 2 + rng.Next(3); }

        public string Hear(string said, int speaker, Senses s) { var h = Speech.Understand(said, Who); var reply = Hear(h, speaker, s); if (h.Intent != Intent.None) Obliged(said, s.Souls.FirstOrDefault(q => q.Id == speaker), s); return reply; }
        /// <summary>A player spoke. Returns the radio's answer, or null.</summary>
        public string Hear(Heard h, int speaker, Senses s)
        {
            var me = s.Souls.FirstOrDefault(q => q.Id == speaker); if (h.Intent == Intent.None || me == null || !me.Alive || !me.Inside || Hushed) return null;
            float d = P.Dist(me.At, Pos); if (d > 9 && !Is("Listener")) return null;
            Anger = Math.Max(0, Math.Min(100, Anger + h.Anger * (Is("Listener") ? 1.5f : 1) + (Is("Visitor") ? 2 : 0))); if (h.Named) Named = true;
            if (h.Intent == Intent.ShowYourself && Dare(s)) { Giggled(me, s); return dareWord; }
            if (Mood == Mood.Haunting) switch (h.Intent)
            {
                case Intent.Knock: if (Chance(60)) KnockBack(h.Count); break;
                case Intent.GiveSign: if (Chance(65)) Interact(s); break;
                case Intent.Lights: if (Chance(55)) FlipLight(); break;
                case Intent.Door: if (Chance(55)) TouchDoor(); break;
                case Intent.Write: if (s.BookNear && P.Dist(s.Book, Pos) < Reach(CareerTool.Book) + .5f && Has(Evidence.GraveScript) && Chance(60)) { Disturb(s.Book); Emit(Act.Writing, s.Book, null, true); } break;
                case Intent.ShowYourself: if (Chance(Is("Visitor") ? 60 : 30)) Show(); break;
            }
            if (Mood == Mood.Haunting) { if (Mimic(h, me, s)) return null; Answer(h, me, s); }
            if (Mood == Mood.Hunting && (h.Intent == Intent.Taunt || h.Named)) Provoked(me, h.Intent == Intent.Taunt);
            if (!me.Radio || !Has(Evidence.SpiritVoice) || Mood == Mood.Hunting || Mood == Mood.Warning || Replying) return null;
            bool same = house.RoomAt(me.At.x, me.At.z) == house.RoomAt(Pos.x, Pos.z); if (!same && d > 4 || me.RoomLit && Chance(75)) return null;   // it likes the dark
            string w = Speech.Reply(h.Intent, Who, d, same, Is("Visitor") && Chance(50), rng);
            if (w != null)
            {
                // Pushed far enough, the voice that answers isn't the one it had in life.
                bool furious = (Anger >= GhostVoices.Furious || Turned >= 2) && (h.Intent == Intent.Taunt || h.Intent == Intent.Leave || h.Intent == Intent.HurtUs || h.Intent == Intent.ShowYourself);
                w = GhostVoices.Fit(furious ? "d" : GhostVoices.Of(Who), w);
                Soon(Rnd(1.1f, 1.65f), Act.Speak, Pos, furious ? GhostVoices.Angry(w) : w, speaker, true);   // the radio says LISTENING, and then it answers
            }
            return w;
        }

        void TouchDoor()
        {
            var best = house.doors.Where(d => !d.arch && d.b != "Outside").OrderBy(d => P.Dist(Pos, new P(d.x, d.z))).First(); var at = new P(best.x, best.z);
            Disturb(at); Emit(Act.DoorMove, at, best.name); if (Has(Evidence.Handprints) && Chance(Is("Drowned") ? 92 : 70)) Emit(Act.Handprint, at, best.name, true);   // wet hands mark easily
        }
        void Interact(Senses s)
        {
            if (s.PowerOn && Chance(Is("Coal Man") ? 14 : 3)) { Emit(Act.PowerCut, new P(house.fuseX, house.fuseZ)); return; }
            if (Is("Wailer") && Chance(35)) { Emit(Act.Cry, Pos); Cried(s); return; }
            if (Is("Drowned") && Chance(35)) { Wet(); Emit(Act.TapOn, Pos); Emit(Act.WetStep, Pos); return; }
            var c = s.Candles.Where(q => P.Dist(q, Pos) < 3).ToList();
            if (c.Count > 0 && Chance(45)) { Emit(Act.CandleOut, c[0]); if (Is("Burned")) Anger = Math.Min(100, Anger + 18); return; }
            if (s.BookNear && P.Dist(s.Book, Pos) < Reach(CareerTool.Book) && Has(Evidence.GraveScript) && Chance(45)) { Disturb(s.Book); Emit(Act.Writing, s.Book, null, true); return; }
            if (Tell(s)) return;
            int roll = rng.Next(100);
            if (roll < 25) TouchDoor(); else if (roll < 42) FlipLight(); else if (roll < 60) { Disturb(Pos); Emit(Act.Throw, Pos); }
            else if (roll < 74) Emit(Act.Knock, Pos); else if (roll < 84) Emit(Act.Whisper, Pos); else if (roll < 94) Emit(Act.Footsteps, Pos); else { Wet(); Emit(Act.TapOn, Pos); }
        }
        /// <summary>Habits that give a kind of ghost away, if you pay attention.</summary>
        bool Tell(Senses s)
        {
            switch (Type.Name)
            {
                case "Haint": if (Chance(30)) { Emit(Act.Rap, Pos); return true; } break;                                  // always three knocks
                case "Coal Man": if (Chance(30)) { FlipLight(); return true; } break;            // lights only ever go out
                case "Crooked Man": if (Chance(28)) { Emit(Act.Scratch, Pos, "high"); return true; } break;                // claw marks above head height
                case "Burned": if (Chance(22)) { Emit(Act.Scratch, Pos, "burn"); return true; } break;
                case "Hollow Child": if (Chance(30)) { if (Chance(50)) Emit(Act.Footsteps, Pos, "child"); else { Disturb(Pos); Emit(Act.Throw, Pos, "toy"); } return true; } break;
                case "Mourner": if (Chance(18)) { Emit(Act.Cry, Pos, "soft"); return true; } break;
                case "Hurler": if (Chance(30)) { Fit(); return true; } break;                                          // three at once
                case "Magpie": if (Chance(35)) return CarryOff(s); break;
                case "Landlady": if (Chance(40)) return Rearrange(s); break;
                case "Night Hag": if (Chance(30)) return Sit(s); break;
                case "Visitor": if (Chance(12)) { Emit(Act.Footsteps, InRoom(house.rooms[rng.Next(house.rooms.Length)])); return true; } break; // two places at once
            }
            return false;
        }
        public const float CryReach = 10, CryLasts = 30;
        readonly Dictionary<int, float> shaken = new Dictionary<int, float>();
        /// <summary>Whoever hears the Wailer up close loses their nerve twice as fast for a while.</summary>
        void Cried(Senses s) { foreach (var q in s.Living) if (q.Inside && P.Dist(q.At, Pos) < CryReach) shaken[q.Id] = Clock + CryLasts; }

        /// <summary>Smoke from the bundle: blinds a hunting ghost, or keeps a calm one quiet for 90 seconds.</summary>
        public bool Repel(P at) { if (P.Dist(at, Pos) > 6) return false; if (Mood == Mood.Hunting) Blind(Reach(CareerTool.Smoke)); else cooldown = Math.Max(cooldown, 90); Anger = Math.Max(0, Anger - 15); Emit(Act.Repelled, Pos); return true; }
        public float HuntThreshold => Named && Is("Mourner") ? 100 : Math.Min(90, Type.HuntAt + Anger * .25f + (RedSky ? 10 : 0));
        public static float TeamSanity(Senses s) { double sum = 0; int n = 0; foreach (var q in s.Souls) if (q.Alive) { sum += q.Sanity; n++; } return n == 0 ? 0 : (float)(sum / n); }

        public void Tick(float dt, Senses s)
        {
            Clock += dt; surge -= dt; cooldown -= dt; CurseTick(dt); Anger = Math.Max(0, Anger - dt * .06f); Moving = 0; voices = s.Voices;
            // Nobody left: it still finishes what it was doing, so a hunt doesn't hang on the screens of the dead.
            if (!s.Living.Any()) { Later(dt); if (Mood == Mood.Hunting && (modeTime -= dt) <= 0) EndHunt(s); return; }
            foreach (var q in s.Living) if (q.Inside)
            {
                float rate = (q.RoomLit ? .02f : .11f) * Rules.DrainRate * DrainFactor * (RedSky ? 1.25f : 1); foreach (var c in s.Candles) if (P.Dist(c, q.At) < Reach(CareerTool.Candle)) { rate *= .4f; break; }
                if (Mood == Mood.Showing && P.Dist(q.At, Pos) < 7) rate += 1.6f * Type.Drain; if (Mood == Mood.Hunting) rate += .3f; if (shaken.TryGetValue(q.Id, out var until) && Clock < until) rate *= 2; if (Is("Night Hag") && Still(q) && !q.RoomLit) rate *= 3; q.Sanity = Math.Max(0, q.Sanity - rate * dt);
            }
            Later(dt);
            switch (Mood)
            {
                case Mood.Haunting: Haunt(dt, s); break;
                case Mood.Showing: Showing(dt, s); break;
                case Mood.Warning: modeTime -= dt; if (modeTime <= 0) BeginHunt(s); break;
                case Mood.Hunting: Hunt(dt, s); break;
                case Mood.Resting: modeTime -= dt; if (modeTime <= 0) Mood = Mood.Haunting; break;
            }
        }
        Soul Closest(Senses s, P to) => s.Living.Where(q => q.Inside).OrderBy(q => P.Dist(q.At, to)).FirstOrDefault();
        void Warn(float time, Senses s) { humAt = -1; held = null; later.Clear(); Mood = Mood.Warning; modeTime = time; if (Is("Wailer")) { Emit(Act.Cry, Pos, "long"); Cried(s); } Emit(Act.WarnHunt, Pos); }

        void Haunt(float dt, Senses s)
        {
            nextWander -= dt; var team = TeamSanity(s); bool anyIn = s.Living.Any(q => q.Inside);
            if (Bidden(dt, s)) return;
            if (Daring(dt, s)) return;
            if (Omens(s, team)) return;
            if (Is("Echo") && Lure(dt, s)) return;
            if (nextWander <= 0)
            {
                nextWander = Rnd(8, 22); Go(Chance(78) ? InRoom(Lair) : InRoom(house.rooms[rng.Next(house.rooms.Length)]));
                if (Is("Visitor") && Clock > 240 && Chance(4)) Lair = PickRoom(Lair);
            }
            var was = Pos; Follow(dt, .7f); if (Is("Drowned")) Trail(P.Dist(was, Pos), 1.6f);
            SaltWhileCalm(s);
            Pace(dt, s, team); if (Mood != Mood.Haunting) return;
            if (humAt > 0) { humAt -= dt; if (humAt <= 0) Warn(WarnSeconds, s); return; }
            if (!anyIn || Clock < Rules.Grace || cooldown > 0 || team > HuntThreshold) return;
            if (rng.NextDouble() > dt / (Pacing == Beat.Quiet ? 40 : 14)) return;   // rarely out of a quiet stretch, often as the tension peaks
            StartHunting(s);
        }

        /// <summary>The last things that can still stop a hunt, then the warning.</summary>
        void StartHunting(Senses s)
        {
            if (Is("Burned") && s.Candles.Any(c => P.Dist(c, Pos) < 4)) { cooldown = 10; return; }
            if (Warded(s)) return;
            if (Is("Hollow Child")) { humAt = 6; Emit(Act.Hum, Pos); return; }
            Warn(WarnSeconds, s);
        }

        /// <summary>The Echo waits in a dark room and calls out with a teammate's stolen voice, again and again. Walk up to it alone and it strikes.</summary>
        bool Lure(float dt, Senses s)
        {
            nextLure -= dt;
            if (lureLife > 0)
            {
                lureLife -= dt; recall -= dt; Follow(dt, 1.6f); var v = s.Souls.FirstOrDefault(q => q.Id == lureFor); if (v == null || !v.Alive || !v.Inside) { lureLife = 0; return false; }
                if (Clock > Rules.Grace && cooldown <= 0 && P.Dist(v.At, lureAt) < 2.4f && Alone(s, v) > 3.5f) { lureLife = 0; Pos = Nav.Nearest(lureAt); Emit(Act.Lure, Pos, "trap", false, v.Id, -1); if (!Warded(s)) Warn(Math.Min(1.3f, WarnSeconds), s); }
                else if (recall <= 0 && lureLife > 3) { recall = Rnd(6, 9); Emit(Act.Lure, lureAt, null, false, lureFor, lureVoice); }
                return true;
            }
            if (nextLure > 0) return false; nextLure = Rnd(35, 80); if (s.Voices.Count == 0) { Boots(s); return false; }
            var prey = s.Living.Where(q => q.Inside && Alone(s, q) > 5).OrderBy(q => q.Sanity).FirstOrDefault(); if (prey == null) return false;
            int voice = VoiceFor(s, prey);
            var dark = house.rooms.Where(r => !r.Has(prey.At.x, prey.At.z) && (s.Lit == null || !s.Lit(r))).Select(InRoom).Where(p => { float d = P.Dist(p, prey.At); return d > 2.5f && d < 10; }).ToList(); if (dark.Count == 0) return false;
            // Now and then the call comes over your walkie instead, from a friend who never pressed the button.
            lureAt = dark[rng.Next(dark.Count)]; lureFor = prey.Id; lureVoice = voice; lureLife = 22; recall = Rnd(6, 9); Go(lureAt); Emit(Act.Lure, lureAt, Chance(25) ? "radio" : null, false, prey.Id, voice); return true;
        }
        /// <summary>Best voice: a friend who is nowhere near the victim. The dead are fair game. Alone on the job, it uses your own.</summary>
        int VoiceFor(Senses s, Soul prey) { var others = s.Voices.Where(i => i != prey.Id).ToList(); return others.Count > 0 ? others[rng.Next(others.Count)] : prey.Id; }
        static float Alone(Senses s, Soul me) { float m = 99; foreach (var q in s.Living) if (q != me) m = Math.Min(m, P.Dist(q.At, me.At)); return m; }

        void Go(P to) { path = Nav.Path(Pos, to); step = Math.Min(1, path.Count); }
        void Face(P t) => Yaw = (float)(Math.Atan2(t.x - Pos.x, t.z - Pos.z) * 180 / Math.PI);
        void Follow(float dt, float speed)
        {
            float left = speed * dt;
            while (left > 0 && step < path.Count) { var t = path[step]; float d = P.Dist(Pos, t); if (d < .001f) { step++; continue; } Face(t); float m = Math.Min(left, d); Pos = new P(Pos.x + (t.x - Pos.x) / d * m, Pos.z + (t.z - Pos.z) / d * m); left -= m; Moving = speed; if (m >= d) step++; }
        }
    }
}

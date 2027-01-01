using System;
using System.Globalization;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>The slow frights: silence before a thing happens, answering what you asked, steps overhead, the house
    /// turning against you as the night goes on, and a hunt that only pretends to give up on your hiding place.</summary>
    public partial class GhostBrain
    {
        /// <summary>How long before it takes you at your word again.</summary>
        public const float AskedEvery = 75;
        /// <summary>A Still with this target is for the whole crew, wherever they are.</summary>
        public const int Everyone = -2;
        /// <summary>Extra seconds a tried handle gives you over a door being beaten open.</summary>
        public const float EaseExtra = 1.6f;
        /// <summary>0 as you found it, 1 it has noticed you, 2 it is awake. Never goes back.</summary>
        public int Turned { get; private set; }
        /// <summary>Its own dice, so these don't change what the ghost was going to do anyway.</summary>
        Random omens; bool Omen(int percent) => omens.Next(100) < percent; float Wait(float a, float b) => a + (float)omens.NextDouble() * (b - a);
        string held; int heldFor = -1, revisit = -1; float heldAt, askedNext, turnedAt = -999, feignT; bool easing, eased, doubled, prowling;

        static string Secs(float t) => t.ToString("0.0", CultureInfo.InvariantCulture);
        /// <summary>Everything near there goes dead quiet for this long.</summary>
        void Still(float time, P at, int target) => Emit(Act.Still, at, Secs(time), false, target);

        /// <summary>Puts a set piece off behind a silence. It happens when the silence is over.</summary>
        void Hold(string what, Soul t, float time) { held = what; heldFor = t.Id; heldAt = Clock + time; beatT = Math.Max(beatT, time + 5); Still(time + .5f, t.At, t.Id); }
        /// <summary>Some of the big ones make you wait for them.</summary>
        bool Holds(string what, Soul t)
        {
            if (what != "stand" && what != "behind" && what != "rush" && what != "crawl" && what != "doorway" || !Omen(45)) return false;
            Hold(what, t, Wait(3.5f, 5.5f)); return true;
        }

        /// <summary>True while a silence is running: it does nothing else meanwhile.</summary>
        bool Omens(Senses s, float team)
        {
            if (held != null) { if (Clock >= heldAt) Release(s); return true; }
            if (Turned >= 2 || Clock < turnedAt + 90 || Clock < Rules.Grace || Pacing == Beat.Payoff || humAt > 0 || Escalation(team) < (Turned == 0 ? .4f : .75f) || !s.Living.Any(q => q.Inside)) return false;
            Turn(s); return false;   // the cooldown and the quiet beat keep the moment clear
        }
        void Release(Senses s)
        {
            var what = held; held = null; var t = s.Living.FirstOrDefault(q => q.Id == heldFor); if (t == null || !t.Inside) return;
            if (what != "ear" && !t.Hidden && Stage(what, t, s)) return;
            Emit(Act.Ear, t.At, null, false, t.Id);   // nothing to see. Only a breath.
        }

        /// <summary>Ask whether it is behind you and it may go and see to it.</summary>
        void Obliged(string said, Soul me, Senses s)
        {
            if (me == null || !me.Alive || !me.Inside || me.Hidden || Hushed || held != null || Mood != Mood.Haunting || Clock < askedNext || Clock < Rules.Grace * .5f) return;
            if (lureLife > 0 || later.Exists(l => l.e.Act == Act.Lure) || P.Dist(me.At, Pos) > 9 && !Is("Listener")) return;   // a Borrower already has its own answer
            var words = " " + Speech.Clean(said) + " ";
            bool behind = words.Contains(" behind me ") || words.Contains(" behind us "),
                 close = words.Contains(" near me ") || words.Contains(" close to me ") || words.Contains(" next to me ") || words.Contains(" are you close ") || words.Contains(" standing by me ");
            if (!behind && !close) return;
            if (!Omen(behind ? 70 : 45)) { askedNext = Clock + 12; return; }
            askedNext = Clock + AskedEvery; cooldown = Math.Max(cooldown, 12);   // this is its answer, not a hunt
            Hold(Omen(behind ? 65 : 30) ? behind ? "behind" : "stand" : "ear", me, Wait(4, 6.5f));
        }

        /// <summary>Somebody walking about above the ceiling of a house with no upstairs, until they stand over you.</summary>
        bool Overhead(Soul t)
        {
            if (house.RoomAt(t.At.x, t.At.z) == null) return false;
            double a = omens.NextDouble() * Math.PI * 2; Emit(Act.Overhead, new P(t.At.x + (float)Math.Sin(a) * 4.5f, t.At.z + (float)Math.Cos(a) * 4.5f), null, false, t.Id); return true;
        }

        /// <summary>Twice in a long night the whole house changes: the clock stops; later it strikes and the doors shut themselves.</summary>
        void Turn(Senses s)
        {
            Turned++; turnedAt = Clock; Pacing = Beat.Quiet; beatT = Math.Max(beatT, 20); nextAct = Math.Max(nextAct, 14); cooldown = Math.Max(cooldown, 14);
            var clock = house.furniture.FirstOrDefault(f => f.kind == "clock"); var at = clock == null ? Pos : new P(clock.x, clock.z);
            Still(Turned == 1 ? 6 : 8, at, Everyone); Soon(2.5f, Act.Turn, at, Turned.ToString(CultureInfo.InvariantCulture));
            if (Turned < 2) return;
            int n = 0; foreach (var d in house.doors) if (!d.arch && d.b != "Outside" && (s.Closed == null || !s.Closed(d))) Soon(9 + n++ * .9f, Act.DoorEase, new P(d.x, d.z), d.name, 0);
            var lamp = LampOf(Lair); Soon(9 + n * .9f + 1.5f, Act.LightOut, lamp, Lair.name);
        }

        // ---------- in a hunt ----------
        /// <summary>It gives up. You hear it walk off. Then it comes back without a sound and stands there.</summary>
        bool DoubleBack(int spot)
        {
            if (doubled) return false; var h = spots[spot];
            for (int i = 0; i < 30; i++)
            {
                var p = InRoom(i < 20 && h.Room != null ? h.Room : house.rooms[rng.Next(house.rooms.Length)]); float d = P.Dist(p, h.Front); if (d < 2.2f || d > 6) continue;
                doubled = true; revisit = spot; checking = watched = -1; Stalking = Stalk.Leaving; feignT = 4; Go(p); return true;
            }
            return false;
        }
        void Leaving(float dt)
        {
            if ((feignT -= dt) > 0 && step < path.Count) return;
            Stalking = Stalk.Creeping; feignT = 8; Go(spots[revisit].Front);
        }
        /// <summary>True once it has arrived and is standing there listening.</summary>
        bool Creeping(float dt)
        {
            if ((feignT -= dt) > 0 && step < path.Count) return false;
            if (revisit >= 0) Face(spots[revisit].At); ListenFor(Rnd(2.2f, 3.4f)); return true;
        }
        /// <summary>Every machine has to know when its feet go silent, and when they stop being.</summary>
        void Prowl() { bool quiet = Mood == Mood.Hunting && Stalking == Stalk.Creeping; if (quiet == prowling) return; prowling = quiet; Emit(Act.Prowl, Pos, quiet ? "1" : "0"); }
    }
}

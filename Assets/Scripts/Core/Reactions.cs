using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
namespace Phasmo.Core
{
    /// <summary>Something a player did that the ghost can take personally.</summary>
    public enum Deed { LightOn, DoorShut, Flash }

    /// <summary>What it does back to the things you say and do, and how a job gets worse as it goes.</summary>
    public partial class GhostBrain
    {
        float spiteUntil, borrowAt, snarlAt; int fallen; bool lingered, provoked; List<int> voices = new List<int>();

        /// <summary>0 when you have just walked in, 1 when the house has had enough of you: time on site, deaths and nerves.</summary>
        public float Escalation(float team) => Math.Max(0, Math.Min(1, Math.Max(0, Clock - Rules.Grace) / 900 + fallen * .25f + (100 - team) / 160));

        bool Replying => later.Exists(l => l.e.Act == Act.Speak);

        /// <summary>It knocks back as many times as you asked. A Haint only ever knocks three times, whatever you ask.</summary>
        void KnockBack(int asked)
        {
            int n = Is("Haint") ? 3 : Math.Max(1, asked); if (later.Exists(l => l.e.Act == Act.Knock || l.e.Act == Act.Rap)) return;
            Soon(Rnd(.9f, 2), n == 1 ? Act.Knock : Act.Rap, Pos, n == 1 ? null : n.ToString(CultureInfo.InvariantCulture));
        }
        /// <summary>The switch in the room it's in. The reading spikes at the switch, and Word says which room's light. The Coal Man never turns one on.</summary>
        void FlipLight()
        {
            var r = house.RoomAt(Pos.x, Pos.z); var lamp = r == null ? null : house.lights.OrderBy(l => l.room == r.name ? -1 : P.Dist(Pos, new P(l.sx, l.sz))).First();       // a room with no lamp of its own borrows the nearest switch
            var at = lamp == null ? Pos : new P(lamp.sx, lamp.sz); Disturb(at); Emit(Is("Coal Man") ? Act.LightOut : Act.LightFlip, at, lamp?.room ?? r?.name);
        }

        /// <summary>A light turned on in its room, a door shut in its face, a camera flash: now and then it answers.</summary>
        public void Noticed(Deed deed, P at, string name = null)
        {
            if (Mood != Mood.Haunting || Clock < spiteUntil || Clock < Rules.Grace * .35f) return;
            switch (deed)
            {
                case Deed.LightOn: if (house.RoomAt(at.x, at.z) != Lair || !Chance(60)) return; Soon(Rnd(3, 7), Act.LightOut, at); break;
                case Deed.DoorShut:
                    if (P.Dist(at, Pos) > 3.5f || !Chance(60)) return;
                    if (Chance(35)) Soon(Rnd(1.6f, 3), Act.DoorOpen, at, name); else Soon(Rnd(1.2f, 2.6f), Act.Rap, at, "2"); break;
                case Deed.Flash: if (P.Dist(at, Pos) > 5 || !Chance(50)) return; Soon(Rnd(.5f, 1.2f), Act.SlamAll, Pos); break;
            }
            spiteUntil = Clock + 30; Anger = Math.Min(100, Anger + 4);
        }

        /// <summary>Mocking it, or saying its name, while it hunts: it heard you, and it comes. Quiet and hidden still saves you.</summary>
        void Provoked(Soul me, bool taunt)
        {
            if (repel > 0 || Clock < snarlAt || Stalking == Stalk.Rising || Stalking == Stalk.Feeding || Stalking == Stalk.Ripping || Stalking == Stalk.Forcing) return;
            snarlAt = Clock + 5; Emit(Act.Snarl, Pos, null, false, me.Id); lastSeen = me.At; lostFor = 0; Chasing = me.Id; repath = 0; toCheck.Clear();
            int hid = SpotOf(me); if (hid >= 0) { if (Stalking != Stalk.Checking || checking != hid) Check(hid); } else { Stalking = Stalk.Chasing; checking = -1; }
            if (taunt && !provoked) { provoked = true; modeTime += 6; }   // and it stays longer, once
        }

        /// <summary>Ask a Borrower where it is and a friend may answer instead, from behind you.</summary>
        bool Mimic(Heard h, Soul me, Senses s)
        {
            if (!Is("Borrower") || s.Voices.Count == 0 || lureLife > 0 || Clock < borrowAt || Clock < Rules.Grace * .5f) return false;
            if (h.Intent != Intent.WhereAreYou && h.Intent != Intent.AreYouHere || !Chance(55)) return false;
            if (!InView(s, me, 2.5f, 6, 40, out var p, 180)) return false;
            borrowAt = Clock + 40; Soon(.6f, Act.Lure, p, null, me.Id, false, VoiceFor(s, me)); return true;
        }

        /// <summary>A crew that never speaks gives a Borrower no voice to use, so it walks like one of you instead.</summary>
        void Boots(Senses s)
        {
            if (Clock < Rules.Grace * .5f) return; var t = Victim(s);
            if (t != null && InView(s, t, 3, 7, 60, out var p, 180)) Emit(Act.Footsteps, p, "boots", false, t.Id);
        }

        /// <summary>Stands dead still and listens. Anything over a whisper brings it.</summary>
        void ListenFor(float time) { Stalking = Stalk.Listening; stateT = time; path.Clear(); step = 0; Emit(Act.Listen, Pos, time.ToString("0.0", CultureInfo.InvariantCulture)); if (Omen(35)) Emit(Act.Coax, Pos); }   // "answer me". Don't.

        void Fell(Soul q)
        {
            fallen++;
            // A Borrower keeps what it takes. A few seconds later, you hear them again from where they lie.
            if (Is("Borrower") && voices.Contains(q.Id)) Soon(3.5f, Act.Lure, q.At, "last", -1, false, q.Id);
        }

        /// <summary>After a hunt the house holds still for a good while, longer if it got somebody. Then it starts again.</summary>
        void Aftermath() { StartPacing(); beatT = Rnd(30, 42) + (Stalking == Stalk.Feeding ? 12 : 0); nextAct = beatT * .6f; }
    }
}

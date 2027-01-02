using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    // Sent over the network by number (Msg.Possess, A): only ever add to the end.
    /// <summary>What a possession message says. Pull and Fight come from players; the rest only from the host.</summary>
    public enum PossessWire { Pull, Fight, Taken, Shown, Surface, Released, Errand }

    /// <summary>
    /// A ghost wearing one of the crew. The host decides (see Possession); every console shows the tells while it
    /// surfaces: the head and shoulders jerk, their torch stutters, their eyes catch yours, a second voice comes off
    /// them and their own voice drags. Hold A on the right person to pull it out; smoke, holy water or a held cross work too.
    /// </summary>
    public partial class Match
    {
        Possession poss; int worn = -1; float surfaceUntil, pullT; int pullDone = -1;
        /// <summary>The host's rules, for the checks. Null on a joiner.</summary>
        public Possession Possessing => poss;
        /// <summary>The crew have been told that one of them is not alone.</summary>
        public bool SomeoneWorn { get; private set; }
        /// <summary>It is wearing me.</summary>
        public bool IAmWorn { get; private set; }
        /// <summary>It is at the surface in this player right now: the moment the tells show.</summary>
        public bool Surfacing(int id) => id == worn && Time.time < surfaceUntil;
        /// <summary>What it wants of me, and which of those I have done.</summary>
        public Errand[] Errands { get; private set; } = new Errand[0];
        public int ErrandsDone { get; private set; }
        /// <summary>What I earned for doing them, paid with the side jobs.</summary>
        public int ErrandPay { get; private set; }
        /// <summary>The crewmate I could get hold of, and how far through pulling I am, 0 to 1.</summary>
        public Mate PullTarget { get; private set; }
        public float PullProgress => Mathf.Clamp01(pullT / Possession.PullHold);
        int PayEach => Mathf.RoundToInt(15 * Terms.RewardMultiplier);

        void PossessBegin(int seed)
        {
            poss = Hosting ? new Possession(seed, Difficulty) : null; worn = -1; surfaceUntil = pullT = 0; pullDone = -1;
            SomeoneWorn = IAmWorn = false; Errands = new Errand[0]; ErrandsDone = ErrandPay = 0; PullTarget = null;
        }

        /// <summary>Living players who have actually arrived: the only ones it can take, and the only ones who count as help.</summary>
        List<int> Fit() => Mates.Values.Where(m => m.Alive && (m.Id == MeId || inJob.Contains(m.Id))).Select(m => m.Id).ToList();
        bool Worn(int id) => poss != null && poss.Who == id;

        /// <summary>Host, every frame, with the senses fresh.</summary>
        void PossessTick(float dt)
        {
            if (poss == null) return;
            var warded = new HashSet<int>(Items.Where(i => i.Kind == Gear.Cross && i.On && i.Holder >= 0 && Mates.TryGetValue(i.Holder, out var h) && h.Held == i.Id).Select(i => i.Holder));
            bool calm = Brain.Mood != Mood.Hunting && Brain.Mood != Mood.Warning && !Rising;
            poss.Tick(dt, Clock, Brain.Rules.Grace, senses, Brain.Pos, calm, Fit(), warded);
            if (poss.Who >= 0) Brain.Occupy(2);
            PossessFlush();
        }

        /// <summary>Host: tell whoever needs to know what has just happened.</summary>
        void PossessFlush()
        {
            if (poss == null || poss.Events.Count == 0) return;
            foreach (var e in poss.Events.ToArray())
            {
                poss.Events.Remove(e);
                switch (e.Act)
                {
                    case PossessAct.Took:
                        foreach (var i in Items.Where(i => i.Kind == Gear.Cross && i.Holder == e.Who && i.On).ToList()) { i.On = false; SendItem(i); }
                        Whisper(e.Who, TakenFx()); break;
                    case PossessAct.Shown: Emit(new Fx { K = Msg.Possess, A = (int)PossessWire.Shown }); break;
                    case PossessAct.Surface: Emit(new Fx { K = Msg.Possess, A = (int)PossessWire.Surface, B = e.Who, W = e.Value }); break;
                    case PossessAct.Errand: Whisper(e.Who, new Fx { K = Msg.Possess, A = (int)PossessWire.Errand, B = poss.Done }); break;
                    case PossessAct.Released:
                        if (e.Why == Freed.Faded) Brain.Stirred(25);
                        else if (e.Why == Freed.Hands || e.Why == Freed.Smoke || e.Why == Freed.Water || e.Why == Freed.Cross) { Brain.Stirred(-10); Brain.Occupy(30); }
                        Emit(new Fx { K = Msg.Possess, A = (int)PossessWire.Released, B = e.Who, W = (int)e.Why, X = e.Value }); break;
                }
            }
        }
        Fx TakenFx() => new Fx { K = Msg.Possess, A = (int)PossessWire.Taken, B = poss.Who, X = poss.Done, S = string.Join(",", poss.Errands.Select(q => (int)q)) };

        /// <summary>Host: a player is pulling, or fighting.</summary>
        void PossessAsk(Fx f, int from)
        {
            if (poss == null || poss.Who < 0) return; Sense();
            if (f.A == (int)PossessWire.Fight) poss.Fight(from, senses, Clock);
            else if (f.A == (int)PossessWire.Pull && Mates.TryGetValue(f.B, out var them) && Mates.TryGetValue(from, out var me) && Level(me.Pos, them.Pos))
            {
                if (poss.Pull(from, f.B, senses, Clock) == PullOut.Wrong)
                {
                    Whisper(from, new Fx { K = Msg.Toast, A = from, S = "Only " + them.Name + ". It wasn't them." });
                    Whisper(f.B, new Fx { K = Msg.Toast, A = f.B, S = me.Name + " grabbed hold of you and pulled." });
                }
            }
            foreach (var s in senses.Souls) if (Mates.TryGetValue(s.Id, out var m)) m.Sanity = s.Sanity;
            PossessFlush();
        }

        /// <summary>Host: things the worn one cannot do, and the errands their hands do for it. True when the message goes no further.</summary>
        bool Puppeted(Fx f, int from, World w)
        {
            if (!Worn(from))
            {
                if (f.K != Msg.Leave || poss == null || poss.Who < 0) return false;
                Whisper(from, new Fx { K = Msg.Toast, A = from, S = "The van won't turn over. Someone isn't themselves." }); return true;
            }
            string no = null;
            if (f.K == Msg.Say || f.K == Msg.Bark) no = "The words don't come out.";
            else if (f.K == Msg.Leave) no = "Your hands won't turn the key.";
            else if ((f.K == Msg.Take || f.K == Msg.Use) && f.A >= 0 && f.A < Items.Count && (GearBook.IsHoly(Items[f.A].Kind) || f.K == Msg.Use && Items[f.A].Kind == Gear.Smoke)) no = "Your hand won't close on it.";
            if (no != null) { Whisper(from, new Fx { K = Msg.Toast, A = from, S = no }); return true; }
            if (f.K == Msg.Door && f.A >= 0 && f.A < w.Doors.Count && w.Doors[f.A].Open > .5f) poss.Did(Errand.Door);
            if (f.K == Msg.Light && f.A >= 0 && f.A < w.Lights.Count && w.Lights[f.A].On) poss.Did(Errand.Light);
            if (f.K == Msg.Fuse && w.Power) poss.Did(Errand.Power);
            PossessFlush(); return false;
        }

        /// <summary>Host: a smoke bundle was lit, or holy water thrown, by somebody who may be standing next to them.</summary>
        void PossessSmoke(Mate by) { if (poss != null && poss.Who >= 0 && by.Id != poss.Who && Mates.TryGetValue(poss.Who, out var them) && Level(by.Pos, them.Pos) && Flat2(by.Pos, them.Pos) < Possession.SmokeReach) { poss.Release(Freed.Smoke); PossessFlush(); } }
        bool PossessSplash(Mate by)
        {
            if (poss == null || poss.Who < 0 || by.Id == poss.Who || !Mates.TryGetValue(poss.Who, out var them) || !Level(by.Pos, them.Pos)) return false;
            var to = new Vector3(them.Pos.x - by.Pos.x, 0, them.Pos.z - by.Pos.z); if (to.magnitude > Possession.SmokeReach || Vector3.Angle(Quaternion.Euler(0, by.Yaw, 0) * Vector3.forward, to) > 40) return false;
            poss.Release(Freed.Water); PossessFlush(); return true;
        }
        void PossessLeft(int id) { if (Worn(id)) { poss.Release(Freed.Left); PossessFlush(); } }
        void PossessCatchUp(int to) { if (poss != null && poss.Known) Whisper(to, new Fx { K = Msg.Possess, A = (int)PossessWire.Shown, Y = 1 }); }

        /// <summary>Everyone shows it.</summary>
        void PossessApply(Fx f)
        {
            switch ((PossessWire)f.A)
            {
                case PossessWire.Taken:
                    IAmWorn = true; worn = MeId; ErrandsDone = (int)f.X;
                    Errands = string.IsNullOrEmpty(f.S) ? new Errand[0] : f.S.Split(',').Select(s => (Errand)int.Parse(s)).ToArray();
                    Toast("Something cold climbs in behind your eyes."); Art.Play("veil_taken", Vector3.zero, .7f, 10, 1, true); Pad.Rumble(.7f, .3f, .8f); if (Player.I) Player.I.Shake = 1; break;
                case PossessWire.Shown:
                    SomeoneWorn = true; if (f.Y > 0) break;
                    if (!IAmWorn) { Toast("One of you isn't alone in there. Watch each other."); Art.Play("veil_taken", Vector3.zero, .45f, 10, 1.2f, true); }
                    break;
                case PossessWire.Surface:
                    worn = f.B; surfaceUntil = Time.time + f.W;
                    if (f.B == MeId) { if (Player.I) Player.I.Shake = Mathf.Max(Player.I.Shake, .35f); Pad.Rumble(.15f, .3f, .6f); }
                    else if (Mates.TryGetValue(f.B, out var who) && who.Alive) Art.Play("veil_other", who.Pos + Vector3.up * 1.55f, .8f, 8);
                    break;
                case PossessWire.Errand: ErrandsDone = f.B; ErrandPay = PayEach * Bits(f.B); Toast("It's pleased."); break;
                case PossessWire.Released:
                    {
                        var why = (Freed)(int)f.W; bool mine = f.B == MeId, told = SomeoneWorn; var name = Mates.TryGetValue(f.B, out var m) ? m.Name : "them";
                        worn = -1; surfaceUntil = 0; SomeoneWorn = IAmWorn = false; Errands = new Errand[0]; PullTarget = null; pullT = 0;
                        bool torn = why == Freed.Hands || why == Freed.Smoke || why == Freed.Water || why == Freed.Cross;
                        if (torn && m != null) Art.Play("veil_freed", (mine && Player.I ? Player.I.Head : m.Pos + Vector3.up * 1.5f), .9f, 14);
                        if (mine) Toast(ErrandPay > 0 ? "You're yourself again. It left you $" + ErrandPay + "." : "You're yourself again.");
                        else if (told) Toast(why == Freed.Hands ? "It's torn out of " + name + "." : why == Freed.Smoke ? "The smoke drives it out of " + name + "." : why == Freed.Water ? "It boils out of " + name + "." : why == Freed.Cross ? "The iron forces it out of " + name + "." : why == Freed.Faded ? "It has finished with " + name + "." : why == Freed.Hunt ? "It leaves " + name + ". It wants to hunt." : why == Freed.Alone ? "It lets go of " + name + "." : "Whatever it was has gone.");
                        break;
                    }
            }
        }
        static int Bits(int m) { int n = 0; for (; m != 0; m >>= 1) n += m & 1; return n; }

        /// <summary>My hands, while someone is not alone: look at a crewmate and hold A to pull. True while there is someone to pull.</summary>
        public bool Pulling(Player p, float dt)
        {
            PullTarget = null; var me = Me;
            if (SomeoneWorn && !IAmWorn && me != null && me.Alive && p.Hiding < 0)
            {
                float best = 24;
                foreach (var q in Mates.Values)
                {
                    if (q.Id == MeId || !q.Alive || q.Hidden || !q.View) continue;
                    var chest = q.View.transform.position + Vector3.up * 1.25f; var d = chest - p.Head; if (Flat2(chest, p.Head) > Possession.PullReach) continue;
                    float off = Vector3.Angle(p.Cam.transform.forward, d); if (off < best) { best = off; PullTarget = q; }
                }
            }
            if (PullTarget == null || !Pad.Holding) { pullT = 0; pullDone = -1; return PullTarget != null; }
            if (pullDone == PullTarget.Id) return true;
            pullT += dt; if (pullT >= Possession.PullHold) { pullDone = PullTarget.Id; pullT = 0; Do(new Fx { K = Msg.Possess, A = (int)PossessWire.Pull, B = PullTarget.Id }); }
            return true;
        }
        /// <summary>X, while it is wearing me: push up where the others can see.</summary>
        public void FightIt() => Do(new Fx { K = Msg.Possess, A = (int)PossessWire.Fight });
    }

    /// <summary>What gives a worn crewmate away, drawn on their body on this console.</summary>
    public partial class MateView
    {
        GameObject eyeL, eyeR;
        /// <summary>After the body has been told how to stand: a dipped torch, and everything that shows while it surfaces.</summary>
        void Uncanny()
        {
            var game = Match.I; if (game == null) return;
            if (game.Blinking(m.Id)) torch.enabled = false;
            bool up = game.Surfacing(m.Id) && !m.Hidden;
            if (up)
            {
                // The head snaps from one wrong angle to another and the shoulders wrench round.
                int beat = (int)(Time.time * 3);
                pup.Look = new Vector2((beat * 97 % 150) - 75, (beat * 53 % 60) - 30); pup.Twist = Mathf.Sin(Time.time * 27) * 22;
                if (Mathf.PerlinNoise(Time.time * 19, m.Id + .3f) > .45f) torch.enabled = false;
            }
            // Eyeshine, like an animal's: only when your own light is on their face.
            bool shine = up && Lit();
            if (shine && eyeL == null) { eyeL = Props.Ball(transform, "bulb", Vector3.zero, Vector3.one * .016f); eyeR = Props.Ball(transform, "bulb", Vector3.zero, Vector3.one * .016f); }
            if (eyeL == null) return;
            eyeL.SetActive(shine); eyeR.SetActive(shine); if (!shine) return;
            var turn = Quaternion.Euler(pup.Look.y * .5f, transform.eulerAngles.y + pup.Look.x, 0); var at = pup.Head.position + turn * new Vector3(0, .06f, .095f); var side = turn * Vector3.right * .032f;
            eyeL.transform.position = at - side; eyeR.transform.position = at + side;
        }
        bool Lit()
        {
            var p = Player.I; if (p == null || p.Dead || !p.Torch.enabled) return false;
            var face = pup.Head.position; var d = face - p.Head; if (d.magnitude > 7 || Vector3.Angle(p.Cam.transform.forward, d) > 18) return false;
            var from = p.Head - face; from.y = 0; var facing = Quaternion.Euler(0, transform.eulerAngles.y + pup.Look.x, 0) * Vector3.forward;
            return Vector3.Dot(facing, from.normalized) > .15f && !Physics.Linecast(p.Head, face, 1 << World.SolidLayer, QueryTriggerInteraction.Ignore);
        }
    }
}

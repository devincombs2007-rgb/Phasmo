// A ghost wearing one of the crew, on three consoles and then a fourth: only they know who at first, everyone gets the
// same fair tells, the wrong pull costs, the right one frees, and there is no way to end up stuck.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void Wear(Box b) { var id = IdOf(b); Switch(Host); Check(M.Possessing.Take(id, (ICollection<int>)Call(M, "Fit")), "it couldn't take " + b.Name); Call(M, "PossessFlush"); Run(.3f); }
        static void Nobody(string when) => Every(() => !M.SomeoneWorn && !M.IAmWorn, "still thinks someone is worn " + when);
        static Vector3 Where(Box b) { Switch(b); var at = P.transform.position; return at; }
        /// <summary>Stand in front of a friend, look them in the chest, and hold A.</summary>
        static void Grab(Box by, Box them, float seconds = Possession.PullHold + .4f)
        {
            var at = Where(them); Teleport(by, new Vector3(at.x, 0, at.z - 1.2f)); Run(.8f); LookAt(by, new Vector3(at.x, 1.25f, at.z)); Hold(by, p => p.buttonSouth, seconds); Run(.3f);
        }

        static void Worn_()
        {
            MakeHost("Ana"); Join("Ben"); Join("Cat"); Drive(1, 12); Calm();
            Box ana = Crew[0], ben = Crew[1], cat = Crew[2]; int b = IdOf(ben), c = IdOf(cat);
            var room = World.I.Lights[0].Room; var mid = new Vector3(room.CX, 0, room.CZ);
            Teleport(ben, mid); Teleport(cat, mid + new Vector3(1.3f, 0, 0)); Teleport(ana, mid + new Vector3(0, 0, 2.5f)); Run(1f);

            // ---------- never in the first minutes, and by itself only when everything is right ----------
            Switch(Host); M.Possessing.Possible = true; PutGhost(mid); var senses = Get<Senses>(M, "senses"); foreach (var s in senses.Souls) s.Sanity = 20;
            Run(5f); Check(M.Possessing.Who < 0, "it took someone in the first minutes");
            Switch(Host); M.Clock = 400; Check(Until(() => M.Possessing.Who >= 0, 90, "it to take someone by itself", Host), "never happened");
            Switch(Host); var natural = M.Possessing.Who; Call(M.Possessing, "Release", Freed.Hunt); Call(M, "PossessFlush"); Run(.5f); Nobody("after letting go");
            Check(natural >= 0, "no victim");
            Switch(Host); M.Clock = 500; Run(30f); Check(M.Possessing.Who < 0, "twice on one job");

            // ---------- taken: only they are told ----------
            Teleport(ben, mid); Teleport(cat, mid + new Vector3(1.3f, 0, 0)); Run(.5f);
            Wear(ben);
            Switch(ben); Check(M.IAmWorn && M.Errands.Length == Possession.Wants, "Ben wasn't told what it wants"); Check(!M.SomeoneWorn, "everyone already knows");
            Switch(ana); Check(!M.IAmWorn && !M.SomeoneWorn, "Ana was told at once"); Check(!Said(ana).Contains("alone"), Said(ana));
            Grab(ana, ben); Switch(Host); Check(M.Possessing.Who == b, "pulled before anyone could know");
            Run(Possession.TellsAfter - 2); Every(() => M.SomeoneWorn, "the crew were never told"); Switch(ana); Check(!M.IAmWorn, "Ana thinks it's her");

            // ---------- the tells, the same on every console ----------
            Teleport(ana, mid + new Vector3(0, 0, 1.8f)); Run(.5f); Switch(ben); var face = P.Head; Switch(ana); LookAt(ana, face + Vector3.down * .05f); var anaHead = P.Head; LookAt(ben, anaHead);
            var jerked = new List<string>(); var shone = false; var voice = new List<string>(); var showed = new List<string>(); float wrench = 0;
            for (float t = 0; t < 30; t += Dt)
            {
                Step();
                foreach (var box in Crew)
                {
                    Switch(box); if (!M.Surfacing(b)) continue; if (!showed.Contains(box.Name)) showed.Add(box.Name);
                    if (box == ben) continue; var view = M.Mates[b].View; var pup = Get<Puppet>(view, "pup"); wrench = Mathf.Max(wrench, Mathf.Abs(pup.Twist));
                    if (Sounding("veil_other") && !voice.Contains(box.Name)) voice.Add(box.Name);
                    if (box == ana) { var eye = Get<GameObject>(view, "eyeL"); if (eye != null && eye.activeSelf) shone = true; }
                }
            }
            Switch(Host); Everyone(showed, "it coming to the surface"); Check(voice.Count == 2, "the second voice was heard by " + string.Join(",", voice)); Check(wrench > 5, "no jerk in the body: " + wrench); Check(shone, "no eyeshine with a light on their face");
            Switch(ana); Run(.2f); Until(() => { Switch(ana); return !M.Surfacing(b); }, 5, "it to sink", ana); Run(.3f); Switch(ana); var left = Get<GameObject>(M.Mates[b].View, "eyeL"); Check(!left.activeSelf && Mathf.Abs(Get<Puppet>(M.Mates[b].View, "pup").Twist) < 25, "the tells stayed on");

            // ---------- their voice drags, only while it's up ----------
            var tone = new float[VoiceCodec.Frame]; for (int i = 0; i < tone.Length; i++) tone[i] = .3f * Mathf.Sin(i * .12f); var frame = VoiceCodec.Encode(tone, 0, tone.Length); ushort seq = 0;
            void Talks() { Switch(ben); M.SendVoice(frame, false, seq++); Run(.2f); }
            Switch(ana); var heard = VoiceChat.I.Warped; Talks(); Switch(ana); Check(VoiceChat.I.Warped == heard, "warped while it's down");
            Switch(ben); Tap(ben, p => p.buttonWest); Every(() => M.Surfacing(b), "fighting it didn't show"); Check(Get<object>(App, "ask") is bool asking && !asking, "the question list opened");
            Talks(); Switch(ana); Check(VoiceChat.I.Warped > heard, "Ana heard Ben's own voice"); Switch(cat); Check(VoiceChat.I.Warped > 0, "Cat heard Ben's own voice");

            // ---------- the words don't come, and the van stays ----------
            Switch(ben); VoiceChat.I.Said("where are you"); Run(.3f); Check(Said(ben) == "The words don't come out.", "it let Ben speak to it: " + Said(ben));
            Switch(ana); M.Do(new Fx { K = Msg.Leave }); Run(.5f); Check(!M.Over, "drove off with it aboard"); Check(Said(ana).Contains("van") || Said(ana).Contains("Waiting"), "no reason given: " + Said(ana));

            // ---------- something to do: its errands, with their own hands ----------
            Switch(ben); var wants = M.Errands.ToArray(); var door = World.I.Doors.FindIndex(d => !d.Def.arch && d.Def.b != "Outside");
            Teleport(ana, World.I.VanSpot); Teleport(cat, World.I.VanSpot + Vector3.right);
            foreach (var e in wants)
            {
                switch (e)
                {
                    case Errand.Light: LampOn(0); Check(Press(ben, u => u.Kind == Use.Light && u.Index == 0), "couldn't reach the switch"); break;
                    case Errand.Door: Switch(Host); Call(M, "Emit", new Fx { K = Msg.DoorSet, A = door, X = 1, W = 1 }); Run(.8f); Check(Press(ben, u => u.Kind == Use.Door && u.Index == door), "couldn't reach the door"); break;
                    case Errand.Power: Switch(Host); Call(M, "Emit", new Fx { K = Msg.Power, A = 1, W = 1 }); Run(.3f); Check(Press(ben, u => u.Kind == Use.Fuse), "couldn't reach the fuse box"); break;
                    case Errand.Dark: Switch(Host); for (int i = 0; i < World.I.Lights.Count; i++) Call(M, "Emit", new Fx { K = Msg.LightSet, A = i, B = 0, W = 1 }); Teleport(ben, mid); Switch(ben); if (P.TorchOn) LB(ben); Run(Possession.DarkFor + 1.5f); break;
                }
                Run(.5f);
            }
            Switch(ben); Check(Bits3(M.ErrandsDone) == 3 && M.ErrandPay > 0, "errands done " + M.ErrandsDone + " of " + string.Join(",", wants) + ", paid " + M.ErrandPay); if (!P.TorchOn) LB(ben);

            // ---------- it won't let them hide ----------
            Switch(ben); Check(!Press(ben, u => u.Kind == Use.Hide && u.Index == 0) || P.Hiding < 0, "it let them hide");

            // ---------- the wrong one, then the right one ----------
            Teleport(ben, mid + new Vector3(-1.4f, 0, 0)); Teleport(cat, mid + new Vector3(1.4f, 0, 0)); Calm(); Run(.5f);
            Switch(Host); senses = Get<Senses>(M, "senses"); foreach (var s in senses.Souls) s.Sanity = 60; 
            Run(.2f); Grab(ana, cat); Switch(Host); Check(M.Possessing.Who == b, "pulling on Cat freed Ben"); Check(M.Mates[c].Sanity < 50 && M.Mates[0].Sanity < 50, "a wrong pull cost nothing: " + M.Mates[0].Sanity + " " + M.Mates[c].Sanity);
            Check(Said(cat).Contains("pulled"), "Cat wasn't told: " + Said(cat));
            Grab(cat, ben, 1f); Switch(Host); Check(M.Possessing.Who == b, "a short tug was enough");
            Grab(cat, ben); Switch(Host); Check(M.Possessing.Who < 0, "Cat couldn't pull it out of Ben"); Nobody("after being torn out");
            Switch(ben); Check(Said(ben).StartsWith("You're yourself again"), Said(ben)); Check(M.ErrandPay > 0, "their pay went with it"); Switch(ana); Check(Said(ana).Contains("torn out of Ben"), Said(ana));
            Agree("after the first");

            // ---------- smoke drives it out ----------
            Wear(cat); Run(1f); var lighter = Find(Gear.Lighter); var smoke = Find(Gear.Smoke);
            Check(Take(ana, lighter.Id), "no lighter"); Check(Take(ana, smoke.Id), "no smoke"); Check(Equip(ana, smoke.Id), "smoke not in hand");
            Teleport(cat, mid); Calm(); Run(.5f); UseAt(ana, mid + new Vector3(0, 0, .1f)); Run(.5f); Switch(Host); Check(M.Possessing.Who < 0, "smoke beside them did nothing"); Nobody("after the smoke");

            // ---------- a latecomer, and the one it wears leaving ----------
            Wear(ben); Run(Possession.TellsAfter + 1); Calm(); var dee = Join("Dee"); Run(2f);
            Switch(dee); Check(M.Running && M.SomeoneWorn && !M.IAmWorn, "Dee walked in not knowing");
            Check(Until(() => { Switch(dee); return M.Surfacing(b); }, 16, "Dee to see it surface", dee), "no tells for Dee");
            Quit(ben); Run(1f); Switch(Host); Check(M.Possessing.Who < 0, "it stayed in someone who had gone"); Nobody("after they left");

            // ---------- a hunt, and being the last one: it lets go ----------
            Wear(cat); Run(1f); StartHunt(.5f); Switch(Host); Check(M.Possessing.Who < 0, "still worn in a hunt"); EndHunt(); Calm(); Run(1f); Nobody("after a hunt");
            Wear(cat); Run(1f); Kill(dee); Check(M.Possessing.Who == c, "one death too soon");
            Switch(Host); M.Possessing.Events.Clear(); Kill(ana); Run(1f); Switch(Host); Check(M.Possessing.Who < 0, "nobody left to help, and it didn't let go"); Nobody("with no one to help");
            Switch(Host); Check(!M.Possessing.Take(c, (ICollection<int>)Call(M, "Fit")), "it took the last one alive");

            // ---------- solo: never ----------
            Reset(); Crew.Clear(); var solo = MakeHost("Sol"); Drive(2, 5); Calm();
            Switch(Host); M.Possessing.Possible = true; M.Clock = 900; PutGhost(Where(solo)); foreach (var s in Get<Senses>(M, "senses").Souls) s.Sanity = 5;
            Run(20f); Switch(Host); Check(M.Possessing.Who < 0 && !M.Possessing.Take(0, (ICollection<int>)Call(M, "Fit")), "it took someone playing alone");
        }
        static int Bits3(int m) { int n = 0; for (; m != 0; m >>= 1) n += m & 1; return n; }
    }
}

// The slow frights, on a host and three clients: every console is shown what it should be, and no other.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static Rig() { All.Add(("frights", Frights)); }

        static void Frights()
        {
            Full(mic: true); Drive(1, 17);
            var ben = Crew[1]; var cat = Crew[2]; var dee = Crew[3];
            var heard = new Dictionary<Box, List<Act>>(); foreach (var b in Crew) { Switch(b); var list = heard[b] = new List<Act>(); M.OnGhost += e => list.Add(e.Act); }
            float StillOn(Box b) { Switch(b); return Get<float>(M.Ghost, "stillT"); }
            bool InGlass(Box b) { Switch(b); var g = Get<Puppet>(Haunting.I, "glass"); return g && g.Skin.enabled; }
            void Calm() { Switch(Host); M.Brain.Clock = Math.Max(M.Brain.Clock, 60); M.Brain.Mood = Mood.Haunting; Set(M.Brain, "held", null); Set(M.Brain, "cooldown", 60f); Set(M.Brain, "nextAct", 60f); Set(M.Brain, "beatT", 60f); }
            // Nothing on anybody's screen or in the mix that a private sighting would have to wait for.
            void Quiet(Box b) { Calm(); Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Vanish, At = M.Brain.Pos, Word = "stand", Target = -1 }); Until(() => { Switch(b); return !M.Ghost.Seen && !Get<Puppet>(Haunting.I, "figure"); }, 20, "a quiet moment for " + b.Name, b); Switch(b); }
            var mirrors = LookingGlass.In(World.I.House); Check(mirrors.Count == 2, "mirrors found: " + mirrors.Count);
            var glass = mirrors[0]; var before = new Vector3(glass.X + glass.Nx * 1.3f, 0, glass.Z + glass.Nz * 1.3f); var pane = new Vector3(glass.X, glass.Middle, glass.Z);

            // ---- ask it whether it is behind you: silence on your console only, then something ----
            bool asked = false;
            for (int i = 0; i < 12 && !asked; i++)
            {
                Calm(); var spot = RoomSpot(1); PutGhost(spot); StandIn(ben, spot + new Vector3(.6f, 0, 0)); Switch(Host); Set(M.Brain, "askedNext", 0f);
                Switch(ben); heard[ben].Clear(); VoiceChat.I.Said("are you behind me"); Run(.5f); asked = StillOn(ben) > 0;
            }
            Check(asked, "Ben was never answered");
            if (asked)
            {
                Check(StillOn(cat) <= 0 && StillOn(Host) <= 0, "the silence should be Ben's alone");
                Switch(ben); Check(!Mix.Allow(Cue.PrivateScare), "a private scare could interrupt the silence");
                Run(9f); Switch(ben); Check(heard[ben].Contains(Act.Show) || heard[ben].Contains(Act.Ear), "nothing followed the silence: " + string.Join(",", heard[ben]));
            }

            // ---- somebody in the mirror, and only in your mirror ----
            Quiet(dee); StandIn(dee, before); Switch(dee); LookAt(dee, before + new Vector3(0, 1.6f, 4)); Run(.3f); Switch(dee); Haunting.I.Owe(); LookAt(dee, pane); Run(1f);
            Check(InGlass(dee), "nothing in Dee's mirror"); Check(!InGlass(Host) && !InGlass(cat), "someone else sees Dee's reflection");
            if (InGlass(dee)) { Switch(dee); var g = Get<Puppet>(Haunting.I, "glass"); var at = g.transform.position; Check(Math.Abs(at.x - glass.X) <= glass.Half && at.y >= glass.Bottom - .01f && at.y + 1.8f * g.transform.localScale.y <= glass.Top + .01f, "the reflection spills out of the mirror: " + at + " x" + g.transform.localScale.y); }
            Switch(dee); LookAt(dee, before + new Vector3(0, 1.6f, 4)); Run(.5f); Check(!InGlass(dee), "the reflection stayed when Dee turned round"); LookAt(dee, pane); Run(1.5f); Check(!InGlass(dee), "the reflection came back");
            // the real thing, shown behind you, is in the glass too
            Calm(); Switch(Host); M.Brain.Pos = new P(before.x + glass.Nx * .9f, before.z + glass.Nz * .9f); Set(M.Brain, "modeTime", 4f); M.Brain.Mood = Mood.Showing; Set(M.Brain, "<Apparition>k__BackingField", "stand"); M.Brain.Events.Add(new Happening { Act = Act.Show, At = M.Brain.Pos, Word = "stand", Target = -1 }); Run(.6f);
            Switch(dee); LookAt(dee, pane); Run(.4f); Check(InGlass(dee), "the ghost behind Dee isn't in the mirror"); Run(6f); Check(!InGlass(dee), "the ghost stayed in the mirror after it left");

            // ---- at the edge of your eye ----
            Quiet(cat); var open = RoomSpot(1); StandIn(cat, open); var cid = IdOf(cat); Switch(Host); Get<Senses>(M, "senses").Souls.First(q => q.Id == cid).Sanity = 30; Run(.5f);
            Puppet Figure() { Switch(cat); return Get<Puppet>(Haunting.I, "figure"); }
            string Plan() { Switch(cat); return Get<string>(Haunting.I, "plan"); }
            bool edge = false;
            for (int i = 0; i < 8 && !edge; i++) { Switch(cat); LookAt(cat, open + new Vector3((i % 4 < 2 ? 1 : -1) * 4, 1.6f, (i % 2 == 0 ? 1 : -1) * 4)); Set(Get<Glimpse>(Haunting.I, "glimpse"), "edgeIn", 0f); Run(.15f); edge = Figure() && Plan() == "edge"; }
            Check(edge, "nothing ever stood at the edge of Cat's view");
            if (edge) { var where = Figure().transform.position; LookAt(cat, where + Vector3.up * 1.6f); Run(.2f); Check(!Figure() || Plan() != "edge", "it stayed when Cat looked straight at it"); }

            // ---- the house turns, on every console ----
            Calm(); Switch(Host); var doors = World.I.Doors.Select((d, i) => (d, i)).Where(x => !x.d.Def.arch && x.d.Def.b != "Outside").Take(3).Select(x => x.i).ToList(); foreach (var d in doors) Call(M, "Emit", new Fx { K = Msg.DoorSet, A = d, X = 1, W = 1 });
            foreach (var b in Crew) heard[b].Clear(); Run(2f); Switch(Host); Call(M.Brain, "Turn", Get<Senses>(M, "senses")); Run(4f);
            foreach (var b in Crew) { Switch(b); Check(M.Ghost.Turned == 1 && heard[b].Contains(Act.Turn), b.Name + " didn't hear the clock"); var tick = World.I.transform.Find("clock tick"); Check(tick != null && !tick.gameObject.activeSelf, b.Name + "'s clock still ticks"); }
            Calm(); Switch(Host); Call(M.Brain, "Turn", Get<Senses>(M, "senses")); Set(M.Brain, "nextAct", 60f); Set(M.Brain, "beatT", 60f); Run(22f);
            foreach (var b in Crew) { Switch(b); Check(M.Ghost.Turned == 2, b.Name + " missed the second turn"); foreach (var d in doors) Check(World.I.Doors[d].Open < .1f, b.Name + "'s " + World.I.Doors[d].Def.name + " didn't shut itself: " + World.I.Doors[d].Open); }
            Agree("after the house turned");

            // ---- a hunt that creeps back without a sound, and someone arriving in the middle of it ----
            var hides = GhostBrain.HideSpots(World.I.House); Calm(); Switch(dee); Teleport(dee, World.I.Hides[0].Inside);
            bool crept = false;
            for (int i = 0; i < 6 && !crept; i++)
            {
                Switch(Host); M.Brain.Mood = Mood.Haunting; StartHunt(.4f); Run(GhostBrain.RiseTime + .2f); PutGhost(new Vector3(hides[0].Front.x, 0, hides[0].Front.z)); Set(M.Brain, "doubled", false);
                if (!(bool)Call(M.Brain, "DoubleBack", 0)) { EndHunt(); continue; }
                for (float t = 0; t < 8 && !crept; t += .2f) { Run(.2f); crept = crept || Crew.All(b => { Switch(b); return M.Ghost.Prowling; }); }
                if (!crept) EndHunt();
            }
            Check(crept, "it never crept back on every console");
            if (crept)
            {
                foreach (var b in Crew) { Switch(b); var breath = Get<AudioSource>(M.Ghost, "breath"); Check(!breath.isPlaying, b.Name + " hears it breathe while it creeps"); }
                Switch(Host); M.Brain.Events.Add(new Happening { Act = Act.Coax, At = M.Brain.Pos }); Run(2.5f);
                EndHunt(); Run(1f); foreach (var b in Crew) { Switch(b); Check(!M.Ghost.Prowling, b.Name + " thinks it is still creeping"); }
            }
            Quit(cat); Rejoin(cat); Run(1f); Switch(cat); Check(M.Ghost.Turned == 2, "a late arrival doesn't know the house has turned: " + M.Ghost.Turned);
            var late = World.I.transform.Find("clock tick"); Check(late != null && !late.gameObject.activeSelf, "a late arrival's clock ticks");
            Agree("end of frights");
        }
    }
}
